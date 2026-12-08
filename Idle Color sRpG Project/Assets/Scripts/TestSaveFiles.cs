using System;
using System.IO;
using UnityEngine;

// RELEASE_REMOVE_TEST_GRANTS: セーブファイルの保存ダイアログとファイル選択。リリース用ビルドの前に消す。
// エディタはファイルダイアログ。Android は共有ステージと同じ端末の保存・選択画面。
public class TestSaveFiles : MonoBehaviour
{
    public const string ReceiverName = "TestSaveFilesReceiver";

    static TestSaveFiles _instance;
    Action<string> _onPicked;
    bool _waiting;

    public static void Ensure()
    {
        if (_instance != null)
            return;
        GameObject receiver = new GameObject(ReceiverName);
        _instance = receiver.AddComponent<TestSaveFiles>();
        DontDestroyOnLoad(receiver);
    }

    public static void Save(byte[] body, string baseName, Action<bool> onDone)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (body == null || body.Length == 0)
        {
            if (onDone != null)
                onDone(false);
            return;
        }
        Ensure();
        string title = string.IsNullOrEmpty(baseName) ? "ICS" : baseName;
#if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.SaveFilePanel("セーブファイルを保存", "", title, "icsave");
        if (string.IsNullOrEmpty(path))
        {
            if (onDone != null)
                onDone(false);
            return;
        }
        try
        {
            File.WriteAllBytes(path, body);
            if (onDone != null)
                onDone(true);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("セーブファイルを保存できませんでした。 " + exception.Message);
            if (onDone != null)
                onDone(false);
        }
#elif UNITY_ANDROID
        try
        {
            string cache = CacheFile("export.icsave");
            File.WriteAllBytes(cache, body);
            _instance._onPicked = picked =>
            {
                if (onDone != null)
                    onDone(!string.IsNullOrEmpty(picked));
            };
            _instance._waiting = true;
            using (AndroidJavaClass plugin = new AndroidJavaClass("com.idlecolorsrpg.sharestage.ShareStagePlugin"))
                plugin.CallStatic("save", ReceiverName, cache, title + ".icsave");
        }
        catch (Exception exception)
        {
            Debug.LogWarning("セーブファイルを保存できませんでした。 " + exception.Message);
            _instance._waiting = false;
            _instance._onPicked = null;
            if (onDone != null)
                onDone(false);
        }
#else
        if (onDone != null)
            onDone(false);
#endif
#else
        if (onDone != null)
            onDone(false);
#endif
    }

    // 選んだらパス。キャンセルは空文字。この環境で開けないときは null。
    public static void Pick(Action<string> onPicked)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Ensure();
        _instance._onPicked = onPicked;
        _instance._waiting = true;
#if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.OpenFilePanel("セーブファイルを選ぶ", "", "icsave");
        _instance.Finish(path);
#elif UNITY_ANDROID
        try
        {
            using (AndroidJavaClass plugin = new AndroidJavaClass("com.idlecolorsrpg.sharestage.ShareStagePlugin"))
                plugin.CallStatic("pickLarge", ReceiverName);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("セーブファイルの選択を開けませんでした。 " + exception.Message);
            _instance.Finish(null);
        }
#else
        _instance.Finish(null);
#endif
#else
        if (onPicked != null)
            onPicked(null);
#endif
    }

    public void OnPickedPath(string path)
    {
        Finish(path);
    }

    static string CacheFile(string name)
    {
        string directory = Application.temporaryCachePath + "/testsave";
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);
        return directory + "/" + name;
    }

    void Finish(string path)
    {
        if (!_waiting)
            return;
        _waiting = false;
        Action<string> callback = _onPicked;
        _onPicked = null;
        if (callback != null)
            callback(path);
    }
}
