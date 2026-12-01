using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterDatabase", menuName = "DH/Character Database")]
public class CharacterDatabaseSO : ScriptableObject
{
    [Header("置顶大群配置")]
    public string groupSessionId = "group_dh";
    public string groupDisplayName = "THIS IS DH!";
    public Sprite groupAvatarSprite;

    [Header("玩家自身配置 (用于右侧气泡或记录)")]
    public CharacterProfileSO playerProfile;

    [Header("玩家默认初始信息（每次新开档复位用）")]
    [SerializeField] private string defaultPlayerName = "Guest_9941";
    [SerializeField] private Sprite defaultPlayerAvatar;
    [SerializeField] private Color defaultPlayerColor = new Color(0.98f, 0.57f, 0.24f, 1f);

    [Header("全部 NPC 角色列表")]
    public List<CharacterProfileSO> characters = new List<CharacterProfileSO>();

    private Dictionary<string, CharacterProfileSO> _lookupCache;

    public void InitializeCache()
    {
        _lookupCache = new Dictionary<string, CharacterProfileSO>();

        if (playerProfile != null && !string.IsNullOrEmpty(playerProfile.characterId))
        {
            _lookupCache[playerProfile.characterId] = playerProfile;
        }

        foreach (var profile in characters)
        {
            if (profile != null && !string.IsNullOrEmpty(profile.characterId))
            {
                _lookupCache[profile.characterId] = profile;
            }
        }
    }

    public CharacterProfileSO GetProfile(string characterId)
    {
        if (_lookupCache == null) InitializeCache();
        if (string.IsNullOrEmpty(characterId)) return null;

        _lookupCache.TryGetValue(characterId, out var profile);
        return profile;
    }

    public SessionData CreateGroupSessionData()
    {
        return new SessionData
        {
            sessionId = groupSessionId,
            displayName = groupDisplayName,
            avatarSprite = groupAvatarSprite,
            lastMessageTime = 0d
        };
    }

    /// <summary>
    /// 将当前存档中的玩家自定义昵称、头像、主题色同步到 "player" 档案上
    /// </summary>
    public void ApplyPlayerProfileFromSave()
    {
        var save = SaveManager.CurrentSave;
        var targetProfile = GetProfile("player");
        if (save == null || targetProfile == null) return;

        // 1. 昵称（无自定义则恢复默认 Guest_9941）
        targetProfile.displayName = !string.IsNullOrWhiteSpace(save.playerNickname)
            ? save.playerNickname
            : defaultPlayerName;

        // 2. 头像（无本地导入图片则恢复默认头像）
        Sprite customAvatar = NativeFileBrowser.LoadSavedAvatarSprite(save.playerAvatarFileName);
        targetProfile.avatarSprite = customAvatar != null ? customAvatar : defaultPlayerAvatar;

        // 3. 主题色
        if (!string.IsNullOrEmpty(save.playerColorHex) && ColorUtility.TryParseHtmlString(save.playerColorHex, out Color parsedColor))
        {
            targetProfile.nameColor = parsedColor;
            targetProfile.shadowColor = parsedColor;
        }
        else
        {
            targetProfile.nameColor = defaultPlayerColor;
            targetProfile.shadowColor = defaultPlayerColor;
        }
    }
}