using Vetra.Core.Catalogo;
using Vetra.Core.Esquadrias;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;
using static Vetra.Core.Esquadrias.G;

namespace Vetra.Core.Tests;

public class GradeTests
{
    private static List<string> ValidarReceita(GradeEsquadria g)
    {
        var r = CatalogoVetra.Finalizar(ConstrutorGrade.ParaReceita(g));
        var erros = ValidadorReceita.Validar(r);
        // a versão simplificada (a que vai para o Revit) também precisa ser válida
        if (erros.Count == 0) erros.AddRange(ValidadorReceita.Validar(Vetra.Core.Construcao.Simplificador.Simplificar(r)).Select(e => "simplificada: " + e));
        return erros;
    }

    [Fact]
    public void ModelosProntosSaoValidosEFazemIdaEVoltaEmJson()
    {
        foreach (var (id, g, _) in ModelosGrade.Modelos)
        {
            var (erros, _) = ValidadorGrade.Validar(g);
            Assert.True(erros.Count == 0, $"{id}: {string.Join(" | ", erros)}");
            var copia = GradeEsquadria.DeJson(g.ParaJson());
            Assert.Equal(g.ParaJson(), copia.ParaJson());
            var spec = EspecificacaoFamilia.DeJson(EspecificacaoFamilia.DeGrade(g).ParaJson());
            var (r, problemas) = spec.AplicarEValidar();
            Assert.True(problemas.Count == 0, $"{id}: {string.Join(" | ", problemas)}");
            Assert.Equal(g.Nome, r.Nome);
        }
    }

    [Fact]
    public void DividirMesclarERemoverMantemAArvoreCoerente()
    {
        var g = new GradeEsquadria { Largura = 1800, Altura = 1200, Raiz = C() };
        g.Dividir(Array.Empty<int>(), DivisaoGrade.Colunas, 2);
        Assert.Equal(2, g.Raiz.Filhos.Count);
        g.Dividir(new[] { 1 }, DivisaoGrade.Colunas, 2); // mesma direção: vira irmã
        Assert.Equal(3, g.Raiz.Filhos.Count);
        g.Dividir(new[] { 0 }, DivisaoGrade.Linhas, 2); // outra direção: vira grupo
        Assert.Equal(DivisaoGrade.Linhas, g.Raiz.Filhos[0].Divisao);
        Assert.Equal(4, g.Raiz.Celulas().Count());
        g.Remover(new[] { 0, 1 });
        Assert.True(g.Raiz.Filhos[0].EhCelula);
        g.Mesclar(new[] { 2 });
        Assert.True(g.Raiz.EhCelula);
        Assert.Empty(ValidadorGrade.Validar(g).Erros);
    }

    [Fact]
    public void MoverDivisoriaEFixarMedidaPreservamOTotal()
    {
        var g = new GradeEsquadria { Largura = 2000, Altura = 1200, Raiz = Colunas(C(), C(), C()) };
        var antes = LayoutGrade.Calcular(g);
        var total = antes.Celulas.Sum(c => c.Largura);
        g.MoverDivisoria(Array.Empty<int>(), 0, 200);
        var depois = LayoutGrade.Calcular(g);
        Assert.Equal(total, depois.Celulas.Sum(c => c.Largura), 3);
        Assert.True(depois.Celulas[0].Largura > antes.Celulas[0].Largura + 150);
        g.FixarMedida(new[] { 1 }, 500);
        var fixo = LayoutGrade.Calcular(g);
        Assert.Equal(500, fixo.Celulas[1].Largura, 3);
        Assert.Equal(total, fixo.Celulas.Sum(c => c.Largura), 3);
        Assert.Empty(ValidarReceita(g));
    }

