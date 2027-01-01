using GestureSample.Maui.Models;
using Plugin.Maui.Audio;

int checks = 0;
void Check(bool condition, string message)
{
    checks++;
    if (!condition) throw new Exception(message);
}

string[] notes = { "c", "d", "e", "g", "a" };
foreach (int rows in new[] { 5, 7, 8, 12 })
{
    for (int row = 0; row < rows; row++)
    {
        Check(GripPentatonicScale.AssetForKey(row * 2, rows, 2) == $"Grip/Rhodes/{notes[row % 5]}{3 + row / 5}.wav", "Left ascends every five rows");
        Check(GripPentatonicScale.AssetForKey(row * 2 + 1, rows, 2) == $"Grip/Rhodes/{notes[row % 5]}{5 + row / 5}.wav", "Right stays two octaves above left");
    }
    Check(GripPentatonicScale.AssetForKey(rows * 2, rows, 2) == null, "Out of range key is silent");
}
Check(GripPentatonicScale.AssetForKey(-1, 7, 2) == null, "Negative key is silent");
Check(GripPentatonicScale.AssetForKey(0, 0, 2) == null, "Empty layout is silent");
Check(GripPentatonicScale.AssetForKey(0, 7, 10) == null, "Non-Grip layout is silent");

GripInstrument? instrument = GripInstrument.Rhodes;
var players = new List<FakePlayer>();
var opened = new List<string>();
var streams = new List<Stream>();
GripSoundPlayer Create(Func<string, Task<Stream>>? load = null) => new(stream =>
{
    streams.Add(stream);
    var player = new FakePlayer();
    players.Add(player);
    return player;
}, load ?? (asset => { opened.Add(asset); return Task.FromResult<Stream>(new MemoryStream(new byte[] { 1, 2 })); }), () => instrument);

using (var sound = Create())
{
    await sound.PlayAsync(1, 0, 7, 2);
    await sound.PlayAsync(2, 1, 7, 2);
    await sound.PlayAsync(3, 4, 7, 2);
    await sound.PlayAsync(4, 5, 7, 2);
    Check(players.Count == 4 && players.All(p => p.IsPlaying), "Four fingers play independent voices together");
    Check(opened.SequenceEqual(new[] { "Grip/Rhodes/c3.wav", "Grip/Rhodes/c5.wav", "Grip/Rhodes/e3.wav", "Grip/Rhodes/e5.wav" }), "Each hand uses its assigned octave");
    Check(players.All(p => p.Volume == .2 && !p.Loop), "Held notes sustain at bounded volume");
    await sound.PlayAsync(1, 0, 7, 2);
    Check(players.Count == 4 && players[0].PlayCount == 1, "Repeated native Down does not restart a held note");

    // Production glide planner returns accepted moves; each keeps its original contact ID.
    var positions = new Dictionary<int, int> { [1] = 0, [3] = 4 };
    var moves = PrecisionGlideMoves.Plan(positions, new Dictionary<int, int> { [1] = 2 }, new[] { 0, 4 }, (a, b) => a % 2 == b % 2);
    foreach (var move in moves) await sound.PlayAsync(move.Origin, move.To, 7, 2);
    Check(players[0].Disposed && players[^1].IsPlaying, "Gliding stops the old note and plays the destination");
    Check(opened[^1] == "Grip/Rhodes/d3.wav", "Upward left glide advances the left pentatonic note");
    sound.Stop(1);
    Check(players[^1].Disposed && players[1].IsPlaying && players[2].IsPlaying, "Up after a glide stops only that contact");
    sound.Stop(1);
    Check(players[1].IsPlaying, "Duplicate Up is harmless");

    await sound.PlayAsync(5, 10, 7, 2);
    Check(players[^1].IsPlaying && opened.Count == 6 && opened[^1] == "Grip/Rhodes/c4.wav", "Sixth row starts the next octave");
    sound.StopAll();
    Check(players.All(p => p.Disposed && !p.IsPlaying), "Reset, block and page exit stop every voice");
    Check(streams.All(s => !s.CanRead), "Stopping releases audio streams");
    await sound.PlayAsync(6, 0, 7, 2);
    Check(players[^1].IsPlaying && opened.Count == 6, "Returning to a page can reuse cached samples");
}
Check(players.All(p => p.Disposed), "Disposing the keyboard player releases voices");

