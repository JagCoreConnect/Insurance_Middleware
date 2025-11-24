# NServiceBus Transport Quick Reference

## ⚡ Quick Start Commands

### Use Learning Transport (Default - No Setup)
```bash
cd src/InsuranceEIS.API
dotnet run
```

### Use SQL Server Transport
```json
// Edit appsettings.json
"NServiceBus": { "TransportType": "SqlServer" }
```
```bash
sqllocaldb start mssqllocaldb
cd src/InsuranceEIS.API
dotnet run
```

### Use Azure Service Bus
```json
// Edit appsettings.json
"NServiceBus": { "TransportType": "AzureServiceBus" }
```

---

## 📊 Transport Comparison

| Feature | Learning | SQL Server | Azure Service Bus |
|---------|----------|------------|-------------------|
| **Setup Time** | 0 minutes | 2 minutes | 15-30 minutes |
| **Dependencies** | None | SQL Server LocalDB | Azure subscription |
| **Cost** | Free | Free (local) | ~$10/month |
| **Production Ready** | ❌ No | ✅ Yes | ✅ Yes |
| **Message Storage** | Files (`.learningtransport/`) | Database tables | Azure cloud |
| **Best For** | Development, Testing | Realistic testing | Production |

---

## 🔧 Configuration Examples

### appsettings.json

```json
{
  "NServiceBus": {
    "TransportType": "Learning",  // Change to: Learning | SqlServer | AzureServiceBus
    "LearningTransportStorageDirectory": ".learningtransport"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;Trusted_Connection=True",
    "AzureServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=..."
  }
}
```

### Environment Variables

**PowerShell:**
```powershell
$env:NServiceBus__TransportType = "Learning"     # or SqlServer or AzureServiceBus
```

**Bash:**
```bash
export NServiceBus__TransportType=Learning       # or SqlServer or AzureServiceBus
```

---

## 🐛 Debugging Messages

### Learning Transport
```bash
# View pending messages
ls -la .learningtransport/InsuranceEIS/

# View failed messages
ls -la .learningtransport/error/

# Inspect message content
cat .learningtransport/InsuranceEIS/*.json
```

### SQL Server Transport
```sql
-- View pending messages
SELECT * FROM [nsb].[InsuranceEIS];

-- View failed messages
SELECT * FROM [nsb].[error];

-- View saga state
SELECT * FROM [dbo].[FeedProcessingSaga];
```

### Azure Service Bus
```bash
# Use Azure Portal Service Bus Explorer
# OR Azure CLI
az servicebus queue show \
  --resource-group your-rg \
  --namespace-name your-namespace \
  --name InsuranceEIS
```

---

## 🎯 When to Use Each Transport

### Learning Transport ✅
- ✅ Local development
- ✅ CI/CD pipelines
- ✅ Learning NServiceBus
- ✅ Quick prototyping
- ❌ Production

### SQL Server Transport ✅
- ✅ Production (SQL Server environments)
- ✅ Realistic local testing
- ✅ Transactional scenarios
- ✅ On-premises deployments
- ⚠️ Requires SQL Server

### Azure Service Bus ✅
- ✅ Production (cloud)
- ✅ Distributed systems
- ✅ High availability (99.9% SLA)
- ✅ Advanced messaging features
- ⚠️ Requires Azure subscription
- ⚠️ Costs money

---

## 📝 Common Tasks

### Switch to Learning Transport
```json
// appsettings.json
"NServiceBus": { "TransportType": "Learning" }
```

### Switch to SQL Server Transport
```json
// appsettings.json
"NServiceBus": { "TransportType": "SqlServer" }
```
```bash
sqllocaldb start mssqllocaldb
```

### Clear Learning Transport Messages
```bash
rm -rf .learningtransport/InsuranceEIS/*
```

### Clear SQL Server Transport Messages
```sql
DELETE FROM [nsb].[InsuranceEIS];
DELETE FROM [nsb].[error];
```

### View Application Logs
```bash
tail -f logs/insuranceeis-*.txt
```

---

## 🚀 E2E Testing

All transports work with the E2E test scripts:

```bash
cd test-data

# PowerShell
.\Test-E2E.ps1                    # Test all feeds
.\Test-E2E.ps1 -FeedType Policy   # Test specific feed

# Bash
./test-e2e.sh all                 # Test all feeds
./test-e2e.sh policy              # Test specific feed
```

---

## 📚 More Information

- Full guide: [LOCAL-DEVELOPMENT-GUIDE.md](LOCAL-DEVELOPMENT-GUIDE.md)
- E2E testing: [E2E-TESTING-GUIDE.md](../test-data/E2E-TESTING-GUIDE.md)
- Environment setup: [.env.example](../.env.example)
