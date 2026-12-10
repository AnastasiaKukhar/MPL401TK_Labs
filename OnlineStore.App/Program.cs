using OnlineStore.Domain;
using System.Diagnostics;
using System.Text.Json;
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

var ids = new[] { 1, 2, 3 };
var timeout = TimeSpan.FromSeconds(10);   // обмеження часу очікування для HTTP-запитів

// Внутрішні покупці магазину: довідник їх не змінює (лише для демонстрації нижче).
var customerRepository = TestData.CreateCustomers();
var customersBefore = customerRepository.GetAll().Count;

// ---------- 1. Успішне завантаження ----------
Console.WriteLine("Loading external contacts...");
var stopwatch = Stopwatch.StartNew();

using (var cts = new CancellationTokenSource(timeout))
{
    // Токен спливе через 10 с і скасує запити
    var users = await TryRunAsync(token => contacts.GetUsersAsync(ids, token), cts.Token);
    stopwatch.Stop();

    if (users is not null)
    {
        Console.WriteLine($"Received: {users.Count} ({stopwatch.ElapsedMilliseconds} ms)");
        Console.WriteLine();

        Console.WriteLine("Контакти покупців");
        foreach (var user in users)
            Console.WriteLine($"{user.Id} | {user.Name} | {user.Email}");

        // ExternalUser - лише довідкові дані. Customer і Order тут не створюються автоматично.
        Console.WriteLine();
        Console.WriteLine($"Покупців у магазині: {customersBefore} -> {customerRepository.GetAll().Count} (без змін)");
    }
}

Console.WriteLine();

// ---------- 2. Додаткове завдання: послідовно vs одночасно ----------
Console.WriteLine("--- Порівняння: послідовно і Task.WhenAll ---");
using (var cts = new CancellationTokenSource(timeout))
{
    stopwatch.Restart();
    var sequential = await TryRunAsync(token => contacts.GetUsersSequentialAsync(ids, token), cts.Token);
    var sequentialMs = stopwatch.ElapsedMilliseconds;

    stopwatch.Restart();
    var concurrent = await TryRunAsync(token => contacts.GetUsersAsync(ids, token), cts.Token);
    var concurrentMs = stopwatch.ElapsedMilliseconds;

    if (sequential is not null && concurrent is not null)
    {
        Console.WriteLine($"Послідовно (3 запити один за одним): {sequentialMs} ms");
        Console.WriteLine($"Одночасно (Task.WhenAll):            {concurrentMs} ms");
        Console.WriteLine("Результати залежать від мережі, сервера і навантаження: при одночасному запуску");
        Console.WriteLine("можуть відкриватися додаткові з'єднання, а сервер може відповідати з різною затримкою.");
    }
}

Console.WriteLine();

// ---------- 3. Обробка помилок: застосунок не завершується аварійно ----------
Console.WriteLine("--- Неіснуюча адреса сервера ---");
using (var badClient = new HttpClient { BaseAddress = new Uri("https://nonexistent.invalid/") })
using (var cts = new CancellationTokenSource(timeout))
{
    var badContacts = new ExternalContactsService(badClient);
    await TryRunAsync(token => badContacts.GetUsersAsync(ids, token), cts.Token);
}

Console.WriteLine();
Console.WriteLine("--- HTTP-статус помилки (користувача 9999 не існує) ---");
using (var cts = new CancellationTokenSource(timeout))
{
    await TryRunAsync(token => contacts.GetUserAsync(9999, token), cts.Token);
}

Console.WriteLine();
Console.WriteLine("--- Скасування операції ---");
using (var cts = new CancellationTokenSource())
{
    cts.Cancel();   // токен скасовано ще до початку запитів
    await TryRunAsync(token => contacts.GetUsersAsync(ids, token), cts.Token);
}

Console.WriteLine();
Console.WriteLine("Програма завершилась без аварійних помилок.");

// Виконує асинхронну операцію й перехоплює типові помилки мережі.
// Повертає null, якщо операція не вдалася.
async Task<T?> TryRunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken token)
    where T : class?
{
    try
    {
        return await operation(token);
    }
    catch (OperationCanceledException)   // скасування або спливання часу очікування (TaskCanceledException - його нащадок)
    {
        Console.WriteLine("Помилка: операцію скасовано або перевищено час очікування.");
    }
    catch (HttpRequestException ex)      // немає мережі, невідомий сервер, HTTP-статус помилки
    {
        var status = ex.StatusCode is { } code ? $" (HTTP {(int)code})" : "";
        Console.WriteLine($"Мережева помилка{status}: {ex.Message}");
    }
    catch (JsonException ex)             // відповідь не є коректним JSON
    {
        Console.WriteLine($"Помилка: сервер повернув некоректний JSON ({ex.Message})");
    }

    return null;
}
