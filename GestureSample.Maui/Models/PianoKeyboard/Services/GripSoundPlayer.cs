using Plugin.Maui.Audio;

namespace GestureSample.Maui.Models;

/// <summary>Keeps Grip question chords independent from finger presses and glides.</summary>
public sealed class GripSoundPlayer : IDisposable
{
    private sealed class Contact(int keyIndex)
    {
        public int KeyIndex { get; } = keyIndex;
        public IAudioPlayer? Player { get; set; }
        public Stream? Stream { get; set; }
    }

    private readonly Func<GripInstrument?> _instrument;
    private readonly Func<Stream, IAudioPlayer> _createPlayer;
    private readonly Func<string, Task<Stream>> _openAsset;
    private readonly Dictionary<string, Task<byte[]>> _samples = new();
    private readonly Dictionary<int, Contact> _contacts = new();
    private readonly Dictionary<int, Contact> _question = new();
    private bool _holdingFeedback;
    private bool _disposed;

    public GripSoundPlayer(Func<Stream, IAudioPlayer> createPlayer, Func<string, Task<Stream>> openAsset,
        Func<GripInstrument?> instrument)
    {
        _instrument = instrument;
        _createPlayer = createPlayer;
        _openAsset = openAsset;
    }

    public async Task PlayAsync(int contactId, int keyIndex, int rows, int columns)
    {
        if (_instrument() is not { } instrument) { StopAll(); return; }
        var note = await PrepareAsync(_contacts, contactId, keyIndex, rows, columns, instrument);
        Start(_contacts, contactId, note);
    }

    public async Task PlayQuestionAsync(bool[] bits, int rows, int columns)
    {
        StopQuestion();
        if (_instrument() is not { } instrument) { StopAll(); return; }
        // Prepare every voice before starting any, even on the first uncached preview.
        var notes = await Task.WhenAll(Enumerable.Range(0, bits.Length)
            .Where(i => bits[i]).Select(i => PrepareAsync(_question, i, i, rows, columns, instrument)));
        foreach (var note in notes)
            if (note != null) Start(_question, note.KeyIndex, note);
        _ = FinishPreviewAsync(notes);
    }

    private async Task FinishPreviewAsync(Contact?[] notes)
    {
        await Task.Delay(950);
        foreach (var note in notes)
            if (note != null && _question.TryGetValue(note.KeyIndex, out var current) && current == note)
                Release(_question, note.KeyIndex);
    }

    private static void Start(Dictionary<int, Contact> voices, int id, Contact? note)
    {
        if (note == null || !voices.TryGetValue(id, out var current) || current != note) return;
        try { note.Player!.Play(); }
        catch (Exception ex)
        {
            Stop(voices, id);
            System.Diagnostics.Debug.WriteLine($"[Grip sound] {ex.Message}");
        }
    }

    private async Task<Contact?> PrepareAsync(Dictionary<int, Contact> voices, int contactId, int keyIndex, int rows, int columns, GripInstrument instrument)
    {
        string? asset = GripPentatonicScale.AssetForKey(keyIndex, rows, columns, instrument);
        if (_disposed || asset == null) return null;
        if (voices.TryGetValue(contactId, out var previous) && previous.KeyIndex == keyIndex)
            return null;

        Stop(voices, contactId);
        var contact = new Contact(keyIndex);
        voices[contactId] = contact;
        try
        {
            if (!_samples.TryGetValue(asset, out var loading))
                _samples[asset] = loading = LoadAsync(asset);
            byte[] sample = await loading;

            // Up, a newer glide, reset or navigation can arrive while an asset loads.
            if (!voices.TryGetValue(contactId, out var current) || current != contact)
                return null;

            contact.Stream = new MemoryStream(sample, writable: false);
            contact.Player = _createPlayer(contact.Stream);
            contact.Player.Volume = 0.2;
            // A single strike decays naturally without repeating the attack.
            contact.Player.Loop = false;
            return contact;
        }
        catch (Exception ex)
        {
            if (voices.TryGetValue(contactId, out var current) && current == contact)
                Stop(voices, contactId);
            // Optional feedback must never interrupt touch handling or answer recognition.
            System.Diagnostics.Debug.WriteLine($"[Grip sound] {ex.Message}");
            return null;
        }
    }

    private async Task<byte[]> LoadAsync(string asset)
    {
        using Stream source = await _openAsset(asset);
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    public void Release(int contactId) => Release(_contacts, contactId);

    private static void Release(Dictionary<int, Contact> voices, int id)
    {
        if (voices.Remove(id, out var note)) _ = FadeOutAsync(note);
    }

    private static async Task FadeOutAsync(Contact note)
    {
        try
        {
            if (note.Player is not { IsPlaying: true } player) return;
            double volume = player.Volume;
            for (int step = 5; step >= 1; step--)
            {
                player.Volume = volume * step * step / 36;
                await Task.Delay(14);
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[Grip release] {ex.Message}"); }
        finally { DisposeVoice(note); }
    }

    public void Stop(int contactId) => Stop(_contacts, contactId);

    private static void Stop(Dictionary<int, Contact> voices, int contactId)
    {
        if (voices.Remove(contactId, out var contact)) DisposeVoice(contact);
    }

    private static void DisposeVoice(Contact contact)
    {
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

    private void StopQuestion()
    {
        foreach (int key in _question.Keys.ToArray()) Stop(_question, key);
    }

    public void BeginFeedback() => _holdingFeedback = true;

    public void EndFeedback()
    {
        if (!_holdingFeedback) return;
        _holdingFeedback = false;
        foreach (int id in _contacts.Keys.ToArray()) Release(id);
    }

    public void BlockInput()
    {
        if (!_holdingFeedback) StopContacts();
    }

    private void StopContacts()
    {
        foreach (int contactId in _contacts.Keys.ToArray()) Stop(contactId);
    }

    public void StopAll()
    {
        _holdingFeedback = false;
        StopContacts();
        StopQuestion();
    }

    public void Dispose()
    {
        _disposed = true;
        StopAll();
        _samples.Clear();
    }
}
