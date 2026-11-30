// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace GameVoice.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // Hold a per-user file lock while editing a shared profile collection.
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameVoiceLocal");
        try
        {
            Directory.CreateDirectory(directory);
            using var file = new FileStream(Path.Combine(directory, "running.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
            Application.Run(new MainForm(Path.Combine(directory, "profiles.json")));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Could not open the local settings folder. Close any other GameVoice instance and check access.",
                "GameVoice Local", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
