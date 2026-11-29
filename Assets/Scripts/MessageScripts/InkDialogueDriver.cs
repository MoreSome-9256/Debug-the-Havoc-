using System;
using System.Collections;
using System.Collections.Generic;
using Ink.Runtime;
using Ink.UnityIntegration;
using UnityEngine;

public class InkDialogueDriver : MonoBehaviour
{
    public static InkDialogueDriver Instance { get; private set; }

    [Header("开发调试")]
    [Tooltip("勾选后：每次在编辑器点击 Play 都会删除旧存档，强制从 start 节点重新测试")]
    [SerializeField] private bool forceFreshStartInEditor = true;

    [Header("核心引用")]
    [SerializeField] private InkFile inkStoryFile;
    [SerializeField] private TextAsset dialogueI18nCsv; // 可选：多语言翻译表
    [SerializeField] private ChatMessageFeedController chatFeed;
    [SerializeField] private CharacterDatabaseSO characterDatabase;

    [Header("节奏参数")]
    [Tooltip("剧情超频模式下水群加速倍率")]
    [SerializeField] private float overclockAmbientMultiplier = 0.25f;
    [SerializeField] private float overclockCoreMultiplier = 0.85f;

    [Header("拟真节奏默认参数")]
    [Tooltip("玩家发送选项后，对方开始打字前的阅读反应停顿（秒）")]
    [SerializeField] private float postPlayerChoiceReactionDelay = 0.8f;

    [Tooltip("中文打字速度：每个有效字符耗时（秒）")]
    [SerializeField] private float zhSecondsPerChar = 0.5f;

    [Tooltip("英文打字速度：WPM（每分钟单词数）")]
    [SerializeField] private float enWordsPerMinute = 80f;

    [Tooltip("自动估算打字时长的最小/最大限制（秒），防止短句一闪而过或长句干等太久")]
    [SerializeField] private float minAutoTypingSeconds = 1.0f;
    [SerializeField] private float maxAutoTypingSeconds = 6.5f;

    // UI 事件：通知底部选项栏弹出分支选项（选项列表已做好 I18N 翻译）
    public event Action<string, List<LocalizedChoice>> OnChoicesPresented;
    public event Action OnChoicesCleared;
    // 事件：通知 MoonSharp 代码编辑器开启对应关卡
    public event Action<string> OnLuaTaskRequested;

    public event Action<string> OnKnotCompleted;
    private string _currentKnotName = "";

    // 供 StoryScheduler 查询当前是否正在播对话、等选项或等 Lua 任务
    public bool IsBusy => _flowCoroutine != null || _isWaitingForChoice || _isWaitingForLuaTask;
    public bool HasPendingWork => _isWaitingForChoice || _isWaitingForLuaTask || (_story != null && _story.canContinue);

    private Story _story;
    private Coroutine _flowCoroutine;
    private bool _isWaitingForLuaTask;
    private bool _isWaitingForChoice;
    private string _lastActiveChannel = "group_dh";

