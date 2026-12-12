using OnlineStore.Domain;

namespace OnlineStore.Tests.Fakes;

// Fake: проста тестова реалізація IPaymentMethod. Не звертається ні до банку, ні до мережі.
// Запам'ятовує суми, які з неї "списали", тому тест може перевірити, чи оплата справді виконувалась.
internal sealed class FakePaymentMethod : IPaymentMethod
{
    private readonly List<decimal> _paidAmounts = new();

    public string Name => "Fake payment";

    // Усі суми, які було успішно "списано"
    public IReadOnlyList<decimal> PaidAmounts => _paidAmounts;

    // Якщо задано, Pay кидає цей виняток (імітація збою платіжної системи)
    public Exception? ExceptionToThrow { get; init; }

    public string Pay(decimal amount)
    {
        if (ExceptionToThrow is not null)
            throw ExceptionToThrow;

        _paidAmounts.Add(amount);
        return $"fake-receipt-{_paidAmounts.Count}";
    }
}
