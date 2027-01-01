namespace Asmr;

public partial class App : Application
{
    internal static string Base = Store.Dir;
    internal static bool Test;
    Mutex? mutex;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Test = e.Args.Length >= 2 && e.Args[0] == "--self-test";
        if (Test)
            Base = Path.Combine(Path.GetFullPath(e.Args[1]), "test-data");
        Directory.CreateDirectory(Base);
        DispatcherUnhandledException += (_, a) => { Error(a.Exception); a.Handled = true; Shutdown(1); };
        try
        {
            if (!Test)
            {
                mutex = new Mutex(true, @"Local\asmr_player_desktop_01", out var created);
                if (!created)
                {
                    MessageBox.Show("播放器已经打开。", "asmr_player");
                    Shutdown();
                    return;
                }
            }
            var main = new Main();
            MainWindow = main;
            if (Test)
            {
                main.ShowActivated = false;
                main.ShowInTaskbar = false;
                main.WindowStartupLocation = WindowStartupLocation.Manual;
                main.Left = -10000;
                main.Top = 0;
            }
            main.Show();
            if (Test)
                _ = main.RunTests(e.Args[1]);
        }
        catch (Exception ex) { Error(ex); Shutdown(1); }
    }
    public static void Error(Exception e)
    {
        try
        {
            File.AppendAllText(Path.Combine(Base, "error.log"), DateTime.Now + "  " + e + "\n");
        }
        catch { }
        if (!Test)
            MessageBox.Show(e.Message + "\n错误详情：" + Base, "asmr_player");
    }
}
