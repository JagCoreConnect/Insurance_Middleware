# Database Migration Scripts

This directory contains SQL Server migration scripts for the Insurance EIS Integration system.

## Scripts

- **001_InitialSchema.sql**: Creates the initial database schema including all tables, indexes, and seed data

## Running Migrations

### Using SQL Server Management Studio (SSMS)

1. Open SSMS and connect to your SQL Server instance
2. Create a new database named `InsuranceEIS`
3. Open the migration script
4. Execute the script against the `InsuranceEIS` database

### Using sqlcmd

```bash
sqlcmd -S (localdb)\mssqllocaldb -d InsuranceEIS -i 001_InitialSchema.sql
```

### Using Entity Framework Core

Alternatively, you can use EF Core migrations:

```bash
cd src/InsuranceEIS.Persistence
dotnet ef migrations add InitialCreate --startup-project ../InsuranceEIS.API
dotnet ef database update --startup-project ../InsuranceEIS.API
```

## Tables

- **FeedProcessingLogs**: Stores feed processing information
- **ProcessingAudits**: Audit trail for each processing step
- **MappingConfigurations**: Field mapping configurations
- **EnrichmentCaches**: Cached data from parent company SDK
- **IntegrationErrorLogs**: Error logging for all integrations
