# Pending Requirements & Feature Roadmap

**Status:** Requirements Gathering Phase
**Updated:** 2025-01-21

---

## Feature 1: Event-Driven File Processing (Azure Event Grid)

### Business Requirement

**Current State:**
- Parent company POSTs XML directly to our REST API
- Synchronous push model

**Future State:**
- Parent company drops files to Azure Blob Storage / Data Lake
- Azure Data Factory (ADF) orchestrates ETL
- System triggered by Azure Event Grid events
- Asynchronous pull model

### What We Know

✅ **Confirmed:**
- Event mechanism: **Azure Event Grid**
- File storage: **Azure Blob Storage / Data Lake**
- ETL orchestration: **Azure Data Factory**
- Event type: "PolicyDropped" (or similar)

### What We Need to Know

#### 1. Event Delivery Mechanism

**Question:** How does the event reach our system?

**Options:**
- [ ] **Event Grid webhook** (POST to our endpoint)
  - We provide webhook URL
  - Event Grid validates endpoint
  - We receive event JSON

- [ ] **Azure Service Bus Topic** (subscribe to messages)
  - Parent publishes to topic
  - We subscribe to topic
  - Receive messages via NServiceBus

**Status:** ⏳ Awaiting answer

**Sample Event Payload (if Event Grid):**
```json
{
  "topic": "/subscriptions/.../storageAccounts/myaccount",
  "subject": "/blobServices/default/containers/feeds/blobs/policy-20250120.xml",
  "eventType": "Microsoft.Storage.BlobCreated",
  "eventTime": "2025-01-20T10:30:00Z",
  "data": {
    "api": "PutBlob",
    "contentType": "application/xml",
    "contentLength": 50000,
    "url": "https://myaccount.blob.core.windows.net/feeds/policy-20250120.xml"
  }
}
```

**Action Required:** Get actual event schema from parent company

---

#### 2. File Storage Structure

**Question:** Where exactly are files stored?

**Need to Know:**
- Storage account name: _____________
- Container(s): _____________
- Folder structure: _____________
- Naming convention: _____________

**Example Structure:**
```
storageaccount.blob.core.windows.net/
├── feeds/
│   ├── policy/
│   │   ├── policy-20250120-001.xml
│   │   ├── policy-20250120-002.xml
│   │   └── policy-20250121-001.xml
│   ├── billing/
│   │   ├── billing-20250120-001.xml
│   │   └── billing-20250121-001.xml
│   └── claims/
│       ├── claims-20250120-001.xml
│       └── claims-20250121-001.xml
```

**Status:** ⏳ Awaiting answer

**Action Required:** Get exact container structure and file paths

---

#### 3. Feed Type Detection

**Question:** How do we determine if it's Policy, Billing, or Claims?

**Options:**
- [ ] From **filename pattern** (e.g., `policy-*.xml`)
- [ ] From **container name** (e.g., `/feeds/policy/`)
- [ ] From **folder name** in path
- [ ] From **blob metadata** (custom tags)
- [ ] Included in **event payload**

**Status:** ⏳ Awaiting answer

**Action Required:** Confirm feed type detection method

---

#### 4. Authentication to Blob Storage

**Question:** How do we authenticate to download files?

**Options:**

**Option A: Managed Identity** ⭐ **RECOMMENDED**
```csharp
var blobClient = new BlobServiceClient(
    new Uri("https://myaccount.blob.core.windows.net"),
    new DefaultAzureCredential());
```
- ✅ Most secure (no keys to manage)
- ✅ Automatic credential rotation
- ✅ Azure-native
- ⚠️ Requires Azure infrastructure

**Option B: Connection String**
```csharp
var blobClient = new BlobServiceClient(connectionString);
```
- ✅ Simple to implement
- ⚠️ Must store securely (Key Vault)
- ⚠️ Manual rotation required

**Option C: SAS Token**
```csharp
var blobClient = new BlobServiceClient(new Uri(sasUrl));
```
- ✅ Time-limited access
- ⚠️ Token management complexity
- ⚠️ Included in event or config?

**Status:** ⏳ Awaiting answer

**Recommendation:** Use Managed Identity for security and simplicity

**Action Required:** Confirm authentication method and configure permissions

---

#### 5. Azure Data Factory Role

**Question:** What does ADF actually do?

