
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Dashboard;

namespace MediCare.Services.Interfaces
{
    public interface IAdminDashboardService
    {
        Task<ServiceResult<AdminDashboardDto>>
            GetStatisticsAsync(string userId);

        Task<ServiceResult<DashboardChartDto>>
            GetMonthlyAppointmentsAsync(string userId);

        Task<ServiceResult<DashboardChartDto>>
            GetMonthlyRevenueAsync(string userId);

        Task<ServiceResult<DashboardChartDto>>
            GetAppointmentsByStatusAsync(string userId);

        Task<ServiceResult<DashboardChartDto>>
            GetAppointmentsBySpecializationAsync(string userId);
    }
}
