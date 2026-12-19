// デイリークエストの候補。RGBクエストは軽め、ピクセルクエストは重め。既存メトリクスのみ。
public enum DailyQuestMetric
{
    CharacterCompletions = 0,
    PixelCompletions = 1,
    EnemyDefeats = 2,
    RgbProduced = 3,
    FusionCount = 4,
    ExpOrbUses = 5
}

public sealed class DailyQuestTemplate
{
    public readonly int Id;
    public readonly DailyQuestMetric Metric;
    public readonly string Title;
    public readonly long Target;

    public DailyQuestTemplate(int id, DailyQuestMetric metric, string title, long target)
    {
        Id = id;
        Metric = metric;
        Title = title ?? "";
        Target = target < 1 ? 1 : target;
    }
}

public static class DailyQuestCatalog
{
    public const int SlotMorning = 0;
    public const int SlotAfternoon = 1;
    public const int SlotCount = 2;
    public const int QuestsPerSlot = 3;

    public static readonly DailyQuestTemplate[] Morning =
    {
        new DailyQuestTemplate(101, DailyQuestMetric.CharacterCompletions, "キャラクターを1体制作する", 1),
        new DailyQuestTemplate(102, DailyQuestMetric.PixelCompletions, "ピクセルを3個完成させる", 3),
        new DailyQuestTemplate(103, DailyQuestMetric.EnemyDefeats, "敵を10体倒す", 10),
        new DailyQuestTemplate(104, DailyQuestMetric.RgbProduced, "RGBを合計1000生産する", 1000),
        new DailyQuestTemplate(105, DailyQuestMetric.FusionCount, "合成を1回する", 1),
        new DailyQuestTemplate(106, DailyQuestMetric.ExpOrbUses, "経験値玉を1個使う", 1),
    };

    public static readonly DailyQuestTemplate[] Afternoon =
    {
        new DailyQuestTemplate(201, DailyQuestMetric.CharacterCompletions, "キャラクターを5体制作する", 5),
        new DailyQuestTemplate(202, DailyQuestMetric.PixelCompletions, "ピクセルを15個完成させる", 15),
        new DailyQuestTemplate(203, DailyQuestMetric.EnemyDefeats, "敵を50体倒す", 50),
        new DailyQuestTemplate(204, DailyQuestMetric.RgbProduced, "RGBを合計10000生産する", 10000),
        new DailyQuestTemplate(205, DailyQuestMetric.FusionCount, "合成を5回する", 5),
        new DailyQuestTemplate(206, DailyQuestMetric.ExpOrbUses, "経験値玉を10個使う", 10),
    };

    public static DailyQuestTemplate[] Pool(int slot)
    {
        return slot == SlotAfternoon ? Afternoon : Morning;
    }

    public static string SlotTitle(int slot)
    {
        return slot == SlotAfternoon ? "ピクセルクエスト" : "RGBクエスト";
    }

    public static string SlotRewardText(int slot)
    {
        return slot == SlotAfternoon ? "チケット×1と全ピクセル500個" : "チケット×1とR・G・Bをタップ500回分";
    }

    public static string MetricLabel(DailyQuestMetric metric)
    {
        switch (metric)
        {
            case DailyQuestMetric.CharacterCompletions: return "キャラ制作";
            case DailyQuestMetric.PixelCompletions: return "ピクセル完成";
            case DailyQuestMetric.EnemyDefeats: return "敵撃破";
            case DailyQuestMetric.RgbProduced: return "RGB生産";
            case DailyQuestMetric.FusionCount: return "合成";
            case DailyQuestMetric.ExpOrbUses: return "経験値玉";
            default: return "クエスト";
        }
    }
}
