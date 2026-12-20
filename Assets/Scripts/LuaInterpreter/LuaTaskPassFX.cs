using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class LuaTaskPassFX : MonoBehaviour
{
    [Header("横幅引用")]
    [SerializeField] private CanvasGroup passBannerGroup;
    [SerializeField] private RectTransform passBannerRect;
    [SerializeField] private TMP_Text passBannerText;

    [Header("可选：闪烁与弹跳反馈")]
    [SerializeField] private Graphic borderFlashTarget;
    [SerializeField] private RectTransform runButtonRect;

    [Header("动画参数（滑入滑出）")]
    [SerializeField] private Color passColor = new Color(0.36f, 1f, 0.55f, 1f);
    [SerializeField] private float slideDistance = 260f;   // 起始/退出的水平偏移距离（像素，4K画布可调大到 300~500）
    [SerializeField] private float slideInDuration = 0.35f; // 滑入时长
    [SerializeField] private float stayDuration = 1.1f;     // 停留时长
    [SerializeField] private float slideOutDuration = 0.3f; // 滑出时长

    private Vector2 _originAnchoredPos;
    private bool _hasOriginPos;
    private Color _originBorderColor;
    private bool _hasBorderOrigin;
    private Sequence _activeSeq;

    private void Awake()
    {
        if (passBannerRect != null)
        {
            // 记录你在编辑器里摆好的“最终停留位置”
            _originAnchoredPos = passBannerRect.anchoredPosition;
            _hasOriginPos = true;
        }

        if (passBannerGroup != null)
        {
            passBannerGroup.alpha = 0f;
            passBannerGroup.blocksRaycasts = false;
        }

        if (borderFlashTarget != null)
        {
            _originBorderColor = borderFlashTarget.color;
            _hasBorderOrigin = true;
        }
    }

    private void Start()
    {
        if (LuaTaskManager.Instance != null)
        {
            LuaTaskManager.Instance.OnTaskEvaluated -= HandleTaskEvaluated;
            LuaTaskManager.Instance.OnTaskEvaluated += HandleTaskEvaluated;
        }
    }

    private void OnDestroy()
    {
        _activeSeq?.Kill();
        if (LuaTaskManager.Instance != null)
        {
            LuaTaskManager.Instance.OnTaskEvaluated -= HandleTaskEvaluated;
        }
    }

    private void HandleTaskEvaluated(string taskId, TaskValidationResult result)
    {
        if (!result.IsPassed) return;
        PlayPassFX($"[ PASS ] {taskId.ToUpper()} CLEARED");
    }

    public void PlayPassFX(string label = "[ PASS ] TASK CLEARED")
    {
        _activeSeq?.Kill();
        _activeSeq = DOTween.Sequence();

        // 1. RUN 按钮清脆弹一下
        if (runButtonRect != null)
        {
            runButtonRect.DOKill();
            runButtonRect.localScale = Vector3.one;
            runButtonRect.DOPunchScale(Vector3.one * 0.12f, 0.28f, 6, 0.6f);
        }

        // 2. 边框瞬闪荧光绿
        if (borderFlashTarget != null && _hasBorderOrigin)
        {
            borderFlashTarget.DOKill();
            borderFlashTarget.color = passColor;
            borderFlashTarget.DOColor(_originBorderColor, 0.6f).SetEase(Ease.OutQuad);
        }

        // 3. 通关横幅：右侧滑入(先快后慢) -> 停留 -> 左侧滑出(先慢后快)
        if (passBannerGroup != null && passBannerRect != null && _hasOriginPos)
        {
            if (passBannerText != null)
            {
                passBannerText.text = label;
                passBannerText.color = passColor;
            }

            // 起点在停留位置的右侧，终点在停留位置的左侧
            Vector2 startPos = _originAnchoredPos + Vector2.right * slideDistance;
            Vector2 endPos = _originAnchoredPos + Vector2.left * slideDistance;

            passBannerRect.anchoredPosition = startPos;
            passBannerGroup.alpha = 0f;

            _activeSeq
                // 滑入：OutQuart 先快后慢，利落刹停在正中
                .Append(passBannerRect.DOAnchorPos(_originAnchoredPos, slideInDuration).SetEase(Ease.OutQuart))
                .Join(passBannerGroup.DOFade(1f, slideInDuration * 0.6f))
                // 停留
                .AppendInterval(stayDuration)
                // 滑出：InCubic 先慢后快，丝滑加速甩向左侧
                .Append(passBannerRect.DOAnchorPos(endPos, slideOutDuration).SetEase(Ease.InCubic))
                .Join(passBannerGroup.DOFade(0f, slideOutDuration * 0.9f));
        }
    }
}