using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 画面の一番手前に出すクエスト一覧。バトル画面が閉じていても開ける。
// 上のタブでメイン・デイリー・サブを分ける。メインは定義をすべて、サブは進んでいるものだけ。
public sealed class QuestBoard
{
    const float TitlePad = 4f;
    const float TitleScrollSpeed = 42f;
    const float TitleStartHold = 0.9f;
    const float TitleEndHold = 1.1f;
    const float TabBarTop = 88f;
    const float TabBarHeight = 72f;
    const float ListTop = 172f;
    static readonly Color TabOn = new Color(0.27f, 0.55f, 0.92f, 1f);
    static readonly Color TabOff = new Color(0.13f, 0.20f, 0.34f, 1f);

    ControllerProduction _production;
    Font _font;
    GameObject _root;
    RectTransform _content;
    ScrollRect _scroll;
    Button _mainTab;
    Button _dailyTab;
    Button _subTab;
    GameObject _mainBadge;
    Text _mainBadgeText;
    GameObject _dailyBadge;
    Text _dailyBadgeText;
    GameObject _subBadge;
    Text _subBadgeText;
    static Sprite _circle;
    // 0=メイン 1=デイリー 2=サブ
    int _tab;
    int _choiceId;
    readonly List<QuestDef> _visible = new List<QuestDef>();
    readonly List<Row> _rows = new List<Row>();
    readonly List<DailyRow> _dailyRows = new List<DailyRow>();

    public bool IsOpen
    {
        get { return _root != null && _root.activeSelf; }
    }

    public void Build(Transform parent, Font font, ControllerProduction production)
    {
        _production = production;
        _font = font;
        _root = new GameObject("PanelQuest", typeof(RectTransform), typeof(Image));
        _root.transform.SetParent(parent, false);
        Image background = _root.GetComponent<Image>();
        background.color = new Color(0.05f, 0.06f, 0.09f, 0.96f);
        Stretch(_root.GetComponent<RectTransform>());

        Text title = CreateText("TextQuestTitle", _root.transform, 42, TextAnchor.MiddleCenter);
        title.text = "クエスト";
        title.color = Color.white;
        PlaceTop(title.rectTransform, 16f, 0f, 400f, 48f);

        Button close = CreateButton("ButtonQuestClose", _root.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f), 32);
        PlaceTop(close.GetComponent<RectTransform>(), 12f, 430f, 140f, 68f);
        close.onClick.AddListener(Close);

        GameObject tabs = new GameObject("QuestTabs", typeof(RectTransform));
        tabs.transform.SetParent(_root.transform, false);
        RectTransform tabBar = tabs.GetComponent<RectTransform>();
        tabBar.anchorMin = new Vector2(0f, 1f);
        tabBar.anchorMax = new Vector2(1f, 1f);
        tabBar.pivot = new Vector2(0.5f, 1f);
        tabBar.offsetMin = new Vector2(24f, -(TabBarTop + TabBarHeight));
        tabBar.offsetMax = new Vector2(-24f, -TabBarTop);
        _mainTab = CreateButton("ButtonQuestMain", tabs.transform, "メイン", TabOn, 28);
        _dailyTab = CreateButton("ButtonQuestDaily", tabs.transform, "デイリー", TabOff, 28);
        _subTab = CreateButton("ButtonQuestSub", tabs.transform, "サブ", TabOff, 28);
        PlaceTabThird(_mainTab.GetComponent<RectTransform>(), 0);
        PlaceTabThird(_dailyTab.GetComponent<RectTransform>(), 1);
        PlaceTabThird(_subTab.GetComponent<RectTransform>(), 2);
        _mainTab.onClick.AddListener(ShowMainTab);
        _dailyTab.onClick.AddListener(ShowDailyTab);
        _subTab.onClick.AddListener(ShowSubTab);
        BuildTabBadge(_mainTab, out _mainBadge, out _mainBadgeText);
        BuildTabBadge(_dailyTab, out _dailyBadge, out _dailyBadgeText);
        BuildTabBadge(_subTab, out _subBadge, out _subBadgeText);
        PaintTabs();

        GameObject scrollObject = new GameObject("QuestScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObject.transform.SetParent(_root.transform, false);
        Image scrollImage = scrollObject.GetComponent<Image>();
        scrollImage.color = new Color(0f, 0f, 0f, 0.15f);
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(24f, 24f);
        scrollRect.offsetMax = new Vector2(-24f, -ListTop);
        _scroll = scrollObject.GetComponent<ScrollRect>();
        _scroll.horizontal = false;
        _scroll.vertical = true;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 40f;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObject.transform, false);
        Image viewportImage = viewport.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        Stretch(viewport.GetComponent<RectTransform>());
        _scroll.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        _content = content.GetComponent<RectTransform>();
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.anchoredPosition = Vector2.zero;
        _content.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _scroll.content = _content;

