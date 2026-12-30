using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// バトル画面。戦闘の勝敗は BattleFloorFight が決め、ここは表示と進行だけを持つ。
public class ControllerBattleClass : MonoBehaviour
{
    ControllerProduction _production;
    BattleBalanceConfig _config;
    Font _font;
    GameObject _root;
    Sprite _fieldSprite;
    Image.Type _fieldType;
    bool _fieldStored;
    int _shownStageIndex;
    string _shownSharedBackground;
    bool _stageWiping;
    float _stageWipeTime;
    Image _stageWipeImage;
    Image _stageDimImage;
    Material _stageWipeMaterial;
    Sprite _stageWipeSprite;
    const float StageWipeSeconds = 0.55f;
    Text _header;
    RawImage _repeatMark;
    RectTransform _challengeHud;
    Image _nodmgIcon;
    Text _nodmgText;
    Image _timeTrack;
    Image _timeFill;
    Text _timeText;
    bool _rushOk;
    float _rushNormal;
    Image _rushTrack;
    Image _rushFill;
    Text _rushTimeText;
    bool _nodmgArmed;
    bool _nodmgFailed;
    bool _timingBoss;
    bool _timingMid;
    bool _timedThisFloor;
    float _bossNormal;
    float _midNormal;
    Image _headerFill;
    Image _headerRecord;
    float _headerRate;
    float _headerRecordRate;
    Text _resource;
    Text _logText;
    RectTransform _logClip;
    bool _showFrontStatus;
    RectTransform _frontHost;
    GameObject _frontBody;
    RectTransform _frontPlate;
    Vector2 _frontPlatePos;
    Vector2 _frontPlateSize;
    bool _frontPlateSaved;
    // マス下の経験値バーは24pxはみ出す。ログ上端はそこからさらに下。カード上端はその8px下。
    const float FrontHostHeight = 100f;
    const float FrontRaise = 14f;
    Text _frontEmpty;
    Text _frontToggleLabel;
    readonly FrontSlot[] _frontSlots = new FrontSlot[3];
    readonly List<BattleUnit> _frontUnits = new List<BattleUnit>();
    Button _fastButton;
    CanvasGroup _speedHintGroup;
    bool _speedHintOn;
    Text _speedRemain;
    Text _rushLabel;
    Text _expBoostLabel;
    int _speedRemainShown = -1;
    int _expBoostShown = -1;
    bool _speed8Using;
    Button _withdrawButton;
    QuestBoard _questBoard;
        SettingsBoard _settings;
        MessageBoard _messages;
        ItemBoard _items;
        StoryBoard _storyBoard;
        GameObject _messageButton;
        GameObject _charmIcon;
        GameObject _messageBadge;
        Text _messageBadgeText;
        int _messageBadgeCount;
        bool _messageNotifyArmed;
        float _messageShakeLeft;
        const float MessageShakeSeconds = 0.8f;
        const float MessageShakeDegrees = 15f;
        GameObject _storyBadge;
    Transform _questOverlay;
    GameObject _questBanner;
    Image _questBannerFill;
    RectTransform _questBannerClip;
    Text _questBannerText;
    string _questBannerTitle = "";
    bool _questBannerScroll;
    float _questBannerTextWidth;
    float _questBannerViewWidth;
    float _questBannerOffset;
    float _questBannerHold;
    int _questBannerPhase;
    const float QuestBannerPad = 12f;
    const float QuestBannerScrollSpeed = 42f;
    const float QuestBannerStartHold = 0.9f;
    const float QuestBannerEndHold = 1.1f;
    GameObject _questBadge;
    Text _questBadgeText;
    readonly List<QuestDef> _questCandidates = new List<QuestDef>();
    static readonly Color EmptyCellColor = new Color(0.15f, 0.15f, 0.18f, 0.3f);
    static readonly Color HeaderBackColor = new Color(0f, 0f, 0f, 1f);
    static readonly Color HeaderRecordColor = new Color(0.40f, 0.41f, 0.44f, 1f);
    static readonly Color HeaderFillColor = new Color(0.22f, 0.50f, 0.26f, 1f);
    static readonly Color ExpGaugeFillColor = new Color(0.25f, 0.82f, 0.28f, 1f);
    // レベルアップ閃光。白っぽくせず、明るい緑で抑える。
    static readonly Color ExpGaugeFlashColor = new Color(0.28f, 0.92f, 0.38f, 1f);
    const int ExpBurstCount = 4;
    const float ExpBurstSeconds = 0.42f;
    static readonly Color HpGaugeTrackColor = new Color(0.28f, 0.05f, 0.05f, 1f);
    static readonly Color HpGaugeFillColor = new Color(0.92f, 0.16f, 0.14f, 1f);
    static readonly Color HpGaugeWarnBright = new Color(1f, 0.42f, 0.38f, 1f);
    static readonly Color HpGaugeWarnTrack = new Color(0.72f, 0.12f, 0.10f, 1f);
    const float HpWarnRatio = 0.2f;
    const float HpCriticalRatio = 0.1f;
    const float HpWarnBlinkSeconds = 1.25f / 1.1f;
    int _battleSpeed = 1;
    // 画面をつけたままの放置ポップアップ中。選んでいた倍率は _battleSpeed に残し、進行だけ通常にする
    bool _screenIdleSpeed;
    bool _running;
    bool _stop;
    bool _alliesVisible = true;
    bool _alliesEntered;
    bool _cuePixels;
    bool _cueWalk;
    bool _cueItem;
    int _cueItemId;
    int _cueR;
    int _cueG;
    int _cueB;
    long _cuePixelCount;
    Vector2 _itemDropHome;
    bool _itemDropHomeSet;
    int _nextUnitId = 1;
    int _battleStageIndex;
    StageBattleContent _stageContent;
    readonly List<string> _logs = new List<string>();
    readonly List<BattleUnit> _units = new List<BattleUnit>();
    readonly List<BattleUnit> _expPopUnits = new List<BattleUnit>();
    readonly List<long> _expPopAmounts = new List<long>();
    readonly List<BattleUnit> _rgbPopUnits = new List<BattleUnit>();
    readonly List<int> _rgbPopChannels = new List<int>();
    readonly List<long> _rgbPopAmounts = new List<long>();
    readonly List<ExpLevelMotion> _expLevelMotions = new List<ExpLevelMotion>();
    readonly List<ExpBurstFx> _expBursts = new List<ExpBurstFx>();
    readonly Dictionary<uint, Sprite> _sprites = new Dictionary<uint, Sprite>();
    readonly Dictionary<uint, int> _spriteTex = new Dictionary<uint, int>();
    CellView[,] _allies;
    CellView[,] _enemies;
    Image[] _battlePeople;

    class ExpLevelMotion
    {
        public uint CharacterId;
        public float Elapsed;
        public float FromRatio;
        public float AfterRatio;
        public int LevelFrom;
        public int LevelTo;
        public long FromNeed;
        public long AfterExp;
        public long AfterNeed;
        // このレベル帯の閃光で、すでにパーティクルを出したか。
        public int BurstAtLevel = int.MinValue;
    }

    class ExpBurstFx
    {
        public Image[] Bits;
        public RectTransform[] Rts;
        public Vector2[] Dirs;
        public float Elapsed;
        public float Distance;
        public float BitSize;
    }

    class FrontSlot
    {
        public GameObject Root;
        public Image Portrait;
        public Text Info;
        public Text Stock;
        public Slider Hp;
        public Text HpText;
        public Slider Exp;
        public Text ExpText;
        public Image ExpFlash;
    }

    class CellView
    {
        public Image Image;
        public Image Portrait;
        public Image InfoBack;
        public Text Lives;
        public Slider Hp;
        public Slider Exp;
        public Image ExpFlash;
        public Vector2 Home;
    }

