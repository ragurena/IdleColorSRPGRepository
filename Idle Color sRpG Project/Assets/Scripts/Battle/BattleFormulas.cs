using System;

public static class BattleDamageCalculator
{
    public static long Calculate(long attack, long defense, BattleBalanceConfig config)
    {
        return Calculate(attack, defense, config, AttackType.Normal);
    }

    public static long Calculate(long attack, long defense, BattleBalanceConfig config, AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Normal:
                return CalculateNormal(attack, defense, config);
            default:
                return CalculateNormal(attack, defense, config);
        }
    }

    public static long CalculateNormal(long attack, long defense, BattleBalanceConfig config)
    {
        long minimum = config != null ? config.MinimumDamage : 1;
        if (minimum < 0)
            minimum = 0;
        long raw = attack - defense;
        if (raw < minimum)
            return minimum;
        return raw;
    }

    public static long AttackForWeakness(long attack, bool colorWeakness, bool typeWeakness, BattleBalanceConfig config)
    {
        if (attack < 0)
            attack = 0;
        double multiplier = 1.0;
        if (colorWeakness)
        {
            double colorMultiplier = config != null ? config.WeaknessAttackMultiplier : 3.0;
            if (colorMultiplier > 0.0)
                multiplier *= colorMultiplier;
        }
        if (typeWeakness)
        {
            double typeMultiplier = config != null ? config.WeaknessTypeAttackMultiplier : 2.0;
            if (typeMultiplier > 0.0)
                multiplier *= typeMultiplier;
        }
        if (multiplier == 1.0)
            return attack;
        return BattleMath.CeilToLong(attack * multiplier);
    }

    public static bool IsWeaknessHit(int attackerR, int attackerG, int attackerB, int weaknessR, int weaknessG, int weaknessB)
    {
        return attackerR == weaknessR && attackerG == weaknessG && attackerB == weaknessB;
    }
}

public enum AttackType
{
    Normal = 0
}

public static class BattleActionCount
{
    public static int Count(long spd, long baseSpd, BattleBalanceConfig config)
    {
        int min = config.MinActions;
        int max = config.MaxActions;
        if (max < min)
            max = min;
        if (baseSpd < 1)
            baseSpd = 1;
        if (spd < 0)
            spd = 0;
        int count = (int)(spd / baseSpd);
        return BattleMath.Clamp(count, min, max);
    }
}

public static class BattleRewardCalculator
{
    // 切り上げ(OBS * 不透明ピクセル * 属性値 * (0.9 + 敵レベル * 0.1) / 10)。
    // レベル1は倍率1。そのあと 1 以上なら切り上げで 2 で割る。
    public static long RgbGain(long obs, long opaquePixels, long attributeValue, int enemyLevel, BattleBalanceConfig config)
    {
        double divisor = config.RgbDivisor;
        if (divisor <= 0.0)
            divisor = 1.0;
        if (obs < 0)
            obs = 0;
        if (opaquePixels < 0)
            opaquePixels = 0;
        if (attributeValue < 0)
            attributeValue = 0;
        if (enemyLevel < 1)
            enemyLevel = 1;
        double levelScale = 0.9 + enemyLevel * 0.1;
        double raw = (obs * (double)opaquePixels * attributeValue * levelScale) / divisor;
        long gain = BattleMath.CeilToLong(raw);
        if (gain > 0)
            gain = (gain + 1) / 2;
        return gain;
    }

    public static long ExpGain(long opaquePixels, long attributeValue, BattleBalanceConfig config)
    {
        if (opaquePixels < 0)
            opaquePixels = 0;
        if (attributeValue < 0)
            attributeValue = 0;
        // 無属性は属性値が 0。ピクセルがある敵は最低 1 にする。
        if (opaquePixels > 0 && attributeValue < 1)
            attributeValue = 1;
        double multiplier = config.ExpMultiplier;
        if (multiplier < 0.0)
            multiplier = 0.0;
        return BattleMath.CeilToLong(opaquePixels * (double)attributeValue * multiplier);
    }

