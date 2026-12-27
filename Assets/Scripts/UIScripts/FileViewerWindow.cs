using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FileViewerWindow : MonoBehaviour
{
    [Header("窗口根物体（留空则默认当前物体）")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("UI 引用")]
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private ScrollRect scrollView;
    [SerializeField] private RectTransform contentRect;
    [SerializeField] private TextMeshProUGUI txtContent;
    [SerializeField] private Button btnClose;

    [Header("展开/收起动画")]
    [SerializeField] private float openDuration = 0.22f;
    [SerializeField] private float closeDuration = 0.16f;

    private RectTransform _windowRect;
    private Tween _activeTween;

    private void Awake()
    {
        if (windowRoot == null)
            windowRoot = gameObject;

        _windowRect = windowRoot.GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = windowRoot.GetComponent<CanvasGroup>();

        if (btnClose != null)
            btnClose.onClick.AddListener(Close);
    }

    public void Open(string fileName, string content)
    {
        if (txtTitle != null)
            txtTitle.text = fileName;

        if (txtContent != null)
        {
            bool isCsv = fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
            txtContent.text = isCsv ? FormatCsvTable(content) : content;
        }

        _activeTween?.Kill();
        windowRoot.SetActive(true);

        if (contentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        if (scrollView != null)
        {
            scrollView.verticalNormalizedPosition = 1f;
            scrollView.horizontalNormalizedPosition = 0f; // 表格从最左列开始看
        }

        if (_windowRect != null)
            _windowRect.localScale = new Vector3(0.8f, 0.8f, 1f);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
        }

        var seq = DOTween.Sequence().SetUpdate(true);
        if (_windowRect != null)
            seq.Join(_windowRect.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack));
        if (canvasGroup != null)
            seq.Join(canvasGroup.DOFade(1f, openDuration * 0.8f).SetEase(Ease.OutQuad));

        _activeTween = seq;
    }

    public void Close()
    {
        if (windowRoot == null || !windowRoot.activeSelf) return;

        _activeTween?.Kill();

        if (canvasGroup != null)
            canvasGroup.blocksRaycasts = false;

        var seq = DOTween.Sequence().SetUpdate(true);
        if (_windowRect != null)
            seq.Join(_windowRect.DOScale(new Vector3(0.85f, 0.85f, 1f), closeDuration).SetEase(Ease.InBack));
        if (canvasGroup != null)
            seq.Join(canvasGroup.DOFade(0f, closeDuration).SetEase(Ease.InQuad));

        seq.OnComplete(() => windowRoot.SetActive(false));
        _activeTween = seq;
    }

    /// <summary>
    /// 计算字符串在等宽环境下的显示宽度（ASCII 算 1，中文/全角字符算 2）
    /// </summary>
    private static int GetDisplayWidth(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int width = 0;
        foreach (char ch in s)
        {
            width += ch > 127 ? 2 : 1;
        }
        return width;
    }

    /// <summary>
    /// 按显示宽度在右侧补空格
    /// </summary>
    private static string PadRightDisplay(string s, int targetWidth)
    {
        int current = GetDisplayWidth(s);
        int pad = Math.Max(0, targetWidth - current);
        return s + new string(' ', pad);
    }

    private static string FormatCsvTable(string rawCsv)
    {
        if (string.IsNullOrEmpty(rawCsv)) return string.Empty;

        string[] lines = rawCsv.Replace("\r\n", "\n").Split('\n');
        var commentLines = new List<string>();
        var rows = new List<string[]>();

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith("#"))
            {
                commentLines.Add(line);
            }
            else
            {
                rows.Add(line.Split(',').Select(c => c.Trim()).ToArray());
            }
        }

        var sb = new StringBuilder();

        // 1. 首行注释提亮
        foreach (string comment in commentLines)
        {
            sb.AppendLine($"<color=#B8C7D4>{comment}</color>");
        }
        if (commentLines.Count > 0) sb.AppendLine();

        if (rows.Count == 0) return sb.ToString();

        // 2. 按显示宽度计算每列最大宽度（多留 2 格呼吸感）
        int colCount = rows.Max(r => r.Length);
        int[] colWidths = new int[colCount];
        for (int c = 0; c < colCount; c++)
        {
            colWidths[c] = rows.Max(r => c < r.Length ? GetDisplayWidth(r[c]) : 0) + 2;
        }

        // 3. 表头（亮橙色）
        string[] header = rows[0];
        sb.Append("<color=#FF9E44>");
        for (int c = 0; c < colCount; c++)
        {
            string cell = c < header.Length ? header[c] : "";
            sb.Append(PadRightDisplay(cell, colWidths[c]));
            if (c < colCount - 1) sb.Append("| ");
        }
        sb.AppendLine("</color>");

        // 分隔线
        sb.Append("<color=#6E7E8C>");
        for (int c = 0; c < colCount; c++)
        {
            sb.Append(new string('-', colWidths[c]));
            if (c < colCount - 1) sb.Append("+-");
        }
        sb.AppendLine("</color>");

        // 4. 数据行
        for (int r = 1; r < rows.Count; r++)
        {
            string[] row = rows[r];
            for (int c = 0; c < colCount; c++)
            {
                string cell = c < row.Length ? row[c] : "";
                string padded = PadRightDisplay(cell, colWidths[c]);
                sb.Append(ColorizeCell(cell, padded, c));
                if (c < colCount - 1) sb.Append("<color=#6E7E8C>| </color>");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    /// <summary>
    /// 按列号和关键字给单元格上色（保持 PadRight 宽度不变）
    /// </summary>
    private static string ColorizeCell(string raw, string padded, int colIndex)
    {
        // 主键 / 学号列
        if (colIndex == 0)
            return $"<color=#64D2FF>{padded}</color>";

        // 异常 / 迟到 / 低专注度标红或标黄，正常标绿
        if (raw.Contains("LATE") || raw.Contains("LOW_ENGAGE"))
            return $"<color=#FF6B6B>{padded}</color>";
        if (raw.Contains("PRESENT") || raw == "HIGH")
            return $"<color=#7CE38B>{padded}</color>";
        if (raw == "NORMAL" || raw.Contains("idle:"))
            return $"<color=#FFD166>{padded}</color>";

        // 普通字段
        return $"<color=#E6EDF3>{padded}</color>";
    }

    private void OnDestroy()
    {
        _activeTween?.Kill();
    }
}