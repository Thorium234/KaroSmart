using System.IO;
using HesabuDeskPro.Data;

namespace HesabuDeskPro.Tests;

internal static class TestDb
{
    public static string NewTempDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "hesabutests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void Initialize(string dir)
    {
        try { Database.Instance.Close(); } catch { /* first run */ }
        Environment.SetEnvironmentVariable("SCHACCS_DATA_DIR", dir);
        Database.Configure(dir);
    }

    public static void Cleanup(string dir)
    {
        try { Database.Instance.Close(); } catch { }
        try { Directory.Delete(dir, true); } catch { /* locked files on Windows */ }
    }
}