**Scenario A: Complex Transformation**
```
Raw file (PAS format) → ADF transforms → Your expected XML format → You process
```
- You wait for ADF to finish
- Download processed file
- ADF ensures data quality

**Scenario B: Just File Movement**
```
Raw file drops → ADF copies to staging → Notifies you → You process
```
- ADF is orchestration only
- You do all validation/transformation
- Minimal ADF processing

**Scenario C: Shared Responsibility**
```
Raw file → ADF (cleansing) → Intermediate format → You (business logic) → EIS
```
- ADF handles data cleansing
- You handle business logic
- Split responsibilities

**Status:** ⏳ Awaiting answer

**Action Required:** Clarify ADF's responsibilities and when to download file

---

#### 6. File Characteristics

**Question:** What are typical file sizes and volumes?

**Need to Know:**
- Average file size: _______ MB
- Maximum file size: _______ MB
- Peak files per day: _______ files
- Compressed? (ZIP/GZIP): Yes / No

**Why Important:**
- Small files (<10 MB): Download to memory
- Large files (>10 MB): Stream processing
- Very large (>100 MB): Chunked download

**Current Limit:** 10 MB (FluentValidation)

**Status:** ⏳ Awaiting answer

**Action Required:** Confirm file sizes and adjust limits if needed

---

#### 7. Idempotency & Duplicates

**Question:** Can the same file be delivered multiple times?

**Event Grid:** At-least-once delivery (duplicates possible)

**Scenarios:**
- Event Grid retry → same event twice
- File re-uploaded → new event for same data
- ADF pipeline retry → duplicate notification

**Solution Needed:**
```csharp
// Check before processing
if (await _feedLogRepository.IsAlreadyProcessedAsync(blobUrl))
{
    _logger.LogInformation("Already processed, skipping");
    return;
}
```

**Status:** ⏳ Awaiting answer

**Action Required:** Confirm idempotency requirements and unique identifiers

---

### Implementation Components (Once Requirements Clear)

#### 1. Event Grid Webhook Controller (NEW)
```csharp
[ApiController]
[Route("api/events")]
public class EventGridController : ControllerBase
{
    [HttpPost("webhook")]
    public async Task<IActionResult> HandleEventGridEvent(
        [FromBody] EventGridEvent[] events)
    {
        // 1. Validate Event Grid signature
        // 2. Handle subscription validation (handshake)
        // 3. Process BlobCreated events
        // 4. Extract blob URL and feed type
        // 5. Download XML from blob storage
        // 6. Start existing saga
    }
}
```

**Responsibilities:**
- Validates Event Grid subscription (handshake)
- Validates event signature (security)
- Extracts blob URL from event
- Determines feed type
- Checks idempotency
- Triggers file download

---

#### 2. Blob Storage Service (NEW)
```csharp
public interface IBlobStorageService
{
    Task<string> DownloadXmlAsync(string blobUrl);
    Task<Stream> DownloadStreamAsync(string blobUrl);
    Task<bool> BlobExistsAsync(string blobUrl);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobClient;

    public async Task<string> DownloadXmlAsync(string blobUrl)
    {
        var blobClient = new BlobClient(new Uri(blobUrl),
            new DefaultAzureCredential());

        var response = await blobClient.DownloadContentAsync();
        return response.Value.Content.ToString();
    }
}
```

**Responsibilities:**
- Downloads XML from Azure Blob Storage
- Uses Managed Identity for auth
- Handles large files with streaming
- Validates content type
- Handles download failures with retry

---

#### 3. Feed Event Handler (NEW)
```csharp
public class FeedEventHandler
{
    public async Task HandleBlobCreatedEvent(BlobCreatedEvent evt)
    {
        // 1. Check idempotency
        if (await AlreadyProcessed(evt.BlobUrl))
            return;

        // 2. Download XML
        var xmlContent = await _blobStorage.DownloadXmlAsync(evt.BlobUrl);

        // 3. Determine feed type
        var feedType = DetermineFeedType(evt.BlobUrl, evt.Metadata);

        // 4. Start existing saga (NO CHANGES TO SAGA!)
        await _messageSession.Send(new StartFeedProcessing
        {
            FeedId = Guid.NewGuid(),
            XmlContent = xmlContent,
            FeedType = feedType,
            Source = "AzureDataFactory",
            SourceUrl = evt.BlobUrl
        });
    }
}
```

**Responsibilities:**
- Processes Event Grid events
- Checks idempotency
- Downloads files
- Starts existing saga
- Logs all actions

