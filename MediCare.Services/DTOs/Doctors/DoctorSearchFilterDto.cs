using MediCare.Services.DTOs.Common;

namespace MediCare.Services.DTOs.Doctors
{
	public class DoctorSearchFilterDto : PaginationDto
	{
		public string? SearchTerm { get; set; }
		public int? SpecializationId { get; set; }
		public string? City { get; set; }
	}
}