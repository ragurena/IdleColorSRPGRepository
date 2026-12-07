using System.Collections.Generic;

public class EnemySpawnEntry
{
    public uint CharacterId;
    public int Weight;
    public int MinCount;
    public int MaxCount;
    public int Level;
    public int X;
    public int Y;
    // 0以上ならその合成回数。負なら、敵の通常の合成回数を使う。
    public int FusionCount = -1;

    public EnemySpawnEntry(uint characterId, int weight, int minCount, int maxCount)
        : this(characterId, weight, minCount, maxCount, 1, -1)
    {
    }

    public EnemySpawnEntry(uint characterId, int weight, int minCount, int maxCount, int level)
        : this(characterId, weight, minCount, maxCount, level, -1)
    {
    }

    public EnemySpawnEntry(uint characterId, int weight, int minCount, int maxCount, int level, int fusionCount)
    {
        CharacterId = characterId;
        Weight = weight;
        MinCount = minCount;
        MaxCount = maxCount < minCount ? minCount : maxCount;
        Level = level < 1 ? 1 : level;
        FusionCount = fusionCount;
    }
}

public class FloorBandSpawn
{
    public List<EnemySpawnEntry> Entries = new List<EnemySpawnEntry>();
    public double StatMultiplier = 1.0;
}

public class BossFloorSpawn
{
    public int Floor;
    public uint CharacterId;
    public int MinCount;
    public int MaxCount;
    public int Level;
    // 0以上ならその合成回数。5 なら合成+5。負なら、ほかの敵と同じ合成回数。
    public int FusionCount = -1;

    public BossFloorSpawn(int floor, uint characterId, int minCount, int maxCount)
    {
        Floor = floor;
        CharacterId = characterId;
        MinCount = minCount;
        MaxCount = maxCount < minCount ? minCount : maxCount;
    }
}

public class FloorItemDrop
{
    public int Floor;
    public int ItemId;
    public double Probability;

    public FloorItemDrop(int floor, int itemId, double probability)
    {
        Floor = floor;
        ItemId = itemId;
        Probability = probability;
    }
}

// 100階区切りのキャラドロップ。章1は1〜100階、章2は101〜200階、章3は201〜300階。
public class CharacterChapterDrop
{
    public int Chapter;
    public uint CharacterId;
    public int ItemId;
    public double Probability;

    public CharacterChapterDrop(int chapter, uint characterId, int itemId, double probability)
    {
        Chapter = chapter;
        CharacterId = characterId;
        ItemId = itemId;
        Probability = probability;
    }
}

public static class EnemySpawner
{
    // ギャラリーの敵レベル（サイズ32基準）。10階が1帯で、帯ごとに開始レベルが1上がる。
    // 帯の中は2階ずつ同じレベルで、5段階上がる。
    // 1〜10階は 1,1,2,2,3,3,4,4,5,5。11〜20階は 2,2,3,3,4,4,5,5,6,6。
    public static int GalleryLevel(int floor)
    {
        if (floor < 1)
            floor = 1;
        int band = (floor - 1) / 10;
        int pair = ((floor - 1) % 10) / 2;
        return band + 1 + pair;
    }

    // サイズ32を基準にする。8は4倍、16は2倍、64は1/2、128は1/4、256は1/8。切り上げ、最低1。
    public static int ScaleGalleryLevel(int level, int size)
    {
        if (level < 1)
            level = 1;
        if (size < 1)
            size = 32;
        int scaled = (level * 32 + size - 1) / size;
        if (scaled < 1)
            scaled = 1;
        return scaled;
    }

    // ギャラリーの出現数。100階ごとに同じ並びを繰り返す。
    // 1〜10階と11〜20階は1体。21〜30階から10階ごとに1体増え、91〜100階は9体。
    public static int GalleryCount(int floor)
    {
        if (floor < 1)
            floor = 1;
        int band = ((floor - 1) % 100) / 10;
        if (band < 1)
            return 1;
        return band;
    }

