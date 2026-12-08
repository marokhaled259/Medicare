using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctors
{
	public class CreateDoctorScheduleDto
	{
		[Required]
		public int DoctorId { get; set; }

		[Required]
		public DayOfWeek DayOfWeek { get; set; }

		[Required]
		public TimeOnly StartTime { get; set; }

		[Required]
		public TimeOnly EndTime { get; set; }
	}
}