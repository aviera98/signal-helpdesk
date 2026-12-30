using FluentAssertions;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Events;
using SignalHelpdesk.Infrastructure.Security;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class DomainAuthAndOrgTests
{
    [Theory]
    [InlineData("Acme Support LATAM", "acme-support-latam")]
    [InlineData("  Signal   Helpdesk!! ", "signal-helpdesk")]
    [InlineData("4i Platform_2026", "4i-platform-2026")]
    public void OrganizationCreate_ShouldNormalizeSlugAndRaiseDomainEvent(string inputName, string expectedSlug)
    {
        var org = Organization.Create(inputName);

        org.Slug.Should().Be(expectedSlug);
        org.NextTicketSequence.Should().Be(1001);
        org.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<OrganizationCreatedDomainEvent>();
    }

    [Fact]
    public void OrganizationMember_ShouldPreventDemotingOwnerOrAssigningOwner()
    {
        var owner = OrganizationMember.Create(Guid.NewGuid(), Guid.NewGuid(), SystemRoles.Owner).Value;
        var agent = OrganizationMember.Create(Guid.NewGuid(), Guid.NewGuid(), SystemRoles.Agent).Value;

        var demoteOwner = owner.ChangeRole(SystemRoles.Admin);
        demoteOwner.IsFailure.Should().BeTrue();
        demoteOwner.Error.Should().Be(OrganizationErrors.CannotChangeOwnerRole);

        var promoteToOwner = agent.ChangeRole(SystemRoles.Owner);
        promoteToOwner.IsFailure.Should().BeTrue();
        promoteToOwner.Error.Should().Be(OrganizationErrors.CannotAssignOwnerRole);

        var promoteToAdmin = agent.ChangeRole(SystemRoles.Admin);
        promoteToAdmin.IsSuccess.Should().BeTrue();
        agent.Role.Should().Be(SystemRoles.Admin);
    }

    [Fact]
    public void Pbkdf2PasswordHasher_ShouldHashWithUniqueSaltAndVerifyCorrectly()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash1 = hasher.Hash("StrongPass123!");
        var hash2 = hasher.Hash("StrongPass123!");

        hash1.Should().NotBe(hash2);
        hasher.Verify("StrongPass123!", hash1).Should().BeTrue();
        hasher.Verify("StrongPass123!", hash2).Should().BeTrue();
        hasher.Verify("WrongPass123!", hash1).Should().BeFalse();
    }
}
