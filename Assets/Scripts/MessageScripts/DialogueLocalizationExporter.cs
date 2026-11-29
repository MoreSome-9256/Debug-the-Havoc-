#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DialogueLocalizationExporter
{
    [MenuItem("DH/导出 Ink 对话翻译表 (CSV)")]
    public static void ExportAllInkToCsv()
    {
        string[] guids = AssetDatabase.FindAssets("t:DefaultAsset", new[] { "Assets" });
        var rows = new List<string> { "Key,Speaker,ZH,EN" };
        var seenKeys = new HashSet<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".ink")) continue;

            string fileName = Path.GetFileNameWithoutExtension(path);
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("//") || line.StartsWith("===") ||
                    line.StartsWith("EXTERNAL") || line.StartsWith("~") || line.StartsWith("->") ||
                    line.StartsWith("@") || line.StartsWith("#"))
                    continue;

                string speaker = "";
                string text = line;

                // 提取选项文本 * [文本]
                if ((text.StartsWith("*") || text.StartsWith("+")) && text.Contains("[") && text.Contains("]"))
                {
                    int s = text.IndexOf('[') + 1;
                    int e = text.IndexOf(']');
                    text = text.Substring(s, e - s).Trim();
                    speaker = "player_choice";
                }
                else
                {
                    int c = text.IndexOf(':');
                    if (c <= 0) c = text.IndexOf('：');
                    if (c > 0 && c < 32)
                    {
                        speaker = text.Substring(0, c).Trim();
                        text = text.Substring(c + 1).Trim();
                    }
                }

                if (string.IsNullOrEmpty(text)) continue;

                // 用原文生成稳定 Key，避免增删行导致旧翻译错位
                string key = $"{fileName}_{Animator.StringToHash(text):X8}";
                if (!seenKeys.Add(key)) continue;

                string escapedZh = $"\"{text.Replace("\"", "\"\"")}\"";
                rows.Add($"{key},{speaker},{escapedZh},");
            }
        }

        string dir = Path.Combine(Application.dataPath, "StreamingAssets");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        string outPath = Path.Combine(dir, "DialogueLocalization.csv");
        File.WriteAllLines(outPath, rows, new UTF8Encoding(true));

        AssetDatabase.Refresh();
        Debug.Log($"[I18N] 导出完成！共提取 {rows.Count - 1} 条台词至: {outPath}");
    }
}
#endif