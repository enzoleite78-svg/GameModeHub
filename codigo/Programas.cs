// ======================================================================================================
//  ARQUIVO: Programas.cs
//  O que muda de um programa para outro: depósito, versão, arquivos, onde fica, se está aberto e como instala.
//  Para ligar o cartão de outro programa: uma descrição aqui, uma lista em Escolhas.cs e o cartão no MainWindow.xaml.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace GameModeHub
{
    sealed class Programa
    {
        public string Nome, Repo;
        /// <summary>Tag do GitHub em versão (null = não entendi).</summary>
        public Func<string, Version> DaTag;
        /// <summary>Nome exato do arquivo na release. Portatil null = só instalado.</summary>
        public Func<Version, string> Setup, Portatil;
        /// <summary>A primeira versão que lê as escolhas do Hub, também de quem já usa.</summary>
        public Version PrimeiraComEscolhas;
        /// <summary>O instalado pelo instalador e o que o cartão mostra.</summary>
        public Func<Instalado> NoPc, NoCartao;
        public Func<bool> Aberto;
        /// <summary>Parâmetros do instalador silencioso (atalho na mesa, já estava instalado).</summary>
        public Func<bool, bool, string> Parametros;
        /// <summary>Programa sem instalador: põe o .exe baixado no lugar (arquivo, atalho na mesa). null = roda o instalador.</summary>
        public Action<string, bool> Colocar;
        /// <summary>O desinstalador (na pasta do programa) e os parâmetros para rodar em silêncio, sem apagar as configurações. null = sem instalador: o Hub apaga o .exe.</summary>
        public (string arquivo, string parametros)? Remocao;
        /// <summary>O que a tela diz antes de desinstalar.</summary>
        public string AoDesinstalar;
        public string ComoFechar, OndeMudar, SubNovo, SubJaUsa;
        public Func<List<Escolha>> Lista;

        // ---------- o que se sabe agora ----------
        public Lancamento Ultima; public Instalado Tem;
        public bool Velho => Tem != null && Ultima != null && Tem.Versao < Ultima.Versao;
        public bool PrecisaBaixar => Tem == null || Velho;
    }

    static class Programas
    {
        public static readonly Programa On = new()
        {
            Nome = "GameModeOn", Repo = Ambiente.RepoOn,
            // a tag é v4.N.0 e a versão que a pessoa vê é 3.4.N
            DaTag = t => Regex.Match(t, @"^v4\.(\d+)\.\d+$") is { Success: true } m ? new Version(3, 4, int.Parse(m.Groups[1].Value)) : null,
            Setup = v => "GameModeOn-Setup.exe", Portatil = v => "GameModeOn.exe",
            PrimeiraComEscolhas = new(3, 4, 47),
            NoPc = OnNoPc, NoCartao = OnNoCartao, Aberto = OnAberto,
            Parametros = (atalho, tinha) => $"/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=\"{(atalho ? "desktopicon" : "")}\"",
            ComoFechar = "Perto do relógio, clique com o botão direito no ícone dele e escolha Sair.",
            OndeMudar = "abra Geral → Opções de instalação",
            SubNovo = "Deixe ligado só o que você vai usar. Dá para mudar depois no app, em Geral → Opções de instalação.",
            Remocao = ("unins000.exe", "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART"),
            AoDesinstalar = "Sai só o programa. Seus modos, perfis e configurações continuam guardados: se instalar de novo, tudo volta como estava.",
            SubJaUsa = "As chaves estão como no seu GameModeOn de hoje. Seus modos e perfis não mudam.",
            Lista = Escolhas.Lista,
        };

        public static readonly Programa Launcher = new()
        {
            Nome = "GameModeLauncher", Repo = Ambiente.RepoLauncher,
            DaTag = t => Regex.Match(t, @"^v(\d+\.\d+\.\d+)$") is { Success: true } m ? Version.Parse(m.Groups[1].Value) : null,
            Setup = v => $"GameModeLauncher-{v}-Instalador.exe",
            PrimeiraComEscolhas = new(1, 8, 0),
            NoPc = LauncherNoPc, NoCartao = LauncherNoPc, Aberto = LauncherAberto,
            // NSIS do electron-builder. --updated mantém os atalhos como a pessoa deixou.
            Parametros = (atalho, tinha) => "/S" + (tinha ? " --updated" : atalho ? "" : " --no-desktop-shortcut"),
            ComoFechar = "No launcher, abra Configurações → Sistema e escolha Sair do launcher, ou aperte Alt+F4.",
            OndeMudar = "abra as Configurações dele ou volte aqui",
            SubNovo = "Marque o que quer pronto quando ele abrir. Tudo pode ser mudado depois, nas Configurações dele.",
            // NSIS do electron-builder: só apagaria os dados com --delete-app-data.
            Remocao = ("Uninstall GameModeLauncher.exe", "/currentuser /S"),
            AoDesinstalar = "Sai só o programa. Seus jogos, emuladores, saves e configurações continuam no PC: se instalar de novo, tudo volta como estava.",
            SubJaUsa = "As chaves estão como no seu GameModeLauncher de hoje. Só muda o que você mexer aqui.",
            Lista = Escolhas.ListaLauncher,
        };

        public static readonly Programa Sync = new()
        {
            Nome = "GameModeSync", Repo = Ambiente.RepoSync,
            // ainda é beta: a tag é v0.16.0-beta
            DaTag = t => Regex.Match(t, @"^v(\d+\.\d+\.\d+)(-beta)?$") is { Success: true } m ? Version.Parse(m.Groups[1].Value) : null,
            Setup = v => "GameModeSync.exe",
            PrimeiraComEscolhas = new(0, 0, 0),   // quem aplica as escolhas é o próprio Hub
            NoPc = Avulso.NoPc, NoCartao = Avulso.NoPc, Aberto = Avulso.EstaAberto, Colocar = Avulso.Colocar,
            ComoFechar = "Perto do relógio, clique com o botão direito no ícone dele e escolha Sair.",
            OndeMudar = "volte aqui ou abra o app",
            SubNovo = "Depois de instalar, abra e entre na sua conta do Google. Os outros aparelhos usam a mesma conta.",
            AoDesinstalar = "Sai só o programa. Seus saves e a sua conta continuam guardados, mas este PC para de sincronizar até você instalar de novo.",
            SubJaUsa = "As chaves estão como no seu PC de hoje. Suas contas e saves não mudam.",
            Lista = Escolhas.ListaSync,
        };

        public static readonly Programa[] Todos = { On, Launcher, Sync };

        const string Desinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        // ---------- GameModeOn ----------
        /// <summary>O jeito usado por último; se ele não está mais lá, o outro.</summary>
        static Instalado OnNoCartao()
        {
            var (portatil, pasta) = GameModeHub.Portatil.Lembrado();
            return portatil ? GameModeHub.Portatil.Achar(pasta) ?? OnNoPc() : OnNoPc() ?? GameModeHub.Portatil.Achar(pasta);
        }

        static Instalado OnNoPc()
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(Desinstalar + "\\" + Ambiente.IdOn);
                var pasta = k?.GetValue("InstallLocation") as string;
                if (string.IsNullOrEmpty(pasta)) return null;
                foreach (var nome in new[] { "GameModeOn.exe", "GameModeHub.exe" })
                {
                    var exe = Path.Combine(pasta, nome);
                    if (!File.Exists(exe)) continue;
                    return new Instalado { Exe = exe, Versao = Instalador.VersaoDe(exe), Dados = Ambiente.DadosOn };   // o app se atualiza sozinho: o .exe sabe mais que o registro
                }
            }
            catch (Exception ex) { Ambiente.Anotar("Procurar o GameModeOn: " + ex.Message); }
            return null;
        }

        static bool OnAberto() => Ambiente.MutexOn.Any(n =>
        {
            try { if (!Mutex.TryOpenExisting(n, out var m)) return false; m.Dispose(); return true; }
            catch (UnauthorizedAccessException) { return true; }   // aberto como administrador
        });

        // ---------- GameModeLauncher ----------
        static Instalado LauncherNoPc()
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(@"Software\" + Ambiente.IdLauncher);
                var pasta = k?.GetValue("InstallLocation") as string;
                if (string.IsNullOrEmpty(pasta)) return null;
                var exe = Path.Combine(pasta, "GameModeLauncher.exe");
                return File.Exists(exe) ? new Instalado { Exe = exe, Versao = Instalador.VersaoDe(exe), Dados = Ambiente.DadosLauncher } : null;
            }
            catch (Exception ex) { Ambiente.Anotar("Procurar o GameModeLauncher: " + ex.Message); return null; }
        }

        /// <summary>O instalador dele fecha à força o que estiver aberto na pasta: por isso o Hub confere antes. Não conseguir ver o caminho conta como aberto.</summary>
        static bool LauncherAberto()
        {
            var tem = LauncherNoPc(); if (tem == null) return false;
            bool aberto = false;
            foreach (var p in Process.GetProcessesByName("GameModeLauncher"))
                using (p)
                    try { aberto |= string.Equals(p.MainModule.FileName, tem.Exe, StringComparison.OrdinalIgnoreCase); }
                    catch (InvalidOperationException) { }   // fechou agora
                    catch { aberto = true; }
            return aberto;
        }

        public static bool TemLauncher()
        {
            foreach (var raiz in new[] { Registry.CurrentUser, Registry.LocalMachine })
                try
                {
                    using var k = raiz.OpenSubKey(Desinstalar);
                    foreach (var n in k?.GetSubKeyNames() ?? new string[0])
                    {
                        using var s = k.OpenSubKey(n);
                        if ((s?.GetValue("DisplayName") as string ?? "").StartsWith("GameModeLauncher", StringComparison.OrdinalIgnoreCase)) return true;
                    }
                }
                catch { }
            var ps = Process.GetProcessesByName("GameModeLauncher"); foreach (var p in ps) p.Dispose();
            return ps.Length > 0;
        }
    }
}