        _root.SetActive(false);
    }

    public void Open()
    {
        if (_root == null || _production == null)
            return;
        _choiceId = 0;
        _tab = 0;
        PaintTabs();
        _root.SetActive(true);
        Transform overlay = _root.transform.parent;
        if (overlay != null && overlay.parent != null)
            overlay.SetAsLastSibling();
        _root.transform.SetAsLastSibling();
        Rebuild(true);
    }

    public void Close()
    {
        _choiceId = 0;
        if (_root != null)
            _root.SetActive(false);
    }

    public void Refresh()
    {
        if (!IsOpen || _production == null)
            return;
        Rebuild(false);
    }

    public void Tick()
    {
        if (!IsOpen)
            return;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < _rows.Count; i++)
            TickTitleMarquee(_rows[i], dt);
    }

    void Rebuild(bool toTop)
    {
        float position = 1f;
        if (!toTop && _scroll != null)
            position = _scroll.verticalNormalizedPosition;
        if (_production != null)
            _production.EnsureDailyQuests();
        PaintTabBadges();
        if (_tab == 1)
        {
            bool dailyRebuilt = !DailyRowsMatch();
            if (dailyRebuilt)
                BuildDailyRows();
            UpdateDailyRows();
            if (toTop || dailyRebuilt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
                if (_scroll != null)
                    _scroll.verticalNormalizedPosition = toTop ? 1f : position;
            }
            return;
        }
        _production.CollectVisibleQuests(_visible);
        ApplyTabFilter();
        if (_choiceId != 0 && !StillChoosing())
            _choiceId = 0;
        bool rebuilt = !SameOrder();
        if (rebuilt)
            BuildRows();
        UpdateRows();
        if (toTop || rebuilt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            UpdateRows();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            if (_scroll != null)
            {
                if (toTop && _tab == 0)
                    ScrollToFirstOpenMain();
                else
                    _scroll.verticalNormalizedPosition = toTop ? 1f : position;
            }
        }
    }

    // メインは定義をすべて。未受け取りが上、受け取り済みは下に残す。サブは進んでいるものだけ。
    void ApplyTabFilter()
    {
        if (_tab == 0)
        {
            _visible.Clear();
            QuestDef[] all = QuestCatalog.All;
            for (int i = 0; i < all.Length; i++)
            {
                QuestDef def = all[i];
                if (def != null && def.Main)
                    _visible.Add(def);
            }
            _visible.Sort(CompareMainQuest);
            return;
        }
        for (int i = _visible.Count - 1; i >= 0; i--)
        {
            QuestDef def = _visible[i];
            if (def == null || def.Main)
                _visible.RemoveAt(i);
        }
    }

    int CompareMainQuest(QuestDef a, QuestDef b)
    {
        if (a == null && b == null)
            return 0;
        if (a == null)
            return 1;
        if (b == null)
            return -1;
        int claimed = (_production.IsQuestClaimed(a) ? 1 : 0) - (_production.IsQuestClaimed(b) ? 1 : 0);
        if (claimed != 0)
            return claimed;
        return a.Id - b.Id;
    }

    void ShowMainTab()
    {
        if (_tab == 0)
            return;
        _tab = 0;
        _choiceId = 0;
        PaintTabs();
        Rebuild(true);
    }

    void ShowDailyTab()
    {
        if (_tab == 1)
            return;
        _tab = 1;
        _choiceId = 0;
        PaintTabs();
        Rebuild(true);
    }

    void ShowSubTab()
    {
        if (_tab == 2)
            return;
        _tab = 2;
        _choiceId = 0;
        PaintTabs();
        Rebuild(true);
    }

    void PaintTabs()
    {
        if (_mainTab != null)
            _mainTab.GetComponent<Image>().color = _tab == 0 ? TabOn : TabOff;
        if (_dailyTab != null)
            _dailyTab.GetComponent<Image>().color = _tab == 1 ? TabOn : TabOff;
        if (_subTab != null)
            _subTab.GetComponent<Image>().color = _tab == 2 ? TabOn : TabOff;
    }

    // 一覧を入れ替える前に数える。メインは受け取れるもの、サブは今出ているうち受け取れるもの。
    void PaintTabBadges()
    {
        int main = 0;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (def != null && def.Main && _production.IsQuestClaimable(def))
                main++;
        }
        int sub = 0;
        List<QuestDef> subList = new List<QuestDef>();
        if (_production != null)
        {
            _production.CollectVisibleQuests(subList);
            for (int i = 0; i < subList.Count; i++)
            {
                QuestDef def = subList[i];
                if (def != null && !def.Main && _production.IsQuestClaimable(def))
                    sub++;
            }
        }
        int daily = _production != null ? _production.DailyQuests.ClaimableCount() : 0;
        ShowTabBadge(_mainBadge, _mainBadgeText, main);
        ShowTabBadge(_dailyBadge, _dailyBadgeText, daily);
        ShowTabBadge(_subBadge, _subBadgeText, sub);
    }

    void BuildTabBadge(Button tab, out GameObject badge, out Text label)
    {
        Image image = CreateImage("ImageQuestTabBadge", tab.transform);
        image.sprite = Circle();
        image.color = new Color(0.86f, 0.16f, 0.16f, 1f);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-28f, 0f);
        rect.sizeDelta = new Vector2(40f, 40f);
        label = CreateText("Text", image.transform, 22, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = 22;
        badge = image.gameObject;
        badge.SetActive(false);
    }

    static void ShowTabBadge(GameObject badge, Text label, int count)
    {
        if (badge == null)
            return;
        if (count <= 0)
        {
            badge.SetActive(false);
            return;
        }
        badge.SetActive(true);
        badge.transform.SetAsLastSibling();
        if (label != null)
            label.text = count.ToString();
    }

    static Sprite Circle()
    {
        if (_circle != null)
            return _circle;
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        float radius = (size - 1) * 0.5f;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - radius;
                float dy = y - radius;
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.75f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        _circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return _circle;
    }

    void ScrollToFirstOpenMain()
    {
        if (_scroll == null)
            return;
        int index = 0;
        for (int i = 0; i < _visible.Count; i++)
        {
            if (!_production.IsQuestClaimed(_visible[i]))
            {
                index = i;
                break;
            }
        }
        if (index <= 0 || index >= _rows.Count || _content == null)
        {
            _scroll.verticalNormalizedPosition = 1f;
            return;
        }
        Canvas.ForceUpdateCanvases();
        RectTransform row = _rows[index].Root;
        float viewHeight = _scroll.viewport != null ? _scroll.viewport.rect.height : 0f;
        float range = _content.rect.height - viewHeight;
        if (row == null || range <= 1f)
        {
            _scroll.verticalNormalizedPosition = 1f;
            return;
        }
        float top = -row.anchoredPosition.y - row.rect.height * (1f - row.pivot.y);
        if (top < 0f)
            top = 0f;
        float normalized = 1f - top / range;
        if (normalized < 0f)
            normalized = 0f;
        if (normalized > 1f)
            normalized = 1f;
        _scroll.verticalNormalizedPosition = normalized;
    }

    bool StillChoosing()
    {
        for (int i = 0; i < _visible.Count; i++)
        {
            if (_visible[i].Id == _choiceId && _production.IsQuestClaimable(_visible[i]))
                return true;
        }
        return false;
    }

    bool SameOrder()
    {
        if (_rows.Count != _visible.Count)
            return false;
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Id != _visible[i].Id)
                return false;
        }
        return true;
    }

    void BuildRows()
    {
        for (int i = _content.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(_content.GetChild(i).gameObject);
        _rows.Clear();
        for (int i = 0; i < _visible.Count; i++)
            _rows.Add(CreateRow(_visible[i]));
    }

    void UpdateRows()
    {
        for (int i = 0; i < _rows.Count; i++)
            Paint(_rows[i], _visible[i]);
    }

    Row CreateRow(QuestDef def)
    {
        GameObject rowObject = new GameObject("QuestRow" + def.Id.ToString(), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        rowObject.transform.SetParent(_content, false);
        Image background = rowObject.GetComponent<Image>();
        background.color = new Color(0.16f, 0.18f, 0.24f, 1f);
        LayoutElement element = rowObject.GetComponent<LayoutElement>();
        element.minHeight = 360f;
        element.preferredHeight = 360f;

        Row row = new Row();
        row.Id = def.Id;
        row.Root = rowObject.GetComponent<RectTransform>();
        GameObject titleClip = new GameObject("TitleClip", typeof(RectTransform), typeof(RectMask2D));
        titleClip.transform.SetParent(rowObject.transform, false);
        row.TitleClip = titleClip.GetComponent<RectTransform>();
        StretchTop(row.TitleClip, 16f, 370f, 10f, 48f);
        row.Title = CreateText("Title", titleClip.transform, 34, TextAnchor.MiddleLeft);
        row.Title.color = Color.white;
        row.Title.horizontalOverflow = HorizontalWrapMode.Overflow;
        row.Title.verticalOverflow = VerticalWrapMode.Overflow;
        row.Fraction = CreateText("Fraction", rowObject.transform, 30, TextAnchor.MiddleLeft);
        row.Fraction.color = Color.white;
        row.Bar = CreateBar(rowObject.transform);

        row.Claim = CreateButton("Claim", rowObject.transform, "受け取る", new Color(0.28f, 0.55f, 0.34f, 1f), 28);
        RectTransform claimRect = row.Claim.GetComponent<RectTransform>();
        claimRect.anchorMin = new Vector2(1f, 1f);
        claimRect.anchorMax = new Vector2(1f, 1f);
        claimRect.pivot = new Vector2(1f, 1f);
        claimRect.anchoredPosition = new Vector2(-12f, -10f);
        claimRect.sizeDelta = new Vector2(210f, 320f);
        row.ClaimLabel = row.Claim.GetComponentInChildren<Text>();
        ColorBlock claimColors = row.Claim.colors;
        claimColors.disabledColor = Color.white;
        row.Claim.colors = claimColors;
        int claimId = def.Id;
        row.Claim.onClick.AddListener(() => PushClaim(claimId));

        row.Lock = CreateButton("Lock", rowObject.transform, "ロック", new Color(0.28f, 0.30f, 0.36f, 1f), 26);
        RectTransform lockRect = row.Lock.GetComponent<RectTransform>();
        lockRect.anchorMin = new Vector2(1f, 1f);
        lockRect.anchorMax = new Vector2(1f, 1f);
        lockRect.pivot = new Vector2(1f, 1f);
        lockRect.anchoredPosition = new Vector2(-234f, -10f);
        lockRect.sizeDelta = new Vector2(120f, 52f);
        row.LockLabel = row.Lock.GetComponentInChildren<Text>();
        int lockId = def.Id;
        row.Lock.onClick.AddListener(() => ToggleLock(lockId));

        GameObject choices = new GameObject("Choices", typeof(RectTransform));
        choices.transform.SetParent(rowObject.transform, false);
        RectTransform choiceRect = choices.GetComponent<RectTransform>();
        choiceRect.anchorMin = new Vector2(1f, 1f);
        choiceRect.anchorMax = new Vector2(1f, 1f);
        choiceRect.pivot = new Vector2(1f, 1f);
        choiceRect.anchoredPosition = new Vector2(-12f, -10f);
        choiceRect.sizeDelta = new Vector2(210f, 320f);
        row.PixelChoice = CreateButton("Pixel", choices.transform, "ピクセル生成枠+3", new Color(0.25f, 0.48f, 0.72f, 1f), 24);
        PlaceChoice(row.PixelChoice.GetComponent<RectTransform>(), 0f, 120f);
        row.CharacterChoice = CreateButton("Character", choices.transform, "キャラ生成枠+3", new Color(0.72f, 0.42f, 0.22f, 1f), 24);
        PlaceChoice(row.CharacterChoice.GetComponent<RectTransform>(), 124f, 120f);
        int choiceQuest = def.Id;
        row.PixelChoice.onClick.AddListener(() => ChooseReward(choiceQuest, 1));
        row.CharacterChoice.onClick.AddListener(() => ChooseReward(choiceQuest, 2));
        row.Choices = choices;
        return row;
    }

    void Paint(Row row, QuestDef def)
    {
        bool cleared = _production.IsQuestCleared(def);
        bool claimed = _production.IsQuestClaimed(def);
        bool claimable = _production.IsQuestClaimable(def);
        bool choosing = claimable && QuestCatalog.ChoosesProductionSlot(def) && _choiceId == def.Id;
        QuestRecord record;
        int choice = 0;
        if (_production.TryQuestRecord(def.Id, out record) && record != null)
            choice = record.Choice;
        string title = _production.MaskLockedStageNames(def.Title);
        bool titleChanged = !string.Equals(row.TitleText, title, StringComparison.Ordinal);
        if (titleChanged)
        {
            row.TitleText = title;
            row.Title.text = title;
        }
        LayoutTitleMarquee(row, titleChanged);
        LayoutReward(row, _production.MaskLockedStageNames(QuestCatalog.RewardText(def, claimed, choice)));
        row.Fraction.text = _production.QuestFraction(def);
        row.Bar.value = _production.QuestBar(def);

        string warning = claimable ? _production.QuestWarning(def, 0) : "";
        row.ClaimLabel.text = warning.Length == 0 ? "受け取る" : "受け取る\n" + warning;
        if (claimed)
            row.ClaimLabel.text = "受取済";
        row.Claim.interactable = claimable;
        Color claimColor = new Color(0.35f, 0.35f, 0.38f, 1f);
        if (claimable)
            claimColor = new Color(0.28f, 0.55f, 0.34f, 1f);
        else if (claimed)
            claimColor = new Color(0.14f, 0.14f, 0.16f, 1f);
        row.Claim.GetComponent<Image>().color = claimColor;
        row.Claim.gameObject.SetActive(!choosing);
        row.Choices.SetActive(choosing);
        bool chainLocked = _production.IsQuestChainLocked(def);
        row.LockLabel.text = chainLocked ? "ロック中" : "ロック";
        row.Lock.GetComponent<Image>().color = chainLocked
            ? new Color(0.72f, 0.52f, 0.16f, 1f)
            : new Color(0.28f, 0.30f, 0.36f, 1f);
        if (choosing)
        {
            Text pixel = row.PixelChoice.GetComponentInChildren<Text>();
            Text character = row.CharacterChoice.GetComponentInChildren<Text>();
            pixel.text = QuestCatalog.ChoiceLabel(def, 1, _production.QuestWarning(def, 1));
            character.text = QuestCatalog.ChoiceLabel(def, 2, _production.QuestWarning(def, 2));
        }
    }

    // 長いタイトルは左へ流し、末尾まで見せたら先頭へ戻す。上のバナーと同じ動き。
    void LayoutTitleMarquee(Row row, bool restart)
    {
        if (row == null || row.Title == null || row.TitleClip == null)
            return;
        Canvas.ForceUpdateCanvases();
        float view = row.TitleClip.rect.width - TitlePad * 2f;
        if (view < 8f)
        {
            float rootWidth = row.Root != null ? row.Root.rect.width : 0f;
            if (rootWidth > 8f)
                view = Mathf.Max(8f, rootWidth - 16f - 370f - TitlePad * 2f);
            else
                view = 520f;
        }
        float textWidth = row.Title.preferredWidth;
        if (textWidth < 8f && !string.IsNullOrEmpty(row.Title.text))
            textWidth = row.Title.fontSize * row.Title.text.Length * 0.55f;
        row.TitleView = view;
        row.TitleWidth = textWidth;
        RectTransform textRect = row.Title.rectTransform;
        if (textWidth <= view + 1f)
        {
            row.TitleScroll = false;
            row.TitleOffset = 0f;
            row.TitleHold = 0f;
            row.TitlePhase = 0;
            row.Title.alignment = TextAnchor.MiddleLeft;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(0f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.sizeDelta = new Vector2(textWidth, 0f);
            textRect.anchoredPosition = new Vector2(TitlePad, 0f);
            return;
        }

        row.Title.alignment = TextAnchor.MiddleLeft;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(0f, 1f);
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.sizeDelta = new Vector2(textWidth, 0f);
        if (restart || !row.TitleScroll)
        {
            row.TitleScroll = true;
            row.TitleOffset = 0f;
            row.TitleHold = TitleStartHold;
            row.TitlePhase = 0;
        }
        float max = textWidth - view;
        if (row.TitleOffset > max)
            row.TitleOffset = max;
        if (row.TitleOffset < 0f)
            row.TitleOffset = 0f;
        textRect.anchoredPosition = new Vector2(TitlePad - row.TitleOffset, 0f);
    }

    void TickTitleMarquee(Row row, float dt)
    {
        if (row == null || !row.TitleScroll || row.Title == null || row.TitleClip == null)
            return;
        float view = row.TitleClip.rect.width - TitlePad * 2f;
        if (view > 8f && Mathf.Abs(view - row.TitleView) > 0.5f)
            LayoutTitleMarquee(row, false);
        if (!row.TitleScroll)
            return;
        float max = row.TitleWidth - row.TitleView;
        if (max <= 0f)
            return;
        if (row.TitleHold > 0f)
        {
            row.TitleHold -= dt;
            return;
        }
        if (row.TitlePhase == 0)
        {
            row.TitleOffset += TitleScrollSpeed * dt;
            if (row.TitleOffset >= max)
            {
                row.TitleOffset = max;
                row.TitleHold = TitleEndHold;
                row.TitlePhase = 1;
            }
        }
        else
        {
            row.TitleOffset = 0f;
            row.TitleHold = TitleStartHold;
            row.TitlePhase = 0;
        }
        row.Title.rectTransform.anchoredPosition = new Vector2(TitlePad - row.TitleOffset, 0f);
    }

    void LayoutReward(Row row, string reward)
    {
        string[] lines = string.IsNullOrEmpty(reward)
            ? new string[0]
            : reward.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        while (row.Lines.Count < lines.Length)
            row.Lines.Add(CreateRewardLine(row.Root));
        float width = row.Root.rect.width;
        if (width < 8f)
            width = 1000f;
        const float rewardTop = 64f;
        const float lineSlot = 46f;
        float y = rewardTop;
        float used = 0f;
        for (int i = 0; i < row.Lines.Count; i++)
        {
            RewardLineView line = row.Lines[i];
            bool show = i < lines.Length;
            line.Root.gameObject.SetActive(show);
            if (!show)
                continue;
            line.Label.text = lines[i];
            Sprite sprite = QuestCatalog.RewardIcon(lines[i]);
            bool icon = sprite != null;
            line.Icon.gameObject.SetActive(icon);
            if (icon)
            {
                line.Icon.sprite = sprite;
                line.Icon.preserveAspect = true;
                line.Icon.color = Color.white;
            }
            float textLeft = icon ? 50f : 0f;
            float textWidth = width - 16f - 370f - textLeft;
            if (textWidth < 80f)
                textWidth = 520f;
            int perLine = (int)(textWidth / 32f);
            if (perLine < 6)
                perLine = 6;
            int rows = (lines[i].Length + perLine - 1) / perLine;
            if (rows < 1)
                rows = 1;
            float height = rows * 40f + 6f;
            StretchTop(line.Root, 16f, 370f, y, height);
            RectTransform iconRect = line.Icon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(42f, 42f);
            RectTransform textRect = line.Label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(textLeft, 0f);
            textRect.offsetMax = Vector2.zero;
            y += height;
            used += height;
        }
        if (used < lineSlot * 4f)
            y = rewardTop + lineSlot * 4f;
        y += 6f;
        StretchTop(row.Fraction.rectTransform, 16f, 370f, y, 40f);
        y += 46f;
        StretchTop(row.Bar.GetComponent<RectTransform>(), 16f, 370f, y, 26f);
        y += 40f;
        LayoutElement element = row.Root.GetComponent<LayoutElement>();
        if (element != null && Mathf.Abs(element.preferredHeight - y) > 0.5f)
        {
            element.minHeight = y;
            element.preferredHeight = y;
            if (_content != null)
                LayoutRebuilder.MarkLayoutForRebuild(_content);
        }
        float buttonH = y - 20f;
        if (buttonH < 120f)
            buttonH = 120f;
        Vector2 claimSize = row.Claim.GetComponent<RectTransform>().sizeDelta;
        claimSize.y = buttonH;
        row.Claim.GetComponent<RectTransform>().sizeDelta = claimSize;
        RectTransform choices = row.Choices.GetComponent<RectTransform>();
        Vector2 choiceSize = choices.sizeDelta;
        choiceSize.y = buttonH;
        choices.sizeDelta = choiceSize;
        float half = (buttonH - 4f) * 0.5f;
        PlaceChoice(row.PixelChoice.GetComponent<RectTransform>(), 0f, half);
        PlaceChoice(row.CharacterChoice.GetComponent<RectTransform>(), half + 4f, half);
    }

    RewardLineView CreateRewardLine(RectTransform parent)
    {
        GameObject root = new GameObject("RewardLine", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        Image icon = CreateImage("Icon", root.transform);
        icon.preserveAspect = true;
        Text label = CreateText("Text", root.transform, 30, TextAnchor.MiddleLeft);
        label.color = new Color(1f, 0.93f, 0.72f, 1f);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        RewardLineView view = new RewardLineView();
        view.Root = root.GetComponent<RectTransform>();
        view.Icon = icon;
        view.Label = label;
        return view;
    }

    static Image CreateImage(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
        return image;
    }

    void PushClaim(int id)
    {
        QuestDef def = QuestCatalog.Find(id);
        if (def == null || _production == null || !_production.IsQuestClaimable(def))
            return;
        if (QuestCatalog.ChoosesProductionSlot(def))
        {
            _choiceId = id;
            Refresh();
            return;
        }
        _production.ClaimQuest(id, 0);
        Refresh();
    }

    void ToggleLock(int id)
    {
        if (_production == null)
            return;
        _production.ToggleQuestLock(id);
        Refresh();
    }

    void ChooseReward(int id, int choice)
    {
        if (_production == null || !_production.ClaimQuest(id, choice))
            return;
        _choiceId = 0;
        Refresh();
    }

    Slider CreateBar(Transform parent)
    {
        GameObject trackObject = new GameObject("Bar", typeof(RectTransform), typeof(Image), typeof(Slider));
        trackObject.transform.SetParent(parent, false);
        Image track = trackObject.GetComponent<Image>();
        track.color = new Color(0.08f, 0.08f, 0.1f, 1f);
        track.raycastTarget = false;
        Slider slider = trackObject.GetComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(trackObject.transform, false);
        Stretch(fillArea.GetComponent<RectTransform>());
        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        Image fill = fillObject.GetComponent<Image>();
        fill.color = new Color(0.32f, 0.72f, 0.4f, 1f);
        fill.raycastTarget = false;
        Stretch(fill.rectTransform);
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = track;
        ColorBlock colors = slider.colors;
        colors.disabledColor = Color.white;
        slider.colors = colors;
        return slider;
    }

    Button CreateButton(string name, Transform parent, string label, Color color, int fontSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        Text text = CreateText("Text", obj.transform, fontSize, TextAnchor.MiddleCenter);
        text.text = label;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        Stretch(text.rectTransform);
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

    static void PlaceTab(RectTransform rect, bool left)
    {
        rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
        rect.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
        rect.offsetMin = new Vector2(left ? 0f : 4f, 0f);
        rect.offsetMax = new Vector2(left ? -4f : 0f, 0f);
    }

    static void PlaceTabThird(RectTransform rect, int index)
    {
        float a = index / 3f;
        float b = (index + 1) / 3f;
        rect.anchorMin = new Vector2(a, 0f);
        rect.anchorMax = new Vector2(b, 1f);
        rect.offsetMin = new Vector2(index == 0 ? 0f : 4f, 0f);
        rect.offsetMax = new Vector2(index == 2 ? 0f : -4f, 0f);
    }

    static void PlaceChoice(RectTransform rect, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -y);
        rect.sizeDelta = new Vector2(0f, height);
    }

    static void PlaceTop(RectTransform rect, float yFromTop, float x, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -yFromTop);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void StretchTop(RectTransform rect, float left, float right, float yFromTop, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -(yFromTop + height));
        rect.offsetMax = new Vector2(-right, -yFromTop);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }


    void ClearMainRows()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i] != null && _rows[i].Root != null)
                UnityEngine.Object.Destroy(_rows[i].Root.gameObject);
        }
        _rows.Clear();
    }

    void ClearDailyRows()
    {
        for (int i = 0; i < _dailyRows.Count; i++)
        {
            if (_dailyRows[i] != null && _dailyRows[i].Root != null)
                UnityEngine.Object.Destroy(_dailyRows[i].Root.gameObject);
        }
        _dailyRows.Clear();
    }

    void BuildDailyRows()
    {
        for (int i = _content.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(_content.GetChild(i).gameObject);
        _rows.Clear();
        _dailyRows.Clear();
        if (_production == null || _content == null)
            return;
        DailyQuestState state = _production.DailyQuests;
        for (int s = 0; s < DailyQuestCatalog.SlotCount; s++)
        {
            DailyQuestSlot slot = state.Slots[s];
            DailyRow head = CreateDailyHead(DailyQuestCatalog.SlotTitle(s), s);
            _dailyRows.Add(head);
            for (int i = 0; i < slot.Quests.Length; i++)
            {
                DailyQuestEntry entry = slot.Quests[i];
                if (entry == null || entry.TemplateId == 0)
                    continue;
                _dailyRows.Add(CreateDailyQuestRow(entry, s, i));
            }
            _dailyRows.Add(CreateDailyClaimRow(s));
        }
    }

    bool DailyRowsMatch()
    {
        if (_production == null || _dailyRows.Count == 0)
            return false;
        DailyQuestState state = _production.DailyQuests;
        if (state == null)
            return false;
        int index = 0;
        for (int s = 0; s < DailyQuestCatalog.SlotCount; s++)
        {
            DailyQuestSlot slot = state.Slots[s];
            if (slot == null)
                return false;
            if (index >= _dailyRows.Count || _dailyRows[index].Root == null || _dailyRows[index].Kind != DailyRowKind.Head)
                return false;
            index++;
            for (int i = 0; i < slot.Quests.Length; i++)
            {
                DailyQuestEntry entry = slot.Quests[i];
                if (entry == null || entry.TemplateId == 0)
                    continue;
                if (index >= _dailyRows.Count || _dailyRows[index].Root == null)
                    return false;
                if (_dailyRows[index].Kind != DailyRowKind.Quest || _dailyRows[index].TemplateId != entry.TemplateId)
                    return false;
                index++;
            }
            if (index >= _dailyRows.Count || _dailyRows[index].Root == null || _dailyRows[index].Kind != DailyRowKind.Claim)
                return false;
            index++;
        }
        return index == _dailyRows.Count;
    }

    void UpdateDailyRows()
    {
        if (_production == null)
            return;
        DailyQuestState state = _production.DailyQuests;
        if (state == null)
            return;
        for (int i = 0; i < _dailyRows.Count; i++)
        {
            DailyRow row = _dailyRows[i];
            if (row == null || row.Root == null)
                continue;
            if (row.Kind == DailyRowKind.Quest)
                PaintDailyQuestRow(row);
            else if (row.Kind == DailyRowKind.Claim)
                PaintDailyClaimRow(row);
        }
    }

    void PaintDailyQuestRow(DailyRow row)
    {
        DailyQuestEntry entry = DailyEntry(row.Slot, row.Index);
        if (entry == null || row.Plate == null || row.Frac == null)
            return;
        long progress = _production.DailyQuestProgress(entry);
        if (progress > entry.Target)
            progress = entry.Target;
        row.Plate.color = entry.Cleared ? new Color(0.16f, 0.28f, 0.20f, 1f) : new Color(0.10f, 0.12f, 0.16f, 1f);
        if (row.Title != null)
            row.Title.text = entry.Title;
        row.Frac.text = (entry.Cleared ? "達成済み　" : "") + progress.ToString() + " / " + entry.Target.ToString();
        row.Frac.color = entry.Cleared ? new Color(0.75f, 0.95f, 0.78f, 1f) : new Color(0.85f, 0.88f, 0.92f, 1f);
    }

    void PaintDailyClaimRow(DailyRow row)
    {
        if (row.Claim == null || row.ClaimLabel == null)
            return;
        int slot = row.Slot;
        bool can = _production.DailyQuests.CanClaimSlot(slot);
        bool claimed = _production.DailyQuests.Slots[slot].RewardClaimed;
        row.ClaimLabel.text = claimed ? "受取済み" : (can ? "報酬を受け取る" : "未達成");
        Color color = new Color(0.28f, 0.30f, 0.34f, 1f);
        if (can)
            color = new Color(0.62f, 0.46f, 0.16f, 1f);
        else if (claimed)
            color = new Color(0.14f, 0.14f, 0.16f, 1f);
        Image image = row.Claim.GetComponent<Image>();
        if (image != null)
            image.color = color;
        row.Claim.interactable = can;
        LockButtonColor(row.Claim, color);
    }

    DailyQuestEntry DailyEntry(int slot, int index)
    {
        if (_production == null || _production.DailyQuests == null)
            return null;
        if (slot < 0 || slot >= _production.DailyQuests.Slots.Length)
            return null;
        DailyQuestSlot state = _production.DailyQuests.Slots[slot];
        if (state == null || index < 0 || index >= state.Quests.Length)
            return null;
        return state.Quests[index];
    }

    static void LockButtonColor(Button button, Color color)
    {
        if (button == null)
            return;
        button.transition = Selectable.Transition.None;
        ColorBlock colors = button.colors;
        colors.fadeDuration = 0f;
        colors.normalColor = color;
        colors.highlightedColor = color;
        colors.pressedColor = color;
        colors.selectedColor = color;
        colors.disabledColor = color;
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }

    DailyRow CreateDailyHead(string title, int slot)
    {
        GameObject root = new GameObject("DailyHead" + slot.ToString(), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        root.transform.SetParent(_content, false);
        Image plate = root.GetComponent<Image>();
        plate.color = new Color(0.14f, 0.18f, 0.28f, 1f);
        LayoutElement element = root.GetComponent<LayoutElement>();
        element.preferredHeight = 80f;
        Text label = CreateText("Text", root.transform, 26, TextAnchor.MiddleLeft);
        label.text = title + "（3つクリアで" + DailyQuestCatalog.SlotRewardText(slot) + "）";
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(16f, 0f);
        DailyRow row = new DailyRow();
        row.Kind = DailyRowKind.Head;
        row.Slot = slot;
        row.Root = root.GetComponent<RectTransform>();
        row.Plate = plate;
        row.Title = label;
        return row;
    }

    DailyRow CreateDailyQuestRow(DailyQuestEntry entry, int slot, int index)
    {
        GameObject root = new GameObject("DailyQuest" + entry.TemplateId.ToString(), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        root.transform.SetParent(_content, false);
        Image plate = root.GetComponent<Image>();
        LayoutElement element = root.GetComponent<LayoutElement>();
        element.preferredHeight = 110f;
        Text title = CreateText("Title", root.transform, 26, TextAnchor.UpperLeft);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        title.rectTransform.sizeDelta = new Vector2(-24f, 40f);
        Text frac = CreateText("Frac", root.transform, 24, TextAnchor.LowerLeft);
        frac.rectTransform.anchorMin = new Vector2(0f, 0f);
        frac.rectTransform.anchorMax = new Vector2(1f, 0f);
        frac.rectTransform.pivot = new Vector2(0.5f, 0f);
        frac.rectTransform.anchoredPosition = new Vector2(0f, 12f);
        frac.rectTransform.sizeDelta = new Vector2(-24f, 36f);
        DailyRow row = new DailyRow();
        row.Kind = DailyRowKind.Quest;
        row.Slot = slot;
        row.Index = index;
        row.TemplateId = entry.TemplateId;
        row.Root = root.GetComponent<RectTransform>();
        row.Plate = plate;
        row.Title = title;
        row.Frac = frac;
        PaintDailyQuestRow(row);
        return row;
    }

    DailyRow CreateDailyClaimRow(int slot)
    {
        GameObject root = new GameObject("DailyClaim" + slot.ToString(), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        root.transform.SetParent(_content, false);
        Image plate = root.GetComponent<Image>();
        plate.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        LayoutElement element = root.GetComponent<LayoutElement>();
        element.preferredHeight = 88f;
        Button claim = CreateButton("ButtonDailyClaim", root.transform, "未達成", new Color(0.28f, 0.30f, 0.34f, 1f), 26);
        RectTransform claimRect = claim.GetComponent<RectTransform>();
        claimRect.anchorMin = new Vector2(0.5f, 0.5f);
        claimRect.anchorMax = new Vector2(0.5f, 0.5f);
        claimRect.pivot = new Vector2(0.5f, 0.5f);
        claimRect.anchoredPosition = Vector2.zero;
        claimRect.sizeDelta = new Vector2(360f, 64f);
        int captured = slot;
        claim.onClick.AddListener(() =>
        {
            if (_production != null && _production.TryClaimDailyQuestSlot(captured))
                Rebuild(false);
        });
        DailyRow row = new DailyRow();
        row.Kind = DailyRowKind.Claim;
        row.Slot = slot;
        row.Root = root.GetComponent<RectTransform>();
        row.Plate = plate;
        row.Claim = claim;
        row.ClaimLabel = claim.GetComponentInChildren<Text>();
        PaintDailyClaimRow(row);
        return row;
    }

    sealed class RewardLineView
    {
        public RectTransform Root;
        public Image Icon;
        public Text Label;
    }

    enum DailyRowKind
    {
        Head,
        Quest,
        Claim
    }

    sealed class DailyRow
    {
        public DailyRowKind Kind;
        public int Slot;
        public int Index;
        public int TemplateId;
        public RectTransform Root;
        public Image Plate;
        public Text Title;
        public Text Frac;
        public Button Claim;
        public Text ClaimLabel;
    }

    sealed class Row
    {
        public int Id;
        public RectTransform Root;
        public RectTransform TitleClip;
        public Text Title;
        public string TitleText = "";
        public bool TitleScroll;
        public float TitleWidth;
        public float TitleView;
        public float TitleOffset;
        public float TitleHold;
        public int TitlePhase;
        public readonly List<RewardLineView> Lines = new List<RewardLineView>();
        public Text Fraction;
        public Slider Bar;
        public Button Claim;
        public Text ClaimLabel;
        public Button Lock;
        public Text LockLabel;
        public GameObject Choices;
        public Button PixelChoice;
        public Button CharacterChoice;
    }
}
