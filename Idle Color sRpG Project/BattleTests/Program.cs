using System;
using System.Collections.Generic;

sealed class FixedRandom : IBattleRandom
{
    public int IntValue;
    public double DoubleValue;

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
            return minInclusive;
        if (IntValue < minInclusive || IntValue >= maxExclusive)
            return minInclusive;
        return IntValue;
    }

    public double NextDouble()
    {
        return DoubleValue;
    }
}

sealed class RecordingSink : IBattleRewardSink
{
    public readonly List<string> Calls = new List<string>();

    public void GrantRgb(BattleUnit source, CharacterAttribute attribute, long amount)
    {
        Calls.Add("rgb");
    }

    public void GrantPixels(int r, int g, int b, long count)
    {
        Calls.Add("pixel");
    }

    public readonly List<long> ExpGrants = new List<long>();
    public readonly List<int> ExpUnitIds = new List<int>();
    public int BlockExpUnitId = -1;
    public int EarnedStarsCount;

    public int EarnedStars()
    {
        return EarnedStarsCount;
    }

    public void GrantExp(BattleUnit ally, long exp)
    {
        Calls.Add("exp");
        ExpGrants.Add(exp);
        if (ally != null)
            ExpUnitIds.Add(ally.UnitId);
    }

    public bool CanReceiveExp(BattleUnit ally)
    {
        return ally == null || ally.UnitId != BlockExpUnitId;
    }

    public void GrantItem(int itemId, int count)
    {
        Calls.Add("item");
    }

    public bool AllowsRecruit()
    {
        return true;
    }

    public bool UsesRecruitPity()
    {
        return true;
    }

    public void Recruit(uint characterId)
    {
        Calls.Add("recruit");
    }

    public void NoteDefeated(uint characterId, int size)
    {
        Calls.Add("catalog");
    }

    public void NoteAllyFainted(uint characterId)
    {
        Calls.Add("hospital");
    }

    public bool IsGuaranteedRecruit(int size)
    {
        return false;
    }

    public bool ForceRecruit;

    public bool ForcesUnownedRecruit(uint characterId)
    {
        return ForceRecruit;
    }

    public void EndForcedRecruit()
    {
        ForceRecruit = false;
        Calls.Add("charm-end");
    }
}

static class Program
{
    static int _failures;

    static void Main()
    {
        BattleBalanceConfig config = BattleBalanceConfig.CreateDefault();
        TestCeil();
        TestProbabilities(config);
        TestDamage(config);
        TestActions(config);
        TestGrowth(config);
        TestAttribute();
        TestComplement();
        TestRewards(config);
        TestCharmRecruit(config);
        TestExpShareSkipsFull(config);
        TestExpStars(config);
        TestTurnOrder(config);
        TestTargeting();
        TestKnockout(config);
        TestWeightedAndBoss();
        TestFusion();
        TestDefeatOrder(config);
        TestReviveCancelsAction(config);
        TestAllyPriorityWhenBothGone(config);
        _failures += PersonTests.Run();

        if (_failures > 0)
        {
            Console.WriteLine("FAILED " + _failures.ToString());
            Environment.Exit(1);
        }
        Console.WriteLine("OK");
    }

    static void TestCeil()
    {
        Check(BattleMath.CeilToLong(127.01) == 128, "127.01");
        Check(BattleMath.CeilToLong(127.50) == 128, "127.50");
        Check(BattleMath.CeilToLong(127.99) == 128, "127.99");
        Check(BattleMath.CeilToLong(127.0) == 127, "127");
        Check(BattleMath.CeilToLong(0) == 0, "0");
    }

    static void TestProbabilities(BattleBalanceConfig config)
    {
        CheckClose(BattleRewardCalculator.ExpOrbDropProbability(1, config), 0.05, "orb luc 1");
        CheckClose(BattleRewardCalculator.ExpOrbDropProbability(10, config), 0.50, "orb luc 10");
        CheckClose(BattleRewardCalculator.ExpOrbDropProbability(20, config), 0.50, "orb luc 20");
        CheckClose(BattleRewardCalculator.RecruitProbability(5, 0, config), 0.01, "recruit 5");
        CheckClose(BattleRewardCalculator.RecruitProbability(3, 2, config), 0.01, "recruit 3+2");
        CheckClose(BattleRewardCalculator.RecruitProbability(10, 0, config), 0.02, "recruit 10");
        CheckClose(BattleRewardCalculator.RecruitProbability(6, 4, config), 0.02, "recruit 6+4");
        CheckClose(BattleRewardCalculator.RecruitProbability(25, 0, config), 0.05, "recruit 25");
        CheckClose(BattleRewardCalculator.RecruitProbability(20, 5, config), 0.05, "recruit 20+5");
        CheckClose(BattleRewardCalculator.RecruitProbability(50, 0, config), 0.05, "recruit 50");
        CheckClose(BattleRewardCalculator.RecruitProbability(40, 10, config), 0.05, "recruit 40+10");
    }

