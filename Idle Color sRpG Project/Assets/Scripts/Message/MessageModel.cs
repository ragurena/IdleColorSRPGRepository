using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// メッセージの定義と、セーブする届いた順。本文はこの中に書かない。
public enum MessageLineKind
{
    Text,
    Stamp,
    Quest,
    System,
    Link
}

public enum MessageCondKind
{
    Always,
    MainCleared,
    MainClaimed,
    StageFloor,
    QuestSent,
    OfferAccepted,
    AffectionAtLeast,
    AuthoredLevelAtLeast,
    CharacterLevelAtLeast,
    CompanionsAtLeast,
    ProtagonistSpecialty,
    Gate,
    ItemHeld,
    GuideReady,
    // ヒナタとアサギの両方からメッセージクエストが1回以上届いた。
    BondOrderTipReady,
    // キャラ累計400体、または R・G・B のどれかが累計50万。
    ProductionPace,
    // ステージに出るキャラを、仲間にした種類数。
    StageCompanions
}

public enum MessagePayKind
{
    Rgb,
    Pixel,
    Owned
}

public enum MessageGiftKind
{
    Rgb,
    Pixel,
    Owned,
    Affection,
    QuestReward,
    Item,
    AllPixel
}

public sealed class MessageFace
{
    public readonly string Id;
    public readonly string Name;
    public readonly string IconFile;
    public readonly bool Listed;
    public readonly int PersonId;
    // true のトークは、吹き出しに発言者の名前を出す。
    public readonly bool Group;
    public readonly bool HasIconColor;
    public readonly Color IconColor;

    public MessageFace(string id, string name, string iconFile, bool listed, int personId)
        : this(id, name, iconFile, listed, personId, false, default(Color), personId == 0)
    {
    }

    public MessageFace(string id, string name, string iconFile, bool listed, int personId, Color iconColor)
        : this(id, name, iconFile, listed, personId, true, iconColor, personId == 0)
    {
    }

    public MessageFace(string id, string name, string iconFile, bool listed, int personId, Color iconColor, bool group)
        : this(id, name, iconFile, listed, personId, true, iconColor, group)
    {
    }

    MessageFace(string id, string name, string iconFile, bool listed, int personId, bool hasIconColor, Color iconColor, bool group)
    {
        Id = id;
        Name = name;
        IconFile = iconFile;
        Listed = listed;
        PersonId = personId;
        Group = group;
        HasIconColor = hasIconColor;
        IconColor = iconColor;
    }
}

public sealed class MessageCond
{
    public readonly MessageCondKind Kind;
    public readonly int Arg;
    public readonly int Arg2;
    public readonly long Target;
    public readonly string Key;
    public readonly uint CharacterId;

    public MessageCond(MessageCondKind kind, int arg, int arg2, long target, string key, uint characterId)
    {
        Kind = kind;
        Arg = arg;
        Arg2 = arg2;
        Target = target;
        Key = key ?? "";
        CharacterId = characterId;
    }
}

public sealed class MessageCost
{
    public readonly MessagePayKind Kind;
    public readonly long R;
    public readonly long G;
    public readonly long B;
    public readonly long Count;
    public readonly uint CharacterId;

    public MessageCost(MessagePayKind kind, long r, long g, long b, long count, uint characterId)
    {
        Kind = kind;
        R = r;
        G = g;
        B = b;
        Count = count;
        CharacterId = characterId;
    }
}

public sealed class MessageGift
{
    public readonly MessageGiftKind Kind;
    public readonly long R;
    public readonly long G;
    public readonly long B;
    public readonly long Count;
    public readonly uint CharacterId;
    public readonly string FaceId;
    public readonly QuestRewardKind Reward;
    public readonly long RewardAmount;
    public readonly int Choice;

    public MessageGift(MessageGiftKind kind, long r, long g, long b, long count, uint characterId, string faceId, QuestRewardKind reward, long rewardAmount, int choice)
    {
        Kind = kind;
        R = r;
        G = g;
        B = b;
        Count = count;
        CharacterId = characterId;
        FaceId = faceId ?? "";
        Reward = reward;
        RewardAmount = rewardAmount;
        Choice = choice;
    }
}