using (var sound = Create())
{
    await sound.PlayAsync(1, 0, 7, 2);
    await sound.PlayAsync(2, 3, 7, 2);
    sound.BeginFeedback();
    sound.BlockInput();
    sound.BlockInput();
    Check(players[^1].IsPlaying && players[^2].IsPlaying, "Feedback blocks input without cutting held notes");
    sound.Stop(1);
    Check(players[^2].Disposed && players[^1].IsPlaying, "Lifting during feedback stops only that note");
    sound.EndFeedback();
    await Task.Delay(150);
    Check(players[^1].Disposed, "Feedback completion releases the remaining note");
    await sound.PlayAsync(1, 0, 7, 2);
    sound.BlockInput();
    Check(players[^1].Disposed, "Ordinary input blocking still silences contacts");
    await sound.PlayAsync(1, 0, 7, 2);
    sound.BeginFeedback();
    sound.StopAll();
    Check(players[^1].Disposed, "Leaving during feedback stops the sustained note");
}

using (var sound = Create())
{
    int start = players.Count;
    instrument = null;
    await sound.PlayAsync(0, 0, 7, 2);
    await sound.PlayQuestionAsync(new[] { true, true }, 1, 2);
    Check(players.Count == start, "Muting affects presses and prompts");
    instrument = GripInstrument.Acoustic;
    await sound.PlayAsync(0, 0, 7, 2);
    Check(opened[^1] == "Grip/Acoustic/c3.wav", "The current keyboard reads the new setting");
    sound.Release(0);
    Check(players[^1].Volume < .2, "Release starts a fade immediately");
    instrument = GripInstrument.Rhodes;
    await sound.PlayAsync(0, 0, 7, 2);
    await Task.Delay(150);
    Check(players[^2].Disposed && players[^1].IsPlaying && opened[^1] == "Grip/Rhodes/c3.wav",
        "Fading out an old strike leaves a new strike on the same key intact");
    await sound.PlayQuestionAsync(new[] { true, true }, 1, 2);
    await Task.Delay(1200);
    Check(players[^1].Disposed && players[^2].Disposed && players[^3].IsPlaying,
        "A hint fades without stopping held notes");
}

// A slow sample must not turn a chord into a sequence of individual notes.
var pendingNote = new TaskCompletionSource<Stream>();
using (var sound = Create(asset => asset == "Grip/Rhodes/d6.wav" ? pendingNote.Task
    : Task.FromResult<Stream>(new MemoryStream(new byte[] { 1, 2 }))))
{
    int start = players.Count;
    bool[] chord = Enumerable.Range(0, 14).Select(i => i is 0 or 1 or 12 or 13).ToArray();
    Task preview = sound.PlayQuestionAsync(chord, 7, 2);
    Check(players.Count == start + 3 && players.Skip(start).All(p => !p.IsPlaying), "Chord waits for all four notes");
    pendingNote.SetResult(new MemoryStream(new byte[] { 1, 2 }));
    await preview;
    Check(players.Count == start + 4 && players.Skip(start).All(p => p.IsPlaying && !p.Loop), "Both hands sound together once");
    await sound.PlayAsync(1, 1, 7, 2);
    Check(players.Skip(start).Count(p => p.IsPlaying) == 5, "Matching answer and question notes overlap");
    sound.Stop(1);
    Check(players.Skip(start).Count(p => p.IsPlaying) == 4, "Finger release leaves the chord playing");
    await sound.PlayQuestionAsync(chord, 7, 2);
    Check(players.Skip(start).Take(4).All(p => p.Disposed), "New preview replaces the old voices");
    sound.StopAll();
    Check(players.Skip(start).All(p => p.Disposed), "Reset stops all preview notes");
}
var slowNote = new TaskCompletionSource<Stream>();
using (var sound = Create(_ => slowNote.Task))
{
    int start = players.Count;
    Task stale = sound.PlayQuestionAsync(new[] { true, false }, 1, 2);
    sound.StopAll();
    slowNote.SetResult(new MemoryStream());
    await stale;
    Check(players.Count == start, "A cancelled question cannot sound after navigation");
}

