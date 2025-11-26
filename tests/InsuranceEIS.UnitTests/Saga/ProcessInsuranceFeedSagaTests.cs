using FluentAssertions;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Messages.Events;
using InsuranceEIS.Saga;
using Microsoft.Extensions.Logging;
using Moq;
using NServiceBus.Testing;
using Xunit;

namespace InsuranceEIS.UnitTests.Saga;

public class ProcessInsuranceFeedSagaTests
{
    private readonly Mock<ILogger<ProcessInsuranceFeedSaga>> _loggerMock;

    public ProcessInsuranceFeedSagaTests()
    {
        _loggerMock = new Mock<ILogger<ProcessInsuranceFeedSaga>>();
    }

    [Fact]
    public async Task Handle_FeedReceivedEvent_StartsValidation()
    {
        // Arrange
        var saga = new ProcessInsuranceFeedSaga(_loggerMock.Object);
        var feedReceivedEvent = new FeedReceivedEvent
        {
            FeedProcessingLogId = Guid.NewGuid(),
            FeedIdentifier = "TEST-001",
            FeedType = 1,
            RawXmlContent = "<test/>",
            ReceivedAt = DateTime.UtcNow,
            CorrelationId = Guid.NewGuid()
        };

        // Act
        var context = new TestableMessageHandlerContext();
        await saga.Handle(feedReceivedEvent, context);

        // Assert
        saga.Data.FeedIdentifier.Should().Be("TEST-001");
        saga.Data.CurrentStatus.Should().Be(ProcessingStatus.Received);
        context.SentMessages.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_ValidationCompletedEvent_WhenValid_StartsEnrichment()
    {
        // Arrange
        var saga = new ProcessInsuranceFeedSaga(_loggerMock.Object);
        saga.Data.FeedProcessingLogId = Guid.NewGuid();
        saga.Data.FeedIdentifier = "TEST-001";

        var validationEvent = new ValidationCompletedEvent
        {
            FeedProcessingLogId = saga.Data.FeedProcessingLogId,
            FeedIdentifier = "TEST-001",
            IsValid = true,
            ValidationErrors = new List<string>(),
            ParsedData = new Dictionary<string, object>(),
            CorrelationId = Guid.NewGuid()
        };

        // Act
        var context = new TestableMessageHandlerContext();
        await saga.Handle(validationEvent, context);

        // Assert
        saga.Data.CurrentStatus.Should().Be(ProcessingStatus.Validated);
        context.SentMessages.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_ValidationCompletedEvent_WhenInvalid_PublishesFailure()
    {
        // Arrange
        var saga = new ProcessInsuranceFeedSaga(_loggerMock.Object);
        saga.Data.FeedProcessingLogId = Guid.NewGuid();
        saga.Data.FeedIdentifier = "TEST-001";

        var validationEvent = new ValidationCompletedEvent
        {
            FeedProcessingLogId = saga.Data.FeedProcessingLogId,
            FeedIdentifier = "TEST-001",
            IsValid = false,
            ValidationErrors = new List<string> { "Invalid XML" },
            ParsedData = new Dictionary<string, object>(),
            CorrelationId = Guid.NewGuid()
        };

        // Act
        var context = new TestableMessageHandlerContext();
        await saga.Handle(validationEvent, context);

        // Assert
        context.PublishedMessages.Should().HaveCount(1);
    }
}
