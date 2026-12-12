using Microsoft.Data.Sqlite;

namespace OnlineStore.Api.Persistence;

public static class ConnectionStringResolver
{
    // "Data Source=onlinestore.db" - відносний шлях. Без перетворення файл створювався б у поточному
    // каталозі процесу, який залежить від способу запуску (dotnet run, Visual Studio, dotnet ef).
    // Тому відносний шлях прив'язується до каталогу проєкту (content root): база завжди та сама.
    public static string ResolveSqlite(string? connectionString, string contentRootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var builder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = builder.DataSource;

        if (!string.IsNullOrEmpty(dataSource) && !dataSource.StartsWith(':') && !Path.IsPathRooted(dataSource))
            builder.DataSource = Path.Combine(contentRootPath, dataSource);

        return builder.ToString();
    }
}
