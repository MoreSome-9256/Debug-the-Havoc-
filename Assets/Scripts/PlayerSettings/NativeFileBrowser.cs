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

    /// <summary>
    /// 弹出系统文件选择框挑选图片，返回图片路径（取消则返回 null）
    /// </summary>
    public static string OpenImageFileDialog(string title = "Select Avatar Image")
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        var ofn = new OpenFileName();
        ofn.lStructSize = Marshal.SizeOf(ofn);
        ofn.lpstrFilter = "Image Files (*.png;*.jpg;*.jpeg)\0*.png;*.jpg;*.jpeg\0All Files (*.*)\0*.*\0";
        ofn.lpstrFile = new string(new char[512]);
        ofn.nMaxFile = ofn.lpstrFile.Length;
        ofn.lpstrFileTitle = new string(new char[128]);
        ofn.nMaxFileTitle = ofn.lpstrFileTitle.Length;
        ofn.lpstrTitle = title;
        // OFN_EXPLORER (0x00080000) | OFN_FILEMUSTEXIST (0x00001000) | OFN_PATHMUSTEXIST (0x00000800) | OFN_NOCHANGEDIR (0x00000008)
        ofn.Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;

        if (GetOpenFileName(ofn))
        {
            // 【关键修复】去掉 Windows API 缓冲区末尾的 '\0' 空字符
            int nullIdx = ofn.lpstrFile.IndexOf('\0');
            return nullIdx >= 0 ? ofn.lpstrFile.Substring(0, nullIdx) : ofn.lpstrFile;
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

    private static Sprite CreateCenterSquareSprite(Texture2D tex)
    {
        // 自动取中心最大正方形区域，避免玩家选了 16:9 壁纸导致圆形头像压扁
        int size = Mathf.Min(tex.width, tex.height);
        int x = (tex.width - size) / 2;
        int y = (tex.height - size) / 2;
        return Sprite.Create(tex, new Rect(x, y, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}