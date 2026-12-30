using System.Collections.Generic;
using System.IO;
using UnityEngine;

// スチル画像。ファイル名はスチル名。名前1.png からの連番は1枚のスチルとして扱う。
// タイトルスチルは TitleStill、ストーリーは StoryStill / story、その他は still を見る。
public static class StillImages
{
    static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, string[]> Frames = new Dictionary<string, string[]>();

    public static string[] FrameFiles(StillKind kind, string stillName)
    {
        if (string.IsNullOrEmpty(stillName))
            return new string[0];
        string key = ((int)kind).ToString() + ":" + stillName;
        string[] cached;
        if (Frames.TryGetValue(key, out cached) && cached != null)
            return cached;
        string[] found = FindFrames(kind, stillName);
        Frames[key] = found;
        return found;
    }

    public static Sprite SpriteOf(StillKind kind, string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;
        string key = ((int)kind).ToString() + ":" + fileName;
        Sprite cached;
        if (Sprites.TryGetValue(key, out cached) && cached != null)
            return cached;
        Texture2D texture = Read(kind, fileName);
        if (texture == null)
            return null;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        Sprites[key] = sprite;
        return sprite;
    }

    public static Sprite FirstSprite(StillDef def)
    {
        if (def == null)
            return null;
        string[] frames = FrameFiles(def.Kind, def.Name);
        if (frames == null || frames.Length == 0)
            return null;
        return SpriteOf(def.Kind, frames[0]);
    }

    public static string[] FileNames(StillKind kind)
    {
        List<string> names = new List<string>();
        StillDef[] all = StillCatalog.All;
        if (all == null)
            return new string[0];
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null || def.Kind != kind)
                continue;
            AddCopyNames(names, def.Name);
        }
        return names.ToArray();
    }

    public static void ClearFrameCache()
    {
        Frames.Clear();
    }

    public static void CopyFromFolder(StillKind kind, string sourceDirectory)
    {
        if (string.IsNullOrEmpty(sourceDirectory) || !Directory.Exists(sourceDirectory))
            return;
        string destDir = Path.Combine(Application.persistentDataPath, PersistFolder(kind));
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        string[] files = Directory.GetFiles(sourceDirectory, "*.png", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++)
        {
            string dest = Path.Combine(destDir, Path.GetFileName(files[i]));
            File.Copy(files[i], dest, true);
        }
        Frames.Clear();
    }

    public static string StreamingFolder(StillKind kind)
    {
        switch (kind)
        {
            case StillKind.Title: return "TitleStill";
            case StillKind.Story: return "story";
            default: return "still";
        }
    }

    public static string PersistFolder(StillKind kind)
    {
        return StreamingFolder(kind);
    }

    static string[] FindFrames(StillKind kind, string stillName)
    {
        List<string> frames = new List<string>();
        for (int i = 1; i <= 24; i++)
        {
            string numbered = stillName + i.ToString() + ".png";
            if (!Exists(kind, numbered))
                break;
            frames.Add(numbered);
        }
        if (frames.Count > 0)
            return frames.ToArray();
        string single = stillName + ".png";
        if (Exists(kind, single))
            return new string[] { single };
        if (stillName.EndsWith(".png"))
        {
            if (Exists(kind, stillName))
                return new string[] { stillName };
        }
        return new string[0];
    }

    static void AddCopyNames(List<string> names, string stillName)
    {
        if (string.IsNullOrEmpty(stillName))
            return;
        Add(names, stillName + ".png");
        for (int i = 1; i <= 24; i++)
            Add(names, stillName + i.ToString() + ".png");
    }

    static void Add(List<string> names, string fileName)
    {
        if (string.IsNullOrEmpty(fileName) || names.Contains(fileName))
            return;
        names.Add(fileName);
    }

    static bool Exists(StillKind kind, string fileName)
    {
        return !string.IsNullOrEmpty(FindPath(kind, fileName));
    }

    static Texture2D Read(StillKind kind, string fileName)
    {
        string path = FindPath(kind, fileName);
        if (string.IsNullOrEmpty(path))
            return null;
        return Load(path);
    }

    static string FindPath(StillKind kind, string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;
#if UNITY_EDITOR
        string editor = EditorFolder(kind);
        if (!string.IsNullOrEmpty(editor))
        {
            string images = Path.Combine(Application.dataPath, "Images", editor, fileName);
            if (File.Exists(images))
                return images;
        }
        if (kind == StillKind.Story)
        {
            string story = Path.Combine(Application.dataPath, "Images", "story", fileName);
            if (File.Exists(story))
                return story;
        }
#endif
        string persistent = Path.Combine(Application.persistentDataPath, PersistFolder(kind), fileName);
        if (File.Exists(persistent))
            return persistent;
        string streaming = Path.Combine(Application.streamingAssetsPath, StreamingFolder(kind), fileName);
        if (File.Exists(streaming))
            return streaming;
        return null;
    }

    static string EditorFolder(StillKind kind)
    {
        switch (kind)
        {
            case StillKind.Title: return "TitleStill";
            case StillKind.Story: return "StoryStill";
            default: return "still";
        }
    }

    static Texture2D Load(string path)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(bytes))
                return texture;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("スチル画像を読めませんでした。 " + path + " " + exception.Message);
        }
        return null;
    }
}
