using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Vetra.Core.Catalogo;
using Vetra.Core.Esquadrias;
using Vetra.Core.Especificacao;
using Vetra.Core.Visualizacao;
using Path = System.IO.Path;
using Rectangle = System.Windows.Shapes.Rectangle;
using Line = System.Windows.Shapes.Line;

namespace Vetra.Revit.UI;

/// <summary>
/// Criador de esquadrias: desenho da grade em elevação, células com abertura e preenchimento escolhidos por clique,
/// divisões e mesclagens, divisórias arrastáveis, prévia real da família e validação contínua.
/// </summary>
public sealed class JanelaCriador : JanelaVetra
{
    private static readonly string[] MateriaisSugeridos =
    {
        "Alumínio anodizado", "Alumínio branco", "Alumínio preto", "Alumínio bronze", "Aço pintado", "Aço inox", "Ferro pintado", "Madeira", "Madeira cumaru",
        "Madeira freijó", "PVC branco", "Vidro", "Vidro canelado", "Vidro fosco", "Vidro reflexivo", "Vidro fumê", "Vidro verde", "Vidro laminado",
        "Alumínio composto", "Painel MDF laqueado", "Chapa perfurada", "Tela de aço inox",
    };

    private readonly ConfiguracaoVetra _cfg;
    private readonly BibliotecaGrades _biblioteca;
    private GradeEsquadria _g;
    private readonly List<string> _desfazer = new();
    private readonly List<string> _refazer = new();
    private readonly List<int[]> _selecao = new();
    private LayoutGrade _layout;
    private bool _carregando;

    // desenho
    private readonly Canvas _canvas = new() { Background = Brushes.White, ClipToBounds = true, Focusable = true };
    private double _escala = 1, _origemX, _origemY;
    private DivisoriaLayout? _arraste;
    private string? _arrasteInicio;
    private Point _arrastePonto;

    // propriedades gerais
    private readonly TextBox _nome = new() { MinWidth = 200 };
    private readonly ComboBox _tipo = Combo(Enum.GetNames<TipoEsquadria>());
    private readonly ComboBox _hospedagem = Combo(new[] { "Parede", "Cortina" });
    private readonly TextBox _largura = Numero();
    private readonly TextBox _altura = Numero();
    private readonly TextBox _peitoril = Numero();
    private readonly ComboBox _topo = Combo(new[] { "Reto", "Arco pleno", "Arco abatido" });
    private readonly TextBox _flecha = Numero();
    private readonly ComboBox _raios = Combo(new[] { "0", "1", "2", "3", "5" });
    private readonly ComboBox _preenchTopo = Combo(new[] { "Vidro", "Cego" });
    private readonly TextBox _marco = Numero();
    private readonly TextBox _profundidade = Numero();
    private readonly TextBox _montante = Numero();
    private readonly TextBox _perfil = Numero();
    private readonly TextBox _perfilProf = Numero();
    private readonly TextBox _folhaPorta = Numero();
    private readonly ComboBox _matMarco = Material();
    private readonly ComboBox _matFolha = Material();
    private readonly ComboBox _matVidro = Material();
    private readonly ComboBox _matPainel = Material();
    private readonly ComboBox _matRipas = Material();
    private readonly TextBox _tamanhos = new() { MinWidth = 200, ToolTip = "Outros tamanhos (viram tipos): ex. 1200x1000; 1800x1200" };

    // célula
    private readonly TextBlock _celulaTitulo = new() { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };
    private readonly ListBox _aberturas = new() { Height = 250 };
    private readonly ListBox _preenchimentos = new() { Height = 170 };
    private readonly ComboBox _fundo = Combo(new[] { "Nenhum", "Vidro", "Cego" });
    private readonly TextBox _divV = Numero(50);
    private readonly TextBox _divH = Numero(50);
    private readonly TextBox _elementos = Numero(50);
    private readonly ComboBox _matCelula = Material(true);
    private readonly TextBox _medida = Numero();
    private readonly TextBlock _medidaInfo = new() { Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };

    // validação, prévia e saída
    private readonly TextBlock _mensagens = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly Image _previa = new() { Height = 180, Stretch = Stretch.Uniform };
    private readonly DispatcherTimer _atraso = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly ComboBox _modelos = new() { Width = 280 };
    private readonly TextBox _quantidade = new() { Width = 36, Text = "3", VerticalContentAlignment = VerticalAlignment.Center, ToolTip = "Quantidade de folhas, colunas ou linhas" };
    private readonly TextBox _pasta = new() { MinWidth = 320 };
    private readonly CheckBox _carregar = new() { Content = "Carregar no projeto", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };

    public EspecificacaoFamilia? Resultado { get; private set; }
    public GradeEsquadria Grade => _g;
    public string PastaSaida => _pasta.Text.Trim();
    public bool Carregar => _carregar.IsChecked == true;

    public static string PastaBiblioteca => Path.Combine(ConfiguracaoVetra.Pasta, "Modelos");

