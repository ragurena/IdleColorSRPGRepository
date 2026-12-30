using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ショップ画面。デイリー・広告・有料を縦スクロールで並べる。
public class ControllerShopClass : MonoBehaviour
{
    const float ListBottomPad = 30f;
    const float HeaderHeight = 64f;
    const float SectionGap = 28f;
    const float RowHeight = 120f;
    const float DayCell = 128f;
    const float DayGap = 10f;
    const float PaidIconSize = 56f;
    const float DayIconSize = 40f;
    const float AdIconSize = 56f;

    static readonly Color Card = new Color(0.10f, 0.12f, 0.16f, 1f);
    static readonly Color CardDone = new Color(0.16f, 0.28f, 0.20f, 1f);
    static readonly Color CardNext = new Color(0.22f, 0.30f, 0.42f, 1f);
    static readonly Color Buy = new Color(0.25f, 0.45f, 0.75f, 1f);
    static readonly Color Claim = new Color(0.62f, 0.46f, 0.16f, 1f);
    static readonly Color Owned = new Color(0.28f, 0.30f, 0.34f, 1f);

    ControllerProduction _production;
    Font _font;
    RectTransform _scrollRect;
    RectTransform _content;
    Text _loginLine;
    Text _weekLine;
    Button _claimDaily;
    Text _claimDailyLabel;
    readonly Image[] _dayPlates = new Image[ShopState.DailyCycleDays];
    readonly Image[] _dayIcons = new Image[ShopState.DailyCycleDays];
    readonly Text[] _dayTitles = new Text[ShopState.DailyCycleDays];
    readonly Text[] _dayBodies = new Text[ShopState.DailyCycleDays];
    Button _adSpeed8;
    Text _adSpeed8Label;
    Button _adExp2;
    Text _adExp2Label;
    readonly List<PaidRow> _paid = new List<PaidRow>();

    class PaidRow
    {
        public Image Icon;
        public Text Title;
        public Text Price;
        public Button Action;
        public Text ActionLabel;
        public System.Action OnBuy;
        public System.Func<bool> Owned;
        public System.Func<bool> CanBuy;
    }

    public GameObject Panel { get; private set; }