---

#### 4. Idempotency Tracking (NEW)
```sql
CREATE TABLE ProcessedBlobs (
    ProcessedBlobId INT IDENTITY(1,1) PRIMARY KEY,
    BlobUrl NVARCHAR(1000) NOT NULL UNIQUE,
    BlobETag NVARCHAR(200),
    FeedId UNIQUEIDENTIFIER NOT NULL,
    ProcessedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),

    INDEX IX_ProcessedBlobs_BlobUrl (BlobUrl)
);
```

**Purpose:**
- Prevents duplicate processing
- Tracks which files have been processed
- Uses blob URL as unique identifier
- ETag for version tracking

---

### NuGet Packages Required

```xml
<!-- Azure Blob Storage -->
<PackageReference Include="Azure.Storage.Blobs" Version="12.19.1" />

<!-- Managed Identity Support -->
<PackageReference Include="Azure.Identity" Version="1.10.4" />

<!-- Event Grid Models (optional) -->
<PackageReference Include="Azure.Messaging.EventGrid" Version="4.20.0" />
```

---

### Configuration Required

```json
{
  "AzureBlobStorage": {
    "StorageAccountName": "mystorageaccount",
    "ContainerNames": {
      "Policy": "feeds/policy",
      "Billing": "feeds/billing",
      "Claims": "feeds/claims"
    },
    "UseManagedIdentity": true,
    "ConnectionString": "" // Only if not using Managed Identity
  },

  "EventGrid": {
    "ValidateSignature": true,
    "ValidationToken": "..." // For webhook registration
  }
}
```

---

### Dual Mode: API + Events

**Decision:** Keep both entry points

**REST API (Existing):**
- Manual submissions
- Testing
- Emergency use
- Backward compatibility

**Event Grid (NEW):**
- Automated file drops
- Production flow
- Parent company triggered

**Both feed into the same saga → No duplication of business logic**

---

### Testing Strategy

#### 1. Event Grid Simulator
```bash
# Simulate BlobCreated event
curl -X POST http://localhost:5000/api/events/webhook \
  -H "Content-Type: application/json" \
  -d '{
    "eventType": "Microsoft.Storage.BlobCreated",
    "data": {
      "url": "https://myaccount.blob.core.windows.net/feeds/policy-20250120.xml"
    }
  }'
```

#### 2. Blob Storage Emulator
- Use Azurite (local blob storage emulator)
- Upload test files
- Trigger events manually

#### 3. End-to-End Test
```
1. Upload XML to blob storage
2. Trigger Event Grid event
3. System downloads file
4. Saga processes feed
5. Verify in EIS
```

---

### Estimated Effort

**With clear requirements:**
- Design: 2 hours
- Implementation: 6 hours
- Testing: 3 hours
- Documentation: 1 hour
- **Total: 12 hours**

**With unclear requirements:**
- Add 50% for back-and-forth clarifications
- **Total: 18 hours**

---

### Risk Assessment

**Low Risk:**
- ✅ Existing saga reused 100%
- ✅ Event Grid is mature Azure service
- ✅ Blob Storage is reliable

**Medium Risk:**
- ⚠️ Event Grid signature validation (can be complex)
- ⚠️ Idempotency handling (critical for correctness)
- ⚠️ Large file downloads (need streaming)

**Mitigation:**
- Use Azure Event Grid SDK for validation
- Comprehensive idempotency tracking
- Implement streaming for files >10 MB

---

### Decision Points

#### Decision 1: API or Events Primary?
**Recommendation:** Events primary, API secondary
- Events for automated production flow
- API for manual/emergency submissions

#### Decision 2: When to Download File?
**Option A:** Immediately when blob created (before ADF)
**Option B:** After ADF pipeline completes
**Recommendation:** Wait for ADF completion (cleaner data)

#### Decision 3: Error Handling
**Question:** What if blob download fails?
**Options:**
- Retry automatically (Polly)
- Send to error queue
- Alert operations team
**Recommendation:** Retry 3 times, then alert

---

### Questionnaire for Parent Company

**Please provide the following information:**

1. **Event Delivery:**
   - How will events reach us? (Event Grid webhook / Service Bus / Other)
   - Sample event payload?

2. **Storage Structure:**
   - Storage account name: _____________
   - Container names: _____________
   - File path pattern: _____________
   - Example full blob URL: _____________

