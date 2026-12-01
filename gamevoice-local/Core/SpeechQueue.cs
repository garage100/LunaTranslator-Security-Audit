// SPDX-License-Identifier: GPL-3.0-only
namespace GameVoice;

public sealed record SpeechRequest(string Text, string? VoiceId, int Rate, int Volume,
    int CpuThreads = 2, string? SapiVoiceId = null, VoiceRole Role = VoiceRole.Unknown);

public interface ILocalSpeech
{
    Task SpeakAsync(SpeechRequest request, CancellationToken token);
}

public sealed class SpeechQueue(ILocalSpeech engine, Action<string> report) : IAsyncDisposable
{
    private const int Capacity = 5;
    private readonly object gate = new();
    private readonly Queue<SpeechRequest> pending = new();
    private CancellationTokenSource? active;
    private Task? worker;
    private bool disposed;

    public int Pending { get { lock (gate) return pending.Count; } }

    public bool Enqueue(SpeechRequest request, bool interrupt = false, bool replaceWaiting = false)
    {
        if (request.Text.Length is < 1 or > 1600 || request.Rate is < -5 or > 5 ||
            request.Volume is < 0 or > 100 || request.CpuThreads is < 1 or > 4) throw new ArgumentException("Invalid speech request.");
        lock (gate)
        {
            if (disposed) return false;
            if (interrupt || replaceWaiting) pending.Clear();
            if (interrupt) active?.Cancel();
            if (pending.Count >= Capacity) return false;
            pending.Enqueue(request);
            worker ??= Task.Run(Drain);
            return true;
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            pending.Clear();
            active?.Cancel();
        }
    }

    private async Task Drain()
    {
        while (true)
        {
            SpeechRequest request;
            CancellationTokenSource cancellation;
            lock (gate)
            {
                if (pending.Count == 0)
                {
                    worker = null;
                    return;
                }
                request = pending.Dequeue();
                cancellation = active = new();
            }
            try
            {
                report("Speech started");
                await engine.SpeakAsync(request, cancellation.Token).ConfigureAwait(false);
                report("Speech finished");
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                report("Speech interrupted");
            }
            catch (Exception error)
            {
                report($"Speech error ({error.GetType().Name})");
            }
            finally
            {
                lock (gate)
                {
                    active = null;
                    cancellation.Dispose();
                }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task? closing;
        lock (gate)
        {
            disposed = true;
            pending.Clear();
            active?.Cancel();
            closing = worker;
        }
        if (closing is not null) await closing.ConfigureAwait(false);
    }
}
