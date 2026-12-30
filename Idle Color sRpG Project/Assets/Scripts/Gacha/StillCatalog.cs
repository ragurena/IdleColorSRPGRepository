using UnityEngine;

public enum StillKind
{
    Title,
    Story,
    Other
}

// ガチャ用スチル定義。IDは一度付けたら変えない。あとから行を足してよい。
// Name は拡張子なしのスチル名。画像は 名前.png、または 名前1.png からの連番。
// CharacterId / StoryId / StageId は将来のキャンペーン解放用の仮紐付け。0は未設定。
public sealed class StillDef
{
    public readonly int Id;
    public readonly StillKind Kind;
    public readonly string Name;
    public readonly string Memo;
    public readonly Color Tint;
    public readonly int Weight;
    public readonly uint CharacterId;
    public readonly int StoryId;
    public readonly int StageId;

    public StillDef(int id, StillKind kind, string name, string memo, Color tint, int weight, uint characterId, int storyId, int stageId)
    {
        Id = id;
        Kind = kind;
        Name = name ?? "";
        Memo = memo ?? "";
        Tint = tint;
        Weight = weight < 1 ? 1 : weight;
        CharacterId = characterId;
        StoryId = storyId;
        StageId = stageId;
    }

    public string Title
    {
        get { return Name; }
    }

    public string FileName
    {
        get
        {
            string[] frames = StillImages.FrameFiles(Kind, Name);
            return frames != null && frames.Length > 0 ? frames[0] : "";
        }
    }
}

public static class StillCatalog
{
    public const int MaxCopies = 5;

    public static readonly StillDef[] All =
    {
        new StillDef(1, StillKind.Title, "始まりの春", "", new Color(0.18f, 0.20f, 0.28f, 1f), 100, 0, 0, 0),
        new StillDef(2, StillKind.Story, "いつもの駄弁り", "", new Color(0.28f, 0.32f, 0.40f, 1f), 100, 0, 101, 0),
        new StillDef(3, StillKind.Story, "今はここに", "", new Color(0.30f, 0.34f, 0.42f, 1f), 100, 0, 102, 0),
        new StillDef(4, StillKind.Story, "実習開始", "", new Color(0.26f, 0.30f, 0.38f, 1f), 100, 0, 103, 0),
    };

    public static StillDef Find(int id)
    {
        if (All == null || id <= 0)
            return null;
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i] != null && All[i].Id == id)
                return All[i];
        }
        return null;
    }

    public static string KindLabel(StillKind kind)
    {
        switch (kind)
        {
            case StillKind.Title: return "タイトルスチル";
            case StillKind.Story: return "ストーリースチル";
            default: return "その他スチル";
        }
    }

    public static string CharacterLabel(uint characterId)
    {
        if (characterId == 0 || CharacterRoster.All == null)
            return "―";
        for (int i = 0; i < CharacterRoster.All.Length; i++)
        {
            CharacterDefinition def = CharacterRoster.All[i];
            if (def != null && def.Id == characterId)
                return def.DisplayName;
        }
        return "キャラ" + characterId.ToString();
    }
}
