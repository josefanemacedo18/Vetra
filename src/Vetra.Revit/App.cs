using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace Vetra.Revit;

/// <summary>Aplicativo Vetra: cria a aba "Vetra" na faixa de opções do Revit.</summary>
public sealed class App : IExternalApplication
{
    public const string Aba = "Vetra";

    public Result OnStartup(UIControlledApplication app)
    {
        try
        {
            app.CreateRibbonTab(Aba);
        }
        catch
        {
            // aba já existe
        }
        var asm = Assembly.GetExecutingAssembly().Location;

        var gerar = app.CreateRibbonPanel(Aba, "Gerar");
        Adicionar(gerar, asm, "Porta", "Porta", typeof(Comandos.CmdPorta), Icones.Tipo.Porta,
            "Gera portas paramétricas: giro, vaivém, pivotante, correr, embutida, sanfonada, vidro, garagem, giratória, automática, elevador, segurança, portões e técnica.");
        Adicionar(gerar, asm, "Janela", "Janela", typeof(Comandos.CmdJanela), Icones.Tipo.Janela,
            "Gera janelas paramétricas: fixa, correr, guilhotina, giro, maxim-ar, basculante, vitrô, pivotante, oscilo-batente, veneziana, canto, piso a teto, formas especiais e segurança.");
        Adicionar(gerar, asm, "Claraboia", "Claraboia", typeof(Comandos.CmdClaraboia), Icones.Tipo.Claraboia,
            "Gera claraboias paramétricas (baseadas em face): fixa, basculante, de abrir, modular, linear, lanternas, domos, pirâmides, shed, tubular e de piso.");
        Adicionar(gerar, asm, "Cortina", "Parede\ncortina", typeof(Comandos.CmdCortina), Icones.Tipo.Cortina,
            "Gera painéis, janelas e portas para parede cortina.");

        Adicionar(gerar, asm, "GuardaCorpo", "Guarda-\ncorpo", typeof(Comandos.CmdGuardaCorpo), Icones.Tipo.GuardaCorpo,
            "Guarda-corpos e corrimãos paramétricos: vidro (perfil U, spigots, fixação lateral, montantes, escada, curvo), barras, cabos, tela, chapa, ripado, balaústres, ferro forjado, mureta e corrimão duplo.");

        var criar = app.CreateRibbonPanel(Aba, "Criar");
        Adicionar(criar, asm, "Criador", "Criar\nesquadria", typeof(Comandos.CmdCriador), Icones.Tipo.Criador,
            "Criador de esquadrias: desenhe sua própria porta, janela ou painel dividindo células e escolhendo abertura, preenchimento e material de cada uma.");
        Adicionar(criar, asm, "EsquadriaCortina", "Esquadria\nna cortina", typeof(Comandos.CmdEsquadriaCortina), Icones.Tipo.CortinaEsquadria,
            "Selecione painéis de uma parede cortina e troque-os por portas, janelas ou painéis Vetra, com os materiais da cortina.");
        Adicionar(criar, asm, "RestaurarPainel", "Restaurar\npainel", typeof(Comandos.CmdRestaurarPainel), Icones.Tipo.Restaurar,
            "Volta esquadrias aplicadas na parede cortina para o painel original.");

        var vaos = app.CreateRibbonPanel(Aba, "Vãos");
        Adicionar(vaos, asm, "VaoParede", "Vão na\nparede", typeof(Comandos.CmdVaoParede), Icones.Tipo.Vao,
            "Cria tipos de PAREDE CORTINA que recortam a parede (como o tipo \"Abertura\"): o recorte puro \"Vetra Vão - Recorte\" (use Formato do vão para arcos, óculo e polígonos) " +
            "e vãos retangulares com requadro, peitoril, soleira, guarnições, derrame, nicho, passa-prato, cobogó, brise, grade, veneziana ou vidro fixo. Desenhe com a ferramenta Parede.");
        Adicionar(vaos, asm, "FormatoVao", "Formato\ndo vão", typeof(Comandos.CmdFormatoVao), Icones.Tipo.Vao,
            "Selecione vãos (paredes cortina embutidas) e dê o formato: arco pleno, abatido, ogival, três centros, meia-lua, óculo, topo inclinado, empena, " +
            "trapézio, losango, hexágono, octógono ou cantos arredondados. O recorte na parede acompanha o contorno.");
        Adicionar(vaos, asm, "Vaos", "Vãos de\ninstalação", typeof(Comandos.CmdVaos), Icones.Tipo.Shaft,
            "Passagens de duto e tubulação, vãos em laje, forro e telhado, vão de ar-condicionado, portinholas e caixas embutidas.");
        Adicionar(vaos, asm, "Shaft", "Shaft", typeof(Comandos.CmdShaft), Icones.Tipo.Shaft,
            "Cria um shaft nativo (retangular ou circular) atravessando lajes, forros e telhados entre dois níveis.");

        var catalogo = app.CreateRibbonPanel(Aba, "Catálogo");
        Adicionar(catalogo, asm, "Biblioteca", "Biblioteca", typeof(Comandos.CmdBiblioteca), Icones.Tipo.Biblioteca,
            "Todos os modelos do catálogo Vetra em uma única janela, com busca.");
        Adicionar(catalogo, asm, "CatalogoCompleto", "Gerar\ncatálogo", typeof(Comandos.CmdCatalogoCompleto), Icones.Tipo.Catalogo,
            "Gera todas as famílias do catálogo com os tipos padrão em uma pasta.");
        Adicionar(catalogo, asm, "DeArquivo", "De arquivo\nJSON", typeof(Comandos.CmdDeArquivo), Icones.Tipo.Arquivo,
            "Gera famílias a partir de especificações JSON (uma ou várias).");

        var ferramentas = app.CreateRibbonPanel(Aba, "Ferramentas");
        Adicionar(ferramentas, asm, "Editar", "Editar\nfamília", typeof(Comandos.CmdEditar), Icones.Tipo.Editar,
            "Selecione uma esquadria Vetra no projeto: reabre a especificação, permite alterar e regenera a família no lugar.");
        Adicionar(ferramentas, asm, "Validar", "Validar\nfamília", typeof(Comandos.CmdValidar), Icones.Tipo.Validar,
            "Testa todos os tipos da família selecionada (flexão) e confere a especificação.");
        Adicionar(ferramentas, asm, "Relatorio", "Relatório\nde tipos", typeof(Comandos.CmdRelatorio), Icones.Tipo.Relatorio,
            "Lista todas as famílias e tipos Vetra do projeto (CSV).");
        Adicionar(ferramentas, asm, "Atualizar", "Atualizar\nfamílias", typeof(Comandos.CmdAtualizarFamilias), Icones.Tipo.Restaurar,
            "Regenera todas as famílias Vetra do projeto com a versão instalada (a partir da especificação gravada em cada uma) e recarrega no lugar.");
        Adicionar(ferramentas, asm, "Numerar", "Numerar", typeof(Comandos.CmdNumerar), Icones.Tipo.Relatorio,
            "Numera as marcas de portas e janelas: sequência única (P01, J01), por pavimento (P1.01) ou por tipo (P1, J1).");
        Adicionar(ferramentas, asm, "Tabelas", "Tabelas", typeof(Comandos.CmdTabelas), Icones.Tipo.Tabelas,
            "Cria quadros de portas, janelas/claraboias, vãos e painéis com os parâmetros Vetra (abertura, folhas, materiais, fogo, acústica, classificação).");

        var config = app.CreateRibbonPanel(Aba, "Configuração");
        Adicionar(config, asm, "Configurar", "Configurar", typeof(Comandos.CmdConfigurar), Icones.Tipo.Configurar,
            "Pastas de templates e de saída, templates específicos e opções de geração.");
        Adicionar(config, asm, "Sobre", "Sobre", typeof(Comandos.CmdSobre), Icones.Tipo.Sobre, "Versão e informações do Vetra.");
        // monta o catálogo em segundo plano para a primeira janela abrir sem espera
        System.Threading.Tasks.Task.Run(() =>
        {
            try { Vetra.Core.Catalogo.CatalogoVetra.Preparar(); } catch { /* erros aparecem ao abrir o gerador */ }
        });
        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication app) => Result.Succeeded;

