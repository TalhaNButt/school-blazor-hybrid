using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Infrastructure.Persistence.Configurations;

internal sealed class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("sections");
        builder.HasKey(section => section.Id);
        builder.Property(section => section.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(section => section.Code).HasMaxLength(Section.CodeMaxLength).IsRequired();
        builder.Property(section => section.Name).HasMaxLength(Section.NameMaxLength).IsRequired();
        builder.Property(section => section.ImageUrl).HasMaxLength(Section.ImageUrlMaxLength).IsRequired();
        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(section => section.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(section => new { section.SchoolId, section.Code }).IsUnique();
    }
}
