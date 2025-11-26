// =============================================================================
// BillingDetailType Validation Rules - Customizable Business Rules
// =============================================================================
// These are placeholder/boilerplate validation rules for BillingDetailType.
// CUSTOMIZE THESE RULES to match your actual business requirements.
//
// HOW TO CUSTOMIZE:
// 1. Modify the allowed values in AllowedOrganizations, AllowedProductLines, etc.
// 2. Add new rules by inheriting from BaseValidationRule<BillingDetailType>
// 3. Use LambdaValidationRule for quick inline rules
// 4. Combine multiple conditions in CompositeValidationRule
// 5. Add configuration-driven rules that read from appsettings.json or database
// =============================================================================

using InsuranceEIS.Application.Validation.Framework;
using InsuranceEIS.Domain.Models.Billable;
using Microsoft.Extensions.DependencyInjection;

namespace InsuranceEIS.Application.Validation.Rules;

// =============================================================================
// CONFIGURATION-DRIVEN RULE SETTINGS
// =============================================================================
// These settings can be loaded from configuration or database

/// <summary>
/// Configuration for BillingDetail validation rules
/// Can be loaded from appsettings.json or database for flexibility
/// </summary>
public class BillingDetailValidationConfig
{
    /// <summary>
    /// List of valid organization codes/names
    /// TODO: Load from database or configuration
    /// </summary>
    public HashSet<string> AllowedOrganizations { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "ACME_CORP",
        "GLOBAL_INS",
        "REGIONAL_MUTUAL",
        "PACIFIC_UNDERWRITERS",
        // Add more organizations as needed
    };

    /// <summary>
    /// List of valid product lines
    /// TODO: Load from database or configuration
    /// </summary>
    public HashSet<string> AllowedProductLines { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "AUTO",
        "HOME",
        "COMMERCIAL",
        "LIFE",
        "HEALTH",
        "UMBRELLA",
        "WORKERS_COMP",
        // Add more product lines as needed
    };

    /// <summary>
    /// List of valid transaction types
    /// </summary>
    public HashSet<string> AllowedTransactionTypes { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "NEW",
        "UPDATE",
        "CANCEL",
        "ADJUST",
        "RENEW",
        "REINSTATE",
        "ENDORSE"
    };

    /// <summary>
    /// Valid combinations of Organization + ProductLine
    /// TODO: Load from database for complex business rules
    /// </summary>
    public Dictionary<string, HashSet<string>> OrganizationProductLineMapping { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ACME_CORP"] = new(StringComparer.OrdinalIgnoreCase) { "AUTO", "HOME", "COMMERCIAL" },
        ["GLOBAL_INS"] = new(StringComparer.OrdinalIgnoreCase) { "LIFE", "HEALTH" },
        ["REGIONAL_MUTUAL"] = new(StringComparer.OrdinalIgnoreCase) { "AUTO", "HOME" },
        // Add more mappings as needed
    };

    /// <summary>
    /// Minimum invoice amount threshold
    /// </summary>
    public decimal MinimumInvoiceAmount { get; set; } = 0.01m;

    /// <summary>
    /// Maximum invoice amount threshold
    /// </summary>
    public decimal MaximumInvoiceAmount { get; set; } = 10_000_000m;

    /// <summary>
    /// Tolerance for amount matching between invoices and net bills
    /// </summary>
    public decimal AmountMatchTolerance { get; set; } = 0.01m;
}

// =============================================================================
// INDIVIDUAL VALIDATION RULES
// =============================================================================

/// <summary>
/// Validates that Organization is not empty and is in the allowed list
/// </summary>
public class OrganizationValidationRule : BaseValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_Organization";
    public override string RuleName => "Organization Validation";
    public override string Description => "Validates Organization is valid and allowed";

    public OrganizationValidationRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        // Check not empty
        if (string.IsNullOrWhiteSpace(value.Organization))
        {
            return Failure("Organization is required", "Organization");
        }

        // Check in allowed list
        if (!_config.AllowedOrganizations.Contains(value.Organization))
        {
            return Failure(
                $"Organization '{value.Organization}' is not recognized. " +
                $"Valid organizations: {string.Join(", ", _config.AllowedOrganizations.Take(5))}...",
                "Organization");
        }

        return Success();
    }
}

