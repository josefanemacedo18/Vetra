using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Construcao;

/// <summary>
/// Ângulo de abertura de folhas de giro (parâmetro de instância "Abertura", em graus).
/// Com 0° a folha detalhada aparece fechada; acima disso aparece uma folha aberta no ângulo pedido
/// (girada em torno das dobradiças), visível em 3D e no corte da planta.
/// </summary>
/// <remarks>
/// O giro é feito por planos de referência com fórmulas de seno e cosseno. Para as cotas nunca chegarem a zero
/// (o Revit não flexiona cotas nulas), o ângulo desenhado fica entre ~3° e ~87°: abaixo de 3° a folha é mostrada fechada.
/// </remarks>
public static class AberturaFolha
{
    public const string Parametro = "Abertura";
    public const string Fechada = "Folha_Fechada";
    public const string Seno = "Abertura_Seno";
    public const string Cosseno = "Abertura_Cosseno";

    /// <summary>Acrescenta os parâmetros do ângulo de abertura (se ainda não existirem).</summary>
    public static void Garantir(ReceitaBuilder b)
    {
        if (b.Tem(Parametro)) return;
        b.Receita.Parametros.Add(new Parametro
        {
            Nome = Parametro, Tipo = TipoParametro.Angulo, Padrao = 0, Instancia = true, Grupo = GrupoParametro.Dimensoes, Minimo = 0, Maximo = 90,
            Descricao = "Ângulo de abertura da folha em graus (0 = fechada; até 90). Cada porta do projeto pode ter o seu.",
        });
        b.SimNao(Fechada, true, "Folha fechada (Abertura menor que 3°).", "sin(Abertura) < 1 / 20", GrupoParametro.Interno);
        b.Receita.Parametros.Add(new Parametro
        {
            Nome = Seno, Tipo = TipoParametro.Numero, Grupo = GrupoParametro.Interno,
            Formula = "if(sin(Abertura) < 1 / 20, 1 / 20, if(sin(Abertura) > 999 / 1000, 999 / 1000, sin(Abertura)))",
            Descricao = "Seno do ângulo desenhado (limitado para as cotas nunca zerarem).",
        });
        b.Receita.Parametros.Add(new Parametro
        {
            Nome = Cosseno, Tipo = TipoParametro.Numero, Grupo = GrupoParametro.Interno, Formula = $"sqrt(1 - {Seno} ^ 2)",
            Descricao = "Cosseno do ângulo desenhado.",
        });
    }

    /// <summary>
    /// Folha aberta (placa com a espessura da folha) girando em torno da aresta (<paramref name="xDobradica"/>, <paramref name="yFace"/>).
    /// <paramref name="xPonta"/> é a borda livre da folha fechada; <paramref name="espessura"/> vai de <paramref name="yFace"/> para +Y
    /// quando fechada e a folha abre para −Y (<paramref name="paraNegativo"/>) ou +Y.
    /// </summary>
    public static void FolhaAberta(ReceitaBuilder b, string nome, string xDobradica, string xPonta, string yFace, string espessura, bool paraNegativo,
        string z0, string z1, string material, string? vis)
    {
        Garantir(b);
        // vetores: largura u = (s·cos, sy·sen) e espessura n = (s·sen, −sy·cos), girando em torno da dobradiça
        var lf = b.Dist(xDobradica, xPonta);                 // largura com sinal: s·L
        var s = b.AvaliarPadrao().Comprimento(lf) >= 0 ? 1 : -1;
        var sy = paraNegativo ? -1 : 1;
        static string S(int k, string e) => k > 0 ? $"({e})" : $"-({e})";
        var x2 = b.X(xDobradica, Canonica($"({lf}) * {Cosseno}"));
        var x4 = b.X(xDobradica, Canonica($"{S(s, espessura)} * {Seno}"));
        // cadeias curtas: cada cota é um único termo, sempre do mesmo lado em toda a faixa de ângulos
        var x3 = b.X(x2, Canonica($"{S(s, espessura)} * {Seno}"));
        var y2 = b.Y(yFace, Canonica($"{S(sy * s, lf)} * {Seno}"));
        var y4 = b.Y(yFace, Canonica($"{S(-sy, espessura)} * {Cosseno}"));
        var y3 = b.Y(y4, Canonica($"{S(sy * s, lf)} * {Seno}"));
        var perfil = Contorno.Poligono((xDobradica, yFace), (x2, y2), (x3, y3), (x4, y4));
        b.Extrusao(nome, Eixo.Z, z0, z1, perfil, Est(SubcategoriaVetra.Folha, material, E(vis, $"not({Fechada})")));
    }
}
