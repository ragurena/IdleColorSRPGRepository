using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

public sealed class DailyQuestEntry
{
    public int TemplateId;
    public DailyQuestMetric Metric;
    public string Title = "";
    public long Target = 1;
    public ulong Baseline;
    public bool Cleared;
}

public sealed class DailyQuestSlot
{
    public readonly DailyQuestEntry[] Quests = new DailyQuestEntry[DailyQuestCatalog.QuestsPerSlot];
    public bool RewardClaimed;

    public DailyQuestSlot()
    {
        for (int i = 0; i < Quests.Length; i++)
            Quests[i] = new DailyQuestEntry();
    }

    public void Reset()
    {
        RewardClaimed = false;
        for (int i = 0; i < Quests.Length; i++)
        {
            Quests[i].TemplateId = 0;
            Quests[i].Metric = DailyQuestMetric.CharacterCompletions;
            Quests[i].Title = "";
            Quests[i].Target = 1;
            Quests[i].Baseline = 0;
            Quests[i].Cleared = false;
        }
    }
}

// RGBクエストとピクセルクエスト。日付キーは ShopState と同じローカル yyyy-MM-dd。
public sealed class DailyQuestState
{
    public string QuestDate = "";
    public string MaxSeenDate = "";
    public readonly DailyQuestSlot[] Slots = new DailyQuestSlot[DailyQuestCatalog.SlotCount];

    public DailyQuestState()
    {
        for (int i = 0; i < Slots.Length; i++)
            Slots[i] = new DailyQuestSlot();
    }

    public void Clear()
    {
        QuestDate = "";
        MaxSeenDate = "";
        for (int i = 0; i < Slots.Length; i++)
            Slots[i].Reset();
    }

    public static string Today()
    {
        return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // 起動・画面表示時。日付が進んだら再生成。時計戻しでは再生成しない。
    public bool EnsureToday(Func<DailyQuestMetric, ulong> metricValue, IBattleRandom random)
    {
        string today = Today();
        if (string.IsNullOrEmpty(MaxSeenDate) || string.CompareOrdinal(today, MaxSeenDate) > 0)
            MaxSeenDate = today;

        if (QuestDate == today && HasGeneratedQuests())
            return false;

        // 端末時刻を過去へ戻したときは、報酬の取り直しを防ぐため現状維持。
        if (!string.IsNullOrEmpty(QuestDate)
            && string.CompareOrdinal(today, QuestDate) < 0
            && string.CompareOrdinal(today, MaxSeenDate) < 0)
            return false;

        Regenerate(today, metricValue, random);
        return true;
    }

    public bool HasGeneratedQuests()
    {
        for (int s = 0; s < Slots.Length; s++)
        {
            DailyQuestSlot slot = Slots[s];
            if (slot == null || slot.Quests == null || slot.Quests[0] == null)
                return false;
            if (slot.Quests[0].TemplateId == 0)
                return false;
        }
        return true;
    }

    public void Regenerate(string date, Func<DailyQuestMetric, ulong> metricValue, IBattleRandom random)
    {
        QuestDate = date ?? Today();
        if (random == null)
            random = new SystemBattleRandom();
        for (int s = 0; s < Slots.Length; s++)
            FillSlot(Slots[s], DailyQuestCatalog.Pool(s), metricValue, random);
    }

    static void FillSlot(DailyQuestSlot slot, DailyQuestTemplate[] pool, Func<DailyQuestMetric, ulong> metricValue, IBattleRandom random)
    {
        slot.Reset();
        if (pool == null || pool.Length == 0)
            return;
        List<int> indices = new List<int>(pool.Length);
        for (int i = 0; i < pool.Length; i++)
            indices.Add(i);
        for (int i = 0; i < DailyQuestCatalog.QuestsPerSlot; i++)
        {
            if (indices.Count == 0)
                break;
            int pick = random.NextInt(0, indices.Count);
            int index = indices[pick];
            indices.RemoveAt(pick);
            DailyQuestTemplate template = pool[index];
            DailyQuestEntry entry = slot.Quests[i];
            entry.TemplateId = template.Id;
            entry.Metric = template.Metric;
            entry.Title = template.Title;
            entry.Target = template.Target;
            entry.Baseline = metricValue != null ? metricValue(template.Metric) : 0UL;
            entry.Cleared = false;
        }
    }

    public void RefreshClears(Func<DailyQuestMetric, ulong> metricValue)
    {
        for (int s = 0; s < Slots.Length; s++)
        {
            DailyQuestSlot slot = Slots[s];
            if (slot == null)
                continue;
            for (int i = 0; i < slot.Quests.Length; i++)
            {
                DailyQuestEntry entry = slot.Quests[i];
                if (entry == null || entry.TemplateId == 0 || entry.Cleared)
                    continue;
                if (Progress(entry, metricValue) >= entry.Target)
                    entry.Cleared = true;
            }
        }
    }

    public static long Progress(DailyQuestEntry entry, Func<DailyQuestMetric, ulong> metricValue)
    {
        if (entry == null || metricValue == null)
            return 0;
        ulong now = metricValue(entry.Metric);
        if (now <= entry.Baseline)
            return 0;
        ulong delta = now - entry.Baseline;
        if (delta > (ulong)long.MaxValue)
            return long.MaxValue;
        return (long)delta;
    }

    public bool SlotAllCleared(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= Slots.Length)
            return false;
        DailyQuestSlot slot = Slots[slotIndex];
        if (slot == null)
            return false;
        for (int i = 0; i < slot.Quests.Length; i++)
        {
            DailyQuestEntry entry = slot.Quests[i];
            if (entry == null || entry.TemplateId == 0 || !entry.Cleared)
                return false;
        }
        return true;
    }

