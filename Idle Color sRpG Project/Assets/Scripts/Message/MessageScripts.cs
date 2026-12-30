// 各トークの中身。一覧の id と Talk の id を揃える。
// 発言番号と差し出し番号は、そのトークの中で重ならないようにする。一度付けた番号は変えない。
// まとまりは上から順。前のまとまりが届いてから、条件がそろったときに末尾へ足す。
// メッセージ画面を開いているあいだは足さない。途中で待ちがあるまとまりだけ、見ているトークへ足す。
// 差し出しは前を待たない。条件がそろったら、トークの末尾にアナウンスで「はい」を待つ。
// プレゼントは Present で作る。案内文、中身、受け取り後のアナウンスを渡す。そのあとの発言は続けて書ける。
// ピクセルの色は 0, 32, 64, 96, 128, 160, 192, 224, 255。
// スタンプ画像は Assets/StreamingAssets/message/stamp/ 。楽しみスタンプ.png、それなのスタンプ.png、お願いスタンプ.png、感謝スタンプ.png、美味しいスタンプ.png は仮画像。神スタンプ.png、丸のスタンプ.png、了解のスタンプ.png、ワクワクのスタンプ.png は未配置。
public static class MessageScripts
{
    // 美味しいスタンプ（いつメンの発言8）を見て画面を閉じたとき、スライムの森1階かチュートリアル230階をすでにクリアしていれば届く。まだなら、そのあとクリアしたときに届く。
    public const string AfterTastyGate = "itsumen_after_tasty";
    public const int TastyStampLine = 8;
    // 攻略の話。24は自分の「俺も」で、入力して送信したように出す。25はアサギの了解スタンプ。
    public const int GuideMineLine = 24;
    public const int GuideAckLine = 25;
    // あいさつへの返事。トークを開いたとき、入力して送信したように出す。
    public const int ChigusaHelloLine = 3;
    public const int MoaHelloLine = 2;
    public const int SougaHelloLine = 2;
    // クエスト発注の話。ヒナタとアサギの両方から依頼が届いたあと。43と46は自分から送る。
    public const int OrderTipMine1 = 43;
    public const int OrderTipAsagi1 = 44;
    public const int OrderTipHinata1 = 45;
    public const int OrderTipMine2 = 46;
    public const int OrderTipAsagi2 = 47;
    public const int OrderTipHinata2 = 48;

