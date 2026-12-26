using System.Windows;

namespace Desktop;

public partial class App : Application
{
    private Mutex? mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        mutex = new Mutex(false, @"Local\WarehouseDemoStock8", out bool created);
        if (!created)
        {
            MessageBox.Show("Склад уже открыт. Перейдите в запущенное окно.");
            Shutdown();
            return;
        }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        mutex?.Dispose();
        base.OnExit(e);
    }
}
