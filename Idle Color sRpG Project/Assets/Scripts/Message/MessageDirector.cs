using System;
using System.Collections.Generic;

// 届いた順を足す。同じ番号は何度呼んでも一度しか入らない。所持は変えない。
// メッセージ画面を開いているあいだは、見ているトークの途中待ちのまとまり以外を足さない。
public sealed class MessageDirector
{
    readonly ControllerProduction _game;
    readonly MessageSave _save = new MessageSave();
    bool _busy;

    public MessageDirector(ControllerProduction game)
    {
        _game = game;
    }

    public MessageSave Save
    {
        get { return _save; }
    }

    public bool Busy
    {
        get { return _busy; }
    }

    public bool CatchUp()
    {
        return CatchUp("");
    }

    // releaseTalkId のトークは、画面を開いていてもまとまりを足す。送った返信や受け取りに使う。
    bool CatchUp(string releaseTalkId)
    {
        bool added = false;
        bool boardOpen = _game != null && _game.MessageBoardIsOpen();
        string viewing = _game != null ? _game.ViewingMessageTalkId() : "";
        MessageTalk[] talks = MessageScripts.All;
        if (talks == null)
            return false;
        for (int i = 0; i < talks.Length; i++)
            added |= CatchUpTalk(talks[i], boardOpen, viewing, releaseTalkId);
        return added;
    }

    public bool AnyVisible()
    {
        if (_game != null && _game.StoryUnclaimedPages() > 0)
            return true;
        MessageFace[] faces = MessageRoster.All;
        if (faces == null)
            return false;
        for (int i = 0; i < faces.Length; i++)
        {
            MessageFace face = faces[i];
            if (face == null || !face.Listed || MessageScripts.Find(face.Id) == null)
                continue;
            if (Save.OrderOf(face.Id).Count > 0 || Save.PendingOf(face.Id).Count > 0)
                return true;
            if (_game != null && _game.BondShowsTalk(face.Id))
                return true;
        }
        return false;
    }

    public int BadgeCount()
    {
        int count = 0;
        MessageFace[] faces = MessageRoster.All;
        if (faces == null)
            return 0;
        for (int i = 0; i < faces.Length; i++)
        {
            MessageFace face = faces[i];
            if (face == null || !face.Listed || MessageScripts.Find(face.Id) == null)
                continue;
            if (IsUnread(face.Id))
                count++;
            count += Save.PendingOf(face.Id).Count;
            if (_game != null && _game.BondUnread(face.Id))
                count++;
        }
        if (_game != null && _game.StoryUnclaimedPages() > 0)
        {
            bool counted = IsUnread(StoryState.PresentTalkId) || Save.PendingOf(StoryState.PresentTalkId).Count > 0;
            if (!counted)
                count++;
        }
        return count;
    }

    public List<TalkRow> Rows()
    {
        List<TalkRow> rows = new List<TalkRow>();
        MessageFace[] faces = MessageRoster.All;
        if (faces == null)
            return rows;
        for (int i = 0; i < faces.Length; i++)
        {
            MessageFace face = faces[i];
            if (face == null || !face.Listed || MessageScripts.Find(face.Id) == null)
                continue;
            List<int> order = Save.OrderOf(face.Id);
            List<int> pending = Save.PendingOf(face.Id);
            bool storyReward = _game != null && face.Id == StoryState.PresentTalkId && _game.StoryUnclaimedPages() > 0;
            bool bond = _game != null && _game.BondShowsTalk(face.Id);
            if (order.Count == 0 && pending.Count == 0 && !storyReward && !bond)
                continue;
            MessageTalk talk = MessageScripts.Find(face.Id);
            TalkRow row = new TalkRow();
            row.TalkId = face.Id;
            row.Name = face.Name;
            row.IconFile = face.IconFile;
            row.Unread = IsUnread(face.Id);
            if (_game != null && _game.BondUnread(face.Id))
                row.Unread = true;
            row.Roster = rows.Count;
            row.Fresh = Save.ActivityOf(face.Id);
            if (_game != null)
            {
                long bondFresh = _game.BondFreshness(face.Id);
                if (bondFresh > row.Fresh)
                    row.Fresh = bondFresh;
            }
            string preview = "";
            for (int n = order.Count - 1; n >= 0; n--)
            {
                preview = PreviewOf(talk, order[n]);
                if (preview.Length == 0)
                    continue;
                break;
            }
            bool bondFirst = _game != null && (_game.BondHasActive(face.Id) || _game.BondUnread(face.Id) || _game.BondShowsThanks(face.Id) || _game.BondShowsDecline(face.Id) || _game.BondShowsReceived(face.Id) || _game.BondShowsFailed(face.Id));
            if (bondFirst)
            {
                string bondPreview = _game.BondPreview(face.Id);
                if (bondPreview.Length > 0)
                    preview = bondPreview;
            }
            else if (preview.Length == 0 && bond)
                preview = _game.BondPreview(face.Id);
            if (preview.Length == 0 && pending.Count > 0)
            {
                MessageOffer pendingOffer = FindOffer(talk, face.Id, pending[0]);
                if (pendingOffer != null)
                    preview = pendingOffer.Prompt ?? "";
            }
            if (preview.Length == 0 && pending.Count == 0 && !storyReward && !bond)
                continue;
            row.Preview = preview;
            List<OfferRow> offers = Offers(face.Id);
            for (int p = 0; p < offers.Count; p++)
                row.Offers.Add(offers[p]);
            rows.Add(row);
        }
        rows.Sort(CompareRows);
        return rows;
    }

