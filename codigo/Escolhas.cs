// ======================================================================================================
//  ARQUIVO: Escolhas.cs
//  A lista de chaves da tela "Monte o seu GameModeOn" e o arquivo hub-setup.json, que o GameModeOn (3.4.47 ou mais novo) lê uma vez ao abrir (Services/HubSetupService.cs de lá).
//  Chave nova = uma linha em Lista + o mesmo campo no HubSetupService. Launcher = texto que explica por que ela desliga para quem usa o GameModeLauncher (null = não conflita).
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace GameModeHub
{
    sealed class Escolha
    {
        public string Id, Grupo, Nome, Detalhe, Launcher;
        /// <summary>Parte do arquivo e campo ("features", "hdr"). null = é só do Hub.</summary>
        public string Parte, Campo;
        public bool Padrao, EmBreve;
        public bool Ligada;
        /// <summary>Como estava antes de "tenho o GameModeLauncher" desligar.</summary>
        public bool? Antes;
    }

    static class Escolhas
    {
        public const string Telas = "TELAS", Controle = "CONTROLE", Extras = "EXTRAS", Geral = "GERAL";

        public static List<Escolha> Lista() => new()
        {
            new() { Id = "hdr", Grupo = Telas, Nome = "HDR automático nos jogos", Detalhe = "Liga o HDR quando um jogo abre e desliga quando ele fecha. Ligue se a sua tela tem HDR.", Parte = "features", Campo = "hdr" },
            new() { Id = "wiiu", Grupo = Telas, Nome = "Duas telas do Wii U", Detalhe = "Jogos do Cemu com a tela do GamePad em outro monitor ou no Switch.", Parte = "secondScreen", Campo = "wiiu" },
            new() { Id = "3ds", Grupo = Telas, Nome = "Duas telas do 3DS", Detalhe = "Jogos do Azahar com a tela de baixo em outro monitor ou no Switch.", Parte = "secondScreen", Campo = "n3ds" },
            new() { Id = "ds", Grupo = Telas, Nome = "Duas telas do DS", Detalhe = "O GameModeOn ainda não sabe fazer isso com o Nintendo DS.", EmBreve = true },

            new() { Id = "atalhos", Grupo = Controle, Nome = "Atalhos no controle", Detalhe = "Segurar botões juntos troca de modo, de áudio e de volume.", Padrao = true, Parte = "features", Campo = "controllerShortcuts" },
            new() { Id = "tv", Grupo = Controle, Nome = "Modo TV", Detalhe = "Tela cheia para usar no sofá, aberta pelo botão central do controle.", Padrao = true, Parte = "features", Campo = "tvMode",
                Launcher = "O GameModeLauncher já é a sua tela cheia de jogos." },
            new() { Id = "mouse", Grupo = Controle, Nome = "Controle como mouse", Detalhe = "Fora dos jogos, o analógico move o cursor.", Padrao = true, Parte = "features", Campo = "controllerMouse",
                Launcher = "O GameModeLauncher já tem modo mouse. Com os dois, o cursor andaria em dobro." },
            new() { Id = "teclado", Grupo = Controle, Nome = "Teclado na tela", Detalhe = "Escrever usando só o controle.", Padrao = true, Parte = "features", Campo = "keyboard",
                Launcher = "O GameModeLauncher já tem teclado na tela." },
            new() { Id = "home", Grupo = Controle, Nome = "Menu do botão HOME", Detalhe = "Pausa o jogo de Wii U ou 3DS e mostra continuar, fechar e a bateria.", Padrao = true, Parte = "secondScreen", Campo = "homeMenu",
                Launcher = "O GameModeLauncher já abre o menu dele no botão HOME." },

            new() { Id = "celular", Grupo = Extras, Nome = "Controle pelo celular", Detalhe = "O celular Android vira controle remoto do PC, na mesma rede Wi-Fi.", Padrao = true, Parte = "features", Campo = "phone" },
            new() { Id = "addons", Grupo = Extras, Nome = "Addons", Detalhe = "A loja de extras: limpeza, temas, atalhos de jogos e mais.", Padrao = true, Parte = "features", Campo = "addons" },

            new() { Id = "windows", Grupo = Geral, Nome = "Abrir junto com o Windows", Detalhe = "Fica escondido perto do relógio, pronto para usar.", Parte = "general", Campo = "startup",
                Launcher = "O GameModeLauncher também pode abrir com o Windows. Um só deixa o PC ligar mais rápido." },
            new() { Id = "avisos", Grupo = Geral, Nome = "Avisos na tela", Detalhe = "Um aviso rápido quando um modo é ligado ou desligado.", Padrao = true, Parte = "general", Campo = "notices" },
            new() { Id = "atualizar", Grupo = Geral, Nome = "Procurar atualizações", Detalhe = "Avisa quando sai uma versão nova. Só instala se você mandar.", Padrao = true, Parte = "general", Campo = "updates" },
            new() { Id = "atalho", Grupo = Geral, Nome = "Atalho na área de trabalho", Detalhe = "Cria o ícone do GameModeOn.", Padrao = true },
        };

        /// <summary>Desliga o que o GameModeLauncher já faz (ou devolve como estava).</summary>
        public static void ComLauncher(IEnumerable<Escolha> lista, bool tem)
        {
            foreach (var e in lista.Where(e => e.Launcher != null))
                if (tem) { e.Antes ??= e.Ligada; e.Ligada = false; }
                else { e.Ligada = e.Antes ?? e.Padrao; e.Antes = null; }
        }

        /// <summary>Quem já usa o GameModeOn vê as chaves como elas estão hoje. dadosPortatil = pasta "data" do portátil (null = instalado). Devolve null se não há configuração.</summary>
        public static bool? LerAtuais(List<Escolha> lista, string dadosPortatil = null)
        {
            foreach (var e in lista) e.Ligada = e.Padrao;
            var arq = new[] { dadosPortatil, Ambiente.DadosOn, Ambiente.DadosOnAntigo }.Where(p => p != null).Select(p => Path.Combine(p, "config.json")).FirstOrDefault(File.Exists);
            if (arq == null) return null;
            try
            {
                var c = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 }.DeserializeObject(File.ReadAllText(arq)) as Dictionary<string, object>;
                if (c == null || !c.ContainsKey("Perfis")) return null;
                static Dictionary<string, object> D(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) && v is Dictionary<string, object> x ? x : new();
                static bool B(Dictionary<string, object> d, string k, bool falta) => d.TryGetValue(k, out var v) && v is bool b ? b : falta;
                var r = D(c, "Recursos"); var s = D(c, "CemuPad");
                bool duas = B(c, "SegundaTelaLigada", false);
                void Por(string id, bool v) => lista.First(e => e.Id == id).Ligada = v;
                Por("hdr", B(r, "Hdr", true) && B(D(c, "HdrJogos"), "Ativo", false));
                Por("wiiu", duas && B(s, "Ativo", true)); Por("3ds", duas && B(s, "Ativo3ds", true));
                Por("home", !(s.TryGetValue("Home", out var h) && h as string == ""));
                Por("atalhos", B(c, "CombosControle", true)); Por("mouse", B(c, "ModoMouse", true));
                Por("tv", B(r, "ModoTv", true)); Por("teclado", B(r, "Teclado", true));
                Por("celular", B(r, "Celular", true)); Por("addons", B(r, "Addons", true));
                Por("windows", B(c, "IniciarComWindows", false)); Por("avisos", B(c, "MostrarAvisos", true)); Por("atualizar", B(c, "VerificarAtualizacoes", true));
                return B(r, "ComLauncher", false);
            }
            catch (Exception ex) { Ambiente.Anotar("Ler as configurações atuais: " + ex.Message); foreach (var e in lista) e.Ligada = e.Padrao; return null; }
        }

        public static string Json(List<Escolha> lista, bool launcher)
        {
            var raiz = new Dictionary<string, object> { ["version"] = 1, ["app"] = "GameModeOn", ["launcher"] = launcher };
            foreach (var g in lista.Where(e => e.Parte != null).GroupBy(e => e.Parte)) raiz[g.Key] = g.ToDictionary(e => e.Campo, e => (object)e.Ligada);
            return new JavaScriptSerializer().Serialize(raiz);
        }

        public static void Gravar(List<Escolha> lista, bool launcher, string dados)
        {
            Directory.CreateDirectory(dados);
            var f = Path.Combine(dados, "hub-setup.json");
            File.WriteAllText(f + ".tmp", Json(lista, launcher), new UTF8Encoding(false));
            if (File.Exists(f)) File.Delete(f);
            File.Move(f + ".tmp", f);
        }
    }
}
