using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RunPlcNet.Application.Modbus;
using RunPlcNet.Application.Run;
using RunPlcNet.Application.Repositories;
using RunPlcNet.Infrastructure.Modbus;
using RunPlcNet.Infrastructure.Data;
using RunPlcNet.Infrastructure.Repositories;
using System;
using System.IO;

namespace RunPlcNet.App;

public static class AppBootstrapper
{
    public static IHost BuildHost(string rootDir)
    {
        AppPaths.RootDirectory = rootDir;
        Directory.CreateDirectory(AppPaths.DataDirectory);
        Directory.CreateDirectory(AppPaths.LogsDirectory);

        if (!File.Exists(AppPaths.DbFilePath) && File.Exists(AppPaths.LegacyDbFilePath))
        {
            File.Copy(AppPaths.LegacyDbFilePath, AppPaths.DbFilePath, overwrite: false);
        }

        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseSqlite($"Data Source={AppPaths.DbFilePath}");
                });

                services.AddScoped<IPlcInfoRepository, PlcInfoRepository>();
                services.AddScoped<IPlcAddrRepository, PlcAddrRepository>();
                services.AddScoped<IPlcRunRepository, PlcRunRepository>();
                services.AddSingleton<IModbusService, NModbusService>();
                services.AddScoped<PlcRunExecutor>();

                services.AddTransient<MainWindow>();
            })
            .Build();

        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.Migrate();
        }

        return host;
    }
}
