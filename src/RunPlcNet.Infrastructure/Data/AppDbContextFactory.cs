using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.IO;

namespace RunPlcNet.Infrastructure.Data;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var rootDir = ResolveRootDirectory();
        AppPaths.RootDirectory = rootDir;

        Directory.CreateDirectory(AppPaths.DataDirectory);
        Directory.CreateDirectory(rootDir);

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlite($"Data Source={AppPaths.DbFilePath}");
        return new AppDbContext(optionsBuilder.Options);
    }

    private static string ResolveRootDirectory()
    {
        var current = AppContext.BaseDirectory;
        var dir = new DirectoryInfo(current);
        while (dir != null)
        {
            var sln = Path.Combine(dir.FullName, "RunPlcNet.sln");
            if (File.Exists(sln))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
