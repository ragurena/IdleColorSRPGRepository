using System.Collections.Generic;
using System.Globalization;
using System.IO;

// キャラ選択の並び。0 が ID、初期は昇順。
public enum CharacterSelectSortKey
{
    Id = 0,
    Attribute = 1,
    Level = 2,
    CreateR = 3,
    PixelPerSec = 4,
    Hp = 5,
    Atk = 6,
    Def = 7,
    Luk = 8,
    Spd = 9,
    CreateG = 10,
    CreateB = 11,
    Size = 12
}

public sealed class CharacterSelectSortChoice
{
    public int Key = (int)CharacterSelectSortKey.Id;
    public bool Ascending = true;

    public bool IsDefault()
    {
        return Matches(CharacterSelectSortSave.IdAscending());
    }

    public bool Matches(CharacterSelectSortChoice other)
    {
        if (other == null)
            return false;
        return Key == other.Key && Ascending == other.Ascending;
    }

    public void Reset()
    {
        Key = (int)CharacterSelectSortKey.Id;
        Ascending = true;
    }

    public void Clamp()
    {
        if (Key < (int)CharacterSelectSortKey.Id || Key > (int)CharacterSelectSortKey.Size)
            Key = (int)CharacterSelectSortKey.Id;
    }
}

// 枠ごとの並び。既定のままの枠はセーブに書かない。
public sealed class CharacterSelectSortSave
{
    readonly Dictionary<string, CharacterSelectSortChoice> _choices = new Dictionary<string, CharacterSelectSortChoice>();

    public void Reset()
    {
        _choices.Clear();
    }

    public CharacterSelectSortChoice Get(string slot)
    {
        CharacterSelectSortChoice choice;
        if (string.IsNullOrEmpty(slot) || !_choices.TryGetValue(slot, out choice) || choice == null)
            return DefaultOf(slot);
        choice.Clamp();
        return choice;
    }

    public void Set(string slot, int key, bool ascending)
    {
        if (string.IsNullOrEmpty(slot))
            return;
        CharacterSelectSortChoice choice = new CharacterSelectSortChoice();
        choice.Key = key;
        choice.Ascending = ascending;
        choice.Clamp();
        if (choice.Matches(DefaultOf(slot)))
            _choices.Remove(slot);
        else
            _choices[slot] = choice;
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        foreach (KeyValuePair<string, CharacterSelectSortChoice> pair in _choices)
        {
            if (pair.Value == null || pair.Value.Matches(DefaultOf(pair.Key)))
                continue;
            pair.Value.Clamp();
            sw.WriteLine("SelectSort." + pair.Key + ","
                + pair.Value.Key.ToString(CultureInfo.InvariantCulture) + ","
                + (pair.Value.Ascending ? "1" : "0"));
        }
    }

    public bool TryRead(string key, string[] values)
    {
        if (string.IsNullOrEmpty(key) || !key.StartsWith("SelectSort.", System.StringComparison.Ordinal))
            return false;
        if (values == null || values.Length < 3)
            return true;
        string slot = key.Substring("SelectSort.".Length);
        int sortKey;
        if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out sortKey))
            return true;
        bool ascending = values[2] != "0";
        Set(slot, sortKey, ascending);
        return true;
    }

    public static CharacterSelectSortChoice IdAscending()
    {
        return new CharacterSelectSortChoice();
    }

    // 保存が無い枠の初期並び。RGB生産は対応する Create の降順、ピクセル生産とキャラ生産の担当は Pixel/sec の降順、病院はサイズの降順。キャラ生産の対象は ID の昇順。
    public static CharacterSelectSortChoice DefaultOf(string slot)
    {
        CharacterSelectSortChoice choice = IdAscending();
        if (string.IsNullOrEmpty(slot))
            return choice;
        if (slot.StartsWith("HelpR", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateR;
            choice.Ascending = false;
        }
        else if (slot.StartsWith("HelpG", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateG;
            choice.Ascending = false;
        }
        else if (slot.StartsWith("HelpB", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateB;
            choice.Ascending = false;
        }
        else if (slot.StartsWith("Pixel", System.StringComparison.Ordinal)
            || slot.StartsWith("Paint", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.PixelPerSec;
            choice.Ascending = false;
        }
        else if (slot.StartsWith("Hospital", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.Size;
            choice.Ascending = false;
        }
        return choice;
    }

    public static string SlotOf(UnityEngine.UI.Button source, int colorPixelSlot)
    {
        if (source == null || string.IsNullOrEmpty(source.name))
            return "Other";
        string name = source.name;
        if (name.StartsWith("ButtonRProductionHelpCharacter"))
            return "HelpR" + TailIndex(name);
        if (name.StartsWith("ButtonGProductionHelpCharacter"))
            return "HelpG" + TailIndex(name);
        if (name.StartsWith("ButtonBProductionHelpCharacter"))
            return "HelpB" + TailIndex(name);
        if (name.Contains("ButtonPixelProductionCharacter"))
            return "Pixel" + ControllerProduction.ProductionSlotIndex(name).ToString(CultureInfo.InvariantCulture);
        if (name.Contains("ButtonCharacterProductionCharacter"))
            return "Paint" + ControllerProduction.ProductionSlotIndex(name).ToString(CultureInfo.InvariantCulture);
        if (name.Contains("ButtonCharacterProducedCharacter"))
            return "Produced" + ControllerProduction.ProductionSlotIndex(name).ToString(CultureInfo.InvariantCulture);
        if (name.Contains("ButtonCharacterColor"))
        {
            if (colorPixelSlot < 1)
                colorPixelSlot = 1;
            return "Color" + colorPixelSlot.ToString(CultureInfo.InvariantCulture);
        }
        if (name.Contains("ButtonHospitalNurseCard"))
        {
            int card = ControllerProduction.HospitalNurseCardIndex(name);
            if (card < 1)
                card = 1;
            return "Hospital" + card.ToString(CultureInfo.InvariantCulture);
        }
        if (ControllerBattlePartyClass.IsCellButton(source))
            return "Battle";
        if (ShareStageBoard.IsCell(source))
            return "Share";
        return "Other";
    }

    static string TailIndex(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "1";
        return name.Substring(name.Length - 1, 1);
    }
}
