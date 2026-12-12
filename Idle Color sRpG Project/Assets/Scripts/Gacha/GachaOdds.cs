using System.Collections.Generic;
using System.Text;

// 確率表表示用。抽選と同じウェイトからパーセントを作る。
public static class GachaOdds
{
    public static string BuildTableText()
    {
        StringBuilder sb = new StringBuilder(512);
        sb.AppendLine("【カテゴリ】");
        AppendCategory(sb, GachaCategory.Still);
        AppendCategory(sb, GachaCategory.Rgb);
        AppendCategory(sb, GachaCategory.Pixel);
        AppendCategory(sb, GachaCategory.ExpOrb);
        sb.AppendLine();
        sb.AppendLine("【スチル】カテゴリ内");
        sb.Append("新規 ").Append(GachaConfig.StillNewWeight.ToString()).Append("% / 重複 ")
            .Append(GachaConfig.StillDuplicateWeight.ToString()).AppendLine("%");
        sb.AppendLine("※未取得が無いときは重複へ");
        sb.AppendLine("※5凸未満が無いときは新規へ");
        sb.AppendLine("※すべて5凸のときだけ素材へ変換");
        sb.AppendLine();
        sb.AppendLine("【RGB】カテゴリ内");
        for (int i = 0; i < GachaConfig.RgbTierWeights.Length; i++)
            sb.Append(GachaConfig.RgbTierLabel((GachaRgbTier)i)).Append(' ')
                .Append(FormatPct(GachaConfig.PercentOf(GachaConfig.RgbTierWeights, i))).AppendLine();
        sb.AppendLine();
        sb.AppendLine("【全ピクセル】カテゴリ内");
        for (int i = 0; i < GachaConfig.PixelTierWeights.Length; i++)
            sb.Append(GachaConfig.PixelTierLabel((GachaPixelTier)i)).Append(' ')
                .Append(FormatPct(GachaConfig.PercentOf(GachaConfig.PixelTierWeights, i))).AppendLine();
        sb.AppendLine();
        sb.AppendLine("【経験値玉】カテゴリ内");
        for (int i = 0; i < GachaConfig.OrbTierWeights.Length; i++)
            sb.Append(GachaConfig.OrbTierLabel((GachaOrbTier)i)).Append(' ')
                .Append(FormatPct(GachaConfig.PercentOf(GachaConfig.OrbTierWeights, i))).AppendLine();
        sb.AppendLine("※所持したことのあるサイズ各種に同数");
        sb.AppendLine();
        sb.AppendLine("【11連】");
        sb.AppendLine("チケット10枚で11回。11回目はスチル確定");
        sb.AppendLine("※すべて5凸のときだけ、確定枠も素材へ");
        sb.AppendLine();
        sb.AppendLine("【天井】");
        sb.Append(GachaConfig.PityEvery.ToString()).AppendLine("回ごとに選択チケット×1");
        sb.AppendLine("※11連は11回分カウント");
        return sb.ToString();
    }

    static void AppendCategory(StringBuilder sb, GachaCategory category)
    {
        sb.Append(GachaConfig.CategoryLabel(category)).Append(' ')
            .Append(FormatPct(GachaConfig.PercentOf(GachaConfig.CategoryWeights, (int)category)))
            .AppendLine();
    }

    static string FormatPct(float value)
    {
        return value.ToString("0.##") + "%";
    }

    // 固定シードでの出現回数。開発確認用。
    public static Dictionary<string, int> CountKinds(int pulls, int seed, StillState stills)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        if (pulls < 1)
            return counts;
        IBattleRandom random = new SystemBattleRandom(seed);
        StillState local = stills ?? new StillState();
        for (int i = 0; i < pulls; i++)
        {
            GachaReward reward = GachaDraw.RollOne(local, random, null);
            string key = reward.Kind.ToString();
            if (reward.Kind == GachaRewardKind.Rgb)
                key += ":" + reward.RgbTier.ToString();
            else if (reward.Kind == GachaRewardKind.Pixel)
                key += ":" + reward.PixelTier.ToString();
            else if (reward.Kind == GachaRewardKind.ExpOrb || reward.Kind == GachaRewardKind.ConvertedMaterial)
                key += ":" + reward.Category.ToString() + ":" + reward.Amount.ToString();
            else if (reward.StillId > 0)
                key += ":" + reward.StillId.ToString();
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
            if (reward.StillId > 0)
                local.TryAddCopy(reward.StillId);
        }
        return counts;
    }
}
