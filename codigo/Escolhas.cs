// ======================================================================================================
//  ARQUIVO: Escolhas.cs
//  As chaves da tela "Monte o seu ..." e o arquivo hub-setup.json, que o programa lê uma vez ao abrir: GameModeOn 3.4.47+ (Services/HubSetupService.cs) e GameModeLauncher 1.8.0+ (src/main/hubSetup.ts).
//  Chave nova = uma linha na lista + o mesmo campo no leitor do programa. Senha e chave de conta nunca passam por aqui: "accounts" só diz quais logins o launcher deve pedir.
//   Launcher = texto que explica por que ela desliga para quem usa o GameModeLauncher (null = não conflita).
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
        /// <summary>O que vai no arquivo quando não é ligado/desligado (textScale: 115 ou 100).</summary>
        public object Sim = true, Nao = false;
        /// <summary>Quem já usa o programa: como estava. Só vai para o arquivo o que mudou.</summary>
        public bool? Inicial;
    }

    static class Escolhas
    {
        public const string Telas = "TELAS", Controle = "CONTROLE", Extras = "EXTRAS", Geral = "GERAL";
        public const string Contas = "CONTAS E JOGOS", Jogo = "DURANTE O JOGO", Visual = "VISUAL";
        /// <summary>Grupos da coluna da esquerda; os outros ficam na direita.</summary>
        public static readonly string[] Esquerda = { Telas, Geral, Contas };

        public static List<Escolha> ListaLauncher() => new()
        {
            new() { Id = "steam", Grupo = Contas, Nome = "Conectar a Steam", Detalhe = "Conquistas, amigos e jogos não instalados. Os instalados aparecem mesmo sem isso.", Padrao = true, Parte = "accounts", Campo = "steam" },
            new() { Id = "google", Grupo = Contas, Nome = "Conectar o Google Drive", Detalhe = "Guarda os seus saves na nuvem, para continuar em outro aparelho.", Parte = "accounts", Campo = "google" },
            new() { Id = "ra", Grupo = Contas, Nome = "Conectar o RetroAchievements", Detalhe = "Conquistas nos jogos retrô.", Parte = "accounts", Campo = "ra" },
            new() { Id = "grid", Grupo = Contas, Nome = "Conectar o SteamGridDB", Detalhe = "Mais opções de capas para os jogos.", Parte = "accounts", Campo = "grid" },
            new() { Id = "epic", Grupo = Contas, Nome = "Jogos da Epic", Detalhe = "Precisa do programa da Epic instalado e conectado.", Parte = "integrations", Campo = "epic" },
            new() { Id = "gog", Grupo = Contas, Nome = "Jogos da GOG", Detalhe = "Precisa do GOG Galaxy instalado e conectado.", Parte = "integrations", Campo = "gog" },
            new() { Id = "retro", Grupo = Contas, Nome = "Já configurar os jogos retrô", Detalhe = "Abre direto na tela de pastas e emuladores.", Padrao = true, Parte = "accounts", Campo = "retro" },

            new() { Id = "lhdr", Grupo = Jogo, Nome = "HDR automático", Detalhe = "Liga o HDR quando um jogo abre e desliga quando ele fecha. Ligue se a sua tela tem HDR.", Parte = "play", Campo = "hdr" },
            new() { Id = "pausar", Grupo = Jogo, Nome = "Pausar no botão HOME", Detalhe = "O jogo fica parado enquanto o menu está aberto.", Padrao = true, Parte = "play", Campo = "freeze" },
            new() { Id = "conquistas", Grupo = Jogo, Nome = "Aviso de conquista", Detalhe = "Mostra na tela quando você ganha uma.", Padrao = true, Parte = "play", Campo = "achievements" },
            new() { Id = "voltar", Grupo = Jogo, Nome = "Voltar ao launcher no fim", Detalhe = "Ele volta para a frente quando o jogo fecha.", Padrao = true, Parte = "console", Campo = "returnAfterGame" },
            new() { Id = "discord", Grupo = Jogo, Nome = "Mostrar no Discord", Detalhe = "Seus amigos veem o que você está jogando.", Parte = "integrations", Campo = "discord" },

            new() { Id = "vitrine", Grupo = Visual, Nome = "Visual Vitrine", Detalhe = "O jogo em destaque e as caixas numa fileira. Desligado, fica o Clássico.", Parte = "look", Campo = "layout", Sim = "vitrine", Nao = "classic" },
            new() { Id = "claro", Grupo = Visual, Nome = "Cores claras", Detalhe = "Fundo claro no lugar do escuro.", Parte = "look", Campo = "theme", Sim = "light", Nao = "dark" },
            new() { Id = "letras", Grupo = Visual, Nome = "Letras maiores", Detalhe = "Mais fácil de ler na TV, do sofá.", Parte = "look", Campo = "textScale", Sim = 115, Nao = 100 },

            new() { Id = "lwindows", Grupo = Geral, Nome = "Abrir junto com o Windows", Detalhe = "O PC liga direto na tela de jogos, como um videogame.", Parte = "console", Campo = "startup" },
            new() { Id = "latualizar", Grupo = Geral, Nome = "Procurar atualizações", Detalhe = "Avisa quando sai uma versão nova. Só instala se você mandar.", Padrao = true, Parte = "updates", Campo = "auto" },
            new() { Id = "atalho", Grupo = Geral, Nome = "Atalho na área de trabalho", Detalhe = "Cria o ícone do GameModeLauncher.", Padrao = true },
        };

        public static List<Escolha> Lista()
        {
            var lista = ListaOn();
            // O HDR e as duas telas entraram no GameModeLauncher na 1.8.0. Com um mais velho no PC, a pessoa ficaria sem nos dois.
            if (Programas.Launcher.NoPc() is { } l && l.Versao < Programas.Launcher.PrimeiraComEscolhas)
                foreach (var e in lista.Where(e => e.Id is "hdr" or "wiiu" or "3ds")) e.Launcher = null;
            return lista;
        }

        public static List<Escolha> ListaSync() => new()
        {
            new() { Id = "swindows", Grupo = Geral, Nome = "Abrir junto com o Windows", Detalhe = "Fica escondido perto do relógio e cuida dos saves sozinho.", Padrao = true },
            new() { Id = "atalho", Grupo = Geral, Nome = "Atalho na área de trabalho", Detalhe = "Cria o ícone do GameModeSync.", Padrao = true },
        };

        static List<Escolha> ListaOn() => new()
        {
            new() { Id = "hdr", Grupo = Telas, Nome = "HDR automático nos jogos", Detalhe = "Liga o HDR quando um jogo abre e desliga quando ele fecha. Ligue se a sua tela tem HDR.", Parte = "features", Campo = "hdr",
                Launcher = "O GameModeLauncher já tem HDR automático." },
            new() { Id = "wiiu", Grupo = Telas, Nome = "Duas telas do Wii U", Detalhe = "Jogos do Cemu com a tela do GamePad em outro monitor ou no Switch.", Parte = "secondScreen", Campo = "wiiu",
                Launcher = "O GameModeLauncher já pergunta entre uma e duas telas." },
            new() { Id = "3ds", Grupo = Telas, Nome = "Duas telas do 3DS", Detalhe = "Jogos do Azahar com a tela de baixo em outro monitor ou no Switch.", Parte = "secondScreen", Campo = "n3ds",
                Launcher = "O GameModeLauncher já pergunta entre uma e duas telas." },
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

        // ---------- GameModeLauncher ----------
        /// <summary>As chaves como estão no launcher de hoje, mais o que já foi escolhido aqui e ele ainda não leu. Devolve true para quem já usa. Só lê o catalog.json, e só as preferências.</summary>
        public static bool LerLauncher(List<Escolha> lista, string dados)
        {
            foreach (var e in lista) { e.Ligada = e.Padrao; e.Inicial = null; }
            bool jaUsa = false;
            try
            {
                var arq = Path.Combine(dados, "catalog.json");
                if (File.Exists(arq) && Ler(arq) is { } c && c.TryGetValue("onboardingDone", out var fim) && fim is true)
                {
                    var s = c.TryGetValue("settings", out var v) && v is Dictionary<string, object> d ? d : new();
                    bool B(string k, bool falta) => s.TryGetValue(k, out var x) && x is bool b ? b : falta;
                    bool T(string k, string valor) => s.TryGetValue(k, out var x) && x as string == valor;
                    void Por(string id, bool liga) => lista.First(e => e.Id == id).Ligada = liga;
                    foreach (var e in lista.Where(e => e.Parte == "accounts")) e.Ligada = false;   // já passou pelas contas: só pede de novo se marcar
                    Por("epic", B("epicLibrary", false)); Por("gog", B("gogLibrary", false)); Por("discord", B("discordPresence", false));
                    Por("lhdr", B("autoHdr", false)); Por("pausar", B("pauseFreeze", true)); Por("conquistas", B("achievementPopup", true)); Por("voltar", B("returnAfterGame", true));
                    Por("vitrine", T("pcLayout", "vitrine")); Por("claro", T("pcTheme", "light"));
                    Por("letras", s.TryGetValue("textScale", out var t) && t is int n && n > 100);
                    Por("latualizar", B("autoUpdate", true)); Por("lwindows", LauncherComWindows());
                    foreach (var e in lista) e.Inicial = e.Ligada;
                    jaUsa = true;
                }
            }
            catch (Exception ex) { Ambiente.Anotar("Ler o GameModeLauncher: " + ex.GetType().Name); foreach (var e in lista) { e.Ligada = e.Padrao; e.Inicial = null; } }
            try
            {
                var espera = Path.Combine(dados, "hub-setup.json");
                if (File.Exists(espera) && Ler(espera) is { } p)
                    foreach (var e in lista.Where(e => e.Parte != null))
                        if (!p.TryGetValue(e.Parte, out var g)) continue;
                        else if (g is object[] nomes) e.Ligada = nomes.Contains(e.Campo);
                        else if (g is Dictionary<string, object> campos && campos.TryGetValue(e.Campo, out var x)) e.Ligada = Equals(x, e.Sim);
            }
            catch (Exception ex) { Ambiente.Anotar("Ler as escolhas pendentes: " + ex.GetType().Name); }
            return jaUsa;
        }

        static Dictionary<string, object> Ler(string arq) => new JavaScriptSerializer { MaxJsonLength = 256 * 1024 * 1024 }.DeserializeObject(File.ReadAllText(arq)) as Dictionary<string, object>;

        static bool LauncherComWindows()
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Ambiente.ChaveRun);
            return k != null && k.GetValueNames().Any(n => (k.GetValue(n) as string ?? "").IndexOf("GameModeLauncher.exe", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public static string JsonLauncher(List<Escolha> lista)
        {
            var raiz = new Dictionary<string, object> { ["version"] = 1, ["app"] = "GameModeLauncher" };
            foreach (var g in lista.Where(e => e.Parte != null && e.Parte != "accounts" && e.Inicial != e.Ligada).GroupBy(e => e.Parte)) raiz[g.Key] = g.ToDictionary(e => e.Campo, e => e.Ligada ? e.Sim : e.Nao);
            // Lista vazia só no primeiro uso: diz ao launcher para pular as contas.
            var contas = lista.Where(e => e.Parte == "accounts").ToList();
            if (contas.Any(e => e.Ligada || e.Inicial == null)) raiz["accounts"] = contas.Where(e => e.Ligada).Select(e => e.Campo).ToArray();
            return new JavaScriptSerializer().Serialize(raiz);
        }

        public static string Json(List<Escolha> lista, bool launcher)
        {
            var raiz = new Dictionary<string, object> { ["version"] = 1, ["app"] = "GameModeOn", ["launcher"] = launcher };
            foreach (var g in lista.Where(e => e.Parte != null).GroupBy(e => e.Parte)) raiz[g.Key] = g.ToDictionary(e => e.Campo, e => (object)e.Ligada);
            return new JavaScriptSerializer().Serialize(raiz);
        }

        public static void Gravar(string json, string dados)
        {
            Directory.CreateDirectory(dados);
            var f = Path.Combine(dados, "hub-setup.json");
            File.WriteAllText(f + ".tmp", json, new UTF8Encoding(false));
            if (File.Exists(f)) File.Delete(f);
            File.Move(f + ".tmp", f);
        }
    }
}
