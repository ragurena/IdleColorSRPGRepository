package com.idlecolorsrpg.sharestage;

import android.app.Activity;
import android.app.Fragment;
import android.content.ClipData;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.provider.MediaStore;
import androidx.core.content.FileProvider;
import com.unity3d.player.UnityPlayer;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

public class ShareStagePlugin {
    public static final int SHARE_FAILED = 0;
    public static final int SHARE_OPENED_X = 1;
    public static final int SHARE_OPENED_STORE = 2;

    public static void pick(String receiverName) {
        open(receiverName, false, null, null);
    }

    public static void pickLarge(String receiverName) {
        open(receiverName, false, null, null, 128 * 1024 * 1024);
    }

    public static void save(String receiverName, String cachePath, String displayName) {
        open(receiverName, true, cachePath, displayName);
    }

    public static boolean saveShareImage(String imagePath) {
        Activity activity = UnityPlayer.currentActivity;
        if (activity == null)
            return false;
        return saveImageToDownloads(activity, imagePath);
    }

    public static int shareToX(String text, String imagePath) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null)
            return SHARE_FAILED;
        return runOnUi(activity, new UiTask() {
            public int run() {
                File image = shareableImage(activity, imagePath);
                try {
                    Intent send = shareIntent(activity, text, image);
                    send.setPackage("com.twitter.android");
                    activity.startActivity(send);
                    return SHARE_OPENED_X;
                } catch (Exception exception) {
                }
                if (openXStore(activity))
                    return SHARE_OPENED_STORE;
                return SHARE_FAILED;
            }
        });
    }

    public static void share(String text, String imagePath) {
        Activity activity = UnityPlayer.currentActivity;
        try {
            File image = shareableImage(activity, imagePath);
            activity.startActivity(Intent.createChooser(shareIntent(activity, text, image), "共有"));
        } catch (Exception exception) {
            Intent send = new Intent(Intent.ACTION_SEND);
            send.setType("text/plain");
            send.putExtra(Intent.EXTRA_TEXT, text == null ? "" : text);
            activity.startActivity(Intent.createChooser(send, "共有"));
        }
    }

    static File shareableImage(Activity activity, String imagePath) {
        if (activity == null || imagePath == null || imagePath.length() == 0)
            return null;
        File source = new File(imagePath);
        if (!source.exists())
            return null;
        try {
            File dir = new File(activity.getCacheDir(), "sharestage");
            if (!dir.exists())
                dir.mkdirs();
            File dest = new File(dir, "card.png");
            if (!source.getCanonicalPath().equals(dest.getCanonicalPath()))
                copyFile(source, dest);
            return dest.exists() ? dest : source;
        } catch (Exception exception) {
            return source;
        }
    }

    static boolean saveImageToDownloads(Activity activity, String imagePath) {
        File source = new File(imagePath == null ? "" : imagePath);
        if (!source.exists())
            return false;
        String name = "piqua-stage-" + System.currentTimeMillis() + ".png";
        if (Build.VERSION.SDK_INT >= 29) {
            InputStream input = null;
            OutputStream output = null;
            Uri uri = null;
            try {
                ContentResolver resolver = activity.getContentResolver();
                ContentValues values = new ContentValues();
                values.put(MediaStore.MediaColumns.DISPLAY_NAME, name);
                values.put(MediaStore.MediaColumns.MIME_TYPE, "image/png");
                values.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS);
                values.put(MediaStore.MediaColumns.IS_PENDING, 1);
                uri = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values);
                if (uri == null)
                    return false;
                input = new FileInputStream(source);
                output = resolver.openOutputStream(uri);
                if (output == null)
                    return false;
                copyStream(input, output);
                output.flush();
                values.clear();
                values.put(MediaStore.MediaColumns.IS_PENDING, 0);
                resolver.update(uri, values, null, null);
                return true;
            } catch (Exception exception) {
                if (uri != null) {
                    try {
                        activity.getContentResolver().delete(uri, null, null);
                    } catch (Exception ignored) {
                    }
                }
                return false;
            } finally {
                close(output);
                close(input);
            }
        }
        try {
            File dir = Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS);
            if (dir != null && (dir.exists() || dir.mkdirs())) {
                File dest = new File(dir, name);
                copyFile(source, dest);
                if (dest.exists())
                    return true;
            }
        } catch (Exception exception) {
        }
        try {
            File dir = activity.getExternalFilesDir(Environment.DIRECTORY_DOWNLOADS);
            if (dir == null)
                return false;
            if (!dir.exists())
                dir.mkdirs();
            File dest = new File(dir, name);
            copyFile(source, dest);
            return dest.exists();
        } catch (Exception exception) {
            return false;
        }
    }

    static boolean openXStore(Activity activity) {
        try {
            Intent market = new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=com.twitter.android"));
            activity.startActivity(market);
            return true;
        } catch (Exception exception) {
        }
        try {
            Intent web = new Intent(Intent.ACTION_VIEW, Uri.parse("https://play.google.com/store/apps/details?id=com.twitter.android"));
            activity.startActivity(web);
            return true;
        } catch (Exception exception) {
            return false;
        }
    }

    static Intent shareIntent(Activity activity, String text, File image) {
        Intent send = new Intent(Intent.ACTION_SEND);
        send.putExtra(Intent.EXTRA_TEXT, text == null ? "" : text);
        if (image != null && image.exists()) {
            Uri uri = FileProvider.getUriForFile(activity, "com.idlecolorsrpg.sharestage.fileprovider", image);
            send.setType("image/png");
            send.putExtra(Intent.EXTRA_STREAM, uri);
            send.setClipData(ClipData.newRawUri("share", uri));
            send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            activity.grantUriPermission("com.twitter.android", uri, Intent.FLAG_GRANT_READ_URI_PERMISSION);
        } else {
            send.setType("text/plain");
        }
        return send;
    }

    static int runOnUi(Activity activity, final UiTask task) {
        if (Looper.myLooper() == Looper.getMainLooper())
            return task.run();
        final int[] result = new int[] { SHARE_FAILED };
        final CountDownLatch latch = new CountDownLatch(1);
        activity.runOnUiThread(new Runnable() {
            public void run() {
                try {
                    result[0] = task.run();
                } finally {
                    latch.countDown();
                }
            }
        });
        try {
            latch.await(5, TimeUnit.SECONDS);
        } catch (Exception exception) {
        }
        return result[0];
    }

    interface UiTask {
        int run();
    }

    static void copyFile(File source, File dest) throws Exception {
        InputStream input = null;
        OutputStream output = null;
        try {
            input = new FileInputStream(source);
            output = new FileOutputStream(dest);
            copyStream(input, output);
            output.flush();
        } finally {
            close(output);
            close(input);
        }
    }

    static void copyStream(InputStream input, OutputStream output) throws Exception {
        byte[] buffer = new byte[8192];
        int read;
        while ((read = input.read(buffer)) != -1)
            output.write(buffer, 0, read);
    }

    static void open(String receiverName, boolean saving, String cachePath, String displayName) {
        open(receiverName, saving, cachePath, displayName, 1024 * 1024);
    }

    static void open(String receiverName, boolean saving, String cachePath, String displayName, int maxBytes) {
        try {
            Activity activity = UnityPlayer.currentActivity;
            ShareFragment fragment = (ShareFragment) activity.getFragmentManager().findFragmentByTag("ShareStageFragment");
            if (fragment == null) {
                fragment = new ShareFragment();
                activity.getFragmentManager().beginTransaction().add(fragment, "ShareStageFragment").commitAllowingStateLoss();
                activity.getFragmentManager().executePendingTransactions();
            }
            fragment.setMaxBytes(maxBytes);
            if (saving)
                fragment.save(receiverName, cachePath, displayName);
            else
                fragment.pick(receiverName);
        } catch (Exception exception) {
            UnityPlayer.UnitySendMessage(receiverName, "OnPickedPath", "");
        }
    }

    public static class ShareFragment extends Fragment {
        private String receiverName = "ShareStageFilesReceiver";
        private boolean pending;
        private boolean saving;
        private String cachePath;
        private String displayName;
        private int maxBytes = 1024 * 1024;
        private static final int REQUEST_PICK = 62031;
        private static final int REQUEST_SAVE = 62032;

        public void setMaxBytes(int bytes) {
            maxBytes = bytes > 0 ? bytes : 1024 * 1024;
        }

        public void pick(String name) {
            receiverName = name;
            saving = false;
            pending = true;
            if (isResumed())
                launch();
        }

        public void save(String name, String path, String title) {
            receiverName = name;
            saving = true;
            cachePath = path;
            displayName = title;
            pending = true;
            if (isResumed())
                launch();
        }

        @Override
        public void onResume() {
            super.onResume();
            if (pending)
                launch();
        }

        private void launch() {
            pending = false;
            new Handler(Looper.getMainLooper()).postDelayed(new Runnable() {
                @Override
                public void run() {
                    if (!isAdded()) {
                        pending = true;
                        return;
                    }
                    try {
                        if (saving)
                            startActivityForResult(saveIntent(), REQUEST_SAVE);
                        else
                            startActivityForResult(pickIntent(), REQUEST_PICK);
                    } catch (Exception exception) {
                        UnityPlayer.UnitySendMessage(receiverName, "OnPickedPath", "");
                    }
                }
            }, 400);
        }

        private Intent pickIntent() {
            Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            intent.setType("*/*");
            intent.putExtra(Intent.EXTRA_MIME_TYPES, new String[] {"application/octet-stream", "application/zip", "*/*"});
            intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            return intent;
        }

        private Intent saveIntent() {
            Intent intent = new Intent(Intent.ACTION_CREATE_DOCUMENT);
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            intent.setType("application/octet-stream");
            intent.putExtra(Intent.EXTRA_TITLE, displayName == null ? "stage.piqua" : displayName);
            return intent;
        }

        @Override
        public void onActivityResult(int requestCode, int resultCode, Intent data) {
            super.onActivityResult(requestCode, resultCode, data);
            if (requestCode != REQUEST_PICK && requestCode != REQUEST_SAVE)
                return;
            if (resultCode != Activity.RESULT_OK || data == null || data.getData() == null) {
                UnityPlayer.UnitySendMessage(receiverName, "OnPickedPath", "");
                return;
            }
            String path = requestCode == REQUEST_SAVE ? writeToUri(data.getData()) : copyToCache(data.getData());
            UnityPlayer.UnitySendMessage(receiverName, "OnPickedPath", path == null ? "" : path);
        }

        private String copyToCache(Uri uri) {
            InputStream input = null;
            FileOutputStream output = null;
            try {
                input = getActivity().getContentResolver().openInputStream(uri);
                if (input == null)
                    return null;
                File dir = new File(getActivity().getCacheDir(), "sharestage");
                if (!dir.exists())
                    dir.mkdirs();
                String suffix = maxBytes > 1024 * 1024 ? ".icsave" : ".piqua";
                File out = new File(dir, "picked-" + System.nanoTime() + suffix);
                output = new FileOutputStream(out);
                byte[] buffer = new byte[8192];
                int read;
                int total = 0;
                while ((read = input.read(buffer)) != -1) {
                    total += read;
                    if (total > maxBytes)
                        return null;
                    output.write(buffer, 0, read);
                }
                output.flush();
                return out.getAbsolutePath();
            } catch (Exception exception) {
                return null;
            } finally {
                close(output);
                close(input);
            }
        }

        private String writeToUri(Uri uri) {
            InputStream input = null;
            OutputStream output = null;
            try {
                input = new FileInputStream(cachePath);
                output = getActivity().getContentResolver().openOutputStream(uri);
                if (output == null)
                    return null;
                byte[] buffer = new byte[8192];
                int read;
                while ((read = input.read(buffer)) != -1)
                    output.write(buffer, 0, read);
                output.flush();
                return cachePath;
            } catch (Exception exception) {
                return null;
            } finally {
                close(output);
                close(input);
            }
        }

        private void close(java.io.Closeable stream) {
            if (stream == null)
                return;
            try {
                stream.close();
            } catch (Exception exception) {
            }
        }
    }

    static void close(java.io.Closeable stream) {
        if (stream == null)
            return;
        try {
            stream.close();
        } catch (Exception exception) {
        }
    }
}