using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Clubs;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable(
            "Categories",
            "Club",
            table => table.HasCheckConstraint(
                "CK_Categories_AgeRange",
                "([MinimumAge] IS NULL OR [MinimumAge] >= 0) " +
                "AND ([MaximumAge] IS NULL OR [MaximumAge] >= 0) " +
                "AND ([MinimumAge] IS NULL OR [MaximumAge] IS NULL OR [MaximumAge] >= [MinimumAge])"));

        builder.HasKey(x => x.CategoryId);

        builder.Property(x => x.CategoryId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.Code)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Gender)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.ClubId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Categories_Club_Code");

        builder.HasIndex(x => new { x.ClubId, x.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Categories_Club_Name");

        builder.HasOne(x => x.Club)
            .WithMany(x => x.Categories)
            .HasForeignKey(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();
    }
}
