using Vetra.Core.Catalogo;
using Vetra.Core.Construcao;
using Vetra.Core.Expressoes;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;

namespace Vetra.Core.Tests;

public class SimplificadorTests
{
    public static IEnumerable<object[]> Ids() => CatalogoVetra.Itens.Select(i => new object[] { i.Id });

    [Theory]
    [MemberData(nameof(Ids))]
    public void ReceitaSimplificadaEhValida(string id)
    {
        var s = Simplificador.Simplificar(CatalogoVetra.Criar(id));
        var erros = ValidadorReceita.Validar(s);
        Assert.True(erros.Count == 0, string.Join(Environment.NewLine, erros.Take(25)));
        Assert.True(s.Simplificada);
        Assert.NotEmpty(s.Formas);
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void ReceitaSimplificadaTemAMesmaGeometria(string id)
    {
        var r = CatalogoVetra.Criar(id);
        var s = Simplificador.Simplificar(r);
        var formasOrig = r.Formas.ToDictionary(f => f.Nome);
        var simbOrig = r.Simbolos.ToDictionary(x => x.Nome);
        foreach (var t in r.Tipos)
        {
            var ao = AvaliacaoReceita.Avaliar(r, t);
            var tipoS = s.Tipos.Single(x => x.Nome == t.Nome);
            var an = AvaliacaoReceita.Avaliar(s, tipoS);
            var onde = $"{id} / {t.Nome}";

            void MesmoPlano(string po, string pn, string ctx)
            {
                var a = ao.Posicao(po);
                var b = an.Posicao(pn);
                Assert.True(Math.Abs(a - b) < 0.01, $"{onde} {ctx}: plano {po} = {a} mm, simplificado {pn} = {b} mm");
            }

            void MesmoContorno(Contorno co, Contorno cn, string ctx)
            {
                Assert.Equal(co.Segmentos.Count, cn.Segmentos.Count);
                MesmoPlano(co.Inicio.U, cn.Inicio.U, ctx);
                MesmoPlano(co.Inicio.V, cn.Inicio.V, ctx);
                for (var i = 0; i < co.Segmentos.Count; i++)
                {
                    var so = co.Segmentos[i];
                    var sn = cn.Segmentos[i];
                    MesmoPlano(so.Fim.U, sn.Fim.U, ctx);
                    MesmoPlano(so.Fim.V, sn.Fim.V, ctx);
                    if (so is SegArco ra && sn is SegArco rb)
                        Assert.True(Math.Abs(ao.Comprimento(ra.Raio) - an.Comprimento(rb.Raio)) < 0.01, $"{onde} {ctx}: raio");
                    else Assert.Equal(so.GetType(), sn.GetType());
                }
            }

            foreach (var fn in s.Formas)
            {
                var fo = formasOrig[fn.Nome];
                Assert.True(ao.Condicao(fo.Estilo.Visivel) == an.Condicao(fn.Estilo.Visivel), $"{onde}: visibilidade de {fn.Nome}");
                Assert.Equal(fo.Estilo.Material, fn.Estilo.Material);
                var co = Simplificador.Contornos(fo).ToList();
                var cn = Simplificador.Contornos(fn).ToList();
                Assert.Equal(co.Count, cn.Count);
                for (var i = 0; i < co.Count; i++) MesmoContorno(co[i], cn[i], fn.Nome);
                switch (fo, fn)
                {
                    case (Extrusao eo, Extrusao en):
                        MesmoPlano(eo.Inicio, en.Inicio, fn.Nome);
                        MesmoPlano(eo.Fim, en.Fim, fn.Nome);
                        break;
                    case (Revolucao ro, Revolucao rn):
                        MesmoPlano(ro.EixoX, rn.EixoX, fn.Nome);
                        MesmoPlano(ro.EixoY, rn.EixoY, fn.Nome);
                        break;
                    case (Mistura mo, Mistura mn):
                        MesmoPlano(mo.Base, mn.Base, fn.Nome);
                        MesmoPlano(mo.Topo, mn.Topo, fn.Nome);
                        break;
                }
            }
            // o que foi removido estava oculto em todos os tipos
            foreach (var fo in r.Formas.Where(f => s.Formas.All(x => x.Nome != f.Nome)))
                Assert.False(ao.Condicao(fo.Estilo.Visivel), $"{onde}: forma removida {fo.Nome} era visível");
            foreach (var sn in s.Simbolos)
            {
                var so = simbOrig[sn.Nome];
                Assert.True(ao.Condicao(so.Visivel) == an.Condicao(sn.Visivel), $"{onde}: visibilidade do símbolo {sn.Nome}");
                MesmoContorno(so.Linhas, sn.Linhas, sn.Nome);
            }
            foreach (var so in r.Simbolos.Where(x => s.Simbolos.All(y => y.Nome != x.Nome)))
                Assert.False(ao.Condicao(so.Visivel), $"{onde}: símbolo removido {so.Nome} era visível");
            // parâmetros mantidos com fórmula têm o mesmo valor
            foreach (var p in s.Parametros.Where(p => p.Tipo is not (TipoParametro.Texto or TipoParametro.Material)))
                Assert.True(Math.Abs(ao.Numero(p.Nome) - an.Numero(p.Nome)) < 1e-6, $"{onde}: valor de {p.Nome}");
        }
    }

    [Fact]
    public void PortaSimplesFicaComPoucosParametros()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        var s = Simplificador.Simplificar(r);
        // fora os auxiliares calculados (grupo Interno), só o essencial
        Assert.True(s.Parametros.Count(p => p.Grupo != GrupoParametro.Interno) <= 21, string.Join(", ", s.Parametros.Select(p => p.Nome)));
        Assert.DoesNotContain(s.Parametros, p => p.Grupo == GrupoParametro.Construcao);
        Assert.Contains(s.Parametros, p => p.Nome == "Largura");
        Assert.Contains(s.Parametros, p => p.Nome == "Guarnicao");
        Assert.True(s.Formas.Count < r.Formas.Count / 3);
        Assert.True(s.Planos.Count < r.Planos.Count / 2);
    }

