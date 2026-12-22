// ======================================================================================================
//  ARQUIVO: Portatil.cs
//  O jeito portátil do GameModeOn: uma pasta com GameModeOn.exe e "data" (é a pasta "data" ao lado do .exe que faz o app guardar tudo ali, Core/Paths.cs de lá).
//  Na primeira abertura o próprio app copia o config.json de %APPDATA%\GameModeOn, então modos e perfis vão junto.
//  Também: lembrar o jeito escolhido (jeito.json), atalho na área de trabalho e a janela de escolher pasta.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace GameModeHub
{
    static class Portatil
    {
        const string Exe = "GameModeOn.exe";

        // ---------- o jeito escolhido da última vez ----------
        static string Arquivo => Path.Combine(Ambiente.PastaDados, "jeito.json");
        public static string PastaPadrao => Path.Combine(Ambiente.Documentos, "GameModeOn");

        public static (bool portatil, string pasta) Lembrado()
        {
            try
            {
                if (File.Exists(Arquivo) && new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Arquivo)) is Dictionary<string, object> d
                    && d.TryGetValue("pasta", out var p) && p is string pasta && Path.IsPathRooted(pasta))
                    return (d.TryGetValue("portatil", out var b) && b is true, pasta);
            }
            catch (Exception ex) { Ambiente.Anotar("Ler o jeito: " + ex.Message); }
            return (false, PastaPadrao);
        }

        public static void Lembrar(bool portatil, string pasta)
        {
            try
            {
                Directory.CreateDirectory(Ambiente.PastaDados);
                File.WriteAllText(Arquivo, new JavaScriptSerializer().Serialize(new Dictionary<string, object> { ["portatil"] = portatil, ["pasta"] = pasta }), new UTF8Encoding(false));
            }
            catch (Exception ex) { Ambiente.Anotar("Guardar o jeito: " + ex.Message); }
        }

        // ---------- a pasta ----------
        /// <summary>A pasta que a pessoa escolheu vira "...\GameModeOn", para nada se misturar com os arquivos dela.</summary>
        public static string PastaFinal(string escolhida)
        {
            var p = Path.GetFullPath(escolhida);
            return Path.GetFileName(p.TrimEnd('\\')).Equals("GameModeOn", StringComparison.OrdinalIgnoreCase) ? p : Path.Combine(p, "GameModeOn");
        }

        static bool TemInstalador(string pasta) => File.Exists(Path.Combine(pasta, "unins000.exe"));

        public static Instalado Achar(string pasta)
        {
            try
            {
                var exe = Path.Combine(pasta, Exe);
                if (!File.Exists(exe) || TemInstalador(pasta) || !Directory.Exists(Path.Combine(pasta, "data"))) return null;
                return new Instalado { Exe = exe, Versao = Instalador.VersaoDe(exe), Portatil = true, Dados = Path.Combine(pasta, "data") };
            }
            catch (Exception ex) { Ambiente.Anotar("Procurar o portátil: " + ex.Message); return null; }
        }

        /// <summary>Põe o .exe já conferido na pasta. Se havia um, ele fica guardado em backup-atualizacao, como faz o botão Atualizar do app.</summary>
        public static void Montar(string baixado, string pasta)
        {
            if (TemInstalador(pasta)) throw new Aviso("Nesta pasta está o GameModeOn instalado. Escolha outra para o portátil.");
            var final = Path.Combine(pasta, Exe); var novo = final + ".novo";
            try
            {
                Directory.CreateDirectory(Path.Combine(pasta, "data"));
                File.Copy(baixado, novo, true);
                if (File.Exists(final))
                {
                    var bk = Path.Combine(pasta, "backup-atualizacao"); Directory.CreateDirectory(bk);
                    File.Copy(final, Path.Combine(bk, $"GameModeOn-{Instalador.VersaoDe(final)}.exe"), true);
                    File.Delete(final);
                }
                File.Move(novo, final);
            }
            catch (UnauthorizedAccessException ex) { throw new Aviso("O Windows não deixou gravar nesta pasta. Volte e escolha outra, como Documentos.", ex); }
            finally { try { File.Delete(novo); } catch { } }
        }

        // ---------- atalho e nome antigo ----------
        public static void CriarAtalho(string exe)
        {
            object shell = null, lnk = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic s = shell; dynamic l = s.CreateShortcut(Path.Combine(Ambiente.Mesa, "GameModeOn.lnk")); lnk = l;
                l.TargetPath = exe; l.WorkingDirectory = Path.GetDirectoryName(exe); l.Description = "GameModeOn (portátil)"; l.Save();
            }
            catch (Exception ex) { Ambiente.Anotar("Atalho: " + ex.Message); }
            finally { if (lnk != null) Marshal.ReleaseComObject(lnk); if (shell != null) Marshal.ReleaseComObject(shell); }
        }

        /// <summary>
        /// Quem ainda tem o GameModeOn de quando ele se chamava GameModeHub: ele não abre mais com o Windows, senão o novo não consegue abrir (os dois não rodam juntos).
        /// O instalador já faz isso sozinho; no portátil não há instalador. Só mexe se o valor aponta para um GameModeHub.exe com versão 3.x, que é o app antigo.
        /// </summary>
        public static bool TirarInicioAntigo()
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(Ambiente.ChaveRun, true);
                var v = k?.GetValue("GameModeHub") as string ?? "";
                int i = v.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); if (i < 0) return false;
                var exe = v.Substring(0, i + 4).Trim('"', ' ');
                if (!Path.GetFileName(exe).Equals("GameModeHub.exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(exe) || Instalador.VersaoDe(exe).Major != 3) return false;
                k.DeleteValue("GameModeHub", false);
                Ambiente.Anotar("O app antigo não abre mais com o Windows. Era: " + v);
                return true;
            }
            catch (Exception ex) { Ambiente.Anotar("Início antigo: " + ex.Message); return false; }
        }

        // ---------- escolher a pasta (janela normal do Windows) ----------
        [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")] class JanelaAbrir { }
        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr c, ref Guid b, ref Guid r, out IntPtr p); void GetParent(out IShellItem p);
            void GetDisplayName(uint tipo, [MarshalAs(UnmanagedType.LPWStr)] out string nome);
        }
        [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr dono);
            void SetFileTypes(uint n, IntPtr t); void SetFileTypeIndex(uint i); void GetFileTypeIndex(out uint i);
            void Advise(IntPtr e, out uint c); void Unadvise(uint c);
            void SetOptions(uint o); void GetOptions(out uint o);
            void SetDefaultFolder(IShellItem i); void SetFolder(IShellItem i); void GetFolder(out IShellItem i); void GetCurrentSelection(out IShellItem i);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string n); void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string n);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string t); void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string t); void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string t);
            void GetResult(out IShellItem i);
        }

        /// <summary>null = a pessoa cancelou.</summary>
        public static string EscolherPasta(IntPtr dono)
        {
            var j = (IFileDialog)new JanelaAbrir();
            try
            {
                j.GetOptions(out uint o); j.SetOptions(o | 0x20 | 0x40);   // só pastas, e só as que existem no disco
                j.SetTitle("Onde guardar o GameModeOn portátil"); j.SetOkButtonLabel("Usar esta pasta");
                if (j.Show(dono) != 0) return null;
                j.GetResult(out var item); item.GetDisplayName(0x80058000, out var caminho);
                return PastaFinal(caminho);
            }
            finally { Marshal.ReleaseComObject(j); }
        }
    }
}
