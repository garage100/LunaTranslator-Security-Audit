# Known limitations

| Area | Limit and remaining check |
|---|---|
| Windows execution | The Windows x64 PE artifacts were built from Linux. The GUI, foreground capture, TTS playback, hotkeys, native Windows loading, standard-user launch and Windows PowerShell build remain to be exercised on a supported Windows machine. |
| Visible desktop capture | Windowed or borderless play is the intended path. Exclusive fullscreen, protected content, remote sessions, GPU overlays and always-on-top windows can yield black or mixed pixels. Foreground and geometry checks cannot rule out every overlay or a focus change between checks. Multi-monitor DPI and mixed refresh rates need a real test. |
| Recognition | English only. Stylized lettering, low contrast, noisy or moving backgrounds and tiny speaker labels can impair results. Select separate, tight boxes. Dialogue and speaker boxes each have a 2.1-million-pixel OCR limit. |
| Timing and duplicates | The dwell is a heuristic. A game that pauses mid-line longer than the configured dwell can trigger premature speech. A late continuation that begins with an already-spoken partial line can be suppressed. A visibly repeated line may need a sustained blank between presentations. |
| Speaker and roles | Matching uses the visible name and exact normalized aliases. A misspelling can use the fallback. Role and voice mapping are manual. A portrait region stores geometry for a future matcher. |
| Voice inventory | English voice availability, quality, rate and output device vary with Windows. The installed OneCore path and the Microsoft SAPI vendor filter require host testing. SAPI fallback is attempted when a OneCore engine failure matches a supported exception or the requested voice is unavailable. |
| Performance | OCR is CPU-only with bounded regions and a single loop. Gaming CPU, RAM, latency and power overhead have not been measured on Windows. |
| Profile data | Profile JSON is per-user plain text and contains selected window titles, names and preferences. An unreadable file is preserved, and its current session is kept in memory. |
| Verification | Microsoft-authored NuGet packages passed the available signature verification with warnings about unavailable revocation information. The WinSDK package’s binary redistribution terms are linked in the notices and should be reviewed before redistributing a built bundle. |
