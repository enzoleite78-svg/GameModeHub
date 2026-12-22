// ARQUIVO: App.xaml.cs. Início do GameModeHub: uma janela só. O mutex NÃO pode ser "GameModeHub.Unica": esse nome é do GameModeOn antigo (até a 3.4.45).
using System;
using System.Threading;
using System.Windows;

namespace GameModeHub
{
    public partial class App : Application
    {
        Mutex _unica;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _unica = new Mutex(true, "GameModeHub.Central" + Ambiente.Sufixo, out bool primeira);
            if (!primeira)
            {
                MessageBox.Show("O GameModeHub já está aberto.", "GameModeHub", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown(); return;
            }
            DispatcherUnhandledException += (s, a) =>
            {
                Ambiente.Anotar("Erro: " + a.Exception); a.Handled = true;
                if (MainWindow == null || !MainWindow.IsVisible) { MessageBox.Show("O GameModeHub não conseguiu abrir:\n\n" + a.Exception.Message, "GameModeHub", MessageBoxButton.OK, MessageBoxImage.Warning); Shutdown(); }
            };
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
    }
}
