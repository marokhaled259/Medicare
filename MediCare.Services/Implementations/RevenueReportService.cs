
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Reports;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations
{
    public class RevenueReportService : IRevenueReportService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public RevenueReportService(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // ========================
        // Revenue Report
        // ========================

        public async Task<ServiceResult<RevenueReportDto>>
            GetRevenueReportAsync(
                RevenueFilterDto filter,
                string userId)
        {
            if (!await IsAuthorizedAdminAsync(userId))
                return ServiceResult<RevenueReportDto>
                    .Failure("Access denied.");

            if (filter == null)
                return ServiceResult<RevenueReportDto>
                    .Failure("Report filters are required.");

            var errors = new List<ValidationResult>();

            if (!Validator.TryValidateObject(
                filter,
                new ValidationContext(filter),
                errors,
                true))
            {
                return ServiceResult<RevenueReportDto>.Failure(
                    "Invalid report filters.",
                    errors.Select(e =>
                        e.ErrorMessage ?? "Invalid value."));
            }

            var fromDate = filter.FromDate!.Value;
            var toDate = filter.ToDate!.Value;

            if (fromDate > toDate)
                return ServiceResult<RevenueReportDto>
                    .Failure("Invalid date range.");

            if (toDate.DayNumber - fromDate.DayNumber > 365)
                return ServiceResult<RevenueReportDto>
                    .Failure("Report period cannot exceed 366 days.");

            var settings = await _unitOfWork
                .Repository<ClinicSetting>()
                .GetByIdAsync(1);

            if (settings == null)
                return ServiceResult<RevenueReportDto>
                    .Failure("Clinic settings not found.");

            // Completed Appointments Only

            var query = _unitOfWork
                .Repository<Appointment>()
                .Query()
                .Where(a =>
                    a.Status == AppointmentStatus.Completed &&
                    a.AppointmentDate >= fromDate &&
                    a.AppointmentDate <= toDate);

            // Apply Filters

            if (filter.DoctorId.HasValue)
                query = query.Where(a =>
                    a.DoctorId == filter.DoctorId.Value);

            if (filter.SpecializationId.HasValue)
                query = query.Where(a =>
                    a.Doctor.SpecializationId ==
                    filter.SpecializationId.Value);

            // Aggregate Database Results

            var data = await query
                .GroupBy(a => new
                {
                    a.DoctorId,
                    DoctorName = a.Doctor.User.FullName,
                    a.Doctor.SpecializationId,
                    SpecializationName =
                        a.Doctor.Specialization.Name,
                    a.AppointmentDate
                })
                .Select(g => new
                {
                    g.Key.DoctorId,
                    g.Key.DoctorName,
                    g.Key.SpecializationId,
                    g.Key.SpecializationName,
                    g.Key.AppointmentDate,
                    Count = g.Count(),
                    Revenue = g.Sum(a => a.ConsultationFee)
                })
                .ToListAsync();

            var totalRevenue = data.Sum(x => x.Revenue);
            var totalAppointments = data.Sum(x => x.Count);

            // Report Summary

            var report = new RevenueReportDto
            {
                FromDate = fromDate,
                ToDate = toDate,

                DoctorId = filter.DoctorId,
                SpecializationId = filter.SpecializationId,

                TotalRevenue = totalRevenue,
                CompletedAppointments = totalAppointments,

                AverageRevenuePerAppointment =
                    CalculateAverage(
                        totalRevenue,
                        totalAppointments),

                Currency = settings.Currency,
                GeneratedAt = DateTime.UtcNow
            };

            // Revenue By Doctor

            report.RevenueByDoctor = data
                .GroupBy(x => new
                {
                    x.DoctorId,
                    x.DoctorName,
                    x.SpecializationName
                })
                .Select(g => new DoctorRevenueDto
                {
                    DoctorId = g.Key.DoctorId,
                    DoctorName = g.Key.DoctorName,
                    SpecializationName =
                        g.Key.SpecializationName,

                    CompletedAppointments =
                        g.Sum(x => x.Count),

                    TotalRevenue =
                        g.Sum(x => x.Revenue),

                    AverageRevenuePerAppointment =
                        CalculateAverage(
                            g.Sum(x => x.Revenue),
                            g.Sum(x => x.Count))
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToList();

            // Revenue By Specialization

            report.RevenueBySpecialization = data
                .GroupBy(x => new
                {
                    x.SpecializationId,
                    x.SpecializationName
                })
                .Select(g => new SpecializationRevenueDto
                {
                    SpecializationId =
                        g.Key.SpecializationId,

                    SpecializationName =
                        g.Key.SpecializationName,

                    CompletedAppointments =
                        g.Sum(x => x.Count),

                    TotalRevenue =
                        g.Sum(x => x.Revenue),

                    AverageRevenuePerAppointment =
                        CalculateAverage(
                            g.Sum(x => x.Revenue),
                            g.Sum(x => x.Count))
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToList();

            // Daily Revenue

            report.DailyRevenue = data
                .GroupBy(x => x.AppointmentDate)
                .Select(g => new DailyRevenueDto
                {
                    Date = g.Key,

                    CompletedAppointments =
                        g.Sum(x => x.Count),

                    TotalRevenue =
                        g.Sum(x => x.Revenue),

                    AverageRevenuePerAppointment =
                        CalculateAverage(
                            g.Sum(x => x.Revenue),
                            g.Sum(x => x.Count))
                })
                .OrderBy(x => x.Date)
                .ToList();

            return ServiceResult<RevenueReportDto>
                .Success(report);
        }

        // ========================
        // CSV Export
        // ========================

        public async Task<ServiceResult<byte[]>>
            ExportRevenueReportCsvAsync(
                RevenueFilterDto filter,
                string userId)
        {
            var result = await GetRevenueReportAsync(
                filter, userId);

            if (!result.IsSuccess || result.Data == null)
                return ServiceResult<byte[]>
                    .Failure(result.Message, result.Errors);

            var report = result.Data;
            var csv = new StringBuilder();

            var culture = CultureInfo.InvariantCulture;

            void AddRow(params string[] values)
            {
                csv.AppendLine(string.Join(",",
                    values.Select(EscapeCsv)));
            }

            AddRow(
                "Section",
                "ID",
                "Name",
                "Specialization",
                "Completed Appointments",
                "Total Revenue",
                "Average Revenue",
                "Currency",
                "From Date",
                "To Date");

            // Summary

            AddRow(
                "Summary",
                "",
                "Total",
                "",
                report.CompletedAppointments.ToString(culture),
                report.TotalRevenue.ToString(culture),
                report.AverageRevenuePerAppointment
                    .ToString(culture),
                report.Currency,
                report.FromDate.ToString("yyyy-MM-dd", culture),
                report.ToDate.ToString("yyyy-MM-dd", culture));

            // Doctors

            foreach (var doctor in report.RevenueByDoctor)
            {
                AddRow(
                    "Doctor",
                    doctor.DoctorId.ToString(culture),
                    doctor.DoctorName,
                    doctor.SpecializationName,
                    doctor.CompletedAppointments.ToString(culture),
                    doctor.TotalRevenue.ToString(culture),
                    doctor.AverageRevenuePerAppointment
                        .ToString(culture),
                    report.Currency,
                    report.FromDate.ToString("yyyy-MM-dd", culture),
                    report.ToDate.ToString("yyyy-MM-dd", culture));
            }

            // Specializations

            foreach (var item in report.RevenueBySpecialization)
            {
                AddRow(
                    "Specialization",
                    item.SpecializationId.ToString(culture),
                    item.SpecializationName,
                    "",
                    item.CompletedAppointments.ToString(culture),
                    item.TotalRevenue.ToString(culture),
                    item.AverageRevenuePerAppointment
                        .ToString(culture),
                    report.Currency,
                    report.FromDate.ToString("yyyy-MM-dd", culture),
                    report.ToDate.ToString("yyyy-MM-dd", culture));
            }

            // Daily Revenue

            foreach (var day in report.DailyRevenue)
            {
                AddRow(
                    "Daily",
                    "",
                    day.Date.ToString("yyyy-MM-dd", culture),
                    "",
                    day.CompletedAppointments.ToString(culture),
                    day.TotalRevenue.ToString(culture),
                    day.AverageRevenuePerAppointment
                        .ToString(culture),
                    report.Currency,
                    report.FromDate.ToString("yyyy-MM-dd", culture),
                    report.ToDate.ToString("yyyy-MM-dd", culture));
            }

            var encoding = new UTF8Encoding(true);

            var bytes = encoding.GetPreamble()
                .Concat(encoding.GetBytes(csv.ToString()))
                .ToArray();

            return ServiceResult<byte[]>.Success(
                bytes,
                "Revenue report exported successfully.");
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
        // Average Helper
        // ========================

        private static decimal CalculateAverage(
            decimal revenue,
            int count)
        {
            return count == 0
                ? 0m
                : Math.Round(revenue / count, 2);
        }

        // ========================
        // CSV Security Helper
        // ========================

        private static string EscapeCsv(string value)
        {
            value ??= string.Empty;

            var trimmed = value.TrimStart();

            if (trimmed.StartsWith("=") ||
                trimmed.StartsWith("+") ||
                trimmed.StartsWith("-") ||
                trimmed.StartsWith("@") ||
                value.StartsWith("\t") ||
                value.StartsWith("\r") ||
                value.StartsWith("\n"))
            {
                value = "'" + value;
            }

            return "\"" +
                value.Replace("\"", "\"\"") +
                "\"";
        }
    }
}
