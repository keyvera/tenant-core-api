using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Entity configuration for RoleAssignment.
/// </summary>
public class RoleAssignmentConfiguration : IEntityTypeConfiguration<RoleAssignment>
{
    public void Configure(EntityTypeBuilder<RoleAssignment> builder)
    {
        builder.ToTable("RoleAssignments");

        builder.HasKey(ra => ra.Id);

        builder.Property(ra => ra.CreatedAt)
            .IsRequired();

        builder.Property(ra => ra.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ra => ra.UpdatedBy)
            .HasMaxLength(100);

        // Relationships
        builder.HasOne(ra => ra.Role)
            .WithMany(r => r.RoleAssignments)
            .HasForeignKey(ra => ra.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ra => ra.User)
            .WithMany(u => u.RoleAssignments)
            .HasForeignKey(ra => ra.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ra => ra.Team)
            .WithMany(t => t.RoleAssignments)
            .HasForeignKey(ra => ra.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        // Unique constraint: User OR Team must be set, but not both
        builder.HasIndex(ra => new { ra.TenantId, ra.RoleId, ra.UserId })
            .IsUnique()
            .HasFilter("\"UserId\" IS NOT NULL");

        builder.HasIndex(ra => new { ra.TenantId, ra.RoleId, ra.TeamId })
            .IsUnique()
            .HasFilter("\"TeamId\" IS NOT NULL");
    }
}
