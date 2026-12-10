namespace MediCare.Data.Entities
{
    public class BranchSpecialization
    {
        public int BranchId { get; set; }

        public int SpecializationId { get; set; }

        public Branch Branch { get; set; } = null!;

        public Specialization Specialization { get; set; } = null!;
    }
}