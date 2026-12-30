using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 紹介画像用の QR。バイトモード、誤り訂正 M、バージョン 1〜10。
public static class ShareQr
{
    static readonly int[] TotalCodewords = { 0, 26, 44, 70, 100, 134, 172, 196, 242, 292, 346 };
    static readonly int[] EccPerBlock = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
    static readonly int[] BlockCount = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
    static readonly int[][] Alignment =
    {
        new int[0],
        new int[0],
        new[] { 6, 18 },
        new[] { 6, 22 },
        new[] { 6, 26 },
        new[] { 6, 30 },
        new[] { 6, 34 },
        new[] { 6, 22, 38 },
        new[] { 6, 24, 42 },
        new[] { 6, 26, 46 },
        new[] { 6, 28, 50 }
    };

    public static Texture2D CreateTexture(string text, int scale)
    {
        bool[,] modules = Encode(text);
        if (modules == null)
            return null;
        if (scale < 1)
            scale = 1;
        int size = modules.GetLength(0);
        int quiet = 4;
        int pixels = (size + quiet * 2) * scale;
        Texture2D texture = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32 white = new Color32(255, 255, 255, 255);
        Color32 black = new Color32(0, 0, 0, 255);
        Color32[] colors = new Color32[pixels * pixels];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = white;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (!modules[x, y])
                    continue;
                int px = (x + quiet) * scale;
                int py = (size - 1 - y + quiet) * scale;
                for (int oy = 0; oy < scale; oy++)
                {
                    int row = (py + oy) * pixels;
                    for (int ox = 0; ox < scale; ox++)
                        colors[row + px + ox] = black;
                }
            }
        }
        texture.SetPixels32(colors);
        texture.Apply(false, false);
        return texture;
    }

    public static bool[,] Encode(string text)
    {
        if (text == null)
            text = "";
        byte[] data = Encoding.UTF8.GetBytes(text);
        int version = 0;
        for (int v = 1; v <= 10; v++)
        {
            int capacity = TotalCodewords[v] - EccPerBlock[v] * BlockCount[v];
            int needed = 4 + 8 + data.Length * 8;
            if (v >= 10)
                needed += 8;
            if (needed <= capacity * 8)
            {
                version = v;
                break;
            }
        }
        if (version == 0)
            return null;

        int dataCount = TotalCodewords[version] - EccPerBlock[version] * BlockCount[version];
        byte[] dataCodewords = BuildData(data, version, dataCount);
        byte[] all = AddEcc(dataCodewords, version);
        int size = 21 + (version - 1) * 4;
        bool[,] best = null;
        int bestScore = int.MaxValue;
        for (int mask = 0; mask < 8; mask++)
        {
            bool[,] modules = new bool[size, size];
            bool[,] reserved = new bool[size, size];
            DrawFunction(modules, reserved, version);
            DrawData(modules, reserved, all);
            ApplyMask(modules, reserved, mask);
            DrawFormat(modules, reserved, mask);
            if (version >= 7)
                DrawVersion(modules, reserved, version);
            int score = Penalty(modules);
            if (score < bestScore)
            {
                bestScore = score;
                best = modules;
            }
        }
        return best;
    }

    static byte[] BuildData(byte[] data, int version, int dataCount)
    {
        List<int> bits = new List<int>();
        AppendBits(bits, 4, 4);
        int countBits = version >= 10 ? 16 : 8;
        AppendBits(bits, data.Length, countBits);
        for (int i = 0; i < data.Length; i++)
            AppendBits(bits, data[i], 8);
        int capacity = dataCount * 8;
        int terminator = Math.Min(4, capacity - bits.Count);
        AppendBits(bits, 0, terminator);
        while (bits.Count % 8 != 0)
            bits.Add(0);
        byte[] pad = { 0xEC, 0x11 };
        int padIndex = 0;
        byte[] result = new byte[dataCount];
        int written = bits.Count / 8;
        for (int i = 0; i < written; i++)
        {
            int value = 0;
            for (int b = 0; b < 8; b++)
                value = (value << 1) | bits[i * 8 + b];
            result[i] = (byte)value;
        }
        for (int i = written; i < dataCount; i++)
        {
            result[i] = pad[padIndex];
            padIndex ^= 1;
        }
        return result;
    }

    static void AppendBits(List<int> bits, int value, int count)
    {
        for (int i = count - 1; i >= 0; i--)
            bits.Add((value >> i) & 1);
    }

    static byte[] AddEcc(byte[] data, int version)
    {
        int blocks = BlockCount[version];
        int eccLen = EccPerBlock[version];
        int shortLen = data.Length / blocks;
        int longBlocks = data.Length % blocks;
        int shortBlocks = blocks - longBlocks;
        byte[][] dataBlocks = new byte[blocks][];
        byte[][] eccBlocks = new byte[blocks][];
        int offset = 0;
        for (int i = 0; i < blocks; i++)
        {
            int len = shortLen + (i >= shortBlocks ? 1 : 0);
            dataBlocks[i] = new byte[len];
            Array.Copy(data, offset, dataBlocks[i], 0, len);
            offset += len;
            eccBlocks[i] = ReedSolomon(dataBlocks[i], eccLen);
        }
        byte[] result = new byte[TotalCodewords[version]];
        int write = 0;
        int maxData = shortLen + (longBlocks > 0 ? 1 : 0);
        for (int i = 0; i < maxData; i++)
        {
            for (int b = 0; b < blocks; b++)
            {
                if (i < dataBlocks[b].Length)
                    result[write++] = dataBlocks[b][i];
            }
        }
        for (int i = 0; i < eccLen; i++)
        {
            for (int b = 0; b < blocks; b++)
                result[write++] = eccBlocks[b][i];
        }
        return result;
    }

    static byte[] ReedSolomon(byte[] data, int eccLen)
    {
        byte[] generator = RsGenerator(eccLen);
        byte[] ecc = new byte[eccLen];
        for (int i = 0; i < data.Length; i++)
        {
            int factor = data[i] ^ ecc[0];
            Array.Copy(ecc, 1, ecc, 0, eccLen - 1);
            ecc[eccLen - 1] = 0;
            for (int j = 0; j < eccLen; j++)
                ecc[j] ^= (byte)Mul(generator[j], factor);
        }
        return ecc;
    }

    static byte[] RsGenerator(int degree)
    {
        byte[] poly = { 1 };
        for (int i = 0; i < degree; i++)
        {
            byte[] next = new byte[poly.Length + 1];
            for (int j = 0; j < poly.Length; j++)
            {
                next[j] ^= poly[j];
                next[j + 1] ^= (byte)Mul(poly[j], Exp(i));
            }
            poly = next;
        }
        byte[] generator = new byte[degree];
        Array.Copy(poly, 1, generator, 0, degree);
        return generator;
    }

    static readonly byte[] ExpTable = BuildExp();
    static readonly byte[] LogTable = BuildLog();

    static byte[] BuildExp()
    {
        byte[] exp = new byte[512];
        int x = 1;
        for (int i = 0; i < 255; i++)
        {
            exp[i] = (byte)x;
            x <<= 1;
            if ((x & 0x100) != 0)
                x ^= 0x11D;
        }
        for (int i = 255; i < 512; i++)
            exp[i] = exp[i - 255];
        return exp;
    }

    static byte[] BuildLog()
    {
        byte[] log = new byte[256];
        for (int i = 0; i < 255; i++)
            log[ExpTable[i]] = (byte)i;
        return log;
    }

    static int Exp(int power)
    {
        return ExpTable[power % 255];
    }

    static int Mul(int a, int b)
    {
        if (a == 0 || b == 0)
            return 0;
        return ExpTable[LogTable[a] + LogTable[b]];
    }

    static void DrawFunction(bool[,] modules, bool[,] reserved, int version)
    {
        int size = modules.GetLength(0);
        DrawFinder(modules, reserved, 0, 0);
        DrawFinder(modules, reserved, size - 7, 0);
        DrawFinder(modules, reserved, 0, size - 7);
        for (int i = 8; i < size - 8; i++)
        {
            bool dark = i % 2 == 0;
            Set(modules, reserved, i, 6, dark);
            Set(modules, reserved, 6, i, dark);
        }
        int[] align = Alignment[version];
        for (int i = 0; i < align.Length; i++)
        {
            for (int j = 0; j < align.Length; j++)
            {
                int x = align[i];
                int y = align[j];
                if (reserved[x, y])
                    continue;
                DrawAlignment(modules, reserved, x, y);
            }
        }
        Set(modules, reserved, 8, size - 8, true);
        for (int i = 0; i < 9; i++)
        {
            reserved[8, i] = true;
            reserved[i, 8] = true;
        }
        for (int i = 0; i < 8; i++)
        {
            reserved[size - 1 - i, 8] = true;
            reserved[8, size - 1 - i] = true;
        }
        if (version >= 7)
        {
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    reserved[size - 11 + j, i] = true;
                    reserved[i, size - 11 + j] = true;
                }
            }
        }
    }

    static void DrawFinder(bool[,] modules, bool[,] reserved, int left, int top)
    {
        int size = modules.GetLength(0);
        for (int y = -1; y <= 7; y++)
        {
            for (int x = -1; x <= 7; x++)
            {
                int xx = left + x;
                int yy = top + y;
                if (xx < 0 || yy < 0 || xx >= size || yy >= size)
                    continue;
                bool dark = x >= 0 && x <= 6 && y >= 0 && y <= 6
                    && (x == 0 || x == 6 || y == 0 || y == 6 || (x >= 2 && x <= 4 && y >= 2 && y <= 4));
                Set(modules, reserved, xx, yy, dark);
            }
        }
    }

    static void DrawAlignment(bool[,] modules, bool[,] reserved, int cx, int cy)
    {
        for (int y = -2; y <= 2; y++)
        {
            for (int x = -2; x <= 2; x++)
            {
                bool dark = Math.Max(Math.Abs(x), Math.Abs(y)) != 1;
                Set(modules, reserved, cx + x, cy + y, dark);
            }
        }
    }

    static void DrawData(bool[,] modules, bool[,] reserved, byte[] data)
    {
        int size = modules.GetLength(0);
        int bit = 0;
        int total = data.Length * 8;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6)
                right = 5;
            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int y = upward ? size - 1 - vert : vert;
                    if (reserved[x, y] || bit >= total)
                        continue;
                    int value = (data[bit >> 3] >> (7 - (bit & 7))) & 1;
                    modules[x, y] = value != 0;
                    bit++;
                }
            }
        }
    }

    static void ApplyMask(bool[,] modules, bool[,] reserved, int mask)
    {
        int size = modules.GetLength(0);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (reserved[x, y])
                    continue;
                if (MaskBit(mask, x, y))
                    modules[x, y] = !modules[x, y];
            }
        }
    }

    static bool MaskBit(int mask, int x, int y)
    {
        switch (mask)
        {
            case 0: return (x + y) % 2 == 0;
            case 1: return y % 2 == 0;
            case 2: return x % 3 == 0;
            case 3: return (x + y) % 3 == 0;
            case 4: return (x / 3 + y / 2) % 2 == 0;
            case 5: return x * y % 2 + x * y % 3 == 0;
            case 6: return (x * y % 2 + x * y % 3) % 2 == 0;
            default: return ((x + y) % 2 + x * y % 3) % 2 == 0;
        }
    }

    static void DrawFormat(bool[,] modules, bool[,] reserved, int mask)
    {
        int size = modules.GetLength(0);
        int data = (0 << 3) | mask; // ECC M = 00
        int bits = data << 10;
        int generator = 0x537;
        for (int i = 14; i >= 10; i--)
        {
            if (((bits >> i) & 1) != 0)
                bits ^= generator << (i - 10);
        }
        bits = ((data << 10) | bits) ^ 0x5412;
        for (int i = 0; i <= 5; i++)
            Set(modules, reserved, 8, i, GetBit(bits, i));
        Set(modules, reserved, 8, 7, GetBit(bits, 6));
        Set(modules, reserved, 8, 8, GetBit(bits, 7));
        Set(modules, reserved, 7, 8, GetBit(bits, 8));
        for (int i = 9; i < 15; i++)
            Set(modules, reserved, 14 - i, 8, GetBit(bits, i));
        for (int i = 0; i < 8; i++)
            Set(modules, reserved, size - 1 - i, 8, GetBit(bits, i));
        for (int i = 8; i < 15; i++)
            Set(modules, reserved, 8, size - 15 + i, GetBit(bits, i));
        Set(modules, reserved, 8, size - 8, true);
    }

    static void DrawVersion(bool[,] modules, bool[,] reserved, int version)
    {
        int size = modules.GetLength(0);
        int bits = version << 12;
        int generator = 0x1F25;
        for (int i = 17; i >= 12; i--)
        {
            if (((bits >> i) & 1) != 0)
                bits ^= generator << (i - 12);
        }
        bits |= version << 12;
        for (int i = 0; i < 18; i++)
        {
            bool dark = GetBit(bits, i);
            int a = size - 11 + i % 3;
            int b = i / 3;
            Set(modules, reserved, a, b, dark);
            Set(modules, reserved, b, a, dark);
        }
    }

    static bool GetBit(int value, int index)
    {
        return ((value >> index) & 1) != 0;
    }

    static int Penalty(bool[,] modules)
    {
        int size = modules.GetLength(0);
        int score = 0;
        for (int y = 0; y < size; y++)
            score += LinePenalty(modules, size, y, true);
        for (int x = 0; x < size; x++)
            score += LinePenalty(modules, size, x, false);
        for (int y = 0; y < size - 1; y++)
        {
            for (int x = 0; x < size - 1; x++)
            {
                bool color = modules[x, y];
                if (color == modules[x + 1, y] && color == modules[x, y + 1] && color == modules[x + 1, y + 1])
                    score += 3;
            }
        }
        int dark = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (modules[x, y])
                    dark++;
            }
        }
        int total = size * size;
        int percent = dark * 100 / total;
        int delta = Math.Abs(percent - 50) / 5;
        score += delta * 10;
        return score;
    }

    static int LinePenalty(bool[,] modules, int size, int fixedIndex, bool horizontal)
    {
        int score = 0;
        int run = 1;
        bool prev = horizontal ? modules[0, fixedIndex] : modules[fixedIndex, 0];
        for (int i = 1; i < size; i++)
        {
            bool color = horizontal ? modules[i, fixedIndex] : modules[fixedIndex, i];
            if (color == prev)
            {
                run++;
            }
            else
            {
                if (run >= 5)
                    score += 3 + (run - 5);
                run = 1;
                prev = color;
            }
        }
        if (run >= 5)
            score += 3 + (run - 5);

        int[] pattern = new int[size];
        for (int i = 0; i < size; i++)
            pattern[i] = (horizontal ? modules[i, fixedIndex] : modules[fixedIndex, i]) ? 1 : 0;
        for (int i = 0; i <= size - 7; i++)
        {
            if (pattern[i] == 1 && pattern[i + 1] == 0 && pattern[i + 2] == 1 && pattern[i + 3] == 1
                && pattern[i + 4] == 1 && pattern[i + 5] == 0 && pattern[i + 6] == 1)
            {
                bool left = i >= 4 && pattern[i - 1] == 0 && pattern[i - 2] == 0 && pattern[i - 3] == 0 && pattern[i - 4] == 0;
                bool right = i + 10 < size && pattern[i + 7] == 0 && pattern[i + 8] == 0 && pattern[i + 9] == 0 && pattern[i + 10] == 0;
                if (left || right)
                    score += 40;
            }
        }
        return score;
    }

    static void Set(bool[,] modules, bool[,] reserved, int x, int y, bool dark)
    {
        modules[x, y] = dark;
        reserved[x, y] = true;
    }
}
