using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Ampliação do catálogo (versão 1.1): modelos levantados em catálogos de fabricantes, normas e guias técnicos —
/// porta camarão, holandesa, com painel lateral, corta-fogo, acústica, celeiro, elevar e correr, empilhável,
/// alçapão; bay e bow window, palladiana, rosácea, lanceta, sobrancelha, clerestório, envidraçamento de sacada;
/// escotilha, exaustor de fumaça, coberturas de átrio, monitor; spandrel, shadow box e painéis com brise.
/// </summary>
public static class Ampliacao
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;
    private const string Y0 = Receita.OrigemY;

    // =================================================================== portas

    internal static ReceitaBuilder Camarao(string id, string nome, int folhas)
    {
        var b = Portas.Base(id, nome, "Porta camarão", folhas switch
            {
                2 => "Porta camarão: duas folhas articuladas que se dobram para um lado, sem ocupar o raio de giro.",
                4 => "Porta camarão de quatro folhas: dois pares articulados com abertura central.",
                _ => $"Porta dobrável de vidro com {folhas} folhas articuladas aos pares (abre o vão inteiro para varanda, área gourmet ou loja).",
            },
            ModeloFamilia.Porta, folhas switch { 2 => 800, 4 => 1600, _ => 3600 });
        b.Comprimento("Sanfona_Profundidade", 250, grupo: GrupoParametro.Construcao, descricao: "Profundidade do símbolo de dobra em planta.")
         .Padrao("Dobradicas", 0).Padrao("Tipo_Folha", 7).Padrao("Folha_Espessura", 25).Padrao("Guarnicao", 0)
         .PadraoTexto("Material_Folha", "Alumínio branco").PadraoTexto("Material_Batente", "Alumínio branco");
        if (folhas > 4)
        {
            Portas.FolhasBasicas(b);
            b.Padrao("Tipo_Folha", 4).Padrao("Altura", 2400).Padrao("Folha_Espessura", 45).Padrao("Montante_Folha", 70)
             .PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa");
        }
        b.Meta("Dobrável (camarão)", folhas, "camarão", "bifold", "dobrável", "lambril", "palheta");
        var q = Portas.Planos(b);
        Portas.Batente(b, q, batedor: false);
        var bordas = new List<string> { q.XL0 };
        for (var k = 1; k < folhas; k++) bordas.Add(b.Fracao(Eixo.X, q.XL0, q.XL1, k, folhas));
        bordas.Add(q.XL1);
        var yz = b.Y(q.YF0, "-Sanfona_Profundidade");
        for (var k = 0; k < folhas; k++)
        {
            var a = k == 0 ? bordas[0] : b.X(bordas[k], "Folga / 2");
            var c = k == folhas - 1 ? bordas[^1] : b.X(bordas[k + 1], "-Folga / 2");
            var dob = k % 2 == 0 ? Dobradica.Esquerda : Dobradica.Direita;
            var r = new RetXZ(a, c, q.ZL0, q.ZL1);
            Portas.Folha(b, $"Folha {k + 1}", r, q.YF0, q.YF1, dob, ocultarPlanta: true, dobradicas: false, extras: folhas <= 4);
            b.SimboloAbertura($"Abertura folha {k + 1}", r, TipoFolha.Giro, dob, null);
        }
        // pares dobrados em planta: "V" com vértice na articulação
        for (var p = 0; p < folhas; p += 2)
            b.Simbolo($"Dobra par {p / 2 + 1}", VistaSimbolo.Planta, Contorno.Em(bordas[p], q.YF0).Linha(bordas[p + 1], yz).Linha(bordas[p + 2], q.YF0));
        var lg = folhas switch { 2 => 800, 4 => 1600, _ => 3600 };
        b.TipoMedidas().TipoMedidas(("Largura", lg - lg / 8)).TipoMedidas(("Largura", lg + lg / 8));
        return b;
    }

    internal static ReceitaBuilder Holandesa()
    {
        var b = Portas.Base("POR-HOL", "Vetra Porta Holandesa", "Porta holandesa",
            "Folha dividida horizontalmente em duas metades que abrem de forma independente (meia-porta).", ModeloFamilia.Porta, 900);
        b.Comprimento("Divisao_Altura", 1050, grupo: GrupoParametro.Construcao, descricao: "Altura da divisão entre as meias-folhas.", coluna: true)
         .PadraoTexto("Uso", "Externa");
        b.Meta("Giro (holandesa)", 1, "meia-porta", "dutch door", "porta de cocheira");
        var q = Portas.Planos(b);
        Portas.Batente(b, q);
        var zd = b.Z("Divisao_Altura");
        var inf = new RetXZ(q.XL0, q.XL1, q.ZL0, b.Z(zd, "-Folga / 2"));
        var sup = new RetXZ(q.XL0, q.XL1, b.Z(zd, "Folga / 2"), q.ZL1);
        Portas.Folha(b, "Meia-folha inferior", inf, q.YF0, q.YF1, Dobradica.Esquerda, ocultarPlanta: true, visor: false);
        Portas.Folha(b, "Meia-folha superior", sup, q.YF0, q.YF1, Dobradica.Esquerda, ocultarPlanta: true, protecao: false);
        b.SimboloGiroPlanta("Giro", q.XL0, q.XL1, q.YF0, true, null);
        b.SimboloAbertura("Abertura inferior", inf, TipoFolha.Giro, Dobradica.Esquerda, null);
        b.SimboloAbertura("Abertura superior", sup, TipoFolha.Giro, Dobradica.Esquerda, null);
        b.TipoMedidas().TipoMedidas(("Largura", 800)).TipoMedidas(("Largura", 1000));
        return b;
    }

    internal static ReceitaBuilder ComLaterais(int laterais, string? id = null, string? nome = null, string? descricao = null, string? grupo = null,
        Action<ReceitaBuilder>? ajustes = null)
    {
        id ??= laterais == 1 ? "POR-LAT-1" : "POR-LAT-2";
        var b = Portas.Base(id, nome ?? (laterais == 1 ? "Vetra Porta com Painel Lateral" : "Vetra Porta com Dois Painéis Laterais"), grupo ?? "Porta com painel lateral",
            descricao ?? "Porta de giro com painel lateral fixo (vidro ou cheio) no mesmo batente; bandeira opcional sobre o conjunto.", ModeloFamilia.Porta,
            laterais == 1 ? 1300 : 1800);
        b.Comprimento("Lateral_Largura", 400, coluna: true, descricao: "Largura de cada painel lateral.")
         .SimNao("Lateral_Vidro", true, "Painel lateral de vidro (senão, painel cheio).")
         .Padrao("Tipo_Folha", 4).PadraoTexto("Uso", "Externa");
        ajustes?.Invoke(b);
        b.Meta("Giro", 1, "sidelight", "painel lateral", "visor lateral");
        var q = Portas.Planos(b);
        Portas.Batente(b, q);
        var est = Est(SubcategoriaVetra.Moldura, "Material_Batente");
        var me1 = b.X(q.XEi, "Lateral_Largura");
        var me2 = b.X(me1, "Batente_Face");
        b.Caixa("Montante esquerdo", Eixo.Y, (me1, me2), (q.YA, q.YB), (Z0, q.ZTi), est);
        void Lateral(string nome, string xa, string xc)
        {
            var r = new RetXZ(xa, xc, q.ZL0, q.ZL1);
            b.Vidro(nome + " vidro", r, q.YA, "Batente_Prof", "Vidro_Espessura", "Material_Vidro", "Lateral_Vidro");
            b.CaixaXZ(nome + " cheio", r, q.YF0, q.YF1, Est(SubcategoriaVetra.Painel, "Material_Folha", "not(Lateral_Vidro)"));
        }
        Lateral("Painel lateral esquerdo", q.XEi, me1);
        var xl1 = q.XL1;
        if (laterais == 2)
        {
            var md1 = b.X(q.XDi, "-Lateral_Largura");
            var md2 = b.X(md1, "-Batente_Face");
            b.Caixa("Montante direito", Eixo.Y, (md2, md1), (q.YA, q.YB), (Z0, q.ZTi), est);
            Lateral("Painel lateral direito", md1, q.XDi);
            xl1 = b.X(md2, "-Folga");
        }
        var xl0 = b.X(me2, "Folga");
        var rf = new RetXZ(xl0, xl1, q.ZL0, q.ZL1);
        Portas.Folha(b, "Folha", rf, q.YF0, q.YF1, Dobradica.Esquerda, ocultarPlanta: true);
        b.SimboloGiroPlanta("Giro", xl0, xl1, q.YF0, true, null);
        b.SimboloAbertura("Abertura", rf, TipoFolha.Giro, Dobradica.Esquerda, null);
        var lg = b.AvaliarPadrao().Numero("Largura");
        b.TipoMedidas().TipoMedidas(("Largura", lg + (laterais == 1 ? 200 : 400)));
        return b;
    }

    internal static ReceitaBuilder Alcapao()
    {
        var b = new ReceitaBuilder("POR-ALC", "Vetra Alçapão de Inspeção", CategoriaVetra.Porta, ModeloFamilia.BaseadaEmFace, "Alçapão / acesso técnico",
            "Alçapão embutido para piso, forro ou parede (baseado em face): moldura, tampa nivelada e recorte do hospedeiro.");
        b.Comprimento("Largura", 600, coluna: true, min: 200).Comprimento("Comprimento", 600, coluna: true, min: 200)
         .Comprimento("Moldura_Face", 30, grupo: GrupoParametro.Construcao).Comprimento("Moldura_Prof", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Tampa_Espessura", 25, grupo: GrupoParametro.Construcao).Comprimento("Folga", 3, grupo: GrupoParametro.Construcao)
         .Comprimento("Corte_Prof", 400, grupo: GrupoParametro.Construcao, descricao: "Profundidade do recorte no hospedeiro.")
         .SimNao("Puxador", true).Comprimento("Puxador_Tamanho", 60, grupo: GrupoParametro.Construcao)
         .Material("Material_Moldura", "Alumínio anodizado").Material("Material_Folha", "Gesso acartonado").Material("Material_Ferragem", "Aço inox")
         .Inteiro("Resistencia_Fogo", 0, 0, 240, "Resistência ao fogo em minutos.", grupo: GrupoParametro.Dados)
         .Texto("Uso", "Acesso técnico").Texto("Fabricante", "").Texto("Modelo", "")
         .DadosBim(Comuns.OmniPortas, Comuns.UniPortasInternas);
        b.Meta("Alçapão", 1, "alçapão", "inspeção", "forro", "piso", "acesso técnico", "portinhola");
        b.Cobre("Alçapão de piso e de forro (acesso técnico)");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var ya = b.Y("-Comprimento / 2");
        var yb = b.Y("Comprimento / 2");
        var xi0 = b.X(xe, "Moldura_Face");
        var xi1 = b.X(xd, "-Moldura_Face");
        var yi0 = b.Y(ya, "Moldura_Face");
        var yi1 = b.Y(yb, "-Moldura_Face");
        b.Extrusao("Moldura", Eixo.Z, b.Z("-Moldura_Prof"), Z0, Contorno.Retangulo(xe, xd, ya, yb), Est(SubcategoriaVetra.Moldura, "Material_Moldura"),
            Contorno.Retangulo(xi0, xi1, yi0, yi1));
        var tx0 = b.X(xi0, "Folga");
        var tx1 = b.X(xi1, "-Folga");
        var ty0 = b.Y(yi0, "Folga");
        var ty1 = b.Y(yi1, "-Folga");
        b.Caixa("Tampa", Eixo.Z, (tx0, tx1), (ty0, ty1), (b.Z("-Tampa_Espessura"), Z0), Est(SubcategoriaVetra.Folha, "Material_Folha"));
        b.Caixa("Puxador", Eixo.Z, (b.X("-Puxador_Tamanho / 2"), b.X("Puxador_Tamanho / 2")), (b.Y(ty1, "-Puxador_Tamanho"), ty1), (Z0, b.Z("Puxador_Tamanho / 4")),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Puxador", fino: true));
        b.Caixa("Recorte do hospedeiro", Eixo.Z, (xe, xd), (ya, yb), (b.Z("-Corte_Prof"), b.Z("Folga")), EstiloForma.Corte);
        b.Simbolo("Tampa diagonal 1", VistaSimbolo.Planta, Contorno.Em(tx0, ty0).Linha(tx1, ty1));
        b.Simbolo("Tampa diagonal 2", VistaSimbolo.Planta, Contorno.Em(tx0, ty1).Linha(tx1, ty0));
        b.TipoMedidas().TipoMedidas(("Largura", 400), ("Comprimento", 400)).TipoMedidas(("Largura", 800), ("Comprimento", 800));
        return b;
    }

    public static IEnumerable<Receita> Portas_()
    {
        yield return Camarao("POR-CAM-2", "Vetra Porta Camarão 2 Folhas", 2)
            .Cobre("1.14 Novos modelos de portas", "Porta camarão (2 folhas dobráveis para um lado)", "Folha palheta (semi-ventilada)", "Folha lambril (réguas horizontais)",
                "Folha ripada (réguas verticais)", "Folha meio vidro").Construir();
        yield return Camarao("POR-CAM-4", "Vetra Porta Camarão 4 Folhas", 4).Cobre("Porta camarão (4 folhas, abertura central)").Construir();
        yield return Holandesa().Cobre("Porta holandesa (meia-porta)").Construir();
        yield return ComLaterais(1).Cobre("Porta com painel lateral fixo (1 lado)").Construir();
        yield return ComLaterais(2).Cobre("Porta com painéis laterais fixos (2 lados)").Construir();
        yield return Portas.PortaGiro("POR-PCF-1", "Vetra Porta Corta-Fogo 1 Folha", "Porta corta-fogo",
                "Porta corta-fogo (PCF) de aço com barra antipânico e mola aérea.", 1, ajustes: CortaFogo)
            .Meta("Giro", 1, "PCF", "corta-fogo", "emergência", "antipânico").Cobre("Porta corta-fogo (PCF) 1 e 2 folhas").Construir();
        yield return Portas.PortaGiro("POR-PCF-2", "Vetra Porta Corta-Fogo 2 Folhas", "Porta corta-fogo",
                "Porta corta-fogo (PCF) dupla de aço com barras antipânico e molas aéreas.", 2, ajustes: CortaFogo)
            .Meta("Giro", 2, "PCF", "corta-fogo", "emergência", "antipânico").Cobre("Porta corta-fogo (PCF) 1 e 2 folhas").Construir();
        yield return Portas.PortaGiro("POR-ACU", "Vetra Porta Acústica", "Porta acústica",
                "Porta acústica com folha espessa, soleira e vedação; índice Rw informado.", 1,
                ajustes: b => b.Padrao("Folha_Espessura", 60).Padrao("Batente_Face", 60).Padrao("Soleira", 1).Padrao("Isolamento_Acustico_Rw", 40)
                    .PadraoTexto("Uso", "Acústica").Padrao("Largura", 900))
            .Meta("Giro", 1, "acústica", "estúdio", "isolamento").Cobre("Porta acústica").Construir();
        yield return Portas.PortaCorrerSobrepor("POR-CEL-1", "Vetra Porta Celeiro 1 Folha", "Porta celeiro",
                "Porta de correr aparente estilo celeiro com trilho e rodízios à vista.", 1, celeiro: true)
            .Meta("Correr", 1, "barn door", "celeiro", "trilho aparente").Cobre("Porta celeiro (barn door) 1 e 2 folhas").Construir();
        yield return Portas.PortaCorrerSobrepor("POR-CEL-2", "Vetra Porta Celeiro 2 Folhas", "Porta celeiro",
                "Duas folhas de correr estilo celeiro, abertura central.", 2, celeiro: true)
            .Meta("Correr", 2, "barn door", "celeiro").Cobre("Porta celeiro (barn door) 1 e 2 folhas").Construir();
        yield return Portas.PortaCorrerNoVao("POR-ELC-2", "Vetra Porta Elevar e Correr 2 Folhas", "Porta elevar e correr",
                "Sistema elevar e correr (lift and slide): uma folha de correr pesada e um fixo, soleira rebaixada.",
                new[] { new Portas.FolhaCorrer(TipoFolha.Fixo, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0) }, ajustes: ElevarCorrer)
            .Meta("Correr", 2, "lift and slide", "elevar e correr").Cobre("Porta elevar e correr (lift and slide)").Construir();
        yield return Portas.PortaCorrerNoVao("POR-ELC-4", "Vetra Porta Elevar e Correr 4 Folhas", "Porta elevar e correr",
                "Elevar e correr com duas folhas centrais de correr e dois fixos.",
                new[] { new Portas.FolhaCorrer(TipoFolha.Fixo, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0), new Portas.FolhaCorrer(TipoFolha.Correr, 0), new Portas.FolhaCorrer(TipoFolha.Fixo, 1) },
                ajustes: b => { ElevarCorrer(b); b.Padrao("Largura", 4800); })
            .Meta("Correr", 4, "lift and slide", "elevar e correr").Cobre("Porta elevar e correr (lift and slide)").Construir();
        yield return Portas.PortaCorrerNoVao("POR-EMP-6", "Vetra Porta de Correr Empilhável 6 Folhas", "Porta de correr",
                "Seis folhas em três trilhos que se empilham nas laterais (multi-slide), abertura central.",
                new[]
                {
                    new Portas.FolhaCorrer(TipoFolha.Correr, 2), new Portas.FolhaCorrer(TipoFolha.Correr, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0),
                    new Portas.FolhaCorrer(TipoFolha.Correr, 0), new Portas.FolhaCorrer(TipoFolha.Correr, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 2),
                },
                ajustes: b => b.Padrao("Largura", 4200).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado")
                    .PadraoTexto("Uso", "Externa"))
            .Meta("Correr", 6, "empilhável", "multi-slide", "stacking").Cobre("Porta de correr empilhável (multi-slide)").Construir();
        yield return Alcapao().Construir();
    }

    private static void CortaFogo(ReceitaBuilder b) =>
        b.Padrao("Antipanico", 1).Padrao("Mola_Aerea", 1).Padrao("Resistencia_Fogo", 60).Padrao("Folha_Espessura", 50).Padrao("Batente_Face", 50)
         .Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Aço pintado").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Uso", "Saída de emergência");

    private static void ElevarCorrer(ReceitaBuilder b) =>
        b.Padrao("Folha_Espessura", 70).Padrao("Batente_Prof", 220).Padrao("Montante_Folha", 120).Padrao("Transpasse", 80).Padrao("Soleira", 1)
         .Padrao("Soleira_Espessura", 15).Padrao("Largura", 3000).Padrao("Altura", 2400).Padrao("Tipo_Folha", 4)
         .PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa");

    // =================================================================== janelas salientes (bay / bow)

    /// <summary>
    /// Janela saliente (bay/bow) projetada para fora da parede: montantes nos vértices, vidros e quadros
    /// em cada painel (inclinados por constantes exatas), base e cobertura.
    /// </summary>
    /// <param name="direcoes">Direção (cos, sen) de cada painel, da esquerda para a direita.</param>
    /// <param name="comprimentos">Comprimento de cada painel (fórmula).</param>
    internal static ReceitaBuilder JanelaSaliente(string id, string nome, string descricao, (string C, string S)[] direcoes, string[] comprimentos,
        Action<ReceitaBuilder> parametros)
    {
        var b = Janelas.Base(id, nome, "Bay window / bow window", descricao, ModeloFamilia.Janela, 2400, 1500);
        b.Comprimento("Parede_Espessura", 150, grupo: GrupoParametro.Construcao, instancia: true, descricao: "Espessura da parede (a janela se projeta a partir da face externa).")
         .Comprimento("Base_Espessura", 120, grupo: GrupoParametro.Construcao, descricao: "Espessura da base (assento/peitoril da saliência).")
         .Comprimento("Cobertura_Espessura", 120, grupo: GrupoParametro.Construcao)
         .Material("Material_Base", "Madeira").Material("Material_Cobertura", "Chapa metálica")
         .Padrao("Peitoril_Externo", 0).Padrao("Marco_Face", 50).Padrao("Montante", 60);
        parametros(b);
        var zt = b.Z("Altura");
        var y0 = b.Y("Parede_Espessura / 2");
        // vértices: x absoluto, y relativo à face externa
        var vx = new List<string> { "-Largura / 2" };
        var vy = new List<string> { "0" };
        for (var i = 0; i < direcoes.Length; i++)
        {
            vx.Add(Canonica($"({vx[i]}) + ({comprimentos[i]}) * ({direcoes[i].C})"));
            vy.Add(Canonica($"({vy[i]}) + ({comprimentos[i]}) * ({direcoes[i].S})"));
        }
        vx[^1] = "Largura / 2";
        vy[^1] = "0";
        string PX(string e) => b.X(e);
        string PY(string e) => b.Y(y0, e);
        var estE = Est(SubcategoriaVetra.Moldura, "Material_Marco");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        // base e cobertura (polígono da saliência fechado pela face da parede)
        var pts = vx.Select((x, i) => (PX(x), PY(vy[i]))).ToArray();
        b.Extrusao("Base", Eixo.Z, b.Z("-Base_Espessura"), Z0, Contorno.Poligono(pts), Est(SubcategoriaVetra.Peitoril, "Material_Base"));
        b.Extrusao("Cobertura", Eixo.Z, zt, b.Z(zt, "Cobertura_Espessura"), Contorno.Poligono(pts), Est(SubcategoriaVetra.Estrutura, "Material_Cobertura"));
        // montantes nos vértices
        for (var i = 0; i < vx.Count; i++)
        {
            var cx = PX(vx[i]);
            var cy = PY(vy[i]);
            b.Caixa($"Montante {i + 1}", Eixo.Z, (b.X(cx, "-Montante / 2"), b.X(cx, "Montante / 2")), (b.Y(cy, "-Montante / 2"), b.Y(cy, "Montante / 2")), (Z0, zt), estE);
        }
        // painéis: vidro e quadros inferior/superior perpendiculares à direção de cada painel
        for (var i = 0; i < direcoes.Length; i++)
        {
            var (c, sn) = direcoes[i];
            Contorno Faixa(string meia)
            {
                // A ± n·meia, B ± n·meia, com n = (−sen, cos)
                string X(int v, int lado) => PX(Canonica($"({vx[v]}) - ({lado}) * ({sn}) * ({meia})"));
                string Y(int v, int lado) => PY(Canonica($"({vy[v]}) + ({lado}) * ({c}) * ({meia})"));
                return Contorno.Poligono((X(i, 1), Y(i, 1)), (X(i, -1), Y(i, -1)), (X(i + 1, -1), Y(i + 1, -1)), (X(i + 1, 1), Y(i + 1, 1)));
            }
            b.Extrusao($"Vidro {i + 1}", Eixo.Z, b.Z("Marco_Face"), b.Z(zt, "-Marco_Face"), Faixa("Vidro_Espessura / 2"), estV);
            b.Extrusao($"Quadro inferior {i + 1}", Eixo.Z, Z0, b.Z("Marco_Face"), Faixa("Marco_Prof / 2"), estE);
            b.Extrusao($"Quadro superior {i + 1}", Eixo.Z, b.Z(zt, "-Marco_Face"), zt, Faixa("Marco_Prof / 2"), estE);
        }
        b.Verga(b.X("-Largura / 2"), b.X("Largura / 2"), zt, b.Y("-Parede_Espessura / 2"), y0, null);
        b.TipoMedidas().TipoMedidas(("Largura", 3000));
        return b;
    }

    private static readonly string R3 = "sqrt(3) / 2";
    private static readonly string R2 = "sqrt(2) / 2";
    private const string C15 = "(sqrt(6) + sqrt(2)) / 4";
    private const string S15 = "(sqrt(6) - sqrt(2)) / 4";

    internal static ReceitaBuilder Bay(int angulo)
    {
        var (c, s, cot) = angulo switch { 30 => (R3, "1 / 2", "sqrt(3)"), 45 => (R2, R2, "1"), _ => ("0", "1", "0") };
        var lado = $"Projecao / ({s})";
        var centro = $"Largura - 2 * Projecao * ({cot})";
        return JanelaSaliente($"JAN-BAY-{angulo}", angulo == 90 ? "Vetra Janela Box Bay 90°" : $"Vetra Bay Window {angulo}°",
                angulo == 90
                    ? "Janela saliente em caixa (box bay / janela de jardim): laterais a 90° da parede."
                    : $"Bay window: painel central e duas laterais a {angulo}° projetadas para fora da parede.",
                new[] { (c, s), ("1", "0"), (c, $"-({s})") }, new[] { lado, centro, lado },
                b => b.Comprimento("Projecao", angulo == 90 ? 450 : 500, coluna: true, descricao: "Quanto a janela avança além da face externa da parede."))
            .Meta("Fixa", 3, "bay window", "janela saliente", angulo == 90 ? "box bay" : "bay", "janela de jardim");
    }

    internal static ReceitaBuilder Bow()
    {
        const string soma = "(sqrt(3) + (sqrt(6) + sqrt(2)) / 2 + 1)";
        return JanelaSaliente("JAN-BOW", "Vetra Bow Window 5 Painéis", "Bow window: cinco painéis em curva suave (15° entre painéis), projetada para fora.",
                new[] { (R3, "1 / 2"), (C15, S15), ("1", "0"), (C15, $"-({S15})"), (R3, "-1 / 2") },
                Enumerable.Repeat("Painel_Comprimento", 5).ToArray(),
                b => b.Comprimento("Painel_Comprimento", 0, $"Largura / {soma}", GrupoParametro.Construcao, descricao: "Comprimento de cada painel (calculado)."))
            .Meta("Fixa", 5, "bow window", "janela saliente", "curva");
    }

    // =================================================================== palladiana e rosácea

    internal static ReceitaBuilder Palladiana()
    {
        var b = Janelas.Base("JAN-PAL", "Vetra Janela Palladiana", "Formas especiais",
            "Conjunto palladiano: janela central alta em arco pleno ladeada por duas janelas retangulares.", ModeloFamilia.Janela, 2400, 2000, substituirAbertura: true);
        b.Comprimento("Largura_Central", 1000, coluna: true, descricao: "Largura do vão central em arco.")
         .Comprimento("Altura_Lateral", 1200, coluna: true, descricao: "Altura dos vãos laterais.")
         .Comprimento("Corte_Prof", 1000, grupo: GrupoParametro.Construcao);
        b.Meta("Fixa", 3, "palladiana", "serliana", "arco").Cobre("Palladiana (central em arco + laterais)");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var zs = b.Z("Altura - Largura_Central / 2");
        var zl = b.Z("Altura_Lateral");
        var xc0 = b.X("-Largura_Central / 2");
        var xc1 = b.X("Largura_Central / 2");
        Contorno Externo()
        {
            var c = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zl).Linha(xc1, zl).Linha(xc1, zs);
            b.ArcoComBojo(c, new Vertice(xc1, zs), new Vertice(xc0, zs), "Largura_Central / 2", new Vertice(X0, zt));
            return c.Linha(xc0, zl).Linha(xe, zl).Fechar();
        }
        var z0i = b.Z("Marco_Face");
        var zli = b.Z(zl, "-Marco_Face");
        var ce0 = b.X(xc0, "-Montante / 2");
        var ce1 = b.X(xc0, "Montante / 2");
        var cd0 = b.X(xc1, "-Montante / 2");
        var cd1 = b.X(xc1, "Montante / 2");
        Contorno FuroEsq() => Contorno.Retangulo(b.X(xe, "Marco_Face"), ce0, z0i, zli);
        Contorno FuroDir() => Contorno.Retangulo(cd1, b.X(xd, "-Marco_Face"), z0i, zli);
        Contorno FuroCentro()
        {
            var c = Contorno.Em(ce1, z0i).Linha(cd0, z0i).Linha(cd0, zs);
            b.ArcoComBojo(c, new Vertice(cd0, zs), new Vertice(ce1, zs), "Largura_Central / 2 - Montante / 2", new Vertice(X0, b.Z(zt, "-Montante / 2")));
            return c.Fechar();
        }
        var ya = b.Y("-Marco_Prof / 2");
        var yb = b.Y(ya, "Marco_Prof");
        b.Extrusao("Marco", Eixo.Y, ya, yb, Externo(), Est(SubcategoriaVetra.Moldura, "Material_Marco"), FuroEsq(), FuroCentro(), FuroDir());
        b.Extrusao("Recorte da parede", Eixo.Y, b.Y("-Corte_Prof / 2"), b.Y("Corte_Prof / 2"), Externo(), EstiloForma.Corte);
        var yv0 = b.Y(ya, "(Marco_Prof - Vidro_Espessura) / 2");
        var yv1 = b.Y(yv0, "Vidro_Espessura");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        b.Extrusao("Vidro esquerdo", Eixo.Y, yv0, yv1, FuroEsq(), estV);
        b.Extrusao("Vidro central", Eixo.Y, yv0, yv1, FuroCentro(), estV);
        b.Extrusao("Vidro direito", Eixo.Y, yv0, yv1, FuroDir(), estV);
        b.Caixa("Peitoril externo", Eixo.X, (b.X(xe, "-Peitoril_Aba"), b.X(xd, "Peitoril_Aba")), (ya, b.Y(yb, "Peitoril_Projecao")),
            (b.Z("-Peitoril_Espessura"), Z0), Est(SubcategoriaVetra.Peitoril, "Material_Peitoril", "Peitoril_Externo"));
        b.Verga(xe, xd, zt, ya, yb, Z0);
        b.TipoMedidas().TipoMedidas(("Largura", 3000), ("Largura_Central", 1200), ("Altura", 2400));
        return b;
    }

    internal static ReceitaBuilder Rosacea()
    {
        var b = Janelas.JanelaForma("JAN-ROS", "Vetra Janela Rosácea", "Janela circular com raios (rosácea) e anel central.", Janelas.Forma.Redonda,
            b => b.Padrao("Largura", 1200).Comprimento("Anel_Raio", 150, grupo: GrupoParametro.Construcao, descricao: "Raio externo do anel central."));
        b.Meta("Fixa", 1, "rosácea", "rose window", "óculo", "vitral").Cobre("Rosácea (circular com raios)");
        var zc = b.Z("Largura / 2");
        var ya = b.Y("-Marco_Prof / 2");
        var yf0 = b.Y(ya, "(Marco_Prof - Folha_Prof) / 2");
        var yf1 = b.Y(yf0, "Folha_Prof");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Marco");
        var ri = "Largura / 2 - Marco_Face";
        foreach (var (ang, c, s) in new[] { (0, "1", "0"), (45, R2, R2), (90, "0", "1"), (135, $"-({R2})", R2) })
        {
            // barra diametral girada: pontos ±ri·d ± (b/2)·n, com d = (c, s) e n = (−s, c)
            string X(int a, int l) => b.X(Canonica($"{a} * ({ri}) * ({c}) - {l} * ({s}) * Barra_Largura / 2"));
            string Z(int a, int l) => b.Z(zc, Canonica($"{a} * ({ri}) * ({s}) + {l} * ({c}) * Barra_Largura / 2"));
            b.Extrusao($"Raio {ang}°", Eixo.Y, yf0, yf1, Contorno.Poligono((X(-1, -1), Z(-1, -1)), (X(1, -1), Z(1, -1)), (X(1, 1), Z(1, 1)), (X(-1, 1), Z(-1, 1))), est);
        }
        Contorno Circulo(string r)
        {
            var x0 = b.X($"-({r})");
            var x1 = b.X(r);
            var c = Contorno.Em(x0, zc);
            b.ArcoComBojo(c, new Vertice(x0, zc), new Vertice(x1, zc), r, new Vertice(X0, b.Z(zc, r)));
            b.ArcoComBojo(c, new Vertice(x1, zc), new Vertice(x0, zc), r, new Vertice(X0, b.Z(zc, $"-({r})")));
            return c;
        }
        b.Extrusao("Anel central", Eixo.Y, yf0, yf1, Circulo("Anel_Raio"), est, Circulo("Anel_Raio - Barra_Largura"));
        return b;
    }

    // =================================================================== janela dobrável e envidraçamento de sacada

    internal static ReceitaBuilder Envidracamento()
    {
        var b = Janelas.Base("JAN-ENV", "Vetra Envidraçamento de Sacada", "Envidraçamento de sacada",
            "Painéis de vidro sem caixilho que deslizam em trilhos superior e inferior e giram para estacionar (sistema europeu, NBR 16259).",
            ModeloFamilia.Janela, 3000, 1500);
        b.Inteiro("Paineis", 6, 2, 10, "Quantidade de painéis de vidro.", coluna: true)
         .Comprimento("Trilho_Altura", 40, grupo: GrupoParametro.Construcao).Comprimento("Trilho_Profundidade", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Folga_Painel", 3, grupo: GrupoParametro.Construcao)
         .Padrao("Peitoril_Externo", 0).Padrao("Vidro_Espessura", 8).PadraoTexto("Tipo_Vidro", "Temperado ou laminado 8 mm (NBR 16259 / NBR 14697)");
        b.Meta("Correr", 6, "cortina de vidro", "envidraçamento", "sacada", "sistema europeu", "varanda").Cobre("Envidraçamento de sacada (cortina de vidro)");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var ya = b.Y("-Trilho_Profundidade / 2");
        var yb = b.Y("Trilho_Profundidade / 2");
        var zr0 = b.Z("Trilho_Altura");
        var zr1 = b.Z(zt, "-Trilho_Altura");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Marco");
        b.Caixa("Trilho inferior", Eixo.X, (xe, xd), (ya, yb), (Z0, zr0), est);
        b.Caixa("Trilho superior", Eixo.X, (xe, xd), (ya, yb), (zr1, zt), est);
        var d = b.Dist(xe, xd);
        var yv0 = b.Y("-Vidro_Espessura / 2");
        var yv1 = b.Y("Vidro_Espessura / 2");
        for (var i = 1; i <= 10; i++)
        {
            var x0 = i == 1 ? xe : b.X(xe, Canonica($"({d}) * {i - 1} / Paineis"));
            var x1 = b.X(xe, Canonica($"({d}) * {i} / Paineis - Folga_Painel"));
            b.Caixa($"Painel {i}", Eixo.Y, (x0, x1), (yv0, yv1), (zr0, zr1), Est(SubcategoriaVetra.Vidro, "Material_Vidro", $"Paineis > {i - 1}"));
        }
        b.SimboloAbertura("Sentido dos painéis", new RetXZ(xe, b.X(xe, Canonica($"({d}) / Paineis")), zr0, zr1), TipoFolha.Correr, Dobradica.Esquerda, null);
        b.TipoMedidas().TipoMedidas(("Largura", 4500), ("Paineis", 8)).TipoMedidas(("Largura", 2000), ("Paineis", 4));
        return b;
    }

    public static IEnumerable<Receita> Janelas_()
    {
        yield return Bay(30).Cobre("2.17 Novos modelos de janelas", "Bay window 30°").Construir();
        yield return Bay(45).Cobre("Bay window 45°").Construir();
        yield return Bay(90).Cobre("Box bay 90° (janela de jardim)").Construir();
        yield return Bow().Cobre("Bow window (painéis em curva)").Construir();
        yield return Palladiana().Construir();
        yield return Rosacea().Construir();
        yield return Janelas.JanelaForma("JAN-LAN", "Vetra Janela Lanceta", "Janela alta e estreita com arco ogival (lanceta).", Janelas.Forma.Ogiva,
                b => b.Padrao("Largura", 500).Padrao("Altura", 2000))
            .Meta("Fixa", 1, "lanceta", "gótica", "ogiva").Cobre("Lanceta (alta e estreita, ogival)").Construir();
        yield return Janelas.JanelaForma("JAN-SOB", "Vetra Janela Sobrancelha", "Janela larga e baixa com topo em arco abatido (eyebrow).", Janelas.Forma.ArcoAbatido,
                b => b.Padrao("Largura", 1500).Padrao("Altura", 500).Padrao("Flecha", 250))
            .Meta("Fixa", 1, "sobrancelha", "eyebrow", "arco abatido").Cobre("Sobrancelha (eyebrow)").Construir();
        yield return Janelas.JanelaPaineis("JAN-CLE", "Vetra Janela Clerestório", "Janela alta (clerestório)",
                "Faixa alta de janelas maxim-ar para iluminação e ventilação (clerestório).", Janelas.Modo.Montantes,
                new[] { new Janelas.Painel(TipoFolha.MaximAr), new Janelas.Painel(TipoFolha.MaximAr), new Janelas.Painel(TipoFolha.MaximAr), new Janelas.Painel(TipoFolha.MaximAr) },
                ajustes: b => b.Padrao("Largura", 3600).Padrao("Altura", 500).Padrao("Peitoril", 2100))
            .Meta("Maxim-ar", 4, "clerestório", "faixa alta", "ventilação alta").Cobre("Clerestório (faixa alta)").Construir();
        yield return Janelas.JanelaPaineis("JAN-EGR", "Vetra Janela de Saída de Emergência", "Janela de emergência",
                "Janela de giro com vão livre para saída de emergência (egress).", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.Giro) },
                ajustes: b => b.Padrao("Largura", 900).Padrao("Altura", 1200).Padrao("Peitoril", 800).Texto("Rota_Fuga", "Saída de emergência", "Indicação de rota de fuga."))
            .Meta("Giro", 1, "egress", "emergência", "rota de fuga").Cobre("Janela de saída de emergência (egress)").Construir();
        yield return Janelas.JanelaPaineis("JAN-COR-6", "Vetra Janela de Correr 6 Folhas", "Janela de correr horizontal",
                "Quatro folhas de correr centrais e duas fixas nas extremidades.", Janelas.Modo.Correr,
                new[]
                {
                    new Janelas.Painel(TipoFolha.Fixo, Trilho: 2, Simbolo: TipoFolha.Fixo), new Janelas.Painel(TipoFolha.Correr, Trilho: 1),
                    new Janelas.Painel(TipoFolha.Correr, Trilho: 0), new Janelas.Painel(TipoFolha.Correr, Trilho: 0),
                    new Janelas.Painel(TipoFolha.Correr, Trilho: 1), new Janelas.Painel(TipoFolha.Fixo, Trilho: 2, Simbolo: TipoFolha.Fixo),
                },
                ajustes: b => b.Padrao("Largura", 3000))
            .Meta("Correr", 6).Cobre("6 folhas (2 fixas + 4 de correr)").Construir();
        yield return Janelas.JanelaPaineis("JAN-GIR-PER", "Vetra Janela Integrada de Giro com Persiana", "Janela integrada",
                "Duas folhas de giro com persiana de enrolar integrada.", Janelas.Modo.Montantes,
                new[] { new Janelas.Painel(TipoFolha.Giro, Dobradica.Esquerda), new Janelas.Painel(TipoFolha.Giro, Dobradica.Direita) }, persiana: true)
            .Meta("Giro", 2, "integrada", "persiana de enrolar").Cobre("Janela integrada (giro + persiana)").Construir();
        yield return Janelas.JanelaPaineis("JAN-MAX-3", "Vetra Janela Maxim-Ar 3 Folhas", "Janela maxim-ar (projetante superior)",
                "Três folhas maxim-ar lado a lado (múltipla).", Janelas.Modo.Montantes,
                new[] { new Janelas.Painel(TipoFolha.MaximAr), new Janelas.Painel(TipoFolha.MaximAr), new Janelas.Painel(TipoFolha.MaximAr) },
                ajustes: b => b.Padrao("Altura", 800))
            .Meta("Maxim-ar", 3, "projetante-deslizante", "múltipla").Cobre("Maxim-ar múltipla (3 folhas)").Construir();
        yield return Janelas.JanelaPaineis("JAN-MAX-V", "Vetra Janela Maxim-Ar Dupla Vertical", "Janela maxim-ar (projetante superior)",
                "Duas folhas maxim-ar sobrepostas (folha principal + bandeira maxim-ar).", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.MaximAr) },
                ajustes: b => b.Padrao("Bandeira", 1).Padrao("Bandeira_Tipo", 3).Padrao("Bandeira_Altura", 450).Padrao("Largura", 800).Padrao("Altura", 1200))
            .Meta("Maxim-ar", 2, "sobreposta", "vertical").Cobre("Maxim-ar sobreposta (2 folhas na vertical)").Construir();
        yield return Janelas.JanelaPaineis("JAN-FIX-BAS", "Vetra Janela Fixa com Basculante", "Janela fixa",
                "Vidro fixo com bandeira basculante superior para ventilação.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.Fixo) },
                ajustes: b => b.Padrao("Bandeira", 1).Padrao("Bandeira_Tipo", 2).Padrao("Altura", 1500))
            .Meta("Fixa", 1, "basculante", "bandeira").Cobre("Fixa com basculante").Construir();
        yield return Janelas.JanelaPaineis("JAN-DOB", "Vetra Janela Dobrável 4 Folhas", "Janela dobrável (camarão)",
                "Quatro folhas articuladas que se dobram aos pares (janela camarão / bifold de passa-prato).", Janelas.Modo.Montantes,
                new[]
                {
                    new Janelas.Painel(TipoFolha.Giro, Dobradica.Esquerda), new Janelas.Painel(TipoFolha.Giro, Dobradica.Direita),
                    new Janelas.Painel(TipoFolha.Giro, Dobradica.Esquerda), new Janelas.Painel(TipoFolha.Giro, Dobradica.Direita),
                },
                ajustes: b => b.Padrao("Montante", 12).Padrao("Largura", 2000))
            .Meta("Dobrável (camarão)", 4, "camarão", "bifold", "sanfonada").Cobre("Janela dobrável (bifold / camarão)").Construir();
        yield return Envidracamento().Construir();
    }

    // =================================================================== claraboias

    internal static ReceitaBuilder Escotilha()
    {
        var b = Claraboias.Base("CLA-ESC", "Vetra Escotilha de Acesso ao Telhado", "Escotilha de telhado",
            "Escotilha (alçapão) de acesso à cobertura: costado, tampa isolada basculante e dobradiças.", 900, 900);
        b.Comprimento("Tampa_Espessura", 75, grupo: GrupoParametro.Construcao).Comprimento("Tampa_Aba", 40, grupo: GrupoParametro.Construcao)
         .Material("Material_Tampa", "Aço galvanizado").Padrao("Moldura_Altura", 300).PadraoTexto("Material_Moldura", "Aço galvanizado")
         .Texto("Uso", "Acesso à cobertura");
        b.Meta("Basculante", 1, "escotilha", "roof hatch", "alçapão de telhado", "acesso à cobertura").Cobre("3.16 Novos modelos de claraboias", "Escotilha de acesso ao telhado (roof hatch)");
        var q = Claraboias.Planos(b);
        Claraboias.MolduraRetangular(b, q);
        var x0 = b.X(q.XE, "-Tampa_Aba");
        var x1 = b.X(q.XD, "Tampa_Aba");
        var y0 = b.Y(q.YA, "-Tampa_Aba");
        var y1 = b.Y(q.YB, "Tampa_Aba");
        var zt = b.Z(q.ZM, "Tampa_Espessura");
        b.Caixa("Tampa", Eixo.Z, (x0, x1), (y0, y1), (q.ZM, zt), Est(SubcategoriaVetra.Folha, "Material_Tampa"));
        for (var i = 1; i <= 2; i++)
        {
            var x = b.Fracao(Eixo.X, q.XE, q.XD, i, 3);
            b.Caixa($"Dobradiça {i}", Eixo.Z, (b.X(x, "-Acessorio_Tamanho / 2"), b.X(x, "Acessorio_Tamanho / 2")), (b.Y(y1, "-Acessorio_Tamanho / 2"), y1),
                (zt, b.Z(zt, "Acessorio_Tamanho / 4")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", fino: true));
        }
        b.Simbolo("Abertura", VistaSimbolo.Planta, Contorno.Em(x0, y0).Linha(b.Meio(Eixo.X, x0, x1), y1).Linha(x1, y0));
        b.TipoMedidas().TipoMedidas(("Largura", 750), ("Comprimento", 1200)).TipoMedidas(("Largura", 1200), ("Comprimento", 1200));
        return b;
    }

    public static IEnumerable<Receita> Claraboias_()
    {
        yield return Escotilha().Construir();
        yield return Claraboias.ClaraboiaPlana("CLA-FUM", "Vetra Exaustor de Fumaça", "Exaustor de fumaça e calor",
                "Claraboia basculante motorizada para exaustão natural de fumaça e calor (SHEV/AOV, EN 12101-2).", Claraboias.Plana.Fumaca)
            .Meta("Basculante", 1, "exaustor de fumaça", "SHEV", "AOV", "smoke vent", "incêndio").Cobre("Exaustor de fumaça e calor (SHEV / AOV)").Construir();
        yield return Claraboias.LanternaZenital("CLA-ATR-2A", "Vetra Cobertura de Átrio Duas Águas", "Cobertura de vidro de duas águas com pórticos (caibros) intermediários.",
                Claraboias.Lanterna.Atrio2).Meta("Fixa", 0, "átrio", "atrium", "cobertura de vidro", "pátio").Construir();
        yield return Claraboias.LanternaZenital("CLA-ATR-4A", "Vetra Cobertura de Átrio Quatro Águas", "Cobertura de vidro de quatro águas (telhado em quadrado com cumeeira).",
                Claraboias.Lanterna.Atrio4).Meta("Fixa", 0, "átrio", "atrium", "hipped", "quatro águas").Construir();
        yield return Claraboias.LanternaZenital("CLA-MON", "Vetra Monitor de Galpão", "Lanterna industrial com laterais envidraçadas e cobertura opaca (monitor).",
                Claraboias.Lanterna.Monitor).Meta("Fixa", 0, "monitor", "galpão", "industrial", "lanternim").Construir();
        yield return Claraboias.DomoZenital("CLA-DOM-Q", "Vetra Domo de Base Quadrada", "Domo semiesférico (acrílico/policarbonato) sobre aba e costado quadrados.",
                Claraboias.Domo.Quadrado).Meta("Fixa", 0, "domo acrílico", "base quadrada").Construir();
        yield return Claraboias.ClaraboiaPlana("CLA-JTE", "Vetra Janela de Telhado Pivotante", "Janela de telhado",
                "Janela de telhado de perfil baixo com pivô central, no plano do telhado inclinado.", Claraboias.Plana.JanelaTelhado)
            .Meta("Pivotante", 1, "janela de telhado", "roof window", "pivô central", "sótão").Cobre("Janela de telhado de pivô central (roof window)").Construir();
    }

    // =================================================================== parede cortina

    public static IEnumerable<Receita> Cortina_()
    {
        yield return Cortina.Painel("COR-PNL-SPD", "Vetra Painel Cortina Spandrel", "Painel spandrel: vidro opaco com painel isolante de fundo.", (b, r) =>
        {
            b.Comprimento("Fundo_Afastamento", 20, grupo: GrupoParametro.Construcao).Comprimento("Isolamento_Espessura", 50, grupo: GrupoParametro.Construcao)
             .Material("Material_Isolamento", "Lã de rocha");
            var yv0 = b.Y("-Vidro_Espessura / 2");
            b.CaixaXZ("Vidro spandrel", r, yv0, b.Y("Vidro_Espessura / 2"), Est(SubcategoriaVetra.Vidro, "Material_Painel"));
            var yf1 = b.Y(yv0, "-Fundo_Afastamento");
            b.CaixaXZ("Painel de fundo", r, b.Y(yf1, "-Isolamento_Espessura"), yf1, Est(SubcategoriaVetra.Painel, "Material_Isolamento"));
        }, "Painel spandrel");
        yield return Cortina.Painel("COR-PNL-SBX", "Vetra Painel Cortina Shadow Box", "Shadow box: vidro de visão com fundo opaco recuado e laterais.", (b, r) =>
        {
            b.Comprimento("Recuo_Fundo", 100, grupo: GrupoParametro.Construcao, descricao: "Distância entre o vidro e o fundo opaco.")
             .Comprimento("Fundo_Espessura", 3, grupo: GrupoParametro.Construcao).Material("Material_Fundo", "Chapa de alumínio pintada");
            var yv0 = b.Y("-Vidro_Espessura / 2");
            b.CaixaXZ("Vidro", r, yv0, b.Y("Vidro_Espessura / 2"), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            var yfa = b.Y(yv0, "-Recuo_Fundo");
            b.CaixaXZ("Fundo", r, b.Y(yfa, "-Fundo_Espessura"), yfa, Est(SubcategoriaVetra.Painel, "Material_Fundo"));
            b.AnelXZ("Laterais da caixa", r, "Quadro_Face", yfa, yv0, Est(SubcategoriaVetra.Moldura, "Material_Fundo"));
        }, "Painel shadow box");
        yield return Cortina.Painel("COR-PNL-BRI", "Vetra Painel Cortina com Brise", "Painel de vidro com lâminas de brise horizontais externas.", (b, r) =>
        {
            b.Inteiro("Laminas", 6, 1, 20, "Quantidade de lâminas do brise.").Comprimento("Lamina_Espessura", 30, grupo: GrupoParametro.Construcao)
             .Comprimento("Lamina_Profundidade", 150, grupo: GrupoParametro.Construcao).Comprimento("Brise_Afastamento", 80, grupo: GrupoParametro.Construcao)
             .Material("Material_Brise", "Alumínio pintado");
            var yv1 = b.Y("Vidro_Espessura / 2");
            b.CaixaXZ("Vidro", r, b.Y("-Vidro_Espessura / 2"), yv1, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            var yb0 = b.Y(yv1, "Brise_Afastamento");
            b.Laminas("Lâmina do brise", r, yb0, b.Y(yb0, "Lamina_Profundidade"), "Laminas", 20, "Lamina_Espessura", "Material_Brise", null, SubcategoriaVetra.Acessorio);
        }, "Painel com brise");
        yield return Cortina.SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-BAS", "Vetra Janela Basculante para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com folha basculante.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.Basculante) }, ModeloFamilia.PainelCortina)
            .Meta("Basculante", 1).Cobre("Janela basculante para parede cortina"));
        yield return Cortina.SomenteTipoPadrao(Janelas.JanelaPaineis("COR-JAN-OSC", "Vetra Janela Oscilo-Batente para Cortina", "Janela em parede cortina",
            "Painel de parede cortina com folha oscilo-batente.", Janelas.Modo.Montantes, new[] { new Janelas.Painel(TipoFolha.OsciloBatente) }, ModeloFamilia.PainelCortina)
            .Meta("Oscilo-batente", 1).Cobre("Janela oscilo-batente para parede cortina"));
        yield return Cortina.SomenteTipoPadrao(Portas.PortaCorrerNoVao("COR-POR-COR", "Vetra Porta de Correr para Cortina", "Porta em parede cortina",
            "Duas folhas de correr de vidro em painel de parede cortina.",
            new[] { new Portas.FolhaCorrer(TipoFolha.Correr, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0) }, ModeloFamilia.PortaCortina,
            b => b.Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa"))
            .Meta("Correr", 2).Cobre("Porta de correr para parede cortina"));
        yield return Cortina.SomenteTipoPadrao(Portas.PortaGiro("COR-POR-PIV", "Vetra Porta Pivotante para Cortina", "Porta em parede cortina",
            "Porta pivotante de vidro em painel de parede cortina.", 1, Portas.Giro.Pivotante, ModeloFamilia.PortaCortina,
            b => b.Padrao("Tipo_Folha", 4).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado")
                .PadraoTexto("Uso", "Externa"))
            .Meta("Pivotante", 1).Cobre("Porta pivotante para parede cortina"));
        yield return Cortina.SomenteTipoPadrao(Portas.PortaCorrerSobrepor("COR-POR-AUT", "Vetra Porta Automática para Cortina", "Porta em parede cortina",
            "Entrada automática de correr (duas folhas) em painel de parede cortina.", 2, automatica: true, modelo: ModeloFamilia.PortaCortina)
            .Meta("Correr", 2, "automática", "storefront").Cobre("Porta automática para parede cortina"));
    }
}
