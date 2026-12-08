using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// RELEASE_REMOVE_TEST_GRANTS: 設定画面のテスト用セーブファイル。リリース用ビルドの前に消す。
// .icsave は ZIP。中身は ICS.csv と、読み込みキャラ・共有仲間・共有ステージのファイル。
public static class TestSaveSnapshot
{
    const int MaxZipBytes = 128 * 1024 * 1024;
    const int MaxEntryBytes = 128 * 1024 * 1024;
    const int MaxTotalBytes = 256 * 1024 * 1024;

    public static bool TryBuild(out byte[] body, out string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        body = null;
        message = "";
        string live = Path.Combine(Application.persistentDataPath, "ICS.csv");
        if (!File.Exists(live))
        {
            message = "セーブファイルが無いので書き出せません。";
            return false;
        }
        SaveFiles.SaveInfo info;
        if (!SaveFiles.TryValidate(live, out info))
        {
            message = "今のセーブを確認できないので書き出せません。";
            return false;
        }

        try
        {
            using (MemoryStream memory = new MemoryStream())
            {
                using (ZipArchive archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
                {
                    AddFile(archive, "ICS.csv", live);
                    AddTree(archive, LiveCustom(), "Character/Custom");
                    AddTree(archive, LiveShared(), "Character/Shared");
                    AddTree(archive, LiveStages(), "ShareStages");
                }
                body = memory.ToArray();
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブファイルを作れませんでした。 " + exception.Message);
            message = "セーブファイルを作れませんでした。";
            return false;
        }

        if (body == null || body.Length == 0 || body.Length > MaxZipBytes)
        {
            body = null;
            message = "ファイルが大きすぎます。";
            return false;
        }
        return true;
#else
        body = null;
        message = "";
        return false;
#endif
    }

    public static bool CanApply(byte[] zip, out string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        message = "";
        string temp;
        if (!TryWriteCsv(zip, out temp, out message))
            return false;
        SaveFiles.SaveInfo info;
        bool ok = SaveFiles.TryValidate(temp, out info);
        TryDeleteFile(temp);
        if (!ok)
            message = "このファイルはセーブとして読めません。";
        return ok;
#else
        message = "";
        return false;
#endif
    }

    public static bool Apply(byte[] zip, out string message)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!CanApply(zip, out message))
            return false;

        string extracted = Path.Combine(Application.temporaryCachePath, "testsave-import");
        try
        {
            if (Directory.Exists(extracted))
                Directory.Delete(extracted, true);
            Extract(zip, extracted);
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブファイルを展開できませんでした。 " + exception.Message);
            TryDeleteDirectory(extracted);
            message = "このファイルはセーブとして読めません。";
            return false;
        }

        string csv = Path.Combine(extracted, "ICS.csv");
        SaveFiles.SaveInfo info;
        if (!SaveFiles.TryValidate(csv, out info))
        {
            TryDeleteDirectory(extracted);
            message = "このファイルはセーブとして読めません。";
            return false;
        }

        bool applied = ReplaceLive(csv, Path.Combine(extracted, "Character", "Custom"), Path.Combine(extracted, "Character", "Shared"), Path.Combine(extracted, "ShareStages"), out message);
        TryDeleteDirectory(extracted);
        return applied;
#else
        message = "";
        return false;
#endif
    }

