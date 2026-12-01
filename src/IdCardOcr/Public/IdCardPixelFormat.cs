namespace IdCardOcr;

/// <summary>Interleaved 8-bit pixel layout of the input image.</summary>
public enum IdCardPixelFormat
{
    /// <summary>3 bytes per pixel: B, G, R (OpenCV / GDI+ 24bpp).</summary>
    Bgr24 = 0,
    /// <summary>3 bytes per pixel: R, G, B.</summary>
    Rgb24 = 1,
    /// <summary>4 bytes per pixel: B, G, R, A (alpha ignored).</summary>
    Bgra32 = 2,
    /// <summary>4 bytes per pixel: R, G, B, A (alpha ignored).</summary>
    Rgba32 = 3,
}