    static int CompareRows(TalkRow left, TalkRow right)
    {
        int fresh = right.Fresh.CompareTo(left.Fresh);
        if (fresh != 0)
            return fresh;
        return left.Roster - right.Roster;
    }

    public List<OfferRow> Offers(string talkId)
    {
        List<OfferRow> rows = new List<OfferRow>();
        MessageTalk talk = MessageScripts.Find(talkId);
        List<int> pending = Save.PendingOf(talkId);
        List<int> done = Save.DoneOf(talkId);
        for (int p = 0; p < pending.Count; p++)
            AddOfferRow(rows, talk, talkId, pending[p], false);
        for (int d = 0; d < done.Count; d++)
            AddOfferRow(rows, talk, talkId, done[d], true);
        return rows;
    }

    void AddOfferRow(List<OfferRow> rows, MessageTalk talk, string talkId, int offerId, bool accepted)
    {
        MessageOffer offer = FindOffer(talk, talkId, offerId);
        if (offer == null)
            return;
        OfferRow item = new OfferRow();
        item.TalkId = talkId;
        item.OfferId = offer.Id;
        item.Prompt = DisplayHoldPrompt(offer.Prompt);
        item.Detail = _game != null ? _game.MessageGiftDetail(offer.Gifts) : "";
        bool hold = Save.FindHold(offerId) != null && talkId == StoryState.PresentTalkId;
        if (hold)
        {
            item.Warning = _game != null ? _game.GachaHoldWarning(offer.Gifts) : "";
            item.AcceptLabel = "受け取る";
        }
        else
            item.Warning = _game != null ? _game.MessageGiftWarning(offer.Gifts) : "";
        item.Accepted = accepted;
        item.Received = offer.Received ?? "";
        if (offer.Hook != null)
        {
            for (int i = 0; i < offer.Hook.Length; i++)
            {
                if (offer.Hook[i] == null)
                    continue;
                item.HookId = offer.Hook[i].Id;
                break;
            }
        }
        rows.Add(item);
    }

    public List<ThreadLine> Thread(string talkId)
    {
        List<ThreadLine> lines = new List<ThreadLine>();
        MessageTalk talk = MessageScripts.Find(talkId);
        List<int> order = Save.OrderOf(talkId);
        for (int i = 0; i < order.Count; i++)
            lines.Add(BuildLine(talk, talkId, order[i]));
        return lines;
    }

    public SendPrompt Prompt(string talkId)
    {
        SendPrompt prompt = new SendPrompt();
        MessageQuest quest = ReadyQuest(talkId);
        if (quest == null)
            return prompt;
        prompt.Text = string.IsNullOrEmpty(quest.SendText) ? "メッセージ" : quest.SendText;
        prompt.Enabled = true;
        prompt.Warning = _game.MessageGiftWarning(quest.Reward);
        prompt.QuestId = quest.Id;
        return prompt;
    }

