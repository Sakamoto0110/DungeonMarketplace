namespace DungeonMarketplace.Persistence;

public sealed class TerminalWriterConflictException() : IOException("Terminal already has an active writer.");

internal sealed class TerminalWriterLease : IDisposable
{
    private readonly ManualResetEventSlim _ready = new();
    private readonly ManualResetEventSlim _stop = new();
    private readonly Thread _owner;
    private Exception? _failure;
    private bool _conflict;
    private int _disposed;
    internal bool WasAbandoned { get; private set; }
    internal static string NameFor(string terminalId)=>"Global\\DungeonMarketplace.TerminalWriter." + Hashing.Text(terminalId);

    internal TerminalWriterLease(string terminalId)
    {
        var name = NameFor(terminalId);
        _owner = new Thread(() => Hold(name)) { IsBackground = true, Name = "Marketplace terminal writer lease" };
        _owner.Start();
        if (!_ready.Wait(TimeSpan.FromSeconds(3)))
        {
            _stop.Set(); _owner.Join(TimeSpan.FromSeconds(3));
            throw new IOException("Terminal writer lease initialization timed out.");
        }
        if (_failure is not null)
        {
            _stop.Set(); _owner.Join(TimeSpan.FromSeconds(3)); _ready.Dispose(); _stop.Dispose();
            if (_conflict) throw new TerminalWriterConflictException();
            throw new IOException("Terminal writer lease is unavailable.");
        }
    }

    private void Hold(string name)
    {
        try
        {
            using var mutex = new Mutex(false, name);
            var acquired = false;
            try
            {
                try { acquired = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; WasAbandoned = true; }
                if (!acquired) { _conflict = true; _failure = new IOException("Terminal writer already exists."); _ready.Set(); return; }
                _ready.Set(); _stop.Wait();
            }
            finally { if (acquired) mutex.ReleaseMutex(); }
        }
        catch (Exception exception) { _failure = exception; _ready.Set(); }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _stop.Set();
        if (!_owner.Join(TimeSpan.FromSeconds(3))) throw new LocalStoreException("TerminalLeaseShutdown", "OwnerThreadDidNotStop", 0);
        _ready.Dispose(); _stop.Dispose();
    }
}
