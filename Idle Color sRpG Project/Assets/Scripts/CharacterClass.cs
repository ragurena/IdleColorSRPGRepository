using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System.IO;
//using OpenCvSharp;



public enum CharacterType { None, Fire, Grass, Water, Light, Dark };
public enum Place { None, CreateR, CreateG, CreateB, CreatePixel, CreateCharacter, Hospital, Battle };

public class ExistColor
{
    public Color Color = new Color(0,0,0);
    public uint Num = 0;

    public ExistColor(Color argColor, uint argNum)
    {
        Color = argColor;
        Num = argNum;
    }
}

// その一辺の画像が出せる、各ステータスの上限。
public struct SizeStatCeiling
{
    public ulong HP;
    public ulong ATK;
    public ulong DEF;
    public ulong SPD;
    public ulong LUC;
    public ulong R;
    public ulong G;
    public ulong B;
}


public class CharacterClass //: MonoBehaviour
{
    //キャラクターのID
    public uint ID;
    //正規化済みのキャラクター画像。生産中はこれを使い、PNGは読み直さない
    public Texture2D ImageTexture2D;
    public string ImagePath;
    //キャラクターの名前
    public string Name;
    //サイズ
    public ushort Size;
    //TODO:観察ピクセル数
    public uint KnownPixels;
    //図鑑で倒したことがある。倒すまではシルエット
    public bool CatalogOpened;
    // 初めて仲間にしたあと、図鑑で見るか、生産・対象・編成に入れるまで赤丸に残す
    public bool CatalogNew;
    //属性
    public CharacterType CharacterType;
    // 読み込みキャラの属性チェンジを1回使ったか。消す・セーブ消去で消える。
    public bool AttributeChangeUsed;
    // 読み込みキャラ。敵として出るとき左右反転しない。
    public bool NoEnemyFlip;
    //代表カラーと弱点カラー。0〜255。起動時に画像から計算し、セーブしない
    public int RepresentativeR;
    public int RepresentativeG;
    public int RepresentativeB;
    public int WeaknessR;
    public int WeaknessG;
    public int WeaknessB;
    //このキャラが攻撃を受けると不利なタイプ。起動時に属性から決める
    public CharacterType WeaknessType;
    //これまでに到達した所持数の最大。戦闘で減っても下がらない
    public ulong OwnedNumMax;
    //現在の所持数。戦闘の残機と同じ。1のときにHPが0になると0になって戦闘不能。最大は BattleBalanceConfig.MaxOwnedCount（版ごとの表）
    public ulong OwnedNumCur;
    // ×1、×0.8、×0.5 の内訳。合計が OwnedNumCur
    public OwnedStock Stock;
    // 作者の人ID。0 は作者なし
    public int AuthorPersonId;
    public bool AuthorSpecified;
    //TODO:転生回数
    public ulong ReincarnationTimes;
    //残機合成の回数。1回につき、基礎＋レベル成長後の HP/ATK/DEF と RGB生産量が5%増える。
    //ピクセル生産は合成1回ごとに1増え、キャラ生産は合成10回ごとに1増える。
    public ulong FusionCount;
    //TODO:レベル
    public ulong Level = 1;
    //TODO:経験値
    public ulong Exp;
    public ulong ExpMax;

    public void GainOwned(int amount, int cap)
    {
        GainOwnedTier(OwnedTier.Full, amount, cap);
    }

    public void GainOwnedTier(OwnedTier tier, int amount, int cap)
    {
        if (amount <= 0)
            return;
        EnsureStock();
        Stock.Add(tier, amount, cap);
        ApplyStockTotal();
    }

    public bool ConsumeOwned(int amount, bool halfFirst, int cap)
    {
        EnsureStock();
        if (amount <= 0)
            return true;
        if (Stock.Total < amount)
            return false;
        Stock.Consume(amount, halfFirst);
        ApplyStockTotal();
        return true;
    }

    public void SetOwnedCur(int count, int cap)
    {
        if (count < 0)
            count = 0;
        EnsureStock();
        Stock.MatchTotal(count, cap);
        ApplyStockTotal();
    }

    public void RestoreStock(OwnedStock stock, ulong ownedMax)
    {
        Stock = stock;
        Stock.Specified = true;
        ApplyStockTotal();
        OwnedNumMax = ownedMax;
    }

    public void EnsureStock()
    {
        long current = OwnedNumCur > (ulong)long.MaxValue ? long.MaxValue : (long)OwnedNumCur;
        Stock.AdoptLegacy(current);
        ApplyStockTotal();
    }

    public double NextLifeMultiplier(PersonBalanceConfig config)
    {
        EnsureStock();
        return Stock.NextLifeMultiplier(config);
    }

    public string StockText()
    {
        return StockText(false);
    }

    public string StockText(bool compact)
    {
        EnsureStock();
        return OwnedStock.Format(Stock.Full, Stock.Eight, Stock.Half, compact);
    }

    void ApplyStockTotal()
    {
        Stock.ClampTotal(BattleBalanceConfig.MaxOwnedCount);
        long total = Stock.Total;
        if (total < 0)
            total = 0;
        OwnedNumCur = (ulong)total;
        RaiseOwnedMax();
    }

    public void RaiseOwnedMax()
    {
        if (OwnedNumCur > OwnedNumMax)
            OwnedNumMax = OwnedNumCur;
    }

    //ステータス　0:トータル　1:基本ステータス　2:レベルステータス　3:武器ステータス　4:装飾品ステータス
    public StatisticsClass[] Stats = new StatisticsClass[5];
    // 絵の各ピクセルの R・G・B を全部足した値。読み込みの消費に使う。
    public ulong SumPixelR;
    public ulong SumPixelG;
    public ulong SumPixelB;

    ////体力
    //ulong HPMax;
    //ulong HPCur;
    ////攻撃力
    //ulong ATK;
    ////防御力
    //ulong DEF;
    ////素早さ
    //ulong SPD;
    ////運
    //ulong LUC;
    ////観察力
    //ulong OBS;
    ////TODO:治癒力
    //ulong HealPower;
    ////RGB作成数
    //ulong RCreates;
    //ulong GCreates;
    //ulong BCreates;
    //描画数
    public uint PaintPixels;

    //TODO:瀕死フラグ
    public bool FlagFNT;
    //TODO:居場所
    public Place Whereabouts;
    //TODO:装備武器
    //TODO:装備装飾品

