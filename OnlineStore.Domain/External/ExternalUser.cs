namespace OnlineStore.Domain.External;

// DTO для відповіді зовнішнього API (JSONPlaceholder, /users/{id}).
// Описано лише потрібні поля, решта полів JSON (address, phone, company...) ігнорується.
//
// ExternalUser НЕ є Customer:
//  - це дані зі стороннього довідника, ми не контролюємо їхній формат і правила;
//  - Customer - внутрішня domain-сутність магазину (Id: Guid, перевірений email, правила в конструкторі);
//  - з ExternalUser покупець (і тим паче замовлення) створюється лише окремою явною операцією.
public sealed record ExternalUser(
    int Id,
    string Name,
    string Email);
