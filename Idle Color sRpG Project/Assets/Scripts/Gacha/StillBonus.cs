// スチルの凸合計による永続ボーナス。1凸ごとに足す。
public static class StillBonus
{
    public const int RgbAutoPerConvex = 10;
    public const int PixelPerConvex = 1;
    public const int AtkDefPercentPerConvex = 1;
    public const int FusionPercentPerConvex = 1;

    public static int Convex;

    public static ulong RgbAuto()
    {
        if (Convex <= 0)
            return 0;
        return (ulong)Convex * (ulong)RgbAutoPerConvex;
    }

    public static uint AddPixel(uint amount)
    {
        int add = PixelBonus();
        if (add <= 0)
            return amount;
        if (amount > uint.MaxValue - (uint)add)
            return uint.MaxValue;
        return amount + (uint)add;
    }

    public static long AddPixel(long amount)
    {
        int add = PixelBonus();
        if (add <= 0)
            return amount < 0 ? 0 : amount;
        if (amount < 0)
            amount = 0;
        if (amount > long.MaxValue - add)
            return long.MaxValue;
        return amount + add;
    }

    public static int PixelBonus()
    {
        if (Convex <= 0)
            return 0;
        if (Convex > int.MaxValue / PixelPerConvex)
            return int.MaxValue;
        return Convex * PixelPerConvex;
    }

    public static int FusionPercent()
    {
        if (Convex <= 0)
            return 0;
        if (Convex > int.MaxValue / FusionPercentPerConvex)
            return int.MaxValue;
        return Convex * FusionPercentPerConvex;
    }

    public static ulong AddAtkDefPercent(ulong stat)
    {
        int percent = AtkDefPercent();
        if (stat == 0 || percent <= 0)
            return stat;
        long value = stat > (ulong)long.MaxValue ? long.MaxValue : (long)stat;
        long bonus;
        if (percent <= (long.MaxValue - 99) / value)
            bonus = (value * (long)percent + 99) / 100;
        else
            bonus = long.MaxValue - value;
        if (bonus < 1)
            bonus = 1;
        if (value > long.MaxValue - bonus)
            return (ulong)long.MaxValue;
        return (ulong)(value + bonus);
    }

    static int AtkDefPercent()
    {
        if (Convex <= 0)
            return 0;
        if (Convex > int.MaxValue / AtkDefPercentPerConvex)
            return int.MaxValue;
        return Convex * AtkDefPercentPerConvex;
    }
}
