using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public static class NativeFileBrowser
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct OpenFileName
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public string lpstrFilter;
        public string lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public string lpstrFile;
        public int nMaxFile;
        public string lpstrFileTitle;
        public int nMaxFileTitle;
        public string lpstrInitialDir;
        public string lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public string lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public string lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", SetLastError = true, ThrowOnUnmappableChar = true, CharSet = CharSet.Auto)]
    private static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter,
        int X, int Y, int cx, int cy, uint uFlags);

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    /// <summary>
    /// 弹出系统文件选择框挑选图片，返回图片路径（取消则返回 null）
    /// </summary>
    public static string OpenImageFileDialog(string title = "Select Avatar Image")
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        IntPtr hWnd = GetActiveWindow();

        var ofn = new OpenFileName();
        ofn.lStructSize = Marshal.SizeOf(ofn);
        ofn.hwndOwner = hWnd; // 【关键】绑定父窗口句柄，使文件对话框浮在游戏窗口之上
        ofn.lpstrFilter = "Image Files (*.png;*.jpg;*.jpeg)\0*.png;*.jpg;*.jpeg\0All Files (*.*)\0*.*\0";
        ofn.lpstrFile = new string(new char[512]);
        ofn.nMaxFile = ofn.lpstrFile.Length;
        ofn.lpstrFileTitle = new string(new char[128]);
        ofn.nMaxFileTitle = ofn.lpstrFileTitle.Length;
        ofn.lpstrTitle = title;
        // OFN_EXPLORER (0x00080000) | OFN_FILEMUSTEXIST (0x00001000) | OFN_PATHMUSTEXIST (0x00000800) | OFN_NOCHANGEDIR (0x00000008)
        ofn.Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // 仅在打包运行环境下临时取消游戏窗口的全局置顶，防止压住文件管理器
        if (hWnd != IntPtr.Zero)
        {
            SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }
#endif
        try
        {
            if (GetOpenFileName(ofn))
            {
                // 去掉 Windows API 缓冲区末尾的 '\0' 空字符
                int nullIdx = ofn.lpstrFile.IndexOf('\0');
                return nullIdx >= 0 ? ofn.lpstrFile.Substring(0, nullIdx) : ofn.lpstrFile;
            }
        }
        finally
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // 选完图片或取消后恢复全局置顶
            if (hWnd != IntPtr.Zero)
            {
                SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
#endif
        }
#endif
        return null;
    }

    /// <summary>
    /// 将选中的图片裁剪/拷贝到存档目录并生成居中正方形 Sprite（防止长图拉伸变形）
    /// </summary>
    public static Sprite ImportAndCreateAvatarSprite(string sourcePath, out string savedFileName)
    {
        savedFileName = "custom_avatar.png";
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath)) return null;

        byte[] rawBytes = File.ReadAllBytes(sourcePath);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(rawBytes)) return null;

        // 持久化存一份进 persistentDataPath
        string destPath = Path.Combine(Application.persistentDataPath, savedFileName);
        File.WriteAllBytes(destPath, tex.EncodeToPNG());

        return CreateCenterSquareSprite(tex);
    }

    public static Sprite LoadSavedAvatarSprite(string savedFileName)
    {
        if (string.IsNullOrEmpty(savedFileName)) return null;
        string path = Path.Combine(Application.persistentDataPath, savedFileName);
        if (!File.Exists(path)) return null;

        byte[] bytes = File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(bytes)) return null;

        return CreateCenterSquareSprite(tex);
    }

    private static Sprite CreateCenterSquareSprite(Texture2D sourceTex)
    {
        // 1. 计算原图正中间最大正方形区域
        int size = Mathf.Min(sourceTex.width, sourceTex.height);
        int startX = (sourceTex.width - size) / 2;
        int startY = (sourceTex.height - size) / 2;

        // 2. 直接提取中心正方形区域像素，生成独立的 1:1 正方形 Texture2D
        Color[] squarePixels = sourceTex.GetPixels(startX, startY, size, size);
        Texture2D squareTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        squareTex.SetPixels(squarePixels);
        squareTex.Apply();

        // 销毁临时的原始非正方形贴图释放内存
        UnityEngine.Object.Destroy(sourceTex);

        return Sprite.Create(squareTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>
    /// 将选中的图片裁剪为居中正方形 Sprite；persistToDisk 为 false 时仅留在内存中，不写入本地存档目录
    /// </summary>
    public static Sprite ImportAndCreateAvatarSprite(string sourcePath, out string savedFileName, bool persistToDisk = true)
    {
        savedFileName = "custom_avatar.png";
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath)) return null;

        byte[] rawBytes = File.ReadAllBytes(sourcePath);
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(rawBytes)) return null;

        if (persistToDisk)
        {
            string destPath = Path.Combine(Application.persistentDataPath, savedFileName);
            File.WriteAllBytes(destPath, tex.EncodeToPNG());
        }

        return CreateCenterSquareSprite(tex);
    }

    public static void DeleteSavedAvatar(string savedFileName)
    {
        if (string.IsNullOrEmpty(savedFileName)) return;
        string path = Path.Combine(Application.persistentDataPath, savedFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}