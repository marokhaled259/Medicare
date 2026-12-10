using MediCare.Services.DTOs.Doctors;
using MediCare.Services.DTOs.Appointments;
using MediCare.Services.DTOs.Common;
namespace MediCare.Web.ViewModels;
public record DoctorWorkspaceModel(DoctorDto Doctor, PagedResultDto<AppointmentDto> Appointments);