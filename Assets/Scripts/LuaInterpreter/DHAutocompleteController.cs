using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// <summary>
/// 轻量级 dh.* 函数自动补全弹窗（配合 LuaEditorEnhancer 使用）
/// </summary>
public class DHAutocompleteController : MonoBehaviour
{
    [Serializable]
    public struct ApiEntry
    {
        public string Name;      // 如 "fetch_index"
        public string Insert;    // 补全后插入的文本，如 "fetch_index()"
        public int CaretOffset;  // 插入后光标相对末尾的回退格数（比如 "download()" 回退 1 格到括号里）
        public string Hint;      // 右侧简短参数/返回值提示
    }

    [Header("UI 引用")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private RectTransform popupRect;
    [SerializeField] private TextMeshProUGUI txtItems;
    [SerializeField] private RectTransform highlightBar;

    [Header("外观偏移")]
    [SerializeField] private Vector2 caretOffset = new Vector2(0f, -24f);

    // 与 DHApiLibrary.cs 保持一致的 API 清单
    private static readonly ApiEntry[] ApiList = new[]
    {
        new ApiEntry { Name = "ping",         Insert = "ping()",         CaretOffset = 1, Hint = "(target) -> ms" },
        new ApiEntry { Name = "write_banner", Insert = "write_banner()", CaretOffset = 1, Hint = "(msg) -> bool" },
        new ApiEntry { Name = "fetch_index",  Insert = "fetch_index()",  CaretOffset = 0, Hint = "() -> table" },
        new ApiEntry { Name = "download",     Insert = "download()",     CaretOffset = 1, Hint = "(file) -> string" },
        new ApiEntry { Name = "upload_loot",  Insert = "upload_loot()",  CaretOffset = 1, Hint = "(data) -> bool" },
    };

    // 匹配光标前的 dh.xxx（允许只打了 "dh."）
    private static readonly Regex TriggerRegex = new Regex(@"\bdh\.([a-zA-Z_]*)$", RegexOptions.Compiled);

    private readonly List<ApiEntry> _matches = new List<ApiEntry>();
    private int _selectedIndex = 0;
    private int _replaceStart = 0;
    private int _replaceLength = 0;

    private int _lockedCaretPos = -1;
    private bool _restoreCaretThisFrame = false;

    public bool IsPopupOpen => popupRect != null && popupRect.gameObject.activeSelf && _matches.Count > 0;

    private void Awake()
    {
        if (popupRect != null)
            popupRect.gameObject.SetActive(false);

        if (inputField != null)
        {
            inputField.onValueChanged.AddListener(_ => RefreshMatches());
        }
    }

    private void Update()
    {
        if (inputField == null || !inputField.isFocused)
        {
            Hide();
            return;
        }

        if (!IsPopupOpen) return;

        // 上下方向键切换高亮项（并标记本帧把光标锁回原位）
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            _selectedIndex = (_selectedIndex + 1) % _matches.Count;
            _restoreCaretThisFrame = true;
            RenderList();
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            _selectedIndex = (_selectedIndex - 1 + _matches.Count) % _matches.Count;
            RenderList();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            Hide();
        }
    }

    private void LateUpdate()
    {
        if (!_restoreCaretThisFrame || inputField == null) return;
        _restoreCaretThisFrame = false;

        if (_lockedCaretPos >= 0)
        {
            int pos = Mathf.Clamp(_lockedCaretPos, 0, (inputField.text ?? "").Length);
            inputField.caretPosition = pos;
            inputField.selectionAnchorPosition = pos;
            inputField.selectionFocusPosition = pos;
        }
    }

    /// <summary>
    /// 供 LuaEditorEnhancer 查询：如果当前弹窗开着，Tab 应该用来补全而不是缩进
    /// </summary>
    public bool TryConsumeTab()
    {
        if (!IsPopupOpen) return false;
        ApplySelected();
        return true;
    }

