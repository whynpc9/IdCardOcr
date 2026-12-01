using System.Drawing;

namespace IdCardOcr;

/// <summary>Quarter-turn rotations of interleaved 8-bit images and the matching point mapping.</summary>
internal static class ImageRotation
{
    /// <summary>
    /// Copies <paramref name="src"/> rotated clockwise by <paramref name="degrees"/> (90, 180 or 270)
    /// into a tightly packed buffer. 90/270 swap width and height.
    /// </summary>
    public static (byte[] Pixels, int Width, int Height) RotateClockwise(ReadOnlySpan<byte> src, int width, int height,
        int stride, int bpp, int degrees)
    {
        bool swap = degrees is 90 or 270;
        int dw = swap ? height : width, dh = swap ? width : height;
        int dstRow = dw * bpp;
        byte[] dst = new byte[checked(dstRow * dh)];
        for (int y = 0; y < height; y++)
        {
            ReadOnlySpan<byte> row = src.Slice(y * stride, width * bpp);
            for (int x = 0; x < width; x++)
            {
                (int dx, int dy) = degrees switch
                {
                    90 => (height - 1 - y, x),
                    180 => (width - 1 - x, height - 1 - y),
                    270 => (y, width - 1 - x),
                    _ => throw new ArgumentOutOfRangeException(nameof(degrees)),
                };
                row.Slice(x * bpp, bpp).CopyTo(dst.AsSpan(dy * dstRow + dx * bpp, bpp));
            }
        }
        return (dst, dw, dh);
    }

    /// <summary>
    /// Maps a point of the image produced by <see cref="RotateClockwise"/> back into the source image
    /// (<paramref name="width"/> × <paramref name="height"/> are the source dimensions).
    /// </summary>
    public static PointF MapBack(PointF p, int width, int height, int degrees) => degrees switch
    {
        0 => p,
        90 => new PointF(p.Y, height - p.X),
        180 => new PointF(width - p.X, height - p.Y),
        270 => new PointF(width - p.Y, p.X),
        _ => throw new ArgumentOutOfRangeException(nameof(degrees)),
    };
}
