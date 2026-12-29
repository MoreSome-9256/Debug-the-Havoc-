using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// <summary>
/// 给 TMP_InputField 增加轻量级 Lua 代码编辑体验：
/// 1) Tab 键直接插入 4 个空格（不再出现 8 格宽的 \t）
/// 2) 回车自动继承上一行缩进，并在 do/then/else/function 结尾时自动多缩进 4 格
/// 3) 括号/引号自动成对补全、光标居中、闭合符自动跳过、成对退格删除
/// </summary>
public class LuaEditorEnhancer : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private string indentUnit = "    "; // 4 个标准空格

    [SerializeField] private DHAutocompleteController autocomplete;

    // 上一行末尾出现这些关键词时，回车后自动增加一级缩进
    private static readonly Regex IndentTriggerRegex = new Regex(
        @"(\bdo\b|\bthen\b|\belse\b|\brepeat\b|\bfunction\s*\([^)]*\)|\bfunction\s+[a-zA-Z_][\w\.:]*\s*\([^)]*\))\s*(--.*)?$",
        RegexOptions.Compiled);

    // 需要自动成对补全的字符映射
    private static readonly Dictionary<char, char> AutoPairs = new Dictionary<char, char>
    {
        { '(', ')' },
        { '[', ']' },
        { '{', '}' },
        { '"', '"' },
        { '\'', '\'' }
    };

    private static readonly HashSet<char> ClosingChars = new HashSet<char>
    {
        ')', ']', '}', '"', '\''
    };

    private bool _pendingAutoIndent = false;
    private bool _pendingPairClose = false;
    private char _pendingCloseChar = '\0';
    private bool _pendingSkipClosing = false;
    private bool _pendingBackspacePair = false;
    private char _lastLeftChar = '\0';
    private char _lastRightChar = '\0';

    private void Awake()
    {
        if (inputField == null)
            inputField = GetComponent<TMP_InputField>();

        if (inputField != null)
        {
            inputField.onValidateInput += HandleValidateInput;
        }
    }

    private void OnDestroy()
    {
        if (inputField != null)
        {
            inputField.onValidateInput -= HandleValidateInput;
        }
    }

    /// <summary>
    /// 拦截 Tab（避免插入 \t）以及括号/引号的成对补全与自动跳过
    /// </summary>
    private char HandleValidateInput(string text, int charIndex, char addedChar)
    {
        if (addedChar == '\t')
            return '\0';

        // 关键修复：粘贴 (Ctrl+V / Cmd+V) 时，跳过自动补全和闭合符跳过逻辑
        bool isPasting = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                         Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand) ||
                         Input.inputString.Length != 1;
        if (isPasting)
            return addedChar;

        // 1. 跳过闭合符
        if (ClosingChars.Contains(addedChar) && charIndex < text.Length && text[charIndex] == addedChar)
        {
            if (addedChar != '"' && addedChar != '\'' || charIndex == 0 || text[charIndex - 1] != '\\')
            {
                _pendingSkipClosing = true;
                return '\0';
            }
        }

        // 2. 自动补全
        if (AutoPairs.TryGetValue(addedChar, out char closeChar))
        {
            if ((addedChar == '"' || addedChar == '\'') && charIndex > 0 && text[charIndex - 1] == '\\')
                return addedChar;

            _pendingPairClose = true;
            _pendingCloseChar = closeChar;
        }

        return addedChar;
    }

    private void Update()
    {
        if (inputField == null || !inputField.isFocused) return;

        // 1. 拦截 Tab 键，直接插入 4 个空格
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (autocomplete != null && autocomplete.TryConsumeTab())
                return; // 补全弹窗开着时，Tab 用于补全，不再插入 4 个空格

            InsertAtCaret(indentUnit);
        }

        // 2. 监听回车键，标记 LateUpdate 执行自动缩进
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            _pendingAutoIndent = true;
        }

        // 3. 监听退格键：记录删之前的左右字符，用于成对删除 () / ""
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            string text = inputField.text ?? "";
            int caret = inputField.caretPosition;
            bool noSelection = inputField.selectionAnchorPosition == inputField.selectionFocusPosition;

            if (noSelection && caret > 0 && caret < text.Length)
            {
                _lastLeftChar = text[caret - 1];
                _lastRightChar = text[caret];
                if (AutoPairs.TryGetValue(_lastLeftChar, out char expectedClose) && expectedClose == _lastRightChar)
                {
                    _pendingBackspacePair = true;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (inputField == null) return;

        // 1. 处理右括号/引号自动跳过（光标右移一格）
        if (_pendingSkipClosing)
        {
            _pendingSkipClosing = false;
            int nextCaret = Mathf.Min((inputField.text ?? "").Length, inputField.caretPosition + 1);
            SetCaret(nextCaret);
        }

        // 2. 处理自动补全闭合符（在当前光标后插入闭合符，光标留在中间）
        if (_pendingPairClose)
        {
            _pendingPairClose = false;
            string text = inputField.text ?? "";
            int caret = Mathf.Clamp(inputField.caretPosition, 0, text.Length);

            inputField.text = text.Insert(caret, _pendingCloseChar.ToString());
            SetCaret(caret); // 光标保持在左、右符号正中间
            inputField.ForceLabelUpdate();
        }

        // 3. 处理成对退格删除
        if (_pendingBackspacePair)
        {
            _pendingBackspacePair = false;
            string text = inputField.text ?? "";
            int caret = inputField.caretPosition;
            if (caret >= 0 && caret < text.Length && text[caret] == _lastRightChar)
            {
                inputField.text = text.Remove(caret, 1);
                SetCaret(caret);
                inputField.ForceLabelUpdate();
            }
        }

        // 4. 处理回车自动缩进
        if (_pendingAutoIndent)
        {
            _pendingAutoIndent = false;
            ApplyAutoIndent();
        }
    }

    private void ApplyAutoIndent()
    {
        string text = inputField.text ?? "";
        int caret = inputField.caretPosition;

        if (caret <= 0 || caret > text.Length || text[caret - 1] != '\n')
            return;

        int prevLineEnd = caret - 1;
        int prevLineStart = prevLineEnd > 0
            ? text.LastIndexOf('\n', prevLineEnd - 1) + 1
            : 0;

        string prevLine = text.Substring(prevLineStart, prevLineEnd - prevLineStart);
        string currentIndent = GetLeadingSpaces(prevLine);

        if (IndentTriggerRegex.IsMatch(prevLine))
        {
            currentIndent += indentUnit;
        }

        if (!string.IsNullOrEmpty(currentIndent))
        {
            inputField.text = text.Insert(caret, currentIndent);
            SetCaret(caret + currentIndent.Length);
            inputField.ForceLabelUpdate();
        }
    }

    private void InsertAtCaret(string str)
    {
        string text = inputField.text ?? "";
        int start = Mathf.Min(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);
        int end = Mathf.Max(inputField.selectionAnchorPosition, inputField.selectionFocusPosition);

        start = Mathf.Clamp(start, 0, text.Length);
        end = Mathf.Clamp(end, 0, text.Length);

        inputField.text = text.Remove(start, end - start).Insert(start, str);
        SetCaret(start + str.Length);
        inputField.ForceLabelUpdate();
    }

    private void SetCaret(int pos)
    {
        inputField.caretPosition = pos;
        inputField.selectionAnchorPosition = pos;
        inputField.selectionFocusPosition = pos;
    }

    private static string GetLeadingSpaces(string line)
    {
        int i = 0;
        while (i < line.Length && (line[i] == ' ' || line[i] == '\t'))
            i++;
        return line.Substring(0, i).Replace("\t", "    ");
    }
}