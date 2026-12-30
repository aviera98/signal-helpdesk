using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Infrastructure.Persistence.Configurations;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("tickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.OrganizationId).IsRequired();
        builder.Property(t => t.Code).IsRequired().HasMaxLength(32);
        builder.Property(t => t.Title).IsRequired().HasMaxLength(200);
        builder.Property(t => t.Description).IsRequired().HasMaxLength(4000);
        builder.Property(t => t.Status).HasConversion<string>().IsRequired().HasMaxLength(32);
        builder.Property(t => t.Priority).HasConversion<string>().IsRequired().HasMaxLength(32);
        builder.Property(t => t.SlaStatus).HasConversion<string>().IsRequired().HasMaxLength(32);
        builder.Property(t => t.SlaAtRiskThresholdPercent).IsRequired().HasDefaultValue(80);
        builder.Property(t => t.RequesterId).IsRequired();
        builder.Property(t => t.CreatedAtUtc).IsRequired();
        builder.Property(t => t.UpdatedAtUtc).IsRequired();

        builder.HasIndex(t => new { t.OrganizationId, t.Code }).IsUnique();
        builder.HasIndex(t => new { t.OrganizationId, t.Status, t.Priority });
        builder.HasIndex(t => new { t.OrganizationId, t.RequesterId });
        builder.HasIndex(t => new { t.OrganizationId, t.AssignedAgentId });

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(t => t.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.Requester)
            .WithMany()
            .HasForeignKey(t => t.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AssignedAgent)
            .WithMany()
            .HasForeignKey(t => t.AssignedAgentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Ignore(t => t.DomainEvents);
    }
}