    private static void Adicionar(RibbonPanel painel, string asm, string nome, string texto, Type comando, Icones.Tipo icone, string dica)
    {
        var dados = new PushButtonData("Vetra" + nome, texto, asm, comando.FullName)
        {
            ToolTip = dica,
            LargeImage = Icones.Criar(icone, 32),
            Image = Icones.Criar(icone, 16),
        };
        painel.AddItem(dados);
    }
}

/// <summary>Ícones vetoriais desenhados em tempo de execução (sem arquivos de imagem).</summary>
public static class Icones
{
    public enum Tipo { Porta, Janela, Claraboia, Cortina, Biblioteca, Catalogo, Arquivo, Editar, Validar, Relatorio, Configurar, Sobre, Vao, Shaft, Tabelas, GuardaCorpo, Criador, CortinaEsquadria, Restaurar }

    public static BitmapSource Criar(Tipo tipo, int tamanho)
    {
        var dv = new DrawingVisual();
        var s = tamanho / 32.0;
        var azul = new SolidColorBrush(Color.FromRgb(31, 78, 121));
        var vidro = new SolidColorBrush(Color.FromRgb(160, 205, 235));
        var caneta = new Pen(azul, Math.Max(1, 2 * s));
        var fina = new Pen(azul, Math.Max(0.8, 1.2 * s));
        using (var dc = dv.RenderOpen())
        {
            Rect R(double x, double y, double w, double h) => new(x * s, y * s, w * s, h * s);
            Point P(double x, double y) => new(x * s, y * s);
            switch (tipo)
            {
                case Tipo.Porta:
                    dc.DrawRectangle(null, caneta, R(8, 3, 16, 27));
                    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(214, 178, 132)), fina, R(10, 5, 12, 25));
                    dc.DrawEllipse(azul, null, P(19, 18), 1.4 * s, 1.4 * s);
                    break;
                case Tipo.Janela:
                    dc.DrawRectangle(vidro, caneta, R(4, 5, 24, 22));
                    dc.DrawLine(caneta, P(16, 5), P(16, 27));
                    dc.DrawLine(caneta, P(4, 16), P(28, 16));
                    break;
                case Tipo.Claraboia:
                {
                    var g = new StreamGeometry();
                    using (var c = g.Open())
                    {
                        c.BeginFigure(P(3, 24), true, true);
                        c.LineTo(P(29, 24), true, false);
                        c.LineTo(P(23, 10), true, false);
                        c.LineTo(P(9, 10), true, false);
                    }
                    dc.DrawGeometry(vidro, caneta, g);
                    dc.DrawLine(fina, P(16, 10), P(16, 24));
                    dc.DrawLine(caneta, P(1, 28), P(31, 28));
                    break;
                }
                case Tipo.Cortina:
                    dc.DrawRectangle(vidro, caneta, R(3, 3, 26, 26));
                    foreach (var x in new[] { 11.7, 20.3 }) dc.DrawLine(caneta, P(x, 3), P(x, 29));
                    foreach (var y in new[] { 11.7, 20.3 }) dc.DrawLine(caneta, P(3, y), P(29, y));
                    break;
                case Tipo.Biblioteca:
                    for (var i = 0; i < 3; i++) dc.DrawRectangle(i == 1 ? vidro : null, caneta, R(4 + i * 8, 6, 7, 22));
                    break;
                case Tipo.Catalogo:
                    for (var i = 0; i < 3; i++)
                    for (var j = 0; j < 3; j++) dc.DrawRectangle((i + j) % 2 == 0 ? vidro : null, fina, R(4 + i * 8.5, 4 + j * 8.5, 7, 7));
                    break;
                case Tipo.Arquivo:
                    dc.DrawRectangle(null, caneta, R(7, 3, 18, 26));
                    dc.DrawLine(fina, P(11, 11), P(21, 11));
                    dc.DrawLine(fina, P(11, 16), P(21, 16));
                    dc.DrawLine(fina, P(11, 21), P(18, 21));
                    break;
                case Tipo.Editar:
                    dc.DrawRectangle(vidro, fina, R(4, 8, 18, 20));
                    dc.DrawLine(new Pen(azul, 3 * s), P(14, 22), P(28, 6));
                    break;
                case Tipo.Validar:
                    dc.DrawEllipse(null, caneta, P(16, 16), 13 * s, 13 * s);
                    dc.DrawLine(new Pen(Brushes.SeaGreen, 3 * s), P(9, 16), P(14, 22));
                    dc.DrawLine(new Pen(Brushes.SeaGreen, 3 * s), P(14, 22), P(24, 10));
                    break;
                case Tipo.Relatorio:
                    dc.DrawRectangle(null, caneta, R(5, 4, 22, 25));
                    for (var i = 0; i < 4; i++) dc.DrawLine(fina, P(9, 10 + i * 5), P(23, 10 + i * 5));
                    break;
                case Tipo.Vao:
                {
                    var tr = new Pen(azul, Math.Max(1, 2 * s)) { DashStyle = DashStyles.Dash };
                    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(225, 220, 212)), null, R(3, 3, 26, 26));
                    dc.DrawRectangle(Brushes.White, tr, R(10, 9, 12, 20));
                    break;
                }
                case Tipo.Shaft:
                    for (var i = 0; i < 3; i++) dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(225, 220, 212)), fina, R(3, 5 + i * 9, 26, 3));
                    dc.DrawRectangle(Brushes.White, caneta, R(12, 3, 8, 27));
                    break;
                case Tipo.Tabelas:
                    dc.DrawRectangle(null, caneta, R(4, 5, 24, 22));
                    for (var i = 1; i < 4; i++) dc.DrawLine(fina, P(4, 5 + i * 5.5), P(28, 5 + i * 5.5));
                    dc.DrawLine(fina, P(13, 5), P(13, 27));
                    break;
                case Tipo.GuardaCorpo:
                    dc.DrawLine(new Pen(azul, 3 * s), P(3, 8), P(29, 8));
                    dc.DrawRectangle(vidro, fina, R(5, 10, 22, 16));
                    foreach (var x in new[] { 4.0, 28.0 }) dc.DrawLine(caneta, P(x, 8), P(x, 29));
                    dc.DrawLine(caneta, P(1, 29), P(31, 29));
                    break;
                case Tipo.Criador:
                    dc.DrawRectangle(vidro, caneta, R(3, 3, 22, 26));
                    dc.DrawLine(caneta, P(13, 3), P(13, 29));
                    dc.DrawLine(caneta, P(13, 14), P(25, 14));
                    dc.DrawLine(new Pen(Brushes.DarkOrange, 3 * s), P(18, 26), P(30, 10));
                    break;
                case Tipo.CortinaEsquadria:
                    dc.DrawRectangle(vidro, caneta, R(3, 3, 26, 26));
                    foreach (var x in new[] { 11.7, 20.3 }) dc.DrawLine(caneta, P(x, 3), P(x, 29));
                    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(214, 178, 132)), caneta, R(11.7, 11, 8.6, 18));
                    break;
                case Tipo.Restaurar:
                    dc.DrawRectangle(vidro, caneta, R(5, 5, 22, 22));
                    dc.DrawLine(new Pen(Brushes.SeaGreen, 3 * s), P(10, 16), P(22, 16));
                    dc.DrawLine(new Pen(Brushes.SeaGreen, 3 * s), P(10, 16), P(15, 11));
                    dc.DrawLine(new Pen(Brushes.SeaGreen, 3 * s), P(10, 16), P(15, 21));
                    break;
                case Tipo.Configurar:
                    dc.DrawEllipse(null, new Pen(azul, 3 * s), P(16, 16), 8 * s, 8 * s);
                    for (var i = 0; i < 8; i++)
                    {
                        var a = i * Math.PI / 4;
                        dc.DrawLine(new Pen(azul, 3 * s), P(16 + 9 * Math.Cos(a), 16 + 9 * Math.Sin(a)), P(16 + 13 * Math.Cos(a), 16 + 13 * Math.Sin(a)));
                    }
                    break;
                default:
                    dc.DrawEllipse(null, caneta, P(16, 16), 13 * s, 13 * s);
                    dc.DrawLine(new Pen(azul, 3 * s), P(16, 14), P(16, 24));
                    dc.DrawEllipse(azul, null, P(16, 9), 1.8 * s, 1.8 * s);
                    break;
            }
        }
        var bmp = new RenderTargetBitmap(tamanho, tamanho, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }
}
