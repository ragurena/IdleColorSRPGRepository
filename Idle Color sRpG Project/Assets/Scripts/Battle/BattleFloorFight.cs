using System.Collections.Generic;

public enum BattleOutcome
{
    InProgress,
    FloorCleared,
    AlliesDefeated
}

public interface IBattleRewardSink
{
    void GrantRgb(BattleUnit source, CharacterAttribute attribute, long amount);
    void GrantPixels(int r, int g, int b, long count);
    void GrantExp(BattleUnit ally, long exp);
    // レベル上限で経験値が満タンの味方は false。割り振り人数から外す。
    bool CanReceiveExp(BattleUnit ally);
    void GrantItem(int itemId, int count);
    bool AllowsRecruit();
    bool UsesRecruitPity();
    void Recruit(uint characterId);
    void NoteDefeated(uint characterId, int size);
    void NoteAllyFainted(uint characterId);
    bool IsGuaranteedRecruit(int size);
    // 縁結びのお守りが有効で、倒した敵をまだ所持していないとき true。
    bool ForcesUnownedRecruit(uint characterId);
    // 獲得した星。消費では減らさない。倒した敵の経験値を、今までの計算の外側で増やす。
    int EarnedStars();
    // その1体を仲間にしたら効果を切る。次のお守りは、プレイヤーが使うまで消費しない。
    void EndForcedRecruit();
}

public struct BattleAttackResult
{
    public bool Acted;
    public string Log;
    public BattleOutcome Outcome;
    public BattleUnit Actor;
    public BattleUnit Target;
    // その一撃で実際に減ったHP。超過分は含めない。
    public long Damage;
}

public sealed class BattleFloorFight
{
    public List<BattleUnit> Units = new List<BattleUnit>();
    public BattleOutcome Outcome = BattleOutcome.InProgress;

    readonly BattleBalanceConfig _config;
    readonly IBattleRandom _rng;
    readonly IBattleRewardSink _sink;
    readonly int _floor;
    readonly int _stageIndex;
    List<int> _queue = new List<int>();
    int _queueIndex;
    bool _turnActive;

    public BattleFloorFight(BattleBalanceConfig config, IBattleRandom rng, IBattleRewardSink sink, int floor = 1, int stageIndex = 1)
    {
        _config = config;
        _rng = rng;
        _sink = sink;
        _floor = floor;
        _stageIndex = stageIndex;
    }

    public void Begin(List<BattleUnit> units)
    {
        Units = units ?? new List<BattleUnit>();
        Outcome = BattleOutcome.InProgress;
        _queue = new List<int>();
        _queueIndex = 0;
        _turnActive = false;
        ResolveIfSideMissing();
    }

    public BattleAttackResult Step()
    {
        var result = new BattleAttackResult();
        result.Outcome = Outcome;
        if (Outcome != BattleOutcome.InProgress)
            return result;

        for (int guard = 0; guard < 256; guard++)
        {
            if (ResolveIfSideMissing())
            {
                result.Outcome = Outcome;
                return result;
            }

            if (!_turnActive)
            {
                BeginTurn();
                if (ResolveIfSideMissing())
                {
                    result.Outcome = Outcome;
                    return result;
                }
            }

            if (_queueIndex >= _queue.Count)
            {
                _turnActive = false;
                continue;
            }

            int unitId = _queue[_queueIndex];
            _queueIndex++;
            BattleUnit actor = Find(unitId);
            if (actor == null || !actor.IsLiving())
                continue;

            result = Attack(actor);
            result.Outcome = Outcome;
            return result;
        }

        result.Outcome = Outcome;
        return result;
    }

    void BeginTurn()
    {
        var living = new List<BattleUnit>();
        for (int i = 0; i < Units.Count; i++)
        {
            if (Units[i].IsLiving())
                living.Add(Units[i]);
        }
        _queue = BattleTurnPlanner.BuildActionOrder(living, _config, _rng);
        _queueIndex = 0;
        _turnActive = true;
    }

    BattleAttackResult Attack(BattleUnit actor)
    {
        var result = new BattleAttackResult();
        result.Acted = true;
        result.Actor = actor;
        BattleUnit target = BattleTargeting.Select(Units, actor.IsAlly, _rng);
        result.Target = target;
        if (target == null)
        {
            ResolveIfSideMissing();
            result.Log = BattleLogFormat.Name(actor) + " は対象がいない";
            result.Outcome = Outcome;
            return result;
        }

        bool colorWeakness = BattleDamageCalculator.IsWeaknessHit(
            actor.RepresentativeR, actor.RepresentativeG, actor.RepresentativeB,
            target.WeaknessR, target.WeaknessG, target.WeaknessB);
        bool typeWeakness = AttributeWeakness.IsHit(actor.Attribute, target.WeaknessAttribute);
        long attack = BattleDamageCalculator.AttackForWeakness(actor.Atk, colorWeakness, typeWeakness, _config);
        long damage = BattleDamageCalculator.Calculate(attack, target.Def, _config);
        long hpBefore = target.Hp;
        KnockoutResult knockout = BattleKnockout.Apply(target, damage, _config.MaxLives);
        long lost = damage > hpBefore ? hpBefore : damage;
        if (lost < 0)
            lost = 0;
        result.Damage = lost;
        if (knockout != KnockoutResult.Alive)
            CancelRemainingActions(target.UnitId);

        if (knockout == KnockoutResult.Defeated && actor.IsAlly && !target.IsAlly)
            BattleDefeatProcessor.Process(actor, target, Units, _config, _rng, _sink, _floor, _stageIndex);
        if (target.IsAlly && knockout != KnockoutResult.Alive && _sink != null)
            _sink.NoteAllyFainted(target.CharacterId);

        ResolveIfSideMissing();

        string weaknessMark = "";
        if (colorWeakness && typeWeakness)
            weaknessMark = " 弱点";
        else if (colorWeakness)
            weaknessMark = " 弱点";
        else if (typeWeakness)
            weaknessMark = " タイプ";
        if (knockout == KnockoutResult.Revived)
            result.Log = BattleLogFormat.Attack(actor, target, " に " + damage + weaknessMark + " 。所持で復活");
        else if (knockout == KnockoutResult.Defeated)
            result.Log = BattleLogFormat.Attack(actor, target, " に " + damage + weaknessMark + " 。戦闘不能");
        else
            result.Log = BattleLogFormat.Attack(actor, target, " に " + damage + weaknessMark + " （HP " + target.Hp + "）");
        result.Outcome = Outcome;
        return result;
    }

