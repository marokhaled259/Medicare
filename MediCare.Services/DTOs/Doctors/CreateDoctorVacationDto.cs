using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctors
{
	public class CreateDoctorVacationDto
	{
		[Required]
		public int DoctorId { get; set; }

		[Required]
		public DateOnly StartDate { get; set; }

		[Required]
		public DateOnly EndDate { get; set; }

		[StringLength(300)]
		public string? Reason { get; set; }
	}
}