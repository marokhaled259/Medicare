using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class BranchSpecializationConfiguration : IEntityTypeConfiguration<BranchSpecialization>
    {
        public void Configure(EntityTypeBuilder<BranchSpecialization> builder)
        {
            builder.ToTable("BranchSpecializations");

            builder.HasKey(x => new { x.BranchId, x.SpecializationId });

            builder.HasOne(x => x.Branch)
                .WithMany(b => b.BranchSpecializations)
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Specialization)
                .WithMany()
                .HasForeignKey(x => x.SpecializationId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}