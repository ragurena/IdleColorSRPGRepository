using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ガチャ本番パネル。Shop と同じく PanelRGBProduction の兄弟として CanvasGroup で出す。
public class ControllerGachaClass : MonoBehaviour
{
    static readonly Color Card = new Color(0.10f, 0.12f, 0.16f, 1f);
    static readonly Color Accent = new Color(0.55f, 0.36f, 0.72f, 1f);
    static readonly Color Buy = new Color(0.25f, 0.45f, 0.75f, 1f);
    static readonly Color Claim = new Color(0.62f, 0.46f, 0.16f, 1f);
    static readonly Color Dim = new Color(0.28f, 0.30f, 0.34f, 1f);

    ControllerProduction _production;
    Font _font;
    Text _ticketLine;
    Text _pityLine;
    Text _selectLine;
    Button _draw1;
    Button _draw10;
    Button _useSelect;
    Text _resultText;
    GameObject _resultPanel;
    GameObject _oddsPanel;
    GameObject _galleryPanel;
    GameObject _selectPanel;
    RectTransform _galleryContent;
    RectTransform _selectContent;
    Text _viewerTitle;
    Text _viewerMemo;
    Text _viewerMeta;
    Image _viewerImage;
    int _viewerStillId;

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
        HideOverlays();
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
        GachaState gacha = _production.Gacha;
        if (gacha == null)
            return;
        if (_ticketLine != null)
            _ticketLine.text = "無料 " + UiNumber.Format(gacha.FreeTickets)
                + "　有料 " + UiNumber.Format(gacha.PaidTickets);
        if (_pityLine != null)
            _pityLine.text = "天井 " + UiNumber.Format(gacha.PityCount) + " / " + GachaConfig.PityEvery.ToString()
                + "　累計 " + UiNumber.Format(gacha.TotalDraws) + " 回";
        if (_selectLine != null)
            _selectLine.text = "選択チケット " + UiNumber.Format(gacha.SelectTickets);
        bool can1 = gacha.CanDraw(1);
        bool can10 = gacha.CanDraw(10);
        if (_draw1 != null)
        {
            _draw1.interactable = can1;
            _production.StyleRepresentativeButton(_draw1, can1 ? Accent : Dim, can1);
        }
        if (_draw10 != null)
        {
            _draw10.interactable = can10;
            _production.StyleRepresentativeButton(_draw10, can10 ? Buy : Dim, can10);
        }
        bool canSelect = gacha.SelectTickets > 0 && _production.Stills != null && _production.Stills.HasSelectable();
        if (_useSelect != null)
        {
            _useSelect.interactable = canSelect;
            _production.StyleRepresentativeButton(_useSelect, canSelect ? Claim : Dim, canSelect);
        }
    }

    void Build(GameObject sizeSource)
    {
        if (Panel != null || sizeSource == null)
            return;

        Panel = new GameObject("PanelGacha", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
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

        Text title = CreateText("TextGachaTitle", Panel.transform, 36, TextAnchor.MiddleCenter);
        title.text = "スチルガチャ";
        Place(title.rectTransform, 0f, 100f, 360f, 48f);

        _ticketLine = CreateText("TextGachaTickets", Panel.transform, 26, TextAnchor.MiddleCenter);
        _ticketLine.color = new Color(0.86f, 0.88f, 0.92f, 1f);
        Place(_ticketLine.rectTransform, 0f, 170f, 900f, 40f);

        _pityLine = CreateText("TextGachaPity", Panel.transform, 24, TextAnchor.MiddleCenter);
        _pityLine.color = new Color(0.75f, 0.78f, 0.84f, 1f);
        Place(_pityLine.rectTransform, 0f, 218f, 900f, 36f);

        _selectLine = CreateText("TextGachaSelect", Panel.transform, 24, TextAnchor.MiddleCenter);
        _selectLine.color = new Color(0.92f, 0.82f, 0.55f, 1f);
        Place(_selectLine.rectTransform, 0f, 260f, 900f, 36f);

        _draw1 = CreateButton("ButtonGachaDraw1", Panel.transform, "1回引く", Accent);
        Place(_draw1.GetComponent<RectTransform>(), -220f, 380f, 280f, 88f);
        _draw1.onClick.AddListener(() => PushDraw(1));

        _draw10 = CreateButton("ButtonGachaDraw10", Panel.transform, "10枚で11連", Buy);
        Place(_draw10.GetComponent<RectTransform>(), 220f, 380f, 280f, 88f);
        _draw10.onClick.AddListener(() => PushDraw(10));

        _useSelect = CreateButton("ButtonGachaUseSelect", Panel.transform, "選択チケットを使う", Claim);
        Place(_useSelect.GetComponent<RectTransform>(), 0f, 500f, 420f, 72f);
        _useSelect.onClick.AddListener(OpenSelectPanel);

        Button odds = CreateButton("ButtonGachaOdds", Panel.transform, "確率表", Dim);
        Place(odds.GetComponent<RectTransform>(), -220f, 600f, 280f, 64f);
        odds.onClick.AddListener(OpenOdds);

        Button gallery = CreateButton("ButtonGachaGallery", Panel.transform, "スチルギャラリー", Dim);
        Place(gallery.GetComponent<RectTransform>(), 220f, 600f, 280f, 64f);
        gallery.onClick.AddListener(OpenGallery);

        BuildResultPanel();
        BuildOddsPanel();
        BuildGalleryPanel();
        BuildSelectPanel();
    }

    void PushDraw(int count)
    {
        if (_production == null)
            return;
        GachaPullBatch batch = _production.TryGachaPull(count);
        if (batch == null || !batch.Ok)
        {
            ShowResult(batch != null && !string.IsNullOrEmpty(batch.Error) ? batch.Error : "ガチャに失敗しました");
            Refresh();
            return;
        }
        ShowResult(FormatBatch(batch));
        Refresh();
    }

    static string FormatBatch(GachaPullBatch batch)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
        sb.Append("結果（無料").Append(batch.UsedFree.ToString()).Append("／有料")
            .Append(batch.UsedPaid.ToString()).Append("消費）\n");
        if (batch.SelectTicketsGained > 0)
            sb.Append("選択チケット +").Append(batch.SelectTicketsGained.ToString()).Append("\n");
        for (int i = 0; i < batch.Rewards.Count; i++)
        {
            GachaReward reward = batch.Rewards[i];
            if (reward == null)
                continue;
            sb.Append(i + 1).Append(". ").Append(reward.Label).Append('\n');
        }
        return sb.ToString();
    }

    void BuildResultPanel()
    {
        _resultPanel = CreateOverlay("PanelGachaResult");
        _resultText = CreateText("TextGachaResult", _resultPanel.transform, 28, TextAnchor.UpperLeft);
        _resultText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _resultText.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform textRect = _resultText.rectTransform;
        textRect.anchorMin = new Vector2(0.05f, 0.18f);
        textRect.anchorMax = new Vector2(0.95f, 0.92f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        Button close = CreateButton("ButtonGachaResultClose", _resultPanel.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        PlaceBottom(close.GetComponent<RectTransform>(), 0f, 40f, 220f, 72f);
        close.onClick.AddListener(() => _resultPanel.SetActive(false));
        _resultPanel.SetActive(false);
    }

    void ShowResult(string text)
    {
        if (_resultPanel == null || _resultText == null)
            return;
        _resultText.text = text ?? "";
        HideOverlays();
        _resultPanel.SetActive(true);
        _resultPanel.transform.SetAsLastSibling();
    }

    void BuildOddsPanel()
    {
        _oddsPanel = CreateOverlay("PanelGachaOdds");
        Text body = CreateText("TextGachaOddsBody", _oddsPanel.transform, 26, TextAnchor.UpperLeft);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;
        body.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform bodyRect = body.rectTransform;
        bodyRect.anchorMin = new Vector2(0.05f, 0.14f);
        bodyRect.anchorMax = new Vector2(0.95f, 0.92f);
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = Vector2.zero;
        body.text = GachaOdds.BuildTableText();
        Button close = CreateButton("ButtonGachaOddsClose", _oddsPanel.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        PlaceBottom(close.GetComponent<RectTransform>(), 0f, 36f, 220f, 64f);
        close.onClick.AddListener(() => _oddsPanel.SetActive(false));
        _oddsPanel.SetActive(false);
    }

    void OpenOdds()
    {
        HideOverlays();
        if (_oddsPanel != null)
        {
            _oddsPanel.SetActive(true);
            _oddsPanel.transform.SetAsLastSibling();
        }
    }

    void BuildGalleryPanel()
    {
        _galleryPanel = CreateOverlay("PanelGachaGallery");
        Text title = CreateText("TextGalleryTitle", _galleryPanel.transform, 34, TextAnchor.MiddleCenter);
        title.text = "スチルギャラリー";
        Place(title.rectTransform, 0f, 24f, 400f, 48f);

        GameObject scrollObject = new GameObject("GalleryScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollObject.transform.SetParent(_galleryPanel.transform, false);
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0.04f, 0.34f);
        scrollRect.anchorMax = new Vector2(0.96f, 0.88f);
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;
        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObject.transform, false);
        Stretch(viewport.GetComponent<RectTransform>());
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
        scroll.viewport = viewport.GetComponent<RectTransform>();
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        _galleryContent = content.GetComponent<RectTransform>();
        _galleryContent.anchorMin = new Vector2(0f, 1f);
        _galleryContent.anchorMax = new Vector2(1f, 1f);
        _galleryContent.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = _galleryContent;

        _viewerImage = CreateImage("ViewerImage", _galleryPanel.transform, Card);
        RectTransform viewerRect = _viewerImage.rectTransform;
        viewerRect.anchorMin = new Vector2(0.08f, 0.08f);
        viewerRect.anchorMax = new Vector2(0.38f, 0.30f);
        viewerRect.offsetMin = Vector2.zero;
        viewerRect.offsetMax = Vector2.zero;
        _viewerTitle = CreateText("ViewerTitle", _galleryPanel.transform, 28, TextAnchor.MiddleLeft);
        Place(_viewerTitle.rectTransform, 80f, 1380f, 500f, 40f);
        _viewerMeta = CreateText("ViewerMeta", _galleryPanel.transform, 22, TextAnchor.MiddleLeft);
        _viewerMeta.color = new Color(0.8f, 0.82f, 0.88f, 1f);
        Place(_viewerMeta.rectTransform, 80f, 1430f, 500f, 36f);
        _viewerMemo = CreateText("ViewerMemo", _galleryPanel.transform, 24, TextAnchor.UpperLeft);
        _viewerMemo.horizontalOverflow = HorizontalWrapMode.Wrap;
        _viewerMemo.verticalOverflow = VerticalWrapMode.Overflow;
        Place(_viewerMemo.rectTransform, 80f, 1480f, 520f, 90f);

        Button close = CreateButton("ButtonGalleryClose", _galleryPanel.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        Place(close.GetComponent<RectTransform>(), 320f, 20f, 180f, 56f);
        close.onClick.AddListener(() => _galleryPanel.SetActive(false));
        _galleryPanel.SetActive(false);
    }

    void OpenGallery()
    {
        HideOverlays();
        RebuildGallery();
        ShowViewer(0);
        if (_galleryPanel != null)
        {
            _galleryPanel.SetActive(true);
            _galleryPanel.transform.SetAsLastSibling();
        }
    }

    void RebuildGallery()
    {
        if (_galleryContent == null || _production == null)
            return;
        for (int i = _galleryContent.childCount - 1; i >= 0; i--)
            Object.Destroy(_galleryContent.GetChild(i).gameObject);
        StillDef[] all = StillCatalog.All;
        if (all == null)
            return;
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null)
                continue;
            int id = def.Id;
            int copies = _production.Stills.Copies(id);
            bool owned = copies > 0;
            Button row = CreateButton("StillRow" + id.ToString(), _galleryContent, "", owned ? Card : Dim);
            LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 96f;
            Text label = row.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 26;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(24f, 0f);
                label.rectTransform.offsetMax = new Vector2(-24f, 0f);
                if (owned)
                    label.text = def.Title + "　" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸";
                else
                    label.text = "？？？　未取得";
            }
            row.onClick.AddListener(() => ShowViewer(id));
        }
    }

    void ShowViewer(int stillId)
    {
        _viewerStillId = stillId;
        StillDef def = StillCatalog.Find(stillId);
        if (def == null || _production == null)
        {
            if (_viewerTitle != null)
                _viewerTitle.text = "スチルを選んでください";
            if (_viewerMemo != null)
                _viewerMemo.text = "";
            if (_viewerMeta != null)
                _viewerMeta.text = "";
            if (_viewerImage != null)
            {
                _viewerImage.sprite = null;
                _viewerImage.color = Card;
            }
            return;
        }
        int copies = _production.Stills.Copies(stillId);
        bool owned = copies > 0;
        if (_viewerTitle != null)
            _viewerTitle.text = owned ? def.Title : "？？？";
        if (_viewerMeta != null)
        {
            _viewerMeta.text = owned
                ? ("関連: " + StillCatalog.CharacterLabel(def.CharacterId)
                    + "　ストーリーID " + def.StoryId.ToString()
                    + "　" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸")
                : "未取得";
        }
        if (_viewerMemo != null)
            _viewerMemo.text = owned ? def.Memo : "取得するとメモが読めます。";
        if (_viewerImage != null)
        {
            Sprite sprite = owned ? StillImages.SpriteOf(def.FileName) : null;
            _viewerImage.sprite = sprite;
            _viewerImage.color = sprite != null ? Color.white : (owned ? def.Tint : new Color(0.08f, 0.08f, 0.1f, 1f));
        }
    }

    void BuildSelectPanel()
    {
        _selectPanel = CreateOverlay("PanelGachaSelect");
        Text title = CreateText("TextSelectTitle", _selectPanel.transform, 32, TextAnchor.MiddleCenter);
        title.text = "スチルを選ぶ";
        Place(title.rectTransform, 0f, 28f, 400f, 48f);
        GameObject scrollObject = new GameObject("SelectScroll", typeof(RectTransform), typeof(ScrollRect));
        scrollObject.transform.SetParent(_selectPanel.transform, false);
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0.06f, 0.16f);
        scrollRect.anchorMax = new Vector2(0.94f, 0.86f);
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;
        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObject.transform, false);
        Stretch(viewport.GetComponent<RectTransform>());
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
        scroll.viewport = viewport.GetComponent<RectTransform>();
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        _selectContent = content.GetComponent<RectTransform>();
        _selectContent.anchorMin = new Vector2(0f, 1f);
        _selectContent.anchorMax = new Vector2(1f, 1f);
        _selectContent.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = _selectContent;
        Button close = CreateButton("ButtonSelectClose", _selectPanel.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        PlaceBottom(close.GetComponent<RectTransform>(), 0f, 36f, 220f, 64f);
        close.onClick.AddListener(() => _selectPanel.SetActive(false));
        _selectPanel.SetActive(false);
    }

    void OpenSelectPanel()
    {
        if (_production == null || _production.Gacha == null || _production.Gacha.SelectTickets < 1)
            return;
        if (_production.Stills == null || !_production.Stills.HasSelectable())
        {
            ShowResult("すべてのスチルが5凸のため、選択チケットは使えません。");
            return;
        }
        HideOverlays();
        RebuildSelectList();
        if (_selectPanel != null)
        {
            _selectPanel.SetActive(true);
            _selectPanel.transform.SetAsLastSibling();
        }
    }

    void RebuildSelectList()
    {
        if (_selectContent == null || _production == null)
            return;
        for (int i = _selectContent.childCount - 1; i >= 0; i--)
            Object.Destroy(_selectContent.GetChild(i).gameObject);
        StillDef[] all = StillCatalog.All;
        if (all == null)
            return;
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null)
                continue;
            int copies = _production.Stills.Copies(def.Id);
            if (copies >= StillCatalog.MaxCopies)
                continue;
            int id = def.Id;
            Button row = CreateButton("SelectStill" + id.ToString(), _selectContent, "", Claim);
            LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 88f;
            Text label = row.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 26;
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(24f, 0f);
                label.rectTransform.offsetMax = new Vector2(-24f, 0f);
                label.text = def.Title + "　" + copies.ToString() + " → " + (copies + 1).ToString() + "凸";
            }
            row.onClick.AddListener(() => PushSelect(id));
        }
    }

    void PushSelect(int stillId)
    {
        if (_production == null)
            return;
        string message;
        if (!_production.TryUseSelectTicket(stillId, out message))
        {
            ShowResult(string.IsNullOrEmpty(message) ? "選択に失敗しました" : message);
            Refresh();
            return;
        }
        if (_selectPanel != null)
            _selectPanel.SetActive(false);
        ShowResult(message);
        Refresh();
    }

    void HideOverlays()
    {
        if (_resultPanel != null)
            _resultPanel.SetActive(false);
        if (_oddsPanel != null)
            _oddsPanel.SetActive(false);
        if (_galleryPanel != null)
            _galleryPanel.SetActive(false);
        if (_selectPanel != null)
            _selectPanel.SetActive(false);
    }

    GameObject CreateOverlay(string name)
    {
        GameObject overlay = new GameObject(name, typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(Panel.transform, false);
        Stretch(overlay.GetComponent<RectTransform>());
        overlay.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.96f);
        return overlay;
    }

    Button CreateButton(string name, Transform parent, string label, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText("Text", obj.transform, 28, TextAnchor.MiddleCenter);
        text.text = label;
        Stretch(text.rectTransform);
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
        text.raycastTarget = false;
        return text;
    }

    Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void Place(RectTransform rect, float x, float yFromTop, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -yFromTop);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void PlaceBottom(RectTransform rect, float x, float yFromBottom, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, yFromBottom);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
