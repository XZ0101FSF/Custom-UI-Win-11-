using Application = System.Windows.Application;
using System.Threading;
using System.Windows;
using CustomShell.Services;

namespace CustomShell;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private bool _ownsMutex;

    public App()
    {
        ShellDiagnostics.Write("Application constructed");
        DispatcherUnhandledException += (_, args) =>
            ShellDiagnostics.Write("Unhandled WPF dispatcher exception", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ShellDiagnostics.Write($"Unhandled AppDomain exception (terminating={args.IsTerminating})",
                args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ShellDiagnostics.Write("Unobserved task exception", args.Exception);
            args.SetObserved();
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        ShellDiagnostics.Write("OnStartup entered");
        _instanceMutex = new Mutex(
            initiallyOwned: true,
            name: @"Local\CustomShell.DesktopShell.Singleton",
            createdNew: out _ownsMutex);

        if (!_ownsMutex)
        {
            ShellDiagnostics.Write("A shell instance is already running; this process will exit");
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        ShellDiagnostics.Write("Single-instance mutex acquired");
        base.OnStartup(e);

        try
        {
            ShellDiagnostics.Write("Creating main window");
            var shell = new MainWindow();
            MainWindow = shell;
            ShellDiagnostics.Write("Showing main window");
            shell.Show();
            ShellDiagnostics.Write("Main window Show returned");
        }
        catch (Exception ex)
        {
            ShellDiagnostics.Write("Main window startup failed", ex);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ShellDiagnostics.Write("Application exiting");
        if (_ownsMutex)
        {
            try
            {
                _instanceMutex?.ReleaseMutex();
            }
            catch (ApplicationException ex)
            {
                ShellDiagnostics.Write("Could not release mutex cleanly; OS will release it", ex);
            }
        }

        _instanceMutex?.Dispose();
        _instanceMutex = null;
        base.OnExit(e);
    }
}