    //TODO:ピクセル作成数
    //ulong GetCreatePixels(int r,int g,int b);

    //諧調数
    uint GradationNum = 0;
    //uint[,,] ExistsColors = new uint[256, 256, 256];
    //public uint GetExistsColors(Color argColor);
    public List<ExistColor> ListExistsColors = new List<ExistColor>();

    //透過ピクセル数
    public uint APixels = 0;

    // 画像の一辺の二乗から透過を引いた数。0にはしない。
    public int OpaquePixelCount()
    {
        int area = Size * Size;
        if (area < 1)
            return 1;
        int transparent = APixels > (uint)area ? area : (int)APixels;
        int opaque = area - transparent;
        if (opaque < 1)
            return 1;
        return opaque;
    }

    // 必要経験値の元。非透過ピクセル数 × 属性値。属性値は倒したときの経験値と同じ。0にはしない。
    public long LevelExpBase()
    {
        long opaque = OpaquePixelCount();
        if (opaque < 1)
            opaque = 1;
        long attribute = AttributeColorValue.GetAttributeColorValue(
            BattleCharacterFactory.ToAttribute(CharacterType),
            RepresentativeR, RepresentativeG, RepresentativeB);
        if (attribute < 1)
            attribute = 1;
        if (opaque > long.MaxValue / attribute)
            return long.MaxValue;
        return opaque * attribute;
    }

    // 読み込みキャラと、主人公が作者のキャラはレベル上げに必要な経験値が軽い。
    public bool EasyLevelExp()
    {
        return AuthorPersonId == PersonIds.Protagonist;
    }


    public CharacterClass()
    {
        //Debug.Log("new StatisticsClass");
        for (int i = 0; i < 5; i++)
        {
            Stats[i] = new StatisticsClass();
            //Stats[i] = GameObject.Find("GameObject").GetComponent<StatisticsClass>();
            //Stats[i] = GetComponent<StatisticsClass>();
        }

    }

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // 起動時に、同じオブジェクトの進行だけを初期値へ戻す
    public void ClearProgressionForReload()
    {
        ID = 0;
        Name = null;
        ImagePath = null;
        ImageTexture2D = null;
        Size = 0;
        KnownPixels = 0;
        CatalogOpened = false;
        CatalogNew = false;
        CharacterType = CharacterType.None;
        AttributeChangeUsed = false;
        NoEnemyFlip = false;
        RepresentativeR = 0;
        RepresentativeG = 0;
        RepresentativeB = 0;
        WeaknessR = 0;
        WeaknessG = 0;
        WeaknessB = 0;
        WeaknessType = CharacterType.None;
        OwnedNumMax = 0;
        OwnedNumCur = 0;
        Stock = default(OwnedStock);
        AuthorPersonId = 0;
        AuthorSpecified = false;
        ReincarnationTimes = 0;
        FusionCount = 0;
        Level = 1;
        Exp = 0;
        ExpMax = 0;
        FlagFNT = false;
        Whereabouts = Place.None;
        APixels = 0;
        if (ListExistsColors != null)
            ListExistsColors.Clear();
        else
            ListExistsColors = new List<ExistColor>();
        if (Stats == null || Stats.Length < 5)
            Stats = new StatisticsClass[5];
        for (int i = 0; i < Stats.Length; i++)
            Stats[i] = new StatisticsClass();
    }

    //public bool MakeCharacter(Texture2D argImage, uint argID, string argName)
    public bool MakeCharacter(string argImagePath, uint argID, string argName)
    {
        Debug.Log("argImagePath : " + argImagePath);

        string normalizedPath = NormalizedImagePath(argImagePath);
        if (NormalizedIsCurrent(argImagePath, normalizedPath))
        {
            ImagePath = LoadNormalizedImage(normalizedPath);
            if (ImagePath == null)
                return false;
            return FinishMakeCharacter(argID, argName);
        }

        Texture2D Image = null;
        bool destroySourceImage = false;
        // 1. パスがちゃんと指定されている場合だけ読み込みを試みる
        if (!string.IsNullOrWhiteSpace(argImagePath))
        {
            Image = ImagegUtility.ReadPng(argImagePath);
            destroySourceImage = Image != null;
        }// 2. パスが空、または画像の読み込みに失敗した場合は、Resourcesの仮画像(NoImageSprite)を使う
        if (Image == null)
        {
            Debug.LogWarning("キャラクター画像の読み込みに失敗したため、仮画像(NoImageSprite)を適用します。");// ResourcesからSpriteとして読み込んで、その中身のテクスチャ(texture)を取得する
            Sprite noImageSprite = Resources.Load<Sprite>("NoImageSprite");
            if (noImageSprite != null)
            {
                Image = noImageSprite.texture;
            }
        }


        if (Image == null)
        {
            Debug.Log("Error!!!!!!!!!");
            return false;
        }

        //画像が正方形でない場合
        if (Image.width != Image.height)
        {
            Debug.Log("Error!!!!!!!!!");
            return false;
        }

        Size = (ushort)Image.height;

        //ImageTexture2D = NomalizationImage(argImage);
        Debug.Log("MakeCharacter ImagePath : " + ImagePath);
        ImagePath = NomalizationImage(Image, argImagePath);
        Debug.Log("MakeCharacter ImagePath : " + ImagePath);
        if (ImagePath == null)
        {
            if (destroySourceImage)
                Object.DestroyImmediate(Image);
            return false;
        }

        bool made = FinishMakeCharacter(argID, argName);

        if (destroySourceImage)
            Object.DestroyImmediate(Image);

        return made;
    }

    bool FinishMakeCharacter(uint argID, string argName)
    {
        ID = argID;

        Name = argName;

        //TODO:OwnedNumCur仮置き
        OwnedNumCur = 1;
        RaiseOwnedMax();

        Whereabouts = Place.None;

        //TODO:ステータスの設定
        if (CalcCharacterStats() == false)
        {
            Debug.Log("Error!!!!!!!!!");
            return false;
        }
        CalcTotalStats();

        Debug.Log("ID[" + ID + "] " + Name + "\n" +
                "Size : " + Size + "\n" +
                "CharacterType : " + CharacterType + "\n" +
                "HPMax : " + Stats[1].HPMax + "\n" +
                "HPCur : " + Stats[1].HPCur + "\n" +
                "ATK : " + Stats[1].ATK + "\n" +
                "DEF : " + Stats[1].DEF + "\n" +
                "SPD : " + Stats[1].SPD + "\n" +
                "LUC : " + Stats[1].LUC + "\n" +
                "OBS : " + Stats[1].OBS + "\n" +
                "RCreates : " + Stats[1].RCreates + "\n" +
                "GCreates : " + Stats[1].GCreates + "\n" +
                "BCreates : " + Stats[1].BCreates
            );

        return true;
    }

