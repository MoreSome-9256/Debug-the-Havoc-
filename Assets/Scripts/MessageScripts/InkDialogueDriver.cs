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
    [SerializeField] private float overclockCoreMultiplier = 0.6f;

    [Header("拟真节奏默认参数")]
    [Tooltip("玩家发送选项后，对方开始打字前的阅读反应停顿（秒）")]
    [SerializeField] private float postPlayerChoiceReactionDelay = 0.65f;
    [Tooltip("未显式指定 # typing 时，按字数自动估算打字时长的单字秒数")]
    [SerializeField] private float autoTypingSecondsPerChar = 0.06f;

    // UI 事件：通知底部选项栏弹出分支选项（选项列表已做好 I18N 翻译）
    public event Action<string, List<LocalizedChoice>> OnChoicesPresented;
    public event Action OnChoicesCleared;
    // 事件：通知 MoonSharp 代码编辑器开启对应关卡
    public event Action<string> OnLuaTaskRequested;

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

        if (dialogueI18nCsv != null)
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
        // 开发期勾选后，每次启动游戏都清空旧测试档，从头跑剧本
        if (forceFreshStartInEditor)
        {
            SaveManager.DeleteSave();
        }
#endif

        // 1. 确保有可用存档（编辑器直接运行场景时自动建一个测试档）
        if (SaveManager.CurrentSave == null)
        {
            if (SaveManager.HasSave()) SaveManager.LoadSave();
            else SaveManager.CreateNewSave("overclock");
        }

        GameClock.Initialize(SaveManager.CurrentSave.virtualClockSeconds);

        // 2. 初始化 Ink 虚拟机并绑定外部函数
        _story = new Story(inkStoryFile.storyJson);
        BindExternalFunctions();

        // 3. 若存档中有已保存的 Ink 状态快照，直接恢复现场
        if (!string.IsNullOrEmpty(SaveManager.CurrentSave.inkStateJson))
        {
            _story.state.LoadJson(SaveManager.CurrentSave.inkStateJson);
            CheckAndPresentChoices();
            if (!_isWaitingForChoice && _story.canContinue)
                ResumeFlow();
        }
        else
        {
            // 新开局：从入口节点启动
            StartKnot("start");
        }
    }

    private void BindExternalFunctions()
    {
        // 修改隐藏好感度
        _story.BindExternalFunction("add_affinity", (string charId, int delta) =>
        {
            SaveManager.ModifyAffinity(charId, delta);
        });

        // 触发 Lua 编程任务并挂起对话流
        _story.BindExternalFunction("start_lua_task", (string taskId) =>
        {
            _isWaitingForLuaTask = true;
            SaveInkSnapshot();
            OnLuaTaskRequested?.Invoke(taskId);
        });

        // 记录剧情事件标记
        _story.BindExternalFunction("trigger_event", (string eventId) =>
        {
            if (SaveManager.CurrentSave != null && !SaveManager.CurrentSave.triggeredEventIds.Contains(eventId))
            {
                SaveManager.CurrentSave.triggeredEventIds.Add(eventId);
            }
        });
    }

    public void StartKnot(string knotName)
    {
        _isWaitingForLuaTask = false;
        _isWaitingForChoice = false;
        OnChoicesCleared?.Invoke();

        _story.ChoosePathString(knotName);
        ResumeFlow();
    }

    /// <summary>
    /// 玩家在 UI 点击某个对话分支选项时调用
    /// </summary>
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
                timestamp = GameClock.TotalSeconds
            });
        }

        SaveInkSnapshot();
        // 传入 initialDelay：玩家刚发完消息，让对方先停顿 0.65 秒“看到消息”，再出现“正在输入...”
        ResumeFlow(isSilent ? 0f : postPlayerChoiceReactionDelay);
    }
    private void ResumeFlow(float initialDelay = 0f)
    {
        if (_flowCoroutine != null) StopCoroutine(_flowCoroutine);
        _flowCoroutine = StartCoroutine(RunFlowRoutine(initialDelay));
    }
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

            if (!string.IsNullOrEmpty(meta.channel))
                _lastActiveChannel = meta.channel;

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

            string localizedText = DialogueLocalizer.GetLine(meta.locKey, rawLine);

            // 计算最终打字时长：
            // 若剧本显式写了 # typing: X，则用 X；若没写（默认为 -1f），则根据字数自动估算
            float effectiveTyping = meta.typingDuration;
            if (effectiveTyping < 0f && meta.speaker != "player" && meta.speaker != "system")
            {
                effectiveTyping = Mathf.Clamp(localizedText.Length * autoTypingSecondsPerChar, 0.8f, 2.6f);
            }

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
                timestamp = GameClock.TotalSeconds
            });

            if (meta.delay > 0f)
            {
                yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));
            }
        }

        SaveInkSnapshot();

        if (!_isWaitingForLuaTask)
        {
            CheckAndPresentChoices();
        }
    }

    /// <summary>
    /// MoonSharp 沙盒任务通关后调用此方法恢复剧情
    /// </summary>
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

    private void ResumeFlow()
    {
        if (_flowCoroutine != null) StopCoroutine(_flowCoroutine);
        _flowCoroutine = StartCoroutine(RunFlowRoutine());
    }

    private IEnumerator RunFlowRoutine()
    {
        bool isOverclock = SaveManager.CurrentSave == null || SaveManager.CurrentSave.gameMode == "overclock";

        while (_story.canContinue && !_isWaitingForLuaTask)
        {
            string rawLine = _story.Continue().Trim();
            List<string> tags = _story.currentTags;

            // 解析所有 Tag 指令
            ParsedLineMeta meta = ParseTags(tags);

            if (!string.IsNullOrEmpty(meta.channel))
                _lastActiveChannel = meta.channel;

            // 1. 处理时间门控标签 (# gate: day2 | morning)
            if (!string.IsNullOrEmpty(meta.gate))
            {
                if (isOverclock)
                {
                    GameClock.AdvanceToSimulatedSlot(meta.gate);
                }
                // 后期挂机 sync 模式的时间锁检查预留在此处
            }

            // 2. 处理消息撤回指令 (# recall: msg_id)
            if (!string.IsNullOrEmpty(meta.recallTargetId))
            {
                if (meta.delay > 0f)
                    yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));

                chatFeed.RecallMessage(meta.recallTargetId);
                SaveInkSnapshot();
                continue;
            }

            // 纯逻辑空行（例如仅调用了外部函数）直接跳过
            if (string.IsNullOrEmpty(rawLine))
                continue;

            // 3. 处理“正在输入...”状态（支持 # typing: 1.5 或并发 # typing_add: zero）
            if (meta.typingDuration > 0f && meta.speaker != "player")
            {
                float waitTyping = GetAdjustedTime(meta.typingDuration, meta.isAmbient, isOverclock);
                chatFeed.SetTypingStatus(_lastActiveChannel, meta.speaker, true);
                yield return new WaitForSeconds(waitTyping);
                // 注意：PushMessage 内部会自动移除该 speaker 的 typing 状态
            }

            // 4. I18N 文本映射与派发气泡
            string localizedText = DialogueLocalizer.GetLine(meta.locKey, rawLine);
            GameClock.AdvanceSeconds(Mathf.Max(1, Mathf.RoundToInt(meta.delay)));

            chatFeed.PushMessage(new ChatMessageRecord
            {
                messageId = string.IsNullOrEmpty(meta.messageId) ? Guid.NewGuid().ToString("N") : meta.messageId,
                sessionId = _lastActiveChannel,
                senderId = meta.speaker,
                contentKeyOrText = localizedText,
                messageType = meta.msgType,
                timestamp = GameClock.TotalSeconds
            });

            // 5. 消息后置阅读停顿
            if (meta.delay > 0f)
            {
                yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));
            }
        }

        SaveInkSnapshot();

        if (!_isWaitingForLuaTask)
        {
            CheckAndPresentChoices();
        }
    }

    private void CheckAndPresentChoices()
    {
        int count = _story.currentChoices != null ? _story.currentChoices.Count : 0;
        Debug.Log($"[InkDriver] 对话流暂停，当前可用选项数量: {count}, 停驻频道: {_lastActiveChannel}");

        if (_story.currentChoices != null && _story.currentChoices.Count > 0)
        {
            _isWaitingForChoice = true;
            var localizedList = new List<LocalizedChoice>();

            // 默认归属当前对话流停驻的频道（如 "zephyr"）
            string targetChannel = _lastActiveChannel;

            for (int i = 0; i < _story.currentChoices.Count; i++)
            {
                Choice c = _story.currentChoices[i];
                string locKey = ExtractLocKey(c.tags);

                // 如果选项自己指定了 # channel: group_dh，则以选项指定的为准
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
    // 辅助提取标签值方法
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
            typingDuration = -1f, // -1 表示未手动指定，交由系统按字数自动估算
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