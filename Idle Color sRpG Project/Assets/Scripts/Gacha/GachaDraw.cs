using System.Collections.Generic;

public enum GachaRewardKind
{
    StillNew,
    StillDuplicate,
    Rgb,
    Pixel,
    ExpOrb,
    ConvertedMaterial
}

public sealed class GachaReward
{
    public GachaRewardKind Kind;
    public GachaCategory Category;
    public int StillId;
    public int StillCopiesAfter;
    public GachaRgbTier RgbTier;
    public GachaPixelTier PixelTier;
    public GachaOrbTier OrbTier;
    public int Amount;
    public string Label;
}

public sealed class GachaPullBatch
{
    public readonly List<GachaReward> Rewards = new List<GachaReward>();
    public int UsedFree;
    public int UsedPaid;
    public int SelectTicketsGained;
    public bool Ok;
    public string Error;
}

// 抽選本体。乱数は注入し、シード固定で検証できるようにする。
public static class GachaDraw
{
    public static GachaPullBatch Preview(int count, StillState stills, IBattleRandom random)
    {
        GachaPullBatch batch = new GachaPullBatch();
        if (count < 1)
        {
            batch.Error = "回数が不正です";
            return batch;
        }
        if (random == null)
            random = new SystemBattleRandom();
        for (int i = 0; i < count; i++)
            batch.Rewards.Add(RollOne(stills, random, null));
        batch.Ok = true;
        return batch;
    }

    public static GachaReward RollOne(StillState stills, IBattleRandom random, List<int> seenOrbSizes)
    {
        GachaCategory category = (GachaCategory)GachaConfig.PickIndex(GachaConfig.CategoryWeights, random);
        if (category == GachaCategory.Still)
            return RollStillOrFallback(stills, random, seenOrbSizes);
        return RollMaterial(category, random, seenOrbSizes, false);
    }

    // 11連の最後。カテゴリ抽選をせず、スチル確定にする。全5凸のときだけ素材へ。
    public static GachaReward RollGuaranteedStill(StillState stills, IBattleRandom random, List<int> seenOrbSizes)
    {
        GachaReward reward = RollStillOrFallback(stills, random, seenOrbSizes);
        if (reward != null && !string.IsNullOrEmpty(reward.Label))
            reward.Label = "確定・" + reward.Label;
        return reward;
    }

    static GachaReward RollStillOrFallback(StillState stills, IBattleRandom random, List<int> seenOrbSizes)
    {
        List<StillDef> fresh = new List<StillDef>();
        List<StillDef> ownedGrowable = new List<StillDef>();
        CollectStillPools(stills, fresh, ownedGrowable);

        // 全スチルが5凸のときだけ素材へ。それ以外は新規／重複を互いに振り替える。
        if (fresh.Count == 0 && ownedGrowable.Count == 0)
            return RollMaterialFallback(random, seenOrbSizes);

        bool wantNew = random.NextInt(0, GachaConfig.StillNewWeight + GachaConfig.StillDuplicateWeight) < GachaConfig.StillNewWeight;
        if (wantNew)
        {
            if (fresh.Count > 0)
                return MakeStillReward(PickStill(fresh, random), true, stills);
            return MakeStillReward(PickStill(ownedGrowable, random), false, stills);
        }
        if (ownedGrowable.Count > 0)
            return MakeStillReward(PickStill(ownedGrowable, random), false, stills);
        return MakeStillReward(PickStill(fresh, random), true, stills);
    }

    static void CollectStillPools(StillState stills, List<StillDef> fresh, List<StillDef> ownedGrowable)
    {
        StillDef[] all = StillCatalog.All;
        if (all == null)
            return;
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null)
                continue;
            int copies = stills != null ? stills.Copies(def.Id) : 0;
            if (copies <= 0)
                fresh.Add(def);
            else if (copies < StillCatalog.MaxCopies)
                ownedGrowable.Add(def);
        }
    }

    static StillDef PickStill(List<StillDef> pool, IBattleRandom random)
    {
        int sum = 0;
        for (int i = 0; i < pool.Count; i++)
            sum += pool[i].Weight;
        if (sum <= 0)
            return pool[0];
        int roll = random.NextInt(0, sum);
        int cursor = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            cursor += pool[i].Weight;
            if (roll < cursor)
                return pool[i];
        }
        return pool[pool.Count - 1];
    }

    static GachaReward MakeStillReward(StillDef def, bool isNew, StillState stills)
    {
        GachaReward reward = new GachaReward();
        reward.Category = GachaCategory.Still;
        reward.Kind = isNew ? GachaRewardKind.StillNew : GachaRewardKind.StillDuplicate;
        reward.StillId = def.Id;
        int before = stills != null ? stills.Copies(def.Id) : 0;
        reward.StillCopiesAfter = before + 1;
        if (reward.StillCopiesAfter > StillCatalog.MaxCopies)
            reward.StillCopiesAfter = StillCatalog.MaxCopies;
        reward.Label = def.Title + (isNew ? "（新規）" : "（重複 +" + reward.StillCopiesAfter.ToString() + "凸）");
        return reward;
    }

    static GachaReward RollMaterialFallback(IBattleRandom random, List<int> seenOrbSizes)
    {
        GachaCategory category = (GachaCategory)GachaConfig.PickIndex(GachaConfig.MaterialFallbackWeights, random);
        if (category == GachaCategory.Still)
            category = GachaCategory.Rgb;
        return RollMaterial(category, random, seenOrbSizes, true);
    }

    static GachaReward RollMaterial(GachaCategory category, IBattleRandom random, List<int> seenOrbSizes, bool converted)
    {
        GachaReward reward = new GachaReward();
        reward.Category = category;
        reward.Kind = converted ? GachaRewardKind.ConvertedMaterial : KindOf(category);
        if (category == GachaCategory.Rgb)
        {
            int tier = GachaConfig.PickIndex(GachaConfig.RgbTierWeights, random);
            reward.RgbTier = (GachaRgbTier)tier;
            reward.Amount = GachaConfig.RgbTapMultipliers[tier];
            reward.Label = (converted ? "素材変換・" : "") + GachaConfig.RgbTierLabel(reward.RgbTier);
            return reward;
        }
        if (category == GachaCategory.Pixel)
        {
            int tier = GachaConfig.PickIndex(GachaConfig.PixelTierWeights, random);
            reward.PixelTier = (GachaPixelTier)tier;
            reward.Amount = GachaConfig.PixelAmounts[tier];
            reward.Label = (converted ? "素材変換・" : "") + GachaConfig.PixelTierLabel(reward.PixelTier);
            return reward;
        }
        {
            int tier = GachaConfig.PickIndex(GachaConfig.OrbTierWeights, random);
            reward.OrbTier = (GachaOrbTier)tier;
            reward.Amount = GachaConfig.OrbAmounts[tier];
            int kinds = seenOrbSizes != null && seenOrbSizes.Count > 0 ? seenOrbSizes.Count : 1;
            reward.Label = (converted ? "素材変換・" : "") + GachaConfig.OrbTierLabel(reward.OrbTier)
                + "（" + kinds.ToString() + "種）";
            return reward;
        }
    }

    static GachaRewardKind KindOf(GachaCategory category)
    {
        switch (category)
        {
            case GachaCategory.Rgb: return GachaRewardKind.Rgb;
            case GachaCategory.Pixel: return GachaRewardKind.Pixel;
            default: return GachaRewardKind.ExpOrb;
        }
    }
}
