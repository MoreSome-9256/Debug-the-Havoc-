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

    [Tooltip("仅编辑器生效：填入具体 knot 名（如 lua_lesson_01_ping）后，点击 Play 直接从该段开始测试；留空则按正常流程启动")]
    [SerializeField] private string debugStartKnot = "";

    [Header("核心引用")]
    [SerializeField] private InkFile inkStoryFile;
    [SerializeField] private TextAsset dialogueI18nCsv; // 可选：多语言翻译表
    [SerializeField] private ChatMessageFeedController chatFeed;
    [SerializeField] private CharacterDatabaseSO characterDatabase;

    [SerializeField] private CodeWindowController codeWindowController;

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

    // 预读缓存：用于支持写在普通行后面的 [async] / [async=x]
    private bool _hasPrefetchedLine = false;
    private string _prefetchedLine;
    private List<string> _prefetchedTags;

    // 防止预读下一行时提前触发 start_lua_task
    private string _pendingLuaTaskAfterLine = null;

    private readonly Dictionary<string, Queue<int>> _speakerQueues = new Dictionary<string, Queue<int>>();
    private int _deliveryTicketSeed = 0;

    // UI 事件：通知底部选项栏弹出分支选项（选项列表已做好 I18N 翻译）
    public event Action<string, List<LocalizedChoice>> OnChoicesPresented;
    public event Action OnChoicesCleared;
    // 事件：通知 MoonSharp 代码编辑器开启对应关卡
    public event Action<string> OnLuaTaskRequested;

    public event Action<string> OnKnotCompleted;
    private string _currentKnotName = "";

    public event Action<string> OnGameEventTriggered;

    private readonly Queue<string> _pendingEventsAfterLine = new Queue<string>();

    // 供 StoryScheduler 查询当前是否正在播对话、等选项或等 Lua 任务
    public bool IsBusy => _flowCoroutine != null || _activeAsyncDeliveries > 0 || _isWaitingForChoice || _isWaitingForLuaTask;
    public bool HasPendingWork => _isWaitingForChoice || _isWaitingForLuaTask || (_story != null && _story.canContinue);

    private Story _story;
    private Coroutine _flowCoroutine;
    private bool _isWaitingForLuaTask;
    private bool _isWaitingForChoice;
    private string _lastActiveChannel = "group_dh";

    private int _activeAsyncDeliveries = 0;

    public event Action<string> OnKnotEntered;
    private string _lastKnotName = "";

    /// <summary>
    /// 当前是否处于编辑器强制重开测试模式（此模式下所有存档与自定义头像仅留存在内存中，不写入磁盘）
    /// </summary>
    public bool IsEditorFreshTestMode
    {
        get
        {
#if UNITY_EDITOR
            return forceFreshStartInEditor;
#else
            return false;
#endif
        }
    }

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
            NativeFileBrowser.DeleteSavedAvatar("custom_avatar.png");
        }
#endif

        if (SaveManager.CurrentSave == null)
        {
            if (SaveManager.HasSave()) SaveManager.LoadSave();
            else SaveManager.CreateNewSave("overclock");
        }

        // 确保开局时 playerProfile 同步为当前存档状态（强制重开测试时自动复位为 Guest_9941 与默认头像）
        characterDatabase?.ApplyPlayerProfileFromSave();

        GameClock.Initialize(SaveManager.CurrentSave.virtualClockSeconds);

        _story = new Story(inkStoryFile.storyJson);
        BindExternalFunctions();

#if UNITY_EDITOR
        if (!string.IsNullOrWhiteSpace(debugStartKnot))
        {
            Debug.Log($"[InkDialogueDriver] 调试直跳节点: {debugStartKnot}");
            StartKnot(debugStartKnot.Trim());
            return;
        }
