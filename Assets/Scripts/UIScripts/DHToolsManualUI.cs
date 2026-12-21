using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class DHToolEntry
{
    public string id;             // 唯一标识，例如 "dh.ping"
    public string signature;      // 显示的函数签名，例如 "dh.ping()"
    [TextArea(1, 3)]
    public string descZh;         // 中文用途说明
    [TextArea(1, 3)]
    public string descEn;         // 英文用途说明（备用双语）
    public string exampleCode;    // 一键复制/插入的示例代码
    public bool unlockedByDefault;
}

public class DHToolsManualUI : MonoBehaviour
{
    public static DHToolsManualUI Instance { get; private set; }

    [Header("UI 引用（panelTools 内）")]
    [SerializeField] private RectTransform contentTools;     // ScrollView 的 Content
    [SerializeField] private DHToolItemUI toolItemPrefab;    // 工具卡片预制体
    [SerializeField] private TMP_InputField codeInputField;  // 可选：点击卡片时直接插进编辑器（留空则只复制）

    [Header("工具定义列表（可在 Inspector 直接编辑）")]
    [SerializeField]
    private List<DHToolEntry> tools = new List<DHToolEntry>
    {
        new DHToolEntry
        {
            id = "dh.ping",
            signature = "dh.ping()",
            descZh = "检测当前网关节点的路由延迟，返回毫秒数值。",
            descEn = "Measures gateway routing latency and returns ms.",
            exampleCode = "local delay = dh.ping()",
            unlockedByDefault = true
        },
        new DHToolEntry
        {
            id = "dh.write_banner",
            signature = "dh.write_banner(msg)",
            descZh = "向目标节点的状态面板写入文本（记得用英文双引号）。",
            descEn = "Writes a message to the target node's banner.",
            exampleCode = "dh.write_banner(\"Hello from DH!\")",
            unlockedByDefault = true
        }
    };

    private readonly HashSet<string> _unlockedIds = new HashSet<string>();

    private DHToolItemUI _currentExpandedItem;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        foreach (var t in tools)
        {
            if (t.unlockedByDefault)
                _unlockedIds.Add(t.id);
        }
    }

    private void Start()
    {
        RefreshUI();
    }

    /// <summary>
    /// 供 LuaTaskManager 或 Ink 对话事件随时调用以解锁新工具
    /// </summary>
    public void UnlockTool(string toolId)
    {
        if (string.IsNullOrEmpty(toolId) || _unlockedIds.Contains(toolId))
            return;

        _unlockedIds.Add(toolId);
        RefreshUI();
        Debug.Log($"[DHToolsManual] 已解锁新工具: {toolId}");
    }

    public void RefreshUI()
    {
        if (contentTools == null || toolItemPrefab == null) return;

        _currentExpandedItem = null;

        for (int i = contentTools.childCount - 1; i >= 0; i--)
        {
            Destroy(contentTools.GetChild(i).gameObject);
        }

        bool useEnglish = false;

        foreach (var entry in tools)
        {
            if (!_unlockedIds.Contains(entry.id)) continue;

            var item = Instantiate(toolItemPrefab, contentTools);
            string desc = useEnglish && !string.IsNullOrEmpty(entry.descEn)
                ? entry.descEn
                : entry.descZh;

            item.Setup(
                entry.signature,
                desc,
                entry.exampleCode,
                HandleItemExpandRequested,
                InsertOrNotify,
                startExpanded: false
            );
            // 初始化时直接无动画收起
            item.SetExpanded(false, immediate: true);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentTools);
    }

    private void HandleItemExpandRequested(DHToolItemUI clickedItem)
    {
        if (_currentExpandedItem == clickedItem) return;

        if (_currentExpandedItem != null)
        {
            _currentExpandedItem.SetExpanded(false, immediate: false);
        }

        _currentExpandedItem = clickedItem;
        _currentExpandedItem.SetExpanded(true, immediate: false);
    }

    private void InsertOrNotify(string snippet)
    {
        // 如果绑定了代码输入框，点击卡片顺便把示例追加到编辑器里（不想自动插入就留空 codeInputField）
        if (codeInputField != null && string.IsNullOrWhiteSpace(codeInputField.text))
        {
            codeInputField.text = snippet;
            codeInputField.onValueChanged?.Invoke(snippet);
        }
    }
}