    public JanelaCriador(ConfiguracaoVetra cfg, GradeEsquadria? inicial = null, bool mostrarSaida = true)
    {
        _cfg = cfg;
        _biblioteca = new BibliotecaGrades(PastaBiblioteca);
        _g = inicial?.Copiar() ?? NovaJanela();
        _layout = LayoutGrade.Calcular(_g);
        Title = "Vetra — Criador de esquadrias";
        Width = 1400;
        Height = 900;
        MinWidth = 1100;
        MinHeight = 700;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _pasta.Text = cfg.PastaSaida;
        _carregar.IsChecked = cfg.CarregarNoProjeto;
        _atraso.Tick += (_, _) => { _atraso.Stop(); AtualizarPrevia(); };

        var raiz = new DockPanel { Margin = new Thickness(10) };

        // ---------------- barra superior
        var barra = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        barra.Children.Add(Botao("Nova janela", (_, _) => Substituir(NovaJanela())));
        barra.Children.Add(Botao("Nova porta", (_, _) => Substituir(NovaPorta())));
        barra.Children.Add(Botao("Novo painel de cortina", (_, _) => Substituir(NovoPainel())));
        barra.Children.Add(new TextBlock { Text = "   Começar de:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) });
        barra.Children.Add(_modelos);
        barra.Children.Add(Botao("Abrir", (_, _) => AbrirModelo()));
        barra.Children.Add(Botao("Salvar na biblioteca", (_, _) => SalvarBiblioteca()));
        barra.Children.Add(Botao("Excluir da biblioteca", (_, _) => ExcluirBiblioteca()));
        barra.Children.Add(Botao("Importar arquivo...", (_, _) => ImportarArquivo()));
        barra.Children.Add(Botao("Exportar arquivo...", (_, _) => ExportarArquivo()));
        barra.Children.Add(Botao("↶ Desfazer", (_, _) => Desfazer()));
        barra.Children.Add(Botao("↷ Refazer", (_, _) => Refazer()));
        DockPanel.SetDock(barra, Dock.Top);
        raiz.Children.Add(barra);

        // ---------------- rodapé
        var rodape = new StackPanel();
        if (mostrarSaida)
        {
            var linha = new StackPanel { Orientation = Orientation.Horizontal };
            linha.Children.Add(new TextBlock { Text = "Pasta de saída:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            linha.Children.Add(_pasta);
            linha.Children.Add(_carregar);
            rodape.Children.Add(linha);
        }
        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
        botoes.Children.Add(Botao("Validar", (_, _) => AtualizarPrevia(true)));
        botoes.Children.Add(Botao(mostrarSaida ? "Gerar família" : "Usar esta esquadria", (_, _) => Concluir(), destaque: true));
        botoes.Children.Add(Botao("Cancelar", (_, _) => DialogResult = false));
        rodape.Children.Add(botoes);
        rodape.Children.Add(_status);
        DockPanel.SetDock(rodape, Dock.Bottom);
        raiz.Children.Add(rodape);

        // ---------------- esquerda: esquadria
        var esq = new StackPanel { Width = 290, Margin = new Thickness(0, 0, 10, 0) };
        esq.Children.Add(Grupo("Esquadria",
            Linha("Nome", _nome), Linha("É uma", _tipo), Linha("Colocada em", _hospedagem),
            Linha("Largura (mm)", _largura), Linha("Altura (mm)", _altura), Linha("Peitoril (mm)", _peitoril), Linha("Outros tamanhos", _tamanhos)));
        esq.Children.Add(Grupo("Topo", Linha("Forma", _topo), Linha("Flecha (mm)", _flecha), Linha("Raios do leque", _raios), Linha("Arco com", _preenchTopo)));
        esq.Children.Add(Grupo("Perfis (mm)", Linha("Marco", _marco), Linha("Profundidade", _profundidade), Linha("Montante", _montante),
            Linha("Perfil da folha", _perfil), Linha("Prof. da folha", _perfilProf), Linha("Folha de porta", _folhaPorta)));
        esq.Children.Add(Grupo("Materiais", Linha("Marco", _matMarco), Linha("Folhas", _matFolha), Linha("Vidro", _matVidro), Linha("Painel cego", _matPainel),
            Linha("Ripas", _matRipas)));
        var rolagemEsq = new ScrollViewer { Content = esq, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(rolagemEsq, Dock.Left);
        raiz.Children.Add(rolagemEsq);

        // ---------------- direita: célula, prévia, mensagens
        var dir = new StackPanel { Width = 330, Margin = new Thickness(10, 0, 0, 0) };
        dir.Children.Add(_celulaTitulo);
        dir.Children.Add(new TextBlock { Text = "Abertura (clique para aplicar):", Margin = new Thickness(0, 2, 0, 2) });
        dir.Children.Add(_aberturas);
        dir.Children.Add(new TextBlock { Text = "Preenchimento:", Margin = new Thickness(0, 6, 0, 2) });
        dir.Children.Add(_preenchimentos);
        dir.Children.Add(Linha("Fundo", _fundo));
        dir.Children.Add(Linha("Divisões verticais", _divV));
        dir.Children.Add(Linha("Divisões horizontais", _divH));
        dir.Children.Add(Linha("Ripas/lâminas/barras (0 = auto)", _elementos));
        dir.Children.Add(Linha("Material da célula", _matCelula));
        dir.Children.Add(Linha("Medida fixa (mm)", _medida));
        dir.Children.Add(_medidaInfo);
        dir.Children.Add(new TextBlock { Text = "Prévia da família gerada:", Margin = new Thickness(0, 8, 0, 2), FontWeight = FontWeights.SemiBold });
        dir.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = _previa, Background = Brushes.White });
        dir.Children.Add(_mensagens);
        var rolagemDir = new ScrollViewer { Content = dir, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        DockPanel.SetDock(rolagemDir, Dock.Right);
        raiz.Children.Add(rolagemDir);

        // ---------------- centro: ferramentas + desenho
        var centro = new DockPanel();
        var ferramentas = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        ferramentas.Children.Add(Botao("Dividir em 2 colunas", (_, _) => Dividir(DivisaoGrade.Colunas, 2)));
        ferramentas.Children.Add(Botao("3 colunas", (_, _) => Dividir(DivisaoGrade.Colunas, 3)));
        ferramentas.Children.Add(Botao("Dividir em 2 linhas", (_, _) => Dividir(DivisaoGrade.Linhas, 2)));
        ferramentas.Children.Add(Botao("3 linhas", (_, _) => Dividir(DivisaoGrade.Linhas, 3)));
        ferramentas.Children.Add(Botao("Mesclar grupo", (_, _) => NaSelecao(c => _g.Mesclar(c), true)));
        ferramentas.Children.Add(Botao("Remover célula", (_, _) => NaSelecao(c => _g.Remover(c), true)));
        ferramentas.Children.Add(Botao("Igualar medidas", (_, _) => NaSelecao(c => _g.Igualar(c), false)));
        ferramentas.Children.Add(Botao("Correr (liga/desliga)", (_, _) => NaSelecao(c => _g.AlternarCorrer(c), false)));
        ferramentas.Children.Add(Botao("Fixar medida atual", (_, _) => NaSelecao(c => _g.FixarMedida(c), false)));
        ferramentas.Children.Add(Botao("Tornar proporcional", (_, _) => NaSelecao(c => { _g.No(c).Medida = null; GradeEsquadria.Normalizar(_g.Pai(c) ?? _g.Raiz); }, false)));
        ferramentas.Children.Add(Botao("Copiar preenchimento para todas", (_, _) => CopiarParaTodas()));
        DockPanel.SetDock(ferramentas, Dock.Top);
        centro.Children.Add(ferramentas);

        // folhas: acrescentar ao lado/acima, várias folhas de correr e divisão em N partes
        var folhas = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        folhas.Children.Add(new TextBlock { Text = "Folhas:", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        folhas.Children.Add(Botao("+ à esquerda", (_, _) => InserirFolha(DivisaoGrade.Colunas, false)));
        folhas.Children.Add(Botao("+ à direita", (_, _) => InserirFolha(DivisaoGrade.Colunas, true)));
        folhas.Children.Add(Botao("+ faixa acima", (_, _) => InserirFolha(DivisaoGrade.Linhas, true)));
        folhas.Children.Add(Botao("+ faixa abaixo", (_, _) => InserirFolha(DivisaoGrade.Linhas, false)));
        folhas.Children.Add(new TextBlock { Text = "   N =", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) });
        folhas.Children.Add(_quantidade);
        folhas.Children.Add(Botao("folhas de correr", (_, _) => FolhasDeCorrer(Quantidade(2, 6))));
        folhas.Children.Add(Botao("colunas", (_, _) => Dividir(DivisaoGrade.Colunas, Quantidade(2, 12))));
        folhas.Children.Add(Botao("linhas", (_, _) => Dividir(DivisaoGrade.Linhas, Quantidade(2, 12))));
        folhas.Children.Add(Botao("Galeria de modelos...", (_, _) => AbrirGaleria()));
        DockPanel.SetDock(folhas, Dock.Top);
        centro.Children.Add(folhas);
        var dica = new TextBlock
        {
            Text = "Clique numa célula para selecionar (Ctrl para várias). Arraste as divisórias para mudar as medidas. Delete remove a célula; Ctrl+Z / Ctrl+Y desfazem e refazem.",
            Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
        };
        DockPanel.SetDock(dica, Dock.Bottom);
        centro.Children.Add(dica);
        centro.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = _canvas });
        raiz.Children.Add(centro);
        Content = raiz;

        // ---------------- eventos
        foreach (var a in Enum.GetValues<AberturaCelula>()) _aberturas.Items.Add(new ItemTexto<AberturaCelula>(a, GradeEsquadria.NomeAbertura(a)));
        foreach (var p in Enum.GetValues<PreenchimentoCelula>()) _preenchimentos.Items.Add(new ItemTexto<PreenchimentoCelula>(p, GradeEsquadria.NomePreenchimento(p)));
        _aberturas.SelectionChanged += (_, _) =>
        {
            if (_carregando || _aberturas.SelectedItem is not ItemTexto<AberturaCelula> it) return;
            NasCelulas(c => c.Abertura = it.Valor);
        };
        _preenchimentos.SelectionChanged += (_, _) =>
        {
            if (_carregando || _preenchimentos.SelectedItem is not ItemTexto<PreenchimentoCelula> it) return;
            NasCelulas(c => c.Preenchimento = it.Valor);
        };
        _fundo.SelectionChanged += (_, _) => { if (!_carregando) NasCelulas(c => c.Fundo = (FundoCelula)_fundo.SelectedIndex); };
        Confirmar(_divV, () => NasCelulas(c => c.DivisoesV = Inteiro(_divV)));
        Confirmar(_divH, () => NasCelulas(c => c.DivisoesH = Inteiro(_divH)));
        Confirmar(_elementos, () => NasCelulas(c => c.Elementos = Inteiro(_elementos)));
        _matCelula.LostFocus += (_, _) =>
        {
            if (_carregando) return;
            var t = _matCelula.Text.Trim();
            NasCelulas(c => c.Material = t.Length == 0 || t == "(material comum)" ? null : t);
        };
        Confirmar(_medida, AplicarMedida);

        foreach (var cb in new[] { _tipo, _hospedagem, _topo, _raios, _preenchTopo }) cb.SelectionChanged += (_, _) => { if (!_carregando) LerGerais(); };
        foreach (var tb in new[] { _nome, _largura, _altura, _peitoril, _flecha, _marco, _profundidade, _montante, _perfil, _perfilProf, _folhaPorta, _tamanhos })
            Confirmar(tb, LerGerais);
        foreach (var cb in new[] { _matMarco, _matFolha, _matVidro, _matPainel, _matRipas }) cb.LostFocus += (_, _) => { if (!_carregando) LerGerais(); };
        _modelos.SelectionChanged += (_, _) =>
        {
            if (_carregando || _modelos.SelectedItem is not ItemModelo m) return;
            Substituir(m.Grade.Copiar());
        };

        _canvas.SizeChanged += (_, _) => Desenhar();
        _canvas.MouseLeftButtonDown += CanvasMouseDown;
        _canvas.MouseMove += CanvasMouseMove;
        _canvas.MouseLeftButtonUp += CanvasMouseUp;
        _canvas.MouseRightButtonDown += (o, e) =>
        {
            // clique direito seleciona a célula sob o mouse (se ainda não estiver selecionada) e abre o menu
            var pt = e.GetPosition(_canvas);
            var cel = _layout.Localizar(MX(pt.X), MZ(pt.Y));
            if (cel != null && !_selecao.Any(c => c.SequenceEqual(cel)))
            {
                _selecao.Clear();
                _selecao.Add(cel);
                CarregarCelula();
                Desenhar();
            }
        };
        _canvas.ContextMenu = MenuCelula();
        PreviewKeyDown += Tecla;

        PreencherModelos();
        CarregarGerais();
        if (_g.Raiz.EhCelula) _selecao.Add(Array.Empty<int>());
        CarregarCelula();
        Desenhar();
        _atraso.Start();
    }

    // ================================================================== novos modelos

    private static GradeEsquadria NovaJanela() => new()
    {
        Nome = "Minha janela", Tipo = TipoEsquadria.Janela, Largura = 1500, Altura = 1200,
        Raiz = G.Colunas(G.C(AberturaCelula.GiroEsquerda), G.C(AberturaCelula.GiroDireita)),
    };

    private static GradeEsquadria NovaPorta() => new()
    {
        Nome = "Minha porta", Tipo = TipoEsquadria.Porta, Largura = 1000, Altura = 2400, Raiz = G.Linhas(G.C(AberturaCelula.PortaGiroEsquerda, PreenchimentoCelula.Cego), G.C().Mm(300)),
    };

    private static GradeEsquadria NovoPainel() => new()
    {
        Nome = "Meu painel de cortina", Tipo = TipoEsquadria.Painel, Hospedagem = HospedagemEsquadria.Cortina, Largura = 1200, Altura = 2700, Marco = 40, Profundidade = 80,
        Raiz = G.Linhas(G.C(AberturaCelula.Fixo, PreenchimentoCelula.RipadoVertical), G.C().Mat("Vidro canelado")),
    };

    private sealed record ItemTexto<T>(T Valor, string Texto)
    {
        public override string ToString() => Texto;
    }

    private sealed record ItemModelo(string Texto, GradeEsquadria Grade, string? Caminho)
    {
        public override string ToString() => Texto;
    }

    private void PreencherModelos()
    {
        _carregando = true;
        _modelos.Items.Clear();
        foreach (var i in _biblioteca.Listar()) _modelos.Items.Add(new ItemModelo("★ " + i.Nome, i.Grade, i.Caminho));
        foreach (var (id, g, _) in ModelosGrade.Modelos) _modelos.Items.Add(new ItemModelo($"{g.Nome.Replace("Vetra ", "")} [{id}]", g, null));
        _carregando = false;
    }

    // ================================================================== edição

    private void Registrar()
    {
        _desfazer.Add(_g.ParaJson());
        if (_desfazer.Count > 100) _desfazer.RemoveAt(0);
        _refazer.Clear();
    }

    private void Alterar(Action acao, bool limparSelecao = false)
    {
        var antes = _g.ParaJson();
        try
        {
            acao();
            if (_g.ParaJson() != antes)
            {
                _desfazer.Add(antes);
                if (_desfazer.Count > 100) _desfazer.RemoveAt(0);
                _refazer.Clear();
            }
            _status.Text = "";
        }
        catch (Exception ex)
        {
            _g = GradeEsquadria.DeJson(antes);
            _status.Foreground = Brushes.Firebrick;
            _status.Text = ex.Message;
        }
        Atualizar(limparSelecao);
    }

    private void Atualizar(bool limparSelecao = false)
    {
        _layout = LayoutGrade.Calcular(_g);
        if (limparSelecao) _selecao.Clear();
        _selecao.RemoveAll(c => !CaminhoValido(c));
        CarregarCelula();
        Desenhar();
        _atraso.Stop();
        _atraso.Start();
    }

    private bool CaminhoValido(int[] c)
    {
        var n = _g.Raiz;
        foreach (var i in c)
        {
            if (i < 0 || i >= n.Filhos.Count) return false;
            n = n.Filhos[i];
        }
        return true;
    }

    private void Substituir(GradeEsquadria nova)
    {
        Registrar();
        _g = nova;
        _selecao.Clear();
        CarregarGerais();
        Atualizar();
    }

    private void Desfazer()
    {
        if (_desfazer.Count == 0) return;
        _refazer.Add(_g.ParaJson());
        _g = GradeEsquadria.DeJson(_desfazer[^1]);
        _desfazer.RemoveAt(_desfazer.Count - 1);
        CarregarGerais();
        Atualizar();
    }

    private void Refazer()
    {
        if (_refazer.Count == 0) return;
        _desfazer.Add(_g.ParaJson());
        _g = GradeEsquadria.DeJson(_refazer[^1]);
        _refazer.RemoveAt(_refazer.Count - 1);
        CarregarGerais();
        Atualizar();
    }

    private void Dividir(DivisaoGrade d, int partes)
    {
        if (_selecao.Count == 0) { Avisar("Selecione uma célula no desenho."); return; }
        var alvos = _selecao.OrderByDescending(c => string.Join(".", c.Select(i => i.ToString("000")))).ToList();
        Alterar(() => { foreach (var c in alvos) _g.Dividir(c, d, partes); }, true);
    }

    private int Quantidade(int min, int max)
    {
        var n = int.TryParse(_quantidade.Text.Trim(), out var v) ? v : min;
        n = Math.Clamp(n, min, max);
        _quantidade.Text = n.ToString(CultureInfo.InvariantCulture);
        return n;
    }

    /// <summary>Acrescenta uma folha/faixa igual à célula selecionada, ao lado ou acima/abaixo, e seleciona a nova.</summary>
    private void InserirFolha(DivisaoGrade d, bool depois)
    {
        if (_selecao.Count == 0) { Avisar("Selecione uma célula no desenho."); return; }
        var c = _selecao[0];
        int[]? nova = null;
        Alterar(() => nova = _g.Inserir(c, d, depois), true);
        if (nova != null && CaminhoValido(nova))
        {
            _selecao.Add(nova);
            CarregarCelula();
            Desenhar();
        }
    }

    private void FolhasDeCorrer(int n)
    {
        if (_selecao.Count == 0) { Avisar("Selecione uma célula no desenho."); return; }
        var c = _selecao[0];
        Alterar(() => _g.FolhasDeCorrer(c, n), true);
    }

    /// <summary>Menu do clique direito no desenho: divisões, folhas e aberturas mais usadas.</summary>
    private ContextMenu MenuCelula()
    {
        var m = new ContextMenu();
        MenuItem Item(string texto, Action acao)
        {
            var i = new MenuItem { Header = texto };
            i.Click += (_, _) => acao();
            return i;
        }
        m.Items.Add(Item("+ Folha à esquerda", () => InserirFolha(DivisaoGrade.Colunas, false)));
        m.Items.Add(Item("+ Folha à direita", () => InserirFolha(DivisaoGrade.Colunas, true)));
        m.Items.Add(Item("+ Faixa acima (bandeira)", () => InserirFolha(DivisaoGrade.Linhas, true)));
        m.Items.Add(Item("+ Faixa abaixo", () => InserirFolha(DivisaoGrade.Linhas, false)));
        m.Items.Add(new Separator());
        var correr = new MenuItem { Header = "Folhas de correr" };
        for (var n = 2; n <= 6; n++)
        {
            var k = n;
            correr.Items.Add(Item($"{k} folhas", () => FolhasDeCorrer(k)));
        }
        m.Items.Add(correr);
        var dividir = new MenuItem { Header = "Dividir" };
        for (var n = 2; n <= 6; n++)
        {
            var k = n;
            dividir.Items.Add(Item($"{k} colunas", () => Dividir(DivisaoGrade.Colunas, k)));
        }
        for (var n = 2; n <= 4; n++)
        {
            var k = n;
            dividir.Items.Add(Item($"{k} linhas", () => Dividir(DivisaoGrade.Linhas, k)));
        }
        m.Items.Add(dividir);
        var abertura = new MenuItem { Header = "Abertura" };
        foreach (var a in Enum.GetValues<AberturaCelula>())
        {
            var x = a;
            abertura.Items.Add(Item(GradeEsquadria.NomeAbertura(x), () => NasCelulas(c => c.Abertura = x)));
        }
        m.Items.Add(abertura);
        var preench = new MenuItem { Header = "Preenchimento" };
        foreach (var p in Enum.GetValues<PreenchimentoCelula>())
        {
            var x = p;
            preench.Items.Add(Item(GradeEsquadria.NomePreenchimento(x), () => NasCelulas(c => c.Preenchimento = x)));
        }
        m.Items.Add(preench);
        m.Items.Add(new Separator());
        m.Items.Add(Item("Mesclar grupo", () => NaSelecao(c => _g.Mesclar(c), true)));
        m.Items.Add(Item("Igualar medidas", () => NaSelecao(c => _g.Igualar(c), false)));
        m.Items.Add(Item("Remover célula", () => NaSelecao(c => _g.Remover(c), true)));
        return m;
    }

    /// <summary>Galeria visual: modelos prontos e da biblioteca, com miniatura; clique para começar dele.</summary>
    private void AbrirGaleria()
    {
        var janela = new Window
        {
            Title = "Galeria de esquadrias", Width = 1180, Height = 760, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        var painel = new WrapPanel { Margin = new Thickness(8) };
        var itens = _biblioteca.Listar().Select(i => (Nome: "★ " + i.Nome, i.Grade))
            .Concat(ModelosGrade.Modelos.Select(m => (Nome: m.Grade.Nome.Replace("Vetra ", ""), m.Grade)));
        foreach (var (nome, grade) in itens)
        {
            Image img;
            try
            {
                var r = Vetra.Core.Catalogo.CatalogoVetra.Finalizar(ConstrutorGrade.ParaReceita(grade));
                img = new Image { Source = PreVisualizacao.Criar(Vetra.Core.Visualizacao.Miniatura.Gerar(r), 260, 130), Width = 260, Height = 130 };
            }
            catch
            {
                continue;
            }
            var cartao = new StackPanel { Width = 270 };
            cartao.Children.Add(img);
            cartao.Children.Add(new TextBlock { Text = nome, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 2, 4, 4) });
            var botao = new Button { Content = cartao, Margin = new Thickness(4), Padding = new Thickness(2), Background = Brushes.White };
            var escolhida = grade;
            botao.Click += (_, _) =>
            {
                Substituir(escolhida.Copiar());
                janela.Close();
            };
            painel.Children.Add(botao);
        }
        janela.Content = new ScrollViewer { Content = painel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        janela.ShowDialog();
    }

    private void NaSelecao(Action<int[]> acao, bool limpar)
    {
        if (_selecao.Count == 0) { Avisar("Selecione uma célula no desenho."); return; }
        var c = _selecao[0];
        Alterar(() => acao(c), limpar);
    }

    private void NasCelulas(Action<NoGrade> acao)
    {
        if (_selecao.Count == 0) return;
        var alvos = _selecao.ToList();
        Alterar(() =>
        {
            foreach (var c in alvos)
                foreach (var cel in _g.No(c).Celulas()) acao(cel);
        });
    }

    private void CopiarParaTodas()
    {
        if (_selecao.Count == 0) { Avisar("Selecione a célula modelo."); return; }
        var modelo = _g.No(_selecao[0]);
        if (!modelo.EhCelula) return;
        Alterar(() =>
        {
            // copia só o preenchimento (vidro, ripas, material...), mantendo a abertura de cada célula
            foreach (var c in _g.Raiz.Celulas())
            {
                if (ReferenceEquals(c, modelo)) continue;
                c.Preenchimento = modelo.Preenchimento;
                c.Fundo = modelo.Fundo;
                c.DivisoesV = modelo.DivisoesV;
                c.DivisoesH = modelo.DivisoesH;
                c.Elementos = modelo.Elementos;
                c.Material = modelo.Material;
            }
        });
    }

    private void AplicarMedida()
    {
        if (_selecao.Count == 0 || _selecao[0].Length == 0) return;
        var c = _selecao[0];
        var t = _medida.Text.Trim();
        Alterar(() =>
        {
            if (t.Length == 0)
            {
                _g.No(c).Medida = null;
                GradeEsquadria.Normalizar(_g.Pai(c)!);
            }
            else _g.FixarMedida(c, LerMm(t));
        });
    }

    private void Tecla(object s, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox || e.OriginalSource is ComboBox) return;
        if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control) { Desfazer(); e.Handled = true; }
        else if (e.Key == Key.Y && Keyboard.Modifiers == ModifierKeys.Control) { Refazer(); e.Handled = true; }
        else if (e.Key == Key.Delete && _canvas.IsKeyboardFocusWithin && _selecao.Count > 0 && _selecao[0].Length > 0) { NaSelecao(c => _g.Remover(c), true); e.Handled = true; }
    }

    // ================================================================== propriedades gerais

    private void CarregarGerais()
    {
        _carregando = true;
        try
        {
            _nome.Text = _g.Nome;
            _tipo.SelectedIndex = (int)_g.Tipo;
            _hospedagem.SelectedIndex = (int)_g.Hospedagem;
            _largura.Text = Mm(_g.Largura);
            _altura.Text = Mm(_g.Altura);
            _peitoril.Text = Mm(_g.Peitoril);
            _topo.SelectedIndex = (int)_g.Topo;
            _flecha.Text = Mm(_g.Flecha);
            _raios.SelectedItem = _g.RaiosTopo.ToString(CultureInfo.InvariantCulture);
            _preenchTopo.SelectedIndex = _g.PreenchimentoTopo == PreenchimentoCelula.Cego ? 1 : 0;
            _marco.Text = Mm(_g.Marco);
            _profundidade.Text = Mm(_g.Profundidade);
            _montante.Text = Mm(_g.Montante);
            _perfil.Text = Mm(_g.Perfil);
            _perfilProf.Text = Mm(_g.PerfilProfundidade);
            _folhaPorta.Text = Mm(_g.FolhaPortaEspessura);
            _matMarco.Text = _g.MaterialMarco;
            _matFolha.Text = _g.MaterialFolha;
            _matVidro.Text = _g.MaterialVidro;
            _matPainel.Text = _g.MaterialPainel;
            _matRipas.Text = _g.MaterialRipas;
            _tamanhos.Text = string.Join("; ", _g.Tamanhos.Select(t => $"{Mm(t.Largura)}x{Mm(t.Altura)}"));
            _peitoril.IsEnabled = _g.Tipo == TipoEsquadria.Janela && !_g.EmCortina;
        }
        finally { _carregando = false; }
    }

    private void LerGerais()
    {
        Alterar(() =>
        {
            _g.Nome = _nome.Text.Trim();
            _g.Tipo = (TipoEsquadria)Math.Max(0, _tipo.SelectedIndex);
            _g.Hospedagem = (HospedagemEsquadria)Math.Max(0, _hospedagem.SelectedIndex);
            _g.Largura = LerMm(_largura.Text, _g.Largura);
            _g.Altura = LerMm(_altura.Text, _g.Altura);
            _g.Peitoril = LerMm(_peitoril.Text, _g.Peitoril);
            _g.Topo = (TopoGrade)Math.Max(0, _topo.SelectedIndex);
            _g.Flecha = LerMm(_flecha.Text, _g.Flecha);
            _g.RaiosTopo = int.TryParse(_raios.SelectedItem as string, out var r) ? r : 0;
            _g.PreenchimentoTopo = _preenchTopo.SelectedIndex == 1 ? PreenchimentoCelula.Cego : PreenchimentoCelula.Vidro;
            _g.Marco = LerMm(_marco.Text, _g.Marco);
            _g.Profundidade = LerMm(_profundidade.Text, _g.Profundidade);
            _g.Montante = LerMm(_montante.Text, _g.Montante);
            _g.Perfil = LerMm(_perfil.Text, _g.Perfil);
            _g.PerfilProfundidade = LerMm(_perfilProf.Text, _g.PerfilProfundidade);
            _g.FolhaPortaEspessura = LerMm(_folhaPorta.Text, _g.FolhaPortaEspessura);
            _g.MaterialMarco = Texto(_matMarco, _g.MaterialMarco);
            _g.MaterialFolha = Texto(_matFolha, _g.MaterialFolha);
            _g.MaterialVidro = Texto(_matVidro, _g.MaterialVidro);
            _g.MaterialPainel = Texto(_matPainel, _g.MaterialPainel);
            _g.MaterialRipas = Texto(_matRipas, _g.MaterialRipas);
            _g.Tamanhos = LerTamanhos(_tamanhos.Text);
        });
        _peitoril.IsEnabled = _g.Tipo == TipoEsquadria.Janela && !_g.EmCortina;
    }

    private List<TamanhoGrade> LerTamanhos(string s)
    {
        var lista = new List<TamanhoGrade>();
        foreach (var parte in s.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var xy = parte.ToLowerInvariant().Replace('×', 'x').Split('x');
            if (xy.Length != 2) throw new InvalidDataException($"Tamanho '{parte.Trim()}' inválido; use largura x altura, ex.: 1200x1000.");
            lista.Add(new TamanhoGrade { Largura = LerMm(xy[0]), Altura = LerMm(xy[1]) });
        }
        return lista;
    }

    private static string Texto(ComboBox cb, string atual) => string.IsNullOrWhiteSpace(cb.Text) ? atual : cb.Text.Trim();

    // ================================================================== célula selecionada

    private void CarregarCelula()
    {
        _carregando = true;
        try
        {
            var tem = _selecao.Count > 0;
            foreach (var e in new UIElement[] { _aberturas, _preenchimentos, _fundo, _divV, _divH, _elementos, _matCelula, _medida }) e.IsEnabled = tem;
            if (!tem)
            {
                _celulaTitulo.Text = "Nenhuma célula selecionada";
                _medidaInfo.Text = "";
                return;
            }
            var c = _selecao[0];
            var no = _g.No(c);
            var cel = no.Celulas().First();
            _celulaTitulo.Text = _selecao.Count > 1 ? $"{_selecao.Count} células selecionadas" : $"Célula {LayoutGrade.Rotulo(c)}" + (no.EhCelula ? "" : " (grupo)");
            _aberturas.SelectedItem = _aberturas.Items.Cast<ItemTexto<AberturaCelula>>().FirstOrDefault(i => i.Valor == cel.Abertura);
            _preenchimentos.SelectedItem = _preenchimentos.Items.Cast<ItemTexto<PreenchimentoCelula>>().FirstOrDefault(i => i.Valor == cel.Preenchimento);
            _fundo.SelectedIndex = (int)cel.Fundo;
            _divV.Text = cel.DivisoesV.ToString(CultureInfo.InvariantCulture);
            _divH.Text = cel.DivisoesH.ToString(CultureInfo.InvariantCulture);
            _elementos.Text = cel.Elementos.ToString(CultureInfo.InvariantCulture);
            _matCelula.Text = cel.Material ?? "(material comum)";
            _medida.Text = no.Medida is { } m ? Mm(m) : "";
            _medida.IsEnabled = c.Length > 0;
            var pai = _g.Pai(c);
            var atual = _layout.Medida(c);
            _medidaInfo.Text = c.Length == 0 ? "A esquadria inteira." :
                $"{(pai?.Divisao == DivisaoGrade.Colunas ? "Largura" : "Altura")} atual: {Mm(atual)} {_cfg.Unidade}. Em branco = proporcional (divide o espaço restante).";
        }
        finally { _carregando = false; }
    }

    // ================================================================== desenho

    private static readonly Brush CorMarco = new SolidColorBrush(Color.FromRgb(96, 108, 120));
    private static readonly Brush CorMadeira = new SolidColorBrush(Color.FromRgb(176, 132, 88));
    private static readonly Brush CorVidro = new SolidColorBrush(Color.FromArgb(200, 186, 218, 240));
    private static readonly Brush CorFosco = new SolidColorBrush(Color.FromArgb(220, 226, 234, 240));
    private static readonly Brush CorCego = new SolidColorBrush(Color.FromRgb(200, 204, 210));
    private static readonly Pen Simbolo = new(Brushes.Firebrick, 1) { DashStyle = DashStyles.Dash };

    private Brush CorMaterial(string? m, Brush padrao)
    {
        if (string.IsNullOrWhiteSpace(m)) return padrao;
        var s = m.ToLowerInvariant();
        if (s.Contains("madeira") || s.Contains("cumaru") || s.Contains("freij")) return CorMadeira;
        if (s.Contains("fosco") || s.Contains("jateado")) return CorFosco;
        if (s.Contains("vidro")) return CorVidro;
        if (s.Contains("preto")) return new SolidColorBrush(Color.FromRgb(50, 50, 55));
        if (s.Contains("branco")) return new SolidColorBrush(Color.FromRgb(236, 236, 236));
        return padrao;
    }

    private double SX(double x) => _origemX + (x + _layout.Largura / 2) * _escala;
    private double SY(double z) => _origemY + (_layout.Altura - z) * _escala;
    private double MX(double sx) => (sx - _origemX) / _escala - _layout.Largura / 2;
    private double MZ(double sy) => _layout.Altura - (sy - _origemY) / _escala;

    private void Ret(double x0, double x1, double z0, double z1, Brush? fundo, Brush? borda = null, double espessura = 1, double opacidade = 1)
    {
        var r = new Rectangle
        {
            Width = Math.Max(0.5, (x1 - x0) * _escala), Height = Math.Max(0.5, (z1 - z0) * _escala), Fill = fundo, Stroke = borda, StrokeThickness = espessura,
            Opacity = opacidade, IsHitTestVisible = false,
        };
        Canvas.SetLeft(r, SX(x0));
        Canvas.SetTop(r, SY(z1));
        _canvas.Children.Add(r);
    }

    private void Lin(double x0, double z0, double x1, double z1, Brush cor, double esp = 1, bool tracejada = false)
    {
        var l = new Line { X1 = SX(x0), Y1 = SY(z0), X2 = SX(x1), Y2 = SY(z1), Stroke = cor, StrokeThickness = esp, IsHitTestVisible = false };
        if (tracejada) l.StrokeDashArray = new DoubleCollection { 4, 3 };
        _canvas.Children.Add(l);
    }

    private void Rotulo(string texto, double x, double z, double tamanho = 11, Brush? cor = null)
    {
        var t = new TextBlock { Text = texto, FontSize = tamanho, Foreground = cor ?? Brushes.DimGray, IsHitTestVisible = false };
        t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(t, SX(x) - t.DesiredSize.Width / 2);
        Canvas.SetTop(t, SY(z) - t.DesiredSize.Height / 2);
        _canvas.Children.Add(t);
    }

    private void Desenhar()
    {
        _canvas.Children.Clear();
        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;
        if (w < 50 || h < 50) return;
        const double margem = 50;
        _escala = Math.Min((w - 2 * margem) / Math.Max(1, _layout.Largura), (h - 2 * margem) / Math.Max(1, _layout.Altura));
        _origemX = (w - _layout.Largura * _escala) / 2;
        _origemY = (h - _layout.Altura * _escala) / 2;
        var L = _layout.Largura;
        var A = _layout.Altura;
        var corMarco = CorMaterial(_g.MaterialMarco, CorMarco);

        // marco
        if (_g.Topo == TopoGrade.Reto) Ret(-L / 2, L / 2, 0, A, corMarco);
        else
        {
            Ret(-L / 2, L / 2, 0, _layout.Arranque, corMarco);
            DesenharArco(L / 2, _layout.Arranque, A, corMarco);
            var flecha = A - _layout.Arranque;
            var raio = (L * L / 4 + flecha * flecha) / (2 * flecha);
            var ri = raio - _g.Marco;
            var meia = Math.Sqrt(Math.Max(0, ri * ri - (raio - flecha) * (raio - flecha)));
            DesenharArco(meia, _layout.Arranque, A - _g.Marco, _g.PreenchimentoTopo == PreenchimentoCelula.Cego ? CorMaterial(_g.MaterialPainel, CorCego) : CorMaterial(_g.MaterialVidro, CorVidro));
            if (_g.RaiosTopo > 0 && _g.Topo == TopoGrade.ArcoPleno)
                for (var k = 1; k <= _g.RaiosTopo; k++)
                {
                    var ang = Math.PI * k / (_g.RaiosTopo + 1);
                    Lin(0, _layout.Arranque, ri * Math.Cos(ang), _layout.Arranque + ri * Math.Sin(ang), corMarco, 3);
                }
        }
        // área interna
        var raiz = _layout.Raiz;
        Ret(raiz.X0, raiz.X1, raiz.Z0, raiz.Z1, Brushes.White);
        foreach (var m in _layout.Montantes) Ret(m.X0, m.X1, m.Z0, m.Z1, corMarco);
        foreach (var c in _layout.Celulas) DesenharCelula(c, corMarco);

        // seleção
        foreach (var s in _selecao)
            if (_layout.Nos.TryGetValue(LayoutGrade.Chave(s), out var r))
                Ret(r.X0, r.X1, r.Z0, r.Z1, null, Brushes.DarkOrange, 3);

        // cotas gerais
        Rotulo($"{Mm(L)}", 0, A + 18 / _escala, 12, Brushes.Black);
        Rotulo($"{Mm(A)}", L / 2 + 28 / _escala, A / 2, 12, Brushes.Black);
        if (_g.Tipo == TipoEsquadria.Porta) Lin(-L / 2 - 20 / _escala, 0, L / 2 + 20 / _escala, 0, Brushes.Black, 1.5);
    }

    private void DesenharArco(double meia, double zArranque, double zTopo, Brush fundo)
    {
        var flecha = zTopo - zArranque;
        if (flecha <= 0 || meia <= 0) return;
        var raio = (meia * meia + flecha * flecha) / (2 * flecha);
        var fig = new PathFigure { StartPoint = new Point(SX(-meia), SY(zArranque)), IsClosed = true };
        fig.Segments.Add(new ArcSegment(new Point(SX(meia), SY(zArranque)), new Size(raio * _escala, raio * _escala), 0, false, SweepDirection.Clockwise, true));
        var p = new System.Windows.Shapes.Path { Data = new PathGeometry(new[] { fig }), Fill = fundo, IsHitTestVisible = false };
        _canvas.Children.Add(p);
    }

    private void DesenharCelula(CelulaLayout c, Brush corMarco)
    {
        var n = c.No;
        var (x0, x1, z0, z1) = (c.X0, c.X1, c.Z0, c.Z1);
        var porta = GradeEsquadria.EhPorta(n.Abertura) || (_g.Tipo == TipoEsquadria.Porta && c.EmCorrer);
        if (_g.Tipo == TipoEsquadria.Porta && c.TocaPiso && !porta && n.Abertura != AberturaCelula.Passagem)
        {
            Ret(x0, x1, z0, z0 + _g.Montante, corMarco);
            z0 += _g.Montante;
        }
        if (n.Abertura == AberturaCelula.Passagem)
        {
            Rotulo("passagem", (x0 + x1) / 2, (z0 + z1) / 2, 11);
            return;
        }
        var movel = n.Abertura != AberturaCelula.Fixo || c.EmCorrer;
        var corFolha = CorMaterial(_g.MaterialFolha, CorMarco);
        if (movel && !porta)
        {
            Ret(x0, x1, z0, z1, corFolha);
            var p = _g.Perfil;
            x0 += p; x1 -= p; z0 += p; z1 -= p;
        }
        if (porta && n.Preenchimento is not (PreenchimentoCelula.Cego or PreenchimentoCelula.Almofadado or PreenchimentoCelula.RipadoVertical or PreenchimentoCelula.RipadoHorizontal))
        {
            Ret(x0, x1, z0, z1, corFolha);
            x0 += 100; x1 -= 100; z0 += 100; z1 -= 100;
        }
        if (x1 <= x0 || z1 <= z0) return;
        var vidro = CorMaterial(n.Material ?? _g.MaterialVidro, CorVidro);
        var painel = CorMaterial(n.Material ?? _g.MaterialPainel, CorCego);
        var ripas = CorMaterial(n.Material ?? _g.MaterialRipas, CorMadeira);
        if (n.Fundo != FundoCelula.Nenhum) Ret(x0, x1, z0, z1, n.Fundo == FundoCelula.Vidro ? CorVidro : CorCego);
        var (qtd, _, emX) = ConstrutorGrade.Elementos(_g, n, x1 - x0, z1 - z0);
        switch (n.Preenchimento)
        {
            case PreenchimentoCelula.Vidro:
                Ret(x0, x1, z0, z1, vidro);
                if ((n.Material ?? "").ToLowerInvariant().Contains("canelado"))
                    for (var x = x0 + 12; x < x1; x += 12) Lin(x, z0, x, z1, Brushes.White, 0.6);
                for (var i = 1; i <= n.DivisoesV; i++) { var x = x0 + (x1 - x0) * i / (n.DivisoesV + 1); Ret(x - 10, x + 10, z0, z1, corFolha); }
                for (var i = 1; i <= n.DivisoesH; i++) { var z = z0 + (z1 - z0) * i / (n.DivisoesH + 1); Ret(x0, x1, z - 10, z + 10, corFolha); }
                break;
            case PreenchimentoCelula.Cego:
                Ret(x0, x1, z0, z1, painel);
                break;
            case PreenchimentoCelula.Almofadado:
                Ret(x0, x1, z0, z1, painel);
                var mm = 100;
                var zm = (z0 + z1) / 2;
                Ret(x0 + mm, x1 - mm, z0 + mm, zm - mm / 2.0, null, corMarco);
                Ret(x0 + mm, x1 - mm, zm + mm / 2.0, z1 - mm, null, corMarco);
                break;
            case PreenchimentoCelula.RipadoVertical:
            case PreenchimentoCelula.RipadoHorizontal:
            case PreenchimentoCelula.Veneziana:
            {
                if (porta) Ret(x0, x1, z0, z1, CorMaterial(_g.MaterialFolha, CorMarco));
                var largura = n.Preenchimento == PreenchimentoCelula.Veneziana ? 40 : 40;
                var cor = n.Preenchimento == PreenchimentoCelula.Veneziana ? CorMaterial(n.Material ?? _g.MaterialFolha, CorMarco) : ripas;
                for (var i = 0; i < qtd; i++)
                {
                    if (emX)
                    {
                        var x = x0 + (x1 - x0) * (2 * i + 1) / (2.0 * qtd);
                        Ret(x - largura / 2.0, x + largura / 2.0, z0, z1, cor);
                    }
                    else
                    {
                        var z = z0 + (z1 - z0) * (2 * i + 1) / (2.0 * qtd);
                        Ret(x0, x1, z - largura / 2.0, z + largura / 2.0, cor);
                    }
                }
                break;
            }
            case PreenchimentoCelula.Trelica:
            {
                var v = n.DivisoesV > 0 || n.DivisoesH > 0 ? n.DivisoesV : 6;
                var hh = n.DivisoesV > 0 || n.DivisoesH > 0 ? n.DivisoesH : 6;
                for (var i = 1; i <= v; i++) { var x = x0 + (x1 - x0) * i / (v + 1); Ret(x - 10, x + 10, z0, z1, ripas); }
                for (var i = 1; i <= hh; i++) { var z = z0 + (z1 - z0) * i / (hh + 1); Ret(x0, x1, z - 10, z + 10, ripas); }
                break;
            }
            case PreenchimentoCelula.Grade:
            {
                var cor = CorMaterial(n.Material ?? "Aço pintado", CorMarco);
                for (var i = 0; i < qtd; i++) { var x = x0 + (x1 - x0) * (2 * i + 1) / (2.0 * qtd); Ret(x - 10, x + 10, z0, z1, cor); }
                for (var i = 1; i <= n.DivisoesH; i++) { var z = z0 + (z1 - z0) * i / (n.DivisoesH + 1); Ret(x0, x1, z - 10, z + 10, cor); }
                break;
            }
        }
        SimboloCelula(c, n.Abertura);
        if ((c.X1 - c.X0) * _escala > 70 && (c.Z1 - c.Z0) * _escala > 30)
            Rotulo($"{Mm(c.Largura)} × {Mm(c.Altura)}", (c.X0 + c.X1) / 2, c.Z0 + 60 / _escala + (c.Z1 - c.Z0) * 0.06, 10, Brushes.Black);
    }

    private void SimboloCelula(CelulaLayout c, AberturaCelula a)
    {
        var (x0, x1, z0, z1) = (c.X0, c.X1, c.Z0, c.Z1);
        var xm = (x0 + x1) / 2;
        var zm = (z0 + z1) / 2;
        var cor = Brushes.Firebrick;
        void V(double ax, double az, double bx, double bz, double cx, double cz)
        {
            Lin(ax, az, bx, bz, cor, 1, true);
            Lin(bx, bz, cx, cz, cor, 1, true);
        }
        switch (a)
        {
            case AberturaCelula.GiroEsquerda:
            case AberturaCelula.PortaGiroEsquerda:
                V(x1, z1, x0, zm, x1, z0);
                break;
            case AberturaCelula.GiroDireita:
            case AberturaCelula.PortaGiroDireita:
                V(x0, z1, x1, zm, x0, z0);
                break;
            case AberturaCelula.PortaVaivem:
                V(x1, z1, x0, zm, x1, z0);
                Rotulo("vaivém", xm, zm, 10, cor);
                break;
            case AberturaCelula.MaximAr:
                V(x0, z0, xm, z1, x1, z0);
                break;
            case AberturaCelula.Basculante:
                V(x0, z1, xm, z0, x1, z1);
                break;
            case AberturaCelula.OsciloBatente:
                V(x1, z1, x0, zm, x1, z0);
                V(x0, z1, xm, z0, x1, z1);
                break;
            case AberturaCelula.PivoHorizontal:
                Lin(x0, zm, x1, zm, cor, 1, true);
                V(x0, z0, xm, zm, x1, z0);
                break;
            case AberturaCelula.PivoVertical:
            case AberturaCelula.PortaPivotante:
                Lin(xm, z0, xm, z1, cor, 1, true);
                V(x1, z0, xm, zm, x1, z1);
                break;
            case AberturaCelula.Correr:
            case AberturaCelula.PortaCorrer:
            {
                var paraDireita = c.Caminho.Length > 0 && c.Caminho[^1] < (_g.Pai(c.Caminho)?.Filhos.Count ?? 2) / 2.0;
                var (pa, pb) = paraDireita ? (x0 + (x1 - x0) * 0.2, x0 + (x1 - x0) * 0.8) : (x0 + (x1 - x0) * 0.8, x0 + (x1 - x0) * 0.2);
                Lin(pa, zm, pb, zm, cor, 1.4);
                var s = paraDireita ? -1 : 1;
                Lin(pb, zm, pb + s * (x1 - x0) * 0.08, zm + (z1 - z0) * 0.06, cor, 1.4);
                Lin(pb, zm, pb + s * (x1 - x0) * 0.08, zm - (z1 - z0) * 0.06, cor, 1.4);
                break;
            }
        }
    }

    // ================================================================== mouse

    private void CanvasMouseDown(object s, MouseButtonEventArgs e)
    {
        _canvas.Focus();
        var p = e.GetPosition(_canvas);
        var x = MX(p.X);
        var z = MZ(p.Y);
        var div = _layout.DivisoriaEm(x, z, 8 / _escala + _g.Montante / 2);
        if (div != null)
        {
            _arraste = div;
            _arrasteInicio = _g.ParaJson();
            _arrastePonto = p;
            _canvas.CaptureMouse();
            return;
        }
        var cam = _layout.Localizar(x, z);
        if (cam == null)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) _selecao.Clear();
            Atualizar();
            return;
        }
        if (e.ClickCount == 2 && cam.Length > 0) cam = cam.Take(cam.Length - 1).ToArray(); // duplo clique: seleciona o grupo
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            var existente = _selecao.FindIndex(c => c.SequenceEqual(cam));
            if (existente >= 0) _selecao.RemoveAt(existente);
            else _selecao.Add(cam);
        }
        else
        {
            _selecao.Clear();
            _selecao.Add(cam);
        }
        CarregarCelula();
        Desenhar();
    }

    private void CanvasMouseMove(object s, MouseEventArgs e)
    {
        var p = e.GetPosition(_canvas);
        if (_arraste != null && _arrasteInicio != null && e.LeftButton == MouseButtonState.Pressed)
        {
            var delta = _arraste.Vertical ? (p.X - _arrastePonto.X) / _escala : -(p.Y - _arrastePonto.Y) / _escala;
            _g = GradeEsquadria.DeJson(_arrasteInicio);
            _g.MoverDivisoria(_arraste.Grupo, _arraste.Indice, delta);
            _layout = LayoutGrade.Calcular(_g);
            Desenhar();
            return;
        }
        var div = _layout.DivisoriaEm(MX(p.X), MZ(p.Y), 8 / Math.Max(1e-6, _escala) + _g.Montante / 2);
        _canvas.Cursor = div == null ? Cursors.Arrow : div.Vertical ? Cursors.SizeWE : Cursors.SizeNS;
    }

    private void CanvasMouseUp(object s, MouseButtonEventArgs e)
    {
        if (_arraste == null || _arrasteInicio == null) return;
        _canvas.ReleaseMouseCapture();
        if (_g.ParaJson() != _arrasteInicio)
        {
            _desfazer.Add(_arrasteInicio);
            _refazer.Clear();
        }
        _arraste = null;
        _arrasteInicio = null;
        Atualizar();
    }

    // ================================================================== validação e prévia

    private void AtualizarPrevia(bool avisarOk = false)
    {
        var (erros, avisos) = ValidadorGrade.Validar(_g);
        if (erros.Count > 0)
        {
            _mensagens.Foreground = Brushes.Firebrick;
            _mensagens.Text = "Corrija antes de gerar:\n• " + string.Join("\n• ", erros.Take(12)) + (erros.Count > 12 ? $"\n(+{erros.Count - 12})" : "");
            return;
        }
        try
        {
            var r = CatalogoVetra.Finalizar(ConstrutorGrade.ParaReceita(_g));
            var problemas = Core.Validacao.ValidadorReceita.Validar(r);
            _previa.Source = PreVisualizacao.Criar(Miniatura.Gerar(r), 320, 180);
            if (problemas.Count > 0)
            {
                _mensagens.Foreground = Brushes.Firebrick;
                _mensagens.Text = "A família ficaria inválida:\n• " + string.Join("\n• ", problemas.Take(8));
                return;
            }
            _mensagens.Foreground = avisos.Count > 0 ? Brushes.DarkGoldenrod : Brushes.SeaGreen;
            _mensagens.Text = (avisos.Count > 0 ? "Avisos:\n• " + string.Join("\n• ", avisos) + "\n" : "") +
                              $"Pronta para gerar: {r.Formas.Count} formas, {r.Planos.Count} planos, {r.Tipos.Count} tipo(s).";
        }
        catch (Exception ex)
        {
            _mensagens.Foreground = Brushes.Firebrick;
            _mensagens.Text = ex.Message;
        }
        if (avisarOk) _status.Text = "";
    }

    private void Concluir()
    {
        LerGerais();
        var (erros, _) = ValidadorGrade.Validar(_g);
        if (erros.Count > 0)
        {
            AtualizarPrevia();
            MessageBox.Show(this, "A esquadria tem problemas:\n\n• " + string.Join("\n• ", erros.Take(15)), "Vetra", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var spec = EspecificacaoFamilia.DeGrade(_g);
            var (_, problemas) = spec.AplicarEValidar();
            if (problemas.Count > 0)
            {
                MessageBox.Show(this, "A família ficaria inválida:\n\n• " + string.Join("\n• ", problemas.Take(15)), "Vetra", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Resultado = spec;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Vetra", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ================================================================== biblioteca e arquivos

    private void AbrirModelo()
    {
        if (_modelos.SelectedItem is ItemModelo m) Substituir(m.Grade.Copiar());
    }

    private void SalvarBiblioteca()
    {
        LerGerais();
        try
        {
            var caminho = _biblioteca.Salvar(_g);
            PreencherModelos();
            Avisar($"Salvo na biblioteca: {caminho}", false);
        }
        catch (Exception ex) { Avisar(ex.Message); }
    }

    private void ExcluirBiblioteca()
    {
        if (_modelos.SelectedItem is not ItemModelo { Caminho: { } caminho } m)
        {
            Avisar("Escolha em \"Começar de\" um modelo da biblioteca (marcado com ★).");
            return;
        }
        if (MessageBox.Show(this, $"Excluir '{m.Grade.Nome}' da biblioteca?", "Vetra", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _biblioteca.Excluir(caminho);
            PreencherModelos();
            Avisar("Modelo excluído da biblioteca.", false);
        }
        catch (Exception ex) { Avisar(ex.Message); }
    }

    private void ImportarArquivo()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Esquadria Vetra (*.vetra.json)|*.vetra.json|JSON (*.json)|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try { Substituir(BibliotecaGrades.Abrir(dlg.FileName)); }
        catch (Exception ex) { Avisar("Não foi possível abrir: " + ex.Message); }
    }

    private void ExportarArquivo()
    {
        LerGerais();
        var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "Esquadria Vetra (*.vetra.json)|*.vetra.json", FileName = BibliotecaGrades.NomeArquivo(_g.Nome) + BibliotecaGrades.Extensao };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dlg.FileName, _g.ParaJson());
            Avisar("Exportado: " + dlg.FileName, false);
        }
        catch (Exception ex) { Avisar(ex.Message); }
    }

    // ================================================================== utilitários

    private void Avisar(string texto, bool erro = true)
    {
        _status.Foreground = erro ? Brushes.Firebrick : Brushes.SeaGreen;
        _status.Text = texto;
    }

    private string Mm(double mm) => (mm / _cfg.FatorUnidade).ToString("0.##", CultureInfo.InvariantCulture);

    private double LerMm(string texto, double? atual = null)
    {
        var t = texto.Trim().Replace(',', '.');
        if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return v * _cfg.FatorUnidade;
        if (atual.HasValue) return atual.Value;
        throw new InvalidDataException($"Valor inválido: '{texto}'.");
    }

    private static int Inteiro(TextBox t) => int.TryParse(t.Text.Trim(), out var v) ? Math.Max(0, v) : 0;

    private static void Confirmar(TextBox t, Action acao)
    {
        t.LostFocus += (_, _) => acao();
        t.KeyDown += (_, e) => { if (e.Key == Key.Enter) acao(); };
    }

    private static ComboBox Combo(IEnumerable<string> itens)
    {
        var c = new ComboBox { MinWidth = 150 };
        foreach (var i in itens) c.Items.Add(i);
        c.SelectedIndex = 0;
        return c;
    }

    private static ComboBox Material(bool comum = false)
    {
        var c = new ComboBox { IsEditable = true, MinWidth = 150 };
        if (comum) c.Items.Add("(material comum)");
        foreach (var m in MateriaisSugeridos) c.Items.Add(m);
        return c;
    }

    private static TextBox Numero(double largura = 80) => new() { Width = largura };

    private static UIElement Linha(string rotulo, UIElement e)
    {
        var p = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var t = new TextBlock { Text = rotulo, Width = 130, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(t, Dock.Left);
        p.Children.Add(t);
        p.Children.Add(e);
        return p;
    }

    private static UIElement Grupo(string titulo, params UIElement[] itens)
    {
        var sp = new StackPanel { Margin = new Thickness(4) };
        foreach (var i in itens) sp.Children.Add(i);
        return new GroupBox { Header = titulo, Content = sp, Margin = new Thickness(0, 0, 0, 6) };
    }

    private static Button Botao(string texto, RoutedEventHandler acao, bool destaque = false)
    {
        var b = new Button { Content = texto, Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(10, 3, 10, 3) };
        if (destaque) { b.FontWeight = FontWeights.SemiBold; b.IsDefault = true; }
        b.Click += acao;
        return b;
    }
}