    public bool ResolveIfSideMissing()
    {
        if (Outcome != BattleOutcome.InProgress)
            return true;

        bool anyAlly = false;
        bool anyEnemy = false;
        for (int i = 0; i < Units.Count; i++)
        {
            if (!Units[i].IsLiving())
                continue;
            if (Units[i].IsAlly)
                anyAlly = true;
            else
                anyEnemy = true;
        }

        if (!anyEnemy)
        {
            Outcome = BattleOutcome.FloorCleared;
            _queue.Clear();
            _queueIndex = 0;
            return true;
        }
        if (!anyAlly)
        {
            Outcome = BattleOutcome.AlliesDefeated;
            _queue.Clear();
            _queueIndex = 0;
            return true;
        }
        return false;
    }

    void CancelRemainingActions(int unitId)
    {
        for (int i = _queue.Count - 1; i >= _queueIndex; i--)
        {
            if (_queue[i] == unitId)
                _queue.RemoveAt(i);
        }
    }

    BattleUnit Find(int unitId)
    {
        for (int i = 0; i < Units.Count; i++)
        {
            if (Units[i].UnitId == unitId)
                return Units[i];
        }
        return null;
    }
}

public static class BattleDefeatProcessor
{
    public static void Process(BattleUnit killer, BattleUnit enemy, IReadOnlyList<BattleUnit> units, BattleBalanceConfig config, IBattleRandom rng, IBattleRewardSink sink, int floor = 1, int stageIndex = 1)
    {
        if (killer == null || enemy == null || sink == null)
            return;

        long attributeValue = AttributeColorValue.GetAttributeColorValue(
            enemy.Attribute, enemy.RepresentativeR, enemy.RepresentativeG, enemy.RepresentativeB);
        long rgb = BattleRewardCalculator.RgbGain(killer.Obs, enemy.OpaquePixels, attributeValue, enemy.Level, config);
        sink.GrantRgb(enemy, enemy.Attribute, rgb);

        long pixels = killer.Luc;
        if (pixels < 0)
            pixels = 0;
        if (pixels > 0)
            sink.GrantPixels(enemy.RepresentativeR, enemy.RepresentativeG, enemy.RepresentativeB, pixels);

        long exp = BattleRewardCalculator.ExpGain(enemy.OpaquePixels, attributeValue, config);
        exp = BattleRewardCalculator.ExpGainForSize(exp, enemy.Size);
        exp = BattleRewardCalculator.ExpGainForLevel(exp, enemy.Level);
        exp = BattleRewardCalculator.ExpGainForFusion(exp, enemy.FusionCount);
        exp = BattleRewardCalculator.ExpReward(exp);
        exp = BattleRewardCalculator.ExpGainForStats(exp, enemy.HpMax, enemy.Atk, enemy.Def);
        int recipients = 0;
        if (units != null)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (ReceivesExpShare(units[i], sink))
                    recipients++;
            }
        }
        long share = BattleRewardCalculator.ExpShare(exp, recipients);
        int stars = sink.EarnedStars();
        if (units != null && share > 0)
        {
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit ally = units[i];
                if (!ReceivesExpShare(ally, sink))
                    continue;
                long personal = BattleRewardCalculator.ExpGainForOpponent(share, enemy.Level, enemy.Size, ally.Level, ally.Size);
                personal = BattleRewardCalculator.ExpGainForStars(personal, stars);
                personal = BattleRewardCalculator.ExpGainForFloor(personal, floor);
                personal = BattleRewardCalculator.ExpGainForStage(personal, stageIndex);
                // レベル差で0になっても、まだ成長できる味方は1もらう。上限で満タンの味方はここまで来ない。
                if (personal < 1)
                    personal = 1;
                sink.GrantExp(ally, personal);
            }
        }

        double orbProbability = BattleRewardCalculator.ExpOrbDropProbability(killer.Luc, config);
        if (rng.NextDouble() < orbProbability)
            sink.GrantItem(config.ResolveExpOrbItemId(enemy.Size), 1);

        if (sink.AllowsRecruit())
        {
            bool forced = sink.ForcesUnownedRecruit(enemy.CharacterId);
            double recruitProbability = BattleRewardCalculator.RecruitProbability(killer.Luc, killer.Obs, config);
            bool pity = sink.UsesRecruitPity() && sink.IsGuaranteedRecruit(enemy.Size);
            if (forced || pity || (rng != null && rng.NextDouble() < recruitProbability))
                sink.Recruit(enemy.CharacterId);
            if (forced)
                sink.EndForcedRecruit();
        }

        sink.NoteDefeated(enemy.CharacterId, enemy.Size);
    }

    // 生き残っていて、まだ経験値を受け取れる味方だけを割り振る。
    static bool ReceivesExpShare(BattleUnit ally, IBattleRewardSink sink)
    {
        return ally != null && ally.IsAlly && ally.IsLiving() && sink.CanReceiveExp(ally);
    }
}
