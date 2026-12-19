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
    Size = 12,
    Owned = 13,
    Fusion = 14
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
        if (Key < (int)CharacterSelectSortKey.Id || Key > (int)CharacterSelectSortKey.Fusion)
            Key = (int)CharacterSelectSortKey.Id;
    }
}

// 並びは機能ごとに1つ。カードごとには分けない。
// RGB生産は R・G・B で別々に持つ。同じ色のカードは共有する。
// キャラ生産の担当と対象、ピクセル生産の担当と色指定は別。看護師は病院全体で共有する。
// 既定のままならセーブに書かない。RGB は保存が無いあいだ、その色の Create 降順を使う。
public sealed class CharacterSelectSortSave
{
    public const string Rgb = "Rgb";
    public const string RgbR = "RgbR";
    public const string RgbG = "RgbG";
    public const string RgbB = "RgbB";
    public const string Pixel = "Pixel";
    public const string Paint = "Paint";
    public const string Produced = "Produced";
    public const string Color = "Color";
    public const string Hospital = "Hospital";

    readonly Dictionary<string, CharacterSelectSortChoice> _choices = new Dictionary<string, CharacterSelectSortChoice>();
    readonly Dictionary<string, CharacterSelectSortChoice> _legacy = new Dictionary<string, CharacterSelectSortChoice>();

    public void Reset()
    {
        _choices.Clear();
        _legacy.Clear();
    }

    public CharacterSelectSortChoice Get(string slot)
    {
        Settle();
        slot = CanonicalSlot(slot);
        CharacterSelectSortChoice choice;
        if (string.IsNullOrEmpty(slot) || !_choices.TryGetValue(slot, out choice) || choice == null)
            return DefaultOf(slot);
        choice.Clamp();
        return choice;
    }

    public CharacterSelectSortChoice Get(UnityEngine.UI.Button source, int colorPixelSlot)
    {
        Settle();
        string slot = SlotOf(source, colorPixelSlot);
        CharacterSelectSortChoice choice;
        if (!string.IsNullOrEmpty(slot) && _choices.TryGetValue(slot, out choice) && choice != null)
        {
            choice.Clamp();
            return choice;
        }
        return DefaultOfSource(source);
    }

    public void Set(string slot, int key, bool ascending)
    {
        Settle();
        slot = CanonicalSlot(slot);
        if (string.IsNullOrEmpty(slot))
            return;
        CharacterSelectSortChoice choice = NewChoice(key, ascending);
        if (IsSharedProduction(slot))
        {
            _choices[slot] = choice;
            return;
        }
        if (choice.Matches(DefaultOf(slot)))
            _choices.Remove(slot);
        else
            _choices[slot] = choice;
    }

    public void Set(UnityEngine.UI.Button source, int colorPixelSlot, int key, bool ascending)
    {
        Settle();
        string slot = SlotOf(source, colorPixelSlot);
        if (string.IsNullOrEmpty(slot))
            return;
        CharacterSelectSortChoice choice = NewChoice(key, ascending);
        if (IsSharedProduction(slot))
        {
            CharacterSelectSortChoice saved;
            bool hasSaved = _choices.TryGetValue(slot, out saved) && saved != null;
            if (!hasSaved && choice.Matches(DefaultOfSource(source)))
                _choices.Remove(slot);
            else
                _choices[slot] = choice;
            return;
        }
        if (choice.Matches(DefaultOf(slot)))
            _choices.Remove(slot);
        else
            _choices[slot] = choice;
    }

