using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SimpleColorPickerUI : MonoBehaviour
{
    [Header("调色盘控件")]
    [SerializeField] private RawImage svPanelImage;   // 饱和度/明度二维面板
    [SerializeField] private RectTransform svCursor;  // 面板上的取色圆环指示器
    [SerializeField] private Slider hueSlider;        // 色相滑条 (0 ~ 1)
    [SerializeField] private RawImage hueBarImage;    // 彩虹色相背景条
    [SerializeField] private Button[] quickSwatches;  // 可选：底部快捷色块

    public event Action<Color> OnColorChanged;

    private Texture2D _svTex;
    private float _h = 0.08f; // 默认橙色系
    private float _s = 0.85f;
    private float _v = 0.98f;

    private void Awake()
    {
        EnsureTexturesInitialized();

        if (hueSlider != null)
        {
            hueSlider.minValue = 0f;
            hueSlider.maxValue = 1f;
            hueSlider.onValueChanged.AddListener(h =>
            {
                _h = h;
                RebuildSVTexture();
                NotifyColor();
            });
        }

        if (svPanelImage != null)
        {
            var trigger = svPanelImage.gameObject.GetComponent<EventTrigger>() ?? svPanelImage.gameObject.AddComponent<EventTrigger>();
            AddEvent(trigger, EventTriggerType.PointerDown, OnSVPointer);
            AddEvent(trigger, EventTriggerType.Drag, OnSVPointer);
        }

        if (quickSwatches != null)
        {
            foreach (var btn in quickSwatches)
            {
                if (btn == null) continue;
                Image img = btn.GetComponent<Image>();
                if (img != null)
                {
                    Color c = img.color;
                    btn.onClick.AddListener(() => SetColor(c));
                }
            }
        }
    }

    private void EnsureTexturesInitialized()
    {
        if (_svTex == null)
        {
            GenerateHueTexture();
            _svTex = new Texture2D(128, 128, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            if (svPanelImage != null) svPanelImage.texture = _svTex;
            RebuildSVTexture();
        }
    }

    public void SetColor(Color color)
    {
        EnsureTexturesInitialized();
        Color.RGBToHSV(color, out _h, out _s, out _v);
        if (hueSlider != null) hueSlider.SetValueWithoutNotify(_h);
        RebuildSVTexture();
        UpdateCursorPosition();
        NotifyColor();
    }

    private void OnSVPointer(BaseEventData baseData)
    {
        if (svPanelImage == null) return;
        var pointer = (PointerEventData)baseData;
        RectTransform rt = svPanelImage.rectTransform;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, pointer.position, pointer.pressEventCamera, out Vector2 localPos))
        {
            Rect r = rt.rect;
            _s = Mathf.Clamp01((localPos.x - r.xMin) / r.width);
            _v = Mathf.Clamp01((localPos.y - r.yMin) / r.height);
            UpdateCursorPosition();
            NotifyColor();
        }
    }

    private void UpdateCursorPosition()
    {
        if (svCursor == null || svPanelImage == null) return;
        Rect r = svPanelImage.rectTransform.rect;
        svCursor.anchoredPosition = new Vector2(r.xMin + _s * r.width, r.yMin + _v * r.height);
    }

    private void RebuildSVTexture()
    {
        int w = _svTex.width;
        int h = _svTex.height;
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float s = (float)x / (w - 1);
                pixels[y * w + x] = Color.HSVToRGB(_h, s, v);
            }
        }
        _svTex.SetPixels(pixels);
        _svTex.Apply();
    }

    private void GenerateHueTexture()
    {
        if (hueBarImage == null) return;
        Texture2D tex = new Texture2D(256, 1, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 256; x++)
        {
            tex.SetPixel(x, 0, Color.HSVToRGB((float)x / 255f, 1f, 1f));
        }
        tex.Apply();
        hueBarImage.texture = tex;
    }

    private void NotifyColor()
    {
        OnColorChanged?.Invoke(Color.HSVToRGB(_h, _s, _v));
    }

    private void AddEvent(EventTrigger trigger, EventTriggerType type, Action<BaseEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }
}