    public static readonly MessageTalk[] All =
    {
        Talk("office", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Always() },
                Line.Say(1, "office", "ピクセルアカデミー ピクア！のダウンロードありがとうございます。")),
            Chapter(new MessageCond[] { Cond.Stage(1, 100) },
                Line.Say(2, "office", "チュートリアルクリアおめでとうございます\n引き続きピクア！をお楽しみください。")),
            Present(10, new MessageCond[] { Cond.Stage(1, 100) },
                "ダウンロード記念プレゼントを受け取りますか？",
                new MessageGift[]
                {
                    Gift.Rgb(10000, 10000, 10000),
                    Gift.Reward(QuestRewardKind.GrantPalette, 100, 0),
                },
                "プレゼントを受け取りました",
                Line.Say(11, "office", "ご感想やご意見、お問い合わせは開発者Xアカウントまたはメールにお寄せいただけますと幸いです。"),
                Line.Link(12, "office", "https://x.com/Rag_gamediv"),
                Line.Link(13, "office", "pixapikua@gmail.com"))),

        Talk("academy", new MessageQuest[0],
            Notice(new MessageCond[] { Cond.ProtagonistSpecialty(CharacterAttribute.Fire) },
                Line.Say(1, "academy", "火属性のキャラを5体読み込んだか、モアを作者とするキャラが500回以上生成されました。"),
                Line.Say(2, "academy", "条件を達成したので、トオルの得意属性に火が加わりました。")),
            Notice(new MessageCond[] { Cond.ProtagonistSpecialty(CharacterAttribute.Grass) },
                Line.Say(3, "academy", "草属性のキャラを5体読み込んだか、チグサを作者とするキャラが500回以上生成されました。"),
                Line.Say(4, "academy", "条件を達成したので、トオルの得意属性に草が加わりました。")),
            Notice(new MessageCond[] { Cond.ProtagonistSpecialty(CharacterAttribute.Water) },
                Line.Say(5, "academy", "水属性のキャラを5体読み込んだか、ソウガを作者とするキャラが500回以上生成されました。"),
                Line.Say(6, "academy", "条件を達成したので、トオルの得意属性に水が加わりました。")),
            Notice(new MessageCond[] { Cond.ProtagonistSpecialty(CharacterAttribute.Light) },
                Line.Say(7, "academy", "光属性のキャラを5体読み込みました。"),
                Line.Say(8, "academy", "条件を達成したので、トオルの得意属性に光が加わりました。")),
            Notice(new MessageCond[] { Cond.ProtagonistSpecialty(CharacterAttribute.Dark) },
                Line.Say(9, "academy", "闇属性のキャラを5体読み込みました。"),
                Line.Say(10, "academy", "条件を達成したので、トオルの得意属性に闇が加わりました。"))),

        Talk("itsumen", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Always() },
                Line.System(1, "以前のメッセージは復元できませんでした"),
                Line.Say(2, "hinata", "やっと実習！"),
                Line.Stamp(3, "asagi", "楽しみスタンプ.png")),
            Chapter(new MessageCond[] { Cond.Stage(1, 80) },
                Line.Say(4, "hinata", "なんか、一回撤退してから出撃し直すと、キャラの体力回復するな"),
                Line.Stamp(5, "asagi", "それなのスタンプ.png")),
            Chapter(new MessageCond[] { Cond.MainCleared(46) },
                Line.Say(6, "hinata", "敵から時々ドロップしてるやつ、経験値のアイテムなのな"),
                Line.Say(7, "asagi", "アイテム一覧から使える"),
                Line.Stamp(8, "asagi", "美味しいスタンプ.png")),
            Chapter(new MessageCond[] { Cond.Gate(AfterTastyGate) },
                Line.Say(9, "hinata", "敵、急に強くなったな"),
                Line.Stamp(10, "asagi", "それなのスタンプ.png"),
                Line.Say(11, "hinata", "回復機能、気になるな"),
                Line.Say(12, "asagi", "味方倒されても復活できるらしい")),
            // 合成機能が開放されたとき（メイン40を受け取ったとき）。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.MainClaimed(40) },
                Line.Say(13, "hinata", "キャラレベル上がるの遅いな"),
                Line.Say(14, "asagi", "合成するといいよ"),
                Line.Say(15, "asagi", "キャラたくさん生産して合成すると強くなる"),
                Line.Say(16, "hinata", "なるほど、めちゃピクセル使うな"),
                Line.Stamp(17, "asagi", "それなのスタンプ.png")),
            // キャラ読み込みが開放されたとき（メイン42を受け取ったとき）。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.MainClaimed(42) },
                Line.Say(26, "hinata", "やっと自分のキャラ読み込める！"),
                Line.Stamp(27, "asagi", "ワクワクのスタンプ.png")),
            // チュートリアル100階クリアでスライムの森が開いたとき。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.Stage(1, 100) },
                Line.Say(28, "hinata", "新ステージ解放！経験値うま、敵つよ"),
                Line.Say(29, "asagi", "仲間になるキャラは1.0倍率"),
                Line.Say(30, "hinata", "スライム倒れたらここで補充だな"),
                Line.Say(31, "asagi", "赤スライムは1〜10 青スライムは11〜20 緑スライムは21〜30がおすすめ")),
            // キャラを累計400体、または R・G・B のどれかを累計50万生産したとき。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.ProductionPace() },
                Line.Say(32, "hinata", "生産量上げたいな"),
                Line.Say(33, "asagi", "キャラのレベル上げると生産量も上がるって"),
                Line.Say(34, "hinata", "キャラのレベル上げ大事だな"),
                Line.Say(35, "asagi", "10レベ単位で上げるのがオススメ")),
            // ステージに出るキャラを15種仲間にしたとき。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.StageCompanions(15) },
                Line.Say(36, "hinata", "生産キャラの余裕出てきたな！マジ楽しい"),
                Line.Stamp(37, "asagi", "それなのスタンプ.png"),
                Line.Say(38, "hinata", "生産担当とバトル担当で分けると、配置し直ししなくて楽だけど、生産担当のレベル上がんねーな"),
                Line.Say(39, "asagi", "時々生産担当バトルに出せばいい"),
                Line.Say(40, "asagi", "その間はRGB生産の自動割当するのが楽"),
                Line.Say(41, "hinata", "なるほど！"),
                Line.Say(42, "hinata", "バトル担当に戻すときも、自動割当使って確認すれば、戻し忘れなく生産体制整えられるな！")),
            // 縁結びのお守りを初めて所持したとき。使ったあとも届く。前のまとまりを待たない。
            Notice(new MessageCond[] { Cond.ItemHeld(ItemIds.EnmusubiOmamori) },
                Line.Say(18, "hinata", "縁結びのお守りってアイテム見た？メチャいい"),
                Line.Say(19, "asagi", "チュートリアル220階くらいから出る白猫に使うのがおすすめ"),
                Line.Stamp(20, "asagi", "神スタンプ.png")),
            // R・G・Bスライムが全員レベル15、チュートリアル250階、スライムの森60階のいずれか。前のまとまりを待たない。
            // 途中で「俺も」と了解スタンプを遅らせるので、トークを開いていても届ける。
            NoticeWhileOpen(new MessageCond[] { Cond.GuideReady() },
                Line.Say(21, "hinata", "割とキツくなってきたな、情報屋ちゃんから攻略法出てる？"),
                Line.Stamp(22, "asagi", "丸のスタンプ.png"),
                Line.Say(23, "hinata", "もうちょい困ったら個別に頼むわ"),
                Line.Mine(GuideMineLine, "俺も"),
                Line.Stamp(GuideAckLine, "asagi", "了解のスタンプ.png")),
            // ヒナタとアサギの両方からメッセージクエストが1回以上届いたとき。前のまとまりを待たない。
            // 自分からの送信モーションがあるので、トークを開いていても届ける。
            NoticeWhileOpen(new MessageCond[] { Cond.BondOrderTipReady() },
                Line.Mine(OrderTipMine1, "メッセージクエスト送信どうやってるの？"),
                Line.Say(OrderTipAsagi1, "asagi", "2人目のステージをクリアしたらできるようになる"),
                Line.Say(OrderTipHinata1, "hinata", "俺等は、情報屋ちゃんとミカンのやつのステージをクリアしたからな"),
                Line.Mine(OrderTipMine2, "早くない？"),
                Line.Say(OrderTipAsagi2, "asagi", "妹との協力"),
                Line.Say(OrderTipHinata2, "hinata", "情報屋ちゃん、マジ有能"))),

        Talk("chigusa", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Stage(1, 110) },
                Line.Say(1, "chigusa", "次の実習、よろしくね")),
            // あいさつを見てトークを開いたとき、自分から「よろしく」を打って送る。
            Chapter(new MessageCond[] { Cond.Stage(1, 110) },
                Line.Mine(ChigusaHelloLine, "よろしく")),
            // 「次の実習、よろしくね」のあと、キャラ読み込みが開放されたとき（メイン42を受け取ったとき）。
            Chapter(new MessageCond[] { Cond.MainClaimed(42) },
                Line.Say(2, "chigusa", "こっちは草キャラを使うから、炎キャラを育てておくといいかもね"))),

        // チグサとバトル１の100階をクリアしたとき。
        Talk("moa", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Stage(3, 100) },
                Line.Say(1, "moa", "よろしくね！")),
            Chapter(new MessageCond[] { Cond.Stage(3, 100) },
                Line.Mine(MoaHelloLine, "よろしく"))),

        Talk("souga", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Stage(3, 100) },
                Line.Say(1, "souga", "ソウガです、よろしく。")),
            Chapter(new MessageCond[] { Cond.Stage(3, 100) },
                Line.Mine(SougaHelloLine, "よろしく"))),

        // 個別トーク。交流の依頼は、ここの発言番号には入れない。
        // 復元アナウンスは最初期からある。いつメンと同じ。
        Talk("hinata", new MessageQuest[0],
            Chapter(new MessageCond[] { Cond.Always() },
                Line.System(1, "以前のメッセージは復元できませんでした"))),

        Talk("asagi", new MessageQuest[]
        {
            Quest("asagi_black", 16, 17, "黒ピクセルを2500個渡す", new MessageCond[] { Cond.Always() }, false,
                "どうぞ",
                new MessageCost[] { Cost.Pixel(0, 0, 0, 2500) },
                new MessageGift[0]),
            // プレートは出さない。条件がそろったら送信欄に文を出す。
            Quest("asagi_guide", 0, 31, "攻略法教えて", new MessageCond[] { Cond.GuideReady() }, false,
                "攻略法教えて",
                new MessageCost[0],
                new MessageGift[0]),
        },
            // 復元アナウンスは最初期からある。いつメンと同じ。
            Chapter(new MessageCond[] { Cond.Always() },
                Line.System(10, "以前のメッセージは復元できませんでした")),
            // 作者機能を受け取ったとき（メイン32）。
            Chapter(new MessageCond[] { Cond.MainClaimed(32) },
                Line.Say(11, "asagi", "課題ちょいムズ"),
                Line.Say(12, "asagi", "作者が生産担当するとレベルが上がるの知ってる？"),
                Line.Say(13, "asagi", "試しに黒ピクセル生産してみてよ"),
                Line.Say(14, "asagi", "そして2500ピクセルください"),
                Line.Stamp(15, "asagi", "お願いスタンプ.png"),
                Line.Quest(16, "asagi_black")),
            Chapter(new MessageCond[] { Cond.QuestSent("asagi_black") },
                Line.Stamp(18, "asagi", "感謝スタンプ.png"))),

        // 100000以上の番号は、ストーリー報酬のログが使う。属性のお知らせはアカデミーからのお知らせへ移した。
        Talk("present", new MessageQuest[0]),
    };

    public static MessageTalk Find(string id)
    {
        if (string.IsNullOrEmpty(id) || All == null)
            return null;
        for (int i = 0; i < All.Length; i++)
        {
            if (All[i] != null && All[i].Id == id)
                return All[i];
        }
        return null;
    }

    static MessageTalk Talk(string id, MessageQuest[] quests, params MessageBlock[] blocks)
    {
        return new MessageTalk(id, quests, blocks);
    }

    static MessageBlock Chapter(MessageCond[] when, params MessageLine[] lines)
    {
        return new MessageChapterBlock(new MessageChapter(when, lines));
    }

    static MessageBlock Notice(MessageCond[] when, params MessageLine[] lines)
    {
        return new MessageChapterBlock(new MessageChapter(when, lines, true));
    }

    static MessageBlock NoticeWhileOpen(MessageCond[] when, params MessageLine[] lines)
    {
        return new MessageChapterBlock(new MessageChapter(when, lines, true, true));
    }

    // 案内文、中身、受け取り後のアナウンス。受け取ったあとも案内は残り、「はい」は押せなくなる。
    // そのあとに書く発言は、受け取り後のアナウンスの次に届く。
    static MessageBlock Present(int id, MessageCond[] when, string announce, MessageGift[] gifts, string received, params MessageLine[] after)
    {
        return new MessageOfferBlock(new MessageOffer(id, when, announce, gifts, after, received));
    }

    static MessageQuest Quest(string id, int plateId, int sendId, string title, MessageCond[] when, bool fromNow, string sendText, MessageCost[] costs, MessageGift[] reward)
    {
        return new MessageQuest(id, plateId, sendId, title, when, fromNow, sendText, costs, reward);
    }
}

