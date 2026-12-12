using UnityEngine;

// ガチャ用スチル定義。IDは一度付けたら変えない。あとから行を足してよい。
// CharacterId / StoryId / StageId は将来のキャンペーン解放用の仮紐付け。0は未設定。
public sealed class StillDef
{
    public readonly int Id;
    public readonly string Title;
    public readonly string Memo;
    public readonly string FileName;
    public readonly Color Tint;
    public readonly int Weight;
    public readonly uint CharacterId;
    public readonly int StoryId;
    public readonly int StageId;

    public StillDef(int id, string title, string memo, string fileName, Color tint, int weight, uint characterId, int storyId, int stageId)
    {
        Id = id;
        Title = title ?? "";
        Memo = memo ?? "";
        FileName = fileName ?? "";
        Tint = tint;
        Weight = weight < 1 ? 1 : weight;
        CharacterId = characterId;
        StoryId = storyId;
        StageId = stageId;
    }
}

public static class StillCatalog
{
    public const int MaxCopies = 5;

    public static readonly StillDef[] All =
    {
        new StillDef(
            1,
            "朝の机",
            "色を待つ絵が、窓辺に置かれていた。",
            "",
            new Color(0.55f, 0.42f, 0.28f, 1f),
            100,
            1,
            101,
            1),
        new StillDef(
            2,
            "森の影",
            "木陰の影は、こちらを見ていた。",
            "",
            new Color(0.22f, 0.38f, 0.28f, 1f),
            100,
            11,
            104,
            2),
        new StillDef(
            3,
            "道の光",
            "足を止めても、道はそのまま残る。",
            "",
            new Color(0.28f, 0.34f, 0.55f, 1f),
            100,
            16,
            107,
            3),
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
