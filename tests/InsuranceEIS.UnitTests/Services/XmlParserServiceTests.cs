using FluentAssertions;
using InsuranceEIS.Application.Services;
using InsuranceEIS.Domain.Enums;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace InsuranceEIS.UnitTests.Services;

public class XmlParserServiceTests
{
    private readonly Mock<ILogger<XmlParserService>> _loggerMock;
    private readonly XmlParserService _sut;

    public XmlParserServiceTests()
    {
        _loggerMock = new Mock<ILogger<XmlParserService>>();
        _sut = new XmlParserService(_loggerMock.Object);
    }

    [Fact]
    public async Task ParseAndValidateAsync_WithValidPolicyXml_ReturnsSuccess()
    {
        // Arrange
        var xml = @"
            <PolicyFeed>
                <PolicyNumber>POL-12345</PolicyNumber>
                <EffectiveDate>2025-01-01</EffectiveDate>
                <ExpirationDate>2026-01-01</ExpirationDate>
            </PolicyFeed>";

        // Act
        var (isValid, parsedData, errors) = await _sut.ParseAndValidateAsync(xml, FeedType.Policy);

        // Assert
        isValid.Should().BeTrue();
        parsedData.Should().ContainKey("PolicyNumber");
        parsedData["PolicyNumber"].Should().Be("POL-12345");
        errors.Should().BeEmpty();
    }

    [Fact]
    public async Task ParseAndValidateAsync_WithInvalidXml_ReturnsFailure()
    {
        // Arrange
        var xml = "<InvalidXml>";

        // Act
        var (isValid, parsedData, errors) = await _sut.ParseAndValidateAsync(xml, FeedType.Policy);

        // Assert
        isValid.Should().BeFalse();
        errors.Should().NotBeEmpty();
    }

    [Fact]
    public void IdentifyFeedType_WithPolicyXml_ReturnsPolicyType()
    {
        // Arrange
        var xml = "<PolicyFeed><PolicyNumber>123</PolicyNumber></PolicyFeed>";

        // Act
        var feedType = _sut.IdentifyFeedType(xml);

        // Assert
        feedType.Should().Be(FeedType.Policy);
    }

    [Fact]
    public void IdentifyFeedType_WithBillingXml_ReturnsBillingType()
    {
        // Arrange
        var xml = "<BillingFeed><BillingNumber>123</BillingNumber></BillingFeed>";

        // Act
        var feedType = _sut.IdentifyFeedType(xml);

        // Assert
        feedType.Should().Be(FeedType.Billing);
    }

    [Fact]
    public void IdentifyFeedType_WithUnknownXml_ReturnsUnknownType()
    {
        // Arrange
        var xml = "<UnknownFeed><Data>123</Data></UnknownFeed>";

        // Act
        var feedType = _sut.IdentifyFeedType(xml);

        // Assert
        feedType.Should().Be(FeedType.Unknown);
    }
}
