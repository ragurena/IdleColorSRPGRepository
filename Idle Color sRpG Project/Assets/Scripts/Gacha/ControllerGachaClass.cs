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
    static readonly Color LogoPink = new Color(253f / 255f, 128f / 255f, 186f / 255f, 1f);
    static readonly Color LogoGreen = new Color(131f / 255f, 222f / 255f, 150f / 255f, 1f);
    static readonly Color LogoBlue = new Color(135f / 255f, 219f / 255f, 254f / 255f, 1f);
    static readonly Color SparkleYellow = new Color(1f, 0.90f, 0.28f, 1f);
    static Sprite _sparkleSprite;

    ControllerProduction _production;
    Font _font;
    Text _ticketLine;
    Text _pityLine;
    Text _selectLine;
    Button _draw1;
    Button _draw10;
    Button _useSelect;
    Text _resultText;
    Text _resultHeader;
    RectTransform _resultGrid;
    GameObject _resultPanel;
    GameObject _oddsPanel;
    GameObject _galleryPanel;
    GameObject _selectPanel;
    GameObject _selectConfirm;
    Image _selectConfirmImage;
    int _selectConfirmId;
    RectTransform _galleryContent;
    RectTransform _selectContent;
    Text _viewerTitle;
    Text _viewerMemo;
    Text _viewerMeta;
    Image _viewerImage;
    GameObject _stillFull;
    Image _stillFullImage;
    int _viewerStillId;
    string[] _viewerFrames;
    StillKind _viewerKind;
    int _viewerFrame;
    float _viewerFrameLeft;
    readonly List<ResultSparkle> _resultSparkles = new List<ResultSparkle>();
    readonly List<ResultReveal> _resultReveals = new List<ResultReveal>();
    bool _resultFxOn;
    bool _resultRevealOn;
    float _resultRevealElapsed;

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

    void Update()
    {
        TickGalleryStill();
        TickResultReveal();
        TickResultFx();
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
            StyleGachaButton(_draw1, Accent, can1);
        if (_draw10 != null)
            StyleGachaButton(_draw10, Buy, can10);
        bool canSelect = gacha.SelectTickets > 0 && _production.Stills != null && _production.Stills.HasSelectable();
        if (_useSelect != null)
            StyleGachaButton(_useSelect, Claim, canSelect);
    }

    void StyleGachaButton(Button button, Color enabledColor, bool enabled)
    {
        if (button == null || _production == null)
            return;
        button.interactable = enabled;
        _production.StyleRepresentativeButton(button, enabled ? enabledColor : Dim, enabled);
        if (enabled)
            return;
        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = Dim;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        button.colors = colors;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.color = new Color(0.62f, 0.64f, 0.68f, 1f);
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
        Place(odds.GetComponent<RectTransform>(), -220f, 664f, 280f, 64f);
        odds.onClick.AddListener(OpenOdds);

        Button gallery = CreateButton("ButtonGachaGallery", Panel.transform, "スチルギャラリー", new Color(1f, 0.96f, 0.72f, 1f));
        Place(gallery.GetComponent<RectTransform>(), 220f, 664f, 280f, 64f);
        Text galleryLabel = gallery.GetComponentInChildren<Text>();
        if (galleryLabel != null)
            galleryLabel.color = new Color(0.12f, 0.12f, 0.14f, 1f);
        gallery.onClick.AddListener(OpenGallery);

        Text stillHelp = CreateText("TextGachaStillHelp", Panel.transform, 24, TextAnchor.UpperCenter);
        stillHelp.color = new Color(0.78f, 0.80f, 0.86f, 1f);
        stillHelp.horizontalOverflow = HorizontalWrapMode.Wrap;
        stillHelp.verticalOverflow = VerticalWrapMode.Overflow;
        stillHelp.text = "スチルを得ると、スチルギャラリーで見られます。\n同じスチルを重ねると凸が進み、最大5凸です。\n1凸ごとに RGB自動生産+10、ピクセル生産量+1、\nキャラATK+1%、キャラDEF+1%、合成効率+1%です。\nすべて5凸になると、スチルの代わりに素材が出ます。";
        Place(stillHelp.rectTransform, 0f, 760f, 960f, 200f);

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
        ShowResultBatch(batch);
        Refresh();
    }

    static string FormatBatchHeader(GachaPullBatch batch)
    {
        if (batch == null)
            return "結果";
        System.Text.StringBuilder sb = new System.Text.StringBuilder(64);
        sb.Append("結果（無料").Append(batch.UsedFree.ToString()).Append("／有料")
            .Append(batch.UsedPaid.ToString()).Append("消費）");
        if (batch.SelectTicketsGained > 0)
            sb.Append("　選択チケット +").Append(batch.SelectTicketsGained.ToString());
        return sb.ToString();
    }

    void BuildResultPanel()
    {
        _resultPanel = CreateOverlay("PanelGachaResult");
        _resultHeader = CreateText("TextGachaResultHeader", _resultPanel.transform, 26, TextAnchor.MiddleCenter);
        _resultHeader.horizontalOverflow = HorizontalWrapMode.Wrap;
        _resultHeader.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform headerRect = _resultHeader.rectTransform;
        headerRect.anchorMin = new Vector2(0.04f, 1f);
        headerRect.anchorMax = new Vector2(0.96f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -24f);
        headerRect.sizeDelta = new Vector2(0f, 64f);

        GameObject grid = new GameObject("ResultGrid", typeof(RectTransform));
        grid.transform.SetParent(_resultPanel.transform, false);
        _resultGrid = grid.GetComponent<RectTransform>();
        _resultGrid.anchorMin = new Vector2(0.5f, 0.5f);
        _resultGrid.anchorMax = new Vector2(0.5f, 0.5f);
        _resultGrid.pivot = new Vector2(0.5f, 0.5f);
        _resultGrid.anchoredPosition = new Vector2(0f, 20f);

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
        ClearResultGrid();
        if (_resultHeader != null)
            _resultHeader.gameObject.SetActive(false);
        if (_resultGrid != null)
            _resultGrid.gameObject.SetActive(false);
        _resultText.gameObject.SetActive(true);
        _resultText.text = text ?? "";
        HideOverlays();
        _resultPanel.SetActive(true);
        _resultPanel.transform.SetAsLastSibling();
    }

    void ShowResultBatch(GachaPullBatch batch)
    {
        if (batch == null)
        {
            ShowResult("ガチャに失敗しました");
            return;
        }
        ShowResultRewards(FormatBatchHeader(batch), batch.Rewards);
    }

    void ShowResultRewards(string header, List<GachaReward> rewards)
    {
        if (_resultPanel == null || _resultGrid == null)
            return;
        HideOverlays();
        _resultPanel.SetActive(true);
        _resultPanel.transform.SetAsLastSibling();
        if (_resultText != null)
            _resultText.gameObject.SetActive(false);
        if (_resultHeader != null)
        {
            _resultHeader.gameObject.SetActive(true);
            _resultHeader.text = header ?? "結果";
        }
        _resultGrid.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        FillResultGrid(rewards);
        StartResultFx();
    }

    void ClearResultGrid()
    {
        StopResultFx();
        if (_resultGrid == null)
            return;
        for (int i = _resultGrid.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(_resultGrid.GetChild(i).gameObject);
    }

    void FillResultGrid(List<GachaReward> rewards)
    {
        ClearResultGrid();
        RectTransform panel = _resultPanel.GetComponent<RectTransform>();
        float panelW = panel != null ? panel.rect.width : 0f;
        float panelH = panel != null ? panel.rect.height : 0f;
        if (panelW < 8f)
            panelW = 1080f;
        if (panelH < 8f)
            panelH = 1600f;
        float gap = 12f;
        float availW = panelW - 48f;
        float availH = panelH - 220f;
        float cell = Mathf.Min((availW - gap * 2f) / 3f, (availH - gap * 3f) / 4f);
        if (cell < 80f)
            cell = 80f;
        _resultGrid.sizeDelta = new Vector2(cell * 3f + gap * 2f, cell * 4f + gap * 3f);
        int count = rewards != null ? rewards.Count : 0;
        int shown = 0;
        for (int i = 0; i < count; i++)
        {
            GachaReward reward = rewards[i];
            if (reward == null)
                continue;
            int col = shown % 3;
            int row = shown / 3;
            float delay = count > 1 ? shown * 0.2f : 0f;
            CreateResultCell(reward, cell, gap, col, row, delay);
            shown++;
        }
    }

    void CreateResultCell(GachaReward reward, float cell, float gap, int col, int row, float delay)
    {
        GameObject obj = new GameObject("ResultCell", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        obj.transform.SetParent(_resultGrid, false);
        obj.GetComponent<Image>().color = ResultRankColor(reward);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(cell, cell);
        rect.anchoredPosition = new Vector2(col * (cell + gap), -row * (cell + gap));

        Image icon = CreateImage("Icon", obj.transform, Color.white);
        icon.preserveAspect = true;
        Sprite sprite = RewardSprite(reward);
        if (sprite != null)
        {
            icon.sprite = sprite;
            icon.color = Color.white;
        }
        else
        {
            icon.color = reward.StillId > 0 && StillCatalog.Find(reward.StillId) != null
                ? StillCatalog.Find(reward.StillId).Tint
                : Dim;
        }
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0.08f, 0.36f);
        iconRect.anchorMax = new Vector2(0.92f, 0.94f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        Text label = CreateText("Label", obj.transform, 18, TextAnchor.UpperCenter);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.color = ResultRankTextColor(reward);
        label.text = reward.Label ?? "";
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.04f, 0.02f);
        labelRect.anchorMax = new Vector2(0.96f, 0.34f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        AddResultSparkles(obj.transform, reward, cell);
        CanvasGroup group = obj.GetComponent<CanvasGroup>();
        ResultReveal reveal = new ResultReveal();
        reveal.Cell = obj;
        reveal.Group = group;
        reveal.Delay = delay;
        reveal.Shown = delay <= 0f;
        if (group != null)
        {
            group.alpha = reveal.Shown ? 1f : 0f;
            group.blocksRaycasts = reveal.Shown;
            group.interactable = reveal.Shown;
        }
        _resultReveals.Add(reveal);
    }

    void AddResultSparkles(Transform cell, GachaReward reward, float cellSize)
    {
        int rank = ResultFxRank(reward);
        int count = rank <= 0 ? 5 : (rank == 1 ? 9 : (rank == 2 ? 14 : 22));
        float life = rank <= 0 ? 0.55f : (rank == 1 ? 0.75f : (rank == 2 ? 0.95f : 1.2f));
        float sizeMin = rank <= 0 ? 22f : (rank == 1 ? 30f : (rank == 2 ? 38f : 46f));
        float sizeMax = rank <= 0 ? 34f : (rank == 1 ? 46f : (rank == 2 ? 62f : 78f));
        float spread = cellSize * (rank <= 0 ? 0.42f : (rank == 1 ? 0.54f : (rank == 2 ? 0.66f : 0.78f)));
        Sprite sprite = SparkleSprite();
        for (int i = 0; i < count; i++)
        {
            GameObject root = new GameObject("Sparkle", typeof(RectTransform));
            root.transform.SetParent(cell, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            float angle = (i * 137.5f + rank * 18f) * Mathf.Deg2Rad;
            float dist = spread * (0.35f + 0.65f * ((i % 5) / 4f));
            Vector2 from = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (dist * 0.25f);
            Vector2 to = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
            rect.anchoredPosition = from;
            float size = Mathf.Lerp(sizeMin, sizeMax, (i % 4) / 3f);
            rect.sizeDelta = new Vector2(size, size);

            Color tint = SparkleColor(i, rank);
            Color outlineTint = DarkenSparkle(tint);
            tint.a = 0f;
            outlineTint.a = 0f;

            Image outline = CreateImage("Outline", root.transform, outlineTint);
            outline.sprite = sprite;
            outline.preserveAspect = true;
            RectTransform outlineRect = outline.rectTransform;
            outlineRect.anchorMin = new Vector2(0.5f, 0.5f);
            outlineRect.anchorMax = new Vector2(0.5f, 0.5f);
            outlineRect.pivot = new Vector2(0.5f, 0.5f);
            outlineRect.anchoredPosition = Vector2.zero;
            outlineRect.sizeDelta = new Vector2(size * 1.28f, size * 1.28f);

            Image image = CreateImage("Fill", root.transform, tint);
            image.sprite = sprite;
            image.preserveAspect = true;
            RectTransform fillRect = image.rectTransform;
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(size, size);

            ResultSparkle sparkle = new ResultSparkle();
            sparkle.Rect = rect;
            sparkle.Image = image;
            sparkle.Outline = outline;
            sparkle.Delay = i * (rank >= 3 ? 0.03f : 0.04f);
            sparkle.Cell = cell != null ? cell.gameObject : null;
            sparkle.Life = life;
            sparkle.From = from;
            sparkle.To = to;
            sparkle.Spin = (i % 2 == 0 ? 1f : -1f) * (80f + rank * 40f);
            sparkle.Tint = tint;
            sparkle.OutlineTint = outlineTint;
            _resultSparkles.Add(sparkle);
        }
    }

    static int ResultFxRank(GachaReward reward)
    {
        if (reward != null && reward.StillId > 0)
            return 3;
        return ResultRank(reward);
    }

    static Color SparkleColor(int index, int rank)
    {
        if (rank >= 2)
        {
            int pick = index % 4;
            if (rank >= 3 && index % 6 == 0)
                return Color.white;
            if (pick == 0)
                return LogoPink;
            if (pick == 1)
                return LogoGreen;
            if (pick == 2)
                return LogoBlue;
            return SparkleYellow;
        }
        int lowPick = index % 3;
        if (lowPick == 0)
            return LogoPink;
        if (lowPick == 1)
            return LogoGreen;
        return LogoBlue;
    }

    static Color DarkenSparkle(Color color)
    {
        return new Color(color.r * 0.42f, color.g * 0.42f, color.b * 0.42f, 1f);
    }

    static Sprite SparkleSprite()
    {
        if (_sparkleSprite != null)
            return _sparkleSprite;
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        float mid = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - mid);
                float dy = Mathf.Abs(y - mid);
                float armX = Mathf.Clamp01(1f - (dx / 2.1f + dy / 14f));
                float armY = Mathf.Clamp01(1f - (dy / 2.1f + dx / 14f));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 5.2f);
                float alpha = Mathf.Clamp01(armX + armY + core);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply();
        _sparkleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _sparkleSprite;
    }

    void StartResultFx()
    {
        _resultRevealElapsed = 0f;
        _resultRevealOn = _resultReveals.Count > 1;
        _resultFxOn = _resultSparkles.Count > 0;
        for (int i = 0; i < _resultSparkles.Count; i++)
        {
            ResultSparkle sparkle = _resultSparkles[i];
            if (sparkle == null)
                continue;
            sparkle.Age = 0f;
            SetSparkleAlpha(sparkle, 0f);
        }
    }

    void StopResultFx()
    {
        _resultFxOn = false;
        _resultRevealOn = false;
        _resultRevealElapsed = 0f;
        _resultSparkles.Clear();
        _resultReveals.Clear();
    }

    void TickResultReveal()
    {
        if (!_resultRevealOn || _resultPanel == null || !_resultPanel.activeSelf)
            return;
        _resultRevealElapsed += Time.deltaTime;
        bool any = false;
        for (int i = 0; i < _resultReveals.Count; i++)
        {
            ResultReveal reveal = _resultReveals[i];
            if (reveal == null || reveal.Shown)
                continue;
            if (_resultRevealElapsed < reveal.Delay)
            {
                any = true;
                continue;
            }
            reveal.Shown = true;
            if (reveal.Group != null)
            {
                reveal.Group.alpha = 1f;
                reveal.Group.blocksRaycasts = true;
                reveal.Group.interactable = true;
            }
        }
        if (!any)
            _resultRevealOn = false;
    }

    void TickResultFx()
    {
        if (!_resultFxOn || _resultPanel == null || !_resultPanel.activeSelf)
            return;
        bool any = false;
        for (int i = 0; i < _resultSparkles.Count; i++)
        {
            ResultSparkle sparkle = _resultSparkles[i];
            if (sparkle == null || sparkle.Rect == null || sparkle.Image == null)
                continue;
            if (sparkle.Cell != null)
            {
                CanvasGroup group = sparkle.Cell.GetComponent<CanvasGroup>();
                if (group != null && group.alpha < 0.01f)
                {
                    any = true;
                    continue;
                }
            }
            sparkle.Age += Time.deltaTime;
            float t = (sparkle.Age - sparkle.Delay) / sparkle.Life;
            if (t < 0f)
            {
                any = true;
                continue;
            }
            if (t >= 1f)
            {
                SetSparkleAlpha(sparkle, 0f);
                continue;
            }
            any = true;
            float wave = Mathf.Sin(t * Mathf.PI);
            sparkle.Rect.anchoredPosition = Vector2.Lerp(sparkle.From, sparkle.To, t);
            sparkle.Rect.localScale = Vector3.one * (0.35f + wave * 0.9f);
            sparkle.Rect.localEulerAngles = new Vector3(0f, 0f, sparkle.Spin * t);
            SetSparkleAlpha(sparkle, wave);
        }
        if (!any)
            _resultFxOn = false;
    }

    static void SetSparkleAlpha(ResultSparkle sparkle, float alpha)
    {
        if (sparkle == null)
            return;
        if (sparkle.Image != null)
        {
            Color tint = sparkle.Tint;
            tint.a = alpha;
            sparkle.Image.color = tint;
        }
        if (sparkle.Outline != null)
        {
            Color outline = sparkle.OutlineTint;
            outline.a = alpha;
            sparkle.Outline.color = outline;
        }
    }

    static Color ResultRankColor(GachaReward reward)
    {
        if (reward != null && reward.StillId > 0)
            return new Color(1f, 0.96f, 0.72f, 1f);
        int rank = ResultRank(reward);
        if (rank >= 2)
            return new Color(0.86f, 0.87f, 0.90f, 1f);
        if (rank == 1)
            return new Color(0.52f, 0.54f, 0.58f, 1f);
        return Card;
    }

    static Color ResultRankTextColor(GachaReward reward)
    {
        return ResultRank(reward) > 0 ? new Color(0.12f, 0.12f, 0.14f, 1f) : Color.white;
    }

    // 0=低, 1=中, 2=高。スチルは黄色、素材の高ランクは白寄りのグレー。
    static int ResultRank(GachaReward reward)
    {
        if (reward == null)
            return 0;
        if (reward.StillId > 0)
            return 2;
        if (reward.Category == GachaCategory.Rgb || reward.Kind == GachaRewardKind.Rgb)
        {
            if (reward.RgbTier == GachaRgbTier.Tap1000)
                return 2;
            if (reward.RgbTier == GachaRgbTier.Tap500)
                return 1;
            return 0;
        }
        if (reward.Category == GachaCategory.Pixel || reward.Kind == GachaRewardKind.Pixel)
        {
            if (reward.PixelTier == GachaPixelTier.All500)
                return 2;
            if (reward.PixelTier == GachaPixelTier.All250)
                return 1;
            return 0;
        }
        if (reward.OrbTier == GachaOrbTier.Each500)
            return 2;
        if (reward.OrbTier == GachaOrbTier.Each250)
            return 1;
        return 0;
    }

    static Sprite RewardSprite(GachaReward reward)
    {
        if (reward == null)
            return null;
        if (reward.StillId > 0)
        {
            StillDef def = StillCatalog.Find(reward.StillId);
            return StillImages.FirstSprite(def);
        }
        if (reward.Category == GachaCategory.Rgb || reward.Kind == GachaRewardKind.Rgb)
            return ControllerProduction.FeatureIcon("RGB生産_1024x1024.png");
        if (reward.Category == GachaCategory.Pixel || reward.Kind == GachaRewardKind.Pixel)
            return ControllerProduction.FeatureIcon("ピクセル生産_1024x1024.png");
        return ItemImages.SpriteOf(ItemIds.ExpOrb8);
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
        _galleryContent.anchoredPosition = Vector2.zero;
        _galleryContent.sizeDelta = new Vector2(0f, 0f);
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
        _viewerImage.preserveAspect = true;
        RectTransform viewerRect = _viewerImage.rectTransform;
        viewerRect.anchorMin = new Vector2(0.08f, 0.08f);
        viewerRect.anchorMax = new Vector2(0.38f, 0.30f);
        viewerRect.offsetMin = Vector2.zero;
        viewerRect.offsetMax = Vector2.zero;
        GameObject viewerHit = new GameObject("ButtonViewerImage", typeof(RectTransform), typeof(Image), typeof(Button));
        viewerHit.transform.SetParent(_galleryPanel.transform, false);
        RectTransform hitRect = viewerHit.GetComponent<RectTransform>();
        hitRect.anchorMin = viewerRect.anchorMin;
        hitRect.anchorMax = viewerRect.anchorMax;
        hitRect.offsetMin = Vector2.zero;
        hitRect.offsetMax = Vector2.zero;
        Image hitImage = viewerHit.GetComponent<Image>();
        hitImage.color = new Color(1f, 1f, 1f, 0f);
        Button viewerButton = viewerHit.GetComponent<Button>();
        viewerButton.targetGraphic = hitImage;
        viewerButton.transition = Selectable.Transition.None;
        viewerButton.onClick.AddListener(OpenStillFull);
        _viewerTitle = CreateText("ViewerTitle", _galleryPanel.transform, 28, TextAnchor.MiddleLeft);
        PlaceViewerText(_viewerTitle.rectTransform, 0.42f, 0.24f, 0.94f, 0.30f);
        _viewerMeta = CreateText("ViewerMeta", _galleryPanel.transform, 22, TextAnchor.MiddleLeft);
        _viewerMeta.color = new Color(0.8f, 0.82f, 0.88f, 1f);
        PlaceViewerText(_viewerMeta.rectTransform, 0.42f, 0.18f, 0.94f, 0.24f);
        _viewerMemo = CreateText("ViewerMemo", _galleryPanel.transform, 24, TextAnchor.UpperLeft);
        _viewerMemo.horizontalOverflow = HorizontalWrapMode.Wrap;
        _viewerMemo.verticalOverflow = VerticalWrapMode.Overflow;
        PlaceViewerText(_viewerMemo.rectTransform, 0.42f, 0.08f, 0.94f, 0.18f);

        Button close = CreateButton("ButtonGalleryClose", _galleryPanel.transform, "閉じる", new Color(0.75f, 0.28f, 0.24f, 1f));
        Place(close.GetComponent<RectTransform>(), 320f, 20f, 180f, 56f);
        close.onClick.AddListener(CloseGallery);
        BuildStillFull();
        _galleryPanel.SetActive(false);
    }

    void BuildStillFull()
    {
        _stillFull = new GameObject("PanelStillFull", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Canvas), typeof(GraphicRaycaster));
        _stillFull.transform.SetParent(ScreenRoot(), false);
        Stretch(_stillFull.GetComponent<RectTransform>());
        Canvas overlay = _stillFull.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 500;
        Image back = _stillFull.GetComponent<Image>();
        back.color = Color.black;
        Button button = _stillFull.GetComponent<Button>();
        button.targetGraphic = back;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(AdvanceStillFull);

        _stillFullImage = CreateImage("ImageStillFull", _stillFull.transform, Color.white);
        _stillFullImage.preserveAspect = true;
        _stillFullImage.raycastTarget = false;
        RectTransform imageRect = _stillFullImage.rectTransform;
        imageRect.anchorMin = new Vector2(0.5f, 0.5f);
        imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.anchoredPosition = Vector2.zero;
        _stillFull.SetActive(false);
    }

    void OpenStillFull()
    {
        if (_stillFull == null || _viewerImage == null || _viewerImage.sprite == null)
            return;
        Transform root = ScreenRoot();
        if (root != null)
            _stillFull.transform.SetParent(root, false);
        Stretch(_stillFull.GetComponent<RectTransform>());
        _stillFull.SetActive(true);
        _stillFull.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        if (IsFrameStill())
            ShowViewerFrame(0);
        else
            PaintStillFull(_viewerImage.sprite);
    }

    void AdvanceStillFull()
    {
        if (IsFrameStill() && _viewerFrame < _viewerFrames.Length - 1)
        {
            ShowViewerFrame(_viewerFrame + 1);
            return;
        }
        CloseStillFull();
    }

    bool IsFrameStill()
    {
        return _viewerFrames != null && _viewerFrames.Length > 1;
    }

    void ShowViewerFrame(int frame)
    {
        if (!IsFrameStill())
            return;
        if (frame < 0)
            frame = 0;
        if (frame >= _viewerFrames.Length)
            frame = _viewerFrames.Length - 1;
        _viewerFrame = frame;
        _viewerFrameLeft = 0.3f;
        Sprite sprite = StillImages.SpriteOf(_viewerKind, _viewerFrames[_viewerFrame]);
        if (sprite == null)
            return;
        if (_viewerImage != null)
        {
            _viewerImage.sprite = sprite;
            _viewerImage.color = Color.white;
            _viewerImage.preserveAspect = true;
            if (_viewerImage.canvasRenderer != null)
                _viewerImage.canvasRenderer.SetColor(Color.white);
        }
        if (_stillFull != null && _stillFull.activeSelf)
            PaintStillFull(sprite);
    }

    void CloseStillFull()
    {
        if (_stillFull != null)
            _stillFull.SetActive(false);
        if (IsFrameStill())
            _viewerFrameLeft = 0.3f;
    }

    void CloseGallery()
    {
        CloseStillFull();
        if (_galleryPanel != null)
            _galleryPanel.SetActive(false);
    }

    void PaintStillFull(Sprite sprite)
    {
        if (_stillFullImage == null || sprite == null)
            return;
        _stillFullImage.sprite = sprite;
        _stillFullImage.color = Color.white;
        _stillFullImage.preserveAspect = true;
        RectTransform view = _stillFull != null ? _stillFull.GetComponent<RectTransform>() : null;
        float viewW = view != null ? view.rect.width : 0f;
        float viewH = view != null ? view.rect.height : 0f;
        if (viewW < 8f)
            viewW = 1080f;
        if (viewH < 8f)
            viewH = 1920f;
        float spriteW = sprite.rect.width;
        float spriteH = sprite.rect.height;
        if (spriteW < 1f)
            spriteW = 1f;
        if (spriteH < 1f)
            spriteH = 1f;
        bool landscape = spriteW > spriteH;
        float fitW = landscape ? spriteH : spriteW;
        float fitH = landscape ? spriteW : spriteH;
        float scale = Mathf.Min(viewW / fitW, viewH / fitH);
        RectTransform rect = _stillFullImage.rectTransform;
        rect.localEulerAngles = landscape ? new Vector3(0f, 0f, 270f) : Vector3.zero;
        rect.sizeDelta = new Vector2(spriteW * scale, spriteH * scale);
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
        AddGalleryKind(StillKind.Title, all);
        AddGalleryKind(StillKind.Story, all);
        AddGalleryKind(StillKind.Other, all);
    }

    void AddGalleryKind(StillKind kind, StillDef[] all)
    {
        bool any = false;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].Kind == kind)
            {
                any = true;
                break;
            }
        }
        if (!any)
            return;
        Text header = CreateText("StillKind" + kind.ToString(), _galleryContent, 24, TextAnchor.MiddleLeft);
        header.text = StillCatalog.KindLabel(kind);
        header.color = new Color(0.86f, 0.88f, 0.92f, 1f);
        header.horizontalOverflow = HorizontalWrapMode.Overflow;
        header.verticalOverflow = VerticalWrapMode.Overflow;
        Stretch(header.rectTransform);
        header.rectTransform.offsetMin = new Vector2(16f, 0f);
        header.rectTransform.offsetMax = new Vector2(-16f, 0f);
        LayoutElement headerElement = header.gameObject.AddComponent<LayoutElement>();
        headerElement.preferredHeight = 40f;
        headerElement.minHeight = 40f;
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null || def.Kind != kind)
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
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(24f, 0f);
                label.rectTransform.offsetMax = new Vector2(-24f, 0f);
                if (owned)
                    label.text = def.Title + "　" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸";
                else
                    label.text = "？？？　未取得";
            }
            if (owned)
                AddGalleryThumb(row.transform, def, label);
            row.onClick.AddListener(() => ShowViewer(id));
        }
    }

    void AddGalleryThumb(Transform row, StillDef def, Text label)
    {
        Sprite sprite = StillImages.FirstSprite(def);
        if (sprite == null || row == null)
            return;
        Image thumb = CreateImage("Thumb", row, Color.white);
        thumb.sprite = sprite;
        thumb.preserveAspect = true;
        RectTransform rect = thumb.rectTransform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-12f, 0f);
        rect.sizeDelta = new Vector2(80f, 80f);
        if (label != null)
            label.rectTransform.offsetMax = new Vector2(-104f, 0f);
    }

    void ShowViewer(int stillId)
    {
        _viewerStillId = stillId;
        StillDef def = StillCatalog.Find(stillId);
        StopGalleryStill();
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
            CloseStillFull();
            return;
        }
        int copies = _production.Stills.Copies(stillId);
        bool owned = copies > 0;
        if (_viewerTitle != null)
            _viewerTitle.text = owned ? def.Title : "？？？";
        if (_viewerMeta != null)
        {
            _viewerMeta.text = owned
                ? (StillCatalog.KindLabel(def.Kind)
                    + "　" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸")
                : "未取得";
        }
        if (_viewerMemo != null)
            _viewerMemo.text = owned ? def.Memo : "取得するとメモが読めます。";
        if (_viewerImage == null)
            return;
        Sprite sprite = null;
        if (owned)
        {
            _viewerKind = def.Kind;
            _viewerFrames = StillImages.FrameFiles(def.Kind, def.Name);
            _viewerFrame = 0;
            _viewerFrameLeft = 0.3f;
            if (_viewerFrames != null && _viewerFrames.Length > 0)
                sprite = StillImages.SpriteOf(def.Kind, _viewerFrames[0]);
        }
        _viewerImage.sprite = sprite;
        _viewerImage.preserveAspect = sprite != null;
        _viewerImage.color = sprite != null ? Color.white : (owned ? def.Tint : new Color(0.08f, 0.08f, 0.1f, 1f));
        if (_viewerImage.canvasRenderer != null)
            _viewerImage.canvasRenderer.SetColor(Color.white);
        if (_stillFull != null && _stillFull.activeSelf)
        {
            if (sprite != null)
                PaintStillFull(sprite);
            else
                CloseStillFull();
        }
    }

    void TickGalleryStill()
    {
        if (_galleryPanel == null || !_galleryPanel.activeSelf)
            return;
        if (_stillFull != null && _stillFull.activeSelf)
            return;
        if (_viewerFrames == null || _viewerFrames.Length <= 1 || _viewerImage == null)
            return;
        _viewerFrameLeft -= Time.deltaTime;
        if (_viewerFrameLeft > 0f)
            return;
        _viewerFrame++;
        if (_viewerFrame >= _viewerFrames.Length)
            _viewerFrame = 0;
        Sprite sprite = StillImages.SpriteOf(_viewerKind, _viewerFrames[_viewerFrame]);
        if (sprite != null)
        {
            _viewerImage.sprite = sprite;
            _viewerImage.color = Color.white;
            _viewerImage.preserveAspect = true;
            if (_viewerImage.canvasRenderer != null)
                _viewerImage.canvasRenderer.SetColor(Color.white);
        }
        _viewerFrameLeft = 0.3f;
    }

    void StopGalleryStill()
    {
        _viewerFrames = null;
        _viewerFrame = 0;
        _viewerFrameLeft = 0f;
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
        _selectContent.anchoredPosition = Vector2.zero;
        _selectContent.sizeDelta = new Vector2(0f, 0f);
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
        close.onClick.AddListener(CloseSelectPanel);
        BuildSelectConfirm();
        _selectPanel.SetActive(false);
    }

    void BuildSelectConfirm()
    {
        _selectConfirm = new GameObject("PanelSelectConfirm", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
        _selectConfirm.transform.SetParent(ScreenRoot(), false);
        Stretch(_selectConfirm.GetComponent<RectTransform>());
        Canvas overlay = _selectConfirm.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 510;
        _selectConfirm.GetComponent<Image>().color = Color.black;

        _selectConfirmImage = CreateImage("ImageSelectConfirm", _selectConfirm.transform, Color.white);
        _selectConfirmImage.preserveAspect = true;
        RectTransform imageRect = _selectConfirmImage.rectTransform;
        imageRect.anchorMin = new Vector2(0.5f, 0.5f);
        imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.anchoredPosition = Vector2.zero;

        Text ask = CreateText("TextSelectConfirm", _selectConfirm.transform, 30, TextAnchor.MiddleCenter);
        ask.text = "こちらのスチルを選択しますか？";
        PlaceBottom(ask.rectTransform, 0f, 168f, 900f, 48f);

        Button yes = CreateButton("ButtonSelectConfirmYes", _selectConfirm.transform, "はい", Claim);
        PlaceBottom(yes.GetComponent<RectTransform>(), -160f, 56f, 240f, 72f);
        yes.onClick.AddListener(ConfirmSelectYes);

        Button no = CreateButton("ButtonSelectConfirmNo", _selectConfirm.transform, "いいえ", Dim);
        PlaceBottom(no.GetComponent<RectTransform>(), 160f, 56f, 240f, 72f);
        no.onClick.AddListener(CloseSelectConfirm);

        _selectConfirm.SetActive(false);
    }

    void CloseSelectPanel()
    {
        CloseSelectConfirm();
        if (_selectPanel != null)
            _selectPanel.SetActive(false);
    }

    void OpenSelectConfirm(int stillId)
    {
        if (_selectConfirm == null)
        {
            PushSelect(stillId);
            return;
        }
        StillDef def = StillCatalog.Find(stillId);
        Sprite sprite = StillImages.FirstSprite(def);
        _selectConfirmId = stillId;
        Transform root = ScreenRoot();
        if (root != null)
            _selectConfirm.transform.SetParent(root, false);
        Stretch(_selectConfirm.GetComponent<RectTransform>());
        _selectConfirm.SetActive(true);
        _selectConfirm.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        if (sprite != null)
            PaintSelectConfirm(sprite);
        else if (_selectConfirmImage != null)
        {
            _selectConfirmImage.sprite = null;
            _selectConfirmImage.color = def != null ? def.Tint : Dim;
        }
    }

    void CloseSelectConfirm()
    {
        _selectConfirmId = 0;
        if (_selectConfirm != null)
            _selectConfirm.SetActive(false);
    }

    void ConfirmSelectYes()
    {
        int stillId = _selectConfirmId;
        CloseSelectConfirm();
        if (stillId > 0)
            PushSelect(stillId);
    }

    void PaintSelectConfirm(Sprite sprite)
    {
        if (_selectConfirmImage == null || sprite == null)
            return;
        _selectConfirmImage.sprite = sprite;
        _selectConfirmImage.color = Color.white;
        _selectConfirmImage.preserveAspect = true;
        RectTransform view = _selectConfirm != null ? _selectConfirm.GetComponent<RectTransform>() : null;
        float viewW = view != null ? view.rect.width : 0f;
        float viewH = view != null ? view.rect.height : 0f;
        if (viewW < 8f)
            viewW = 1080f;
        if (viewH < 8f)
            viewH = 1920f;
        float bottom = 240f;
        viewH -= bottom;
        if (viewH < 8f)
            viewH = 8f;
        float spriteW = sprite.rect.width;
        float spriteH = sprite.rect.height;
        if (spriteW < 1f)
            spriteW = 1f;
        if (spriteH < 1f)
            spriteH = 1f;
        bool landscape = spriteW > spriteH;
        float fitW = landscape ? spriteH : spriteW;
        float fitH = landscape ? spriteW : spriteH;
        float scale = Mathf.Min(viewW / fitW, viewH / fitH);
        RectTransform rect = _selectConfirmImage.rectTransform;
        rect.localEulerAngles = landscape ? new Vector3(0f, 0f, 270f) : Vector3.zero;
        rect.sizeDelta = new Vector2(spriteW * scale, spriteH * scale);
        rect.anchoredPosition = new Vector2(0f, bottom * 0.5f);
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
            element.preferredHeight = 96f;
            Text label = row.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 26;
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(24f, 0f);
                label.rectTransform.offsetMax = new Vector2(-24f, 0f);
                label.text = StillCatalog.KindLabel(def.Kind) + "　" + def.Title + "　" + copies.ToString() + " → " + (copies + 1).ToString() + "凸";
            }
            AddGalleryThumb(row.transform, def, label);
            row.onClick.AddListener(() => OpenSelectConfirm(id));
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
        CloseSelectConfirm();
        if (_selectPanel != null)
            _selectPanel.SetActive(false);
        GachaReward reward = new GachaReward();
        reward.StillId = stillId;
        reward.Category = GachaCategory.Still;
        reward.Kind = GachaRewardKind.StillNew;
        StillDef selected = StillCatalog.Find(stillId);
        int copies = _production.Stills != null ? _production.Stills.Copies(stillId) : 0;
        reward.Label = (selected != null ? selected.Title : message) + "\n" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸";
        List<GachaReward> rewards = new List<GachaReward>();
        rewards.Add(reward);
        ShowResultRewards("選択チケット", rewards);
        Refresh();
    }

    void HideOverlays()
    {
        if (_resultPanel != null)
            _resultPanel.SetActive(false);
        if (_oddsPanel != null)
            _oddsPanel.SetActive(false);
        CloseStillFull();
        CloseSelectConfirm();
        if (_galleryPanel != null)
            _galleryPanel.SetActive(false);
        if (_selectPanel != null)
            _selectPanel.SetActive(false);
    }

    Transform ScreenRoot()
    {
        if (Panel != null)
        {
            Canvas canvas = Panel.GetComponentInParent<Canvas>();
            if (canvas != null)
                return canvas.transform;
            if (Panel.transform.parent != null)
                return Panel.transform.parent;
        }
        return _galleryPanel != null ? _galleryPanel.transform : transform;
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

    static void PlaceViewerText(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
    {
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    sealed class ResultSparkle
    {
        public GameObject Cell;
        public RectTransform Rect;
        public Image Image;
        public Image Outline;
        public float Age;
        public float Delay;
        public float Life;
        public Vector2 From;
        public Vector2 To;
        public float Spin;
        public Color Tint;
        public Color OutlineTint;
    }

    sealed class ResultReveal
    {
        public GameObject Cell;
        public CanvasGroup Group;
        public float Delay;
        public bool Shown;
    }
}
