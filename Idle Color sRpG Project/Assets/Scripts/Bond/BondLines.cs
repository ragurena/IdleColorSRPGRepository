// 依頼の言い方。人とクエストの種類ごとに、ここの1行を書き換える。
// 使える名前は chara（キャラ名）、number（数）、color（(255,0,0) の形）、channel（R / G / B）、minute（分）。
// 使わない名前は、引数に残したままでよい。
// キャラ依頼は、作者・チュートリアル・森の3つとも「キャラ」の行を使う。
public static class BondLines
{
    public delegate string Say(string chara, string number, string color, string channel, string minute);

    struct Row
    {
        public string Talk;
        public int Kind;
        public Say Line;
    }

    static readonly Row[] Rows;

    static BondLines()
    {
        Row[] rows = new Row[15];
        int n = 0;
        Person(rows, ref n, "hinata",
            (chara, number, color, channel, minute) => chara + "を" + number + "体欲しいんだ、いける？",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個欲しいんだ、いける？",
            (chara, number, color, channel, minute) => channel + "を" + number + "欲しいんだ、いける？");
        Person(rows, ref n, "asagi",
            (chara, number, color, channel, minute) => chara + "を" + number + "体欲しい",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個欲しい",
            (chara, number, color, channel, minute) => channel + "を" + number + "欲しい");
        Person(rows, ref n, "chigusa",
            (chara, number, color, channel, minute) => chara + "を" + number + "体欲しいな、お願いできる？",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個欲しいな、お願いできる？",
            (chara, number, color, channel, minute) => channel + "を" + number + "欲しいな、お願いできる？");
        Person(rows, ref n, "moa",
            (chara, number, color, channel, minute) => chara + "を" + number + "匹お願いします！",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個お願いします！",
            (chara, number, color, channel, minute) => channel + "を" + number + "お願いします！");
        Person(rows, ref n, "souga",
            (chara, number, color, channel, minute) => chara + "を" + number + "体お願い。",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個、お願い。",
            (chara, number, color, channel, minute) => channel + "を" + number + "、お願い。");
        Rows = rows;
    }

    public static string Offer(string talkId, int kind, string chara, string number, string color, string channel, string minute)
    {
        if (Rows == null || string.IsNullOrEmpty(talkId))
            return "";
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Line == null || Rows[i].Talk != talkId || Rows[i].Kind != kind)
                continue;
            string line = Rows[i].Line(chara ?? "", number ?? "", color ?? "", channel ?? "", minute ?? "");
            if (string.IsNullOrEmpty(line))
                return "";
            return line;
        }
        return "";
    }

    static void Person(Row[] rows, ref int n, string talk, Say character, Say pixel, Say rgb)
    {
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindCharacter, Line = character };
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindPixel, Line = pixel };
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindRgb, Line = rgb };
    }
}

// 納品したあとの感謝。人と難易度ごとに、ここの1行を書き換える。
// 難易度は 1 がいちばん易しく、4 がいちばん難しい。好感度の段階と同じ。
// 使える名前は chara（キャラ名）、number（数）、color（(255,0,0) の形）、channel（R / G / B）、minute（分）、affection（上がった好感度）。
// 好感度 +N は文には足さない。カードの好感度ゲージの下に出る。
// 使わない名前は、引数に残したままでよい。
public static class BondThanks
{
    public delegate string Say(string chara, string number, string color, string channel, string minute, string affection);

    struct Row
    {
        public string Talk;
        public int Difficulty;
        public Say Line;
    }

    static readonly Row[] Rows;

