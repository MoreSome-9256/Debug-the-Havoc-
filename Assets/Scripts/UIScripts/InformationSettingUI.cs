using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InformationSettingUI : MonoBehaviour
{
    [Header("窗口与核心数据")]
    [SerializeField] private GameObject windowRoot;          // 拖入 Information_Setting 节点
    [SerializeField] private CanvasGroup windowCanvasGroup;  // 拖入 Information_Setting 上的 CanvasGroup
    [SerializeField] private CharacterDatabaseSO characterDatabase;
    [SerializeField] private ChatMessageFeedController chatFeed;

    [Header("控件引用 (对应截图节点)")]
    [SerializeField] private TMP_InputField nameInputField;  // Name_Input/InputField (TMP)
    [SerializeField] private Button btnSelectAvatar;         // Avatar_Input/Btn_Select
    [SerializeField] private Image imgAvatarPreview;         // Avatar_Input/Preview
    [SerializeField] private Button btnColorCircle;          // Colot_Setting/Color (需挂 Button 组件)
    [SerializeField] private Image imgColorCircle;           // Colot_Setting/Color 的 Image
    [SerializeField] private SimpleColorPickerUI colorPicker;// 调色板弹窗
    [SerializeField] private Button btnReady;                // Btn_Ready

    [Header("窗口开关动效 (同代码窗口扫描线动效)")]
    [SerializeField] private float openDuration = 0.24f;
    [SerializeField] private float closeDuration = 0.16f;

    private Sprite _chosenAvatarSprite;
    private string _savedAvatarFileName = "";
    private Color _chosenColor = new Color(0.98f, 0.57f, 0.24f, 1f); // 默认橙色
    private Sequence _windowTweenSeq;
    private bool _isSubscribed;

    private void Awake()
    {
        // 如果挂载在常驻父节点上，即使 windowRoot 初始为 inactive 也能正常执行初始化
        if (windowRoot != null)
            windowRoot.SetActive(false);

        if (colorPicker != null)
        {
            colorPicker.gameObject.SetActive(false);
            colorPicker.OnColorChanged += OnPaletteColorChanged;
        }

        if (btnSelectAvatar != null) btnSelectAvatar.onClick.AddListener(OnSelectAvatarClicked);
        if (btnColorCircle != null) btnColorCircle.onClick.AddListener(ToggleColorPicker);
        if (btnReady != null) btnReady.onClick.AddListener(OnReadyClicked);
    }

    private void Start()
    {
        TrySubscribeDialogueEvent();
    }

    private void OnEnable()
    {
        TrySubscribeDialogueEvent();
    }

    private void TrySubscribeDialogueEvent()
    {
        if (!_isSubscribed && InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnGameEventTriggered += HandleGameEvent;
            _isSubscribed = true;
        }
    }

    private void OnDestroy()
    {
        _windowTweenSeq?.Kill();
        if (_isSubscribed && InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.OnGameEventTriggered -= HandleGameEvent;
            _isSubscribed = false;
        }
    }

    private void HandleGameEvent(string eventId)
    {
        if (eventId == "open_nickname_input")
        {
            OpenWindow();
        }
    }

    public void OpenWindow()
    {
        if (windowRoot == null) return;

        windowRoot.SetActive(true);
        RectTransform targetRect = windowRoot.GetComponent<RectTransform>();
        targetRect.SetAsLastSibling();

        // 1. 选头像之前，预览框保持隐藏
        _chosenAvatarSprite = null;
        _savedAvatarFileName = "";
        if (imgAvatarPreview != null)
        {
            imgAvatarPreview.sprite = null;
            imgAvatarPreview.enabled = false;
        }

        // 2. 初始化默认圆形主题色与调色盘
        if (imgColorCircle != null) imgColorCircle.color = _chosenColor;
        if (colorPicker != null)
        {
            colorPicker.SetColor(_chosenColor);
            colorPicker.gameObject.SetActive(false);
        }

        if (nameInputField != null)
        {
            nameInputField.text = "";
            nameInputField.characterLimit = 16;
        }

        // 3. 播放与 CodeWindowController 一致的扫描线展开动效
        _windowTweenSeq?.Kill();
        _windowTweenSeq = DOTween.Sequence();

        targetRect.localScale = new Vector3(0.82f, 0.03f, 1f);
        if (windowCanvasGroup != null)
        {
            windowCanvasGroup.alpha = 0f;
            windowCanvasGroup.blocksRaycasts = false;
        }

        float step1 = openDuration * 0.35f;
        _windowTweenSeq.Append(targetRect.DOScaleX(1f, step1).SetEase(Ease.OutQuart));
        if (windowCanvasGroup != null)
            _windowTweenSeq.Join(windowCanvasGroup.DOFade(1f, step1));

        float step2 = openDuration * 0.65f;
        _windowTweenSeq.Append(targetRect.DOScaleY(1f, step2).SetEase(Ease.OutBack, 1.15f));

        _windowTweenSeq.OnComplete(() =>
        {
            if (windowCanvasGroup != null)
                windowCanvasGroup.blocksRaycasts = true;

            // 等窗口完全展开后再聚焦输入框，避免光标缩放错位
            if (nameInputField != null)
                nameInputField.ActivateInputField();
        });
    }

    private void OnSelectAvatarClicked()
    {
        string path = NativeFileBrowser.OpenImageFileDialog("选择你的头像图片");
        if (string.IsNullOrEmpty(path)) return;

        Sprite imported = NativeFileBrowser.ImportAndCreateAvatarSprite(path, out string fileName);
        if (imported != null)
        {
            _chosenAvatarSprite = imported;
            _savedAvatarFileName = fileName;

            if (imgAvatarPreview != null)
            {
                imgAvatarPreview.sprite = _chosenAvatarSprite;
                imgAvatarPreview.preserveAspect = true;
                imgAvatarPreview.enabled = true;
                imgAvatarPreview.gameObject.SetActive(true);
            }
        }
    }

    private void ToggleColorPicker()
    {
        if (colorPicker != null)
            colorPicker.gameObject.SetActive(!colorPicker.gameObject.activeSelf);
    }

    private void OnPaletteColorChanged(Color newColor)
    {
        _chosenColor = newColor;
        if (imgColorCircle != null)
            imgColorCircle.color = newColor;
    }

    private void OnReadyClicked()
    {
        var save = SaveManager.CurrentSave;
        if (save == null) return;

        string finalName = (nameInputField != null && !string.IsNullOrWhiteSpace(nameInputField.text))
            ? nameInputField.text.Trim()
            : "Guest_9941";

        save.playerNickname = finalName;
        save.playerAvatarFileName = _savedAvatarFileName;
        save.playerColorHex = "#" + ColorUtility.ToHtmlStringRGB(_chosenColor);

        characterDatabase?.ApplyPlayerProfileFromSave();
        SaveManager.AutoSave();

        // 往群聊发送系统改名通知
        if (chatFeed != null)
        {
            string sysNotice = LocalizationManager.CurrentLanguage == GameLanguage.EN
                ? $"Guest_9941 changed their nickname to {finalName}"
                : $"Guest_9941 将群昵称修改为 {finalName}";

            chatFeed.PushMessage(new ChatMessageRecord
            {
                sessionId = characterDatabase.groupSessionId,
                senderId = "system",
                contentKeyOrText = sysNotice,
                messageType = "system",
                timestamp = GameClock.GetCurrentRealUnixSeconds()
            });
        }

        if (colorPicker != null) colorPicker.gameObject.SetActive(false);

        // 播放收起动效，结束后再彻底隐藏并通知剧情继续
        CloseWindowWithTween(() =>
        {
            if (InkDialogueDriver.Instance != null)
            {
                InkDialogueDriver.Instance.CompleteLuaTask();
            }
        });
    }

    private void CloseWindowWithTween(System.Action onClosed)
    {
        if (windowRoot == null || !windowRoot.activeSelf)
        {
            onClosed?.Invoke();
            return;
        }

        RectTransform targetRect = windowRoot.GetComponent<RectTransform>();
        _windowTweenSeq?.Kill();
        _windowTweenSeq = DOTween.Sequence();

        if (windowCanvasGroup != null)
            windowCanvasGroup.blocksRaycasts = false;

        _windowTweenSeq.Join(targetRect.DOScaleY(0.02f, closeDuration).SetEase(Ease.InQuart))
                       .Join(targetRect.DOScaleX(0.9f, closeDuration).SetEase(Ease.InQuad));

        if (windowCanvasGroup != null)
            _windowTweenSeq.Join(windowCanvasGroup.DOFade(0f, closeDuration * 0.9f));

        _windowTweenSeq.OnComplete(() =>
        {
            windowRoot.SetActive(false);
            targetRect.localScale = Vector3.one;
            if (windowCanvasGroup != null)
            {
                windowCanvasGroup.alpha = 1f;
                windowCanvasGroup.blocksRaycasts = true;
            }
            onClosed?.Invoke();
        });
    }
}