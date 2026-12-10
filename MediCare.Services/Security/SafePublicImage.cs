using MediCare.Services.Exceptions;
using Microsoft.AspNetCore.Http;
namespace MediCare.Services.Security;
public static class SafePublicImage
{
    public static async Task<string> SaveAsync(IFormFile file, string webRoot, string folder)
    {
        if (file.Length <= 0 || file.Length > 5 * 1024 * 1024) throw new BadRequestException("Image must be between 1 byte and 5 MB.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        byte[] signature = ext switch
        {
            ".jpg" or ".jpeg" => new byte[] { 0xff, 0xd8, 0xff },
            ".png" => new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a },
            _ => throw new BadRequestException("Only PNG and JPEG images are accepted.")
        };
        await using (var input = file.OpenReadStream())
        {
            var bytes = new byte[signature.Length];
            if (await input.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false) != bytes.Length || !bytes.SequenceEqual(signature))
                throw new BadRequestException("Invalid image content.");
        }
        var directory = Path.Combine(webRoot, folder);
        Directory.CreateDirectory(directory);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using var target = new FileStream(Path.Combine(directory, name), FileMode.CreateNew);
        await file.CopyToAsync(target);
        return $"/{folder}/{name}";
    }
}
