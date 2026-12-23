// ARQUIVO: App.xaml.cs. Início do GameModeHub: uma janela só. O mutex NÃO pode ser "GameModeHub.Unica": esse nome é do GameModeOn antigo (até a 3.4.45).
using System;
using System.Threading;
using System.Windows;

namespace GameModeHub
{
    public partial class App : Application
    {
        Mutex _unica; EventWaitHandle _chamar;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _unica = new Mutex(true, "GameModeHub.Central" + Ambiente.Sufixo, out bool primeira);
            _chamar = new EventWaitHandle(false, EventResetMode.AutoReset, "GameModeHub.Mostrar" + Ambiente.Sufixo);
            if (!primeira)
            {
                AllowSetForegroundWindow(-1); _chamar.Set();   // a janela que já existe vem para a frente
                Shutdown(); return;
            }
            DispatcherUnhandledException += (s, a) =>
            {
                Ambiente.Anotar("Erro: " + a.Exception); a.Handled = true;
                if (MainWindow == null || !MainWindow.IsVisible) { MessageBox.Show("O GameModeHub não conseguiu abrir:\n\n" + a.Exception.Message, "GameModeHub", MessageBoxButton.OK, MessageBoxImage.Warning); Shutdown(); }
            };
            Ambiente.LembrarHub();
            // "--programa GameModeLauncher": o launcher abre assim para se atualizar.
            int i = Array.IndexOf(e.Args, "--programa");
            MainWindow = new MainWindow(i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : null);
            MainWindow.Show();
            ThreadPool.RegisterWaitForSingleObject(_chamar, (s, a) => Dispatcher.BeginInvoke((Action)(() =>
            {
                if (MainWindow == null) return;
                if (MainWindow.WindowState == WindowState.Minimized) MainWindow.WindowState = WindowState.Normal;
                MainWindow.Activate();
            })), null, Timeout.Infinite, false);
        }
    }
}
