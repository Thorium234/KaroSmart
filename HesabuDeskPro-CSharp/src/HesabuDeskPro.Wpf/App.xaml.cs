using System.Windows;
using HesabuDeskPro.Data;
using HesabuDeskPro.Wpf.Views;

namespace HesabuDeskPro.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };

        Database.Configure();
        AppServices.Seed.EnsureSeedData();

        var login = new LoginWindow();
        bool? result = login.ShowDialog();
        if (result != true)
        {
            Shutdown();
            return;
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { Database.Instance.CheckpointWal(); Database.Instance.Close(); }
        catch { /* best-effort shutdown */ }
        base.OnExit(e);
    }
}