/// <summary>
/// Validates that ProductLine is valid and allowed
/// </summary>
public class ProductLineValidationRule : BaseValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_ProductLine";
    public override string RuleName => "Product Line Validation";
    public override string Description => "Validates ProductLine is valid and allowed";

    public ProductLineValidationRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(value.ProductLine))
        {
            return Failure("ProductLine is required", "ProductLine");
        }

        if (!_config.AllowedProductLines.Contains(value.ProductLine))
        {
            return Failure(
                $"ProductLine '{value.ProductLine}' is not recognized. " +
                $"Valid product lines: {string.Join(", ", _config.AllowedProductLines)}",
                "ProductLine");
        }

        return Success();
    }
}

/// <summary>
/// Validates that TransactionType is valid
/// </summary>
public class TransactionTypeValidationRule : BaseValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_TransactionType";
    public override string RuleName => "Transaction Type Validation";

    public TransactionTypeValidationRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(value.TransactionType))
        {
            return Failure("TransactionType is required", "TransactionType");
        }

        if (!_config.AllowedTransactionTypes.Contains(value.TransactionType))
        {
            return Failure(
                $"TransactionType '{value.TransactionType}' is not valid. " +
                $"Valid types: {string.Join(", ", _config.AllowedTransactionTypes)}",
                "TransactionType");
        }

        return Success();
    }
}

/// <summary>
/// COMPOSITE RULE: Validates that Organization + ProductLine combination is allowed
/// This is an example of a multi-field business rule
/// </summary>
public class OrganizationProductLineCombinationRule : CompositeValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_OrgProductLine_Combination";
    public override string RuleName => "Organization-ProductLine Combination Validation";
    public override string Description => "Validates that the Organization is allowed to use the specified ProductLine";
    public override IReadOnlyList<string> InvolvedFields => new[] { "Organization", "ProductLine" };

    public OrganizationProductLineCombinationRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        // Skip if either field is empty (let individual rules handle that)
        if (string.IsNullOrWhiteSpace(value.Organization) || string.IsNullOrWhiteSpace(value.ProductLine))
        {
            return Success();
        }

        // Check if organization has mapping defined
        if (_config.OrganizationProductLineMapping.TryGetValue(value.Organization, out var allowedProductLines))
        {
            if (!allowedProductLines.Contains(value.ProductLine))
            {
                return Failure(
                    $"Organization '{value.Organization}' is not authorized for ProductLine '{value.ProductLine}'. " +
                    $"Allowed product lines for this organization: {string.Join(", ", allowedProductLines)}",
                    "Organization", "ProductLine");
            }
        }
        // If no mapping defined, allow any combination (flexible)

        return Success();
    }
}

/// <summary>
/// Validates that at least one Invoice exists
/// </summary>
public class InvoiceRequiredRule : BaseValidationRule<BillingDetailType>
{
    public override string RuleId => "BDT_Invoice_Required";
    public override string RuleName => "Invoice Required Validation";

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        if (value.Invoices == null || !value.Invoices.Any())
        {
            return Failure("At least one Invoice is required", "Invoices");
        }

        return Success();
    }
}

/// <summary>
/// Validates Invoice amounts are within acceptable range
/// </summary>
public class InvoiceAmountValidationRule : BaseValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_Invoice_Amount";
    public override string RuleName => "Invoice Amount Validation";

    public InvoiceAmountValidationRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        if (value.Invoices == null || !value.Invoices.Any())
        {
            return Success(); // Let InvoiceRequiredRule handle empty invoices
        }

        var invalidInvoices = value.Invoices
            .Where(i => i.Amount < _config.MinimumInvoiceAmount || i.Amount > _config.MaximumInvoiceAmount)
            .ToList();

        if (invalidInvoices.Any())
        {
            var details = string.Join(", ",
                invalidInvoices.Select(i => $"Invoice {i.InvoiceNumber}: {i.Amount:C}"));

            return Failure(
                $"Invoice amounts must be between {_config.MinimumInvoiceAmount:C} and {_config.MaximumInvoiceAmount:C}. " +
                $"Invalid invoices: {details}",
                "Invoices");
        }

        return Success();
    }
}