    public void Initialize(ControllerProduction production)
    {
        _production = production;
        _config = production.GetBattleBalance();
        _config.FormationSize = Constants.BATTLE_FORMATION_SIZE;
        _config.MaxUnits = Constants.BATTLE_FORMATION_SIZE * Constants.BATTLE_FORMATION_SIZE;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null)
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        BuildUi();
        ShowIdle();
    }

    public bool IsRunning()
    {
        return _running;
    }

    // 戦闘中に生産で増えた所持数を、出撃中の残機にも足す。足さないと次の攻撃で戦闘側の残機に戻される
    public void AddAllyLives(uint characterId, int amount)
    {
        if (!_running || amount <= 0 || characterId == 0)
            return;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (!unit.IsAlly || unit.CharacterId != characterId)
                continue;
            long next = (long)unit.Lives + amount;
            if (next > _config.MaxLives)
                next = _config.MaxLives;
            if (next < 0)
                next = 0;
            unit.Lives = (int)next;
        }
    }

    // 戦闘中に、より高い所持倍率が付いたとき。受けているダメージは残し、最大HPの増分だけHPを足す。
    public void RefreshAllyOwnedMultiplier(uint characterId)
    {
        if (!_running || characterId == 0 || _production == null)
            return;
        bool changed = false;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit == null || !unit.IsAlly || unit.CharacterId != characterId)
                continue;
            long previousMax = unit.HpMax;
            _production.ApplyPersonStats(unit);
            long delta = unit.HpMax - previousMax;
            if (delta > 0 && unit.IsLiving())
                unit.Hp += delta;
            if (unit.Hp > unit.HpMax)
                unit.Hp = unit.HpMax;
            if (unit.Hp < 1 && unit.IsLiving())
                unit.Hp = 1;
            changed = true;
        }
        if (!changed)
            return;
        DrawSide(_allies, true);
        PaintFrontStatus();
    }

    public void RenameAlly(uint characterId, string name)
    {
        if (!_running || characterId == 0)
            return;
        string shown = string.IsNullOrEmpty(name) ? "キャラ" + characterId.ToString() : name;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit == null || !unit.IsAlly || unit.CharacterId != characterId)
                continue;
            unit.Name = shown;
        }
    }

    public void ApplyAllyFusion(CharacterClass character)
    {
        if (!_running || character == null)
            return;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (!unit.IsAlly || unit.CharacterId != character.ID)
                continue;
            long previousHp = unit.HpMax;
            long hpMax = (long)character.Stats[0].HPMax;
            if (hpMax < 1)
                hpMax = 1;
            unit.RawHpMax = hpMax;
            unit.RawAtk = (long)character.Stats[0].ATK;
            unit.RawDef = (long)character.Stats[0].DEF;
            int level = character.Level > int.MaxValue ? int.MaxValue : (int)character.Level;
            if (level < 1)
                level = 1;
            unit.Level = level;
            _production.ApplyPersonStats(unit);
            long delta = unit.HpMax - previousHp;
            if (delta > 0)
                unit.Hp += delta;
            if (unit.Hp > unit.HpMax)
                unit.Hp = unit.HpMax;
            if (unit.Hp < 1 && unit.IsLiving())
                unit.Hp = 1;
            int lives = character.OwnedNumCur > int.MaxValue ? int.MaxValue : (int)character.OwnedNumCur;
            if (lives < 0)
                lives = 0;
            if (_config != null && lives > _config.MaxLives)
                lives = _config.MaxLives;
            unit.Lives = lives;
        }
    }

    public void Begin(int stageIndex, int setIndex, int floorFrom, int floorTo)
    {
        if (_running)
            return;
        if (_production == null)
            return;

        _units.Clear();
        _logs.Clear();
        _expPopUnits.Clear();
        _expPopAmounts.Clear();
        _rgbPopUnits.Clear();
        _rgbPopChannels.Clear();
        _rgbPopAmounts.Clear();
        ClearExpLevelMotions();
        _stop = false;
        _alliesVisible = true;
        _alliesEntered = false;
        _nextUnitId = 1;
        PlaceAllies(setIndex);
        ShowBattlePeople(setIndex);
        if (!HasLivingAlly())
        {
            Debug.LogWarning("出撃できる味方がいません");
            _production.LeaveBattle();
            _production.RefreshBattleStandby();
            return;
        }

        Show();
        ApplyStageBackground(stageIndex);
        _production.RefreshBattleStandby();
        StartCoroutine(Run(stageIndex, floorFrom, floorTo));
    }

    IEnumerator Run(int stageIndex, int floorFrom, int floorTo)
    {
        _running = true;
        _battleStageIndex = stageIndex;
        StageBattleContent content = stageIndex == Constants.BATTLE_STAGE_GALLERY || stageIndex == Constants.BATTLE_STAGE_SHARED
            ? new StageBattleContent { StageIndex = stageIndex }
            : BattleStageCatalog.Get(stageIndex);
        _stageContent = content;
        string stageName = stageIndex == Constants.BATTLE_STAGE_SHARED
            ? (ShareStageLibrary.ActiveStage() != null ? ShareStageLibrary.ActiveStage().Name : "共有ステージ")
            : ControllerBattleStageClass.GetStageName(stageIndex);
        var sink = new RewardSink(this);
        bool clearedStage = false;
        bool partyGone = false;
        bool announcedClear = false;

        while (true)
        {
        int start = _production.GetActiveBattleFloor();
        if (start < floorFrom || start > floorTo)
            start = floorFrom;
        BeginChallengeRun(stageIndex, floorFrom, floorTo, start);
        for (int floor = start; floor <= floorTo; floor++)
        {
            _production.SetActiveBattleFloor(floor);
            OnChallengeFloorStarted(floor);
            _itemDropHomeSet = false;
            ClearBattleFloats();
            if (_stop)
            {
                BreakRush();
                break;
            }
            if (!HasLivingAlly())
            {
                BreakRush();
                break;
            }

            RemoveEnemies();
            SpawnEnemies(content, floor);
            var fight = new BattleFloorFight(_config, new SystemBattleRandom(), sink, floor, stageIndex);
            fight.Begin(_units);
            if (!_alliesEntered)
            {
                ParkAlliesOffscreen();
                Refresh(stageName, floor, floorFrom, floorTo);
                yield return MarchAllies(true);
                _alliesEntered = true;
                if (_stop)
                    break;
            }
            else
            {
                Refresh(stageName, floor, floorFrom, floorTo);
                yield return new WaitForSeconds(Interval());
            }

            bool floorTimed = false;
            while (fight.Outcome == BattleOutcome.InProgress && !_stop)
            {
                if (!floorTimed)
                {
                    BeginChallengeTimer(stageIndex, floor);
                    floorTimed = true;
                }
                ClearDropVisuals();
                ClearDropCue();
                BattleAttackResult step = fight.Step();
                if (!string.IsNullOrEmpty(step.Log))
                    AddLog(step.Log);
                _production.SyncAllyLivesFromBattle(_units);
                ShowBattleFloats(step);
                if (step.Acted && step.Target != null && step.Damage > 0)
                    GameAudio.PlayHit(BattleSpeed());
                if (step.Acted && step.Actor != null)
                    yield return PlayAttackMotion(step.Actor, step.Target);
                if (step.Target != null && !step.Target.IsAlly && !step.Target.IsLiving())
                {
                    CellView fallen = CellOf(step.Target);
                    if (fallen != null)
                    {
                        _itemDropHome = fallen.Home;
                        _itemDropHomeSet = true;
                    }
                    if (_cuePixels || _cueWalk || _cueItem)
                        yield return PlayDefeatDrops(step.Target);
                }
                Refresh(stageName, floor, floorFrom, floorTo);
                if (_stop)
                    break;
                if (fight.Outcome != BattleOutcome.InProgress)
                    break;
                if (!(step.Acted && step.Actor != null))
                    yield return new WaitForSeconds(Interval());
            }

            ClearDropVisuals();
            EndChallengeTimer();

            if (_stop)
                break;

            if (fight.Outcome != BattleOutcome.FloorCleared)
            {
                BreakRush();
                Refresh(stageName, floor, floorFrom, floorTo);
                yield return new WaitForSeconds(Interval());
                Finish();
                yield break;
            }

            List<int> drops = FloorDropRoller.Roll(content.Drops, floor, new SystemBattleRandom());
            for (int i = 0; i < drops.Count; i++)
            {
                _production.AddBattleItem(drops[i], 1);
                AddLog(BattleLogFormat.Drop(ItemIds.DisplayName(drops[i]) + " を入手"));
            }
            if (drops.Count > 0)
                yield return PlayFloorItemDrops(drops);

            bool advanced = stageIndex == Constants.BATTLE_STAGE_SHARED
                ? _production != null && ShareStageLibrary.MarkFloorCleared(floor)
                : _production.MarkBattleFloorCleared(stageIndex, floor);
            if (stageIndex == Constants.BATTLE_STAGE_SHARED)
            {
                if (floor == ShareStageRules.FloorCount && _production.GrantSharedStageStar(_nodmgArmed && !_nodmgFailed))
                {
                    AddLog("星を1つ得た");
                    RefreshChallengeHud();
                }
            }
            else
            {
                OnChallengeFloorCleared(stageIndex, floor);
                _production.FlushChallengeAwards();
                _production.GrantPersonBattleFloor();
            }
            _production.SetActiveBattleFloor(floor + 1);
            if (stageIndex != Constants.BATTLE_STAGE_GALLERY && stageIndex != Constants.BATTLE_STAGE_SHARED && floor >= Constants.BATTLE_STAGE_FLOOR_MAX)
            {
                clearedStage = true;
                if (!announcedClear)
                {
                    _production.MarkBattleStageCleared();
                    announcedClear = true;
                }
            }
            if (!HasLivingAlly())
            {
                partyGone = true;
                BreakRush();
            }
            Refresh(stageName, floor, floorFrom, floorTo);
            if (advanced)
                _production.SaveGame();
            yield return new WaitForSeconds(Interval());
            if (partyGone)
                break;
        }

        if (_stop)
        {
            yield return MarchAllies(false);
            HideAllyCells();
            Finish();
            yield break;
        }

        if (partyGone || !HasLivingAlly())
        {
            Finish();
            yield break;
        }

        if (clearedStage && !announcedClear)
        {
            _production.MarkBattleStageCleared();
            announcedClear = true;
        }

        if (_production.IsBattleRepeatOn())
        {
            _production.SetActiveBattleFloor(floorFrom);
            Refresh(stageName, floorFrom, floorFrom, floorTo);
            yield return new WaitForSeconds(Interval());
            continue;
        }

        Refresh(stageName, floorTo, floorFrom, floorTo);
        yield return new WaitForSeconds(Interval());
        Finish();
        yield break;
        }
    }

    void BeginChallengeRun(int stageIndex, int floorFrom, int floorTo, int startFloor)
    {
        ClearChallengeRun();
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return;
        int range = ChallengeRules.RangeStartOf(floorFrom);
        int end = ChallengeRules.RangeEnd(range);
        int cap = ControllerProduction.StageFloorCap(stageIndex);
        if (end > cap)
            end = cap;
        _rushOk = startFloor == range && floorFrom == range && floorTo == end;
        _rushNormal = 0f;
        RefreshRushLabel();
    }

    void BreakRush()
    {
        if (!_rushOk)
            return;
        _rushOk = false;
        RefreshRushLabel();
    }

    void ClearChallengeRun()
    {
        _rushOk = false;
        _rushNormal = 0f;
        _nodmgArmed = false;
        _nodmgFailed = false;
        _timingBoss = false;
        _timingMid = false;
        _timedThisFloor = false;
        _bossNormal = 0f;
        _midNormal = 0f;
        RefreshChallengeHud();
        RefreshRushLabel();
    }

    void TickRushTimer()
    {
        if (!_rushOk || !_running)
            return;
        float step = Time.deltaTime * BattleSpeed();
        if (step < 0f)
            step = 0f;
        _rushNormal += step;
        float limit = ChallengeRules.TimeLimit(ChallengeKind.Rush);
        if (limit > 0f && _rushNormal > limit)
        {
            BreakRush();
            return;
        }
        PaintRushTimer();
    }

    void RefreshRushLabel()
    {
        if (_rushLabel == null)
            return;
        // 星機能の解放後（ソウガとバトル1の100階クリア後）だけ出す。
        bool show = _running && _rushOk
            && _production != null && _production.IsFloorRangeSelectUnlocked();
        if (_rushLabel.gameObject.activeSelf != show)
            _rushLabel.gameObject.SetActive(show);
        if (_rushTrack != null && _rushTrack.gameObject.activeSelf != show)
            _rushTrack.gameObject.SetActive(show);
        if (show)
        {
            PlaceRushLabel();
            PaintRushTimer();
        }
    }

    void PlaceRushLabel()
    {
        if (_rushLabel == null)
            return;
        float y = -4f;
        if (_speedRemain != null && _speedRemain.gameObject.activeSelf)
            y = _speedRemain.rectTransform.anchoredPosition.y - _speedRemain.rectTransform.sizeDelta.y - 2f;
        _rushLabel.rectTransform.anchoredPosition = new Vector2(0f, y);
        if (_rushTrack == null)
            return;
        float gaugeY = y - _rushLabel.rectTransform.sizeDelta.y - 2f;
        _rushTrack.rectTransform.anchoredPosition = new Vector2(0f, gaugeY);
    }

    void PaintRushTimer()
    {
        if (_rushTrack == null || !_rushOk)
            return;
        float limit = ChallengeRules.TimeLimit(ChallengeKind.Rush);
        float left = limit - _rushNormal;
        if (left < 0f)
            left = 0f;
        float rate = limit <= 0f ? 0f : left / limit;
        if (rate > 1f)
            rate = 1f;
        if (_rushFill != null)
        {
            _rushFill.rectTransform.anchorMax = new Vector2(rate, 1f);
            _rushFill.color = rate <= 0.15f
                ? new Color(0.85f, 0.22f, 0.18f, 1f)
                : new Color(0.95f, 0.78f, 0.2f, 1f);
        }
        if (_rushTimeText != null)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(left));
            int minutes = total / 60;
            int seconds = total % 60;
            _rushTimeText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
        }
    }

    void OnChallengeFloorStarted(int floor)
    {
        _timedThisFloor = false;
        _bossNormal = 0f;
        _midNormal = 0f;
        if (_battleStageIndex == Constants.BATTLE_STAGE_SHARED)
        {
            int nodmgFloor = ChallengeRules.NoDamageFloor(ChallengeRules.RangeStartOf(ShareStageRules.FloorCount));
            if (floor == nodmgFloor && ShareStageLibrary.StarAvailable())
                _nodmgArmed = true;
            RefreshChallengeHud();
            return;
        }
        if (_battleStageIndex < 1 || _battleStageIndex > Constants.BATTLE_STAGE_NUM)
            return;
        int range = ChallengeRules.RangeStartOf(floor);
        if (floor == ChallengeRules.NoDamageFloor(range))
            _nodmgArmed = true;
        RefreshChallengeHud();
    }

    public void FailNoDamageChallenge()
    {
        if (!_nodmgArmed || _nodmgFailed)
            return;
        _nodmgFailed = true;
        RefreshChallengeHud();
    }

    void BeginChallengeTimer(int stageIndex, int floor)
    {
        _timingBoss = false;
        _timingMid = false;
        _timedThisFloor = false;
        _bossNormal = 0f;
        _midNormal = 0f;
        if (stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return;
        if (ChallengeRules.IsBossFloor(floor) && ChallengeRules.HasSpawn(stageIndex, floor))
        {
            _timingBoss = true;
            _timedThisFloor = true;
            RefreshChallengeHud();
            return;
        }
        if (ChallengeRules.IsMidBossFloor(floor) && ChallengeRules.HasSpawn(stageIndex, floor))
        {
            _timingMid = true;
            _timedThisFloor = true;
            RefreshChallengeHud();
        }
    }

    void EndChallengeTimer()
    {
        if (!_timingBoss && !_timingMid)
            return;
        _timingBoss = false;
        _timingMid = false;
        RefreshChallengeHud();
    }

    void TickChallengeTimer()
    {
        if (!_timingBoss && !_timingMid)
            return;
        float step = Time.deltaTime * BattleSpeed();
        if (step < 0f)
            step = 0f;
        if (_timingBoss)
            _bossNormal += step;
        if (_timingMid)
            _midNormal += step;
        RefreshChallengeHud();
    }

    void OnChallengeFloorCleared(int stageIndex, int floor)
    {
        if (_production == null || stageIndex < 1 || stageIndex > Constants.BATTLE_STAGE_NUM)
            return;
        int range = ChallengeRules.RangeStartOf(floor);
        if (_timedThisFloor && ChallengeRules.IsBossFloor(floor))
            _production.ReportBossClearTime(stageIndex, range, false, _bossNormal);
        else if (_timedThisFloor && ChallengeRules.IsMidBossFloor(floor))
            _production.ReportBossClearTime(stageIndex, range, true, _midNormal);
        int end = ChallengeRules.RangeEnd(range);
        int cap = ControllerProduction.StageFloorCap(stageIndex);
        if (end > cap)
            end = cap;
        if (floor != end)
            return;
        float rushLimit = ChallengeRules.TimeLimit(ChallengeKind.Rush);
        if (_rushOk && (rushLimit <= 0f || _rushNormal <= rushLimit))
            _production.TryCompleteChallenge(stageIndex, range, ChallengeKind.Rush);
        if (_nodmgArmed && !_nodmgFailed)
            _production.TryCompleteChallenge(stageIndex, range, ChallengeKind.NoDamage);
    }

    void BuildChallengeHud()
    {
        if (_header == null || _challengeHud != null)
            return;
        GameObject row = new GameObject("ChallengeHud", typeof(RectTransform));
        row.transform.SetParent(_header.transform, false);
        _challengeHud = row.GetComponent<RectTransform>();
        _challengeHud.anchorMin = new Vector2(0f, 0f);
        _challengeHud.anchorMax = new Vector2(1f, 0f);
        _challengeHud.pivot = new Vector2(0.5f, 1f);
        _challengeHud.anchoredPosition = new Vector2(0f, -4f);
        _challengeHud.sizeDelta = new Vector2(0f, 32f);

        _nodmgIcon = CreateImage("ImageChallengeNoDamage", row.transform, Color.white);
        _nodmgIcon.sprite = ChallengeMarks.Circle();
        _nodmgIcon.raycastTarget = false;
        RectTransform icon = _nodmgIcon.rectTransform;
        icon.anchorMin = new Vector2(0f, 0.5f);
        icon.anchorMax = new Vector2(0f, 0.5f);
        icon.pivot = new Vector2(0f, 0.5f);
        icon.anchoredPosition = new Vector2(0f, 0f);
        icon.sizeDelta = new Vector2(26f, 26f);

        _nodmgText = CreateText("TextChallengeNoDamage", row.transform, 22, TextAnchor.MiddleLeft);
        _nodmgText.raycastTarget = false;
        Outline nodmgOutline = _nodmgText.gameObject.AddComponent<Outline>();
        nodmgOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        nodmgOutline.effectDistance = new Vector2(1.5f, -1.5f);
        RectTransform nodmgRect = _nodmgText.rectTransform;
        nodmgRect.anchorMin = new Vector2(0f, 0f);
        nodmgRect.anchorMax = new Vector2(0f, 1f);
        nodmgRect.pivot = new Vector2(0f, 0.5f);
        nodmgRect.anchoredPosition = new Vector2(32f, 0f);
        nodmgRect.sizeDelta = new Vector2(180f, 0f);

        _timeTrack = CreateImage("ImageChallengeTimeTrack", row.transform, new Color(0.12f, 0.12f, 0.14f, 0.9f));
        _timeTrack.sprite = ChallengeMarks.Square();
        _timeTrack.raycastTarget = false;
        RectTransform track = _timeTrack.rectTransform;
        track.anchorMin = new Vector2(1f, 0.5f);
        track.anchorMax = new Vector2(1f, 0.5f);
        track.pivot = new Vector2(1f, 0.5f);
        track.anchoredPosition = new Vector2(0f, 0f);
        track.sizeDelta = new Vector2(230f, 20f);

        _timeFill = CreateImage("ImageChallengeTimeFill", _timeTrack.transform, new Color(0.95f, 0.78f, 0.2f, 1f));
        _timeFill.sprite = ChallengeMarks.Square();
        _timeFill.raycastTarget = false;
        RectTransform fill = _timeFill.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        _timeText = CreateText("TextChallengeTime", row.transform, 22, TextAnchor.MiddleRight);
        _timeText.raycastTarget = false;
        Outline timeOutline = _timeText.gameObject.AddComponent<Outline>();
        timeOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        timeOutline.effectDistance = new Vector2(1.5f, -1.5f);
        RectTransform timeRect = _timeText.rectTransform;
        timeRect.anchorMin = new Vector2(1f, 0.5f);
        timeRect.anchorMax = new Vector2(1f, 0.5f);
        timeRect.pivot = new Vector2(1f, 0.5f);
        timeRect.anchoredPosition = new Vector2(-238f, 0f);
        timeRect.sizeDelta = new Vector2(120f, 28f);
        row.SetActive(false);
    }

    void RefreshChallengeHud()
    {
        if (_challengeHud == null)
            return;
        bool shared = _running && _battleStageIndex == Constants.BATTLE_STAGE_SHARED;
        int sharedFloor = shared && _production != null ? _production.GetActiveBattleFloor() : 0;
        bool sharedStar = shared && sharedFloor >= ChallengeRules.NoDamageFloor(ChallengeRules.RangeStartOf(ShareStageRules.FloorCount))
            && sharedFloor <= ShareStageRules.FloorCount;
        bool feature = _running && _production != null && _production.IsFloorRangeSelectUnlocked()
            && _battleStageIndex >= 1 && _battleStageIndex <= Constants.BATTLE_STAGE_NUM;
        bool showNodmg = (feature && _nodmgArmed) || sharedStar;
        bool showTime = feature && (_timingBoss || _timingMid);
        _challengeHud.gameObject.SetActive(showNodmg || showTime);
        if (!showNodmg && !showTime)
            return;
        if (_nodmgIcon != null)
        {
            _nodmgIcon.gameObject.SetActive(showNodmg);
            _nodmgIcon.sprite = ChallengeMarks.Circle();
            _nodmgIcon.color = _nodmgFailed
                ? new Color(0.85f, 0.2f, 0.18f, 1f)
                : new Color(0.25f, 0.82f, 0.35f, 1f);
        }
        if (_nodmgText != null)
        {
            _nodmgText.gameObject.SetActive(showNodmg);
            _nodmgText.text = _nodmgFailed ? "たおれてしまった" : "誰も倒れていない";
            _nodmgText.rectTransform.sizeDelta = new Vector2(180f, 0f);
            _nodmgText.color = _nodmgFailed
                ? new Color(1f, 0.45f, 0.4f, 1f)
                : new Color(0.75f, 1f, 0.78f, 1f);
        }
        float seconds = _timingMid ? _midNormal : _bossNormal;
        float limit = ChallengeRules.TimeLimit(_timingMid ? ChallengeKind.MidBossTime : ChallengeKind.BossTime);
        bool over = limit > 0f && seconds > limit;
        if (_timeTrack != null)
            _timeTrack.gameObject.SetActive(showTime);
        if (_timeFill != null)
        {
            _timeFill.gameObject.SetActive(showTime);
            float rate = limit <= 0f ? 1f : seconds / limit;
            if (rate < 0f)
                rate = 0f;
            if (rate > 1f)
                rate = 1f;
            _timeFill.rectTransform.anchorMax = new Vector2(rate, 1f);
            _timeFill.color = over
                ? new Color(0.85f, 0.22f, 0.18f, 1f)
                : new Color(0.95f, 0.78f, 0.2f, 1f);
        }
        if (_timeText != null)
        {
            _timeText.gameObject.SetActive(showTime);
            _timeText.text = seconds.ToString("0.0", CultureInfo.InvariantCulture) + "/" + limit.ToString("0", CultureInfo.InvariantCulture);
            _timeText.color = over ? new Color(1f, 0.4f, 0.35f, 1f) : Color.white;
        }
    }

    void Finish()
    {
        ClearChallengeRun();
        _running = false;
        _stop = false;
        _battleStageIndex = 0;
        _stageContent = null;
        _production.SyncAllyLivesFromBattle(_units);
        if (_production.GetActiveBattleStage() != 0)
            _production.LeaveBattle();
        _production.SaveGame();
        _production.UpdateRGBProductionScene();
        _production.RefreshProductionFigures();
        _production.ShowCharacterOwnedNum();
        ShowIdle();
        Hide();
        _production.ReturnFromBattle();
        _production.RefreshBattleStandby();
        ClearBattleFloats();
        ClearExpLevelMotions();
    }

    public AllyAuthorship[] AllyAuthorships()
    {
        var list = new List<AllyAuthorship>();
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit == null || !unit.IsAlly)
                continue;
            CharacterClass character = _production != null ? _production.GetCharacter(unit.CharacterId) : null;
            list.Add(new AllyAuthorship
            {
                AuthorPersonId = character != null ? character.AuthorPersonId : 0,
                Type = unit.Attribute
            });
        }
        return list.ToArray();
    }

    void PlaceAllies(int setIndex)
    {
        int size = _config.FormationSize;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                uint id = _production.GetBattlePartyCharacter(setIndex, x, y);
                if (id == 0)
                    continue;
                CharacterClass character = _production.GetCharacter(id);
                if (character == null || character.OwnedNumCur == 0 || _production.IsHospitalNurse(id))
                    continue;
                BattleUnit unit = BattleCharacterFactory.CreateAlly(character, x, y, _nextUnitId++, _config);
                if (unit == null)
                    continue;
                unit.RawHpMax = unit.HpMax;
                unit.RawAtk = unit.Atk;
                unit.RawDef = unit.Def;
                _units.Add(unit);
            }
        }
        _production.ApplyPersonStatsToAllies(_units);
    }

    void SpawnEnemies(StageBattleContent content, int floor)
    {
        BossFloorSpawn boss = content.FindBoss(floor);
        var picks = new List<EnemySpawnEntry>();
        double multiplier = 1.0;
        var rng = new SystemBattleRandom();
        if (content.StageIndex == Constants.BATTLE_STAGE_SHARED)
        {
            picks = new List<EnemySpawnEntry>();
            ShareStageLibrary.FillSpawns(floor, count => rng.NextInt(0, count), picks);
        }
        else if (content.StageIndex == Constants.BATTLE_STAGE_GALLERY)
        {
            picks = RollGalleryEnemies(floor, rng);
        }
        else if (boss != null)
        {
            int count = EnemySpawner.RollBossCount(boss, _config.MaxUnits, rng);
            for (int i = 0; i < count; i++)
                picks.Add(new EnemySpawnEntry(boss.CharacterId, 1, 1, 1, boss.Level, boss.FusionCount));
        }
        else
        {
            FloorBandSpawn band = content.GetBand(floor);
            multiplier = band.StatMultiplier;
            picks = EnemySpawner.Roll(band.Entries, _config.MaxUnits, rng);
        }

        if (picks.Count > _config.MaxUnits)
            picks.RemoveRange(_config.MaxUnits, picks.Count - _config.MaxUnits);

        List<CellPosition> cells = SavedCells(picks, _config.FormationSize);
        if (cells == null)
            cells = BattlePlacement.ShuffleCells(_config.FormationSize, picks.Count, rng);
        for (int i = 0; i < picks.Count && i < cells.Count; i++)
        {
            CharacterClass character = _production.GetCharacter(picks[i].CharacterId);
            int fusion = FusionForSpawn(content, floor, picks[i]);
            BattleUnit enemy = BattleCharacterFactory.CreateEnemy(character, cells[i].X, cells[i].Y, _nextUnitId++, multiplier, picks[i].Level, _config, fusion);
            if (enemy != null)
                _units.Add(enemy);
        }
    }

    // 帯の敵はレベルを帯のままにする。同じキャラの合成+だけ、その階を担当するボスの設定を使う。
    static int FusionForSpawn(StageBattleContent content, int floor, EnemySpawnEntry pick)
    {
        if (pick != null && pick.FusionCount >= 0)
            return pick.FusionCount;
        if (content == null || pick == null)
            return -1;
        if (content.StageIndex == Constants.BATTLE_STAGE_SHARED || content.StageIndex == Constants.BATTLE_STAGE_GALLERY)
            return -1;
        BossFloorSpawn cover = content.BossCovering(floor);
        if (cover == null || cover.FusionCount < 0 || cover.CharacterId != pick.CharacterId)
            return -1;
        return cover.FusionCount;
    }

    List<EnemySpawnEntry> RollGalleryEnemies(int floor, IBattleRandom rng)
    {
        var picks = new List<EnemySpawnEntry>();
        var ids = new List<uint>();
        _production.CollectImportedCharacterIds(ids);
        if (ids.Count == 0 || rng == null)
            return picks;

        int baseLevel = EnemySpawner.GalleryLevel(floor);
        int count = EnemySpawner.GalleryCount(floor);
        if (_config != null && count > _config.MaxUnits)
            count = _config.MaxUnits;
        if (count < 1)
            count = 1;
        for (int i = 0; i < count; i++)
        {
            uint id = ids[rng.NextInt(0, ids.Count)];
            CharacterClass character = _production.GetCharacter(id);
            int size = character != null ? character.Size : 32;
            int level = EnemySpawner.ScaleGalleryLevel(baseLevel, size);
            picks.Add(new EnemySpawnEntry(id, 1, 1, 1, level));
        }
        return picks;
    }

    static List<CellPosition> SavedCells(List<EnemySpawnEntry> picks, int size)
    {
        if (picks == null || picks.Count == 0 || size < 1)
            return null;
        bool[] used = new bool[size * size + 1];
        List<CellPosition> cells = new List<CellPosition>();
        for (int i = 0; i < picks.Count; i++)
        {
            int x = picks[i].X;
            int y = picks[i].Y;
            if (x < 1 || y < 1 || x > size || y > size)
                return null;
            int index = (y - 1) * size + x;
            if (used[index])
                return null;
            used[index] = true;
            cells.Add(new CellPosition(x, y));
        }
        return cells;
    }

    void RemoveEnemies()
    {
        for (int i = _units.Count - 1; i >= 0; i--)
        {
            if (!_units[i].IsAlly)
                _units.RemoveAt(i);
        }
    }

    bool HasLivingAlly()
    {
        for (int i = 0; i < _units.Count; i++)
        {
            if (_units[i].IsAlly && _units[i].IsLiving())
                return true;
        }
        return false;
    }

    float Interval()
    {
        double seconds = _config.ActionIntervalSeconds / BattleSpeed();
        if (seconds < 0.0)
            seconds = 0.0;
        return (float)seconds;
    }

    int BattleSpeed()
    {
        if (_screenIdleSpeed)
            return 1;
        int cap = SpeedCap();
        if (_battleSpeed == 2 || _battleSpeed == 4 || _battleSpeed == 8 || _battleSpeed == 16)
            return _battleSpeed <= cap ? _battleSpeed : cap;
        return 1;
    }

    int SpeedCap()
    {
        if (_production == null)
            return 4;
        return _production.GetBattleSpeedCap();
    }

    float ScaledSeconds(float normalSeconds)
    {
        return normalSeconds / BattleSpeed();
    }

    const float AttackHop = 14f;
    const float HitShake = 8f;

    // 攻撃側は上下に1回跳び、受けた側は前後に揺れて戻る。
    IEnumerator PlayAttackMotion(BattleUnit actor, BattleUnit target)
    {
        CellView attacker = CellOf(actor);
        CellView defender = CellOf(target);
        float duration = Interval();
        if (duration <= 0f)
        {
            RestoreCell(attacker);
            RestoreCell(defender);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = elapsed / duration;
            if (u > 1f)
                u = 1f;
            if (attacker != null && attacker.Portrait != null)
            {
                float hop = Mathf.Sin(u * Mathf.PI) * AttackHop;
                NudgePortrait(attacker, new Vector2(0f, hop));
            }
            if (defender != null && defender != attacker && defender.Portrait != null)
            {
                float shake = Mathf.Sin(u * Mathf.PI * 4f) * (1f - u) * HitShake;
                NudgePortrait(defender, new Vector2(shake, 0f));
            }
            yield return null;
        }

        RestoreCell(attacker);
        RestoreCell(defender);
    }

    void QueueExpFloat(BattleUnit ally, long exp)
    {
        if (ally == null || exp <= 0)
            return;
        _expPopUnits.Add(ally);
        _expPopAmounts.Add(exp);
    }

    void QueueRgbFloat(BattleUnit source, CharacterAttribute attribute, long amount)
    {
        if (source == null || amount <= 0)
            return;
        long r;
        long g;
        long b;
        BattleRewardCalculator.SplitRgb(attribute, amount, out r, out g, out b);
        if (r > 0)
        {
            _rgbPopUnits.Add(source);
            _rgbPopChannels.Add(0);
            _rgbPopAmounts.Add(r);
        }
        if (g > 0)
        {
            _rgbPopUnits.Add(source);
            _rgbPopChannels.Add(1);
            _rgbPopAmounts.Add(g);
        }
        if (b > 0)
        {
            _rgbPopUnits.Add(source);
            _rgbPopChannels.Add(2);
            _rgbPopAmounts.Add(b);
        }
    }

    // ダメージは受けたキャラの右、真ん中の高さから浮かぶ。経験値とRGBは右下に出て、その場で消える。
    void ShowBattleFloats(BattleAttackResult step)
    {
        if (step.Acted && step.Target != null && step.Damage > 0)
        {
            CellView cell = CellOf(step.Target);
            if (cell != null && cell.Image != null)
                BattleFloatText.Show(cell.Image.rectTransform, true, step.Damage);
        }
        for (int i = 0; i < _expPopUnits.Count; i++)
        {
            CellView cell = CellOf(_expPopUnits[i]);
            if (cell != null && cell.Image != null)
                BattleFloatText.Show(cell.Image.rectTransform, false, _expPopAmounts[i]);
        }
        _expPopUnits.Clear();
        _expPopAmounts.Clear();
        for (int i = 0; i < _rgbPopUnits.Count; i++)
        {
            CellView cell = CellOf(_rgbPopUnits[i]);
            if (cell != null && cell.Image != null)
                BattleFloatText.ShowRgb(cell.Image.rectTransform, _rgbPopChannels[i], _rgbPopAmounts[i]);
        }
        _rgbPopUnits.Clear();
        _rgbPopChannels.Clear();
        _rgbPopAmounts.Clear();
    }

    void ClearBattleFloats()
    {
        _expPopUnits.Clear();
        _expPopAmounts.Clear();
        _rgbPopUnits.Clear();
        _rgbPopChannels.Clear();
        _rgbPopAmounts.Clear();
        if (_root != null)
            BattleFloatText.Clear(_root.transform);
    }

    void ClearExpLevelMotions()
    {
        for (int i = 0; i < _expLevelMotions.Count; i++)
        {
            ExpLevelMotion motion = _expLevelMotions[i];
            if (motion == null)
                continue;
            ResetExpGaugeFx(FindAllyCellExp(motion.CharacterId), FindAllyCellExpFlash(motion.CharacterId));
            FrontSlot slot = FindFrontExpSlot(motion.CharacterId);
            if (slot != null)
                ResetExpGaugeFx(slot.Exp, slot.ExpFlash);
        }
        _expLevelMotions.Clear();
        ClearExpBursts();
    }

    void BeginExpLevelMotion(uint characterId, float fromRatio, float afterRatio, int levelFrom, int levelTo, long fromNeed, long afterExp, long afterNeed)
    {
        if (characterId == 0 || levelTo <= levelFrom)
            return;
        if (fromRatio < 0f)
            fromRatio = 0f;
        if (fromRatio > 1f)
            fromRatio = 1f;
        if (afterRatio < 0f)
            afterRatio = 0f;
        if (afterRatio > 1f)
            afterRatio = 1f;
        if (fromNeed < 1)
            fromNeed = 1;
        if (afterNeed < 1)
            afterNeed = 1;
        if (afterExp < 0)
            afterExp = 0;
        for (int i = _expLevelMotions.Count - 1; i >= 0; i--)
        {
            if (_expLevelMotions[i] != null && _expLevelMotions[i].CharacterId == characterId)
                _expLevelMotions.RemoveAt(i);
        }
        ExpLevelMotion motion = new ExpLevelMotion();
        motion.CharacterId = characterId;
        motion.Elapsed = 0f;
        motion.FromRatio = fromRatio;
        motion.AfterRatio = afterRatio;
        motion.LevelFrom = levelFrom < 1 ? 1 : levelFrom;
        motion.LevelTo = levelTo < motion.LevelFrom ? motion.LevelFrom : levelTo;
        motion.FromNeed = fromNeed;
        motion.AfterExp = afterExp;
        motion.AfterNeed = afterNeed;
        _expLevelMotions.Add(motion);
        ApplyExpLevelMotion(motion);
    }

    void TickHpWarnBlink()
    {
        TickHpWarnSide(_allies, true);
        TickHpWarnSide(_enemies, false);
        if (!_showFrontStatus || _frontBody == null || !_frontBody.activeSelf)
            return;
        for (int i = 0; i < _frontSlots.Length && i < _frontUnits.Count; i++)
        {
            FrontSlot slot = _frontSlots[i];
            BattleUnit unit = _frontUnits[i];
            if (slot == null || slot.Root == null || !slot.Root.activeSelf || unit == null)
                continue;
            PaintHpWarn(slot.Hp, unit.Hp, unit.HpMax);
        }
    }

    void TickHpWarnSide(CellView[,] cells, bool ally)
    {
        if (cells == null)
            return;
        int size = _config != null ? _config.FormationSize : 0;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                CellView view = cells[x, y];
                if (view == null || view.Hp == null || !view.Hp.gameObject.activeSelf)
                    continue;
                if (ally && !_alliesVisible)
                {
                    ResetHpWarn(view.Hp);
                    continue;
                }
                BattleUnit unit = FindLiving(ally, x, y);
                if (unit == null)
                {
                    ResetHpWarn(view.Hp);
                    continue;
                }
                PaintHpWarn(view.Hp, unit.Hp, unit.HpMax);
            }
        }
    }

    void PaintHpWarn(Slider gauge, long hp, long hpMax)
    {
        if (gauge == null)
            return;
        if (hpMax < 1 || hp < 0)
        {
            ResetHpWarn(gauge);
            return;
        }
        float ratio = (float)((double)hp / hpMax);
        if (ratio > HpWarnRatio)
        {
            ResetHpWarn(gauge);
            return;
        }
        float period = HpWarnBlinkSeconds;
        if (ratio < HpCriticalRatio)
            period *= 0.5f;
        if (period < 0.05f)
            period = 0.05f;
        float wave = Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / period)) * 0.5f + 0.5f;
        Image fill = FindGaugeFill(gauge);
        Image track = gauge.targetGraphic as Image;
        if (track == null)
            track = gauge.GetComponent<Image>();
        if (fill != null)
            fill.color = Color.Lerp(HpGaugeFillColor, HpGaugeWarnBright, wave);
        if (track != null)
            track.color = Color.Lerp(HpGaugeTrackColor, HpGaugeWarnTrack, wave);
    }

    static void ResetHpWarn(Slider gauge)
    {
        if (gauge == null)
            return;
        Image fill = FindGaugeFill(gauge);
        Image track = gauge.targetGraphic as Image;
        if (track == null)
            track = gauge.GetComponent<Image>();
        if (fill != null)
            fill.color = HpGaugeFillColor;
        if (track != null)
            track.color = HpGaugeTrackColor;
    }

    void TickExpLevelMotions()
    {
        float step = Time.deltaTime * BattleSpeed();
        if (step < 0f)
            step = 0f;
        if (_expLevelMotions.Count > 0)
        {
            for (int i = _expLevelMotions.Count - 1; i >= 0; i--)
            {
                ExpLevelMotion motion = _expLevelMotions[i];
                if (motion == null)
                {
                    _expLevelMotions.RemoveAt(i);
                    continue;
                }
                motion.Elapsed += step;
                LevelGaugeMotion.Sample sample = SampleExpLevelMotion(motion);
                ApplyExpLevelMotion(motion, sample);
                if (sample.Done)
                    _expLevelMotions.RemoveAt(i);
            }
        }
        TickExpBursts(step);
    }

    static LevelGaugeMotion.Sample SampleExpLevelMotion(ExpLevelMotion motion)
    {
        return LevelGaugeMotion.Evaluate(
            motion.Elapsed,
            true,
            motion.FromRatio,
            motion.AfterRatio,
            motion.LevelFrom,
            motion.LevelTo);
    }

    void ApplyExpLevelMotion(ExpLevelMotion motion)
    {
        ApplyExpLevelMotion(motion, SampleExpLevelMotion(motion));
    }

    void ApplyExpLevelMotion(ExpLevelMotion motion, LevelGaugeMotion.Sample sample)
    {
        if (motion == null)
            return;
        BattleUnit unit = FindLivingAllyByCharacter(motion.CharacterId);
        CellView cell = unit != null ? CellOf(unit) : null;
        if (cell != null)
        {
            PaintExpGaugeVisual(cell.Exp, cell.ExpFlash, sample);
            if (cell.Lives != null && unit != null)
                cell.Lives.text = BattleCellLabel(unit, sample.Level);
        }
        FrontSlot slot = FindFrontExpSlot(motion.CharacterId);
        if (slot != null && slot.Root != null && slot.Root.activeSelf)
        {
            PaintExpGaugeVisual(slot.Exp, slot.ExpFlash, sample);
            PaintFrontExpMotionTexts(slot, sample, motion);
        }
        // 閃光の始まりで、白い粒を四方へ飛ばす。バトルはキャラ、前列はカード。
        if (sample.Flash > 0.02f && motion.BurstAtLevel != sample.Level)
        {
            motion.BurstAtLevel = sample.Level;
            if (cell != null && cell.Image != null)
                SpawnExpBurst(cell.Image.transform, 10f, 34f);
            if (slot != null && slot.Root != null && slot.Root.activeSelf)
                SpawnExpBurst(slot.Root.transform, 8f, 26f);
        }
    }

    void PaintAllyExpCell(CellView view, BattleUnit unit)
    {
        if (view == null || unit == null)
            return;
        ExpLevelMotion motion = FindExpLevelMotion(unit.CharacterId);
        if (motion != null)
        {
            LevelGaugeMotion.Sample sample = SampleExpLevelMotion(motion);
            PaintExpGaugeVisual(view.Exp, view.ExpFlash, sample);
            if (view.Lives != null)
                view.Lives.text = BattleCellLabel(unit, sample.Level);
            return;
        }
        long exp = 0;
        long expMax = 0;
        CharacterClass character = _production != null ? _production.GetCharacter(unit.CharacterId) : null;
        if (character != null)
        {
            exp = (long)character.Exp;
            expMax = (long)character.ExpMax;
        }
        SetGauge(view.Exp, exp, expMax);
        ResetExpGaugeFx(view.Exp, view.ExpFlash);
        if (view.Lives != null)
            view.Lives.text = BattleCellLabel(unit);
    }

    void PaintAllyExpFront(FrontSlot slot, BattleUnit unit, CharacterClass character, long level)
    {
        if (slot == null || unit == null)
            return;
        ExpLevelMotion motion = FindExpLevelMotion(unit.CharacterId);
        if (motion != null)
        {
            LevelGaugeMotion.Sample sample = SampleExpLevelMotion(motion);
            PaintExpGaugeVisual(slot.Exp, slot.ExpFlash, sample);
            PaintFrontExpMotionTexts(slot, sample, motion);
            return;
        }

        if (slot.Info != null)
        {
            slot.Info.text = FrontLevelLabel(level);
            LayoutFrontInfo(slot);
        }

        long exp = 0;
        long need = 1;
        if (character != null)
        {
            exp = (long)character.Exp;
            need = (long)character.ExpMax;
            if (need < 1 && _config != null)
                need = _config.ExpToNext((long)character.Level, character.LevelExpBase(), character.Size, character.EasyLevelExp());
        }
        else if (_config != null)
            need = _config.ExpToNext(unit.Level, unit.OpaquePixels, unit.Size);
        if (need < 1)
            need = 1;
        SetGauge(slot.Exp, exp, need);
        ResetExpGaugeFx(slot.Exp, slot.ExpFlash);
        if (slot.ExpText != null)
            slot.ExpText.text = UiNumber.Format(exp) + " / " + UiNumber.Format(need);
    }

    void PaintFrontExpMotionTexts(FrontSlot slot, LevelGaugeMotion.Sample sample, ExpLevelMotion motion)
    {
        if (slot == null || motion == null)
            return;
        if (slot.Info != null)
        {
            slot.Info.text = FrontLevelLabel(sample.Level);
            LayoutFrontInfo(slot);
        }
        if (slot.ExpText == null)
            return;
        bool finalLevel = sample.Level >= motion.LevelTo;
        long need = finalLevel ? motion.AfterNeed : motion.FromNeed;
        if (need < 1)
            need = 1;
        long exp = (long)System.Math.Round(sample.Edge * need);
        if (exp < 0)
            exp = 0;
        if (exp > need)
            exp = need;
        if (finalLevel && sample.Done)
            exp = motion.AfterExp;
        slot.ExpText.text = UiNumber.Format(exp) + " / " + UiNumber.Format(need);
    }

    static void LayoutFrontInfo(FrontSlot slot)
    {
        if (slot == null || slot.Info == null)
            return;
        RectTransform infoRect = slot.Info.rectTransform;
        float infoW = slot.Info.preferredWidth;
        if (infoW < 36f)
            infoW = 36f;
        infoRect.sizeDelta = new Vector2(infoW, 30f);
        if (slot.Stock == null)
            return;
        const float gap = 8f;
        RectTransform stockRect = slot.Stock.rectTransform;
        float stockLeft = infoRect.anchoredPosition.x + infoW + gap;
        stockRect.offsetMin = new Vector2(stockLeft, -30f);
        stockRect.offsetMax = new Vector2(-2f, 0f);
    }

    void PaintExpGaugeVisual(Slider gauge, Image flash, LevelGaugeMotion.Sample sample)
    {
        if (gauge == null)
            return;
        if (flash == null)
            flash = FindGaugeFlash(gauge);
        float amount = sample.Edge;
        if (amount < 0f)
            amount = 0f;
        if (amount > 1f)
            amount = 1f;
        gauge.SetValueWithoutNotify(amount);
        Image fill = FindGaugeFill(gauge);
        float bulge = LevelGaugeMotion.Bulge(sample.Flash);
        RectTransform track = gauge.GetComponent<RectTransform>();
        if (track != null)
        {
            if (bulge > 0.001f)
            {
                float scale = 1f + LevelGaugeMotion.FlashBulge * bulge;
                track.localScale = new Vector3(scale, 1f + LevelGaugeMotion.FlashBulge * 0.7f * bulge, 1f);
            }
            else
                track.localScale = Vector3.one;
        }
        if (fill != null)
            fill.color = Color.Lerp(ExpGaugeFillColor, ExpGaugeFlashColor, bulge);
        if (flash != null)
        {
            flash.enabled = bulge > 0.02f;
            flash.color = new Color(ExpGaugeFlashColor.r, ExpGaugeFlashColor.g, ExpGaugeFlashColor.b, 0.38f * bulge);
        }
    }

    void ResetExpGaugeFx(Slider gauge, Image flash)
    {
        if (gauge != null)
        {
            RectTransform track = gauge.GetComponent<RectTransform>();
            if (track != null)
                track.localScale = Vector3.one;
            Image fill = FindGaugeFill(gauge);
            if (fill != null)
                fill.color = ExpGaugeFillColor;
        }
        if (flash != null)
        {
            flash.enabled = false;
            flash.color = new Color(ExpGaugeFlashColor.r, ExpGaugeFlashColor.g, ExpGaugeFlashColor.b, 0f);
        }
    }

    void SpawnExpBurst(Transform parent, float bitSize, float distance)
    {
        if (parent == null)
            return;
        ExpBurstFx burst = new ExpBurstFx();
        burst.Bits = new Image[ExpBurstCount];
        burst.Rts = new RectTransform[ExpBurstCount];
        burst.Dirs = new Vector2[ExpBurstCount];
        burst.Elapsed = 0f;
        burst.Distance = distance;
        burst.BitSize = bitSize;
        Sprite disc = MessageImages.Circle();
        for (int i = 0; i < ExpBurstCount; i++)
        {
            float angle = i * (Mathf.PI * 0.5f);
            burst.Dirs[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Image bit = CreateImage("ExpBurst" + i.ToString(), parent, Color.white);
            bit.sprite = disc;
            bit.raycastTarget = false;
            bit.preserveAspect = true;
            RectTransform rt = bit.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(bitSize, bitSize);
            rt.SetAsLastSibling();
            burst.Bits[i] = bit;
            burst.Rts[i] = rt;
        }
        _expBursts.Add(burst);
    }

    void TickExpBursts(float step)
    {
        if (_expBursts.Count == 0)
            return;
        for (int i = _expBursts.Count - 1; i >= 0; i--)
        {
            ExpBurstFx burst = _expBursts[i];
            if (burst == null || burst.Bits == null)
            {
                _expBursts.RemoveAt(i);
                continue;
            }
            burst.Elapsed += step;
            float u = ExpBurstSeconds <= 0f ? 1f : burst.Elapsed / ExpBurstSeconds;
            if (u < 0f)
                u = 0f;
            if (u > 1f)
                u = 1f;
            float travel = 1f - (1f - u) * (1f - u);
            float alpha = 1f - u;
            float scale = Mathf.Lerp(1f, 0.35f, u);
            for (int j = 0; j < burst.Bits.Length; j++)
            {
                Image bit = burst.Bits[j];
                RectTransform rt = burst.Rts != null && j < burst.Rts.Length ? burst.Rts[j] : null;
                if (bit == null || rt == null)
                    continue;
                rt.anchoredPosition = burst.Dirs[j] * (burst.Distance * travel);
                rt.localScale = new Vector3(scale, scale, 1f);
                bit.color = new Color(1f, 1f, 1f, alpha);
            }
            if (u >= 1f)
            {
                DestroyExpBurst(burst);
                _expBursts.RemoveAt(i);
            }
        }
    }

    void ClearExpBursts()
    {
        for (int i = 0; i < _expBursts.Count; i++)
            DestroyExpBurst(_expBursts[i]);
        _expBursts.Clear();
    }

    static void DestroyExpBurst(ExpBurstFx burst)
    {
        if (burst == null || burst.Bits == null)
            return;
        for (int i = 0; i < burst.Bits.Length; i++)
        {
            if (burst.Bits[i] != null)
                UnityEngine.Object.Destroy(burst.Bits[i].gameObject);
        }
    }

    ExpLevelMotion FindExpLevelMotion(uint characterId)
    {
        for (int i = 0; i < _expLevelMotions.Count; i++)
        {
            ExpLevelMotion motion = _expLevelMotions[i];
            if (motion != null && motion.CharacterId == characterId)
                return motion;
        }
        return null;
    }

    BattleUnit FindLivingAllyByCharacter(uint characterId)
    {
        if (characterId == 0)
            return null;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit != null && unit.IsAlly && unit.IsLiving() && unit.CharacterId == characterId)
                return unit;
        }
        return null;
    }

    Slider FindAllyCellExp(uint characterId)
    {
        BattleUnit unit = FindLivingAllyByCharacter(characterId);
        CellView cell = unit != null ? CellOf(unit) : null;
        return cell != null ? cell.Exp : null;
    }

    Image FindAllyCellExpFlash(uint characterId)
    {
        BattleUnit unit = FindLivingAllyByCharacter(characterId);
        CellView cell = unit != null ? CellOf(unit) : null;
        return cell != null ? cell.ExpFlash : null;
    }

    FrontSlot FindFrontExpSlot(uint characterId)
    {
        if (characterId == 0 || _frontSlots == null)
            return null;
        for (int i = 0; i < _frontUnits.Count && i < _frontSlots.Length; i++)
        {
            BattleUnit unit = _frontUnits[i];
            if (unit != null && unit.CharacterId == characterId)
                return _frontSlots[i];
        }
        return null;
    }

    void ClearDropCue()
    {
        _cuePixels = false;
        _cueWalk = false;
        _cueR = 0;
        _cueG = 0;
        _cueB = 0;
        _cuePixelCount = 0;
        _cueItem = false;
        _cueItemId = 0;
    }

    const float PixelSize = 16f;
    const int PixelVisualMax = 5;

    // 仲間になった敵は左へてくてく歩き、落ちたピクセルはその色の四角が3回跳ねて消える。
    void GrantCharacterDrops(uint characterId)
    {
        if (_stageContent == null || _production == null || characterId == 0)
            return;
        var got = new List<int>();
        _stageContent.RollCharacterDrops(_production.GetActiveBattleFloor(), characterId, new SystemBattleRandom(), got);
        for (int i = 0; i < got.Count; i++)
        {
            _production.AddBattleItem(got[i], 1);
            AddLog(BattleLogFormat.Drop(ItemIds.DisplayName(got[i]) + " を入手"));
            _cueItem = true;
            _cueItemId = got[i];
        }
    }

    IEnumerator PlayDefeatDrops(BattleUnit enemy)
    {
        CellView cell = CellOf(enemy);
        if (cell == null || cell.Image == null)
            yield break;

        Vector2 origin = cell.Home;
        float walkTime = ScaledSeconds(0.95f);
        float bounceTime = ScaledSeconds(0.7f);
        Image walker = null;
        if (_cueWalk && cell.Portrait != null && cell.Portrait.sprite != null)
        {
            walker = CreateImage("DropWalker", _root.transform, Color.white);
            walker.sprite = cell.Portrait.sprite;
            walker.preserveAspect = true;
            walker.raycastTarget = false;
            PlaceRect(walker.rectTransform, origin.x, origin.y, 70f, 70f);
            float sx = -1f;
            CharacterClass walked = _production != null ? _production.GetCharacter(enemy.CharacterId) : null;
            if (walked != null && walked.NoEnemyFlip)
                sx = 1f;
            walker.rectTransform.localScale = new Vector3(sx, 1f, 1f);
            walker.transform.SetAsLastSibling();
            RememberDrop(walker.gameObject, walkTime);
            SetPortrait(cell, null);
            SetMetersVisible(cell, false, false);
            RestoreCell(cell);
        }

        int pixelCount = 0;
        Image[] pixels = null;
        float[] drift = null;
        if (_cuePixels && _cuePixelCount > 0)
        {
            pixelCount = _cuePixelCount > PixelVisualMax ? PixelVisualMax : (int)_cuePixelCount;
            if (pixelCount < 1)
                pixelCount = 1;
            pixels = new Image[pixelCount];
            drift = new float[pixelCount];
            Color color = new Color(_cueR / 255f, _cueG / 255f, _cueB / 255f, 1f);
            for (int i = 0; i < pixelCount; i++)
            {
                Image frame = CreateImage("DropPixel", _root.transform, Color.white);
                frame.raycastTarget = false;
                PlaceRect(frame.rectTransform, origin.x, origin.y, PixelSize, PixelSize);
                Image fill = CreateImage("Fill", frame.transform, color);
                fill.raycastTarget = false;
                Stretch(fill.rectTransform);
                fill.rectTransform.offsetMin = new Vector2(2f, 2f);
                fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
                frame.transform.SetAsLastSibling();
                pixels[i] = frame;
                drift[i] = (i - (pixelCount - 1) * 0.5f) * 18f;
                RememberDrop(frame.gameObject, bounceTime);
            }
        }

        Image item = null;
        int itemHops = 3;
        Vector2 feet = DropAnchor(new Vector2(origin.x, origin.y - 35f));
        float itemTime = 0f;
        if (_cueItem)
        {
            item = CreateDropItem(_cueItemId, feet);
            if (item != null)
            {
                itemHops = ItemHopCount(_cueItemId);
                itemTime = ItemHopDuration() + ItemSuckDuration();
                RememberDrop(item.gameObject, itemTime + 0.4f);
            }
        }

        float total = 0f;
        if (walker != null)
            total = walkTime;
        if (pixels != null && bounceTime > total)
            total = bounceTime;
        if (item != null && itemTime > total)
            total = itemTime;

        float elapsed = 0f;
        while (elapsed < total && !_stop)
        {
            elapsed += Time.deltaTime;
            if (walker != null)
            {
                float u = elapsed / walkTime;
                if (u > 1f)
                    u = 1f;
                float x = Mathf.Lerp(origin.x, OffscreenLeft(), u);
                float step = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f)) * 6f;
                walker.rectTransform.anchoredPosition = new Vector2(x, origin.y + step);
            }
            if (pixels != null)
            {
                float u = elapsed / bounceTime;
                if (u > 1f)
                    u = 1f;
                float height = PixelBounce(u);
                for (int i = 0; i < pixelCount; i++)
                {
                    if (pixels[i] == null)
                        continue;
                    float x = origin.x + drift[i] * u;
                    pixels[i].rectTransform.anchoredPosition = new Vector2(x, origin.y + height);
                }
            }
            if (item != null)
                PlaceItemFlight(item, feet, elapsed, ItemHopDuration(), ItemSuckDuration(), itemHops);
            yield return null;
        }

        ClearDropVisuals();
    }

    IEnumerator PlayFloorItemDrops(List<int> itemIds)
    {
        if (itemIds == null || itemIds.Count == 0 || _root == null)
            yield break;
        Vector2 home = _itemDropHomeSet ? _itemDropHome : EnemySideHome();
        Vector2 feet = DropAnchor(new Vector2(home.x, home.y - 35f));
        var icons = new List<Image>();
        var hops = new List<int>();
        for (int i = 0; i < itemIds.Count; i++)
        {
            Image icon = CreateDropItem(itemIds[i], feet);
            if (icon == null)
                continue;
            icons.Add(icon);
            hops.Add(ItemHopCount(itemIds[i]));
        }
        if (icons.Count == 0)
            yield break;

        float hop = ItemHopDuration();
        float suck = ItemSuckDuration();
        float flight = hop + suck;
        float stagger = hop * 0.16f;
        float total = flight + stagger * (icons.Count - 1);
        float elapsed = 0f;
        while (elapsed < total && !_stop)
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < icons.Count; i++)
            {
                if (icons[i] == null)
                    continue;
                float local = elapsed - stagger * i;
                PlaceItemFlight(icons[i], feet, local, hop, suck, hops[i]);
            }
            yield return null;
        }
        for (int i = 0; i < icons.Count; i++)
        {
            if (icons[i] != null)
                Destroy(icons[i].gameObject);
        }
    }

    Image CreateDropItem(int itemId, Vector2 feet)
    {
        Sprite sprite = ItemImages.SpriteOf(itemId);
        if (sprite == null || _root == null)
            return null;
        Transform parent = _questOverlay != null ? _questOverlay : _root.transform;
        Image icon = CreateImage("DropItem", parent, Color.white);
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        PlaceRect(icon.rectTransform, feet.x, feet.y, 48f, 48f);
        icon.rectTransform.localScale = new Vector3(0.2f, 0.2f, 1f);
        icon.transform.SetAsLastSibling();
        return icon;
    }

    Vector2 EnemySideHome()
    {
        if (_enemies != null && _config != null)
        {
            int mid = (_config.FormationSize + 1) / 2;
            if (mid >= 1 && mid <= _config.FormationSize)
            {
                CellView view = _enemies[mid, mid];
                if (view != null)
                    return view.Home;
            }
        }
        return new Vector2(170f, -14f);
    }

    float ItemHopDuration()
    {
        float duration = ScaledSeconds(0.92f);
        if (duration < 0.24f)
            duration = 0.24f;
        return duration;
    }

    float ItemSuckDuration()
    {
        float duration = ScaledSeconds(0.42f);
        if (duration < 0.18f)
            duration = 0.18f;
        return duration;
    }

    const float ItemHopTravel = 112f;
    Coroutine _itemPulse;

    // 跳ねたあと、アイテム一覧ボタンへ縮みながら入って消える。
    void PlaceItemFlight(Image icon, Vector2 feet, float elapsed, float hopTime, float suckTime, int hops)
    {
        if (icon == null)
            return;
        if (elapsed < hopTime)
        {
            PlaceItemHop(icon, feet, hopTime <= 0f ? 1f : elapsed / hopTime, hops);
            return;
        }
        float u = suckTime <= 0f ? 1f : (elapsed - hopTime) / suckTime;
        bool arrived = u >= 1f;
        if (u > 1f)
            u = 1f;
        PlaceItemSuck(icon, feet + new Vector2(ItemHopTravel, 0f), ItemPocket(), u);
        if (arrived && icon.gameObject.activeSelf)
        {
            icon.gameObject.SetActive(false);
            NudgeItemButton();
        }
    }

    static void PlaceItemSuck(Image icon, Vector2 from, Vector2 pocket, float u)
    {
        if (icon == null)
            return;
        if (u < 0f)
            u = 0f;
        if (u > 1f)
            u = 1f;
        float move = u * u;
        Vector2 pos = Vector2.Lerp(from, pocket, move);
        pos.y += Mathf.Sin(u * Mathf.PI) * 28f;
        float scale = Mathf.Lerp(0.84f, 0.16f, move);
        icon.rectTransform.anchoredPosition = pos;
        icon.rectTransform.localScale = new Vector3(scale, scale, 1f);
        icon.color = Color.white;
    }

    Vector2 DropAnchor(Vector2 panelPoint)
    {
        if (_root == null)
            return panelPoint;
        RectTransform panel = _root.GetComponent<RectTransform>();
        Transform parent = _questOverlay != null ? _questOverlay : _root.transform;
        RectTransform space = parent as RectTransform;
        if (panel == null || space == null || space == panel)
            return panelPoint;
        Vector2 anchor = new Vector2(
            (0.5f - panel.pivot.x) * panel.rect.width,
            (0.5f - panel.pivot.y) * panel.rect.height);
        Vector3 world = panel.TransformPoint(new Vector3(anchor.x + panelPoint.x, anchor.y + panelPoint.y, 0f));
        return AnchoredFromWorld(space, world);
    }

    Vector2 ItemPocket()
    {
        RectTransform space = (_questOverlay != null ? _questOverlay : _root.transform) as RectTransform;
        RectTransform button = _questOverlay != null ? _questOverlay.Find("ButtonItemList") as RectTransform : null;
        if (space == null || button == null)
            return new Vector2(430f, -220f);
        return AnchoredFromWorld(space, button.TransformPoint(button.rect.center));
    }

    static Vector2 AnchoredFromWorld(RectTransform space, Vector3 world)
    {
        Vector3 local = space.InverseTransformPoint(world);
        Vector2 anchor = new Vector2(
            (0.5f - space.pivot.x) * space.rect.width,
            (0.5f - space.pivot.y) * space.rect.height);
        return new Vector2(local.x - anchor.x, local.y - anchor.y);
    }

    void NudgeItemButton()
    {
        if (_itemPulse != null)
            StopCoroutine(_itemPulse);
        _itemPulse = StartCoroutine(PulseItemButton());
    }

    IEnumerator PulseItemButton()
    {
        RectTransform button = _questOverlay != null ? _questOverlay.Find("ButtonItemList") as RectTransform : null;
        if (button == null)
            yield break;
        float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = elapsed / duration;
            if (u > 1f)
                u = 1f;
            float scale = 1f + Mathf.Sin(u * Mathf.PI) * 0.14f;
            if (button != null)
                button.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        if (button != null)
            button.localScale = Vector3.one;
        _itemPulse = null;
    }

    static int ItemHopCount(int itemId)
    {
        return (itemId / 8) % 2 == 0 ? 3 : 2;
    }

    static void PlaceItemHop(Image icon, Vector2 feet, float u, int hops)
    {
        if (icon == null)
            return;
        if (u < 0f)
        {
            icon.rectTransform.localScale = new Vector3(0.2f, 0.2f, 1f);
            icon.rectTransform.anchoredPosition = feet;
            return;
        }
        if (u > 1f)
            u = 1f;
        float along;
        float rise;
        float scale;
        float alpha;
        SampleItemHop(u, hops, out along, out rise, out scale, out alpha);
        icon.rectTransform.anchoredPosition = new Vector2(feet.x + along, feet.y + rise);
        icon.rectTransform.localScale = new Vector3(scale, scale, 1f);
        Color color = Color.white;
        color.a = alpha;
        icon.color = color;
    }

    // 足元から右へ、2回か3回跳ねて着地する。収納はそのあと。
    static void SampleItemHop(float u, int hops, out float along, out float rise, out float scale, out float alpha)
    {
        if (hops < 2)
            hops = 2;
        if (hops > 3)
            hops = 3;
        float[] share = hops == 2 ? new float[] { 0.56f, 0.44f } : new float[] { 0.40f, 0.33f, 0.27f };
        float[] height = hops == 2 ? new float[] { 72f, 30f } : new float[] { 70f, 36f, 16f };
        float[] endX = hops == 2 ? new float[] { 0.64f, 1f } : new float[] { 0.46f, 0.78f, 1f };
        const float travel = ItemHopTravel;
        float start = 0f;
        float prevX = 0f;
        along = 0f;
        rise = 0f;
        scale = 1f;
        alpha = 1f;
        for (int i = 0; i < hops; i++)
        {
            float end = start + share[i];
            if (u > end && i < hops - 1)
            {
                prevX = endX[i];
                start = end;
                continue;
            }
            float local = share[i] <= 0f ? 1f : (u - start) / share[i];
            if (local < 0f)
                local = 0f;
            if (local > 1f)
                local = 1f;
            float move = local * local * (3f - 2f * local);
            along = Mathf.Lerp(prevX, endX[i], move) * travel;
            rise = Mathf.Sin(local * Mathf.PI) * height[i];
            scale = 1f;
            if (i == 0 && local < 0.22f)
                scale = Mathf.Lerp(0.2f, 1.18f, local / 0.22f);
            else if (i == 0 && local < 0.36f)
                scale = Mathf.Lerp(1.18f, 1f, (local - 0.22f) / 0.14f);
            if (local > 0.84f)
            {
                float land = (local - 0.84f) / 0.16f;
                float squash = Mathf.Lerp(1f, 0.84f, land);
                if (scale > squash)
                    scale = squash;
            }
            return;
        }
    }

    sealed class BattleDrop
    {
        public GameObject Object;
        public float DieAt;
    }

    readonly List<BattleDrop> _battleDrops = new List<BattleDrop>();

    void RememberDrop(GameObject obj, float life)
    {
        if (obj == null)
            return;
        if (life < 0.05f)
            life = 0.05f;
        _battleDrops.Add(new BattleDrop { Object = obj, DieAt = Time.time + life });
    }

    void TickDrops()
    {
        float now = Time.time;
        for (int i = _battleDrops.Count - 1; i >= 0; i--)
        {
            BattleDrop drop = _battleDrops[i];
            if (drop.Object == null || now >= drop.DieAt)
            {
                if (drop.Object != null)
                    Destroy(drop.Object);
                _battleDrops.RemoveAt(i);
            }
        }
    }

    void ClearDropVisuals()
    {
        for (int i = _battleDrops.Count - 1; i >= 0; i--)
        {
            if (_battleDrops[i].Object != null)
                Destroy(_battleDrops[i].Object);
        }
        _battleDrops.Clear();
        if (_root == null)
            return;
        for (int i = _root.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = _root.transform.GetChild(i);
            if (child.name == "DropPixel" || child.name == "DropWalker" || child.name == "DropItem")
                Destroy(child.gameObject);
        }
    }

    // 1回目が高く、3回目で着地して高さが0になる。
    static float PixelBounce(float u)
    {
        float[] share = { 0.42f, 0.33f, 0.25f };
        float[] height = { 46f, 24f, 10f };
        float start = 0f;
        for (int i = 0; i < 3; i++)
        {
            float end = start + share[i];
            if (u <= end || i == 2)
            {
                float local = (u - start) / share[i];
                if (local < 0f)
                    local = 0f;
                if (local > 1f)
                    local = 1f;
                return Mathf.Sin(local * Mathf.PI) * height[i];
            }
            start = end;
        }
        return 0f;
    }

    const float MarchHop = 12f;
    const int MarchBounces = 4;

    float MarchDuration()
    {
        return ScaledSeconds(0.8f);
    }

    float OffscreenLeft()
    {
        float half = 540f;
        if (_root != null)
        {
            RectTransform rect = _root.GetComponent<RectTransform>();
            if (rect != null && rect.rect.width > 10f)
                half = rect.rect.width * 0.5f;
        }
        return -half - 90f;
    }

    List<CellView> LivingAllyCells()
    {
        var list = new List<CellView>();
        if (_allies == null || _config == null)
            return list;
        int size = _config.FormationSize;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                if (FindLiving(true, x, y) == null || _allies[x, y] == null || _allies[x, y].Image == null)
                    continue;
                list.Add(_allies[x, y]);
            }
        }
        return list;
    }

    float AllyMarchShift(List<CellView> cells)
    {
        float minX = 0f;
        bool found = false;
        for (int i = 0; i < cells.Count; i++)
        {
            if (!found || cells[i].Home.x < minX)
            {
                minX = cells[i].Home.x;
                found = true;
            }
        }
        if (!found)
            return 0f;
        return OffscreenLeft() - minX;
    }

    void ParkAlliesOffscreen()
    {
        List<CellView> cells = LivingAllyCells();
        float shift = AllyMarchShift(cells);
        for (int i = 0; i < cells.Count; i++)
            cells[i].Image.rectTransform.anchoredPosition = cells[i].Home + new Vector2(shift, 0f);
    }

    // 味方だけ、隊列を保ったまま左端から跳ねて入る。出るときは同じ動きで左へ消える。
    IEnumerator MarchAllies(bool enter)
    {
        List<CellView> cells = LivingAllyCells();
        if (cells.Count == 0)
            yield break;

        float shift = AllyMarchShift(cells);
        var from = new Vector2[cells.Count];
        var to = new Vector2[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            Vector2 outside = cells[i].Home + new Vector2(shift, 0f);
            if (enter)
            {
                from[i] = outside;
                to[i] = cells[i].Home;
                cells[i].Image.rectTransform.anchoredPosition = outside;
            }
            else
            {
                from[i] = cells[i].Image.rectTransform.anchoredPosition;
                to[i] = outside;
            }
        }

        float duration = MarchDuration();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (enter && _stop)
            {
                for (int i = 0; i < cells.Count; i++)
                    NudgePortrait(cells[i], Vector2.zero);
                yield break;
            }
            elapsed += Time.deltaTime;
            float u = elapsed / duration;
            if (u > 1f)
                u = 1f;
            float move = Mathf.SmoothStep(0f, 1f, u);
            float hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * MarchBounces)) * MarchHop;
            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i].Image == null)
                    continue;
                Vector2 pos = Vector2.Lerp(from[i], to[i], move);
                cells[i].Image.rectTransform.anchoredPosition = pos;
                NudgePortrait(cells[i], new Vector2(0f, hop));
            }
            yield return null;
        }

        if (enter && !_stop)
        {
            for (int i = 0; i < cells.Count; i++)
                RestoreCell(cells[i]);
        }
    }

    void HideAllyCells()
    {
        _alliesVisible = false;
        if (_allies == null || _config == null)
            return;
        int size = _config.FormationSize;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                CellView view = _allies[x, y];
                if (view == null || view.Image == null)
                    continue;
                view.Image.sprite = null;
                SetPortrait(view, null);
                SetMetersVisible(view, false, false);
                RestoreCell(view);
            }
        }
    }

    CellView CellOf(BattleUnit unit)
    {
        if (unit == null || _config == null)
            return null;
        CellView[,] cells = unit.IsAlly ? _allies : _enemies;
        if (cells == null)
            return null;
        if (unit.X < 1 || unit.Y < 1 || unit.X > _config.FormationSize || unit.Y > _config.FormationSize)
            return null;
        return cells[unit.X, unit.Y];
    }

    static void RestoreCell(CellView view)
    {
        if (view == null || view.Image == null)
            return;
        view.Image.rectTransform.anchoredPosition = view.Home;
        NudgePortrait(view, Vector2.zero);
    }

    static void NudgePortrait(CellView view, Vector2 offset)
    {
        if (view == null || view.Portrait == null)
            return;
        view.Portrait.rectTransform.anchoredPosition = offset;
    }

    static void SetPortrait(CellView view, Sprite sprite)
    {
        if (view == null || view.Image == null)
            return;
        view.Image.sprite = null;
        bool show = sprite != null;
        view.Image.color = show ? new Color(0f, 0f, 0f, 0f) : EmptyCellColor;
        if (view.Portrait == null)
            return;
        view.Portrait.sprite = sprite;
        view.Portrait.color = Color.white;
        view.Portrait.gameObject.SetActive(show);
    }

    void ApplyEnemyPortraitFlip(CellView view, BattleUnit unit)
    {
        if (view == null || view.Portrait == null || unit == null || unit.IsAlly)
            return;
        float sx = -1f;
        CharacterClass character = _production != null ? _production.GetCharacter(unit.CharacterId) : null;
        if (character != null && character.NoEnemyFlip)
            sx = 1f;
        view.Portrait.rectTransform.localScale = new Vector3(sx, 1f, 1f);
    }

    void PushFast()
    {
        if (_screenIdleSpeed)
            return;
        if (_production == null || !_production.IsMainFeatureOpen(MainFeature.BattleSpeed))
            return;
        int cap = SpeedCap();
        int next = _battleSpeed < 2 ? 2 : _battleSpeed * 2;
        if (next > cap || (next != 2 && next != 4 && next != 8 && next != 16))
            next = 1;
        _battleSpeed = next;
        ApplySpeedButton();
        if (_production != null)
        {
            _production.SetBattleSpeed(_battleSpeed);
            _production.MarkBattleSpeedTouched();
            _production.SaveGame();
        }
        TickSpeedHint();
    }

    // 放置ポップアップを出しているあいだ、バトル進行を通常速度にする。セーブ上の倍率は変えない
    public void HoldSpeedForScreenIdle()
    {
        if (_screenIdleSpeed)
            return;
        _screenIdleSpeed = true;
        ApplySpeedButton();
    }

    public void ReleaseSpeedFromScreenIdle()
    {
        if (!_screenIdleSpeed)
            return;
        _screenIdleSpeed = false;
        ApplySpeedButton();
    }

    public void ApplySavedSpeed(int speed)
    {
        int cap = SpeedCap();
        if ((speed == 2 || speed == 4 || speed == 8 || speed == 16) && speed <= cap)
            _battleSpeed = speed;
        else if (speed > cap && cap >= 2)
            _battleSpeed = cap;
        else
            _battleSpeed = 1;
        ApplySpeedButton();
    }

    public void RefreshFeatureLocks()
    {
        ApplySpeedButton();
    }

    void ApplySpeedButton()
    {
        if (_fastButton == null)
            return;
        bool open = _production != null && _production.IsMainFeatureOpen(MainFeature.BattleSpeed);
        _fastButton.interactable = open;
        Image image = _fastButton.GetComponent<Image>();
        if (image != null)
            image.color = open ? new Color(0.25f, 0.45f, 0.75f, 1f) : new Color(0.45f, 0.45f, 0.45f, 1f);
        Transform labelObject = _fastButton.transform.Find("Text");
        Text label = labelObject != null ? labelObject.GetComponent<Text>() : null;
        if (label == null)
            return;
        label.color = open ? Color.white : new Color(0.62f, 0.62f, 0.62f, 1f);
        int shown = _screenIdleSpeed ? 1 : _battleSpeed;
        if (shown == 2)
            label.text = "2倍";
        else if (shown == 4)
            label.text = "4倍";
        else if (shown == 8)
            label.text = "8倍";
        else if (shown == 16)
            label.text = "16倍";
        else
            label.text = "通常";
    }

    public bool RequestWithdraw()
    {
        if (!_running)
            return false;
        _stop = true;
        BreakRush();
        return true;
    }

    // 別ステージへ出撃し直すとき、撤退の完了を待たずに戦闘だけ止める。編成の解除は呼び出し元が行う。
    public void EndRunningBattle()
    {
        if (!_running && !_stop)
            return;
        StopAllCoroutines();
        ClearDropVisuals();
        _running = false;
        _stop = false;
        _battleStageIndex = 0;
        _stageContent = null;
        if (_production != null)
            _production.SyncAllyLivesFromBattle(_units);
        _units.Clear();
        DrawSide(_allies, true);
        DrawSide(_enemies, false);
        ShowIdle();
        Hide();
        if (_production != null)
            _production.RefreshBattleStandby();
    }

    void PushWithdraw()
    {
        RequestWithdraw();
    }

    void AddLog(string line)
    {
        if (string.IsNullOrEmpty(line))
            return;
        _logs.Add(line);
        while (_logs.Count > 8)
            _logs.RemoveAt(0);
        if (_logText != null)
            _logText.text = string.Join("\n", _logs.ToArray());
    }

    public void RefreshStageTitle()
    {
        if (_header == null || _production == null || !_running)
            return;
        int stageIndex = _battleStageIndex != 0 ? _battleStageIndex : _production.GetActiveBattleStage();
        if (stageIndex == 0)
            return;
        SharedStageRecord shared = stageIndex == Constants.BATTLE_STAGE_SHARED ? ShareStageLibrary.ActiveStage() : null;
        string stageName = shared != null
            ? (string.IsNullOrEmpty(shared.Name) ? shared.AuthorName : shared.Name)
            : ControllerBattleStageClass.GetStageName(stageIndex);
        SetStageTitle(stageName, _production.GetActiveBattleFloor(), _production.GetActiveBattleFloorFrom(), _production.GetActiveBattleFloorTo());
    }

    string FormatStageTitle(string stageName, int floor, int floorFrom, int floorTo)
    {
        return stageName + "  " + floor.ToString() + "階  （" + floorFrom.ToString() + "〜" + floorTo.ToString() + "）";
    }

    void SetStageTitle(string stageName, int floor, int floorFrom, int floorTo)
    {
        if (_header == null)
            return;
        _header.text = FormatStageTitle(stageName, floor, floorFrom, floorTo);
        PlaceRepeatMark();
    }

    // 見出しのフォントは絵文字を描けない。文字に混ぜると空白のまま幅を取り、ステージ名がずれる。
    void PlaceRepeatMark()
    {
        bool on = _running && _production != null && _production.IsBattleRepeatOn();
        if (!on)
        {
            if (_repeatMark != null)
                _repeatMark.gameObject.SetActive(false);
            return;
        }
        if (_header == null)
            return;
        if (_repeatMark == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("RepeatMark");
            if (texture == null)
                return;
            GameObject obj = new GameObject("ImageBattleRepeatMark");
            obj.transform.SetParent(_header.transform, false);
            RawImage image = obj.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            image.color = Color.white;
            // 余白を除いた矢印の範囲。画像の上からの位置を、下原点のUVにしている。
            const float tex = 1024f;
            image.uvRect = new Rect(50f / tex, (tex - 1000f) / tex, 924f / tex, 950f / tex);
            _repeatMark = image;
        }
        _repeatMark.gameObject.SetActive(true);
        float textWidth = _header.preferredWidth;
        if (textWidth < 8f)
            textWidth = _header.fontSize * Mathf.Max(1, _header.text.Length) * 0.55f;
        float size = _header.fontSize * 0.75f;
        RectTransform mark = _repeatMark.rectTransform;
        mark.anchorMin = new Vector2(0.5f, 0.5f);
        mark.anchorMax = new Vector2(0.5f, 0.5f);
        mark.pivot = new Vector2(1f, 0.5f);
        mark.sizeDelta = new Vector2(size * (924f / 950f), size);
        mark.anchoredPosition = new Vector2(-textWidth * 0.5f - 4f, 0f);
    }

    void Refresh(string stageName, int floor, int floorFrom, int floorTo)
    {
        SetStageTitle(stageName, floor, floorFrom, floorTo);
        SetHeaderProgress(floor);
        if (_resource != null)
            _resource.text = _production.GetRgbText();
        if (_questBoard != null)
            _questBoard.Refresh();
        RefreshQuestBanner();
        DrawSide(_allies, true);
        DrawSide(_enemies, false);
        if (_production != null)
            ShowBattlePeople(_production.GetActiveBattlePartySet());
        PaintFrontStatus();
    }

    void DrawSide(CellView[,] cells, bool ally)
    {
        if (cells == null)
            return;
        int size = _config.FormationSize;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                CellView view = cells[x, y];
                if (view == null)
                    continue;
                BattleUnit unit = FindLiving(ally, x, y);
                if (ally && !_alliesVisible)
                    unit = null;
                if (unit == null)
                {
                    SetPortrait(view, null);
                    SetMetersVisible(view, false, false);
                    continue;
                }

                SetPortrait(view, SpriteOf(unit.CharacterId));
                ApplyEnemyPortraitFlip(view, unit);
                bool showExp = unit.IsAlly;
                SetMetersVisible(view, true, showExp);
                LayoutMeters(view, showExp);
                SetGauge(view.Hp, unit.Hp, unit.HpMax);
                PaintHpWarn(view.Hp, unit.Hp, unit.HpMax);
                if (showExp)
                    PaintAllyExpCell(view, unit);
                else
                    view.Lives.text = BattleCellLabel(unit);
            }
        }
    }

    string BattleCellLabel(BattleUnit unit)
    {
        return BattleCellLabel(unit, -1);
    }

    string BattleCellLabel(BattleUnit unit, int levelOverride)
    {
        int level = levelOverride;
        if (level < 1)
        {
            level = unit.Level;
            if (unit.IsAlly && _production != null)
            {
                CharacterClass character = _production.GetCharacter(unit.CharacterId);
                if (character != null && character.ID == unit.CharacterId)
                    level = character.Level > int.MaxValue ? int.MaxValue : (int)character.Level;
            }
        }
        if (level < 1)
            level = 1;
        string body = "Lv " + UiNumber.Format(level);
        if (!unit.IsAlly)
            return body;

        long cap = _config != null ? _config.MaxLevel : 0;
        string levelText = UiNumber.LevelText(body, level, cap);
        int lives = unit.Lives;
        if (lives < 0)
            lives = 0;
        return levelText + " / " + UiNumber.Format(lives);
    }

    BattleUnit FindLiving(bool ally, int x, int y)
    {
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit.IsAlly == ally && unit.X == x && unit.Y == y && unit.IsLiving())
                return unit;
        }
        return null;
    }

    public void InvalidatePortrait(uint characterId)
    {
        if (characterId == 0)
            return;
        Sprite cached;
        if (_sprites.TryGetValue(characterId, out cached) && cached != null)
            ControllerProduction.DestroyRuntime(cached);
        _sprites.Remove(characterId);
        _spriteTex.Remove(characterId);
        if (_items != null)
            _items.InvalidatePortrait(characterId);
    }

    Sprite SpriteOf(uint characterId)
    {
        CharacterClass character = _production.GetCharacter(characterId);
        Texture2D tex = character != null ? character.ImageTexture2D : null;
        if (tex == null)
            return Resources.Load<Sprite>("NoImageSprite");

        int texId = tex.GetInstanceID();
        Sprite cached;
        int cachedTex;
        if (_spriteTex.TryGetValue(characterId, out cachedTex) && cachedTex == texId
            && _sprites.TryGetValue(characterId, out cached) && cached != null)
            return cached;
        InvalidatePortrait(characterId);

        tex.filterMode = FilterMode.Point;
        int size = character.Size > 0 ? character.Size : tex.width;
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        ControllerProduction.MarkRuntime(sprite);
        _sprites[characterId] = sprite;
        _spriteTex[characterId] = texId;
        return sprite;
    }

    public void Show()
    {
        if (_root != null)
            _root.SetActive(true);
        RefreshCharmIcon();
    }

    public void ApplyStageBackground(int stageIndex)
    {
        if (_root == null)
            _root = GameObject.Find("PanelBattle");
        if (_root == null)
            return;
        Image image = _root.GetComponent<Image>();
        if (image == null)
            return;
        if (!_fieldStored)
        {
            _fieldSprite = image.sprite;
            _fieldType = image.type;
            _fieldStored = true;
        }

        string sharedBackground = stageIndex == Constants.BATTLE_STAGE_SHARED ? "gallery" : null;
        if (stageIndex == _shownStageIndex && sharedBackground == _shownSharedBackground)
            return;

        Sprite sprite = stageIndex == Constants.BATTLE_STAGE_SHARED
            ? BattleStageCatalog.BackgroundByName("gallery")
            : BattleStageCatalog.BackgroundSprite(stageIndex);
        int previous = _shownStageIndex;
        bool wipe = previous > 0 && stageIndex > 0 && sprite != null;
        if (_stageWiping)
            FinishStageWipe();
        _shownStageIndex = stageIndex;
        _shownSharedBackground = sharedBackground;
        if (!wipe)
        {
            HideStageWipe();
            PaintStageImage(image, sprite);
            return;
        }

        PlayStageWipe(image, sprite, stageIndex > previous);
    }

    void Update()
    {
        TickMessageShake();
        TickSpeedHint();
        TickSpeedUnlock();
        PaintExpBoostRemain();
        TickChallengeTimer();
        TickRushTimer();
        TickDrops();
        TickQuestBannerMarquee();
        TickExpLevelMotions();
        TickHpWarnBlink();
        if (_questBoard != null)
            _questBoard.Tick();
        if (_messages != null)
            _messages.Tick();
        if (_storyBoard != null)
            _storyBoard.Tick();
        if (!_stageWiping || _stageWipeMaterial == null)
            return;
        _stageWipeTime += Time.deltaTime;
        PlaceStageTransition();
        float t = _stageWipeTime / StageWipeSeconds;
        if (t >= 1f)
        {
            FinishStageWipe();
            return;
        }
        float remain = 1f - t;
        SetStageDim(1f - remain * remain);
        _stageWipeMaterial.SetFloat("_Progress", Mathf.SmoothStep(0f, 1f, t));
    }

    void PlayStageWipe(Image baseImage, Sprite sprite, bool forward)
    {
        if (!EnsureStageWipe())
        {
            PaintStageImage(baseImage, sprite);
            return;
        }

        _stageWipeSprite = sprite;
        _stageWipeImage.sprite = sprite;
        _stageWipeImage.color = Color.white;
        _stageWipeImage.gameObject.SetActive(true);
        if (_stageDimImage != null)
        {
            _stageDimImage.gameObject.SetActive(true);
            SetStageDim(0f);
        }
        PlaceStageTransition();
        Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
        _stageWipeMaterial.SetVector("_UvRect", uv);
        _stageWipeMaterial.SetFloat("_Direction", forward ? 1f : -1f);
        _stageWipeMaterial.SetFloat("_Softness", 0.34f);
        _stageWipeMaterial.SetFloat("_Progress", 0f);
        _stageWipeTime = 0f;
        _stageWiping = true;
    }

    void FinishStageWipe()
    {
        _stageWiping = false;
        if (_root != null && _stageWipeSprite != null)
        {
            Image image = _root.GetComponent<Image>();
            if (image != null)
                PaintStageImage(image, _stageWipeSprite);
        }
        _stageWipeSprite = null;
        HideStageWipe();
    }

    void PlaceStageTransition()
    {
        if (_stageDimImage != null)
            _stageDimImage.transform.SetAsFirstSibling();
        if (_stageWipeImage == null)
            return;
        int index = _stageDimImage != null ? _stageDimImage.transform.GetSiblingIndex() + 1 : 0;
        _stageWipeImage.transform.SetSiblingIndex(index);
    }

    void SetStageDim(float alpha)
    {
        if (_stageDimImage == null)
            return;
        if (alpha < 0f)
            alpha = 0f;
        if (alpha > 1f)
            alpha = 1f;
        _stageDimImage.color = new Color(0f, 0f, 0f, alpha);
    }

    void HideStageWipe()
    {
        if (_stageWipeImage != null)
            _stageWipeImage.gameObject.SetActive(false);
        if (_stageDimImage != null)
            _stageDimImage.gameObject.SetActive(false);
    }

    bool EnsureStageWipe()
    {
        if (_stageWipeImage != null && _stageWipeMaterial != null)
            return true;
        Shader shader = Resources.Load<Shader>("StageWipe");
        if (shader == null)
            shader = Shader.Find("UI/StageWipe");
        if (shader == null)
            return false;
        if (_stageWipeMaterial == null)
        {
            _stageWipeMaterial = new Material(shader);
            _stageWipeMaterial.hideFlags = HideFlags.HideAndDontSave;
        }
        if (_root == null)
            return false;
        if (_stageWipeImage == null)
        {
            GameObject obj = new GameObject("StageWipe", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(_root.transform, false);
            _stageWipeImage = obj.GetComponent<Image>();
            _stageWipeImage.raycastTarget = false;
            _stageWipeImage.type = Image.Type.Simple;
            _stageWipeImage.preserveAspect = false;
            _stageWipeImage.material = _stageWipeMaterial;
            StretchStageOverlay(_stageWipeImage.rectTransform);
        }
        if (_stageDimImage == null && _root != null)
        {
            GameObject dim = new GameObject("StageDim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dim.transform.SetParent(_root.transform, false);
            _stageDimImage = dim.GetComponent<Image>();
            _stageDimImage.sprite = StageDimSprite();
            _stageDimImage.raycastTarget = false;
            _stageDimImage.type = Image.Type.Simple;
            _stageDimImage.color = new Color(0f, 0f, 0f, 0f);
            StretchStageOverlay(_stageDimImage.rectTransform);
            dim.SetActive(false);
        }
        return _stageWipeImage != null;
    }

    static void StretchStageOverlay(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static Sprite _stageDimSprite;

    static Sprite StageDimSprite()
    {
        if (_stageDimSprite != null)
            return _stageDimSprite;
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        _stageDimSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        _stageDimSprite.hideFlags = HideFlags.HideAndDontSave;
        return _stageDimSprite;
    }

    void PaintStageImage(Image image, Sprite sprite)
    {
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = Color.white;
            return;
        }

        image.sprite = _fieldSprite;
        image.type = _fieldType;
        image.color = Color.white;
    }

    void OnDestroy()
    {
        if (_stageWipeMaterial != null)
            Destroy(_stageWipeMaterial);
    }

    public void Hide()
    {
        if (_root != null)
            _root.SetActive(false);
    }

    public void RefreshQuestBoard()
    {
        BringQuestForward();
        if (_questBoard != null)
            _questBoard.Refresh();
        RefreshQuestBanner();
    }

    public void BringQuestForward()
    {
        if (_questOverlay == null || _questOverlay.parent == null)
            return;
        int last = _questOverlay.parent.childCount - 1;
        if (_questOverlay.GetSiblingIndex() != last)
            _questOverlay.SetAsLastSibling();
    }

    void ShowIdle()
    {
        Show();
        if (_header != null)
            _header.text = "バトル";
        if (_repeatMark != null)
            _repeatMark.gameObject.SetActive(false);
        SetHeaderProgress(0);
        if (_resource != null && _production != null)
            _resource.text = _production.GetRgbText();
        if (_units.Count == 0)
        {
            _logs.Clear();
            if (_logText != null)
                _logText.text = "";
        }
        RefreshRushLabel();
        DrawSide(_allies, true);
        DrawSide(_enemies, false);
        RefreshQuestBanner();
        if (_production != null)
            ShowBattlePeople(_production.GetActiveBattlePartySet());
        PaintFrontStatus();
    }

    void BuildUi()
    {
        if (_root != null)
            return;

        _root = GameObject.Find("PanelBattle");
        if (_root == null)
        {
            Debug.LogWarning("PanelBattle が見つかりません");
            return;
        }

        GameObject logObject = GameObject.Find("TextLog");
        if (logObject != null)
        {
            _logText = logObject.GetComponent<Text>();
            if (_logText != null && _logText.font != null)
                _font = _logText.font;
            RectTransform logRect = logObject.GetComponent<RectTransform>();
            logRect.SetParent(_root.transform, false);
            logRect.anchorMin = new Vector2(0.5f, 0f);
            logRect.anchorMax = new Vector2(0.5f, 0f);
            logRect.pivot = new Vector2(0.5f, 0f);
            logRect.anchoredPosition = new Vector2(0f, 24f);
            logRect.sizeDelta = new Vector2(1040f, 110f);
            _logText.font = _font;
            _logText.fontSize = 24;
            _logText.alignment = TextAnchor.UpperLeft;
            _logText.supportRichText = true;
            _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _logText.verticalOverflow = VerticalWrapMode.Overflow;
            _logText.raycastTarget = false;
            _logText.resizeTextForBestFit = false;
        }

        _header = CreateText("TextBattleHeader", _root.transform, 28, TextAnchor.MiddleLeft);
        PlaceRect(_header.rectTransform, 110f, 175f, 620f, 44f);
        BuildChallengeHud();

        _allies = new CellView[_config.FormationSize + 1, _config.FormationSize + 1];
        _enemies = new CellView[_config.FormationSize + 1, _config.FormationSize + 1];
        BuildGrid(_allies, -170f);
        BuildGrid(_enemies, 170f);
        BuildBattlePeople();

        if (_logText == null)
        {
            _logText = CreateText("TextBattleLog", _root.transform, 24, TextAnchor.UpperLeft);
            RectTransform logRect = _logText.rectTransform;
            logRect.anchorMin = new Vector2(0.5f, 0f);
            logRect.anchorMax = new Vector2(0.5f, 0f);
            logRect.pivot = new Vector2(0.5f, 0f);
            logRect.anchoredPosition = new Vector2(0f, 24f);
            logRect.sizeDelta = new Vector2(1040f, 110f);
            _logText.supportRichText = true;
            _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _logText.verticalOverflow = VerticalWrapMode.Overflow;
            _logText.raycastTarget = false;
        }

        _withdrawButton = CreateButton("ButtonBattleWithdraw", "撤退", new Color(0.75f, 0.28f, 0.24f, 1f));
        PlaceRect(_withdrawButton.GetComponent<RectTransform>(), -430f, 175f, 120f, 44f);
        _withdrawButton.onClick.AddListener(PushWithdraw);
        BuildCharmIcon();

        _fastButton = CreateButton("ButtonBattleFast", "通常", new Color(0.25f, 0.45f, 0.75f, 1f));
        PlaceRect(_fastButton.GetComponent<RectTransform>(), -290f, 175f, 120f, 44f);
        _fastButton.onClick.AddListener(PushFast);
        _speedRemain = CreateText("TextBattleSpeedRemain", _fastButton.transform, 22, TextAnchor.MiddleCenter);
        _speedRemain.raycastTarget = false;
        _speedRemain.color = Color.white;
        Outline speedRemainOutline = _speedRemain.gameObject.AddComponent<Outline>();
        speedRemainOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        speedRemainOutline.effectDistance = new Vector2(1.5f, -1.5f);
        RectTransform remainRect = _speedRemain.rectTransform;
        remainRect.anchorMin = new Vector2(0.5f, 0f);
        remainRect.anchorMax = new Vector2(0.5f, 0f);
        remainRect.pivot = new Vector2(0.5f, 1f);
        remainRect.anchoredPosition = new Vector2(0f, -2f);
        remainRect.sizeDelta = new Vector2(120f, 28f);
        _speedRemain.gameObject.SetActive(false);
        _rushLabel = CreateText("TextBattleRush", _fastButton.transform, 24, TextAnchor.MiddleCenter);
        _rushLabel.text = "一気中";
        _rushLabel.raycastTarget = false;
        _rushLabel.color = new Color(1f, 0.92f, 0.35f, 1f);
        Outline rushOutline = _rushLabel.gameObject.AddComponent<Outline>();
        rushOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        rushOutline.effectDistance = new Vector2(1.5f, -1.5f);
        RectTransform rushRect = _rushLabel.rectTransform;
        rushRect.anchorMin = new Vector2(0.5f, 0f);
        rushRect.anchorMax = new Vector2(0.5f, 0f);
        rushRect.pivot = new Vector2(0.5f, 1f);
        rushRect.anchoredPosition = new Vector2(0f, -4f);
        rushRect.sizeDelta = new Vector2(140f, 32f);
        _rushLabel.gameObject.SetActive(false);
        _rushTrack = CreateImage("ImageBattleRushTrack", _fastButton.transform, new Color(0.12f, 0.12f, 0.14f, 0.9f));
        _rushTrack.sprite = ChallengeMarks.Square();
        _rushTrack.raycastTarget = false;
        RectTransform rushTrackRect = _rushTrack.rectTransform;
        rushTrackRect.anchorMin = new Vector2(0.5f, 0f);
        rushTrackRect.anchorMax = new Vector2(0.5f, 0f);
        rushTrackRect.pivot = new Vector2(0.5f, 1f);
        rushTrackRect.anchoredPosition = new Vector2(0f, -38f);
        rushTrackRect.sizeDelta = new Vector2(120f, 22f);
        _rushFill = CreateImage("ImageBattleRushFill", _rushTrack.transform, new Color(0.95f, 0.78f, 0.2f, 1f));
        _rushFill.sprite = ChallengeMarks.Square();
        _rushFill.raycastTarget = false;
        RectTransform rushFillRect = _rushFill.rectTransform;
        rushFillRect.anchorMin = Vector2.zero;
        rushFillRect.anchorMax = Vector2.one;
        rushFillRect.offsetMin = Vector2.zero;
        rushFillRect.offsetMax = Vector2.zero;
        _rushTimeText = CreateText("TextBattleRushTime", _rushTrack.transform, 18, TextAnchor.MiddleCenter);
        _rushTimeText.raycastTarget = false;
        _rushTimeText.color = Color.white;
        Outline rushTimeOutline = _rushTimeText.gameObject.AddComponent<Outline>();
        rushTimeOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        rushTimeOutline.effectDistance = new Vector2(1.2f, -1.2f);
        RectTransform rushTimeRect = _rushTimeText.rectTransform;
        rushTimeRect.anchorMin = Vector2.zero;
        rushTimeRect.anchorMax = Vector2.one;
        rushTimeRect.offsetMin = Vector2.zero;
        rushTimeRect.offsetMax = Vector2.zero;
        _rushTrack.gameObject.SetActive(false);
        ApplySpeedButton();

        PlaceTextPlate(_header);
        PlaceTextPlate(_logText);
        BuildFrontStatus();
        BuildQuestAccess();
        StartCoroutine(FitTextPlates());
    }

    IEnumerator FitTextPlates()
    {
        yield return null;
        SpaceBattleText();
    }

    // 文字の板を、ボタンとキャラのマスから離して置く
    void SpaceBattleText()
    {
        if (_root == null || _header == null)
            return;
        RectTransform panel = _root.GetComponent<RectTransform>();
        float panelH = panel != null ? panel.rect.height : 0f;
        float panelW = panel != null ? panel.rect.width : 0f;
        if (panelH < 8f || panelW < 8f)
            return;

        float gridTop;
        float gridBottom;
        if (CellSpan(out gridTop, out gridBottom) == false)
            return;

        const float gap = 14f;
        float questLeft = 430f - 75f;
        float right = questLeft - gap;
        float panelLeft = -panelW * 0.5f + 12f;

        RectTransform header = _header.rectTransform;
        float headerH = header.sizeDelta.y;
        float resourceH = _resource != null ? _resource.rectTransform.sizeDelta.y : 32f;
        const float headerDrop = 24f;
        float headerY = gridTop + gap + resourceH + gap + headerH * 0.5f - headerDrop;
        float resourceY = gridTop + gap + resourceH * 0.5f;
        float headerBottom = headerY - headerH * 0.5f;
        float resourceTop = resourceY + resourceH * 0.5f;
        if (headerBottom < resourceTop + 6f)
        {
            float resourceDrop = resourceTop + 6f - headerBottom;
            float maxDrop = resourceY - resourceH * 0.5f - (gridTop + 4f);
            if (maxDrop < 0f)
                maxDrop = 0f;
            if (resourceDrop > maxDrop)
                resourceDrop = maxDrop;
            resourceY -= resourceDrop;
            if (headerY - headerH * 0.5f < resourceY + resourceH * 0.5f + 6f)
                headerY = resourceY + resourceH * 0.5f + 6f + headerH * 0.5f;
        }
        float shift = headerY - header.anchoredPosition.y;

        RectTransform fast = _fastButton != null ? _fastButton.GetComponent<RectTransform>() : null;
        float headerLeft = panelLeft;
        if (fast != null)
        {
            fast.anchoredPosition += new Vector2(0f, shift);
            headerLeft = fast.anchoredPosition.x + fast.sizeDelta.x * 0.5f + gap;
        }
        if (_withdrawButton != null)
        {
            RectTransform withdrawRect = _withdrawButton.GetComponent<RectTransform>();
            withdrawRect.anchoredPosition += new Vector2(0f, shift);
        }

        float headerWidth = right - headerLeft;
        if (headerWidth < 80f)
            headerWidth = 80f;
        header.anchoredPosition = new Vector2(headerLeft + headerWidth * 0.5f, headerY);
        header.sizeDelta = new Vector2(headerWidth, headerH);
        _header.alignment = TextAnchor.MiddleCenter;

        PlaceQuestBannerInPanel(gap);

        if (_logText != null)
        {
            RectTransform log = _logClip != null ? _logClip : _logText.rectTransform;
            float logH = log.sizeDelta.y;
            if (logH < 128f)
                logH = 128f;
            const float logDrop = 32f;
            float logTop = gridBottom - gap - logDrop;
            float logBottom = logTop - logH;
            float panelBottom = -panelH * 0.5f + 8f;
            if (logBottom < panelBottom)
            {
                logBottom = panelBottom;
                logH = logTop - logBottom;
                if (logH < 64f)
                    logH = 64f;
            }
            // グレー帯はバトルパネル幅に合わせ、左右 5px だけ余白。
            const float logSidePad = 5f;
            log.anchoredPosition = new Vector2(0f, logBottom + panelH * 0.5f);
            log.sizeDelta = new Vector2(panelW - logSidePad * 2f, logH);
        }

        PlaceTextPlate(_header);
        PlaceTextPlate(_logText);
        PadLogTextForToggle();
        // 前列／ログ帯の幅を、いま置いた板に合わせ直す。
        RectTransform plate = ResolveLogPlate();
        if (plate != null)
        {
            _frontPlate = plate;
            _frontPlatePos = plate.anchoredPosition;
            _frontPlateSize = plate.sizeDelta;
            _frontPlateSaved = true;
        }
        FitFrontStatus();
    }

    // クエストのバーは、消したセーブボタンの空きへ上げる。撤退・速度・ステージ名は、バーがあった高さへ上げる
    void PlaceQuestBannerInPanel(float gap)
    {
        if (_questBanner == null || _root == null || _header == null)
            return;
        RectTransform banner = _questBanner.GetComponent<RectTransform>();
        RectTransform parent = banner.parent as RectTransform;
        RectTransform panelRect = _root.GetComponent<RectTransform>();
        if (parent == null || panelRect == null)
            return;

        Vector2 panelMin;
        Vector2 panelMax;
        Vector2 headerMin;
        Vector2 headerMax;
        if (TryBoundsIn(panelRect, parent, out panelMin, out panelMax) == false)
            return;
        if (TryBoundsIn(_header.rectTransform, parent, out headerMin, out headerMax) == false)
            return;
        if (headerMax.y < headerMin.y)
            return;

        const float margin = 10f;
        const float bannerH = 42f;
        float left = panelMin.x + margin;
        float right = panelMax.x - margin;
        float limitTop = panelMax.y - margin;

        Transform quest = parent.Find("ButtonBattleQuest");
        Vector2 questMin;
        Vector2 questMax;
        if (quest is RectTransform && TryBoundsIn((RectTransform)quest, parent, out questMin, out questMax))
        {
            float bannerBottom = limitTop - bannerH;
            bool overlaps = questMax.y > bannerBottom && questMin.y < limitTop;
            if (overlaps && questMin.x - gap < right)
                right = questMin.x - gap;
        }
        if (right > panelMax.x - margin)
            right = panelMax.x - margin;
        if (right < left + 80f)
            right = left + 80f;

        float bottom = headerMax.y + gap;
        float top = bottom + bannerH;
        if (top > limitTop)
        {
            top = limitTop;
            bottom = top - bannerH;
        }
        if (bottom < panelMin.y + margin)
            bottom = panelMin.y + margin;
        LiftHeaderRow((bottom + top) * 0.5f);

        const float bannerDrawH = 50f;
        float bannerCenter = panelMax.y + 38f;
        float canvasTop = parent.rect.yMax;
        if (bannerCenter + bannerDrawH * 0.5f > canvasTop - 8f)
            bannerCenter = canvasTop - 8f - bannerDrawH * 0.5f;
        left = panelMin.x + margin;
        right = panelMax.x - margin;
        InsetBannerEdge(parent.Find("ButtonSettings"), parent, gap, ref left, true);
        InsetBannerEdge(parent.Find("ButtonBattleQuest"), parent, gap, ref right, false);
        if (right < left + 80f)
            right = left + 80f;

        banner.anchorMin = new Vector2(0.5f, 0.5f);
        banner.anchorMax = new Vector2(0.5f, 0.5f);
        banner.pivot = new Vector2(0.5f, 0.5f);
        Vector2 anchorFromPivot = new Vector2(
            (0.5f - parent.pivot.x) * parent.rect.width,
            (0.5f - parent.pivot.y) * parent.rect.height);
        banner.sizeDelta = new Vector2(right - left, bannerDrawH);
        banner.anchoredPosition = new Vector2((left + right) * 0.5f, bannerCenter) - anchorFromPivot;
        AlignTopButtons(parent, banner.anchoredPosition.y, bannerDrawH);
        LayoutQuestBannerMarquee(false);
    }

    static void AlignTopButtons(RectTransform parent, float bannerCenterY, float bannerHeight)
    {
        float bannerTop = bannerCenterY + bannerHeight * 0.5f;
        RectTransform settings = parent.Find("ButtonSettings") as RectTransform;
        if (settings != null)
        {
            settings.sizeDelta = new Vector2(settings.sizeDelta.x, bannerHeight);
            settings.anchoredPosition = new Vector2(settings.anchoredPosition.x, bannerCenterY);
        }
        RectTransform quest = parent.Find("ButtonBattleQuest") as RectTransform;
        if (quest != null)
        {
            float questY = bannerTop - quest.sizeDelta.y * 0.5f;
            quest.anchoredPosition = new Vector2(quest.anchoredPosition.x, questY);
        }
        RectTransform message = parent.Find("ButtonMessage") as RectTransform;
        if (quest != null && message != null)
        {
            const float gap = 12f;
            float messageY = quest.anchoredPosition.y - quest.sizeDelta.y * 0.5f - gap - message.sizeDelta.y * 0.5f;
            message.anchoredPosition = new Vector2(quest.anchoredPosition.x, messageY);
        }
        RectTransform items = parent.Find("ButtonItemList") as RectTransform;
        if (items != null)
        {
            const float gap = 12f;
            RectTransform above = message != null && message.gameObject.activeSelf ? message : quest;
            if (above != null)
            {
                float itemY = above.anchoredPosition.y - above.sizeDelta.y * 0.5f - gap - items.sizeDelta.y * 0.5f;
                items.anchoredPosition = new Vector2(above.anchoredPosition.x, itemY);
                PlaceStoryButton(parent, items);
            }
        }
    }

    static void InsetBannerEdge(Transform button, RectTransform parent, float gap, ref float edge, bool leftSide)
    {
        RectTransform rect = button as RectTransform;
        Vector2 min;
        Vector2 max;
        if (rect == null || TryBoundsIn(rect, parent, out min, out max) == false)
            return;
        if (leftSide)
        {
            if (max.x + gap > edge)
                edge = max.x + gap;
        }
        else if (min.x - gap < edge)
            edge = min.x - gap;
    }

    void LiftHeaderRow(float canvasY)
    {
        if (_header == null || _root == null)
            return;
        RectTransform panel = _root.GetComponent<RectTransform>();
        RectTransform header = _header.rectTransform;
        if (panel == null)
            return;
        float delta = canvasY - (panel.anchoredPosition.y + header.anchoredPosition.y);
        header.anchoredPosition += new Vector2(0f, delta);
        if (_fastButton != null)
        {
            RectTransform fast = _fastButton.GetComponent<RectTransform>();
            fast.anchoredPosition += new Vector2(0f, delta);
        }
        if (_withdrawButton != null)
        {
            RectTransform withdrawRect = _withdrawButton.GetComponent<RectTransform>();
            withdrawRect.anchoredPosition += new Vector2(0f, delta);
        }
    }

    static bool TryBoundsIn(RectTransform rect, RectTransform parent, out Vector2 min, out Vector2 max)
    {
        min = Vector2.zero;
        max = Vector2.zero;
        if (rect == null || parent == null)
            return false;
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Camera camera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            camera = canvas.worldCamera;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        bool has = false;
        for (int i = 0; i < 4; i++)
        {
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent,
                RectTransformUtility.WorldToScreenPoint(camera, corners[i]),
                camera,
                out local) == false)
                return false;
            if (has == false)
            {
                min = max = local;
                has = true;
            }
            else
            {
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
        }
        return has;
    }

    // 上の行を下げ、3行の間隔を均等に広げる。y=1 が下、y=3 が上。
    const float UnitPitchY = 104f;
    const float UnitTopY = 90f;

    static float UnitRowY(int y, int size)
    {
        return UnitTopY - (size - y) * UnitPitchY;
    }

    bool CellSpan(out float top, out float bottom)
    {
        top = float.NegativeInfinity;
        bottom = float.PositiveInfinity;
        bool any = false;
        any |= SpanOf(_allies, ref top, ref bottom);
        any |= SpanOf(_enemies, ref top, ref bottom);
        return any && top > bottom;
    }

    static bool SpanOf(CellView[,] cells, ref float top, ref float bottom)
    {
        if (cells == null)
            return false;
        bool any = false;
        int width = cells.GetLength(0);
        int height = cells.GetLength(1);
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                CellView view = cells[x, y];
                if (view == null || view.Image == null)
                    continue;
                RectTransform rect = view.Image.rectTransform;
                float half = rect.sizeDelta.y * 0.5f;
                float cellTop = rect.anchoredPosition.y + half;
                float cellBottom = rect.anchoredPosition.y - half;
                if (cellTop > top)
                    top = cellTop;
                if (cellBottom < bottom)
                    bottom = cellBottom;
                any = true;
            }
        }
        return any;
    }

    // ログの左上。押すと、攻撃を受ける味方の列のステータスとログを入れ替える
    void BuildFrontStatus()
    {
        if (_frontHost != null || _logText == null)
            return;

        GameObject hostObject = new GameObject("BattleFrontStatus");
        hostObject.transform.SetParent(_logText.transform.parent, false);
        _frontHost = hostObject.AddComponent<RectTransform>();

        Button button = CreateButton("ButtonBattleLogMode", "前列", new Color(0.30f, 0.34f, 0.42f, 1f), _frontHost);
        RectTransform buttonRect = button.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0f, 0f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 0.5f);
        buttonRect.offsetMin = new Vector2(4f, 2f);
        buttonRect.offsetMax = new Vector2(92f, -2f);
        _frontToggleLabel = button.GetComponentInChildren<Text>();
        if (_frontToggleLabel != null)
            _frontToggleLabel.fontSize = 20;
        button.onClick.AddListener(PushFrontToggle);
        EnsureExpBoostLabel();

        GameObject body = new GameObject("FrontStatusBody");
        body.transform.SetParent(_frontHost, false);
        RectTransform bodyRect = body.AddComponent<RectTransform>();
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(96f, 2f);
        bodyRect.offsetMax = new Vector2(-4f, -2f);
        body.AddComponent<RectMask2D>();
        _frontBody = body;

        _frontEmpty = CreateText("TextFrontEmpty", body.transform, 20, TextAnchor.MiddleCenter);
        Stretch(_frontEmpty.rectTransform);
        _frontEmpty.text = "攻撃を受ける列はいません";
        _frontEmpty.raycastTarget = false;
        _frontEmpty.gameObject.SetActive(false);

        for (int i = 0; i < _frontSlots.Length; i++)
            _frontSlots[i] = CreateFrontSlot(body.transform, i);

        _showFrontStatus = _production != null && _production.GetShowBattleFrontStatus();
        ApplyFrontMode();
    }

    FrontSlot CreateFrontSlot(Transform parent, int index)
    {
        FrontSlot slot = new FrontSlot();
        GameObject root = new GameObject("FrontSlot" + index.ToString());
        root.transform.SetParent(parent, false);
        RectTransform rect = root.AddComponent<RectTransform>();
        float width = 1f / _frontSlots.Length;
        rect.anchorMin = new Vector2(index * width, 0f);
        rect.anchorMax = new Vector2((index + 1) * width, 1f);
        rect.offsetMin = new Vector2(2f, 0f);
        rect.offsetMax = new Vector2(-2f, 0f);
        slot.Root = root;

        Image portrait = CreateImage("Portrait", root.transform, Color.white);
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        RectTransform portraitRect = portrait.rectTransform;
        portraitRect.anchorMin = new Vector2(0f, 0f);
        portraitRect.anchorMax = new Vector2(0f, 0f);
        portraitRect.pivot = new Vector2(0f, 0f);
        portraitRect.anchoredPosition = Vector2.zero;
        portraitRect.sizeDelta = new Vector2(48f, 48f);
        slot.Portrait = portrait;

        Text info = CreateText("Info", root.transform, 20, TextAnchor.MiddleLeft);
        info.supportRichText = true;
        info.horizontalOverflow = HorizontalWrapMode.Overflow;
        info.verticalOverflow = VerticalWrapMode.Overflow;
        info.resizeTextForBestFit = false;
        info.raycastTarget = false;
        RectTransform infoRect = info.rectTransform;
        infoRect.anchorMin = new Vector2(0f, 1f);
        infoRect.anchorMax = new Vector2(0f, 1f);
        infoRect.pivot = new Vector2(0f, 1f);
        infoRect.anchoredPosition = new Vector2(2f, 0f);
        infoRect.sizeDelta = new Vector2(52f, 30f);
        slot.Info = info;

        // 所持数は Lv の直後（半角スペース程度）から右端まで。桁が増えても Best Fit で収める。
        Text stock = CreateText("Stock", root.transform, 20, TextAnchor.MiddleLeft);
        stock.supportRichText = true;
        stock.horizontalOverflow = HorizontalWrapMode.Wrap;
        stock.verticalOverflow = VerticalWrapMode.Truncate;
        stock.resizeTextForBestFit = true;
        stock.resizeTextMinSize = 10;
        stock.resizeTextMaxSize = 26;
        stock.raycastTarget = false;
        RectTransform stockRect = stock.rectTransform;
        stockRect.anchorMin = new Vector2(0f, 1f);
        stockRect.anchorMax = new Vector2(1f, 1f);
        stockRect.pivot = new Vector2(0f, 1f);
        stockRect.offsetMin = new Vector2(60f, -30f);
        stockRect.offsetMax = new Vector2(-2f, 0f);
        slot.Stock = stock;

        slot.Hp = CreateGauge("Hp", root.transform, HpGaugeTrackColor, HpGaugeFillColor);
        PlaceFrontBarFromBottom(slot.Hp.GetComponent<RectTransform>(), 18f, 24f);
        slot.HpText = CreateFrontValue(slot.Hp.transform, 17);

        slot.Exp = CreateGauge("Exp", root.transform, new Color(0.05f, 0.22f, 0.08f, 1f), ExpGaugeFillColor);
        PlaceFrontBarFromBottom(slot.Exp.GetComponent<RectTransform>(), 0f, 18f);
        slot.ExpFlash = FindGaugeFlash(slot.Exp);
        slot.ExpText = CreateFrontValue(slot.Exp.transform, 14);

        root.SetActive(false);
        return slot;
    }

    static void PlaceFrontBarFromBottom(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.offsetMin = new Vector2(54f, bottom);
        rect.offsetMax = new Vector2(-2f, bottom + height);
    }

    Text CreateFrontValue(Transform bar, int size)
    {
        Text text = CreateText("Value", bar, size, TextAnchor.MiddleCenter);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Stretch(text.rectTransform);
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        text.transform.SetAsLastSibling();
        return text;
    }

    void PushFrontToggle()
    {
        _showFrontStatus = !_showFrontStatus;
        ApplyFrontMode();
        if (_production == null)
            return;
        _production.SetShowBattleFrontStatus(_showFrontStatus);
        _production.SaveGame();
    }

    void ApplyFrontMode()
    {
        if (_logText != null)
            _logText.enabled = !_showFrontStatus;
        if (_frontBody != null)
            _frontBody.SetActive(_showFrontStatus);
        if (_frontToggleLabel != null)
            _frontToggleLabel.text = _showFrontStatus ? "ログ" : "前列";
        if (_showFrontStatus)
            PaintFrontStatus();
        ApplyFrontHeight();
    }

    // 前列／ログ切替ボタンのぶんだけ、ログ文字を右へずらす。グレー帯の幅は変えない。
    void PadLogTextForToggle()
    {
        if (_logText == null)
            return;
        EnsureLogClip();
        RectTransform text = _logText.rectTransform;
        const float inset = 96f;
        text.anchorMin = Vector2.zero;
        text.anchorMax = Vector2.one;
        text.offsetMin = new Vector2(inset, 0f);
        text.offsetMax = Vector2.zero;
    }

    // ログ板は常にパネル直下。LogClip 内に作った板は使わない。
    RectTransform ResolveLogPlate()
    {
        if (_frontPlate != null)
            return _frontPlate;
        if (_logText == null)
            return null;
        Transform panel = null;
        if (_logClip != null)
            panel = _logClip.parent;
        else if (_logText.transform.parent != null)
            panel = _logText.transform.parent;
        if (panel == null)
            return null;
        Transform plate = panel.Find("Image" + _logText.gameObject.name + "Back");
        return plate as RectTransform;
    }

    RectTransform ResolveLogOuter()
    {
        if (_logClip != null)
            return _logClip;
        return _logText != null ? _logText.rectTransform : null;
    }

    void FitFrontStatus()
    {
        if (_frontHost == null || _logText == null)
            return;
        RectTransform source = ResolveLogPlate();
        if (source == null)
            source = ResolveLogOuter();
        if (source == null)
            return;
        // LogClip の中に入れない。板と同じ親（パネル）に置く。
        Transform hostParent = source.parent;
        if (_logClip != null && hostParent == _logClip)
            hostParent = _logClip.parent;
        if (hostParent != null && _frontHost.parent != hostParent)
            _frontHost.SetParent(hostParent, false);
        _frontHost.anchorMin = source.anchorMin;
        _frontHost.anchorMax = source.anchorMax;
        _frontHost.pivot = source.pivot;
        _frontHost.anchoredPosition = source.anchoredPosition;
        _frontHost.sizeDelta = source.sizeDelta;
        _frontHost.SetAsLastSibling();
        RememberFrontPlate(source);
        ApplyFrontHeight();
    }

    void RememberFrontPlate(RectTransform source)
    {
        if (_frontPlateSaved || source == null)
            return;
        _frontPlate = source;
        _frontPlatePos = source.anchoredPosition;
        _frontPlateSize = source.sizeDelta;
        _frontPlateSaved = true;
    }

    // ログも前列も、同じ高さと上端にする。
    void ApplyFrontHeight()
    {
        if (!_frontPlateSaved || _frontPlate == null || _frontHost == null)
            return;
        float pivotY = _frontPlate.pivot.y;
        float logTop = _frontPlatePos.y + _frontPlateSize.y * (1f - pivotY);
        float height = FrontHostHeight;
        float top = logTop + FrontRaise;
        if (height > _frontPlateSize.y + FrontRaise)
            height = _frontPlateSize.y + FrontRaise;
        float posY = top - height * (1f - pivotY);
        Vector2 pos = new Vector2(_frontPlatePos.x, posY);
        Vector2 size = new Vector2(_frontPlateSize.x, height);
        _frontPlate.anchoredPosition = pos;
        _frontPlate.sizeDelta = size;
        _frontHost.anchoredPosition = pos;
        _frontHost.sizeDelta = size;
        FitLogTextHeight(top, height);
    }

    void FitLogTextHeight(float top, float height)
    {
        if (_logText == null)
            return;
        EnsureLogClip();
        RectTransform log = _logClip != null ? _logClip : _logText.rectTransform;
        float pivotY = log.pivot.y;
        float posY = top - height * (1f - pivotY);
        float posX = _frontPlate != null ? _frontPlate.anchoredPosition.x : log.anchoredPosition.x;
        float width = _frontPlate != null ? _frontPlate.sizeDelta.x : log.sizeDelta.x;
        log.anchoredPosition = new Vector2(posX, posY);
        log.sizeDelta = new Vector2(width, height);
        _logText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    // 3行目は枠からはみ出ても、見えているところだけ出す。
    void EnsureLogClip()
    {
        if (_logText == null || _logClip != null)
            return;
        RectTransform text = _logText.rectTransform;
        Transform parent = text.parent;
        GameObject clipObject = new GameObject("LogClip", typeof(RectTransform));
        RectTransform clip = clipObject.GetComponent<RectTransform>();
        clip.SetParent(parent, false);
        clip.anchorMin = text.anchorMin;
        clip.anchorMax = text.anchorMax;
        clip.pivot = text.pivot;
        clip.anchoredPosition = text.anchoredPosition;
        clip.sizeDelta = text.sizeDelta;
        clip.SetSiblingIndex(text.GetSiblingIndex());
        clipObject.AddComponent<RectMask2D>();
        text.SetParent(clip, false);
        text.anchorMin = Vector2.zero;
        text.anchorMax = Vector2.one;
        text.offsetMin = Vector2.zero;
        text.offsetMax = Vector2.zero;
        _logClip = clip;
    }

    void PaintFrontStatus()
    {
        if (!_showFrontStatus || _frontBody == null)
            return;
        CollectFrontAllies();
        bool any = _frontUnits.Count > 0;
        if (_frontEmpty != null)
            _frontEmpty.gameObject.SetActive(!any);
        for (int i = 0; i < _frontSlots.Length; i++)
        {
            FrontSlot slot = _frontSlots[i];
            if (slot == null || slot.Root == null)
                continue;
            if (i >= _frontUnits.Count)
            {
                slot.Root.SetActive(false);
                continue;
            }
            slot.Root.SetActive(true);
            PaintFrontSlot(slot, _frontUnits[i]);
        }
    }

    void CollectFrontAllies()
    {
        _frontUnits.Clear();
        int frontX = 0;
        bool found = false;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit == null || !unit.IsAlly || !unit.IsLiving())
                continue;
            if (!found || unit.X > frontX)
            {
                frontX = unit.X;
                found = true;
            }
        }
        if (!found)
            return;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit != null && unit.IsAlly && unit.IsLiving() && unit.X == frontX)
                _frontUnits.Add(unit);
        }
        _frontUnits.Sort(CompareFrontRow);
    }

    static int CompareFrontRow(BattleUnit a, BattleUnit b)
    {
        if (a == null && b == null)
            return 0;
        if (a == null)
            return 1;
        if (b == null)
            return -1;
        return b.Y.CompareTo(a.Y);
    }

    static string FrontEmphasis(string number)
    {
        return "<b><size=26>" + number + "</size></b>";
    }

    // 前列バーの Lv。上限到達時はバトルマスと同じ赤。
    string FrontLevelLabel(long level)
    {
        long cap = _config != null ? _config.MaxLevel : 0;
        return UiNumber.LevelText("Lv" + FrontEmphasis(UiNumber.Format(level)), level, cap);
    }

    static string FrontStockNumber(string number)
    {
        return "<b>" + number + "</b>";
    }

    void PaintFrontSlot(FrontSlot slot, BattleUnit unit)
    {
        Sprite sprite = SpriteOf(unit.CharacterId);
        if (slot.Portrait != null)
        {
            slot.Portrait.sprite = sprite;
            slot.Portrait.enabled = sprite != null;
        }

        CharacterClass character = _production != null ? _production.GetCharacter(unit.CharacterId) : null;
        long level = character != null ? (long)character.Level : unit.Level;
        long full = 0;
        long eight = 0;
        long half = 0;
        if (character != null)
        {
            character.EnsureStock();
            full = character.Stock.Full;
            eight = character.Stock.Eight;
            half = character.Stock.Half;
        }
        if (slot.Stock != null)
        {
            slot.Stock.text = "×1: " + FrontStockNumber(UiNumber.Format(full))
                + "  ×0.8: " + FrontStockNumber(UiNumber.Format(eight))
                + "  ×0.5: " + FrontStockNumber(UiNumber.Format(half));
        }

        SetGauge(slot.Hp, unit.Hp, unit.HpMax);
        PaintHpWarn(slot.Hp, unit.Hp, unit.HpMax);
        if (slot.HpText != null)
            slot.HpText.text = UiNumber.Format(unit.Hp) + " / " + UiNumber.Format(unit.HpMax);

        PaintAllyExpFront(slot, unit, character, level);
    }

    // 背景画像と文字の間。板は文字と同じ大きさにして、隣のボタンやマスには被せない
    void PlaceTextPlate(Text text)
    {
        if (text == null)
            return;
        // ログは LogClip の外（パネル）に板を置く。Clip 内に作ると前列が左に切れる。
        RectTransform sourceRect = text.rectTransform;
        Transform parent = text.transform.parent;
        if (text == _logText && _logClip != null)
        {
            sourceRect = _logClip;
            parent = _logClip.parent;
        }
        string name = "Image" + text.gameObject.name + "Back";
        Transform existing = parent != null ? parent.Find(name) : null;
        RectTransform back;
        if (existing == null)
        {
            Image image = CreateImage(name, parent, new Color(0f, 0f, 0f, 0.7f));
            image.raycastTarget = false;
            back = image.rectTransform;
        }
        else
            back = existing as RectTransform;

        back.anchorMin = sourceRect.anchorMin;
        back.anchorMax = sourceRect.anchorMax;
        back.pivot = sourceRect.pivot;
        back.anchoredPosition = sourceRect.anchoredPosition;
        back.sizeDelta = sourceRect.sizeDelta;
        if (text == _header)
        {
            Image plate = back.GetComponent<Image>();
            if (plate != null)
                plate.color = HeaderBackColor;
            EnsureHeaderFill(back);
        }

        int textIndex = sourceRect.GetSiblingIndex();
        int backIndex = back.GetSiblingIndex();
        int desired = backIndex < textIndex ? textIndex - 1 : textIndex;
        if (backIndex != desired)
            back.SetSiblingIndex(desired);
    }

    // いま戦っている100階を満タンにする。緑がいまの階、その後ろの灰色が、その区間での最高クリア階
    void SetHeaderProgress(int floor)
    {
        int current = floor > 0 ? floor : 0;
        int windowStart = current > 0
            ? ChallengeRules.RangeStartOf(current)
            : 1;
        int reached = current;
        if (_production != null && _battleStageIndex > 0)
        {
            if (current <= 0)
                windowStart = _production.GetBattleFloorWindowStart(_battleStageIndex);
            int cleared = _production.GetHighestClearedBattleFloor(_battleStageIndex);
            if (cleared > reached)
                reached = cleared;
        }
        int windowEnd = windowStart + Constants.BATTLE_STAGE_FLOOR_MAX - 1;
        if (reached > windowEnd)
            reached = windowEnd;
        _headerRate = HeaderRate(current, windowStart);
        _headerRecordRate = HeaderRate(reached, windowStart);
        ApplyHeaderFill();
    }

    static float HeaderRate(int floor, int windowStart)
    {
        if (windowStart < 1)
            windowStart = 1;
        int local = floor - (windowStart - 1);
        float rate = 0f;
        if (local > 0)
            rate = local / (float)Constants.BATTLE_STAGE_FLOOR_MAX;
        if (rate < 0f)
            rate = 0f;
        if (rate > 1f)
            rate = 1f;
        return rate;
    }

    void EnsureHeaderFill(RectTransform back)
    {
        _headerRecord = EnsureHeaderBar(back, "Record", HeaderRecordColor);
        _headerFill = EnsureHeaderBar(back, "Fill", HeaderFillColor);
        if (_headerFill != null)
            _headerFill.transform.SetAsLastSibling();
        ApplyHeaderFill();
    }

    Image EnsureHeaderBar(RectTransform back, string name, Color color)
    {
        Transform existing = back.Find(name);
        Image image;
        if (existing == null)
        {
            image = CreateImage(name, back, color);
            image.raycastTarget = false;
        }
        else
            image = existing.GetComponent<Image>();
        if (image != null)
            image.color = color;
        return image;
    }

    void ApplyHeaderFill()
    {
        PlaceHeaderBar(_headerRecord, _headerRecordRate);
        PlaceHeaderBar(_headerFill, _headerRate);
    }

    static void PlaceHeaderBar(Image image, float rate)
    {
        if (image == null)
            return;
        if (rate < 0f)
            rate = 0f;
        if (rate > 1f)
            rate = 1f;
        RectTransform fill = image.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(rate, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        fill.pivot = new Vector2(0f, 0.5f);
    }

    float BattleTextWidth()
    {
        RectTransform rect = _root != null ? _root.GetComponent<RectTransform>() : null;
        float width = rect != null ? rect.rect.width : 0f;
        if (width < 8f && rect != null)
            width = rect.sizeDelta.x;
        if (width < 8f)
            width = 1080f;
        return width - 24f;
    }

    // クエストボタン、達成率、一覧はバトル画面の外に置く。バトルを閉じていても見える。
    void BuildQuestAccess()
    {
        Transform canvas = _root.transform.parent != null ? _root.transform.parent : _root.transform;
        GameObject overlay = new GameObject("PanelQuestAccess", typeof(RectTransform));
        overlay.transform.SetParent(canvas, false);
        Stretch(overlay.GetComponent<RectTransform>());
        _questOverlay = overlay.transform;

        RectTransform battleRect = _root.GetComponent<RectTransform>();
        Vector2 battlePos = battleRect != null ? battleRect.anchoredPosition : new Vector2(0f, 745f);
        BuildQuestBanner(battlePos);

        Button quest = CreateButton("ButtonBattleQuest", "クエスト", new Color(0.62f, 0.46f, 0.16f, 1f), _questOverlay);
        PlaceRect(quest.GetComponent<RectTransform>(), battlePos.x + 430f, battlePos.y + 177f, 150f, 150f);
        quest.onClick.AddListener(ToggleQuest);
        BuildQuestBadge(quest.transform);

        Button settings = CreateButton("ButtonSettings", "設定", new Color(0.30f, 0.34f, 0.42f, 1f), _questOverlay);
        PlaceRect(settings.GetComponent<RectTransform>(), battlePos.x - 430f, battlePos.y + 207f, 150f, 50f);
        Text settingsLabel = settings.GetComponentInChildren<Text>();
        if (settingsLabel != null)
            settingsLabel.fontSize = 28;
        settings.onClick.AddListener(ToggleSettings);

        Button message = CreateButton("ButtonMessage", "メッセージ", new Color(0.22f, 0.55f, 0.38f, 1f), _questOverlay);
        PlaceRect(message.GetComponent<RectTransform>(), battlePos.x + 430f, battlePos.y - 65f, 150f, 90f);
        Text messageLabel = message.GetComponentInChildren<Text>();
        if (messageLabel != null)
            messageLabel.fontSize = 31;
        message.onClick.AddListener(ToggleMessage);
        _messageButton = message.gameObject;
        BuildMessageBadge(message.transform);

        Button items = CreateButton("ButtonItemList", "アイテム一覧", new Color(0.55f, 0.36f, 0.22f, 1f), _questOverlay);
        PlaceRect(items.GetComponent<RectTransform>(), battlePos.x + 430f, battlePos.y - 172f, 150f, 96f);
        Text itemLabel = items.GetComponentInChildren<Text>();
        if (itemLabel != null)
        {
            itemLabel.fontSize = 22;
            itemLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            itemLabel.verticalOverflow = VerticalWrapMode.Truncate;
        }
        items.onClick.AddListener(ToggleItems);

        Button story = CreateButton("ButtonStory", "ストーリー", new Color(0.28f, 0.32f, 0.55f, 1f), _questOverlay);
        PlaceRect(story.GetComponent<RectTransform>(), battlePos.x + 430f, battlePos.y - 280f, 150f, 96f);
        Text storyLabel = story.GetComponentInChildren<Text>();
        if (storyLabel != null)
        {
            storyLabel.fontSize = 26;
            storyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            storyLabel.verticalOverflow = VerticalWrapMode.Truncate;
        }
        story.onClick.AddListener(ToggleStory);
        BuildStoryBadge(story.transform);

        _questBoard = new QuestBoard();
        _questBoard.Build(_questOverlay, _font, _production);
        _settings = new SettingsBoard();
        _settings.Build(_questOverlay, _font, ApplySpeedCap, WatchBattleSpeed8, ApplyAdWatchConfirm, ApplyKeepAwake, ApplyReturnToBattleStage, PushSettingsSave, PushSettingsDeleteSave, PushSettingsTestRgb, PushSettingsTestPixels, PushSettingsTestOwned, PushSettingsTestGachaTickets, PushSettingsTestExportSave, PushSettingsTestImportSave);
        _messages = new MessageBoard();
        _messages.Build(_questOverlay, _font, _production);
        _items = new ItemBoard();
        _items.Build(_questOverlay, _font, _production);
        _storyBoard = new StoryBoard();
        _storyBoard.Build(_questOverlay, _font, _production);
        RefreshMessageButton();
        BringQuestForward();
    }

    void BuildQuestBanner(Vector2 battlePos)
    {
        Image track = CreateImage("ImageBattleQuestBanner", _questOverlay, new Color(0.10f, 0.12f, 0.16f, 0.95f));
        PlaceRect(track.rectTransform, battlePos.x, battlePos.y + 250f, BattleTextWidth(), 50f);
        Button banner = track.gameObject.AddComponent<Button>();
        banner.targetGraphic = track;
        banner.onClick.AddListener(ToggleQuest);
        GameAudio.BindUi(banner);
        _questBanner = track.gameObject;

        _questBannerFill = CreateImage("Fill", track.transform, new Color(0.32f, 0.72f, 0.4f, 1f));
        RectTransform fillRect = _questBannerFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillRect.pivot = new Vector2(0f, 0.5f);
        _questBannerFill.raycastTarget = false;

        GameObject clipObject = new GameObject("Clip", typeof(RectTransform), typeof(RectMask2D));
        clipObject.transform.SetParent(track.transform, false);
        _questBannerClip = clipObject.GetComponent<RectTransform>();
        Stretch(_questBannerClip);
        _questBannerClip.offsetMin = new Vector2(QuestBannerPad, 0f);
        _questBannerClip.offsetMax = new Vector2(-QuestBannerPad, 0f);

        _questBannerText = CreateText("Text", clipObject.transform, 24, TextAnchor.MiddleCenter);
        _questBannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
        _questBannerText.verticalOverflow = VerticalWrapMode.Overflow;
        _questBannerText.raycastTarget = false;
        Outline outline = _questBannerText.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1f, -1f);
        _questBanner.SetActive(false);
    }

    void BuildQuestBadge(Transform quest)
    {
        Image badge = CreateImage("ImageQuestBadge", quest, new Color(0.86f, 0.16f, 0.16f, 1f));
        badge.sprite = CircleSprite();
        badge.raycastTarget = false;
        RectTransform rect = badge.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-26f, -26f);
        rect.sizeDelta = new Vector2(40f, 40f);
        _questBadge = badge.gameObject;

        _questBadgeText = CreateText("Text", badge.transform, 22, TextAnchor.MiddleCenter);
        Stretch(_questBadgeText.rectTransform);
        _questBadgeText.raycastTarget = false;
        _questBadgeText.resizeTextForBestFit = true;
        _questBadgeText.resizeTextMinSize = 14;
        _questBadgeText.resizeTextMaxSize = 22;
        _questBadge.SetActive(false);
    }

    static Sprite CircleSprite()
    {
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
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    void RefreshQuestBanner()
    {
        if (_questBanner == null || _production == null)
            return;
        _production.CollectVisibleQuests(_questCandidates);
        int claimable = 0;
        for (int i = 0; i < _questCandidates.Count; i++)
        {
            QuestDef def = _questCandidates[i];
            if (def != null && _production.IsQuestClaimable(def))
                claimable++;
        }
        if (_production.DailyQuests != null)
            claimable += _production.DailyQuests.ClaimableCount();
        QuestDef shown = _production.DisplayQuest(_questCandidates);
        RefreshQuestBadge(claimable);
        // ロックした系統を優先し、なければ出ている未受取の最小番号。
        if (shown == null)
        {
            _questBanner.SetActive(false);
            _questBannerTitle = "";
            return;
        }
        _questBanner.SetActive(true);
        string title = _production.MaskLockedStageNames(shown.Title);
        bool titleChanged = !string.Equals(_questBannerTitle, title, StringComparison.Ordinal);
        if (titleChanged)
        {
            _questBannerTitle = title;
            _questBannerText.text = title;
        }
        bool cleared = _production.IsQuestCleared(shown);
        _questBannerFill.color = cleared
            ? new Color(0.95f, 0.78f, 0.18f, 1f)
            : new Color(0.32f, 0.72f, 0.4f, 1f);
        float rate = _production.QuestBar(shown);
        if (rate < 0f)
            rate = 0f;
        if (rate > 1f)
            rate = 1f;
        _questBannerFill.rectTransform.anchorMax = new Vector2(rate, 1f);
        LayoutQuestBannerMarquee(titleChanged);
    }

    // 長いタイトルは左へ流し、末尾まで見せたら先頭へ戻す。
    void LayoutQuestBannerMarquee(bool restart)
    {
        if (_questBannerText == null || _questBannerClip == null || _questBanner == null || !_questBanner.activeSelf)
            return;
        Canvas.ForceUpdateCanvases();
        float view = _questBannerClip.rect.width;
        if (view < 8f)
            view = Mathf.Max(8f, _questBanner.GetComponent<RectTransform>().rect.width - QuestBannerPad * 2f);
        float textWidth = _questBannerText.preferredWidth;
        if (textWidth < 8f && !string.IsNullOrEmpty(_questBannerText.text))
            textWidth = _questBannerText.fontSize * _questBannerText.text.Length * 0.55f;
        _questBannerViewWidth = view;
        _questBannerTextWidth = textWidth;
        bool scroll = textWidth > view + 1f;
        RectTransform textRect = _questBannerText.rectTransform;
        if (!scroll)
        {
            _questBannerScroll = false;
            _questBannerOffset = 0f;
            _questBannerHold = 0f;
            _questBannerPhase = 0;
            _questBannerText.alignment = TextAnchor.MiddleCenter;
            textRect.anchorMin = new Vector2(0.5f, 0f);
            textRect.anchorMax = new Vector2(0.5f, 1f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(textWidth, 0f);
            textRect.anchoredPosition = Vector2.zero;
            return;
        }

        _questBannerText.alignment = TextAnchor.MiddleLeft;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(0f, 1f);
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.sizeDelta = new Vector2(textWidth, 0f);
        if (restart || !_questBannerScroll)
        {
            _questBannerScroll = true;
            _questBannerOffset = 0f;
            _questBannerHold = QuestBannerStartHold;
            _questBannerPhase = 0;
        }
        float max = textWidth - view;
        if (_questBannerOffset > max)
            _questBannerOffset = max;
        if (_questBannerOffset < 0f)
            _questBannerOffset = 0f;
        textRect.anchoredPosition = new Vector2(-_questBannerOffset, 0f);
    }

    void TickQuestBannerMarquee()
    {
        if (!_questBannerScroll || _questBannerText == null || _questBannerClip == null)
            return;
        if (_questBanner == null || !_questBanner.activeInHierarchy)
            return;
        float view = _questBannerClip.rect.width;
        if (Mathf.Abs(view - _questBannerViewWidth) > 0.5f)
            LayoutQuestBannerMarquee(false);
        if (!_questBannerScroll)
            return;
        float max = _questBannerTextWidth - _questBannerViewWidth;
        if (max <= 0f)
            return;
        float dt = Time.unscaledDeltaTime;
        if (_questBannerHold > 0f)
        {
            _questBannerHold -= dt;
            return;
        }
        if (_questBannerPhase == 0)
        {
            _questBannerOffset += QuestBannerScrollSpeed * dt;
            if (_questBannerOffset >= max)
            {
                _questBannerOffset = max;
                _questBannerHold = QuestBannerEndHold;
                _questBannerPhase = 1;
            }
        }
        else
        {
            _questBannerOffset = 0f;
            _questBannerHold = QuestBannerStartHold;
            _questBannerPhase = 0;
        }
        _questBannerText.rectTransform.anchoredPosition = new Vector2(-_questBannerOffset, 0f);
    }

    void RefreshQuestBadge(int claimable)
    {
        if (_questBadge == null)
            return;
        if (claimable <= 0)
        {
            _questBadge.SetActive(false);
            return;
        }
        _questBadge.SetActive(true);
        if (_questBadgeText != null)
            _questBadgeText.text = claimable.ToString();
    }

    void ToggleQuest()
    {
        if (_questBoard == null)
            return;
        if (_questBoard.IsOpen)
            _questBoard.Close();
        else
        {
            if (_settings != null && _settings.IsOpen)
                _settings.Close();
            if (_messages != null && _messages.IsOpen)
                _messages.Close();
            if (_items != null && _items.IsOpen)
                _items.Close();
            CloseStory();
            _questBoard.Open();
        }
    }

    void ToggleSettings()
    {
        if (_settings == null)
            return;
        if (_settings.IsOpen)
            _settings.Close();
        else
        {
            if (_questBoard != null && _questBoard.IsOpen)
                _questBoard.Close();
            if (_messages != null && _messages.IsOpen)
                _messages.Close();
            if (_items != null && _items.IsOpen)
                _items.Close();
            CloseStory();
            _settings.Open(
                SpeedCap(),
                AdWatchConfirm(),
                ScreenAwake.Enabled,
                ReturnToBattleStage(),
                Speed8Active(),
                Speed8RemainingMs(),
                _production != null && _production.IsBattleSpeed16Unlocked());
        }
    }

    public bool MessageBoardOpen()
    {
        return _messages != null && _messages.IsOpen;
    }

    public string ViewingMessageTalkId()
    {
        if (_messages == null)
            return "";
        return _messages.OpenTalkId;
    }

    public void OnMessagesChanged(bool added)
    {
        RefreshMessageButton();
        if (added && _messages != null && _messages.IsOpen && (_production == null || !_production.IsSaving))
            _messages.Refresh();
    }

    public void RefreshOpenMessage()
    {
        if (_messages != null && _messages.IsOpen)
            _messages.RefreshTimers();
    }

    public void TickOpenMessage()
    {
        if (_messages != null && _messages.IsOpen)
            _messages.TickBondClock();
    }

    public void RefreshMessageButton()
    {
        bool show = _production != null && _production.Messages != null && _production.Messages.AnyVisible();
        if (_messageButton != null)
            _messageButton.SetActive(show);
        PlaceItemButton();
        int badge = show && _production.Messages != null ? _production.Messages.BadgeCount() : 0;
        if (_messageBadge != null)
        {
            if (badge <= 0)
                _messageBadge.SetActive(false);
            else
            {
                _messageBadge.SetActive(true);
                if (_messageBadgeText != null)
                    _messageBadgeText.text = badge.ToString();
            }
        }
        RefreshStoryButton();
        NoteMessageBadge(badge, show);
    }

    // 起動時に既にある未読では震えない。そのあとの増加だけ知らせる。
    public void ArmMessageNotify()
    {
        _messageNotifyArmed = true;
        _messageBadgeCount = _production != null && _production.Messages != null && _production.Messages.AnyVisible()
            ? _production.Messages.BadgeCount()
            : 0;
    }

    void NoteMessageBadge(int badge, bool show)
    {
        int previous = _messageBadgeCount;
        _messageBadgeCount = badge;
        if (!show)
        {
            StopMessageShake();
            return;
        }
        if (_messageNotifyArmed && badge > previous)
            BeginMessageShake();
    }

    void BeginMessageShake()
    {
        _messageShakeLeft = MessageShakeSeconds;
        GameAudio.PlayMessage();
    }

    void StopMessageShake()
    {
        _messageShakeLeft = 0f;
        RectTransform rect = MessageButtonRect();
        if (rect != null)
            rect.localRotation = Quaternion.identity;
    }

    void TickMessageShake()
    {
        if (_messageShakeLeft <= 0f)
            return;
        RectTransform rect = MessageButtonRect();
        if (rect == null)
        {
            _messageShakeLeft = 0f;
            return;
        }
        _messageShakeLeft -= Time.unscaledDeltaTime;
        if (_messageShakeLeft <= 0f)
        {
            _messageShakeLeft = 0f;
            rect.localRotation = Quaternion.identity;
            return;
        }
        float u = 1f - (_messageShakeLeft / MessageShakeSeconds);
        float angle = Mathf.Sin(u * Mathf.PI * 6f) * MessageShakeDegrees;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    RectTransform MessageButtonRect()
    {
        return _messageButton != null ? _messageButton.transform as RectTransform : null;
    }

    public void CloseMessages()
    {
        if (_messages != null && _messages.IsOpen)
            _messages.Close();
    }

    void ToggleMessage()
    {
        if (_messages == null)
            return;
        if (_messages.IsOpen)
            _messages.Close();
        else
        {
            if (_questBoard != null && _questBoard.IsOpen)
                _questBoard.Close();
            if (_settings != null && _settings.IsOpen)
                _settings.Close();
            if (_items != null && _items.IsOpen)
                _items.Close();
            CloseStory();
            _messages.Open();
        }
    }

    void PlaceItemButton()
    {
        if (_questOverlay == null)
            return;
        RectTransform items = _questOverlay.Find("ButtonItemList") as RectTransform;
        RectTransform message = _questOverlay.Find("ButtonMessage") as RectTransform;
        RectTransform quest = _questOverlay.Find("ButtonBattleQuest") as RectTransform;
        if (items == null)
            return;
        const float gap = 12f;
        RectTransform above = message != null && message.gameObject.activeSelf ? message : quest;
        if (above == null)
            return;
        float itemY = above.anchoredPosition.y - above.sizeDelta.y * 0.5f - gap - items.sizeDelta.y * 0.5f;
        items.anchoredPosition = new Vector2(above.anchoredPosition.x, itemY);
        PlaceStoryButton(_questOverlay, items);
    }

    static void PlaceStoryButton(Transform parent, RectTransform above)
    {
        if (parent == null || above == null)
            return;
        RectTransform story = parent.Find("ButtonStory") as RectTransform;
        if (story == null)
            return;
        const float gap = 12f;
        float y = above.anchoredPosition.y - above.sizeDelta.y * 0.5f - gap - story.sizeDelta.y * 0.5f;
        story.anchoredPosition = new Vector2(above.anchoredPosition.x, y);
    }

    public void TryPlayOpening()
    {
        if (_storyBoard == null || _production == null || _production.Story == null)
            return;
        if (_production.Story.OpeningSeen)
            return;
        _storyBoard.OpenOpening();
    }

    void ToggleStory()
    {
        if (_storyBoard == null || _storyBoard.IsOpening)
            return;
        if (_storyBoard.IsOpen)
            _storyBoard.Close();
        else
        {
            if (_questBoard != null && _questBoard.IsOpen)
                _questBoard.Close();
            if (_settings != null && _settings.IsOpen)
                _settings.Close();
            if (_messages != null && _messages.IsOpen)
                _messages.Close();
            if (_items != null && _items.IsOpen)
                _items.Close();
            _storyBoard.Open();
        }
    }

    void CloseStory()
    {
        if (_storyBoard != null && _storyBoard.IsOpen && !_storyBoard.IsOpening)
            _storyBoard.Close();
    }

    public void RefreshStoryButton()
    {
        bool show = _production != null && _production.Story != null && _production.Story.HasUnreadViewable(_production);
        if (_storyBadge != null)
            _storyBadge.SetActive(show);
    }

    void ToggleItems()
    {
        if (_items == null)
            return;
        if (_items.IsOpen)
            _items.Close();
        else
        {
            if (_questBoard != null && _questBoard.IsOpen)
                _questBoard.Close();
            if (_settings != null && _settings.IsOpen)
                _settings.Close();
            if (_messages != null && _messages.IsOpen)
                _messages.Close();
            CloseStory();
            _items.Open();
        }
    }

    public void RefreshItemBoard()
    {
        if (_items != null)
            _items.Refresh();
    }

    void BuildCharmIcon()
    {
        if (_withdrawButton == null || _charmIcon != null)
            return;
        Image icon = CreateImage("ImageEnmusubiCharm", _withdrawButton.transform, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Sprite sprite = ItemImages.Enmusubi();
        if (sprite != null)
            icon.sprite = sprite;
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.82f, 0.82f);
        rect.anchoredPosition = new Vector2(22f, -24f);
        rect.sizeDelta = new Vector2(68f, 68f);
        _charmIcon = icon.gameObject;
        _charmIcon.SetActive(false);
    }

    public void RefreshCharmIcon()
    {
        if (_charmIcon == null)
            return;
        bool on = _production != null && _production.IsEnmusubiArmed();
        Image icon = _charmIcon.GetComponent<Image>();
        if (on && icon != null && icon.sprite == null)
        {
            Sprite sprite = ItemImages.Enmusubi();
            if (sprite != null)
                icon.sprite = sprite;
        }
        _charmIcon.SetActive(on && icon != null && icon.sprite != null);
    }

    void BuildMessageBadge(Transform message)
    {
        Image badge = CreateImage("ImageMessageBadge", message, new Color(0.86f, 0.16f, 0.16f, 1f));
        badge.sprite = CircleSprite();
        badge.raycastTarget = false;
        RectTransform rect = badge.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-18f, -18f);
        rect.sizeDelta = new Vector2(36f, 36f);
        _messageBadge = badge.gameObject;
        _messageBadgeText = CreateText("Text", badge.transform, 23, TextAnchor.MiddleCenter);
        Stretch(_messageBadgeText.rectTransform);
        _messageBadgeText.raycastTarget = false;
        _messageBadge.SetActive(false);
    }

    void BuildStoryBadge(Transform story)
    {
        Image badge = CreateImage("ImageStoryBadge", story, new Color(0.86f, 0.16f, 0.16f, 1f));
        badge.sprite = CircleSprite();
        badge.raycastTarget = false;
        RectTransform rect = badge.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-18f, -18f);
        rect.sizeDelta = new Vector2(28f, 28f);
        _storyBadge = badge.gameObject;
        _storyBadge.SetActive(false);
    }

    // 速度を一度も切り替えていないあいだ、解放後の速度ボタンを点滅させる。
    void TickSpeedHint()
    {
        if (_fastButton == null)
            return;
        bool hint = _production != null
            && _production.IsMainFeatureOpen(MainFeature.BattleSpeed)
            && !_production.HasTouchedBattleSpeed();
        if (!hint)
        {
            if (_speedHintOn && _speedHintGroup != null)
                _speedHintGroup.alpha = 1f;
            _speedHintOn = false;
            return;
        }
        if (_speedHintGroup == null)
        {
            _speedHintGroup = _fastButton.GetComponent<CanvasGroup>();
            if (_speedHintGroup == null)
                _speedHintGroup = _fastButton.gameObject.AddComponent<CanvasGroup>();
        }
        _speedHintOn = true;
        float wave = Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.5f) * 0.5f + 0.5f;
        _speedHintGroup.alpha = Mathf.Lerp(0.15f, 1f, wave);
    }

    void TickSpeedUnlock()
    {
        if (_production == null)
            return;
        bool using8 = _running && BattleSpeed() == 8;
        bool expired = false;
        if (using8)
            expired = _production.TickBattleSpeed8Use(Time.unscaledDeltaTime);
        else if (_speed8Using)
            _production.FlushBattleSpeed8Use();
        _speed8Using = using8 && !expired;
        int cap = _production.GetBattleSpeedCap();
        if (expired || _battleSpeed > cap)
            ApplySavedSpeed(_production.GetBattleSpeed());
        PaintSpeedRemain(using8 && !expired && _production.BattleSpeed8RemainingMs() > 0);
        if (_settings != null && _settings.IsOpen)
            _settings.SyncSpeed(
                cap,
                _production.IsBattleSpeed8Active(),
                _production.BattleSpeed8RemainingMs(),
                _production.IsBattleSpeed16Unlocked());
    }

    public void RefreshExpBoostLabel()
    {
        _expBoostShown = -1;
        PaintExpBoostRemain();
    }

    void EnsureExpBoostLabel()
    {
        if (_expBoostLabel != null || _frontHost == null)
            return;
        _expBoostLabel = CreateText("TextBattleExpBoost", _frontHost, 22, TextAnchor.MiddleLeft);
        _expBoostLabel.color = new Color(0.45f, 1f, 0.42f, 1f);
        _expBoostLabel.fontStyle = FontStyle.Bold;
        _expBoostLabel.raycastTarget = false;
        _expBoostLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        _expBoostLabel.verticalOverflow = VerticalWrapMode.Overflow;
        Outline outline = _expBoostLabel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.05f, 0.28f, 0.08f, 0.95f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        RectTransform rect = _expBoostLabel.rectTransform;
        // ログ切替ボタンの真上。
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(4f, 4f);
        rect.sizeDelta = new Vector2(220f, 30f);
        _expBoostLabel.gameObject.SetActive(false);
    }

    void PaintExpBoostRemain()
    {
        EnsureExpBoostLabel();
        if (_expBoostLabel == null)
            return;
        long ms = _production != null ? _production.ExpBoost2RemainingMs() : 0;
        if (ms <= 0)
        {
            _expBoostShown = -1;
            if (_expBoostLabel.gameObject.activeSelf)
                _expBoostLabel.gameObject.SetActive(false);
            return;
        }
        int total = (int)((ms + 999L) / 1000L);
        if (total < 0)
            total = 0;
        if (!_expBoostLabel.gameObject.activeSelf)
            _expBoostLabel.gameObject.SetActive(true);
        if (total == _expBoostShown)
            return;
        _expBoostShown = total;
        int minute = total / 60;
        int second = total % 60;
        _expBoostLabel.text = "Exp×2  " + minute.ToString() + ":" + second.ToString("00");
    }

    void PaintSpeedRemain(bool show)
    {
        if (_speedRemain == null)
            return;
        if (!show)
        {
            _speedRemainShown = -1;
            if (_speedRemain.gameObject.activeSelf)
                _speedRemain.gameObject.SetActive(false);
            PlaceRushLabel();
            return;
        }
        long ms = _production != null ? _production.BattleSpeed8RemainingMs() : 0;
        int total = (int)((ms + 999L) / 1000L);
        if (total < 0)
            total = 0;
        if (!_speedRemain.gameObject.activeSelf)
            _speedRemain.gameObject.SetActive(true);
        if (total == _speedRemainShown)
            return;
        _speedRemainShown = total;
        int minutes = total / 60;
        int seconds = total % 60;
        _speedRemain.text = minutes.ToString("00") + ":" + seconds.ToString("00");
        PlaceRushLabel();
    }

    bool Speed8Active()
    {
        return _production != null && _production.IsBattleSpeed8Active();
    }

    long Speed8RemainingMs()
    {
        return _production == null ? 0 : _production.BattleSpeed8RemainingMs();
    }

    void WatchBattleSpeed8()
    {
        if (_production == null)
            return;
        _production.WatchBattleSpeed8Ad(RefreshSpeedChoice);
    }

    public void RefreshSpeedChoice()
    {
        if (_production == null)
            return;
        ApplySavedSpeed(_production.GetBattleSpeed());
        if (_settings != null && _settings.IsOpen)
            _settings.SyncSpeed(
                _production.GetBattleSpeedCap(),
                _production.IsBattleSpeed8Active(),
                _production.BattleSpeed8RemainingMs(),
                _production.IsBattleSpeed16Unlocked());
    }

    void ApplySpeedCap(int cap)
    {
        if (_production == null)
            return;
        _production.SetBattleSpeedCap(cap);
        ApplySavedSpeed(_production.GetBattleSpeed());
        _production.SaveGame();
    }

    bool AdWatchConfirm()
    {
        return _production != null && _production.GetAdWatchConfirm();
    }

    void ApplyAdWatchConfirm(bool confirm)
    {
        if (_production == null)
            return;
        _production.SetAdWatchConfirm(confirm);
        _production.SaveGame();
    }

    void ApplyKeepAwake(bool keep)
    {
        ScreenAwake.Enabled = keep;
    }

    bool ReturnToBattleStage()
    {
        return _production == null || _production.GetReturnToBattleStage();
    }

    void ApplyReturnToBattleStage(bool enabled)
    {
        if (_production == null)
            return;
        _production.SetReturnToBattleStage(enabled);
        _production.SaveGame();
    }

    void PushSettingsSave()
    {
        if (_production == null || _settings == null)
            return;
        bool saved = _production.SaveGame();
        _settings.SetSaveStatus(saved ? "保存しました" : "保存できませんでした");
    }

    // RELEASE_REMOVE_TEST_GRANTS: 設定画面のテストボタン。エディタと Development Build だけ実行する。
    void PushSettingsTestRgb()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantFromSettings(() => _production.DebugGrantRgb(10000), "RGBを+10000しました");
