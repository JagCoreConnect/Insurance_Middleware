// =============================================================================
// Validation Rule Engine
// =============================================================================
// The engine that executes validation rules and aggregates results.
// Supports rule discovery, filtering, and execution ordering.
// =============================================================================

using Microsoft.Extensions.Logging;

namespace InsuranceEIS.Application.Validation.Framework;

/// <summary>
/// Engine for executing validation rules against items
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public interface IValidationRuleEngine<T>
{
    /// <summary>
    /// Validate a single item against all registered rules
    /// </summary>
    ValidationResult Validate(T item, ValidationContext context);

    /// <summary>
    /// Validate a single item asynchronously (for async rules)
    /// </summary>
    Task<ValidationResult> ValidateAsync(T item, ValidationContext context);

    /// <summary>
    /// Validate multiple items and return results for each
    /// </summary>
    List<ValidationResult> ValidateAll(IEnumerable<T> items, string correlationId);

    /// <summary>
    /// Validate multiple items asynchronously
    /// </summary>
    Task<List<ValidationResult>> ValidateAllAsync(IEnumerable<T> items, string correlationId);

    /// <summary>
    /// Register a new rule at runtime
    /// </summary>
    void RegisterRule(IValidationRule<T> rule);

    /// <summary>
    /// Remove a rule by ID
    /// </summary>
    void RemoveRule(string ruleId);

    /// <summary>
    /// Get all registered rules
    /// </summary>
    IReadOnlyList<IValidationRule<T>> GetRules();
}

/// <summary>
/// Default implementation of the validation rule engine
/// </summary>
/// <typeparam name="T">The type being validated</typeparam>
public class ValidationRuleEngine<T> : IValidationRuleEngine<T>
{
    private readonly List<IValidationRule<T>> _rules = new();
    private readonly ILogger<ValidationRuleEngine<T>> _logger;
    private readonly IServiceProvider _serviceProvider;

    public ValidationRuleEngine(
        IEnumerable<IValidationRule<T>> rules,
        ILogger<ValidationRuleEngine<T>> logger,
        IServiceProvider serviceProvider)
    {
        _rules = rules.ToList();
        _logger = logger;
        _serviceProvider = serviceProvider;

        _logger.LogInformation(
            "ValidationRuleEngine initialized with {RuleCount} rules for type {Type}",
            _rules.Count, typeof(T).Name);
    }

    /// <inheritdoc/>
    public ValidationResult Validate(T item, ValidationContext context)
    {
        var result = new ValidationResult
        {
            ValidatedItem = item,
            ItemIndex = context.ItemIndex
        };

        context.ServiceProvider = _serviceProvider;

        foreach (var rule in _rules.OrderBy(r => r.Severity))
        {
            try
            {
                if (!rule.ShouldExecute(item, context))
                {
                    _logger.LogDebug("Rule {RuleId} skipped - condition not met", rule.RuleId);
                    continue;
                }

                var ruleResult = rule.Validate(item, context);
                result.AddResult(ruleResult);

                if (!ruleResult.IsValid)
                {
                    _logger.LogDebug(
                        "Rule {RuleId} failed: {ErrorMessage}",
                        rule.RuleId, ruleResult.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rule {RuleId} threw exception", rule.RuleId);

                result.AddResult(ValidationRuleResult.Failure(
                    rule.RuleId,
                    rule.RuleName,
                    $"Rule execution failed: {ex.Message}",
                    ValidationSeverity.Error));
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public async Task<ValidationResult> ValidateAsync(T item, ValidationContext context)
    {
        var result = new ValidationResult
        {
            ValidatedItem = item,
            ItemIndex = context.ItemIndex
        };

        context.ServiceProvider = _serviceProvider;

        foreach (var rule in _rules.OrderBy(r => r.Severity))
        {
            try
            {
                if (!rule.ShouldExecute(item, context))
                {
                    continue;
                }

                ValidationRuleResult ruleResult;

                if (rule is IAsyncValidationRule<T> asyncRule)
                {
                    ruleResult = await asyncRule.ValidateAsync(item, context);
                }
                else
                {
                    ruleResult = rule.Validate(item, context);
                }

                result.AddResult(ruleResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rule {RuleId} threw exception", rule.RuleId);

                result.AddResult(ValidationRuleResult.Failure(
                    rule.RuleId,
                    rule.RuleName,
                    $"Rule execution failed: {ex.Message}",
                    ValidationSeverity.Error));
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public List<ValidationResult> ValidateAll(IEnumerable<T> items, string correlationId)
    {
        var results = new List<ValidationResult>();
        var itemIndex = 0;

        foreach (var item in items)
        {
            var context = new ValidationContext
            {
                CorrelationId = correlationId,
                ItemIndex = itemIndex
            };

            results.Add(Validate(item, context));
            itemIndex++;
        }

        _logger.LogInformation(
            "Validated {ItemCount} items for CorrelationId {CorrelationId}. Valid: {ValidCount}, Invalid: {InvalidCount}",
            results.Count,
            correlationId,
            results.Count(r => r.IsValid),
            results.Count(r => !r.IsValid));

        return results;
    }

    /// <inheritdoc/>
    public async Task<List<ValidationResult>> ValidateAllAsync(IEnumerable<T> items, string correlationId)
    {
        var results = new List<ValidationResult>();
        var itemIndex = 0;

        foreach (var item in items)
        {
            var context = new ValidationContext
            {
                CorrelationId = correlationId,
                ItemIndex = itemIndex
            };

            results.Add(await ValidateAsync(item, context));
            itemIndex++;
        }

        return results;
    }

    /// <inheritdoc/>
    public void RegisterRule(IValidationRule<T> rule)
    {
        if (_rules.Any(r => r.RuleId == rule.RuleId))
        {
            throw new InvalidOperationException($"Rule with ID '{rule.RuleId}' already exists");
        }

        _rules.Add(rule);
        _logger.LogInformation("Registered rule: {RuleId} - {RuleName}", rule.RuleId, rule.RuleName);
    }

    /// <inheritdoc/>
    public void RemoveRule(string ruleId)
    {
        var rule = _rules.FirstOrDefault(r => r.RuleId == ruleId);
        if (rule != null)
        {
            _rules.Remove(rule);
            _logger.LogInformation("Removed rule: {RuleId}", ruleId);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<IValidationRule<T>> GetRules() => _rules.AsReadOnly();
}
