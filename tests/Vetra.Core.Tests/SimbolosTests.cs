using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;

namespace Vetra.Core.Tests;

/// <summary>Auditoria da convenção dos símbolos de abertura: as linhas do "V" se encontram no lado das dobradiças.</summary>
public class SimbolosTests
{
    public static IEnumerable<object[]> Ids() => CatalogoVetra.Itens.Select(i => new object[] { i.Id });

    [Theory]
    [MemberData(nameof(Ids))]
    public void VerticeDoSimboloFicaNoLadoDasDobradicas(string id)
    {
        var r = CatalogoVetra.Criar(id);
        var a = AvaliacaoReceita.Avaliar(r, r.Tipos[0]);
        var dobradicas = r.Formas
            .Where(f => f.Nome.Contains("dobradiça", StringComparison.OrdinalIgnoreCase) && !f.Nome.Contains("ponteira") && a.Condicao(f.Estilo.Visivel))
            .OfType<Extrusao>()
            .Select(f =>
            {
                var us = f.Externo.Vertices().Select(v => a.Posicao(v.U)).ToList();
                var z0 = f.Eixo == Eixo.Z ? Math.Min(a.Posicao(f.Inicio), a.Posicao(f.Fim)) : f.Externo.Vertices().Min(v => a.Posicao(v.V));
                var i = f.Nome.IndexOf(" dobradiça", StringComparison.OrdinalIgnoreCase);
                var folha = i > 0 ? f.Nome[..i].Trim() : "";
                return (Folha: folha, X: us.Average(), Z: z0);
            })
            .ToList();
        if (dobradicas.Count == 0) return;

        var verificados = 0;
        foreach (var s in r.Simbolos.Where(s => s.Vista == VistaSimbolo.Elevacao && a.Condicao(s.Visivel)))
        {
            var v = s.Linhas.Vertices().ToList();
            if (v.Count != 3 || s.Linhas.Segmentos.Count != 2) continue;
            var (x0, z0) = (a.Posicao(v[0].U), a.Posicao(v[0].V));
            var (xa, za) = (a.Posicao(v[1].U), a.Posicao(v[1].V));
            var (x2, z2) = (a.Posicao(v[2].U), a.Posicao(v[2].V));
            // só "V" de giro: pontas na mesma vertical, vértice do outro lado
            if (Math.Abs(x0 - x2) > 1 || Math.Abs(xa - x0) < 100) continue;
            var (zmin, zmax) = (Math.Min(z0, z2), Math.Max(z0, z2));
            var (xmin, xmax) = (Math.Min(xa, x0), Math.Max(xa, x0));
            // dobradiças da mesma folha do símbolo ("Abertura Folha 1" ↔ "Folha 1 dobradiça 2")
            var folha = s.Nome.StartsWith("Abertura ") ? s.Nome["Abertura ".Length..] : s.Nome;
            var nestaFolha = dobradicas.Where(d => d.Folha == folha).ToList();
            if (nestaFolha.Count == 0) continue;
            foreach (var d in nestaFolha)
                Assert.True(Math.Abs(d.X - xa) < Math.Abs(d.X - x0),
                    $"{id}: símbolo '{s.Nome}' tem o vértice em x={xa:0} mas a dobradiça está em x={d.X:0} (lado oposto)");
            verificados++;
        }
        // portas de giro com dobradiças precisam ter ao menos um símbolo verificado
        if (r.Movimento == "Giro" && r.Simbolos.Any(s => s.Nome.StartsWith("Abertura Folha")))
            Assert.True(verificados > 0, $"{id}: nenhum símbolo de giro verificado");
    }

    [Fact]
    public void OsciloBatenteNaoCruzaOsSimbolos()
    {
        var b = new Construcao.ReceitaBuilder("T", "Teste", CategoriaVetra.Janela, ModeloFamilia.Janela, "Teste", "");
        b.Comprimento("Largura", 1000).Comprimento("Altura", 1200);
        var r = new Construcao.RetXZ(b.X("-(Largura / 2)"), b.X("Largura / 2"), Receita.OrigemZ, b.Z("Altura"));
        Construcao.Pecas.SimboloAbertura(b, "Abertura", r, Construcao.TipoFolha.OsciloBatente, Construcao.Dobradica.Esquerda, null);
        var rec = b.Construir();
        Assert.Equal(2, rec.Simbolos.Count);
        var a = AvaliacaoReceita.Avaliar(rec);
        var oscilo = rec.Simbolos.Single(s => s.Nome.Contains("oscilo"));
        // o "V" do oscilo fica no quinto inferior, com o vértice no meio da base
        Assert.All(oscilo.Linhas.Vertices(), v => Assert.True(a.Posicao(v.V) <= 1200 / 5.0 + 0.01));
        Assert.Equal(0, a.Posicao(oscilo.Linhas.Vertices().ElementAt(1).U), 3);
    }
}
