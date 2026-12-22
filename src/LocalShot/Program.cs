// src/LocalShot/Program.cs
using System.Runtime.CompilerServices;
using LocalShot.Tray;

namespace LocalShot;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Другий екземпляр не зміг би зареєструвати той самий хоткей.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\LocalShot.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Run();
    }

    /// <summary>
    /// Окремий метод без вбудовування: завантаження збірок WPF саме вмикає слабший режим System DPI.
    /// PerMonitorV2 має бути встановлений раніше, інакше рамка зсувалася б на моніторах із різним масштабом.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run()
    {
        var app = new App();
        using var tray = new TrayController(app.Shutdown);
        app.Run();
    }
}