    // 一辺8はそのまま。2倍になるごとに2.5で掛け、小数第1位未満は切り捨てる。16は2.5、32は6.2、64は15.6、128は39.0。経験値を割った端数は切り上げ。
    public static long ExpGainForSize(long baseExp, int size)
    {
        if (baseExp <= 0)
            return 0;
        decimal divisor = ExpSizeDivisorDecimal(size);
        if (divisor <= 1m)
            return baseExp;
        decimal raw = baseExp / divisor;
        if (raw >= long.MaxValue)
            return long.MaxValue;
        return (long)decimal.Ceiling(raw);
    }

    public static double ExpSizeDivisor(int size)
    {
        return (double)ExpSizeDivisorDecimal(size);
    }

    static decimal ExpSizeDivisorDecimal(int size)
    {
        int steps = ExpSizeSteps(size);
        decimal divisor = 1m;
        for (int i = 0; i < steps; i++)
            divisor *= 2.5m;
        return decimal.Floor(divisor * 10m) / 10m;
    }

    static int ExpSizeSteps(int size)
    {
        int steps = 0;
        int span = 8;
        while (size > span && span <= int.MaxValue / 2)
        {
            span *= 2;
            steps++;
        }
        return steps;
    }

    // 基礎経験値に、基礎経験値 ×（レベル－1）× 2 / 100 を足す。1レベルごとに基礎の2%。レベル1以下は基礎のまま。端数は切り上げ。
    public static long ExpGainForLevel(long baseExp, int level)
    {
        if (baseExp < 0)
            baseExp = 0;
        if (level < 1)
            level = 1;
        long bonus = BattleMath.CeilToLong(baseExp * (level - 1) * 2.0 / 100.0);
        if (bonus < 0)
            bonus = 0;
        return baseExp + bonus;
    }

    // 合成回数1回につき2%。端数は切り上げ。0回はそのまま。
    public static long ExpGainForFusion(long baseExp, int fusionCount)
    {
        if (baseExp < 0)
            baseExp = 0;
        if (fusionCount < 1 || baseExp == 0)
            return baseExp;
        long bonus = BattleMath.CeilToLong(baseExp * fusionCount * 2.0 / 100.0);
        if (bonus < 0)
            bonus = 0;
        if (baseExp > long.MaxValue - bonus)
            return long.MaxValue;
        return baseExp + bonus;
    }

    // レベル上乗せ後の経験値を 2 で割る。端数は切り上げ。0 はそのまま。
    public static long ExpReward(long totalExp)
    {
        return BattleMath.CeilDivPositive(totalExp, 2);
    }

    // HP/500、ATK/50、DEF/10。どれも切り上げで最低1。弱い敵でも3になるので3引く。
    // 倒したあとの HP は 0 なので、最大HPを使う。
    public static long ExpStatBonus(long hpMax, long atk, long def)
    {
        long bonus = ExpStatPart(hpMax, 500) + ExpStatPart(atk, 50) + ExpStatPart(def, 10) - 3;
        if (bonus < 0)
            return 0;
        return bonus;
    }

    static long ExpStatPart(long stat, long divisor)
    {
        if (stat < 0)
            stat = 0;
        long part = BattleMath.CeilDivPositive(stat, divisor);
        if (part < 1)
            return 1;
        return part;
    }

    // 2で割ったあとの経験値へ、敵の強さぶんを足す。経験値が0のときはそのまま。
    public static long ExpGainForStats(long exp, long hpMax, long atk, long def)
    {
        if (exp <= 0)
            return exp < 0 ? 0 : exp;
        long bonus = ExpStatBonus(hpMax, atk, def);
        if (bonus <= 0)
            return exp;
        if (exp > long.MaxValue - bonus)
            return long.MaxValue;
        return exp + bonus;
    }

