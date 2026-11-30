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

    [Header("排版间距配置")]
    [SerializeField] private float fullAvatarMinHeight = 115f;
    [SerializeField] private float newSpeakerTopPadding = 18f;
    [SerializeField] private float compactTopPadding = 0f;

    private HorizontalLayoutGroup _rootLayout;

    private void Awake()
    {
        _rootLayout = GetComponent<HorizontalLayoutGroup>();
    }

    public void Setup(CharacterProfileSO profile, string timestamp, string content, bool isGroupedWithPrevious)
    {
        if (txtMessageBody != null)
            txtMessageBody.text = content;

        bool showHeader = !isGroupedWithPrevious;

        if (avatarGroup != null) avatarGroup.SetActive(showHeader);
        if (headerRow != null) headerRow.SetActive(showHeader);

        // 动态切换左侧列最小高度，防止连发短消息被强行撑出大空隙
        // if (leftColumnLayout != null)
        //     leftColumnLayout.minHeight = showHeader ? fullAvatarMinHeight : 0f;

        if (showHeader && profile != null)
        {
            if (imgAvatar != null && profile.avatarSprite != null)
                imgAvatar.sprite = profile.avatarSprite;

            if (imgAvatarShadow != null)
                imgAvatarShadow.color = profile.shadowColor;

            if (txtHeader != null)
            {
                string hexNameColor = ColorUtility.ToHtmlStringRGB(profile.nameColor);
                txtHeader.text = $"<color=#{hexNameColor}><b>{profile.displayName}</b></color>  <size=25><color=#FFFFFF8C>{timestamp}</color></size>";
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
    /// 将当前消息节点直接转换为紧凑型“xxx 撤回了一条消息”系统提示行
    /// </summary>
    public void SetupAsRecalled(CharacterProfileSO profile)
    {
        if (avatarGroup != null) avatarGroup.SetActive(false);
        if (headerRow != null) headerRow.SetActive(false);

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
        if (avatarGroup != null) avatarGroup.SetActive(false);
        if (headerRow != null) headerRow.SetActive(false);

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

    private string HighlightCharacterNames(string rawText, CharacterDatabaseSO db)
    {
        if (string.IsNullOrEmpty(rawText) || db == null || db.characters == null)
            return rawText;

        string result = rawText;
        foreach (var profile in db.characters)
        {
            if (profile == null || profile.characterId == "system") continue;

            string hex = ColorUtility.ToHtmlStringRGB(profile.nameColor);

            // 优先匹配显示名称（如 "4x4"、"Zephyr"、"^v^"）
            if (!string.IsNullOrEmpty(profile.displayName) && result.Contains(profile.displayName))
            {
                result = result.Replace(profile.displayName, $"<color=#{hex}><b>{profile.displayName}</b></color>");
            }
            // 若未匹配到 displayName，再尝试匹配 characterId（如 "4x4"、"zephyr"）
            else if (!string.IsNullOrEmpty(profile.characterId) && result.Contains(profile.characterId))
            {
                result = result.Replace(profile.characterId, $"<color=#{hex}><b>{profile.characterId}</b></color>");
            }
        }
        return result;
    }
}