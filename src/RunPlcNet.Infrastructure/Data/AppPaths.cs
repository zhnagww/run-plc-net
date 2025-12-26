using System.IO;

namespace RunPlcNet.Infrastructure.Data;

public static class AppPaths
{
    public static string RootDirectory { get; set; } = string.Empty;

    public static string DataDirectory => Path.Combine(RootDirectory, "data");

    public static string LogsDirectory => Path.Combine(RootDirectory, "logs");

    public static string DbFilePath => Path.Combine(RootDirectory, "app.db");

    public static string LegacyDbFilePath => Path.Combine(DataDirectory, "app.db");
}
