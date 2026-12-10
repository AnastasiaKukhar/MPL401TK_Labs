using OnlineStore.Domain;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using OnlineStore.Domain.Reports;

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

Console.WriteLine("Lab 7: JSON, files and configuration");
Console.WriteLine();

// ---------- Конфігурація (appsettings.json) ----------
string filePath;
bool writeIndented;
try
{
    var configFile = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    var config = new ConfigurationBuilder()
        .AddJsonFile(configFile, optional: false)
        .Build();

    var relativePath = config["Storage:FilePath"]
        ?? throw new InvalidOperationException("Storage:FilePath is not configured.");

    // Шлях відраховується від каталогу зібраного застосунку
    filePath = Path.Combine(AppContext.BaseDirectory, relativePath);

    // Додаткове завдання: TryParse, якщо параметра немає або значення некоректне - беремо true
    writeIndented = !bool.TryParse(config["Storage:WriteIndented"], out var indented) || indented;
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

Console.WriteLine($"Шлях до звіту (з appsettings.json): {filePath}");
Console.WriteLine($"WriteIndented: {writeIndented}");
Console.WriteLine();

var dataDirectory = Path.GetDirectoryName(filePath)!;
var storage = new OrderReportStorage(writeIndented);

// ---------- 1. Формуємо звіт із замовлень предметної області ----------
var customers = TestData.CreateCustomers();
var products = TestData.CreateProducts();
var orders = TestData.CreateOrders(customers.GetAll(), products.GetAll());

var reports = orders.GetAll()
    .Select(order => order.ToReport())
    .ToList();
Console.WriteLine($"Сформовано записів звіту: {reports.Count}");

// ---------- 2. Збереження у JSON-файл ----------
try
{
    await storage.SaveAsync(reports, filePath);
    Console.WriteLine($"Звіт збережено: {filePath}");
}
catch (UnauthorizedAccessException ex)
{
    Console.WriteLine($"Немає доступу до файлу: {ex.Message}");
    return;
}
catch (IOException ex)
{
    Console.WriteLine($"Помилка запису файлу: {ex.Message}");
    return;
}

Console.WriteLine();

// ---------- 3. Повторне читання і виведення ----------
var loaded = await TryLoadAsync(filePath);
if (loaded is not null)
{
    Console.WriteLine("Прочитано зі звіту:");
    foreach (var r in loaded)
        Console.WriteLine($"  {r.OrderId.ToString()[..8]} | {r.CustomerName,-16} | {r.Total,10:F2} грн | {r.Status,-9} | позицій: {r.ItemsCount}");

    Console.WriteLine();
    Console.WriteLine($"Кількість замовлень у звіті: {loaded.Count}");
    Console.WriteLine($"Загальна сума за звітом: {loaded.Sum(r => r.Total):F2} грн");
}

Console.WriteLine();

// ---------- 4. Помилки: відсутній файл і некоректний JSON ----------
Console.WriteLine("--- Відсутній файл ---");
await TryLoadAsync(Path.Combine(dataDirectory, "missing.json"));
Console.WriteLine();

Console.WriteLine("--- Некоректний JSON ---");
var brokenPath = Path.Combine(dataDirectory, "broken.json");
try
{
    await File.WriteAllTextAsync(brokenPath, "[ { \"orderId\": ");   // обірваний JSON
    await TryLoadAsync(brokenPath);
}
finally
{
    File.Delete(brokenPath);   // прибираємо тестовий файл
}

// Програма не завершується аварійно: кожну помилку перехоплено і пояснено користувачеві.
async Task<IReadOnlyList<OrderReport>?> TryLoadAsync(string path)
{
    try
    {
        return await storage.LoadAsync(path);
    }
    catch (FileNotFoundException ex)   // має стояти перед IOException, бо є його нащадком
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"Помилка: файл містить некоректний JSON ({ex.Message})");
    }
    catch (UnauthorizedAccessException ex)
    {
        Console.WriteLine($"Помилка: немає доступу до файлу ({ex.Message})");
    }
    catch (IOException ex)
    {
        Console.WriteLine($"Помилка читання файлу: {ex.Message}");
    }

    return null;
}
