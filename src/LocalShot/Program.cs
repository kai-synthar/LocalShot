// src/LocalShot/Program.cs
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
        using var context = new TrayApplicationContext();
        Application.Run(context);
    }
}