    public struct LocalizedChoice
    {
        public int index;
        public string text;
    }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        DialogueLocalizer.EnsureInitialized();
    }

    private void Start()
    {
        InitializeAndBoot();
    }

    public void InitializeAndBoot()
    {
        if (inkStoryFile == null)
        {
            Debug.LogError("[InkDialogueDriver] 未绑定 .ink 剧本文件！");
            return;
        }
#if UNITY_EDITOR
        if (forceFreshStartInEditor)
        {
            SaveManager.DeleteSave();
        }
#endif

        if (SaveManager.CurrentSave == null)
        {
            if (SaveManager.HasSave()) SaveManager.LoadSave();
            else SaveManager.CreateNewSave("overclock");
        }

        GameClock.Initialize(SaveManager.CurrentSave.virtualClockSeconds);

        _story = new Story(inkStoryFile.storyJson);
        BindExternalFunctions();

        if (!string.IsNullOrEmpty(SaveManager.CurrentSave.inkStateJson))
        {
            _story.state.LoadJson(SaveManager.CurrentSave.inkStateJson);
            _currentKnotName = SaveManager.CurrentSave.currentActiveKnot;
            CheckAndPresentChoices();
            if (!_isWaitingForChoice && _story.canContinue)
                ResumeFlow();
        }
    }

    private void BindExternalFunctions()
    {
        _story.BindExternalFunction("add_affinity", (string charId, int delta) =>
        {
            SaveManager.ModifyAffinity(charId, delta);
        });

        _story.BindExternalFunction("start_lua_task", (string taskId) =>
        {
            _isWaitingForLuaTask = true;
            SaveInkSnapshot();
            OnLuaTaskRequested?.Invoke(taskId);
        });

        _story.BindExternalFunction("trigger_event", (string eventId) =>
        {
            if (SaveManager.CurrentSave != null && !SaveManager.CurrentSave.triggeredEventIds.Contains(eventId))
            {
                SaveManager.CurrentSave.triggeredEventIds.Add(eventId);
            }
        });

        _story.BindExternalFunction("recall", (string messageId) =>
        {
            chatFeed.RecallMessage(messageId);
            SaveInkSnapshot();
        });
    }

    public void StartKnot(string knotName)
    {
        _currentKnotName = knotName;
        _isWaitingForLuaTask = false;
        _isWaitingForChoice = false;
        OnChoicesCleared?.Invoke();

        _story.ChoosePathString(knotName);
        ResumeFlow();
    }

    public void ChooseOption(int choiceIndex)
    {
        if (!_isWaitingForChoice || choiceIndex < 0 || choiceIndex >= _story.currentChoices.Count)
            return;

        Choice chosen = _story.currentChoices[choiceIndex];
        _isWaitingForChoice = false;
        OnChoicesCleared?.Invoke();

        string locKey = ExtractLocKey(chosen.tags);
        string finalChoiceText = DialogueLocalizer.GetLine(locKey, chosen.text.Trim());

        string choiceChannel = ExtractTagValue(chosen.tags, "channel");
        if (!string.IsNullOrEmpty(choiceChannel))
            _lastActiveChannel = choiceChannel;

        _story.ChooseChoiceIndex(choiceIndex);

        bool isSilent = chosen.tags != null && chosen.tags.Contains("silent");
        if (!isSilent)
        {
            GameClock.AdvanceSeconds(2);
            chatFeed.PushMessage(new ChatMessageRecord
            {
                messageId = Guid.NewGuid().ToString("N"),
                sessionId = _lastActiveChannel,
                senderId = "player",
                contentKeyOrText = finalChoiceText,
                messageType = "text",
                timestamp = GameClock.GetCurrentRealUnixSeconds()
            });
        }

        SaveInkSnapshot();
        ResumeFlow(isSilent ? 0f : postPlayerChoiceReactionDelay);
    }

    public void CompleteLuaTask(string nextKnot = null)
    {
        _isWaitingForLuaTask = false;
        if (!string.IsNullOrEmpty(nextKnot))
        {
            _story.ChoosePathString(nextKnot);
        }
        SaveInkSnapshot();
        ResumeFlow();
    }

    private void ResumeFlow(float initialDelay = 0f)
    {
        if (_flowCoroutine != null) StopCoroutine(_flowCoroutine);
        _flowCoroutine = StartCoroutine(RunFlowRoutine(initialDelay));
    }

    private string _lastPrivateSpeaker = "";

    private IEnumerator RunFlowRoutine(float initialDelay = 0f)
    {
        bool isOverclock = SaveManager.CurrentSave == null || SaveManager.CurrentSave.gameMode == "overclock";

        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(GetAdjustedTime(initialDelay, isAmbient: false, isOverclock));
        }

        while (_story.canContinue && !_isWaitingForLuaTask)
        {
            string rawLine = _story.Continue().Trim();
            List<string> tags = _story.currentTags;

            ParsedLineMeta meta = ParseTags(tags);

            // --- 【新增 A】支持 @频道名 简写行（例如 "@zephyr" 或 "@group_dh"） ---
            if (rawLine.StartsWith("@"))
            {
                _lastActiveChannel = rawLine.Substring(1).Trim();
                _lastPrivateSpeaker = (_lastActiveChannel != "group_dh") ? _lastActiveChannel : "";
                continue;
            }

            if (!string.IsNullOrEmpty(meta.channel))
            {
                _lastActiveChannel = meta.channel;
                _lastPrivateSpeaker = (_lastActiveChannel != "group_dh") ? _lastActiveChannel : "";
            }

            if (!string.IsNullOrEmpty(meta.gate))
            {
                if (isOverclock)
                {
                    GameClock.AdvanceToSimulatedSlot(meta.gate);
                }
            }

            if (!string.IsNullOrEmpty(meta.recallTargetId))
            {
                if (meta.delay > 0f)
                    yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));

                chatFeed.RecallMessage(meta.recallTargetId);
                SaveInkSnapshot();
                continue;
            }

            if (string.IsNullOrEmpty(rawLine))
                continue;

            // --- 【新增 B】支持 "zephyr: 台词" 或 "t0ast[id=slip]: 台词" 简写前缀 ---
            int colonIdx = rawLine.IndexOf(':');
            if (colonIdx <= 0) colonIdx = rawLine.IndexOf('：'); // 兼容中文全角冒号

            if (colonIdx > 0 && colonIdx < 32 && meta.speaker == "system")
            {
                string prefix = rawLine.Substring(0, colonIdx).Trim();
                int bracketStart = prefix.IndexOf('[');
                if (bracketStart > 0 && prefix.EndsWith("]"))
                {
                    string speakerPart = prefix.Substring(0, bracketStart).Trim();
                    string attrPart = prefix.Substring(bracketStart + 1, prefix.Length - bracketStart - 2);
                    if (attrPart.StartsWith("id=")) meta.messageId = attrPart.Substring(3).Trim();
                    meta.speaker = speakerPart;
                    rawLine = rawLine.Substring(colonIdx + 1).Trim();
                }
                else if (!prefix.Contains(" ")) // 排除正文中带冒号的普通句子
                {
                    meta.speaker = prefix;
                    rawLine = rawLine.Substring(colonIdx + 1).Trim();
                }
            }
            else if (meta.speaker == "system" && !string.IsNullOrEmpty(_lastPrivateSpeaker))
            {
                // 在私聊窗口中省略前缀时，默认由该私聊对象发言
                meta.speaker = _lastPrivateSpeaker;
            }

            // --- 【修改 C】支持自动哈希 Key 查本地化表（免去手写 # loc:） ---
            string effectiveLocKey = !string.IsNullOrEmpty(meta.locKey)
                ? meta.locKey
                : $"{inkStoryFile.name}_{Animator.StringToHash(rawLine):X8}";

            string localizedText = DialogueLocalizer.GetLine(effectiveLocKey, rawLine);

            // 1. 计算打字时长：显式指定 # typing 则优先用指定值；否则按中/英文语速自动计算
            float effectiveTyping = meta.typingDuration;
            if (effectiveTyping < 0f && meta.speaker != "player" && meta.speaker != "system")
            {
                effectiveTyping = CalculateAutoTypingDuration(localizedText);
            }

            // 2. 触发“对方正在输入...”并等待对应时长
            if (effectiveTyping > 0f && meta.speaker != "player" && meta.speaker != "system")
            {
                float waitTyping = GetAdjustedTime(effectiveTyping, meta.isAmbient, isOverclock);
                chatFeed.SetTypingStatus(_lastActiveChannel, meta.speaker, true);
                yield return new WaitForSeconds(waitTyping);
            }

            GameClock.AdvanceSeconds(Mathf.Max(1, Mathf.RoundToInt(meta.delay)));

            chatFeed.PushMessage(new ChatMessageRecord
            {
                messageId = string.IsNullOrEmpty(meta.messageId) ? Guid.NewGuid().ToString("N") : meta.messageId,
                sessionId = _lastActiveChannel,
                senderId = meta.speaker,
                contentKeyOrText = localizedText,
                messageType = meta.msgType,
                timestamp = GameClock.GetCurrentRealUnixSeconds()
            });

            if (meta.delay > 0f)
            {
                yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));
            }
        }

        _flowCoroutine = null;
        SaveInkSnapshot();

        if (!_isWaitingForLuaTask)
        {
            CheckAndPresentChoices();
        }

        // 既没有在等 Lua 任务，也没有弹出分支选项，且剧本已走到 -> END：通知调度器本段完结！
        if (!_isWaitingForLuaTask && !_isWaitingForChoice && !_story.canContinue)
        {
            OnKnotCompleted?.Invoke(_currentKnotName);
        }
    }

    private float CalculateAutoTypingDuration(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return minAutoTypingSeconds;

        string cleanText = System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty).Trim();
        if (string.IsNullOrEmpty(cleanText)) return minAutoTypingSeconds;

        float rawSeconds;
        if (LocalizationManager.CurrentLanguage == GameLanguage.EN)
        {
            string[] words = cleanText.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            float secondsPerWord = 60f / Mathf.Max(1f, enWordsPerMinute);
            rawSeconds = words.Length * secondsPerWord;
        }
        else
        {
            int charCount = 0;
            for (int i = 0; i < cleanText.Length; i++)
            {
                if (!char.IsWhiteSpace(cleanText[i])) charCount++;
            }
            rawSeconds = charCount * zhSecondsPerChar;
        }

        return Mathf.Clamp(rawSeconds, minAutoTypingSeconds, maxAutoTypingSeconds);
    }

    private void CheckAndPresentChoices()
    {
        int count = _story.currentChoices != null ? _story.currentChoices.Count : 0;
        Debug.Log($"[InkDriver] 对话流暂停，当前可用选项数量: {count}, 停驻频道: {_lastActiveChannel}");

        if (_story.currentChoices != null && _story.currentChoices.Count > 0)
        {
            _isWaitingForChoice = true;
            var localizedList = new List<LocalizedChoice>();
            string targetChannel = _lastActiveChannel;

            for (int i = 0; i < _story.currentChoices.Count; i++)
            {
                Choice c = _story.currentChoices[i];
                string rawChoiceText = c.text.Trim();
                string locKey = ExtractLocKey(c.tags) ?? $"{inkStoryFile.name}_{Animator.StringToHash(rawChoiceText):X8}";

                string overrideCh = ExtractTagValue(c.tags, "channel");
                if (!string.IsNullOrEmpty(overrideCh)) targetChannel = overrideCh;

                localizedList.Add(new LocalizedChoice
                {
                    index = i,
                    text = DialogueLocalizer.GetLine(locKey, c.text.Trim())
                });
            }

            OnChoicesPresented?.Invoke(targetChannel, localizedList);
        }
    }

    private string ExtractTagValue(List<string> tags, string targetKey)
    {
        if (tags == null) return null;
        string prefix = targetKey + ":";
        foreach (var t in tags)
        {
            if (t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return t.Substring(prefix.Length).Trim();
        }
        return null;
    }

    private void SaveInkSnapshot()
    {
        if (SaveManager.CurrentSave != null && _story != null)
        {
            SaveManager.CurrentSave.inkStateJson = _story.state.ToJson();
            SaveManager.AutoSave();
        }
    }

    private float GetAdjustedTime(float baseSeconds, bool isAmbient, bool isOverclock)
    {
        if (!isOverclock) return baseSeconds;
        return baseSeconds * (isAmbient ? overclockAmbientMultiplier : overclockCoreMultiplier);
    }

    private string ExtractLocKey(List<string> tags)
    {
        if (tags == null) return null;
        foreach (var t in tags)
        {
            if (t.StartsWith("loc:", StringComparison.OrdinalIgnoreCase))
                return t.Substring(4).Trim();
        }
        return null;
    }

    private struct ParsedLineMeta
    {
        public string channel;
        public string speaker;
        public string messageId;
        public string recallTargetId;
        public string msgType;
        public string locKey;
        public string gate;
        public float typingDuration;
        public float delay;
        public bool isAmbient;
    }

    private ParsedLineMeta ParseTags(List<string> tags)
    {
        var meta = new ParsedLineMeta
        {
            speaker = "system",
            msgType = "text",
            typingDuration = -1f,
            delay = 0.8f
        };

        if (tags == null) return meta;

        foreach (var rawTag in tags)
        {
            int idx = rawTag.IndexOf(':');
            if (idx < 0) continue;

            string key = rawTag.Substring(0, idx).Trim().ToLower();
            string val = rawTag.Substring(idx + 1).Trim();

            switch (key)
            {
                case "channel": meta.channel = val; break;
                case "speaker": meta.speaker = val; break;
                case "id": meta.messageId = val; break;
                case "recall": meta.recallTargetId = val; break;
                case "type": meta.msgType = val; break;
                case "loc": meta.locKey = val; break;
                case "gate": meta.gate = val; break;
                case "typing": float.TryParse(val, out meta.typingDuration); break;
                case "delay": float.TryParse(val, out meta.delay); break;
                case "ambient": meta.isAmbient = (val == "true" || val == "1"); break;
            }
        }
        return meta;
    }
}