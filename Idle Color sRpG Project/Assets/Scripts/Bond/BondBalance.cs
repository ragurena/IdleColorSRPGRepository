using System.Globalization;

// 交流の数字。依頼の中身は出したときにスロットへ写すので、あとからここを変えても進行中の依頼は変わらない。
// 好感度そのものは PersonClass.Affection。ここは段階と、依頼に使う仮の量だけ。
// 生産の仮手伝いはまだ入れない。段階を読む入口は ControllerProduction.BondAffectionLevel。
public static class BondBalance
{
    // 次の抽選までの秒。30秒が1%、1分が15%、2分が20%、3分が30%、4分が25%、5分が9%。
    public static readonly int[] DrawSeconds = { 30, 60, 120, 180, 240, 300 };
    public static readonly int[] DrawWeights = { 1, 15, 20, 30, 25, 9 };
    public const int NoteCap = 40;

    public const int StateEmpty = 0;
    public const int StateOffered = 1;
    public const int StateIncoming = 2;
    public const int StateOutgoing = 3;
    public const int StateReady = 7;

    public const int KindPixel = 1;
    public const int KindRgb = 2;
    public const int KindCharacter = 3;
    // 依頼の種類。RGB 6割、ピクセル 3割、キャラ 1割。出せない種類は外して、残りで振り直す。
    // キャラは作者・チュートリアル・森をまとめて1割。中では均等。
    public const int RequestWeightRgb = 60;
    public const int RequestWeightPixel = 30;
    public const int RequestWeightCharacter = 10;

    public const int PoolNone = 0;
    public const int PoolAuthor = 1;
    public const int PoolTutorial = 2;
    public const int PoolForest = 3;

    public const int TemplatePixel = 1;
    public const int TemplateRgb = 2;
    public const int TemplateAuthor = 3;
    public const int TemplateTutorial = 4;
    public const int TemplateForest = 5;
    public const int TemplateFavor = 100;

    public const int PhaseDeclined = 1;
    public const int PhaseDelivered = 2;
    public const int PhaseExpired = 3;
    public const int PhaseFavorFail = 4;
    public const int PhaseFavorSuccess = 5;

    public const int ToneThanks = 5;
    public const int ToneDecline = 6;

    // レベル1は0から。今のレベル n のあいだに必要な量は 10 × n の 1.3 乗。端数は四捨五入。99で止まる。
    public const int AffectionNeedBase = 10;
    public const double AffectionNeedExponent = 1.3;
    public const int AffectionLevelCap = 99;
    public static readonly int[] RequestMinutes = { 10, 15, 20, 30 };
    public static readonly int[] PixelCount = { 50, 100, 250, 500 };
    // メッセージクエストのRGB。難易度1から4。届く依頼と、自分から出す依頼の両方。
    public static readonly int[] RgbCount = { 10000, 50000, 100000, 200000 };
    public static readonly int[] CharacterCount = { 1, 2, 3, 5 };
    public static readonly int[] AffectionBase = { 1, 2, 5, 10 };
    // 昔の納品記録から難易度を戻すときだけ使う。
    public static readonly int[] IncomingAffection = { 5, 8, 12, 16 };
    public static readonly int[] FavorAffection = { 2, 3, 4, 5 };

    // お願いは自由入力にしない。小さい順。段階が上がると、後ろの量も出せる。
    public static readonly int[] FavorRgb = { 200, 1000, 5000 };
    public static readonly int[] FavorPixel = { 10, 40, 120 };
    public static readonly int[] FavorCharacter = { 1, 2 };
    // クエスト発注と、チグサ・モア・ソウガからの依頼は、モアとバトル１の100階クリア後。
    // それまではヒナタとアサギからだけ届く。判定は ControllerProduction.BondOrdersOpen。

    public static readonly string[] Talks = { "hinata", "asagi", "chigusa", "moa", "souga" };
    public static readonly string[] EarlyTalks = { "hinata", "asagi" };

