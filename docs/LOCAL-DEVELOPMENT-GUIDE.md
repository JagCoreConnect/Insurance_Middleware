# Local Development Guide - NServiceBus Transports

This guide explains how to run the Insurance EIS Integration System locally without Azure Service Bus.

## Table of Contents

- [Quick Start](#quick-start)
- [Transport Options](#transport-options)
- [Learning Transport (Recommended for Development)](#learning-transport-recommended-for-development)
- [SQL Server Transport (Realistic Testing)](#sql-server-transport-realistic-testing)
- [Azure Service Bus (Production)](#azure-service-bus-production)
- [Switching Between Transports](#switching-between-transports)
- [Troubleshooting](#troubleshooting)

---

## Quick Start

### Option 1: Learning Transport (Easiest - No Setup Required)

1. **Configuration is already set** - `appsettings.json` is configured for Learning Transport by default
2. **Start the application**:
   ```bash
   cd src/InsuranceEIS.API
   dotnet run
   ```
3. **Run E2E tests**:
   ```bash
   cd test-data
   ./Test-E2E.ps1           # PowerShell
   # OR
   ./test-e2e.sh all        # Bash
   ```

That's it! Learning Transport requires **zero external dependencies**.

### Option 2: SQL Server Transport (More Realistic)

1. **Update `appsettings.json`**:
   ```json
   "NServiceBus": {
     "TransportType": "SqlServer"
   }
   ```
2. **Ensure SQL Server LocalDB is running**:
   ```bash
   sqllocaldb start mssqllocaldb
   ```
3. **Start the application** (it will create transport tables automatically):
   ```bash
   cd src/InsuranceEIS.API
   dotnet run
   ```

---

## Transport Options

NServiceBus supports multiple transport options. Choose based on your needs:

| Transport | Use Case | Dependencies | Persistence | Production Ready |
|-----------|----------|--------------|-------------|------------------|
| **Learning** | Local development, CI/CD | None | File-based | ❌ No |
| **SQL Server** | Realistic local testing | SQL Server LocalDB | Database tables | ✅ Yes (for SQL environments) |
| **Azure Service Bus** | Production, cloud deployments | Azure subscription | Cloud-native | ✅ Yes |

---

## Learning Transport (Recommended for Development)

### What is Learning Transport?

- **In-memory** message transport with file-based persistence
- **No external dependencies** - works immediately after `dotnet run`
- **Perfect for**:
  - Local development
  - CI/CD pipelines
  - Learning NServiceBus concepts
  - Quick prototyping

### How It Works

1. Messages are stored as **JSON files** in `.learningtransport/` directory
2. Each endpoint (queue) gets its own subdirectory
3. You can **inspect messages** by looking at the files
4. **Automatic cleanup** on application restart

### Configuration

**appsettings.json** (default):
```json
{
  "NServiceBus": {
    "TransportType": "Learning",
    "LearningTransportStorageDirectory": ".learningtransport"
  }
}
```

### Directory Structure

After running the application, you'll see:
```
.learningtransport/
├── InsuranceEIS/           # Main endpoint queue
├── error/                  # Dead-letter queue (failed messages)
└── audit/                  # Audit queue (successfully processed)
```

### Inspecting Messages

Messages are stored as `.json` files. You can view them:

```bash
# View pending messages
ls -la .learningtransport/InsuranceEIS/

# View message content
cat .learningtransport/InsuranceEIS/some-message-id.json
```

### Pros and Cons

✅ **Pros**:
- Zero setup required
- Fast development iteration
- Easy to debug (messages are files)
- No cloud costs

❌ **Cons**:
- Not production-ready
- Messages lost on directory deletion
- No distributed scenarios
- Single machine only

---

## SQL Server Transport (Realistic Testing)

### What is SQL Server Transport?

- Uses **SQL Server tables as queues**
- Messages stored in database rows
- **Perfect for**:
  - Production-like local testing
  - Transactional consistency testing
  - SQL Server production environments

### Prerequisites

1. **SQL Server LocalDB** (already included with Visual Studio)
2. **Connection string** in `appsettings.json`

### Configuration

**appsettings.json**:
```json
{
  "NServiceBus": {
    "TransportType": "SqlServer"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

### How It Works

1. NServiceBus creates tables in your database:
   ```
   [nsb].[InsuranceEIS]      -- Main queue
   [nsb].[error]             -- Dead-letter queue
   [nsb].[audit]             -- Audit queue
   ```

2. Messages are stored as rows in these tables
3. SQL transactions ensure **exactly-once delivery**
4. **EnableInstallers** creates tables automatically on first run

### Verifying Setup

Connect to your database and check tables:

```sql
-- Connect to database
USE InsuranceEIS;

-- List transport tables
SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_SCHEMA = 'nsb';

-- View pending messages
SELECT * FROM [nsb].[InsuranceEIS];

-- View saga state
SELECT * FROM [dbo].[FeedProcessingSaga];
```

### Starting SQL Server LocalDB

If LocalDB is not running:

```bash
# Start LocalDB instance
sqllocaldb start mssqllocaldb

# Check status
sqllocaldb info mssqllocaldb

# Create instance if needed
sqllocaldb create mssqllocaldb
```

### Pros and Cons

✅ **Pros**:
- Production-realistic behavior
- Transactional consistency
- Message persistence survives restarts
- Easy to inspect messages via SQL

❌ **Cons**:
- Requires SQL Server
- Slightly slower than in-memory
- More setup than Learning Transport

---

## Azure Service Bus (Production)

### What is Azure Service Bus?

- **Cloud-native** messaging service
- Fully managed by Azure
- **Required for production** deployments

### Prerequisites

1. **Azure subscription**
2. **Service Bus namespace** created in Azure Portal
3. **Connection string** from Azure

### Configuration

**appsettings.json** (or use environment variables):
```json
{
  "NServiceBus": {
    "TransportType": "AzureServiceBus"
  },
  "ConnectionStrings": {
    "AzureServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your-key"
  }
}
```

### Creating Azure Service Bus

#### Option 1: Azure Portal

1. Go to [Azure Portal](https://portal.azure.com)
2. Create new **Service Bus Namespace**
3. Copy connection string from **Shared access policies** → **RootManageSharedAccessKey**

#### Option 2: Azure CLI

```bash
# Login to Azure
az login

# Create resource group
az group create --name insurance-eis-rg --location eastus

# Create Service Bus namespace
az servicebus namespace create \
  --name insurance-eis-bus \
  --resource-group insurance-eis-rg \
  --location eastus \
  --sku Standard

# Get connection string
az servicebus namespace authorization-rule keys list \
  --resource-group insurance-eis-rg \
  --namespace-name insurance-eis-bus \
  --name RootManageSharedAccessKey \
  --query primaryConnectionString \
  --output tsv
```

### Costs

- **Standard Tier**: ~$10/month + messaging operations
- **Premium Tier**: Higher cost but better performance
- **Development**: Use Learning or SQL Transport to avoid costs

### Pros and Cons

✅ **Pros**:
- Production-grade reliability
- High availability (99.9% SLA)
- Supports distributed scenarios
- Advanced features (topics, subscriptions)

❌ **Cons**:
- Requires Azure subscription
- Costs money (even for development)
- Requires internet connection
- More complex setup

---

## Switching Between Transports

### Method 1: appsettings.json (Recommended for Local Dev)

Edit `src/InsuranceEIS.API/appsettings.json`:

```json
{
  "NServiceBus": {
    "TransportType": "Learning"  // Change to: Learning, SqlServer, or AzureServiceBus
  }
}
```

### Method 2: Environment Variables (Recommended for Production)

Set environment variable before running:

**PowerShell**:
```powershell
# Learning Transport
$env:NServiceBus__TransportType = "Learning"
dotnet run

# SQL Server Transport
$env:NServiceBus__TransportType = "SqlServer"
dotnet run

# Azure Service Bus
$env:NServiceBus__TransportType = "AzureServiceBus"
$env:ConnectionStrings__AzureServiceBus = "Endpoint=sb://..."
dotnet run
```

**Bash**:
```bash
# Learning Transport
export NServiceBus__TransportType=Learning
dotnet run

# SQL Server Transport
export NServiceBus__TransportType=SqlServer
dotnet run

# Azure Service Bus
export NServiceBus__TransportType=AzureServiceBus
export ConnectionStrings__AzureServiceBus="Endpoint=sb://..."
dotnet run
```

### Method 3: appsettings.Development.json

Create `appsettings.Development.json` (for local dev only):

```json
{
  "NServiceBus": {
    "TransportType": "Learning"
  }
}
```

This file is git-ignored and won't affect production.

---

## Troubleshooting

### Issue: Application won't start with Learning Transport

**Error**: `Could not load type 'LearningTransport'`

**Solution**:
- Learning Transport is included in NServiceBus 9.0+
- Run `dotnet restore` to ensure packages are installed
- Check that `NServiceBus` package version is 9.0.0 or higher

### Issue: SQL Server Transport tables not created

**Error**: `Invalid object name 'nsb.InsuranceEIS'`

**Solution**:
1. Ensure **EnableInstallers** is configured (already done in Program.cs)
2. Check SQL Server is running: `sqllocaldb start mssqllocaldb`
3. Verify connection string in appsettings.json
4. Check application logs for table creation errors

### Issue: Azure Service Bus connection fails

**Error**: `The remote name could not be resolved`

**Solution**:
1. Verify connection string is correct
2. Check internet connectivity
3. Ensure Service Bus namespace exists in Azure
4. Verify firewall isn't blocking port 5671/5672

### Issue: Messages not being processed

**Symptoms**: Feed stuck in "Pending" status

**Debugging Steps**:

1. **Check transport directory/tables**:
   ```bash
   # Learning Transport
   ls -la .learningtransport/InsuranceEIS/

   # SQL Server Transport
   SELECT * FROM [nsb].[InsuranceEIS];
   ```

2. **Check error queue**:
   ```bash
   # Learning Transport
   ls -la .learningtransport/error/

   # SQL Server Transport
   SELECT * FROM [nsb].[error];
   ```

3. **Check application logs**:
   ```bash
   tail -f logs/insuranceeis-*.txt
   ```

4. **Verify saga state**:
   ```sql
   SELECT * FROM [dbo].[FeedProcessingSaga];
   ```

### Issue: Permission denied on .learningtransport directory

**Error**: `Access to the path '.learningtransport' is denied`

**Solution**:
```bash
# Linux/Mac
chmod -R 755 .learningtransport

# Windows PowerShell (run as Administrator)
icacls .learningtransport /grant Users:F /t
```

---

## Recommended Workflow

### For Daily Development
1. Use **Learning Transport** (default configuration)
2. Quick iterations, no setup needed
3. Run E2E tests frequently

### For Pre-Production Testing
1. Switch to **SQL Server Transport**
2. Test transactional scenarios
3. Verify saga persistence

### For Production Deployment
1. Use **Azure Service Bus**
2. Deploy to Azure App Service or Container Apps
3. Configure connection strings via Azure Key Vault

---

## Next Steps

- **Run E2E Tests**: See [E2E-TESTING-GUIDE.md](../test-data/E2E-TESTING-GUIDE.md)
- **Configure Security**: See [.env.example](../.env.example)
- **Deploy to Azure**: See deployment documentation

---

## Additional Resources

- [NServiceBus Learning Transport Documentation](https://docs.particular.net/transports/learning/)
- [NServiceBus SQL Server Transport Documentation](https://docs.particular.net/transports/sql/)
- [NServiceBus Azure Service Bus Documentation](https://docs.particular.net/transports/azure-service-bus/)
- [Azure Service Bus Pricing](https://azure.microsoft.com/en-us/pricing/details/service-bus/)
