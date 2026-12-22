// tests/LocalShot.Tests/PrivacyTests.cs
using System.Runtime.InteropServices;
using System.Reflection;
using LocalShot.Core.Settings;

namespace LocalShot.Tests;

/// <summary>Критерій приймання з ТЗ: у програмі немає мережевого коду й сторонніх пакетів.</summary>
public class PrivacyTests
{
    private static readonly Assembly[] Product = [typeof(Program).Assembly, typeof(AppSettings).Assembly];

    [Fact]
    public void НемаєПосиланьНаМережевіТаСторонніЗбірки()
    {
        foreach (var reference in Product.SelectMany(a => a.GetReferencedAssemblies()))
        {
            string name = reference.Name!;
            Assert.False(name.StartsWith("System.Net", StringComparison.Ordinal), name);
            Assert.True(
                name.StartsWith("System.", StringComparison.Ordinal)
                || name is "System" or "LocalShot.Core" or "Microsoft.Win32.Registry" or "Microsoft.Win32.Primitives"
                    or "WindowsBase" or "PresentationCore" or "PresentationFramework", // WPF, частина .NET.
                name);
        }
    }

    [Fact]
    public void ІмпортуютьсяЛишеВідоміСистемніБібліотеки()
    {
        string[] allowed = ["user32.dll", "shell32.dll", "shcore.dll", "dxgi.dll", "d3d11.dll", "dwmapi.dll"];
        var imported = Product.SelectMany(a => a.GetTypes())
            .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Select(m => m.GetCustomAttribute<DllImportAttribute>()?.Value)
            .OfType<string>()
            .Distinct();
        Assert.All(imported, dll => Assert.Contains(dll, allowed));
    }
}
