using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;

namespace Vetra.Core.Tests;

public class EssenciaisTests
{
    [Fact]
    public void EscolhasTemRotulosLidosDaDescricao()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        var ops = Essenciais.Opcoes(r.Parametro("Tipo_Folha")!)!;
        Assert.Equal(9, ops.Count);
        Assert.Equal("Lisa", ops[0].Rotulo);
        Assert.Equal("Meio vidro", ops[8].Rotulo);
        var mac = Essenciais.Opcoes(r.Parametro("Modelo_Macaneta")!)!;
        Assert.Equal("Alavanca reta", mac[0].Rotulo);
        Assert.Equal(5, mac.Count);
        Assert.Null(Essenciais.Opcoes(r.Parametro("Reguas_Folha")!));
    }

    [Fact]
    public void TelaSimplesSeparaOEssencial()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        var e = Essenciais.Classificar(r);
        Assert.Contains(e.Dimensoes, p => p.Nome == "Largura");
        Assert.Contains(e.Dimensoes, p => p.Nome == "Abertura");
        Assert.Contains(e.Escolhas, x => x.Parametro.Nome == "Tipo_Folha");
        Assert.Contains(e.Pecas, p => p.Nome == "Guarnicao");
        Assert.Contains(e.Materiais, p => p.Nome == "Material_Folha");
        Assert.Contains(e.Avancados, p => p.Nome == "Folha_Espessura");
        Assert.DoesNotContain(e.Avancados, p => p.Nome == "Tipo_Folha");
    }

    [Fact]
    public void TodasAsEscolhasDoCatalogoTemOpcoesCompletas()
    {
        foreach (var r in CatalogoVetra.Todas())
        foreach (var p in r.Parametros.Where(p => p.Nome.StartsWith("Tipo_") && p.Tipo == TipoParametro.Inteiro && p.Formula == null))
            Assert.True(Essenciais.Opcoes(p) != null, $"{r.Id}: {p.Nome} sem opções legíveis ({p.Descricao})");
    }

    [Fact]
    public void TamanhosComunsParaPortasEJanelas()
    {
        Assert.Contains((800.0, 2100.0), Essenciais.TamanhosComuns(CatalogoVetra.Criar("POR-GIR-1")));
        Assert.NotEmpty(Essenciais.TamanhosComuns(CatalogoVetra.Criar("JAN-COR-2")));
        Assert.Equal("Maçaneta altura", Essenciais.Rotulo("Macaneta_Altura"));
    }
}

public class CriadorTests
{
    [Fact]
    public void InserirFolhaAoLadoEspelhaOGiro()
    {
        var g = new Esquadrias.GradeEsquadria { Raiz = Esquadrias.G.C(Esquadrias.AberturaCelula.GiroEsquerda) };
        var nova = g.Inserir(Array.Empty<int>(), Esquadrias.DivisaoGrade.Colunas, true);
        Assert.Equal(new[] { 1 }, nova);
        Assert.Equal(Esquadrias.AberturaCelula.GiroDireita, g.No(nova).Abertura);
        // mais uma à direita entra no mesmo grupo
        var terceira = g.Inserir(nova, Esquadrias.DivisaoGrade.Colunas, true);
        Assert.Equal(new[] { 2 }, terceira);
        Assert.Equal(3, g.Raiz.Filhos.Count);
        // faixa acima vira um grupo de linhas
        var bandeira = g.Inserir(new[] { 0 }, Esquadrias.DivisaoGrade.Linhas, true);
        Assert.Equal(new[] { 0, 1 }, bandeira);
        Assert.Empty(Esquadrias.ValidadorGrade.Validar(g).Erros);
    }

    [Fact]
    public void FolhasDeCorrerEmGrupoEMaisFolhasNoGrupo()
    {
        var g = new Esquadrias.GradeEsquadria { Largura = 2400, Raiz = Esquadrias.G.C() };
        g.FolhasDeCorrer(Array.Empty<int>(), 4);
        Assert.True(g.Raiz.Correr);
        Assert.Equal(4, g.Raiz.Filhos.Count);
        Assert.Equal(Esquadrias.AberturaCelula.Fixo, g.Raiz.Filhos[0].Abertura);
        Assert.Equal(Esquadrias.AberturaCelula.Correr, g.Raiz.Filhos[1].Abertura);
        g.Inserir(new[] { 1 }, Esquadrias.DivisaoGrade.Colunas, true);
        Assert.Equal(5, g.Raiz.Filhos.Count);
        Assert.Equal(Esquadrias.AberturaCelula.Correr, g.Raiz.Filhos[2].Abertura);
        Assert.Empty(Esquadrias.ValidadorGrade.Validar(g).Erros);
        Assert.Empty(Validacao.ValidadorReceita.Validar(Catalogo.CatalogoVetra.Finalizar(Esquadrias.ConstrutorGrade.ParaReceita(g))));
    }

    [Fact]
    public void AlmofadasEmGradeEAvisoQuandoNaoCabem()
    {
        var g = new Esquadrias.GradeEsquadria { Tipo = Esquadrias.TipoEsquadria.Porta, Largura = 900, Altura = 2100, Raiz = Esquadrias.G.C(Esquadrias.AberturaCelula.PortaGiroEsquerda, Esquadrias.PreenchimentoCelula.Almofadado).Div(1, 2) };
        Assert.Empty(Esquadrias.ValidadorGrade.Validar(g).Erros);
        var r = Catalogo.CatalogoVetra.Finalizar(Esquadrias.ConstrutorGrade.ParaReceita(g));
        Assert.Equal(12, r.Formas.Count(f => f.Nome.Contains("almofada")));
        Assert.Empty(Validacao.ValidadorReceita.Validar(r));
        g.Raiz.DivisoesV = 6;
        Assert.Contains(Esquadrias.ValidadorGrade.Validar(g).Erros, e => e.Contains("almofadas não cabem"));
    }
}