public sealed class MessageLine
{
    public readonly int Id;
    public readonly string SpeakerId;
    public readonly bool FromPlayer;
    public readonly MessageLineKind Kind;
    public readonly string Body;
    public readonly string QuestId;

    public MessageLine(int id, string speakerId, bool fromPlayer, MessageLineKind kind, string body, string questId)
    {
        Id = id;
        SpeakerId = speakerId ?? "";
        FromPlayer = fromPlayer;
        Kind = kind;
        Body = body ?? "";
        QuestId = questId ?? "";
    }
}

public sealed class MessageChapter
{
    public readonly MessageCond[] When;
    public readonly MessageLine[] Lines;
    // true のまとまりは、前のまとまりを待たずに届く。
    public readonly bool Independent;
    // true のまとまりは、トークを開いて見ていても届く。途中で待ちを出すため。
    public readonly bool ArriveWhileOpen;

    public MessageChapter(MessageCond[] when, MessageLine[] lines)
        : this(when, lines, false)
    {
    }

    public MessageChapter(MessageCond[] when, MessageLine[] lines, bool independent)
        : this(when, lines, independent, false)
    {
    }

    public MessageChapter(MessageCond[] when, MessageLine[] lines, bool independent, bool arriveWhileOpen)
    {
        When = when ?? new MessageCond[0];
        Lines = lines ?? new MessageLine[0];
        Independent = independent;
        ArriveWhileOpen = arriveWhileOpen;
    }
}

public sealed class MessageOffer
{
    public readonly int Id;
    public readonly MessageCond[] When;
    public readonly string Prompt;
    public readonly MessageGift[] Gifts;
    public readonly MessageLine[] Hook;
    // 受け取ったあとに出すアナウンス。空なら出さない。
    public readonly string Received;

    public MessageOffer(int id, MessageCond[] when, string prompt, MessageGift[] gifts, MessageLine[] hook)
        : this(id, when, prompt, gifts, hook, "")
    {
    }

    public MessageOffer(int id, MessageCond[] when, string prompt, MessageGift[] gifts, MessageLine[] hook, string received)
    {
        Id = id;
        When = when ?? new MessageCond[0];
        Prompt = string.IsNullOrEmpty(prompt) ? "受け取りますか？" : prompt;
        Gifts = gifts ?? new MessageGift[0];
        Hook = hook ?? new MessageLine[0];
        Received = received ?? "";
    }
}

public sealed class MessageQuest
{
    public readonly string Id;
    public readonly int PlateId;
    public readonly int SendId;
    public readonly string Title;
    public readonly MessageCond[] When;
    public readonly bool FromNow;
    public readonly string SendText;
    public readonly MessageCost[] Costs;
    public readonly MessageGift[] Reward;

    public MessageQuest(string id, int plateId, int sendId, string title, MessageCond[] when, bool fromNow, string sendText, MessageCost[] costs, MessageGift[] reward)
    {
        Id = id ?? "";
        PlateId = plateId;
        SendId = sendId;
        Title = title ?? "";
        When = when ?? new MessageCond[0];
        FromNow = fromNow;
        SendText = sendText ?? "";
        Costs = costs ?? new MessageCost[0];
        Reward = reward ?? new MessageGift[0];
    }
}

public abstract class MessageBlock
{
}

public sealed class MessageChapterBlock : MessageBlock
{
    public readonly MessageChapter Chapter;

    public MessageChapterBlock(MessageChapter chapter)
    {
        Chapter = chapter;
    }
}

public sealed class MessageOfferBlock : MessageBlock
{
    public readonly MessageOffer Offer;

    public MessageOfferBlock(MessageOffer offer)
    {
        Offer = offer;
    }
}

public sealed class MessageTalk
{
    public readonly string Id;
    public readonly MessageQuest[] Quests;
    public readonly MessageBlock[] Blocks;

