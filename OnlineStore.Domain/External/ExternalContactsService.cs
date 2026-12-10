using System.Net.Http.Json;

namespace OnlineStore.Domain.External;

// Клієнт зовнішнього довідника контактів. Приймає вже створений HttpClient:
// один екземпляр HttpClient використовується для всіх запитів (його не створюють на кожен виклик).
public class ExternalContactsService
{
    private readonly HttpClient _client;

    public ExternalContactsService(HttpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    // HTTP GET {BaseAddress}users/{id}; JSON-відповідь одразу перетворюється на ExternalUser.
    public async Task<ExternalUser?> GetUserAsync(int id, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        return await _client.GetFromJsonAsync<ExternalUser>($"users/{id}", token);
    }

    // Незалежні запити запускаємо одночасно: спочатку створюємо всі Task, і лише потім чекаємо на всі разом.
    // Task.WhenAll завершується, коли завершилися всі запити.
    public async Task<IReadOnlyList<ExternalUser>> GetUsersAsync(IEnumerable<int> ids, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var tasks = ids.Select(id => GetUserAsync(id, token)).ToList();   // усі запити стартують тут
        ExternalUser?[] users = await Task.WhenAll(tasks);

        return users.OfType<ExternalUser>().ToList();   // відкидаємо null (порожню відповідь)
    }

    // Для порівняння: ті самі запити, але кожен чекає завершення попереднього.
    public async Task<IReadOnlyList<ExternalUser>> GetUsersSequentialAsync(IEnumerable<int> ids, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var result = new List<ExternalUser>();
        foreach (var id in ids)
        {
            var user = await GetUserAsync(id, token);
            if (user is not null)
                result.Add(user);
        }

        return result;
    }
}
