// ======================================================================================================
//  ARQUIVO: Ambiente.cs
//  Endereços, pastas e nomes. Na versão normal tudo é fixo; na cópia de teste (-p:Teste=true) variáveis de ambiente trocam por versões de mentira.
//  %APPDATA%\GameModeHub é a pasta do GameModeOn ANTIGO: o Hub nunca grava nela. O registro do Hub fica em %LOCALAPPDATA%\GameModeHubCentral.
// ======================================================================================================
using System;
using System.IO;

namespace GameModeHub
{
    static class Ambiente
    {
#if TESTE
        static string Var(string nome, string normal) => Environment.GetEnvironmentVariable(nome) is { Length: > 0 } v ? v : normal;
#else
        static string Var(string nome, string normal) => normal;
#endif
        /// <summary>RepoOn, RepoLauncher e RepoSync = depósitos com os .exe (a página de cada programa mostra só o Hub).</summary>
        public const string RepoOn = "enzoleite78-svg/GameModeOn-Arquivos", RepoLauncher = "enzoleite78-svg/GameModeLauncher-Arquivos", RepoSync = "enzoleite78-svg/GameModeSync-Arquivos", RepoHub = "enzoleite78-svg/GameModeHub";
        public static readonly string Sufixo = Var("GMHUB_SUFIXO", "");
        public static readonly string Api = Var("GMHUB_API", "https://api.github.com");
        public static readonly string Baixar = Var("GMHUB_BAIXAR", "https://github.com");
        public static readonly string AppData = Var("GMHUB_APPDATA", Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        static readonly string LocalData = Var("GMHUB_LOCAL", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        public static readonly string IdOn = Var("GMHUB_IDON", "{2B8E5C74-1A93-4D6F-8E05-C3A9F7D24B61}_is1");
        /// <summary>Chave do instalador do GameModeLauncher em HKCU\Software (vem do appId dele, que não pode mudar).</summary>
        public static readonly string IdLauncher = Var("GMHUB_IDLAUNCHER", "1e734743-bdeb-5f27-a031-f99386cf0d31");
        public static readonly string Documentos = Var("GMHUB_DOCS", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        public static readonly string Mesa = Var("GMHUB_MESA", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        public static readonly string Menu = Var("GMHUB_MENU", Environment.GetFolderPath(Environment.SpecialFolder.Programs));
        public static readonly string ProcessoSync = Var("GMHUB_PROCSYNC", "GameModeSync");
        public static string Programas => Path.Combine(LocalData, "Programs");
        public static readonly string ChaveRun = Var("GMHUB_RUN", @"Software\Microsoft\Windows\CurrentVersion\Run");
        /// <summary>Mutex do GameModeOn: o novo e o de quando ele se chamava GameModeHub.</summary>
        public static readonly string[] MutexOn = { "GameModeOn.Unica" + Sufixo, "GameModeHub.Unica" + Sufixo };

        public static string PastaDados => Path.Combine(LocalData, "GameModeHubCentral");
        public static string DadosOn => Path.Combine(AppData, "GameModeOn");
        public static string DadosOnAntigo => Path.Combine(AppData, "GameModeHub");

        public static string DadosLauncher => Path.Combine(AppData, "GameModeLauncher");

        /// <summary>O launcher abre o Hub por aqui quando sai versão nova dele (src/main/updateRuntime.ts, findHub).</summary>
        public static void LembrarHub()
        {
            try { Directory.CreateDirectory(PastaDados); File.WriteAllText(Path.Combine(PastaDados, "hub.txt"), System.Reflection.Assembly.GetExecutingAssembly().Location, new System.Text.UTF8Encoding(false)); }
            catch (Exception ex) { Anotar("Lembrar o Hub: " + ex.Message); }
        }

        public static void Anotar(string texto)
        {
            try
            {
                Directory.CreateDirectory(PastaDados);
                var f = Path.Combine(PastaDados, "hub.log");
                if (File.Exists(f) && new FileInfo(f).Length > 512 * 1024) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + texto + Environment.NewLine);
            }
            catch { }
        }
    }
}
