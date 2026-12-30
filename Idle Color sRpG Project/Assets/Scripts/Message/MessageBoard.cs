using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// メッセージの一覧とトーク。判定は MessageDirector に任せる。
public sealed class MessageBoard
{
    const float Header = 140f;
    const float HeaderPad = 10f;
    const float HeaderButtonH = (Header - HeaderPad * 2f) * 0.72f;
    const float HeaderButtonW = 120f * HeaderButtonH / 64f;
    const float InputBar = 120f;
    static readonly Color ThanksHadColor = new Color(1f, 0.86f, 0.2f, 1f);
    static readonly Color ThanksGainedColor = new Color(1f, 0.55f, 0.12f, 1f);
    static readonly Color ThanksFlashColor = new Color(1f, 0.98f, 0.72f, 1f);

    ControllerProduction _game;
    Font _font;
    GameObject _root;
    GameObject _listPage;
    GameObject _talkPage;
    RectTransform _listContent;
    RectTransform _talkContent;
    ScrollRect _talkScroll;
    RectTransform _bondDock;
    Text _talkTitle;
    Image _talkIcon;
    GameObject _affectionRoot;
    Text _affectionLevel;
    Text _affectionValue;
    Image _affectionFill;
    Text _bondClock;
    Image _bondClockFill;
    bool _bondClockGrows;
    Image _bondDeclineFill;
    Text _bondStockLabel;
    string _bondStockHead = "";
    long _bondStockHave = long.MinValue;
    readonly List<OrderRgbStock> _orderRgbStocks = new List<OrderRgbStock>();
    Image _thanksHad;
    Image _thanksGained;
    Image _thanksFlash;
    RectTransform _thanksTrackRect;
    Text _thanksLevelLabel;
    float _thanksYellow;
    float _thanksOrange;
    float _thanksAfterFill;
    float _thanksPaintAt;
    bool _thanksLevelUp;
    int _thanksLevelFrom;
    int _thanksLevelTo;
    bool _thanksMotion;
    string _thanksMotionTalk = "";
    long _thanksMotionSerial;
    float _thanksMotionAt;
    string _orderTalk = "";
    int _orderChoice = -1;
    uint _orderCharacterId;
    Text _inputText;
    Text _inputWarning;
    Button _send;
    Text _sendLabel;
    bool _sendBlink;
    CanvasGroup _sendBlinkGroup;
    RectTransform _inputField;
    Button _jumpTop;
    Button _jumpBottom;
    string _talkId = "";
    int _newAfterLineId;
    readonly List<PlateView> _plates = new List<PlateView>();
    readonly List<ListClock> _listClocks = new List<ListClock>();
    readonly Dictionary<int, Sprite> _bondFaces = new Dictionary<int, Sprite>();
    readonly Dictionary<int, int> _bondFaceTex = new Dictionary<int, int>();
    readonly List<int> _heldLineIds = new List<int>();
    GameObject _typingRow;
    readonly Text[] _typingDots = new Text[3];
    Text _typingName;
    float _typingUntil;
    float _typingStepAt;
    int _typingPhase;
    int _guidePhase;
    float _guideUntil;
    // クエスト発注の話。1=1通目送信中 2=アサギ1 3=ヒナタ1 4=2通目送信中 5=アサギ2 6=ヒナタ2
    int _orderTipPhase;
    float _orderTipUntil;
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
        rootRect.anchorMin = new Vector2(0.08f, 0.08f);
        rootRect.anchorMax = new Vector2(0.92f, 0.92f);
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
        if (_game != null)
            _game.ReleaseHeldBond();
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
            if (_game != null)
                _game.BondMarkSeen(_talkId);
            FillTalk();
        }
        FillList();
    }

    public void RefreshTimers()
    {
        if (_root == null || !_root.activeSelf)
            return;
        if (_talkPage != null && _talkPage.activeSelf)
            FillTalk(false);
    }

    public void TickBondClock()
    {
        if (_game == null)
            return;
        if (_talkPage != null && _talkPage.activeSelf && _bondClock != null && !string.IsNullOrEmpty(_talkId))
        {
            long left;
            long total;
            if (_game.BondTimer(_talkId, out left, out total))
                PaintBondClock(left, total);
            if (_bondDeclineFill != null && _game.BondAnswer(_talkId, out left, out total))
                PaintDecline(_bondDeclineFill, left, total);
        }
        PaintBondStock();
        PaintOrderRgbStocks();
        if (_listPage != null && _listPage.activeSelf)
            TickListClocks();
    }

    void BuildList()
    {
        _listPage = new GameObject("PageMessageList", typeof(RectTransform));
        _listPage.transform.SetParent(_root.transform, false);
        Stretch(_listPage.GetComponent<RectTransform>());

        Text title = CreateText("TextMessageTitle", _listPage.transform, 35, TextAnchor.MiddleCenter);
        title.text = "メッセージ";
        title.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        PlaceTop(title.rectTransform, (Header - 56f) * 0.5f, 0f, 360f, 56f);

        Button close = CreateButton("ButtonMessageClose", _listPage.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        RectTransform closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-HeaderPad, -Header * 0.5f);
        closeRect.sizeDelta = new Vector2(HeaderButtonW, HeaderButtonH);
        Text closeLabel = close.GetComponentInChildren<Text>();
        if (closeLabel != null)
            closeLabel.fontSize = 36;
        close.onClick.AddListener(Close);

        _listContent = CreateScroll("ScrollMessageList", _listPage.transform, Header, 16f);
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
        backRect.anchorMin = new Vector2(1f, 0.5f);
        backRect.anchorMax = new Vector2(1f, 0.5f);
        backRect.pivot = new Vector2(1f, 0.5f);
        backRect.anchoredPosition = new Vector2(-HeaderPad, 0f);
        backRect.sizeDelta = new Vector2(HeaderButtonW, HeaderButtonH);
        Text backLabel = back.GetComponentInChildren<Text>();
        if (backLabel != null)
            backLabel.fontSize = 36;
        back.onClick.AddListener(ShowList);

        _talkIcon = CreateImage("ImageMessageTalkIcon", header.transform, Color.white);
        _talkIcon.sprite = MessageImages.Circle();
        RectTransform iconRect = _talkIcon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(16f, 0f);
        iconRect.sizeDelta = new Vector2(83f, 83f);

        _talkTitle = CreateText("TextMessageTalkTitle", header.transform, 31, TextAnchor.MiddleLeft);
        _talkTitle.color = Color.white;
        RectTransform titleRect = _talkTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(111f, 0f);
        titleRect.offsetMax = new Vector2(-(HeaderPad + HeaderButtonW + 12f), 0f);

        GameObject affection = new GameObject("Affection", typeof(RectTransform));
        affection.transform.SetParent(header.transform, false);
        _affectionRoot = affection;
        RectTransform affectionRect = affection.GetComponent<RectTransform>();
        affectionRect.anchorMin = new Vector2(0.5f, 0.5f);
        affectionRect.anchorMax = new Vector2(0.5f, 0.5f);
        affectionRect.pivot = new Vector2(0.5f, 0.5f);
        affectionRect.anchoredPosition = Vector2.zero;
        affectionRect.sizeDelta = new Vector2(210f, 96f);

        _affectionLevel = CreateText("Level", affection.transform, 22, TextAnchor.MiddleCenter);
        _affectionLevel.color = new Color(1f, 0.86f, 0.45f, 1f);
        _affectionLevel.horizontalOverflow = HorizontalWrapMode.Overflow;
        _affectionLevel.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform levelRect = _affectionLevel.rectTransform;
        levelRect.anchorMin = new Vector2(0f, 1f);
        levelRect.anchorMax = new Vector2(1f, 1f);
        levelRect.pivot = new Vector2(0.5f, 1f);
        levelRect.anchoredPosition = Vector2.zero;
        levelRect.sizeDelta = new Vector2(0f, 32f);

        _affectionValue = CreateText("Value", affection.transform, 22, TextAnchor.MiddleCenter);
        _affectionValue.color = Color.white;
        _affectionValue.horizontalOverflow = HorizontalWrapMode.Overflow;
        _affectionValue.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform valueRect = _affectionValue.rectTransform;
        valueRect.anchorMin = new Vector2(0f, 1f);
        valueRect.anchorMax = new Vector2(1f, 1f);
        valueRect.pivot = new Vector2(0.5f, 1f);
        valueRect.anchoredPosition = new Vector2(0f, -34f);
        valueRect.sizeDelta = new Vector2(0f, 32f);

        Image track = CreateImage("Track", affection.transform, new Color(1f, 1f, 1f, 0.2f));
        track.raycastTarget = false;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = Vector2.zero;
        trackRect.sizeDelta = new Vector2(0f, 16f);
        _affectionFill = CreateImage("Fill", track.transform, new Color(1f, 0.72f, 0.28f, 1f));
        _affectionFill.raycastTarget = false;
        Stretch(_affectionFill.rectTransform);
        affection.SetActive(false);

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

        GameObject dock = new GameObject("BondDock", typeof(RectTransform));
        dock.transform.SetParent(_talkPage.transform, false);
        _bondDock = dock.GetComponent<RectTransform>();
        _bondDock.anchorMin = new Vector2(0f, 0f);
        _bondDock.anchorMax = new Vector2(1f, 0f);
        _bondDock.pivot = new Vector2(0.5f, 0f);
        _bondDock.anchoredPosition = new Vector2(0f, InputBar);
        _bondDock.sizeDelta = new Vector2(0f, 0f);
        dock.SetActive(false);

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
        _orderTalk = "";
        _orderChoice = -1;
        _orderCharacterId = 0;
        _talkId = "";
        _newAfterLineId = 0;
        if (_talkPage != null)
            _talkPage.SetActive(false);
        if (_listPage != null)
            _listPage.SetActive(true);
        if (_game != null)
            _game.ReleaseHeldBond();
        FillList();
        if (_game != null)
            _game.RefreshMessageButton();
    }

    void OpenTalk(string talkId)
    {
        _thanksMotion = false;
        _thanksMotionTalk = "";
        _thanksMotionSerial = 0;
        _thanksMotionAt = 0f;
        _thanksPaintAt = 0f;
        _thanksLevelUp = false;
        _thanksLevelFrom = 1;
        _thanksLevelTo = 1;
        _thanksAfterFill = 0f;
        _orderTalk = "";
        _orderChoice = -1;
        _orderCharacterId = 0;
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
        PaintAffection();
        _newAfterLineId = 0;
        _guidePhase = 0;
        _orderTipPhase = 0;
        if (_game != null)
            _game.RefreshMessages();
        TakeUnreadCut();
        if (_game != null)
            _game.BondMarkSeen(_talkId);
        if (_game != null)
            _game.ReleaseHeldBond();
        FillTalk();
        if (_game != null)
            _game.RefreshMessageButton();
    }

    void FillList()
    {
        if (_listContent == null || _game == null || _game.Messages == null)
            return;
        _listClocks.Clear();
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
        nameRect.anchorMax = new Vector2(2f / 3f, 1f);
        nameRect.offsetMin = new Vector2(136f, 0f);
        nameRect.offsetMax = new Vector2(-8f, -8f);

        Text preview = CreateText("Preview", button.transform, 25, TextAnchor.MiddleLeft);
        preview.supportRichText = true;
        preview.text = row.Preview;
        preview.color = new Color(0.4f, 0.44f, 0.5f, 1f);
        RectTransform previewRect = preview.rectTransform;
        previewRect.anchorMin = new Vector2(0f, 0f);
        previewRect.anchorMax = new Vector2(2f / 3f, 0.5f);
        previewRect.offsetMin = new Vector2(136f, 8f);
        previewRect.offsetMax = new Vector2(-8f, 0f);

        CreateListMeters(button.transform, row, preview);

        if (row.Unread)
        {
            Image dot = CreateImage("Unread", button.transform, new Color(0.86f, 0.16f, 0.16f, 1f));
            dot.raycastTarget = false;
            dot.sprite = MessageImages.Circle();
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = new Vector2(1f, 1f);
            dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-10f, -10f);
            dotRect.sizeDelta = new Vector2(16f, 16f);
        }
    }

    void CreateListMeters(Transform parent, TalkRow row, Text preview)
    {
        if (parent == null || row == null || _game == null)
            return;
        MessageFace face = MessageRoster.Find(row.TalkId);
        int personId = face != null ? face.PersonId : 0;
        long left = 0;
        long total = 0;
        bool answer = _game.BondAnswer(row.TalkId, out left, out total);
        bool deadline = !answer && _game.BondDeadline(row.TalkId, out left, out total);
        if (personId <= 0 && !answer && !deadline)
            return;

        GameObject side = new GameObject("Meters", typeof(RectTransform));
        side.transform.SetParent(parent, false);
        RectTransform sideRect = side.GetComponent<RectTransform>();
        sideRect.anchorMin = new Vector2(2f / 3f, 0f);
        sideRect.anchorMax = Vector2.one;
        sideRect.offsetMin = new Vector2(8f, 12f);
        sideRect.offsetMax = new Vector2(-14f, -12f);

        if (personId > 0)
        {
            int points = _game.AffectionOfPerson(personId);
            if (points < 0)
                points = 0;
            int have;
            int need;
            BondBalance.LevelProgress(points, out have, out need);
            Text level = CreateText("Level", side.transform, 22, TextAnchor.MiddleLeft);
            level.text = "レベル" + BondBalance.Level(points).ToString();
            level.color = new Color(0.55f, 0.38f, 0.08f, 1f);
            level.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform levelRect = level.rectTransform;
            levelRect.anchorMin = new Vector2(0f, 1f);
            levelRect.anchorMax = new Vector2(1f, 1f);
            levelRect.pivot = new Vector2(0.5f, 1f);
            levelRect.anchoredPosition = Vector2.zero;
            levelRect.sizeDelta = new Vector2(0f, 26f);

            Image track = CreateImage("AffectionTrack", side.transform, new Color(0.82f, 0.80f, 0.74f, 1f));
            track.raycastTarget = false;
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0f, 1f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.anchoredPosition = new Vector2(0f, -30f);
            trackRect.sizeDelta = new Vector2(0f, 28f);
            Image fill = CreateImage("AffectionFill", track.transform, new Color(1f, 0.72f, 0.28f, 1f));
            fill.raycastTarget = false;
            PaintRatio(fill, need > 0 ? have / (float)need : 1f);
        }

        if (!answer && !deadline)
            return;
        Text clock = CreateText("Clock", side.transform, 22, TextAnchor.MiddleRight);
        clock.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        clock.horizontalOverflow = HorizontalWrapMode.Overflow;
        clock.text = ClockText(left);
        RectTransform clockRect = clock.rectTransform;
        clockRect.anchorMin = new Vector2(0f, 0f);
        clockRect.anchorMax = new Vector2(1f, 0f);
        clockRect.pivot = new Vector2(0.5f, 0f);
        clockRect.anchoredPosition = new Vector2(0f, 18f);
        clockRect.sizeDelta = new Vector2(0f, 22f);

        Color trackColor = answer ? new Color(0.42f, 0.16f, 0.16f, 1f) : new Color(0.75f, 0.72f, 0.64f, 1f);
        Image timerTrack = CreateImage("TimerTrack", side.transform, trackColor);
        timerTrack.raycastTarget = false;
        RectTransform timerRect = timerTrack.rectTransform;
        timerRect.anchorMin = new Vector2(0f, 0f);
        timerRect.anchorMax = new Vector2(1f, 0f);
        timerRect.pivot = new Vector2(0.5f, 0f);
        timerRect.anchoredPosition = Vector2.zero;
        timerRect.sizeDelta = new Vector2(0f, 14f);
        Image timerFill = CreateImage("TimerFill", timerTrack.transform, Color.white);
        timerFill.raycastTarget = false;
        bool grows = !answer && _game.BondOutgoing(row.TalkId);
        if (answer)
            PaintDecline(timerFill, left, total);
        else
            PaintWait(timerFill, left, total, grows);
        _listClocks.Add(new ListClock(row.TalkId, clock, timerFill, preview, answer, grows));
    }

    void TickListClocks()
    {
        for (int i = 0; i < _listClocks.Count; i++)
        {
            ListClock clock = _listClocks[i];
            if (clock == null)
                continue;
            long left;
            long total;
            bool alive = clock.Answer
                ? _game.BondAnswer(clock.TalkId, out left, out total)
                : _game.BondDeadline(clock.TalkId, out left, out total);
            if (!alive)
                continue;
            if (clock.Label != null)
                clock.Label.text = ClockText(left);
            if (clock.Preview != null)
            {
                string line = _game.BondPreview(clock.TalkId);
                if (!string.IsNullOrEmpty(line))
                    clock.Preview.text = line;
            }
            if (clock.Answer)
                PaintDecline(clock.Fill, left, total);
            else
                PaintWait(clock.Fill, left, total, clock.Grows);
        }
    }

    static void PaintRatio(Image fill, float ratio)
    {
        if (fill == null)
            return;
        if (ratio < 0f)
            ratio = 0f;
        if (ratio > 1f)
            ratio = 1f;
        fill.enabled = ratio > 0.001f;
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(ratio, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void PaintAffection()
    {
        MessageFace face = MessageRoster.Find(_talkId);
        int personId = face != null ? face.PersonId : 0;
        bool show = _affectionRoot != null && personId > 0 && _game != null;
        if (_affectionRoot != null)
            _affectionRoot.SetActive(show);
        if (_talkTitle != null)
        {
            RectTransform titleRect = _talkTitle.rectTransform;
            if (show)
            {
                titleRect.anchorMax = new Vector2(0.5f, 1f);
                titleRect.offsetMax = new Vector2(-113f, 0f);
            }
            else
            {
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.offsetMax = new Vector2(-(HeaderPad + HeaderButtonW + 12f), 0f);
            }
        }
        if (!show)
            return;
        int points = _game.AffectionOfPerson(personId);
        if (points < 0)
            points = 0;
        int have;
        int need;
        BondBalance.LevelProgress(points, out have, out need);
        if (_affectionLevel != null)
            _affectionLevel.text = "レベル" + BondBalance.Level(points).ToString();
        if (_affectionValue != null)
            _affectionValue.text = have.ToString() + " / " + need.ToString();
        float ratio = 1f;
        if (need > 0)
            ratio = have / (float)need;
        if (ratio < 0f)
            ratio = 0f;
        if (ratio > 1f)
            ratio = 1f;
        if (_affectionFill == null)
            return;
        _affectionFill.enabled = ratio > 0.001f;
        RectTransform fillRect = _affectionFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(ratio, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }

    void FillTalk(bool pinEnd = true)
    {
        if (_talkContent == null || _game == null || _game.Messages == null)
            return;
        Clear(_talkContent);
        _plates.Clear();
        KeepGuideHeld();
        KeepOrderTipHeld();
        PaintAffection();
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
        FillBond();
        PaintPrompt();
        Canvas.ForceUpdateCanvases();
        if (pinEnd && _talkScroll != null)
            _talkScroll.verticalNormalizedPosition = 0f;
        UpdateQuestBanners();
    }

    void FillBond()
    {
        if (_bondDock == null)
            return;
        _bondClock = null;
        _bondClockFill = null;
        _bondClockGrows = false;
        _bondDeclineFill = null;
        _bondStockLabel = null;
        _bondStockHead = "";
        _bondStockHave = long.MinValue;
        _orderRgbStocks.Clear();
        _thanksHad = null;
        _thanksGained = null;
        _thanksFlash = null;
        _thanksTrackRect = null;
        _thanksLevelLabel = null;
        _thanksPaintAt = 0f;
        Clear(_bondDock);
        float height = 0f;
        if (_game != null && !string.IsNullOrEmpty(_talkId))
        {
            List<BondCard> cards = _game.BondCards(_talkId);
            BondCard current = null;
            for (int i = 0; i < cards.Count; i++)
            {
                BondCard card = cards[i];
                if (card == null || card.Tone == 4)
                    continue;
                current = card;
            }
            bool ordering = current != null && current.Tone == BondBalance.ToneThanks && _orderTalk == _talkId;
            if (current != null && !ordering)
                height = CreateBondCard(current);
            else if (ordering)
            {
                height = CreateOrderCard();
                if (height < 1f)
                    height = CreateBondCard(current);
            }
            else
            {
                List<BondFavor> favors = _game.BondFavors(_talkId);
                if (favors != null && favors.Count > 0)
                    height = CreateFavorCard(favors);
                else if (current != null)
                    height = CreateBondCard(current);
            }
        }
        PlaceBondDock(height);
    }

    void PlaceBondDock(float height)
    {
        if (_bondDock == null)
            return;
        bool show = height > 1f;
        _bondDock.gameObject.SetActive(show);
        float scrollBottom = InputBar + 36f;
        float bandY = InputBar + 8f;
        if (show)
        {
            _bondDock.sizeDelta = new Vector2(0f, height);
            scrollBottom = InputBar + height + 8f;
            bandY = scrollBottom;
        }
        if (_talkScroll != null)
        {
            RectTransform scrollRect = _talkScroll.GetComponent<RectTransform>();
            scrollRect.offsetMin = new Vector2(0f, scrollBottom);
            scrollRect.offsetMax = new Vector2(0f, -Header);
        }
        if (_jumpBottom != null)
            _jumpBottom.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, bandY);
    }

    float CreateBondCard(BondCard card)
    {
        if (card == null || _bondDock == null)
            return 0f;
        string body = card.Body ?? "";
        bool buttons = card.Accept || card.Decline || card.Deliver || card.Receive;
        bool timer = card.Timer && card.TimerTotalMs > 0;
        bool log = !string.IsNullOrEmpty(card.Log);
        bool thanks = card.Tone == BondBalance.ToneThanks;
        bool kept = thanks || card.Tone == BondBalance.ToneDecline || card.Tone == BondBalance.StateOutgoing;
        bool gauge = thanks || card.ReceiveDone;
        int lines = CountLines(body);
        if (log)
            lines += 1;
        float height = 52f + lines * 40f;
        if (card.Tone == BondBalance.StateOutgoing && lines < 2)
            height += (2 - lines) * 40f;
        if (timer || kept || card.Receive)
            height += 60f;
        if (buttons || kept)
            height += 96f;
        GameObject row = new GameObject("Bond_" + card.Serial.ToString(), typeof(RectTransform));
        row.transform.SetParent(_bondDock, false);
        Stretch(row.GetComponent<RectTransform>());
        Image bubble = CreateImage("Bubble", row.transform, BondTone(card.Tone));
        RectTransform bubbleRect = bubble.rectTransform;
        bubbleRect.anchorMin = Vector2.zero;
        bubbleRect.anchorMax = Vector2.one;
        bubbleRect.offsetMin = new Vector2(16f, 8f);
        bubbleRect.offsetMax = new Vector2(-16f, -8f);
        Text label = CreateText("Text", bubble.transform, 27, TextAnchor.UpperLeft);
        label.supportRichText = true;
        string shown = card.RgbText ? ColorRgbLine(body, card.RgbChannel) : body;
        label.text = ColorStock(shown, card.StockShort);
        RememberBondStock(label, shown);
        label.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        label.verticalOverflow = VerticalWrapMode.Overflow;
        float textBottom = 16f;
        if (buttons || kept)
            textBottom = 96f;
        if (timer || kept || card.Receive)
            textBottom += 60f;
        float textLeft = 104f;
        PlacePartnerIcon(bubble.transform, 12f, -8f, 80f);
        float textTop = 12f;
        if (log)
        {
            Text logLabel = CreateText("Log", bubble.transform, 24, TextAnchor.UpperLeft);
            logLabel.supportRichText = true;
            logLabel.text = card.Log;
            logLabel.color = new Color(0.45f, 0.45f, 0.45f, 1f);
            logLabel.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform logRect = logLabel.rectTransform;
            logRect.anchorMin = new Vector2(0f, 1f);
            logRect.anchorMax = new Vector2(1f, 1f);
            logRect.offsetMin = new Vector2(card.Chip ? textLeft + 56f : textLeft, -44f);
            logRect.offsetMax = new Vector2(-16f, -8f);
            textTop = 44f;
        }
        if (card.Chip)
        {
            PlaceColorChip(bubble.transform, card.ChipR, card.ChipG, card.ChipB, textLeft, -14f, true);
            textLeft += 56f;
        }
        else if (card.CharacterId != 0 && PlaceCharacterFace(bubble.transform, card.CharacterId, textLeft, -10f))
            textLeft += 48f;
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(textLeft, textBottom);
        textRect.offsetMax = new Vector2(-16f, -textTop);
        string talkId = _talkId;
        if (timer)
            CreateBondTimer(bubble.transform, card, buttons || kept ? 84f : 12f, card.Tone == BondBalance.StateOutgoing);
        else if (gauge)
            CreateThanksGauge(bubble.transform, card, 84f);
        if (thanks)
            CreateOrderButton(bubble.transform, talkId, _game != null && _game.BondOrdersOpen());
        if (card.Accept && card.Decline)
        {
            Button accept = CreateButton("Accept", bubble.transform, "依頼を受ける", new Color(0.22f, 0.45f, 0.82f, 1f));
            PlaceBondButton(accept, 0f, 0.5f, 12f);
            Text acceptText = accept.GetComponentInChildren<Text>();
            if (acceptText != null)
                acceptText.fontSize = 22;
            accept.onClick.AddListener(() => PushBondAccept(talkId));
            Button decline = CreateButton("Decline", bubble.transform, "依頼を受けない", new Color(0.42f, 0.16f, 0.16f, 1f));
            PlaceBondButton(decline, 0.5f, 1f, 12f);
            Text declineText = decline.GetComponentInChildren<Text>();
            if (declineText != null)
                declineText.fontSize = 22;
            _bondDeclineFill = CreateImage("DeclineFill", decline.transform, new Color(0.80f, 0.22f, 0.20f, 1f));
            _bondDeclineFill.raycastTarget = false;
            _bondDeclineFill.transform.SetAsFirstSibling();
            PaintDecline(_bondDeclineFill, card.AnswerLeftMs, card.AnswerTotalMs);
            decline.onClick.AddListener(() => PushBondDecline(talkId));
        }
        else if (card.Deliver)
        {
            Button deliver = CreateButton("Deliver", bubble.transform, "送る", new Color(0.22f, 0.42f, 0.72f, 1f));
            PlaceBondButton(deliver, 0f, 1f, 12f);
            deliver.interactable = card.DeliverEnabled;
            if (!card.DeliverEnabled)
            {
                Image image = deliver.GetComponent<Image>();
                if (image != null)
                    image.color = new Color(0.55f, 0.56f, 0.58f, 1f);
            }
            deliver.onClick.AddListener(() => PushBondDeliver(talkId));
        }
        else if (card.Receive)
        {
            bool failed = card.ReceiveFailed;
            bool done = card.ReceiveDone || failed;
            string caption = failed ? "失敗した" : done ? "受け取った" : "受け取る";
            Color color = done ? new Color(0.55f, 0.56f, 0.58f, 1f) : new Color(0.25f, 0.50f, 0.40f, 1f);
            Button receive = CreateButton("Receive", bubble.transform, caption, color);
            PlaceBondButton(receive, 0f, done ? 0.58f : 1f, 12f);
            if (done)
            {
                receive.interactable = false;
                receive.transition = Selectable.Transition.None;
            }
            else
                receive.onClick.AddListener(() => PushBondReceive(talkId));
        }
        return height;
    }

    static string ColorRgbLine(string body, int channel)
    {
        if (string.IsNullOrEmpty(body))
            return "";
        string letter = channel == 1 ? "G" : channel == 2 ? "B" : "R";
        string hex = channel == 1 ? "#14B02A" : channel == 2 ? "#2A62FF" : "#FF2A2A";
        int split = body.IndexOf('\n');
        string first = split < 0 ? body : body.Substring(0, split);
        string rest = split < 0 ? "" : body.Substring(split);
        int at = first.IndexOf(letter);
        if (at < 0)
            return body;
        return first.Substring(0, at) + "<color=" + hex + ">" + letter + "</color>" + first.Substring(at + letter.Length) + rest;
    }

    static string ColorStock(string body, bool shortfall)
    {
        if (!shortfall || string.IsNullOrEmpty(body))
            return body ?? "";
        int split = body.IndexOf('\n');
        if (split < 0 || split >= body.Length - 1)
            return body;
        return body.Substring(0, split + 1) + "<color=#C62828>" + body.Substring(split + 1) + "</color>";
    }

    void RememberBondStock(Text label, string shown)
    {
        _bondStockLabel = null;
        _bondStockHead = "";
        _bondStockHave = long.MinValue;
        if (label == null || string.IsNullOrEmpty(shown))
            return;
        int split = shown.IndexOf('\n');
        if (split < 0 || split >= shown.Length - 1)
            return;
        _bondStockLabel = label;
        _bondStockHead = shown.Substring(0, split + 1);
    }

    // 依頼カードの（所持 / 必要）は、開いたあとの生産でも最新にする。
    void PaintBondStock()
    {
        if (_bondStockLabel == null || _game == null || _talkPage == null || !_talkPage.activeSelf)
            return;
        long have;
        string line;
        bool shortfall;
        if (!_game.BondStockLine(_talkId, out have, out line, out shortfall))
            return;
        if (have == _bondStockHave)
            return;
        _bondStockHave = have;
        _bondStockLabel.text = ColorStock(_bondStockHead + line, shortfall);
    }

    float CreateOrderCard()
    {
        if (_game == null || _bondDock == null || string.IsNullOrEmpty(_talkId))
            return 0f;
        int kind = _game.BondOrderKind(_talkId);
        if (kind == 0)
            return 0f;
        if (kind == BondBalance.KindPixel)
            return CreatePixelOrder();
        List<BondOrderChoice> choices = _game.BondOrderChoices(_talkId);
        if (choices == null || choices.Count == 0)
            return 0f;
        if (_orderChoice < 0 || _orderChoice >= choices.Count)
            return CreateOrderChoices(choices, kind);
        return CreateOrderAmounts(choices[_orderChoice]);
    }

    float CreatePixelOrder()
    {
        if (_orderCharacterId == 0)
        {
            List<BondOrderChoice> characters = _game.BondOrderCharacterChoices(_talkId);
            return CreatePixelCharacters(characters);
        }
        List<BondOrderChoice> colors = _game.BondOrderColorChoices(_talkId, _orderCharacterId);
        if (colors == null || _orderChoice < 0 || _orderChoice >= colors.Count)
            return CreatePixelColors(colors);
        return CreateOrderAmounts(colors[_orderChoice]);
    }

    float CreatePixelCharacters(List<BondOrderChoice> choices)
    {
        int count = choices != null ? choices.Count : 0;
        float list = 24f + count * 76f;
        if (list > 440f)
            list = 440f;
        float height = 96f + list;
        Transform content = BeginOrderCard("キャラを選ぶ", height, true);
        string talkId = _talkId;
        for (int i = 0; i < count; i++)
        {
            BondOrderChoice choice = choices[i];
            if (choice == null)
                continue;
            uint characterId = choice.CharacterId;
            Button button = CreateButton("OrderCharacter" + i.ToString(), content, choice.Label ?? "", new Color(0.25f, 0.50f, 0.40f, 1f));
            OrderRow(button);
            PlaceOrderFace(button, characterId);
            button.onClick.AddListener(() => PushBondOrderCharacter(talkId, characterId));
        }
        return height;
    }

    float CreatePixelColors(List<BondOrderChoice> choices)
    {
        int count = choices != null ? choices.Count : 0;
        float list = 24f + count * 76f;
        if (list > 440f)
            list = 440f;
        float height = 96f + list;
        string name = _game.BondCharacterName(_orderCharacterId);
        Transform content = BeginOrderCard(name + "のカラー", height, true, _orderCharacterId);
        string talkId = _talkId;
        for (int i = 0; i < count; i++)
        {
            BondOrderChoice choice = choices[i];
            if (choice == null)
                continue;
            int index = i;
            Color color = choice.Locked ? new Color(0.55f, 0.56f, 0.58f, 1f) : new Color(0.25f, 0.50f, 0.40f, 1f);
            Button button = CreateButton("OrderColor" + i.ToString(), content, "", color);
            OrderRow(button);
            PlaceColorChip(button.transform, (int)choice.R, (int)choice.G, (int)choice.B, 12f, 0f, false);
            Text hidden = button.GetComponentInChildren<Text>();
            if (hidden != null)
                hidden.gameObject.SetActive(false);
            PlaceColorColumns(button.transform, new string[]
            {
                BondBalance.ColorText((int)choice.R, (int)choice.G, (int)choice.B),
                choice.Bonus ? "2倍" : "",
                "1体" + UiNumber.Format(choice.Need) + "ピクセル",
                "所持 " + UiNumber.Format(choice.Owned)
            });
            if (choice.Locked)
            {
                button.interactable = false;
                button.transition = Selectable.Transition.None;
            }
            else
                button.onClick.AddListener(() => PushBondOrderPick(talkId, index));
        }
        return height;
    }

    float CreateOrderChoices(List<BondOrderChoice> choices, int kind)
    {
        string title = kind == BondBalance.KindRgb ? "RGBを選ぶ" : kind == BondBalance.KindPixel ? "色を選ぶ" : "キャラを選ぶ";
        float list = 24f + choices.Count * 76f;
        if (list > 440f)
            list = 440f;
        float height = 96f + list;
        Transform content = BeginOrderCard(title, height, true);
        string talkId = _talkId;
        bool rgb = kind == BondBalance.KindRgb;
        for (int i = 0; i < choices.Count; i++)
        {
            BondOrderChoice choice = choices[i];
            if (choice == null)
                continue;
            int index = i;
            Color color = choice.Locked
                ? new Color(0.55f, 0.56f, 0.58f, 1f)
                : rgb ? OrderRgbTrackColor(choice) : OrderChoiceColor(choice);
            Button button = CreateButton("OrderChoice" + i.ToString(), content, choice.Label ?? "", color);
            OrderRow(button);
            if (choice.Kind == BondBalance.KindCharacter)
            {
                PlaceOrderFace(button, choice.CharacterId);
                if (choice.SizeSteps > 0)
                    PlaceOrderSizeWarn(button);
            }
            if (rgb)
                PlaceOrderRgbStock(button, choice);
            if (choice.Locked)
            {
                button.interactable = false;
                button.transition = Selectable.Transition.None;
            }
            else
                button.onClick.AddListener(() => PushBondOrderPick(talkId, index));
        }
        return height;
    }

    float CreateOrderAmounts(BondOrderChoice choice)
    {
        float height = 96f + 4f * 76f;
        int received = _game.BondOrderReceived(_talkId);
        string heading = choice != null && !string.IsNullOrEmpty(choice.Label) ? choice.Label : "個数を選ぶ";
        int sizeSteps = choice != null && choice.Kind == BondBalance.KindCharacter ? choice.SizeSteps : 0;
        int kind = choice != null ? choice.Kind : BondBalance.KindPixel;
        int colorStepsMore = 0;
        if (choice != null && kind == BondBalance.KindPixel)
            colorStepsMore = BondBalance.ColorSteps(choice.R, choice.G, choice.B) - _game.BondOrderColorSteps(_talkId);
        int cap = BondBalance.OrderSuccess(kind, received, received, sizeSteps, colorStepsMore);
        string title = heading + "　難易度" + received.ToString() + "まで" + cap.ToString() + "%";
        uint headerCharacter = choice != null ? choice.CharacterId : 0;
        Transform content = BeginOrderCard(title, height, false, headerCharacter);
        string talkId = _talkId;
        int level = BondBalance.Level(_game.BondPointsOfTalk(talkId));
        bool bonus = choice != null && choice.Bonus;
        for (int difficulty = 1; difficulty <= 4; difficulty++)
        {
            int picked = difficulty;
            int count = BondBalance.OrderCount(kind, difficulty, level, bonus);
            string unit = kind == BondBalance.KindCharacter ? "体" : "個";
            long delay = BondBalance.OrderDelayMs(difficulty, level);
            int chance = BondBalance.OrderSuccess(kind, difficulty, received, sizeSteps, colorStepsMore);
            int affection = BondBalance.OrderAffection(difficulty, level, kind);
            Button button = CreateButton("OrderAmount" + difficulty.ToString(), content, "", new Color(0.25f, 0.50f, 0.40f, 1f));
            LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 68f;
            layout.preferredHeight = 68f;
            Text hidden = button.GetComponentInChildren<Text>();
            if (hidden != null)
                hidden.gameObject.SetActive(false);
            PlaceOrderAmountParts(button.transform, new string[]
            {
                BoldDigits("難易度" + difficulty.ToString()),
                BoldDigits(count.ToString() + unit),
                BoldDigits(BondBalance.OrderTimeText(delay)),
                BoldDigits("成功" + chance.ToString() + "%"),
                BoldDigits("好感度+" + affection.ToString())
            });
            button.onClick.AddListener(() => PushBondOrderSend(talkId, picked));
        }
        return height;
    }

    void PlaceOrderAmountParts(Transform parent, string[] parts)
    {
        if (parent == null || parts == null)
            return;
        for (int i = 0; i < parts.Length; i++)
        {
            Text text = CreateText("Part" + i.ToString(), parent, 26, TextAnchor.MiddleCenter);
            text.supportRichText = true;
            text.text = parts[i] ?? "";
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(i / (float)parts.Length, 0f);
            rect.anchorMax = new Vector2((i + 1) / (float)parts.Length, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    static string BoldDigits(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        System.Text.StringBuilder built = new System.Text.StringBuilder();
        bool digit = false;
        for (int i = 0; i < text.Length; i++)
        {
            bool now = text[i] >= '0' && text[i] <= '9';
            if (now && !digit)
                built.Append("<b>");
            if (!now && digit)
                built.Append("</b>");
            built.Append(text[i]);
            digit = now;
        }
        if (digit)
            built.Append("</b>");
        return built.ToString();
    }

    Transform BeginOrderCard(string title, float height, bool scrollList, uint headerCharacter = 0)
    {
        GameObject row = new GameObject("BondOrder", typeof(RectTransform));
        row.transform.SetParent(_bondDock, false);
        Stretch(row.GetComponent<RectTransform>());
        Image bubble = CreateImage("Bubble", row.transform, new Color(0.90f, 0.96f, 0.90f, 1f));
        RectTransform bubbleRect = bubble.rectTransform;
        bubbleRect.anchorMin = Vector2.zero;
        bubbleRect.anchorMax = Vector2.one;
        bubbleRect.offsetMin = new Vector2(16f, 8f);
        bubbleRect.offsetMax = new Vector2(-16f, -8f);
        float textLeft = 16f;
        if (headerCharacter != 0 && PlaceOrderHeaderFace(bubble.transform, headerCharacter))
            textLeft = 76f;
        Text label = CreateText("Text", bubble.transform, 22, TextAnchor.MiddleLeft);
        label.text = title ?? "";
        label.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.offsetMin = new Vector2(textLeft, -72f);
        textRect.offsetMax = new Vector2(-140f, -4f);
        Button back = CreateButton("OrderBack", bubble.transform, "戻る", new Color(0.30f, 0.34f, 0.42f, 1f));
        RectTransform backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(1f, 1f);
        backRect.anchorMax = new Vector2(1f, 1f);
        backRect.pivot = new Vector2(1f, 1f);
        backRect.anchoredPosition = new Vector2(-12f, -8f);
        backRect.sizeDelta = new Vector2(120f, 48f);
        Text backText = back.GetComponentInChildren<Text>();
        if (backText != null)
            backText.fontSize = 22;
        string talkId = _talkId;
        back.onClick.AddListener(() => PushBondOrderBack(talkId));
        if (!scrollList)
        {
            GameObject content = new GameObject("Amounts", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(bubble.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = new Vector2(8f, 8f);
            contentRect.offsetMax = new Vector2(-8f, -76f);
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return content.transform;
        }
        return CreateScroll("OrderScroll", bubble.transform, 76f, 8f);
    }

    static Color OrderChoiceColor(BondOrderChoice choice)
    {
        if (choice != null && choice.Kind == BondBalance.KindRgb)
        {
            if (choice.Channel == 1)
                return new Color(0.16f, 0.48f, 0.24f, 1f);
            if (choice.Channel == 2)
                return new Color(0.18f, 0.36f, 0.78f, 1f);
            return new Color(0.72f, 0.22f, 0.20f, 1f);
        }
        return new Color(0.25f, 0.50f, 0.40f, 1f);
    }

    static void OrderRow(Button button)
    {
        if (button == null)
            return;
        LayoutElement layout = button.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 68f;
        layout.preferredHeight = 68f;
    }

    void PlaceOrderRgbStock(Button button, BondOrderChoice choice)
    {
        if (button == null || choice == null)
            return;
        Color fillColor = choice.Locked
            ? new Color(0.62f, 0.63f, 0.65f, 1f)
            : OrderRgbFillColor(choice);
        Image fill = CreateImage("RgbFill", button.transform, fillColor);
        fill.raycastTarget = false;
        fill.transform.SetAsFirstSibling();
        Stretch(fill.rectTransform);
        Text name = button.GetComponentInChildren<Text>();
        if (name != null)
        {
            name.alignment = TextAnchor.MiddleCenter;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform nameRect = name.rectTransform;
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
        }
        Text amount = CreateText("RgbAmount", button.transform, 22, TextAnchor.MiddleRight);
        amount.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        amount.horizontalOverflow = HorizontalWrapMode.Overflow;
        amount.verticalOverflow = VerticalWrapMode.Overflow;
        amount.raycastTarget = false;
        RectTransform amountRect = amount.rectTransform;
        Stretch(amountRect);
        amountRect.offsetMin = new Vector2(16f, 0f);
        amountRect.offsetMax = new Vector2(-16f, 0f);
        Outline outline = amount.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.09f, 0.12f, 0.85f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        OrderRgbStock stock = new OrderRgbStock();
        stock.Channel = choice.Channel;
        stock.Fill = fill;
        stock.Label = amount;
        stock.Have = ulong.MaxValue;
        stock.Max = ulong.MaxValue;
        _orderRgbStocks.Add(stock);
        PaintOrderRgbStock(stock);
    }

    static Color OrderRgbFillColor(BondOrderChoice choice)
    {
        if (choice != null && choice.Channel == 1)
            return new Color(0.28f, 0.92f, 0.42f, 1f);
        if (choice != null && choice.Channel == 2)
            return new Color(0.32f, 0.58f, 1f, 1f);
        return new Color(1f, 0.38f, 0.34f, 1f);
    }

    static Color OrderRgbTrackColor(BondOrderChoice choice)
    {
        Color fill = OrderChoiceColor(choice);
        return Color.Lerp(fill, new Color(0.42f, 0.44f, 0.48f, 1f), 0.62f);
    }

    void PaintOrderRgbStocks()
    {
        if (_orderRgbStocks.Count == 0 || _game == null || _talkPage == null || !_talkPage.activeSelf)
            return;
        for (int i = 0; i < _orderRgbStocks.Count; i++)
            PaintOrderRgbStock(_orderRgbStocks[i]);
    }

    void PaintOrderRgbStock(OrderRgbStock stock)
    {
        if (stock == null || stock.Label == null || stock.Fill == null || _game == null)
            return;
        ulong have = _game.BondRgb(stock.Channel);
        ulong max = _game.BondRgbMax(stock.Channel);
        if (have == stock.Have && max == stock.Max)
            return;
        stock.Have = have;
        stock.Max = max;
        stock.Label.text = UiNumber.Format(have) + " / " + UiNumber.Format(max);
        float ratio = 0f;
        if (max > 0)
            ratio = (float)((double)have / (double)max);
        PaintRatio(stock.Fill, ratio);
    }

    // 色、2倍、1体あたり、所持。色の文字数が違っても、各列の左端は揃う。
    void PlaceColorColumns(Transform parent, string[] parts)
    {
        if (parent == null || parts == null || parts.Length == 0)
            return;
        float[] cuts = { 0f, 0.40f, 0.52f, 0.78f, 1f };
        int count = parts.Length;
        if (count > cuts.Length - 1)
            count = cuts.Length - 1;
        for (int i = 0; i < count; i++)
        {
            Text text = CreateText("ColorPart" + i.ToString(), parent, 22, TextAnchor.MiddleLeft);
            text.supportRichText = true;
            text.text = parts[i] ?? "";
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            if (i == 0)
            {
                Outline outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(cuts[i], 0f);
            rect.anchorMax = new Vector2(cuts[i + 1], 1f);
            float left = i == 0 ? 64f : 0f;
            float right = i == count - 1 ? -8f : 0f;
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
        }
    }

    bool PlaceOrderHeaderFace(Transform parent, uint characterId)
    {
        Sprite sprite = BondFace(characterId);
        if (sprite == null || parent == null)
            return false;
        Image face = CreateImage("HeaderFace", parent, Color.white);
        face.sprite = sprite;
        face.preserveAspect = true;
        face.raycastTarget = false;
        RectTransform rect = face.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(12f, -8f);
        rect.sizeDelta = new Vector2(56f, 56f);
        return true;
    }

    void PlaceOrderSizeWarn(Button button)
    {
        if (button == null)
            return;
        Text name = button.GetComponentInChildren<Text>();
        if (name == null)
            return;
        name.supportRichText = true;
        name.horizontalOverflow = HorizontalWrapMode.Overflow;
        name.text = name.text + "　<b><color=#FFF4B0>依頼されたキャラより大きいです</color></b>";
    }

    void PlaceOrderFace(Button button, uint characterId)
    {
        if (button == null || !PlaceCharacterFace(button.transform, characterId, 12f, -14f))
            return;
        Text text = button.GetComponentInChildren<Text>();
        if (text == null)
            return;
        text.alignment = TextAnchor.MiddleLeft;
        RectTransform rect = text.rectTransform;
        rect.offsetMin = new Vector2(60f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);
    }

    void PushBondOrderCharacter(string talkId, uint characterId)
    {
        if (_talkId != talkId)
            return;
        _orderCharacterId = characterId;
        _orderChoice = -1;
        FillTalk(false);
    }

    void PushBondOrderPick(string talkId, int index)
    {
        if (_talkId != talkId)
            return;
        _orderChoice = index;
        FillTalk(false);
    }

    void PushBondOrderBack(string talkId)
    {
        if (_talkId != talkId)
            return;
        if (_orderChoice >= 0)
            _orderChoice = -1;
        else if (_orderCharacterId != 0)
            _orderCharacterId = 0;
        else
            _orderTalk = "";
        FillTalk(false);
    }

    void PushBondOrderSend(string talkId, int difficulty)
    {
        if (_game == null || _talkId != talkId)
            return;
        _game.BondOrder(talkId, _orderCharacterId, _orderChoice, difficulty);
        _orderTalk = "";
        _orderChoice = -1;
        _orderCharacterId = 0;
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    float CreateFavorCard(List<BondFavor> favors)
    {
        if (favors == null || _bondDock == null)
            return 0f;
        const string title = "お願い";
        float height = 96f + favors.Count * 76f;
        GameObject row = new GameObject("BondFavor", typeof(RectTransform));
        row.transform.SetParent(_bondDock, false);
        Stretch(row.GetComponent<RectTransform>());
        Image bubble = CreateImage("Bubble", row.transform, new Color(0.90f, 0.96f, 0.90f, 1f));
        RectTransform bubbleRect = bubble.rectTransform;
        bubbleRect.anchorMin = Vector2.zero;
        bubbleRect.anchorMax = Vector2.one;
        bubbleRect.offsetMin = new Vector2(16f, 8f);
        bubbleRect.offsetMax = new Vector2(-16f, -8f);
        Text label = CreateText("Text", bubble.transform, 27, TextAnchor.UpperLeft);
        label.text = title;
        label.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(0f, -12f);
        textRect.sizeDelta = new Vector2(-32f, 40f);
        string talkId = _talkId;
        for (int i = 0; i < favors.Count; i++)
        {
            BondFavor favor = favors[i];
            if (favor == null)
                continue;
            int index = i;
            Button button = CreateButton("Favor" + i.ToString(), bubble.transform, favor.Label ?? "", new Color(0.25f, 0.50f, 0.40f, 1f));
            PlaceBondButton(button, 0f, 1f, 12f + (favors.Count - 1 - i) * 76f);
            if (favor.Kind == BondBalance.KindPixel)
                PlaceFavorChip(button, (int)favor.R, (int)favor.G, (int)favor.B);
            button.onClick.AddListener(() => PushBondAsk(talkId, index));
        }
        return height;
    }

    void PlaceFavorChip(Button button, int red, int green, int blue)
    {
        if (button == null)
            return;
        PlaceColorChip(button.transform, red, green, blue, 12f, 0f, false);
        Text text = button.GetComponentInChildren<Text>();
        if (text == null)
            return;
        text.alignment = TextAnchor.MiddleLeft;
        RectTransform rect = text.rectTransform;
        rect.offsetMin = new Vector2(64f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);
    }

    void PlacePartnerIcon(Transform parent, float x, float y, float size)
    {
        if (parent == null)
            return;
        MessageFace face = MessageRoster.Find(_talkId);
        Image icon = CreateImage("Partner", parent, Color.white);
        PaintFace(icon, face, face != null ? face.IconFile : "");
        icon.raycastTarget = false;
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(size, size);
    }

    bool PlaceCharacterFace(Transform parent, uint characterId, float x, float y)
    {
        Sprite sprite = BondFace(characterId);
        if (sprite == null || parent == null)
            return false;
        Image face = CreateImage("CharacterFace", parent, Color.white);
        face.sprite = sprite;
        face.preserveAspect = true;
        face.raycastTarget = false;
        RectTransform rect = face.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(40f, 40f);
        return true;
    }

    Sprite BondFace(uint characterId)
    {
        if (_game == null || characterId == 0)
            return null;
        CharacterClass character = _game.GetCharacter(characterId);
        if (character == null || character.ImageTexture2D == null)
            return null;
        character.ImageTexture2D.filterMode = FilterMode.Point;
        int key = character.ID > int.MaxValue ? int.MaxValue : (int)character.ID;
        int texId = character.ImageTexture2D.GetInstanceID();
        Sprite existing;
        int cached;
        if (_bondFaceTex.TryGetValue(key, out cached) && cached == texId && _bondFaces.TryGetValue(key, out existing) && existing != null)
            return existing;
        if (_bondFaces.TryGetValue(key, out existing) && existing != null)
            ControllerProduction.DestroyRuntime(existing);
        Sprite sprite = Sprite.Create(
            character.ImageTexture2D,
            new Rect(0f, 0f, character.ImageTexture2D.width, character.ImageTexture2D.height),
            new Vector2(0.5f, 0.5f),
            100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        ControllerProduction.MarkRuntime(sprite);
        _bondFaces[key] = sprite;
        _bondFaceTex[key] = texId;
        return sprite;
    }

    static void PlaceColorChip(Transform parent, int red, int green, int blue, float x, float y, bool top)
    {
        if (red < 0)
            red = 0;
        if (green < 0)
            green = 0;
        if (blue < 0)
            blue = 0;
        if (red > 255)
            red = 255;
        if (green > 255)
            green = 255;
        if (blue > 255)
            blue = 255;
        Image chip = CreateImage("ColorChip", parent, new Color(red / 255f, green / 255f, blue / 255f, 1f));
        chip.raycastTarget = false;
        ControllerProduction.StyleColorChip(chip);
        RectTransform rect = chip.rectTransform;
        if (top)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
        }
        else
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
        }
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(28f, 28f);
    }

    void CreateBondTimer(Transform parent, BondCard card, float bottom, bool grows)
    {
        Image track = CreateImage("TimerTrack", parent, new Color(0.75f, 0.72f, 0.64f, 1f));
        track.raycastTarget = false;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.offsetMin = new Vector2(16f, bottom + 4f);
        trackRect.offsetMax = new Vector2(-112f, bottom + 36f);
        _bondClockFill = CreateImage("TimerFill", track.transform, Color.white);
        _bondClockFill.raycastTarget = false;
        Stretch(_bondClockFill.rectTransform);
        _bondClock = CreateText("Timer", parent, 24, TextAnchor.MiddleRight);
        _bondClock.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        _bondClock.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform clockRect = _bondClock.rectTransform;
        clockRect.anchorMin = new Vector2(1f, 0f);
        clockRect.anchorMax = new Vector2(1f, 0f);
        clockRect.pivot = new Vector2(1f, 0f);
        clockRect.anchoredPosition = new Vector2(-16f, bottom + 6f);
        clockRect.sizeDelta = new Vector2(96f, 28f);
        _bondClockGrows = grows;
        PaintBondClock(card.TimerLeftMs, card.TimerTotalMs);
    }

    void CreateThanksGauge(Transform parent, BondCard card, float bottom)
    {
        if (parent == null || card == null)
            return;
        BuildThanksMotion(card);
        bool play = _thanksMotion && _thanksMotionTalk == _talkId && (_thanksMotionSerial == 0 || _thanksMotionSerial == card.Serial);
        if (play && _thanksMotionSerial == 0)
        {
            _thanksMotionSerial = card.Serial;
            _thanksMotionAt = Time.unscaledTime;
        }
        int shownLevel = play && _thanksLevelUp ? _thanksLevelFrom : _thanksLevelTo;
        Text level = CreateText("AffectionLevel", parent, 22, TextAnchor.MiddleLeft);
        level.text = "レベル" + shownLevel.ToString();
        level.color = new Color(0.55f, 0.38f, 0.08f, 1f);
        level.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform levelRect = level.rectTransform;
        levelRect.anchorMin = new Vector2(0f, 0f);
        levelRect.anchorMax = new Vector2(0f, 0f);
        levelRect.pivot = new Vector2(0f, 0f);
        levelRect.anchoredPosition = new Vector2(16f, bottom + 40f);
        levelRect.sizeDelta = new Vector2(220f, 28f);
        _thanksLevelLabel = level;

        Image track = CreateImage("AffectionTrack", parent, new Color(0.75f, 0.72f, 0.64f, 1f));
        track.raycastTarget = false;
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0.5f);
        float trackBottom = bottom + 4f;
        float trackTop = bottom + 36f;
        float trackMid = (trackBottom + trackTop) * 0.5f;
        trackRect.offsetMin = new Vector2(16f, trackMid - 16f);
        trackRect.offsetMax = new Vector2(-16f, trackMid + 16f);
        _thanksTrackRect = trackRect;

        _thanksHad = CreateImage("AffectionHad", track.transform, ThanksHadColor);
        _thanksHad.raycastTarget = false;
        _thanksGained = CreateImage("AffectionGained", track.transform, ThanksGainedColor);
        _thanksGained.raycastTarget = false;
        _thanksFlash = CreateImage("AffectionFlash", track.transform, new Color(ThanksFlashColor.r, ThanksFlashColor.g, ThanksFlashColor.b, 0f));
        _thanksFlash.raycastTarget = false;
        Stretch(_thanksFlash.rectTransform);
        _thanksFlash.enabled = false;

        _thanksPaintAt = 0f;
        bool moving = play && card.AffectionGain > 0 && _thanksMotionAt > 0f
            && (_thanksLevelUp || _thanksOrange - _thanksYellow > 0.001f);
        if (moving)
        {
            float elapsed = Time.unscaledTime - _thanksMotionAt;
            if (elapsed < 0f)
                elapsed = 0f;
            ApplyThanksMotion(elapsed);
            if (elapsed < ThanksMotionDuration())
                _thanksPaintAt = _thanksMotionAt;
        }
        else
            ApplyThanksMotion(ThanksMotionDuration() + 0.001f);
        if (card.AffectionGain <= 0)
            return;
        Text gain = CreateText("AffectionGain", parent, 24, TextAnchor.MiddleRight);
        gain.text = "好感度 +" + card.AffectionGain.ToString();
        gain.color = new Color(0.15f, 0.16f, 0.18f, 1f);
        gain.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform gainRect = gain.rectTransform;
        gainRect.anchorMin = new Vector2(0.58f, 0f);
        gainRect.anchorMax = new Vector2(1f, 0f);
        gainRect.pivot = new Vector2(0.5f, 0.5f);
        gainRect.offsetMin = new Vector2(4f, 28f);
        gainRect.offsetMax = new Vector2(-16f, 60f);
    }

    void CreateOrderButton(Transform parent, string talkId, bool open)
    {
        if (parent == null)
            return;
        string caption = open ? "クエスト発注" : "クエスト発注\nモアとバトル１\n100階で開放";
        Color color = open ? new Color(0.25f, 0.50f, 0.40f, 1f) : new Color(0.55f, 0.56f, 0.58f, 1f);
        Button order = CreateButton("Order", parent, caption, color);
        PlaceBondButton(order, 0f, 0.58f, 12f);
        Text text = order.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.fontSize = open ? 24 : 18;
            text.lineSpacing = 0.85f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }
        order.interactable = open;
        if (!open)
        {
            order.transition = Selectable.Transition.None;
            return;
        }
        order.onClick.AddListener(() => PushBondOrder(talkId));
    }

    void TickThanksPaint()
    {
        if (_thanksHad == null || _thanksPaintAt <= 0f)
            return;
        float elapsed = Time.unscaledTime - _thanksMotionAt;
        if (elapsed < 0f)
            elapsed = 0f;
        ApplyThanksMotion(elapsed);
        if (elapsed >= ThanksMotionDuration())
            _thanksPaintAt = 0f;
    }

    void BuildThanksMotion(BondCard card)
    {
        _thanksYellow = 0f;
        _thanksOrange = 0f;
        _thanksAfterFill = 0f;
        _thanksLevelUp = false;
        _thanksLevelFrom = 1;
        _thanksLevelTo = 1;
        if (card == null)
            return;
        int points = card.AffectionPoints;
        if (points < 0)
            points = 0;
        int gain = card.AffectionGain;
        if (gain < 0)
            gain = 0;
        if (gain > points)
            gain = points;
        int before = points - gain;
        if (before < 0)
            before = 0;
        _thanksLevelFrom = BondBalance.Level(before);
        _thanksLevelTo = BondBalance.Level(points);
        _thanksYellow = LevelFillRatio(before);
        _thanksAfterFill = LevelFillRatio(points);
        _thanksLevelUp = _thanksLevelTo > _thanksLevelFrom;
        if (_thanksLevelUp)
            _thanksOrange = 1f;
        else
            _thanksOrange = _thanksAfterFill;
    }

    float ThanksMotionDuration()
    {
        return LevelGaugeMotion.Duration(_thanksLevelUp, _thanksYellow, _thanksLevelUp ? _thanksAfterFill : _thanksOrange, _thanksLevelFrom, _thanksLevelTo);
    }

    void ApplyThanksMotion(float elapsed)
    {
        float after = _thanksLevelUp ? _thanksAfterFill : _thanksOrange;
        LevelGaugeMotion.Sample sample = LevelGaugeMotion.Evaluate(elapsed, _thanksLevelUp, _thanksYellow, after, _thanksLevelFrom, _thanksLevelTo);
        SetThanksLevel(sample.Level);
        if (sample.Flash > 0f)
        {
            PaintThanksBars(1f, 1f);
            PaintThanksFlash(sample.Flash);
            return;
        }
        PaintThanksBars(sample.Edge, sample.GainedTo);
        ClearThanksFlash();
    }

    void PaintThanksBars(float edge, float gainedTo)
    {
        if (edge < 0f)
            edge = 0f;
        if (edge > 1f)
            edge = 1f;
        if (gainedTo < edge)
            gainedTo = edge;
        if (gainedTo > 1f)
            gainedTo = 1f;
        PaintSpan(_thanksHad, 0f, edge);
        PaintSpan(_thanksGained, edge, gainedTo);
        if (_thanksHad != null)
            _thanksHad.color = ThanksHadColor;
        if (_thanksGained != null)
            _thanksGained.color = ThanksGainedColor;
    }

    void PaintThanksFlash(float u)
    {
        float bulge = LevelGaugeMotion.Bulge(u);
        if (_thanksTrackRect != null)
        {
            float scale = 1f + LevelGaugeMotion.FlashBulge * bulge;
            _thanksTrackRect.localScale = new Vector3(scale, 1f + LevelGaugeMotion.FlashBulge * 0.7f * bulge, 1f);
        }
        Color lit = Color.Lerp(ThanksHadColor, ThanksFlashColor, bulge);
        if (_thanksHad != null)
        {
            _thanksHad.color = lit;
            PaintSpan(_thanksHad, 0f, 1f);
        }
        if (_thanksGained != null)
        {
            _thanksGained.color = lit;
            PaintSpan(_thanksGained, 0f, 0f);
        }
        if (_thanksFlash != null)
        {
            _thanksFlash.enabled = bulge > 0.02f;
            _thanksFlash.color = new Color(ThanksFlashColor.r, ThanksFlashColor.g, ThanksFlashColor.b, 0.62f * bulge);
        }
    }

    void ClearThanksFlash()
    {
        if (_thanksTrackRect != null)
            _thanksTrackRect.localScale = Vector3.one;
        if (_thanksHad != null)
            _thanksHad.color = ThanksHadColor;
        if (_thanksGained != null)
            _thanksGained.color = ThanksGainedColor;
        if (_thanksFlash != null)
        {
            _thanksFlash.enabled = false;
            _thanksFlash.color = new Color(ThanksFlashColor.r, ThanksFlashColor.g, ThanksFlashColor.b, 0f);
        }
    }

    void SetThanksLevel(int level)
    {
        if (_thanksLevelLabel == null)
            return;
        if (level < 1)
            level = 1;
        _thanksLevelLabel.text = "レベル" + level.ToString();
    }

    static float LevelFillRatio(int points)
    {
        if (points < 0)
            points = 0;
        int start = BondBalance.LevelStart(points);
        int next = BondBalance.NextNeed(points);
        if (next <= points || next <= start)
            return 1f;
        float ratio = (points - start) / (float)(next - start);
        if (ratio < 0f)
            return 0f;
        if (ratio > 1f)
            return 1f;
        return ratio;
    }

    static void PaintSpan(Image fill, float from, float to)
    {
        if (fill == null)
            return;
        if (from < 0f)
            from = 0f;
        if (to > 1f)
            to = 1f;
        if (to < from)
            to = from;
        fill.enabled = to - from > 0.001f;
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = new Vector2(from, 0f);
        rect.anchorMax = new Vector2(to, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    void PaintBondClock(long leftMs, long totalMs)
    {
        if (leftMs < 0)
            leftMs = 0;
        if (totalMs < 1)
            totalMs = 1;
        if (leftMs > totalMs)
            leftMs = totalMs;
        if (_bondClock != null)
            _bondClock.text = ClockText(leftMs);
        if (_bondClockFill == null)
            return;
        PaintWait(_bondClockFill, leftMs, totalMs, _bondClockGrows);
    }

    static void PaintWait(Image fill, long leftMs, long totalMs, bool grows)
    {
        if (fill == null)
            return;
        if (leftMs < 0)
            leftMs = 0;
        if (totalMs < 1)
            totalMs = 1;
        if (leftMs > totalMs)
            leftMs = totalMs;
        float remain = leftMs / (float)totalMs;
        PaintRatio(fill, grows ? 1f - remain : remain);
        fill.color = TimerFillColor(grows ? 1f : remain);
    }

    static void PaintDecline(Image fill, long leftMs, long totalMs)
    {
        if (fill == null)
            return;
        if (leftMs < 0)
            leftMs = 0;
        if (totalMs < 1)
            totalMs = 1;
        if (leftMs > totalMs)
            leftMs = totalMs;
        PaintRatio(fill, leftMs / (float)totalMs);
        fill.color = new Color(0.80f, 0.22f, 0.20f, 1f);
    }

    static void PaintTimer(Image fill, float ratio)
    {
        PaintRatio(fill, ratio);
        if (fill != null)
            fill.color = TimerFillColor(ratio);
    }

    static Color TimerFillColor(float ratio)
    {
        if (ratio < 0.2f)
            return new Color(0.86f, 0.22f, 0.18f, 1f);
        if (ratio < 0.5f)
            return new Color(0.95f, 0.55f, 0.12f, 1f);
        return new Color(0.29f, 0.62f, 0.45f, 1f);
    }

    static string ClockText(long leftMs)
    {
        if (leftMs < 0)
            leftMs = 0;
        long seconds = (leftMs + 999L) / 1000L;
        long minutes = seconds / 60L;
        long remain = seconds % 60L;
        return minutes.ToString("00") + ":" + remain.ToString("00");
    }

    static Color BondTone(int tone)
    {
        if (tone == BondBalance.StateOffered)
            return new Color(1f, 0.96f, 0.86f, 1f);
        if (tone == BondBalance.StateIncoming)
            return new Color(0.90f, 0.95f, 1f, 1f);
        if (tone == BondBalance.StateOutgoing)
            return new Color(0.94f, 0.90f, 1f, 1f);
        if (tone == BondBalance.StateReady)
            return new Color(0.90f, 0.96f, 0.90f, 1f);
        if (tone == BondBalance.ToneThanks || tone == BondBalance.ToneDecline)
            return new Color(1f, 0.95f, 0.88f, 1f);
        return new Color(0.94f, 0.94f, 0.94f, 1f);
    }

    static void PlaceBondButton(Button button, float xMin, float xMax, float bottom)
    {
        if (button == null)
            return;
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(xMin, 0f);
        rect.anchorMax = new Vector2(xMax, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(8f, bottom);
        rect.offsetMax = new Vector2(-8f, bottom + 64f);
    }

    void PushBondAccept(string talkId)
    {
        if (_game == null)
            return;
        _game.BondAccept(talkId);
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    void PushBondDecline(string talkId)
    {
        if (_game == null)
            return;
        _game.BondDecline(talkId);
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    void PushBondDeliver(string talkId)
    {
        if (_game == null)
            return;
        _thanksMotion = true;
        _thanksMotionTalk = talkId;
        _thanksMotionSerial = 0;
        _thanksMotionAt = 0f;
        _orderTalk = "";
        _orderChoice = -1;
        _orderCharacterId = 0;
        _game.BondDeliver(talkId);
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    void PushBondReceive(string talkId)
    {
        if (_game == null)
            return;
        _thanksMotion = true;
        _thanksMotionTalk = talkId;
        _thanksMotionSerial = 0;
        _thanksMotionAt = 0f;
        _game.BondReceive(talkId);
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
    }

    void PushBondOrder(string talkId)
    {
        _orderTalk = talkId ?? "";
        _orderChoice = -1;
        _orderCharacterId = 0;
        FillTalk();
    }

    void PushBondAsk(string talkId, int index)
    {
        if (_game == null)
            return;
        _game.BondAsk(talkId, index);
        _orderTalk = "";
        _orderChoice = -1;
        _orderCharacterId = 0;
        FillTalk();
        FillList();
        _game.RefreshMessageButton();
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
        bool orderTip = !guide && OrderTipUnread(read);
        bool hello = !guide && !orderTip && HelloReplyUnread(read);
        if (_newAfterLineId == 0 && read != 0)
            _newAfterLineId = read;
        _game.Messages.MarkRead(_talkId);
        _game.NoteMessageRead();
        if (guide)
            ArmGuide();
        else if (orderTip)
            ArmOrderTip();
        else if (hello)
            ArmHello();
    }

    int HelloMineLineId()
    {
        if (_talkId == "chigusa")
            return MessageScripts.ChigusaHelloLine;
        if (_talkId == "moa")
            return MessageScripts.MoaHelloLine;
        if (_talkId == "souga")
            return MessageScripts.SougaHelloLine;
        return 0;
    }

    // あいさつの「よろしく」が、まだ自分の送信モーションを見ていないとき。
    bool HelloReplyUnread(int read)
    {
        int mineId = HelloMineLineId();
        if (mineId == 0)
            return false;
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        int mine = order.IndexOf(mineId);
        if (mine < 0)
            return false;
        if (read == 0)
            return true;
        int readIndex = order.IndexOf(read);
        if (readIndex < 0)
            return true;
        return readIndex < mine;
    }

    void ArmHello()
    {
        if (_ownPhase != 0)
            return;
        int lineId = HelloMineLineId();
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        int mine = order.IndexOf(lineId);
        for (int i = mine; i < order.Count; i++)
            HoldLine(order[i]);
        PlayOwnSend(lineId, TextOf(lineId));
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
        if (_guidePhase != 0 || _orderTipPhase != 0)
            return;
        _guidePhase = 1;
        HoldLine(MessageScripts.GuideAckLine);
        PlayOwnSend(MessageScripts.GuideMineLine, TextOf(MessageScripts.GuideMineLine));
    }

    bool OrderTipUnread(int read)
    {
        if (_talkId != "itsumen")
            return false;
        List<int> order = _game.Messages.Save.OrderOf(_talkId);
        int mine = order.IndexOf(MessageScripts.OrderTipMine1);
        if (mine < 0)
            return false;
        if (read == 0)
            return true;
        int readIndex = order.IndexOf(read);
        if (readIndex < 0)
            return true;
        return readIndex < mine;
    }

    void ArmOrderTip()
    {
        if (_orderTipPhase != 0 || _guidePhase != 0 || _ownPhase != 0)
            return;
        _orderTipPhase = 1;
        HoldLine(MessageScripts.OrderTipMine1);
        HoldLine(MessageScripts.OrderTipAsagi1);
        HoldLine(MessageScripts.OrderTipHinata1);
        HoldLine(MessageScripts.OrderTipMine2);
        HoldLine(MessageScripts.OrderTipAsagi2);
        HoldLine(MessageScripts.OrderTipHinata2);
        PlayOwnSend(MessageScripts.OrderTipMine1, TextOf(MessageScripts.OrderTipMine1));
    }

    void KeepOrderTipHeld()
    {
        if (_orderTipPhase <= 0 || _orderTipPhase >= 7)
            return;
        if (_orderTipPhase <= 1)
            HoldLine(MessageScripts.OrderTipMine1);
        if (_orderTipPhase <= 2)
            HoldLine(MessageScripts.OrderTipAsagi1);
        if (_orderTipPhase <= 3)
            HoldLine(MessageScripts.OrderTipHinata1);
        if (_orderTipPhase <= 4)
            HoldLine(MessageScripts.OrderTipMine2);
        if (_orderTipPhase <= 5)
            HoldLine(MessageScripts.OrderTipAsagi2);
        if (_orderTipPhase <= 6)
            HoldLine(MessageScripts.OrderTipHinata2);
    }

    void BeginOrderTipNpc(string name, int nextPhase)
    {
        _orderTipPhase = nextPhase;
        ShowTyping(name, "送信中");
        _orderTipUntil = Time.unscaledTime + 1f;
        FillTalk();
    }

    void TickOrderTip()
    {
        float now = Time.unscaledTime;
        if (now >= _typingStepAt + 0.08f)
        {
            _typingStepAt = now;
            _typingPhase = (_typingPhase + 1) % 6;
            PaintTyping();
        }
        if (now < _orderTipUntil)
            return;
        if (_typingRow != null)
            _typingRow.SetActive(false);
        if (_orderTipPhase == 2)
        {
            ReleaseLine(MessageScripts.OrderTipAsagi1);
            BeginOrderTipNpc("ヒナタ", 3);
            return;
        }
        if (_orderTipPhase == 3)
        {
            ReleaseLine(MessageScripts.OrderTipHinata1);
            _orderTipPhase = 4;
            PlayOwnSend(MessageScripts.OrderTipMine2, TextOf(MessageScripts.OrderTipMine2));
            FillTalk();
            return;
        }
        if (_orderTipPhase == 5)
        {
            ReleaseLine(MessageScripts.OrderTipAsagi2);
            BeginOrderTipNpc("ヒナタ", 6);
            return;
        }
        if (_orderTipPhase == 6)
        {
            ReleaseLine(MessageScripts.OrderTipHinata2);
            _orderTipPhase = 7;
            FillTalk();
        }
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

    // 自分の発言を、1秒待ってから入力欄へ1文字0.15秒で打ち、送信ボタンを押してから出す。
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
            _ownUntil = now + 0.15f;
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
            _ownUntil = now + 0.15f;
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
        SetSendBlink(false);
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
        AppendLines(lines, offer.Prompt);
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

        string acceptLabel = string.IsNullOrEmpty(offer.AcceptLabel) ? "はい" : offer.AcceptLabel;
        Button yes = CreateButton("ButtonMessageAccept_" + offer.TalkId + "_" + offer.OfferId.ToString(), bubble.transform, acceptLabel, new Color(0.28f, 0.55f, 0.34f, 1f));
        RectTransform yesRect = yes.GetComponent<RectTransform>();
        yesRect.anchorMin = new Vector2(0.5f, 0f);
        yesRect.anchorMax = new Vector2(0.5f, 0f);
        yesRect.pivot = new Vector2(0.5f, 0f);
        yesRect.anchoredPosition = new Vector2(0f, 12f);
        yesRect.sizeDelta = new Vector2(acceptLabel.Length > 2 ? 168f : 120f, 56f);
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
            SetSendBlink(false);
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
        SetSendBlink(prompt.Enabled);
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

    // こちらから送れるあいだ、送信ボタンをゆっくり点滅させる。
    void SetSendBlink(bool on)
    {
        _sendBlink = on && _send != null;
        if (_send == null)
            return;
        _sendBlinkGroup = _send.GetComponent<CanvasGroup>();
        if (_sendBlinkGroup == null)
            _sendBlinkGroup = _send.gameObject.AddComponent<CanvasGroup>();
        if (!_sendBlink)
            _sendBlinkGroup.alpha = 1f;
    }

    void TickSendBlink()
    {
        if (!_sendBlink || _sendBlinkGroup == null)
            return;
        // 約2.5秒で1往復。誘導用の他点滅より遅め。
        float wave = Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / 2.5f)) * 0.5f + 0.5f;
        _sendBlinkGroup.alpha = Mathf.Lerp(0.25f, 1f, wave);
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
        TickSendBlink();
        PaintBondStock();
        PaintOrderRgbStocks();
        TickThanksPaint();
        if (_ownPhase != 0)
        {
            if (!TickOwnSend())
                return;
            if (_guidePhase == 1)
            {
                BeginGuideReply();
                return;
            }
            if (_orderTipPhase == 1)
            {
                BeginOrderTipNpc("アサギ", 2);
                return;
            }
            if (_orderTipPhase == 4)
            {
                BeginOrderTipNpc("アサギ", 5);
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
        if (_orderTipPhase == 2 || _orderTipPhase == 3 || _orderTipPhase == 5 || _orderTipPhase == 6)
        {
            TickOrderTip();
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
        _orderTipPhase = 0;
        _ownPhase = 0;
        _ownCount = 0;
        SetSendBlink(false);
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

    sealed class ListClock
    {
        public string TalkId;
        public Text Label;
        public Text Preview;
        public Image Fill;
        public bool Answer;
        public bool Grows;

        public ListClock(string talkId, Text label, Image fill, Text preview, bool answer, bool grows)
        {
            TalkId = talkId;
            Label = label;
            Fill = fill;
            Preview = preview;
            Answer = answer;
            Grows = grows;
        }
    }

    sealed class OrderRgbStock
    {
        public int Channel;
        public Image Fill;
        public Text Label;
        public ulong Have;
        public ulong Max;
    }
}