public static class Cond
{
    public static MessageCond Always()
    {
        return new MessageCond(MessageCondKind.Always, 0, 0, 0, "", 0);
    }

    public static MessageCond MainCleared(int questId)
    {
        return new MessageCond(MessageCondKind.MainCleared, questId, 0, 1, "", 0);
    }

    public static MessageCond MainClaimed(int questId)
    {
        return new MessageCond(MessageCondKind.MainClaimed, questId, 0, 1, "", 0);
    }

    public static MessageCond Stage(int stage, int floor)
    {
        return new MessageCond(MessageCondKind.StageFloor, stage, 0, floor, "", 0);
    }

    public static MessageCond QuestSent(string questId)
    {
        return new MessageCond(MessageCondKind.QuestSent, 0, 0, 1, questId, 0);
    }

    public static MessageCond OfferAccepted(int offerId)
    {
        return new MessageCond(MessageCondKind.OfferAccepted, offerId, 0, 1, "", 0);
    }

    public static MessageCond Affection(string faceId, int amount)
    {
        return new MessageCond(MessageCondKind.AffectionAtLeast, 0, 0, amount, faceId, 0);
    }

    public static MessageCond AuthoredLevel(string faceId, int level)
    {
        return new MessageCond(MessageCondKind.AuthoredLevelAtLeast, 0, 0, level, faceId, 0);
    }

