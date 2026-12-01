// SPDX-License-Identifier: GPL-3.0-only
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GameVoice.Desktop;

internal static class WinMmPlayback
{
    private const int WaveHeaderBytes = 44;
    private const uint CallbackEvent = 0x00050000;
    private const int HeaderDone = 1;

    public static void Play(byte[] wav, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var notification = new EventWaitHandle(false, EventResetMode.AutoReset);
        var format = new WaveFormat { Tag = 1, Channels = 1, SampleRate = 24_000, BytesPerSecond = 48_000,
            BlockAlign = 2, BitsPerSample = 16 };
        Check(Open(out var device, uint.MaxValue, ref format, notification.SafeWaitHandle.DangerousGetHandle(),
            0, CallbackEvent));
        var headerSize = (uint)Marshal.SizeOf<WaveHeader>();
        var header = IntPtr.Zero;
        GCHandle pin = default;
        var prepared = false;
        try
        {
            pin = GCHandle.Alloc(wav, GCHandleType.Pinned);
            header = Marshal.AllocHGlobal((int)headerSize);
            Marshal.StructureToPtr(new WaveHeader
            {
                Data = pin.AddrOfPinnedObject() + WaveHeaderBytes,
                Length = (uint)(wav.Length - WaveHeaderBytes)
            }, header, false);
            Check(Prepare(device, header, headerSize));
            prepared = true;
            token.ThrowIfCancellationRequested();
            Check(Write(device, header, headerSize));
            var deadline = TimeSpan.FromSeconds((wav.Length - WaveHeaderBytes) / 48000.0 + 5);
            var clock = Stopwatch.StartNew();
            var flags = Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.Flags)).ToInt32();
            WaitHandle[] waits = [notification, token.WaitHandle];
            while ((Marshal.ReadInt32(header, flags) & HeaderDone) == 0)
            {
                token.ThrowIfCancellationRequested();
                var remaining = deadline - clock.Elapsed;
                if (remaining <= TimeSpan.Zero || WaitHandle.WaitAny(waits, remaining) == WaitHandle.WaitTimeout)
                    throw new InvalidOperationException("Audio device did not complete playback.");
            }
            token.ThrowIfCancellationRequested();
        }
        finally
        {
            // Reset returns queued buffers to the caller before their backing memory is freed.
            Reset(device);
            var released = !prepared || Unprepare(device, header, headerSize) == 0;
            Close(device);
            // A broken driver may fail to return the buffer. Keep it pinned in this rare case.
            if (released)
            {
                if (header != 0) Marshal.FreeHGlobal(header);
                if (pin.IsAllocated) pin.Free();
            }
        }
    }

    private static void Check(uint status)
    {
        if (status != 0) throw new Win32Exception($"Local audio playback failed ({status}).");
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort Tag, Channels;
        public uint SampleRate, BytesPerSecond;
        public ushort BlockAlign, BitsPerSample, Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public nint Data;
        public uint Length, Recorded;
        public nint User;
        public uint Flags, Loops;
        public nint Next, Reserved;
    }

    [DllImport("winmm.dll", EntryPoint = "waveOutOpen")]
    private static extern uint Open(out nint device, uint mapper, ref WaveFormat format, nint callback, nint context, uint flags);
    [DllImport("winmm.dll", EntryPoint = "waveOutPrepareHeader")]
    private static extern uint Prepare(nint device, nint header, uint size);
    [DllImport("winmm.dll", EntryPoint = "waveOutWrite")]
    private static extern uint Write(nint device, nint header, uint size);
    [DllImport("winmm.dll", EntryPoint = "waveOutReset")]
    private static extern uint Reset(nint device);
    [DllImport("winmm.dll", EntryPoint = "waveOutUnprepareHeader")]
    private static extern uint Unprepare(nint device, nint header, uint size);
    [DllImport("winmm.dll", EntryPoint = "waveOutClose")]
    private static extern uint Close(nint device);
}