    // ControllerProduction の生産できる階調と同じ。
    public static readonly int[] Channels = { 0, 32, 64, 96, 128, 160, 192, 224, 255 };
    public static readonly int[] PaletteR = { 0, 255, 255, 0, 0, 255, 255, 0, 128 };
    public static readonly int[] PaletteG = { 0, 255, 0, 255, 0, 255, 0, 255, 128 };
    public static readonly int[] PaletteB = { 0, 255, 0, 0, 255, 0, 255, 255, 128 };

    public static int PaletteCount
    {
        get { return PaletteR.Length; }
    }

    public static bool IsTalk(string talkId)
    {
        if (string.IsNullOrEmpty(talkId) || Talks == null)
            return false;
        for (int i = 0; i < Talks.Length; i++)
        {
            if (Talks[i] == talkId)
                return true;
        }
        return false;
    }

    public static bool IsEarlyTalk(string talkId)
    {
        if (string.IsNullOrEmpty(talkId) || EarlyTalks == null)
            return false;
        for (int i = 0; i < EarlyTalks.Length; i++)
        {
            if (EarlyTalks[i] == talkId)
                return true;
        }
        return false;
    }

    public static int PersonId(string talkId)
    {
        MessageFace face = MessageRoster.Find(talkId);
        if (face == null)
            return 0;
        return face.PersonId;
    }

    public static int PickRequestTemplate(bool pixel, System.Collections.Generic.List<int> characters)
    {
        int rgb = RequestWeightRgb;
        int pix = pixel ? RequestWeightPixel : 0;
        bool hasCharacter = characters != null && characters.Count > 0;
        int cha = hasCharacter ? RequestWeightCharacter : 0;
        int total = rgb + pix + cha;
        if (total <= 0)
            return 0;
        int roll = UnityEngine.Random.Range(0, total);
        if (roll < rgb)
            return TemplateRgb;
        roll -= rgb;
        if (roll < pix)
            return TemplatePixel;
        return characters[UnityEngine.Random.Range(0, characters.Count)];
    }

    public static long DrawDelayMs()
    {
        int roll = UnityEngine.Random.Range(0, 100);
        int passed = 0;
        int seconds = 180;
        int count = DrawSeconds == null ? 0 : DrawSeconds.Length;
        if (DrawWeights != null && DrawWeights.Length < count)
            count = DrawWeights.Length;
        for (int i = 0; i < count; i++)
        {
            int weight = DrawWeights[i];
            if (weight < 0)
                weight = 0;
            passed += weight;
            if (roll < passed)
            {
                seconds = DrawSeconds[i];
                break;
            }
        }
        if (seconds < 1)
            seconds = 30;
        return seconds * 1000L;
    }

    // 今のレベル n から次へ進むのに必要な好感度。
    public static int StepNeed(int level)
    {
        if (level < 1)
            level = 1;
        double raw = AffectionNeedBase * System.Math.Pow(level, AffectionNeedExponent);
        if (raw >= int.MaxValue)
            return int.MaxValue;
        if (raw < 1d)
            return 1;
        return (int)System.Math.Round(raw, System.MidpointRounding.AwayFromZero);
    }

    public static int Level(int points)
    {
        if (points < 0)
            points = 0;
        int level = 1;
        long sum = 0;
        while (level < AffectionLevelCap)
        {
            long next = sum + StepNeed(level);
            if (next > points)
                break;
            sum = next;
            level++;
        }
        return level;
    }

    // 今のレベルに入ったときの累計。レベル1は0。
    public static int LevelStart(int points)
    {
        int level = Level(points);
        long sum = 0;
        for (int n = 1; n < level; n++)
        {
            sum += StepNeed(n);
            if (sum > int.MaxValue)
                return int.MaxValue;
        }
        return (int)sum;
    }

    // 次の段階に届く好感度の累計。もう上が無いときは、今の値を返す。
    public static int NextNeed(int points)
    {
        if (points < 0)
            points = 0;
        int level = 1;
        long sum = 0;
        while (level < AffectionLevelCap)
        {
            long step = StepNeed(level);
            if (sum > int.MaxValue - step)
                return int.MaxValue;
            sum += step;
            if (sum > points)
                return (int)sum;
            level++;
        }
        return points;
    }

