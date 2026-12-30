using System;
using System.Globalization;
using System.IO;

// ショップのログイン日数・デイリースタンプ・有料解放の状態。
public sealed class ShopState
{
    public const int DailyCycleDays = 7;
    public const int SlotProductBuyMax = 10;
    public const int HospitalPlus2BuyMax = 2;
    public const int HospitalPlus2Beds = 2;
    public const int HospitalPlus2Yen = 500;
    public const int GachaTicket1Yen = 100;
    public const int GachaTicket6Yen = 500;
    public const int GachaTicket15Yen = 1000;

    public static int GachaTicketPriceYen(int count)
    {
        if (count == 1)
            return GachaTicket1Yen;
        if (count == 6)
            return GachaTicket6Yen;
        if (count == 15)
            return GachaTicket15Yen;
        return 0;
    }

    public ulong LoginTotalDays;
    public int LoginStreakDays = 1;
    public string LastLoginDate = "";
    public ulong DailyClaimedCount;
    public string DailyLastClaimDate = "";

    public bool IapSpeed16;
    // 枠商品は各この回数まで。旧セーブの true/false も読み込む。
    public int IapPixelPlus1;
    public int IapCharacterPlus1;
    public int IapImportPlus1;
    public int IapBundlePlus1;
    public int IapBundlePlus3;
    public int IapHospitalPlus2;

    public static bool SlotProductSoldOut(int bought)
    {
        return bought >= SlotProductBuyMax;
    }

    public static string SlotProductLimitNote(int bought)
    {
        if (bought < 0)
            bought = 0;
        if (bought > SlotProductBuyMax)
            bought = SlotProductBuyMax;
        return "※この商品は10回まで購入可能です（" + bought.ToString() + " / " + SlotProductBuyMax.ToString() + "）";
    }

    public static bool HospitalPlus2SoldOut(int bought)
    {
        return bought >= HospitalPlus2BuyMax;
    }

    public static string HospitalPlus2LimitNote(int bought)
    {
        if (bought < 0)
            bought = 0;
        if (bought > HospitalPlus2BuyMax)
            bought = HospitalPlus2BuyMax;
        return "※この商品は2回まで購入可能です（" + bought.ToString() + " / " + HospitalPlus2BuyMax.ToString() + "）";
    }

    public void Clear()
    {
        LoginTotalDays = 0;
        LoginStreakDays = 1;
        LastLoginDate = "";
        DailyClaimedCount = 0;
        DailyLastClaimDate = "";
        IapSpeed16 = false;
        IapPixelPlus1 = 0;
        IapCharacterPlus1 = 0;
        IapImportPlus1 = 0;
        IapBundlePlus1 = 0;
        IapBundlePlus3 = 0;
        IapHospitalPlus2 = 0;
    }

