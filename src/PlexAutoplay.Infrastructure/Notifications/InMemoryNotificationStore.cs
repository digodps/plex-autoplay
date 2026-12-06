namespace PlexAutoplay.Infrastructure.Notifications;

using PlexAutoplay.Domain.Ports;
using System.Collections.Concurrent;

/// <summary>
/// Armazenamento in-memory de avisos/notificações.
/// Os avisos são voláteis (não persistidos) — refletimos aqui
/// jobs falhados e warnings obtidos das outras fontes.
/// </summary>
public sealed class InMemoryNotificationStore : INotificationStore
{
    private record NotificationEntry(
        string Id,
        bool Read);

    private readonly ConcurrentDictionary<string, NotificationEntry> _store = new();

    public int TrackedCount => _store.Count;

    public async Task<int> MarkAsReadAsync(List<string> ids)
    {
        var count = 0;
        foreach (var id in ids)
        {
            if (_store.AddOrUpdate(id,
                _ => new NotificationEntry(id, true),
                (_, entry) => new NotificationEntry(id, true)) is { Read: true })
            {
                count++;
            }
        }
        return await Task.FromResult(count);
    }

    public async Task<int> MarkAllAsReadAsync()
    {
        var count = _store.Count;
        foreach (var key in _store.Keys.ToList())
        {
            _store[key] = new NotificationEntry(key, true);
        }
        return await Task.FromResult(count);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        return await Task.FromResult(_store.TryRemove(id, out _));
    }

    public async Task<int> ClearAsync()
    {
        var count = _store.Count;
        _store.Clear();
        return await Task.FromResult(count);
    }

    /// <summary>
    /// Adiciona um aviso ao store (usado pelo endpoint para avisos voláteis).
    /// </summary>
    public void Add(string id)
    {
        _store[id] = new NotificationEntry(id, false);
    }
}
