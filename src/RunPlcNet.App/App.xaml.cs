using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Windows;

namespace RunPlcNet.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var rootDir = FindRootDirectory();
        _host = AppBootstrapper.BuildHost(rootDir);

        var mainWindow = _host.Services.GetService(typeof(MainWindow)) as MainWindow;
        mainWindow?.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }

    private static string FindRootDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var sln = Path.Combine(dir.FullName, "RunPlcNet.sln");
            if (File.Exists(sln))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        return AppContext.BaseDirectory;
    }
}

