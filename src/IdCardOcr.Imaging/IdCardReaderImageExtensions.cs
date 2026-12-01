using Sdcb.SimdCodecs;
using Sdcb.SimdCodecs.Abstractions;

namespace IdCardOcr;

/// <summary>Decode-and-read helpers (JPEG, PNG, WebP, BMP, TIFF, ...) built on Sdcb.SimdCodecs.</summary>
public static class IdCardReaderImageExtensions
{
    /// <summary>Decodes an encoded image (applying EXIF orientation) and reads it.</summary>
    /// <exception cref="NotSupportedException">The bytes are not a supported image format.</exception>
    /// <exception cref="InvalidDataException">The image is corrupt.</exception>
    public static IdCardOcrResult ReadImage(this IdCardReader reader, ReadOnlySpan<byte> encodedImage)
    {
        ArgumentNullException.ThrowIfNull(reader);
        using var image = ImageCodecs.Decode(encodedImage, PixelFormat.Bgr24, new DecodeOptions { ApplyOrientation = true });
        return reader.Read(image.Pixels, image.Width, image.Height, image.Stride, IdCardPixelFormat.Bgr24);
    }

    /// <summary>Reads an image file from disk.</summary>
    public static IdCardOcrResult ReadFile(this IdCardReader reader, string path) =>
        reader.ReadImage(File.ReadAllBytes(path));

    /// <summary>Reads an image file from disk asynchronously (I/O only; OCR runs synchronously on the caller).</summary>
    public static async Task<IdCardOcrResult> ReadFileAsync(this IdCardReader reader, string path,
        CancellationToken cancellationToken = default)
    {
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return reader.ReadImage(bytes);
    }
}
