using System;

// アップロード先。空のあいだは、端末への保存だけできる。
// Cloudflare の手順は Docs/共有ステージ.md。デプロイした Worker の URL を、末尾の / なしで入れる。
// 通報フォームの URL と項目番号は、フォームを作ったあとでここへ入れる。空なら通報ボタンは出さない。
public static class ShareStageConfig
{
    public const string WorkerBaseUrl = "https://piqua-share.piqua.workers.dev";
    public const string ReportFormUrl = "";
    public const string ReportShareEntry = "";
    public const string ReportUserEntry = "";

    public static bool HasWorker
    {
        get { return !string.IsNullOrEmpty(WorkerBaseUrl); }
    }

    public static bool HasReportForm
    {
        get
        {
            return !string.IsNullOrEmpty(ReportFormUrl)
                && !string.IsNullOrEmpty(ReportShareEntry)
                && !string.IsNullOrEmpty(ReportUserEntry);
        }
    }

    public static string FileUrl(string fileId)
    {
        return WorkerBaseUrl + "/v1/files/" + fileId;
    }

    public static string ShareUrl(string fileId)
    {
        return WorkerBaseUrl + "/v1/share/" + fileId;
    }

    public static string DownloadUrl(string pasted)
    {
        string fileUrl;
        if (!TryOfficialFileUrl(pasted, out fileUrl))
            return "";
        return fileUrl;
    }

    public static bool TryOfficialFileUrl(string pasted, out string fileUrl)
    {
        fileUrl = "";
        if (string.IsNullOrEmpty(pasted) || string.IsNullOrEmpty(WorkerBaseUrl))
            return false;
        string text = pasted.Trim();
        string fileId;
        if (!TryFileId(text, WorkerBaseUrl + "/v1/share/", out fileId) && !TryFileId(text, WorkerBaseUrl + "/v1/files/", out fileId))
            return false;
        fileUrl = FileUrl(fileId);
        return true;
    }

    public static string ReportUrl(string shareUrl, string userId)
    {
        if (!HasReportForm || string.IsNullOrEmpty(shareUrl) || string.IsNullOrEmpty(userId))
            return "";
        string join = ReportFormUrl.IndexOf('?') >= 0 ? "&" : "?";
        return ReportFormUrl + join + "usp=pp_url"
            + "&" + ReportShareEntry + "=" + Uri.EscapeDataString(shareUrl)
            + "&" + ReportUserEntry + "=" + Uri.EscapeDataString(userId);
    }

    static bool TryFileId(string text, string prefix, out string fileId)
    {
        fileId = "";
        if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return false;
        string rest = text.Substring(prefix.Length).Trim();
        int cut = rest.IndexOfAny(new[] { '?', '#', '/' });
        if (cut >= 0)
            rest = rest.Substring(0, cut);
        if (!ShareStageRules.IsUuid(rest))
            return false;
        fileId = rest;
        return true;
    }
}
