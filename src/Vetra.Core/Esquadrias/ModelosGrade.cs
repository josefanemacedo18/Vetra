using Vetra.Core.Modelo;
using static Vetra.Core.Esquadrias.AberturaCelula;
using static Vetra.Core.Esquadrias.PreenchimentoCelula;
using static Vetra.Core.Esquadrias.G;

namespace Vetra.Core.Esquadrias;

/// <summary>
/// Modelos prontos feitos com o criador de esquadrias: entram no catálogo (GRD-*) e servem de ponto de partida
/// no editor ("Começar de um modelo").
/// </summary>
public static class ModelosGrade
{
    public const string ItemPortas = "1.20 Portas de grade (modelos prontos do criador)";
    public const string ItemJanelas = "2.20 Janelas de grade (modelos prontos do criador)";
    public const string ItemCortina = "Painéis, janelas e portas de grade para parede cortina (modelos prontos do criador)";

    private const string Madeira = "Madeira";
    private const string Canelado = "Vidro canelado";
    private const string Fosco = "Vidro fosco";

    private static GradeEsquadria J(string nome, double l, double h, NoGrade raiz, double peitoril = 1100) =>
        new() { Nome = "Vetra " + nome, Tipo = TipoEsquadria.Janela, Largura = l, Altura = h, Peitoril = peitoril, Raiz = raiz };

    private static GradeEsquadria P(string nome, double l, double h, NoGrade raiz) =>
        new() { Nome = "Vetra " + nome, Tipo = TipoEsquadria.Porta, Largura = l, Altura = h, Raiz = raiz, Montante = 50 };

    private static GradeEsquadria Cortina(GradeEsquadria g, TipoEsquadria tipo)
    {
        g.Tipo = tipo;
        g.Hospedagem = HospedagemEsquadria.Cortina;
        g.Marco = 40;
        g.Profundidade = 80;
        return g;
    }

    /// <summary>Perfis pretos finos (estética minimalista/industrial).</summary>
    private static GradeEsquadria Preto(GradeEsquadria g, bool fino = true)
    {
        g.MaterialMarco = "Alumínio preto";
        g.MaterialFolha = "Alumínio preto";
        if (fino)
        {
            g.Marco = 35;
            g.Montante = 35;
            g.Perfil = 30;
        }
        return g;
    }

    private static GradeEsquadria EmMadeira(GradeEsquadria g)
    {
        g.MaterialMarco = Madeira;
        g.MaterialFolha = Madeira;
        g.MaterialRipas = Madeira;
        g.MaterialPainel = Madeira;
        g.Marco = 60;
        g.Montante = 60;
        g.Perfil = 55;
        g.PerfilProfundidade = 45;
        g.Profundidade = 120;
        return g;
    }

    private static GradeEsquadria T(GradeEsquadria g, params (double L, double A)[] tamanhos)
    {
        foreach (var (l, a) in tamanhos) g.Tamanhos.Add(new TamanhoGrade { Largura = l, Altura = a });
        return g;
    }

    /// <summary>Modelos prontos (código, grade, item do catálogo atendido).</summary>
    public static IReadOnlyList<(string Id, GradeEsquadria Grade, string Item)> Modelos { get; } = Criar();

