using System.Collections.Generic;
using UnityEngine;

// 戦っていないバトル画面の背景。メインクエストを受け取ると、その行の絵に変わる。
// 仮の一色。差し替えるときは Assets/Resources の同じファイル名で上書きする。
public static class BattleStandbyCatalog
{
    public struct Entry
    {
        public readonly int QuestId;
        public readonly string ResourceName;

        public Entry(int questId, string resourceName)
        {
            QuestId = questId;
            ResourceName = resourceName;
        }
    }

    // クエストIDの小さい順。表示は、受け取り済みのうち一番後ろの行。
    public static readonly Entry[] All =
    {
        new Entry(5, "battle_standby_005"),
        new Entry(10, "battle_standby_010"),
        new Entry(15, "battle_standby_015"),
        new Entry(20, "battle_standby_020"),
        new Entry(25, "battle_standby_025"),
        new Entry(30, "battle_standby_030"),
        new Entry(32, "battle_standby_032"),
        new Entry(35, "battle_standby_035"),
        new Entry(40, "battle_standby_040"),
        new Entry(42, "battle_standby_042"),
        new Entry(45, "battle_standby_045"),
        new Entry(46, "battle_standby_046"),
        new Entry(47, "battle_standby_047"),
        new Entry(48, "battle_standby_048"),
        new Entry(52, "battle_standby_052"),
        new Entry(55, "battle_standby_055"),
        new Entry(65, "battle_standby_065"),
        new Entry(85, "battle_standby_085"),
        new Entry(105, "battle_standby_105"),
        new Entry(115, "battle_standby_115"),
        new Entry(205, "battle_standby_205"),
    };

    static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    static readonly HashSet<string> Missing = new HashSet<string>();

    public static string ResourceFor(System.Func<int, bool> claimed)
    {
        if (claimed == null)
            return null;
        string name = null;
        for (int i = 0; i < All.Length; i++)
        {
            if (claimed(All[i].QuestId))
                name = All[i].ResourceName;
        }
        return name;
    }

    public static Sprite SpriteFor(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName))
            return null;
        Sprite cached;
        if (Sprites.TryGetValue(resourceName, out cached))
            return cached;
        if (Missing.Contains(resourceName))
            return null;

        Sprite sprite = Resources.Load<Sprite>(resourceName);
        if (sprite == null)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourceName);
            if (tex != null)
                sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        if (sprite == null)
        {
            Missing.Add(resourceName);
            Debug.LogWarning("バトル待機の背景が見つかりません: Resources/" + resourceName);
            return null;
        }
        Sprites[resourceName] = sprite;
        return sprite;
    }
}
