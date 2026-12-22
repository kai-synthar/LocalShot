// src/LocalShot/App.xaml.cs
using System.Windows.Threading;

namespace LocalShot;

/// <summary>Дає вікнам WPF тему й цикл повідомлень. Головного вікна немає: програма живе в треї.</summary>
public partial class App : System.Windows.Application
{
    public App()
    {
        InitializeComponent();
        DispatcherUnhandledException += OnUnhandledException;
    }

    // Помилка в меню чи налаштуваннях не має зупиняти програму, яка чекає на хоткей у фоні.
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        System.Windows.MessageBox.Show(e.Exception.ToString(), "LocalShot: неочікувана помилка");
        e.Handled = true;
    }
}