    // 今のレベルに入ってから、次のレベルまでの進み。上限なら満タン。
    public static void LevelProgress(int points, out int have, out int need)
    {
        if (points < 0)
            points = 0;
        int start = LevelStart(points);
        int next = NextNeed(points);
        have = points - start;
        if (have < 0)
            have = 0;
        if (next <= points || next <= start)
        {
            need = have > 0 ? have : 1;
            if (have < 1)
                have = need;
            return;
        }
        need = next - start;
    }

    // 依頼の難易度は4段階とも常に出る。好感度1ごとに割合が1段進み、27以上は 10,20,30,40 で止まる。
    // 難易度1が10に着くまで、1から6を引いて、4を難易度2、2を難易度3へ渡す。
    // そのあとは難易度2から3を引いて、難易度4へ渡す。どれも1%を下回らない。
    public static void RequestWeights(int points, out int first, out int second, out int third, out int fourth)
    {
        if (points < 0)
            points = 0;
        if (points > 14)
        {
            int extra = points - 14;
            if (extra > 13)
                extra = 13;
            first = 10;
            second = 59 - 3 * extra;
            third = 30;
            fourth = 1 + 3 * extra;
            return;
        }
        first = 94 - 6 * points;
        second = 3 + 4 * points;
        third = 2 + 2 * points;
        fourth = 1;
    }

    public static int At(int[] table, int level)
    {
        if (table == null || table.Length == 0)
            return 0;
        int index = level - 1;
        if (index < 0)
            index = 0;
        if (index >= table.Length)
            index = table.Length - 1;
        int value = table[index];
        if (value < 0)
            return 0;
        return value;
    }

    // 好感度レベル1がベース。1段階上がるごとに、ベースの10%を足す。
    public static int ScaledCount(int[] table, int difficulty, int affectionLevel)
    {
        int baseValue = At(table, difficulty);
        int steps = affectionLevel - 1;
        if (steps < 0)
            steps = 0;
        long amount = baseValue * (100L + 10L * steps) / 100L;
        if (amount < 1)
            return 1;
        if (amount > int.MaxValue)
            return int.MaxValue;
        return (int)amount;
    }

    // 好感度レベル1がベース。
    // 難易度1は3レベルごとに1体。難易度2と3は3レベルごとに1.5体を、合計してから切り上げ。難易度4は2レベルごとに1体。
    public static int CharacterNeed(int difficulty, int affectionLevel)
    {
        int steps = affectionLevel - 1;
        if (steps < 0)
            steps = 0;
        int extra;
        if (difficulty <= 1)
            extra = steps / 3;
        else if (difficulty >= 4)
            extra = steps / 2;
        else
        {
            int groups = steps / 3;
            extra = (groups * 3 + 1) / 2;
        }
        int amount = At(CharacterCount, difficulty) + extra;
        if (amount < 1)
            return 1;
        return amount;
    }

    // ピクセルとRGBはベースに、好感度レベルが上がるごとに1。キャラ納品はその倍。
    public static int DeliveryAffection(int difficulty, int affectionLevel, int kind)
    {
        int steps = affectionLevel - 1;
        if (steps < 0)
            steps = 0;
        int amount = At(AffectionBase, difficulty) + steps;
        if (amount < 1)
            amount = 1;
        if (kind == KindCharacter)
            amount *= 2;
        return amount;
    }

    // 得意のRGB、得意色のピクセル、その人の作者キャラは個数を2倍にする。好感度は変えない。
    public static int OrderCount(int kind, int difficulty, int affectionLevel, bool bonus)
    {
        int count = kind == KindCharacter
            ? CharacterNeed(difficulty, affectionLevel)
            : ScaledCount(kind == KindRgb ? RgbCount : PixelCount, difficulty, affectionLevel);
        if (bonus && count > 0 && count <= int.MaxValue / 2)
            count *= 2;
        return count;
    }

    // 受ける時間の半分。好感度5までは引かず、6から1レベルにつき30秒引く。1分を下回らない。
    public static long OrderDelayMs(int difficulty, int affectionLevel)
    {
        int receive = At(RequestMinutes, difficulty);
        if (receive < 1)
            receive = 1;
        int steps = affectionLevel - 5;
        if (steps < 0)
            steps = 0;
        long ms = receive * 60000L / 2L - steps * 30000L;
        if (ms < 60000L)
            ms = 60000L;
        return ms;
    }