    // 所持やレベルは残して、元画像から減色だけ作り直す
    public bool ReloadSourceImage(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            return false;
        string normalized = NormalizedImagePath(sourcePath);
        if (!string.IsNullOrEmpty(normalized) && File.Exists(normalized))
        {
            try
            {
                File.Delete(normalized);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("減色画像を消せませんでした。 " + exception.Message);
                return false;
            }
        }
        Texture2D image = ImagegUtility.ReadPng(sourcePath);
        if (image == null)
            return false;
        Texture2D previous = ImageTexture2D;
        string path = NomalizationImage(image, sourcePath);
        UnityEngine.Object.DestroyImmediate(image);
        if (string.IsNullOrEmpty(path))
            return false;
        ImagePath = path;
        if (previous != null && previous != ImageTexture2D)
            UnityEngine.Object.Destroy(previous);
        return true;
    }

    // 減色済みが元画像より古いときは、前の読み込みの絵なので使わない。
    static bool NormalizedIsCurrent(string sourcePath, string normalizedPath)
    {
        if (string.IsNullOrEmpty(normalizedPath) || !File.Exists(normalizedPath))
            return false;
        if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            return true;
        try
        {
            return File.GetLastWriteTimeUtc(normalizedPath) >= File.GetLastWriteTimeUtc(sourcePath);
        }
        catch (System.Exception)
        {
            return false;
        }
    }

    string NormalizedImagePath(string argImagePath)
    {
        if (string.IsNullOrWhiteSpace(argImagePath))
            return null;
        string fileName = Path.GetFileName(argImagePath);
        if (string.IsNullOrEmpty(fileName) || argImagePath.Length < fileName.Length)
            return null;
        return argImagePath.Substring(0, argImagePath.Length - fileName.Length) + "Nomalization/Nomalization_" + fileName;
    }

    string LoadNormalizedImage(string resultImagePath)
    {
        ImageTexture2D = ImagegUtility.ReadPng(resultImagePath);
        if (ImageTexture2D == null)
        {
            Debug.Log("Error!!!!!!!!!");
            return null;
        }
        ImageTexture2D.filterMode = FilterMode.Point;
        ImageTexture2D.Apply();
        Size = (ushort)ImageTexture2D.height;
        return resultImagePath;
    }

    //Texture2D NomalizationImage(Texture2D argImage)
    string NomalizationImage(Texture2D argImage, string argImagePath)
    {
        Debug.Log("argImage : " + argImage);

        if (argImage == null)
        {
            Debug.Log("Error!!!!!!!!!");
            return null;
        }

        //画像が正方形でない場合
        if (argImage.width != argImage.height)
        {
            Debug.Log("Error!!!!!!!!!");
            return null;
        }

        if(!(argImage.width == 8 ||
           argImage.width == 16 ||
           argImage.width == 32 ||
           argImage.width == 64 ||
           argImage.width == 128 //||
           //argImage.width == 256 ||
           //argImage.width == 512 ||
           //argImage.width == 1024 ||
           //argImage.width == 2048
           ))
        {
            Debug.Log("Error!!!!!!!!!");
            return null;
        }

        string existingPath = NormalizedImagePath(argImagePath);
        if (NormalizedIsCurrent(argImagePath, existingPath))
            return LoadNormalizedImage(existingPath);

        //ポスタリゼーションし、アルファを二値化する。元画像は書き換えない
        Texture2D resultTexture2D = MakePosterizedTexture(argImage);
        if (resultTexture2D == null)
            return null;

        // オリジナルは書き換えず、ポスタリゼーション済みを別ファイルに保存する
        string FileName = Path.GetFileName(argImagePath);
        string resultDirectory = argImagePath.Substring(0, argImagePath.Length - FileName.Length) + "Nomalization";
        if (!Directory.Exists(resultDirectory))
            Directory.CreateDirectory(resultDirectory);
        string resultImagePath = resultDirectory + "/Nomalization_" + FileName;
        Debug.Log("resultImagePath : " + resultImagePath);
        File.WriteAllBytes(resultImagePath, resultTexture2D.EncodeToPNG());
        Object.DestroyImmediate(resultTexture2D);

        // 表示も数値も、保存したファイルを読み直したものを使う
        return LoadNormalizedImage(resultImagePath);
    }