    public bool TryAccept(string talkId, int offerId)
    {
        if (_busy || _game == null)
            return false;
        MessageTalk talk = MessageScripts.Find(talkId);
        MessageOffer offer = FindOffer(talk, talkId, offerId);
        if (offer == null || !Save.Has(Save.PendingOf(talkId), offerId) || Save.Has(Save.DoneOf(talkId), offerId))
            return false;
        _busy = true;
        MessageMoment moment = _game.CaptureMessageMoment(offer.Gifts, null);
        try
        {
            bool hold = talkId == StoryState.PresentTalkId && Save.FindHold(offerId) != null;
            if (hold)
            {
                MessageGift[] rest = _game.ApplyGachaHoldGifts(offer.Gifts);
                if (rest == null || rest.Length == 0)
                {
                    Save.PendingOf(talkId).Remove(offerId);
                    if (!Save.Has(Save.DoneOf(talkId), offerId))
                        Save.DoneOf(talkId).Add(offerId);
                }
                else
                    Save.SetHoldGifts(offerId, rest);
            }
            else
            {
                _game.MessageApply(offer.Gifts);
                AppendHook(talkId, offer);
                Save.PendingOf(talkId).Remove(offerId);
                if (!Save.Has(Save.DoneOf(talkId), offerId))
                    Save.DoneOf(talkId).Add(offerId);
            }
            CatchUp(talkId);
            if (!_game.SaveGame())
            {
                _game.RestoreMessageMoment(moment);
                return false;
            }
            _game.RefreshAfterMessage();
            return true;
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogError("メッセージの受け取りに失敗しました。 " + exception.Message);
            _game.RestoreMessageMoment(moment);
            return false;
        }
        finally
        {
            _busy = false;
        }
    }

    public bool TrySend(string talkId)
    {
        if (_busy || _game == null)
            return false;
        MessageQuest quest = ReadyQuest(talkId);
        if (quest == null)
            return false;
        _busy = true;
        MessageMoment moment = _game.CaptureMessageMoment(quest.Reward, quest.Costs);
        try
        {
            _game.MessagePay(quest.Costs);
            _game.MessageApply(quest.Reward);
            AppendId(Save.OrderOf(talkId), quest.SendId);
            MessageQuestState state = Save.QuestOf(quest.Id);
            state.Sent = true;
            CatchUp(talkId);
            if (!_game.SaveGame())
            {
                _game.RestoreMessageMoment(moment);
                return false;
            }
            _game.RefreshAfterMessage();
            return true;
        }
        catch (Exception exception)
        {
            UnityEngine.Debug.LogError("メッセージの送信に失敗しました。 " + exception.Message);
            _game.RestoreMessageMoment(moment);
            return false;
        }
        finally
        {
            _busy = false;
        }
    }

    public void MarkRead(string talkId)
    {
        List<int> order = Save.OrderOf(talkId);
        if (order.Count == 0)
            return;
        Save.ReadId[talkId] = order[order.Count - 1];
    }

    public bool IsUnread(string talkId)
    {
        List<int> order = Save.OrderOf(talkId);
        int read = Save.ReadOf(talkId);
        int readIndex = order.IndexOf(read);
        if (read == 0 || readIndex < 0)
            return order.Count > 0;
        return readIndex < order.Count - 1;
    }

    bool CatchUpTalk(MessageTalk talk, bool boardOpen, string viewingTalkId, string releaseTalkId)
    {
        if (talk == null)
            return false;
        bool released = !string.IsNullOrEmpty(releaseTalkId) && talk.Id == releaseTalkId;
        bool pause = boardOpen && !released;
        bool allowPaced = !string.IsNullOrEmpty(viewingTalkId) && talk.Id == viewingTalkId;
        bool added = false;
        for (int i = 0; i < talk.Blocks.Length; i++)
        {
            MessageChapterBlock chapterBlock = talk.Blocks[i] as MessageChapterBlock;
            if (chapterBlock != null && chapterBlock.Chapter != null)
            {
                added |= CatchUpChapter(talk, chapterBlock.Chapter, pause, allowPaced);
                continue;
            }
            MessageOfferBlock offerBlock = talk.Blocks[i] as MessageOfferBlock;
            if (offerBlock != null && offerBlock.Offer != null)
                added |= CatchUpOffer(talk, offerBlock.Offer, pause);
        }
        return added;
    }

