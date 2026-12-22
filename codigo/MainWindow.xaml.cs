// ======================================================================================================
//  ARQUIVO: MainWindow.xaml.cs
//  As três telas: Central (cartões), Escolhas (chaves do GameModeOn) e Andamento (baixar, conferir, instalar, abrir).
//  Jeito: instalado (GameModeOn-Setup.exe) ou portátil (GameModeOn.exe numa pasta, Portatil.cs). _alvo = o GameModeOn do jeito marcado na tela de escolhas.
//  Botão do cartão: BAIXAR (não instalado), ATUALIZAR (versão velha) ou ABRIR. "Mudar as escolhas" grava só o hub-setup.json, sem baixar nada.
// ======================================================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GameModeHub
{
    public partial class MainWindow : Window
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);

        List<Escolha> _lista;
        readonly List<(Escolha e, CheckBox chave, TextBlock porque)> _chaves = new();
        Lancamento _ultima; Instalado _tem, _alvo;
        bool _portatil; string _pasta;
        Arquivo _arquivo => _portatil ? _ultima?.Portatil : _ultima?.Instalador;
        CancellationTokenSource _cancelar;
        Action _andPrincipal, _andSecundario;
        bool _baixarPrecisa, _trabalhando;

        public MainWindow()
        {
            InitializeComponent();
            TxtRodape.Text = $"GameModeHub {Instalador.VersaoHub}  ©  Todos os direitos reservados";
            SourceInitialized += (s, e) => { int sim = 1, cor = 0x211814; var h = new WindowInteropHelper(this).Handle; DwmSetWindowAttribute(h, 20, ref sim, 4); DwmSetWindowAttribute(h, 35, ref cor, 4); };
            Loaded += async (s, e) => { AtualizarCartao(); BtnPrincipal.Focus(); if (await Instalador.HubNovo() != null) BtnHubNovo.Visibility = Visibility.Visible; };
            Loaded += async (s, e) => await Conferir();
            Activated += (s, e) => { if (TelaCentral.IsVisible) AtualizarCartao(); };
            Closing += (s, e) =>
            {
                if (_cancelar != null) { _cancelar.Cancel(); return; }
                if (_trabalhando) { e.Cancel = true; TxtAndConta.Text = "Espere a instalação terminar para fechar."; }
            };
            SizeChanged += (s, e) => Arrumar();
#if TESTE
            FotoDeTeste();
#endif
        }

        Brush Cor(string nome) => (Brush)FindResource(nome);

        // ================= CENTRAL =================
        async Task<bool> Conferir()
        {
            TxtRede.Text = "Conectando…"; Ponto.Fill = Cor("Apagado");
            try { _ultima = await Instalador.UltimaDoOn(); TxtRede.Text = "Conectado"; Ponto.Fill = Cor("Verde"); AtualizarCartao(); return true; }
            catch (Exception ex)
            {
                Ambiente.Anotar("Última versão: " + ex.Message);
                TxtRede.Text = ex is Aviso ? "Download indisponível" : "Sem conexão"; Ponto.Fill = Cor("Ambar");
                return false;
            }
        }

        void AtualizarCartao()
        {
            _tem = Instalador.GameModeOn();
            bool velho = _tem != null && _ultima != null && _tem.Versao < _ultima.Versao;
            _baixarPrecisa = _tem == null || velho;
            TxtEstado.Text = _tem == null ? "DISPONÍVEL" : velho ? $"VERSÃO {_ultima.Versao} DISPONÍVEL" : $"{(_tem.Portatil ? "PORTÁTIL" : "INSTALADO")}  ·  {_tem.Versao}";
            TxtPrincipal.Text = _tem == null ? "BAIXAR" : velho ? "ATUALIZAR" : "ABRIR";
            AutomationProperties.SetName(BtnPrincipal, TxtPrincipal.Text + " GameModeOn");
            IconeBaixar.Visibility = _baixarPrecisa ? Visibility.Visible : Visibility.Collapsed;
            BtnSecundario.Content = velho ? "Abrir assim mesmo" : "Mudar as escolhas";
            BtnSecundario.Visibility = _tem != null && (velho || _tem.Versao >= Instalador.PrimeiraComEscolhas) ? Visibility.Visible : Visibility.Collapsed;
        }

        void BtnPrincipal_Click(object s, RoutedEventArgs e) { AtualizarCartao(); if (_baixarPrecisa) MostrarEscolhas(); else AbrirOn(); }
        void BtnSecundario_Click(object s, RoutedEventArgs e) { AtualizarCartao(); if (_baixarPrecisa) AbrirOn(); else MostrarEscolhas(); }
        void BtnSair_Click(object s, RoutedEventArgs e) => Close();
        void BtnHubNovo_Click(object s, RoutedEventArgs e) => Instalador.Abrir("https://github.com/" + Ambiente.RepoHub + "/releases/latest");

        void AbrirOn()
        {
            if (_tem == null) return;
            try { Instalador.Abrir(_tem.Exe); }
            catch (Exception ex) { Ambiente.Anotar("Abrir: " + ex.Message); Andamento("Não consegui abrir o GameModeOn", ex.Message, "Tentar de novo", () => { Mostrar(TelaCentral); AbrirOn(); }, "Voltar", () => Mostrar(TelaCentral)); }
        }

        void Mostrar(UIElement tela)
        {
            foreach (var t in new UIElement[] { TelaCentral, TelaEscolhas, TelaAndamento }) t.Visibility = t == tela ? Visibility.Visible : Visibility.Collapsed;
            Rodape.Visibility = tela == TelaEscolhas ? Visibility.Collapsed : Visibility.Visible;
            if (tela == TelaCentral) { AtualizarCartao(); BtnPrincipal.Focus(); }
        }

        // ================= ESCOLHAS =================
        void MostrarEscolhas()
        {
            (_portatil, _pasta) = Portatil.Lembrado();
            if (_tem != null) _portatil = _tem.Portatil;
            _montando = true; RdPortatil.IsChecked = _portatil; RdInstalar.IsChecked = !_portatil; _montando = false;
            LerChaves(); VerJeito();
            RolarEscolhas.ScrollToTop();
            Mostrar(TelaEscolhas); (_portatil ? RdPortatil : RdInstalar).Focus();
        }

        /// <summary>Mostra as chaves como estão no GameModeOn do jeito marcado (o portátil tem as configurações dele).</summary>
        void LerChaves()
        {
            _alvo = _portatil ? Portatil.Achar(_pasta) : Instalador.NoPc();
            _lista = Escolhas.Lista();
            bool? launcherAntes = Escolhas.LerAtuais(_lista, _portatil ? _alvo?.Dados : null);   // null = primeira vez
            bool jaUsa = launcherAntes != null, achou = Instalador.TemLauncher();
            TxtSubEscolhas.Text = jaUsa ? "As chaves estão como no seu GameModeOn de hoje. Seus modos e perfis não mudam."
                                        : "Deixe ligado só o que você vai usar. Dá para mudar depois no app, em Geral → Opções de instalação.";
            // quem já tinha respondido vê a resposta; senão, vale o que está instalado no PC
            _montando = true; ChkLauncher.IsChecked = launcherAntes == true || achou; _montando = false;
            if (ChkLauncher.IsChecked == true && launcherAntes != true) Escolhas.ComLauncher(_lista, true);
            _achouLauncher = achou;
            MontarChaves();
        }

        // ---------- instalar ou portátil ----------
        void Jeito_Mudou(object s, RoutedEventArgs e)
        {
            if (_montando || _portatil == (RdPortatil.IsChecked == true)) return;
            _portatil = !_portatil; TrocouAlvo();
        }

        void BtnPasta_Click(object s, RoutedEventArgs e)
        {
            string nova;
            try { nova = Portatil.EscolherPasta(new WindowInteropHelper(this).Handle); }
            catch (Exception ex) { Ambiente.Anotar("Escolher pasta: " + ex); return; }
            if (nova != null) { _pasta = nova; TrocouAlvo(); }
        }

        /// <summary>Se já existe um GameModeOn ali, as chaves passam a ser as dele; senão, o que a pessoa já marcou continua.</summary>
        void TrocouAlvo()
        {
            _alvo = _portatil ? Portatil.Achar(_pasta) : Instalador.NoPc();
            if (_alvo != null) LerChaves();
            VerJeito();
        }

        void VerJeito()
        {
            _baixarPrecisa = _alvo == null || _alvo.Versao < Instalador.PrimeiraComEscolhas || (_ultima != null && _alvo.Versao < _ultima.Versao);
            CaixaPasta.Visibility = _portatil ? Visibility.Visible : Visibility.Collapsed;
            TxtPasta.Text = _pasta;
            var outro = _alvo != null ? null : _portatil ? Instalador.NoPc() : Portatil.Achar(_pasta);
            TxtJeito.Text = outro == null ? "" : _portatil ? "O GameModeOn instalado continua no PC. Seus modos e perfis são copiados para o portátil."
                                                          : "O portátil continua na pasta dele, com as configurações de lá.";
            TxtJeito.Visibility = outro == null ? Visibility.Collapsed : Visibility.Visible;
            BtnConfirmar.Content = !_baixarPrecisa ? "Salvar as escolhas" : _portatil ? "Baixar portátil" : "Baixar e instalar";
            foreach (var (e, chave, _) in _chaves) if (e.Id == "atalho") chave.Visibility = _baixarPrecisa ? Visibility.Visible : Visibility.Collapsed;
            AtualizarChaves(null);
        }

        void MontarChaves()
        {
            _chaves.Clear(); ColunaA.Children.Clear(); ColunaB.Children.Clear();
            foreach (var g in _lista.GroupBy(e => e.Grupo))
            {
                var coluna = g.Key is Escolhas.Telas or Escolhas.Geral ? ColunaA : ColunaB;
                var dentro = new StackPanel();
                bool primeira = true;
                foreach (var e in g)
                {
                    var texto = new StackPanel();
                    var linha = new WrapPanel();
                    linha.Children.Add(new TextBlock { Text = e.Nome, FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = Cor(e.EmBreve ? "Apagado" : "Texto"), Margin = new Thickness(0, 0, 8, 0) });
                    if (e.EmBreve) linha.Children.Add(new Border { CornerRadius = new CornerRadius(7), Background = Cor("AmbarSuave"), BorderBrush = Cor("AmbarBorda"), BorderThickness = new Thickness(1), Padding = new Thickness(7, 0, 7, 1), Child = new TextBlock { Text = "EM BREVE", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Cor("Ambar") } });
                    texto.Children.Add(linha);
                    texto.Children.Add(new TextBlock { Text = e.Detalhe, FontSize = 14, Foreground = Cor(e.EmBreve ? "Apagado" : "Suave"), Margin = new Thickness(0, 2, 0, 0) });
                    var porque = new TextBlock { FontSize = 13.5, Foreground = Cor("Ambar"), Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
                    texto.Children.Add(porque);
                    var chave = new CheckBox { Content = texto, IsChecked = e.Ligada, IsEnabled = !e.EmBreve, Style = (Style)FindResource("Chave"), Padding = new Thickness(0), Margin = new Thickness(0, primeira ? 0 : 15, 0, 0) };
                    AutomationProperties.SetName(chave, e.Nome); AutomationProperties.SetHelpText(chave, e.Detalhe);
                    var qual = e;
                    RoutedEventHandler mudou = (s, a) => { if (qual.Ligada == (chave.IsChecked == true)) return; qual.Ligada = !qual.Ligada; AtualizarChaves(null); };
                    chave.Checked += mudou; chave.Unchecked += mudou;
                    _chaves.Add((e, chave, porque));
                    dentro.Children.Add(chave); primeira = false;
                }
                coluna.Children.Add(new TextBlock { Text = g.Key, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Cor("Apagado"), Margin = new Thickness(4, 20, 0, 8) });
                coluna.Children.Add(new Border { CornerRadius = new CornerRadius(15), BorderBrush = Cor("Linha"), BorderThickness = new Thickness(1), Background = Cor("Cartao"), Padding = new Thickness(20, 17, 20, 18), Child = dentro });
            }
        }

        void ChkLauncher_Mudou(object s, RoutedEventArgs e) { if (_montando) return; Escolhas.ComLauncher(_lista, ChkLauncher.IsChecked == true); AtualizarChaves(null); }

        bool _achouLauncher, _montando;
        void AtualizarChaves(bool? achou)
        {
            if (achou != null) _achouLauncher = achou.Value;
            bool tem = ChkLauncher.IsChecked == true;
            TxtLauncher.Text = tem ? (_achouLauncher ? "Encontrei ele neste PC. " : "") + "Desliguei aqui o que ele já faz, para os dois não brigarem. Se preferir, ligue de novo."
                                   : "Ligue para tirar do GameModeOn o que o GameModeLauncher já faz.";
            foreach (var (e, chave, porque) in _chaves)
            {
                chave.IsChecked = e.Ligada;
                if (e.Launcher == null) continue;
                porque.Visibility = tem ? Visibility.Visible : Visibility.Collapsed;
                porque.Text = e.Ligada ? "Ligado nos dois. " + e.Launcher : "Desligado. " + e.Launcher;
            }
            TxtResumo.Text = _baixarPrecisa ? (_ultima != null ? $"GameModeOn {_ultima.Versao}  ·  {Mb(_arquivo.Tamanho)}" : "") : "Vale quando o GameModeOn abrir.";
        }

        void BtnVoltar_Click(object s, RoutedEventArgs e) => Mostrar(TelaCentral);
        async void BtnConfirmar_Click(object s, RoutedEventArgs e) { if (_baixarPrecisa) await BaixarInstalar(); else SalvarEscolhas(); }

        void SalvarEscolhas()
        {
            if (Instalador.GameModeOnAberto()) { PedirFechar("Para as escolhas valerem", SalvarEscolhas); return; }
            try { Escolhas.Gravar(_lista, ChkLauncher.IsChecked == true, _alvo.Dados); Portatil.Lembrar(_portatil, _pasta); }
            catch (Exception ex) { Ambiente.Anotar("Gravar: " + ex); Andamento("Não consegui salvar", ex.Message, "Tentar de novo", SalvarEscolhas, "Voltar", () => Mostrar(TelaEscolhas)); return; }
            Andamento("Escolhas salvas", "Elas valem assim que o GameModeOn abrir.", "Abrir o GameModeOn", () => { Mostrar(TelaCentral); AbrirOn(); }, "Voltar à central", () => Mostrar(TelaCentral));
        }

        void PedirFechar(string porque, Action depois) =>
            Andamento("Feche o GameModeOn primeiro", porque + ", ele precisa estar fechado. Perto do relógio, clique com o botão direito no ícone dele e escolha Sair.", "Já fechei", depois, "Voltar", () => Mostrar(TelaEscolhas));

        // ================= ANDAMENTO =================
        void Andamento(string titulo, string texto, string principal, Action aoPrincipal, string secundario, Action aoSecundario, bool barra = false)
        {
            TxtAndTitulo.Text = titulo; TxtAndTexto.Text = texto; TxtAndConta.Text = "";
            Trilho.Visibility = TxtAndConta.Visibility = barra ? Visibility.Visible : Visibility.Collapsed;
            Barra.BeginAnimation(MarginProperty, null); Barra.Width = 0; Barra.Margin = default;
            BtnAndPrincipal.Content = principal; BtnAndPrincipal.Visibility = principal != null ? Visibility.Visible : Visibility.Collapsed; _andPrincipal = aoPrincipal;
            BtnAndSecundario.Content = secundario; BtnAndSecundario.Visibility = secundario != null ? Visibility.Visible : Visibility.Collapsed; _andSecundario = aoSecundario;
            Mostrar(TelaAndamento);
            (principal != null ? BtnAndPrincipal : BtnAndSecundario).Focus();
        }
        void BtnAndPrincipal_Click(object s, RoutedEventArgs e) => _andPrincipal?.Invoke();
        void BtnAndSecundario_Click(object s, RoutedEventArgs e) => _andSecundario?.Invoke();

        static string Mb(long b) => Math.Round(b / 1048576.0) + " MB";

        async Task BaixarInstalar()
        {
            if (_trabalhando) return;
            void DeNovo() => _ = BaixarInstalar();
            void Voltar() => Mostrar(TelaEscolhas);
            _trabalhando = true;
            string setup = null, porque = _portatil ? "Para continuar" : "Para instalar";
            try
            {
                if (_ultima == null && !await Conferir()) throw new Aviso("Não consegui falar com o GitHub, de onde o GameModeOn é baixado. Confira a internet e tente de novo.");
                if (Instalador.GameModeOnAberto()) { PedirFechar(porque, DeNovo); return; }

                var arquivo = _arquivo;
                _cancelar = new CancellationTokenSource();
                Andamento("Baixando o GameModeOn", "Pode deixar esta janela aberta e continuar usando o PC.", null, null, "Cancelar", () => _cancelar?.Cancel(), true);
                TxtAndConta.Text = $"0 de {Mb(arquivo.Tamanho)}";
                var prog = new Progress<long>(n =>
                {
                    if (_cancelar == null) return;
                    double f = Math.Min(1, n / (double)Math.Max(1, arquivo.Tamanho));
                    Barra.Width = Trilho.ActualWidth * f; TxtAndConta.Text = $"{Mb(n)} de {Mb(arquivo.Tamanho)}  ·  {f * 100:0}%";
                });
                var ct = _cancelar.Token;
                setup = await Task.Run(() => Instalador.Baixar(arquivo, prog, ct));
                _cancelar = null;

                // o app pode ter sido aberto durante o download
                if (Instalador.GameModeOnAberto()) { PedirFechar(porque, DeNovo); return; }
                Andamento(_portatil ? "Montando a pasta" : "Instalando", "Leva menos de um minuto.", null, null, null, null, true);
                Barra.Width = 140;
                Barra.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(-140, 0, 0, 0), new Thickness(520, 0, 0, 0), TimeSpan.FromSeconds(1.3)) { RepeatBehavior = RepeatBehavior.Forever });
                bool atalho = _lista.First(e => e.Id == "atalho").Ligada;
                if (_portatil) { var pasta = _pasta; await Task.Run(() => Portatil.Montar(setup, pasta)); _alvo = Portatil.Achar(_pasta); }
                else { await Instalador.Instalar(setup, atalho); _alvo = Instalador.NoPc(); }
                if (_alvo == null) throw new Aviso("Terminou, mas não achei o GameModeOn no PC. Tente de novo.");
                _tem = _alvo; Portatil.Lembrar(_portatil, _pasta);
                if (_portatil) { if (atalho) Portatil.CriarAtalho(_tem.Exe); Portatil.TirarInicioAntigo(); }

                bool leEscolhas = _tem.Versao >= Instalador.PrimeiraComEscolhas;
                if (leEscolhas) Escolhas.Gravar(_lista, ChkLauncher.IsChecked == true, _tem.Dados);
                Ambiente.Anotar($"GameModeOn {_tem.Versao} " + (_portatil ? "portátil em " + _pasta : "instalado"));
                Andamento("Tudo pronto!", $"O GameModeOn {_tem.Versao} está {(_portatil ? "em " + _pasta : "instalado")}" + (leEscolhas ? " com as suas escolhas. Para mudar depois, abra Geral → Opções de instalação." : ". Esta versão ainda não lê as escolhas daqui: ajuste em Geral, dentro do app."),
                    "Abrir o GameModeOn", () => { Mostrar(TelaCentral); AbrirOn(); }, "Voltar à central", () => Mostrar(TelaCentral));
            }
            catch (OperationCanceledException) when (_cancelar?.IsCancellationRequested == true) { Mostrar(TelaEscolhas); }
            catch (Exception ex)
            {
                Ambiente.Anotar("Instalar: " + ex);
                bool rede = ex is HttpRequestException or OperationCanceledException or System.IO.IOException;
                Andamento("Não deu certo desta vez", ex is Aviso ? ex.Message : rede ? "O download foi interrompido. Confira a internet e o espaço em disco e tente de novo." : ex.Message, "Tentar de novo", DeNovo, "Voltar", Voltar);
            }
            finally { _cancelar = null; _trabalhando = false; if (setup != null) Instalador.Limpar(setup); }
        }

