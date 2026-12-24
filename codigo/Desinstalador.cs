// ======================================================================================================
//  ARQUIVO: Desinstalador.cs
//  O botão Desinstalar dos cartões. Instalado: roda em silêncio o desinstalador do próprio programa. Portátil e GameModeSync (sem instalador): apaga só os arquivos do programa.
//  Nunca apaga configurações, contas nem saves, e nunca fecha programa à força (a tela pede para fechar antes).
//  Depois tira o "abrir com o Windows" e os atalhos, só se apontarem para o .exe que saiu.
// ======================================================================================================
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace GameModeHub
{
    static class Desinstalador
    {
        public static void Remover(Programa p, Instalado tem)
        {
            var pasta = Path.GetDirectoryName(tem.Exe);
            if (tem.Portatil || p.Remocao == null) ApagarArquivos(tem.Exe);
            else Rodar(p, tem.Exe, Path.Combine(pasta, p.Remocao.Value.arquivo), p.Remocao.Value.parametros);
            // cópias da versão anterior, guardadas ao atualizar
            if (p == Programas.On) { var bk = Path.Combine(pasta, "backup-atualizacao"); if (Directory.Exists(bk)) foreach (var f in Directory.GetFiles(bk, "GameModeOn-*.exe")) Tentar(() => File.Delete(f)); SeVazia(bk); }
            SeVazia(pasta);
            TirarInicio(tem.Exe);
            foreach (var onde in new[] { Ambiente.Mesa, Ambiente.Menu }) TirarAtalho(Path.Combine(onde, p.Nome + ".lnk"), tem.Exe);
            Ambiente.Anotar($"{p.Nome} {tem.Versao} desinstalado de {pasta}");
        }

        /// <summary>Os desinstaladores continuam numa cópia temporária depois que o primeiro processo fecha: por isso a conferência é pelos arquivos.</summary>
        static void Rodar(Programa p, string exe, string desinstalador, string parametros)
        {
            if (!File.Exists(desinstalador)) throw new Aviso($"Não achei o desinstalador do {p.Nome}. Instale de novo por aqui e depois desinstale.");
            try { using var x = Process.Start(new ProcessStartInfo(desinstalador, parametros) { UseShellExecute = false }); x.WaitForExit(60000); }
            catch (System.ComponentModel.Win32Exception ex) { throw new Aviso("O Windows não deixou o desinstalador abrir. Espere alguns minutos e tente de novo.\n\nDetalhe: " + ex.Message, ex); }
            var relogio = Stopwatch.StartNew();
            while (File.Exists(exe) || File.Exists(desinstalador))
            {
                if (relogio.Elapsed.TotalSeconds > 60) throw new Aviso($"O desinstalador não terminou. Confira se o {p.Nome} está fechado e tente de novo.");
                Thread.Sleep(250);
            }
        }

        static void ApagarArquivos(string exe)
        {
            try { File.Delete(exe); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { throw new Aviso("O Windows não deixou apagar o programa. Confira se ele está fechado e tente de novo.", ex); }
            Tentar(() => File.Delete(exe + ".anterior"));
        }

        /// <summary>Só apaga pasta sem nada dentro.</summary>
        static void SeVazia(string pasta) => Tentar(() => { if (Directory.Exists(pasta) && !Directory.EnumerateFileSystemEntries(pasta).Any()) Directory.Delete(pasta); });

        static void TirarInicio(string exe) => Tentar(() =>
        {
            using var k = Registry.CurrentUser.OpenSubKey(Ambiente.ChaveRun, true);
            foreach (var n in k?.GetValueNames() ?? new string[0])
            {
                var v = (k.GetValue(n) as string ?? "").Trim();
                if (v.StartsWith("\"" + exe + "\"", StringComparison.OrdinalIgnoreCase) || v.Equals(exe, StringComparison.OrdinalIgnoreCase) || v.StartsWith(exe + " ", StringComparison.OrdinalIgnoreCase)) k.DeleteValue(n, false);
            }
        });

        static void TirarAtalho(string lnk, string exe)
        {
            if (!File.Exists(lnk)) return;
            object shell = null, atalho = null; bool dele = false;
            Tentar(() =>
            {
                shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic s = shell; dynamic l = s.CreateShortcut(lnk); atalho = l;
                dele = string.Equals((string)l.TargetPath, exe, StringComparison.OrdinalIgnoreCase);
            });
            if (atalho != null) Marshal.ReleaseComObject(atalho); if (shell != null) Marshal.ReleaseComObject(shell);
            if (dele) Tentar(() => File.Delete(lnk));
        }

        static void Tentar(Action a) { try { a(); } catch (Exception ex) { Ambiente.Anotar("Desinstalar: " + ex.Message); } }
    }
}