    public static string OrderTimeText(long delayMs)
    {
        if (delayMs < 0)
            delayMs = 0;
        long minutes = delayMs / 60000L;
        long seconds = (delayMs / 1000L) % 60L;
        if (seconds == 0)
            return minutes.ToString(CultureInfo.InvariantCulture) + "分";
        return minutes.ToString(CultureInfo.InvariantCulture) + "分" + seconds.ToString("00", CultureInfo.InvariantCulture) + "秒";
    }

    // 受けた難易度と同じか下なら100%。1段上がるごとに25%下がる。
    public static int OrderChance(int difficulty, int receivedDifficulty)
    {
        if (difficulty < 1)
            difficulty = 1;
        if (receivedDifficulty < 1)
            receivedDifficulty = 1;
        int steps = difficulty - receivedDifficulty;
        if (steps < 0)
            steps = 0;
        int chance = 100 - 25 * steps;
        if (chance < 0)
            chance = 0;
        return chance;
    }

    // 依頼されたキャラより1段階大きいと半分、2段階以上大きいと4分の1。
    public static int OrderSizeChance(int chance, int stepsLarger)
    {
        if (chance < 0)
            chance = 0;
        if (stepsLarger >= 2)
            chance /= 4;
        else if (stepsLarger >= 1)
            chance /= 2;
        return chance;
    }

    // 色の階調数。各色を生産の階調へ寄せ、その段の番号を足す。0 が最低、255 が最高。
    public static int ColorSteps(long red, long green, long blue)
    {
        return ChannelIndex((int)red) + ChannelIndex((int)green) + ChannelIndex((int)blue);
    }

    // 求めた色より階調が1段多いと5%下げる。少ないと5%上げる。全難易度で、5〜100。
    public static int OrderColorChance(int chance, int stepsMore)
    {
        chance -= 5 * stepsMore;
        if (chance < 5)
            chance = 5;
        if (chance > 100)
            chance = 100;
        return chance;
    }

    public static int OrderSuccess(int kind, int difficulty, int receivedDifficulty, int sizeSteps, int colorStepsMore)
    {
        int chance = OrderSizeChance(OrderChance(difficulty, receivedDifficulty), kind == KindCharacter ? sizeSteps : 0);
        if (kind == KindPixel)
            chance = OrderColorChance(chance, colorStepsMore);
        return chance;
    }

    static int ChannelIndex(int value)
    {
        if (value < 0)
            value = 0;
        if (value > 255)
            value = 255;
        int best = 0;
        int bestDist = Abs(value - Channels[0]);
        for (int i = 1; i < Channels.Length; i++)
        {
            int dist = Abs(value - Channels[i]);
            if (dist < bestDist)
            {
                best = i;
                bestDist = dist;
            }
        }
        return best;
    }

    static int Abs(int value)
    {
        return value < 0 ? -value : value;
    }

    public static int OrderAffection(int difficulty, int affectionLevel, int kind)
    {
        return DeliveryAffection(difficulty, affectionLevel, kind);
    }

    public static bool ChannelIsMax(int channel, int red, int green, int blue)
    {
        int value = channel == 1 ? green : channel == 2 ? blue : red;
        return value >= red && value >= green && value >= blue;
    }

    public static string OrderAmountLabel(int kind, int difficulty, int affectionLevel, bool bonus, int receivedDifficulty, int sizeSteps)
    {
        int count = OrderCount(kind, difficulty, affectionLevel, bonus);
        string unit = kind == KindCharacter ? "体" : "個";
        long delay = OrderDelayMs(difficulty, affectionLevel);
        int chance = OrderSuccess(kind, difficulty, receivedDifficulty, sizeSteps, 0);
        int affection = OrderAffection(difficulty, affectionLevel, kind);
        return "難易度" + difficulty.ToString(CultureInfo.InvariantCulture) + "　" + count.ToString(CultureInfo.InvariantCulture) + unit
            + "　" + OrderTimeText(delay) + "　成功" + chance.ToString(CultureInfo.InvariantCulture) + "%　好感度+" + affection.ToString(CultureInfo.InvariantCulture);
    }

