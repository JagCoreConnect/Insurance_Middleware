-- Insurance EIS Integration Database Schema
-- Version: 1.0
-- Date: 2025-11-15

-- FeedProcessingLog Table
CREATE TABLE FeedProcessingLogs (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FeedIdentifier NVARCHAR(100) NOT NULL UNIQUE,
    FeedType INT NOT NULL,
    Status INT NOT NULL,
    ReceivedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CompletedAt DATETIME2 NULL,
    ErrorDetails NVARCHAR(4000) NULL,
    RawXmlContent NVARCHAR(MAX) NULL,
    EnrichedData NVARCHAR(MAX) NULL,
    MappedData NVARCHAR(MAX) NULL,
    EISResponse NVARCHAR(MAX) NULL,
    RetryCount INT NOT NULL DEFAULT 0,
    SagaId UNIQUEIDENTIFIER NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    CreatedBy NVARCHAR(100) NULL,
    UpdatedBy NVARCHAR(100) NULL
);

CREATE INDEX IX_FeedProcessingLogs_FeedIdentifier ON FeedProcessingLogs(FeedIdentifier);
CREATE INDEX IX_FeedProcessingLogs_Status ON FeedProcessingLogs(Status);
CREATE INDEX IX_FeedProcessingLogs_FeedType ON FeedProcessingLogs(FeedType);
CREATE INDEX IX_FeedProcessingLogs_SagaId ON FeedProcessingLogs(SagaId);

-- ProcessingAudit Table
CREATE TABLE ProcessingAudits (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FeedProcessingLogId UNIQUEIDENTIFIER NOT NULL,
    SagaId UNIQUEIDENTIFIER NULL,
    Step NVARCHAR(100) NOT NULL,
    Input NVARCHAR(MAX) NULL,
    Output NVARCHAR(MAX) NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    DurationMs INT NOT NULL DEFAULT 0,
    IsSuccess BIT NOT NULL DEFAULT 1,
    ErrorMessage NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    CreatedBy NVARCHAR(100) NULL,
    UpdatedBy NVARCHAR(100) NULL,
    CONSTRAINT FK_ProcessingAudits_FeedProcessingLogs FOREIGN KEY (FeedProcessingLogId)
        REFERENCES FeedProcessingLogs(Id) ON DELETE CASCADE
);

CREATE INDEX IX_ProcessingAudits_FeedProcessingLogId ON ProcessingAudits(FeedProcessingLogId);
CREATE INDEX IX_ProcessingAudits_SagaId ON ProcessingAudits(SagaId);
CREATE INDEX IX_ProcessingAudits_Timestamp ON ProcessingAudits(Timestamp);

-- MappingConfiguration Table
CREATE TABLE MappingConfigurations (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FeedType INT NOT NULL,
    SourceField NVARCHAR(200) NOT NULL,
    TargetField NVARCHAR(200) NOT NULL,
    TransformRule NVARCHAR(500) NULL,
    IsRequired BIT NOT NULL DEFAULT 0,
    DefaultValue NVARCHAR(200) NULL,
    [Order] INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    CreatedBy NVARCHAR(100) NULL,
    UpdatedBy NVARCHAR(100) NULL
);

CREATE INDEX IX_MappingConfigurations_FeedType_IsActive ON MappingConfigurations(FeedType, IsActive);
CREATE INDEX IX_MappingConfigurations_SourceField ON MappingConfigurations(SourceField);

-- EnrichmentCache Table
CREATE TABLE EnrichmentCaches (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    [Key] NVARCHAR(200) NOT NULL UNIQUE,
    Value NVARCHAR(MAX) NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    Source NVARCHAR(100) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    CreatedBy NVARCHAR(100) NULL,
    UpdatedBy NVARCHAR(100) NULL
);

CREATE INDEX IX_EnrichmentCaches_Key ON EnrichmentCaches([Key]);
CREATE INDEX IX_EnrichmentCaches_ExpiresAt ON EnrichmentCaches(ExpiresAt);

-- IntegrationErrorLog Table
CREATE TABLE IntegrationErrorLogs (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Service NVARCHAR(100) NOT NULL,
    ErrorMessage NVARCHAR(2000) NOT NULL,
    StackTrace NVARCHAR(MAX) NULL,
    Classification INT NOT NULL,
    Timestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    RetryCount INT NOT NULL DEFAULT 0,
    CorrelationId UNIQUEIDENTIFIER NULL,
    RequestPayload NVARCHAR(MAX) NULL,
    ResponsePayload NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    CreatedBy NVARCHAR(100) NULL,
    UpdatedBy NVARCHAR(100) NULL
);

CREATE INDEX IX_IntegrationErrorLogs_Service ON IntegrationErrorLogs(Service);
CREATE INDEX IX_IntegrationErrorLogs_Classification ON IntegrationErrorLogs(Classification);
CREATE INDEX IX_IntegrationErrorLogs_Timestamp ON IntegrationErrorLogs(Timestamp);
CREATE INDEX IX_IntegrationErrorLogs_CorrelationId ON IntegrationErrorLogs(CorrelationId);

-- Seed Data for Mapping Configurations
INSERT INTO MappingConfigurations (Id, FeedType, SourceField, TargetField, IsRequired, [Order], IsActive)
VALUES
    (NEWID(), 1, 'PolicyNumber', 'policyNumber', 1, 1, 1),
    (NEWID(), 1, 'PolicyDetails.PolicyHolderName', 'policyHolderName', 1, 2, 1),
    (NEWID(), 1, 'PolicyDetails.EffectiveDate', 'effectiveDate', 1, 3, 1),
    (NEWID(), 1, 'PolicyDetails.ExpirationDate', 'expirationDate', 1, 4, 1),
    (NEWID(), 1, 'PolicyDetails.Premium', 'premium', 1, 5, 1),
    (NEWID(), 2, 'PolicyNumber', 'policyNumber', 1, 1, 1),
    (NEWID(), 2, 'BillingDate', 'billingDate', 1, 2, 1),
    (NEWID(), 2, 'Amount', 'amount', 1, 3, 1),
    (NEWID(), 3, 'ClaimNumber', 'claimNumber', 1, 1, 1),
    (NEWID(), 3, 'PolicyNumber', 'policyNumber', 1, 2, 1),
    (NEWID(), 3, 'LossDate', 'lossDate', 1, 3, 1);
