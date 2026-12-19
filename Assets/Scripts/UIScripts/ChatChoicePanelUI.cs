using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ChatChoicePanelUI : MonoBehaviour
{
    [Header("核心引用")]
    [SerializeField] private SessionRailController sessionRail;
    [SerializeField] private RectTransform answerGroupRect;
    [SerializeField] private CanvasGroup canvasGroup;
    [Tooltip("按顺序拖入 Answer1, Answer2, Answer3")]
    [SerializeField] private Button[] answerButtons;

    [Header("动效参数")]
    [SerializeField] private float showDuration = 0.22f;

    [Header("选项悬停颜色")]
    [SerializeField] private Color normalTextColor = new Color(0.65f, 0.65f, 0.65f, 1f); // 默认灰色
    [SerializeField] private Color hoverTextColor = Color.white;                         // 悬停白色

    private TextMeshProUGUI[] _buttonTexts;
    private Tween _panelTween;
    private bool _isEventsBound = false;

    private string _pendingChoiceSessionId;
    private List<InkDialogueDriver.LocalizedChoice> _pendingChoices;

    private void Awake()
    {
        if (answerGroupRect == null)
            answerGroupRect = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (answerButtons != null)
        {
            _buttonTexts = new TextMeshProUGUI[answerButtons.Length];
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null)
                {
                    _buttonTexts[i] = answerButtons[i].GetComponentInChildren<TextMeshProUGUI>(true);
                    if (_buttonTexts[i] != null)
                        _buttonTexts[i].color = normalTextColor;

                    // 绑定鼠标悬停/离开事件
                    int capturedIndex = i;
                    EventTrigger trigger = answerButtons[i].gameObject.GetComponent<EventTrigger>();
                    if (trigger == null)
                        trigger = answerButtons[i].gameObject.AddComponent<EventTrigger>();

                    var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                    enterEntry.callback.AddListener((_) => SetHoveredOption(capturedIndex));
                    trigger.triggers.Add(enterEntry);

                    var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                    exitEntry.callback.AddListener((_) => SetHoveredOption(-1));
                    trigger.triggers.Add(exitEntry);
                }
            }
        }

        // 1. 必须在 Awake 阶段就绑定事件，避免 SetActive(false) 导致 Start() 被跳过！
        BindEvents();

        // 2. 绑定完成后再隐藏自身
        HideImmediate();
    }

    private void SetHoveredOption(int hoveredIndex)
    {
        if (_buttonTexts == null) return;
        for (int i = 0; i < _buttonTexts.Length; i++)
        {
            if (_buttonTexts[i] != null)
            {
                _buttonTexts[i].color = (i == hoveredIndex) ? hoverTextColor : normalTextColor;
            }
        }
    }

    private void Start()
    {
        // 兜底重绑：防止 Awake 阶段 InkDialogueDriver 尚未初始化完成
        BindEvents();
    }

    private void BindEvents()
    {
        if (_isEventsBound) return;

        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnChoicesPresented += HandleChoicesPresented;
            InkDialogueDriver.Instance.OnChoicesCleared += HandleChoicesCleared;
            _isEventsBound = true;
        }

        if (sessionRail != null)
        {
            sessionRail.OnSessionSelected -= HandleSessionChanged;
            sessionRail.OnSessionSelected += HandleSessionChanged;
        }
    }

    private void OnDestroy()
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnChoicesPresented -= HandleChoicesPresented;
            InkDialogueDriver.Instance.OnChoicesCleared -= HandleChoicesCleared;
        }

        if (sessionRail != null)
        {
            sessionRail.OnSessionSelected -= HandleSessionChanged;
        }
    }

    private void HandleChoicesPresented(string targetSessionId, List<InkDialogueDriver.LocalizedChoice> choices)
    {
        Debug.Log($"[ChoicePanel] 收到选项事件！目标频道: {targetSessionId}, 选项数量: {choices?.Count ?? 0}");
        _pendingChoiceSessionId = targetSessionId;
        _pendingChoices = choices;
        EvaluateVisibility();
    }

    private void HandleChoicesCleared()
    {
        _pendingChoiceSessionId = null;
        _pendingChoices = null;
        HideChoices();
    }

    private void HandleSessionChanged(string activeSessionId)
    {
        EvaluateVisibility();
    }

    private void EvaluateVisibility()
    {
        if (_pendingChoices == null || _pendingChoices.Count == 0)
        {
            HideChoices();
            return;
        }

        string currentActiveSession = sessionRail != null ? sessionRail.CurrentSessionId : _pendingChoiceSessionId;
        Debug.Log($"[ChoicePanel] 评估显隐：当前频道={currentActiveSession}, 选项归属频道={_pendingChoiceSessionId}");

        if (currentActiveSession == _pendingChoiceSessionId)
        {
            RenderAndShowChoices(_pendingChoices);
        }
        else
        {
            HideChoices();
        }
    }

    private void RenderAndShowChoices(List<InkDialogueDriver.LocalizedChoice> choices)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // 确保选项栏不会被聊天气泡遮挡

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button btn = answerButtons[i];
            if (btn == null) continue;

            if (i < choices.Count)
            {
                var choiceData = choices[i];
                btn.gameObject.SetActive(true);

                if (_buttonTexts[i] != null)
                    _buttonTexts[i].text = $" - {choiceData.text}";

                int capturedIndex = choiceData.index;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnOptionClicked(capturedIndex));
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
            SetHoveredOption(-1); // 每次新选项出现时先全部恢复灰色
        }

        Canvas.ForceUpdateCanvases();
        if (answerGroupRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(answerGroupRect);

        _panelTween?.Kill();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            _panelTween = canvasGroup.DOFade(1f, showDuration).SetEase(Ease.OutQuad);
        }
    }

    private void HideChoices()
    {
        _panelTween?.Kill();
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            _panelTween = canvasGroup.DOFade(0f, showDuration * 0.75f);
        }
    }

    private void HideImmediate()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        // 删掉这里的 gameObject.SetActive(false)！保持物体激活，让 Start() 正常执行！
    }

    private void OnOptionClicked(int choiceIndex)
    {
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.ChooseOption(choiceIndex);
        }
    }
}