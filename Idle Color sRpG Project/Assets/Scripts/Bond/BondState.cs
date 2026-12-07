using System.Collections.Generic;
using System.Globalization;
using System.IO;

// 人ごとの依頼枠。ストーリーの MessageOrder には入れない。
// 空、未回答、受けた依頼、こちらのお願い。未回答には期限を付けない。
public sealed class BondSlot
{
    public int State;
    public long Serial;
    public int TemplateId;
    public int Kind;
    public int Pool;
    public long R;
    public long G;
    public long B;
    public long Count;
    public uint CharacterId;
    public long AcceptUnixMs;
    public long DueUnixMs;
    public int Minutes;
    public int Success = -1;
    public int Chance;
    public int AffectionGain;
    public int Granted;
    public int Level;
}

public sealed class BondNote
{
    public long Serial;
    public int Phase;
    public int Kind;
    public long R;
    public long G;
    public long B;
    public long Count;
    public uint CharacterId;
    public int Affection;
    public int Seen;
    public int Level;
}

public sealed class BondState
{
    public long NextDrawUnixMs;
    public long LastSeenUnixMs;
    public long Serial;

    readonly Dictionary<string, BondSlot> _slots = new Dictionary<string, BondSlot>();
    readonly Dictionary<string, BondSlot> _held = new Dictionary<string, BondSlot>();
    readonly Dictionary<string, List<BondNote>> _notes = new Dictionary<string, List<BondNote>>();
    readonly Dictionary<string, long> _fresh = new Dictionary<string, long>();
    readonly List<uint> _ids = new List<uint>();
    readonly List<string> _ready = new List<string>();
    readonly List<int> _templates = new List<int>();
    readonly List<int> _colors = new List<int>();
    readonly List<int> _channels = new List<int>();

    public void Clear()
    {
        NextDrawUnixMs = 0;
        LastSeenUnixMs = 0;
        Serial = 0;
        _slots.Clear();
        _held.Clear();
        _notes.Clear();
        _fresh.Clear();
    }

    public bool ShowsTalk(string talkId)
    {
        if (!BondBalance.IsTalk(talkId))
            return false;
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return true;
        List<BondNote> notes;
        return _notes.TryGetValue(talkId, out notes) && notes != null && notes.Count > 0;
    }

