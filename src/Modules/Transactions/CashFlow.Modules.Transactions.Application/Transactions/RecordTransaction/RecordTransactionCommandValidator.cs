using FluentValidation;

namespace CashFlow.Modules.Transactions.Application.Transactions.RecordTransaction;

internal sealed class RecordTransactionCommandValidator : AbstractValidator<RecordTransactionCommand>
{
    public RecordTransactionCommandValidator()
    {
        RuleFor(c => c.Amount).GreaterThan(0);
        RuleFor(c => c.Description).NotEmpty().MaximumLength(500);
        RuleFor(c => c.OccurredOn).NotEmpty();
    }
}