    static BondThanks()
    {
        Row[] rows = new Row[20];
        int n = 0;
        Person(rows, ref n, "hinata",
            (chara, number, color, channel, minute, affection) => "どうも",
            (chara, number, color, channel, minute, affection) => "サンキュー",
            (chara, number, color, channel, minute, affection) => "助かる",
            (chara, number, color, channel, minute, affection) => "めちゃくちゃ助かる");
        Person(rows, ref n, "asagi",
            (chara, number, color, channel, minute, affection) => "ありがとう",
            (chara, number, color, channel, minute, affection) => "助かった",
            (chara, number, color, channel, minute, affection) => "感謝",
            (chara, number, color, channel, minute, affection) => "神");
        Person(rows, ref n, "chigusa",
            (chara, number, color, channel, minute, affection) => "ありがとう",
            (chara, number, color, channel, minute, affection) => "本当にありがとう",
            (chara, number, color, channel, minute, affection) => "本当にありがとう、お願いしてよかった",
            (chara, number, color, channel, minute, affection) => "難しいお願いだったのに、本当にありがとうね");
        Person(rows, ref n, "moa",
            (chara, number, color, channel, minute, affection) => "ありがとうございます！",
            (chara, number, color, channel, minute, affection) => "本当にありがとうございます！",
            (chara, number, color, channel, minute, affection) => "すごく助かります、ありがとうございます！",
            (chara, number, color, channel, minute, affection) => "すごく嬉しい！ありがとうございます！");
        Person(rows, ref n, "souga",
            (chara, number, color, channel, minute, affection) => "ありがとう。",
            (chara, number, color, channel, minute, affection) => "助かった、ありがとう。",
            (chara, number, color, channel, minute, affection) => "感謝する。",
            (chara, number, color, channel, minute, affection) => "難しかったと思う、本当にありがとう。");
        Rows = rows;
    }

    public static string Line(string talkId, int difficulty, string chara, string number, string color, string channel, string minute, string affection)
    {
        if (Rows == null || string.IsNullOrEmpty(talkId))
            return "";
        if (difficulty < 1)
            difficulty = 1;
        if (difficulty > 4)
            difficulty = 4;
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Line == null || Rows[i].Talk != talkId || Rows[i].Difficulty != difficulty)
                continue;
            string line = Rows[i].Line(chara ?? "", number ?? "", color ?? "", channel ?? "", minute ?? "", affection ?? "");
            if (string.IsNullOrEmpty(line))
                return "";
            return line;
        }
        return "";
    }

    static void Person(Row[] rows, ref int n, string talk, Say easy, Say second, Say third, Say hard)
    {
        rows[n++] = new Row { Talk = talk, Difficulty = 1, Line = easy };
        rows[n++] = new Row { Talk = talk, Difficulty = 2, Line = second };
        rows[n++] = new Row { Talk = talk, Difficulty = 3, Line = third };
        rows[n++] = new Row { Talk = talk, Difficulty = 4, Line = hard };
    }
}

// 依頼を断ったあとの一言。人ごとに、ここの1行を書き換える。
// 使える名前は chara（キャラ名）、number（数）、color（(255,0,0) の形）、channel（R / G / B）、minute（分）。
// 使わない名前は、引数に残したままでよい。
public static class BondDecline
{
    public delegate string Say(string chara, string number, string color, string channel, string minute);

    struct Row
    {
        public string Talk;
        public Say Line;
    }

    static readonly Row[] Rows;

    static BondDecline()
    {
        Rows = new Row[]
        {
            new Row { Talk = "hinata", Line = (chara, number, color, channel, minute) => "また今度、よろしくな" },
            new Row { Talk = "asagi", Line = (chara, number, color, channel, minute) => "ざんねん…" },
            new Row { Talk = "chigusa", Line = (chara, number, color, channel, minute) => "忙しかったかな、ごめんね" },
            new Row { Talk = "moa", Line = (chara, number, color, channel, minute) => "無理言ってごめんなさい…" },
            new Row { Talk = "souga", Line = (chara, number, color, channel, minute) => "次はよろしく。" },
        };
    }

    public static string Line(string talkId, string chara, string number, string color, string channel, string minute)
    {
        if (Rows == null || string.IsNullOrEmpty(talkId))
            return "";
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Line == null || Rows[i].Talk != talkId)
                continue;
            string line = Rows[i].Line(chara ?? "", number ?? "", color ?? "", channel ?? "", minute ?? "");
            if (string.IsNullOrEmpty(line))
                return "";
            return line;
        }
        return "";
    }
}

// 依頼したクエストが失敗したときのごめんね。キャラごとに、ここの1行を書き換える。
// 使える名前は chara（キャラ名）、number（数）、color（(255, 0, 0) の形）、channel（R / G / B）、minute（分）。
// 使わない名前は、引数に残したままでよい。
public static class BondFail
{
    public delegate string Say(string chara, string number, string color, string channel, string minute);

