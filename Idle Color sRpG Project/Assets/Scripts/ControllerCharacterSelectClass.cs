
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class ControllerCharacterSelectClass : MonoBehaviour
{
    CharacterClass[] CharactersAll;
    Color[] ColorProductionPixel;// = new Color[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    uint[] CharactersIDHelpProductionR;// = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] CharactersIDHelpProductionG;// = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] CharactersIDHelpProductionB;// = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] CharactersIDProductionPixel;// = new uint[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    uint[] CharactersIDProductionCharacter;
    uint[] CharactersIDProducedCharacter;
    uint[] PersonIdHelpProductionR;
    uint[] PersonIdHelpProductionG;
    uint[] PersonIdHelpProductionB;
    uint[] PersonIdProductionPixel;
    uint[] PersonIdProductionCharacter;
    PersonClass[] People;
    PersonBalanceConfig PersonBalance;
    System.Func<int, bool> PersonSortieCheck;
    int SelectedPersonId;
    GameObject WorkerTabs;
    Button _characterTab;
    Button _personTab;
    Button _workerToggle;
    bool _showingCharacters = true;
    bool _sceneWorkerTabs;
    bool _workerTabsReady;
    Sprite _previewSprite;
    readonly List<Sprite> _listSprites = new List<Sprite>();
    GameObject _battleAssignNotice;
    CanvasGroup _battleAssignNoticeGroup;
    float _battleAssignNoticeLeft;
    const float BattleAssignNoticeSeconds = 2.2f;
    const float BattleAssignNoticeFadeSeconds = 0.4f;
    static readonly Color SelectStatInk = new Color(0.93f, 0.94f, 0.96f, 1f);
    bool _statLineHomeSaved;
    bool _paintStatsPlaced;
    StatLineHome _statLine1;
    StatLineHome _statLine2;
    StatLineHome _statLine3;
    Button _selectSource;
    GameObject _sortBar;
    GameObject _sortGenreList;
    GameObject _sortGenreDismiss;
    Button _sortGenreLeft;
    Button _sortGenreRight;
    Button _sortOrderLeft;
    Button _sortOrderRight;
    readonly Button[] _sortGenreChoices = new Button[15];
    static readonly int[] SortGenreKeys =
    {
        (int)CharacterSelectSortKey.Id,
        (int)CharacterSelectSortKey.Attribute,
        (int)CharacterSelectSortKey.Size,
        (int)CharacterSelectSortKey.Level,
        (int)CharacterSelectSortKey.Owned,
        (int)CharacterSelectSortKey.Fusion,
        (int)CharacterSelectSortKey.CreateR,
        (int)CharacterSelectSortKey.CreateG,
        (int)CharacterSelectSortKey.CreateB,
        (int)CharacterSelectSortKey.PixelPerSec,
        (int)CharacterSelectSortKey.Hp,
        (int)CharacterSelectSortKey.Atk,
        (int)CharacterSelectSortKey.Def,
        (int)CharacterSelectSortKey.Luk,
        (int)CharacterSelectSortKey.Spd
    };
    static readonly string[] SortGenreLabels =
    {
        "ID", "属性", "サイズ", "レベル", "所持", "合成数", "Create R", "Create G", "Create B", "Pixel/sec",
        "HP", "ATK", "DEF", "LUK", "SPD"
    };
    static readonly string[] SortGenreShortLabels =
    {
        "ID", "属性", "Lv", "R", "px/s",
        "HP", "ATK", "DEF", "LUK", "SPD",
        "G", "B", "サイズ", "所持", "合成"
    };



    //Button ButtonTmp;// = null;
    uint CharacterIDTmp = 0;

    [SerializeField] Image ImageSelectCharacter;
    [SerializeField] Text TextSelectCharacter1;
    [SerializeField] Text TextSelectCharacter2;
    [SerializeField] Text TextSelectCharacter3;

    // Start is called before the first frame update
    public void Initialize(ref CharacterClass[] argCharactersAll,
                           ref Color[] argColorProductionPixel,
                           ref uint[] argCharactersIDHelpProductionR, ref uint[] argCharactersIDHelpProductionG, ref uint[] argCharactersIDHelpProductionB,
                           ref uint[] argCharactersIDProductionPixel,
                           ref uint[] argCharactersIDProductionCharacter, ref uint[] argCharactersIDProducedCharacter,
                           ref uint[] argPersonIdHelpProductionR, ref uint[] argPersonIdHelpProductionG, ref uint[] argPersonIdHelpProductionB,
                           ref uint[] argPersonIdProductionPixel, ref uint[] argPersonIdProductionCharacter,
                           PersonClass[] people, PersonBalanceConfig personBalance)
    {
        CharactersAll = argCharactersAll;
        ColorProductionPixel = argColorProductionPixel;
        CharactersIDHelpProductionR = argCharactersIDHelpProductionR;
        CharactersIDHelpProductionG = argCharactersIDHelpProductionG;
        CharactersIDHelpProductionB = argCharactersIDHelpProductionB;
        CharactersIDProductionPixel = argCharactersIDProductionPixel;
        CharactersIDProductionCharacter = argCharactersIDProductionCharacter;
        CharactersIDProducedCharacter = argCharactersIDProducedCharacter;
        PersonIdHelpProductionR = argPersonIdHelpProductionR;
        PersonIdHelpProductionG = argPersonIdHelpProductionG;
        PersonIdHelpProductionB = argPersonIdHelpProductionB;
        PersonIdProductionPixel = argPersonIdProductionPixel;
        PersonIdProductionCharacter = argPersonIdProductionCharacter;
        People = people;
        PersonBalance = personBalance;
    }

    public void SetPersonSortieCheck(System.Func<int, bool> check)
    {
        PersonSortieCheck = check;
    }

    // Start is called before the first frame update
    void Start()
    {

    }
    // Update is called once per frame
    void Update()
    {
        TickBattleAssignNotice();
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //キャラクターセレクト

    //キャラクターセレクトのキャラクターボタンが押されたら
    public void SelectCharacterCharacter(uint argCharacterID, Button ButtonTmp)
    {
        if (IsLockedOutOfProduction(argCharacterID, ButtonTmp))
            return;
        SelectedPersonId = 0;
        if (ImportedCharacters.FindAny(CharactersAll, argCharacterID) == null)
            return;

        Debug.Log("SelectCharacterID : " + argCharacterID);
        ShowCharacterPreview(argCharacterID);
        CharacterIDTmp = argCharacterID;
        Button ButtonSelect = GameObject.Find("ButtonConfirmSelectLeft").GetComponent<Button>();
        ButtonSelect.interactable = true;
        ButtonSelect = GameObject.Find("ButtonConfirmSelectRight").GetComponent<Button>();
        ButtonSelect.interactable = true;

        //TODO:キャラクターステータスの表示
        if (ButtonTmp.name.Contains("RProductionHelpCharacter") ||
            ButtonTmp.name.Contains("GProductionHelpCharacter") ||
            ButtonTmp.name.Contains("BProductionHelpCharacter"))
        {
            //選択キャラクターのステータスを表示
            CharacterClass picked = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterID);
            ShowRgbCreates(picked);
        }
        else
        if (ButtonTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            int ColorProductionPixelIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);
            ShowCharacterPixelStats(ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterID), ColorProductionPixel[ColorProductionPixelIndex]);
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterColor"))
        {
            TextSelectCharacter1.text = "";
            TextSelectCharacter2.text = "";
            TextSelectCharacter3.text = "";
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProductionCharacter"))
        {
            CharacterClass painter = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterID);
            ShowPaintStats(painter == null ? 0 : painter.PixelsPerCycle(), ProducedStatRate(ButtonTmp, false, painter == null ? 0 : painter.ID, 0));
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            TextSelectCharacter1.text = "";
            TextSelectCharacter1.color = SelectStatInk;
            TextSelectCharacter2.text = "Pixels : " + ((ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterID)).Size * ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterID)).Size) - ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterID)).APixels);
            TextSelectCharacter2.color = SelectStatInk;
            TextSelectCharacter3.text = "";
            TextSelectCharacter3.color = SelectStatInk;
        }
        else
        if (ControllerBattlePartyClass.IsCellButton(ButtonTmp) || ShareStageBoard.IsCell(ButtonTmp))
        {
            ShowBattleStats(argCharacterID);
        }
        else
        if (ButtonTmp.name.Contains("ButtonHospitalNurseCard"))
        {
            CharacterClass nurse = ImportedCharacters.FindAny(CharactersAll, argCharacterID);
            ShowNurseStats(CharacterNurseMilliseconds(nurse));
        }

        ApplySelectCharacterChromeStyle();
    }

    public uint GetSelectedCharacterID()
    {
        return CharacterIDTmp;
    }

    public int GetSelectedPersonId()
    {
        return SelectedPersonId;
    }

    //バトル編成のマスから呼ばれたキャラクターセレクトパネルの表示
    public void ShowPanelSelectCharacterBattleParty(Button ButtonTmp, uint argCurrentCharacterID)
    {
        _selectSource = ButtonTmp;
        RestoreStatLineHome();
        HideWorkerTabs();
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ButtonConfirmSelectLeft") ||
                gameObject.name.Equals("ButtonConfirmSelectRight"))
            {
                gameObject.GetComponent<Button>().interactable = false;
            }
            else
            if (gameObject.name.Equals("ButtonRemoveLeft") ||
                gameObject.name.Equals("ButtonRemoveRight"))
            {
                gameObject.GetComponent<Button>().interactable = argCurrentCharacterID != 0;
            }
        }

        ShowBattleStats(argCurrentCharacterID);
        CharacterClass currentCharacter = ImportedCharacters.FindAny(CharactersAll, argCurrentCharacterID);
        if (currentCharacter != null && currentCharacter.ImageTexture2D != null)
            ShowCharacterPreview(argCurrentCharacterID);

        //編成に入っているだけでは Whereabouts は変わらない。最大所持数が 1 以上を候補にする
        FillSortedCharacterButtons(ButtonTmp, false, false);
        ApplySelectCharacterUiStyle();
        ShowSortBar();
    }

    public void ShowPanelSelectShareStage(Button ButtonTmp, uint argCurrentCharacterID)
    {
        _selectSource = ButtonTmp;
        ClearCharacterList();
        RestoreStatLineHome();
        HideWorkerTabs();
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("SelectCharacter");
        for (int i = 0; i < tagged.Length; i++)
        {
            if (tagged[i].name.Equals("ButtonConfirmSelectLeft") || tagged[i].name.Equals("ButtonConfirmSelectRight"))
                tagged[i].GetComponent<Button>().interactable = false;
            else if (tagged[i].name.Equals("ButtonRemoveLeft") || tagged[i].name.Equals("ButtonRemoveRight"))
                tagged[i].GetComponent<Button>().interactable = argCurrentCharacterID != 0;
        }
        ShowBattleStats(argCurrentCharacterID);
        CharacterClass currentCharacter = ImportedCharacters.Find(argCurrentCharacterID);
        if (currentCharacter != null && currentCharacter.ImageTexture2D != null)
            ShowCharacterPreview(argCurrentCharacterID);
        FillSortedCharacterButtons(ButtonTmp, false, true);
        ApplySelectCharacterUiStyle();
        ShowSortBar();
    }

    //バトル用ステータスの表示。0なら項目名だけ
    void ShowBattleStats(uint argCharacterID)
    {
        TextSelectCharacter1.color = SelectStatInk;
        TextSelectCharacter2.color = SelectStatInk;
        TextSelectCharacter3.color = SelectStatInk;

        if (argCharacterID == 0)
        {
            TextSelectCharacter1.supportRichText = true;
            TextSelectCharacter1.text = "LV :    HP : ";
            TextSelectCharacter2.text = "ATK : " + "   DEF : ";
            TextSelectCharacter3.text = "SPD : " + "   LUC : ";
            return;
        }

        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, argCharacterID);
        if (character == null || character.Stats == null || character.Stats[0] == null)
            return;
        StatisticsClass stats = character.Stats[0];
        string author = "なし";
        PersonClass authorPerson = PersonClass.Find(People, character.AuthorPersonId);
        if (authorPerson != null)
            author = authorPerson.Name;
        TextSelectCharacter1.supportRichText = true;
        TextSelectCharacter1.text = "LV : " + character.Level + "   HP : " + stats.HPMax + "   " + AttributeRichText(character.CharacterType);
        TextSelectCharacter2.text = "ATK : " + stats.ATK + "   DEF : " + stats.DEF;
        TextSelectCharacter3.text = "SPD : " + stats.SPD + "   LUC : " + stats.LUC + "   作者 " + author;
    }

    //キャラクターセレクトの決定ボタンが押されたら
    public void ConfirmSelectCharacter(Button ButtonTmp)
    {
        if (IsBattleProductionAssign(ButtonTmp) || IsLockedOutOfProduction(CharacterIDTmp, ButtonTmp))
            return;

        Sprite handed = _previewSprite;
        if (handed != null && CharacterIDTmp != 0 && ImageSelectCharacter != null && ImageSelectCharacter.sprite == handed)
        {
            _previewSprite = null;
            ControllerProduction.TakeButtonSprite(ButtonTmp, CharacterIDTmp, handed);
        }
        else
        {
            ControllerProduction.ReleaseButtonCharacterSprite(ButtonTmp);
            if (ImageSelectCharacter != null)
                ButtonTmp.image.sprite = ImageSelectCharacter.sprite;
        }
        ButtonTmp.image.color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
        ButtonTmp.GetComponentInChildren<Text>().text = "";

        //HelpRGBProductionキャラクターの管理
        if (ButtonTmp.name.Contains("RProductionHelpCharacter") ||
            ButtonTmp.name.Contains("GProductionHelpCharacter") ||
            ButtonTmp.name.Contains("BProductionHelpCharacter"))
        {
            if (ButtonTmp.name.StartsWith("ButtonRProductionHelpCharacter"))//TODO:リファクタリング
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseCharacterFromOtherProduction(CharacterIDTmp, ButtonTmp);
                //前に設定されていたキャラの居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDHelpProductionR[HelpProductionIndex])).Whereabouts = Place.None;
                CharactersIDHelpProductionR[HelpProductionIndex] = CharacterIDTmp;

                //居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharacterIDTmp)).Whereabouts = Place.CreateR;
            }
            else
            if (ButtonTmp.name.StartsWith("ButtonGProductionHelpCharacter"))
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseCharacterFromOtherProduction(CharacterIDTmp, ButtonTmp);
                //前に設定されていたキャラの居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDHelpProductionG[HelpProductionIndex])).Whereabouts = Place.None;
                CharactersIDHelpProductionG[HelpProductionIndex] = CharacterIDTmp;

                //居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharacterIDTmp)).Whereabouts = Place.CreateG;
            }
            else
            if (ButtonTmp.name.StartsWith("ButtonBProductionHelpCharacter"))
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseCharacterFromOtherProduction(CharacterIDTmp, ButtonTmp);
                //前に設定されていたキャラの居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDHelpProductionB[HelpProductionIndex])).Whereabouts = Place.None;
                CharactersIDHelpProductionB[HelpProductionIndex] = CharacterIDTmp;

                //居場所変更
                ImportedCharacters.FindAny(CharactersAll, (uint)(CharacterIDTmp)).Whereabouts = Place.CreateB;
            }
        }
        else
        //Pixel生産のキャラクターの管理
        if(ButtonTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            int ProductionPixelIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            ReleaseCharacterFromOtherProduction(CharacterIDTmp, ButtonTmp);
            //前に設定されていたキャラの居場所変更
            ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProductionPixel[ProductionPixelIndex])).Whereabouts = Place.None;


            CharactersIDProductionPixel[ProductionPixelIndex] = CharacterIDTmp;

            //居場所変更
            ImportedCharacters.FindAny(CharactersAll, (uint)(CharacterIDTmp)).Whereabouts = Place.CreatePixel;
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProductionCharacter"))
        {
            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            ReleaseCharacterFromOtherProduction(CharacterIDTmp, ButtonTmp);
            //前に設定されていたキャラの居場所変更
            ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProductionCharacter[ProductionCharacterIndex])).Whereabouts = Place.None;

            CharactersIDProductionCharacter[ProductionCharacterIndex] = CharacterIDTmp;

            //居場所変更
            ImportedCharacters.FindAny(CharactersAll, (uint)(CharacterIDTmp)).Whereabouts = Place.CreateCharacter;
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            CharactersIDProducedCharacter[ProductionCharacterIndex] = CharacterIDTmp;
        }

        if (CharacterIDTmp != 0 && IsCatalogNoticeAssignment(ButtonTmp))
        {
            ControllerProduction production = GetComponent<ControllerProduction>();
            if (production != null)
                production.ClearCatalogNew(CharacterIDTmp);
        }

        NotShowPanelSelectCharacter();
    }

    static bool IsCatalogNoticeAssignment(Button button)
    {
        if (button == null)
            return false;
        string name = button.name;
        return name.Contains("ProductionHelpCharacter")
            || name.Contains("ButtonPixelProductionCharacter")
            || name.Contains("ButtonCharacterProductionCharacter")
            || name.Contains("ButtonCharacterProducedCharacter");
    }

    void ReleaseWorker(uint characterId)
    {
        if (characterId == 0)
            return;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, characterId);
        if (character != null)
            character.Whereabouts = Place.None;
    }

    //キャラクターセレクトの外すボタンが押されたら
    public void RemoveCharacterSelect(Button ButtonTmp)
    {
        ControllerProduction.ReleaseButtonCharacterSprite(ButtonTmp);
        ControllerProduction.HidePersonPortrait(ButtonTmp);
        ButtonTmp.image.sprite = null;
        ButtonTmp.GetComponentInChildren<Text>().text = "+";

        //HelpProductionキャラクターの管理
        if (ButtonTmp.name.Contains("RProductionHelpCharacter") ||
            ButtonTmp.name.Contains("GProductionHelpCharacter") ||
            ButtonTmp.name.Contains("BProductionHelpCharacter"))
        {

            if (ButtonTmp.name.StartsWith("ButtonRProductionHelpCharacter"))//TODO:リファクタリング
            {
                ButtonTmp.image.color = new Color(50 / 255f, 0.0f, 0.0f, 1.0f);

                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseWorker(CharactersIDHelpProductionR[HelpProductionIndex]);
                CharactersIDHelpProductionR[HelpProductionIndex] = 0;
            }
            else
            if (ButtonTmp.name.StartsWith("ButtonGProductionHelpCharacter"))
            {
                ButtonTmp.image.color = new Color(0.0f, 50 / 255f, 0.0f, 1.0f);

                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseWorker(CharactersIDHelpProductionG[HelpProductionIndex]);
                CharactersIDHelpProductionG[HelpProductionIndex] = 0;
            }
            else
            if (ButtonTmp.name.StartsWith("ButtonBProductionHelpCharacter"))
            {
                ButtonTmp.image.color = new Color(0.0f, 0.0f, 50 / 255f, 1.0f);

                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                ReleaseWorker(CharactersIDHelpProductionB[HelpProductionIndex]);
                CharactersIDHelpProductionB[HelpProductionIndex] = 0;
            }
        }
        else
        //Pixel生産のキャラクターの管理
        if (ButtonTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            int ProductionPixelIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            ReleaseWorker(CharactersIDProductionPixel[ProductionPixelIndex]);
            CharactersIDProductionPixel[ProductionPixelIndex] = 0;

        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProductionCharacter"))
        {
            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            ReleaseWorker(CharactersIDProductionCharacter[ProductionCharacterIndex]);
            CharactersIDProductionCharacter[ProductionCharacterIndex] = 0;
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            CharactersIDProducedCharacter[ProductionCharacterIndex] = 0;
        }

        NotShowPanelSelectCharacter();
    }

    //キャラクターセレクトパネルの表示
    public void ShowPanelSelectCharacter(Button ButtonTmp)
    {
        _selectSource = ButtonTmp;
        RestoreStatLineHome();
        //選択ボタンと外すボタンのenable設定
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ButtonConfirmSelectLeft") ||
                gameObject.name.Equals("ButtonConfirmSelectRight") ||
                gameObject.name.Equals("ButtonRemoveLeft") ||
                gameObject.name.Equals("ButtonRemoveRight"))
            {
                gameObject.GetComponent<Button>().interactable = false;
            }
        }

        //選択キャラクターの画像とステータスの表示と外すボタンのenable設定
        if (ButtonTmp.name.Contains("RProductionHelpCharacter") ||
            ButtonTmp.name.Contains("GProductionHelpCharacter") ||
            ButtonTmp.name.Contains("BProductionHelpCharacter"))
        {
            //選択キャラクターのステータスの初期表示
            TextSelectCharacter1.text = "CreateR : ";
            TextSelectCharacter1.color = new Color(1.0f, 0.0f, 0.0f, 1.0f);
            TextSelectCharacter2.text = "CreateG : ";
            TextSelectCharacter2.color = new Color(0.0f, 1.0f, 0.0f, 1.0f);
            TextSelectCharacter3.text = "CreateB : ";
            TextSelectCharacter3.color = new Color(0.0f, 0.0f, 1.0f, 1.0f);

            if (ButtonTmp.name.StartsWith("ButtonRProductionHelpCharacter"))//TODO:リファクタリング
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                if (CharactersIDHelpProductionR[HelpProductionIndex] != 0)
                {
                    ShowCharacterPreview(CharactersIDHelpProductionR[HelpProductionIndex]);
                    ShowRgbCreates(ImportedCharacters.FindAny(CharactersAll, (uint)CharactersIDHelpProductionR[HelpProductionIndex]));

                    //外すボタンのenable設定
                    foreach (GameObject gameObject in tag1_Objects)
                    {
                        if (gameObject.name.Equals("ButtonRemoveLeft") ||
                            gameObject.name.Equals("ButtonRemoveRight"))
                        {
                            gameObject.GetComponent<Button>().interactable = true;
                        }
                    }
                }

            }
            else
            if (ButtonTmp.name.StartsWith("ButtonGProductionHelpCharacter"))
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                if (CharactersIDHelpProductionG[HelpProductionIndex] != 0)
                {
                    ShowCharacterPreview(CharactersIDHelpProductionG[HelpProductionIndex]);
                    ShowRgbCreates(ImportedCharacters.FindAny(CharactersAll, (uint)CharactersIDHelpProductionG[HelpProductionIndex]));

                    //外すボタンのenable設定
                    foreach (GameObject gameObject in tag1_Objects)
                    {
                        if (gameObject.name.Equals("ButtonRemoveLeft") ||
                            gameObject.name.Equals("ButtonRemoveRight"))
                        {
                            gameObject.GetComponent<Button>().interactable = true;
                        }
                    }
                }

            }
            else
            if (ButtonTmp.name.StartsWith("ButtonBProductionHelpCharacter"))
            {
                int HelpProductionIndex = int.Parse(ButtonTmp.name.Substring(ButtonTmp.name.Length - 1, 1));

                if (CharactersIDHelpProductionB[HelpProductionIndex] != 0)
                {
                    ShowCharacterPreview(CharactersIDHelpProductionB[HelpProductionIndex]);
                    ShowRgbCreates(ImportedCharacters.FindAny(CharactersAll, (uint)CharactersIDHelpProductionB[HelpProductionIndex]));

                    //外すボタンのenable設定
                    foreach (GameObject gameObject in tag1_Objects)
                    {
                        if (gameObject.name.Equals("ButtonRemoveLeft") ||
                            gameObject.name.Equals("ButtonRemoveRight"))
                        {
                            gameObject.GetComponent<Button>().interactable = true;
                        }
                    }
                }

            }
        }
        else
        if (ButtonTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            //選択キャラクターのステータスの初期表示
            TextSelectCharacter1.text = "      SPD       : ";
            TextSelectCharacter1.color = SelectStatInk;
            TextSelectCharacter2.text = "CreatePixel : ";
            TextSelectCharacter2.color = SelectStatInk;
            TextSelectCharacter3.text = "  Pixel/sec   : ";
            TextSelectCharacter3.color = SelectStatInk;

            int ProductionPixelIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);

            if (CharactersIDProductionPixel[ProductionPixelIndex] != 0)
            {
                ShowCharacterPreview(CharactersIDProductionPixel[ProductionPixelIndex]);
                ShowCharacterPixelStats(ImportedCharacters.FindAny(CharactersAll, (uint)CharactersIDProductionPixel[ProductionPixelIndex]), ColorProductionPixel[ProductionPixelIndex]);

                //外すボタンのenable設定
                foreach (GameObject gameObject in tag1_Objects)
                {
                    if (gameObject.name.Equals("ButtonRemoveLeft") ||
                        gameObject.name.Equals("ButtonRemoveRight"))
                    {
                        gameObject.GetComponent<Button>().interactable = true;
                    }
                }
            }

        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterColor"))
        {
            TextSelectCharacter1.text = "";
            TextSelectCharacter2.text = "";
            TextSelectCharacter3.text = "";
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProductionCharacter"))
        {
            TextSelectCharacter1.text = "";
            TextSelectCharacter1.color = SelectStatInk;
            TextSelectCharacter2.text = "Pixel/sec : ";
            TextSelectCharacter2.color = SelectStatInk;
            TextSelectCharacter3.text = "";
            TextSelectCharacter3.color = SelectStatInk;

            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);
            if (CharactersIDProductionCharacter[ProductionCharacterIndex] != 0)
            {
                ShowCharacterPreview(CharactersIDProductionCharacter[ProductionCharacterIndex]);
                CharacterClass painter = ImportedCharacters.FindAny(CharactersAll, (uint)CharactersIDProductionCharacter[ProductionCharacterIndex]);
                ShowPaintStats(painter == null ? 0 : painter.PixelsPerCycle(), ProducedStatRate(ButtonTmp, false, painter == null ? 0 : painter.ID, 0));

                //外すボタンのenable設定
                foreach (GameObject gameObject in tag1_Objects)
                {
                    if (gameObject.name.Equals("ButtonRemoveLeft") ||
                        gameObject.name.Equals("ButtonRemoveRight"))
                    {
                        gameObject.GetComponent<Button>().interactable = true;
                    }
                }
            }
        }
        else
        if (ButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            TextSelectCharacter1.text = "";
            TextSelectCharacter1.color = SelectStatInk;
            TextSelectCharacter2.text = "Pixels : ";
            TextSelectCharacter2.color = SelectStatInk;
            TextSelectCharacter3.text = "";
            TextSelectCharacter3.color = SelectStatInk;

            int ProductionCharacterIndex = ControllerProduction.ProductionSlotIndex(ButtonTmp.name);
            if (CharactersIDProducedCharacter[ProductionCharacterIndex] != 0)
            {
                //選択キャラクターの画像を表示
                ShowCharacterPreview(CharactersIDProducedCharacter[ProductionCharacterIndex]);

                TextSelectCharacter2.text = "Pixels : " + ((ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[ProductionCharacterIndex])).Size * ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[ProductionCharacterIndex])).Size) - ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[ProductionCharacterIndex])).APixels);

                //外すボタンのenable設定
                foreach (GameObject gameObject in tag1_Objects)
                {
                    if (gameObject.name.Equals("ButtonRemoveLeft") ||
                        gameObject.name.Equals("ButtonRemoveRight"))
                    {
                        gameObject.GetComponent<Button>().interactable = true;
                    }
                }
            }
        }
        else
        if (ButtonTmp.name.Contains("ButtonHospitalNurseCard"))
        {
            TextSelectCharacter1.text = "";
            TextSelectCharacter1.color = SelectStatInk;
            TextSelectCharacter2.text = "1px : ";
            TextSelectCharacter2.color = SelectStatInk;
            TextSelectCharacter3.text = "";
            TextSelectCharacter3.color = SelectStatInk;
            int card = ControllerProduction.HospitalNurseCardIndex(ButtonTmp.name);
            ControllerProduction production = GetComponent<ControllerProduction>();
            HospitalState hospital = production == null ? null : production.GetHospital();
            uint nurseId = hospital != null && card >= 1 ? hospital.NurseOnBed(card * 2 - 1) : 0;
            uint personId = hospital != null && card >= 1 ? hospital.PersonOnBed(card * 2 - 1) : 0;
            if (nurseId != 0)
            {
                ShowCharacterPreview(nurseId);
                CharacterClass nurse = ImportedCharacters.FindAny(CharactersAll, nurseId);
                ShowNurseStats(CharacterNurseMilliseconds(nurse));
                SetRemoveEnabled(true);
            }
            else if (personId != 0)
                ShowAssignedPerson((int)personId, ButtonTmp);
        }

        //キャラクターボタン生成
        if (ButtonTmp.name.Contains("RProductionHelpCharacter") ||
        ButtonTmp.name.Contains("GProductionHelpCharacter") ||
        ButtonTmp.name.Contains("BProductionHelpCharacter") ||
        ButtonTmp.name.Contains("ButtonPixelProductionCharacter") ||
        ButtonTmp.name.Contains("ButtonCharacterProductionCharacter") ||
        ButtonTmp.name.Contains("ButtonHospitalNurseCard") ||
        ButtonTmp.name.Contains("ButtonCharacterColor") ||
        ButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            FillSortedCharacterButtons(ButtonTmp, true, false);
        }

        SelectedPersonId = 0;
        if (IsProductionAssignmentButton(ButtonTmp))
        {
            EnsureWorkerTabs(ButtonTmp);
            int assigned = AssignedPerson(ButtonTmp);
            if (assigned != 0)
                ShowAssignedPerson(assigned, ButtonTmp);
        }
        else
            HideWorkerTabs();

        ApplySelectCharacterUiStyle();
        if (_showingCharacters || !IsProductionAssignmentButton(ButtonTmp))
            ShowSortBar();
        else
            HideSortBar();
    }

    bool CanListBuiltIn(int index)
    {
        if (index < 1 || index > Constants.CHARACTERS_ALL_NUM)
            return false;
        if (!CharacterRoster.Contains((uint)index))
            return false;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, (uint)index);
        return character != null && character.ID == (uint)index && character.OwnedNumMax != 0
            && !string.IsNullOrWhiteSpace(character.ImagePath);
    }

    void AddImportedCharacterButtons(Button source, bool warnIfUsedInOtherProduction)
    {
        ImportedCharacters.ForEach(character =>
        {
            if (character == null || character.OwnedNumMax == 0)
                return;
            CreateCharacterButton((int)character.ID, source, warnIfUsedInOtherProduction);
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character == null || character.OwnedNumMax == 0)
                return;
            CreateCharacterButton((int)character.ID, source, warnIfUsedInOtherProduction);
        });
    }
    //キャラクターボタンの作成
    private void CreateCharacterButton(int argCharacterIndex, Button argButtonTmp, bool warnIfUsedInOtherProduction)
    {
        CharacterClass buttonCharacter = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
        if (buttonCharacter == null)
            return;
        Debug.Log("CreateCharacterButton argCharacterIndex = " + argCharacterIndex + " \n Path = " + buttonCharacter.ImagePath);

        GameObject gameObjectCharacterList = null;
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ContentCharacterList"))
            {
                gameObjectCharacterList = gameObject;
            }
        }

        //プレハブのインスタンス化
        GameObject GameObjectCharacterButton = Instantiate((GameObject)Resources.Load("PrefabButtonCharacterImage"), gameObjectCharacterList.transform) as GameObject;

        //spriteの指定
        //GameObjectCharacterButton.GetComponentInChildren<Image>().sprite = Sprite.Create(ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).ImageTexture2D, new UnityEngine.Rect(0, 0, ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size, ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size), new Vector2(0.5f, 0.5f));
        // --- 修正案：画像パスの安全チェック ---
        Sprite characterSprite = null;
        bool createdSprite = false;

        // パスがちゃんと入っているかチェック
        if (!string.IsNullOrWhiteSpace(ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).ImagePath))
        {
            // パスがあるときだけ画像を読み込む
            Texture2D tex = ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).ImageTexture2D;
            if (tex != null)
            {
                characterSprite = Sprite.Create(tex, new UnityEngine.Rect(0, 0, ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size, ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size), new Vector2(0.5f, 0.5f));
                ControllerProduction.MarkRuntime(characterSprite);
                createdSprite = true;
            }
        }

        // もし画像が読み込めなかった（パスが空、またはファイルがなかった）場合の予備
        if (characterSprite == null)
        {
            // 代わりの「NO IMAGE」的な仮スプライトを入れる（または Resources から読み込むなど）
            characterSprite = Resources.Load<Sprite>("NoImageSprite"); 
            Debug.LogWarning($"{argCharacterIndex}番目のキャラの画像パスが空のため、スプライトを生成できませんでした。");
        }

        // 確定したスプライトをセットする。Sliced のままだとドット絵が潰れて消える。
        Image portrait = GameObjectCharacterButton.GetComponent<Image>();
        if (portrait == null)
            portrait = GameObjectCharacterButton.GetComponentInChildren<Image>();
        if (portrait != null)
        {
            portrait.sprite = characterSprite;
            portrait.type = Image.Type.Simple;
            portrait.preserveAspect = true;
            portrait.enabled = true;
            portrait.color = new Color(1f, 1f, 1f, 0f);
        }
        EnsureSelectListPortrait(GameObjectCharacterButton, characterSprite);
        if (createdSprite)
            _listSprites.Add(characterSprite);




        //textの指定
        if (argButtonTmp.name.Contains("RProductionHelpCharacter") ||
            argButtonTmp.name.Contains("GProductionHelpCharacter") ||
            argButtonTmp.name.Contains("BProductionHelpCharacter"))
        {
            CharacterClass shown = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            Text amount = SelectCaption(GameObjectCharacterButton);
            if (argButtonTmp.name.StartsWith("ButtonRProductionHelpCharacter"))
                ShowRgbAmount(amount, shown != null ? shown.Stats[0].RCreates : 0, new Color(1.0f, 0.0f, 0.0f, 1.0f));
            else
            if (argButtonTmp.name.StartsWith("ButtonGProductionHelpCharacter"))
                ShowRgbAmount(amount, shown != null ? shown.Stats[0].GCreates : 0, new Color(0.0f, 1.0f, 0.0f, 1.0f));
            else
            if (argButtonTmp.name.StartsWith("ButtonBProductionHelpCharacter"))
                ShowRgbAmount(amount, shown != null ? shown.Stats[0].BCreates : 0, new Color(0.0f, 0.0f, 1.0f, 1.0f));
        }
        else
        if (argButtonTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            int ColorProductionPixelIndex = ControllerProduction.ProductionSlotIndex(argButtonTmp.name);
            Color pixelColor = ColorProductionPixel[ColorProductionPixelIndex];
            CharacterClass shown = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            long perSecond = 0;
            if (shown != null)
            {
                perSecond = (long)GetCreatePixelTime(pixelColor, (uint)argCharacterIndex)
                    * StillBonus.AddPixel(shown.GetCreatePixels((ushort)CharacterClass.ColorByte(pixelColor.r), (ushort)CharacterClass.ColorByte(pixelColor.g), (ushort)CharacterClass.ColorByte(pixelColor.b)));
            }
            if (perSecond < 0)
                perSecond = 0;
            ShowRgbAmount(SelectCaption(GameObjectCharacterButton), (ulong)perSecond, Color.white);
        }
        else
        if (argButtonTmp.name.Contains("ButtonCharacterColor"))
        {
            Text colorLabel = SelectCaption(GameObjectCharacterButton);
            if (colorLabel != null)
            {
                colorLabel.text = ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Name;
                colorLabel.color = Color.white;
            }
        }
        else
        if (argButtonTmp.name.Contains("ButtonCharacterProductionCharacter"))
        {
            CharacterClass shown = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            ulong pixels = shown == null ? 0 : shown.PixelsPerCycle();
            string rate = ProducedStatNumber(argButtonTmp, false, shown == null ? 0 : shown.ID, 0);
            ShowRateCaption(SelectCaption(GameObjectCharacterButton), UiNumber.Format(pixels), rate);
        }
        else
        if (argButtonTmp.name.Contains("ButtonHospitalNurseCard"))
        {
            CharacterClass shown = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            ShowListCaption(SelectCaption(GameObjectCharacterButton), NurseSecondsText(CharacterNurseMilliseconds(shown)), Color.white);
        }
        else
        if (argButtonTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            Text pixelLabel = SelectCaption(GameObjectCharacterButton);
            if (pixelLabel != null)
            {
                pixelLabel.text = "Pixels : " + ((ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size * ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).Size) - ImportedCharacters.FindAny(CharactersAll, (uint)(argCharacterIndex)).APixels);
                pixelLabel.color = Color.white;
            }
        }
        else
        if (ControllerBattlePartyClass.IsCellButton(argButtonTmp))
        {
            CharacterClass listed = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            string listedLevel = listed == null ? "1" : listed.Level.ToString();
            string listedHp = listed == null || listed.Stats == null || listed.Stats[0] == null ? "0" : listed.Stats[0].HPMax.ToString();
            string listedAtk = listed == null || listed.Stats == null || listed.Stats[0] == null ? "0" : listed.Stats[0].ATK.ToString();
            Text battleLabel = SelectCaption(GameObjectCharacterButton);
            if (battleLabel != null)
            {
                battleLabel.text = "LV " + listedLevel + "  HP " + listedHp + " / ATK " + listedAtk;
                battleLabel.color = Color.white;
            }
        }

        if (ShareStageBoard.IsCell(argButtonTmp))
        {
            Text shareLabel = SelectCaption(GameObjectCharacterButton);
            if (shareLabel != null)
            {
                shareLabel.text = buttonCharacter.Name;
                shareLabel.color = Color.white;
            }
            uint shareId = (uint)argCharacterIndex;
            Button shareButton = GameObjectCharacterButton.GetComponent<Button>();
            shareButton.onClick.AddListener(() => SelectCharacterCharacter(shareId, argButtonTmp));
            GameAudio.BindUi(shareButton);
            ApplyAttributeAura(SelectPortraitHost(GameObjectCharacterButton), buttonCharacter);
            AppendSortCaption(GameObjectCharacterButton, buttonCharacter, argButtonTmp);
            FitSelectCaption(GameObjectCharacterButton);
            return;
        }

        bool plainPortrait = argButtonTmp.name.Contains("ButtonCharacterProducedCharacter")
            || argButtonTmp.name.Contains("ButtonCharacterColor");
        // バトル編成の候補一覧には、生産・出撃の透かしアイコンを載せない。
        bool battlePartyPick = ControllerBattlePartyClass.IsCellButton(argButtonTmp);

        // 看病の入れ違いは押せなくする。グレーにはしない。出撃中は押して見られるようにする
        if (!plainPortrait && (IsLockedOutOfProduction((uint)argCharacterIndex, argButtonTmp)
            || (battlePartyPick && GetComponent<ControllerProduction>() != null && GetComponent<ControllerProduction>().IsHospitalNurse((uint)argCharacterIndex))))
        {
            Button lockedButton = GameObjectCharacterButton.GetComponent<Button>();
            if (lockedButton != null)
                lockedButton.interactable = false;
            if (!battlePartyPick)
                AddPlaceIcon(GameObjectCharacterButton, Place.Hospital);
            CatalogNewMark.Apply(SelectPortraitHost(GameObjectCharacterButton), buttonCharacter);
            ApplyAttributeAura(SelectPortraitHost(GameObjectCharacterButton), buttonCharacter);
            if (!battlePartyPick && buttonCharacter.Whereabouts == Place.Battle)
                AddPlaceIcon(GameObjectCharacterButton, Place.Battle);
            AppendSortCaption(GameObjectCharacterButton, buttonCharacter, argButtonTmp);
            FitSelectCaption(GameObjectCharacterButton);
            RaiseNewMark(GameObjectCharacterButton);
            return;
        }

        Place assignment = Place.None;
        if (warnIfUsedInOtherProduction && IsUsedInOtherProduction((uint)argCharacterIndex, argButtonTmp))
        {
            CharacterClass busy = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            assignment = busy != null ? busy.Whereabouts : Place.None;
        }
        else if (warnIfUsedInOtherProduction && IsNurseOnAnotherCard((uint)argCharacterIndex, argButtonTmp))
            assignment = Place.Hospital;
        else if (warnIfUsedInOtherProduction && IsCurrentAssignment((uint)argCharacterIndex, argButtonTmp))
        {
            CharacterClass current = ImportedCharacters.FindAny(CharactersAll, (uint)argCharacterIndex);
            if (current != null && IsProductionPlace(current.Whereabouts))
                assignment = current.Whereabouts;
        }
        ControllerProduction dutyHost = GetComponent<ControllerProduction>();
        bool hospitalDuty = dutyHost != null && dutyHost.IsHospitalNurse((uint)argCharacterIndex);
        bool battleDuty = buttonCharacter.Whereabouts == Place.Battle;
        if (battleDuty)
            GrayOutBattlePortrait(GameObjectCharacterButton);
        if (!plainPortrait && !battlePartyPick && assignment == Place.None && hospitalDuty)
            assignment = Place.Hospital;
        if (!plainPortrait && !battlePartyPick && assignment == Place.None && battleDuty)
            assignment = Place.Battle;

        //クリックイベントを追加
        uint CharacterID = (uint)(argCharacterIndex);//匿名メソッドの外部変数のキャプチャの関係で、別の変数に代入
        Button characterButton = GameObjectCharacterButton.GetComponent<Button>();
        characterButton.onClick.AddListener(() => SelectCharacterCharacter(CharacterID, argButtonTmp));
        GameAudio.BindUi(characterButton);
        CatalogNewMark.Apply(SelectPortraitHost(GameObjectCharacterButton), buttonCharacter);
        ApplyAttributeAura(SelectPortraitHost(GameObjectCharacterButton), buttonCharacter);
        SetIdleAuraPulse(SelectPortraitHost(GameObjectCharacterButton), !hospitalDuty && !battleDuty && buttonCharacter.Whereabouts == Place.None);
        if (!plainPortrait && !battlePartyPick && assignment != Place.None)
            AddAssignmentMark(GameObjectCharacterButton, CharacterID, assignment, true);
        AppendSortCaption(GameObjectCharacterButton, buttonCharacter, argButtonTmp);
        FitSelectCaption(GameObjectCharacterButton);
        if (battleDuty)
            GrayOutBattleCaption(GameObjectCharacterButton);
    }

    static void FitSelectCaption(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        Text label = SelectCaption(buttonObject);
        if (label == null)
            return;
        RectTransform host = buttonObject.transform as RectTransform;
        float width = host != null ? host.rect.width : 0f;
        if (width < 20f && host != null && host.parent != null)
        {
            GridLayoutGroup grid = host.parent.GetComponent<GridLayoutGroup>();
            if (grid != null)
                width = grid.cellSize.x;
        }
        if (width < 20f)
            return;
        const float inset = 6f;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, SelectCaptionAnchor());
        labelRect.offsetMin = new Vector2(inset, 2f);
        labelRect.offsetMax = new Vector2(-inset, -2f);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.fontSize = 42;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 13;
        label.resizeTextMaxSize = 47;
        if (label.text == null || label.text.IndexOf('\n') < 0)
            label.alignment = TextAnchor.MiddleCenter;
        else
            label.alignment = TextAnchor.LowerCenter;
    }

    const float SelectCaptionBand = 0.56f;

    static float SelectCaptionAnchor()
    {
        return SelectCaptionBand / (1f + SelectCaptionBand);
    }

    // 一覧の数字はプレハブの Text。New や生産マークの文字は拾わない。
    static Text SelectCaption(GameObject buttonObject)
    {
        if (buttonObject == null)
            return null;
        Transform named = buttonObject.transform.Find("Text");
        if (named != null)
        {
            Text namedText = named.GetComponent<Text>();
            if (namedText != null)
                return namedText;
        }
        Text[] labels = buttonObject.GetComponentsInChildren<Text>(true);
        Text fallback = null;
        for (int i = 0; i < labels.Length; i++)
        {
            Text label = labels[i];
            if (label == null)
                continue;
            if (label.gameObject.name == "Text")
                return label;
            if (fallback == null && label.gameObject.name != "CatalogNewMark" && label.gameObject.name != "ProductionWarning")
                fallback = label;
        }
        return fallback;
    }

    static Transform SelectPortraitHost(GameObject buttonObject)
    {
        if (buttonObject == null)
            return null;
        Transform portrait = buttonObject.transform.Find("SelectListPortrait");
        if (portrait != null)
            return portrait;
        Transform person = buttonObject.transform.Find("PersonPortrait");
        return person != null ? person : buttonObject.transform;
    }

    static void EnsureSelectListPortrait(GameObject buttonObject, Sprite sprite)
    {
        if (buttonObject == null)
            return;
        Transform existing = buttonObject.transform.Find("SelectListPortrait");
        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("SelectListPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(buttonObject.transform, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            existing = obj.transform;
        }
        else
            image = existing.GetComponent<Image>();
        if (image == null)
            return;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0f, SelectCaptionAnchor());
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;
        image.enabled = true;
        existing.SetAsFirstSibling();
    }

    static void EnsureSelectPersonPortrait(Button button, PersonClass person)
    {
        if (button == null || person == null)
            return;
        Transform existing = button.transform.Find("PersonPortrait");
        Image portraitImage = existing != null ? existing.GetComponent<Image>() : null;
        Sprite sprite = portraitImage != null ? portraitImage.sprite : null;
        if (sprite == null && button.image != null)
            sprite = button.image.sprite;
        if (sprite == null)
            return;
        if (existing == null)
        {
            GameObject obj = new GameObject("PersonPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button.transform, false);
            existing = obj.transform;
            portraitImage = obj.GetComponent<Image>();
            portraitImage.raycastTarget = false;
        }
        if (portraitImage == null)
            return;
        portraitImage.sprite = sprite;
        portraitImage.type = Image.Type.Simple;
        portraitImage.preserveAspect = true;
        portraitImage.color = Color.white;
        portraitImage.gameObject.SetActive(true);
        existing.SetAsFirstSibling();
        ControllerProduction.ApplyPersonAttributeFrame(existing, person);
        if (button.image != null)
        {
            button.image.sprite = null;
            button.image.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    static void LayoutSelectPersonPortrait(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        Transform person = buttonObject.transform.Find("PersonPortrait");
        if (person == null)
            return;
        RectTransform rect = person as RectTransform;
        Image image = person.GetComponent<Image>();
        if (rect == null || image == null)
            return;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        image.preserveAspect = true;
        AspectRatioFitter fitter = person.GetComponent<AspectRatioFitter>();
        if (fitter == null)
            fitter = person.gameObject.AddComponent<AspectRatioFitter>();
        fitter.enabled = true;
        fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        fitter.aspectRatio = 1f;
    }

    static void ApplyAttributeAura(Transform host, CharacterClass character)
    {
        if (host == null || character == null)
            return;
        ControllerProduction.EnsureOwnedAttributeGlow(host, character);
    }

    static readonly Dictionary<int, string> OwnedAssignmentKeys = new Dictionary<int, string>();

    // キャラ作成の上の所持一覧。生産アイコンと、作っている対象を乗せる。
    public void PaintOwnedListAssignment(GameObject buttonObject, uint characterId, Place place)
    {
        if (buttonObject == null)
            return;
        string key = OwnedAssignmentKey(characterId, place);
        int id = buttonObject.GetInstanceID();
        string previous;
        bool same = OwnedAssignmentKeys.TryGetValue(id, out previous) && previous == key;
        bool marked = buttonObject.transform.Find("ProductionWarning") != null
            || buttonObject.transform.Find("ProducedCharacterFace") != null;
        if (same && (place == Place.None || marked))
            return;
        ReleaseOwnedAssignmentMarks(buttonObject);
        OwnedAssignmentKeys[id] = key;
        if (place == Place.None)
            return;
        AddAssignmentMark(buttonObject, characterId, place, false);
    }

    public static void ReleaseOwnedAssignment(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        OwnedAssignmentKeys.Remove(buttonObject.GetInstanceID());
        ReleaseOwnedAssignmentMarks(buttonObject);
    }

    string OwnedAssignmentKey(uint characterId, Place place)
    {
        if (place == Place.CreateCharacter)
            return "c:" + ProducedCharacterOf(characterId);
        if (place == Place.CreatePixel)
        {
            Color color = PixelColorOf(characterId);
            return "p:" + Mathf.RoundToInt(color.r * 255f) + "," + Mathf.RoundToInt(color.g * 255f) + "," + Mathf.RoundToInt(color.b * 255f);
        }
        return "w:" + (int)place;
    }

    static void ReleaseOwnedAssignmentMarks(GameObject buttonObject)
    {
        Transform root = buttonObject.transform;
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (child.name != "ProductionWarning" && child.name != "ProducedCharacterFace")
                continue;
            if (child.name == "ProducedCharacterFace")
            {
                Image face = child.GetComponent<Image>();
                if (face != null && face.sprite != null)
                {
                    Sprite sprite = face.sprite;
                    face.sprite = null;
                    ControllerProduction.DestroyRuntime(sprite);
                }
            }
            Destroy(child.gameObject);
        }
    }

    // 生産に入っている顔へ、何を作っているかを乗せる。
    // 手前から、文字かチップ、生産アイコン、キャラの絵。
    void AddAssignmentMark(GameObject buttonObject, uint characterId, Place place, bool trackSprites)
    {
        if (IsProductionPlace(place) || place == Place.Battle || place == Place.Hospital)
            AddPlaceIcon(buttonObject, place);
        if (place == Place.CreateR || place == Place.CreateG || place == Place.CreateB)
            AddRgbMark(buttonObject, place);
        else if (place == Place.CreatePixel)
            AddPixelColorMark(buttonObject, PixelColorOf(characterId));
        else if (place == Place.CreateCharacter)
            AddProducedCharacterMark(buttonObject, ProducedCharacterOf(characterId), trackSprites);
        else if (place != Place.Battle && place != Place.Hospital)
            AddFaintWarningMark(buttonObject, place);
        RaiseNewMark(buttonObject);
    }

    static void RaiseNewMark(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        Transform host = SelectPortraitHost(buttonObject);
        Transform newMark = host != null ? host.Find("CatalogNewMark") : null;
        if (newMark == null)
            newMark = buttonObject.transform.Find("CatalogNewMark");
        if (newMark != null && newMark.gameObject.activeSelf)
            newMark.SetAsLastSibling();
    }

    static void AddPlaceIcon(GameObject buttonObject, Place place)
    {
        Sprite sprite = ControllerProduction.ProductionPlaceIcon(place);
        if (sprite == null)
            return;
        RectTransform rect = CreateCornerMark(buttonObject, PlaceIconSize(buttonObject));
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = Color.white;
    }

    Color PixelColorOf(uint characterId)
    {
        if (CharactersIDProductionPixel == null || ColorProductionPixel == null)
            return Color.black;
        int count = CharactersIDProductionPixel.Length;
        if (ColorProductionPixel.Length < count)
            count = ColorProductionPixel.Length;
        for (int i = 1; i < count; i++)
        {
            if (CharactersIDProductionPixel[i] == characterId)
                return ColorProductionPixel[i];
        }
        return Color.black;
    }

    uint ProducedCharacterOf(uint characterId)
    {
        if (CharactersIDProductionCharacter == null || CharactersIDProducedCharacter == null)
            return 0;
        int count = CharactersIDProductionCharacter.Length;
        if (CharactersIDProducedCharacter.Length < count)
            count = CharactersIDProducedCharacter.Length;
        for (int i = 1; i < count; i++)
        {
            if (CharactersIDProductionCharacter[i] == characterId)
                return CharactersIDProducedCharacter[i];
        }
        return 0;
    }

    static void AddRgbMark(GameObject buttonObject, Place place)
    {
        string letter = "R";
        Color color = new Color(1f, 0.18f, 0.18f, 1f);
        if (place == Place.CreateG)
        {
            letter = "G";
            color = new Color(0.15f, 0.9f, 0.2f, 1f);
        }
        else if (place == Place.CreateB)
        {
            letter = "B";
            color = new Color(0.3f, 0.45f, 1f, 1f);
        }
        Text mark = CreateCenterText(buttonObject, letter, color);
        if (mark == null)
            return;
        float side = mark.rectTransform.sizeDelta.y;
        mark.fontSize = Mathf.Max(16, Mathf.RoundToInt(side * 0.72f));
        mark.resizeTextForBestFit = true;
        mark.resizeTextMinSize = 12;
        mark.resizeTextMaxSize = mark.fontSize;
    }

    void AddPixelColorMark(GameObject buttonObject, Color color)
    {
        RectTransform rect = CreateCenterMark(buttonObject, new Vector2(40f, 40f));
        Image chip = rect.gameObject.AddComponent<Image>();
        chip.raycastTarget = false;
        chip.color = new Color(color.r, color.g, color.b, 1f);
        ControllerProduction.StyleColorChip(chip);
        rect.SetAsLastSibling();
    }

    void AddProducedCharacterMark(GameObject buttonObject, uint producedId, bool trackSprites)
    {
        CharacterClass produced = producedId == 0 ? null : ImportedCharacters.FindAny(CharactersAll, producedId);
        Texture2D texture = produced != null ? produced.ImageTexture2D : null;
        if (texture == null || produced.Size < 1)
            return;

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, produced.Size, produced.Size),
            new Vector2(0.5f, 0.5f),
            produced.Size);
        ControllerProduction.MarkRuntime(sprite);
        if (trackSprites)
            _listSprites.Add(sprite);

        RectTransform plate = CreateCenterMark(buttonObject, new Vector2(64f, 64f));
        Image backing = plate.gameObject.AddComponent<Image>();
        backing.color = new Color(0f, 0f, 0f, 0.85f);
        backing.raycastTarget = false;

        RectTransform faceRect = CreateCenterMark(buttonObject, new Vector2(56f, 56f));
        faceRect.gameObject.name = "ProducedCharacterFace";
        Image face = faceRect.gameObject.AddComponent<Image>();
        face.sprite = sprite;
        face.type = Image.Type.Simple;
        face.preserveAspect = true;
        face.raycastTarget = false;
        face.color = Color.white;
        faceRect.SetAsLastSibling();
    }

    static Text CreateCenterText(GameObject buttonObject, string letter, Color color)
    {
        RectTransform rect = CreateCenterMark(buttonObject, new Vector2(72f, 72f));
        Text source = null;
        Text[] labels = buttonObject.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == "Text")
            {
                source = labels[i];
                break;
            }
        }
        Text mark = rect.gameObject.AddComponent<Text>();
        mark.font = source != null && source.font != null
            ? source.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mark.text = letter;
        mark.fontStyle = FontStyle.Bold;
        mark.fontSize = 32;
        mark.alignment = TextAnchor.MiddleCenter;
        mark.color = color;
        mark.raycastTarget = false;
        mark.horizontalOverflow = HorizontalWrapMode.Overflow;
        mark.verticalOverflow = VerticalWrapMode.Overflow;
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.95f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        rect.SetAsLastSibling();
        return mark;
    }

    static RectTransform CreateCenterMark(GameObject buttonObject, Vector2 size)
    {
        Transform host = SelectPortraitHost(buttonObject);
        GameObject markObject = new GameObject("ProductionWarning", typeof(RectTransform));
        markObject.transform.SetParent(host, false);
        RectTransform rect = markObject.GetComponent<RectTransform>();
        Vector2 icon = PlaceIconSize(buttonObject);
        float fit = icon.x * 0.78f;
        if (size.x > fit)
            size.x = fit;
        if (size.y > fit)
            size.y = fit;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(4f + icon.x * 0.5f, 4f + icon.y * 0.5f);
        rect.sizeDelta = size;
        return rect;
    }

    static Vector2 PlaceIconSize(GameObject buttonObject)
    {
        float side = 56f;
        RectTransform face = null;
        if (buttonObject != null)
        {
            Transform faceHost = SelectPortraitHost(buttonObject);
            face = faceHost as RectTransform;
        }
        if (face != null)
        {
            float shorter = Mathf.Min(face.rect.width, face.rect.height);
            if (shorter > 20f)
                side = shorter * 0.42f;
        }
        if (side < 28f)
            side = 28f;
        return new Vector2(side, side);
    }

    static RectTransform CreateCornerMark(GameObject buttonObject, Vector2 size)
    {
        Transform host = SelectPortraitHost(buttonObject);
        GameObject markObject = new GameObject("ProductionWarning", typeof(RectTransform));
        markObject.transform.SetParent(host, false);
        RectTransform rect = markObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(4f, 4f);
        rect.sizeDelta = size;
        return rect;
    }

    void ApplySelectListColumns()
    {
        Transform list = FindCharacterList();
        if (list == null)
            return;
        GridLayoutGroup grid = list.GetComponent<GridLayoutGroup>();
        if (grid == null)
            return;
        Canvas.ForceUpdateCanvases();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        if (grid.spacing.x < 8f)
            grid.spacing = new Vector2(8f, grid.spacing.y);
        RectTransform rect = list as RectTransform;
        float width = rect != null ? rect.rect.width : 0f;
        if (width < 40f && rect != null && rect.parent is RectTransform parent)
            width = parent.rect.width;
        if (width < 40f)
            return;
        float spacing = grid.spacing.x;
        float pad = grid.padding.left + grid.padding.right;
        float cell = (width - pad - spacing * 4f) / 5f;
        if (cell < 48f)
            cell = 48f;
        grid.cellSize = new Vector2(cell, cell * (1f + SelectCaptionBand));
    }

    // 一覧の顔の下に、短い文字を同じ大きさで出す。
    static void ShowListCaption(Text label, string text, Color color)
    {
        if (label == null)
            return;
        label.text = text;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 42;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 29;
        label.resizeTextMaxSize = 47;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
    }

    static string RateRichText(string rate)
    {
        string rateColor = "#FFFFFF";
        if (rate == "1")
            rateColor = "#7DFF9A";
        else if (rate == "0.5")
            rateColor = "#C94A4A";
        else if (rate == "0.8")
            rateColor = "#FFB0B0";
        return "<color=" + rateColor + ">" + rate + "</color>";
    }

    static void ShowRateCaption(Text label, string pixels, string rate)
    {
        ShowListCaption(label, "<color=#FFFFFF>" + pixels + "</color>\u3000" + RateRichText(rate), Color.white);
        if (label != null)
            label.supportRichText = true;
    }

    static void ShowRgbAmount(Text label, ulong amount, Color color)
    {
        ShowListCaption(label, UiNumber.Format(amount), color);
    }

    static bool IsProductionAssignmentButton(Button button)
    {
        if (button == null)
            return false;
        string name = button.name;
        return name.Contains("RProductionHelpCharacter")
            || name.Contains("GProductionHelpCharacter")
            || name.Contains("BProductionHelpCharacter")
            || name.Contains("ButtonPixelProductionCharacter")
            || name.Contains("ButtonCharacterProductionCharacter")
            || name.Contains("ButtonHospitalNurseCard");
    }

    bool IsLockedOutOfProduction(uint characterId, Button sourceButton)
    {
        if (!IsProductionAssignmentButton(sourceButton))
            return false;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, characterId);
        if (character == null || character.ID != characterId)
            return false;
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production == null || !production.IsHospitalNurse(characterId))
            return false;
        if (ControllerProduction.IsHospitalNurseButton(sourceButton))
            return production.HospitalNurseCard(characterId) != ControllerProduction.HospitalNurseCardIndex(sourceButton.name);
        return false;
    }

    // 出撃中でも一覧では選べる。生産への割り振りだけ止めて案内する。
    public bool RejectBattleProductionAssign(Button button)
    {
        if (!IsBattleProductionAssign(button))
            return false;
        ShowBattleAssignNotice();
        return true;
    }

    bool IsBattleProductionAssign(Button button)
    {
        if (SelectedPersonId != 0 || !IsProductionAssignmentButton(button))
            return false;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, CharacterIDTmp);
        return character != null && character.ID == CharacterIDTmp && character.Whereabouts == Place.Battle;
    }

    void ShowBattleAssignNotice()
    {
        EnsureBattleAssignNotice();
        if (_battleAssignNotice == null)
            return;
        _battleAssignNoticeLeft = BattleAssignNoticeSeconds;
        if (_battleAssignNoticeGroup != null)
            _battleAssignNoticeGroup.alpha = 1f;
        _battleAssignNotice.SetActive(true);
        _battleAssignNotice.transform.SetAsLastSibling();
    }

    void HideBattleAssignNotice()
    {
        _battleAssignNoticeLeft = 0f;
        if (_battleAssignNotice != null)
            _battleAssignNotice.SetActive(false);
    }

    void TickBattleAssignNotice()
    {
        if (_battleAssignNotice == null || !_battleAssignNotice.activeSelf)
            return;
        _battleAssignNoticeLeft -= Time.unscaledDeltaTime;
        if (_battleAssignNoticeLeft <= 0f)
        {
            _battleAssignNotice.SetActive(false);
            return;
        }
        if (_battleAssignNoticeGroup == null)
            return;
        if (_battleAssignNoticeLeft >= BattleAssignNoticeFadeSeconds)
            _battleAssignNoticeGroup.alpha = 1f;
        else
            _battleAssignNoticeGroup.alpha = _battleAssignNoticeLeft / BattleAssignNoticeFadeSeconds;
    }

    void EnsureBattleAssignNotice()
    {
        if (_battleAssignNotice != null)
            return;
        Transform panel = FindSelectPanel();
        if (panel == null)
            return;

        _battleAssignNotice = new GameObject("BattleAssignNotice", typeof(RectTransform));
        _battleAssignNotice.transform.SetParent(panel, false);
        RectTransform rect = _battleAssignNotice.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.08f, 0.5f);
        rect.anchorMax = new Vector2(0.92f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(0f, 150f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        Image image = _battleAssignNotice.AddComponent<Image>();
        Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        image.sprite = Sprite.Create(pixel, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        image.color = new Color(0.08f, 0.05f, 0.05f, 0.92f);
        image.raycastTarget = false;
        _battleAssignNoticeGroup = _battleAssignNotice.AddComponent<CanvasGroup>();
        _battleAssignNoticeGroup.interactable = false;
        _battleAssignNoticeGroup.blocksRaycasts = false;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(_battleAssignNotice.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 12f);
        textRect.offsetMax = new Vector2(-24f, -12f);
        Text text = textObject.AddComponent<Text>();
        text.font = TextSelectCharacter1 != null && TextSelectCharacter1.font != null
            ? TextSelectCharacter1.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 40;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "バトル中のキャラは選択できません";
        _battleAssignNotice.SetActive(false);
    }

    Transform FindSelectPanel()
    {
        Transform panel = ImageSelectCharacter != null ? ImageSelectCharacter.transform : null;
        while (panel != null && panel.name != "PanelSelectCharacter")
            panel = panel.parent;
        if (panel != null)
            return panel;
        GameObject found = GameObject.Find("PanelSelectCharacter");
        return found != null ? found.transform : null;
    }

    static void GrayOutCharacterButton(GameObject buttonObject)
    {
        Button button = buttonObject.GetComponent<Button>();
        Image image = buttonObject.GetComponentInChildren<Image>();
        if (image != null)
            image.color = new Color(0.45f, 0.45f, 0.45f, 1f);

        if (button != null)
        {
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = false;
        }

        Text[] labels = buttonObject.GetComponentsInChildren<Text>();
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == "CatalogNewMark")
                continue;
            Color color = labels[i].color;
            labels[i].color = Color.Lerp(color, new Color(0.45f, 0.45f, 0.45f, color.a), 0.75f);
        }
    }

    static bool IsProductionPlace(Place place)
    {
        return place == Place.CreateR || place == Place.CreateG || place == Place.CreateB
            || place == Place.CreatePixel || place == Place.CreateCharacter;
    }

    bool IsUsedInOtherProduction(uint characterId, Button sourceButton)
    {
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, characterId);
        if (character == null || character.ID == 0 || !IsProductionPlace(character.Whereabouts))
            return false;
        return !IsCharacterInSourceSlot(characterId, sourceButton);
    }

    bool IsNurseOnAnotherCard(uint characterId, Button sourceButton)
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production == null || !production.IsHospitalNurse(characterId))
            return false;
        if (!ControllerProduction.IsHospitalNurseButton(sourceButton))
            return true;
        return production.HospitalNurseCard(characterId) != ControllerProduction.HospitalNurseCardIndex(sourceButton.name);
    }

    bool IsCurrentAssignment(uint characterId, Button sourceButton)
    {
        if (IsCharacterInSourceSlot(characterId, sourceButton))
            return true;
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production == null || !production.IsHospitalNurse(characterId) || !ControllerProduction.IsHospitalNurseButton(sourceButton))
            return false;
        return production.HospitalNurseCard(characterId) == ControllerProduction.HospitalNurseCardIndex(sourceButton.name);
    }

    public static void DarkenAssignedPortrait(GameObject buttonObject)
    {
        Image image = PortraitImage(buttonObject);
        if (image == null)
            return;
        image.color = new Color(0.7f, 0.7f, 0.7f, 1f);
    }

    // 出撃中。押して見ることは残し、絵と数字だけグレーにする。
    public static void GrayOutBattlePortrait(GameObject buttonObject)
    {
        Color gray = new Color(0.45f, 0.45f, 0.45f, 1f);
        Image image = PortraitImage(buttonObject);
        if (image != null)
            image.color = gray;
        Transform person = buttonObject != null ? buttonObject.transform.Find("PersonPortrait") : null;
        if (person != null)
        {
            Image personImage = person.GetComponent<Image>();
            if (personImage != null)
                personImage.color = gray;
        }
    }

    public static void GrayOutBattleCaption(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        Text[] labels = buttonObject.GetComponentsInChildren<Text>();
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null || labels[i].gameObject.name == "CatalogNewMark")
                continue;
            labels[i].color = new Color(0.55f, 0.55f, 0.55f, labels[i].color.a);
        }
    }

    public static void SetIdleAuraPulse(Transform host, bool idle)
    {
        if (host == null)
            return;
        Transform glow = host.Find("AttributeGlow");
        IdleAuraPulse pulse = host.GetComponent<IdleAuraPulse>();
        if (glow != null)
            glow.localScale = Vector3.one;
        if (!idle || glow == null)
        {
            if (pulse != null)
                pulse.enabled = false;
            Transform idleRing = host.Find("AttributeGlowWide");
            if (idleRing != null)
                idleRing.gameObject.SetActive(false);
            return;
        }
        if (pulse == null)
            pulse = host.gameObject.AddComponent<IdleAuraPulse>();
        pulse.Bind(glow as RectTransform);
        pulse.enabled = true;
    }

    public static void RestoreAssignedPortrait(GameObject buttonObject)
    {
        Image image = PortraitImage(buttonObject);
        if (image == null)
            return;
        image.color = Color.white;
    }

    static Image PortraitImage(GameObject buttonObject)
    {
        if (buttonObject == null)
            return null;
        Transform listed = buttonObject.transform.Find("SelectListPortrait");
        if (listed != null)
        {
            Image listedImage = listed.GetComponent<Image>();
            if (listedImage != null)
                return listedImage;
        }
        Image own = buttonObject.GetComponent<Image>();
        if (IsPortraitImage(own))
            return own;
        Image[] images = buttonObject.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (IsPortraitImage(images[i]))
                return images[i];
        }
        return null;
    }

    static bool IsPortraitImage(Image image)
    {
        if (image == null)
            return false;
        string name = image.gameObject.name;
        return name != "ProductionWarning" && name != "ProducedCharacterFace" && name != "AttributeGlow"
            && name != "AttributeGlowWide"
            && name != "CatalogNewMark" && name != "WhiteFrame" && name != "NeonFrame";
    }

    bool IsCharacterInSourceSlot(uint characterId, Button sourceButton)
    {
        if (sourceButton == null)
            return false;
        string name = sourceButton.name;
        if (name.StartsWith("ButtonRProductionHelpCharacter"))
            return CharactersIDHelpProductionR[int.Parse(name.Substring(name.Length - 1, 1))] == characterId;
        if (name.StartsWith("ButtonGProductionHelpCharacter"))
            return CharactersIDHelpProductionG[int.Parse(name.Substring(name.Length - 1, 1))] == characterId;
        if (name.StartsWith("ButtonBProductionHelpCharacter"))
            return CharactersIDHelpProductionB[int.Parse(name.Substring(name.Length - 1, 1))] == characterId;
        if (name.Contains("ButtonPixelProductionCharacter"))
            return CharactersIDProductionPixel[ControllerProduction.ProductionSlotIndex(name)] == characterId;
        if (name.Contains("ButtonCharacterProductionCharacter"))
            return CharactersIDProductionCharacter[ControllerProduction.ProductionSlotIndex(name)] == characterId;
        return false;
    }

    void ReleaseCharacterFromOtherProduction(uint characterId, Button destination)
    {
        if (characterId == 0)
            return;

        for (int i = 1; i <= Constants.CHARACTERS_HELP_PRODUCTION_NUM; i++)
        {
            if (CharactersIDHelpProductionR[i] == characterId && !IsSameButton(destination, "ButtonRProductionHelpCharacter" + i))
            {
                CharactersIDHelpProductionR[i] = 0;
                ClearProductionButton("ButtonRProductionHelpCharacter" + i, new Color(50 / 255f, 0.0f, 0.0f, 1.0f));
            }
            if (CharactersIDHelpProductionG[i] == characterId && !IsSameButton(destination, "ButtonGProductionHelpCharacter" + i))
            {
                CharactersIDHelpProductionG[i] = 0;
                ClearProductionButton("ButtonGProductionHelpCharacter" + i, new Color(0.0f, 50 / 255f, 0.0f, 1.0f));
            }
            if (CharactersIDHelpProductionB[i] == characterId && !IsSameButton(destination, "ButtonBProductionHelpCharacter" + i))
            {
                CharactersIDHelpProductionB[i] = 0;
                ClearProductionButton("ButtonBProductionHelpCharacter" + i, new Color(0.0f, 0.0f, 50 / 255f, 1.0f));
            }
        }

        for (int i = 1; i <= Constants.CHARACTERS_PRODUCTION_PIXEL_NUM; i++)
        {
            if (CharactersIDProductionPixel[i] == characterId && !IsSameButton(destination, "ButtonPixelProductionCharacter" + i.ToString("00")))
            {
                CharactersIDProductionPixel[i] = 0;
                ClearProductionButton("ButtonPixelProductionCharacter" + i.ToString("00"), Color.white);
            }
        }

        for (int i = 1; i <= Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM; i++)
        {
            if (CharactersIDProductionCharacter[i] == characterId && !IsSameButton(destination, "ButtonCharacterProductionCharacter" + i.ToString("00")))
            {
                CharactersIDProductionCharacter[i] = 0;
                ClearProductionButton("ButtonCharacterProductionCharacter" + i.ToString("00"), Color.white);
            }
        }
    }

    static bool IsSameButton(Button button, string buttonName)
    {
        return button != null && button.name == buttonName;
    }

    static void ClearProductionButton(string buttonName, Color emptyColor)
    {
        ControllerProduction.ForEachNamedButton(buttonName, button =>
        {
            if (button.image == null)
                return;
            button.image.sprite = null;
            button.image.color = emptyColor;
            ControllerProduction.HidePersonPortrait(button);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
                label.text = "+";
        });
    }

    public static void AddFaintWarningMark(GameObject buttonObject, Place place)
    {
        Sprite sprite = ControllerProduction.ProductionPlaceIcon(place);
        if (sprite == null)
        {
            AddFaintWarningText(buttonObject);
            return;
        }

        GameObject markObject = new GameObject("ProductionWarning", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        markObject.transform.SetParent(buttonObject.transform, false);
        RectTransform rect = markObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.18f, 0.18f);
        rect.anchorMax = new Vector2(0.82f, 0.82f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = markObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        float alpha = place == Place.Hospital ? 1f : 0.72f;
        image.color = new Color(1f, 1f, 1f, alpha);
        markObject.transform.SetAsLastSibling();
    }

    static void AddFaintWarningText(GameObject buttonObject)
    {
        Text source = buttonObject.GetComponentInChildren<Text>();
        GameObject textObject = new GameObject("ProductionWarning", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text mark = textObject.AddComponent<Text>();
        mark.font = source != null && source.font != null
            ? source.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mark.text = "!";
        mark.fontSize = 72;
        mark.fontStyle = FontStyle.Bold;
        mark.alignment = TextAnchor.MiddleCenter;
        mark.color = new Color(1.0f, 0.75f, 0.05f, 0.7f);
        mark.raycastTarget = false;
        mark.resizeTextForBestFit = true;
        mark.resizeTextMinSize = 24;
        mark.resizeTextMaxSize = 80;

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2.5f, 2.5f);
    }

    //キャラクターセレクトパネルの非表示
    public void NotShowPanelSelectCharacter()
    {
        HideBattleAssignNotice();
        HideSortBar();
        _selectSource = null;
        //どのキャラクターが選ばれたか削除
        CharacterIDTmp = 0;
        SelectedPersonId = 0;
        HideWorkerTabs();

        GameObject gameObjectCharacterList = null;
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ContentCharacterList"))
            {
                gameObjectCharacterList = gameObject;
            }
        }
        //キャラクターボタンの削除
        foreach (Transform child in gameObjectCharacterList.transform)
            Destroy(child.gameObject);
        ReleaseListSprites();

        ReleasePreviewSprite();
        if (ImageSelectCharacter != null)
        {
            ImageSelectCharacter.sprite = null;
            ImageSelectCharacter.color = Color.white;
            ControllerProduction.RemoveAttributeGlow(ImageSelectCharacter.transform);
            CatalogNewMark.Apply(ImageSelectCharacter.transform, null);
        }
    }


    int GetCreatePixelTime(Color argColor, uint argCharacterID)
    {
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, argCharacterID);
        if (character == null || character.Stats == null || character.Stats[0] == null)
            return 0;
        return PixelSeconds(argColor, character.Stats[0].SPD);
    }

    int PixelSeconds(Color color, int spd)
    {
        if (spd < 1)
            return 0;
        return ChannelSeconds(CharacterClass.ColorByte(color.r), spd)
            + ChannelSeconds(CharacterClass.ColorByte(color.g), spd)
            + ChannelSeconds(CharacterClass.ColorByte(color.b), spd);
    }

    static int ChannelSeconds(int channel, int spd)
    {
        return (int)Mathf.Ceil((channel + 1) / (float)spd);
    }

    long PixelOutput(Color color, int spd, long createPixels)
    {
        if (spd < 1 || createPixels <= 0)
            return 0;
        long seconds = PixelSeconds(color, spd);
        if (seconds <= 0)
            return 0;
        if (createPixels > long.MaxValue / seconds)
            return long.MaxValue;
        return seconds * createPixels;
    }

    void ShowCharacterPixelStats(CharacterClass character, Color color)
    {
        if (character == null || character.Stats == null || character.Stats[0] == null)
        {
            ShowPixelStats(0, 0, 0);
            return;
        }
        int spd = character.Stats[0].SPD;
        long create = StillBonus.AddPixel(character.GetCreatePixels(
            (ushort)CharacterClass.ColorByte(color.r),
            (ushort)CharacterClass.ColorByte(color.g),
            (ushort)CharacterClass.ColorByte(color.b)));
        ShowPixelStats(spd, create, PixelOutput(color, spd, create));
    }

    void ShowPersonPixelStats(PersonClass person, Button source)
    {
        int spd = PersonPixelSpd(person, source);
        long create = 0;
        long perSecond = 0;
        Color color;
        if (PersonPixelColor(source, out color) && person != null)
        {
            create = StillBonus.AddPixel(person.PixelAmount(
                CharacterClass.ColorByte(color.r),
                CharacterClass.ColorByte(color.g),
                CharacterClass.ColorByte(color.b),
                PersonBalance));
            perSecond = PixelOutput(color, spd, create);
        }
        ShowPixelStats(spd, create, perSecond);
    }

    int PersonPixelSpd(PersonClass person, Button source)
    {
        Color color;
        if (person != null && PersonPixelColor(source, out color))
        {
            int spd = person.PixelSpd(
                CharacterClass.ColorByte(color.r),
                CharacterClass.ColorByte(color.g),
                CharacterClass.ColorByte(color.b),
                PersonBalance);
            if (spd < 1)
                spd = 1;
            return spd;
        }
        int fallback = PersonBalance != null ? PersonBalance.PixelSpd : 50;
        if (fallback < 1)
            fallback = 1;
        return fallback;
    }

    bool PersonPixelColor(Button source, out Color color)
    {
        color = Color.black;
        if (source == null || ColorProductionPixel == null)
            return false;
        int index = ControllerProduction.ProductionSlotIndex(source.name);
        if (index < 0 || index >= ColorProductionPixel.Length)
            return false;
        color = ColorProductionPixel[index];
        return true;
    }

    long PersonPixelPerSecond(PersonClass person, Button source)
    {
        Color color;
        if (person == null || !PersonPixelColor(source, out color))
            return 0;
        long create = StillBonus.AddPixel(person.PixelAmount(
            CharacterClass.ColorByte(color.r),
            CharacterClass.ColorByte(color.g),
            CharacterClass.ColorByte(color.b),
            PersonBalance));
        return PixelOutput(color, PersonPixelSpd(person, source), create);
    }

    void ShowPixelStats(int spd, long createPixels, long perSecond)
    {
        if (spd < 0)
            spd = 0;
        if (createPixels < 0)
            createPixels = 0;
        if (perSecond < 0)
            perSecond = 0;
        TextSelectCharacter1.text = "      SPD       : " + UiNumber.Format(spd);
        TextSelectCharacter1.color = SelectStatInk;
        TextSelectCharacter2.text = "CreatePixel : " + UiNumber.Format(createPixels);
        TextSelectCharacter2.color = SelectStatInk;
        TextSelectCharacter3.text = "  Pixel/sec   : " + UiNumber.Format(perSecond);
        TextSelectCharacter3.color = SelectStatInk;
    }

    void ShowPaintStats(long perSecond, string statRate)
    {
        if (perSecond < 0)
            perSecond = 0;
        PlacePaintStatLines();
        string lines = "Pixel/sec : " + UiNumber.Format(perSecond);
        if (!string.IsNullOrEmpty(statRate))
            lines += "\n" + statRate;
        TextSelectCharacter1.text = lines;
        TextSelectCharacter1.color = SelectStatInk;
        TextSelectCharacter2.text = "";
        TextSelectCharacter2.color = SelectStatInk;
        TextSelectCharacter3.text = "";
        TextSelectCharacter3.color = SelectStatInk;
    }

    // 3行分の範囲の中央に、2行を上下の余白が同じになるように置く。
    void PlacePaintStatLines()
    {
        RememberStatLineHome();
        if (!_statLineHomeSaved || TextSelectCharacter1 == null)
            return;
        if (_paintStatsPlaced)
            return;
        RestoreStatLineHome();
        RectTransform line = TextSelectCharacter1.rectTransform;
        Transform parent = line.parent;
        if (parent == null)
            return;
        float top = float.MinValue;
        float bottom = float.MaxValue;
        float left = float.MaxValue;
        float right = float.MinValue;
        IncludeStatLine(TextSelectCharacter1, parent, ref top, ref bottom, ref left, ref right);
        IncludeStatLine(TextSelectCharacter2, parent, ref top, ref bottom, ref left, ref right);
        IncludeStatLine(TextSelectCharacter3, parent, ref top, ref bottom, ref left, ref right);
        if (top <= bottom || right <= left)
            return;
        Rect parentRect = ((RectTransform)parent).rect;
        line.anchorMin = Vector2.zero;
        line.anchorMax = Vector2.one;
        line.offsetMin = new Vector2(left - parentRect.xMin, bottom - parentRect.yMin);
        line.offsetMax = new Vector2(right - parentRect.xMax, top - parentRect.yMax);
        TextSelectCharacter1.alignment = MiddleAlignment(_statLine1.alignment);
        TextSelectCharacter1.horizontalOverflow = HorizontalWrapMode.Overflow;
        TextSelectCharacter1.verticalOverflow = VerticalWrapMode.Overflow;
        TextSelectCharacter1.resizeTextForBestFit = false;
        TextSelectCharacter1.lineSpacing = 1f;
        _paintStatsPlaced = true;
    }

    static void IncludeStatLine(Text text, Transform parent, ref float top, ref float bottom, ref float left, ref float right)
    {
        if (text == null)
            return;
        Vector3[] corners = new Vector3[4];
        text.rectTransform.GetWorldCorners(corners);
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 local = parent.InverseTransformPoint(corners[i]);
            if (local.y > top)
                top = local.y;
            if (local.y < bottom)
                bottom = local.y;
            if (local.x < left)
                left = local.x;
            if (local.x > right)
                right = local.x;
        }
    }

    static TextAnchor MiddleAlignment(TextAnchor alignment)
    {
        if (alignment == TextAnchor.UpperLeft || alignment == TextAnchor.MiddleLeft || alignment == TextAnchor.LowerLeft)
            return TextAnchor.MiddleLeft;
        if (alignment == TextAnchor.UpperRight || alignment == TextAnchor.MiddleRight || alignment == TextAnchor.LowerRight)
            return TextAnchor.MiddleRight;
        return TextAnchor.MiddleCenter;
    }

    void RememberStatLineHome()
    {
        if (_statLineHomeSaved)
            return;
        _statLine1 = StatLineHome.Capture(TextSelectCharacter1);
        _statLine2 = StatLineHome.Capture(TextSelectCharacter2);
        _statLine3 = StatLineHome.Capture(TextSelectCharacter3);
        _statLineHomeSaved = _statLine1.saved;
    }

    void RestoreStatLineHome()
    {
        RememberStatLineHome();
        if (!_paintStatsPlaced)
            return;
        _statLine1.Apply(TextSelectCharacter1);
        _statLine2.Apply(TextSelectCharacter2);
        _statLine3.Apply(TextSelectCharacter3);
        _paintStatsPlaced = false;
    }

    struct StatLineHome
    {
        public bool saved;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public TextAnchor alignment;
        public HorizontalWrapMode horizontalOverflow;
        public VerticalWrapMode verticalOverflow;
        public bool resizeTextForBestFit;
        public float lineSpacing;

        public static StatLineHome Capture(Text text)
        {
            StatLineHome home = new StatLineHome();
            if (text == null)
                return home;
            RectTransform rect = text.rectTransform;
            home.saved = true;
            home.anchorMin = rect.anchorMin;
            home.anchorMax = rect.anchorMax;
            home.pivot = rect.pivot;
            home.anchoredPosition = rect.anchoredPosition;
            home.sizeDelta = rect.sizeDelta;
            home.alignment = text.alignment;
            home.horizontalOverflow = text.horizontalOverflow;
            home.verticalOverflow = text.verticalOverflow;
            home.resizeTextForBestFit = text.resizeTextForBestFit;
            home.lineSpacing = text.lineSpacing;
            return home;
        }

        public void Apply(Text text)
        {
            if (!saved || text == null)
                return;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            text.alignment = alignment;
            text.horizontalOverflow = horizontalOverflow;
            text.verticalOverflow = verticalOverflow;
            text.resizeTextForBestFit = resizeTextForBestFit;
            text.lineSpacing = lineSpacing;
        }
    }

    // この担当で完成したとき、作られるキャラに付く所持倍率。
    string ProducedStatNumber(Button source, bool workerIsPerson, uint workerCharacterId, int personId)
    {
        uint producedId = 0;
        int index = source == null ? -1 : ControllerProduction.ProductionSlotIndex(source.name);
        if (index >= 0 && CharactersIDProducedCharacter != null && index < CharactersIDProducedCharacter.Length)
            producedId = CharactersIDProducedCharacter[index];
        CharacterClass produced = producedId == 0 ? null : ImportedCharacters.FindAny(CharactersAll, producedId);
        bool self = !workerIsPerson && produced != null && workerCharacterId == produced.ID;
        bool author = workerIsPerson && produced != null && produced.AuthorPersonId == personId;
        OwnedTier tier = PersonFormulas.CompletionTier(workerIsPerson, self, author);
        PersonBalanceConfig config = PersonBalance == null ? PersonBalanceConfig.CreateDefault() : PersonBalance;
        double rate = config.StockHalf;
        if (tier == OwnedTier.Full)
            rate = config.StockFull;
        else if (tier == OwnedTier.Eight)
            rate = config.StockEight;
        return rate.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }

    string ProducedStatRate(Button source, bool workerIsPerson, uint workerCharacterId, int personId)
    {
        return "ステータス倍率:" + ProducedStatNumber(source, workerIsPerson, workerCharacterId, personId);
    }

    void ShowNurseStats(int milliseconds)
    {
        TextSelectCharacter1.text = "";
        TextSelectCharacter1.color = SelectStatInk;
        TextSelectCharacter2.text = "1px : " + NurseSecondsText(milliseconds);
        TextSelectCharacter2.color = SelectStatInk;
        TextSelectCharacter3.text = "";
        TextSelectCharacter3.color = SelectStatInk;
    }

    static int CharacterNurseMilliseconds(CharacterClass character)
    {
        if (character == null)
            return HospitalMath.MillisecondsWithoutNurse;
        return HospitalMath.MillisecondsForSize(character.Size);
    }

    int PersonNurseMilliseconds(PersonClass person)
    {
        if (person == null)
            return HospitalMath.MillisecondsWithoutNurse;
        ControllerProduction production = GetComponent<ControllerProduction>();
        int experience = production == null ? 0 : production.HospitalExperience(true, (uint)person.Id);
        return HospitalMath.MillisecondsForPerson(experience);
    }

    static string NurseSecondsText(int milliseconds)
    {
        if (milliseconds < 0)
            milliseconds = 0;
        if (milliseconds % 1000 == 0)
            return (milliseconds / 1000).ToString() + "秒";
        int tenths = (milliseconds + 50) / 100;
        return (tenths / 10).ToString() + "." + (tenths % 10).ToString() + "秒";
    }

    // その枠で今作っているキャラの作者なら作者の生産量、得意属性なら得意の生産量を出す。
    long PersonPaintPerSecond(PersonClass person, Button source)
    {
        if (person == null)
            return 0;
        bool author = false;
        bool specialty = false;
        int index = source == null ? -1 : ControllerProduction.ProductionSlotIndex(source.name);
        if (index >= 0 && CharactersIDProducedCharacter != null && index < CharactersIDProducedCharacter.Length)
        {
            uint producedId = CharactersIDProducedCharacter[index];
            CharacterClass produced = producedId == 0 ? null : ImportedCharacters.FindAny(CharactersAll, producedId);
            if (produced != null && produced.ID == producedId)
            {
                author = produced.AuthorPersonId == person.Id;
                specialty = person.HasSpecialty(BattleCharacterFactory.ToAttribute(produced.CharacterType));
            }
        }
        long amount = person.CharacterAmount(author, specialty, PersonBalance);
        if (amount < 1)
            amount = 1;
        if (amount > int.MaxValue)
            amount = int.MaxValue;
        return amount;
    }

    public void ShowPanelSelectBattlePerson(Button source, int currentPersonId)
    {
        RestoreStatLineHome();
        SelectedPersonId = 0;
        CharacterIDTmp = 0;
        HideWorkerTabs();
        HideSortBar();
        ClearCharacterList();
        ApplySelectListColumns();
        TextSelectCharacter1.text = "作者";
        TextSelectCharacter2.text = "";
        TextSelectCharacter3.text = "";
        TextSelectCharacter1.color = SelectStatInk;
        SetConfirmEnabled(false);
        if (currentPersonId != 0)
            ShowAssignedPerson(currentPersonId, source);
        for (int id = 1; id <= PersonIds.Count; id++)
            CreatePersonButton(id, source);
        SetRemoveEnabled(currentPersonId != 0);
        ApplySelectCharacterUiStyle();
    }

    void EnsureWorkerTabs(Button source)
    {
        Transform content = FindCharacterList();
        if (content == null)
            return;
        Transform panel = content;
        while (panel != null && panel.name != "PanelSelectCharacter")
            panel = panel.parent;
        if (panel == null)
            panel = content.parent;
        if (!_workerTabsReady)
            FindOrCreateWorkerTabs(panel);
        if (!_workerTabsReady)
            return;
        if (WorkerTabs != null)
            WorkerTabs.SetActive(true);
        SetWorkerToggleShown(true);
        SetSceneWorkerTabsActive(true);
        LabelAuthorTab();
        Button captured = source;
        if (!AuthorsOpen())
        {
            if (_personTab != null)
                _personTab.gameObject.SetActive(false);
            SetWorkerToggleShown(false);
            ShowCharacterTab(captured);
            return;
        }
        if (_workerToggle != null)
        {
            ForEachWorkerToggle(button =>
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => ToggleWorkerKind(captured));
                GameAudio.ForceBindUi(button);
            });
        }
        else
        {
            _characterTab.onClick.RemoveAllListeners();
            _personTab.onClick.RemoveAllListeners();
            _characterTab.onClick.AddListener(() => ShowCharacterTab(captured));
            _personTab.onClick.AddListener(() => ShowPersonTab(captured));
            GameAudio.ForceBindUi(_characterTab);
            GameAudio.ForceBindUi(_personTab);
        }
        if (_showingCharacters)
            PaintWorkerTabs(true);
        else
            ShowPersonTab(captured);
    }

    void ToggleWorkerKind(Button source)
    {
        if (!AuthorsOpen())
        {
            ShowCharacterTab(source);
            return;
        }
        if (_showingCharacters)
            ShowPersonTab(source);
        else
            ShowCharacterTab(source);
    }

    bool AuthorsOpen()
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        return production != null && production.IsMainFeatureOpen(MainFeature.Author);
    }

    void LabelAuthorTab()
    {
        if (_personTab != null)
        {
            Text label = _personTab.GetComponentInChildren<Text>();
            if (label != null)
                label.text = "作者";
        }
        ForEachWorkerToggle(button =>
        {
            Text label = button.GetComponentInChildren<Text>();
            if (label != null && label.text.Contains("人"))
                label.text = label.text.Replace("人", "作者");
        });
    }

    void FindOrCreateWorkerTabs(Transform panel)
    {
        Button toggle = FindWorkerToggle();
        if (toggle != null)
        {
            _sceneWorkerTabs = true;
            _workerToggle = toggle;
            _workerTabsReady = true;
            return;
        }

        Button characterTab = FindNamedButton(panel, "ButtonWorkerTabCharacter");
        Button personTab = FindNamedButton(panel, "ButtonWorkerTabPerson");
        if (characterTab != null && personTab != null)
        {
            _sceneWorkerTabs = true;
            _characterTab = characterTab;
            _personTab = personTab;
            _workerTabsReady = true;
            return;
        }

        _sceneWorkerTabs = false;
        if (WorkerTabs == null)
        {
            WorkerTabs = new GameObject("WorkerKindTabs", typeof(RectTransform));
            WorkerTabs.transform.SetParent(panel, false);
            RectTransform tabs = WorkerTabs.GetComponent<RectTransform>();
            tabs.anchorMin = new Vector2(0f, 1f);
            tabs.anchorMax = new Vector2(1f, 1f);
            tabs.pivot = new Vector2(0.5f, 1f);
            tabs.anchoredPosition = new Vector2(0f, -8f);
            tabs.sizeDelta = new Vector2(-24f, 64f);
            CreateTab(WorkerTabs.transform, "ButtonWorkerTabCharacter", "キャラ", new Vector2(-160f, 0f), null);
            CreateTab(WorkerTabs.transform, "ButtonWorkerTabPerson", "作者", new Vector2(160f, 0f), null);
        }
        _characterTab = WorkerTabs.transform.Find("ButtonWorkerTabCharacter").GetComponent<Button>();
        _personTab = WorkerTabs.transform.Find("ButtonWorkerTabPerson").GetComponent<Button>();
        _workerTabsReady = _characterTab != null && _personTab != null;
    }

    static Button FindNamedButton(Transform panel, string name)
    {
        if (panel == null)
            return null;
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].name == name)
                return buttons[i];
        }
        return null;
    }

    void HideWorkerTabs()
    {
        RememberSceneWorkerTabs();
        if (WorkerTabs != null)
            WorkerTabs.SetActive(false);
        SetWorkerToggleShown(false);
        SetSceneWorkerTabsActive(false);
    }

    void RememberSceneWorkerTabs()
    {
        if (_workerToggle == null)
            _workerToggle = FindWorkerToggle();
        if (_workerToggle != null)
        {
            _sceneWorkerTabs = true;
            _workerTabsReady = true;
        }
        if (_sceneWorkerTabs || _characterTab != null)
            return;
        Transform content = FindCharacterList();
        if (content == null)
            return;
        Transform panel = content;
        while (panel != null && panel.name != "PanelSelectCharacter")
            panel = panel.parent;
        if (panel == null)
            panel = content.parent;
        Button characterTab = FindNamedButton(panel, "ButtonWorkerTabCharacter");
        Button personTab = FindNamedButton(panel, "ButtonWorkerTabPerson");
        if (characterTab == null || personTab == null)
            return;
        _sceneWorkerTabs = true;
        _characterTab = characterTab;
        _personTab = personTab;
        _workerTabsReady = true;
    }

    static Button FindWorkerToggle()
    {
        Button found = null;
        ForEachWorkerToggle(button =>
        {
            if (found == null)
                found = button;
        });
        return found;
    }

    static bool IsWorkerToggle(string name)
    {
        return name == "ButtonWorkerTabCharacterPerson"
            || (name != null && name.StartsWith("ButtonWorkerTabCharacterPerson ", System.StringComparison.Ordinal));
    }

    static void ForEachWorkerToggle(System.Action<Button> action)
    {
        if (action == null)
            return;
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !IsWorkerToggle(button.name))
                continue;
            if (!button.gameObject.scene.IsValid())
                continue;
            action(button);
        }
    }

    static void SetWorkerToggleShown(bool shown)
    {
        ForEachWorkerToggle(button =>
        {
            if (button.gameObject.activeSelf != shown)
                button.gameObject.SetActive(shown);
        });
    }

    void SetSceneWorkerTabsActive(bool active)
    {
        if (!_sceneWorkerTabs)
            return;
        if (_workerToggle != null)
            _workerToggle.gameObject.SetActive(active);
        if (_characterTab != null)
            _characterTab.gameObject.SetActive(active);
        if (_personTab != null)
            _personTab.gameObject.SetActive(active);
    }

    void PaintWorkerTabs(bool characterSelected)
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        PaintWorkerTab(production, _characterTab, characterSelected);
        PaintWorkerTab(production, _personTab, !characterSelected);
        PaintWorkerToggle(production);
    }

    void PaintWorkerToggle(ControllerProduction production)
    {
        if (_workerToggle == null)
            _workerToggle = FindWorkerToggle();
        ForEachWorkerToggle(button =>
        {
            if (production != null)
            {
                production.StyleRepresentativeButton(button, Color.white, true);
                return;
            }
            Image image = button.GetComponent<Image>();
            if (image != null)
                image.color = Color.white;
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
                label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        });
    }

    static void PaintWorkerTab(ControllerProduction production, Button button, bool selected)
    {
        if (button == null)
            return;
        if (production != null)
        {
            Color tint = selected ? new Color(0.45f, 0.72f, 1f, 1f) : Color.white;
            production.StyleRepresentativeButton(button, tint, true);
            return;
        }
        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = selected
                ? new Color(0.25f, 0.48f, 0.75f, 1f)
                : new Color(0.75f, 0.78f, 0.84f, 1f);
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.color = selected ? Color.white : new Color(0.1f, 0.1f, 0.12f, 1f);
    }

    void ShowCharacterTab(Button source)
    {
        ClearCharacterList();
        FillSortedCharacterButtons(source, true, false);
        _showingCharacters = true;
        PaintWorkerTabs(true);
        ShowSortBar();
    }

    void ShowPersonTab(Button source)
    {
        if (!AuthorsOpen())
        {
            ShowCharacterTab(source);
            return;
        }
        ClearCharacterList();
        HideSortBar();
        ApplySelectListColumns();
        for (int id = 1; id <= PersonIds.Count; id++)
            CreatePersonButton(id, source);
        _showingCharacters = false;
        PaintWorkerTabs(false);
    }

    void CreatePersonButton(int personId, Button source)
    {
        PersonClass person = PersonClass.Find(People, personId);
        Transform list = FindCharacterList();
        if (person == null || list == null)
            return;
        GameObject buttonObject = Instantiate((GameObject)Resources.Load("PrefabButtonCharacterImage"), list) as GameObject;
        Button button = buttonObject.GetComponent<Button>();
        button.interactable = true;
        ControllerProduction.PaintPerson(button, person);
        EnsureSelectPersonPortrait(button, person);
        Text label = SelectCaption(buttonObject);
        if (label != null && IsRgbHelpButton(source))
        {
            int channel = RgbHelpChannel(source);
            long amount = person.RgbAmount(channel, PersonBalance);
            if (amount < 0)
                amount = 0;
            ShowRgbAmount(label, (ulong)amount, RgbHelpColor(channel));
        }
        else if (label != null && IsPixelWorkerButton(source))
        {
            long perSecond = PersonPixelPerSecond(person, source);
            if (perSecond < 0)
                perSecond = 0;
            ShowRgbAmount(label, (ulong)perSecond, Color.white);
        }
        else if (label != null && IsCharacterWorkerButton(source))
        {
            long perSecond = PersonPaintPerSecond(person, source);
            if (perSecond < 0)
                perSecond = 0;
            string rate = ProducedStatNumber(source, true, 0, person.Id);
            ShowRateCaption(label, UiNumber.Format(perSecond), rate);
        }
        else if (label != null && ControllerProduction.IsHospitalNurseButton(source))
        {
            ShowListCaption(label, NurseSecondsText(PersonNurseMilliseconds(person)), Color.white);
        }
        else if (label != null)
        {
            label.text = person.Name + "\n" + PersonChoiceText(person, source);
            label.alignment = TextAnchor.LowerCenter;
            label.color = Color.white;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0.42f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Outline outline = label.GetComponent<Outline>();
            if (outline == null)
                outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
        LayoutSelectPersonPortrait(buttonObject);
        FitSelectCaption(buttonObject);
        bool locked = IsPersonLockedOutOfProduction(personId, source);
        ControllerProduction personHost = GetComponent<ControllerProduction>();
        bool nursing = personHost != null && personHost.IsHospitalPerson((uint)personId);
        bool sortie = PersonSortieCheck != null && PersonSortieCheck(personId);
        if (locked && !(nursing && !sortie))
            GrayOutCharacterButton(buttonObject);
        if (!ControllerBattlePartyClass.IsPersonButton(source))
            PaintPersonAssignment(buttonObject, personId, locked && !(nursing && !sortie));
        if (locked)
            return;
        int captured = personId;
        button.onClick.AddListener(() => SelectPerson(captured, source));
        GameAudio.BindUi(button);
    }

    void PaintPersonAssignment(GameObject buttonObject, int personId, bool grayed)
    {
        Place place;
        Color pixel;
        uint producedId;
        if (!TryPersonPlace(personId, out place, out pixel, out producedId))
            return;
        if (!grayed && place == Place.Battle)
        {
            GrayOutBattlePortrait(buttonObject);
            GrayOutBattleCaption(buttonObject);
        }
        if (IsProductionPlace(place) || place == Place.Battle || place == Place.Hospital)
            AddPlaceIcon(buttonObject, place);
        if (place == Place.CreateR || place == Place.CreateG || place == Place.CreateB)
            AddRgbMark(buttonObject, place);
        else if (place == Place.CreatePixel)
            AddPixelColorMark(buttonObject, pixel);
        else if (place == Place.CreateCharacter)
            AddProducedCharacterMark(buttonObject, producedId, true);
        else if (place != Place.Battle && place != Place.Hospital)
            AddFaintWarningMark(buttonObject, place);
        RaiseNewMark(buttonObject);
    }

    bool TryPersonPlace(int personId, out Place place, out Color pixel, out uint producedId)
    {
        place = Place.None;
        pixel = Color.black;
        producedId = 0;
        if (personId <= 0)
            return false;
        uint id = (uint)personId;
        if (FindPersonSlot(PersonIdHelpProductionR, id) > 0)
        {
            place = Place.CreateR;
            return true;
        }
        if (FindPersonSlot(PersonIdHelpProductionG, id) > 0)
        {
            place = Place.CreateG;
            return true;
        }
        if (FindPersonSlot(PersonIdHelpProductionB, id) > 0)
        {
            place = Place.CreateB;
            return true;
        }
        int pixelSlot = FindPersonSlot(PersonIdProductionPixel, id);
        if (pixelSlot > 0)
        {
            place = Place.CreatePixel;
            if (ColorProductionPixel != null && pixelSlot < ColorProductionPixel.Length)
                pixel = ColorProductionPixel[pixelSlot];
            return true;
        }
        int characterSlot = FindPersonSlot(PersonIdProductionCharacter, id);
        if (characterSlot > 0)
        {
            place = Place.CreateCharacter;
            if (CharactersIDProducedCharacter != null && characterSlot < CharactersIDProducedCharacter.Length)
                producedId = CharactersIDProducedCharacter[characterSlot];
            return true;
        }
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production != null && production.IsHospitalPerson(id))
        {
            place = Place.Hospital;
            return true;
        }
        if (PersonSortieCheck != null && PersonSortieCheck(personId))
        {
            place = Place.Battle;
            return true;
        }
        return false;
    }

    static int FindPersonSlot(uint[] slots, uint personId)
    {
        if (slots == null || personId == 0)
            return 0;
        for (int i = 1; i < slots.Length; i++)
        {
            if (slots[i] == personId)
                return i;
        }
        return 0;
    }

    bool IsPersonLockedOutOfProduction(int personId, Button source)
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        bool sortie = PersonSortieCheck != null && PersonSortieCheck(personId);
        bool nursing = production != null && production.IsHospitalPerson((uint)personId);
        if (ControllerProduction.IsHospitalNurseButton(source))
        {
            if (sortie)
                return true;
            if (!nursing)
                return false;
            return production.HospitalPersonCard((uint)personId) != ControllerProduction.HospitalNurseCardIndex(source.name);
        }
        if (ControllerBattlePartyClass.IsPersonButton(source))
            return nursing;
        if (!IsProductionAssignmentButton(source))
            return false;
        return sortie;
    }

    void SelectPerson(int personId, Button source)
    {
        if (IsPersonLockedOutOfProduction(personId, source))
            return;
        SelectedPersonId = personId;
        CharacterIDTmp = 0;
        ShowAssignedPerson(personId, source);
        SetConfirmEnabled(true);
    }

    void ShowAssignedPerson(int personId, Button source)
    {
        PersonClass person = PersonClass.Find(People, personId);
        if (person == null)
            return;
        if (ImageSelectCharacter != null)
        {
            ReleasePreviewSprite();
            Sprite portrait = PersonPortraits.SpriteOf(person.Id);
            ImageSelectCharacter.preserveAspect = true;
            if (portrait != null)
            {
                ImageSelectCharacter.sprite = portrait;
                ImageSelectCharacter.color = Color.white;
            }
            else
            {
                ImageSelectCharacter.sprite = null;
                ImageSelectCharacter.color = ControllerProduction.PersonColor(person.Id);
            }
            CatalogNewMark.Apply(ImageSelectCharacter.transform, null);
            ControllerProduction.RemoveAttributeGlow(ImageSelectCharacter.transform);
            SetIdleAuraPulse(ImageSelectCharacter.transform, false);
        }
        if (IsRgbHelpButton(source))
        {
            ShowRgbCreates(person.RgbAmount(0, PersonBalance), person.RgbAmount(1, PersonBalance), person.RgbAmount(2, PersonBalance));
            SetRemoveEnabled(true);
            return;
        }
        if (IsPixelWorkerButton(source))
        {
            ShowPersonPixelStats(person, source);
            SetRemoveEnabled(true);
            return;
        }
        if (IsCharacterWorkerButton(source))
        {
            ShowPaintStats(PersonPaintPerSecond(person, source), ProducedStatRate(source, true, 0, person.Id));
            SetRemoveEnabled(true);
            return;
        }
        if (ControllerProduction.IsHospitalNurseButton(source))
        {
            ShowNurseStats(PersonNurseMilliseconds(person));
            SetRemoveEnabled(true);
            return;
        }
        TextSelectCharacter1.color = SelectStatInk;
        TextSelectCharacter2.color = SelectStatInk;
        TextSelectCharacter3.color = SelectStatInk;
        TextSelectCharacter1.text = person.Name;
        TextSelectCharacter2.text = "得意 " + person.SpecialtyText();
        TextSelectCharacter3.text = PersonChoiceText(person, source);
        SetRemoveEnabled(true);
    }

    static bool IsRgbHelpButton(Button source)
    {
        if (source == null)
            return false;
        string name = source.name;
        return name.Contains("RProductionHelpCharacter")
            || name.Contains("GProductionHelpCharacter")
            || name.Contains("BProductionHelpCharacter");
    }

    static bool IsPixelWorkerButton(Button source)
    {
        return source != null && source.name.Contains("ButtonPixelProductionCharacter");
    }

    static bool IsCharacterWorkerButton(Button source)
    {
        return source != null && source.name.Contains("ButtonCharacterProductionCharacter");
    }

    static int RgbHelpChannel(Button source)
    {
        if (source != null && source.name.Contains("GProductionHelpCharacter"))
            return 1;
        if (source != null && source.name.Contains("BProductionHelpCharacter"))
            return 2;
        return 0;
    }

    static Color RgbHelpColor(int channel)
    {
        if (channel == 1)
            return new Color(0f, 1f, 0f, 1f);
        if (channel == 2)
            return new Color(0f, 0f, 1f, 1f);
        return new Color(1f, 0f, 0f, 1f);
    }

    void ShowRgbCreates(CharacterClass character)
    {
        if (character == null || character.Stats == null || character.Stats[0] == null)
        {
            ShowRgbCreates(0, 0, 0);
            return;
        }
        ShowRgbCreates(character.Stats[0].RCreates, character.Stats[0].GCreates, character.Stats[0].BCreates);
    }

    void ShowRgbCreates(ulong r, ulong g, ulong b)
    {
        TextSelectCharacter1.text = "CreateR : " + UiNumber.Format(r);
        TextSelectCharacter1.color = RgbHelpColor(0);
        TextSelectCharacter2.text = "CreateG : " + UiNumber.Format(g);
        TextSelectCharacter2.color = RgbHelpColor(1);
        TextSelectCharacter3.text = "CreateB : " + UiNumber.Format(b);
        TextSelectCharacter3.color = RgbHelpColor(2);
    }

    void ShowRgbCreates(long r, long g, long b)
    {
        if (r < 0)
            r = 0;
        if (g < 0)
            g = 0;
        if (b < 0)
            b = 0;
        ShowRgbCreates((ulong)r, (ulong)g, (ulong)b);
    }

    string PersonChoiceText(PersonClass person, Button source)
    {
        if (PersonBalance == null || person == null)
            return "";
        if (source != null && source.name.Contains("RProductionHelpCharacter"))
            return "R " + UiNumber.Format(person.RgbAmount(0, PersonBalance)) + "/秒";
        if (source != null && source.name.Contains("GProductionHelpCharacter"))
            return "G " + UiNumber.Format(person.RgbAmount(1, PersonBalance)) + "/秒";
        if (source != null && source.name.Contains("BProductionHelpCharacter"))
            return "B " + UiNumber.Format(person.RgbAmount(2, PersonBalance)) + "/秒";
        if (source != null && source.name.Contains("ButtonPixelProductionCharacter"))
        {
            int index = ControllerProduction.ProductionSlotIndex(source.name);
            int r = CharacterClass.ColorByte(ColorProductionPixel[index].r);
            int g = CharacterClass.ColorByte(ColorProductionPixel[index].g);
            int b = CharacterClass.ColorByte(ColorProductionPixel[index].b);
            return UiNumber.Format(StillBonus.AddPixel(person.PixelAmount(r, g, b, PersonBalance))) + " px";
        }
        if (source != null && source.name.Contains("ButtonCharacterProductionCharacter"))
            return UiNumber.Format(PersonPaintPerSecond(person, source)) + "\u3000" + ProducedStatNumber(source, true, 0, person.Id);
        if (source != null && ControllerProduction.IsHospitalNurseButton(source))
        {
            ControllerProduction production = GetComponent<ControllerProduction>();
            int experience = production == null ? 0 : production.HospitalExperience(true, (uint)person.Id);
            return NurseSecondsText(HospitalMath.MillisecondsForPerson(experience));
        }
        return "バトル Lv" + person.BattleLevel.ToString();
    }

    int AssignedPerson(Button source)
    {
        if (source == null)
            return 0;
        if (source.name.StartsWith("ButtonRProductionHelpCharacter"))
            return (int)PersonIdHelpProductionR[int.Parse(source.name.Substring(source.name.Length - 1, 1))];
        if (source.name.StartsWith("ButtonGProductionHelpCharacter"))
            return (int)PersonIdHelpProductionG[int.Parse(source.name.Substring(source.name.Length - 1, 1))];
        if (source.name.StartsWith("ButtonBProductionHelpCharacter"))
            return (int)PersonIdHelpProductionB[int.Parse(source.name.Substring(source.name.Length - 1, 1))];
        if (source.name.Contains("ButtonPixelProductionCharacter"))
            return (int)PersonIdProductionPixel[ControllerProduction.ProductionSlotIndex(source.name)];
        if (source.name.Contains("ButtonCharacterProductionCharacter"))
            return (int)PersonIdProductionCharacter[ControllerProduction.ProductionSlotIndex(source.name)];
        if (ControllerProduction.IsHospitalNurseButton(source))
        {
            ControllerProduction production = GetComponent<ControllerProduction>();
            HospitalState hospital = production == null ? null : production.GetHospital();
            int card = ControllerProduction.HospitalNurseCardIndex(source.name);
            if (hospital == null || card < 1)
                return 0;
            return (int)hospital.PersonOnBed(card * 2 - 1);
        }
        return 0;
    }

    void CreateTab(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction click)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(280f, 56f);
        rect.anchoredPosition = position;
        buttonObject.GetComponent<Image>().color = new Color(0.75f, 0.78f, 0.84f, 1f);
        Button tab = buttonObject.GetComponent<Button>();
        if (click != null)
            tab.onClick.AddListener(click);
        GameAudio.BindUi(tab);
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 28;
        text.color = new Color(0.1f, 0.1f, 0.12f, 1f);
    }

    void FillSortedCharacterButtons(Button source, bool warnIfUsedInOtherProduction, bool shareOnly)
    {
        ApplySelectListColumns();
        List<int> ids = new List<int>();
        if (shareOnly)
        {
            ImportedCharacters.ForEach(character =>
            {
                if (!ShareStageBoard.IsOwnCharacter(character))
                    return;
                ids.Add((int)character.ID);
            });
        }
        else
        {
            for (int indexCharacter = 0; indexCharacter < Constants.CHARACTERS_ALL_NUM + 1; indexCharacter++)
            {
                if (CanListBuiltIn(indexCharacter))
                    ids.Add(indexCharacter);
            }
            ImportedCharacters.ForEach(character =>
            {
                if (character == null || character.OwnedNumMax == 0)
                    return;
                ids.Add((int)character.ID);
            });
            ShareStageLibrary.ForEachCompanion(character =>
            {
                if (character == null || character.OwnedNumMax == 0)
                    return;
                ids.Add((int)character.ID);
            });
        }
        CharacterSelectSortChoice choice = CurrentSortChoice(source);
        ids.Sort((left, right) => CompareSelectCharacters(left, right, source, choice));
        for (int i = 0; i < ids.Count; i++)
            CreateCharacterButton(ids[i], source, warnIfUsedInOtherProduction);
    }

    CharacterSelectSortChoice CurrentSortChoice(Button source)
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        int colorSlot = production == null ? 1 : production.ActivePixelColorSlot();
        if (production == null || production.SelectSort == null)
            return CharacterSelectSortSave.DefaultOfSource(source);
        return production.SelectSort.Get(source, colorSlot);
    }

    int CompareSelectCharacters(int leftId, int rightId, Button source, CharacterSelectSortChoice choice)
    {
        CharacterClass left = ImportedCharacters.FindAny(CharactersAll, (uint)leftId);
        CharacterClass right = ImportedCharacters.FindAny(CharactersAll, (uint)rightId);
        long leftValue = SortValue(left, source, choice == null ? 0 : choice.Key);
        long rightValue = SortValue(right, source, choice == null ? 0 : choice.Key);
        int order = leftValue.CompareTo(rightValue);
        if (choice != null && !choice.Ascending)
            order = -order;
        if (order != 0)
            return order;
        return leftId.CompareTo(rightId);
    }

    long SortValue(CharacterClass character, Button source, int key)
    {
        if (character == null)
            return 0;
        if (key == (int)CharacterSelectSortKey.Attribute)
            return AttributeSortOrder(character.CharacterType);
        if (key == (int)CharacterSelectSortKey.Size)
            return character.Size;
        if (key == (int)CharacterSelectSortKey.Level)
            return character.Level > (ulong)long.MaxValue ? long.MaxValue : (long)character.Level;
        if (key == (int)CharacterSelectSortKey.CreateR || key == (int)CharacterSelectSortKey.CreateG || key == (int)CharacterSelectSortKey.CreateB)
            return CreateSortValue(character, key);
        if (key == (int)CharacterSelectSortKey.PixelPerSec)
            return PixelPerSecSortValue(character, source);
        if (key == (int)CharacterSelectSortKey.Owned)
            return character.OwnedNumCur > (ulong)long.MaxValue ? long.MaxValue : (long)character.OwnedNumCur;
        if (key == (int)CharacterSelectSortKey.Fusion)
            return character.FusionCount > (ulong)long.MaxValue ? long.MaxValue : (long)character.FusionCount;
        if (character.Stats == null || character.Stats[0] == null)
            return key == (int)CharacterSelectSortKey.Id ? character.ID : 0;
        if (key == (int)CharacterSelectSortKey.Hp)
            return (long)character.Stats[0].HPMax;
        if (key == (int)CharacterSelectSortKey.Atk)
            return (long)character.Stats[0].ATK;
        if (key == (int)CharacterSelectSortKey.Def)
            return (long)character.Stats[0].DEF;
        if (key == (int)CharacterSelectSortKey.Luk)
            return (long)character.Stats[0].LUC;
        if (key == (int)CharacterSelectSortKey.Spd)
            return character.Stats[0].SPD;
        return character.ID;
    }

    void AppendSortCaption(GameObject buttonObject, CharacterClass character, Button source)
    {
        if (buttonObject == null || character == null || source == null)
            return;
        CharacterSelectSortChoice choice = CurrentSortChoice(source);
        int key = choice == null ? (int)CharacterSelectSortKey.Id : choice.Key;
        if (SortCaptionAlreadyShown(source, key))
            return;
        Text label = SelectCaption(buttonObject);
        if (label == null)
            return;
        string line = SortGenreName(key, source) + ": " + SortCaptionValue(character, source, key);
        if (key == (int)CharacterSelectSortKey.Attribute && character.Whereabouts != Place.Battle)
        {
            string hex = ColorUtility.ToHtmlStringRGB(AttributeInk(character.CharacterType));
            line = "<color=#" + hex + ">" + line + "</color>";
        }
        if (string.IsNullOrEmpty(label.text))
            label.text = line;
        else
            label.text = label.text + "\n" + line;
        label.supportRichText = true;
    }

    static bool SortCaptionAlreadyShown(Button source, int key)
    {
        if (source == null || string.IsNullOrEmpty(source.name))
            return false;
        string name = source.name;
        if (name.StartsWith("ButtonRProductionHelpCharacter"))
            return key == (int)CharacterSelectSortKey.CreateR;
        if (name.StartsWith("ButtonGProductionHelpCharacter"))
            return key == (int)CharacterSelectSortKey.CreateG;
        if (name.StartsWith("ButtonBProductionHelpCharacter"))
            return key == (int)CharacterSelectSortKey.CreateB;
        if (name.Contains("ButtonPixelProductionCharacter") || name.Contains("ButtonCharacterProductionCharacter"))
            return key == (int)CharacterSelectSortKey.PixelPerSec;
        if (ControllerBattlePartyClass.IsCellButton(source))
            return key == (int)CharacterSelectSortKey.Level
                || key == (int)CharacterSelectSortKey.Hp
                || key == (int)CharacterSelectSortKey.Atk;
        return false;
    }

    static string SortGenreName(int key, Button source)
    {
        if (key == (int)CharacterSelectSortKey.Level)
            return "Lv";
        if (key == (int)CharacterSelectSortKey.Fusion)
            return "合成";
        if (key == (int)CharacterSelectSortKey.CreateR)
            return "R";
        if (key == (int)CharacterSelectSortKey.CreateG)
            return "G";
        if (key == (int)CharacterSelectSortKey.CreateB)
            return "B";
        if (key == (int)CharacterSelectSortKey.PixelPerSec)
            return "px/s";
        for (int i = 0; i < SortGenreKeys.Length; i++)
        {
            if (SortGenreKeys[i] == key)
                return SortGenreLabels[i];
        }
        return "ID";
    }

    string SortCaptionValue(CharacterClass character, Button source, int key)
    {
        if (key == (int)CharacterSelectSortKey.Attribute)
            return AttributeKanji(character.CharacterType);
        return UiNumber.Format(SortValue(character, source, key));
    }

    static string AttributeRichText(CharacterType type)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(AttributeInk(type)) + ">" + AttributeKanji(type) + "</color>";
    }

    static string AttributeKanji(CharacterType type)
    {
        if (type == CharacterType.Fire)
            return "火";
        if (type == CharacterType.Grass)
            return "草";
        if (type == CharacterType.Water)
            return "水";
        if (type == CharacterType.Dark)
            return "闇";
        if (type == CharacterType.Light)
            return "光";
        return "無";
    }

    static Color AttributeInk(CharacterType type)
    {
        if (type == CharacterType.Fire)
            return new Color(1f, 0.28f, 0.18f, 1f);
        if (type == CharacterType.Grass)
            return new Color(0.25f, 0.9f, 0.32f, 1f);
        if (type == CharacterType.Water)
            return new Color(0.35f, 0.62f, 1f, 1f);
        if (type == CharacterType.Dark)
            return new Color(0.78f, 0.4f, 1f, 1f);
        if (type == CharacterType.Light)
            return new Color(1f, 0.9f, 0.28f, 1f);
        return new Color(0.86f, 0.86f, 0.9f, 1f);
    }

    // 属性の昇順。火、草、水、闇、光。無属性はその後ろ。
    static int AttributeSortOrder(CharacterType type)
    {
        if (type == CharacterType.Fire)
            return 0;
        if (type == CharacterType.Grass)
            return 1;
        if (type == CharacterType.Water)
            return 2;
        if (type == CharacterType.Dark)
            return 3;
        if (type == CharacterType.Light)
            return 4;
        return 5;
    }

    long CreateSortValue(CharacterClass character, int key)
    {
        if (character.Stats == null || character.Stats[0] == null)
            return 0;
        if (key == (int)CharacterSelectSortKey.CreateG)
            return (long)character.Stats[0].GCreates;
        if (key == (int)CharacterSelectSortKey.CreateB)
            return (long)character.Stats[0].BCreates;
        return (long)character.Stats[0].RCreates;
    }

    long PixelPerSecSortValue(CharacterClass character, Button source)
    {
        if (source != null && source.name.Contains("ButtonPixelProductionCharacter") && ColorProductionPixel != null)
        {
            int index = ControllerProduction.ProductionSlotIndex(source.name);
            if (index >= 0 && index < ColorProductionPixel.Length)
            {
                Color color = ColorProductionPixel[index];
                long create = StillBonus.AddPixel(character.GetCreatePixels(
                    (ushort)CharacterClass.ColorByte(color.r),
                    (ushort)CharacterClass.ColorByte(color.g),
                    (ushort)CharacterClass.ColorByte(color.b)));
                int spd = character.Stats != null && character.Stats[0] != null ? character.Stats[0].SPD : 0;
                return PixelOutput(color, spd, create);
            }
        }
        return character.PixelsPerCycle();
    }

    void ShowSortBar()
    {
        EnsureSortBar();
        if (_sortBar == null)
            return;
        CloseSortGenreList();
        _sortBar.SetActive(true);
        LayoutSortBar();
        PaintSortBar();
    }

    void HideSortBar()
    {
        CloseSortGenreList();
        if (_sortBar != null)
            _sortBar.SetActive(false);
    }

    void EnsureSortBar()
    {
        if (_sortBar != null)
            return;
        Transform panel = FindSelectPanel();
        if (panel == null)
            return;
        _sortBar = new GameObject("CharacterSelectSortBar", typeof(RectTransform));
        _sortBar.transform.SetParent(panel, false);
        RectTransform bar = _sortBar.GetComponent<RectTransform>();
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.one;
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = Vector2.zero;
        Image barImage = _sortBar.AddComponent<Image>();
        barImage.color = new Color(0f, 0f, 0f, 0f);
        barImage.raycastTarget = false;

        _sortGenreLeft = CreateSortButton(_sortBar.transform, "ButtonSelectSortGenreLeft", "ID", () => ToggleSortGenreList(true));
        _sortGenreRight = CreateSortButton(_sortBar.transform, "ButtonSelectSortGenreRight", "ID", () => ToggleSortGenreList(false));
        _sortOrderLeft = CreateSortButton(_sortBar.transform, "ButtonSelectSortOrderLeft", "昇順", ToggleSortOrder);
        _sortOrderRight = CreateSortButton(_sortBar.transform, "ButtonSelectSortOrderRight", "昇順", ToggleSortOrder);

        _sortGenreDismiss = new GameObject("CharacterSelectSortDismiss", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        _sortGenreDismiss.transform.SetParent(_sortBar.transform, false);
        RectTransform dismissRect = _sortGenreDismiss.GetComponent<RectTransform>();
        dismissRect.anchorMin = Vector2.zero;
        dismissRect.anchorMax = Vector2.one;
        dismissRect.offsetMin = Vector2.zero;
        dismissRect.offsetMax = Vector2.zero;
        Image dismissImage = _sortGenreDismiss.GetComponent<Image>();
        dismissImage.color = new Color(0f, 0f, 0f, 0.01f);
        Button dismiss = _sortGenreDismiss.GetComponent<Button>();
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(CloseSortGenreList);

        _sortGenreList = new GameObject("CharacterSelectSortGenreList", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _sortGenreList.transform.SetParent(_sortBar.transform, false);
        Image listImage = _sortGenreList.GetComponent<Image>();
        listImage.color = new Color(0.08f, 0.09f, 0.11f, 0.96f);
        for (int i = 0; i < SortGenreLabels.Length; i++)
        {
            int key = SortGenreKeys[i];
            _sortGenreChoices[i] = CreateSortButton(_sortGenreList.transform, "ButtonSelectSortGenre" + i.ToString(), SortGenreLabels[i], () => ChooseSortKey(key));
        }
        CloseSortGenreList();
        _sortBar.SetActive(false);
    }

    Button CreateSortButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction click)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.GetComponent<Image>();
        image.color = Color.white;
        Button button = buttonObject.GetComponent<Button>();
        button.onClick.AddListener(click);
        GameAudio.BindUi(button);
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);
        Text text = textObject.AddComponent<Text>();
        Font font = TextSelectCharacter1 != null ? TextSelectCharacter1.font : null;
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.font = font;
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 26;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = 28;
        text.color = Color.white;
        text.raycastTarget = false;
        return button;
    }

    void LayoutSortBar()
    {
        if (_sortBar == null)
            return;
        Canvas.ForceUpdateCanvases();
        RectTransform panel = FindSelectPanel() as RectTransform;
        if (panel == null)
            return;
        Rect leftColumn;
        Rect rightColumn;
        float buttonHeight;
        if (!TrySortColumn(panel, true, out leftColumn, out buttonHeight))
            leftColumn = new Rect(panel.rect.xMin + 8f, panel.rect.yMin + 12f, 120f, buttonHeight);
        if (!TrySortColumn(panel, false, out rightColumn, out buttonHeight))
            rightColumn = new Rect(panel.rect.xMax - 128f, panel.rect.yMin + 12f, 120f, buttonHeight);

        float gap = 10f;
        float height = buttonHeight;
        float floor = panel.rect.yMin + 12f;
        float ceiling = Mathf.Min(leftColumn.yMin, rightColumn.yMin) - gap;
        float room = ceiling - floor;
        if (room < 40f)
            room = 40f;
        if (height * 2f + gap > room)
            height = (room - gap) * 0.5f;
        if (height < 36f)
            height = 36f;

        PlaceColumnButton(_sortOrderLeft, leftColumn.xMin, floor, leftColumn.width, height);
        PlaceColumnButton(_sortGenreLeft, leftColumn.xMin, floor + height + gap, leftColumn.width, height);
        PlaceColumnButton(_sortOrderRight, rightColumn.xMin, floor, rightColumn.width, height);
        PlaceColumnButton(_sortGenreRight, rightColumn.xMin, floor + height + gap, rightColumn.width, height);
        _sortBar.transform.SetAsLastSibling();
        if (_sortGenreList != null && _sortGenreList.activeSelf)
            LayoutSortGenreList(_sortGenreList.transform.parent == _sortBar.transform && _sortGenreFromLeft);
    }

    bool _sortGenreFromLeft = true;

    bool TrySortColumn(RectTransform panel, bool left, out Rect column, out float buttonHeight)
    {
        column = new Rect();
        buttonHeight = 72f;
        RectTransform sample = FindColumnSample(panel, left);
        if (sample == null)
            return false;
        Vector3[] corners = new Vector3[4];
        sample.GetWorldCorners(corners);
        Vector3 bottomLeft = panel.InverseTransformPoint(corners[0]);
        Vector3 topRight = panel.InverseTransformPoint(corners[2]);
        float width = topRight.x - bottomLeft.x;
        float height = topRight.y - bottomLeft.y;
        if (width < 8f || height < 8f)
            return false;
        buttonHeight = height;
        column = new Rect(bottomLeft.x, bottomLeft.y, width, height);
        return true;
    }

    RectTransform FindColumnSample(RectTransform panel, bool left)
    {
        string preferred = left ? "ButtonRemoveLeft" : "ButtonRemoveRight";
        GameObject found = GameObject.Find(preferred);
        if (found != null && found.transform.IsChildOf(panel))
            return found.transform as RectTransform;

        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        RectTransform best = null;
        float bestX = left ? float.MaxValue : float.MinValue;
        float mid = panel.rect.center.x;
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !button.gameObject.activeInHierarchy)
                continue;
            if (_sortBar != null && button.transform.IsChildOf(_sortBar.transform))
                continue;
            Text label = button.GetComponentInChildren<Text>();
            if (label == null || (label.text != "Remove" && label.text != "Back" && label.text != "Select"))
                continue;
            RectTransform rect = button.transform as RectTransform;
            if (rect == null)
                continue;
            Vector3 center = panel.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            if (left && center.x >= mid)
                continue;
            if (!left && center.x <= mid)
                continue;
            if (left && center.x < bestX)
            {
                bestX = center.x;
                best = rect;
            }
            else if (!left && center.x > bestX)
            {
                bestX = center.x;
                best = rect;
            }
        }
        return best;
    }

    void PlaceColumnButton(Button button, float x, float y, float width, float height)
    {
        if (button == null)
            return;
        RectTransform panel = FindSelectPanel() as RectTransform;
        RectTransform rect = button.transform as RectTransform;
        if (panel == null || rect == null)
            return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        float centerX = x + width * 0.5f - panel.rect.center.x;
        float centerY = y + height * 0.5f - panel.rect.center.y;
        rect.anchoredPosition = new Vector2(centerX, centerY);
    }

    void PaintSortBar()
    {
        CharacterSelectSortChoice choice = CurrentSortChoice(_selectSource);
        int key = choice == null ? 0 : choice.Key;
        if (key < 0 || key >= SortGenreShortLabels.Length)
            key = 0;
        string genre = SortGenreShortLabel(key, _selectSource);
        string order = choice != null && !choice.Ascending ? "降順" : "昇順";
        RefreshSortGenreLabels();
        SetSortButtonLabel(_sortGenreLeft, genre);
        SetSortButtonLabel(_sortGenreRight, genre);
        SetSortButtonLabel(_sortOrderLeft, order);
        SetSortButtonLabel(_sortOrderRight, order);
        StyleSortChrome(_sortGenreLeft);
        StyleSortChrome(_sortGenreRight);
        StyleSortChrome(_sortOrderLeft);
        StyleSortChrome(_sortOrderRight);
        for (int i = 0; i < _sortGenreChoices.Length; i++)
        {
            StyleSortChrome(_sortGenreChoices[i]);
        }
    }

    void RefreshSortGenreLabels()
    {
        for (int i = 0; i < _sortGenreChoices.Length; i++)
        {
            if (_sortGenreChoices[i] == null)
                continue;
            string label = SortGenreLabels[i];
            if (SortGenreKeys[i] == (int)CharacterSelectSortKey.PixelPerSec && IsCharacterProductionSort(_selectSource))
                label = "PixelSpeed";
            SetSortButtonLabel(_sortGenreChoices[i], label);
        }
    }

    static string SortGenreShortLabel(int key, Button source)
    {
        if (key == (int)CharacterSelectSortKey.PixelPerSec && IsCharacterProductionSort(source))
            return "PixelSpeed";
        if (key < 0 || key >= SortGenreShortLabels.Length)
            return "ID";
        return SortGenreShortLabels[key];
    }

    static bool IsCharacterProductionSort(Button source)
    {
        if (source == null || string.IsNullOrEmpty(source.name))
            return false;
        return source.name.Contains("ButtonCharacterProductionCharacter")
            || source.name.Contains("ButtonCharacterProducedCharacter");
    }

    void SetSortButtonLabel(Button button, string text)
    {
        if (button == null)
            return;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.text = text;
    }

    void StyleSortChrome(Button button)
    {
        if (button == null)
            return;
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production != null)
            production.StyleOverlayChromeButton(button);
    }

    void ToggleSortGenreList(bool fromLeft)
    {
        if (_sortGenreList != null && _sortGenreList.activeSelf && _sortGenreFromLeft == fromLeft)
        {
            CloseSortGenreList();
            return;
        }
        _sortGenreFromLeft = fromLeft;
        if (_sortGenreDismiss != null)
            _sortGenreDismiss.SetActive(true);
        if (_sortGenreList != null)
            _sortGenreList.SetActive(true);
        LayoutSortGenreList(fromLeft);
        PaintSortBar();
        if (_sortGenreDismiss != null)
            _sortGenreDismiss.transform.SetAsLastSibling();
        if (_sortGenreList != null)
            _sortGenreList.transform.SetAsLastSibling();
    }

    void CloseSortGenreList()
    {
        if (_sortGenreList != null)
            _sortGenreList.SetActive(false);
        if (_sortGenreDismiss != null)
            _sortGenreDismiss.SetActive(false);
    }

    void LayoutSortGenreList(bool fromLeft)
    {
        if (_sortGenreList == null)
            return;
        RectTransform panel = FindSelectPanel() as RectTransform;
        Button anchor = fromLeft ? _sortGenreLeft : _sortGenreRight;
        if (panel == null || anchor == null)
            return;
        RectTransform anchorRect = anchor.transform as RectTransform;
        Vector3[] corners = new Vector3[4];
        anchorRect.GetWorldCorners(corners);
        Vector3 bottomLeft = panel.InverseTransformPoint(corners[0]);
        Vector3 topRight = panel.InverseTransformPoint(corners[2]);
        float row = 92f;
        float width = Mathf.Max(anchorRect.rect.width, 150f) * 1.3f;
        float maxWidth = panel.rect.width - 16f;
        if (maxWidth > 80f && width > maxWidth)
            width = maxWidth;
        float maxHeight = panel.rect.height - 16f;
        if (maxHeight < row + 8f)
            maxHeight = row + 8f;
        if (row * SortGenreLabels.Length + 8f > maxHeight)
            row = (maxHeight - 8f) / SortGenreLabels.Length;
        float height = row * SortGenreLabels.Length + 8f;
        float x = fromLeft ? topRight.x + 8f : bottomLeft.x - width - 8f;
        float y = bottomLeft.y;
        if (y + height > panel.rect.yMax - 8f)
            y = panel.rect.yMax - 8f - height;
        if (y < panel.rect.yMin + 8f)
            y = panel.rect.yMin + 8f;
        if (x < panel.rect.xMin + 8f)
            x = panel.rect.xMin + 8f;
        if (x + width > panel.rect.xMax - 8f)
            x = panel.rect.xMax - 8f - width;

        RectTransform list = _sortGenreList.transform as RectTransform;
        list.anchorMin = new Vector2(0.5f, 0.5f);
        list.anchorMax = new Vector2(0.5f, 0.5f);
        list.pivot = new Vector2(0.5f, 0.5f);
        list.sizeDelta = new Vector2(width, height);
        list.anchoredPosition = new Vector2(x + width * 0.5f - panel.rect.center.x, y + height * 0.5f - panel.rect.center.y);
        for (int i = 0; i < _sortGenreChoices.Length; i++)
        {
            if (_sortGenreChoices[i] == null)
                continue;
            RectTransform choice = _sortGenreChoices[i].transform as RectTransform;
            choice.anchorMin = new Vector2(0f, 1f);
            choice.anchorMax = new Vector2(1f, 1f);
            choice.pivot = new Vector2(0.5f, 1f);
            choice.offsetMin = new Vector2(4f, choice.offsetMin.y);
            choice.offsetMax = new Vector2(-4f, choice.offsetMax.y);
            choice.sizeDelta = new Vector2(-8f, row - 8f);
            Text choiceText = _sortGenreChoices[i].GetComponentInChildren<Text>();
            if (choiceText != null)
            {
                choiceText.resizeTextMaxSize = 40;
                choiceText.fontSize = 32;
            }
            choice.anchoredPosition = new Vector2(0f, -4f - i * row);
        }
    }

    void ChooseSortKey(int key)
    {
        SaveCurrentSort(key, CurrentSortChoice(_selectSource).Ascending);
        CloseSortGenreList();
        RebuildSortedList();
    }

    void ToggleSortOrder()
    {
        CharacterSelectSortChoice choice = CurrentSortChoice(_selectSource);
        SaveCurrentSort(choice.Key, !choice.Ascending);
        CloseSortGenreList();
        RebuildSortedList();
    }

    void SaveCurrentSort(int key, bool ascending)
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (production == null)
            return;
        if (production.SelectSort == null)
            production.SelectSort = new CharacterSelectSortSave();
        production.SelectSort.Set(_selectSource, production.ActivePixelColorSlot(), key, ascending);
        production.SaveGame();
    }

    void RebuildSortedList()
    {
        if (_selectSource == null)
            return;
        ClearCharacterList();
        bool share = ShareStageBoard.IsCell(_selectSource);
        bool battle = ControllerBattlePartyClass.IsCellButton(_selectSource);
        FillSortedCharacterButtons(_selectSource, !share && !battle, share);
        PaintSortBar();
        Transform list = FindCharacterList();
        ScrollRect scroll = list != null ? list.GetComponentInParent<ScrollRect>() : null;
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
    }

    Transform FindCharacterList()
    {
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("SelectCharacter");
        for (int i = 0; i < tagged.Length; i++)
        {
            if (tagged[i].name == "ContentCharacterList")
                return tagged[i].transform;
        }
        return null;
    }

    void ClearCharacterList()
    {
        Transform list = FindCharacterList();
        if (list == null)
            return;
        for (int i = list.childCount - 1; i >= 0; i--)
            Destroy(list.GetChild(i).gameObject);
        ReleaseListSprites();
    }

    void ShowCharacterPreview(uint id)
    {
        if (ImageSelectCharacter == null)
            return;
        CharacterClass character = ImportedCharacters.FindAny(CharactersAll, id);
        if (character == null || character.ImageTexture2D == null)
        {
            ReleasePreviewSprite();
            ControllerProduction.RemoveAttributeGlow(ImageSelectCharacter.transform);
            CatalogNewMark.Apply(ImageSelectCharacter.transform, null);
            return;
        }
        ReleasePreviewSprite();
        _previewSprite = Sprite.Create(character.ImageTexture2D, new Rect(0f, 0f, character.Size, character.Size), new Vector2(0.5f, 0.5f));
        ControllerProduction.MarkRuntime(_previewSprite);
        ImageSelectCharacter.sprite = _previewSprite;
        ImageSelectCharacter.color = Color.white;
        CatalogNewMark.Apply(ImageSelectCharacter.transform, character);
        ApplyAttributeAura(ImageSelectCharacter.transform, character);
    }

    void ReleasePreviewSprite()
    {
        if (_previewSprite == null)
            return;
        if (ImageSelectCharacter != null && ImageSelectCharacter.sprite == _previewSprite)
            ImageSelectCharacter.sprite = null;
        ControllerProduction.DestroyRuntime(_previewSprite);
        _previewSprite = null;
    }

    void ReleaseListSprites()
    {
        for (int i = 0; i < _listSprites.Count; i++)
        {
            if (_listSprites[i] != null)
                ControllerProduction.DestroyRuntime(_listSprites[i]);
        }
        _listSprites.Clear();
    }

    void SetConfirmEnabled(bool enabled)
    {
        SetNamedButtons(enabled, "ButtonConfirmSelectLeft", "ButtonConfirmSelectRight");
    }

    void SetRemoveEnabled(bool enabled)
    {
        SetNamedButtons(enabled, "ButtonRemoveLeft", "ButtonRemoveRight");
    }

    void SetNamedButtons(bool enabled, string left, string right)
    {
        GameObject[] tagged = GameObject.FindGameObjectsWithTag("SelectCharacter");
        for (int i = 0; i < tagged.Length; i++)
        {
            if (tagged[i].name != left && tagged[i].name != right)
                continue;
            Button button = tagged[i].GetComponent<Button>();
            if (button != null)
                button.interactable = enabled;
        }
        ApplySelectCharacterChromeStyle();
    }

    void ApplySelectCharacterUiStyle()
    {
        Transform panel = FindSelectPanel();
        ControllerProduction production = GetComponent<ControllerProduction>();
        if (panel != null)
        {
            if (production != null)
                production.PaintOverlayBoard(panel.gameObject);
            else
            {
                Image background = panel.GetComponent<Image>();
                if (background != null)
                    background.color = ControllerProduction.OverlayBoardColor;
            }
        }

        ClearSelectStatPlate();
        ApplySelectCharacterChromeStyle();
        StyleSelectBackButtons(production, panel);
        if (_characterTab != null || _personTab != null || _workerToggle != null || FindWorkerToggle() != null)
            PaintWorkerTabs(_showingCharacters);
    }

    // CreateR などの裏の白い板を消し、パネルの灰色が透けるようにする
    void ClearSelectStatPlate()
    {
        ClearLightPlateBehind(TextSelectCharacter1 != null ? TextSelectCharacter1.transform : null);
        ClearLightPlateBehind(TextSelectCharacter2 != null ? TextSelectCharacter2.transform : null);
        ClearLightPlateBehind(TextSelectCharacter3 != null ? TextSelectCharacter3.transform : null);
        if (ImageSelectCharacter != null)
            ClearLightPlateBehind(ImageSelectCharacter.transform);
    }

    void ClearLightPlateBehind(Transform start)
    {
        if (start == null)
            return;
        Transform node = start;
        while (node != null && node.name != "PanelSelectCharacter")
        {
            Image image = node.GetComponent<Image>();
            if (image != null
                && node.GetComponent<Button>() == null
                && image != ImageSelectCharacter)
            {
                Color color = image.color;
                if (color.a > 0.01f && color.r > 0.35f && color.g > 0.35f && color.b > 0.35f)
                    image.color = new Color(color.r, color.g, color.b, 0f);
            }
            node = node.parent;
        }
    }

    void ApplySelectCharacterChromeStyle()
    {
        ControllerProduction production = GetComponent<ControllerProduction>();
        StyleNamedSelectChrome(production, "ButtonConfirmSelectLeft");
        StyleNamedSelectChrome(production, "ButtonConfirmSelectRight");
        StyleNamedSelectChrome(production, "ButtonRemoveLeft");
        StyleNamedSelectChrome(production, "ButtonRemoveRight");
    }

    static void StyleNamedSelectChrome(ControllerProduction production, string name)
    {
        GameObject found = GameObject.Find(name);
        if (found == null)
            return;
        Button button = found.GetComponent<Button>();
        if (button == null || production == null)
            return;
        production.StyleOverlayChromeButton(button);
    }

    static void StyleSelectBackButtons(ControllerProduction production, Transform panel)
    {
        if (production == null)
            return;
        GameObject named = GameObject.Find("ButtonBackSelectCharacter");
        if (named != null)
        {
            Button button = named.GetComponent<Button>();
            if (button != null)
                production.StyleOverlayChromeButton(button);
        }

        if (panel == null)
            return;
        Text[] texts = panel.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || (text.text != "Back" && text.text != "戻る"))
                continue;
            Button button = text.GetComponentInParent<Button>();
            if (button == null)
                continue;
            if (ControllerProduction.IsUnderNamed(button.transform, "ContentCharacterList"))
                continue;
            production.StyleOverlayChromeButton(button);
        }
    }
}

