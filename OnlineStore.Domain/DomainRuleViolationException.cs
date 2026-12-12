namespace OnlineStore.Domain;

// Власний виняток для порушення бізнес-правила предметної області.
// InvalidOperationException тут недостатньо: він означає "операція недопустима в поточному стані об'єкта"
// і не дозволяє відрізнити порушення бізнес-правила від інших помилок стану.
// Окремий тип дає змогу перехопити саме його (catch) і показати користувачеві зрозуміле повідомлення,
// а властивість RuleName вказує, яке саме правило порушено.
public class DomainRuleViolationException : Exception
{
    public string RuleName { get; }

    public DomainRuleViolationException(string ruleName, string message)
        : base(message)
    {
        RuleName = ruleName;
    }
}
