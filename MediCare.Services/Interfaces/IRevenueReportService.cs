
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Reports;

namespace MediCare.Services.Interfaces
{
    public interface IRevenueReportService
    {
        Task<ServiceResult<RevenueReportDto>>
            GetRevenueReportAsync(
                RevenueFilterDto filter,
                string userId);

        Task<ServiceResult<byte[]>>
            ExportRevenueReportCsvAsync(
                RevenueFilterDto filter,
                string userId);
    }
}