    // 階調を揃え、アルファ 0.5 未満を透過にする。戻り値は新しい画像で、元画像は残る。
    public static Texture2D MakePosterizedTexture(Texture2D srcTex)
    {
        Texture2D posterized = Posterization(srcTex, GameConfig.GRADATION_LEVELS);
        if (posterized == null)
            return null;

        Color[] pixels = posterized.GetPixels();
        int width = posterized.width;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a < 0.5f)
            {
                pixels[i].a = 0f;
                pixels[i].r = 0f;
                pixels[i].g = 0f;
                pixels[i].b = 0f;
            }
            else
            {
                pixels[i].a = 1f;
            }
        }

        posterized.SetPixels(0, 0, width, posterized.height, pixels);
        posterized.filterMode = FilterMode.Point;
        posterized.Apply();
        return posterized;
    }

    /// <summary>
    /// ピクセル生産と同じ階調へ減色する。8階調なら各色 0, 32, 64, 96, 128, 160, 192, 224。240以上は255。
    /// </summary>
    /// <param name="srcTex">読み込んだ元画像</param>
    /// <param name="levels">色の段階数（例: 4〜8）</param>
    public static Texture2D Posterization(Texture2D srcTex, int levels = 4)
    {
        if (srcTex == null) return null;
        if (levels < 2)
            levels = 2;

        Color[] pixels = srcTex.GetPixels();
        Color[] newPixels = new Color[pixels.Length];
        int step = 256 / levels;

        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];

            if (c.a > 0.01f)
            {
                c.r = SnapChannel(c.r, step, levels);
                c.g = SnapChannel(c.g, step, levels);
                c.b = SnapChannel(c.b, step, levels);
            }

            newPixels[i] = c;
        }

        // 3. 新しい Texture2D を作成してピクセルを適用
        Texture2D resultTex = new Texture2D(srcTex.width, srcTex.height, TextureFormat.RGBA32, false);
        resultTex.SetPixels(newPixels);
        resultTex.Apply();

        return resultTex;
    }

    // 0〜255 を、ピクセル一覧と同じ刻みのいちばん近い値にする。
    // 最終段の 255 は、1つ下との境より上を白にする。8階調なら 240 以上が 255、未満が 224。
    static float SnapChannel(float channel, int step, int levels)
    {
        int value = Mathf.RoundToInt(channel * 255f);
        if (value < 0)
            value = 0;
        if (value > 255)
            value = 255;

        int lastStep = (levels - 1) * step;
        if (lastStep > 254)
            lastStep = 254;
        int whiteFrom = (lastStep + 255 + 1) / 2;
        if (value >= whiteFrom)
            return 1f;

        int index = (value + step / 2) / step;
        if (index < 0)
            index = 0;
        if (index >= levels)
            index = levels - 1;

        int snapped = index * step;
        if (snapped > 255)
            snapped = 255;
        return snapped / 255f;
    }

    bool CalcCharacterStats()
    {
        return CalcCharacterStats(false, CharacterType.None);
    }

    bool CalcCharacterStats(bool keepAttribute, CharacterType attribute)
    {
        if (ImageTexture2D == null)
            ImageTexture2D = ImagegUtility.ReadPng(ImagePath);

        if (ImageTexture2D == null)
        {
            Debug.Log("Error!!!!!!!!!");
            return false;
        }

        Color[] ImageColor = ImageTexture2D.GetPixels(0, 0, ImageTexture2D.width, ImageTexture2D.height);

        // LUC は、メインの島と、その2.5%以上の大きさの島の数。それ以外の基礎値は、最も大きい島のピクセルだけを数える。
        uint islandCount;
        uint largestIslandSize;
        bool[] body;
        CountOpaqueIslands(ImageColor, ImageTexture2D.width, ImageTexture2D.height, out islandCount, out largestIslandSize, out body);

        uint RPixelValues = 0;
        uint GPixelValues = 0;
        uint BPixelValues = 0;
        uint bodyR = 0;
        uint bodyG = 0;
        uint bodyB = 0;
        uint RPixels = 0;
        uint GPixels = 0;
        uint BPixels = 0;
        uint firePixels = 0;
        uint grassPixels = 0;
        uint waterPixels = 0;
        uint lightPixels = 0;
        uint darkPixels = 0;
        long hpSteps = 0;
        long atkFire = 0;
        long atkGrass = 0;
        long atkWater = 0;
        long atkLight = 0;
        long atkDark = 0;
        APixels = 0;
        uint NoneRGBPixels = 0;
        ListExistsColors.Clear();
        List<ExistColor> bodyColors = new List<ExistColor>();


        for (int x = 0; x < ImageTexture2D.width; x++)
        {
            for (int y = 0; y < ImageTexture2D.height; y++)
            {
                int index = x + y * ImageTexture2D.width;
                Color source = ImageColor[index];

                // 読み込みで消費する RGB は、画像全体の合計のまま。
                RPixelValues += (uint)ColorByte(source.r);
                GPixelValues += (uint)ColorByte(source.g);
                BPixelValues += (uint)ColorByte(source.b);

                if (source.a != 0.0)
                    AddColorCount(ListExistsColors, source);

                if (source.a == 0.0)
                {
                    APixels++;
                    continue;
                }

                int channelR = ColorByte(source.r);
                int channelG = ColorByte(source.g);
                int channelB = ColorByte(source.b);

                if (body == null || index >= body.Length || body[index] == false)
                    continue;

                AddColorCount(bodyColors, source);
                bodyR += (uint)channelR;
                bodyG += (uint)channelG;
                bodyB += (uint)channelB;

                float brightness = (source.r + source.g + source.b) * 255f / 3f;
                int stepR = AttributeColorValue.ChannelStep(channelR);
                int stepG = AttributeColorValue.ChannelStep(channelG);
                int stepB = AttributeColorValue.ChannelStep(channelB);
                long stepSum = (long)stepR + stepG + stepB;
                hpSteps += stepSum;

                if (source.r > source.g && source.r > source.b)
                {
                    RPixels++;
                    atkFire += stepR;
                    firePixels++;
                }
                else if (source.g > source.r && source.g > source.b)
                {
                    GPixels++;
                    atkGrass += stepG;
                    grassPixels++;
                }
                else if (source.b > source.r && source.b > source.g)
                {
                    BPixels++;
                    atkWater += stepB;
                    waterPixels++;
                }
                else
                {
                    NoneRGBPixels++;
                    if (brightness > 128f)
                        lightPixels++;
                    else
                        darkPixels++;
                }

                if (brightness > 128f)
                    atkLight += stepSum;
                else
                    atkDark += BattleMath.CeilDivPositive(stepSum, 3);
            }
        }
        SumPixelR = RPixelValues;
        SumPixelG = GPixelValues;
        SumPixelB = BPixelValues;
        Debug.Log("PixelValues\n" +
                  "RPixelValues : " + RPixelValues + "\n" +
                  "GPixelValues : " + GPixelValues + "\n" +
                  "BPixelValues : " + BPixelValues);

        //ListExistsColorsのソート
        IOrderedEnumerable<ExistColor> sortList =
            ListExistsColors.OrderBy(item => item.Color.r).ThenBy(item => item.Color.g).ThenBy(item => item.Color.b);
        List< ExistColor> tmpList = new List<ExistColor>();
        foreach (ExistColor element in sortList)
        {
            tmpList.Add(element);
        }
        ListExistsColors.Clear();
        ListExistsColors = tmpList;


        // 属性決め。最大の島の各ピクセルを火草水光闇に分け、いちばん多い属性にする。
        // 同数なら、その島の RGB 総量で決める。手直しでは今までの属性を残す。
        if (keepAttribute)
            CharacterType = attribute;
        else
            CharacterType = DecideAttribute(firePixels, grassPixels, waterPixels, lightPixels, darkPixels, bodyR, bodyG, bodyB);

        uint opaqueCount = RPixels + GPixels + BPixels + NoneRGBPixels;
        int side = ImageTexture2D.width;
        if (side < 1)
            side = 1;
        long atkSteps = 0;
        switch (CharacterType)
        {
            case CharacterType.Fire:
                atkSteps = atkFire;
                break;
            case CharacterType.Grass:
                atkSteps = atkGrass;
                break;
            case CharacterType.Water:
                atkSteps = atkWater;
                break;
            case CharacterType.Light:
                atkSteps = atkLight;
                break;
            case CharacterType.Dark:
                atkSteps = atkDark;
                break;
            default:
                atkSteps = 0;
                break;
        }
        // ATK = 最大の島で、属性に合うピクセルの階調番号の合計 / 一辺。DEF = その島のピクセル数 / 一辺。端数は切り上げ。
        Stats[1].ATK = (ulong)BattleMath.CeilDivPositive(atkSteps, side);
        Stats[1].DEF = (ulong)BattleMath.CeilDivPositive(opaqueCount, side);

        //体力 = 最大の島の階調番号 R+G+B の合計 / 辺の段数。8は1、16は2、32は3、64は4。端数は切り上げ。
        long hp = BattleMath.CeilDivPositive(hpSteps, HpSideDivisor(side));
        if (hp < 1)
            hp = 1;
        Stats[1].HPMax = (ulong)hp;
        Stats[1].HPCur = Stats[1].HPMax;

        //素早さ。最大の島以外（透過と、離れた島）が画像に占める割合。
        int area = ImageTexture2D.width * ImageTexture2D.height;
        int outsideBody = area - (int)largestIslandSize;
        if (outsideBody < 0)
            outsideBody = 0;
        int outsideRatio = area > 0 ? (int)(((float)outsideBody / area) * 100f) : 0;
        Stats[1].SPD = (byte)ClampSpd(outsideRatio);

        //諧調数の算出。最大の島にある色だけ。
        {
            GradationNum = 0;

            GradationNum = (uint)bodyColors.Count;
            foreach(ExistColor E in bodyColors)
            {
                Debug.Log("諧調 : r" + ColorByte(E.Color.r) + " g" + ColorByte(E.Color.g) + " b" + ColorByte(E.Color.b));
            }

            //運の算出。メインの島に加え、その2.5%以上の島だけを1つにつき1。1〜10に収める。
            Stats[1].LUC = ClampLuc(islandCount);
            //観察力の算出
            Stats[1].OBS = GradationNum;
            PaintPixels = GradationNum;
        }


        //RGB作成数の算出
        Debug.Log("Pixels \n" + 
                  "APixels : " + APixels + "\n" +
                  "RPixels : " + RPixels + "\n" +
                  "GPixels : " + GPixels + "\n" +
                  "BPixels : " + BPixels + "\n" +
                  "NoneRGBPixels : " + NoneRGBPixels + "\n" +
                  "Total : " + (APixels + RPixels + GPixels + BPixels + NoneRGBPixels));

        RPixels += NoneRGBPixels / 3;
        GPixels += NoneRGBPixels / 3;
        BPixels += NoneRGBPixels / 3;
        if (NoneRGBPixels % 3 == 1)
        {
            RPixels++;
        }
        else if (NoneRGBPixels % 3 == 2)
        {
            RPixels++;
            GPixels++;
        }
        Debug.Log("Pixels \n" +
                  "RPixels : " + RPixels + "\n" +
                  "GPixels : " + GPixels + "\n" +
                  "BPixels : " + BPixels + "\n" +
                  "Total : " + (APixels + RPixels + GPixels + BPixels));

        Stats[1].RCreates = AtLeastOne(RPixels);
        Stats[1].GCreates = AtLeastOne(GPixels);
        Stats[1].BCreates = AtLeastOne(BPixels);
        SetRepresentativeColors(bodyColors);

        return true;
    }

    static uint AtLeastOne(uint value)
    {
        return value < 1 ? 1u : value;
    }

    // 画素は1つにつき1属性。R・G・B のどれか1色が最大なら火・草・水。どれも最大でなければ、明るさで光か闇。
    static CharacterType DecideAttribute(uint fire, uint grass, uint water, uint light, uint dark, uint bodyR, uint bodyG, uint bodyB)
    {
        uint best = fire;
        if (grass > best)
            best = grass;
        if (water > best)
            best = water;
        if (light > best)
            best = light;
        if (dark > best)
            best = dark;

        int winners = 0;
        CharacterType winner = CharacterType.None;
        if (best > 0 && fire == best)
        {
            winners++;
            winner = CharacterType.Fire;
        }
        if (best > 0 && grass == best)
        {
            winners++;
            winner = CharacterType.Grass;
        }
        if (best > 0 && water == best)
        {
            winners++;
            winner = CharacterType.Water;
        }
        if (best > 0 && dark == best)
        {
            winners++;
            winner = CharacterType.Dark;
        }
        if (best > 0 && light == best)
        {
            winners++;
            winner = CharacterType.Light;
        }
        if (winners == 1)
            return winner;

        uint opaque = fire + grass + water + light + dark;
        return AttributeFromRgbTotals(bodyR, bodyG, bodyB, opaque);
    }

    static CharacterType AttributeFromRgbTotals(uint bodyR, uint bodyG, uint bodyB, uint opaquePixels)
    {
        if (bodyR > bodyG && bodyR > bodyB)
            return CharacterType.Fire;
        if (bodyG > bodyR && bodyG > bodyB)
            return CharacterType.Grass;
        if (bodyB > bodyR && bodyB > bodyG)
            return CharacterType.Water;
        if (opaquePixels == 0)
            return CharacterType.None;
        float averageBrightness = (bodyR + bodyG + bodyB) / (float)(opaquePixels * 3);
        return averageBrightness > 128f ? CharacterType.Light : CharacterType.Dark;
    }

    void SetRepresentativeColors(List<ExistColor> colors)
    {
        WeaknessType = ToCharacterType(AttributeWeakness.Of(ToBattleAttribute(CharacterType)));

        ExistColor best = null;
        if (colors != null)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                ExistColor color = colors[i];
                if (best == null || color.Num > best.Num)
                    best = color;
            }
        }

        if (best == null)
        {
            RepresentativeR = 0;
            RepresentativeG = 0;
            RepresentativeB = 0;
            WeaknessR = 0;
            WeaknessG = 0;
            WeaknessB = 0;
            return;
        }

        RepresentativeR = ColorChannel(best.Color.r);
        RepresentativeG = ColorChannel(best.Color.g);
        RepresentativeB = ColorChannel(best.Color.b);
        HsvComplement.Complementary(RepresentativeR, RepresentativeG, RepresentativeB, out WeaknessR, out WeaknessG, out WeaknessB);
    }

    static CharacterAttribute ToBattleAttribute(CharacterType type)
    {
        switch (type)
        {
            case CharacterType.Fire: return CharacterAttribute.Fire;
            case CharacterType.Grass: return CharacterAttribute.Grass;
            case CharacterType.Water: return CharacterAttribute.Water;
            case CharacterType.Light: return CharacterAttribute.Light;
            case CharacterType.Dark: return CharacterAttribute.Dark;
            default: return CharacterAttribute.None;
        }
    }

    static CharacterType ToCharacterType(CharacterAttribute type)
    {
        switch (type)
        {
            case CharacterAttribute.Fire: return CharacterType.Fire;
            case CharacterAttribute.Grass: return CharacterType.Grass;
            case CharacterAttribute.Water: return CharacterType.Water;
            case CharacterAttribute.Light: return CharacterType.Light;
            case CharacterAttribute.Dark: return CharacterType.Dark;
            default: return CharacterType.None;
        }
    }

    // 一辺 8 を 1 段として、2 倍になるごとに 1 増やす。8→1、16→2、32→3、64→4。
    static int HpSideDivisor(int side)
    {
        if (side < 16)
            return 1;
        int divisor = 1;
        int span = 8;
        while (span <= side / 2 && span <= int.MaxValue / 2)
        {
            span *= 2;
            divisor++;
        }
        return divisor;
    }

    // 一辺ごとの上限。攻撃は、全部のドットが白い光属性のときが最大になる。
    public static SizeStatCeiling CeilingForSize(int side)
    {
        if (side < 1)
            side = 1;
        long pixels = (long)side * side;
        int stepMax = AttributeColorValue.ChannelStep(255);
        long stepSum = (long)stepMax * 3;
        long hp = BattleMath.CeilDivPositive(stepSum * pixels, HpSideDivisor(side));
        if (hp < 1)
            hp = 1;

        SizeStatCeiling ceiling = new SizeStatCeiling();
        ceiling.HP = (ulong)hp;
        ceiling.ATK = (ulong)BattleMath.CeilDivPositive(stepSum * pixels, side);
        ceiling.DEF = (ulong)BattleMath.CeilDivPositive(pixels, side);
        ceiling.SPD = SpdMax;
        ceiling.LUC = LucMax;
        ulong count = (ulong)pixels;
        ceiling.R = count;
        ceiling.G = count;
        ceiling.B = count;
        return ceiling;
    }

    // 0〜1 の色を、0〜255 のいちばん近い整数にする。切り捨てると 32 が 31 になる。
    public static int ColorByte(float value)
    {
        int channel = Mathf.RoundToInt(value * 255f);
        if (channel < 0)
            return 0;
        if (channel > 255)
            return 255;
        return channel;
    }

    public static float ColorUnit(int channel)
    {
        if (channel < 0)
            channel = 0;
        if (channel > 255)
            channel = 255;
        return channel / 255f;
    }

    static int ColorChannel(float value)
    {
        return ColorByte(value);
    }

    //画像から基礎ステータス(Stats[1])を計算し、レベル-1 回ぶん成長を掛け直してトータルを更新する。
    public bool RecalculateBaseStats(BattleBalanceConfig config)
    {
        return RecalculateBaseStats(config, false, CharacterType.None);
    }

    // 手直し用。属性は残して、画像から基礎ステータスだけ作り直す。
    public bool RecalculateBaseStatsKeepingType(BattleBalanceConfig config, CharacterType attribute)
    {
        return RecalculateBaseStats(config, true, attribute);
    }

    bool RecalculateBaseStats(BattleBalanceConfig config, bool keepAttribute, CharacterType attribute)
    {
        if (ImageTexture2D == null && string.IsNullOrEmpty(ImagePath))
            return false;
        if (CalcCharacterStats(keepAttribute, attribute) == false)
            return false;
        RebuildLevelStats(config);
        return true;
    }

    //Stats[2]を、基礎ステータスへ成長率を (レベル-1) 回ぶん足した増加分にする。レベル1は基礎のまま。
    public void RebuildLevelStats(BattleBalanceConfig config)
    {
        if (config == null)
            config = BattleBalanceConfig.CreateDefault();

        long level = (long)Level;
        if (level < 1)
            level = 1;
        bool levelCapped = level > config.MaxLevel;
        if (levelCapped)
        {
            level = config.MaxLevel;
            Level = (ulong)level;
        }

        long baseHp = ToStatLong(Stats[1].HPMax);
        long baseAtk = ToStatLong(Stats[1].ATK);
        long baseDef = ToStatLong(Stats[1].DEF);
        long grownHp;
        long grownAtk;
        long grownDef;
        long grownSpd;
        BattleLevelGrowth.ApplyLevels(baseHp, baseAtk, baseDef, Stats[1].SPD, level, config, out grownHp, out grownAtk, out grownDef, out grownSpd);

        long hpBonus = grownHp - baseHp;
        long atkBonus = grownAtk - baseAtk;
        long defBonus = grownDef - baseDef;
        long spdBonus = grownSpd - Stats[1].SPD;
        if (hpBonus < 0)
            hpBonus = 0;
        if (atkBonus < 0)
            atkBonus = 0;
        if (defBonus < 0)
            defBonus = 0;
        if (spdBonus < 0)
            spdBonus = 0;
        if (Stats[1].SPD + spdBonus > SpdMax)
            spdBonus = SpdMax - Stats[1].SPD;
        if (spdBonus < 0)
            spdBonus = 0;

        Stats[2].HPMax = (ulong)hpBonus;
        Stats[2].HPCur = (ulong)hpBonus;
        Stats[2].ATK = (ulong)atkBonus;
        Stats[2].DEF = (ulong)defBonus;
        Stats[2].SPD = (byte)spdBonus;

        if (Stats[1].RCreates < 1)
            Stats[1].RCreates = 1;
        if (Stats[1].GCreates < 1)
            Stats[1].GCreates = 1;
        if (Stats[1].BCreates < 1)
            Stats[1].BCreates = 1;
        long baseR = ToStatLong(Stats[1].RCreates);
        long baseG = ToStatLong(Stats[1].GCreates);
        long baseB = ToStatLong(Stats[1].BCreates);
        long steps = BattleLevelGrowth.GrowthSteps(level);
        long rBonus = BattleLevelGrowth.AddGrowth(baseR, config.RgbGrowthRate, steps) - baseR;
        long gBonus = BattleLevelGrowth.AddGrowth(baseG, config.RgbGrowthRate, steps) - baseG;
        long bBonus = BattleLevelGrowth.AddGrowth(baseB, config.RgbGrowthRate, steps) - baseB;
        if (rBonus < 0)
            rBonus = 0;
        if (gBonus < 0)
            gBonus = 0;
        if (bBonus < 0)
            bBonus = 0;
        Stats[2].RCreates = (ulong)rBonus;
        Stats[2].GCreates = (ulong)gBonus;
        Stats[2].BCreates = (ulong)bBonus;

        long need = config.ExpToNext((long)Level, LevelExpBase(), Size, EasyLevelExp());
        if (need < 1)
            need = 1;
        ExpMax = (ulong)need;
        if (levelCapped && Exp >= ExpMax)
            Exp = ExpMax - 1;
        CalcTotalStats();
    }

    // アカデミースキルの味方全体ボーナス。Stats[3] に載せ、装備枠 Stats[4] とは分ける。
    public void ApplyAcademyBonus(long hp, long atk, long def)
    {
        if (Stats == null || Stats.Length < 4)
            return;
        if (Stats[3] == null)
            Stats[3] = new StatisticsClass();
        if (hp < 0)
            hp = 0;
        if (atk < 0)
            atk = 0;
        if (def < 0)
            def = 0;
        Stats[3].HPMax = (ulong)hp;
        Stats[3].HPCur = (ulong)hp;
        Stats[3].ATK = (ulong)atk;
        Stats[3].DEF = (ulong)def;
        CalcTotalStats();
    }

    bool CalcTotalStats()
    {
        ulong fusionHp = FusionStatBonus(Stats[1].HPMax, Stats[2].HPMax);
        ulong fusionAtk = FusionStatBonus(Stats[1].ATK, Stats[2].ATK);
        ulong fusionDef = FusionStatBonus(Stats[1].DEF, Stats[2].DEF);
        Stats[0].HPMax = SumCapped(Stats[1].HPMax, Stats[2].HPMax, Stats[3].HPMax, Stats[4].HPMax, fusionHp);
        Stats[0].HPCur = SumCapped(Stats[1].HPCur, Stats[2].HPCur, Stats[3].HPCur, Stats[4].HPCur, fusionHp);
        Stats[0].ATK = StillBonus.AddAtkDefPercent(SumCapped(Stats[1].ATK, Stats[2].ATK, Stats[3].ATK, Stats[4].ATK, fusionAtk));
        Stats[0].DEF = StillBonus.AddAtkDefPercent(SumCapped(Stats[1].DEF, Stats[2].DEF, Stats[3].DEF, Stats[4].DEF, fusionDef));
        int totalSpd = Stats[1].SPD + Stats[2].SPD + Stats[3].SPD + Stats[4].SPD;
        totalSpd = (int)ClampSpd(totalSpd);
        Stats[0].SPD = (byte)totalSpd;
        Stats[0].LUC = ClampLuc(Stats[1].LUC + Stats[2].LUC + Stats[3].LUC + Stats[4].LUC);
        Stats[0].OBS = Stats[1].OBS + Stats[2].OBS + Stats[3].OBS + Stats[4].OBS;
        Stats[0].HealPower = Stats[1].HealPower + Stats[2].HealPower + Stats[3].HealPower + Stats[4].HealPower;
        Stats[0].RCreates = SumCapped(Stats[1].RCreates, Stats[2].RCreates, Stats[3].RCreates, Stats[4].RCreates, FusionStatBonus(Stats[1].RCreates, Stats[2].RCreates));
        Stats[0].GCreates = SumCapped(Stats[1].GCreates, Stats[2].GCreates, Stats[3].GCreates, Stats[4].GCreates, FusionStatBonus(Stats[1].GCreates, Stats[2].GCreates));
        Stats[0].BCreates = SumCapped(Stats[1].BCreates, Stats[2].BCreates, Stats[3].BCreates, Stats[4].BCreates, FusionStatBonus(Stats[1].BCreates, Stats[2].BCreates));
        Stats[0].PaintPixels = Stats[1].PaintPixels + Stats[2].PaintPixels + Stats[3].PaintPixels + Stats[4].PaintPixels;

        return true;
    }

    ulong FusionStatBonus(ulong baseStat, ulong levelStat)
    {
        long baseLong = ToStatLong(baseStat);
        long levelLong = ToStatLong(levelStat);
        long grown = baseLong > long.MaxValue - levelLong ? long.MaxValue : baseLong + levelLong;
        long count = FusionCount > (ulong)long.MaxValue ? long.MaxValue : (long)FusionCount;
        long bonus = FusionBonus.Bonus(grown, count);
        if (bonus < 0)
            bonus = 0;
        return (ulong)bonus;
    }

    public const int SpdMax = 100;
    public const ulong LucMin = 1;
    public const ulong LucMax = 10;

    public static long ClampSpd(long value)
    {
        if (value < 1)
            return 1;
        if (value > SpdMax)
            return SpdMax;
        return value;
    }

    public static ulong ClampLuc(ulong value)
    {
        if (value < LucMin)
            return LucMin;
        if (value > LucMax)
            return LucMax;
        return value;
    }

    static ulong SumCapped(ulong a, ulong b, ulong c, ulong d, ulong e)
    {
        ulong cap = (ulong)long.MaxValue;
        ulong sum = 0;
        ulong[] parts = { a, b, c, d, e };
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] >= cap - sum)
                return cap;
            sum += parts[i];
        }
        return sum;
    }

    static long ToStatLong(ulong value)
    {
        if (value > (ulong)long.MaxValue)
            return long.MaxValue;
        return (long)value;
    }

    //レベルアップ分はレベルステータス(Stats[2])へ足し、トータルを作り直す。
    //現在HPは最大HPの増加分だけ増える。
    public void AddBattleLevelGrowth(long hpDelta, long atkDelta, long defDelta, long spdDelta)
    {
        if (hpDelta < 0)
            hpDelta = 0;
        if (atkDelta < 0)
            atkDelta = 0;
        if (defDelta < 0)
            defDelta = 0;
        if (spdDelta < 0)
            spdDelta = 0;

        Stats[2].HPMax += (ulong)hpDelta;
        Stats[2].HPCur += (ulong)hpDelta;
        Stats[2].ATK += (ulong)atkDelta;
        Stats[2].DEF += (ulong)defDelta;

        long spd = Stats[2].SPD + spdDelta;
        long spdOthers = Stats[1].SPD + Stats[3].SPD + Stats[4].SPD;
        if (spdOthers + spd > SpdMax)
            spd = SpdMax - spdOthers;
        if (spd < 0)
            spd = 0;
        Stats[2].SPD = (byte)spd;
        CalcTotalStats();
    }

    ExistColor FindSameColorCode(Color argColor)
    {
        if (ListExistsColors == null)
            return null;
        int r = ColorByte(argColor.r);
        int g = ColorByte(argColor.g);
        int b = ColorByte(argColor.b);
        for (int i = 0; i < ListExistsColors.Count; i++)
        {
            ExistColor entry = ListExistsColors[i];
            if (entry != null && ColorByte(entry.Color.r) == r && ColorByte(entry.Color.g) == g && ColorByte(entry.Color.b) == b)
                return entry;
        }
        return null;
    }

    public uint GetExistsColors(Color argColor)
    {

        ExistColor same = FindSameColorCode(argColor);
        if (same != null)
            return same.Num;
        return 0;

    }
    public bool IsExistsColors(Color argColor)
    {

        return FindSameColorCode(argColor) != null;
    }

    public uint GetCreatePixels(ushort r, ushort g, ushort b)
    {
        // 画像の一辺に、同じ色のピクセル数を足す。レベルが1上がるごと、合成が1回増えるごとに、さらに1増える。レベル1・合成0は基礎のまま。
        ulong amount = (ulong)Size + CountMatchingColors(r, g, b) + LevelSteps();
        amount = AddCapped(amount, FusionCount);
        if (amount > uint.MaxValue)
            return uint.MaxValue;
        return (uint)amount;
    }

    // キャラ生産の1秒で塗るピクセル数。色の種類数に、レベル10ごとと合成10回ごとに1を足す。
    public uint PixelsPerCycle()
    {
        ulong amount = AddCapped(PaintPixels, Level / 10);
        amount = AddCapped(amount, FusionCount / 10);
        if (amount > uint.MaxValue)
            return uint.MaxValue;
        return (uint)amount;
    }

    static ulong AddCapped(ulong a, ulong b)
    {
        if (a > ulong.MaxValue - b)
            return ulong.MaxValue;
        return a + b;
    }

    ulong LevelSteps()
    {
        if (Level <= 1)
            return 0;
        return Level - 1;
    }

    uint CountMatchingColors(ushort r, ushort g, ushort b)
    {
        if (ListExistsColors == null)
            return 0;
        uint count = 0;
        for (int i = 0; i < ListExistsColors.Count; i++)
        {
            ExistColor entry = ListExistsColors[i];
            if (entry == null)
                continue;
            if (ToColorChannel(entry.Color.r) != r || ToColorChannel(entry.Color.g) != g || ToColorChannel(entry.Color.b) != b)
                continue;
            count += entry.Num;
        }
        return count;
    }

    static ushort ToColorChannel(float value)
    {
        return (ushort)ColorByte(value);
    }

    // 不透明ピクセルの上下左右4連結。同じ大きさの島が複数あるときは、下の段から、同じ段なら左から見て先の島。
    void CountOpaqueIslands(Color[] imageColor, int width, int height, out uint islandCount, out uint largestIslandSize, out bool[] largestIsland)
    {
        islandCount = 0;
        largestIslandSize = 0;
        int area = width * height;
        if (area < 0)
            area = 0;
        largestIsland = new bool[area];
        if (imageColor == null || width < 1 || height < 1 || imageColor.Length < area)
            return;

        bool[] visited = new bool[area];
        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };
        List<int> best = new List<int>();
        List<int> current = new List<int>();
        List<int> sizes = new List<int>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int start = x + y * width;
                if (visited[start] || imageColor[start].a == 0.0f)
                    continue;

                current.Clear();
                Stack<int> stack = new Stack<int>();
                stack.Push(start);
                visited[start] = true;

                while (stack.Count > 0)
                {
                    int i = stack.Pop();
                    current.Add(i);
                    int cx = i % width;
                    int cy = i / width;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + dx[d];
                        int ny = cy + dy[d];
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                            continue;
                        int ni = nx + ny * width;
                        if (visited[ni] || imageColor[ni].a == 0.0f)
                            continue;
                        visited[ni] = true;
                        stack.Push(ni);
                    }
                }

                int size = current.Count;
                sizes.Add(size);
                if (size > best.Count)
                {
                    List<int> swap = best;
                    best = current;
                    current = swap;
                }
            }
        }

        for (int i = 0; i < best.Count; i++)
            largestIsland[best[i]] = true;
        largestIslandSize = (uint)best.Count;
        islandCount = CountLucIslands(sizes, largestIslandSize);
    }

    // メインの島は必ず1。ほかの島は、メインのピクセル数の2.5%以上あるときだけ1足す。
    static uint CountLucIslands(List<int> sizes, uint mainSize)
    {
        if (sizes == null || mainSize == 0)
            return 0;
        uint count = 0;
        for (int i = 0; i < sizes.Count; i++)
        {
            int size = sizes[i];
            if (size < 1)
                continue;
            if ((ulong)size * 40ul >= mainSize)
                count++;
        }
        return count;
    }

    static void AddColorCount(List<ExistColor> colors, Color pixel)
    {
        pixel.r = ColorUnit(ColorByte(pixel.r));
        pixel.g = ColorUnit(ColorByte(pixel.g));
        pixel.b = ColorUnit(ColorByte(pixel.b));
        int r = ColorByte(pixel.r);
        int g = ColorByte(pixel.g);
        int b = ColorByte(pixel.b);
        for (int i = 0; i < colors.Count; i++)
        {
            ExistColor entry = colors[i];
            if (entry != null && ColorByte(entry.Color.r) == r && ColorByte(entry.Color.g) == g && ColorByte(entry.Color.b) == b)
            {
                entry.Num++;
                return;
            }
        }
        colors.Add(new ExistColor(pixel, 1));
    }

}