    public static string Today()
    {
        return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string Yesterday()
    {
        return DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // その日はじめて開いたときだけ、累計と連続を進める。
    public bool NoteLoginToday()
    {
        string today = Today();
        if (LastLoginDate == today)
            return false;
        if (LastLoginDate == Yesterday())
        {
            if (LoginStreakDays < int.MaxValue)
                LoginStreakDays++;
        }
        else
            LoginStreakDays = 1;
        if (LoginTotalDays < ulong.MaxValue)
            LoginTotalDays++;
        LastLoginDate = today;
        return true;
    }

    public int CurrentWeek()
    {
        ulong week = DailyClaimedCount / DailyCycleDays + 1UL;
        if (week > int.MaxValue)
            return int.MaxValue;
        return (int)week;
    }

    // いまの周で、次に受け取れる日（1〜7）。
    public int NextDailyDay()
    {
        return (int)(DailyClaimedCount % DailyCycleDays) + 1;
    }

    public int ClaimedDaysInCurrentWeek()
    {
        return (int)(DailyClaimedCount % DailyCycleDays);
    }

    public bool CanClaimDailyToday()
    {
        return DailyLastClaimDate != Today();
    }

    public bool IsDailyDayClaimedInCurrentWeek(int day)
    {
        if (day < 1 || day > DailyCycleDays)
            return false;
        return day <= ClaimedDaysInCurrentWeek();
    }

    // カードの各日について、受け取り時点の累計・連続日数を逆算する。
    // 連続ログインが続く前提。受け取り済みは当時の日数、未受け取りはこれから受け取る日数。
    public void ProjectLoginForCardDay(int day, out ulong totalDays, out int streakDays)
    {
        totalDays = LoginTotalDays < 1 ? 1UL : LoginTotalDays;
        streakDays = LoginStreakDays < 1 ? 1 : LoginStreakDays;
        if (day < 1 || day > DailyCycleDays)
            return;

        int claimed = ClaimedDaysInCurrentWeek();
        bool canClaim = CanClaimDailyToday();
        int next = NextDailyDay();
        long shift;
        if (day <= claimed)
        {
            // 受け取り済み。今日まだ受け取れるなら、最終受取は昨日以前。
            shift = canClaim ? (claimed - day + 1) : (claimed - day);
            if (shift < 0)
                shift = 0;
            if ((ulong)shift >= totalDays)
                totalDays = 1;
            else
                totalDays -= (ulong)shift;
            if (shift >= streakDays)
                streakDays = 1;
            else
                streakDays -= (int)shift;
            return;
        }

        // 未受け取り。今日受け取れる日が next。
        if (canClaim)
            shift = day - next;
        else
            shift = day - next + 1;
        if (shift < 0)
            shift = 0;
        if (ulong.MaxValue - totalDays < (ulong)shift)
            totalDays = ulong.MaxValue;
        else
            totalDays += (ulong)shift;
        if (streakDays > int.MaxValue - (int)shift)
            streakDays = int.MaxValue;
        else
            streakDays += (int)shift;
    }

    public string DailyRewardLabelForCardDay(int day)
    {
        ulong total;
        int streak;
        ProjectLoginForCardDay(day, out total, out streak);
        return DailyRewardLabel(day, total, streak);
    }

    public static ulong DailyRgbEach(int day, ulong totalDays)
    {
        if (totalDays == 0)
            totalDays = 1;
        if (day == 1 || day == 3)
            return Mul(totalDays, 5000UL);
        if (day == 5)
            return Mul(totalDays, 10000UL);
        return 0;
    }

    public static ulong DailyPixelEach(int day, int streakDays)
    {
        if (streakDays < 1)
            streakDays = 1;
        if (day == 2 || day == 4)
            return (ulong)streakDays * 50UL;
        if (day == 6)
            return (ulong)streakDays * 100UL;
        return 0;
    }

    public static bool DailyGivesCharm(int day)
    {
        return day == 7;
    }

    public static string DailyRewardLabel(int day, ulong totalDays, int streakDays)
    {
        if (day == 7)
            return "縁結びの\nお守り ×1";
        ulong rgb = DailyRgbEach(day, totalDays);
        if (rgb > 0)
            return "RGB\n各 " + UiNumber.Format(rgb);
        ulong pixels = DailyPixelEach(day, streakDays);
        if (pixels > 0)
            return "全ピクセル\n各 " + UiNumber.Format(pixels);
        return "";
    }

    public static int ExpOrbPriceYen(int itemId)
    {
        if (!ItemIds.IsExpOrb(itemId))
            return 0;
        long raw = (long)itemId * 10L;
        long units = (raw + 99L) / 100L;
        if (units < 1)
            units = 1;
        if (units > int.MaxValue / 100)
            return int.MaxValue;
        return (int)(units * 100L);
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        sw.WriteLine("ShopLoginTotalDays," + LoginTotalDays.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopLoginStreakDays," + LoginStreakDays.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopLastLoginDate," + (LastLoginDate ?? ""));
        sw.WriteLine("ShopDailyClaimedCount," + DailyClaimedCount.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopDailyLastClaimDate," + (DailyLastClaimDate ?? ""));
        sw.WriteLine("ShopIapSpeed16," + (IapSpeed16 ? "true" : "false"));
        sw.WriteLine("ShopIapPixelPlus1," + IapPixelPlus1.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopIapCharacterPlus1," + IapCharacterPlus1.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopIapImportPlus1," + IapImportPlus1.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopIapBundlePlus1," + IapBundlePlus1.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopIapBundlePlus3," + IapBundlePlus3.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ShopIapHospitalPlus2," + IapHospitalPlus2.ToString(CultureInfo.InvariantCulture));
    }

    public bool TryRead(string key, string value)
    {
        if (string.IsNullOrEmpty(key) || !key.StartsWith("Shop", StringComparison.Ordinal))
            return false;
        if (key == "ShopLoginTotalDays")
        {
            ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out LoginTotalDays);
            return true;
        }
        if (key == "ShopLoginStreakDays")
        {
            int streak;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out streak) && streak > 0)
                LoginStreakDays = streak;
            else
                LoginStreakDays = 1;
            return true;
        }
        if (key == "ShopLastLoginDate")
        {
            LastLoginDate = value ?? "";
            return true;
        }
        if (key == "ShopDailyClaimedCount")
        {
            ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out DailyClaimedCount);
            return true;
        }
        if (key == "ShopDailyLastClaimDate")
        {
            DailyLastClaimDate = value ?? "";
            return true;
        }
        if (key == "ShopIapSpeed16")
        {
            IapSpeed16 = value == "true";
            return true;
        }
        if (key == "ShopIapPixelPlus1")
        {
            IapPixelPlus1 = ReadSlotBuyCount(value);
            return true;
        }
        if (key == "ShopIapCharacterPlus1")
        {
            IapCharacterPlus1 = ReadSlotBuyCount(value);
            return true;
        }
        if (key == "ShopIapImportPlus1")
        {
            IapImportPlus1 = ReadSlotBuyCount(value);
            return true;
        }
        if (key == "ShopIapBundlePlus1")
        {
            IapBundlePlus1 = ReadSlotBuyCount(value);
            return true;
        }
        if (key == "ShopIapBundlePlus3" || key == "ShopIapBundlePlus5")
        {
            IapBundlePlus3 = ReadSlotBuyCount(value);
            return true;
        }
        if (key == "ShopIapHospitalPlus2")
        {
            IapHospitalPlus2 = ReadHospitalBuyCount(value);
            return true;
        }
        return false;
    }

    static int ReadSlotBuyCount(string value)
    {
        if (value == "true")
            return 1;
        if (value == "false" || string.IsNullOrEmpty(value))
            return 0;
        int count;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 0)
            return 0;
        if (count > SlotProductBuyMax)
            return SlotProductBuyMax;
        return count;
    }

    static int ReadHospitalBuyCount(string value)
    {
        int count = ReadSlotBuyCount(value);
        if (count > HospitalPlus2BuyMax)
            return HospitalPlus2BuyMax;
        return count;
    }

    static ulong Mul(ulong a, ulong b)
    {
        if (a == 0 || b == 0)
            return 0;
        if (a > ulong.MaxValue / b)
            return ulong.MaxValue;
        return a * b;
    }
}
