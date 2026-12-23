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
        /// <summary>RepoOn e RepoLauncher = depósitos com os .exe (a página de cada programa mostra só o Hub).</summary>
        public const string RepoOn = "enzoleite78-svg/GameModeOn-Arquivos", RepoLauncher = "enzoleite78-svg/GameModeLauncher-Arquivos", RepoHub = "enzoleite78-svg/GameModeHub";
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
        public static readonly string ChaveRun = Var("GMHUB_RUN", @"Software\Microsoft\Windows\CurrentVersion\Run");
        /// <summary>Mutex do GameModeOn: o novo e o de quando ele se chamava GameModeHub.</summary>
        public static readonly string[] MutexOn = { "GameModeOn.Unica" + Sufixo, "GameModeHub.Unica" + Sufixo };

        public static string PastaDados => Path.Combine(LocalData, "GameModeHubCentral");
        public static string DadosOn => Path.Combine(AppData, "GameModeOn");
        public static string DadosOnAntigo => Path.Combine(AppData, "GameModeHub");

        public static string DadosLauncher => Path.Combine(AppData, "GameModeLauncher");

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