    public void Initialize(ControllerProduction production, GameObject sizeSource)
    {
        _production = production;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null)
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        Build(sizeSource);
    }

    public void Open()
    {
        PlaceList();
        Refresh();
    }

    public void RefreshIfVisible()
    {
        if (!IsVisible())
            return;
        Refresh();
    }

    bool IsVisible()
    {
        if (Panel == null)
            return false;
        CanvasGroup group = Panel.GetComponent<CanvasGroup>();
        return group != null && group.alpha > 0.01f && group.interactable;
    }

    public void Refresh()
    {
        if (_production == null)
            return;
        ShopState shop = _production.Shop;
        if (shop == null)
            return;

        if (_loginLine != null)
        {
            _loginLine.text = "ログイン累計 "
                + UiNumber.Format(shop.LoginTotalDays)
                + " 日　連続 "
                + UiNumber.Format(shop.LoginStreakDays)
                + " 日";
        }
        if (_weekLine != null)
            _weekLine.text = "第" + UiNumber.Format(shop.CurrentWeek()) + "週ポイントカード";

        int next = shop.NextDailyDay();
        bool canClaim = shop.CanClaimDailyToday();
        for (int i = 0; i < ShopState.DailyCycleDays; i++)
        {
            int day = i + 1;
            bool claimed = shop.IsDailyDayClaimedInCurrentWeek(day);
            bool current = day == next;
            if (_dayPlates[i] != null)
                _dayPlates[i].color = claimed ? CardDone : (current ? CardNext : Card);
            if (_dayTitles[i] != null)
                _dayTitles[i].text = day.ToString() + "日目";
            if (_dayBodies[i] != null)
                _dayBodies[i].text = shop.DailyRewardLabelForCardDay(day);
        }

        if (_claimDaily != null)
        {
            bool ready = canClaim;
            _claimDaily.interactable = ready;
            if (_claimDailyLabel != null)
            {
                if (!canClaim)
                    _claimDailyLabel.text = "本日受取済";
                else
                    _claimDailyLabel.text = next.ToString() + "日目を受け取る";
            }
            _production.StyleRepresentativeButton(_claimDaily, Claim, ready);
        }

        if (_adSpeed8 != null)
        {
            bool permanent = shop.IapSpeed16;
            bool active = _production.IsBattleSpeed8Active();
            if (permanent)
            {
                _adSpeed8.interactable = false;
                if (_adSpeed8Label != null)
                    _adSpeed8Label.text = "8倍速は購入済み（常時）";
                _production.StyleRepresentativeButton(_adSpeed8, Owned, false);
            }
            else if (active)
            {
                long ms = _production.BattleSpeed8RemainingMs();
                long minute = (ms + 59999L) / 60000L;
                if (minute < 1)
                    minute = 1;
                _adSpeed8.interactable = false;
                if (_adSpeed8Label != null)
                    _adSpeed8Label.text = "8倍速 残り約" + minute.ToString() + "分";
                _production.StyleRepresentativeButton(_adSpeed8, Owned, false);
            }
            else
            {
                _adSpeed8.interactable = true;
                if (_adSpeed8Label != null)
                    _adSpeed8Label.text = "バトルスピード8倍速開放　30分";
                _production.StyleRepresentativeButton(_adSpeed8, Buy, true);
            }
        }

        if (_adExp2 != null)
        {
            bool active = _production.IsExpBoost2Active();
            if (active)
            {
                long ms = _production.ExpBoost2RemainingMs();
                long minute = (ms + 59999L) / 60000L;
                if (minute < 1)
                    minute = 1;
                _adExp2.interactable = false;
                if (_adExp2Label != null)
                    _adExp2Label.text = "バトル取得経験値2倍 残り約" + minute.ToString() + "分";
                _production.StyleRepresentativeButton(_adExp2, Owned, false);
            }
            else
            {
                _adExp2.interactable = true;
                if (_adExp2Label != null)
                    _adExp2Label.text = "バトル取得経験値2倍開放　30分";
                _production.StyleRepresentativeButton(_adExp2, Buy, true);
            }
        }

        for (int i = 0; i < _paid.Count; i++)
            PaintPaid(_paid[i]);
    }

    void PaintPaid(PaidRow row)
    {
        if (row == null || row.Action == null)
            return;
        bool owned = row.Owned != null && row.Owned();
        bool can = !owned && (row.CanBuy == null || row.CanBuy());
        row.Action.interactable = can;
        if (row.ActionLabel != null)
            row.ActionLabel.text = owned ? "購入済" : "購入";
        if (_production != null)
            _production.StyleRepresentativeButton(row.Action, owned ? Owned : Buy, can);
    }

    void Build(GameObject sizeSource)
    {
        if (Panel != null || sizeSource == null)
            return;

        Panel = new GameObject("PanelShop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        Panel.transform.SetParent(sizeSource.transform.parent, false);
        RectTransform panelRect = Panel.GetComponent<RectTransform>();
        RectTransform sourceRect = sizeSource.GetComponent<RectTransform>();
        panelRect.anchorMin = sourceRect.anchorMin;
        panelRect.anchorMax = sourceRect.anchorMax;
        panelRect.pivot = sourceRect.pivot;
        panelRect.anchoredPosition = sourceRect.anchoredPosition;
        panelRect.sizeDelta = sourceRect.sizeDelta;
        panelRect.localScale = Vector3.one;
        Panel.GetComponent<Image>().color = Color.black;
        Panel.GetComponent<Image>().raycastTarget = true;
        CanvasGroup group = Panel.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Text title = CreateText("TextShopTitle", Panel.transform, 36, TextAnchor.MiddleCenter);
        title.text = "ショップ";
        Place(title.rectTransform, 0f, 0f, 320f, 48f);

        _loginLine = CreateText("TextShopLogin", Panel.transform, 24, TextAnchor.MiddleCenter);
        _loginLine.color = new Color(0.82f, 0.84f, 0.88f, 1f);

        BuildScroll();
        BuildDailySection();
        BuildAdSection();
        BuildPaidSection();
        PlaceList();
    }

    void BuildScroll()
    {
        GameObject scrollObject = new GameObject("ShopScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollObject.transform.SetParent(Panel.transform, false);
        _scrollRect = scrollObject.GetComponent<RectTransform>();

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollObject.transform, false);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        Stretch(viewportRect);
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        _content = content.GetComponent<RectTransform>();
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.anchoredPosition = Vector2.zero;
        _content.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 12, 24);
        layout.spacing = SectionGap;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = _content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
    }

    void BuildDailySection()
    {
        GameObject section = CreateSection("SectionDaily", 420f);
        Text head = CreateText("TextDailyHead", section.transform, 28, TextAnchor.MiddleLeft);
        head.text = "デイリー";
        PlaceLeft(head.rectTransform, 16f, 180f, 240f, 40f);

        _weekLine = CreateText("TextDailyWeek", section.transform, 24, TextAnchor.MiddleRight);
        _weekLine.color = new Color(0.82f, 0.84f, 0.88f, 1f);
        PlaceLeft(_weekLine.rectTransform, 520f, 180f, 420f, 40f);

        float totalW = ShopState.DailyCycleDays * DayCell + (ShopState.DailyCycleDays - 1) * DayGap;
        float startX = -totalW * 0.5f + DayCell * 0.5f;
        for (int i = 0; i < ShopState.DailyCycleDays; i++)
        {
            float x = startX + i * (DayCell + DayGap);
            Image plate = CreateImage("Day" + (i + 1).ToString(), section.transform, Card);
            Place(plate.rectTransform, x, 40f, DayCell, 200f);
            _dayPlates[i] = plate;

            Text title = CreateText("DayTitle", plate.transform, 22, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0f, 82f, DayCell - 8f, 28f);
            _dayTitles[i] = title;

            Image icon = CreateImage("DayIcon", plate.transform, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, 0f, 38f, DayIconSize, DayIconSize);
            icon.sprite = DailyRewardIcon(i + 1);
            if (icon.sprite == null)
                icon.gameObject.SetActive(false);
            _dayIcons[i] = icon;

            Text body = CreateText("DayBody", plate.transform, 17, TextAnchor.UpperCenter);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.05f;
            Place(body.rectTransform, 0f, -58f, DayCell - 10f, 88f);
            _dayBodies[i] = body;
        }

        _claimDaily = CreateButton("ButtonShopDailyClaim", section.transform, "受け取る", Claim);
        Place(_claimDaily.GetComponent<RectTransform>(), 0f, -160f, 420f, 72f);
        _claimDailyLabel = _claimDaily.GetComponentInChildren<Text>();
        if (_claimDailyLabel != null)
            _claimDailyLabel.fontSize = 28;
        _claimDaily.onClick.AddListener(() =>
        {
            if (_production != null && _production.TryClaimShopDaily())
                Refresh();
        });
    }

    void BuildAdSection()
    {
        GameObject section = CreateSection("SectionAd", 300f);
        Text head = CreateText("TextAdHead", section.transform, 28, TextAnchor.MiddleLeft);
        head.text = "広告視聴";
        PlaceLeft(head.rectTransform, 16f, 110f, 240f, 40f);

        _adSpeed8 = CreateAdOfferButton(
            section.transform,
            "ButtonShopAdSpeed8",
            "バトルスピード8倍速開放　30分",
            FeatureSprite("バトル_1024x1024.png"),
            40f);
        _adSpeed8Label = _adSpeed8.GetComponentInChildren<Text>();
        _adSpeed8.onClick.AddListener(() =>
        {
            if (_production == null)
                return;
            _production.WatchBattleSpeed8Ad(Refresh);
        });

        _adExp2 = CreateAdOfferButton(
            section.transform,
            "ButtonShopAdExp2",
            "バトル取得経験値2倍開放　30分",
            ItemImages.SpriteOf(ItemIds.ExpOrb8),
            -70f);
        _adExp2Label = _adExp2.GetComponentInChildren<Text>();
        _adExp2.onClick.AddListener(() =>
        {
            if (_production == null)
                return;
            _production.WatchExpBoost2Ad(Refresh);
        });
    }

    Button CreateAdOfferButton(Transform parent, string name, string label, Sprite iconSprite, float y)
    {
        Button button = CreateButton(name, parent, label, Buy);
        Place(button.GetComponent<RectTransform>(), 0f, y, 900f, 88f);
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.fontSize = 28;
            RectTransform labelRect = text.rectTransform;
            labelRect.offsetMin = new Vector2(88f, 0f);
            labelRect.offsetMax = new Vector2(-16f, 0f);
        }
        Image icon = CreateImage("AdIcon", button.transform, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.sprite = iconSprite;
        if (icon.sprite == null)
            icon.gameObject.SetActive(false);
        else
            Place(icon.rectTransform, -380f, 0f, AdIconSize, AdIconSize);
        return button;
    }

    void BuildPaidSection()
    {
        // 見出しと商品は欄の中心基準。高さを足しても上端からの余白が変わらないようにする。
        const int paidRows = 16;
        float height = 200f + paidRows * RowHeight + 120f;
        float half = height * 0.5f;
        GameObject section = CreateSection("SectionPaid", height);
        Text head = CreateText("TextPaidHead", section.transform, 28, TextAnchor.MiddleLeft);
        head.text = "有料";
        PlaceLeft(head.rectTransform, 16f, half - 60f, 240f, 40f);

        Text note = CreateText("TextPaidNote", section.transform, 20, TextAnchor.MiddleLeft);
        note.text = "ストア決済の接続前は、確認のあと付与します。";
        note.color = new Color(0.78f, 0.80f, 0.84f, 1f);
        PlaceLeft(note.rectTransform, 16f, half - 100f, 900f, 36f);

        float y = half - 180f;
        AddPaid(section, ref y, "16倍速（8倍速付き）", 1000, FeatureSprite("バトル_1024x1024.png"),
            () => _production != null && _production.Shop.IapSpeed16,
            null,
            () => _production != null && _production.TryBuyShopSpeed16());
        AddPaid(section, ref y, "ピクセル生成枠 +1", 200, FeatureSprite("ピクセル生産_1024x1024.png"),
            () => _production != null && ShopState.SlotProductSoldOut(_production.Shop.IapPixelPlus1),
            () => _production != null && _production.CanBuyShopPixelSlots(1),
            () => _production != null && _production.TryBuyShopPixelSlots(1));
        AddPaid(section, ref y, "キャラ生成枠 +1", 200, FeatureSprite("キャラ生産_1024x1024.png"),
            () => _production != null && ShopState.SlotProductSoldOut(_production.Shop.IapCharacterPlus1),
            () => _production != null && _production.CanBuyShopCharacterSlots(1),
            () => _production != null && _production.TryBuyShopCharacterSlots(1));
        AddPaid(section, ref y, "キャラ読込枠 +1", 200, FeatureSprite("キャラ生産_1024x1024.png"),
            () => _production != null && ShopState.SlotProductSoldOut(_production.Shop.IapImportPlus1),
            () => _production != null && _production.CanBuyShopImportSlots(1),
            () => _production != null && _production.TryBuyShopImportSlots(1));
        AddPaid(section, ref y, "ピクセル＆キャラ生成＆読込枠 +1", 500, FeatureSprite("ピクセル生産_1024x1024.png"),
            () => _production != null && ShopState.SlotProductSoldOut(_production.Shop.IapBundlePlus1),
            () => _production != null && _production.CanBuyShopBundleSlots(1),
            () => _production != null && _production.TryBuyShopBundleSlots(1));
        AddPaid(section, ref y, "ピクセル＆キャラ生成＆読込枠 +3", 1000, FeatureSprite("ピクセル生産_1024x1024.png"),
            () => _production != null && ShopState.SlotProductSoldOut(_production.Shop.IapBundlePlus3),
            () => _production != null && _production.CanBuyShopBundleSlots(3),
            () => _production != null && _production.TryBuyShopBundleSlots(3));
        AddPaid(section, ref y, "回復枠＋2", ShopState.HospitalPlus2Yen, FeatureSprite("回復_1024x1024.png"),
            () => _production != null && ShopState.HospitalPlus2SoldOut(_production.Shop.IapHospitalPlus2),
            () => _production != null && _production.CanBuyShopHospitalSlots(),
            () => _production != null && _production.TryBuyShopHospitalSlots());

        int[] orbs = { ItemIds.ExpOrb8, ItemIds.ExpOrb16, ItemIds.ExpOrb32, ItemIds.ExpOrb64, ItemIds.ExpOrb128 };
        for (int i = 0; i < orbs.Length; i++)
        {
            int itemId = orbs[i];
            int price = ShopState.ExpOrbPriceYen(itemId);
            AddPaid(section, ref y, ItemIds.DisplayName(itemId) + " ×1000", price, ItemImages.SpriteOf(itemId),
                () => false,
                null,
                () => _production != null && _production.TryBuyShopExpOrbs(itemId, 1000, price));
        }

        AddPaid(section, ref y, "縁結びのお守り ×1", 300, ItemImages.Enmusubi(),
            () => false,
            null,
            () => _production != null && _production.TryBuyShopCharm(1, 300));

        AddPaid(section, ref y, "ガチャチケット ×1", ShopState.GachaTicket1Yen, null,
            () => false,
            null,
            () => _production != null && _production.TryBuyShopGachaTickets(1));
        AddPaid(section, ref y, "ガチャチケット ×6", ShopState.GachaTicket6Yen, null,
            () => false,
            null,
            () => _production != null && _production.TryBuyShopGachaTickets(6));
        AddPaid(section, ref y, "ガチャチケット ×15", ShopState.GachaTicket15Yen, null,
            () => false,
            null,
            () => _production != null && _production.TryBuyShopGachaTickets(15));
    }

    void AddPaid(GameObject section, ref float y, string title, int yen, Sprite iconSprite,
        System.Func<bool> owned, System.Func<bool> canBuy, System.Func<bool> buy)
    {
        Image plate = CreateImage("PaidRow", section.transform, Card);
        Place(plate.rectTransform, 0f, y, 960f, RowHeight - 12f);

        Image icon = CreateImage("PaidIcon", plate.transform, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.sprite = iconSprite;
        bool hasIcon = iconSprite != null;
        icon.gameObject.SetActive(hasIcon);
        PlaceLeft(icon.rectTransform, 16f, 0f, PaidIconSize, PaidIconSize);

        Text name = CreateText("PaidTitle", plate.transform, 30, TextAnchor.MiddleLeft);
        name.text = title;
        PlaceLeft(name.rectTransform, hasIcon ? 84f : 16f, 18f, hasIcon ? 700f : 760f, 44f);

        Text price = CreateText("PaidPrice", plate.transform, 26, TextAnchor.MiddleRight);
        price.text = "¥" + yen.ToString();
        PlaceLeft(price.rectTransform, 500f, -18f, 160f, 40f);

        Button action = CreateButton("ButtonBuy", plate.transform, "購入", Buy);
        Place(action.GetComponent<RectTransform>(), 380f, -18f, 160f, 56f);
        Text actionLabel = action.GetComponentInChildren<Text>();
        if (actionLabel != null)
            actionLabel.fontSize = 26;

        PaidRow row = new PaidRow
        {
            Icon = icon,
            Title = name,
            Price = price,
            Action = action,
            ActionLabel = actionLabel,
            Owned = owned,
            CanBuy = canBuy,
            OnBuy = null
        };
        action.onClick.AddListener(() =>
        {
            if (buy != null && buy())
                Refresh();
        });
        _paid.Add(row);
        y -= RowHeight;
    }

    static Sprite DailyRewardIcon(int day)
    {
        if (ShopState.DailyGivesCharm(day))
            return ItemImages.Enmusubi();
        if (ShopState.DailyRgbEach(day, 1) > 0)
            return FeatureSprite("RGB生産_1024x1024.png");
        if (ShopState.DailyPixelEach(day, 1) > 0)
            return FeatureSprite("ピクセル生産_1024x1024.png");
        return null;
    }

    static Sprite FeatureSprite(string fileName)
    {
        return ControllerProduction.FeatureIcon(fileName);
    }

    GameObject CreateSection(string name, float height)
    {
        GameObject section = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        section.transform.SetParent(_content, false);
        section.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.11f, 1f);
        LayoutElement layout = section.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        RectTransform rect = section.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, height);
        return section;
    }

    void PlaceList()
    {
        if (Panel == null || _scrollRect == null)
            return;
        Canvas.ForceUpdateCanvases();
        RectTransform panelRect = Panel.GetComponent<RectTransform>();
        float panelHeight = panelRect.rect.height;
        if (panelHeight < 400f)
            return;

        float top = panelHeight * 0.5f - 16f;
        float bottom = -panelHeight * 0.5f + ListBottomPad;
        float titleY = top - HeaderHeight * 0.5f;
        Transform title = Panel.transform.Find("TextShopTitle");
        if (title != null)
            Place(title.GetComponent<RectTransform>(), 0f, titleY, 320f, 48f);
        if (_loginLine != null)
            Place(_loginLine.rectTransform, 0f, titleY - 40f, 980f, 36f);

        float listTop = titleY - HeaderHeight - 8f;
        float listHeight = listTop - bottom;
        if (listHeight < 200f)
            return;
        float listCenter = (listTop + bottom) * 0.5f;
        Place(_scrollRect, 0f, listCenter, 1040f, listHeight);
    }

    Button CreateButton(string name, Transform parent, string label, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText("Text", obj.transform, 26, TextAnchor.MiddleCenter);
        text.text = label;
        Stretch(text.rectTransform);
        return button;
    }

    Text CreateText(string name, Transform parent, int size, TextAnchor anchor)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        text.font = _font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
    }

    static void PlaceLeft(RectTransform rect, float left, float y, float w, float h)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(left, y);
        rect.sizeDelta = new Vector2(w, h);
    }
}
