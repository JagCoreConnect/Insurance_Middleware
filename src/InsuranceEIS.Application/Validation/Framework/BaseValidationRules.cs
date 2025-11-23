// =============================================================================
// Base Validation Rules - Reusable Building Blocks
// =============================================================================
// These are base classes and common rules that can be extended or combined
// to create complex business validation logic.
//
// HOW TO EXTEND:
// 1. Inherit from BaseValidationRule<T> for simple rules
// 2. Inherit from CompositeValidationRule<T> for multi-field rules
// 3. Use LambdaValidationRule<T> for quick inline rules
// 4. Combine rules using ValidationRuleBuilder
// =============================================================================

using System.Text.RegularExpressions;

namespace InsuranceEIS.Application.Validation.Framework;

/// <summary>
/// Base class for all validation rules - provides common functionality
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public abstract class BaseValidationRule<T> : IValidationRule<T>
{
    public abstract string RuleId { get; }
    public abstract string RuleName { get; }
    public virtual string Description => RuleName;
    public virtual ValidationSeverity Severity => ValidationSeverity.Error;

    public abstract ValidationRuleResult Validate(T value, ValidationContext context);

    public virtual bool ShouldExecute(T value, ValidationContext context) => true;

    /// <summary>
    /// Helper to create a success result
    /// </summary>
    protected ValidationRuleResult Success()
    {
        return ValidationRuleResult.Success(RuleId, RuleName);
    }

    /// <summary>
    /// Helper to create a failure result
    /// </summary>
    protected ValidationRuleResult Failure(string message, params string[] failedFields)
    {
        return ValidationRuleResult.Failure(RuleId, RuleName, message, Severity, failedFields);
    }
}

/// <summary>
/// Base class for composite rules that validate multiple fields together
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public abstract class CompositeValidationRule<T> : BaseValidationRule<T>, ICompositeValidationRule<T>
{
    public abstract IReadOnlyList<string> InvolvedFields { get; }
}

/// <summary>
/// Lambda-based validation rule for quick inline rules
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public class LambdaValidationRule<T> : BaseValidationRule<T>
{
    private readonly string _ruleId;
    private readonly string _ruleName;
    private readonly string _description;
    private readonly Func<T, ValidationContext, bool> _validationFunc;
    private readonly Func<T, string> _errorMessageFunc;
    private readonly ValidationSeverity _severity;
    private readonly Func<T, ValidationContext, bool>? _conditionFunc;
    private readonly string[] _involvedFields;

    public override string RuleId => _ruleId;
    public override string RuleName => _ruleName;
    public override string Description => _description;
    public override ValidationSeverity Severity => _severity;

    public LambdaValidationRule(
        string ruleId,
        string ruleName,
        Func<T, ValidationContext, bool> validationFunc,
        Func<T, string> errorMessageFunc,
        ValidationSeverity severity = ValidationSeverity.Error,
        string? description = null,
        Func<T, ValidationContext, bool>? condition = null,
        params string[] involvedFields)
    {
        _ruleId = ruleId;
        _ruleName = ruleName;
        _validationFunc = validationFunc;
        _errorMessageFunc = errorMessageFunc;
        _severity = severity;
        _description = description ?? ruleName;
        _conditionFunc = condition;
        _involvedFields = involvedFields;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        if (_validationFunc(value, context))
        {
            return Success();
        }

        return Failure(_errorMessageFunc(value), _involvedFields);
    }

    public override bool ShouldExecute(T value, ValidationContext context)
    {
        return _conditionFunc?.Invoke(value, context) ?? true;
    }
}

// =============================================================================
// Common Reusable Rules
// =============================================================================

/// <summary>
/// Rule that validates a string field is not empty
/// </summary>
public class RequiredStringRule<T> : BaseValidationRule<T>
{
    private readonly string _fieldName;
    private readonly Func<T, string?> _fieldSelector;

    public override string RuleId => $"Required_{_fieldName}";
    public override string RuleName => $"{_fieldName} is required";