// 何も担当していないキャラのオーラ。中心から拡大せず、外形の外側へ一回り広げて戻す。
public class IdleAuraPulse : MonoBehaviour
{
    const float Period = 0.8f;

    static readonly Dictionary<int, Sprite> WideRings = new Dictionary<int, Sprite>();

    RectTransform _glow;
    Image _glowImage;
    RectTransform _ring;
    Image _ringImage;
    Color _ringColor = Color.white;

    public static void ReleaseWide(Sprite rest)
    {
        if (rest == null)
            return;
        int key = rest.GetInstanceID();
        Sprite wide;
        if (!WideRings.TryGetValue(key, out wide))
            return;
        WideRings.Remove(key);
        if (wide == null)
            return;
        Texture texture = wide.texture;
        ControllerProduction.DestroyRuntime(wide);
        if (texture != null)
            ControllerProduction.DestroyRuntime(texture);
    }

    public void Bind(RectTransform glow)
    {
        _glow = glow;
        _glowImage = glow != null ? glow.GetComponent<Image>() : null;
        if (_glow != null)
            _glow.localScale = Vector3.one;
        EnsureRing();
    }

    void OnDisable()
    {
        if (_glow != null)
            _glow.localScale = Vector3.one;
        if (_ring != null)
            _ring.gameObject.SetActive(false);
    }

