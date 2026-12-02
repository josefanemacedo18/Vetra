using Vetra.Core.Catalogo;
using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Esquadrias;

/// <summary>
/// Converte uma <see cref="GradeEsquadria"/> em receita paramétrica: cada divisória é um plano cotado,
/// medidas fixas viram parâmetros (Medida_N) e as células proporcionais dividem o restante por fórmula.
/// </summary>
public static class ConstrutorGrade
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;
    private const string Y0 = Receita.OrigemY;
    public const double FolgaTrilho = 5;
    public const string IdPersonalizada = "GRD-PERS";

    /// <summary>Quantidade de ripas/lâminas/barras de uma célula, passo entre elas e se correm em X.</summary>
    public static (int N, double Passo, bool EmX) Elementos(GradeEsquadria g, NoGrade c, double largura, double altura)
    {
        int Auto(double medida, double passo) => c.Elementos > 0 ? c.Elementos : Math.Max(1, (int)Math.Round(medida / passo));
        switch (c.Preenchimento)
        {
            case PreenchimentoCelula.RipadoVertical: { var n = Auto(largura, 90); return (n, largura / n, true); }
            case PreenchimentoCelula.RipadoHorizontal: { var n = Auto(altura, 90); return (n, altura / n, false); }
            case PreenchimentoCelula.Veneziana: { var n = Auto(altura, 60); return (n, altura / n, false); }
            case PreenchimentoCelula.Grade: { var n = Auto(largura, 120); return (n, largura / n, true); }
            default: return (0, 0, true);
        }
    }

    public static double LarguraElemento(PreenchimentoCelula p) => p switch
    {
        PreenchimentoCelula.RipadoVertical or PreenchimentoCelula.RipadoHorizontal => 40,
        PreenchimentoCelula.Veneziana => 40,
        PreenchimentoCelula.Grade => 20,
        _ => 0,
    };

    public static ReceitaBuilder Construtor(GradeEsquadria g, string id = IdPersonalizada)
    {
        var (erros, _) = ValidadorGrade.Validar(g);
        if (erros.Count > 0) throw new InvalidDataException("Esquadria inválida:\n- " + string.Join("\n- ", erros));
        return new Montagem(g, id).Montar();
    }

    public static Receita ParaReceita(GradeEsquadria g, string id = IdPersonalizada) => Construtor(g, id).Construir();

    private sealed class Montagem
    {
        private readonly GradeEsquadria _g;
        private readonly ReceitaBuilder _b;
        private readonly bool _porta;
        private readonly bool _cortina;
        private int _medidas;
        private int _materiais;
        private int _celula;
        private string _ya = "", _yb = "", _raizZ0 = "";

        public Montagem(GradeEsquadria g, string id)
        {
            _g = g;
            _porta = g.Tipo == TipoEsquadria.Porta;
            _cortina = g.EmCortina;
            var categoria = g.Tipo switch { TipoEsquadria.Porta => CategoriaVetra.Porta, TipoEsquadria.Janela => CategoriaVetra.Janela, _ => CategoriaVetra.Cortina };
            var modelo = _cortina
                ? (_porta ? ModeloFamilia.PortaCortina : ModeloFamilia.PainelCortina)
                : (_porta ? ModeloFamilia.Porta : ModeloFamilia.Janela);
            var nome = string.IsNullOrWhiteSpace(g.Nome) ? "Vetra Esquadria Personalizada" : g.Nome.Trim();
            _b = new ReceitaBuilder(id, nome, categoria, modelo, id == IdPersonalizada ? "Esquadria personalizada" : "Modelo de grade",
                string.IsNullOrWhiteSpace(g.Descricao) ? Resumo(g) : g.Descricao, substituirAbertura: g.Topo != TopoGrade.Reto && !_cortina);
        }

        private static string Resumo(GradeEsquadria g)
        {
            var c = g.Raiz.Celulas().ToList();
            var tipos = c.GroupBy(x => GradeEsquadria.NomeAbertura(x.Abertura)).Select(x => $"{x.Count()} {x.Key.ToLowerInvariant()}");
            return $"Esquadria criada no Vetra com {c.Count} célula(s): {string.Join(", ", tipos)}.";
        }

        public ReceitaBuilder Montar()
        {
            Parametros();
            var b = _b;
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var zt = b.Z("Altura");
            var xei = b.X(xe, "Marco_Face");
            var xdi = b.X(xd, "-Marco_Face");
            _ya = b.Y("-Marco_Prof / 2");
            _yb = b.Y("Marco_Prof / 2");
            _raizZ0 = _porta ? Z0 : b.Z("Marco_Face");
            var arco = _g.Topo != TopoGrade.Reto;
            var zs = arco ? b.Z("Altura - Flecha") : zt;
            var raizZ1 = arco ? b.Z(zs, "-Montante") : b.Z(zt, "-Marco_Face");
            var estMarco = Est(SubcategoriaVetra.Moldura, "Material_Marco");

            // marco (com ou sem arco; porta sem travessa inferior)
            Contorno? externo = null;
            Contorno? furoArco = null;
            if (arco)
            {
                externo = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zs);
                b.ArcoComBojo(externo, new Vertice(xd, zs), new Vertice(xe, zs), "Raio_Topo", new Vertice(X0, zt));
                externo.Fechar();
                Contorno FuroArco()
                {
                    var a0 = b.X("-Topo_Meia_Corda");
                    var a1 = b.X("Topo_Meia_Corda");
                    var c = Contorno.Em(a0, zs).Linha(a1, zs);
                    b.ArcoComBojo(c, new Vertice(a1, zs), new Vertice(a0, zs), "Raio_Topo - Marco_Face", new Vertice(X0, b.Z(zt, "-Marco_Face")));
                    return c.Fechar();
                }
                furoArco = FuroArco();
                if (_porta)
                {
                    var u = Contorno.Em(xe, Z0).Linha(xei, Z0).Linha(xei, raizZ1).Linha(xdi, raizZ1).Linha(xdi, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoComBojo(u, new Vertice(xd, zs), new Vertice(xe, zs), "Raio_Topo", new Vertice(X0, zt));
                    b.Extrusao("Marco", Eixo.Y, _ya, _yb, u.Fechar(), estMarco, FuroArco());
                }
                else
                {
                    var e2 = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoComBojo(e2, new Vertice(xd, zs), new Vertice(xe, zs), "Raio_Topo", new Vertice(X0, zt));
                    b.Extrusao("Marco", Eixo.Y, _ya, _yb, e2.Fechar(), estMarco, Contorno.Retangulo(xei, xdi, _raizZ0, raizZ1), FuroArco());
                }
                Topo(zs, zt, furoArco);
            }
            else if (_porta)
            {
                b.Extrusao("Marco", Eixo.Y, _ya, _yb,
                    Contorno.Poligono((xe, Z0), (xei, Z0), (xei, raizZ1), (xdi, raizZ1), (xdi, Z0), (xd, Z0), (xd, zt), (xe, zt)), estMarco);
            }
            else
            {
                b.AnelXZ("Marco", new RetXZ(xe, xd, Z0, zt), "Marco_Face", _ya, _yb, estMarco);
            }

            No(_g.Raiz, new RetXZ(xei, xdi, _raizZ0, raizZ1), new Contexto(false, 0, 0, 1));

            if (!_cortina)
            {
                if (!_porta)
                    b.Caixa("Peitoril externo", Eixo.X, (b.X(xe, "-Peitoril_Aba"), b.X(xd, "Peitoril_Aba")), (_ya, b.Y(_yb, "Peitoril_Projecao")),
                        (b.Z("-Peitoril_Espessura"), Z0), Est(SubcategoriaVetra.Peitoril, "Material_Peitoril", "Peitoril_Externo"));
                b.Verga(xe, xd, zt, _ya, _yb, _porta ? null : Z0);
                if (externo != null) b.Extrusao("Recorte da parede", Eixo.Y, b.Y("-Corte_Prof / 2"), b.Y("Corte_Prof / 2"), externo, EstiloForma.Corte);
            }

            // metadados
            var ab = _g.Aberturas().ToList();
            var movimento = ab.Any(a => a is AberturaCelula.PortaGiroEsquerda or AberturaCelula.PortaGiroDireita) ? "Giro"
                : ab.Contains(AberturaCelula.PortaPivotante) ? "Pivotante"
                : ab.Contains(AberturaCelula.PortaVaivem) ? "Vaivém"
                : ab.Any(a => a is AberturaCelula.PortaCorrer or AberturaCelula.Correr) ? "Correr"
                : ab.Any(a => a is AberturaCelula.GiroEsquerda or AberturaCelula.GiroDireita) ? "Giro"
                : ab.Contains(AberturaCelula.MaximAr) ? "Maxim-ar"
                : ab.Contains(AberturaCelula.Basculante) ? "Basculante"
                : ab.Contains(AberturaCelula.OsciloBatente) ? "Oscilo-batente"
                : ab.Any(a => a is AberturaCelula.PivoHorizontal or AberturaCelula.PivoVertical) ? "Pivotante"
                : _porta ? "Vão (sem folha)" : "Fixa";
            var folhas = ab.Count(a => GradeEsquadria.EhPorta(a) || GradeEsquadria.EhJanelaMovel(a));
            if (movimento == "Vão (sem folha)" || movimento == "Fixa") folhas = 0;
            b.Meta(movimento, folhas, "personalizada", "grade", "criador de esquadrias");
            b.Usos(_g.Tipo switch
            {
                TipoEsquadria.Porta => new[] { UsosImovel.Residencial, UsosImovel.Comercial, UsosImovel.Corporativo, UsosImovel.Hotelaria, UsosImovel.Institucional },
                TipoEsquadria.Janela => new[] { UsosImovel.Residencial, UsosImovel.Comercial, UsosImovel.Corporativo, UsosImovel.Educacional, UsosImovel.Saude, UsosImovel.Hotelaria },
                _ => new[] { UsosImovel.Corporativo, UsosImovel.Comercial, UsosImovel.Hotelaria, UsosImovel.Residencial },
            });

            // tipos
            if (_cortina) b.Tipo("Padrão");
            else
            {
                b.TipoMedidas();
                foreach (var t in _g.Tamanhos) b.TipoMedidas(("Largura", t.Largura), ("Altura", t.Altura));
            }
            return b;
        }

        // ------------------------------------------------------------------ parâmetros

        private void Parametros()
        {
            var b = _b;
            var g = _g;
            var c = _cortina;
            b.Comprimento("Largura", g.Largura, embutido: Embutido.Largura, coluna: !c, min: 200, max: 12000, instancia: c,
                 descricao: c ? "Largura do painel (definida pela grade da parede cortina)." : "Largura do vão.")
             .Comprimento("Altura", g.Altura, embutido: Embutido.Altura, coluna: !c, min: 200, max: 8000, instancia: c,
                 descricao: c ? "Altura do painel (definida pela grade da parede cortina)." : "Altura do vão.");
            if (!c && !_porta) b.Comprimento("Peitoril", g.Peitoril, embutido: Embutido.Peitoril, min: 0, descricao: "Altura padrão do peitoril ao inserir no projeto.");
            b.Comprimento("Marco_Face", g.Marco, grupo: GrupoParametro.Construcao, min: 10, descricao: "Largura aparente do marco.")
             .Comprimento("Marco_Prof", g.ProfundidadeEfetiva(), grupo: GrupoParametro.Construcao, min: 30, descricao: "Profundidade do marco.")
             .Comprimento("Montante", g.Montante, grupo: GrupoParametro.Construcao, min: 10, descricao: "Montantes e travessas entre células.")
             .Comprimento("Folha_Perfil", g.Perfil, grupo: GrupoParametro.Construcao, min: 10, descricao: "Perfil das folhas que abrem.")
             .Comprimento("Folha_Prof", g.PerfilProfundidade, grupo: GrupoParametro.Construcao, min: 10)
             .Comprimento("Folha_Espessura", g.FolhaPortaEspessura, grupo: GrupoParametro.Construcao, min: 10, descricao: "Espessura das folhas de porta.")
             .Comprimento("Montante_Folha", 100, grupo: GrupoParametro.Construcao, descricao: "Quadro das folhas de porta com vidro, veneziana, treliça ou grade.")
             .Comprimento("Transpasse", g.Transpasse, grupo: GrupoParametro.Construcao, min: 0, descricao: "Sobreposição entre folhas de correr.")
             .Comprimento("Folga", 3, grupo: GrupoParametro.Construcao, min: 1)
             .Comprimento("Folga_Piso", 10, grupo: GrupoParametro.Construcao, min: 1)
             .Comprimento("Folga_Trilho", FolgaTrilho, grupo: GrupoParametro.Construcao)
             .Comprimento("Vidro_Espessura", 8, grupo: GrupoParametro.Construcao, min: 3)
             .Comprimento("Painel_Espessura", 20, grupo: GrupoParametro.Construcao, min: 3)
             .Comprimento("Barra_Largura", 20, grupo: GrupoParametro.Construcao, descricao: "Pinázios, treliça, grade e raios do leque.")
             .Comprimento("Pinazio_Prof", 20, grupo: GrupoParametro.Construcao, descricao: "Profundidade de pinázios e raios.")
             .Comprimento("Ripa_Largura", LarguraElemento(PreenchimentoCelula.RipadoVertical), grupo: GrupoParametro.Construcao)
             .Comprimento("Ripa_Profundidade", 20, grupo: GrupoParametro.Construcao, descricao: "Profundidade de ripas, lâminas, treliça e grade.")
             .Comprimento("Ripa_Relevo", 10, grupo: GrupoParametro.Construcao, descricao: "Relevo das ripas sobre folhas de porta.")
             .Comprimento("Lamina_Largura", LarguraElemento(PreenchimentoCelula.Veneziana), grupo: GrupoParametro.Construcao, descricao: "Altura das lâminas da veneziana.")
             .Comprimento("Almofada_Margem", 100, grupo: GrupoParametro.Construcao)
             .Comprimento("Almofada_Espessura", 8, grupo: GrupoParametro.Construcao)
             .SimNao("Fechos", true, "Puxadores e fechos.")
             .Comprimento("Puxador_Comprimento", 120, grupo: GrupoParametro.Construcao)
             .Comprimento("Puxador_Secao", 20, grupo: GrupoParametro.Construcao)
             .Comprimento("Puxador_Projecao", 50, grupo: GrupoParametro.Construcao)
             .Comprimento("Puxador_Recuo", 60, grupo: GrupoParametro.Construcao)
             .Comprimento("Macaneta_Altura", 1000, grupo: GrupoParametro.Construcao)
             .Comprimento("Dobradica_Largura", 30, grupo: GrupoParametro.Construcao)
             .Comprimento("Dobradica_Altura", 100, grupo: GrupoParametro.Construcao)
             .Comprimento("Dobradica_Projecao", 10, grupo: GrupoParametro.Construcao);
            if (_g.Aberturas().Contains(AberturaCelula.PortaPivotante))
                b.Comprimento("Pivo_Distancia", 150, grupo: GrupoParametro.Construcao, descricao: "Distância do pivô à borda da folha.");
            if (g.Topo != TopoGrade.Reto)
            {
                if (g.Topo == TopoGrade.ArcoPleno) b.Comprimento("Flecha", 0, "Largura / 2", GrupoParametro.Construcao, descricao: "Altura do arco (pleno = meia largura).");
                else b.Comprimento("Flecha", g.Flecha, coluna: true, descricao: "Altura do arco.");
                b.Comprimento("Raio_Topo", 0, "(Largura ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Interno)
                 .Comprimento("Topo_Meia_Corda", 0, "sqrt((Raio_Topo - Marco_Face) ^ 2 - (Raio_Topo - Flecha) ^ 2)", GrupoParametro.Interno)
                 .Comprimento("Corte_Prof", 1000, grupo: GrupoParametro.Construcao, descricao: "Profundidade do recorte na parede.");
            }
            if (!c)
            {
                if (!_porta)
                    b.SimNao("Peitoril_Externo", true, "Pingadeira/peitoril externo.")
                     .Comprimento("Peitoril_Projecao", 100, grupo: GrupoParametro.Construcao)
                     .Comprimento("Peitoril_Espessura", 20, grupo: GrupoParametro.Construcao)
                     .Comprimento("Peitoril_Aba", 20, grupo: GrupoParametro.Construcao)
                     .Material("Material_Peitoril", "Granito");
                b.ParametrosVerga(false, false);
            }
            b.Material("Material_Marco", g.MaterialMarco, instancia: c)
             .Material("Material_Folha", g.MaterialFolha, instancia: c)
             .Material("Material_Vidro", g.MaterialVidro, instancia: c)
             .Material("Material_Painel", g.MaterialPainel, instancia: c)
             .Material("Material_Ripas", g.MaterialRipas, instancia: c)
             .Material("Material_Grade", "Aço pintado", instancia: c)
             .Material("Material_Ferragem", "Aço inox", instancia: c)
             .Numero("Transmitancia_U", 0, "Transmitância térmica W/(m²·K).")
             .Inteiro("Isolamento_Acustico_Rw", 0, 0, 80, "Índice de redução sonora Rw (dB).", grupo: GrupoParametro.Dados)
             .Inteiro("Resistencia_Fogo", 0, 0, 240, "Resistência ao fogo em minutos.", grupo: GrupoParametro.Dados)
             .Texto("Tipo_Vidro", "Incolor 8 mm", "Simples, duplo, laminado, temperado, canelado, fosco...")
             .Texto("Uso", _porta ? "Externa" : "Externa")
             .Texto("Fabricante", "").Texto("Modelo", "");
            if (c) b.Texto(Cortina.ParametroPainelOriginal, "", "Tipo do painel substituído (usado por Vetra › Restaurar painel).", instancia: true);
            b.DadosBim(_g.Tipo switch { TipoEsquadria.Porta => Comuns.OmniPortas, TipoEsquadria.Janela => Comuns.OmniJanelas, _ => "" },
                _porta ? Comuns.UniPortasExternas : Comuns.UniJanelasExternas);
        }

        private string Material(NoGrade c, string padrao)
        {
            if (string.IsNullOrWhiteSpace(c.Material)) return padrao;
            var nome = $"Material_Celula_{++_materiais}";
            _b.Material(nome, c.Material!.Trim(), $"Material próprio da célula ({c.Material}).", _cortina);
            return nome;
        }

        // ------------------------------------------------------------------ árvore

        private readonly record struct Contexto(bool EmCorrer, int Trilho, int Indice, int Total);

        private string Plano(bool emX, string basePlano, string desl) => emX ? _b.X(basePlano, desl) : _b.Z(basePlano, desl);

        private void No(NoGrade no, RetXZ r, Contexto ctx)
        {
            if (no.EhCelula)
            {
                Celula(no, r, ctx);
                return;
            }
            var b = _b;
            var colunas = no.Divisao == DivisaoGrade.Colunas;
            var correr = no.Correr && colunas;
            var (p0, p1) = colunas ? (r.X0, r.X1) : (r.Z0, r.Z1);
            var n = no.Filhos.Count;
            var d = b.Dist(p0, p1);
            var nomesFixos = new List<string>();
            var medidaDe = new Dictionary<int, string>();
            for (var k = 0; k < n; k++)
            {
                var f = no.Filhos[k];
                if (f.Medida == null) continue;
                var nome = $"Medida_{++_medidas}";
                var rot = string.IsNullOrWhiteSpace(f.Rotulo) ? $"célula {k + 1}" : f.Rotulo;
                b.Comprimento(nome, f.Medida.Value, coluna: !_cortina, descricao: $"{(colunas ? "Largura" : "Altura")} fixa de {rot}.");
                nomesFixos.Add(nome);
                medidaDe[k] = nome;
            }
            var pesos = no.Filhos.Where(f => f.Medida == null).Sum(f => Math.Max(1, f.Peso));
            var vao = correr ? $"-({n - 1} * Transpasse)" : $"{n - 1} * Montante";
            var fixos = nomesFixos.Count == 0 ? "0" : string.Join(" + ", nomesFixos);
            var resto = Canonica($"({d}) - ({vao}) - ({fixos})");
            var inicio = p0;
            for (var k = 0; k < n; k++)
            {
                var f = no.Filhos[k];
                var tamanho = medidaDe.TryGetValue(k, out var m) ? m : Canonica($"({resto}) * {Math.Max(1, f.Peso)} / {pesos}");
                var fim = k == n - 1 ? p1 : Plano(colunas, inicio, tamanho);
                var rf = colunas ? new RetXZ(inicio, fim, r.Z0, r.Z1) : new RetXZ(r.X0, r.X1, inicio, fim);
                No(f, rf, correr ? new Contexto(true, k % 2, k, n) : ctx with { EmCorrer = false });
                if (k == n - 1) break;
                if (correr)
                {
                    inicio = Plano(colunas, fim, "-Transpasse");
                }
                else
                {
                    var prox = Plano(colunas, fim, "Montante");
                    var est = Est(SubcategoriaVetra.Moldura, "Material_Marco");
                    if (colunas) b.Caixa("Montante", Eixo.Y, (fim, prox), (_ya, _yb), (r.Z0, r.Z1), est);
                    else b.Caixa("Travessa", Eixo.Y, (r.X0, r.X1), (_ya, _yb), (fim, prox), est);
                    inicio = prox;
                }
            }
        }

        private void Celula(NoGrade c, RetXZ r, Contexto ctx)
        {
            var b = _b;
            var nome = $"Célula {++_celula}";
            var a = c.Abertura;
            var portaFolha = GradeEsquadria.EhPorta(a);
            if (_porta && r.Z0 == _raizZ0 && !portaFolha && a != AberturaCelula.Passagem)
            {
                // células que não são folha de porta, junto ao piso, ganham uma travessa inferior
                var zr = b.Z(r.Z0, "Montante");
                b.Caixa($"{nome} travessa inferior", Eixo.Y, (r.X0, r.X1), (_ya, _yb), (r.Z0, zr), Est(SubcategoriaVetra.Moldura, "Material_Marco"));
                r = r with { Z0 = zr };
            }
            switch (a)
            {
                case AberturaCelula.Passagem:
                    return;
                case AberturaCelula.Fixo when !ctx.EmCorrer:
                    Preencher(nome, r, Y0, c, false);
                    return;
                case AberturaCelula.Fixo when _porta:
                case AberturaCelula.PortaGiroEsquerda:
                case AberturaCelula.PortaGiroDireita:
                case AberturaCelula.PortaVaivem:
                case AberturaCelula.PortaPivotante:
                case AberturaCelula.PortaCorrer:
                    if (_porta && (portaFolha || ctx.EmCorrer)) { FolhaPorta(nome, c, r, ctx); return; }
                    Preencher(nome, r, Y0, c, false);
                    return;
                default:
                    FolhaJanela(nome, c, r, ctx);
                    return;
            }
        }

        // ------------------------------------------------------------------ folhas de janela

        private void FolhaJanela(string nome, NoGrade c, RetXZ r, Contexto ctx)
        {
            var b = _b;
            var (tipo, dob) = c.Abertura switch
            {
                AberturaCelula.GiroEsquerda => (TipoFolha.Giro, Dobradica.Esquerda),
                AberturaCelula.GiroDireita => (TipoFolha.Giro, Dobradica.Direita),
                AberturaCelula.MaximAr => (TipoFolha.MaximAr, Dobradica.Esquerda),
                AberturaCelula.Basculante => (TipoFolha.Basculante, Dobradica.Esquerda),
                AberturaCelula.PivoHorizontal => (TipoFolha.PivoHorizontal, Dobradica.Esquerda),
                AberturaCelula.PivoVertical => (TipoFolha.PivoVertical, Dobradica.Esquerda),
                AberturaCelula.OsciloBatente => (TipoFolha.OsciloBatente, Dobradica.Esquerda),
                AberturaCelula.Correr => (TipoFolha.Correr, ctx.Indice < ctx.Total / 2.0 ? Dobradica.Direita : Dobradica.Esquerda),
                _ => (TipoFolha.Fixo, Dobradica.Esquerda),
            };
            var rs = ctx.EmCorrer ? r : Interno(b, r, "Folga");
            var y0 = ctx.EmCorrer
                ? b.Y(_ya, Canonica($"Folga_Trilho + {ctx.Trilho} * (Folha_Prof + Folga_Trilho)"))
                : b.Y(_ya, "(Marco_Prof - Folha_Prof) / 2");
            var y1 = b.Y(y0, "Folha_Prof");
            var ri = b.AnelXZ(nome + " folha", rs, "Folha_Perfil", y0, y1, Est(SubcategoriaVetra.Folha, "Material_Folha"));
            Preencher(nome, ri, b.Y(y0, "Folha_Prof / 2"), c, false);
            if (tipo != TipoFolha.Fixo)
            {
                Janelas.Fecho(b, nome, rs, y0, tipo == TipoFolha.Correr ? TipoFolha.Correr : tipo, dob, null);
                b.SimboloAbertura($"Abertura {nome}", rs, tipo, dob, null);
            }
        }

        // ------------------------------------------------------------------ folhas de porta

        private void FolhaPorta(string nome, NoGrade c, RetXZ r, Contexto ctx)
        {
            var giro = !ctx.EmCorrer && c.Abertura is AberturaCelula.PortaGiroEsquerda or AberturaCelula.PortaGiroDireita;
            if (!giro)
            {
                FolhaPortaDetalhada(nome, c, r, ctx);
                return;
            }
            // folha de giro: detalhada quando fechada; aberta no ângulo "Abertura" (parâmetro de instância)
            AberturaFolha.Garantir(_b);
            (RetXZ Folha, string Y0) f;
            using (_b.SomenteSe(AberturaFolha.Fechada)) f = FolhaPortaDetalhada(nome, c, r, ctx);
            var (xh, xt) = c.Abertura == AberturaCelula.PortaGiroDireita ? (f.Folha.X1, f.Folha.X0) : (f.Folha.X0, f.Folha.X1);
            var mat = Material(c, c.Preenchimento == PreenchimentoCelula.Vidro ? "Material_Vidro" : "Material_Folha");
            AberturaFolha.FolhaAberta(_b, nome + " aberta", xh, xt, f.Y0, "Folha_Espessura", true, f.Folha.Z0, f.Folha.Z1, mat, null);
        }

        private (RetXZ Folha, string Y0) FolhaPortaDetalhada(string nome, NoGrade c, RetXZ r, Contexto ctx)
        {
            var b = _b;
            var a = c.Abertura;
            var correr = ctx.EmCorrer;
            var x0 = correr ? r.X0 : b.X(r.X0, "Folga");
            var x1 = correr ? r.X1 : b.X(r.X1, "-Folga");
            var folha = new RetXZ(x0, x1, b.Z("Folga_Piso"), b.Z(r.Z1, "-Folga"));
            var y0 = correr
                ? b.Y(_ya, Canonica($"Folga_Trilho + {ctx.Trilho} * (Folha_Espessura + Folga_Trilho)"))
                : b.Y(_ya, "(Marco_Prof - Folha_Espessura) / 2");
            var y1 = b.Y(y0, "Folha_Espessura");
            var yc = b.Y(y0, "Folha_Espessura / 2");
            var oculta = !correr;
            var mat = Material(c, c.Preenchimento == PreenchimentoCelula.Vidro ? "Material_Vidro" : "Material_Folha");
            var estFolha = Est(SubcategoriaVetra.Folha, "Material_Folha", null, oculta);
            switch (c.Preenchimento)
            {
                case PreenchimentoCelula.Cego:
                    b.CaixaXZ(nome + " folha", folha, y0, y1, Est(SubcategoriaVetra.Folha, mat, null, oculta));
                    break;
                case PreenchimentoCelula.Almofadado:
                {
                    b.CaixaXZ(nome + " folha", folha, y0, y1, Est(SubcategoriaVetra.Folha, mat, null, oculta));
                    Almofadas(nome, folha, y0, y1, c, mat, SubcategoriaVetra.Folha, oculta, linhasPadrao: 2);
                    break;
                }
                case PreenchimentoCelula.RipadoVertical:
                case PreenchimentoCelula.RipadoHorizontal:
                {
                    b.CaixaXZ(nome + " folha", folha, y0, y1, estFolha);
                    var matR = Material(c, "Material_Ripas");
                    var (n, _, emX) = Elementos(_g, c, NumeroLargura(folha), NumeroAltura(folha));
                    foreach (var (ya, yb) in new[] { (b.Y(y0, "-Ripa_Relevo"), y0), (y1, b.Y(y1, "Ripa_Relevo")) })
                        Distribuir(nome + " ripa", folha, ya, yb, n, emX, "Ripa_Largura", matR, SubcategoriaVetra.Folha, oculta);
                    break;
                }
                default:
                {
                    var ri = b.AnelXZ(nome + " quadro", folha, "Montante_Folha", y0, y1, estFolha);
                    Preencher(nome, ri, yc, c, oculta);
                    break;
                }
            }
            FerragensPorta(nome, a, folha, y0, y1, ctx);
            return (folha, y0);
        }

        private double NumeroLargura(RetXZ r) => Math.Abs(_b.AvaliarPadrao().Comprimento(_b.Dist(r.X0, r.X1)));
        private double NumeroAltura(RetXZ r) => Math.Abs(_b.AvaliarPadrao().Comprimento(_b.Dist(r.Z0, r.Z1)));

        private void FerragensPorta(string nome, AberturaCelula a, RetXZ f, string y0, string y1, Contexto ctx)
        {
            var b = _b;
            var oculta = !ctx.EmCorrer;
            var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Fechos", oculta, true);
            var dob = a == AberturaCelula.PortaGiroDireita ? Dobradica.Direita : Dobradica.Esquerda;
            if (a == AberturaCelula.PortaCorrer) dob = ctx.Indice < ctx.Total / 2.0 ? Dobradica.Esquerda : Dobradica.Direita;
            if (a != AberturaCelula.PortaVaivem && a != AberturaCelula.Fixo)
            {
                // maçanetas/puxadores no lado oposto à dobradiça, a 60 mm da borda
                Ferragens.GarantirParametros(b);
                var (xl, dentro) = dob == Dobradica.Esquerda ? (f.X1, -1) : (f.X0, 1);
                var xe = b.X(xl, Ferragens.Mm(dentro * 60));
                var za = b.Z("Macaneta_Altura");
                Ferragens.Macaneta(b, nome + " maçaneta interna", xe, dentro, za, y0, -1, "Fechos", oculta);
                Ferragens.Macaneta(b, nome + " maçaneta externa", xe, dentro, za, y1, 1, "Fechos", oculta);
            }
            var (xh, xt) = dob == Dobradica.Esquerda ? (f.X0, f.X1) : (f.X1, f.X0);
            var estF = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, true, true);
            switch (a)
            {
                case AberturaCelula.PortaGiroEsquerda:
                case AberturaCelula.PortaGiroDireita:
                {
                    var z1 = b.Z(f.Z0, "300mm");
                    var z3 = b.Z(f.Z1, "-250mm");
                    var k = 0;
                    foreach (var zc in new[] { z1, b.Meio(Eixo.Z, z1, z3), z3 })
                        Ferragens.Dobradica(b, $"{nome} dobradiça {++k}", xh, y0, zc, null, true);
                    b.SimboloGiroPlanta($"Giro {nome}", xh, xt, y0, true, null);
                    b.SimboloAbertura($"Abertura {nome}", f, TipoFolha.Giro, dob, null);
                    break;
                }
                case AberturaCelula.PortaVaivem:
                {
                    var ym = b.Meio(Eixo.Y, y0, y1);
                    b.SimboloGiroPlanta($"Giro {nome} lado A", xh, xt, ym, true, null);
                    b.SimboloGiroPlanta($"Giro {nome} lado B", xh, xt, ym, false, null);
                    b.SimboloAbertura($"Abertura {nome}", f, TipoFolha.Giro, dob, null);
                    b.Caixa($"{nome} pivô de piso", Eixo.Y, (xh, b.X(xh, "Dobradica_Largura")), (y0, y1), (Z0, f.Z0), estF);
                    break;
                }
                case AberturaCelula.PortaPivotante:
                {
                    var xp = b.X(f.X0, "Pivo_Distancia");
                    var ym = b.Meio(Eixo.Y, y0, y1);
                    b.SimboloGiroPlanta($"Giro {nome} lado A", xp, f.X1, ym, true, null);
                    b.SimboloGiroPlanta($"Giro {nome} lado B", xp, f.X0, ym, false, null);
                    b.SimboloAbertura($"Abertura {nome}", f, TipoFolha.PivoVertical, dob, null);
                    var px = (b.X(xp, "-Dobradica_Largura / 2"), b.X(xp, "Dobradica_Largura / 2"));
                    b.Caixa($"{nome} pivô inferior", Eixo.Y, px, (y0, y1), (Z0, f.Z0), estF);
                    break;
                }
                case AberturaCelula.PortaCorrer:
                    b.SimboloAbertura($"Sentido {nome}", f, TipoFolha.Correr, dob == Dobradica.Esquerda ? Dobradica.Direita : Dobradica.Esquerda, null);
                    break;
            }
        }

        // ------------------------------------------------------------------ preenchimentos

        /// <summary>
        /// Almofadas em grade nas duas faces: colunas = divisões verticais + 1, linhas = divisões horizontais + 1
        /// (sem divisões: <paramref name="linhasPadrao"/> linhas). Ex.: porta de 6 almofadas = 1 divisão vertical e 2 horizontais.
        /// </summary>
        private void Almofadas(string nome, RetXZ r, string y0, string y1, NoGrade c, string mat, SubcategoriaVetra sub, bool oculta, int linhasPadrao)
        {
            var b = _b;
            var cols = c.DivisoesV + 1;
            var linhas = c.DivisoesV == 0 && c.DivisoesH == 0 ? linhasPadrao : c.DivisoesH + 1;
            var w = b.Dist(r.X0, r.X1);
            var h = b.Dist(r.Z0, r.Z1);
            string Inicio(string total, int n, int i) => Canonica($"Almofada_Margem + {i} * (({total}) - {n + 1} * Almofada_Margem) / {n} + {i} * Almofada_Margem");
            string Tamanho(string total, int n) => Canonica($"(({total}) - {n + 1} * Almofada_Margem) / {n}");
            var k = 0;
            for (var i = 0; i < cols; i++)
            {
                var xa = b.X(r.X0, Inicio(w, cols, i));
                var xb = b.X(xa, Tamanho(w, cols));
                for (var j = 0; j < linhas; j++)
                {
                    var za = b.Z(r.Z0, Inicio(h, linhas, j));
                    var zb = b.Z(za, Tamanho(h, linhas));
                    foreach (var (ya, yb) in new[] { (b.Y(y0, "-Almofada_Espessura"), y0), (y1, b.Y(y1, "Almofada_Espessura")) })
                        b.Caixa($"{nome} almofada {++k}", Eixo.Y, (xa, xb), (ya, yb), (za, zb), Est(sub, mat, null, oculta));
                }
            }
        }

        private void Preencher(string nome, RetXZ r, string yc, NoGrade c, bool oculta)
        {
            var b = _b;
            var p = c.Preenchimento;
            var meiaProf = "Ripa_Profundidade / 2";
            switch (p)
            {
                case PreenchimentoCelula.Vidro:
                {
                    var mat = Material(c, "Material_Vidro");
                    b.CaixaXZ(nome + " vidro", r, b.Y(yc, "-Vidro_Espessura / 2"), b.Y(yc, "Vidro_Espessura / 2"), Est(SubcategoriaVetra.Vidro, mat, null, oculta));
                    Grelha(nome + " pinázio", r, yc, "Pinazio_Prof / 2", c.DivisoesV, c.DivisoesH, "Material_Folha", oculta);
                    return;
                }
                case PreenchimentoCelula.Cego:
                case PreenchimentoCelula.Almofadado:
                {
                    var mat = Material(c, "Material_Painel");
                    var y0 = b.Y(yc, "-Painel_Espessura / 2");
                    var y1 = b.Y(yc, "Painel_Espessura / 2");
                    b.CaixaXZ(nome + " painel", r, y0, y1, Est(SubcategoriaVetra.Painel, mat, null, oculta));
                    if (p == PreenchimentoCelula.Almofadado) Almofadas(nome, r, y0, y1, c, mat, SubcategoriaVetra.Painel, oculta, linhasPadrao: 1);
                    return;
                }
                case PreenchimentoCelula.Vazio:
                    Fundo(nome, r, yc, c, oculta);
                    return;
            }
            var ya = b.Y(yc, "-" + meiaProf);
            var yb = b.Y(yc, meiaProf);
            var w = NumeroLargura(r);
            var h = NumeroAltura(r);
            var (n, _, emX) = Elementos(_g, c, w, h);
            switch (p)
            {
                case PreenchimentoCelula.RipadoVertical:
                case PreenchimentoCelula.RipadoHorizontal:
                    Distribuir(nome + " ripa", r, ya, yb, n, emX, "Ripa_Largura", Material(c, "Material_Ripas"), SubcategoriaVetra.Painel, oculta);
                    break;
                case PreenchimentoCelula.Veneziana:
                    Distribuir(nome + " lâmina", r, ya, yb, n, false, "Lamina_Largura", Material(c, "Material_Folha"), SubcategoriaVetra.Painel, oculta);
                    break;
                case PreenchimentoCelula.Grade:
                {
                    var mat = Material(c, "Material_Grade");
                    Distribuir(nome + " barra", r, ya, yb, n, true, "Barra_Largura", mat, SubcategoriaVetra.Acessorio, oculta);
                    Grelha(nome + " travessa", r, yc, meiaProf, 0, c.DivisoesH, mat, oculta);
                    break;
                }
                case PreenchimentoCelula.Trelica:
                {
                    var v = c.DivisoesV > 0 || c.DivisoesH > 0 ? c.DivisoesV : 6;
                    var hh = c.DivisoesV > 0 || c.DivisoesH > 0 ? c.DivisoesH : 6;
                    Grelha(nome + " treliça", r, yc, meiaProf, v, hh, Material(c, "Material_Ripas"), oculta);
                    break;
                }
            }
            Fundo(nome, r, yc, c, oculta);
        }

        private void Fundo(string nome, RetXZ r, string yc, NoGrade c, bool oculta)
        {
            var b = _b;
            if (c.Fundo == FundoCelula.Nenhum) return;
            var y1 = b.Y(yc, "-Ripa_Profundidade / 2");
            if (c.Fundo == FundoCelula.Vidro)
                b.CaixaXZ(nome + " vidro de fundo", r, b.Y(y1, "-Vidro_Espessura"), y1, Est(SubcategoriaVetra.Vidro, "Material_Vidro", null, oculta));
            else
                b.CaixaXZ(nome + " painel de fundo", r, b.Y(y1, "-Painel_Espessura"), y1, Est(SubcategoriaVetra.Painel, "Material_Painel", null, oculta));
        }

        /// <summary>Elementos iguais distribuídos no centro de <paramref name="n"/> faixas iguais.</summary>
        private void Distribuir(string nome, RetXZ r, string ya, string yb, int n, bool emX, string largura, string mat, SubcategoriaVetra sub, bool oculta)
        {
            var b = _b;
            var (p0, p1) = emX ? (r.X0, r.X1) : (r.Z0, r.Z1);
            var d = b.Dist(p0, p1);
            for (var i = 0; i < n; i++)
            {
                var a = Plano(emX, p0, Sub(Canonica($"({d}) * {2 * i + 1} / {2 * n}"), Div(largura, "2")));
                var z = Plano(emX, a, largura);
                if (emX) b.Caixa($"{nome} {i + 1}", Eixo.Y, (a, z), (ya, yb), (r.Z0, r.Z1), Est(sub, mat, null, oculta));
                else b.Caixa($"{nome} {i + 1}", Eixo.Y, (r.X0, r.X1), (ya, yb), (a, z), Est(sub, mat, null, oculta));
            }
        }

        /// <summary>Barras em grade (pinázios, treliça, travessas) nas frações i/(n+1).</summary>
        private void Grelha(string nome, RetXZ r, string yc, string meiaProf, int v, int h, string mat, bool oculta)
        {
            var b = _b;
            var ya = b.Y(yc, "-" + meiaProf);
            var yb = b.Y(yc, meiaProf);
            for (var i = 1; i <= v; i++)
            {
                var x = b.Fracao(Eixo.X, r.X0, r.X1, i, v + 1);
                b.Caixa($"{nome} vertical {i}", Eixo.Y, (b.X(x, "-Barra_Largura / 2"), b.X(x, "Barra_Largura / 2")), (ya, yb), (r.Z0, r.Z1),
                    Est(SubcategoriaVetra.Moldura, mat, null, oculta));
            }
            for (var i = 1; i <= h; i++)
            {
                var z = b.Fracao(Eixo.Z, r.Z0, r.Z1, i, h + 1);
                b.Caixa($"{nome} horizontal {i}", Eixo.Y, (r.X0, r.X1), (ya, yb), (b.Z(z, "-Barra_Largura / 2"), b.Z(z, "Barra_Largura / 2")),
                    Est(SubcategoriaVetra.Moldura, mat, null, oculta));
            }
        }

        // ------------------------------------------------------------------ topo em arco

        private static readonly Dictionary<int, (string C, string S)[]> Raios = new()
        {
            [1] = new[] { ("0", "1") },
            [2] = new[] { ("1 / 2", "sqrt(3) / 2"), ("-1 / 2", "sqrt(3) / 2") },
            [3] = new[] { ("sqrt(2) / 2", "sqrt(2) / 2"), ("0", "1"), ("-(sqrt(2) / 2)", "sqrt(2) / 2") },
            [5] = new[] { ("sqrt(3) / 2", "1 / 2"), ("1 / 2", "sqrt(3) / 2"), ("0", "1"), ("-1 / 2", "sqrt(3) / 2"), ("-(sqrt(3) / 2)", "1 / 2") },
        };

        private void Topo(string zs, string zt, Contorno furo)
        {
            var b = _b;
            if (_g.PreenchimentoTopo == PreenchimentoCelula.Cego)
                b.Extrusao("Topo painel", Eixo.Y, b.Y("-Painel_Espessura / 2"), b.Y("Painel_Espessura / 2"), furo, Est(SubcategoriaVetra.Painel, "Material_Painel"));
            else
                b.Extrusao("Topo vidro", Eixo.Y, b.Y("-Vidro_Espessura / 2"), b.Y("Vidro_Espessura / 2"), furo, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
            if (_g.RaiosTopo == 0) return;
            const string ri = "Raio_Topo - Marco_Face";
            var ya = b.Y("-Pinazio_Prof / 2");
            var yb = b.Y("Pinazio_Prof / 2");
            var k = 0;
            foreach (var (c, s) in Raios[_g.RaiosTopo])
            {
                // retângulo do centro (0, zs) até o arco interno, com meia-largura Barra_Largura / 2 na normal (−s, c)
                string X(int alcance, int lado) => b.X(Canonica($"{alcance} * ({ri}) * ({c}) - {lado} * ({s}) * Barra_Largura / 2"));
                string Z(int alcance, int lado) => b.Z(zs, Canonica($"{alcance} * ({ri}) * ({s}) + {lado} * ({c}) * Barra_Largura / 2"));
                b.Extrusao($"Raio do leque {++k}", Eixo.Y, ya, yb,
                    Contorno.Poligono((X(0, -1), Z(0, -1)), (X(1, -1), Z(1, -1)), (X(1, 1), Z(1, 1)), (X(0, 1), Z(0, 1))),
                    Est(SubcategoriaVetra.Moldura, "Material_Marco"));
            }
            _ = zt;
        }
    }
}
