using System;
using System.Collections.Generic;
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
    [SerializeField] private TextMeshProUGUI txtErrorTip;    // 重名拦截红色错误提示文本
    [SerializeField] private Button btnSelectAvatar;         // Avatar_Input/Btn_Select
    [SerializeField] private Image imgAvatarPreview;         // Avatar_Input/Preview
    [SerializeField] private Button btnColorCircle;          // Colot_Setting/Color (需挂 Button 组件)
    [SerializeField] private Image imgColorCircle;           // Colot_Setting/Color 的 Image
    [SerializeField] private SimpleColorPickerUI colorPicker;// 调色板弹窗
    [SerializeField] private Button btnReady;                // Btn_Ready

    [Header("窗口开关动效 (同代码窗口扫描线动效)")]
    [SerializeField] private float openDuration = 0.24f;
    [SerializeField] private float closeDuration = 0.16f;

    // 特殊名称与彩蛋映射表（自动忽略英文大小写，完整支持中文绰号）
    private static readonly Dictionary<string, string> SpecialNameMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // --- 角色常见中英文称呼/外号撞车 ---
        { "zephyr", "alias_zephyr" },
        { "z", "alias_zephyr" },

        { "l6", "alias_l6" },

        { "eli", "alias_eli" },

        { "xor", "alias_xor" },
        { "异或", "alias_xor" },
        { "异或酱", "alias_xor" },
        { "小异或", "alias_xor" },

        { "toast", "alias_toast" },
        { "t0ast", "alias_toast" },
        { "吐司", "alias_toast" },

        { "nyx", "alias_nyx" },

        { "4哥", "alias_4x4" },

        { "xp", "alias_xp" },

        // --- 彩蛋名称 ---
        { "error", "easter_error" },

        { "elias vane", "easter_elias" },
        { "eliasvane", "easter_elias" },

        { "marcus vane", "easter_marcus" },
        { "marcusvane", "easter_marcus" },
    };

    private Sprite _chosenAvatarSprite;
    private string _savedAvatarFileName = "";
    private Color _chosenColor = new Color(0.98f, 0.57f, 0.24f, 1f); // 默认橙色
    private Sequence _windowTweenSeq;
    private bool _isSubscribed;
    private bool _hasInitializedOnce;

    private void Awake()
    {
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

        if (txtErrorTip != null)
            txtErrorTip.gameObject.SetActive(false);

        // 首次打开初始化为空白状态；若因特殊名称选择“重新修改”二次打开，则保留已选头像与主题色
        if (!_hasInitializedOnce)
        {
            _chosenAvatarSprite = null;
            _savedAvatarFileName = "";
            if (imgAvatarPreview != null)
            {
                imgAvatarPreview.sprite = null;
                imgAvatarPreview.enabled = false;
            }
            if (nameInputField != null)
                nameInputField.text = "";

            _hasInitializedOnce = true;
        }
        else if (nameInputField != null && characterDatabase != null && characterDatabase.playerProfile != null)
        {
            // 二次重改时自动回填上次输入的名字方便修改
            string currentName = characterDatabase.playerProfile.displayName;
            nameInputField.text = currentName == "Guest_9941" ? "" : currentName;
        }

        if (imgColorCircle != null) imgColorCircle.color = _chosenColor;
        if (colorPicker != null)
        {
            colorPicker.SetColor(_chosenColor);
            colorPicker.gameObject.SetActive(false);
        }

        if (nameInputField != null)
        {
            nameInputField.characterLimit = 16;
        }

        // 扫描线展开动效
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

            if (nameInputField != null)
                nameInputField.ActivateInputField();
        });
    }

    private void OnSelectAvatarClicked()
    {
        string path = NativeFileBrowser.OpenImageFileDialog("选择你的头像图片");
        if (string.IsNullOrEmpty(path)) return;

        bool shouldPersist = InkDialogueDriver.Instance == null || !InkDialogueDriver.Instance.IsEditorFreshTestMode;
        Sprite imported = NativeFileBrowser.ImportAndCreateAvatarSprite(path, out string fileName, shouldPersist);
        if (imported != null)
        {
            _chosenAvatarSprite = imported;
            _savedAvatarFileName = fileName;

            if (imgAvatarPreview != null)
            {
                imgAvatarPreview.sprite = _chosenAvatarSprite;
                imgAvatarPreview.gameObject.SetActive(true);
                imgAvatarPreview.enabled = true;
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

        // 1. 清洗输入文本（去首尾空格 + 全角空格转半角）
        string rawInput = nameInputField != null ? nameInputField.text.Trim().Replace(' ', ' ') : "";
        string finalName = !string.IsNullOrWhiteSpace(rawInput) ? rawInput : "Guest_9941";

        // 2. 第一层硬拦截：与任意角色 DisplayName 完全相同（不走对话流，直接提示重设）
        if (IsDisplayNameTaken(finalName))
        {
            if (txtErrorTip != null)
            {
                txtErrorTip.gameObject.SetActive(true);
                txtErrorTip.text = LocalizationManager.CurrentLanguage == GameLanguage.EN
                    ? "This display name is already taken."
                    : "该名称已被占用";
            }

            if (nameInputField != null)
            {
                nameInputField.transform.DOKill();
                nameInputField.transform.DOShakePosition(0.3f, new Vector3(10f, 0f, 0f), 18, 0f);
                nameInputField.ActivateInputField();
            }
            return;
        }

        if (txtErrorTip != null)
            txtErrorTip.gameObject.SetActive(false);

        // 记录改名前的旧昵称（支持二次打开重改时显示“旧名字 将群昵称修改为 新名字”）
        string oldName = (characterDatabase != null && characterDatabase.playerProfile != null && !string.IsNullOrWhiteSpace(characterDatabase.playerProfile.displayName))
            ? characterDatabase.playerProfile.displayName
            : "Guest_9941";

        // 3. 更新玩家档案（编辑器强制重开测试模式下仅留存在内存中，不写硬盘存档）
        bool isFreshTest = InkDialogueDriver.Instance != null && InkDialogueDriver.Instance.IsEditorFreshTestMode;
        if (isFreshTest)
        {
            var targetProfile = characterDatabase != null ? characterDatabase.GetProfile("player") : null;
            if (targetProfile != null)
            {
                targetProfile.displayName = finalName;
                if (_chosenAvatarSprite != null)
                    targetProfile.avatarSprite = _chosenAvatarSprite;
                targetProfile.nameColor = _chosenColor;
                targetProfile.shadowColor = _chosenColor;
            }
        }
        else
        {
            save.playerNickname = finalName;
            save.playerAvatarFileName = _savedAvatarFileName;
            save.playerColorHex = "#" + ColorUtility.ToHtmlStringRGB(_chosenColor);

            characterDatabase?.ApplyPlayerProfileFromSave();
            SaveManager.AutoSave();
        }

        // 4. 仅当名字确实发生变化时，往群聊推送系统改名提示
        if (chatFeed != null && !string.Equals(oldName, finalName, StringComparison.Ordinal))
        {
            string sysNotice = LocalizationManager.CurrentLanguage == GameLanguage.EN
                ? $"{oldName} changed their nickname to {finalName}"
                : $"{oldName} 将群昵称修改为 {finalName}";

            chatFeed.PushMessage(new ChatMessageRecord
            {
                sessionId = characterDatabase.groupSessionId,
                senderId = "system",
                contentKeyOrText = sysNotice,
                messageType = "system",
                timestamp = GameClock.GetCurrentRealUnixSeconds()
            });
        }

        // 5. 计算特殊名称/彩蛋标签并同步到 Ink 全局变量，驱动后续对话分流
        string specialTag = EvaluateSpecialNameTag(finalName);
        if (InkDialogueDriver.Instance != null)
        {
            InkDialogueDriver.Instance.SetStoryVariable("player_name", finalName);
            InkDialogueDriver.Instance.SetStoryVariable("name_check_tag", specialTag);
        }

        if (colorPicker != null)
            colorPicker.gameObject.SetActive(false);

        // 6. 播放窗口收起动效，结束后解除阻塞推进后续对话
        CloseWindowWithTween(() =>
        {
            if (InkDialogueDriver.Instance != null)
            {
                InkDialogueDriver.Instance.CompleteLuaTask("post_name_setup");
            }
        });
    }

    private bool IsDisplayNameTaken(string candidateName)
    {
        if (characterDatabase == null || characterDatabase.characters == null) return false;

        foreach (var profile in characterDatabase.characters)
        {
            if (profile == null || profile.characterId == "system") continue;

            string existingName = profile.displayName.Trim().Replace(' ', ' ');
            if (string.Equals(existingName, candidateName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private string EvaluateSpecialNameTag(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName)) return "normal";

        if (SpecialNameMap.TryGetValue(playerName, out string tag))
            return tag;

        return "normal";
    }

    private void CloseWindowWithTween(Action onClosed)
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