#endif
    }

    void PushSettingsTestPixels()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantFromSettings(() => _production.DebugGrantAllPixels(100), "全ピクセルを+100しました");
#endif
    }

    void PushSettingsTestOwned()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantFromSettings(() => _production.DebugGrantOwned(10), "所持数を+10しました");
#endif
    }

    void PushSettingsTestGachaTickets()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        GrantFromSettings(() => _production.DebugGrantGachaTickets(10), "ガチャチケットを+10しました");
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 設定画面のテスト用セーブファイル。エディタと Development Build だけ実行する。
    void PushSettingsTestExportSave()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_production == null || _settings == null)
            return;
        _production.ExportTestSave(message =>
        {
            if (_settings != null)
                _settings.SetSaveStatus(message);
        });
#endif
    }

    // RELEASE_REMOVE_TEST_GRANTS: 設定画面のテスト用セーブファイル。エディタと Development Build だけ実行する。
    void PushSettingsTestImportSave()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_production == null || _settings == null)
            return;
        _production.ConfirmImportTestSave(message =>
        {
            if (_settings != null)
                _settings.SetSaveStatus(message);
        });
#endif
    }

    void GrantFromSettings(Action grant, string message)
    {
        if (_production == null || _settings == null || grant == null)
            return;
        grant();
        bool saved = _production.SaveGame();
        _settings.SetSaveStatus(saved ? message : "追加しましたが保存できませんでした");
    }

    void PushSettingsDeleteSave()
    {
        if (_production == null || _settings == null)
            return;
        _production.ConfirmDeleteSave(() =>
        {
            if (_settings != null)
                _settings.SetSaveStatus("セーブを削除しました");
        });
    }

    void BuildBattlePeople()
    {
        int count = Constants.BATTLE_PERSON_SLOT_NUM;
        _battlePeople = new Image[count + 1];
        int size = _config.FormationSize;
        float pitch = 78f;
        float cell = 70f;
        float allyLeft = -170f + (1 - 2) * pitch;
        float px = allyLeft - pitch;
        for (int slot = 1; slot <= count; slot++)
        {
            int y = slot <= size ? slot : size;
            float py = UnitRowY(y, size);
            Image image = CreateImage("ImageBattlePerson" + slot.ToString(), _root.transform, new Color(0.15f, 0.15f, 0.18f, 0.35f));
            PlaceRect(image.rectTransform, px, py, cell, cell);
            image.preserveAspect = true;
            image.raycastTarget = false;
            _battlePeople[slot] = image;
        }
    }

    void ShowBattlePeople(int setIndex)
    {
        if (_battlePeople == null || _production == null)
            return;
        bool open = _production.IsBattleAuthorPlacementOpen();
        for (int slot = 1; slot < _battlePeople.Length; slot++)
        {
            Image image = _battlePeople[slot];
            if (image == null)
                continue;
            if (image.gameObject.activeSelf != open)
                image.gameObject.SetActive(open);
            if (!open)
                continue;
            PersonClass person = _production.GetPerson((int)_production.GetBattlePartyPerson(setIndex, slot));
            Sprite portrait = person != null ? PersonPortraits.SpriteOf(person.Id) : null;
            if (portrait != null)
            {
                image.sprite = portrait;
                image.color = Color.white;
            }
            else if (person != null)
            {
                image.sprite = null;
                image.color = ControllerProduction.PersonColor(person.Id);
            }
            else
            {
                image.sprite = null;
                image.color = new Color(0.15f, 0.15f, 0.18f, 0.35f);
            }
            if (person == null)
            {
                PersonSkillBar.Hide(image.transform);
                continue;
            }
            int level = person.BattleLevel < 1 ? 1 : person.BattleLevel;
            PersonBalanceConfig balance = _production.GetPersonBalance();
            double exponent = balance != null ? balance.BattleExpExponent : 1.7;
            long need = PersonFormulas.ExpToNext(level, exponent, balance);
            PersonSkillBar.ShowInside(image.transform, level, person.BattleExp, need);
        }
    }

    void BuildGrid(CellView[,] cells, float originX)
    {
        int size = _config.FormationSize;
        float pitch = 78f;
        float cell = 70f;
        for (int x = 1; x <= size; x++)
        {
            for (int y = 1; y <= size; y++)
            {
                float px = originX + (x - 2) * pitch;
                float py = UnitRowY(y, size);
                string side = cells == _allies ? "A" : "E";
                string suffix = side + x.ToString() + y.ToString();
                Image image = CreateImage("ImageBattleCell" + suffix, _root.transform, EmptyCellColor);
                PlaceRect(image.rectTransform, px, py, cell, cell);
                image.preserveAspect = true;
                image.raycastTarget = false;

                Image portrait = CreateImage("Portrait", image.transform, Color.white);
                PlaceRect(portrait.rectTransform, 0f, 0f, cell, cell);
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                portrait.gameObject.SetActive(false);
                if (cells != _allies)
                    portrait.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

                Image infoBack = CreateImage("ImageBattleInfo" + suffix, image.transform, new Color(0f, 0f, 0f, 0.62f));
                infoBack.raycastTarget = false;

                Slider hp = CreateGauge("SliderBattleHp" + suffix, image.transform, HpGaugeTrackColor, HpGaugeFillColor);
                Slider exp = CreateGauge("SliderBattleExp" + suffix, image.transform, new Color(0.05f, 0.22f, 0.08f, 1f), ExpGaugeFillColor);

                Text lives = CreateText("TextBattleLives" + suffix, image.transform, 16, TextAnchor.MiddleCenter);
                lives.color = Color.white;
                lives.supportRichText = true;
                lives.raycastTarget = false;
                lives.resizeTextForBestFit = true;
                lives.resizeTextMinSize = 8;
                lives.resizeTextMaxSize = 14;
                lives.horizontalOverflow = HorizontalWrapMode.Overflow;
                lives.verticalOverflow = VerticalWrapMode.Truncate;
                Outline outline = lives.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 1f);
                outline.effectDistance = new Vector2(1f, -1f);

                cells[x, y] = new CellView
                {
                    Image = image,
                    Portrait = portrait,
                    InfoBack = infoBack,
                    Lives = lives,
                    Hp = hp,
                    Exp = exp,
                    ExpFlash = FindGaugeFlash(exp),
                    Home = image.rectTransform.anchoredPosition
                };
                SetMetersVisible(cells[x, y], false, false);
            }
        }
    }

    const float MeterHeight = 7f;
    const float MeterGap = 1f;
    const float LivesHeight = 18f;

    static void SetMetersVisible(CellView view, bool show, bool showExp)
    {
        if (view.InfoBack != null)
            view.InfoBack.gameObject.SetActive(show);
        if (view.Lives != null)
            view.Lives.gameObject.SetActive(show);
        if (view.Hp != null)
            view.Hp.gameObject.SetActive(show);
        if (view.Exp != null)
            view.Exp.gameObject.SetActive(show && showExp);
    }

    static void LayoutMeters(CellView view, bool showExp)
    {
        int bars = 1;
        if (showExp && view.Exp != null)
            bars = 2;
        const float livesOverlap = 10f;
        float y = -((MeterHeight + MeterGap) * bars + (LivesHeight - livesOverlap));
        float stackBottom = y;
        if (showExp && view.Exp != null)
        {
            PlaceMeter(view.Exp.GetComponent<RectTransform>(), y, MeterHeight);
            y += MeterHeight + MeterGap;
        }
        if (view.Hp != null)
        {
            PlaceMeter(view.Hp.GetComponent<RectTransform>(), y, MeterHeight);
            y += MeterHeight + MeterGap;
        }
        float livesTop = y + LivesHeight;
        if (view.Lives != null)
        {
            RectTransform lives = view.Lives.rectTransform;
            lives.anchorMin = new Vector2(0f, 0f);
            lives.anchorMax = new Vector2(1f, 0f);
            lives.pivot = new Vector2(0.5f, 0f);
            lives.offsetMin = new Vector2(0f, y);
            lives.offsetMax = new Vector2(0f, livesTop);
        }
        if (view.InfoBack != null)
        {
            RectTransform back = view.InfoBack.rectTransform;
            back.anchorMin = new Vector2(0f, 0f);
            back.anchorMax = new Vector2(1f, 0f);
            back.pivot = new Vector2(0.5f, 0f);
            back.offsetMin = new Vector2(0f, stackBottom);
            back.offsetMax = new Vector2(0f, livesTop);
        }
    }

    static void PlaceMeter(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(3f, bottom);
        rect.offsetMax = new Vector2(-3f, bottom + height);
    }

    static void SetGauge(Slider gauge, long current, long max)
    {
        if (gauge == null)
            return;
        float amount = 0f;
        if (max > 0 && current > 0)
        {
            if (current >= max)
                amount = 1f;
            else
                amount = (float)((double)current / max);
        }
        gauge.SetValueWithoutNotify(amount);
    }

    static Image FindGaugeFlash(Slider gauge)
    {
        if (gauge == null)
            return null;
        Transform flash = gauge.transform.Find("Flash");
        if (flash != null)
            return flash.GetComponent<Image>();
        Image created = CreateImageStatic("Flash", gauge.transform, new Color(ExpGaugeFlashColor.r, ExpGaugeFlashColor.g, ExpGaugeFlashColor.b, 0f));
        created.raycastTarget = false;
        Stretch(created.rectTransform);
        created.enabled = false;
        return created;
    }

    static Image FindGaugeFill(Slider gauge)
    {
        if (gauge == null || gauge.fillRect == null)
            return null;
        return gauge.fillRect.GetComponent<Image>();
    }

    static Image CreateImageStatic(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = color;
        return image;
    }

    Slider CreateGauge(string name, Transform parent, Color trackColor, Color fillColor)
    {
        Image track = CreateImage(name, parent, trackColor);
        track.raycastTarget = false;
        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(track.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = Vector2.zero;
        fillAreaRect.offsetMax = Vector2.zero;

        Image fill = CreateImage("Fill", fillArea.transform, fillColor);
        fill.raycastTarget = false;
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        slider.fillRect = fillRect;
        slider.targetGraphic = track;
        ColorBlock colors = slider.colors;
        colors.disabledColor = Color.white;
        slider.colors = colors;
        slider.value = 1f;
        slider.SetValueWithoutNotify(0f);

        Image flash = CreateImage("Flash", track.transform, new Color(ExpGaugeFlashColor.r, ExpGaugeFlashColor.g, ExpGaugeFlashColor.b, 0f));
        flash.raycastTarget = false;
        Stretch(flash.rectTransform);
        flash.enabled = false;
        return slider;
    }

    Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = color;
        return image;
    }

    Text CreateText(string name, Transform parent, int size, TextAnchor anchor)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text text = obj.AddComponent<Text>();
        text.font = _font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Button CreateButton(string name, string label, Color color)
    {
        return CreateButton(name, label, color, _root.transform);
    }

    Button CreateButton(string name, string label, Color color, Transform parent)
    {
        Image image = CreateImage(name, parent, color);
        Button button = image.gameObject.AddComponent<Button>();
        Text text = CreateText("Text", image.transform, 22, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.text = label;
        text.color = Color.white;
        GameAudio.BindUi(button);
        return button;
    }

    static void PlaceRect(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public void NoteHospitalReturn(uint characterId)
    {
        if (characterId == 0)
            return;
        int cap = _config != null ? _config.MaxLives : BattleBalanceConfig.MaxOwnedCount;
        for (int i = 0; i < _units.Count; i++)
        {
            BattleUnit unit = _units[i];
            if (unit == null || !unit.IsAlly || unit.CharacterId != characterId)
                continue;
            if (unit.Lives < cap)
                unit.Lives++;
            return;
        }
    }

    sealed class RewardSink : IBattleRewardSink
    {
        readonly ControllerBattleClass _view;

        public RewardSink(ControllerBattleClass view)
        {
            _view = view;
        }

        public void GrantRgb(BattleUnit source, CharacterAttribute attribute, long amount)
        {
            if (_view._battleStageIndex == Constants.BATTLE_STAGE_GALLERY && amount > 0)
                amount = (amount + 1) / 2;
            if (_view._production != null)
                amount = _view._production.ScaleIdle(amount, IdleRewardState.BankBattleRgb);
            if (_view._production != null)
                _view._production.AddBattleRgb(attribute, amount);
            if (amount > 0)
                _view.QueueRgbFloat(source, attribute, amount);
        }

        public void GrantPixels(int r, int g, int b, long count)
        {
            if (_view._battleStageIndex == Constants.BATTLE_STAGE_GALLERY && count > 0)
                count = (count + 1) / 2;
            if (_view._production != null)
                count = _view._production.ScaleIdle(count, IdleRewardState.BankBattlePixel);
            _view._production.AddBattlePixels(r, g, b, count);
            if (count <= 0)
                return;
            _view._cuePixels = true;
            _view._cueR = r;
            _view._cueG = g;
            _view._cueB = b;
            _view._cuePixelCount = count;
        }

        public bool CanReceiveExp(BattleUnit ally)
        {
            return _view._production != null && _view._production.CanGainBattleExp(ally, _view._config);
        }

        public void GrantExp(BattleUnit ally, long exp)
        {
            if (_view._battleStageIndex == Constants.BATTLE_STAGE_GALLERY && exp > 0)
                exp = (exp + 1) / 2;
            if (_view._production != null)
                exp = _view._production.ScaleIdle(exp, IdleRewardState.BankBattleExp);
            if (_view._production != null)
                exp = _view._production.ApplyExpBoost2(exp);
            long beforeLevel = 1;
            long beforeExp = 0;
            long beforeNeed = 1;
            CharacterClass beforeCharacter = _view._production != null ? _view._production.GetCharacter(ally.CharacterId) : null;
            if (beforeCharacter != null && beforeCharacter.ID == ally.CharacterId)
            {
                beforeLevel = (long)beforeCharacter.Level;
                beforeExp = (long)beforeCharacter.Exp;
                beforeNeed = (long)beforeCharacter.ExpMax;
                if (beforeNeed < 1 && _view._config != null)
                    beforeNeed = _view._config.ExpToNext(beforeLevel, beforeCharacter.LevelExpBase(), beforeCharacter.Size, beforeCharacter.EasyLevelExp());
            }
            if (beforeLevel < 1)
                beforeLevel = 1;
            if (beforeExp < 0)
                beforeExp = 0;
            if (beforeNeed < 1)
                beforeNeed = 1;
            int levels = _view._production.GrantBattleExp(ally, exp, _view._config);
            if (exp > 0)
            {
                _view.AddLog(BattleLogFormat.Name(ally) + " 経験値 +" + UiNumber.Format(exp));
                _view.QueueExpFloat(ally, exp);
            }
            if (levels > 0)
            {
                _view.AddLog(BattleLogFormat.Name(ally) + " レベル " + levels.ToString() + " 上昇");
                CharacterClass afterCharacter = _view._production != null ? _view._production.GetCharacter(ally.CharacterId) : null;
                long afterLevel = beforeLevel + levels;
                long afterExp = 0;
                long afterNeed = beforeNeed;
                if (afterCharacter != null && afterCharacter.ID == ally.CharacterId)
                {
                    afterLevel = (long)afterCharacter.Level;
                    afterExp = (long)afterCharacter.Exp;
                    afterNeed = (long)afterCharacter.ExpMax;
                    if (afterNeed < 1 && _view._config != null)
                        afterNeed = _view._config.ExpToNext(afterLevel, afterCharacter.LevelExpBase(), afterCharacter.Size, afterCharacter.EasyLevelExp());
                }
                if (afterLevel < 1)
                    afterLevel = 1;
                if (afterExp < 0)
                    afterExp = 0;
                if (afterNeed < 1)
                    afterNeed = 1;
                float fromRatio = beforeNeed > 0 ? (float)((double)beforeExp / beforeNeed) : 0f;
                float afterRatio = afterNeed > 0 ? (float)((double)afterExp / afterNeed) : 0f;
                _view.BeginExpLevelMotion(ally.CharacterId, fromRatio, afterRatio, (int)beforeLevel, (int)afterLevel, beforeNeed, afterExp, afterNeed);
            }
        }

        public void GrantItem(int itemId, int count)
        {
            _view._production.AddBattleItem(itemId, count);
            _view.AddLog(BattleLogFormat.Drop(ItemIds.DisplayName(itemId) + " を入手"));
            if (count > 0)
            {
                _view._cueItem = true;
                _view._cueItemId = itemId;
            }
        }

        public bool AllowsRecruit()
        {
            if (_view._battleStageIndex != Constants.BATTLE_STAGE_SHARED)
                return true;
            return ShareStageLibrary.RecruitAllowed();
        }

        public bool UsesRecruitPity()
        {
            return _view._battleStageIndex != Constants.BATTLE_STAGE_SHARED;
        }

        public void Recruit(uint characterId)
        {
            if (ShareBattleRoster.IsTemp(characterId))
            {
                string message = _view._production.RecruitSharedEnemy(characterId);
                if (!string.IsNullOrEmpty(message) && message.IndexOf("までです", System.StringComparison.Ordinal) < 0 && message.IndexOf("できません", System.StringComparison.Ordinal) < 0)
                    _view._cueWalk = true;
                if (!string.IsNullOrEmpty(message))
                    _view.AddLog(message);
                return;
            }
            _view._production.RecruitFromBattle(characterId, _view._units);
            _view._cueWalk = true;
        }

        public void NoteDefeated(uint characterId, int size)
        {
            if (ShareBattleRoster.IsTemp(characterId))
            {
                _view._production.MarkSharedCatalogDefeated(characterId);
                return;
            }
            _view._production.NoteEnemyDefeat(size);
            _view._production.MarkCatalogDefeated(characterId);
            _view.GrantCharacterDrops(characterId);
        }

        public void NoteAllyFainted(uint characterId)
        {
            if (_view._production == null)
                return;
            _view.FailNoDamageChallenge();
            _view._production.AdmitHospitalSpirit(characterId);
            CharacterClass character = _view._production.GetCharacter(characterId);
            if (character != null)
                _view.AddLog(BattleLogFormat.Name(character) + " を回復へ");
        }

        public bool IsGuaranteedRecruit(int size)
        {
            return _view._production != null && _view._production.IsNextEnemyDefeatGuaranteedRecruit(size);
        }

        public int EarnedStars()
        {
            if (_view._production == null)
                return 0;
            return _view._production.GetEarnedChallengeStars();
        }

        public bool ForcesUnownedRecruit(uint characterId)
        {
            if (_view._production == null)
                return false;
            if (ShareBattleRoster.IsTemp(characterId))
                return _view._production.SharedCharmForces(characterId);
            return _view._production.CharmForcesUnownedRecruit(characterId);
        }

        public void EndForcedRecruit()
        {
            if (_view._production != null)
                _view._production.EndEnmusubiCharm();
        }
    }
}