    static bool ReplaceLive(string csvSource, string customSource, string sharedSource, string stageSource, out string message)
    {
        message = "";
        string root = Application.persistentDataPath;
        string csv = Path.Combine(root, "ICS.csv");
        string csvBak = Path.Combine(root, "testbak-ics.csv");
        bool csvMoved = false;
        string customBak = null;
        string sharedBak = null;
        string stageBak = null;
        bool customStaged = false;
        bool sharedStaged = false;
        bool stageStaged = false;
        try
        {
            SaveFiles.DeleteExtras();
            if (File.Exists(csvBak))
                File.Delete(csvBak);
            if (File.Exists(csv))
            {
                File.Move(csv, csvBak);
                csvMoved = true;
            }
            File.Copy(csvSource, csv, false);
            SaveFiles.SaveInfo info;
            if (!SaveFiles.TryValidate(csv, out info))
                throw new IOException("戻したセーブを検証できませんでした。");

            customBak = ParkTree(LiveCustom());
            customStaged = true;
            FillTree(LiveCustom(), customSource);
            sharedBak = ParkTree(LiveShared());
            sharedStaged = true;
            FillTree(LiveShared(), sharedSource);
            stageBak = ParkTree(LiveStages());
            stageStaged = true;
            FillTree(LiveStages(), stageSource);

            if (csvMoved && File.Exists(csvBak))
                File.Delete(csvBak);
            CommitTree(customBak);
            CommitTree(sharedBak);
            CommitTree(stageBak);
            message = "ファイルのセーブに戻しました。アプリを再起動してください。";
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブファイルを戻せませんでした。 " + exception.Message);
            try
            {
                if (stageStaged)
                    RollbackTree(LiveStages(), stageBak);
                if (sharedStaged)
                    RollbackTree(LiveShared(), sharedBak);
                if (customStaged)
                    RollbackTree(LiveCustom(), customBak);
                if (File.Exists(csv))
                    File.Delete(csv);
                if (csvMoved && File.Exists(csvBak))
                    File.Move(csvBak, csv);
            }
            catch (Exception rollback)
            {
                Debug.LogError("セーブファイルのやり直しに失敗しました。 " + rollback.Message);
            }
            message = "セーブを戻せませんでした。";
            return false;
        }
    }

    static bool TryWriteCsv(byte[] zip, out string temp, out string message)
    {
        temp = null;
        message = "";
        if (zip == null || zip.Length < 22 || zip.Length > MaxZipBytes)
        {
            message = zip != null && zip.Length > MaxZipBytes
                ? "ファイルが大きすぎます。"
                : "このファイルはセーブとして読めません。";
            return false;
        }
        try
        {
            using (MemoryStream input = new MemoryStream(zip, false))
            using (ZipArchive archive = new ZipArchive(input, ZipArchiveMode.Read))
            {
                ZipArchiveEntry csv = FindEntry(archive, "ICS.csv");
                if (csv == null)
                {
                    message = "このファイルはセーブとして読めません。";
                    return false;
                }
                temp = Path.Combine(Application.temporaryCachePath, "testsave-check.csv");
                CopyEntry(csv, temp);
                return true;
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("セーブファイルを確認できませんでした。 " + exception.Message);
            TryDeleteFile(temp);
            temp = null;
            message = "このファイルはセーブとして読めません。";
            return false;
        }
    }

    static void Extract(byte[] zip, string destRoot)
    {
        Directory.CreateDirectory(destRoot);
        long total = 0;
        using (MemoryStream input = new MemoryStream(zip, false))
        using (ZipArchive archive = new ZipArchive(input, ZipArchiveMode.Read))
        {
            for (int i = 0; i < archive.Entries.Count; i++)
            {
                ZipArchiveEntry entry = archive.Entries[i];
                string full = entry.FullName ?? "";
                if (full.Length == 0 || full.EndsWith("/", StringComparison.Ordinal) || full.EndsWith("\\", StringComparison.Ordinal))
                    continue;
                string relative;
                if (!SafeEntry(full, out relative))
                    throw new IOException("使えないパスです。");
                if (entry.Length > MaxEntryBytes)
                    throw new IOException("ファイルが大きすぎます。");
                total += entry.Length < 0 ? 0 : entry.Length;
                if (total > MaxTotalBytes)
                    throw new IOException("ファイルが大きすぎます。");
                string dest = Path.Combine(destRoot, relative.Replace('/', Path.DirectorySeparatorChar));
                CopyEntry(entry, dest);
            }
        }
    }

    static ZipArchiveEntry FindEntry(ZipArchive archive, string name)
    {
        for (int i = 0; i < archive.Entries.Count; i++)
        {
            string relative;
            if (SafeEntry(archive.Entries[i].FullName, out relative) && relative == name)
                return archive.Entries[i];
        }
        return null;
    }

    static bool SafeEntry(string name, out string relative)
    {
        relative = (name ?? "").Replace('\\', '/').TrimStart('/');
        if (relative.Length == 0 || relative.EndsWith("/", StringComparison.Ordinal) || relative.Contains(".."))
            return false;
        if (relative == "ICS.csv")
            return true;
        if (relative.StartsWith("Character/Custom/", StringComparison.Ordinal))
            return true;
        if (relative.StartsWith("Character/Shared/", StringComparison.Ordinal))
            return true;
        return relative.StartsWith("ShareStages/", StringComparison.Ordinal);
    }

    static void CopyEntry(ZipArchiveEntry entry, string dest)
    {
        string directory = Path.GetDirectoryName(dest);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        using (Stream input = entry.Open())
        using (FileStream output = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            byte[] buffer = new byte[8192];
            int total = 0;
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (total > MaxEntryBytes)
                    throw new IOException("ファイルが大きすぎます。");
                output.Write(buffer, 0, read);
            }
        }
    }

