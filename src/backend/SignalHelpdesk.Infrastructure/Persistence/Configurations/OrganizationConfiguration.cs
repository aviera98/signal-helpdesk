using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Configurations;

internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(o => o.Slug)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(o => o.NextTicketSequence)
            .IsRequired()
            .HasDefaultValue(1001);

        builder.Property(o => o.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(o => o.Slug)
            .IsUnique();

        builder.Ignore(o => o.DomainEvents);
    }
}