    [Fact]
    public void LayoutNumericoConfereComAReceitaGerada()
    {
        var g = ModelosGrade.Grade("GRD-JAN-01")!;
        var r = CatalogoVetra.Finalizar(ConstrutorGrade.ParaReceita(g));
        var a = AvaliacaoReceita.Avaliar(r);
        var layout = LayoutGrade.Calcular(g);
        // a medida fixa vira parâmetro e as células proporcionais repartem o restante
        Assert.Equal(500, a.Numero("Medida_1"), 3);
        Assert.Equal(500, layout.Celulas.Single(c => c.No.Abertura == AberturaCelula.MaximAr).Altura, 3);
    }

    [Fact]
    public void CorrerLigaFolhasNosTrilhos()
    {
        var g = new GradeEsquadria { Largura = 2400, Altura = 1200, Raiz = Colunas(C(), C(), C(), C()) };
        g.AlternarCorrer(new[] { 0 });
        Assert.True(g.Raiz.Correr);
        Assert.Equal(new[] { AberturaCelula.Fixo, AberturaCelula.Correr, AberturaCelula.Correr, AberturaCelula.Fixo }, g.Raiz.Filhos.Select(f => f.Abertura));
        Assert.Empty(ValidarReceita(g));
        Assert.True(g.ProfundidadeEfetiva() >= 2 * g.PerfilProfundidade);
    }

    [Theory]
    [InlineData("porta no alto")]
    [InlineData("porta em janela")]
    [InlineData("correr solto")]
    [InlineData("arco na cortina")]
    [InlineData("painel na parede")]
    [InlineData("medidas que não cabem")]
    public void ValidadorApontaErrosDeMontagem(string caso)
    {
        var g = caso switch
        {
            "porta no alto" => new GradeEsquadria { Tipo = TipoEsquadria.Porta, Largura = 1000, Altura = 2400, Raiz = Linhas(C(), C(AberturaCelula.PortaGiroEsquerda)) },
            "porta em janela" => new GradeEsquadria { Raiz = C(AberturaCelula.PortaGiroEsquerda) },
            "correr solto" => new GradeEsquadria { Raiz = Colunas(C(AberturaCelula.Correr), C()) },
            "arco na cortina" => new GradeEsquadria { Hospedagem = HospedagemEsquadria.Cortina, Topo = TopoGrade.ArcoPleno },
            "painel na parede" => new GradeEsquadria { Tipo = TipoEsquadria.Painel },
            _ => new GradeEsquadria { Largura = 1000, Raiz = Colunas(C().Mm(600), C().Mm(600)) },
        };
        Assert.NotEmpty(ValidadorGrade.Validar(g).Erros);
    }

    /// <summary>
    /// Qualquer design que o validador do criador aceita precisa virar uma família válida (fórmulas, cotas e perfis em todos os tipos).
    /// </summary>
    [Fact]
    public void GradesAleatoriasAceitasGeramFamiliasValidas()
    {
        var rnd = new Random(1234);
        var aceitas = 0;
        var falhas = new List<string>();
        for (var k = 0; k < 400; k++)
        {
            var g = Aleatoria(rnd);
            if (ValidadorGrade.Validar(g).Erros.Count > 0) continue;
            aceitas++;
            try
            {
                var problemas = ValidarReceita(g);
                if (problemas.Count > 0) falhas.Add($"#{k}: {problemas[0]}\n{g.ParaJson()}");
            }
            catch (Exception ex)
            {
                falhas.Add($"#{k}: {ex.Message}\n{g.ParaJson()}");
            }
        }
        Assert.True(aceitas >= 100, $"Poucas grades aceitas ({aceitas}).");
        Assert.True(falhas.Count == 0, string.Join("\n\n", falhas.Take(3)));
    }

