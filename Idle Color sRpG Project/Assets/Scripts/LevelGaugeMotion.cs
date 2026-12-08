using UnityEngine;

// 好感度・経験値など、レベルゲージの伸びとレベルアップ閃光の時間軸。
public static class LevelGaugeMotion
{
    // 1より小さいほどゆっくり。0.9倍速。
    const float Pace = 1f / 0.9f;
    public const float PaintSeconds = 1.0f * Pace;
    public const float FlashSeconds = 0.48f * Pace;
    public const float FlashBulge = 0.24f;

    public struct Sample
    {
        public float Edge;
        public float GainedTo;
        public float Flash;
        public int Level;
        public bool Done;
    }

    public static float FillSeconds(float from, float to)
    {
        float span = to - from;
        if (span < 0f)
            span = -span;
        if (span <= 0.001f)
            return 0f;
        float seconds = PaintSeconds * Mathf.Lerp(0.35f, 1f, span);
        float floor = 0.28f * Pace;
        if (seconds < floor)
            return floor;
        return seconds;
    }

    public static float Duration(bool levelUp, float fromRatio, float afterRatio, int levelFrom, int levelTo)
    {
        if (!levelUp)
            return FillSeconds(fromRatio, afterRatio);
        int jumps = levelTo - levelFrom;
        if (jumps < 1)
            jumps = 1;
        float duration = FillSeconds(fromRatio, 1f);
        for (int j = 0; j < jumps; j++)
        {
            duration += FlashSeconds;
            bool last = j == jumps - 1;
            float fillTo = last ? afterRatio : 1f;
            duration += FillSeconds(0f, fillTo);
        }
        return duration;
    }

    public static Sample Evaluate(float elapsed, bool levelUp, float fromRatio, float afterRatio, int levelFrom, int levelTo)
    {
        Sample sample = new Sample();
        if (levelFrom < 1)
            levelFrom = 1;
        if (levelTo < levelFrom)
            levelTo = levelFrom;
        if (fromRatio < 0f)
            fromRatio = 0f;
        if (fromRatio > 1f)
            fromRatio = 1f;
        if (afterRatio < 0f)
            afterRatio = 0f;
        if (afterRatio > 1f)
            afterRatio = 1f;

        if (!levelUp)
        {
            float fillSeconds = FillSeconds(fromRatio, afterRatio);
            float simple = fillSeconds <= 0f ? 1f : elapsed / fillSeconds;
            if (simple < 0f)
                simple = 0f;
            if (simple > 1f)
                simple = 1f;
            sample.Edge = fromRatio + (afterRatio - fromRatio) * Mathf.SmoothStep(0f, 1f, simple);
            sample.GainedTo = afterRatio;
            sample.Flash = 0f;
            sample.Level = levelTo;
            sample.Done = elapsed >= fillSeconds;
            return sample;
        }

        int jumps = levelTo - levelFrom;
        if (jumps < 1)
            jumps = 1;
        float left = elapsed;
        float firstSeconds = FillSeconds(fromRatio, 1f);
        if (left < firstSeconds)
        {
            float u = firstSeconds <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, left / firstSeconds);
            sample.Edge = fromRatio + (1f - fromRatio) * u;
            sample.GainedTo = 1f;
            sample.Flash = 0f;
            sample.Level = levelFrom;
            sample.Done = false;
            return sample;
        }
        left -= firstSeconds;

        for (int j = 0; j < jumps; j++)
        {
            if (left < FlashSeconds)
            {
                sample.Edge = 1f;
                sample.GainedTo = 1f;
                sample.Flash = FlashSeconds <= 0f ? 1f : left / FlashSeconds;
                sample.Level = levelFrom + j;
                sample.Done = false;
                return sample;
            }
            left -= FlashSeconds;

            bool last = j == jumps - 1;
            float fillTo = last ? afterRatio : 1f;
            float fillSeconds = FillSeconds(0f, fillTo);
            int nextLevel = levelFrom + j + 1;
            if (fillSeconds <= 0f)
            {
                sample.Edge = fillTo;
                sample.GainedTo = fillTo;
                sample.Flash = 0f;
                sample.Level = nextLevel;
                continue;
            }
            if (left < fillSeconds)
            {
                float u = Mathf.SmoothStep(0f, 1f, left / fillSeconds);
                sample.Edge = fillTo * u;
                sample.GainedTo = fillTo;
                sample.Flash = 0f;
                sample.Level = nextLevel;
                sample.Done = false;
                return sample;
            }
            left -= fillSeconds;
        }

        sample.Edge = afterRatio;
        sample.GainedTo = afterRatio;
        sample.Flash = 0f;
        sample.Level = levelTo;
        sample.Done = true;
        return sample;
    }

    public static float Bulge(float flash)
    {
        if (flash <= 0f)
            return 0f;
        if (flash > 1f)
            flash = 1f;
        float rise = 0.32f;
        if (flash < rise)
            return Mathf.SmoothStep(0f, 1f, flash / rise);
        return 1f - Mathf.SmoothStep(0f, 1f, (flash - rise) / (1f - rise));
    }
}