    public MessageTalk(string id, MessageQuest[] quests, MessageBlock[] blocks)
    {
        Id = id ?? "";
        Quests = quests ?? new MessageQuest[0];
        Blocks = blocks ?? new MessageBlock[0];
    }

    public MessageQuest FindQuest(string questId)
    {
        for (int i = 0; i < Quests.Length; i++)
        {
            if (Quests[i] != null && Quests[i].Id == questId)
                return Quests[i];
        }
        return null;
    }

    public MessageQuest FindQuestByPlate(int plateId)
    {
        for (int i = 0; i < Quests.Length; i++)
        {
            if (Quests[i] != null && Quests[i].PlateId == plateId)
                return Quests[i];
        }
        return null;
    }

    public MessageQuest FindQuestBySend(int sendId)
    {
        for (int i = 0; i < Quests.Length; i++)
        {
            if (Quests[i] != null && Quests[i].SendId == sendId)
                return Quests[i];
        }
        return null;
    }
}

public sealed class MessageQuestState
{
    public bool Sent;
    public bool HasBaseline;
    public readonly List<long> Baselines = new List<long>();
}

// ガチャで上限を超えた素材。プレゼントの差し出しとして残す。
public sealed class GachaHoldPresent
{
    public int Id;
    public string Prompt = "";
    public MessageGift[] Gifts = new MessageGift[0];

    public MessageOffer ToOffer()
    {
        return new MessageOffer(Id, new MessageCond[0], Prompt, Gifts, new MessageLine[0], "");
    }

    public GachaHoldPresent Copy()
    {
        GachaHoldPresent copy = new GachaHoldPresent();
        copy.Id = Id;
        copy.Prompt = Prompt ?? "";
        if (Gifts == null || Gifts.Length == 0)
        {
            copy.Gifts = new MessageGift[0];
            return copy;
        }
        copy.Gifts = new MessageGift[Gifts.Length];
        for (int i = 0; i < Gifts.Length; i++)
            copy.Gifts[i] = Gifts[i];
        return copy;
    }
}

public sealed class MessageSave
{
    public readonly Dictionary<string, List<int>> Order = new Dictionary<string, List<int>>();
    public readonly Dictionary<string, int> ReadId = new Dictionary<string, int>();
    public readonly Dictionary<string, List<int>> Pending = new Dictionary<string, List<int>>();
    public readonly Dictionary<string, List<int>> Done = new Dictionary<string, List<int>>();
    public readonly Dictionary<string, MessageQuestState> Quests = new Dictionary<string, MessageQuestState>();
    // 0 は未着手。1 は見たあとに画面を閉じた。2 は、そのあと条件のクリアが起きた。
    public readonly Dictionary<string, int> Gates = new Dictionary<string, int>();
    public readonly Dictionary<string, long> Activity = new Dictionary<string, long>();
    public readonly List<GachaHoldPresent> Holds = new List<GachaHoldPresent>();
    public int NextHoldId = 200001;

    public void Clear()
    {
        Order.Clear();
        ReadId.Clear();
        Pending.Clear();
        Done.Clear();
        Quests.Clear();
        Gates.Clear();
        Activity.Clear();
        Holds.Clear();
        NextHoldId = 200001;
    }

    public MessageSave Copy()
    {
        MessageSave copy = new MessageSave();
        CopyLists(Order, copy.Order);
        foreach (KeyValuePair<string, int> pair in ReadId)
            copy.ReadId[pair.Key] = pair.Value;
        CopyLists(Pending, copy.Pending);
        CopyLists(Done, copy.Done);
        foreach (KeyValuePair<string, MessageQuestState> pair in Quests)
        {
            MessageQuestState state = new MessageQuestState();
            state.Sent = pair.Value.Sent;
            state.HasBaseline = pair.Value.HasBaseline;
            for (int i = 0; i < pair.Value.Baselines.Count; i++)
                state.Baselines.Add(pair.Value.Baselines[i]);
            copy.Quests[pair.Key] = state;
        }
        foreach (KeyValuePair<string, int> pair in Gates)
            copy.Gates[pair.Key] = pair.Value;
        foreach (KeyValuePair<string, long> pair in Activity)
            copy.Activity[pair.Key] = pair.Value;
        copy.NextHoldId = NextHoldId < 200001 ? 200001 : NextHoldId;
        for (int i = 0; i < Holds.Count; i++)
        {
            if (Holds[i] != null)
                copy.Holds.Add(Holds[i].Copy());
        }
        return copy;
    }

