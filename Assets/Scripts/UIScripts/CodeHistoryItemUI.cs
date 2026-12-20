using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CodeHistoryItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text previewCodeText;
    [SerializeField] private Button restoreButton;

    public void Setup(CodeHistoryEntry entry, Action onRestoreClicked)
    {
        if (timeText != null)
            timeText.text = entry.timestamp;

        if (statusText != null)
        {
            statusText.text = entry.isSuccess ? "OK" : "ERR";
            statusText.color = entry.isSuccess
                ? new Color(0.36f, 1f, 0.55f)  // 荧光绿
                : new Color(1f, 0.45f, 0.45f); // 柔和红
        }

        if (previewCodeText != null)
        {
            // 取第一行非空代码做简短预览
            string firstLine = entry.code.Split('\n')[0].Trim();
            if (firstLine.Length > 36)
                firstLine = firstLine.Substring(0, 36) + "...";
            previewCodeText.text = firstLine;
        }

        if (restoreButton != null)
        {
            restoreButton.onClick.RemoveAllListeners();
            restoreButton.onClick.AddListener(() => onRestoreClicked?.Invoke());
        }
    }
}