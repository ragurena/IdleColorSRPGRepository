using UnityEngine;

// キャラの登録表。新しい敵はここに1行足す。
// 画像は Assets/StreamingAssets/Character に、縦横が同じ正方形の PNG を置く。
// 初期所持は ID 1〜3 だけ。StartsOwned が false のキャラは、セーブに所持数が無いあいだ未所持。仲間化すると所持になる。
// 作者は人ID。0 は作者なし。画像を読んだあと、セーブが 0 でも登録表の作者を入れ直す。
public sealed class CharacterDefinition
{
    public uint Id;
    public string FileName;
    public string DisplayName;
    public bool StartsOwned;
    public int AuthorPersonId;

    public CharacterDefinition(uint id, string fileName, string displayName, bool startsOwned, int authorPersonId = 0)
    {
        Id = id;
        FileName = fileName;
        DisplayName = displayName;
        StartsOwned = startsOwned;
        AuthorPersonId = authorPersonId;
    }
}

public static class CharacterRoster
{
    // ID は 1〜CHARACTERS_ALL_NUM。
    public static readonly CharacterDefinition[] All =
    {
        new CharacterDefinition(1, "RedSlime8.png", "ミニレッドスライム", true, PersonIds.TeacherBlack),
        new CharacterDefinition(2, "GreenSlime8.png", "ミニグリーンスライム", true, PersonIds.TeacherBlack),
        new CharacterDefinition(3, "BlueSlime8.png", "ミニブルースライム", true, PersonIds.TeacherBlack),
        new CharacterDefinition(4, "GraySlime8.png", "ミニグレースライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(5, "WhiteSlime8.png", "ミニホワイトスライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(6, "RBlackCat8.png", "チビ黒猫R", false, PersonIds.TeacherBlack),
        new CharacterDefinition(7, "GBlackCat8.png", "チビ黒猫G", false, PersonIds.TeacherBlack),
        new CharacterDefinition(8, "BBlackCat8.png", "チビ黒猫B", false, PersonIds.TeacherBlack),
        new CharacterDefinition(9, "GrayCat8.png", "チビ灰猫", false, PersonIds.TeacherBlack),
        new CharacterDefinition(10, "WhiteCat8.png", "チビ白猫", false, PersonIds.TeacherBlack),
        new CharacterDefinition(11, "RedSlime16.png", "レッドスライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(12, "GreenSlime16.png", "グリーンスライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(13, "BlueSlime16.png", "ブルースライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(14, "GraySlime16.png", "グレースライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(15, "WhiteSlime16.png", "ホワイトスライム", false, PersonIds.TeacherBlack),
        new CharacterDefinition(16, "ペンカド_32.png", "ペンカド", false, PersonIds.ClassmateGreen),
        new CharacterDefinition(17, "モッシー_32.png", "モッシー", false, PersonIds.ClassmateGreen),
        new CharacterDefinition(18, "ネギュシ_32.png", "ネギュシ", false, PersonIds.ClassmateGreen),
        new CharacterDefinition(19, "ズンラゲ_64.png", "ズンラゲ", false, PersonIds.ClassmateGreen),
        new CharacterDefinition(20, "ネギュシ_64.png", "オオネギュシ", false, PersonIds.ClassmateGreen),
        new CharacterDefinition(21, "ミケ_32.png", "ミケ", false, PersonIds.ClassmateRed),
        new CharacterDefinition(22, "グルン_32.png", "グルン", false, PersonIds.ClassmateRed),
        new CharacterDefinition(23, "ベリー_32.png", "ベリー", false, PersonIds.ClassmateRed),
        new CharacterDefinition(24, "グレイズ_64.png", "グレイズ", false, PersonIds.ClassmateRed),
        new CharacterDefinition(25, "ベリル_64.png", "ベリル", false, PersonIds.ClassmateRed),
        new CharacterDefinition(26, "コウモリ_32.png", "コウモリ", false, PersonIds.ClassmateBlue),
        new CharacterDefinition(27, "カラス_32.png", "カラス", false, PersonIds.ClassmateBlue),
        new CharacterDefinition(28, "シャチ_32.png", "シャチ", false, PersonIds.ClassmateBlue),
        new CharacterDefinition(29, "オオカミ_64.png", "オオカミ", false, PersonIds.ClassmateBlue),
        new CharacterDefinition(30, "ブラックドラゴン_128.png", "ブラックドラゴン", false, PersonIds.ClassmateBlue),
        // テスト用。もう使わないので登録から外す（ID 枠はセーブ互換のため残す）。
        // new CharacterDefinition(31, "0064_slimeking_G.png", "GreenSlimeKing", false),
        // new CharacterDefinition(32, "0064_slimeking_B.png", "BlueSlimeKing", false),
        // new CharacterDefinition(33, "0016_akaneko.png", "赤ネコ", false),
        // new CharacterDefinition(34, "0016_midorineko.png", "緑ネコ", false),
        // new CharacterDefinition(35, "0016_aoneko.png", "青ネコ", false),
        // new CharacterDefinition(36, "0016_kuroneko.png", "黒ネコ", false),
        // new CharacterDefinition(37, "0016_shironeko.png", "白ネコ", false),
    };

    public static bool Contains(uint id)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i].Id == id)
                return true;
        }
        return false;
    }

    public static void RegisterAll(CharacterClass[] characters)
    {
        if (characters == null)
            return;

        for (int i = 0; i < All.Length; i++)
        {
            CharacterDefinition def = All[i];
            if (def.Id == 0 || def.Id >= characters.Length || characters[def.Id] == null)
                continue;

            string path = Application.persistentDataPath + "/Character/" + def.FileName;
            characters[def.Id].MakeCharacter(path, def.Id, def.DisplayName);
            if (!def.StartsOwned && characters[def.Id].ID == def.Id)
            {
                characters[def.Id].OwnedNumCur = 0;
                characters[def.Id].OwnedNumMax = 0;
            }
        }
        ApplyAuthors(characters);
    }

    // 登録表に作者があるキャラへ入れる。セーブの 0 よりこちらを優先する。
    public static void ApplyAuthors(CharacterClass[] characters)
    {
        if (characters == null)
            return;
        for (int i = 0; i < All.Length; i++)
        {
            CharacterDefinition def = All[i];
            if (def.AuthorPersonId <= 0 || def.Id == 0 || def.Id >= characters.Length)
                continue;
            CharacterClass character = characters[def.Id];
            if (character == null || character.ID != def.Id)
                continue;
            character.AuthorPersonId = def.AuthorPersonId;
            character.AuthorSpecified = true;
        }
    }
}
