using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Componentes de parede cortina: painéis (vidro, cego, com divisões, veneziana), janelas e portas de painel.
/// Largura e Altura vêm da grade da parede cortina (parâmetros de relatório de instância).
/// </summary>
public static class Cortina
{
    private const string Z0 = Receita.OrigemZ;

    internal static ReceitaBuilder BasePainel(string id, string nome, string descricao)
    {
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Cortina, ModeloFamilia.PainelCortina, "Painel de parede cortina", descricao);
        b.Comprimento("Largura", 1200, embutido: Embutido.Largura, instancia: true, min: 100, descricao: "Largura do painel (definida pela grade).")
         .Comprimento("Altura", 1500, embutido: Embutido.Altura, instancia: true, min: 100, descricao: "Altura do painel (definida pela grade).")
         .Comprimento("Painel_Espessura", 25, grupo: GrupoParametro.Construcao, min: 3)
         .Comprimento("Vidro_Espessura", 10, grupo: GrupoParametro.Construcao, min: 3)
         .Comprimento("Quadro_Face", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Quadro_Prof", 60, grupo: GrupoParametro.Construcao)
         .Material("Material_Painel", "Alumínio composto")
         .Material("Material_Quadro", "Alumínio anodizado")
         .Material("Material_Vidro", "Vidro")
         .Numero("Transmitancia_U", 0)
         .Numero("Fator_Solar", 0)
         .Texto("Tipo_Vidro", "Laminado 5+5")
         .Texto("Fabricante", "")
         .Texto("Modelo", "");
        b.DadosBim("", Comuns.UniJanelasExternas);
        return b;
    }

    internal static (RetXZ R, string Ya, string Yb) Planos(ReceitaBuilder b, string espessura)
    {
        var r = new RetXZ(b.X("-Largura / 2"), b.X("Largura / 2"), Z0, b.Z("Altura"));
        return (r, b.Y($"-{espessura} / 2"), b.Y($"{espessura} / 2"));
    }

    internal static Receita Painel(string id, string nome, string descricao, Action<ReceitaBuilder, RetXZ> corpo, params string[] cobre)
    {
        var b = BasePainel(id, nome, descricao);
        var (r, _, _) = Planos(b, "Quadro_Prof");
        corpo(b, r);
        b.Tipo("Padrão");
        PrepararParaCortina(b.Receita);
        return b.Cobre(cobre).Construir();
    }

    /// <summary>Remove tipos que variam Largura/Altura (parâmetros de relatório não podem ser fixados por tipo).</summary>
    internal static Receita SomenteTipoPadrao(ReceitaBuilder b)
    {
        b.Receita.Tipos.Clear();
        b.Tipo("Padrão");
        PrepararParaCortina(b.Receita);
        return b.Construir();
    }

    /// <summary>
    /// Famílias que substituem painéis de parede cortina: materiais por instância (cada painel herda o material da
    /// cortina onde foi aplicado) e registro do tipo de painel original (Vetra › Restaurar painel).
    /// </summary>
    public static void PrepararParaCortina(Receita r)
    {
        for (var i = 0; i < r.Parametros.Count; i++)
        {
            var p = r.Parametros[i];
            if (p.Tipo != TipoParametro.Material || p.Instancia) continue;
            r.Parametros[i] = new Parametro
            {
                Nome = p.Nome, Tipo = p.Tipo, Instancia = true, Formula = p.Formula, Padrao = p.Padrao, PadraoTexto = p.PadraoTexto, Grupo = p.Grupo,
                Descricao = p.Descricao, Embutido = p.Embutido, ColunaDeTipo = false, Minimo = p.Minimo, Maximo = p.Maximo,
            };
        }
        if (r.Parametro(ParametroPainelOriginal) == null)
            r.Parametros.Add(new Parametro
            {
                Nome = ParametroPainelOriginal, Tipo = TipoParametro.Texto, Instancia = true, PadraoTexto = "", Grupo = GrupoParametro.Dados,
                Descricao = "Tipo do painel substituído (usado por Vetra › Restaurar painel).",
            });
    }

    public const string ParametroPainelOriginal = "Vetra_Painel_Original";

    /// <summary>
    /// Valida a receita no tamanho de uma célula de parede cortina; retorna o primeiro problema ou nulo se o modelo couber
    /// (medidas fixas maiores que a célula impediriam a família de regenerar).
    /// </summary>
    public static string? ProblemaNoTamanho(Receita r, double largura, double altura)
    {
        var c = r.Clonar();
        c.Tipos.Clear();
        // o validador compara os tipos entre si (planos que mudam de lado, perfis invertidos): valida junto com o tamanho padrão
        c.Tipos.Add(new TipoFamilia { Nome = "Padrão do modelo" });
        var t = new TipoFamilia { Nome = "Painel" };
        if (c.Parametro("Largura") is { Formula: null }) t.Valores["Largura"] = largura;
        if (c.Parametro("Altura") is { Formula: null }) t.Valores["Altura"] = altura;
        c.Tipos.Add(t);
        var erros = Validacao.ValidadorReceita.Validar(c);
        return erros.Count == 0 ? null : "o modelo não cabe neste tamanho de painel (" + erros[0] + ")";
    }

