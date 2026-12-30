using UnityEngine;

// ストーリーの中身。章とページを足すときは、この配列へ足す。
// 章IDとページIDは、一度付けたら変えない。ページIDは章をまたいで重ならないようにする。
// ページの並びは配列の順。ページ番号は章の中で重ならないようにする。
// 解放は、対象ステージの到達階が必要階層以上なら開く。ステージか階層が 0 のときは最初から開く。
// 背景とバナーはスチル名。画像は 名前.png、連番は 名前1.png から。空なら色だけを使う。
// エディタでは Assets/Images/StoryStill と Assets/Images/story も見る。
public static class StoryCatalog
{
    public static readonly Color CommonBackground = new Color(0.10f, 0.12f, 0.16f, 1f);

    public static readonly StoryChapterDef[] All =
    {
        new StoryChapterDef(
            1,
            "トオルの話",
            "今はここに3.png",
            true,
            new Color(0.15f, 0.20f, 0.28f, 1f),
            0,
            0,
            new StoryPageDef[]
            {
                Page(101, 1, "いつもの駄弁り", "「もう描かないの？」\n\n「描かない…」", 0, 0),
                Motion(102, 2, "今はここに", new float[] { 0.92f, 0.40f, 0f }, 0.3f, 0, 0),
                Page(103, 3, "実習開始", "「スライム3体は受け取ったかな？\nいいね、じゃあ、\n早速RGBを生産するところから始めるよ」", 0, 0),
                Page(111, 4, "実習開始", "高校生の続きのような基礎科目が終わり、\n実習に突入する２学期が始まった。", 0, 0),
            }),
    };

    public static StoryChapterDef Find(int chapterId)
    {
        if (All == null)
            return null;
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i] != null && All[i].Id == chapterId)
                return All[i];
        }
        return null;
    }

    public static bool ContainsPage(int pageId)
    {
        return FindPage(pageId) != null;
    }

    public static StoryPageDef FindPage(int pageId)
    {
        if (All == null || pageId <= 0)
            return null;
        for (int c = 0; c < All.Length; c++)
        {
            StoryChapterDef chapter = All[c];
            if (chapter == null || chapter.Pages == null)
                continue;
            for (int i = 0; i < chapter.Pages.Length; i++)
            {
                StoryPageDef page = chapter.Pages[i];
                if (page != null && page.Id == pageId)
                    return page;
            }
        }
        return null;
    }

    public static string UnlockLabel(int stage, int floor)
    {
        if (stage <= 0 || floor <= 0)
            return "";
        return ControllerBattleStageClass.GetStageName(stage) + " 第" + floor.ToString() + "階クリアで解放";
    }

    public static int IndexOfNumber(StoryChapterDef chapter, int number)
    {
        if (chapter == null || chapter.Pages == null || number <= 0)
            return -1;
        for (int i = 0; i < chapter.Pages.Length; i++)
        {
            StoryPageDef page = chapter.Pages[i];
            if (page != null && page.Number == number)
                return i;
        }
        return -1;
    }

    static StoryPageDef Page(int id, int number, string fileName, string text, int stage, int floor)
    {
        return new StoryPageDef(id, number, fileName, text, false, stage, floor);
    }

    static StoryPageDef Still(int id, int number, string fileName, int stage, int floor)
    {
        return new StoryPageDef(id, number, fileName, "", true, stage, floor);
    }

    static StoryPageDef Motion(int id, int number, string stillName, float[] dims, float seconds, int stage, int floor)
    {
        return new StoryPageDef(id, number, stillName, "", true, stage, floor, stillName, dims, seconds);
    }
}

public sealed class StoryChapterDef
{
    public readonly int Id;
    public readonly string Title;
    public readonly string BannerFile;
    public readonly bool HasBackground;
    public readonly Color Background;
    public readonly int UnlockStage;
    public readonly int UnlockFloor;
    public readonly StoryPageDef[] Pages;

    public StoryChapterDef(int id, string title, string bannerFile, bool hasBackground, Color background, int unlockStage, int unlockFloor, StoryPageDef[] pages)
    {
        Id = id;
        Title = string.IsNullOrEmpty(title) ? "章" : title;
        BannerFile = bannerFile ?? "";
        HasBackground = hasBackground;
        Background = background;
        UnlockStage = unlockStage;
        UnlockFloor = unlockFloor;
        Pages = pages ?? new StoryPageDef[0];
    }

    public Color BackgroundColor
    {
        get { return HasBackground ? Background : StoryCatalog.CommonBackground; }
    }
}

public sealed class StoryPageDef
{
    public readonly int Id;
    public readonly int Number;
    public readonly string BackgroundFile;
    public readonly string Text;
    public readonly bool Still;
    public readonly int UnlockStage;
    public readonly int UnlockFloor;
    public readonly string MotionStillName;
    public readonly float[] MotionDims;
    public readonly float MotionSeconds;

    public StoryPageDef(int id, int number, string backgroundFile, string text, bool still, int unlockStage, int unlockFloor)
        : this(id, number, backgroundFile, text, still, unlockStage, unlockFloor, "", null, 0f)
    {
    }

    public StoryPageDef(int id, int number, string backgroundFile, string text, bool still, int unlockStage, int unlockFloor, string motionStillName, float[] motionDims, float motionSeconds)
    {
        Id = id;
        Number = number;
        BackgroundFile = backgroundFile ?? "";
        Text = text ?? "";
        Still = still;
        UnlockStage = unlockStage;
        UnlockFloor = unlockFloor;
        MotionStillName = motionStillName ?? "";
        MotionDims = motionDims ?? new float[0];
        MotionSeconds = motionSeconds > 0f ? motionSeconds : 0.3f;
    }

    public string[] MotionFiles
    {
        get { return StillImages.FrameFiles(StillKind.Story, MotionStillName); }
    }

    public bool HasMotion
    {
        get { return MotionFiles != null && MotionFiles.Length > 1; }
    }
}