    public RequiredStringRule(string fieldName, Func<T, string?> fieldSelector)
    {
        _fieldName = fieldName;
        _fieldSelector = fieldSelector;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var fieldValue = _fieldSelector(value);

        if (string.IsNullOrWhiteSpace(fieldValue))
        {
            return Failure($"{_fieldName} is required and cannot be empty", _fieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates a string field matches a pattern
/// </summary>
public class RegexPatternRule<T> : BaseValidationRule<T>
{
    private readonly string _fieldName;
    private readonly Func<T, string?> _fieldSelector;
    private readonly Regex _pattern;
    private readonly string _patternDescription;

    public override string RuleId => $"Pattern_{_fieldName}";
    public override string RuleName => $"{_fieldName} format validation";

    public RegexPatternRule(
        string fieldName,
        Func<T, string?> fieldSelector,
        string pattern,
        string patternDescription)
    {
        _fieldName = fieldName;
        _fieldSelector = fieldSelector;
        _pattern = new Regex(pattern, RegexOptions.Compiled);
        _patternDescription = patternDescription;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var fieldValue = _fieldSelector(value);

        if (string.IsNullOrEmpty(fieldValue))
        {
            return Success(); // Use RequiredStringRule for empty check
        }

        if (!_pattern.IsMatch(fieldValue))
        {
            return Failure($"{_fieldName} must match format: {_patternDescription}", _fieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates a numeric field is within a range
/// </summary>
public class NumericRangeRule<T> : BaseValidationRule<T>
{
    private readonly string _fieldName;
    private readonly Func<T, decimal> _fieldSelector;
    private readonly decimal _min;
    private readonly decimal _max;

    public override string RuleId => $"Range_{_fieldName}";
    public override string RuleName => $"{_fieldName} range validation";

    public NumericRangeRule(
        string fieldName,
        Func<T, decimal> fieldSelector,
        decimal min,
        decimal max)
    {
        _fieldName = fieldName;
        _fieldSelector = fieldSelector;
        _min = min;
        _max = max;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var fieldValue = _fieldSelector(value);

        if (fieldValue < _min || fieldValue > _max)
        {
            return Failure($"{_fieldName} must be between {_min} and {_max}. Value: {fieldValue}", _fieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates a collection has at least one item
/// </summary>
public class CollectionNotEmptyRule<T, TItem> : BaseValidationRule<T>
{
    private readonly string _fieldName;
    private readonly Func<T, IEnumerable<TItem>?> _fieldSelector;

    public override string RuleId => $"NotEmpty_{_fieldName}";
    public override string RuleName => $"{_fieldName} must not be empty";

    public CollectionNotEmptyRule(string fieldName, Func<T, IEnumerable<TItem>?> fieldSelector)
    {
        _fieldName = fieldName;
        _fieldSelector = fieldSelector;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var collection = _fieldSelector(value);

        if (collection == null || !collection.Any())
        {
            return Failure($"{_fieldName} must contain at least one item", _fieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates a value is in an allowed list
/// </summary>
public class AllowedValuesRule<T> : BaseValidationRule<T>
{
    private readonly string _fieldName;
    private readonly Func<T, string?> _fieldSelector;
    private readonly HashSet<string> _allowedValues;
    private readonly bool _caseSensitive;

    public override string RuleId => $"AllowedValues_{_fieldName}";
    public override string RuleName => $"{_fieldName} allowed values validation";

    public AllowedValuesRule(
        string fieldName,
        Func<T, string?> fieldSelector,
        IEnumerable<string> allowedValues,
        bool caseSensitive = false)
    {
        _fieldName = fieldName;
        _fieldSelector = fieldSelector;
        _caseSensitive = caseSensitive;
        _allowedValues = caseSensitive
            ? new HashSet<string>(allowedValues)
            : new HashSet<string>(allowedValues, StringComparer.OrdinalIgnoreCase);
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var fieldValue = _fieldSelector(value);

        if (string.IsNullOrEmpty(fieldValue))
        {
            return Success(); // Use RequiredStringRule for empty check
        }

        if (!_allowedValues.Contains(fieldValue))
        {
            return Failure(
                $"{_fieldName} value '{fieldValue}' is not valid. Allowed values: {string.Join(", ", _allowedValues)}",
                _fieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates dates are in correct order
/// </summary>
public class DateOrderRule<T> : CompositeValidationRule<T>
{
    private readonly string _startFieldName;
    private readonly string _endFieldName;
    private readonly Func<T, DateTime?> _startDateSelector;
    private readonly Func<T, DateTime?> _endDateSelector;

    public override string RuleId => $"DateOrder_{_startFieldName}_{_endFieldName}";
    public override string RuleName => $"{_startFieldName} must be before {_endFieldName}";
    public override IReadOnlyList<string> InvolvedFields => new[] { _startFieldName, _endFieldName };

    public DateOrderRule(
        string startFieldName,
        string endFieldName,
        Func<T, DateTime?> startDateSelector,
        Func<T, DateTime?> endDateSelector)
    {
        _startFieldName = startFieldName;
        _endFieldName = endFieldName;
        _startDateSelector = startDateSelector;
        _endDateSelector = endDateSelector;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var startDate = _startDateSelector(value);
        var endDate = _endDateSelector(value);

        if (!startDate.HasValue || !endDate.HasValue)
        {
            return Success(); // Use RequiredRule for null check
        }

        if (startDate.Value >= endDate.Value)
        {
            return Failure(
                $"{_startFieldName} ({startDate.Value:yyyy-MM-dd}) must be before {_endFieldName} ({endDate.Value:yyyy-MM-dd})",
                _startFieldName, _endFieldName);
        }

        return Success();
    }
}

/// <summary>
/// Rule that validates amounts match across fields
/// </summary>
public class AmountMatchRule<T> : CompositeValidationRule<T>
{
    private readonly string _field1Name;
    private readonly string _field2Name;
    private readonly Func<T, decimal> _amount1Selector;
    private readonly Func<T, decimal> _amount2Selector;
    private readonly decimal _tolerance;

    public override string RuleId => $"AmountMatch_{_field1Name}_{_field2Name}";
    public override string RuleName => $"{_field1Name} must match {_field2Name}";
    public override IReadOnlyList<string> InvolvedFields => new[] { _field1Name, _field2Name };

    public AmountMatchRule(
        string field1Name,
        string field2Name,
        Func<T, decimal> amount1Selector,
        Func<T, decimal> amount2Selector,
        decimal tolerance = 0.01m)
    {
        _field1Name = field1Name;
        _field2Name = field2Name;
        _amount1Selector = amount1Selector;
        _amount2Selector = amount2Selector;
        _tolerance = tolerance;
    }

    public override ValidationRuleResult Validate(T value, ValidationContext context)
    {
        var amount1 = _amount1Selector(value);
        var amount2 = _amount2Selector(value);

        if (Math.Abs(amount1 - amount2) > _tolerance)
        {
            return Failure(
                $"{_field1Name} ({amount1:C}) does not match {_field2Name} ({amount2:C}). Difference: {Math.Abs(amount1 - amount2):C}",
                _field1Name, _field2Name);
        }

        return Success();
    }
}