#endif

        if (!string.IsNullOrEmpty(SaveManager.CurrentSave.inkStateJson))
        {
            _story.state.LoadJson(SaveManager.CurrentSave.inkStateJson);
            _currentKnotName = SaveManager.CurrentSave.currentActiveKnot;
            SetStoryVariable("player_name", SaveManager.CurrentSave.playerNickname);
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
            _pendingLuaTaskAfterLine = taskId; // 等当前这一波对话发完后再弹出任务
        });

        _story.BindExternalFunction("trigger_event", (string eventId) =>
        {
            if (SaveManager.CurrentSave != null && !SaveManager.CurrentSave.triggeredEventIds.Contains(eventId))
            {
                SaveManager.CurrentSave.triggeredEventIds.Add(eventId);
            }

            if (eventId == "open_nickname_input")
            {
                _isWaitingForLuaTask = true;
                // 延迟到当前台词真正发进群聊后再弹出窗口，避免抢跑
                _pendingEventsAfterLine.Enqueue(eventId);
            }
            else if (eventId.StartsWith("unlock_tool:"))
            {
                string toolId = eventId.Substring("unlock_tool:".Length).Trim();
                if (DHToolsManualUI.Instance != null)
                {
                    DHToolsManualUI.Instance.UnlockTool(toolId);
                }
            }
            else if (eventId.StartsWith("update_info:"))
            {
                string infoId = eventId.Substring("update_info:".Length).Trim();
                if (codeWindowController != null)
                {
                    InfoPanelManager.Instance.ApplyEvent(infoId);
                }
            }
            else if (eventId.StartsWith("wait_close_file:"))
            {
                string fileId = eventId.Substring("wait_close_file:".Length).Trim();
                _waitingFileId = fileId;
                _isWaitingForLuaTask = true; // 暂停对话流，等玩家关窗口
                SaveInkSnapshot();
            }
            else if (eventId.StartsWith("start_video_call:"))
            {
                _isWaitingForLuaTask = true; // 暂停对话流，等视频通话结束再决定是否继续
                _pendingEventsAfterLine.Enqueue(eventId); // 等当前这句台词发进私聊后再弹待接听窗口
            }
            else
            {
                OnGameEventTriggered?.Invoke(eventId);
            }
        });

        _story.BindExternalFunction("recall", (string messageId) =>
        {
            chatFeed.RecallMessage(messageId);
            SaveInkSnapshot();
        });
    }

    private void ClearPrefetch()
    {
        _hasPrefetchedLine = false;
        _prefetchedLine = null;
        _prefetchedTags = null;
    }

    public void StartKnot(string knotName)
    {
        ClearPrefetch();

        _currentKnotName = knotName;
        _isWaitingForLuaTask = false;
        _isWaitingForChoice = false;
        OnChoicesCleared?.Invoke();

        _waitingFileId = null; 
        _completedWaitFiles.Clear();

        _story.ChoosePathString(knotName);
        ResumeFlow();
    }

    public void SetStoryVariable(string varName, object value)
    {
        if (_story != null && _story.variablesState != null)
        {
            _story.variablesState[varName] = value;
        }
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

    private string _lastPathString = "";
    private void CheckCurrentKnot()
    {
        string path = _story.state.currentPathString; // 例如 "start_task_03_intro.level2_start.0"
        if (string.IsNullOrEmpty(path) || path == _lastPathString) return;
        _lastPathString = path;

        // 把 knot 和 stitch 名都抛出去，避免 stitch 被截断
        string[] parts = path.Split('.');
        foreach (string part in parts)
        {
            if (string.IsNullOrEmpty(part) || int.TryParse(part, out _)) continue;
            if (part.StartsWith("g-")) continue;

            OnKnotEntered?.Invoke(part);
        }
    }

    public void CompleteLuaTask(string nextKnot = null)
    {
        ClearPrefetch();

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

    // 当前正在等待玩家“打开并关闭”的文件标识（如 "roster_csv"、"review_md"）
    private string _waitingFileId = null;

    // 文件关闭后对应的下一段 Ink 节点（也可以做成 Dictionary 集中管理）
    private readonly Dictionary<string, string> _fileCloseNextKnots = new Dictionary<string, string>
    {
        { "roster_csv", "after_open_roster_csv" },
        { "review_md",  "after_open_review_md" } // 换成你实际的 knot 名
    };

    // 记录已经触发过继续对话的文件，防止玩家之后重复点开再关闭时再次跳剧情
    private readonly HashSet<string> _completedWaitFiles = new HashSet<string>();

    /// <summary>
    /// 当玩家关闭文件预览窗口时调用
    /// </summary>
    public void NotifyFileClosed(string fileId)
    {
        if (string.IsNullOrEmpty(fileId)) return;

        // 只有当前确实在等这个文件，且之前没触发过时，才恢复对话
        if (_waitingFileId == fileId && !_completedWaitFiles.Contains(fileId))
        {
            _completedWaitFiles.Add(fileId);
            _waitingFileId = null;

            string nextKnot = _fileCloseNextKnots.TryGetValue(fileId, out var knot) ? knot : null;
            CompleteLuaTask(nextKnot);
        }
    }

    private string _lastPrivateSpeaker = "";

    private IEnumerator RunFlowRoutine(float initialDelay = 0f)
    {
        bool isOverclock = SaveManager.CurrentSave == null || SaveManager.CurrentSave.gameMode == "overclock";

        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(GetAdjustedTime(initialDelay, isAmbient: false, isOverclock));
        }

        while ((_hasPrefetchedLine || _story.canContinue) && !_isWaitingForLuaTask)
        {
            // 1. 取出当前行（优先消费预读缓存）
            if (!TryReadAndParseNextLine(out ParsedLineMeta meta, out string localizedText, out float effectiveTyping, isOverclock, out bool shouldSkip))
            {
                break;
            }
            if (shouldSkip) continue;

            // 2. 启动当前行（统一用异步计数管理，不立刻阻塞，以便立刻检查后面有没有跟着 [async]）
            StartCoroutine(DeliverSingleLineRoutine(
                _lastActiveChannel, meta, localizedText, effectiveTyping, isOverclock, isAsyncMode: true));

            // 3. 向后预读：只要紧跟在后面的行带 [async] 或 [async=x]，就立刻并发启动！
            while (!_hasPrefetchedLine && _story.canContinue && !_isWaitingForLuaTask)
            {
                string nextRaw = _story.Continue().Trim();
                CheckCurrentKnot();
                List<string> nextTags = _story.currentTags != null ? new List<string>(_story.currentTags) : null;

                if (IsAsyncLine(nextRaw, nextTags))
                {
                    if (ProcessParsedLine(nextRaw, nextTags, isOverclock, out ParsedLineMeta asyncMeta, out string asyncText, out float asyncTyping))
                    {
                        StartCoroutine(DeliverSingleLineRoutine(
                            _lastActiveChannel, asyncMeta, asyncText, asyncTyping, isOverclock, isAsyncMode: true));
                    }
                }
                else
                {
                    // 不是 async 行，存进缓存留给下一轮循环
                    _hasPrefetchedLine = true;
                    _prefetchedLine = nextRaw;
                    _prefetchedTags = nextTags;
                    break;
                }
            }

            // 4. 等当前这一波（主消息 + 附带的 [async] 消息）全部发完
            while (_activeAsyncDeliveries > 0)
            {
                yield return null;
            }

            // 5. 补上主消息的后置阅读停顿
            if (!meta.isAsync && meta.delay > 0f)
            {
                yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));
            }

            // 6. 触发本行结束后挂起的事件与 Lua 任务
            while (_pendingEventsAfterLine.Count > 0)
            {
                OnGameEventTriggered?.Invoke(_pendingEventsAfterLine.Dequeue());
            }

            if (!string.IsNullOrEmpty(_pendingLuaTaskAfterLine))
            {
                string taskId = _pendingLuaTaskAfterLine;
                _pendingLuaTaskAfterLine = null;
                SaveInkSnapshot();
                OnLuaTaskRequested?.Invoke(taskId);
            }

            SaveInkSnapshot();
        }

        _flowCoroutine = null;
        SaveInkSnapshot();

        if (!_isWaitingForLuaTask)
        {
            CheckAndPresentChoices();
        }

        while (_activeAsyncDeliveries > 0)
        {
            yield return null;
        }

        if (!_isWaitingForLuaTask && !_isWaitingForChoice && !_hasPrefetchedLine && !_story.canContinue)
        {
            OnKnotCompleted?.Invoke(_currentKnotName);
        }
    }
    private bool TryReadAndParseNextLine(
        out ParsedLineMeta meta,
        out string localizedText,
        out float effectiveTyping,
        bool isOverclock,
        out bool shouldSkip)
    {
        meta = default;
        localizedText = string.Empty;
        effectiveTyping = 0f;
        shouldSkip = false;

        string rawLine;
        List<string> tags;

        if (_hasPrefetchedLine)
        {
            rawLine = _prefetchedLine;
            tags = _prefetchedTags;
            _hasPrefetchedLine = false;
            _prefetchedLine = null;
            _prefetchedTags = null;
        }
        else if (_story.canContinue)
        {
            rawLine = _story.Continue().Trim();
            CheckCurrentKnot();
            tags = _story.currentTags != null ? new List<string>(_story.currentTags) : null;
        }
        else
        {
            return false;
        }

        // --- 处理 @频道名 简写行 ---
        if (rawLine.StartsWith("@"))
        {
            _lastActiveChannel = rawLine.Substring(1).Trim();
            _lastPrivateSpeaker = (_lastActiveChannel != "group_dh") ? _lastActiveChannel : "";
            shouldSkip = true;
            return true;
        }

        ParsedLineMeta previewMeta = ParseTags(tags);

        if (!string.IsNullOrEmpty(previewMeta.channel))
        {
            _lastActiveChannel = previewMeta.channel;
            _lastPrivateSpeaker = (_lastActiveChannel != "group_dh") ? _lastActiveChannel : "";
        }

        if (!string.IsNullOrEmpty(previewMeta.gate) && isOverclock)
        {
            GameClock.AdvanceToSimulatedSlot(previewMeta.gate);
        }

        if (!string.IsNullOrEmpty(previewMeta.recallTargetId))
        {
            if (previewMeta.delay > 0f)
                StartCoroutine(RecallAfterDelayRoutine(previewMeta.recallTargetId, GetAdjustedTime(previewMeta.delay, previewMeta.isAmbient, isOverclock)));
            else
            {
                chatFeed.RecallMessage(previewMeta.recallTargetId);
                SaveInkSnapshot();
            }
            shouldSkip = true;
            return true;
        }

        if (string.IsNullOrEmpty(rawLine))
        {
            while (_pendingEventsAfterLine.Count > 0)
            {
                OnGameEventTriggered?.Invoke(_pendingEventsAfterLine.Dequeue());
            }
            shouldSkip = true;
            return true;
        }

        if (!ProcessParsedLine(rawLine, tags, isOverclock, out meta, out localizedText, out effectiveTyping))
        {
            shouldSkip = true;
        }
        return true;
    }

    private IEnumerator RecallAfterDelayRoutine(string targetId, float waitSeconds)
    {
        yield return new WaitForSeconds(waitSeconds);
        chatFeed.RecallMessage(targetId);
        SaveInkSnapshot();
    }

    private bool ProcessParsedLine(
        string rawLine,
        List<string> tags,
        bool isOverclock,
        out ParsedLineMeta meta,
        out string localizedText,
        out float effectiveTyping)
    {
        meta = ParseTags(tags);
        localizedText = string.Empty;
        effectiveTyping = 0f;

        if (string.IsNullOrEmpty(rawLine)) return false;

        // --- 解析 "zephyr: 台词" 或 "xor[async=0.4]: 台词" 前缀 ---
        int colonIdx = rawLine.IndexOf(':');
        if (colonIdx <= 0) colonIdx = rawLine.IndexOf('：');

        if (colonIdx > 0 && colonIdx < 32 && meta.speaker == "system")
        {
            string prefix = rawLine.Substring(0, colonIdx).Trim();
            int bracketStart = prefix.IndexOf('[');
            if (bracketStart > 0 && prefix.EndsWith("]"))
            {
                meta.speaker = prefix.Substring(0, bracketStart).Trim();
                string attrStr = prefix.Substring(bracketStart + 1, prefix.Length - bracketStart - 2);
                string[] attrs = attrStr.Split(',');
                foreach (var rawAttr in attrs)
                {
                    string attr = rawAttr.Trim();
                    if (attr.StartsWith("id="))
                        meta.messageId = attr.Substring(3).Trim();
                    else if (attr == "async")
                        meta.isAsync = true;
                    else if (attr.StartsWith("async="))
                    {
                        meta.isAsync = true;
                        float.TryParse(attr.Substring(6).Trim(), out meta.asyncStartDelay);
                    }
                }
                rawLine = rawLine.Substring(colonIdx + 1).Trim();
            }
            else if (!prefix.Contains(" "))
            {
                meta.speaker = prefix;
                rawLine = rawLine.Substring(colonIdx + 1).Trim();
            }
        }
        else if (meta.speaker == "system" && !string.IsNullOrEmpty(_lastPrivateSpeaker))
        {
            meta.speaker = _lastPrivateSpeaker;
        }

        // --- 识别表情包 "[sticker:xxx]" ---
        if ((rawLine.StartsWith("[sticker:", StringComparison.OrdinalIgnoreCase) ||
             rawLine.StartsWith("[sticker：", StringComparison.OrdinalIgnoreCase)) &&
            rawLine.EndsWith("]"))
        {
            meta.msgType = "sticker";
            rawLine = rawLine.Substring(9, rawLine.Length - 10).Trim();
            if (meta.typingDuration < 0f) meta.typingDuration = 0.6f;
        }

        // --- 识别代码消息 "[code]..." 或 "`...`" ---
        if (rawLine.StartsWith("[code]", StringComparison.OrdinalIgnoreCase))
        {
            meta.msgType = "code";
            rawLine = rawLine.Substring(6).Trim();
            if (meta.typingDuration < 0f) meta.typingDuration = 0.8f;
        }
        else if (rawLine.Length >= 2 && rawLine.StartsWith("`") && rawLine.EndsWith("`"))
        {
            meta.msgType = "code";
            rawLine = rawLine.Substring(1, rawLine.Length - 2).Trim();
            if (meta.typingDuration < 0f) meta.typingDuration = 0.8f;
        }

        // --- 本地化查表 ---
        string effectiveLocKey = !string.IsNullOrEmpty(meta.locKey)
            ? meta.locKey
            : $"{inkStoryFile.name}_{Animator.StringToHash(rawLine):X8}";

        localizedText = DialogueLocalizer.GetLine(effectiveLocKey, rawLine);

        // --- 计算打字时长 ---
        effectiveTyping = meta.typingDuration;
        if (effectiveTyping < 0f && meta.speaker != "player" && meta.speaker != "system")
        {
            effectiveTyping = CalculateAutoTypingDuration(localizedText);
        }

        GameClock.AdvanceSeconds(Mathf.Max(1, Mathf.RoundToInt(meta.delay)));
        return true;
    }

    private bool IsAsyncLine(string rawLine, List<string> tags)
    {
        if (string.IsNullOrEmpty(rawLine)) return false;

        int colonIdx = rawLine.IndexOf(':');
        if (colonIdx <= 0) colonIdx = rawLine.IndexOf('：');
        if (colonIdx > 0 && colonIdx < 32)
        {
            string prefix = rawLine.Substring(0, colonIdx).Trim();
            int bracketStart = prefix.IndexOf('[');
            if (bracketStart > 0 && prefix.EndsWith("]"))
            {
                string attrStr = prefix.Substring(bracketStart + 1, prefix.Length - bracketStart - 2);
                foreach (var rawAttr in attrStr.Split(','))
                {
                    string attr = rawAttr.Trim();
                    if (attr == "async" || attr.StartsWith("async="))
                        return true;
                }
            }
        }
        return false;
    }

    private IEnumerator DeliverSingleLineRoutine(
        string targetChannel,
        ParsedLineMeta meta,
        string localizedText,
        float effectiveTyping,
        bool isOverclock,
        bool isAsyncMode)
    {
        if (isAsyncMode) _activeAsyncDeliveries++;

        // --- 新增：同角色串行排队，防止同一人同时打两句把“正在输入中”顶掉 ---
        string speakerKey = $"{targetChannel}_{meta.speaker}";
        int myTicket = ++_deliveryTicketSeed;
        if (!_speakerQueues.TryGetValue(speakerKey, out var queue))
        {
            queue = new Queue<int>();
            _speakerQueues[speakerKey] = queue;
        }
        queue.Enqueue(myTicket);

        // 如果前面还有自己的消息没发完，就乖乖等轮到自己
        while (queue.Peek() != myTicket)
        {
            yield return null;
        }

        // 1. 错峰启动延迟（例如 [async=0.8] 让 xor 晚 0.8 秒才亮起“正在输入...”并开始敲键盘）
        if (isAsyncMode && meta.asyncStartDelay > 0f)
        {
            yield return new WaitForSeconds(GetAdjustedTime(meta.asyncStartDelay, meta.isAmbient, isOverclock));
        }

        // 2. 显示“正在输入...”并按字数/WPM等待（或执行多次犹豫节奏）
        if (meta.speaker != "player" && meta.speaker != "system")
        {
            if (meta.hesitatePattern != null && meta.hesitatePattern.Length > 0)
            {
                for (int i = 0; i < meta.hesitatePattern.Length; i++)
                {
                    bool isTypingPhase = (i % 2 == 0); // 偶数下标(0,2,4...)=正在输入，奇数下标(1,3...)=消失停顿
                    float waitSec = GetAdjustedTime(meta.hesitatePattern[i], meta.isAmbient, isOverclock);

                    chatFeed.SetTypingStatus(targetChannel, meta.speaker, isTypingPhase);
                    yield return new WaitForSeconds(waitSec);
                }
                // 循环结束后确保关闭 typing 状态，紧接着走第 3 步 PushMessage
                chatFeed.SetTypingStatus(targetChannel, meta.speaker, false);
            }
            else if (effectiveTyping > 0f)
            {
                float waitTyping = GetAdjustedTime(effectiveTyping, meta.isAmbient, isOverclock);
                chatFeed.SetTypingStatus(targetChannel, meta.speaker, true);
                yield return new WaitForSeconds(waitTyping);
            }
        }

        // 3. 发送消息气泡
        chatFeed.PushMessage(new ChatMessageRecord
        {
            messageId = string.IsNullOrEmpty(meta.messageId) ? Guid.NewGuid().ToString("N") : meta.messageId,
            sessionId = targetChannel,
            senderId = meta.speaker,
            contentKeyOrText = localizedText,
            messageType = meta.msgType,
            timestamp = GameClock.GetCurrentRealUnixSeconds()
        });

        // 4. 仅同步行需要执行后置阅读停顿
        if (!isAsyncMode && meta.delay > 0f)
        {
            yield return new WaitForSeconds(GetAdjustedTime(meta.delay, meta.isAmbient, isOverclock));
        }

        // --- 新增：发完后出队，放行自己的下一条连发消息 ---
        if (queue.Count > 0 && queue.Peek() == myTicket)
        {
            queue.Dequeue();
        }

        if (isAsyncMode) _activeAsyncDeliveries--;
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
            float effectiveWords = 0f;
            string prevWord = null;
            int repeatWordRun = 0;

            foreach (string rawWord in words)
            {
                // 折叠单词内部连续重复字母（如 "hahahaha" -> "haha"，按 1 个词算；超长词略微补偿）
                string normalized = CollapseRepeatedChars(rawWord.ToLowerInvariant(), maxFullWeightRun: 2, tailWeight: 0.15f, out float charWeightRatio);
                if (normalized == prevWord)
                {
                    repeatWordRun++;
                    effectiveWords += (repeatWordRun <= 2) ? 0.5f : 0.15f;
                }
                else
                {
                    prevWord = normalized;
                    repeatWordRun = 1;
                    effectiveWords += Mathf.Max(1f, charWeightRatio);
                }
            }

            float secondsPerWord = 60f / Mathf.Max(1f, enWordsPerMinute);
            rawSeconds = effectiveWords * secondsPerWord;
        }
        else
        {
            // 中文/混合文本：统计有效字符权重，连续重复字符（如“哈哈哈哈哈哈”“……”“！！！”）大幅折减
            float effectiveChars = 0f;
            char prevChar = '\0';
            int repeatRun = 0;

            for (int i = 0; i < cleanText.Length; i++)
            {
                char c = cleanText[i];
                if (char.IsWhiteSpace(c)) continue;

                if (c == prevChar)
                {
                    repeatRun++;
                    // 前 2 个连续相同字符全额计入，第 3 个起每个仅按 0.15 字折算（按键连发/一键上屏）
                    effectiveChars += (repeatRun <= 2) ? 1.0f : 0.15f;
                }
                else
                {
                    prevChar = c;
                    repeatRun = 1;
                    effectiveChars += 1.0f;
                }
            }

            rawSeconds = effectiveChars * zhSecondsPerChar;
        }

        return Mathf.Clamp(rawSeconds, minAutoTypingSeconds, maxAutoTypingSeconds);
    }

    private string CollapseRepeatedChars(string word, int maxFullWeightRun, float tailWeight, out float effectiveWordRatio)
    {
        if (string.IsNullOrEmpty(word))
        {
            effectiveWordRatio = 0f;
            return word;
        }

        var sb = new System.Text.StringBuilder(word.Length);
        char prev = '\0';
        int run = 0;
        float effectiveLen = 0f;

        for (int i = 0; i < word.Length; i++)
        {
            char c = word[i];
            if (c == prev)
            {
                run++;
                effectiveLen += (run <= maxFullWeightRun) ? 1f : tailWeight;
                if (run <= maxFullWeightRun) sb.Append(c);
            }
            else
            {
                prev = c;
                run = 1;
                effectiveLen += 1f;
                sb.Append(c);
            }
        }

        // 英文正常平均词长约 5 个有效字母
        effectiveWordRatio = effectiveLen / 5f;
        return sb.ToString();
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
        if (IsEditorFreshTestMode) return; // 编辑器强制重开测试期间不往磁盘写快照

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
        public bool isAsync;          // 是否异步并发发送（不阻塞后续行）
        public float asyncStartDelay; // 错峰启动打字的延迟秒数（如 [async=0.4]）
        public float[] hesitatePattern; // 例如 [3.0f, 1.5f, 2.0f]：奇数位为打字时长，偶数位为停顿(删字/发呆)时长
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
                case "hesitate":
                    // 格式如 # hesitate:3.0,1.2,2.5（打字3秒 -> 消失1.2秒 -> 再打2.5秒 -> 发出）
                    string[] parts = val.Split(',');
                    var list = new List<float>();
                    foreach (var p in parts)
                    {
                        if (float.TryParse(p.Trim(), out float sec) && sec > 0f)
                            list.Add(sec);
                    }
                    if (list.Count > 0) meta.hesitatePattern = list.ToArray();
                    break;
            }
        }
        return meta;
    }
}