    public static IEnumerable<Receita> Todas()
    {
        yield return Painel("COR-PNL-VID", "Vetra Painel Cortina Vidro", "Painel de vidro para parede cortina.", (b, r) =>
        {
            var y0 = b.Y("-Vidro_Espessura / 2");
            b.CaixaXZ("Vidro", r, y0, b.Y("Vidro_Espessura / 2"), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        }, "Painel de fachada cortina (curtain wall)");
        yield return Painel("COR-PNL-CEG", "Vetra Painel Cortina Cego", "Painel opaco (cego) para parede cortina.", (b, r) =>
        {
            b.CaixaXZ("Painel", r, b.Y("-Painel_Espessura / 2"), b.Y("Painel_Espessura / 2"), Est(SubcategoriaVetra.Painel, "Material_Painel"));
        }, "Painel de fachada cortina (curtain wall)");
        yield return Painel("COR-PNL-DIV", "Vetra Painel Cortina com Divisões", "Painel de vidro com quadro e divisões paramétricas.", (b, r) =>
        {
            b.Inteiro("Divisoes_V", 1, 0, 5, "Divisões verticais.").Inteiro("Divisoes_H", 1, 0, 5, "Divisões horizontais.")
             .Comprimento("Barra_Largura", 30, grupo: GrupoParametro.Construcao);
            var ya = b.Y("-Quadro_Prof / 2");
            var yb = b.Y(ya, "Quadro_Prof");
            var ri = b.AnelXZ("Quadro", r, "Quadro_Face", ya, yb, Est(SubcategoriaVetra.Moldura, "Material_Quadro"));
            b.Vidro("Vidro", ri, ya, "Quadro_Prof", "Vidro_Espessura", "Material_Vidro", null);
            b.Divisoes("Divisão", ri, ya, yb, "Barra_Largura", "Divisoes_V", "Divisoes_H", 5, "Material_Quadro", null);
        }, "Painel de fachada cortina (curtain wall)");
        yield return Painel("COR-PNL-VEN", "Vetra Painel Cortina Veneziana", "Painel de lâminas (ventilação) para parede cortina.", (b, r) =>
        {
            b.Inteiro("Laminas", 12, 1, 40, "Quantidade de lâminas.").Comprimento("Lamina_Espessura", 15, grupo: GrupoParametro.Construcao);
            var ya = b.Y("-Quadro_Prof / 2");
            var yb = b.Y(ya, "Quadro_Prof");
            var ri = b.AnelXZ("Quadro", r, "Quadro_Face", ya, yb, Est(SubcategoriaVetra.Moldura, "Material_Quadro"));
            b.Laminas("Lâmina", ri, ya, yb, "Laminas", 40, "Lamina_Espessura", "Material_Painel", null);
        }, "Painel de fachada cortina (curtain wall)");

        // janelas inseridas em painel (categoria Janelas no template de painel)
        yield return SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-MAX", "Vetra Janela Maxim-Ar para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com folha maxim-ar.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.MaximAr) }, ModeloFamilia.PainelCortina)
            .Cobre("Painel de fachada cortina (curtain wall)"));
        yield return SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-COR", "Vetra Janela de Correr para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com duas folhas de correr.", Janelas.Modo.Correr,
            new[] { new Janelas.Painel(TipoFolha.Correr, Trilho: 1), new Janelas.Painel(TipoFolha.Correr, Trilho: 0) }, ModeloFamilia.PainelCortina)
            .Cobre("Janelas de painel: maxim-ar, correr, giro e fixa"));
        yield return SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-GIR", "Vetra Janela de Giro para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com folha de giro.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.Giro) }, ModeloFamilia.PainelCortina));
        yield return SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-FIX", "Vetra Janela Fixa para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com caixilho fixo e divisões.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.Fixo) }, ModeloFamilia.PainelCortina));

        // portas de parede cortina
        yield return SomenteTipoPadrao(Portas.PortaGiro("COR-POR-1", "Vetra Porta para Cortina 1 Folha", "Porta em parede cortina",
            "Porta de vidro de uma folha para parede cortina.", 1, modelo: ModeloFamilia.PortaCortina,
            ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Alumínio anodizado")
                .PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa"))
            .Cobre("Painel de fachada cortina (curtain wall)"));
        yield return SomenteTipoPadrao(Portas.PortaGiro("COR-POR-2", "Vetra Porta para Cortina 2 Folhas", "Porta em parede cortina",
            "Porta de vidro de duas folhas para parede cortina.", 2, modelo: ModeloFamilia.PortaCortina,
            ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Alumínio anodizado")
                .PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa"))
            .Cobre("Portas de painel: 1 e 2 folhas"));
    }
}
