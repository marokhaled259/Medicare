using System.Security.Claims;
using MediCare.Data.Context;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace MediCare.Web.Controllers;
[ApiController, Route("api/certificates")]
[Authorize(Roles = "Doctor,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CertificateDownloadController(ApplicationDbContext db, IFileService files, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var cert = await db.DoctorCertificates.AsNoTracking().Include(c => c.Doctor)
            .FirstOrDefaultAsync(c => c.CertificateId == id, ct);
        if (cert == null || (!User.IsInRole("Admin") && (uid == null || cert.Doctor.UserId != uid))) return NotFound();
        var ext = Path.GetExtension(cert.FilePath).ToLowerInvariant();
        var contentType = ext switch { ".pdf" => "application/pdf", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", _ => null };
        if (contentType == null) return NotFound();
        Stream stream;
        const string prefix = "/uploads/doctors/certificates/";
        if (cert.FilePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            // Compatibility with existing database rows; old public URL is blocked in Program.cs.
            var name = cert.FilePath[prefix.Length..];
            if (name != Path.GetFileName(name) || name.Contains('\\') || name.Contains('/')) return NotFound();
            var path = Path.Combine(env.WebRootPath, "uploads", "doctors", "certificates", name);
            if (!System.IO.File.Exists(path)) return NotFound();
            stream = System.IO.File.OpenRead(path);
        }
        else stream = files.OpenRead(cert.FilePath);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, contentType, $"certificate-{id}{ext}");
    }
}