    static void TestDamage(BattleBalanceConfig config)
    {
        Check(BattleDamageCalculator.Calculate(10, 3, config) == 7, "damage 7");
        Check(BattleDamageCalculator.Calculate(3, 10, config) == 1, "minimum damage");
        Check(BattleDamageCalculator.Calculate(5, 5, config) == 1, "equal atk def");
        Check(BattleDamageCalculator.AttackForWeakness(10, true, false, config) == 30, "weakness color attack");
        Check(BattleDamageCalculator.AttackForWeakness(10, false, true, config) == 20, "weakness type attack");
        Check(BattleDamageCalculator.AttackForWeakness(10, true, true, config) == 60, "weakness color and type");
        Check(BattleDamageCalculator.Calculate(BattleDamageCalculator.AttackForWeakness(10, true, false, config), 3, config) == 27, "weakness damage");
        Check(BattleDamageCalculator.IsWeaknessHit(0, 255, 255, 0, 255, 255), "weakness match");
        Check(AttributeWeakness.Of(CharacterAttribute.Fire) == CharacterAttribute.Water, "fire weak to water");
        Check(AttributeWeakness.Of(CharacterAttribute.Grass) == CharacterAttribute.Fire, "grass weak to fire");
        Check(AttributeWeakness.Of(CharacterAttribute.Water) == CharacterAttribute.Grass, "water weak to grass");
        Check(AttributeWeakness.Of(CharacterAttribute.Light) == CharacterAttribute.Dark, "light weak to dark");
        Check(AttributeWeakness.Of(CharacterAttribute.Dark) == CharacterAttribute.Light, "dark weak to light");
        Check(AttributeWeakness.IsHit(CharacterAttribute.Water, CharacterAttribute.Water), "type hit");
        Check(!AttributeWeakness.IsHit(CharacterAttribute.Fire, CharacterAttribute.None), "type none");
    }

    static void TestActions(BattleBalanceConfig config)
    {
        Check(BattleActionCount.Count(10, 10, config) == 1, "action 1");
        Check(BattleActionCount.Count(19, 10, config) == 1, "action floor");
        Check(BattleActionCount.Count(20, 10, config) == 2, "action 2");
        Check(BattleActionCount.Count(30, 10, config) == 3, "action 3");
        Check(BattleActionCount.Count(100, 10, config) == 3, "action cap");
        Check(BattleActionCount.Count(0, 10, config) == 1, "action min");
    }

    static void TestGrowth(BattleBalanceConfig config)
    {
        LevelGrowth growth = BattleLevelGrowth.Grow(100, 20, 10, 50, config);
        long hp = 40 + growth.HpDelta;
        Check(growth.NewHpMax == 105 && growth.HpDelta == 5 && hp == 45, "hp growth");
        Check(growth.NewAtk == 21 && growth.AtkDelta == 1, "atk growth");
        Check(growth.NewDef == 11 && growth.DefDelta == 1, "def growth");
        Check(growth.NewSpd == 51 && growth.SpdDelta == 1, "spd gains 1");
        long hp2;
        long atk2;
        long def2;
        long spd2;
        BattleLevelGrowth.ApplyLevels(100, 20, 10, 50, 1, config, out hp2, out atk2, out def2, out spd2);
        Check(hp2 == 100 && atk2 == 20 && def2 == 10 && spd2 == 50, "level 1 stays base");
        BattleLevelGrowth.ApplyLevels(100, 20, 10, 50, 3, config, out hp2, out atk2, out def2, out spd2);
        Check(hp2 == 110 && atk2 == 22 && def2 == 12 && spd2 == 52, "level 3 is two growths");
        BattleLevelGrowth.ApplyLevels(1000, 10, 10, 10, 328, config, out hp2, out atk2, out def2, out spd2);
        Check(hp2 == 17350 && atk2 == 337 && def2 == 337, "level 328 is 327 growths");
        Check(BattleLevelGrowth.AddGrowth(100, config.RgbGrowthRate, 327) == 427, "rgb grows 1 percent of base");
        Check(BattleLevelGrowth.AddGrowth(1, 0.01, 50) == 51, "small stat gains at least 1 per level");
    }

