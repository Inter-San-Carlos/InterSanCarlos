using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class PermissionConfiguration
    : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> entity)
    {
        entity.ToTable("Permissions", "Security");

        entity.HasKey(x => x.PermissionId);

        entity.Property(x => x.PermissionId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        entity.Property(x => x.Code)
            .HasMaxLength(150)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.Module)
            .HasMaxLength(80)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.Name)
            .HasMaxLength(120)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(500);

        entity.Property(x => x.IsActive)
            .HasDefaultValue(true);

        entity.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Permissions_Code");

        entity.HasIndex(x => new { x.Module, x.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Permissions_Module_Name");

        entity.HasIndex(x => new { x.Module, x.IsActive })
            .HasDatabaseName("IX_Permissions_Module_IsActive");

        entity.ConfigureAuditableEntity();
    }
}
