namespace MediCare.Data.Entities
{
    public class Branch
    {
        public int BranchId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public TimeOnly? OpeningTime { get; set; }

        public TimeOnly? ClosingTime { get; set; }

        public bool Is24Hours { get; set; }

        public string WorkingDays { get; set; } = string.Empty;

        public string ClosedDays { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public ICollection<BranchSpecialization> BranchSpecializations { get; set; }
            = new List<BranchSpecialization>();
    }
}