/// <summary>
/// COMPOSITE RULE: Validates that NetBill totals match Invoice totals
/// Example of cross-collection validation
/// </summary>
public class InvoiceNetBillMatchRule : CompositeValidationRule<BillingDetailType>
{
    private readonly BillingDetailValidationConfig _config;

    public override string RuleId => "BDT_Invoice_NetBill_Match";
    public override string RuleName => "Invoice-NetBill Total Match Validation";
    public override string Description => "Validates that total Invoice amounts match total NetBill amounts";
    public override IReadOnlyList<string> InvolvedFields => new[] { "Invoices", "NetBills" };

    public InvoiceNetBillMatchRule(BillingDetailValidationConfig config)
    {
        _config = config;
    }

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        // Skip if either collection is empty
        if (value.Invoices == null || !value.Invoices.Any())
        {
            return Success();
        }

        if (value.NetBills == null || !value.NetBills.Any())
        {
            return Success();
        }

        var invoiceTotal = value.Invoices.Sum(i => i.Amount);
        var netBillTotal = value.NetBills.Sum(n => n.NetAmount);

        if (Math.Abs(invoiceTotal - netBillTotal) > _config.AmountMatchTolerance)
        {
            return Failure(
                $"Invoice total ({invoiceTotal:C}) does not match NetBill total ({netBillTotal:C}). " +
                $"Difference: {Math.Abs(invoiceTotal - netBillTotal):C}",
                "Invoices", "NetBills");
        }

        return Success();
    }
}

/// <summary>
/// Validates Invoice dates are logical (InvoiceDate before DueDate)
/// </summary>
public class InvoiceDateValidationRule : BaseValidationRule<BillingDetailType>
{
    public override string RuleId => "BDT_Invoice_Date";
    public override string RuleName => "Invoice Date Validation";
    public override ValidationSeverity Severity => ValidationSeverity.Warning; // Warning, not error

    public override ValidationRuleResult Validate(BillingDetailType value, ValidationContext context)
    {
        if (value.Invoices == null || !value.Invoices.Any())
        {
            return Success();
        }

        var invalidInvoices = value.Invoices
            .Where(i => i.InvoiceDate > i.DueDate)
            .ToList();

        if (invalidInvoices.Any())
        {
            var details = string.Join(", ",
                invalidInvoices.Select(i => $"Invoice {i.InvoiceNumber}: Date={i.InvoiceDate:d}, Due={i.DueDate:d}"));

            return Failure(
                $"Invoice date should be before or equal to due date. Invalid invoices: {details}",
                "Invoices");
        }

        return Success();
    }
}

// =============================================================================
// RULE REGISTRATION HELPER
// =============================================================================

/// <summary>
/// Extension methods for registering BillingDetailType validation rules
/// </summary>
public static class BillingDetailValidationRulesExtensions
{
    /// <summary>
    /// Register all BillingDetailType validation rules with DI container
    /// </summary>
    public static IServiceCollection AddBillingDetailValidationRules(
        this IServiceCollection services,
        BillingDetailValidationConfig? config = null)
    {
        // Register configuration
        var validationConfig = config ?? new BillingDetailValidationConfig();
        services.AddSingleton(validationConfig);

        // Register individual rules
        services.AddSingleton<IValidationRule<BillingDetailType>, OrganizationValidationRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, ProductLineValidationRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, TransactionTypeValidationRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, OrganizationProductLineCombinationRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, InvoiceRequiredRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, InvoiceAmountValidationRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, InvoiceNetBillMatchRule>();
        services.AddSingleton<IValidationRule<BillingDetailType>, InvoiceDateValidationRule>();

        // Register the validation engine
        services.AddSingleton<IValidationRuleEngine<BillingDetailType>, ValidationRuleEngine<BillingDetailType>>();

        return services;
    }
}