// A blocked demonstration never sends a playable contact to audio.
var gate = new GripInputGate();
using (var sound = Create())
{
    int count = players.Count;
    if (gate.Press(1)) await sound.PlayAsync(1, 0, 7, 2);
    Check(players.Count == count, "Premature Grip input remains silent");
    gate.Release(1);
    gate.SetBlocked(false);
    if (gate.Press(1)) await sound.PlayAsync(1, 0, 7, 2);
    Check(players.Count == count + 1, "Ready Grip input plays a note");
    gate.SetBlocked(true);
    sound.StopAll();
    Check(players[^1].Disposed, "Beginning the next demonstration silences the old hold");
}

foreach (string action in new[] { "release", "reset", "dispose", "glide" })
{
    var pending = new TaskCompletionSource<Stream>();
    using var sound = Create(asset => asset == "Grip/Rhodes/c3.wav" ? pending.Task : Task.FromResult<Stream>(new MemoryStream(new byte[] { 3 })));
    int count = players.Count;
    Task press = sound.PlayAsync(11, 0, 7, 2);
    if (action == "release") sound.Stop(11);
    if (action == "reset") sound.StopAll();
    if (action == "dispose") sound.Dispose();
    if (action == "glide") await sound.PlayAsync(11, 2, 7, 2);
    using var source = new MemoryStream(new byte[] { 1 });
    pending.SetResult(source);
    await press;
    Check(players.Count == count + (action == "glide" ? 1 : 0), $"Late load after {action} cannot play a stale note");
    Check(!source.CanRead, "Loaded package stream is disposed");
}

using (var sound = Create(_ => Task.FromException<Stream>(new IOException("Missing asset"))))
    await sound.PlayAsync(1, 0, 7, 2);
using (var sound = new GripSoundPlayer(_ => throw new InvalidOperationException("Audio unavailable"), _ => Task.FromResult<Stream>(new MemoryStream()), () => instrument))
    await sound.PlayAsync(1, 0, 7, 2);
Check(true, "Unavailable audio cannot crash Grip input");

var brokenPlayer = new FakePlayer { ThrowOnStop = true };
Stream? brokenStream = null;
using (var sound = new GripSoundPlayer(stream => { brokenStream = stream; return brokenPlayer; },
    _ => Task.FromResult<Stream>(new MemoryStream(new byte[] { 1 })), () => instrument))
{
    await sound.PlayAsync(1, 0, 7, 2);
    sound.StopAll();
    Check(brokenPlayer.Disposed && brokenStream?.CanRead == false,
        "A native Stop failure still disposes the voice and stream without breaking reset");
}