    public static MessageCond CharacterLevel(string faceId, uint characterId, int level)
    {
        return new MessageCond(MessageCondKind.CharacterLevelAtLeast, 0, 0, level, faceId, characterId);
    }

    public static MessageCond Companions(string faceId, int count)
    {
        return new MessageCond(MessageCondKind.CompanionsAtLeast, 0, 0, count, faceId, 0);
    }

    public static MessageCond ProtagonistSpecialty(CharacterAttribute attribute)
    {
        return new MessageCond(MessageCondKind.ProtagonistSpecialty, (int)attribute, 0, 1, "", 0);
    }

    public static MessageCond Gate(string gateId)
    {
        return new MessageCond(MessageCondKind.Gate, 0, 0, 1, gateId, 0);
    }

    public static MessageCond ItemHeld(int itemId)
    {
        return new MessageCond(MessageCondKind.ItemHeld, itemId, 0, 1, "", 0);
    }

    public static MessageCond GuideReady()
    {
        return new MessageCond(MessageCondKind.GuideReady, 0, 0, 1, "", 0);
    }

    public static MessageCond BondOrderTipReady()
    {
        return new MessageCond(MessageCondKind.BondOrderTipReady, 0, 0, 1, "", 0);
    }

    public static MessageCond ProductionPace()
    {
        return new MessageCond(MessageCondKind.ProductionPace, 0, 0, 1, "", 0);
    }

