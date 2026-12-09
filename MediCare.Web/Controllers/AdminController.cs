using System.Security.Claims;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IUnitOfWork _uow;
    public AdminController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var doctors = (await _uow.Repository<Doctor>().GetAllAsync()).ToList();
        var branches = (await _uow.Repository<Branch>().GetAllAsync()).ToList();

        return View(new AdminDashboardViewModel
        {
            Patients = (await _uow.Repository<Patient>().GetAllAsync()).Count(),
            Doctors = doctors.Count(d => d.IsActive),
            PendingDoctors = doctors.Count(d => d.ApprovalStatus == DoctorApprovalStatus.Pending),
            TodayAppointments = (await _uow.Repository<Appointment>().FindAsync(a => a.AppointmentDate == today)).Count(),
            OpenBranches = branches.Count(b => b.IsActive),
            ClosedBranches = branches.Count(b => !b.IsActive)
        });
    }

    public async Task<IActionResult> Doctors()
    {
        var docs = (await _uow.Repository<Doctor>().GetAllAsync()).OrderBy(d => d.DoctorId).ToList();
        var names = await Names(docs.Select(d => d.UserId));
        var specs = (await _uow.Repository<Specialization>().GetAllAsync()).ToDictionary(s => s.SpecializationId, s => s.Name);

        var rows = docs.Select(d =>
        {
            var actions = new List<AdminAction>();
            if (d.ApprovalStatus != DoctorApprovalStatus.Approved)
                actions.Add(new AdminAction("Approve", "doc-approve", d.DoctorId));
            if (d.ApprovalStatus == DoctorApprovalStatus.Pending)
                actions.Add(new AdminAction("Reject", "doc-reject", d.DoctorId, true, "ad-danger"));
            if (d.ApprovalStatus == DoctorApprovalStatus.Approved)
                actions.Add(d.IsActive
                    ? new AdminAction("Suspend", "doc-toggle", d.DoctorId, false, "ad-ghost")
                    : new AdminAction("Activate", "doc-toggle", d.DoctorId));

            var status = d.ApprovalStatus == DoctorApprovalStatus.Approved
                ? (d.IsActive ? "Active" : "Suspended")
                : d.ApprovalStatus.ToString();
            var availability = d.ApprovalStatus == DoctorApprovalStatus.Approved && d.IsActive
                ? (d.IsAvailable ? "Available" : "Away")
                : "-";

            return new AdminRow(new[]
            {
                names.GetValueOrDefault(d.UserId, "Doctor"),
                specs.GetValueOrDefault(d.SpecializationId, ""),
                d.City,
                status,
                availability
            }, actions);
        }).ToList();

        return View("List", new AdminListViewModel("Doctors", new[] { "Name", "Specialization", "City", "Status", "Availability" }, rows));
    }

    public async Task<IActionResult> Patients()
    {
        var pats = (await _uow.Repository<Patient>().GetAllAsync()).OrderBy(p => p.PatientId).ToList();
        var ids = pats.Select(p => p.UserId).ToList();
        var users = (await _uow.Repository<ApplicationUser>().FindAsync(u => ids.Contains(u.Id))).ToDictionary(u => u.Id);

        var rows = pats.Select(p =>
        {
            users.TryGetValue(p.UserId, out var u);
            var on = u?.IsActive ?? false;
            return new AdminRow(
                new[] { u?.FullName ?? "Patient", u?.Email ?? "", on ? "Active" : "Suspended" },
                new List<AdminAction>
                {
                    on ? new AdminAction("Suspend", "pat-toggle", p.PatientId, false, "ad-ghost")
                       : new AdminAction("Activate", "pat-toggle", p.PatientId)
                });
        }).ToList();

        return View("List", new AdminListViewModel("Patients", new[] { "Name", "Email", "Status" }, rows));
    }

    public async Task<IActionResult> Branches()
    {
        var branches = (await _uow.Repository<Branch>().GetAllAsync()).OrderBy(b => b.Name).ToList();

        var rows = branches.Select(b => new AdminRow(
            new[]
            {
                b.Name,
                b.City,
                b.Is24Hours ? "24 hours" : $"{b.OpeningTime?.ToString("HH:mm")} - {b.ClosingTime?.ToString("HH:mm")}",
                b.IsActive ? "Open" : "Closed"
            },
            new List<AdminAction>
            {
                b.IsActive ? new AdminAction("Close", "br-toggle", b.BranchId, false, "ad-ghost")
                           : new AdminAction("Open", "br-toggle", b.BranchId)
            })).ToList();

        return View("List", new AdminListViewModel("Branches", new[] { "Name", "City", "Hours", "Status" }, rows));
    }

    public async Task<IActionResult> Appointments()
    {
        var appts = (await _uow.Repository<Appointment>().GetAllAsync())
            .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.StartTime).Take(200).ToList();
        var docs = (await _uow.Repository<Doctor>().GetAllAsync()).ToDictionary(d => d.DoctorId, d => d.UserId);
        var pats = (await _uow.Repository<Patient>().GetAllAsync()).ToDictionary(p => p.PatientId, p => p.UserId);
        var names = await Names(docs.Values.Concat(pats.Values));

        string N(Dictionary<int, string> map, int id) =>
            map.TryGetValue(id, out var uid) ? names.GetValueOrDefault(uid, "") : "";

        var rows = appts.Select(a => new AdminRow(new[]
        {
            a.AppointmentDate.ToString("yyyy-MM-dd"),
            a.StartTime.ToString("HH:mm"),
            N(docs, a.DoctorId),
            N(pats, a.PatientId),
            a.Status.ToString()
        }, new List<AdminAction>())).ToList();

        return View("List", new AdminListViewModel("Appointments", new[] { "Date", "Time", "Doctor", "Patient", "Status" }, rows));
    }

    public async Task<IActionResult> Specializations()
    {
        var specs = (await _uow.Repository<Specialization>().GetAllAsync()).OrderBy(s => s.Name).ToList();

        var rows = specs.Select(s => new AdminRow(
            new[] { s.Name, s.IsActive ? "Active" : "Inactive" },
            new List<AdminAction>
            {
                s.IsActive ? new AdminAction("Deactivate", "sp-toggle", s.SpecializationId, false, "ad-ghost")
                           : new AdminAction("Activate", "sp-toggle", s.SpecializationId)
            })).ToList();

        return View("List", new AdminListViewModel("Specializations", new[] { "Name", "Status" }, rows));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Do(string op, int id, string? reason)
    {
        if (op.StartsWith("doc-"))
        {
            var repo = _uow.Repository<Doctor>();
            var d = await repo.GetByIdAsync(id);
            if (d != null)
            {
                if (op == "doc-approve")
                {
                    d.ApprovalStatus = DoctorApprovalStatus.Approved;
                    d.IsActive = true;
                    d.ApprovedBy = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    d.ApprovedAt = DateTime.UtcNow;
                    d.RejectionReason = null;
                }
                else if (op == "doc-reject")
                {
                    d.ApprovalStatus = DoctorApprovalStatus.Rejected;
                    d.IsActive = false;
                    d.RejectionReason = reason;
                }
                else d.IsActive = !d.IsActive;
                d.UpdatedAt = DateTime.UtcNow;
                repo.Update(d);
            }
        }
        else if (op == "pat-toggle")
        {
            var p = await _uow.Repository<Patient>().GetByIdAsync(id);
            var u = p == null ? null : await _uow.Repository<ApplicationUser>().FirstOrDefaultAsync(x => x.Id == p.UserId);
            if (u != null)
            {
                u.IsActive = !u.IsActive;
                _uow.Repository<ApplicationUser>().Update(u);
            }
        }
        else if (op == "br-toggle")
        {
            var repo = _uow.Repository<Branch>();
            var b = await repo.GetByIdAsync(id);
            if (b != null)
            {
                b.IsActive = !b.IsActive;
                b.UpdatedAt = DateTime.UtcNow;
                repo.Update(b);
            }
        }
        else if (op == "sp-toggle")
        {
            var repo = _uow.Repository<Specialization>();
            var s = await repo.GetByIdAsync(id);
            if (s != null)
            {
                s.IsActive = !s.IsActive;
                repo.Update(s);
            }
        }

        await _uow.SaveChangesAsync();

        return RedirectToAction(op.StartsWith("doc-") ? nameof(Doctors)
            : op.StartsWith("pat-") ? nameof(Patients)
            : op.StartsWith("br-") ? nameof(Branches)
            : nameof(Specializations));
    }

    private async Task<Dictionary<string, string>> Names(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return (await _uow.Repository<ApplicationUser>().FindAsync(u => ids.Contains(u.Id)))
            .ToDictionary(u => u.Id, u => u.FullName ?? "");
    }
}
