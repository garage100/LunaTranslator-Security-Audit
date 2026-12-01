// SPDX-License-Identifier: GPL-3.0-only
namespace GameVoice;

public sealed class FallbackSpeech(ILocalSpeech primary, ILocalSpeech fallback, Action<string> report) : ILocalSpeech
{
    public async Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            await primary.SpeakAsync(request, token).ConfigureAwait(false);
        }
        catch (Exception error) when (!token.IsCancellationRequested && IsUnavailable(error))
        {
            report($"Kokoro could not play this line ({error.GetType().Name}). Trying local SAPI fallback.");
            await fallback.SpeakAsync(request, token).ConfigureAwait(false);
        }
    }

    private static bool IsUnavailable(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or DllNotFoundException or
            EntryPointNotFoundException or BadImageFormatException or InvalidOperationException or
            System.ComponentModel.Win32Exception or NotSupportedException;
}