    public void Replace(MessageSave source)
    {
        Clear();
        if (source == null)
            return;
        CopyLists(source.Order, Order);
        foreach (KeyValuePair<string, int> pair in source.ReadId)
            ReadId[pair.Key] = pair.Value;
        CopyLists(source.Pending, Pending);
        CopyLists(source.Done, Done);
        foreach (KeyValuePair<string, MessageQuestState> pair in source.Quests)
        {
            MessageQuestState state = new MessageQuestState();
            state.Sent = pair.Value.Sent;
            state.HasBaseline = pair.Value.HasBaseline;
            for (int i = 0; i < pair.Value.Baselines.Count; i++)
                state.Baselines.Add(pair.Value.Baselines[i]);
            Quests[pair.Key] = state;
        }
        foreach (KeyValuePair<string, int> pair in source.Gates)
            Gates[pair.Key] = pair.Value;
        foreach (KeyValuePair<string, long> pair in source.Activity)
            Activity[pair.Key] = pair.Value;
        NextHoldId = source.NextHoldId < 200001 ? 200001 : source.NextHoldId;
        for (int i = 0; i < source.Holds.Count; i++)
        {
            if (source.Holds[i] != null)
                Holds.Add(source.Holds[i].Copy());
        }
    }

    public GachaHoldPresent FindHold(int id)
    {
        for (int i = 0; i < Holds.Count; i++)
        {
            if (Holds[i] != null && Holds[i].Id == id)
                return Holds[i];
        }
        return null;
    }

    public GachaHoldPresent HoldOf(int id)
    {
        GachaHoldPresent hold = FindHold(id);
        if (hold != null)
            return hold;
        hold = new GachaHoldPresent();
        hold.Id = id;
        Holds.Add(hold);
        if (id >= NextHoldId)
            NextHoldId = id + 1;
        return hold;
    }

    public void SetHoldGifts(int id, MessageGift[] gifts)
    {
        GachaHoldPresent hold = FindHold(id);
        if (hold == null)
            return;
        hold.Gifts = gifts ?? new MessageGift[0];
    }

    public List<int> OrderOf(string talkId)
    {
        return ListOf(Order, talkId);
    }

    public List<int> PendingOf(string talkId)
    {
        return ListOf(Pending, talkId);
    }

    public List<int> DoneOf(string talkId)
    {
        return ListOf(Done, talkId);
    }

    public bool Has(List<int> list, int id)
    {
        return list != null && list.Contains(id);
    }

    public int ReadOf(string talkId)
    {
        int id;
        if (ReadId.TryGetValue(talkId, out id))
            return id;
        return 0;
    }

    public MessageQuestState QuestOf(string questId)
    {
        MessageQuestState state;
        if (!Quests.TryGetValue(questId, out state))
        {
            state = new MessageQuestState();
            Quests[questId] = state;
        }
        return state;
    }

    public int GateOf(string gateId)
    {
        int value;
        if (string.IsNullOrEmpty(gateId) || !Gates.TryGetValue(gateId, out value))
            return 0;
        return value;
    }

    public void SetGate(string gateId, int value)
    {
        if (string.IsNullOrEmpty(gateId))
            return;
        Gates[gateId] = value;
    }

    public long ActivityOf(string talkId)
    {
        long value;
        if (string.IsNullOrEmpty(talkId) || !Activity.TryGetValue(talkId, out value) || value < 0)
            return 0;
        return value;
    }

