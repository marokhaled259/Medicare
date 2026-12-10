using MediCare.Data.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppointmentService = MediCare.Services.Interfaces.IAppointmentService;

namespace MediCare.Web.Controllers;
[ApiController, Route("api/doctors")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DoctorSearchApiController(IDoctorRepository doctors, AppointmentService appointments) : ControllerBase
{
    // Date filter uses the same slot calculation as actual booking.
    [HttpGet("search")]
    public async Task<IActionResult> Search(int? specializationId, string? city, string? searchTerm,
        DateOnly? availableDate, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100 || (long)(page-1)*pageSize > int.MaxValue)
            return BadRequest(new { message = "Invalid pagination." });
        var query = doctors.Bookable();
        if (specializationId.HasValue) query = query.Where(d => d.SpecializationId == specializationId.Value);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(d => d.City.Contains(city));
        if (!string.IsNullOrWhiteSpace(searchTerm)) query = query.Where(d => d.User.FullName.Contains(searchTerm) || d.Specialization.Name.Contains(searchTerm));
        var ordered = query.OrderBy(d => d.DoctorId);
        var projection = ordered.Select(d => new DoctorCard(d.DoctorId, d.User.FullName,
            d.SpecializationId, d.Specialization.Name, d.City, d.ClinicAddress, d.ConsultationFee, d.ProfileImageUrl));
        if (availableDate.HasValue)
        {
            // Bound the expensive slot lookup; ask for narrower filters rather than return incorrect pagination.
            var candidates = await projection.Take(201).ToListAsync(ct);
            if (candidates.Count > 200) return BadRequest(new { message = "Narrow the search by city or specialization." });
            var matching = new List<DoctorCard>();
            foreach (var doctor in candidates)
            {
                var result = await appointments.GetAvailableSlotsAsync(doctor.DoctorId, availableDate.Value);
                if (result.IsSuccess && result.Data != null && result.Data.Any(s => s.IsAvailable)) matching.Add(doctor);
            }
            return Ok(new { items = matching.Skip((page-1)*pageSize).Take(pageSize).ToList(), totalCount = matching.Count, page, pageSize });
        }
        return Ok(new { items = await projection.Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct),
            totalCount = await query.CountAsync(ct), page, pageSize });
    }
    public record DoctorCard(int DoctorId, string FullName, int SpecializationId, string SpecializationName,
        string City, string ClinicAddress, decimal ConsultationFee, string? ProfileImageUrl);
}