    // 倒したときの経験値を、まだ受け取れる味方の人数で割る。端数は切り上げ。
    // レベル上限で経験値が満タンの味方は人数に入れない。
    public static long ExpShare(long totalExp, int recipientCount)
    {
        return BattleMath.CeilDivPositive(totalExp, recipientCount);
    }

    // 今までの経験値に、星1つにつき1%を足してから、さらに1を足す。端数は切り上げ。
    // 分配とレベル差のあとに掛ける。星が0、または経験値が0のときはそのまま。
    public static long ExpGainForStars(long exp, int stars)
    {
        if (exp <= 0)
            return exp < 0 ? 0 : exp;
        if (stars < 1)
            return exp;
        long bonus = BattleMath.CeilToLong(exp * stars / 100.0);
        if (bonus < 0)
            bonus = 0;
        if (bonus > long.MaxValue - stars)
            return long.MaxValue;
        long added = bonus + stars;
        if (exp > long.MaxValue - added)
            return long.MaxValue;
        return exp + added;
    }

    // 101〜200階は各味方へ3。201〜300階は5。それ以外は0。
    public static int ExpFloorBonus(int floor)
    {
        if (floor >= 201 && floor <= 300)
            return 5;
        if (floor >= 101 && floor <= 200)
            return 3;
        return 0;
    }

    // 星のあとに、階の固定値を各味方の経験値へ足す。経験値が0のときはそのまま。
    public static long ExpGainForFloor(long exp, int floor)
    {
        if (exp <= 0)
            return exp < 0 ? 0 : exp;
        int bonus = ExpFloorBonus(floor);
        if (bonus <= 0)
            return exp;
        if (exp > long.MaxValue - bonus)
            return long.MaxValue;
        return exp + bonus;
    }

    // ステージが進むごとに各味方へ2。チュートリアルは0、スライムの森は2、チグサとバトル１は4。ギャラリーは足さない。
    public static int ExpStageBonus(int stageIndex)
    {
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return 0;
        return (stageIndex - 1) * 2;
    }

    // 星と階のあとに、ステージの固定値を各味方の経験値へ足す。経験値が0のときはそのまま。
    public static long ExpGainForStage(long exp, int stageIndex)
    {
        if (exp <= 0)
            return exp < 0 ? 0 : exp;
        int bonus = ExpStageBonus(stageIndex);
        if (bonus <= 0)
            return exp;
        if (exp > long.MaxValue - bonus)
            return long.MaxValue;
        return exp + bonus;
    }

    // 分配後の取り分に、味方ごとの差を掛ける。
    // 敵が10レベル高いと1.2倍、10低いと0.8倍。
    // サイズは一辺が2倍になる段差ごとに、敵が大きいと0.1足し、小さいと0.1引く。同じ段は変えない。
    // 倍率が0以下なら0。端数は切り上げ。
    public static long ExpGainForOpponent(long share, int enemyLevel, int enemySize, int allyLevel, int allySize)
    {
        if (share <= 0)
            return 0;
        if (enemyLevel < 1)
            enemyLevel = 1;
        if (allyLevel < 1)
            allyLevel = 1;
        double scale = 1.0 + (enemyLevel - allyLevel) * 0.02;
        scale += (ExpSizeSteps(enemySize) - ExpSizeSteps(allySize)) * 0.1;
        if (scale <= 0.0)
            return 0;
        return BattleMath.CeilToLong(share * scale);
    }

    public static double ExpOrbDropProbability(long luc, BattleBalanceConfig config)
    {
        if (luc < 0)
            luc = 0;
        return BattleMath.Clamp01(luc * config.ExpOrbRatePerLuc, config.ExpOrbRateCap);
    }

    public static double RecruitProbability(long luc, long obs, BattleBalanceConfig config)
    {
        if (luc < 0)
            luc = 0;
        if (obs < 0)
            obs = 0;
        return BattleMath.Clamp01((luc + obs) * config.RecruitRatePerPoint, config.RecruitRateCap);
    }

