using MediCare.Services;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = Roles.Patient)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MyPrescriptionsController(IPrescriptionService prescriptions) : Controller
{
    public async Task<IActionResult> Index() => View(await prescriptions.GetMyHistoryAsync(User.ToContext()));

    public async Task<IActionResult> Details(int id)
    {
        try { return View(await prescriptions.GetByIdAsync(id, User.ToContext())); }
        catch (NotFoundException) { return NotFound(); }
        catch (ForbiddenException) { return NotFound(); }
    }

    [HttpGet]
    public async Task<IActionResult> Pdf(int id)
    {
        try
        {
            var (content, fileName) = await prescriptions.ExportPdfAsync(id, User.ToContext());
            return File(content, "application/pdf", fileName);
        }
        catch (NotFoundException) { return NotFound(); }
        catch (ForbiddenException) { return NotFound(); }
    }
}