using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using SignalHelpdesk.Application.Features.System.GetSystemStatus;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class SystemEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task LiveHealthEndpoint_ShouldReturnHealthy()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("en-US", "en")]
    [InlineData("es-AR", "es")]
    [InlineData("pt-BR", "pt")]
    [InlineData("zh-CN", "zh-CN")]
    public async Task GetSystemStatus_ShouldRespectAcceptLanguageHeader(
        string acceptLanguageHeader,
        string expectedActiveLocale)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.Add(new StringWithQualityHeaderValue(acceptLanguageHeader));

        var response = await client.GetAsync("/api/v1/system/status");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadFromJsonAsync<SystemStatusDto>();
        payload.Should().NotBeNull();
        payload!.Service.Should().Be("Signal Helpdesk API");
        payload.ActiveLocale.Should().Be(expectedActiveLocale);
        payload.SupportedLocales.Should().BeEquivalentTo(["en", "es", "pt", "zh-CN"]);
    }
}
