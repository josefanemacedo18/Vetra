using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Receitas de janelas. Eixos: X ao longo da parede, Y através da parede (+Y = face externa),
/// Z vertical a partir do peitoril (base do vão).
/// </summary>
public static class Janelas
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;

    internal enum Modo { Montantes, Correr, Guilhotina }

    internal readonly record struct Painel(TipoFolha Tipo, Dobradica Dob = Dobradica.Esquerda, int Trilho = 0, TipoFolha? Simbolo = null);

    // ================================================================== base

    internal static ReceitaBuilder Base(string id, string nome, string grupo, string descricao, ModeloFamilia modelo = ModeloFamilia.Janela,
        double largura = 1200, double altura = 1200, bool substituirAbertura = false)
    {
        var parede = modelo == ModeloFamilia.Janela;
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Janela, modelo, grupo, descricao, substituirAbertura);
        b.Comprimento("Largura", largura, embutido: Embutido.Largura, coluna: parede, min: 200, max: 10000, instancia: !parede)
         .Comprimento("Altura", altura, embutido: Embutido.Altura, coluna: parede, min: 200, max: 8000, instancia: !parede);
        if (parede) b.Comprimento("Peitoril", 1100, embutido: Embutido.Peitoril, min: 0, descricao: "Altura padrão do peitoril ao inserir no projeto.");
        b.Comprimento("Marco_Face", 40, grupo: GrupoParametro.Construcao, min: 10, descricao: "Largura aparente do marco.")
         .Comprimento("Marco_Prof", 100, grupo: GrupoParametro.Construcao, min: 30, descricao: "Profundidade do marco.")
         .Comprimento("Folha_Perfil", 45, grupo: GrupoParametro.Construcao, min: 10)
         .Comprimento("Folha_Prof", 35, grupo: GrupoParametro.Construcao, min: 10)
         .Comprimento("Vidro_Espessura", 8, grupo: GrupoParametro.Construcao, min: 3)
         .Comprimento("Folga", 2, grupo: GrupoParametro.Construcao, min: 1)
         .Comprimento("Montante", 50, grupo: GrupoParametro.Construcao, min: 10, descricao: "Largura de montantes e travessas fixos.")
         .Comprimento("Transpasse", 40, grupo: GrupoParametro.Construcao, min: 0, descricao: "Sobreposição entre folhas de correr.")
         .Comprimento("Folga_Trilho", 5, grupo: GrupoParametro.Construcao)
         .SimNao("Bandeira", false, "Bandeira superior.")
         .Comprimento("Bandeira_Altura", 350, grupo: GrupoParametro.Construcao)
         .Inteiro("Bandeira_Tipo", 1, 1, 3, "1 fixa, 2 basculante, 3 maxim-ar.")
         .Inteiro("Divisoes_V", 0, 0, 5, "Divisões verticais do vidro (por folha).", coluna: false)
         .Inteiro("Divisoes_H", 0, 0, 5, "Divisões horizontais do vidro (por folha).")
         .Comprimento("Barra_Largura", 20, grupo: GrupoParametro.Construcao)
         .Inteiro("Laminas", 10, 1, 30, "Lâminas das folhas venezianas.")
         .Comprimento("Lamina_Espessura", 12, grupo: GrupoParametro.Construcao)
         .SimNao("Fechos", true, "Puxadores e fechos.")
         .Comprimento("Puxador_Comprimento", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Secao", 20, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Projecao", 40, grupo: GrupoParametro.Construcao);
        if (parede)
        {
            b.SimNao("Peitoril_Externo", true, "Pingadeira/peitoril externo.")
             .Comprimento("Peitoril_Projecao", 100, grupo: GrupoParametro.Construcao)
             .Comprimento("Peitoril_Espessura", 20, grupo: GrupoParametro.Construcao)
             .Comprimento("Peitoril_Aba", 20, grupo: GrupoParametro.Construcao)
             .SimNao("Guarnicao", false, "Guarnição interna.")
             .Comprimento("Guarnicao_Largura", 50, grupo: GrupoParametro.Construcao)
             .Comprimento("Guarnicao_Espessura", 10, grupo: GrupoParametro.Construcao)
             .SimNao("Guarda_Corpo", false, "Guarda-corpo de vidro na face externa (janela de piso / balcão francês).")
             .Comprimento("Guarda_Corpo_Altura", 1100, grupo: GrupoParametro.Construcao, descricao: "Altura do guarda-corpo a partir do peitoril.")
             .Comprimento("Guarda_Corpo_Afastamento", 60, grupo: GrupoParametro.Construcao)
             .Comprimento("Guarda_Corpo_Espessura", 12, grupo: GrupoParametro.Construcao)
             .Comprimento("Corrimao_Secao", 40, grupo: GrupoParametro.Construcao)
             .Material("Material_Guarda_Corpo", "Vidro")
             .ParametrosVerga(false, false);
        }
        b.SimNao("Tela", false, "Tela mosquiteira.")
         .Comprimento("Tela_Espessura", 10, grupo: GrupoParametro.Construcao)
         .SimNao("Grade", false, "Grade de proteção externa.")
         .Inteiro("Grade_Barras", 6, 2, 12, "Barras verticais da grade.")
         .Comprimento("Grade_Barra_Largura", 16, grupo: GrupoParametro.Construcao)
         .Comprimento("Grade_Afastamento", 40, grupo: GrupoParametro.Construcao)
         .Material("Material_Marco", "Alumínio anodizado")
         .Material("Material_Folha", "Alumínio anodizado")
         .Material("Material_Vidro", "Vidro")
         .Material("Material_Ferragem", "Aço inox")
         .Material("Material_Peitoril", "Granito")
         .Material("Material_Guarnicao", "Madeira")
         .Material("Material_Tela", "Tela mosquiteira")
         .Material("Material_Grade", "Aço pintado")
         .Numero("Transmitancia_U", 0, "Transmitância térmica W/(m²·K).")
         .Numero("Fator_Solar", 0, "Fator solar do vidro (0 a 1).")
         .Inteiro("Isolamento_Acustico_Rw", 0, 0, 80, "Índice de redução sonora Rw (dB).", grupo: GrupoParametro.Dados)
         .Inteiro("Resistencia_Fogo", 0, 0, 240, "Resistência ao fogo em minutos.", grupo: GrupoParametro.Dados)
         .Texto("Tipo_Vidro", "Incolor 8 mm", "Simples, duplo, triplo, laminado, temperado, low-E, controle solar...")
         .Texto("Classe_Seguranca", "")
         .Texto("Fabricante", "")
         .Texto("Modelo", "");
        b.DadosBim(Comuns.OmniJanelas, Comuns.UniJanelasExternas);
        return b;
    }

    internal sealed class Quadro
    {
        public required string XE, XD, XEi, XDi, ZT, Z0i, ZTi, YA, YB, ZM, ZB0, ZBar0;
    }

    internal static Quadro Planos(ReceitaBuilder b, bool persiana = false)
    {
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = persiana ? b.Z("Altura - Caixa_Persiana_Altura") : b.Z("Altura");
        var zti = b.Z(zt, "-Marco_Face");
        var zb0 = b.Z(zti, "-Bandeira_Altura");
        var ya = b.Y("-Marco_Prof / 2");
        var topo = persiana ? "Altura - Caixa_Persiana_Altura" : "Altura";
        return new Quadro
        {
            XE = xe, XD = xd, XEi = b.X(xe, "Marco_Face"), XDi = b.X(xd, "-Marco_Face"),
            ZT = zt, Z0i = b.Z("Marco_Face"), ZTi = zti,
            YA = ya, YB = b.Y(ya, "Marco_Prof"),
            ZM = b.Z($"if(Bandeira, {topo} - 2 * Marco_Face - Bandeira_Altura - Montante, {topo} - Marco_Face)"),
            ZB0 = zb0, ZBar0 = b.Z(zb0, "-Montante"),
        };
    }

    // ================================================================== peças de janela

    /// <summary>Folha (caixilho) com vidro ou lâminas, divisões, fecho e símbolo de abertura.</summary>
    internal static void Folha(ReceitaBuilder b, string nome, RetXZ r, string y0, TipoFolha tipo, Dobradica dob, TipoFolha simbolo, string? vis)
    {
        if (tipo is TipoFolha.Giro or TipoFolha.OsciloBatente)
        {
            // janela de abrir: caixilho detalhado quando fechado; aberto para dentro no ângulo "Abertura"
            AberturaFolha.Garantir(b);
            using (b.SomenteSe(AberturaFolha.Fechada)) FolhaDetalhada(b, nome, r, y0, tipo, dob, simbolo, vis);
            var (xh, xt) = dob == Dobradica.Esquerda ? (r.X0, r.X1) : (r.X1, r.X0);
            AberturaFolha.FolhaAberta(b, nome + " aberta", xh, xt, y0, "Folha_Prof", true, r.Z0, r.Z1, "Material_Vidro", vis);
            return;
        }
        FolhaDetalhada(b, nome, r, y0, tipo, dob, simbolo, vis);
    }

    private static void FolhaDetalhada(ReceitaBuilder b, string nome, RetXZ r, string y0, TipoFolha tipo, Dobradica dob, TipoFolha simbolo, string? vis)
    {
        var y1 = b.Y(y0, "Folha_Prof");
        var ri = b.AnelXZ(nome, r, "Folha_Perfil", y0, y1, Est(SubcategoriaVetra.Folha, "Material_Folha", vis));
        if (tipo == TipoFolha.Veneziana)
            b.Laminas(nome + " lâmina", ri, y0, y1, "Laminas", 30, "Lamina_Espessura", "Material_Folha", vis, SubcategoriaVetra.Folha);
        else
        {
            b.Vidro(nome + " vidro", ri, y0, "Folha_Prof", "Vidro_Espessura", "Material_Vidro", vis, materialBaguete: "Material_Folha");
            b.Divisoes(nome + " divisão", ri, y0, y1, "Barra_Largura", "Divisoes_V", "Divisoes_H", 5, "Material_Folha", vis);
        }
        Fecho(b, nome, r, y0, tipo, dob, vis);
        if (simbolo != TipoFolha.Fixo && simbolo != TipoFolha.Veneziana) b.SimboloAbertura($"Abertura {nome}", r, simbolo, dob, vis);
    }

    internal static void Fecho(ReceitaBuilder b, string nome, RetXZ r, string y0, TipoFolha tipo, Dobradica dob, string? vis)
    {
        if (tipo is TipoFolha.Fixo or TipoFolha.Veneziana) return;
        var v = E(vis, "Fechos");
        var perfil = b.Tem("Folha_Perfil") ? "Folha_Perfil / 2" : "25mm";
        switch (tipo)
        {
            case TipoFolha.MaximAr:
            case TipoFolha.PivoHorizontal:
            case TipoFolha.Basculante:
            {
                // manopla deitada no centro da travessa (inferior no maxim-ar, superior no basculante)
                var xm = b.Meio(Eixo.X, r.X0, r.X1);
                var z = tipo == TipoFolha.Basculante ? b.Z(r.Z1, Neg(perfil)) : b.Z(r.Z0, perfil);
                Ferragens.Manopla(b, nome + " manopla", xm, z, y0, -1, true, v);
                break;
            }
            case TipoFolha.Guilhotina:
            {
                var xm = b.Meio(Eixo.X, r.X0, r.X1);
                Ferragens.FechoConcha(b, nome + " fecho", xm, b.Z(r.Z1, Neg(perfil)), y0, -1, v);
                break;
            }
            case TipoFolha.Correr:
            {
                // fecho concha no montante de encontro, a meia altura
                var (xl, s) = dob == Dobradica.Esquerda ? (r.X1, "-") : (r.X0, "");
                Ferragens.FechoConcha(b, nome + " fecho", b.X(xl, s + "(" + perfil + ")"), b.Meio(Eixo.Z, r.Z0, r.Z1), y0, -1, v);
                break;
            }
            default:
            {
                // giro, oscilo-batente e pivô vertical: manopla (cremona) no montante oposto à dobradiça
                var (xl, s) = dob == Dobradica.Esquerda ? (r.X1, "-") : (r.X0, "");
                Ferragens.Manopla(b, nome + " manopla", b.X(xl, s + "(" + perfil + ")"), b.Meio(Eixo.Z, r.Z0, r.Z1), y0, -1, false, v);
                break;
            }
        }
    }

    /// <summary>Distribui painéis na zona: com montantes fixos, sobrepostos em trilhos (correr) ou em guilhotina.</summary>
    internal static void Paineis(ReceitaBuilder b, RetXZ zona, string ya, IReadOnlyList<Painel> ps, Modo modo, string? vis, string prefixo = "Folha")
    {
        var n = ps.Count;
        string Nome(int k) => n == 1 ? prefixo : $"{prefixo} {k + 1}";
        switch (modo)
        {
            case Modo.Montantes:
                for (var k = 0; k < n; k++)
                {
                    var a = k == 0 ? zona.X0 : b.X(b.Fracao(Eixo.X, zona.X0, zona.X1, k, n), "Montante / 2");
                    var c = k == n - 1 ? zona.X1 : b.X(b.Fracao(Eixo.X, zona.X0, zona.X1, k + 1, n), "-Montante / 2");
                    if (k > 0)
                    {
                        var m = b.Fracao(Eixo.X, zona.X0, zona.X1, k, n);
                        b.Caixa($"Montante {prefixo} {k}", Eixo.Y, (b.X(m, "-Montante / 2"), b.X(m, "Montante / 2")), (ya, b.Y(ya, "Marco_Prof")),
                            (zona.Z0, zona.Z1), Est(SubcategoriaVetra.Moldura, "Material_Marco", vis));
                    }
                    var r = new RetXZ(a, c, zona.Z0, zona.Z1);
                    var p = ps[k];
                    if (p.Tipo == TipoFolha.Fixo)
                    {
                        b.Vidro($"{Nome(k)} vidro fixo", r, ya, "Marco_Prof", "Vidro_Espessura", "Material_Vidro", vis);
                        var yv = b.Y(ya, "(Marco_Prof - Folha_Prof) / 2");
                        b.Divisoes($"{Nome(k)} divisão", r, yv, b.Y(yv, "Folha_Prof"), "Barra_Largura", "Divisoes_V", "Divisoes_H", 5, "Material_Folha", vis);
                    }
                    else
                    {
                        var y0 = b.Y(ya, "(Marco_Prof - Folha_Prof) / 2");
                        Folha(b, Nome(k), Interno(b, r, "Folga"), y0, p.Tipo, p.Dob, p.Simbolo ?? p.Tipo, vis);
                    }
                }
                break;
            case Modo.Correr:
            {
                var d = b.Dist(zona.X0, zona.X1);
                var lw = Canonica($"(({d}) + {n - 1} * Transpasse) / {n}");
                for (var i = 0; i < n; i++)
                {
                    var x0 = i == 0 ? zona.X0 : b.X(zona.X0, Canonica($"{i} * ({lw} - Transpasse)"));
                    var x1 = i == n - 1 ? zona.X1 : b.X(x0, lw);
                    var y0 = b.Y(ya, Canonica($"Folga_Trilho + {ps[i].Trilho} * (Folha_Prof + Folga_Trilho)"));
                    var dob = i < n / 2.0 ? Dobradica.Direita : Dobradica.Esquerda;
                    var tipo = ps[i].Tipo;
                    var simbolo = ps[i].Simbolo ?? (tipo == TipoFolha.Fixo ? TipoFolha.Fixo : TipoFolha.Correr);
                    Folha(b, Nome(i), new RetXZ(x0, x1, zona.Z0, zona.Z1), y0, tipo == TipoFolha.Veneziana ? tipo : TipoFolha.Correr,
                        dob == Dobradica.Direita ? Dobradica.Esquerda : Dobradica.Direita, simbolo, vis);
                }
                break;
            }
            case Modo.Guilhotina:
            {
                var zm = b.Meio(Eixo.Z, zona.Z0, zona.Z1);
                var inf = new RetXZ(zona.X0, zona.X1, zona.Z0, b.Z(zm, "Transpasse / 2"));
                var sup = new RetXZ(zona.X0, zona.X1, b.Z(zm, "-Transpasse / 2"), zona.Z1);
                var yInf = b.Y(ya, "Folga_Trilho + Folha_Prof + Folga_Trilho");
                var ySup = b.Y(ya, "Folga_Trilho");
                Folha(b, "Folha inferior", inf, yInf, TipoFolha.Guilhotina, Dobradica.Esquerda, ps[0].Simbolo ?? TipoFolha.Guilhotina, vis);
                // o fecho fica só no encontro das folhas (travessa superior da folha inferior)
                Folha(b, "Folha superior", sup, ySup, TipoFolha.Fixo, Dobradica.Esquerda, ps.Count > 1 ? ps[1].Simbolo ?? TipoFolha.Guilhotina : TipoFolha.Fixo, vis);
                break;
            }
        }
    }

    internal static void Bandeira(ReceitaBuilder b, Quadro q)
    {
        b.CaixaXZ("Travessa da bandeira", new RetXZ(q.XEi, q.XDi, q.ZBar0, q.ZB0), q.YA, q.YB, Est(SubcategoriaVetra.Moldura, "Material_Marco", "Bandeira"));
        var rb = new RetXZ(q.XEi, q.XDi, q.ZB0, q.ZTi);
        b.Vidro("Vidro da bandeira", rb, q.YA, "Marco_Prof", "Vidro_Espessura", "Material_Vidro", "and(Bandeira, Bandeira_Tipo = 1)");
        var y0 = b.Y(q.YA, "(Marco_Prof - Folha_Prof) / 2");
        var rs = Interno(b, rb, "Folga");
        Folha(b, "Bandeira", rs, y0, TipoFolha.MaximAr, Dobradica.Esquerda, TipoFolha.Fixo, "and(Bandeira, not(Bandeira_Tipo = 1))");
        b.SimboloAbertura("Abertura bandeira basculante", rs, TipoFolha.Basculante, Dobradica.Esquerda, "and(Bandeira, Bandeira_Tipo = 2)");
        b.SimboloAbertura("Abertura bandeira maxim-ar", rs, TipoFolha.MaximAr, Dobradica.Esquerda, "and(Bandeira, Bandeira_Tipo = 3)");
    }

    /// <summary>Peitoril externo, guarnição, tela e grade.</summary>
    internal static void Acessorios(ReceitaBuilder b, Quadro q)
    {
        var parede = b.Tem("Peitoril_Externo");
        if (parede)
        {
            b.Caixa("Peitoril externo", Eixo.X, (b.X(q.XE, "-Peitoril_Aba"), b.X(q.XD, "Peitoril_Aba")), (q.YA, b.Y(q.YB, "Peitoril_Projecao")),
                (b.Z("-Peitoril_Espessura"), Z0), Est(SubcategoriaVetra.Peitoril, "Material_Peitoril", "Peitoril_Externo"));
            var xg0 = b.X(q.XEi, "-Guarnicao_Largura");
            var xg1 = b.X(q.XDi, "Guarnicao_Largura");
            var zg0 = b.Z(q.Z0i, "-Guarnicao_Largura");
            var zg1 = b.Z(q.ZTi, "Guarnicao_Largura");
            b.Extrusao("Guarnição interna", Eixo.Y, b.Y(q.YA, "-Guarnicao_Espessura"), q.YA, Contorno.Retangulo(xg0, xg1, zg0, zg1),
                Est(SubcategoriaVetra.Guarnicao, "Material_Guarnicao", "Guarnicao"), Contorno.Retangulo(q.XEi, q.XDi, q.Z0i, q.ZTi));
            b.Verga(q.XE, q.XD, b.Z("Altura"), q.YA, q.YB, Z0);
            GuardaCorpo(b, q.XE, q.XD, q.YB);
        }
        b.CaixaXZ("Tela mosquiteira", new RetXZ(q.XEi, q.XDi, q.Z0i, q.ZTi), b.Y(q.YA, "-Tela_Espessura"), q.YA,
            Est(SubcategoriaVetra.Acessorio, "Material_Tela", "Tela"));
        var yg0 = b.Y(q.YB, "Grade_Afastamento");
        var yg1 = b.Y(yg0, "Grade_Barra_Largura");
        var rg = new RetXZ(q.XEi, q.XDi, q.Z0i, q.ZTi);
        b.Barras("Grade barra", rg, yg0, yg1, "Grade_Barras", 12, "Grade_Barra_Largura", "Material_Grade", "Grade");
        foreach (var (nome, f) in new[] { ("inferior", 1), ("superior", 3) })
        {
            var z = b.Fracao(Eixo.Z, q.Z0i, q.ZTi, f, 4);
            b.Caixa($"Grade travessa {nome}", Eixo.X, (q.XEi, q.XDi), (yg0, yg1), (z, b.Z(z, "Grade_Barra_Largura")),
                Est(SubcategoriaVetra.Acessorio, "Material_Grade", "Grade"));
        }
    }

    /// <summary>Guarda-corpo de vidro com corrimão na face externa.</summary>
    internal static void GuardaCorpo(ReceitaBuilder b, string xe, string xd, string yFace)
    {
        var y0 = b.Y(yFace, "Guarda_Corpo_Afastamento");
        var zg = b.Z("Guarda_Corpo_Altura");
        b.Caixa("Guarda-corpo", Eixo.X, (xe, xd), (y0, b.Y(y0, "Guarda_Corpo_Espessura")), (Z0, zg),
            Est(SubcategoriaVetra.Acessorio, "Material_Guarda_Corpo", "Guarda_Corpo"));
        var yc0 = b.Y(y0, "Guarda_Corpo_Espessura / 2 - Corrimao_Secao / 2");
        b.Caixa("Corrimão", Eixo.X, (xe, xd), (yc0, b.Y(yc0, "Corrimao_Secao")), (zg, b.Z(zg, "Corrimao_Secao")),
            Est(SubcategoriaVetra.Acessorio, "Material_Grade", "Guarda_Corpo"));
    }

    // ================================================================== janela genérica de painéis

    internal static ReceitaBuilder JanelaPaineis(string id, string nome, string grupo, string descricao, Modo modo, Painel[] paineis,
        ModeloFamilia modelo = ModeloFamilia.Janela, Action<ReceitaBuilder>? ajustes = null, bool persiana = false, Painel[]? segundaCamada = null)
    {
        var trilhos = Math.Max(paineis.Max(p => p.Trilho), segundaCamada?.Max(p => p.Trilho) ?? 0) + 1;
        var largura = modo == Modo.Guilhotina ? 900 : paineis.Length switch { 1 => 1000, 2 => 1200, 3 => 1800, _ => 2400 };
        var altura = modo == Modo.Guilhotina ? 1500 : 1200;
        var b = Base(id, nome, grupo, descricao, modelo, largura, altura);
        if (modo is Modo.Correr or Modo.Guilhotina)
            b.Padrao("Marco_Prof", Math.Max(100, 5 + trilhos * 40 + 15));
        if (persiana)
        {
            b.Comprimento("Caixa_Persiana_Altura", 200, grupo: GrupoParametro.Construcao, descricao: "Altura da caixa da persiana de enrolar (dentro do vão).")
             .SimNao("Persiana_Fechada", false, "Exibe a cortina da persiana fechada.")
             .Comprimento("Persiana_Espessura", 15, grupo: GrupoParametro.Construcao)
             .Material("Material_Persiana", "PVC branco")
             .Padrao("Altura", 1400);
        }
        ajustes?.Invoke(b);
        var q = Planos(b, persiana);
        b.AnelXZ("Marco", new RetXZ(q.XE, q.XD, Z0, q.ZT), "Marco_Face", q.YA, q.YB, Est(SubcategoriaVetra.Moldura, "Material_Marco"));
        var zona = new RetXZ(q.XEi, q.XDi, q.Z0i, q.ZM);
        Paineis(b, zona, q.YA, paineis, modo, null);
        if (segundaCamada != null) Paineis(b, zona, q.YA, segundaCamada, Modo.Correr, null, "Veneziana");
        Bandeira(b, q);
        Acessorios(b, q);
        if (persiana)
        {
            var zt = b.Z("Altura");
            b.Caixa("Caixa da persiana", Eixo.X, (q.XE, q.XD), (q.YA, q.YB), (q.ZT, zt), Est(SubcategoriaVetra.Moldura, "Material_Persiana"));
            var yp0 = b.Y(q.YB, "Folga_Trilho");
            b.CaixaXZ("Cortina da persiana", new RetXZ(q.XE, q.XD, Z0, q.ZT), yp0, b.Y(yp0, "Persiana_Espessura"),
                Est(SubcategoriaVetra.Acessorio, "Material_Persiana", "Persiana_Fechada"));
        }
        b.TipoMedidas();
        b.TipoMedidas(("Largura", largura + 300));
        b.TipoMedidas(("Altura", altura + 300));
        return b;
    }

    private static Painel P(TipoFolha t, Dobradica d = Dobradica.Esquerda, int trilho = 0) => new(t, d, trilho);

    // ================================================================== janelas especiais

    internal static ReceitaBuilder Vitro(string id, string nome)
    {
        var b = Base(id, nome, "Janela basculante horizontal e vitrô", "Vitrô de lâminas de vidro basculantes (ventilação alta).", ModeloFamilia.Janela, 800, 600);
        b.Inteiro("Laminas_Vidro", 5, 2, 12, "Quantidade de lâminas de vidro.", coluna: true)
         .Comprimento("Carregador_Largura", 25, grupo: GrupoParametro.Construcao)
         .Comprimento("Lamina_Sobreposicao", 15, grupo: GrupoParametro.Construcao)
         .Padrao("Peitoril", 1600).Padrao("Vidro_Espessura", 5);
        b.Cobre("Vitrô (basculante horizontal estreito, ventilação alta)");
        var q = Planos(b);
        b.AnelXZ("Marco", new RetXZ(q.XE, q.XD, Z0, q.ZT), "Marco_Face", q.YA, q.YB, Est(SubcategoriaVetra.Moldura, "Material_Marco"));
        var yc0 = b.Y(q.YA, "(Marco_Prof - Folha_Prof) / 2");
        var yc1 = b.Y(yc0, "Folha_Prof");
        var xc0 = b.X(q.XEi, "Carregador_Largura");
        var xc1 = b.X(q.XDi, "-Carregador_Largura");
        b.Caixa("Carregador esquerdo", Eixo.Y, (q.XEi, xc0), (yc0, yc1), (q.Z0i, q.ZTi), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        b.Caixa("Carregador direito", Eixo.Y, (xc1, q.XDi), (yc0, yc1), (q.Z0i, q.ZTi), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        var d = b.Dist(q.Z0i, q.ZTi);
        for (var i = 1; i <= 12; i++)
        {
            var z0 = i == 1 ? q.Z0i : b.Z(q.Z0i, Canonica($"({d}) * {i - 1} / Laminas_Vidro"));
            var z1 = b.Z(q.Z0i, Canonica($"({d}) * {i} / Laminas_Vidro + Lamina_Sobreposicao"));
            var yv0 = b.Y(yc0, i % 2 == 1 ? "Folha_Prof / 2 - Vidro_Espessura" : "Folha_Prof / 2");
            b.CaixaXZ($"Lâmina {i}", new RetXZ(xc0, xc1, z0, z1), yv0, b.Y(yv0, "Vidro_Espessura"),
                Est(SubcategoriaVetra.Vidro, "Material_Vidro", $"Laminas_Vidro > {i - 1}"));
        }
        b.SimboloAbertura("Abertura das lâminas", new RetXZ(xc0, xc1, q.Z0i, q.ZTi), TipoFolha.Basculante, Dobradica.Esquerda, null);
        Acessorios(b, q);
        b.TipoMedidas().TipoMedidas(("Largura", 600), ("Altura", 400)).TipoMedidas(("Largura", 1000), ("Laminas_Vidro", 6));
        return b;
    }

    internal enum Canto { L2, Tres, Coluna }

    internal static ReceitaBuilder JanelaCanto(string id, string nome, string descricao, Canto tipo)
    {
        var b = Base(id, nome, "Janela de canto", descricao, ModeloFamilia.Janela, 1200, 1200);
        b.Comprimento("Largura_2", 1000, grupo: GrupoParametro.Dimensoes, coluna: true, descricao: "Largura da ala perpendicular (na outra parede).")
         .Padrao("Peitoril_Externo", 0);
        if (tipo == Canto.Coluna) b.Comprimento("Coluna_Largura", 200, grupo: GrupoParametro.Construcao, descricao: "Lado do pilar de canto.");
        var q = Planos(b);
        var est = Est(SubcategoriaVetra.Moldura, "Material_Marco");
        // ala A (na parede hospedeira)
        b.AnelXZ("Marco ala A", new RetXZ(q.XE, q.XD, Z0, q.ZT), "Marco_Face", q.YA, q.YB, est);
        var zona = new RetXZ(q.XEi, q.XDi, q.Z0i, q.ZTi);
        var painelA = tipo == Canto.Tres ? new[] { P(TipoFolha.Fixo), P(TipoFolha.Fixo) } : new[] { P(TipoFolha.Fixo) };
        Paineis(b, zona, q.YA, painelA, Modo.Montantes, null, "Ala A");
        // ala B (perpendicular, em direção ao interior)
        var deslocColuna = tipo == Canto.Coluna ? "Coluna_Largura" : "0";
        var xb1 = tipo == Canto.Coluna ? b.X(q.XD, "Coluna_Largura") : q.XD;
        var xb0 = b.X(xb1, "-Marco_Prof");
        var yb1 = tipo == Canto.Coluna ? b.Y(q.YB, "-Coluna_Largura") : q.YB;
        var yb0 = b.Y(yb1, "-Largura_2");
        var ybi0 = b.Y(yb0, "Marco_Face");
        var ybi1 = b.Y(yb1, "-Marco_Face");
        b.Extrusao("Marco ala B", Eixo.X, xb0, xb1, Contorno.Retangulo(yb0, yb1, Z0, q.ZT), est, Contorno.Retangulo(ybi0, ybi1, q.Z0i, q.ZTi));
        var xv0 = b.X(xb0, "(Marco_Prof - Vidro_Espessura) / 2");
        b.Caixa("Ala B vidro", Eixo.X, (xv0, b.X(xv0, "Vidro_Espessura")), (ybi0, ybi1), (q.Z0i, q.ZTi), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        if (tipo == Canto.Coluna)
            b.Caixa("Pilar de canto", Eixo.Z, (q.XD, xb1), (yb1, q.YB), (Z0, q.ZT), Est(SubcategoriaVetra.Estrutura, "Material_Marco"));
        _ = deslocColuna;
        b.TipoMedidas().TipoMedidas(("Largura", 1500), ("Largura_2", 1200));
        return b;
    }

    // ================================================================== formas especiais

    internal enum Forma { ArcoPleno, ArcoPlenoFolhas, ArcoAbatido, Redonda, OvalHorizontal, OvalVertical, Trapezio, Triangulo, Ogiva, MeiaLua, Sextavada }

    internal static ReceitaBuilder JanelaForma(string id, string nome, string descricao, Forma forma, Action<ReceitaBuilder>? ajustes = null)
    {
        var (l, h) = forma switch
        {
            Forma.Redonda => (800.0, 800.0),
            Forma.OvalHorizontal => (1200, 700),
            Forma.OvalVertical => (700, 1200),
            Forma.MeiaLua => (1200, 600),
            Forma.Triangulo => (1200, 800),
            Forma.Sextavada => (900, 779),
            Forma.Ogiva => (900, 1600),
            Forma.ArcoAbatido => (1200, 1400),
            _ => (1000, 1500),
        };
        var b = Base(id, nome, "Formas especiais", descricao, ModeloFamilia.Janela, l, h, substituirAbertura: true);
        b.Comprimento("Corte_Prof", 1000, grupo: GrupoParametro.Construcao, descricao: "Profundidade do vazio que recorta a parede (maior que a parede).");
        switch (forma)
        {
            case Forma.Redonda: b.Formula("Altura", "Largura"); b.SimNao("Cruz", false, "Divisão em cruz."); break;
            case Forma.MeiaLua: b.Formula("Altura", "Largura / 2"); break;
            case Forma.Sextavada:
                b.Formula("Altura", "Largura * sqrt(3) / 2");
                b.Numero("Escala_Interna", 0, grupo: GrupoParametro.Interno).Formula("Escala_Interna", "(Altura / 2 - Marco_Face) / (Altura / 2)");
                break;
            case Forma.ArcoAbatido:
                b.Comprimento("Flecha", 300, grupo: GrupoParametro.Dimensoes, descricao: "Altura do arco (flecha).", coluna: true)
                 .Comprimento("Raio_Arco", 0, "(Largura ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Construcao);
                break;
            case Forma.Trapezio:
                b.Comprimento("Desnivel", 400, grupo: GrupoParametro.Dimensoes, descricao: "Diferença de altura entre os lados.", coluna: true);
                break;
            case Forma.Triangulo:
                b.Comprimento("Inraio", 0, "Largura * Altura / (Largura + 2 * sqrt(Largura ^ 2 / 4 + Altura ^ 2))", GrupoParametro.Construcao)
                 .Numero("Escala_Interna", 0, grupo: GrupoParametro.Interno).Formula("Escala_Interna", "(Inraio - Marco_Face) / Inraio");
                break;
        }
        if (forma is Forma.ArcoPleno or Forma.ArcoPlenoFolhas or Forma.ArcoAbatido or Forma.Ogiva)
            b.SimNao("Travessa_Arco", forma != Forma.ArcoPlenoFolhas, "Travessa na linha de nascimento do arco.");
        ajustes?.Invoke(b);

        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var xei = b.X(xe, "Marco_Face");
        var xdi = b.X(xd, "-Marco_Face");
        var z0i = b.Z("Marco_Face");
        var zti = b.Z(zt, "-Marco_Face");
        var ya = b.Y("-Marco_Prof / 2");
        var yb = b.Y(ya, "Marco_Prof");
        string? zNasc = null;

        Contorno Externo() => Perfil(false);
        Contorno Interno_() => Perfil(true);

        Contorno Perfil(bool interno)
        {
            var (a, c, z0, zTop) = interno ? (xei, xdi, z0i, zti) : (xe, xd, Z0, zt);
            switch (forma)
            {
                case Forma.ArcoPleno:
                case Forma.ArcoPlenoFolhas:
                {
                    var zs = b.Z("Altura - Largura / 2");
                    zNasc = zs;
                    var r = interno ? "Largura / 2 - Marco_Face" : "Largura / 2";
                    var cont = Contorno.Em(a, z0).Linha(c, z0).Linha(c, zs);
                    b.ArcoComBojo(cont, new Vertice(c, zs), new Vertice(a, zs), r, new Vertice(X0, zTop));
                    return cont.Fechar();
                }
                case Forma.ArcoAbatido:
                {
                    var zs = interno
                        ? b.Z("Altura - Raio_Arco + sqrt((Raio_Arco - Marco_Face) ^ 2 - (Largura / 2 - Marco_Face) ^ 2)")
                        : b.Z("Altura - Flecha");
                    if (!interno) zNasc = zs;
                    var r = interno ? "Raio_Arco - Marco_Face" : "Raio_Arco";
                    var cont = Contorno.Em(a, z0).Linha(c, z0).Linha(c, zs);
                    b.ArcoComBojo(cont, new Vertice(c, zs), new Vertice(a, zs), r, new Vertice(X0, zTop));
                    return cont.Fechar();
                }
                case Forma.Redonda:
                {
                    var zc = b.Z("Largura / 2");
                    var r = interno ? "Largura / 2 - Marco_Face" : "Largura / 2";
                    var cont = Contorno.Em(a, zc);
                    b.ArcoComBojo(cont, new Vertice(a, zc), new Vertice(c, zc), r, new Vertice(X0, zTop));
                    b.ArcoComBojo(cont, new Vertice(c, zc), new Vertice(a, zc), r, new Vertice(X0, z0));
                    return cont;
                }
                case Forma.OvalHorizontal:
                {
                    var xl = b.X("-(Largura / 2 - Altura / 2)");
                    var xr = b.X("Largura / 2 - Altura / 2");
                    var zc = b.Z("Altura / 2");
                    var r = interno ? "Altura / 2 - Marco_Face" : "Altura / 2";
                    var cont = Contorno.Em(xl, z0).Linha(xr, z0);
                    b.ArcoComBojo(cont, new Vertice(xr, z0), new Vertice(xr, zTop), r, new Vertice(c, zc));
                    cont.Linha(xl, zTop);
                    b.ArcoComBojo(cont, new Vertice(xl, zTop), new Vertice(xl, z0), r, new Vertice(a, zc));
                    return cont;
                }
                case Forma.OvalVertical:
                {
                    var zbx = b.Z("Largura / 2");
                    var zux = b.Z("Altura - Largura / 2");
                    var r = interno ? "Largura / 2 - Marco_Face" : "Largura / 2";
                    var cont = Contorno.Em(c, zbx).Linha(c, zux);
                    b.ArcoComBojo(cont, new Vertice(c, zux), new Vertice(a, zux), r, new Vertice(X0, zTop));
                    cont.Linha(a, zbx);
                    b.ArcoComBojo(cont, new Vertice(a, zbx), new Vertice(c, zbx), r, new Vertice(X0, z0));
                    return cont;
                }
                case Forma.Trapezio:
                {
                    if (!interno) return Contorno.Poligono((a, z0), (c, z0), (c, b.Z("Altura - Desnivel")), (a, zTop));
                    var zl = b.Z("Altura - Marco_Face * Desnivel / Largura - Marco_Face * sqrt(Largura ^ 2 + Desnivel ^ 2) / Largura");
                    var zr = b.Z("Altura - Desnivel + Marco_Face * Desnivel / Largura - Marco_Face * sqrt(Largura ^ 2 + Desnivel ^ 2) / Largura");
                    return Contorno.Poligono((a, z0), (c, z0), (c, zr), (a, zl));
                }
                case Forma.Triangulo:
                {
                    if (!interno) return Contorno.Poligono((a, z0), (c, z0), (X0, zTop));
                    var xl = b.X("-Largura / 2 * Escala_Interna");
                    var xr = b.X("Largura / 2 * Escala_Interna");
                    var zap = b.Z("Inraio + (Altura - Inraio) * Escala_Interna");
                    return Contorno.Poligono((xl, z0i), (xr, z0i), (X0, zap));
                }
                case Forma.Ogiva:
                {
                    var zs = b.Z("Altura - Largura * sqrt(3) / 2");
                    zNasc = zs;
                    var zap = interno ? b.Z("Altura - Largura * sqrt(3) / 2 + sqrt((Largura - Marco_Face) ^ 2 - Largura ^ 2 / 4)") : zt;
                    var r = interno ? "Largura - Marco_Face" : "Largura";
                    var cont = Contorno.Em(a, z0).Linha(c, z0).Linha(c, zs);
                    b.ArcoPeloCentro(cont, new Vertice(c, zs), new Vertice(X0, zap), new Vertice(xe, zs), r);
                    b.ArcoPeloCentro(cont, new Vertice(X0, zap), new Vertice(a, zs), new Vertice(xd, zs), r);
                    return cont.Fechar();
                }
                case Forma.MeiaLua:
                {
                    if (!interno)
                    {
                        var c0 = Contorno.Em(a, z0).Linha(c, z0);
                        b.ArcoComBojo(c0, new Vertice(c, z0), new Vertice(a, z0), "Largura / 2", new Vertice(X0, zTop));
                        return c0;
                    }
                    var xr = b.X("sqrt((Largura / 2 - Marco_Face) ^ 2 - Marco_Face ^ 2)");
                    var xl = b.X("-sqrt((Largura / 2 - Marco_Face) ^ 2 - Marco_Face ^ 2)");
                    var ci = Contorno.Em(xl, z0i).Linha(xr, z0i);
                    b.ArcoComBojo(ci, new Vertice(xr, z0i), new Vertice(xl, z0i), "Largura / 2 - Marco_Face", new Vertice(X0, zti));
                    return ci;
                }
                case Forma.Sextavada:
                {
                    var zc = b.Z("Altura / 2");
                    if (!interno)
                        return Contorno.Poligono((a, zc), (b.X("-Largura / 4"), z0), (b.X("Largura / 4"), z0), (c, zc), (b.X("Largura / 4"), zTop), (b.X("-Largura / 4"), zTop));
                    var x2 = b.X("Largura / 2 * Escala_Interna");
                    var x2n = b.X("-Largura / 2 * Escala_Interna");
                    var x4 = b.X("Largura / 4 * Escala_Interna");
                    var x4n = b.X("-Largura / 4 * Escala_Interna");
                    return Contorno.Poligono((x2n, zc), (x4n, z0i), (x4, z0i), (x2, zc), (x4, zti), (x4n, zti));
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(forma));
            }
        }

        var estMarco = Est(SubcategoriaVetra.Moldura, "Material_Marco");
        b.Extrusao("Marco", Eixo.Y, ya, yb, Externo(), estMarco, Interno_());
        b.Extrusao("Recorte da parede", Eixo.Y, b.Y("-Corte_Prof / 2"), b.Y("Corte_Prof / 2"), Externo(), EstiloForma.Corte);

        var yv0 = b.Y(ya, "(Marco_Prof - Vidro_Espessura) / 2");
        var yv1 = b.Y(yv0, "Vidro_Espessura");
        var yf0 = b.Y(ya, "(Marco_Prof - Folha_Prof) / 2");
        var yf1 = b.Y(yf0, "Folha_Prof");
        if (forma == Forma.ArcoPlenoFolhas)
        {
            var zs = zNasc!;
            var zbar = b.Z(zs, "-Montante");
            b.CaixaXZ("Travessa do arco", new RetXZ(xei, xdi, zbar, zs), ya, yb, estMarco);
            var arco = Contorno.Em(xei, zs).Linha(xdi, zs);
            b.ArcoComBojo(arco, new Vertice(xdi, zs), new Vertice(xei, zs), "Largura / 2 - Marco_Face", new Vertice(X0, zti));
            b.Extrusao("Vidro do arco", Eixo.Y, yv0, yv1, arco.Fechar(), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            Paineis(b, new RetXZ(xei, xdi, z0i, zbar), ya, new[] { P(TipoFolha.Giro, Dobradica.Esquerda), P(TipoFolha.Giro, Dobradica.Direita) }, Modo.Montantes, null);
        }
        else
        {
            b.Extrusao("Vidro", Eixo.Y, yv0, yv1, Interno_(), Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            if (zNasc != null)
                b.CaixaXZ("Travessa do arco", new RetXZ(xei, xdi, zNasc, b.Z(zNasc, "Barra_Largura")), yf0, yf1,
                    Est(SubcategoriaVetra.Moldura, "Material_Marco", "Travessa_Arco"));
            if (forma == Forma.Redonda)
            {
                var zc = b.Z("Largura / 2");
                b.CaixaXZ("Cruz vertical", new RetXZ(b.X("-Barra_Largura / 2"), b.X("Barra_Largura / 2"), z0i, zti), yf0, yf1,
                    Est(SubcategoriaVetra.Moldura, "Material_Marco", "Cruz"));
                b.CaixaXZ("Cruz horizontal", new RetXZ(xei, xdi, b.Z(zc, "-Barra_Largura / 2"), b.Z(zc, "Barra_Largura / 2")), yf0, yf1,
                    Est(SubcategoriaVetra.Moldura, "Material_Marco", "Cruz"));
            }
        }
        b.Caixa("Peitoril externo", Eixo.X, (b.X(xe, "-Peitoril_Aba"), b.X(xd, "Peitoril_Aba")), (ya, b.Y(yb, "Peitoril_Projecao")),
            (b.Z("-Peitoril_Espessura"), Z0), Est(SubcategoriaVetra.Peitoril, "Material_Peitoril", "Peitoril_Externo"));
        b.Verga(xe, xd, zt, ya, yb, Z0);

        switch (forma)
        {
            case Forma.Redonda: b.TipoMedidas().TipoMedidas(("Largura", 600)).TipoMedidas(("Largura", 1000)); break;
            case Forma.MeiaLua: b.TipoMedidas().TipoMedidas(("Largura", 1600)); break;
            case Forma.Sextavada: b.TipoMedidas().TipoMedidas(("Largura", 600)); break;
            case Forma.OvalHorizontal: b.TipoMedidas().TipoMedidas(("Largura", 1500), ("Altura", 800)); break;
            case Forma.OvalVertical: b.TipoMedidas().TipoMedidas(("Largura", 800), ("Altura", 1500)); break;
            case Forma.Trapezio: b.TipoMedidas().TipoMedidas(("Largura", 1500), ("Desnivel", 600)); break;
            case Forma.Triangulo: b.TipoMedidas().TipoMedidas(("Largura", 1500), ("Altura", 1000)); break;
            case Forma.ArcoAbatido: b.TipoMedidas().TipoMedidas(("Largura", 1500), ("Flecha", 350)); break;
            case Forma.Ogiva: b.TipoMedidas().TipoMedidas(("Largura", 1000), ("Altura", 1800)); break;
            default: b.TipoMedidas().TipoMedidas(("Largura", 1200), ("Altura", 1800)); break;
        }
        return b;
    }

    // ================================================================== catálogo de janelas

    public static IEnumerable<Receita> Todas()
    {
        // 2.1 fixa
        yield return JanelaPaineis("JAN-FIX", "Vetra Janela Fixa", "Janela fixa", "Janela fixa com divisões de vidro paramétricas.", Modo.Montantes, new[] { P(TipoFolha.Fixo) })
            .Cobre("2.1 Janela fixa", "Simples", "Com divisões (grade horizontal, vertical ou quadriculada)", "Divisões de vidro",
                "Alumínio (natural, anodizado, pintado)", "PVC", "Madeira", "Aço", "Ferro", "Fibra de vidro", "2.16 Materiais de janelas",
                "2.15 Funções e acessórios aplicáveis às janelas", "Peitoril e soleira", "Batente e guarnição", "Tela mosquiteira", "Grade de proteção")
            .Construir();
        yield return JanelaPaineis("JAN-PAN", "Vetra Janela Panorâmica", "Janela fixa", "Janela fixa de grande vão.", Modo.Montantes, new[] { P(TipoFolha.Fixo) },
                ajustes: b => b.Padrao("Largura", 3000).Padrao("Altura", 2000).Padrao("Vidro_Espessura", 10).Padrao("Peitoril", 500).Padrao("Marco_Face", 60))
            .Cobre("Panorâmica (vão grande)").Construir();
        yield return JanelaPaineis("JAN-VIT", "Vetra Vitrine Comercial", "Janela fixa", "Vitrine comercial com três painéis fixos e montantes.", Modo.Montantes,
                new[] { P(TipoFolha.Fixo), P(TipoFolha.Fixo), P(TipoFolha.Fixo) },
                ajustes: b => b.Padrao("Largura", 4000).Padrao("Altura", 2500).Padrao("Vidro_Espessura", 10).Padrao("Peitoril", 300).Padrao("Peitoril_Externo", 0))
            .Cobre("Vitrine comercial").Construir();
        yield return JanelaPaineis("JAN-CF", "Vetra Janela Corta-Fogo", "Janela fixa", "Janela fixa resistente ao fogo (vidro aramado/corta-fogo, marco de aço).",
                Modo.Montantes, new[] { P(TipoFolha.Fixo) },
                ajustes: b => b.Padrao("Resistencia_Fogo", 60).PadraoTexto("Tipo_Vidro", "Resistente ao fogo EI 60").PadraoTexto("Material_Marco", "Aço pintado")
                    .Padrao("Marco_Face", 60).Padrao("Vidro_Espessura", 23))
            .Cobre("Corta-fogo: 30, 60 e 90 minutos (vidro aramado ou resistente ao fogo)", "Aramado e resistente ao fogo").Construir();
        // 2.2 correr
        yield return JanelaPaineis("JAN-COR-2", "Vetra Janela de Correr 2 Folhas", "Janela de correr horizontal", "Duas folhas de correr.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) })
            .Cobre("2.2 Janela de correr horizontal", "2, 3 e 4 folhas").Construir();
        yield return JanelaPaineis("JAN-COR-3", "Vetra Janela de Correr 3 Folhas", "Janela de correr horizontal", "Três folhas de correr em três trilhos.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 2), P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) })
            .Cobre("2, 3 e 4 folhas").Construir();
        yield return JanelaPaineis("JAN-COR-4", "Vetra Janela de Correr 4 Folhas", "Janela de correr horizontal", "Quatro folhas (duas centrais de correr).", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0), P(TipoFolha.Correr, trilho: 0), P(TipoFolha.Correr, trilho: 1) })
            .Cobre("2, 3 e 4 folhas").Construir();
        yield return JanelaPaineis("JAN-COR-2F", "Vetra Janela de Correr 2 Folhas com Fixo", "Janela de correr horizontal",
                "Duas folhas de correr e um painel fixo.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 0), P(TipoFolha.Correr, trilho: 1), new Painel(TipoFolha.Fixo, Trilho: 2, Simbolo: TipoFolha.Fixo) })
            .Cobre("2 folhas com parte fixa").Construir();
        yield return JanelaPaineis("JAN-COR-PER", "Vetra Janela de Correr com Persiana", "Janela de correr horizontal",
                "Janela de correr com caixa de persiana de enrolar integrada.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) }, persiana: true)
            .Cobre("Com caixa de persiana integrada", "Persiana e brise").Construir();
        yield return JanelaPaineis("JAN-VTR-COR", "Vetra Vitrô de Correr", "Janela basculante horizontal e vitrô", "Vitrô de correr com duas folhas pequenas.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) },
                ajustes: b => b.Padrao("Largura", 800).Padrao("Altura", 500).Padrao("Peitoril", 1600))
            .Cobre("Vitrô de correr").Construir();
        // 2.3 guilhotina
        yield return JanelaPaineis("JAN-GUI-1", "Vetra Janela Guilhotina Simples", "Janela de correr vertical (guilhotina)",
                "Guilhotina com folha inferior móvel e superior fixa.", Modo.Guilhotina, new[] { P(TipoFolha.Guilhotina), new Painel(TipoFolha.Fixo, Simbolo: TipoFolha.Fixo) })
            .Cobre("2.3 Janela de correr vertical (guilhotina)", "Simples").Construir();
        yield return JanelaPaineis("JAN-GUI-2", "Vetra Janela Guilhotina Dupla", "Janela de correr vertical (guilhotina)",
                "Guilhotina com as duas folhas móveis (double-hung).", Modo.Guilhotina, new[] { P(TipoFolha.Guilhotina), P(TipoFolha.Guilhotina) })
            .Cobre("Dupla (double-hung)").Construir();
        yield return JanelaPaineis("JAN-GUI-CP", "Vetra Janela Guilhotina com Contrapeso", "Janela de correr vertical (guilhotina)",
                "Guilhotina dupla com caixas de contrapeso nas laterais do marco.", Modo.Guilhotina, new[] { P(TipoFolha.Guilhotina), P(TipoFolha.Guilhotina) },
                ajustes: b => b.Padrao("Marco_Face", 80).Texto("Contrapeso", "Contrapesos nas laterais do marco"))
            .Cobre("Com contrapeso").Construir();
        // 2.4 giro
        yield return JanelaPaineis("JAN-GIR-1", "Vetra Janela de Giro 1 Folha", "Janela de giro (casement)", "Janela de abrir de uma folha.", Modo.Montantes,
                new[] { P(TipoFolha.Giro) }, ajustes: b => b.Padrao("Largura", 700))
            .Cobre("2.4 Janela de giro (casement)", "1 folha, abre para dentro ou para fora, direita ou esquerda", "Com bandeira", "Bandeira fixa e basculante")
            .Construir();
        yield return JanelaPaineis("JAN-GIR-2", "Vetra Janela de Giro 2 Folhas", "Janela de giro (casement)", "Janela de abrir de duas folhas.", Modo.Montantes,
                new[] { P(TipoFolha.Giro, Dobradica.Esquerda), P(TipoFolha.Giro, Dobradica.Direita) })
            .Cobre("2 folhas").Construir();
        // 2.5 maxim-ar
        yield return JanelaPaineis("JAN-MAX-1", "Vetra Janela Maxim-Ar", "Janela maxim-ar (projetante superior)", "Maxim-ar de uma folha.", Modo.Montantes,
                new[] { P(TipoFolha.MaximAr) }, ajustes: b => b.Padrao("Largura", 800).Padrao("Altura", 600).Padrao("Peitoril", 1500))
            .Cobre("2.5 Janela maxim-ar (projetante superior)", "Simples", "Com bandeira").Construir();
        yield return JanelaPaineis("JAN-MAX-2", "Vetra Janela Maxim-Ar 2 Folhas", "Janela maxim-ar (projetante superior)", "Maxim-ar de duas folhas lado a lado.",
                Modo.Montantes, new[] { P(TipoFolha.MaximAr), P(TipoFolha.MaximAr) }, ajustes: b => b.Padrao("Altura", 800))
            .Cobre("2 folhas").Construir();
        // 2.6 basculante
        yield return JanelaPaineis("JAN-BAS", "Vetra Janela Basculante", "Janela basculante inferior (hopper)", "Basculante com abertura pela base.", Modo.Montantes,
                new[] { P(TipoFolha.Basculante) }, ajustes: b => b.Padrao("Largura", 800).Padrao("Altura", 600).Padrao("Peitoril", 1500))
            .Cobre("2.6 Janela basculante inferior (hopper)", "Simples", "Com divisões").Construir();
        yield return Vitro("JAN-VTR", "Vetra Vitrô Basculante").Cobre("2.7 Janela basculante horizontal e vitrô").Construir();
        // 2.8 pivotante
        yield return JanelaPaineis("JAN-PIV-H", "Vetra Janela Pivotante Horizontal", "Janela pivotante", "Folha com pivô horizontal (central ou excêntrico).",
                Modo.Montantes, new[] { P(TipoFolha.PivoHorizontal) }, ajustes: b => b.Texto("Eixo_Pivo", "Central"))
            .Cobre("2.8 Janela pivotante", "Pivô horizontal", "Pivô central", "Pivô excêntrico").Construir();
        yield return JanelaPaineis("JAN-PIV-V", "Vetra Janela Pivotante Vertical", "Janela pivotante", "Folha com pivô vertical (central ou excêntrico).",
                Modo.Montantes, new[] { P(TipoFolha.PivoVertical) }, ajustes: b => b.Texto("Eixo_Pivo", "Central").Padrao("Altura", 1500))
            .Cobre("Pivô vertical").Construir();
        // 2.9 oscilo-batente
        yield return JanelaPaineis("JAN-OSC-1", "Vetra Janela Oscilo-Batente 1 Folha", "Janela oscilo-batente (tilt-and-turn)", "Folha com abertura de giro e basculante.",
                Modo.Montantes, new[] { P(TipoFolha.OsciloBatente) }, ajustes: b => b.Padrao("Largura", 800).PadraoTexto("Material_Marco", "PVC branco")
                    .PadraoTexto("Material_Folha", "PVC branco").Padrao("Marco_Prof", 70).Padrao("Folha_Prof", 56).Padrao("Vidro_Espessura", 24))
            .Cobre("2.9 Janela oscilo-batente (tilt-and-turn)", "1 folha", "Reversível (tilt-and-turn, ver 2.9)").Construir();
        yield return JanelaPaineis("JAN-OSC-2", "Vetra Janela Oscilo-Batente 2 Folhas", "Janela oscilo-batente (tilt-and-turn)", "Duas folhas oscilo-batentes.",
                Modo.Montantes, new[] { P(TipoFolha.OsciloBatente, Dobradica.Esquerda), P(TipoFolha.Giro, Dobradica.Direita) },
                ajustes: b => b.PadraoTexto("Material_Marco", "PVC branco").PadraoTexto("Material_Folha", "PVC branco").Padrao("Marco_Prof", 70)
                    .Padrao("Folha_Prof", 56).Padrao("Vidro_Espessura", 24))
            .Cobre("2 folhas").Construir();
        // 2.10 veneziana
        yield return JanelaPaineis("JAN-VEN-FIX", "Vetra Veneziana de Lâminas Fixas", "Veneziana e brise", "Painel de lâminas fixas (ventilação permanente).",
                Modo.Montantes, new[] { P(TipoFolha.Veneziana) }, ajustes: b => b.Padrao("Laminas", 12))
            .Cobre("2.10 Veneziana e brise", "Lâminas fixas").Construir();
        yield return JanelaPaineis("JAN-VEN-MOV", "Vetra Veneziana de Lâminas Móveis", "Veneziana e brise", "Lâminas orientáveis (brise); ângulo informado em parâmetro.",
                Modo.Montantes, new[] { P(TipoFolha.Veneziana) }, ajustes: b => b.Padrao("Laminas", 12).Angulo("Angulo_Laminas", 45, "Inclinação das lâminas."))
            .Cobre("Lâminas móveis (orientáveis)").Construir();
        yield return JanelaPaineis("JAN-VEN-COR", "Vetra Janela Veneziana de Correr", "Veneziana e brise",
                "Duas folhas de vidro e duas folhas venezianas, todas de correr.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) },
                segundaCamada: new[] { new Painel(TipoFolha.Veneziana, Trilho: 3, Simbolo: TipoFolha.Fixo), new Painel(TipoFolha.Veneziana, Trilho: 2, Simbolo: TipoFolha.Fixo) })
            .Cobre("Veneziana de correr").Construir();
        // 2.11 canto
        yield return JanelaCanto("JAN-CAN-L2", "Vetra Janela de Canto em L", "Janela de canto com duas alas fixas em L.", Canto.L2)
            .Cobre("2.11 Janela de canto", "2 painéis em L").Construir();
        yield return JanelaCanto("JAN-CAN-3", "Vetra Janela de Canto 3 Painéis", "Janela de canto com dois painéis na ala principal e um na ala perpendicular.", Canto.Tres)
            .Cobre("3 painéis").Construir();
        yield return JanelaCanto("JAN-CAN-COL", "Vetra Janela de Canto com Coluna", "Janela de canto com pilar de canto.", Canto.Coluna)
            .Cobre("Com coluna de canto").Construir();
        // 2.12 piso a teto
        yield return JanelaPaineis("JAN-PT-FIX", "Vetra Janela Piso a Teto Fixa", "Janela de piso a teto", "Pano de vidro fixo de piso a teto.", Modo.Montantes,
                new[] { P(TipoFolha.Fixo) }, ajustes: PisoTeto)
            .Cobre("2.12 Janela de piso a teto", "Fixa").Construir();
        yield return JanelaPaineis("JAN-PT-GIR", "Vetra Janela Piso a Teto de Giro", "Janela de piso a teto", "Piso a teto com duas folhas de giro.", Modo.Montantes,
                new[] { P(TipoFolha.Giro, Dobradica.Esquerda), P(TipoFolha.Giro, Dobradica.Direita) }, ajustes: PisoTeto)
            .Cobre("De giro", "Guarda-corpo de vidro (balcão francês)").Construir();
        yield return JanelaPaineis("JAN-PT-COR", "Vetra Janela Piso a Teto de Correr", "Janela de piso a teto", "Piso a teto com duas folhas de correr.", Modo.Correr,
                new[] { P(TipoFolha.Correr, trilho: 1), P(TipoFolha.Correr, trilho: 0) }, ajustes: PisoTeto)
            .Cobre("De correr").Construir();
        // 2.13 formas especiais
        yield return JanelaForma("JAN-ARC", "Vetra Janela Arco Pleno", "Janela fixa com arco semicircular.", Forma.ArcoPleno)
            .Cobre("2.13 Formas especiais", "Arco (semicircular)").Construir();
        yield return JanelaForma("JAN-ARC-G", "Vetra Janela Arco Pleno com Folhas", "Arco semicircular fixo com duas folhas de giro abaixo.", Forma.ArcoPlenoFolhas)
            .Cobre("Arco (semicircular)").Construir();
        yield return JanelaForma("JAN-ARA", "Vetra Janela Arco Abatido", "Janela com arco abatido (segmento de círculo).", Forma.ArcoAbatido)
            .Cobre("Arco abatido").Construir();
        yield return JanelaForma("JAN-RED", "Vetra Janela Redonda", "Janela circular (óculo).", Forma.Redonda)
            .Cobre("Redonda (circular)").Construir();
        yield return JanelaForma("JAN-OVA-H", "Vetra Janela Oval Horizontal", "Janela oval (oblonga) horizontal.", Forma.OvalHorizontal)
            .Cobre("Oval").Construir();
        yield return JanelaForma("JAN-OVA-V", "Vetra Janela Oval Vertical", "Janela oval (oblonga) vertical.", Forma.OvalVertical)
            .Cobre("Oval").Construir();
        yield return JanelaForma("JAN-TRP", "Vetra Janela Trapezoidal", "Janela trapezoidal (topo inclinado).", Forma.Trapezio)
            .Cobre("Trapezoidal").Construir();
        yield return JanelaForma("JAN-TRI", "Vetra Janela Triangular", "Janela triangular isósceles.", Forma.Triangulo)
            .Cobre("Triangular").Construir();
        yield return JanelaForma("JAN-OGI", "Vetra Janela Ogiva", "Janela em arco ogival (gótico).", Forma.Ogiva)
            .Cobre("Ogiva").Construir();
        yield return JanelaForma("JAN-MLU", "Vetra Janela Meia-Lua", "Janela semicircular (meia-lua).", Forma.MeiaLua)
            .Cobre("Meia-lua").Construir();
        yield return JanelaForma("JAN-SEX", "Vetra Janela Sextavada", "Janela hexagonal regular.", Forma.Sextavada)
            .Cobre("Sextavada").Construir();
        // 2.14 segurança
        yield return JanelaPaineis("JAN-SEG-AV", "Vetra Janela Antivandalismo", "Janelas de segurança", "Vidro laminado espesso e grade de proteção.", Modo.Montantes,
                new[] { P(TipoFolha.Fixo) }, ajustes: b => b.Padrao("Vidro_Espessura", 20).Padrao("Grade", 1).PadraoTexto("Tipo_Vidro", "Laminado 10+10")
                    .PadraoTexto("Classe_Seguranca", "Antivandalismo P5A"))
            .Cobre("2.14 Janelas de segurança", "Antivandalismo").Construir();
        yield return JanelaPaineis("JAN-SEG-BLI", "Vetra Janela Blindada", "Janelas de segurança", "Marco e folha reforçados com vidro blindado.", Modo.Montantes,
                new[] { P(TipoFolha.Giro) }, ajustes: b => b.Padrao("Marco_Prof", 150).Padrao("Folha_Prof", 70).Padrao("Vidro_Espessura", 40).Padrao("Marco_Face", 70)
                    .PadraoTexto("Material_Marco", "Aço").PadraoTexto("Material_Folha", "Aço").PadraoTexto("Tipo_Vidro", "Blindado nível III-A")
                    .PadraoTexto("Classe_Seguranca", "Blindada III-A"))
            .Cobre("Blindada").Construir();
        yield return JanelaPaineis("JAN-SEG-GRA", "Vetra Janela com Grade", "Janelas de segurança", "Janela de giro com grade de proteção externa.", Modo.Montantes,
                new[] { P(TipoFolha.Giro, Dobradica.Esquerda), P(TipoFolha.Giro, Dobradica.Direita) }, ajustes: b => b.Padrao("Grade", 1))
            .Cobre("Com grade de proteção").Construir();
        yield return JanelaPaineis("JAN-SEG-AE", "Vetra Janela Antiefração", "Janelas de segurança", "Janela com vidro laminado e sensor de quebra/abertura.",
                Modo.Montantes, new[] { P(TipoFolha.Giro) }, ajustes: Antiefracao)
            .Cobre("Antiefração (sensor de quebra)").Construir();
    }

    private static void PisoTeto(ReceitaBuilder b) =>
        b.Padrao("Altura", 2600).Padrao("Peitoril", 0).Padrao("Peitoril_Externo", 0).Padrao("Largura", 1800).Padrao("Vidro_Espessura", 10);

    private static void Antiefracao(ReceitaBuilder b)
    {
        b.SimNao("Sensor", true, "Sensor de abertura/quebra de vidro.")
         .Comprimento("Sensor_Largura", 60, grupo: GrupoParametro.Construcao)
         .PadraoTexto("Tipo_Vidro", "Laminado 6+6").PadraoTexto("Classe_Seguranca", "RC2");
        var xe = b.X("-Largura / 2");
        var ya = b.Y("-Marco_Prof / 2");
        var z = b.Z("Altura / 2");
        b.Caixa("Sensor", Eixo.Y, (b.X(xe, "Marco_Face"), b.X(xe, "Marco_Face + Sensor_Largura / 2")), (b.Y(ya, "-Puxador_Projecao"), ya),
            (z, b.Z(z, "Sensor_Largura")), Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "Sensor", fino: true));
    }
}