    bool CatchUpChapter(MessageTalk talk, MessageChapter chapter, bool pause, bool allowPaced)
    {
        if (chapter.Lines == null || chapter.Lines.Length == 0)
            return false;
        if (ChapterPresent(talk.Id, chapter))
            return false;
        if (pause && !(allowPaced && chapter.ArriveWhileOpen))
            return false;
        if (!chapter.Independent && !EarlierChaptersPresent(talk, chapter))
            return false;
        if (!MessageRules.MeetAll(chapter.When, _game, _save, null, false))
            return false;
        List<int> order = Save.OrderOf(talk.Id);
        for (int i = 0; i < chapter.Lines.Length; i++)
        {
            MessageLine line = chapter.Lines[i];
            if (line == null)
                continue;
            AppendId(order, line.Id);
            if (line.Kind == MessageLineKind.Quest)
            {
                MessageQuest quest = talk.FindQuest(line.QuestId);
                if (quest != null && quest.FromNow)
                    MessageRules.CaptureBaselines(quest, Save.QuestOf(quest.Id), _game, _save);
            }
        }
        NoteFresh(talk.Id);
        return true;
    }

    bool CatchUpOffer(MessageTalk talk, MessageOffer offer, bool pause)
    {
        if (Save.Has(Save.DoneOf(talk.Id), offer.Id))
        {
            if (pause)
                return false;
            List<int> order = Save.OrderOf(talk.Id);
            int before = order.Count;
            AppendHook(talk.Id, offer);
            if (order.Count == before)
                return false;
            NoteFresh(talk.Id);
            return true;
        }
        if (Save.Has(Save.PendingOf(talk.Id), offer.Id))
            return false;
        if (pause)
            return false;
        if (offer.When == null || offer.When.Length == 0)
            return false;
        if (!MessageRules.MeetAll(offer.When, _game, _save, null, false))
            return false;
        Save.PendingOf(talk.Id).Add(offer.Id);
        NoteFresh(talk.Id);
        return true;
    }

    bool EarlierChaptersPresent(MessageTalk talk, MessageChapter chapter)
    {
        for (int i = 0; i < talk.Blocks.Length; i++)
        {
            MessageChapterBlock block = talk.Blocks[i] as MessageChapterBlock;
            if (block == null || block.Chapter == null)
                continue;
            if (block.Chapter == chapter)
                return true;
            if (!ChapterPresent(talk.Id, block.Chapter))
                return false;
        }
        return true;
    }

    bool ChapterPresent(string talkId, MessageChapter chapter)
    {
        if (chapter == null || chapter.Lines == null)
            return false;
        List<int> order = Save.OrderOf(talkId);
        for (int i = 0; i < chapter.Lines.Length; i++)
        {
            if (chapter.Lines[i] != null && order.Contains(chapter.Lines[i].Id))
                return true;
        }
        return false;
    }

    MessageQuest ReadyQuest(string talkId)
    {
        MessageTalk talk = MessageScripts.Find(talkId);
        if (talk == null)
            return null;
        MessageQuest composer = ReadyComposer(talk);
        if (composer != null)
            return composer;
        List<int> order = Save.OrderOf(talkId);
        for (int i = 0; i < order.Count; i++)
        {
            MessageQuest quest = talk.FindQuestByPlate(order[i]);
            if (quest == null || Save.QuestOf(quest.Id).Sent)
                continue;
            MessageQuestState state = Save.QuestOf(quest.Id);
            if (!MessageRules.MeetAll(quest.When, _game, _save, state, quest.FromNow))
                continue;
            if (!_game.MessageCanPay(quest.Costs))
                continue;
            return quest;
        }
        return null;
    }