3. **Feed Type Detection:**
   - How to determine feed type? (filename / container / metadata / payload)

4. **Authentication:**
   - Preferred method? (Managed Identity / Connection String / SAS Token)
   - Can you grant "Storage Blob Data Reader" role to our app?

5. **ADF Processing:**
   - What does ADF do to files?
   - When should we download? (before ADF / after ADF)
   - Does ADF move files? (original location / processed location)

6. **File Characteristics:**
   - Average file size: _______ MB
   - Maximum file size: _______ MB
   - Files per day (peak): _______ files
   - Compressed? Yes / No

7. **Reliability:**
   - Can same file be dropped multiple times?
   - Unique identifier per file?
   - Retention period: _______ days

---

## Feature 2: BillableFeed Batch Processing

### Business Requirement

**New Feed Type:** BillableFeed

**Structure:**
```xml
<BillableFeed>
  <CorrelationId>BATCH-12345</CorrelationId>
  <BillingDetails>
    <BillingDetailType>
      <Organization>Acme Corp</Organization>
      <ProductLine>Auto Insurance</ProductLine>
      <AuditAttributes>...</AuditAttributes>
      <TransactionType>NEW</TransactionType>
      <Invoices>
        <Invoice>...</Invoice>
      </Invoices>
      <NetBills>
        <NetBill>...</NetBill>
      </NetBills>
    </BillingDetailType>
    <!-- ... 100-1000+ more items ... -->
  </BillingDetails>
</BillableFeed>
```

**Characteristics:**
- **Batch size:** 100-1000+ items per feed
- **Mixed validity:** Some items valid, some invalid
- **Parallel processing:** Valid items process concurrently
- **Immediate rejection:** Invalid items alert parent immediately
- **Batch completion:** Notify parent when entire batch completes

---

### What We Know

✅ **Confirmed:**
- Large batches (100-1000+ items)
- Need batch-level completion notification
- Need immediate invalid item alerts
- Event/saga-based architecture preferred

❌ **Rejected Approach:**
- Using Dead Letter Queue for invalid items (correctly rejected by user)
- DLQ is for technical failures, not business rejections

---

### What We Need to Know

#### 1. Validation Rules

**Question:** What makes a BillingDetailType invalid?

**Need Examples:**
- Organization validation?
  - Must exist in master list?
  - Format requirements?

- ProductLine validation?
  - From approved list?
  - Valid combinations with Organization?

- TransactionType validation?
  - Valid values: NEW, UPDATE, CANCEL, ADJUST?

- Invoice validation?
  - At least one required?
  - Total must match?

- NetBill validation?
  - Calculation rules?
  - Must equal invoice totals?

**Status:** ⏳ Awaiting validation rules from business

**Action Required:** Provide comprehensive validation rules document

---

#### 2. Parent Company Notification

**Question:** How to alert parent company about rejections and completions?

**Options:**

**Option A: REST API Callback**
```csharp
// Immediate rejection alert
POST https://parent-company.com/api/rejection-notification
{
  "correlationId": "BATCH-12345",
  "rejectedCount": 150,
  "rejectedItems": [...]
}

// Batch completion
POST https://parent-company.com/api/batch-completion
{
  "correlationId": "BATCH-12345",
  "totalItems": 1000,
  "processed": 850,
  "rejected": 150
}
```

**Option B: Azure Event Grid Event**
```csharp
// Publish events
await _eventGridPublisher.PublishAsync(new BillingItemsRejected {...});
await _eventGridPublisher.PublishAsync(new BatchProcessingCompleted {...});
```

**Option C: Azure Service Bus Message**
```csharp
// Send messages
await _serviceBusClient.SendAsync(new ServiceBusMessage(...));
```

**Option D: Email/SMS Alert**
```csharp
// Send alerts
await _notificationService.SendEmailAsync(...);
```

**Status:** ⏳ Awaiting answer

**Recommendation:** REST API callback for immediate response, events for audit trail

**Action Required:** Provide callback URLs and authentication method

---

#### 3. Batch Timeout

**Question:** How long to wait before giving up on a batch?

**Scenarios:**
- Small batch (100 items): ~10 minutes
- Medium batch (500 items): ~30 minutes
- Large batch (1000 items): ~60 minutes
- Very large (2000+ items): ~2 hours

**Considerations:**
- External API call time (5-10s per item)
- Parallel processing (50 concurrent sagas)
- Network latency
- Retries