    [Fact]
    public void ParametroPedidoContinuaEditavel()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        var s = Simplificador.Simplificar(r, new OpcoesSimplificacao { Manter = { "Folha_Espessura" } });
        Assert.Contains(s.Parametros, p => p.Nome == "Folha_Espessura");
        Assert.Empty(ValidadorReceita.Validar(s));
    }

    [Fact]
    public void EscolhaDeDesenhoRemoveVariantesOcultas()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        r.Parametro("Tipo_Folha")!.Padrao = 2;
        var s = Simplificador.Simplificar(r);
        Assert.Empty(ValidadorReceita.Validar(s));
        Assert.DoesNotContain(s.Parametros, p => p.Nome == "Tipo_Folha");
        Assert.True(s.Formas.Count < r.Formas.Count / 2);
    }

    [Fact]
    public void TextosRemovidosVaoParaOsParametrosNativos()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        r.Parametro("URL_Produto")!.PadraoTexto = "https://exemplo.com";
        var s = Simplificador.Simplificar(r);
        Assert.Null(s.Parametro("URL_Produto"));
        Assert.Equal("https://exemplo.com", s.TextosFixos["URL_Produto"]);
        var completo = Simplificador.Simplificar(r, new OpcoesSimplificacao { DadosCompletos = true });
        Assert.NotNull(completo.Parametro("URL_Produto"));
    }

    [Theory]
    [InlineData("80mm", "80mm")]
    [InlineData("80 mm", "80mm")]
    [InlineData("Largura - 40mm - 40mm", "Largura - 80mm")]
    [InlineData("5mm / 2 + 5mm / 2", "5mm")]
    [InlineData("-(3mm)", "-3mm")]
    [InlineData("2 * (Largura + 10mm)", "2 * Largura + 20mm")]
    public void MedidasEmMilimetros(string formula, string canonica)
    {
        Assert.Equal(canonica, Expressao.Canonica(formula));
    }

    [Fact]
    public void MedidaTemUnidadeDeComprimento()
    {
        var v = Expressao.Avaliar("Largura - 80mm", n => new Valor(1000, Unidade.Distancia));
        Assert.Equal(920, v.V);
        Assert.Equal(Unidade.Distancia, v.U);
        Assert.Throws<ErroExpressao>(() => Expressao.Avaliar("Largura - 80", n => new Valor(1000, Unidade.Distancia)));
        var (var, mm) = Expressao.SepararMedida(Expressao.Analisar("Largura / 2 - 43mm"));
        Assert.Equal("Largura / 2", Expressao.Imprimir(var!));
        Assert.Equal(-43, mm);
        Assert.Empty(Expressao.ProblemasRevit(Expressao.Analisar("7mm / 2")));
        Assert.NotEmpty(Expressao.ProblemasRevit(Expressao.Analisar("3.5mm")));
    }

    [Theory]
    [InlineData("if(1 = 1, Largura, Altura)", "Largura")]
    [InlineData("and(Guarnicao, 1 = 1)", "Guarnicao")]
    [InlineData("or(Guarnicao, 1 = 1)", "1 = 1")]
    [InlineData("not(1 = 0)", "1 = 1")]
    [InlineData("roundup(1000mm / 300mm)", "4")]
    [InlineData("40mm * 2 + Largura", "40mm * 2 + Largura")]
    public void DobraConstantes(string formula, string esperado)
    {
        var d = Simplificador.Dobrar(Expressao.Analisar(formula));
        if (esperado.Contains("Largura") && !esperado.Contains("mm"))
            Assert.Equal(esperado, Expressao.Imprimir(d));
        else if (esperado.Contains("Largura"))
            Assert.Equal("Largura + 80mm", Expressao.Canonica(Expressao.Imprimir(d)));
        else Assert.Equal(esperado, Expressao.Imprimir(d));
    }
}