    // 量が多いほど下がり、段階が上がると戻る。無茶でも 5〜95 のあいだに収める。
    public static int ChancePercent(int level, long amount, long cap, int difficulty)
    {
        if (level < 1)
            level = 1;
        if (cap < 1)
            cap = 1;
        if (amount < 1)
            amount = 1;
        if (amount > cap)
            amount = cap;
        if (difficulty < 0)
            difficulty = 0;
        int ratio = (int)(amount * 100L / cap);
        int chance = 70 + level * 5 - difficulty * 8 - ratio / 2;
        if (chance < 5)
            chance = 5;
        if (chance > 95)
            chance = 95;
        return chance;
    }

    public static string ColorText(int r, int g, int b)
    {
        if (r < 0)
            r = 0;
        if (g < 0)
            g = 0;
        if (b < 0)
            b = 0;
        if (r > 255)
            r = 255;
        if (g > 255)
            g = 255;
        if (b > 255)
            b = 255;
        return "("
            + "<color=#FF2A2A>" + r.ToString(CultureInfo.InvariantCulture) + "</color>, "
            + "<color=#14B02A>" + g.ToString(CultureInfo.InvariantCulture) + "</color>, "
            + "<color=#2A62FF>" + b.ToString(CultureInfo.InvariantCulture) + "</color>)";
    }

    public static string ColorName(int r, int g, int b)
    {
        if (r == 0 && g == 0 && b == 0)
            return "黒";
        if (r == 255 && g == 255 && b == 255)
            return "白";
        if (r == 255 && g == 0 && b == 0)
            return "赤";
        if (r == 0 && g == 255 && b == 0)
            return "緑";
        if (r == 0 && g == 0 && b == 255)
            return "青";
        if (r == 255 && g == 255 && b == 0)
            return "黄";
        if (r == 255 && g == 0 && b == 255)
            return "紫";
        if (r == 0 && g == 255 && b == 255)
            return "水";
        if (r == 128 && g == 128 && b == 128)
            return "灰";
        return "R" + r.ToString(CultureInfo.InvariantCulture)
            + " G" + g.ToString(CultureInfo.InvariantCulture)
            + " B" + b.ToString(CultureInfo.InvariantCulture);
    }

    public static string Remain(long dueUnixMs, long nowUnixMs)
    {
        if (dueUnixMs <= 0)
            return "";
        long left = dueUnixMs - nowUnixMs;
        if (left < 0)
            left = 0;
        long seconds = (left + 999L) / 1000L;
        long minutes = seconds / 60L;
        if (minutes >= 1)
            return "あと" + minutes.ToString(CultureInfo.InvariantCulture) + "分";
        return "あと" + seconds.ToString(CultureInfo.InvariantCulture) + "秒";
    }
}

public sealed class BondCard
{
    public long Serial;
    public int Tone;
    public string Body = "";
    public string Log = "";
    public bool StockShort;
    public bool Accept;
    public bool Decline;
    public bool Deliver;
    public bool DeliverEnabled;
    public bool Receive;
    public bool ReceiveDone;
    public bool ReceiveFailed;
    public bool Timer;
    public long TimerTotalMs;
    public long TimerLeftMs;
    public long AnswerTotalMs;
    public long AnswerLeftMs;
    public bool Chip;
    public int ChipR;
    public int ChipG;
    public int ChipB;
    public uint CharacterId;
    public bool RgbText;
    public int RgbChannel;
    public int AffectionLevel;
    public int AffectionPoints;
    public int AffectionGain;
}

public sealed class BondFavor
{
    public int Kind;
    public long R;
    public long G;
    public long B;
    public long Count;
    public int Minutes;
    public int Affection;
    public string Label = "";
}

public sealed class BondOrderChoice
{
    public int Kind;
    public int Channel = -1;
    public long R;
    public long G;
    public long B;
    public uint CharacterId;
    public bool Bonus;
    public bool Locked;
    public int SizeSteps;
    public string Label = "";
    public long Need;
    public long Owned;
}
