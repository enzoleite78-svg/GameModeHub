// ======================================================================================================
//  ARQUIVO: Instalador.cs
//  Tudo que não é tela: ver o que está instalado, achar a última versão no GitHub, baixar, conferir o SHA-256 e instalar em silêncio.
//  Só baixa do repositório oficial e só instala se a soma conferir. Nunca fecha programa nenhum à força.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace GameModeHub
{
    sealed class Arquivo { public string Nome, Url, Sha; public long Tamanho; }
    sealed class Lancamento { public Version Versao; public Arquivo Instalador, Portatil; }
    /// <summary>Um GameModeOn que já está no PC. Dados = pasta das configurações dele.</summary>
    sealed class Instalado { public string Exe, Dados; public Version Versao; public bool Portatil; }

    /// <summary>Erro com texto pronto para mostrar.</summary>
    sealed class Aviso : Exception { public Aviso(string m, Exception e = null) : base(m, e) { } }

    static class Instalador
    {
        const string Setup = "GameModeOn-Setup.exe", Avulso = "GameModeOn.exe";
        /// <summary>A primeira versão que lê as escolhas do Hub.</summary>
        public static readonly Version PrimeiraComEscolhas = new(3, 4, 47);

        static readonly HttpClient Http = Criar();
        static HttpClient Criar()
        {
            var h = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            h.DefaultRequestHeaders.UserAgent.ParseAdd("GameModeHub/" + VersaoHub);
            return h;
        }

        public static string VersaoHub { get { var v = typeof(Instalador).Assembly.GetName().Version; return v.Build > 0 ? v.ToString(3) : v.ToString(2); } }

        // ---------- o que já está no PC ----------
        const string Desinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        public static Version VersaoDe(string exe) { var v = FileVersionInfo.GetVersionInfo(exe); return new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart); }

        /// <summary>O que o cartão mostra: o jeito usado por último; se ele não está mais lá, o outro.</summary>
        public static Instalado GameModeOn()
        {
            var (portatil, pasta) = GameModeHub.Portatil.Lembrado();
            return portatil ? GameModeHub.Portatil.Achar(pasta) ?? NoPc() : NoPc() ?? GameModeHub.Portatil.Achar(pasta);
        }

        /// <summary>O instalado pelo instalador.</summary>
        public static Instalado NoPc()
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
                    return new Instalado { Exe = exe, Versao = VersaoDe(exe), Dados = Ambiente.DadosOn };   // o app se atualiza sozinho: o .exe sabe mais que o registro
                }
            }
            catch (Exception ex) { Ambiente.Anotar("Procurar o GameModeOn: " + ex.Message); }
            return null;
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
            return Aberto("GameModeLauncher");
        }

        static bool Aberto(string nome) { var p = Process.GetProcessesByName(nome); foreach (var x in p) x.Dispose(); return p.Length > 0; }

        public static bool GameModeOnAberto() => Ambiente.MutexOn.Any(n =>
        {
            try { if (!Mutex.TryOpenExisting(n, out var m)) return false; m.Dispose(); return true; }
            catch (UnauthorizedAccessException) { return true; }   // aberto como administrador
        });

        // ---------- última versão ----------
        static async Task<Dictionary<string, object>> Ultima(string repo, CancellationToken ct)
        {
            using var fim = CancellationTokenSource.CreateLinkedTokenSource(ct); fim.CancelAfter(20000);
            using var r = await Http.GetAsync($"{Ambiente.Api}/repos/{repo}/releases/latest", fim.Token);
            r.EnsureSuccessStatusCode();
            return (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.DeserializeObject(await r.Content.ReadAsStringAsync());
        }

        public static async Task<Lancamento> UltimaDoOn(CancellationToken ct = default)
        {
            var d = await Ultima(Ambiente.RepoOn, ct);
            // a tag é v4.N.0 e a versão que a pessoa vê é 3.4.N
            var m = Regex.Match(d["tag_name"] as string ?? "", @"^v4\.(\d+)\.\d+$");
            if (!m.Success) throw new Aviso("Não entendi a versão publicada do GameModeOn.");
            var arq = ((object[])d["assets"]).Cast<Dictionary<string, object>>().ToList();
            return new Lancamento { Versao = new Version(3, 4, int.Parse(m.Groups[1].Value)), Instalador = Ler(arq, Setup), Portatil = Ler(arq, Avulso) };
        }

        static Arquivo Ler(List<Dictionary<string, object>> arq, string nome)
        {
            var s = arq.FirstOrDefault(a => a["name"] as string == nome) ?? throw new Aviso($"O arquivo {nome} não está na página de downloads.");
            var l = new Arquivo { Nome = nome, Url = s["browser_download_url"] as string, Tamanho = Convert.ToInt64(s["size"]) };
            if (l.Url == null || !l.Url.StartsWith($"{Ambiente.Baixar}/{Ambiente.RepoOn}/releases/download/", StringComparison.OrdinalIgnoreCase)) throw new Aviso("O endereço do download não é o oficial. Nada foi baixado.");
            var dig = Regex.Match(s.TryGetValue("digest", out var g) ? g as string ?? "" : "", "^sha256:([0-9a-fA-F]{64})$");
            if (!dig.Success) throw new Aviso("Não achei a soma de verificação do GameModeOn. Tente mais tarde.");
            l.Sha = dig.Groups[1].Value;
            return l;
        }

        /// <summary>Versão nova do próprio Hub (null = não há, ou ainda não está no GitHub).</summary>
        public static async Task<Version> HubNovo()
        {
            try
            {
                var d = await Ultima(Ambiente.RepoHub, default);
                var m = Regex.Match(d["tag_name"] as string ?? "", @"^v(\d+\.\d+(\.\d+)?)$");
                if (!m.Success) return null;
                var v = Version.Parse(m.Groups[1].Value); var a = typeof(Instalador).Assembly.GetName().Version;
                return new Version(v.Major, v.Minor, Math.Max(0, v.Build)) > new Version(a.Major, a.Minor, a.Build) ? v : null;
            }
            catch { return null; }
        }

        // ---------- baixar e instalar ----------
        public static async Task<string> Baixar(Arquivo l, IProgress<long> progresso, CancellationToken ct)
        {
            var pasta = Path.Combine(Path.GetTempPath(), "GameModeHub-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(pasta);
            var arq = Path.Combine(pasta, l.Nome);
            try
            {
                using var sha = SHA256.Create();
                using (var r = await Http.GetAsync(l.Url, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    r.EnsureSuccessStatusCode();
                    using var de = await r.Content.ReadAsStreamAsync();
                    using var para = new FileStream(arq, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
                    var buf = new byte[81920]; long total = 0;
                    while (true)
                    {
                        // 30 s sem chegar nada = a internet caiu
                        var ler = de.ReadAsync(buf, 0, buf.Length, ct);
                        if (await Task.WhenAny(ler, Task.Delay(30000, ct)) != ler) { ct.ThrowIfCancellationRequested(); throw new Aviso("A internet parou no meio do download. Tente de novo."); }
                        int n = await ler;
                        if (n == 0) break;
                        sha.TransformBlock(buf, 0, n, null, 0);
                        await para.WriteAsync(buf, 0, n, ct);
                        total += n;
                        if (total > l.Tamanho) break;
                        progresso.Report(total);
                    }
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                if (!BitConverter.ToString(sha.Hash).Replace("-", "").Equals(l.Sha, StringComparison.OrdinalIgnoreCase)) throw new Aviso("O arquivo baixado veio com defeito e foi apagado. Tente de novo.");
                return arq;
            }
            catch { Limpar(arq); throw; }
        }

        public static void Limpar(string setup) { try { Directory.Delete(Path.GetDirectoryName(setup), true); } catch { } }

        public static async Task Instalar(string setup, bool atalho)
        {
            var tarefas = atalho ? "desktopicon" : "";
            Process p;
            try { p = Process.Start(new ProcessStartInfo(setup, $"/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=\"{tarefas}\"") { UseShellExecute = false }); }
            catch (System.ComponentModel.Win32Exception ex) { throw new Aviso("O Windows não deixou o instalador abrir. Isso pode acontecer com programas novos: espere alguns minutos e tente de novo.\n\nDetalhe: " + ex.Message, ex); }
            using (p)
            {
                await Task.Run(() => p.WaitForExit());
                if (p.ExitCode != 0) throw new Aviso($"O instalador parou antes de terminar (código {p.ExitCode}). Confira se o GameModeOn está fechado e tente de novo.");
            }
        }

        public static void Abrir(string alvo) => Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true, WorkingDirectory = File.Exists(alvo) ? Path.GetDirectoryName(alvo) : "" })?.Dispose();
    }
}
