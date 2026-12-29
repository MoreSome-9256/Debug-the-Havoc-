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

    [Header("额外新增：用于动态切换 CSV 横向滚动 vs MD 自动换行")]
    [SerializeField] private ContentSizeFitter contentSizeFitter;
    [SerializeField] private RectTransform viewportRect;

    private RectTransform _windowRect;
    private Tween _activeTween;

    private string _currentFileId;

    private void Awake()
    {
        if (windowRoot == null)
            windowRoot = gameObject;

        _windowRect = windowRoot.GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = windowRoot.GetComponent<CanvasGroup>();

        if (contentSizeFitter == null && contentRect != null)
            contentSizeFitter = contentRect.GetComponent<ContentSizeFitter>();

        if (viewportRect == null && scrollView != null)
            viewportRect = scrollView.viewport;

        if (btnClose != null)
            btnClose.onClick.AddListener(Close);
    }

    public void Open(string fileName, string content, string fileId = null)
    {
        if (txtTitle != null)
            txtTitle.text = fileName;

        _currentFileId = fileId;

        bool isCsv = fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
        bool isMd = fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase);

        // 1. 先激活窗口，确保 viewportRect.rect.width 能拿到真实宽度
        _activeTween?.Kill();
        windowRoot.SetActive(true);

        // 2. 动态切换横向 Fit 模式（治本解决 MD 不换行的问题！）
        if (contentSizeFitter != null && contentRect != null)
        {
            if (isCsv)
            {
                // CSV：允许无限向右撑宽，关闭自动换行，配合横向滚动条
                contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                if (txtContent != null) txtContent.enableWordWrapping = false;
            }
            else
            {
                // MD / 文本：锁死宽度等于 Viewport 宽度，开启自动换行
                contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                float targetWidth = viewportRect != null ? viewportRect.rect.width : 800f;
                contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
                if (txtContent != null) txtContent.enableWordWrapping = true;
            }
        }

        // 3. 渲染文本内容
        // 3. 渲染文本内容
        if (txtContent != null)
        {
            if (isMd)
            {
                // Markdown：隐藏单个模板文本，改用动态块拼出 VS Code 风格排版和表格
                txtContent.gameObject.SetActive(false);
                RenderMarkdownBlocks(content);
            }
            else
            {
                // CSV / 普通文本：清掉上次的 MD 动态块，显示回原本的 txtContent
                ClearDynamicBlocks();
                txtContent.gameObject.SetActive(true);
                txtContent.text = isCsv ? FormatCsvTable(content) : content;
            }
        }

        // 4. 强制刷新排版并复位滚动条
        if (contentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        if (scrollView != null)
        {
            scrollView.verticalNormalizedPosition = 1f;
            scrollView.horizontalNormalizedPosition = 0f;
        }

        // 5. 展开动画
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

        if (!string.IsNullOrEmpty(_currentFileId) && InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.NotifyFileClosed(_currentFileId);
            _currentFileId = null;
        }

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

    // 1. 记录动态生成的子物体，每次 Open() 前清掉重新渲染
    private readonly List<GameObject> _dynamicBlocks = new List<GameObject>();

    private void ClearDynamicBlocks()
    {
        foreach (var go in _dynamicBlocks)
        {
            if (go != null) Destroy(go);
        }
        _dynamicBlocks.Clear();
    }

    private void RenderMarkdownBlocks(string rawMd)
    {
        ClearDynamicBlocks();
        if (string.IsNullOrEmpty(rawMd) || contentRect == null || txtContent == null) return;

        string[] lines = rawMd.Replace("\r\n", "\n").Split('\n');
        var textBuffer = new StringBuilder();
        var tableBuffer = new List<string>();
        bool inCodeBlock = false;

        void FlushText()
        {
            if (textBuffer.Length == 0) return;
            CreateTextBlock(textBuffer.ToString().TrimEnd('\n'));
            textBuffer.Clear();
        }

        void FlushTable()
        {
            if (tableBuffer.Count == 0) return;
            CreateVsCodeTable(tableBuffer);
            tableBuffer.Clear();
        }

        foreach (string rawLine in lines)
        {
            string trimmed = rawLine.Trim();

            // 收集表格行
            if (!inCodeBlock && trimmed.StartsWith("|") && trimmed.IndexOf('|', 1) > 0)
            {
                FlushText();
                tableBuffer.Add(trimmed);
                continue;
            }
            else if (tableBuffer.Count > 0)
            {
                FlushTable();
            }

            // 代码块
            if (trimmed.StartsWith("```"))
            {
                inCodeBlock = !inCodeBlock;
                textBuffer.AppendLine(inCodeBlock
                    ? "<color=#6E7E8C>--- code ---</color>"
                    : "<color=#6E7E8C>------------</color>");
                continue;
            }

            if (inCodeBlock)
            {
                textBuffer.AppendLine($"<color=#7CE38B>  {rawLine}</color>");
                continue;
            }

            if (string.IsNullOrEmpty(trimmed))
            {
                textBuffer.AppendLine();
                continue;
            }

            // 分隔线 ---（直接画 1px 真实细线，比字符更好看）
            if (trimmed == "---" || trimmed == "***")
            {
                FlushText();
                CreateDividerLine(new Color(1f, 1f, 1f, 0.14f), 1f, 8f);
                continue;
            }

            // 标题
            if (trimmed.StartsWith("### "))
            {
                textBuffer.AppendLine($"<size=110%><color=#64D2FF><b>{FormatInlineMarkdown(trimmed.Substring(4))}</b></color></size>");
                continue;
            }
            if (trimmed.StartsWith("## "))
            {
                FlushText();
                CreateTextBlock($"<size=122%><color=#FFD166><b>{FormatInlineMarkdown(trimmed.Substring(3))}</b></color></size>");
                CreateDividerLine(new Color(1f, 1f, 1f, 0.18f), 1f, 4f);
                continue;
            }
            if (trimmed.StartsWith("# "))
            {
                FlushText();
                CreateTextBlock($"<size=132%><color=#FF9E44><b>{FormatInlineMarkdown(trimmed.Substring(2))}</b></color></size>");
                CreateDividerLine(new Color(1f, 0.62f, 0.27f, 0.55f), 2f, 6f);
                continue;
            }

            // 引用 / 列表 / 正文
            if (trimmed.StartsWith("> "))
            {
                textBuffer.AppendLine($"<color=#B8C7D4><i>{FormatInlineMarkdown(trimmed.Substring(2))}</i></color>");
            }
            else if (trimmed.StartsWith("- ") || trimmed.StartsWith("* "))
            {
                textBuffer.AppendLine($"<color=#FF9E44>  •</color> <color=#E6EDF3>{FormatInlineMarkdown(trimmed.Substring(2))}</color>");
            }
            else
            {
                var olMatch = System.Text.RegularExpressions.Regex.Match(trimmed, @"^(\d+\.)\s+(.*)$");
                if (olMatch.Success)
                    textBuffer.AppendLine($"<color=#FF9E44>  {olMatch.Groups[1].Value}</color> <color=#E6EDF3>{FormatInlineMarkdown(olMatch.Groups[2].Value)}</color>");
                else
                    textBuffer.AppendLine($"<color=#E6EDF3>{FormatInlineMarkdown(rawLine)}</color>");
            }
        }

        FlushText();
        FlushTable();
    }

    /// <summary>
    /// 复刻你现有的 txtContent 样式生成普通文本段落
    /// </summary>
    private void CreateTextBlock(string richText)
    {
        var go = Instantiate(txtContent.gameObject, contentRect);
        go.name = "MD_TextBlock";
        go.SetActive(true);

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = richText;
        tmp.enableWordWrapping = true;

        _dynamicBlocks.Add(go);
    }

    /// <summary>
    /// 创建 1px / 2px 的真实水平分隔线（参考 VS Code 预览）
    /// </summary>
    private void CreateDividerLine(Color color, float thickness = 2f, float verticalMargin = 6f)
    {
        var wrapper = new GameObject("MD_Divider", typeof(RectTransform), typeof(LayoutElement));
        wrapper.transform.SetParent(contentRect, false);

        var le = wrapper.GetComponent<LayoutElement>();
        le.minHeight = thickness + verticalMargin * 2f;
        le.preferredHeight = thickness + verticalMargin * 2f;
        le.flexibleWidth = 1f; // 强制撑满父容器宽度

        var lineGo = new GameObject("Line", typeof(RectTransform), typeof(Image));
        lineGo.transform.SetParent(wrapper.transform, false);

        var img = lineGo.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        var rt = lineGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.offsetMin = new Vector2(0f, -thickness * 0.5f);
        rt.offsetMax = new Vector2(0f, thickness * 0.5f);

        _dynamicBlocks.Add(wrapper);
    }

    /// <summary>
    /// 生成 VS Code 风格的极简无竖线表格（严格按比例对齐列宽 + 清晰横线分隔）
    /// </summary>
    private void CreateVsCodeTable(List<string> tableLines)
    {
        var rows = new List<string[]>();
        foreach (string line in tableLines)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^\|?[\s:\-]+\|[\s:\-|]+\|?$"))
                continue;
            var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            rows.Add(cells);
        }
        if (rows.Count == 0) return;

        int colCount = rows.Max(r => r.Length);

        for (int r = 0; r < rows.Count; r++)
        {
            var rowGo = new GameObject($"MD_TableRow_{r}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(contentRect, false);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20f;
            hlg.padding = new RectOffset(4, 4, 8, 8);
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;   // 关键：强制按 flexibleWidth 分配剩余空间
            hlg.childForceExpandHeight = false;

            bool isHeader = (r == 0);
            for (int c = 0; c < colCount; c++)
            {
                string rawCell = c < rows[r].Length ? rows[r][c] : "";
                string formatted = FormatInlineMarkdown(rawCell);
                if (isHeader)
                    formatted = $"<color=#FFFFFF><b>{formatted}</b></color>";
                else if (c == 0)
                    formatted = $"<color=#E6EDF3><b>{formatted}</b></color>";
                else
                    formatted = $"<color=#D0D7DE>{formatted}</color>";

                var cellGo = Instantiate(txtContent.gameObject, rowGo.transform);
                cellGo.name = $"Cell_{c}";
                cellGo.SetActive(true);

                var tmp = cellGo.GetComponent<TextMeshProUGUI>();
                tmp.text = formatted;
                tmp.enableWordWrapping = true;

                // 关键：preferredWidth 归零 + flexibleWidth 设比例，确保每一行每一列的左边缘完全对齐
                var cellLe = cellGo.GetComponent<LayoutElement>() ?? cellGo.AddComponent<LayoutElement>();
                cellLe.minWidth = 0f;
                cellLe.preferredWidth = 0f;
                cellLe.flexibleWidth = (c == 0) ? 1f : 2.1f;
            }

            _dynamicBlocks.Add(rowGo);

            // 表头底下加亮一点的横线，数据行底下加清晰淡横线
            if (isHeader)
                CreateDividerLine(new Color(1f, 1f, 1f, 0.45f), 1.5f, 2f);
            else
                CreateDividerLine(new Color(1f, 1f, 1f, 0.16f), 1f, 2f);
        }
    }

    /// <summary>
    /// 处理行内样式：**加粗**、*斜体* 和 `行内代码`
    /// </summary>
    private static string FormatInlineMarkdown(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        // **bold**
        text = System.Text.RegularExpressions.Regex.Replace(
            text, @"\*\*(.+?)\*\*", "<b><color=#FFFFFF>$1</color></b>");

        // *italic*（避开已经处理完的标签）
        text = System.Text.RegularExpressions.Regex.Replace(
            text, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "<i><color=#B8C7D4>$1</color></i>");

        // `code`
        text = System.Text.RegularExpressions.Regex.Replace(
            text, @"`([^`]+)`", "<color=#64D2FF>$1</color>");

        return text;
    }

    private void OnDestroy()
    {
        _activeTween?.Kill();
    }
}