namespace AppMouseButtons.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One copy per user session: two hooks would both act on the same click.
        using var mutex = new Mutex(true, @"Local\app-mouse-buttons-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("app-mouse-buttons is already running. Look for its mouse icon in the tray.", "app-mouse-buttons");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        TrayContext context;
        try { context = new TrayContext(); }
        catch (Exception) { return; } // the reason was already shown to the user
        Application.Run(context);
    }
}
