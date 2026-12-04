using System.Collections.Concurrent;
using System.Threading.Channels;

namespace PlexAutoplay.Infrastructure.Sync;

/// <summary>
/// Agrega eventos do mesmo item/pasta em um único job de sync.
/// Mantém um timer por item — cada evento novo reseta o timer.
/// Quando o timer expira, dispara o callback com o último estado conhecido.
/// </summary>
public sealed class DebounceManager : IDisposable
{
    private readonly ConcurrentDictionary<string, DebounceEntry> _entries = new();
    private readonly TimeSpan _window;
    private readonly Action<string, string, string> _onTimeout;

    /// <param name="window">Janela de debounce (default 5 segundos).</param>
    /// <param name="onTimeout">Callback chamado quando o debounce expira: (id, libraryKey, eventType).</param>
    public DebounceManager(TimeSpan window, Action<string, string, string> onTimeout)
    {
        _window = window;
        _onTimeout = onTimeout;
    }

    /// <summary>
    /// Adiciona ou reseta o timer para um item.
    /// Se já existe, reseta o timer e atualiza o último evento.
    /// Se não existe, cria novo timer.
    /// </summary>
    public void AddOrReset(string id, string libraryKey, string eventType)
    {
        var entry = _entries.AddOrUpdate(
            id,
            _ =>
            {
                var cts = new CancellationTokenSource();
                var timer = new System.Threading.Timer(
                    _ =>
                    {
                        _entries.TryRemove(id, out var e);
                        _onTimeout(id, e!.LibraryKey, e!.LastEventType);
                        e.Timer.Dispose();
                        e.Cts.Cancel();
                        e.Cts.Dispose();
                    },
                    null,
                    _window,
                    Timeout.InfiniteTimeSpan);
                return new DebounceEntry(libraryKey, eventType, timer, cts);
            },
            (_, existing) =>
            {
                existing.Timer.Change(_window, Timeout.InfiniteTimeSpan);
                existing.LastEventType = eventType;
                return existing;
            });
    }

    /// <summary>
    /// Limpa todos os timers e cancela pendentes.
    /// </summary>
    public void Dispose()
    {
        foreach (var entry in _entries.Values)
        {
            try
            {
                entry.Timer.Dispose();
            }
            catch { }
            try
            {
                entry.Cts.Cancel();
                entry.Cts.Dispose();
            }
            catch { }
        }
        _entries.Clear();
    }

    private sealed class DebounceEntry
    {
        public string LibraryKey { get; set; }
        public string LastEventType { get; set; }
        public System.Threading.Timer Timer { get; }
        public CancellationTokenSource Cts { get; }

        public DebounceEntry(string libraryKey, string eventType, System.Threading.Timer timer, CancellationTokenSource cts)
        {
            LibraryKey = libraryKey;
            LastEventType = eventType;
            Timer = timer;
            Cts = cts;
        }
    }
}