**Status:** ⏳ Awaiting answer

**Recommendation:** 1 hour for 1000 items, scale proportionally

**Action Required:** Confirm acceptable timeout duration

---

#### 4. Execution Failure Handling

**Question:** What if an item passes validation but fails execution?

**Example:**
```
Item #523: Valid organization, valid product line
          → Passes all validation ✓
          → EIS API call fails ✗ (EIS system down)
```

**Options:**

**Option A: Retry Automatically**
- Retry 3 times with backoff
- If still fails, mark as failed
- Continue with other items

**Option B: Fail Entire Batch**
- One failure stops everything
- Rollback processed items (if possible)
- Alert operations team

**Option C: Mark as Failed, Continue**
- Mark item as failed
- Continue processing others
- Report failures in completion summary

**Status:** ⏳ Awaiting answer

**Recommendation:** Option C (mark failed, continue) - most resilient

**Action Required:** Confirm failure handling strategy

---

### Recommended Architecture: Batch Coordinator Pattern

```
┌──────────────────────────────────────────────────────────┐
│ Entry Point (API/Event)                                  │
│ - Receives BillableFeed (1000 items)                     │
└────────────────┬─────────────────────────────────────────┘
                 │ Send: StartBatchProcessing
                 ↓
┌──────────────────────────────────────────────────────────┐
│ BatchCoordinatorSaga (Parent - tracks entire batch)     │
│ State:                                                   │
│ - CorrelationId: "BATCH-12345"                           │
│ - TotalItems: 1000                                       │
│ - ValidItems: 0                                          │
│ - InvalidItems: 0                                        │
│ - ProcessedItems: 0                                      │
│ - FailedItems: 0                                         │
└────────────────┬─────────────────────────────────────────┘
                 │ Send: ValidateBatchItems
                 ↓
┌──────────────────────────────────────────────────────────┐
│ BatchValidationHandler                                   │
│ - Validates ALL 1000 items                               │
│ - Applies business rules to each                         │
│ - Splits into valid (850) and invalid (150)              │
└────────┬──────────────────────────────┬─────────────────┘
         ↓ Valid                        ↓ Invalid
┌─────────────────────────┐   ┌──────────────────────────┐
│ For Each Valid Item:    │   │ Immediate Action:        │
│ - Send ProcessBillingItem│  │ - Publish rejection event│
│   (850 commands)         │   │ - Alert parent company   │
│ - Each starts child saga │   │ - Log to RejectionLog    │
└────────┬────────────────┘   └──────────────────────────┘
         ↓                              ↓
         │                    Time: 5 seconds
         │                    Parent notified of 150 rejections
         ↓
┌──────────────────────────────────────────────────────────┐
│ BillingItemSaga (Child - 850 concurrent instances)      │
│ - Enrichment                                             │
│ - Mapping                                                │
│ - Execution                                              │
│ - Reports completion to parent saga                      │
└────────────────┬─────────────────────────────────────────┘
                 │ As each completes: Send BillingItemProcessed
                 ↓
┌──────────────────────────────────────────────────────────┐
│ BatchCoordinatorSaga (tracking progress)                │
│ - ProcessedItems: 1, 2, 3... 850                         │
│ - When ProcessedItems + FailedItems == ValidItems:      │
│   → Batch complete!                                      │
└────────────────┬─────────────────────────────────────────┘
                 │ Time: 60 seconds (all items done)
                 ↓
┌──────────────────────────────────────────────────────────┐
│ Batch Completion Notification to Parent                 │
│ - CorrelationId: "BATCH-12345"                           │
│ - Total: 1000 items                                      │
│ - Processed: 850 successfully                            │
│ - Rejected: 150 (notified earlier)                       │
│ - Duration: 60 seconds                                   │
└──────────────────────────────────────────────────────────┘
```

---

### Implementation Components

#### 1. BatchCoordinatorSaga (NEW - Parent Saga)

```csharp
public class BatchCoordinatorSagaData : ContainSagaData
{
    public Guid BatchId { get; set; }
    public string CorrelationId { get; set; }

    // Tracking
    public int TotalItems { get; set; }
    public int ValidItems { get; set; }
    public int InvalidItems { get; set; }
    public int ProcessedItems { get; set; }
    public int FailedItems { get; set; }

    // Status
    public BatchStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class BatchCoordinatorSaga : Saga<BatchCoordinatorSagaData>,
    IAmStartedByMessages<StartBatchProcessing>,
    IHandleMessages<BatchValidationCompleted>,
    IHandleMessages<BillingItemProcessed>,
    IHandleMessages<BillingItemFailed>
{
    // Orchestrates entire batch
    // Tracks all items
    // Notifies when complete
}
```

