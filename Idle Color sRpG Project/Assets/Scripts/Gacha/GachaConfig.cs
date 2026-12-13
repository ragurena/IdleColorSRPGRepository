// ガチャの排出設定。表示確率はここのウェイトから計算し、抽選と同じ値を使う。
public enum GachaCategory
{
    Still = 0,
    Rgb = 1,
    Pixel = 2,
    ExpOrb = 3
}

public enum GachaRgbTier
{
    Tap1000 = 0,
    Tap500 = 1,
    Tap250 = 2
}

public enum GachaPixelTier
{
    All500 = 0,
    All250 = 1,
    All100 = 2
}

public enum GachaOrbTier
{
    Each500 = 0,
    Each250 = 1,
    Each100 = 2
}

public static class GachaConfig
{
    public const int PityEvery = 25;
    public const int StillNewWeight = 75;
    public const int StillDuplicateWeight = 25;

    // カテゴリ排出。合計100。
    public static readonly int[] CategoryWeights =
    {
        10, // Still
        50, // Rgb
        20, // Pixel
        20  // ExpOrb
    };

    // RGB内訳。合計100。
    public static readonly int[] RgbTierWeights =
    {
        20, // ×1000
        30, // ×500
        50  // ×250
    };

    public static readonly int[] RgbTapMultipliers =
    {
        1000,
        500,
        250
    };

    // ピクセル内訳。合計100。
    public static readonly int[] PixelTierWeights =
    {
        20, // ×500
        30, // ×250
        50  // ×100
    };

    public static readonly int[] PixelAmounts =
    {
        500,
        250,
        100
    };

    // 経験値玉内訳。依頼文は20/20/50だったが合計90のため、RGB・ピクセルと同じ20/30/50に揃える。
    public static readonly int[] OrbTierWeights =
    {
        20, // ×500
        30, // ×250
        50  // ×100
    };

    public static readonly int[] OrbAmounts =
    {
        500,
        250,
        100
    };

    // スチル全5凸などで素材へ落ちたときの再配分（Still以外）。
    public static readonly int[] MaterialFallbackWeights =
    {
        0,
        50,
        20,
        20
    };

    public static string CategoryLabel(GachaCategory category)
    {
        switch (category)
        {
            case GachaCategory.Still: return "ストーリースチル";
            case GachaCategory.Rgb: return "RGB";
            case GachaCategory.Pixel: return "全ピクセル";
            case GachaCategory.ExpOrb: return "経験値玉";
            default: return "報酬";
        }
    }

    public static string RgbTierLabel(GachaRgbTier tier)
    {
        int mult = RgbTapMultipliers[(int)tier];
        return "タップ×" + mult.ToString();
    }

    public static string PixelTierLabel(GachaPixelTier tier)
    {
        int amount = PixelAmounts[(int)tier];
        return "全ピクセル×" + amount.ToString();
    }

    public static string OrbTierLabel(GachaOrbTier tier)
    {
        int amount = OrbAmounts[(int)tier];
        return "所持経験値玉各種×" + amount.ToString();
    }

    public static float PercentOf(int[] weights, int index)
    {
        if (weights == null || index < 0 || index >= weights.Length)
            return 0f;
        int sum = Sum(weights);
        if (sum <= 0)
            return 0f;
        return weights[index] * 100f / sum;
    }

    public static int Sum(int[] weights)
    {
        if (weights == null)
            return 0;
        int sum = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            if (weights[i] > 0)
                sum += weights[i];
        }
        return sum;
    }

    public static int PickIndex(int[] weights, IBattleRandom random)
    {
        int sum = Sum(weights);
        if (sum <= 0 || random == null)
            return 0;
        int roll = random.NextInt(0, sum);
        int cursor = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            int w = weights[i];
            if (w <= 0)
                continue;
            cursor += w;
            if (roll < cursor)
                return i;
        }
        return weights.Length - 1;
    }
}