// Validate the actual bundled assets, not only filenames returned by the mapper.
string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
foreach (var voice in Enum.GetValues<GripInstrument>())
foreach (string note in notes)
foreach (int octave in new[] { 3, 4, 5, 6, 7 })
{
    string path = Path.Combine(root, "Resources", "Raw", "Grip", voice.ToString(), $"{note}{octave}.wav");
    if (octave == 7 && note != "c" && note != "d") continue;
    using var reader = new BinaryReader(File.OpenRead(path));
    Check(new string(reader.ReadChars(4)) == "RIFF", $"{note}{octave} has a WAV header");
    Check(reader.BaseStream.Length > 1000, $"{note}{octave} contains audio data");
    reader.ReadInt32();
    Check(new string(reader.ReadChars(4)) == "WAVE", "WAV container is valid");
    byte[]? data = null;
    while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
    {
        string chunk = new(reader.ReadChars(4));
        int size = reader.ReadInt32();
        long end = reader.BaseStream.Position + size + (size & 1);
        if (chunk == "fmt ")
        {
            Check(reader.ReadInt16() == 1 && reader.ReadInt16() == 1 && reader.ReadInt32() == 24000,
                "Assets use portable mono PCM at 24 kHz");
            reader.ReadInt32(); reader.ReadInt16();
            Check(reader.ReadInt16() == 16, "Assets use PCM16");
        }
        if (chunk == "data") data = reader.ReadBytes(size);
        reader.BaseStream.Position = end;
    }
    Check(data?.Length == 336000, "Every strike lasts up to seven seconds");
    short[] samples = new short[data!.Length / 2];
    Buffer.BlockCopy(data, 0, samples, 0, data.Length);
    Check(samples.Max(s => Math.Abs((int)s)) <= 25200, "Note peaks retain mixing headroom");
    Check(Math.Sqrt(samples.Average(s => (double)s * s)) > 200, "Note is audible rather than silent");
    Check(Math.Abs(samples[0]) < 10 && Math.Abs(samples[^1]) < 10, "Attack and tail fade to silence");

    int semitone = note switch { "c" => 0, "d" => 2, "e" => 4, "g" => 7, _ => 9 };
    double frequency = 440 * Math.Pow(2, ((octave + 1) * 12 + semitone - 69) / 12.0);
    double Power(int start, int length) => samples.Skip(start).Take(length).Average(v => (double)v * v);
    Check(Power(0, 4800) > 2 * Power(24000, 4800), "Strike decays after the attack");
    for (int start = 0; start < 72000; start += 1200)
        Check(Power(start, 1200) > 100, "No silent sections through answer feedback");
    double bestFrequency = 0, bestPower = 0;
    for (double ratio = .96; ratio <= 1.04; ratio += .001)
    {
        double power = TonePower(samples, frequency * ratio);
        if (power > bestPower) { bestPower = power; bestFrequency = frequency * ratio; }
    }
    Check(Math.Abs(1200 * Math.Log2(bestFrequency / frequency)) < 20, $"{note}{octave} is tuned within 20 cents");
    Check(bestPower > 4 * Math.Max(TonePower(samples, frequency / 2), TonePower(samples, frequency / 4)),
        $"{note}{octave} has the intended fundamental octave");
}

Console.WriteLine($"Passed {checks} Grip sound checks.");

static double TonePower(short[] samples, double frequency)
{
    const int start = 2400, count = 9600;
    double coefficient = 2 * Math.Cos(2 * Math.PI * frequency / 24000);
    double previous = 0, beforePrevious = 0;
    for (int i = 0; i < count; i++)
    {
        double sample = samples[start + i] * (.5 - .5 * Math.Cos(2 * Math.PI * i / (count - 1)));
        double value = sample + coefficient * previous - beforePrevious;
        beforePrevious = previous;
        previous = value;
    }
    return previous * previous + beforePrevious * beforePrevious - coefficient * previous * beforePrevious;
}

sealed class FakePlayer : IAudioPlayer
{
    public bool ThrowOnStop { get; init; }
    public bool Disposed { get; private set; }
    public int PlayCount { get; private set; }
    public bool IsPlaying { get; private set; }
    public double Volume { get; set; }
    public bool Loop { get; set; }
    public double Balance { get; set; }
    public double Speed { get; set; }
    public double Duration => 1;
    public double CurrentPosition => 0;
    public double MinimumSpeed => 1;
    public double MaximumSpeed => 1;
    public bool CanSetSpeed => false;
    public bool CanSeek => false;
    public event EventHandler? PlaybackEnded { add { } remove { } }
    public event EventHandler? Error { add { } remove { } }
    public void Play() { IsPlaying = true; PlayCount++; }
    public void Pause() => IsPlaying = false;
    public void Stop()
    {
        if (ThrowOnStop) throw new InvalidOperationException("Native player already stopped");
        IsPlaying = false;
    }
    public void Dispose() { Disposed = true; IsPlaying = false; }
    public void Seek(double position) { }
    public void SetSpeed(double speed) { }
    public void SetSource(Stream stream) { }
}
