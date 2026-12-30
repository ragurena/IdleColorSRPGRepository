using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using System.IO;

public class SaveClass// : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public bool Save(CharacterClass[] CharactersAll, int CharactersAllIndexNum,
        ulong CurR, ulong CurG, ulong CurB,
        ulong MaxR, ulong MaxG, ulong MaxB,
        ulong CostMaxRUp, ulong CostMaxGUp, ulong CostMaxBUp,
        ulong IncreaseValueR, ulong IncreaseValueG, ulong IncreaseValueB,
        ulong CostIncreaseValueRUp, ulong CostIncreaseValueGUp, ulong CostIncreaseValueBUp,
        ulong rgbTapBoostPermille,
        uint[] CharactersIDHelpProductionR, uint[] CharactersIDHelpProductionG, uint[] CharactersIDHelpProductionB,

        uint[] CharactersIDProductionPixel,
        Color[] ColorProductionPixel,
        ushort[,] ProgressProductionPixel,
        ulong[,] SpentProductionPixel,
        uint[] CharactersIDProductionCharacter,
        uint[] CharactersIDProducedCharacter,
        List<bool[,]> ProgressTextureProductionCharacter,
        List<ConsumePixelClass>[] ConsumePixelsProductionCharacter,
        PixelStock pixels,
        uint[,,] BattlePartyCharacterIds,
        int ActiveBattlePartySet,
        int ActiveBattleStage,
        int ActiveBattleFloorFrom,
        int ActiveBattleFloorTo,
        int ActiveBattleFloor,
        int BattleSpeed,
        int BattleSpeedCap,
        long BattleSpeed8RemainMs,
        long ExpBoost2RemainMs,
        bool BattleSpeedTouched,
        bool AdWatchConfirm,
        bool ReturnToBattleStage,
        bool ShowBattleFrontStatus,
        bool BattleRepeat,
        int ClearedBattleStage,
        int[] ClearedBattleFloor,
        Dictionary<int, int> ItemCounts,
        PersonSaveData people,
        ProductionSlotState slots,
        QuestSave quests,
        MessageSave messages,
        int rgbRowOrder,
        CharacterSelectSortSave selectSort,
        bool EnmusubiArmed,
        HospitalState hospital,
        IdleRewardState idle,
        StoryState story,
        ChallengeProgress challenges,
        EnhanceProgress enhance,
        BondState bond,
        ShopState shop,
        GachaState gacha,
        StillState stills,
        DailyQuestState dailyQuests,
        string measureReason = null
        )
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        long saveStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        string saveReason = string.IsNullOrEmpty(measureReason) ? "Other" : measureReason;
        LogPixelSaveStart(saveReason);
        try
        {
#endif
        Debug.Log("セーブ : " + Application.persistentDataPath + "/ICS.csv");

        try
        {
            int generation = SaveFiles.NextGeneration();
            if (generation < 1)
                return false;

            byte[] body;
            using (MemoryStream memory = new MemoryStream())
            {
                using (StreamWriter sw = new StreamWriter(memory, new UTF8Encoding(false), 1024, true))
                {
                    sw.NewLine = "\n";
                    sw.WriteLine("DataVersion," + GameConfig.DataVersion);
                    sw.WriteLine("SaveFormat," + GameConfig.SaveFormat.ToString());
                    sw.WriteLine("SaveGeneration," + generation.ToString());
                    // 強化は先頭付近へ。ピクセルの書き出しより前に確定させる。
                    if (enhance != null)
                    {
                        enhance.FreezeForWrite();
                        enhance.Write(sw);
                    }

        //TODO:CharactersAllのセーブ・ロード
        for (int i = 1; i < CharactersAllIndexNum; i++)
        {
            sw.WriteLine("CharactersAll[" + i.ToString() + "].KnownPixels," + CharactersAll[i].KnownPixels);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].OwnedNumMax," + CharactersAll[i].OwnedNumMax);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].OwnedNumCur," + CharactersAll[i].OwnedNumCur);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].ReincarnationTimes," + CharactersAll[i].ReincarnationTimes);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].Level," + CharactersAll[i].Level);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].Exp," + CharactersAll[i].Exp);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].FusionCount," + CharactersAll[i].FusionCount);

            if (CharactersAll[i].FlagFNT)
            {
                sw.WriteLine("CharactersAll[" + i.ToString() + "].FlagFNT," + "true");
            }
            else 
            {
                sw.WriteLine("CharactersAll[" + i.ToString() + "].FlagFNT," + "false");
            }

            sw.WriteLine("CharactersAll[" + i.ToString() + "].Whereabouts," + CharactersAll[i].Whereabouts);
            sw.WriteLine("CharactersAll[" + i.ToString() + "].CatalogOpened," + (CharactersAll[i].CatalogOpened ? "true" : "false"));
            sw.WriteLine("CharactersAll[" + i.ToString() + "].CatalogNew," + (CharactersAll[i].CatalogNew ? "true" : "false"));
            CharactersAll[i].EnsureStock();
            sw.WriteLine("CharactersAll[" + i.ToString() + "].AuthorPersonId," + CharactersAll[i].AuthorPersonId.ToString());
            sw.WriteLine("CharactersAll[" + i.ToString() + "].OwnedFull," + CharactersAll[i].Stock.Full.ToString());
            sw.WriteLine("CharactersAll[" + i.ToString() + "].OwnedEight," + CharactersAll[i].Stock.Eight.ToString());
            sw.WriteLine("CharactersAll[" + i.ToString() + "].OwnedHalf," + CharactersAll[i].Stock.Half.ToString());

        }

        sw.WriteLine("CurR," + CurR);
        sw.WriteLine("CurG," + CurG);
        sw.WriteLine("CurB," + CurB);

        sw.WriteLine("MaxR," + MaxR);
        sw.WriteLine("MaxG," + MaxG);
        sw.WriteLine("MaxB," + MaxB);

        sw.WriteLine("CostMaxRUp," + CostMaxRUp);
        sw.WriteLine("CostMaxGUp," + CostMaxGUp);
        sw.WriteLine("CostMaxBUp," + CostMaxBUp);

        sw.WriteLine("IncreaseValueR," + IncreaseValueR);
        sw.WriteLine("IncreaseValueG," + IncreaseValueG);
        sw.WriteLine("IncreaseValueB," + IncreaseValueB);

        sw.WriteLine("CostIncreaseValueRUp," + CostIncreaseValueRUp);
        sw.WriteLine("CostIncreaseValueGUp," + CostIncreaseValueGUp);
        sw.WriteLine("CostIncreaseValueBUp," + CostIncreaseValueBUp);
        sw.WriteLine("RgbTapBoostPermille," + rgbTapBoostPermille.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("RgbRowOrder," + rgbRowOrder.ToString());
        if (selectSort != null)
            selectSort.Write(sw);
        

        for (int i = 1; i <= 3; i++)
        {
            sw.WriteLine("CharactersIDHelpProductionR[" + i.ToString() + "]," + CharactersIDHelpProductionR[i].ToString());
        }
        for (int i = 1; i <= 3; i++)
        {
            sw.WriteLine("CharactersIDHelpProductionG[" + i.ToString() + "]," + CharactersIDHelpProductionG[i].ToString());
        }
        for (int i = 1; i <= 3; i++)
        {
            sw.WriteLine("CharactersIDHelpProductionB[" + i.ToString() + "]," + CharactersIDHelpProductionB[i].ToString());
        }

        if (slots != null)
            slots.Clamp();
        int pixelSlotCount = slots != null ? slots.PixelSlots : Constants.PRODUCTION_SLOT_INITIAL;
        int characterSlotCount = slots != null ? slots.CharacterSlots : Constants.PRODUCTION_SLOT_INITIAL;
        sw.WriteLine("PixelProductionSlots," + pixelSlotCount.ToString());
        sw.WriteLine("CharacterProductionSlots," + characterSlotCount.ToString());
        sw.WriteLine("AdUnlockedPixelSlots," + (slots != null ? slots.AdPixelSlots : 0).ToString());
        sw.WriteLine("AdUnlockedCharacterSlots," + (slots != null ? slots.AdCharacterSlots : 0).ToString());
        sw.WriteLine("ClaimedQuestCount," + (slots != null ? slots.ClaimedQuests : 0).ToString());
        sw.WriteLine("ClaimedPixelAdCount," + (slots != null ? slots.ClaimedPixelAdQuests : 0).ToString());
        sw.WriteLine("ClaimedCharacterAdCount," + (slots != null ? slots.ClaimedCharacterAdQuests : 0).ToString());
        sw.WriteLine("IapProductionSlots1," + (slots != null && slots.IapPlus1 ? "true" : "false"));
        sw.WriteLine("IapProductionSlots3," + (slots != null && slots.IapPlus3 ? "true" : "false"));
        sw.WriteLine("IapProductionSlots5," + (slots != null && slots.IapPlus5 ? "true" : "false"));
        sw.WriteLine("IapProductionSlots10," + (slots != null && slots.IapPlus10 ? "true" : "false"));
        WriteQuestLines(sw, quests);
        if (messages != null)
            messages.Write(sw);
        if (bond != null)
            bond.Write(sw);

        // ピクセル生産枠の保存
        for (int i = 1; i <= pixelSlotCount; i++)
        {
            sw.WriteLine("CharactersIDProductionPixel[" + i.ToString() + "]," +
                CharactersIDProductionPixel[i].ToString());

            sw.WriteLine("ColorProductionPixel[" + i.ToString() + "].r," +
                CharacterClass.ColorUnit(CharacterClass.ColorByte(ColorProductionPixel[i].r)).ToString());

            sw.WriteLine("ColorProductionPixel[" + i.ToString() + "].g," +
                CharacterClass.ColorUnit(CharacterClass.ColorByte(ColorProductionPixel[i].g)).ToString());

            sw.WriteLine("ColorProductionPixel[" + i.ToString() + "].b," +
                CharacterClass.ColorUnit(CharacterClass.ColorByte(ColorProductionPixel[i].b)).ToString());

            sw.WriteLine("ProgressProductionPixel[" + i.ToString() + "].r," +
                ProgressProductionPixel[i, 1].ToString());
            sw.WriteLine("ProgressProductionPixel[" + i.ToString() + "].g," +
                ProgressProductionPixel[i, 2].ToString());
            sw.WriteLine("ProgressProductionPixel[" + i.ToString() + "].b," +
                ProgressProductionPixel[i, 3].ToString());

            sw.WriteLine("SpentProductionPixel[" + i.ToString() + "].r," +
                SpentProductionPixel[i, 1].ToString());
            sw.WriteLine("SpentProductionPixel[" + i.ToString() + "].g," +
                SpentProductionPixel[i, 2].ToString());
            sw.WriteLine("SpentProductionPixel[" + i.ToString() + "].b," +
                SpentProductionPixel[i, 3].ToString());
        }

        // CurPixels（非ゼロのみ）。色バイト 0〜255 と所持数。並びが変わっても読み込み結果は同じ。
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        long scanStarted = System.Diagnostics.Stopwatch.GetTimestamp();
        System.DateTime scanStartUtc = System.DateTime.UtcNow;
        int outsideHeld = 0;
        List<PixelMeasureOutside> outsideColors = null;
#endif
        List<SavedCurPixel> savedPixels = new List<SavedCurPixel>();
        if (pixels != null)
        {
            pixels.VisitNonZero((r, g, b, count) =>
            {
                SavedCurPixel saved = new SavedCurPixel();
                saved.R = r;
                saved.G = g;
                saved.B = b;
                saved.Count = count;
                savedPixels.Add(saved);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!PixelStock.IsPaletteColor(r, g, b))
                {
                    outsideHeld++;
                    if (outsideColors == null)
                        outsideColors = new List<PixelMeasureOutside>();
                    PixelMeasureOutside outside = new PixelMeasureOutside();
                    outside.R = r;
                    outside.G = g;
                    outside.B = b;
                    outside.Count = count;
                    outsideColors.Add(outside);
                }
#endif
            });
        }
        sw.WriteLine("CurPixels.Count," + savedPixels.Count.ToString());
        for (int i = 0; i < savedPixels.Count; i++)
        {
            SavedCurPixel saved = savedPixels[i];
            sw.WriteLine("CurPixels[" + i.ToString() + "].r," + saved.R.ToString());
            sw.WriteLine("CurPixels[" + i.ToString() + "].g," + saved.G.ToString());
            sw.WriteLine("CurPixels[" + i.ToString() + "].b," + saved.B.ToString());
            sw.WriteLine("CurPixels[" + i.ToString() + "].num," + saved.Count.ToString());
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int paletteHeld = savedPixels.Count - outsideHeld;
        int paletteCombinations = PixelStock.ChannelCount * PixelStock.ChannelCount * PixelStock.ChannelCount;
        int paletteZero = paletteCombinations - paletteHeld;
        Debug.Log("[PixelMeasure] Scan: elapsedMs=" + PixelMeasureElapsedMs(scanStarted).ToString(CultureInfo.InvariantCulture)
            + ", nonZeroColors=" + savedPixels.Count.ToString(CultureInfo.InvariantCulture)
            + ", outsidePalette=" + outsideHeld.ToString(CultureInfo.InvariantCulture)
            + ", startUtc=" + scanStartUtc.ToString("o", CultureInfo.InvariantCulture)
            + ", endUtc=" + System.DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
        Debug.Log("[PixelMeasure] Palette: held=" + savedPixels.Count.ToString(CultureInfo.InvariantCulture)
            + ", inPalette=" + paletteHeld.ToString(CultureInfo.InvariantCulture)
            + ", outsidePalette=" + outsideHeld.ToString(CultureInfo.InvariantCulture)
            + ", paletteZero=" + paletteZero.ToString(CultureInfo.InvariantCulture));
        if (outsideColors != null)
        {
            for (int i = 0; i < outsideColors.Count; i++)
            {
                PixelMeasureOutside outside = outsideColors[i];
                Debug.Log("[PixelMeasure] Outside: r=" + outside.R.ToString(CultureInfo.InvariantCulture)
                    + ", g=" + outside.G.ToString(CultureInfo.InvariantCulture)
                    + ", b=" + outside.B.ToString(CultureInfo.InvariantCulture)
                    + ", count=" + outside.Count.ToString(CultureInfo.InvariantCulture));
            }
        }
#endif

        // キャラクター生産枠の保存
        for (int i = 1; i <= characterSlotCount; i++)
        {
            sw.WriteLine("CharactersIDProductionCharacter[" + i.ToString() + "]," +
                CharactersIDProductionCharacter[i].ToString());

            sw.WriteLine("CharactersIDProducedCharacter[" + i.ToString() + "]," +
                CharactersIDProducedCharacter[i].ToString());

            //生産者がいなくても、作る対象がいれば塗っている途中を残す
            if (CharactersIDProducedCharacter[i] == 0)
                continue;

            sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "].Count," +
                ConsumePixelsProductionCharacter[i].Count.ToString());
            for (int j = 0; j < ConsumePixelsProductionCharacter[i].Count; j++)
            {
                ConsumePixelClass consumePixel = ConsumePixelsProductionCharacter[i][j];
                sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "][" + j.ToString() + "].r," +
                    CharacterClass.ColorUnit(CharacterClass.ColorByte(consumePixel.PixelColor.r)).ToString());
                sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "][" + j.ToString() + "].g," +
                    CharacterClass.ColorUnit(CharacterClass.ColorByte(consumePixel.PixelColor.g)).ToString());
                sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "][" + j.ToString() + "].b," +
                    CharacterClass.ColorUnit(CharacterClass.ColorByte(consumePixel.PixelColor.b)).ToString());
                sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "][" + j.ToString() + "].ToBe," +
                    consumePixel.ToBeCurConsumePixelsNum.ToString());
                sw.WriteLine("ConsumePixelsProductionCharacter[" + i.ToString() + "][" + j.ToString() + "].Cur," +
                    consumePixel.CurConsumePixelsNum.ToString());
            }

            if (ProgressTextureProductionCharacter[i] != null)
            {
                bool[,] progressTexture = ProgressTextureProductionCharacter[i];
                int width = progressTexture.GetLength(0);
                int height = progressTexture.GetLength(1);
                sw.WriteLine("ProgressTextureProductionCharacter[" + i.ToString() + "].width," + width.ToString());
                sw.WriteLine("ProgressTextureProductionCharacter[" + i.ToString() + "].height," + height.ToString());

                StringBuilder progressData = new StringBuilder();
                bool first = true;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (!first)
                            progressData.Append(',');
                        progressData.Append(progressTexture[x, y].ToString().ToLower());
                        first = false;
                    }
                }
                sw.WriteLine("ProgressTextureProductionCharacter[" + i.ToString() + "].data," + progressData.ToString());
            }
        }

        for (int setIndex = 1; setIndex <= Constants.BATTLE_PARTY_SET_NUM; setIndex++)
        {
            for (int x = 1; x <= Constants.BATTLE_FORMATION_SIZE; x++)
            {
                for (int y = 1; y <= Constants.BATTLE_FORMATION_SIZE; y++)
                {
                    sw.WriteLine("BattlePartyCharacterIds[" + setIndex.ToString() + "][" + x.ToString() + "][" + y.ToString() + "]," +
                        BattlePartyCharacterIds[setIndex, x, y].ToString());
                }
            }
        }


        sw.WriteLine("ActiveBattlePartySet," + ActiveBattlePartySet.ToString());
        sw.WriteLine("ActiveBattleStage," + ActiveBattleStage.ToString());
        sw.WriteLine("ActiveBattleFloorFrom," + ActiveBattleFloorFrom.ToString());
        sw.WriteLine("ActiveBattleFloorTo," + ActiveBattleFloorTo.ToString());
        sw.WriteLine("ActiveBattleFloor," + ActiveBattleFloor.ToString());
        sw.WriteLine("BattleSpeed," + BattleSpeed.ToString());
        sw.WriteLine("BattleSpeedCap," + BattleSpeedCap.ToString());
        sw.WriteLine("BattleSpeed8RemainMs," + BattleSpeed8RemainMs.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("ExpBoost2RemainMs," + ExpBoost2RemainMs.ToString(CultureInfo.InvariantCulture));
        sw.WriteLine("BattleSpeedTouched," + (BattleSpeedTouched ? "true" : "false"));
        sw.WriteLine("AdWatchConfirm," + (AdWatchConfirm ? "true" : "false"));
        sw.WriteLine("ReturnToBattleStage," + (ReturnToBattleStage ? "true" : "false"));
        sw.WriteLine("ShowBattleFrontStatus," + (ShowBattleFrontStatus ? "true" : "false"));
        sw.WriteLine("BattleRepeat," + (BattleRepeat ? "true" : "false"));
        sw.WriteLine("ClearedBattleStage," + ClearedBattleStage.ToString());
        if (ClearedBattleFloor != null)
        {
            for (int stage = 1; stage < ClearedBattleFloor.Length; stage++)
                sw.WriteLine("ClearedBattleFloor[" + stage.ToString() + "]," + ClearedBattleFloor[stage].ToString());
        }
        if (challenges != null)
            challenges.Write(sw);
        GameAudio.WriteSave(sw);

        if (ItemCounts != null)
        {
            foreach (KeyValuePair<int, int> item in ItemCounts)
                sw.WriteLine("ItemCount[" + item.Key.ToString() + "]," + item.Value.ToString());
        }
        sw.WriteLine("EnmusubiArmed," + (EnmusubiArmed ? "true" : "false"));
        if (idle != null)
            idle.Write(sw);
        if (shop != null)
            shop.Write(sw);
        if (gacha != null)
            gacha.Write(sw);
        if (stills != null)
            stills.Write(sw);
        if (dailyQuests != null)
            dailyQuests.Write(sw);
        if (story != null)
            story.Write(sw);
        if (hospital != null)
            hospital.Write(sw);

        ImportedCharacters.WriteSave(sw);
        ShareStageLibrary.WriteSave(sw);
        if (people != null)
            people.Write(sw);

                    sw.Flush();
                }

                body = memory.ToArray();
            }

            return SaveFiles.Commit(body, generation);
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブに失敗しました。 " + exception.Message);
            return false;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        }
        finally
        {
            LogPixelSaveComplete(saveStarted, saveReason);
        }