    public bool CanClaimSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= Slots.Length)
            return false;
        DailyQuestSlot slot = Slots[slotIndex];
        return slot != null && !slot.RewardClaimed && SlotAllCleared(slotIndex);
    }

    public bool TryClaimSlot(int slotIndex)
    {
        if (!CanClaimSlot(slotIndex))
            return false;
        Slots[slotIndex].RewardClaimed = true;
        return true;
    }

    public int ClaimableCount()
    {
        int n = 0;
        for (int i = 0; i < Slots.Length; i++)
        {
            if (CanClaimSlot(i))
                n++;
        }
        return n;
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        sw.WriteLine("DailyQuestDate," + (QuestDate ?? ""));
        sw.WriteLine("DailyQuestMaxSeenDate," + (MaxSeenDate ?? ""));
        for (int s = 0; s < Slots.Length; s++)
        {
            DailyQuestSlot slot = Spots(s);
            sw.WriteLine("DailyQuestSlot[" + s.ToString(CultureInfo.InvariantCulture) + "].Claimed,"
                + (slot.RewardClaimed ? "1" : "0"));
            for (int i = 0; i < slot.Quests.Length; i++)
            {
                DailyQuestEntry entry = slot.Quests[i];
                string prefix = "DailyQuestSlot[" + s.ToString(CultureInfo.InvariantCulture) + "].Q["
                    + i.ToString(CultureInfo.InvariantCulture) + "]";
                sw.WriteLine(prefix + ".TemplateId," + entry.TemplateId.ToString(CultureInfo.InvariantCulture));
                sw.WriteLine(prefix + ".Metric," + ((int)entry.Metric).ToString(CultureInfo.InvariantCulture));
                sw.WriteLine(prefix + ".Target," + entry.Target.ToString(CultureInfo.InvariantCulture));
                sw.WriteLine(prefix + ".Baseline," + entry.Baseline.ToString(CultureInfo.InvariantCulture));
                sw.WriteLine(prefix + ".Cleared," + (entry.Cleared ? "1" : "0"));
            }
        }
    }

    public void RestoreTitlesFromTemplates()
    {
        for (int s = 0; s < Slots.Length; s++)
        {
            DailyQuestSlot slot = Slots[s];
            if (slot == null)
                continue;
            DailyQuestTemplate[] pool = DailyQuestCatalog.Pool(s);
            for (int i = 0; i < slot.Quests.Length; i++)
            {
                DailyQuestEntry entry = slot.Quests[i];
                if (entry == null || entry.TemplateId == 0)
                    continue;
                DailyQuestTemplate template = FindTemplate(pool, entry.TemplateId);
                if (template == null)
                    continue;
                entry.Title = template.Title;
                entry.Metric = template.Metric;
                entry.Target = template.Target;
            }
        }
    }

    static DailyQuestTemplate FindTemplate(DailyQuestTemplate[] pool, int id)
    {
        if (pool == null)
            return null;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null && pool[i].Id == id)
                return pool[i];
        }
        return null;
    }

    DailyQuestSlot Spots(int s)
    {
        if (Slots[s] == null)
            Slots[s] = new DailyQuestSlot();
        return Slots[s];
    }

    public bool TryRead(string key, string value)
    {
        if (key == "DailyQuestDate")
        {
            QuestDate = value ?? "";
            return true;
        }
        if (key == "DailyQuestMaxSeenDate")
        {
            MaxSeenDate = value ?? "";
            return true;
        }
        if (string.IsNullOrEmpty(key) || !key.StartsWith("DailyQuestSlot[", StringComparison.Ordinal))
            return false;

        int slotClose = key.IndexOf(']');
        if (slotClose <= "DailyQuestSlot[".Length)
            return true;
        int slot;
        if (!int.TryParse(key.Substring("DailyQuestSlot[".Length, slotClose - "DailyQuestSlot[".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out slot))
            return true;
        if (slot < 0 || slot >= Slots.Length)
            return true;
        DailyQuestSlot state = Spots(slot);
        string rest = key.Substring(slotClose + 1);
        if (rest == ".Claimed")
        {
            state.RewardClaimed = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            return true;
        }
        if (!rest.StartsWith(".Q[", StringComparison.Ordinal))
            return true;
        int qClose = rest.IndexOf(']');
        if (qClose <= 3)
            return true;
        int q;
        if (!int.TryParse(rest.Substring(3, qClose - 3), NumberStyles.Integer, CultureInfo.InvariantCulture, out q))
            return true;
        if (q < 0 || q >= state.Quests.Length)
            return true;
        DailyQuestEntry entry = state.Quests[q];
        string field = rest.Substring(qClose + 1);
        if (field == ".TemplateId")
        {
            int id;
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
            entry.TemplateId = id;
            return true;
        }
        if (field == ".Metric")
        {
            int metric;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out metric))
                entry.Metric = (DailyQuestMetric)metric;
            return true;
        }
        if (field == ".Title")
            return true;
        if (field == ".Target")
        {
            long target;
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out target) && target > 0)
                entry.Target = target;
            return true;
        }
        if (field == ".Baseline")
        {
            ulong baseline;
            if (ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out baseline))
                entry.Baseline = baseline;
            return true;
        }
        if (field == ".Cleared")
        {
            entry.Cleared = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            return true;
        }
        return true;
    }
}
