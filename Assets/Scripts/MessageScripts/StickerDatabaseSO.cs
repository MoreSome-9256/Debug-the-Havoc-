using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StickerDatabase", menuName = "DH/Sticker Database")]
public class StickerDatabaseSO : ScriptableObject
{
    [Serializable]
    public class StickerEntry
    {
        [Tooltip("剧本中使用的Key，如 error_lol、error_speechless")]
        public string stickerId;
        public Sprite sprite;
        [Tooltip("可选：指定显示宽度，高度按原图比例自动适配（填 0 则使用默认尺寸）")]
        public float customWidth = 0f;
    }

    public List<StickerEntry> stickers = new List<StickerEntry>();

    private Dictionary<string, StickerEntry> _lookup;

    public StickerEntry GetSticker(string stickerId)
    {
        if (string.IsNullOrEmpty(stickerId)) return null;

        if (_lookup == null)
        {
            _lookup = new Dictionary<string, StickerEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in stickers)
            {
                if (s != null && !string.IsNullOrEmpty(s.stickerId))
                    _lookup[s.stickerId.Trim()] = s;
            }
        }

        _lookup.TryGetValue(stickerId.Trim(), out var entry);
        return entry;
    }
}