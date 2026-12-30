using System;
using System.IO;
using System.IO.Compression;

// PNG を実際に展開できるか見る。ヘッダーだけでは受け取らない。
public static class PiquaPng
{
    public static bool TryDecode(byte[] png, int expectedSize)
    {
        if (png == null || png.Length < 33 || png.Length > ShareStageRules.MaxPngBytes)
            return false;
        if (png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71 || png[4] != 13 || png[5] != 10 || png[6] != 26 || png[7] != 10)
            return false;
        if (!ShareStageRules.IsSize(expectedSize))
            return false;

        int offset = 8;
        bool sawHeader = false;
        bool sawData = false;
        bool sawEnd = false;
        int width = 0;
        int height = 0;
        int bitDepth = 0;
        int colorType = 0;
        int interlace = 0;
        MemoryStream idat = new MemoryStream();
        try
        {
            while (offset + 12 <= png.Length)
            {
                int length = ReadInt(png, offset);
                if (length < 0 || offset + 12 + length > png.Length)
                    return false;
                string type = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);
                int data = offset + 8;
                if (!sawHeader)
                {
                    if (type != "IHDR" || length != 13)
                        return false;
                    width = ReadInt(png, data);
                    height = ReadInt(png, data + 4);
                    bitDepth = png[data + 8];
                    colorType = png[data + 9];
                    if (png[data + 10] != 0 || png[data + 11] != 0)
                        return false;
                    interlace = png[data + 12];
                    if (width != expectedSize || height != expectedSize)
                        return false;
                    if (width * height > ShareStageRules.MaxPixels)
                        return false;
                    if (!ValidFormat(bitDepth, colorType) || (interlace != 0 && interlace != 1))
                        return false;
                    sawHeader = true;
                }
                else if (type == "IHDR")
                    return false;
                else if (type == "IDAT")
                {
                    idat.Write(png, data, length);
                    sawData = true;
                }
                else if (type == "IEND")
                {
                    if (length != 0)
                        return false;
                    sawEnd = true;
                    offset += 12 + length;
                    break;
                }
                offset += 12 + length;
            }
            if (!sawHeader || !sawData || !sawEnd || offset != png.Length)
                return false;
            byte[] raw = Inflate(idat.ToArray());
            if (raw == null)
                return false;
            int expected = RawSize(width, height, bitDepth, colorType, interlace);
            return expected > 0 && raw.Length == expected;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            idat.Dispose();
        }
    }

    static bool ValidFormat(int bitDepth, int colorType)
    {
        if (colorType == 0)
            return bitDepth == 1 || bitDepth == 2 || bitDepth == 4 || bitDepth == 8 || bitDepth == 16;
        if (colorType == 3)
            return bitDepth == 1 || bitDepth == 2 || bitDepth == 4 || bitDepth == 8;
        if (colorType == 2 || colorType == 4 || colorType == 6)
            return bitDepth == 8 || bitDepth == 16;
        return false;
    }

    static int RawSize(int width, int height, int bitDepth, int colorType, int interlace)
    {
        int channels = colorType == 2 ? 3 : colorType == 4 ? 2 : colorType == 6 ? 4 : 1;
        if (interlace == 0)
            return PassSize(width, height, bitDepth, channels);
        int[] x0 = { 0, 4, 0, 2, 0, 1, 0 };
        int[] y0 = { 0, 0, 4, 0, 2, 0, 1 };
        int[] dx = { 8, 8, 4, 4, 2, 2, 1 };
        int[] dy = { 8, 8, 8, 4, 4, 2, 2 };
        int total = 0;
        for (int pass = 0; pass < 7; pass++)
        {
            int passWidth = width <= x0[pass] ? 0 : (width - x0[pass] + dx[pass] - 1) / dx[pass];
            int passHeight = height <= y0[pass] ? 0 : (height - y0[pass] + dy[pass] - 1) / dy[pass];
            if (passWidth == 0 || passHeight == 0)
                continue;
            int size = PassSize(passWidth, passHeight, bitDepth, channels);
            if (size < 0 || total > int.MaxValue - size)
                return -1;
            total += size;
        }
        return total;
    }

    static int PassSize(int width, int height, int bitDepth, int channels)
    {
        long bits = (long)width * channels * bitDepth;
        long row = (bits + 7) / 8;
        long total = (row + 1) * height;
        if (total <= 0 || total > ShareStageRules.MaxUncompressedBytes)
            return -1;
        return (int)total;
    }

    static byte[] Inflate(byte[] zlib)
    {
        if (zlib == null || zlib.Length < 6)
            return null;
        if ((zlib[0] & 0x0f) != 8)
            return null;
        try
        {
            using (MemoryStream input = new MemoryStream(zlib, 2, zlib.Length - 6, false))
            using (DeflateStream deflate = new DeflateStream(input, CompressionMode.Decompress))
            using (MemoryStream output = new MemoryStream())
            {
                byte[] buffer = new byte[4096];
                int read;
                int total = 0;
                while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += read;
                    if (total > ShareStageRules.MaxUncompressedBytes)
                        return null;
                    output.Write(buffer, 0, read);
                }
                return output.ToArray();
            }
        }
        catch (Exception)
        {
            return null;
        }
    }

    static int ReadInt(byte[] data, int offset)
    {
        return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
    }
}