    private static List<(string, GradeEsquadria, string)> Criar()
    {
        var l = new List<(string, GradeEsquadria, string)>();
        void Jn(string id, GradeEsquadria g) => l.Add((id, g, ItemJanelas));
        void Pt(string id, GradeEsquadria g) => l.Add((id, g, ItemPortas));
        void Ct(string id, GradeEsquadria g) => l.Add((id, g, ItemCortina));

        // ---------------- janelas
        Jn("GRD-JAN-01", T(J("Janela Tripartida com Maxim-Ar", 2400, 1400,
            Colunas(C(), Linhas(C(), C(MaximAr).Mm(500)).P(2), C())), (1800, 1200), (3000, 1500)));
        Jn("GRD-JAN-02", T(J("Janela em Fita com Maxim-Ar", 3600, 1000,
            Linhas(Colunas(C(), C(), C(), C()), Colunas(C(MaximAr), C(MaximAr), C(MaximAr), C(MaximAr)).Mm(400)), 1200), (4800, 1000)));
        Jn("GRD-JAN-03", T(EmMadeira(J("Janela de Madeira com Ripado", 2000, 1600,
            Colunas(C(GiroEsquerda), C(Fixo, RipadoVertical).Com(FundoCelula.Vidro), C(GiroDireita)))), (2400, 1600)));
        var leque = J("Janela com Bandeira em Leque", 1200, 1800, Colunas(C(GiroEsquerda), C(GiroDireita)));
        leque.Topo = TopoGrade.ArcoPleno;
        leque.RaiosTopo = 3;
        Jn("GRD-JAN-04", T(EmMadeira(leque), (1000, 1700)));
        var abatido = J("Janela Colonial em Arco Abatido", 1500, 1700,
            Colunas(C(GiroEsquerda).Div(1, 2), C().Div(1, 2), C(GiroDireita).Div(1, 2)));
        abatido.Topo = TopoGrade.ArcoAbatido;
        abatido.Flecha = 300;
        Jn("GRD-JAN-05", T(EmMadeira(abatido), (1800, 1800)));
        Jn("GRD-JAN-06", T(J("Janela de Correr com Bandeira Dividida", 2000, 1400,
            Linhas(Correr(C(AberturaCelula.Correr), C(AberturaCelula.Correr)), Colunas(C(), C(), C()).Mm(350))), (1600, 1400)));
        Jn("GRD-JAN-07", T(J("Janela de Correr com Veneziana Lateral", 2400, 1200,
            Colunas(Correr(C(AberturaCelula.Correr), C(AberturaCelula.Correr)).P(2), C(Fixo, Veneziana))), (3000, 1200)));
        Jn("GRD-JAN-08", T(J("Janela Oscilo-Batente com Fixo", 1600, 1400, Colunas(C(OsciloBatente), C())), (1400, 1200)));
        Jn("GRD-JAN-09", T(J("Janela Pivotante entre Fixos", 2600, 2000, Colunas(C(), C(PivoVertical), C()), 600), (2400, 1800)));
        var banheiro = J("Janela de Banheiro Basculante sobre Fixo", 800, 1000, Linhas(C().Mat(Fosco), C(Basculante).Mat(Fosco)), 1500);
        Jn("GRD-JAN-10", T(banheiro, (600, 800)));
        Jn("GRD-JAN-11", T(J("Janela Mosaico de Vidros", 1800, 1800,
            Colunas(Linhas(C().Mat(Canelado), C(Fixo, Cego), C().Mat(Fosco).P(2)).P(2), Linhas(C().Mat(Fosco).P(2), C().Mat(Canelado))), 600), (1500, 1500)));
        Jn("GRD-JAN-12", T(EmMadeira(J("Janela com Treliça e Giro", 1800, 1500,
            Colunas(C(GiroEsquerda), C(Fixo, Trelica).Com(FundoCelula.Vidro), C(GiroDireita)))), (2100, 1500)));
        Jn("GRD-JAN-13", T(J("Janela Gradeada com Maxim-Ar", 1200, 1200, Linhas(C(Fixo, PreenchimentoCelula.Grade).Com(FundoCelula.Vidro), C(MaximAr).Mm(400))), (1000, 1000)));
        Jn("GRD-JAN-15", T(J("Janela de Correr 4 Folhas com Bandeira", 2000, 1400,
            Linhas(Correr(C(Fixo), C(AberturaCelula.Correr), C(AberturaCelula.Correr), C(Fixo)), Colunas(C(Basculante), C(Basculante)).Mm(400))), (2400, 1400)));
        Jn("GRD-JAN-16", T(EmMadeira(J("Janela Colonial de Abrir com Pinázios", 1200, 1200,
            Colunas(C(GiroEsquerda).Div(1, 2), C(GiroDireita).Div(1, 2)))), (1000, 1200)));
        Jn("GRD-JAN-17", T(Preto(J("Janela Minimalista de Correr com Perfil Fino", 2000, 1200,
            Correr(C(AberturaCelula.Correr), C(AberturaCelula.Correr)))), (1500, 1200), (2400, 1400)));
        Jn("GRD-JAN-18", T(Preto(J("Janela Industrial com Basculante Central", 1500, 1200,
            Colunas(C().Div(1, 2), C(Basculante).Div(0, 2), C().Div(1, 2)))), (1200, 1000)));
        Jn("GRD-JAN-19", T(J("Janela de Giro com Brise Ripado Lateral", 2000, 1400,
            Colunas(C(GiroEsquerda), C(GiroDireita), C(Fixo, RipadoVertical).Mm(600))), (1800, 1400)));
        Jn("GRD-JAN-20", T(J("Janela Pivotante Horizontal Grande", 1600, 1600, C(PivoHorizontal)), (1400, 1400)));
        Jn("GRD-JAN-21", T(Preto(J("Janela Panorâmica com Maxim-Ar Inferior", 2400, 1600,
            Linhas(Colunas(C(MaximAr), C(MaximAr), C(MaximAr)).Mm(500), C()), 600)), (3000, 1800)));
        Jn("GRD-JAN-14", T(J("Vitrine com Bandeira Basculante", 3000, 2400,
            Linhas(Colunas(C(), C(), C()), Colunas(C(Basculante), C(Basculante), C(Basculante)).Mm(500)), 400), (3600, 2600)));

        // ---------------- portas
        var portaLeque = P("Porta com Bandeira em Leque", 1000, 2700, C(PortaGiroEsquerda, Almofadado));
        portaLeque.Topo = TopoGrade.ArcoPleno;
        portaLeque.RaiosTopo = 5;
        Pt("GRD-POR-01", T(EmMadeira(portaLeque), (900, 2600)));
        Pt("GRD-POR-02", T(P("Porta com Lateral Ripada e Bandeira", 1600, 2600,
            Linhas(Colunas(C(PortaGiroEsquerda, Vidro), C(Fixo, RipadoVertical).Com(FundoCelula.Vidro).Mm(500)), C().Mm(400))), (1800, 2800)));
        Pt("GRD-POR-03", T(P("Entrada Envidraçada com Laterais e Bandeira", 3000, 2800,
            Linhas(Colunas(C(), C(PortaGiroEsquerda), C(PortaGiroDireita), C()), C().Mm(500))), (3400, 3000)));
        Pt("GRD-POR-04", T(P("Porta Pivotante Ripada com Lateral Canelada", 1800, 2700,
            Colunas(C(PortaPivotante, RipadoVertical).Mm(1100), C().Mat(Canelado))), (2000, 2700)));
        Pt("GRD-POR-05", T(EmMadeira(P("Porta Almofadada 2 Folhas com Bandeira Veneziana", 1600, 2600,
            Linhas(Colunas(C(PortaGiroEsquerda, Almofadado), C(PortaGiroDireita, Almofadado)), C(Fixo, Veneziana).Mm(400)))), (1400, 2500)));
        Pt("GRD-POR-06", T(P("Porta-Janela de Correr com Bandeira", 2000, 2600,
            Linhas(Correr(C(PortaCorrer), C(PortaCorrer)), C().Mm(400))), (2400, 2600)));
        Pt("GRD-POR-07", T(P("Porta de Correr 4 Folhas com Fixos", 3600, 2400,
            Correr(C(Fixo), C(PortaCorrer), C(PortaCorrer), C(Fixo))), (3000, 2400)));
        Pt("GRD-POR-08", T(P("Porta Vaivém de Vidro", 900, 2100, C(PortaVaivem, Vidro)), (800, 2100)));
        Pt("GRD-POR-09", T(EmMadeira(P("Porta Francesa com Pinázios e Bandeira", 1400, 2500,
            Linhas(Colunas(C(PortaGiroEsquerda).Div(1, 4), C(PortaGiroDireita).Div(1, 4)), C().Div(3, 0).Mm(350)))), (1600, 2600)));
        Pt("GRD-POR-10", T(EmMadeira(P("Porta com Laterais de Treliça", 2000, 2400,
            Colunas(C(Fixo, Trelica).Com(FundoCelula.Vidro), C(PortaGiroEsquerda, Cego).Mm(900), C(Fixo, Trelica).Com(FundoCelula.Vidro)))), (2400, 2400)));
        Pt("GRD-POR-11", T(EmMadeira(P("Porta Ripada Horizontal", 900, 2100, C(PortaGiroEsquerda, RipadoHorizontal))), (800, 2100)));
        var ferro = P("Porta de Ferro com Grade e Vidro", 1000, 2200, C(PortaGiroEsquerda, PreenchimentoCelula.Grade).Com(FundoCelula.Vidro));
        ferro.MaterialMarco = "Ferro pintado";
        ferro.MaterialFolha = "Ferro pintado";
        Pt("GRD-POR-12", T(ferro, (900, 2100)));
        // almofadas em grade (divisões da célula = colunas e linhas de almofadas)
        Pt("GRD-POR-13", T(EmMadeira(P("Porta de 6 Almofadas", 900, 2100, C(PortaGiroEsquerda, Almofadado).Div(1, 2))), (800, 2100), (700, 2100)));
        Pt("GRD-POR-14", T(EmMadeira(P("Porta de 4 Almofadas Horizontais", 900, 2100, C(PortaGiroEsquerda, Almofadado).Div(0, 3))), (800, 2100)));
        Pt("GRD-POR-15", T(EmMadeira(P("Porta Dupla Colonial com Bandeira", 1600, 2500,
            Linhas(Colunas(C(PortaGiroEsquerda, Almofadado).Div(0, 2), C(PortaGiroDireita, Almofadado).Div(0, 2)), C().Div(3, 0).Mm(400)))), (1400, 2500)));
        Pt("GRD-POR-17", T(Preto(P("Porta Minimalista de Alumínio Preto com Vidro", 900, 2400, C(PortaGiroEsquerda, Vidro))), (800, 2400), (900, 2700)));
        Pt("GRD-POR-18", T(Preto(P("Porta Industrial com Pinázios", 900, 2200, C(PortaGiroEsquerda, Vidro).Div(1, 3))), (800, 2100)));
        Pt("GRD-POR-19", T(Preto(P("Porta de Correr Industrial com Pinázios 2 Folhas", 1800, 2400,
            Correr(C(PortaCorrer, Vidro).Div(1, 3), C(PortaCorrer, Vidro).Div(1, 3)))), (1600, 2200), (2400, 2600)));
        Pt("GRD-POR-20", T(EmMadeira(P("Porta Pivotante Ripada Vertical", 1200, 2600, C(PortaPivotante, RipadoVertical))), (1000, 2400), (1400, 2800)));
        Pt("GRD-POR-21", T(Preto(P("Porta de Vidro Canelado com Quadro Preto", 800, 2100, C(PortaGiroEsquerda, Vidro).Mat(Canelado))), (700, 2100), (900, 2100)));
        Pt("GRD-POR-16", T(P("Porta de Correr 4 Folhas com Bandeira", 3000, 2600,
            Linhas(Correr(C(Fixo), C(PortaCorrer), C(PortaCorrer), C(Fixo)), Colunas(C(Basculante), C(), C(Basculante)).Mm(400))), (2400, 2600)));

        // ---------------- parede cortina: divisórias, janelas e portas
        Ct("GRD-DIV-01", Cortina(J("Painel Ripado com Vidro Canelado", 1200, 2700,
            Linhas(C(Fixo, RipadoVertical).Mm(800), Colunas(C().Mat(Canelado).P(2), C(Fixo, RipadoVertical)), C(Fixo, RipadoVertical).Mm(700))), TipoEsquadria.Painel));
        Ct("GRD-DIV-02", Cortina(J("Painel Mosaico de Vidros", 1200, 2700,
            Colunas(Linhas(C().Mat(Canelado), C().Mat(Fosco).P(2), C().Mat(Canelado)), Linhas(C().Mat(Fosco).P(2), C().Mat(Canelado)))), TipoEsquadria.Painel));
        Ct("GRD-DIV-03", Cortina(J("Painel Ripado Vertical", 1200, 2700, C(Fixo, RipadoVertical)), TipoEsquadria.Painel));
        Ct("GRD-DIV-04", Cortina(J("Painel de Treliça", 1200, 2700, C(Fixo, Trelica).Div(5, 8)), TipoEsquadria.Painel));
        Ct("GRD-COR-01", Cortina(J("Janela Projetante sobre Fixo para Cortina", 1500, 2000, Linhas(C(), C(MaximAr).Mm(700))), TipoEsquadria.Janela));
        Ct("GRD-COR-02", Cortina(P("Porta com Bandeira para Cortina", 1200, 3000, Linhas(C(PortaGiroEsquerda, Vidro), C().Mm(700))), TipoEsquadria.Porta));
        Ct("GRD-COR-03", Cortina(EmMadeira(J("Janela de Madeira com Ripado para Cortina", 1200, 2600,
            Linhas(C(Fixo, RipadoVertical).Com(FundoCelula.Vidro), C(MaximAr).Mm(1100)))), TipoEsquadria.Janela));
        Ct("GRD-COR-04", Cortina(P("Porta de Correr com Bandeira para Cortina", 2400, 2600,
            Linhas(Correr(C(PortaCorrer), C(PortaCorrer)), C().Mm(400))), TipoEsquadria.Porta));
        return l;
    }

    /// <summary>Cópia editável do modelo pronto, ou nulo se o código não for de grade.</summary>
    public static GradeEsquadria? Grade(string id) => Modelos.FirstOrDefault(m => m.Id == id).Grade?.Copiar();

    public static IEnumerable<Receita> Todas()
    {
        foreach (var (id, g, item) in Modelos)
        {
            var nomeItem = g.Nome.StartsWith("Vetra ", StringComparison.Ordinal) ? g.Nome[6..] : g.Nome;
            var b = ConstrutorGrade.Construtor(g, id);
            b.Cobre(item, nomeItem);
            b.Receita.Etiquetas.Add("modelo de grade");
            yield return b.Construir();
        }
    }
}
