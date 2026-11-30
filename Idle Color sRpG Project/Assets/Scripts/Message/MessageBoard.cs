using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// メッセージの一覧とトーク。判定は MessageDirector に任せる。
public sealed class MessageBoard
{
    const float Header = 96f;
    const float InputBar = 120f;

    ControllerProduction _game;
    Font _font;
    GameObject _root;
    GameObject _listPage;
    GameObject _talkPage;
    RectTransform _listContent;
    RectTransform _talkContent;
    ScrollRect _talkScroll;
    Text _talkTitle;
    Image _talkIcon;
    Text _inputText;
    Text _inputWarning;
    Button _send;
    Text _sendLabel;
    RectTransform _inputField;
    Button _jumpTop;
    Button _jumpBottom;
    string _talkId = "";
    int _newAfterLineId;
    readonly List<PlateView> _plates = new List<PlateView>();
    readonly List<int> _heldLineIds = new List<int>();
    GameObject _typingRow;
    readonly Text[] _typingDots = new Text[3];
    Text _typingName;
    float _typingUntil;
    float _typingStepAt;
    int _typingPhase;
    int _guidePhase;
    float _guideUntil;
    int _ownPhase;
    int _ownLineId;
    int _ownCount;
    string _ownText = "";
    float _ownUntil;

    public bool IsOpen
    {
        get { return _root != null && _root.activeSelf; }
    }

    public bool TalkOpen
    {
        get { return IsOpen && _talkPage != null && _talkPage.activeSelf; }
    }

    public string OpenTalkId
    {
        get { return TalkOpen ? _talkId : ""; }
    }

    public void Build(Transform parent, Font font, ControllerProduction game)
    {
        _font = font;
        _game = game;
        _root = new GameObject("PanelMessage", typeof(RectTransform), typeof(Image));
        _root.transform.SetParent(parent, false);
        _root.GetComponent<Image>().color = new Color(0.93f, 0.94f, 0.96f, 1f);
        RectTransform rootRect = _root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.1f, 0.1f);
        rootRect.anchorMax = new Vector2(0.9f, 0.9f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        BuildList();
        BuildTalk();
        _root.SetActive(false);
    }

    public void Open()
    {
        if (_root == null || _game == null)
            return;
        _game.RefreshMessages();
        _game.SaveMessagesIfNeeded();
        _root.SetActive(true);
        Transform overlay = _root.transform.parent;
        if (overlay != null)
            overlay.SetAsLastSibling();
        _root.transform.SetAsLastSibling();
        ShowList();
    }

    public void Close()
    {
        ClearTyping();
        _newAfterLineId = 0;
        bool noted = _game != null && _game.Messages != null && _game.Messages.NoteBoardClosed();
        if (_root != null)
            _root.SetActive(false);
        _talkId = "";
        if (_game == null)
            return;
        _game.RefreshMessages();
        if (noted)
            _game.NoteMessageRead();
        else
            _game.SaveMessagesIfNeeded();
    }

    public void Refresh()
    {
        if (_root == null || !_root.activeSelf || _game == null || _game.Messages == null)
            return;
        if (_talkPage != null && _talkPage.activeSelf)
        {
            TakeUnreadCut();
            FillTalk();
        }
        FillList();
    }

    void BuildList()
    {
        _listPage = new GameObject("PageMessageList", typeof(RectTransform));
        _listPage.transform.SetParent(_root.transform, false);
        Stretch(_listPage.GetComponent<RectTransform>());

        Text title = CreateText("TextMessageTitle", _listPage.transform, 35, TextAnchor.MiddleCenter);
        title.text = "メッセージ";
        title.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        PlaceTop(title.rectTransform, 16f, 0f, 360f, 56f);

        Button close = CreateButton("ButtonMessageClose", _listPage.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        RectTransform closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-16f, -12f);
        closeRect.sizeDelta = new Vector2(140f, 64f);
        close.onClick.AddListener(Close);

        _listContent = CreateScroll("ScrollMessageList", _listPage.transform, 88f, 16f);
    }

    void BuildTalk()
    {
        _talkPage = new GameObject("PageMessageTalk", typeof(RectTransform), typeof(Image));
        _talkPage.transform.SetParent(_root.transform, false);
        _talkPage.GetComponent<Image>().color = new Color(0.62f, 0.76f, 0.90f, 1f);
        Stretch(_talkPage.GetComponent<RectTransform>());

        Image header = CreateImage("ImageMessageTalkHeader", _talkPage.transform, new Color(0.16f, 0.20f, 0.28f, 1f));
        RectTransform headerRect = header.rectTransform;
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.sizeDelta = new Vector2(0f, Header);
        headerRect.anchoredPosition = Vector2.zero;

        Button back = CreateButton("ButtonMessageBack", header.transform, "戻る", new Color(0.30f, 0.34f, 0.42f, 1f));
        RectTransform backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0f, 0.5f);
        backRect.anchorMax = new Vector2(0f, 0.5f);
        backRect.pivot = new Vector2(0f, 0.5f);
        backRect.anchoredPosition = new Vector2(16f, 0f);
        backRect.sizeDelta = new Vector2(120f, 64f);
        back.onClick.AddListener(ShowList);

        _talkIcon = CreateImage("ImageMessageTalkIcon", header.transform, Color.white);
        _talkIcon.sprite = MessageImages.Circle();
        RectTransform iconRect = _talkIcon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(152f, 0f);
        iconRect.sizeDelta = new Vector2(83f, 83f);

        _talkTitle = CreateText("TextMessageTalkTitle", header.transform, 31, TextAnchor.MiddleLeft);
        _talkTitle.color = Color.white;
        RectTransform titleRect = _talkTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(251f, 0f);
        titleRect.offsetMax = new Vector2(-16f, 0f);

        _jumpTop = CreateButton("ButtonMessageQuestAbove", _talkPage.transform, "未処理のトーククエストがあります", new Color(0.95f, 0.86f, 0.45f, 1f));
        PlaceBand(_jumpTop.GetComponent<RectTransform>(), true);
        Text topLabel = _jumpTop.GetComponentInChildren<Text>();
        if (topLabel != null)
        {
            topLabel.color = new Color(0.2f, 0.16f, 0.05f, 1f);
            topLabel.fontSize = 25;
        }
        _jumpTop.onClick.AddListener(() => FocusPlate(true));