    static void TestComplement()
    {
        int r;
        int g;
        int b;
        HsvComplement.Complementary(255, 0, 0, out r, out g, out b);
        Check(r == 0 && g == 255 && b == 255, "complement red");
        HsvComplement.Complementary(0, 255, 0, out r, out g, out b);
        Check(r == 255 && g == 0 && b == 255, "complement green");
        HsvComplement.Complementary(0, 0, 255, out r, out g, out b);
        Check(r == 255 && g == 255 && b == 0, "complement blue");
        HsvComplement.Complementary(128, 128, 128, out r, out g, out b);
        Check(r == 128 && g == 128 && b == 128, "complement gray");
    }

    static void TestAttribute()
    {
        Check(AttributeColorValue.ChannelStep(0) == 1, "step 0");
        Check(AttributeColorValue.ChannelStep(32) == 2, "step 32");
        Check(AttributeColorValue.ChannelStep(64) == 3, "step 64");
        Check(AttributeColorValue.ChannelStep(224) == 8, "step 224");
        Check(AttributeColorValue.ChannelStep(255) == 9, "step 255");
        Check(AttributeColorValue.AttributeBand(0) == 1, "band 0");
        Check(AttributeColorValue.AttributeBand(64) == 1, "band 64");
        Check(AttributeColorValue.AttributeBand(96) == 2, "band 96");
        Check(AttributeColorValue.AttributeBand(160) == 2, "band 160");
        Check(AttributeColorValue.AttributeBand(192) == 3, "band 192");
        Check(AttributeColorValue.AttributeBand(255) == 3, "band 255");
        Check(AttributeColorValue.GetAttributeColorValue(CharacterAttribute.Fire, 32, 64, 255) == 1, "red");
        Check(AttributeColorValue.GetAttributeColorValue(CharacterAttribute.Grass, 32, 64, 255) == 1, "green");
        Check(AttributeColorValue.GetAttributeColorValue(CharacterAttribute.Water, 32, 64, 255) == 3, "blue");
        Check(AttributeColorValue.GetAttributeColorValue(CharacterAttribute.Light, 32, 64, 255) == 5, "light");
        Check(AttributeColorValue.GetAttributeColorValue(CharacterAttribute.Dark, 32, 64, 255) == 2, "dark");
    }

