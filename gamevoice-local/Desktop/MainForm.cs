// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using GameVoice;
using GameVoice.Neural;

namespace GameVoice.Desktop;

internal sealed class MainForm : Form
{
    private static readonly Color Back = Color.FromArgb(20, 25, 34);
    private static readonly Color Card = Color.FromArgb(29, 37, 49);
    private static readonly Color Accent = Color.FromArgb(144, 229, 219);
    private static readonly Color Fore = Color.FromArgb(230, 237, 245);
    private static readonly VoiceRole[] Roles = [VoiceRole.Male, VoiceRole.Female, VoiceRole.Narrator, VoiceRole.Unknown];
    private readonly ComboBox profilesBox = Combo(220);
    private readonly ComboBox windowsBox = Combo(360);
    private readonly ComboBox fallback = Combo(130);
    private readonly ComboBox previewRole = Combo(120);
    private readonly ComboBox characterVoice = Combo(330);
    private readonly ComboBox characterRole = Combo(125);
    private readonly ComboBox sapiVoice = Combo(330);
    private readonly NumericUpDown cpuThreads = Number(1, 4, 1);
    private readonly TextBox previewText = Entry(390);
    private readonly CheckBox customRate = new() { Text = "Override speed", AutoSize = true };
    private readonly CheckBox customVolume = new() { Text = "Override volume", AutoSize = true };
    private readonly NumericUpDown characterRate = Number(-5, 5, 1);
    private readonly NumericUpDown characterVolume = Number(0, 100, 5);
    private readonly Dictionary<VoiceRole, ComboBox> voices = new();
    private readonly NumericUpDown dwell = Number(350, 3000, 50);
    private readonly NumericUpDown rate = Number(-5, 5, 1);
    private readonly NumericUpDown volume = Number(0, 100, 5);
    private readonly CheckBox interrupt = new() { Text = "Interrupt for new dialogue", AutoSize = true };
    private readonly CheckBox hotkeys = new() { Text = "Enable correction hotkeys", AutoSize = true };
    private readonly TextBox name = Entry(190);
    private readonly TextBox aliases = Entry(300);
    private readonly ComboBox mappings = Combo(220);
    private readonly Label status = Caption("Ready", Accent);
    private readonly Label regions = Caption("", Fore);
    private readonly Label counters = Caption("", Fore);
    private readonly TextBox latest = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    private readonly ListBox logs = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 225 };
    private readonly Stopwatch time = Stopwatch.StartNew();
    private readonly ProfileStore store;
    private readonly SpeechQueue speech;
    private readonly KokoroSpeech kokoro;
    private readonly IReadOnlyList<InstalledVoice> installed;
    private readonly List<int> registered = [];
    private readonly List<Profile> profiles;
    private bool updating, busy, picking, paused, closing, closed;
    private bool overwriteAllowed = true;
    private CancellationTokenSource? run;
    private RecognitionSession? recognition;
    private TesseractOcr? ocr;
    private GameWindow? target;
    private Dialogue? spoken;
    private string lastKnownSpeaker = "";
    private Profile Current => profiles[Math.Max(0, profilesBox.SelectedIndex)];
    private int frames;

    public MainForm(string settings)
    {
        Text = "GameVoice Local";
        Size = new Size(930, 775);
        MinimumSize = new Size(740, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = Back;
        ForeColor = Fore;
        store = new ProfileStore(settings);
        kokoro = new KokoroSpeech(Log);
        speech = new SpeechQueue(new FallbackSpeech(kokoro, new WindowsSpeech(), ReportSpeechFallback), Log);
        installed = WindowsSpeech.Voices();
        try { profiles = store.Load(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            profiles = [];
            overwriteAllowed = false;
        }
        if (profiles.Count == 0) profiles.Add(new Profile());
        BuildControls();
        UpdateProfiles(0);
        timer.Tick += async (_, _) => await CaptureTick();
        FormClosing += CloseAfterSpeech;
        Shown += (_, _) =>
        {
            Log($"English Kokoro voices: {KokoroCatalog.Voices.Count}. Installed Microsoft SAPI fallbacks: {installed.Count}.");
            if (!overwriteAllowed) Log("Settings could not be read. The existing file is preserved and this session will not save.");
        };
    }

    private void BuildControls()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 2 };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        header.Controls.Add(new Label { Text = "GameVoice Local", ForeColor = Accent, Font = new Font("Segoe UI", 23, FontStyle.Bold), AutoSize = true });
        header.Controls.Add(status);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var capture = Page(tabs, "Capture");
        var voice = Page(tabs, "Voices");
        var people = Page(tabs, "Characters");
        var diagnostics = Page(tabs, "Diagnostics");
        shell.Controls.Add(header, 0, 0);
        shell.Controls.Add(tabs, 0, 1);
        Controls.Add(shell);

        var captureRows = Rows(capture);
        captureRows.Controls.Add(Row(Caption("Profile"), profilesBox, Button("New profile", NewProfile), Button("Rename", RenameProfile)));
        captureRows.Controls.Add(Row(Caption("Game window"), windowsBox, Button("Refresh list", RefreshWindows)));
        captureRows.Controls.Add(Row(Button("Select dialogue", () => PickRegion("dialogue")),
            Button("Select speaker", () => PickRegion("speaker")), Button("Select portrait", () => PickRegion("portrait")),
            Button("Clear optional regions", () => {
                if (run is not null || picking) return;
                Current.Speaker = Current.Portrait = null;
                ShowRegions();
                Persist();
            })));
        captureRows.Controls.Add(Row(regions));
        captureRows.Controls.Add(Row(Caption("Stabilization (ms)"), dwell, Button("Save settings", SaveSettings)));
        captureRows.Controls.Add(Row(Button("Start monitoring", StartMonitoring, true), Button("Stop monitoring", StopMonitoring),
            Button("Stop / clear speech", speech.Stop)));
        captureRows.Controls.Add(new Label { Text = "After selecting a region or starting monitoring, switch back to the selected game.", AutoSize = true, MaximumSize = new Size(590, 0), Margin = new Padding(4, 12, 4, 0) });

        var voiceRows = Rows(voice);
        foreach (var role in Roles)
        {
            var box = Combo(320);
            box.Items.Add("Automatic Kokoro voice");
            box.Items.AddRange(KokoroCatalog.Voices.Cast<object>().ToArray());
            voices.Add(role, box);
            voiceRows.Controls.Add(Row(Caption(role + " voice"), box));
        }
        fallback.Items.AddRange(Roles.Cast<object>().ToArray());
        previewRole.Items.AddRange(Roles.Cast<object>().ToArray());
        previewRole.SelectedIndex = 2;
        voiceRows.Controls.Add(Row(Caption("Unmapped speaker"), fallback, Caption("Speed"), rate, Caption("Volume %"), volume));
        voiceRows.Controls.Add(Row(Caption("Kokoro CPU threads"), cpuThreads, interrupt, hotkeys));
        sapiVoice.Items.Add("Automatic Microsoft SAPI fallback");
        sapiVoice.Items.AddRange(installed.Cast<object>().ToArray());
        voiceRows.Controls.Add(Row(Caption("SAPI fallback"), sapiVoice));
        previewText.MaxLength = 320;
        voiceRows.Controls.Add(Row(Caption("Preview text"), previewText));
        voiceRows.Controls.Add(Row(previewRole, Button("Preview voice", Preview), Button("Stop / clear speech", speech.Stop),
            Button("Save settings", SaveSettings)));

        var peopleRows = Rows(people);
        peopleRows.Controls.Add(Row(Caption("Saved speaker"), mappings, Button("Edit saved speaker", EditMapping),
            Button("Remove saved speaker", RemoveMapping)));
        peopleRows.Controls.Add(Row(Caption("Speaker name"), name, Button("Use detected name", () => name.Text = lastKnownSpeaker)));
        peopleRows.Controls.Add(Row(Caption("Aliases separated by |"), aliases));
        characterRole.Items.AddRange(Roles.Take(3).Cast<object>().ToArray());
        characterVoice.Items.Add("Use role default");
        characterVoice.Items.AddRange(KokoroCatalog.Voices.Cast<object>().ToArray());
        customRate.CheckedChanged += (_, _) => characterRate.Enabled = customRate.Checked;
        customVolume.CheckedChanged += (_, _) => characterVolume.Enabled = customVolume.Checked;
        peopleRows.Controls.Add(Row(Caption("Kokoro voice"), characterVoice));
        peopleRows.Controls.Add(Row(Caption("Role preset"), characterRole, customRate, characterRate, customVolume, characterVolume));
        peopleRows.Controls.Add(Row(Button("Save mapping", SaveCharacter, true),
            Button("Preview character", PreviewCharacter), Button("Stop / clear speech", speech.Stop)));
        peopleRows.Controls.Add(Row(Caption("Optional hotkeys: Ctrl+Alt+Shift+1 / 2 / 3 assign Male / Female / Narrator.")));
        peopleRows.Controls.Add(Row(Caption("Hotkeys revise the last detected line and save the role when a speaker name is visible.")));

        var diag = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
        diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        diag.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        diag.RowStyles.Add(new RowStyle(SizeType.Percent, 63));
        latest.BackColor = Back;
        latest.ForeColor = Fore;
        logs.BackColor = Back;
        logs.ForeColor = Fore;
        diag.Controls.Add(counters, 0, 0);
        diag.Controls.Add(latest, 0, 1);
        diag.Controls.Add(Row(Button("Clear diagnostics", () => { logs.Items.Clear(); latest.Clear(); }),
            Button("Check local OCR", CheckOcr)), 0, 2);
        diag.Controls.Add(logs, 0, 3);
        diagnostics.Controls.Add(diag);

        profilesBox.SelectedIndexChanged += (_, _) =>
        {
            if (updating) return;
            StopMonitoring();
            LoadSettings();
        };
        windowsBox.SelectedIndexChanged += (_, _) => { if (!updating) StopMonitoring(); };
    }

    private static TabPage Page(TabControl tabs, string label)
    {
        var page = new TabPage(label) { BackColor = Card, ForeColor = Fore };
        tabs.TabPages.Add(page);
        return page;
    }

    private static FlowLayoutPanel Rows(Control parent)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(13),
            FlowDirection = FlowDirection.TopDown, WrapContents = false };
        parent.Controls.Add(panel);
        return panel;
    }

    private static FlowLayoutPanel Row(params Control[] elements)
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        row.Controls.AddRange(elements);
        return row;
    }

    private static ComboBox Combo(int width) => new() { Width = width, DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = Back, ForeColor = Fore, Margin = new Padding(5, 6, 8, 5) };
    private static TextBox Entry(int width) => new() { Width = width, BackColor = Back, ForeColor = Fore,
        Margin = new Padding(5, 6, 8, 5), MaxLength = 1350 };
    private static NumericUpDown Number(int min, int max, int step) => new() { Width = 77, Minimum = min, Maximum = max,
        Increment = step, BackColor = Back, ForeColor = Fore, Margin = new Padding(5, 6, 8, 5) };
    private static Label Caption(string text, Color? color = null) => new() { Text = text, AutoSize = true,
        ForeColor = color ?? Fore, Margin = new Padding(2, 8, 4, 5) };

    private static Button Button(string text, Action action, bool primary = false)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(0, 32),
            FlatStyle = FlatStyle.Flat, BackColor = primary ? Accent : Back, ForeColor = primary ? Back : Fore,
            Padding = new Padding(8, 0, 8, 0), Margin = new Padding(4, 4, 4, 4) };
        button.FlatAppearance.BorderColor = Color.FromArgb(82, 108, 132);
        button.Click += (_, _) => action();
        return button;
    }

    private void UpdateProfiles(int index)
    {
        updating = true;
        profilesBox.Items.Clear();
        foreach (var profile in profiles) profilesBox.Items.Add(profile.Name);
        profilesBox.SelectedIndex = index;
        updating = false;
        LoadSettings();
    }

    private void LoadSettings()
    {
        var profile = Current;
        updating = true;
        rate.Value = profile.Rate;
        volume.Value = profile.Volume;
        dwell.Value = profile.StabilizationMs;
        cpuThreads.Value = profile.KokoroThreads;
        previewText.Text = profile.PreviewText;
        sapiVoice.SelectedIndex = 0;
        if (profile.SapiFallbackVoiceId is { } fallbackVoice)
        {
            var selectedSapi = installed.FirstOrDefault(item => item.Id == fallbackVoice);
            if (selectedSapi is not null) sapiVoice.SelectedItem = selectedSapi;
        }
        fallback.SelectedItem = profile.Fallback;
        interrupt.Checked = profile.Interrupt;
        hotkeys.Checked = profile.Hotkeys;
        foreach (var pair in voices)
        {
            pair.Value.SelectedIndex = 0;
            if (profile.Voices.TryGetValue(pair.Key, out var id))
            {
                var voice = KokoroCatalog.Find(id);
                if (voice is not null) pair.Value.SelectedItem = voice;
            }
        }
        RefreshWindows();
        ShowRegions();
        UpdateMappings();
        name.Clear();
        aliases.Clear();
        characterVoice.SelectedIndex = 0;
        characterRole.SelectedItem = VoiceRole.Narrator;
        customRate.Checked = customVolume.Checked = false;
        characterRate.Enabled = characterVolume.Enabled = false;
        updating = false;
    }

    private void RefreshWindows()
    {
        var previous = windowsBox.SelectedItem as GameWindow;
        var list = WindowCapture.List();
        var saved = Current.WindowTitle;
        var matching = list.Where(item => item.Title == saved).Take(2).ToArray();
        var preserved = previous is null ? null : list.FirstOrDefault(item => item == previous);
        var wasUpdating = updating;
        updating = true;
        windowsBox.Items.Clear();
        windowsBox.Items.AddRange(list.Cast<object>().ToArray());
        windowsBox.SelectedItem = wasUpdating ? (matching.Length == 1 ? matching[0] : null) : preserved;
        updating = wasUpdating;
        if (!wasUpdating && preserved is null) StopMonitoring();
    }

    private void ShowRegions() => regions.Text = $"Dialogue: {Set(Current.Dialogue)}   •   Speaker: {Set(Current.Speaker)}   •   Portrait: {Set(Current.Portrait)}";
    private static string Set(GameVoice.Region? region) => region is null ? "Not selected" : "Selected";

    private void NewProfile()
    {
        if (picking || profiles.Count >= 32) return;
        if (AskName("New profile", "") is not { } label || !Unique(label, null)) return;
        StopMonitoring();
        profiles.Add(new Profile { Name = label });
        UpdateProfiles(profiles.Count - 1);
        Persist();
    }

    private void RenameProfile()
    {
        if (picking || AskName("Rename profile", Current.Name) is not { } label || !Unique(label, Current)) return;
        var index = profilesBox.SelectedIndex;
        StopMonitoring();
        Current.Name = label;
        UpdateProfiles(index);
        Persist();
    }

    private bool Unique(string label, Profile? ignored)
    {
        if (label.Length is > 0 and <= 80 && Profile.Normalize(label).Length > 0 && !label.Any(char.IsControl) &&
            !profiles.Any(profile => profile != ignored && string.Equals(profile.Name, label, StringComparison.OrdinalIgnoreCase)))
            return true;
        SetStatus("Choose a unique profile name of up to 80 characters.");
        return false;
    }

    private string? AskName(string label, string initial)
    {
        using var dialog = new Form { Text = label, ClientSize = new Size(390, 95),
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            BackColor = Card, ForeColor = Fore, MinimizeBox = false, MaximizeBox = false };
        var input = Entry(270);
        input.Text = initial;
        input.MaxLength = 80;
        var confirm = new Button { Text = "Save", DialogResult = DialogResult.OK };
        var content = Row(input, confirm);
        content.Dock = DockStyle.Top;
        dialog.Controls.Add(content);
        dialog.AcceptButton = confirm;
        return dialog.ShowDialog(this) == DialogResult.OK ? input.Text.Trim() : null;
    }

    private void SaveSettings()
    {
        var profile = Current;
        profile.Rate = (int)rate.Value;
        profile.Volume = (int)volume.Value;
        profile.StabilizationMs = (int)dwell.Value;
        profile.KokoroThreads = (int)cpuThreads.Value;
        if (string.IsNullOrWhiteSpace(previewText.Text))
        {
            SetStatus("Enter preview text before saving settings.");
            return;
        }
        profile.PreviewText = previewText.Text;
        profile.Fallback = fallback.SelectedItem is VoiceRole selected ? selected : VoiceRole.Narrator;
        profile.Interrupt = interrupt.Checked;
        profile.Hotkeys = hotkeys.Checked;
        foreach (var pair in voices)
        {
            if (pair.Value.SelectedItem is KokoroVoice voice) profile.Voices[pair.Key] = voice.Id;
            else if (KokoroCatalog.Find(profile.Voices.GetValueOrDefault(pair.Key)) is not null) profile.Voices.Remove(pair.Key);
        }
        profile.SapiFallbackVoiceId = (sapiVoice.SelectedItem as InstalledVoice)?.Id;
        if (Persist()) SetStatus("Settings saved.");
        if (run is not null) ConfigureHotkeys();
    }

    private bool Persist()
    {
        if (!overwriteAllowed)
        {
            SetStatus("Settings remain in memory. The unreadable profile file was preserved.");
            return false;
        }
        try { store.Save(profiles); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            SetStatus("Could not save local profile settings.");
            Log($"Settings error ({error.GetType().Name})");
            return false;
        }
    }

    private async void PickRegion(string kind)
    {
        if (picking) return;
        if (windowsBox.SelectedItem is not GameWindow window)
        {
            SetStatus("Choose a game window first.");
            return;
        }
        StopMonitoring();
        var profile = Current;
        picking = true;
        SetStatus("Switch to the selected game. Capturing a screenshot in four seconds.");
        WindowState = FormWindowState.Minimized;
        Bitmap? snapshot = null;
        try
        {
            await Task.Delay(4000);
            if (closing) return;
            snapshot = await Task.Run(() => WindowCapture.Snapshot(window));
            if (closing) return;
            WindowState = FormWindowState.Normal;
            if (snapshot is null)
            {
                SetStatus("Screenshot unavailable. Keep the selected game foreground and fully on screen.");
                return;
            }
            using var picker = new RegionPicker(snapshot, kind);
            if (picker.ShowDialog(this) != DialogResult.OK || picker.Selected is not { } area) return;
            switch (kind)
            {
                case "dialogue": profile.Dialogue = area; break;
                case "speaker": profile.Speaker = area; break;
                case "portrait": profile.Portrait = area; break;
            }
            profile.WindowTitle = window.Title;
            ShowRegions();
            if (Persist()) SetStatus($"{kind} region saved.");
        }
        catch (Exception error) when (error is ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            SetStatus("The screenshot could not be taken.");
        }
        finally
        {
            snapshot?.Dispose();
            if (!closing) WindowState = FormWindowState.Normal;
            picking = false;
        }
    }

    private void StartMonitoring()
    {
        if (run is not null || picking) return;
        if (windowsBox.SelectedItem is not GameWindow window || Current.Dialogue is null)
        {
            SetStatus("Choose a window and select its dialogue region.");
            return;
        }
        try { recognition = new RecognitionSession(ocr ??= new TesseractOcr()); }
        catch (Exception error) when (IsOcrSetupError(error))
        {
            SetStatus("OCR unavailable. Check the verified model and native library in the build folder.");
            Log($"OCR setup error ({error.GetType().Name})");
            return;
        }
        target = window;
        Current.WindowTitle = window.Title;
        Persist();
        spoken = null;
        frames = 0;
        paused = false;
        run = new CancellationTokenSource();
        ConfigureHotkeys();
        timer.Start();
        SetStatus("Monitoring armed. Switch to the selected game.");
        Log("Monitoring started");
    }

    private void StopMonitoring()
    {
        if (run is null) return;
        timer.Stop();
        run.Cancel();
        run.Dispose();
        run = null;
        ConfigureHotkeys();
        recognition = null;
        spoken = null;
        lastKnownSpeaker = "";
        target = null;
        speech.Stop();
        latest.Clear();
        SetStatus("Monitoring stopped.");
        Log("Monitoring stopped");
    }

    private async Task CaptureTick()
    {
        if (busy || run is null || recognition is null || target is null || Current.Dialogue is not { } roi) return;
        busy = true;
        var token = run.Token;
        var engine = recognition;
        var window = target;
        var profile = Current;
        var speaker = profile.Speaker;
        var start = time.ElapsedMilliseconds;
        try
        {
            var frame = await Task.Run(() => WindowCapture.Read(window, roi, speaker), token);
            token.ThrowIfCancellationRequested();
            if (frame is null)
            {
                PauseCapture();
                return;
            }
            frames++;
            var scene = engine.SceneEpoch;
            var line = await engine.ObserveAsync(frame.Value.Dialogue, frame.Value.Speaker, profile, time.ElapsedMilliseconds, token);
            token.ThrowIfCancellationRequested();
            if (!WindowCapture.IsForeground(window))
            {
                PauseCapture();
                return;
            }
            if (paused || frames == 1) SetStatus("Watching selected regions.");
            paused = false;
            if (scene != engine.SceneEpoch)
            {
                speech.Stop();
                spoken = null;
                Log("Dialogue cleared. Stopped prior scene audio.");
            }
            if (engine.LatestSpeaker.Length > 0) lastKnownSpeaker = engine.LatestSpeaker;
            if (line is not null)
            {
                spoken = line;
                if (!speech.Enqueue(Request(line.Text, line.Role, profile.Find(line.Speaker)), profile.Interrupt, replaceWaiting: true))
                    Log("Speech queue unavailable.");
                else Log("Stabilized dialogue queued");
            }
            var display = engine.LatestSpeaker.Length > 0 ? $"{engine.LatestSpeaker}\r\n{engine.LatestText}" : engine.LatestText;
            if (latest.Text != display) latest.Text = display;
            counters.Text = $"Frames {frames}   •   OCR {engine.OcrCalls}   •   Waiting {speech.Pending}   •   Last sample {time.ElapsedMilliseconds - start} ms";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ArgumentException error)
        {
            StopMonitoring();
            SetStatus(error.Message);
        }
        catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.ExternalException)
        {
            StopMonitoring();
            SetStatus("Capture or OCR failed. Check the window and OCR build files before restarting.");
            Log($"Capture error ({error.GetType().Name})");
        }
        finally { busy = false; }
    }

    private void PauseCapture()
    {
        if (paused) return;
        paused = true;
        recognition?.Pause();
        spoken = null;
        speech.Stop();
        latest.Clear();
        SetStatus("Paused. Bring the selected game to the foreground and keep it on screen.");
        Log("Capture paused");
    }

    private static bool IsOcrSetupError(Exception error) =>
        error is IOException or UnauthorizedAccessException or InvalidDataException or
            DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or InvalidOperationException;

    private void CheckOcr()
    {
        try
        {
            ocr ??= new TesseractOcr();
            Log("Local English OCR model passed SHA256 and initialization");
        }
        catch (Exception error) when (IsOcrSetupError(error)) { Log($"OCR check failed ({error.GetType().Name})"); }
    }

    private KokoroVoice RoleVoice(VoiceRole role) => voices[role].SelectedItem as KokoroVoice ??
        KokoroCatalog.Find(role switch
        {
            VoiceRole.Male => "kokoro:am_michael",
            VoiceRole.Female => "kokoro:af_bella",
            VoiceRole.Narrator => "kokoro:bf_emma",
            _ => KokoroCatalog.DefaultVoice
        }) ?? throw new InvalidOperationException("Missing Kokoro default voice.");

    private SpeechRequest Request(string text, VoiceRole role, CharacterVoice? character = null)
    {
        var id = KokoroCatalog.Find(character?.VoiceId)?.Id ?? RoleVoice(role).Id;
        var fallbackId = (sapiVoice.SelectedItem as InstalledVoice)?.Id ??
            Current.LegacyVoices.GetValueOrDefault(role) ?? Current.Voices.GetValueOrDefault(role);
        return new SpeechRequest(text, id, character?.Rate ?? (int)rate.Value,
            character?.Volume ?? (int)volume.Value, (int)cpuThreads.Value, fallbackId, role);
    }

    private void Preview()
    {
        if (previewRole.SelectedItem is VoiceRole role) PreviewRequest(role, null);
    }

    private void PreviewCharacter()
    {
        if (characterRole.SelectedItem is not VoiceRole role) return;
        PreviewRequest(role, EditingCharacter(role));
    }

    private void PreviewRequest(VoiceRole role, CharacterVoice? character)
    {
        if (string.IsNullOrWhiteSpace(previewText.Text))
        {
            SetStatus("Enter text to preview.");
            return;
        }
        speech.Enqueue(Request(previewText.Text, role, character), interrupt: true);
    }

    private CharacterVoice EditingCharacter(VoiceRole role) => new(name.Text, role,
        aliases.Text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        (characterVoice.SelectedItem as KokoroVoice)?.Id, customRate.Checked ? (int)characterRate.Value : null,
        customVolume.Checked ? (int)characterVolume.Value : null);

    private void UpdateMappings()
    {
        mappings.Items.Clear();
        foreach (var character in Current.Characters) mappings.Items.Add(character.Name);
    }

    private void EditMapping()
    {
        if (mappings.SelectedItem is not string label || Current.Find(label) is not { } character) return;
        name.Text = character.Name;
        aliases.Text = string.Join(" | ", character.Aliases);
        characterRole.SelectedItem = character.Role;
        var selected = KokoroCatalog.Find(character.VoiceId);
        if (selected is null) characterVoice.SelectedIndex = 0;
        else characterVoice.SelectedItem = selected;
        customRate.Checked = character.Rate is not null;
        customVolume.Checked = character.Volume is not null;
        characterRate.Value = character.Rate ?? Current.Rate;
        characterVolume.Value = character.Volume ?? Current.Volume;
        SetStatus($"{character.Name} · {(selected ?? RoleVoice(character.Role)).Name}");
    }

    private void RemoveMapping()
    {
        if (mappings.SelectedItem is not string label || Current.Find(label) is not { } character) return;
        Current.Characters.Remove(character);
        UpdateMappings();
        if (Persist()) SetStatus("Character mapping removed.");
    }

    private void SaveCharacter()
    {
        if (characterRole.SelectedItem is not VoiceRole role) return;
        if (string.IsNullOrWhiteSpace(name.Text))
        {
            SetStatus("Enter a speaker name to save a mapping.");
            return;
        }
        try
        {
            var entry = EditingCharacter(role);
            Current.SetCharacter(entry.Name, role, entry.Aliases, entry.VoiceId, entry.Rate, entry.Volume);
            UpdateMappings();
            if (Persist()) SetStatus($"Voice saved for {entry.Name}.");
        }
        catch (InvalidDataException error) { SetStatus(error.Message); }
    }

    private void CorrectLastLine(VoiceRole role)
    {
        if (spoken is not { } line) return;
        try
        {
            var entry = Current.Find(line.Speaker);
            if (!string.IsNullOrWhiteSpace(line.Speaker))
            {
                Current.SetCharacter(line.Speaker, role, entry?.Aliases ?? [], RoleVoice(role).Id, entry?.Rate, entry?.Volume);
                UpdateMappings();
                if (Persist()) SetStatus($"Character voice corrected to {RoleVoice(role).Name}.");
            }
            speech.Enqueue(Request(line.Text, role, Current.Find(line.Speaker)), interrupt: true);
            Log("Last line replayed with a corrected voice");
        }
        catch (InvalidDataException error) { SetStatus(error.Message); }
    }

    private void ConfigureHotkeys()
    {
        foreach (var id in registered) WindowCapture.Native.UnregisterHotKey(Handle, id);
        registered.Clear();
        if (run is null || !Current.Hotkeys) return;
        for (var index = 0; index < 3; index++)
        {
            const uint Modifiers = 0x4007; // MOD_NOREPEAT | MOD_SHIFT | MOD_CONTROL | MOD_ALT
            var id = 1 + index;
            if (WindowCapture.Native.RegisterHotKey(Handle, id, Modifiers, (uint)(0x31 + index)))
                registered.Add(id);
            else Log($"Correction hotkey {id} unavailable");
        }
    }

    protected override void WndProc(ref Message message)
    {
        var id = (int)message.WParam;
        if (message.Msg == 0x0312 && registered.Contains(id) && run is not null &&
            !paused && target is not null && WindowCapture.IsForeground(target))
            CorrectLastLine(Roles[id - 1]);
        base.WndProc(ref message);
    }

    private void SetStatus(string value) => status.Text = value;

    private void ReportSpeechFallback(string value)
    {
        Log(value);
        if (closing || IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(() => { if (!closing) SetStatus(value); }); }
        catch (InvalidOperationException) { }
    }

    private void Log(string message)
    {
        if (closing || IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(() => Log(message)); }
            catch (InvalidOperationException) { }
            return;
        }
        if (logs.Items.Count >= 120) logs.Items.RemoveAt(0);
        logs.Items.Add($"{DateTime.Now:HH:mm:ss}  {message}");
        logs.TopIndex = logs.Items.Count - 1;
    }

    private async void CloseAfterSpeech(object? sender, FormClosingEventArgs args)
    {
        if (closed) return;
        args.Cancel = true;
        if (closing) return;
        closing = true;
        await Task.Yield();
        StopMonitoring();
        timer.Dispose();
        await speech.DisposeAsync();
        kokoro.Dispose();
        if (ocr is { } localOcr) await Task.Run(localOcr.Dispose);
        closed = true;
        Close();
    }
}