        _jumpBottom = CreateButton("ButtonMessageQuestBelow", _talkPage.transform, "未処理のトーククエストがあります", new Color(0.95f, 0.86f, 0.45f, 1f));
        PlaceBand(_jumpBottom.GetComponent<RectTransform>(), false);
        Text bottomLabel = _jumpBottom.GetComponentInChildren<Text>();
        if (bottomLabel != null)
        {
            bottomLabel.color = new Color(0.2f, 0.16f, 0.05f, 1f);
            bottomLabel.fontSize = 25;
        }
        _jumpBottom.onClick.AddListener(() => FocusPlate(false));

        _talkContent = CreateScroll("ScrollMessageTalk", _talkPage.transform, Header, InputBar + 36f);
        _talkScroll = _talkContent.parent.parent.GetComponent<ScrollRect>();
        if (_talkScroll != null)
            _talkScroll.onValueChanged.AddListener(value => UpdateQuestBanners());

        Image bar = CreateImage("ImageMessageInput", _talkPage.transform, new Color(0.95f, 0.96f, 0.97f, 1f));
        RectTransform barRect = bar.rectTransform;
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(0f, InputBar);
        barRect.anchoredPosition = Vector2.zero;

        _inputWarning = CreateText("TextMessageSendWarning", bar.transform, 23, TextAnchor.MiddleLeft);
        _inputWarning.color = new Color(0.7f, 0.35f, 0.1f, 1f);
        RectTransform warningRect = _inputWarning.rectTransform;
        warningRect.anchorMin = new Vector2(0f, 1f);
        warningRect.anchorMax = new Vector2(1f, 1f);
        warningRect.pivot = new Vector2(0.5f, 1f);
        warningRect.anchoredPosition = new Vector2(0f, -4f);
        warningRect.sizeDelta = new Vector2(-32f, 32f);

        Image field = CreateImage("ImageMessageField", bar.transform, new Color(0.86f, 0.88f, 0.9f, 1f));
        _inputField = field.rectTransform;
        _inputField.anchorMin = new Vector2(0f, 0f);
        _inputField.anchorMax = new Vector2(1f, 0f);
        _inputField.pivot = new Vector2(0f, 0f);
        _inputField.offsetMin = new Vector2(16f, 24f);
        _inputField.offsetMax = new Vector2(-160f, 84f);
        _inputText = CreateText("Text", field.transform, 27, TextAnchor.MiddleLeft);
        _inputText.color = new Color(0.2f, 0.22f, 0.26f, 1f);
        _inputText.rectTransform.offsetMin = new Vector2(16f, 0f);
        _inputText.rectTransform.offsetMax = new Vector2(-12f, 0f);
        Stretch(_inputText.rectTransform);
        _inputText.rectTransform.offsetMin = new Vector2(16f, 0f);
        _inputText.rectTransform.offsetMax = new Vector2(-12f, 0f);

        _send = CreateButton("ButtonMessageSend", bar.transform, "送信", new Color(0.62f, 0.66f, 0.7f, 1f));
        RectTransform sendRect = _send.GetComponent<RectTransform>();
        sendRect.anchorMin = new Vector2(1f, 0f);
        sendRect.anchorMax = new Vector2(1f, 0f);
        sendRect.pivot = new Vector2(1f, 0f);
        sendRect.anchoredPosition = new Vector2(-16f, 24f);
        sendRect.sizeDelta = new Vector2(128f, 60f);
        _send.onClick.AddListener(PushSend);
        _sendLabel = _send.GetComponentInChildren<Text>();
        BuildTyping(bar.transform);

