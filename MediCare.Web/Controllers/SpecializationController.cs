using MediCare.Services.DTOs.Specializations;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SpecializationController : Controller
    {
        private readonly ISpecializationService _specializationService;

        public SpecializationController(ISpecializationService specializationService)
        {
            _specializationService = specializationService;
        }

        // GET: /Specialization
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var result = await _specializationService.GetAllAsync();
            return View(result.Data);
        }

        // GET: /Specialization/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Specialization/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSpecializationDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _specializationService.CreateAsync(dto);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(dto);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        // GET: /Specialization/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _specializationService.GetByIdAsync(id);
            if (!result.IsSuccess || result.Data == null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            var updateDto = new UpdateSpecializationDto
            {
                SpecializationId = result.Data.SpecializationId,
                Name = result.Data.Name,
                Description = result.Data.Description,
                IsActive = result.Data.IsActive
            };

            return View(updateDto);
        }

        // POST: /Specialization/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateSpecializationDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var result = await _specializationService.UpdateAsync(dto);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(dto);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        // POST: /Specialization/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _specializationService.DeleteAsync(id);
            if (!result.IsSuccess)
                TempData["Error"] = result.Message;
            else
                TempData["Success"] = result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}