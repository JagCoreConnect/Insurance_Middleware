using FluentValidation;

namespace InsuranceEIS.Application.Validators;

public class FeedDataValidator : AbstractValidator<Dictionary<string, object>>
{
    public FeedDataValidator()
    {
        RuleFor(x => x)
            .NotNull()
            .NotEmpty()
            .WithMessage("Feed data cannot be null or empty");

        RuleFor(x => x)
            .Must(HaveValidStructure)
            .WithMessage("Feed data must have valid structure");
    }

    private bool HaveValidStructure(Dictionary<string, object> data)
    {
        return data.Keys.Any() && data.Values.All(v => v != null);
    }
}
