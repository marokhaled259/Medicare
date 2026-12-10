
namespace MediCare.Data.Entities
{
    public class DoctorVacation
    {
        // Primary Key
        public int DoctorVacationId { get; set; }

        // Foreign Key
        public int DoctorId { get; set; }

        // Vacation Information
        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public string? Reason { get; set; }

        public bool IsActive { get; set; } = true;

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public Doctor Doctor { get; set; } = null!;
    }
}
