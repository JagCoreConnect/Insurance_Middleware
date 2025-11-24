// =============================================================================
// Extensible Validation Framework - Core Interfaces
// =============================================================================
// A highly customizable, rule-based validation framework that supports:
// - Single value validation
// - Multi-value/composite validation
// - Conditional validation
// - Rule chaining
// - Custom business rules
//
// EXTENSIBILITY:
// 1. Implement IValidationRule<T> for simple rules
// 2. Implement ICompositeValidationRule<T> for multi-field rules
// 3. Implement IConditionalValidationRule<T> for conditional rules
// 4. Use ValidationRuleBuilder for fluent rule creation
// =============================================================================

namespace InsuranceEIS.Application.Validation.Framework;

/// <summary>
/// Base interface for all validation rules
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public interface IValidationRule<in T>
{
    /// <summary>
    /// Unique identifier for this rule
    /// </summary>
    string RuleId { get; }

    /// <summary>
    /// Human-readable name of the rule
    /// </summary>
    string RuleName { get; }

    /// <summary>
    /// Description of what this rule validates
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Severity of validation failure (Error, Warning, Info)
    /// </summary>
    ValidationSeverity Severity { get; }

    /// <summary>
    /// Validates the given value
    /// </summary>
    /// <param name="value">The value to validate</param>
    /// <param name="context">Validation context with additional data</param>
    /// <returns>Validation result</returns>
    ValidationRuleResult Validate(T value, ValidationContext context);

    /// <summary>
    /// Determines if this rule should be executed based on context
    /// </summary>
    bool ShouldExecute(T value, ValidationContext context) => true;
}

/// <summary>
/// Interface for composite rules that validate multiple fields together
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public interface ICompositeValidationRule<in T> : IValidationRule<T>
{
    /// <summary>
    /// List of field names involved in this composite validation
    /// </summary>
    IReadOnlyList<string> InvolvedFields { get; }
}

/// <summary>
/// Interface for conditional validation rules
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public interface IConditionalValidationRule<in T> : IValidationRule<T>
{
    /// <summary>
    /// Condition that must be true for this rule to execute
    /// </summary>
    Func<T, ValidationContext, bool> Condition { get; }
}

/// <summary>
/// Async version of validation rule for rules that need external data
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public interface IAsyncValidationRule<in T> : IValidationRule<T>
{
    /// <summary>
    /// Async validation method
    /// </summary>
    Task<ValidationRuleResult> ValidateAsync(T value, ValidationContext context);
}

/// <summary>
/// Validation severity levels
/// </summary>
public enum ValidationSeverity
{
    /// <summary>
    /// Informational - validation passes but with notes
    /// </summary>
    Info = 0,

    /// <summary>
    /// Warning - validation passes but with concerns
    /// </summary>
    Warning = 1,

    /// <summary>
    /// Error - validation fails, item cannot be processed
    /// </summary>
    Error = 2,

    /// <summary>
    /// Critical - validation fails, entire batch may be affected
    /// </summary>
    Critical = 3
}

/// <summary>
/// Result of a single validation rule execution
/// </summary>
public class ValidationRuleResult
{
    /// <summary>
    /// Whether the validation passed
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Rule ID that was executed
    /// </summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>
    /// Rule name for display
    /// </summary>
    public string RuleName { get; set; } = string.Empty;

    /// <summary>
    /// Severity of the failure (if any)
    /// </summary>
    public ValidationSeverity Severity { get; set; }

    /// <summary>
    /// Error message if validation failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Field(s) that failed validation
    /// </summary>
    public List<string> FailedFields { get; set; } = new();

    /// <summary>
    /// Additional details about the failure
    /// </summary>
    public Dictionary<string, object>? Details { get; set; }

    /// <summary>
    /// Create a successful result
    /// </summary>
    public static ValidationRuleResult Success(string ruleId, string ruleName)
    {
        return new ValidationRuleResult
        {
            IsValid = true,
            RuleId = ruleId,
            RuleName = ruleName
        };
    }

    /// <summary>
    /// Create a failed result
    /// </summary>
    public static ValidationRuleResult Failure(
        string ruleId,
        string ruleName,
        string errorMessage,
        ValidationSeverity severity = ValidationSeverity.Error,
        params string[] failedFields)
    {
        return new ValidationRuleResult
        {
            IsValid = false,
            RuleId = ruleId,
            RuleName = ruleName,
            ErrorMessage = errorMessage,
            Severity = severity,
            FailedFields = failedFields.ToList()
        };
    }
}

/// <summary>
/// Context for validation - contains additional data and services
/// </summary>
public class ValidationContext
{
    /// <summary>
    /// Correlation ID for the batch being validated
    /// </summary>
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// Item index within the batch (for error reporting)
    /// </summary>
    public int ItemIndex { get; set; }

    /// <summary>
    /// Additional data that rules can use
    /// </summary>
    public Dictionary<string, object> Data { get; set; } = new();

    /// <summary>
    /// Service provider for rules that need external services
    /// </summary>
    public IServiceProvider? ServiceProvider { get; set; }

    /// <summary>
    /// Get typed data from context
    /// </summary>
    public T? GetData<T>(string key) where T : class
    {
        return Data.TryGetValue(key, out var value) ? value as T : null;
    }

    /// <summary>
    /// Set data in context
    /// </summary>
    public void SetData(string key, object value)
    {
        Data[key] = value;
    }

    /// <summary>
    /// Get service from provider
    /// </summary>
    public T? GetService<T>() where T : class
    {
        return ServiceProvider?.GetService(typeof(T)) as T;
    }
}

/// <summary>
/// Aggregate result of all validation rules
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// Whether all validations passed (no errors)
    /// </summary>
    public bool IsValid => !Errors.Any();

    /// <summary>
    /// Whether there are any warnings
    /// </summary>
    public bool HasWarnings => Warnings.Any();

    /// <summary>
    /// List of error results
    /// </summary>
    public List<ValidationRuleResult> Errors { get; set; } = new();

    /// <summary>
    /// List of warning results
    /// </summary>
    public List<ValidationRuleResult> Warnings { get; set; } = new();

    /// <summary>
    /// List of info results
    /// </summary>
    public List<ValidationRuleResult> Infos { get; set; } = new();

    /// <summary>
    /// All results combined
    /// </summary>
    public List<ValidationRuleResult> AllResults { get; set; } = new();

    /// <summary>
    /// The item that was validated
    /// </summary>
    public object? ValidatedItem { get; set; }

    /// <summary>
    /// Item index in batch
    /// </summary>
    public int ItemIndex { get; set; }

    /// <summary>
    /// Get all error messages
    /// </summary>
    public List<string> GetErrorMessages()
    {
        return Errors.Where(e => !string.IsNullOrEmpty(e.ErrorMessage))
                     .Select(e => e.ErrorMessage!)
                     .ToList();
    }

    /// <summary>
    /// Add a result to the appropriate collection
    /// </summary>
    public void AddResult(ValidationRuleResult result)
    {
        AllResults.Add(result);

        if (!result.IsValid)
        {
            switch (result.Severity)
            {
                case ValidationSeverity.Error:
                case ValidationSeverity.Critical:
                    Errors.Add(result);
                    break;
                case ValidationSeverity.Warning:
                    Warnings.Add(result);
                    break;
                case ValidationSeverity.Info:
                    Infos.Add(result);
                    break;
            }
        }
    }

    /// <summary>
    /// Create a successful result
    /// </summary>
    public static ValidationResult Success(object? item = null, int itemIndex = 0)
    {
        return new ValidationResult
        {
            ValidatedItem = item,
            ItemIndex = itemIndex
        };
    }
}
