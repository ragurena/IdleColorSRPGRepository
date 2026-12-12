using System.Globalization;
using System.IO;

// ガチャチケットと天井。無料と有料は分けて持ち、消費は無料優先。
public sealed class GachaState
{
    public int FreeTickets;
    public int PaidTickets;
    public int SelectTickets;
    public ulong TotalDraws;
    public int PityCount;

    public void Clear()
    {
        FreeTickets = 0;
        PaidTickets = 0;
        SelectTickets = 0;
        TotalDraws = 0;
        PityCount = 0;
    }

    public int TotalTickets()
    {
        long sum = (long)FreeTickets + PaidTickets;
        if (sum > int.MaxValue)
            return int.MaxValue;
        if (sum < 0)
            return 0;
        return (int)sum;
    }

    public bool CanDraw(int count)
    {
        return count > 0 && TotalTickets() >= count;
    }

    // 無料を先に使う。足りるときだけ消費して true。
    public bool TryConsumeTickets(int count, out int usedFree, out int usedPaid)
    {
        usedFree = 0;
        usedPaid = 0;
        if (count < 1 || TotalTickets() < count)
            return false;
        int remain = count;
        if (FreeTickets > 0)
        {
            usedFree = FreeTickets >= remain ? remain : FreeTickets;
            FreeTickets -= usedFree;
            remain -= usedFree;
        }
        if (remain > 0)
        {
            usedPaid = remain;
            PaidTickets -= usedPaid;
        }
        return true;
    }

    public void AddFreeTickets(int count)
    {
        if (count <= 0)
            return;
        long sum = (long)FreeTickets + count;
        FreeTickets = sum > int.MaxValue ? int.MaxValue : (int)sum;
    }

    public void AddPaidTickets(int count)
    {
        if (count <= 0)
            return;
        long sum = (long)PaidTickets + count;
        PaidTickets = sum > int.MaxValue ? int.MaxValue : (int)sum;
    }

    public void AddSelectTickets(int count)
    {
        if (count <= 0)
            return;
        long sum = (long)SelectTickets + count;
        SelectTickets = sum > int.MaxValue ? int.MaxValue : (int)sum;
    }

    public bool TryConsumeSelectTicket()
    {
        if (SelectTickets < 1)
            return false;
        SelectTickets--;
        return true;
    }

    // 抽選回数を進め、25回ごとに選択チケット枚数を返す。余りは引き継ぐ。
    public int NoteDraws(int count)
    {
        if (count < 1)
            return 0;
        if (TotalDraws > ulong.MaxValue - (ulong)count)
            TotalDraws = ulong.MaxValue;
        else
            TotalDraws += (ulong)count;

        int gained = 0;
        int pity = PityCount;
        if (pity < 0)
            pity = 0;
        for (int i = 0; i < count; i++)
        {
            pity++;
            if (pity >= GachaConfig.PityEvery)
            {
                pity = 0;
                gained++;
            }
        }
        PityCount = pity;
        if (gained > 0)
            AddSelectTickets(gained);
        return gained;
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        sw.WriteLine("GachaFreeTickets," + FreeTickets.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("GachaPaidTickets," + PaidTickets.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("GachaSelectTickets," + SelectTickets.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("GachaTotalDraws," + TotalDraws.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("GachaPityCount," + PityCount.ToString(CultureInfo.InvariantCulture));
    }

    public bool TryRead(string key, string value)
    {
        if (key == "GachaFreeTickets")
        {
            FreeTickets = ReadNonNegInt(value);
            return true;
        }
        if (key == "GachaPaidTickets")
        {
            PaidTickets = ReadNonNegInt(value);
            return true;
        }
        if (key == "GachaSelectTickets")
        {
            SelectTickets = ReadNonNegInt(value);
            return true;
        }
        if (key == "GachaTotalDraws")
        {
            ulong n;
            if (ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                TotalDraws = n;
            return true;
        }
        if (key == "GachaPityCount")
        {
            PityCount = ReadNonNegInt(value);
            if (PityCount >= GachaConfig.PityEvery)
                PityCount %= GachaConfig.PityEvery;
            return true;
        }
        return false;
    }

    static int ReadNonNegInt(string value)
    {
        int n;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0)
            return 0;
        return n;
    }
}