    // サイズ8は10・50・100体ごと。16は20・100・200体ごと。32は30・150・300体ごと。
    // 64は40・200・400体ごと。128は50・250・500体ごと。256は60・300・600体ごと。
    // サイズが倍になるたびに、区切りは100体ずつ増える。
    public static int RecruitSizeScale(int size)
    {
        if (size < 8)
            size = 8;
        int scale = 1;
        int band = 8;
        while (band < size && band <= 262144)
        {
            int next = band * 2;
            if (next > size || next <= band)
                break;
            band = next;
            scale++;
        }
        return scale;
    }

    public static bool IsGuaranteedRecruitCount(ulong defeatCount, int size)
    {
        int scale = RecruitSizeScale(size);
        ulong early = (ulong)(10 * scale);
        ulong middle = (ulong)(50 * scale);
        ulong interval = (ulong)(100 * scale);
        if (defeatCount == early || defeatCount == middle)
            return true;
        return interval > 0 && defeatCount >= interval && defeatCount % interval == 0;
    }

    // 赤緑青はその色へ。光と闇は合計が取得量と一致するよう R, G, B に分ける。
    public static void SplitRgb(CharacterAttribute attribute, long amount, out long r, out long g, out long b)
    {
        r = 0;
        g = 0;
        b = 0;
        if (amount <= 0)
            return;

        switch (attribute)
        {
            case CharacterAttribute.Fire:
                r = amount;
                break;
            case CharacterAttribute.Grass:
                g = amount;
                break;
            case CharacterAttribute.Water:
                b = amount;
                break;
            case CharacterAttribute.Light:
            case CharacterAttribute.Dark:
                r = amount / 3;
                g = amount / 3;
                b = amount / 3;
                long remainder = amount - (r + g + b);
                if (remainder >= 1)
                    r++;
                if (remainder >= 2)
                    g++;
                break;
            default:
                break;
        }
    }
}

public struct LevelGrowth
{
    public long NewHpMax;
    public long HpDelta;
    public long NewAtk;
    public long AtkDelta;
    public long NewDef;
    public long DefDelta;
    public long NewSpd;
    public long SpdDelta;
}

public static class BattleLevelGrowth
{
    public static LevelGrowth Grow(long hpMax, long atk, long def, long spd, BattleBalanceConfig config)
    {
        LevelGrowth growth = new LevelGrowth();
        growth.NewHpMax = AddGrowth(hpMax, config.HpGrowthRate, 1);
        growth.NewAtk = AddGrowth(atk, config.AtkGrowthRate, 1);
        growth.NewDef = AddGrowth(def, config.DefGrowthRate, 1);
        long currentSpd = spd < 1 ? 1 : spd;
        if (currentSpd > CharacterClass.SpdMax)
            currentSpd = CharacterClass.SpdMax;
        growth.NewSpd = currentSpd >= CharacterClass.SpdMax ? CharacterClass.SpdMax : currentSpd + 1;
        if (growth.NewHpMax < 1)
            growth.NewHpMax = 1;
        growth.HpDelta = growth.NewHpMax - (hpMax < 0 ? 0 : hpMax);
        growth.AtkDelta = growth.NewAtk - (atk < 0 ? 0 : atk);
        growth.DefDelta = growth.NewDef - (def < 0 ? 0 : def);
        growth.SpdDelta = growth.NewSpd - (spd < 0 ? 0 : spd);
        if (growth.HpDelta < 0)
            growth.HpDelta = 0;
        if (growth.AtkDelta < 0)
            growth.AtkDelta = 0;
        if (growth.DefDelta < 0)
            growth.DefDelta = 0;
        if (growth.SpdDelta < 0)
            growth.SpdDelta = 0;
        return growth;
    }

    // レベル1は基礎のまま。2以降は、レベル-1 回ぶん成長率を足す。
    public static long GrowthSteps(long level)
    {
        if (level <= 1)
            return 0;
        return level - 1;
    }