    // その人からメッセージクエストが1回以上届いたか。届いたあと断った・納品した・期限切れも含む。
    public bool HasIncomingQuest(string talkId)
    {
        if (!BondBalance.IsTalk(talkId))
            return false;
        BondSlot slot = SlotOf(talkId);
        if (slot != null && (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateIncoming))
            return true;
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null)
            return false;
        for (int i = 0; i < notes.Count; i++)
        {
            BondNote note = notes[i];
            if (note == null)
                continue;
            if (note.Phase == BondBalance.PhaseDeclined
                || note.Phase == BondBalance.PhaseDelivered
                || note.Phase == BondBalance.PhaseExpired)
                return true;
        }
        return false;
    }

    public bool ShowsThanks(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return false;
        BondNote note = LatestNote(talkId);
        return note != null && note.Phase == BondBalance.PhaseDelivered;
    }

    public bool ShowsDecline(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return false;
        BondNote note = LatestNote(talkId);
        return note != null && note.Phase == BondBalance.PhaseDeclined;
    }

    public bool ShowsReceived(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return false;
        BondNote note = LatestNote(talkId);
        return note != null && note.Phase == BondBalance.PhaseFavorSuccess;
    }

    public bool ShowsFailed(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return false;
        BondNote note = LatestNote(talkId);
        return note != null && note.Phase == BondBalance.PhaseFavorFail;
    }

    public bool HasActive(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        return slot != null && slot.State != BondBalance.StateEmpty;
    }

    public bool Unread(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot != null && (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateReady))
            return true;
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null)
            return false;
        for (int i = 0; i < notes.Count; i++)
        {
            BondNote note = notes[i];
            if (note == null || note.Seen != 0)
                continue;
            // 納品の感謝と断り、依頼の失敗は、その場のカードで見る。一覧の赤丸にはしない。
            if (note.Phase == BondBalance.PhaseDelivered || note.Phase == BondBalance.PhaseDeclined || note.Phase == BondBalance.PhaseFavorFail)
                continue;
            return true;
        }
        return false;
    }

    public long Freshness(string talkId)
    {
        long value;
        if (!string.IsNullOrEmpty(talkId) && _fresh.TryGetValue(talkId, out value) && value > 0)
            return value;
        return LatestSerial(talkId);
    }

    long LatestSerial(string talkId)
    {
        long latest = 0;
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.Serial > latest)
            latest = slot.Serial;
        List<BondNote> notes;
        if (string.IsNullOrEmpty(talkId) || !_notes.TryGetValue(talkId, out notes) || notes == null)
            return latest;
        for (int i = 0; i < notes.Count; i++)
        {
            BondNote note = notes[i];
            if (note != null && note.Serial > latest)
                latest = note.Serial;
        }
        return latest;
    }

    void MarkFresh(string talkId, long unixMs)
    {
        if (string.IsNullOrEmpty(talkId) || unixMs <= 0)
            return;
        long current;
        if (_fresh.TryGetValue(talkId, out current) && current >= unixMs)
            return;
        _fresh[talkId] = unixMs;
    }

    public bool HasDeadline()
    {
        foreach (KeyValuePair<string, BondSlot> pair in _slots)
        {
            BondSlot slot = pair.Value;
            if (slot == null || slot.DueUnixMs <= 0)
                continue;
            if (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateIncoming || slot.State == BondBalance.StateOutgoing)
                return true;
        }
        return false;
    }

    public bool ReadTimer(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        BondSlot slot = SlotOf(talkId);
        if (slot == null)
            return false;
        BondCard card = new BondCard();
        FillTimer(slot, EffectiveNow(), card);
        if (!card.Timer)
            return false;
        leftMs = card.TimerLeftMs;
        totalMs = card.TimerTotalMs;
        return true;
    }

    public bool ReadAnswer(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State != BondBalance.StateOffered)
            return false;
        BondCard card = new BondCard();
        FillTimer(slot, EffectiveNow(), card);
        if (card.AnswerTotalMs < 1)
            return false;
        leftMs = card.AnswerLeftMs;
        totalMs = card.AnswerTotalMs;
        return true;
    }

    public bool ReadDeadline(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        BondSlot slot = SlotOf(talkId);
        if (slot == null)
            return false;
        if (slot.State != BondBalance.StateIncoming && slot.State != BondBalance.StateOutgoing)
            return false;
        return ReadTimer(talkId, out leftMs, out totalMs);
    }

    public bool IsOutgoing(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        return slot != null && slot.State == BondBalance.StateOutgoing;
    }

    public string Preview(ControllerProduction game, string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        long now = EffectiveNow();
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return OneLine(game, talkId, slot, now);
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null || notes.Count == 0)
            return "";
        BondNote note = notes[notes.Count - 1];
        if (note == null)
            return "";
        return NoteLine(game, talkId, note);
    }

    public bool MarkSeen(string talkId)
    {
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null)
            return false;
        bool changed = false;
        for (int i = 0; i < notes.Count; i++)
        {
            BondNote note = notes[i];
            if (note == null || note.Seen != 0)
                continue;
            note.Seen = 1;
            changed = true;
        }
        return changed;
    }

    public void FillCards(ControllerProduction game, string talkId, List<BondCard> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (!BondBalance.IsTalk(talkId))
            return;
        List<BondNote> notes;
        if (_notes.TryGetValue(talkId, out notes) && notes != null)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                BondNote note = notes[i];
                if (note == null)
                    continue;
                BondCard card = new BondCard();
                card.Serial = note.Serial;
                card.Tone = 4;
                card.Body = NoteBody(game, note);
                into.Add(card);
            }
        }
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State == BondBalance.StateEmpty)
        {
            AddThanksCard(game, talkId, into);
            AddDeclineCard(game, talkId, into);
            AddReceivedCard(game, talkId, into);
            AddFailedCard(game, talkId, into);
            return;
        }
        long now = EffectiveNow();
        BondCard current = new BondCard();
        current.Serial = slot.Serial;
        current.Tone = slot.State;
        if (slot.State == BondBalance.StateReady)
        {
            current.Log = Ask(game, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId);
            current.Body = CompleteText(game, talkId, slot);
            current.Receive = true;
            if (slot.Kind == BondBalance.KindPixel)
            {
                current.Chip = true;
                current.ChipR = (int)slot.R;
                current.ChipG = (int)slot.G;
                current.ChipB = (int)slot.B;
            }
            into.Add(current);
            return;
        }
        current.Body = SlotBody(game, talkId, slot);
        current.StockShort = (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateIncoming)
            && StockShort(game, slot);
        if (slot.Kind == BondBalance.KindPixel)
        {
            current.Chip = true;
            current.ChipR = (int)slot.R;
            current.ChipG = (int)slot.G;
            current.ChipB = (int)slot.B;
        }
        else if (slot.Kind == BondBalance.KindCharacter)
            current.CharacterId = slot.CharacterId;
        else if (slot.Kind == BondBalance.KindRgb)
        {
            current.RgbText = true;
            current.RgbChannel = slot.R > 0 ? 0 : slot.G > 0 ? 1 : 2;
        }
        FillTimer(slot, now, current);
        if (slot.State == BondBalance.StateOffered)
        {
            current.Accept = true;
            current.Decline = true;
        }
        else if (slot.State == BondBalance.StateIncoming)
        {
            current.Deliver = true;
            current.DeliverEnabled = game != null && game.BondCanPay(slot);
        }
        into.Add(current);
    }

    public void FillFavors(ControllerProduction game, string talkId, List<BondFavor> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (game == null || !BondBalance.IsTalk(talkId))
            return;
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return;
        int personId = BondBalance.PersonId(talkId);
        if (personId <= 0)
            return;
        int points = game.BondPointsOfTalk(talkId);
        int level = BondBalance.Level(points);
        if (level < 2)
            return;
        int minutes = BondBalance.At(BondBalance.RequestMinutes, level);
        if (minutes < 1)
            minutes = 1;
        int affection = BondBalance.At(BondBalance.FavorAffection, level);
        int channel = RgbChannel(game, personId, Positive(points));
        int rgbButtons = level >= 4 ? 3 : level >= 3 ? 2 : 1;
        AddRgbFavors(into, channel, rgbButtons, minutes, affection);
        if (level >= 3 && game.BondPixelColors(personId, _colors))
        {
            int packed = _colors[Positive(points) % _colors.Count];
            int pixelButtons = level >= 4 ? BondBalance.FavorPixel.Length : 1;
            AddPixelFavors(into, packed & 255, (packed >> 8) & 255, (packed >> 16) & 255, pixelButtons, minutes, affection);
        }
        if (level >= 4 && HasPool(game, personId, BondBalance.PoolAuthor, 0))
            AddCharacterFavors(into, minutes, affection);
    }

    // 期限を過ぎた依頼を片付ける。描くのは、全体の時刻が来たとき1人だけ。
    public bool CatchUp(ControllerProduction game)
    {
        if (game == null)
            return false;
        long realNow = HospitalState.NowUnixMs();
        long now = realNow;
        if (LastSeenUnixMs > 0 && now < LastSeenUnixMs)
            now = LastSeenUnixMs;
        bool changed = ReleaseHeld(game);
        changed = Resolve(game, now) || changed;
        if (!game.BondRequestsOpen())
        {
            if (NextDrawUnixMs != 0)
            {
                NextDrawUnixMs = 0;
                changed = true;
            }
        }
        else if (NextDrawUnixMs <= 0)
        {
            NextDrawUnixMs = now + BondBalance.DrawDelayMs();
            changed = true;
        }
        else if (now >= NextDrawUnixMs)
        {
            DrawOne(game, now);
            NextDrawUnixMs = now + BondBalance.DrawDelayMs();
            changed = true;
        }
        if (realNow >= LastSeenUnixMs)
            LastSeenUnixMs = realNow;
        return changed;
    }

    public bool TryDecline(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State != BondBalance.StateOffered)
            return false;
        AddNote(talkId, BondBalance.PhaseDeclined, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, 0);
        RemoveSlot(talkId);
        return true;
    }

    public bool TryAccept(string talkId)
    {
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State != BondBalance.StateOffered)
            return false;
        long now = EffectiveNow();
        int minutes = slot.Minutes > 0 ? slot.Minutes : 10;
        slot.State = BondBalance.StateIncoming;
        slot.AcceptUnixMs = now;
        slot.DueUnixMs = now + minutes * 60000L;
        slot.Success = -1;
        slot.Granted = 0;
        return true;
    }

    public bool TryDeliver(ControllerProduction game, string talkId)
    {
        if (game == null)
            return false;
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State != BondBalance.StateIncoming || slot.Granted != 0)
            return false;
        long now = EffectiveNow();
        if (slot.DueUnixMs > 0 && now >= slot.DueUnixMs)
            return false;
        if (!game.BondCanPay(slot))
            return false;
        slot.Granted = 1;
        game.BondPay(slot);
        int gain = slot.AffectionGain > 0 ? slot.AffectionGain : 0;
        game.BondAddAffection(talkId, gain);
        AddNote(talkId, BondBalance.PhaseDelivered, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, gain, SlotDifficulty(slot));
        RemoveSlot(talkId);
        return true;
    }

    public bool TryReceive(ControllerProduction game, string talkId)
    {
        if (game == null)
            return false;
        BondSlot slot = SlotOf(talkId);
        if (slot == null || slot.State != BondBalance.StateReady)
            return false;
        game.BondGrant(slot);
        int gain = slot.AffectionGain > 0 ? slot.AffectionGain : 0;
        game.BondAddAffection(talkId, gain);
        AddNote(talkId, BondBalance.PhaseFavorSuccess, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, gain, slot.Level);
        MarkLatestSeen(talkId);
        RemoveSlot(talkId);
        return true;
    }

    public bool TryFavor(ControllerProduction game, string talkId, int index)
    {
        if (game == null || !BondBalance.IsTalk(talkId))
            return false;
        BondSlot existing = SlotOf(talkId);
        if (existing != null && existing.State != BondBalance.StateEmpty)
            return false;
        List<BondFavor> favors = new List<BondFavor>();
        FillFavors(game, talkId, favors);
        if (index < 0 || index >= favors.Count)
            return false;
        BondFavor favor = favors[index];
        if (favor == null)
            return false;
        int personId = BondBalance.PersonId(talkId);
        uint characterId = 0;
        if (favor.Kind == BondBalance.KindCharacter)
        {
            game.BondCollect(personId, BondBalance.PoolAuthor, 0, _ids);
            if (_ids.Count == 0)
                return false;
            characterId = _ids[UnityEngine.Random.Range(0, _ids.Count)];
        }
        int level = BondBalance.Level(game.BondPointsOfTalk(talkId));
        long amount = favor.Kind == BondBalance.KindRgb ? Largest(favor.R, favor.G, favor.B) : favor.Count;
        long cap = FavorCap(favor.Kind);
        int difficulty = favor.Kind == BondBalance.KindCharacter ? 2 : 1;
        int chance = BondBalance.ChancePercent(level, amount, cap, difficulty);
        int roll = UnityEngine.Random.Range(0, 100);
        long now = EffectiveNow();
        int minutes = favor.Minutes > 0 ? favor.Minutes : 10;
        BondSlot slot = new BondSlot();
        slot.State = BondBalance.StateOutgoing;
        slot.Serial = NextSerial();
        slot.TemplateId = BondBalance.TemplateFavor;
        slot.Kind = favor.Kind;
        slot.Pool = favor.Kind == BondBalance.KindCharacter ? BondBalance.PoolAuthor : BondBalance.PoolNone;
        slot.R = favor.R;
        slot.G = favor.G;
        slot.B = favor.B;
        slot.Count = favor.Kind == BondBalance.KindRgb ? amount : favor.Count;
        slot.CharacterId = characterId;
        slot.AcceptUnixMs = now;
        slot.DueUnixMs = now + minutes * 60000L;
        slot.Minutes = minutes;
        slot.Success = roll < chance ? 1 : 0;
        slot.Chance = chance;
        slot.AffectionGain = favor.Affection > 0 ? favor.Affection : 0;
        slot.Granted = 0;
        _slots[talkId] = slot;
        return true;
    }

    public int OrderKind(string talkId)
    {
        int kind;
        int received;
        if (!OrderSource(talkId, out kind, out received))
            return 0;
        return kind;
    }

    public int OrderReceived(string talkId)
    {
        int kind;
        int received;
        if (!OrderSource(talkId, out kind, out received))
            return 1;
        return received;
    }

    public int OrderColorSteps(string talkId)
    {
        int red;
        int green;
        int blue;
        if (!DeliveredPixelColor(talkId, out red, out green, out blue))
            return 0;
        return BondBalance.ColorSteps(red, green, blue);
    }

    public void FillOrderChoices(ControllerProduction game, string talkId, List<BondOrderChoice> into)
    {
        if (into == null)
            return;
        into.Clear();
        int kind;
        int received;
        if (game == null || !OrderSource(talkId, out kind, out received))
            return;
        int personId = BondBalance.PersonId(talkId);
        if (kind == BondBalance.KindRgb)
        {
            int sent = DeliveredRgbChannel(talkId);
            AddRgbChoice(into, personId, game, 0, "R", sent == 0);
            AddRgbChoice(into, personId, game, 1, "G", sent == 1);
            AddRgbChoice(into, personId, game, 2, "B", sent == 2);
            return;
        }
        if (kind == BondBalance.KindPixel)
            return;
        List<uint> ids = new List<uint>();
        CopyCharacters(game, personId, BondBalance.PoolAuthor, ids);
        CopyCharacters(game, personId, BondBalance.PoolTutorial, ids);
        CopyCharacters(game, personId, BondBalance.PoolForest, ids);
        uint receivedId = DeliveredCharacterId(talkId);
        int receivedStep = CharacterSizeStep(game, receivedId);
        List<BondOrderChoice> rest = new List<BondOrderChoice>();
        for (int i = 0; i < ids.Count; i++)
        {
            uint id = ids[i];
            BondOrderChoice choice = new BondOrderChoice();
            choice.Kind = BondBalance.KindCharacter;
            choice.CharacterId = id;
            choice.Bonus = game.BondIsAuthor(personId, id);
            choice.Locked = receivedId != 0 && id == receivedId;
            int step = CharacterSizeStep(game, id);
            if (receivedStep > 0 && step > receivedStep)
                choice.SizeSteps = step - receivedStep;
            string name = game.BondCharacterName(id);
            choice.Label = string.IsNullOrEmpty(name) ? "キャラ" : name;
            if (choice.Bonus)
                choice.Label += "　2倍";
            if (choice.Bonus)
                into.Add(choice);
            else
                rest.Add(choice);
        }
        for (int i = 0; i < rest.Count; i++)
            into.Add(rest[i]);
    }

    public void FillOrderCharacters(ControllerProduction game, string talkId, List<BondOrderChoice> into)
    {
        if (into == null)
            return;
        into.Clear();
        int kind;
        int received;
        if (game == null || !OrderSource(talkId, out kind, out received) || kind != BondBalance.KindPixel)
            return;
        List<uint> ids = new List<uint>();
        game.BondOrderCharacters(BondBalance.PersonId(talkId), ids);
        for (int i = 0; i < ids.Count; i++)
        {
            uint id = ids[i];
            BondOrderChoice choice = new BondOrderChoice();
            choice.Kind = BondBalance.KindPixel;
            choice.CharacterId = id;
            string name = game.BondCharacterName(id);
            choice.Label = (string.IsNullOrEmpty(name) ? "キャラ" : name) + "のカラー";
            into.Add(choice);
        }
    }

    public void FillOrderColors(ControllerProduction game, string talkId, uint characterId, List<BondOrderChoice> into)
    {
        if (into == null)
            return;
        into.Clear();
        int kind;
        int received;
        if (game == null || characterId == 0 || !OrderSource(talkId, out kind, out received) || kind != BondBalance.KindPixel)
            return;
        int personId = BondBalance.PersonId(talkId);
        List<uint> ids = new List<uint>();
        game.BondOrderCharacters(personId, ids);
        bool allowed = false;
        for (int i = 0; i < ids.Count; i++)
        {
            if (ids[i] != characterId)
                continue;
            allowed = true;
            break;
        }
        if (!allowed)
            return;
        int sentR;
        int sentG;
        int sentB;
        bool sent = DeliveredPixelColor(talkId, out sentR, out sentG, out sentB);
        CharacterClass character = game.GetCharacter(characterId);
        if (character == null || character.ListExistsColors == null)
            return;
        for (int i = 0; i < character.ListExistsColors.Count; i++)
        {
            ExistColor entry = character.ListExistsColors[i];
            if (entry == null || entry.Num == 0)
                continue;
            int red = CharacterClass.ColorByte(entry.Color.r);
            int green = CharacterClass.ColorByte(entry.Color.g);
            int blue = CharacterClass.ColorByte(entry.Color.b);
            BondOrderChoice choice = new BondOrderChoice();
            choice.Kind = BondBalance.KindPixel;
            choice.CharacterId = characterId;
            choice.R = red;
            choice.G = green;
            choice.B = blue;
            choice.Need = entry.Num;
            choice.Owned = game.BondPixels(red, green, blue);
            choice.Locked = sent && red == sentR && green == sentG && blue == sentB;
            choice.Bonus = PixelBonus(game, personId, red, green, blue);
            choice.Label = BondBalance.ColorText(red, green, blue);
            if (choice.Bonus)
                choice.Label += "　2倍";
            into.Add(choice);
        }
    }

    public bool TryOrder(ControllerProduction game, string talkId, uint characterId, int index, int difficulty)
    {
        if (game == null || !BondBalance.IsTalk(talkId) || !game.BondOrdersOpen())
            return false;
        int kind;
        int received;
        if (!OrderSource(talkId, out kind, out received))
            return false;
        if (difficulty < 1)
            difficulty = 1;
        if (difficulty > 4)
            difficulty = 4;
        List<BondOrderChoice> choices = new List<BondOrderChoice>();
        if (kind == BondBalance.KindPixel)
            FillOrderColors(game, talkId, characterId, choices);
        else
            FillOrderChoices(game, talkId, choices);
        if (index < 0 || index >= choices.Count)
            return false;
        BondOrderChoice choice = choices[index];
        if (choice == null || choice.Kind != kind)
            return false;
        if (choice.Locked)
            return false;
        if (kind == BondBalance.KindCharacter && choice.CharacterId == 0)
            return false;
        int level = BondBalance.Level(game.BondPointsOfTalk(talkId));
        int count = BondBalance.OrderCount(kind, difficulty, level, choice.Bonus);
        if (count < 1)
            count = 1;
        long delay = BondBalance.OrderDelayMs(difficulty, level);
        int colorStepsMore = 0;
        if (kind == BondBalance.KindPixel)
            colorStepsMore = BondBalance.ColorSteps(choice.R, choice.G, choice.B) - OrderColorSteps(talkId);
        int chance = BondBalance.OrderSuccess(kind, difficulty, received, choice.SizeSteps, colorStepsMore);
        int affection = BondBalance.OrderAffection(difficulty, level, kind);
        int roll = UnityEngine.Random.Range(0, 100);
        long now = EffectiveNow();
        int minutes = (int)((delay + 59999L) / 60000L);
        if (minutes < 1)
            minutes = 1;
        BondSlot slot = new BondSlot();
        slot.State = BondBalance.StateOutgoing;
        slot.Serial = NextSerial();
        slot.TemplateId = BondBalance.TemplateFavor;
        slot.Kind = kind;
        slot.Level = difficulty;
        slot.AcceptUnixMs = now;
        slot.DueUnixMs = now + delay;
        slot.Minutes = minutes;
        slot.Success = roll < chance ? 1 : 0;
        slot.Chance = chance;
        slot.AffectionGain = affection;
        if (kind == BondBalance.KindRgb)
        {
            long amount = count;
            slot.R = choice.Channel == 0 ? amount : 0;
            slot.G = choice.Channel == 1 ? amount : 0;
            slot.B = choice.Channel == 2 ? amount : 0;
            slot.Count = amount;
        }
        else if (kind == BondBalance.KindPixel)
        {
            slot.R = choice.R;
            slot.G = choice.G;
            slot.B = choice.B;
            slot.Count = count;
        }
        else
        {
            slot.CharacterId = choice.CharacterId;
            slot.Count = count;
            slot.Pool = choice.Bonus ? BondBalance.PoolAuthor : BondBalance.PoolTutorial;
        }
        MarkFresh(talkId, now);
        _slots[talkId] = slot;
        return true;
    }

    bool OrderSource(string talkId, out int kind, out int received)
    {
        kind = 0;
        received = 1;
        BondSlot slot = SlotOf(talkId);
        if (slot != null && slot.State != BondBalance.StateEmpty)
            return false;
        BondNote note = LatestNote(talkId);
        if (note == null || note.Phase != BondBalance.PhaseDelivered)
            return false;
        if (note.Kind != BondBalance.KindPixel && note.Kind != BondBalance.KindRgb && note.Kind != BondBalance.KindCharacter)
            return false;
        kind = note.Kind;
        if (note.Level >= 1 && note.Level <= 4)
            received = note.Level;
        else
            received = DifficultyFromAffection(note.Affection);
        return true;
    }

    uint DeliveredCharacterId(string talkId)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Kind != BondBalance.KindCharacter)
            return 0;
        return note.CharacterId;
    }

    bool DeliveredPixelColor(string talkId, out int red, out int green, out int blue)
    {
        red = 0;
        green = 0;
        blue = 0;
        BondNote note = LatestNote(talkId);
        if (note == null || note.Kind != BondBalance.KindPixel)
            return false;
        red = (int)note.R;
        green = (int)note.G;
        blue = (int)note.B;
        return true;
    }

    int DeliveredRgbChannel(string talkId)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Kind != BondBalance.KindRgb)
            return -1;
        if (note.R > 0)
            return 0;
        if (note.G > 0)
            return 1;
        if (note.B > 0)
            return 2;
        return -1;
    }

    static int CharacterSizeStep(ControllerProduction game, uint characterId)
    {
        if (game == null || characterId == 0)
            return 0;
        CharacterClass character = game.GetCharacter(characterId);
        if (character == null)
            return 0;
        int size = character.Size;
        if (size <= 0 && character.ImageTexture2D != null)
            size = character.ImageTexture2D.width;
        if (size <= 0)
            return 0;
        return BattleBalanceConfig.ExpSizeStep(size);
    }

    void AddRgbChoice(List<BondOrderChoice> into, int personId, ControllerProduction game, int channel, string letter, bool locked)
    {
        BondOrderChoice choice = new BondOrderChoice();
        choice.Kind = BondBalance.KindRgb;
        choice.Channel = channel;
        choice.Bonus = game != null && game.BondSpecialty(personId, channel);
        choice.Locked = locked;
        choice.Label = choice.Bonus ? letter + "　2倍" : letter;
        into.Add(choice);
    }

    bool PixelBonus(ControllerProduction game, int personId, int red, int green, int blue)
    {
        if (game == null)
            return false;
        if (game.BondSpecialty(personId, 0) && BondBalance.ChannelIsMax(0, red, green, blue))
            return true;
        if (game.BondSpecialty(personId, 1) && BondBalance.ChannelIsMax(1, red, green, blue))
            return true;
        return game.BondSpecialty(personId, 2) && BondBalance.ChannelIsMax(2, red, green, blue);
    }

    void CopyCharacters(ControllerProduction game, int personId, int pool, List<uint> into)
    {
        if (game == null || into == null)
            return;
        game.BondCollect(personId, pool, 0, _ids);
        for (int i = 0; i < _ids.Count; i++)
        {
            uint id = _ids[i];
            if (id == 0 || into.Contains(id))
                continue;
            into.Add(id);
        }
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        if (NextDrawUnixMs > 0 || LastSeenUnixMs > 0 || Serial > 0)
        {
            sw.WriteLine("BondClock," + Num(NextDrawUnixMs) + "," + Num(LastSeenUnixMs) + "," + Num(Serial));
        }
        for (int i = 0; i < BondBalance.Talks.Length; i++)
        {
            string talkId = BondBalance.Talks[i];
            BondSlot slot = SlotOf(talkId);
            if (slot != null && slot.State != BondBalance.StateEmpty)
                WriteSlot(sw, talkId, slot);
            List<BondNote> notes;
            if (!_notes.TryGetValue(talkId, out notes) || notes == null)
            {
                WriteFresh(sw, talkId);
                continue;
            }
            for (int n = 0; n < notes.Count; n++)
            {
                if (notes[n] != null)
                    WriteNote(sw, talkId, notes[n]);
            }
            WriteFresh(sw, talkId);
        }
    }

    void WriteFresh(StreamWriter sw, string talkId)
    {
        long fresh;
        if (sw == null || !_fresh.TryGetValue(talkId, out fresh) || fresh <= 0)
            return;
        sw.WriteLine("BondFresh[" + talkId + "]," + Num(fresh));
    }

    public bool TryRead(string[] values)
    {
        if (values == null || values.Length < 1 || string.IsNullOrEmpty(values[0]))
            return false;
        if (!values[0].StartsWith("Bond"))
            return false;
        if (values[0] == "BondClock")
        {
            NextDrawUnixMs = LongAt(values, 1);
            LastSeenUnixMs = LongAt(values, 2);
            long serial = LongAt(values, 3);
            if (serial > Serial)
                Serial = serial;
            return true;
        }
        string talkId;
        if (TryTalk(values[0], "BondSlot", out talkId))
        {
            ReadSlot(talkId, values);
            return true;
        }
        if (TryTalk(values[0], "BondNote", out talkId))
        {
            ReadNote(talkId, values);
            return true;
        }
        if (TryTalk(values[0], "BondFresh", out talkId))
        {
            long unixMs = LongAt(values, 1);
            if (unixMs > 0)
                _fresh[talkId] = unixMs;
            return true;
        }
        return true;
    }

    bool Resolve(ControllerProduction game, long now)
    {
        bool changed = false;
        for (int i = 0; i < BondBalance.Talks.Length; i++)
        {
            string talkId = BondBalance.Talks[i];
            BondSlot slot = SlotOf(talkId);
            if (slot == null || slot.State == BondBalance.StateEmpty)
                continue;
            if (slot.State == BondBalance.StateOffered)
            {
                int minutes = slot.Minutes > 0 ? slot.Minutes : 10;
                long total = minutes * 60000L;
                if (slot.DueUnixMs <= 0)
                {
                    slot.DueUnixMs = now + total;
                    changed = true;
                    continue;
                }
                if (now < slot.DueUnixMs)
                    continue;
                AddNote(talkId, BondBalance.PhaseDeclined, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, 0);
                RemoveSlot(talkId);
                changed = true;
                continue;
            }
            if (slot.Granted != 0)
            {
                RemoveSlot(talkId);
                changed = true;
                continue;
            }
            if (slot.State == BondBalance.StateReady)
                continue;
            if (slot.DueUnixMs <= 0)
            {
                int minutes = slot.Minutes > 0 ? slot.Minutes : 10;
                slot.DueUnixMs = now + minutes * 60000L;
                changed = true;
                continue;
            }
            if (now < slot.DueUnixMs)
                continue;
            if (slot.State == BondBalance.StateOutgoing && slot.Success == 1)
            {
                slot.State = BondBalance.StateReady;
                MarkFresh(talkId, now);
                changed = true;
                continue;
            }
            slot.Granted = 1;
            if (slot.State == BondBalance.StateOutgoing)
            {
                AddNote(talkId, BondBalance.PhaseFavorFail, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, 0);
            }
            else
            {
                AddNote(talkId, BondBalance.PhaseExpired, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, 0);
            }
            RemoveSlot(talkId);
            changed = true;
        }
        return changed;
    }

    void DrawOne(ControllerProduction game, long now)
    {
        _ready.Clear();
        for (int i = 0; i < BondBalance.Talks.Length; i++)
        {
            string talkId = BondBalance.Talks[i];
            if (!game.BondCanOffer(talkId))
                continue;
            BondSlot slot = SlotOf(talkId);
            if (slot != null && slot.State != BondBalance.StateEmpty)
                continue;
            if (_held.ContainsKey(talkId))
                continue;
            if (BondBalance.PersonId(talkId) <= 0)
                continue;
            _ready.Add(talkId);
        }
        for (int i = 0; i < _ready.Count; i++)
        {
            int pick = UnityEngine.Random.Range(i, _ready.Count);
            string swap = _ready[i];
            _ready[i] = _ready[pick];
            _ready[pick] = swap;
        }
        for (int i = 0; i < _ready.Count; i++)
        {
            if (TryOffer(game, _ready[i], now))
                return;
        }
    }

    bool TryOffer(ControllerProduction game, string talkId, long now)
    {
        int personId = BondBalance.PersonId(talkId);
        if (personId <= 0)
            return false;
        int points = game.BondPointsOfTalk(talkId);
        int level = RollDifficulty(points);
        int affectionLevel = BondBalance.Level(points);
        long characters = BondBalance.CharacterNeed(level, affectionLevel);
        if (characters < 1)
            characters = 1;
        bool pixel = game.BondPixelColors(personId, _colors);
        _templates.Clear();
        if (HasPool(game, personId, BondBalance.PoolAuthor, 0))
            _templates.Add(BondBalance.TemplateAuthor);
        if (HasPool(game, personId, BondBalance.PoolTutorial, characters))
            _templates.Add(BondBalance.TemplateTutorial);
        if (HasPool(game, personId, BondBalance.PoolForest, characters))
            _templates.Add(BondBalance.TemplateForest);
        int template = BondBalance.PickRequestTemplate(pixel, _templates);
        if (template == 0)
            return false;
        BondSlot slot = new BondSlot();
        slot.TemplateId = template;
        slot.Minutes = BondBalance.At(BondBalance.RequestMinutes, level);
        if (slot.Minutes < 1)
            slot.Minutes = 1;
        slot.Level = level;
        slot.Success = -1;
        slot.State = BondBalance.StateOffered;
        slot.Serial = NextSerial();
        if (template == BondBalance.TemplatePixel)
        {
            if (!FillPixel(game, personId, slot, level, affectionLevel))
                return false;
        }
        else if (template == BondBalance.TemplateRgb)
            FillRgb(game, personId, slot, level, affectionLevel);
        else if (!FillCharacter(game, personId, slot, template, characters))
            return false;
        slot.AffectionGain = BondBalance.DeliveryAffection(level, affectionLevel, slot.Kind);
        slot.DueUnixMs = now + slot.Minutes * 60000L;
        if (ViewingThanks(game, talkId))
        {
            _held[talkId] = slot;
            return true;
        }
        MarkFresh(talkId, now);
        _slots[talkId] = slot;
        return true;
    }

    public bool ReleaseHeld(ControllerProduction game)
    {
        if (game == null || _held.Count == 0)
            return false;
        long now = EffectiveNow();
        string viewing = game.ViewingMessageTalkId();
        List<string> done = new List<string>();
        foreach (KeyValuePair<string, BondSlot> pair in _held)
        {
            if (pair.Key == viewing)
                continue;
            BondSlot slot = pair.Value;
            if (slot == null)
            {
                done.Add(pair.Key);
                continue;
            }
            BondSlot existing = SlotOf(pair.Key);
            if (existing != null && existing.State != BondBalance.StateEmpty)
                continue;
            int minutes = slot.Minutes > 0 ? slot.Minutes : 10;
            slot.State = BondBalance.StateOffered;
            slot.DueUnixMs = now + minutes * 60000L;
            MarkFresh(pair.Key, now);
            _slots[pair.Key] = slot;
            done.Add(pair.Key);
        }
        for (int i = 0; i < done.Count; i++)
            _held.Remove(done[i]);
        return done.Count > 0;
    }

    bool ViewingThanks(ControllerProduction game, string talkId)
    {
        if (game == null || !ShowsThanks(talkId))
            return false;
        string open = game.ViewingMessageTalkId();
        return !string.IsNullOrEmpty(open) && open == talkId;
    }

    int RollDifficulty(int points)
    {
        int first;
        int second;
        int third;
        int fourth;
        BondBalance.RequestWeights(points, out first, out second, out third, out fourth);
        int roll = UnityEngine.Random.Range(0, 100);
        if (roll < first)
            return 1;
        roll -= first;
        if (roll < second)
            return 2;
        roll -= second;
        if (roll < third)
            return 3;
        return 4;
    }

    bool HasPool(ControllerProduction game, int personId, int pool, long need)
    {
        game.BondCollect(personId, pool, need, _ids);
        return _ids.Count > 0;
    }

    bool FillPixel(ControllerProduction game, int personId, BondSlot slot, int level, int affectionLevel)
    {
        if (game == null || !game.BondPixelColors(personId, _colors))
            return false;
        int packed = _colors[UnityEngine.Random.Range(0, _colors.Count)];
        slot.Kind = BondBalance.KindPixel;
        slot.Pool = BondBalance.PoolNone;
        slot.R = packed & 255;
        slot.G = (packed >> 8) & 255;
        slot.B = (packed >> 16) & 255;
        slot.Count = BondBalance.ScaledCount(BondBalance.PixelCount, level, affectionLevel);
        if (slot.Count < 1)
            slot.Count = 1;
        return true;
    }

    void FillRgb(ControllerProduction game, int personId, BondSlot slot, int level, int affectionLevel)
    {
        int channel = 0;
        if (game != null && game.BondRgbRequestChannels(personId, _channels) && _channels.Count > 0)
            channel = _channels[UnityEngine.Random.Range(0, _channels.Count)];
        else
            channel = UnityEngine.Random.Range(0, 3);
        long amount = BondBalance.ScaledCount(BondBalance.RgbCount, level, affectionLevel);
        if (amount < 1)
            amount = 1;
        slot.Kind = BondBalance.KindRgb;
        slot.Pool = BondBalance.PoolNone;
        slot.R = channel == 0 ? amount : 0;
        slot.G = channel == 1 ? amount : 0;
        slot.B = channel == 2 ? amount : 0;
        slot.Count = amount;
    }

    int RgbChannel(ControllerProduction game, int personId, int pick)
    {
        if (game != null && game.BondRgbChannels(personId, _channels) && _channels.Count > 0)
        {
            if (pick < 0)
                pick = 0;
            return _channels[pick % _channels.Count];
        }
        if (pick < 0)
            pick = 0;
        return pick % 3;
    }

    bool FillCharacter(ControllerProduction game, int personId, BondSlot slot, int template, long count)
    {
        int pool = template == BondBalance.TemplateAuthor
            ? BondBalance.PoolAuthor
            : template == BondBalance.TemplateForest ? BondBalance.PoolForest : BondBalance.PoolTutorial;
        long need = pool == BondBalance.PoolAuthor ? 0 : count;
        game.BondCollect(personId, pool, need, _ids);
        if (_ids.Count == 0)
            return false;
        slot.Kind = BondBalance.KindCharacter;
        slot.Pool = pool;
        slot.CharacterId = _ids[UnityEngine.Random.Range(0, _ids.Count)];
        slot.Count = count > 0 ? count : 1;
        return true;
    }

    void AddRgbFavors(List<BondFavor> into, int channel, int buttons, int minutes, int affection)
    {
        int count = buttons;
        if (count > BondBalance.FavorRgb.Length)
            count = BondBalance.FavorRgb.Length;
        for (int i = 0; i < count; i++)
        {
            long amount = BondBalance.FavorRgb[i];
            if (amount < 1)
                continue;
            BondFavor favor = NewFavor(BondBalance.KindRgb, minutes, affection);
            if (channel == 1)
                favor.G = amount;
            else if (channel == 2)
                favor.B = amount;
            else
                favor.R = amount;
            favor.Count = amount;
            favor.Label = Ask(null, favor.Kind, favor.R, favor.G, favor.B, favor.Count, 0);
            into.Add(favor);
        }
    }

    void AddPixelFavors(List<BondFavor> into, int r, int g, int b, int buttons, int minutes, int affection)
    {
        int count = buttons;
        if (count > BondBalance.FavorPixel.Length)
            count = BondBalance.FavorPixel.Length;
        for (int i = 0; i < count; i++)
        {
            long amount = BondBalance.FavorPixel[i];
            if (amount < 1)
                continue;
            BondFavor favor = NewFavor(BondBalance.KindPixel, minutes, affection);
            favor.R = r;
            favor.G = g;
            favor.B = b;
            favor.Count = amount;
            favor.Label = Ask(null, favor.Kind, favor.R, favor.G, favor.B, favor.Count, 0);
            into.Add(favor);
        }
    }

    void AddCharacterFavors(List<BondFavor> into, int minutes, int affection)
    {
        long previous = -1;
        for (int i = 0; i < BondBalance.FavorCharacter.Length; i++)
        {
            long amount = BondBalance.FavorCharacter[i];
            if (amount < 1 || amount == previous)
                continue;
            previous = amount;
            BondFavor favor = NewFavor(BondBalance.KindCharacter, minutes, affection);
            favor.Count = amount;
            favor.Label = "作者のキャラを" + Num(amount) + "体";
            into.Add(favor);
        }
    }

    static BondFavor NewFavor(int kind, int minutes, int affection)
    {
        BondFavor favor = new BondFavor();
        favor.Kind = kind;
        favor.Minutes = minutes;
        favor.Affection = affection;
        return favor;
    }

    long FavorCap(int kind)
    {
        int[] table = kind == BondBalance.KindRgb
            ? BondBalance.FavorRgb
            : kind == BondBalance.KindCharacter ? BondBalance.FavorCharacter : BondBalance.FavorPixel;
        if (table == null || table.Length == 0)
            return 1;
        long cap = table[table.Length - 1];
        if (cap < 1)
            return 1;
        return cap;
    }

    void AddNote(string talkId, int phase, int kind, long r, long g, long b, long count, uint characterId, int affection, int level = 0)
    {
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null)
        {
            notes = new List<BondNote>();
            _notes[talkId] = notes;
        }
        BondNote note = new BondNote();
        note.Serial = NextSerial();
        note.Phase = phase;
        note.Kind = kind;
        note.R = r;
        note.G = g;
        note.B = b;
        note.Count = count;
        note.CharacterId = characterId;
        note.Affection = affection > 0 ? affection : 0;
        note.Seen = 0;
        note.Level = level >= 1 && level <= 4 ? level : 0;
        notes.Add(note);
        MarkFresh(talkId, EffectiveNow());
        if (notes.Count > BondBalance.NoteCap)
            notes.RemoveAt(0);
    }

    void MarkLatestSeen(string talkId)
    {
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null || notes.Count == 0)
            return;
        BondNote note = notes[notes.Count - 1];
        if (note != null)
            note.Seen = 1;
    }

    void AddThanksCard(ControllerProduction game, string talkId, List<BondCard> into)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Phase != BondBalance.PhaseDelivered || into == null)
            return;
        BondCard card = new BondCard();
        card.Serial = note.Serial;
        card.Tone = BondBalance.ToneThanks;
        card.Log = DeliveryLog(game, note);
        card.Body = ThanksText(game, talkId, note);
        int points = game != null ? game.BondPointsOfTalk(talkId) : 0;
        if (points < 0)
            points = 0;
        int gain = note.Affection > 0 ? note.Affection : 0;
        if (gain > points)
            gain = points;
        card.AffectionPoints = points;
        card.AffectionGain = gain;
        card.AffectionLevel = BondBalance.Level(points);
        into.Add(card);
    }

    void AddDeclineCard(ControllerProduction game, string talkId, List<BondCard> into)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Phase != BondBalance.PhaseDeclined || into == null)
            return;
        BondCard card = new BondCard();
        card.Serial = note.Serial;
        card.Tone = BondBalance.ToneDecline;
        card.Log = RequestLine(game, talkId, note);
        card.Body = DeclineText(game, talkId, note);
        if (note.Kind == BondBalance.KindPixel)
        {
            card.Chip = true;
            card.ChipR = (int)note.R;
            card.ChipG = (int)note.G;
            card.ChipB = (int)note.B;
        }
        else if (note.Kind == BondBalance.KindCharacter)
            card.CharacterId = note.CharacterId;
        into.Add(card);
    }

    void AddReceivedCard(ControllerProduction game, string talkId, List<BondCard> into)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Phase != BondBalance.PhaseFavorSuccess || into == null)
            return;
        BondCard card = new BondCard();
        card.Serial = note.Serial;
        card.Tone = BondBalance.StateReady;
        card.Log = Ask(game, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId);
        card.Body = CompleteNote(game, talkId, note);
        card.Receive = true;
        card.ReceiveDone = true;
        int points = game != null ? game.BondPointsOfTalk(talkId) : 0;
        if (points < 0)
            points = 0;
        int gain = note.Affection > 0 ? note.Affection : 0;
        if (gain > points)
            gain = points;
        card.AffectionPoints = points;
        card.AffectionGain = gain;
        card.AffectionLevel = BondBalance.Level(points);
        if (note.Kind == BondBalance.KindPixel)
        {
            card.Chip = true;
            card.ChipR = (int)note.R;
            card.ChipG = (int)note.G;
            card.ChipB = (int)note.B;
        }
        into.Add(card);
    }

    void AddFailedCard(ControllerProduction game, string talkId, List<BondCard> into)
    {
        BondNote note = LatestNote(talkId);
        if (note == null || note.Phase != BondBalance.PhaseFavorFail || into == null)
            return;
        BondCard card = new BondCard();
        card.Serial = note.Serial;
        card.Tone = BondBalance.StateReady;
        card.Log = Ask(game, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId);
        card.Body = FailText(game, talkId, note);
        card.Receive = true;
        card.ReceiveDone = true;
        card.ReceiveFailed = true;
        int points = game != null ? game.BondPointsOfTalk(talkId) : 0;
        if (points < 0)
            points = 0;
        card.AffectionPoints = points;
        card.AffectionGain = 0;
        card.AffectionLevel = BondBalance.Level(points);
        if (note.Kind == BondBalance.KindPixel)
        {
            card.Chip = true;
            card.ChipR = (int)note.R;
            card.ChipG = (int)note.G;
            card.ChipB = (int)note.B;
        }
        into.Add(card);
    }

    BondNote LatestNote(string talkId)
    {
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null || notes.Count == 0)
            return null;
        return notes[notes.Count - 1];
    }

    BondSlot SlotOf(string talkId)
    {
        if (string.IsNullOrEmpty(talkId))
            return null;
        BondSlot slot;
        if (!_slots.TryGetValue(talkId, out slot))
            return null;
        return slot;
    }

    void RemoveSlot(string talkId)
    {
        if (!string.IsNullOrEmpty(talkId))
            _slots.Remove(talkId);
    }

    long NextSerial()
    {
        if (Serial < long.MaxValue)
            Serial++;
        if (Serial < 1)
            Serial = 1;
        return Serial;
    }

    long EffectiveNow()
    {
        long now = HospitalState.NowUnixMs();
        if (LastSeenUnixMs > 0 && now < LastSeenUnixMs)
            return LastSeenUnixMs;
        return now;
    }

    void FillTimer(BondSlot slot, long now, BondCard card)
    {
        if (slot == null || card == null)
            return;
        long total = slot.Minutes > 0 ? slot.Minutes * 60000L : 0;
        if (slot.State == BondBalance.StateOffered)
        {
            if (total >= 1)
            {
                card.Timer = true;
                card.TimerTotalMs = total;
                card.TimerLeftMs = total;
            }
            long answerTotal = total;
            if (answerTotal < 1)
                answerTotal = 1;
            long answerLeft = answerTotal;
            if (slot.DueUnixMs > 0)
            {
                answerLeft = slot.DueUnixMs - now;
                if (answerLeft < 0)
                    answerLeft = 0;
                if (answerLeft > answerTotal)
                    answerLeft = answerTotal;
            }
            card.AnswerTotalMs = answerTotal;
            card.AnswerLeftMs = answerLeft;
            return;
        }
        if (slot.State != BondBalance.StateIncoming && slot.State != BondBalance.StateOutgoing)
            return;
        if (slot.DueUnixMs <= 0)
            return;
        if (slot.DueUnixMs > slot.AcceptUnixMs && slot.AcceptUnixMs > 0)
            total = slot.DueUnixMs - slot.AcceptUnixMs;
        else if (total < 1)
            total = 1;
        long left = slot.DueUnixMs - now;
        if (left < 0)
            left = 0;
        if (left > total)
            left = total;
        card.Timer = true;
        card.TimerTotalMs = total;
        card.TimerLeftMs = left;
    }

    string SlotBody(ControllerProduction game, string talkId, BondSlot slot)
    {
        string line = QuestLine(game, talkId, slot);
        if (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateIncoming)
        {
            string have = Have(game, slot);
            if (have.Length > 0)
                return line + "\n" + have;
            return line;
        }
        return Ask(game, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId) + "、依頼中…";
    }

    string OneLine(ControllerProduction game, string talkId, BondSlot slot, long now)
    {
        if (slot.State == BondBalance.StateOffered || slot.State == BondBalance.StateIncoming)
            return QuestLine(game, talkId, slot);
        if (slot.State == BondBalance.StateReady)
            return CompleteText(game, talkId, slot);
        string ask = Ask(game, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId);
        return ask + "、依頼中… " + BondBalance.Remain(slot.DueUnixMs, now);
    }

    string QuestLine(ControllerProduction game, string talkId, BondSlot slot)
    {
        string chara = "キャラ";
        if (game != null && slot.CharacterId != 0)
        {
            string name = game.BondCharacterName(slot.CharacterId);
            if (!string.IsNullOrEmpty(name))
                chara = name;
        }
        long amount = slot.Kind == BondBalance.KindRgb ? Largest(slot.R, slot.G, slot.B) : slot.Count;
        string channel = slot.R > 0 ? "R" : slot.G > 0 ? "G" : slot.B > 0 ? "B" : "";
        string line = BondLines.Offer(
            talkId,
            slot.Kind,
            chara,
            Num(amount),
            BondBalance.ColorText((int)slot.R, (int)slot.G, (int)slot.B),
            channel,
            slot.Minutes.ToString(CultureInfo.InvariantCulture));
        if (line.Length > 0)
            return line;
        return Ask(game, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId);
    }

    string NoteBody(ControllerProduction game, BondNote note)
    {
        if (note.Phase == BondBalance.PhaseDeclined)
            return "依頼を断った。好感度は変わらない。";
        if (note.Phase == BondBalance.PhaseExpired)
            return "納品が時間切れになった。失うものはなかった。";
        if (note.Phase == BondBalance.PhaseFavorFail)
            return "お願いには応えられなかった。失うものはなかった。";
        string ask = Ask(game, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId);
        if (note.Phase == BondBalance.PhaseFavorSuccess)
            return ask + "、届いた。" + AffectionLine(note.Affection);
        return ask + "、納品した。" + AffectionLine(note.Affection);
    }

    string NoteLine(ControllerProduction game, string talkId, BondNote note)
    {
        if (note.Phase == BondBalance.PhaseDeclined)
            return DeclineText(game, talkId, note);
        if (note.Phase == BondBalance.PhaseExpired)
            return "納品が時間切れになった";
        if (note.Phase == BondBalance.PhaseFavorFail)
            return FailText(game, talkId, note);
        if (note.Phase == BondBalance.PhaseDelivered)
            return ThanksText(game, talkId, note);
        string ask = Ask(game, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId);
        if (note.Phase == BondBalance.PhaseFavorSuccess)
            return CompleteNote(game, talkId, note);
        return ask + "を納品した";
    }

    static string DeliveryLog(ControllerProduction game, BondNote note)
    {
        if (note == null)
            return "";
        if (note.Kind == BondBalance.KindPixel)
            return BondBalance.ColorText((int)note.R, (int)note.G, (int)note.B) + "のピクセルを" + Num(note.Count) + "個納品";
        if (note.Kind == BondBalance.KindRgb)
        {
            string channel = note.R > 0 ? "R" : note.G > 0 ? "G" : "B";
            long amount = Largest(note.R, note.G, note.B);
            return channel + "を" + Num(amount) + "個納品";
        }
        string name = game != null ? game.BondCharacterName(note.CharacterId) : "";
        if (string.IsNullOrEmpty(name))
            name = "キャラ";
        return name + "を" + Num(note.Count) + "体納品";
    }

    string RequestLine(ControllerProduction game, string talkId, BondNote note)
    {
        string chara;
        string number;
        string color;
        string channel;
        string minute;
        NoteWords(game, note, out chara, out number, out color, out channel, out minute);
        string line = BondLines.Offer(talkId, note.Kind, chara, number, color, channel, minute);
        if (line.Length > 0)
            return line;
        return Ask(game, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId);
    }

    string DeclineText(ControllerProduction game, string talkId, BondNote note)
    {
        string chara;
        string number;
        string color;
        string channel;
        string minute;
        NoteWords(game, note, out chara, out number, out color, out channel, out minute);
        string line = BondDecline.Line(talkId, chara, number, color, channel, minute);
        if (line.Length > 0)
            return line;
        return "わかった";
    }

    static void NoteWords(ControllerProduction game, BondNote note, out string chara, out string number, out string color, out string channel, out string minute)
    {
        chara = "キャラ";
        number = "";
        color = "";
        channel = "";
        minute = "";
        if (note == null)
            return;
        if (game != null && note.CharacterId != 0)
        {
            string name = game.BondCharacterName(note.CharacterId);
            if (!string.IsNullOrEmpty(name))
                chara = name;
        }
        long amount = note.Kind == BondBalance.KindRgb ? Largest(note.R, note.G, note.B) : note.Count;
        number = Num(amount);
        color = BondBalance.ColorText((int)note.R, (int)note.G, (int)note.B);
        channel = note.R > 0 ? "R" : note.G > 0 ? "G" : note.B > 0 ? "B" : "";
        int difficulty = note.Level >= 1 && note.Level <= 4 ? note.Level : 1;
        minute = BondBalance.At(BondBalance.RequestMinutes, difficulty).ToString(CultureInfo.InvariantCulture);
    }

    string CompleteText(ControllerProduction game, string talkId, BondSlot slot)
    {
        if (slot == null)
            return "届いたよ";
        return CompleteLine(game, talkId, slot.Kind, slot.R, slot.G, slot.B, slot.Count, slot.CharacterId, slot.Minutes);
    }

    string CompleteNote(ControllerProduction game, string talkId, BondNote note)
    {
        if (note == null)
            return "届いたよ";
        return CompleteLine(game, talkId, note.Kind, note.R, note.G, note.B, note.Count, note.CharacterId, 0);
    }

    string CompleteLine(ControllerProduction game, string talkId, int kind, long r, long g, long b, long count, uint characterId, int minutes)
    {
        string chara = "キャラ";
        if (game != null && characterId != 0)
        {
            string name = game.BondCharacterName(characterId);
            if (!string.IsNullOrEmpty(name))
                chara = name;
        }
        long amount = kind == BondBalance.KindRgb ? Largest(r, g, b) : count;
        string channel = r > 0 ? "R" : g > 0 ? "G" : b > 0 ? "B" : "";
        string minute = minutes > 0 ? minutes.ToString(CultureInfo.InvariantCulture) : "";
        string line = BondComplete.Line(
            talkId,
            kind,
            chara,
            Num(amount),
            BondBalance.ColorText((int)r, (int)g, (int)b),
            channel,
            minute);
        if (line.Length > 0)
            return line;
        return "届いたよ";
    }

    string FailText(ControllerProduction game, string talkId, BondNote note)
    {
        string chara;
        string number;
        string color;
        string channel;
        string minute;
        NoteWords(game, note, out chara, out number, out color, out channel, out minute);
        string line = BondFail.Line(talkId, chara, number, color, channel, minute);
        if (line.Length > 0)
            return line;
        return "ごめんね";
    }

    string ThanksText(ControllerProduction game, string talkId, BondNote note)
    {
        if (note == null)
            return "ありがとう。";
        int difficulty = note.Level >= 1 && note.Level <= 4 ? note.Level : DifficultyFromAffection(note.Affection);
        string chara = "キャラ";
        if (game != null && note.CharacterId != 0)
        {
            string name = game.BondCharacterName(note.CharacterId);
            if (!string.IsNullOrEmpty(name))
                chara = name;
        }
        long amount = note.Kind == BondBalance.KindRgb ? Largest(note.R, note.G, note.B) : note.Count;
        string channel = note.R > 0 ? "R" : note.G > 0 ? "G" : note.B > 0 ? "B" : "";
        string minute = BondBalance.At(BondBalance.RequestMinutes, difficulty).ToString(CultureInfo.InvariantCulture);
        string affection = note.Affection > 0 ? note.Affection.ToString(CultureInfo.InvariantCulture) : "";
        string line = BondThanks.Line(
            talkId,
            difficulty,
            chara,
            Num(amount),
            BondBalance.ColorText((int)note.R, (int)note.G, (int)note.B),
            channel,
            minute,
            affection);
        if (line.Length > 0)
            return line;
        return "ありがとう。";
    }

    static int SlotDifficulty(BondSlot slot)
    {
        if (slot == null)
            return 1;
        if (slot.Level >= 1 && slot.Level <= 4)
            return slot.Level;
        int[] minutes = BondBalance.RequestMinutes;
        if (minutes != null)
        {
            for (int i = 0; i < minutes.Length; i++)
            {
                if (slot.Minutes == minutes[i] && minutes[i] > 0)
                    return i + 1;
            }
        }
        return DifficultyFromAffection(slot.AffectionGain);
    }

    static int DifficultyFromAffection(int affection)
    {
        int[] table = BondBalance.IncomingAffection;
        if (table != null)
        {
            for (int i = 0; i < table.Length; i++)
            {
                if (table[i] == affection && affection > 0)
                    return i + 1;
            }
        }
        return 1;
    }

    static string AffectionLine(int affection)
    {
        if (affection <= 0)
            return "";
        return "\n好感度 +" + affection.ToString(CultureInfo.InvariantCulture);
    }

    static string Have(ControllerProduction game, BondSlot slot)
    {
        long have;
        long need;
        if (!StockOf(game, slot, out have, out need))
            return "";
        return "（" + Num(have) + " / " + Num(need) + "）";
    }

    public bool ReadStock(ControllerProduction game, string talkId, out long have, out string line, out bool shortfall)
    {
        have = 0;
        line = "";
        shortfall = false;
        BondSlot slot = SlotOf(talkId);
        if (slot == null)
            return false;
        if (slot.State != BondBalance.StateOffered && slot.State != BondBalance.StateIncoming)
            return false;
        long need;
        if (!StockOf(game, slot, out have, out need))
            return false;
        line = "（" + Num(have) + " / " + Num(need) + "）";
        shortfall = have < need;
        return true;
    }

    static bool StockShort(ControllerProduction game, BondSlot slot)
    {
        long have;
        long need;
        if (!StockOf(game, slot, out have, out need))
            return false;
        return have < need;
    }

    static bool StockOf(ControllerProduction game, BondSlot slot, out long have, out long need)
    {
        have = 0;
        need = 0;
        if (game == null || slot == null)
            return false;
        if (slot.Kind == BondBalance.KindPixel)
        {
            have = game.BondPixels((int)slot.R, (int)slot.G, (int)slot.B);
            need = slot.Count;
            return true;
        }
        if (slot.Kind == BondBalance.KindRgb)
        {
            if (slot.R > 0)
            {
                have = AsLong(game.BondRgb(0));
                need = slot.R;
            }
            else if (slot.G > 0)
            {
                have = AsLong(game.BondRgb(1));
                need = slot.G;
            }
            else
            {
                have = AsLong(game.BondRgb(2));
                need = slot.B;
            }
            return true;
        }
        have = game.BondOwned(slot.CharacterId);
        need = slot.Count;
        return true;
    }

    static long AsLong(ulong value)
    {
        if (value > long.MaxValue)
            return long.MaxValue;
        return (long)value;
    }

    static string Ask(ControllerProduction game, int kind, long r, long g, long b, long count, uint characterId)
    {
        if (kind == BondBalance.KindPixel)
            return BondBalance.ColorText((int)r, (int)g, (int)b) + "のピクセルを" + Num(count) + "個";
        if (kind == BondBalance.KindRgb)
        {
            string text = "";
            if (r > 0)
                text = AppendPiece(text, "Rを" + Num(r));
            if (g > 0)
                text = AppendPiece(text, "Gを" + Num(g));
            if (b > 0)
                text = AppendPiece(text, "Bを" + Num(b));
            if (text.Length == 0)
                return "RGB";
            return text;
        }
        string name = game != null ? game.BondCharacterName(characterId) : "キャラ";
        if (string.IsNullOrEmpty(name))
            name = "キャラ";
        return name + "を" + Num(count) + "体";
    }

    static string AppendPiece(string text, string piece)
    {
        if (text.Length == 0)
            return piece;
        return text + "、" + piece;
    }

    static long Largest(long r, long g, long b)
    {
        long value = r;
        if (g > value)
            value = g;
        if (b > value)
            value = b;
        if (value < 1)
            return 1;
        return value;
    }

    static int Positive(int points)
    {
        if (points < 0)
            return 0;
        return points;
    }

    static string Num(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    static long LongAt(string[] values, int index)
    {
        if (values == null || index < 0 || index >= values.Length)
            return 0;
        long number;
        if (!long.TryParse(values[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            return 0;
        return number;
    }

    static bool TryTalk(string key, string prefix, out string talkId)
    {
        talkId = "";
        string head = prefix + "[";
        if (string.IsNullOrEmpty(key) || !key.StartsWith(head) || !key.EndsWith("]"))
            return false;
        talkId = key.Substring(head.Length, key.Length - head.Length - 1);
        return BondBalance.IsTalk(talkId);
    }

    void WriteSlot(StreamWriter sw, string talkId, BondSlot slot)
    {
        sw.Write("BondSlot[");
        sw.Write(talkId);
        sw.Write("],");
        sw.Write(Num(slot.State));
        sw.Write(",");
        sw.Write(Num(slot.Serial));
        sw.Write(",");
        sw.Write(Num(slot.TemplateId));
        sw.Write(",");
        sw.Write(Num(slot.Kind));
        sw.Write(",");
        sw.Write(Num(slot.Pool));
        sw.Write(",");
        sw.Write(Num(slot.R));
        sw.Write(",");
        sw.Write(Num(slot.G));
        sw.Write(",");
        sw.Write(Num(slot.B));
        sw.Write(",");
        sw.Write(Num(slot.Count));
        sw.Write(",");
        sw.Write(Num(slot.CharacterId));
        sw.Write(",");
        sw.Write(Num(slot.AcceptUnixMs));
        sw.Write(",");
        sw.Write(Num(slot.DueUnixMs));
        sw.Write(",");
        sw.Write(Num(slot.Success));
        sw.Write(",");
        sw.Write(Num(slot.AffectionGain));
        sw.Write(",");
        sw.Write(Num(slot.Granted));
        sw.Write(",");
        sw.Write(Num(slot.Minutes));
        sw.Write(",");
        sw.Write(Num(slot.Chance));
        sw.Write(",");
        sw.Write(Num(slot.Level));
        sw.WriteLine();
    }

    void WriteNote(StreamWriter sw, string talkId, BondNote note)
    {
        sw.Write("BondNote[");
        sw.Write(talkId);
        sw.Write("],");
        sw.Write(Num(note.Serial));
        sw.Write(",");
        sw.Write(Num(note.Phase));
        sw.Write(",");
        sw.Write(Num(note.Kind));
        sw.Write(",");
        sw.Write(Num(note.R));
        sw.Write(",");
        sw.Write(Num(note.G));
        sw.Write(",");
        sw.Write(Num(note.B));
        sw.Write(",");
        sw.Write(Num(note.Count));
        sw.Write(",");
        sw.Write(Num(note.CharacterId));
        sw.Write(",");
        sw.Write(Num(note.Affection));
        sw.Write(",");
        sw.Write(Num(note.Seen));
        sw.Write(",");
        sw.Write(Num(note.Level));
        sw.WriteLine();
    }

    void ReadSlot(string talkId, string[] values)
    {
        int state = (int)LongAt(values, 1);
        int kind = (int)LongAt(values, 4);
        long count = LongAt(values, 9);
        long r = LongAt(values, 6);
        long g = LongAt(values, 7);
        long b = LongAt(values, 8);
        if (state != BondBalance.StateOffered && state != BondBalance.StateIncoming && state != BondBalance.StateOutgoing && state != BondBalance.StateReady)
            return;
        if (kind < BondBalance.KindPixel || kind > BondBalance.KindCharacter)
            return;
        if (kind == BondBalance.KindRgb)
        {
            if (r <= 0 && g <= 0 && b <= 0)
                return;
        }
        else if (count <= 0)
        {
            return;
        }
        long characterId = LongAt(values, 10);
        if (kind == BondBalance.KindCharacter && characterId <= 0)
            return;
        BondSlot slot = new BondSlot();
        slot.State = state;
        slot.Serial = LongAt(values, 2);
        slot.TemplateId = (int)LongAt(values, 3);
        slot.Kind = kind;
        slot.Pool = (int)LongAt(values, 5);
        slot.R = r > 0 ? r : 0;
        slot.G = g > 0 ? g : 0;
        slot.B = b > 0 ? b : 0;
        slot.Count = count > 0 ? count : 0;
        slot.CharacterId = characterId > 0 ? (uint)characterId : 0;
        slot.AcceptUnixMs = LongAt(values, 11);
        slot.DueUnixMs = LongAt(values, 12);
        int success = (int)LongAt(values, 13);
        if (success < -1)
            success = -1;
        if (success > 1)
            success = 1;
        slot.Success = success;
        int affection = (int)LongAt(values, 14);
        slot.AffectionGain = affection > 0 ? affection : 0;
        slot.Granted = LongAt(values, 15) != 0 ? 1 : 0;
        int minutes = (int)LongAt(values, 16);
        slot.Minutes = minutes > 0 ? minutes : 0;
        int chance = (int)LongAt(values, 17);
        if (chance < 0)
            chance = 0;
        if (chance > 100)
            chance = 100;
        slot.Chance = chance;
        int level = (int)LongAt(values, 18);
        slot.Level = level >= 1 && level <= 4 ? level : 0;
        if (slot.Serial > Serial)
            Serial = slot.Serial;
        _slots[talkId] = slot;
    }

    void ReadNote(string talkId, string[] values)
    {
        int phase = (int)LongAt(values, 2);
        if (phase < BondBalance.PhaseDeclined || phase > BondBalance.PhaseFavorSuccess)
            return;
        List<BondNote> notes;
        if (!_notes.TryGetValue(talkId, out notes) || notes == null)
        {
            notes = new List<BondNote>();
            _notes[talkId] = notes;
        }
        if (notes.Count >= BondBalance.NoteCap)
            return;
        BondNote note = new BondNote();
        note.Serial = LongAt(values, 1);
        note.Phase = phase;
        note.Kind = (int)LongAt(values, 3);
        note.R = LongAt(values, 4);
        note.G = LongAt(values, 5);
        note.B = LongAt(values, 6);
        note.Count = LongAt(values, 7);
        long characterId = LongAt(values, 8);
        note.CharacterId = characterId > 0 ? (uint)characterId : 0;
        int affection = (int)LongAt(values, 9);
        note.Affection = affection > 0 ? affection : 0;
        note.Seen = LongAt(values, 10) != 0 ? 1 : 0;
        int level = (int)LongAt(values, 11);
        note.Level = level >= 1 && level <= 4 ? level : 0;
        if (note.Serial > Serial)
            Serial = note.Serial;
        notes.Add(note);
    }
}
