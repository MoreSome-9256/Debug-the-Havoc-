using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;

public class LuaSyntaxHighlighter : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private TMP_InputField codeInputField;
    [SerializeField] private TMP_Text highlightOverlay;

    [Header("性能保护")]
    [SerializeField] private int maxHighlightLength = 4000;   // 超过 4000 字符放弃高亮，防卡死
    [SerializeField] private float debounceSeconds = 0.05f;   // 防抖延迟

    [Header("IDE 配色（赛博/黑客风）")]
    [SerializeField] private string keywordColor = "#FF9E44";  // 橙色：local, function, if, end, return...
    [SerializeField] private string dhApiColor = "#5CFF8D";  // 荧光绿：dh, dh.ping 等组织API
    [SerializeField] private string builtinColor = "#66D9EF";  // 青色：print, tostring, pairs...
    [SerializeField] private string stringColor = "#E6DB74";  // 浅黄："字符串"
    [SerializeField] private string numberColor = "#C792EA";  // 亮紫：数字 1, 2, 42
    [SerializeField] private string commentColor = "#6A737D";  // 灰暗：-- 注释

    // 单次正则扫描，按优先级匹配：注释 > 字符串 > dh.* > 关键字 > 内置函数 > 数字
    private static readonly Regex TokenRegex = new Regex(
        @"(?<comment>--[^\n]*)" +
        @"|(?<string>""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*')" +
        @"|(?<dh>\bdh(?:\.[a-zA-Z_]\w*)?\b)" +
        @"|(?<keyword>\b(?:and|break|do|else|elseif|end|false|for|function|goto|if|in|local|nil|not|or|repeat|return|then|true|until|while)\b)" +
        @"|(?<builtin>\b(?:print|tostring|tonumber|type|pairs|ipairs|table|string|math)\b)" +
        @"|(?<number>\b\d+(?:\.\d+)?\b)",
        RegexOptions.Compiled
    );

    private Coroutine _highlightCoroutine;

    private void Awake()
    {
        if (codeInputField != null)
        {
            // 确保输入层本身不解析富文本，且文字透明但保留光标
            codeInputField.richText = false;
            if (codeInputField.textComponent != null)
            {
                var c = codeInputField.textComponent.color;
                codeInputField.textComponent.color = new Color(c.r, c.g, c.b, 0f);
            }

            codeInputField.onValueChanged.AddListener(RequestHighlight);
        }

        if (highlightOverlay != null)
        {
            highlightOverlay.richText = true;
            highlightOverlay.raycastTarget = false;
        }
    }

    private void Start()
    {
        if (codeInputField != null)
            UpdateHighlight(codeInputField.text);
    }

    private void OnDestroy()
    {
        if (codeInputField != null)
            codeInputField.onValueChanged.RemoveListener(RequestHighlight);
    }

    private void RequestHighlight(string rawCode)
    {
        if (_highlightCoroutine != null)
            StopCoroutine(_highlightCoroutine);

        _highlightCoroutine = StartCoroutine(DelayedHighlight(rawCode));
    }

    private IEnumerator DelayedHighlight(string rawCode)
    {
        yield return new WaitForSecondsRealtime(debounceSeconds);
        UpdateHighlight(rawCode);
        _highlightCoroutine = null;
    }

    public void UpdateHighlight(string rawCode)
    {
        if (highlightOverlay == null) return;

        if (string.IsNullOrEmpty(rawCode))
        {
            highlightOverlay.text = "";
            return;
        }

        // 先转义 TMP 的尖括号，防止玩家写了 "<" 或 ">" 被当成富文本标签吃掉
        string escaped = rawCode.Replace("<", "<noparse><</noparse>");

        // 长度熔断：超过上限直接显示纯文本，避免正则 + 大量富文本标签卡死主线程
        if (rawCode.Length > maxHighlightLength)
        {
            highlightOverlay.text = escaped;
            return;
        }

        string highlighted = TokenRegex.Replace(escaped, match =>
        {
            if (match.Groups["comment"].Success)
                return $"<color={commentColor}>{match.Value}</color>";
            if (match.Groups["string"].Success)
                return $"<color={stringColor}>{match.Value}</color>";
            if (match.Groups["dh"].Success)
                return $"<color={dhApiColor}>{match.Value}</color>";
            if (match.Groups["keyword"].Success)
                return $"<color={keywordColor}>{match.Value}</color>";
            if (match.Groups["builtin"].Success)
                return $"<color={builtinColor}>{match.Value}</color>";
            if (match.Groups["number"].Success)
                return $"<color={numberColor}>{match.Value}</color>";

            return match.Value;
        });

        highlightOverlay.text = highlighted;
    }
}