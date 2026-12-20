using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class CodeHistoryEntry
{
    public string timestamp;   // 例如 "23:14:05"
    public string code;        // 当时提交的完整 Lua 代码
    public bool isSuccess;     // 运行是否成功
    public string taskTag;     // 可选：当时激活的任务ID或状态
}

public class LuaCodeHistoryManager : MonoBehaviour
{
    [Header("历史设置")]
    [SerializeField] private int maxHistoryCount = 30;
    [SerializeField] private bool skipConsecutiveDuplicates = true;

    [Header("UI 引用（挂在 Panel_History 内）")]
    [SerializeField] private Transform listContainer;          // ScrollView 的 Content
    [SerializeField] private CodeHistoryItemUI itemPrefab;     // 单条历史记录预制体
    [SerializeField] private Button clearHistoryButton;        // 可选：清空历史按钮
    [SerializeField] private TMP_InputField codeInputField;    // 点击条目后回填的目标输入框
    [SerializeField] private LuaSyntaxHighlighter highlighter; // 可选：回填后顺便刷一下高亮

    // 内存中的历史记录（索引 0 为最新）
    private readonly List<CodeHistoryEntry> _entries = new List<CodeHistoryEntry>();

    public IReadOnlyList<CodeHistoryEntry> Entries => _entries;

    private void Awake()
    {
        if (clearHistoryButton != null)
        {
            clearHistoryButton.onClick.AddListener(ClearHistory);
        }
    }

    /// <summary>
    /// 供 CodeEditorPrototypeUI 在每次点 RUN 时调用
    /// </summary>
    public void Record(string code, bool isSuccess, string taskTag = "")
    {
        if (string.IsNullOrWhiteSpace(code)) return;

        // 连续提交完全一样的代码时，不重复刷屏，只更新最新一条的时间和状态
        if (skipConsecutiveDuplicates && _entries.Count > 0 && _entries[0].code == code)
        {
            _entries[0].timestamp = DateTime.Now.ToString("HH:mm:ss");
            _entries[0].isSuccess = isSuccess;
            _entries[0].taskTag = taskTag;
            RefreshUI();
            return;
        }

        var entry = new CodeHistoryEntry
        {
            timestamp = DateTime.Now.ToString("HH:mm:ss"),
            code = code,
            isSuccess = isSuccess,
            taskTag = taskTag
        };

        _entries.Insert(0, entry);

        // 超过上限时移除最旧的
        if (_entries.Count > maxHistoryCount)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        RefreshUI();
    }

    public void ClearHistory()
    {
        _entries.Clear();
        RefreshUI();
    }

    public void RestoreCode(string code)
    {
        if (codeInputField == null) return;

        codeInputField.text = code;
        // 主动触发一次高亮刷新
        if (highlighter != null)
        {
            highlighter.UpdateHighlight(code);
        }
    }

    private void RefreshUI()
    {
        if (listContainer == null || itemPrefab == null) return;

        // 简单重建列表（上限 30 条，性能完全无压力）
        for (int i = listContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(listContainer.GetChild(i).gameObject);
        }

        foreach (var entry in _entries)
        {
            var item = Instantiate(itemPrefab, listContainer);
            item.Setup(entry, () => RestoreCode(entry.code));
        }
    }
}