    void Update()
    {
        if (_glow == null || _ringImage == null)
            return;
        float wave = Mathf.PingPong(Time.unscaledTime / (Period * 0.5f), 1f);
        Color color = _ringColor;
        color.a = _ringColor.a * wave;
        _ringImage.color = color;
        if (!_ring.gameObject.activeSelf)
            _ring.gameObject.SetActive(true);
    }

    void EnsureRing()
    {
        if (_glow == null || _glowImage == null || _glowImage.sprite == null)
            return;
        Sprite ringSprite = WideRing(_glowImage.sprite);
        if (ringSprite == null)
            return;

        Transform host = _glow.parent;
        Transform existing = host != null ? host.Find("AttributeGlowWide") : null;
        if (existing == null)
        {
            GameObject obj = new GameObject("AttributeGlowWide", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(host, false);
            existing = obj.transform;
        }
        _ring = existing as RectTransform;
        _ringImage = existing.GetComponent<Image>();
        if (_ring == null || _ringImage == null)
            return;

        _ringImage.raycastTarget = false;
        _ringImage.type = Image.Type.Simple;
        _ringImage.preserveAspect = false;
        _ringImage.sprite = ringSprite;
        _ringColor = _glowImage.color;
        Color hidden = _ringColor;
        hidden.a = 0f;
        _ringImage.color = hidden;

        float extraX = -_glow.anchorMin.x;
        float extraY = -_glow.anchorMin.y;
        if (extraX < 0f)
            extraX = 0f;
        if (extraY < 0f)
            extraY = 0f;
        float restW = _glowImage.sprite.rect.width;
        float restH = _glowImage.sprite.rect.height;
        float padX = restW > 0f ? (ringSprite.rect.width - restW) * 0.5f / restW * (1f + extraX * 2f) : 0f;
        float padY = restH > 0f ? (ringSprite.rect.height - restH) * 0.5f / restH * (1f + extraY * 2f) : 0f;
        _ring.anchorMin = new Vector2(-extraX - padX, -extraY - padY);
        _ring.anchorMax = new Vector2(1f + extraX + padX, 1f + extraY + padY);
        _ring.offsetMin = Vector2.zero;
        _ring.offsetMax = Vector2.zero;
        _ring.pivot = new Vector2(0.5f, 0.5f);
        _ring.localScale = Vector3.one;
        _ring.SetAsFirstSibling();
        _glow.SetSiblingIndex(1);
        _ring.gameObject.SetActive(true);
    }

    static Sprite WideRing(Sprite rest)
    {
        if (rest == null || rest.texture == null)
            return null;
        int key = rest.GetInstanceID();
        Sprite cached;
        if (WideRings.TryGetValue(key, out cached) && cached != null)
            return cached;

        Texture2D source = rest.texture as Texture2D;
        if (source == null)
            return null;
        Color32[] pixels;
        try
        {
            pixels = source.GetPixels32();
        }
        catch
        {
            return null;
        }
        int w = source.width;
        int h = source.height;
        if (pixels == null || w < 1 || h < 1 || pixels.Length < w * h)
            return null;

        int extra = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(w, h) * 0.14f), 8, 16);
        int ow = w + extra * 2;
        int oh = h + extra * 2;
        Color32[] ring = new Color32[ow * oh];
        for (int y = 0; y < oh; y++)
        {
            int sy = y - extra;
            for (int x = 0; x < ow; x++)
            {
                int sx = x - extra;
                if (sx >= 0 && sy >= 0 && sx < w && sy < h && pixels[sy * w + sx].a > 0)
                    continue;
                float best = extra + 1f;
                int x0 = sx - extra;
                if (x0 < 0)
                    x0 = 0;
                int x1 = sx + extra;
                if (x1 > w - 1)
                    x1 = w - 1;
                int y0 = sy - extra;
                if (y0 < 0)
                    y0 = 0;
                int y1 = sy + extra;
                if (y1 > h - 1)
                    y1 = h - 1;
                for (int yy = y0; yy <= y1; yy++)
                {
                    int row = yy * w;
                    int dy = yy - sy;
                    if (dy < 0)
                        dy = -dy;
                    for (int xx = x0; xx <= x1; xx++)
                    {
                        if (pixels[row + xx].a == 0)
                            continue;
                        int dx = xx - sx;
                        if (dx < 0)
                            dx = -dx;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist < best)
                            best = dist;
                    }
                }
                if (best > extra || best <= 0f)
                    continue;
                float t = best / extra;
                if (t > 1f)
                    t = 1f;
                float fade = 1f - t;
                fade = fade * fade;
                byte alpha = (byte)Mathf.RoundToInt(fade * 255f);
                if (alpha == 0)
                    continue;
                ring[y * ow + x] = new Color32(255, 255, 255, alpha);
            }
        }

        Texture2D texture = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixels32(ring);
        texture.Apply(false, false);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, ow, oh), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        ControllerProduction.MarkRuntime(sprite);
        ControllerProduction.MarkRuntime(texture);
        WideRings[key] = sprite;
        return sprite;
    }
}