        _jumpTop.transform.SetAsLastSibling();
        _jumpBottom.transform.SetAsLastSibling();
        bar.transform.SetAsLastSibling();
        _talkPage.SetActive(false);
    }

    void ShowList()
    {
        ClearTyping();
        _talkId = "";
        _newAfterLineId = 0;
        if (_talkPage != null)
            _talkPage.SetActive(false);
        if (_listPage != null)
            _listPage.SetActive(true);
        FillList();
        if (_game != null)
            _game.RefreshMessageButton();
    }

    void OpenTalk(string talkId)
    {
        _talkId = talkId;
        if (_listPage != null)
            _listPage.SetActive(false);
        if (_talkPage != null)
            _talkPage.SetActive(true);
        MessageFace face = MessageRoster.Find(talkId);
        if (_talkTitle != null)
            _talkTitle.text = face != null ? face.Name : "";
        if (_talkIcon != null)
            PaintFace(_talkIcon, face, face != null ? face.IconFile : "");
        _newAfterLineId = 0;
        _guidePhase = 0;
        if (_game != null)
            _game.RefreshMessages();
        TakeUnreadCut();
        FillTalk();
        if (_game != null)
            _game.RefreshMessageButton();
    }

    void FillList()
    {
        if (_listContent == null || _game == null || _game.Messages == null)
            return;
        Clear(_listContent);
        List<TalkRow> rows = _game.Messages.Rows();
        for (int i = 0; i < rows.Count; i++)
            CreateTalkRow(rows[i]);
    }

    void CreateTalkRow(TalkRow row)
    {
        GameObject box = new GameObject("Row_" + row.TalkId, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        box.transform.SetParent(_listContent, false);
        VerticalLayoutGroup column = box.GetComponent<VerticalLayoutGroup>();
        column.spacing = 4f;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        LayoutElement boxLayout = box.GetComponent<LayoutElement>();
        boxLayout.minHeight = 128f;

        Button button = CreateButton("ButtonMessageTalk_" + row.TalkId, box.transform, "", Color.white);
        LayoutElement buttonLayout = button.gameObject.AddComponent<LayoutElement>();
        buttonLayout.minHeight = 128f;
        buttonLayout.preferredHeight = 128f;
        string talkId = row.TalkId;
        button.onClick.AddListener(() => OpenTalk(talkId));
        Text hidden = button.GetComponentInChildren<Text>();
        if (hidden != null)
            hidden.gameObject.SetActive(false);

        Image icon = CreateImage("Icon", button.transform, Color.white);
        PaintFace(icon, MessageRoster.Find(row.TalkId), row.IconFile);
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(16f, 0f);
        iconRect.sizeDelta = new Vector2(104f, 104f);

        Text name = CreateText("Name", button.transform, 31, TextAnchor.MiddleLeft);
        name.text = row.Name;
        name.color = new Color(0.1f, 0.12f, 0.16f, 1f);
        name.fontStyle = FontStyle.Bold;
        RectTransform nameRect = name.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(136f, 0f);
        nameRect.offsetMax = new Vector2(-48f, -8f);

        Text preview = CreateText("Preview", button.transform, 25, TextAnchor.MiddleLeft);
        preview.text = row.Preview;
        preview.color = new Color(0.4f, 0.44f, 0.5f, 1f);
        RectTransform previewRect = preview.rectTransform;
        previewRect.anchorMin = new Vector2(0f, 0f);
        previewRect.anchorMax = new Vector2(1f, 0.5f);
        previewRect.offsetMin = new Vector2(136f, 8f);
        previewRect.offsetMax = new Vector2(-48f, 0f);

        if (row.Unread)
        {
            Image dot = CreateImage("Unread", button.transform, new Color(0.86f, 0.16f, 0.16f, 1f));
            dot.sprite = MessageImages.Circle();
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = new Vector2(1f, 0.5f);
            dotRect.anchorMax = new Vector2(1f, 0.5f);
            dotRect.pivot = new Vector2(1f, 0.5f);
            dotRect.anchoredPosition = new Vector2(-20f, 0f);
            dotRect.sizeDelta = new Vector2(18f, 18f);
        }
    }

    void FillTalk()
    {
        if (_talkContent == null || _game == null || _game.Messages == null)
            return;
        Clear(_talkContent);
        _plates.Clear();
        KeepGuideHeld();
        MessageFace talkFace = MessageRoster.Find(_talkId);
        bool group = talkFace == null || talkFace.Group;
        List<ThreadLine> lines = _game.Messages.Thread(_talkId);
        List<OfferRow> offers = _game.Messages.Offers(_talkId);
        List<int> shown = new List<int>();
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        int cut = _newAfterLineId == 0 ? -1 : order.IndexOf(_newAfterLineId);
        bool showedOlder = false;
        bool markedNew = false;
        for (int i = 0; i < lines.Count; i++)
        {
            int lineIndex = order.IndexOf(lines[i].LineId);
            bool newer = cut >= 0 && lineIndex > cut;
            bool showLine = (!string.IsNullOrEmpty(lines[i].Text) || lines[i].Kind == MessageLineKind.Stamp)
                && !_heldLineIds.Contains(lines[i].LineId);
            bool showHook = false;
            for (int o = 0; o < offers.Count; o++)
            {
                OfferRow offer = offers[o];
                if (offer == null || !offer.Accepted || offer.HookId != lines[i].LineId || shown.Contains(offer.OfferId))
                    continue;
                showHook = true;
                break;
            }
            if (!markedNew && newer && showedOlder && (showLine || showHook))
            {
                CreateNewArrival();
                markedNew = true;
            }
            for (int o = 0; o < offers.Count; o++)
            {
                OfferRow offer = offers[o];
                if (offer == null || !offer.Accepted || offer.HookId != lines[i].LineId || shown.Contains(offer.OfferId))
                    continue;
                CreateOffer(offer);
                if (!string.IsNullOrEmpty(offer.Received))
                    CreateReceivedAnnounce(offer.Received);
                shown.Add(offer.OfferId);
                if (!newer)
                    showedOlder = true;
            }
            if (!showLine)
                continue;
            CreateBubble(lines[i], group);
            if (!newer)
                showedOlder = true;
        }
        for (int o = 0; o < offers.Count; o++)
        {
            if (offers[o] == null || offers[o].Accepted || shown.Contains(offers[o].OfferId))
                continue;
            CreateOffer(offers[o]);
        }
        PaintPrompt();
        Canvas.ForceUpdateCanvases();
        if (_talkScroll != null)
            _talkScroll.verticalNormalizedPosition = 0f;
        UpdateQuestBanners();
    }

    void CreateNewArrival()
    {
        GameObject row = new GameObject("NewArrival", typeof(RectTransform), typeof(LayoutElement));
        row.transform.SetParent(_talkContent, false);
        LayoutElement layout = row.GetComponent<LayoutElement>();
        layout.minHeight = 96f;
        layout.preferredHeight = 96f;
        Text label = CreateText("Text", row.transform, 32, TextAnchor.MiddleCenter);
        label.text = "--- 以下新着メッセージです ---";
        label.color = new Color(0.45f, 0.48f, 0.52f, 1f);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        Stretch(label.rectTransform);
    }

    // 開いているあいだは、最初に見た未読の境目を残す。一度も読んでいないトークには出さない。
    void TakeUnreadCut()
    {
        if (_game == null || _game.Messages == null || string.IsNullOrEmpty(_talkId))
            return;
        if (!_game.Messages.IsUnread(_talkId))
            return;
        int read = _game.Messages.Save.ReadOf(_talkId);
        bool guide = GuideLinesUnread(read);
        if (_newAfterLineId == 0 && read != 0)
            _newAfterLineId = read;
        _game.Messages.MarkRead(_talkId);
        _game.NoteMessageRead();
        if (guide)
            ArmGuide();
    }

    bool GuideLinesUnread(int read)
    {
        if (_talkId != "itsumen")
            return false;
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        int mine = order.IndexOf(MessageScripts.GuideMineLine);
        if (mine < 0)
            return false;
        if (read == 0)
            return true;
        int readIndex = order.IndexOf(read);
        if (readIndex < 0)
            return true;
        return readIndex < mine;
    }

    void ArmGuide()
    {
        if (_guidePhase != 0)
            return;
        _guidePhase = 1;
        HoldLine(MessageScripts.GuideAckLine);
        PlayOwnSend(MessageScripts.GuideMineLine, TextOf(MessageScripts.GuideMineLine));
    }

    string TextOf(int lineId)
    {
        if (_game == null || _game.Messages == null)
            return "";
        List<ThreadLine> lines = _game.Messages.Thread(_talkId);
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].LineId == lineId)
                return lines[i].Text ?? "";
        }
        return "";
    }

    // 自分の発言を、1秒待ってから入力欄へ1文字0.3秒で打ち、送信ボタンを押してから出す。
    void PlayOwnSend(int lineId, string text)
    {
        HoldLine(lineId);
        _ownLineId = lineId;
        _ownText = text ?? "";
        _ownCount = 0;
        _ownPhase = 1;
        _ownUntil = Time.unscaledTime + 1f;
        PaintOwnDraft();
    }

    bool TickOwnSend()
    {
        float now = Time.unscaledTime;
        if (now < _ownUntil)
            return false;
        if (_ownPhase == 1)
        {
            _ownPhase = 2;
            if (_ownText.Length == 0)
            {
                BeginOwnPress(now);
                return false;
            }
            _ownCount = 1;
            PaintOwnDraft();
            _ownUntil = now + 0.3f;
            return false;
        }
        if (_ownPhase == 2)
        {
            if (_ownCount >= _ownText.Length)
            {
                BeginOwnPress(now);
                return false;
            }
            _ownCount++;
            PaintOwnDraft();
            _ownUntil = now + 0.3f;
            return false;
        }
        if (_send != null)
            _send.transform.localScale = Vector3.one;
        _ownPhase = 0;
        ReleaseLine(_ownLineId);
        return true;
    }

    void BeginOwnPress(float now)
    {
        _ownPhase = 3;
        _ownUntil = now + 0.2f;
        if (_send != null)
            _send.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
        PaintOwnDraft();
        GameAudio.PlayUi();
    }

    void PaintOwnDraft()
    {
        if (_inputText != null)
        {
            _inputText.text = _ownCount <= 0 ? "" : _ownText.Substring(0, _ownCount);
            _inputText.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        }
        if (_inputWarning != null)
            _inputWarning.text = "";
        if (_send == null)
            return;
        _send.interactable = true;
        Image image = _send.GetComponent<Image>();
        if (image == null)
            return;
        if (_ownPhase == 3)
            image.color = new Color(0.16f, 0.42f, 0.24f, 1f);
        else if (_ownCount > 0)
            image.color = new Color(0.28f, 0.62f, 0.38f, 1f);
        else
            image.color = new Color(0.62f, 0.66f, 0.7f, 1f);
    }

    void KeepGuideHeld()
    {
        if (_guidePhase == 1)
        {
            HoldLine(MessageScripts.GuideMineLine);
            HoldLine(MessageScripts.GuideAckLine);
        }
        else if (_guidePhase == 2)
            HoldLine(MessageScripts.GuideAckLine);
    }

    void HoldLine(int lineId)
    {
        if (!_heldLineIds.Contains(lineId))
            _heldLineIds.Add(lineId);
    }

    void ReleaseLine(int lineId)
    {
        _heldLineIds.Remove(lineId);
    }

    void BeginGuideReply()
    {
        _guidePhase = 2;
        ShowTyping("アサギ", "送信中");
        _guideUntil = Time.unscaledTime + 1f;
        FillTalk();
    }

    void TickGuide()
    {
        float now = Time.unscaledTime;
        if (now >= _typingStepAt + 0.08f)
        {
            _typingStepAt = now;
            _typingPhase = (_typingPhase + 1) % 6;
            PaintTyping();
        }
        if (now < _guideUntil)
            return;
        ReleaseLine(MessageScripts.GuideAckLine);
        if (_typingRow != null)
            _typingRow.SetActive(false);
        _guidePhase = 3;
        FillTalk();
    }

    void CreateBubble(ThreadLine line, bool group)
    {
        bool player = line.FromPlayer;
        bool system = line.Kind == MessageLineKind.System;
        bool link = line.Kind == MessageLineKind.Link;
        bool showName = group && !player && !system && (line.Kind == MessageLineKind.Text || link) && !string.IsNullOrEmpty(line.SpeakerName);
        float height = system ? 80f : BubbleHeight(line.Text, line.Kind == MessageLineKind.Stamp);
        if (showName)
            height += 28f;
        if (!player && line.Kind != MessageLineKind.Quest && !system && height < 100f)
            height = 100f;
        GameObject row = new GameObject("Line_" + line.LineId.ToString(), typeof(RectTransform), typeof(LayoutElement));
        row.transform.SetParent(_talkContent, false);
        LayoutElement layout = row.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        RectTransform rowRect = row.GetComponent<RectTransform>();

        if (!player && line.Kind != MessageLineKind.Quest && !system)
        {
            Image icon = CreateImage("Icon", row.transform, Color.white);
            PaintFace(icon, MessageRoster.Find(line.SpeakerId), line.IconFile);
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(8f, -8f);
            iconRect.sizeDelta = new Vector2(83f, 83f);
        }

        if (line.Kind == MessageLineKind.Quest)
        {
            CreateQuestPlate(line, rowRect);
            return;
        }
        if (system)
        {
            CreateSystemLine(line, rowRect);
            return;
        }
        if (line.Kind == MessageLineKind.Stamp)
        {
            Image stamp = CreateImage("Stamp", row.transform, Color.white);
            Sprite sprite = MessageImages.Stamp(line.Text);
            RectTransform stampRect = stamp.rectTransform;
            stampRect.anchorMin = new Vector2(0f, 0.5f);
            stampRect.anchorMax = new Vector2(0f, 0.5f);
            stampRect.pivot = new Vector2(0f, 0.5f);
            stampRect.anchoredPosition = new Vector2(103f, 0f);
            stampRect.sizeDelta = new Vector2(256f, 256f);
            if (sprite != null)
                stamp.sprite = sprite;
            else
            {
                stamp.color = new Color(0.9f, 0.92f, 0.95f, 1f);
                Text missing = CreateText("Text", stamp.transform, 21, TextAnchor.MiddleCenter);
                missing.text = line.Text;
                missing.color = new Color(0.3f, 0.32f, 0.36f, 1f);
                Stretch(missing.rectTransform);
            }
            return;
        }

        Image bubble = CreateImage("Bubble", row.transform, player
            ? new Color(0.68f, 0.9f, 0.62f, 1f)
            : Color.white);
        RectTransform bubbleRect = bubble.rectTransform;
        if (player)
        {
            bubbleRect.anchorMin = new Vector2(1f, 0f);
            bubbleRect.anchorMax = new Vector2(1f, 1f);
            bubbleRect.pivot = new Vector2(1f, 0.5f);
            bubbleRect.offsetMin = new Vector2(-620f, 8f);
            bubbleRect.offsetMax = new Vector2(-16f, -8f);
        }
        else
        {
            bubbleRect.anchorMin = new Vector2(0f, 0f);
            bubbleRect.anchorMax = new Vector2(0f, 1f);
            bubbleRect.pivot = new Vector2(0f, 0.5f);
            bubbleRect.anchoredPosition = new Vector2(103f, 0f);
            bubbleRect.sizeDelta = new Vector2(601f, -16f);
            bubbleRect.offsetMin = new Vector2(103f, 8f);
            bubbleRect.offsetMax = new Vector2(704f, -8f);
        }

        const float pad = 16f;
        float textTop = pad;
        if (showName)
        {
            Text name = CreateText("Name", bubble.transform, 23, TextAnchor.UpperLeft);
            name.text = line.SpeakerName;
            name.color = new Color(0.2f, 0.45f, 0.75f, 1f);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -pad);
            nameRect.sizeDelta = new Vector2(-24f, 28f);
            textTop = pad + 28f;
        }

        Text body = CreateText("Text", bubble.transform, 27, TextAnchor.MiddleLeft);
        body.text = line.Text;
        body.color = link
            ? new Color(0.12f, 0.35f, 0.75f, 1f)
            : new Color(0.12f, 0.14f, 0.18f, 1f);
        body.alignByGeometry = true;
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(16f, pad);
        bodyRect.offsetMax = new Vector2(-16f, -textTop);
        if (!link)
            return;
        Button open = bubble.gameObject.AddComponent<Button>();
        open.targetGraphic = bubble;
        string url = OpenAddress(line.Text);
        open.onClick.AddListener(() => Application.OpenURL(url));
        GameAudio.BindUi(open);
    }

    static string OpenAddress(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        string trimmed = text.Trim();
        if (trimmed.IndexOf('@') >= 0 && trimmed.IndexOf(':') < 0)
            return "mailto:" + trimmed;
        return trimmed;
    }

    void CreateOffer(OfferRow offer)
    {
        List<string> lines = new List<string>();
        if (!string.IsNullOrEmpty(offer.Prompt))
            lines.Add(offer.Prompt);
        AppendLines(lines, offer.Detail);
        AppendLines(lines, offer.Warning);
        if (lines.Count == 0)
            lines.Add("");
        float width = 420f;
        for (int i = 0; i < lines.Count; i++)
        {
            float lineWidth = QuestWidth(lines[i]);
            if (OfferLineIcon(lines[i]) != null)
                lineWidth += 44f;
            if (lineWidth > width)
                width = lineWidth;
        }
        float height = 20f + lines.Count * 40f + 84f;
        GameObject row = new GameObject("Offer_" + offer.OfferId.ToString(), typeof(RectTransform), typeof(LayoutElement));
        row.transform.SetParent(_talkContent, false);
        LayoutElement layout = row.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        Image bubble = CreateImage("Bubble", row.transform, new Color(0.82f, 0.84f, 0.86f, 1f));
        bubble.sprite = MessageImages.Round();
        bubble.type = Image.Type.Sliced;
        RectTransform bubbleRect = bubble.rectTransform;
        bubbleRect.anchorMin = new Vector2(0.5f, 0f);
        bubbleRect.anchorMax = new Vector2(0.5f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);
        bubbleRect.offsetMin = new Vector2(-width * 0.5f, 8f);
        bubbleRect.offsetMax = new Vector2(width * 0.5f, -8f);

        for (int i = 0; i < lines.Count; i++)
            CreateOfferLine(bubble.transform, lines[i], i);

        Button yes = CreateButton("ButtonMessageAccept_" + offer.TalkId + "_" + offer.OfferId.ToString(), bubble.transform, "はい", new Color(0.28f, 0.55f, 0.34f, 1f));
        RectTransform yesRect = yes.GetComponent<RectTransform>();
        yesRect.anchorMin = new Vector2(0.5f, 0f);
        yesRect.anchorMax = new Vector2(0.5f, 0f);
        yesRect.pivot = new Vector2(0.5f, 0f);
        yesRect.anchoredPosition = new Vector2(0f, 12f);
        yesRect.sizeDelta = new Vector2(120f, 56f);
        string talkId = offer.TalkId;
        int offerId = offer.OfferId;
        if (offer.Accepted)
        {
            Color dark = new Color(0.45f, 0.48f, 0.52f, 1f);
            ColorBlock colors = yes.colors;
            colors.normalColor = dark;
            colors.highlightedColor = dark;
            colors.pressedColor = dark;
            colors.selectedColor = dark;
            colors.disabledColor = dark;
            yes.colors = colors;
            yes.interactable = false;
            Image image = yes.GetComponent<Image>();
            if (image != null)
                image.color = dark;
            Text label = yes.GetComponentInChildren<Text>();
            if (label != null)
                label.color = new Color(0.78f, 0.8f, 0.82f, 1f);
            return;
        }
        yes.onClick.AddListener(() => PushAccept(talkId, offerId));
    }

    void CreateReceivedAnnounce(string text)
    {
        ThreadLine line = new ThreadLine();
        line.Kind = MessageLineKind.System;
        line.Text = text ?? "";
        CreateBubble(line, false);
    }

    void CreateOfferLine(Transform parent, string text, int index)
    {
        Sprite icon = OfferLineIcon(text);
        float textWidth = OfferTextWidth(text, 24);
        float iconSize = icon != null ? 36f : 0f;
        float gap = icon != null ? 8f : 0f;
        float total = iconSize + gap + textWidth;
        float start = -total * 0.5f;

        GameObject line = new GameObject("Line", typeof(RectTransform));
        line.transform.SetParent(parent, false);
        RectTransform lineRect = line.GetComponent<RectTransform>();
        lineRect.anchorMin = new Vector2(0f, 1f);
        lineRect.anchorMax = new Vector2(1f, 1f);
        lineRect.pivot = new Vector2(0.5f, 1f);
        lineRect.anchoredPosition = new Vector2(0f, -8f - index * 40f);
        lineRect.sizeDelta = new Vector2(-24f, 40f);

        if (icon != null)
        {
            Image image = CreateImage("Icon", line.transform, Color.white);
            image.sprite = icon;
            image.preserveAspect = true;
            RectTransform iconRect = image.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(start + iconSize * 0.5f, 0f);
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        }

        Text body = CreateText("Text", line.transform, 24, TextAnchor.MiddleCenter);
        body.text = text;
        body.color = new Color(0.28f, 0.30f, 0.34f, 1f);
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
        bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRect.pivot = new Vector2(0.5f, 0.5f);
        bodyRect.anchoredPosition = new Vector2(start + iconSize + gap + textWidth * 0.5f, 0f);
        bodyRect.sizeDelta = new Vector2(textWidth, 40f);
    }

    static void AppendLines(List<string> lines, string text)
    {
        if (string.IsNullOrEmpty(text) || lines == null)
            return;
        int start = 0;
        for (int i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && text[i] != '\n')
                continue;
            if (i > start)
                lines.Add(text.Substring(start, i - start));
            start = i + 1;
        }
    }

    static Sprite OfferLineIcon(string line)
    {
        if (string.IsNullOrEmpty(line))
            return null;
        if (line.StartsWith("R ", System.StringComparison.Ordinal) && line.Contains("G ") && line.Contains("B "))
            return ControllerProduction.ProductionPlaceIcon(Place.CreateR);
        if (line.StartsWith("全ピクセル", System.StringComparison.Ordinal) || line.StartsWith("ピクセル", System.StringComparison.Ordinal))
            return ControllerProduction.ProductionPlaceIcon(Place.CreatePixel);
        return null;
    }

    static float OfferTextWidth(string text, int fontSize)
    {
        if (string.IsNullOrEmpty(text))
            return 0f;
        float width = 0f;
        for (int i = 0; i < text.Length; i++)
            width += text[i] <= 0x7f ? fontSize * 0.62f : fontSize;
        return width + 8f;
    }

    void CreateSystemLine(ThreadLine line, RectTransform rowRect)
    {
        Image bubble = CreateImage("Bubble", rowRect, new Color(0.82f, 0.84f, 0.86f, 1f));
        bubble.sprite = MessageImages.Round();
        bubble.type = Image.Type.Sliced;
        RectTransform bubbleRect = bubble.rectTransform;
        float width = QuestWidth(line.Text);
        bubbleRect.anchorMin = new Vector2(0.5f, 0f);
        bubbleRect.anchorMax = new Vector2(0.5f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);
        bubbleRect.offsetMin = new Vector2(-width * 0.5f, 8f);
        bubbleRect.offsetMax = new Vector2(width * 0.5f, -8f);

        Text body = CreateText("Text", bubble.transform, 24, TextAnchor.MiddleCenter);
        body.text = line.Text;
        body.color = new Color(0.28f, 0.30f, 0.34f, 1f);
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(20f, 6f);
        bodyRect.offsetMax = new Vector2(-20f, -6f);
    }

    void CreateQuestPlate(ThreadLine line, RectTransform rowRect)
    {
        Image bubble = CreateImage("Bubble", rowRect, new Color(0.73f, 0.75f, 0.78f, 1f));
        bubble.sprite = MessageImages.Round();
        bubble.type = Image.Type.Sliced;
        RectTransform bubbleRect = bubble.rectTransform;
        float width = QuestWidth(line.Text) + 32f;
        if (width > 680f)
            width = 680f;
        bubbleRect.anchorMin = new Vector2(0.5f, 0f);
        bubbleRect.anchorMax = new Vector2(0.5f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0.5f);
        bubbleRect.offsetMin = new Vector2(-width * 0.5f, 6f);
        bubbleRect.offsetMax = new Vector2(width * 0.5f, -6f);

        Text body = CreateText("Text", bubble.transform, 27, TextAnchor.MiddleCenter);
        body.supportRichText = true;
        body.text = PlateRich(line.Text);
        body.color = new Color(0.18f, 0.2f, 0.24f, 1f);
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(20f, 8f);
        bodyRect.offsetMax = new Vector2(-20f, -8f);

        PlateView plate = new PlateView();
        plate.Rect = rowRect;
        plate.Open = line.QuestOpen;
        _plates.Add(plate);
    }

    static string PlateRich(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        string[] lines = text.Split('\n');
        string result = "";
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                result += "\n";
            if (i == 0)
            {
                result += "<b>" + lines[i] + "</b>";
                continue;
            }
            long have;
            long need;
            if (CountPair(lines[i], out have, out need) && have < need)
                result += "<color=#C62828>" + lines[i] + "</color>";
            else
                result += lines[i];
        }
        return result;
    }

    static bool CountPair(string line, out long have, out long need)
    {
        have = 0;
        need = 0;
        if (string.IsNullOrEmpty(line))
            return false;
        int slash = line.IndexOf('/');
        if (slash <= 0 || slash >= line.Length - 1)
            return false;
        return long.TryParse(line.Substring(0, slash).Trim(), out have)
            && long.TryParse(line.Substring(slash + 1).Trim(), out need);
    }

    static float QuestWidth(string text)
    {
        int longest = 1;
        int current = 0;
        if (!string.IsNullOrEmpty(text))
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n')
                {
                    if (current > longest)
                        longest = current;
                    current = 0;
                }
                else
                    current++;
            }
            if (current > longest)
                longest = current;
        }
        float width = 64f + longest * 26f;
        if (width < 240f)
            width = 240f;
        if (width > 640f)
            width = 640f;
        return width;
    }

    void PaintPrompt()
    {
        if (_ownPhase != 0)
        {
            PaintOwnDraft();
            return;
        }
        bool claim = _game != null && _talkId == StoryState.PresentTalkId && _game.StoryUnclaimedPages() > 0;
        if (claim)
        {
            if (_inputText != null)
            {
                _inputText.text = _game.StoryRewardPreview();
                _inputText.color = new Color(0.12f, 0.14f, 0.18f, 1f);
            }
            if (_inputWarning != null)
                _inputWarning.text = "";
            PlaceSend(176f, -216f);
            if (_sendLabel != null)
                _sendLabel.text = "一括取得";
            if (_send != null)
            {
                _send.interactable = true;
                Image image = _send.GetComponent<Image>();
                if (image != null)
                    image.color = new Color(0.28f, 0.62f, 0.38f, 1f);
            }
            return;
        }

        SendPrompt prompt = _game != null && _game.Messages != null ? _game.Messages.Prompt(_talkId) : new SendPrompt();
        if (_inputText != null)
        {
            _inputText.text = prompt.Text;
            _inputText.color = prompt.Enabled
                ? new Color(0.12f, 0.14f, 0.18f, 1f)
                : new Color(0.45f, 0.48f, 0.52f, 1f);
        }
        if (_inputWarning != null)
            _inputWarning.text = prompt.Warning ?? "";
        PlaceSend(128f, -160f);
        if (_sendLabel != null)
            _sendLabel.text = "送信";
        if (_send != null)
        {
            _send.interactable = prompt.Enabled;
            Image image = _send.GetComponent<Image>();
            if (image != null)
                image.color = prompt.Enabled
                    ? new Color(0.28f, 0.62f, 0.38f, 1f)
                    : new Color(0.62f, 0.66f, 0.7f, 1f);
        }
    }

    void PlaceSend(float width, float fieldRight)
    {
        if (_send != null)
        {
            RectTransform sendRect = _send.GetComponent<RectTransform>();
            if (sendRect != null)
                sendRect.sizeDelta = new Vector2(width, 60f);
        }
        if (_inputField != null)
            _inputField.offsetMax = new Vector2(fieldRight, 84f);
    }

    void BuildTyping(Transform bar)
    {
        _typingRow = new GameObject("MessageTyping", typeof(RectTransform));
        _typingRow.transform.SetParent(bar, false);
        RectTransform row = _typingRow.GetComponent<RectTransform>();
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(0f, 1f);
        row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(16f, -2f);
        row.sizeDelta = new Vector2(560f, 36f);

        Image chip = CreateImage("Dots", _typingRow.transform, new Color(0.28f, 0.32f, 0.38f, 1f));
        chip.sprite = MessageImages.Round();
        chip.type = Image.Type.Sliced;
        chip.raycastTarget = false;
        RectTransform chipRect = chip.rectTransform;
        chipRect.anchorMin = new Vector2(0f, 0.5f);
        chipRect.anchorMax = new Vector2(0f, 0.5f);
        chipRect.pivot = new Vector2(0f, 0.5f);
        chipRect.anchoredPosition = Vector2.zero;
        chipRect.sizeDelta = new Vector2(78f, 32f);
        for (int i = 0; i < _typingDots.Length; i++)
        {
            Text dot = CreateText("Dot" + i.ToString(), chip.transform, 26, TextAnchor.MiddleCenter);
            dot.text = "。";
            dot.raycastTarget = false;
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = new Vector2(0f, 0f);
            dotRect.anchorMax = new Vector2(0f, 1f);
            dotRect.pivot = new Vector2(0f, 0.5f);
            dotRect.anchoredPosition = new Vector2(6f + i * 22f, 0f);
            dotRect.sizeDelta = new Vector2(22f, 0f);
            _typingDots[i] = dot;
        }

        _typingName = CreateText("TypingName", _typingRow.transform, 22, TextAnchor.MiddleLeft);
        _typingName.color = new Color(0.16f, 0.18f, 0.22f, 1f);
        _typingName.raycastTarget = false;
        RectTransform nameRect = _typingName.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(86f, 0f);
        nameRect.offsetMax = Vector2.zero;
        _typingRow.SetActive(false);
    }

    void BeginReplyWait(int previousCount)
    {
        ClearTyping();
        if (_game == null || _game.Messages == null)
            return;
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        if (order.Count <= previousCount + 1)
            return;
        List<ThreadLine> lines = _game.Messages.Thread(_talkId);
        string name = "";
        for (int i = previousCount + 1; i < order.Count; i++)
        {
            _heldLineIds.Add(order[i]);
            if (name.Length > 0)
                continue;
            for (int n = 0; n < lines.Count; n++)
            {
                if (lines[n].LineId != order[i] || string.IsNullOrEmpty(lines[n].SpeakerName))
                    continue;
                name = lines[n].SpeakerName;
                break;
            }
        }
        if (name.Length == 0)
            name = "アサギ";
        ShowTyping(name, "返信中");
        _typingUntil = Time.unscaledTime + 1f;
    }

    void ShowTyping(string name, string verb)
    {
        if (_typingName != null)
            _typingName.text = name + "が" + verb;
        _typingPhase = 0;
        _typingStepAt = Time.unscaledTime;
        if (_typingRow != null)
            _typingRow.SetActive(true);
        PaintTyping();
    }

    public void Tick()
    {
        if (_ownPhase != 0)
        {
            if (!TickOwnSend())
                return;
            if (_guidePhase == 1)
            {
                BeginGuideReply();
                return;
            }
            if (_talkPage != null && _talkPage.activeSelf)
                FillTalk();
        }
        if (_guidePhase == 2)
        {
            TickGuide();
            return;
        }
        if (_heldLineIds.Count == 0)
            return;
        float now = Time.unscaledTime;
        if (now >= _typingStepAt + 0.08f)
        {
            _typingStepAt = now;
            _typingPhase = (_typingPhase + 1) % 6;
            PaintTyping();
        }
        if (now >= _typingUntil)
            FinishReplyWait();
    }

    void PaintTyping()
    {
        for (int i = 0; i < _typingDots.Length; i++)
        {
            if (_typingDots[i] == null)
                continue;
            bool white = TypingWhite(_typingPhase, i);
            _typingDots[i].color = white
                ? Color.white
                : new Color(0.55f, 0.58f, 0.62f, 1f);
        }
    }

    static bool TypingWhite(int phase, int index)
    {
        if (phase == 1)
            return index == 0;
        if (phase == 2)
            return index <= 1;
        if (phase == 3)
            return true;
        if (phase == 4)
            return index >= 1;
        if (phase == 5)
            return index == 2;
        return false;
    }

    void FinishReplyWait()
    {
        _heldLineIds.Clear();
        if (_typingRow != null)
            _typingRow.SetActive(false);
        if (_talkPage != null && _talkPage.activeSelf)
            FillTalk();
    }

    void ClearTyping()
    {
        _heldLineIds.Clear();
        _guidePhase = 0;
        _ownPhase = 0;
        _ownCount = 0;
        if (_send != null)
            _send.transform.localScale = Vector3.one;
        if (_typingRow != null)
            _typingRow.SetActive(false);
    }

    void PushSend()
    {
        if (_ownPhase != 0)
            return;
        if (_game == null || _game.Messages == null)
            return;
        if (_talkId == StoryState.PresentTalkId && _game.StoryUnclaimedPages() > 0)
        {
            _game.ClaimStoryRewards();
            FillTalk();
            FillList();
            _game.RefreshMessageButton();
            return;
        }
        int before = _game.Messages.Save.OrderOf(_talkId).Count;
        bool sent = _game.Messages.TrySend(_talkId);
        if (sent)
            BeginReplyWait(before);
        if (_game.Messages.IsUnread(_talkId))
        {
            _game.Messages.MarkRead(_talkId);
            _game.NoteMessageRead();
        }
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
        if (!sent)
            PaintPrompt();
    }

    void PushAccept(string talkId, int offerId)
    {
        if (_game == null || _game.Messages == null)
            return;
        _game.Messages.TryAccept(talkId, offerId);
        if (_talkPage != null && _talkPage.activeSelf && _talkId == talkId)
            FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    void UpdateQuestBanners()
    {
        bool above = false;
        bool below = false;
        if (_talkScroll != null && _talkScroll.viewport != null)
        {
            RectTransform view = _talkScroll.viewport;
            Vector3[] viewCorners = new Vector3[4];
            view.GetWorldCorners(viewCorners);
            float viewBottom = viewCorners[0].y;
            float viewTop = viewCorners[1].y;
            for (int i = 0; i < _plates.Count; i++)
            {
                PlateView plate = _plates[i];
                if (plate == null || plate.Rect == null || !plate.Open)
                    continue;
                Vector3[] corners = new Vector3[4];
                plate.Rect.GetWorldCorners(corners);
                float bottom = corners[0].y;
                float top = corners[1].y;
                if (bottom <= viewTop && top >= viewBottom)
                    continue;
                if (bottom > viewTop)
                    above = true;
                if (top < viewBottom)
                    below = true;
            }
        }
        if (_jumpTop != null)
            _jumpTop.gameObject.SetActive(above);
        if (_jumpBottom != null)
            _jumpBottom.gameObject.SetActive(below);
    }

    void FocusPlate(bool above)
    {
        if (_talkScroll == null || _talkScroll.viewport == null || _talkScroll.content == null)
            return;
        RectTransform view = _talkScroll.viewport;
        Vector3[] viewCorners = new Vector3[4];
        view.GetWorldCorners(viewCorners);
        RectTransform target = null;
        float best = above ? float.MaxValue : float.MinValue;
        for (int i = 0; i < _plates.Count; i++)
        {
            PlateView plate = _plates[i];
            if (plate == null || plate.Rect == null || !plate.Open)
                continue;
            Vector3[] corners = new Vector3[4];
            plate.Rect.GetWorldCorners(corners);
            if (above && corners[0].y > viewCorners[1].y && corners[0].y < best)
            {
                best = corners[0].y;
                target = plate.Rect;
            }
            if (!above && corners[1].y < viewCorners[0].y && corners[1].y > best)
            {
                best = corners[1].y;
                target = plate.Rect;
            }
        }
        if (target == null)
            return;
        Canvas.ForceUpdateCanvases();
        Bounds viewBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view, view);
        Bounds plateBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view, target);
        float delta = above ? viewBounds.max.y - plateBounds.max.y : viewBounds.min.y - plateBounds.min.y;
        Vector2 position = _talkScroll.content.anchoredPosition;
        position.y += delta;
        _talkScroll.content.anchoredPosition = position;
        UpdateQuestBanners();
    }

    static float BubbleHeight(string text, bool stamp)
    {
        if (stamp)
            return 276f;
        return 44f + CountLines(text) * 40f;
    }

    static int CountLines(string text)
    {
        const int perLine = 21;
        if (string.IsNullOrEmpty(text))
            return 1;
        int lines = 0;
        int column = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                lines += column == 0 ? 1 : (column + perLine - 1) / perLine;
                column = 0;
                continue;
            }
            column++;
        }
        if (column > 0)
            lines += (column + perLine - 1) / perLine;
        if (lines < 1)
            lines = 1;
        return lines;
    }

    RectTransform CreateScroll(string name, Transform parent, float top, float bottom)
    {
        GameObject scrollObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(parent, false);
        scrollObject.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(0f, bottom);
        scrollRect.offsetMax = new Vector2(0f, -top);
        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObject.transform, false);
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        Stretch(viewport.GetComponent<RectTransform>());
        scroll.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRect;
        return contentRect;
    }

    Button CreateButton(string name, Transform parent, string label, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Image>().color = color;
        Text text = CreateText("Text", obj.transform, 27, TextAnchor.MiddleCenter);
        text.text = label;
        text.color = Color.white;
        text.raycastTarget = false;
        Stretch(text.rectTransform);
        Button button = obj.GetComponent<Button>();
        GameAudio.BindUi(button);
        return button;
    }

    Text CreateText(string name, Transform parent, int size, TextAnchor anchor)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = _font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    static void PaintFace(Image icon, MessageFace face, string iconFile)
    {
        if (icon == null)
            return;
        Sprite sprite = null;
        if (face != null && face.HasIconColor)
            sprite = MessageImages.Portrait(string.IsNullOrEmpty(iconFile) ? face.IconFile : iconFile, face.IconColor);
        if (sprite == null && !string.IsNullOrEmpty(iconFile))
            sprite = MessageImages.Icon(iconFile);
        if (sprite != null)
        {
            icon.sprite = sprite;
            icon.color = Color.white;
            return;
        }
        icon.sprite = MessageImages.Circle();
        icon.color = face != null && face.HasIconColor
            ? face.IconColor
            : new Color(0.75f, 0.77f, 0.8f, 1f);
    }

    static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static void Clear(RectTransform content)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
    }

    static void PlaceTop(RectTransform rect, float yFromTop, float x, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -yFromTop);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void PlaceBand(RectTransform rect, bool top)
    {
        rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rect.sizeDelta = new Vector2(-32f, 52f);
        rect.anchoredPosition = new Vector2(0f, top ? -Header : InputBar + 8f);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    sealed class PlateView
    {
        public RectTransform Rect;
        public bool Open;
    }
}
