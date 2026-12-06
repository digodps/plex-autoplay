namespace PlexAutoplay.Domain.Ports;

/// <summary>
/// Interface para armazenamento de notificações/avisos do sistema.
/// Implementação in-memory para avisos voláteis.
/// </summary>
public interface INotificationStore
{
    Task<int> MarkAsReadAsync(List<string> ids);
    Task<int> MarkAllAsReadAsync();
    Task<bool> DeleteAsync(string id);
    Task<int> ClearAsync();
}
