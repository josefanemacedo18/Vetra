using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Guarda-corpos e corrimãos (famílias baseadas em face: assentam no piso, laje ou degrau).
/// X ao longo do guarda-corpo (centrado), Y através dele (+Y = lado externo/vazio), Z para cima a partir da face.
/// O comprimento é de instância: estique a família no projeto e montantes, painéis e barras se redistribuem.
/// </summary>
public static class GuardaCorpos
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;
    private const string Y0 = Receita.OrigemY;

    private const string Res = UsosImovel.Residencial, Com = UsosImovel.Comercial, Corp = UsosImovel.Corporativo, Ind = UsosImovel.Industrial,
        Edu = UsosImovel.Educacional, Hot = UsosImovel.Hotelaria, Ins = UsosImovel.Institucional, His = UsosImovel.Historico, Sau = UsosImovel.Saude;

    internal static ReceitaBuilder Base(string id, string nome, string grupo, string descricao, double altura = 1100, bool inclinado = false)
    {
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.GuardaCorpo, ModeloFamilia.BaseadaEmFace, grupo, descricao);
        b.Comprimento("Comprimento", 3000, instancia: true, min: 300, max: 7000, descricao: "Comprimento do guarda-corpo (estique no projeto).")
         .Comprimento("Altura", altura, coluna: true, min: 300, max: 2000, descricao: "Altura do topo (corrimão) a partir do piso acabado.")
         .Comprimento("Altura_Minima_Norma", 1100, grupo: GrupoParametro.Dados,
             descricao: "Altura mínima exigida (ABNT NBR 14718: 1,10 m; confira a edição vigente e o código de obras local).")
         .SimNao("Atende_Altura_Minima", false, "Altura maior ou igual à mínima.", "not(Altura < Altura_Minima_Norma)", GrupoParametro.Dados)
         .Comprimento("Corrimao_Largura", 50, grupo: GrupoParametro.Construcao).Comprimento("Corrimao_Secao", 40, grupo: GrupoParametro.Construcao)
         .Comprimento("Poste_Secao", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Vao_Postes", 1500, grupo: GrupoParametro.Construcao, descricao: "Distância máxima entre montantes.")
         .Inteiro("Postes_Intermediarios", 1, 0, 6, "Montantes intermediários (calculado pelo comprimento).", formula: "roundup(Comprimento / Vao_Postes) - 1")
         .Material("Material_Estrutura", "Aço inox escovado").Material("Material_Corrimao", "Aço inox escovado")
         .Material("Material_Vidro", "Vidro laminado temperado").Material("Material_Preenchimento", "Aço inox")
         .Comprimento("Espacamento_Maximo", 110, grupo: GrupoParametro.Dados, descricao: "Vão livre máximo entre elementos (referência usual: 11 cm; confira a norma vigente).")
         .Texto("Norma", "ABNT NBR 14718", "Norma de referência.").Texto("Uso", "Guarda-corpo").Texto("Fabricante", "").Texto("Modelo", "")
         .DadosBim("", "");
        if (inclinado)
            b.Comprimento("Desnivel", 1500, instancia: true, min: 10, descricao: "Diferença de altura entre o início e o fim (escada ou rampa).");
        b.Usos(Res, Com, Corp, Hot, Edu, Ins);
        return b;
    }

    internal sealed class Q
    {
        public required string XE, XD, ZT;
    }

    internal static Q Planos(ReceitaBuilder b) => new() { XE = b.X("-Comprimento / 2"), XD = b.X("Comprimento / 2"), ZT = b.Z("Altura") };

    /// <summary>Altura (expressão) somada ao desnível proporcional à posição x (para escadas).</summary>
    private static string Rampa(ReceitaBuilder b, string plano, bool inclinado)
    {
        if (!inclinado) return "0";
        var num = Canonica($"({b.Abs(plano)}) + Comprimento / 2");
        return num == "0" ? "0" : Canonica($"Desnivel * ({num}) / Comprimento");
    }

    /// <summary>Fração k/(Postes_Intermediarios + 1) do comprimento somada a um deslocamento (evita o termo nulo para k = 0).</summary>
    private static string Vao(int k, string desl) =>
        k == 0 ? Canonica(desl) : Canonica($"Comprimento * {k} / (Postes_Intermediarios + 1) + ({desl})");

    internal static void Corrimao(ReceitaBuilder b, Q q, string? vis = "Corrimao", bool inclinado = false)
    {
        b.SimNao("Corrimao", true, "Corrimão no topo.");
        var y0 = b.Y("-Corrimao_Largura / 2");
        var y1 = b.Y("Corrimao_Largura / 2");
        var est = Est(SubcategoriaVetra.Estrutura, "Material_Corrimao", vis);
        if (!inclinado)
        {
            b.Caixa("Corrimão", Eixo.X, (q.XE, q.XD), (y0, y1), (b.Z(q.ZT, "-Corrimao_Secao"), q.ZT), est);
            return;
        }
        var zb = b.Z(q.ZT, "-Corrimao_Secao");
        var zbd = b.Z(zb, "Desnivel");
        var ztd = b.Z(q.ZT, "Desnivel");
        b.Extrusao("Corrimão", Eixo.Y, y0, y1, Contorno.Poligono((q.XE, zb), (q.XD, zbd), (q.XD, ztd), (q.XE, q.ZT)), est);
    }

    /// <summary>Montantes nas pontas e intermediários (distribuídos pelo comprimento).</summary>
    internal static void Postes(ReceitaBuilder b, Q q, string zTopo, string? vis = null, bool inclinado = false, string? yLargura = null)
    {
        var w = yLargura ?? "Poste_Secao";
        var y0 = b.Y($"-{w} / 2");
        var y1 = b.Y($"{w} / 2");
        var est = Est(SubcategoriaVetra.Estrutura, "Material_Estrutura", vis);
        void Poste(string nome, string x0, string x1, string? v)
        {
            var z0 = inclinado ? b.Z(Rampa(b, x0, true)) : Z0;
            var z1 = inclinado ? b.Z(zTopo, Rampa(b, x0, true)) : zTopo;
            b.Caixa(nome, Eixo.Z, (x0, x1), (y0, y1), (z0, z1), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura", E(vis, v)));
        }
        Poste("Montante inicial", q.XE, b.X(q.XE, "Poste_Secao"), null);
        Poste("Montante final", b.X(q.XD, "-Poste_Secao"), q.XD, null);
        for (var i = 1; i <= 6; i++)
        {
            var x = b.X(q.XE, Canonica($"Comprimento * {i} / (Postes_Intermediarios + 1) - Poste_Secao / 2"));
            Poste($"Montante {i}", x, b.X(x, "Poste_Secao"), $"Postes_Intermediarios > {i - 1}");
        }
        _ = est;
    }

    /// <summary>Elementos verticais (barras, ripas, balaústres) distribuídos com quantidade calculada pelo passo.</summary>
    internal static void Verticais(ReceitaBuilder b, string nome, string x0, string x1, string z0, string z1, string y0, string y1, string qtd, int max,
        string largura, string material, bool inclinado = false, string? vis = null)
    {
        var d = b.Dist(x0, x1);
        for (var i = 1; i <= max; i++)
        {
            var x = b.X(x0, Sub(Canonica($"({d}) * {i} / ({qtd} + 1)"), Div(largura, "2")));
            var za = inclinado ? b.Z(z0, Rampa(b, x, true)) : z0;
            var zb = inclinado ? b.Z(z1, Rampa(b, x, true)) : z1;
            b.Caixa($"{nome} {i}", Eixo.Y, (x, b.X(x, largura)), (y0, y1), (za, zb), Est(SubcategoriaVetra.Acessorio, material, E(vis, $"{qtd} > {i - 1}")));
        }
    }

    /// <summary>Elementos horizontais (tubos, cabos, ripas) com quantidade calculada pelo passo vertical.</summary>
    internal static void Horizontais(ReceitaBuilder b, string nome, string x0, string x1, string z0, string z1, string y0, string y1, string qtd, int max,
        string espessura, string material)
    {
        var d = b.Dist(z0, z1);
        for (var i = 1; i <= max; i++)
        {
            var z = b.Z(z0, Sub(Canonica($"({d}) * {i} / ({qtd} + 1)"), Div(espessura, "2")));
            b.Caixa($"{nome} {i}", Eixo.X, (x0, x1), (y0, y1), (z, b.Z(z, espessura)), Est(SubcategoriaVetra.Acessorio, material, $"{qtd} > {i - 1}"));
        }
    }

    /// <summary>Painéis de vidro iguais, separados por juntas (quantidade pelo comprimento máximo do painel).</summary>
    internal static void PaineisVidro(ReceitaBuilder b, Q q, string z0, string z1, string y0, string y1, bool inclinado = false)
    {
        b.Comprimento("Painel_Maximo", 1200, grupo: GrupoParametro.Construcao, descricao: "Comprimento máximo de cada painel de vidro.")
         .Comprimento("Junta_Vidro", 10, grupo: GrupoParametro.Construcao)
         .Inteiro("Paineis_Vidro", 3, 1, 8, "Painéis de vidro (calculado pelo comprimento).", formula: "roundup(Comprimento / Painel_Maximo)");
        for (var i = 1; i <= 8; i++)
        {
            var xa = i == 1 ? q.XE : b.X(q.XE, Canonica($"Comprimento * {i - 1} / Paineis_Vidro + Junta_Vidro / 2"));
            var xb = b.X(q.XE, Canonica($"Comprimento * {i} / Paineis_Vidro - Junta_Vidro / 2"));
            var est = Est(SubcategoriaVetra.Vidro, "Material_Vidro", $"Paineis_Vidro > {i - 1}");
            if (!inclinado)
            {
                b.Caixa($"Vidro {i}", Eixo.Y, (xa, xb), (y0, y1), (z0, z1), est);
                continue;
            }
            var ra = Rampa(b, xa, true);
            var rb = Rampa(b, xb, true);
            b.Extrusao($"Vidro {i}", Eixo.Y, y0, y1, Contorno.Poligono((xa, b.Z(z0, ra)), (xb, b.Z(z0, rb)), (xb, b.Z(z1, rb)), (xa, b.Z(z1, ra))), est);
        }
    }

    // =================================================================== modelos

    internal static ReceitaBuilder VidroPerfilU(bool inclinado)
    {
        var b = Base(inclinado ? "GC-VID-INC" : "GC-VID-U", inclinado ? "Vetra Guarda-Corpo de Vidro para Escada" : "Vetra Guarda-Corpo de Vidro com Perfil U",
            "Guarda-corpo de vidro",
            inclinado ? "Vidro laminado em perfil U inclinado para escadas e rampas, com corrimão acompanhando o desnível."
                : "Vidro laminado engastado em perfil U de alumínio na base, com corrimão de topo (sem montantes).", inclinado: inclinado);
        b.Comprimento("Perfil_U_Altura", 120, grupo: GrupoParametro.Construcao).Comprimento("Perfil_U_Largura", 70, grupo: GrupoParametro.Construcao)
         .Comprimento("Vidro_Espessura", 20, grupo: GrupoParametro.Construcao, descricao: "Vidro laminado (ex.: 10 + 10 mm).")
         .Comprimento("Vidro_Embutido", 80, grupo: GrupoParametro.Construcao, descricao: "Profundidade do vidro dentro do perfil.");
        b.Meta("Fixa", 0, "vidro", "perfil U", "sem montantes", "varanda", inclinado ? "escada" : "sacada");
        var q = Planos(b);
        var yu0 = b.Y("-Perfil_U_Largura / 2");
        var yu1 = b.Y("Perfil_U_Largura / 2");
        var zu = b.Z("Perfil_U_Altura");
        var est = Est(SubcategoriaVetra.Estrutura, "Material_Estrutura");
        if (inclinado)
            b.Extrusao("Perfil U", Eixo.Y, yu0, yu1, Contorno.Poligono((q.XE, Z0), (q.XD, b.Z("Desnivel")), (q.XD, b.Z(zu, "Desnivel")), (q.XE, zu)), est);
        else
            b.Caixa("Perfil U", Eixo.X, (q.XE, q.XD), (yu0, yu1), (Z0, zu), est);
        var zv0 = b.Z(zu, "-Vidro_Embutido");
        PaineisVidro(b, q, zv0, b.Z(q.ZT, "-Corrimao_Secao"), b.Y("-Vidro_Espessura / 2"), b.Y("Vidro_Espessura / 2"), inclinado);
        Corrimao(b, q, inclinado: inclinado);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder VidroSpigot()
    {
        var b = Base("GC-VID-SPI", "Vetra Guarda-Corpo de Vidro com Spigots", "Guarda-corpo de vidro",
            "Painéis de vidro presos por spigots (colunas curtas de inox) no piso, sem corrimão (corrimão opcional).");
        b.Comprimento("Vidro_Espessura", 20, grupo: GrupoParametro.Construcao).Comprimento("Spigot_Altura", 200, grupo: GrupoParametro.Construcao)
         .Comprimento("Spigot_Secao", 60, grupo: GrupoParametro.Construcao).Comprimento("Vidro_Elevacao", 60, grupo: GrupoParametro.Construcao,
             descricao: "Folga entre o piso e o vidro.");
        b.Meta("Fixa", 0, "vidro", "spigot", "piscina", "frameless");
        var q = Planos(b);
        var yv0 = b.Y("-Vidro_Espessura / 2");
        var yv1 = b.Y("Vidro_Espessura / 2");
        PaineisVidro(b, q, b.Z("Vidro_Elevacao"), q.ZT, yv0, yv1);
        // dois spigots por painel (a 1/4 e 3/4 de cada painel)
        for (var i = 1; i <= 8; i++)
            foreach (var f in new[] { 1, 3 })
            {
                var x = b.X(q.XE, Canonica($"Comprimento * ({4 * (i - 1) + f}) / (4 * Paineis_Vidro) - Spigot_Secao / 2"));
                b.Caixa($"Spigot {i}.{f}", Eixo.Z, (x, b.X(x, "Spigot_Secao")), (b.Y("-Spigot_Secao / 2"), b.Y("Spigot_Secao / 2")), (Z0, b.Z("Spigot_Altura")),
                    Est(SubcategoriaVetra.Ferragem, "Material_Estrutura", $"Paineis_Vidro > {i - 1}"));
            }
        Corrimao(b, q);
        b.Padrao("Corrimao", 0);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder VidroLateral()
    {
        var b = Base("GC-VID-LAT", "Vetra Guarda-Corpo de Vidro com Fixação Lateral", "Guarda-corpo de vidro",
            "Vidro fixado na borda da laje por botões (pinos) de inox, sem nada sobre o piso: a vista fica livre.");
        b.Comprimento("Vidro_Espessura", 20, grupo: GrupoParametro.Construcao).Comprimento("Fixacao_Abaixo", 250, grupo: GrupoParametro.Construcao,
             descricao: "Quanto o vidro desce abaixo do piso para os botões.")
         .Comprimento("Afastamento_Borda", 40, grupo: GrupoParametro.Construcao, descricao: "Distância entre a face da laje e o vidro.")
         .Comprimento("Botao_Diametro", 50, grupo: GrupoParametro.Construcao);
        b.Meta("Fixa", 0, "vidro", "fixação lateral", "botões", "spider", "sacada");
        var q = Planos(b);
        var yv0 = b.Y("Afastamento_Borda");
        var yv1 = b.Y(yv0, "Vidro_Espessura");
        PaineisVidro(b, q, b.Z("-Fixacao_Abaixo"), q.ZT, yv0, yv1);
        for (var i = 1; i <= 8; i++)
            foreach (var f in new[] { 1, 3 })
            {
                var x = b.X(q.XE, Canonica($"Comprimento * ({4 * (i - 1) + f}) / (4 * Paineis_Vidro) - Botao_Diametro / 2"));
                foreach (var (n, z) in new[] { ("inferior", "-Fixacao_Abaixo * 3 / 4"), ("superior", "-Fixacao_Abaixo / 4") })
                {
                    var zc = b.Z(z);
                    b.Caixa($"Botão {i}.{f} {n}", Eixo.Y, (x, b.X(x, "Botao_Diametro")), (Y0, b.Y(yv1, "Botao_Diametro / 2")),
                        (b.Z(zc, "-Botao_Diametro / 2"), b.Z(zc, "Botao_Diametro / 2")), Est(SubcategoriaVetra.Ferragem, "Material_Estrutura", $"Paineis_Vidro > {i - 1}"));
                }
            }
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder VidroPostes()
    {
        var b = Base("GC-VID-POS", "Vetra Guarda-Corpo de Vidro com Montantes de Inox", "Guarda-corpo de vidro",
            "Montantes tubulares de inox com pinças e painéis de vidro entre eles, corrimão contínuo.");
        b.Comprimento("Vidro_Espessura", 10, grupo: GrupoParametro.Construcao).Comprimento("Vidro_Folga", 20, grupo: GrupoParametro.Construcao,
             descricao: "Folga entre o vidro e o montante.").Comprimento("Vidro_Base", 100, grupo: GrupoParametro.Construcao);
        b.Meta("Fixa", 0, "vidro", "montantes", "inox", "pinças");
        var q = Planos(b);
        Postes(b, q, b.Z(q.ZT, "-Corrimao_Secao"));
        var yv0 = b.Y("-Vidro_Espessura / 2");
        var yv1 = b.Y("Vidro_Espessura / 2");
        var zv0 = b.Z("Vidro_Base");
        var zv1 = b.Z(q.ZT, "-Corrimao_Secao - Vidro_Base");
        // vidro em cada vão entre montantes (até 7 vãos)
        for (var i = 1; i <= 7; i++)
        {
            var xa = b.X(q.XE, Vao(i - 1, "Poste_Secao / 2 + Vidro_Folga"));
            var xb = b.X(q.XE, Vao(i, "-Poste_Secao / 2 - Vidro_Folga"));
            b.Caixa($"Vidro {i}", Eixo.Y, (xa, xb), (yv0, yv1), (zv0, zv1), Est(SubcategoriaVetra.Vidro, "Material_Vidro", $"Postes_Intermediarios + 1 > {i - 1}"));
        }
        Corrimao(b, q);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder VidroCurvo()
    {
        var b = Base("GC-VID-CUR", "Vetra Guarda-Corpo de Vidro Curvo", "Guarda-corpo de vidro",
            "Vidro curvo em perfil U para sacadas e mezaninos curvos; o comprimento é a corda e a flecha define a curvatura.");
        b.Comprimento("Flecha", 600, instancia: true, descricao: "Profundidade da curva (flecha do arco).")
         .Comprimento("Raio", 0, "(Comprimento ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Interno)
         .Comprimento("Vidro_Espessura", 20, grupo: GrupoParametro.Construcao).Comprimento("Perfil_U_Largura", 70, grupo: GrupoParametro.Construcao)
         .Comprimento("Perfil_U_Altura", 120, grupo: GrupoParametro.Construcao);
        b.Meta("Fixa", 0, "vidro curvo", "curva", "sacada curva", "mezanino");
        var q = Planos(b);
        Contorno Faixa(string meia)
        {
            // faixa entre dois arcos concêntricos ao eixo do guarda-corpo (corda no eixo X, bojo em +Y);
            // as pontas ficam sobre as linhas radiais que passam pelas extremidades da corda
            string Xp(string sinal, string m) => b.X(Canonica($"{sinal}Comprimento / 2 * (Raio + ({m})) / Raio"));
            string Yp(string m) => b.Y(Canonica($"({m}) * (Raio - Flecha) / Raio"));
            var neg = Canonica($"-({meia})");
            var c = Contorno.Em(Xp("-", meia), Yp(meia));
            b.ArcoComBojo(c, new Vertice(Xp("-", meia), Yp(meia)), new Vertice(Xp("", meia), Yp(meia)), Canonica($"Raio + ({meia})"),
                new Vertice(X0, b.Y(Canonica($"Flecha + ({meia})"))));
            c.Linha(Xp("", neg), Yp(neg));
            b.ArcoComBojo(c, new Vertice(Xp("", neg), Yp(neg)), new Vertice(Xp("-", neg), Yp(neg)), Canonica($"Raio - ({meia})"),
                new Vertice(X0, b.Y(Canonica($"Flecha - ({meia})"))));
            return c.Fechar();
        }
        b.Extrusao("Perfil U curvo", Eixo.Z, Z0, b.Z("Perfil_U_Altura"), Faixa("Perfil_U_Largura / 2"), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
        b.Extrusao("Vidro curvo", Eixo.Z, b.Z("Perfil_U_Altura / 3"), b.Z(q.ZT, "-Corrimao_Secao"), Faixa("Vidro_Espessura / 2"), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        b.SimNao("Corrimao", true, "Corrimão no topo.");
        b.Extrusao("Corrimão curvo", Eixo.Z, b.Z(q.ZT, "-Corrimao_Secao"), q.ZT, Faixa("Corrimao_Largura / 2"), Est(SubcategoriaVetra.Estrutura, "Material_Corrimao", "Corrimao"));
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder Barras(bool inclinado)
    {
        var b = Base(inclinado ? "GC-BAR-INC" : "GC-BAR-V", inclinado ? "Vetra Guarda-Corpo de Barras para Escada" : "Vetra Guarda-Corpo de Barras Verticais",
            "Guarda-corpo de barras",
            inclinado ? "Barras verticais acompanhando a escada, com travessa inferior e corrimão inclinados."
                : "Barras verticais (tubos ou quadrados) entre montantes, travessa inferior e corrimão; vão livre conferido.", inclinado: inclinado);
        b.Comprimento("Barra_Secao", 20, grupo: GrupoParametro.Construcao).Comprimento("Barra_Passo", 120, grupo: GrupoParametro.Construcao,
             descricao: "Distância entre eixos das barras.")
         .Inteiro("Barras", 24, 1, 60, "Barras (calculado pelo passo).", formula: "roundup(Comprimento / Barra_Passo) - 1")
         .Comprimento("Travessa_Altura", 100, grupo: GrupoParametro.Construcao, descricao: "Altura da travessa inferior.")
         .Comprimento("Espacamento_Livre", 0, "Barra_Passo - Barra_Secao", GrupoParametro.Dados, descricao: "Vão livre entre barras.")
         .SimNao("Atende_Espacamento", false, "Vão livre menor ou igual ao máximo.", "not(Espacamento_Livre > Espacamento_Maximo)", GrupoParametro.Dados);
        b.Meta("Fixa", 0, "barras", "gradil", "tubular", inclinado ? "escada" : "sacada");
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        Postes(b, q, zr, inclinado: inclinado);
        var y0 = b.Y("-Barra_Secao / 2");
        var y1 = b.Y("Barra_Secao / 2");
        var zt0 = b.Z("Travessa_Altura");
        var ztr = b.Z(zt0, "Barra_Secao");
        if (inclinado)
            b.Extrusao("Travessa inferior", Eixo.Y, y0, y1, Contorno.Poligono((q.XE, zt0), (q.XD, b.Z(zt0, "Desnivel")), (q.XD, b.Z(ztr, "Desnivel")), (q.XE, ztr)),
                Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
        else
            b.Caixa("Travessa inferior", Eixo.X, (q.XE, q.XD), (y0, y1), (zt0, ztr), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
        Verticais(b, "Barra", q.XE, q.XD, ztr, zr, y0, y1, "Barras", 60, "Barra_Secao", "Material_Preenchimento", inclinado);
        Corrimao(b, q, inclinado: inclinado);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder Horizontal(string id, string nome, string descricao, bool cabos)
    {
        var b = Base(id, nome, cabos ? "Guarda-corpo de cabos" : "Guarda-corpo de barras", descricao);
        if (cabos)
            b.Comprimento("Cabo_Diametro", 6, grupo: GrupoParametro.Construcao).Comprimento("Cabo_Passo", 80, grupo: GrupoParametro.Construcao)
             .Inteiro("Cabos", 12, 1, 20, "Cabos (calculado pelo passo).", formula: "roundup((Altura - Corrimao_Secao) / Cabo_Passo) - 1")
             .PadraoTexto("Material_Preenchimento", "Cabo de aço inox");
        else
            b.Comprimento("Tubo_Secao", 30, grupo: GrupoParametro.Construcao).Comprimento("Tubo_Passo", 130, grupo: GrupoParametro.Construcao)
             .Inteiro("Tubos", 7, 1, 20, "Tubos horizontais (calculado pelo passo).", formula: "roundup((Altura - Corrimao_Secao) / Tubo_Passo) - 1");
        b.Meta("Fixa", 0, cabos ? "cabos de aço" : "tubos horizontais", "contemporâneo", "deck");
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        Postes(b, q, zr);
        var w = cabos ? "Cabo_Diametro" : "Tubo_Secao";
        var x0 = b.X(q.XE, "Poste_Secao");
        var x1 = b.X(q.XD, "-Poste_Secao");
        Horizontais(b, cabos ? "Cabo" : "Tubo", x0, x1, Z0, zr, b.Y($"-{w} / 2"), b.Y($"{w} / 2"), cabos ? "Cabos" : "Tubos", 20, w, "Material_Preenchimento");
        Corrimao(b, q);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder PainelQuadro(string id, string nome, string grupo, string descricao, string material, Action<ReceitaBuilder, RetXZ, string, string>? desenho = null)
    {
        var b = Base(id, nome, grupo, descricao);
        b.Comprimento("Quadro_Secao", 30, grupo: GrupoParametro.Construcao).Comprimento("Painel_Espessura", 4, grupo: GrupoParametro.Construcao)
         .Comprimento("Painel_Base", 100, grupo: GrupoParametro.Construcao).PadraoTexto("Material_Preenchimento", material);
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        Postes(b, q, zr);
        var y0 = b.Y("-Quadro_Secao / 2");
        var y1 = b.Y("Quadro_Secao / 2");
        for (var i = 1; i <= 7; i++)
        {
            var xa = b.X(q.XE, Vao(i - 1, "Poste_Secao / 2"));
            var xb = b.X(q.XE, Vao(i, "-Poste_Secao / 2"));
            var vis = $"Postes_Intermediarios + 1 > {i - 1}";
            var r = new RetXZ(xa, xb, b.Z("Painel_Base"), zr);
            var ri = b.AnelXZ($"Quadro {i}", r, "Quadro_Secao", y0, y1, Est(SubcategoriaVetra.Estrutura, "Material_Estrutura", vis));
            if (desenho == null)
                b.CaixaXZ($"Painel {i}", ri, b.Y("-Painel_Espessura / 2"), b.Y("Painel_Espessura / 2"), Est(SubcategoriaVetra.Painel, "Material_Preenchimento", vis));
            else desenho(b, ri, vis, $"{i}");
        }
        Corrimao(b, q);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder Ripado()
    {
        var b = Base("GC-RIP", "Vetra Guarda-Corpo Ripado de Madeira", "Guarda-corpo de madeira",
            "Ripas verticais de madeira sobre estrutura metálica, com corrimão de madeira (decks, varandas e mezaninos).");
        b.Comprimento("Ripa_Largura", 45, grupo: GrupoParametro.Construcao).Comprimento("Ripa_Espessura", 30, grupo: GrupoParametro.Construcao)
         .Comprimento("Ripa_Passo", 100, grupo: GrupoParametro.Construcao)
         .Inteiro("Ripas", 29, 1, 60, "Ripas (calculado pelo passo).", formula: "roundup(Comprimento / Ripa_Passo) - 1")
         .Comprimento("Espacamento_Livre", 0, "Ripa_Passo - Ripa_Largura", GrupoParametro.Dados, descricao: "Vão livre entre ripas.")
         .SimNao("Atende_Espacamento", false, "Vão livre menor ou igual ao máximo.", "not(Espacamento_Livre > Espacamento_Maximo)", GrupoParametro.Dados)
         .PadraoTexto("Material_Preenchimento", "Madeira cumaru").PadraoTexto("Material_Corrimao", "Madeira cumaru").PadraoTexto("Material_Estrutura", "Aço preto");
        b.Meta("Fixa", 0, "ripado", "madeira", "deck", "varanda");
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        Postes(b, q, zr);
        var y0 = b.Y("Poste_Secao / 2");
        var y1 = b.Y(y0, "Ripa_Espessura");
        Verticais(b, "Ripa", q.XE, q.XD, b.Z("Ripa_Passo / 2"), zr, y0, y1, "Ripas", 60, "Ripa_Largura", "Material_Preenchimento");
        Corrimao(b, q);
        b.Usos(Res, Hot, Com, His);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder Balaustres()
    {
        var b = Base("GC-BAL", "Vetra Guarda-Corpo de Balaústres", "Guarda-corpo clássico",
            "Balaústres torneados (concreto, pedra ou madeira) entre rodapé e corrimão largo: varandas e escadarias clássicas.", 1100);
        b.Comprimento("Balaustre_Raio", 70, grupo: GrupoParametro.Construcao).Comprimento("Balaustre_Passo", 180, grupo: GrupoParametro.Construcao)
         .Inteiro("Balaustres", 16, 1, 40, "Balaústres (calculado pelo passo).", formula: "roundup(Comprimento / Balaustre_Passo) - 1")
         .Comprimento("Rodape_Altura", 150, grupo: GrupoParametro.Construcao).Comprimento("Rodape_Largura", 220, grupo: GrupoParametro.Construcao)
         .Padrao("Corrimao_Largura", 240).Padrao("Corrimao_Secao", 120).Padrao("Poste_Secao", 260)
         .PadraoTexto("Material_Preenchimento", "Concreto branco").PadraoTexto("Material_Estrutura", "Concreto branco").PadraoTexto("Material_Corrimao", "Concreto branco");
        b.Meta("Fixa", 0, "balaústres", "clássico", "colonial", "neoclássico", "torneado");
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        var zb = b.Z("Rodape_Altura");
        Postes(b, q, zr, yLargura: "Poste_Secao");
        b.Caixa("Rodapé", Eixo.X, (q.XE, q.XD), (b.Y("-Rodape_Largura / 2"), b.Y("Rodape_Largura / 2")), (Z0, zb), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
        var d = b.Dist(q.XE, q.XD);
        var h = b.Dist(zb, zr);
        for (var i = 1; i <= 40; i++)
        {
            var xc = b.X(q.XE, Canonica($"({d}) * {i} / (Balaustres + 1)"));
            string R(string f) => b.X(xc, f);
            string Z(string f) => b.Z(zb, Canonica($"({h}) * ({f})"));
            // perfil torneado: base, bojo, gargalo e capitel
            var perfil = Contorno.Poligono(
                (xc, zb), (R("Balaustre_Raio"), zb), (R("Balaustre_Raio"), Z("1 / 10")), (R("Balaustre_Raio / 2"), Z("3 / 20")),
                (R("Balaustre_Raio"), Z("2 / 5")), (R("Balaustre_Raio * 3 / 5"), Z("3 / 5")), (R("Balaustre_Raio * 2 / 5"), Z("4 / 5")),
                (R("Balaustre_Raio * 3 / 4"), Z("9 / 10")), (R("Balaustre_Raio * 3 / 4"), zr), (xc, zr));
            b.Revolucao($"Balaústre {i}", xc, Y0, perfil, Est(SubcategoriaVetra.Acessorio, "Material_Preenchimento", $"Balaustres > {i - 1}"));
        }
        Corrimao(b, q);
        b.Usos(Res, His, Hot, Ins);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder FerroForjado()
    {
        var b = Base("GC-FER", "Vetra Guarda-Corpo de Ferro Forjado", "Guarda-corpo clássico",
            "Gradil de ferro forjado com barras e arabescos (anéis) em cada vão, corrimão de ferro.");
        b.Comprimento("Barra_Secao", 16, grupo: GrupoParametro.Construcao).Comprimento("Barra_Passo", 110, grupo: GrupoParametro.Construcao)
         .Inteiro("Barras", 26, 1, 60, "Barras (calculado pelo passo).", formula: "roundup(Comprimento / Barra_Passo) - 1")
         .Comprimento("Arabesco_Raio", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Travessa_Altura", 100, grupo: GrupoParametro.Construcao)
         .PadraoTexto("Material_Preenchimento", "Ferro forjado preto").PadraoTexto("Material_Estrutura", "Ferro forjado preto").PadraoTexto("Material_Corrimao", "Ferro forjado preto");
        b.Meta("Fixa", 0, "ferro forjado", "arabesco", "clássico", "provençal");
        var q = Planos(b);
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        Postes(b, q, zr);
        var y0 = b.Y("-Barra_Secao / 2");
        var y1 = b.Y("Barra_Secao / 2");
        var zt0 = b.Z("Travessa_Altura");
        var ztr = b.Z(zt0, "Barra_Secao");
        b.Caixa("Travessa inferior", Eixo.X, (q.XE, q.XD), (y0, y1), (zt0, ztr), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
        Verticais(b, "Barra", q.XE, q.XD, ztr, zr, y0, y1, "Barras", 60, "Barra_Secao", "Material_Preenchimento");
        var zc = b.Meio(Eixo.Z, ztr, zr);
        for (var i = 1; i <= 7; i++)
        {
            var xc = b.X(q.XE, Canonica($"Comprimento * {2 * i - 1} / (2 * (Postes_Intermediarios + 1))"));
            Contorno Circ(string r)
            {
                var a = b.X(xc, Neg(r));
                var c = b.X(xc, r);
                var ct = Contorno.Em(a, zc);
                b.ArcoComBojo(ct, new Vertice(a, zc), new Vertice(c, zc), r, new Vertice(xc, b.Z(zc, r)));
                b.ArcoComBojo(ct, new Vertice(c, zc), new Vertice(a, zc), r, new Vertice(xc, b.Z(zc, Neg(r))));
                return ct;
            }
            b.Extrusao($"Arabesco {i}", Eixo.Y, b.Y("-Barra_Secao"), b.Y("Barra_Secao"), Circ("Arabesco_Raio"),
                Est(SubcategoriaVetra.Acessorio, "Material_Preenchimento", $"Postes_Intermediarios + 1 > {i - 1}"), Circ("Arabesco_Raio - Barra_Secao"));
        }
        Corrimao(b, q);
        b.Usos(Res, His, Hot);
        b.TipoMedidas().TipoMedidas(("Altura", 1200));
        return b;
    }

    internal static ReceitaBuilder Mureta()
    {
        var b = Base("GC-MUR", "Vetra Guarda-Corpo de Mureta com Gradil", "Guarda-corpo de alvenaria",
            "Mureta de alvenaria com gradil de barras e corrimão sobre ela (varandas, terraços e muros baixos).");
        b.Comprimento("Mureta_Altura", 400, coluna: true, descricao: "Altura da mureta.").Comprimento("Mureta_Largura", 150, grupo: GrupoParametro.Construcao)
         .Comprimento("Barra_Secao", 20, grupo: GrupoParametro.Construcao).Comprimento("Barra_Passo", 120, grupo: GrupoParametro.Construcao)
         .Inteiro("Barras", 24, 1, 60, "Barras (calculado pelo passo).", formula: "roundup(Comprimento / Barra_Passo) - 1")
         .Material("Material_Mureta", "Alvenaria revestida");
        b.Meta("Fixa", 0, "mureta", "alvenaria", "terraço", "gradil");
        var q = Planos(b);
        var zm = b.Z("Mureta_Altura");
        var zr = b.Z(q.ZT, "-Corrimao_Secao");
        b.Caixa("Mureta", Eixo.X, (q.XE, q.XD), (b.Y("-Mureta_Largura / 2"), b.Y("Mureta_Largura / 2")), (Z0, zm), Est(SubcategoriaVetra.Estrutura, "Material_Mureta"));
        Verticais(b, "Barra", q.XE, q.XD, zm, zr, b.Y("-Barra_Secao / 2"), b.Y("Barra_Secao / 2"), "Barras", 60, "Barra_Secao", "Material_Preenchimento");
        Corrimao(b, q);
        b.TipoMedidas().TipoMedidas(("Altura", 1200), ("Mureta_Altura", 600));
        return b;
    }

    internal static ReceitaBuilder CorrimaoParede()
    {
        var b = Base("GC-COR", "Vetra Corrimão Duplo de Parede", "Corrimão",
            "Corrimão duplo junto à parede (alturas usuais de 0,92 m e 0,70 m), com suportes e prolongamentos nas pontas, para escadas e rampas acessíveis.", 920);
        b.Comprimento("Corrimao_Inferior", 700, coluna: true, descricao: "Altura do corrimão inferior.")
         .Comprimento("Afastamento_Parede", 40, grupo: GrupoParametro.Construcao, descricao: "Folga livre entre o corrimão e a parede (mínimo usual 4 cm).")
         .Comprimento("Prolongamento", 300, grupo: GrupoParametro.Construcao, descricao: "Prolongamento nas pontas (usual 30 cm).")
         .Comprimento("Suporte_Secao", 20, grupo: GrupoParametro.Construcao)
         .Padrao("Altura_Minima_Norma", 920).Padrao("Corrimao_Largura", 40).Padrao("Corrimao_Secao", 40)
         .Texto("Norma_Acessibilidade", "ABNT NBR 9050", "Norma de acessibilidade de referência.");
        b.Meta("Fixa", 0, "corrimão", "NBR 9050", "acessibilidade", "escada", "rampa", "duplo");
        b.Usos(Res, Com, Corp, Sau, Edu, Hot, Ins);
        var q = Planos(b);
        var xa = b.X(q.XE, "-Prolongamento");
        var xb = b.X(q.XD, "Prolongamento");
        var y0 = b.Y("Afastamento_Parede");
        var y1 = b.Y(y0, "Corrimao_Largura");
        var est = Est(SubcategoriaVetra.Estrutura, "Material_Corrimao");
        b.Caixa("Corrimão superior", Eixo.X, (xa, xb), (y0, y1), (b.Z(q.ZT, "-Corrimao_Secao"), q.ZT), est);
        var zi = b.Z("Corrimao_Inferior");
        b.Caixa("Corrimão inferior", Eixo.X, (xa, xb), (y0, y1), (b.Z(zi, "-Corrimao_Secao"), zi), est);
        for (var i = 0; i <= 7; i++)
        {
            var x = i == 0 ? q.XE : b.X(q.XE, Canonica($"Comprimento * {i} / (Postes_Intermediarios + 1) - Suporte_Secao"));
            var vis = i == 0 ? null : $"Postes_Intermediarios + 1 > {i - 1}";
            b.Caixa($"Suporte {i + 1}", Eixo.Z, (x, b.X(x, "Suporte_Secao")), (Y0, y0), (b.Z(zi, "-Corrimao_Secao"), q.ZT),
                Est(SubcategoriaVetra.Ferragem, "Material_Estrutura", vis));
        }
        b.TipoMedidas().TipoMedidas(("Altura", 900), ("Corrimao_Inferior", 700));
        return b;
    }

    public static IEnumerable<Receita> Todas()
    {
        yield return VidroPerfilU(false).Cobre("6. Guarda-corpos e corrimãos", "6.1 Guarda-corpos de vidro", "Vidro com perfil U e corrimão").Construir();
        yield return VidroSpigot().Cobre("Vidro com spigots (sem montantes)").Construir();
        yield return VidroLateral().Cobre("Vidro com fixação lateral (botões na borda da laje)").Construir();
        yield return VidroPostes().Cobre("Vidro entre montantes de inox com pinças").Construir();
        yield return VidroPerfilU(true).Cobre("Vidro para escada (inclinado)").Construir();
        yield return VidroCurvo().Cobre("Vidro curvo").Construir();
        yield return Barras(false).Cobre("6.2 Guarda-corpos de barras, cabos e telas", "Barras verticais").Construir();
        yield return Barras(true).Cobre("Barras verticais para escada (inclinado)").Construir();
        yield return Horizontal("GC-BAR-H", "Vetra Guarda-Corpo de Tubos Horizontais", "Tubos horizontais entre montantes e corrimão (estilo contemporâneo).", false)
            .Usos(Res, Com, Corp, Hot).Cobre("Tubos horizontais").Construir();
        yield return Horizontal("GC-CAB", "Vetra Guarda-Corpo de Cabos de Aço", "Cabos de aço inox tensionados entre montantes, quase transparente.", true)
            .Usos(Res, Hot, Com).Cobre("Cabos de aço inox").Construir();
        yield return PainelQuadro("GC-TEL", "Vetra Guarda-Corpo de Tela", "Guarda-corpo de barras, cabos e telas",
                "Quadros com tela de aço inox (ou tela expandida) entre montantes.", "Tela de aço inox")
            .Meta("Fixa", 0, "tela", "tela expandida", "industrial").Usos(Ind, Com, Edu, Ins, Res).Cobre("Tela de aço inox ou expandida").Construir();
        yield return PainelQuadro("GC-CHA", "Vetra Guarda-Corpo de Chapa Perfurada", "Guarda-corpo de barras, cabos e telas",
                "Quadros com chapa perfurada (ou cega) entre montantes: fachadas, passarelas e mezaninos.", "Chapa perfurada")
            .Meta("Fixa", 0, "chapa perfurada", "chapa", "passarela").Usos(Ind, Com, Corp, Ins).Cobre("Chapa perfurada ou cega").Construir();
        yield return Ripado().Cobre("6.3 Guarda-corpos de madeira, alvenaria e estilos", "Ripado de madeira").Construir();
        yield return Balaustres().Cobre("Balaústres torneados").Construir();
        yield return FerroForjado().Cobre("Ferro forjado com arabescos").Construir();
        yield return Mureta().Usos(Res, Com, Hot, Ins).Cobre("Mureta com gradil").Construir();
        yield return CorrimaoParede().Cobre("6.4 Corrimãos", "Corrimão duplo de parede (acessibilidade)").Construir();
    }
}
