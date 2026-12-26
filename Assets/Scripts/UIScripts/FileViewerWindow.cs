using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FileViewerWindow : MonoBehaviour
{
    [Header("窗口根物体（留空则默认当前物体）")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private CanvasGroup canvasGroup; // 可选：用于淡入淡出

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
            txtContent.text = content;

        _activeTween?.Kill();
        windowRoot.SetActive(true);

        // 强制刷新布局并把滚动条复位到顶部
        if (contentRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);

        if (scrollView != null)
            scrollView.verticalNormalizedPosition = 1f;

        // 从中间展开（带一点轻微弹性，很适合终端弹窗）
        if (_windowRect != null)
        {
            _windowRect.localScale = new Vector3(0.8f, 0.8f, 1f);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
        }

        var seq = DOTween.Sequence().SetUpdate(true); // 不受 TimeScale 影响
        if (_windowRect != null)
        {
            seq.Join(_windowRect.DOScale(Vector3.one, openDuration).SetEase(Ease.OutBack));
        }
        if (canvasGroup != null)
        {
            seq.Join(canvasGroup.DOFade(1f, openDuration * 0.8f).SetEase(Ease.OutQuad));
        }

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
        {
            seq.Join(_windowRect.DOScale(new Vector3(0.85f, 0.85f, 1f), closeDuration).SetEase(Ease.InBack));
        }
        if (canvasGroup != null)
        {
            seq.Join(canvasGroup.DOFade(0f, closeDuration).SetEase(Ease.InQuad));
        }

        seq.OnComplete(() =>
        {
            windowRoot.SetActive(false);
        });

        _activeTween = seq;
    }

    private void OnDestroy()
    {
        _activeTween?.Kill();
    }
}