#if TESTE
        /// <summary>Cópia de teste: quando aparece foto.txt em GMHUB_LOCAL, salva a tela em foto.png (funciona até com o monitor apagado). O texto pode ter o tamanho: 820x600.</summary>
        void FotoDeTeste()
        {
            var pasta = Environment.GetEnvironmentVariable("GMHUB_LOCAL"); if (string.IsNullOrEmpty(pasta)) return;
            var r = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            r.Tick += (s, e) =>
            {
                var pedido = System.IO.Path.Combine(pasta, "foto.txt"); if (!System.IO.File.Exists(pedido)) return;
                var tam = System.IO.File.ReadAllText(pedido).Trim().Split('x'); System.IO.File.Delete(pedido);
                if (tam.Length == 2) { Width = int.Parse(tam[0]); Height = int.Parse(tam[1]); }
                UpdateLayout();
                var raiz = (FrameworkElement)Content;
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen()) { var rc = new Rect(0, 0, raiz.ActualWidth, raiz.ActualHeight); dc.DrawRectangle(Background, null, rc); dc.DrawRectangle(new VisualBrush(raiz) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, rc); }
                var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)raiz.ActualWidth, (int)raiz.ActualHeight, 96, 96, PixelFormats.Pbgra32); b.Render(dv);
                var c = new System.Windows.Media.Imaging.PngBitmapEncoder(); c.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b));
                using (var fs = System.IO.File.Create(System.IO.Path.Combine(pasta, "foto.tmp"))) c.Save(fs);
                System.IO.File.Delete(System.IO.Path.Combine(pasta, "foto.png")); System.IO.File.Move(System.IO.Path.Combine(pasta, "foto.tmp"), System.IO.Path.Combine(pasta, "foto.png"));
            };
            r.Start();
        }
#endif

        /// <summary>Janela estreita: as chaves ficam numa coluna só.</summary>
        void Arrumar()
        {
            bool uma = ActualWidth < 900;
            Grade.ColumnDefinitions[1].Width = new GridLength(uma ? 0 : 20);
            Grade.ColumnDefinitions[2].Width = uma ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            if (Grade.RowDefinitions.Count == 0) { Grade.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grade.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); }
            GradeJeito.ColumnDefinitions[1].Width = Grade.ColumnDefinitions[1].Width; GradeJeito.ColumnDefinitions[2].Width = Grade.ColumnDefinitions[2].Width;
            Grid.SetColumn(RdPortatil, uma ? 0 : 2); Grid.SetRow(RdPortatil, uma ? 1 : 0); RdPortatil.Margin = new Thickness(0, uma ? 12 : 0, 0, 0);
            Grid.SetColumn(ColunaB, uma ? 0 : 2); Grid.SetRow(ColunaB, uma ? 1 : 0);
        }
    }
}
