using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class SchoolConfiguration : IEntityTypeConfiguration<School>
{
    public void Configure(EntityTypeBuilder<School> builder)
    {
        builder.ToTable("schools");
        builder.HasKey(school => school.Id);
        builder.Property(school => school.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(school => school.Code).HasMaxLength(School.CodeMaxLength).IsRequired();
        builder.Property(school => school.Name).HasMaxLength(School.NameMaxLength).IsRequired();
        builder.Property(school => school.ImageUrl).HasMaxLength(School.ImageUrlMaxLength).IsRequired();
        builder.HasIndex(school => school.Code).IsUnique();
    }
}