    static void AddFile(ZipArchive archive, string entryName, string path)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
        using (Stream output = entry.Open())
        using (FileStream input = File.OpenRead(path))
            input.CopyTo(output);
    }

    static void AddTree(ZipArchive archive, string sourceDir, string entryPrefix)
    {
        if (!Directory.Exists(sourceDir))
            return;
        string[] files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);
        for (int i = 0; i < files.Length; i++)
        {
            string relative = files[i].Substring(sourceDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            relative = relative.Replace('\\', '/');
            if (relative.Length == 0 || relative.Contains(".."))
                continue;
            AddFile(archive, entryPrefix + "/" + relative, files[i]);
        }
    }

    static string LiveCustom()
    {
        return Path.Combine(Application.persistentDataPath, "Character", "Custom");
    }

    static string LiveShared()
    {
        return Path.Combine(Application.persistentDataPath, "Character", "Shared");
    }

    static string LiveStages()
    {
        return Path.Combine(Application.persistentDataPath, "ShareStages");
    }

    static string ParkTree(string live)
    {
        string backup = live + ".testbak";
        if (Directory.Exists(backup))
            Directory.Delete(backup, true);
        if (!Directory.Exists(live))
            return null;
        Directory.Move(live, backup);
        return backup;
    }

    static void FillTree(string live, string snapshot)
    {
        if (Directory.Exists(snapshot))
            CopyTree(snapshot, live);
    }

    static void CopyTree(string source, string dest)
    {
        Directory.CreateDirectory(dest);
        string[] files = Directory.GetFiles(source);
        for (int i = 0; i < files.Length; i++)
            File.Copy(files[i], Path.Combine(dest, Path.GetFileName(files[i])), true);
        string[] dirs = Directory.GetDirectories(source);
        for (int i = 0; i < dirs.Length; i++)
            CopyTree(dirs[i], Path.Combine(dest, Path.GetFileName(dirs[i])));
    }

    static void CommitTree(string backup)
    {
        if (!string.IsNullOrEmpty(backup) && Directory.Exists(backup))
            Directory.Delete(backup, true);
    }

    static void RollbackTree(string live, string backup)
    {
        if (Directory.Exists(live))
            Directory.Delete(live, true);
        if (!string.IsNullOrEmpty(backup) && Directory.Exists(backup))
            Directory.Move(backup, live);
    }

    static void TryDeleteFile(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
        catch (Exception)
        {
        }
    }

    static void TryDeleteDirectory(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch (Exception)
        {
        }
    }
}
