using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
//using OpenCvSharp;

using System.IO;

using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public enum Trigger {User, Update};

static class Constants
{
    public const int CHARACTERS_ALL_NUM = 37;
    public const int CHARACTERS_HELP_PRODUCTION_NUM = 3;
    public const int PRODUCTION_SLOT_MAX = 255;
    public const int PRODUCTION_SLOT_INITIAL = 3;
    public const int QUEST_PRODUCTION_SLOT_REWARD = 3;
    public const int AD_PRODUCTION_SLOT_BASE = 1;
    public const int IMPORT_CHARACTER_CAP_INITIAL = 3;
    public const int CHARACTERS_PRODUCTION_PIXEL_NUM = PRODUCTION_SLOT_MAX;
    public const int CHARACTERS_PRODUCTION_CHARACTER_NUM = PRODUCTION_SLOT_MAX;
    public const int BATTLE_PARTY_SET_NUM = 5;
    public const int BATTLE_FORMATION_SIZE = 3;
    public const int BATTLE_STAGE_NUM = 6;
    public const int BATTLE_STAGE_GALLERY = 7;
    public const int BATTLE_STAGE_SHARED = 8;
    // 一度に挑戦する幅。100階クリアで次の100階が開く。
    public const int BATTLE_STAGE_FLOOR_MAX = 100;
    public const int BATTLE_STAGE_FLOOR_STEP = 10;
    // ギャラリー以外の到達上限。1〜100、101〜200、201〜300。
    public const int BATTLE_STAGE_FLOOR_CAP = 300;
    public const int BATTLE_PERSON_SLOT_NUM = 3;
}

public class ConsumePixelClass
{
    public Color PixelColor;
    public uint ToBeCurConsumePixelsNum;
    public uint CurConsumePixelsNum;

    public ConsumePixelClass(Color argPixelColor, uint argToBeCurConsumePixelsNum, uint argCurConsumePixelsNum)
    {
        PixelColor = argPixelColor;
        ToBeCurConsumePixelsNum = argToBeCurConsumePixelsNum;
        CurConsumePixelsNum = argCurConsumePixelsNum;
    }
}

//生産画面のコントロール
public class ControllerProduction : MonoBehaviour
{
    [SerializeField] EventSystem eventSystem;
    // 起動中のスタート画面の背景。未設定のときは暗い画面だけ出す。
    [SerializeField] Sprite StartBackground;

    StartScreen _startScreen;
    bool _bootReady;
    float _nextStartScreenPaint;

    ModelProduction ModelProduction;
    ControllerCharacterSelectClass ControllerCharacterSelect;
    ControllerBattlePartyClass ControllerBattleParty;
    ControllerBattleStageClass ControllerBattleStage;
    ControllerBattleClass ControllerBattle;
    MessageDirector _messages;
    BondState _bond = new BondState();
    bool _bondBusy;
    bool _bondCatching;
    long _bondShownMinute = -1;
    bool _messageUnsaved;
    bool _messageDirtyUi;
    bool _messageRefreshing;
    bool _saving;
    bool _saveAgain;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    string _saveMeasureReason;
#endif
    ControllerCatalogClass ControllerCatalog;
    ControllerFusionClass ControllerFusion;
    ControllerImportCharacterClass ControllerImport;
    GameObject PanelCatalog;
    GameObject PanelFusion;
    GameObject PanelImport;
    ControllerHospitalClass ControllerHospital;
    GameObject PanelHospital;
    ControllerEnhanceClass ControllerEnhance;
    GameObject PanelEnhance;
    ControllerShopClass ControllerShop;
    GameObject PanelShop;
    public readonly ShopState Shop = new ShopState();
    public readonly GachaState Gacha = new GachaState();
    public readonly StillState Stills = new StillState();
    public readonly DailyQuestState DailyQuests = new DailyQuestState();
    ControllerGachaClass ControllerGacha;
    GameObject PanelGacha;
    readonly EnhanceProgress Enhance = new EnhanceProgress();
    readonly int[] PixelSpeedTapCounts = new int[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    Button ButtonEnhance;
    readonly HospitalState Hospital = new HospitalState();
    public readonly IdleRewardState Idle = new IdleRewardState();
    public readonly StoryState Story = new StoryState();
    IdleRewardBoard _idleBoard;
    bool _hospitalBusy;
    readonly List<GameObject> SelectScenePage1Buttons = new List<GameObject>();
    readonly List<GameObject> SelectScenePage2Buttons = new List<GameObject>();
    int SelectScenePage;
    int FirstPageSceneFontSize;
    Button ButtonSelectScenePagePrev;
    Button ButtonSelectScenePageNext;
    Image[] CharacterStopPixelFills;
    Transform PixelProductionSceneButton;
    Transform RgbProductionSceneButton;
    float CharacterStopPixelSize = 30f;
    readonly int[] PixelAlertKeys = new int[3];
    int PixelAlertCount;
    GameObject CatalogSceneButton;
    Image CatalogBadge;
    Text CatalogBadgeText;
    Image CatalogArrowBadge;
    Text CatalogArrowBadgeText;
    static Sprite CatalogBadgeCircle;
    GameObject ButtonImportCharacter;
    Button ButtonImport;
    Button ButtonFusion;
    Button ButtonHospital;
    BattleBalanceConfig BattleBalance = BattleBalanceConfig.CreateDefault();
    Dictionary<int, int> ItemCounts = new Dictionary<int, int>();
    bool EnmusubiArmed;
    bool SaveBlocked;
    bool SaveFailureNotified;
    GameObject SaveNotice;
    GameObject AdFailNotice;
    CanvasGroup AdFailNoticeGroup;
    Text _adFailNoticeText;
    float _adFailNoticeLeft;

    static ControllerProduction _productionUiOwner;
    bool _productionUiCacheValid;
    bool _productionUiCacheHasPixelList;
    bool _productionUiCacheHasCharacterList;
    readonly GameObject[] _pixelProductionRows = new GameObject[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Button[] _pixelWorkerButtons = new Button[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Button[] _pixelSkillBarButtons = new Button[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly List<GameObject>[] _pixelProductionRowMatches = new List<GameObject>[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Button[] _characterWorkerButtons = new Button[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly int[] _characterViewIndices = new int[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly RawImage[] _characterProgressImages = new RawImage[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Transform[] _characterConsumeContents = new Transform[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Transform[] _characterConsumeScrollViews = new Transform[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Transform[] _characterSpeedUpButtons = new Transform[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly Transform[] _characterSpeedDownButtons = new Transform[Constants.PRODUCTION_SLOT_MAX + 1];
    readonly bool[] _characterConsumeTapWired = new bool[Constants.PRODUCTION_SLOT_MAX + 1];
    int _characterViewCount;
    readonly Dictionary<string, List<Button>> _namedButtons = new Dictionary<string, List<Button>>();
    readonly Dictionary<int, Text[]> _consumePixelRowTexts = new Dictionary<int, Text[]>();
    readonly Dictionary<int, PixelListCardStyle> _pixelListCardStyles = new Dictionary<int, PixelListCardStyle>();

    struct PixelListCardStyle
    {
        public GameObject Card;
        public Image Chip;
        public Color Color;
    }

    CharacterClass[] CharactersAll = new CharacterClass[Constants.CHARACTERS_ALL_NUM + 1];

    uint[] CharactersIDHelpProductionR = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] CharactersIDHelpProductionG = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] CharactersIDHelpProductionB = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];

    uint[] CharactersIDProductionPixel = new uint[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    Color[] ColorProductionPixel = new Color[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    ushort[,] ProgressProductionPixel = new ushort[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1, 3 + 1];
    //途中の生産で実際に消費したRGB。キャラを替えても進捗は残し、色を変えたときだけここを還元する
    ulong[,] SpentProductionPixel = new ulong[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1, 3 + 1];
    //bool[,] WarningLackRGB = new bool[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1, 3 + 1];

    uint[] CharactersIDProductionCharacter = new uint[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
    uint[] CharactersIDProducedCharacter = new uint[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
    // [セット1..5, x1..3, y1..3]。0は空き。セットをまたいだ同じキャラは許可する
    uint[,,] BattlePartyCharacterIds = new uint[Constants.BATTLE_PARTY_SET_NUM + 1, Constants.BATTLE_FORMATION_SIZE + 1, Constants.BATTLE_FORMATION_SIZE + 1];
    PersonClass[] People = PersonClass.CreateRoster();
    PersonBalanceConfig PersonBalance = PersonBalanceConfig.CreateDefault();
    uint[] PersonIdHelpProductionR = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] PersonIdHelpProductionG = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] PersonIdHelpProductionB = new uint[Constants.CHARACTERS_HELP_PRODUCTION_NUM + 1];
    uint[] PersonIdProductionPixel = new uint[Constants.CHARACTERS_PRODUCTION_PIXEL_NUM + 1];
    uint[] PersonIdProductionCharacter = new uint[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
    uint[,] BattlePartyPersonIds = new uint[Constants.BATTLE_PARTY_SET_NUM + 1, Constants.BATTLE_PERSON_SLOT_NUM + 1];
    int ActiveBattlePartySet = 0;
    int ActiveBattleStage = 0;
    int ActiveBattleFloorFrom = 0;
    int ActiveBattleFloorTo = 0;
    // いま戦っている階。0 は範囲の最初から。クリア直後の保存は次の階
    int ActiveBattleFloor = 0;
    // 1, 2, 4。8は広告で30分だけ。16はショップ課金。出撃が終わっても残す。上限は BattleSpeedCap
    int BattleSpeed = 1;
    int BattleSpeedCap = 4;
    // 速度ボタンを一度でも押した。未操作のあいだ、ボタンを点滅させて誘導する。
    bool BattleSpeedTouched;
    // 8倍速の残り時間。ミリ秒。戦闘で8倍にしているあいだだけ減る。0は未解放。
    long BattleSpeed8RemainMs;
    float _battleSpeed8Fraction;
    bool _battleSpeed8Dirty;
    float _battleSpeed8SaveWait;
    // バトル取得経験値2倍の残り時間。ミリ秒。アプリ起動中は常に減る。キャラのレベル経験だけ。
    long ExpBoost2RemainMs;
    float _expBoost2Fraction;
    bool _expBoost2Dirty;
    float _expBoost2SaveWait;
    bool AdWatchConfirm = true;
    // バトルが終わったあと、バトルのステージ画面を開く。OFF のときは RGB 生産へ戻る
    bool ReturnToBattleStage = true;
    // バトルログの代わりに、攻撃を受ける列のステータスを出す。最初は前列
    bool ShowBattleFrontStatus = true;
    // ステージ1の50階をクリアすると使える。出撃が終わっても残す
    bool BattleRepeat;
    int ClearedBattleStage = 0;
    //ステージごとの最高クリア階。0は未クリア。開始階はこの直後の10階区切りまで
    int[] ClearedBattleFloor = new int[Constants.BATTLE_STAGE_GALLERY + 1];
    readonly ChallengeProgress Challenges = new ChallengeProgress();
    bool _challengeDirty;
    bool _challengeTimeDirty;
    int _challengeAwardStage;
    int _challengeAwardRange;
    List<bool[,]> ProgressTextureProductionCharacter = new List<bool[,]>();//[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
    List<ConsumePixelClass>[] ConsumePixelsProductionCharacter = new List<ConsumePixelClass>[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
    Texture[] ProductionCharacterViewTexture = new Texture[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];

    //現在の全ピクセルの個数。基本9値は 9×9×9、それ以外は例外色。
    readonly global::PixelStock _pixels = new global::PixelStock();

    //現在のRGB値
    ulong CurR = 0;
    ulong CurG = 0;
    ulong CurB = 0;
    [SerializeField] Text TextR;
    [SerializeField] Text TextG;
    [SerializeField] Text TextB;
    [SerializeField] Slider SliderR;
    [SerializeField] Slider SliderG;
    [SerializeField] Slider SliderB;
    [SerializeField] Image ImageAttentionR;
    [SerializeField] Image ImageAttentionG;
    [SerializeField] Image ImageAttentionB;

    //最大値
    ulong MaxR = 1024;
    ulong MaxG = 1024;
    ulong MaxB = 1024;

    //最大値を上げるコスト
    ulong CostMaxRUp = 512;
    ulong CostMaxGUp = 512;
    ulong CostMaxBUp = 512;
    [SerializeField] Text TextCostMaxRUp;
    [SerializeField] Text TextCostMaxGUp;
    [SerializeField] Text TextCostMaxBUp;
    [SerializeField] Slider SliderCostMaxRUp;
    [SerializeField] Slider SliderCostMaxGUp;
    [SerializeField] Slider SliderCostMaxBUp;

    [SerializeField] Button ButtonMaxRUp;
    [SerializeField] Button ButtonMaxGUp;
    [SerializeField] Button ButtonMaxBUp;


    // 増加値の基礎（＋UPで上がる）。クエストのタップブーストは RgbTapBoostPermille 側。
    ulong IncreaseValueR = 1;
    ulong IncreaseValueG = 1;
    ulong IncreaseValueB = 1;
    // 1000 = x1.0。クエスト報酬のたびに約1.1倍。実タップ = 基礎 × これ / 1000。
    ulong RgbTapBoostPermille = 1000;
    [SerializeField] Text TextIncreaseValueRLeft;
    [SerializeField] Text TextIncreaseValueRRight;
    [SerializeField] Text TextIncreaseValueGLeft;
    [SerializeField] Text TextIncreaseValueGRight;
    [SerializeField] Text TextIncreaseValueBLeft;
    [SerializeField] Text TextIncreaseValueBRight;

    //増加値を上げるコスト
    ulong CostIncreaseValueRUp = 16;
    ulong CostIncreaseValueGUp = 16;
    ulong CostIncreaseValueBUp = 16;
    [SerializeField] Text TextCostIncreaseValueRUp;
    [SerializeField] Text TextCostIncreaseValueGUp;
    [SerializeField] Text TextCostIncreaseValueBUp;
    [SerializeField] Slider SliderCostIncreaseValueRUp;
    [SerializeField] Slider SliderCostIncreaseValueGUp;
    [SerializeField] Slider SliderCostIncreaseValueBUp;

    [SerializeField] Button ButtonIncreaseValueRUp;
    [SerializeField] Button ButtonIncreaseValueGUp;
    [SerializeField] Button ButtonIncreaseValueBUp;

    // 0=RGB 1=GBR 2=BRG。左上のボタンには、次に切り替わる3文字を出す。
    static readonly string[] RgbRowOrderNames = { "RGB", "GBR", "BRG" };
    int RgbRowOrder;
    public CharacterSelectSortSave SelectSort = new CharacterSelectSortSave();
    Text RgbOrderButtonLabel;


    //ピクセル生産のクリック時の進捗数
    ushort UserProductionPixelNum = 10;
    readonly ProductionSlotState Slots = new ProductionSlotState();
    readonly QuestSave Quests = new QuestSave();
    bool _adBusy;

    //シーンパネル
    [SerializeField] GameObject PanelRGBProduction;

    [SerializeField] GameObject PanelPixelProduction;
    byte[] PixelListPage = new byte[3 + 1];

    [SerializeField] GameObject PanelCharacterProduction;

    [SerializeField] GameObject PanelBattleParty;

    [SerializeField] GameObject PanelBattleStage;

    //キャラクターセレクトパネル
    [SerializeField] GameObject PanelSelectCharacter;

    //カラーセレクトパネル
    [SerializeField] GameObject PanelSelectColor;

    [SerializeField] GameObject PanelSelectColorMethod;

    [SerializeField] GameObject PanelSelectColorMethodRGBNum;
    [SerializeField] InputField InputFieldSpecificationNumR;
    [SerializeField] InputField InputFieldSpecificationNumG;
    [SerializeField] InputField InputFieldSpecificationNumB;

    [SerializeField] GameObject PanelSelectColorMethodCharacter;

    [SerializeField] Image ImageSpecificationColorR;
    [SerializeField] Image ImageSpecificationColorG;
    [SerializeField] Image ImageSpecificationColorB;



    //TODO:グローバルなtmp変数はバグの温床だと分かってるけどどうしたものか...
    Button ButtonCharacterTmp = null;
    Button ButtonColorTmp = null;
    Color ColorTmp = new Color(0.0f, 0.0f, 0.0f, 1.0f);
    bool SpecificationRgbUpdating;

    class ShortColorNeed
    {
        public int R;
        public int G;
        public int B;
        public uint AlertId;
        public readonly uint[] Characters = new uint[ShortColorFaceMax];
        public int Count;
    }

    const float ColorMethodGap = 40f;
    const float ColorMethodTopLift = 80f;
    const int ShortColorColumns = 2;
    const int ShortColorFaceMax = 6;
    const float ShortColorCardHeight = 150f;
    const float ShortColorGridGap = 18f;
    readonly List<ShortColorNeed> ShortColorNeeds = new List<ShortColorNeed>();
    readonly List<RectTransform> ColorMethodChoiceButtons = new List<RectTransform>();
    RectTransform ShortColorListRoot;
    ScrollRect ShortColorScroll;
    RectTransform ShortColorListContent;
    string ShortColorListSignature;
    bool ShortColorListSuppressed;
    Font ShortColorListFont;
    Sprite ShortColorPlateSprite;
    Image.Type ShortColorPlateType;



    void Awake()
    {
        _productionUiOwner = this;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LogCurPixelsAllocation();
#endif
        if (StartBackground == null)
            StartBackground = LoadTitleStillSprite("始まりの春");
        _startScreen = StartScreen.Open(StartBackground);
    }

    void OnDestroy()
    {
        if (_productionUiOwner == this)
            _productionUiOwner = null;
    }

    static Sprite LoadTitleStillSprite(string stillName)
    {
        if (string.IsNullOrEmpty(stillName))
            return null;
        string fileName = stillName + ".png";
        byte[] bytes = null;
#if UNITY_EDITOR
        string editor = Path.Combine(Application.dataPath, "Images", "TitleStill", fileName);
        if (File.Exists(editor))
            bytes = File.ReadAllBytes(editor);
#endif
        if (bytes == null)
        {
            string persistent = Path.Combine(Application.persistentDataPath, "TitleStill", fileName);
            if (File.Exists(persistent))
                bytes = File.ReadAllBytes(persistent);
        }
        if (bytes == null)
        {
            string streaming = Path.Combine(Application.streamingAssetsPath, "TitleStill", fileName);
            if (File.Exists(streaming))
                bytes = File.ReadAllBytes(streaming);
        }
        if (bytes == null || bytes.Length == 0)
            return null;
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes))
        {
            Destroy(texture);
            return null;
        }
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // PixelStock が確保した 9×9×9 を、Awake の時点で実測する。
    void LogCurPixelsAllocation()
    {
        if (_pixels == null)
            return;
        int axis = _pixels.PaletteAxisLength;
        int elements = _pixels.PaletteElements;
        long paletteBytes = _pixels.PaletteBytes;
        int exceptions = _pixels.ExceptionCount;
        int entryBytes = _pixels.ExceptionEntryBytes;
        long estimatedBytes = _pixels.EstimatedBytes;
        long realtimeMs = (long)Math.Round(Time.realtimeSinceStartupAsDouble * 1000.0);
        Debug.Log("[PixelMeasure] Allocation: dimensions=" + axis.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + "x" + axis.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + "x" + axis.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", elements=" + elements.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", elementType=UInt64"
            + ", bytes=" + paletteBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", exceptionCount=" + exceptions.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", exceptionEntryBytes=" + entryBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", estimatedBytes=" + estimatedBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", observedAt=Awake"
            + ", realtimeMs=" + realtimeMs.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
#endif

    // 読み込みの途中で画面を描き直して、Loading の点を進める。
    IEnumerator PaceStartScreen()
    {
        _nextStartScreenPaint = Time.realtimeSinceStartup + 0.05f;
        yield return null;
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    // Start is called before the first frame update
    IEnumerator Start()
    {
        yield return null;
        _nextStartScreenPaint = Time.realtimeSinceStartup + 0.05f;
        Debug.Log("==================== [LOG 1] Start 始まったよ！ ====================");
        EnsureScreenGradient();
        EnsureBattleStandby();
        _messages = new MessageDirector(this);

#if UNITY_EDITOR
        {


            {
                // 3x3 の Texture2D を作成
                Texture2D testImageTex = new Texture2D(3, 3, TextureFormat.RGBA32, false);

                // ピクセル色のセット (Colorは 0.0f ～ 1.0f で指定)
                testImageTex.SetPixel(0, 0, new Color(0.0f, 0.0f, 0.0f));
                testImageTex.SetPixel(1, 0, new Color(0.5f, 0.0f, 0.0f));
                testImageTex.SetPixel(2, 0, new Color(1.0f, 0.0f, 0.0f));

                testImageTex.SetPixel(0, 1, new Color(0.0f, 0.0f, 0.0f));
                testImageTex.SetPixel(1, 1, new Color(0.0f, 0.5f, 0.0f));
                testImageTex.SetPixel(2, 1, new Color(0.0f, 1.0f, 0.0f));

                testImageTex.SetPixel(0, 2, new Color(0.0f, 0.0f, 0.0f));
                testImageTex.SetPixel(1, 2, new Color(0.0f, 0.0f, 0.5f));
                testImageTex.SetPixel(2, 2, new Color(0.0f, 0.0f, 1.0f));

                // 変更を適用
                testImageTex.Apply();

                // PNGに変換して保存
                byte[] pngData = testImageTex.EncodeToPNG();
                string savePath = System.IO.Path.Combine(Application.persistentDataPath, "TestImage99.png");
                System.IO.File.WriteAllBytes(savePath, pngData);
            }
        }
#endif

        Debug.Log("ControllerProduction Begin");
#if UNITY_EDITOR || UNITY_ANDROID
        AdService.Begin();
#endif
        AdService.PlaybackFailed -= ShowAdPlaybackFailed;
        AdService.PlaybackFailed += ShowAdPlaybackFailed;

        ControllerCharacterSelect = GetComponent<ControllerCharacterSelectClass>();

        PersonBalance.PosterizeLevels = GameConfig.GRADATION_LEVELS;
        ControllerCharacterSelect.Initialize(ref CharactersAll,
                                             ref ColorProductionPixel,
                                             ref CharactersIDHelpProductionR, ref CharactersIDHelpProductionG, ref CharactersIDHelpProductionB,
                                             ref CharactersIDProductionPixel,
                                             ref CharactersIDProductionCharacter, ref CharactersIDProducedCharacter,
                                             ref PersonIdHelpProductionR, ref PersonIdHelpProductionG, ref PersonIdHelpProductionB,
                                             ref PersonIdProductionPixel, ref PersonIdProductionCharacter,
                                             People, PersonBalance);
        ControllerCharacterSelect.SetPersonSortieCheck(IsPersonSortieing);

        ControllerBattleParty = GetComponent<ControllerBattlePartyClass>();
        ControllerBattleParty.Initialize(ref CharactersAll, this);

        ControllerBattleStage = GetComponent<ControllerBattleStageClass>();
        if (ControllerBattleStage != null)
            ControllerBattleStage.Initialize(ref CharactersAll, this);
                                                 
        ModelProduction = GetComponent<ModelProduction>();



        for (int i = 0; i < Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1; i++)
        {
            ProgressTextureProductionCharacter.Add(null);
            ConsumePixelsProductionCharacter[i] = new List<ConsumePixelClass>();
        }

        // ② MakeFile が完全に終わるまで、ここで待機する！
        yield return StartCoroutine(MakeFile());
        yield return PaceStartScreen();
        Debug.Log("==================== [LOG 3] MakeFile 終わったよ！ ====================");

        //画面回転固定
        //縦
        Screen.autorotateToPortrait = true;
        //上下反転
        Screen.autorotateToPortraitUpsideDown = true;
        //左
        Screen.autorotateToLandscapeLeft = false;
        //右
        Screen.autorotateToLandscapeRight = false;

        //キャラ生成
        Debug.Log("キャラ生成");
        for (int i = 0; i < Constants.CHARACTERS_ALL_NUM + 1; i++)
        {
            CharactersAll[i] = new CharacterClass();
        }
        yield return PaceStartScreen();

        // 1. スマホ内の保存パスを表示
        string testPath = Application.persistentDataPath + "/Character/RedSlime8.png";
        Debug.Log("【CHECK1】画像のパス: " + testPath);

        // 2. スマホの中に実際に画像ファイルが存在しているかチェック
        bool isExist = System.IO.File.Exists(testPath);
        Debug.Log("【CHECK2】ファイルは存在するか？ : " + isExist);

        // 3. 画像ファイルを読めたかチェック（ImagegUtilityなどを使っている場所の前後に書く）
        Texture2D tex = ImagegUtility.ReadPng("RedSlime8.png"); // ※実際の読み込み処理のコード
        Debug.Log("【CHECK3】テクスチャ読み込み結果 : " + (tex != null ? "成功！" : "失敗（null）"));


        //IDと配列番号を一致させる、0は初期値のままで
        //ImportedCharacters.FindAny(CharactersAll, (uint)(1)).MakeCharacter(Resources.Load("Character/RedSlime8", typeof(Texture2D)) as Texture2D, 1, "LittleRedSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(1)).MakeCharacter(Application.dataPath + "/Resources/Character/RedSlime8", 1, "LittleRedSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(1)).MakeCharacter("Character/RedSlime8", 1, "LittleRedSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(1)).MakeCharacter(Application.dataPath + "/Resources/" + "Character/RedSlime8" + ".png", 1, "LittleRedSlime");
        string acceptedVersion;
        bool acceptedSave = TryRestoreSave(out acceptedVersion);
        yield return PaceStartScreen();
        if (ClearedBattleStage < 0 || ClearedBattleStage > Constants.BATTLE_STAGE_NUM)
            ClearedBattleStage = 0;
        NormalizeClearedBattleFloors();
        ApplyCharacterLevelCap();
        ApplyFusionCountCap();
        Enhance.ClampToCaps(CharacterLevelCapInt());
        bool rebuildImages = acceptedSave
            && !string.IsNullOrEmpty(acceptedVersion)
            && SaveClass.IsOlderThan(acceptedVersion, GameConfig.ImageDataVersion);

        //ImportedCharacters.FindAny(CharactersAll, (uint)(32)).MakeCharacter(Application.persistentDataPath + "/Character/wanwan" + ".png", 32, "wanwan");

        //ImportedCharacters.FindAny(CharactersAll, (uint)(1)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/RedSlime8", typeof(Texture2D)) as Texture2D, 1, "LittleRedSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(2)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/GreenSlime8", typeof(Texture2D)) as Texture2D, 2, "LittleGreenSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(3)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/BlueSlime8", typeof(Texture2D)) as Texture2D, 3, "LittleBlueSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(4)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/WhiteSlime8", typeof(Texture2D)) as Texture2D, 4, "LittleWhiteSlime");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(5)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/RBlackCat8", typeof(Texture2D)) as Texture2D, 5, "LittleRBlackCat");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(8)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/WhiteCat8", typeof(Texture2D)) as Texture2D, 8, "LittleWhiteCat");
        //ImportedCharacters.FindAny(CharactersAll, (uint)(32)).MakeCharacter(Resources.Load(Application.streamingAssetsPath + "/Character/wanwan", typeof(Texture2D)) as Texture2D, 32, "wanwan");

        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
        {
            if (ImportedCharacters.FindAny(CharactersAll, (uint)(i)) != null && ImportedCharacters.FindAny(CharactersAll, (uint)(i)).ID != 0)
                ImportedCharacters.FindAny(CharactersAll, (uint)(i)).RecalculateBaseStats(BattleBalance);
        }
        ImportedCharacters.Restore(BattleBalance);
        ShareStageLibrary.Restore(BattleBalance);

        if (ActiveBattlePartySet == 0 || !IsKnownBattleStage(ActiveBattleStage))
            ActiveBattleStage = 0;
        if (ActiveBattlePartySet == 0 || !IsSortieFloorRange(ActiveBattleStage, ActiveBattleFloorFrom, ActiveBattleFloorTo))
        {
            ActiveBattleFloorFrom = 0;
            ActiveBattleFloorTo = 0;
        }
        DropFormerStarterOwnership(acceptedVersion);
        RetireUnusedTestMonsters();
        if (acceptedSave && SaveClass.IsOlderThan(acceptedVersion, "0.0.6"))
            SaveGame();
        EnsureQuestDefaults();
        ApplyStillBonuses();
        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
        {
            if (CharactersAll[i] != null)
                CharactersAll[i].EnsureStock();
        }
        NormalizePersonAssignments();
        ReleasePeopleFromProduction(ActiveBattlePartySet);
        SeedPixelSpendFromProgress();

        if (rebuildImages)
        {
            Debug.Log("セーブの版が古いので、減色画像を作り直す");
            yield return RebuildNormalizedImages();
        }

        for (int i = 1; i <= Slots.CharacterSlots; i++)
        {
            //生産者がいなくても、作る対象がいればシルエットを出す
            if (CharactersIDProducedCharacter[i] == 0)
                continue;

            if (rebuildImages || ProgressTextureProductionCharacter[i] == null)
                InitProgressProductionCharacterWithoutReduction(i);
        }

        if (rebuildImages)
            SaveGame();

        UpdateProductionCharacterScene();

        //UIの更新
        UpdateRGBProductionScene();

        // --- 起動時にスライダーの最大値を階調数（GameConfig.GRADATION_LEVELS）に合わせる処理 ---
        // ヒエラルキーの構造（PrefabPixelListPageR ➔ SliderPixelListPageR）に合わせて安全に取得します
        Slider sliderR = GameObject.Find("PrefabPixelListPageR")?.transform.Find("SliderPixelListPageR")?.GetComponent<Slider>();
        if (sliderR != null) sliderR.maxValue = Mathf.RoundToInt(GameConfig.GRADATION_LEVELS / 3f)-1;

        Slider sliderG = GameObject.Find("PrefabPixelListPageG")?.transform.Find("SliderPixelListPageG")?.GetComponent<Slider>();
        if (sliderG != null) sliderG.maxValue = Mathf.RoundToInt(GameConfig.GRADATION_LEVELS / 3f)-1;

        Slider sliderB = GameObject.Find("PrefabPixelListPageB")?.transform.Find("SliderPixelListPageB")?.GetComponent<Slider>();
        if (sliderB != null) sliderB.maxValue = GameConfig.GRADATION_LEVELS;

        ControllerBattle = GetComponent<ControllerBattleClass>();
        if (ControllerBattle == null)
            ControllerBattle = gameObject.AddComponent<ControllerBattleClass>();
        ControllerBattle.Initialize(this);
        ControllerBattle.ApplySavedSpeed(BattleSpeed);

        ControllerCatalog = GetComponent<ControllerCatalogClass>();
        if (ControllerCatalog == null)
            ControllerCatalog = gameObject.AddComponent<ControllerCatalogClass>();
        if (PanelRGBProduction != null)
        {
            ControllerCatalog.Initialize(this, PanelRGBProduction);
            PanelCatalog = ControllerCatalog.Panel;
            if (PanelCatalog != null)
                NotShowPanel(PanelCatalog);
        }
        WireCatalogButton();

        ControllerFusion = GetComponent<ControllerFusionClass>();
        if (ControllerFusion == null)
            ControllerFusion = gameObject.AddComponent<ControllerFusionClass>();
        if (PanelRGBProduction != null)
        {
            ControllerFusion.Initialize(this, PanelRGBProduction);
            PanelFusion = ControllerFusion.Panel;
            if (PanelFusion != null)
                NotShowPanel(PanelFusion);
        }
        WireFusionButton();

        ControllerImport = GetComponent<ControllerImportCharacterClass>();
        if (ControllerImport == null)
            ControllerImport = gameObject.AddComponent<ControllerImportCharacterClass>();
        if (PanelRGBProduction != null)
        {
            ControllerImport.Initialize(this, PanelRGBProduction);
            PanelImport = ControllerImport.Panel;
            if (PanelImport != null)
                NotShowPanel(PanelImport);
        }
        MoveBattlePartyButtonIntoStage();
        if (PanelRGBProduction != null)
        {
            ControllerHospital = GetComponent<ControllerHospitalClass>();
            if (ControllerHospital == null)
                ControllerHospital = gameObject.AddComponent<ControllerHospitalClass>();
            ControllerHospital.Initialize(this, PanelRGBProduction);
            PanelHospital = ControllerHospital.Panel;
            if (PanelHospital != null)
                NotShowPanel(PanelHospital);
        }
        if (PanelRGBProduction != null)
        {
            ControllerEnhance = GetComponent<ControllerEnhanceClass>();
            if (ControllerEnhance == null)
                ControllerEnhance = gameObject.AddComponent<ControllerEnhanceClass>();
            ControllerEnhance.Initialize(this, PanelRGBProduction);
            PanelEnhance = ControllerEnhance.Panel;
            if (PanelEnhance != null)
                NotShowPanel(PanelEnhance);
        }
        if (PanelRGBProduction != null)
        {
            ControllerShop = GetComponent<ControllerShopClass>();
            if (ControllerShop == null)
                ControllerShop = gameObject.AddComponent<ControllerShopClass>();
            ControllerShop.Initialize(this, PanelRGBProduction);
            PanelShop = ControllerShop.Panel;
            if (PanelShop != null)
                NotShowPanel(PanelShop);
        }
        if (PanelRGBProduction != null)
        {
            ControllerGacha = GetComponent<ControllerGachaClass>();
            if (ControllerGacha == null)
                ControllerGacha = gameObject.AddComponent<ControllerGachaClass>();
            ControllerGacha.Initialize(this, PanelRGBProduction);
            PanelGacha = ControllerGacha.Panel;
            if (PanelGacha != null)
                NotShowPanel(PanelGacha);
        }
        WireEnhanceButton();
        WireShopButton();
        WireGachaButton();
        WireSelectScenePages();
        if (Shop.NoteLoginToday())
            SaveGame();
        if (EnsureDailyQuests())
            SaveGame();
        ApplyMainFeatureLocks();
        ApplyAcademyToAllCharacters();
        if (ControllerBattle != null)
            ControllerBattle.BringQuestForward();
        if (Story != null && Story.CatchUp(this))
            _messageUnsaved = true;
        if (Story != null)
            SyncStoryPageMails();
        RefreshMessages();
        SaveMessagesIfNeeded();
        if (ControllerBattle != null)
        {
            ControllerBattle.RefreshMessageButton();
            ControllerBattle.ArmMessageNotify();
        }

        PushButtonSelectSceneRGBProduction();
        if (ControllerBattle != null)
            ControllerBattle.Hide();
        RefreshCharacterStopPixels();
        FinishIdleLoad();

        _autosaveElapsed = 0f;
        _autosaveReady = true;
        GameAudio.Ensure();
        GameAudio.BindAllButtons();
        Debug.Log("ControllerProduction End");
        if (_startScreen != null)
        {
            _startScreen.ShowStart();
            while (!_startScreen.Pressed)
                yield return null;
            _startScreen.Close();
        }
        _bootReady = true;
        ResumeSortie();
        RefreshBattleStandby();
        if (ControllerBattle != null)
            ControllerBattle.TryPlayOpening();
    }

    // Update is called once per frame
    private float TimeOut = 1;
    private float TimeElapsed = 0;
    int _idleProductionPhase;
    const float AutosaveInterval = 180f;
    float _autosaveElapsed;
    bool _autosaveReady;
    struct PendingRgbFx
    {
        public string ButtonName;
        public bool Hop;
        public Color Tint;
        public ulong Amount;
    }
    readonly List<PendingRgbFx> _pendingRgbFx = new List<PendingRgbFx>(9);
    Action<int, ulong, bool> _onRgbSlot;
    string _rgbFxPrefix;
    Color _rgbFxTint;
    void Update()
    {
        AdService.Tick(Time.unscaledDeltaTime);
        if (!_bootReady)
            return;
        TickExpBoost2(Time.unscaledDeltaTime);
        TickAdFailNotice();
        AdvanceHospital(false);
        if (_autosaveReady)
        {
            _autosaveElapsed += Time.unscaledDeltaTime;
            if (_autosaveElapsed >= AutosaveInterval)
            {
                _autosaveElapsed = 0f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _saveMeasureReason = "AutoSave";
#endif
                SaveGame();
            }
        }

        BlinkZeroOwnedWorkers();
        BlinkPixelAttention();
        TimeElapsed += Time.deltaTime;

        if (TimeElapsed >= TimeOut)
        {
            TimeElapsed = 0;
            CatchUpBond();
            RefreshBondClock();
            // 放置制限中は量を落とさず、3サイクルに1回だけ生産を進める。
            if (Idle != null && Idle.Limited)
            {
                _idleProductionPhase++;
                if (_idleProductionPhase < IdleRewardState.ProductionSlowDivisor)
                {
                    CharacterWorkerFx.SetProgressClock(TimeElapsed, TimeOut);
                    return;
                }
                _idleProductionPhase = 0;
            }
            else
                _idleProductionPhase = 0;
            CharacterWorkerFx.NoteProgressTick();
            if (_onRgbSlot == null)
                _onRgbSlot = NoteRgbSlot;
            _pendingRgbFx.Clear();

            bool autoProduced = false;

            //Rの生産
            _rgbFxPrefix = "ButtonRProductionHelpCharacter";
            _rgbFxTint = RgbProduceFx.ChannelColor(0);
            ulong beforeR = CurR;
            ulong IncreaseValueRHelp = RgbSlotOutput(PersonIdHelpProductionR, CharactersIDHelpProductionR, 0, _onRgbSlot);
            GainRgb(ref CurR, MaxR, AddUlong(AddUlong(IncreaseValueRHelp, EnhanceAutoAmount(EnhanceSkillId.AutoR)), StillBonus.RgbAuto()), 0);
            if (CurR > beforeR)
                autoProduced = true;
            UpdateRGBProductionOneColor(CurR, MaxR, TextR, SliderR, IncreaseValueR, CostIncreaseValueRUp, TextIncreaseValueRLeft, TextIncreaseValueRRight, TextCostIncreaseValueRUp, SliderCostIncreaseValueRUp, ButtonIncreaseValueRUp, CostMaxRUp, TextCostMaxRUp, SliderCostMaxRUp, ButtonMaxRUp);

            //Gの生産
            _rgbFxPrefix = "ButtonGProductionHelpCharacter";
            _rgbFxTint = RgbProduceFx.ChannelColor(1);
            ulong beforeG = CurG;
            ulong IncreaseValueGHelp = RgbSlotOutput(PersonIdHelpProductionG, CharactersIDHelpProductionG, 1, _onRgbSlot);
            GainRgb(ref CurG, MaxG, AddUlong(AddUlong(IncreaseValueGHelp, EnhanceAutoAmount(EnhanceSkillId.AutoG)), StillBonus.RgbAuto()), 1);
            if (CurG > beforeG)
                autoProduced = true;
            UpdateRGBProductionOneColor(CurG, MaxG, TextG, SliderG, IncreaseValueG, CostIncreaseValueGUp, TextIncreaseValueGLeft, TextIncreaseValueGRight, TextCostIncreaseValueGUp, SliderCostIncreaseValueGUp, ButtonIncreaseValueGUp, CostMaxGUp, TextCostMaxGUp, SliderCostMaxGUp, ButtonMaxGUp);

            //Bの生産
            _rgbFxPrefix = "ButtonBProductionHelpCharacter";
            _rgbFxTint = RgbProduceFx.ChannelColor(2);
            ulong beforeB = CurB;
            ulong IncreaseValueBHelp = RgbSlotOutput(PersonIdHelpProductionB, CharactersIDHelpProductionB, 2, _onRgbSlot);
            GainRgb(ref CurB, MaxB, AddUlong(AddUlong(IncreaseValueBHelp, EnhanceAutoAmount(EnhanceSkillId.AutoB)), StillBonus.RgbAuto()), 2);
            if (CurB > beforeB)
                autoProduced = true;
            UpdateRGBProductionOneColor(CurB, MaxB, TextB, SliderB, IncreaseValueB, CostIncreaseValueBUp, TextIncreaseValueBLeft, TextIncreaseValueBRight, TextCostIncreaseValueBUp, SliderCostIncreaseValueBUp, ButtonIncreaseValueBUp, CostMaxBUp, TextCostMaxBUp, SliderCostMaxBUp, ButtonMaxBUp);

            //ピクセルの生産
            for (int i = 1; i <= Slots.PixelSlots; i++)
            {
                ushort beforePixelR = ProgressProductionPixel[i, 1];
                ushort beforePixelG = ProgressProductionPixel[i, 2];
                ushort beforePixelB = ProgressProductionPixel[i, 3];
                bool completed;
                ProductionPixel(Trigger.Update, i, out completed);
                bool advanced = completed
                    || ProgressProductionPixel[i, 1] != beforePixelR
                    || ProgressProductionPixel[i, 2] != beforePixelG
                    || ProgressProductionPixel[i, 3] != beforePixelB;
                if (advanced)
                    autoProduced = true;
                SyncPixelWorkerMotion(i, completed, advanced);
            }
            UpdateRGBProductionScene();
            RefreshPixelAttention();

            //キャラクター生産
            bool ProductionCharacterFlag = false;
            for (int i = 1; i <= Slots.CharacterSlots; i++)
            {
                uint personId = PersonIdProductionCharacter[i];
                CharacterClass productionWorker = personId == 0 ? CharacterOf(CharactersIDProductionCharacter[i]) : null;
                if (CharactersIDProducedCharacter[i] == 0
                    || (personId == 0 && (CharactersIDProductionCharacter[i] == 0 || productionWorker == null)))
                {
                    SyncCharacterWorkerMotion(i, false, false);
                    continue;
                }
                if (IsOwnedAtCap(CharacterOf(CharactersIDProducedCharacter[i])))
                {
                    SyncCharacterWorkerMotion(i, false, false);
                    continue;
                }

                int paintRate;
                if (personId != 0)
                {
                    PersonClass painter = PersonAt((int)personId);
                    CharacterClass producedNow = CharacterOf(CharactersIDProducedCharacter[i]);
                    if (painter == null || producedNow == null)
                    {
                        SyncCharacterWorkerMotion(i, false, false);
                        continue;
                    }
                    bool author = producedNow.AuthorPersonId == painter.Id;
                    bool specialty = painter.HasSpecialty(BattleCharacterFactory.ToAttribute(producedNow.CharacterType));
                    long amount = painter.CharacterAmount(author, specialty, PersonBalance);
                    if (amount < 1)
                        amount = 1;
                    if (amount > int.MaxValue)
                        amount = int.MaxValue;
                    paintRate = (int)amount;
                }
                else
                {
                    uint cyclePixels = productionWorker.PixelsPerCycle();
                    paintRate = cyclePixels > int.MaxValue ? int.MaxValue : (int)cyclePixels;
                    if (productionWorker.OwnedNumCur < 1)
                        paintRate = HalfCeilMin1(paintRate);
                }

                bool PCF = false;
                bool painted = false;
                long slowedPaint = ScaleIdle(paintRate, IdleRewardState.BankPaint);
                if (slowedPaint < 0)
                    slowedPaint = 0;
                if (slowedPaint > uint.MaxValue)
                    slowedPaint = uint.MaxValue;
                ProductionCharacter(Trigger.Update, i,
                    (uint)slowedPaint, out PCF, out _, out painted);
                if (painted || PCF)
                    UpdateProductionCharacterProgressImage(i);
                if (PCF)
                    ProductionCharacterFlag = true;
                if (painted || PCF)
                    autoProduced = true;
                SyncCharacterWorkerMotion(i, PCF, painted);
            }
            RefreshProductionFigures();
            if(ProductionCharacterFlag)
                ShowCharacterOwnedNum();
            RefreshCharacterStopPixels();
            if (ControllerBattle != null)
                ControllerBattle.RefreshQuestBoard();

            // 自動生産が進んだときだけ、手動の半分の音量で生産SE。
            if (autoProduced)
                GameAudio.PlaySpeedUpAuto();

            //絵を塗り直したあとで出す。跳ねる絵は今のスプライトを使う
            PlayPendingRgbFx();
        }
        CharacterWorkerFx.SetProgressClock(TimeElapsed, TimeOut);
    }

    void NoteRgbSlot(int index, ulong amount, bool person)
    {
        if (amount == 0 || string.IsNullOrEmpty(_rgbFxPrefix))
            return;
        _pendingRgbFx.Add(new PendingRgbFx
        {
            ButtonName = _rgbFxPrefix + index.ToString(),
            Hop = !person,
            Tint = _rgbFxTint,
            Amount = amount
        });
    }

    void PlayPendingRgbFx()
    {
        if (_pendingRgbFx.Count == 0)
            return;
        if (!RgbPanelShown())
        {
            _pendingRgbFx.Clear();
            return;
        }
        for (int i = 0; i < _pendingRgbFx.Count; i++)
        {
            PendingRgbFx fx = _pendingRgbFx[i];
            string buttonName = fx.ButtonName;
            bool hop = fx.Hop;
            Color tint = fx.Tint;
            ulong amount = fx.Amount;
            ForEachNamedButton(buttonName, button => RgbProduceFx.Play(button, hop, tint, amount));
        }
        _pendingRgbFx.Clear();
    }

    bool RgbPanelShown()
    {
        if (PanelRGBProduction == null)
            return false;
        CanvasGroup group = PanelRGBProduction.GetComponent<CanvasGroup>();
        return group != null && group.alpha > 0.01f;
    }

    //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //セーブ機能

    //セーブボタンが押されたら
    public void PushButtonSave()
    {
        if (!SaveGame())
            return;
        GameObject button = GameObject.Find("ButtonSave");
        if (button == null)
            return;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.text = Application.persistentDataPath + "/ICS.csv";
    }

    public bool SaveGame()
    {
        // セーブ中の再入は「成功」と見せかけて捨てると、強化などが古い内容のまま確定する。
        // 終わったあともう一度書く。
        if (_saving)
        {
            _saveAgain = true;
            return true;
        }
        if (SaveBlocked)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _saveMeasureReason = null;
#endif
            return false;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        string saveMeasureReason = string.IsNullOrEmpty(_saveMeasureReason) ? "Other" : _saveMeasureReason;
        _saveMeasureReason = null;
#endif
        _saving = true;
        bool saved = false;
        try
        {
        CatchHospitalForSave();
        EnsureQuestDefaults();
        LatchQuests();
        SaveClass SC = new SaveClass();
        saved = SC.Save(CharactersAll, Constants.CHARACTERS_ALL_NUM + 1,
            CurR, CurG, CurB,
            MaxR, MaxG, MaxB,
            CostMaxRUp, CostMaxGUp, CostMaxBUp,
            IncreaseValueR, IncreaseValueG, IncreaseValueB,
            CostIncreaseValueRUp, CostIncreaseValueGUp, CostIncreaseValueBUp,
            RgbTapBoostPermille,
            CharactersIDHelpProductionR, CharactersIDHelpProductionG, CharactersIDHelpProductionB,

            CharactersIDProductionPixel,
            ColorProductionPixel,
            ProgressProductionPixel,
            SpentProductionPixel,
            CharactersIDProductionCharacter,
            CharactersIDProducedCharacter,
            ProgressTextureProductionCharacter,
            ConsumePixelsProductionCharacter,
            _pixels,
            BattlePartyCharacterIds,
            ActiveBattlePartySet,
            ActiveBattleStage,
            ActiveBattleFloorFrom,
            ActiveBattleFloorTo,
            ActiveBattleFloor,
            BattleSpeed,
            BattleSpeedCap,
            BattleSpeed8RemainMs,
            ExpBoost2RemainMs,
            BattleSpeedTouched,
            AdWatchConfirm,
            ReturnToBattleStage,
            ShowBattleFrontStatus,
            BattleRepeat,
            ClearedBattleStage,
            ClearedBattleFloor,
            ItemCounts,
            CapturePeople(),
            Slots,
            Quests,
            _messages != null ? _messages.Save : null,
            RgbRowOrder,
            SelectSort,
            EnmusubiArmed,
            Hospital,
            Idle,
            Story,
            Challenges,
            Enhance,
            _bond,
            Shop,
            Gacha,
            Stills,
            DailyQuests
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , saveMeasureReason
#endif
            );
        if (saved)
        {
            _autosaveElapsed = 0f;
            _messageUnsaved = false;
            SaveFailureNotified = false;
            HideSaveNotice();
        }
        else if (!SaveFailureNotified)
        {
            SaveFailureNotified = true;
            ShowSaveNotice("保存できませんでした。以前のセーブは残っています。");
        }
        }
        finally
        {
            _saving = false;
            if (_messageDirtyUi)
            {
                _messageDirtyUi = false;
                if (ControllerBattle != null)
                    ControllerBattle.OnMessagesChanged(true);
            }
            if (_saveAgain && !SaveBlocked)
            {
                _saveAgain = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (string.IsNullOrEmpty(_saveMeasureReason))
                    _saveMeasureReason = saveMeasureReason;
#endif
                if (SaveGame())
                    saved = true;
            }
        }
        return saved;
    }

    PersonSaveData CapturePeople()
    {
        return new PersonSaveData
        {
            People = People,
            HelpR = PersonIdHelpProductionR,
            HelpG = PersonIdHelpProductionG,
            HelpB = PersonIdHelpProductionB,
            Pixel = PersonIdProductionPixel,
            Character = PersonIdProductionCharacter,
            BattlePeople = BattlePartyPersonIds
        };
    }

    static void ClearNormalizedCharacterImages()
    {
        DeleteNormalizedImages(Application.persistentDataPath + "/Character/Nomalization");
        DeleteNormalizedImages(Application.persistentDataPath + "/Character/Custom/Nomalization");
    }

    static void DeleteNormalizedImages(string dir)
    {
        if (!Directory.Exists(dir))
            return;
        string[] files;
        try
        {
            files = Directory.GetFiles(dir, "Nomalization_*.png");
        }
        catch (Exception exception)
        {
            Debug.LogError("減色画像を確認できませんでした。 " + exception.Message);
            return;
        }
        for (int i = 0; i < files.Length; i++)
        {
            try
            {
                File.Delete(files[i]);
            }
            catch (Exception exception)
            {
                Debug.LogError("減色画像を消せませんでした。 " + exception.Message);
            }
        }
    }

    IEnumerator RebuildNormalizedImages()
    {
        ClearNormalizedCharacterImages();
        CharacterDefinition[] roster = CharacterRoster.All;
        for (int i = 0; i < roster.Length; i++)
        {
            CharacterDefinition definition = roster[i];
            if (definition.Id < 1 || definition.Id >= CharactersAll.Length)
                continue;
            CharacterClass character = CharactersAll[definition.Id];
            if (character == null || character.ID != definition.Id)
                continue;
            string source = Application.persistentDataPath + "/Character/" + definition.FileName;
            if (!File.Exists(source))
                continue;
            try
            {
                if (character.ReloadSourceImage(source))
                    character.RecalculateBaseStats(BattleBalance);
            }
            catch (Exception exception)
            {
                Debug.LogError("減色画像を作り直せませんでした。 " + exception.Message);
            }
            if (Time.realtimeSinceStartup >= _nextStartScreenPaint)
                yield return PaceStartScreen();
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character == null || character.ID < ImportedCharacters.FirstId)
                return;
            string source = ImportedCharacters.OriginalPath(character.ID);
            if (!File.Exists(source))
                return;
            try
            {
                if (character.ReloadSourceImage(source))
                    character.RecalculateBaseStats(BattleBalance);
            }
            catch (Exception exception)
            {
                Debug.LogError("減色画像を作り直せませんでした。 " + exception.Message);
            }
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character == null || character.ID < ShareStageLibrary.CompanionFirstId)
                return;
            string source = ShareStageLibrary.CompanionPath(character.ID);
            if (!File.Exists(source))
                return;
            try
            {
                CharacterType kept = character.CharacterType;
                if (character.ReloadSourceImage(source))
                    character.RecalculateBaseStatsKeepingType(BattleBalance, kept);
            }
            catch (Exception exception)
            {
                Debug.LogError("共有の仲間の画像を作り直せませんでした。 " + exception.Message);
            }
        });
        yield return PaceStartScreen();
    }

    //デリートセーブボタンが押されたら
    public void PushButtonDeleteSave()
    {
        SaveFiles.DeleteManaged();
        ImportedCharacters.DeleteStoredFiles();
        ShareStageLibrary.DeleteStoredFiles();
        SaveBlocked = true;
        SaveFailureNotified = true;
        HideSaveNotice();
        if (AdConfirm != null)
            AdConfirm.SetActive(false);
        ShowRestartLock();
    }

    public void ConfirmDeleteSave(Action onDeleted)
    {
        ShowConfirm("本当にセーブデータを消しますか？", () =>
        {
            PushButtonDeleteSave();
            if (onDeleted != null)
                onDeleted();
        });
    }

    bool TryRestoreSave(out string version)
    {
        version = "";
        List<SaveFiles.SaveCandidate> candidates;
        if (!SaveFiles.TryListCandidates(out candidates))
        {
            ResetBaseline();
            BlockSaves("セーブフォルダを確認できませんでした。セーブは行いません。");
            return false;
        }
        if (candidates == null || candidates.Count == 0)
        {
            ResetBaseline();
            SaveBlocked = false;
            return false;
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            SaveFiles.SaveCandidate candidate = candidates[i];
            SaveFiles.SaveInfo info;
            if (!SaveFiles.TryValidate(candidate.Path, out info))
            {
                Debug.LogWarning("セーブを検証できなかったので退避します。 " + candidate.Path);
                SaveFiles.TryQuarantine(candidate.Path);
                continue;
            }

            ResetBaseline();
            bool applied = false;
            try
            {
                SaveClass save = new SaveClass();
                applied = save.Load(ref CharactersAll, Constants.CHARACTERS_ALL_NUM + 1,
                    ref CurR, ref CurG, ref CurB,
                    ref MaxR, ref MaxG, ref MaxB,
                    ref CostMaxRUp, ref CostMaxGUp, ref CostMaxBUp,
                    ref IncreaseValueR, ref IncreaseValueG, ref IncreaseValueB,
                    ref CostIncreaseValueRUp, ref CostIncreaseValueGUp, ref CostIncreaseValueBUp,
                    ref RgbTapBoostPermille,
                    ref CharactersIDHelpProductionR, ref CharactersIDHelpProductionG, ref CharactersIDHelpProductionB,
                    ref CharactersIDProductionPixel,
                    ref ColorProductionPixel,
                    ref ProgressProductionPixel,
                    ref SpentProductionPixel,
                    ref CharactersIDProductionCharacter,
                    ref CharactersIDProducedCharacter,
                    ProgressTextureProductionCharacter,
                    ConsumePixelsProductionCharacter,
                    _pixels,
                    ref BattlePartyCharacterIds,
                    ref ActiveBattlePartySet,
                    ref ActiveBattleStage,
                    ref ActiveBattleFloorFrom,
                    ref ActiveBattleFloorTo,
                    ref ActiveBattleFloor,
                    ref BattleSpeed,
                    ref BattleSpeedCap,
                    ref BattleSpeed8RemainMs,
                    ref ExpBoost2RemainMs,
                    ref BattleSpeedTouched,
                    ref AdWatchConfirm,
                    ref ReturnToBattleStage,
                    ref ShowBattleFrontStatus,
                    ref BattleRepeat,
                    ref ClearedBattleStage,
                    ref ClearedBattleFloor,
                    ref ItemCounts,
                    CapturePeople(),
                    Slots,
                    Quests,
                    _messages != null ? _messages.Save : null,
                    ref RgbRowOrder,
                    SelectSort,
                    ref EnmusubiArmed,
                    Hospital,
                    Idle,
                    Story,
                    Challenges,
                    Enhance,
                    _bond,
                    Shop,
                    Gacha,
                    Stills,
                    DailyQuests,
                    candidate.Path);
            }
            catch (Exception exception)
            {
                Debug.LogError("セーブの適用に失敗しました。 " + exception.Message);
                applied = false;
            }
            if (!applied)
            {
                Debug.LogWarning("セーブを適用できなかったので次の候補を見ます。 " + candidate.Path);
                continue;
            }

            version = info.DataVersion ?? "";
            CharacterRoster.ApplyAuthors(CharactersAll);
            Hospital.FillMissingNurseSizes(HospitalNurseSize);
            Hospital.CatchUp(HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
            // MaxLevel が初期値5のままだと、Auto強化などが Lv5 に切り詰められて消える。
            ApplyCharacterLevelCap();
            ApplyFusionCountCap();
            Enhance.ClampToCaps(CharacterLevelCapInt());
            ApplyStillBonuses();
            ApplyAcademyToAllCharacters();
            SaveBlocked = false;
            SetBattleSpeed(BattleSpeed);
            if (!BattleSpeedTouched && BattleSpeed != 1)
                BattleSpeedTouched = true;
            return true;
        }

        ResetBaseline();
        BlockSaves("セーブを読み込めませんでした。以前のファイルは残しています。セーブは、削除ボタンを押すまで行いません。");
        return false;
    }

    void ResetBaseline()
    {
        if (CharactersAll != null)
        {
            for (int i = 0; i < CharactersAll.Length; i++)
            {
                if (CharactersAll[i] == null)
                    CharactersAll[i] = new CharacterClass();
                else
                    CharactersAll[i].ClearProgressionForReload();
            }
        }
        ImportedCharacters.ClearForReload();
        ShareStageLibrary.ClearForReload();
        CharacterRoster.RegisterAll(CharactersAll);

        ClearArray(CharactersIDHelpProductionR);
        ClearArray(CharactersIDHelpProductionG);
        ClearArray(CharactersIDHelpProductionB);
        ClearArray(CharactersIDProductionPixel);
        ClearArray(CharactersIDProductionCharacter);
        ClearArray(CharactersIDProducedCharacter);
        ClearArray(PersonIdHelpProductionR);
        ClearArray(PersonIdHelpProductionG);
        ClearArray(PersonIdHelpProductionB);
        ClearArray(PersonIdProductionPixel);
        ClearArray(PersonIdProductionCharacter);
        Slots.Reset();
        if (SelectSort != null)
            SelectSort.Reset();
        Quests.Reset();
        Hospital.Reset();
        FusionBonus.ExtraPercent = 0;
        StillBonus.Convex = 0;
        ImportedCharacters.SetImportCap(Constants.IMPORT_CHARACTER_CAP_INITIAL);
        if (BattlePartyCharacterIds != null)
            Array.Clear(BattlePartyCharacterIds, 0, BattlePartyCharacterIds.Length);
        if (BattlePartyPersonIds != null)
            Array.Clear(BattlePartyPersonIds, 0, BattlePartyPersonIds.Length);
        if (ProgressProductionPixel != null)
            Array.Clear(ProgressProductionPixel, 0, ProgressProductionPixel.Length);
        if (SpentProductionPixel != null)
            Array.Clear(SpentProductionPixel, 0, SpentProductionPixel.Length);
        if (ClearedBattleFloor != null)
            Array.Clear(ClearedBattleFloor, 0, ClearedBattleFloor.Length);
        if (_pixels != null)
            _pixels.Clear();
        if (ColorProductionPixel != null)
        {
            for (int i = 0; i < ColorProductionPixel.Length; i++)
                ColorProductionPixel[i] = new Color(0f, 0f, 0f, 1f);
        }
        if (ItemCounts != null)
            ItemCounts.Clear();
        EnmusubiArmed = false;
        if (_messages != null)
            _messages.Save.Clear();
        if (_bond != null)
            _bond.Clear();
        if (Story != null)
            Story.Clear();

        PersonClass[] freshPeople = PersonClass.CreateRoster();
        if (People == null || freshPeople == null || People.Length != freshPeople.Length)
            People = freshPeople;
        else
        {
            for (int i = 0; i < freshPeople.Length; i++)
                People[i] = freshPeople[i];
        }

        CurR = 0;
        CurG = 0;
        CurB = 0;
        MaxR = 1024;
        MaxG = 1024;
        MaxB = 1024;
        CostMaxRUp = 512;
        CostMaxGUp = 512;
        CostMaxBUp = 512;
        IncreaseValueR = 1;
        IncreaseValueG = 1;
        IncreaseValueB = 1;
        CostIncreaseValueRUp = 16;
        CostIncreaseValueGUp = 16;
        CostIncreaseValueBUp = 16;
        RgbTapBoostPermille = 1000;
        RgbRowOrder = 0;
        ActiveBattlePartySet = 0;
        ActiveBattleStage = 0;
        ActiveBattleFloorFrom = 0;
        ActiveBattleFloorTo = 0;
        ActiveBattleFloor = 0;
        BattleSpeed = 1;
        BattleSpeedCap = 4;
        BattleSpeedTouched = false;
        BattleSpeed8RemainMs = 0;
        _battleSpeed8Fraction = 0f;
        _battleSpeed8Dirty = false;
        _battleSpeed8SaveWait = 0f;
        ExpBoost2RemainMs = 0;
        _expBoost2Fraction = 0f;
        _expBoost2Dirty = false;
        _expBoost2SaveWait = 0f;
        AdWatchConfirm = true;
        ReturnToBattleStage = true;
        ShowBattleFrontStatus = true;
        BattleRepeat = false;
        ClearedBattleStage = 0;
        Challenges.Clear();
        Enhance.Clear();
        Shop.Clear();
        Gacha.Clear();
        Stills.Clear();
        DailyQuests.Clear();
        GameAudio.ResetToDefault();
        ClearPixelSpeedTapCounts();
        _challengeDirty = false;
        _challengeTimeDirty = false;
        _challengeAwardStage = 0;
        _challengeAwardRange = 0;
        ApplyCharacterLevelCap();
        ApplyFusionCountCap();

        if (ConsumePixelsProductionCharacter != null)
        {
            for (int i = 0; i < ConsumePixelsProductionCharacter.Length; i++)
            {
                if (ConsumePixelsProductionCharacter[i] == null)
                    ConsumePixelsProductionCharacter[i] = new List<ConsumePixelClass>();
                else
                    ConsumePixelsProductionCharacter[i].Clear();
            }
        }
        if (ProgressTextureProductionCharacter != null)
        {
            for (int i = 0; i < ProgressTextureProductionCharacter.Count; i++)
                ProgressTextureProductionCharacter[i] = null;
        }
    }

    static void ClearArray(uint[] values)
    {
        if (values != null)
            Array.Clear(values, 0, values.Length);
    }

    void BlockSaves(string message)
    {
        SaveBlocked = true;
        ShowSaveNotice(message);
    }

    Image _battleStandbyImage;

    // バトルパネルと同じ大きさ。下の画面を切り替えても出したままにする。戦闘中は PanelBattle のステージ背景が上に乗る。
    void EnsureBattleStandby()
    {
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;
        Transform existing = FindNamed(canvas.transform, "ImageBattleStandby");
        if (existing == null)
        {
            GameObject obj = new GameObject("ImageBattleStandby", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(canvas.transform, false);
            _battleStandbyImage = obj.GetComponent<Image>();
            _battleStandbyImage.raycastTarget = false;
            _battleStandbyImage.type = Image.Type.Simple;
            _battleStandbyImage.preserveAspect = false;
            _battleStandbyImage.color = Color.white;
            obj.SetActive(false);
        }
        else
            _battleStandbyImage = existing.GetComponent<Image>();
        FitBattleStandby();
    }

    // PanelBattle は待機中に非表示なので、非アクティブも含めて探す。
    static Transform FindNamed(Transform root, string name)
    {
        if (root == null)
            return null;
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindNamed(root.GetChild(i), name);
            if (hit != null)
                return hit;
        }
        return null;
    }

    bool FitBattleStandby()
    {
        if (_battleStandbyImage == null)
            return false;
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return false;
        Transform battle = FindNamed(canvas.transform, "PanelBattle");
        RectTransform source = battle as RectTransform;
        RectTransform rect = _battleStandbyImage.rectTransform;
        if (source == null || battle.parent == null)
            return false;

        if (rect.parent != battle.parent)
            rect.SetParent(battle.parent, false);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;
        rect.offsetMin = source.offsetMin;
        rect.offsetMax = source.offsetMax;
        rect.localScale = source.localScale;
        rect.localRotation = source.localRotation;

        Transform parent = rect.parent;
        Transform gradient = parent.Find("ScreenGradient");
        int index = gradient != null ? gradient.GetSiblingIndex() + 1 : 0;
        if (rect.GetSiblingIndex() != index)
            rect.SetSiblingIndex(index);
        return true;
    }

    public void RefreshBattleStandby()
    {
        if (_battleStandbyImage == null)
            EnsureBattleStandby();
        if (_battleStandbyImage == null)
            return;

        string resourceName = BattleStandbyCatalog.ResourceFor(IsMainQuestClaimed);
        Sprite sprite = BattleStandbyCatalog.SpriteFor(resourceName);
        if (sprite == null || !FitBattleStandby())
        {
            _battleStandbyImage.gameObject.SetActive(false);
            return;
        }

        _battleStandbyImage.sprite = sprite;
        _battleStandbyImage.color = Color.white;
        _battleStandbyImage.gameObject.SetActive(true);
    }

    bool IsMainQuestClaimed(int questId)
    {
        return IsQuestClaimed(QuestCatalog.Find(questId));
    }

    static Sprite ScreenGradientSprite;

    // 画面のいちばん後ろ。上から暗い赤、緑、青。
    void EnsureScreenGradient()
    {
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;
        Transform existing = canvas.transform.Find("ScreenGradient");
        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("ScreenGradient", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(canvas.transform, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            image.sprite = MakeScreenGradientSprite();
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = Color.white;
        }
        else
            image = existing.GetComponent<Image>();
        if (image != null)
            image.transform.SetAsFirstSibling();
    }

    static Sprite MakeScreenGradientSprite()
    {
        if (ScreenGradientSprite != null)
            return ScreenGradientSprite;
        const int height = 128;
        Texture2D texture = new Texture2D(4, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color top = new Color(0.34f, 0.05f, 0.07f, 1f);
        Color middle = new Color(0.04f, 0.22f, 0.09f, 1f);
        Color bottom = new Color(0.05f, 0.08f, 0.30f, 1f);
        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);
            Color color = t < 0.5f
                ? Color.Lerp(bottom, middle, t / 0.5f)
                : Color.Lerp(middle, top, (t - 0.5f) / 0.5f);
            for (int x = 0; x < 4; x++)
                texture.SetPixel(x, y, color);
        }
        texture.Apply();
        texture.hideFlags = HideFlags.HideAndDontSave;
        ScreenGradientSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, height), new Vector2(0.5f, 0.5f));
        ScreenGradientSprite.hideFlags = HideFlags.HideAndDontSave;
        return ScreenGradientSprite;
    }

    GameObject RestartLock;

    void ShowRestartLock()
    {
        if (RestartLock != null)
        {
            RestartLock.SetActive(true);
            return;
        }
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;

        RestartLock = new GameObject("RestartLock", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        RestartLock.transform.SetParent(canvas.transform, false);
        RectTransform root = RestartLock.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.localScale = Vector3.one;
        Canvas overlay = RestartLock.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 5000;
        Image dim = RestartLock.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.72f);
        dim.raycastTarget = true;

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(RestartLock.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(820f, 360f);
        card.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 1f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(card.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(36f, 28f);
        textRect.offsetMax = new Vector2(-36f, -28f);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = 36;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "アプリを再起動してください";
    }

    void ShowSaveNotice(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;
        Debug.LogError(message);
        if (SaveNotice != null)
        {
            Text current = SaveNotice.GetComponentInChildren<Text>();
            if (current != null)
                current.text = message;
            SaveNotice.SetActive(true);
            return;
        }

        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;

        SaveNotice = new GameObject("SaveNotice", typeof(RectTransform));
        SaveNotice.transform.SetParent(canvas.transform, false);
        RectTransform rect = SaveNotice.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.06f, 0.72f);
        rect.anchorMax = new Vector2(0.94f, 0.9f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        Image image = SaveNotice.AddComponent<Image>();
        Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        image.sprite = Sprite.Create(pixel, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        image.color = new Color(0.08f, 0.05f, 0.05f, 0.92f);
        image.raycastTarget = false;

        GameObject textObject = new GameObject("SaveNoticeText", typeof(RectTransform));
        textObject.transform.SetParent(SaveNotice.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 16f);
        textRect.offsetMax = new Vector2(-24f, -16f);
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 36;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = message;
        SaveNotice.transform.SetAsLastSibling();
    }

    void HideSaveNotice()
    {
        if (SaveNotice != null)
            SaveNotice.SetActive(false);
    }

    const float AdFailNoticeSeconds = 2.2f;
    const float AdFailLoadNoticeSeconds = 3.2f;
    const float AdFailNoticeFadeSeconds = 0.45f;

    void ShowAdPlaybackFailed(AdService.AdFailReason reason)
    {
        EnsureAdFailNotice();
        if (AdFailNotice == null)
            return;
        if (_adFailNoticeText != null)
            _adFailNoticeText.text = AdFailMessage(reason);
        _adFailNoticeLeft = reason == AdService.AdFailReason.Load
            ? AdFailLoadNoticeSeconds
            : AdFailNoticeSeconds;
        if (AdFailNoticeGroup != null)
            AdFailNoticeGroup.alpha = 1f;
        AdFailNotice.SetActive(true);
        AdFailNotice.transform.SetAsLastSibling();
    }

    static string AdFailMessage(AdService.AdFailReason reason)
    {
        switch (reason)
        {
            case AdService.AdFailReason.Preparing:
                return "広告の準備が終わっていません";
            case AdService.AdFailReason.Consent:
                return "広告の同意がないため、再生できません";
            case AdService.AdFailReason.Load:
                return "広告を読み込めませんでした\n頻発する場合は端末の再起動をご検討ください。";
            case AdService.AdFailReason.Show:
                return "広告を表示できませんでした";
            default:
                return "この端末では広告を再生できません";
        }
    }

    void TickAdFailNotice()
    {
        if (AdFailNotice == null || !AdFailNotice.activeSelf)
            return;
        _adFailNoticeLeft -= Time.unscaledDeltaTime;
        if (_adFailNoticeLeft <= 0f)
        {
            AdFailNotice.SetActive(false);
            return;
        }
        if (AdFailNoticeGroup == null)
            return;
        if (_adFailNoticeLeft >= AdFailNoticeFadeSeconds)
            AdFailNoticeGroup.alpha = 1f;
        else
            AdFailNoticeGroup.alpha = _adFailNoticeLeft / AdFailNoticeFadeSeconds;
    }

    void EnsureAdFailNotice()
    {
        if (AdFailNotice != null)
            return;
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;

        AdFailNotice = new GameObject("AdFailNotice", typeof(RectTransform));
        AdFailNotice.transform.SetParent(canvas.transform, false);
        RectTransform rect = AdFailNotice.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1000f, 280f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        Image image = AdFailNotice.AddComponent<Image>();
        Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        image.sprite = Sprite.Create(pixel, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        image.color = new Color(0.08f, 0.05f, 0.05f, 0.92f);
        image.raycastTarget = false;
        AdFailNoticeGroup = AdFailNotice.AddComponent<CanvasGroup>();
        AdFailNoticeGroup.interactable = false;
        AdFailNoticeGroup.blocksRaycasts = false;

        GameObject textObject = new GameObject("AdFailNoticeText", typeof(RectTransform));
        textObject.transform.SetParent(AdFailNotice.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(28f, 16f);
        textRect.offsetMax = new Vector2(-28f, -16f);
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 36;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = AdFailMessage(AdService.AdFailReason.Load);
        _adFailNoticeText = text;
        AdFailNotice.SetActive(false);
    }


    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //RGB生産

    // ButtonRが押されたら
    public void PushButtonR()
    {
        Debug.Log("ButtonRが押された");
        ulong before = CurR;
        GainRgb(ref CurR, MaxR, AddUlong(EffectiveRgbTap(IncreaseValueR), EnhanceRgbTapBonus()), 0);
        if (CurR > before)
            GameAudio.PlaySpeedUp();
        UpdateRGBProductionOneColor(CurR, MaxR, TextR, SliderR, IncreaseValueR, CostIncreaseValueRUp, TextIncreaseValueRLeft, TextIncreaseValueRRight, TextCostIncreaseValueRUp, SliderCostIncreaseValueRUp, ButtonIncreaseValueRUp, CostMaxRUp, TextCostMaxRUp, SliderCostMaxRUp, ButtonMaxRUp);
    }
    // ButtonGが押されたら
    public void PushButtonG()
    {
        Debug.Log("ButtonGが押された");
        ulong before = CurG;
        GainRgb(ref CurG, MaxG, AddUlong(EffectiveRgbTap(IncreaseValueG), EnhanceRgbTapBonus()), 1);
        if (CurG > before)
            GameAudio.PlaySpeedUp();
        UpdateRGBProductionOneColor(CurG, MaxG, TextG, SliderG, IncreaseValueG, CostIncreaseValueGUp, TextIncreaseValueGLeft, TextIncreaseValueGRight, TextCostIncreaseValueGUp, SliderCostIncreaseValueGUp, ButtonIncreaseValueGUp, CostMaxGUp, TextCostMaxGUp, SliderCostMaxGUp, ButtonMaxGUp);
    }
    // ButtonBが押されたら
    public void PushButtonB()
    {
        Debug.Log("ButtonBが押された");
        ulong before = CurB;
        GainRgb(ref CurB, MaxB, AddUlong(EffectiveRgbTap(IncreaseValueB), EnhanceRgbTapBonus()), 2);
        if (CurB > before)
            GameAudio.PlaySpeedUp();
        UpdateRGBProductionOneColor(CurB, MaxB, TextB, SliderB, IncreaseValueB, CostIncreaseValueBUp, TextIncreaseValueBLeft, TextIncreaseValueBRight, TextCostIncreaseValueBUp, SliderCostIncreaseValueBUp, ButtonIncreaseValueBUp, CostMaxBUp, TextCostMaxBUp, SliderCostMaxBUp, ButtonMaxBUp);
    }

    //ButtonIncreaseValueRUpが押されたら
    public void PushButtonIncreaseValueRUp()
    {
        Debug.Log("ButtonIncreaseValueRUpが押された");
        if (ModelProduction.UpgradeValue(ref CurR, ref CostIncreaseValueRUp, ref IncreaseValueR, ModelProduction.TypeUpgrade.INCREASE))
            SaveGame();
        UpdateRGBProductionOneColor(CurR, MaxR, TextR, SliderR, IncreaseValueR, CostIncreaseValueRUp, TextIncreaseValueRLeft, TextIncreaseValueRRight, TextCostIncreaseValueRUp, SliderCostIncreaseValueRUp, ButtonIncreaseValueRUp, CostMaxRUp, TextCostMaxRUp, SliderCostMaxRUp, ButtonMaxRUp);
    }
    //ButtonIncreaseValueGUpが押されたら
    public void PushButtonIncreaseValueGUp()
    {
        Debug.Log("ButtonIncreaseValueGUpが押された");
        if (ModelProduction.UpgradeValue(ref CurG, ref CostIncreaseValueGUp, ref IncreaseValueG, ModelProduction.TypeUpgrade.INCREASE))
            SaveGame();
        UpdateRGBProductionOneColor(CurG, MaxG, TextG, SliderG, IncreaseValueG, CostIncreaseValueGUp, TextIncreaseValueGLeft, TextIncreaseValueGRight, TextCostIncreaseValueGUp, SliderCostIncreaseValueGUp, ButtonIncreaseValueGUp, CostMaxGUp, TextCostMaxGUp, SliderCostMaxGUp, ButtonMaxGUp);
    }
    //ButtonIncreaseValueBUpが押されたら
    public void PushButtonIncreaseValueBUp()
    {
        Debug.Log("ButtonIncreaseValueBUpが押された");
        if (ModelProduction.UpgradeValue(ref CurB, ref CostIncreaseValueBUp, ref IncreaseValueB, ModelProduction.TypeUpgrade.INCREASE))
            SaveGame();
        UpdateRGBProductionOneColor(CurB, MaxB, TextB, SliderB, IncreaseValueB, CostIncreaseValueBUp, TextIncreaseValueBLeft, TextIncreaseValueBRight, TextCostIncreaseValueBUp, SliderCostIncreaseValueBUp, ButtonIncreaseValueBUp, CostMaxBUp, TextCostMaxBUp, SliderCostMaxBUp, ButtonMaxBUp);
    }

    //ButtonMaxRUpが押されたら
    public void PushButtonMaxRUp()
    {
        Debug.Log("ButtonMaxRUpが押された");
        if (ModelProduction.UpgradeValue(ref CurR, ref CostMaxRUp, ref MaxR, ModelProduction.TypeUpgrade.MAX))
            SaveGame();
        UpdateRGBProductionOneColor(CurR, MaxR, TextR, SliderR, IncreaseValueR, CostIncreaseValueRUp, TextIncreaseValueRLeft, TextIncreaseValueRRight, TextCostIncreaseValueRUp, SliderCostIncreaseValueRUp, ButtonIncreaseValueRUp, CostMaxRUp, TextCostMaxRUp, SliderCostMaxRUp, ButtonMaxRUp);
    }
    //ButtonMaxGUpが押されたら
    public void PushButtonMaxGUp()
    {
        Debug.Log("ButtonMaxRUpが押された");
        if (ModelProduction.UpgradeValue(ref CurG, ref CostMaxGUp, ref MaxG, ModelProduction.TypeUpgrade.MAX))
            SaveGame();
        UpdateRGBProductionOneColor(CurG, MaxG, TextG, SliderG, IncreaseValueG, CostIncreaseValueGUp, TextIncreaseValueGLeft, TextIncreaseValueGRight, TextCostIncreaseValueGUp, SliderCostIncreaseValueGUp, ButtonIncreaseValueGUp, CostMaxGUp, TextCostMaxGUp, SliderCostMaxGUp, ButtonMaxGUp);
    }
    //ButtonMaxBUpが押されたら
    public void PushButtonMaxBUp()
    {
        Debug.Log("ButtonMaxRUpが押された");
        if (ModelProduction.UpgradeValue(ref CurB, ref CostMaxBUp, ref MaxB, ModelProduction.TypeUpgrade.MAX))
            SaveGame();
        UpdateRGBProductionOneColor(CurB, MaxB, TextB, SliderB, IncreaseValueB, CostIncreaseValueBUp, TextIncreaseValueBLeft, TextIncreaseValueBRight, TextCostIncreaseValueBUp, SliderCostIncreaseValueBUp, ButtonIncreaseValueBUp, CostMaxBUp, TextCostMaxBUp, SliderCostMaxBUp, ButtonMaxBUp);
    }

    // 左上のボタン。RGB → GBR → BRG と段を入れ替える。
    public void PushButtonRgbOrder()
    {
        RgbRowOrder++;
        if (RgbRowOrder >= RgbRowOrderNames.Length)
            RgbRowOrder = 0;
        ApplyRgbRowOrder();
        RefreshRgbOrderBackground();
        RefreshRgbOrderButton();
        SaveGame();
    }


    ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //シーンセレクト

    //RGB生産シーンボタンが押されたら
    static Sprite RgbPanelBackgroundSprite;

    public void PushButtonSelectSceneRGBProduction()
    {
        EnsureRgbPanelBackground();
        //PanelRGBProductionの表示
        ShowPanel(PanelRGBProduction);
        //UIの更新
        UpdateRGBProductionScene();

        //他のシーンを非表示
        //PanelPixelProductionの非表示
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        //PanelCharacterProductionの非表示
        NotShowPanel(PanelCharacterProduction);
        //PanelBattlePartyの非表示
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    //ピクセル生産シーンボタンが押されたら
    public void PushButtonSelectScenePixelProduction()
    {
        if (!IsMainFeatureOpen(MainFeature.PixelScreen))
            return;

        //PanelPixelProductionの表示
        ShowPanel(PanelPixelProduction);
        EnsurePixelPanelBackground();
        //UIの更新
        UpdatePixelProductionScene();

        //他のシーンを非表示
        //PanelRGBProductionの非表示
        NotShowPanel(PanelRGBProduction);
        //PanelCharacterProductionの非表示
        NotShowPanel(PanelCharacterProduction);
        //PanelBattlePartyの非表示
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    //キャラクター生産シーンボタンが押されたら
    public void PushButtonSelectSceneCharacterProduction()
    {
        if (!IsMainFeatureOpen(MainFeature.CharacterScreen))
            return;

        //PanelCharacterProductionの表示
        ShowPanel(PanelCharacterProduction);
        UpdateProductionCharacterScene();

        //他のシーンを非表示
        //PanelRGBProductionの非表示
        NotShowPanel(PanelRGBProduction);
        //PanelPixelProductionの非表示
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        //PanelBattlePartyの非表示
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    //バトル編成シーンボタンが押されたら
    public void PushButtonSelectSceneBattleParty()
    {
        if (!IsMainFeatureOpen(MainFeature.Battle))
            return;

        //PanelBattlePartyの表示
        ShowPanel(PanelBattleParty);
        int setIndex = ControllerBattleStage != null ? ControllerBattleStage.GetSelectedSetIndex() : 0;
        ControllerBattleParty.Open(setIndex);

        //他のシーンを非表示
        //PanelRGBProductionの非表示
        NotShowPanel(PanelRGBProduction);
        //PanelPixelProductionの非表示
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        //PanelCharacterProductionの非表示
        NotShowPanel(PanelCharacterProduction);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    //バトルステージ選択シーンボタンが押されたら
    public void PushButtonSelectSceneBattleStage()
    {
        if (!IsMainFeatureOpen(MainFeature.Battle))
            return;
        if (PanelBattleStage == null)
            return;

        ShowPanel(PanelBattleStage);
        ShareStageBoard.HideIfAny();
        if (ControllerBattleStage != null)
        {
            int keepSet = 0;
            CanvasGroup party = PanelBattleParty != null ? PanelBattleParty.GetComponent<CanvasGroup>() : null;
            if (party != null && party.alpha > 0f && ControllerBattleParty != null)
                keepSet = ControllerBattleParty.GetCurrentSetIndex();
            ControllerBattleStage.Open(keepSet);
        }

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
        RefreshBattleStandby();
    }

    public void PushButtonSelectSceneCatalog()
    {
        if (PanelCatalog == null)
            return;

        ShowPanel(PanelCatalog);
        if (ControllerCatalog != null)
            ControllerCatalog.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    public void ReturnFromBattle()
    {
        if (!ReturnToBattleStage)
        {
            PushButtonSelectSceneRGBProduction();
            return;
        }
        if (PanelBattleStage == null)
            return;

        bool alreadyOpen = IsBattleStagePanelOpen();
        ShowPanel(PanelBattleStage);
        if (ControllerBattleStage != null)
        {
            ControllerBattleStage.Refresh();
            if (!alreadyOpen)
                ControllerBattleStage.ShowBattleEndedNote();
        }

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
        RefreshCatalogBadge();
        RefreshBattleStandby();
    }

    void NotShowCatalogPanel()
    {
        if (PanelCatalog != null)
            NotShowPanel(PanelCatalog);
    }

    public void PushButtonSelectSceneFusion()
    {
        if (!Quests.FusionUnlocked)
            return;
        if (PanelFusion == null)
            return;

        ShowPanel(PanelFusion);
        if (ControllerFusion != null)
            ControllerFusion.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    void NotShowFusionPanel()
    {
        if (PanelFusion != null)
            NotShowPanel(PanelFusion);
    }

    public void PushButtonSelectSceneImport()
    {
        if (!IsMainFeatureOpen(MainFeature.Import))
            return;
        if (PanelImport == null)
            return;

        ShowPanel(PanelImport);
        if (ControllerImport != null)
            ControllerImport.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    public void PushButtonSelectSceneImportStage()
    {
        if (!IsMainFeatureOpen(MainFeature.Battle))
            return;

        NotShowBattleStagePanel();
        ShareStageBoard.OpenLoadScreen();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    void NotShowImportPanel()
    {
        if (ControllerImport != null)
            ControllerImport.Close();
        if (PanelImport != null)
            NotShowPanel(PanelImport);
    }

    public void PushButtonSelectSceneHospital()
    {
        if (!IsMainFeatureOpen(MainFeature.Recovery))
            return;
        if (PanelHospital == null)
            return;

        ShowPanel(PanelHospital);
        if (ControllerHospital != null)
            ControllerHospital.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    void NotShowHospitalPanel()
    {
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
        if (PanelHospital != null)
            NotShowPanel(PanelHospital);
    }

    public void PushButtonSelectSceneEnhance()
    {
        if (PanelEnhance == null)
            return;

        ShowPanel(PanelEnhance);
        if (ControllerEnhance != null)
            ControllerEnhance.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowShopPanel();
        NotShowGachaPanel();
    }

    void NotShowEnhancePanel()
    {
        if (PanelEnhance != null)
            NotShowPanel(PanelEnhance);
    }

    public void PushButtonSelectSceneShop()
    {
        if (PanelShop == null)
            return;

        if (Shop.NoteLoginToday())
            SaveGame();
        ShowPanel(PanelShop);
        if (ControllerShop != null)
            ControllerShop.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowGachaPanel();
    }

    public void PushButtonSelectSceneGacha()
    {
        if (PanelGacha == null)
            return;

        ShowPanel(PanelGacha);
        if (ControllerGacha != null)
            ControllerGacha.Open();

        NotShowPanel(PanelRGBProduction);
        NotShowPanel(PanelPixelProduction);
        ClearPixelListPixelProduction();
        NotShowPanel(PanelCharacterProduction);
        NotShowPanel(PanelBattleParty);
        NotShowBattleStagePanel();
        NotShowCatalogPanel();
        NotShowFusionPanel();
        NotShowImportPanel();
        NotShowHospitalPanel();
        NotShowEnhancePanel();
        NotShowShopPanel();
    }

    void NotShowShopPanel()
    {
        if (PanelShop != null)
            NotShowPanel(PanelShop);
    }

    void NotShowGachaPanel()
    {
        if (PanelGacha != null)
            NotShowPanel(PanelGacha);
    }

    void WireGachaButton()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
            return;

        Transform leftover = bar.transform.Find("ButtonGachaScenePage2");
        if (leftover != null)
            Destroy(leftover.gameObject);

        Transform found = FindChildTrimmed(bar.transform, "ButtonGachaScene_Page2");
        GameObject buttonObject = found != null ? found.gameObject : null;
        if (buttonObject == null)
            buttonObject = GameObject.Find("ButtonGachaScene_Page2");
        if (buttonObject == null)
        {
            Debug.LogWarning("ButtonGachaScene_Page2 が見つかりません");
            return;
        }

        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "ガチャ";
        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        SilenceSceneSwitch(button);
        button.onClick.RemoveListener(PushButtonSelectSceneGacha);
        button.onClick.AddListener(PushButtonSelectSceneGacha);
        StyleSceneNavButton(button, true);
    }

    void WireShopButton()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        GameObject buttonObject = null;
        if (bar != null)
        {
            for (int i = 0; i < bar.transform.childCount; i++)
            {
                Transform child = bar.transform.GetChild(i);
                if (child.name.Contains("Shop"))
                {
                    buttonObject = child.gameObject;
                    break;
                }
            }
        }
        if (buttonObject == null)
            buttonObject = GameObject.Find("ButtonShopScenePage2");
        if (buttonObject == null)
        {
            Debug.LogWarning("ButtonShopScenePage2 が見つかりません");
            return;
        }

        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "ショップ";
        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        SilenceSceneSwitch(button);
        button.onClick.RemoveListener(PushButtonSelectSceneShop);
        button.onClick.AddListener(PushButtonSelectSceneShop);
        StyleSceneNavButton(button, true);
    }

    void WireEnhanceButton()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        GameObject buttonObject = null;
        if (bar != null)
        {
            for (int i = 0; i < bar.transform.childCount; i++)
            {
                Transform child = bar.transform.GetChild(i);
                if (child.name.Contains("Enhance"))
                {
                    buttonObject = child.gameObject;
                    break;
                }
            }
        }
        if (buttonObject == null)
            buttonObject = GameObject.Find("ButtonEnhance_Page2");
        if (buttonObject == null)
        {
            Debug.LogWarning("ButtonEnhance_Page2 が見つかりません");
            return;
        }

        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "強化";
        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        SilenceSceneSwitch(button);
        button.onClick.RemoveListener(PushButtonSelectSceneEnhance);
        button.onClick.AddListener(PushButtonSelectSceneEnhance);
        ButtonEnhance = button;
        StyleSceneNavButton(button, true);
    }

    // 編成は下のメニューから外し、ステージ画面の左下へ置く。出撃ボタンと左右で対になる。
    // 下のメニューの並びはシーン側で決める。ここでは位置を上書きしない。
    void MoveBattlePartyButtonIntoStage()
    {
        if (PanelBattleStage == null)
            return;

        GameObject barObject = GameObject.Find("PanelSelectScene");
        Transform bar = barObject != null ? barObject.transform : null;
        Transform button = bar != null ? bar.Find("ButtonSelectSceneBattleParty") : null;
        bool created = false;
        if (button == null)
            button = PanelBattleStage.transform.Find("ButtonSelectSceneBattleParty");
        if (button == null)
        {
            button = CreateStagePartyButton();
            created = button != null;
        }
        if (button == null)
            return;

        button.SetParent(PanelBattleStage.transform, false);
        button.SetAsLastSibling();
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(90f, 88f);
        rect.sizeDelta = new Vector2(160f, 160f);

        if (created)
        {
            Button partyButton = button.GetComponent<Button>();
            if (partyButton != null)
            {
                partyButton.onClick.RemoveListener(PushButtonSelectSceneBattleParty);
                partyButton.onClick.AddListener(PushButtonSelectSceneBattleParty);
            }
        }

        Transform detail = PanelBattleStage.transform.Find("TextBattleStageDetail");
        if (detail != null)
        {
            RectTransform detailRect = detail.GetComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(0f, 0f);
            detailRect.pivot = new Vector2(0f, 0.5f);
            detailRect.anchoredPosition = new Vector2(190f, 88f);
            detailRect.sizeDelta = new Vector2(700f, 160f);
        }

        Button styled = button.GetComponent<Button>();
        if (styled != null)
            StyleRepresentativeButton(styled, Color.white, true);
    }

    Transform CreateStagePartyButton()
    {
        GameObject buttonObject = new GameObject("ButtonSelectSceneBattleParty", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        buttonObject.transform.SetParent(PanelBattleStage.transform, false);
        Image image = buttonObject.GetComponent<Image>();
        image.color = Color.white;
        image.type = Image.Type.Sliced;
        Transform sortie = PanelBattleStage.transform.Find("ButtonSortieBattleStage");
        if (sortie != null)
        {
            Image sortieImage = sortie.GetComponent<Image>();
            if (sortieImage != null && sortieImage.sprite != null)
            {
                image.sprite = sortieImage.sprite;
                image.type = sortieImage.type;
            }
        }

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null)
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = "編成";
        text.fontSize = 40;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.19607843f, 0.19607843f, 0.19607843f, 1f);
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = 40;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        return buttonObject.transform;
    }

    void WireSelectScenePages()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
        {
            Debug.LogWarning("PanelSelectScene が見つかりません");
            return;
        }

        ButtonSelectScenePagePrev = FindSceneBarButton(bar.transform, "ButtonSelectScenePagePrev");
        ButtonSelectScenePageNext = FindSceneBarButton(bar.transform, "ButtonSelectScenePageNext");
        Button pixelSceneButton = FindSceneBarButton(bar.transform, "ButtonSelectScenePixelProduction");
        PixelProductionSceneButton = pixelSceneButton != null ? pixelSceneButton.transform : null;
        Button rgbSceneButton = FindSceneBarButton(bar.transform, "ButtonSelectSceneRGBProduction");
        RgbProductionSceneButton = rgbSceneButton != null ? rgbSceneButton.transform : null;
        Button importButton = null;
        for (int i = 0; i < bar.transform.childCount; i++)
        {
            Transform child = bar.transform.GetChild(i);
            if (!child.name.StartsWith("ButtonImportCharacter"))
                continue;
            Button found = child.GetComponent<Button>();
            if (found == null)
                continue;
            importButton = found;
            if (child.name.Contains("Page2"))
                break;
        }
        if (importButton == null)
            importButton = EnsureSceneBarButton(bar.transform, "ButtonImportCharacter", "読み込み", Vector2.zero, new Vector2(180f, 128f), new Color(0.42f, 0.32f, 0.68f, 1f));
        ButtonImportCharacter = importButton != null ? importButton.gameObject : null;
        if (ButtonSelectScenePagePrev == null)
            Debug.LogWarning("PanelSelectScene の子に ButtonSelectScenePagePrev がありません");
        if (ButtonSelectScenePageNext == null)
            Debug.LogWarning("PanelSelectScene の子に ButtonSelectScenePageNext がありません");

        if (ButtonSelectScenePagePrev != null)
        {
            SilenceSceneSwitch(ButtonSelectScenePagePrev);
            ButtonSelectScenePagePrev.onClick.RemoveListener(ShowSelectScenePagePrev);
            ButtonSelectScenePagePrev.onClick.AddListener(ShowSelectScenePagePrev);
        }
        if (ButtonSelectScenePageNext != null)
        {
            ButtonSelectScenePageNext.onClick.RemoveListener(ShowSelectScenePageNext);
            ButtonSelectScenePageNext.onClick.AddListener(ShowSelectScenePageNext);
            EnsureCatalogBadge(ButtonSelectScenePageNext.transform, ref CatalogArrowBadge, ref CatalogArrowBadgeText);
        }
        if (importButton != null)
        {
            importButton.onClick.RemoveListener(PushButtonSelectSceneImport);
            importButton.onClick.AddListener(PushButtonSelectSceneImport);
            ButtonImport = importButton;
            ApplyImportButtonLock();
        }
        Transform stageLoadObject = FindChildTrimmed(bar.transform, "ButtonImportStagePage2");
        Button stageLoad = stageLoadObject != null ? stageLoadObject.GetComponent<Button>() : null;
        if (stageLoad == null)
            Debug.LogWarning("PanelSelectScene の子に ButtonImportStagePage2 がありません");
        else
        {
            SilenceSceneSwitch(stageLoad);
            stageLoad.onClick.RemoveListener(PushButtonSelectSceneImportStage);
            stageLoad.onClick.AddListener(PushButtonSelectSceneImportStage);
        }
        EnsureHospitalSceneButton(bar.transform, importButton);

        SelectScenePage1Buttons.Clear();
        SelectScenePage2Buttons.Clear();
        for (int i = 0; i < bar.transform.childCount; i++)
        {
            Transform child = bar.transform.GetChild(i);
            if (!child.gameObject.activeSelf || child.GetComponent<Button>() == null)
                continue;
            if (child.name == "ButtonSelectScenePageNext")
                continue;
            if (IsSelectScenePage2(child.name))
                SelectScenePage2Buttons.Add(child.gameObject);
            else
                SelectScenePage1Buttons.Add(child.gameObject);
        }

        ShowSelectScenePage(0);
        StyleSceneBarButtons();
        for (int i = 0; i < bar.transform.childCount; i++)
        {
            Button button = bar.transform.GetChild(i).GetComponent<Button>();
            if (button == null)
                continue;
            button.onClick.RemoveListener(CloseOpenMessages);
            button.onClick.AddListener(CloseOpenMessages);
        }
    }

    void CloseOpenMessages()
    {
        if (ControllerBattle != null)
            ControllerBattle.CloseMessages();
    }

    void StyleSceneBarButtons()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
            return;
        RefreshFirstPageSceneFontSize(bar.transform);
        for (int i = 0; i < bar.transform.childCount; i++)
        {
            Button button = bar.transform.GetChild(i).GetComponent<Button>();
            if (button == null)
                continue;
            StyleSceneNavButton(button, button.interactable);
        }
    }

    // 生産のスピードボタンと同じグラデ。下の画面移動とページの矢印は白で塗る。
    void StyleSceneNavButton(Button button, bool open)
    {
        if (button == null)
            return;
        button.interactable = open;
        RgbButtonPressGlow glow = button.GetComponent<RgbButtonPressGlow>();
        if (glow != null)
            glow.UseTint = false;
        StylePixelSpeedButton(button.transform, Color.white);
        if (!open)
            EnsureButtonNeon(button.transform, Color.white, false, false);
        RestoreCatalogBadgeInk(button.transform);
        PlaceSceneIcon(button, open);
        if (IsScenePageArrow(button.name))
            StyleScenePageArrowLabel(SceneButtonLabel(button));
        else
            StyleSceneButtonLabelOutline(SceneButtonLabel(button));
    }

    static bool IsScenePageArrow(string name)
    {
        return name == "ButtonSelectScenePagePrev" || name == "ButtonSelectScenePageNext";
    }

    // ページ矢印も太字。機能ボタンより大きくする。
    static void StyleScenePageArrowLabel(Text label)
    {
        if (label == null)
            return;
        label.fontStyle = FontStyle.Bold;
        label.resizeTextForBestFit = false;
        label.fontSize = 48;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        StyleSceneButtonLabelOutline(label);
    }

    static readonly string[] SceneIconFiles =
    {
        "RGB生産_1024x1024.png",
        "ピクセル生産_1024x1024.png",
        "キャラ生産_1024x1024.png",
        "合成_1024x1024.png",
        "バトル_1024x1024.png",
        "回復_1024x1024.png",
    };

    public static Sprite ProductionPlaceIcon(Place place)
    {
        if (place == Place.CreateR || place == Place.CreateG || place == Place.CreateB)
            return SceneIconSprite("RGB生産_1024x1024.png");
        if (place == Place.CreatePixel)
            return SceneIconSprite("ピクセル生産_1024x1024.png");
        if (place == Place.CreateCharacter)
            return SceneIconSprite("キャラ生産_1024x1024.png");
        if (place == Place.Hospital)
            return SceneIconSprite("回復_1024x1024.png");
        if (place == Place.Battle)
            return SceneIconSprite("バトル_1024x1024.png");
        return null;
    }

    public static Sprite FeatureIcon(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;
        return SceneIconSprite(fileName);
    }
    static readonly Dictionary<string, Sprite> SceneIconSprites = new Dictionary<string, Sprite>();

    static string SceneIconFile(string buttonName)
    {
        if (buttonName == "ButtonSelectSceneRGBProduction")
            return "RGB生産_1024x1024.png";
        if (buttonName == "ButtonSelectScenePixelProduction")
            return "ピクセル生産_1024x1024.png";
        if (buttonName == "ButtonSelectSceneCharacterProduction")
            return "キャラ生産_1024x1024.png";
        if (buttonName == "ButtonFusionScene")
            return "合成_1024x1024.png";
        if (buttonName == "ButtonSelectSceneBattleStage")
            return "バトル_1024x1024.png";
        if (buttonName == "ButtonSelectSceneRestArea" || buttonName.Contains("Hospital"))
            return "回復_1024x1024.png";
        return null;
    }

    static void CopySceneIconsFolder(string sourceDirectory)
    {
        if (string.IsNullOrEmpty(sourceDirectory) || !Directory.Exists(sourceDirectory))
            return;
        string destDir = Path.Combine(Application.persistentDataPath, "icon");
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        string[] files = Directory.GetFiles(sourceDirectory, "*.png", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++)
            File.Copy(files[i], Path.Combine(destDir, Path.GetFileName(files[i])), true);
    }

    IEnumerator CopySceneIconsAndroid()
    {
        string destDir = Path.Combine(Application.persistentDataPath, "icon");
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        for (int i = 0; i < SceneIconFiles.Length; i++)
        {
            string fileName = SceneIconFiles[i];
            string path = Application.streamingAssetsPath + "/icon/" + fileName;
            using (UnityWebRequest www = UnityWebRequest.Get(path))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.Success)
                    File.WriteAllBytes(Path.Combine(destDir, fileName), www.downloadHandler.data);
            }
        }
    }

    public static Sprite GetSceneFeatureIcon(string fileName)
    {
        return SceneIconSprite(fileName);
    }

    static Sprite SceneIconSprite(string fileName)
    {
        Sprite cached;
        if (SceneIconSprites.TryGetValue(fileName, out cached) && cached != null)
            return cached;
        string persistent = Path.Combine(Application.persistentDataPath, "icon", fileName);
        string streaming = Path.Combine(Application.streamingAssetsPath, "icon", fileName);
        string path = File.Exists(persistent) ? persistent : null;
        if (path == null && File.Exists(streaming))
            path = streaming;
        if (path == null)
            return null;
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception)
        {
            return null;
        }
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes))
        {
            Destroy(texture);
            return null;
        }
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        SceneIconSprites[fileName] = sprite;
        return sprite;
    }

    void PlaceSceneIcon(Button button, bool open)
    {
        string fileName = SceneIconFile(button.name);
        if (fileName == null)
            return;
        Sprite sprite = SceneIconSprite(fileName);
        Transform existing = button.transform.Find("SceneIcon");
        if (sprite == null)
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            return;
        }

        Image icon = existing != null ? existing.GetComponent<Image>() : null;
        if (icon == null)
        {
            GameObject obj = new GameObject("SceneIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button.transform, false);
            icon = obj.GetComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
        }
        icon.sprite = sprite;
        icon.color = open ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
        icon.gameObject.SetActive(true);

        RectTransform buttonRect = button.GetComponent<RectTransform>();
        float height = SceneButtonEdge(buttonRect, false);
        float width = SceneButtonEdge(buttonRect, true);
        bool firstPage = !IsSelectScenePage2(button.name);
        if (firstPage && FirstPageSceneFontSize <= 0 && button.transform.parent != null)
            RefreshFirstPageSceneFontSize(button.transform.parent);
        int fontSize = 24;
        float textH = 32f;
        if (firstPage)
        {
            fontSize = FirstPageSceneFontSize > 0 ? FirstPageSceneFontSize : 28;
            textH = fontSize + 12f;
        }
        // アイコンを少し小さくして、ラベルを大きくする余白を確保する。
        float iconSize = height * 0.52f;
        float gap = 2f;
        float block = iconSize + gap + textH;
        float iconY = block * 0.5f - iconSize * 0.5f;
        float textY = -block * 0.5f + textH * 0.5f;

        RectTransform rect = icon.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, iconY);
        rect.sizeDelta = new Vector2(iconSize, iconSize);

        Text label = SceneButtonLabel(button);
        if (label != null)
        {
            RectTransform textRect = label.rectTransform;
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = new Vector2(0f, textY);
            textRect.sizeDelta = new Vector2(width - 4f, textH);
            label.supportRichText = false;
            label.resizeTextForBestFit = false;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = firstPage ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
            label.gameObject.SetActive(true);
            if (button.name == "ButtonSelectSceneRGBProduction")
                label.text = "RGB生産";
            NormalizeSceneButtonLabelFont(label, button);
            StyleSceneButtonLabelOutline(label);
            label.transform.SetAsLastSibling();
        }
        Transform badge = button.transform.Find("ImageCatalogBadge");
        if (badge != null)
            badge.SetAsLastSibling();
    }

    static Text SceneButtonLabel(Button button)
    {
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            Transform parent = labels[i].transform.parent;
            if (parent != null && parent.name == "ImageCatalogBadge")
                continue;
            return labels[i];
        }
        return null;
    }

    // RGB生産と同じフォントに揃える。太さは Bold。
    static void NormalizeSceneButtonLabelFont(Text label, Button button)
    {
        if (label == null)
            return;
        label.fontStyle = FontStyle.Bold;
        if (button != null && button.transform.parent != null)
        {
            Transform rgb = button.transform.parent.Find("ButtonSelectSceneRGBProduction");
            Text rgbLabel = rgb != null ? SceneButtonLabel(rgb.GetComponent<Button>()) : null;
            if (rgbLabel != null && rgbLabel.font != null)
                label.font = rgbLabel.font;
        }
        if (label.font == null)
        {
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }

    // 画面下の機能ボタン。白い光だとアイコンに溶けるので、文字の周りを黒で縁取る。
    static void StyleSceneButtonLabelOutline(Text label)
    {
        if (label == null)
            return;
        label.fontStyle = FontStyle.Bold;
        GaugeTextGlow glow = label.GetComponent<GaugeTextGlow>();
        if (glow != null)
            glow.enabled = false;
        Outline outline = label.GetComponent<Outline>();
        if (outline == null)
            outline = label.gameObject.AddComponent<Outline>();
        Color edge = new Color(0f, 0f, 0f, 0.95f);
        Vector2 distance = new Vector2(1.5f, -1.5f);
        if (outline.effectColor != edge)
            outline.effectColor = edge;
        if (outline.effectDistance != distance)
            outline.effectDistance = distance;
        label.SetVerticesDirty();
    }

    // 1画面目のラベルは、いちばん長い文字が1行に収まる最大のサイズで揃える。
    void RefreshFirstPageSceneFontSize(Transform bar)
    {
        if (bar == null)
            return;
        Canvas.ForceUpdateCanvases();
        int chosen = 40;
        bool found = false;
        for (int i = 0; i < bar.childCount; i++)
        {
            Button button = bar.GetChild(i).GetComponent<Button>();
            if (button == null || IsSelectScenePage2(button.name) || SceneIconFile(button.name) == null)
                continue;
            Text label = SceneButtonLabel(button);
            if (label == null || label.font == null)
                continue;
            string text = button.name == "ButtonSelectSceneRGBProduction" ? "RGB生産" : label.text;
            if (string.IsNullOrEmpty(text))
                continue;
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            float width = SceneButtonEdge(buttonRect, true);
            float height = SceneButtonEdge(buttonRect, false);
            int cap = SceneLabelSizeCap(height);
            int fit = FitSingleLineFontSize(label, text, width - 4f, cap, 18);
            if (fit < 0)
                fit = 26;
            if (!found || fit < chosen)
                chosen = fit;
            found = true;
        }
        if (found)
            FirstPageSceneFontSize = chosen;
    }

    static int SceneLabelSizeCap(float height)
    {
        float iconSize = height * 0.52f;
        float maxTextH = height - iconSize - 4f;
        int cap = Mathf.FloorToInt(maxTextH - 8f);
        if (cap > 44)
            cap = 44;
        if (cap < 18)
            cap = 18;
        return cap;
    }

    static int FitSingleLineFontSize(Text label, string text, float maxWidth, int maxSize, int minSize)
    {
        if (label == null || label.font == null || string.IsNullOrEmpty(text))
            return -1;
        if (maxSize < minSize)
            maxSize = minSize;
        if (maxWidth < 8f)
            return minSize;
        if (SceneLabelWidth(label, text, maxSize) <= 0.5f)
            return -1;
        int low = minSize;
        int high = maxSize;
        int best = minSize;
        while (low <= high)
        {
            int mid = (low + high) / 2;
            float width = SceneLabelWidth(label, text, mid);
            if (width > 0.5f && width <= maxWidth)
            {
                best = mid;
                low = mid + 1;
            }
            else
                high = mid - 1;
        }
        return best;
    }

    static float SceneLabelWidth(Text label, string text, int fontSize)
    {
        TextGenerationSettings settings = label.GetGenerationSettings(new Vector2(4096f, 256f));
        settings.fontSize = fontSize;
        settings.fontStyle = FontStyle.Bold;
        settings.horizontalOverflow = HorizontalWrapMode.Overflow;
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        settings.generateOutOfBounds = true;
        settings.resizeTextForBestFit = false;
        settings.updateBounds = true;
        float unit = label.pixelsPerUnit;
        if (unit < 0.01f)
            unit = 1f;
        settings.scaleFactor = unit;
        float raw = label.cachedTextGeneratorForLayout.GetPreferredWidth(text, settings);
        return raw / unit;
    }

    static float SceneButtonEdge(RectTransform buttonRect, bool width)
    {
        float value = 0f;
        if (buttonRect != null)
            value = width ? buttonRect.rect.width : buttonRect.rect.height;
        if (value < 48f && buttonRect != null)
            value = width ? buttonRect.sizeDelta.x : buttonRect.sizeDelta.y;
        if (value < 48f)
            value = width ? 160f : 128f;
        return value;
    }

    static void RestoreCatalogBadgeInk(Transform button)
    {
        Transform badge = button.Find("ImageCatalogBadge");
        if (badge == null)
            return;
        Text label = badge.GetComponentInChildren<Text>(true);
        if (label == null)
            return;
        label.color = Color.white;
        GaugeTextGlow glow = label.GetComponent<GaugeTextGlow>();
        if (glow == null)
            return;
        glow.Glow = new Color(0f, 0f, 0f, 0f);
        glow.Spread = 0f;
        label.SetVerticesDirty();
    }

    static void SilenceSceneSwitch(Button button)
    {
        int count = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
    }

    static bool IsSelectScenePage2(string name)
    {
        return name == "ButtonSelectScenePagePrev"
            || name == "ButtonImportCharacter"
            || name.Contains("Page2");
    }

    void ShowSelectScenePagePrev()
    {
        ShowSelectScenePage(SelectScenePage - 1);
    }

    void ShowSelectScenePageNext()
    {
        ShowSelectScenePage(SelectScenePage + 1);
    }

    void ShowSelectScenePage(int page)
    {
        if (page < 0)
            page = 0;
        if (page > 1)
            page = 1;
        SelectScenePage = page;
        bool first = page == 0;
        for (int i = 0; i < SelectScenePage1Buttons.Count; i++)
        {
            if (SelectScenePage1Buttons[i] != null)
                SelectScenePage1Buttons[i].SetActive(first);
        }
        for (int i = 0; i < SelectScenePage2Buttons.Count; i++)
        {
            if (SelectScenePage2Buttons[i] != null)
                SelectScenePage2Buttons[i].SetActive(!first);
        }
        if (ButtonSelectScenePageNext != null)
            ButtonSelectScenePageNext.gameObject.SetActive(first);
        RefreshCatalogBadge();
        PlaceCharacterStopPixels();
        RefreshPixelAttention();
    }

    public void ClearCatalogNew(uint characterId)
    {
        if (characterId == 0)
            return;
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId || !character.CatalogNew)
            return;
        character.CatalogNew = false;
        CatalogNewMark.Hide(characterId);
        RefreshCatalogBadge();
        SaveGame();
    }

    int CountCatalogNew()
    {
        int count = 0;
        if (CharactersAll == null)
            return 0;
        int last = CharactersAll.Length - 1;
        if (last > Constants.CHARACTERS_ALL_NUM)
            last = Constants.CHARACTERS_ALL_NUM;
        for (int i = 1; i <= last; i++)
        {
            CharacterClass character = CharactersAll[i];
            if (character != null && character.ID == (uint)i && character.CatalogNew)
                count++;
        }
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character != null && character.CatalogNew)
                count++;
        });
        return count;
    }

    void RefreshCatalogBadge()
    {
        int count = CountCatalogNew();
        bool catalogOpen = CatalogSceneButton != null && CatalogSceneButton.activeInHierarchy;
        PaintCatalogBadge(CatalogBadge, CatalogBadgeText, catalogOpen ? count : 0);
        bool arrowOpen = !catalogOpen
            && ButtonSelectScenePageNext != null
            && ButtonSelectScenePageNext.gameObject.activeInHierarchy;
        PaintCatalogBadge(CatalogArrowBadge, CatalogArrowBadgeText, arrowOpen ? count : 0);
    }

    static void PaintCatalogBadge(Image badge, Text label, int count)
    {
        if (badge == null)
            return;
        if (count <= 0)
        {
            badge.gameObject.SetActive(false);
            return;
        }
        badge.gameObject.SetActive(true);
        badge.transform.SetAsLastSibling();
        if (label != null)
            label.text = count.ToString();
    }

    void EnsureCatalogBadge(Transform parent, ref Image badge, ref Text label)
    {
        if (parent == null)
            return;
        if (badge == null)
        {
            Transform existing = parent.Find("ImageCatalogBadge");
            if (existing != null)
                badge = existing.GetComponent<Image>();
        }
        if (badge == null)
        {
            GameObject obj = new GameObject("ImageCatalogBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(parent, false);
            badge = obj.GetComponent<Image>();
            badge.raycastTarget = false;
            badge.sprite = CatalogCircleSprite();
            badge.color = new Color(0.86f, 0.16f, 0.16f, 1f);
            badge.type = Image.Type.Simple;
            RectTransform rect = badge.rectTransform;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-18f, -18f);
            rect.sizeDelta = new Vector2(36f, 36f);

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(obj.transform, false);
            label = textObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 22;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 22;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }
        else if (label == null)
            label = badge.GetComponentInChildren<Text>();
        badge.gameObject.SetActive(false);
    }

    static Sprite CatalogCircleSprite()
    {
        if (CatalogBadgeCircle != null)
            return CatalogBadgeCircle;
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
        CatalogBadgeCircle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return CatalogBadgeCircle;
    }

    Button FindSceneBarButton(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing == null)
            return null;
        return existing.GetComponent<Button>();
    }

    static Transform FindChildTrimmed(Transform parent, string name)
    {
        if (parent == null || string.IsNullOrEmpty(name))
            return null;
        string want = name.Trim();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name.Trim() == want)
                return child;
        }
        return parent.Find(name);
    }

    Button EnsureSceneBarButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color)
    {
        Transform existing = parent.Find(name);
        GameObject buttonObject = existing != null ? existing.gameObject : null;
        if (buttonObject == null)
        {
            buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.AddComponent<Button>();
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 28;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        if (buttonObject.GetComponent<Button>() == null)
            buttonObject.AddComponent<Button>();
        if (buttonObject.GetComponent<Image>() == null)
            buttonObject.AddComponent<Image>();

        Text labelText = buttonObject.GetComponentInChildren<Text>();
        if (labelText != null)
            labelText.text = label;
        Image image = buttonObject.GetComponent<Image>();
        if (image != null)
            image.color = color;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return buttonObject.GetComponent<Button>();
    }

    void EnsureHospitalSceneButton(Transform bar, Button importButton)
    {
        if (bar == null)
            return;
        const string name = "ButtonHospitalScenePage2";
        Transform existing = FindHospitalSceneButton(bar);
        bool created = existing == null;
        GameObject buttonObject = created ? null : existing.gameObject;
        if (created)
        {
            buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buttonObject.transform.SetParent(bar, false);
            buttonObject.AddComponent<Button>();
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 28;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = "回復";
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "回復";
        if (created)
        {
            Image image = buttonObject.GetComponent<Image>();
            if (image != null)
                image.color = new Color(0.62f, 0.28f, 0.34f, 1f);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            RectTransform importRect = importButton != null ? importButton.GetComponent<RectTransform>() : null;
            if (importButton != null)
            {
                Image importImage = importButton.GetComponent<Image>();
                if (importImage != null && importImage.sprite != null && image != null)
                {
                    image.sprite = importImage.sprite;
                    image.type = importImage.type;
                }
            }
            Vector2 size = importRect != null ? importRect.sizeDelta : new Vector2(180f, 128f);
            if (size.x < 40f)
                size.x = 180f;
            if (size.y < 40f)
                size.y = 128f;
            Vector2 pos = importRect != null ? importRect.anchoredPosition : Vector2.zero;
            pos.x += size.x + 12f;
            rect.anchorMin = importRect != null ? importRect.anchorMin : new Vector2(0.5f, 0.5f);
            rect.anchorMax = importRect != null ? importRect.anchorMax : new Vector2(0.5f, 0.5f);
            rect.pivot = importRect != null ? importRect.pivot : new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        button.onClick.RemoveListener(PushButtonSelectSceneHospital);
        button.onClick.AddListener(PushButtonSelectSceneHospital);
        ButtonHospital = button;
        ApplyHospitalButtonLock();
    }

    // スライムの森30階のクエスト（ID55）を受け取ると、回復が押せる。倒れたキャラの回復自体は、開く前も進む。
    void ApplyHospitalButtonLock()
    {
        if (ButtonHospital == null)
            return;

        bool open = IsMainFeatureOpen(MainFeature.Recovery);
        StyleSceneNavButton(ButtonHospital, open);
    }

    static Transform FindHospitalSceneButton(Transform bar)
    {
        Transform fallback = null;
        for (int i = 0; i < bar.childCount; i++)
        {
            Transform child = bar.GetChild(i);
            string childName = child.name;
            if (childName == "ButtonSelectSceneRestArea" || childName.Contains("RestArea"))
                return child;
            if (childName == "ButtonHospitalScenePage2" || childName.Contains("Hospital"))
                fallback = child;
        }
        return fallback;
    }

    public int ImportedCharacterCount()
    {
        return ImportedCharacters.Count;
    }

    public void ForEachImportedCharacter(System.Action<CharacterClass> visit)
    {
        ImportedCharacters.ForEach(visit);
    }

    public bool TryPrepareImport(byte[] pngBytes, out string message)
    {
        return ImportedCharacters.TryPrepare(pngBytes, IsBattleStageCleared, BattleBalance, out message);
    }

    public CharacterClass PreparedImportCharacter()
    {
        return ImportedCharacters.PreparedCharacter();
    }

    public bool CommitPreparedImport(string name, out string message)
    {
        CharacterClass character = PreparedImportCharacter();
        bool named = character != null && !string.IsNullOrWhiteSpace(name);
        if (named && !ImportRgbReady(character, out message))
            return false;
        if (named && ImportedCharacters.NameTaken(name))
        {
            message = "同じ名前は使えません。";
            return false;
        }
        if (named && !TrySpendImportRgb(character, out message))
            return false;
        bool added = ImportedCharacters.CommitPrepared(name, out message);
        if (!added)
        {
            if (named)
                RefundImportRgb(character);
            return false;
        }
        UpdateRGBProductionScene();
        RefreshMessages();
        SaveGame();
        ShowCharacterOwnedNum();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        return true;
    }

    public void DiscardPreparedImport()
    {
        ImportedCharacters.DiscardPrepared();
    }

    public bool TryPrepareRetouch(uint targetId, byte[] pngBytes, out string message)
    {
        if (IsInRunningBattle(targetId))
        {
            message = "バトル中は手直しできません";
            return false;
        }
        return ImportedCharacters.TryPrepareRetouch(targetId, pngBytes, IsBattleStageCleared, BattleBalance, out message);
    }

    public CharacterClass PreparedRetouchCharacter()
    {
        return ImportedCharacters.PreparedRetouchCharacter();
    }

    public CharacterClass RetouchTargetCharacter()
    {
        uint id = ImportedCharacters.PreparedRetouchTargetId();
        return id == 0 ? null : ImportedCharacters.Find(id);
    }

    public ImportRetouchDiff PreparedRetouchDiff()
    {
        return ImportedCharacters.PreparedRetouchDiff();
    }

    public bool PreparedRetouchRequiresPay()
    {
        return ImportedCharacters.PreparedRetouchRequiresPay();
    }

    public void DiscardPreparedRetouch()
    {
        ImportedCharacters.DiscardPreparedRetouch();
    }

    public int RetouchTicketCount()
    {
        return GetItemCount(ItemIds.RetouchTicket);
    }

    public int AttributeChangeTicketCount()
    {
        return GetItemCount(ItemIds.AttributeChangeTicket);
    }

    // 属性チェンジの解除。広告を最後まで見たら onGranted。チケット消費は後で足す。
    public void WatchAttributeChangeAd(Action onGranted)
    {
        if (_adBusy)
            return;
        if (AdWatchConfirm)
        {
            ShowConfirm(AdConfirmMessage("広告が流れますよろしいですか？"), () => PlayAttributeChangeAd(onGranted), true);
            return;
        }
        PlayAttributeChangeAd(onGranted);
    }

    void PlayAttributeChangeAd(Action onGranted)
    {
        if (_adBusy)
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        if (!AdService.TryShowRewarded(
            () =>
            {
                _adBusy = false;
                Idle.NoteAdSuccess();
                GrantAdWatchBonus();
                if (onGranted != null)
                    onGranted();
            },
            () => { _adBusy = false; }))
        {
            _adBusy = false;
        }
#else
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    public bool ChangeImportedAttribute(uint id, CharacterType type, out string message)
    {
        if (IsInRunningBattle(id))
        {
            message = "バトル中は属性チェンジできません";
            return false;
        }
        bool changed = ImportedCharacters.TryChangeAttribute(id, type, BattleBalance, out message);
        if (!changed)
            return false;
        SaveGame();
        ShowCharacterOwnedNum();
        RefreshProductionAssignmentViews();
        RefreshProductionFigures();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
        return true;
    }

    // 手直しの有料解除。広告を最後まで見たら onGranted。チケット消費は後で足す。
    public void WatchRetouchUnlockAd(Action onGranted)
    {
        if (_adBusy)
            return;
        if (AdWatchConfirm)
        {
            ShowConfirm(AdConfirmMessage("広告が流れますよろしいですか？"), () => PlayRetouchUnlockAd(onGranted), true);
            return;
        }
        PlayRetouchUnlockAd(onGranted);
    }

    void PlayRetouchUnlockAd(Action onGranted)
    {
        if (_adBusy)
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        if (!AdService.TryShowRewarded(
            () =>
            {
                _adBusy = false;
                Idle.NoteAdSuccess();
                GrantAdWatchBonus();
                if (onGranted != null)
                    onGranted();
            },
            () => { _adBusy = false; }))
        {
            _adBusy = false;
        }
#else
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    public bool CommitPreparedRetouch(out string message)
    {
        CharacterClass preview = PreparedRetouchCharacter();
        CharacterClass target = RetouchTargetCharacter();
        if (preview == null || target == null)
        {
            message = "画像をキャラにできませんでした。";
            return false;
        }
        if (IsInRunningBattle(target.ID))
        {
            message = "バトル中は手直しできません";
            return false;
        }
        if (!TrySpendImportRgb(preview, out message))
            return false;
        uint targetId = target.ID;
        int oldGlowKey = target.ImageTexture2D != null ? target.ImageTexture2D.GetInstanceID() : 0;
        bool replaced = ImportedCharacters.CommitPreparedRetouch(BattleBalance, out message);
        if (!replaced)
        {
            RefundImportRgb(preview);
            return false;
        }
        ReleaseOwnedListGlow(oldGlowKey);
        InvalidateCharacterPortraitCaches(targetId);
        RebuildProducedSilhouetteIfNeeded(targetId);
        UpdateRGBProductionScene();
        RefreshMessages();
        SaveGame();
        ShowCharacterOwnedNum();
        RefreshProductionAssignmentViews();
        RefreshProductionFigures();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerHospital != null && PanelHospital != null && PanelHospital.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerHospital.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
        return true;
    }

    public void NoteSharedPicturesReplaced()
    {
        List<uint> ids = new List<uint>();
        ShareStageLibrary.TakeReplacedPictures(ids);
        if (ids.Count == 0)
            return;
        for (int i = 0; i < ids.Count; i++)
        {
            InvalidateCharacterPortraitCaches(ids[i]);
            RebuildProducedSilhouetteIfNeeded(ids[i]);
        }
        UpdateRGBProductionScene();
        RefreshProductionAssignmentViews();
        RefreshProductionFigures();
        ShowCharacterOwnedNum();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerHospital != null && PanelHospital != null && PanelHospital.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerHospital.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
    }

    void InvalidateCharacterPortraitCaches(uint characterId)
    {
        if (characterId == 0)
            return;
        if (ControllerCatalog != null)
            ControllerCatalog.InvalidatePortrait(characterId);
        if (ControllerFusion != null)
            ControllerFusion.InvalidatePortrait(characterId);
        if (ControllerBattle != null)
            ControllerBattle.InvalidatePortrait(characterId);
        if (ControllerHospital != null)
            ControllerHospital.InvalidatePortrait(characterId);
    }

    // 手直しで絵が変わったら、生産中の進捗はピクセルを戻して新シルエットからやり直す。
    void RebuildProducedSilhouetteIfNeeded(uint characterId)
    {
        if (characterId == 0 || CharactersIDProducedCharacter == null)
            return;
        for (int i = 1; i < CharactersIDProducedCharacter.Length; i++)
        {
            if (CharactersIDProducedCharacter[i] != characterId)
                continue;
            ReductionPixelsProductionCharacter(i);
            UpdateProductionCharacterProgressImage(i);
        }
    }

    static void RefreshOwnedListPortrait(Transform button, CharacterClass character)
    {
        if (button == null || character == null || character.ImageTexture2D == null)
            return;
        Image portrait = button.GetComponent<Image>();
        if (portrait == null)
            return;
        Sprite previous = portrait.sprite;
        if (previous != null && previous.texture == character.ImageTexture2D)
            return;
        character.ImageTexture2D.filterMode = FilterMode.Point;
        int size = character.Size > 0 ? character.Size : character.ImageTexture2D.width;
        if (size > character.ImageTexture2D.width)
            size = character.ImageTexture2D.width;
        if (size > character.ImageTexture2D.height)
            size = character.ImageTexture2D.height;
        if (size < 1)
            return;
        Sprite sprite = Sprite.Create(character.ImageTexture2D, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        MarkRuntime(sprite);
        portrait.sprite = sprite;
        portrait.type = Image.Type.Simple;
        portrait.preserveAspect = false;
        portrait.color = Color.white;
        // プレハブや Resources の Sprite は Destroy しない。実行時に MarkRuntime したものだけ消す。
        if (previous != null && previous != sprite)
            DestroyRuntime(previous);
    }

    // 読み込みは、各ピクセルの R・G・B を足した分を所持から払う。
    public string ImportRgbCostText(CharacterClass character, out bool affordable)
    {
        affordable = false;
        ulong red;
        ulong green;
        ulong blue;
        if (!ImportRgbCost(character, out red, out green, out blue))
            return "このキャラのRGBを計算できません。";
        affordable = CurR >= red && CurG >= green && CurB >= blue;
        return "消費 R " + UiNumber.Format(red) + "  G " + UiNumber.Format(green) + "  B " + UiNumber.Format(blue);
    }

    public bool TryImportRgbCost(CharacterClass character, out ulong red, out ulong green, out ulong blue, out bool affordable)
    {
        affordable = false;
        if (!ImportRgbCost(character, out red, out green, out blue))
            return false;
        affordable = CurR >= red && CurG >= green && CurB >= blue;
        return true;
    }

    public string ImportRgbShortageText(ulong red, ulong green, ulong blue)
    {
        return "RGBが足りません。所持 "
            + RgbHeldText("R", CurR, red)
            + "  "
            + RgbHeldText("G", CurG, green)
            + "  "
            + RgbHeldText("B", CurB, blue);
    }

    static string RgbHeldText(string name, ulong held, ulong need)
    {
        string body = name + " " + UiNumber.Format(held);
        if (held >= need)
            return body;
        return "<color=#FF6157>" + body + "</color>";
    }

    bool ImportRgbReady(CharacterClass character, out string message)
    {
        message = null;
        ulong red;
        ulong green;
        ulong blue;
        bool affordable;
        if (!TryImportRgbCost(character, out red, out green, out blue, out affordable))
        {
            message = "このキャラのRGBを計算できません。";
            return false;
        }
        if (!affordable)
        {
            message = ImportRgbShortageText(red, green, blue);
            return false;
        }
        return true;
    }

    bool TrySpendImportRgb(CharacterClass character, out string message)
    {
        message = null;
        ulong red;
        ulong green;
        ulong blue;
        if (!ImportRgbCost(character, out red, out green, out blue))
        {
            message = "このキャラのRGBを計算できません。";
            return false;
        }
        if (CurR < red || CurG < green || CurB < blue)
        {
            message = ImportRgbShortageText(red, green, blue);
            return false;
        }
        CurR -= red;
        CurG -= green;
        CurB -= blue;
        return true;
    }

    void RefundImportRgb(CharacterClass character)
    {
        ulong red;
        ulong green;
        ulong blue;
        if (!ImportRgbCost(character, out red, out green, out blue))
            return;
        CurR += red;
        CurG += green;
        CurB += blue;
        UpdateRGBProductionScene();
    }

    static bool ImportRgbCost(CharacterClass character, out ulong red, out ulong green, out ulong blue)
    {
        red = 0;
        green = 0;
        blue = 0;
        if (character == null || character.ImageTexture2D == null)
            return false;
        red = character.SumPixelR;
        green = character.SumPixelG;
        blue = character.SumPixelB;
        return true;
    }

    public bool DeleteImportedCharacter(uint id, out string message)
    {
        message = null;
        CharacterClass character = ImportedCharacters.Find(id);
        if (character == null || character.ID != id)
        {
            message = "そのキャラはいません。";
            return false;
        }
        if (IsInRunningBattle(id))
        {
            message = "出撃中なので消せません。バトルを終えてから消してください。";
            return false;
        }

        string name = string.IsNullOrWhiteSpace(character.Name) ? "ななし" : character.Name.Trim();
        ReleaseCharacterFromProduction(id);
        ClearBattlePartyCharacter(id);
        ClearProducedCharacter(id);
        RefreshProductionAssignmentViews();
        RefreshProductionFigures();
        int glowKey = character.ImageTexture2D != null ? character.ImageTexture2D.GetInstanceID() : 0;
        if (!ImportedCharacters.TryRemove(id))
        {
            message = "消せませんでした。";
            return false;
        }
        ReleaseOwnedListGlow(glowKey);
        ShowCharacterOwnedNum();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
        SaveGame();
        message = name + " を消しました。";
        return true;
    }

    public bool RenameImportedCharacter(uint id, string name, out string message)
    {
        if (!ImportedCharacters.TryRename(id, name, out message))
            return false;
        CharacterClass renamed = ImportedCharacters.Find(id);
        if (ControllerBattle != null && renamed != null)
            ControllerBattle.RenameAlly(id, renamed.Name);
        ShowCharacterOwnedNum();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
        SaveGame();
        return true;
    }

    public bool ApplyImportedSettings(uint id, string name, bool noEnemyFlip, out string message)
    {
        string before = null;
        CharacterClass current = ImportedCharacters.Find(id);
        if (current != null)
            before = current.Name;
        if (!ImportedCharacters.TryApplySettings(id, name, noEnemyFlip, out message))
            return false;
        CharacterClass changed = ImportedCharacters.Find(id);
        if (ControllerBattle != null && changed != null && before != null
            && !string.Equals(before.Trim(), (changed.Name ?? "").Trim(), System.StringComparison.Ordinal))
            ControllerBattle.RenameAlly(id, changed.Name);
        ShowCharacterOwnedNum();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
        if (ControllerFusion != null && PanelFusion != null && PanelFusion.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerFusion.Refresh();
        if (ControllerBattleParty != null && PanelBattleParty != null)
        {
            CanvasGroup party = PanelBattleParty.GetComponent<CanvasGroup>();
            if (party != null && party.alpha > 0f)
                ControllerBattleParty.Refresh();
        }
        SaveGame();
        return true;
    }

    public bool IsInRunningBattle(uint characterId)
    {
        if (!IsBattleRunning() || ActiveBattlePartySet < 1)
            return false;
        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                if (BattlePartyCharacterIds[ActiveBattlePartySet, x, y] == characterId)
                    return true;
            }
        }
        return false;
    }

    void ClearProducedCharacter(uint characterId)
    {
        for (int i = 1; i <= Slots.CharacterSlots; i++)
        {
            if (i >= CharactersIDProducedCharacter.Length || CharactersIDProducedCharacter[i] != characterId)
                continue;
            CharactersIDProducedCharacter[i] = 0;
            ReductionPixelsProductionCharacter(i);
            UpdateProductionCharacterProgressImage(i);
        }
        UpdateProductionCharacterConsumeViews();
    }

    CharacterClass CharacterOf(uint id)
    {
        return ImportedCharacters.FindAny(CharactersAll, id);
    }

    ulong HelpCreates(uint id, int channel)
    {
        CharacterClass character = CharacterOf(id);
        if (character == null || character.Stats == null || character.Stats[0] == null || character.ID == 0)
            return 0;
        ulong produced;
        if (channel == 1)
            produced = character.Stats[0].GCreates;
        else if (channel == 2)
            produced = character.Stats[0].BCreates;
        else
            produced = character.Stats[0].RCreates;
        if (character.OwnedNumCur < 1)
            produced = HalfCeilMin1(produced);
        return produced;
    }

    // 所持0の生産は半分。端数は切り上げ、0は1。
    static ulong HalfCeilMin1(ulong amount)
    {
        if (amount <= 1)
            return 1;
        return (amount + 1) / 2;
    }

    static uint HalfCeilMin1(uint amount)
    {
        if (amount <= 1)
            return 1;
        return (amount + 1) / 2;
    }

    static int HalfCeilMin1(int amount)
    {
        if (amount <= 1)
            return 1;
        return (amount + 1) / 2;
    }

    void WireFusionButton()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
        {
            Debug.LogWarning("PanelSelectScene が見つかりません");
            return;
        }

        bool arrowsPlaced = bar.transform.Find("ButtonSelectScenePageNext") != null;
        if (!arrowsPlaced)
        {
            GameObject adButton = GameObject.Find("ButtonSelectScene7");
            if (adButton != null)
            {
                RectTransform adRect = adButton.GetComponent<RectTransform>();
                if (adRect != null)
                    adRect.anchoredPosition = new Vector2(0f, 4000f);
            }
        }

        Transform existing = bar.transform.Find("ButtonFusionScene");
        if (existing == null)
            existing = bar.transform.Find("ButtonFusionScenePage2");
        GameObject buttonObject = existing != null ? existing.gameObject : null;
        if (buttonObject == null && arrowsPlaced)
        {
            Debug.LogWarning("合成ボタンがありません。PanelSelectScene の子に ButtonFusionScene を置いてください");
            return;
        }
        if (buttonObject == null)
        {
            buttonObject = new GameObject("ButtonFusionScene", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buttonObject.transform.SetParent(bar.transform, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.25f, 0.48f, 0.75f, 1f);
            buttonObject.AddComponent<Button>();
            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 28;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = "合成";
            text.raycastTarget = false;
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }

        if (existing == null)
        {
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(450f, 0f);
            rect.sizeDelta = new Vector2(128f, 128f);
        }

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        button.onClick.RemoveListener(PushButtonSelectSceneFusion);
        button.onClick.AddListener(PushButtonSelectSceneFusion);
        ButtonFusion = button;
        ApplyFusionButtonLock();
    }

    // 合成15回のクエストを受け取ると、読み込みが押せる。
    void ApplyImportButtonLock()
    {
        if (ButtonImport == null)
            return;

        bool open = IsMainFeatureOpen(MainFeature.Import);
        StyleSceneNavButton(ButtonImport, open);
    }

    // 敵を50体倒すクエストを受け取ると、合成が押せる。
    void ApplyFusionButtonLock()
    {
        if (ButtonFusion == null)
            return;

        bool open = Quests.FusionUnlocked;
        StyleSceneNavButton(ButtonFusion, open);
    }

    public bool TryFuse(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId)
            return false;

        long lives = character.OwnedNumCur > (ulong)long.MaxValue ? long.MaxValue : (long)character.OwnedNumCur;
        long count = character.FusionCount > (ulong)long.MaxValue ? long.MaxValue : (long)character.FusionCount;
        if (!FusionBonus.CanFuse(lives, count))
            return false;

        long cost = FusionBonus.NextCost(count);
        if (cost > int.MaxValue)
            cost = int.MaxValue;
        if (!character.ConsumeOwned((int)cost, true, BattleBalance.MaxLives))
            return false;
        if (character.FusionCount < ulong.MaxValue)
            character.FusionCount++;
        character.RebuildLevelStats(BattleBalance);
        if (ControllerBattle != null)
            ControllerBattle.ApplyAllyFusion(character);
        ShowCharacterOwnedNum();
        RefreshProductionFigures();
        SaveGame();
        return true;
    }

    void WireCatalogButton()
    {
        GameObject buttonObject = null;
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar != null)
        {
            for (int i = 0; i < bar.transform.childCount; i++)
            {
                Transform child = bar.transform.GetChild(i);
                if (child.name.Contains("Zukan") || child.name == "ButtonSelectScene6" || child.name == "ButtonSelectScene6Page2")
                {
                    buttonObject = child.gameObject;
                    break;
                }
            }
        }
        if (buttonObject == null)
            buttonObject = GameObject.Find("ButtonSelectSceneZukan");
        if (buttonObject == null)
            buttonObject = GameObject.Find("ButtonSelectScene6");
        if (buttonObject == null)
        {
            Debug.LogWarning("ButtonSelectSceneZukan が見つかりません");
            return;
        }

        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "図鑑";
        CatalogSceneButton = buttonObject;
        EnsureCatalogBadge(buttonObject.transform, ref CatalogBadge, ref CatalogBadgeText);

        Button button = buttonObject.GetComponent<Button>();
        if (button == null)
            return;
        button.onClick.RemoveListener(PushButtonSelectSceneCatalog);
        button.onClick.AddListener(PushButtonSelectSceneCatalog);
    }

    public void NoteEnemyDefeat(int size)
    {
        if (!Quests.DefaultsApplied)
            return;
        if (size < 1)
            size = 8;
        if (Quests.EnemyDefeats < ulong.MaxValue)
            Quests.EnemyDefeats++;
        Quests.NoteRecruitDefeat(size);
    }

    public bool IsNextEnemyDefeatGuaranteedRecruit(int size)
    {
        if (!Quests.DefaultsApplied)
            return false;
        if (size < 1)
            size = 8;
        ulong count = Quests.RecruitDefeatsOf(size);
        if (count >= ulong.MaxValue)
            return false;
        return BattleRewardCalculator.IsGuaranteedRecruitCount(count + 1, size);
    }

    public void MarkSharedCatalogDefeated(uint tempId)
    {
        if (!ShareStageLibrary.NoteTempDefeated(tempId))
            return;
        SaveGame();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
    }

    public void MarkCatalogDefeated(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId || character.CatalogOpened)
            return;
        character.CatalogOpened = true;
        SaveGame();
        if (ControllerCatalog != null && PanelCatalog != null && PanelCatalog.GetComponent<CanvasGroup>().alpha > 0f)
            ControllerCatalog.Refresh();
    }

    bool IsBattleStagePanelOpen()
    {
        if (PanelBattleStage == null)
            return false;
        CanvasGroup group = PanelBattleStage.GetComponent<CanvasGroup>();
        return group != null && group.alpha > 0f;
    }

    public void HideBattleStageKeepingShare()
    {
        if (ControllerBattleStage != null)
            ControllerBattleStage.ClearBattleEndedNote();
        if (PanelBattleStage != null)
            NotShowPanel(PanelBattleStage);
        RefreshBattleStandby();
    }

    void NotShowBattleStagePanel()
    {
        HideBattleStageKeepingShare();
        ShareStageBoard.HideIfAny();
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //キャラクターセレクト
    //キャラクター選択ボタンが押されたら
    public void OpenShareStageCharacterPick(Button cell, uint currentCharacterId)
    {
        if (cell == null || PanelSelectCharacter == null || ControllerCharacterSelect == null)
            return;
        ButtonCharacterTmp = cell;
        ShowPanel(PanelSelectCharacter);
        ControllerCharacterSelect.ShowPanelSelectShareStage(cell, currentCharacterId);
    }

    public void PushButtonSelectCharacter(string argButtonName)
    {
        //どのボタンで呼び出されたか保存
        ButtonCharacterTmp = GameObject.Find(argButtonName).GetComponent<Button>();

        //PanelSelectCharacterの表示
        ShowPanel(PanelSelectCharacter);
        if (ControllerBattlePartyClass.IsPersonButton(ButtonCharacterTmp))
        {
            if (!IsBattleAuthorPlacementOpen())
            {
                NotShowPanel(PanelSelectCharacter);
                return;
            }
            int slot = ControllerBattlePartyClass.PersonSlot(ButtonCharacterTmp);
            ControllerCharacterSelect.ShowPanelSelectBattlePerson(ButtonCharacterTmp,
                (int)GetBattlePartyPerson(ControllerBattleParty.GetCurrentSetIndex(), slot));
            return;
        }
        if (ControllerBattlePartyClass.IsCellButton(ButtonCharacterTmp))
        {
            int x, y;
            ControllerBattlePartyClass.GetCellPosition(ButtonCharacterTmp, out x, out y);
            ControllerCharacterSelect.ShowPanelSelectCharacterBattleParty(ButtonCharacterTmp,
                GetBattlePartyCharacter(ControllerBattleParty.GetCurrentSetIndex(), x, y));
            return;
        }
        ControllerCharacterSelect.ShowPanelSelectCharacter(ButtonCharacterTmp);
    }

    //キャラクターセレクトの戻るボタンが押されたら
    public void PushButtonBackSelectCharacter()
    {
        //どのボタンで呼び出されたか削除
        ButtonCharacterTmp = null;

        //PanelSelectCharacterの非表示
        ControllerCharacterSelect.NotShowPanelSelectCharacter();
        NotShowPanel(PanelSelectCharacter);
    }

    ////キャラクターセレクトのキャラクターボタンが押されたら
    //public void PushButtonSelectCharacterCharacter(uint argCharacterID)
    //{
    //    ControllerCharacterSelect.SelectCharacterCharacter(argCharacterID);
    //}

    //キャラクターセレクトの決定ボタンが押されたら
    public void PushButtonConfirmSelectCharacter()
    {
        if (ControllerCharacterSelect.RejectBattleProductionAssign(ButtonCharacterTmp))
            return;
        if (ButtonCharacterTmp != null && IsHospitalNurseButton(ButtonCharacterTmp))
        {
            int card = HospitalNurseCardIndex(ButtonCharacterTmp.name);
            int personId = ControllerCharacterSelect.GetSelectedPersonId();
            bool assigned = personId != 0
                ? TryAssignHospitalPerson(card, (uint)personId)
                : TryAssignHospitalNurse(card, ControllerCharacterSelect.GetSelectedCharacterID());
            if (!assigned)
                return;
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            if (ControllerHospital != null)
                ControllerHospital.RefreshIfVisible();
            return;
        }
        if (ButtonCharacterTmp != null && ControllerBattlePartyClass.IsPersonButton(ButtonCharacterTmp))
        {
            int slot = ControllerBattlePartyClass.PersonSlot(ButtonCharacterTmp);
            SetBattlePartyPerson(ControllerBattleParty.GetCurrentSetIndex(), slot, (uint)ControllerCharacterSelect.GetSelectedPersonId());
            ControllerBattleParty.Refresh();
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            SaveGame();
            return;
        }
        if (ButtonCharacterTmp != null && IsProductionWorkerButton(ButtonCharacterTmp))
        {
            int nursingPerson = ControllerCharacterSelect.GetSelectedPersonId();
            if (nursingPerson != 0)
                ReleaseHospitalPerson((uint)nursingPerson);
            else
                ReleaseHospitalNurse(ControllerCharacterSelect.GetSelectedCharacterID());
        }
        if (ButtonCharacterTmp != null && ControllerCharacterSelect.GetSelectedPersonId() != 0 && IsProductionWorkerButton(ButtonCharacterTmp))
        {
            AssignProductionPerson(ButtonCharacterTmp, ControllerCharacterSelect.GetSelectedPersonId());
            RefreshProductionAssignmentViews();
            if (ButtonCharacterTmp.name.Contains("ButtonPixelProductionCharacter"))
                UpdatePixelProductionScene();
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            SaveGame();
            return;
        }
        if (ControllerBattlePartyClass.IsCellButton(ButtonCharacterTmp))
        {
            SetBattlePartyCharacterFromSelectCharacter(ControllerCharacterSelect.GetSelectedCharacterID());
            return;
        }
        if (ShareStageBoard.IsCell(ButtonCharacterTmp))
        {
            ShareStageBoard.ApplyPickedCell(ButtonCharacterTmp, ControllerCharacterSelect.GetSelectedCharacterID());
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            return;
        }

        int producedIndex = -1;
        uint previousProducedId = 0;
        if (ButtonCharacterTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            producedIndex = ProductionSlotIndex(ButtonCharacterTmp.name);
            previousProducedId = CharactersIDProducedCharacter[producedIndex];
        }

        if (ButtonCharacterTmp != null && IsProductionWorkerButton(ButtonCharacterTmp))
            ClearProductionPerson(ButtonCharacterTmp);
        ControllerCharacterSelect.ConfirmSelectCharacter(ButtonCharacterTmp);
        if (ButtonCharacterTmp != null && IsProductionWorkerButton(ButtonCharacterTmp))
            RefreshProductionAssignmentViews();

        if (ButtonCharacterTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            //生産キャラが変わっても、色と進捗はそのまま続ける
            UpdatePixelProductionScene();
        }
        else
        if (producedIndex >= 0 && CharactersIDProducedCharacter[producedIndex] != previousProducedId)
        {
            //作る対象が変わったときだけ、使ったピクセルを戻して最初から。生産担当の変更ではここを通らない
            InitializeProgressProductionCharacter(producedIndex);
        }
        if (producedIndex >= 0)
            SetCharacterStockLabel(producedIndex);

        //どのボタンで呼び出されたか削除
        ButtonCharacterTmp = null;

        ControllerCharacterSelect.NotShowPanelSelectCharacter();
        NotShowPanel(PanelSelectCharacter);
        SaveGame();
    }

    //キャラクターセレクトの外すボタンが押されたら
    public void PushButtonRemoveCharacterSelect()
    {
        if (ButtonCharacterTmp != null && IsHospitalNurseButton(ButtonCharacterTmp))
        {
            int card = HospitalNurseCardIndex(ButtonCharacterTmp.name);
            TryAssignHospitalNurse(card, 0);
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            if (ControllerHospital != null)
                ControllerHospital.RefreshIfVisible();
            return;
        }
        if (ControllerBattlePartyClass.IsPersonButton(ButtonCharacterTmp))
        {
            int slot = ControllerBattlePartyClass.PersonSlot(ButtonCharacterTmp);
            SetBattlePartyPerson(ControllerBattleParty.GetCurrentSetIndex(), slot, 0);
            ControllerBattleParty.Refresh();
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            SaveGame();
            return;
        }
        if (ControllerBattlePartyClass.IsCellButton(ButtonCharacterTmp))
        {
            SetBattlePartyCharacterFromSelectCharacter(0);
            return;
        }
        if (ShareStageBoard.IsCell(ButtonCharacterTmp))
        {
            ShareStageBoard.ApplyPickedCell(ButtonCharacterTmp, 0);
            ButtonCharacterTmp = null;
            ControllerCharacterSelect.NotShowPanelSelectCharacter();
            NotShowPanel(PanelSelectCharacter);
            return;
        }

        if (ButtonCharacterTmp != null && IsProductionWorkerButton(ButtonCharacterTmp))
            ClearProductionPerson(ButtonCharacterTmp);
        ControllerCharacterSelect.RemoveCharacterSelect(ButtonCharacterTmp);

        if (ButtonCharacterTmp.name.Contains("ButtonPixelProductionCharacter"))
        {
            //外しても進捗は残す。次のキャラが続きから生産する
            UpdatePixelProductionScene();
        }
        else
        if (ButtonCharacterTmp.name.Contains("ButtonCharacterProducedCharacter"))
        {
            //生産対象を外したら、塗った分のピクセルを戻してシルエットを消す。生産担当を外してもここは通らない
            int ProductionIndex = ProductionSlotIndex(ButtonCharacterTmp.name);
            InitializeProgressProductionCharacter(ProductionIndex);
            SetCharacterStockLabel(ProductionIndex);
        }

        //どのボタンで呼び出されたか削除
        ButtonCharacterTmp = null;

        ControllerCharacterSelect.NotShowPanelSelectCharacter();
        NotShowPanel(PanelSelectCharacter);
        SaveGame();
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //カラーセレクト
    //ページDownかUpボタンが押されたら
    public void PushButtonPixelListPageDownOrUp(string argButtonName)
    {
        if (argButtonName.Substring(argButtonName.Length - 1, 1) == "R")
        {
            if (argButtonName.Substring(argButtonName.Length - 5, 4) == "Down")
            {
                if (PixelListPage[1] > 0)
                    PixelListPage[1]--;
            }
            else
            if (argButtonName.Substring(argButtonName.Length - 3, 2) == "Up")
                if (PixelListPage[1] < Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3))
                    PixelListPage[1]++;
        }
        else
        if (argButtonName.Substring(argButtonName.Length - 1, 1) == "G")
        {
            if (argButtonName.Substring(argButtonName.Length - 5, 4) == "Down")
            {
                if (PixelListPage[2] > 0)
                    PixelListPage[2]--;
            }
            else
            if (argButtonName.Substring(argButtonName.Length - 3, 2) == "Up")
                if (PixelListPage[2] < Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3))
                    PixelListPage[2]++;
        }
        else
        if (argButtonName.Substring(argButtonName.Length - 1, 1) == "B")
        {
            if (argButtonName.Substring(argButtonName.Length - 5, 4) == "Down")
            {
                if (PixelListPage[3] > 0)
                    PixelListPage[3]--;
            }
            else
            if (argButtonName.Substring(argButtonName.Length - 3, 2) == "Up")
                if (PixelListPage[3] < GameConfig.GRADATION_LEVELS)
                    PixelListPage[3]++;
        }

        CreatePixelListPixelProduction();
    }
    //ページのスライダーの入力があったら
    public void ValueChangeSliderPixelListPage(string argSliderName)
    {
        Slider Slider = GameObject.Find(argSliderName).GetComponent<Slider>();
        string strRGB = argSliderName.Substring(argSliderName.Length - 1, 1);

        if (strRGB.Equals("R"))
        {
            if (Slider.value >= 0 && Slider.value <= Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3))
                PixelListPage[1] = (byte)Slider.value;
        }
        else
        if (strRGB.Equals("G"))
        {
            if (Slider.value >= 0 && Slider.value <= Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3))
                PixelListPage[2] = (byte)Slider.value;
        }
        else
        if (strRGB.Equals("B"))
        {
            if (Slider.value >= 0 && Slider.value <= GameConfig.GRADATION_LEVELS)
                PixelListPage[3] = (byte)Slider.value;
        }

        {
            // 計測開始
            System.Diagnostics.Stopwatch swSlider = new System.Diagnostics.Stopwatch();
            swSlider.Start();
            CreatePixelListPixelProduction();
            swSlider.Stop();
            Debug.Log("swSlider : " + swSlider.Elapsed);
        }
    }


    //色選択ボタンが押されたら
    public int ActivePixelColorSlot()
    {
        if (ButtonColorTmp == null)
            return 1;
        int index = ProductionSlotIndex(ButtonColorTmp.name);
        return index < 1 ? 1 : index;
    }

    public void PushButtonSelectColor(string argButtonName)
    {
        if (argButtonName != null
            && argButtonName.Contains("ButtonPixelProductionPixelColor")
            && !IsMainFeatureOpen(MainFeature.PixelTargets))
            return;

        //どのボタンで呼び出されたか保存
        ButtonColorTmp = GameObject.Find(argButtonName).GetComponent<Button>();

        ShowPanelSelectColorMethod();
    }
    //カラーセレクトの色指定方法の戻るボタンが押されたら
    public void PushButtonBackSelectColorMethod()
    {
        //どのボタンで呼び出されたか削除
        ButtonColorTmp = null;

        NotShowPanelSelectColorMethod();
    }

    //カラーセレクトの色指定方法のRGB値で指定ボタンが押されたら
    public void PushButtonSelectColorMethodRGBNum()
    {
        SuppressShortColorList();
        ShowPanel(PanelSelectColorMethodRGBNum);
        StyleColorSelectUi(PanelSelectColorMethodRGBNum);
        StyleSpecificationNumSliders();

        // 開いた時点の色も、階調の値へ寄せてから表示する
        SetSpecificationChannel("R", NearestGradation(ColorByte(ColorTmp.r)));
        SetSpecificationChannel("G", NearestGradation(ColorByte(ColorTmp.g)));
        SetSpecificationChannel("B", NearestGradation(ColorByte(ColorTmp.b)));
    }

    //カラーセレクトの色指定方法パネルの表示
    public void ShowPanelSelectColorMethod()
    {
        ShortColorListSuppressed = false;
        ShowPanel(PanelSelectColor);
        ShowPanel(PanelSelectColorMethod);
        StyleColorSelectUi(PanelSelectColor);
        RefreshShortColorList(true);
        StyleColorSelectUi(PanelSelectColorMethod);
    }
    //カラーセレクトの色指定方法パネルの非表示
    public void NotShowPanelSelectColorMethod()
    {
        NotShowPanel(PanelSelectColorMethod);
        NotShowPanel(PanelSelectColor);
        if (ShortColorListRoot != null)
            ShortColorListRoot.gameObject.SetActive(false);
    }

    // 色の指定方法の下に、キャラ生産で所持が足りない色をカードで並べる。押すとその色を生産色にする。
    void RefreshShortColorList(bool opened)
    {
        if (ShortColorListSuppressed || PanelSelectColorMethod == null)
            return;
        CanvasGroup group = PanelSelectColorMethod.GetComponent<CanvasGroup>();
        if (group == null || group.alpha < 0.5f)
            return;

        CollectShortColorNeeds();
        string signature = ShortColorSignature();
        if (opened)
            StackColorMethodButtons();
        if (ShortColorNeeds.Count == 0)
        {
            ShortColorListSignature = signature;
            if (ShortColorListRoot != null)
                ShortColorListRoot.gameObject.SetActive(false);
            StyleColorSelectUi(PanelSelectColorMethod);
            return;
        }

        EnsureShortColorList();
        if (ShortColorListRoot == null)
        {
            StyleColorSelectUi(PanelSelectColorMethod);
            return;
        }
        ShortColorListRoot.gameObject.SetActive(true);
        bool changed = signature != ShortColorListSignature;
        if (opened || changed)
            PlaceShortColorList(ShortColorNeeds.Count);
        if (!changed && ShortColorListContent != null && ShortColorListContent.childCount > 0)
        {
            if (opened)
                ResetShortColorScroll();
            StyleColorSelectUi(PanelSelectColorMethod);
            return;
        }

        float keptScroll = 0f;
        if (!opened && ShortColorListContent != null)
            keptScroll = ShortColorListContent.anchoredPosition.y;
        ShortColorListSignature = signature;
        RebuildShortColorCards();
        if (opened)
            ResetShortColorScroll();
        else if (ShortColorListContent != null)
        {
            Vector2 position = ShortColorListContent.anchoredPosition;
            position.y = keptScroll;
            ShortColorListContent.anchoredPosition = position;
        }
        StyleColorSelectUi(PanelSelectColorMethod);
    }

    void SuppressShortColorList()
    {
        ShortColorListSuppressed = true;
        if (ShortColorListRoot != null)
            ShortColorListRoot.gameObject.SetActive(false);
    }

    void CollectShortColorNeeds()
    {
        ShortColorNeeds.Clear();
        int slots = Slots != null ? Slots.CharacterSlots : 0;
        for (int i = 1; i <= slots; i++)
        {
            if (CharactersIDProducedCharacter == null || i >= CharactersIDProducedCharacter.Length)
                break;
            uint characterId = CharactersIDProducedCharacter[i];
            if (characterId == 0)
                continue;
            if (!CharacterProductionRunning(i))
                continue;
            CharacterClass character = CharacterOf(characterId);
            if (character == null || character.ID != characterId)
                continue;
            List<ConsumePixelClass> pixels = EnsureConsumePixelList(i);
            if (pixels == null)
                continue;
            for (int pixelIndex = 0; pixelIndex < pixels.Count; pixelIndex++)
            {
                ConsumePixelClass pixel = pixels[pixelIndex];
                if (!CharacterPixelShort(pixel))
                    continue;
                int r = ColorByte(pixel.PixelColor.r);
                int g = ColorByte(pixel.PixelColor.g);
                int b = ColorByte(pixel.PixelColor.b);
                ShortColorNeed need = FindShortColorNeed(r, g, b);
                NoteShortColorAlert(need, characterId);
            }
        }
        for (int i = 0; i < ShortColorNeeds.Count; i++)
            FillShortColorCharacters(ShortColorNeeds[i]);
    }

    ShortColorNeed FindShortColorNeed(int r, int g, int b)
    {
        for (int i = 0; i < ShortColorNeeds.Count; i++)
        {
            ShortColorNeed need = ShortColorNeeds[i];
            if (need.R == r && need.G == g && need.B == b)
                return need;
        }
        ShortColorNeed created = new ShortColorNeed();
        created.R = r;
        created.G = g;
        created.B = b;
        ShortColorNeeds.Add(created);
        return created;
    }

    // その色を使うキャラを、今所持している人から順に顔で並べる。一度も所持していないキャラは出さない。
    void FillShortColorCharacters(ShortColorNeed need)
    {
        if (need == null || need.Count >= ShortColorFaceMax)
            return;
        AddShortColorUsers(need, true);
        if (need.Count < ShortColorFaceMax)
            AddShortColorUsers(need, false);
    }

    void AddShortColorUsers(ShortColorNeed need, bool ownedOnly)
    {
        if (need == null || need.Count >= ShortColorFaceMax)
            return;
        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
            TryAddShortColorUser(need, CharactersAll[i], ownedOnly);
        ImportedCharacters.ForEach(character => TryAddShortColorUser(need, character, ownedOnly));
        ShareStageLibrary.ForEachCompanion(character => TryAddShortColorUser(need, character, ownedOnly));
    }

    void TryAddShortColorUser(ShortColorNeed need, CharacterClass character, bool ownedOnly)
    {
        if (need == null || need.Count >= ShortColorFaceMax || character == null || character.ID == 0)
            return;
        if (character.OwnedNumMax == 0)
            return;
        bool owned = character.OwnedNumCur > 0;
        if (ownedOnly != owned)
            return;
        if (!CharacterUsesColor(character, need.R, need.G, need.B))
            return;
        AddShortColorOther(need, character.ID);
    }

    static bool CharacterUsesColor(CharacterClass character, int r, int g, int b)
    {
        if (character == null || character.ListExistsColors == null)
            return false;
        for (int i = 0; i < character.ListExistsColors.Count; i++)
        {
            ExistColor entry = character.ListExistsColors[i];
            if (entry == null)
                continue;
            if (ColorByte(entry.Color.r) == r && ColorByte(entry.Color.g) == g && ColorByte(entry.Color.b) == b)
                return true;
        }
        return false;
    }

    void NoteShortColorAlert(ShortColorNeed need, uint characterId)
    {
        if (need == null || characterId == 0)
            return;
        CharacterClass character = CharacterOf(characterId);
        if (character == null || character.ImageTexture2D == null || character.OwnedNumMax == 0)
            return;
        if (need.AlertId == 0)
        {
            need.AlertId = characterId;
            return;
        }
        if (need.AlertId == characterId)
            return;
        AddShortColorOther(need, characterId);
    }

    void AddShortColorOther(ShortColorNeed need, uint characterId)
    {
        if (need == null || characterId == 0 || characterId == need.AlertId || need.Count >= ShortColorFaceMax)
            return;
        for (int i = 0; i < need.Count; i++)
        {
            if (need.Characters[i] == characterId)
                return;
        }
        CharacterClass character = CharacterOf(characterId);
        if (character == null || character.ImageTexture2D == null || character.OwnedNumMax == 0)
            return;
        need.Characters[need.Count] = characterId;
        need.Count++;
    }

    string ShortColorSignature()
    {
        if (ShortColorNeeds.Count == 0)
            return "";
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        for (int i = 0; i < ShortColorNeeds.Count; i++)
        {
            ShortColorNeed need = ShortColorNeeds[i];
            builder.Append(need.AlertId);
            builder.Append(':');
            builder.Append(need.R);
            builder.Append(',');
            builder.Append(need.G);
            builder.Append(',');
            builder.Append(need.B);
            builder.Append(':');
            for (int face = 0; face < need.Count; face++)
            {
                builder.Append(need.Characters[face]);
                builder.Append('.');
            }
            builder.Append(';');
        }
        return builder.ToString();
    }

    void EnsureShortColorList()
    {
        if (ShortColorListRoot != null || PanelSelectColorMethod == null)
            return;

        GameObject rootObject = new GameObject("ShortColorList", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        rootObject.transform.SetParent(PanelSelectColorMethod.transform, false);
        ShortColorListRoot = rootObject.GetComponent<RectTransform>();
        ShortColorListRoot.localScale = Vector3.one;
        Image plate = rootObject.GetComponent<Image>();
        plate.color = new Color(0f, 0f, 0f, 0f);
        plate.raycastTarget = false;

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewportObject.transform.SetParent(rootObject.transform, false);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewportImage.raycastTarget = true;

        GameObject contentObject = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewportObject.transform, false);
        ShortColorListContent = contentObject.GetComponent<RectTransform>();
        ShortColorListContent.anchorMin = new Vector2(0f, 1f);
        ShortColorListContent.anchorMax = new Vector2(1f, 1f);
        ShortColorListContent.pivot = new Vector2(0.5f, 1f);
        ShortColorListContent.anchoredPosition = Vector2.zero;
        ShortColorListContent.sizeDelta = new Vector2(0f, 0f);

        GridLayoutGroup layout = contentObject.GetComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = new Vector2(ShortColorGridGap, ShortColorGridGap);
        layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        layout.startAxis = GridLayoutGroup.Axis.Horizontal;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = ShortColorColumns;
        layout.cellSize = new Vector2(280f, ShortColorCardHeight);

        ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ShortColorScroll = rootObject.GetComponent<ScrollRect>();
        ShortColorScroll.viewport = viewport;
        ShortColorScroll.content = ShortColorListContent;
        ShortColorScroll.horizontal = false;
        ShortColorScroll.vertical = true;
        ShortColorScroll.movementType = ScrollRect.MovementType.Clamped;
        ShortColorScroll.scrollSensitivity = 40f;
        ShortColorScroll.inertia = true;
    }

    // キャラから指定とRGB値で指定を、上の操作列より少し上から同じ間隔で積む。
    void StackColorMethodButtons()
    {
        RectTransform panel = PanelSelectColorMethod != null ? PanelSelectColorMethod.transform as RectTransform : null;
        if (panel == null)
            return;

        ColorMethodChoiceButtons.Clear();
        CollectColorMethodChoices(panel, panel);
        if (ColorMethodChoiceButtons.Count == 0)
            return;
        ColorMethodChoiceButtons.Sort(CompareColorMethodChoice);

        Canvas canvas = panel.GetComponentInParent<Canvas>();
        RectTransform space = canvas != null ? canvas.transform as RectTransform : panel;
        Vector3[] spaceCorners = new Vector3[4];
        space.GetWorldCorners(spaceCorners);
        float spaceTop = panel.InverseTransformPoint(spaceCorners[1]).y;
        float spaceBottom = panel.InverseTransformPoint(spaceCorners[0]).y;
        float chromeBottom = ColorMethodChromeBottom(panel, spaceTop, spaceBottom);
        float top = chromeBottom - ColorMethodGap + ColorMethodTopLift;
        for (int i = 0; i < ColorMethodChoiceButtons.Count; i++)
        {
            RectTransform rect = ColorMethodChoiceButtons[i];
            if (rect == null)
                continue;
            RenameCharacterColorMethod(rect);
            LayoutGroup group = rect.parent != null ? rect.parent.GetComponent<LayoutGroup>() : null;
            if (group != null && group.enabled)
                group.enabled = false;
            float height = ColorMethodRectHeight(rect, panel);
            MoveRectTop(rect, panel, top);
            top -= height + ColorMethodGap;
        }
    }

    void CollectColorMethodChoices(Transform node, Transform panel)
    {
        if (node == null || node.name == "ShortColorList")
            return;
        if (!ShortColorBranchVisible(node, panel))
            return;
        Button button = node.GetComponent<Button>();
        RectTransform rect = node as RectTransform;
        if (button != null && rect != null && IsColorMethodChoice(button) && !ColorMethodChoiceNested(node))
            ColorMethodChoiceButtons.Add(rect);
        for (int i = 0; i < node.childCount; i++)
            CollectColorMethodChoices(node.GetChild(i), panel);
    }

    static bool IsColorMethodChoice(Button button)
    {
        if (button == null)
            return false;
        Text[] texts = button.GetComponentsInChildren<Text>(true);
        bool character = false;
        bool rgb = false;
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text))
                continue;
            if (text.text.Contains("から指定"))
                character = true;
            if (text.text.Contains("RGB"))
                rgb = true;
        }
        return character != rgb;
    }

    static bool ColorMethodChoiceNested(Transform node)
    {
        for (int i = 0; i < node.childCount; i++)
        {
            Transform child = node.GetChild(i);
            Button button = child.GetComponent<Button>();
            if (button != null && IsColorMethodChoice(button))
                return true;
            if (ColorMethodChoiceNested(child))
                return true;
        }
        return false;
    }

    static void RenameCharacterColorMethod(RectTransform rect)
    {
        Text[] texts = rect.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text))
                continue;
            if (!text.text.Contains("から指定") || text.text == "キャラから指定")
                continue;
            text.text = "キャラから指定";
        }
    }

    static int CompareColorMethodChoice(RectTransform a, RectTransform b)
    {
        return ColorMethodChoiceRank(a) - ColorMethodChoiceRank(b);
    }

    static int ColorMethodChoiceRank(RectTransform rect)
    {
        if (rect == null)
            return 9;
        Text[] texts = rect.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text))
                continue;
            if (text.text.Contains("から指定"))
                return 0;
            if (text.text.Contains("RGB"))
                return 1;
        }
        return 2;
    }

    float ColorMethodChromeBottom(RectTransform panel, float spaceTop, float spaceBottom)
    {
        float mid = (spaceTop + spaceBottom) * 0.5f;
        float bottom = float.PositiveInfinity;
        bool found = false;
        string[] names = { "PrefabPixelListPageR", "PrefabPixelListPageG", "PrefabPixelListPageB" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject page = GameObject.Find(names[i]);
            if (page == null || !page.activeInHierarchy)
                continue;
            ConsiderColorMethodChrome(page.transform as RectTransform, panel, mid, ref bottom, ref found);
        }

        Canvas canvas = panel.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            Text[] texts = canvas.GetComponentsInChildren<Text>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text == null || text.text != "Back")
                    continue;
                if (text.transform.IsChildOf(panel))
                    continue;
                ConsiderColorMethodChrome(text.rectTransform, panel, mid, ref bottom, ref found);
            }
        }

        if (!found)
            return spaceTop - (spaceTop - spaceBottom) * 0.18f;
        return bottom;
    }

    static void ConsiderColorMethodChrome(RectTransform rect, RectTransform panel, float mid, ref float bottom, ref bool found)
    {
        if (rect == null || panel == null)
            return;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float top = panel.InverseTransformPoint(corners[1]).y;
        float low = panel.InverseTransformPoint(corners[0]).y;
        if ((top + low) * 0.5f < mid)
            return;
        if (low < bottom)
            bottom = low;
        found = true;
    }

    static float ColorMethodRectHeight(RectTransform rect, RectTransform space)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float height = space.InverseTransformPoint(corners[1]).y - space.InverseTransformPoint(corners[0]).y;
        if (height < 1f)
            height = rect.rect.height;
        if (height < 1f)
            height = rect.sizeDelta.y;
        if (height < 1f)
            height = 96f;
        return height;
    }

    static void MoveRectTop(RectTransform rect, RectTransform space, float top)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float currentTop = space.InverseTransformPoint(corners[1]).y;
        float delta = top - currentTop;
        if (Mathf.Abs(delta) < 0.5f)
            return;
        rect.position += space.TransformVector(new Vector3(0f, delta, 0f));
    }

    void PlaceShortColorList(int cardCount)
    {
        RectTransform panel = PanelSelectColorMethod != null ? PanelSelectColorMethod.transform as RectTransform : null;
        if (panel == null || ShortColorListRoot == null)
            return;

        float lowest = float.PositiveInfinity;
        bool foundButton = false;
        for (int i = 0; i < panel.childCount; i++)
            MeasureShortColorAnchor(panel.GetChild(i), panel, ref lowest, ref foundButton);

        // 左右はパネル内に収める。Canvas幅だとサイドの緑帯にはみ出す。
        Rect panelRect = panel.rect;
        float spaceLeft = panelRect.xMin;
        float spaceRight = panelRect.xMax;
        float spaceBottom = panelRect.yMin;
        float spaceTop = panelRect.yMax;

        float barTop = spaceBottom + (spaceTop - spaceBottom) * 0.1f;
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar != null)
        {
            RectTransform barRect = bar.transform as RectTransform;
            if (barRect != null)
            {
                Vector3[] barCorners = new Vector3[4];
                barRect.GetWorldCorners(barCorners);
                barTop = panel.InverseTransformPoint(barCorners[1]).y;
            }
        }

        float top = foundButton ? lowest - ColorMethodGap : (spaceTop + spaceBottom) * 0.5f - ColorMethodGap;
        float bottomLimit = barTop + 12f;
        int rows = (cardCount + ShortColorColumns - 1) / ShortColorColumns;
        if (rows < 1)
            rows = 1;
        float wanted = rows * ShortColorCardHeight + Mathf.Max(0, rows - 1) * ShortColorGridGap;
        float available = top - bottomLimit;
        if (available < 160f)
            available = 160f;
        float height = Mathf.Min(wanted, available);
        float bottom = top - height;

        float side = 28f;
        float left = spaceLeft + side;
        float right = spaceRight - side;
        if (right <= left)
        {
            float midX = (spaceLeft + spaceRight) * 0.5f;
            float half = Mathf.Max(8f, (spaceRight - spaceLeft) * 0.5f - 8f);
            left = midX - half;
            right = midX + half;
        }

        float midXPosition = (left + right) * 0.5f;
        float midYPosition = (bottom + top) * 0.5f;
        Vector2 parentCenter = new Vector2(
            (0.5f - panel.pivot.x) * panelRect.width,
            (0.5f - panel.pivot.y) * panelRect.height);
        ShortColorListRoot.anchorMin = new Vector2(0.5f, 0.5f);
        ShortColorListRoot.anchorMax = new Vector2(0.5f, 0.5f);
        ShortColorListRoot.pivot = new Vector2(0.5f, 0.5f);
        ShortColorListRoot.anchoredPosition = new Vector2(midXPosition - parentCenter.x, midYPosition - parentCenter.y);
        float listWidth = Mathf.Max(8f, right - left);
        ShortColorListRoot.sizeDelta = new Vector2(listWidth, height);
        ShortColorListRoot.SetAsLastSibling();
        FitShortColorGrid(listWidth);
    }

    void FitShortColorGrid(float width)
    {
        if (ShortColorListContent == null)
            return;
        GridLayoutGroup grid = ShortColorListContent.GetComponent<GridLayoutGroup>();
        if (grid == null)
            return;
        float cell = (width - ShortColorGridGap * (ShortColorColumns - 1)) / ShortColorColumns;
        if (cell < 72f)
            cell = 72f;
        grid.spacing = new Vector2(ShortColorGridGap, ShortColorGridGap);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = ShortColorColumns;
        grid.cellSize = new Vector2(cell, ShortColorCardHeight);
    }

    void MeasureShortColorAnchor(Transform node, Transform panel, ref float lowest, ref bool foundButton)
    {
        if (node == null || node.name == "ShortColorList")
            return;
        if (!ShortColorBranchVisible(node, panel))
            return;
        Button button = node.GetComponent<Button>();
        RectTransform rect = node as RectTransform;
        RectTransform panelRect = panel as RectTransform;
        bool coversPanel = button != null
            && rect != null
            && panelRect != null
            && panelRect.rect.height > 100f
            && rect.rect.height > panelRect.rect.height * 0.75f
            && rect.rect.width > panelRect.rect.width * 0.75f;
        if (button != null && rect != null && !coversPanel)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float bottom = panel.InverseTransformPoint(corners[0]).y;
            if (bottom < lowest)
                lowest = bottom;
            foundButton = true;
        }
        for (int i = 0; i < node.childCount; i++)
            MeasureShortColorAnchor(node.GetChild(i), panel, ref lowest, ref foundButton);
    }

    static bool ShortColorBranchVisible(Transform node, Transform panel)
    {
        Transform cursor = node;
        while (cursor != null && cursor != panel)
        {
            if (!cursor.gameObject.activeSelf)
                return false;
            CanvasGroup group = cursor.GetComponent<CanvasGroup>();
            if (group != null && group.alpha < 0.5f)
                return false;
            cursor = cursor.parent;
        }
        return cursor == panel;
    }

    void RebuildShortColorCards()
    {
        if (ShortColorListContent == null)
            return;
        ClearShortColorCards();
        Font font = ShortColorFont();
        for (int i = 0; i < ShortColorNeeds.Count; i++)
            CreateShortColorCard(ShortColorNeeds[i], font);
        LayoutRebuilder.ForceRebuildLayoutImmediate(ShortColorListContent);
    }

    void CreateShortColorCard(ShortColorNeed need, Font font)
    {
        GameObject card = new GameObject("ShortColorCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        card.transform.SetParent(ShortColorListContent, false);
        Image plate = card.GetComponent<Image>();
        ApplyShortColorPlate(plate, new Color(0.10f, 0.11f, 0.14f, 1f));
        plate.raycastTarget = true;

        LayoutElement layout = card.GetComponent<LayoutElement>();
        layout.preferredHeight = ShortColorCardHeight;
        layout.minHeight = ShortColorCardHeight;
        layout.flexibleWidth = 1f;

        Color picked = new Color(
            CharacterClass.ColorUnit(need.R),
            CharacterClass.ColorUnit(need.G),
            CharacterClass.ColorUnit(need.B),
            1f);
        Button button = card.GetComponent<Button>();
        button.targetGraphic = plate;
        ColorBlock colors = button.colors;
        colors.fadeDuration = 0.05f;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(() => PickShortPixelColor(picked));

        ShortColorCardMetrics metrics = ShortColorCardMetricsFor(ShortColorCellWidth());
        GameObject chipObject = new GameObject("ImageColor", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        chipObject.transform.SetParent(card.transform, false);
        RectTransform chipRect = chipObject.GetComponent<RectTransform>();
        chipRect.anchorMin = new Vector2(0f, 0.5f);
        chipRect.anchorMax = new Vector2(0f, 0.5f);
        chipRect.pivot = new Vector2(0f, 0.5f);
        chipRect.anchoredPosition = new Vector2(metrics.ChipX, 0f);
        chipRect.sizeDelta = new Vector2(metrics.Chip, metrics.Chip);
        Image chip = chipObject.GetComponent<Image>();
        chip.raycastTarget = false;
        chip.color = picked;
        Sprite chipFrame = PixelColorFrameSprite(null);
        if (chipFrame != null)
        {
            chip.sprite = chipFrame;
            chip.type = Image.Type.Sliced;
        }
        ShowPixelColorHalo(chip.transform);
        ApplyPixelColorInkFrame(chip.transform, PixelColorInk(picked));

        CreateShortColorChannelText(card.transform, font, "TextR", "R " + need.R.ToString(), 0, metrics.TextX, metrics.TextW, new Color(1f, 0.62f, 0.58f, 1f));
        CreateShortColorChannelText(card.transform, font, "TextG", "G " + need.G.ToString(), 1, metrics.TextX, metrics.TextW, new Color(0.62f, 1f, 0.68f, 1f));
        CreateShortColorChannelText(card.transform, font, "TextB", "B " + need.B.ToString(), 2, metrics.TextX, metrics.TextW, new Color(0.62f, 0.78f, 1f, 1f));
        CreateShortColorFace(card.transform, "ImageCharacterAlert", metrics.AlertX, 0f, metrics.Alert, need.AlertId);
        for (int face = 0; face < need.Count; face++)
        {
            int col = face % 3;
            int row = face / 3;
            float x = metrics.FaceX + col * (metrics.Face + metrics.FaceGap);
            float y = (row == 0 ? 1f : -1f) * (metrics.Face + metrics.FaceGap) * 0.5f;
            CreateShortColorFace(card.transform, "ImageCharacter" + face.ToString(), x, y, metrics.Face, need.Characters[face]);
        }
        EnsureButtonNeon(card.transform, new Color(0.95f, 0.32f, 0.26f, 1f), true, false);
    }

    struct ShortColorCardMetrics
    {
        public float Alert;
        public float AlertX;
        public float Chip;
        public float ChipX;
        public float TextX;
        public float TextW;
        public float Face;
        public float FaceGap;
        public float FaceX;
    }

    float ShortColorCellWidth()
    {
        if (ShortColorListContent == null)
            return 480f;
        GridLayoutGroup grid = ShortColorListContent.GetComponent<GridLayoutGroup>();
        if (grid != null && grid.cellSize.x > 40f)
            return grid.cellSize.x;
        return 480f;
    }

    static ShortColorCardMetrics ShortColorCardMetricsFor(float cellWidth)
    {
        float left = 8f;
        float alert = 108f;
        float chip = 88f;
        float textW = 72f;
        float faceGap = 6f;
        float right = 8f;
        float face = ShortColorFaceSize(cellWidth, left, alert, chip, textW, right, faceGap);
        if (face < 32f)
        {
            alert = 92f;
            chip = 76f;
            textW = 64f;
            face = ShortColorFaceSize(cellWidth, left, alert, chip, textW, right, faceGap);
        }
        float maxSquare = ShortColorCardHeight - 16f;
        if (alert > maxSquare)
            alert = maxSquare;
        if (chip > maxSquare)
            chip = maxSquare;
        if (face < 24f)
            face = 24f;
        float chipX = left + alert + 6f;
        float textX = chipX + chip + 6f;
        float block = face * 3f + faceGap * 2f;
        float faceX = cellWidth - right - block;
        float minFaceX = textX + textW + 6f;
        if (faceX < minFaceX)
            faceX = minFaceX;
        return new ShortColorCardMetrics
        {
            Alert = alert,
            AlertX = left,
            Chip = chip,
            ChipX = chipX,
            TextX = textX,
            TextW = textW,
            Face = face,
            FaceGap = faceGap,
            FaceX = faceX
        };
    }

    static float ShortColorFaceSize(float cellWidth, float left, float alert, float chip, float textW, float right, float faceGap)
    {
        float textEnd = left + alert + 6f + chip + 6f + textW + 6f;
        float availW = cellWidth - textEnd - right;
        float availH = ShortColorCardHeight - 16f;
        float byW = (availW - faceGap * 2f) / 3f;
        float byH = (availH - faceGap) / 2f;
        float size = Mathf.Min(byW, byH);
        if (size < 1f)
            size = 1f;
        return Mathf.Floor(size);
    }

    void CreateShortColorFace(Transform card, string name, float x, float y, float size, uint characterId)
    {
        CharacterClass character = CharacterOf(characterId);
        if (card == null || character == null || character.ImageTexture2D == null || size < 1f)
            return;
        GameObject faceObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        faceObject.transform.SetParent(card, false);
        RectTransform faceRect = faceObject.GetComponent<RectTransform>();
        faceRect.anchorMin = new Vector2(0f, 0.5f);
        faceRect.anchorMax = new Vector2(0f, 0.5f);
        faceRect.pivot = new Vector2(0f, 0.5f);
        faceRect.anchoredPosition = new Vector2(x, y);
        faceRect.sizeDelta = new Vector2(size, size);
        Image face = faceObject.GetComponent<Image>();
        face.raycastTarget = false;
        face.preserveAspect = true;
        face.color = Color.white;
        face.type = Image.Type.Simple;
        Texture2D texture = character.ImageTexture2D;
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        MarkRuntime(sprite);
        face.sprite = sprite;
    }

    static void CreateShortColorChannelText(Transform parent, Font font, string name, string value, int row, float textX, float textW, Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        float rowHeight = 1f / 3f;
        rect.anchorMin = new Vector2(0f, 1f - (row + 1) * rowHeight);
        rect.anchorMax = new Vector2(0f, 1f - row * rowHeight);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(textX, 0f);
        rect.sizeDelta = new Vector2(textW, 0f);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = color;
        text.raycastTarget = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = 32;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
    }

    void ClearShortColorCards()
    {
        if (ShortColorListContent == null)
            return;
        for (int i = ShortColorListContent.childCount - 1; i >= 0; i--)
        {
            Transform child = ShortColorListContent.GetChild(i);
            ReleaseShortColorFace(child);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    static void ReleaseShortColorFace(Transform card)
    {
        if (card == null)
            return;
        for (int i = 0; i < card.childCount; i++)
        {
            Transform face = card.GetChild(i);
            if (face == null || !face.name.StartsWith("ImageCharacter"))
                continue;
            Image image = face.GetComponent<Image>();
            if (image == null || image.sprite == null)
                continue;
            Sprite sprite = image.sprite;
            image.sprite = null;
            DestroyRuntime(sprite);
        }
    }

    void ResetShortColorScroll()
    {
        if (ShortColorListContent == null)
            return;
        Vector2 position = ShortColorListContent.anchoredPosition;
        position.y = 0f;
        ShortColorListContent.anchoredPosition = position;
        if (ShortColorScroll != null)
            ShortColorScroll.verticalNormalizedPosition = 1f;
    }

    void PickShortPixelColor(Color color)
    {
        if (ButtonColorTmp == null)
            return;
        int index = ProductionSlotIndex(ButtonColorTmp.name);
        if (index < 1)
            return;

        ApplyPixelProductionColor(index, color);
        ColorTmp.r = 0f;
        ColorTmp.g = 0f;
        ColorTmp.b = 0f;
        ButtonColorTmp = null;
        NotShowPanelSelectColorMethod();
        UpdatePixelColorPixelProduction(index);
        UpdateSliderPixelProduction(index);
        SaveGame();
    }

    Font ShortColorFont()
    {
        if (ShortColorListFont != null)
            return ShortColorListFont;
        if (PanelSelectColorMethod != null)
        {
            Text[] texts = PanelSelectColorMethod.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text == null || text.font == null)
                    continue;
                if (text.transform.name == "Title" && text.transform.parent != null && text.transform.parent.name == "ShortColorList")
                    continue;
                ShortColorListFont = text.font;
                break;
            }
        }
        if (ShortColorListFont == null)
            ShortColorListFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (ShortColorListFont == null)
            ShortColorListFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return ShortColorListFont;
    }

    void ApplyShortColorPlate(Image image, Color color)
    {
        if (image == null)
            return;
        CacheShortColorPlate();
        if (ShortColorPlateSprite != null)
        {
            image.sprite = ShortColorPlateSprite;
            image.type = ShortColorPlateType;
        }
        image.color = color;
    }

    void CacheShortColorPlate()
    {
        if (ShortColorPlateSprite != null || PanelSelectColorMethod == null)
            return;
        Button[] buttons = PanelSelectColorMethod.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || button.name.StartsWith("ShortColor"))
                continue;
            if (ShortColorListRoot != null && button.transform.IsChildOf(ShortColorListRoot))
                continue;
            if (button.GetComponent<RgbButtonPressGlow>() != null || button.transform.Find("NeonFrame") != null)
                continue;
            Image image = button.image;
            if (image == null || image.sprite == null)
                continue;
            ShortColorPlateSprite = image.sprite;
            ShortColorPlateType = image.type == Image.Type.Sliced ? Image.Type.Sliced : Image.Type.Simple;
            return;
        }
        ShortColorPlateSprite = PixelColorFrameSprite(null);
        ShortColorPlateType = ShortColorPlateSprite != null ? Image.Type.Sliced : Image.Type.Simple;
    }

    //カラーセレクトの色指定方法のRGB値で指定で戻るボタンが押されたら
    public void PushButtonBackSelectColorMethodRGBNum()
    {
        NotShowPanel(PanelSelectColorMethodRGBNum);
        ColorTmp.r = 0.0f;
        ColorTmp.g = 0.0f;
        ColorTmp.b = 0.0f;
        ShortColorListSuppressed = false;
        RefreshShortColorList(true);
    }

    //RGB値で色指定のスライダーが動いたら。数字は表示だけで、入力は受け取らない。
    public void ValueChangeSliderOrInputFieldSpecificationRGBNum(string argName)
    {
        if (SpecificationRgbUpdating || argName == null)
            return;
        if (!argName.StartsWith("SliderSpecificationNum"))
            return;

        string channel = argName.Substring(argName.Length - 1, 1);
        if (!channel.Equals("R") && !channel.Equals("G") && !channel.Equals("B"))
            return;

        Slider slider = GameObject.Find("SliderSpecificationNum" + channel).GetComponent<Slider>();
        int snapped = NearestGradation(Mathf.Clamp(Mathf.RoundToInt(slider.value), 0, 255));
        SetSpecificationChannel(channel, snapped);
    }
    //RGB値で色指定のDownまたはUpボタンが押されたら。1ずつではなく、隣の階調へ動かす。
    public void PushButtonSpecificationNumRGBDownOrUP(string argName)
    {
        if (argName == null || argName.Length < 5)
            return;

        string channel = null;
        if (argName.Substring(argName.Length - 5, 1).Equals("R") || argName.Substring(argName.Length - 3, 1).Equals("R"))
            channel = "R";
        else if (argName.Substring(argName.Length - 5, 1).Equals("G") || argName.Substring(argName.Length - 3, 1).Equals("G"))
            channel = "G";
        else if (argName.Substring(argName.Length - 5, 1).Equals("B") || argName.Substring(argName.Length - 3, 1).Equals("B"))
            channel = "B";
        if (channel == null)
            return;

        float current = channel.Equals("R") ? ColorTmp.r : channel.Equals("G") ? ColorTmp.g : ColorTmp.b;
        int direction = argName.Contains("Down") ? -1 : 1;
        SetSpecificationChannel(channel, StepGradation(ColorByte(current), direction));
    }
    //RGB値で色指定の決定ボタンが押されたら
    public void PushButtonConfirmSelectColorRGBNum()
    {
        int ProductionPixelIndex = ProductionSlotIndex(ButtonColorTmp.name);
        if (ProductionPixelIndex < 1)
            return;

        SnapSpecificationFields();
        ApplyPixelProductionColor(ProductionPixelIndex, ColorTmp);

        NotShowPanel(PanelSelectColorMethodRGBNum);
        ColorTmp.r = 0;
        ColorTmp.g = 0;
        ColorTmp.b = 0;

        //どのボタンで呼び出されたか削除
        ButtonColorTmp = null;

        NotShowPanelSelectColorMethod();

        UpdatePixelColorPixelProduction(ProductionPixelIndex);
        UpdateSliderPixelProduction(ProductionPixelIndex);
        SaveGame();
    }


    //カラーセレクトの色指定方法のキャラクターで指定ボタンが押されたら
    public void PushButtonSelectColorMethodCharacter()
    {
        SuppressShortColorList();
        ShowPanel(PanelSelectColorMethodCharacter);
        StyleColorSelectUi(PanelSelectColorMethodCharacter);

        ColorTmp.r = 0.0f;
        ColorTmp.g = 0.0f;
        ColorTmp.b = 0.0f;

        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectColorMethodCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ButtonCharacterColor"))
            {
                ResetColorCharacterButton(gameObject);
            }
        }

        ControlImageSelectColor("SelectColorMethodCharacter");
    }

    //カラーセレクトの色指定方法のキャラクターで指定で戻るボタンが押されたら
    public void PushButtonBackSelectColorMethodCharacter()
    {
        NotShowPanel(PanelSelectColorMethodCharacter);
        ColorTmp.r = 0.0f;
        ColorTmp.g = 0.0f;
        ColorTmp.b = 0.0f;

        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectColorMethodCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ButtonCharacterColor"))
            {
                ResetColorCharacterButton(gameObject);
            }
        }

        //どのボタンで呼び出されたか削除
        ButtonCharacterTmp = null;

        ControlImageSelectColor("SelectColorMethodCharacter");
        ShortColorListSuppressed = false;
        RefreshShortColorList(true);
    }
    //カラーセレクトの色指定方法のキャラクターで指定でキャラクターボタンが押されたら
    public void PushButtonSelectColorMethodCharacterCharacter()
    {
        GameObject tmpButtonCharacter = eventSystem.currentSelectedGameObject.gameObject;

        if (tmpButtonCharacter.GetComponent<Image>().sprite == null)
        {
            Debug.Log("tmpButton.GetComponent<Image>().sprite == null");

            ButtonCharacterTmp = tmpButtonCharacter.GetComponent<Button>();
            //PanelSelectCharacterの表示
            ShowPanel(PanelSelectCharacter);
            ControllerCharacterSelect.ShowPanelSelectCharacter(ButtonCharacterTmp); 
        }
        else
        {
            //ボタンの位置取得
            Vector2 ButtonPosLeftUnder = GetButtonPosLeftUnder();
            Debug.Log("ButtonPosLeftUnder = " + ButtonPosLeftUnder);
            //クリック位置のピクセルカラーを取得
            Texture2D buttonImage = tmpButtonCharacter.GetComponent<Image>().sprite.texture;
            Vector2 buttonSize = tmpButtonCharacter.GetComponent<RectTransform>().sizeDelta;
            Vector2 pixelSize = new Vector2(buttonSize.x / buttonImage.width, buttonSize.y / buttonImage.height);
            Vector2 pointer = PointerScreenPosition();
            Vector2 clickPosImage = new Vector2(pointer.x - ButtonPosLeftUnder.x, pointer.y - ButtonPosLeftUnder.y);
            Color clickColor = buttonImage.GetPixel((int)(clickPosImage.x / pixelSize.x), (int)(clickPosImage.y / pixelSize.y));
            Debug.Log("clickColor = " + clickColor);
            if (clickColor.a > 0.0f)
            {
                ColorTmp.r = CharacterClass.ColorUnit(ColorByte(clickColor.r));
                ColorTmp.g = CharacterClass.ColorUnit(ColorByte(clickColor.g));
                ColorTmp.b = CharacterClass.ColorUnit(ColorByte(clickColor.b));
                ControlImageSelectColor("SelectColorMethodCharacter");


                //クリックされたピクセルカラーではない部分のマスク作成
                RawImage maskImage = tmpButtonCharacter.GetComponentInChildren<RawImage>();
                if (maskImage != null)
                    maskImage.color = new Color(0.5f, 0.5f, 0.5f, 1.0f);
                Texture2D Mask = new Texture2D(buttonImage.width, buttonImage.height, TextureFormat.ARGB32, false);
                MarkRuntime(Mask);
                for (int y = 0; y < buttonImage.height; y++)
                {
                    for (int x = 0; x < buttonImage.width; x++)
                    {
                        Color pixel = buttonImage.GetPixel(x, y);
                        if (pixel.a > 0.0f && ColorByte(pixel.r) == ColorByte(ColorTmp.r) && ColorByte(pixel.g) == ColorByte(ColorTmp.g) && ColorByte(pixel.b) == ColorByte(ColorTmp.b))
                            Mask.SetPixel(x, y, new Color(0, 0, 0, 0));
                        else
                        {
                            Mask.SetPixel(x, y, new Color(0.0f, 0.0f, 0.0f, 0.75f));
                        }
                    }
                }
                Mask.Apply();
                ReplaceRawTexture(maskImage, Mask);
            }
        }
    }
    // Input System 有効時は UnityEngine.Input を読むと例外になる
    Vector2 PointerScreenPosition()
    {
        if (Pointer.current == null)
        {
            Debug.LogWarning("ポインタ位置を取得できません");
            return Vector2.zero;
        }
        return Pointer.current.position.ReadValue();
    }

    //押したボタンの左下の座標を取得
    public Vector2 GetButtonPosLeftUnder()
    {
        GameObject tmpButton = eventSystem.currentSelectedGameObject.gameObject;
        //Debug.Log("gameObject.transform.position = " + tmpButton.transform.position);
        //Debug.Log("Input.mousePosition = " + Input.mousePosition);
        //Debug.Log("sizeDelta = " + tmpButton.GetComponent<RectTransform>().sizeDelta);
        Vector2 ButtonPosLeftUnder = new Vector2(tmpButton.transform.position.x - (tmpButton.GetComponent<RectTransform>().sizeDelta.x / 2),
                                                 tmpButton.transform.position.y - (tmpButton.GetComponent<RectTransform>().sizeDelta.y / 2));
        //Debug.Log("ButtonPosLeftUnder = " + ButtonPosLeftUnder);

        return ButtonPosLeftUnder;
    }
    //カラーセレクトの色指定方法のキャラクターで色指定で決定ボタンが押されたら
    public void PushButtonConfirmSelectColorCharacter()
    {
        int ProductionPixelIndex = ProductionSlotIndex(ButtonColorTmp.name);
        if (ProductionPixelIndex < 1)
            return;

        ApplyPixelProductionColor(ProductionPixelIndex, ColorTmp);

        NotShowPanel(PanelSelectColorMethodCharacter);
        ColorTmp.r = 0;
        ColorTmp.g = 0;
        ColorTmp.b = 0;
        ControlImageSelectColor("SelectColorMethodCharacter");

        //どのボタンで呼び出されたか削除
        ButtonColorTmp = null;
        ButtonCharacterTmp = null;

        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("SelectColorMethodCharacter");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ButtonCharacterColor"))
            {
                ResetColorCharacterButton(gameObject);
            }
        }

        NotShowPanelSelectColorMethod();

        UpdatePixelColorPixelProduction(ProductionPixelIndex);
        UpdateSliderPixelProduction(ProductionPixelIndex);
        SaveGame();
    }



    //ピクセル生産でスピードアップボタンが押されたら
    public void PushButtonSpeedUpProductionPixel(string argName)
    {
        int ProductionPixelIndex = ProductionSlotIndex(argName);
        if (ProductionPixelIndex < 1)
            return;

        NotePixelSpeedTap(ProductionPixelIndex);
        ushort beforeR = ProgressProductionPixel[ProductionPixelIndex, 1];
        ushort beforeG = ProgressProductionPixel[ProductionPixelIndex, 2];
        ushort beforeB = ProgressProductionPixel[ProductionPixelIndex, 3];
        bool completed;
        ProductionPixel(Trigger.User, ProductionPixelIndex, out completed);
        bool advanced = completed
            || ProgressProductionPixel[ProductionPixelIndex, 1] != beforeR
            || ProgressProductionPixel[ProductionPixelIndex, 2] != beforeG
            || ProgressProductionPixel[ProductionPixelIndex, 3] != beforeB;
        if (advanced)
            GameAudio.PlaySpeedUp();
        SyncPixelWorkerMotion(ProductionPixelIndex, completed, advanced);
        RefreshProductionFigures();
        RefreshCharacterStopPixels();
        RefreshPixelAttention();
    }

    ///////////////////////////////////////////////////////////////
    //キャラクター生産

    //使用ピクセルの表示
    public void ShowConsumePixel()
    {

    }

    //キャラクター生産の進捗初期化（ロード時用・ピクセル還元なし）
    public void InitProgressProductionCharacterWithoutReduction(int argIndex)
    {
        uint characterId = CharactersIDProducedCharacter[argIndex];
        CharacterClass producedCharacter = CharacterOf(characterId);
        if (characterId == 0 || producedCharacter == null || producedCharacter.ID != characterId
            || producedCharacter.ListExistsColors == null || producedCharacter.ImageTexture2D == null)
            return;

        ConsumePixelsProductionCharacter[argIndex].Clear();
        foreach (ExistColor curExistColor in producedCharacter.ListExistsColors)
        {
            ConsumePixelsProductionCharacter[argIndex].Add(new ConsumePixelClass(curExistColor.Color, curExistColor.Num, 0));
        }
        ProgressTextureProductionCharacter[argIndex] = ImagegUtility.MakeSilhouetteBoolArray(producedCharacter.ImageTexture2D);
    }

    //作る対象が変わったとき、使ったピクセルを戻して、新しい対象のシルエットから始める
    public void InitializeProgressProductionCharacter(int argIndex)
    {
        ReductionPixelsProductionCharacter(argIndex);
        UpdateProductionCharacterProgressImage(argIndex);
        RefreshProductionFigures();
    }
    //ピクセルを還元してから、今の生産対象で進捗を作り直す。対象が無いときは空にする
    public void ReductionPixelsProductionCharacter(int argIndex)
    {
        foreach (ConsumePixelClass ConsumePixel in ConsumePixelsProductionCharacter[argIndex])
            ReturnConsumedPixel(ConsumePixel);

        ConsumePixelsProductionCharacter[argIndex].Clear();
        uint nextId = CharactersIDProducedCharacter[argIndex];
        CharacterClass nextCharacter = CharacterOf(nextId);
        if (nextId == 0 || nextCharacter == null || nextCharacter.ID != nextId || nextCharacter.ListExistsColors == null)
        {
            if (argIndex >= 0 && argIndex < ProgressTextureProductionCharacter.Count)
                ProgressTextureProductionCharacter[argIndex] = null;
            return;
        }

        foreach (ExistColor curExistColor in nextCharacter.ListExistsColors)
            ConsumePixelsProductionCharacter[argIndex].Add(new ConsumePixelClass(curExistColor.Color, curExistColor.Num, 0));
        ProgressTextureProductionCharacter[argIndex] = ImagegUtility.MakeSilhouetteBoolArray(nextCharacter.ImageTexture2D);
    }

    void ReturnConsumedPixel(ConsumePixelClass consumePixel)
    {
        if (consumePixel == null || consumePixel.CurConsumePixelsNum == 0 || _pixels == null)
            return;
        int r = ColorByte(consumePixel.PixelColor.r);
        int g = ColorByte(consumePixel.PixelColor.g);
        int b = ColorByte(consumePixel.PixelColor.b);
        if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
            return;
        _pixels.Add(r, g, b, consumePixel.CurConsumePixelsNum);
    }
    //キャラクター生産
    public bool ProductionCharacter(Trigger argTrigger, int argIndex, uint argRepeatNum, out bool ProductionCharacterFlag, out bool RepeatComplete, out bool paintedPixel)
    {
        ProductionCharacterFlag = false;
        RepeatComplete = false;
        paintedPixel = false;

        if (CharactersIDProducedCharacter[argIndex] == 0)
            return false;
        if (CharactersIDProductionCharacter[argIndex] == 0 && PersonIdProductionCharacter[argIndex] == 0)
            return false;

        if (ProgressTextureProductionCharacter[argIndex] == null)
            return false;


        int curRepeatNum = 0;
        CharacterClass producedNow = ImportedCharacters.FindAny(CharactersAll, CharactersIDProducedCharacter[argIndex]);
        if (producedNow == null)
            return false;
        if (IsOwnedAtCap(producedNow))
            return false;
        Texture2D ProductionCharacterTexture2D = producedNow.ImageTexture2D;
        if (ProductionCharacterTexture2D == null)
            return false;

        for (int y = ProductionCharacterTexture2D.height - 1; y >= 0; y--)
        {
            for (int x = 0; x < ProductionCharacterTexture2D.width; x++)
            {
                if(ProgressTextureProductionCharacter[argIndex][x,y] == false)
                {
                    Color color = ProductionCharacterTexture2D.GetPixel(x, y);
                    int red = ColorByte(color.r);
                    int green = ColorByte(color.g);
                    int blue = ColorByte(color.b);
                    if (_pixels.TrySpend(red, green, blue, 1))
                    {
                        ProgressTextureProductionCharacter[argIndex][x, y] = true;
                        foreach(ConsumePixelClass ConsumePixel in ConsumePixelsProductionCharacter[argIndex])
                        {
                            if(ConsumePixel.PixelColor.Equals(color))
                            {
                                ConsumePixel.CurConsumePixelsNum++;
                                break;
                            }
                        }
                        curRepeatNum++;
                    }
                }
                if(curRepeatNum == argRepeatNum)
                {
                    RepeatComplete = true;
                    break;
                }
            }
            if (RepeatComplete == true)
            {
                break;
            }
        }

        paintedPixel = curRepeatNum > 0;

        bool ProductionCharacterComplete = true;
        for (int y = 0; y < ProductionCharacterTexture2D.height; y++)
        {
            for (int x = 0; x < ProductionCharacterTexture2D.width; x++)
            {
                if (ProgressTextureProductionCharacter[argIndex][x, y] == false)
                {
                    ProductionCharacterComplete = false;
                    break;
                }
            }
            if (ProductionCharacterComplete == false)
                break;
        }

        if (ProductionCharacterComplete)
        {
            CharacterClass produced = ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[argIndex]));
            int ownedBefore = produced.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)produced.OwnedNumCur;
            double rateBefore = produced.NextLifeMultiplier(PersonBalance);
            GrantCompletedCharacter(argIndex, produced);
            TryGrantEnhanceHalfCharacter(produced);
            int ownedAfter = produced.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)produced.OwnedNumCur;
            if (ownedAfter > ownedBefore && ControllerBattle != null)
                ControllerBattle.AddAllyLives(produced.ID, ownedAfter - ownedBefore);
            NoteOwnedMultiplier(produced, rateBefore);

            //進捗ピクセルの初期化
            ConsumePixelsProductionCharacter[argIndex].Clear();
            foreach (ExistColor curExistColor in ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[argIndex])).ListExistsColors)
            {
                ConsumePixelsProductionCharacter[argIndex].Add(new ConsumePixelClass(curExistColor.Color, curExistColor.Num, 0));
            }
            //進捗画像の初期化
            ProgressTextureProductionCharacter[argIndex] = ImagegUtility.MakeSilhouetteBoolArray(ImportedCharacters.FindAny(CharactersAll, (uint)(CharactersIDProducedCharacter[argIndex])).ImageTexture2D);

            ProductionCharacterFlag = true;
        }

        return true;
    }


    //キャラクター生産でスピードアップボタンが押されたら
    public void PushButtonSpeedUpProductionCharacter(string argName)
    {
        int ProductionCharacterIndex = ProductionSlotIndex(argName);
        if (ProductionCharacterIndex < 1)
            return;

        bool ProductionCharacterFlag;
        bool paintedPixel;
        uint paint = 1;
        int tapBonus = EnhanceCharacterTapBonus();
        if (tapBonus > 0)
        {
            long total = (long)paint + tapBonus;
            if (total > uint.MaxValue)
                paint = uint.MaxValue;
            else
                paint = (uint)total;
        }
        ProductionCharacter(Trigger.User, ProductionCharacterIndex, paint, out ProductionCharacterFlag, out _, out paintedPixel);
        if (paintedPixel || ProductionCharacterFlag)
            GameAudio.PlaySpeedUp();
        SyncCharacterWorkerMotion(ProductionCharacterIndex, ProductionCharacterFlag, paintedPixel);
        if (paintedPixel || ProductionCharacterFlag)
            UpdateProductionCharacterProgressImage(ProductionCharacterIndex);
        RefreshProductionFigures();
        if (ProductionCharacterFlag)
            ShowCharacterOwnedNum();
        RefreshCharacterStopPixels();
    }

    // 1体を作り切るのに足りず赤くなっている色を、ピクセル生成ボタンの左上へ最大3つ出す。
    void RefreshCharacterStopPixels()
    {
        PixelAlertCount = 0;
        int slots = Slots != null ? Slots.CharacterSlots : 0;
        for (int i = 1; i <= slots && PixelAlertCount < 3; i++)
            CollectStopPixels(i, PixelAlertKeys, ref PixelAlertCount);
        ShowCharacterStopPixels(PixelAlertKeys, PixelAlertCount);
        ApplyPixelAlertTones();
        RefreshShortColorList(false);
    }

    void CollectStopPixels(int index, int[] keys, ref int count)
    {
        if (count >= 3 || _pixels == null || !CharacterProductionRunning(index))
            return;
        if (ConsumePixelsProductionCharacter == null || index < 0 || index >= ConsumePixelsProductionCharacter.Length)
            return;
        List<ConsumePixelClass> pixels = ConsumePixelsProductionCharacter[index];
        if (pixels == null)
            return;
        for (int i = 0; i < pixels.Count && count < 3; i++)
        {
            ConsumePixelClass pixel = pixels[i];
            if (!CharacterPixelShort(pixel))
                continue;
            int r = ColorByte(pixel.PixelColor.r);
            int g = ColorByte(pixel.PixelColor.g);
            int b = ColorByte(pixel.PixelColor.b);
            int key = (r << 16) | (g << 8) | b;
            bool seen = false;
            for (int k = 0; k < count; k++)
            {
                if (keys[k] == key)
                {
                    seen = true;
                    break;
                }
            }
            if (!seen)
                keys[count++] = key;
        }
    }

    // キャラ生成の消費リストで、その色の残りが所持より多く、数字が赤くなるとき。
    bool CharacterPixelShort(ConsumePixelClass consumePixel)
    {
        if (consumePixel == null || _pixels == null)
            return false;
        if (consumePixel.CurConsumePixelsNum >= consumePixel.ToBeCurConsumePixelsNum)
            return false;
        int r = ColorByte(consumePixel.PixelColor.r);
        int g = ColorByte(consumePixel.PixelColor.g);
        int b = ColorByte(consumePixel.PixelColor.b);
        if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
            return false;
        uint remaining = consumePixel.ToBeCurConsumePixelsNum - consumePixel.CurConsumePixelsNum;
        return _pixels.Get(r, g, b) < remaining;
    }

    bool CharacterProductionRunning(int index)
    {
        if (CharactersIDProducedCharacter == null || PersonIdProductionCharacter == null || CharactersIDProductionCharacter == null)
            return false;
        if (index < 1 || index >= CharactersIDProducedCharacter.Length || index >= PersonIdProductionCharacter.Length)
            return false;
        if (CharactersIDProducedCharacter[index] == 0)
            return false;
        if (IsOwnedAtCap(CharacterOf(CharactersIDProducedCharacter[index])))
            return false;
        if (PersonIdProductionCharacter[index] != 0)
            return PersonAt((int)PersonIdProductionCharacter[index]) != null;
        if (index >= CharactersIDProductionCharacter.Length || CharactersIDProductionCharacter[index] == 0)
            return false;
        CharacterClass worker = CharacterOf(CharactersIDProductionCharacter[index]);
        return worker != null && worker.ID == CharactersIDProductionCharacter[index];
    }

    void ShowCharacterStopPixels(int[] keys, int count)
    {
        Transform button = PixelProductionSceneButton;
        if (button == null)
        {
            GameObject buttonObject = GameObject.Find("ButtonSelectScenePixelProduction");
            if (buttonObject != null)
                button = buttonObject.transform;
        }
        if (button == null)
            return;
        PixelProductionSceneButton = button;
        EnsureCharacterStopPixels(button);
        if (CharacterStopPixelFills == null)
            return;
        for (int i = 0; i < CharacterStopPixelFills.Length; i++)
        {
            Image chip = CharacterStopPixelFills[i];
            if (chip == null)
                continue;
            bool show = i < count;
            if (chip.gameObject.activeSelf != show)
                chip.gameObject.SetActive(show);
            if (!show)
                continue;
            int key = keys[i];
            int r = (key >> 16) & 255;
            int g = (key >> 8) & 255;
            int b = key & 255;
            Color color = new Color(r / 255f, g / 255f, b / 255f, 1f);
            if (chip.color != color)
                chip.color = color;
            ShowPixelColorHalo(chip.transform);
            ApplyPixelColorInkFrame(chip.transform, PixelColorInk(color));
            chip.transform.SetAsLastSibling();
        }
        PlaceCharacterStopPixels();
    }

    void EnsureCharacterStopPixels(Transform button)
    {
        if (CharacterStopPixelFills != null || button == null)
            return;
        for (int childIndex = button.childCount - 1; childIndex >= 0; childIndex--)
        {
            Transform child = button.GetChild(childIndex);
            if (child.name.StartsWith("CharacterStopPixel"))
                Destroy(child.gameObject);
        }

        RectTransform buttonRect = button as RectTransform;
        float width = buttonRect != null ? buttonRect.rect.width : 0f;
        if (width < 1f && buttonRect != null)
            width = buttonRect.sizeDelta.x;
        if (width < 1f)
            width = 128f;
        float inset = 3f;
        float gap = 12f;
        float chipSize = 30f;
        float need = inset * 2f + chipSize * 3f + gap * 2f;
        if (width < need)
            chipSize = (width - inset * 2f - gap * 2f) / 3f;
        if (chipSize < 14f)
            chipSize = 14f;
        if (chipSize > 34f)
            chipSize = 34f;
        CharacterStopPixelSize = chipSize;

        Sprite frameSprite = PixelColorFrameSprite(null);
        CharacterStopPixelFills = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject chipObject = new GameObject("CharacterStopPixel" + i.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            chipObject.transform.SetParent(button, false);
            Image chip = chipObject.GetComponent<Image>();
            chip.sprite = frameSprite;
            chip.type = Image.Type.Sliced;
            chip.raycastTarget = false;
            CharacterStopPixelFills[i] = chip;
            chipObject.SetActive(false);
        }
        PlaceCharacterStopPixels();
    }

    // 1ページ目はピクセル生産ボタンの左上。2ページ目は左矢印の内側の下へ出す。
    void PlaceCharacterStopPixels()
    {
        if (CharacterStopPixelFills == null)
            return;
        bool page2 = SelectScenePage != 0 && ButtonSelectScenePagePrev != null;
        Transform host = page2 ? ButtonSelectScenePagePrev.transform : PixelProductionSceneButton;
        if (host == null)
            return;

        float chipSize = CharacterStopPixelSize;
        float gap = 12f;
        float inset = 3f;
        if (page2)
        {
            RectTransform arrowRect = host as RectTransform;
            float width = arrowRect != null ? arrowRect.rect.width : 0f;
            if (width < 1f && arrowRect != null)
                width = arrowRect.sizeDelta.x;
            if (width > 1f)
            {
                float fit = (width - inset * 2f - gap * 2f) / 3f;
                if (fit < chipSize)
                    chipSize = fit;
            }
            if (chipSize < 14f)
                chipSize = 14f;
        }

        for (int i = 0; i < CharacterStopPixelFills.Length; i++)
        {
            Image chip = CharacterStopPixelFills[i];
            if (chip == null)
                continue;
            RectTransform rect = chip.rectTransform;
            if (rect.parent != host)
                rect.SetParent(host, false);
            rect.sizeDelta = new Vector2(chipSize, chipSize);
            if (page2)
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 0f);
                rect.pivot = new Vector2(0f, 0f);
                rect.anchoredPosition = new Vector2(inset + i * (chipSize + gap), inset);
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(inset + i * (chipSize + gap), -inset);
            }
            rect.SetAsLastSibling();
        }
    }

    // アラート中の色を作っている枠だけ、左3分の1は黒、そこから右端へ赤いトーンにする。
    void ApplyPixelAlertTones()
    {
        int slots = Slots != null ? Slots.PixelSlots : 0;
        for (int i = 1; i <= slots; i++)
            ApplyPixelAlertTone(i);
    }

    void ApplyPixelAlertTone(int index)
    {
        GameObject row = PixelProductionRow(index);
        if (row == null)
            return;
        bool alert = PixelProductionMatchesAlert(index);
        Transform tone = row.transform.Find("PixelAlertTone");
        if (!alert)
        {
            if (tone != null && tone.gameObject.activeSelf)
                tone.gameObject.SetActive(false);
            return;
        }
        if (tone == null)
        {
            GameObject obj = new GameObject("PixelAlertTone", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            obj.transform.SetParent(row.transform, false);
            LayoutElement layout = obj.GetComponent<LayoutElement>();
            layout.ignoreLayout = true;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image created = obj.GetComponent<Image>();
            created.sprite = PixelAlertToneSprite();
            created.type = Image.Type.Simple;
            created.color = Color.white;
            created.raycastTarget = false;
            tone = obj.transform;
        }
        if (!tone.gameObject.activeSelf)
            tone.gameObject.SetActive(true);
        tone.SetAsFirstSibling();
        Image fill = tone.GetComponent<Image>();
        if (fill == null)
            return;
        Sprite sprite = PixelAlertToneSprite();
        if (fill.sprite != sprite)
            fill.sprite = sprite;
        if (fill.color != Color.white)
            fill.color = Color.white;
    }

    bool PixelProductionMatchesAlert(int index)
    {
        if (PixelAlertCount <= 0 || ColorProductionPixel == null || index < 0 || index >= ColorProductionPixel.Length)
            return false;
        int r = ColorByte(ColorProductionPixel[index].r);
        int g = ColorByte(ColorProductionPixel[index].g);
        int b = ColorByte(ColorProductionPixel[index].b);
        if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
            return false;
        int key = (r << 16) | (g << 8) | b;
        for (int i = 0; i < PixelAlertCount; i++)
        {
            if (PixelAlertKeys[i] == key)
                return true;
        }
        return false;
    }

    static Sprite PixelAlertToneSpriteCache;

    static Sprite PixelAlertToneSprite()
    {
        if (PixelAlertToneSpriteCache != null)
            return PixelAlertToneSpriteCache;
        const int cols = 384;
        const int rows = 64;
        Texture2D texture = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color[] pixels = new Color[cols * rows];
        const float blackUntil = 1f / 3f;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                float xNorm = (x + 0.5f) / cols;
                if (xNorm <= blackUntil)
                {
                    pixels[y * cols + x] = Color.black;
                    continue;
                }
                float mix = (xNorm - blackUntil) / (1f - blackUntil);
                int threshold = MeshBayer4[(x & 3) + ((y & 3) * 4)];
                pixels[y * cols + x] = mix * 16f > threshold ? ProductionAlertToneRed : Color.black;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        PixelAlertToneSpriteCache = Sprite.Create(texture, new Rect(0f, 0f, cols, rows), new Vector2(0.5f, 0.5f), 100f);
        PixelAlertToneSpriteCache.hideFlags = HideFlags.HideAndDontSave;
        return PixelAlertToneSpriteCache;
    }

    //バトル編成。1セットは3x3。同じセット内の同じキャラは移動扱いにする
    public bool SetBattlePartyCharacter(int setIndex, int x, int y, uint characterId)
    {
        if (!IsBattlePartyCell(setIndex, x, y))
            return false;

        if (characterId != 0)
        {
            CharacterClass partyCharacter = CharacterOf(characterId);
            if (partyCharacter == null || partyCharacter.ID != characterId)
                return false;
            if (IsHospitalNurse(characterId))
                return false;
            if (setIndex == ActiveBattlePartySet)
                return false;

            for (int cellX = 1; cellX <= Constants.BATTLE_FORMATION_SIZE; cellX++)
            {
                for (int cellY = 1; cellY <= Constants.BATTLE_FORMATION_SIZE; cellY++)
                {
                    if (cellX == x && cellY == y)
                        continue;
                    if (BattlePartyCharacterIds[setIndex, cellX, cellY] == characterId)
                        BattlePartyCharacterIds[setIndex, cellX, cellY] = 0;
                }
            }
        }

        BattlePartyCharacterIds[setIndex, x, y] = characterId;
        if (characterId != 0)
            ClearCatalogNew(characterId);
        return true;
    }

    //キャラクターセレクトパネルから編成のマスへ反映する。0なら外す
    void SetBattlePartyCharacterFromSelectCharacter(uint characterId)
    {
        int x, y;
        ControllerBattlePartyClass.GetCellPosition(ButtonCharacterTmp, out x, out y);
        SetBattlePartyCharacter(ControllerBattleParty.GetCurrentSetIndex(), x, y, characterId);

        //どのボタンで呼び出されたか削除
        ButtonCharacterTmp = null;

        ControllerCharacterSelect.NotShowPanelSelectCharacter();
        NotShowPanel(PanelSelectCharacter);

        ControllerBattleParty.Refresh();
        SaveGame();
    }

    public int GetActiveBattlePartySet()
    {
        return ActiveBattlePartySet;
    }

    public uint GetBattlePartyCharacter(int setIndex, int x, int y)
    {
        if (!IsBattlePartyCell(setIndex, x, y))
            return 0;
        return BattlePartyCharacterIds[setIndex, x, y];
    }

    public void ClearBattlePartySet(int setIndex)
    {
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return;
        if (setIndex == ActiveBattlePartySet)
            return;

        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
                BattlePartyCharacterIds[setIndex, x, y] = 0;
        }
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
            BattlePartyPersonIds[setIndex, slot] = 0;
        SaveGame();
    }

    bool IsBattlePartyCell(int setIndex, int x, int y)
    {
        return setIndex >= 1 && setIndex <= Constants.BATTLE_PARTY_SET_NUM
            && x >= 1 && x <= Constants.BATTLE_FORMATION_SIZE
            && y >= 1 && y <= Constants.BATTLE_FORMATION_SIZE;
    }

    //出撃中だけ Whereabouts を Battle にする。別セットを出すときは、今のセットを撤退してから入れ替える
    public bool EnterBattle(int setIndex)
    {
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return false;

        LeaveBattle();
        PlaceSortieCharacters(setIndex);
        ReleasePeopleFromProduction(setIndex);
        ActiveBattlePartySet = setIndex;
        ActiveBattleStage = 0;
        RefreshProductionAssignmentViews();
        return true;
    }

    //ステージ選択パネルからの出撃。1人以上いるセットだけ成功する。別セットが出ていれば先に撤退する
    public bool EnterBattleStage(int stageIndex, int setIndex, int floorFrom, int floorTo)
    {
        if (!IsKnownBattleStage(stageIndex))
            return false;
        if (!CanEnterStage(stageIndex))
            return false;
        if (!IsSortieFloorRange(stageIndex, floorFrom, floorTo))
            return false;
        if (floorFrom > GetMaxBattleFloorFrom(stageIndex))
            return false;
        if (!HasBattlePartyMember(setIndex))
            return false;
        if (!EnterBattle(setIndex))
            return false;

        ActiveBattleStage = stageIndex;
        ActiveBattleFloorFrom = floorFrom;
        ActiveBattleFloorTo = floorTo;
        ActiveBattleFloor = floorFrom;
        return true;
    }

    public BattleBalanceConfig BattleBalancePublic()
    {
        return BattleBalance;
    }

    public void OpenBattleStage()
    {
        PushButtonSelectSceneBattleStage();
    }

    public string SharedBackgroundName()
    {
        SharedStageRecord stage = ShareStageLibrary.ActiveStage();
        return stage != null ? stage.Background : "";
    }

    public bool EnterSharedBattle(string key, int setIndex)
    {
        SharedStageRecord stage = ShareStageLibrary.Find(key);
        if (stage == null || stage.Mine || stage.Characters.Count < 1)
            return false;
        int floorFrom = ShareStageRules.WindowStart(stage.ClearedFloor);
        int floorTo = ShareStageRules.WindowEnd(stage.ClearedFloor);
        return EnterSharedBattle(key, setIndex, floorFrom, floorTo);
    }

    public bool EnterSharedBattle(string key, int setIndex, int floorFrom, int floorTo)
    {
        SharedStageRecord stage = ShareStageLibrary.Find(key);
        if (stage == null || stage.Mine || stage.Characters.Count < 1)
            return false;
        if (!ShareStageRules.IsPlayableWindow(stage.ClearedFloor, floorFrom, floorTo))
            return false;
        if (!HasBattlePartyMember(setIndex))
            return false;
        if (!EnterBattle(setIndex))
            return false;
        ShareStageLibrary.Freeze(stage);
        ShareStageLibrary.SetActive(key);
        ActiveBattleStage = Constants.BATTLE_STAGE_SHARED;
        ActiveBattleFloorFrom = floorFrom;
        ActiveBattleFloorTo = floorTo;
        ActiveBattleFloor = floorFrom;
        SaveGame();
        return true;
    }

    public bool GrantSharedStageStar(bool clear)
    {
        if (!clear || !ShareStageLibrary.TryAwardStar())
            return false;
        ApplyCharacterLevelCap();
        ApplyFusionCountCap();
        SaveGame();
        if (ControllerEnhance != null)
            ControllerEnhance.Refresh();
        if (ControllerBattleStage != null)
            ControllerBattleStage.Refresh();
        return true;
    }

    public string GrantShareReward(PiquaDocument document)
    {
        if (document == null || document.Characters.Count < 1)
            return "報酬を渡せませんでした。";
        if (!ShareStageLibrary.TryClaimReward(ShareStageLibrary.Today()))
            return "きょうの共有報酬は、もう受け取っています。";
        for (int i = 0; i < document.Characters.Count; i++)
        {
            int itemId = BattleBalance.ResolveExpOrbItemId(document.Characters[i].Size);
            AddBattleItem(itemId, 10);
        }
        GrantGradationPixels(500);
        SaveGame();
        return "経験値玉を、キャラクターごとに10個。全ピクセルを500個受け取りました。";
    }

    public string RecruitSharedEnemy(uint characterId)
    {
        int cap = BattleBalance != null ? BattleBalance.MaxLives : 1;
        string message = ShareStageLibrary.RecruitTemp(characterId, BattleBalance, cap);
        if (!string.IsNullOrEmpty(message))
        {
            ShowCharacterOwnedNum();
            RefreshCatalogBadge();
            RefreshMessages();
        }
        return message;
    }

    //10階区切り。始まりは 1,11,21... 終わりは 10,20,30... で、終わりは始まり以上
    public static bool IsBattleFloorRange(int floorFrom, int floorTo)
    {
        int step = Constants.BATTLE_STAGE_FLOOR_STEP;
        if (floorFrom < 1 || floorTo < floorFrom)
            return false;
        if ((floorFrom - 1) % step != 0)
            return false;
        if (floorTo % step != 0)
            return false;
        return true;
    }

    public int GetActiveBattleStage()
    {
        return ActiveBattleStage;
    }

    public int GetActiveBattleFloorFrom()
    {
        return ActiveBattleFloorFrom;
    }

    public int GetActiveBattleFloorTo()
    {
        return ActiveBattleFloorTo;
    }

    public int GetActiveBattleFloor()
    {
        return ActiveBattleFloor;
    }

    public void SetActiveBattleFloor(int floor)
    {
        ActiveBattleFloor = floor;
    }

    public int GetBattleSpeed()
    {
        return BattleSpeed;
    }

    public int GetBattleSpeedCap()
    {
        if (ExpireBattleSpeed8())
            SaveGame();
        int cap = BattleSpeedCap;
        bool speed16 = Shop != null && Shop.IapSpeed16;
        if (speed16)
        {
            if (cap != 2 && cap != 4 && cap != 8 && cap != 16)
                cap = 4;
        }
        else
        {
            if (cap != 2 && cap != 4 && cap != 8)
                cap = 4;
            if (cap == 8 && BattleSpeed8RemainMs <= 0)
                cap = 4;
            if (cap == 16)
                cap = 4;
        }
        if (cap != BattleSpeedCap)
            BattleSpeedCap = cap;
        if (BattleSpeed > BattleSpeedCap)
            BattleSpeed = BattleSpeedCap;
        return BattleSpeedCap;
    }

    public bool IsBattleSpeed8Active()
    {
        if (Shop != null && Shop.IapSpeed16)
            return true;
        if (ExpireBattleSpeed8())
            SaveGame();
        return BattleSpeed8RemainMs > 0;
    }

    public bool IsBattleSpeed16Unlocked()
    {
        return Shop != null && Shop.IapSpeed16;
    }

    public long BattleSpeed8RemainingMs()
    {
        return BattleSpeed8RemainMs > 0 ? BattleSpeed8RemainMs : 0;
    }

    // 戦闘で8倍にしているあいだだけ呼ぶ。切れたら true。
    public bool TickBattleSpeed8Use(float deltaSeconds)
    {
        if (deltaSeconds <= 0f || BattleSpeed8RemainMs <= 0)
            return false;
        _battleSpeed8Fraction += deltaSeconds * 1000f;
        if (_battleSpeed8Fraction < 1f)
            return false;
        long drop = (long)_battleSpeed8Fraction;
        _battleSpeed8Fraction -= drop;
        if (drop > BattleSpeed8RemainMs)
            drop = BattleSpeed8RemainMs;
        BattleSpeed8RemainMs -= drop;
        _battleSpeed8Dirty = true;
        _battleSpeed8SaveWait += deltaSeconds;
        if (BattleSpeed8RemainMs > 0)
        {
            if (_battleSpeed8SaveWait >= 10f)
                FlushBattleSpeed8Use();
            return false;
        }
        BattleSpeed8RemainMs = 0;
        _battleSpeed8Fraction = 0f;
        _battleSpeed8SaveWait = 0f;
        if (BattleSpeedCap > 4)
            BattleSpeedCap = 4;
        if (BattleSpeed > BattleSpeedCap)
            BattleSpeed = BattleSpeedCap;
        _battleSpeed8Dirty = false;
        SaveGame();
        return true;
    }

    public void FlushBattleSpeed8Use()
    {
        if (!_battleSpeed8Dirty)
            return;
        _battleSpeed8Dirty = false;
        _battleSpeed8SaveWait = 0f;
        SaveGame();
    }

    public void WatchBattleSpeed8Ad(Action onGranted)
    {
        if (IsBattleSpeed8Active())
        {
            SetBattleSpeedCap(8);
            SaveGame();
            if (onGranted != null)
                onGranted();
            return;
        }
        if (_adBusy)
            return;
        ShowConfirm(AdConfirmMessage("広告を最後まで見ると、\n30分8倍速が開放されます。\n広告を再生しますか？"), () => PlayBattleSpeed8Ad(onGranted), true);
    }

    void PlayBattleSpeed8Ad(Action onGranted)
    {
        if (_adBusy || IsBattleSpeed8Active())
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        if (!AdService.TryShowRewarded(
            () =>
            {
                _adBusy = false;
                Idle.NoteAdSuccess();
                GrantAdWatchBonus();
                GrantBattleSpeed8Hour();
                if (onGranted != null)
                    onGranted();
            },
            () => { _adBusy = false; }))
        {
            _adBusy = false;
        }
#else
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    void GrantBattleSpeed8Hour()
    {
        BattleSpeed8RemainMs = 30L * 60L * 1000L;
        _battleSpeed8Fraction = 0f;
        _battleSpeed8Dirty = false;
        _battleSpeed8SaveWait = 0f;
        BattleSpeedCap = 8;
        SaveGame();
    }

    public bool IsExpBoost2Active()
    {
        return ExpBoost2RemainMs > 0;
    }

    public long ExpBoost2RemainingMs()
    {
        return ExpBoost2RemainMs > 0 ? ExpBoost2RemainMs : 0;
    }

    public long ApplyExpBoost2(long exp)
    {
        if (exp <= 0 || ExpBoost2RemainMs <= 0)
            return exp;
        if (exp > long.MaxValue / 2L)
            return long.MaxValue;
        return exp * 2L;
    }

    public void WatchExpBoost2Ad(Action onGranted)
    {
        if (IsExpBoost2Active())
        {
            if (onGranted != null)
                onGranted();
            return;
        }
        if (_adBusy)
            return;
        ShowConfirm(
            AdConfirmMessage("広告を最後まで見ると、\nバトル取得経験値2倍が30分開放されます。\n広告を再生しますか？"),
            () => PlayExpBoost2Ad(onGranted),
            true);
    }

    void PlayExpBoost2Ad(Action onGranted)
    {
        if (_adBusy || IsExpBoost2Active())
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        if (!AdService.TryShowRewarded(
            () =>
            {
                _adBusy = false;
                Idle.NoteAdSuccess();
                GrantAdWatchBonus();
                GrantExpBoost2HalfHour();
                if (onGranted != null)
                    onGranted();
            },
            () => { _adBusy = false; }))
        {
            _adBusy = false;
        }
#else
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    void GrantExpBoost2HalfHour()
    {
        ExpBoost2RemainMs = 30L * 60L * 1000L;
        _expBoost2Fraction = 0f;
        _expBoost2Dirty = false;
        _expBoost2SaveWait = 0f;
        SaveGame();
        if (ControllerBattle != null)
            ControllerBattle.RefreshExpBoostLabel();
        if (ControllerShop != null)
            ControllerShop.RefreshIfVisible();
    }

    void TickExpBoost2(float deltaSeconds)
    {
        if (deltaSeconds <= 0f || ExpBoost2RemainMs <= 0)
            return;
        _expBoost2Fraction += deltaSeconds * 1000f;
        if (_expBoost2Fraction < 1f)
            return;
        long drop = (long)_expBoost2Fraction;
        _expBoost2Fraction -= drop;
        if (drop > ExpBoost2RemainMs)
            drop = ExpBoost2RemainMs;
        ExpBoost2RemainMs -= drop;
        _expBoost2Dirty = true;
        _expBoost2SaveWait += deltaSeconds;
        if (ExpBoost2RemainMs > 0)
        {
            if (_expBoost2SaveWait >= 10f)
                FlushExpBoost2();
            return;
        }
        ExpBoost2RemainMs = 0;
        _expBoost2Fraction = 0f;
        _expBoost2SaveWait = 0f;
        FlushExpBoost2();
        if (ControllerBattle != null)
            ControllerBattle.RefreshExpBoostLabel();
        if (ControllerShop != null)
            ControllerShop.RefreshIfVisible();
    }

    void FlushExpBoost2()
    {
        if (!_expBoost2Dirty)
            return;
        _expBoost2Dirty = false;
        _expBoost2SaveWait = 0f;
        SaveGame();
    }

    bool ExpireBattleSpeed8()
    {
        if (Shop != null && Shop.IapSpeed16)
            return false;
        if (BattleSpeed8RemainMs > 0)
            return false;
        if (BattleSpeedCap <= 4)
            return false;
        BattleSpeedCap = 4;
        if (BattleSpeed > BattleSpeedCap)
            BattleSpeed = BattleSpeedCap;
        return true;
    }

    public void SetBattleSpeedCap(int cap)
    {
        if (cap == 16)
        {
            if (Shop == null || !Shop.IapSpeed16)
                return;
            BattleSpeedCap = 16;
            if (BattleSpeed > BattleSpeedCap)
                BattleSpeed = BattleSpeedCap;
            return;
        }
        if (cap == 8 && !IsBattleSpeed8Active())
            return;
        if (cap != 2 && cap != 4 && cap != 8)
            cap = 4;
        BattleSpeedCap = cap;
        if (BattleSpeed > BattleSpeedCap)
            BattleSpeed = BattleSpeedCap;
    }

    public void SetBattleSpeed(int speed)
    {
        int cap = GetBattleSpeedCap();
        if (speed != 2 && speed != 4 && speed != 8 && speed != 16)
        {
            BattleSpeed = 1;
            return;
        }
        if (speed > cap)
            speed = cap;
        BattleSpeed = speed;
    }

    public bool HasTouchedBattleSpeed()
    {
        return BattleSpeedTouched;
    }

    public void MarkBattleSpeedTouched()
    {
        BattleSpeedTouched = true;
    }

    public void HoldBattleSpeedForScreenIdle()
    {
        if (ControllerBattle != null)
            ControllerBattle.HoldSpeedForScreenIdle();
    }

    public void ReleaseBattleSpeedFromScreenIdle()
    {
        if (ControllerBattle != null)
            ControllerBattle.ReleaseSpeedFromScreenIdle();
    }

    public bool GetAdWatchConfirm()
    {
        return AdWatchConfirm;
    }

    public void SetAdWatchConfirm(bool confirm)
    {
        AdWatchConfirm = confirm;
    }

    public bool GetReturnToBattleStage()
    {
        return ReturnToBattleStage;
    }

    public void SetReturnToBattleStage(bool enabled)
    {
        ReturnToBattleStage = enabled;
    }

    public bool GetShowBattleFrontStatus()
    {
        return ShowBattleFrontStatus;
    }

    public void SetShowBattleFrontStatus(bool show)
    {
        ShowBattleFrontStatus = show;
    }

    public bool GetBattleRepeat()
    {
        return BattleRepeat;
    }

    public void SetBattleRepeat(bool on)
    {
        BattleRepeat = on;
        if (ControllerBattle != null)
            ControllerBattle.RefreshStageTitle();
    }

    public int GetClearedBattleStage()
    {
        return ClearedBattleStage;
    }

    public int GetHighestClearedBattleFloor(int stageIndex)
    {
        if (stageIndex == Constants.BATTLE_STAGE_SHARED)
            return ShareStageLibrary.ActiveClearedFloor();
        if (ClearedBattleFloor == null || stageIndex < 1 || stageIndex >= ClearedBattleFloor.Length)
            return 0;
        return ClearedBattleFloor[stageIndex];
    }

    // ギャラリー以外は300階まで。ギャラリーは上限なし。
    public static int StageFloorCap(int stageIndex)
    {
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY)
            return int.MaxValue;
        return Constants.BATTLE_STAGE_FLOOR_CAP;
    }

    // 100階クリアで次の100階。ギャラリー以外は201〜300が最後。
    public int GetBattleFloorWindowStart(int stageIndex)
    {
        if (stageIndex == Constants.BATTLE_STAGE_SHARED)
            return ShareStageRules.WindowStart(ShareStageLibrary.ActiveClearedFloor());
        int cleared = GetHighestClearedBattleFloor(stageIndex);
        if (cleared < 0)
            cleared = 0;
        int start = (cleared / Constants.BATTLE_STAGE_FLOOR_MAX) * Constants.BATTLE_STAGE_FLOOR_MAX + 1;
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY)
            return start;
        int last = ((Constants.BATTLE_STAGE_FLOOR_CAP - 1) / Constants.BATTLE_STAGE_FLOOR_MAX) * Constants.BATTLE_STAGE_FLOOR_MAX + 1;
        if (start > last)
            start = last;
        return start;
    }

    public int GetBattleFloorWindowEnd(int stageIndex)
    {
        int end = GetBattleFloorWindowStart(stageIndex) + Constants.BATTLE_STAGE_FLOOR_MAX - 1;
        int cap = StageFloorCap(stageIndex);
        if (end > cap)
            end = cap;
        return end;
    }

    // ソウガとバトル1の100階クリアで、100階区間の行き来と星を解放する。ギャラリーは対象外。
    public bool IsFloorRangeSelectUnlocked()
    {
        return GetHighestClearedBattleFloor(5) >= Constants.BATTLE_STAGE_FLOOR_MAX;
    }

    public int GetViewedFloorWindowStart(int stageIndex)
    {
        int progress = GetBattleFloorWindowStart(stageIndex);
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY || !IsFloorRangeSelectUnlocked())
            return progress;
        int viewed = Challenges.ViewedWindow(stageIndex);
        int index;
        if (!ChallengeRules.TryRangeIndex(viewed, out index) || viewed > progress)
            return progress;
        return viewed;
    }

    public int GetViewedFloorWindowEnd(int stageIndex)
    {
        int end = GetViewedFloorWindowStart(stageIndex) + Constants.BATTLE_STAGE_FLOOR_MAX - 1;
        int cap = StageFloorCap(stageIndex);
        if (end > cap)
            end = cap;
        return end;
    }

    public bool CanShiftViewedFloorWindow(int stageIndex, int direction)
    {
        if (direction != -1 && direction != 1)
            return false;
        if (!IsFloorRangeSelectUnlocked() || stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return false;
        int next = GetViewedFloorWindowStart(stageIndex) + direction * Constants.BATTLE_STAGE_FLOOR_MAX;
        int index;
        if (!ChallengeRules.TryRangeIndex(next, out index))
            return false;
        return next <= GetBattleFloorWindowStart(stageIndex);
    }

    public bool TryShiftViewedFloorWindow(int stageIndex, int direction)
    {
        if (!CanShiftViewedFloorWindow(stageIndex, direction))
            return false;
        int next = GetViewedFloorWindowStart(stageIndex) + direction * Constants.BATTLE_STAGE_FLOOR_MAX;
        int progress = GetBattleFloorWindowStart(stageIndex);
        Challenges.SetViewedWindow(stageIndex, next == progress ? 0 : next);
        SaveGame();
        return true;
    }

    public int ChallengeSlotCount(int stageIndex, int rangeStart)
    {
        List<ChallengeKind> slots = new List<ChallengeKind>();
        ChallengeRules.CollectSlots(stageIndex, rangeStart, slots);
        return slots.Count;
    }

    public bool IsChallengeStarLit(int stageIndex, int rangeStart, int slot)
    {
        List<ChallengeKind> slots = new List<ChallengeKind>();
        ChallengeRules.CollectSlots(stageIndex, rangeStart, slots);
        if (slot < 0 || slot >= slots.Count)
            return false;
        return Challenges.IsDone(stageIndex, rangeStart, slots[slot]);
    }

    public int GetEarnedChallengeStars()
    {
        return Challenges.EarnedStars();
    }

    public int GetSpentChallengeStars()
    {
        return Challenges.SpentStars();
    }

    public int GetHeldChallengeStars()
    {
        int held = Challenges.EarnedStars() - Challenges.SpentStars();
        return held > 0 ? held : 0;
    }

    // 消費しても達成フラグと育成上限は残る。強化画面でスキル解放に使う。
    public bool TrySpendChallengeStars(int count)
    {
        if (!Challenges.TrySpend(count))
            return false;
        SaveGame();
        return true;
    }

    public ulong GetWhitePixelStock()
    {
        return PixelStock(EnhanceSkillCatalog.WhiteR, EnhanceSkillCatalog.WhiteG, EnhanceSkillCatalog.WhiteB);
    }

    public bool IsEnhanceUnlocked(EnhanceSkillId id)
    {
        return Enhance.IsUnlocked(id);
    }

    public int EnhanceLevel(EnhanceSkillId id)
    {
        return Enhance.Level(id);
    }

    public int EnhanceLevelCap(EnhanceSkillId id)
    {
        EnhanceSkillDef def = EnhanceSkillCatalog.Get(id);
        if (def == null)
            return 1;
        return EnhanceSkillCatalog.LevelCap(def.CapKind, CharacterLevelCapInt());
    }

    int CharacterLevelCapInt()
    {
        long cap = BattleBalance != null ? BattleBalance.MaxLevel : BattleBalanceConfig.InitialLevelCap;
        if (cap < 1)
            return 1;
        if (cap > int.MaxValue)
            return int.MaxValue;
        return (int)cap;
    }

    public bool TryUnlockEnhance(EnhanceSkillId id)
    {
        if (!Enhance.TryBeginAction())
            return false;
        bool changed = false;
        try
        {
            EnhanceSkillDef def = EnhanceSkillCatalog.Get(id);
            if (def == null || Enhance.IsUnlocked(id))
                return false;
            if (!Challenges.TrySpend(def.UnlockStars))
                return false;
            if (!Enhance.Unlock(id))
                return false;
            changed = true;
        }
        finally
        {
            Enhance.EndAction();
        }
        if (!changed)
            return false;
        // busy を外してから保存する。保存中の再入で強化が落ちないようにする。
        if (!SaveGame())
            Debug.LogError("強化の解放をセーブできませんでした。");
        NotifyEnhanceChanged(id);
        return true;
    }

    public bool TryUpgradeEnhance(EnhanceSkillId id)
    {
        if (!Enhance.TryBeginAction())
            return false;
        bool changed = false;
        int levelBefore = 0;
        long cost = 0;
        try
        {
            EnhanceSkillDef def = EnhanceSkillCatalog.Get(id);
            if (def == null || !Enhance.IsUnlocked(id))
                return false;
            int cap = EnhanceLevelCap(id);
            levelBefore = Enhance.Level(id);
            if (levelBefore >= cap)
                return false;
            cost = EnhanceSkillCatalog.UpgradeCost(def, levelBefore + 1);
            if (cost < 1 || cost == long.MaxValue)
                return false;
            // 先にレベルを上げ、支払い失敗時だけ戻す。
            if (!Enhance.LevelUp(id, cap))
                return false;
            if (!TrySpendWhitePixels(cost))
            {
                Enhance.SetLevel(id, levelBefore);
                return false;
            }
            if (id == EnhanceSkillId.HpBonus || id == EnhanceSkillId.AtkBonus || id == EnhanceSkillId.DefBonus)
                ApplyAcademyToAllCharacters();
            changed = true;
        }
        finally
        {
            Enhance.EndAction();
        }
        if (!changed)
            return false;
        if (!SaveGame())
        {
            Debug.LogError("強化をセーブできませんでした。レベルを戻します。");
            Enhance.SetLevel(id, levelBefore);
            GrantWhitePixels(cost);
            NotifyEnhanceChanged(id);
            return false;
        }
        NotifyEnhanceChanged(id);
        return true;
    }

    void GrantWhitePixels(long count)
    {
        if (count < 1 || _pixels == null)
            return;
        int r = EnhanceSkillCatalog.WhiteR;
        int g = EnhanceSkillCatalog.WhiteG;
        int b = EnhanceSkillCatalog.WhiteB;
        _pixels.Add(r, g, b, (ulong)count);
    }

    void NotifyEnhanceChanged(EnhanceSkillId id)
    {
        if (ControllerEnhance != null)
            ControllerEnhance.Refresh();
        if (id == EnhanceSkillId.RgbTapBonus
            || id == EnhanceSkillId.AutoR
            || id == EnhanceSkillId.AutoG
            || id == EnhanceSkillId.AutoB)
            UpdateRGBProductionScene();
    }

    bool TrySpendWhitePixels(long count)
    {
        if (count < 1)
            return false;
        ulong held = GetWhitePixelStock();
        if (held < (ulong)count)
            return false;
        try
        {
            SpendPixel(EnhanceSkillCatalog.WhiteR, EnhanceSkillCatalog.WhiteG, EnhanceSkillCatalog.WhiteB, count);
            return true;
        }
        catch
        {
            return false;
        }
    }

    int EnhanceEffectLevel(EnhanceSkillId id)
    {
        if (!Enhance.IsUnlocked(id))
            return 0;
        return Enhance.Level(id);
    }

    ulong EnhanceRgbTapBonus()
    {
        long amount = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.RgbTapBonus, EnhanceEffectLevel(EnhanceSkillId.RgbTapBonus));
        return amount < 0 ? 0UL : (ulong)amount;
    }

    ulong EnhanceAutoAmount(EnhanceSkillId id)
    {
        long amount = EnhanceSkillCatalog.EffectAmount(id, EnhanceEffectLevel(id));
        return amount < 0 ? 0UL : (ulong)amount;
    }

    // 生成ボーナスはそのまま足す。タップボーナスは通常の半分のRGBを払えたときだけ足す。
    // 払えないときは追加しない。スピードアップの進行と、完了時の通常個数はここでは触らない。
    void GrantEnhancePixelExtras(int slot, int pixelR, int pixelG, int pixelB)
    {
        long gen = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.PixelGenBonus, EnhanceEffectLevel(EnhanceSkillId.PixelGenBonus));
        if (gen > 0)
            AddPixelsCapped(pixelR, pixelG, pixelB, (ulong)gen);

        ulong tapBonus = PixelSpeedTapBonusCount(slot);
        if (tapBonus == 0)
            return;
        if (!TrySpendHalfRgb(pixelR, pixelG, pixelB, tapBonus))
            return;
        AddPixelsCapped(pixelR, pixelG, pixelB, tapBonus);
    }

    ulong PixelSpeedTapBonusCount(int slot)
    {
        long tapLevel = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.PixelSpeedTapBonus, EnhanceEffectLevel(EnhanceSkillId.PixelSpeedTapBonus));
        long taps = 0;
        if (slot >= 0 && slot < PixelSpeedTapCounts.Length)
            taps = PixelSpeedTapCounts[slot];
        if (tapLevel <= 0 || taps <= 0)
            return 0;
        if (taps > long.MaxValue / tapLevel)
            return ulong.MaxValue;
        return (ulong)(taps * tapLevel);
    }

    // 追加個数ぶんの通常RGB（色×個数）の半分。端数は切り上げ。計算できない大きさは払えない。
    bool TrySpendHalfRgb(int pixelR, int pixelG, int pixelB, ulong count)
    {
        if (!HalfChannelCost(pixelR, count, out ulong costR))
            return false;
        if (!HalfChannelCost(pixelG, count, out ulong costG))
            return false;
        if (!HalfChannelCost(pixelB, count, out ulong costB))
            return false;
        if (CurR < costR || CurG < costG || CurB < costB)
            return false;
        CurR -= costR;
        CurG -= costG;
        CurB -= costB;
        return true;
    }

    static bool HalfChannelCost(int channel, ulong count, out ulong cost)
    {
        cost = 0;
        if (channel <= 0 || count == 0)
            return true;
        ulong unit = (ulong)channel;
        if (count > ulong.MaxValue / unit)
            return false;
        ulong full = unit * count;
        if (full == ulong.MaxValue)
            return false;
        cost = (full + 1UL) / 2UL;
        return true;
    }

    int EnhanceCharacterTapBonus()
    {
        long amount = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.CharTapBonus, EnhanceEffectLevel(EnhanceSkillId.CharTapBonus));
        if (amount < 0)
            return 0;
        if (amount > int.MaxValue)
            return int.MaxValue;
        return (int)amount;
    }

    void NotePixelSpeedTap(int slot)
    {
        if (slot < 0 || slot >= PixelSpeedTapCounts.Length)
            return;
        if (PixelSpeedTapCounts[slot] < int.MaxValue)
            PixelSpeedTapCounts[slot]++;
    }

    void ClearPixelSpeedTapCounts()
    {
        if (PixelSpeedTapCounts == null)
            return;
        for (int i = 0; i < PixelSpeedTapCounts.Length; i++)
            PixelSpeedTapCounts[i] = 0;
    }

    void ClearPixelSpeedTap(int slot)
    {
        if (slot < 0 || slot >= PixelSpeedTapCounts.Length)
            return;
        PixelSpeedTapCounts[slot] = 0;
    }

    void AddPixelsCapped(int r, int g, int b, ulong amount)
    {
        if (amount == 0 || _pixels == null)
            return;
        if (r < 0 || g < 0 || b < 0 || r > 255 || g > 255 || b > 255)
            return;
        _pixels.Add(r, g, b, amount);
    }

    void ApplyAcademyToAllCharacters()
    {
        long hp = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.HpBonus, EnhanceEffectLevel(EnhanceSkillId.HpBonus));
        long atk = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.AtkBonus, EnhanceEffectLevel(EnhanceSkillId.AtkBonus));
        long def = EnhanceSkillCatalog.EffectAmount(EnhanceSkillId.DefBonus, EnhanceEffectLevel(EnhanceSkillId.DefBonus));
        if (CharactersAll != null)
        {
            for (int i = 1; i < CharactersAll.Length; i++)
            {
                CharacterClass character = CharactersAll[i];
                if (character == null || character.ID == 0)
                    continue;
                character.ApplyAcademyBonus(hp, atk, def);
                if (ControllerBattle != null)
                    ControllerBattle.ApplyAllyFusion(character);
            }
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character == null || character.ID < ImportedCharacters.FirstId)
                return;
            character.ApplyAcademyBonus(hp, atk, def);
            if (ControllerBattle != null)
                ControllerBattle.ApplyAllyFusion(character);
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character == null)
                return;
            character.ApplyAcademyBonus(hp, atk, def);
            if (ControllerBattle != null)
                ControllerBattle.ApplyAllyFusion(character);
        });
    }

    void TryGrantEnhanceHalfCharacter(CharacterClass produced)
    {
        if (produced == null)
            return;
        int chance = EnhanceEffectLevel(EnhanceSkillId.CharChanceBonus);
        if (chance < 1)
            return;
        if (chance > 50)
            chance = 50;
        if (UnityEngine.Random.Range(0, 100) >= chance)
            return;
        if (IsOwnedAtCap(produced))
            return;
        produced.GainOwnedTier(OwnedTier.Half, 1, BattleBalance.MaxLives);
    }

    public bool TryCompleteChallenge(int stageIndex, int rangeStart, ChallengeKind kind)
    {
        if (!IsFloorRangeSelectUnlocked())
            return false;
        if (!ChallengeRules.IsOffered(stageIndex, rangeStart, kind))
            return false;
        if (!Challenges.MarkDone(stageIndex, rangeStart, kind))
            return false;
        _challengeDirty = true;
        _challengeAwardStage = stageIndex;
        _challengeAwardRange = rangeStart;
        return true;
    }

    public void ReportBossClearTime(int stageIndex, int rangeStart, bool midBoss, float normalSeconds)
    {
        ChallengeKind kind = midBoss ? ChallengeKind.MidBossTime : ChallengeKind.BossTime;
        if (!ChallengeRules.IsOffered(stageIndex, rangeStart, kind))
            return;
        if (normalSeconds < 0f)
            normalSeconds = 0f;
        if (Challenges.NoteTime(stageIndex, rangeStart, midBoss, normalSeconds))
            _challengeTimeDirty = true;
        if (normalSeconds <= ChallengeRules.TimeLimit(kind))
            TryCompleteChallenge(stageIndex, rangeStart, kind);
    }

    public void FlushChallengeAwards()
    {
        if (!_challengeDirty && !_challengeTimeDirty)
            return;
        bool newStar = _challengeDirty;
        int awardStage = _challengeAwardStage;
        int awardRange = _challengeAwardRange;
        _challengeDirty = false;
        _challengeTimeDirty = false;
        _challengeAwardStage = 0;
        _challengeAwardRange = 0;
        if (newStar)
        {
            ApplyCharacterLevelCap();
            ApplyFusionCountCap();
            LatchQuests();
            // 100階クリアで次の区間に進んでも、取った星が見える区間を残す。
            ShowChallengeAwardWindow(awardStage, awardRange);
            if (ControllerBattleStage != null)
                ControllerBattleStage.Refresh();
            if (ControllerEnhance != null)
                ControllerEnhance.Refresh();
            if (ControllerBattle != null)
                ControllerBattle.RefreshQuestBoard();
        }
        SaveGame();
    }

    // 星を取った100階区間をステージカードに出す。進捗の先頭なら Viewed=0。
    void ShowChallengeAwardWindow(int stageIndex, int rangeStart)
    {
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return;
        int index;
        if (!ChallengeRules.TryRangeIndex(rangeStart, out index))
            return;
        int progress = GetBattleFloorWindowStart(stageIndex);
        if (rangeStart > progress)
            return;
        Challenges.SetViewedWindow(stageIndex, rangeStart == progress ? 0 : rangeStart);
    }

    //クリア階の次の階が含まれる10階区切りの始まり。未クリアなら、今の100階の先頭。
    public int GetMaxBattleFloorFrom(int stageIndex)
    {
        return MaxStartInWindow(stageIndex, GetViewedFloorWindowStart(stageIndex));
    }

    int MaxStartInWindow(int stageIndex, int windowStart)
    {
        int cleared = GetHighestClearedBattleFloor(stageIndex);
        int relative = cleared - (windowStart - 1);
        if (relative < 0)
            relative = 0;
        int from = windowStart - 1 + MaxBattleFloorFrom(relative);
        int windowEnd = windowStart + Constants.BATTLE_STAGE_FLOOR_MAX - 1;
        int cap = StageFloorCap(stageIndex);
        if (windowEnd > cap)
            windowEnd = cap;
        int lastBand = windowEnd - Constants.BATTLE_STAGE_FLOOR_STEP + 1;
        if (from > lastBand)
            from = lastBand;
        if (from < windowStart)
            from = windowStart;
        return from;
    }

    public static int MaxBattleFloorFrom(int clearedFloor)
    {
        if (clearedFloor < 0)
            clearedFloor = 0;
        int next = clearedFloor + 1;
        if (next > Constants.BATTLE_STAGE_FLOOR_MAX)
            next = Constants.BATTLE_STAGE_FLOOR_MAX;
        int step = Constants.BATTLE_STAGE_FLOOR_STEP;
        return ((next - 1) / step) * step + 1;
    }

    public bool MarkBattleFloorCleared(int stageIndex, int floor)
    {
        if (ClearedBattleFloor == null || stageIndex < 1 || stageIndex >= ClearedBattleFloor.Length)
            return false;
        if (floor < 1)
            return false;
        if (floor > StageFloorCap(stageIndex))
            return false;
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY)
            NoteGalleryClear();
        int previous = ClearedBattleFloor[stageIndex];
        bool advanced = false;
        if (floor > previous)
        {
            ClearedBattleFloor[stageIndex] = floor;
            advanced = true;
        }
        if (advanced && HundredFloorBlocks(floor) > HundredFloorBlocks(previous))
        {
            ApplyCharacterLevelCap();
            ApplyFusionCountCap();
        }
        if (advanced && ControllerBattleStage != null)
            ControllerBattleStage.RefreshFloorSliderLimit();
        if (Story != null)
            Story.CatchUp(this);
        if (_messages != null)
            _messages.NoteFloorCleared(stageIndex, floor);
        RefreshMessages();
        return advanced;
    }

    void NormalizeClearedBattleFloors()
    {
        int need = Constants.BATTLE_STAGE_GALLERY + 1;
        int oldLen = ClearedBattleFloor != null ? ClearedBattleFloor.Length : 0;
        if (ClearedBattleFloor == null || ClearedBattleFloor.Length < need)
        {
            int[] next = new int[need];
            if (ClearedBattleFloor != null)
            {
                int copy = ClearedBattleFloor.Length < next.Length ? ClearedBattleFloor.Length : next.Length;
                for (int i = 0; i < copy; i++)
                    next[i] = ClearedBattleFloor[i];
            }
            ClearedBattleFloor = next;
        }

        // ギャラリー番号を6→7へ移した。長さ7の旧セーブは[6]がギャラリー進捗。
        if (oldLen == 7 && ClearedBattleFloor.Length >= 8)
        {
            ClearedBattleFloor[7] = ClearedBattleFloor[6];
            ClearedBattleFloor[6] = 0;
        }

        for (int stage = 1; stage <= Constants.BATTLE_STAGE_NUM; stage++)
        {
            if (ClearedBattleFloor[stage] < 0)
                ClearedBattleFloor[stage] = 0;
            if (stage <= ClearedBattleStage && ClearedBattleFloor[stage] < Constants.BATTLE_STAGE_FLOOR_MAX)
                ClearedBattleFloor[stage] = Constants.BATTLE_STAGE_FLOOR_MAX;
            if (ClearedBattleFloor[stage] > Constants.BATTLE_STAGE_FLOOR_CAP)
                ClearedBattleFloor[stage] = Constants.BATTLE_STAGE_FLOOR_CAP;
        }

        if (ClearedBattleFloor[Constants.BATTLE_STAGE_GALLERY] < 0)
            ClearedBattleFloor[Constants.BATTLE_STAGE_GALLERY] = 0;
    }

    public bool IsKnownBattleStage(int stageIndex)
    {
        return (stageIndex >= 1 && stageIndex <= Constants.BATTLE_STAGE_NUM)
            || stageIndex == Constants.BATTLE_STAGE_GALLERY
            || stageIndex == Constants.BATTLE_STAGE_SHARED;
    }

    public bool CanEnterStage(int stageIndex)
    {
        if (stageIndex == Constants.BATTLE_STAGE_SHARED)
            return ShareStageLibrary.ActiveStage() != null;
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY)
            return HasClearedImportQuest();
        return IsBattleStageUnlocked(stageIndex);
    }

    public bool HasClearedImportQuest()
    {
        EnsureQuestDefaults();
        LatchQuests();
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].Metric == QuestMetric.ImportedOfSize && IsQuestCleared(all[i]))
                return true;
        }
        return false;
    }

    public void CollectImportedCharacterIds(List<uint> ids)
    {
        if (ids == null)
            return;
        ids.Clear();
        ImportedCharacters.ForEach(character =>
        {
            if (character != null && character.ID >= ImportedCharacters.FirstId)
                ids.Add(character.ID);
        });
    }

    public bool IsSortieFloorRange(int stageIndex, int floorFrom, int floorTo)
    {
        int step = Constants.BATTLE_STAGE_FLOOR_STEP;
        if (step < 1)
            step = 1;
        if (stageIndex == Constants.BATTLE_STAGE_SHARED)
        {
            SharedStageRecord shared = ShareStageLibrary.ActiveStage();
            return shared != null && ShareStageRules.IsPlayableWindow(shared.ClearedFloor, floorFrom, floorTo);
        }
        if (!IsKnownBattleStage(stageIndex))
            return false;
        if (floorFrom < 1 || floorTo < floorFrom || floorTo > StageFloorCap(stageIndex))
            return false;
        int window = ChallengeRules.RangeStartOf(floorFrom);
        int windowEnd = ChallengeRules.RangeEnd(window);
        int cap = StageFloorCap(stageIndex);
        if (windowEnd > cap)
            windowEnd = cap;
        if (floorTo > windowEnd)
            return false;
        if ((floorFrom - window) % step != 0)
            return false;
        if ((floorTo - window + 1) % step != 0)
            return false;
        int progress = GetBattleFloorWindowStart(stageIndex);
        if (window > progress)
            return false;
        if (stageIndex == Constants.BATTLE_STAGE_GALLERY && window != progress)
            return false;
        return true;
    }

    // テスト用 ID 31〜37（スライムキング・色ネコ）。登録から外したので所持も消す。
    void RetireUnusedTestMonsters()
    {
        for (uint id = 31; id <= 37; id++)
        {
            CharacterClass character = ImportedCharacters.FindAny(CharactersAll, id);
            if (character == null)
                continue;
            character.OwnedNumCur = 0;
            character.OwnedNumMax = 0;
            character.Whereabouts = Place.None;
            ReleaseCharacterFromProduction(id);
            ClearBattlePartyCharacter(id);
        }
    }

    // 0.0.4 より前は ID 4 以降も初期所持だった。仲間化で持ったネコ（いまの ID 33 以降）はそのまま残す。
    // 版が空のときは所持を外さない。
    void DropFormerStarterOwnership(string savedVersion)
    {
        if (string.IsNullOrEmpty(savedVersion) || !SaveClass.IsOlderThan(savedVersion, "0.0.4"))
            return;

        CharacterDefinition[] roster = CharacterRoster.All;
        for (int i = 0; i < roster.Length; i++)
        {
            CharacterDefinition def = roster[i];
            if (def.StartsOwned || def.Id >= 33)
                continue;
            if (def.Id < 1 || def.Id > Constants.CHARACTERS_ALL_NUM)
                continue;

            CharacterClass character = ImportedCharacters.FindAny(CharactersAll, (uint)(def.Id));
            if (character == null || character.ID != def.Id)
                continue;

            character.OwnedNumCur = 0;
            character.OwnedNumMax = 0;
            character.Whereabouts = Place.None;
            ReleaseCharacterFromProduction(def.Id);
            ClearBattlePartyCharacter(def.Id);
        }

        SaveGame();
    }

    void ClearBattlePartyCharacter(uint characterId)
    {
        for (int setIndex = 1; setIndex <= Constants.BATTLE_PARTY_SET_NUM; setIndex++)
        {
            for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
            {
                for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
                {
                    if (BattlePartyCharacterIds[setIndex, x, y] == characterId)
                        BattlePartyCharacterIds[setIndex, x, y] = 0;
                }
            }
        }
    }

    // そのステージの100階までクリアしている。
    public bool IsBattleStageCleared(int stageIndex)
    {
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return false;
        if (GetHighestClearedBattleFloor(stageIndex) >= Constants.BATTLE_STAGE_FLOOR_MAX)
            return true;
        return stageIndex <= ClearedBattleStage;
    }

    // ステージ1は最初から開放。
    // チュートリアル100階でスライムの森、200階でチグサとバトル１が開く。
    // 4〜5は、1つ前のステージをクリアしているときだけ開放。
    // 6（チグサとバトル２）はメインクエスト205の受け取りで開放。
    public bool IsBattleStageUnlocked(int stageIndex)
    {
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return false;
        if (stageIndex == 1)
            return true;
        if (stageIndex == 2)
            return IsBattleStageCleared(1);
        if (stageIndex == 3)
            return GetHighestClearedBattleFloor(1) >= Constants.BATTLE_STAGE_FLOOR_MAX * 2;
        if (stageIndex == 6)
            return IsMainFeatureOpen(MainFeature.ChigusaBattle2);
        return IsBattleStageCleared(stageIndex - 1);
    }

    // 一覧の先頭にある未受け取りメインの報酬がステージ開放なら、そのステージ番号。なければ 0。
    public int StageUnlockPreview()
    {
        QuestDef def = QuestCatalog.Find(FirstOpenMainQuestId());
        if (def == null || !def.Main)
            return 0;
        int stage = QuestCatalog.UnlockedStage(def);
        if (stage < 1 || IsBattleStageUnlocked(stage))
            return 0;
        return stage;
    }

    // 未開放のステージ名は、ステージ選択と同じ「？？？」にする。番号の大きい名前から替える。
    // 先頭メインの報酬がそのステージ開放なら、名前は隠さない。
    public string MaskLockedStageNames(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;
        int preview = StageUnlockPreview();
        for (int stage = Constants.BATTLE_STAGE_NUM; stage >= 1; stage--)
        {
            if (IsBattleStageUnlocked(stage) || stage == preview)
                continue;
            text = text.Replace(ControllerBattleStageClass.GetStageName(stage), "？？？");
        }
        if (!IsGalleryEntered())
            text = text.Replace(ControllerBattleStageClass.GetStageName(Constants.BATTLE_STAGE_GALLERY), "？？？");
        return text;
    }

    // ギャラリーは読込クエストのクリアで入れる。表示の置換では進行を書き直さない。
    bool IsGalleryEntered()
    {
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].Metric == QuestMetric.ImportedOfSize && IsQuestCleared(all[i]))
                return true;
        }
        return false;
    }

    //出撃中のステージをクリアしたことにする。次のステージが開放される
    public bool MarkBattleStageCleared()
    {
        if (!IsBattleStageUnlocked(ActiveBattleStage))
            return false;
        MarkBattleFloorCleared(ActiveBattleStage, Constants.BATTLE_STAGE_FLOOR_MAX);
        int prefix = 0;
        for (int stage = 1; stage <= Constants.BATTLE_STAGE_NUM; stage++)
        {
            if (GetHighestClearedBattleFloor(stage) < Constants.BATTLE_STAGE_FLOOR_MAX)
                break;
            prefix = stage;
        }
        if (prefix > ClearedBattleStage)
            ClearedBattleStage = prefix;
        ApplyCharacterLevelCap();
        ApplyFusionCountCap();
        ApplyFusionButtonLock();
        return true;
    }

    bool HasBattlePartyMember(int setIndex)
    {
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return false;

        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                if (BattlePartyCharacterIds[setIndex, x, y] != 0)
                    return true;
            }
        }
        return false;
    }

    public bool RequestBattleWithdraw()
    {
        return ControllerBattle != null && ControllerBattle.RequestWithdraw();
    }

    public bool IsBattleRunning()
    {
        return ControllerBattle != null && ControllerBattle.IsRunning();
    }

    public void ShowBattleStageBackground(int stageIndex)
    {
        if (ControllerBattle != null)
            ControllerBattle.ApplyStageBackground(stageIndex);
    }

    public void EndRunningBattle()
    {
        if (ControllerBattle != null)
            ControllerBattle.EndRunningBattle();
    }

    public void LeaveBattle()
    {
        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
        {
            if (ImportedCharacters.FindAny(CharactersAll, (uint)(i)) != null && ImportedCharacters.FindAny(CharactersAll, (uint)(i)).Whereabouts == Place.Battle)
                ImportedCharacters.FindAny(CharactersAll, (uint)(i)).Whereabouts = Place.None;
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character != null && character.Whereabouts == Place.Battle)
                character.Whereabouts = Place.None;
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character != null && character.Whereabouts == Place.Battle)
                character.Whereabouts = Place.None;
        });
        ShareStageLibrary.ClearActive();
        ActiveBattlePartySet = 0;
        ActiveBattleStage = 0;
        ActiveBattleFloorFrom = 0;
        ActiveBattleFloorTo = 0;
        ActiveBattleFloor = 0;
    }

    public bool IsBattleRepeatOn()
    {
        return ControllerBattleStage != null && ControllerBattleStage.IsRepeatOn();
    }

    public bool BeginAutoBattle()
    {
        if (ControllerBattle == null)
            return false;
        if (ControllerBattle.IsRunning())
            return true;
        if (ActiveBattleStage == 0 || ActiveBattlePartySet == 0)
            return false;
        ControllerBattle.Begin(ActiveBattleStage, ActiveBattlePartySet, ActiveBattleFloorFrom, ActiveBattleFloorTo);
        return ControllerBattle.IsRunning();
    }

    // 読み込んだ出撃が有効なら、保存した階と倍速でバトルを開く
    bool ResumeSortie()
    {
        if (ControllerBattle == null)
            return false;
        if (ActiveBattlePartySet == 0 || !IsKnownBattleStage(ActiveBattleStage))
            return false;
        if (!CanEnterStage(ActiveBattleStage) || !IsSortieFloorRange(ActiveBattleStage, ActiveBattleFloorFrom, ActiveBattleFloorTo))
            return WithdrawSavedSortie();
        if (!HasBattlePartyMember(ActiveBattlePartySet))
            return WithdrawSavedSortie();
        if (ActiveBattleFloor > ActiveBattleFloorTo)
        {
            if (IsBattleRepeatOn())
                ActiveBattleFloor = ActiveBattleFloorFrom;
            else
                return WithdrawSavedSortie();
        }
        if (ActiveBattleFloor < ActiveBattleFloorFrom)
            ActiveBattleFloor = ActiveBattleFloorFrom;

        EnsureSortiePlaces();
        if (!BeginAutoBattle())
            return WithdrawSavedSortie();
        return true;
    }

    bool WithdrawSavedSortie()
    {
        if (ActiveBattlePartySet != 0 || ActiveBattleStage != 0)
            LeaveBattle();
        SaveGame();
        return false;
    }

    void EnsureSortiePlaces()
    {
        PlaceSortieCharacters(ActiveBattlePartySet);
        ReleasePeopleFromProduction(ActiveBattlePartySet);
        RefreshProductionAssignmentViews();
    }

    public BattleBalanceConfig GetBattleBalance()
    {
        return BattleBalance;
    }

    public CharacterClass GetCharacter(uint characterId)
    {
        CharacterClass character = CharacterOf(characterId);
        if (character == null || character.ID != characterId)
            return null;
        return character;
    }

    public string GetRgbText()
    {
        return "R " + UiNumber.Format(CurR) + "   G " + UiNumber.Format(CurG) + "   B " + UiNumber.Format(CurB);
    }

    public void AddBattleRgb(CharacterAttribute attribute, long amount)
    {
        long r;
        long g;
        long b;
        BattleRewardCalculator.SplitRgb(attribute, amount, out r, out g, out b);
        AddRgbChannel(ref CurR, MaxR, r, 0);
        AddRgbChannel(ref CurG, MaxG, g, 1);
        AddRgbChannel(ref CurB, MaxB, b, 2);
    }

    public void AddBattlePixels(int r, int g, int b, long count)
    {
        if (_pixels == null || count <= 0)
            return;
        if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
            return;
        _pixels.Add(r, g, b, (ulong)count);
    }

    // RELEASE_REMOVE_TEST_GRANTS: 設定画面のテストボタン。エディタと Development Build だけ実行する。
    public void DebugGrantRgb(ulong amount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantDebugRgb(ref CurR, ref MaxR, amount);
        GrantDebugRgb(ref CurG, ref MaxG, amount);
        GrantDebugRgb(ref CurB, ref MaxB, amount);
        UpdateRGBProductionScene();
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 階調の全色に足す。バイト全通りに足すとセーブが膨らむ。
    public void DebugGrantAllPixels(ulong amount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantGradationPixels(amount);
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 登録済みのモンスター全員に足す。上限は所持数の最大。
    public void DebugGrantOwned(int amount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (CharactersAll == null || amount <= 0)
            return;
        int cap = BattleBalance != null ? BattleBalance.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        for (int i = 0; i < CharactersAll.Length; i++)
        {
            CharacterClass character = CharactersAll[i];
            if (character == null || character.ID == 0)
                continue;
            if (!CharacterRoster.Contains(character.ID))
                continue;
            int before = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
            double rateBefore = character.NextLifeMultiplier(PersonBalance);
            character.GainOwned(amount, cap);
            int after = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
            if (after > before && ControllerBattle != null)
                ControllerBattle.AddAllyLives(character.ID, after - before);
            NoteOwnedMultiplier(character, rateBefore);
        }
        ShowCharacterOwnedNum();
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 設定画面のテストボタン。無料ガチャチケットを足す。
    public void DebugGrantGachaTickets(int amount)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Gacha == null || amount <= 0)
            return;
        Gacha.AddFreeTickets(amount);
        if (ControllerGacha != null)
            ControllerGacha.RefreshIfVisible();
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 今のセーブを .icsave ファイルにして保存ダイアログを開く。エディタと Development Build だけ実行する。
    public void ExportTestSave(Action<string> onDone)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (SaveBlocked)
        {
            if (onDone != null)
                onDone("今はセーブできないので書き出せません。");
            return;
        }
        if (!SaveGame())
        {
            if (onDone != null)
                onDone("保存できなかったので書き出せません。");
            return;
        }
        byte[] body;
        string message;
        if (!TestSaveSnapshot.TryBuild(out body, out message))
        {
            if (onDone != null)
                onDone(message);
            return;
        }
        string baseName = "ICS-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
        TestSaveFiles.Save(body, baseName, saved =>
        {
            if (onDone != null)
                onDone(saved ? "ファイルに書き出しました。" : "ファイルの保存を中止しました。");
        });
#else
        if (onDone != null)
            onDone("このビルドでは実行できません。");
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 選んだ .icsave を読み込んでセーブに戻す。エディタと Development Build だけ実行する。
    public void ConfirmImportTestSave(Action<string> onDone)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (SaveBlocked)
        {
            if (onDone != null)
                onDone("今はセーブを読み込めません。");
            return;
        }
        TestSaveFiles.Pick(path =>
        {
            if (path == null)
            {
                if (onDone != null)
                    onDone("ファイル選択を開けませんでした。");
                return;
            }
            if (path.Length == 0)
            {
                if (onDone != null)
                    onDone("ファイル選択を中止しました。");
                return;
            }
            byte[] body;
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length > 128L * 1024L * 1024L)
                {
                    if (onDone != null)
                        onDone(info.Exists ? "ファイルが大きすぎます。" : "ファイルを読めませんでした。");
                    return;
                }
                body = File.ReadAllBytes(path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("セーブファイルを読めませんでした。 " + exception.Message);
                if (onDone != null)
                    onDone("ファイルを読めませんでした。");
                return;
            }
            string blocked;
            if (!TestSaveSnapshot.CanApply(body, out blocked))
            {
                if (onDone != null)
                    onDone(blocked);
                return;
            }
            ShowConfirm("選んだファイルのセーブに戻します。\n今の進行は捨てて、再起動が必要です。", () =>
            {
                string restoredMessage;
                bool restored = TestSaveSnapshot.Apply(body, out restoredMessage);
                if (restored)
                {
                    SaveBlocked = true;
                    SaveFailureNotified = true;
                    HideSaveNotice();
                    ShowRestartLock();
                }
                if (onDone != null)
                    onDone(restoredMessage);
            });
        });
#else
        if (onDone != null)
            onDone("このビルドでは実行できません。");
#endif
    }

    static void GrantDebugRgb(ref ulong current, ref ulong max, ulong amount)
    {
        if (amount == 0)
            return;
        if (ulong.MaxValue - current < amount)
            current = ulong.MaxValue;
        else
            current += amount;
        if (current > max)
            max = current;
    }

    static int[] GradationColors()
    {
        int colorStep = 256 / GameConfig.GRADATION_LEVELS;
        if (colorStep < 1)
            colorStep = 1;
        int limit = 256 / colorStep;
        int[] colors = new int[limit + 1];
        int count = 0;
        int previous = -1;
        for (int index = 0; index <= limit; index++)
        {
            int color = index * colorStep;
            if (color > 255)
                color = 255;
            if (color == previous)
                continue;
            colors[count] = color;
            count++;
            previous = color;
        }
        if (count == colors.Length)
            return colors;
        int[] trimmed = new int[count];
        for (int i = 0; i < count; i++)
            trimmed[i] = colors[i];
        return trimmed;
    }

    void AddRgbChannel(ref ulong current, ulong max, long amount, int channel)
    {
        if (amount <= 0)
            return;
        GainRgb(ref current, max, (ulong)amount, channel);
    }

    void GainRgb(ref ulong current, ulong max, ulong amount, int channel)
    {
        if (amount == 0)
            return;
        ulong before = current;
        if (ModelProduction != null)
            ModelProduction.Increase(ref current, amount, max);
        else if (current >= max)
            current = max;
        else if (max - current < amount)
            current = max;
        else
            current += amount;
        if (current > before && Quests.DefaultsApplied)
            NoteRgbProduced(channel, current - before);
    }

    public void AddBattleItem(int itemId, int count)
    {
        if (count <= 0)
            return;
        int current = 0;
        ItemCounts.TryGetValue(itemId, out current);
        long sum = (long)current + count;
        if (sum > int.MaxValue)
            sum = int.MaxValue;
        ItemCounts[itemId] = (int)sum;
        Idle.NoteOrb(itemId);
        if (ControllerBattle != null)
            ControllerBattle.RefreshItemBoard();
    }

    public int GetItemCount(int itemId)
    {
        int count;
        if (ItemCounts != null && ItemCounts.TryGetValue(itemId, out count) && count > 0)
            return count;
        return 0;
    }

    // 一度でも入ったアイテムは、所持0でもキーを残す。一覧はこれで「持ったことがある」を見る。
    public bool HasHeldItem(int itemId)
    {
        return ItemCounts != null && ItemCounts.ContainsKey(itemId);
    }

    public void CollectOwnedItemIds(List<int> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (ItemCounts == null)
            return;
        foreach (KeyValuePair<int, int> pair in ItemCounts)
            into.Add(pair.Key);
        into.Sort();
    }

    void KeepItemCount(int itemId, int count)
    {
        if (ItemCounts == null)
            return;
        if (count < 0)
            count = 0;
        ItemCounts[itemId] = count;
    }

    public bool IsEnmusubiArmed()
    {
        return EnmusubiArmed;
    }

    // 所持が1以上のときだけ1つ減らし、次の未所持撃破まで効果を付ける。効果中はもう消費しない。
    public bool TryUseEnmusubi()
    {
        if (EnmusubiArmed)
            return false;
        int count = GetItemCount(ItemIds.EnmusubiOmamori);
        if (count < 1)
            return false;
        KeepItemCount(ItemIds.EnmusubiOmamori, count - 1);
        EnmusubiArmed = true;
        SaveGame();
        if (ControllerBattle != null)
            ControllerBattle.RefreshCharmIcon();
        return true;
    }

    public bool SharedCharmForces(uint characterId)
    {
        return EnmusubiArmed && ShareStageLibrary.CharmForces(characterId);
    }

    public bool CharmForcesUnownedRecruit(uint characterId)
    {
        if (!EnmusubiArmed)
            return false;
        CharacterClass character = GetCharacter(characterId);
        if (character == null)
            return false;
        return character.OwnedNumCur < 1;
    }

    public void EndEnmusubiCharm()
    {
        if (!EnmusubiArmed)
            return;
        EnmusubiArmed = false;
        SaveGame();
        if (ControllerBattle != null)
        {
            ControllerBattle.RefreshCharmIcon();
            ControllerBattle.RefreshItemBoard();
        }
    }

    // 効果が出る前の中止。消費した1個を所持に戻す。仲間化で切れたときは戻さない。
    public void CancelEnmusubiUse()
    {
        if (!EnmusubiArmed)
            return;
        EnmusubiArmed = false;
        KeepItemCount(ItemIds.EnmusubiOmamori, GetItemCount(ItemIds.EnmusubiOmamori) + 1);
        SaveGame();
        if (ControllerBattle != null)
        {
            ControllerBattle.RefreshCharmIcon();
            ControllerBattle.RefreshItemBoard();
        }
    }

    public void CollectOwnedCharactersOfSize(int size, List<uint> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (size < 1)
            return;
        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
            RememberOwnedSize(CharactersAll[i], size, into);
        ForEachImportedCharacter(character => RememberOwnedSize(character, size, into));
        ShareStageLibrary.ForEachCompanion(character => RememberOwnedSize(character, size, into));
        into.Sort();
    }

    static void RememberOwnedSize(CharacterClass character, int size, List<uint> into)
    {
        if (character == null || character.ID == 0 || character.OwnedNumCur < 1)
            return;
        if (character.Size != size)
            return;
        into.Add(character.ID);
    }

    public ExpOrbForecast PreviewExpOrb(uint characterId, int itemId, int count)
    {
        ExpOrbForecast forecast = new ExpOrbForecast();
        CharacterClass character = GetCharacter(characterId);
        if (!CanSpendExpOrb(character, itemId, count))
            return forecast;
        long gain = ItemIds.ExpPerOrb(itemId) * count;
        int used = UsefulOrbCount(character, itemId, count);
        if (used < count)
            gain = ItemIds.ExpPerOrb(itemId) * used;
        forecast = ForecastExp(character, gain);
        forecast.Ok = true;
        forecast.ItemId = itemId;
        forecast.Count = used;
        forecast.Gain = gain;
        return forecast;
    }

    public bool TryUseExpOrbs(uint characterId, int itemId, int count, out ExpOrbForecast forecast)
    {
        forecast = PreviewExpOrb(characterId, itemId, count);
        if (!forecast.Ok || forecast.Unchanged || forecast.Count < 1)
            return false;
        CharacterClass character = GetCharacter(characterId);
        KeepItemCount(itemId, GetItemCount(itemId) - forecast.Count);
        NoteExpOrbUses(forecast.Count);
        character.Level = (ulong)forecast.LevelAfter;
        character.Exp = (ulong)forecast.ExpAfter;
        character.ExpMax = (ulong)forecast.ExpMaxAfter;
        character.RebuildLevelStats(GetBattleBalance());
        if (ControllerBattle != null)
            ControllerBattle.ApplyAllyFusion(character);
        if (forecast.Levels > 0)
            RefreshMessages();
        LatchQuests();
        if (ControllerBattle != null)
            ControllerBattle.RefreshQuestBoard();
        SaveGame();
        return true;
    }

    void NoteExpOrbUses(int count)
    {
        if (count < 1)
            return;
        Quests.HasExpOrbUses = true;
        ulong add = (ulong)count;
        if (Quests.ExpOrbUses > ulong.MaxValue - add)
            Quests.ExpOrbUses = ulong.MaxValue;
        else
            Quests.ExpOrbUses += add;
    }

    bool CanSpendExpOrb(CharacterClass character, int itemId, int count)
    {
        if (character == null || !ItemIds.IsExpOrb(itemId))
            return false;
        if (count != 1 && count != 10 && count != 100 && count != 1000)
            return false;
        if (character.Size != itemId || character.OwnedNumCur < 1)
            return false;
        return GetItemCount(itemId) >= count;
    }

    // レベル上限で入りきらない分は、消費しない。1個でも経験値が増える玉だけ数える。
    int UsefulOrbCount(CharacterClass character, int itemId, int count)
    {
        long each = ItemIds.ExpPerOrb(itemId);
        if (character == null || each < 1 || count < 1)
            return 0;
        BattleBalanceConfig config = GetBattleBalance();
        if (config == null)
            config = BattleBalanceConfig.CreateDefault();
        long level = character.Level < 1 ? 1 : (long)character.Level;
        long exp = character.Exp < 0 ? 0 : (long)character.Exp;
        long basis = character.LevelExpBase();
        int size = character.Size;
        bool easy = character.EasyLevelExp();
        long expMax = character.ExpMax > (ulong)long.MaxValue ? long.MaxValue : (long)character.ExpMax;
        if (expMax < 1)
            expMax = config.ExpToNext(level, basis, size, easy);
        int used = 0;
        for (int i = 0; i < count; i++)
        {
            long beforeLevel = level;
            long beforeExp = exp;
            long pending = each;
            for (int safety = 0; safety < 400; safety++)
            {
                int got = BattleExperience.Add(ref level, ref exp, ref expMax, pending, config, basis, size, easy);
                pending = 0;
                if (level >= config.MaxLevel || exp < expMax || got == 0)
                    break;
            }
            if (level == beforeLevel && exp == beforeExp)
                break;
            used++;
        }
        return used;
    }

    ExpOrbForecast ForecastExp(CharacterClass character, long gain)
    {
        ExpOrbForecast forecast = new ExpOrbForecast();
        BattleBalanceConfig config = GetBattleBalance();
        if (config == null)
            config = BattleBalanceConfig.CreateDefault();
        forecast.Name = character.Name;
        forecast.LevelBefore = (long)character.Level;
        if (forecast.LevelBefore < 1)
            forecast.LevelBefore = 1;
        forecast.ExpBefore = (long)character.Exp;
        forecast.ExpMaxBefore = (long)character.ExpMax;
        bool easy = character.EasyLevelExp();
        if (forecast.ExpMaxBefore < 1)
            forecast.ExpMaxBefore = config.ExpToNext(forecast.LevelBefore, character.LevelExpBase(), character.Size, easy);
        forecast.HpBefore = (long)character.Stats[0].HPMax;
        forecast.AtkBefore = (long)character.Stats[0].ATK;
        forecast.DefBefore = (long)character.Stats[0].DEF;
        forecast.SpdBefore = character.Stats[0].SPD;

        ulong keepLevel = character.Level;
        ulong keepExp = character.Exp;
        ulong keepExpMax = character.ExpMax;
        long level = forecast.LevelBefore;
        long exp = forecast.ExpBefore < 0 ? 0 : forecast.ExpBefore;
        long expMax = forecast.ExpMaxBefore;
        long opaque = character.LevelExpBase();
        int size = character.Size;
        long pending = gain < 0 ? 0 : gain;
        try
        {
            for (int safety = 0; safety < 400; safety++)
            {
                int got = BattleExperience.Add(ref level, ref exp, ref expMax, pending, config, opaque, size, easy);
                pending = 0;
                character.Level = (ulong)level;
                character.Exp = (ulong)exp;
                character.RebuildLevelStats(config);
                level = (long)character.Level;
                exp = (long)character.Exp;
                expMax = (long)character.ExpMax;
                if (level >= config.MaxLevel || exp < expMax || got == 0)
                    break;
            }
            forecast.LevelAfter = level;
            forecast.ExpAfter = exp;
            forecast.ExpMaxAfter = expMax;
            long risen = level - forecast.LevelBefore;
            if (risen < 0)
                risen = 0;
            if (risen > int.MaxValue)
                risen = int.MaxValue;
            forecast.Levels = (int)risen;
            forecast.HpAfter = (long)character.Stats[0].HPMax;
            forecast.AtkAfter = (long)character.Stats[0].ATK;
            forecast.DefAfter = (long)character.Stats[0].DEF;
            forecast.SpdAfter = character.Stats[0].SPD;
        }
        finally
        {
            character.Level = keepLevel;
            character.Exp = keepExp;
            character.ExpMax = keepExpMax;
            character.RebuildLevelStats(config);
            character.Level = keepLevel;
            character.Exp = keepExp;
            character.ExpMax = keepExpMax;
        }
        return forecast;
    }

    // レベル上限に達していて、経験値もそれ以上入らないとき false。
    public bool CanGainBattleExp(BattleUnit unit, BattleBalanceConfig config)
    {
        if (unit == null || !unit.IsAlly)
            return false;
        CharacterClass character = GetCharacter(unit.CharacterId);
        if (character == null || character.ID != unit.CharacterId)
            return false;
        if (config == null)
            config = GetBattleBalance();
        if (config == null)
            return true;
        long level = (long)character.Level;
        if (level < 1)
            level = 1;
        if (level < config.MaxLevel)
            return true;
        long expMax = (long)character.ExpMax;
        if (expMax < 1)
            expMax = config.ExpToNext(level, character.LevelExpBase(), character.Size, character.EasyLevelExp());
        if (expMax < 1)
            expMax = 1;
        long room = expMax - 1;
        if (room < 0)
            room = 0;
        long exp = (long)character.Exp;
        if (exp < 0)
            exp = 0;
        return exp < room;
    }

    public int GrantBattleExp(BattleUnit unit, long gain, BattleBalanceConfig config)
    {
        if (unit == null || !unit.IsAlly || config == null)
            return 0;
        CharacterClass character = GetCharacter(unit.CharacterId);
        if (character == null || character.ID != unit.CharacterId)
            return 0;

        long level = (long)character.Level;
        long exp = (long)character.Exp;
        long expMax = (long)character.ExpMax;
        long previousHpMax = unit.HpMax;
        int levels = BattleExperience.Add(ref level, ref exp, ref expMax, gain, config, character.LevelExpBase(), character.Size, character.EasyLevelExp());

        if (level < 1)
            level = 1;
        if (exp < 0)
            exp = 0;
        if (expMax < 0)
            expMax = 0;
        character.Level = (ulong)level;
        character.Exp = (ulong)exp;
        character.ExpMax = (ulong)expMax;
        unit.Level = (int)level;
        if (levels > 0)
        {
            character.RebuildLevelStats(config);
            unit.RawHpMax = (long)character.Stats[0].HPMax;
            unit.RawAtk = (long)character.Stats[0].ATK;
            unit.RawDef = (long)character.Stats[0].DEF;
            if (unit.RawHpMax < 1)
                unit.RawHpMax = 1;
            ApplyPersonStats(unit);
            long delta = unit.HpMax - previousHpMax;
            if (delta > 0)
                unit.Hp += delta;
            if (unit.Hp > unit.HpMax)
                unit.Hp = unit.HpMax;
            if (unit.HpMax < 1)
                unit.HpMax = 1;
            unit.Spd = CharacterClass.ClampSpd(character.Stats[0].SPD);
        }
        if (levels > 0)
            RefreshMessages();
        return levels;
    }

    public string RecruitFromBattle(uint characterId, List<BattleUnit> units)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId)
            return null;

        int lives = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
        bool alreadyOwned = lives > 0;
        if (units != null)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlly && units[i].CharacterId == characterId)
                {
                    lives = units[i].Lives;
                    alreadyOwned = true;
                    break;
                }
            }
        }

        if (lives < BattleBalance.MaxLives)
            lives++;
        int ownedBeforeRecruit = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
        bool firstCompanion = character.OwnedNumMax == 0;
        double rateBefore = character.NextLifeMultiplier(PersonBalance);
        character.SetOwnedCur(lives, BattleBalance.MaxLives);
        if (firstCompanion)
        {
            character.CatalogNew = true;
            RefreshCatalogBadge();
        }
        if (units != null)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlly && units[i].CharacterId == characterId)
                    units[i].Lives = (int)character.OwnedNumCur;
            }
        }
        int ownedAfterRecruit = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
        if (ownedAfterRecruit != ownedBeforeRecruit)
            ShowCharacterOwnedNum();
        NoteOwnedMultiplier(character, rateBefore);
        RefreshMessages();
        if (!alreadyOwned)
            return character.Name + " が仲間になった";
        return character.Name + " の所持が1増えた";
    }

    public void SyncAllyLivesFromBattle(List<BattleUnit> units)
    {
        if (units == null)
            return;
        bool ownedChanged = false;
        for (int i = 0; i < units.Count; i++)
        {
            BattleUnit unit = units[i];
            if (!unit.IsAlly)
                continue;
            CharacterClass character = GetCharacter(unit.CharacterId);
            if (character == null || character.ID != unit.CharacterId)
                continue;
            int lives = unit.Lives;
            if (lives < 0)
                lives = 0;
            if (lives > BattleBalance.MaxLives)
                lives = BattleBalance.MaxLives;
            int ownedBefore = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
            bool living = unit.IsLiving();
            character.SetOwnedCur(lives, BattleBalance.MaxLives);
            unit.Lives = (int)character.OwnedNumCur;
            if ((int)character.OwnedNumCur != ownedBefore)
            {
                ownedChanged = true;
                ApplyPersonStats(unit);
                if (living && unit.Lives < ownedBefore)
                    unit.Hp = unit.HpMax;
                else if (unit.Hp > unit.HpMax)
                    unit.Hp = unit.HpMax;
            }
        }
        int hospitalReturns = Hospital != null
            ? Hospital.CatchUp(HospitalState.NowUnixMs(), TryReturnHospitalSpirit)
            : 0;
        if (ownedChanged || hospitalReturns > 0)
            ShowCharacterOwnedNum();
    }

    public HospitalState GetHospital()
    {
        return Hospital;
    }

    public bool IsHospitalNurse(uint characterId)
    {
        return characterId != 0 && Hospital != null && Hospital.IsNurse(characterId);
    }

    public bool IsHospitalPerson(uint personId)
    {
        return personId != 0 && Hospital != null && Hospital.IsPersonNurse(personId);
    }

    public int HospitalNurseCard(uint characterId)
    {
        return Hospital == null ? 0 : Hospital.NurseCard(characterId);
    }

    public int HospitalPersonCard(uint personId)
    {
        return Hospital == null ? 0 : Hospital.PersonCard(personId);
    }

    public int HospitalExperience(bool person, uint id)
    {
        return Hospital == null ? 0 : Hospital.Experience(person, id);
    }

    public static bool IsHospitalNurseButton(Button button)
    {
        return button != null && button.name.Contains("ButtonHospitalNurseCard");
    }

    public static int HospitalNurseCardIndex(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Length < 2 || !name.Contains("ButtonHospitalNurseCard"))
            return 0;
        int card;
        if (!int.TryParse(name.Substring(name.Length - 2), out card))
            return 0;
        return card;
    }

    public void AdmitHospitalSpirit(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId || Hospital == null)
            return;
        int size = character.Size;
        if (size < 1)
            size = 1;
        int area = size * size;
        int transparent = character.APixels > (uint)area ? area : (int)character.APixels;
        int opaque = area - transparent;
        if (opaque < 0)
            opaque = 0;
        Hospital.Admit(characterId, opaque, size, HospitalState.NowUnixMs(), null);
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
    }

    public bool CareHospitalBed(int bed)
    {
        if (Hospital == null || bed < 1)
            return false;
        HospitalStep step = Hospital.CareBed(bed, HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        if (step.Returned > 0)
            ShowCharacterOwnedNum();
        return step.Returned > 0;
    }

    public bool HasRestingHospitalPatients()
    {
        return Hospital != null && (Hospital.BedPatientCount > 0 || Hospital.WaitingCount > 0);
    }

    public void WatchAdToRecoverHospital()
    {
        if (_adBusy || _hospitalAdPending || Hospital == null || !HasRestingHospitalPatients())
            return;
        if (!Hospital.HasRecoverAdCharge(HospitalState.NowUnixMs()))
            return;
        if (AdWatchConfirm)
        {
            ShowConfirm(AdConfirmMessage("広告が流れますよろしいですか？"), PlayHospitalRecoverAd, true);
            return;
        }
        PlayHospitalRecoverAd();
    }

    ulong[] _hospitalAdPatients;
    bool _hospitalAdPending;

    void PlayHospitalRecoverAd()
    {
        if (_adBusy || _hospitalAdPending || Hospital == null)
            return;
        if (!Hospital.HasRecoverAdCharge(HospitalState.NowUnixMs()))
            return;
        _hospitalAdPatients = Hospital.CopyAdRecoverIds();
        if (_hospitalAdPatients == null || _hospitalAdPatients.Length == 0)
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        _hospitalAdPending = true;
        if (!AdService.TryShowRewarded(FinishHospitalRecoverAd, FailHospitalRecoverAd))
        {
            _adBusy = false;
            _hospitalAdPending = false;
            _hospitalAdPatients = null;
        }
#else
        _hospitalAdPatients = null;
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    void FinishHospitalRecoverAd()
    {
        if (!_hospitalAdPending)
            return;
        _hospitalAdPending = false;
        _adBusy = false;
        ulong[] ids = _hospitalAdPatients;
        _hospitalAdPatients = null;
        long nowMs = HospitalState.NowUnixMs();
        if (Hospital == null || !Hospital.TrySpendRecoverAd(nowMs))
        {
            if (ControllerHospital != null)
                ControllerHospital.RefreshIfVisible();
            return;
        }
        Idle.NoteAdSuccess();
        GrantAdWatchBonus();
        if (ids != null && ids.Length > 0)
        {
            int returned = Hospital.InstantRecover(ids, nowMs, TryReturnHospitalSpirit);
            if (returned > 0)
                ShowCharacterOwnedNum();
        }
        SaveGame();
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
    }

    void FailHospitalRecoverAd()
    {
        _hospitalAdPending = false;
        _adBusy = false;
        _hospitalAdPatients = null;
    }

    public void ReleaseHospitalNurse(uint characterId)
    {
        if (Hospital == null || characterId == 0 || !IsHospitalNurse(characterId))
            return;
        TryAssignHospitalNurse(Hospital.NurseCard(characterId), 0);
    }

    public void ReleaseHospitalPerson(uint personId)
    {
        if (Hospital == null || personId == 0 || !IsHospitalPerson(personId))
            return;
        TryAssignHospitalNurse(Hospital.PersonCard(personId), 0);
    }

    public bool TryAssignHospitalNurse(int card, uint characterId)
    {
        if (Hospital == null)
            return false;
        int nurseSize = 0;
        if (characterId != 0)
        {
            if (Hospital.IsNurse(characterId) && Hospital.NurseCard(characterId) != card)
                return false;
            int unlockedCards = (Hospital.UnlockedBeds + 1) / 2;
            if (card < 1 || card > unlockedCards)
                return false;
            CharacterClass character = GetCharacter(characterId);
            if (character == null || character.ID != characterId || character.OwnedNumCur < 1)
                return false;
            if (character.Whereabouts == Place.Battle)
                return false;
            ReleaseCharacterFromProduction(characterId);
            if (character.Whereabouts == Place.CreateR
                || character.Whereabouts == Place.CreateG
                || character.Whereabouts == Place.CreateB
                || character.Whereabouts == Place.CreatePixel
                || character.Whereabouts == Place.CreateCharacter)
                character.Whereabouts = Place.None;
            nurseSize = character.Size;
            RefreshProductionAssignmentViews();
        }
        int returned = Hospital.AssignNurse(card, characterId, nurseSize, HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        if (returned < 0)
            return false;
        if (returned > 0)
            ShowCharacterOwnedNum();
        SaveGame();
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
        return true;
    }

    public bool TryAssignHospitalPerson(int card, uint personId)
    {
        if (Hospital == null || personId == 0 || GetPerson((int)personId) == null)
            return false;
        if (IsPersonSortieing((int)personId))
            return false;
        if (IsHospitalPerson(personId) && Hospital.PersonCard(personId) != card)
            return false;
        ClearPersonFromProduction(personId);
        ClearPersonFromBattleParties(personId);
        int returned = Hospital.AssignPerson(card, personId, HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        if (returned < 0)
            return false;
        if (returned > 0)
            ShowCharacterOwnedNum();
        RefreshProductionAssignmentViews();
        SaveGame();
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
        return true;
    }

    void ClearPersonFromBattleParties(uint personId)
    {
        if (personId == 0 || BattlePartyPersonIds == null)
            return;
        for (int set = 1; set <= Constants.BATTLE_PARTY_SET_NUM; set++)
        {
            for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
            {
                if (BattlePartyPersonIds[set, slot] == personId)
                    BattlePartyPersonIds[set, slot] = 0;
            }
        }
        if (ControllerBattleParty != null)
            ControllerBattleParty.Refresh();
    }

    public bool TryGrantHospitalBed(string sourceId)
    {
        if (Hospital == null)
            return false;
        bool granted = Hospital.TryGrantBed(sourceId, HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        if (!granted)
            return false;
        ShowCharacterOwnedNum();
        SaveGame();
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
        return true;
    }

    int HospitalNurseSize(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId)
            return 0;
        return character.Size;
    }

    bool TryReturnHospitalSpirit(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || character.ID != characterId)
            return _autosaveReady;
        int cap = BattleBalance != null ? BattleBalance.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        int before = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
        character.GainOwnedTier(OwnedTier.Half, 1, cap);
        int after = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
        if (after <= before)
            return false;
        if (ControllerBattle != null)
            ControllerBattle.NoteHospitalReturn(characterId);
        return true;
    }

    void AdvanceHospital(bool forceSave)
    {
        if (!_autosaveReady || _hospitalBusy || _saving || Hospital == null)
            return;
        _hospitalBusy = true;
        int returned = 0;
        try
        {
            returned = Hospital.CatchUp(HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        }
        finally
        {
            _hospitalBusy = false;
        }
        if (returned > 0)
            ShowCharacterOwnedNum();
        if (ControllerHospital != null)
            ControllerHospital.RefreshIfVisible();
        if (returned > 0 || forceSave)
            SaveGame();
    }

    void CatchHospitalForSave()
    {
        if (!_autosaveReady || _hospitalBusy || Hospital == null)
            return;
        _hospitalBusy = true;
        int returned = 0;
        try
        {
            returned = Hospital.CatchUp(HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
        }
        finally
        {
            _hospitalBusy = false;
        }
        if (returned > 0)
            ShowCharacterOwnedNum();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Idle.MarkBackground(HospitalState.NowUnixMs());
            FlushSaveOnLeave("Background");
        }
        else
        {
            AdvanceHospital(false);
            CatchUpBond();
            if (_idleBoard != null)
                _idleBoard.OfferSavedOffline();
        }
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            Idle.MarkBackground(HospitalState.NowUnixMs());
            FlushSaveOnLeave("FocusLoss");
        }
        else
        {
            AdvanceHospital(false);
            CatchUpBond();
            if (_idleBoard != null)
                _idleBoard.OfferSavedOffline();
        }
    }

    void OnApplicationQuit()
    {
        Idle.MarkBackground(HospitalState.NowUnixMs());
        FlushSaveOnLeave("Quit");
    }

    // 再生停止・フォーカス喪失でも強化が残るように、病院更新の成否に頼らず必ず保存する。
    void FlushSaveOnLeave(string measureReason = null)
    {
        if (!_autosaveReady || SaveBlocked)
            return;
        if (!_hospitalBusy && Hospital != null)
        {
            _hospitalBusy = true;
            try
            {
                Hospital.CatchUp(HospitalState.NowUnixMs(), TryReturnHospitalSpirit);
            }
            finally
            {
                _hospitalBusy = false;
            }
        }
        _saving = false;
        _saveAgain = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        _saveMeasureReason = measureReason;
#endif
        SaveGame();
    }

    void FinishIdleLoad()
    {
        Idle.SeedPurchases(
            Slots.IapPlus1, Slots.IapPlus3, Slots.IapPlus5, Slots.IapPlus10,
            Shop.IapSpeed16, Shop.IapPixelPlus1, Shop.IapCharacterPlus1,
            Shop.IapImportPlus1, Shop.IapBundlePlus1, Shop.IapBundlePlus3, Shop.IapHospitalPlus2); // 枠商品は購入回数を足す
        Idle.SeedOrbs(ItemCounts);
        if (Idle.LastInputUnixMs <= 0)
            Idle.LastInputUnixMs = HospitalState.NowUnixMs();
        if (_idleBoard == null)
        {
            _idleBoard = gameObject.AddComponent<IdleRewardBoard>();
            _idleBoard.Initialize(this);
        }
        _idleBoard.OfferSavedOffline();
    }

    public long ScaleIdle(long amount, int bank)
    {
        return Idle.Scale(amount, bank);
    }

    public void GrantIdleWatchReward()
    {
        Idle.NoteAdSuccess();
        Idle.Limited = false;
        Idle.LastInputUnixMs = HospitalState.NowUnixMs();
        // 画面オン放置の広告報酬は、取得済みの全サイズの経験値玉を各10個。
        List<int> orbs = Idle.SeenOrbSizes();
        for (int i = 0; i < orbs.Count; i++)
            AddBattleItem(orbs[i], 10);
        GrantAdWatchBonus();
        SaveGame();
    }

    public const string AdWatchBonusNote = "広告視聴完了のたびに\n全ピクセルを100個\nRGBをそれぞれ100タップ分\nもらえます";

    // 広告を最後まで見たとき。全ピクセル100個と、RGBを今の1タップの100回分。上限で止まるのはタップと同じ。
    public void GrantAdWatchBonus()
    {
        GainRgb(ref CurR, MaxR, TapBundle(EffectiveRgbTap(IncreaseValueR), 100), 0);
        GainRgb(ref CurG, MaxG, TapBundle(EffectiveRgbTap(IncreaseValueG), 100), 1);
        GainRgb(ref CurB, MaxB, TapBundle(EffectiveRgbTap(IncreaseValueB), 100), 2);
        GrantGradationPixels(100);
        UpdateRGBProductionScene();
    }

    static string AdConfirmMessage(string lead)
    {
        return lead;
    }

    static ulong TapBundle(ulong perTap, int taps)
    {
        if (perTap == 0 || taps <= 0)
            return 0;
        ulong count = (ulong)taps;
        if (perTap > ulong.MaxValue / count)
            return ulong.MaxValue;
        return perTap * count;
    }

    public IdlePayout BuildOfflinePayout(int cycles, int multiplier)
    {
        return IdleRewardState.BuildPayout(cycles, multiplier, Idle.SeenOrbs,
            ToPayoutAmount(EffectiveRgbTap(IncreaseValueR)),
            ToPayoutAmount(EffectiveRgbTap(IncreaseValueG)),
            ToPayoutAmount(EffectiveRgbTap(IncreaseValueB)));
    }

    static long ToPayoutAmount(ulong value)
    {
        if (value > (ulong)long.MaxValue)
            return long.MaxValue;
        return (long)value;
    }

    public void GrantOfflineReward(IdlePayout payout)
    {
        if (payout.OrbSizes != null && payout.OrbEach > 0)
        {
            for (int i = 0; i < payout.OrbSizes.Count; i++)
                AddBattleItem(payout.OrbSizes[i], payout.OrbEach);
        }
        if (payout.Red > 0)
            GainRgb(ref CurR, MaxR, (ulong)payout.Red, 0);
        if (payout.Green > 0)
            GainRgb(ref CurG, MaxG, (ulong)payout.Green, 1);
        if (payout.Blue > 0)
            GainRgb(ref CurB, MaxB, (ulong)payout.Blue, 2);
        if (payout.AllPixels > 0)
            GrantGradationPixels((ulong)payout.AllPixels);
        UpdateRGBProductionScene();
    }

    public void GrantGradationPixels(ulong amount)
    {
        if (_pixels == null || amount == 0 || GameConfig.GRADATION_LEVELS <= 0)
            return;
        if (amount > (ulong)long.MaxValue)
            amount = (ulong)long.MaxValue;
        int[] colors = GradationColors();
        for (int r = 0; r < colors.Length; r++)
        {
            for (int g = 0; g < colors.Length; g++)
            {
                for (int b = 0; b < colors.Length; b++)
                    AddBattlePixels(colors[r], colors[g], colors[b], (long)amount);
            }
        }
        if (CharactersIDProductionPixel != null)
        {
            for (int i = 1; i < CharactersIDProductionPixel.Length; i++)
                UpdateSliderPixelProduction(i);
        }
        RefreshPixelListCounts();
    }

    // 所持が1以上のキャラだけ出撃扱いにして、生産から外す。所持0はバトルに出ないので担当のまま。
    // 看病担当も出撃しない。
    void PlaceSortieCharacters(int setIndex)
    {
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return;
        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                uint characterId = BattlePartyCharacterIds[setIndex, x, y];
                if (characterId == 0)
                    continue;
                CharacterClass battleCharacter = CharacterOf(characterId);
                if (battleCharacter != null && (battleCharacter.OwnedNumCur < 1 || IsHospitalNurse(characterId)))
                    continue;
                ReleaseCharacterFromProduction(characterId);
                if (battleCharacter != null)
                    battleCharacter.Whereabouts = Place.Battle;
            }
        }
    }

    void ReleaseCharacterFromProduction(uint characterId)
    {
        for (int i = 1; i <= Constants.CHARACTERS_HELP_PRODUCTION_NUM; i++)
        {
            if (CharactersIDHelpProductionR[i] == characterId)
                CharactersIDHelpProductionR[i] = 0;
            if (CharactersIDHelpProductionG[i] == characterId)
                CharactersIDHelpProductionG[i] = 0;
            if (CharactersIDHelpProductionB[i] == characterId)
                CharactersIDHelpProductionB[i] = 0;
        }

        for (int i = 1; i <= Slots.PixelSlots; i++)
        {
            if (CharactersIDProductionPixel[i] == characterId)
                CharactersIDProductionPixel[i] = 0;
        }

        for (int i = 1; i <= Slots.CharacterSlots; i++)
        {
            if (CharactersIDProductionCharacter[i] == characterId)
                CharactersIDProductionCharacter[i] = 0;
        }
    }

    void RefreshProductionAssignmentViews()
    {
        EnsureProductionSlotRows();
        UpdateRGBProductionHelpCharacter();
        ClearEmptyHelpProductionButton("ButtonRProductionHelpCharacter", CharactersIDHelpProductionR, PersonIdHelpProductionR, new Color(50 / 255f, 0.0f, 0.0f, 1.0f));
        ClearEmptyHelpProductionButton("ButtonGProductionHelpCharacter", CharactersIDHelpProductionG, PersonIdHelpProductionG, new Color(0.0f, 50 / 255f, 0.0f, 1.0f));
        ClearEmptyHelpProductionButton("ButtonBProductionHelpCharacter", CharactersIDHelpProductionB, PersonIdHelpProductionB, new Color(0.0f, 0.0f, 50 / 255f, 1.0f));
        for (int i = 1; i <= Slots.PixelSlots; i++)
            UpdateCharacterPixelProduction(i);

        for (int i = 1; i <= Slots.CharacterSlots; i++)
            UpdateProductionCharacterButton("ButtonCharacterProductionCharacter" + i.ToString("00"), CharactersIDProductionCharacter[i], PersonIdProductionCharacter[i]);
    }

    void ClearEmptyHelpProductionButton(string buttonPrefix, uint[] characterIds, uint[] personIds, Color emptyColor)
    {
        for (int i = 1; i <= Constants.CHARACTERS_HELP_PRODUCTION_NUM; i++)
        {
            if (characterIds[i] != 0)
                continue;
            if (personIds != null && i < personIds.Length && personIds[i] != 0)
                continue;
            int slot = i;
            ForEachNamedButton(buttonPrefix + slot.ToString(), button =>
            {
                button.image.sprite = null;
                button.image.color = emptyColor;
                HidePersonPortrait(button);
                Text label = button.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = "+";
                SyncPersonSkillBar(button);
            });
        }
    }

    ////////////////////////////////////
    //Model?

    // ここに書いたキャラだけ、元画像が新しいときにコピーと減色を作り直す。
    // それ以外は StreamingAssets を書き換えても、一度コピーした画像と減色が残る。
    static readonly string[] KuronekoSeriesFiles =
    {
        "RBlackCat8.png",
        "GBlackCat8.png",
        "BBlackCat8.png",
        "GrayCat8.png",
        "WhiteCat8.png",
    };
    static readonly string[] RecoloredFiles =
    {
        "グレイズ_64.png",
        "ズンラゲ_64.png",
        "ミケ_32.png",
        "ベリー_32.png",
        "ベリル_64.png",
        "コウモリ_32.png",
        "カラス_32.png",
        "シャチ_32.png",
        "オオカミ_64.png",
        "ブラックドラゴン_128.png",
    };

    static bool IsKuronekoSeries(string fileName)
    {
        return ListedFile(KuronekoSeriesFiles, fileName);
    }

    static bool RefreshesWhenSourceChanges(string fileName)
    {
        return IsKuronekoSeries(fileName) || ListedFile(RecoloredFiles, fileName);
    }

    static bool ListedFile(string[] names, string fileName)
    {
        if (names == null)
            return false;
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i] == fileName)
                return true;
        }
        return false;
    }

    static void DeleteNormalizedCharacterImage(string fileName)
    {
        string normalized = Application.persistentDataPath + "/Character/Nomalization/Nomalization_" + fileName;
        if (File.Exists(normalized))
            File.Delete(normalized);
    }

    static bool SameFileBytes(string path, byte[] data)
    {
        if (data == null || !File.Exists(path))
            return false;
        byte[] current;
        try
        {
            current = File.ReadAllBytes(path);
        }
        catch (Exception)
        {
            return false;
        }
        if (current.Length != data.Length)
            return false;
        for (int i = 0; i < data.Length; i++)
        {
            if (current[i] != data[i])
                return false;
        }
        return true;
    }

    // 未コピー、または差し替え対象で元画像の方が新しいときだけ上書きする。減色を消すと、次の生成で色とステータスを作り直す。
    static bool ShouldCopyCharacterImage(string sourcePath, string fileName)
    {
        string dest = Application.persistentDataPath + "/Character/" + fileName;
        if (!File.Exists(dest))
            return true;
        if (!RefreshesWhenSourceChanges(fileName))
            return false;
        try
        {
            return File.GetLastWriteTimeUtc(sourcePath) > File.GetLastWriteTimeUtc(dest);
        }
        catch (Exception)
        {
            return false;
        }
    }

    static void CopyCharacterImage(string sourcePath, string fileName)
    {
        string dest = Application.persistentDataPath + "/Character/" + fileName;
        File.Copy(sourcePath, dest, true);
        if (RefreshesWhenSourceChanges(fileName))
            DeleteNormalizedCharacterImage(fileName);
        Debug.Log("コピー " + sourcePath + "->" + dest);
    }

    IEnumerator MakeFile()
    {
        Debug.Log("==================== [LOG 2] MakeFile 始まったよ！ ====================");
        Debug.Log("MakeFile Begin");

        // キャラクターフォルダ、正規化キャラクターフォルダの生成
        if (!(Directory.Exists(Application.persistentDataPath + "/Character")))
        {
            Directory.CreateDirectory(Application.persistentDataPath + "/Character");
        }
        if (!(Directory.Exists(Application.persistentDataPath + "/Character/Nomalization")))
        {
            Directory.CreateDirectory(Application.persistentDataPath + "/Character/Nomalization");
        }

#if UNITY_EDITOR
        Debug.Log("UNITY_EDITOR");
        string[] files = System.IO.Directory.GetFiles(Application.streamingAssetsPath + "/Character", "*.png", System.IO.SearchOption.AllDirectories);

        foreach (string file in files)
        {
            string fileName = Path.GetFileName(file);
            if (ShouldCopyCharacterImage(file, fileName))
                CopyCharacterImage(file, fileName);
            if (Time.realtimeSinceStartup >= _nextStartScreenPaint)
                yield return PaceStartScreen();
        }
        PersonPortraits.CopyFromFolder(Application.streamingAssetsPath + "/human");
        ItemImages.CopyFromFolder(Application.streamingAssetsPath + "/item");
        StoryImages.CopyFromFolder(Application.streamingAssetsPath + "/story");
        StillImages.CopyFromFolder(StillKind.Title, Application.streamingAssetsPath + "/TitleStill");
        StillImages.CopyFromFolder(StillKind.Story, Application.streamingAssetsPath + "/story");
        StillImages.CopyFromFolder(StillKind.Other, Application.streamingAssetsPath + "/still");
        StillImages.ClearFrameCache();
        CopySceneIconsFolder(Application.streamingAssetsPath + "/icon");

#elif UNITY_IPHONE
    Debug.Log("UNITY_IPHONE");
    string[] files = System.IO.Directory.GetFiles(Application.dataPath + "/Raw" + "/Character", "*.png", System.IO.SearchOption.AllDirectories);

    foreach (string file in files)
    {
        string fileName = Path.GetFileName(file);
        if (ShouldCopyCharacterImage(file, fileName))
            CopyCharacterImage(file, fileName);
        if (Time.realtimeSinceStartup >= _nextStartScreenPaint)
            yield return PaceStartScreen();
    }
    PersonPortraits.CopyFromFolder(Application.dataPath + "/Raw" + "/human");
    ItemImages.CopyFromFolder(Application.dataPath + "/Raw" + "/item");
    StoryImages.CopyFromFolder(Application.dataPath + "/Raw" + "/story");
    StillImages.CopyFromFolder(StillKind.Title, Application.dataPath + "/Raw" + "/TitleStill");
    StillImages.CopyFromFolder(StillKind.Story, Application.dataPath + "/Raw" + "/story");
    StillImages.CopyFromFolder(StillKind.Other, Application.dataPath + "/Raw" + "/still");
    StillImages.ClearFrameCache();
    CopySceneIconsFolder(Application.dataPath + "/Raw" + "/icon");

#elif UNITY_ANDROID
    Debug.Log("UNITY_ANDROID");

    CharacterDefinition[] roster = CharacterRoster.All;
    for (int rosterIndex = 0; rosterIndex < roster.Length; rosterIndex++)
    {
        string curCharacterName = roster[rosterIndex].FileName;
        string toPath = Application.persistentDataPath + "/Character/" + curCharacterName;

        // すでにファイルが存在すればスキップ（毎回コピーする無駄を省く）。差し替え対象は中身が変わっていたら入れ替える。
        bool refreshImage = RefreshesWhenSourceChanges(curCharacterName);
        if (File.Exists(toPath) && !refreshImage) continue;

        string path = Application.streamingAssetsPath + "/Character/" + curCharacterName;

        // 古い「WWW」と「while」を使わず、新しい UnityWebRequest と yield return で安全に待つ
        using (UnityWebRequest www = UnityWebRequest.Get(path))
        {
            yield return www.SendWebRequest(); // 読み込み完了までフリーズせずに待つ

            if (www.result == UnityWebRequest.Result.Success)
            {
                byte[] data = www.downloadHandler.data;
                if (refreshImage && SameFileBytes(toPath, data))
                    continue;
                File.WriteAllBytes(toPath, data);
                if (refreshImage)
                    DeleteNormalizedCharacterImage(curCharacterName);
                Debug.Log("コピー成功: " + curCharacterName);
            }
            else
            {
                Debug.LogError("コピー失敗: " + curCharacterName + " エラー: " + www.error);
            }
        }
    }
    yield return CopyHumanAndroid();
    yield return CopyItemAndroid();
    yield return CopyStoryAndroid();
    yield return CopyStillKindAndroid(StillKind.Title);
    yield return CopyStillKindAndroid(StillKind.Other);
    StillImages.ClearFrameCache();
    yield return CopySceneIconsAndroid();
#endif

        Debug.Log("MakeFile End");
        yield break; // ←★これを追加！（「ここでコルーチン終了」という意味です）
    }

    IEnumerator CopyHumanAndroid()
    {
        string destDir = Application.persistentDataPath + "/human";
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);

        for (int id = 1; id <= PersonIds.Count; id++)
        {
            string fileName = PersonPortraits.FileName(id);
            if (string.IsNullOrEmpty(fileName))
                continue;

            string path = Application.streamingAssetsPath + "/human/" + fileName;
            using (UnityWebRequest www = UnityWebRequest.Get(path))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.Success)
                    File.WriteAllBytes(Path.Combine(destDir, fileName), www.downloadHandler.data);
                else
                    Debug.LogError("人の画像コピー失敗: " + fileName + " エラー: " + www.error);
            }
        }
    }

    IEnumerator CopyItemAndroid()
    {
        string destDir = Application.persistentDataPath + "/item";
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        string[] fileNames = ItemImages.FileNames();
        for (int i = 0; i < fileNames.Length; i++)
        {
            string fileName = fileNames[i];
            string path = Application.streamingAssetsPath + "/item/" + fileName;
            using (UnityWebRequest www = UnityWebRequest.Get(path))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.Success)
                    File.WriteAllBytes(Path.Combine(destDir, fileName), www.downloadHandler.data);
                else
                    Debug.LogError("アイテム画像のコピーに失敗しました。 " + fileName + " " + www.error);
            }
        }
    }

    IEnumerator CopyStoryAndroid()
    {
        yield return CopyStillKindAndroid(StillKind.Story);
        string destDir = Application.persistentDataPath + "/story";
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        string[] fileNames = StoryImages.FileNames();
        for (int i = 0; i < fileNames.Length; i++)
        {
            string fileName = fileNames[i];
            if (string.IsNullOrEmpty(fileName) || File.Exists(Path.Combine(destDir, fileName)))
                continue;
            string path = Application.streamingAssetsPath + "/story/" + fileName;
            using (UnityWebRequest www = UnityWebRequest.Get(path))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityWebRequest.Result.Success)
                    File.WriteAllBytes(Path.Combine(destDir, fileName), www.downloadHandler.data);
            }
        }
    }

    IEnumerator CopyStillKindAndroid(StillKind kind)
    {
        string folder = StillImages.StreamingFolder(kind);
        string destDir = Application.persistentDataPath + "/" + StillImages.PersistFolder(kind);
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);
        StillDef[] all = StillCatalog.All;
        if (all == null)
            yield break;
        for (int i = 0; i < all.Length; i++)
        {
            StillDef def = all[i];
            if (def == null || def.Kind != kind || string.IsNullOrEmpty(def.Name))
                continue;
            bool copiedSingle = false;
            yield return CopyStillFileAndroid(folder, destDir, def.Name + ".png", value => copiedSingle = value);
            if (copiedSingle)
                continue;
            for (int frame = 1; frame <= 24; frame++)
            {
                bool copied = false;
                yield return CopyStillFileAndroid(folder, destDir, def.Name + frame.ToString() + ".png", value => copied = value);
                if (!copied)
                    break;
            }
        }
    }

    IEnumerator CopyStillFileAndroid(string folder, string destDir, string fileName, System.Action<bool> done)
    {
        string path = Application.streamingAssetsPath + "/" + folder + "/" + fileName;
        using (UnityWebRequest www = UnityWebRequest.Get(path))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                File.WriteAllBytes(Path.Combine(destDir, fileName), www.downloadHandler.data);
                if (done != null)
                    done(true);
            }
            else if (done != null)
                done(false);
        }
    }


    //////////////////////////////////////////////////////////////////////////
    //ピクセル生産
    bool ProductionPixel(Trigger argTrigger, int argIndex, out bool ProductionPixelFlag)
    {
        ProductionPixelFlag = false;

        uint pixelPersonId = PersonIdProductionPixel[argIndex];
        PersonClass pixelPerson = pixelPersonId == 0 ? null : PersonAt((int)pixelPersonId);
        CharacterClass pixelWorker = pixelPerson != null ? null : CharacterOf(CharactersIDProductionPixel[argIndex]);
        if (pixelPerson == null && (CharactersIDProductionPixel[argIndex] == 0 || pixelWorker == null || pixelWorker.ID == 0))
            return pixelPerson == null && CharactersIDProductionPixel[argIndex] == 0;

        ushort Progress = PixelTickProgress(argIndex, argTrigger, pixelPerson, pixelWorker);
        if (argTrigger == Trigger.Update)
        {
            long slowed = ScaleIdle(Progress, IdleRewardState.BankPixel);
            Progress = slowed < 0 ? (ushort)0 : slowed > ushort.MaxValue ? ushort.MaxValue : (ushort)slowed;
        }
        if (argTrigger != Trigger.Update && argTrigger != Trigger.User)
        {
            Debug.Log("NG !!!!!!!!!!!!!!!!!!!!!!!");
            return false;
        }

        int pixelR = ColorByte(ColorProductionPixel[argIndex].r);
        int pixelG = ColorByte(ColorProductionPixel[argIndex].g);
        int pixelB = ColorByte(ColorProductionPixel[argIndex].b);
        uint createPixels = pixelPerson != null
            ? ToUint(pixelPerson.PixelAmount(pixelR, pixelG, pixelB, PersonBalance))
            : PixelCreateAmount(pixelWorker, pixelR, pixelG, pixelB);
        createPixels = StillBonus.AddPixel(createPixels);

        if (pixelR == 0 && ProgressProductionPixel[argIndex, 1] == 0)
        {
            ProgressProductionPixel[argIndex, 1] += 1;
        }
        else
        if (ProgressProductionPixel[argIndex, 1] < pixelR)
        {
            ulong tmpR = CalcProductionPixelRGB(Progress, (uint)pixelR, ProgressProductionPixel[argIndex, 1], createPixels);
            if (CurR >= tmpR)
            {
                CurR -= tmpR;
                RememberPixelSpend(argIndex, 1, tmpR);
                ProgressProductionPixel[argIndex, 1] += Progress;
                if (ProgressProductionPixel[argIndex, 1] > (ushort)pixelR)
                    ProgressProductionPixel[argIndex, 1] = (ushort)pixelR;
            }
        }
        else
        if (pixelG == 0 && ProgressProductionPixel[argIndex, 2] == 0)
        {
            ProgressProductionPixel[argIndex, 2] += 1;
        }
        else
        if (ProgressProductionPixel[argIndex, 2] < pixelG)
        {
            ulong tmpG = CalcProductionPixelRGB(Progress, (uint)pixelG, ProgressProductionPixel[argIndex, 2], createPixels);
            if (CurG >= tmpG)
            {
                CurG -= tmpG;
                RememberPixelSpend(argIndex, 2, tmpG);
                ProgressProductionPixel[argIndex, 2] += Progress;
                if (ProgressProductionPixel[argIndex, 2] > (ushort)pixelG)
                    ProgressProductionPixel[argIndex, 2] = (ushort)pixelG;
            }
        }
        else
        if (pixelB == 0 && ProgressProductionPixel[argIndex, 3] == 0)
        {
            ProgressProductionPixel[argIndex, 3] += 1;
        }
        else
        if (ProgressProductionPixel[argIndex, 3] < pixelB)
        {
            ulong tmpB = CalcProductionPixelRGB(Progress, (uint)pixelB, ProgressProductionPixel[argIndex, 3], createPixels);
            if (CurB >= tmpB)
            {
                CurB -= tmpB;
                RememberPixelSpend(argIndex, 3, tmpB);
                ProgressProductionPixel[argIndex, 3] += Progress;
                if (ProgressProductionPixel[argIndex, 3] > (ushort)pixelB)
                    ProgressProductionPixel[argIndex, 3] = (ushort)pixelB;
            }
        }

        if (ProgressProductionPixel[argIndex, 3] >= pixelB && ProgressProductionPixel[argIndex, 3] != 0)
        {
            ProgressProductionPixel[argIndex, 1] = 0;
            ProgressProductionPixel[argIndex, 2] = 0;
            ProgressProductionPixel[argIndex, 3] = 0;
            ClearPixelSpend(argIndex);

            AddPixelsCapped(pixelR, pixelG, pixelB, createPixels);
            GrantEnhancePixelExtras(argIndex, pixelR, pixelG, pixelB);
            ClearPixelSpeedTap(argIndex);
            if (pixelPerson != null)
                pixelPerson.AddPixelCompletion(pixelR, pixelG, pixelB, PersonBalance);
            ProductionPixelFlag = true;
            NotePixelCompletion();
        }

        return true;
    }
    //ピクセル生産のためのRGB消費値の算出。進み切った色は0。
    ulong CalcProductionPixelRGB(ushort argAddProgress, uint argColorProductionPixelRGB, ushort argCurProgress, uint argCreatePixels)
    {
        if (argAddProgress == 0 || argCreatePixels == 0 || argCurProgress >= argColorProductionPixelRGB)
            return 0;
        uint progress = argAddProgress;
        uint remaining = argColorProductionPixelRGB - argCurProgress;
        if (progress > remaining)
            progress = remaining;
        return progress * (ulong)argCreatePixels;
    }

    // スピード1回分、または自動の1拍分を払えなければ、その色の警告を出す。
    void RefreshPixelAttention()
    {
        bool shortR = false;
        bool shortG = false;
        bool shortB = false;
        int last = Slots != null ? Slots.PixelSlots : 0;
        if (PersonIdProductionPixel != null && last >= PersonIdProductionPixel.Length)
            last = PersonIdProductionPixel.Length - 1;
        for (int i = 1; i <= last; i++)
        {
            uint pixelPersonId = PersonIdProductionPixel[i];
            PersonClass pixelPerson = pixelPersonId == 0 ? null : PersonAt((int)pixelPersonId);
            CharacterClass pixelWorker = pixelPerson != null ? null : CharacterOf(CharactersIDProductionPixel[i]);
            if (pixelPerson == null && (CharactersIDProductionPixel[i] == 0 || pixelWorker == null || pixelWorker.ID == 0))
                continue;
            uint createPixels = PixelYield(i);
            if (createPixels == 0 && pixelPersonId == 0)
                continue;

            ushort tap = UserProductionPixelNum;
            ushort auto = PixelTickProgress(i, Trigger.Update, pixelPerson, pixelWorker);
            ushort step = tap > auto ? tap : auto;
            ulong costR = CalcProductionPixelRGB(step, (uint)ColorByte(ColorProductionPixel[i].r), ProgressProductionPixel[i, 1], createPixels);
            ulong costG = CalcProductionPixelRGB(step, (uint)ColorByte(ColorProductionPixel[i].g), ProgressProductionPixel[i, 2], createPixels);
            ulong costB = CalcProductionPixelRGB(step, (uint)ColorByte(ColorProductionPixel[i].b), ProgressProductionPixel[i, 3], createPixels);
            if (!shortR && costR > CurR)
                shortR = true;
            if (!shortG && costG > CurG)
                shortG = true;
            if (!shortB && costB > CurB)
                shortB = true;
        }
        PlacePixelAttention(ImageAttentionR, shortR);
        PlacePixelAttention(ImageAttentionG, shortG);
        PlacePixelAttention(ImageAttentionB, shortB);
    }

    // 警告は1ページ目ではRGB生産ボタンの上。2ページ目でも同じ位置に出す。
    void PlacePixelAttention(Image icon, bool show)
    {
        if (icon == null)
            return;
        icon.enabled = show;
        icon.raycastTarget = false;
        if (!show)
            return;

        Transform rgb = RgbProductionSceneButton;
        if (rgb == null)
        {
            GameObject buttonObject = GameObject.Find("ButtonSelectSceneRGBProduction");
            if (buttonObject != null)
                rgb = buttonObject.transform;
        }
        if (rgb == null)
            return;
        RgbProductionSceneButton = rgb;

        Vector2 place = new Vector2(40f, 40f);
        if (icon == ImageAttentionR)
            place = new Vector2(-40f, 40f);
        else if (icon == ImageAttentionG)
            place = new Vector2(0f, 40f);

        RectTransform rect = icon.rectTransform;
        bool page2 = SelectScenePage != 0 && rgb.parent != null;
        Transform host = page2 ? rgb.parent : rgb;
        if (rect.parent != rgb)
            rect.SetParent(rgb, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(40f, 40f);
        rect.anchoredPosition = place;
        if (page2)
            rect.SetParent(host, true);
        rect.SetAsLastSibling();
        if (!page2)
        {
            Text label = SceneButtonLabel(rgb.GetComponent<Button>());
            if (label != null)
                label.transform.SetAsLastSibling();
        }
    }

    // 三角アラートとピクセル色チップを明滅。1往復0.8秒。色チップは色を変えず透過だけ。
    void BlinkPixelAttention()
    {
        float wave = Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / 0.8f)) * 0.5f + 0.5f;
        float brightness = Mathf.Lerp(0.42f, 1f, wave);
        PulsePixelAttention(ImageAttentionR, brightness);
        PulsePixelAttention(ImageAttentionG, brightness);
        PulsePixelAttention(ImageAttentionB, brightness);
        PulseStopPixelChips(brightness);
    }

    static void PulsePixelAttention(Image icon, float brightness)
    {
        if (icon == null || !icon.enabled || !icon.gameObject.activeInHierarchy)
            return;
        Color tint = Color.Lerp(new Color(0.7f, 0.7f, 0.7f, 1f), Color.white, brightness);
        tint.a = brightness;
        if (icon.color != tint)
            icon.color = tint;
    }

    void PulseStopPixelChips(float alpha)
    {
        if (CharacterStopPixelFills == null)
            return;
        for (int i = 0; i < CharacterStopPixelFills.Length; i++)
        {
            Image chip = CharacterStopPixelFills[i];
            if (chip == null || !chip.gameObject.activeSelf)
                continue;
            CanvasGroup group = chip.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = chip.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            if (group.alpha != alpha)
                group.alpha = alpha;
        }
    }

    ushort PixelTickProgress(int argIndex, Trigger argTrigger, PersonClass pixelPerson, CharacterClass pixelWorker)
    {
        if (argTrigger == Trigger.User)
            return UserProductionPixelNum;
        if (argTrigger != Trigger.Update)
            return 0;
        if (pixelPerson != null)
        {
            int pixelR = ColorByte(ColorProductionPixel[argIndex].r);
            int pixelG = ColorByte(ColorProductionPixel[argIndex].g);
            int pixelB = ColorByte(ColorProductionPixel[argIndex].b);
            int personSpd = pixelPerson.PixelSpd(pixelR, pixelG, pixelB, PersonBalance);
            if (personSpd < 1)
                personSpd = 1;
            if (personSpd > ushort.MaxValue)
                personSpd = ushort.MaxValue;
            return (ushort)personSpd;
        }
        if (pixelWorker == null || pixelWorker.Stats == null || pixelWorker.Stats[0] == null)
            return 0;
        return pixelWorker.Stats[0].SPD;
    }

    //色が変わったときだけ、途中の消費RGBを戻して進捗を捨てる。同じ色なら何もしない
    void ApplyPixelProductionColor(int argIndex, Color nextColor)
    {
        if (!SamePixelColor(ColorProductionPixel[argIndex], nextColor))
            RefundPixelProductionProgress(argIndex);

        ColorProductionPixel[argIndex].r = CharacterClass.ColorUnit(ColorByte(nextColor.r));
        ColorProductionPixel[argIndex].g = CharacterClass.ColorUnit(ColorByte(nextColor.g));
        ColorProductionPixel[argIndex].b = CharacterClass.ColorUnit(ColorByte(nextColor.b));
        ColorProductionPixel[argIndex].a = 1.0f;
        UpdateRGBProductionScene();
    }

    static bool SamePixelColor(Color a, Color b)
    {
        return PixelChannel(a.r) == PixelChannel(b.r)
            && PixelChannel(a.g) == PixelChannel(b.g)
            && PixelChannel(a.b) == PixelChannel(b.b);
    }

    static int PixelChannel(float value)
    {
        return CharacterClass.ColorByte(value);
    }

    static int ColorByte(float value)
    {
        return CharacterClass.ColorByte(value);
    }

    void RememberPixelSpend(int argIndex, int channel, ulong amount)
    {
        ulong current = SpentProductionPixel[argIndex, channel];
        if (ulong.MaxValue - current < amount)
            SpentProductionPixel[argIndex, channel] = ulong.MaxValue;
        else
            SpentProductionPixel[argIndex, channel] = current + amount;
    }

    void ClearPixelSpend(int argIndex)
    {
        SpentProductionPixel[argIndex, 1] = 0;
        SpentProductionPixel[argIndex, 2] = 0;
        SpentProductionPixel[argIndex, 3] = 0;
    }

    void RefundPixelProductionProgress(int argIndex)
    {
        AddRgbStock(ref CurR, SpentProductionPixel[argIndex, 1]);
        AddRgbStock(ref CurG, SpentProductionPixel[argIndex, 2]);
        AddRgbStock(ref CurB, SpentProductionPixel[argIndex, 3]);
        ProgressProductionPixel[argIndex, 1] = 0;
        ProgressProductionPixel[argIndex, 2] = 0;
        ProgressProductionPixel[argIndex, 3] = 0;
        ClearPixelSpend(argIndex);
    }

    static void AddRgbStock(ref ulong current, ulong amount)
    {
        if (amount == 0)
            return;
        if (ulong.MaxValue - current < amount)
            current = ulong.MaxValue;
        else
            current += amount;
    }

    //古いセーブは消費量が無い。今の担当キャラの生産数で、色が0でないチャンネルだけ見積もる
    void SeedPixelSpendFromProgress()
    {
        for (int i = 1; i <= Slots.PixelSlots; i++)
        {
            if (SpentProductionPixel[i, 1] != 0 || SpentProductionPixel[i, 2] != 0 || SpentProductionPixel[i, 3] != 0)
                continue;

            uint characterId = CharactersIDProductionPixel[i];
            CharacterClass pixelCharacter = CharacterOf(characterId);
            if (characterId == 0 || pixelCharacter == null || pixelCharacter.ID != characterId)
                continue;

            int r = PixelChannel(ColorProductionPixel[i].r);
            int g = PixelChannel(ColorProductionPixel[i].g);
            int b = PixelChannel(ColorProductionPixel[i].b);
            uint create = pixelCharacter.GetCreatePixels((ushort)r, (ushort)g, (ushort)b);
            if (r > 0)
                SpentProductionPixel[i, 1] = (ulong)ProgressProductionPixel[i, 1] * create;
            if (g > 0)
                SpentProductionPixel[i, 2] = (ulong)ProgressProductionPixel[i, 2] * create;
            if (b > 0)
                SpentProductionPixel[i, 3] = (ulong)ProgressProductionPixel[i, 3] * create;
        }
    }


    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
    //View

    //パネルの表示
    void EnsureRgbPanelBackground()
    {
        if (PanelRGBProduction == null)
            return;

        Transform existing = PanelRGBProduction.transform.Find("RgbPanelBackground");
        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("RgbPanelBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(PanelRGBProduction.transform, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
            image = existing.GetComponent<Image>();

        Rect panelRect = PanelRGBProduction.GetComponent<RectTransform>().rect;
        if (panelRect.width < 8f || panelRect.height < 8f)
        {
            Canvas.ForceUpdateCanvases();
            panelRect = PanelRGBProduction.GetComponent<RectTransform>().rect;
        }
        int meshWidth = Mathf.Max(16, Mathf.RoundToInt(panelRect.width));
        int meshHeight = Mathf.Max(16, Mathf.RoundToInt(panelRect.height));
        image.sprite = RgbBackgroundMesh(meshWidth, meshHeight, RgbRowOrder);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.preserveAspect = false;
        image.transform.SetAsFirstSibling();
        StyleChromeButtons(PanelRGBProduction);
        StyleChemSliders(PanelRGBProduction);
        EnsureRgbBarTaps();

        Image panelImage = PanelRGBProduction.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(panelImage.color.r, panelImage.color.g, panelImage.color.b, 0f);

        for (int i = 0; i < PanelRGBProduction.transform.childCount; i++)
        {
            Transform child = PanelRGBProduction.transform.GetChild(i);
            if (child.name == "RgbPanelBackground")
                continue;
            if (child.GetComponent<Button>() != null)
                continue;
            Image childImage = child.GetComponent<Image>();
            RectTransform childRect = child as RectTransform;
            if (childImage == null || childRect == null)
                continue;
            if (childRect.anchorMin != Vector2.zero || childRect.anchorMax != Vector2.one)
                continue;
            if (childImage.color.g < childImage.color.r + 0.08f || childImage.color.g < childImage.color.b + 0.08f)
                continue;
            childImage.enabled = false;
        }

        ApplyRgbRowOrder();
        EnsureRgbOrderButton();
        EnsureRgbAutoAssignButton();
    }

    void ApplyRgbRowOrder()
    {
        if (PanelRGBProduction == null)
            return;
        RectTransform rowR = PanelRGBProduction.transform.Find("R") as RectTransform;
        RectTransform rowG = PanelRGBProduction.transform.Find("G") as RectTransform;
        RectTransform rowB = PanelRGBProduction.transform.Find("B") as RectTransform;
        if (rowR == null || rowG == null || rowB == null)
            return;

        float[] slots = { rowR.anchoredPosition.y, rowG.anchoredPosition.y, rowB.anchoredPosition.y };
        Array.Sort(slots);
        string layout = RgbRowOrderName(RgbRowOrder);
        PlaceRgbRow(rowR, slots[2 - layout.IndexOf('R')]);
        PlaceRgbRow(rowG, slots[2 - layout.IndexOf('G')]);
        PlaceRgbRow(rowB, slots[2 - layout.IndexOf('B')]);
    }

    static void PlaceRgbRow(RectTransform row, float y)
    {
        Vector2 position = row.anchoredPosition;
        position.y = y;
        row.anchoredPosition = position;
    }

    static string RgbRowOrderName(int order)
    {
        if (order < 0 || order >= RgbRowOrderNames.Length)
            return RgbRowOrderNames[0];
        return RgbRowOrderNames[order];
    }

    void RefreshRgbOrderBackground()
    {
        if (PanelRGBProduction == null)
            return;
        Transform existing = PanelRGBProduction.transform.Find("RgbPanelBackground");
        if (existing == null)
        {
            EnsureRgbPanelBackground();
            return;
        }
        Image image = existing.GetComponent<Image>();
        if (image == null)
            return;
        Rect panelRect = PanelRGBProduction.GetComponent<RectTransform>().rect;
        int meshWidth = Mathf.Max(16, Mathf.RoundToInt(panelRect.width));
        int meshHeight = Mathf.Max(16, Mathf.RoundToInt(panelRect.height));
        image.sprite = RgbBackgroundMesh(meshWidth, meshHeight, RgbRowOrder);
    }

    void EnsureRgbOrderButton()
    {
        if (PanelRGBProduction == null)
            return;

        Transform existing = PanelRGBProduction.transform.Find("RgbOrderButton");
        if (existing == null)
        {
            GameObject obj = new GameObject("RgbOrderButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(PanelRGBProduction.transform, false);
            Image image = obj.GetComponent<Image>();
            image.sprite = RgbBarTapFill();
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = true;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -6f);
            rect.sizeDelta = new Vector2(156f, 76f);

            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.86f, 0.86f, 0.9f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.62f, 0.62f, 0.66f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.4f, 0.4f, 0.42f, 0.85f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(PushButtonRgbOrder);

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObject.transform.SetParent(obj.transform, false);
            Image fill = fillObject.GetComponent<Image>();
            fill.sprite = RgbBarTapFill();
            fill.type = Image.Type.Simple;
            fill.color = new Color(0.07f, 0.06f, 0.08f, 1f);
            fill.raycastTarget = false;
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(obj.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            RgbOrderButtonLabel = textObject.AddComponent<Text>();
            RgbOrderButtonLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (RgbOrderButtonLabel.font == null)
                RgbOrderButtonLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            RgbOrderButtonLabel.fontSize = 36;
            RgbOrderButtonLabel.fontStyle = FontStyle.Bold;
            RgbOrderButtonLabel.alignment = TextAnchor.MiddleCenter;
            RgbOrderButtonLabel.color = new Color(0.96f, 0.96f, 0.97f, 1f);
            RgbOrderButtonLabel.raycastTarget = false;
            Outline outline = textObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.92f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            existing = obj.transform;
        }
        else if (RgbOrderButtonLabel == null)
            RgbOrderButtonLabel = existing.GetComponentInChildren<Text>(true);

        existing.SetAsLastSibling();
        RefreshRgbOrderButton();
    }

    // 右上。空きのRGB枠だけを、所持が少ない色から埋める。
    void EnsureRgbAutoAssignButton()
    {
        if (PanelRGBProduction == null)
            return;
        Transform existing = PanelRGBProduction.transform.Find("RgbAutoAssignButton");
        if (existing == null)
        {
            GameObject obj = new GameObject("RgbAutoAssignButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(PanelRGBProduction.transform, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-12f, -6f);
            rect.sizeDelta = new Vector2(220f, 76f);

            Image image = obj.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;
            Button button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(PushButtonAutoAssignRgb);

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(obj.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
            Text label = textObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = "自動割当";
            label.fontSize = 32;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            Outline outline = textObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.92f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            existing = obj.transform;
        }

        existing.SetAsLastSibling();
        Button styled = existing.GetComponent<Button>();
        if (styled != null)
            StyleRepresentativeButton(styled, Color.white, true);
    }

    public void PushButtonAutoAssignRgb()
    {
        List<CharacterClass> free = new List<CharacterClass>();
        CollectFreeRgbWorkers(free);
        bool changed = false;
        while (free.Count > 0)
        {
            int channel = LowestOpenRgbChannel();
            if (channel < 0)
                break;
            int best = BestRgbWorker(free, channel);
            int slot = FirstEmptyRgbSlot(channel);
            if (best < 0 || slot < 1)
                break;
            AssignRgbWorker(channel, slot, free[best]);
            free.RemoveAt(best);
            changed = true;
        }
        if (!changed)
            return;
        UpdateRGBProductionHelpCharacter();
        SaveGame();
    }

    void CollectFreeRgbWorkers(List<CharacterClass> free)
    {
        HashSet<uint> busy = new HashSet<uint>();
        AddBusyWorkers(busy, CharactersIDHelpProductionR);
        AddBusyWorkers(busy, CharactersIDHelpProductionG);
        AddBusyWorkers(busy, CharactersIDHelpProductionB);
        AddBusyWorkers(busy, CharactersIDProductionPixel);
        AddBusyWorkers(busy, CharactersIDProductionCharacter);
        HashSet<uint> seen = new HashSet<uint>();
        if (CharactersAll != null)
        {
            for (int i = 0; i < CharactersAll.Length; i++)
                TryAddFreeRgbWorker(CharactersAll[i], busy, seen, free);
        }
        ImportedCharacters.ForEach(character => TryAddFreeRgbWorker(character, busy, seen, free));
        ShareStageLibrary.ForEachCompanion(character => TryAddFreeRgbWorker(character, busy, seen, free));
    }

    static void AddBusyWorkers(HashSet<uint> busy, uint[] ids)
    {
        if (ids == null)
            return;
        for (int i = 1; i < ids.Length; i++)
        {
            if (ids[i] != 0)
                busy.Add(ids[i]);
        }
    }

    void TryAddFreeRgbWorker(CharacterClass character, HashSet<uint> busy, HashSet<uint> seen, List<CharacterClass> free)
    {
        if (character == null || character.ID == 0 || character.OwnedNumMax == 0)
            return;
        if (!seen.Add(character.ID) || busy.Contains(character.ID) || IsHospitalNurse(character.ID))
            return;
        Place place = character.Whereabouts;
        if (place == Place.Battle || place == Place.Hospital
            || place == Place.CreateR || place == Place.CreateG || place == Place.CreateB
            || place == Place.CreatePixel || place == Place.CreateCharacter)
            return;
        free.Add(character);
    }

    // 空き枠がある色のうち、今の所持が一番少ない色。同じ所持なら R、G、B の順。
    int LowestOpenRgbChannel()
    {
        int best = -1;
        ulong bestStock = 0;
        for (int channel = 0; channel < 3; channel++)
        {
            if (FirstEmptyRgbSlot(channel) < 1)
                continue;
            ulong stock = channel == 1 ? CurG : channel == 2 ? CurB : CurR;
            if (best < 0 || stock < bestStock)
            {
                best = channel;
                bestStock = stock;
            }
        }
        return best;
    }

    int FirstEmptyRgbSlot(int channel)
    {
        uint[] people = channel == 1 ? PersonIdHelpProductionG : channel == 2 ? PersonIdHelpProductionB : PersonIdHelpProductionR;
        uint[] characters = channel == 1 ? CharactersIDHelpProductionG : channel == 2 ? CharactersIDHelpProductionB : CharactersIDHelpProductionR;
        for (int i = 1; i <= Constants.CHARACTERS_HELP_PRODUCTION_NUM; i++)
        {
            bool person = people != null && i < people.Length && people[i] != 0;
            bool character = characters != null && i < characters.Length && characters[i] != 0;
            if (!person && !character)
                return i;
        }
        return 0;
    }

    static int BestRgbWorker(List<CharacterClass> free, int channel)
    {
        int best = -1;
        ulong bestAmount = 0;
        uint bestId = uint.MaxValue;
        for (int i = 0; i < free.Count; i++)
        {
            ulong amount = RgbCreatesOf(free[i], channel);
            uint id = free[i].ID;
            if (best < 0 || amount > bestAmount || (amount == bestAmount && id < bestId))
            {
                best = i;
                bestAmount = amount;
                bestId = id;
            }
        }
        return best;
    }

    static ulong RgbCreatesOf(CharacterClass character, int channel)
    {
        if (character == null || character.Stats == null || character.Stats[0] == null)
            return 0;
        if (channel == 1)
            return character.Stats[0].GCreates;
        if (channel == 2)
            return character.Stats[0].BCreates;
        return character.Stats[0].RCreates;
    }

    void AssignRgbWorker(int channel, int index, CharacterClass character)
    {
        uint[] ids = channel == 1 ? CharactersIDHelpProductionG : channel == 2 ? CharactersIDHelpProductionB : CharactersIDHelpProductionR;
        if (ids == null || index < 1 || index >= ids.Length || character == null)
            return;
        ids[index] = character.ID;
        if (channel == 1)
            character.Whereabouts = Place.CreateG;
        else if (channel == 2)
            character.Whereabouts = Place.CreateB;
        else
            character.Whereabouts = Place.CreateR;
    }

    void RefreshRgbOrderButton()
    {
        int next = RgbRowOrder + 1;
        if (next >= RgbRowOrderNames.Length)
            next = 0;
        if (RgbOrderButtonLabel != null)
            RgbOrderButtonLabel.text = RgbRowOrderName(next);

        Transform button = RgbOrderButtonLabel != null ? RgbOrderButtonLabel.transform.parent : null;
        if (button == null && PanelRGBProduction != null)
            button = PanelRGBProduction.transform.Find("RgbOrderButton");
        if (button == null)
            return;
        Transform fillTransform = button.Find("Fill");
        if (fillTransform == null)
            return;
        Image fill = fillTransform.GetComponent<Image>();
        if (fill == null)
            return;
        fill.sprite = RgbOrderGradient(next);
        fill.type = Image.Type.Simple;
        fill.color = Color.white;
        fill.preserveAspect = false;
    }

    static readonly Sprite[] RgbOrderGradientSprites = new Sprite[3];

    static Sprite RgbOrderGradient(int order)
    {
        if (order < 0 || order >= RgbRowOrderNames.Length)
            order = 0;
        if (RgbOrderGradientSprites[order] != null)
            return RgbOrderGradientSprites[order];

        const int width = 8;
        const int height = 48;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        string layout = RgbRowOrderNames[order];
        Color top = RgbOrderSwatch(layout[0]);
        Color middle = RgbOrderSwatch(layout[1]);
        Color bottom = RgbOrderSwatch(layout[2]);
        for (int y = 0; y < height; y++)
        {
            float t = (y + 0.5f) / height;
            Color color = t < 0.5f
                ? Color.Lerp(bottom, middle, t / 0.5f)
                : Color.Lerp(middle, top, (t - 0.5f) / 0.5f);
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, color);
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        RgbOrderGradientSprites[order] = sprite;
        return sprite;
    }

    static Color RgbOrderSwatch(char channel)
    {
        if (channel == 'G')
            return new Color(0.08f, 0.62f, 0.14f, 1f);
        if (channel == 'B')
            return new Color(0.1f, 0.24f, 0.78f, 1f);
        return new Color(0.78f, 0.1f, 0.08f, 1f);
    }

    // バーの左半分は左のRGB+、右半分は右のRGB+と同じく押したことにする。
    void EnsureRgbBarTaps()
    {
        EnsureRgbBarTap(SliderR, TextR);
        EnsureRgbBarTap(SliderG, TextG);
        EnsureRgbBarTap(SliderB, TextB);
    }

    void EnsureRgbBarTap(Slider slider, Text valueText)
    {
        if (slider == null)
            return;
        Button[] plus = RgbPlusButtons(slider);
        for (int i = 0; i < plus.Length; i++)
            EnsureRgbHoldRepeat(plus[i], plus[i]);
        if (plus.Length < 2)
            return;
        if (valueText != null)
            valueText.raycastTarget = false;

        EnsureRgbBarTapButton(slider.transform, "RgbBarTapLeft", 0f, 0.5f, plus[0]);
        EnsureRgbBarTapButton(slider.transform, "RgbBarTapRight", 0.5f, 1f, plus[1]);
    }

    static Button[] RgbPlusButtons(Slider slider)
    {
        string buttonName = RgbPlusButtonName(slider);
        Transform parent = slider.transform.parent;
        if (buttonName == null || parent == null)
            return new Button[0];

        List<Button> found = new List<Button>();
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name != buttonName)
                continue;
            Button button = child.GetComponent<Button>();
            if (button != null)
                found.Add(button);
        }
        found.Sort((a, b) => a.GetComponent<RectTransform>().anchoredPosition.x.CompareTo(b.GetComponent<RectTransform>().anchoredPosition.x));
        return found.ToArray();
    }

    static void EnsureRgbHoldRepeat(Button button, Button target)
    {
        if (button == null || target == null)
            return;
        RgbHoldRepeat hold = button.GetComponent<RgbHoldRepeat>();
        if (hold == null)
            hold = button.gameObject.AddComponent<RgbHoldRepeat>();
        hold.Target = target;
    }

    static string RgbPlusButtonName(Slider slider)
    {
        int channel = SliderChannel(slider.name);
        if (channel == 0)
            return "ButtonR";
        if (channel == 1)
            return "ButtonG";
        if (channel == 2)
            return "ButtonB";
        return null;
    }

    static Sprite RgbBarTapSprite;

    void EnsureRgbBarTapButton(Transform slider, string name, float anchorMinX, float anchorMaxX, Button source)
    {
        Transform existing = slider.Find(name);
        GameObject obj;
        if (existing == null)
        {
            obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(RgbBarTap));
            obj.transform.SetParent(slider, false);
        }
        else
            obj = existing.gameObject;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(anchorMinX, 0f);
        rect.anchorMax = new Vector2(anchorMaxX, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = obj.GetComponent<Image>();
        image.sprite = RgbBarTapFill();
        image.type = Image.Type.Simple;
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = true;

        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        RgbBarTap tap = obj.GetComponent<RgbBarTap>();
        tap.Production = this;
        tap.Source = source;
        tap.Bind(button);
        EnsureRgbHoldRepeat(button, source);
        obj.transform.SetAsLastSibling();
    }

    static Sprite RgbBarTapFill()
    {
        if (RgbBarTapSprite != null)
            return RgbBarTapSprite;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        texture.hideFlags = HideFlags.HideAndDontSave;
        RgbBarTapSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        RgbBarTapSprite.hideFlags = HideFlags.HideAndDontSave;
        return RgbBarTapSprite;
    }

    static int RgbBackgroundWidth;
    static int RgbBackgroundHeight;
    static int RgbBackgroundOrder = -1;
    static readonly int[] MeshBayer4 =
    {
        0, 8, 2, 10,
        12, 4, 14, 6,
        3, 11, 1, 9,
        15, 7, 13, 5
    };
    // ピクセル不足・所持不足のカード背景トーン。少しだけ赤を残す。
    static readonly Color ProductionAlertToneRed = new Color(0.34f, 0.07f, 0.06f, 1f);

    static Sprite RgbBackgroundMesh(int width, int height, int order)
    {
        if (order < 0 || order >= RgbRowOrderNames.Length)
            order = 0;
        const int cell = 4;
        int cols = Mathf.Max(4, width / cell);
        int rows = Mathf.Max(4, height / cell);
        if (RgbPanelBackgroundSprite != null && RgbBackgroundWidth == cols && RgbBackgroundHeight == rows && RgbBackgroundOrder == order)
            return RgbPanelBackgroundSprite;
        if (RgbPanelBackgroundSprite != null)
        {
            if (RgbPanelBackgroundSprite.texture != null)
                UnityEngine.Object.Destroy(RgbPanelBackgroundSprite.texture);
            UnityEngine.Object.Destroy(RgbPanelBackgroundSprite);
            RgbPanelBackgroundSprite = null;
        }

        Texture2D texture = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        string layout = RgbRowOrderNames[order];
        Color top = RgbBandColor(layout[0]);
        Color middle = RgbBandColor(layout[1]);
        Color bottom = RgbBandColor(layout[2]);
        Color[] pixels = new Color[cols * rows];
        for (int y = 0; y < rows; y++)
        {
            float t = (y + 0.5f) / rows;
            Color from;
            Color to;
            float mix;
            if (t < 0.5f)
            {
                from = bottom;
                to = middle;
                mix = t / 0.5f;
            }
            else
            {
                from = middle;
                to = top;
                mix = (t - 0.5f) / 0.5f;
            }
            for (int x = 0; x < cols; x++)
            {
                int threshold = MeshBayer4[(x & 3) + ((y & 3) * 4)];
                pixels[y * cols + x] = mix * 16f > threshold ? to : from;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        RgbPanelBackgroundSprite = Sprite.Create(texture, new Rect(0f, 0f, cols, rows), new Vector2(0.5f, 0.5f), 100f);
        RgbPanelBackgroundSprite.hideFlags = HideFlags.HideAndDontSave;
        RgbBackgroundWidth = cols;
        RgbBackgroundHeight = rows;
        RgbBackgroundOrder = order;
        return RgbPanelBackgroundSprite;
    }

    static Color RgbBandColor(char channel)
    {
        if (channel == 'G')
            return new Color(0.022f, 0.09f, 0.028f, 1f);
        if (channel == 'B')
            return new Color(0.022f, 0.036f, 0.12f, 1f);
        return new Color(0.11f, 0.028f, 0.026f, 1f);
    }

    static readonly Sprite[] RgbButtonFillSprites = new Sprite[3];
    static readonly Sprite[] RgbUpgradeFillSprites = new Sprite[3];
    static readonly Sprite[] RgbButtonGlowSprites = new Sprite[4];
    const float RgbButtonGlow = 3f;
    const float RgbButtonCore = 1.5f;

    void StyleChromeButtons(GameObject root)
    {
        if (root == null)
            return;
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            StyleChromeButton(buttons[i]);
    }

    void StyleChromeButton(Button button, int channelOverride = -1)
    {
        if (button == null || IsWorkerButton(button.name) || IsSelectUi(button.transform))
            return;
        Image image = button.targetGraphic as Image;
        if (image == null)
            image = button.GetComponent<Image>();
        if (image == null)
            return;

        int channel = channelOverride >= 0 ? channelOverride : ButtonChannel(button.name);
        if (channel < 0)
            channel = ChannelFromColor(image.color);
        if (channel < 0 || channel > 2)
            return;

        bool upgrade = button.name.Contains("Max") || button.name.Contains("Increase");
        RgbButtonPressGlow ready = button.GetComponent<RgbButtonPressGlow>();
        if (ready != null && ready.StyleReady && !ready.UseTint && ready.Production == this
            && ready.Channel == channel && ready.StyledUpgrade == upgrade
            && ready.StyledInteractable == button.interactable
            && button.transform.Find("NeonFrame") != null)
            return;

        image.sprite = RgbButtonFill(channel, upgrade);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.preserveAspect = false;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.02f, 0.02f, 0.02f, 1f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        EnsureButtonNeon(button.transform, channel, button.interactable, upgrade);
        if (!upgrade)
            StyleProductionButtonText(button, channel);
        RgbButtonPressGlow press = button.GetComponent<RgbButtonPressGlow>();
        if (press == null)
            press = button.gameObject.AddComponent<RgbButtonPressGlow>();
        press.Production = this;
        press.Channel = channel;
        press.UseTint = false;
        press.StyleReady = true;
        press.StyledUpgrade = upgrade;
        press.StyledInteractable = button.interactable;
    }

    static void StyleProductionButtonText(Button button, int channel)
    {
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        Color ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].color = ink;
            StyleGaugeTextGlow(labels[i], channel);
        }
    }

    static int ButtonChannel(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Contains("RGB"))
            return -1;
        if (name.Contains("ValueG") || name.Contains("MaxG") || name.Contains("ButtonG"))
            return 1;
        if (name.Contains("ValueB") || name.Contains("MaxB") || name.Contains("ButtonB"))
            return 2;
        if (name.Contains("ValueR") || name.Contains("MaxR") || name.Contains("ButtonR"))
            return 0;
        return -1;
    }

    static int ChannelFromColor(Color color)
    {
        if (color.a < 0.2f)
            return -1;
        if (color.r > color.g + 0.15f && color.r > color.b + 0.15f)
            return 0;
        if (color.g > color.r + 0.15f && color.g > color.b + 0.15f)
            return 1;
        if (color.b > color.r + 0.15f && color.b > color.g + 0.15f)
            return 2;
        return -1;
    }

    static Color ButtonBottomColor(int channel)
    {
        if (channel == 1)
            return new Color(0.08f, 0.62f, 0.14f, 1f);
        if (channel == 2)
            return new Color(0.1f, 0.24f, 0.78f, 1f);
        return new Color(0.78f, 0.1f, 0.08f, 1f);
    }

    static Color ButtonGlowColor(int channel)
    {
        if (channel == 1)
            return new Color(0.45f, 1f, 0.5f, 0.9f);
        if (channel == 2)
            return new Color(0.45f, 0.72f, 1f, 0.9f);
        return new Color(1f, 0.4f, 0.32f, 0.9f);
    }

    static bool IsWorkerButton(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;
        return name.Contains("ProductionHelpCharacter")
            || name.Contains("ButtonPixelProduction")
            || name.Contains("ButtonCharacterProduction")
            || name.Contains("ProducedCharacter");
    }

    static bool IsSelectUi(Transform transform)
    {
        while (transform != null)
        {
            string name = transform.name;
            if (name.Contains("SelectCharacter") || name.Contains("SelectColor") || name.Contains("Quest"))
                return true;
            transform = transform.parent;
        }
        return false;
    }

    static Sprite RgbButtonFill(int channel, bool upgrade)
    {
        if (channel < 0 || channel > 2)
            channel = 0;
        Sprite[] cache = upgrade ? RgbUpgradeFillSprites : RgbButtonFillSprites;
        if (cache[channel] != null)
            return cache[channel];

        const int height = 32;
        Texture2D texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color top = new Color(0.02f, 0.02f, 0.02f, 1f);
        Color bottom = ButtonBottomColor(channel);
        float blackFrom = upgrade ? 2f / 3f : 1f / 3f;
        for (int y = 0; y < height; y++)
        {
            float t = (y + 0.5f) / height;
            if (t >= blackFrom)
                texture.SetPixel(0, y, top);
            else
                texture.SetPixel(0, y, Color.Lerp(bottom, top, t / blackFrom));
        }
        texture.Apply();
        cache[channel] = Sprite.Create(texture, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f);
        cache[channel].hideFlags = HideFlags.HideAndDontSave;
        return cache[channel];
    }

    readonly Dictionary<int, Coroutine> ButtonPressGlows = new Dictionary<int, Coroutine>();

    public void PlayButtonPressGlow(Button button)
    {
        if (button == null || !button.interactable)
            return;
        int id = button.GetInstanceID();
        Coroutine running;
        if (ButtonPressGlows.TryGetValue(id, out running) && running != null)
            StopCoroutine(running);
        ButtonPressGlows[id] = StartCoroutine(ButtonPressGlow(button));
    }

    IEnumerator ButtonPressGlow(Button button)
    {
        if (button == null)
            yield break;
        Image wash = EnsurePressWash(button.transform);
        RgbButtonPressGlow press = button.GetComponent<RgbButtonPressGlow>();
        bool tinted = press != null && press.UseTint;
        int channel = tinted ? -1 : PressedButtonChannel(button);
        Color tint = tinted ? press.Tint : Color.clear;
        float duration = 0.34f;
        float time = 0f;
        while (time < duration)
        {
            if (button == null || wash == null)
                yield break;
            time += Time.deltaTime;
            float u = time / duration;
            float wave = u < 0.2f ? u / 0.2f : Mathf.Pow(1f - (u - 0.2f) / 0.8f, 1.35f);
            wash.color = new Color(1f, 1f, 1f, 0.2f * wave);
            if (tinted)
                PaintButtonNeonStrength(button.transform, tint, 1f + 0.55f * wave);
            else if (channel >= 0)
                PaintButtonNeonStrength(button.transform, channel, 1f + 0.55f * wave);
            yield return null;
        }
        if (wash != null)
            wash.color = new Color(1f, 1f, 1f, 0f);
        if (button != null)
        {
            bool upgrade = button.name.Contains("Max") || button.name.Contains("Increase");
            if (tinted)
                EnsureButtonNeon(button.transform, tint, button.interactable, upgrade);
            else if (channel >= 0)
                EnsureButtonNeon(button.transform, channel, button.interactable, upgrade);
        }
    }

    static int PressedButtonChannel(Button button)
    {
        if (button == null)
            return -1;
        RgbButtonPressGlow glow = button.GetComponent<RgbButtonPressGlow>();
        if (glow != null && glow.Channel >= 0)
            return glow.Channel;
        return ButtonChannel(button.name);
    }

    static Image EnsurePressWash(Transform button)
    {
        Transform existing = button.Find("PressWash");
        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("PressWash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
            image = existing.GetComponent<Image>();

        int textIndex = button.childCount;
        for (int i = 0; i < button.childCount; i++)
        {
            if (button.GetChild(i).GetComponent<Text>() != null)
            {
                textIndex = i;
                break;
            }
        }
        image.transform.SetSiblingIndex(textIndex);
        return image;
    }

    static void PaintButtonNeonStrength(Transform button, int channel, float strength)
    {
        PaintButtonNeonStrength(button, ButtonGlowColor(channel), strength);
    }

    static void PaintButtonNeonStrength(Transform button, Color glow, float strength)
    {
        Transform frame = button.Find("NeonFrame");
        if (frame == null)
            return;
        float alpha = glow.a;
        glow = Color.Lerp(glow, Color.white, Mathf.Clamp01(strength - 1f));
        glow.a = Mathf.Clamp01(alpha * strength);
        Color core = Color.Lerp(glow, Color.white, 0.7f);
        core.a = 0.95f;
        PaintButtonNeon(frame, "GlowTop", RgbButtonGlowSprite(0), glow);
        PaintButtonNeon(frame, "GlowRight", RgbButtonGlowSprite(1), glow);
        PaintButtonNeon(frame, "GlowBottom", RgbButtonGlowSprite(2), glow);
        PaintButtonNeon(frame, "GlowLeft", RgbButtonGlowSprite(3), glow);
        PaintButtonNeon(frame, "CoreTop", null, core);
        PaintButtonNeon(frame, "CoreRight", null, core);
        PaintButtonNeon(frame, "CoreBottom", null, core);
        PaintButtonNeon(frame, "CoreLeft", null, core);
    }

    static void EnsureButtonNeon(Transform button, int channel, bool bright, bool upgrade)
    {
        EnsureButtonNeon(button, ButtonGlowColor(channel), bright, upgrade);
    }

    static void EnsureButtonNeon(Transform button, Color glow, bool bright, bool upgrade)
    {
        float glowSize = upgrade && bright ? 5f : RgbButtonGlow;
        float coreSize = upgrade && bright ? 4f : RgbButtonCore;
        Transform frame = button.Find("NeonFrame");
        if (frame == null)
        {
            GameObject root = new GameObject("NeonFrame", typeof(RectTransform));
            root.transform.SetParent(button, false);
            AddButtonNeonEdge(root.transform, "GlowTop", true, true, glowSize, 0f);
            AddButtonNeonEdge(root.transform, "GlowBottom", true, false, glowSize, 0f);
            AddButtonNeonEdge(root.transform, "GlowLeft", false, false, glowSize, 0f);
            AddButtonNeonEdge(root.transform, "GlowRight", false, true, glowSize, 0f);
            AddButtonNeonEdge(root.transform, "CoreTop", true, true, coreSize, glowSize);
            AddButtonNeonEdge(root.transform, "CoreBottom", true, false, coreSize, glowSize);
            AddButtonNeonEdge(root.transform, "CoreLeft", false, false, coreSize, glowSize);
            AddButtonNeonEdge(root.transform, "CoreRight", false, true, coreSize, glowSize);
            frame = root.transform;
        }

        RectTransform rootRect = frame.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = new Vector2(-glowSize, -glowSize);
        rootRect.offsetMax = new Vector2(glowSize, glowSize);
        LayoutButtonNeonEdge(frame, "GlowTop", true, true, glowSize, 0f);
        LayoutButtonNeonEdge(frame, "GlowBottom", true, false, glowSize, 0f);
        LayoutButtonNeonEdge(frame, "GlowLeft", false, false, glowSize, 0f);
        LayoutButtonNeonEdge(frame, "GlowRight", false, true, glowSize, 0f);
        LayoutButtonNeonEdge(frame, "CoreTop", true, true, coreSize, glowSize);
        LayoutButtonNeonEdge(frame, "CoreBottom", true, false, coreSize, glowSize);
        LayoutButtonNeonEdge(frame, "CoreLeft", false, false, coreSize, glowSize);
        LayoutButtonNeonEdge(frame, "CoreRight", false, true, coreSize, glowSize);

        Color core = Color.Lerp(glow, Color.white, bright ? (upgrade ? 0.88f : 0.55f) : 0.2f);
        if (bright)
            core.a = 0.95f;
        else
        {
            glow.a *= 0.28f;
            core.a = 0.38f;
        }
        frame.gameObject.SetActive(true);
        PaintButtonNeon(frame, "GlowTop", RgbButtonGlowSprite(0), glow);
        PaintButtonNeon(frame, "GlowRight", RgbButtonGlowSprite(1), glow);
        PaintButtonNeon(frame, "GlowBottom", RgbButtonGlowSprite(2), glow);
        PaintButtonNeon(frame, "GlowLeft", RgbButtonGlowSprite(3), glow);
        PaintButtonNeon(frame, "CoreTop", null, core);
        PaintButtonNeon(frame, "CoreRight", null, core);
        PaintButtonNeon(frame, "CoreBottom", null, core);
        PaintButtonNeon(frame, "CoreLeft", null, core);
        frame.SetAsFirstSibling();
    }

    static void AddButtonNeonEdge(Transform parent, string name, bool horizontal, bool end, float thickness, float inset)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        LayoutButtonNeonEdge(obj.transform.parent, name, horizontal, end, thickness, inset);
    }

    static void LayoutButtonNeonEdge(Transform frame, string name, bool horizontal, bool end, float thickness, float inset)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        RectTransform rect = edge.GetComponent<RectTransform>();
        if (horizontal)
        {
            rect.anchorMin = new Vector2(0f, end ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, end ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, end ? 1f : 0f);
            rect.sizeDelta = new Vector2(-inset * 2f, thickness);
            rect.anchoredPosition = new Vector2(0f, end ? -inset : inset);
        }
        else
        {
            rect.anchorMin = new Vector2(end ? 1f : 0f, 0f);
            rect.anchorMax = new Vector2(end ? 1f : 0f, 1f);
            rect.pivot = new Vector2(end ? 1f : 0f, 0.5f);
            rect.sizeDelta = new Vector2(thickness, -inset * 2f);
            rect.anchoredPosition = new Vector2(end ? -inset : inset, 0f);
        }
    }

    static void PaintButtonNeon(Transform frame, string name, Sprite sprite, Color color)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        Image image = edge.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
    }

    // 0上 1右 2下 3左。白のぼかしにして、色はボタンの属性で乗せる。
    static Sprite RgbButtonGlowSprite(int edge)
    {
        if (edge < 0 || edge > 3)
            edge = 0;
        if (RgbButtonGlowSprites[edge] != null)
            return RgbButtonGlowSprites[edge];

        const int along = 24;
        const int across = 12;
        bool vertical = edge == 1 || edge == 3;
        int width = vertical ? across : along;
        int height = vertical ? along : across;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float outer;
                if (edge == 0)
                    outer = (y + 0.5f) / height;
                else if (edge == 1)
                    outer = (x + 0.5f) / width;
                else if (edge == 2)
                    outer = 1f - (y + 0.5f) / height;
                else
                    outer = 1f - (x + 0.5f) / width;
                float fade = 1f - outer;
                fade = fade * fade * (3f - 2f * fade);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, fade));
            }
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        RgbButtonGlowSprites[edge] = sprite;
        return sprite;
    }

    void StyleChemSliders(GameObject root)
    {
        if (root == null)
            return;
        Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
            StyleChemSlider(sliders[i]);
    }

    void StyleChemSlider(Slider slider, float glowBlur = 22f)
    {
        if (slider == null)
            return;
        int channel = SliderChannel(slider.name);
        if (channel < 0)
            return;

        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
        if (slider.handleRect != null)
            slider.handleRect.gameObject.SetActive(false);

        Transform background = slider.transform.Find("Background");
        Image backImage = background != null ? background.GetComponent<Image>() : null;
        if (backImage != null)
        {
            backImage.sprite = null;
            backImage.color = new Color(0.012f, 0.012f, 0.016f, 1f);
            backImage.type = Image.Type.Simple;
            Transform tube = background.Find("ChemTube");
            if (tube != null)
                Destroy(tube.gameObject);
        }

        if (slider.fillRect == null)
            return;
        Image fill = slider.fillRect.GetComponent<Image>();
        if (fill == null)
            return;
        fill.sprite = null;
        fill.type = Image.Type.Simple;
        fill.color = ChemLiquidColor(channel);
        fill.preserveAspect = false;
        Transform tip = slider.fillRect.Find("ChemTip");
        if (tip != null)
            Destroy(tip.gameObject);
        EnsureChemGlow(slider.fillRect, channel, glowBlur);
    }

    static int SliderChannel(string name)
    {
        if (string.IsNullOrEmpty(name))
            return -1;
        if (name.Contains("G"))
            return 1;
        if (name.Contains("B"))
            return 2;
        if (name.Contains("R"))
            return 0;
        return -1;
    }

    static readonly Sprite[] ChemGlowCornerSprites = new Sprite[4];

    static Color ChemGlowColor(int channel)
    {
        if (channel == 1)
            return new Color(0.2f, 0.9f, 0.26f, 1f);
        if (channel == 2)
            return new Color(0.2f, 0.46f, 1f, 1f);
        return new Color(1f, 0.2f, 0.14f, 1f);
    }

    static Color ChemLiquidColor(int channel)
    {
        Color color = Color.Lerp(ChemGlowColor(channel), Color.white, 0.62f);
        if (channel == 1)
            color = Color.Lerp(color, Color.black, 0.08f);
        color.a = 1f;
        return color;
    }

    static void EnsureChemGlow(RectTransform fill, int channel, float blur = 22f)
    {
        Color glow = ChemGlowColor(channel);
        glow.a = 0.85f;
        EnsureChemGlow(fill, glow, blur);
    }

    static void EnsureChemGlow(RectTransform fill, Color glow, float blur)
    {
        Transform frame = fill.Find("ChemGlow");
        if (frame == null)
        {
            GameObject root = new GameObject("ChemGlow", typeof(RectTransform));
            root.transform.SetParent(fill, false);
            frame = root.transform;
        }
        EnsureChemGlowPiece(frame, "GlowTop");
        EnsureChemGlowPiece(frame, "GlowBottom");
        EnsureChemGlowPiece(frame, "GlowLeft");
        EnsureChemGlowPiece(frame, "GlowRight");
        EnsureChemGlowPiece(frame, "CornerTL");
        EnsureChemGlowPiece(frame, "CornerTR");
        EnsureChemGlowPiece(frame, "CornerBR");
        EnsureChemGlowPiece(frame, "CornerBL");

        RectTransform rootRect = frame.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = new Vector2(-blur, -blur);
        rootRect.offsetMax = new Vector2(blur, blur);
        LayoutChemGlowEdge(frame, "GlowTop", true, true, blur);
        LayoutChemGlowEdge(frame, "GlowBottom", true, false, blur);
        LayoutChemGlowEdge(frame, "GlowLeft", false, false, blur);
        LayoutChemGlowEdge(frame, "GlowRight", false, true, blur);
        LayoutChemGlowCorner(frame, "CornerTL", 0, blur);
        LayoutChemGlowCorner(frame, "CornerTR", 1, blur);
        LayoutChemGlowCorner(frame, "CornerBR", 2, blur);
        LayoutChemGlowCorner(frame, "CornerBL", 3, blur);

        glow.a = 0.85f;
        PaintChemGlow(frame, glow);
    }

    const float PixelColorBlur = 11f;

    // 色面の外側だけを、ゲージと同じ幅でぼかす。隣と接する辺は広げない。
    static void ShowPixelColorHalo(Transform host, bool left = true, bool right = true)
    {
        RectTransform rect = host as RectTransform;
        if (rect == null)
            return;
        Image image = host.GetComponent<Image>();
        if (image == null)
            return;
        Color glow = image.color;
        glow.a = 0.85f;
        Transform frame = host.Find("ChemGlow");
        if (frame == null)
        {
            EnsureChemGlow(rect, glow, PixelColorBlur);
            frame = host.Find("ChemGlow");
            if (frame != null)
                frame.SetAsFirstSibling();
        }
        else
        {
            Transform top = frame.Find("GlowTop");
            Image sample = top != null ? top.GetComponent<Image>() : null;
            if (sample == null || sample.color != glow)
                PaintChemGlow(frame, glow);
        }
        if (frame != null)
            ClipPixelColorHalo(frame, left, right);
    }

    static void ClipPixelColorHalo(Transform frame, bool left, bool right)
    {
        SetHaloPiece(frame, "GlowLeft", left);
        SetHaloPiece(frame, "GlowRight", right);
        SetHaloPiece(frame, "GlowTop", true);
        SetHaloPiece(frame, "GlowBottom", true);
        SetHaloPiece(frame, "CornerTL", left);
        SetHaloPiece(frame, "CornerBL", left);
        SetHaloPiece(frame, "CornerTR", right);
        SetHaloPiece(frame, "CornerBR", right);
    }

    static void SetHaloPiece(Transform frame, string name, bool visible)
    {
        Transform piece = frame.Find(name);
        if (piece != null && piece.gameObject.activeSelf != visible)
            piece.gameObject.SetActive(visible);
    }

    static void PaintChemGlow(Transform frame, Color glow)
    {
        PaintButtonNeon(frame, "GlowTop", RgbButtonGlowSprite(0), glow);
        PaintButtonNeon(frame, "GlowRight", RgbButtonGlowSprite(1), glow);
        PaintButtonNeon(frame, "GlowBottom", RgbButtonGlowSprite(2), glow);
        PaintButtonNeon(frame, "GlowLeft", RgbButtonGlowSprite(3), glow);
        PaintButtonNeon(frame, "CornerTL", ChemGlowCornerSprite(0), glow);
        PaintButtonNeon(frame, "CornerTR", ChemGlowCornerSprite(1), glow);
        PaintButtonNeon(frame, "CornerBR", ChemGlowCornerSprite(2), glow);
        PaintButtonNeon(frame, "CornerBL", ChemGlowCornerSprite(3), glow);
    }

    static void EnsureChemGlowPiece(Transform frame, string name)
    {
        if (frame.Find(name) != null)
            return;
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(frame, false);
        obj.GetComponent<Image>().raycastTarget = false;
    }

    static void LayoutChemGlowEdge(Transform frame, string name, bool horizontal, bool end, float thickness)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        RectTransform rect = edge.GetComponent<RectTransform>();
        if (horizontal)
        {
            rect.anchorMin = new Vector2(0f, end ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, end ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, end ? 1f : 0f);
            rect.sizeDelta = new Vector2(-thickness * 2f, thickness);
            rect.anchoredPosition = Vector2.zero;
        }
        else
        {
            rect.anchorMin = new Vector2(end ? 1f : 0f, 0f);
            rect.anchorMax = new Vector2(end ? 1f : 0f, 1f);
            rect.pivot = new Vector2(end ? 1f : 0f, 0.5f);
            rect.sizeDelta = new Vector2(thickness, -thickness * 2f);
            rect.anchoredPosition = Vector2.zero;
        }
    }

    static void LayoutChemGlowCorner(Transform frame, string name, int corner, float size)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        bool right = corner == 1 || corner == 2;
        bool top = corner == 0 || corner == 1;
        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = Vector2.zero;
    }

    // 0左上 1右上 2右下 3左下。ゲージの角からの距離でぼかすので、辺と足しても明るくならない。
    static Sprite ChemGlowCornerSprite(int corner)
    {
        if (corner < 0 || corner > 3)
            corner = 0;
        if (ChemGlowCornerSprites[corner] != null)
            return ChemGlowCornerSprites[corner];

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size;
                float ny = (y + 0.5f) / size;
                float dx;
                float dy;
                if (corner == 0)
                {
                    dx = 1f - nx;
                    dy = ny;
                }
                else if (corner == 1)
                {
                    dx = nx;
                    dy = ny;
                }
                else if (corner == 2)
                {
                    dx = nx;
                    dy = 1f - ny;
                }
                else
                {
                    dx = 1f - nx;
                    dy = 1f - ny;
                }
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float t = 1f - Mathf.Clamp01(dist);
                float fade = t * t * (3f - 2f * t);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, fade));
            }
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        ChemGlowCornerSprites[corner] = sprite;
        return sprite;
    }

    public void ShowPanel(GameObject argPanel)
    {
        CanvasGroup PanelCanvasGroup = argPanel.GetComponent<CanvasGroup>();
        PanelCanvasGroup.alpha = 1;
        PanelCanvasGroup.interactable = true;
        PanelCanvasGroup.blocksRaycasts = true;
        if (argPanel == PanelSelectCharacter)
            argPanel.transform.SetAsLastSibling();
        GameAudio.BindAllButtons(argPanel.transform);
    }
    //パネルの非表示
    public void NotShowPanel(GameObject argPanel)
    {
        CanvasGroup PanelCanvasGroup = argPanel.GetComponent<CanvasGroup>();
        PanelCanvasGroup.alpha = 0;
        PanelCanvasGroup.interactable = false;
        PanelCanvasGroup.blocksRaycasts = false;
    }


    //グラフィックをデータと同期させる
    //RGB生産
    public void UpdateRGBProductionScene()
    {
        SyncRgbBaseUpgradeCosts();
        UpdateRGBProductionOneColor(CurR, MaxR, TextR, SliderR, IncreaseValueR, CostIncreaseValueRUp, TextIncreaseValueRLeft, TextIncreaseValueRRight, TextCostIncreaseValueRUp, SliderCostIncreaseValueRUp, ButtonIncreaseValueRUp, CostMaxRUp, TextCostMaxRUp, SliderCostMaxRUp, ButtonMaxRUp);
        UpdateRGBProductionOneColor(CurG, MaxG, TextG, SliderG, IncreaseValueG, CostIncreaseValueGUp, TextIncreaseValueGLeft, TextIncreaseValueGRight, TextCostIncreaseValueGUp, SliderCostIncreaseValueGUp, ButtonIncreaseValueGUp, CostMaxGUp, TextCostMaxGUp, SliderCostMaxGUp, ButtonMaxGUp);
        UpdateRGBProductionOneColor(CurB, MaxB, TextB, SliderB, IncreaseValueB, CostIncreaseValueBUp, TextIncreaseValueBLeft, TextIncreaseValueBRight, TextCostIncreaseValueBUp, SliderCostIncreaseValueBUp, ButtonIncreaseValueBUp, CostMaxBUp, TextCostMaxBUp, SliderCostMaxBUp, ButtonMaxBUp);
        UpdateRGBProductionHelpCharacter();
    }
    public void UpdateRGBProductionOneColor(ulong ColorValue, ulong MaxValue, Text TextColorValue, Slider SliderColorValue, ulong IncreaseValue, ulong CostIncreaseUp, Text TextIncreaseValueLeft, Text TextIncreaseValueRight, Text TextCostIncreaseValueUp, Slider SliderCostIncrease, Button ButtonIncreaseValueUp, ulong CostMaxValueUp, Text TextCostMaxValueUp, Slider SliderCostMaxValueUp, Button ButtonMaxValueUp)
    {
        UpdateRGBProductionSliderOneColor(TextColorValue, ColorValue, MaxValue, SliderColorValue, SliderCostIncrease, SliderCostMaxValueUp);

        // 表示は基礎×ブースト＋アカデミースキル。コストは基礎だけ。
        ulong shownTap = AddUlong(EffectiveRgbTap(IncreaseValue), EnhanceRgbTapBonus());
        TextIncreaseValueLeft.text = "+" + UiNumber.Format(shownTap);
        TextIncreaseValueRight.text = "+" + UiNumber.Format(shownTap);
        TextCostIncreaseValueUp.text = UiNumber.Format(CostIncreaseUp);
        SliderCostIncrease.maxValue = CostIncreaseUp;
        SliderCostIncrease.minValue = 0;
        SliderCostIncrease.value = ColorValue;
        if (ColorValue < CostIncreaseUp)
        {
            ButtonIncreaseValueUp.interactable = false;
        }
        else
        {
            ButtonIncreaseValueUp.interactable = true;
        }

        TextCostMaxValueUp.text = UiNumber.Format(CostMaxValueUp);
        SliderCostMaxValueUp.maxValue = CostMaxValueUp;
        SliderCostMaxValueUp.minValue = 0;
        SliderCostMaxValueUp.value = ColorValue;
        if (ColorValue < CostMaxValueUp)
        {
            ButtonMaxValueUp.interactable = false;
        }
        else
        {
            ButtonMaxValueUp.interactable = true;
        }
        StyleChromeButton(ButtonIncreaseValueUp);
        StyleChromeButton(ButtonMaxValueUp);
    }
    public void UpdateRGBProductionSliderOneColor(Text TextColorValue, ulong ColorValue, ulong MaxValue, Slider SliderColorValue, Slider SliderCostIncrease, Slider SliderCostMaxValueUp)
    {
        TextColorValue.text = UiNumber.Format(ColorValue) + " / " + UiNumber.Format(MaxValue);
        Color ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        if (TextColorValue.color != ink)
            TextColorValue.color = ink;
        StyleGaugeTextGlow(TextColorValue, SliderColorValue != null ? SliderChannel(SliderColorValue.name) : -1);
        SliderColorValue.maxValue = MaxValue;
        SliderColorValue.minValue = 0;
        SliderColorValue.value = ColorValue;

        SliderCostIncrease.value = ColorValue;
        SliderCostMaxValueUp.value = ColorValue;
    }

    public static void PaintChannelText(Text text, int channel)
    {
        if (text == null)
            return;
        text.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        StyleGaugeTextGlow(text, channel);
    }

    static void StyleGaugeTextGlow(Text text, int channel)
    {
        if (text == null || channel < 0)
            return;
        StyleGaugeTextGlow(text, ChemGlowColor(channel));
    }

    static void StyleGaugeTextGlow(Text text, Color color)
    {
        if (text == null)
            return;
        GaugeTextGlow glow = text.GetComponent<GaugeTextGlow>();
        if (glow == null)
            glow = text.gameObject.AddComponent<GaugeTextGlow>();
        color.a = 0.9f;
        if (glow.Glow == color && Mathf.Approximately(glow.Spread, 1.8f))
            return;
        glow.Glow = color;
        glow.Spread = 1.8f;
        text.SetVerticesDirty();
    }

    public void UpdateRGBProductionHelpCharacter()
    {
        PaintHelpWorker("ButtonRProductionHelpCharacter1", PersonIdHelpProductionR[1], CharactersIDHelpProductionR[1]);
        PaintHelpWorker("ButtonRProductionHelpCharacter2", PersonIdHelpProductionR[2], CharactersIDHelpProductionR[2]);
        PaintHelpWorker("ButtonRProductionHelpCharacter3", PersonIdHelpProductionR[3], CharactersIDHelpProductionR[3]);
        PaintHelpWorker("ButtonGProductionHelpCharacter1", PersonIdHelpProductionG[1], CharactersIDHelpProductionG[1]);
        PaintHelpWorker("ButtonGProductionHelpCharacter2", PersonIdHelpProductionG[2], CharactersIDHelpProductionG[2]);
        PaintHelpWorker("ButtonGProductionHelpCharacter3", PersonIdHelpProductionG[3], CharactersIDHelpProductionG[3]);
        PaintHelpWorker("ButtonBProductionHelpCharacter1", PersonIdHelpProductionB[1], CharactersIDHelpProductionB[1]);
        PaintHelpWorker("ButtonBProductionHelpCharacter2", PersonIdHelpProductionB[2], CharactersIDHelpProductionB[2]);
        PaintHelpWorker("ButtonBProductionHelpCharacter3", PersonIdHelpProductionB[3], CharactersIDHelpProductionB[3]);
    }

    void PaintHelpCharacter(Button button, uint id)
    {
        CharacterClass character = CharacterOf(id);
        ShowOwnedCharacter(button, character);
    }

    //ピクセル生産
    public void UpdatePixelProductionScene()
    {
        EnsureProductionSlotRows();
        EnsurePixelPanelBackground();
        CreatePixelListPixelProduction();

        for (int i = 1; i <= Slots.PixelSlots; i++)
        {
            UpdateCharacterPixelProduction(i);

            UpdatePixelColorPixelProduction(i);

            UpdateSliderPixelProduction(i);
            RefreshPixelWorkerLook(i);
        }
        ApplyPixelAlertTones();
    }

    void RefreshPixelWorkerLook(int index)
    {
        Button button = PixelWorkerButton(index);
        if (button == null)
            return;
        PixelWorkerFx fx = button.GetComponent<PixelWorkerFx>();
        if (!PixelWorkerAssigned(index))
        {
            if (fx != null)
                fx.Hide();
            return;
        }
        if (fx != null && fx.IsMoving)
        {
            fx.Show(PixelWorkerAuraColor(index), false, PixelWorkerBodyMoves(index));
            return;
        }
        PixelWorkerFx.Attach(button).Show(PixelWorkerAuraColor(index), false, PixelWorkerBodyMoves(index));
    }

    void SyncPixelWorkerMotion(int index, bool completed, bool advanced)
    {
        Button button = PixelWorkerButton(index);
        if (button == null)
            return;
        PixelWorkerFx fx = PixelWorkerFx.Attach(button);
        if (fx == null)
            return;
        if (!PixelWorkerAssigned(index))
        {
            fx.Hide();
            return;
        }
        bool moveBody = PixelWorkerBodyMoves(index);
        if (completed)
            fx.Burst(PixelWorkerBurstColor(index), PixelWorkerAuraColor(index), moveBody);
        else
            fx.Show(PixelWorkerAuraColor(index), advanced, moveBody);
    }

    void SyncCharacterWorkerMotion(int index, bool completed, bool working)
    {
        Button button = CharacterWorkerButton(index);
        if (button == null)
            return;
        CharacterWorkerFx fx = button.GetComponent<CharacterWorkerFx>();
        bool person = index >= 1 && index < PersonIdProductionCharacter.Length && PersonIdProductionCharacter[index] != 0;
        if (!button.gameObject.activeInHierarchy || !CharacterWorkerAssigned(index) || (!working && !completed))
        {
            if (fx != null)
                fx.Hide();
            return;
        }
        Color tint = CharacterWorkerTint(index);
        if (person)
        {
            if (completed)
                CharacterWorkerFx.Attach(button).Celebrate(tint, false);
            else if (fx != null)
                fx.Hide();
            return;
        }
        fx = CharacterWorkerFx.Attach(button);
        if (completed)
            fx.Celebrate(tint, true);
        else
            fx.Work(tint);
    }

    bool CharacterWorkerAssigned(int index)
    {
        if (index < 1 || index >= PersonIdProductionCharacter.Length)
            return false;
        if (PersonIdProductionCharacter[index] != 0)
            return PersonAt((int)PersonIdProductionCharacter[index]) != null;
        uint id = CharactersIDProductionCharacter[index];
        CharacterClass worker = id == 0 ? null : CharacterOf(id);
        return worker != null && worker.ID == id;
    }

    Color CharacterWorkerTint(int index)
    {
        CharacterClass produced = index >= 0 && index < CharactersIDProducedCharacter.Length
            ? CharacterOf(CharactersIDProducedCharacter[index])
            : null;
        Color color = RepresentativeColor(produced);
        color.a = 1f;
        return color;
    }

    Button CharacterWorkerButton(int index)
    {
        if (index < 1 || index > Constants.PRODUCTION_SLOT_MAX)
            return null;
        EnsureProductionUiCache();
        return _characterWorkerButtons[index];
    }

    bool PixelWorkerBodyMoves(int index)
    {
        return PersonIdProductionPixel[index] == 0;
    }

    Button PixelWorkerButton(int index)
    {
        if (index < 1 || index > Constants.PRODUCTION_SLOT_MAX)
            return null;
        EnsureProductionUiCache();
        return _pixelWorkerButtons[index];
    }

    bool PixelWorkerAssigned(int index)
    {
        if (index < 1)
            return false;
        if (PersonIdProductionPixel[index] != 0)
            return PersonAt((int)PersonIdProductionPixel[index]) != null;
        uint id = CharactersIDProductionPixel[index];
        CharacterClass worker = id == 0 ? null : CharacterOf(id);
        return worker != null && worker.ID == id;
    }

    Color PixelWorkerAuraColor(int index)
    {
        int channel = PixelWorkerAuraChannel(index);
        if (channel == 1)
            return new Color(0f, 1f, 0f, 1f);
        if (channel == 2)
            return new Color(0.18f, 0.25f, 1f, 1f);
        if (channel == 0)
            return new Color(1f, 0f, 0f, 1f);
        return new Color(0f, 0f, 0f, 0f);
    }

    // 今進んでいるRGB。0の色は飛ばす。全部終わりなら -1。
    int PixelWorkerAuraChannel(int index)
    {
        int pixelR = ColorByte(ColorProductionPixel[index].r);
        int pixelG = ColorByte(ColorProductionPixel[index].g);
        int pixelB = ColorByte(ColorProductionPixel[index].b);
        if (ProgressProductionPixel[index, 1] < pixelR)
            return 0;
        if (ProgressProductionPixel[index, 2] < pixelG)
            return 1;
        if (ProgressProductionPixel[index, 3] < pixelB)
            return 2;
        return -1;
    }

    Color PixelWorkerBurstColor(int index)
    {
        Color color = ColorProductionPixel[index];
        color.a = 1f;
        return color;
    }
    //RGB、ピクセル在庫、キャラ生産の消費数など、今出ている数値だけ書き直す。マスの作り直しはしない
    public void RefreshProductionFigures()
    {
        UpdateRGBProductionSliderOneColor(TextR, CurR, MaxR, SliderR, SliderCostIncreaseValueRUp, SliderCostMaxRUp);
        UpdateRGBProductionSliderOneColor(TextG, CurG, MaxG, SliderG, SliderCostIncreaseValueGUp, SliderCostMaxGUp);
        UpdateRGBProductionSliderOneColor(TextB, CurB, MaxB, SliderB, SliderCostIncreaseValueBUp, SliderCostMaxBUp);
        for (int i = 1; i <= Slots.PixelSlots; i++)
            UpdateSliderPixelProduction(i);
        RefreshPixelListCounts();
        UpdateProductionCharacterConsumeViews();
        RefreshPersonSkillBars();
    }

    void RefreshPersonSkillBars()
    {
        SyncNamedPersonSkillBar("ButtonRProductionHelpCharacter1");
        SyncNamedPersonSkillBar("ButtonRProductionHelpCharacter2");
        SyncNamedPersonSkillBar("ButtonRProductionHelpCharacter3");
        SyncNamedPersonSkillBar("ButtonGProductionHelpCharacter1");
        SyncNamedPersonSkillBar("ButtonGProductionHelpCharacter2");
        SyncNamedPersonSkillBar("ButtonGProductionHelpCharacter3");
        SyncNamedPersonSkillBar("ButtonBProductionHelpCharacter1");
        SyncNamedPersonSkillBar("ButtonBProductionHelpCharacter2");
        SyncNamedPersonSkillBar("ButtonBProductionHelpCharacter3");
        EnsureProductionUiCache();
        for (int i = 1; i <= Slots.PixelSlots; i++)
        {
            if (i > Constants.PRODUCTION_SLOT_MAX)
                break;
            Button button = _pixelSkillBarButtons[i];
            if (button == null)
                continue;
            SyncPersonSkillBar(button);
        }
        for (int i = 1; i <= Slots.CharacterSlots; i++)
            SyncNamedPersonSkillBar("ButtonCharacterProductionCharacter" + i.ToString("00"));
    }

    void SyncNamedPersonSkillBar(string buttonName)
    {
        ForEachNamedButton(buttonName, SyncPersonSkillBar);
    }

    void SyncPersonSkillBar(Button button)
    {
        if (button == null)
            return;
        string name = button.name;
        PersonClass person = null;
        int level = 1;
        long exp = 0;
        double exponent = PersonBalance != null ? PersonBalance.RgbExpExponent : 1.7;
        bool pixelSkill = false;
        bool characterSkill = false;

        if (name.Contains("RProductionHelpCharacter") || name.Contains("GProductionHelpCharacter") || name.Contains("BProductionHelpCharacter"))
        {
            int index;
            if (!int.TryParse(name.Substring(name.Length - 1, 1), out index))
                return;
            int channel = name.Contains("GProductionHelpCharacter") ? 1 : name.Contains("BProductionHelpCharacter") ? 2 : 0;
            uint[] people = channel == 0 ? PersonIdHelpProductionR : channel == 1 ? PersonIdHelpProductionG : PersonIdHelpProductionB;
            if (index < 1 || index >= people.Length)
                return;
            person = PersonAt((int)people[index]);
            if (person != null)
            {
                level = person.RgbLevel[channel];
                exp = person.RgbExp[channel];
                exponent = PersonBalance != null ? PersonBalance.RgbExpExponent : 1.7;
            }
        }
        else if (name.Contains("ButtonPixelProductionCharacter"))
        {
            int index = PixelProductionIndex(button);
            if (index < 1 || index >= PersonIdProductionPixel.Length)
                return;
            person = PersonAt((int)PersonIdProductionPixel[index]);
            if (person != null)
            {
                level = person.PixelLevel;
                exp = person.PixelExp;
                exponent = PersonBalance != null ? PersonBalance.PixelExpExponent : 1.6;
                pixelSkill = true;
            }
        }
        else if (name.Contains("ButtonCharacterProductionCharacter"))
        {
            int index;
            index = ProductionSlotIndex(name);
            if (index < 1)
                return;
            if (index < 1 || index >= PersonIdProductionCharacter.Length)
                return;
            person = PersonAt((int)PersonIdProductionCharacter[index]);
            if (person != null)
            {
                level = person.CharacterLevel;
                exp = person.CharacterExp;
                exponent = PersonBalance != null ? PersonBalance.CharacterExpExponent : 1.5;
                characterSkill = true;
            }
        }
        else
            return;

        if (person == null)
        {
            PersonSkillBar.Hide(button);
            return;
        }
        if (level < 1)
            level = 1;
        int expBaseMultiplier = 1;
        if (pixelSkill)
            expBaseMultiplier = PersonBalance != null ? PersonBalance.PixelExpBaseMultiplier : 3;
        else if (characterSkill)
            expBaseMultiplier = PersonBalance != null ? PersonBalance.CharacterExpBaseMultiplier : 8;
        long need = PersonFormulas.ExpToNext(level, exponent, PersonBalance, expBaseMultiplier);
        PersonSkillBar.Show(button, level, exp, need);
    }

    public static int ProductionSlotIndex(string name)
    {
        if (string.IsNullOrEmpty(name))
            return -1;
        int start = name.Length;
        while (start > 0 && name[start - 1] >= '0' && name[start - 1] <= '9')
            start--;
        if (start == name.Length)
            return -1;
        int index;
        if (!int.TryParse(name.Substring(start), out index))
            return -1;
        return index;
    }

    static int PixelProductionIndex(Button button)
    {
        if (button == null)
            return 0;
        int index = ProductionSlotIndex(button.name);
        if (index >= 1)
            return index;
        Transform parent = button.transform.parent;
        if (parent == null)
            return 0;
        index = ProductionSlotIndex(parent.name);
        return index >= 1 ? index : 0;
    }

    void RefreshPixelListCounts()
    {
        GameObject content = GameObject.Find("ContentPixelList");
        if (content == null || _pixels == null)
            return;
        for (int i = 0; i < content.transform.childCount; i++)
        {
            Text[] texts = content.transform.GetChild(i).GetComponentsInChildren<Text>();
            if (texts.Length < 6)
                continue;
            int r;
            int g;
            int b;
            if (!int.TryParse(texts[0].text, out r) || !int.TryParse(texts[2].text, out g) || !int.TryParse(texts[4].text, out b))
                continue;
            if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
                continue;
            string count = _pixels.Get(r, g, b).ToString();
            if (texts[5].text != count)
                texts[5].text = count;
        }
    }

    public void CreatePixelListPixelProduction()
    {
        StylePixelListShell();

        // ページ指定部分
        ShowPagePixelListPixelProduction(GameObject.Find("PrefabPixelListPageR"));
        ShowPagePixelListPixelProduction(GameObject.Find("PrefabPixelListPageG"));
        ShowPagePixelListPixelProduction(GameObject.Find("PrefabPixelListPageB"));

        GameObject GameObjectContentPixelList = GameObject.Find("ContentPixelList");

        // PixelListの生成
        GameObject[,] ArrayShowPixelColorAndNum = new GameObject[GameConfig.GRADATION_LEVELS, GameConfig.GRADATION_LEVELS];

        int rowNum = 3;
        int colNum = 3;

        // ★修正ポイント1：1階調あたりの「色幅」を計算する
        // GRADATION_LEVELSが 16 の時は 256 / 16 = 16 刻み
        // GRADATION_LEVELSが  8 の時は 256 /  8 = 32 刻み に自動的になります
        int colorStep = 256 / GameConfig.GRADATION_LEVELS;

        int B = PixelListPage[3];

        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("PixelList");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ContentPixelList"))
            {
                // 最後のページかどうかに関わらず、横に3個並べたい場合は常に「3」にする
                gameObject.GetComponent<GridLayoutGroup>().constraintCount = 3;
            }
        }

        ClearPixelListPixelProduction();

        for (int G = (PixelListPage[2] * rowNum); G < (PixelListPage[2] * rowNum) + rowNum; G++)
        {
            for (int R = (PixelListPage[1] * colNum); R < (PixelListPage[1] * colNum) + colNum; R++)
            {
                // ★修正ポイント3：cullNum ではなく、計算した色幅（colorStep）を掛ける
                int RColor = R * colorStep;
                int GColor = G * colorStep;
                int BColor = B * colorStep;
                // 256を超えないように255に丸める処理（元のロジックを維持）
                if (GameConfig.GRADATION_LEVELS != 1)
                {
                    if (RColor >= 256) RColor = 255;
                    if (GColor >= 256) GColor = 255;
                    if (BColor >= 256) BColor = 255;
                }

                // 255を超えた色をスキップするのではなく、255のマスとして生成して表示させる
                if (RColor > 255 && RColor - colorStep >= 255) continue;
                if (GColor > 255 && GColor - colorStep >= 255) continue;

                // プレハブのインスタンス化
                ArrayShowPixelColorAndNum[R % colNum, G % rowNum] = Instantiate((GameObject)Resources.Load("PrefabShowPixelColorAndNum"), GameObjectContentPixelList.transform) as GameObject;

                ArrayShowPixelColorAndNum[R % colNum, G % rowNum].GetComponentsInChildren<Image>()[1].color = new Color(RColor / 255f, GColor / 255f, BColor / 255f, 1.0f);
                ArrayShowPixelColorAndNum[R % colNum, G % rowNum].GetComponentsInChildren<Text>()[0].text = RColor.ToString();
                ArrayShowPixelColorAndNum[R % colNum, G % rowNum].GetComponentsInChildren<Text>()[2].text = GColor.ToString();
                ArrayShowPixelColorAndNum[R % colNum, G % rowNum].GetComponentsInChildren<Text>()[4].text = BColor.ToString();
                ArrayShowPixelColorAndNum[R % colNum, G % rowNum].GetComponentsInChildren<Text>()[5].text = _pixels.Get(RColor, GColor, BColor).ToString();
                StylePixelListCard(ArrayShowPixelColorAndNum[R % colNum, G % rowNum]);
            }

        }

    }


    public void ShowPagePixelListPixelProduction(GameObject argPrefabPixelListPageRGB)
    {
        if (argPrefabPixelListPageRGB == null)
            return;
        StylePixelListPage(argPrefabPixelListPageRGB);
        // 1ステップあたりの「色幅」を計算（8階調なら32刻み）
        int colorStep = 256 / GameConfig.GRADATION_LEVELS;

        // ★修正：-1 を削除し、割り算の切り上げ（CeilToInt）で純粋な最大ページ数を割り出す
        // 8階調のとき：Bは最大「7ページ」(0～7の8段階) になるようにします
        int maxPageR = Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3f) - 1;
        int maxPageG = Mathf.CeilToInt(GameConfig.GRADATION_LEVELS / 3f) - 1;
        int maxPageB = GameConfig.GRADATION_LEVELS; // 👈 ここは 0 から数えるので -1 で合っていますが、前後の条件を調整します


        if (argPrefabPixelListPageRGB.name == "PrefabPixelListPageR")
        {
            int currentPage = PixelListPage[1];
            // ラベルテキストの計算（colorStep を基準にする）
            int minVal = currentPage * colorStep * 3;
            int maxVal = (currentPage * colorStep * 3) + (colorStep * 2);
            if (maxVal > 255) maxVal = 255;

            argPrefabPixelListPageRGB.GetComponentsInChildren<Text>()[2].text = minVal.ToString() + " ～ " + maxVal.ToString();

            // ボタンの有効・無効化（動的に計算した maxPageR を使う）
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[0].interactable = (currentPage > 0);
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[1].interactable = (currentPage < maxPageR);

            argPrefabPixelListPageRGB.GetComponentsInChildren<Slider>()[0].value = currentPage;

        }
        else
        if (argPrefabPixelListPageRGB.name == "PrefabPixelListPageG")
        {
            int currentPage = PixelListPage[2];
            // ラベルテキストの計算
            int minVal = currentPage * colorStep * 3;
            int maxVal = (currentPage * colorStep * 3) + (colorStep * 2);
            if (maxVal > 255) maxVal = 255;

            argPrefabPixelListPageRGB.GetComponentsInChildren<Text>()[2].text = minVal.ToString() + " ～ " + maxVal.ToString();

            // ボタンの有効・無効化（動的に計算した maxPageG を使う）
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[0].interactable = (currentPage > 0);
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[1].interactable = (currentPage < maxPageG);

            argPrefabPixelListPageRGB.GetComponentsInChildren<Slider>()[0].value = currentPage;

        }
        else
        if (argPrefabPixelListPageRGB.name == "PrefabPixelListPageB")
        {
            int currentPage = PixelListPage[3];
            // Bは範囲ではなく単一の数値を表示（255を超えないように丸める）
            int val = currentPage * colorStep;
            if (val > 255) val = 255;

            argPrefabPixelListPageRGB.GetComponentsInChildren<Text>()[2].text = val.ToString();

            // ボタンの有効・無効化（動的に計算した maxPageB を使う）
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[0].interactable = (currentPage > 0);
            argPrefabPixelListPageRGB.GetComponentsInChildren<Button>()[1].interactable = (currentPage < maxPageB);

            argPrefabPixelListPageRGB.GetComponentsInChildren<Slider>()[0].value = currentPage;

        }

    }

    static readonly Color PixelListFrame = new Color(0.55f, 0.58f, 0.64f, 0.9f);

    // 一覧の下地を黒にして、範囲が分かる枠だけ残す。
    void StylePixelListShell()
    {
        GameObject panel = GameObject.Find("PanelPixelList");
        if (panel == null)
            return;
        PaintPixelListPlate(panel);
        FitPixelListColumns();
        for (int i = 0; i < panel.transform.childCount; i++)
        {
            Transform child = panel.transform.GetChild(i);
            if (!child.name.Contains("Scroll"))
                continue;
            Image scrollImage = child.GetComponent<Image>();
            if (scrollImage != null)
                scrollImage.color = new Color(0f, 0f, 0f, 0f);
            Transform viewport = child.Find("Viewport");
            if (viewport == null)
                continue;
            Image viewImage = viewport.GetComponent<Image>();
            if (viewImage != null && viewport.GetComponent<Mask>() == null)
                viewImage.color = Color.black;
        }
    }

    // 色の3列と、下のページ操作を同じ幅で中央に揃える。
    void FitPixelListColumns()
    {
        GameObject contentObject = GameObject.Find("ContentPixelList");
        if (contentObject == null)
            return;
        RectTransform content = contentObject.transform as RectTransform;
        RectTransform viewport = content.parent as RectTransform;
        float width = viewport != null ? viewport.rect.width : 0f;
        if (width < 100f)
        {
            GameObject scroll = GameObject.Find("ScrollViewPixelList");
            RectTransform scrollRect = scroll != null ? scroll.transform as RectTransform : null;
            if (scrollRect != null)
                width = scrollRect.rect.width > 100f ? scrollRect.rect.width : scrollRect.sizeDelta.x;
        }
        if (width < 100f)
            width = 1060f;

        const int columns = 3;
        const float gap = 25f;
        float cell = 325f;
        float span = cell * columns + gap * (columns - 1);
        if (span > width)
        {
            cell = (width - gap * (columns - 1)) / columns;
            span = cell * columns + gap * (columns - 1);
        }

        GridLayoutGroup grid = contentObject.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.padding.left = 0;
            grid.padding.right = 0;
            grid.spacing = new Vector2(gap, grid.spacing.y);
            grid.cellSize = new Vector2(cell, grid.cellSize.y);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
        }

        ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
        if (fitter != null)
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        content.anchorMin = new Vector2(0.5f, 1f);
        content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = new Vector2(0f, 0f);
        content.sizeDelta = new Vector2(span, content.sizeDelta.y);

        string[] names = { "PrefabPixelListPageR", "PrefabPixelListPageG", "PrefabPixelListPageB" };
        for (int i = 0; i < columns; i++)
        {
            GameObject page = GameObject.Find(names[i]);
            if (page == null)
                continue;
            RectTransform rect = page.transform as RectTransform;
            float x = -span * 0.5f + cell * 0.5f + i * (cell + gap);
            rect.sizeDelta = new Vector2(cell, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }
    }

    void StylePixelListPage(GameObject page)
    {
        PaintPixelListPlate(page);
        int channel = 0;
        if (page.name.Contains("PageB"))
            channel = 2;
        else if (page.name.Contains("PageG"))
            channel = 1;

        Button[] buttons = page.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            StyleChromeButton(buttons[i], channel);

        Slider[] sliders = page.GetComponentsInChildren<Slider>(true);
        for (int i = 0; i < sliders.Length; i++)
            StylePixelListSlider(sliders[i], channel);

        Transform label = page.transform.Find("TextCurShowRGB");
        Text text = label != null ? label.GetComponent<Text>() : null;
        StylePixelListNumber(text, channel);
    }

    static void StylePixelListSlider(Slider slider, int channel)
    {
        if (slider == null)
            return;
        Transform background = slider.transform.Find("Background");
        Image backImage = background != null ? background.GetComponent<Image>() : null;
        if (backImage != null)
            backImage.color = new Color(0.02f, 0.02f, 0.02f, 1f);
        if (slider.fillRect == null)
            return;
        Image fill = slider.fillRect.GetComponent<Image>();
        if (fill != null)
            fill.color = ChemGlowColor(channel);
    }

    public static void StyleColorChip(Image chip)
    {
        if (chip == null)
            return;
        Sprite frame = PixelColorFrameSprite(null);
        if (frame != null && (chip.sprite != frame || chip.type != Image.Type.Sliced))
        {
            chip.sprite = frame;
            chip.type = Image.Type.Sliced;
        }
        ShowPixelColorHalo(chip.transform);
        ApplyPixelColorInkFrame(chip.transform, PixelColorInk(chip.color));
    }

    void StylePixelListCard(GameObject card)
    {
        if (card == null)
            return;

        int id = card.GetInstanceID();
        PixelListCardStyle cached;
        if (_pixelListCardStyles.TryGetValue(id, out cached) && cached.Card == card && cached.Chip != null)
        {
            if (cached.Color == cached.Chip.color)
                return;
            ShowPixelColorHalo(cached.Chip.transform);
            ApplyPixelColorInkFrame(cached.Chip.transform, PixelColorInk(cached.Chip.color));
            cached.Color = cached.Chip.color;
            _pixelListCardStyles[id] = cached;
            return;
        }

        PaintPixelListPlate(card);
        Transform swatch = card.transform.Find("ImagePixelColor");
        if (swatch == null)
            return;
        Image chip = swatch.GetComponent<Image>();
        if (chip == null)
            return;
        Sprite frame = PixelColorFrameSprite(null);
        if (frame != null && (chip.sprite != frame || chip.type != Image.Type.Sliced))
        {
            chip.sprite = frame;
            chip.type = Image.Type.Sliced;
        }
        ShowPixelColorHalo(swatch);
        ApplyPixelColorInkFrame(swatch, PixelColorInk(chip.color));
        StylePixelListNumber(FindPixelListText(card.transform, "TextPixelNumR"), 0);
        StylePixelListNumber(FindPixelListText(card.transform, "TextPixelNumG"), 1);
        StylePixelListNumber(FindPixelListText(card.transform, "TextPixelNumB"), 2);
        StylePixelListNumber(FindPixelListText(card.transform, "TextPixelNum"), -1);

        PrunePixelListCardStyles();
        cached.Card = card;
        cached.Chip = chip;
        cached.Color = chip.color;
        _pixelListCardStyles[id] = cached;
    }

    void PrunePixelListCardStyles()
    {
        if (_pixelListCardStyles.Count == 0)
            return;
        List<int> dead = null;
        foreach (KeyValuePair<int, PixelListCardStyle> pair in _pixelListCardStyles)
        {
            if (pair.Value.Card != null && pair.Value.Chip != null)
                continue;
            if (dead == null)
                dead = new List<int>();
            dead.Add(pair.Key);
        }
        if (dead == null)
            return;
        for (int i = 0; i < dead.Count; i++)
            _pixelListCardStyles.Remove(dead[i]);
    }

    static Text FindPixelListText(Transform card, string name)
    {
        Transform found = card.Find(name);
        return found != null ? found.GetComponent<Text>() : null;
    }

    static void StylePixelListNumber(Text text, int channel)
    {
        if (text == null)
            return;
        text.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        if (channel >= 0)
            StyleGaugeTextGlow(text, channel);
        else
            StyleGaugeTextGlow(text, new Color(0.78f, 0.82f, 0.88f, 1f));
    }

    static void PaintPixelListPlate(GameObject plate)
    {
        if (plate == null)
            return;
        Image image = plate.GetComponent<Image>();
        if (image == null)
            return;
        image.color = Color.black;
        if (plate.transform.Find("NeonFrame") == null)
            EnsureButtonNeon(plate.transform, PixelListFrame, true, false);
    }

    public void ClearPixelListPixelProduction()
    {
        GameObject GameObjectContentPixelList = GameObject.Find("ContentPixelList");

        //PixelListの削除
        foreach (Transform child in GameObjectContentPixelList.transform)
        {
            Destroy(child.gameObject);
        }
    }
    GameObject PixelProductionRow(int argIndex)
    {
        if (argIndex < 1 || argIndex > Constants.PRODUCTION_SLOT_MAX)
            return null;
        EnsureProductionUiCache();
        return _pixelProductionRows[argIndex];
    }

    public void UpdateCharacterPixelProduction(int argIndex)
    {
        if (argIndex < 1 || argIndex > Constants.PRODUCTION_SLOT_MAX)
            return;
        EnsureProductionUiCache();
        List<GameObject> rows = _pixelProductionRowMatches[argIndex];
        if (rows == null)
            return;
        for (int i = 0; i < rows.Count; i++)
        {
            GameObject content = rows[i];
            if (content == null)
                continue;
            PaintPixelProductionCharacter(content, argIndex);
        }
    }

    void PaintPixelProductionCharacter(GameObject content, int argIndex)
    {
        Button[] buttons = content.GetComponentsInChildren<Button>();
        if (buttons.Length == 0)
            return;
        Button pixelButton = buttons[0];
        CharacterClass pixelCharacter = PersonIdProductionPixel[argIndex] != 0 ? null : ImportedCharacters.FindAny(CharactersAll, CharactersIDProductionPixel[argIndex]);
        if (PersonIdProductionPixel[argIndex] != 0)
            ShowWorkerPerson(pixelButton, PersonAt((int)PersonIdProductionPixel[argIndex]));
        else if (pixelCharacter == null || pixelCharacter.ImagePath == null)
            ClearWorkerFace(pixelButton, "+");
        else
            ShowOwnedCharacter(pixelButton, pixelCharacter);
        SyncPersonSkillBar(pixelButton);
    }
    public void UpdatePixelColorPixelProduction(int argIndex)
    {
        GameObject Content = PixelProductionRow(argIndex);
        if (Content == null)
            return;

        //ピクセルカラー
        Content.GetComponentsInChildren<Button>()[1].image.color
            = new Color(ColorProductionPixel[argIndex].r, ColorProductionPixel[argIndex].g, ColorProductionPixel[argIndex].b);
        Content.GetComponentsInChildren<Button>()[1].image.GetComponentInChildren<Text>().text
            = "#" + (ColorByte(ColorProductionPixel[argIndex].r)).ToString("X2") + (ColorByte(ColorProductionPixel[argIndex].g)).ToString("X2") + (ColorByte(ColorProductionPixel[argIndex].b)).ToString("X2");

        Button colorButton = Content.GetComponentsInChildren<Button>()[1];
        bool targetsOpen = IsMainFeatureOpen(MainFeature.PixelTargets);
        ColorBlock colors = colorButton.colors;
        colors.disabledColor = Color.white;
        colorButton.colors = colors;
        colorButton.interactable = targetsOpen;

        Color ink = PixelColorInk(colorButton.image.color);
        Text colorCode = colorButton.image.GetComponentInChildren<Text>();
        if (colorCode != null)
            colorCode.color = ink;
        ShowPixelColorHalo(colorButton.transform);
        ApplyPixelColorInkFrame(colorButton.transform, ink);

        //RGB値の表示
        uint pixelCount = PixelYield(argIndex);

        Transform colorPanel = Content.transform.Find("PanelImagePixelColor");
        SetPixelChannelLine(colorPanel, "ImagePixelColorR", "R", ColorProductionPixel[argIndex].r, pixelCount);
        SetPixelChannelLine(colorPanel, "ImagePixelColorG", "G", ColorProductionPixel[argIndex].g, pixelCount);
        SetPixelChannelLine(colorPanel, "ImagePixelColorB", "B", ColorProductionPixel[argIndex].b, pixelCount);
        SetPixelStockLabel(Content, argIndex);
        ApplyPixelAlertTone(argIndex);
    }

    //色ボタンの下に、今の在庫と、この生産が1回終わったあとの在庫を出す
    void SetPixelStockLabel(GameObject content, int argIndex)
    {
        Transform colorButton = FindPixelColorButton(content.transform, argIndex);
        if (colorButton == null)
            return;

        Transform labelTransform = content.transform.Find("TextPixelStock");
        Text label = labelTransform != null ? labelTransform.GetComponent<Text>() : CreatePixelStockLabel(content.transform, colorButton);
        if (label == null)
            return;

        int r = ColorByte(ColorProductionPixel[argIndex].r);
        int g = ColorByte(ColorProductionPixel[argIndex].g);
        int b = ColorByte(ColorProductionPixel[argIndex].b);
        if (r < 0) r = 0;
        if (g < 0) g = 0;
        if (b < 0) b = 0;
        if (r > 255) r = 255;
        if (g > 255) g = 255;
        if (b > 255) b = 255;

        ulong stock = _pixels.Get(r, g, b);
        uint add = PixelYield(argIndex);
        ulong after = stock > ulong.MaxValue - add ? ulong.MaxValue : stock + add;
        label.text = "在庫 " + stock.ToString() + " → " + after.ToString();
        Color ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        if (label.color != ink)
            label.color = ink;
    }

    // ピクセル生産の下地を黒にする。行の半透明の白も、黒の上だと灰色に残る。
    void EnsurePixelPanelBackground()
    {
        PaintImageBlack(PanelPixelProduction);
        PaintImageBlack(GameObject.Find("PanelPixelProductionList"));
        Transform list = PanelPixelProduction != null ? PanelPixelProduction.transform.Find("PanelPixelProductionList") : null;
        Transform scroll = list != null ? list.Find("Scroll View") : null;
        if (scroll != null)
            PaintImageBlack(scroll.gameObject);

        GameObject content = GameObject.Find("ContentPixelProductionList");
        if (content == null)
            return;
        for (int i = 0; i < content.transform.childCount; i++)
        {
            Transform row = content.transform.GetChild(i);
            if (!row.name.StartsWith("PrefabOnePixelProduction", StringComparison.Ordinal))
                continue;
            PaintImageBlack(row.gameObject);
            Transform colorPanel = row.Find("PanelImagePixelColor");
            Image colorImage = colorPanel != null ? colorPanel.GetComponent<Image>() : null;
            if (colorImage != null)
                colorImage.color = new Color(0f, 0f, 0f, 0f);
        }
    }

    static void PaintImageBlack(GameObject obj)
    {
        if (obj == null)
            return;
        Image image = obj.GetComponent<Image>();
        if (image == null)
            return;
        image.color = Color.black;
    }

    static Transform FindPixelColorButton(Transform content, int argIndex)
    {
        Transform button = content.Find("ButtonPixelProductionPixelColor" + argIndex.ToString("00"));
        if (button != null)
            return button;
        button = content.Find("ButtonPixelProductionPixelColor");
        if (button != null)
            return button;

        for (int i = 0; i < content.childCount; i++)
        {
            Transform child = content.GetChild(i);
            if (child.name.StartsWith("ButtonPixelProductionPixelColor"))
                return child;
        }
        return null;
    }

    static Text CreatePixelStockLabel(Transform content, Transform colorButton)
    {
        return CreateUnderButtonLabel(content, colorButton, "TextPixelStock");
    }

    static Text CreateUnderButtonLabel(Transform content, Transform anchor, string objectName)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform));
        labelObject.transform.SetParent(content, false);

        RectTransform buttonRect = anchor as RectTransform;
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = buttonRect.anchorMin;
        rect.anchorMax = buttonRect.anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        float height = buttonRect.rect.height;
        if (height <= 0f)
            height = buttonRect.sizeDelta.y;
        float halfHeight = height * buttonRect.pivot.y;
        rect.anchoredPosition = new Vector2(buttonRect.anchoredPosition.x, buttonRect.anchoredPosition.y - halfHeight - 2f);
        rect.sizeDelta = new Vector2(Mathf.Max(buttonRect.rect.width, 160f), 36f);
        rect.SetAsLastSibling();

        Text source = anchor.GetComponentInChildren<Text>();
        Text label = labelObject.AddComponent<Text>();
        label.font = source != null && source.font != null
            ? source.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 16;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = 18;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }

    static void SetPixelChannelLine(Transform colorPanel, string imageName, string channel, float color01, uint pixelCount)
    {
        if (colorPanel == null)
            return;
        Transform image = colorPanel.Find(imageName);
        if (image == null)
            return;
        Text text = image.GetComponent<Image>().GetComponentInChildren<Text>();
        if (text == null)
            return;

        Image chip = image.GetComponent<Image>();
        if (chip == null)
            return;
        if (imageName == "ImagePixelColorG")
        {
            Color green = new Color(0f, 0.82f, 0f, 1f);
            if (chip.color != green)
                chip.color = green;
        }
        if (imageName == "ImagePixelColorB")
        {
            Color blue = new Color(0.12f, 0.16f, 1f, 1f);
            if (chip.color != blue)
                chip.color = blue;
        }
        Sprite frame = PixelColorFrameSprite(colorPanel.parent);
        if (frame != null && (chip.sprite != frame || chip.type != Image.Type.Sliced))
        {
            chip.sprite = frame;
            chip.type = Image.Type.Sliced;
        }

        string next = PixelChannelLineText(channel, color01, pixelCount);
        if (text.text != next)
            text.text = next;
        ShowPixelColorHalo(image, imageName != "ImagePixelColorG" && imageName != "ImagePixelColorB", imageName != "ImagePixelColorR" && imageName != "ImagePixelColorG");
    }

    // レベルアップで生産数が変わったとき、×px の式だけ書き直す。枠や色はそのまま。
    static void RefreshPixelChannelYield(Transform colorPanel, string imageName, string channel, float color01, uint pixelCount)
    {
        if (colorPanel == null)
            return;
        Transform image = colorPanel.Find(imageName);
        if (image == null)
            return;
        Text text = image.GetComponent<Image>().GetComponentInChildren<Text>();
        if (text == null)
            return;
        string next = PixelChannelLineText(channel, color01, pixelCount);
        if (text.text != next)
            text.text = next;
    }

    static string PixelChannelLineText(string channel, float color01, uint pixelCount)
    {
        int value = ColorByte(color01);
        long total = (long)value * pixelCount;
        return channel + " " + value.ToString() + "\n"
            + "× " + UiNumber.Format(pixelCount) + " px\n"
            + "= " + UiNumber.Format(total);
    }

    static Sprite _pixelColorFrame;
    static Sprite _pixelInkFrame;

    // 色コードの文字と同じ。平均が暗いときは白、明るいときは黒。
    static Color PixelColorInk(Color color)
    {
        if ((color.r + color.g + color.b) / 3f < 0.5f)
            return Color.white;
        return Color.black;
    }

    static void ApplyPixelColorInkFrame(Transform host, Color ink)
    {
        if (host == null)
            return;
        Transform existing = host.Find("ColorInkFrame");
        Image frame = existing != null ? existing.GetComponent<Image>() : null;
        if (frame == null)
        {
            GameObject obj = new GameObject("ColorInkFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(host, false);
            frame = obj.GetComponent<Image>();
            frame.raycastTarget = false;
            frame.sprite = PixelInkFrameSprite();
            frame.type = Image.Type.Sliced;
            RectTransform rect = frame.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        if (frame.color != ink)
            frame.color = ink;
        frame.transform.SetAsLastSibling();
        Text label = host.GetComponentInChildren<Text>();
        if (label != null)
            label.transform.SetAsLastSibling();
    }

    static Sprite PixelInkFrameSprite()
    {
        if (_pixelInkFrame != null)
            return _pixelInkFrame;
        const int size = 16;
        const int border = 3;
        Color32[] pixels = new Color32[size * size];
        Color32 line = new Color32(255, 255, 255, 255);
        Color32 clear = new Color32(255, 255, 255, 0);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x < border || y < border || x >= size - border || y >= size - border;
                pixels[y * size + x] = edge ? line : clear;
            }
        }
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        _pixelInkFrame = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        _pixelInkFrame.hideFlags = HideFlags.HideAndDontSave;
        return _pixelInkFrame;
    }

    // 対象カラーのボタンと同じ枠。縁の黒い線は、このスプライトの枠。
    static Sprite PixelColorFrameSprite(Transform row)
    {
        if (_pixelColorFrame != null)
            return _pixelColorFrame;
        if (row != null)
        {
            for (int i = 0; i < row.childCount; i++)
            {
                Transform child = row.GetChild(i);
                if (!child.name.StartsWith("ButtonPixelProductionPixelColor", StringComparison.Ordinal))
                    continue;
                Image image = child.GetComponent<Image>();
                if (image != null && image.sprite != null)
                {
                    _pixelColorFrame = image.sprite;
                    return _pixelColorFrame;
                }
            }
        }
        _pixelColorFrame = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        return _pixelColorFrame;
    }

    public void UpdateSliderPixelProduction(int argIndex)
    {
        GameObject Content = PixelProductionRow(argIndex);
        if (Content == null)
            return;

        Transform colorPanel = Content.transform.Find("PanelImagePixelColor");
        ApplyPixelChannelGauge(colorPanel, "SliderPixelColorR", ProgressProductionPixel[argIndex, 1], ColorByte(ColorProductionPixel[argIndex].r));
        ApplyPixelChannelGauge(colorPanel, "SliderPixelColorG", ProgressProductionPixel[argIndex, 2], ColorByte(ColorProductionPixel[argIndex].g));
        ApplyPixelChannelGauge(colorPanel, "SliderPixelColorB", ProgressProductionPixel[argIndex, 3], ColorByte(ColorProductionPixel[argIndex].b));
        uint pixelCount = PixelYield(argIndex);
        RefreshPixelChannelYield(colorPanel, "ImagePixelColorR", "R", ColorProductionPixel[argIndex].r, pixelCount);
        RefreshPixelChannelYield(colorPanel, "ImagePixelColorG", "G", ColorProductionPixel[argIndex].g, pixelCount);
        RefreshPixelChannelYield(colorPanel, "ImagePixelColorB", "B", ColorProductionPixel[argIndex].b, pixelCount);
        StylePixelSpeedButtons(Content.transform, ColorProductionPixel[argIndex]);
        SetPixelStockLabel(Content, argIndex);
    }

    // RGB生産の液体ゲージと同じ。進捗の数字はゲージの上に置く。
    void ApplyPixelChannelGauge(Transform panel, string sliderName, int progress, int target)
    {
        if (panel == null)
            return;
        Transform found = panel.Find(sliderName);
        if (found == null)
            return;
        Slider slider = found.GetComponent<Slider>();
        if (slider == null)
            return;

        const float gaugeBlur = 11f;
        bool styled = slider.fillRect != null && slider.fillRect.Find("ChemGlow") != null;
        if (!styled)
        {
            LayoutPixelGaugeTrack(slider);
            StyleChemSlider(slider, gaugeBlur);
        }
        if (slider.fillRect != null)
        {
            RectMask2D mask = slider.fillRect.GetComponent<RectMask2D>();
            if (mask != null)
                Destroy(mask);
        }
        Transform gaugeLabel = slider.transform.Find("TextPixelGauge");
        if (gaugeLabel != null)
            Destroy(gaugeLabel.gameObject);

        // 以前と同じ。最大はその色の値で、0 のときだけ最大を 1 にする。値は進捗のまま。
        float max = target <= 0 ? 1f : target;
        if (slider.minValue != 0f || slider.maxValue != max || slider.value != progress)
        {
            slider.minValue = 0f;
            slider.maxValue = max;
            slider.value = progress;
            ApplyPixelGaugeFill(slider);
        }
    }

    // 光が進捗より先にはみ出して、進んでいないゲージが溜まって見えないようにする。
    static void ApplyPixelGaugeFill(Slider slider)
    {
        if (slider == null || slider.fillRect == null)
            return;
        float span = slider.maxValue - slider.minValue;
        float normalized = span <= 0f ? 0f : (slider.value - slider.minValue) / span;
        if (normalized < 0f)
            normalized = 0f;
        if (normalized > 1f)
            normalized = 1f;
        RectTransform fill = slider.fillRect;
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(normalized, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = Vector2.zero;
    }

    static void LayoutPixelGaugeTrack(Slider slider)
    {
        LayoutPixelGaugeBand(slider.transform.Find("Background") as RectTransform);
        if (slider.fillRect != null)
            LayoutPixelGaugeBand(slider.fillRect.parent as RectTransform);
    }

    // スライダーの高さの中央半分だけを棒にする。
    static void LayoutPixelGaugeBand(RectTransform rect)
    {
        if (rect == null)
            return;
        rect.anchorMin = new Vector2(0f, 0.25f);
        rect.anchorMax = new Vector2(1f, 0.75f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    void StylePixelSpeedButtons(Transform row, Color color)
    {
        color.a = 1f;
        Transform left = FindPixelSpeedButton(row, "ButtonSpeedUpPixelProductionLeft");
        Transform right = FindPixelSpeedButton(row, "ButtonSpeedUpPixelProductionRight");
        StylePixelSpeedButton(left, color);
        StylePixelSpeedButton(right, color);
        EnsureSpeedHoldRepeat(left);
        EnsureSpeedHoldRepeat(right);
        // RGB作成のバーと同じ。必要量の四角と下のゲージを押しても SpeedUp。
        EnsurePixelSpeedTaps(row, left != null ? left.GetComponent<Button>() : right != null ? right.GetComponent<Button>() : null);
    }

    void EnsurePixelSpeedTaps(Transform row, Button source)
    {
        if (row == null || source == null)
            return;
        Transform colorPanel = row.Find("PanelImagePixelColor");
        if (colorPanel == null)
            return;

        EnsurePixelSpeedTapHost(colorPanel.Find("ImagePixelColorR"), source);
        EnsurePixelSpeedTapHost(colorPanel.Find("ImagePixelColorG"), source);
        EnsurePixelSpeedTapHost(colorPanel.Find("ImagePixelColorB"), source);
        EnsurePixelSpeedTapHost(colorPanel.Find("SliderPixelColorR"), source, true);
        EnsurePixelSpeedTapHost(colorPanel.Find("SliderPixelColorG"), source, true);
        EnsurePixelSpeedTapHost(colorPanel.Find("SliderPixelColorB"), source, true);
    }

    void EnsurePixelSpeedTapHost(Transform host, Button source, bool disableSlider = false)
    {
        if (host == null || source == null)
            return;
        if (disableSlider)
        {
            Slider slider = host.GetComponent<Slider>();
            if (slider != null)
                slider.interactable = false;
        }

        Transform existing = host.Find("PixelSpeedTap");
        GameObject obj;
        if (existing == null)
        {
            obj = new GameObject("PixelSpeedTap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(RgbBarTap));
            obj.transform.SetParent(host, false);
        }
        else
            obj = existing.gameObject;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image image = obj.GetComponent<Image>();
        image.sprite = RgbBarTapFill();
        image.type = Image.Type.Simple;
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = true;

        Button button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        RgbBarTap tap = obj.GetComponent<RgbBarTap>();
        tap.Production = this;
        tap.Source = source;
        tap.Bind(button);
        EnsureRgbHoldRepeat(button, source);
        obj.transform.SetAsLastSibling();
    }

    void StyleCharacterSpeedButtons(Transform row, Color color)
    {
        color.a = 1f;
        Transform left = FindPixelSpeedButton(row, "ButtonSpeedUpCharacterProductionLeft");
        Transform right = FindPixelSpeedButton(row, "ButtonSpeedUpCharacterProductionRight");
        StylePixelSpeedButton(left, color);
        StylePixelSpeedButton(right, color);
        EnsureSpeedHoldRepeat(left);
        EnsureSpeedHoldRepeat(right);
        Button source = left != null ? left.GetComponent<Button>() : right != null ? right.GetComponent<Button>() : null;
        EnsureCharacterSpeedTaps(row, source);
    }

    // 進捗画像と消費ピクセル一覧をタップすると SpeedUp。一覧はドラッグでスクロールできる。
    void EnsureCharacterSpeedTaps(Transform row, Button source)
    {
        if (row == null || source == null)
            return;
        for (int i = 0; i < row.childCount; i++)
        {
            Transform child = row.GetChild(i);
            if (child.name.Contains("RawImageCharacterProduction"))
                EnsurePixelSpeedTapHost(child, source);
            if (child.name.Contains("ScrollViewConsumePixel"))
                EnsureCharacterSpeedScrollTap(child, source);
        }
    }

    void EnsureCharacterSpeedScrollTap(Transform scrollView, Button source)
    {
        if (scrollView == null || source == null)
            return;
        ScrollRect scroll = scrollView.GetComponent<ScrollRect>();
        Transform viewport = scroll != null ? scroll.viewport : null;
        if (viewport == null)
        {
            for (int i = 0; i < scrollView.childCount; i++)
            {
                if (scrollView.GetChild(i).name.Contains("Viewport"))
                {
                    viewport = scrollView.GetChild(i);
                    break;
                }
            }
        }
        WireCharacterSpeedScrollTap(viewport, source);
        Transform content = FindConsumePixelContent(scrollView);
        WireCharacterSpeedScrollTap(content, source);
        if (content == null)
            return;
        for (int i = 0; i < content.childCount; i++)
            WireCharacterSpeedScrollTap(content.GetChild(i), source);
    }

    void WireCharacterSpeedScrollTap(Transform host, Button source)
    {
        if (host == null || source == null)
            return;
        Image image = host.GetComponent<Image>();
        if (image == null)
        {
            image = host.gameObject.AddComponent<Image>();
            image.sprite = RgbBarTapFill();
            image.color = new Color(1f, 1f, 1f, 0f);
        }
        image.raycastTarget = true;

        CharacterSpeedScrollTap tap = host.GetComponent<CharacterSpeedScrollTap>();
        if (tap == null)
            tap = host.gameObject.AddComponent<CharacterSpeedScrollTap>();
        tap.Production = this;
        tap.Source = source;
    }

    static void EnsureSpeedHoldRepeat(Transform buttonTransform)
    {
        if (buttonTransform == null)
            return;
        Button button = buttonTransform.GetComponent<Button>();
        EnsureRgbHoldRepeat(button, button);
    }

    public static Color RepresentativeColor(CharacterClass character)
    {
        if (character == null)
            return Color.black;
        return new Color(character.RepresentativeR / 255f, character.RepresentativeG / 255f, character.RepresentativeB / 255f, 1f);
    }

    static Transform FindPixelSpeedButton(Transform row, string prefix)
    {
        if (row == null)
            return null;
        Transform exact = row.Find(prefix);
        if (exact != null)
            return exact;
        for (int i = 0; i < row.childCount; i++)
        {
            Transform child = row.GetChild(i);
            if (child.name.StartsWith(prefix, StringComparison.Ordinal))
                return child;
        }
        return null;
    }

    void StylePixelSpeedButton(Transform buttonTransform, Color color)
    {
        if (buttonTransform == null)
            return;
        Button button = buttonTransform.GetComponent<Button>();
        if (button == null)
            return;
        RgbButtonPressGlow glow = button.GetComponent<RgbButtonPressGlow>();
        Transform neonFrame = buttonTransform.Find("NeonFrame");
        if (glow != null && glow.UseTint && SameRgb(glow.Tint, color) && NeonFrameMatches(neonFrame, color))
            return;

        Image image = button.targetGraphic as Image;
        if (image == null)
            image = button.GetComponent<Image>();
        if (image == null)
            return;

        image.sprite = SpeedButtonFill();
        image.type = Image.Type.Simple;
        image.color = color;
        image.preserveAspect = false;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.02f, 0.02f, 0.02f, 1f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        Color neon = color;
        neon.a = 0.9f;
        EnsureButtonNeon(button.transform, neon, button.interactable, false);
        Color frameColor = color;
        frameColor.a = 0.95f;
        Transform frame = button.transform.Find("NeonFrame");
        PaintButtonNeon(frame, "CoreTop", null, frameColor);
        PaintButtonNeon(frame, "CoreRight", null, frameColor);
        PaintButtonNeon(frame, "CoreBottom", null, frameColor);
        PaintButtonNeon(frame, "CoreLeft", null, frameColor);

        Text[] labels = button.GetComponentsInChildren<Text>(true);
        Color ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].color = ink;
            StyleGaugeTextGlow(labels[i], color);
        }

        if (glow == null)
            glow = button.gameObject.AddComponent<RgbButtonPressGlow>();
        glow.Production = this;
        glow.Channel = -1;
        glow.UseTint = true;
        glow.Tint = neon;
    }

    // 設定・ショップと同じ暗いパネル色
    public static readonly Color OverlayBoardColor = new Color(0.05f, 0.06f, 0.09f, 0.96f);

    public void PaintOverlayBoard(GameObject panel)
    {
        if (panel == null)
            return;
        Image image = panel.GetComponent<Image>();
        if (image != null)
            image.color = OverlayBoardColor;
        SoftenOverlayPlates(panel.transform);
        WhitenOverlayLabels(panel.transform);
    }

    static void SoftenOverlayPlates(Transform panel)
    {
        if (panel == null)
            return;
        Image[] images = panel.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image == null || image.gameObject == panel.gameObject)
                continue;
            if (image.GetComponent<Button>() != null)
                continue;
            if (image.GetComponentInParent<Button>() != null)
                continue;
            string name = image.gameObject.name;
            if (!(name.Contains("Viewport") || name.Contains("Scroll") || name == "Background"))
                continue;
            Color color = image.color;
            if (color.r > 0.65f && color.g > 0.65f && color.b > 0.65f)
                image.color = new Color(0.07f, 0.08f, 0.11f, Mathf.Clamp01(color.a));
        }
    }

    static void WhitenOverlayLabels(Transform panel)
    {
        if (panel == null)
            return;
        Text[] texts = panel.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null)
                continue;
            if (text.GetComponentInParent<Button>() != null)
                continue;
            if (IsUnderNamed(text.transform, "ContentCharacterList"))
                continue;
            if (IsUnderNamed(text.transform, "ShortColorList"))
                continue;
            Color color = text.color;
            if (color.r < 0.2f && color.g < 0.2f && color.b < 0.2f)
                text.color = new Color(0.93f, 0.94f, 0.96f, color.a);
        }
    }

    public static bool IsUnderNamed(Transform node, string name)
    {
        while (node != null)
        {
            if (node.name == name)
                return true;
            node = node.parent;
        }
        return false;
    }

    // いつものグラデ。白指定。押せないときは黒のまま。
    public void StyleOverlayChromeButton(Button button)
    {
        if (button == null)
            return;
        StyleRepresentativeButton(button, Color.white, button.interactable);
    }

    void StyleColorSelectUi(GameObject panel)
    {
        if (panel == null)
            return;
        PaintOverlayBoard(panel);
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
                continue;
            if (ShortColorListRoot != null && button.transform.IsChildOf(ShortColorListRoot))
                continue;
            if (button.name.StartsWith("ShortColor"))
                continue;
            if (button.name.Contains("CharacterColor") || button.name.Contains("ButtonCharacterColor"))
                continue;
            if (IsColorMethodChoice(button) || IsColorSelectChromeButton(button))
                StyleOverlayChromeButton(button);
        }
    }

    static bool IsColorSelectChromeButton(Button button)
    {
        if (button == null)
            return false;
        string name = button.name;
        if (name.Contains("Back") || name.Contains("Confirm") || name.Contains("Remove"))
            return true;
        Text[] texts = button.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text))
                continue;
            string label = text.text;
            if (label == "Back" || label == "戻る" || label.Contains("決定") || label.Contains("確定") || label.Contains("Confirm"))
                return true;
        }
        return false;
    }

    // 生産のスピードボタンと同じグラデ。色は Image に乗せる。押せないときは黒に戻す。
    public void StyleRepresentativeButton(Button button, Color color, bool enabled)
    {
        if (button == null)
            return;
        if (!enabled)
        {
            ClearRepresentativeButton(button);
            return;
        }
        button.interactable = true;
        StylePixelSpeedButton(button.transform, color);
    }

    void ClearRepresentativeButton(Button button)
    {
        if (button != null)
            button.interactable = false;
        StopButtonPressGlow(button);
        Transform neon = button.transform.Find("NeonFrame");
        if (neon != null)
            neon.gameObject.SetActive(false);
        ColorBlock colors = button.colors;
        colors.fadeDuration = 0f;
        colors.normalColor = Color.black;
        colors.highlightedColor = new Color(0.16f, 0.16f, 0.18f, 1f);
        colors.pressedColor = new Color(0.28f, 0.28f, 0.3f, 1f);
        colors.selectedColor = Color.black;
        colors.disabledColor = Color.black;
        colors.colorMultiplier = 1f;
        button.colors = colors;
        Image image = button.targetGraphic as Image;
        if (image == null)
            image = button.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = false;
        }
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            GaugeTextGlow glow = labels[i].GetComponent<GaugeTextGlow>();
            if (glow == null)
                continue;
            glow.Glow = new Color(0f, 0f, 0f, 0f);
            glow.Spread = 0f;
            labels[i].SetVerticesDirty();
        }
    }

    void StopButtonPressGlow(Button button)
    {
        if (button == null)
            return;
        int id = button.GetInstanceID();
        Coroutine running;
        if (ButtonPressGlows.TryGetValue(id, out running) && running != null)
            StopCoroutine(running);
        ButtonPressGlows.Remove(id);
        Transform wash = button.transform.Find("PressWash");
        if (wash == null)
            return;
        Image image = wash.GetComponent<Image>();
        if (image != null)
            image.color = new Color(1f, 1f, 1f, 0f);
    }

    static bool NeonFrameMatches(Transform frame, Color color)
    {
        if (frame == null || !frame.gameObject.activeSelf)
            return false;
        Transform edge = frame.Find("CoreTop");
        if (edge == null)
            return false;
        Image image = edge.GetComponent<Image>();
        return image != null && SameRgb(image.color, color);
    }

    static bool SameRgb(Color a, Color b)
    {
        return ColorByte(a.r) == ColorByte(b.r)
            && ColorByte(a.g) == ColorByte(b.g)
            && ColorByte(a.b) == ColorByte(b.b);
    }

    static Sprite _speedButtonFill;

    // 下三分の一だけ白。色はボタンの Image に乗せるので、対象カラーがそのまま出る。
    static Sprite SpeedButtonFill()
    {
        if (_speedButtonFill != null)
            return _speedButtonFill;

        const int height = 32;
        Texture2D texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color top = new Color(0.02f, 0.02f, 0.02f, 1f);
        float blackFrom = 1f / 3f;
        for (int y = 0; y < height; y++)
        {
            float t = (y + 0.5f) / height;
            if (t >= blackFrom)
                texture.SetPixel(0, y, top);
            else
                texture.SetPixel(0, y, Color.Lerp(Color.white, top, t / blackFrom));
        }
        texture.Apply();
        _speedButtonFill = Sprite.Create(texture, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 100f);
        _speedButtonFill.hideFlags = HideFlags.HideAndDontSave;
        return _speedButtonFill;
    }


    static Sprite _specificationHandleSprite;

    static Sprite SpecificationHandleSprite()
    {
        if (_specificationHandleSprite != null)
            return _specificationHandleSprite;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _specificationHandleSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        _specificationHandleSprite.hideFlags = HideFlags.HideAndDontSave;
        return _specificationHandleSprite;
    }

    void StyleSpecificationNumSliders()
    {
        StyleSpecificationNumSlider("SliderSpecificationNumR");
        StyleSpecificationNumSlider("SliderSpecificationNumG");
        StyleSpecificationNumSlider("SliderSpecificationNumB");
        ShowSpecificationNumAsText(InputFieldSpecificationNumR);
        ShowSpecificationNumAsText(InputFieldSpecificationNumG);
        ShowSpecificationNumAsText(InputFieldSpecificationNumB);
        StyleSpecificationNumStepButtons();
    }

    void StyleSpecificationNumStepButtons()
    {
        if (PanelSelectColorMethodRGBNum == null)
            return;
        Button[] buttons = PanelSelectColorMethodRGBNum.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !IsSpecificationNumStepButton(button))
                continue;
            int channel = SpecificationStepChannel(button);
            Color plate = channel >= 0 ? ButtonGlowColor(channel) : Color.white;
            // スピードアップと同じ: グラデは各色、文字は白、縁グローは各色
            StyleRepresentativeButton(button, plate, true);
            Text[] labels = button.GetComponentsInChildren<Text>(true);
            for (int t = 0; t < labels.Length; t++)
            {
                if (labels[t] == null)
                    continue;
                if (channel >= 0)
                    PaintChannelText(labels[t], channel);
                else
                {
                    labels[t].color = new Color(0.93f, 0.94f, 0.96f, 1f);
                    StyleGaugeTextGlow(labels[t], plate);
                }
            }
        }
    }

    static bool IsSpecificationNumStepButton(Button button)
    {
        if (button == null)
            return false;
        string name = button.name;
        if (name.Contains("Down") || name.Contains("Up"))
            return true;
        Text[] texts = button.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || string.IsNullOrEmpty(text.text))
                continue;
            if (text.text == "Down" || text.text == "Up")
                return true;
        }
        return false;
    }

    static int SpecificationStepChannel(Button button)
    {
        string name = button != null ? button.name : null;
        if (name != null)
        {
            if (name.Contains("NumR") || name.Contains("RDown") || name.Contains("RUp"))
                return 0;
            if (name.Contains("NumG") || name.Contains("GDown") || name.Contains("GUp"))
                return 1;
            if (name.Contains("NumB") || name.Contains("BDown") || name.Contains("BUp"))
                return 2;
            if (name.Contains("R") && !name.Contains("RGB") && !name.Contains("G") && !name.Contains("B"))
                return 0;
            if (name.Contains("G") && !name.Contains("RGB"))
                return 1;
            if (name.Contains("B") && !name.Contains("RGB"))
                return 2;
        }
        Text label = button != null ? button.GetComponentInChildren<Text>() : null;
        if (label != null)
        {
            Color color = label.color;
            if (color.r > color.g && color.r > color.b)
                return 0;
            if (color.g > color.r && color.g > color.b)
                return 1;
            if (color.b > color.r && color.b > color.g)
                return 2;
        }
        return -1;
    }

    // 数字欄は入力せず、今の階調だけを出す。
    static void ShowSpecificationNumAsText(InputField field)
    {
        if (field == null)
            return;
        field.DeactivateInputField();
        field.enabled = false;

        Image plate = field.GetComponent<Image>();
        if (plate != null)
            plate.enabled = false;
        if (field.placeholder != null)
            field.placeholder.gameObject.SetActive(false);

        Text label = field.textComponent;
        if (label == null)
            return;
        label.raycastTarget = false;
        label.color = Color.white;
        Outline outline = label.GetComponent<Outline>();
        if (outline == null)
            outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
    }

    static void SetSpecificationNumLabel(InputField field, int value)
    {
        if (field == null)
            return;
        string shown = value.ToString();
        Text label = field.textComponent;
        if (label != null)
        {
            if (label.text != shown)
                label.text = shown;
            return;
        }
        if (field.text != shown)
            field.text = shown;
    }

    static void StyleSpecificationNumSlider(string name)
    {
        GameObject found = GameObject.Find(name);
        if (found == null)
            return;
        Slider slider = found.GetComponent<Slider>();
        if (slider == null)
            return;
        Transform handle = slider.handleRect;
        if (handle == null)
            handle = slider.transform.Find("Handle Slide Area/Handle");
        if (handle == null)
            return;

        Image image = handle.GetComponent<Image>();
        if (image != null)
        {
            Sprite square = SpecificationHandleSprite();
            if (image.sprite != square || image.type != Image.Type.Simple || image.preserveAspect)
            {
                image.sprite = square;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
            }
            if (image.color != Color.white)
                image.color = Color.white;
        }

        RectTransform rect = handle as RectTransform;
        if (rect == null)
            return;
        // 横スライダーは上下いっぱいまで伸びる。幅を細くし、上下にはみ出して縦長の棒にする。
        Vector2 size = new Vector2(14f, 22f);
        if (rect.sizeDelta != size)
            rect.sizeDelta = size;
    }

    void SetSpecificationChannel(string channel, int value)
    {
        float unit = CharacterClass.ColorUnit(value);
        if (channel.Equals("R"))
            ColorTmp.r = unit;
        else if (channel.Equals("G"))
            ColorTmp.g = unit;
        else
            ColorTmp.b = unit;

        SpecificationRgbUpdating = true;
        UpdateSlectColorMethodRGBNum(channel);
        SpecificationRgbUpdating = false;
    }

    void SnapSpecificationFields()
    {
        SetSpecificationChannel("R", NearestGradation(ColorByte(ColorTmp.r)));
        SetSpecificationChannel("G", NearestGradation(ColorByte(ColorTmp.g)));
        SetSpecificationChannel("B", NearestGradation(ColorByte(ColorTmp.b)));
    }

    // ピクセル一覧と同じ色だけを返す。8階調なら 0, 32, 64, 96, 128, 160, 192, 224, 255。
    static int NearestGradation(int value)
    {
        if (value < 0)
            value = 0;
        if (value > 255)
            value = 255;
        int[] colors = GradationColors();
        int best = colors[0];
        int bestDist = Mathf.Abs(value - best);
        for (int i = 1; i < colors.Length; i++)
        {
            int dist = Mathf.Abs(value - colors[i]);
            if (dist < bestDist)
            {
                best = colors[i];
                bestDist = dist;
            }
        }
        return best;
    }

    static int StepGradation(int value, int direction)
    {
        int[] colors = GradationColors();
        if (direction > 0)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i] > value)
                    return colors[i];
            }
            return colors[colors.Length - 1];
        }

        for (int i = colors.Length - 1; i >= 0; i--)
        {
            if (colors[i] < value)
                return colors[i];
        }
        return colors[0];
    }

    public void UpdateSlectColorMethodRGBNum(string argRGB)
    {
        if (argRGB.Equals("R"))
        {
            ImageSpecificationColorR.color = new Color(ColorTmp.r, 0.0f, 0.0f, 1.0f);

            Slider SliderSpecificationNumR = GameObject.Find("SliderSpecificationNumR").GetComponent<Slider>();
            SliderSpecificationNumR.value = ColorByte(ColorTmp.r);
            SetSpecificationNumLabel(InputFieldSpecificationNumR, ColorByte(ColorTmp.r));
        }
        else
        if (argRGB.Equals("G"))
        {
            ImageSpecificationColorG.color = new Color(0.0f, ColorTmp.g, 0.0f, 1.0f);

            Slider SliderSpecificationNumG = GameObject.Find("SliderSpecificationNumG").GetComponent<Slider>();
            SliderSpecificationNumG.value = ColorByte(ColorTmp.g);
            SetSpecificationNumLabel(InputFieldSpecificationNumG, ColorByte(ColorTmp.g));
        }
        else
        if (argRGB.Equals("B"))
        {
            ImageSpecificationColorB.color = new Color(0.0f, 0.0f, ColorTmp.b, 1.0f);

            Slider SliderSpecificationNumB = GameObject.Find("SliderSpecificationNumB").GetComponent<Slider>();
            SliderSpecificationNumB.value = ColorByte(ColorTmp.b);
            SetSpecificationNumLabel(InputFieldSpecificationNumB, ColorByte(ColorTmp.b));
        }

        ControlImageSelectColor("SelectColorMethodRGBNum");
    }

    void ControlImageSelectColor(string argTag)
    {
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag(argTag);

        foreach (GameObject gameObject in tag1_Objects)
        {
            if(gameObject.name.Equals("ImageSelectColor"))
                gameObject.GetComponent<Image>().color = new Color(ColorTmp.r, ColorTmp.g, ColorTmp.b);
            if(gameObject.name.Equals("TextSelectColorCode"))
                gameObject.GetComponent<Text>().text = "#" + ColorByte(ColorTmp.r).ToString("X2") + ColorByte(ColorTmp.g).ToString("X2") + ColorByte(ColorTmp.b).ToString("X2");

            if(gameObject.name.Equals("TextSelectColorR"))
                gameObject.GetComponent<Text>().text = "R:" + ColorByte(ColorTmp.r).ToString();
            if(gameObject.name.Equals("TextSelectColorG"))
                gameObject.GetComponent<Text>().text = "G:" + ColorByte(ColorTmp.g).ToString();
            if(gameObject.name.Equals("TextSelectColorB"))
                gameObject.GetComponent<Text>().text = "B:" + ColorByte(ColorTmp.b).ToString();

            Color strColor = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            if (((ColorTmp.r + ColorTmp.g + ColorTmp.b) / 3.0f) < 0.5f)
            {
                strColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            }
            if (gameObject.name.Equals("TextSelectColorCode"))
                gameObject.GetComponent<Text>().color = strColor;
            if (gameObject.name.Equals("TextSelectColorR"))
                gameObject.GetComponent<Text>().color = strColor;
            if (gameObject.name.Equals("TextSelectColorG"))
                gameObject.GetComponent<Text>().color = strColor;
            if (gameObject.name.Equals("TextSelectColorB"))
                gameObject.GetComponent<Text>().color = strColor;


            //GameObject.Find("ImageSelectColor").GetComponent<Image>().color = new Color(ColorTmp.r, ColorTmp.g, ColorTmp.b);
            //GameObject.Find("TextSelectColorCode").GetComponent<Text>().text = "#" + ((int)(ColorTmp.r * 255)).ToString("X2") + ((int)(ColorTmp.g * 255)).ToString("X2") + ((int)(ColorTmp.b * 255)).ToString("X2");

            //GameObject.Find("TextSelectColorR").GetComponent<Text>().text = "R:" + (ColorTmp.r * 255).ToString();
            //GameObject.Find("TextSelectColorG").GetComponent<Text>().text = "G:" + (ColorTmp.g * 255).ToString();
            //GameObject.Find("TextSelectColorB").GetComponent<Text>().text = "B:" + (ColorTmp.b * 255).ToString();

            //if (((ColorTmp.r + ColorTmp.g + ColorTmp.b) / 3.0f) < 0.5f)
            //{
            //    GameObject.Find("TextSelectColorCode").GetComponent<Text>().color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            //    GameObject.Find("TextSelectColorR").GetComponent<Text>().color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            //    GameObject.Find("TextSelectColorG").GetComponent<Text>().color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            //    GameObject.Find("TextSelectColorB").GetComponent<Text>().color = new Color(1.0f, 1.0f, 1.0f, 1.0f);
            //}
            //else
            //{
            //    GameObject.Find("TextSelectColorCode").GetComponent<Text>().color = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //    GameObject.Find("TextSelectColorR").GetComponent<Text>().color = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //    GameObject.Find("TextSelectColorG").GetComponent<Text>().color = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //    GameObject.Find("TextSelectColorB").GetComponent<Text>().color = new Color(0.0f, 0.0f, 0.0f, 1.0f);
            //}
        }

    }

    //起動時など、進捗画像・消費ピクセル・所持数をまとめて描く
    public void UpdateProductionCharacterScene()
    {
        EnsureProductionSlotRows();
        UpdateProductionCharacterButtons();
        UpdateAllProductionCharacterProgressImages();
        UpdateProductionCharacterConsumeViews();
        ShowCharacterOwnedNum();
        FitCharacterProductionList();
        PaintCharacterProductionBlack();
    }

    // キャラリストは今の4/5。上端は動かさず、空いた分は下の生産枠へ渡す。
    void FitCharacterProductionList()
    {
        if (PanelCharacterProduction == null)
            return;
        RectTransform list = PanelCharacterProduction.transform.Find("PanelCharacterList") as RectTransform;
        if (list != null && (list.sizeDelta.y != 336f || list.anchoredPosition.y != 502f))
        {
            list.sizeDelta = new Vector2(list.sizeDelta.x, 336f);
            list.anchoredPosition = new Vector2(list.anchoredPosition.x, 502f);
        }
        RectTransform slots = PanelCharacterProduction.transform.Find("PanelCharacterProductionList") as RectTransform;
        if (slots != null && (slots.sizeDelta.y != 984f || slots.anchoredPosition.y != -178f))
        {
            slots.sizeDelta = new Vector2(slots.sizeDelta.x, 984f);
            slots.anchoredPosition = new Vector2(slots.anchoredPosition.x, -178f);
        }
    }

    //作成担当キャラと作成するキャラのボタンを、保存されている割り当てに合わせる
    void UpdateProductionCharacterButtons()
    {
        for (int i = 1; i <= Slots.CharacterSlots; i++)
        {
            UpdateProductionCharacterButton("ButtonCharacterProductionCharacter" + i.ToString("00"), CharactersIDProductionCharacter[i], PersonIdProductionCharacter[i]);
            UpdateProductionCharacterButton("ButtonCharacterProducedCharacter" + i.ToString("00"), CharactersIDProducedCharacter[i], 0);
            SetCharacterStockLabel(i);
        }
    }

    void UpdateCharacterProductionStockLabels()
    {
        for (int i = 1; i <= Slots.CharacterSlots; i++)
            SetCharacterStockLabel(i);
    }

    //所持の合計は対象画像の上、内訳は下に出す
    void SetCharacterStockLabel(int argIndex)
    {
        if (argIndex < 1 || argIndex > Slots.CharacterSlots)
            return;
        GameObject buttonObject = GameObject.Find("ButtonCharacterProducedCharacter" + argIndex.ToString("00"));
        if (buttonObject == null)
            return;

        Transform row = buttonObject.transform.parent;
        RectTransform buttonRect = buttonObject.transform as RectTransform;
        Transform labelTransform = row.Find("TextCharacterStock");
        Text label = labelTransform != null ? labelTransform.GetComponent<Text>() : CreateUnderButtonLabel(row, buttonObject.transform, "TextCharacterStock");
        if (label == null)
            return;
        Transform detailTransform = row.Find("TextCharacterStockDetail");
        Text detail = detailTransform != null ? detailTransform.GetComponent<Text>() : null;

        uint characterId = CharactersIDProducedCharacter[argIndex];
        CharacterClass stockCharacter = CharacterOf(characterId);
        bool hasTarget = characterId != 0 && stockCharacter != null && stockCharacter.ID == characterId;
        StyleCharacterSpeedButtons(row, hasTarget ? RepresentativeColor(stockCharacter) : Color.black);
        if (!hasTarget)
        {
            HideCharacterStockLabel(label);
            HideCharacterStockLabel(detail);
            ApplyCharacterOwnedAlertTone(row, false);
            return;
        }
        if (detail == null)
            detail = CreateUnderButtonLabel(row, buttonObject.transform, "TextCharacterStockDetail");

        stockCharacter.EnsureStock();
        OwnedStock stock = stockCharacter.Stock;
        bool atCap = stock.Total >= BattleBalanceConfig.MaxOwnedCount;
        ApplyCharacterOwnedAlertTone(row, stock.Total <= 1 || atCap);
        StyleCharacterStockText(label, TextAnchor.LowerCenter, atCap);
        label.text = "所持 " + stock.Total.ToString();
        PlaceCharacterStockLabelAbove(label, buttonRect);

        if (detail == null)
            return;
        StyleCharacterStockText(detail, TextAnchor.UpperCenter, false);
        detail.text = "×1: " + stock.Full.ToString()
            + "\n×0.8: " + stock.Eight.ToString()
            + "\n×0.5: " + stock.Half.ToString();
        PlaceCharacterStockLabelBelow(detail, buttonRect);
    }

    // 対象キャラの所持が1以下のカードだけ、ピクセル不足と同じ赤トーンを敷く。
    void ApplyCharacterOwnedAlertTone(Transform row, bool alert)
    {
        if (row == null)
            return;
        Transform tone = row.Find("CharacterOwnedAlertTone");
        if (!alert)
        {
            if (tone != null && tone.gameObject.activeSelf)
                tone.gameObject.SetActive(false);
            return;
        }
        if (tone == null)
        {
            GameObject obj = new GameObject("CharacterOwnedAlertTone", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            obj.transform.SetParent(row, false);
            LayoutElement layout = obj.GetComponent<LayoutElement>();
            layout.ignoreLayout = true;
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image created = obj.GetComponent<Image>();
            created.type = Image.Type.Simple;
            created.preserveAspect = false;
            created.color = Color.white;
            created.raycastTarget = false;
            tone = obj.transform;
        }
        if (!tone.gameObject.activeSelf)
            tone.gameObject.SetActive(true);
        tone.SetAsFirstSibling();
        Image fill = tone.GetComponent<Image>();
        if (fill == null)
            return;
        Sprite sprite = CharacterOwnedAlertToneSprite(row as RectTransform);
        if (fill.sprite != sprite)
            fill.sprite = sprite;
        if (fill.color != Color.white)
            fill.color = Color.white;
    }

    static Sprite _characterOwnedAlertTone;
    static int _characterOwnedAlertCols;
    static int _characterOwnedAlertRows;

    // カードいっぱいに伸ばしても、1ドットが正方形になる数でトーンを焼く。
    static Sprite CharacterOwnedAlertToneSprite(RectTransform row)
    {
        const float dot = 4f;
        float width = row != null ? row.rect.width : 0f;
        float height = row != null ? row.rect.height : 0f;
        if (width < 1f && row != null)
            width = row.sizeDelta.x;
        if (height < 1f && row != null)
            height = row.sizeDelta.y;
        if (width < 1f)
            width = 1040f;
        if (height < 1f)
            height = 425f;
        int cols = Mathf.Max(1, Mathf.RoundToInt(width / dot));
        int rows = Mathf.Max(1, Mathf.RoundToInt(height / dot));
        if (_characterOwnedAlertTone != null && _characterOwnedAlertCols == cols && _characterOwnedAlertRows == rows)
            return _characterOwnedAlertTone;

        Texture2D texture = new Texture2D(cols, rows, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        Color[] pixels = new Color[cols * rows];
        const float blackUntil = 1f / 3f;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                float xNorm = (x + 0.5f) / cols;
                if (xNorm <= blackUntil)
                {
                    pixels[y * cols + x] = Color.black;
                    continue;
                }
                float mix = (xNorm - blackUntil) / (1f - blackUntil);
                int threshold = MeshBayer4[(x & 3) + ((y & 3) * 4)];
                pixels[y * cols + x] = mix * 16f > threshold ? ProductionAlertToneRed : Color.black;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        if (_characterOwnedAlertTone != null)
        {
            if (_characterOwnedAlertTone.texture != null)
                UnityEngine.Object.Destroy(_characterOwnedAlertTone.texture);
            UnityEngine.Object.Destroy(_characterOwnedAlertTone);
        }
        _characterOwnedAlertTone = Sprite.Create(texture, new Rect(0f, 0f, cols, rows), new Vector2(0.5f, 0.5f), 100f);
        _characterOwnedAlertTone.hideFlags = HideFlags.HideAndDontSave;
        _characterOwnedAlertCols = cols;
        _characterOwnedAlertRows = rows;
        return _characterOwnedAlertTone;
    }

    static void HideCharacterStockLabel(Text label)
    {
        if (label == null)
            return;
        label.text = "";
        label.gameObject.SetActive(false);
    }

    static void StyleCharacterStockText(Text label, TextAnchor alignment, bool atCap)
    {
        label.gameObject.SetActive(true);
        label.color = atCap ? OwnedCapTextColor : Color.white;
        label.fontSize = 22;
        label.fontStyle = FontStyle.Bold;
        label.alignment = alignment;
        label.alignByGeometry = false;
        label.lineSpacing = 0.9f;
        label.resizeTextForBestFit = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
    }

    static readonly Color OwnedCapTextColor = new Color(1f, 0.28f, 0.28f, 1f);

    static void PlaceCharacterStockLabelAbove(Text label, RectTransform buttonRect)
    {
        if (label == null || buttonRect == null)
            return;
        float height = buttonRect.rect.height;
        if (height <= 0f)
            height = buttonRect.sizeDelta.y;
        float top = buttonRect.anchoredPosition.y + height * (1f - buttonRect.pivot.y);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = buttonRect.anchorMin;
        rect.anchorMax = buttonRect.anchorMax;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(buttonRect.anchoredPosition.x, top + 2f);
        rect.sizeDelta = new Vector2(260f, 30f);
    }

    static void PlaceCharacterStockLabelBelow(Text label, RectTransform buttonRect)
    {
        if (label == null || buttonRect == null)
            return;
        float height = buttonRect.rect.height;
        if (height <= 0f)
            height = buttonRect.sizeDelta.y;
        float bottom = buttonRect.anchoredPosition.y - height * buttonRect.pivot.y;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = buttonRect.anchorMin;
        rect.anchorMax = buttonRect.anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(buttonRect.anchoredPosition.x, bottom - 2f);
        rect.sizeDelta = new Vector2(260f, 80f);
    }

    void UpdateProductionCharacterButton(string argButtonName, uint argCharacterID, uint argPersonId)
    {
        ForEachNamedButton(argButtonName, button =>
        {
            if (argPersonId != 0)
            {
                ShowWorkerPerson(button, PersonAt((int)argPersonId));
                SyncPersonSkillBar(button);
                return;
            }

            CharacterClass shownCharacter = argCharacterID == 0 ? null : ImportedCharacters.FindAny(CharactersAll, argCharacterID);
            if (shownCharacter == null || shownCharacter.ImageTexture2D == null)
            {
                ClearWorkerFace(button, "+");
                CharacterWorkerFx idle = button.GetComponent<CharacterWorkerFx>();
                if (idle != null)
                    idle.Hide();
                SyncPersonSkillBar(button);
                return;
            }

            ShowOwnedCharacter(button, shownCharacter);
            SyncPersonSkillBar(button);
        });
    }

    void ForEachProductionCharacterView(Action<int, RawImage, Transform> visit)
    {
        if (visit == null)
            return;
        EnsureProductionUiCache();
        for (int i = 0; i < _characterViewCount; i++)
        {
            RawImage progressImage = _characterProgressImages[i];
            Transform consumeContent = _characterConsumeContents[i];
            if (progressImage == null && consumeContent == null)
                continue;
            visit(_characterViewIndices[i], progressImage, consumeContent);
        }
    }

    Transform FindConsumePixelContent(Transform scrollView)
    {
        foreach (Transform viewport in scrollView)
        {
            if (!viewport.name.Contains("Viewport"))
                continue;
            foreach (Transform content in viewport)
            {
                if (content.name.Contains("Content"))
                    return content;
            }
        }
        return null;
    }

    void UpdateAllProductionCharacterProgressImages()
    {
        ForEachProductionCharacterView((productionIndex, progressImage, consumeContent) =>
        {
            if (progressImage != null)
                AssignProductionCharacterProgressImage(productionIndex, progressImage);
        });
    }

    void UpdateProductionCharacterProgressImage(int productionIndex)
    {
        ForEachProductionCharacterView((index, progressImage, consumeContent) =>
        {
            if (index == productionIndex && progressImage != null)
                AssignProductionCharacterProgressImage(productionIndex, progressImage);
        });
    }

    void AssignProductionCharacterProgressImage(int productionIndex, RawImage progressImage)
    {
        if (productionIndex < 0 || productionIndex >= ProgressTextureProductionCharacter.Count)
            return;

        uint characterId = CharactersIDProducedCharacter[productionIndex];
        if (characterId == 0 || ProgressTextureProductionCharacter[productionIndex] == null)
        {
            Texture oldView = ProductionCharacterViewTexture[productionIndex];
            ProductionCharacterViewTexture[productionIndex] = null;
            progressImage.texture = null;
            if (oldView != null)
                Destroy(oldView);
            RemoveAttributeGlow(progressImage.transform);
            return;
        }

        CharacterClass sourceCharacter = ImportedCharacters.FindAny(CharactersAll, characterId);
        if (sourceCharacter == null || sourceCharacter.ImageTexture2D == null)
        {
            RemoveAttributeGlow(progressImage.transform);
            return;
        }
        Texture2D sourceTexture = sourceCharacter.ImageTexture2D;

        Texture view = ImagegUtility.BoolArrayTOTexture(ProgressTextureProductionCharacter[productionIndex],
            sourceTexture, new Color(1f, 1f, 1f, 1f), new Color(0.45f, 0.45f, 0.45f, 1f));
        MarkRuntime(view);
        Texture previous = ProductionCharacterViewTexture[productionIndex];
        ProductionCharacterViewTexture[productionIndex] = view;
        progressImage.texture = view;
        if (previous != null)
            DestroyRuntime(previous);
        EnsureOwnedAttributeGlow(progressImage.transform, sourceCharacter);
    }

    void UpdateProductionCharacterConsumeViews()
    {
        ForEachProductionCharacterView((productionIndex, progressImage, consumeContent) =>
        {
            if (consumeContent == null)
                return;
            if (productionIndex < 0 || productionIndex >= ConsumePixelsProductionCharacter.Length)
                return;
            ApplyConsumePixelList(consumeContent, productionIndex);
        });
    }

    void ApplyConsumePixelList(Transform content, int productionIndex)
    {
        if (content == null)
            return;
        // 消費リストは Start の途中で作る。未作成の枠のまま描画すると childCount の比較で落ちる。
        List<ConsumePixelClass> pixels = EnsureConsumePixelList(productionIndex);
        if (pixels == null)
            return;
        SortConsumePixelList(pixels);
        bool rowsRebuilt = false;
        if (content.childCount != pixels.Count)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Transform child = content.GetChild(i);
                if (child != null)
                    Destroy(child.gameObject);
            }

            GameObject prefab = Resources.Load<GameObject>("PrefabShowPixelColorAndNum");
            if (prefab == null)
                return;
            for (int i = 0; i < pixels.Count; i++)
            {
                GameObject row = Instantiate(prefab, content);
                ApplyConsumePixelRow(row, pixels[i]);
            }
            rowsRebuilt = true;
        }
        else
        {
            for (int i = 0; i < pixels.Count; i++)
            {
                Transform child = content.GetChild(i);
                if (child == null)
                    continue;
                ApplyConsumePixelRow(child.gameObject, pixels[i]);
            }
        }

        int viewIndex = FindCharacterConsumeViewIndex(content);
        Transform scrollView = null;
        Transform left = null;
        Transform right = null;
        if (viewIndex >= 0)
        {
            scrollView = _characterConsumeScrollViews[viewIndex];
            left = _characterSpeedUpButtons[viewIndex];
            right = _characterSpeedDownButtons[viewIndex];
            if (scrollView == null || (left == null && right == null))
            {
                ResolveConsumeSpeedUi(content, out scrollView, out left, out right);
                _characterConsumeScrollViews[viewIndex] = scrollView;
                _characterSpeedUpButtons[viewIndex] = left;
                _characterSpeedDownButtons[viewIndex] = right;
                _characterConsumeTapWired[viewIndex] = false;
            }
            if (!rowsRebuilt && _characterConsumeTapWired[viewIndex] && scrollView != null)
                return;
        }
        else
            ResolveConsumeSpeedUi(content, out scrollView, out left, out right);

        if (scrollView == null)
            return;
        Button source = left != null ? left.GetComponent<Button>() : right != null ? right.GetComponent<Button>() : null;
        EnsureCharacterSpeedScrollTap(scrollView, source);
        if (viewIndex >= 0 && source != null)
            _characterConsumeTapWired[viewIndex] = true;
    }

    int FindCharacterConsumeViewIndex(Transform content)
    {
        if (content == null)
            return -1;
        for (int i = 0; i < _characterViewCount; i++)
        {
            if (_characterConsumeContents[i] == content)
                return i;
        }
        return -1;
    }

    static void ResolveConsumeSpeedUi(Transform content, out Transform scrollView, out Transform left, out Transform right)
    {
        scrollView = content;
        while (scrollView != null && !scrollView.name.Contains("ScrollViewConsumePixel"))
            scrollView = scrollView.parent;
        left = null;
        right = null;
        if (scrollView == null)
            return;
        Transform productionRow = scrollView.parent;
        if (productionRow == null)
            return;
        left = FindPixelSpeedButton(productionRow, "ButtonSpeedUpCharacterProductionLeft");
        right = FindPixelSpeedButton(productionRow, "ButtonSpeedUpCharacterProductionRight");
    }

    List<ConsumePixelClass> EnsureConsumePixelList(int productionIndex)
    {
        if (ConsumePixelsProductionCharacter == null
            || productionIndex < 0
            || productionIndex >= ConsumePixelsProductionCharacter.Length)
            return null;
        if (ConsumePixelsProductionCharacter[productionIndex] == null)
            ConsumePixelsProductionCharacter[productionIndex] = new List<ConsumePixelClass>();
        return ConsumePixelsProductionCharacter[productionIndex];
    }

    // 必要ピクセル数が多い順。同数なら RGB 合計、それでも同じなら R→G→B の多い方を先に。
    static void SortConsumePixelList(List<ConsumePixelClass> pixels)
    {
        if (pixels == null || pixels.Count < 2)
            return;
        if (ConsumePixelListIsSorted(pixels))
            return;
        pixels.Sort(CompareConsumePixelOrder);
    }

    static bool ConsumePixelListIsSorted(List<ConsumePixelClass> pixels)
    {
        for (int i = 1; i < pixels.Count; i++)
        {
            if (CompareConsumePixelOrder(pixels[i - 1], pixels[i]) > 0)
                return false;
        }
        return true;
    }

    static int CompareConsumePixelOrder(ConsumePixelClass a, ConsumePixelClass b)
    {
        if (a == null && b == null)
            return 0;
        if (a == null)
            return 1;
        if (b == null)
            return -1;
        int byCount = b.ToBeCurConsumePixelsNum.CompareTo(a.ToBeCurConsumePixelsNum);
        if (byCount != 0)
            return byCount;

        int sumA = ColorByte(a.PixelColor.r) + ColorByte(a.PixelColor.g) + ColorByte(a.PixelColor.b);
        int sumB = ColorByte(b.PixelColor.r) + ColorByte(b.PixelColor.g) + ColorByte(b.PixelColor.b);
        int bySum = sumB.CompareTo(sumA);
        if (bySum != 0)
            return bySum;

        int byR = ColorByte(b.PixelColor.r).CompareTo(ColorByte(a.PixelColor.r));
        if (byR != 0)
            return byR;
        int byG = ColorByte(b.PixelColor.g).CompareTo(ColorByte(a.PixelColor.g));
        if (byG != 0)
            return byG;
        return ColorByte(b.PixelColor.b).CompareTo(ColorByte(a.PixelColor.b));
    }

    void ApplyConsumePixelRow(GameObject row, ConsumePixelClass consumePixel)
    {
        if (row == null || consumePixel == null)
            return;
        // 枠の光を足すと子の Image が増える。並びの2枚目は色マスではなくなるので、名前で取る。
        Transform swatchTransform = row.transform.Find("ImagePixelColor");
        Image swatch = swatchTransform != null ? swatchTransform.GetComponent<Image>() : null;
        if (swatch != null && swatch.color != consumePixel.PixelColor)
            swatch.color = consumePixel.PixelColor;
        Text[] texts = ConsumePixelRowTexts(row);
        string rText = ColorByte(consumePixel.PixelColor.r).ToString();
        string gText = ColorByte(consumePixel.PixelColor.g).ToString();
        string bText = ColorByte(consumePixel.PixelColor.b).ToString();
        if (texts[0].text != rText)
            texts[0].text = rText;
        if (texts[2].text != gText)
            texts[2].text = gText;
        if (texts[4].text != bText)
            texts[4].text = bText;
        int r = ColorByte(consumePixel.PixelColor.r);
        int g = ColorByte(consumePixel.PixelColor.g);
        int b = ColorByte(consumePixel.PixelColor.b);
        string progress = consumePixel.CurConsumePixelsNum.ToString() + " / " + consumePixel.ToBeCurConsumePixelsNum.ToString() + " / " + _pixels.Get(r, g, b).ToString();
        if (texts[5].text != progress)
            texts[5].text = progress;
        bool shortPixels = CharacterPixelShort(consumePixel);
        RemoveWhiteFrame(row.transform);
        StylePixelListCard(row);
        Text progressText = texts.Length > 5 ? texts[5] : null;
        if (shortPixels && progressText != null)
        {
            progressText.color = new Color(1f, 0.35f, 0.28f, 1f);
            StyleGaugeTextGlow(progressText, new Color(1f, 0.2f, 0.14f, 1f));
        }
        else
            StylePixelListNumber(progressText, -1);
    }

    Text[] ConsumePixelRowTexts(GameObject row)
    {
        int id = row.GetInstanceID();
        Text[] texts;
        if (_consumePixelRowTexts.TryGetValue(id, out texts) && ConsumePixelRowTextsAlive(texts))
            return texts;

        texts = row.GetComponentsInChildren<Text>();
        PruneConsumePixelRowTexts();
        _consumePixelRowTexts[id] = texts;
        return texts;
    }

    static bool ConsumePixelRowTextsAlive(Text[] texts)
    {
        if (texts == null || texts.Length < 6)
            return false;
        return texts[0] != null && texts[2] != null && texts[4] != null && texts[5] != null;
    }

    void PruneConsumePixelRowTexts()
    {
        if (_consumePixelRowTexts.Count == 0)
            return;
        List<int> dead = null;
        foreach (KeyValuePair<int, Text[]> pair in _consumePixelRowTexts)
        {
            if (ConsumePixelRowTextsAlive(pair.Value))
                continue;
            if (dead == null)
                dead = new List<int>();
            dead.Add(pair.Key);
        }
        if (dead == null)
            return;
        for (int i = 0; i < dead.Count; i++)
            _consumePixelRowTexts.Remove(dead[i]);
    }

    // 所持一覧の顔に、生産の透かしと、作っている対象を乗せる。
    void PaintOwnedListAssignment(GameObject button, CharacterClass character)
    {
        if (button == null || character == null)
            return;
        ControllerCharacterSelectClass select = GetComponent<ControllerCharacterSelectClass>();
        Place place = Place.None;
        if (IsHospitalNurse(character.ID) || character.Whereabouts == Place.Hospital)
            place = Place.Hospital;
        else
            place = character.Whereabouts;
        if (select != null)
            select.PaintOwnedListAssignment(button, character.ID, place);
        if (place == Place.Battle)
        {
            ControllerCharacterSelectClass.GrayOutBattlePortrait(button);
            ControllerCharacterSelectClass.GrayOutBattleCaption(button);
        }
        else
            ControllerCharacterSelectClass.RestoreAssignedPortrait(button);
        ControllerCharacterSelectClass.SetIdleAuraPulse(button.transform, place == Place.None);
    }

    //TODO:TODO!
    //キャラクター生産のキャラクター所持数の表示
    public void ShowCharacterOwnedNum()
    {
        UpdateCharacterProductionStockLabels();

        GameObject gameObjectCharacterList = null;
        GameObject[] tag1_Objects;
        tag1_Objects = GameObject.FindGameObjectsWithTag("CharacterProduction");
        foreach (GameObject gameObject in tag1_Objects)
        {
            if (gameObject.name.Equals("ContentCharacterList"))
            {
                gameObjectCharacterList = gameObject;
            }
        }

        if (gameObjectCharacterList == null)
            return;

        Transform list = gameObjectCharacterList.transform;
        for (int childIndex = list.childCount - 1; childIndex >= 0; childIndex--)
        {
            Transform child = list.GetChild(childIndex);
            if (!child.name.StartsWith("OwnedCharacter"))
                Destroy(child.gameObject);
        }

        int shown = 0;
        bool added = false;
        KeptOwnedListIds.Clear();
        System.Action<CharacterClass> addOwned = null;
        addOwned = character =>
        {
            if (character == null || character.ID == 0 || character.OwnedNumMax == 0 || character.ImageTexture2D == null)
                return;

            string buttonName = "OwnedCharacter" + character.ID.ToString();
            Transform existing = list.Find(buttonName);
            if (existing != null)
            {
                RefreshOwnedListPortrait(existing, character);
                Text label = OwnedCountLabel(existing);
                if (label != null)
                    FitOwnedStockLabel(label, "所持 " + character.StockText(true), IsOwnedAtCap(character));
                RemoveWhiteFrame(existing);
                EnsureOwnedAttributeGlow(existing, character);
                PaintOwnedListAssignment(existing.gameObject, character);
                CatalogNewMark.Apply(existing, character);
                existing.SetSiblingIndex(shown);
                KeptOwnedListIds.Add(existing.GetInstanceID());
                shown++;
                return;
            }

            GameObject characterButton = Instantiate((GameObject)Resources.Load("PrefabButtonCharacterImage"), list) as GameObject;
            characterButton.name = buttonName;
            characterButton.transform.SetSiblingIndex(shown);
            RefreshOwnedListPortrait(characterButton.transform, character);
            Text createdLabel = characterButton.GetComponentInChildren<Text>();
            FitOwnedStockLabel(createdLabel, "所持 " + character.StockText(true), IsOwnedAtCap(character));
            EnsureOwnedAttributeGlow(characterButton.transform, character);
            PaintOwnedListAssignment(characterButton, character);
            CatalogNewMark.Apply(characterButton.transform, character);
            KeptOwnedListIds.Add(characterButton.transform.GetInstanceID());
            shown++;
            added = true;
        };
        for (int i = 1; i <= Constants.CHARACTERS_ALL_NUM; i++)
            addOwned(CharactersAll[i]);
        ImportedCharacters.ForEach(addOwned);
        ShareStageLibrary.ForEachCompanion(addOwned);

        bool removed = RemoveStaleOwnedListButtons(list);
        if (added || removed)
            LayoutRebuilder.ForceRebuildLayoutImmediate(list as RectTransform);
        PaintCharacterProductionBlack();
    }

    // 消した読み込みキャラのボタンは名前が OwnedCharacter のまま残る。絵だけ先に消えるので、オーラと文字が残る。
    static bool RemoveStaleOwnedListButtons(Transform list)
    {
        bool removed = false;
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            Transform child = list.GetChild(i);
            if (!child.name.StartsWith("OwnedCharacter"))
                continue;
            if (KeptOwnedListIds.Contains(child.GetInstanceID()))
                continue;
            ControllerCharacterSelectClass.ReleaseOwnedAssignment(child.gameObject);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
            removed = true;
        }
        return removed;
    }

    void PaintCharacterProductionBlack()
    {
        if (PanelCharacterProduction == null)
            return;
        Image[] images = PanelCharacterProduction.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (!IsCharacterProductionBackdrop(image))
                continue;
            if (image.color != Color.black)
                image.color = Color.black;
        }
        EnsureWhiteFrame(PanelCharacterProduction.transform.Find("PanelCharacterList"));
        Transform[] nodes = PanelCharacterProduction.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].name.Contains("ScrollViewConsumePixel"))
                EnsureWhiteFrame(nodes[i]);
        }
        PaintCharacterProductionTexts();
    }

    void PaintCharacterProductionTexts()
    {
        if (PanelCharacterProduction == null)
            return;
        Text[] texts = PanelCharacterProduction.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null)
                continue;
            string name = text.gameObject.name;
            if (name == "TextPixelNumR" || name == "TextPixelNumG" || name == "TextPixelNumB" || name == "TextPixelNum" || name == "ProductionWarning" || name == "CatalogNewMark"
                || name == "TextCharacterStock" || name == "TextCharacterStockDetail")
                continue;
            Transform parent = text.transform.parent;
            if (parent != null && parent.name.StartsWith("OwnedCharacter", StringComparison.Ordinal))
                continue;
            if (parent != null && parent.name == "ButtonAdUnlockCharacterSlot")
            {
                if (text.color != Color.black)
                    text.color = Color.black;
                continue;
            }
            if (text.color != Color.white)
                text.color = Color.white;
        }
    }

    static bool IsCharacterProductionBackdrop(Image image)
    {
        if (image == null || image.GetComponentInParent<Button>() != null)
            return false;
        string name = image.gameObject.name;
        if (name == "ImagePixelColor" || name == "Handle" || name == "WhiteFrame" || name == "AttributeGlow" || name == "AttributeGlowWide" || name == "CharacterOwnedAlertTone")
            return false;
        if (IsPixelListChrome(image.transform))
            return false;
        Transform parent = image.transform.parent;
        return parent == null || parent.name != "WhiteFrame";
    }

    static bool IsPixelListChrome(Transform node)
    {
        while (node != null)
        {
            string name = node.name;
            if (name == "NeonFrame" || name == "ChemGlow" || name == "ColorInkFrame")
                return true;
            node = node.parent;
        }
        return false;
    }

    static Sprite _whiteFrameSprite;

    struct OwnedListGlow
    {
        public Sprite Sprite;
        public float ScaleX;
        public float ScaleY;
    }

    static readonly Dictionary<int, OwnedListGlow> OwnedListGlows = new Dictionary<int, OwnedListGlow>();
    static readonly HashSet<int> KeptOwnedListIds = new HashSet<int>();

    public static void EnsureOwnedAttributeGlow(Transform button, CharacterClass character)
    {
        if (button == null || character == null || character.ImageTexture2D == null)
            return;
        float scaleX;
        float scaleY;
        Sprite glowSprite = OwnedListGlowSprite(character.ImageTexture2D, character.Size, out scaleX, out scaleY);
        if (glowSprite == null)
            return;

        Transform existing = button.Find("AttributeGlow");
        Image glow = existing != null ? existing.GetComponent<Image>() : null;
        Color color = OwnedAttributeGlowColor(character.CharacterType);
        if (glow != null && glow.sprite == glowSprite && glow.color == color)
            return;
        if (existing == null)
        {
            GameObject obj = new GameObject("AttributeGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button, false);
            glow = obj.GetComponent<Image>();
            glow.raycastTarget = false;
            glow.type = Image.Type.Simple;
            glow.preserveAspect = false;
            existing = obj.transform;
        }
        else
            glow = existing.GetComponent<Image>();
        if (glow == null)
            return;

        existing.SetAsFirstSibling();
        RectTransform rect = glow.rectTransform;
        float extraX = (scaleX - 1f) * 0.5f;
        float extraY = (scaleY - 1f) * 0.5f;
        if (extraX < 0f)
            extraX = 0f;
        if (extraY < 0f)
            extraY = 0f;
        rect.anchorMin = new Vector2(-extraX, -extraY);
        rect.anchorMax = new Vector2(1f + extraX, 1f + extraY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (glow.sprite != glowSprite)
            glow.sprite = glowSprite;
        if (glow.color != color)
            glow.color = color;
    }

    public static void RemoveAttributeGlow(Transform host)
    {
        if (host == null)
            return;
        Transform glow = host.Find("AttributeGlow");
        if (glow != null)
            UnityEngine.Object.Destroy(glow.gameObject);
        Transform wide = host.Find("AttributeGlowWide");
        if (wide != null)
            UnityEngine.Object.Destroy(wide.gameObject);
    }

    public static void ReleaseOwnedListGlow(int textureId)
    {
        if (textureId == 0)
            return;
        OwnedListGlow cached;
        if (!OwnedListGlows.TryGetValue(textureId, out cached))
            return;
        OwnedListGlows.Remove(textureId);
        IdleAuraPulse.ReleaseWide(cached.Sprite);
        if (cached.Sprite == null)
            return;
        Texture glowTexture = cached.Sprite.texture;
        DestroyRuntime(cached.Sprite);
        if (glowTexture != null)
            DestroyRuntime(glowTexture);
    }

    static Sprite OwnedListGlowSprite(Texture2D texture, int size, out float scaleX, out float scaleY)
    {
        scaleX = 1f;
        scaleY = 1f;
        if (texture == null || size < 1)
            return null;
        if (size > texture.width)
            size = texture.width;
        if (size > texture.height)
            size = texture.height;
        if (size < 1)
            return null;

        int key = texture.GetInstanceID();
        OwnedListGlow cached;
        if (OwnedListGlows.TryGetValue(key, out cached))
        {
            scaleX = cached.ScaleX;
            scaleY = cached.ScaleY;
            return cached.Sprite;
        }

        Sprite probe = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        MarkRuntime(probe);
        Sprite glow = PixelWorkerFx.CreateListOutline(probe, out scaleX, out scaleY);
        DestroyRuntime(probe);
        if (glow != null)
        {
            MarkRuntime(glow);
            if (glow.texture != null)
                MarkRuntime(glow.texture);
        }
        OwnedListGlows[key] = new OwnedListGlow { Sprite = glow, ScaleX = scaleX, ScaleY = scaleY };
        return glow;
    }

    static Color OwnedAttributeGlowColor(CharacterType type)
    {
        switch (type)
        {
            case CharacterType.Fire:
                return new Color(1f, 0.22f, 0.14f, 0.95f);
            case CharacterType.Grass:
                return new Color(0.2f, 1f, 0.28f, 0.95f);
            case CharacterType.Water:
                return new Color(0.25f, 0.5f, 1f, 0.95f);
            case CharacterType.Light:
                return new Color(1f, 0.92f, 0.2f, 0.95f);
            case CharacterType.Dark:
                return new Color(0.72f, 0.28f, 1f, 0.95f);
            default:
                return new Color(0.86f, 0.86f, 0.9f, 0.8f);
        }
    }

    static void RemoveWhiteFrame(Transform target)
    {
        if (target == null)
            return;
        Transform frame = target.Find("WhiteFrame");
        if (frame != null)
            UnityEngine.Object.Destroy(frame.gameObject);
    }

    static void EnsureWhiteFrame(Transform target)
    {
        if (target == null || target.Find("WhiteFrame") != null)
            return;
        GameObject root = new GameObject("WhiteFrame", typeof(RectTransform));
        root.transform.SetParent(target, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        const float thickness = 3f;
        AddWhiteEdge(root.transform, "Top", true, true, thickness);
        AddWhiteEdge(root.transform, "Bottom", true, false, thickness);
        AddWhiteEdge(root.transform, "Left", false, false, thickness);
        AddWhiteEdge(root.transform, "Right", false, true, thickness);
        root.transform.SetAsLastSibling();
    }

    static void AddWhiteEdge(Transform parent, string name, bool horizontal, bool end, float thickness)
    {
        GameObject edgeObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        edgeObject.transform.SetParent(parent, false);
        Image image = edgeObject.GetComponent<Image>();
        image.sprite = WhiteFrameSprite();
        image.color = Color.white;
        image.raycastTarget = false;
        LayoutButtonNeonEdge(parent, name, horizontal, end, thickness, 0f);
    }

    static Sprite WhiteFrameSprite()
    {
        if (_whiteFrameSprite != null)
            return _whiteFrameSprite;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Point;
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _whiteFrameSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        _whiteFrameSprite.hideFlags = HideFlags.HideAndDontSave;
        return _whiteFrameSprite;
    }

    static bool IsOwnedAtCap(CharacterClass character)
    {
        if (character == null)
            return false;
        character.EnsureStock();
        return character.Stock.Total >= BattleBalanceConfig.MaxOwnedCount;
    }

    static void FitOwnedStockLabel(Text label, string text, bool atCap)
    {
        if (label == null)
            return;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -64f);
        rect.sizeDelta = new Vector2(150f, 72f);
        label.alignment = TextAnchor.UpperCenter;
        label.alignByGeometry = false;
        label.lineSpacing = 0.9f;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.resizeTextForBestFit = false;
        label.fontSize = 18;
        label.text = text;
        label.color = atCap ? OwnedCapTextColor : Color.white;
    }

    static Text OwnedCountLabel(Transform button)
    {
        Text[] labels = button.GetComponentsInChildren<Text>();
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name != "ProductionWarning" && labels[i].gameObject.name != "CatalogNewMark")
                return labels[i];
        }
        return null;
    }


    //広告の表示
    public void ShowAd()
    {
        // 最新バージョン移行時のエラー回避のため、一時的にコメントアウト中
        UnityEngine.Debug.LogWarning("【デバッグ】Unity 6移行エラーのため、広告表示処理はコメントアウトされています。");

        /*
        if(Advertisement.IsReady())
        {
            //Advertisement.GetPlacementState();
            Advertisement.Show();
            //return true;
        }
        //return false;
        */
    }

    PersonClass PersonAt(int id)
    {
        return PersonClass.Find(People, id);
    }

    public PersonClass GetPerson(int id)
    {
        return PersonAt(id);
    }

    public PersonBalanceConfig GetPersonBalance()
    {
        return PersonBalance;
    }

    public int PersonCount()
    {
        return PersonIds.Count;
    }

    ulong RgbSlotOutput(uint[] people, uint[] characters, int channel, Action<int, ulong, bool> onSlot = null)
    {
        ulong sum = 0;
        int length = people != null ? people.Length : 0;
        for (int i = 1; i < length; i++)
        {
            if (people[i] != 0)
            {
                PersonClass person = PersonAt((int)people[i]);
                if (person == null)
                    continue;
                long amount = person.RgbAmount(channel, PersonBalance);
                if (amount < 0)
                    amount = 0;
                amount = ScaleIdle(amount, channel);
                person.AddRgbProduced(channel, amount, PersonBalance);
                if (sum > ulong.MaxValue - (ulong)amount)
                    sum = ulong.MaxValue;
                else
                    sum += (ulong)amount;
                if (onSlot != null && amount > 0)
                    onSlot(i, (ulong)amount, true);
                continue;
            }
            if (characters != null && i < characters.Length)
            {
                ulong produced = HelpCreates(characters[i], channel);
                long scaled = ScaleIdle(produced > (ulong)long.MaxValue ? long.MaxValue : (long)produced, channel);
                produced = scaled < 0 ? 0 : (ulong)scaled;
                sum += produced;
                if (onSlot != null && produced > 0)
                    onSlot(i, produced, false);
            }
        }
        return sum;
    }

    uint PixelYield(int index)
    {
        if (index < 1 || index >= PersonIdProductionPixel.Length)
            return 0;
        int r = ColorByte(ColorProductionPixel[index].r);
        int g = ColorByte(ColorProductionPixel[index].g);
        int b = ColorByte(ColorProductionPixel[index].b);
        if (PersonIdProductionPixel[index] != 0)
        {
            PersonClass person = PersonAt((int)PersonIdProductionPixel[index]);
            if (person == null)
                return 0;
            return StillBonus.AddPixel(ToUint(person.PixelAmount(r, g, b, PersonBalance)));
        }
        CharacterClass character = CharacterOf(CharactersIDProductionPixel[index]);
        if (character == null || character.ID == 0)
            return 0;
        return StillBonus.AddPixel(PixelCreateAmount(character, r, g, b));
    }

    uint PixelCreateAmount(CharacterClass character, int r, int g, int b)
    {
        if (character == null)
            return 0;
        uint amount = character.GetCreatePixels((ushort)r, (ushort)g, (ushort)b);
        if (character.OwnedNumCur < 1)
            amount = HalfCeilMin1(amount);
        return amount;
    }

    void BlinkZeroOwnedWorkers()
    {
        List<ShownProductionWorker> workers = ShownProductionWorker.Active;
        if (workers.Count == 0)
            return;
        float wave = Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.5f) * 0.5f + 0.5f;
        float alpha = Mathf.Lerp(0.15f, 1f, wave);
        for (int i = workers.Count - 1; i >= 0; i--)
        {
            ShownProductionWorker shown = workers[i];
            if (shown == null)
            {
                workers.RemoveAt(i);
                continue;
            }
            bool blink = shown.PersonId == 0 && shown.CharacterId != 0 && OwnsNone(shown.CharacterId)
                && !IsPixelColorCharacter(shown);
            CanvasGroup group = shown.GetComponent<CanvasGroup>();
            if (!blink)
            {
                if (group != null && group.alpha != 1f)
                    group.alpha = 1f;
                continue;
            }
            if (group == null)
            {
                group = shown.gameObject.AddComponent<CanvasGroup>();
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            group.alpha = alpha;
        }
    }

    static bool IsPixelColorCharacter(ShownProductionWorker shown)
    {
        return shown != null && shown.name.Contains("ButtonCharacterColor");
    }

    bool OwnsNone(uint id)
    {
        if (id == 0)
            return false;
        CharacterClass character = CharacterOf(id);
        return character != null && character.OwnedNumCur < 1;
    }

    static uint ToUint(long value)
    {
        if (value <= 0)
            return 0;
        if (value > uint.MaxValue)
            return uint.MaxValue;
        return (uint)value;
    }

    void GrantCompletedCharacter(int index, CharacterClass produced)
    {
        if (produced == null)
            return;
        uint personId = index >= 0 && index < PersonIdProductionCharacter.Length ? PersonIdProductionCharacter[index] : 0;
        uint workerId = index >= 0 && index < CharactersIDProductionCharacter.Length ? CharactersIDProductionCharacter[index] : 0;
        PersonClass person = personId == 0 ? null : PersonAt((int)personId);
        bool workerIsPerson = person != null;
        bool self = !workerIsPerson && workerId == produced.ID;
        bool author = workerIsPerson && produced.AuthorPersonId == person.Id;
        int before = produced.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)produced.OwnedNumCur;
        produced.GainOwnedTier(PersonFormulas.CompletionTier(workerIsPerson, self, author), 1, BattleBalance.MaxLives);
        int after = produced.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)produced.OwnedNumCur;
        if (after > before)
            NoteCharacterCompletions(after - before);
        if (workerIsPerson && after > before)
            person.AddCharacterCompletion(produced.OpaquePixelCount(), PersonBalance);
        if (after > before && produced.AuthorPersonId > 0)
            AddAuthoredCompletions(PersonAt(produced.AuthorPersonId), after - before);
        if (after > before)
            RefreshMessages();
    }

    public void GrantPersonBattleFloor()
    {
        if (ActiveBattlePartySet < 1 || ActiveBattlePartySet >= BattlePartyPersonIds.GetLength(0))
            return;
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            PersonClass person = PersonAt((int)BattlePartyPersonIds[ActiveBattlePartySet, slot]);
            if (person != null)
                person.AddBattleFloor(PersonBalance);
        }
    }

    public uint GetBattlePartyPerson(int setIndex, int slot)
    {
        if (!IsBattlePersonSlot(setIndex, slot))
            return 0;
        return BattlePartyPersonIds[setIndex, slot];
    }

    public bool SetBattlePartyPerson(int setIndex, int slot, uint personId)
    {
        if (!IsBattlePersonSlot(setIndex, slot))
            return false;
        if (setIndex == ActiveBattlePartySet)
            return false;
        if (personId != 0 && (PersonAt((int)personId) == null || IsHospitalPerson(personId)))
            return false;
        if (personId != 0)
        {
            for (int other = 1; other <= Constants.BATTLE_PERSON_SLOT_NUM; other++)
            {
                if (other != slot && BattlePartyPersonIds[setIndex, other] == personId)
                    BattlePartyPersonIds[setIndex, other] = 0;
            }
        }
        BattlePartyPersonIds[setIndex, slot] = personId;
        return true;
    }

    bool IsBattlePersonSlot(int setIndex, int slot)
    {
        return setIndex >= 1 && setIndex <= Constants.BATTLE_PARTY_SET_NUM
            && slot >= 1 && slot <= Constants.BATTLE_PERSON_SLOT_NUM;
    }

    public bool IsPersonSortieing(int personId)
    {
        if (personId <= 0 || ActiveBattlePartySet < 1 || ActiveBattlePartySet > Constants.BATTLE_PARTY_SET_NUM)
            return false;
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            if (BattlePartyPersonIds[ActiveBattlePartySet, slot] == (uint)personId)
                return true;
        }
        return false;
    }

    void ReleasePeopleFromProduction(int setIndex)
    {
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return;
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            uint personId = BattlePartyPersonIds[setIndex, slot];
            if (personId != 0)
                ClearPersonFromProduction(personId);
        }
    }

    public void AssignProductionPerson(Button button, int personId)
    {
        if (button == null || PersonAt(personId) == null || IsPersonSortieing(personId))
            return;
        ReleaseHospitalPerson((uint)personId);
        ClearPersonFromProduction((uint)personId);
        if (button.name.StartsWith("ButtonRProductionHelpCharacter"))
            AssignRgbPerson(PersonIdHelpProductionR, CharactersIDHelpProductionR, button, personId);
        else if (button.name.StartsWith("ButtonGProductionHelpCharacter"))
            AssignRgbPerson(PersonIdHelpProductionG, CharactersIDHelpProductionG, button, personId);
        else if (button.name.StartsWith("ButtonBProductionHelpCharacter"))
            AssignRgbPerson(PersonIdHelpProductionB, CharactersIDHelpProductionB, button, personId);
        else if (button.name.Contains("ButtonPixelProductionCharacter"))
        {
            int index = ProductionSlotIndex(button.name);
            if (index < 1 || index >= CharactersIDProductionPixel.Length)
                return;
            ReleaseWorkerCharacter(CharactersIDProductionPixel, index);
            CharactersIDProductionPixel[index] = 0;
            PersonIdProductionPixel[index] = (uint)personId;
        }
        else if (button.name.Contains("ButtonCharacterProductionCharacter"))
        {
            int index = ProductionSlotIndex(button.name);
            if (index < 1 || index >= CharactersIDProductionCharacter.Length)
                return;
            ReleaseWorkerCharacter(CharactersIDProductionCharacter, index);
            CharactersIDProductionCharacter[index] = 0;
            PersonIdProductionCharacter[index] = (uint)personId;
        }
        PaintPerson(button, PersonAt(personId));
        SyncPersonSkillBar(button);
    }

    void AssignRgbPerson(uint[] people, uint[] characters, Button button, int personId)
    {
        int index = int.Parse(button.name.Substring(button.name.Length - 1, 1));
        ReleaseWorkerCharacter(characters, index);
        characters[index] = 0;
        people[index] = (uint)personId;
    }

    void ReleaseWorkerCharacter(uint[] characters, int index)
    {
        if (characters == null || index < 1 || index >= characters.Length || characters[index] == 0)
            return;
        CharacterClass previous = CharacterOf(characters[index]);
        if (previous != null)
            previous.Whereabouts = Place.None;
    }

    void ClearPersonFromProduction(uint personId)
    {
        ClearPerson(PersonIdHelpProductionR, personId);
        ClearPerson(PersonIdHelpProductionG, personId);
        ClearPerson(PersonIdHelpProductionB, personId);
        ClearPerson(PersonIdProductionPixel, personId);
        ClearPerson(PersonIdProductionCharacter, personId);
    }

    static void ClearPerson(uint[] slots, uint personId)
    {
        if (slots == null)
            return;
        for (int i = 1; i < slots.Length; i++)
        {
            if (slots[i] == personId)
                slots[i] = 0;
        }
    }

    public void ClearProductionPerson(Button button)
    {
        if (button == null)
            return;
        if (button.name.StartsWith("ButtonRProductionHelpCharacter"))
            ClearRgbPerson(PersonIdHelpProductionR, button);
        else if (button.name.StartsWith("ButtonGProductionHelpCharacter"))
            ClearRgbPerson(PersonIdHelpProductionG, button);
        else if (button.name.StartsWith("ButtonBProductionHelpCharacter"))
            ClearRgbPerson(PersonIdHelpProductionB, button);
        else if (button.name.Contains("ButtonPixelProductionCharacter"))
        {
            int index = ProductionSlotIndex(button.name);
            if (index >= 1 && index < PersonIdProductionPixel.Length)
            PersonIdProductionPixel[index] = 0;
        }
        else if (button.name.Contains("ButtonCharacterProductionCharacter"))
        {
            int index = ProductionSlotIndex(button.name);
            if (index >= 1 && index < PersonIdProductionCharacter.Length)
            PersonIdProductionCharacter[index] = 0;
        }
        HidePersonPortrait(button);
        if (button.image != null)
        {
            button.image.sprite = null;
            if (button.name.StartsWith("ButtonRProductionHelpCharacter"))
                button.image.color = new Color(50f / 255f, 0f, 0f, 1f);
            else if (button.name.StartsWith("ButtonGProductionHelpCharacter"))
                button.image.color = new Color(0f, 50f / 255f, 0f, 1f);
            else if (button.name.StartsWith("ButtonBProductionHelpCharacter"))
                button.image.color = new Color(0f, 0f, 50f / 255f, 1f);
            else
                button.image.color = new Color(1f, 1f, 1f, 0f);
        }
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.text = "+";
            if (!button.name.StartsWith("ButtonRProductionHelpCharacter")
                && !button.name.StartsWith("ButtonGProductionHelpCharacter")
                && !button.name.StartsWith("ButtonBProductionHelpCharacter"))
                label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        }
        SyncPersonSkillBar(button);
    }

    static void ClearRgbPerson(uint[] people, Button button)
    {
        int index = int.Parse(button.name.Substring(button.name.Length - 1, 1));
        if (index >= 1 && index < people.Length)
            people[index] = 0;
    }

    void NormalizePersonAssignments()
    {
        bool[] used = new bool[PersonIds.Count + 1];
        NormalizeSlot(PersonIdHelpProductionR, CharactersIDHelpProductionR, used);
        NormalizeSlot(PersonIdHelpProductionG, CharactersIDHelpProductionG, used);
        NormalizeSlot(PersonIdHelpProductionB, CharactersIDHelpProductionB, used);
        NormalizeSlot(PersonIdProductionPixel, CharactersIDProductionPixel, used);
        NormalizeSlot(PersonIdProductionCharacter, CharactersIDProductionCharacter, used);
        for (int set = 1; set <= Constants.BATTLE_PARTY_SET_NUM; set++)
        {
            bool[] inSet = new bool[PersonIds.Count + 1];
            for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
            {
                int id = (int)BattlePartyPersonIds[set, slot];
                if (PersonAt(id) == null || inSet[id])
                {
                    BattlePartyPersonIds[set, slot] = 0;
                    continue;
                }
                inSet[id] = true;
            }
        }
    }

    void NormalizeSlot(uint[] people, uint[] characters, bool[] used)
    {
        if (people == null)
            return;
        for (int i = 1; i < people.Length; i++)
        {
            int id = (int)people[i];
            if (id == 0)
                continue;
            if (PersonAt(id) == null || used[id])
            {
                people[i] = 0;
                continue;
            }
            used[id] = true;
            if (characters != null && i < characters.Length && characters[i] != 0)
            {
                ReleaseWorkerCharacter(characters, i);
                characters[i] = 0;
            }
        }
    }

    void PaintHelpWorker(string buttonName, uint personId, uint characterId)
    {
        ForEachNamedButton(buttonName, button =>
        {
            SyncPersonSkillBar(button);
            if (personId != 0)
            {
                ShowWorkerPerson(button, PersonAt((int)personId));
                return;
            }
            if (characterId == 0)
                return;
            PaintHelpCharacter(button, characterId);
        });
    }

    static void RememberShownWorker(Button button, uint personId, uint characterId, Sprite ownedSprite)
    {
        ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
        if (shown == null)
            shown = button.gameObject.AddComponent<ShownProductionWorker>();
        shown.PersonId = personId;
        shown.CharacterId = characterId;
        shown.OwnedSprite = ownedSprite;
    }

    static readonly HashSet<int> RuntimeObjectIds = new HashSet<int>();

    public static void MarkRuntime(UnityEngine.Object obj)
    {
        if (obj != null)
            RuntimeObjectIds.Add(obj.GetInstanceID());
    }

    public static void DestroyRuntime(UnityEngine.Object obj)
    {
        if (obj == null)
            return;
        if (!RuntimeObjectIds.Remove(obj.GetInstanceID()))
            return;
        Destroy(obj);
    }

    static void ReleaseOwnedWorkerSprite(Button button, ShownProductionWorker shown)
    {
        if (shown == null || shown.OwnedSprite == null)
            return;
        if (button != null && button.image != null && button.image.sprite == shown.OwnedSprite)
            button.image.sprite = null;
        DestroyRuntime(shown.OwnedSprite);
        shown.OwnedSprite = null;
    }

    public static void ShowAssignedCharacter(Button button, CharacterClass character)
    {
        if (button == null)
            return;
        if (character == null || character.ImageTexture2D == null)
        {
            ReleaseButtonCharacterSprite(button);
            return;
        }
        ShowOwnedCharacter(button, character);
    }

    public static void ShowAssignedPerson(Button button, PersonClass person)
    {
        if (button == null)
            return;
        if (person == null)
        {
            ReleaseButtonCharacterSprite(button);
            return;
        }
        if (IsHospitalNurseButton(button))
        {
            Transform portrait = button.transform.Find("PersonPortrait");
            if (portrait == null || !portrait.gameObject.activeSelf)
            {
                ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
                if (shown != null)
                    shown.PersonId = 0;
            }
        }
        ShowWorkerPerson(button, person);
    }

    static void ShowOwnedCharacter(Button button, CharacterClass character)
    {
        if (button == null || button.image == null || character == null || character.ImageTexture2D == null)
            return;
        ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
        if (shown != null && shown.PersonId == 0 && shown.CharacterId == character.ID
            && shown.OwnedSprite != null && button.image.sprite == shown.OwnedSprite
            && shown.OwnedSprite.texture == character.ImageTexture2D)
            return;

        HidePersonPortrait(button);
        Sprite previous = button.image.sprite;
        bool released = shown != null && previous != null && previous == shown.OwnedSprite;
        if (released)
            ReleaseOwnedWorkerSprite(button, shown);
        Sprite sprite = Sprite.Create(character.ImageTexture2D, new Rect(0f, 0f, character.Size, character.Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        MarkRuntime(sprite);
        button.image.sprite = sprite;
        button.image.type = Image.Type.Simple;
        button.image.preserveAspect = false;
        button.image.color = Color.white;
        if (!released && previous != null && previous != sprite)
            DestroyRuntime(previous);
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "";
        RememberShownWorker(button, 0, character.ID, sprite);
    }

    static void ShowWorkerPerson(Button button, PersonClass person)
    {
        if (button == null || person == null)
            return;
        ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
        if (shown != null && shown.PersonId == (uint)person.Id && shown.CharacterId == 0 && shown.OwnedSprite == null)
            return;
        ReleaseOwnedWorkerSprite(button, shown);
        PaintPerson(button, person);
        RememberShownWorker(button, (uint)person.Id, 0, null);
    }

    static void ClearWorkerFace(Button button, string emptyLabel)
    {
        if (button == null || button.image == null)
            return;
        ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
        Sprite previous = button.image.sprite;
        bool released = shown != null && previous != null && previous == shown.OwnedSprite;
        ReleaseOwnedWorkerSprite(button, shown);
        HidePersonPortrait(button);
        button.image.sprite = null;
        button.image.color = new Color(1f, 1f, 1f, 0f);
        if (!released && previous != null)
            DestroyRuntime(previous);
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.text = emptyLabel;
            label.color = new Color(0.93f, 0.94f, 0.96f, 1f);
        }
        if (shown != null)
        {
            shown.PersonId = 0;
            shown.CharacterId = 0;
            shown.OwnedSprite = null;
        }
    }

    public static void TakeButtonSprite(Button button, uint characterId, Sprite sprite)
    {
        if (button == null || button.image == null || sprite == null || characterId == 0)
            return;
        ShownProductionWorker shown = button.GetComponent<ShownProductionWorker>();
        Sprite previous = button.image.sprite;
        bool released = shown != null && previous != null && previous == shown.OwnedSprite;
        if (released)
            ReleaseOwnedWorkerSprite(button, shown);
        HidePersonPortrait(button);
        button.image.sprite = sprite;
        button.image.color = Color.white;
        if (!released && previous != null && previous != sprite)
            DestroyRuntime(previous);
        RememberShownWorker(button, 0, characterId, sprite);
    }

    public static void ReleaseButtonCharacterSprite(Button button)
    {
        ClearWorkerFace(button, "+");
    }

    static void ReplaceRawTexture(RawImage image, Texture next)
    {
        if (image == null)
        {
            if (next != null)
                DestroyRuntime(next);
            return;
        }
        Texture previous = image.texture;
        image.texture = next;
        if (previous != null && previous != next)
            DestroyRuntime(previous);
    }

    void ResetColorCharacterButton(GameObject buttonObject)
    {
        if (buttonObject == null)
            return;
        Button button = buttonObject.GetComponent<Button>();
        if (button != null)
            ReleaseButtonCharacterSprite(button);
        else
        {
            Image image = buttonObject.GetComponent<Image>();
            if (image != null)
            {
                Sprite previous = image.sprite;
                image.sprite = null;
                if (previous != null)
                    DestroyRuntime(previous);
                image.color = new Color(0.75f, 0.75f, 0.75f);
            }
        }
        if (button != null && button.image != null)
            button.image.color = new Color(0.75f, 0.75f, 0.75f);
        Text label = buttonObject.GetComponentInChildren<Text>();
        if (label != null)
            label.text = "+";
        RawImage raw = buttonObject.GetComponentInChildren<RawImage>();
        if (raw != null)
        {
            ReplaceRawTexture(raw, null);
            raw.color = new Color(0f, 0f, 0f, 0f);
        }
    }

    public static void ForEachNamedButton(string buttonName, System.Action<Button> action)
    {
        if (string.IsNullOrEmpty(buttonName) || action == null)
            return;
        ControllerProduction owner = _productionUiOwner;
        if (owner != null)
        {
            owner.EnsureProductionUiCache();
            owner.VisitNamedButtons(buttonName, action);
            return;
        }
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !button.gameObject.scene.IsValid())
                continue;
            if (!NamedButtonMatches(button.name, buttonName))
                continue;
            action(button);
        }
    }

    void VisitNamedButtons(string buttonName, System.Action<Button> action)
    {
        List<Button> buttons;
        if (!_namedButtons.TryGetValue(buttonName, out buttons) || buttons == null)
            return;
        for (int i = 0; i < buttons.Count; i++)
        {
            Button button = buttons[i];
            if (button == null)
                continue;
            action(button);
        }
    }

    static bool NamedButtonMatches(string name, string buttonName)
    {
        return name == buttonName || name.StartsWith(buttonName + " ", System.StringComparison.Ordinal);
    }

    void InvalidateProductionUiCache()
    {
        _productionUiCacheValid = false;
    }

    void EnsureProductionUiCache()
    {
        if (_productionUiCacheValid)
            return;
        RebuildProductionUiCache();
    }

    void RebuildProductionUiCache()
    {
        _productionUiCacheValid = false;
        for (int i = 0; i <= Constants.PRODUCTION_SLOT_MAX; i++)
        {
            _pixelProductionRows[i] = null;
            _pixelWorkerButtons[i] = null;
            _pixelSkillBarButtons[i] = null;
            _characterWorkerButtons[i] = null;
            _characterConsumeScrollViews[i] = null;
            _characterSpeedUpButtons[i] = null;
            _characterSpeedDownButtons[i] = null;
            _characterConsumeTapWired[i] = false;
            if (_pixelProductionRowMatches[i] != null)
                _pixelProductionRowMatches[i].Clear();
        }
        _characterViewCount = 0;
        _namedButtons.Clear();

        GameObject pixelListObject = GameObject.Find("ContentPixelProductionList");
        Transform pixelList = pixelListObject != null ? pixelListObject.transform : null;
        _productionUiCacheHasPixelList = pixelList != null;
        if (pixelList != null)
            CachePixelProductionRows(pixelList);

        GameObject characterListObject = GameObject.Find("ContentCharacterProductionList");
        Transform characterList = characterListObject != null ? characterListObject.transform : null;
        _productionUiCacheHasCharacterList = characterList != null;
        if (characterList != null)
            CacheCharacterProductionRows(characterList);

        CacheNamedButtons();
        _productionUiCacheValid = true;
    }

    void CachePixelProductionRows(Transform pixelList)
    {
        for (int i = 0; i < pixelList.childCount; i++)
        {
            Transform child = pixelList.GetChild(i);
            if (child == null)
                continue;
            string rowName = child.name;
            if (!rowName.StartsWith("PrefabOnePixelProduction", System.StringComparison.Ordinal))
                continue;
            int index = CachedProductionRowIndex(rowName);
            if (index < 1 || index > Constants.PRODUCTION_SLOT_MAX)
                continue;
            if (_pixelProductionRows[index] == null && rowName == "PrefabOnePixelProduction" + index.ToString("00"))
            {
                _pixelProductionRows[index] = child.gameObject;
                _pixelSkillBarButtons[index] = FirstButtonInChildren(child);
            }
            if (_pixelWorkerButtons[index] == null)
                _pixelWorkerButtons[index] = FindNamedWorkerButton(child, "ButtonPixelProductionCharacter");
            AddPixelProductionRowMatch(index, child.gameObject);
        }

        Scene scene = gameObject.scene;
        if (!scene.IsValid())
            return;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            Transform[] nodes = roots[r].GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                Transform node = nodes[i];
                if (node == null)
                    continue;
                string rowName = node.name;
                if (!rowName.StartsWith("PrefabOnePixelProduction", System.StringComparison.Ordinal))
                    continue;
                int index = CachedProductionRowIndex(rowName);
                if (index < 1 || index > Constants.PRODUCTION_SLOT_MAX)
                    continue;
                string exact = "PrefabOnePixelProduction" + index.ToString("00");
                if (rowName != exact && !rowName.StartsWith(exact + " ", System.StringComparison.Ordinal))
                    continue;
                if (_pixelProductionRows[index] == null && rowName == exact)
                    _pixelProductionRows[index] = node.gameObject;
                AddPixelProductionRowMatch(index, node.gameObject);
            }
        }
    }

    void AddPixelProductionRowMatch(int index, GameObject row)
    {
        if (row == null)
            return;
        List<GameObject> matches = _pixelProductionRowMatches[index];
        if (matches == null)
        {
            matches = new List<GameObject>();
            _pixelProductionRowMatches[index] = matches;
        }
        for (int i = 0; i < matches.Count; i++)
        {
            if (matches[i] == row)
                return;
        }
        matches.Add(row);
    }

    void CacheCharacterProductionRows(Transform characterList)
    {
        foreach (Transform slot in characterList)
        {
            if (slot == null)
                continue;
            if (slot.name.StartsWith("PrefabOneCharacterProduction", System.StringComparison.Ordinal))
            {
                int slotIndex = CachedProductionRowIndex(slot.name);
                if (slotIndex >= 1 && slotIndex <= Constants.PRODUCTION_SLOT_MAX && _characterWorkerButtons[slotIndex] == null)
                    _characterWorkerButtons[slotIndex] = FindNamedWorkerButton(slot, "ButtonCharacterProductionCharacter");
            }
            RawImage progressImage = null;
            Transform consumeContent = null;
            Transform consumeScrollView = null;
            int productionIndex = -1;
            foreach (Transform child in slot)
            {
                if (child.name.Contains("RawImageCharacterProduction"))
                {
                    productionIndex = ProductionSlotIndex(child.name);
                    progressImage = child.GetComponent<RawImage>();
                }
                if (child.name.Contains("ScrollViewConsumePixel"))
                {
                    if (productionIndex < 0)
                        productionIndex = ProductionSlotIndex(child.name);
                    consumeScrollView = child;
                    consumeContent = FindConsumePixelContent(child);
                }
            }
            if (productionIndex >= 1 && productionIndex <= Constants.PRODUCTION_SLOT_MAX)
            {
                if (_characterWorkerButtons[productionIndex] == null)
                    _characterWorkerButtons[productionIndex] = FindNamedWorkerButton(slot, "ButtonCharacterProductionCharacter");
            }
            if (productionIndex < 0)
                continue;
            if (_characterViewCount >= _characterViewIndices.Length)
                continue;
            _characterViewIndices[_characterViewCount] = productionIndex;
            _characterProgressImages[_characterViewCount] = progressImage;
            _characterConsumeContents[_characterViewCount] = consumeContent;
            _characterConsumeScrollViews[_characterViewCount] = consumeScrollView;
            _characterSpeedUpButtons[_characterViewCount] = FindPixelSpeedButton(slot, "ButtonSpeedUpCharacterProductionLeft");
            _characterSpeedDownButtons[_characterViewCount] = FindPixelSpeedButton(slot, "ButtonSpeedUpCharacterProductionRight");
            _characterConsumeTapWired[_characterViewCount] = false;
            _characterViewCount++;
        }
    }

    static int CachedProductionRowIndex(string name)
    {
        if (string.IsNullOrEmpty(name))
            return -1;
        int space = name.IndexOf(' ');
        if (space > 0)
            name = name.Substring(0, space);
        return ProductionSlotIndex(name);
    }

    static Button FirstButtonInChildren(Transform row)
    {
        if (row == null)
            return null;
        Button[] buttons = row.GetComponentsInChildren<Button>();
        if (buttons == null || buttons.Length == 0)
            return null;
        return buttons[0];
    }

    static Button FindNamedWorkerButton(Transform row, string namePart)
    {
        if (row == null)
            return null;
        Button[] buttons = row.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].name.Contains(namePart))
                return buttons[i];
        }
        return null;
    }

    void CacheNamedButtons()
    {
        Scene scene = gameObject.scene;
        if (!scene.IsValid())
            return;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            Button[] buttons = roots[r].GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || !button.gameObject.scene.IsValid())
                    continue;
                RememberNamedButton(button);
            }
        }
    }

    void RememberNamedButton(Button button)
    {
        string name = button.name;
        AddNamedButton(name, button);
        int space = name.IndexOf(' ');
        if (space > 0)
            AddNamedButton(name.Substring(0, space), button);
    }

    void AddNamedButton(string key, Button button)
    {
        if (string.IsNullOrEmpty(key) || button == null)
            return;
        List<Button> list;
        if (!_namedButtons.TryGetValue(key, out list) || list == null)
        {
            list = new List<Button>();
            _namedButtons[key] = list;
        }
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == button)
                return;
        }
        list.Add(button);
    }

    public static void PaintPerson(Button button, PersonClass person)
    {
        if (button == null || button.image == null || person == null)
            return;
        Sprite portrait = PersonPortraits.SpriteOf(person.Id);
        button.image.type = Image.Type.Simple;
        button.image.preserveAspect = false;
        Text label = button.GetComponentInChildren<Text>();
        if (portrait != null)
        {
            if (button.name.Contains("Production") || IsHospitalNurseButton(button))
            {
                ShowPersonPortrait(button, portrait, PersonFrameColors(person));
                button.image.sprite = null;
                button.image.color = new Color(1f, 1f, 1f, 0f);
            }
            else
            {
                HidePersonPortrait(button);
                button.image.sprite = portrait;
                button.image.color = Color.white;
            }
            if (label != null)
                label.text = "";
            return;
        }

        HidePersonPortrait(button);
        button.image.sprite = null;
        button.image.color = PersonColor(person.Id);
        if (label != null)
        {
            label.text = person.Name;
            label.color = person.Id == PersonIds.TeacherBlack ? Color.white : new Color(0.1f, 0.1f, 0.1f, 1f);
        }
    }

    public static void HidePersonPortrait(Button button)
    {
        if (button == null)
            return;
        Transform portrait = button.transform.Find("PersonPortrait");
        if (portrait != null)
            portrait.gameObject.SetActive(false);
    }

    static readonly Dictionary<int, Sprite> PersonFrameSprites = new Dictionary<int, Sprite>();
    const float PersonFrameSolid = 4f;
    const float PersonFrameBlur = 3f;
    const float PersonFrameThickness = PersonFrameSolid + PersonFrameBlur;

    static void ShowPersonPortrait(Button button, Sprite sprite, Color[] frameColors)
    {
        const float lift = 18f;
        Transform existing = button.transform.Find("PersonPortrait");
        Image image;
        if (existing == null)
        {
            GameObject obj = new GameObject("PersonPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(button.transform, false);
            image = obj.GetComponent<Image>();
            image.raycastTarget = false;
        }
        else
            image = existing.GetComponent<Image>();

        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, lift);
        rect.sizeDelta = new Vector2(0f, 0f);
        AspectRatioFitter fitter = image.GetComponent<AspectRatioFitter>();
        if (fitter == null)
            fitter = image.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        fitter.aspectRatio = 1f;
        image.sprite = sprite;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.gameObject.SetActive(true);
        image.transform.SetAsFirstSibling();
        EnsurePersonFrame(image.transform, frameColors);
    }

    public static void ApplyPersonAttributeFrame(Transform portrait, PersonClass person)
    {
        if (portrait == null)
            return;
        if (person == null)
        {
            RemovePersonAttributeFrame(portrait);
            return;
        }
        EnsurePersonFrame(portrait, PersonFrameColors(person));
    }

    public static void RemovePersonAttributeFrame(Transform portrait)
    {
        if (portrait == null)
            return;
        Transform frame = portrait.Find("PersonFrame");
        if (frame != null)
            UnityEngine.Object.Destroy(frame.gameObject);
    }

    // 属性なしは灰色。複数は赤・緑・青・闇・光の順に、枠を一周するグラデーション。
    static Color[] PersonFrameColors(PersonClass person)
    {
        CharacterAttribute[] found = new CharacterAttribute[5];
        int count = 0;
        if (person != null && person.Specialties != null)
        {
            for (int i = 0; i < person.Specialties.Count; i++)
            {
                CharacterAttribute attribute = person.Specialties[i];
                int order = PersonFrameOrder(attribute);
                if (order > 4)
                    continue;
                bool exists = false;
                for (int j = 0; j < count; j++)
                {
                    if (found[j] == attribute)
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists)
                    continue;
                int at = count;
                for (int j = 0; j < count; j++)
                {
                    if (PersonFrameOrder(found[j]) > order)
                    {
                        at = j;
                        break;
                    }
                }
                for (int j = count; j > at; j--)
                    found[j] = found[j - 1];
                found[at] = attribute;
                count++;
            }
        }

        if (count == 0)
            return new Color[] { PersonFrameGray() };
        Color[] colors = new Color[count];
        for (int i = 0; i < count; i++)
            colors[i] = PersonFrameColor(found[i]);
        return colors;
    }

    static int PersonFrameOrder(CharacterAttribute attribute)
    {
        switch (attribute)
        {
            case CharacterAttribute.Fire: return 0;
            case CharacterAttribute.Grass: return 1;
            case CharacterAttribute.Water: return 2;
            case CharacterAttribute.Dark: return 3;
            case CharacterAttribute.Light: return 4;
            default: return 9;
        }
    }

    static Color PersonFrameGray()
    {
        return new Color(0.24f, 0.24f, 0.26f, 0.92f);
    }

    static Color PersonFrameColor(CharacterAttribute attribute)
    {
        switch (attribute)
        {
            case CharacterAttribute.Fire:
                return new Color(0.34f, 0.09f, 0.06f, 0.92f);
            case CharacterAttribute.Grass:
                return new Color(0.06f, 0.24f, 0.1f, 0.92f);
            case CharacterAttribute.Water:
                return new Color(0.06f, 0.16f, 0.32f, 0.92f);
            case CharacterAttribute.Light:
                return new Color(0.72f, 0.72f, 0.74f, 0.92f);
            case CharacterAttribute.Dark:
                return new Color(0.03f, 0.03f, 0.035f, 0.95f);
            default:
                return PersonFrameGray();
        }
    }

    static void EnsurePersonFrame(Transform portrait, Color[] colors)
    {
        if (colors == null || colors.Length == 0)
            colors = new Color[] { PersonFrameGray() };

        Transform frame = portrait.Find("PersonFrame");
        if (frame == null)
        {
            GameObject root = new GameObject("PersonFrame", typeof(RectTransform));
            root.transform.SetParent(portrait, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            AddFrameEdge(root.transform, "Top", true, true, PersonFrameThickness, 0f);
            AddFrameEdge(root.transform, "Bottom", true, false, PersonFrameThickness, 0f);
            AddFrameEdge(root.transform, "Left", false, false, PersonFrameThickness, 0f);
            AddFrameEdge(root.transform, "Right", false, true, PersonFrameThickness, 0f);
            frame = root.transform;
        }

        RectTransform frameRect = frame as RectTransform;
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.offsetMin = new Vector2(-PersonFrameBlur, -PersonFrameBlur);
        frameRect.offsetMax = new Vector2(PersonFrameBlur, PersonFrameBlur);

        for (int i = frame.childCount - 1; i >= 0; i--)
        {
            Transform child = frame.GetChild(i);
            if (child.name.EndsWith("In"))
                Destroy(child.gameObject);
        }

        LayoutFrameEdge(frame, "Top", true, true, 0f);
        LayoutFrameEdge(frame, "Bottom", true, false, 0f);
        LayoutFrameEdge(frame, "Left", false, false, 0f);
        LayoutFrameEdge(frame, "Right", false, true, 0f);
        PaintFrameEdge(frame, "Top", FrameEdgeSprite(colors, 0), Color.white);
        PaintFrameEdge(frame, "Right", FrameEdgeSprite(colors, 1), Color.white);
        PaintFrameEdge(frame, "Bottom", FrameEdgeSprite(colors, 2), Color.white);
        PaintFrameEdge(frame, "Left", FrameEdgeSprite(colors, 3), Color.white);
        frame.SetAsLastSibling();
    }

    static void LayoutFrameEdge(Transform frame, string name, bool horizontal, bool end, float inset)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        RectTransform rect = edge.GetComponent<RectTransform>();
        if (horizontal)
        {
            rect.anchorMin = new Vector2(0f, end ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, end ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, end ? 1f : 0f);
            rect.sizeDelta = new Vector2(-inset * 2f, PersonFrameThickness);
            rect.anchoredPosition = new Vector2(0f, end ? -inset : inset);
        }
        else
        {
            rect.anchorMin = new Vector2(end ? 1f : 0f, 0f);
            rect.anchorMax = new Vector2(end ? 1f : 0f, 1f);
            rect.pivot = new Vector2(end ? 1f : 0f, 0.5f);
            rect.sizeDelta = new Vector2(PersonFrameThickness, -inset * 2f);
            rect.anchoredPosition = new Vector2(end ? -inset : inset, 0f);
        }
    }

    static void PaintFrameEdge(Transform frame, string name, Sprite sprite, Color color)
    {
        Transform edge = frame.Find(name);
        if (edge == null)
            return;
        Image image = edge.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = Image.Type.Simple;
    }

    // 上辺の左から時計回りに色を置き、外側の広げた分だけ透明度を落としてぼかす。
    static Sprite FrameEdgeSprite(Color[] colors, int edge)
    {
        int key = edge + 101;
        for (int i = 0; i < colors.Length; i++)
        {
            Color color = colors[i];
            key = key * 31 + Mathf.RoundToInt(color.r * 255f);
            key = key * 31 + Mathf.RoundToInt(color.g * 255f);
            key = key * 31 + Mathf.RoundToInt(color.b * 255f);
            key = key * 31 + Mathf.RoundToInt(color.a * 255f);
        }

        Sprite cached;
        if (PersonFrameSprites.TryGetValue(key, out cached) && cached != null)
            return cached;

        const int along = 32;
        const int across = 16;
        bool vertical = edge == 1 || edge == 3;
        int width = vertical ? across : along;
        int height = vertical ? along : across;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.hideFlags = HideFlags.HideAndDontSave;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alongU;
                float outer;
                if (edge == 0)
                {
                    alongU = (x + 0.5f) / width;
                    outer = (y + 0.5f) / height;
                }
                else if (edge == 1)
                {
                    alongU = (y + 0.5f) / height;
                    outer = (x + 0.5f) / width;
                }
                else if (edge == 2)
                {
                    alongU = (x + 0.5f) / width;
                    outer = 1f - (y + 0.5f) / height;
                }
                else
                {
                    alongU = (y + 0.5f) / height;
                    outer = 1f - (x + 0.5f) / width;
                }

                float t;
                if (edge == 0)
                    t = alongU * 0.25f;
                else if (edge == 1)
                    t = 0.5f - alongU * 0.25f;
                else if (edge == 2)
                    t = 0.75f - alongU * 0.25f;
                else
                    t = 0.75f + alongU * 0.25f;
                Color sample = SampleFrameColor(colors, t);
                sample.a *= FrameOuterAlpha(outer);
                texture.SetPixel(x, y, sample);
            }
        }
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        PersonFrameSprites[key] = sprite;
        return sprite;
    }

    static float FrameOuterAlpha(float outer)
    {
        float blurPortion = PersonFrameBlur / PersonFrameThickness;
        float solidEnd = 1f - blurPortion;
        if (outer <= solidEnd)
            return 1f;
        float fade = 1f - (outer - solidEnd) / blurPortion;
        return fade * fade * (3f - 2f * fade);
    }

    static Color SampleFrameColor(Color[] colors, float t)
    {
        int count = colors.Length;
        float scaled = t * count;
        int index = Mathf.FloorToInt(scaled);
        if (index >= count)
            index = count - 1;
        if (index < 0)
            index = 0;
        float blend = scaled - index;
        return Color.Lerp(colors[index], colors[(index + 1) % count], blend);
    }

    static void AddFrameEdge(Transform parent, string name, bool horizontal, bool end, float thickness, float inset)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        if (horizontal)
        {
            rect.anchorMin = new Vector2(0f, end ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, end ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, end ? 1f : 0f);
            rect.sizeDelta = new Vector2(-inset * 2f, thickness);
            rect.anchoredPosition = new Vector2(0f, end ? -inset : inset);
        }
        else
        {
            rect.anchorMin = new Vector2(end ? 1f : 0f, 0f);
            rect.anchorMax = new Vector2(end ? 1f : 0f, 1f);
            rect.pivot = new Vector2(end ? 1f : 0f, 0.5f);
            rect.sizeDelta = new Vector2(thickness, -inset * 2f);
            rect.anchoredPosition = new Vector2(end ? -inset : inset, 0f);
        }
    }

    public static Color PersonColor(int id)
    {
        if (id == PersonIds.TeacherBlack)
            return new Color(0.15f, 0.15f, 0.18f, 1f);
        if (id == PersonIds.ClassmateGreen)
            return new Color(0.45f, 0.8f, 0.4f, 1f);
        if (id == PersonIds.ClassmateRed)
            return new Color(0.9f, 0.35f, 0.3f, 1f);
        if (id == PersonIds.ClassmateBlue)
            return new Color(0.35f, 0.55f, 0.9f, 1f);
        if (id == PersonIds.Hinata)
            return new Color(1f, 196f / 255f, 72f / 255f, 1f);
        if (id == PersonIds.Asagi)
            return new Color(64f / 255f, 176f / 255f, 168f / 255f, 1f);
        return new Color(0.92f, 0.9f, 0.82f, 1f);
    }

    public string AuthorName(CharacterClass character)
    {
        if (character == null || character.AuthorPersonId <= 0)
            return "なし";
        PersonClass person = PersonAt(character.AuthorPersonId);
        if (person == null)
            return "なし";
        return person.Name;
    }

    void NoteOwnedMultiplier(CharacterClass character, double rateBefore)
    {
        if (character == null || ControllerBattle == null)
            return;
        if (character.NextLifeMultiplier(PersonBalance) <= rateBefore)
            return;
        ControllerBattle.RefreshAllyOwnedMultiplier(character.ID);
    }

    public void ApplyPersonStatsToAllies(List<BattleUnit> units)
    {
        if (units == null)
            return;
        AllyAuthorship[] allies = AllyList(units);
        for (int i = 0; i < units.Count; i++)
        {
            if (!units[i].IsAlly)
                continue;
            if (units[i].RawHpMax <= 0)
            {
                units[i].RawHpMax = units[i].HpMax;
                units[i].RawAtk = units[i].Atk;
                units[i].RawDef = units[i].Def;
            }
            ApplyPersonStats(units[i], allies);
            units[i].Hp = units[i].HpMax;
        }
    }

    public void ApplyPersonStats(BattleUnit unit)
    {
        ApplyPersonStats(unit, ControllerBattle != null ? ControllerBattle.AllyAuthorships() : null);
    }

    void ApplyPersonStats(BattleUnit unit, AllyAuthorship[] allies)
    {
        if (unit == null || !unit.IsAlly)
            return;
        CharacterClass character = GetCharacter(unit.CharacterId);
        if (character == null)
            return;
        if (unit.RawHpMax <= 0)
            unit.RawHpMax = unit.HpMax > 0 ? unit.HpMax : 1;
        double applied = PersonFormulas.MultiplierForAllies(
            character.NextLifeMultiplier(PersonBalance),
            BattlePeopleInputs(),
            allies,
            unit.Attribute,
            PersonBalance);
        unit.HpMax = PersonFormulas.ScaleStat(unit.RawHpMax, applied);
        if (unit.HpMax < 1)
            unit.HpMax = 1;
        unit.Atk = PersonFormulas.ScaleStat(unit.RawAtk, applied);
        unit.Def = PersonFormulas.ScaleStat(unit.RawDef, applied);
    }

    public long PreviewStat(CharacterClass character, int setIndex, long raw, CharacterAttribute attribute)
    {
        if (character == null)
            return raw < 0 ? 0 : raw;
        AllyAuthorship[] allies = PartyAllies(setIndex);
        double applied = PersonFormulas.MultiplierForAllies(
            character.NextLifeMultiplier(PersonBalance),
            BattlePeopleInputs(setIndex),
            allies,
            attribute,
            PersonBalance);
        long scaled = PersonFormulas.ScaleStat(raw, applied);
        return scaled < 0 ? 0 : scaled;
    }

    PersonBattleInput[] BattlePeopleInputs()
    {
        return BattlePeopleInputs(ActiveBattlePartySet);
    }

    PersonBattleInput[] BattlePeopleInputs(int setIndex)
    {
        if (!IsBattlePersonSlot(setIndex, 1) && setIndex != ActiveBattlePartySet)
            return new PersonBattleInput[0];
        if (setIndex < 1 || setIndex >= BattlePartyPersonIds.GetLength(0))
            return new PersonBattleInput[0];
        var list = new List<PersonBattleInput>();
        for (int slot = 1; slot <= Constants.BATTLE_PERSON_SLOT_NUM; slot++)
        {
            PersonClass person = PersonAt((int)BattlePartyPersonIds[setIndex, slot]);
            if (person != null)
                list.Add(person.ToBattleInput());
        }
        return list.ToArray();
    }

    AllyAuthorship[] AllyList(List<BattleUnit> units)
    {
        var list = new List<AllyAuthorship>();
        for (int i = 0; i < units.Count; i++)
        {
            BattleUnit unit = units[i];
            if (unit == null || !unit.IsAlly)
                continue;
            CharacterClass character = GetCharacter(unit.CharacterId);
            list.Add(new AllyAuthorship
            {
                AuthorPersonId = character != null ? character.AuthorPersonId : 0,
                Type = unit.Attribute
            });
        }
        return list.ToArray();
    }

    AllyAuthorship[] PartyAllies(int setIndex)
    {
        var list = new List<AllyAuthorship>();
        if (setIndex < 1 || setIndex > Constants.BATTLE_PARTY_SET_NUM)
            return list.ToArray();
        for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
        {
            for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
            {
                CharacterClass character = GetCharacter(BattlePartyCharacterIds[setIndex, x, y]);
                if (character == null || character.OwnedNumCur == 0 || IsHospitalNurse(character.ID))
                    continue;
                list.Add(new AllyAuthorship
                {
                    AuthorPersonId = character.AuthorPersonId,
                    Type = BattleCharacterFactory.ToAttribute(character.CharacterType)
                });
            }
        }
        return list.ToArray();
    }

    public void CollectVisibleQuests(List<QuestDef> dest)
    {
        if (dest == null)
            return;
        EnsureQuestDefaults();
        LatchQuests();
        dest.Clear();
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (IsQuestListed(all[i]))
                dest.Add(all[i]);
        }
        PinnedMainQuestId = FirstOpenMainQuestId();
        dest.Sort(CompareVisibleQuests);
    }

    public bool IsQuestCleared(QuestDef def)
    {
        QuestRecord record;
        return def != null && Quests.TryGet(def.Id, out record) && record.Cleared;
    }

    public bool IsQuestClaimed(QuestDef def)
    {
        QuestRecord record;
        return def != null && Quests.TryGet(def.Id, out record) && record.Claimed;
    }

    public bool IsQuestClaimable(QuestDef def)
    {
        if (!IsQuestCleared(def) || IsQuestClaimed(def))
            return false;
        // メインは手前がクリアされるまで受け取れない。一覧には先のものも出す。
        if (!def.Main)
            return true;
        QuestDef previousMain = QuestCatalog.PreviousMain(def);
        return previousMain == null || IsQuestCleared(previousMain);
    }

    public bool TryQuestRecord(int id, out QuestRecord record)
    {
        return Quests.TryGet(id, out record);
    }

    public bool IsQuestLocked(QuestDef def)
    {
        QuestRecord record;
        return def != null && Quests.TryGet(def.Id, out record) && record.Locked;
    }

    public bool IsQuestChainLocked(QuestDef def)
    {
        if (def == null)
            return false;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (!IsQuestLocked(all[i]))
                continue;
            if (QuestCatalog.SameDisplayChain(all[i], def))
                return true;
        }
        return false;
    }

    public void ToggleQuestLock(int id)
    {
        EnsureQuestDefaults();
        QuestDef def = QuestCatalog.Find(id);
        if (def == null)
            return;
        if (IsQuestChainLocked(def))
            ClearChainLocks(def);
        else
            Quests.GetOrCreate(def.Id).Locked = true;
        SaveGame();
        if (ControllerBattle != null)
            ControllerBattle.RefreshQuestBoard();
    }

    void ClearChainLocks(QuestDef def)
    {
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestRecord record;
            if (!Quests.TryGet(all[i].Id, out record) || !record.Locked)
                continue;
            if (QuestCatalog.SameDisplayChain(all[i], def))
                record.Locked = false;
        }
    }

    public QuestDef DisplayQuest(List<QuestDef> visible)
    {
        QuestDef fallback = null;
        QuestDef locked = null;
        QuestDef lockedShown = null;
        if (visible != null)
        {
            for (int i = 0; i < visible.Count; i++)
            {
                QuestDef def = visible[i];
                if (def == null || IsQuestClaimed(def))
                    continue;
                if (fallback == null || def.Id < fallback.Id)
                    fallback = def;
            }
        }
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (!IsQuestLocked(all[i]))
                continue;
            QuestDef shown = YoungestUnclaimed(visible, all[i]);
            if (shown == null)
                continue;
            if (locked == null || all[i].Id < locked.Id)
            {
                locked = all[i];
                lockedShown = shown;
            }
        }
        if (lockedShown != null)
            return lockedShown;
        return fallback;
    }

    QuestDef YoungestUnclaimed(List<QuestDef> visible, QuestDef locked)
    {
        if (visible == null || locked == null)
            return null;
        QuestDef shown = null;
        for (int i = 0; i < visible.Count; i++)
        {
            QuestDef def = visible[i];
            if (def == null || IsQuestClaimed(def))
                continue;
            if (!QuestCatalog.SameDisplayChain(locked, def))
                continue;
            if (shown == null || def.Id < shown.Id)
                shown = def;
        }
        return shown;
    }

    public string QuestFraction(QuestDef def)
    {
        ulong red;
        ulong green;
        ulong blue;
        if (TryThreeWayAmounts(def, out red, out green, out blue))
            return ThreeWayFraction(red, green, blue, QuestTarget(def));
        ulong current = QuestRaw(def);
        ulong target = QuestTarget(def);
        if (target > 0 && current > target)
            current = target;
        string text = UiNumber.Format(current) + "/" + UiNumber.Format(target);
        if (def != null && def.Metric == QuestMetric.StageFloor)
            text += "階";
        return text;
    }

    public float QuestBar(QuestDef def)
    {
        ulong red;
        ulong green;
        ulong blue;
        if (TryThreeWayAmounts(def, out red, out green, out blue))
            return ThreeWayShare(red, green, blue, QuestTarget(def));
        ulong target = QuestTarget(def);
        if (target == 0)
            return 1f;
        ulong current = QuestRaw(def);
        if (current >= target)
            return 1f;
        return (float)((double)current / target);
    }

    // 所持RGB、赤緑青の調色、R・G・Bミニスライム。100%を3等分し、3つとも基準以上のときだけ100%にする。
    bool TryThreeWayAmounts(QuestDef def, out ulong red, out ulong green, out ulong blue)
    {
        red = 0;
        green = 0;
        blue = 0;
        if (def == null)
            return false;
        if (def.Metric == QuestMetric.RgbHeld)
        {
            red = CurR;
            green = CurG;
            blue = CurB;
            return true;
        }
        if (def.Metric == QuestMetric.PrimaryPixels)
        {
            red = PixelStock(255, 0, 0);
            green = PixelStock(0, 255, 0);
            blue = PixelStock(0, 0, 255);
            return true;
        }
        if (def.Metric == QuestMetric.MiniSlimes)
        {
            red = OwnedCount(1);
            green = OwnedCount(2);
            blue = OwnedCount(3);
            return true;
        }
        return false;
    }

    static string ThreeWayFraction(ulong red, ulong green, ulong blue, ulong each)
    {
        ulong sum = HeldToward(red, each) + HeldToward(green, each) + HeldToward(blue, each);
        ulong whole = each > ulong.MaxValue / 3 ? ulong.MaxValue : each * 3;
        return UiNumber.Format(sum) + "/" + UiNumber.Format(whole);
    }

    static float ThreeWayShare(ulong red, ulong green, ulong blue, ulong each)
    {
        if (each == 0)
            return 1f;
        if (red >= each && green >= each && blue >= each)
            return 1f;
        double share = ChannelShare(red, each) + ChannelShare(green, each) + ChannelShare(blue, each);
        return (float)(share / 3.0);
    }

    static double ChannelShare(ulong current, ulong target)
    {
        if (target == 0 || current >= target)
            return 1.0;
        return (double)current / target;
    }

    static ulong HeldToward(ulong current, ulong target)
    {
        if (current > target)
            return target;
        return current;
    }

    public string QuestWarning(QuestDef def, int choice)
    {
        if (def == null || !IsQuestClaimable(def))
            return "";
        if (def.Reward == QuestRewardKind.RgbAll)
            return RgbRewardClips(def.RewardAmount) ? "上限を超える分は破棄されます" : "";
        if (def.Reward == QuestRewardKind.ChooseSlots || def.Reward == QuestRewardKind.TapChooseSlot)
        {
            bool pixelFull = Slots.PixelSlots >= Constants.PRODUCTION_SLOT_MAX;
            bool characterFull = Slots.CharacterSlots >= Constants.PRODUCTION_SLOT_MAX;
            if (choice == 1 && pixelFull)
                return "生産枠は255までです";
            if (choice == 2 && characterFull)
                return "生産枠は255までです";
            if (choice == 0 && pixelFull && characterFull)
                return "生産枠は255までです";
            return "";
        }
        if (def.Reward == QuestRewardKind.ImportCap && Quests.ImportCap >= ImportSizeRules.MaxCount)
            return "読み込み上限は500までです";
        if (def.Reward == QuestRewardKind.CharacterBundle)
        {
            bool slotsFull = Slots.PixelSlots >= Constants.PRODUCTION_SLOT_MAX
                || Slots.CharacterSlots >= Constants.PRODUCTION_SLOT_MAX;
            bool importFull = Quests.ImportCap >= ImportSizeRules.MaxCount;
            if (slotsFull && importFull)
                return "生産枠は255までです\n読み込み上限は500までです";
            if (slotsFull)
                return "生産枠は255までです";
            if (importFull)
                return "読み込み上限は500までです";
        }
        if (def.Reward == QuestRewardKind.BothSlots
            && (Slots.PixelSlots >= Constants.PRODUCTION_SLOT_MAX
                || Slots.CharacterSlots >= Constants.PRODUCTION_SLOT_MAX))
            return "生産枠は255までです";
        if (def.Reward == QuestRewardKind.FusionAndPixelSlot
            && Slots.PixelSlots >= Constants.PRODUCTION_SLOT_MAX)
            return "生産枠は255までです";
        return "";
    }

    public bool ClaimQuest(int id, int choice)
    {
        EnsureQuestDefaults();
        LatchQuests();
        QuestDef def = QuestCatalog.Find(id);
        if (def == null || !IsQuestClaimable(def))
            return false;
        if (QuestCatalog.ChoosesProductionSlot(def))
        {
            if (choice != 1 && choice != 2)
                return false;
        }
        else
            choice = 0;

        ApplyQuestReward(def, choice);
        QuestRecord record = Quests.GetOrCreate(def.Id);
        record.Cleared = true;
        record.Claimed = true;
        record.Choice = choice;
        ApplyStoredImportCap();
        RefreshUnlockedProductionSlots();
        ApplyMainFeatureLocks();
        if (ControllerBattleStage != null)
            ControllerBattleStage.Refresh();
        if (ControllerBattle != null)
            ControllerBattle.RefreshQuestBoard();
        UpdateRGBProductionScene();
        RefreshProductionFigures();
        RefreshBattleStandby();
        SaveGame();
        return true;
    }

    void ApplyQuestReward(QuestDef def, int choice)
    {
        if (def.Reward == QuestRewardKind.ChooseSlots || def.Reward == QuestRewardKind.TapChooseSlot)
        {
            int amount = def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount;
            if (amount < 1)
                amount = 1;
            AddProductionSlots(amount, choice == 1, choice == 2);
            if (def.Reward == QuestRewardKind.TapChooseSlot)
                BoostButtonTapAmounts();
        }
        else if (def.Reward == QuestRewardKind.TapAndPalette)
        {
            BoostButtonTapAmounts();
            GrantProduciblePixels(def.RewardAmount > 0 ? (ulong)def.RewardAmount : 0);
        }
        else if (def.Reward == QuestRewardKind.ImportCap)
            RaiseImportCapHalves(1);
        else if (def.Reward == QuestRewardKind.RgbAll)
        {
            ulong add = def.RewardAmount > 0 ? (ulong)def.RewardAmount : 0;
            GainRgb(ref CurR, MaxR, add, 0);
            GainRgb(ref CurG, MaxG, add, 1);
            GainRgb(ref CurB, MaxB, add, 2);
        }
        else if (def.Reward == QuestRewardKind.CharacterBundle)
        {
            RaiseImportCapHalves(1);
            AddProductionSlots(1, true, true);
        }
        else if (def.Reward == QuestRewardKind.FusionUnlock)
        {
            Quests.FusionUnlocked = true;
            ApplyFusionButtonLock();
        }
        else if (def.Reward == QuestRewardKind.FusionEfficiency)
            RaiseFusionEfficiency(def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount);
        else if (def.Reward == QuestRewardKind.FusionAndPixelSlot)
        {
            RaiseFusionEfficiency(def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount);
            AddProductionSlots(1, true, false);
        }
        else if (def.Reward == QuestRewardKind.GrantPalette)
            GrantProduciblePixels(def.RewardAmount > 0 ? (ulong)def.RewardAmount : 0);
        else if (def.Reward == QuestRewardKind.BothSlots)
        {
            int amount = def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount;
            if (amount < 1)
                amount = 1;
            AddProductionSlots(amount, true, true);
        }
        else if (def.Reward == QuestRewardKind.LevelCap)
            RaiseCharacterLevelCap(def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount);
        if (def.LevelCap > 0)
            RaiseCharacterLevelCap(def.LevelCap);
        if (def.FusionCap > 0)
            ApplyFusionCountCap();
        if (def.ItemCount > 0 && def.ItemId != 0)
            AddBattleItem(def.ItemId, def.ItemCount);
    }

    void RaiseFusionEfficiency(int amount)
    {
        if (amount < 1)
            amount = 1;
        long next = (long)Quests.FusionEfficiency + amount;
        if (next > int.MaxValue)
            next = int.MaxValue;
        Quests.FusionEfficiency = (int)next;
        Quests.HasFusionEfficiency = true;
        ApplyStillBonuses();
    }

    // クエストからレベル上限を上げる。今より低い値では下がらない。
    public void RaiseCharacterLevelCap(int level)
    {
        if (BattleBalance == null)
            BattleBalance = BattleBalanceConfig.CreateDefault();
        if (level < BattleBalanceConfig.InitialLevelCap)
            return;
        if (level > BattleBalanceConfig.LevelCapCeiling)
            level = BattleBalanceConfig.LevelCapCeiling;
        int current = Quests.HasLevelCap ? Quests.LevelCap : BattleBalanceConfig.InitialLevelCap;
        if (current < BattleBalanceConfig.InitialLevelCap)
            current = BattleBalanceConfig.InitialLevelCap;
        if (current > BattleBalanceConfig.LevelCapCeiling)
            current = BattleBalanceConfig.LevelCapCeiling;
        if (level < current)
            level = current;
        Quests.LevelCap = level;
        Quests.HasLevelCap = true;
        BattleBalance.MaxLevel = level;
    }

    // クエストから合成回数の上限を上げる。今より低い値では下がらない。
    public void RaiseFusionCountCap(int count)
    {
        if (count < FusionBonus.InitialCap)
            return;
        if (count > FusionBonus.CapCeiling)
            count = FusionBonus.CapCeiling;
        int current = Quests.HasFusionCap ? Quests.FusionCap : FusionBonus.InitialCap;
        if (current < FusionBonus.InitialCap)
            current = FusionBonus.InitialCap;
        if (current > FusionBonus.CapCeiling)
            current = FusionBonus.CapCeiling;
        if (count < current)
            count = current;
        Quests.FusionCap = count;
        Quests.HasFusionCap = true;
        FusionBonus.MaxCount = count;
    }

    // 初期値に、クリア済みの100階を5ずつ足し、獲得した星を1つにつき1足す。クエストの合成上限+は、その上に足す。星の消費では減らさない。
    void ApplyFusionCountCap()
    {
        Challenges.ClampViewed(GetBattleFloorWindowStart);
        long cap = FusionBonus.InitialCap;
        cap += (long)ClearedHundredFloorBlocks() * FusionBonus.CapPerHundredFloors;
        cap += Challenges.EarnedStars();
        cap += ShareStageLibrary.TotalStars();
        if (cap > FusionBonus.CapCeiling)
            cap = FusionBonus.CapCeiling;
        int floorCap = cap > int.MaxValue ? int.MaxValue : (int)cap;
        cap = floorCap;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (def == null || def.FusionCap <= 0)
                continue;
            if (!StageClearGrantsLevelCap(def) && !IsQuestClaimed(def))
                continue;
            long next = cap + def.FusionCap;
            if (next > FusionBonus.CapCeiling)
                next = FusionBonus.CapCeiling;
            if (next > int.MaxValue)
                next = int.MaxValue;
            cap = (int)next;
        }
        if (cap < FusionBonus.InitialCap)
            cap = FusionBonus.InitialCap;
        if (cap > FusionBonus.CapCeiling)
            cap = FusionBonus.CapCeiling;
        int result = cap > int.MaxValue ? int.MaxValue : (int)cap;
        Quests.FusionCap = result;
        Quests.HasFusionCap = true;
        FusionBonus.MaxCount = result;
    }

    // 初期値に、クリア済みの100階を5ずつ足し、獲得した星を1つにつき1足す。クエストがそれより高い値を出しているときは、その値まで上げる。星の消費では減らさない。
    void ApplyCharacterLevelCap()
    {
        if (BattleBalance == null)
            BattleBalance = BattleBalanceConfig.CreateDefault();
        Challenges.ClampViewed(GetBattleFloorWindowStart);
        long cap = BattleBalanceConfig.InitialLevelCap;
        long added = (long)ClearedHundredFloorBlocks() * BattleBalanceConfig.LevelCapPerHundredFloors;
        cap += added;
        cap += Challenges.EarnedStars();
        cap += ShareStageLibrary.TotalStars();
        if (cap > BattleBalanceConfig.LevelCapCeiling)
            cap = BattleBalanceConfig.LevelCapCeiling;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            int offered = LevelCapOffer(all[i]);
            if (offered <= cap)
                continue;
            if (StageClearGrantsLevelCap(all[i]) || IsQuestClaimed(all[i]))
                cap = offered;
        }
        if (cap < BattleBalanceConfig.InitialLevelCap)
            cap = BattleBalanceConfig.InitialLevelCap;
        if (cap > BattleBalanceConfig.LevelCapCeiling)
            cap = BattleBalanceConfig.LevelCapCeiling;
        Quests.LevelCap = (int)cap;
        Quests.HasLevelCap = true;
        BattleBalance.MaxLevel = cap;
        RebuildAllCharacterStats();
    }

    int ClearedHundredFloorBlocks()
    {
        if (ClearedBattleFloor == null)
            return 0;
        int blocks = 0;
        int last = Constants.BATTLE_STAGE_GALLERY;
        if (last >= ClearedBattleFloor.Length)
            last = ClearedBattleFloor.Length - 1;
        for (int stage = 1; stage <= last; stage++)
        {
            int floor = ClearedBattleFloor[stage];
            if (floor >= Constants.BATTLE_STAGE_FLOOR_CAP && stage != Constants.BATTLE_STAGE_GALLERY)
                floor = Constants.BATTLE_STAGE_FLOOR_CAP;
            if (stage == Constants.BATTLE_STAGE_GALLERY)
                blocks += GalleryThousandFloorBlocks(floor);
            else
                blocks += HundredFloorBlocks(floor);
        }
        return blocks;
    }

    static int HundredFloorBlocks(int floor)
    {
        if (floor < Constants.BATTLE_STAGE_FLOOR_MAX)
            return 0;
        return floor / Constants.BATTLE_STAGE_FLOOR_MAX;
    }

    // ギャラリーは100階で1回、そのあと1000階クリアごとに1回分。
    static int GalleryThousandFloorBlocks(int floor)
    {
        if (floor < Constants.BATTLE_STAGE_FLOOR_MAX)
            return 0;
        int blocks = 1;
        if (floor >= 1000)
            blocks += floor / 1000;
        return blocks;
    }

    static int LevelCapOffer(QuestDef def)
    {
        if (def == null)
            return 0;
        int cap = def.LevelCap;
        if (def.Reward == QuestRewardKind.LevelCap && def.RewardAmount > cap)
            cap = def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount;
        return cap;
    }

    bool StageClearGrantsLevelCap(QuestDef def)
    {
        if (def == null || def.Metric != QuestMetric.StageFloor)
            return false;
        if (def.Target < Constants.BATTLE_STAGE_FLOOR_MAX)
            return false;
        return IsBattleStageCleared(def.Arg);
    }

    void RaiseImportCap(int amount)
    {
        if (amount < 1)
            return;
        RaiseImportCapHalves(amount * 2);
    }

    // 1 で読み込み上限 +0.5。2 で枠が1つ増える。
    void RaiseImportCapHalves(int halves)
    {
        if (halves < 1)
            return;
        long total = (long)Quests.ImportCap * 2 + Quests.ImportCapHalf + halves;
        long max = (long)ImportSizeRules.MaxCount * 2;
        long min = (long)Constants.IMPORT_CHARACTER_CAP_INITIAL * 2;
        if (total > max)
            total = max;
        if (total < min)
            total = min;
        Quests.ImportCap = (int)(total / 2);
        Quests.ImportCapHalf = (int)(total % 2);
        Quests.HasImport = true;
        Quests.HasImportCapHalf = true;
    }

    void ApplyStoredImportCap()
    {
        ImportedCharacters.SetImportCap(Quests.ImportCap, Quests.ImportCapHalf);
    }

    // 以前はクエスト1件で +1 だった。受け取り済みは +0.5 で数え直す。
    void MigrateImportCapReward()
    {
        int claims = CountClaimedImportRewards();
        int oldCap = Constants.IMPORT_CHARACTER_CAP_INITIAL + claims;
        if (oldCap > ImportSizeRules.MaxCount)
            oldCap = ImportSizeRules.MaxCount;
        int extra = Quests.ImportCap - oldCap;
        if (extra < 0)
            extra = 0;
        int half = claims % 2;
        long next = (long)Constants.IMPORT_CHARACTER_CAP_INITIAL + claims / 2 + extra;
        if (next > ImportSizeRules.MaxCount)
        {
            next = ImportSizeRules.MaxCount;
            half = 0;
        }
        if (next < Constants.IMPORT_CHARACTER_CAP_INITIAL)
            next = Constants.IMPORT_CHARACTER_CAP_INITIAL;
        Quests.ImportCap = (int)next;
        Quests.ImportCapHalf = half;
        Quests.HasImport = true;
        Quests.HasImportCapHalf = true;
    }

    int CountClaimedImportRewards()
    {
        int count = 0;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (def.Reward != QuestRewardKind.ImportCap && def.Reward != QuestRewardKind.CharacterBundle)
                continue;
            if (IsQuestClaimed(def))
                count++;
        }
        return count;
    }

    // 作者開放を ID35 から ID32 へ移した。35を受け取り済みなら32も受け取り済みにする（報酬は二重に渡さない）。
    void MigrateAuthorUnlockToQuest32()
    {
        QuestRecord old35;
        if (!Quests.TryGet(35, out old35) || !old35.Claimed)
            return;
        QuestRecord neu = Quests.GetOrCreate(32);
        if (neu.Claimed)
            return;
        neu.Cleared = true;
        neu.Claimed = true;
    }

    // 読み込み開放を ID55 から ID42 へ移した。55を受け取り済みなら42も受け取り済みにする（報酬は二重に渡さない）。
    void MigrateImportUnlockToQuest42()
    {
        QuestRecord old55;
        if (!Quests.TryGet(55, out old55) || !old55.Claimed)
            return;
        QuestRecord neu = Quests.GetOrCreate(42);
        if (neu.Claimed)
            return;
        neu.Cleared = true;
        neu.Claimed = true;
    }

    // 回復開放を ID65 から ID52 へ移し、65はスライムの森100階へ変えた。
    // 旧65受け取り済みなら52を受け取り済みにし、65は新しい条件で取り直せるようにする。
    // その後 MigrateSwapMainQuest52And55 で回復は55へ移る。
    void MigrateRecoveryUnlockToQuest52()
    {
        QuestRecord old65;
        if (!Quests.TryGet(65, out old65) || !old65.Claimed)
            return;
        QuestRecord neu = Quests.GetOrCreate(52);
        if (neu.Claimed)
            return;
        neu.Cleared = true;
        neu.Claimed = true;
        old65.Claimed = false;
        old65.Cleared = false;
    }

    // メイン52と55を入れ替えた。受け取り済みの記録も入れ替える。1回だけ。
    void MigrateSwapMainQuest52And55()
    {
        if (Quests.MigratedSwap52And55)
            return;
        Quests.MigratedSwap52And55 = true;
        QuestRecord a;
        QuestRecord b;
        bool hasA = Quests.TryGet(52, out a);
        bool hasB = Quests.TryGet(55, out b);
        if (!hasA && !hasB)
            return;
        QuestRecord copyA = CopyQuestRecord(hasA ? a : null);
        QuestRecord copyB = CopyQuestRecord(hasB ? b : null);
        WriteQuestRecord(52, copyB);
        WriteQuestRecord(55, copyA);
    }

    // 合成10回のサブ5016をメイン48へ移した。
    void MigrateFusion10ToMainQuest48()
    {
        MoveQuestRecord(5016, 48);
    }

    static QuestRecord CopyQuestRecord(QuestRecord source)
    {
        QuestRecord copy = new QuestRecord();
        if (source == null)
            return copy;
        copy.Cleared = source.Cleared;
        copy.Claimed = source.Claimed;
        copy.Choice = source.Choice;
        copy.Locked = source.Locked;
        return copy;
    }

    void WriteQuestRecord(int id, QuestRecord source)
    {
        if (source == null || (!source.Cleared && !source.Claimed && !source.Locked && source.Choice == 0))
        {
            Quests.Records.Remove(id);
            return;
        }
        QuestRecord record = Quests.GetOrCreate(id);
        record.Cleared = source.Cleared;
        record.Claimed = source.Claimed;
        record.Choice = source.Choice;
        record.Locked = source.Locked;
    }

    // ステージクリアのサブを表示順用のIDへ移した。受け取り済みなら新IDへ引き継ぐ。
    void MigrateStageSideQuestIds()
    {
        MoveQuestRecord(5320, 5240);
        MoveQuestRecord(5420, 5250);
        MoveQuestRecord(5520, 5260);
        MoveQuestRecord(5330, 5270);
        MoveQuestRecord(5430, 5280);
        MoveQuestRecord(5530, 5290);
    }

    void MoveQuestRecord(int fromId, int toId)
    {
        if (fromId == toId || fromId < 1 || toId < 1)
            return;
        QuestRecord from;
        if (!Quests.TryGet(fromId, out from))
            return;
        if (!from.Cleared && !from.Claimed && !from.Locked && from.Choice == 0)
            return;
        QuestRecord to = Quests.GetOrCreate(toId);
        if (!to.Cleared)
            to.Cleared = from.Cleared;
        if (!to.Claimed)
        {
            to.Claimed = from.Claimed;
            if (from.Claimed && to.Choice == 0)
                to.Choice = from.Choice;
        }
        if (from.Locked)
            to.Locked = true;
        Quests.Records.Remove(fromId);
    }

    void EnsureQuestDefaults()
    {
        ApplyCharacterLevelCap();
        ApplyFusionCountCap();
        MigrateAuthorUnlockToQuest32();
        MigrateImportUnlockToQuest42();
        MigrateRecoveryUnlockToQuest52();
        MigrateSwapMainQuest52And55();
        MigrateFusion10ToMainQuest48();
        MigrateStageSideQuestIds();
        if (Quests.DefaultsApplied)
        {
            ApplyStoredImportCap();
            ApplyStillBonuses();
            return;
        }
        if (!Quests.HasTotalR)
            Quests.TotalR = CurR;
        if (!Quests.HasTotalG)
            Quests.TotalG = CurG;
        if (!Quests.HasTotalB)
            Quests.TotalB = CurB;
        if (!Quests.HasPixel)
            Quests.PixelCompletions = 0;
        if (!Quests.HasCharacter)
            Quests.CharacterCompletions = SumOwnedCharacters();
        if (!Quests.HasGallery)
            Quests.GalleryClears = 0;
        if (!Quests.HasEnemy)
            Quests.EnemyDefeats = 0;
        if (!Quests.HasFusionUnlocked)
            Quests.FusionUnlocked = ClearedBattleStage >= 1;
        if (!Quests.HasFusionEfficiency || Quests.FusionEfficiency < 0)
            Quests.FusionEfficiency = 0;
        ApplyStillBonuses();
        if (!Quests.HasImport || Quests.ImportCap < Constants.IMPORT_CHARACTER_CAP_INITIAL)
            Quests.ImportCap = Constants.IMPORT_CHARACTER_CAP_INITIAL;
        if (Quests.ImportCap > ImportSizeRules.MaxCount)
            Quests.ImportCap = ImportSizeRules.MaxCount;
        if (!Quests.HasImportCapHalf)
            MigrateImportCapReward();
        if (Quests.ImportCapHalf != 1)
            Quests.ImportCapHalf = 0;
        if (Quests.ImportCap >= ImportSizeRules.MaxCount)
            Quests.ImportCapHalf = 0;
        Quests.DefaultsApplied = true;
        ApplyStoredImportCap();
        ReconcileProductionSlots();
        LatchQuests();
        RebuildAllCharacterStats();
        RefreshUnlockedProductionSlots();
        ApplyFusionButtonLock();
        ApplyMainFeatureLocks();
    }

    // 受け取った枠が、起動のたびに初期値へ戻らないようにする。
    // 以前の初期値5は、クエストも広告も無い古いセーブだけ3へ下げる。
    void ReconcileProductionSlots()
    {
        int pixelEarned = EarnedProductionSlots(false);
        int characterEarned = EarnedProductionSlots(true);
        if (Slots.PixelSlots < pixelEarned)
            Slots.PixelSlots = pixelEarned;
        if (Slots.CharacterSlots < characterEarned)
            Slots.CharacterSlots = characterEarned;
        if (HasQuestSaveProgress() || HasPurchasedProductionSlots())
            return;
        if (Slots.PixelSlots == 5 && Slots.AdPixelSlots == 0)
            Slots.PixelSlots = Constants.PRODUCTION_SLOT_INITIAL;
        if (Slots.CharacterSlots == 5 && Slots.AdCharacterSlots == 0)
            Slots.CharacterSlots = Constants.PRODUCTION_SLOT_INITIAL;
    }

    bool HasQuestSaveProgress()
    {
        if (Quests.Records.Count > 0)
            return true;
        return Quests.HasTotalR || Quests.HasTotalG || Quests.HasTotalB
            || Quests.HasPixel || Quests.HasCharacter || Quests.HasGallery
            || Quests.HasEnemy || Quests.HasFusionUnlocked || Quests.HasFusionEfficiency
            || Quests.HasImport || Quests.HasLevelCap || Quests.HasFusionCap;
    }

    bool HasPurchasedProductionSlots()
    {
        return Slots.IapPlus1 || Slots.IapPlus3 || Slots.IapPlus5 || Slots.IapPlus10;
    }

    int EarnedProductionSlots(bool character)
    {
        long count = Constants.PRODUCTION_SLOT_INITIAL;
        if (Slots.IapPlus1)
            count += 1;
        if (Slots.IapPlus3)
            count += 3;
        if (Slots.IapPlus5)
            count += 5;
        if (Slots.IapPlus10)
            count += 10;
        count += character ? Slots.AdCharacterSlots : Slots.AdPixelSlots;
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (!IsQuestClaimed(def))
                continue;
            count += CharacterOrPixelSlotReward(def, character);
        }
        if (count > int.MaxValue)
            count = int.MaxValue;
        return ProductionSlotState.ClampCount((int)count);
    }

    int CharacterOrPixelSlotReward(QuestDef def, bool character)
    {
        if (def == null)
            return 0;
        if (def.Reward == QuestRewardKind.CharacterBundle)
            return 1;
        if (def.Reward == QuestRewardKind.FusionAndPixelSlot)
            return character ? 0 : 1;
        int amount = def.RewardAmount > int.MaxValue ? int.MaxValue : (int)def.RewardAmount;
        if (amount < 1)
            amount = 1;
        if (def.Reward == QuestRewardKind.BothSlots)
            return amount;
        if (def.Reward != QuestRewardKind.ChooseSlots && def.Reward != QuestRewardKind.TapChooseSlot)
            return 0;
        QuestRecord record;
        if (!Quests.TryGet(def.Id, out record))
            return 0;
        if (character && record.Choice == 2)
            return amount;
        if (!character && record.Choice == 1)
            return amount;
        return 0;
    }

    void ApplyStillBonuses()
    {
        StillBonus.Convex = Stills != null ? Stills.TotalCopies() : 0;
        long extra = (long)Quests.FusionEfficiency + StillBonus.FusionPercent();
        if (extra < 0)
            extra = 0;
        if (extra > int.MaxValue)
            extra = int.MaxValue;
        FusionBonus.ExtraPercent = (int)extra;
        RebuildAllCharacterStats();
        ApplyAcademyToAllCharacters();
    }

    void RebuildAllCharacterStats()
    {
        if (BattleBalance == null)
            return;
        if (CharactersAll != null)
        {
            int last = CharactersAll.Length - 1;
            if (last > Constants.CHARACTERS_ALL_NUM)
                last = Constants.CHARACTERS_ALL_NUM;
            for (int i = 1; i <= last; i++)
            {
                if (CharactersAll[i] != null && CharactersAll[i].ID != 0)
                    CharactersAll[i].RebuildLevelStats(BattleBalance);
            }
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character != null && character.ID != 0)
                character.RebuildLevelStats(BattleBalance);
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character != null && character.ID != 0)
                character.RebuildLevelStats(BattleBalance);
        });
    }

    void LatchQuests()
    {
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (!QuestReached(all[i]))
                continue;
            QuestRecord record = Quests.GetOrCreate(all[i].Id);
            record.Cleared = true;
        }
        if (DailyQuests != null)
        {
            EnsureDailyQuests();
            DailyQuests.RefreshClears(DailyMetricValue);
        }
        RefreshMessages();
    }

    bool IsQuestListed(QuestDef def)
    {
        if (def == null)
            return false;
        if (def.Metric == QuestMetric.ImportedOfSize && ImportSizeRules.IsComingSoon(def.Arg)
            && !IsQuestCleared(def) && !IsQuestClaimed(def))
            return false;
        if (def.Main)
        {
            if (IsQuestClaimed(def))
                return false;
            QuestDef previousMain = QuestCatalog.PreviousMain(def);
            if (previousMain != null && !IsQuestCleared(previousMain))
                return false;
            return true;
        }
        if (def.Metric == QuestMetric.StageFloor && def.Arg == Constants.BATTLE_STAGE_NUM)
        {
            if (!IsBattleStageUnlocked(def.Arg - 1) && !IsQuestCleared(def) && !IsQuestClaimed(def))
                return false;
        }
        if (QuestCatalog.ChainCount(def) <= 1)
        {
            if (def.Shown)
                return true;
            QuestRecord record;
            return Quests.TryGet(def.Id, out record) && (record.Cleared || record.Claimed);
        }
        if (!def.Shown && !IsQuestCleared(def) && !IsQuestClaimed(def))
            return false;
        if (IsQuestClaimed(def))
            return false;
        QuestDef previous = QuestCatalog.PreviousInChain(def);
        if (previous != null && !IsQuestCleared(previous))
            return false;
        return true;
    }

    int PinnedMainQuestId;

    // 未受け取りの最初のメインクエストは、IDに関係なく一覧の先頭。
    int FirstOpenMainQuestId()
    {
        QuestDef[] all = QuestCatalog.All;
        int best = 0;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (def == null || !def.Main || !IsQuestListed(def))
                continue;
            if (best == 0 || def.Id < best)
                best = def.Id;
        }
        return best;
    }

    int CompareVisibleQuests(QuestDef a, QuestDef b)
    {
        int pin = PinRank(a) - PinRank(b);
        if (pin != 0)
            return pin;
        int rank = QuestRank(a) - QuestRank(b);
        if (rank != 0)
            return rank;
        return a.Id - b.Id;
    }

    int PinRank(QuestDef def)
    {
        return def != null && def.Id == PinnedMainQuestId ? 0 : 1;
    }

    int QuestRank(QuestDef def)
    {
        if (IsQuestClaimed(def))
            return 2;
        if (IsQuestCleared(def))
            return 0;
        return 1;
    }

    bool QuestReached(QuestDef def)
    {
        return QuestRaw(def) >= QuestTarget(def);
    }

    ulong QuestTarget(QuestDef def)
    {
        if (def == null || def.Target <= 0)
            return 0;
        return (ulong)def.Target;
    }

    ulong QuestRaw(QuestDef def)
    {
        if (def == null)
            return 0;
        if (def.Metric == QuestMetric.StageFloor)
        {
            int floor = GetHighestClearedBattleFloor(def.Arg);
            return floor > 0 ? (ulong)floor : 0;
        }
        if (def.Metric == QuestMetric.GalleryClears)
            return def.Arg == Constants.BATTLE_STAGE_GALLERY && Quests.GalleryClears > 0
                ? (ulong)Quests.GalleryClears : 0;
        if (def.Metric == QuestMetric.RgbProduced)
        {
            if (def.Arg == 0)
                return Quests.TotalR;
            if (def.Arg == 1)
                return Quests.TotalG;
            return Quests.TotalB;
        }
        if (def.Metric == QuestMetric.PixelCompletions)
            return Quests.PixelCompletions;
        if (def.Metric == QuestMetric.CharacterCompletions)
            return Quests.CharacterCompletions;
        if (def.Metric == QuestMetric.EnemyDefeats)
            return Quests.EnemyDefeats;
        if (def.Metric == QuestMetric.ImportedOfSize)
        {
            int count = ImportedCharacters.CountOfSize(def.Arg);
            return count > 0 ? (ulong)count : 0;
        }
        if (def.Metric == QuestMetric.FusionCount)
            return SumFusionCount();
        if (def.Metric == QuestMetric.StageCompanions)
            return CountStageCompanions();
        if (def.Metric == QuestMetric.RgbHeld)
            return LowestRgbHeld();
        if (def.Metric == QuestMetric.BlackPixels)
            return PixelStock(0, 0, 0);
        if (def.Metric == QuestMetric.PrimaryPixels)
            return LowestPrimaryPixel();
        if (def.Metric == QuestMetric.MiniSlimes)
            return LowestMiniSlimeOwned();
        if (def.Metric == QuestMetric.StageRangeStars)
            return (ulong)CountStageRangesWithStarThroughSouga();
        if (def.Metric == QuestMetric.ExpOrbUses)
            return Quests.ExpOrbUses;
        return 0;
    }

    // チュートリアル〜ソウガ（ステージ1〜5）の100・200・300区間で、星が1つ以上ある区間数。最大15。
    public int CountStageRangesWithStarThroughSouga()
    {
        int count = 0;
        for (int stage = 1; stage <= 5; stage++)
        {
            for (int range = 0; range < ChallengeRules.RangeCount; range++)
            {
                int start = range * Constants.BATTLE_STAGE_FLOOR_MAX + 1;
                if (HasAnyChallengeStar(stage, start))
                    count++;
            }
        }
        return count;
    }

    public bool HasAnyChallengeStar(int stageIndex, int rangeStart)
    {
        List<ChallengeKind> slots = new List<ChallengeKind>();
        ChallengeRules.CollectSlots(stageIndex, rangeStart, slots);
        for (int i = 0; i < slots.Count; i++)
        {
            if (Challenges.IsDone(stageIndex, rangeStart, slots[i]))
                return true;
        }
        return false;
    }

    // バトル編成と戦闘画面の作者枠。後のアップグレードで true にする。今は隠す。
    public const bool BattleAuthorPlacementEnabled = false;

    public bool IsBattleAuthorPlacementOpen()
    {
        return BattleAuthorPlacementEnabled && IsMainFeatureOpen(MainFeature.Author);
    }

    public bool IsMainFeatureOpen(int feature)
    {
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestDef def = all[i];
            if (def == null || !def.Main || def.Reward != QuestRewardKind.UnlockFeature || def.RewardAmount != feature)
                continue;
            return IsQuestClaimed(def);
        }
        return false;
    }

    void ApplyMainFeatureLocks()
    {
        SetFeatureButton("ButtonSelectScenePixelProduction", IsMainFeatureOpen(MainFeature.PixelScreen));
        SetFeatureButton("ButtonSelectSceneCharacterProduction", IsMainFeatureOpen(MainFeature.CharacterScreen));
        SetFeatureButton("ButtonSelectSceneBattleStage", IsMainFeatureOpen(MainFeature.Battle));
        ApplyStageLoadButtonLock();
        ApplyHospitalButtonLock();
        ApplyImportButtonLock();
        if (ControllerBattleParty != null)
            ControllerBattleParty.ApplyAuthorLock();
        if (ControllerBattle != null)
            ControllerBattle.RefreshFeatureLocks();
    }

    void ApplyStageLoadButtonLock()
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
            return;
        Transform child = FindChildTrimmed(bar.transform, "ButtonImportStagePage2");
        if (child == null)
            return;
        Button button = child.GetComponent<Button>();
        if (button == null)
            return;
        StyleSceneNavButton(button, IsMainFeatureOpen(MainFeature.Battle));
    }

    void SetFeatureButton(string name, bool open)
    {
        GameObject bar = GameObject.Find("PanelSelectScene");
        if (bar == null)
            return;
        Transform child = bar.transform.Find(name);
        if (child == null)
            return;
        Button button = child.GetComponent<Button>();
        if (button == null)
            return;
        StyleSceneNavButton(button, open);
    }

    static readonly int[] ProducibleChannels = { 0, 32, 64, 96, 128, 160, 192, 224, 255 };

    void GrantProduciblePixels(ulong amount)
    {
        if (amount == 0 || _pixels == null)
            return;
        for (int r = 0; r < ProducibleChannels.Length; r++)
        {
            for (int g = 0; g < ProducibleChannels.Length; g++)
            {
                for (int b = 0; b < ProducibleChannels.Length; b++)
                    _pixels.Add(ProducibleChannels[r], ProducibleChannels[g], ProducibleChannels[b], amount);
            }
        }
    }

    ulong LowestRgbHeld()
    {
        ulong lowest = CurR;
        if (CurG < lowest)
            lowest = CurG;
        if (CurB < lowest)
            lowest = CurB;
        return lowest;
    }

    ulong PixelStock(int r, int g, int b)
    {
        if (_pixels == null || r < 0 || g < 0 || b < 0 || r > 255 || g > 255 || b > 255)
            return 0;
        return _pixels.Get(r, g, b);
    }

    ulong LowestPrimaryPixel()
    {
        ulong lowest = PixelStock(255, 0, 0);
        ulong green = PixelStock(0, 255, 0);
        ulong blue = PixelStock(0, 0, 255);
        if (green < lowest)
            lowest = green;
        if (blue < lowest)
            lowest = blue;
        return lowest;
    }

    ulong LowestMiniSlimeOwned()
    {
        ulong lowest = OwnedCount(1);
        ulong green = OwnedCount(2);
        ulong blue = OwnedCount(3);
        if (green < lowest)
            lowest = green;
        if (blue < lowest)
            lowest = blue;
        return lowest;
    }

    ulong OwnedCount(int id)
    {
        if (CharactersAll == null || id < 0 || id >= CharactersAll.Length || CharactersAll[id] == null)
            return 0;
        return CharactersAll[id].OwnedNumCur;
    }

    bool RgbRewardClips(long amount)
    {
        if (amount <= 0)
            return false;
        ulong add = (ulong)amount;
        return RgbChannelClips(CurR, MaxR, add)
            || RgbChannelClips(CurG, MaxG, add)
            || RgbChannelClips(CurB, MaxB, add);
    }

    static bool RgbChannelClips(ulong current, ulong max, ulong add)
    {
        if (current >= max)
            return true;
        return max - current < add;
    }

    void NoteRgbProduced(int channel, ulong added)
    {
        if (added == 0)
            return;
        bool ready = ProductionPaceReady();
        if (channel == 0)
            Quests.TotalR = AddUlong(Quests.TotalR, added);
        else if (channel == 1)
            Quests.TotalG = AddUlong(Quests.TotalG, added);
        else
            Quests.TotalB = AddUlong(Quests.TotalB, added);
        if (!ready && ProductionPaceReady())
            RefreshMessages();
    }

    void NotePixelCompletion()
    {
        if (!Quests.DefaultsApplied || Quests.PixelCompletions >= ulong.MaxValue)
            return;
        Quests.PixelCompletions++;
    }

    void NoteCharacterCompletions(int count)
    {
        if (!Quests.DefaultsApplied || count < 1)
            return;
        Quests.CharacterCompletions = AddUlong(Quests.CharacterCompletions, (ulong)count);
    }

    void NoteGalleryClear()
    {
        if (!Quests.DefaultsApplied || Quests.GalleryClears >= long.MaxValue)
            return;
        Quests.GalleryClears++;
    }

    void BoostButtonTapAmounts()
    {
        // 基礎は触らず、ブースト倍率だけ上げる。＋UPコストは基礎だけなので変わらない。
        if (RgbTapBoostPermille < 1000)
            RgbTapBoostPermille = 1000;
        RgbTapBoostPermille = BoostTapAmount(RgbTapBoostPermille);
    }

    // 実タップ量 = 基礎 × ブースト千分率。
    ulong EffectiveRgbTap(ulong baseTap)
    {
        if (baseTap == 0)
            return 0;
        ulong boost = RgbTapBoostPermille;
        if (boost < 1000)
            boost = 1000;
        if (boost == 1000)
            return baseTap;
        if (baseTap > ulong.MaxValue / boost)
            return ulong.MaxValue;
        ulong scaled = (baseTap * boost + 999) / 1000;
        if (scaled < baseTap)
            return baseTap;
        return scaled;
    }

    // ＋UP / MAX UP の表示コストを、基礎量・上限だけから合わせる。
    void SyncRgbBaseUpgradeCosts()
    {
        CostIncreaseValueRUp = ModelProduction.NextIncreaseCost(IncreaseValueR);
        CostIncreaseValueGUp = ModelProduction.NextIncreaseCost(IncreaseValueG);
        CostIncreaseValueBUp = ModelProduction.NextIncreaseCost(IncreaseValueB);
        CostMaxRUp = ModelProduction.NextMaxCost(MaxR);
        CostMaxGUp = ModelProduction.NextMaxCost(MaxG);
        CostMaxBUp = ModelProduction.NextMaxCost(MaxB);
    }

    static ulong BoostTapAmount(ulong value)
    {
        if (value == 0)
            return 0;
        if (value > (ulong.MaxValue - 99) / 110)
            return ulong.MaxValue;
        ulong boosted = (value * 110 + 99) / 100;
        if (boosted <= value)
            boosted = value + 1;
        return boosted;
    }

    readonly HashSet<uint> StageCharacterIds = new HashSet<uint>();
    bool StageCharacterIdsReady;

    public long StageCompanionCount()
    {
        ulong count = CountStageCompanions();
        if (count > long.MaxValue)
            return long.MaxValue;
        return (long)count;
    }

    ulong CountStageCompanions()
    {
        EnsureStageCharacterIds();
        ulong count = 0;
        foreach (uint id in StageCharacterIds)
        {
            if (id == 0 || CharactersAll == null || id >= CharactersAll.Length)
                continue;
            CharacterClass character = CharactersAll[id];
            if (character == null || character.ID != id || character.OwnedNumMax == 0)
                continue;
            count++;
        }
        return count;
    }

    void EnsureStageCharacterIds()
    {
        if (StageCharacterIdsReady)
            return;
        StageCharacterIds.Clear();
        for (int stage = 1; stage <= Constants.BATTLE_STAGE_NUM; stage++)
        {
            StageBattleContent content = BattleStageCatalog.Get(stage);
            if (content == null)
                continue;
            if (content.Bands != null)
            {
                for (int bandIndex = 0; bandIndex < content.Bands.Length; bandIndex++)
                {
                    FloorBandSpawn band = content.Bands[bandIndex];
                    if (band == null || band.Entries == null)
                        continue;
                    for (int entryIndex = 0; entryIndex < band.Entries.Count; entryIndex++)
                    {
                        EnemySpawnEntry entry = band.Entries[entryIndex];
                        if (entry != null && entry.CharacterId != 0)
                            StageCharacterIds.Add(entry.CharacterId);
                    }
                }
            }
            if (content.Bosses == null)
                continue;
            for (int bossIndex = 0; bossIndex < content.Bosses.Count; bossIndex++)
            {
                BossFloorSpawn boss = content.Bosses[bossIndex];
                if (boss != null && boss.CharacterId != 0)
                    StageCharacterIds.Add(boss.CharacterId);
            }
        }
        StageCharacterIdsReady = true;
    }

    ulong SumFusionCount()
    {
        ulong sum = 0;
        if (CharactersAll != null)
        {
            int last = CharactersAll.Length - 1;
            if (last > Constants.CHARACTERS_ALL_NUM)
                last = Constants.CHARACTERS_ALL_NUM;
            for (int i = 1; i <= last; i++)
            {
                CharacterClass character = CharactersAll[i];
                if (character == null || character.ID != (uint)i)
                    continue;
                sum = AddUlong(sum, character.FusionCount);
            }
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character != null)
                sum = AddUlong(sum, character.FusionCount);
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character != null)
                sum = AddUlong(sum, character.FusionCount);
        });
        return sum;
    }

    ulong SumOwnedCharacters()
    {
        ulong sum = 0;
        if (CharactersAll != null)
        {
            int last = CharactersAll.Length - 1;
            if (last > Constants.CHARACTERS_ALL_NUM)
                last = Constants.CHARACTERS_ALL_NUM;
            for (int i = 1; i <= last; i++)
            {
                CharacterClass character = CharactersAll[i];
                if (character == null || character.ID != (uint)i)
                    continue;
                sum = AddUlong(sum, character.OwnedNumCur);
            }
        }
        ImportedCharacters.ForEach(character =>
        {
            if (character != null)
                sum = AddUlong(sum, character.OwnedNumCur);
        });
        ShareStageLibrary.ForEachCompanion(character =>
        {
            if (character != null)
                sum = AddUlong(sum, character.OwnedNumCur);
        });
        return sum;
    }

    static ulong AddUlong(ulong current, ulong add)
    {
        if (ulong.MaxValue - current < add)
            return ulong.MaxValue;
        return current + add;
    }

    public void ClaimQuestProductionReward()
    {
        if (Slots.ClaimedQuests < int.MaxValue)
            Slots.ClaimedQuests++;
        AddProductionSlots(Constants.QUEST_PRODUCTION_SLOT_REWARD, true, true);
        RefreshUnlockedProductionSlots();
        SaveGame();
    }

    public bool GrantPurchasedProductionSlots(int amount)
    {
        bool already;
        if (amount == 1)
            already = Slots.IapPlus1;
        else if (amount == 3)
            already = Slots.IapPlus3;
        else if (amount == 5)
            already = Slots.IapPlus5;
        else if (amount == 10)
            already = Slots.IapPlus10;
        else
            return false;
        if (already)
            return false;
        if (amount == 1)
            Slots.IapPlus1 = true;
        else if (amount == 3)
            Slots.IapPlus3 = true;
        else if (amount == 5)
            Slots.IapPlus5 = true;
        else
            Slots.IapPlus10 = true;
        Idle.NotePurchase();
        AddProductionSlots(amount, true, true);
        RefreshUnlockedProductionSlots();
        SaveGame();
        return true;
    }

    public bool TryClaimShopDaily()
    {
        if (Shop == null || !Shop.CanClaimDailyToday())
            return false;
        Shop.NoteLoginToday();
        int day = Shop.NextDailyDay();
        ulong rgb = ShopState.DailyRgbEach(day, Shop.LoginTotalDays);
        if (rgb > 0)
        {
            GainRgb(ref CurR, MaxR, rgb, 0);
            GainRgb(ref CurG, MaxG, rgb, 1);
            GainRgb(ref CurB, MaxB, rgb, 2);
            UpdateRGBProductionScene();
        }
        ulong pixels = ShopState.DailyPixelEach(day, Shop.LoginStreakDays);
        if (pixels > 0)
            GrantGradationPixels(pixels);
        if (ShopState.DailyGivesCharm(day))
            AddBattleItem(ItemIds.EnmusubiOmamori, 1);
        if (Shop.DailyClaimedCount < ulong.MaxValue)
            Shop.DailyClaimedCount++;
        Shop.DailyLastClaimDate = ShopState.Today();
        SaveGame();
        if (ControllerShop != null)
            ControllerShop.RefreshIfVisible();
        return true;
    }

    // ストア決済の前は、確認のあと付与する。後で IAP に差し替える。
    public bool TryBuyShopSpeed16()
    {
        if (Shop == null || Shop.IapSpeed16)
            return false;
        ShowConfirm(
            "16倍速（8倍速付き）\nを ¥1000 で購入しますか？\n\n※処理落ちでスピードが上がらない場合があります。\n8倍速を経験してからのご購入を推奨いたします。",
            () =>
        {
            if (Shop.IapSpeed16)
                return;
            Shop.IapSpeed16 = true;
            Idle.NotePurchase();
            BattleSpeedCap = 16;
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
            if (ControllerBattle != null)
                ControllerBattle.RefreshSpeedChoice();
        });
        return true;
    }

    public bool CanBuyShopPixelSlots(int amount)
    {
        return Slots != null && Slots.PixelSlots + amount <= Constants.PRODUCTION_SLOT_MAX;
    }

    public bool CanBuyShopCharacterSlots(int amount)
    {
        return Slots != null && Slots.CharacterSlots + amount <= Constants.PRODUCTION_SLOT_MAX;
    }

    public bool CanBuyShopImportSlots(int amount)
    {
        if (Quests == null || amount < 1)
            return false;
        return Quests.ImportCap + amount <= ImportSizeRules.MaxCount;
    }

    public bool CanBuyShopBundleSlots(int amount)
    {
        return CanBuyShopPixelSlots(amount) && CanBuyShopCharacterSlots(amount) && CanBuyShopImportSlots(amount);
    }

    public bool CanBuyShopHospitalSlots()
    {
        return Hospital != null && Shop != null
            && !ShopState.HospitalPlus2SoldOut(Shop.IapHospitalPlus2)
            && Hospital.UnlockedBeds + ShopState.HospitalPlus2Beds <= HospitalState.MaxBeds;
    }

    public bool TryBuyShopPixelSlots(int amount)
    {
        if (Shop == null || amount != 1 || ShopState.SlotProductSoldOut(Shop.IapPixelPlus1) || !CanBuyShopPixelSlots(1))
            return false;
        int bought = Shop.IapPixelPlus1;
        ShowConfirm(
            "ピクセル生成枠 +1\nを ¥200 で購入しますか？\n\n" + ShopState.SlotProductLimitNote(bought),
            () =>
        {
            if (ShopState.SlotProductSoldOut(Shop.IapPixelPlus1) || !CanBuyShopPixelSlots(1))
                return;
            Shop.IapPixelPlus1++;
            Idle.NotePurchase();
            AddProductionSlots(1, true, false);
            RefreshUnlockedProductionSlots();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopCharacterSlots(int amount)
    {
        if (Shop == null || amount != 1 || ShopState.SlotProductSoldOut(Shop.IapCharacterPlus1) || !CanBuyShopCharacterSlots(1))
            return false;
        int bought = Shop.IapCharacterPlus1;
        ShowConfirm(
            "キャラ生成枠 +1\nを ¥200 で購入しますか？\n\n" + ShopState.SlotProductLimitNote(bought),
            () =>
        {
            if (ShopState.SlotProductSoldOut(Shop.IapCharacterPlus1) || !CanBuyShopCharacterSlots(1))
                return;
            Shop.IapCharacterPlus1++;
            Idle.NotePurchase();
            AddProductionSlots(1, false, true);
            RefreshUnlockedProductionSlots();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopImportSlots(int amount)
    {
        if (Shop == null || amount != 1 || ShopState.SlotProductSoldOut(Shop.IapImportPlus1) || !CanBuyShopImportSlots(1))
            return false;
        int bought = Shop.IapImportPlus1;
        ShowConfirm(
            "キャラ読込枠 +1\nを ¥200 で購入しますか？\n\n" + ShopState.SlotProductLimitNote(bought),
            () =>
        {
            if (ShopState.SlotProductSoldOut(Shop.IapImportPlus1) || !CanBuyShopImportSlots(1))
                return;
            Shop.IapImportPlus1++;
            Idle.NotePurchase();
            RaiseImportCap(1);
            ApplyStoredImportCap();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopHospitalSlots()
    {
        if (!CanBuyShopHospitalSlots())
            return false;
        int bought = Shop.IapHospitalPlus2;
        ShowConfirm(
            "回復枠＋2\nを ¥500 で購入しますか？\n\n" + ShopState.HospitalPlus2LimitNote(bought),
            () =>
        {
            if (!CanBuyShopHospitalSlots())
                return;
            if (!Hospital.TryGrantBeds(ShopState.HospitalPlus2Beds, HospitalState.NowUnixMs(), TryReturnHospitalSpirit))
                return;
            Shop.IapHospitalPlus2++;
            Idle.NotePurchase();
            ShowCharacterOwnedNum();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
            if (ControllerHospital != null)
                ControllerHospital.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopBundleSlots(int amount)
    {
        if (Shop == null || (amount != 1 && amount != 3))
            return false;
        int bought = amount == 1 ? Shop.IapBundlePlus1 : Shop.IapBundlePlus3;
        if (ShopState.SlotProductSoldOut(bought))
            return false;
        if (!CanBuyShopBundleSlots(amount))
            return false;
        int yen = amount == 1 ? 500 : 1000;
        string title = amount == 1
            ? "ピクセル＆キャラ生成＆読込枠 +1\nを ¥500 で購入しますか？"
            : "ピクセル＆キャラ生成＆読込枠 +3\nを ¥1000 で購入しますか？";
        ShowConfirm(title + "\n\n" + ShopState.SlotProductLimitNote(bought), () =>
        {
            if (amount == 1)
            {
                if (ShopState.SlotProductSoldOut(Shop.IapBundlePlus1) || !CanBuyShopBundleSlots(1))
                    return;
                Shop.IapBundlePlus1++;
            }
            else
            {
                if (ShopState.SlotProductSoldOut(Shop.IapBundlePlus3) || !CanBuyShopBundleSlots(3))
                    return;
                Shop.IapBundlePlus3++;
            }
            Idle.NotePurchase();
            AddProductionSlots(amount, true, true);
            RaiseImportCap(amount);
            ApplyStoredImportCap();
            RefreshUnlockedProductionSlots();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopExpOrbs(int itemId, int count, int yen)
    {
        if (!ItemIds.IsExpOrb(itemId) || count < 1 || yen < 1)
            return false;
        string name = ItemIds.DisplayName(itemId);
        ShowConfirm(name + " ×" + UiNumber.Format(count) + "\nを ¥" + yen.ToString() + " で購入しますか？", () =>
        {
            AddBattleItem(itemId, count);
            Idle.NotePurchase();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopCharm(int count, int yen)
    {
        if (count < 1 || yen < 1)
            return false;
        ShowConfirm("縁結びのお守り ×" + UiNumber.Format(count) + "\nを ¥" + yen.ToString() + " で購入しますか？", () =>
        {
            AddBattleItem(ItemIds.EnmusubiOmamori, count);
            Idle.NotePurchase();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
        });
        return true;
    }

    public bool TryBuyShopGachaTickets(int count)
    {
        int yen = ShopState.GachaTicketPriceYen(count);
        if (yen < 1 || Gacha == null)
            return false;
        ShowConfirm("ガチャチケット ×" + UiNumber.Format(count) + "\nを ¥" + yen.ToString() + " で購入しますか？", () =>
        {
            if (ShopState.GachaTicketPriceYen(count) < 1)
                return;
            Gacha.AddPaidTickets(count);
            Idle.NotePurchase();
            SaveGame();
            if (ControllerShop != null)
                ControllerShop.RefreshIfVisible();
            if (ControllerGacha != null)
                ControllerGacha.RefreshIfVisible();
        });
        return true;
    }


    public bool EnsureDailyQuests()
    {
        bool changed = DailyQuests.EnsureToday(DailyMetricValue, new SystemBattleRandom());
        DailyQuests.RefreshClears(DailyMetricValue);
        return changed;
    }

    public ulong DailyMetricValue(DailyQuestMetric metric)
    {
        switch (metric)
        {
            case DailyQuestMetric.CharacterCompletions:
                return Quests.CharacterCompletions;
            case DailyQuestMetric.PixelCompletions:
                return Quests.PixelCompletions;
            case DailyQuestMetric.EnemyDefeats:
                return Quests.EnemyDefeats;
            case DailyQuestMetric.RgbProduced:
                return AddUlong(AddUlong(Quests.TotalR, Quests.TotalG), Quests.TotalB);
            case DailyQuestMetric.FusionCount:
                return SumFusionCount();
            case DailyQuestMetric.ExpOrbUses:
                return Quests.ExpOrbUses;
            default:
                return 0;
        }
    }

    public bool TryClaimDailyQuestSlot(int slotIndex)
    {
        EnsureDailyQuests();
        if (!DailyQuests.TryClaimSlot(slotIndex))
            return false;
        Gacha.AddFreeTickets(1);
        GrantDailyQuestReward(slotIndex);
        SaveGame();
        UpdateRGBProductionScene();
        if (ControllerGacha != null)
            ControllerGacha.RefreshIfVisible();
        if (ControllerBattle != null)
            ControllerBattle.RefreshQuestBoard();
        return true;
    }

    // チケット1枚に加えて、RGBクエストはいまのタップ500回分を R・G・B それぞれ。ピクセルクエストは全ピクセル500個。
    void GrantDailyQuestReward(int slotIndex)
    {
        if (slotIndex == DailyQuestCatalog.SlotAfternoon)
        {
            GrantGradationPixels(500);
            return;
        }
        const int taps = 500;
        GainRgb(ref CurR, MaxR, TapBundle(AddUlong(EffectiveRgbTap(IncreaseValueR), EnhanceRgbTapBonus()), taps), 0);
        GainRgb(ref CurG, MaxG, TapBundle(AddUlong(EffectiveRgbTap(IncreaseValueG), EnhanceRgbTapBonus()), taps), 1);
        GainRgb(ref CurB, MaxB, TapBundle(AddUlong(EffectiveRgbTap(IncreaseValueB), EnhanceRgbTapBonus()), taps), 2);
    }

    public GachaPullBatch TryGachaPull(int count)
    {
        GachaPullBatch batch = new GachaPullBatch();
        if (count != 1 && count != 10)
        {
            batch.Error = "回数は1か10です";
            return batch;
        }
        if (!Gacha.CanDraw(count))
        {
            batch.Error = "チケットが足りません";
            return batch;
        }
        int draws = count == 10 ? 11 : 1;
        List<int> seenOrbs = Idle != null ? Idle.SeenOrbSizes() : new List<int> { ItemIds.ExpOrb8 };
        IBattleRandom random = new SystemBattleRandom();
        // 連中の新規／重複判定のため、仮の所持で順に進める。消費確定前は本番を変えない。
        StillState rolling = Stills.Clone();
        for (int i = 0; i < count; i++)
        {
            GachaReward reward = GachaDraw.RollOne(rolling, random, seenOrbs);
            batch.Rewards.Add(reward);
            if (reward != null && reward.StillId > 0)
                rolling.TryAddCopy(reward.StillId);
        }
        if (count == 10)
        {
            GachaReward bonus = GachaDraw.RollGuaranteedStill(rolling, random, seenOrbs);
            batch.Rewards.Add(bonus);
        }

        int usedFree;
        int usedPaid;
        if (!Gacha.TryConsumeTickets(count, out usedFree, out usedPaid))
        {
            batch.Error = "チケットが足りません";
            batch.Rewards.Clear();
            return batch;
        }
        batch.UsedFree = usedFree;
        batch.UsedPaid = usedPaid;
        for (int i = 0; i < batch.Rewards.Count; i++)
            ApplyGachaReward(batch.Rewards[i], seenOrbs);
        batch.SelectTicketsGained = Gacha.NoteDraws(draws);
        batch.Ok = true;
        ApplyStillBonuses();
        SaveGame();
        UpdateRGBProductionScene();
        RefreshMessages();
        RefreshMessageButton();
        if (ControllerGacha != null)
            ControllerGacha.RefreshIfVisible();
        return batch;
    }

    void ApplyGachaReward(GachaReward reward, List<int> seenOrbs)
    {
        if (reward == null)
            return;
        if (reward.StillId > 0)
        {
            Stills.TryAddCopy(reward.StillId);
            return;
        }
        MessageGift[] overflow;
        if (reward.Category == GachaCategory.Rgb || reward.Kind == GachaRewardKind.Rgb)
        {
            int taps = reward.Amount > 0 ? reward.Amount : 250;
            overflow = GrantRgbWithHold(
                TapBundle(EffectiveRgbTap(IncreaseValueR), taps),
                TapBundle(EffectiveRgbTap(IncreaseValueG), taps),
                TapBundle(EffectiveRgbTap(IncreaseValueB), taps));
        }
        else if (reward.Category == GachaCategory.Pixel || reward.Kind == GachaRewardKind.Pixel)
        {
            int amount = reward.Amount > 0 ? reward.Amount : 100;
            overflow = GrantGradationPixelsWithHold((ulong)amount);
        }
        else
        {
            int each = reward.Amount > 0 ? reward.Amount : 100;
            List<int> sizes = seenOrbs;
            if (sizes == null || sizes.Count == 0)
                sizes = new List<int> { ItemIds.ExpOrb8 };
            overflow = GrantOrbsWithHold(sizes, each);
        }
        HoldGachaOverflow(reward, overflow);
    }

    void HoldGachaOverflow(GachaReward reward, MessageGift[] overflow)
    {
        if (_messages == null || overflow == null || overflow.Length == 0)
            return;
        string name = reward != null && !string.IsNullOrEmpty(reward.Label) ? reward.Label.Replace("\n", " ") : "素材";
        _messages.HoldGachaOverflow("抽選結果の" + name + "です。最大値超過のため受取を保留しています。", overflow);
    }

    public MessageGift[] ApplyGachaHoldGifts(MessageGift[] gifts)
    {
        List<MessageGift> rest = new List<MessageGift>();
        if (gifts == null)
            return rest.ToArray();
        for (int i = 0; i < gifts.Length; i++)
        {
            MessageGift gift = gifts[i];
            if (gift == null)
                continue;
            MessageGift[] overflow = null;
            if (gift.Kind == MessageGiftKind.Rgb)
                overflow = GrantRgbWithHold(HoldAmount(gift.R), HoldAmount(gift.G), HoldAmount(gift.B));
            else if (gift.Kind == MessageGiftKind.AllPixel)
                overflow = GrantGradationPixelsWithHold(HoldAmount(gift.Count));
            else if (gift.Kind == MessageGiftKind.Pixel)
                overflow = GrantPixelWithHold((int)gift.R, (int)gift.G, (int)gift.B, HoldAmount(gift.Count));
            else if (gift.Kind == MessageGiftKind.Item)
            {
                int count = gift.Count > int.MaxValue ? int.MaxValue : (int)(gift.Count > 0 ? gift.Count : 0);
                overflow = GrantOrbsWithHold(new List<int> { gift.Choice }, count);
            }
            if (overflow == null)
                continue;
            for (int o = 0; o < overflow.Length; o++)
            {
                if (overflow[o] != null)
                    rest.Add(overflow[o]);
            }
        }
        return rest.ToArray();
    }

    public string GachaHoldWarning(MessageGift[] gifts)
    {
        if (gifts == null || gifts.Length == 0)
            return "";
        bool anyRoom = false;
        bool anyClip = false;
        for (int i = 0; i < gifts.Length; i++)
        {
            MessageGift gift = gifts[i];
            if (gift == null)
                continue;
            if (gift.Kind == MessageGiftKind.Rgb)
            {
                ulong addR = HoldAmount(gift.R);
                ulong addG = HoldAmount(gift.G);
                ulong addB = HoldAmount(gift.B);
                anyClip |= (addR > 0 && RgbChannelClips(CurR, MaxR, addR))
                    || (addG > 0 && RgbChannelClips(CurG, MaxG, addG))
                    || (addB > 0 && RgbChannelClips(CurB, MaxB, addB));
                anyRoom |= RgbHasRoom(CurR, MaxR, addR)
                    || RgbHasRoom(CurG, MaxG, addG)
                    || RgbHasRoom(CurB, MaxB, addB);
            }
            else if (gift.Kind == MessageGiftKind.AllPixel)
            {
                bool clip;
                bool room;
                GradationHoldState(HoldAmount(gift.Count), out clip, out room);
                anyClip |= clip;
                anyRoom |= room;
            }
            else if (gift.Kind == MessageGiftKind.Pixel)
            {
                ulong have = PixelStock((int)gift.R, (int)gift.G, (int)gift.B);
                ulong add = HoldAmount(gift.Count);
                anyClip |= add > 0 && ulong.MaxValue - have < add;
                anyRoom |= add > 0 && have < ulong.MaxValue;
            }
            else if (gift.Kind == MessageGiftKind.Item)
            {
                int have = GetItemCount(gift.Choice);
                int add = gift.Count > int.MaxValue ? int.MaxValue : (int)(gift.Count > 0 ? gift.Count : 0);
                anyClip |= add > 0 && have > int.MaxValue - add;
                anyRoom |= add > 0 && have < int.MaxValue;
            }
        }
        if (!anyClip)
            return "";
        if (!anyRoom)
            return "まだ上限のため受け取れません";
        return "上限を超える分は、受け取り後も保留されます";
    }

    MessageGift[] GrantRgbWithHold(ulong addR, ulong addG, ulong addB)
    {
        ulong overR = GainRgbKeepOverflow(ref CurR, MaxR, addR, 0);
        ulong overG = GainRgbKeepOverflow(ref CurG, MaxG, addG, 1);
        ulong overB = GainRgbKeepOverflow(ref CurB, MaxB, addB, 2);
        if (overR == 0 && overG == 0 && overB == 0)
            return new MessageGift[0];
        return new MessageGift[] { Gift.Rgb(HoldLong(overR), HoldLong(overG), HoldLong(overB)) };
    }

    ulong GainRgbKeepOverflow(ref ulong current, ulong max, ulong amount, int channel)
    {
        ulong before = current;
        GainRgb(ref current, max, amount, channel);
        ulong gained = current > before ? current - before : 0;
        return amount > gained ? amount - gained : 0;
    }

    MessageGift[] GrantGradationPixelsWithHold(ulong amount)
    {
        if (_pixels == null || amount == 0 || GameConfig.GRADATION_LEVELS <= 0)
            return new MessageGift[0];
        if (amount > (ulong)long.MaxValue)
            amount = (ulong)long.MaxValue;
        int[] colors = GradationColors();
        List<MessageGift> overflow = new List<MessageGift>();
        ulong sameOver = 0;
        bool mixed = false;
        bool anyOver = false;
        for (int r = 0; r < colors.Length; r++)
        {
            for (int g = 0; g < colors.Length; g++)
            {
                for (int b = 0; b < colors.Length; b++)
                {
                    ulong left = AddPixelKeepOverflow(colors[r], colors[g], colors[b], amount);
                    if (left == 0)
                    {
                        if (anyOver)
                            mixed = true;
                        continue;
                    }
                    if (!anyOver)
                        sameOver = left;
                    else if (left != sameOver)
                        mixed = true;
                    anyOver = true;
                    overflow.Add(Gift.Pixel(colors[r], colors[g], colors[b], HoldLong(left)));
                }
            }
        }
        RefreshGradationPixelViews();
        if (!anyOver)
            return new MessageGift[0];
        if (!mixed)
            return new MessageGift[] { Gift.AllPixel(HoldLong(sameOver)) };
        return overflow.ToArray();
    }

    MessageGift[] GrantPixelWithHold(int r, int g, int b, ulong amount)
    {
        ulong left = AddPixelKeepOverflow(r, g, b, amount);
        if (left == 0)
            return new MessageGift[0];
        return new MessageGift[] { Gift.Pixel(r, g, b, HoldLong(left)) };
    }

    ulong AddPixelKeepOverflow(int r, int g, int b, ulong amount)
    {
        if (_pixels == null || amount == 0)
            return 0;
        ulong have = PixelStock(r, g, b);
        ulong room = ulong.MaxValue - have;
        ulong give = amount <= room ? amount : room;
        if (give > (ulong)long.MaxValue)
            give = (ulong)long.MaxValue;
        if (give > 0)
            AddBattlePixels(r, g, b, (long)give);
        return amount - give;
    }

    void RefreshGradationPixelViews()
    {
        if (CharactersIDProductionPixel != null)
        {
            for (int i = 1; i < CharactersIDProductionPixel.Length; i++)
                UpdateSliderPixelProduction(i);
        }
        RefreshPixelListCounts();
    }

    MessageGift[] GrantOrbsWithHold(List<int> sizes, int each)
    {
        List<MessageGift> overflow = new List<MessageGift>();
        if (sizes == null || each <= 0)
            return overflow.ToArray();
        for (int i = 0; i < sizes.Count; i++)
        {
            int itemId = sizes[i];
            int have = GetItemCount(itemId);
            int room = have >= int.MaxValue ? 0 : int.MaxValue - have;
            int give = each <= room ? each : room;
            if (give > 0)
                AddBattleItem(itemId, give);
            int left = each - give;
            if (left > 0)
                overflow.Add(Gift.Item(itemId, left));
        }
        return overflow.ToArray();
    }

    void GradationHoldState(ulong amount, out bool clip, out bool room)
    {
        clip = false;
        room = false;
        if (amount == 0 || GameConfig.GRADATION_LEVELS <= 0)
            return;
        int[] colors = GradationColors();
        for (int r = 0; r < colors.Length; r++)
        {
            for (int g = 0; g < colors.Length; g++)
            {
                for (int b = 0; b < colors.Length; b++)
                {
                    ulong have = PixelStock(colors[r], colors[g], colors[b]);
                    if (have < ulong.MaxValue)
                        room = true;
                    if (ulong.MaxValue - have < amount)
                        clip = true;
                }
            }
        }
    }

    static bool RgbHasRoom(ulong current, ulong max, ulong amount)
    {
        return amount > 0 && current < max;
    }

    static ulong HoldAmount(long value)
    {
        return value > 0 ? (ulong)value : 0;
    }

    static long HoldLong(ulong value)
    {
        return value > (ulong)long.MaxValue ? long.MaxValue : (long)value;
    }

    public bool TryUseSelectTicket(int stillId, out string message)
    {
        message = "";
        if (Gacha.SelectTickets < 1)
        {
            message = "選択チケットがありません";
            return false;
        }
        if (Stills == null || !Stills.HasSelectable())
        {
            message = "すべてのスチルが5凸のため使えません";
            return false;
        }
        StillDef def = StillCatalog.Find(stillId);
        if (def == null)
        {
            message = "スチルが見つかりません";
            return false;
        }
        if (Stills.Copies(stillId) >= StillCatalog.MaxCopies)
        {
            message = "このスチルはすでに5凸です";
            return false;
        }
        if (!Gacha.TryConsumeSelectTicket())
        {
            message = "選択チケットがありません";
            return false;
        }
        if (!Stills.TryAddCopy(stillId))
        {
            Gacha.AddSelectTickets(1);
            message = "付与に失敗したのでチケットを戻しました";
            return false;
        }
        int copies = Stills.Copies(stillId);
        message = def.Title + " を獲得（" + copies.ToString() + "/" + StillCatalog.MaxCopies.ToString() + "凸）";
        ApplyStillBonuses();
        SaveGame();
        if (ControllerGacha != null)
            ControllerGacha.RefreshIfVisible();
        return true;
    }

    public long DailyQuestProgress(DailyQuestEntry entry)
    {
        return DailyQuestState.Progress(entry, DailyMetricValue);
    }

    void PushButtonAdPixelSlot()
    {
        ShowRewardedForSlot(true);
    }

    void PushButtonAdCharacterSlot()
    {
        ShowRewardedForSlot(false);
    }

    bool CanWatchAd(bool pixel)
    {
        return RemainingAdTenths(pixel) >= 10;
    }

    // 1回を10とする。クリア1件でピクセルは2（0.2）、キャラは1（0.1）。初期の1回は10。
    static int AdCreditTenths(int quests, bool pixel)
    {
        if (quests < 0)
            quests = 0;
        long bonus = pixel ? (long)quests * 2L : (long)quests;
        long total = 10L + bonus;
        if (total > int.MaxValue)
            total = int.MaxValue;
        return (int)total;
    }

    static string FormatAdTenths(int tenths)
    {
        if (tenths < 0)
            tenths = 0;
        return (tenths / 10).ToString() + "." + (tenths % 10).ToString();
    }

    int RemainingAdTenths(bool pixel)
    {
        int slots = pixel ? Slots.PixelSlots : Slots.CharacterSlots;
        int used = pixel ? Slots.AdPixelSlots : Slots.AdCharacterSlots;
        int quests = CountClearedQuests();
        int credit = AdCreditTenths(quests, pixel) - used * 10;
        int slotLeft = (Constants.PRODUCTION_SLOT_MAX - slots) * 10;
        if (credit < 0)
            credit = 0;
        if (slotLeft < 0)
            slotLeft = 0;
        return credit < slotLeft ? credit : slotLeft;
    }

    int CountClearedQuests()
    {
        QuestDef[] all = QuestCatalog.All;
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (QuestCountsForAd(all[i]))
                count++;
        }
        return count;
    }

    bool QuestCountsForAd(QuestDef def)
    {
        if (def == null)
            return false;
        if (IsQuestClaimed(def))
            return true;
        return QuestReached(def);
    }

    void ShowRewardedForSlot(bool pixel)
    {
        if (_adBusy || !CanWatchAd(pixel))
            return;
        if (AdWatchConfirm)
        {
            ShowConfirm(AdConfirmMessage("広告が流れますよろしいですか？"), () => PlayRewardedForSlot(pixel), true);
            return;
        }
        PlayRewardedForSlot(pixel);
    }

    void PlayRewardedForSlot(bool pixel)
    {
        if (_adBusy || !CanWatchAd(pixel))
            return;
#if UNITY_ANDROID || UNITY_EDITOR
        _adBusy = true;
        if (!AdService.TryShowRewarded(
            () =>
            {
                _adBusy = false;
                Idle.NoteAdSuccess();
                GrantAdWatchBonus();
                GrantAdSlot(pixel);
            },
            () => { _adBusy = false; }))
        {
            _adBusy = false;
        }
#else
        Debug.LogWarning("広告はAndroidで表示します。");
#endif
    }

    GameObject AdConfirm;
    RectTransform _adConfirmCard;
    RectTransform _adConfirmTextRect;
    Text _adConfirmText;
    GameObject _adConfirmBonus;
    Action _adConfirmYes;

    public void ShowConfirm(string message, Action onYes)
    {
        ShowConfirm(message, onYes, false);
    }

    public void ShowConfirm(string message, Action onYes, bool withAdWatchBonus)
    {
        _adConfirmYes = onYes;
        EnsureAdConfirm();
        if (AdConfirm == null)
        {
            _adConfirmYes = null;
            return;
        }
        if (_adConfirmText != null)
            _adConfirmText.text = message ?? "";
        if (_adConfirmBonus != null)
            _adConfirmBonus.SetActive(withAdWatchBonus);
        if (_adConfirmTextRect != null)
        {
            if (withAdWatchBonus)
            {
                _adConfirmTextRect.anchorMin = new Vector2(0f, 0.64f);
                _adConfirmTextRect.anchorMax = Vector2.one;
                _adConfirmTextRect.offsetMin = new Vector2(36f, 8f);
                _adConfirmTextRect.offsetMax = new Vector2(-36f, -24f);
            }
            else
            {
                _adConfirmTextRect.anchorMin = new Vector2(0f, 0.42f);
                _adConfirmTextRect.anchorMax = Vector2.one;
                _adConfirmTextRect.offsetMin = new Vector2(36f, 12f);
                _adConfirmTextRect.offsetMax = new Vector2(-36f, -28f);
            }
        }
        if (_adConfirmCard != null)
        {
            bool tall = withAdWatchBonus || (message != null && message.IndexOf('\n') >= 0);
            _adConfirmCard.sizeDelta = new Vector2(980f, withAdWatchBonus ? 640f : (tall ? 560f : 420f));
        }
        AdConfirm.SetActive(true);
        AdConfirm.transform.SetAsLastSibling();
    }

    void EnsureAdConfirm()
    {
        if (AdConfirm != null)
            return;
        GameObject canvas = GameObject.Find("CanvasProduction");
        if (canvas == null)
            return;

        AdConfirm = new GameObject("AdConfirm", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        AdConfirm.transform.SetParent(canvas.transform, false);
        RectTransform root = AdConfirm.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.localScale = Vector3.one;
        Canvas overlay = AdConfirm.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 4000;
        Image dim = AdConfirm.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.62f);
        dim.raycastTarget = true;

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(AdConfirm.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(980f, 420f);
        _adConfirmCard = cardRect;
        Image cardImage = card.GetComponent<Image>();
        cardImage.color = new Color(0.08f, 0.09f, 0.12f, 1f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(card.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.42f);
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(36f, 12f);
        textRect.offsetMax = new Vector2(-36f, -28f);
        _adConfirmTextRect = textRect;
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = 36;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "";
        _adConfirmText = text;

        _adConfirmBonus = BuildAdConfirmBonus(card.transform, font);
        _adConfirmBonus.SetActive(false);

        Button yes = CreateAdConfirmButton(card.transform, "ButtonAdConfirmYes", "はい", new Color(0.25f, 0.45f, 0.75f, 1f), font, true);
        Button no = CreateAdConfirmButton(card.transform, "ButtonAdConfirmNo", "いいえ", new Color(0.75f, 0.25f, 0.25f, 1f), font, false);
        yes.onClick.AddListener(AcceptAdConfirm);
        no.onClick.AddListener(DismissAdConfirm);
        AdConfirm.SetActive(false);
    }

    GameObject BuildAdConfirmBonus(Transform parent, Font font)
    {
        GameObject root = new GameObject("AdWatchBonus", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 0.30f);
        rootRect.anchorMax = new Vector2(1f, 0.64f);
        rootRect.offsetMin = new Vector2(28f, 0f);
        rootRect.offsetMax = new Vector2(-28f, 0f);

        Text head = CreateAdConfirmBonusText("Head", root.transform, font, 26, "広告視聴完了のたびに");
        PlaceAdConfirmBonusLine(head.rectTransform, 0f, 72f, 34f);

        BuildAdConfirmBonusRow(root.transform, font, 28f, ProductionPlaceIcon(Place.CreatePixel), "全ピクセルを100個");
        BuildAdConfirmBonusRow(root.transform, font, -12f, ProductionPlaceIcon(Place.CreateR), "RGBをそれぞれ100タップ分");

        Text foot = CreateAdConfirmBonusText("Foot", root.transform, font, 26, "もらえます");
        PlaceAdConfirmBonusLine(foot.rectTransform, 0f, -52f, 34f);
        return root;
    }

    void BuildAdConfirmBonusRow(Transform parent, Font font, float y, Sprite sprite, string label)
    {
        GameObject row = new GameObject("BonusRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        row.transform.SetParent(parent, false);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.anchoredPosition = new Vector2(0f, y);
        rowRect.sizeDelta = new Vector2(0f, 48f);
        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 12f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fit = row.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.transform.SetParent(row.transform, false);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = sprite;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.gameObject.SetActive(sprite != null);
        RectTransform iconRect = icon.rectTransform;
        iconRect.sizeDelta = new Vector2(40f, 40f);

        Text text = CreateAdConfirmBonusText("Label", row.transform, font, 26, label);
        text.alignment = TextAnchor.MiddleLeft;
        ContentSizeFitter textFit = text.gameObject.AddComponent<ContentSizeFitter>();
        textFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        textFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        text.rectTransform.sizeDelta = new Vector2(0f, 40f);
    }

    static Text CreateAdConfirmBonusText(string name, Transform parent, Font font, int size, string value)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.82f, 0.84f, 0.88f, 1f);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = value;
        return text;
    }

    static void PlaceAdConfirmBonusLine(RectTransform rect, float x, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(0f, height);
    }

    static Button CreateAdConfirmButton(Transform parent, string name, string label, Color color, Font font, bool yes)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(yes ? 0.18f : 0.54f, 0.06f);
        rect.anchorMax = new Vector2(yes ? 0.46f : 0.82f, 0.24f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        obj.GetComponent<Image>().color = color;
        Button button = obj.GetComponent<Button>();
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(obj.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = label;
        return button;
    }

    void AcceptAdConfirm()
    {
        Action yes = _adConfirmYes;
        _adConfirmYes = null;
        if (AdConfirm != null)
            AdConfirm.SetActive(false);
        if (yes != null)
            yes();
    }

    void DismissAdConfirm()
    {
        _adConfirmYes = null;
        if (AdConfirm != null)
            AdConfirm.SetActive(false);
    }

    void GrantAdSlot(bool pixel)
    {
        if (!CanWatchAd(pixel))
            return;
        if (pixel)
            Slots.AdPixelSlots++;
        else
            Slots.AdCharacterSlots++;
        AddProductionSlots(1, pixel, !pixel);
        RefreshUnlockedProductionSlots();
        SaveGame();
    }

    void AddProductionSlots(int amount, bool pixel, bool character)
    {
        if (amount < 1)
            return;
        if (pixel)
            Slots.PixelSlots = ProductionSlotState.ClampCount(Slots.PixelSlots + amount);
        if (character)
            Slots.CharacterSlots = ProductionSlotState.ClampCount(Slots.CharacterSlots + amount);
    }

    void RefreshUnlockedProductionSlots()
    {
        EnsureProductionSlotRows();
        if (GameObject.Find("ContentPixelProductionList") != null)
        {
            for (int i = 1; i <= Slots.PixelSlots; i++)
            {
                UpdateCharacterPixelProduction(i);
                UpdatePixelColorPixelProduction(i);
                UpdateSliderPixelProduction(i);
                RefreshPixelWorkerLook(i);
            }
        }
        if (GameObject.Find("ContentCharacterProductionList") != null)
            UpdateProductionCharacterScene();
    }

    void EnsureProductionSlotRows()
    {
        Transform pixelList = GameObject.Find("ContentPixelProductionList") != null
            ? GameObject.Find("ContentPixelProductionList").transform : null;
        Transform characterList = GameObject.Find("ContentCharacterProductionList") != null
            ? GameObject.Find("ContentCharacterProductionList").transform : null;
        if (pixelList != null)
        {
            EnsureClonedRows(pixelList, "PrefabOnePixelProduction", Slots.PixelSlots);
            ApplySlotRowVisibility(pixelList, "PrefabOnePixelProduction", Slots.PixelSlots);
            EnsureAdSlotButton(pixelList, "ButtonAdUnlockPixelSlot", true);
        }
        if (characterList != null)
        {
            EnsureClonedRows(characterList, "PrefabOneCharacterProduction", Slots.CharacterSlots);
            ApplySlotRowVisibility(characterList, "PrefabOneCharacterProduction", Slots.CharacterSlots);
            EnsureAdSlotButton(characterList, "ButtonAdUnlockCharacterSlot", false);
        }
        RefreshProductionUiCacheIfRowsMissing(pixelList, characterList);
    }

    static void ApplySlotRowVisibility(Transform list, string rowPrefix, int count)
    {
        for (int i = 0; i < list.childCount; i++)
        {
            Transform child = list.GetChild(i);
            if (!child.name.StartsWith(rowPrefix, StringComparison.Ordinal))
                continue;
            int index = ProductionSlotIndex(child.name);
            if (index < 1)
                continue;
            child.gameObject.SetActive(index <= count);
        }
    }

    void EnsureClonedRows(Transform list, string rowPrefix, int count)
    {
        Transform template = list.Find(rowPrefix + "01");
        if (template == null || count <= Constants.PRODUCTION_SLOT_INITIAL)
            return;
        if (count > Constants.PRODUCTION_SLOT_MAX)
            count = Constants.PRODUCTION_SLOT_MAX;
        for (int i = Constants.PRODUCTION_SLOT_INITIAL + 1; i <= count; i++)
        {
            string suffix = i.ToString("00");
            if (list.Find(rowPrefix + suffix) != null)
                continue;
            GameObject clone = Instantiate(template.gameObject, list);
            clone.name = rowPrefix + suffix;
            RenameSlotTree(clone.transform, "01", suffix);
            RetargetSlotButtons(clone.transform);
            StripCopiedSlotRuntime(clone.transform);
            InvalidateProductionUiCache();
        }
    }

    void RefreshProductionUiCacheIfRowsMissing(Transform pixelList, Transform characterList)
    {
        if (!_productionUiCacheValid)
            return;
        if (pixelList != null && !_productionUiCacheHasPixelList)
        {
            InvalidateProductionUiCache();
            return;
        }
        if (characterList != null && !_productionUiCacheHasCharacterList)
            InvalidateProductionUiCache();
    }

    // 1行目を複製すると、今ついている担当の絵とオーラまで付いてくる。新しい枠は空なので外す。
    static void StripCopiedSlotRuntime(Transform root)
    {
        PixelWorkerFx[] fxs = root.GetComponentsInChildren<PixelWorkerFx>(true);
        for (int i = 0; i < fxs.Length; i++)
        {
            PixelWorkerFx fx = fxs[i];
            if (fx == null)
                continue;
            fx.DiscardSharedCopy();
            UnityEngine.Object.Destroy(fx);
        }

        CharacterWorkerFx[] workers = root.GetComponentsInChildren<CharacterWorkerFx>(true);
        for (int i = 0; i < workers.Length; i++)
        {
            CharacterWorkerFx workerFx = workers[i];
            if (workerFx == null)
                continue;
            workerFx.DiscardSharedCopy();
            UnityEngine.Object.Destroy(workerFx);
        }

        ShownProductionWorker[] shown = root.GetComponentsInChildren<ShownProductionWorker>(true);
        for (int i = 0; i < shown.Length; i++)
        {
            ShownProductionWorker worker = shown[i];
            if (worker == null)
                continue;
            Button button = worker.GetComponent<Button>();
            if (button != null && button.image != null && worker.OwnedSprite != null && button.image.sprite == worker.OwnedSprite)
                button.image.sprite = null;
            worker.OwnedSprite = null;
            worker.PersonId = 0;
            worker.CharacterId = 0;
        }

        DisableNamedDescendants(root, "PixelWorkerAura");
        DisableNamedDescendants(root, "CharacterWorkerSparks");
        DisableNamedDescendants(root, "CharacterWorkerBack");
        DisableNamedDescendants(root, "CharacterWorkerFront");
        DisableNamedDescendants(root, "CharacterWorkerFigure");
    }

    static void DisableNamedDescendants(Transform root, string objectName)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (child.name == objectName)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
                continue;
            }
            DisableNamedDescendants(child, objectName);
        }
    }

    static void RenameSlotTree(Transform root, string fromSuffix, string toSuffix)
    {
        if (root.name.EndsWith(fromSuffix, StringComparison.Ordinal))
            root.name = root.name.Substring(0, root.name.Length - fromSuffix.Length) + toSuffix;
        for (int i = 0; i < root.childCount; i++)
            RenameSlotTree(root.GetChild(i), fromSuffix, toSuffix);
    }

    static void RetargetSlotButtons(Transform root)
    {
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            int count = button.onClick.GetPersistentEventCount();
            if (count == 0)
                continue;
            var calls = new List<KeyValuePair<UnityEngine.Object, string>>();
            for (int c = 0; c < count; c++)
                calls.Add(new KeyValuePair<UnityEngine.Object, string>(button.onClick.GetPersistentTarget(c), button.onClick.GetPersistentMethodName(c)));
            button.onClick = new Button.ButtonClickedEvent();
            for (int c = 0; c < calls.Count; c++)
            {
                UnityEngine.Object target = calls[c].Key;
                string methodName = calls[c].Value;
                Button captured = button;
                button.onClick.AddListener(() => InvokeNamed(target, methodName, captured.gameObject.name));
            }
        }
    }

    static void InvokeNamed(UnityEngine.Object target, string methodName, string argument)
    {
        if (target == null || string.IsNullOrEmpty(methodName))
            return;
        System.Reflection.MethodInfo method = target.GetType().GetMethod(methodName, new Type[] { typeof(string) });
        if (method != null)
        {
            method.Invoke(target, new object[] { argument });
            return;
        }
        method = target.GetType().GetMethod(methodName, Type.EmptyTypes);
        if (method != null)
            method.Invoke(target, null);
    }

    void EnsureAdSlotButton(Transform list, string buttonName, bool pixel)
    {
        int slots = pixel ? Slots.PixelSlots : Slots.CharacterSlots;
        Transform existing = list.Find(buttonName);
        if (slots >= Constants.PRODUCTION_SLOT_MAX)
        {
            if (existing != null)
                existing.gameObject.SetActive(false);
            Transform hidden = list.Find("TextAdSlotRemain");
            if (hidden != null)
                hidden.gameObject.SetActive(false);
            return;
        }
        if (existing == null)
        {
            GameObject buttonObject = new GameObject(buttonName, typeof(RectTransform));
            buttonObject.transform.SetParent(list, false);
            Image image = buttonObject.AddComponent<Image>();
            Texture2D pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixelTexture.SetPixel(0, 0, Color.white);
            pixelTexture.Apply();
            image.sprite = Sprite.Create(pixelTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            image.color = new Color(0.85f, 0.85f, 0.85f, 1f);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (pixel)
                button.onClick.AddListener(PushButtonAdPixelSlot);
            else
                button.onClick.AddListener(PushButtonAdCharacterSlot);
            GameAudio.BindUi(button);
            InvalidateProductionUiCache();

            GameObject textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 8f);
            textRect.offsetMax = new Vector2(-12f, -8f);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 96;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.black;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            existing = buttonObject.transform;
        }
        existing.gameObject.SetActive(true);
        Image plate = existing.GetComponent<Image>();
        if (plate != null && !pixel)
            plate.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        LayoutElement buttonLayout = existing.GetComponent<LayoutElement>();
        if (buttonLayout == null)
            buttonLayout = existing.gameObject.AddComponent<LayoutElement>();
        buttonLayout.minHeight = 150f;
        buttonLayout.preferredHeight = 150f;
        buttonLayout.flexibleHeight = 0f;
        buttonLayout.flexibleWidth = 1f;

        Transform oldCount = existing.Find("TextAdCount");
        if (oldCount != null)
            Destroy(oldCount.gameObject);

        Text label = existing.Find("Text") != null ? existing.Find("Text").GetComponent<Text>() : null;
        int leftTenths = RemainingAdTenths(pixel);
        bool canWatch = leftTenths >= 10;
        if (label != null)
        {
            label.text = "+";
            label.fontSize = 96;
            label.color = Color.black;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
        }
        Button slotButton = existing.GetComponent<Button>();
        if (slotButton != null)
            slotButton.interactable = canWatch;
        existing.SetAsLastSibling();

        Text count = AdRemainLabel(list, label);
        if (count != null)
        {
            count.gameObject.SetActive(true);
            count.text = "広告視聴可能回数：" + FormatAdTenths(leftTenths) + "回\nクエストクリアにより" + (pixel ? "0.2" : "0.1") + "増加します";
            count.fontSize = 36;
            count.color = Color.white;
            LayoutElement countLayout = count.GetComponent<LayoutElement>();
            if (countLayout != null)
            {
                countLayout.minHeight = 120f;
                countLayout.preferredHeight = 120f;
            }
            count.transform.SetAsLastSibling();
        }
    }

    Text AdRemainLabel(Transform list, Text sample)
    {
        Transform existing = list.Find("TextAdSlotRemain");
        Text text;
        if (existing != null)
        {
            text = existing.GetComponent<Text>();
        }
        else
        {
            GameObject textObject = new GameObject("TextAdSlotRemain", typeof(RectTransform));
            textObject.transform.SetParent(list, false);
            text = textObject.AddComponent<Text>();
            text.font = sample != null && sample.font != null
                ? sample.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.raycastTarget = false;
            existing = textObject.transform;
        }
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.05f;
        LayoutElement layout = existing.GetComponent<LayoutElement>();
        if (layout == null)
            layout = existing.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 84f;
        layout.preferredHeight = 84f;
        layout.flexibleHeight = 0f;
        layout.flexibleWidth = 1f;
        return text;
    }

    static bool IsProductionWorkerButton(Button button)
    {
        if (button == null)
            return false;
        string name = button.name;
        return name.Contains("RProductionHelpCharacter")
            || name.Contains("GProductionHelpCharacter")
            || name.Contains("BProductionHelpCharacter")
            || name.Contains("ButtonPixelProductionCharacter")
            || name.Contains("ButtonCharacterProductionCharacter");
    }

    public bool IsSaving
    {
        get { return _saving; }
    }

    public MessageDirector Messages
    {
        get { return _messages; }
    }

    public bool ProtagonistHasSpecialty(CharacterAttribute attribute)
    {
        PersonClass person = PersonAt(PersonIds.Protagonist);
        return person != null && person.HasSpecialty(attribute);
    }

    const int SpecialtyImportCount = 5;
    const long SpecialtyAuthorCompletions = 500;

    bool GrantEarnedSpecialties()
    {
        PersonClass protagonist = PersonAt(PersonIds.Protagonist);
        if (protagonist == null)
            return false;
        bool added = false;
        added |= TryGrantSpecialty(protagonist, CharacterAttribute.Fire, PersonIds.ClassmateRed);
        added |= TryGrantSpecialty(protagonist, CharacterAttribute.Grass, PersonIds.ClassmateGreen);
        added |= TryGrantSpecialty(protagonist, CharacterAttribute.Water, PersonIds.ClassmateBlue);
        added |= TryGrantSpecialty(protagonist, CharacterAttribute.Light, 0);
        added |= TryGrantSpecialty(protagonist, CharacterAttribute.Dark, 0);
        return added;
    }

    bool TryGrantSpecialty(PersonClass protagonist, CharacterAttribute attribute, int authorPersonId)
    {
        if (protagonist.HasSpecialty(attribute))
            return false;
        bool imported = ImportedAttributeCount(attribute) >= SpecialtyImportCount;
        bool authored = false;
        if (authorPersonId > 0)
        {
            PersonClass author = PersonAt(authorPersonId);
            authored = author != null && author.AuthoredCompletions >= SpecialtyAuthorCompletions;
        }
        if (!imported && !authored)
            return false;
        return protagonist.AddSpecialty(attribute);
    }

    int ImportedAttributeCount(CharacterAttribute attribute)
    {
        CharacterType type = ToCharacterType(attribute);
        if (type == CharacterType.None)
            return 0;
        int count = 0;
        ImportedCharacters.ForEach(character =>
        {
            if (character != null && character.ID >= ImportedCharacters.FirstId && character.CharacterType == type)
                count++;
        });
        return count;
    }

    static CharacterType ToCharacterType(CharacterAttribute attribute)
    {
        switch (attribute)
        {
            case CharacterAttribute.Fire: return CharacterType.Fire;
            case CharacterAttribute.Grass: return CharacterType.Grass;
            case CharacterAttribute.Water: return CharacterType.Water;
            case CharacterAttribute.Light: return CharacterType.Light;
            case CharacterAttribute.Dark: return CharacterType.Dark;
            default: return CharacterType.None;
        }
    }

    static void AddAuthoredCompletions(PersonClass person, int gain)
    {
        if (person == null || gain <= 0)
            return;
        if (person.AuthoredCompletions > long.MaxValue - gain)
            person.AuthoredCompletions = long.MaxValue;
        else
            person.AuthoredCompletions += gain;
    }

    void RefreshCatalogIfOpen()
    {
        if (ControllerCatalog == null || PanelCatalog == null)
            return;
        CanvasGroup group = PanelCatalog.GetComponent<CanvasGroup>();
        if (group != null && group.alpha > 0f)
            ControllerCatalog.Refresh();
    }

    public void CatchUpStory()
    {
        if (Story == null)
            return;
        bool changed = Story.CatchUp(this);
        changed |= SyncStoryPageMails();
        if (changed)
            SaveGame();
        RefreshStoryMarks();
    }

    public void RefreshStoryMarks()
    {
        if (ControllerBattle != null)
            ControllerBattle.RefreshStoryButton();
    }

    public void MarkOpeningSeen()
    {
        if (Story == null || Story.OpeningSeen)
            return;
        Story.MarkOpeningSeen();
        SaveGame();
    }

    public void NoteStoryPage(int chapterId, StoryPageDef page)
    {
        if (Story == null || page == null)
            return;
        bool newlyRead;
        bool changed = Story.View(chapterId, page, out newlyRead);
        bool mailed = SyncStoryPageMails();
        if (!changed && !mailed)
            return;
        RefreshStoryMarks();
        if (newlyRead || mailed)
            RefreshMessageButton();
        SaveGame();
    }

    public bool SyncStoryPageMails()
    {
        if (Story == null)
            return false;
        Story.AddMissingPageMails();
        return DeliverStoryMails(Story.MailLineIds());
    }

    public bool DeliverStoryMails(List<int> lineIds)
    {
        if (_messages == null || lineIds == null || lineIds.Count == 0)
            return false;
        List<int> order = _messages.Save.OrderOf(StoryState.PresentTalkId);
        bool added = false;
        for (int i = 0; i < lineIds.Count; i++)
        {
            int id = lineIds[i];
            if (id <= 0 || order.Contains(id))
                continue;
            order.Add(id);
            added = true;
        }
        if (added)
            _messageUnsaved = true;
        return added;
    }

    public int StoryUnclaimedPages()
    {
        return Story != null ? Story.UnclaimedCount() : 0;
    }

    public string StoryRewardPreview()
    {
        long pixels = (long)StoryUnclaimedPages() * StoryState.RewardCount;
        if (pixels < 0)
            pixels = 0;
        return "全ピクセル × " + UiNumber.Format((ulong)pixels);
    }

    public bool ClaimStoryRewards()
    {
        if (Story == null || _pixels == null)
            return false;
        if (Story.UnclaimedCount() <= 0)
            return false;
        StoryState backup = Story.Copy();
        MessageSave messageBackup = _messages != null ? _messages.Save.Copy() : null;
        int[] colors = GradationColors();
        ulong[] before = CaptureGradationPixels(colors);
        int claimed = Story.ClaimAll();
        if (claimed <= 0)
        {
            Story.Replace(backup);
            return false;
        }
        long each = (long)claimed * StoryState.RewardCount;
        if (each < 0)
            each = 0;
        int lineId = Story.AddClaimMail(each);
        DeliverStoryMails(new List<int> { lineId });
        GrantGradationPixels((ulong)each);
        if (!SaveGame())
        {
            Story.Replace(backup);
            if (_messages != null && messageBackup != null)
                _messages.Save.Replace(messageBackup);
            RestoreGradationPixels(colors, before);
            if (CharactersIDProductionPixel != null)
            {
                for (int i = 1; i < CharactersIDProductionPixel.Length; i++)
                    UpdateSliderPixelProduction(i);
            }
            RefreshPixelListCounts();
            if (ControllerBattle != null)
                ControllerBattle.OnMessagesChanged(true);
            return false;
        }
        if (ControllerBattle != null)
            ControllerBattle.OnMessagesChanged(true);
        return true;
    }

    ulong[] CaptureGradationPixels(int[] colors)
    {
        if (colors == null || colors.Length == 0 || _pixels == null)
            return new ulong[0];
        ulong[] counts = new ulong[colors.Length * colors.Length * colors.Length];
        int index = 0;
        for (int r = 0; r < colors.Length; r++)
        {
            for (int g = 0; g < colors.Length; g++)
            {
                for (int b = 0; b < colors.Length; b++)
                    counts[index++] = _pixels.Get(colors[r], colors[g], colors[b]);
            }
        }
        return counts;
    }

    void RestoreGradationPixels(int[] colors, ulong[] counts)
    {
        if (colors == null || counts == null || _pixels == null)
            return;
        int index = 0;
        for (int r = 0; r < colors.Length; r++)
        {
            for (int g = 0; g < colors.Length; g++)
            {
                for (int b = 0; b < colors.Length; b++)
                {
                    if (index >= counts.Length)
                        return;
                    _pixels.Set(colors[r], colors[g], colors[b], counts[index++]);
                }
            }
        }
    }

    public bool MessageBoardIsOpen()
    {
        return ControllerBattle != null && ControllerBattle.MessageBoardOpen();
    }

    public string ViewingMessageTalkId()
    {
        if (ControllerBattle == null)
            return "";
        return ControllerBattle.ViewingMessageTalkId();
    }

    public bool BondShowsTalk(string talkId)
    {
        return _bond != null && _bond.ShowsTalk(talkId);
    }

    public bool BondHasActive(string talkId)
    {
        return _bond != null && _bond.HasActive(talkId);
    }

    public bool BondShowsThanks(string talkId)
    {
        return _bond != null && _bond.ShowsThanks(talkId);
    }

    public bool BondShowsDecline(string talkId)
    {
        return _bond != null && _bond.ShowsDecline(talkId);
    }

    public bool BondShowsReceived(string talkId)
    {
        return _bond != null && _bond.ShowsReceived(talkId);
    }

    public bool BondShowsFailed(string talkId)
    {
        return _bond != null && _bond.ShowsFailed(talkId);
    }

    public bool BondUnread(string talkId)
    {
        return _bond != null && _bond.Unread(talkId);
    }

    public long BondFreshness(string talkId)
    {
        if (_bond == null)
            return 0;
        return _bond.Freshness(talkId);
    }

    public string BondPreview(string talkId)
    {
        if (_bond == null)
            return "";
        return _bond.Preview(this, talkId);
    }

    public bool BondStockLine(string talkId, out long have, out string line, out bool shortfall)
    {
        have = 0;
        line = "";
        shortfall = false;
        if (_bond == null)
            return false;
        return _bond.ReadStock(this, talkId, out have, out line, out shortfall);
    }

    public List<BondCard> BondCards(string talkId)
    {
        List<BondCard> cards = new List<BondCard>();
        if (_bond != null)
            _bond.FillCards(this, talkId, cards);
        return cards;
    }

    public List<BondFavor> BondFavors(string talkId)
    {
        List<BondFavor> favors = new List<BondFavor>();
        if (_bond != null)
            _bond.FillFavors(this, talkId, favors);
        return favors;
    }

    public void BondAccept(string talkId)
    {
        BondAct(() => _bond.TryAccept(talkId));
    }

    public void BondDecline(string talkId)
    {
        BondAct(() => _bond.TryDecline(talkId));
    }

    public void BondDeliver(string talkId)
    {
        BondAct(() => _bond.TryDeliver(this, talkId));
    }

    public void BondReceive(string talkId)
    {
        BondAct(() => _bond.TryReceive(this, talkId));
    }

    public void BondAsk(string talkId, int index)
    {
        BondAct(() => _bond.TryFavor(this, talkId, index));
    }

    public int BondOrderKind(string talkId)
    {
        if (_bond == null)
            return 0;
        return _bond.OrderKind(talkId);
    }

    public int BondOrderReceived(string talkId)
    {
        if (_bond == null)
            return 1;
        return _bond.OrderReceived(talkId);
    }

    public int BondOrderColorSteps(string talkId)
    {
        if (_bond == null)
            return 0;
        return _bond.OrderColorSteps(talkId);
    }

    public List<BondOrderChoice> BondOrderChoices(string talkId)
    {
        List<BondOrderChoice> choices = new List<BondOrderChoice>();
        if (_bond != null)
            _bond.FillOrderChoices(this, talkId, choices);
        return choices;
    }

    public List<BondOrderChoice> BondOrderCharacterChoices(string talkId)
    {
        List<BondOrderChoice> choices = new List<BondOrderChoice>();
        if (_bond != null)
            _bond.FillOrderCharacters(this, talkId, choices);
        return choices;
    }

    public List<BondOrderChoice> BondOrderColorChoices(string talkId, uint characterId)
    {
        List<BondOrderChoice> choices = new List<BondOrderChoice>();
        if (_bond != null)
            _bond.FillOrderColors(this, talkId, characterId, choices);
        return choices;
    }

    public void BondOrder(string talkId, uint characterId, int index, int difficulty)
    {
        BondAct(() => _bond.TryOrder(this, talkId, characterId, index, difficulty));
    }

    public bool BondSpecialty(int personId, int channel)
    {
        PersonClass person = GetPerson(personId);
        CharacterAttribute[] specialties = person != null ? person.SpecialtyArray() : null;
        return PersonFormulas.RgbSpecialty(specialties, channel);
    }

    public bool BondIsAuthor(int personId, uint characterId)
    {
        if (personId <= 0 || characterId == 0 || CharacterRoster.All == null)
            return false;
        for (int i = 0; i < CharacterRoster.All.Length; i++)
        {
            CharacterDefinition def = CharacterRoster.All[i];
            if (def != null && def.Id == characterId && def.AuthorPersonId == personId)
                return true;
        }
        return false;
    }

    public void BondMarkSeen(string talkId)
    {
        if (_bond == null || _bondBusy || !_bond.MarkSeen(talkId))
            return;
        CommitBond();
    }

    // 生産の仮手伝いはまだ入れない。あとから足すときは、この段階だけを見て、生産の式はいじらない。
    public int BondAffectionLevel(int personId)
    {
        return BondBalance.Level(AffectionOfPerson(personId));
    }

    public int BondPointsOfTalk(string talkId)
    {
        return AffectionOfPerson(BondBalance.PersonId(talkId));
    }

    public int BondAuthorCount(int personId)
    {
        if (personId <= 0 || CharacterRoster.All == null)
            return 0;
        int count = 0;
        for (int i = 0; i < CharacterRoster.All.Length; i++)
        {
            CharacterDefinition def = CharacterRoster.All[i];
            if (def != null && def.AuthorPersonId == personId && def.Id != 0)
                count++;
        }
        return count;
    }

    // 一度所持したキャラだけ。来る依頼も、出す依頼の選択肢も、ここを通る。
    public void BondCollect(int personId, int pool, long needCount, List<uint> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (pool == BondBalance.PoolAuthor)
        {
            CharacterDefinition[] defs = CharacterRoster.All;
            if (defs == null)
                return;
            for (int i = 0; i < defs.Length; i++)
            {
                CharacterDefinition def = defs[i];
                if (def == null || def.AuthorPersonId != personId || def.Id == 0)
                    continue;
                CharacterClass character = GetCharacter(def.Id);
                if (character == null || character.OwnedNumMax <= 0)
                    continue;
                into.Add(def.Id);
            }
            return;
        }
        int stage = pool == BondBalance.PoolTutorial ? 1 : pool == BondBalance.PoolForest ? 2 : 0;
        if (stage == 0)
            return;
        List<uint> found = new List<uint>();
        BattleStageCatalog.CollectEnemyIds(stage, found);
        for (int i = 0; i < found.Count; i++)
        {
            uint id = found[i];
            if (!CharacterRoster.Contains(id))
                continue;
            CharacterClass character = GetCharacter(id);
            if (character == null || character.OwnedNumMax <= 0)
                continue;
            character.EnsureStock();
            if (needCount > 0 && character.Stock.Total < needCount)
                continue;
            into.Add(id);
        }
    }

    public bool BondPixelColors(int personId, List<int> into)
    {
        if (into == null)
            return false;
        into.Clear();
        CharacterDefinition[] defs = CharacterRoster.All;
        if (defs != null && personId > 0)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                CharacterDefinition def = defs[i];
                if (def == null || def.AuthorPersonId != personId || def.Id == 0)
                    continue;
                AddCharacterPixelColors(GetCharacter(def.Id), into);
            }
        }
        AddStagePixelColors(1, into);
        AddStagePixelColors(2, into);
        return into.Count > 0;
    }

    // こちらからカラーを依頼する候補。一度所持したキャラだけ（未所持はネタバレになる）。
    public void BondOrderCharacters(int personId, List<uint> into)
    {
        if (into == null)
            return;
        into.Clear();
        if (personId != PersonIds.Protagonist)
            AddOrderAuthors(PersonIds.Protagonist, into);
        AddOrderAuthors(personId, into);
        AddOrderStage(1, into);
        AddOrderStage(2, into);
    }

    public bool BondRgbChannels(int personId, List<int> into)
    {
        if (into == null)
            return false;
        into.Clear();
        PersonClass person = GetPerson(personId);
        CharacterAttribute[] specialties = person != null ? person.SpecialtyArray() : null;
        for (int channel = 0; channel < 3; channel++)
        {
            if (PersonFormulas.RgbSpecialty(specialties, channel))
                into.Add(channel);
        }
        if (into.Count == 0)
        {
            into.Add(0);
            into.Add(1);
            into.Add(2);
        }
        return true;
    }

    public bool BondRgbRequestChannels(int personId, List<int> into)
    {
        if (into == null)
            return false;
        into.Clear();
        PersonClass person = GetPerson(personId);
        CharacterAttribute[] specialties = person != null ? person.SpecialtyArray() : null;
        for (int channel = 0; channel < 3; channel++)
        {
            if (!PersonFormulas.RgbSpecialty(specialties, channel))
                into.Add(channel);
        }
        if (into.Count == 0)
        {
            into.Add(0);
            into.Add(1);
            into.Add(2);
        }
        return true;
    }

    void AddStagePixelColors(int stage, List<int> into)
    {
        List<uint> found = new List<uint>();
        BattleStageCatalog.CollectEnemyIds(stage, found);
        for (int i = 0; i < found.Count; i++)
        {
            uint id = found[i];
            if (!CharacterRoster.Contains(id))
                continue;
            AddCharacterPixelColors(GetCharacter(id), into);
        }
    }

    void AddOrderAuthors(int personId, List<uint> into)
    {
        if (personId <= 0 || into == null)
            return;
        VisitCharacters(character =>
        {
            if (character.AuthorPersonId != personId || character.ID == 0)
                return;
            if (character.OwnedNumMax <= 0)
                return;
            if (!HasOrderColor(character) || into.Contains(character.ID))
                return;
            into.Add(character.ID);
        });
    }

    void AddOrderStage(int stage, List<uint> into)
    {
        if (into == null)
            return;
        List<uint> found = new List<uint>();
        BattleStageCatalog.CollectEnemyIds(stage, found);
        for (int i = 0; i < found.Count; i++)
        {
            uint id = found[i];
            if (!CharacterRoster.Contains(id) || into.Contains(id))
                continue;
            CharacterClass character = GetCharacter(id);
            if (character == null || character.OwnedNumMax <= 0)
                continue;
            if (!HasOrderColor(character))
                continue;
            into.Add(id);
        }
    }

    static bool HasOrderColor(CharacterClass character)
    {
        if (character == null || character.ListExistsColors == null)
            return false;
        for (int i = 0; i < character.ListExistsColors.Count; i++)
        {
            ExistColor entry = character.ListExistsColors[i];
            if (entry != null && entry.Num > 0)
                return true;
        }
        return false;
    }

    static void AddCharacterPixelColors(CharacterClass character, List<int> into)
    {
        if (character == null || character.ListExistsColors == null || into == null)
            return;
        for (int i = 0; i < character.ListExistsColors.Count; i++)
        {
            ExistColor entry = character.ListExistsColors[i];
            if (entry == null)
                continue;
            int red = CharacterClass.ColorByte(entry.Color.r);
            int green = CharacterClass.ColorByte(entry.Color.g);
            int blue = CharacterClass.ColorByte(entry.Color.b);
            int packed = red | (green << 8) | (blue << 16);
            if (!into.Contains(packed))
                into.Add(packed);
        }
    }

    public string BondCharacterName(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || string.IsNullOrEmpty(character.Name))
            return "キャラ";
        return character.Name;
    }

    public long BondPixels(int r, int g, int b)
    {
        ulong stock = PixelStock(r, g, b);
        if (stock > long.MaxValue)
            return long.MaxValue;
        return (long)stock;
    }

    public ulong BondRgb(int channel)
    {
        if (channel == 1)
            return CurG;
        if (channel == 2)
            return CurB;
        return CurR;
    }

    public ulong BondRgbMax(int channel)
    {
        if (channel == 1)
            return MaxG;
        if (channel == 2)
            return MaxB;
        return MaxR;
    }

    public long BondOwned(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null)
            return 0;
        character.EnsureStock();
        return character.Stock.Total;
    }

    public bool BondCanPay(BondSlot slot)
    {
        return slot != null && MessageCanPay(BondCosts(slot));
    }

    public void BondPay(BondSlot slot)
    {
        if (slot == null)
            return;
        MessagePay(BondCosts(slot));
    }

    public void BondGrant(BondSlot slot)
    {
        if (slot == null)
            return;
        MessageApply(BondGifts(slot));
    }

    // 交流の依頼は、メイン85（チグサとバトル１の100階クリア）から引き始める。
    public bool BondRequestsOpen()
    {
        return GetHighestClearedBattleFloor(3) >= Constants.BATTLE_STAGE_FLOOR_MAX;
    }

    // クエスト発注と、チグサ・モア・ソウガからの依頼は、モアとバトル１の100階クリア後。
    public bool BondOrdersOpen()
    {
        return GetHighestClearedBattleFloor(4) >= Constants.BATTLE_STAGE_FLOOR_MAX;
    }

    public bool BondCanOffer(string talkId)
    {
        if (BondBalance.IsEarlyTalk(talkId))
            return true;
        return BondOrdersOpen();
    }

    // ヒナタとアサギの両方からメッセージクエストが1回以上届いたとき。
    public bool BondOrderTipReady()
    {
        return _bond != null
            && _bond.HasIncomingQuest("hinata")
            && _bond.HasIncomingQuest("asagi");
    }

    public void BondAddAffection(string talkId, int amount)
    {
        if (amount <= 0)
            return;
        int personId = BondBalance.PersonId(talkId);
        if (personId <= 0)
            return;
        AddAffectionPerson(personId, amount);
    }

    void BondAct(Func<bool> act)
    {
        if (_bond == null || _bondBusy || act == null)
            return;
        _bondBusy = true;
        try
        {
            bool done = act();
            bool changed = _bond.CatchUp(this);
            if (done || changed)
                CommitBond();
        }
        finally
        {
            _bondBusy = false;
        }
    }

    void CommitBond()
    {
        UpdateRGBProductionScene();
        ShowCharacterOwnedNum();
        _messageDirtyUi = true;
        if (_saving)
        {
            _messageUnsaved = true;
            return;
        }
        if (!SaveBlocked)
            SaveGame();
        else if (ControllerBattle != null)
            ControllerBattle.OnMessagesChanged(true);
    }

    public void ReleaseHeldBond()
    {
        if (_bond == null || !_bond.ReleaseHeld(this))
            return;
        _messageDirtyUi = true;
        if (_saving)
        {
            _messageUnsaved = true;
            return;
        }
        if (!SaveBlocked)
            SaveGame();
        else if (ControllerBattle != null)
            ControllerBattle.OnMessagesChanged(true);
    }

    void CatchUpBond()
    {
        if (_bond == null || !_bootReady || _bondCatching)
            return;
        _bondCatching = true;
        bool changed = false;
        try
        {
            changed = _bond.CatchUp(this);
        }
        finally
        {
            _bondCatching = false;
        }
        if (!changed)
            return;
        UpdateRGBProductionScene();
        ShowCharacterOwnedNum();
        _messageDirtyUi = true;
        if (_saving)
        {
            _messageUnsaved = true;
            return;
        }
        if (!SaveBlocked)
            SaveGame();
        else if (ControllerBattle != null)
            ControllerBattle.OnMessagesChanged(true);
    }

    public bool BondTimer(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        if (_bond == null)
            return false;
        return _bond.ReadTimer(talkId, out leftMs, out totalMs);
    }

    public bool BondAnswer(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        if (_bond == null)
            return false;
        return _bond.ReadAnswer(talkId, out leftMs, out totalMs);
    }

    public bool BondDeadline(string talkId, out long leftMs, out long totalMs)
    {
        leftMs = 0;
        totalMs = 0;
        if (_bond == null)
            return false;
        return _bond.ReadDeadline(talkId, out leftMs, out totalMs);
    }

    public bool BondOutgoing(string talkId)
    {
        return _bond != null && _bond.IsOutgoing(talkId);
    }

    void RefreshBondClock()
    {
        if (_bond == null || ControllerBattle == null || !_bond.HasDeadline())
            return;
        long second = HospitalState.NowUnixMs() / 1000L;
        if (second == _bondShownMinute)
            return;
        _bondShownMinute = second;
        ControllerBattle.TickOpenMessage();
    }

    MessageCost[] BondCosts(BondSlot slot)
    {
        if (slot.Kind == BondBalance.KindPixel)
            return new MessageCost[] { new MessageCost(MessagePayKind.Pixel, slot.R, slot.G, slot.B, slot.Count, 0) };
        if (slot.Kind == BondBalance.KindRgb)
            return new MessageCost[] { new MessageCost(MessagePayKind.Rgb, slot.R, slot.G, slot.B, 0, 0) };
        if (slot.Kind == BondBalance.KindCharacter)
            return new MessageCost[] { new MessageCost(MessagePayKind.Owned, 0, 0, 0, slot.Count, slot.CharacterId) };
        return new MessageCost[0];
    }

    MessageGift[] BondGifts(BondSlot slot)
    {
        if (slot.Kind == BondBalance.KindPixel)
            return new MessageGift[] { new MessageGift(MessageGiftKind.Pixel, slot.R, slot.G, slot.B, slot.Count, 0, "", default(QuestRewardKind), 0, 0) };
        if (slot.Kind == BondBalance.KindRgb)
            return new MessageGift[] { new MessageGift(MessageGiftKind.Rgb, slot.R, slot.G, slot.B, 0, 0, "", default(QuestRewardKind), 0, 0) };
        if (slot.Kind == BondBalance.KindCharacter)
            return new MessageGift[] { new MessageGift(MessageGiftKind.Owned, 0, 0, 0, slot.Count, slot.CharacterId, "", default(QuestRewardKind), 0, 0) };
        return new MessageGift[0];
    }

    public void RefreshMessages()
    {
        if (_messages == null || _messageRefreshing)
            return;
        bool added = false;
        _messageRefreshing = true;
        try
        {
            bool granted = GrantEarnedSpecialties();
            added = _messages.CatchUp();
            if (added || granted)
            {
                _messageUnsaved = true;
                _messageDirtyUi = true;
            }
            CatchUpBond();
            if (granted)
                RefreshCatalogIfOpen();
        }
        finally
        {
            _messageRefreshing = false;
        }
        if (!_saving && ControllerBattle != null)
            ControllerBattle.OnMessagesChanged(added);
    }

    public void SaveMessagesIfNeeded()
    {
        if (_messageUnsaved && !SaveBlocked && !_saving)
            SaveGame();
    }

    public void NoteMessageRead()
    {
        _messageUnsaved = true;
        SaveMessagesIfNeeded();
    }

    public void RefreshMessageButton()
    {
        if (ControllerBattle != null)
            ControllerBattle.RefreshMessageButton();
    }

    public void RefreshAfterMessage()
    {
        ApplyStoredImportCap();
        ApplyStillBonuses();
        ApplyFusionButtonLock();
        ApplyMainFeatureLocks();
        RefreshUnlockedProductionSlots();
        UpdateRGBProductionScene();
        RefreshProductionFigures();
        ShowCharacterOwnedNum();
        RefreshMessageButton();
    }

    public int AffectionOfPerson(int personId)
    {
        PersonClass person = PersonAt(personId);
        if (person == null || person.Affection < 0)
            return 0;
        return person.Affection;
    }

    public void AddAffectionPerson(int personId, int amount)
    {
        if (amount == 0)
            return;
        PersonClass person = PersonAt(personId);
        if (person == null)
            return;
        long next = (long)person.Affection + amount;
        if (next < 0)
            next = 0;
        if (next > int.MaxValue)
            next = int.MaxValue;
        person.Affection = (int)next;
    }

    public int AuthoredMaxLevel(int personId)
    {
        if (personId <= 0)
            return 0;
        int max = 0;
        VisitCharacters(character =>
        {
            if (character.AuthorPersonId != personId)
                return;
            int level = character.Level > int.MaxValue ? int.MaxValue : (int)character.Level;
            if (level > max)
                max = level;
        });
        return max;
    }

    public int AuthoredCompanionCount(int personId)
    {
        if (personId <= 0)
            return 0;
        int count = 0;
        VisitCharacters(character =>
        {
            if (character.AuthorPersonId == personId && character.OwnedNumMax > 0)
                count++;
        });
        return count;
    }

    public int CharacterLevelOf(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null)
            return 0;
        if (character.Level > int.MaxValue)
            return int.MaxValue;
        return (int)character.Level;
    }

    // R・G・Bミニスライムが全員レベル15、チュートリアル250階、スライムの森60階のいずれか。
    public bool GuideChatReady()
    {
        if (CharacterLevelOf(1) >= 15 && CharacterLevelOf(2) >= 15 && CharacterLevelOf(3) >= 15)
            return true;
        if (GetHighestClearedBattleFloor(1) >= 250)
            return true;
        return GetHighestClearedBattleFloor(2) >= 60;
    }

    // キャラ累計400体、または R・G・B のどれかが累計50万。
    public bool ProductionPaceReady()
    {
        if (Quests.CharacterCompletions >= 400)
            return true;
        const ulong rgb = 500000;
        return Quests.TotalR >= rgb || Quests.TotalG >= rgb || Quests.TotalB >= rgb;
    }

    public int CharacterAuthor(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        return character != null ? character.AuthorPersonId : 0;
    }

    public bool MessageCanPay(MessageCost[] costs)
    {
        long needR = 0;
        long needG = 0;
        long needB = 0;
        if (costs == null)
            return true;
        for (int i = 0; i < costs.Length; i++)
        {
            MessageCost cost = costs[i];
            if (cost == null)
                continue;
            if (cost.Kind == MessagePayKind.Rgb)
            {
                needR += cost.R > 0 ? cost.R : 0;
                needG += cost.G > 0 ? cost.G : 0;
                needB += cost.B > 0 ? cost.B : 0;
            }
            else if (cost.Kind == MessagePayKind.Pixel)
            {
                if (PixelStock((int)cost.R, (int)cost.G, (int)cost.B) < (ulong)(cost.Count > 0 ? cost.Count : 0))
                    return false;
            }
            else if (cost.Kind == MessagePayKind.Owned)
            {
                CharacterClass character = GetCharacter(cost.CharacterId);
                if (character == null)
                    return false;
                character.EnsureStock();
                if (character.Stock.Total < cost.Count)
                    return false;
            }
        }
        if (needR > 0 && CurR < (ulong)needR)
            return false;
        if (needG > 0 && CurG < (ulong)needG)
            return false;
        if (needB > 0 && CurB < (ulong)needB)
            return false;
        return true;
    }

    public void MessagePay(MessageCost[] costs)
    {
        if (costs == null)
            return;
        long needR = 0;
        long needG = 0;
        long needB = 0;
        for (int i = 0; i < costs.Length; i++)
        {
            MessageCost cost = costs[i];
            if (cost == null || cost.Kind != MessagePayKind.Rgb)
                continue;
            if (cost.R > 0)
                needR += cost.R;
            if (cost.G > 0)
                needG += cost.G;
            if (cost.B > 0)
                needB += cost.B;
        }
        SpendRgb(ref CurR, needR);
        SpendRgb(ref CurG, needG);
        SpendRgb(ref CurB, needB);
        int cap = BattleBalance != null ? BattleBalance.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        for (int i = 0; i < costs.Length; i++)
        {
            MessageCost cost = costs[i];
            if (cost == null)
                continue;
            if (cost.Kind == MessagePayKind.Pixel)
                SpendPixel((int)cost.R, (int)cost.G, (int)cost.B, cost.Count);
            else if (cost.Kind == MessagePayKind.Owned)
            {
                CharacterClass character = GetCharacter(cost.CharacterId);
                int amount = cost.Count > int.MaxValue ? int.MaxValue : (int)cost.Count;
                if (character == null || !character.ConsumeOwned(amount, true, cap))
                    throw new System.InvalidOperationException("所持を減らせませんでした");
                if (ControllerBattle != null)
                    ControllerBattle.ApplyAllyFusion(character);
            }
        }
    }

    public void MessageApply(MessageGift[] gifts)
    {
        if (gifts == null)
            return;
        int cap = BattleBalance != null ? BattleBalance.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        for (int i = 0; i < gifts.Length; i++)
            ApplyOneGift(gifts[i], cap);
    }

    public string MessageGiftWarning(MessageGift[] gifts)
    {
        if (gifts == null || gifts.Length == 0)
            return "";
        bool rgb = false;
        bool slots = false;
        bool importCap = false;
        bool owned = false;
        for (int i = 0; i < gifts.Length; i++)
        {
            MessageGift gift = gifts[i];
            if (gift == null)
                continue;
            if (gift.Kind == MessageGiftKind.Rgb)
                rgb |= RgbChannelClips(CurR, MaxR, (ulong)(gift.R > 0 ? gift.R : 0))
                    || RgbChannelClips(CurG, MaxG, (ulong)(gift.G > 0 ? gift.G : 0))
                    || RgbChannelClips(CurB, MaxB, (ulong)(gift.B > 0 ? gift.B : 0));
            else if (gift.Kind == MessageGiftKind.Owned)
                owned |= OwnedClips(gift.CharacterId, gift.Count);
            else if (gift.Kind == MessageGiftKind.QuestReward)
            {
                if (gift.Reward == QuestRewardKind.RgbAll)
                    rgb |= RgbRewardClips(gift.RewardAmount);
                if (gift.Reward == QuestRewardKind.ChooseSlots || gift.Reward == QuestRewardKind.TapChooseSlot)
                    slots |= SlotClips(gift.Choice, gift.RewardAmount);
                if (gift.Reward == QuestRewardKind.BothSlots)
                    slots |= SlotClips(0, gift.RewardAmount);
                if (gift.Reward == QuestRewardKind.CharacterBundle)
                    slots |= SlotClips(0, 1);
                if (gift.Reward == QuestRewardKind.FusionAndPixelSlot)
                    slots |= SlotClips(1, 1);
                if (gift.Reward == QuestRewardKind.ImportCap)
                {
                    long add = gift.RewardAmount > 0 ? gift.RewardAmount : 1;
                    long halves = (long)Quests.ImportCap * 2 + Quests.ImportCapHalf + add * 2;
                    importCap |= halves > (long)ImportSizeRules.MaxCount * 2;
                }
                if (gift.Reward == QuestRewardKind.CharacterBundle)
                    importCap |= Quests.ImportCap >= ImportSizeRules.MaxCount;
            }
        }
        string text = "";
        if (rgb || owned)
            text = "上限を超える分は破棄されます";
        if (slots)
            text = JoinWarning(text, "生産枠は255までです");
        if (importCap)
            text = JoinWarning(text, "読み込み上限は500までです");
        return text;
    }

    public string MessageGiftDetail(MessageGift[] gifts)
    {
        if (gifts == null || gifts.Length == 0)
            return "";
        string text = "";
        for (int i = 0; i < gifts.Length; i++)
        {
            string line = GiftLine(gifts[i]);
            if (line.Length == 0)
                continue;
            if (text.Length > 0)
                text += "\n";
            text += line;
        }
        return text;
    }

    public string MessageCostDetail(MessageCost[] costs, bool settled)
    {
        if (costs == null || costs.Length == 0)
            return "";
        string text = "";
        for (int i = 0; i < costs.Length; i++)
        {
            string line = CostLine(costs[i], settled);
            if (line.Length == 0)
                continue;
            if (text.Length > 0)
                text += "\n";
            text += line;
        }
        return text;
    }

    public MessageMoment CaptureMessageMoment(MessageGift[] gifts, MessageCost[] costs)
    {
        MessageMoment moment = new MessageMoment();
        moment.R = CurR;
        moment.G = CurG;
        moment.B = CurB;
        moment.TapR = IncreaseValueR;
        moment.TapG = IncreaseValueG;
        moment.TapB = IncreaseValueB;
        moment.TapBoostPermille = RgbTapBoostPermille < 1000 ? 1000 : RgbTapBoostPermille;
        moment.PixelSlots = Slots.PixelSlots;
        moment.CharacterSlots = Slots.CharacterSlots;
        moment.ImportCap = Quests.ImportCap;
        moment.ImportCapHalf = Quests.ImportCapHalf;
        moment.FusionUnlocked = Quests.FusionUnlocked;
        moment.FusionEfficiency = Quests.FusionEfficiency;
        moment.Affection = new int[People != null ? People.Length : 0];
        if (People != null)
        {
            for (int i = 0; i < People.Length; i++)
                moment.Affection[i] = People[i] != null ? People[i].Affection : 0;
        }
        List<MessageStockSnap> stocks = new List<MessageStockSnap>();
        VisitCharacters(character =>
        {
            character.EnsureStock();
            MessageStockSnap snap = new MessageStockSnap();
            snap.Id = character.ID;
            snap.Stock = character.Stock;
            snap.OwnedMax = character.OwnedNumMax;
            stocks.Add(snap);
        });
        moment.Stocks = stocks.ToArray();
        moment.Pixels = CapturePixels(gifts, costs);
        moment.Items = CaptureItems(gifts);
        moment.Messages = _messages != null ? _messages.Save.Copy() : new MessageSave();
        return moment;
    }

    public void RestoreMessageMoment(MessageMoment moment)
    {
        if (moment == null)
            return;
        CurR = moment.R;
        CurG = moment.G;
        CurB = moment.B;
        IncreaseValueR = moment.TapR;
        IncreaseValueG = moment.TapG;
        IncreaseValueB = moment.TapB;
        RgbTapBoostPermille = moment.TapBoostPermille < 1000 ? 1000 : moment.TapBoostPermille;
        SyncRgbBaseUpgradeCosts();
        Slots.PixelSlots = moment.PixelSlots;
        Slots.CharacterSlots = moment.CharacterSlots;
        Quests.ImportCap = moment.ImportCap;
        Quests.ImportCapHalf = moment.ImportCapHalf == 1 ? 1 : 0;
        Quests.FusionUnlocked = moment.FusionUnlocked;
        Quests.FusionEfficiency = moment.FusionEfficiency;
        if (People != null && moment.Affection != null)
        {
            int count = People.Length < moment.Affection.Length ? People.Length : moment.Affection.Length;
            for (int i = 0; i < count; i++)
            {
                if (People[i] != null)
                    People[i].Affection = moment.Affection[i];
            }
        }
        if (moment.Stocks != null)
        {
            for (int i = 0; i < moment.Stocks.Length; i++)
            {
                CharacterClass character = GetCharacter(moment.Stocks[i].Id);
                if (character != null)
                    character.RestoreStock(moment.Stocks[i].Stock, moment.Stocks[i].OwnedMax);
            }
        }
        if (moment.Pixels != null && _pixels != null)
        {
            for (int i = 0; i < moment.Pixels.Length; i++)
            {
                MessagePixelSnap pixel = moment.Pixels[i];
                if (pixel.R < 0 || pixel.G < 0 || pixel.B < 0 || pixel.R > 255 || pixel.G > 255 || pixel.B > 255)
                    continue;
                _pixels.Set(pixel.R, pixel.G, pixel.B, pixel.Count);
            }
        }
        if (moment.Items != null && ItemCounts != null)
        {
            for (int i = 0; i < moment.Items.Length; i++)
                ItemCounts[moment.Items[i].Id] = moment.Items[i].Count;
        }
        if (_messages != null && moment.Messages != null)
            _messages.Save.Replace(moment.Messages);
        RefreshAfterMessage();
    }

    void VisitCharacters(System.Action<CharacterClass> visit)
    {
        if (visit == null || CharactersAll == null)
            return;
        for (int i = 1; i < CharactersAll.Length; i++)
        {
            CharacterClass character = CharactersAll[i];
            if (character != null && character.ID != 0)
                visit(character);
        }
    }

    void ApplyOneGift(MessageGift gift, int ownedCap)
    {
        if (gift == null)
            return;
        if (gift.Kind == MessageGiftKind.Rgb)
        {
            GainRgb(ref CurR, MaxR, (ulong)(gift.R > 0 ? gift.R : 0), 0);
            GainRgb(ref CurG, MaxG, (ulong)(gift.G > 0 ? gift.G : 0), 1);
            GainRgb(ref CurB, MaxB, (ulong)(gift.B > 0 ? gift.B : 0), 2);
            return;
        }
        if (gift.Kind == MessageGiftKind.Pixel)
        {
            AddBattlePixels((int)gift.R, (int)gift.G, (int)gift.B, gift.Count);
            return;
        }
        if (gift.Kind == MessageGiftKind.Owned)
        {
            CharacterClass character = GetCharacter(gift.CharacterId);
            if (character == null || gift.Count <= 0)
                return;
            int amount = gift.Count > int.MaxValue ? int.MaxValue : (int)gift.Count;
            character.GainOwned(amount, ownedCap);
            if (ControllerBattle != null)
                ControllerBattle.ApplyAllyFusion(character);
            return;
        }
        if (gift.Kind == MessageGiftKind.Affection)
        {
            MessageFace face = MessageRoster.Find(gift.FaceId);
            int amount = gift.Count > int.MaxValue ? int.MaxValue : (int)gift.Count;
            if (face != null)
                AddAffectionPerson(face.PersonId, amount);
            return;
        }
        if (gift.Kind == MessageGiftKind.Item)
        {
            int amount = gift.Count > int.MaxValue ? int.MaxValue : (int)(gift.Count > 0 ? gift.Count : 0);
            AddBattleItem(gift.Choice, amount);
            return;
        }
        if (gift.Kind == MessageGiftKind.AllPixel)
        {
            GrantGradationPixels(HoldAmount(gift.Count));
            return;
        }
        if (gift.Kind != MessageGiftKind.QuestReward)
            return;
        long rewardAmount = gift.RewardAmount;
        int whole = rewardAmount > int.MaxValue ? int.MaxValue : (int)rewardAmount;
        if (whole < 1 && gift.Reward != QuestRewardKind.RgbAll && gift.Reward != QuestRewardKind.GrantPalette && gift.Reward != QuestRewardKind.TapAndPalette)
            whole = 1;
        if (gift.Reward == QuestRewardKind.ChooseSlots || gift.Reward == QuestRewardKind.TapChooseSlot)
        {
            AddProductionSlots(whole, gift.Choice != 2, gift.Choice != 1);
            if (gift.Reward == QuestRewardKind.TapChooseSlot)
                BoostButtonTapAmounts();
        }
        else if (gift.Reward == QuestRewardKind.TapAndPalette)
        {
            BoostButtonTapAmounts();
            GrantProduciblePixels(rewardAmount > 0 ? (ulong)rewardAmount : 0);
        }
        else if (gift.Reward == QuestRewardKind.ImportCap)
            RaiseImportCap(whole > 0 ? whole : 1);
        else if (gift.Reward == QuestRewardKind.RgbAll)
        {
            ulong add = rewardAmount > 0 ? (ulong)rewardAmount : 0;
            GainRgb(ref CurR, MaxR, add, 0);
            GainRgb(ref CurG, MaxG, add, 1);
            GainRgb(ref CurB, MaxB, add, 2);
        }
        else if (gift.Reward == QuestRewardKind.CharacterBundle)
        {
            RaiseImportCapHalves(1);
            AddProductionSlots(1, true, true);
        }
        else if (gift.Reward == QuestRewardKind.FusionUnlock)
        {
            Quests.FusionUnlocked = true;
            ApplyFusionButtonLock();
        }
        else if (gift.Reward == QuestRewardKind.FusionEfficiency)
            RaiseFusionEfficiency(whole > 0 ? whole : 1);
        else if (gift.Reward == QuestRewardKind.FusionAndPixelSlot)
        {
            RaiseFusionEfficiency(whole > 0 ? whole : 1);
            AddProductionSlots(1, true, false);
        }
        else if (gift.Reward == QuestRewardKind.GrantPalette)
            GrantProduciblePixels(rewardAmount > 0 ? (ulong)rewardAmount : 0);
        else if (gift.Reward == QuestRewardKind.BothSlots)
            AddProductionSlots(whole > 0 ? whole : 1, true, true);
        else if (gift.Reward == QuestRewardKind.LevelCap)
            RaiseCharacterLevelCap(whole);
    }

    MessagePixelSnap[] CapturePixels(MessageGift[] gifts, MessageCost[] costs)
    {
        List<MessagePixelSnap> pixels = new List<MessagePixelSnap>();
        if (costs != null)
        {
            for (int i = 0; i < costs.Length; i++)
            {
                if (costs[i] != null && costs[i].Kind == MessagePayKind.Pixel)
                    RememberPixel(pixels, (int)costs[i].R, (int)costs[i].G, (int)costs[i].B);
            }
        }
        bool palette = false;
        if (gifts != null)
        {
            for (int i = 0; i < gifts.Length; i++)
            {
                if (gifts[i] == null)
                    continue;
                if (gifts[i].Kind == MessageGiftKind.Pixel)
                    RememberPixel(pixels, (int)gifts[i].R, (int)gifts[i].G, (int)gifts[i].B);
                if (gifts[i].Kind == MessageGiftKind.QuestReward
                    && (gifts[i].Reward == QuestRewardKind.GrantPalette || gifts[i].Reward == QuestRewardKind.TapAndPalette))
                    palette = true;
                if (gifts[i].Kind == MessageGiftKind.AllPixel)
                    palette = true;
            }
        }
        if (palette)
        {
            int[] colors = GradationColors();
            for (int r = 0; r < colors.Length; r++)
            {
                for (int g = 0; g < colors.Length; g++)
                {
                    for (int b = 0; b < colors.Length; b++)
                        RememberPixel(pixels, colors[r], colors[g], colors[b]);
                }
            }
            for (int r = 0; r < ProducibleChannels.Length; r++)
            {
                for (int g = 0; g < ProducibleChannels.Length; g++)
                {
                    for (int b = 0; b < ProducibleChannels.Length; b++)
                        RememberPixel(pixels, ProducibleChannels[r], ProducibleChannels[g], ProducibleChannels[b]);
                }
            }
        }
        return pixels.ToArray();
    }

    MessageItemSnap[] CaptureItems(MessageGift[] gifts)
    {
        List<MessageItemSnap> items = new List<MessageItemSnap>();
        if (gifts == null)
            return items.ToArray();
        for (int i = 0; i < gifts.Length; i++)
        {
            if (gifts[i] == null || gifts[i].Kind != MessageGiftKind.Item)
                continue;
            int itemId = gifts[i].Choice;
            bool seen = false;
            for (int n = 0; n < items.Count; n++)
            {
                if (items[n].Id == itemId)
                {
                    seen = true;
                    break;
                }
            }
            if (seen)
                continue;
            MessageItemSnap snap = new MessageItemSnap();
            snap.Id = itemId;
            snap.Count = GetItemCount(itemId);
            items.Add(snap);
        }
        return items.ToArray();
    }

    void RememberPixel(List<MessagePixelSnap> pixels, int r, int g, int b)
    {
        if (_pixels == null || r < 0 || g < 0 || b < 0 || r > 255 || g > 255 || b > 255)
            return;
        for (int i = 0; i < pixels.Count; i++)
        {
            if (pixels[i].R == r && pixels[i].G == g && pixels[i].B == b)
                return;
        }
        MessagePixelSnap snap = new MessagePixelSnap();
        snap.R = r;
        snap.G = g;
        snap.B = b;
        snap.Count = _pixels.Get(r, g, b);
        pixels.Add(snap);
    }

    static void SpendRgb(ref ulong current, long amount)
    {
        if (amount <= 0)
            return;
        ulong spend = (ulong)amount;
        if (current < spend)
            throw new System.InvalidOperationException("RGBが足りません");
        current -= spend;
    }

    void SpendPixel(int r, int g, int b, long count)
    {
        if (count <= 0 || _pixels == null)
            return;
        if (r < 0 || g < 0 || b < 0 || r > 255 || g > 255 || b > 255)
            throw new System.InvalidOperationException("ピクセルの色がありません");
        if (!_pixels.TrySpend(r, g, b, (ulong)count))
            throw new System.InvalidOperationException("ピクセルが足りません");
    }

    bool OwnedClips(uint characterId, long count)
    {
        if (count <= 0)
            return false;
        CharacterClass character = GetCharacter(characterId);
        if (character == null)
            return false;
        character.EnsureStock();
        int cap = BattleBalance != null ? BattleBalance.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        return character.Stock.Total + count > cap;
    }

    bool SlotClips(int choice, long amount)
    {
        int add = amount > int.MaxValue ? int.MaxValue : (int)amount;
        if (add < 1)
            add = 1;
        bool pixel = choice != 2;
        bool character = choice != 1;
        if (pixel && Slots.PixelSlots + add > Constants.PRODUCTION_SLOT_MAX)
            return true;
        if (character && Slots.CharacterSlots + add > Constants.PRODUCTION_SLOT_MAX)
            return true;
        return false;
    }

    static string JoinWarning(string text, string next)
    {
        if (string.IsNullOrEmpty(next))
            return text;
        if (string.IsNullOrEmpty(text))
            return next;
        return text + "\n" + next;
    }

    string GiftLine(MessageGift gift)
    {
        if (gift == null)
            return "";
        if (gift.Kind == MessageGiftKind.Rgb)
            return "R " + gift.R.ToString() + "  G " + gift.G.ToString() + "  B " + gift.B.ToString();
        if (gift.Kind == MessageGiftKind.Pixel)
            return "ピクセル (" + gift.R.ToString() + "," + gift.G.ToString() + "," + gift.B.ToString() + ") x" + gift.Count.ToString();
        if (gift.Kind == MessageGiftKind.Owned)
            return CharacterLabel(gift.CharacterId) + " x" + gift.Count.ToString();
        if (gift.Kind == MessageGiftKind.Affection)
            return "好感度 +" + gift.Count.ToString();
        if (gift.Kind == MessageGiftKind.Item)
            return ItemIds.DisplayName(gift.Choice) + " x" + gift.Count.ToString();
        if (gift.Kind == MessageGiftKind.AllPixel)
            return "全ピクセル × " + gift.Count.ToString();
        if (gift.Kind == MessageGiftKind.QuestReward && gift.Reward == QuestRewardKind.GrantPalette)
            return "全ピクセル × " + gift.RewardAmount.ToString();
        if (gift.Kind == MessageGiftKind.QuestReward)
            return gift.Reward.ToString() + " +" + gift.RewardAmount.ToString();
        return "";
    }

    string CostLine(MessageCost cost, bool settled)
    {
        if (cost == null)
            return "";
        if (cost.Kind == MessagePayKind.Rgb)
            return "渡す R " + CurR.ToString() + "/" + cost.R.ToString() + "  G " + CurG.ToString() + "/" + cost.G.ToString() + "  B " + CurB.ToString() + "/" + cost.B.ToString();
        if (cost.Kind == MessagePayKind.Pixel)
        {
            long need = cost.Count > 0 ? cost.Count : 0;
            long have = settled ? need : (long)PixelStock((int)cost.R, (int)cost.G, (int)cost.B);
            return have.ToString() + " / " + need.ToString();
        }
        if (cost.Kind == MessagePayKind.Owned)
        {
            CharacterClass character = GetCharacter(cost.CharacterId);
            long have = 0;
            if (character != null)
            {
                character.EnsureStock();
                have = character.Stock.Total;
            }
            return "渡す " + CharacterLabel(cost.CharacterId) + " " + have.ToString() + "/" + cost.Count.ToString();
        }
        return "";
    }

    string CharacterLabel(uint characterId)
    {
        CharacterClass character = GetCharacter(characterId);
        if (character == null || string.IsNullOrEmpty(character.Name))
            return "キャラ" + characterId.ToString();
        return character.Name;
    }
}

public class RgbBarTap : MonoBehaviour, IPointerDownHandler
{
    public ControllerProduction Production;
    public Button Source;

    public void Bind(Button button)
    {
        if (button == null)
            return;
        button.onClick.RemoveListener(Press);
        button.onClick.AddListener(Press);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Production != null)
            Production.PlayButtonPressGlow(Source);
    }

    public void Press()
    {
        if (Source == null || !Source.isActiveAndEnabled || !Source.interactable)
            return;
        Source.onClick.Invoke();
    }
}

// スクロール一覧用。ドラッグ中は ScrollRect に任せ、クリックだけ SpeedUp。
public class CharacterSpeedScrollTap : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    public ControllerProduction Production;
    public Button Source;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Production != null)
            Production.PlayButtonPressGlow(Source);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.dragging)
            return;
        if (Source == null || !Source.isActiveAndEnabled || !Source.interactable)
            return;
        Source.onClick.Invoke();
    }
}

// 押し続けると、2秒後から1秒ごとに押したことになる。短いタップは今までどおり離したとき。
// RGBの＋、ピクセル生成とキャラ生成の SpeedUp で使う。
public class RgbHoldRepeat : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Button Target;
    const float HoldDelay = 2f;
    const float RepeatInterval = 1f;

    bool _held;
    bool _repeating;
    float _elapsed;
    int _fired;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
            return;
        _held = true;
        _repeating = false;
        _elapsed = 0f;
        _fired = 0;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_fired > 0 && eventData != null)
            eventData.eligibleForClick = false;
        StopHold();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
        {
            Transform current = eventData.pointerCurrentRaycast.gameObject.transform;
            if (current == transform || current.IsChildOf(transform))
                return;
        }
        StopHold();
    }

    void OnDisable()
    {
        StopHold();
    }

    void StopHold()
    {
        _held = false;
        _repeating = false;
        _elapsed = 0f;
    }

    void Update()
    {
        if (!_held)
            return;
        if (Target == null || !Target.isActiveAndEnabled || !Target.interactable)
        {
            StopHold();
            return;
        }

        _elapsed += Time.deltaTime;
        if (!_repeating)
        {
            if (_elapsed < HoldDelay)
                return;
            _elapsed -= HoldDelay;
            _repeating = true;
            Fire();
        }
        while (_repeating && _elapsed >= RepeatInterval)
        {
            _elapsed -= RepeatInterval;
            Fire();
        }
    }

    void Fire()
    {
        if (Target == null || !Target.isActiveAndEnabled || !Target.interactable)
            return;
        _fired++;
        Target.onClick.Invoke();
    }
}

public class ShownProductionWorker : MonoBehaviour
{
    public static readonly List<ShownProductionWorker> Active = new List<ShownProductionWorker>();

    public uint PersonId;
    public uint CharacterId;
    public Sprite OwnedSprite;

    void OnEnable()
    {
        if (!Active.Contains(this))
            Active.Add(this);
    }

    void OnDisable()
    {
        Active.Remove(this);
    }
}

public class RgbButtonPressGlow : MonoBehaviour, IPointerDownHandler
{
    public ControllerProduction Production;
    public int Channel = -1;
    public bool UseTint;
    public Color Tint;
    public bool StyleReady;
    public bool StyledInteractable;
    public bool StyledUpgrade;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Production != null)
            Production.PlayButtonPressGlow(GetComponent<Button>());
    }
}

public class GaugeTextGlow : BaseMeshEffect
{
    public Color Glow = new Color(1f, 1f, 1f, 0.9f);
    public float Spread = 1.8f;

    readonly List<UIVertex> verts = new List<UIVertex>();

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive())
            return;
        verts.Clear();
        vh.GetUIVertexStream(verts);
        int count = verts.Count;
        if (count == 0)
            return;

        vh.Clear();
        AddRing(vh, count, Spread, 0.32f);
        AddRing(vh, count, Spread * 0.45f, 0.62f);
        int origin = vh.currentVertCount;
        for (int i = 0; i < count; i++)
            vh.AddVert(verts[i]);
        for (int i = 0; i < count; i += 3)
            vh.AddTriangle(origin + i, origin + i + 1, origin + i + 2);
    }

    void AddRing(VertexHelper vh, int count, float radius, float alphaScale)
    {
        const int steps = 8;
        Color32 color = Glow;
        color.a = (byte)Mathf.Clamp(Mathf.RoundToInt(Glow.a * alphaScale * 255f), 0, 255);
        for (int step = 0; step < steps; step++)
        {
            float angle = step * Mathf.PI * 2f / steps;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            int start = vh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                UIVertex vert = verts[i];
                vert.position += offset;
                vert.color = color;
                vh.AddVert(vert);
            }
            for (int i = 0; i < count; i += 3)
                vh.AddTriangle(start + i, start + i + 1, start + i + 2);
        }
    }
}

public struct ExpOrbForecast
{
    public bool Ok;
    public int ItemId;
    public int Count;
    public long Gain;
    public string Name;
    public long LevelBefore;
    public long LevelAfter;
    public int Levels;
    public long ExpBefore;
    public long ExpMaxBefore;
    public long ExpAfter;
    public long ExpMaxAfter;
    public long HpBefore;
    public long HpAfter;
    public long AtkBefore;
    public long AtkAfter;
    public long DefBefore;
    public long DefAfter;
    public long SpdBefore;
    public long SpdAfter;

    public bool Unchanged
    {
        get { return LevelAfter == LevelBefore && ExpAfter == ExpBefore; }
    }
}