    public static void ApplyLevels(long hp, long atk, long def, long spd, long level, BattleBalanceConfig config, out long grownHp, out long grownAtk, out long grownDef, out long grownSpd)
    {
        if (hp < 0)
            hp = 0;
        if (atk < 0)
            atk = 0;
        if (def < 0)
            def = 0;
        if (spd < 1)
            spd = 1;
        grownHp = hp;
        grownAtk = atk;
        grownDef = def;
        grownSpd = spd;
        if (level < 1)
            level = 1;
        if (config == null)
        {
            grownSpd = CharacterClass.ClampSpd(grownSpd);
            return;
        }
        if (level > config.MaxLevel)
            level = config.MaxLevel;
        long steps = GrowthSteps(level);
        if (steps <= 0)
        {
            grownSpd = CharacterClass.ClampSpd(grownSpd);
            return;
        }

        grownHp = AddGrowth(hp, config.HpGrowthRate, steps);
        grownAtk = AddGrowth(atk, config.AtkGrowthRate, steps);
        grownDef = AddGrowth(def, config.DefGrowthRate, steps);
        grownSpd = spd > long.MaxValue - steps ? long.MaxValue : spd + steps;
        if (grownSpd > CharacterClass.SpdMax)
            grownSpd = CharacterClass.SpdMax;
        if (grownSpd < 1)
            grownSpd = 1;
        if (grownHp < 1)
            grownHp = 1;
    }

    //基礎値の rate を level 回ぶん足す。複利にはしない。1レベルにつき最低 +1。
    public static long AddGrowth(long baseStat, double rate, long level)
    {
        if (baseStat < 0)
            baseStat = 0;
        if (rate < 0.0)
            rate = 0.0;
        if (level <= 0)
            return baseStat;

        long bonus = BattleMath.CeilToLong((double)baseStat * rate * level);
        if (bonus < level)
            bonus = level;
        if (baseStat > long.MaxValue - bonus)
            return long.MaxValue;
        return baseStat + bonus;
    }
}

public static class BattleExperience
{
    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels)
    {
        return Add(ref level, ref exp, ref expMax, gain, config, opaquePixels, 8, false, null);
    }

    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels, int size)
    {
        return Add(ref level, ref exp, ref expMax, gain, config, opaquePixels, size, false, null);
    }

    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels, int size, bool easyGrow)
    {
        return Add(ref level, ref exp, ref expMax, gain, config, opaquePixels, size, easyGrow, null);
    }

    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels, System.Action onLevel)
    {
        return Add(ref level, ref exp, ref expMax, gain, config, opaquePixels, 8, false, onLevel);
    }

    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels, int size, System.Action onLevel)
    {
        return Add(ref level, ref exp, ref expMax, gain, config, opaquePixels, size, false, onLevel);
    }

    public static int Add(ref long level, ref long exp, ref long expMax, long gain, BattleBalanceConfig config, long opaquePixels, int size, bool easyGrow, System.Action onLevel)
    {
        if (gain < 0)
            gain = 0;
        if (level < 1)
            level = 1;
        if (exp < 0)
            exp = 0;
        if (expMax <= 0)
            expMax = config.ExpToNext(level, opaquePixels, size, easyGrow);

        exp += gain;
        int levelsGained = 0;
        int guard = config.MaxLevelsPerExpGrant;
        if (guard < 1)
            guard = 1;

        while (levelsGained < guard && level < config.MaxLevel && exp >= expMax)
        {
            exp -= expMax;
            level++;
            levelsGained++;
            if (onLevel != null)
                onLevel();
            expMax = config.ExpToNext(level, opaquePixels, size, easyGrow);
        }

        if (level >= config.MaxLevel)
        {
            long cap = expMax - 1;
            if (cap < 0)
                cap = 0;
            if (exp > cap)
                exp = cap;
        }

        return levelsGained;
    }
}
