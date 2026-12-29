using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public class InfoPanelManager : MonoBehaviour
{
    public static InfoPanelManager Instance { get; private set; }

    [SerializeField] private CodeWindowController codeWindow;

    private class InfoBlock
    {
        public string Id;
        public string ReplaceTarget; // 若不为空，激活时会替换掉对应的旧块
        public string Content;
    }

    private string _currentDocId = "";
    private readonly List<string> _activeBlockIds = new List<string>();
    private readonly Dictionary<string, InfoBlock> _parsedBlocks = new Dictionary<string, InfoBlock>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Ink 事件入口：支持两种格式
    /// 1) "level2:target"  -> 保持当前文档，解锁/替换指定块（若换了文档ID则自动清空重置）
    /// 2) "level2:loot_header,roster_pending" -> 一次解锁多个块（用逗号分隔）
    /// </summary>
    public void ApplyEvent(string param, bool switchToInfoTab = true)
    {
        if (string.IsNullOrWhiteSpace(param)) return;

        string[] parts = param.Split(':');
        if (parts.Length < 2)
        {
            Debug.LogWarning($"[InfoPanelManager] 格式应为 docId:blockId，当前收到: {param}");
            return;
        }

        string docId = parts[0].Trim();
        string[] blockIds = parts[1].Split(',');

        // 切换到了新的大任务文档 -> 重置已解锁列表
        if (docId != _currentDocId)
        {
            _currentDocId = docId;
            _activeBlockIds.Clear();
            LoadAndParseDoc(_currentDocId);
        }

        foreach (string rawId in blockIds)
        {
            string id = rawId.Trim();
            if (!_parsedBlocks.TryGetValue(id, out var block))
            {
                Debug.LogWarning($"[InfoPanelManager] 在 {_currentDocId} 中找不到块: {id}");
                continue;
            }

            // 如果该块指定了 replace:xxx，则原地替换旧块
            if (!string.IsNullOrEmpty(block.ReplaceTarget))
            {
                int oldIdx = _activeBlockIds.IndexOf(block.ReplaceTarget);
                if (oldIdx >= 0)
                {
                    _activeBlockIds[oldIdx] = id;
                    continue;
                }
            }

            if (!_activeBlockIds.Contains(id))
            {
                _activeBlockIds.Add(id);
            }
        }

        RenderCurrent(switchToInfoTab);
    }

    /// <summary>
    /// 切换语言时调用，重新加载当前文档并按原顺序渲染所有已解锁块
    /// </summary>
    public void RefreshInfoUI(bool switchToInfoTab = false)
    {
        if (string.IsNullOrEmpty(_currentDocId)) return;
        LoadAndParseDoc(_currentDocId);
        RenderCurrent(switchToInfoTab);
    }

    private void LoadAndParseDoc(string docId)
    {
        _parsedBlocks.Clear();
        string langSuffix = LocalizationManager.CurrentLanguage == GameLanguage.EN ? "en" : "zh";

        TextAsset asset = Resources.Load<TextAsset>($"InfoPresets/{docId}_{langSuffix}")
                          ?? Resources.Load<TextAsset>($"InfoPresets/{docId}");

        if (asset == null)
        {
            Debug.LogWarning($"[InfoPanelManager] 找不到文件: Resources/InfoPresets/{docId}_{langSuffix}.txt");
            return;
        }

        string[] lines = asset.text.Replace("\r\n", "\n").Split('\n');
        InfoBlock current = null;
        var sb = new StringBuilder();
        var headerRegex = new Regex(@"^===\s*(\S+)(?:\s+replace:(\S+))?\s*===$");

        void CommitCurrent()
        {
            if (current == null) return;
            current.Content = sb.ToString().TrimEnd('\n');
            _parsedBlocks[current.Id] = current;
            sb.Clear();
        }

        foreach (string line in lines)
        {
            var match = headerRegex.Match(line.Trim());
            if (match.Success)
            {
                CommitCurrent();
                current = new InfoBlock
                {
                    Id = match.Groups[1].Value,
                    ReplaceTarget = match.Groups[2].Success ? match.Groups[2].Value : ""
                };
            }
            else if (current != null)
            {
                sb.AppendLine(line);
            }
        }

        CommitCurrent();
    }

    private void RenderCurrent(bool switchToInfoTab)
    {
        if (codeWindow == null) return;

        var sb = new StringBuilder();
        foreach (string id in _activeBlockIds)
        {
            if (_parsedBlocks.TryGetValue(id, out var block))
            {
                sb.AppendLine(block.Content);
            }
        }

        codeWindow.SetInfoText(sb.ToString().TrimEnd('\n'), switchToInfoTab);
    }
}