using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class RolePermissionConfiguration
    : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> entity)
    {
        entity.ToTable("RolePermissions", "Security");

        entity.HasKey(x => new
        {
            x.RoleId,
            x.PermissionId
        });

        entity.Property(x => x.AssignedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.HasOne<ApplicationRole>()
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.Permission)
            .WithMany(x => x.RolePermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.AssignedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => x.PermissionId)
            .HasDatabaseName("IX_RolePermissions_PermissionId");

        entity.HasQueryFilter(x => !x.Permission.IsDeleted);
    }
}
