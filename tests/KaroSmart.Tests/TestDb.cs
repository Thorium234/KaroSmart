using System.IO;
using KaroSmart.Data;

namespace KaroSmart.Tests;

internal static class TestDb
{
    public static string NewTempDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "karosmarttests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void Initialize(string dir)
    {
        try { Database.Instance.Close(); } catch { /* first run */ }
        Environment.SetEnvironmentVariable("KAROSMART_DATA_DIR", dir);
        Database.Configure(dir);
    }

    public static void Cleanup(string dir)
    {
        try { Database.Instance.Close(); } catch { }
        try { Directory.Delete(dir, true); } catch { /* locked files on Windows */ }
    }
}