    static void TestRewards(BattleBalanceConfig config)
    {
        Check(BattleRewardCalculator.RgbGain(1, 1, 1, 1, config) == 1, "rgb ceil");
        Check(BattleRewardCalculator.RgbGain(2, 5, 3, 1, config) == 2, "rgb exact");
        Check(BattleRewardCalculator.RgbGain(2, 5, 3, 2, config) == 2, "rgb level 2");
        Check(BattleRewardCalculator.RgbGain(10, 10, 1, 1, config) == 5, "rgb level 1 scale");
        Check(BattleRewardCalculator.RgbGain(10, 10, 1, 11, config) == 10, "rgb level 11 doubles");
        Check(BattleRewardCalculator.ExpGain(10, 10, config) == 100, "exp");
        Check(BattleRewardCalculator.ExpGain(43, 0, config) == 43, "exp black");
        Check(BattleRewardCalculator.ExpGain(0, 0, config) == 0, "exp empty");
        Check(BattleRewardCalculator.ExpSizeDivisor(8) == 1, "size 8");
        CheckClose(BattleRewardCalculator.ExpSizeDivisor(16), 2.5, "size 16");
        CheckClose(BattleRewardCalculator.ExpSizeDivisor(32), 6.2, "size 32");
        CheckClose(BattleRewardCalculator.ExpSizeDivisor(64), 15.6, "size 64");
        CheckClose(BattleRewardCalculator.ExpSizeDivisor(128), 39.0, "size 128");
        Check(BattleRewardCalculator.ExpSizeDivisor(4) == 1, "size under 8");
        Check(BattleRewardCalculator.ExpGainForSize(90, 8) == 90, "exp size 8");
        Check(BattleRewardCalculator.ExpGainForSize(90, 16) == 36, "exp size 16");
        Check(BattleRewardCalculator.ExpGainForSize(90, 32) == 15, "exp size 32");
        Check(BattleRewardCalculator.ExpGainForSize(10, 16) == 4, "exp size ceil");
        Check(BattleRewardCalculator.ExpGainForSize(0, 32) == 0, "exp size zero");
        Check(BattleRewardCalculator.ExpReward(20) == 10, "exp divided by 2");
        Check(BattleRewardCalculator.ExpReward(1) == 1, "exp divide keeps 1");
        Check(BattleRewardCalculator.ExpReward(0) == 0, "exp divide zero");
        Check(BattleRewardCalculator.ExpStatBonus(500, 50, 10) == 0, "exp stats base");
        Check(BattleRewardCalculator.ExpStatBonus(10, 0, 0) == 0, "exp stats weak");
        Check(BattleRewardCalculator.ExpStatBonus(501, 50, 10) == 1, "exp stats hp ceil");
        Check(BattleRewardCalculator.ExpStatBonus(1000, 100, 20) == 3, "exp stats strong");
        Check(BattleRewardCalculator.ExpStatBonus(1, 51, 11) == 2, "exp stats mixed ceil");
        Check(BattleRewardCalculator.ExpGainForStats(10, 500, 50, 10) == 10, "exp stats keep base");
        Check(BattleRewardCalculator.ExpGainForStats(10, 1000, 100, 20) == 13, "exp stats add");
        Check(BattleRewardCalculator.ExpGainForStats(0, 1000, 100, 20) == 0, "exp stats zero");
        Check(BattleRewardCalculator.ExpGainForFusion(100, 0) == 100, "exp fusion 0");
        Check(BattleRewardCalculator.ExpGainForFusion(100, 1) == 102, "exp fusion 1");
        Check(BattleRewardCalculator.ExpGainForFusion(50, 1) == 51, "exp fusion ceil");
        Check(BattleRewardCalculator.ExpGainForFusion(0, 4) == 0, "exp fusion zero");
        Check(BattleRewardCalculator.ExpGainForLevel(100, 1) == 100, "exp level 1");
        Check(BattleRewardCalculator.ExpGainForLevel(100, 11) == 120, "exp level 11");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 10, 16, 10, 16) == 100, "exp gap same");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 20, 16, 10, 16) == 120, "exp gap level up");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 10, 16, 20, 16) == 80, "exp gap level down");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 10, 32, 10, 16) == 110, "exp gap size up");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 10, 8, 10, 16) == 90, "exp gap size down");
        Check(BattleRewardCalculator.ExpGainForOpponent(100, 20, 32, 10, 16) == 130, "exp gap both");
        Check(config.ExpToNext(1, 43) == 43, "exp table lv1");
        Check(config.ExpToNext(2, 43) == 129, "exp table lv2");
        Check(config.ExpToNext(3, 10) == 40, "exp table lv3");
        Check(BattleBalanceConfig.ExpSizeStep(8) == 1, "exp size step 8");
        Check(BattleBalanceConfig.ExpSizeStep(16) == 2, "exp size step 16");
        Check(BattleBalanceConfig.ExpSizeStep(32) == 3, "exp size step 32");
        Check(Math.Abs(BattleBalanceConfig.ExpLevelExponent(8) - 1.15) < 0.0001, "exp exponent 8");
        Check(Math.Abs(BattleBalanceConfig.ExpLevelExponent(16) - 1.14) < 0.0001, "exp exponent 16");
        Check(Math.Abs(BattleBalanceConfig.ExpLevelExponent(32) - 1.13) < 0.0001, "exp exponent 32");
        Check(config.ExpToNext(2, 100, 16) == 300, "exp table lv2 size16");
        Check(config.ExpToNext(2, 100, 32) == 300, "exp table lv2 size32");
        Check(BattleRewardCalculator.ExpShare(100, 1) == 100, "exp share 1");
        Check(BattleRewardCalculator.ExpShare(100, 3) == 34, "exp share 3");
        Check(BattleRewardCalculator.ExpShare(100, 0) == 0, "exp share 0");
        Check(BattleRewardCalculator.ExpGainForStars(100, 0) == 100, "exp stars 0");
        Check(BattleRewardCalculator.ExpGainForStars(100, 1) == 102, "exp stars 1");
        Check(BattleRewardCalculator.ExpGainForStars(100, 3) == 106, "exp stars 3");
        Check(BattleRewardCalculator.ExpGainForStars(50, 1) == 52, "exp stars ceil");
        Check(BattleRewardCalculator.ExpGainForStars(1, 1) == 3, "exp stars small");
        Check(BattleRewardCalculator.ExpGainForStars(0, 4) == 0, "exp stars zero");
        Check(BattleRewardCalculator.ExpGainForStars(10, -1) == 10, "exp stars negative");
        Check(BattleRewardCalculator.ExpFloorBonus(100) == 0, "floor bonus 100");
        Check(BattleRewardCalculator.ExpFloorBonus(101) == 3, "floor bonus 101");
        Check(BattleRewardCalculator.ExpFloorBonus(200) == 3, "floor bonus 200");
        Check(BattleRewardCalculator.ExpFloorBonus(201) == 5, "floor bonus 201");
        Check(BattleRewardCalculator.ExpFloorBonus(300) == 5, "floor bonus 300");
        Check(BattleRewardCalculator.ExpFloorBonus(301) == 0, "floor bonus 301");
        Check(BattleRewardCalculator.ExpGainForFloor(10, 50) == 10, "exp floor 50");
        Check(BattleRewardCalculator.ExpGainForFloor(10, 150) == 13, "exp floor 150");
        Check(BattleRewardCalculator.ExpGainForFloor(10, 250) == 15, "exp floor 250");
        Check(BattleRewardCalculator.ExpGainForFloor(0, 150) == 0, "exp floor zero");
        Check(BattleRewardCalculator.ExpStageBonus(1) == 0, "stage bonus tutorial");
        Check(BattleRewardCalculator.ExpStageBonus(2) == 2, "stage bonus slime");
        Check(BattleRewardCalculator.ExpStageBonus(3) == 4, "stage bonus chigusa");
        Check(BattleRewardCalculator.ExpStageBonus(4) == 6, "stage bonus moa");
        Check(BattleRewardCalculator.ExpStageBonus(5) == 8, "stage bonus souga");
        Check(BattleRewardCalculator.ExpStageBonus(6) == 0, "stage bonus gallery");
        Check(BattleRewardCalculator.ExpGainForStage(10, 2) == 12, "exp stage slime");
        Check(BattleRewardCalculator.ExpGainForStage(0, 3) == 0, "exp stage zero");
        long r, g, b;
        BattleRewardCalculator.SplitRgb(CharacterAttribute.Fire, 10, out r, out g, out b);
        Check(r == 10 && g == 0 && b == 0, "split fire");
        BattleRewardCalculator.SplitRgb(CharacterAttribute.Light, 10, out r, out g, out b);
        Check(r + g + b == 10, "split light keeps total");
        Check(config.ResolveExpOrbItemId(8) == 8, "orb 8");
        Check(config.ResolveExpOrbItemId(20) == 16, "orb nearest");
        Check(ItemIds.DisplayName(ItemIds.EnmusubiOmamori) == "縁結びのお守り", "charm name");
    }

    // 確率が0でも未所持なら仲間にし、その1回で効果を切る。次の1体には続かない。
    static void TestCharmRecruit(BattleBalanceConfig config)
    {
        var rng = new FixedRandom();
        rng.DoubleValue = 1;
        var sink = new RecordingSink();
        sink.ForceRecruit = true;
        BattleUnit killer = Unit(1, true, 10, 1, 1);
        killer.Luc = 0;
        killer.Obs = 0;
        BattleUnit enemy = Unit(2, false, 10, 1, 1);
        enemy.CharacterId = 9;
        var units = new List<BattleUnit> { killer };
        BattleDefeatProcessor.Process(killer, enemy, units, config, rng, sink);
        Check(sink.Calls.Contains("recruit"), "charm recruits");
        Check(sink.Calls.Contains("charm-end"), "charm ends");
        Check(sink.ForceRecruit == false, "charm flag off");
        sink.Calls.Clear();
        BattleDefeatProcessor.Process(killer, enemy, units, config, rng, sink);
        Check(sink.Calls.Contains("recruit") == false, "charm does not chain");
    }

    // レベル上限かつ経験値満タンの味方は人数に入れず、残りで割る。
    static void TestExpShareSkipsFull(BattleBalanceConfig config)
    {
        var rng = new FixedRandom();
        rng.DoubleValue = 1;
        var sink = new RecordingSink();
        sink.BlockExpUnitId = 2;
        BattleUnit openA = Unit(1, true, 10, 2, 1);
        BattleUnit full = Unit(2, true, 10, 1, 1);
        BattleUnit openB = Unit(3, true, 10, 3, 1);
        BattleUnit enemy = Unit(4, false, 10, 1, 1);
        enemy.OpaquePixels = 10;
        enemy.Size = 8;
        enemy.Level = 1;
        var units = new List<BattleUnit> { openA, full, openB };
        BattleDefeatProcessor.Process(openA, enemy, units, config, rng, sink);
        Check(sink.ExpUnitIds.Count == 2, "full ally is not a recipient");
        Check(sink.ExpUnitIds.Contains(2) == false, "full ally gets no exp");
        Check(sink.ExpGrants.Count == 2 && sink.ExpGrants[0] == 3 && sink.ExpGrants[1] == 3, "exp split by two");

        sink.Calls.Clear();
        sink.ExpGrants.Clear();
        sink.ExpUnitIds.Clear();
        sink.BlockExpUnitId = -1;
        BattleDefeatProcessor.Process(openA, enemy, units, config, rng, sink);
        Check(sink.ExpGrants.Count == 3 && sink.ExpGrants[0] == 2, "all three still share");

        sink.ExpGrants.Clear();
        sink.ExpUnitIds.Clear();
        enemy.HpMax = 1000;
        enemy.Atk = 100;
        enemy.Def = 20;
        BattleDefeatProcessor.Process(openA, enemy, units, config, rng, sink);
        Check(sink.ExpGrants.Count == 3 && sink.ExpGrants[0] == 3, "strong enemy adds stat exp");
    }

    // 星は分配とレベル差のあと。1つで、出していた経験値の1%を切り上げて足し、さらに1足す。
    static void TestExpStars(BattleBalanceConfig config)
    {
        var rng = new FixedRandom();
        rng.DoubleValue = 1;
        var sink = new RecordingSink();
        sink.EarnedStarsCount = 1;
        BattleUnit ally = Unit(1, true, 10, 1, 1);
        BattleUnit enemy = Unit(2, false, 10, 1, 1);
        enemy.OpaquePixels = 10;
        enemy.Size = 8;
        enemy.Level = 1;
        var units = new List<BattleUnit> { ally };
        BattleDefeatProcessor.Process(ally, enemy, units, config, rng, sink);
        Check(sink.ExpGrants.Count == 1 && sink.ExpGrants[0] == 7, "one star wraps granted exp");

        sink.ExpGrants.Clear();
        sink.EarnedStarsCount = 0;
        BattleDefeatProcessor.Process(ally, enemy, units, config, rng, sink, 150);
        Check(sink.ExpGrants.Count == 1 && sink.ExpGrants[0] == 8, "floor 150 adds 3");

        sink.ExpGrants.Clear();
        sink.EarnedStarsCount = 1;
        BattleDefeatProcessor.Process(ally, enemy, units, config, rng, sink, 250);
        Check(sink.ExpGrants.Count == 1 && sink.ExpGrants[0] == 12, "floor 250 adds 5 after stars");

        sink.ExpGrants.Clear();
        sink.EarnedStarsCount = 0;
        BattleDefeatProcessor.Process(ally, enemy, units, config, rng, sink, 150, 2);
        Check(sink.ExpGrants.Count == 1 && sink.ExpGrants[0] == 10, "floor 3 and slime 2 stack");

        sink.ExpGrants.Clear();
        sink.ExpUnitIds.Clear();
        sink.EarnedStarsCount = 4;
        ally.Level = 80;
        enemy.Level = 1;
        BattleDefeatProcessor.Process(ally, enemy, units, config, rng, sink);
        Check(sink.ExpGrants.Count == 1 && sink.ExpGrants[0] == 1, "level gap still grants 1");
    }

    static void TestTurnOrder(BattleBalanceConfig config)
    {
        var units = new List<BattleUnit>
        {
            Unit(1, true, 30, 3, 1),
            Unit(2, true, 20, 1, 1),
            Unit(3, false, 10, 1, 1)
        };
        List<int> order = BattleTurnPlanner.BuildActionOrder(units, config, new FixedRandom());
        Check(order.Count == 6, "order count");
        Check(order[0] == 1 && order[1] == 2 && order[2] == 3 && order[3] == 1 && order[4] == 2 && order[5] == 1, "A B C A B A");
    }

    static void TestTargeting()
    {
        var units = new List<BattleUnit>
        {
            Unit(1, true, 10, 3, 1),
            Dead(2, false, 1),
            Unit(3, false, 10, 2, 1),
            Unit(4, false, 10, 3, 1)
        };
        BattleUnit target = BattleTargeting.Select(units, true, new FixedRandom());
        Check(target != null && target.UnitId == 3, "ally hits enemy front column 2");

        var allies = new List<BattleUnit>
        {
            Unit(10, false, 10, 1, 1),
            Unit(11, true, 10, 1, 1),
            Unit(12, true, 10, 3, 2)
        };
        BattleUnit allyTarget = BattleTargeting.Select(allies, false, new FixedRandom());
        Check(allyTarget != null && allyTarget.UnitId == 12, "enemy hits ally front column 3");
    }

    static void TestKnockout(BattleBalanceConfig config)
    {
        BattleUnit unit = Unit(1, false, 10, 1, 1);
        unit.Hp = 10;
        unit.HpMax = 40;
        unit.Lives = 2;
        KnockoutResult revived = BattleKnockout.Apply(unit, 10, config.MaxLives);
        Check(revived == KnockoutResult.Revived && unit.Hp == 40 && unit.Lives == 1 && unit.InBattle, "revive while a spare remains");

        KnockoutResult dead = BattleKnockout.Apply(unit, 40, config.MaxLives);
        Check(dead == KnockoutResult.Defeated && !unit.InBattle && unit.Hp == 0 && unit.Lives == 0, "last life falls");
    }

    static void TestWeightedAndBoss()
    {
        var entries = new List<EnemySpawnEntry>
        {
            new EnemySpawnEntry(1, 5, 1, 2),
            new EnemySpawnEntry(2, 3, 0, 2),
            new EnemySpawnEntry(3, 2, 0, 2)
        };
        var rng = new FixedRandom();
        rng.IntValue = 0;
        Check(EnemySpawner.PickWeighted(entries, null, rng).CharacterId == 1, "weight A");
        rng.IntValue = 5;
        Check(EnemySpawner.PickWeighted(entries, null, rng).CharacterId == 2, "weight B");
        rng.IntValue = 8;
        Check(EnemySpawner.PickWeighted(entries, null, rng).CharacterId == 3, "weight C");

        rng.IntValue = 1;
        Check(EnemySpawner.RollTotalCount(entries, 9, rng) == 1, "total min");

        var band = new List<EnemySpawnEntry>
        {
            new EnemySpawnEntry(6, 33, 1, 2),
            new EnemySpawnEntry(9, 1, 1, 3)
        };
        rng.DoubleValue = 0.5;
        List<EnemySpawnEntry> missed = EnemySpawner.Roll(band, 9, rng);
        Check(CountId(missed, 6) == 1 && CountId(missed, 9) == 1, "extras miss");
        rng.DoubleValue = 0.0;
        List<EnemySpawnEntry> hit = EnemySpawner.Roll(band, 9, rng);
        Check(CountId(hit, 6) == 2 && CountId(hit, 9) == 3, "extras hit");
        rng.DoubleValue = 0.02;
        List<EnemySpawnEntry> partial = EnemySpawner.Roll(band, 9, rng);
        Check(CountId(partial, 6) == 2 && CountId(partial, 9) == 1, "only weight that hits");

        StageBattleContent stage = BattleStageCatalog.Get(1);
        Check(stage.FindBoss(10) != null && stage.FindBoss(11) == null, "boss floor");
        Check(stage.FindBoss(100) != null, "floor 100 boss");
        Check(stage.GetBand(1).Entries[0].CharacterId == 1 && stage.GetBand(1).Entries[0].Level == 1, "band 1");
        Check(stage.GetBand(1).Entries[1].Level == 1, "band level per character");
        Check(stage.GetBand(1).Entries[0].Weight == 50, "band weight");
        Check(stage.FindBoss(100).Level == 10, "boss level");
        CheckGalleryLevels();
    }

    static void CheckGalleryLevels()
    {
        int[] first = { 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };
        int[] second = { 2, 2, 3, 3, 4, 4, 5, 5, 6, 6 };
        int[] late = { 10, 10, 11, 11, 12, 12, 13, 13, 14, 14 };
        int[] next = { 11, 11, 12, 12, 13, 13, 14, 14, 15, 15 };
        bool match = EnemySpawner.GalleryLevel(0) == 1;
        for (int i = 0; i < 10; i++)
        {
            if (EnemySpawner.GalleryLevel(i + 1) != first[i])
                match = false;
            if (EnemySpawner.GalleryLevel(i + 11) != second[i])
                match = false;
            if (EnemySpawner.GalleryLevel(i + 91) != late[i])
                match = false;
            if (EnemySpawner.GalleryLevel(i + 101) != next[i])
                match = false;
        }
        Check(match, "gallery levels");
        Check(EnemySpawner.GalleryCount(1) == 1 && EnemySpawner.GalleryCount(20) == 1, "gallery count 1");
        Check(EnemySpawner.GalleryCount(21) == 2 && EnemySpawner.GalleryCount(30) == 2, "gallery count 2");
        Check(EnemySpawner.GalleryCount(81) == 8 && EnemySpawner.GalleryCount(90) == 8, "gallery count 8");
        Check(EnemySpawner.GalleryCount(91) == 9 && EnemySpawner.GalleryCount(100) == 9, "gallery count 9");
        Check(EnemySpawner.GalleryCount(101) == 1 && EnemySpawner.GalleryCount(120) == 1, "gallery count repeats");
        Check(EnemySpawner.GalleryCount(191) == 9 && EnemySpawner.GalleryCount(200) == 9, "gallery count 200");
    }

    static void TestFusion()
    {
        Check(FusionBonus.NextCost(0) == 2 && FusionBonus.NextCost(3) == 5, "fusion cost");
        Check(!FusionBonus.CanFuse(2, 0) && FusionBonus.CanFuse(3, 0), "fusion keeps one");
        Check(!FusionBonus.CanFuse(5, 3), "fusion later cost");
        Check(FusionBonus.Bonus(50, 1) == 3, "fusion ceil");
        Check(FusionBonus.Bonus(100, 3) == 15, "fusion percent");
        Check(FusionBonus.Bonus(40, 0) == 0, "fusion none");
        Check(FusionBonus.Bonus(1, 2) - FusionBonus.Bonus(1, 1) >= 1, "fusion small stat steps");
        Check(FusionBonus.Bonus(0, 3) == 3, "fusion zero stat still steps");
        long huge = long.MaxValue / 2;
        long hugeBonus = FusionBonus.Bonus(huge, 37);
        Check(hugeBonus > 0 && huge <= long.MaxValue - hugeBonus, "fusion bonus fits in long");
    }

    static void TestDefeatOrder(BattleBalanceConfig config)
    {
        BattleUnit ally = Unit(1, true, 10, 3, 1);
        ally.Atk = 20;
        ally.Luc = 1;
        ally.Obs = 0;
        ally.Hp = 100;
        ally.HpMax = 100;
        BattleUnit enemy = Unit(2, false, 10, 1, 1);
        enemy.Hp = 5;
        enemy.HpMax = 5;
        enemy.Def = 0;
        enemy.OpaquePixels = 10;
        enemy.Attribute = CharacterAttribute.Fire;
        enemy.RepresentativeR = 10;
        enemy.Size = 8;
        enemy.Lives = 0;

        var sink = new RecordingSink();
        var fight = new BattleFloorFight(config, new FixedRandom(), sink);
        fight.Begin(new List<BattleUnit> { ally, enemy });
        fight.Step();
        Check(fight.Outcome == BattleOutcome.FloorCleared, "floor cleared");
        Check(sink.Calls.Count == 6, "reward count");
        Check(sink.Calls[0] == "rgb" && sink.Calls[1] == "pixel" && sink.Calls[2] == "exp" && sink.Calls[3] == "item" && sink.Calls[4] == "recruit" && sink.Calls[5] == "catalog", "reward order");
    }

    static void TestReviveCancelsAction(BattleBalanceConfig config)
    {
        BattleUnit ally = Unit(1, true, 30, 3, 1);
        ally.Atk = 10;
        ally.Hp = 100;
        ally.HpMax = 100;
        BattleUnit enemy = Unit(2, false, 10, 1, 1);
        enemy.Atk = 80;
        enemy.Hp = 5;
        enemy.HpMax = 100;
        enemy.Lives = 2;
        enemy.Def = 0;

        var fight = new BattleFloorFight(config, new FixedRandom(), new RecordingSink());
        fight.Begin(new List<BattleUnit> { ally, enemy });
        fight.Step();
        Check(enemy.Lives == 1 && enemy.Hp == 100 && enemy.InBattle, "revived before next action");
        fight.Step();
        Check(ally.Hp == 100 && enemy.Hp == 90, "revived enemy lost this turn's action");
    }

    static void TestAllyPriorityWhenBothGone(BattleBalanceConfig config)
    {
        BattleUnit ally = Unit(1, true, 10, 3, 1);
        BattleUnit enemy = Unit(2, false, 10, 1, 1);
        var fight = new BattleFloorFight(config, new FixedRandom(), new RecordingSink());
        fight.Begin(new List<BattleUnit> { ally, enemy });
        ally.InBattle = false;
        ally.Hp = 0;
        enemy.InBattle = false;
        enemy.Hp = 0;
        fight.ResolveIfSideMissing();
        Check(fight.Outcome == BattleOutcome.FloorCleared, "both gone favors allies");
    }

    static BattleUnit Unit(int id, bool ally, long spd, int x, int y)
    {
        return new BattleUnit
        {
            UnitId = id,
            IsAlly = ally,
            Spd = spd,
            X = x,
            Y = y,
            Hp = 10,
            HpMax = 10,
            Name = "U" + id.ToString(),
            InBattle = true,
            WeaknessR = -1,
            WeaknessG = -1,
            WeaknessB = -1
        };
    }

    static BattleUnit Dead(int id, bool ally, int x)
    {
        BattleUnit unit = Unit(id, ally, 10, x, 1);
        unit.Hp = 0;
        unit.InBattle = false;
        return unit;
    }

    static int CountId(List<EnemySpawnEntry> picks, uint id)
    {
        int count = 0;
        for (int i = 0; i < picks.Count; i++)
        {
            if (picks[i].CharacterId == id)
                count++;
        }
        return count;
    }

    static void Check(bool condition, string name)
    {
        if (condition)
            return;
        _failures++;
        Console.WriteLine("FAIL " + name);
    }

    static void CheckClose(double actual, double expected, string name)
    {
        Check(Math.Abs(actual - expected) < 0.0000001, name + " actual " + actual.ToString());
    }
}
