// ======================================================================================================
//  ARQUIVO: Avulso.cs
//  O GameModeSync de Windows é um .exe só, sem instalador. O Hub guarda em %LOCALAPPDATA%\Programs\GameModeSync, com atalhos no Menu Iniciar e, se quiser, na área de trabalho.
//  Quem já usa em outra pasta (Downloads, por exemplo) continua nela: o Hub troca o .exe no lugar e guarda o velho em ".anterior", como faz o botão Atualizar do app.
//  "Abrir com o Windows" é o mesmo valor que o app grava (App/InicioWindows.cs de lá). Nunca abre estado.json, contas nem saves.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace GameModeHub
{
    static class Avulso
    {
        const string Nome = "GameModeSync";
        static string Padrao => Path.Combine(Ambiente.Programas, Nome, Nome + ".exe");
        /// <summary>Onde ele estava da última vez, para achar mesmo fechado e sem abrir com o Windows.</summary>
        static string Nota => Path.Combine(Ambiente.PastaDados, "sync.txt");

        // ---------- achar ----------
        public static Instalado NoPc()
        {
            foreach (var exe in new[] { Aberto(), DoInicio(), Ler(Nota), Padrao })
                try
                {
                    if (string.IsNullOrEmpty(exe) || !Path.IsPathRooted(exe) || !File.Exists(exe) || FileVersionInfo.GetVersionInfo(exe).ProductName != Nome) continue;
                    if (exe != Padrao && Ler(Nota) != exe) { Directory.CreateDirectory(Ambiente.PastaDados); File.WriteAllText(Nota, exe, new UTF8Encoding(false)); }
                    return new Instalado { Exe = exe, Versao = Instalador.VersaoDe(exe) };
                }
                catch (Exception ex) { Ambiente.Anotar("Procurar o GameModeSync: " + ex.Message); }
            return null;
        }

        static string Ler(string arq) { try { return File.Exists(arq) ? File.ReadAllText(arq).Trim() : null; } catch { return null; } }

        /// <summary>O caminho do que está aberto (null = fechado). "?" = aberto, mas o Windows não deixa ver onde.</summary>
        static string Aberto()
        {
            string achei = null;
            foreach (var p in Process.GetProcesses())
                using (p)
                    try { if (p.ProcessName.StartsWith(Ambiente.ProcessoSync, StringComparison.OrdinalIgnoreCase)) achei = p.MainModule.FileName; }
                    catch (InvalidOperationException) { }   // fechou agora
                    catch { achei ??= "?"; }
            return achei;
        }
        public static bool EstaAberto() => Aberto() != null;

        static string Comando(string exe) => "\"" + exe + "\" --minimizado";
        static string DoInicio()
        {
            using var k = Registry.CurrentUser.OpenSubKey(Ambiente.ChaveRun);
            var v = k?.GetValue(Nome) as string ?? "";
            int fim = v.StartsWith("\"") ? v.IndexOf('"', 1) : -1;
            return fim > 1 ? v.Substring(1, fim - 1) : null;
        }

        // ---------- as escolhas ----------
        public static bool Ler(List<Escolha> lista)
        {
            var tem = NoPc();
            foreach (var e in lista) e.Ligada = e.Padrao;
            if (tem != null) lista.First(e => e.Id == "swindows").Ligada = string.Equals(DoInicio(), tem.Exe, StringComparison.OrdinalIgnoreCase);
            return tem != null;
        }

        public static void Gravar(List<Escolha> lista)
        {
            var tem = NoPc() ?? throw new Aviso("Não achei o GameModeSync no PC.");
            using var k = Registry.CurrentUser.CreateSubKey(Ambiente.ChaveRun, true);
            if (lista.First(e => e.Id == "swindows").Ligada) k.SetValue(Nome, Comando(tem.Exe), RegistryValueKind.String);
            else if (string.Equals(DoInicio(), tem.Exe, StringComparison.OrdinalIgnoreCase)) k.DeleteValue(Nome, false);
        }

        // ---------- instalar e atualizar ----------
        public static void Colocar(string baixado, bool atalho)
        {
            var tem = NoPc(); var final = tem?.Exe ?? Padrao; string novo = final + ".novo", anterior = final + ".anterior";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(final));
                File.Copy(baixado, novo, true);
                if (File.Exists(final))
                {
                    File.Delete(anterior); File.Move(final, anterior);
                    try { File.Move(novo, final); } catch { File.Move(anterior, final); throw; }
                }
                else File.Move(novo, final);
            }
            catch (UnauthorizedAccessException ex) { throw new Aviso("O Windows não deixou gravar em " + Path.GetDirectoryName(final) + ".", ex); }
            finally { try { File.Delete(novo); } catch { } }
            if (tem != null) return;
            Atalho(Ambiente.Menu, final); if (atalho) Atalho(Ambiente.Mesa, final);
        }

        static void Atalho(string pasta, string exe)
        {
            object shell = null, lnk = null;
            try
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic s = shell; dynamic l = s.CreateShortcut(Path.Combine(pasta, Nome + ".lnk")); lnk = l;
                l.TargetPath = exe; l.WorkingDirectory = Path.GetDirectoryName(exe); l.Description = "Saves sincronizados entre os aparelhos"; l.Save();
            }
            catch (Exception ex) { Ambiente.Anotar("Atalho: " + ex.Message); }
            finally { if (lnk != null) Marshal.ReleaseComObject(lnk); if (shell != null) Marshal.ReleaseComObject(shell); }
        }
    }
}