    // 最少は必ず出す。最少を超える分は、1体ごとに重みを100分率として判定し、外れた体は出さない。
    // 重み1は1%、33は33%。空きマスがあっても、外れた分で最多までは埋めない。
    public static List<EnemySpawnEntry> Roll(IReadOnlyList<EnemySpawnEntry> entries, int maxUnits, IBattleRandom rng)
    {
        var result = new List<EnemySpawnEntry>();
        if (entries == null || rng == null || maxUnits < 1)
            return result;

        for (int i = 0; i < entries.Count; i++)
        {
            int min = entries[i].MinCount;
            if (min < 0)
                min = 0;
            for (int n = 0; n < min; n++)
            {
                if (result.Count >= maxUnits)
                    return result;
                result.Add(entries[i]);
            }
        }

        for (int i = 0; i < entries.Count; i++)
        {
            EnemySpawnEntry entry = entries[i];
            int min = entry.MinCount;
            if (min < 0)
                min = 0;
            int max = entry.MaxCount < min ? min : entry.MaxCount;
            double chance = entry.Weight / 100.0;
            if (chance < 0.0)
                chance = 0.0;
            if (chance > 1.0)
                chance = 1.0;
            for (int n = min; n < max; n++)
            {
                if (result.Count >= maxUnits)
                    return result;
                if (rng.NextDouble() < chance)
                    result.Add(entry);
            }
        }
        return result;
    }

    public static int RollTotalCount(IReadOnlyList<EnemySpawnEntry> entries, int maxUnits, IBattleRandom rng)
    {
        int min = 0;
        int max = 0;
        if (entries != null)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                int entryMin = entries[i].MinCount;
                int entryMax = entries[i].MaxCount;
                if (entryMin < 0)
                    entryMin = 0;
                if (entryMax < entryMin)
                    entryMax = entryMin;
                min += entryMin;
                max += entryMax;
            }
        }

        if (maxUnits < 1)
            maxUnits = 1;
        if (min > maxUnits)
            min = maxUnits;
        if (max > maxUnits)
            max = maxUnits;
        if (max < min)
            max = min;
        if (max <= 0)
            return 0;
        return rng.NextInt(min, max + 1);
    }

    public static List<EnemySpawnEntry> RollTypes(IReadOnlyList<EnemySpawnEntry> entries, int total, IBattleRandom rng)
    {
        var result = new List<EnemySpawnEntry>();
        if (entries == null || total <= 0)
            return result;

        var placed = new Dictionary<uint, int>();
        for (int n = 0; n < total; n++)
        {
            EnemySpawnEntry picked = PickWeighted(entries, placed, rng);
            if (picked == null)
                break;
            result.Add(picked);
            int count;
            placed.TryGetValue(picked.CharacterId, out count);
            placed[picked.CharacterId] = count + 1;
        }
        return result;
    }

    public static EnemySpawnEntry PickWeighted(IReadOnlyList<EnemySpawnEntry> entries, Dictionary<uint, int> placed, IBattleRandom rng)
    {
        int sum = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (!CanPlace(entries[i], placed))
                continue;
            sum += entries[i].Weight;
        }
        if (sum <= 0)
            return null;

        int roll = rng.NextInt(0, sum);
        int cursor = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (!CanPlace(entries[i], placed))
                continue;
            cursor += entries[i].Weight;
            if (roll < cursor)
                return entries[i];
        }
        return null;
    }

    static bool CanPlace(EnemySpawnEntry entry, Dictionary<uint, int> placed)
    {
        if (entry.Weight <= 0)
            return false;
        if (placed == null)
            return true;
        int count;
        placed.TryGetValue(entry.CharacterId, out count);
        return count < entry.MaxCount;
    }

    public static int RollBossCount(BossFloorSpawn boss, int maxUnits, IBattleRandom rng)
    {
        if (boss == null)
            return 0;
        int min = boss.MinCount;
        int max = boss.MaxCount;
        if (min < 0)
            min = 0;
        if (max < min)
            max = min;
        if (max > maxUnits)
            max = maxUnits;
        if (min > max)
            min = max;
        if (max <= 0)
            return 0;
        return rng.NextInt(min, max + 1);
    }
}

public static class FloorDropRoller
{
    public static List<int> Roll(IReadOnlyList<FloorItemDrop> drops, int floor, IBattleRandom rng)
    {
        var got = new List<int>();
        if (drops == null)
            return got;
        for (int i = 0; i < drops.Count; i++)
        {
            FloorItemDrop drop = drops[i];
            if (drop.Floor != floor)
                continue;
            if (drop.Probability <= 0.0)
                continue;
            if (rng.NextDouble() < drop.Probability)
                got.Add(drop.ItemId);
        }
        return got;
    }
}
