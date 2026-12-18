using Microsoft.AspNetCore.Http;

namespace chatApi.Service;

/// <summary>Basic file signature validation; not a substitute for malware scanning.</summary>
public static class AttachmentValidation
{
    public const long MaxBytes = 10 * 1024 * 1024;

    public static async Task<bool> IsAllowedAsync(IFormFile file, bool allowPdf, CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0 || file.Length > MaxBytes) return false;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        int n = 0;
        while (n < header.Length)
        {
            int read = await stream.ReadAsync(header.AsMemory(n), cancellationToken);
            if (read == 0) break;
            n += read;
        }
        return Matches(extension, header.AsSpan(0, n), allowPdf);
    }

    private static bool Matches(string extension, ReadOnlySpan<byte> header, bool allowPdf) =>
        extension switch
        {
            ".jpg" or ".jpeg" => header.StartsWith(new byte[] { 0xff, 0xd8, 0xff }),
            ".png" => header.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            ".gif" => header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8),
            ".webp" => header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8),
            ".pdf" => allowPdf && header.StartsWith("%PDF-"u8),
            _ => false
        };
}
