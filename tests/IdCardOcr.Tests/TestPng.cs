#if !NET10_0_OR_GREATER
using System.Buffers.Binary;
using System.IO.Compression;

namespace IdCardOcr.Tests;

/// <summary>
/// Minimal PNG reader for the net8.0 test run, where IdCardOcr.Imaging is unavailable.
/// Handles exactly what tests/data uses: 8-bit truecolor (RGB/RGBA), non-interlaced.
/// </summary>
internal static class TestPng
{
    public static (byte[] bgr, int w, int h) DecodeBgr24(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int w = 0, h = 0, channels = 0;
        using var idat = new MemoryStream();
        for (int pos = 8; pos < file.Length;)
        {
            int len = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(pos));
            string type = System.Text.Encoding.ASCII.GetString(file, pos + 4, 4);
            ReadOnlySpan<byte> data = file.AsSpan(pos + 8, len);
            if (type == "IHDR")
            {
                w = BinaryPrimitives.ReadInt32BigEndian(data);
                h = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                if (data[8] != 8 || data[12] != 0) throw new NotSupportedException("Only 8-bit non-interlaced PNG.");
                channels = data[9] switch { 2 => 3, 6 => 4, _ => throw new NotSupportedException($"PNG color type {data[9]}.") };
            }
            else if (type == "IDAT") idat.Write(data);
            else if (type == "IEND") break;
            pos += 12 + len;
        }

        int stride = w * channels;
        byte[] raw = new byte[h * (stride + 1)];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress)) z.ReadExactly(raw);

        byte[] cur = new byte[stride], prev = new byte[stride];
        byte[] bgr = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
        {
            int filter = raw[y * (stride + 1)];
            raw.AsSpan(y * (stride + 1) + 1, stride).CopyTo(cur);
            for (int i = 0; i < stride; i++)
            {
                int a = i >= channels ? cur[i - channels] : 0, b = prev[i], c = i >= channels ? prev[i - channels] : 0;
                cur[i] += filter switch
                {
                    0 => 0,
                    1 => (byte)a,
                    2 => (byte)b,
                    3 => (byte)((a + b) / 2),
                    4 => Paeth(a, b, c),
                    _ => throw new InvalidDataException($"PNG filter {filter}."),
                };
            }
            for (int x = 0; x < w; x++)
            {
                int s = x * channels, d = (y * w + x) * 3;
                bgr[d] = cur[s + 2]; bgr[d + 1] = cur[s + 1]; bgr[d + 2] = cur[s];
            }
            (cur, prev) = (prev, cur);
        }
        return (bgr, w, h);
    }

    private static byte Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
    }
}
#endif