**Responsibilities:**
- Starts batch processing
- Tracks validation completion
- Counts processed/failed items
- Detects batch completion
- Sends completion notification
- Handles timeout

---

#### 2. BatchValidationHandler (NEW)

```csharp
public class BatchValidationHandler : IHandleMessages<ValidateBatchItems>
{
    private readonly IBillableValidator _validator;
    private readonly IRejectionRepository _rejectionRepo;

    public async Task Handle(ValidateBatchItems message)
    {
        var validItems = new List<BillingDetailType>();
        var invalidItems = new List<(BillingDetailType, List<string>)>();

        // Validate each item
        foreach (var detail in message.BillingDetails)
        {
            var result = _validator.Validate(detail);

            if (result.IsValid)
                validItems.Add(detail);
            else
            {
                invalidItems.Add((detail, result.Errors));
                await _rejectionRepo.LogRejectionAsync(...);
            }
        }

        // Start processing valid items (parallel)
        foreach (var item in validItems)
        {
            await context.Send(new ProcessBillingItem { ... });
        }

        // Alert about invalid items (immediate)
        if (invalidItems.Any())
        {
            await context.Publish(new BillingItemsRejected
            {
                BatchId = message.BatchId,
                RejectedCount = invalidItems.Count,
                RejectedItems = invalidItems.Select(...)
            });
        }

        // Notify coordinator validation done
        await context.Send(new BatchValidationCompleted
        {
            BatchId = message.BatchId,
            ValidItems = validItems.Count,
            InvalidItems = invalidItems.Count
        });
    }
}
```

**Responsibilities:**
- Validates all items in batch
- Splits valid/invalid
- Starts processing for valid items
- Publishes rejection event immediately
- Logs all rejections

---

#### 3. BillingItemSaga (NEW - Child Saga)

```csharp
public class BillingItemSaga : Saga<BillingItemSagaData>,
    IAmStartedByMessages<ProcessBillingItem>
{
    // REUSES existing saga pattern:
    // - Enrichment stage
    // - Mapping stage
    // - Execution stage

    // Reports completion back to parent:
    await context.Send(new BillingItemProcessed
    {
        ItemId = Data.ItemId,
        BatchId = Data.BatchId
    });
}
```

**Responsibilities:**
- Processes ONE billing item
- Reuses existing enrichment/mapping/execution logic
- Reports completion to parent saga
- Reports failures to parent saga

---

#### 4. RejectionNotificationHandler (NEW)

```csharp
public class RejectionNotificationHandler :
    IHandleMessages<BillingItemsRejected>
{
    public async Task Handle(BillingItemsRejected message)
    {
        // Alert parent company immediately
        await _notifier.SendRejectionAlertAsync(new
        {
            correlationId = message.CorrelationId,
            batchId = message.BatchId,
            rejectedCount = message.RejectedCount,
            rejectedItems = message.RejectedItems,
            timestamp = DateTime.UtcNow
        });
    }
}
```

**Responsibilities:**
- Receives rejection events
- Alerts parent company (REST API / Event / Email)
- Logs notification sent
- Handles notification failures

---

### Database Schema (NEW)

