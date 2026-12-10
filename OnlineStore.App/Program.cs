using OnlineStore.Domain;
using Microsoft.Extensions.Configuration;
using OnlineStore.Domain.External;

Console.WriteLine("Modern Programming Course");
Console.WriteLine();
Console.WriteLine("Student: Кухар Анастасія Романівна ");
Console.WriteLine("Group: 401TK");
Console.WriteLine();
Console.WriteLine("Variant: 13(1)");
Console.WriteLine("Domain: Online Store");
Console.WriteLine();
Console.WriteLine(".NET: 10");
Console.WriteLine();

Console.WriteLine("Lab 8: Async programming and HTTP");
Console.WriteLine();

// ---------- Конфігурація: адреса сервісу з секції ExternalApi ----------
Uri baseUri;
try
{
    var configFile = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    var config = new ConfigurationBuilder()
        .AddJsonFile(configFile, optional: false)
        .Build();

    var baseUrl = config["ExternalApi:BaseUrl"]
        ?? throw new InvalidOperationException("ExternalApi:BaseUrl is not configured.");

    if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var parsed))
        throw new InvalidOperationException($"ExternalApi:BaseUrl is not a valid URL: {baseUrl}");

    baseUri = parsed;
}
catch (FileNotFoundException ex)
{
    Console.WriteLine($"Не знайдено файл конфігурації: {ex.Message}");
    return;
}
catch (InvalidDataException ex)   // appsettings.json містить некоректний JSON
{
    Console.WriteLine($"Помилка у файлі конфігурації: {ex.Message}");
    return;
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Помилка конфігурації: {ex.Message}");
    return;
}

// Один HttpClient на весь застосунок
using var client = new HttpClient { BaseAddress = baseUri };
var contacts = new ExternalContactsService(client);

Console.WriteLine("Loading external contacts...");

var users = new List<ExternalUser>();
foreach (var id in new[] { 1, 2, 3 })
{
    var user = await contacts.GetUserAsync(id, CancellationToken.None);
    if (user is not null)
        users.Add(user);
}

Console.WriteLine($"Received: {users.Count}");
foreach (var user in users)
    Console.WriteLine($"{user.Id} | {user.Name} | {user.Email}");
