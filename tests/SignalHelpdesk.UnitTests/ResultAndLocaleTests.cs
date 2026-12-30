using FluentAssertions;
using SignalHelpdesk.Domain.Localization;
using SignalHelpdesk.Domain.Primitives;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class ResultAndLocaleTests
{
    [Theory]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    [InlineData("en-US", "en")]
    [InlineData("es-AR", "es")]
    [InlineData("es-ES", "es")]
    [InlineData("pt-BR", "pt")]
    [InlineData("pt-PT", "pt")]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("fr-FR", "en")]
    public void Normalize_ShouldResolveExpectedSupportedLocale(string? input, string expected)
    {
        var normalized = SupportedLocales.Normalize(input);

        normalized.Should().Be(expected);
    }

    [Fact]
    public void FailureResult_AccessingValue_ShouldThrowInvalidOperationException()
    {
        var result = Result.Failure<string>(Error.NotFound("Ticket.NotFound", "Ticket was not found."));

        result.IsFailure.Should().BeTrue();
        var act = () => _ = result.Value;

        act.Should().Throw<InvalidOperationException>();
    }
}