    public void Touch(string talkId, long unixMs)
    {
        if (string.IsNullOrEmpty(talkId) || unixMs <= 0)
            return;
        long current;
        if (Activity.TryGetValue(talkId, out current) && current >= unixMs)
            return;
        Activity[talkId] = unixMs;
    }

    public void Write(System.IO.StreamWriter sw)
    {
        if (sw == null)
            return;
        WriteIds(sw, "MessageOrder", Order);
        foreach (KeyValuePair<string, int> pair in ReadId)
        {
            if (pair.Value == 0)
                continue;
            sw.WriteLine("MessageRead[" + pair.Key + "]," + pair.Value.ToString(CultureInfo.InvariantCulture));
        }
        WriteIds(sw, "MessageOffer", Pending);
        WriteIds(sw, "MessageOfferDone", Done);
        foreach (KeyValuePair<string, MessageQuestState> pair in Quests)
        {
            MessageQuestState state = pair.Value;
            if (state == null || (!state.Sent && !state.HasBaseline))
                continue;
            string line = "MessageQuest[" + pair.Key + "]," + (state.Sent ? "1" : "0");
            if (state.HasBaseline)
            {
                for (int i = 0; i < state.Baselines.Count; i++)
                    line += "," + state.Baselines[i].ToString(CultureInfo.InvariantCulture);
            }
            sw.WriteLine(line);
        }
        foreach (KeyValuePair<string, int> pair in Gates)
        {
            if (pair.Value <= 0 || string.IsNullOrEmpty(pair.Key))
                continue;
            sw.WriteLine("MessageGate[" + pair.Key + "]," + pair.Value.ToString(CultureInfo.InvariantCulture));
        }
        foreach (KeyValuePair<string, long> pair in Activity)
        {
            if (pair.Value <= 0 || string.IsNullOrEmpty(pair.Key))
                continue;
            sw.WriteLine("MessageActivity[" + pair.Key + "]," + pair.Value.ToString(CultureInfo.InvariantCulture));
        }
        if (Holds.Count > 0 || NextHoldId > 200001)
            sw.WriteLine("GachaHoldNext," + NextHoldId.ToString(CultureInfo.InvariantCulture));
        for (int i = 0; i < Holds.Count; i++)
        {
            GachaHoldPresent hold = Holds[i];
            if (hold == null || hold.Id <= 0)
                continue;
            sw.WriteLine("GachaHold," + hold.Id.ToString(CultureInfo.InvariantCulture) + "," + SafeHoldText(hold.Prompt));
            if (hold.Gifts == null)
                continue;
            for (int g = 0; g < hold.Gifts.Length; g++)
                WriteHoldGift(sw, hold.Id, hold.Gifts[g]);
        }
    }