    // プレート番号0は、会話にカードを出さず送信欄だけ使う。
    MessageQuest ReadyComposer(MessageTalk talk)
    {
        if (talk.Quests == null)
            return null;
        for (int i = 0; i < talk.Quests.Length; i++)
        {
            MessageQuest quest = talk.Quests[i];
            if (quest == null || quest.PlateId != 0)
                continue;
            if (Save.QuestOf(quest.Id).Sent)
                continue;
            MessageQuestState state = Save.QuestOf(quest.Id);
            if (!MessageRules.MeetAll(quest.When, _game, _save, state, quest.FromNow))
                continue;
            if (!_game.MessageCanPay(quest.Costs))
                continue;
            return quest;
        }
        return null;
    }

    ThreadLine BuildLine(MessageTalk talk, string talkId, int lineId)
    {
        ThreadLine view = new ThreadLine();
        view.LineId = lineId;
        string storyText = _game != null && _game.Story != null ? _game.Story.MailText(lineId) : null;
        if (storyText != null)
        {
            view.Kind = MessageLineKind.Text;
            view.FromPlayer = false;
            view.SpeakerId = StoryState.PresentTalkId;
            view.Text = storyText;
            MessageFace present = MessageRoster.Find(StoryState.PresentTalkId);
            if (present != null)
            {
                view.SpeakerName = present.Name;
                view.IconFile = present.IconFile;
            }
            return view;
        }
        MessageQuest sendQuest = talk != null ? talk.FindQuestBySend(lineId) : null;
        if (sendQuest != null)
        {
            view.Kind = MessageLineKind.Text;
            view.FromPlayer = true;
            view.Text = sendQuest.SendText;
            return view;
        }
        MessageLine line = FindLine(talk, lineId);
        if (line == null)
        {
            view.Kind = MessageLineKind.Text;
            view.Text = "";
            return view;
        }
        view.Kind = line.Kind;
        view.FromPlayer = line.FromPlayer;
        view.SpeakerId = line.SpeakerId;
        view.QuestId = line.QuestId;
        MessageFace speaker = MessageRoster.Find(line.SpeakerId);
        if (speaker != null)
        {
            view.SpeakerName = speaker.Name;
            view.IconFile = speaker.IconFile;
        }
        if (line.Kind == MessageLineKind.Quest)
        {
            MessageQuest quest = talk != null ? talk.FindQuest(line.QuestId) : null;
            view.Text = PlateText(quest);
            view.QuestOpen = quest != null && !Save.QuestOf(quest.Id).Sent;
            view.QuestId = line.QuestId;
            return view;
        }
        view.Text = line.Body;
        return view;
    }

    string PlateText(MessageQuest quest)
    {
        if (quest == null)
            return "";
        MessageQuestState state = Save.QuestOf(quest.Id);
        string text = quest.Title;
        if (quest.When != null)
        {
            for (int i = 0; i < quest.When.Length; i++)
            {
                string progress = MessageRules.ProgressText(quest.When[i], _game, _save, state, quest.FromNow, i);
                if (progress.Length > 0)
                    text += "\n" + progress;
            }
        }
        if (quest.Costs != null && quest.Costs.Length > 0)
            text += "\n" + _game.MessageCostDetail(quest.Costs, state.Sent);
        if (state.Sent)
            text += "\n送信済み";
        return text;
    }

    string PreviewOf(MessageTalk talk, int lineId)
    {
        string storyText = _game != null && _game.Story != null ? _game.Story.MailText(lineId) : null;
        if (storyText != null)
            return MessageRules.Short(storyText);
        if (talk != null)
        {
            MessageQuest send = talk.FindQuestBySend(lineId);
            if (send != null)
                return MessageRules.Short(send.SendText);
        }
        MessageLine line = FindLine(talk, lineId);
        MessageQuest quest = line != null && line.Kind == MessageLineKind.Quest && talk != null ? talk.FindQuest(line.QuestId) : null;
        return MessageRules.Preview(talk, line, quest);
    }

    static MessageLine FindLine(MessageTalk talk, int lineId)
    {
        if (talk == null)
            return null;
        for (int i = 0; i < talk.Blocks.Length; i++)
        {
            MessageChapterBlock chapter = talk.Blocks[i] as MessageChapterBlock;
            if (chapter != null && chapter.Chapter != null)
            {
                MessageLine found = FindIn(chapter.Chapter.Lines, lineId);
                if (found != null)
                    return found;
            }
            MessageOfferBlock offer = talk.Blocks[i] as MessageOfferBlock;
            if (offer != null && offer.Offer != null)
            {
                MessageLine found = FindIn(offer.Offer.Hook, lineId);
                if (found != null)
                    return found;
            }
        }
        return null;
    }

