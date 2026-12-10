using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace OnlineStore.Domain.Reports;

// Зберігає список OrderReport у JSON-файл і читає його назад (System.Text.Json).
public class OrderReportStorage
{
    private readonly JsonSerializerOptions _options;

    public OrderReportStorage(bool writeIndented = true)
    {
        _options = new JsonSerializerOptions
        {
            WriteIndented = writeIndented,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,   // orderId, customerName...
            // Без цього кирилиця записується як \u041E...; з ним файл читабельний у текстовому редакторі.
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
        };
    }

    public async Task SaveAsync(IEnumerable<OrderReport> reports, string path)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // Створює каталог, якщо його ще немає (якщо вже є - нічого не робить)
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(reports, _options);
        await File.WriteAllTextAsync(path, json);
    }

    public async Task<IReadOnlyList<OrderReport>> LoadAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
            throw new FileNotFoundException($"Файл звіту не знайдено: {path}", path);

        var json = await File.ReadAllTextAsync(path);

        // Некоректний JSON призведе до JsonException
        var reports = JsonSerializer.Deserialize<List<OrderReport>>(json, _options);

        // Після десеріалізації перевіряємо результат: "null" або null усередині масиву теж помилка
        if (reports is null || reports.Any(r => r is null))
            throw new JsonException("Файл не містить коректного списку замовлень.");

        return reports;
    }
}