    private static GradeEsquadria Aleatoria(Random rnd)
    {
        var tipo = rnd.Next(3) switch { 0 => TipoEsquadria.Porta, 1 => TipoEsquadria.Painel, _ => TipoEsquadria.Janela };
        var g = new GradeEsquadria
        {
            Tipo = tipo,
            Hospedagem = tipo == TipoEsquadria.Painel || rnd.Next(4) == 0 ? HospedagemEsquadria.Cortina : HospedagemEsquadria.Parede,
            Largura = 600 + rnd.Next(0, 30) * 100,
            Altura = tipo == TipoEsquadria.Porta ? 2100 + rnd.Next(0, 10) * 100 : 600 + rnd.Next(0, 20) * 100,
            Montante = 30 + rnd.Next(0, 4) * 10,
            Marco = 40 + rnd.Next(0, 3) * 10,
        };
        if (!g.EmCortina && rnd.Next(5) == 0)
        {
            g.Topo = rnd.Next(2) == 0 ? TopoGrade.ArcoPleno : TopoGrade.ArcoAbatido;
            g.Altura += g.Largura / 2;
            g.Flecha = Math.Min(g.Largura / 3, 400);
            if (g.Topo == TopoGrade.ArcoPleno) g.RaiosTopo = new[] { 0, 1, 2, 3, 5 }[rnd.Next(5)];
        }
        var preench = Enum.GetValues<PreenchimentoCelula>();
        var janelas = new[] { AberturaCelula.Fixo, AberturaCelula.GiroEsquerda, AberturaCelula.GiroDireita, AberturaCelula.MaximAr, AberturaCelula.Basculante,
            AberturaCelula.PivoHorizontal, AberturaCelula.PivoVertical, AberturaCelula.OsciloBatente };
        NoGrade Celula(bool podePorta)
        {
            var c = C(AberturaCelula.Fixo, preench[rnd.Next(preench.Length)]);
            if (tipo == TipoEsquadria.Janela) c.Abertura = janelas[rnd.Next(janelas.Length)];
            if (podePorta) c.Abertura = new[] { AberturaCelula.PortaGiroEsquerda, AberturaCelula.PortaGiroDireita, AberturaCelula.PortaVaivem, AberturaCelula.PortaPivotante }[rnd.Next(4)];
            if (rnd.Next(3) == 0) c.Fundo = (FundoCelula)rnd.Next(3);
            if (c.Preenchimento is PreenchimentoCelula.Vidro or PreenchimentoCelula.Trelica) c = c.Div(rnd.Next(0, 3), rnd.Next(0, 3));
            if (rnd.Next(4) == 0) c.Material = "Vidro canelado";
            return c;
        }
        NoGrade No(int nivel, bool base_)
        {
            if (nivel >= 3 || rnd.Next(3) == 0) return Celula(tipo == TipoEsquadria.Porta && base_);
            var colunas = rnd.Next(2) == 0;
            var n = 2 + rnd.Next(2);
            var filhos = new List<NoGrade>();
            for (var i = 0; i < n; i++)
            {
                var f = No(nivel + 1, base_ && (colunas || i == 0));
                if (rnd.Next(4) == 0) f.Medida = 300 + rnd.Next(0, 5) * 50;
                else f.Peso = 1 + rnd.Next(3);
                filhos.Add(f);
            }
            var no = colunas ? Colunas(filhos.ToArray()) : Linhas(filhos.ToArray());
            GradeEsquadria.Normalizar(no);
            if (colunas && tipo != TipoEsquadria.Painel && rnd.Next(5) == 0 && filhos.All(f => f.EhCelula))
            {
                no.Correr = true;
                var movel = tipo == TipoEsquadria.Porta ? AberturaCelula.PortaCorrer : AberturaCelula.Correr;
                foreach (var f in filhos) { f.Abertura = movel; f.Medida = null; }
            }
            return no;
        }
        g.Raiz = No(0, true);
        if (rnd.Next(3) == 0) g.Tamanhos.Add(new TamanhoGrade { Largura = g.Largura + 300, Altura = g.Altura + 100 });
        return g;
    }