    struct Row
    {
        public string Talk;
        public Say Line;
    }

    static readonly Row[] Rows;

    static BondFail()
    {
        Rows = new Row[]
        {
            new Row { Talk = "hinata", Line = (chara, number, color, channel, minute) => "ごめん、間に合わなかった" },
            new Row { Talk = "asagi", Line = (chara, number, color, channel, minute) => "間に合わなかった…" },
            new Row { Talk = "chigusa", Line = (chara, number, color, channel, minute) => "ごめんね、できなかった" },
            new Row { Talk = "moa", Line = (chara, number, color, channel, minute) => "ごめんなさい…" },
            new Row { Talk = "souga", Line = (chara, number, color, channel, minute) => "すまない、失敗した。" },
        };
    }

    public static string Line(string talkId, string chara, string number, string color, string channel, string minute)
    {
        if (Rows == null || string.IsNullOrEmpty(talkId))
            return "";
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Line == null || Rows[i].Talk != talkId)
                continue;
            string line = Rows[i].Line(chara ?? "", number ?? "", color ?? "", channel ?? "", minute ?? "");
            if (string.IsNullOrEmpty(line))
                return "";
            return line;
        }
        return "";
    }
}

// お願いが完了したときの一言。人とクエストの種類ごとに、ここの1行を書き換える。
// 使える名前は chara（キャラ名）、number（数）、color（(255,0,0) の形）、channel（R / G / B）、minute（分）。
// 使わない名前は、引数に残したままでよい。
public static class BondComplete
{
    public delegate string Say(string chara, string number, string color, string channel, string minute);

    struct Row
    {
        public string Talk;
        public int Kind;
        public Say Line;
    }

    static readonly Row[] Rows;

    static BondComplete()
    {
        Row[] rows = new Row[15];
        int n = 0;
        Person(rows, ref n, "hinata",
            (chara, number, color, channel, minute) => chara + "" + number + "体、送ったぜ",
            (chara, number, color, channel, minute) => color + "のピクセル" + number + "個、送ったぜ",
            (chara, number, color, channel, minute) => channel + "" + number + "、送ったぜ");
        Person(rows, ref n, "asagi",
            (chara, number, color, channel, minute) => chara + "、" + number + "体",
            (chara, number, color, channel, minute) => color + "のピクセル、" + number + "個",
            (chara, number, color, channel, minute) => channel + "、" + number);
        Person(rows, ref n, "chigusa",
            (chara, number, color, channel, minute) => chara + "を" + number + "体、送ったよ",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個、送ったよ",
            (chara, number, color, channel, minute) => channel + "を" + number + "、送ったよ");
        Person(rows, ref n, "moa",
            (chara, number, color, channel, minute) => chara + "を" + number + "匹、送りました！",
            (chara, number, color, channel, minute) => color + "のピクセルを" + number + "個、送りました！",
            (chara, number, color, channel, minute) => channel + "を" + number + "、送りました！");
        Person(rows, ref n, "souga",
            (chara, number, color, channel, minute) => "依頼通り、" + chara + "を" + number + "体、送った。",
            (chara, number, color, channel, minute) => "依頼通り、" + color + "のピクセルを" + number + "個、送った。",
            (chara, number, color, channel, minute) => "依頼通り、" + channel + "を" + number + "、送った。");
        Rows = rows;
    }

    public static string Line(string talkId, int kind, string chara, string number, string color, string channel, string minute)
    {
        if (Rows == null || string.IsNullOrEmpty(talkId))
            return "";
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Line == null || Rows[i].Talk != talkId || Rows[i].Kind != kind)
                continue;
            string line = Rows[i].Line(chara ?? "", number ?? "", color ?? "", channel ?? "", minute ?? "");
            if (string.IsNullOrEmpty(line))
                return "";
            return line;
        }
        return "";
    }

    static void Person(Row[] rows, ref int n, string talk, Say character, Say pixel, Say rgb)
    {
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindCharacter, Line = character };
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindPixel, Line = pixel };
        rows[n++] = new Row { Talk = talk, Kind = BondBalance.KindRgb, Line = rgb };
    }
}
