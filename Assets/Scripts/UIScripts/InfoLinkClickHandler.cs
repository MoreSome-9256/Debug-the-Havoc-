using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(TextMeshProUGUI))]
public class InfoLinkClickHandler : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private FileViewerWindow fileViewerWindow;

    private TextMeshProUGUI _tmpText;

    private void Awake()
    {
        _tmpText = GetComponent<TextMeshProUGUI>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_tmpText == null) return;

        // Screen Space - Overlay 传 null；如果是 Camera 模式则传 eventData.pressEventCamera
        int linkIndex = TMP_TextUtilities.FindIntersectingLink(_tmpText, eventData.position, eventData.pressEventCamera);
        if (linkIndex == -1) return;

        TMP_LinkInfo linkInfo = _tmpText.textInfo.linkInfo[linkIndex];
        string linkId = linkInfo.GetLinkID();

        if (linkId == "roster_csv" && fileViewerWindow != null)
        {
            string fileName = "aetheredu_roster_sync_b04.csv";
            string content = DHApiLibrary.GetMockFileContent(fileName);
            fileViewerWindow.Open(fileName, content, linkId);
        }
        else if (linkId == "review_md" && fileViewerWindow != null)
        {
            string fileName = "edu_insight_pilot_b04_review.md";
            string content = DHApiLibrary.GetMockFileContent(fileName);
            fileViewerWindow.Open(fileName, content, linkId);
        }
    }
}