    public static MessageCond StageCompanions(int count)
    {
        return new MessageCond(MessageCondKind.StageCompanions, 0, 0, count, "", 0);
    }
}

public static class Line
{
    public static MessageLine Say(int id, string speakerId, string text)
    {
        return new MessageLine(id, speakerId, false, MessageLineKind.Text, text, "");
    }

    public static MessageLine Mine(int id, string text)
    {
        return new MessageLine(id, "", true, MessageLineKind.Text, text, "");
    }

    public static MessageLine Stamp(int id, string speakerId, string fileName)
    {
        return new MessageLine(id, speakerId, false, MessageLineKind.Stamp, fileName, "");
    }

    public static MessageLine System(int id, string text)
    {
        return new MessageLine(id, "", false, MessageLineKind.System, text, "");
    }

    public static MessageLine Link(int id, string speakerId, string url)
    {
        return new MessageLine(id, speakerId, false, MessageLineKind.Link, url, "");
    }

    public static MessageLine Quest(int id, string questId)
    {
        return new MessageLine(id, "", false, MessageLineKind.Quest, "", questId);
    }
}

public static class Gift
{
    public static MessageGift Rgb(long r, long g, long b)
    {
        return new MessageGift(MessageGiftKind.Rgb, r, g, b, 0, 0, "", QuestRewardKind.RgbAll, 0, 0);
    }

    public static MessageGift Pixel(int r, int g, int b, long count)
    {
        return new MessageGift(MessageGiftKind.Pixel, r, g, b, count, 0, "", QuestRewardKind.RgbAll, 0, 0);
    }

    public static MessageGift Owned(uint characterId, long count)
    {
        return new MessageGift(MessageGiftKind.Owned, 0, 0, 0, count, characterId, "", QuestRewardKind.RgbAll, 0, 0);
    }

    public static MessageGift Affection(string faceId, long amount)
    {
        return new MessageGift(MessageGiftKind.Affection, 0, 0, 0, amount, 0, faceId, QuestRewardKind.RgbAll, 0, 0);
    }

    public static MessageGift Reward(QuestRewardKind kind, long amount, int choice)
    {
        return new MessageGift(MessageGiftKind.QuestReward, 0, 0, 0, 0, 0, "", kind, amount, choice);
    }

    public static MessageGift Item(int itemId, long count)
    {
        return new MessageGift(MessageGiftKind.Item, 0, 0, 0, count, 0, "", QuestRewardKind.RgbAll, 0, itemId);
    }

    public static MessageGift AllPixel(long count)
    {
        return new MessageGift(MessageGiftKind.AllPixel, 0, 0, 0, count, 0, "", QuestRewardKind.RgbAll, 0, 0);
    }
}

public static class Cost
{
    public static MessageCost Rgb(long r, long g, long b)
    {
        return new MessageCost(MessagePayKind.Rgb, r, g, b, 0, 0);
    }

    public static MessageCost Pixel(int r, int g, int b, long count)
    {
        return new MessageCost(MessagePayKind.Pixel, r, g, b, count, 0);
    }

    public static MessageCost Owned(uint characterId, long count)
    {
        return new MessageCost(MessagePayKind.Owned, 0, 0, 0, count, characterId);
    }
}
