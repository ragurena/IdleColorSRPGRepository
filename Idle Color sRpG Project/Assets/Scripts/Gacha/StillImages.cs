using System.Collections.Generic;
using System.IO;
using UnityEngine;

// スチル画像。必要なときだけ読み、全枚常駐はしない。ファイルが無いときは null（色背景を使う）。
public static class StillImages
{
    static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    public static Sprite SpriteOf(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;
        Sprite cached;
        if (Sprites.TryGetValue(fileName, out cached) && cached != null)
            return cached;
        Texture2D texture = Read(fileName);
        if (texture == null)
            return null;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        Sprites[fileName] = sprite;
        return sprite;
    }

    public static void Release(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return;
        Sprite sprite;
        if (!Sprites.TryGetValue(fileName, out sprite))
            return;
        Sprites.Remove(fileName);
        if (sprite != null)
        {
            Texture2D texture = sprite.texture;
            Object.Destroy(sprite);
            if (texture != null)
                Object.Destroy(texture);
        }
    }

    static Texture2D Read(string fileName)
    {
#if UNITY_EDITOR
        string images = Path.Combine(Application.dataPath, "Images", "still", fileName);
        if (File.Exists(images))
            return Load(images);
#endif
        string persistent = Path.Combine(Application.persistentDataPath, "still", fileName);
        if (File.Exists(persistent))
            return Load(persistent);
        string streaming = Path.Combine(Application.streamingAssetsPath, "still", fileName);
        if (File.Exists(streaming))
            return Load(streaming);
        return null;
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
