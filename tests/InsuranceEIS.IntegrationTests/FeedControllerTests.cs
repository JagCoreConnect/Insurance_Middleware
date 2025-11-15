using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using InsuranceEIS.API.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace InsuranceEIS.IntegrationTests;

public class FeedControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FeedControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task SubmitFeed_WithValidXml_ReturnsAccepted()
    {
        // Arrange
        var request = new SubmitFeedRequest
        {
            XmlContent = @"
                <PolicyFeed>
                    <PolicyNumber>POL-12345</PolicyNumber>
                    <EffectiveDate>2025-01-01</EffectiveDate>
                </PolicyFeed>"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/feed", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task SubmitFeed_WithEmptyXml_ReturnsBadRequest()
    {
        // Arrange
        var request = new SubmitFeedRequest
        {
            XmlContent = string.Empty
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/feed", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task HealthCheck_ReturnsHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
