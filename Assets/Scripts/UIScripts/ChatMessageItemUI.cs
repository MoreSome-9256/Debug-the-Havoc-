using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatMessageItemUI : MonoBehaviour
{
    [Header("节点引用")]
    [SerializeField] private GameObject avatarGroup;
    [SerializeField] private Image imgAvatar;
    [SerializeField] private Image imgAvatarShadow;        // 头像背后的彩色阴影
    [SerializeField] private LayoutElement leftColumnLayout; // 用于切换同人连发时的高度压缩
    [SerializeField] private GameObject headerRow;
    [SerializeField] private TextMeshProUGUI txtHeader;      // 合并后的用户名+时间戳（或独立文本框）
    [SerializeField] private TextMeshProUGUI txtMessageBody;

    [Header("表情包组件")]
    [SerializeField] private Image imgSticker;
    [SerializeField] private LayoutElement stickerLayoutElement;
    [SerializeField] private float defaultStickerSize = 140f;

    [Header("文本高亮配置")]
    [SerializeField] private Color highlightTextColor = new Color(1f, 0.72f, 0.3f, 1f); // 默认琥珀橙

    [Header("排版间距配置")]
    [SerializeField] private float fullAvatarMinHeight = 115f;
    [SerializeField] private float newSpeakerTopPadding = 18f;
    [SerializeField] private float compactTopPadding = 0f;

    [Header("左右镜像布局引用（玩家消息居右）")]
    [SerializeField] private HorizontalLayoutGroup rootHorizontalLayout;
    [SerializeField] private VerticalLayoutGroup textColumnVerticalLayout;
    [SerializeField] private HorizontalLayoutGroup headerRowHorizontalLayout;

    [Header("核心数据引用")]
    [SerializeField] private CharacterDatabaseSO characterDatabase;

    [Header("代码块模块")]
    [SerializeField] private GameObject codeBlockRoot;
    [SerializeField] private TextMeshProUGUI txtCode;
    [SerializeField] private Button btnCopyCode;
    [SerializeField] private Image imgCopyIcon;           // 拖入 Btn_Copy 自身的 Image（或其子图标）
    [SerializeField] private Sprite spriteCopyIcon;       // 默认复制图标
    [SerializeField] private Sprite spriteCheckIcon;      // 复制成功后的对号图标
    [SerializeField] private Color copyIconNormalColor = new Color(1f, 1f, 1f, 0.7f);
    [SerializeField] private Color copyIconDoneColor = new Color(0.35f, 0.9f, 0.55f, 1f);

    private string _rawCodeContent = "";
    private Coroutine _copyFeedbackRoutine;

    private HorizontalLayoutGroup _rootLayout;

    private Coroutine _alignRoutine;

    private void Awake()
    {
        if (btnCopyCode != null)
            btnCopyCode.onClick.AddListener(OnCopyCodeClicked);
    }

    private void OnCopyCodeClicked()
    {
        if (string.IsNullOrEmpty(_rawCodeContent)) return;

        GUIUtility.systemCopyBuffer = _rawCodeContent;

        if (_copyFeedbackRoutine != null) StopCoroutine(_copyFeedbackRoutine);
        _copyFeedbackRoutine = StartCoroutine(CopyFeedbackRoutine());
    }

    private System.Collections.IEnumerator CopyFeedbackRoutine()
    {
        SetCopyIconState(isCopied: true);
        yield return new WaitForSeconds(1.5f);
        SetCopyIconState(isCopied: false);
        _copyFeedbackRoutine = null;
    }

    private void SetCopyIconState(bool isCopied)
    {
        if (imgCopyIcon == null) return;

        if (isCopied)
        {
            if (spriteCheckIcon != null) imgCopyIcon.sprite = spriteCheckIcon;
            imgCopyIcon.color = copyIconDoneColor;
        }
        else
        {
            if (spriteCopyIcon != null) imgCopyIcon.sprite = spriteCopyIcon;
            imgCopyIcon.color = copyIconNormalColor;
        }
    }

    public void Setup(CharacterProfileSO profile, string timestamp, string content, bool isGroupedWithPrevious)
    {
        // 在 ChatMessageItemUI.Setup(...) 最开头加上：
        if (txtMessageBody != null) txtMessageBody.gameObject.SetActive(true);
        if (imgSticker != null) imgSticker.gameObject.SetActive(false);
        if (codeBlockRoot != null) codeBlockRoot.SetActive(false);

        if (txtMessageBody != null)
            txtMessageBody.text = FormatMentions(content, characterDatabase);

        bool showHeader = !isGroupedWithPrevious;

        if (avatarGroup != null) avatarGroup.SetActive(showHeader);
        if (headerRow != null) headerRow.SetActive(showHeader);
        if (txtMessageBody != null)
        {
            string formatted = FormatMentions(content, characterDatabase);
            txtMessageBody.text = FormatHighlights(formatted);
        }
        if (imgSticker != null) imgSticker.gameObject.SetActive(false);
        if (codeBlockRoot != null) codeBlockRoot.SetActive(false);

        bool isPlayer = (profile != null && profile.characterId == "player");
        ApplySideAlignment(isPlayer);

        // 动态切换左侧列最小高度，防止连发短消息被强行撑出大空隙
        // if (leftColumnLayout != null)
        //     leftColumnLayout.minHeight = showHeader ? fullAvatarMinHeight : 0f;

        if (showHeader && profile != null)
        {
            if (imgAvatar != null)
                imgAvatar.sprite = profile.avatarSprite;

            if (imgAvatarShadow != null)
                imgAvatarShadow.color = profile.shadowColor;

            if (txtHeader != null)
            {
                string hexNameColor = ColorUtility.ToHtmlStringRGB(profile.nameColor);
                string nameRich = $"<color=#{hexNameColor}><b>{profile.displayName}</b></color>";
                string timeRich = $"<size=25><color=#FFFFFF8C>{timestamp}</color></size>";

                txtHeader.text = isPlayer
                    ? $"{timeRich}  {nameRich}"
                    : $"{nameRich}  {timeRich}";
            }
        }

        if (_rootLayout != null)
        {
            RectOffset pad = _rootLayout.padding;
            pad.top = Mathf.RoundToInt(showHeader ? newSpeakerTopPadding : compactTopPadding);
            _rootLayout.padding = pad;
        }
    }

    /// <summary>
    /// 将文本中的 "==重点内容==" 或 "[hl]重点内容[/hl]" 替换为统一的高亮色粗体
    /// </summary>
    private string FormatHighlights(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return rawText;

        string hex = ColorUtility.ToHtmlStringRGB(highlightTextColor);

        // 支持 ==重点== 简写
        if (rawText.Contains("=="))
        {
            rawText = System.Text.RegularExpressions.Regex.Replace(
                rawText,
                @"==(.+?)==",
                $"<color=#{hex}><b>$1</b></color>"
            );
        }

        // 同时支持 [hl]重点[/hl]（防止台词里真的要打两个等号 "==" 比较运算符时误伤）
        if (rawText.Contains("[hl]"))
        {
            rawText = System.Text.RegularExpressions.Regex.Replace(
                rawText,
                @"\[hl\](.+?)\[/hl\]",
                $"<color=#{hex}><b>$1</b></color>"
            );
        }

        return rawText;
    }

    private void ApplySideAlignment(bool isPlayer)
    {
        if (rootHorizontalLayout != null)
        {
            rootHorizontalLayout.reverseArrangement = isPlayer;
            rootHorizontalLayout.childAlignment = isPlayer ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        }

        if (textColumnVerticalLayout != null)
        {
            textColumnVerticalLayout.childAlignment = isPlayer ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        }

        if (headerRowHorizontalLayout != null)
        {
            headerRowHorizontalLayout.reverseArrangement = isPlayer;
            headerRowHorizontalLayout.childAlignment = isPlayer ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        }

        if (txtHeader != null)
        {
            txtHeader.alignment = isPlayer ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
        }

        if (txtMessageBody != null)
        {
            if (isPlayer)
            {
                // 先默认给 TopRight，防止单行短句在第一帧闪一下左边
                txtMessageBody.alignment = TextAlignmentOptions.TopRight;
                if (_alignRoutine != null) StopCoroutine(_alignRoutine);
                _alignRoutine = StartCoroutine(UpdatePlayerTextAlignmentNextFrame());
            }
            else
            {
                if (_alignRoutine != null) StopCoroutine(_alignRoutine);
                txtMessageBody.alignment = TextAlignmentOptions.TopLeft;
            }
        }
    }

    private System.Collections.IEnumerator UpdatePlayerTextAlignmentNextFrame()
    {
        // 等一帧，确保 LayoutGroup 已经算出 txtMessageBody 的真实宽度
        yield return null;
        if (txtMessageBody != null)
        {
            txtMessageBody.ForceMeshUpdate();
            txtMessageBody.alignment = (txtMessageBody.textInfo.lineCount <= 1)
                ? TextAlignmentOptions.TopRight
                : TextAlignmentOptions.TopLeft;
        }
        _alignRoutine = null;
    }

    /// <summary>
    /// 将当前消息节点直接转换为紧凑型“xxx 撤回了一条消息”系统提示行
    /// </summary>
    public void SetupAsRecalled(CharacterProfileSO profile)
    {
        ApplySideAlignment(false);
        if (avatarGroup != null) avatarGroup.SetActive(false);
        if (headerRow != null) headerRow.SetActive(false);
        if (txtMessageBody != null) txtMessageBody.gameObject.SetActive(true);
        if (imgSticker != null) imgSticker.gameObject.SetActive(false);
        if (codeBlockRoot != null) codeBlockRoot.SetActive(false);

        if (leftColumnLayout != null)
            leftColumnLayout.minHeight = 0f;

        if (_rootLayout != null)
        {
            RectOffset pad = _rootLayout.padding;
            pad.top = Mathf.RoundToInt(compactTopPadding);
            _rootLayout.padding = pad;
        }

        if (txtMessageBody != null)
        {
            string namePart = "Someone";
            if (profile != null)
            {
                string hex = ColorUtility.ToHtmlStringRGB(profile.nameColor);
                namePart = $"<color=#{hex}><b>{profile.displayName}</b></color>";
            }

            string suffix = LocalizationManager.CurrentLanguage == GameLanguage.EN
                ? " recalled a message"
                : " 撤回了一条消息";

            txtMessageBody.text = $"<color=#FFFFFF73>{namePart}{suffix}</color>";
        }
    }

    /// <summary>
    /// 将当前消息节点渲染为紧凑型系统通知行（自动给文本中出现的角色名/ID染上对应主题色）
    /// </summary>
    public void SetupAsSystem(string systemText, CharacterDatabaseSO characterDatabase = null)
    {
        ApplySideAlignment(false);
        if (avatarGroup != null) avatarGroup.SetActive(false);
        if (headerRow != null) headerRow.SetActive(false);
        if (txtMessageBody != null) txtMessageBody.gameObject.SetActive(true);
        if (imgSticker != null) imgSticker.gameObject.SetActive(false);
        if (codeBlockRoot != null) codeBlockRoot.SetActive(false);

        if (leftColumnLayout != null)
            leftColumnLayout.minHeight = 0f;

        if (_rootLayout != null)
        {
            RectOffset pad = _rootLayout.padding;
            pad.top = Mathf.RoundToInt(compactTopPadding);
            _rootLayout.padding = pad;
        }

        if (txtMessageBody != null)
        {
            string formattedText = HighlightCharacterNames(systemText, characterDatabase);
            txtMessageBody.text = $"<color=#FFFFFF73>{formattedText}</color>";
        }
    }

    /// <summary>
    /// 渲染表情包消息（保留头像与 Header 合并规则，正文区切换为表情图）
    /// </summary>
    public void SetupAsSticker(CharacterProfileSO profile, string timeText, StickerDatabaseSO.StickerEntry sticker, bool isGrouped)
    {
        // 先复用 Setup 初始化头像、名字、时间戳和顶部间距
        Setup(profile, timeText, string.Empty, isGrouped);

        if (txtMessageBody != null) txtMessageBody.gameObject.SetActive(false);

        if (imgSticker != null)
        {
            imgSticker.gameObject.SetActive(true);

            if (sticker != null && sticker.sprite != null)
            {
                imgSticker.sprite = sticker.sprite;

                if (stickerLayoutElement != null)
                {
                    float targetW = sticker.customWidth > 0f ? sticker.customWidth : defaultStickerSize;
                    float aspect = sticker.sprite.rect.height / Mathf.Max(1f, sticker.sprite.rect.width);
                    stickerLayoutElement.preferredWidth = targetW;
                    stickerLayoutElement.preferredHeight = targetW * aspect;
                }
            }
        }
    }

    /// <summary>
    /// 渲染代码块消息（保留头像与 Header 合并规则，正文区切换为带复制按钮的代码框）
    /// </summary>
    public void SetupAsCode(CharacterProfileSO profile, string timeText, string codeContent, bool isGrouped)
    {
        Setup(profile, timeText, string.Empty, isGrouped);

        if (txtMessageBody != null) txtMessageBody.gameObject.SetActive(false);
        if (imgSticker != null) imgSticker.gameObject.SetActive(false);
        if (codeBlockRoot != null) codeBlockRoot.SetActive(true);

        // 把 Ink 里写的字面量 "\n" 还原成真正的换行符
        string formattedCode = codeContent.Replace("<br>", "\n").Replace("\\n", "\n").Replace("[tab]", "    ");

        _rawCodeContent = formattedCode;
        if (txtCode != null)
        {
            txtCode.richText = false;
            txtCode.text = formattedCode;
        }

        if (_copyFeedbackRoutine != null)
        {
            StopCoroutine(_copyFeedbackRoutine);
            _copyFeedbackRoutine = null;
        }
        SetCopyIconState(isCopied: false);
    }

    private string HighlightCharacterNames(string rawText, CharacterDatabaseSO db)
    {
        if (string.IsNullOrEmpty(rawText) || db == null)
            return rawText;

        string result = rawText;

        // 先单独检查玩家自身档案（因为 playerProfile 不在 db.characters 列表中）
        if (db.playerProfile != null)
        {
            result = ApplyProfileColorHighlight(result, db.playerProfile);
        }

        if (db.characters != null)
        {
            foreach (var profile in db.characters)
            {
                if (profile == null || profile.characterId == "system") continue;
                result = ApplyProfileColorHighlight(result, profile);
            }
        }
        return result;
    }

    private string ApplyProfileColorHighlight(string text, CharacterProfileSO profile)
    {
        string hex = ColorUtility.ToHtmlStringRGB(profile.nameColor);
        if (!string.IsNullOrEmpty(profile.displayName) && text.Contains(profile.displayName))
            return text.Replace(profile.displayName, $"<color=#{hex}><b>{profile.displayName}</b></color>");
        if (!string.IsNullOrEmpty(profile.characterId) && text.Contains(profile.characterId))
            return text.Replace(profile.characterId, $"<color=#{hex}><b>{profile.characterId}</b></color>");
        return text;
    }

    /// <summary>
    /// 将对话文本中的 "@displayName"（含玩家最新昵称与全部群成员）高亮为对应角色的主题色
    /// </summary>
    private string FormatMentions(string rawText, CharacterDatabaseSO db)
    {
        if (string.IsNullOrEmpty(rawText) || !rawText.Contains("@") || db == null)
            return rawText;

        // 收集所有有效档案（玩家 + NPC），按 displayName 长度降序排，防止前缀重名互相干扰
        var profiles = new System.Collections.Generic.List<CharacterProfileSO>();
        if (db.playerProfile != null && !string.IsNullOrWhiteSpace(db.playerProfile.displayName))
            profiles.Add(db.playerProfile);

        if (db.characters != null)
        {
            foreach (var p in db.characters)
            {
                if (p != null && p.characterId != "system" && !string.IsNullOrWhiteSpace(p.displayName))
                    profiles.Add(p);
            }
        }

        profiles.Sort((a, b) => b.displayName.Length.CompareTo(a.displayName.Length));

        string result = rawText;
        foreach (var profile in profiles)
        {
            string mentionToken = "@" + profile.displayName.Trim();
            int idx = result.IndexOf(mentionToken, System.StringComparison.OrdinalIgnoreCase);
            if (idx < 0) continue;

            string hex = ColorUtility.ToHtmlStringRGB(profile.nameColor);
            // 循环替换所有出现的 @displayName，并保留原大小写或统一用标准 displayName
            int searchStart = 0;
            while ((idx = result.IndexOf(mentionToken, searchStart, System.StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                string matchedText = result.Substring(idx, mentionToken.Length);
                string replacement = $"<color=#{hex}><b>{matchedText}</b></color>";
                result = result.Remove(idx, mentionToken.Length).Insert(idx, replacement);
                searchStart = idx + replacement.Length;
            }
        }

        return result;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }
}