using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCoreApi.Domain.Entities;

namespace TenantCoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Entity configuration for TeamMember.
/// </summary>
public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");

        builder.HasKey(tm => tm.Id);

        builder.Property(tm => tm.CreatedAt)
            .IsRequired();

        builder.Property(tm => tm.CreatedBy)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(tm => tm.UpdatedBy)
            .HasMaxLength(100);

        // Relationships
        builder.HasOne(tm => tm.User)
            .WithMany(u => u.TeamMemberships)
            .HasForeignKey(tm => tm.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(tm => tm.Team)
            .WithMany(t => t.Members)
            .HasForeignKey(tm => tm.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(tm => new { tm.TenantId, tm.UserId, tm.TeamId }).IsUnique();
    }
}