```sql
-- Track batch-level processing
CREATE TABLE BatchProcessing (
    BatchId UNIQUEIDENTIFIER PRIMARY KEY,
    CorrelationId NVARCHAR(100) NOT NULL,
    TotalItems INT NOT NULL,
    ValidItems INT NOT NULL,
    InvalidItems INT NOT NULL,
    ProcessedItems INT NOT NULL,
    FailedItems INT NOT NULL,
    Status NVARCHAR(50) NOT NULL, -- Validating, Processing, Completed, Timeout
    StartedAt DATETIME2 NOT NULL,
    CompletedAt DATETIME2 NULL,
    Duration INT NULL, -- seconds

    INDEX IX_BatchProcessing_CorrelationId (CorrelationId),
    INDEX IX_BatchProcessing_Status (Status)
);

-- Store rejected items (NOT DLQ!)
CREATE TABLE RejectionLog (
    RejectionId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    BatchId UNIQUEIDENTIFIER NOT NULL,
    CorrelationId NVARCHAR(100) NOT NULL,
    Organization NVARCHAR(200),
    ProductLine NVARCHAR(200),
    TransactionType NVARCHAR(100),
    ValidationErrors NVARCHAR(MAX), -- JSON array
    RawData NVARCHAR(MAX), -- Full item JSON
    RejectedAt DATETIME2 NOT NULL,
    ParentNotified BIT DEFAULT 0,
    ParentNotifiedAt DATETIME2 NULL,

    FOREIGN KEY (BatchId) REFERENCES BatchProcessing(BatchId),
    INDEX IX_RejectionLog_BatchId (BatchId),
    INDEX IX_RejectionLog_CorrelationId (CorrelationId)
);

-- Track individual item processing
CREATE TABLE BatchItemProcessing (
    ItemId UNIQUEIDENTIFIER PRIMARY KEY,
    BatchId UNIQUEIDENTIFIER NOT NULL,
    Organization NVARCHAR(200),
    ProductLine NVARCHAR(200),
    Status NVARCHAR(50), -- Processing, Completed, Failed
    StartedAt DATETIME2,
    CompletedAt DATETIME2,
    ErrorMessage NVARCHAR(MAX),

    FOREIGN KEY (BatchId) REFERENCES BatchProcessing(BatchId),
    INDEX IX_BatchItemProcessing_BatchId (BatchId)
);
```

---

### Validation Service Interface (NEW)

```csharp
public interface IBillableValidator
{
    ValidationResult Validate(BillingDetailType billingDetail);
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public BillingDetailType Data { get; set; }
}

public class BillableValidator : IBillableValidator
{
    public ValidationResult Validate(BillingDetailType billingDetail)
    {
        var errors = new List<string>();

        // Rule 1: Organization required and valid
        if (string.IsNullOrEmpty(billingDetail.Organization))
            errors.Add("Organization is required");
        else if (!IsValidOrganization(billingDetail.Organization))
            errors.Add($"Invalid organization: {billingDetail.Organization}");

        // Rule 2: ProductLine valid
        if (!IsValidProductLine(billingDetail.ProductLine))
            errors.Add($"Invalid product line: {billingDetail.ProductLine}");

        // Rule 3: At least one invoice
        if (billingDetail.Invoices == null || !billingDetail.Invoices.Any())
            errors.Add("At least one invoice is required");

        // Rule 4: NetBill calculations correct
        if (!ValidateNetBillCalculations(billingDetail))
            errors.Add("NetBill calculations do not match invoices");

        // Rule 5: TransactionType valid
        if (!IsValidTransactionType(billingDetail.TransactionType))
            errors.Add($"Invalid transaction type: {billingDetail.TransactionType}");

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors,
            Data = billingDetail
        };
    }

    // TODO: Implement validation rules once business provides them
    private bool IsValidOrganization(string org) => throw new NotImplementedException();
    private bool IsValidProductLine(string line) => throw new NotImplementedException();
    private bool ValidateNetBillCalculations(BillingDetailType detail) => throw new NotImplementedException();
    private bool IsValidTransactionType(string type) => throw new NotImplementedException();
}
```

---

### Performance Estimates

**Batch Size: 1000 items**

**Timeline:**
```
Time  | Action                        | Status
------|-------------------------------|---------------------------
0s    | Batch received                | 1000 items
5s    | Validation complete           | 850 valid, 150 invalid
5s    | Parent notified (rejections)  | Immediate alert: 150 rejected
5-60s | Items processing (parallel)   | 850 sagas running
60s   | All items complete            | 850 processed
60s   | Parent notified (completion)  | Final summary sent
```

**Throughput:**
- Validation: ~200 items/second (5s for 1000)
- Processing: ~15 items/second (50 concurrent sagas)
- Total: ~60 seconds for 1000-item batch

**Scalability:**
- Increase concurrent saga limit (50 → 100)
- Scale out workers (more instances)
- Optimize database connections

---

### Testing Strategy

#### 1. Unit Tests
```csharp
[Test]
public async Task BillableValidator_InvalidOrganization_ReturnsError()
{
    var validator = new BillableValidator();
    var item = new BillingDetailType { Organization = "" };

    var result = validator.Validate(item);

    Assert.IsFalse(result.IsValid);
    Assert.Contains("Organization is required", result.Errors);
}
```

