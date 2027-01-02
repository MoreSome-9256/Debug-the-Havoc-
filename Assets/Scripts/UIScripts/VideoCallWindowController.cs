using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VideoCallWindowController : MonoBehaviour
{
    [Header("数据引用")]
    [SerializeField] private CharacterDatabaseSO characterDatabase;

    [Header("1. 待接听小窗口（来电卡片）")]
    [SerializeField] private GameObject incomingCallPanel;
    [SerializeField] private CanvasGroup incomingCanvasGroup;
    [SerializeField] private Image imgCallerAvatar;       // 拖入 Char_Avatar
    [SerializeField] private TextMeshProUGUI txtCallerName; // 拖入 Txt_Name
    [SerializeField] private TextMeshProUGUI txtCalling;    // 拖入 Txt_Calling
    [SerializeField] private Button btnAcceptCall;          // 拖入 Btn_Accept

    [Header("2. 视频通话 CG 大窗口")]
    [SerializeField] private GameObject videoCallPanel;     // 拖入 VideoCallPanel
    [SerializeField] private CanvasGroup videoCanvasGroup;
    [SerializeField] private Image imgCallCG;               // 拖入 CG
    [SerializeField] private Button btnSetting;             // 拖入 Btn_Setting（占位，暂不绑功能）

    [Header("动画时长")]
    [SerializeField] private float openDuration = 0.25f;
    [SerializeField] private float closeDuration = 0.18f;

    private string _currentCallId;
    private Sequence _activeSeq;
    private bool _isSubscribed;

    private void Awake()
    {
        if (incomingCallPanel != null) incomingCallPanel.SetActive(false);
        if (videoCallPanel != null) videoCallPanel.SetActive(false);

        if (btnAcceptCall != null)
            btnAcceptCall.onClick.AddListener(OnAcceptCallClicked);

        // btnSetting 暂时作为占位符，不绑定逻辑
    }

    private void Start() => TrySubscribe();
    private void OnEnable() => TrySubscribe();

    private void TrySubscribe()
    {
        if (!_isSubscribed && InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnGameEventTriggered += HandleGameEvent;
            _isSubscribed = true;
        }
    }

    private void OnDestroy()
    {
        _activeSeq?.Kill();
        if (_isSubscribed && InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnGameEventTriggered -= HandleGameEvent;
            _isSubscribed = false;
        }
    }

    private void HandleGameEvent(string eventId)
    {
        if (eventId.StartsWith("start_video_call:"))
        {
            string callId = eventId.Substring("start_video_call:".Length).Trim();
            ShowIncomingCall(callId);
        }
        else if (eventId == "end_video_call")
        {
            CloseVideoCall(null);
        }
    }

    /// <summary>
    /// 第一步：弹出待接听小窗口
    /// </summary>
    public void ShowIncomingCall(string callId)
    {
        _currentCallId = callId;

        string charId = callId;
        int underscoreIdx = callId.IndexOf('_');
        if (underscoreIdx > 0)
            charId = callId.Substring(0, underscoreIdx).Trim();

        CharacterProfileSO profile = characterDatabase != null ? characterDatabase.GetProfile(charId) : null;

        if (profile != null)
        {
            if (imgCallerAvatar != null)
            {
                imgCallerAvatar.sprite = profile.avatarSprite;
                imgCallerAvatar.enabled = (profile.avatarSprite != null);
            }

            if (txtCallerName != null)
            {
                txtCallerName.text = profile.displayName;
                txtCallerName.color = profile.nameColor;
            }
        }
        else
        {
            if (txtCallerName != null)
            {
                txtCallerName.text = charId;
                txtCallerName.color = Color.white;
            }
            if (imgCallerAvatar != null)
            {
                imgCallerAvatar.sprite = null;
                imgCallerAvatar.enabled = false;
            }
        }

        if (txtCalling != null)
        {
            txtCalling.text = LocalizationManager.CurrentLanguage == GameLanguage.EN
                ? "is calling..."
                : "正在呼叫...";
        }

        transform.SetAsLastSibling();
        if (incomingCallPanel == null) return;
        incomingCallPanel.SetActive(true);
        RectTransform rt = incomingCallPanel.GetComponent<RectTransform>();
        rt.SetAsLastSibling();

        _activeSeq?.Kill();
        _activeSeq = DOTween.Sequence().SetUpdate(true);

        rt.localScale = new Vector3(0.85f, 0.85f, 1f);
        if (incomingCanvasGroup != null)
        {
            incomingCanvasGroup.alpha = 0f;
            incomingCanvasGroup.blocksRaycasts = true;
            _activeSeq.Join(incomingCanvasGroup.DOFade(1f, 0.2f));
        }
        _activeSeq.Join(rt.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutBack));
    }

    /// <summary>
    /// 第二步：点击接听后，收起小窗口并展开 CG 大窗口
    /// </summary>
    private void OnAcceptCallClicked()
    {
        if (incomingCallPanel != null)
            incomingCallPanel.SetActive(false);

        OpenVideoCallWindow();
    }

    private void OpenVideoCallWindow()
    {
        transform.SetAsLastSibling();
        if (videoCallPanel == null) return;
        videoCallPanel.SetActive(true);
        RectTransform rt = videoCallPanel.GetComponent<RectTransform>();
        rt.SetAsLastSibling();

        _activeSeq?.Kill();
        _activeSeq = DOTween.Sequence().SetUpdate(true);

        rt.localScale = new Vector3(0.82f, 0.04f, 1f);
        if (videoCanvasGroup != null)
        {
            videoCanvasGroup.alpha = 0f;
            videoCanvasGroup.blocksRaycasts = false;
        }

        float step1 = openDuration * 0.35f;
        _activeSeq.Append(rt.DOScaleX(1f, step1).SetEase(Ease.OutQuart));
        if (videoCanvasGroup != null)
            _activeSeq.Join(videoCanvasGroup.DOFade(1f, step1));

        float step2 = openDuration * 0.65f;
        _activeSeq.Append(rt.DOScaleY(1f, step2).SetEase(Ease.OutBack, 1.1f));
        _activeSeq.OnComplete(() =>
        {
            if (videoCanvasGroup != null)
                videoCanvasGroup.blocksRaycasts = true;

            // TODO: 通话接通后如需自动切入视频通话专属台词/剧情，可以在这里调用
        });
    }

    /// <summary>
    /// 供剧本（trigger_event("end_video_call")）或后续通话系统结束时调用
    /// </summary>
    public void CloseVideoCall(string nextKnot = null)
    {
        if (videoCallPanel == null || !videoCallPanel.activeSelf) return;

        RectTransform rt = videoCallPanel.GetComponent<RectTransform>();
        _activeSeq?.Kill();
        _activeSeq = DOTween.Sequence().SetUpdate(true);

        if (videoCanvasGroup != null)
            videoCanvasGroup.blocksRaycasts = false;

        _activeSeq.Join(rt.DOScaleY(0.02f, closeDuration).SetEase(Ease.InQuart));
        _activeSeq.Join(rt.DOScaleX(0.92f, closeDuration).SetEase(Ease.InQuad));
        if (videoCanvasGroup != null)
            _activeSeq.Join(videoCanvasGroup.DOFade(0f, closeDuration * 0.9f));

        _activeSeq.OnComplete(() =>
        {
            videoCallPanel.SetActive(false);
            rt.localScale = Vector3.one;

            if (InkDialogueDriver.Instance != null)
                InkDialogueDriver.Instance.CompleteLuaTask(nextKnot);
        });
    }
}