    public void Settle()
    {
        if (_legacy.Count == 0 && !_choices.ContainsKey(Rgb))
            return;
        ApplyLegacySharedRgb();
        if (_legacy.Count > 0)
        {
            CollapseLegacy(RgbR);
            CollapseLegacy(RgbG);
            CollapseLegacy(RgbB);
            CollapseLegacy(Pixel);
            CollapseLegacy(Paint);
            CollapseLegacy(Produced);
            CollapseLegacy(Color);
            CollapseLegacy(Hospital);
            _legacy.Clear();
        }
        _choices.Remove(Rgb);
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        Settle();
        foreach (KeyValuePair<string, CharacterSelectSortChoice> pair in _choices)
        {
            if (pair.Value == null)
                continue;
            if (!IsSharedProduction(pair.Key) && pair.Value.Matches(DefaultOf(pair.Key)))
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
        string canon = CanonicalSlot(slot);
        if (!string.IsNullOrEmpty(canon) && canon != slot)
        {
            _legacy[slot] = NewChoice(sortKey, ascending);
            return true;
        }
        if (IsSharedProduction(canon))
        {
            _choices[canon] = NewChoice(sortKey, ascending);
            return true;
        }
        Set(slot, sortKey, ascending);
        return true;
    }

    static CharacterSelectSortChoice NewChoice(int key, bool ascending)
    {
        CharacterSelectSortChoice choice = new CharacterSelectSortChoice();
        choice.Key = key;
        choice.Ascending = ascending;
        choice.Clamp();
        return choice;
    }

    // 以前は RGB 全体で1つの並びだった。色ごとの保存が無いあいだ、その並びを引き継ぐ。
    void ApplyLegacySharedRgb()
    {
        CharacterSelectSortChoice shared;
        if (!_choices.TryGetValue(Rgb, out shared) || shared == null)
            return;
        shared.Clamp();
        CopySharedRgb(RgbR, shared);
        CopySharedRgb(RgbG, shared);
        CopySharedRgb(RgbB, shared);
    }

    void CopySharedRgb(string slot, CharacterSelectSortChoice shared)
    {
        if (_choices.ContainsKey(slot) || shared == null)
            return;
        CharacterSelectSortChoice copy = NewChoice(shared.Key, shared.Ascending);
        _choices[slot] = copy;
    }

    void CollapseLegacy(string canon)
    {
        if (_choices.ContainsKey(canon))
            return;
        string best = null;
        int bestRank = int.MaxValue;
        foreach (KeyValuePair<string, CharacterSelectSortChoice> pair in _legacy)
        {
            if (CanonicalSlot(pair.Key) != canon || pair.Value == null)
                continue;
            pair.Value.Clamp();
            if (pair.Value.Matches(DefaultOf(pair.Key)))
                continue;
            int rank = LegacyRank(pair.Key);
            if (best == null || rank < bestRank)
            {
                best = pair.Key;
                bestRank = rank;
            }
        }
        if (best != null)
            _choices[canon] = _legacy[best];
    }

    static int LegacyRank(string slot)
    {
        int number = TrailingNumber(slot);
        if (slot.StartsWith("HelpG", System.StringComparison.Ordinal))
            return 100 + number;
        if (slot.StartsWith("HelpB", System.StringComparison.Ordinal))
            return 200 + number;
        return number;
    }

    static int TrailingNumber(string slot)
    {
        if (string.IsNullOrEmpty(slot))
            return 0;
        int i = slot.Length - 1;
        while (i >= 0 && slot[i] >= '0' && slot[i] <= '9')
            i--;
        if (i == slot.Length - 1)
            return 0;
        int number;
        if (!int.TryParse(slot.Substring(i + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            return 0;
        return number;
    }

    public static bool IsSharedProduction(string slot)
    {
        return slot == Rgb || slot == RgbR || slot == RgbG || slot == RgbB
            || slot == Pixel || slot == Paint || slot == Produced || slot == Color || slot == Hospital;
    }

    public static string CanonicalSlot(string slot)
    {
        if (string.IsNullOrEmpty(slot))
            return slot;
        if (slot == Rgb)
            return Rgb;
        if (slot == RgbR || slot.StartsWith("HelpR", System.StringComparison.Ordinal))
            return RgbR;
        if (slot == RgbG || slot.StartsWith("HelpG", System.StringComparison.Ordinal))
            return RgbG;
        if (slot == RgbB || slot.StartsWith("HelpB", System.StringComparison.Ordinal))
            return RgbB;
        if (IsIndexed(slot, Pixel))
            return Pixel;
        if (IsIndexed(slot, Paint))
            return Paint;
        if (IsIndexed(slot, Produced))
            return Produced;
        if (IsIndexed(slot, Color))
            return Color;
        if (IsIndexed(slot, Hospital))
            return Hospital;
        return slot;
    }

    static bool IsIndexed(string slot, string prefix)
    {
        if (slot == prefix)
            return true;
        if (!slot.StartsWith(prefix, System.StringComparison.Ordinal))
            return false;
        string rest = slot.Substring(prefix.Length);
        if (rest.Length < 1)
            return false;
        for (int i = 0; i < rest.Length; i++)
        {
            if (rest[i] < '0' || rest[i] > '9')
                return false;
        }
        return true;
    }

    public static CharacterSelectSortChoice IdAscending()
    {
        return new CharacterSelectSortChoice();
    }

    // 保存が無いときの初期並び。RGB生産は対応する Create の降順、ピクセル生産とキャラ生産の担当は Pixel/sec の降順、病院はサイズの降順。キャラ生産の対象とピクセルの色指定は ID の昇順。
    public static CharacterSelectSortChoice DefaultOf(string slot)
    {
        CharacterSelectSortChoice choice = IdAscending();
        if (string.IsNullOrEmpty(slot))
            return choice;
        if (slot == RgbR || slot.StartsWith("HelpR", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateR;
            choice.Ascending = false;
        }
        else if (slot == RgbG || slot.StartsWith("HelpG", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateG;
            choice.Ascending = false;
        }
        else if (slot == RgbB || slot.StartsWith("HelpB", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.CreateB;
            choice.Ascending = false;
        }
        else if (slot == Pixel || slot.StartsWith("Pixel", System.StringComparison.Ordinal)
            || slot == Paint || slot.StartsWith("Paint", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.PixelPerSec;
            choice.Ascending = false;
        }
        else if (slot == Hospital || slot.StartsWith("Hospital", System.StringComparison.Ordinal))
        {
            choice.Key = (int)CharacterSelectSortKey.Size;
            choice.Ascending = false;
        }
        return choice;
    }

    public static CharacterSelectSortChoice DefaultOfSource(UnityEngine.UI.Button source)
    {
        if (source == null || string.IsNullOrEmpty(source.name))
            return IdAscending();
        string name = source.name;
        if (name.StartsWith("ButtonRProductionHelpCharacter"))
            return DefaultOf("HelpR");
        if (name.StartsWith("ButtonGProductionHelpCharacter"))
            return DefaultOf("HelpG");
        if (name.StartsWith("ButtonBProductionHelpCharacter"))
            return DefaultOf("HelpB");
        return DefaultOf(SlotOf(source, 1));
    }

    public static string SlotOf(UnityEngine.UI.Button source, int colorPixelSlot)
    {
        if (source == null || string.IsNullOrEmpty(source.name))
            return "Other";
        string name = source.name;
        if (name.StartsWith("ButtonRProductionHelpCharacter"))
            return RgbR;
        if (name.StartsWith("ButtonGProductionHelpCharacter"))
            return RgbG;
        if (name.StartsWith("ButtonBProductionHelpCharacter"))
            return RgbB;
        if (name.Contains("ButtonPixelProductionCharacter"))
            return Pixel;
        if (name.Contains("ButtonCharacterProductionCharacter"))
            return Paint;
        if (name.Contains("ButtonCharacterProducedCharacter"))
            return Produced;
        if (name.Contains("ButtonCharacterColor"))
            return Color;
        if (name.Contains("ButtonHospitalNurseCard"))
            return Hospital;
        if (ControllerBattlePartyClass.IsCellButton(source))
            return "Battle";
        if (ShareStageBoard.IsCell(source))
            return "Share";
        return "Other";
    }
}
