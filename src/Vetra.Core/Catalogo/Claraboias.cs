using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Receitas de claraboias (famílias baseadas em face). Eixos: X = Largura, Y = Comprimento (no plano da face),
/// Z perpendicular à face (para cima). Seguem a inclinação do telhado automaticamente.
/// </summary>
public static class Claraboias
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;
    private const string Y0 = Receita.OrigemY;

    internal static ReceitaBuilder Base(string id, string nome, string grupo, string descricao, double largura = 1000, double comprimento = 1000)
    {
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Claraboia, ModeloFamilia.BaseadaEmFace, grupo, descricao);
        b.Comprimento("Largura", largura, coluna: true, min: 200, max: 20000)
         .Comprimento("Comprimento", comprimento, coluna: true, min: 200, max: 50000)
         .Comprimento("Moldura_Altura", 150, grupo: GrupoParametro.Construcao, min: 10, descricao: "Altura da moldura (costado) acima da face.")
         .Comprimento("Moldura_Face", 80, grupo: GrupoParametro.Construcao, min: 10, descricao: "Espessura da moldura.")
         .Comprimento("Caixilho_Altura", 60, grupo: GrupoParametro.Construcao, min: 10)
         .Comprimento("Caixilho_Face", 60, grupo: GrupoParametro.Construcao, min: 10)
         .Comprimento("Vidro_Espessura", 10, grupo: GrupoParametro.Construcao, min: 3)
         .Comprimento("Corte_Prof", 600, grupo: GrupoParametro.Construcao, descricao: "Profundidade do vazio que recorta o hospedeiro (maior que a laje/telhado).")
         .Comprimento("Corte_Topo", 0, "(Moldura_Altura - Vidro_Espessura) / 2", GrupoParametro.Interno)
         .Inteiro("Divisoes_X", 0, 0, 5, "Divisões do vidro ao longo da largura.")
         .Inteiro("Divisoes_Y", 0, 0, 5, "Divisões do vidro ao longo do comprimento.")
         .Comprimento("Barra_Largura", 30, grupo: GrupoParametro.Construcao)
         .SimNao("Sensor_Chuva", false, "Sensor de chuva.")
         .SimNao("Motor", false, "Motor de abertura.")
         .Comprimento("Acessorio_Tamanho", 60, grupo: GrupoParametro.Construcao, descricao: "Tamanho de motor e sensor.")
         .Material("Material_Moldura", "Alumínio anodizado")
         .Material("Material_Caixilho", "Alumínio anodizado")
         .Material("Material_Vidro", "Vidro")
         .Material("Material_Estrutura", "Aço pintado")
         .Material("Material_Ferragem", "Aço inox")
         .Numero("Transmitancia_U", 0, "Transmitância térmica W/(m²·K).")
         .Numero("Fator_Solar", 0)
         .Inteiro("Resistencia_Fogo", 0, 0, 240, "Resistência ao fogo em minutos.", grupo: GrupoParametro.Dados)
         .Texto("Tipo_Vidro", "Laminado 5+5", "Laminado, temperado, duplo, triplo, policarbonato alveolar, acrílico...")
         .Texto("Isolamento", "", "Condensação e isolamento térmico.")
         .Texto("Fabricante", "")
         .Texto("Modelo", "");
        b.DadosBim(Comuns.OmniClaraboias, Comuns.UniAberturasCobertura);
        return b;
    }

    internal sealed class Quadro
    {
        public required string XE, XD, YA, YB, XEi, XDi, YAi, YBi, ZM;
    }

    internal static Quadro Planos(ReceitaBuilder b)
    {
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var ya = b.Y("-Comprimento / 2");
        var yb = b.Y("Comprimento / 2");
        return new Quadro
        {
            XE = xe, XD = xd, YA = ya, YB = yb,
            XEi = b.X(xe, "Moldura_Face"), XDi = b.X(xd, "-Moldura_Face"), YAi = b.Y(ya, "Moldura_Face"), YBi = b.Y(yb, "-Moldura_Face"),
            ZM = b.Z("Moldura_Altura"),
        };
    }

    /// <summary>Moldura retangular e vazio de recorte do hospedeiro.</summary>
    internal static void MolduraRetangular(ReceitaBuilder b, Quadro q)
    {
        b.Extrusao("Moldura", Eixo.Z, Z0, q.ZM, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), Est(SubcategoriaVetra.Moldura, "Material_Moldura"),
            Contorno.Retangulo(q.XEi, q.XDi, q.YAi, q.YBi));
        b.Caixa("Recorte do hospedeiro", Eixo.Z, (q.XEi, q.XDi), (q.YAi, q.YBi), (b.Z("-Corte_Prof"), b.Z("Corte_Topo")), EstiloForma.Corte);
    }

    /// <summary>Caixilho com vidro sobre a moldura, com divisões; retorna o retângulo do vidro e as cotas Z.</summary>
    internal static (string X0, string X1, string Y0, string Y1, string Zc) Caixilho(ReceitaBuilder b, Quadro q, string zBase, string? vis = null)
    {
        var zc = b.Z(zBase, "Caixilho_Altura");
        var xc0 = b.X(q.XE, "Caixilho_Face");
        var xc1 = b.X(q.XD, "-Caixilho_Face");
        var yc0 = b.Y(q.YA, "Caixilho_Face");
        var yc1 = b.Y(q.YB, "-Caixilho_Face");
        b.Extrusao("Caixilho", Eixo.Z, zBase, zc, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), Est(SubcategoriaVetra.Folha, "Material_Caixilho", vis),
            Contorno.Retangulo(xc0, xc1, yc0, yc1));
        b.Caixa("Vidro", Eixo.Z, (xc0, xc1), (yc0, yc1), (b.Z(zc, "-Vidro_Espessura"), zc), Est(SubcategoriaVetra.Vidro, "Material_Vidro", vis));
        DivisoesXY(b, "Divisão", xc0, xc1, yc0, yc1, zBase, zc, "Divisoes_X", "Divisoes_Y", 5, vis);
        return (xc0, xc1, yc0, yc1, zc);
    }

    internal static void DivisoesXY(ReceitaBuilder b, string nome, string x0, string x1, string y0, string y1, string z0, string z1,
        string qtdX, string qtdY, int max, string? vis, bool emModulos = false)
    {
        var dx = b.Dist(x0, x1);
        var dy = b.Dist(y0, y1);
        for (var i = 1; i <= max; i++)
        {
            var den = emModulos ? qtdX : $"({qtdX} + 1)";
            var cx = b.X(x0, Sub(Canonica($"({dx}) * {i} / {den}"), "Barra_Largura / 2"));
            b.Caixa($"{nome} X {i}", Eixo.Z, (cx, b.X(cx, "Barra_Largura")), (y0, y1), (z0, z1),
                Est(SubcategoriaVetra.Estrutura, "Material_Caixilho", E(vis, emModulos ? $"{qtdX} > {i}" : $"{qtdX} > {i - 1}")));
            var denY = emModulos ? qtdY : $"({qtdY} + 1)";
            var cy = b.Y(y0, Sub(Canonica($"({dy}) * {i} / {denY}"), "Barra_Largura / 2"));
            b.Caixa($"{nome} Y {i}", Eixo.Z, (x0, x1), (cy, b.Y(cy, "Barra_Largura")), (z0, z1),
                Est(SubcategoriaVetra.Estrutura, "Material_Caixilho", E(vis, emModulos ? $"{qtdY} > {i}" : $"{qtdY} > {i - 1}")));
        }
    }

    internal static void AcessoriosMotor(ReceitaBuilder b, Quadro q, string zc, string xc1, string yc1)
    {
        var xm = b.Meio(Eixo.X, q.XE, q.XD);
        b.Caixa("Motor", Eixo.Z, (b.X(xm, "-Acessorio_Tamanho"), b.X(xm, "Acessorio_Tamanho")), (q.YAi, b.Y(q.YAi, "Acessorio_Tamanho")),
            (b.Z(q.ZM, "-Acessorio_Tamanho"), q.ZM), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Motor", fino: true));
        b.Caixa("Sensor de chuva", Eixo.Z, (b.X(xc1, "-Acessorio_Tamanho"), xc1), (b.Y(yc1, "-Acessorio_Tamanho"), yc1),
            (zc, b.Z(zc, "Acessorio_Tamanho / 2")), Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "Sensor_Chuva", fino: true));
    }

    /// <summary>Contorno circular de raio <paramref name="raio"/> centrado na origem (XY).</summary>
    internal static Contorno Circulo(ReceitaBuilder b, string raio)
    {
        var xe = b.X($"-({raio})");
        var xd = b.X(raio);
        var c = Contorno.Em(xe, Y0);
        b.ArcoComBojo(c, new Vertice(xe, Y0), new Vertice(xd, Y0), raio, new Vertice(X0, b.Y(raio)));
        b.ArcoComBojo(c, new Vertice(xd, Y0), new Vertice(xe, Y0), raio, new Vertice(X0, b.Y($"-({raio})")));
        return c;
    }

    /// <summary>Semi-esfera (revolução de um quarto de círculo) com base em <paramref name="zBase"/>.</summary>
    internal static void Semiesfera(ReceitaBuilder b, string nome, string eixoY, string zBase, string raio, EstiloForma est)
    {
        var xr = b.X(raio);
        var zt = b.Z(zBase, raio);
        var perfil = Contorno.Em(X0, zBase).Linha(xr, zBase);
        b.ArcoPeloCentro(perfil, new Vertice(xr, zBase), new Vertice(X0, zt), new Vertice(X0, zBase), raio);
        b.Revolucao(nome, X0, eixoY, perfil.Fechar(), est);
    }

    // ================================================================== planas (fixa, basculante, de abrir...)

    internal enum Plana { Fixa, Estrutural, BasculanteSuperior, BasculanteInferior, BasculanteLateral, Pivo, Projetante, Deslizante, Persiana, Brise, Fachada, Linear, Fumaca, JanelaTelhado }

    internal static ReceitaBuilder ClaraboiaPlana(string id, string nome, string grupo, string descricao, Plana tipo)
    {
        var b = Base(id, nome, grupo, descricao, tipo == Plana.Linear ? 1000 : 1000, tipo == Plana.Linear ? 6000 : 1000);
        switch (tipo)
        {
            case Plana.Estrutural: b.Padrao("Caixilho_Face", 100).Padrao("Divisoes_X", 2).Padrao("Divisoes_Y", 1).Padrao("Barra_Largura", 60).Padrao("Largura", 2000).Padrao("Comprimento", 2000); break;
            case Plana.Linear: b.Padrao("Divisoes_Y", 5); break;
            case Plana.Fachada: b.Padrao("Moldura_Altura", 60); break;
            case Plana.Persiana:
                b.SimNao("Persiana_Fechada", true, "Exibe a persiana fechada.").Comprimento("Persiana_Espessura", 10, grupo: GrupoParametro.Construcao)
                 .Comprimento("Cassete_Largura", 100, grupo: GrupoParametro.Construcao).Material("Material_Persiana", "Tecido blackout");
                break;
            case Plana.Brise:
                b.SimNao("Brise", true).Inteiro("Laminas_Brise", 8, 2, 20, "Quantidade de lâminas do brise.")
                 .Comprimento("Lamina_Largura", 80, grupo: GrupoParametro.Construcao).Comprimento("Lamina_Espessura", 20, grupo: GrupoParametro.Construcao)
                 .Comprimento("Brise_Afastamento", 100, grupo: GrupoParametro.Construcao).Material("Material_Brise", "Alumínio pintado");
                break;
            case Plana.Fumaca:
                b.Padrao("Motor", 1).Padrao("Sensor_Chuva", 1).Padrao("Resistencia_Fogo", 30)
                 .Texto("Certificacao_Fumaca", "EN 12101-2", "Norma do exaustor natural de fumaça e calor (SHEV/AOV).")
                 .Numero("Area_Aerodinamica", 0, "Área aerodinâmica útil (m²) informada pelo fabricante.");
                break;
            case Plana.JanelaTelhado:
                b.Padrao("Moldura_Altura", 40).Padrao("Caixilho_Altura", 50).Padrao("Moldura_Face", 60).Padrao("Largura", 780).Padrao("Comprimento", 980);
                break;
            case Plana.Deslizante:
                b.SimNao("Trilhos", true).Comprimento("Trilho_Largura", 40, grupo: GrupoParametro.Construcao);
                break;
        }
        var q = Planos(b);
        MolduraRetangular(b, q);
        var (xc0, xc1, yc0, yc1, zc) = Caixilho(b, q, q.ZM);
        AcessoriosMotor(b, q, zc, xc1, yc1);
        var xm = b.Meio(Eixo.X, xc0, xc1);
        var ym = b.Meio(Eixo.Y, yc0, yc1);
        var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, fino: true);
        var zDob = (q.ZM, b.Z(q.ZM, "Acessorio_Tamanho / 2"));
        void Dobradicas(bool emY, string coord)
        {
            // duas dobradiças ao longo do eixo de giro
            for (var i = 1; i <= 2; i++)
            {
                if (emY)
                {
                    var x = b.Fracao(Eixo.X, xc0, xc1, i, 3);
                    b.Caixa($"Dobradiça {i}", Eixo.Z, (b.X(x, "-Acessorio_Tamanho / 2"), b.X(x, "Acessorio_Tamanho / 2")),
                        Ordenar(b, coord, b.Y(coord, coord == q.YB ? "-Acessorio_Tamanho / 2" : "Acessorio_Tamanho / 2")), zDob, fer);
                }
                else
                {
                    var y = b.Fracao(Eixo.Y, yc0, yc1, i, 3);
                    b.Caixa($"Dobradiça {i}", Eixo.Z, Ordenar(b, coord, b.X(coord, coord == q.XD ? "-Acessorio_Tamanho / 2" : "Acessorio_Tamanho / 2")),
                        (b.Y(y, "-Acessorio_Tamanho / 2"), b.Y(y, "Acessorio_Tamanho / 2")), zDob, fer);
                }
            }
        }
        switch (tipo)
        {
            case Plana.BasculanteSuperior:
            case Plana.Projetante:
            case Plana.Fumaca:
                b.Simbolo("Abertura", VistaSimbolo.Planta, Contorno.Em(xc0, yc0).Linha(xm, yc1).Linha(xc1, yc0));
                Dobradicas(true, q.YB);
                break;
            case Plana.BasculanteInferior:
                b.Simbolo("Abertura", VistaSimbolo.Planta, Contorno.Em(xc0, yc1).Linha(xm, yc0).Linha(xc1, yc1));
                Dobradicas(true, q.YA);
                break;
            case Plana.BasculanteLateral:
                b.Simbolo("Abertura", VistaSimbolo.Planta, Contorno.Em(xc1, yc1).Linha(xc0, ym).Linha(xc1, yc0));
                Dobradicas(false, q.XE);
                break;
            case Plana.Pivo:
            case Plana.JanelaTelhado:
                b.Simbolo("Eixo do pivô", VistaSimbolo.Planta, Contorno.Em(xc0, ym).Linha(xc1, ym));
                b.Simbolo("Abertura", VistaSimbolo.Planta, Contorno.Em(xc0, yc0).Linha(xm, ym).Linha(xc1, yc0));
                b.Caixa("Pivô esquerdo", Eixo.Z, (q.XE, xc0), (b.Y(ym, "-Acessorio_Tamanho / 2"), b.Y(ym, "Acessorio_Tamanho / 2")), zDob, fer);
                b.Caixa("Pivô direito", Eixo.Z, (xc1, q.XD), (b.Y(ym, "-Acessorio_Tamanho / 2"), b.Y(ym, "Acessorio_Tamanho / 2")), zDob, fer);
                break;
            case Plana.Deslizante:
            {
                var xr = b.X(q.XD, "Largura");
                foreach (var (n, y) in new[] { ("inferior", q.YA), ("superior", b.Y(q.YB, "-Trilho_Largura")) })
                    b.Caixa($"Trilho {n}", Eixo.X, (q.XE, xr), (y, b.Y(y, "Trilho_Largura")), (q.ZM, b.Z(q.ZM, "Caixilho_Altura / 2")),
                        Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Trilhos"));
                var xa = b.Fracao(Eixo.X, xc0, xc1, 1, 5);
                var xb = b.Fracao(Eixo.X, xc0, xc1, 4, 5);
                var xs = b.Fracao(Eixo.X, xc0, xc1, 7, 10);
                b.Simbolo("Sentido", VistaSimbolo.Planta, Contorno.Em(xa, ym).Linha(xb, ym));
                b.Simbolo("Seta", VistaSimbolo.Planta, Contorno.Em(xs, b.Fracao(Eixo.Y, yc0, yc1, 2, 5)).Linha(xb, ym).Linha(xs, b.Fracao(Eixo.Y, yc0, yc1, 3, 5)));
                break;
            }
            case Plana.Persiana:
            {
                var zp = b.Z(zc, "-Caixilho_Altura");
                b.Caixa("Persiana", Eixo.Z, (xc0, xc1), (yc0, yc1), (zp, b.Z(zp, "Persiana_Espessura")),
                    Est(SubcategoriaVetra.Acessorio, "Material_Persiana", "Persiana_Fechada"));
                b.Caixa("Cassete da persiana", Eixo.Z, (xc0, xc1), (yc0, b.Y(yc0, "Cassete_Largura")), (zp, b.Z(zp, "Cassete_Largura / 2")),
                    Est(SubcategoriaVetra.Acessorio, "Material_Persiana"));
                break;
            }
            case Plana.Brise:
            {
                var z0 = b.Z(zc, "Brise_Afastamento");
                var dy = b.Dist(q.YA, q.YB);
                for (var i = 1; i <= 20; i++)
                {
                    var y = b.Y(q.YA, Sub(Canonica($"({dy}) * {i} / (Laminas_Brise + 1)"), "Lamina_Largura / 2"));
                    b.Caixa($"Lâmina do brise {i}", Eixo.X, (q.XE, q.XD), (y, b.Y(y, "Lamina_Largura")), (z0, b.Z(z0, "Lamina_Espessura")),
                        Est(SubcategoriaVetra.Acessorio, "Material_Brise", $"and(Brise, Laminas_Brise > {i - 1})"));
                }
                foreach (var (n, x) in new[] { ("esquerdo", q.XE), ("direito", b.X(q.XD, "-Barra_Largura")) })
                    b.Caixa($"Suporte do brise {n}", Eixo.Z, (x, b.X(x, "Barra_Largura")), (q.YA, q.YB), (zc, b.Z(z0, "Lamina_Espessura")),
                        Est(SubcategoriaVetra.Acessorio, "Material_Brise", "Brise"));
                break;
            }
        }
        Tipos(b);
        return b;
    }

    private static (string, string) Ordenar(ReceitaBuilder b, string p, string q)
    {
        var a = b.AvaliarPadrao();
        return a.Posicao(p) <= a.Posicao(q) ? (p, q) : (q, p);
    }

    private static void Tipos(ReceitaBuilder b)
    {
        b.TipoMedidas();
        var a = b.AvaliarPadrao();
        var l = a.Numero("Largura");
        var c = a.Numero("Comprimento");
        if (b.Receita.Parametro("Comprimento")!.Formula != null) b.TipoMedidas(("Largura", l + 400));
        else b.TipoMedidas(("Largura", l + 400), ("Comprimento", c + 400));
    }

    // ================================================================== modular

    internal static ReceitaBuilder Modular()
    {
        var b = Base("CLA-MOD", "Vetra Claraboia Modular", "Claraboia modular",
            "Grade de módulos configurável em linhas e colunas, com número de módulos abertos.", 2000, 2400);
        b.Inteiro("Colunas", 3, 1, 6, "Módulos ao longo da largura.", coluna: true)
         .Inteiro("Linhas", 2, 1, 6, "Módulos ao longo do comprimento.", coluna: true)
         .Inteiro("Modulos_Abertos", 0, 0, 36, "Quantidade de módulos de abrir.", grupo: GrupoParametro.Dados)
         .Padrao("Barra_Largura", 60);
        b.Cobre("3.4 Claraboia modular", "Linha de módulos padrão", "Configurável em linhas e colunas (1×, 2×, 3× no grid)", "Número de módulos abertos",
            "Ângulo e inclinação configuráveis");
        var q = Planos(b);
        MolduraRetangular(b, q);
        var (xc0, xc1, yc0, yc1, zc) = Caixilho(b, q, q.ZM);
        DivisoesXY(b, "Montante do módulo", xc0, xc1, yc0, yc1, q.ZM, b.Z(zc, "Barra_Largura / 2"), "Colunas", "Linhas", 5, null, emModulos: true);
        AcessoriosMotor(b, q, zc, xc1, yc1);
        b.TipoMedidas().TipoMedidas(("Largura", 1400), ("Comprimento", 1200), ("Colunas", 2), ("Linhas", 1)).TipoMedidas(("Largura", 3000), ("Comprimento", 3600), ("Colunas", 4), ("Linhas", 3));
        return b;
    }

    // ================================================================== lanternas

    internal enum Lanterna { Linear, Retangular, Arco, Piramide, Exaustao, Atrio2, Atrio4, Monitor, Abobada }

    internal static ReceitaBuilder LanternaZenital(string id, string nome, string descricao, Lanterna tipo)
    {
        var (lg, cp) = tipo switch
        {
            Lanterna.Linear => (1200.0, 6000.0),
            Lanterna.Atrio2 => (3000, 6000),
            Lanterna.Atrio4 => (3000, 5000),
            Lanterna.Monitor => (2000, 6000),
            Lanterna.Abobada => (2000, 12000),
            _ => (1500, 2400),
        };
        var comParedes = tipo is Lanterna.Retangular or Lanterna.Arco or Lanterna.Piramide or Lanterna.Exaustao or Lanterna.Monitor;
        var b = Base(id, nome, tipo switch { Lanterna.Atrio2 or Lanterna.Atrio4 => "Cobertura de átrio", Lanterna.Abobada => "Abóbada zenital", _ => "Lanterna" },
            descricao, lg, cp);
        if (tipo == Lanterna.Abobada)
            b.Padrao("Divisoes_Y", 5).Padrao("Barra_Largura", 50).Padrao("Vidro_Espessura", 10).PadraoTexto("Tipo_Vidro", "Policarbonato alveolar 10 mm")
             .PadraoTexto("Material_Vidro", "Policarbonato alveolar");
        if (tipo is Lanterna.Atrio2 or Lanterna.Atrio4) b.Padrao("Divisoes_Y", 3).Padrao("Barra_Largura", 60).Padrao("Caixilho_Face", 80);
        if (tipo == Lanterna.Monitor) b.Padrao("Moldura_Altura", 300);
        b.Comprimento("Altura_Telhado", 500, grupo: GrupoParametro.Dimensoes, coluna: true, descricao: "Altura da cobertura da lanterna.");
        if (comParedes) b.Comprimento("Parede_Altura", 500, grupo: GrupoParametro.Dimensoes, descricao: "Altura das paredes da lanterna.");
        if (tipo == Lanterna.Piramide) b.Comprimento("Topo_Largura", 40, grupo: GrupoParametro.Construcao);
        if (tipo == Lanterna.Exaustao)
            b.Inteiro("Laminas_Exaustao", 6, 2, 15, "Lâminas de ventilação por lado.").Comprimento("Lamina_Espessura", 15, grupo: GrupoParametro.Construcao)
             .Comprimento("Lamina_Profundidade", 60, grupo: GrupoParametro.Construcao);
        if (tipo is Lanterna.Linear or Lanterna.Retangular or Lanterna.Exaustao or Lanterna.Atrio2 or Lanterna.Monitor)
        {
            b.Comprimento("Inraio_Topo", 0, "Largura * Altura_Telhado / (Largura + 2 * sqrt(Largura ^ 2 / 4 + Altura_Telhado ^ 2))", GrupoParametro.Interno)
             .Numero("Escala_Topo", 0, grupo: GrupoParametro.Interno).Formula("Escala_Topo", "(Inraio_Topo - Caixilho_Face) / Inraio_Topo");
        }
        var q = Planos(b);
        MolduraRetangular(b, q);
        var estC = Est(SubcategoriaVetra.Estrutura, "Material_Caixilho");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        var zBase = q.ZM;
        if (comParedes)
        {
            var zw = b.Z(q.ZM, "Parede_Altura");
            var xv0 = b.X(q.XE, "Vidro_Espessura");
            var xv1 = b.X(q.XD, "-Vidro_Espessura");
            var yv0 = b.Y(q.YA, "Vidro_Espessura");
            var yv1 = b.Y(q.YB, "-Vidro_Espessura");
            if (tipo == Lanterna.Exaustao)
            {
                var dz = b.Dist(q.ZM, zw);
                for (var i = 1; i <= 15; i++)
                {
                    var z = b.Z(q.ZM, Sub(Canonica($"({dz}) * {i} / (Laminas_Exaustao + 1)"), "Lamina_Espessura / 2"));
                    var zz = (z, b.Z(z, "Lamina_Espessura"));
                    var vis = $"Laminas_Exaustao > {i - 1}";
                    b.Caixa($"Lâmina A {i}", Eixo.X, (q.XE, q.XD), (q.YA, b.Y(q.YA, "Lamina_Profundidade")), zz, Est(SubcategoriaVetra.Acessorio, "Material_Estrutura", vis));
                    b.Caixa($"Lâmina B {i}", Eixo.X, (q.XE, q.XD), (b.Y(q.YB, "-Lamina_Profundidade"), q.YB), zz, Est(SubcategoriaVetra.Acessorio, "Material_Estrutura", vis));
                }
                b.Extrusao("Paredes laterais", Eixo.Y, q.YA, q.YB, Contorno.Retangulo(q.XE, xv0, q.ZM, zw), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
                b.Extrusao("Paredes laterais 2", Eixo.Y, q.YA, q.YB, Contorno.Retangulo(xv1, q.XD, q.ZM, zw), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"));
            }
            else
            {
                b.Extrusao("Paredes de vidro", Eixo.Z, q.ZM, zw, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), estV, Contorno.Retangulo(xv0, xv1, yv0, yv1));
            }
            var xp0 = b.X(q.XE, "Caixilho_Face");
            var xp1 = b.X(q.XD, "-Caixilho_Face");
            var yp0 = b.Y(q.YA, "Caixilho_Face");
            var yp1 = b.Y(q.YB, "-Caixilho_Face");
            var cantos = new[] { (q.XE, xp0, q.YA, yp0), (xp1, q.XD, q.YA, yp0), (xp1, q.XD, yp1, q.YB), (q.XE, xp0, yp1, q.YB) };
            var k = 0;
            foreach (var (a, c, d, e) in cantos) b.Caixa($"Pilarete {++k}", Eixo.Z, (a, c), (d, e), (q.ZM, zw), estC);
            var zw2 = b.Z(zw, "Caixilho_Altura");
            b.Extrusao("Viga de topo", Eixo.Z, zw, zw2, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), estC, Contorno.Retangulo(xp0, xp1, yp0, yp1));
            zBase = zw2;
        }

        var zTop = b.Z(zBase, "Altura_Telhado");
        switch (tipo)
        {
            case Lanterna.Linear:
            case Lanterna.Retangular:
            case Lanterna.Exaustao:
            case Lanterna.Atrio2:
            case Lanterna.Monitor:
            {
                var opaca = tipo is Lanterna.Exaustao or Lanterna.Monitor;
                var tri = Contorno.Poligono((q.XE, zBase), (q.XD, zBase), (X0, zTop));
                b.Extrusao(opaca ? "Cobertura" : "Cobertura de vidro", Eixo.Y, q.YA, q.YB, tri,
                    opaca ? Est(SubcategoriaVetra.Estrutura, "Material_Estrutura") : estV);
                b.Caixa("Cumeeira", Eixo.Y, (b.X("-Barra_Largura / 2"), b.X("Barra_Largura / 2")), (q.YA, q.YB), (b.Z(zTop, "-Barra_Largura"), zTop), estC);
                // oitões (pórticos triangulares) nas extremidades
                var xi = b.X("Largura / 2 * Escala_Topo");
                var xin = b.X("-Largura / 2 * Escala_Topo");
                var zi0 = b.Z(zBase, "Caixilho_Face");
                var zap = b.Z(zBase, "Inraio_Topo + (Altura_Telhado - Inraio_Topo) * Escala_Topo");
                foreach (var (n, y0, y1) in new[] { ("inicial", q.YA, b.Y(q.YA, "Caixilho_Face")), ("final", b.Y(q.YB, "-Caixilho_Face"), q.YB) })
                    b.Extrusao($"Oitão {n}", Eixo.Y, y0, y1, Contorno.Poligono((q.XE, zBase), (q.XD, zBase), (X0, zTop)), estC,
                        Contorno.Poligono((xin, zi0), (xi, zi0), (X0, zap)));
                if (tipo == Lanterna.Atrio2)
                {
                    // pórticos intermediários (caibros) em quantidade paramétrica
                    var dy = b.Dist(q.YA, q.YB);
                    for (var i = 1; i <= 5; i++)
                    {
                        var y = b.Y(q.YA, Sub(Canonica($"({dy}) * {i} / (Divisoes_Y + 1)"), "Barra_Largura / 2"));
                        b.Extrusao($"Pórtico intermediário {i}", Eixo.Y, y, b.Y(y, "Barra_Largura"), Contorno.Poligono((q.XE, zBase), (q.XD, zBase), (X0, zTop)),
                            Est(SubcategoriaVetra.Estrutura, "Material_Caixilho", $"Divisoes_Y > {i - 1}"), Contorno.Poligono((xin, zi0), (xi, zi0), (X0, zap)));
                    }
                }
                break;
            }
            case Lanterna.Atrio4:
            {
                var rx0 = b.X("-Barra_Largura / 2");
                var rx1 = b.X("Barra_Largura / 2");
                var ry0 = b.Y(q.YA, "Largura / 2");
                var ry1 = b.Y(q.YB, "-Largura / 2");
                b.Mistura("Cobertura de vidro de quatro águas", zBase, zTop, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), Contorno.Retangulo(rx0, rx1, ry0, ry1), estV);
                b.Caixa("Cumeeira", Eixo.Y, (rx0, rx1), (ry0, ry1), (b.Z(zTop, "-Barra_Largura"), zTop), estC);
                break;
            }
            case Lanterna.Arco:
            case Lanterna.Abobada:
            {
                b.Formula("Altura_Telhado", "Largura / 2");
                var zTopi = b.Z(zBase, "Largura / 2 - Vidro_Espessura");
                var casca = Contorno.Em(q.XE, zBase);
                b.ArcoComBojo(casca, new Vertice(q.XE, zBase), new Vertice(q.XD, zBase), "Largura / 2", new Vertice(X0, zTop));
                var xdi = b.X(q.XD, "-Vidro_Espessura");
                var xei = b.X(q.XE, "Vidro_Espessura");
                casca.Linha(xdi, zBase);
                b.ArcoComBojo(casca, new Vertice(xdi, zBase), new Vertice(xei, zBase), "Largura / 2 - Vidro_Espessura", new Vertice(X0, zTopi));
                b.Extrusao("Abóbada de vidro", Eixo.Y, q.YA, q.YB, casca.Fechar(), estV);
                var zr = b.Z(zBase, "Largura / 2 - Caixilho_Face");
                var xri = b.X(q.XD, "-Caixilho_Face");
                var xre = b.X(q.XE, "Caixilho_Face");
                Contorno Arco()
                {
                    var c = Contorno.Em(q.XE, zBase);
                    b.ArcoComBojo(c, new Vertice(q.XE, zBase), new Vertice(q.XD, zBase), "Largura / 2", new Vertice(X0, zTop));
                    c.Linha(xri, zBase);
                    b.ArcoComBojo(c, new Vertice(xri, zBase), new Vertice(xre, zBase), "Largura / 2 - Caixilho_Face", new Vertice(X0, zr));
                    return c.Fechar();
                }
                b.Extrusao("Arco inicial", Eixo.Y, q.YA, b.Y(q.YA, "Barra_Largura"), Arco(), estC);
                b.Extrusao("Arco final", Eixo.Y, b.Y(q.YB, "-Barra_Largura"), q.YB, Arco(), estC);
                var dy = b.Dist(q.YA, q.YB);
                for (var i = 1; i <= 5; i++)
                {
                    var y = b.Y(q.YA, Sub(Canonica($"({dy}) * {i} / (Divisoes_Y + 1)"), "Barra_Largura / 2"));
                    b.Extrusao($"Arco intermediário {i}", Eixo.Y, y, b.Y(y, "Barra_Largura"), Arco(),
                        Est(SubcategoriaVetra.Estrutura, "Material_Caixilho", $"Divisoes_Y > {i - 1}"));
                }
                break;
            }
            case Lanterna.Piramide:
            {
                var t0 = b.X("-Topo_Largura / 2");
                var t1 = b.X("Topo_Largura / 2");
                var s0 = b.Y("-Topo_Largura / 2");
                var s1 = b.Y("Topo_Largura / 2");
                b.Mistura("Pirâmide de vidro", zBase, zTop, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB), Contorno.Retangulo(t0, t1, s0, s1), estV);
                break;
            }
        }
        b.Cobre(tipo switch
        {
            Lanterna.Linear => "Lanterna linear",
            Lanterna.Retangular => "Retangular",
            Lanterna.Arco => "Em arco",
            Lanterna.Piramide => "Em pirâmide",
            Lanterna.Atrio2 => "Cobertura de átrio de duas águas",
            Lanterna.Atrio4 => "Cobertura de átrio de quatro águas",
            Lanterna.Monitor => "Monitor de galpão (lanterna com laterais envidraçadas)",
            Lanterna.Abobada => "Abóbada zenital contínua (sem paredes, policarbonato)",
            _ => "Lanterna de exaustão (ventilação natural)",
        });
        Tipos(b);
        return b;
    }

    // ================================================================== domos e pirâmides

    internal enum Domo { Circular, Eliptico, Poligonal, Quadrado }

    internal static ReceitaBuilder DomoZenital(string id, string nome, string descricao, Domo tipo)
    {
        var b = Base(id, nome, "Cúpula", descricao, 1000, tipo == Domo.Eliptico ? 1800 : 1000);
        if (tipo != Domo.Eliptico) b.Formula("Comprimento", "Largura");
        if (tipo == Domo.Poligonal) b.Comprimento("Altura_Domo", 450, grupo: GrupoParametro.Dimensoes, coluna: true);
        var zm = b.Z("Moldura_Altura");
        var estM = Est(SubcategoriaVetra.Moldura, "Material_Moldura");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        var corte = (b.Z("-Corte_Prof"), b.Z("Corte_Topo"));
        switch (tipo)
        {
            case Domo.Quadrado:
            {
                b.Comprimento("Aba_Espessura", 10, grupo: GrupoParametro.Construcao, descricao: "Espessura da aba (flange) do domo.");
                var q = Planos(b);
                MolduraRetangular(b, q);
                var za = b.Z(q.ZM, "Aba_Espessura");
                b.Caixa("Aba do domo", Eixo.Z, (q.XE, q.XD), (q.YA, q.YB), (q.ZM, za), estV);
                Semiesfera(b, "Domo", Y0, za, "Largura / 2", estV);
                b.Cobre("Domo de base quadrada");
                break;
            }
            case Domo.Circular:
            {
                b.Extrusao("Moldura", Eixo.Z, Z0, zm, Circulo(b, "Largura / 2"), estM, Circulo(b, "Largura / 2 - Moldura_Face"));
                b.Extrusao("Recorte do hospedeiro", Eixo.Z, corte.Item1, corte.Item2, Circulo(b, "Largura / 2 - Moldura_Face"), EstiloForma.Corte);
                Semiesfera(b, "Domo", Y0, zm, "Largura / 2", estV);
                b.Cobre("3.7 Cúpula", "Domo circular");
                break;
            }
            case Domo.Eliptico:
            {
                var ys0 = b.Y("-(Comprimento / 2 - Largura / 2)");
                var ys1 = b.Y("Comprimento / 2 - Largura / 2");
                Contorno Obrongo(string r, string xa, string xb, string yTop, string yBot)
                {
                    var c = Contorno.Em(xa, ys0).Linha(xa, ys1);
                    b.ArcoComBojo(c, new Vertice(xa, ys1), new Vertice(xb, ys1), r, new Vertice(X0, yTop));
                    c.Linha(xb, ys0);
                    b.ArcoComBojo(c, new Vertice(xb, ys0), new Vertice(xa, ys0), r, new Vertice(X0, yBot));
                    return c;
                }
                var xe = b.X("-Largura / 2");
                var xd = b.X("Largura / 2");
                var xei = b.X(xe, "Moldura_Face");
                var xdi = b.X(xd, "-Moldura_Face");
                var ya = b.Y("-Comprimento / 2");
                var yb = b.Y("Comprimento / 2");
                var yai = b.Y(ya, "Moldura_Face");
                var ybi = b.Y(yb, "-Moldura_Face");
                b.Extrusao("Moldura", Eixo.Z, Z0, zm, Obrongo("Largura / 2", xe, xd, yb, ya), estM, Obrongo("Largura / 2 - Moldura_Face", xei, xdi, ybi, yai));
                b.Extrusao("Recorte do hospedeiro", Eixo.Z, corte.Item1, corte.Item2, Obrongo("Largura / 2 - Moldura_Face", xei, xdi, ybi, yai), EstiloForma.Corte);
                var zt = b.Z(zm, "Largura / 2");
                var semi = Contorno.Em(xe, zm).Linha(xd, zm);
                b.ArcoComBojo(semi, new Vertice(xd, zm), new Vertice(xe, zm), "Largura / 2", new Vertice(X0, zt));
                b.Extrusao("Domo central", Eixo.Y, ys0, ys1, semi, estV);
                Semiesfera(b, "Domo extremidade A", ys0, zm, "Largura / 2", estV);
                Semiesfera(b, "Domo extremidade B", ys1, zm, "Largura / 2", estV);
                b.Cobre("Domo elíptico");
                break;
            }
            case Domo.Poligonal:
            {
                Contorno Octogono(string meia, string f)
                {
                    // meia = meia largura; c = meia·(√2 − 1)
                    var a = Canonica($"({meia}) * {f}");
                    var c = Canonica($"({meia}) * (sqrt(2) - 1) * {f}");
                    var xa = b.X($"-({a})");
                    var xb = b.X(a);
                    var xc = b.X($"-({c})");
                    var xd = b.X(c);
                    var ya = b.Y($"-({a})");
                    var yb = b.Y(a);
                    var yc = b.Y($"-({c})");
                    var yd = b.Y(c);
                    return Contorno.Poligono((xc, ya), (xd, ya), (xb, yc), (xb, yd), (xd, yb), (xc, yb), (xa, yd), (xa, yc));
                }
                b.Extrusao("Moldura", Eixo.Z, Z0, zm, Octogono("Largura / 2", "1"), estM, Octogono("Largura / 2 - Moldura_Face", "1"));
                b.Extrusao("Recorte do hospedeiro", Eixo.Z, corte.Item1, corte.Item2, Octogono("Largura / 2 - Moldura_Face", "1"), EstiloForma.Corte);
                var z1 = b.Z(zm, "Altura_Domo * 3 / 5");
                var z2 = b.Z(zm, "Altura_Domo");
                b.Mistura("Domo facetado inferior", zm, z1, Octogono("Largura / 2", "1"), Octogono("Largura / 2", "7 / 10"), estV);
                b.Mistura("Domo facetado superior", z1, z2, Octogono("Largura / 2", "7 / 10"), Octogono("Largura / 2", "1 / 10"), estV);
                b.Cobre("Domo poligonal");
                break;
            }
        }
        Tipos(b);
        return b;
    }

    internal static ReceitaBuilder Piramidal(int faces)
    {
        var b = Base($"CLA-PIR-{faces}", $"Vetra Claraboia Piramidal {faces} Faces", "Piramidal",
            faces == 4 ? "Pirâmide de vidro de base retangular." : "Pirâmide de vidro de base triangular.", 1200, faces == 4 ? 1200 : 1100);
        b.Comprimento("Altura_Piramide", 500, grupo: GrupoParametro.Dimensoes, coluna: true)
         .Comprimento("Topo_Largura", 40, grupo: GrupoParametro.Construcao);
        b.Cobre("3.8 Piramidal", faces == 4 ? "4 faces" : "3 faces");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        if (faces == 4)
        {
            var q = Planos(b);
            MolduraRetangular(b, q);
            var zt = b.Z(q.ZM, "Altura_Piramide");
            b.Mistura("Pirâmide", q.ZM, zt, Contorno.Retangulo(q.XE, q.XD, q.YA, q.YB),
                Contorno.Retangulo(b.X("-Topo_Largura / 2"), b.X("Topo_Largura / 2"), b.Y("-Topo_Largura / 2"), b.Y("Topo_Largura / 2")), estV);
        }
        else
        {
            b.Comprimento("Inraio", 0, "Largura * Comprimento / (Largura + 2 * sqrt(Largura ^ 2 / 4 + Comprimento ^ 2))", GrupoParametro.Interno)
             .Numero("Escala_Interna", 0, grupo: GrupoParametro.Interno).Formula("Escala_Interna", "(Inraio - Moldura_Face) / Inraio");
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var ya = b.Y("-Comprimento / 2");
            var yb = b.Y("Comprimento / 2");
            var zm = b.Z("Moldura_Altura");
            var ext = Contorno.Poligono((xe, ya), (xd, ya), (X0, yb));
            Contorno Int() => Contorno.Poligono((b.X("-Largura / 2 * Escala_Interna"), b.Y(ya, "Moldura_Face")), (b.X("Largura / 2 * Escala_Interna"), b.Y(ya, "Moldura_Face")),
                (X0, b.Y(ya, "Inraio + (Comprimento - Inraio) * Escala_Interna")));
            b.Extrusao("Moldura", Eixo.Z, Z0, zm, ext, Est(SubcategoriaVetra.Moldura, "Material_Moldura"), Int());
            b.Extrusao("Recorte do hospedeiro", Eixo.Z, b.Z("-Corte_Prof"), b.Z("Corte_Topo"), Int(), EstiloForma.Corte);
            var yt = b.Y(ya, "Comprimento * 19 / 60");
            var topo = Contorno.Poligono((b.X("-Largura / 40"), yt), (b.X("Largura / 40"), yt), (X0, b.Y(ya, "Comprimento * 11 / 30")));
            b.Mistura("Pirâmide", zm, b.Z(zm, "Altura_Piramide"), Contorno.Poligono((xe, ya), (xd, ya), (X0, yb)), topo, estV);
        }
        Tipos(b);
        return b;
    }

    // ================================================================== shed (dente de serra)

    internal enum Shed { Vertical, Inclinado, Multiplo }

    internal static ReceitaBuilder ShedZenital(string id, string nome, string descricao, Shed tipo)
    {
        var b = Base(id, nome, "Dente de serra (shed)", descricao, 3000, tipo == Shed.Multiplo ? 4500 : 1500);
        b.Comprimento("Altura_Shed", 600, grupo: GrupoParametro.Dimensoes, coluna: true, descricao: "Altura da face envidraçada.");
        if (tipo == Shed.Inclinado) b.Comprimento("Recuo_Topo", 250, grupo: GrupoParametro.Dimensoes, descricao: "Recuo horizontal do topo da face envidraçada.");
        if (tipo == Shed.Multiplo) b.Inteiro("Dentes", 3, 1, 6, "Quantidade de dentes.", coluna: true);
        var q = Planos(b);
        MolduraRetangular(b, q);
        var zs = b.Z(q.ZM, "Altura_Shed");
        var estV = Est(SubcategoriaVetra.Vidro, "Material_Vidro");
        var estE = Est(SubcategoriaVetra.Estrutura, "Material_Estrutura");
        switch (tipo)
        {
            case Shed.Vertical:
            {
                var yg = b.Y(q.YB, "-Vidro_Espessura");
                b.Extrusao("Cobertura", Eixo.X, q.XE, q.XD, Contorno.Poligono((q.YA, q.ZM), (yg, q.ZM), (yg, zs)), estE);
                b.Caixa("Face envidraçada", Eixo.Y, (q.XE, q.XD), (yg, q.YB), (q.ZM, zs), estV);
                b.Cobre("3.9 Dente de serra (shed)", "Simples", "Face vertical ou inclinada");
                break;
            }
            case Shed.Inclinado:
            {
                var yt = b.Y(q.YB, "-Recuo_Topo");
                var ybg = b.Y(q.YB, "-Vidro_Espessura");
                var ytg = b.Y(yt, "-Vidro_Espessura");
                b.Extrusao("Face envidraçada", Eixo.X, q.XE, q.XD, Contorno.Poligono((ybg, q.ZM), (q.YB, q.ZM), (yt, zs), (ytg, zs)), estV);
                b.Extrusao("Cobertura", Eixo.X, q.XE, q.XD, Contorno.Poligono((q.YA, q.ZM), (ybg, q.ZM), (ytg, zs)), estE);
                b.Cobre("Face vertical ou inclinada");
                break;
            }
            case Shed.Multiplo:
            {
                for (var i = 1; i <= 6; i++)
                {
                    var ya = i == 1 ? q.YA : b.Y(q.YA, $"Comprimento * {i - 1} / Dentes");
                    var yb = b.Y(q.YA, $"Comprimento * {i} / Dentes");
                    var yg = b.Y(yb, "-Vidro_Espessura");
                    var vis = $"Dentes > {i - 1}";
                    b.Extrusao($"Cobertura {i}", Eixo.X, q.XE, q.XD, Contorno.Poligono((ya, q.ZM), (yg, q.ZM), (yg, zs)), estE with { Visivel = vis });
                    b.Caixa($"Face envidraçada {i}", Eixo.Y, (q.XE, q.XD), (yg, yb), (q.ZM, zs), estV with { Visivel = vis });
                }
                b.Cobre("Múltiplo");
                break;
            }
        }
        Tipos(b);
        return b;
    }

    // ================================================================== tubular e piso

    internal static ReceitaBuilder Tubular()
    {
        var b = Base("CLA-TUB", "Vetra Claraboia Tubular", "Tubular (tubo de luz)",
            "Tubo de luz com domo, rufo, tubo refletivo e difusor; diâmetro = Largura.", 350, 350);
        b.Formula("Comprimento", "Largura");
        b.Comprimento("Tubo_Comprimento", 1000, grupo: GrupoParametro.Dimensoes, coluna: true, descricao: "Comprimento do tubo abaixo da face.")
         .Comprimento("Tubo_Espessura", 5, grupo: GrupoParametro.Construcao)
         .Comprimento("Aba_Largura", 100, grupo: GrupoParametro.Construcao, descricao: "Largura do rufo/flange.")
         .Comprimento("Difusor_Espessura", 20, grupo: GrupoParametro.Construcao)
         .Comprimento("Refletor_Espessura", 10, grupo: GrupoParametro.Construcao)
         .SimNao("Difusor", true).SimNao("Refletor", false)
         .Padrao("Moldura_Altura", 50).Padrao("Corte_Prof", 400).Formula("Corte_Topo", "Moldura_Altura / 2");
        b.Cobre("3.10 Tubular (tubo de luz)", "Diâmetro e comprimento", "Com ou sem difusor", "Com ou sem refletor");
        var zm = b.Z("Moldura_Altura");
        var zt = b.Z("-Tubo_Comprimento");
        b.Extrusao("Rufo", Eixo.Z, Z0, zm, Circulo(b, "Largura / 2 + Aba_Largura"), Est(SubcategoriaVetra.Moldura, "Material_Moldura"), Circulo(b, "Largura / 2"));
        b.Extrusao("Tubo", Eixo.Z, zt, zm, Circulo(b, "Largura / 2"), Est(SubcategoriaVetra.Estrutura, "Material_Estrutura"),
            Circulo(b, "Largura / 2 - Tubo_Espessura"));
        b.Extrusao("Recorte do hospedeiro", Eixo.Z, b.Z("-Corte_Prof"), b.Z("Corte_Topo"), Circulo(b, "Largura / 2 - Tubo_Espessura"), EstiloForma.Corte);
        Semiesfera(b, "Domo", Y0, zm, "Largura / 2", Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        b.Extrusao("Difusor", Eixo.Z, b.Z(zt, "-Difusor_Espessura"), zt, Circulo(b, "Largura / 2 + Aba_Largura / 2"),
            Est(SubcategoriaVetra.Vidro, "Material_Vidro", "Difusor"));
        b.Extrusao("Refletor", Eixo.Z, zm, b.Z(zm, "Largura / 4"), Circulo(b, "Largura / 2 - Tubo_Espessura"), Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "Refletor"),
            Circulo(b, "Largura / 2 - Tubo_Espessura - Refletor_Espessura"));
        b.TipoMedidas().TipoMedidas(("Largura", 250)).TipoMedidas(("Largura", 530));
        return b;
    }

    internal static ReceitaBuilder Piso()
    {
        var b = Base("CLA-PIS", "Vetra Claraboia de Piso", "Claraboia de piso",
            "Claraboia transitável (vidro laminado de piso) com moldura baixa.", 1000, 1000);
        b.Padrao("Moldura_Altura", 50).Padrao("Vidro_Espessura", 32).Padrao("Caixilho_Altura", 40).Padrao("Moldura_Face", 60)
         .PadraoTexto("Tipo_Vidro", "Laminado temperado 10+10+10 (transitável)").Texto("Estrutura_Suporte", "Perfis de aço sob o vidro");
        b.Cobre("3.11 Claraboia de piso", "Vidro de piso (permite caminhar)", "Com estrutura de suporte");
        var q = Planos(b);
        MolduraRetangular(b, q);
        var zc = b.Z(q.ZM, "-Caixilho_Altura / 2");
        b.Caixa("Vidro transitável", Eixo.Z, (q.XEi, q.XDi), (q.YAi, q.YBi), (b.Z(q.ZM, "-Vidro_Espessura"), q.ZM), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        _ = zc;
        Tipos(b);
        return b;
    }

    // ================================================================== catálogo de claraboias

    public static IEnumerable<Receita> Todas()
    {
        yield return ClaraboiaPlana("CLA-FIX", "Vetra Claraboia Fixa", "Claraboia fixa", "Claraboia fixa com divisões de vidro paramétricas.", Plana.Fixa)
            .Cobre("3.1 Claraboia fixa", "Simples", "Com divisões", "Vidro laminado", "Vidro temperado", "Vidro duplo ou triplo (IGU)", "Policarbonato alveolar",
                "Acrílico", "Estrutura em alumínio, aço ou PVC", "3.15 Materiais de claraboias", "3.14 Funções e acessórios aplicáveis às claraboias",
                "Sensor de chuva", "Motor de abertura", "Corta-fogo, quando exigido", "Condensação e isolamento térmico").Construir();
        yield return ClaraboiaPlana("CLA-EST", "Vetra Claraboia com Caixilho Estrutural", "Claraboia fixa", "Claraboia de grande vão com caixilho estrutural e montantes.", Plana.Estrutural)
            .Cobre("Com caixilho estrutural").Construir();
        yield return ClaraboiaPlana("CLA-BAS-S", "Vetra Claraboia Basculante Eixo Superior", "Claraboia basculante", "Basculante com eixo no lado superior.", Plana.BasculanteSuperior)
            .Cobre("3.2 Claraboia basculante (ventilação)", "Eixo superior", "Acionamento manual", "Acionamento motorizado com sensor de chuva").Construir();
        yield return ClaraboiaPlana("CLA-BAS-I", "Vetra Claraboia Basculante Eixo Inferior", "Claraboia basculante", "Basculante com eixo no lado inferior.", Plana.BasculanteInferior)
            .Cobre("Eixo inferior").Construir();
        yield return ClaraboiaPlana("CLA-BAS-L", "Vetra Claraboia Basculante Eixo Lateral", "Claraboia basculante", "Basculante com eixo lateral.", Plana.BasculanteLateral)
            .Cobre("Eixo lateral").Construir();
        yield return ClaraboiaPlana("CLA-ABR-PIV", "Vetra Claraboia Pivotante", "Claraboia de abrir", "Claraboia com pivô central.", Plana.Pivo)
            .Cobre("3.3 Claraboia de abrir (projetante)", "Pivô").Construir();
        yield return ClaraboiaPlana("CLA-ABR-PRO", "Vetra Claraboia Projetante", "Claraboia de abrir", "Claraboia projetante.", Plana.Projetante)
            .Cobre("Projetante").Construir();
        yield return ClaraboiaPlana("CLA-ABR-DES", "Vetra Claraboia Deslizante", "Claraboia de abrir", "Claraboia que desliza sobre trilhos no telhado.", Plana.Deslizante)
            .Cobre("De deslizamento (correr no telhado)").Construir();
        yield return Modular().Construir();
        yield return ClaraboiaPlana("CLA-LIN", "Vetra Claraboia Linear", "Claraboia linear", "Faixa contínua de comprimento variável.", Plana.Linear)
            .Cobre("3.5 Claraboia linear (faixa ou cumeeira)", "Faixa contínua de comprimento variável").Construir();
        yield return LanternaZenital("CLA-LAN-LIN", "Vetra Lanterna Linear", "Lanterna linear de duas águas em vidro.", Lanterna.Linear).Construir();
        yield return LanternaZenital("CLA-LAN-RET", "Vetra Lanterna Retangular", "Lanterna com paredes de vidro e cobertura de duas águas.", Lanterna.Retangular)
            .Cobre("3.6 Lanterna").Construir();
        yield return LanternaZenital("CLA-LAN-ARC", "Vetra Lanterna em Arco", "Lanterna com abóbada de vidro (berço).", Lanterna.Arco).Construir();
        yield return LanternaZenital("CLA-LAN-PIR", "Vetra Lanterna em Pirâmide", "Lanterna com paredes de vidro e cobertura piramidal.", Lanterna.Piramide).Construir();
        yield return LanternaZenital("CLA-LAN-EXA", "Vetra Lanterna de Exaustão", "Lanterna de ventilação natural com lâminas.", Lanterna.Exaustao).Construir();
        yield return DomoZenital("CLA-DOM-C", "Vetra Domo Circular", "Domo semiesférico de base circular.", Domo.Circular).Construir();
        yield return DomoZenital("CLA-DOM-E", "Vetra Domo Elíptico", "Domo alongado (base oblonga).", Domo.Eliptico).Construir();
        yield return DomoZenital("CLA-DOM-P", "Vetra Domo Poligonal", "Domo facetado de base octogonal.", Domo.Poligonal).Construir();
        yield return Piramidal(4).Construir();
        yield return Piramidal(3).Construir();
        yield return ShedZenital("CLA-SHD-V", "Vetra Shed Face Vertical", "Dente de serra com face envidraçada vertical.", Shed.Vertical).Construir();
        yield return ShedZenital("CLA-SHD-I", "Vetra Shed Face Inclinada", "Dente de serra com face envidraçada inclinada.", Shed.Inclinado).Construir();
        yield return ShedZenital("CLA-SHD-M", "Vetra Shed Múltiplo", "Sequência de dentes de serra (quantidade paramétrica).", Shed.Multiplo).Construir();
        yield return Tubular().Construir();
        yield return Piso().Construir();
        yield return ClaraboiaPlana("CLA-PRO-PER", "Vetra Claraboia com Persiana", "Claraboia com proteção solar", "Claraboia fixa com persiana integrada.", Plana.Persiana)
            .Cobre("3.12 Claraboia com proteção solar", "Com persiana integrada", "Persiana e brise").Construir();
        yield return ClaraboiaPlana("CLA-PRO-BRI", "Vetra Claraboia com Brise", "Claraboia com proteção solar", "Claraboia fixa com brise de lâminas.", Plana.Brise)
            .Cobre("Com brise integrado").Construir();
        yield return ClaraboiaPlana("CLA-FAC", "Vetra Claraboia de Fachada Inclinada", "Claraboia em fachada inclinada",
                "Claraboia para parede/fachada inclinada (baseada em face).", Plana.Fachada)
            .Cobre("3.13 Claraboia em fachada inclinada", "Instalada em parede inclinada, com ângulo de fachada").Construir();
    }
}
