namespace MediCare.Services.DTOs.Doctors
{
	public class DoctorVacationDto
	{
		public int DoctorVacationId { get; set; }
		public int DoctorId { get; set; }
		public DateOnly StartDate { get; set; }
		public DateOnly EndDate { get; set; }
		public string? Reason { get; set; }
		public bool IsActive { get; set; }
	}
}