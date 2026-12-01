using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>Tipos de imóvel usados para indicar e filtrar os modelos do catálogo.</summary>
public static class UsosImovel
{
    public const string Residencial = "Residencial";
    public const string Comercial = "Comercial e varejo";
    public const string Corporativo = "Corporativo";
    public const string Industrial = "Industrial e logística";
    public const string Saude = "Saúde";
    public const string Educacional = "Educacional";
    public const string Hotelaria = "Hotelaria";
    public const string Institucional = "Institucional e público";
    public const string Seguranca = "Segurança (bancos e prisional)";
    public const string Historico = "Histórico e estilos";

    public static readonly IReadOnlyList<string> Todos =
        new[] { Residencial, Comercial, Corporativo, Industrial, Saude, Educacional, Hotelaria, Institucional, Seguranca, Historico };
}

/// <summary>
/// Ampliação do catálogo (versão 1.2) por tipo de imóvel: portões e fachadas de muro, portas de entrada,
/// modelos comerciais e industriais, saúde, educação e acessibilidade (NBR 9050), segurança e prisional,
/// hotelaria, estilos (colonial, shoji, ferro forjado, art déco), janelas especiais, painéis de fachada
/// (structural glazing, pele de vidro, BIPV, muxarabi), abóbada zenital e vãos de serviço de muro.
/// </summary>
public static class Imoveis
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;

    private const string Res = UsosImovel.Residencial;
    private const string Com = UsosImovel.Comercial;
    private const string Corp = UsosImovel.Corporativo;
    private const string Ind = UsosImovel.Industrial;
    private const string Sau = UsosImovel.Saude;
    private const string Edu = UsosImovel.Educacional;
    private const string Hot = UsosImovel.Hotelaria;
    private const string Ins = UsosImovel.Institucional;
    private const string Seg = UsosImovel.Seguranca;
    private const string His = UsosImovel.Historico;

    /// <summary>Recria os tipos depois de alterar os padrões (o nome do tipo reflete as medidas).</summary>
    internal static ReceitaBuilder Retipar(this ReceitaBuilder b, params (string Param, double Valor)[][] tipos)
    {
        b.Receita.Tipos.Clear();
        b.TipoMedidas();
        foreach (var t in tipos) b.TipoMedidas(t);
        return b;
    }

    private static (string, double)[] T(params (string, double)[] v) => v;

    // =================================================================== portões

    internal static ReceitaBuilder Autoportante()
    {
        var b = Portas.Base("POR-PTA-AUT", "Vetra Portão Deslizante Autoportante", "Portões",
            "Portão de correr sem trilho no piso: viga inferior em balanço apoiada em carros de roletes atrás do muro, com cauda de contrapeso.",
            ModeloFamilia.Porta, 4000, 2100);
        Portas.ParametrosPortao(b, false);
        Portas.ParametrosPostigo(b);
        b.Comprimento("Sobreposicao", 100, grupo: GrupoParametro.Construcao)
         .Comprimento("Cauda", 0, "Largura * 2 / 5", GrupoParametro.Construcao, descricao: "Cauda de equilíbrio (cerca de 40% do vão).")
         .Comprimento("Cauda_Altura", 0, "(Altura - Folga_Piso - Viga_Altura) / 2", GrupoParametro.Construcao)
         .Comprimento("Viga_Altura", 160, grupo: GrupoParametro.Construcao, descricao: "Altura da viga inferior autoportante.")
         .Comprimento("Rolete_Largura", 250, grupo: GrupoParametro.Construcao, descricao: "Comprimento de cada carro de roletes.")
         .Comprimento("Coluna_Guia", 100, grupo: GrupoParametro.Construcao, descricao: "Seção da coluna com roletes-guia superiores.")
         .Padrao("Folga_Piso", 150).PadraoTexto("Acionamento", "Motor deslizante");
        b.Meta("Correr", 1, "autoportante", "cantilever", "sem trilho", "deslizante", "condomínio");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zv0 = b.Z("Folga_Piso");
        var zv1 = b.Z(zv0, "Viga_Altura");
        var z1 = b.Z("Altura");
        var yw = b.Y("-Parede_Espessura / 2");
        var yq1 = b.Y(yw, "-Folga");
        var yq0 = b.Y(yq1, "-Quadro_Profundidade");
        var xa = b.X(xe, "-Sobreposicao");
        var xb = b.X(xd, "Sobreposicao");
        var xc = b.X(xb, "Cauda");
        var folha = Est(SubcategoriaVetra.Folha, "Material_Folha");
        var r = new RetXZ(xa, xb, zv1, z1);
        var ri = b.AnelXZ("Quadro do portão", r, "Quadro_Perfil", yq0, yq1, folha);
        Portas.Preenchimento(b, "Folha", ri, yq0, yq1, null);
        Portas.Postigo(b, ri, yq0, yq1);
        b.Caixa("Viga autoportante", Eixo.X, (xa, xc), (yq0, yq1), (zv0, zv1), Est(SubcategoriaVetra.Estrutura, "Material_Folha"));
        var rc = new RetXZ(xb, xc, zv1, b.Z(zv1, "Cauda_Altura"));
        var rci = b.AnelXZ("Cauda", rc, "Quadro_Perfil", yq0, yq1, folha);
        b.Extrusao("Diagonal da cauda", Eixo.Y, yq0, yq1, Contorno.Poligono((rci.X0, rci.Z0), (rci.X1, b.Z(rci.Z1, "-Quadro_Perfil")), (rci.X1, rci.Z1),
            (rci.X0, b.Z(rci.Z0, "Quadro_Perfil"))), folha);
        var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem");
        var yr0 = b.Y(yq0, "-Quadro_Perfil / 2");
        var c1 = b.X(xd, "Rolete_Largura / 2");
        b.Caixa("Carro de roletes 1", Eixo.X, (c1, b.X(c1, "Rolete_Largura")), (yr0, yq1), (Z0, zv0), fer);
        var c2 = b.X(xc, "-2 * Rolete_Largura");
        b.Caixa("Carro de roletes 2", Eixo.X, (c2, b.X(c2, "Rolete_Largura")), (yr0, yq1), (Z0, zv0), fer);
        var yg1 = b.Y(yq0, "-Folga");
        b.Caixa("Coluna de roletes-guia", Eixo.Z, (xb, b.X(xb, "Coluna_Guia")), (b.Y(yg1, "-Coluna_Guia"), yg1), (Z0, z1), Est(SubcategoriaVetra.Moldura, "Material_Batente"));
        b.SimboloAbertura("Sentido do portão", r, TipoFolha.Correr, Dobradica.Direita, null);
        Portas.Muro(b, xe, xd, z1);
        b.TipoMedidas().TipoMedidas(("Largura", 3000)).TipoMedidas(("Largura", 6000));
        return b;
    }

    internal static ReceitaBuilder Articulado()
    {
        var b = Portas.Base("POR-PTA-ART", "Vetra Portão Articulado (Sanfonado)", "Portões",
            "Portão de painéis articulados que se dobram para um lado (sanfonado); quantidade de painéis paramétrica.", ModeloFamilia.Porta, 4000, 2100);
        b.Inteiro("Paineis", 4, 2, 8, "Número de painéis.", coluna: true)
         .Inteiro("Barras_Painel", 4, 1, 6, "Barras verticais em cada painel.")
         .Comprimento("Barra_Largura", 25, grupo: GrupoParametro.Construcao)
         .Comprimento("Quadro_Perfil", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Quadro_Profundidade", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Sanfona_Profundidade", 400, grupo: GrupoParametro.Construcao, descricao: "Profundidade do zigue-zague no símbolo em planta.")
         .Comprimento("Trilho_Altura", 30, grupo: GrupoParametro.Construcao)
         .Padrao("Guarnicao", 0).Padrao("Folga_Piso", 50).Padrao("Dobradicas", 0).Padrao("Fechadura", 0)
         .PadraoTexto("Material_Folha", "Aço pintado").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Material_Ferragem", "Aço galvanizado")
         .PadraoTexto("Uso", "Externa").Texto("Acionamento", "Manual");
        b.Meta("Dobrável (camarão)", 4, "articulado", "sanfonado", "portão pantográfico", "dobrável");
        var xl0 = b.X(b.X("-Largura / 2"), "Folga");
        var xl1 = b.X(b.X("Largura / 2"), "-Folga");
        var z0 = b.Z("Folga_Piso");
        var z1 = b.Z("Altura");
        var yq0 = b.Y("-Quadro_Profundidade / 2");
        var yq1 = b.Y("Quadro_Profundidade / 2");
        var yz = b.Y(yq0, "-Sanfona_Profundidade");
        var d = b.Dist(xl0, xl1);
        for (var i = 1; i <= 8; i++)
        {
            var x0 = i == 1 ? xl0 : b.X(xl0, Canonica($"({d}) * {i - 1} / Paineis"));
            var x1 = b.X(xl0, Canonica($"({d}) * {i} / Paineis"));
            var vis = $"Paineis > {i - 1}";
            var ri = b.AnelXZ($"Painel {i}", new RetXZ(x0, x1, z0, z1), "Quadro_Perfil", yq0, yq1, Est(SubcategoriaVetra.Folha, "Material_Folha", vis, true));
            b.Barras($"Painel {i} barra", ri, yq0, yq1, "Barras_Painel", 6, "Barra_Largura", "Material_Folha", vis, true);
            var (ya, yb) = i % 2 == 1 ? (yq0, yz) : (yz, yq0);
            b.Simbolo($"Dobra {i}", VistaSimbolo.Planta, Contorno.Em(x0, ya).Linha(x1, yb), vis);
        }
        b.Caixa("Trilho de piso", Eixo.X, (xl0, xl1), (yq0, yq1), (Z0, b.Z("Trilho_Altura")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        b.SimboloAbertura("Sentido de dobra", new RetXZ(xl0, xl1, z0, z1), TipoFolha.Correr, Dobradica.Esquerda, null);
        b.TipoMedidas().TipoMedidas(("Largura", 3000), ("Paineis", 4)).TipoMedidas(("Largura", 6000), ("Paineis", 6));
        return b;
    }

    internal static ReceitaBuilder Cancela()
    {
        var b = new ReceitaBuilder("POR-PTA-CAN", "Vetra Cancela de Estacionamento", CategoriaVetra.Porta, ModeloFamilia.BaseadaEmFace, "Portões",
            "Cancela (barreira de braço basculante) para estacionamentos, condomínios e portarias: gabinete, braço, apoio e saia opcional (baseada em face, sobre o piso).");
        b.Comprimento("Largura", 3500, coluna: true, min: 1000, max: 8000, descricao: "Comprimento do braço (largura da faixa controlada).")
         .Comprimento("Gabinete_Largura", 320, grupo: GrupoParametro.Construcao).Comprimento("Gabinete_Profundidade", 320, grupo: GrupoParametro.Construcao)
         .Comprimento("Gabinete_Altura", 1000, grupo: GrupoParametro.Construcao)
         .Comprimento("Braco_Altura", 850, grupo: GrupoParametro.Construcao, descricao: "Altura da face inferior do braço.")
         .Comprimento("Braco_Secao", 90, grupo: GrupoParametro.Construcao).Comprimento("Braco_Espessura", 50, grupo: GrupoParametro.Construcao)
         .SimNao("Apoio", true, "Descanso do braço na extremidade.").Comprimento("Apoio_Secao", 60, grupo: GrupoParametro.Construcao)
         .SimNao("Saia", false, "Saia (grade pendente) sob o braço.").Inteiro("Saia_Barras", 12, 2, 20, "Barras da saia.")
         .Comprimento("Saia_Altura", 400, grupo: GrupoParametro.Construcao).Comprimento("Barra_Largura", 20, grupo: GrupoParametro.Construcao)
         .Material("Material_Gabinete", "Aço pintado").Material("Material_Braco", "Alumínio com faixas refletivas")
         .Texto("Acionamento", "Automático (laço indutivo, TAG ou controle)").Texto("Uso", "Controle de acesso de veículos").Texto("Fabricante", "").Texto("Modelo", "")
         .DadosBim(Comuns.OmniPortas, "G2020");
        b.Meta("Basculante", 1, "cancela", "barreira", "estacionamento", "controle de acesso", "portaria", "boom barrier");
        var xg0 = b.X("-Gabinete_Largura / 2");
        var xg1 = b.X("Gabinete_Largura / 2");
        var yg0 = b.Y("-Gabinete_Profundidade / 2");
        var yg1 = b.Y("Gabinete_Profundidade / 2");
        b.Caixa("Gabinete", Eixo.Z, (xg0, xg1), (yg0, yg1), (Z0, b.Z("Gabinete_Altura")), Est(SubcategoriaVetra.Moldura, "Material_Gabinete"));
        var xf = b.X(xg1, "Largura");
        var yb1 = b.Y(yg1, "Braco_Espessura");
        var zb0 = b.Z("Braco_Altura");
        b.Caixa("Braço", Eixo.X, (xg1, xf), (yg1, yb1), (zb0, b.Z(zb0, "Braco_Secao")), Est(SubcategoriaVetra.Folha, "Material_Braco"));
        b.Caixa("Apoio do braço", Eixo.Z, (b.X(xf, "-Apoio_Secao"), xf), (yg1, yb1), (Z0, zb0), Est(SubcategoriaVetra.Ferragem, "Material_Gabinete", "Apoio"));
        b.Barras("Saia barra", new RetXZ(xg1, b.X(xf, "-Apoio_Secao"), b.Z(zb0, "-Saia_Altura"), zb0), yg1, yb1, "Saia_Barras", 20, "Barra_Largura", "Material_Braco", "Saia");
        b.TipoMedidas().TipoMedidas(("Largura", 3000)).TipoMedidas(("Largura", 5000));
        return b;
    }

    internal static ReceitaBuilder ConjuntoMuro()
    {
        var b = Portas.Base("POR-MUR-CNJ", "Vetra Conjunto de Muro Garagem e Social", "Portões",
            "Fachada de muro com portão de garagem de correr, pilar central, portão social de giro, pilares, chapéus, caixa de correspondência e interfone.",
            ModeloFamilia.Porta, 4300, 2100);
        Portas.ParametrosPortao(b, true);
        b.Comprimento("Garagem_Largura", 3000, coluna: true, descricao: "Vão do portão de garagem.")
         .Comprimento("Social_Largura", 1000, coluna: true, descricao: "Vão do portão social.")
         .Comprimento("Sobreposicao", 100, grupo: GrupoParametro.Construcao).Comprimento("Trilho_Altura", 30, grupo: GrupoParametro.Construcao)
         .Formula("Largura", "Garagem_Largura + Pilar_Largura + Social_Largura")
         .Padrao("Tipo_Preenchimento", 5).PadraoTexto("Acionamento", "Garagem motorizada; social com fechadura elétrica");
        b.Meta("Correr", 2, "muro", "fachada", "garagem", "social", "pedestre", "conjunto");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var xg1 = b.X(xe, "Garagem_Largura");
        var xs0 = b.X(xg1, "Pilar_Largura");
        var z0 = b.Z("Folga_Piso");
        var z1 = b.Z("Altura");
        // garagem (corre para a esquerda, atrás do muro)
        var yw = b.Y("-Parede_Espessura / 2");
        var yq1 = b.Y(yw, "-Folga");
        var yq0 = b.Y(yq1, "-Quadro_Profundidade");
        var rg = new RetXZ(b.X(xe, "-Sobreposicao"), b.X(xg1, "Sobreposicao"), z0, z1);
        var rgi = b.AnelXZ("Quadro do portão de garagem", rg, "Quadro_Perfil", yq0, yq1, Est(SubcategoriaVetra.Folha, "Material_Folha"));
        Portas.Preenchimento(b, "Garagem", rgi, yq0, yq1, null);
        b.Caixa("Trilho de piso", Eixo.X, (b.X(xe, "-(Garagem_Largura + 2 * Sobreposicao)"), rg.X1), (yq0, yq1), (Z0, b.Z("Trilho_Altura")),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        b.SimboloAbertura("Sentido do portão de garagem", rg, TipoFolha.Correr, Dobradica.Esquerda, null);
        // pilar central
        var zp = b.Z(z1, "Pilar_Altura_Extra");
        b.Caixa("Pilar central", Eixo.Z, (xg1, xs0), (yw, b.Y("Parede_Espessura / 2 + Pilar_Projecao")), (Z0, zp), Est(SubcategoriaVetra.Estrutura, "Material_Pilar", "Pilares"));
        b.Caixa("Chapéu central", Eixo.Z, (b.X(xg1, "-Chapeu_Aba"), b.X(xs0, "Chapeu_Aba")), (b.Y(yw, "-Chapeu_Aba"), b.Y("Parede_Espessura / 2 + Pilar_Projecao + Chapeu_Aba")),
            (zp, b.Z(zp, "Chapeu_Altura")), Est(SubcategoriaVetra.Estrutura, "Material_Pilar", "and(Pilares, Chapeu)"));
        // social (giro)
        var ys0 = b.Y("-Quadro_Profundidade / 2");
        var ys1 = b.Y("Quadro_Profundidade / 2");
        var a = b.X(xs0, "Folga");
        var c = b.X(xd, "-Folga");
        var rs = new RetXZ(a, c, z0, z1);
        var rsi = b.AnelXZ("Quadro do portão social", rs, "Quadro_Perfil", ys0, ys1, Est(SubcategoriaVetra.Folha, "Material_Folha", null, true));
        Portas.Preenchimento(b, "Social", rsi, ys0, ys1, null, true);
        Portas.Ferragens(b, "Social", rs, ys0, ys1, Dobradica.Esquerda, true, null, true);
        b.SimboloGiroPlanta("Giro do portão social", a, c, ys0, true, null);
        b.SimboloAbertura("Abertura do portão social", rs, TipoFolha.Giro, Dobradica.Esquerda, null);
        Portas.Muro(b, xe, xd, z1);
        b.Tipo("Garagem 3000 + social 1000").Tipo("Garagem 2500 + social 900", ("Garagem_Largura", 2500), ("Social_Largura", 900))
         .Tipo("Garagem 5000 + social 1200", ("Garagem_Largura", 5000), ("Social_Largura", 1200));
        return b;
    }

    // =================================================================== comerciais e industriais

    /// <summary>Tiras de PVC sobrepostas (cortina de tiras) entre x0 e x1, a partir do plano y0 em direção a +Y.</summary>
    internal static void ParametrosTiras(ReceitaBuilder b, bool ligado) =>
        b.SimNao("Cortina_Tiras", ligado, "Cortina de tiras de PVC no vão.")
         .Inteiro("Tiras", 14, 2, 40, "Quantidade de tiras (sobrepostas).")
         .Comprimento("Tira_Largura", 200, grupo: GrupoParametro.Construcao)
         .Comprimento("Tira_Espessura", 3, grupo: GrupoParametro.Construcao)
         .Material("Material_Tiras", "PVC flexível transparente");

    internal static void CortinaTiras(ReceitaBuilder b, RetXZ r, string y0, string? vis) =>
        b.Barras("Tira", r, y0, b.Y(y0, "Tira_Espessura"), "Tiras", 40, "Tira_Largura", "Material_Tiras", E(vis, "Cortina_Tiras"));

    internal static ReceitaBuilder TirasPvc()
    {
        var b = Portas.Base("POR-PVC-TIR", "Vetra Cortina de Tiras de PVC", "Porta industrial",
            "Cortina de tiras de PVC sobrepostas em suporte superior: passagem de pessoas e empilhadeiras com isolamento de ar, poeira e temperatura.",
            ModeloFamilia.Porta, 1200, 2400);
        ParametrosTiras(b, true);
        b.Comprimento("Sobreposicao", 50, grupo: GrupoParametro.Construcao).Comprimento("Suporte_Altura", 80, grupo: GrupoParametro.Construcao)
         .Comprimento("Tira_Afastamento", 20, grupo: GrupoParametro.Construcao)
         .Padrao("Guarnicao", 0).Padrao("Fechadura", 0).Padrao("Dobradicas", 0).Padrao("Folga_Piso", 20)
         .PadraoTexto("Material_Ferragem", "Aço galvanizado").PadraoTexto("Uso", "Industrial");
        b.Meta("Cortina de tiras", 1, "strip curtain", "tiras", "PVC", "câmara fria", "doca", "empilhadeira");
        var xa = b.X(b.X("-Largura / 2"), "-Sobreposicao");
        var xb = b.X(b.X("Largura / 2"), "Sobreposicao");
        var zt = b.Z("Altura");
        var yb = b.Y("Batente_Prof / 2");
        var ys0 = b.Y(yb, "Tira_Afastamento");
        b.Caixa("Suporte das tiras", Eixo.X, (xa, xb), (yb, b.Y(ys0, "Tira_Espessura + Tira_Afastamento")), (b.Z(zt, "-Suporte_Altura"), zt),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        CortinaTiras(b, new RetXZ(xa, xb, b.Z("Folga_Piso"), b.Z(zt, "-Suporte_Altura")), ys0, null);
        b.TipoMedidas().TipoMedidas(("Largura", 2000), ("Tiras", 22)).TipoMedidas(("Largura", 3000), ("Altura", 3500), ("Tiras", 32));
        return b;
    }

    internal static ReceitaBuilder PortaRapida()
    {
        var b = Portas.Base("POR-RAP", "Vetra Porta Rápida de Lona", "Porta industrial",
            "Porta rápida de enrolar em lona de PVC com guias, caixa do rolo, motor lateral e faixa de visão transparente (alto fluxo, docas e salas limpas).",
            ModeloFamilia.Porta, 2500, 3000);
        b.Comprimento("Parede_Espessura", 200, grupo: GrupoParametro.Construcao)
         .Comprimento("Guia_Largura", 120, grupo: GrupoParametro.Construcao).Comprimento("Guia_Profundidade", 150, grupo: GrupoParametro.Construcao)
         .Comprimento("Caixa_Altura", 350, grupo: GrupoParametro.Construcao).Comprimento("Caixa_Profundidade", 350, grupo: GrupoParametro.Construcao)
         .Comprimento("Lona_Espessura", 3, grupo: GrupoParametro.Construcao)
         .SimNao("Faixa_Visao", true, "Faixa de visão transparente na lona.")
         .Comprimento("Visao_Base", 1000, grupo: GrupoParametro.Construcao).Comprimento("Visao_Altura", 600, grupo: GrupoParametro.Construcao)
         .SimNao("Motor", true).Comprimento("Motor_Largura", 250, grupo: GrupoParametro.Construcao).Comprimento("Motor_Altura", 350, grupo: GrupoParametro.Construcao)
         .SimNao("Fechada", true, "Exibe a lona na posição fechada.")
         .Material("Material_Visor", "PVC cristal")
         .Padrao("Guarnicao", 0).Padrao("Fechadura", 0).Padrao("Dobradicas", 0)
         .PadraoTexto("Material_Folha", "Lona de PVC").PadraoTexto("Material_Batente", "Aço galvanizado").PadraoTexto("Uso", "Industrial")
         .Texto("Acionamento", "Motor com inversor de frequência (até 2 m/s)");
        b.Meta("Enrolar", 1, "porta rápida", "high speed door", "lona", "PVC", "doca", "sala limpa");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var yw = b.Y("-Parede_Espessura / 2");
        var yg0 = b.Y(yw, "-Guia_Profundidade");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Batente");
        var xge = b.X(xe, "-Guia_Largura");
        var xgd = b.X(xd, "Guia_Largura");
        b.Caixa("Guia esquerda", Eixo.Y, (xge, xe), (yg0, yw), (Z0, zt), est);
        b.Caixa("Guia direita", Eixo.Y, (xd, xgd), (yg0, yw), (Z0, zt), est);
        b.Caixa("Caixa do rolo", Eixo.X, (xge, xgd), (b.Y(yw, "-Caixa_Profundidade"), yw), (zt, b.Z(zt, "Caixa_Altura")), est);
        b.Caixa("Motor", Eixo.X, (xgd, b.X(xgd, "Motor_Largura")), (b.Y(yw, "-Caixa_Profundidade"), yw), (zt, b.Z(zt, "Motor_Altura")),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Motor"));
        var yl1 = b.Y(yg0, "Guia_Profundidade / 2");
        var yl0 = b.Y(yl1, "-Lona_Espessura");
        var zv0 = b.Z("Visao_Base");
        var zv1 = b.Z(zv0, "Visao_Altura");
        b.Caixa("Lona inferior", Eixo.Y, (xe, xd), (yl0, yl1), (Z0, zv0), Est(SubcategoriaVetra.Folha, "Material_Folha", "Fechada"));
        b.Caixa("Lona superior", Eixo.Y, (xe, xd), (yl0, yl1), (zv1, zt), Est(SubcategoriaVetra.Folha, "Material_Folha", "Fechada"));
        b.Caixa("Lona central", Eixo.Y, (xe, xd), (yl0, yl1), (zv0, zv1), Est(SubcategoriaVetra.Folha, "Material_Folha", "and(Fechada, not(Faixa_Visao))"));
        b.Caixa("Faixa de visão", Eixo.Y, (xe, xd), (yl0, yl1), (zv0, zv1), Est(SubcategoriaVetra.Vidro, "Material_Visor", "and(Fechada, Faixa_Visao)"));
        b.SimboloAbertura("Abertura vertical", new RetXZ(xe, xd, Z0, zt), TipoFolha.Guilhotina, Dobradica.Esquerda, null);
        b.TipoMedidas().TipoMedidas(("Largura", 3000), ("Altura", 3500)).TipoMedidas(("Largura", 4000), ("Altura", 4500));
        return b;
    }

    internal static ReceitaBuilder GuilhotinaIndustrial()
    {
        var b = Portas.Base("POR-GUI-IND", "Vetra Porta Guilhotina Industrial", "Porta industrial",
            "Porta de painel único que sobe na vertical (guilhotina) em guias altas, com contrapesos; galpões, eclusas e túneis de lavagem.",
            ModeloFamilia.Porta, 3000, 3000);
        b.Comprimento("Parede_Espessura", 200, grupo: GrupoParametro.Construcao)
         .Comprimento("Guia_Largura", 120, grupo: GrupoParametro.Construcao).Comprimento("Guia_Profundidade", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Painel_Espessura", 60, grupo: GrupoParametro.Construcao).Comprimento("Folga_Parede", 30, grupo: GrupoParametro.Construcao)
         .Comprimento("Sobreposicao", 80, grupo: GrupoParametro.Construcao)
         .Comprimento("Contrapeso_Altura", 600, grupo: GrupoParametro.Construcao)
         .SimNao("Fechada", true, "Exibe o painel na posição fechada.")
         .Padrao("Guarnicao", 0).Padrao("Fechadura", 0).Padrao("Dobradicas", 0)
         .PadraoTexto("Material_Folha", "Painel sanduíche de aço").PadraoTexto("Material_Batente", "Aço galvanizado").PadraoTexto("Uso", "Industrial")
         .Texto("Acionamento", "Motorizado");
        b.Meta("Guilhotina", 1, "guilhotina", "vertical lift", "industrial", "galpão", "eclusa");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var zg = b.Z("2 * Altura + Sobreposicao");
        var yw = b.Y("-Parede_Espessura / 2");
        var yp1 = b.Y(yw, "-Folga_Parede");
        var yp0 = b.Y(yp1, "-Painel_Espessura");
        var yg0 = b.Y(yp0, "-Guia_Profundidade / 2");
        var xa = b.X(xe, "-Sobreposicao");
        var xb = b.X(xd, "Sobreposicao");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Batente");
        b.Caixa("Guia esquerda", Eixo.Y, (b.X(xa, "-Guia_Largura"), xa), (yg0, yp1), (Z0, zg), est);
        b.Caixa("Guia direita", Eixo.Y, (xb, b.X(xb, "Guia_Largura")), (yg0, yp1), (Z0, zg), est);
        b.Caixa("Travessa superior", Eixo.X, (b.X(xa, "-Guia_Largura"), b.X(xb, "Guia_Largura")), (yg0, yp1), (zg, b.Z(zg, "Guia_Largura")), est);
        var zc0 = b.Z(zt, "Sobreposicao");
        foreach (var (lado, x0, x1) in new[] { ("esquerdo", b.X(xa, "-Guia_Largura"), xa), ("direito", xb, b.X(xb, "Guia_Largura")) })
            b.Caixa($"Contrapeso {lado}", Eixo.Y, (x0, x1), (b.Y(yg0, "-Guia_Profundidade"), yg0), (zc0, b.Z(zc0, "Contrapeso_Altura")),
                Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        var rp = new RetXZ(xa, xb, b.Z("Folga_Piso"), zc0);
        b.CaixaXZ("Painel", rp, yp0, yp1, Est(SubcategoriaVetra.Folha, "Material_Folha", "Fechada"));
        b.SimboloAbertura("Abertura vertical", rp, TipoFolha.Guilhotina, Dobradica.Esquerda, null);
        b.TipoMedidas().TipoMedidas(("Largura", 2500), ("Altura", 2500)).TipoMedidas(("Largura", 4000), ("Altura", 4000));
        return b;
    }

    internal static ReceitaBuilder Doca()
    {
        var b = Portas.PortaGaragem("POR-DOC", "Vetra Porta de Doca com Abrigo e Niveladora", "Porta industrial",
            "Porta seccional de doca com abrigo (dock shelter), niveladora de doca e para-choques de borracha.", Portas.Garagem.Seccional);
        b.SimNao("Abrigo", true, "Abrigo de doca (dock shelter) na face externa.")
         .Comprimento("Abrigo_Profundidade", 500, grupo: GrupoParametro.Construcao).Comprimento("Abrigo_Largura", 300, grupo: GrupoParametro.Construcao)
         .Comprimento("Abrigo_Topo", 600, grupo: GrupoParametro.Construcao)
         .SimNao("Niveladora", true, "Niveladora de doca no piso interno.")
         .Comprimento("Niveladora_Comprimento", 2500, grupo: GrupoParametro.Construcao).Comprimento("Niveladora_Largura", 2000, grupo: GrupoParametro.Construcao)
         .Comprimento("Niveladora_Espessura", 150, grupo: GrupoParametro.Construcao).Comprimento("Aba_Comprimento", 400, grupo: GrupoParametro.Construcao)
         .SimNao("Para_Choques", true, "Para-choques de borracha abaixo da porta.")
         .Comprimento("Para_Choque_Largura", 250, grupo: GrupoParametro.Construcao).Comprimento("Para_Choque_Altura", 500, grupo: GrupoParametro.Construcao)
         .Comprimento("Para_Choque_Projecao", 100, grupo: GrupoParametro.Construcao)
         .Material("Material_Abrigo", "Lona de PVC").Material("Material_Niveladora", "Aço xadrez").Material("Material_Borracha", "Borracha")
         .PadraoTexto("Uso", "Industrial");
        b.Meta("Seccional", 1, "doca", "dock", "abrigo", "niveladora", "logística", "carga e descarga");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var yx = b.Y("Parede_Espessura / 2");
        var yx1 = b.Y(yx, "Abrigo_Profundidade");
        var est = Est(SubcategoriaVetra.Acessorio, "Material_Abrigo", "Abrigo");
        var xae = b.X(xe, "-Abrigo_Largura");
        var xad = b.X(xd, "Abrigo_Largura");
        b.Caixa("Abrigo esquerdo", Eixo.Y, (xae, xe), (yx, yx1), (Z0, zt), est);
        b.Caixa("Abrigo direito", Eixo.Y, (xd, xad), (yx, yx1), (Z0, zt), est);
        b.Caixa("Abrigo superior", Eixo.X, (xae, xad), (yx, yx1), (zt, b.Z(zt, "Abrigo_Topo")), est);
        b.Comprimento("Chapa_Aba", 20, grupo: GrupoParametro.Construcao);
        var yi = b.Y("-Parede_Espessura / 2");
        var est2 = Est(SubcategoriaVetra.Acessorio, "Material_Niveladora", "Niveladora");
        var xn0 = b.X("-Niveladora_Largura / 2");
        var xn1 = b.X("Niveladora_Largura / 2");
        b.Caixa("Niveladora", Eixo.Z, (xn0, xn1), (b.Y(yi, "-Niveladora_Comprimento"), yi), (b.Z("-Niveladora_Espessura"), Z0), est2);
        b.Caixa("Aba da niveladora", Eixo.Z, (xn0, xn1), (yi, b.Y(yx, "Aba_Comprimento")), (b.Z("-Chapa_Aba"), Z0), est2);
        var estB = Est(SubcategoriaVetra.Acessorio, "Material_Borracha", "Para_Choques");
        var zb = (b.Z("-Para_Choque_Altura"), b.Z("-Niveladora_Espessura / 3"));
        var yb = (yx, b.Y(yx, "Para_Choque_Projecao"));
        b.Caixa("Para-choque esquerdo", Eixo.Y, (b.X(xe, "Para_Choque_Largura / 2"), b.X(xe, "3 * Para_Choque_Largura / 2")), yb, zb, estB);
        b.Caixa("Para-choque direito", Eixo.Y, (b.X(xd, "-3 * Para_Choque_Largura / 2"), b.X(xd, "-Para_Choque_Largura / 2")), yb, zb, estB);
        return b;
    }

    // =================================================================== ganchos por folha

    /// <summary>Puxador vertical (barra) nas duas faces, junto à borda livre da folha.</summary>
    private static void PuxadorVertical(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var (xb, s) = dob == Dobradica.Esquerda ? (r.X1, "-") : (r.X0, "");
        var x0 = b.X(xb, s + "Puxador_Recuo");
        var x1 = b.X(x0, s + "Puxador_Secao");
        var xs = dob == Dobradica.Esquerda ? (x1, x0) : (x0, x1);
        var z0 = b.Z("Macaneta_Altura - Puxador_Barra_Comprimento / 2");
        var zz = (z0, b.Z(z0, "Puxador_Barra_Comprimento"));
        var est = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Puxador_Barra", true, true);
        b.Caixa($"{nome} puxador vertical interno", Eixo.Y, xs, (b.Y(y0, "-Puxador_Projecao"), y0), zz, est);
        b.Caixa($"{nome} puxador vertical externo", Eixo.Y, xs, (y1, b.Y(y1, "Puxador_Projecao")), zz, est);
    }

    private static void ParametrosPuxadorVertical(ReceitaBuilder b) =>
        b.SimNao("Puxador_Barra", true, "Puxador vertical (barra) nas duas faces.")
         .Comprimento("Puxador_Barra_Comprimento", 1200, grupo: GrupoParametro.Construcao).Padrao("Fechadura", 0);

    /// <summary>Grade de segurança externa articulada no mesmo batente (abre para fora).</summary>
    private static void GradeExterna(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var yb = b.Y(b.Y("-Batente_Prof / 2"), "Batente_Prof");
        var yg0 = b.Y(yb, "Folga");
        var yg1 = b.Y(yg0, "Quadro_Profundidade");
        var ri = b.AnelXZ($"Grade {nome}", r, "Quadro_Perfil", yg0, yg1, Est(SubcategoriaVetra.Acessorio, "Material_Grade", "Grade_Externa", true));
        Portas.Preenchimento(b, $"Grade {nome}", ri, yg0, yg1, "Grade_Externa", true, "Material_Grade");
        var (xh, xt) = dob == Dobradica.Esquerda ? (r.X0, r.X1) : (r.X1, r.X0);
        b.SimboloGiroPlanta($"Giro da grade {nome}", xh, xt, yg1, false, "Grade_Externa");
        _ = y0;
        _ = y1;
    }

    /// <summary>Puxador horizontal da NBR 9050 na face de fechamento, a partir do lado da dobradiça.</summary>
    private static void PuxadorHorizontal(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var (xh, s) = dob == Dobradica.Esquerda ? (r.X0, "") : (r.X1, "-");
        var x0 = b.X(xh, s + "Puxador_Recuo");
        var x1 = b.X(x0, s + "Puxador_Horizontal_Comprimento");
        var z0 = b.Z("Puxador_Horizontal_Altura");
        b.Caixa($"{nome} puxador horizontal", Eixo.Y, dob == Dobradica.Esquerda ? (x0, x1) : (x1, x0), (b.Y(y0, "-Puxador_Projecao"), y0), (z0, b.Z(z0, "Puxador_Secao")),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Puxador_Horizontal", true, true));
        _ = y1;
    }

    private static void OlhoMagico(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var xc = b.Meio(Eixo.X, r.X0, r.X1);
        var z0 = b.Z("Olho_Magico_Altura");
        b.Caixa($"{nome} olho mágico", Eixo.Y, (b.X(xc, "-Puxador_Secao / 2"), b.X(xc, "Puxador_Secao / 2")), (b.Y(y0, "-Dobradica_Projecao"), b.Y(y1, "Dobradica_Projecao")),
            (z0, b.Z(z0, "Puxador_Secao")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Olho_Magico", true, true));
        _ = dob;
    }

    private static void Guiche(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var xc = b.Meio(Eixo.X, r.X0, r.X1);
        var z0 = b.Z("Guiche_Base");
        var rg = new RetXZ(b.X(xc, "-Guiche_Largura / 2"), b.X(xc, "Guiche_Largura / 2"), z0, b.Z(z0, "Guiche_Altura"));
        b.AnelXZ($"{nome} guichê", rg, "Guiche_Moldura", y1, b.Y(y1, "Puxador_Secao"), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Guiche", true));
        b.SimboloAbertura($"{nome} abertura do guichê", rg, TipoFolha.Basculante, Dobradica.Esquerda, "Guiche");
        _ = y0;
        _ = dob;
    }

    private static void SegundaFolha(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var yb = b.Y(b.Y("-Batente_Prof / 2"), "Batente_Prof");
        var yf1 = b.Y(yb, "-Folha_Recuo");
        var yf0 = b.Y(yf1, "-Folha_Espessura");
        var dob2 = dob == Dobradica.Esquerda ? Dobradica.Direita : Dobradica.Esquerda;
        Portas.Folha(b, "Folha oposta", r, yf0, yf1, dob2, ocultarPlanta: true, vis: "Folha_Oposta");
        var (xh, xt) = dob2 == Dobradica.Esquerda ? (r.X0, r.X1) : (r.X1, r.X0);
        b.SimboloGiroPlanta("Giro da folha oposta", xh, xt, yf1, false, "Folha_Oposta");
        _ = nome;
        _ = y0;
        _ = y1;
    }

    private static void Kumiko(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var ri = Interno(b, r, "Montante_Folha");
        b.Divisoes($"{nome} kumiko", ri, y0, y1, "Kumiko_Largura", "Kumiko_V", "Kumiko_H", 5, "Material_Folha", "Tipo_Folha = 4");
        _ = dob;
    }

    private static void FerroForjado(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var yg0 = b.Y(y1, "Grade_Afastamento");
        var yg1 = b.Y(yg0, "Grade_Barra_Largura");
        var ri = Interno(b, r, "Montante_Folha");
        b.Barras($"{nome} ferro", ri, yg0, yg1, "Grade_Barras", 12, "Grade_Barra_Largura", "Material_Grade", "Ferro_Forjado", true);
        var xc = b.Meio(Eixo.X, r.X0, r.X1);
        var zc = b.Meio(Eixo.Z, r.Z0, r.Z1);
        Contorno Circulo(string raio)
        {
            var x0 = b.X(xc, Neg(raio));
            var x1 = b.X(xc, raio);
            var c = Contorno.Em(x0, zc);
            b.ArcoComBojo(c, new Vertice(x0, zc), new Vertice(x1, zc), raio, new Vertice(xc, b.Z(zc, raio)));
            b.ArcoComBojo(c, new Vertice(x1, zc), new Vertice(x0, zc), raio, new Vertice(xc, b.Z(zc, Neg(raio))));
            return c;
        }
        b.Extrusao($"{nome} arabesco", Eixo.Y, yg0, yg1, Circulo("Arabesco_Raio"), Est(SubcategoriaVetra.Acessorio, "Material_Grade", "Ferro_Forjado", true),
            Circulo("Arabesco_Raio - Grade_Barra_Largura"));
        _ = y0;
        _ = dob;
    }

    private static void ArtDeco(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob)
    {
        var est = Est(SubcategoriaVetra.Folha, "Material_Folha", "Frisos_Deco", true);
        var yd = b.Y(y1, "Deco_Relevo");
        var atual = r;
        for (var k = 1; k <= 3; k++)
        {
            atual = Interno(b, atual, "Deco_Margem");
            b.AnelXZ($"{nome} friso escalonado {k}", atual, "Deco_Friso", y1, yd, est);
        }
        var xc = b.Meio(Eixo.X, atual.X0, atual.X1);
        b.Caixa($"{nome} friso central", Eixo.Y, (b.X(xc, "-Deco_Friso / 2"), b.X(xc, "Deco_Friso / 2")), (y1, yd), (atual.Z0, atual.Z1), est);
        _ = y0;
        _ = dob;
    }

    // =================================================================== catálogo de portas

    public static IEnumerable<Receita> Portas_()
    {
        // ---- 1.15 portões e fachada de muro
        yield return Portas.Portao("POR-PTA-PED", "Vetra Portão Social de Pedestre", "Portão social (pedestre) de uma folha com fechadura elétrica.", Portas.TipoPortao.Giro1,
                ajustes: b => b.Padrao("Largura", 1000).Padrao("Tipo_Preenchimento", 4).PadraoTexto("Acionamento", "Fechadura elétrica"))
            .Meta("Giro", 1, "pedestre", "social", "portãozinho", "muro", "gradil")
            .Usos(Res, Com, Corp, Ins, Edu)
            .Cobre("1.15 Portões e fachada de muro", "Portão social de pedestre", "Preenchimentos: barras, chapa cega, lambril, gradil e ripado").Construir();
        yield return Portas.Portao("POR-PTA-COR2", "Vetra Portão de Correr 2 Folhas", "Portão de correr de duas folhas com abertura central e trilho de piso.",
                Portas.TipoPortao.Correr2, ajustes: b => b.Padrao("Largura", 5000))
            .Meta("Correr", 2, "abertura central", "duplo")
            .Usos(Res, Com, Ind, Ins).Cobre("Portão de correr de 2 folhas (abertura central)", "Postigo (porta de pedestre) na folha do portão").Construir();
        yield return Autoportante().Usos(Res, Com, Ind, Ins).Cobre("Portão deslizante autoportante (sem trilho no piso)").Construir();
        var piv = Portas.Portao("POR-PTA-PIV", "Vetra Portão Pivotante Automático 2 Folhas", "Portão de giro de duas folhas com motores de braço articulado.",
            Portas.TipoPortao.Giro2, ajustes: b => b.SimNao("Motor", true, "Motores de braço articulado.").Comprimento("Motor_Comprimento", 900, grupo: GrupoParametro.Construcao)
                .Comprimento("Motor_Altura", 600, grupo: GrupoParametro.Construcao, descricao: "Altura de fixação dos motores.")
                .Comprimento("Motor_Secao", 120, grupo: GrupoParametro.Construcao).PadraoTexto("Acionamento", "Motor pivotante de braço articulado").Padrao("Tipo_Preenchimento", 3));
        {
            var yq0 = piv.Y("-Quadro_Profundidade / 2");
            var ym = piv.Y(yq0, "-Motor_Secao");
            var zm = piv.Z("Motor_Altura");
            var zz = (zm, piv.Z(zm, "Motor_Secao"));
            var est = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Motor", true);
            var xe = piv.X("-Largura / 2");
            var xd = piv.X("Largura / 2");
            piv.Caixa("Motor esquerdo", Eixo.X, (xe, piv.X(xe, "Motor_Comprimento")), (ym, yq0), zz, est);
            piv.Caixa("Motor direito", Eixo.X, (piv.X(xd, "-Motor_Comprimento"), xd), (ym, yq0), zz, est);
        }
        yield return piv.Meta("Giro", 2, "pivotante", "automático", "braço articulado", "motor").Usos(Res, Com, Ind)
            .Cobre("Portão pivotante automático (motor de braço)").Construir();
        yield return Articulado().Usos(Res, Com, Ind).Cobre("Portão articulado / sanfonado (painéis dobráveis)").Construir();
        yield return Cancela().Usos(Res, Com, Corp, Ind, Sau, Ins).Cobre("Cancela de estacionamento (barreira de braço)").Construir();
        var ind = Portas.Portao("POR-PTA-IND", "Vetra Portão Industrial de Correr com Postigo", "Portão industrial de correr de grande vão com postigo para pedestres.",
            Portas.TipoPortao.Correr, ajustes: b => b.Padrao("Largura", 8000).Padrao("Altura", 3000).Padrao("Quadro_Perfil", 100).Padrao("Quadro_Profundidade", 80)
                .Padrao("Tipo_Preenchimento", 4).Padrao("Barras", 30).Padrao("Travessas", 3).Padrao("Postigo", 1));
        yield return ind.Retipar(T(("Largura", 6000)), T(("Largura", 10000), ("Altura", 3500)))
            .Meta("Correr", 1, "industrial", "galpão", "postigo", "logística").Usos(Ind, Com, Ins).Cobre("Portão industrial de correr com postigo").Construir();
        yield return Portas.Portao("POR-MUR-SOC", "Vetra Portão Social de Muro com Pilares", "Portão social de muro com pilares, chapéus, cobertura de entrada, caixa de correspondência e interfone.",
                Portas.TipoPortao.Giro1, muro: true, ajustes: b => b.Padrao("Largura", 1000).Padrao("Cobertura_Entrada", 1).Padrao("Tipo_Preenchimento", 5))
            .Meta("Giro", 1, "muro", "fachada", "pilares", "social", "interfone", "caixa de correio").Usos(Res, Com, Ins)
            .Cobre("Portão social de muro com pilares, chapéu e cobertura", "Caixa de correspondência e interfone no pilar").Construir();
        yield return Portas.Portao("POR-MUR-GAR", "Vetra Portão de Garagem de Muro com Pilares", "Portão de garagem de correr em muro, com pilares e chapéus.",
                Portas.TipoPortao.Correr, muro: true, ajustes: b => b.Padrao("Tipo_Preenchimento", 3).Padrao("Caixa_Correio", 0).Padrao("Interfone", 0))
            .Meta("Correr", 1, "muro", "fachada", "pilares", "garagem").Usos(Res, Com)
            .Cobre("Portão de garagem de muro com pilares").Construir();
        yield return ConjuntoMuro().Usos(Res, Com).Cobre("Conjunto de muro: portão de garagem + portão social + pilares").Construir();

        // ---- 1.16 entrada e fachada
        yield return Portas.PortaGiro("POR-FAC-PIV", "Vetra Porta Social Pivotante de Fachada", "Porta de entrada / fachada",
                "Porta de entrada pivotante de grande formato com folha ripada e puxador vertical (barra) nas duas faces.", 1, Portas.Giro.Pivotante,
                ajustes: b =>
                {
                    ParametrosPuxadorVertical(b);
                    b.Padrao("Largura", 1200).Padrao("Altura", 2400).Padrao("Tipo_Folha", 8).Padrao("Folha_Espessura", 50).Padrao("Pivo_Distancia", 200)
                     .PadraoTexto("Uso", "Externa").PadraoTexto("Material_Folha", "Madeira cumaru").PadraoTexto("Material_Ferragem", "Aço inox escovado");
                },
                porFolha: PuxadorVertical)
            .Meta("Pivotante", 1, "porta de entrada", "pivotante", "puxador vertical", "fachada", "ripada").Usos(Res, Corp, Com, Hot)
            .Cobre("1.16 Portas de entrada e de fachada", "Porta social pivotante de fachada com puxador vertical").Construir();
        yield return Portas.PortaGiro("POR-FAC-GRA", "Vetra Porta com Grade de Segurança Externa", "Porta de entrada / fachada",
                "Porta de entrada com grade de segurança articulada no mesmo batente, abrindo para fora.", 1,
                ajustes: b =>
                {
                    Portas.ParametrosPreenchimento(b);
                    b.SimNao("Grade_Externa", true, "Grade de segurança externa.").Comprimento("Quadro_Perfil", 40, grupo: GrupoParametro.Construcao)
                     .Comprimento("Quadro_Profundidade", 30, grupo: GrupoParametro.Construcao).Material("Material_Grade", "Aço pintado")
                     .Padrao("Tipo_Preenchimento", 4).Padrao("Barras", 6).Padrao("Barra_Largura", 16).Padrao("Ripas", 4).Padrao("Ripa_Largura", 60)
                     .Padrao("Batente_Prof", 180).PadraoTexto("Uso", "Externa");
                },
                porFolha: GradeExterna)
            .Meta("Giro", 1, "grade", "segurança", "porta de entrada").Usos(Res, Com).Cobre("Porta com grade de segurança externa").Construir();
        yield return Ampliacao.ComLaterais(2, "POR-FAC-VLT", "Vetra Porta de Entrada Envidraçada com Laterais", "Porta de entrada envidraçada com dois painéis laterais e bandeira (storefront).",
                "Porta de entrada / fachada", b => b.Padrao("Bandeira", 1).Padrao("Bandeira_Altura", 500).Padrao("Largura", 2400).Padrao("Altura", 2800).Padrao("Lateral_Largura", 600)
                    .Padrao("Guarnicao", 0).Padrao("Montante_Folha", 80).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado"))
            .Meta("Giro", 1, "storefront", "vitrine", "entrada de loja", "laterais", "bandeira").Usos(Com, Corp, Ins, Res)
            .Cobre("Porta de entrada envidraçada com laterais e bandeira (storefront)").Construir();
        yield return Portas.PortaGiro("POR-FAC-SER", "Vetra Porta de Serviço", "Porta de entrada / fachada",
                "Porta de serviço (cozinha, área de serviço, fundos) com meio vidro e veneziana opcional.", 1,
                ajustes: b => b.Padrao("Tipo_Folha", 9).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Alumínio branco").PadraoTexto("Material_Batente", "Alumínio branco")
                    .PadraoTexto("Uso", "Externa"))
            .Meta("Giro", 1, "serviço", "cozinha", "área de serviço", "fundos").Usos(Res, Com, Hot).Cobre("Porta de serviço (cozinha / área de serviço)").Construir();

        // ---- 1.17 comerciais e industriais
        yield return Portas.PortaGaragem("POR-ENR-TRV", "Vetra Porta de Enrolar Transvision", "Porta de enrolar comercial",
                "Porta de enrolar comercial com cortina vazada (transvision) ou microperfurada, que deixa ver a vitrine com a loja fechada.", Portas.Garagem.Enrolar)
            .Padrao("Tipo_Cortina", 2).PadraoTexto("Uso", "Comercial")
            .Retipar(T(("Largura", 2500), ("Altura", 2200)), T(("Largura", 5000)))
            .Meta("Enrolar", 1, "transvision", "vazada", "microperfurada", "loja", "vitrine").Usos(Com)
            .Cobre("1.17 Portas comerciais e industriais", "Porta de enrolar transvision (vazada) e microperfurada").Construir();
        yield return Portas.PortaCorrerSobrepor("POR-VID-COR", "Vetra Porta de Vidro Temperado de Correr", "Porta de vidro",
                "Duas folhas de vidro temperado de correr com kit aparente (trilho e roldanas à vista).", 2, celeiro: true,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Montante_Folha", 20).Padrao("Folha_Espessura", 10).Padrao("Altura", 2200)
                    .PadraoTexto("Material_Folha", "Aço inox").PadraoTexto("Material_Ferragem", "Aço inox").PadraoTexto("Material_Vidro", "Vidro temperado 10 mm"))
            .Meta("Correr", 2, "vidro temperado", "kit aparente", "roldanas").Usos(Com, Corp, Res).Cobre("Porta de vidro temperado de correr (kit aparente)").Construir();
        yield return TirasPvc().Usos(Ind, Com, Sau).Cobre("Cortina de tiras de PVC (passagem de empilhadeira e câmaras)").Construir();
        yield return PortaRapida().Usos(Ind, Com, Sau).Cobre("Porta rápida de lona (enrolar em PVC)").Construir();
        yield return GuilhotinaIndustrial().Usos(Ind).Cobre("Porta guilhotina vertical industrial").Construir();
        var pcf = Portas.PortaCorrerSobrepor("POR-PCF-COR", "Vetra Porta Corta-Fogo de Correr", "Porta corta-fogo",
            "Porta corta-fogo de correr de aço com trilho inclinado, contrapeso e fechamento automático por fusível ou eletroímã.", 1,
            ajustes: b => b.Padrao("Folha_Espessura", 60).Padrao("Resistencia_Fogo", 120).Padrao("Largura", 2500).Padrao("Altura", 2500).Padrao("Sobreposicao", 100)
                .Padrao("Fechadura", 0).Comprimento("Contrapeso_Largura", 200, grupo: GrupoParametro.Construcao)
                .Comprimento("Contrapeso_Altura", 800, grupo: GrupoParametro.Construcao)
                .PadraoTexto("Material_Folha", "Aço com núcleo de lã de rocha").PadraoTexto("Material_Batente", "Aço").PadraoTexto("Uso", "Corta-fogo industrial"));
        {
            var ya = pcf.Y("-Batente_Prof / 2");
            var y0 = pcf.Y(ya, "-Trilho_Profundidade");
            var zf1 = pcf.Z(pcf.Z("Altura"), "Sobreposicao");
            var xt = pcf.X(pcf.X("Largura / 2"), "Largura + 2 * Sobreposicao");
            pcf.Caixa("Contrapeso", Eixo.Y, (pcf.X(xt, "-Contrapeso_Largura"), xt), (y0, ya), (pcf.Z(zf1, "-Contrapeso_Altura"), zf1), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        }
        yield return pcf.Meta("Correr", 1, "corta-fogo", "PCF de correr", "fusível", "contrapeso", "industrial").Usos(Ind, Com, Corp, Ins)
            .Cobre("Porta corta-fogo de correr (industrial, com contrapeso)").Construir();
        yield return Doca().Usos(Ind, Com).Cobre("Porta de doca com abrigo, niveladora e para-choques").Construir();
        yield return Ampliacao.Camarao("POR-CAM-6", "Vetra Porta Camarão de Vidro 6 Folhas", 6)
            .Meta("Dobrável (camarão)", 6, "camarão", "bifold", "dobrável de vidro", "varanda", "área gourmet").Usos(Res, Com, Hot)
            .Cobre("Porta dobrável de vidro (camarão de 6 folhas)").Construir();

        // ---- 1.18 saúde, educação e acessibilidade
        yield return Portas.PortaGiro("POR-HOS-LEI", "Vetra Porta Hospitalar de Leito", "Porta hospitalar",
                "Porta de quarto/enfermaria com folha e meia (passagem de leito), visor, chapa de proteção e faixa bate-maca.", 2,
                ajustes: b => b.Padrao("Assimetrica", 1).Padrao("Folha_Ativa_Largura", 900).Padrao("Largura", 1300).Padrao("Tipo_Folha", 2).Padrao("Visor_Base", 1100)
                    .Padrao("Visor_Largura", 200).Padrao("Protecao_Impacto", 1).Padrao("Bate_Maca", 1).Padrao("Mola_Aerea", 1).Padrao("Guarnicao", 0)
                    .PadraoTexto("Material_Folha", "Laminado melamínico (HPL)").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Uso", "Interna - saúde"))
            .Meta("Giro", 2, "hospital", "leito", "maca", "bate-maca", "folha e meia", "enfermaria").Usos(Sau)
            .Cobre("1.18 Portas para saúde, educação e acessibilidade", "Porta de leito hospitalar (folha e meia, visor, bate-maca)",
                "Chapa de proteção contra impacto e faixa bate-maca (todas as portas)").Construir();
        yield return Portas.PortaCorrerSobrepor("POR-HOS-HER", "Vetra Porta Hermética de Correr", "Porta hospitalar",
                "Porta automática de correr hermética para centro cirúrgico, com visor e vedação perimetral (mantém o diferencial de pressão).", 1, automatica: true,
                ajustes: b => b.Padrao("Tipo_Folha", 2).Padrao("Visor_Largura", 400).Padrao("Visor_Altura", 400).Padrao("Visor_Base", 1200).Padrao("Folha_Espessura", 45)
                    .Padrao("Largura", 1400).Padrao("Protecao_Impacto", 1).PadraoTexto("Material_Folha", "Aço inox").PadraoTexto("Uso", "Interna - saúde")
                    .SimNao("Vedacao_Hermetica", true, "Vedação hermética perimetral (fitas nos perfis e no caixilho).", grupo: GrupoParametro.Dados)
                    .Texto("Classe_Estanqueidade", "Hermética (diferencial de pressão)", "Classe de estanqueidade ao ar (ex.: EN 12207)."))
            .Meta("Correr", 1, "hermética", "centro cirúrgico", "sala de operação", "automática", "hospital").Usos(Sau)
            .Cobre("Porta hermética de correr automática (centro cirúrgico)").Construir();
        yield return Portas.PortaGiro("POR-HOS-RX", "Vetra Porta Radiológica", "Porta hospitalar",
                "Porta de sala de raio-X com lençol de chumbo na folha, batente de aço e visor de vidro plumbífero.", 1,
                ajustes: Radiologica)
            .Meta("Giro", 1, "raio-x", "radiológica", "chumbo", "plumbífero", "tomografia").Usos(Sau)
            .Cobre("Porta radiológica com blindagem de chumbo e visor plumbífero").Construir();
        yield return Portas.PortaCorrerSobrepor("POR-HOS-RXC", "Vetra Porta Radiológica de Correr", "Porta hospitalar",
                "Porta radiológica de correr aparente com blindagem de chumbo e visor plumbífero.", 1, ajustes: b => { Radiologica(b); b.Padrao("Largura", 1300); })
            .Meta("Correr", 1, "raio-x", "radiológica", "chumbo").Usos(Sau).Cobre("Porta radiológica de correr").Construir();
        var frg = Portas.PortaGiro("POR-FRI-GIR", "Vetra Porta Frigorífica de Giro", "Porta frigorífica",
            "Porta de câmara frigorífica de giro com folha isotérmica de PUR, dobradiças reforçadas, puxador com trinco e cortina de tiras opcional.", 1,
            ajustes: b => { Frigorifica(b); b.Padrao("Folha_Espessura", 100).Padrao("Batente_Prof", 200); });
        CortinaTiras(frg, new RetXZ(frg.X(frg.X("-Largura / 2"), "Batente_Face"), frg.X(frg.X("Largura / 2"), "-Batente_Face"), frg.Z("Folga_Piso"),
            frg.Z(frg.Z("Altura"), "-Batente_Face")), frg.Y(frg.Y(frg.Y("-Batente_Prof / 2"), "Batente_Prof"), "Folga"), null);
        frg.Retipar(T(("Largura", 800)), T(("Largura", 1200)));
        yield return frg.Meta("Giro", 1, "câmara fria", "frigorífica", "isotérmica", "PUR").Usos(Ind, Com, Sau)
            .Cobre("Porta de câmara frigorífica de giro (isotérmica)", "Cortina de tiras de PVC opcional").Construir();
        var frc = Portas.PortaCorrerSobrepor("POR-FRI-COR", "Vetra Porta Frigorífica de Correr", "Porta frigorífica",
            "Porta de câmara frigorífica de correr (menor infiltração de ar que a de giro), folha isotérmica e cortina de tiras opcional.", 1,
            ajustes: b => { Frigorifica(b); b.Padrao("Folha_Espessura", 120).Padrao("Largura", 1500).Padrao("Altura", 2400); });
        CortinaTiras(frc, new RetXZ(frc.X("-Largura / 2"), frc.X("Largura / 2"), frc.Z("Folga_Piso"), frc.Z("Altura")),
            frc.Y(frc.Y(frc.Y("-Batente_Prof / 2"), "Batente_Prof"), "Folga"), null);
        yield return frc.Meta("Correr", 1, "câmara fria", "frigorífica", "isotérmica").Usos(Ind, Com, Sau).Cobre("Porta de câmara frigorífica de correr").Construir();
        yield return Portas.PortaGiro("POR-SLI", "Vetra Porta de Sala Limpa", "Porta hospitalar",
                "Porta faceada (sem frisos) para sala limpa, laboratório e farmácia, com visor nivelado e mola aérea.", 1,
                ajustes: b => b.Padrao("Tipo_Folha", 2).Padrao("Visor_Largura", 300).Padrao("Visor_Altura", 400).Padrao("Visor_Base", 1200).Padrao("Mola_Aerea", 1)
                    .Padrao("Guarnicao", 0).Padrao("Largura", 1000).PadraoTexto("Material_Folha", "Aço inox").PadraoTexto("Material_Batente", "Aço inox")
                    .PadraoTexto("Uso", "Interna - sala limpa").Texto("Classe_Sala_Limpa", "ISO 7 (ABNT NBR ISO 14644)", "Classe de limpeza do ambiente."))
            .Meta("Giro", 1, "sala limpa", "laboratório", "farmácia", "clean room").Usos(Sau, Ind, Edu).Cobre("Porta de sala limpa (faceada, com visor)").Construir();
        yield return Portas.PortaGiro("POR-ESC", "Vetra Porta de Sala de Aula", "Porta escolar",
                "Porta de sala de aula com visor, chapa de proteção, mola aérea e vão de 1,00 m.", 1,
                ajustes: b => b.Padrao("Largura", 1000).Padrao("Tipo_Folha", 2).Padrao("Visor_Base", 1000).Padrao("Protecao_Impacto", 1).Padrao("Mola_Aerea", 1)
                    .PadraoTexto("Material_Folha", "Laminado melamínico (HPL)").PadraoTexto("Uso", "Interna - educacional"))
            .Meta("Giro", 1, "escola", "sala de aula", "visor").Usos(Edu, Ins).Cobre("Porta de sala de aula (visor e proteção)").Construir();
        yield return Portas.PortaGiro("POR-ACE", "Vetra Porta Acessível NBR 9050", "Porta acessível",
                "Porta acessível: vão livre calculado e verificado, puxador horizontal na face de fechamento, maçaneta de alavanca e chapa de proteção de 40 cm.", 1,
                ajustes: b => b.Padrao("Largura", 1000).Padrao("Protecao_Impacto", 1).Padrao("Macaneta_Altura", 1000)
                    .SimNao("Puxador_Horizontal", true, "Puxador horizontal na face de fechamento (NBR 9050).")
                    .Comprimento("Puxador_Horizontal_Altura", 900, grupo: GrupoParametro.Construcao, descricao: "Altura do puxador horizontal (NBR 9050: 0,90 m).")
                    .Comprimento("Puxador_Horizontal_Comprimento", 400, grupo: GrupoParametro.Construcao, descricao: "Comprimento mínimo 0,40 m.")
                    .Comprimento("Vao_Livre", 0, "Largura - 2 * Batente_Face - Folha_Espessura", GrupoParametro.Dados, descricao: "Vão livre com a folha aberta a 90°.")
                    .Comprimento("Vao_Livre_Minimo", 800, grupo: GrupoParametro.Dados, descricao: "Vão livre mínimo exigido (NBR 9050: 0,80 m).")
                    .SimNao("Atende_NBR9050", false, "Vão livre maior ou igual ao mínimo.", "not(Vao_Livre < Vao_Livre_Minimo)", GrupoParametro.Dados),
                porFolha: PuxadorHorizontal)
            .Retipar(T(("Largura", 1100)), T(("Largura", 1200)))
            .Meta("Giro", 1, "acessível", "acessibilidade", "PCD", "NBR 9050", "cadeirante", "sanitário acessível")
            .Usos(Res, Com, Corp, Sau, Edu, Hot, Ins).Cobre("Porta acessível (NBR 9050: vão livre, puxador horizontal e proteção)").Construir();

        // ---- 1.19 segurança, hotelaria e estilos
        yield return Portas.PortaGiro("POR-PRI-CHA", "Vetra Porta de Cela em Chapa", "Porta prisional",
                "Porta de cela em chapa de aço com visor de vigilância e guichê de alimentação basculante.", 1,
                ajustes: b => b.Padrao("Largura", 900).Padrao("Folha_Espessura", 60).Padrao("Batente_Face", 80).Padrao("Batente_Prof", 200).Padrao("Tipo_Folha", 2)
                    .Padrao("Visor_Largura", 100).Padrao("Visor_Altura", 300).Padrao("Visor_Base", 1450).Padrao("Guarnicao", 0).Padrao("Dobradica_Altura", 160)
                    .PadraoTexto("Material_Folha", "Aço").PadraoTexto("Material_Batente", "Aço").PadraoTexto("Uso", "Prisional")
                    .SimNao("Guiche", true, "Guichê de alimentação (portinhola basculante).").Comprimento("Guiche_Largura", 400, grupo: GrupoParametro.Construcao)
                    .Comprimento("Guiche_Altura", 200, grupo: GrupoParametro.Construcao).Comprimento("Guiche_Base", 1000, grupo: GrupoParametro.Construcao)
                    .Comprimento("Guiche_Moldura", 30, grupo: GrupoParametro.Construcao),
                porFolha: Guiche)
            .Meta("Giro", 1, "cela", "presídio", "penitenciária", "guichê", "socioeducativo").Usos(Seg, Ins)
            .Cobre("1.19 Portas de segurança, hotelaria e estilos", "Porta de cela em chapa com guichê de alimentação e visor").Construir();
        yield return Portas.Portao("POR-PRI-GRA", "Vetra Porta de Cela em Grade", "Porta de cela em gradil de aço (barras e travessas).", Portas.TipoPortao.Giro1,
                ajustes: b => b.Padrao("Largura", 900).Padrao("Tipo_Preenchimento", 4).Padrao("Barras", 8).Padrao("Travessas", 3).Padrao("Barra_Largura", 32)
                    .Padrao("Quadro_Perfil", 80).Padrao("Folga_Piso", 20).PadraoTexto("Material_Folha", "Aço").PadraoTexto("Uso", "Prisional"))
            .Meta("Giro", 1, "cela", "grade", "presídio", "carceragem").Usos(Seg, Ins).Cobre("Porta de cela em grade (gradil de aço)").Construir();
        yield return Portas.PortaGiro("POR-BLI-VID", "Vetra Porta de Vidro Blindado", "Porta de segurança",
                "Porta dupla de vidro blindado em caixilho de aço (agências bancárias, joalherias, portarias).", 2,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Vidro_Espessura", 40).Padrao("Montante_Folha", 120).Padrao("Folha_Espessura", 70).Padrao("Batente_Face", 80)
                    .Padrao("Batente_Prof", 180).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Aço").PadraoTexto("Material_Batente", "Aço")
                    .PadraoTexto("Material_Vidro", "Vidro blindado").PadraoTexto("Uso", "Externa")
                    .Texto("Classe_Seguranca", "Nível III (ABNT NBR 15000)"))
            .Meta("Giro", 2, "blindada", "vidro blindado", "banco", "agência", "joalheria").Usos(Seg, Com, Corp).Cobre("Porta de vidro blindado (agência bancária)").Construir();
        yield return Portas.Giratoria(4, "POR-GRT-DET", "Vetra Porta Giratória Detectora de Metais",
                "Porta giratória de agência bancária com detector de metais e travamento automático das alas.")
            .Padrao("Largura", 1500).SimNao("Detector_Metais", true, "Detector de metais com travamento.", grupo: GrupoParametro.Dados).PadraoTexto("Uso", "Externa - segurança")
            .Retipar(T(("Largura", 1800)))
            .Meta("Giratória", 4, "detector de metais", "banco", "agência", "segurança").Usos(Seg, Com, Ins).Cobre("Porta giratória detectora de metais (bancos)").Construir();
        yield return Portas.PortaGiro("POR-HOT-QUA", "Vetra Porta de Quarto de Hotel", "Porta de hotel",
                "Porta de quarto de hotel corta-fogo (30 min) e acústica, com fechadura eletrônica, olho mágico e mola aérea.", 1,
                ajustes: b => b.Padrao("Largura", 900).Padrao("Resistencia_Fogo", 30).Padrao("Isolamento_Acustico_Rw", 33).Padrao("Mola_Aerea", 1).Padrao("Folha_Espessura", 45)
                    .Padrao("Soleira", 1).SimNao("Olho_Magico", true, "Olho mágico (visor grande-angular).")
                    .Comprimento("Olho_Magico_Altura", 1500, grupo: GrupoParametro.Construcao).Texto("Tipo_Fechadura", "Eletrônica por cartão (RFID)", "Fechadura e controle de acesso.")
                    .PadraoTexto("Uso", "Interna - hotelaria"),
                porFolha: OlhoMagico)
            .Meta("Giro", 1, "hotel", "quarto", "olho mágico", "corta-fogo", "acústica", "flat").Usos(Hot, Res, Sau)
            .Cobre("Porta de quarto de hotel (corta-fogo, acústica, olho mágico)").Construir();
        yield return Portas.PortaGiro("POR-HOT-CON", "Vetra Porta de Comunicação entre Quartos", "Porta de hotel",
                "Duas folhas costas com costas no mesmo batente (quartos conjugados): cada lado abre só pelo seu quarto.", 1,
                ajustes: b => b.Padrao("Batente_Prof", 180).Padrao("Folha_Espessura", 40).Padrao("Isolamento_Acustico_Rw", 40).Padrao("Resistencia_Fogo", 30)
                    .SimNao("Folha_Oposta", true, "Segunda folha no lado oposto.").PadraoTexto("Uso", "Interna - hotelaria"),
                porFolha: SegundaFolha)
            .Meta("Giro", 2, "connecting door", "quartos conjugados", "hotel", "comunicação").Usos(Hot)
            .Cobre("Porta de comunicação entre quartos (duas folhas costas com costas)").Construir();
        yield return Portas.PortaGiro("POR-VAI-INX", "Vetra Porta Vaivém Inox com Visor", "Porta de giro",
                "Porta vaivém dupla de aço inox com visores e chapa de proteção (cozinha industrial, restaurante, hospital).", 2, Portas.Giro.Vaivem,
                ajustes: b => b.Padrao("Tipo_Folha", 2).Padrao("Visor_Largura", 300).Padrao("Visor_Altura", 300).Padrao("Visor_Base", 1300).Padrao("Protecao_Impacto", 1)
                    .Padrao("Protecao_Altura", 600).Padrao("Guarnicao", 0).PadraoTexto("Material_Folha", "Aço inox").PadraoTexto("Material_Batente", "Aço inox")
                    .PadraoTexto("Uso", "Interna - cozinha industrial"))
            .Meta("Vaivém", 2, "vaivém", "cozinha industrial", "restaurante", "inox", "visor").Usos(Com, Hot, Sau, Ind)
            .Cobre("Porta vaivém inox com visor (cozinha industrial)").Construir();
        yield return Portas.PortaGiro("POR-COL-ALM", "Vetra Porta Colonial Almofadada 2 Folhas", "Porta colonial",
                "Porta colonial de madeira maciça com duas folhas almofadadas, bandeira de vidro e guarnições largas.", 2,
                ajustes: b => b.Padrao("Tipo_Folha", 5).Padrao("Bandeira", 1).Padrao("Bandeira_Altura", 500).Padrao("Altura", 2700).Padrao("Largura", 1600)
                    .Padrao("Folha_Espessura", 45).Padrao("Guarnicao_Largura", 120).Padrao("Almofada_Margem", 150)
                    .PadraoTexto("Material_Folha", "Madeira maciça").PadraoTexto("Uso", "Externa"))
            .Meta("Giro", 2, "colonial", "almofadada", "casarão", "patrimônio", "madeira maciça").Usos(His, Res, Ins)
            .Cobre("Porta colonial almofadada de 2 folhas com bandeira").Construir();
        yield return Portas.PortaCorrerNoVao("POR-SHO", "Vetra Porta Shoji", "Porta oriental",
                "Porta de correr japonesa shoji: quadro de madeira, treliça kumiko e papel washi translúcido.",
                new[] { new Portas.FolhaCorrer(TipoFolha.Correr, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: b => b.Inteiro("Kumiko_V", 3, 0, 5, "Ripas verticais da treliça kumiko.").Inteiro("Kumiko_H", 5, 0, 5, "Ripas horizontais da treliça kumiko.")
                    .Comprimento("Kumiko_Largura", 15, grupo: GrupoParametro.Construcao).Padrao("Montante_Folha", 40).Padrao("Folha_Espessura", 30)
                    .Padrao("Trilho_Inferior", 0).Padrao("Guarnicao", 0).Padrao("Fechadura", 0).PadraoTexto("Material_Folha", "Madeira hinoki")
                    .PadraoTexto("Material_Batente", "Madeira hinoki").PadraoTexto("Material_Vidro", "Papel washi"),
                porFolha: Kumiko)
            .Meta("Correr", 2, "shoji", "kumiko", "japonesa", "oriental", "washi").Usos(Res, Hot, His).Cobre("Porta shoji de correr (treliça kumiko)").Construir();
        yield return Portas.PortaCorrerNoVao("POR-FUS", "Vetra Porta Fusuma", "Porta oriental",
                "Porta de correr japonesa fusuma: painel opaco revestido de papel, com puxadores embutidos (hikite).",
                new[] { new Portas.FolhaCorrer(TipoFolha.Correr, 1), new Portas.FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: b => b.Padrao("Tipo_Folha", 1).Padrao("Folha_Espessura", 20).Padrao("Trilho_Inferior", 0).Padrao("Guarnicao", 0).Padrao("Puxador_Projecao", 3)
                    .PadraoTexto("Material_Folha", "Papel fusuma").PadraoTexto("Material_Batente", "Madeira hinoki"))
            .Meta("Correr", 2, "fusuma", "japonesa", "oriental", "divisória").Usos(Res, Hot, His).Cobre("Porta fusuma de correr (painel opaco)").Construir();
        yield return Portas.PortaGiro("POR-FER", "Vetra Porta de Ferro Forjado com Vidro", "Porta de ferro",
                "Porta dupla de ferro com vidro e grade decorativa em ferro forjado (barras e arabescos).", 2,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Altura", 2400).Padrao("Montante_Folha", 80).Padrao("Guarnicao", 0)
                    .SimNao("Ferro_Forjado", true, "Grade decorativa de ferro forjado.").Inteiro("Grade_Barras", 4, 2, 12, "Barras da grade decorativa.")
                    .Comprimento("Grade_Barra_Largura", 16, grupo: GrupoParametro.Construcao).Comprimento("Grade_Afastamento", 10, grupo: GrupoParametro.Construcao)
                    .Comprimento("Arabesco_Raio", 200, grupo: GrupoParametro.Construcao).Material("Material_Grade", "Ferro forjado preto")
                    .PadraoTexto("Material_Folha", "Ferro pintado").PadraoTexto("Material_Batente", "Ferro pintado").PadraoTexto("Uso", "Externa"),
                porFolha: FerroForjado)
            .Meta("Giro", 2, "ferro forjado", "arabesco", "clássica", "provençal").Usos(Res, His, Hot).Cobre("Porta de ferro forjado com vidro (arabescos)").Construir();
        yield return Portas.PortaGiro("POR-ART", "Vetra Porta Art Déco", "Porta de estilo",
                "Porta dupla art déco com frisos escalonados em relevo e friso central.", 2,
                ajustes: b => b.Padrao("Altura", 2400).SimNao("Frisos_Deco", true, "Frisos escalonados em relevo.")
                    .Comprimento("Deco_Margem", 80, grupo: GrupoParametro.Construcao).Comprimento("Deco_Friso", 20, grupo: GrupoParametro.Construcao)
                    .Comprimento("Deco_Relevo", 6, grupo: GrupoParametro.Construcao).PadraoTexto("Material_Folha", "Madeira laqueada").PadraoTexto("Uso", "Externa"),
                porFolha: ArtDeco)
            .Meta("Giro", 2, "art déco", "art deco", "escalonada", "geométrica").Usos(Res, His, Hot, Corp).Cobre("Porta art déco (frisos escalonados)").Construir();
    }

    private static void Radiologica(ReceitaBuilder b) =>
        b.Padrao("Tipo_Folha", 2).Padrao("Largura", 1100).Padrao("Folha_Espessura", 50).Padrao("Visor_Largura", 300).Padrao("Visor_Altura", 300).Padrao("Visor_Base", 1300)
         .Padrao("Batente_Face", 60).Padrao("Guarnicao", 0).Padrao("Mola_Aerea", 1)
         .PadraoTexto("Material_Folha", "Madeira com lençol de chumbo").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Material_Vidro", "Vidro plumbífero")
         .PadraoTexto("Uso", "Interna - radiologia")
         .Comprimento("Blindagem_Chumbo", 2, grupo: GrupoParametro.Dados, descricao: "Espessura do lençol de chumbo (1 a 4 mm, conforme cálculo de blindagem).");

    private static void Frigorifica(ReceitaBuilder b)
    {
        ParametrosTiras(b, false);
        b.Padrao("Tiras", 7).Padrao("Tira_Largura", 150).Padrao("Largura", 1000).Padrao("Batente_Face", 80).Padrao("Dobradica_Altura", 180).Padrao("Dobradica_Projecao", 40).Padrao("Puxador_Comprimento", 250)
         .Padrao("Puxador_Projecao", 80).Padrao("Guarnicao", 0).Padrao("Soleira", 1)
         .PadraoTexto("Material_Folha", "Painel isotérmico PUR").PadraoTexto("Material_Batente", "Aço inox").PadraoTexto("Uso", "Câmara frigorífica")
         .Texto("Temperatura_Camara", "-20 °C a +10 °C", "Faixa de temperatura de trabalho.")
         .SimNao("Resistencia_Aquecimento", true, "Resistência elétrica no batente/soleira (câmaras de congelados).", grupo: GrupoParametro.Dados);
    }

    // =================================================================== janelas

    public static IEnumerable<Receita> Janelas_()
    {
        var P = (TipoFolha t) => new Janelas.Painel(t);
        // ---- 2.18 comerciais, industriais e institucionais
        yield return Janelas.JanelaPaineis("JAN-FIT", "Vetra Janela em Fita Contínua", "Janela em fita",
                "Faixa horizontal contínua de módulos fixos e maxim-ar (escritórios, escolas, galpões).", Janelas.Modo.Montantes,
                new[] { P(TipoFolha.Fixo), P(TipoFolha.MaximAr), P(TipoFolha.Fixo), P(TipoFolha.MaximAr), P(TipoFolha.Fixo), P(TipoFolha.MaximAr) },
                ajustes: b => b.Padrao("Largura", 6000).Padrao("Altura", 800).Padrao("Peitoril", 1200))
            .Meta("Maxim-ar", 6, "fita", "faixa contínua", "ribbon window", "galpão", "escritório").Usos(Corp, Ind, Edu, Com, Ins)
            .Cobre("2.18 Janelas comerciais, industriais e institucionais", "Janela em fita contínua (faixa horizontal)").Construir();
        var bas = Janelas.JanelaPaineis("JAN-BAS-IND", "Vetra Janela Basculante Industrial", "Janela industrial",
            "Janela de aço para galpão com três basculantes, quadriculado de vidro e haste de acionamento.", Janelas.Modo.Montantes,
            new[] { P(TipoFolha.Basculante), P(TipoFolha.Basculante), P(TipoFolha.Basculante) },
            ajustes: b => b.Padrao("Largura", 3000).Padrao("Altura", 1500).Padrao("Peitoril", 1500).Padrao("Divisoes_V", 1).Padrao("Divisoes_H", 1).Padrao("Montante", 60)
                .Padrao("Peitoril_Externo", 0).PadraoTexto("Material_Marco", "Aço pintado").PadraoTexto("Material_Folha", "Aço pintado").PadraoTexto("Tipo_Vidro", "Aramado 6 mm")
                .SimNao("Haste_Acionamento", true, "Haste vertical de acionamento conjunto dos basculantes."));
        {
            var q = Janelas.Planos(bas);
            var xh = bas.X("Largura / 2 - Marco_Face - Puxador_Comprimento");
            bas.Caixa("Haste de acionamento", Eixo.Y, (xh, bas.X(xh, "Puxador_Secao")), (bas.Y(q.YA, "-Puxador_Projecao"), q.YA), (q.Z0i, q.ZTi),
                Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Haste_Acionamento", fino: true));
        }
        yield return bas.Meta("Basculante", 3, "industrial", "galpão", "aço", "haste").Usos(Ind, Com, Edu)
            .Cobre("Janela basculante industrial (galpão, com haste de acionamento)").Construir();
        yield return Janelas.JanelaPaineis("JAN-VEN-IND", "Vetra Veneziana Industrial 3 Módulos", "Veneziana e brise",
                "Veneziana de lâminas fixas de aço para ventilação permanente de galpões e casas de máquinas.", Janelas.Modo.Montantes,
                new[] { P(TipoFolha.Veneziana), P(TipoFolha.Veneziana), P(TipoFolha.Veneziana) },
                ajustes: b => b.Padrao("Largura", 3600).Padrao("Altura", 1200).Padrao("Peitoril", 2000).Padrao("Laminas", 15).Padrao("Peitoril_Externo", 0)
                    .PadraoTexto("Material_Marco", "Aço galvanizado").PadraoTexto("Material_Folha", "Aço galvanizado"))
            .Meta("Veneziana (lâminas)", 3, "ventilação", "galpão", "casa de máquinas", "industrial").Usos(Ind, Com, Ins)
            .Cobre("Veneziana industrial de ventilação (3 módulos)").Construir();
        var gui = Janelas.JanelaPaineis("JAN-GUI-BLI", "Vetra Guichê Blindado com Passa-Documentos", "Guichê / bilheteria",
            "Guichê de atendimento ou bilheteria com vidro blindado, bancada passante, bandeja passa-documentos e fala-escuta.", Janelas.Modo.Montantes,
            new[] { P(TipoFolha.Fixo) },
            ajustes: b => b.Padrao("Largura", 1200).Padrao("Altura", 900).Padrao("Peitoril", 1000).Padrao("Vidro_Espessura", 40).Padrao("Marco_Prof", 120).Padrao("Peitoril_Externo", 0)
                .PadraoTexto("Material_Marco", "Aço").PadraoTexto("Material_Vidro", "Vidro blindado").PadraoTexto("Tipo_Vidro", "Blindado nível III (NBR 15000)")
                .PadraoTexto("Classe_Seguranca", "Nível III")
                .Comprimento("Parede_Espessura", 200, grupo: GrupoParametro.Construcao, instancia: true)
                .Comprimento("Bancada_Espessura", 40, grupo: GrupoParametro.Construcao).Comprimento("Bancada_Projecao", 300, grupo: GrupoParametro.Construcao)
                .Material("Material_Bancada", "Granito")
                .SimNao("Passa_Documentos", true, "Bandeja passa-documentos sob o vidro.").Comprimento("Passa_Largura", 300, grupo: GrupoParametro.Construcao)
                .Comprimento("Passa_Profundidade", 40, grupo: GrupoParametro.Construcao)
                .SimNao("Fala_Escuta", true, "Fala-escuta (passa-voz) no vidro.").Comprimento("Fala_Altura", 250, grupo: GrupoParametro.Construcao));
        {
            var xe = gui.X("-Largura / 2");
            var xd = gui.X("Largura / 2");
            var yi = gui.Y("-Parede_Espessura / 2");
            var yx = gui.Y("Parede_Espessura / 2");
            gui.Caixa("Bancada", Eixo.X, (xe, xd), (gui.Y(yi, "-Bancada_Projecao"), gui.Y(yx, "Bancada_Projecao")), (gui.Z("-Bancada_Espessura"), Z0),
                Est(SubcategoriaVetra.Peitoril, "Material_Bancada"));
            gui.Caixa("Bandeja passa-documentos", Eixo.Y, (gui.X("-Passa_Largura / 2"), gui.X("Passa_Largura / 2")),
                (gui.Y(yi, "-Bancada_Projecao / 2"), gui.Y(yx, "Bancada_Projecao / 2")), (gui.Z("-Passa_Profundidade"), Z0),
                Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Passa_Documentos"));
            var zf = gui.Z("Fala_Altura");
            gui.Caixa("Fala-escuta", Eixo.Y, (gui.X("-Puxador_Comprimento / 2"), gui.X("Puxador_Comprimento / 2")), (gui.Y("-Marco_Prof / 2"), gui.Y("Marco_Prof / 2")),
                (zf, gui.Z(zf, "Puxador_Comprimento")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Fala_Escuta", fino: true));
        }
        yield return gui.Meta("Fixa", 1, "guichê", "bilheteria", "caixa", "passa-documentos", "blindado", "atendimento").Usos(Seg, Com, Ins, Sau)
            .Cobre("Guichê / bilheteria blindada com passa-documentos e fala-escuta").Construir();
        yield return Janelas.JanelaPaineis("JAN-ESC", "Vetra Janela de Sala de Aula", "Janela escolar",
                "Janela de correr de duas folhas com bandeira basculante alta (ventilação cruzada em salas de aula).", Janelas.Modo.Correr,
                new[] { new Janelas.Painel(TipoFolha.Correr, Trilho: 1), new Janelas.Painel(TipoFolha.Correr, Trilho: 0) },
                ajustes: b => b.Padrao("Largura", 2400).Padrao("Altura", 1600).Padrao("Peitoril", 1000).Padrao("Bandeira", 1).Padrao("Bandeira_Tipo", 2).Padrao("Bandeira_Altura", 450))
            .Meta("Correr", 2, "escola", "sala de aula", "bandeira basculante").Usos(Edu, Ins, Corp).Cobre("Janela de sala de aula (correr com bandeira basculante)").Construir();
        var lim = Janelas.JanelaPaineis("JAN-LIM", "Vetra Janela com Limitador de Abertura", "Janela de segurança de uso",
            "Janela maxim-ar com limitador de abertura (10 cm) contra quedas: quartos de hospital, escolas, hotéis e residenciais altos.", Janelas.Modo.Montantes,
            new[] { P(TipoFolha.MaximAr) },
            ajustes: b => b.Padrao("Largura", 1000).Padrao("Altura", 1000).SimNao("Limitador", true, "Limitador de abertura.")
                .Comprimento("Limitador_Abertura", 100, grupo: GrupoParametro.Dados, descricao: "Abertura máxima permitida pelo limitador."));
        {
            var q = Janelas.Planos(lim);
            var x1 = lim.X(q.XDi, "-Puxador_Comprimento / 2");
            lim.Caixa("Limitador de abertura", Eixo.Y, (lim.X(x1, "-Puxador_Comprimento"), x1), (lim.Y(q.YA, "-Puxador_Projecao"), q.YA), (q.Z0i, lim.Z(q.Z0i, "Puxador_Secao")),
                Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Limitador", fino: true));
        }
        yield return lim.Meta("Maxim-ar", 1, "limitador", "trava", "antiqueda", "hospital", "escola").Usos(Sau, Edu, Hot, Res)
            .Cobre("Janela com limitador de abertura (saúde, educação, hotelaria)").Construir();
        var pev = Janelas.JanelaPaineis("JAN-PEV", "Vetra Janela com Persiana entre Vidros", "Janela fixa",
            "Vidro duplo com persiana de lâminas integrada entre os vidros (higiênica: sem acúmulo de pó), para hospitais e escritórios.", Janelas.Modo.Montantes,
            new[] { P(TipoFolha.Fixo) },
            ajustes: b => b.Padrao("Largura", 1500).Padrao("Altura", 1400).Padrao("Vidro_Espessura", 30).PadraoTexto("Tipo_Vidro", "Duplo 6 + 18 + 6 com persiana")
                .SimNao("Persiana_Integrada", true, "Persiana entre vidros.").Inteiro("Laminas_Persiana", 24, 2, 30, "Lâminas da persiana entre vidros.")
                .Comprimento("Persiana_Profundidade", 16, grupo: GrupoParametro.Construcao).Comprimento("Lamina_Persiana_Altura", 4, grupo: GrupoParametro.Construcao)
                .Material("Material_Persiana", "Alumínio branco"));
        {
            var q = Janelas.Planos(pev);
            var yc0 = pev.Y(q.YA, "(Marco_Prof - Persiana_Profundidade) / 2");
            pev.Laminas("Lâmina da persiana", new RetXZ(q.XEi, q.XDi, q.Z0i, q.ZM), yc0, pev.Y(yc0, "Persiana_Profundidade"), "Laminas_Persiana", 30, "Lamina_Persiana_Altura",
                "Material_Persiana", "Persiana_Integrada", SubcategoriaVetra.Acessorio);
        }
        yield return pev.Meta("Fixa", 1, "persiana integrada", "entre vidros", "hospital", "escritório").Usos(Sau, Corp, Edu, Hot)
            .Cobre("Janela com persiana entre vidros (hospitalar / corporativa)").Construir();
        yield return Janelas.JanelaPaineis("JAN-ACU", "Vetra Janela Acústica", "Janela acústica",
                "Janela de giro com vidro laminado acústico duplo e marco profundo (hotéis, hospitais, escolas e residências junto a vias).", Janelas.Modo.Montantes,
                new[] { P(TipoFolha.Giro) },
                ajustes: b => b.Padrao("Vidro_Espessura", 32).Padrao("Folha_Prof", 70).Padrao("Marco_Prof", 140).Padrao("Isolamento_Acustico_Rw", 42)
                    .PadraoTexto("Tipo_Vidro", "Duplo laminado acústico 8 + 16 + 8").PadraoTexto("Material_Marco", "PVC").PadraoTexto("Material_Folha", "PVC"))
            .Meta("Giro", 1, "acústica", "antirruído", "vidro laminado acústico").Usos(Hot, Sau, Edu, Res, Corp)
            .Cobre("Janela acústica (vidro laminado duplo)").Construir();

        // ---- 2.19 segurança e estilos
        yield return Janelas.JanelaPaineis("JAN-PRI", "Vetra Janela de Cela Gradeada", "Janelas de segurança",
                "Janela alta de cela com grade de aço e policarbonato antivandalismo (seteira).", Janelas.Modo.Montantes, new[] { P(TipoFolha.Fixo) },
                ajustes: b => b.Padrao("Largura", 600).Padrao("Altura", 400).Padrao("Peitoril", 1800).Padrao("Grade", 1).Padrao("Grade_Barras", 4).Padrao("Grade_Barra_Largura", 25)
                    .Padrao("Peitoril_Externo", 0).PadraoTexto("Material_Marco", "Aço").PadraoTexto("Material_Grade", "Aço").PadraoTexto("Tipo_Vidro", "Policarbonato antivandalismo"))
            .Meta("Fixa", 1, "cela", "presídio", "gradeada", "seteira").Usos(Seg, Ins)
            .Cobre("2.19 Janelas de segurança e de estilos", "Janela de cela gradeada (seteira)").Construir();
        yield return Janelas.JanelaPaineis("JAN-COL-GUI", "Vetra Janela Colonial de Guilhotina", "Janela colonial",
                "Guilhotina dupla de madeira com pinázios (vidros divididos) e guarnição larga.", Janelas.Modo.Guilhotina,
                new[] { new Janelas.Painel(TipoFolha.Guilhotina), new Janelas.Painel(TipoFolha.Guilhotina) },
                ajustes: b => b.Padrao("Largura", 1000).Padrao("Altura", 1600).Padrao("Divisoes_V", 2).Padrao("Divisoes_H", 1).Padrao("Guarnicao", 1).Padrao("Guarnicao_Largura", 100)
                    .PadraoTexto("Material_Marco", "Madeira").PadraoTexto("Material_Folha", "Madeira").PadraoTexto("Material_Peitoril", "Madeira"))
            .Meta("Guilhotina", 2, "colonial", "pinázios", "casarão", "patrimônio").Usos(His, Res, Ins).Cobre("Janela colonial de guilhotina com pinázios").Construir();
        var cg = Janelas.JanelaPaineis("JAN-COL-GIR", "Vetra Janela Colonial de Giro com Escuros", "Janela colonial",
            "Janela de giro de duas folhas com pinázios e escuros internos opcionais (folhas cegas de madeira).", Janelas.Modo.Montantes,
            new[] { new Janelas.Painel(TipoFolha.Giro, Dobradica.Esquerda), new Janelas.Painel(TipoFolha.Giro, Dobradica.Direita) },
            ajustes: b => b.Padrao("Largura", 1200).Padrao("Altura", 1600).Padrao("Divisoes_V", 1).Padrao("Divisoes_H", 2).Padrao("Montante", 12).Padrao("Guarnicao", 1)
                .PadraoTexto("Material_Marco", "Madeira").PadraoTexto("Material_Folha", "Madeira")
                .SimNao("Escuros", false, "Escuros internos (folhas cegas).").Comprimento("Escuro_Espessura", 25, grupo: GrupoParametro.Construcao));
        {
            var q = Janelas.Planos(cg);
            var y1 = cg.Y(q.YA, "-Folga");
            var y0 = cg.Y(y1, "-Escuro_Espessura");
            var est = Est(SubcategoriaVetra.Folha, "Material_Folha", "Escuros");
            cg.Caixa("Escuro esquerdo", Eixo.Y, (q.XEi, cg.X("-Folga / 2")), (y0, y1), (q.Z0i, q.ZM), est);
            cg.Caixa("Escuro direito", Eixo.Y, (cg.X("Folga / 2"), q.XDi), (y0, y1), (q.Z0i, q.ZM), est);
        }
        yield return cg.Meta("Giro", 2, "colonial", "escuros", "pinázios", "patrimônio").Usos(His, Res, Ins)
            .Cobre("Janela colonial de giro com pinázios e escuros internos").Construir();
        var tre = Janelas.JanelaPaineis("JAN-TRE", "Vetra Janela com Treliça (Rótula)", "Janela colonial",
            "Janela de giro com painel externo de treliça de madeira (rótula / muxarabi): privacidade e ventilação.", Janelas.Modo.Montantes,
            new[] { new Janelas.Painel(TipoFolha.Giro, Dobradica.Esquerda), new Janelas.Painel(TipoFolha.Giro, Dobradica.Direita) },
            ajustes: b => b.Padrao("Largura", 1200).Padrao("Altura", 1500).Padrao("Peitoril_Externo", 0).PadraoTexto("Material_Marco", "Madeira").PadraoTexto("Material_Folha", "Madeira")
                .SimNao("Trelica", true, "Painel de treliça externo.").Inteiro("Trelica_Divisoes", 10, 2, 16, "Ripas da treliça em cada direção.")
                .Comprimento("Trelica_Ripa", 20, grupo: GrupoParametro.Construcao).Comprimento("Trelica_Espessura", 25, grupo: GrupoParametro.Construcao)
                .Material("Material_Trelica", "Madeira"));
        {
            var q = Janelas.Planos(tre);
            var yt0 = tre.Y(q.YB, "Folga");
            var yt1 = tre.Y(yt0, "Trelica_Espessura");
            var ri = tre.AnelXZ("Quadro da treliça", new RetXZ(q.XE, q.XD, Z0, q.ZT), "Marco_Face", yt0, yt1, Est(SubcategoriaVetra.Acessorio, "Material_Trelica", "Trelica"));
            tre.Barras("Treliça vertical", ri, yt0, yt1, "Trelica_Divisoes", 16, "Trelica_Ripa", "Material_Trelica", "Trelica");
            tre.Laminas("Treliça horizontal", ri, yt0, yt1, "Trelica_Divisoes", 16, "Trelica_Ripa", "Material_Trelica", "Trelica", SubcategoriaVetra.Acessorio);
        }
        yield return tre.Meta("Giro", 2, "treliça", "rótula", "muxarabi", "gelosia", "colonial").Usos(His, Res, Hot)
            .Cobre("Janela com treliça de madeira (rótula / muxarabi)").Construir();
    }

    // =================================================================== claraboias

    public static IEnumerable<Receita> Claraboias_()
    {
        yield return Claraboias.LanternaZenital("CLA-ABO", "Vetra Abóbada Zenital Contínua",
                "Abóbada (berço) zenital contínua sem paredes, em policarbonato alveolar com arcos de alumínio: galpões, mercados, passarelas e átrios.", Claraboias.Lanterna.Abobada)
            .Meta("Fixa", 0, "abóbada", "berço", "barrel vault", "policarbonato", "galpão", "iluminação zenital")
            .Usos(Ind, Com, Edu, Ins)
            .Cobre("3.17 Abóbadas e coberturas industriais").Construir();
    }

    // =================================================================== parede cortina

    public static IEnumerable<Receita> Cortina_()
    {
        yield return Cortina.Painel("COR-PNL-SSG", "Vetra Painel Structural Glazing", "Vidro colado com silicone estrutural sobre perfis internos, sem tampas externas (fachada lisa).", (b, r) =>
        {
            b.Comprimento("Junta_Largura", 15, grupo: GrupoParametro.Construcao, descricao: "Junta de silicone entre vidros.").Material("Material_Junta", "Silicone estrutural");
            var yv0 = b.Y("-Vidro_Espessura / 2");
            var yv1 = b.Y("Vidro_Espessura / 2");
            var ri = b.AnelXZ("Junta de silicone", r, "Junta_Largura", yv0, yv1, Est(SubcategoriaVetra.Moldura, "Material_Junta"));
            b.CaixaXZ("Vidro colado", ri, yv0, yv1, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            b.AnelXZ("Perfil interno", r, "Quadro_Face", b.Y(yv0, "-Quadro_Prof"), yv0, Est(SubcategoriaVetra.Moldura, "Material_Quadro"));
        }, "Painel structural glazing (vidro colado, sem tampas)");
        yield return Cortina.Painel("COR-PNL-PV", "Vetra Painel Pele de Vidro com Tampas", "Pele de vidro: vidro fixado por presilhas com tampas (capas) externas aparentes.", (b, r) =>
        {
            b.Comprimento("Tampa_Largura", 50, grupo: GrupoParametro.Construcao).Comprimento("Tampa_Projecao", 40, grupo: GrupoParametro.Construcao);
            var yv0 = b.Y("-Vidro_Espessura / 2");
            var yv1 = b.Y("Vidro_Espessura / 2");
            b.CaixaXZ("Vidro", r, yv0, yv1, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            b.AnelXZ("Tampa externa", r, "Tampa_Largura", yv1, b.Y(yv1, "Tampa_Projecao"), Est(SubcategoriaVetra.Moldura, "Material_Quadro"));
            b.AnelXZ("Perfil interno", r, "Quadro_Face", b.Y(yv0, "-Quadro_Prof"), yv0, Est(SubcategoriaVetra.Moldura, "Material_Quadro"));
        }, "Painel pele de vidro com tampas (capas) externas");
        yield return Cortina.Painel("COR-PNL-BIPV", "Vetra Painel Fotovoltaico BIPV", "Painel de vidro com células fotovoltaicas integradas (BIPV), malha de células e caixa de junção.", (b, r) =>
        {
            b.Comprimento("Borda_Celulas", 40, grupo: GrupoParametro.Construcao, descricao: "Margem de vidro sem células.")
             .Comprimento("Celula_Espessura", 4, grupo: GrupoParametro.Construcao).Comprimento("Celula_Friso", 6, grupo: GrupoParametro.Construcao)
             .Inteiro("Celulas_X", 4, 0, 5, "Divisões da malha de células na largura.").Inteiro("Celulas_Z", 5, 0, 5, "Divisões da malha de células na altura.")
             .Comprimento("Caixa_Juncao", 120, grupo: GrupoParametro.Construcao, descricao: "Tamanho da caixa de junção.")
             .Material("Material_Celulas", "Célula fotovoltaica (silício)")
             .Numero("Potencia_Wp", 250, "Potência de pico do módulo (Wp).").Numero("Eficiencia", 0, "Eficiência do módulo (0 a 1).")
             .Texto("Norma_BIPV", "IEC 63092-1", "Norma de referência para produtos BIPV.");
            var yv0 = b.Y("-Vidro_Espessura / 2");
            var yv1 = b.Y("Vidro_Espessura / 2");
            b.CaixaXZ("Vidro frontal", r, yv0, yv1, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            var rc = Interno(b, r, "Borda_Celulas");
            var yc0 = b.Y(yv0, "-Celula_Espessura");
            b.CaixaXZ("Camada de células", rc, yc0, yv0, Est(SubcategoriaVetra.Painel, "Material_Celulas"));
            b.Divisoes("Friso entre células", rc, b.Y(yc0, "-Celula_Espessura / 2"), yc0, "Celula_Friso", "Celulas_X", "Celulas_Z", 5, "Material_Quadro", null);
            var xc = b.Meio(Eixo.X, r.X0, r.X1);
            var zc = b.Fracao(Eixo.Z, r.Z0, r.Z1, 1, 4);
            b.Caixa("Caixa de junção", Eixo.Y, (b.X(xc, "-Caixa_Juncao / 2"), b.X(xc, "Caixa_Juncao / 2")), (b.Y(yc0, "-Caixa_Juncao / 4"), yc0),
                (zc, b.Z(zc, "Caixa_Juncao / 2")), Est(SubcategoriaVetra.Acessorio, "Material_Quadro"));
        }, "Painel fotovoltaico integrado (BIPV)");
        yield return Cortina.Painel("COR-PNL-MUX", "Vetra Painel Muxarabi", "Painel de treliça de madeira (muxarabi / cobogó de madeira) com quadro e vidro de fundo opcional.", (b, r) =>
        {
            b.Inteiro("Trelica_Divisoes", 10, 2, 16, "Ripas da treliça em cada direção.").Comprimento("Trelica_Ripa", 25, grupo: GrupoParametro.Construcao)
             .SimNao("Vidro_Fundo", false, "Vidro atrás da treliça.").PadraoTexto("Material_Painel", "Madeira");
            var y0 = b.Y("-Quadro_Prof / 2");
            var y1 = b.Y("Quadro_Prof / 2");
            var ri = b.AnelXZ("Quadro", r, "Quadro_Face", y0, y1, Est(SubcategoriaVetra.Moldura, "Material_Painel"));
            b.Barras("Ripa vertical", ri, y0, y1, "Trelica_Divisoes", 16, "Trelica_Ripa", "Material_Painel", null);
            b.Laminas("Ripa horizontal", ri, y0, y1, "Trelica_Divisoes", 16, "Trelica_Ripa", "Material_Painel", null, SubcategoriaVetra.Painel);
            b.CaixaXZ("Vidro de fundo", ri, b.Y(y0, "-Vidro_Espessura"), y0, Est(SubcategoriaVetra.Vidro, "Material_Vidro", "Vidro_Fundo"));
        }, "Painel muxarabi (treliça de madeira)");
    }

    // =================================================================== vãos

    public static IEnumerable<Receita> Vaos_()
    {
        // ar-condicionado
        {
            var b = Vaos.Base("VAO-ARC", "Vetra Vão para Ar-Condicionado", "Vão de serviço",
                "Vão para ar-condicionado de janela (ACJ) com requadro, aparelho representado, suporte externo e dreno.", ModeloFamilia.Janela, 600, 400);
            b.SimNao("Aparelho", true, "Representa o aparelho no vão.").Comprimento("Aparelho_Projecao", 350, grupo: GrupoParametro.Construcao, descricao: "Quanto o aparelho avança na face externa.")
             .Comprimento("Aparelho_Interno", 50, grupo: GrupoParametro.Construcao).SimNao("Suporte", true, "Suporte (mão-francesa) sob o aparelho.")
             .Comprimento("Suporte_Altura", 60, grupo: GrupoParametro.Construcao).SimNao("Dreno", true, "Tubo de dreno.").Comprimento("Dreno_Diametro", 25, grupo: GrupoParametro.Construcao)
             .Material("Material_Aparelho", "Plástico branco").Material("Material_Suporte", "Aço galvanizado")
             .Padrao("Peitoril", 1600).Padrao("Revestimento", 1).PadraoTexto("Uso", "Ar-condicionado");
            b.Meta("Vão (sem folha)", 0, "ar-condicionado", "ACJ", "climatização", "dreno");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var ya = b.Y("-Parede_Espessura / 2");
            var yb = b.Y("Parede_Espessura / 2");
            b.AnelXZ("Revestimento do vão", new RetXZ(xe, xd, Z0, zt), "Revestimento_Espessura", ya, yb, Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento"));
            var ri = Interno(b, new RetXZ(xe, xd, Z0, zt), "Revestimento_Espessura");
            var yp = b.Y(yb, "Aparelho_Projecao");
            b.CaixaXZ("Aparelho", ri, b.Y(ya, "-Aparelho_Interno"), yp, Est(SubcategoriaVetra.Acessorio, "Material_Aparelho", "Aparelho"));
            b.Caixa("Suporte", Eixo.X, (xe, xd), (yb, yp), (b.Z("-Suporte_Altura"), Z0), Est(SubcategoriaVetra.Acessorio, "Material_Suporte", "Suporte"));
            var xdr = b.X(xd, "-Revestimento_Espessura - Dreno_Diametro");
            b.Caixa("Dreno", Eixo.Y, (xdr, b.X(xdr, "Dreno_Diametro")), (yp, b.Y(yp, "Dreno_Diametro * 2")), (ri.Z0, b.Z(ri.Z0, "Dreno_Diametro")),
                Est(SubcategoriaVetra.Acessorio, "Material_Suporte", "Dreno"));
            b.Verga(xe, xd, zt, ya, yb, Z0);
            b.TipoMedidas().TipoMedidas(("Largura", 700), ("Altura", 450)).TipoMedidas(("Largura", 520), ("Altura", 360));
            yield return b.Usos(Res, Com, Corp, Hot, Edu).Cobre("5.7 Vãos de serviço e de fachada de muro", "Vão para ar-condicionado com suporte e dreno").Construir();
        }
        // portinhola de inspeção
        {
            var b = Vaos.Base("VAO-INS", "Vetra Portinhola de Inspeção", "Vão de serviço",
                "Vão com portinhola de inspeção para shafts, registros e quadros: moldura, tampa com fecho e símbolo de abertura.", ModeloFamilia.Janela, 600, 600);
            b.Comprimento("Moldura_Face", 30, grupo: GrupoParametro.Construcao).Comprimento("Moldura_Espessura", 15, grupo: GrupoParametro.Construcao)
             .Comprimento("Tampa_Espessura", 10, grupo: GrupoParametro.Construcao).SimNao("Fecho", true, "Fecho de lingueta / chave.")
             .Comprimento("Fecho_Tamanho", 40, grupo: GrupoParametro.Construcao)
             .Material("Material_Moldura", "Aço pintado").Material("Material_Tampa", "Aço pintado").Material("Material_Ferragem", "Aço inox")
             .Padrao("Peitoril", 300).Padrao("Contraverga", 0).PadraoTexto("Uso", "Inspeção");
            b.Meta("Giro", 1, "inspeção", "shaft", "registro", "alçapão de parede", "portinhola");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var ya = b.Y("-Parede_Espessura / 2");
            var yb = b.Y("Parede_Espessura / 2");
            var r = new RetXZ(xe, xd, Z0, zt);
            var ym = b.Y(ya, "-Moldura_Espessura");
            var ri = b.AnelXZ("Moldura", r, "Moldura_Face", ym, ya, Est(SubcategoriaVetra.Moldura, "Material_Moldura"));
            b.CaixaXZ("Tampa", ri, b.Y(ya, "-Tampa_Espessura"), ya, Est(SubcategoriaVetra.Folha, "Material_Tampa"));
            var zf = b.Meio(Eixo.Z, ri.Z0, ri.Z1);
            b.Caixa("Fecho", Eixo.Y, (b.X(ri.X1, "-2 * Fecho_Tamanho"), b.X(ri.X1, "-Fecho_Tamanho")), (b.Y(ym, "-Fecho_Tamanho / 2"), ym), (zf, b.Z(zf, "Fecho_Tamanho")),
                Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Fecho", fino: true));
            b.SimboloAbertura("Abertura da portinhola", ri, TipoFolha.Giro, Dobradica.Esquerda, null);
            b.Verga(xe, xd, zt, ya, yb, null);
            b.TipoMedidas().TipoMedidas(("Largura", 400), ("Altura", 400)).TipoMedidas(("Largura", 800), ("Altura", 1200));
            yield return b.Usos(Res, Com, Corp, Ind, Sau, Hot, Ins).Cobre("Portinhola de inspeção (shaft e registros)").Construir();
        }
        // caixa de correspondência
        {
            var b = Vaos.Base("VAO-CXC", "Vetra Caixa de Correspondência Embutida", "Vão de muro",
                "Caixa de correspondência embutida no muro: frente com fenda na face da rua e porta de retirada na face interna.", ModeloFamilia.Janela, 300, 400);
            b.Comprimento("Aba", 30, grupo: GrupoParametro.Construcao).Comprimento("Chapa_Espessura", 3, grupo: GrupoParametro.Construcao)
             .Comprimento("Fenda_Altura", 30, grupo: GrupoParametro.Construcao).Comprimento("Fenda_Topo", 60, grupo: GrupoParametro.Construcao, descricao: "Distância da fenda ao topo.")
             .Comprimento("Fenda_Margem", 40, grupo: GrupoParametro.Construcao)
             .Material("Material_Caixa", "Aço inox escovado").Padrao("Peitoril", 1100).Padrao("Revestimento", 1).Padrao("Contraverga", 0)
             .PadraoTexto("Material_Revestimento", "Aço galvanizado").PadraoTexto("Uso", "Correspondência");
            b.Meta("Vão (sem folha)", 0, "caixa de correio", "correspondência", "muro", "carta");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var ya = b.Y("-Parede_Espessura / 2");
            var yb = b.Y("Parede_Espessura / 2");
            b.AnelXZ("Corpo da caixa", new RetXZ(xe, xd, Z0, zt), "Revestimento_Espessura", ya, yb, Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento"));
            var zf1 = b.Z(zt, "-Fenda_Topo");
            var frente = Contorno.Retangulo(b.X(xe, "-Aba"), b.X(xd, "Aba"), b.Z("-Aba"), b.Z(zt, "Aba"));
            var fenda = Contorno.Retangulo(b.X(xe, "Fenda_Margem"), b.X(xd, "-Fenda_Margem"), b.Z(zf1, "-Fenda_Altura"), zf1);
            b.Extrusao("Frente com fenda", Eixo.Y, yb, b.Y(yb, "Chapa_Espessura"), frente, Est(SubcategoriaVetra.Painel, "Material_Caixa"), fenda);
            b.CaixaXZ("Porta de retirada", new RetXZ(b.X(xe, "-Aba"), b.X(xd, "Aba"), b.Z("-Aba"), b.Z(zt, "Aba")), b.Y(ya, "-Chapa_Espessura"), ya,
                Est(SubcategoriaVetra.Folha, "Material_Caixa"));
            b.SimboloAbertura("Abertura da porta de retirada", new RetXZ(xe, xd, Z0, zt), TipoFolha.Giro, Dobradica.Esquerda, null);
            b.Verga(xe, xd, zt, ya, yb, null);
            b.TipoMedidas().TipoMedidas(("Largura", 250), ("Altura", 300)).TipoMedidas(("Largura", 400), ("Altura", 500));
            yield return b.Usos(Res, Com).Cobre("Caixa de correspondência embutida no muro").Construir();
        }
        // nicho de medidores
        {
            var b = Vaos.Base("VAO-MED", "Vetra Nicho de Medidores", "Vão de muro",
                "Nicho de medidores (padrão de entrada de energia, água ou gás) na face externa do muro, com portinhola e visor de leitura.",
                ModeloFamilia.BaseadaEmParede, 600, 800);
            b.Comprimento("Altura_Base", 1200, coluna: true, descricao: "Altura da base do nicho em relação ao nível.")
             .Comprimento("Profundidade", 250, coluna: true, descricao: "Profundidade do nicho a partir da face externa.")
             .Comprimento("Moldura_Face", 30, grupo: GrupoParametro.Construcao).Comprimento("Tampa_Espessura", 15, grupo: GrupoParametro.Construcao)
             .SimNao("Visor", true, "Visor de leitura na portinhola.").Comprimento("Visor_Largura", 200, grupo: GrupoParametro.Construcao)
             .Comprimento("Visor_Altura", 150, grupo: GrupoParametro.Construcao).Comprimento("Visor_Base", 300, grupo: GrupoParametro.Construcao, descricao: "Altura do visor a partir da base do nicho.")
             .Material("Material_Tampa", "Aço galvanizado").Material("Material_Vidro", "Policarbonato")
             .Padrao("Revestimento", 1).Padrao("Verga", 0).Padrao("Contraverga", 0).PadraoTexto("Material_Revestimento", "Reboco").PadraoTexto("Uso", "Medidores");
            b.Meta("Giro", 1, "medidor", "relógio de luz", "padrão de entrada", "hidrômetro", "gás", "muro");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zb = b.Z("Altura_Base");
            var zt = b.Z(zb, "Altura");
            var yf = b.Y("Parede_Espessura / 2");
            var yp = b.Y(yf, "-Profundidade");
            var r = new RetXZ(xe, xd, zb, zt);
            b.CaixaXZ("Recorte do nicho", r, yp, yf, EstiloForma.Corte);
            b.CaixaXZ("Fundo do nicho", r, yp, b.Y(yp, "Revestimento_Espessura"), Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento"));
            var ri = b.AnelXZ("Moldura da portinhola", r, "Moldura_Face", yf, b.Y(yf, "Tampa_Espessura"), Est(SubcategoriaVetra.Moldura, "Material_Tampa"));
            var xc0 = b.X("-Visor_Largura / 2");
            var zv0 = b.Z(zb, "Visor_Base");
            var rv = new RetXZ(xc0, b.X("Visor_Largura / 2"), zv0, b.Z(zv0, "Visor_Altura"));
            var yt1 = b.Y(yf, "Tampa_Espessura");
            b.Extrusao("Portinhola com visor", Eixo.Y, yf, yt1, Contorno.Retangulo(ri.X0, ri.X1, ri.Z0, ri.Z1), Est(SubcategoriaVetra.Folha, "Material_Tampa", "Visor"),
                Contorno.Retangulo(rv.X0, rv.X1, rv.Z0, rv.Z1));
            b.CaixaXZ("Portinhola cega", ri, yf, yt1, Est(SubcategoriaVetra.Folha, "Material_Tampa", "not(Visor)"));
            b.CaixaXZ("Visor de leitura", rv, b.Y(yf, "Tampa_Espessura / 3"), b.Y(yf, "2 * Tampa_Espessura / 3"), Est(SubcategoriaVetra.Vidro, "Material_Vidro", "Visor"));
            b.SimboloAbertura("Abertura da portinhola", ri, TipoFolha.Giro, Dobradica.Esquerda, null);
            b.TipoMedidas().TipoMedidas(("Largura", 400), ("Altura", 600)).TipoMedidas(("Largura", 1200), ("Altura", 900));
            yield return b.Usos(Res, Com, Ind).Cobre("Nicho de medidores (padrão de entrada) com portinhola e visor").Construir();
        }
        // portinhola pet
        {
            var b = Vaos.Base("VAO-PET", "Vetra Portinhola Pet", "Vão de serviço",
                "Passagem para animais com moldura nas duas faces e aba vaivém (pet door).", ModeloFamilia.Janela, 250, 350);
            b.Comprimento("Moldura_Face", 40, grupo: GrupoParametro.Construcao).Comprimento("Moldura_Espessura", 10, grupo: GrupoParametro.Construcao)
             .Comprimento("Aba_Espessura", 4, grupo: GrupoParametro.Construcao).Material("Material_Moldura", "PVC branco").Material("Material_Aba", "Policarbonato fumê")
             .Padrao("Peitoril", 50).Padrao("Verga", 0).Padrao("Contraverga", 0).PadraoTexto("Uso", "Pet");
            b.Meta("Vaivém", 1, "pet door", "cachorro", "gato", "animal", "portinhola");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var ya = b.Y("-Parede_Espessura / 2");
            var yb = b.Y("Parede_Espessura / 2");
            var r = new RetXZ(xe, xd, Z0, zt);
            var est = Est(SubcategoriaVetra.Moldura, "Material_Moldura");
            var ri = b.AnelXZ("Moldura interna", r, "Moldura_Face", b.Y(ya, "-Moldura_Espessura"), ya, est);
            b.AnelXZ("Moldura externa", r, "Moldura_Face", yb, b.Y(yb, "Moldura_Espessura"), est);
            b.CaixaXZ("Aba vaivém", ri, b.Y("-Aba_Espessura / 2"), b.Y("Aba_Espessura / 2"), Est(SubcategoriaVetra.Folha, "Material_Aba"));
            b.SimboloAbertura("Abertura da aba", ri, TipoFolha.MaximAr, Dobradica.Esquerda, null);
            b.TipoMedidas().TipoMedidas(("Largura", 180), ("Altura", 250)).TipoMedidas(("Largura", 350), ("Altura", 500));
            yield return b.Usos(Res).Cobre("Portinhola pet (aba vaivém)").Construir();
        }
        // cobogó
        {
            var b = Vaos.Base("VAO-COB", "Vetra Vão com Cobogó", "Vão de parede",
                "Vão preenchido com cobogós (elemento vazado): ventilação e luz com privacidade; colunas e linhas paramétricas.", ModeloFamilia.Janela, 1200, 1200);
            b.Inteiro("Cobogo_Colunas", 6, 2, 12, "Colunas de cobogós.").Inteiro("Cobogo_Linhas", 6, 2, 12, "Linhas de cobogós.")
             .Comprimento("Cobogo_Nervura", 30, grupo: GrupoParametro.Construcao, descricao: "Espessura das nervuras entre os furos.")
             .Comprimento("Cobogo_Profundidade", 100, grupo: GrupoParametro.Construcao).Material("Material_Cobogo", "Cerâmica esmaltada")
             .Padrao("Peitoril", 300).PadraoTexto("Uso", "Ventilação");
            b.Meta("Vão (sem folha)", 0, "cobogó", "elemento vazado", "combogó", "ventilação", "brise de alvenaria");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var yc0 = b.Y("-Cobogo_Profundidade / 2");
            var yc1 = b.Y("Cobogo_Profundidade / 2");
            var est = Est(SubcategoriaVetra.Painel, "Material_Cobogo");
            var ri = b.AnelXZ("Moldura do cobogó", new RetXZ(xe, xd, Z0, zt), "Cobogo_Nervura", yc0, yc1, est);
            b.Barras("Nervura vertical", ri, yc0, yc1, "Cobogo_Colunas - 1", 11, "Cobogo_Nervura", "Material_Cobogo", null);
            b.Laminas("Nervura horizontal", ri, yc0, yc1, "Cobogo_Linhas - 1", 11, "Cobogo_Nervura", "Material_Cobogo", null, SubcategoriaVetra.Painel);
            b.Verga(xe, xd, zt, b.Y("-Parede_Espessura / 2"), b.Y("Parede_Espessura / 2"), Z0);
            b.TipoMedidas().TipoMedidas(("Largura", 2000), ("Altura", 1000), ("Cobogo_Colunas", 10), ("Cobogo_Linhas", 5))
             .TipoMedidas(("Largura", 600), ("Altura", 2400), ("Cobogo_Colunas", 3), ("Cobogo_Linhas", 12));
            yield return b.Usos(Res, Com, Ind, Edu, Ins, His).Cobre("Vão com cobogó (elemento vazado)").Construir();
        }
    }

}
