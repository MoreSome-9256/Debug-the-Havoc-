using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class DialogueLocalizer
{
    private const string DialogueCsvFileName = "DialogueLocalization.csv";

    // Key -> (ZH, EN)
    private static Dictionary<string, (string zh, string en)> _dialogueTable;
    private static bool _isInitialized = false;

    public static void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        LoadDialogueCsv();

        // 监听全局 UI 语言切换事件，实现热重载联动
        LocalizationManager.OnLanguageChanged += HandleGlobalLanguageChanged;
    }

    private static void HandleGlobalLanguageChanged()
    {
        // 如果需要语言切换时顺带重读一次 CSV，可在此调用 Reload()
        // LoadDialogueCsv();
    }

    public static void Reload()
    {
        LoadDialogueCsv();
    }

    /// <summary>
    /// 获取本地化对话台词。
    /// 若当前为中文且表中无覆盖项，或英文翻译尚未填写留空，则自动回退到 Ink 剧本原句 (rawFallbackText)
    /// </summary>
    public static string GetLine(string locKey, string rawFallbackText)
    {
        EnsureInitialized();

        if (!string.IsNullOrEmpty(locKey) && _dialogueTable != null && _dialogueTable.TryGetValue(locKey, out var entry))
        {
            if (LocalizationManager.CurrentLanguage == GameLanguage.EN)
            {
                return !string.IsNullOrEmpty(entry.en) ? entry.en : (!string.IsNullOrEmpty(entry.zh) ? entry.zh : rawFallbackText);
            }
            return !string.IsNullOrEmpty(entry.zh) ? entry.zh : rawFallbackText;
        }

        return rawFallbackText;
    }

    private static void LoadDialogueCsv()
    {
        _dialogueTable = new Dictionary<string, (string zh, string en)>();
        string path = Path.Combine(Application.streamingAssetsPath, DialogueCsvFileName);

        // 开发早期如果还没生成 DialogueLocalization.csv，静默跳过，直接走 Ink 剧本原句即可
        if (!File.Exists(path))
            return;

        byte[] rawBytes;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            rawBytes = new byte[fs.Length];
            int totalRead = 0;
            while (totalRead < rawBytes.Length)
            {
                int read = fs.Read(rawBytes, totalRead, rawBytes.Length - totalRead);
                if (read == 0) break;
                totalRead += read;
            }
        }

        string content;
        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            content = strictUtf8.GetString(rawBytes);
            if (content.Length > 0 && content[0] == '\uFEFF')
                content = content.Substring(1);
        }
        catch (DecoderFallbackException)
        {
            content = Encoding.GetEncoding(936).GetString(rawBytes);
        }

        List<List<string>> rows = ParseCsv(content);
        for (int i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Count < 2 || string.IsNullOrWhiteSpace(row[0])) continue;

            string key = row[0].Trim();
            string zh = row[1].Replace("\\n", "\n");
            string en = row.Count >= 3 ? row[2].Replace("\\n", "\n") : string.Empty;

            _dialogueTable[key] = (zh, en);
        }
    }

    private static List<List<string>> ParseCsv(string text)
    {
        var result = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else inQuotes = false;
                }
                else currentField.Append(c);
            }
            else
            {
                if (c == '"') inQuotes = true;
                else if (c == ',')
                {
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    result.Add(currentRow);
                    currentRow = new List<string>();
                }
                else currentField.Append(c);
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            result.Add(currentRow);
        }

        return result;
    }
}