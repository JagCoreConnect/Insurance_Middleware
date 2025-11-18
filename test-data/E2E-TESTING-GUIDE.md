# Insurance EIS Integration System - E2E Testing Guide

This guide provides comprehensive instructions for testing the Insurance EIS Integration System end-to-end, including sample data and automated test scripts.

---

## 📋 Table of Contents

1. [Prerequisites](#prerequisites)
2. [System Architecture Flow](#system-architecture-flow)
3. [Sample Data Overview](#sample-data-overview)
4. [Running Automated Tests](#running-automated-tests)
5. [Manual Testing Steps](#manual-testing-steps)
6. [Expected Processing Flow](#expected-processing-flow)
7. [Troubleshooting](#troubleshooting)

---

## 🔧 Prerequisites

### Required Services

1. **SQL Server LocalDB** (or SQL Server)
   - Connection string: `Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;...`
   - Run database migrations

2. **Azure Service Bus** (or NServiceBus Learning Transport for testing)
   - Configure connection string in `appsettings.json` or environment variables

3. **.NET 8 SDK**
   - Download from: https://dot.microsoft.com/download/dotnet/8.0

### Running the Application

```bash
# Navigate to API project
cd src/InsuranceEIS.API

# Run the application
dotnet run

# Or with watch (auto-restart on changes)
dotnet watch run
```

The API should be running on: `https://localhost:5001`

### Testing Tools

**PowerShell (Windows):**
- PowerShell 7+ recommended
- No additional tools required

**Bash (Linux/Mac):**
- `curl` (usually pre-installed)
- `jq` for JSON parsing
  - Ubuntu/Debian: `sudo apt-get install jq`
  - macOS: `brew install jq`

---

## 🏗️ System Architecture Flow

The Insurance EIS Integration System processes feeds through these stages:

```
┌─────────────────────────────────────────────────────────────────────┐
│                        E2E Processing Flow                           │
└─────────────────────────────────────────────────────────────────────┘

1. CLIENT SUBMISSION
   ↓
   HTTP POST /api/feed
   Headers: X-API-Key
   Body: { "xmlContent": "...", "feedIdentifier": "..." }

2. API KEY AUTHENTICATION (401 if fail)
   ↓
   Validates X-API-Key header against configured keys

3. FLUENTVALIDATION (400 if fail)
   ↓
   - XML size limit (10 MB)
   - XML well-formedness
   - No dangerous XML patterns (XXE prevention)
   - Feed identifier format

4. XSD SCHEMA VALIDATION (400 if fail)
   ↓
   - Validates against PolicyFeed.xsd, BillingFeed.xsd, or ClaimsFeed.xsd
   - Checks required fields
   - Validates data types (dates, decimals, enums)

5. HTTP 202 ACCEPTED
   ↓
   Returns: { feedIdentifier, feedType, status: "Processing", feedProcessingLogId }

6. NSERVICEBUS SAGA ORCHESTRATION
   ↓
   ┌─────────────────────────────────────────────────────────┐
   │ Stage 1: VALIDATION (60s timeout)                       │
   │   - Parse XML                                            │
   │   - Validate business rules                             │
   │   - Publish ValidationCompletedEvent                    │
   └─────────────────────────────────────────────────────────┘
   ↓
   ┌─────────────────────────────────────────────────────────┐
   │ Stage 2: ENRICHMENT (180s timeout)                      │
   │   - Call parent company SDK                             │
   │   - Get policy, customer, billing details              │
   │   - Cache for 60 minutes                               │
   │   - Publish EnrichmentCompletedEvent                   │
   └─────────────────────────────────────────────────────────┘
   ↓
   ┌─────────────────────────────────────────────────────────┐
   │ Stage 3: MAPPING (60s timeout)                          │
   │   - Load mapping configuration from database           │
   │   - Transform source → EIS target format              │
   │   - Publish MappingCompletedEvent                      │
   └─────────────────────────────────────────────────────────┘
   ↓
   ┌─────────────────────────────────────────────────────────┐
   │ Stage 4: EIS EXECUTION (300s timeout)                   │
   │   - POST to EIS API endpoint                           │
   │   - Apply Polly resilience policies                    │
   │   - Publish EISExecutionCompletedEvent                 │
   └─────────────────────────────────────────────────────────┘
   ↓
7. SAGA COMPLETION
   ↓
   FeedProcessingLog.Status = "Completed"

8. CLIENT POLLING
   ↓
   HTTP GET /api/feed/{feedIdentifier}
   Returns: { status: "Completed", feedType, receivedAt, completedAt, ... }
```

**Total Processing Time:** ~5-30 seconds (depending on parent SDK and EIS response times)

---

## 📦 Sample Data Overview

### Valid Sample Files

Located in `test-data/` folder:

| File | Feed Type | Description | XSD Valid |
|------|-----------|-------------|-----------|
| `sample-policy-feed-valid.xml` | Policy | Complete policy with customer and coverages | ✅ Yes |
| `sample-billing-feed-valid.xml` | Billing | Billing invoice with line items | ✅ Yes |
| `sample-claims-feed-valid.xml` | Claims | Claim with claimant and adjuster info | ✅ Yes |

### Invalid/Attack Sample Files

| File | Purpose | Expected Result |
|------|---------|-----------------|
| `sample-policy-feed-invalid.xml` | Missing required fields | 400 Bad Request (XSD validation fail) |
| `sample-xxe-attack.xml` | XXE attack attempt | 400 Bad Request (FluentValidation blocks DOCTYPE) |

### Sample File Contents

**Policy Feed:**
```xml
<PolicyFeed transactionId="TXN-POL-001">
  <PolicyNumber>POL-2025-001234</PolicyNumber>
  <EffectiveDate>2025-01-01</EffectiveDate>
  <ExpirationDate>2026-01-01</ExpirationDate>
  <PolicyHolderName>John Smith</PolicyHolderName>
  <Premium>1850.00</Premium>
  <Status>Active</Status>
  <CustomerInfo>...</CustomerInfo>
  <Coverages>...</Coverages>
</PolicyFeed>
```

**Billing Feed:**
```xml
<BillingFeed transactionId="TXN-BILL-002">
  <AccountNumber>ACCT-45678</AccountNumber>
  <PolicyNumber>POL-2025-001234</PolicyNumber>
  <BillingDate>2025-01-15</BillingDate>
  <DueDate>2025-02-15</DueDate>
  <AmountDue>1850.00</AmountDue>
  <LineItems>...</LineItems>
  <PaymentInfo>...</PaymentInfo>
</BillingFeed>
```

**Claims Feed:**
```xml
<ClaimsFeed transactionId="TXN-CLM-003">
  <ClaimNumber>CLM-2025-5678</ClaimNumber>
  <PolicyNumber>POL-2025-001234</PolicyNumber>
  <DateOfLoss>2025-01-10</DateOfLoss>
  <ClaimStatus>Open</ClaimStatus>
  <Claimant>...</Claimant>
  <LossDescription>...</LossDescription>
  <Adjuster>...</Adjuster>
</ClaimsFeed>
```

---

## 🚀 Running Automated Tests

### PowerShell Script (Windows)

**Test All Feed Types:**
```powershell
cd test-data
.\Test-E2E.ps1
```

**Test Specific Feed Type:**
```powershell
.\Test-E2E.ps1 -FeedType Policy
.\Test-E2E.ps1 -FeedType Billing
.\Test-E2E.ps1 -FeedType Claims
```

**Test Invalid Feed:**
```powershell
.\Test-E2E.ps1 -TestInvalidFeed
```

**Test XXE Attack Prevention:**
```powershell
.\Test-E2E.ps1 -TestXXEAttack
```

**Custom Configuration:**
```powershell
.\Test-E2E.ps1 -BaseUrl "https://localhost:5001" `
               -ApiKey "your-api-key" `
               -MaxPollAttempts 60 `
               -PollIntervalSeconds 1
```

### Bash Script (Linux/Mac)

**Test All Feed Types:**
```bash
cd test-data
./test-e2e.sh all
```

**Test Specific Feed Type:**
```bash
./test-e2e.sh policy
./test-e2e.sh billing
./test-e2e.sh claims
```

**Test Invalid Feed:**
```bash
./test-e2e.sh invalid
```

**Test XXE Attack Prevention:**
```bash
./test-e2e.sh xxe
```

**Test API Authentication:**
```bash
./test-e2e.sh auth
```

**Custom Configuration:**
```bash
BASE_URL="https://localhost:5001" API_KEY="your-key" ./test-e2e.sh policy
```

---

## 🔧 Manual Testing Steps

### Step 1: Submit a Feed

**Using cURL:**

```bash
curl -X POST https://localhost:5001/api/feed \
  -H "X-API-Key: dev-api-key-12345-DO-NOT-USE-IN-PRODUCTION" \
  -H "Content-Type: application/json" \
  -d @- <<'EOF'
{
  "xmlContent": "<?xml version=\"1.0\" encoding=\"UTF-8\"?><PolicyFeed><PolicyNumber>POL-TEST-001</PolicyNumber><EffectiveDate>2025-01-01</EffectiveDate><ExpirationDate>2026-01-01</ExpirationDate></PolicyFeed>",
  "feedIdentifier": "MANUAL-TEST-001"
}
EOF
```

**Expected Response (HTTP 202 Accepted):**
```json
{
  "feedIdentifier": "MANUAL-TEST-001",
  "feedType": "Policy",
  "status": "Processing",
  "feedProcessingLogId": 123
}
```

### Step 2: Poll for Status

```bash
curl -X GET https://localhost:5001/api/feed/MANUAL-TEST-001 \
  -H "X-API-Key: dev-api-key-12345-DO-NOT-USE-IN-PRODUCTION"
```

**Expected Responses:**

**Processing:**
```json
{
  "feedIdentifier": "MANUAL-TEST-001",
  "feedType": "Policy",
  "status": "Enriching",
  "receivedAt": "2025-01-15T10:00:00Z",
  "completedAt": null,
  "retryCount": 0,
  "errorDetails": null
}
```

**Completed:**
```json
{
  "feedIdentifier": "MANUAL-TEST-001",
  "feedType": "Policy",
  "status": "Completed",
  "receivedAt": "2025-01-15T10:00:00Z",
  "completedAt": "2025-01-15T10:00:15Z",
  "retryCount": 0,
  "errorDetails": null
}
```

**Failed:**
```json
{
  "feedIdentifier": "MANUAL-TEST-001",
  "feedType": "Policy",
  "status": "Failed",
  "receivedAt": "2025-01-15T10:00:00Z",
  "completedAt": "2025-01-15T10:00:15Z",
  "retryCount": 3,
  "errorDetails": "EIS API returned 500 Internal Server Error"
}
```

---

## 📊 Expected Processing Flow

### Timeline

```
Time    | Stage           | Database Status      | HTTP Status
--------|-----------------|----------------------|-------------
T+0s    | Submit          | Received             | 202 Accepted
T+1s    | Validating      | Validating           | 200 (poll)
T+3s    | Enriching       | Enriching            | 200 (poll)
T+8s    | Mapping         | Mapping              | 200 (poll)
T+10s   | Executing       | Executing            | 200 (poll)
T+15s   | Completed       | Completed            | 200 (poll)
```

### Database Changes

You can monitor processing by querying the database:

```sql
-- View feed processing logs
SELECT
    Id,
    FeedIdentifier,
    FeedType,
    Status,
    ReceivedAt,
    CompletedAt,
    RetryCount,
    ErrorDetails
FROM FeedProcessingLogs
ORDER BY ReceivedAt DESC;

-- View saga state
SELECT * FROM ProcessInsuranceFeedSagaData
ORDER BY ReceivedAt DESC;

-- View processing audit trail
SELECT * FROM ProcessingAudit
WHERE FeedProcessingLogId = 123
ORDER BY AuditDate;
```

### Log Files

Monitor `logs/insuranceeis-{date}.txt` for detailed processing logs:

```
[10:00:00 INF] Feed MANUAL-TEST-001 submitted successfully
[10:00:01 INF] Saga started for feed MANUAL-TEST-001
[10:00:01 INF] Processing validation for feed MANUAL-TEST-001
[10:00:02 INF] Validation completed for feed MANUAL-TEST-001
[10:00:03 INF] Fetching policy details for POL-TEST-001 from parent company SDK
[10:00:06 INF] Enrichment completed with 0 warnings
[10:00:07 INF] Applying 15 field mappings for feed type Policy
[10:00:08 INF] Mapping completed for feed MANUAL-TEST-001
[10:00:10 INF] Executing EIS integration for feed type Policy to endpoint https://eis.example.com/api/policy
[10:00:14 INF] EIS integration successful for feed type Policy
[10:00:15 INF] EIS execution completed successfully for feed MANUAL-TEST-001
```

---

## 🧪 Testing Scenarios

### Scenario 1: Happy Path (Policy Feed)

**Expected:** Complete successfully in ~15 seconds

```bash
./test-e2e.sh policy
```

**Validation:**
- ✅ HTTP 202 Accepted
- ✅ XSD validation passes
- ✅ Saga completes all 5 stages
- ✅ Final status: "Completed"
- ✅ No errors in logs

### Scenario 2: Invalid Feed (Missing Required Fields)

**Expected:** Rejected immediately with HTTP 400

```bash
./test-e2e.sh invalid
```

**Validation:**
- ✅ HTTP 400 Bad Request
- ✅ XSD validation errors returned
- ✅ Feed never enters saga processing
- ✅ Error logged with validation details

### Scenario 3: XXE Attack

**Expected:** Blocked by FluentValidation with HTTP 400

```bash
./test-e2e.sh xxe
```

**Validation:**
- ✅ HTTP 400 Bad Request
- ✅ Error: "XML content contains potentially dangerous patterns"
- ✅ Attack blocked before XML parsing
- ✅ Security event logged

### Scenario 4: Unauthorized Access

**Expected:** Rejected with HTTP 401

```bash
curl -X POST https://localhost:5001/api/feed \
  -H "Content-Type: application/json" \
  -d '{"xmlContent": "<test/>"}'
```

**Validation:**
- ✅ HTTP 401 Unauthorized
- ✅ Error: "Valid API key required in X-API-Key header"
- ✅ Authentication failure logged

### Scenario 5: Retry on Transient Failure

**Expected:** Saga retries up to 3 times

**To Simulate:** Temporarily stop EIS API

**Validation:**
- ✅ Saga retries with exponential backoff (2s, 4s, 8s)
- ✅ `retryCount` increments
- ✅ Eventually succeeds or fails after 3 attempts
- ✅ Retry attempts logged

---

## 🔍 Troubleshooting

### Issue: Application doesn't start

**Check:**
```bash
# Verify .NET 8 SDK is installed
dotnet --version

# Check if port 5001 is available
netstat -ano | findstr :5001  # Windows
lsof -i :5001                 # Linux/Mac

# Review application logs
cat logs/insuranceeis-*.txt | tail -100
```

### Issue: HTTP 401 Unauthorized

**Cause:** Missing or invalid API key

**Fix:**
```bash
# Ensure X-API-Key header is present
curl -H "X-API-Key: dev-api-key-12345-DO-NOT-USE-IN-PRODUCTION" ...

# Verify API key in appsettings.json
cat src/InsuranceEIS.API/appsettings.json | grep -A 10 "ApiKeyAuthentication"
```

### Issue: HTTP 400 Bad Request (XSD validation)

**Cause:** XML doesn't match XSD schema

**Fix:**
- Check required fields against XSD schema in `src/InsuranceEIS.API/Schemas/`
- Validate data types (dates must be yyyy-MM-dd format)
- Check enum values (Status must be Active/Pending/Expired/Cancelled)

### Issue: Feed stuck in processing

**Check:**
1. **SQL Server:** Verify connection string is correct
2. **Azure Service Bus:** Check connection string and queue existence
3. **Saga Persistence:** Query database for saga state
   ```sql
   SELECT * FROM ProcessInsuranceFeedSagaData WHERE FeedIdentifier = 'MANUAL-TEST-001';
   ```
4. **Logs:** Review for timeout or error messages
   ```bash
   grep "MANUAL-TEST-001" logs/insuranceeis-*.txt
   ```

### Issue: NServiceBus not starting

**Common Causes:**
- Azure Service Bus connection string invalid
- SQL Server not running
- Missing NServiceBus tables

**Fix:**
```bash
# Enable NServiceBus installers (creates tables/queues automatically)
# Already enabled in Program.cs: endpointConfiguration.EnableInstallers();

# Verify tables created
SELECT * FROM sys.tables WHERE name LIKE '%NSB%' OR name LIKE '%Saga%';
```

---

## 📚 Additional Resources

- **XSD Schemas:** `src/InsuranceEIS.API/Schemas/`
- **API Documentation:** Swagger UI at https://localhost:5001/swagger
- **Architecture Docs:** `SOLUTION_ARCHITECTURE.md`
- **Quick Reference:** `QUICK_REFERENCE.md`
- **Project Docs:** `src/*/PROJECT_OVERVIEW.md`

---

## ✅ Test Checklist

Use this checklist to verify system functionality:

- [ ] Application starts without errors
- [ ] Swagger UI accessible at `/swagger`
- [ ] Health check returns 200 OK at `/health`
- [ ] SQL Server connection successful
- [ ] Azure Service Bus connection successful
- [ ] Valid Policy feed completes successfully
- [ ] Valid Billing feed completes successfully
- [ ] Valid Claims feed completes successfully
- [ ] Invalid feed rejected with 400 Bad Request
- [ ] XXE attack blocked with 400 Bad Request
- [ ] Missing API key rejected with 401 Unauthorized
- [ ] Invalid API key rejected with 401 Unauthorized
- [ ] Feed status polling returns correct status
- [ ] Saga completes all 5 stages
- [ ] Logs show expected processing flow
- [ ] Database records created correctly
- [ ] Retry logic works for transient failures

---

**Happy Testing!** 🎉

For questions or issues, review the documentation or check the logs for detailed error messages.