    static MessageLine FindIn(MessageLine[] lines, int lineId)
    {
        if (lines == null)
            return null;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] != null && lines[i].Id == lineId)
                return lines[i];
        }
        return null;
    }

    public void HoldGachaOverflow(string prompt, MessageGift[] gifts)
    {
        if (gifts == null || gifts.Length == 0)
            return;
        int id = Save.NextHoldId;
        if (id < 200001)
            id = 200001;
        Save.NextHoldId = id + 1;
        GachaHoldPresent hold = Save.HoldOf(id);
        hold.Prompt = string.IsNullOrEmpty(prompt) ? "抽選結果の素材です。最大値超過のため受取を保留しています。" : prompt;
        hold.Gifts = gifts;
        List<int> pending = Save.PendingOf(StoryState.PresentTalkId);
        if (!Save.Has(pending, id))
            pending.Add(id);
        NoteFresh(StoryState.PresentTalkId);
    }

    MessageOffer FindOffer(MessageTalk talk, string talkId, int offerId)
    {
        if (talk != null)
        {
            for (int i = 0; i < talk.Blocks.Length; i++)
            {
                MessageOfferBlock block = talk.Blocks[i] as MessageOfferBlock;
                if (block != null && block.Offer != null && block.Offer.Id == offerId)
                    return block.Offer;
            }
        }
        if (talkId != StoryState.PresentTalkId)
            return null;
        GachaHoldPresent hold = Save.FindHold(offerId);
        return hold != null ? hold.ToOffer() : null;
    }

    static string DisplayHoldPrompt(string prompt)
    {
        if (string.IsNullOrEmpty(prompt))
            return "";
        const string mark = "です。最大値超過のため受取を保留しています。";
        int at = prompt.IndexOf(mark, StringComparison.Ordinal);
        if (at < 0)
            return prompt;
        return prompt.Substring(0, at + 3) + "\n" + prompt.Substring(at + 3);
    }

    void AppendHook(string talkId, MessageOffer offer)
    {
        if (offer == null || offer.Hook == null)
            return;
        List<int> order = Save.OrderOf(talkId);
        for (int i = 0; i < offer.Hook.Length; i++)
        {
            if (offer.Hook[i] != null)
                AppendId(order, offer.Hook[i].Id);
        }
    }

    static void AppendId(List<int> order, int id)
    {
        if (order == null || order.Contains(id))
            return;
        order.Add(id);
    }

    void NoteFresh(string talkId)
    {
        Save.Touch(talkId, HospitalState.NowUnixMs());
    }

    public bool NoteBoardClosed()
    {
        if (Save.GateOf(MessageScripts.AfterTastyGate) != 0)
            return false;
        if (!LineWasRead("itsumen", MessageScripts.TastyStampLine))
            return false;
        Save.SetGate(MessageScripts.AfterTastyGate, 1);
        if (TargetFloorAlreadyCleared())
            Save.SetGate(MessageScripts.AfterTastyGate, 2);
        return true;
    }

    bool TargetFloorAlreadyCleared()
    {
        if (_game == null)
            return false;
        return _game.GetHighestClearedBattleFloor(2) >= 1
            || _game.GetHighestClearedBattleFloor(1) >= 230;
    }

    public void NoteFloorCleared(int stage, int floor)
    {
        if (Save.GateOf(MessageScripts.AfterTastyGate) != 1)
            return;
        bool match = (stage == 2 && floor == 1) || (stage == 1 && floor == 230);
        if (!match)
            return;
        Save.SetGate(MessageScripts.AfterTastyGate, 2);
    }

    bool LineWasRead(string talkId, int lineId)
    {
        List<int> order = Save.OrderOf(talkId);
        int index = order.IndexOf(lineId);
        if (index < 0)
            return false;
        int readIndex = order.IndexOf(Save.ReadOf(talkId));
        return readIndex >= index;
    }
}