    private void RefreshMatches()
    {
        if (inputField == null || !inputField.isFocused)
        {
            Hide();
            return;
        }

        string text = inputField.text ?? "";
        int caret = Mathf.Clamp(inputField.caretPosition, 0, text.Length);
        string beforeCaret = text.Substring(0, caret);

        var match = TriggerRegex.Match(beforeCaret);
        if (!match.Success)
        {
            Hide();
            return;
        }

        string prefix = match.Groups[1].Value;
        _replaceStart = match.Groups[1].Index;
        _replaceLength = match.Groups[1].Length;

        _matches.Clear();
        foreach (var entry in ApiList)
        {
            if (string.IsNullOrEmpty(prefix) ||
                entry.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                _matches.Add(entry);
            }
        }

        if (_matches.Count == 0)
        {
            Hide();
            return;
        }

        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _matches.Count - 1);
        _lockedCaretPos = caret; // 记住当前光标位置
        ShowAndPosition(caret);
        RenderList();
    }

    private void ApplySelected()
    {
        if (_matches.Count == 0 || inputField == null) return;

        var entry = _matches[_selectedIndex];
        string text = inputField.text ?? "";

        int start = Mathf.Clamp(_replaceStart, 0, text.Length);
        int len = Mathf.Clamp(_replaceLength, 0, text.Length - start);

        string updated = text.Remove(start, len).Insert(start, entry.Insert);
        inputField.text = updated;

        int newCaret = start + entry.Insert.Length - entry.CaretOffset;
        inputField.caretPosition = newCaret;
        inputField.selectionAnchorPosition = newCaret;
        inputField.selectionFocusPosition = newCaret;
        inputField.ForceLabelUpdate();

        Hide();
    }

    private void RenderList()
    {
        if (txtItems == null) return;

        var sb = new StringBuilder();
        for (int i = 0; i < _matches.Count; i++)
        {
            var e = _matches[i];
            string mainPart = $"dh.{e.Name}".PadRight(18);
            string prefix = (i == _selectedIndex) ? "> " : "  ";

            if (i == _selectedIndex)
            {
                sb.AppendLine($"<color=#FFFFFF>{prefix}{mainPart}</color>  <color=#FFD166>{e.Hint}</color>");
            }
            else
            {
                sb.AppendLine($"<color=#D0D7DE>{prefix}{mainPart}</color>  <color=#6E7E8C>{e.Hint}</color>");
            }
        }

        txtItems.text = sb.ToString().TrimEnd('\n');
        txtItems.ForceMeshUpdate(); // 立刻更新 lineInfo，拿到真实行高

        UpdateHighlightBar();
    }

    private void UpdateHighlightBar()
    {
        if (highlightBar == null || txtItems == null) return;

        var textInfo = txtItems.textInfo;
        if (textInfo == null || _selectedIndex < 0 || _selectedIndex >= textInfo.lineCount)
        {
            highlightBar.gameObject.SetActive(false);
            return;
        }

        highlightBar.gameObject.SetActive(true);

        var lineInfo = textInfo.lineInfo[_selectedIndex];
        float lineHeight = lineInfo.lineHeight;
        float lineCenterY = (lineInfo.ascender + lineInfo.descender) * 0.5f;

        // 把文字坐标里的行中心转到 highlightBar 父物体（Popup_Autocomplete）的局部坐标
        Vector3 worldCenter = txtItems.transform.TransformPoint(new Vector3(0f, lineCenterY, 0f));
        Vector3 localCenter = highlightBar.parent.InverseTransformPoint(worldCenter);

        highlightBar.sizeDelta = new Vector2(highlightBar.sizeDelta.x, lineHeight);
        Vector3 pos = highlightBar.localPosition;
        pos.y = localCenter.y;
        highlightBar.localPosition = pos;
    }

    private void ShowAndPosition(int caretIndex)
    {
        if (popupRect == null || inputField == null || inputField.textComponent == null) return;

        popupRect.gameObject.SetActive(true);

        var textInfo = inputField.textComponent.textInfo;
        if (textInfo != null && textInfo.characterCount > 0)
        {
            int charIdx = Mathf.Clamp(caretIndex - 1, 0, textInfo.characterCount - 1);
            var cInfo = textInfo.characterInfo[charIdx];
            Vector3 localPos = new Vector3(cInfo.bottomRight.x, cInfo.descender, 0f);
            Vector3 worldPos = inputField.textComponent.transform.TransformPoint(localPos);

            popupRect.position = worldPos + (Vector3)caretOffset;
        }
    }

    private void Hide()
    {
        _matches.Clear();
        if (popupRect != null && popupRect.gameObject.activeSelf)
            popupRect.gameObject.SetActive(false);
    }
}