#endif
    }

    struct SavedCurPixel
    {
        public int R;
        public int G;
        public int B;
        public ulong Count;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    struct PixelMeasureOutside
    {
        public int R;
        public int G;
        public int B;
        public ulong Count;
    }

    static long PixelMeasureElapsedMs(long started)
    {
        long delta = System.Diagnostics.Stopwatch.GetTimestamp() - started;
        if (delta < 0)
            delta = 0;
        return delta * 1000L / System.Diagnostics.Stopwatch.Frequency;
    }

    static void LogPixelSaveStart(string reason)
    {
        Debug.Log("[PixelMeasure] SaveStart: reason=" + reason
            + ", utc=" + System.DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
    }

    static void LogPixelSaveComplete(long started, string reason)
    {
        Debug.Log("[PixelMeasure] SaveComplete: elapsedMs=" + PixelMeasureElapsedMs(started).ToString(CultureInfo.InvariantCulture)
            + ", reason=" + reason);
    }
#endif

    // セーブが無い、または版の行が無いときは空文字。空は 0.0.4 より古い、とは扱わない
    public static string ReadDataVersion()
    {
        return ReadDataVersion(Application.persistentDataPath + "/ICS.csv");
    }

    public static string ReadDataVersion(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return "";

        try
        {
            using (StreamReader sr = new StreamReader(path))
            {
                while (!sr.EndOfStream)
                {
                    string line = sr.ReadLine();
                    if (string.IsNullOrEmpty(line))
                        continue;
                    string[] values = line.Split(',');
                    if (values.Length < 2 || !values[0].Equals("DataVersion"))
                        continue;
                    return values[1];
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブの版を読めませんでした。 " + exception.Message);
        }
        return "";
    }

    public static bool IsOlderDataVersion(string savedVersion)
    {
        return CompareVersions(savedVersion, GameConfig.DataVersion) < 0;
    }

    public static bool IsOlderThan(string savedVersion, string version)
    {
        return CompareVersions(savedVersion, version) < 0;
    }

    static int CompareVersions(string left, string right)
    {
        int[] a = ParseVersion(left);
        int[] b = ParseVersion(right);
        int n = a.Length > b.Length ? a.Length : b.Length;
        for (int i = 0; i < n; i++)
        {
            int av = i < a.Length ? a[i] : 0;
            int bv = i < b.Length ? b[i] : 0;
            if (av < bv)
                return -1;
            if (av > bv)
                return 1;
        }
        return 0;
    }

    static int[] ParseVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return new int[0];
        string[] parts = version.Split('.');
        int[] nums = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            int n;
            if (!int.TryParse(parts[i], out n) || n < 0)
                return new int[0];
            nums[i] = n;
        }
        return nums;
    }

    public bool Load(ref CharacterClass[] CharactersAll, int CharactersAllIndexNum,
        ref ulong CurR, ref ulong CurG, ref ulong CurB,
        ref ulong MaxR, ref ulong MaxG, ref ulong MaxB,
        ref ulong CostMaxRUp, ref ulong CostMaxGUp, ref ulong CostMaxBUp,
        ref ulong IncreaseValueR, ref ulong IncreaseValueG, ref ulong IncreaseValueB,
        ref ulong CostIncreaseValueRUp, ref ulong CostIncreaseValueGUp, ref ulong CostIncreaseValueBUp,
        ref ulong rgbTapBoostPermille,
        ref uint[] CharactersIDHelpProductionR, ref uint[] CharactersIDHelpProductionG, ref uint[] CharactersIDHelpProductionB,

        // ★追加
        ref uint[] CharactersIDProductionPixel,
        ref Color[] ColorProductionPixel,
        ref ushort[,] ProgressProductionPixel,
        ref ulong[,] SpentProductionPixel,
        ref uint[] CharactersIDProductionCharacter,
        ref uint[] CharactersIDProducedCharacter,
        List<bool[,]> ProgressTextureProductionCharacter,
        List<ConsumePixelClass>[] ConsumePixelsProductionCharacter,
        PixelStock pixels,
        ref uint[,,] BattlePartyCharacterIds,
        ref int ActiveBattlePartySet,
        ref int ActiveBattleStage,
        ref int ActiveBattleFloorFrom,
        ref int ActiveBattleFloorTo,
        ref int ActiveBattleFloor,
        ref int BattleSpeed,
        ref int BattleSpeedCap,
        ref long BattleSpeed8RemainMs,
        ref long ExpBoost2RemainMs,
        ref bool BattleSpeedTouched,
        ref bool AdWatchConfirm,
        ref bool ReturnToBattleStage,
        ref bool ShowBattleFrontStatus,
        ref bool BattleRepeat,
        ref int ClearedBattleStage,
        ref int[] ClearedBattleFloor,
        ref Dictionary<int, int> ItemCounts,
        PersonSaveData people,
        ProductionSlotState slots,
        QuestSave quests,
        MessageSave messages,
        ref int rgbRowOrder,
        CharacterSelectSortSave selectSort,
        ref bool EnmusubiArmed,
        HospitalState hospital,
        IdleRewardState idle,
        StoryState story,
        ChallengeProgress challenges,
        EnhanceProgress enhance,
        BondState bond,
        ShopState shop,
        GachaState gacha,
        StillState stills,
        DailyQuestState dailyQuests,
        string sourcePath
        )
    {
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            return false;

        try
        {
        ImportedCharacters.BeginLoad();
        ShareStageLibrary.BeginLoad();
        if (hospital != null)
            hospital.Reset();
        Debug.Log("ロード : " + sourcePath);
        if (challenges != null)
            challenges.Clear();
        if (enhance != null)
            enhance.Clear();
        if (bond != null)
            bond.Clear();
        if (shop != null)
            shop.Clear();
        if (gacha != null)
            gacha.Clear();
        if (stills != null)
            stills.Clear();
        if (dailyQuests != null)
            dailyQuests.Clear();
        if (selectSort != null)
            selectSort.Reset();
        GameAudio.ResetToDefault();

        // キャラを途中に入れた版より古いセーブは、入れた位置以降の ID をずらす
        string savedVersion = ReadDataVersion(sourcePath);

        using (StreamReader sr = new StreamReader(sourcePath))
        {

        if (pixels != null)
            pixels.Clear();

        int[] progressTextureWidth = new int[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
        int[] progressTextureHeight = new int[Constants.CHARACTERS_PRODUCTION_CHARACTER_NUM + 1];
        int curPixelsLoadIndex = -1;
        int curPixelsLoadR = 0;
        int curPixelsLoadG = 0;
        int curPixelsLoadB = 0;

        while (!sr.EndOfStream)
        {

            string line = sr.ReadLine();
            if (ImportedCharacters.TryReadSaveLine(line))
                continue;
            if (ShareStageLibrary.TryReadSaveLine(line))
                continue;
            if (people != null && line.StartsWith("BattlePartyPerson["))
            {
                int split = line.LastIndexOf(',');
                if (split > 0 && people.TryRead(line.Substring(0, split), line.Substring(split + 1)))
                    continue;
            }
            string[] values = line.Split(',');
            if (values.Length >= 2 && people != null && people.TryRead(values[0], values[1]))
                continue;
            if (challenges != null && challenges.TryRead(values))
                continue;
            if (enhance != null && enhance.TryRead(values))
                continue;
            if (GameAudio.TryReadSave(values))
                continue;

            if (values[0].Equals("DataVersion"))
            {
            }
            else
            if (slots != null && values.Length >= 2 && TryReadSlotState(slots, values[0], values[1]))
            {
            }
            else
            if (quests != null && TryReadQuestLine(quests, values))
            {
            }
            else
            if (messages != null && messages.TryRead(values))
            {
            }
            else
            if (bond != null && bond.TryRead(values))
            {
            }
            else
            if (story != null && story.TryRead(values))
            {
            }
            else
            if (values[0].Equals("CurR"))
            {
                CurR = ReadUlong(values);
            }
            else
            if (values[0].Equals("CurG"))
            {
                CurG = ReadUlong(values);
            }
            else
            if (values[0].Equals("CurB"))
            {
                CurB = ReadUlong(values);
            }

            else
            if (values[0].Equals("MaxR"))
            {
                MaxR = ReadUlong(values);
            }
            else
            if (values[0].Equals("MaxG"))
            {
                MaxG = ReadUlong(values);
            }
            else
            if (values[0].Equals("MaxB"))
            {
                MaxB = ReadUlong(values);
            }

            else
            if (values[0].Equals("CostMaxRUp"))
            {
                CostMaxRUp = ReadUlong(values);
            }
            else
            if (values[0].Equals("CostMaxGUp"))
            {
                CostMaxGUp = ReadUlong(values);
            }
            else
            if (values[0].Equals("CostMaxBUp"))
            {
                CostMaxBUp = ReadUlong(values);
            }

            else
            if (values[0].Equals("IncreaseValueR"))
            {
                IncreaseValueR = ReadUlong(values);
            }
            else
            if (values[0].Equals("IncreaseValueG"))
            {
                IncreaseValueG = ReadUlong(values);
            }
            else
            if (values[0].Equals("IncreaseValueB"))
            {
                IncreaseValueB = ReadUlong(values);
            }

            else
            if (values[0].Equals("CostIncreaseValueRUp"))
            {
                CostIncreaseValueRUp = ReadUlong(values);
            }
            else
            if (values[0].Equals("CostIncreaseValueGUp"))
            {
                CostIncreaseValueGUp = ReadUlong(values);
            }
            else
            if (values[0].Equals("CostIncreaseValueBUp"))
            {
                CostIncreaseValueBUp = ReadUlong(values);
            }
            else
            if (values[0].Equals("RgbTapBoostPermille"))
            {
                ulong boost = ReadUlong(values);
                if (boost < 1000)
                    boost = 1000;
                rgbTapBoostPermille = boost;
            }
            else
            if (values[0].Equals("RgbRowOrder"))
            {
                int order;
                if (int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out order) && order >= 0 && order <= 2)
                    rgbRowOrder = order;
            }
            else
            if (selectSort != null && selectSort.TryRead(values[0], values))
            {
            }


            else
            if (values[0].StartsWith("CharactersIDHelpProduction"))
            {
                for (int i = 1; i <= 3; i++)
                {
                    if (values[0].Equals("CharactersIDHelpProductionR[" + i.ToString() + "]"))
                    {
                        CharactersIDHelpProductionR[i] = ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                        break;
                    }

                    if (values[0].Equals("CharactersIDHelpProductionG[" + i.ToString() + "]"))
                    {
                        CharactersIDHelpProductionG[i] = ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                        break;
                    }

                    if (values[0].Equals("CharactersIDHelpProductionB[" + i.ToString() + "]"))
                    {
                        CharactersIDHelpProductionB[i] = ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                        break;
                    }
                }
            }

            else
            if (values[0].StartsWith("CharactersIDProductionPixel"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    CharactersIDProductionPixel[i] =
                        ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                }
            }

            else
            if (values[0].StartsWith("ColorProductionPixel"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    if (values[0].EndsWith(".r"))
                    {
                        ColorProductionPixel[i].r =
                            CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                    }
                    else if (values[0].EndsWith(".g"))
                    {
                        ColorProductionPixel[i].g =
                            CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                    }
                    else if (values[0].EndsWith(".b"))
                    {
                        ColorProductionPixel[i].b =
                            CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                    }
                }
            }

            else
            if (values[0].StartsWith("ProgressProductionPixel"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    int channel = values[0].EndsWith(".g") ? 2 : values[0].EndsWith(".b") ? 3 : values[0].EndsWith(".r") ? 1 : 0;
                    if (channel != 0)
                        ProgressProductionPixel[i, channel] = (ushort)int.Parse(values[1]);
                }
            }

            else
            if (values[0].StartsWith("SpentProductionPixel"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    int channel = values[0].EndsWith(".g") ? 2 : values[0].EndsWith(".b") ? 3 : values[0].EndsWith(".r") ? 1 : 0;
                    if (channel != 0)
                        SpentProductionPixel[i, channel] = ReadUlong(values);
                }
            }

            else
            if (values[0].Equals("CurPixels.Count"))
            {
                curPixelsLoadIndex = -1;
            }

            else
            if (values[0].StartsWith("CurPixels["))
            {
                int entryStart = values[0].IndexOf('[') + 1;
                int entryEnd = values[0].IndexOf(']');
                int entryIndex = int.Parse(values[0].Substring(entryStart, entryEnd - entryStart));
                string field = values[0].Substring(entryEnd + 2);

                if (field.Equals("r"))
                {
                    curPixelsLoadIndex = entryIndex;
                    curPixelsLoadR = int.Parse(values[1]);
                }
                else
                if (field.Equals("g"))
                {
                    curPixelsLoadG = int.Parse(values[1]);
                }
                else
                if (field.Equals("b"))
                {
                    curPixelsLoadB = int.Parse(values[1]);
                }
                else
                if (field.Equals("num") && curPixelsLoadIndex == entryIndex && pixels != null)
                {
                    pixels.Set(curPixelsLoadR, curPixelsLoadG, curPixelsLoadB, ReadUlong(values));
                }
            }

            else
            if (values[0].StartsWith("ConsumePixelsProductionCharacter"))
            {
                int slotStart = values[0].IndexOf('[') + 1;
                int slotEnd = values[0].IndexOf(']');
                int slotIndex = int.Parse(values[0].Substring(slotStart, slotEnd - slotStart));
                if (slotIndex < 1 || slotIndex > Constants.PRODUCTION_SLOT_MAX
                    || ConsumePixelsProductionCharacter == null
                    || slotIndex >= ConsumePixelsProductionCharacter.Length
                    || ConsumePixelsProductionCharacter[slotIndex] == null)
                {
                }
                else
                if (values[0].Equals("ConsumePixelsProductionCharacter[" + slotIndex.ToString() + "].Count"))
                {
                    int count = int.Parse(values[1]);
                    ConsumePixelsProductionCharacter[slotIndex].Clear();
                    for (int k = 0; k < count; k++)
                    {
                        ConsumePixelsProductionCharacter[slotIndex].Add(new ConsumePixelClass(Color.black, 0, 0));
                    }
                }
                else
                {
                    int entryStart = values[0].IndexOf('[', slotEnd) + 1;
                    int entryEnd = values[0].IndexOf(']', entryStart);
                    int entryIndex = int.Parse(values[0].Substring(entryStart, entryEnd - entryStart));
                    string field = values[0].Substring(entryEnd + 2);

                    if (entryIndex < ConsumePixelsProductionCharacter[slotIndex].Count)
                    {
                        ConsumePixelClass consumePixel = ConsumePixelsProductionCharacter[slotIndex][entryIndex];
                        Color pixelColor = consumePixel.PixelColor;

                        if (field.Equals("r"))
                            pixelColor.r = CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                        else
                        if (field.Equals("g"))
                            pixelColor.g = CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                        else
                        if (field.Equals("b"))
                            pixelColor.b = CharacterClass.ColorUnit(CharacterClass.ColorByte(float.Parse(values[1])));
                        else
                        if (field.Equals("ToBe"))
                            consumePixel.ToBeCurConsumePixelsNum = uint.Parse(values[1]);
                        else
                        if (field.Equals("Cur"))
                            consumePixel.CurConsumePixelsNum = uint.Parse(values[1]);

                        consumePixel.PixelColor = pixelColor;
                    }
                }
            }

            else
            if (values[0].StartsWith("ProgressTextureProductionCharacter"))
            {
                int slotStart = values[0].IndexOf('[') + 1;
                int slotEnd = values[0].IndexOf(']');
                int slotIndex = int.Parse(values[0].Substring(slotStart, slotEnd - slotStart));
                string field = values[0].Substring(slotEnd + 2);
                if (slotIndex < 1 || slotIndex > Constants.PRODUCTION_SLOT_MAX
                    || slotIndex >= progressTextureWidth.Length
                    || ProgressTextureProductionCharacter == null
                    || slotIndex >= ProgressTextureProductionCharacter.Count)
                {
                }
                else
                if (field.Equals("width"))
                {
                    progressTextureWidth[slotIndex] = int.Parse(values[1]);
                }
                else
                if (field.Equals("height"))
                {
                    progressTextureHeight[slotIndex] = int.Parse(values[1]);
                }
                else
                if (field.Equals("data"))
                {
                    int width = progressTextureWidth[slotIndex];
                    int height = progressTextureHeight[slotIndex];
                    if (width > 0 && height > 0)
                    {
                        bool[,] progressTexture = new bool[width, height];
                        int dataIndex = 1;
                        for (int y = 0; y < height; y++)
                        {
                            for (int x = 0; x < width; x++)
                            {
                                if (dataIndex < values.Length)
                                {
                                    progressTexture[x, y] = values[dataIndex].Equals("true");
                                    dataIndex++;
                                }
                            }
                        }
                        ProgressTextureProductionCharacter[slotIndex] = progressTexture;
                    }
                }
            }

            else
            if (values[0].Equals("ActiveBattlePartySet"))
            {
                ActiveBattlePartySet = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("ActiveBattleStage"))
            {
                ActiveBattleStage = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("ActiveBattleFloorFrom"))
            {
                ActiveBattleFloorFrom = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("ActiveBattleFloorTo"))
            {
                ActiveBattleFloorTo = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("ActiveBattleFloor"))
            {
                ActiveBattleFloor = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("BattleSpeed"))
            {
                int speed = int.Parse(values[1]);
                BattleSpeed = speed == 2 || speed == 4 || speed == 8 || speed == 16 ? speed : 1;
            }

            else
            if (values[0].Equals("BattleSpeedCap"))
            {
                int cap = int.Parse(values[1]);
                BattleSpeedCap = cap == 2 || cap == 4 || cap == 8 || cap == 16 ? cap : 4;
            }

            else
            if (values[0].Equals("BattleSpeed8RemainMs"))
            {
                long remain;
                if (long.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out remain) && remain > 0)
                    BattleSpeed8RemainMs = remain;
            }

            else
            if (values[0].Equals("ExpBoost2RemainMs"))
            {
                long remain;
                if (long.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out remain) && remain > 0)
                    ExpBoost2RemainMs = remain;
            }

            else
            if (values[0].Equals("BattleSpeedTouched"))
            {
                BattleSpeedTouched = values[1].Equals("true");
            }

            else
            if (values[0].Equals("BattleSpeed8UntilMs"))
            {
                long until;
                if (long.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out until) && until > 0 && BattleSpeed8RemainMs <= 0)
                {
                    long now = HospitalState.NowUnixMs();
                    long left = until > now ? until - now : 0;
                    const long hour = 60L * 60L * 1000L;
                    if (left > hour)
                        left = hour;
                    BattleSpeed8RemainMs = left;
                }
            }

            else
            if (values[0].Equals("AdWatchConfirm"))
            {
                AdWatchConfirm = values[1].Equals("true");
            }

            else
            if (values[0].Equals("ReturnToBattleStage"))
            {
                ReturnToBattleStage = values[1].Equals("true");
            }

            else
            if (values[0].Equals("ShowBattleFrontStatus"))
            {
                ShowBattleFrontStatus = values[1].Equals("true");
            }

            else
            if (values[0].Equals("BattleRepeat"))
            {
                BattleRepeat = values[1].Equals("true");
            }

            else
            if (values[0].Equals("ClearedBattleStage"))
            {
                ClearedBattleStage = int.Parse(values[1]);
            }

            else
            if (values[0].StartsWith("ClearedBattleFloor["))
            {
                int stageStart = values[0].IndexOf('[') + 1;
                int stageEnd = values[0].IndexOf(']', stageStart);
                int stageIndex = int.Parse(values[0].Substring(stageStart, stageEnd - stageStart));
                if (ClearedBattleFloor != null && stageIndex >= 1 && stageIndex < ClearedBattleFloor.Length)
                    ClearedBattleFloor[stageIndex] = int.Parse(values[1]);
            }

            else
            if (values[0].StartsWith("ItemCount["))
            {
                int idStart = values[0].IndexOf('[') + 1;
                int idEnd = values[0].IndexOf(']', idStart);
                int itemId = int.Parse(values[0].Substring(idStart, idEnd - idStart));
                if (ItemCounts != null)
                    ItemCounts[itemId] = int.Parse(values[1]);
            }

            else
            if (values[0].Equals("EnmusubiArmed"))
            {
                EnmusubiArmed = values[1].Equals("true");
            }

            else
            if (idle != null && values.Length > 1 && idle.TryRead(values[0], values[1]))
            {
            }

            else
            if (shop != null && values.Length > 1 && shop.TryRead(values[0], values[1]))
            {
            }

            else
            if (gacha != null && values.Length > 1 && gacha.TryRead(values[0], values[1]))
            {
            }

            else
            if (stills != null && values.Length > 1 && stills.TryRead(values[0], values[1]))
            {
            }

            else
            if (dailyQuests != null && values.Length > 1 && dailyQuests.TryRead(values[0], values[1]))
            {
            }

            else
            if (hospital != null && hospital.TryApply(values))
            {
            }

            else
            if (values[0].StartsWith("BattlePartyCharacterIds["))
            {
                int setStart = values[0].IndexOf('[') + 1;
                int setEnd = values[0].IndexOf(']', setStart);
                int xStart = values[0].IndexOf('[', setEnd) + 1;
                int xEnd = values[0].IndexOf(']', xStart);
                int yStart = values[0].IndexOf('[', xEnd) + 1;
                int yEnd = values[0].IndexOf(']', yStart);
                int setIndex = int.Parse(values[0].Substring(setStart, setEnd - setStart));
                int x = int.Parse(values[0].Substring(xStart, xEnd - xStart));
                int y = int.Parse(values[0].Substring(yStart, yEnd - yStart));
                if (setIndex >= 1 && setIndex <= Constants.BATTLE_PARTY_SET_NUM
                    && x >= 1 && x <= Constants.BATTLE_FORMATION_SIZE
                    && y >= 1 && y <= Constants.BATTLE_FORMATION_SIZE)
                {
                    BattlePartyCharacterIds[setIndex, x, y] = ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                }
            }

            else
            if (values[0].StartsWith("CharactersIDProductionCharacter"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    CharactersIDProductionCharacter[i] =
                        ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                }
            }

            else
            if (values[0].StartsWith("CharactersIDProducedCharacter"))
            {
                int i;
                if (TrySlotIndex(values[0], out i))
                {
                    CharactersIDProducedCharacter[i] =
                        ShiftCharacterId((uint)int.Parse(values[1]), savedVersion);
                }
            }


            else
            if (values[0].StartsWith("CharactersAll"))
            {

                for (int i = 1; i < CharactersAllIndexNum; i++)
                {
                    int slot = ShiftedCharacterSlot(i, savedVersion);
                    if (slot < 1 || slot >= CharactersAllIndexNum || CharactersAll[slot] == null)
                        continue;
                    if (IsInsertedCharacterSlot(slot, savedVersion))
                        continue;

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].KnownPixels"))
                    {
                        CharactersAll[slot].KnownPixels = ReadUint(values);
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].OwnedNumMax"))
                    {
                        CharactersAll[slot].OwnedNumMax = ReadUlong(values);
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].OwnedNumCur"))
                    {
                        CharactersAll[slot].OwnedNumCur = ReadUlong(values);
                        if (CharactersAll[slot].OwnedNumCur > (ulong)BattleBalanceConfig.MaxOwnedCount)
                        {
                            if (CharactersAll[slot].OwnedNumMax < CharactersAll[slot].OwnedNumCur)
                                CharactersAll[slot].OwnedNumMax = CharactersAll[slot].OwnedNumCur;
                            CharactersAll[slot].OwnedNumCur = (ulong)BattleBalanceConfig.MaxOwnedCount;
                        }
                        CharactersAll[slot].RaiseOwnedMax();
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].ReincarnationTimes"))
                    {
                        CharactersAll[slot].ReincarnationTimes = ReadUlong(values);
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].Level"))
                    {
                        ulong level = ReadUlong(values);
                        if (IsOlderThan(savedVersion, "0.0.6") && level < ulong.MaxValue)
                            level++;
                        CharactersAll[slot].Level = level;
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].Exp"))
                    {
                        CharactersAll[slot].Exp = ReadUlong(values);
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].FusionCount"))
                    {
                        CharactersAll[slot].FusionCount = ReadUlong(values);
                        break;
                    }

                    //TODO:FlagFNTテスト
                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].FlagFNT"))
                    {
                        CharactersAll[slot].FlagFNT = values[1].Equals("true");
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].Whereabouts"))
                    {
                        if (values[1].Equals("None"))
                        {
                            CharactersAll[slot].Whereabouts = Place.None;
                        }
                        else
                        if (values[1].Equals("CreateR"))
                        {
                            CharactersAll[slot].Whereabouts = Place.CreateR;
                        }
                        else
                        if (values[1].Equals("CreateG"))
                        {
                            CharactersAll[slot].Whereabouts = Place.CreateG;
                        }
                        else
                        if (values[1].Equals("CreateB"))
                        {
                            CharactersAll[slot].Whereabouts = Place.CreateB;
                        }
                        else
                        if (values[1].Equals("CreatePixel"))
                        {
                            CharactersAll[slot].Whereabouts = Place.CreatePixel;
                        }
                        else
                        if (values[1].Equals("CreateCharacter"))
                        {
                            CharactersAll[slot].Whereabouts = Place.CreateCharacter;
                        }
                        else
                        if (values[1].Equals("Hospital"))
                        {
                            CharactersAll[slot].Whereabouts = Place.Hospital;
                        }
                        else
                        if (values[1].Equals("Battle"))
                        {
                            CharactersAll[slot].Whereabouts = Place.Battle;
                        }

                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].CatalogOpened"))
                    {
                        CharactersAll[slot].CatalogOpened = values[1].Equals("true");
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].CatalogNew"))
                    {
                        CharactersAll[slot].CatalogNew = values[1].Equals("true");
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].AuthorPersonId"))
                    {
                        int author;
                        if (int.TryParse(values[1], out author) && author > 0)
                            CharactersAll[slot].AuthorPersonId = author;
                        else
                            CharactersAll[slot].AuthorPersonId = 0;
                        CharactersAll[slot].AuthorSpecified = true;
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].OwnedFull"))
                    {
                        long number;
                        if (long.TryParse(values[1], out number) && number > 0)
                            CharactersAll[slot].Stock.Full = number;
                        CharactersAll[slot].Stock.Specified = true;
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].OwnedEight"))
                    {
                        long number;
                        if (long.TryParse(values[1], out number) && number > 0)
                            CharactersAll[slot].Stock.Eight = number;
                        CharactersAll[slot].Stock.Specified = true;
                        break;
                    }

                    if (values[0].Equals("CharactersAll[" + i.ToString() + "].OwnedHalf"))
                    {
                        long number;
                        if (long.TryParse(values[1], out number) && number > 0)
                            CharactersAll[slot].Stock.Half = number;
                        CharactersAll[slot].Stock.Specified = true;
                        break;
                    }

                }
            }

        }

        }
        if (IsOlderThan(savedVersion, "0.0.6"))
            ImportedCharacters.RaisePendingLevels();
        if (hospital != null)
        {
            hospital.RemapCharacterIds(id => ShiftCharacterId(id, savedVersion));
            hospital.Repair();
            if (shop != null)
                hospital.EnsureBedsAtLeast(HospitalState.InitialBeds + shop.IapHospitalPlus2 * ShopState.HospitalPlus2Beds);
        }
        if (slots != null)
            slots.Clamp();
        if (dailyQuests != null)
            dailyQuests.RestoreTitlesFromTemplates();
        if (selectSort != null)
            selectSort.Settle();
        return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブの適用に失敗しました。 " + exception.Message);
            return false;
        }
    }

    static void WriteQuestLines(StreamWriter sw, QuestSave quests)
    {
        if (sw == null || quests == null || !quests.DefaultsApplied)
            return;
        sw.WriteLine("TotalProducedR," + quests.TotalR.ToString());
        sw.WriteLine("TotalProducedG," + quests.TotalG.ToString());
        sw.WriteLine("TotalProducedB," + quests.TotalB.ToString());
        sw.WriteLine("PixelCompletionCount," + quests.PixelCompletions.ToString());
        sw.WriteLine("CharacterCompletionCount," + quests.CharacterCompletions.ToString());
        sw.WriteLine("GalleryClearCount," + quests.GalleryClears.ToString());
        sw.WriteLine("EnemyDefeatCount," + quests.EnemyDefeats.ToString());
        sw.WriteLine("ExpOrbUseCount," + quests.ExpOrbUses.ToString());
        sw.WriteLine("QuestMigratedSwap52And55," + (quests.MigratedSwap52And55 ? "true" : "false"));
        if (quests.RecruitDefeats.Count > 0)
        {
            List<int> sizes = new List<int>(quests.RecruitDefeats.Keys);
            sizes.Sort();
            for (int i = 0; i < sizes.Count; i++)
            {
                ulong count = quests.RecruitDefeats[sizes[i]];
                if (count == 0)
                    continue;
                sw.WriteLine("RecruitDefeat[" + sizes[i].ToString(CultureInfo.InvariantCulture) + "]," + count.ToString(CultureInfo.InvariantCulture));
            }
        }
        sw.WriteLine("FusionUnlocked," + (quests.FusionUnlocked ? "true" : "false"));
        sw.WriteLine("FusionEfficiency," + quests.FusionEfficiency.ToString());
        sw.WriteLine("ImportCharacterCap," + quests.ImportCap.ToString());
        sw.WriteLine("ImportCharacterCapHalf," + quests.ImportCapHalf.ToString());
        sw.WriteLine("CharacterLevelCap," + quests.LevelCap.ToString());
        sw.WriteLine("CharacterFusionCap," + quests.FusionCap.ToString());
        QuestDef[] all = QuestCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            QuestRecord record;
            if (!quests.TryGet(all[i].Id, out record))
                continue;
            if (!record.Cleared && !record.Claimed && !record.Locked)
                continue;
            int cleared = record.Cleared ? 1 : 0;
            int claimed = record.Claimed ? 1 : 0;
            int choice = record.Choice;
            if (choice != 1 && choice != 2)
                choice = 0;
            int locked = record.Locked ? 1 : 0;
            sw.WriteLine("QuestState[" + all[i].Id.ToString() + "]," + cleared.ToString() + "," + claimed.ToString() + "," + choice.ToString() + "," + locked.ToString());
        }
    }

    static bool TryReadQuestLine(QuestSave quests, string[] values)
    {
        if (values == null || values.Length < 2)
            return false;
        string key = values[0];
        if (key == "TotalProducedR")
        {
            quests.TotalR = ReadUlong(values);
            quests.HasTotalR = true;
            return true;
        }
        if (key == "TotalProducedG")
        {
            quests.TotalG = ReadUlong(values);
            quests.HasTotalG = true;
            return true;
        }
        if (key == "TotalProducedB")
        {
            quests.TotalB = ReadUlong(values);
            quests.HasTotalB = true;
            return true;
        }
        if (key == "PixelCompletionCount")
        {
            quests.PixelCompletions = ReadUlong(values);
            quests.HasPixel = true;
            return true;
        }
        if (key == "CharacterCompletionCount")
        {
            quests.CharacterCompletions = ReadUlong(values);
            quests.HasCharacter = true;
            return true;
        }
        if (key == "GalleryClearCount")
        {
            long number;
            if (!long.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("GalleryClearCount");
            if (number < 0)
                number = 0;
            quests.GalleryClears = number;
            quests.HasGallery = true;
            return true;
        }
        if (key == "EnemyDefeatCount")
        {
            quests.EnemyDefeats = ReadUlong(values);
            quests.HasEnemy = true;
            return true;
        }
        if (key == "ExpOrbUseCount")
        {
            quests.ExpOrbUses = ReadUlong(values);
            quests.HasExpOrbUses = true;
            return true;
        }
        if (key == "QuestMigratedSwap52And55")
        {
            quests.MigratedSwap52And55 = values[1] == "true";
            return true;
        }
        if (key.StartsWith("RecruitDefeat[") && key.EndsWith("]"))
        {
            string sizeText = key.Substring("RecruitDefeat[".Length, key.Length - "RecruitDefeat[".Length - 1);
            int size;
            if (!int.TryParse(sizeText, NumberStyles.Integer, CultureInfo.InvariantCulture, out size) || size < 1)
                throw new FormatException("RecruitDefeat");
            quests.RecruitDefeats[size] = ReadUlong(values);
            return true;
        }
        if (key == "FusionUnlocked")
        {
            quests.FusionUnlocked = values[1] == "true";
            quests.HasFusionUnlocked = true;
            return true;
        }
        if (key == "FusionEfficiency")
        {
            int number;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("FusionEfficiency");
            if (number < 0)
                number = 0;
            quests.FusionEfficiency = number;
            quests.HasFusionEfficiency = true;
            return true;
        }
        if (key == "ImportCharacterCap")
        {
            int number;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("ImportCharacterCap");
            quests.ImportCap = number;
            quests.HasImport = true;
            return true;
        }
        if (key == "ImportCharacterCapHalf")
        {
            int number;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("ImportCharacterCapHalf");
            quests.ImportCapHalf = number == 1 ? 1 : 0;
            quests.HasImportCapHalf = true;
            return true;
        }
        if (key == "CharacterLevelCap")
        {
            int number;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("CharacterLevelCap");
            if (number < BattleBalanceConfig.InitialLevelCap)
                number = BattleBalanceConfig.InitialLevelCap;
            if (number > BattleBalanceConfig.LevelCapCeiling)
                number = BattleBalanceConfig.LevelCapCeiling;
            quests.LevelCap = number;
            quests.HasLevelCap = true;
            return true;
        }
        if (key == "CharacterFusionCap")
        {
            int number;
            if (!int.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                throw new FormatException("CharacterFusionCap");
            if (number < FusionBonus.InitialCap)
                number = FusionBonus.InitialCap;
            if (number > FusionBonus.CapCeiling)
                number = FusionBonus.CapCeiling;
            quests.FusionCap = number;
            quests.HasFusionCap = true;
            return true;
        }
        if (!key.StartsWith("QuestState[") || !key.EndsWith("]"))
            return false;
        int id;
        string inside = key.Substring("QuestState[".Length, key.Length - "QuestState[".Length - 1);
        if (!int.TryParse(inside, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id < 1)
            throw new FormatException("QuestState");
        if (QuestCatalog.Find(id) == null)
            return true;
        if (values.Length < 4)
            throw new FormatException("QuestState");
        int cleared = ReadQuestFlag(values[1]);
        int claimed = ReadQuestFlag(values[2]);
        int choice = ReadQuestFlag(values[3]);
        int locked = 0;
        if (values.Length >= 5)
        {
            locked = ReadQuestFlag(values[4]);
            if (locked != 0 && locked != 1)
                locked = 0;
        }
        if (choice == 0 || choice == 1 || choice == 2)
        {
            QuestRecord record = quests.GetOrCreate(id);
            record.Cleared = cleared == 1 || claimed == 1;
            record.Claimed = claimed == 1;
            record.Choice = choice == 1 || choice == 2 ? choice : 0;
            record.Locked = locked == 1;
        }
        return true;
    }

    static int ReadQuestFlag(string value)
    {
        int number;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            throw new FormatException("QuestState");
        return number;
    }

    static bool TryReadSlotState(ProductionSlotState slots, string key, string value)
    {
        int number;
        bool parsed = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
        if (key == "PixelProductionSlots" && parsed)
            slots.PixelSlots = number;
        else if (key == "CharacterProductionSlots" && parsed)
            slots.CharacterSlots = number;
        else if (key == "AdUnlockedPixelSlots" && parsed)
            slots.AdPixelSlots = number;
        else if (key == "AdUnlockedCharacterSlots" && parsed)
            slots.AdCharacterSlots = number;
        else if (key == "ClaimedQuestCount" && parsed)
            slots.ClaimedQuests = number;
        else if (key == "ClaimedPixelAdCount" && parsed)
            slots.ClaimedPixelAdQuests = number;
        else if (key == "ClaimedCharacterAdCount" && parsed)
            slots.ClaimedCharacterAdQuests = number;
        else if (key == "IapProductionSlots1")
            slots.IapPlus1 = value == "true";
        else if (key == "IapProductionSlots3")
            slots.IapPlus3 = value == "true";
        else if (key == "IapProductionSlots5")
            slots.IapPlus5 = value == "true";
        else if (key == "IapProductionSlots10")
            slots.IapPlus10 = value == "true";
        else
            return false;
        return true;
    }

    static bool TrySlotIndex(string key, out int index)
    {
        index = 0;
        if (string.IsNullOrEmpty(key))
            return false;
        int open = key.IndexOf('[');
        int close = key.IndexOf(']');
        if (open < 0 || close <= open)
            return false;
        if (!int.TryParse(key.Substring(open + 1, close - open - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out index))
            return false;
        return index >= 1 && index <= Constants.PRODUCTION_SLOT_MAX;
    }

    static ulong ReadUlong(string[] values)
    {
        if (values == null || values.Length < 2)
            throw new FormatException("値がありません");
        ulong number;
        if (!ulong.TryParse(values[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            throw new FormatException("数値ではありません");
        return number;
    }

    static uint ReadUint(string[] values)
    {
        ulong number = ReadUlong(values);
        if (number > uint.MaxValue)
            throw new OverflowException("uint の範囲を超えています");
        return (uint)number;
    }

    // 途中挿入より古いセーブの並びを、今の ID に合わせる
    static int ShiftedCharacterSlot(int index, string savedVersion)
    {
        if (index < 1)
            return index;
        if (CompareVersions(savedVersion, "0.0.2") < 0 && index >= 4)
            index++;
        if (CompareVersions(savedVersion, "0.0.3") < 0 && index >= 9)
            index++;
        // 0.0.7 は 16〜20 を新しいキャラにした。空きだった 22 は捨て、19〜21 は +2、23 以降は +1。
        if (CompareVersions(savedVersion, "0.0.7") < 0)
        {
            if (index == 22)
                return 0;
            if (index >= 23)
                index++;
            else if (index >= 19)
                index += 2;
        }
        // 0.0.8 は ID 14 に灰の16スライムを入れ、白の16スライムを 15 へ移した。空きだった 15 は捨てる。
        if (CompareVersions(savedVersion, "0.0.8") < 0)
        {
            if (index == 15)
                return 0;
            if (index == 14)
                index = 15;
        }
        // 0.0.9 は ID 26〜30 に新しいキャラを入れ、それ以降を 5 つ後ろへずらした。
        if (CompareVersions(savedVersion, "0.0.9") < 0 && index >= 26)
            index += 5;
        return index;
    }

    static uint ShiftCharacterId(uint id, string savedVersion)
    {
        if (id == 0)
            return 0;
        if (id >= ImportedCharacters.FirstId)
            return id;
        int shifted = ShiftedCharacterSlot((int)id, savedVersion);
        if (shifted < 1 || shifted > Constants.CHARACTERS_ALL_NUM)
            return 0;
        return (uint)shifted;
    }

    // この版で新しく入った枠には、古い空きデータの上書きをしない
    static bool IsInsertedCharacterSlot(int slot, string savedVersion)
    {
        if (CompareVersions(savedVersion, "0.0.2") < 0 && slot == 4)
            return true;
        if (CompareVersions(savedVersion, "0.0.3") < 0 && (slot == 7 || slot == 8 || slot == 9))
            return true;
        if (CompareVersions(savedVersion, "0.0.7") < 0 && slot >= 16 && slot <= 20)
            return true;
        if (CompareVersions(savedVersion, "0.0.8") < 0 && slot == 14)
            return true;
        if (CompareVersions(savedVersion, "0.0.9") < 0 && slot >= 26 && slot <= 30)
            return true;
        return false;
    }
}
