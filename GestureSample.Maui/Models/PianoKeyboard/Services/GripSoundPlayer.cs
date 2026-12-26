using Plugin.Maui.Audio;

namespace GestureSample.Maui.Models;

/// <summary>Owns a separate voice for each physical Grip contact, including during glides.</summary>
public sealed class GripSoundPlayer : IDisposable
{
    private sealed class Contact(int keyIndex)
    {
        public int KeyIndex { get; } = keyIndex;
        public IAudioPlayer? Player { get; set; }
        public Stream? Stream { get; set; }
    }

    private readonly Func<Stream, IAudioPlayer> _createPlayer;
    private readonly Func<string, Task<Stream>> _openAsset;
    private readonly Dictionary<string, Task<byte[]>> _samples = new();
    private readonly Dictionary<int, Contact> _contacts = new();
    private bool _disposed;

    public GripSoundPlayer(Func<Stream, IAudioPlayer> createPlayer, Func<string, Task<Stream>> openAsset)
    {
        _createPlayer = createPlayer;
        _openAsset = openAsset;
    }

    public async Task PlayAsync(int contactId, int keyIndex, int rows, int columns)
    {
        string? asset = GripPentatonicScale.AssetForKey(keyIndex, rows, columns);
        if (_disposed || asset == null) return;
        if (_contacts.TryGetValue(contactId, out var previous) && previous.KeyIndex == keyIndex)
            return;

        Stop(contactId);
        var contact = new Contact(keyIndex);
        _contacts[contactId] = contact;
        try
        {
            if (!_samples.TryGetValue(asset, out var loading))
                _samples[asset] = loading = LoadAsync(asset);
            byte[] sample = await loading;

            // Up, a newer glide, reset or navigation can arrive while an asset loads.
            if (!_contacts.TryGetValue(contactId, out var current) || current != contact)
                return;

            contact.Stream = new MemoryStream(sample, writable: false);
            contact.Player = _createPlayer(contact.Stream);
            contact.Player.Volume = 0.2;
            contact.Player.Loop = false;
            contact.Player.Play();
        }
        catch (Exception ex)
        {
            if (_contacts.TryGetValue(contactId, out var current) && current == contact)
                Stop(contactId);
            // Optional feedback must never interrupt touch handling or answer recognition.
            System.Diagnostics.Debug.WriteLine($"[Grip sound] {ex.Message}");
        }
    }

    private async Task<byte[]> LoadAsync(string asset)
    {
        using Stream source = await _openAsset(asset);
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    public void Stop(int contactId)
    {
        if (!_contacts.Remove(contactId, out var contact)) return;
        try
        {
            try { contact.Player?.Stop(); }
            finally { contact.Player?.Dispose(); }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Grip sound stop] {ex.Message}"); }
        finally
        {
            contact.Stream?.Dispose();
        }
    }

    public void StopAll()
    {
        foreach (int contactId in _contacts.Keys.ToArray()) Stop(contactId);
    }

    public void Dispose()
    {
        _disposed = true;
        StopAll();
        _samples.Clear();
    }
}
