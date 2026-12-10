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
}
