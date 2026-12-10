namespace OnlineStore.Domain.Reports;

// DTO (Data Transfer Object) для експорту: містить лише дані, потрібні для звіту.
// Domain-сутність Order лишається інкапсульованою, ми не додаємо до неї public set заради JSON.
public sealed record OrderReport(
    Guid OrderId,
    string CustomerName,
    decimal Total,
    string Status,
    int ItemsCount);
