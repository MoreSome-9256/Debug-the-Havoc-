using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChatMessageFeedController : MonoBehaviour
{
    [Header("核心数据与组件引用")]
    [SerializeField] private CharacterDatabaseSO characterDatabase;
    [SerializeField] private ChatWindowController chatWindow;
    [SerializeField] private SessionRailController sessionRail;
    [SerializeField] private StickerDatabaseSO stickerDatabase;

    [Header("消息列表 ScrollView 引用")]
    [SerializeField] private ScrollRect chatScrollRect;
    [SerializeField] private RectTransform messageContainer;
    [SerializeField] private ChatMessageItemUI messageItemPrefab;

    [Header("对方正在输入提示条 (常驻 Content 最底部)")]
    [SerializeField] private ChatTypingIndicatorUI typingIndicatorUI;

    [Header("连发折叠阈值 (虚拟秒)")]
    [SerializeField] private long groupMessageThresholdSeconds = 180;

    [Header("滑动窗口对象池参数")]
    [SerializeField] private int bufferCount = 12;              // 视口上下各多保留几条缓冲，防止快速拖拽白屏
    [SerializeField] private float estimatedItemHeight = 120f;  // 未渲染过消息的估算高度
    [SerializeField] private float itemSpacing = 12f;           // 需与 VerticalLayoutGroup.spacing 一致

    // 按 sessionId 记录当前正在输入的 speakerId 列表（保持先后顺序）
    private readonly Dictionary<string, List<string>> _channelTypingUsers = new Dictionary<string, List<string>>();

    // 内存运行时索引（按 sessionId 分组缓存）
    private readonly Dictionary<string, List<ChatMessageRecord>> _channelHistories = new Dictionary<string, List<ChatMessageRecord>>();
    // 按 messageId 记录当前正处于“显示中”的气泡（供 RecallMessage 就地刷新）
    private readonly Dictionary<string, ChatMessageItemUI> _activeItemViews = new Dictionary<string, ChatMessageItemUI>();

    // 滑动窗口与对象池
    private readonly Dictionary<string, Dictionary<int, float>> _channelHeightCaches = new Dictionary<string, Dictionary<int, float>>();
    private readonly Dictionary<int, ChatMessageItemUI> _activeIndexedItems = new Dictionary<int, ChatMessageItemUI>();
    private readonly Queue<ChatMessageItemUI> _itemPool = new Queue<ChatMessageItemUI>();

    private LayoutElement _topSpacer;
    private LayoutElement _bottomSpacer;
    private int _windowStart = -1;
    private int _windowEnd = -1;
    private bool _isWindowDirty = false;
    private Coroutine _scrollCoroutine;

    private string _activeSessionId;

    private void Awake()
    {
        if (characterDatabase != null)
            characterDatabase.InitializeCache();

        if (typingIndicatorUI != null)
            typingIndicatorUI.gameObject.SetActive(false);

        // 自动在 messageContainer 下创建顶部和底部占位块
        if (messageContainer != null)
        {
            _topSpacer = CreateSpacer("TopSpacer");
            _bottomSpacer = CreateSpacer("BottomSpacer");
            _topSpacer.transform.SetAsFirstSibling();
            _bottomSpacer.transform.SetAsLastSibling();
        }

        if (chatScrollRect != null)
            chatScrollRect.onValueChanged.AddListener(_ => _isWindowDirty = true);
    }

    private LayoutElement CreateSpacer(string goName)
    {
        Transform existing = messageContainer.Find(goName);
        if (existing != null)
            return existing.GetComponent<LayoutElement>() ?? existing.gameObject.AddComponent<LayoutElement>();

        var go = new GameObject(goName, typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(messageContainer, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = 0f;
        le.minHeight = 0f;
        le.flexibleWidth = 1f;
        return le;
    }

    private void OnEnable()
    {
        if (sessionRail != null)
            sessionRail.OnSessionSelected += HandleSessionSwitched;
    }

    private void OnDisable()
    {
        if (sessionRail != null)
            sessionRail.OnSessionSelected -= HandleSessionSwitched;
    }

    private void Start()
    {
        InitializeFromSave();
    }

    private void LateUpdate()
    {
        if (_isWindowDirty)
        {
            _isWindowDirty = false;
            UpdateVisibleWindow(force: false);
        }
    }

    /// <summary>
    /// 启动时从 SaveManager 恢复历史聊天记录与已解锁私聊侧边栏
    /// </summary>
    public void InitializeFromSave()
    {
        if (characterDatabase == null) return;

        _channelHistories.Clear();
        _channelHeightCaches.Clear();
        _activeSessionId = characterDatabase.groupSessionId;
        _channelHistories[_activeSessionId] = new List<ChatMessageRecord>();

        List<string> unlockedPrivates = null;

        if (SaveManager.CurrentSave != null)
        {
            unlockedPrivates = SaveManager.CurrentSave.unlockedPrivateSessions;

            foreach (var msg in SaveManager.CurrentSave.chatHistory)
            {
                string sid = string.IsNullOrEmpty(msg.sessionId) ? characterDatabase.groupSessionId : msg.sessionId;
                if (!_channelHistories.TryGetValue(sid, out var list))
                {
                    list = new List<ChatMessageRecord>();
                    _channelHistories[sid] = list;
                }
                list.Add(msg);
            }
        }

        if (sessionRail != null)
        {
            sessionRail.InitializeForGame(
                characterDatabase.CreateGroupSessionData(),
                characterDatabase.characters,
                unlockedPrivates
            );
        }
    }

    /// <summary>
    /// 接收来自 Ink 对话引擎或玩家回复的新消息，并自动写入 SaveManager
    /// </summary>
    public void PushMessage(ChatMessageRecord record)
    {
        string groupId = characterDatabase.groupSessionId;
        if (string.IsNullOrEmpty(record.sessionId))
            record.sessionId = groupId;

        if (string.IsNullOrEmpty(record.messageId))
            record.messageId = Guid.NewGuid().ToString("N");

        if (record.senderId != "player")
        {
            SetTypingStatus(record.sessionId, record.senderId, false);
        }

        if (!_channelHistories.TryGetValue(record.sessionId, out var historyList))
        {
            historyList = new List<ChatMessageRecord>();
            _channelHistories[record.sessionId] = historyList;
        }
        historyList.Add(record);

        if (SaveManager.CurrentSave != null)
        {
            SaveManager.CurrentSave.chatHistory.Add(record);
            if (record.sessionId != groupId && !SaveManager.CurrentSave.unlockedPrivateSessions.Contains(record.sessionId))
            {
                SaveManager.CurrentSave.unlockedPrivateSessions.Add(record.sessionId);
            }
        }

        if (sessionRail != null)
            sessionRail.OnSessionReceivedNewMessage(record.sessionId, record.timestamp);

        if (record.sessionId == _activeSessionId)
        {
            // 强制刷新窗口，让新消息立刻进入显示区间并回收顶部超出的旧气泡
            UpdateVisibleWindow(force: true);
            RefreshActiveTypingUI();
            KeepTypingIndicatorAtBottom();
            ScrollToBottom();
        }

        // 已合并原来重复的两次 OnNewMessageReceived 调用
        if (chatWindow != null && record.senderId != "player")
        {
            CharacterProfileSO sender = characterDatabase.GetProfile(record.senderId);
            bool isGroup = (record.sessionId == groupId);
            string timeText = FormatUnixToHHMM(record.timestamp);

            string previewText = record.messageType == "sticker"
                ? (LocalizationManager.CurrentLanguage == GameLanguage.EN ? "[Sticker]" : "[表情]")
                : record.contentKeyOrText;

            chatWindow.OnNewMessageReceived(sender, timeText, previewText, isGroup);
        }
    }

    /// <summary>
    /// 撤回指定 messageId 的消息（实时转换为紧凑系统提示行）
    /// </summary>
    public void RecallMessage(string messageId)
    {
        if (string.IsNullOrEmpty(messageId)) return;

        ChatMessageRecord targetRecord = null;

        if (SaveManager.CurrentSave != null)
        {
            targetRecord = SaveManager.CurrentSave.chatHistory.Find(m => m.messageId == messageId);
            if (targetRecord != null) targetRecord.isRecalled = true;
        }

        if (_activeItemViews.TryGetValue(messageId, out var itemUI) && itemUI != null)
        {
            CharacterProfileSO profile = targetRecord != null
                ? characterDatabase.GetProfile(targetRecord.senderId)
                : null;

            itemUI.SetupAsRecalled(profile);
        }

        if (chatWindow != null && targetRecord != null)
        {
            CharacterProfileSO profile = characterDatabase.GetProfile(targetRecord.senderId);
            string name = profile != null ? profile.displayName : targetRecord.senderId;
            string recallTip = LocalizationManager.CurrentLanguage == GameLanguage.EN
                ? $"{name} recalled a message"
                : $"{name} 撤回了一条消息";
            chatWindow.OnNewMessageReceived(profile, FormatUnixToHHMM(targetRecord.timestamp), recallTip, targetRecord.sessionId == characterDatabase.groupSessionId);
        }
    }

    /// <summary>
    /// 设置某频道内指定角色的“正在输入”状态（支持多人并发）
    /// </summary>
    public void SetTypingStatus(string sessionId, string speakerId, bool isTyping)
    {
        if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(speakerId)) return;

        if (!_channelTypingUsers.TryGetValue(sessionId, out var typers))
        {
            typers = new List<string>();
            _channelTypingUsers[sessionId] = typers;
        }

        if (isTyping)
        {
            if (!typers.Contains(speakerId))
                typers.Add(speakerId);
        }
        else
        {
            typers.Remove(speakerId);
        }

        if (sessionId == _activeSessionId)
        {
            RefreshActiveTypingUI();
            KeepTypingIndicatorAtBottom();
            if (isTyping) ScrollToBottom();
        }
    }

    private void RefreshActiveTypingUI()
    {
        if (typingIndicatorUI == null) return;

        _channelTypingUsers.TryGetValue(_activeSessionId, out var activeTypers);
        typingIndicatorUI.UpdateTypers(activeTypers, characterDatabase);
    }

    private void KeepTypingIndicatorAtBottom()
    {
        if (typingIndicatorUI != null)
            typingIndicatorUI.transform.SetAsLastSibling();
    }

    private void HandleSessionSwitched(string newSessionId)
    {
        _activeSessionId = newSessionId;

        RecycleAllItems();
        _windowStart = -1;
        _windowEnd = -1;

        if (!_channelHistories.TryGetValue(newSessionId, out var historyList))
        {
            historyList = new List<ChatMessageRecord>();
            _channelHistories[newSessionId] = historyList;
        }

        // 切换频道时直接计算窗口并滚到底部（不会再一次性 Instantiate 全部 800 条）
        UpdateVisibleWindow(force: true, jumpToBottom: true);

        RefreshActiveTypingUI();
        KeepTypingIndicatorAtBottom();
        ScrollToBottom();
    }

    private void UpdateVisibleWindow(bool force, bool jumpToBottom = false)
    {
        if (messageContainer == null || chatScrollRect == null || messageItemPrefab == null) return;

        if (!_channelHistories.TryGetValue(_activeSessionId, out var historyList) || historyList.Count == 0)
        {
            RecycleAllItems();
            if (_topSpacer != null) _topSpacer.preferredHeight = 0f;
            if (_bottomSpacer != null) _bottomSpacer.preferredHeight = 0f;
            _windowStart = -1;
            _windowEnd = -1;
            return;
        }

        var heightCache = GetOrCreateHeightCache(_activeSessionId);
        int count = historyList.Count;
        float viewportHeight = chatScrollRect.viewport != null ? chatScrollRect.viewport.rect.height : 800f;

        int newStart;
        int newEnd;

        if (jumpToBottom)
        {
            // 切换频道或刚进游戏时，直接渲染末尾的一批消息
            newEnd = count - 1;
            newStart = Mathf.Max(0, count - (bufferCount * 2 + 12));
        }
        else
        {
            float scrollTop = Mathf.Max(0f, messageContainer.anchoredPosition.y);
            float scrollBottom = scrollTop + viewportHeight;

            float accY = 0f;
            int firstVisible = 0;
            int lastVisible = count - 1;
            bool foundFirst = false;

            for (int i = 0; i < count; i++)
            {
                float h = GetCachedHeight(heightCache, i);
                if (!foundFirst && accY + h >= scrollTop)
                {
                    firstVisible = i;
                    foundFirst = true;
                }
                if (accY > scrollBottom)
                {
                    lastVisible = i;
                    break;
                }
                accY += h + itemSpacing;
            }

            newStart = Mathf.Max(0, firstVisible - bufferCount);
            newEnd = Mathf.Min(count - 1, lastVisible + bufferCount);
        }

        if (!force && newStart == _windowStart && newEnd == _windowEnd)
            return;

        // 1. 回收滑出区间的新/旧 Prefab，并顺手记录它们的真实高度
        var toRecycle = new List<int>();
        foreach (var kv in _activeIndexedItems)
        {
            if (kv.Key < newStart || kv.Key > newEnd)
            {
                if (kv.Value != null)
                {
                    float realH = kv.Value.GetComponent<RectTransform>().rect.height;
                    if (realH > 1f) heightCache[kv.Key] = realH;
                }
                toRecycle.Add(kv.Key);
            }
        }

        foreach (int idx in toRecycle)
        {
            var item = _activeIndexedItems[idx];
            if (item != null)
            {
                item.gameObject.SetActive(false);
                _itemPool.Enqueue(item);
            }
            if (idx >= 0 && idx < count && !string.IsNullOrEmpty(historyList[idx].messageId))
            {
                _activeItemViews.Remove(historyList[idx].messageId);
            }
            _activeIndexedItems.Remove(idx);
        }

        // 2. 为新进入区间的索引从对象池取（或新创建）Prefab 并绑定数据
        for (int i = newStart; i <= newEnd; i++)
        {
            if (!_activeIndexedItems.ContainsKey(i))
            {
                ChatMessageItemUI item = GetOrCreatePooledItem();
                item.gameObject.SetActive(true);

                bool isGrouped = (i > 0) && IsSameSpeakerBurst(historyList[i - 1], historyList[i]);
                BindMessageBubble(item, historyList[i], isGrouped);

                _activeIndexedItems[i] = item;
                if (!string.IsNullOrEmpty(historyList[i].messageId))
                    _activeItemViews[historyList[i].messageId] = item;
            }
        }

        // 3. 严格排序 Sibling：TopSpacer -> 可见消息 -> BottomSpacer -> TypingIndicatorUI
        int sibling = 0;
        if (_topSpacer != null) _topSpacer.transform.SetSiblingIndex(sibling++);
        for (int i = newStart; i <= newEnd; i++)
        {
            if (_activeIndexedItems.TryGetValue(i, out var item) && item != null)
                item.transform.SetSiblingIndex(sibling++);
        }
        if (_bottomSpacer != null) _bottomSpacer.transform.SetSiblingIndex(sibling++);
        if (typingIndicatorUI != null) typingIndicatorUI.transform.SetSiblingIndex(sibling);

        // 4. 更新上下占位块高度
        float topH = 0f;
        for (int i = 0; i < newStart; i++)
            topH += GetCachedHeight(heightCache, i) + itemSpacing;

        float bottomH = 0f;
        for (int i = newEnd + 1; i < count; i++)
            bottomH += GetCachedHeight(heightCache, i) + itemSpacing;

        if (_topSpacer != null) _topSpacer.preferredHeight = topH;
        if (_bottomSpacer != null) _bottomSpacer.preferredHeight = bottomH;

        _windowStart = newStart;
        _windowEnd = newEnd;
    }

    private void BindMessageBubble(ChatMessageItemUI itemUI, ChatMessageRecord record, bool isGrouped)
    {
        CharacterProfileSO profile = characterDatabase.GetProfile(record.senderId);

        if (record.isRecalled)
        {
            itemUI.SetupAsRecalled(profile);
        }
        else if (record.senderId == "system" || record.messageType == "system")
        {
            itemUI.SetupAsSystem(record.contentKeyOrText, characterDatabase);
        }
        else if (record.messageType == "sticker")
        {
            string timeText = FormatUnixToHHMM(record.timestamp);
            var stickerEntry = stickerDatabase != null ? stickerDatabase.GetSticker(record.contentKeyOrText) : null;
            itemUI.SetupAsSticker(profile, timeText, stickerEntry, isGrouped);
        }
        else if (record.messageType == "code")
        {
            string timeText = FormatUnixToHHMM(record.timestamp);
            itemUI.SetupAsCode(profile, timeText, record.contentKeyOrText, isGrouped);
        }
        else
        {
            string timeText = FormatUnixToHHMM(record.timestamp);
            itemUI.Setup(profile, timeText, record.contentKeyOrText, isGrouped);
        }
    }

    private ChatMessageItemUI GetOrCreatePooledItem()
    {
        while (_itemPool.Count > 0)
        {
            var pooled = _itemPool.Dequeue();
            if (pooled != null) return pooled;
        }
        return Instantiate(messageItemPrefab, messageContainer);
    }

    private void RecycleAllItems()
    {
        foreach (var kv in _activeIndexedItems)
        {
            if (kv.Value != null)
            {
                kv.Value.gameObject.SetActive(false);
                _itemPool.Enqueue(kv.Value);
            }
        }
        _activeIndexedItems.Clear();
        _activeItemViews.Clear();
    }

    private Dictionary<int, float> GetOrCreateHeightCache(string sessionId)
    {
        if (!_channelHeightCaches.TryGetValue(sessionId, out var cache))
        {
            cache = new Dictionary<int, float>();
            _channelHeightCaches[sessionId] = cache;
        }
        return cache;
    }

    private float GetCachedHeight(Dictionary<int, float> cache, int index)
    {
        return cache.TryGetValue(index, out float h) && h > 1f ? h : estimatedItemHeight;
    }

    private bool IsSameSpeakerBurst(ChatMessageRecord prev, ChatMessageRecord curr)
    {
        if (prev.isRecalled || curr.isRecalled) return false;
        if (prev.senderId != curr.senderId) return false;
        if (prev.senderId == "system" || curr.senderId == "system") return false;
        return (curr.timestamp - prev.timestamp) <= groupMessageThresholdSeconds;
    }

    private string FormatUnixToHHMM(long unixSeconds)
    {
        DateTimeOffset dto = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime();
        return dto.ToString("HH:mm");
    }

    private void ScrollToBottom()
    {
        if (chatScrollRect == null) return;
        if (_scrollCoroutine != null) StopCoroutine(_scrollCoroutine);
        _scrollCoroutine = StartCoroutine(ScrollToBottomNextFrame());
    }

    private IEnumerator ScrollToBottomNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        chatScrollRect.verticalNormalizedPosition = 0f;
        UpdateVisibleWindow(force: false);
        _scrollCoroutine = null;
    }
}