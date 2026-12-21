using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class DHToolItemUI : MonoBehaviour
{
    [Header("Header（常驻可见）")]
    [SerializeField] private Button headerButton;        // 点击展开（并自动收起其他项）
    [SerializeField] private TMP_Text signatureText;     // 例如：dh.ping()
    [SerializeField] private Button copyButton;          // 放在 Header 右侧的复制按钮
    [SerializeField] private Image copyIconImage;        // 复制按钮的图标
    [SerializeField] private Sprite copySprite;          // 默认复制图标
    [SerializeField] private Sprite checkSprite;         // 点击后切换的对勾图标
    [SerializeField] private float checkDuration = 1.2f; // 对勾停留秒数

    [Header("Details（展开后可见）")]
    [SerializeField] private GameObject detailsPanel;
    [SerializeField] private LayoutElement detailsLayoutElement; // 挂在 Details_Panel 上
    [SerializeField] private CanvasGroup detailsCanvasGroup;     // 挂在 Details_Panel 上
    [SerializeField] private TMP_Text descText;
    [SerializeField] private TMP_Text exampleText;
    [SerializeField] private float expandDuration = 0.22f;

    private string _copyPayload;
    private bool _isExpanded;
    private RectTransform _parentContentRect;
    private Tween _checkResetTween;

    private Tween _expandTween;
    private Tween _fadeTween;

    public bool IsExpanded => _isExpanded;

    public void Setup(
        string signature,
        string description,
        string example,
        Action<DHToolItemUI> onRequestExpand,
        Action<string> onCopyOrInsert,
        bool startExpanded = false)
    {
        // 语义清晰：复制按钮放在 Header 右侧，默认复制函数签名本身
        _copyPayload = signature;
        _parentContentRect = transform.parent as RectTransform;

        if (signatureText != null) signatureText.text = signature;
        if (descText != null) descText.text = description;
        if (exampleText != null) exampleText.text = example;

        if (copyIconImage != null && copySprite != null)
            copyIconImage.sprite = copySprite;

        if (headerButton != null)
        {
            headerButton.onClick.RemoveAllListeners();
            headerButton.onClick.AddListener(() => onRequestExpand?.Invoke(this));
        }

        if (copyButton != null)
        {
            copyButton.onClick.RemoveAllListeners();
            copyButton.onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = _copyPayload;
                onCopyOrInsert?.Invoke(_copyPayload);
                PlayCheckFeedback();
            });
        }

        SetExpanded(startExpanded);
    }

    public void SetExpanded(bool expanded, bool immediate = false)
    {
        _isExpanded = expanded;
        _expandTween?.Kill();
        _fadeTween?.Kill();

        if (detailsPanel == null || detailsLayoutElement == null)
        {
            if (detailsPanel != null) detailsPanel.SetActive(_isExpanded);
            RebuildLayout();
            return;
        }

        var detailsRect = detailsPanel.transform as RectTransform;

        if (immediate)
        {
            detailsPanel.SetActive(_isExpanded);
            detailsLayoutElement.preferredHeight = _isExpanded ? -1f : 0f; // -1 表示按内容自适应
            if (detailsCanvasGroup != null) detailsCanvasGroup.alpha = _isExpanded ? 1f : 0f;
            RebuildLayout();
            return;
        }

        if (_isExpanded)
        {
            detailsPanel.SetActive(true);
            // 先用 -1 临时算一次文字换行后的真实目标高度
            detailsLayoutElement.preferredHeight = -1f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(detailsRect);
            float targetHeight = LayoutUtility.GetPreferredHeight(detailsRect);

            // 从 0 高度 + 透明开始展开
            detailsLayoutElement.preferredHeight = 0f;
            if (detailsCanvasGroup != null) detailsCanvasGroup.alpha = 0f;

            _expandTween = DOTween.To(
                    () => detailsLayoutElement.preferredHeight,
                    h =>
                    {
                        detailsLayoutElement.preferredHeight = h;
                        RebuildLayout();
                    },
                    targetHeight,
                    expandDuration
                )
                .SetEase(Ease.OutQuart)
                .OnComplete(() =>
                {
                    // 动画结束后交回给布局系统自适应
                    detailsLayoutElement.preferredHeight = -1f;
                    RebuildLayout();
                });

            if (detailsCanvasGroup != null)
                _fadeTween = detailsCanvasGroup.DOFade(1f, expandDuration * 0.8f);
        }
        else
        {
            // 收起时从当前实际高度平滑缩回 0
            float startHeight = detailsRect != null ? detailsRect.rect.height : 0f;
            detailsLayoutElement.preferredHeight = startHeight;

            _expandTween = DOTween.To(
                    () => detailsLayoutElement.preferredHeight,
                    h =>
                    {
                        detailsLayoutElement.preferredHeight = h;
                        RebuildLayout();
                    },
                    0f,
                    expandDuration * 0.8f
                )
                .SetEase(Ease.InCubic)
                .OnComplete(() =>
                {
                    detailsPanel.SetActive(false);
                    RebuildLayout();
                });

            if (detailsCanvasGroup != null)
                _fadeTween = detailsCanvasGroup.DOFade(0f, expandDuration * 0.6f);
        }
    }

    private void RebuildLayout()
    {
        var selfRect = transform as RectTransform;
        if (selfRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(selfRect);
        if (_parentContentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_parentContentRect);
    }

    private void PlayCheckFeedback()
    {
        if (copyButton != null)
        {
            copyButton.transform.DOKill();
            copyButton.transform.localScale = Vector3.one;
            copyButton.transform.DOPunchScale(Vector3.one * 0.15f, 0.22f, 5, 0.5f);
        }

        if (copyIconImage != null && checkSprite != null)
        {
            _checkResetTween?.Kill();
            copyIconImage.sprite = checkSprite;
            _checkResetTween = DOVirtual.DelayedCall(checkDuration, () =>
            {
                if (copyIconImage != null && copySprite != null)
                    copyIconImage.sprite = copySprite;
            });
        }
    }

    private void OnDestroy()
    {
        _checkResetTween?.Kill();
        _expandTween?.Kill(); _fadeTween?.Kill();
    }
}