    [Fact]
    public void BibliotecaSalvaListaEExclui()
    {
        var pasta = Path.Combine(Path.GetTempPath(), "vetra-bib-" + Guid.NewGuid().ToString("N"));
        try
        {
            var b = new BibliotecaGrades(pasta);
            var g = ModelosGrade.Grade("GRD-POR-02")!;
            g.Nome = "Porta da recepção: modelo A";
            var caminho = b.Salvar(g);
            var itens = b.Listar();
            Assert.Single(itens);
            Assert.Equal(g.Nome, itens[0].Nome);
            Assert.Equal(g.ParaJson(), BibliotecaGrades.Abrir(caminho).ParaJson());
            Assert.Throws<InvalidOperationException>(() => b.Excluir(Path.Combine(Path.GetTempPath(), "outro.txt")));
            b.Excluir(caminho);
            Assert.Empty(b.Listar());
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, true);
        }
    }

    [Fact]
    public void FamiliasDeCortinaTemMateriaisDeInstanciaEPainelOriginal()
    {
        foreach (var r in CatalogoVetra.Todas().Where(r => r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina && r.Categoria != CategoriaVetra.Vao))
        {
            Assert.True(r.Parametro(Cortina.ParametroPainelOriginal) is { Instancia: true }, r.Id);
            Assert.All(r.Parametros.Where(p => p.Tipo == TipoParametro.Material), p => Assert.True(p.Instancia, $"{r.Id}: {p.Nome}"));
        }
        Assert.Equal(CategoriaVetra.Porta, CatalogoVetra.Criar("GRD-COR-02").Categoria);
        Assert.Equal(ModeloFamilia.PortaCortina, CatalogoVetra.Criar("GRD-COR-02").Modelo);
        Assert.Equal(CategoriaVetra.Janela, CatalogoVetra.Criar("GRD-COR-01").Categoria);
        Assert.Equal(CategoriaVetra.Cortina, CatalogoVetra.Criar("GRD-DIV-01").Categoria);
    }

    [Fact]
    public void GuardaCorposAtendemAlturaEVaoPadrao()
    {
        var gcs = CatalogoVetra.Todas().Where(r => r.Categoria == CategoriaVetra.GuardaCorpo).ToList();
        Assert.True(gcs.Count >= 17);
        foreach (var r in gcs)
        {
            Assert.True(r.Parametro("Comprimento") is { Instancia: true }, r.Id);
            var a = AvaliacaoReceita.Avaliar(r);
            if (r.Id != "GC-COR") Assert.True(a.Numero("Atende_Altura_Minima") == 1, r.Id);
            if (r.Parametro("Atende_Espacamento") != null) Assert.True(a.Numero("Atende_Espacamento") == 1, r.Id);
        }
        // a quantidade de barras acompanha o comprimento
        var barras = CatalogoVetra.Criar("GC-BAR-V");
        var curto = AvaliacaoReceita.Avaliar(barras, new TipoFamilia { Nome = "x", Valores = { ["Comprimento"] = 1200 } });
        var longo = AvaliacaoReceita.Avaliar(barras, new TipoFamilia { Nome = "y", Valores = { ["Comprimento"] = 6000 } });
        Assert.True(longo.Numero("Barras") > 4 * curto.Numero("Barras"));
    }

    [Fact]
    public void ChecagemDeTamanhoDaCortinaRecusaPaineisPequenos()
    {
        var r = CatalogoVetra.Criar("GRD-COR-01");
        Assert.Null(Cortina.ProblemaNoTamanho(r, 1500, 2000));
        Assert.NotNull(Cortina.ProblemaNoTamanho(r, 1500, 600));
        Assert.Null(Cortina.ProblemaNoTamanho(CatalogoVetra.Criar("COR-PNL-VID"), 900, 900));
    }

    /// <summary>A versão do catálogo (gravada nas famílias) é a mesma do Directory.Build.props (plugin e instalador).</summary>
    [Fact]
    public void VersaoDoCatalogoIgualAVersaoDosAssemblies()
    {
        var v = typeof(CatalogoVetra).Assembly.GetName().Version!;
        Assert.Equal(CatalogoVetra.Versao, $"{v.Major}.{v.Minor}.{v.Build}");
    }
}