#### 2. Integration Tests
```csharp
[Test]
public async Task BatchProcessing_MixedValidity_ProcessesCorrectly()
{
    // Submit batch with 10 valid, 5 invalid items
    var result = await SubmitBillableFeed(batch);

    // Assert validation split
    Assert.AreEqual(10, result.ValidItems);
    Assert.AreEqual(5, result.InvalidItems);

    // Wait for completion
    await WaitForBatchCompletion(result.BatchId);

    // Assert final state
    var batchStatus = await GetBatchStatus(result.BatchId);
    Assert.AreEqual(10, batchStatus.ProcessedItems);
    Assert.AreEqual(5, batchStatus.InvalidItems);
}
```

#### 3. Load Tests
```csharp
[Test]
public async Task BatchProcessing_LargeBatch_CompletesInTime()
{
    // Submit 1000-item batch
    var batch = GenerateBillableFeed(1000);
    var startTime = DateTime.UtcNow;

    var result = await SubmitBillableFeed(batch);
    await WaitForBatchCompletion(result.BatchId);

    var duration = DateTime.UtcNow - startTime;

    // Should complete in under 2 minutes
    Assert.IsTrue(duration.TotalMinutes < 2);
}
```

---

### Estimated Effort

**With clear validation rules:**
- Design: 3 hours
- Implementation: 12 hours
- Testing: 4 hours
- Documentation: 1 hour
- **Total: 20 hours**

**With unclear validation rules:**
- Add 30% for rule discovery and iteration
- **Total: 26 hours**

---

### Risk Assessment

**Low Risk:**
- ✅ Architecture pattern proven (existing saga)
- ✅ Parent saga pattern is standard
- ✅ No external API changes

**Medium Risk:**
- ⚠️ Large batch performance (1000 items)
- ⚠️ Concurrent saga instances (850 at once)
- ⚠️ Database connection pool saturation

**High Risk:**
- ⚠️⚠️ Validation rules unclear (blocks implementation)
- ⚠️⚠️ Parent notification mechanism unknown

**Mitigation:**
- Load test with 1000-item batches
- Monitor database connections
- Implement circuit breakers
- Get validation rules ASAP

---

### Decision Points

#### Decision 1: Validation Timing
**Option A:** Validate all upfront (recommended)
**Option B:** Validate per item as processing
**Recommendation:** A (faster rejection feedback)

#### Decision 2: Notification Strategy
**Option A:** Immediate rejection + final summary (recommended)
**Option B:** Only final summary
**Recommendation:** A (faster feedback loop)

#### Decision 3: Failure Handling
**Option A:** Mark failed, continue (recommended)
**Option B:** Fail entire batch
**Recommendation:** A (more resilient)

---

### Questionnaire for Business Team

**Please provide the following information:**

1. **Validation Rules:**
   - What makes an Organization invalid?
   - What ProductLines are valid?
   - Valid TransactionTypes?
   - Invoice requirements?
   - NetBill calculation rules?
   - Any cross-field validations?

2. **Parent Notification:**
   - Callback URL for rejections: _____________
   - Callback URL for completion: _____________
   - Authentication method: _____________
   - Retry policy if callback fails: _____________

3. **Batch Characteristics:**
   - Typical batch size: _______ items
   - Maximum batch size: _______ items
   - Expected batches per day: _______ batches

4. **Timeout:**
   - Acceptable processing time: _______ minutes
   - Timeout threshold: _______ minutes

5. **Failure Handling:**
   - If one item fails execution, should we:
     - [ ] Continue with others (recommended)
     - [ ] Fail entire batch
     - [ ] Stop processing, alert operations

---

## Summary

**Feature 1: Event-Driven File Processing**
- ✅ Event mechanism confirmed (Azure Event Grid)
- ⏳ Awaiting 7 key details
- Estimated effort: 12 hours (with requirements)

**Feature 2: BillableFeed Batch Processing**
- ✅ Architecture designed (Batch Coordinator Pattern)
- ⏳ Awaiting validation rules and notification mechanism
- Estimated effort: 20 hours (with requirements)

**Total Estimated Effort:** 32 hours (with clear requirements)

**Next Steps:**
1. Send questionnaires to respective teams
2. Schedule requirement gathering sessions
3. Review and approve architecture designs
4. Begin implementation once requirements clear

---

*This document will be updated as requirements are clarified.*
