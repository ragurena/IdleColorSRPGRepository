using System;
using System.Collections.Generic;

// 所持ピクセル。基本の9値は 9×9×9、それ以外の色バイトは例外リストに置く。
// 外から渡す R,G,B は 0〜255。9値への位置変換はこの中だけで行う。
public sealed class PixelStock
{
    public const int ChannelCount = 9;
    public static readonly int[] ChannelValues = { 0, 32, 64, 96, 128, 160, 192, 224, 255 };

    readonly ulong[,,] _palette = new ulong[ChannelCount, ChannelCount, ChannelCount];
    readonly List<PixelException> _exceptions = new List<PixelException>();

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct PixelException
    {
        public int R;
        public int G;
        public int B;
        public ulong Count;
    }

    public int PaletteAxisLength
    {
        get { return _palette.GetLength(0); }
    }

    public int PaletteElements
    {
        get { return _palette.Length; }
    }

    public long PaletteBytes
    {
        get { return (long)_palette.Length * sizeof(ulong); }
    }

    public int ExceptionCount
    {
        get { return _exceptions.Count; }
    }

    public int ExceptionEntryBytes
    {
        get { return System.Runtime.InteropServices.Marshal.SizeOf(typeof(PixelException)); }
    }

    public long EstimatedBytes
    {
        get { return PaletteBytes + (long)ExceptionCount * ExceptionEntryBytes; }
    }

    public static bool IsPaletteColor(int r, int g, int b)
    {
        return ChannelIndex(r) >= 0 && ChannelIndex(g) >= 0 && ChannelIndex(b) >= 0;
    }

    public ulong Get(int r, int g, int b)
    {
        int red;
        int green;
        int blue;
        if (TryPaletteIndex(r, g, b, out red, out green, out blue))
            return _palette[red, green, blue];
        int index = FindException(r, g, b);
        if (index < 0)
            return 0;
        return _exceptions[index].Count;
    }

    public void Set(int r, int g, int b, ulong count)
    {
        int red;
        int green;
        int blue;
        if (TryPaletteIndex(r, g, b, out red, out green, out blue))
        {
            _palette[red, green, blue] = count;
            return;
        }
        if (!InByteRange(r, g, b))
            return;
        int index = FindException(r, g, b);
        if (count == 0)
        {
            if (index >= 0)
                _exceptions.RemoveAt(index);
            return;
        }
        if (index < 0)
        {
            PixelException created = new PixelException();
            created.R = r;
            created.G = g;
            created.B = b;
            created.Count = count;
            _exceptions.Add(created);
            return;
        }
        PixelException existing = _exceptions[index];
        existing.Count = count;
        _exceptions[index] = existing;
    }

    // AddPixelsCapped と同じ。足す量が 0、または 0〜255 の外なら何もしない。上限で止める。
    public void Add(int r, int g, int b, ulong amount)
    {
        if (amount == 0 || !InByteRange(r, g, b))
            return;
        ulong current = Get(r, g, b);
        if (ulong.MaxValue - current < amount)
            Set(r, g, b, ulong.MaxValue);
        else
            Set(r, g, b, current + amount);
    }

    public bool TrySpend(int r, int g, int b, ulong count)
    {
        if (count == 0)
            return true;
        if (!InByteRange(r, g, b))
            return false;
        ulong current = Get(r, g, b);
        if (current < count)
            return false;
        Set(r, g, b, current - count);
        return true;
    }

    public void Clear()
    {
        Array.Clear(_palette, 0, _palette.Length);
        _exceptions.Clear();
    }

    public void VisitNonZero(Action<int, int, int, ulong> visit)
    {
        if (visit == null)
            return;
        for (int red = 0; red < ChannelCount; red++)
        {
            for (int green = 0; green < ChannelCount; green++)
            {
                for (int blue = 0; blue < ChannelCount; blue++)
                {
                    ulong count = _palette[red, green, blue];
                    if (count > 0)
                        visit(ChannelValues[red], ChannelValues[green], ChannelValues[blue], count);
                }
            }
        }
        for (int i = 0; i < _exceptions.Count; i++)
        {
            PixelException entry = _exceptions[i];
            if (entry.Count > 0)
                visit(entry.R, entry.G, entry.B, entry.Count);
        }
    }

    static bool InByteRange(int r, int g, int b)
    {
        return (uint)r <= 255u && (uint)g <= 255u && (uint)b <= 255u;
    }

    static bool TryPaletteIndex(int r, int g, int b, out int red, out int green, out int blue)
    {
        red = ChannelIndex(r);
        green = ChannelIndex(g);
        blue = ChannelIndex(b);
        return red >= 0 && green >= 0 && blue >= 0;
    }

    static int ChannelIndex(int channel)
    {
        switch (channel)
        {
            case 0: return 0;
            case 32: return 1;
            case 64: return 2;
            case 96: return 3;
            case 128: return 4;
            case 160: return 5;
            case 192: return 6;
            case 224: return 7;
            case 255: return 8;
            default: return -1;
        }
    }

    int FindException(int r, int g, int b)
    {
        for (int i = 0; i < _exceptions.Count; i++)
        {
            PixelException entry = _exceptions[i];
            if (entry.R == r && entry.G == g && entry.B == b)
                return i;
        }
        return -1;
    }
}
