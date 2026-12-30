using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//バトル編成パネルのコントロール
public class ControllerBattlePartyClass : MonoBehaviour
{
    //マスのボタン名は「ButtonBattlePartyCell」+ x + y (例: ButtonBattlePartyCell13 は x=1, y=3)
    public const string CELL_BUTTON_PREFIX = "ButtonBattlePartyCell";
    public const string PERSON_BUTTON_PREFIX = "ButtonBattlePartyPerson";
    const string CellStatusName = "PartyStatus";

    CharacterClass[] CharactersAll;
    ControllerProduction ControllerProduction;

    //表示中の編成セット(1～BATTLE_PARTY_SET_NUM)
    int CurrentSetIndex = 1;

    //[0]がセット1のタブ
    [SerializeField] Button[] ButtonBattlePartySets = new Button[Constants.BATTLE_PARTY_SET_NUM];
    [SerializeField] Text TextBattlePartyTotal;
    [SerializeField] Button ButtonClearBattleParty;
    Text TextPartyLocked;

    Button[,] ButtonCells = new Button[Constants.BATTLE_FORMATION_SIZE + 1, Constants.BATTLE_FORMATION_SIZE + 1];
    Button[] ButtonPeople = new Button[Constants.BATTLE_PERSON_SLOT_NUM + 1];
    bool PersonColumnShifted;

    Color ColorCellEmpty = new Color(0.2f, 0.2f, 0.2f, 1.0f);
    Color ColorClear = new Color(0.86f, 0.16f, 0.12f, 1f);
    static readonly Color[] SetColors =
    {
        new Color(0.86f, 0.16f, 0.12f, 1f),
        new Color(0.12f, 0.72f, 0.22f, 1f),
        new Color(0.16f, 0.38f, 0.92f, 1f),
        new Color(0.62f, 0.28f, 0.92f, 1f),
        new Color(0.95f, 0.78f, 0.16f, 1f),
    };

