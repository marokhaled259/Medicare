
using System.Globalization;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Dashboard;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminDashboardService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // ========================
        // General Statistics
        // ========================

        public async Task<ServiceResult<AdminDashboardDto>>
            GetStatisticsAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<AdminDashboardDto>
                    .Failure("Access denied.");

            var today = GetEgyptToday();

            var monthStart = new DateOnly(
                today.Year, today.Month, 1);

            var nextMonth = monthStart.AddMonths(1);

            var appointments = _unitOfWork
                .Repository<Appointment>().Query();

            var doctors = _unitOfWork
                .Repository<Doctor>().Query();

            var patients = _unitOfWork
                .Repository<Patient>().Query();

            var specializations = _unitOfWork
                .Repository<Specialization>().Query();

            var settings = await _unitOfWork
                .Repository<ClinicSetting>()
                .GetByIdAsync(1);

            if (settings == null)
                return ServiceResult<AdminDashboardDto>
                    .Failure("Clinic settings not found.");

            var counts = await GetStatusCountsAsync();

            int totalAppointments = counts.Values.Sum();

            int completed = counts.GetValueOrDefault(
                AppointmentStatus.Completed);

            int cancelled = counts.GetValueOrDefault(
                AppointmentStatus.Cancelled);

            int noShow = counts.GetValueOrDefault(
                AppointmentStatus.NoShow);

            var completedAppointments = appointments
                .Where(a =>
                    a.Status == AppointmentStatus.Completed);

            var dto = new AdminDashboardDto
            {
                // User Statistics

                TotalUsers = await _userManager.Users
                    .CountAsync(),

                ActiveUsers = await _userManager.Users
                    .CountAsync(u => u.IsActive),

                TotalPatients = await patients.CountAsync(),

                TotalDoctors = await doctors.CountAsync(),

                ActiveDoctors = await doctors.CountAsync(d =>
                    d.IsActive &&
                    d.User.IsActive &&
                    d.ApprovalStatus ==
                        DoctorApprovalStatus.Approved),

                PendingDoctors = await doctors.CountAsync(d =>
                    d.ApprovalStatus ==
                        DoctorApprovalStatus.Pending),

                TotalSpecializations =
                    await specializations.CountAsync(),

                // Appointment Statistics

                TotalAppointments = totalAppointments,

                TodayAppointments =
                    await appointments.CountAsync(a =>
                        a.AppointmentDate == today),

                PendingAppointments = counts.GetValueOrDefault(
                    AppointmentStatus.Pending),

                ConfirmedAppointments = counts.GetValueOrDefault(
                    AppointmentStatus.Confirmed),

                RejectedAppointments = counts.GetValueOrDefault(
                    AppointmentStatus.Rejected),

                CancelledAppointments = cancelled,

                InProgressAppointments = counts.GetValueOrDefault(
                    AppointmentStatus.InProgress),

                CompletedAppointments = completed,

                NoShowAppointments = noShow,

                // Revenue Statistics

                TotalRevenue = await completedAppointments
                    .SumAsync(a =>
                        (decimal?)a.ConsultationFee) ?? 0m,

                TodayRevenue = await completedAppointments
                    .Where(a => a.AppointmentDate == today)
                    .SumAsync(a =>
                        (decimal?)a.ConsultationFee) ?? 0m,

                MonthlyRevenue = await completedAppointments
                    .Where(a =>
                        a.AppointmentDate >= monthStart &&
                        a.AppointmentDate < nextMonth)
                    .SumAsync(a =>
                        (decimal?)a.ConsultationFee) ?? 0m,

                Currency = settings.Currency,

                // Performance Statistics

                CompletionRate =
                    CalculateRate(completed, totalAppointments),

                CancellationRate =
                    CalculateRate(cancelled, totalAppointments),

                NoShowRate =
                    CalculateRate(noShow, totalAppointments),

                GeneratedAt = DateTime.UtcNow
            };

            return ServiceResult<AdminDashboardDto>
                .Success(dto);
        }

        // ========================
        // Monthly Appointments
        // ========================

        public async Task<ServiceResult<DashboardChartDto>>
            GetMonthlyAppointmentsAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<DashboardChartDto>
                    .Failure("Access denied.");

            return ServiceResult<DashboardChartDto>.Success(
                await BuildMonthlyChartAsync(false));
        }

        // ========================
        // Monthly Revenue
        // ========================

        public async Task<ServiceResult<DashboardChartDto>>
            GetMonthlyRevenueAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<DashboardChartDto>
                    .Failure("Access denied.");

            return ServiceResult<DashboardChartDto>.Success(
                await BuildMonthlyChartAsync(true));
        }

        // ========================
        // Appointments By Status
        // ========================

        public async Task<ServiceResult<DashboardChartDto>>
            GetAppointmentsByStatusAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<DashboardChartDto>
                    .Failure("Access denied.");

            var counts = await GetStatusCountsAsync();

            var chart = new DashboardChartDto();

            foreach (var status in
                Enum.GetValues<AppointmentStatus>())
            {
                chart.Labels.Add(status.ToString());

                chart.Values.Add(
                    counts.GetValueOrDefault(status));
            }

            return ServiceResult<DashboardChartDto>
                .Success(chart);
        }

        // ========================
        // Appointments By Specialization
        // ========================

        public async Task<ServiceResult<DashboardChartDto>>
            GetAppointmentsBySpecializationAsync(string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<DashboardChartDto>
                    .Failure("Access denied.");

            var data = await _unitOfWork
                .Repository<Appointment>()
                .Query()
                .GroupBy(a => a.Doctor.Specialization.Name)
                .Select(g => new
                {
                    Name = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .ToListAsync();

            var chart = new DashboardChartDto
            {
                Labels = data.Select(x => x.Name).ToList(),

                Values = data.Select(x =>
                    (decimal)x.Count).ToList()
            };

            return ServiceResult<DashboardChartDto>
                .Success(chart);
        }

        // ========================
        // Monthly Chart Helper
        // ========================

        private async Task<DashboardChartDto>
            BuildMonthlyChartAsync(bool revenue)
        {
            var today = GetEgyptToday();

            var currentMonth = new DateOnly(
                today.Year, today.Month, 1);

            var firstMonth = currentMonth.AddMonths(-5);

            var endDate = currentMonth.AddMonths(1);

            var query = _unitOfWork
                .Repository<Appointment>()
                .Query()
                .Where(a =>
                    a.AppointmentDate >= firstMonth &&
                    a.AppointmentDate < endDate);

            if (revenue)
            {
                query = query.Where(a =>
                    a.Status == AppointmentStatus.Completed);
            }

            var data = await query
                .GroupBy(a => new
                {
                    a.AppointmentDate.Year,
                    a.AppointmentDate.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Count = g.Count(),
                    Revenue = g.Sum(a => a.ConsultationFee)
                })
                .ToListAsync();

            var chart = new DashboardChartDto();

            for (int i = 0; i < 6; i++)
            {
                var month = firstMonth.AddMonths(i);

                var item = data.FirstOrDefault(x =>
                    x.Year == month.Year &&
                    x.Month == month.Month);

                chart.Labels.Add(
                    month.ToString(
                        "MMM yyyy",
                        CultureInfo.InvariantCulture));

                chart.Values.Add(
                    item == null
                        ? 0m
                        : revenue
                            ? item.Revenue
                            : (decimal)item.Count);
            }

            return chart;
        }

        // ========================
        // Status Counts Helper
        // ========================

        private async Task<Dictionary<AppointmentStatus, int>>
            GetStatusCountsAsync()
        {
            return await _unitOfWork
                .Repository<Appointment>()
                .Query()
                .GroupBy(a => a.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.Status,
                    x => x.Count);
        }

        // ========================
        // Authorization Helper
        // ========================

        private async Task<bool> IsAuthorizedAdminAsync(
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return false;

            var user = await _userManager
                .FindByIdAsync(userId);

            if (user == null || !user.IsActive)
                return false;

            return await _userManager
                .IsInRoleAsync(user, "Admin");
        }

        // ========================
        // Percentage Helper
        // ========================

        private static decimal CalculateRate(
            int count, int total)
        {
            if (total == 0)
                return 0m;

            return Math.Round(
                (decimal)count / total * 100m, 2);
        }

        // ========================
        // Egypt Time Helper
        // ========================

        private static DateOnly GetEgyptToday()
        {
            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            return DateOnly.FromDateTime(now);
        }
    }
}