    static string SafeHoldText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        return text.Replace(",", "，").Replace("\r", "").Replace("\n", "");
    }

    static void WriteHoldGift(System.IO.StreamWriter sw, int holdId, MessageGift gift)
    {
        if (sw == null || gift == null)
            return;
        string line = "GachaHoldGift," + holdId.ToString(CultureInfo.InvariantCulture) + "," + gift.Kind.ToString();
        if (gift.Kind == MessageGiftKind.Rgb)
            line += "," + gift.R.ToString(CultureInfo.InvariantCulture) + "," + gift.G.ToString(CultureInfo.InvariantCulture) + "," + gift.B.ToString(CultureInfo.InvariantCulture);
        else if (gift.Kind == MessageGiftKind.Pixel)
            line += "," + gift.R.ToString(CultureInfo.InvariantCulture) + "," + gift.G.ToString(CultureInfo.InvariantCulture) + "," + gift.B.ToString(CultureInfo.InvariantCulture) + "," + gift.Count.ToString(CultureInfo.InvariantCulture);
        else if (gift.Kind == MessageGiftKind.AllPixel)
            line += "," + gift.Count.ToString(CultureInfo.InvariantCulture);
        else if (gift.Kind == MessageGiftKind.Item)
            line += "," + gift.Choice.ToString(CultureInfo.InvariantCulture) + "," + gift.Count.ToString(CultureInfo.InvariantCulture);
        else
            return;
        sw.WriteLine(line);
    }

    public bool TryRead(string[] values)
    {
        if (values == null || values.Length < 1 || string.IsNullOrEmpty(values[0]))
            return false;
        string key = values[0];
        if (TryIds("MessageOrder[", key, values, Order))
            return true;
        if (TryIds("MessageOffer[", key, values, Pending))
            return true;
        if (TryIds("MessageOfferDone[", key, values, Done))
            return true;
        if (key.StartsWith("MessageRead[", StringComparison.Ordinal) && key.EndsWith("]"))
        {
            string talkId = Inside(key, "MessageRead[");
            if (values.Length < 2)
                return true;
            int id;
            if (int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
                ReadId[talkId] = id;
            return true;
        }
        if (key.StartsWith("MessageQuest[", StringComparison.Ordinal) && key.EndsWith("]"))
        {
            string questId = Inside(key, "MessageQuest[");
            MessageQuestState state = QuestOf(questId);
            state.Sent = false;
            state.HasBaseline = false;
            state.Baselines.Clear();
            if (values.Length >= 2)
                state.Sent = values[1] == "1";
            if (values.Length > 2)
            {
                state.HasBaseline = true;
                for (int i = 2; i < values.Length; i++)
                {
                    long number;
                    if (!long.TryParse(values[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                        number = 0;
                    state.Baselines.Add(number);
                }
            }
            return true;
        }
        if (key.StartsWith("MessageGate[", StringComparison.Ordinal) && key.EndsWith("]"))
        {
            string gateId = Inside(key, "MessageGate[");
            if (values.Length < 2)
                return true;
            int value;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value < 1)
                value = 0;
            if (value > 0)
                Gates[gateId] = value;
            return true;
        }
        if (key.StartsWith("MessageActivity[", StringComparison.Ordinal) && key.EndsWith("]"))
        {
            string talkId = Inside(key, "MessageActivity[");
            if (values.Length < 2)
                return true;
            long unixMs;
            if (!long.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out unixMs) || unixMs < 1)
                return true;
            Activity[talkId] = unixMs;
            return true;
        }
        if (key == "GachaHoldNext")
        {
            int next;
            if (values.Length >= 2 && int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out next) && next > NextHoldId)
                NextHoldId = next;
            return true;
        }
        if (key == "GachaHold")
        {
            if (values.Length < 2)
                return true;
            int id;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
                return true;
            GachaHoldPresent hold = HoldOf(id);
            string prompt = "";
            for (int i = 2; i < values.Length; i++)
            {
                if (prompt.Length > 0)
                    prompt += ",";
                prompt += values[i];
            }
            hold.Prompt = prompt;
            return true;
        }
        if (key == "GachaHoldGift")
        {
            ReadHoldGift(values);
            return true;
        }
        return false;
    }

    void ReadHoldGift(string[] values)
    {
        if (values == null || values.Length < 4)
            return;
        int id;
        if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            return;
        MessageGiftKind kind;
        if (!Enum.TryParse(values[2], out kind))
            return;
        MessageGift gift = null;
        if (kind == MessageGiftKind.Rgb && values.Length >= 6)
        {
            long r;
            long g;
            long b;
            long.TryParse(values[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out r);
            long.TryParse(values[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out g);
            long.TryParse(values[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
            gift = new MessageGift(MessageGiftKind.Rgb, r, g, b, 0, 0, "", QuestRewardKind.RgbAll, 0, 0);
        }
        else if (kind == MessageGiftKind.Pixel && values.Length >= 7)
        {
            long r;
            long g;
            long b;
            long count;
            long.TryParse(values[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out r);
            long.TryParse(values[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out g);
            long.TryParse(values[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
            long.TryParse(values[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            gift = new MessageGift(MessageGiftKind.Pixel, r, g, b, count, 0, "", QuestRewardKind.RgbAll, 0, 0);
        }
        else if (kind == MessageGiftKind.AllPixel && values.Length >= 4)
        {
            long count;
            long.TryParse(values[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            gift = new MessageGift(MessageGiftKind.AllPixel, 0, 0, 0, count, 0, "", QuestRewardKind.RgbAll, 0, 0);
        }
        else if (kind == MessageGiftKind.Item && values.Length >= 5)
        {
            int itemId;
            long count;
            int.TryParse(values[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out itemId);
            long.TryParse(values[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
            gift = new MessageGift(MessageGiftKind.Item, 0, 0, 0, count, 0, "", QuestRewardKind.RgbAll, 0, itemId);
        }
        if (gift == null)
            return;
        GachaHoldPresent hold = HoldOf(id);
        MessageGift[] current = hold.Gifts ?? new MessageGift[0];
        MessageGift[] next = new MessageGift[current.Length + 1];
        for (int i = 0; i < current.Length; i++)
            next[i] = current[i];
        next[current.Length] = gift;
        hold.Gifts = next;
    }

    static void WriteIds(System.IO.StreamWriter sw, string name, Dictionary<string, List<int>> source)
    {
        foreach (KeyValuePair<string, List<int>> pair in source)
        {
            if (pair.Value == null || pair.Value.Count == 0)
                continue;
            string line = name + "[" + pair.Key + "]";
            for (int i = 0; i < pair.Value.Count; i++)
                line += "," + pair.Value[i].ToString(CultureInfo.InvariantCulture);
            sw.WriteLine(line);
        }
    }

    static bool TryIds(string prefix, string key, string[] values, Dictionary<string, List<int>> dest)
    {
        if (!key.StartsWith(prefix, StringComparison.Ordinal) || !key.EndsWith("]"))
            return false;
        string id = Inside(key, prefix);
        List<int> list = new List<int>();
        for (int i = 1; i < values.Length; i++)
        {
            int number;
            if (!int.TryParse(values[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                continue;
            if (!list.Contains(number))
                list.Add(number);
        }
        dest[id] = list;
        return true;
    }

    static string Inside(string key, string prefix)
    {
        return key.Substring(prefix.Length, key.Length - prefix.Length - 1);
    }

    static List<int> ListOf(Dictionary<string, List<int>> source, string id)
    {
        List<int> list;
        if (string.IsNullOrEmpty(id) || !source.TryGetValue(id, out list) || list == null)
        {
            list = new List<int>();
            if (!string.IsNullOrEmpty(id))
                source[id] = list;
        }
        return list;
    }

    static void CopyLists(Dictionary<string, List<int>> source, Dictionary<string, List<int>> dest)
    {
        foreach (KeyValuePair<string, List<int>> pair in source)
        {
            List<int> copy = new List<int>();
            if (pair.Value != null)
            {
                for (int i = 0; i < pair.Value.Count; i++)
                    copy.Add(pair.Value[i]);
            }
            dest[pair.Key] = copy;
        }
    }
}

public struct MessageStockSnap
{
    public uint Id;
    public OwnedStock Stock;
    public ulong OwnedMax;
}

public struct MessagePixelSnap
{
    public int R;
    public int G;
    public int B;
    public ulong Count;
}

public struct MessageItemSnap
{
    public int Id;
    public int Count;
}

// 送信か受け取りの直前の所持。失敗したときにここへ戻す。
public sealed class MessageMoment
{
    public ulong R;
    public ulong G;
    public ulong B;
    public ulong TapR;
    public ulong TapG;
    public ulong TapB;
    public ulong TapBoostPermille = 1000;
    public int PixelSlots;
    public int CharacterSlots;
    public int ImportCap;
    public int ImportCapHalf;
    public bool FusionUnlocked;
    public int FusionEfficiency;
    public int[] Affection = new int[0];
    public MessageStockSnap[] Stocks = new MessageStockSnap[0];
    public MessagePixelSnap[] Pixels = new MessagePixelSnap[0];
    public MessageItemSnap[] Items = new MessageItemSnap[0];
    public MessageSave Messages;
}