    public void Initialize(ref CharacterClass[] argCharactersAll, ControllerProduction argControllerProduction)
    {
        CharactersAll = argCharactersAll;
        ControllerProduction = argControllerProduction;

        for (int i = 0; i < ButtonBattlePartySets.Length; i++)
        {
            int setIndex = i + 1;//匿名メソッドの外部変数のキャプチャの関係で、別の変数に代入
            ButtonBattlePartySets[i].onClick.AddListener(() => PushButtonSelectBattlePartySet(setIndex));
        }

        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                string cellButtonName = CELL_BUTTON_PREFIX + x.ToString() + y.ToString();
                GameObject cellObject = GameObject.Find(cellButtonName);
                if (cellObject == null)
                {
                    Debug.LogWarning(cellButtonName + " が見つかりません");
                    continue;
                }
                ButtonCells[x, y] = cellObject.GetComponent<Button>();
                ButtonCells[x, y].onClick.AddListener(() => ControllerProduction.PushButtonSelectCharacter(cellButtonName));
            }
        }

        CreatePersonSlots();

        ButtonClearBattleParty.onClick.AddListener(PushButtonClearBattleParty);
        ApplyPartyChrome();
    }

    void ApplyPartyChrome()
    {
        GameObject panelObject = GameObject.Find("PanelBattleParty");
        if (panelObject == null)
            return;
        Image panelImage = panelObject.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = Color.black;
            panelImage.raycastTarget = true;
        }
        if (TextBattlePartyTotal != null)
            TextBattlePartyTotal.gameObject.SetActive(false);
        EnsureStageButton(panelObject.transform);
        PlaceClearButton(panelObject.transform);
        EnsurePartyLockedNote(panelObject.transform);
    }

    // 出撃中のセットを見ているとき、クリアの上の空きに出す。
    void EnsurePartyLockedNote(Transform panel)
    {
        if (panel == null)
            return;
        if (TextPartyLocked == null)
        {
            Transform found = panel.Find("TextBattlePartyLocked");
            if (found != null)
                TextPartyLocked = found.GetComponent<Text>();
        }
        if (TextPartyLocked == null)
        {
            GameObject textObject = new GameObject("TextBattlePartyLocked", typeof(RectTransform));
            textObject.transform.SetParent(panel, false);
            Text text = textObject.AddComponent<Text>();
            Text sample = ButtonClearBattleParty != null ? ButtonClearBattleParty.GetComponentInChildren<Text>() : null;
            text.font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = "出撃中は編集できません";
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            TextPartyLocked = text;
        }
        TextPartyLocked.gameObject.SetActive(false);
    }

    void PlacePartyLockedNote(bool show)
    {
        if (TextPartyLocked == null)
            return;
        TextPartyLocked.gameObject.SetActive(show);
        if (!show)
            return;

        RectTransform note = TextPartyLocked.rectTransform;
        RectTransform panel = note.parent as RectTransform;
        float width = panel != null && panel.rect.width > 8f ? panel.rect.width - 48f : 720f;
        note.sizeDelta = new Vector2(width, 72f);
        note.SetAsLastSibling();

        RectTransform clear = ButtonClearBattleParty != null ? ButtonClearBattleParty.GetComponent<RectTransform>() : null;
        Button cell = ButtonCells[1, 1];
        RectTransform formation = cell != null ? cell.transform.parent as RectTransform : null;
        if (panel == null || clear == null || formation == null || formation.rect.height < 8f || clear.rect.height < 8f)
        {
            float clearHeight = clear != null ? clear.sizeDelta.y : 160f;
            if (clearHeight < 8f)
                clearHeight = 160f;
            float clearCenter = clear != null ? clear.anchoredPosition.y : 88f;
            note.anchorMin = new Vector2(0.5f, 0f);
            note.anchorMax = new Vector2(0.5f, 0f);
            note.pivot = new Vector2(0.5f, 0.5f);
            note.anchoredPosition = new Vector2(0f, clearCenter + clearHeight * 0.5f + 48f);
            return;
        }

        float gridBottom = EdgeCenterInPanel(panel, formation, false).y;
        float clearTop = EdgeCenterInPanel(panel, clear, true).y;
        float mid = (gridBottom + clearTop) * 0.5f;
        if (gridBottom - clearTop < 72f)
            mid = clearTop + 40f;
        note.anchorMin = new Vector2(0.5f, 0.5f);
        note.anchorMax = new Vector2(0.5f, 0.5f);
        note.pivot = new Vector2(0.5f, 0.5f);
        note.anchoredPosition = new Vector2(0f, mid);
    }

    // ステージボタンと同じ高さで、横だけパネルの中央へ置く。
    void PlaceClearButton(Transform panel)
    {
        if (ButtonClearBattleParty == null || panel == null)
            return;
        RectTransform rect = ButtonClearBattleParty.GetComponent<RectTransform>();
        Vector2 size = rect.sizeDelta;
        if (size.x < 40f)
            size.x = 160f;
        if (size.y < 40f)
            size.y = 160f;
        rect.SetParent(panel, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, 88f);
        rect.SetAsLastSibling();
    }

    void EnsureStageButton(Transform panel)
    {
        Transform found = panel.Find("ButtonBattlePartyToStage");
        if (found == null)
        {
            GameObject buttonObject = new GameObject("ButtonBattlePartyToStage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(panel, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = Color.white;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = "ステージ";
            text.fontSize = 40;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 40;
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            button.onClick.AddListener(ControllerProduction.PushButtonSelectSceneBattleStage);
            found = buttonObject.transform;
        }

        RectTransform rect = found.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(90f, 88f);
        rect.sizeDelta = new Vector2(160f, 160f);
        found.SetAsLastSibling();
        PaintUsualButton(found.GetComponent<Button>(), Color.white, true);
    }

    public int GetCurrentSetIndex()
    {
        return CurrentSetIndex;
    }

    public static bool IsCellButton(Button argButton)
    {
        return argButton != null && argButton.name.StartsWith(CELL_BUTTON_PREFIX);
    }

    public static bool IsPersonButton(Button argButton)
    {
        return argButton != null && argButton.name.StartsWith(PERSON_BUTTON_PREFIX);
    }

    public static int PersonSlot(Button argButton)
    {
        if (!IsPersonButton(argButton) || argButton.name.Length < 1)
            return 0;
        return argButton.name[argButton.name.Length - 1] - '0';
    }

    public static void GetCellPosition(Button argButton, out int x, out int y)
    {
        string position = argButton.name.Substring(argButton.name.Length - 2, 2);
        x = position[0] - '0';
        y = position[1] - '0';
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //ボタン

    //セットのタブが押されたら
    public void PushButtonSelectBattlePartySet(int argSetIndex)
    {
        CurrentSetIndex = argSetIndex;
        Refresh();
    }

    //クリアボタンが押されたら
    public void PushButtonClearBattleParty()
    {
        ControllerProduction.ClearBattlePartySet(CurrentSetIndex);
        Refresh();
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //表示

    // ステージ画面で選んでいるセットを開く。
    public void Open(int setIndex)
    {
        if (setIndex >= 1 && setIndex <= Constants.BATTLE_PARTY_SET_NUM)
            CurrentSetIndex = setIndex;
        Refresh();
    }

    public void Refresh()
    {
        int activeSet = ControllerProduction.GetActiveBattlePartySet();
        //出撃中のセットは SetBattlePartyCharacter で弾かれるので、マスも押せなくする
        bool isActiveSet = activeSet == CurrentSetIndex;

        for (int i = 0; i < ButtonBattlePartySets.Length; i++)
        {
            if (ButtonBattlePartySets[i] == null)
                continue;
            int setIndex = i + 1;
            Text label = ButtonBattlePartySets[i].GetComponentInChildren<Text>();
            if (label != null)
                label.text = "セット" + setIndex.ToString() + (setIndex == activeSet ? "\n出撃中" : "");
            Color setColor = SetColors[Mathf.Clamp(i, 0, SetColors.Length - 1)];
            PaintUsualButton(ButtonBattlePartySets[i], setColor, true);
            SetSelectScreen(ButtonBattlePartySets[i], setIndex == CurrentSetIndex);
        }

        int memberNum = 0;

        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                if (ButtonCells[x, y] == null)
                    continue;

                uint characterId = ControllerProduction.GetBattlePartyCharacter(CurrentSetIndex, x, y);
                Button cellButton = ButtonCells[x, y];
                Text cellText = CellLabel(cellButton);
                cellButton.interactable = !isActiveSet;

                if (characterId == 0)
                {
                    cellButton.image.sprite = null;
                    cellButton.image.color = ColorCellEmpty;
                    if (cellText != null)
                        cellText.text = "+";
                    CatalogNewMark.Apply(cellButton.transform, null);
                    ControllerProduction.RemoveAttributeGlow(cellButton.transform);
                    ApplyCellStatus(cellButton, null);
                    continue;
                }

                cellButton.image.sprite = CreateCharacterSprite(characterId);
                cellButton.image.color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
                if (cellText != null)
                    cellText.text = "";

                CharacterClass member = ImportedCharacters.FindAny(CharactersAll, characterId);
                CatalogNewMark.Apply(cellButton.transform, member);
                if (member != null)
                    ControllerProduction.EnsureOwnedAttributeGlow(cellButton.transform, member);
                else
                    ControllerProduction.RemoveAttributeGlow(cellButton.transform);
                ApplyCellStatus(cellButton, member);
                if (member == null || member.Stats == null || member.Stats[0] == null)
                    continue;
                memberNum++;
            }
        }

        int personNum = RefreshPeople(isActiveSet);

        bool canClear = !isActiveSet && (memberNum > 0 || personNum > 0);
        PaintUsualButton(ButtonClearBattleParty, ColorClear, canClear);
        if (ButtonClearBattleParty != null)
            ButtonClearBattleParty.interactable = canClear;
        PlacePersonSlots();
        PlacePartyLockedNote(isActiveSet);
    }

    void Update()
    {
        if (ControllerProduction == null)
            return;
        float wave = Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.5f) * 0.5f + 0.5f;
        float alpha = Mathf.Lerp(0.15f, 1f, wave);
        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                Button cell = ButtonCells[x, y];
                if (cell == null)
                    continue;
                uint id = ControllerProduction.GetBattlePartyCharacter(CurrentSetIndex, x, y);
                bool blink = OwnsNone(id);
                CanvasGroup group = cell.GetComponent<CanvasGroup>();
                if (!blink)
                {
                    if (group != null && group.alpha != 1f)
                        group.alpha = 1f;
                    continue;
                }
                if (group == null)
                    group = cell.gameObject.AddComponent<CanvasGroup>();
                group.alpha = alpha;
            }
        }
    }

    bool OwnsNone(uint id)
    {
        if (id == 0)
            return false;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, id);
        if (character != null && character.OwnedNumCur < 1)
            return true;
        return ControllerProduction != null && ControllerProduction.IsHospitalNurse(id);
    }

    void PaintUsualButton(Button button, Color color, bool enabled)
    {
        if (button == null || ControllerProduction == null)
            return;
        ControllerProduction.StyleRepresentativeButton(button, color, enabled);
        if (enabled)
            return;
        button.interactable = false;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.color = new Color(0.45f, 0.45f, 0.45f, 1f);
    }

    static void SetSelectScreen(Button button, bool on)
    {
        if (button == null)
            return;
        Transform existing = button.transform.Find("SelectScreen");
        if (!on)
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            return;
        }

        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("SelectScreen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button.transform, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = WhitePoint();
            image.type = Image.Type.Simple;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            existing = obj.transform;
        }
        else
            image = existing.GetComponent<Image>();

        image.color = new Color(1f, 1f, 1f, 0.5f);
        existing.SetSiblingIndex(0);
        existing.gameObject.SetActive(true);
    }

    static Sprite _whitePoint;

    static Sprite WhitePoint()
    {
        if (_whitePoint != null)
            return _whitePoint;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _whitePoint = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        _whitePoint.hideFlags = HideFlags.HideAndDontSave;
        return _whitePoint;
    }

    static Text CellLabel(Button cellButton)
    {
        if (cellButton == null)
            return null;
        Text[] labels = cellButton.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null)
                continue;
            if (labels[i].gameObject.name == "CatalogNewMark")
                continue;
            if (labels[i].transform.parent != null && labels[i].transform.parent.name == CellStatusName)
                continue;
            return labels[i];
        }
        return null;
    }

    // キャラ画像の下に、レベルと合成回数を1行で出す。上限は赤字。
    void ApplyCellStatus(Button cellButton, CharacterClass character)
    {
        if (cellButton == null)
            return;
        Transform existing = cellButton.transform.Find(CellStatusName);
        if (character == null)
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            return;
        }

        Text label;
        if (existing == null)
        {
            GameObject plate = new GameObject(CellStatusName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            plate.transform.SetParent(cellButton.transform, false);
            Image plateImage = plate.GetComponent<Image>();
            plateImage.sprite = WhitePoint();
            plateImage.type = Image.Type.Simple;
            plateImage.color = new Color(0f, 0f, 0f, 0.62f);
            plateImage.raycastTarget = false;

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(plate.transform, false);
            label = textObject.AddComponent<Text>();
            Text sample = CellLabel(cellButton);
            label.font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.supportRichText = true;
            existing = plate.transform;
        }
        else
            label = existing.GetComponentInChildren<Text>();

        RectTransform plateRect = existing.GetComponent<RectTransform>();
        plateRect.anchorMin = new Vector2(0f, 0f);
        plateRect.anchorMax = new Vector2(1f, 0.16f);
        plateRect.offsetMin = Vector2.zero;
        plateRect.offsetMax = Vector2.zero;
        if (label != null)
        {
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 26;
            label.fontSize = 26;
            RectTransform textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 1f);
            textRect.offsetMax = new Vector2(-4f, -1f);
            label.text = CellStatusText(character);
        }

        existing.gameObject.SetActive(true);
        existing.SetAsLastSibling();
    }

    string CellStatusText(CharacterClass character)
    {
        long level = ToLong(character.Level);
        if (level < 1)
            level = 1;
        long levelCap = 0;
        BattleBalanceConfig config = ControllerProduction != null ? ControllerProduction.GetBattleBalance() : null;
        if (config != null)
            levelCap = config.MaxLevel;
        long fusion = ToLong(character.FusionCount);
        long fusionCap = FusionBonus.MaxCount;
        string levelText = UiNumber.LevelText("Lv " + UiNumber.Format(level), level, levelCap);
        string fusionText = UiNumber.LevelText("合成 " + UiNumber.Format(fusion) + "回", fusion, fusionCap);
        return levelText + " / " + fusionText;
    }

    static long ToLong(ulong value)
    {
        if (value > (ulong)long.MaxValue)
            return long.MaxValue;
        return (long)value;
    }

    Sprite CreateCharacterSprite(uint argCharacterId)
    {
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, argCharacterId);
        Texture2D tex = character != null ? character.ImageTexture2D : null;
        if (tex == null)
            return Resources.Load<Sprite>("NoImageSprite");

        return Sprite.Create(tex, new UnityEngine.Rect(0, 0, character.Size, character.Size), new Vector2(0.5f, 0.5f));
    }

    void CreatePersonSlots()
    {
        Button sample = ButtonCells[1, 1];
        if (sample == null)
        {
            Debug.LogWarning("編成の左列がないので、人の枠を置けません");
            return;
        }
        RectTransform panel = sample.transform.parent.parent as RectTransform;
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            string name = PERSON_BUTTON_PREFIX + slot.ToString();
            Transform existing = panel != null ? panel.Find(name) : null;
            if (existing == null)
                existing = sample.transform.parent.Find(name);
            GameObject buttonObject = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            if (panel != null)
                buttonObject.transform.SetParent(panel, false);
            Button button = buttonObject.GetComponent<Button>();
            Image image = buttonObject.GetComponent<Image>();
            button.targetGraphic = image;
            image.color = ColorCellEmpty;
            image.raycastTarget = true;
            if (buttonObject.GetComponentInChildren<Text>() == null)
            {
                GameObject textObject = new GameObject("Text", typeof(RectTransform));
                textObject.transform.SetParent(buttonObject.transform, false);
                RectTransform textRect = textObject.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;
                Text text = textObject.AddComponent<Text>();
                Text sampleText = sample.GetComponentInChildren<Text>();
                text.font = sampleText != null && sampleText.font != null ? sampleText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 22;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 10;
                text.resizeTextMaxSize = 28;
                text.text = "作者";
                text.raycastTarget = false;
            }
            Text existingLabel = buttonObject.GetComponentInChildren<Text>();
            if (existingLabel != null && (existingLabel.text == "人" || existingLabel.text.Length == 0))
                existingLabel.text = "作者";
            int captured = slot;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ControllerProduction.PushButtonSelectCharacter(PERSON_BUTTON_PREFIX + captured.ToString()));
            GameAudio.ForceBindUi(button);
            ButtonPeople[slot] = button;
        }
        StartCoroutine(PlacePersonSlotsAfterLayout());
    }

    IEnumerator PlacePersonSlotsAfterLayout()
    {
        yield return null;
        PlacePersonSlots();
    }

    void PlacePersonSlots()
    {
        if (ControllerProduction == null || !ControllerProduction.IsBattleAuthorPlacementOpen())
            return;
        Button sample = ButtonCells[1, 1];
        if (sample == null || ButtonPeople[1] == null)
            return;
        RectTransform formation = sample.transform.parent as RectTransform;
        RectTransform panel = formation.parent as RectTransform;
        if (panel == null)
            return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(formation);
        if (panel.rect.width < 8f || sample.GetComponent<RectTransform>().rect.width < 8f)
            return;

        GridLayoutGroup grid = formation.GetComponent<GridLayoutGroup>();
        float cellSize = grid != null ? grid.cellSize.y : sample.GetComponent<RectTransform>().rect.height;
        if (cellSize < 8f)
            cellSize = 280f;
        float gap = 16f;
        Vector2 firstLeft = LeftCenterInPanel(panel, sample.GetComponent<RectTransform>());
        float panelHalf = panel.rect.width * 0.5f;
        float panelLeft = -panelHalf + 12f;
        float panelRight = panelHalf - 12f;
        float formationRight = formation.anchoredPosition.x + formation.rect.width * 0.5f;
        float roomRight = panelRight - formationRight;
        float roomLeft = firstLeft.x - gap - panelLeft;
        if (roomRight < 0f)
            roomRight = 0f;
        if (roomLeft < 0f)
            roomLeft = 0f;
        float slotSize = cellSize;
        if (slotSize > roomLeft + roomRight - gap)
            slotSize = roomLeft + roomRight - gap;
        if (slotSize < 96f)
            slotSize = 96f;

        if (!PersonColumnShifted)
        {
            float shift = slotSize + gap - roomLeft;
            if (shift < 0f)
                shift = 0f;
            if (shift > roomRight)
                shift = roomRight;
            if (shift > 0.5f)
            {
                formation.anchoredPosition += new Vector2(shift, 0f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(formation);
            }
            PersonColumnShifted = true;
        }

        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            Button button = ButtonPeople[slot];
            Button cellButton = ButtonCells[1, slot];
            if (button == null || cellButton == null)
                continue;
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.SetParent(panel, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(slotSize, slotSize);
            Vector2 leftCenter = LeftCenterInPanel(panel, cellButton.GetComponent<RectTransform>());
            rect.anchoredPosition = new Vector2(leftCenter.x - gap, leftCenter.y);
            rect.SetAsLastSibling();
        }
        if (TextPartyLocked != null && TextPartyLocked.gameObject.activeSelf)
            PlacePartyLockedNote(true);
    }

    static Vector2 EdgeCenterInPanel(RectTransform panel, RectTransform target, bool top)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 edge = top ? (corners[1] + corners[2]) * 0.5f : (corners[0] + corners[3]) * 0.5f;
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Camera camera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            camera = canvas.worldCamera;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            panel,
            RectTransformUtility.WorldToScreenPoint(camera, edge),
            camera,
            out local);
        return local;
    }

    static Vector2 LeftCenterInPanel(RectTransform panel, RectTransform cell)
    {
        Vector3[] corners = new Vector3[4];
        cell.GetWorldCorners(corners);
        Vector3 leftCenter = (corners[0] + corners[1]) * 0.5f;
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Camera camera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            camera = canvas.worldCamera;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            panel,
            RectTransformUtility.WorldToScreenPoint(camera, leftCenter),
            camera,
            out local);
        return local;
    }

    public void ApplyAuthorLock()
    {
        bool open = ControllerProduction != null && ControllerProduction.IsBattleAuthorPlacementOpen();
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            Button button = ButtonPeople[slot];
            if (button != null)
                button.gameObject.SetActive(open);
        }
        if (open)
            PlacePersonSlots();
    }

    int RefreshPeople(bool isActiveSet)
    {
        int count = 0;
        bool open = ControllerProduction != null && ControllerProduction.IsBattleAuthorPlacementOpen();
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            Button button = ButtonPeople[slot];
            if (button == null)
                continue;
            button.gameObject.SetActive(open);
            if (!open)
                continue;
            button.interactable = !isActiveSet;
            uint personId = ControllerProduction.GetBattlePartyPerson(CurrentSetIndex, slot);
            PersonClass person = ControllerProduction.GetPerson((int)personId);
            if (person == null)
            {
                button.image.sprite = null;
                button.image.color = ColorCellEmpty;
                ControllerProduction.HidePersonPortrait(button);
                Text empty = button.GetComponentInChildren<Text>();
                if (empty != null)
                {
                    empty.text = "作者";
                    empty.color = Color.white;
                }
                continue;
            }
            count++;
            ControllerProduction.PaintPerson(button, person);
        }
        return count;
    }
}
