using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Vetra.Core.Expressoes;
using Vetra.Core.Modelo;
using static Vetra.Revit.Motor.Unidades;
using CoreForma = Vetra.Core.Modelo.Forma;
using CoreEixo = Vetra.Core.Modelo.Eixo;

namespace Vetra.Revit.Motor;

/// <summary>
/// Constrói, dentro de um documento de família recém-criado a partir do template, todos os elementos
/// de uma receita: parâmetros, planos de referência cotados e rotulados, formas travadas aos planos,
/// vazios, símbolos 2D e tipos.
/// </summary>
internal sealed class ContextoFamilia
{
    private readonly Document _doc;
    private readonly Receita _r;
    private readonly RegistroGeracao _log;
    private AvaliacaoReceita _aval;

    private View? _planta, _frente, _lado;
    private readonly Dictionary<CoreEixo, Origem> _origens = new();
    private readonly Dictionary<string, (Element Elem, Reference Ref)> _planos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FamilyParameter> _params = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _nomesRevit = new(StringComparer.Ordinal);
    private readonly HashSet<string> _instancia = new(StringComparer.Ordinal);
    private readonly HashSet<string> _relatorio = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FamilyParameter> _internos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ElementId> _materiais = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<ElementId> _preexistentes = new();
    private readonly List<Element> _vazios = new();
    private readonly List<Element> _solidos = new();
    private int _contInterno;

    private sealed record Origem(Element Elem, Reference Ref, double Pos, int Sinal);

    private readonly ConfiguracaoVetra _cfg;
    private readonly ParametrosCompartilhados? _compart;

    public ContextoFamilia(Document doc, Receita r, RegistroGeracao log, ConfiguracaoVetra? cfg = null, ParametrosCompartilhados? compart = null)
    {
        _doc = doc;
        _r = r;
        _log = log;
        _cfg = cfg ?? new ConfiguracaoVetra();
        _compart = compart;
        _aval = AvaliacaoReceita.Avaliar(r, r.Tipos.FirstOrDefault());
    }

    private FamilyManager Fm => _doc.FamilyManager;

    /// <summary>
    /// Executa uma transação; se ela for desfeita, remove dos caches os parâmetros internos e materiais
    /// criados dentro dela (os objetos deixam de existir no documento).
    /// </summary>
    private bool Transacao(string nome, bool desfazerEmErro, Action acao, out ColetorFalhas c)
    {
        var internos = _internos.Keys.ToHashSet();
        var materiais = _materiais.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var faces = _facesTravadas.ToHashSet();
        var contador = _contInterno;
        var ok = ColetorFalhas.Executar(_doc, nome, desfazerEmErro, acao, out c);
        if (!ok)
        {
            foreach (var k in _internos.Keys.Where(k => !internos.Contains(k)).ToList()) _internos.Remove(k);
            foreach (var k in _materiais.Keys.Where(k => !materiais.Contains(k)).ToList()) _materiais.Remove(k);
            _facesTravadas.RemoveWhere(k => !faces.Contains(k));
            _contInterno = contador;
        }
        return ok;
    }

    // =================================================================== preparação

    public void Preparar()
    {
        ColetorFalhas.Executar(_doc, "preparar", false, () =>
        {
            DefinirCategoria();
            foreach (var id in new FilteredElementCollector(_doc).WhereElementIsNotElementType().ToElementIds()) _preexistentes.Add(id);
            ResolverVistas();
            ResolverOrigens();
            if (Fm.CurrentType == null) Fm.NewType(_r.Tipos.FirstOrDefault()?.Nome ?? "Padrão");
        }, out var c);
        foreach (var e in c.Erros) _log.Erro("Preparação: " + e);
    }

    private void DefinirCategoria()
    {
        var bic = (_r.Categoria, _r.Modelo) switch
        {
            (CategoriaVetra.Vao, ModeloFamilia.Porta) => BuiltInCategory.OST_Doors,
            (CategoriaVetra.Vao, ModeloFamilia.Janela) => BuiltInCategory.OST_Windows,
            // vãos desenhados como parede cortina: painel de parede cortina (não é porta nem janela)
            (CategoriaVetra.Vao, ModeloFamilia.PainelCortina) => BuiltInCategory.OST_CurtainWallPanels,
            (CategoriaVetra.Vao, _) => BuiltInCategory.OST_GenericModel,
            (CategoriaVetra.Porta, _) => BuiltInCategory.OST_Doors,
            (CategoriaVetra.Janela, _) => BuiltInCategory.OST_Windows,
            (CategoriaVetra.Claraboia, _) => BuiltInCategory.OST_Windows,
            // famílias carregáveis da categoria Guarda-corpos do Revit são balaústres de um tipo de guarda-corpo e não podem ser
            // colocadas sozinhas; o guarda-corpo Vetra é um modelo genérico baseado em face (aparece no quadro de guarda-corpos)
            (CategoriaVetra.GuardaCorpo, _) => BuiltInCategory.OST_GenericModel,
            _ => BuiltInCategory.OST_CurtainWallPanels,
        };
        var fam = _doc.OwnerFamily;
        if (fam.FamilyCategory?.BuiltInCategory == bic) return;
        try
        {
            fam.FamilyCategory = Category.GetCategory(_doc, bic);
            _log.Info($"Categoria definida: {fam.FamilyCategory.Name}.");
        }
        catch (Exception ex)
        {
            _log.Aviso($"Não foi possível usar a categoria {bic} neste template ({ex.Message}); mantida {fam.FamilyCategory?.Name}.");
        }
    }

    private void ResolverVistas()
    {
        var vistas = new FilteredElementCollector(_doc).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate).ToList();
        _planta = vistas.FirstOrDefault(v => v.ViewType == ViewType.FloorPlan) ?? vistas.FirstOrDefault(v => v.ViewType == ViewType.CeilingPlan);
        var elev = vistas.Where(v => v.ViewType == ViewType.Elevation).ToList();
        _frente = elev.FirstOrDefault(v => Math.Abs(v.ViewDirection.Y) > 0.99);
        _lado = elev.FirstOrDefault(v => Math.Abs(v.ViewDirection.X) > 0.99);
        if (_planta == null) _log.Aviso("Template sem vista de planta.");
        if (_frente == null) _log.Aviso("Template sem elevação frontal.");
        if (_lado == null) _log.Aviso("Template sem elevação lateral.");
    }

    private static double Coord(XYZ p, CoreEixo e) => e switch { CoreEixo.X => p.X, CoreEixo.Y => p.Y, _ => p.Z };

    private static XYZ Versor(CoreEixo e) => e switch { CoreEixo.X => XYZ.BasisX, CoreEixo.Y => XYZ.BasisY, _ => XYZ.BasisZ };

    private IEnumerable<ReferencePlane> PlanosModelo(CoreEixo e) =>
        new FilteredElementCollector(_doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
            .Where(p => Math.Abs(Coord(p.Normal, e)) > 0.999);

    private void ResolverOrigens()
    {
        // X: plano central esquerda/direita; nos painéis de parede cortina ancorados, a borda esquerda do template
        // (o Revit move as bordas conforme a grade da cortina; o centro não acompanha necessariamente)
        if (_r.OrigemXNaBorda && BordasDoPainel() is { } bordas)
        {
            _origens[CoreEixo.X] = new Origem(bordas.Esq, bordas.Esq.GetReference(), Coord(bordas.Esq.BubbleEnd, CoreEixo.X), 1);
            _log.Info("Painel de parede cortina: geometria ancorada nas bordas do template.");
        }
        else
        {
            if (_r.OrigemXNaBorda) _log.Aviso("Bordas do painel não encontradas no template; usando o centro como origem.");
            _origens[CoreEixo.X] = OrigemPlano(CoreEixo.X, 0, 1, "Centro (Esq/Dir)");
        }

        // Y: centro da parede hospedeira (portas/janelas) com +Y voltado para o exterior
        var y = 0.0;
        var sinalY = 1;
        if (_r.Modelo is ModeloFamilia.Porta or ModeloFamilia.Janela or ModeloFamilia.BaseadaEmParede)
        {
            var parede = new FilteredElementCollector(_doc).OfClass(typeof(Wall)).Cast<Wall>().FirstOrDefault();
            if (parede?.Location is LocationCurve lc)
            {
                y = lc.Curve.Evaluate(0.5, true).Y;
                sinalY = parede.Orientation.Y >= 0 ? 1 : -1;
            }
            else _log.Aviso("Parede hospedeira do template não encontrada; usando Y = 0 como centro.");
        }
        _origens[CoreEixo.Y] = OrigemPlano(CoreEixo.Y, y, sinalY, "Centro (Frente/Trás)");

        // Z: nível de referência, peitoril (janelas) ou base do painel (cortina)
        var nivel = new FilteredElementCollector(_doc).OfClass(typeof(Level)).Cast<Level>().OrderBy(l => l.Elevation).FirstOrDefault();
        var zNivel = nivel?.Elevation ?? 0;
        double? zBase = null;
        if (_r.Modelo == ModeloFamilia.Janela)
        {
            var abertura = new FilteredElementCollector(_doc).OfClass(typeof(Opening)).Cast<Opening>().FirstOrDefault();
            if (abertura is { IsRectBoundary: true }) zBase = abertura.BoundaryRect.Min(p => p.Z);
        }
        else if (_r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina)
        {
            var hz = PlanosModelo(CoreEixo.Z).ToList();
            if (hz.Count > 0) zBase = hz.Min(p => p.BubbleEnd.Z);
        }
        if (zBase == null || Math.Abs(zBase.Value - zNivel) < Tol)
        {
            if (nivel != null)
            {
                _origens[CoreEixo.Z] = new Origem(nivel, nivel.GetPlaneReference(), zNivel, 1);
                return;
            }
            zBase = 0;
        }
        _origens[CoreEixo.Z] = OrigemPlano(CoreEixo.Z, zBase.Value, 1, "Base Vetra");
    }

    private sealed record Bordas(ReferencePlane Esq, ReferencePlane Dir, ReferencePlane Base, ReferencePlane Topo);

    /// <summary>Planos de borda do template de painel (os mais externos à esquerda, à direita, embaixo e em cima).</summary>
    private Bordas? BordasDoPainel()
    {
        if (_r.Modelo is not (ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina)) return null;
        var xs = PlanosModelo(CoreEixo.X).Where(p => _preexistentes.Contains(p.Id)).OrderBy(p => Coord(p.BubbleEnd, CoreEixo.X)).ToList();
        var zs = PlanosModelo(CoreEixo.Z).Where(p => _preexistentes.Contains(p.Id)).OrderBy(p => p.BubbleEnd.Z).ToList();
        if (xs.Count < 2 || zs.Count < 2) return null;
        var (esq, dir, bas, top) = (xs[0], xs[^1], zs[0], zs[^1]);
        if (Coord(dir.BubbleEnd, CoreEixo.X) - Coord(esq.BubbleEnd, CoreEixo.X) < Mm(10) || top.BubbleEnd.Z - bas.BubbleEnd.Z < Mm(10)) return null;
        return new Bordas(esq, dir, bas, top);
    }

    /// <summary>
    /// Largura e Altura dos painéis de parede cortina viram parâmetros de relatório cotados entre as bordas do template:
    /// assim refletem o tamanho real da célula da cortina e podem ser usados nas fórmulas (os planos de borda são do hospedeiro).
    /// </summary>
    private void VincularBordasDoPainel()
    {
        if (BordasDoPainel() is not { } b) return;
        void Rotular(string nome, ReferencePlane a, ReferencePlane c, CoreEixo eixo)
        {
            if (!_params.TryGetValue(nome, out var fp)) return;
            try
            {
                if (!fp.IsReporting) Fm.MakeReporting(fp);
                var (vista, linha) = LinhaCota(eixo, Coord(a.BubbleEnd, eixo), Coord(c.BubbleEnd, eixo));
                if (vista == null) throw new InvalidOperationException("sem vista para cotar as bordas");
                var refs = new ReferenceArray();
                refs.Append(a.GetReference());
                refs.Append(c.GetReference());
                var cota = _doc.FamilyCreate.NewDimension(vista, linha, refs);
                cota.FamilyLabel = fp;
                _relatorio.Add(nome);
            }
            catch (Exception ex)
            {
                _log.Aviso($"{nome} do painel não pôde virar parâmetro de relatório das bordas ({ex.Message}); a geometria pode não acompanhar o tamanho da célula.");
            }
        }
        Rotular("Largura", b.Esq, b.Dir, CoreEixo.X);
        Rotular("Altura", b.Base, b.Topo, CoreEixo.Z);
        // os parâmetros de relatório passam a valer o tamanho atual do painel do template
        _doc.Regenerate();
    }

    private Origem OrigemPlano(CoreEixo e, double pos, int sinal, string nomeNovo)
    {
        var existentes = PlanosModelo(e).Where(p => Math.Abs(Coord(p.BubbleEnd, e) - pos) < Tol).ToList();
        var p = existentes.OrderByDescending(x => x.Pinned).ThenByDescending(x => x.Name.Contains("Center") || x.Name.Contains("Centro")).FirstOrDefault();
        if (p == null)
        {
            p = CriarPlanoBruto(e, pos, "Vetra " + nomeNovo);
            p.Pinned = true;
            _log.Info($"Plano de origem {e} criado em {ParaMm(pos):0.#} mm.");
        }
        return new Origem(p, p.GetReference(), pos, sinal);
    }

    private ReferencePlane CriarPlanoBruto(CoreEixo e, double pos, string nome)
    {
        const double L = 4.0;
        ReferencePlane rp = e switch
        {
            CoreEixo.X => _doc.FamilyCreate.NewReferencePlane(new XYZ(pos, -L, 0), new XYZ(pos, L, 0), XYZ.BasisZ, _planta),
            CoreEixo.Y => _doc.FamilyCreate.NewReferencePlane(new XYZ(-L, pos, 0), new XYZ(L, pos, 0), XYZ.BasisZ, _planta),
            _ => _doc.FamilyCreate.NewReferencePlane(new XYZ(-L, 0, pos), new XYZ(L, 0, pos), XYZ.BasisY, _frente ?? _lado),
        };
        try { rp.Name = nome; } catch { /* nome duplicado: mantém o padrão */ }
        return rp;
    }

    /// <summary>Converte coordenada do núcleo (mm, a partir da origem) para pés no Revit.</summary>
    private double PosRevit(CoreEixo e, double mm) => _origens[e].Pos + _origens[e].Sinal * Mm(mm);

    private double PosPlano(string plano) => PosRevit(_r.EixoDoPlano(plano)!.Value, _aval.Posicao(plano));

    private Reference RefPlano(string plano) =>
        Receita.EhOrigem(plano) ? _origens[Receita.EixoDaOrigem(plano)].Ref : _planos[plano].Ref;

    private Element ElemPlano(string plano) =>
        Receita.EhOrigem(plano) ? _origens[Receita.EixoDaOrigem(plano)].Elem : _planos[plano].Elem;

    // =================================================================== parâmetros

    private static ForgeTypeId Grupo(GrupoParametro g) => g switch
    {
        GrupoParametro.Dimensoes => GroupTypeId.Geometry,
        GrupoParametro.Construcao => GroupTypeId.Construction,
        GrupoParametro.Materiais => GroupTypeId.Materials,
        GrupoParametro.Visibilidade => GroupTypeId.Visibility,
        GrupoParametro.Dados => GroupTypeId.Data,
        GrupoParametro.Identidade => GroupTypeId.IdentityData,
        _ => GroupTypeId.General,
    };

    private static ForgeTypeId Especie(TipoParametro t) => t switch
    {
        TipoParametro.Comprimento => SpecTypeId.Length,
        TipoParametro.Angulo => SpecTypeId.Angle,
        TipoParametro.Inteiro => SpecTypeId.Int.Integer,
        TipoParametro.Numero => SpecTypeId.Number,
        TipoParametro.SimNao => SpecTypeId.Boolean.YesNo,
        TipoParametro.Material => SpecTypeId.Reference.Material,
        _ => SpecTypeId.String.Text,
    };

    private FamilyParameter? BuscarEmbutido(Embutido e)
    {
        var candidatos = e switch
        {
            Embutido.Largura => new[] { BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM, BuiltInParameter.CURTAIN_WALL_PANELS_WIDTH },
            Embutido.Altura => new[] { BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.WINDOW_HEIGHT, BuiltInParameter.FAMILY_HEIGHT_PARAM, BuiltInParameter.CURTAIN_WALL_PANELS_HEIGHT },
            Embutido.Peitoril => new[] { BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM },
            _ => Array.Empty<BuiltInParameter>(),
        };
        foreach (var bip in candidatos)
        {
            try
            {
                var fp = Fm.get_Parameter(bip);
                if (fp != null) return fp;
            }
            catch { /* parâmetro inexistente nesta categoria */ }
        }
        var nomes = e switch
        {
            Embutido.Largura => new[] { "Width", "Largura" },
            Embutido.Altura => new[] { "Height", "Altura" },
            Embutido.Peitoril => new[] { "Default Sill Height", "Altura padrão do peitoril", "Peitoril padrão" },
            _ => Array.Empty<string>(),
        };
        return nomes.Select(n => Fm.get_Parameter(n)).FirstOrDefault(p => p != null);
    }

    public void CriarParametros()
    {
        Transacao("parâmetros", false, () =>
        {
            foreach (var p in _r.Parametros)
            {
                FamilyParameter? fp = null;
                if (p.Embutido != Embutido.Nenhum)
                {
                    fp = BuscarEmbutido(p.Embutido);
                    if (fp == null) _log.Aviso($"Parâmetro nativo para '{p.Nome}' não encontrado; criado como parâmetro da família.");
                }
                var nomeRevit = _cfg.NomeParametro(p.Nome);
                fp ??= Fm.get_Parameter(nomeRevit);
                if (fp == null)
                {
                    try
                    {
                        fp = _compart != null && Compartilhar(p)
                            ? Fm.AddParameter(_compart.Definicao(nomeRevit, Especie(p.Tipo), p.Descricao), Grupo(p.Grupo), p.Instancia)
                            : Fm.AddParameter(nomeRevit, Grupo(p.Grupo), Especie(p.Tipo), p.Instancia);
                    }
                    catch (Exception ex)
                    {
                        _log.Erro($"Parâmetro '{p.Nome}': {ex.Message}");
                        continue;
                    }
                }
                _params[p.Nome] = fp;
                _nomesRevit[p.Nome] = fp.Definition.Name;
                if (fp.IsInstance) _instancia.Add(p.Nome);
                if (fp.IsReporting) _relatorio.Add(p.Nome);
                if (!string.IsNullOrEmpty(p.Descricao))
                {
                    try { Fm.SetDescription(fp, p.Descricao); } catch { /* parâmetros nativos não aceitam descrição */ }
                }
            }

            // parâmetros com fórmula que dependem de parâmetros de instância precisam ser de instância
            foreach (var p in _r.Parametros.Where(p => p.Formula != null && _params.ContainsKey(p.Nome)))
            {
                if (!_instancia.Contains(p.Nome) && DependeDeInstancia(p.Formula!))
                {
                    try
                    {
                        Fm.MakeInstance(_params[p.Nome]);
                        _instancia.Add(p.Nome);
                    }
                    catch (Exception ex) { _log.Aviso($"'{p.Nome}' não pôde virar parâmetro de instância: {ex.Message}"); }
                }
            }

            // painéis de parede cortina: largura e altura medidas nas bordas que a cortina controla
            if (_r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina) VincularBordasDoPainel();

            // metadados
            foreach (var (nome, valor) in new[] { ("Vetra_Receita", _r.Id), ("Vetra_Versao", Vetra.Core.Catalogo.CatalogoVetra.Versao) })
            {
                var fp = Fm.get_Parameter(nome) ?? (_compart != null
                    ? Fm.AddParameter(_compart.Definicao(nome, SpecTypeId.String.Text, "Identificação Vetra."), GroupTypeId.IdentityData, false)
                    : Fm.AddParameter(nome, GroupTypeId.IdentityData, SpecTypeId.String.Text, false));
                _params[nome] = fp;
                Fm.Set(fp, valor);
            }

            // valores do tipo atual e fórmulas
            if (_r.Tipos.Count > 0)
            {
                try { Fm.RenameCurrentType(_r.Tipos[0].Nome); } catch (Exception ex) { _log.Aviso($"Renomear tipo: {ex.Message}"); }
            }
            AplicarValores(_r.Tipos.FirstOrDefault());
            foreach (var p in _r.Parametros.Where(p => p.Formula != null && _params.ContainsKey(p.Nome)))
            {
                try
                {
                    Fm.SetFormula(_params[p.Nome], Traduzir(p.Formula!));
                }
                catch (Exception ex)
                {
                    _log.Erro($"Fórmula de '{p.Nome}' ({p.Formula}): {ex.Message}");
                }
            }
        }, out var c);
        foreach (var e in c.Erros) _log.Erro("Parâmetros: " + e);
        foreach (var a in c.Avisos) _log.Aviso(a);
        AtualizarAvaliacao();
    }

    /// <summary>Lê do Revit os parâmetros nativos (inclusive de relatório) para que as posições calculadas coincidam com o modelo.</summary>
    private void AtualizarAvaliacao()
    {
        var sob = new Dictionary<string, double>(StringComparer.Ordinal);
        var tipo = Fm.CurrentType;
        if (tipo == null) return;
        foreach (var p in _r.Parametros.Where(p => p.Embutido != Embutido.Nenhum && p.Formula == null && _params.ContainsKey(p.Nome)))
        {
            var v = tipo.AsDouble(_params[p.Nome]);
            if (v.HasValue && v.Value > 0) sob[p.Nome] = ParaMm(v.Value);
        }
        _aval = AvaliacaoReceita.Avaliar(_r, _r.Tipos.FirstOrDefault(), sob);
    }

    private bool DependeDeInstancia(string formula)
    {
        var visitados = new HashSet<string>(StringComparer.Ordinal);
        bool Visitar(string f)
        {
            foreach (var n in Expressao.Referencias(Expressao.Analisar(f)))
            {
                if (_instancia.Contains(n)) return true;
                if (!visitados.Add(n)) continue;
                var p = _r.Parametro(n);
                if (p?.Formula != null && Visitar(p.Formula)) return true;
            }
            return false;
        }
        return Visitar(formula);
    }

    private string Traduzir(string formula)
    {
        var mapa = _nomesRevit.Where(kv => kv.Key != kv.Value).ToDictionary(kv => kv.Key, kv => kv.Value);
        return Expressao.SubstituirNomes(formula, mapa);
    }

    /// <summary>Define todos os valores editáveis do tipo atual (padrões da receita + valores do tipo).</summary>
    public void AplicarValores(TipoFamilia? tipo)
    {
        foreach (var p in _r.Parametros)
        {
            if (p.Formula != null || !_params.TryGetValue(p.Nome, out var fp) || fp.IsReporting || fp.IsDeterminedByFormula || fp.IsReadOnly) continue;
            try
            {
                switch (p.Tipo)
                {
                    case TipoParametro.Comprimento:
                        Fm.Set(fp, Mm(Valor(p, tipo)));
                        break;
                    case TipoParametro.Angulo:
                        Fm.Set(fp, Graus(Valor(p, tipo)));
                        break;
                    case TipoParametro.Inteiro:
                    case TipoParametro.SimNao:
                        Fm.Set(fp, (int)Math.Round(Valor(p, tipo)));
                        break;
                    case TipoParametro.Numero:
                        Fm.Set(fp, Valor(p, tipo));
                        break;
                    case TipoParametro.Material:
                        Fm.Set(fp, Material(p.PadraoTexto ?? "Padrão"));
                        break;
                    case TipoParametro.Texto:
                        Fm.Set(fp, p.PadraoTexto ?? "");
                        break;
                }
            }
            catch (Exception ex)
            {
                _log.Aviso($"Valor de '{p.Nome}' no tipo {tipo?.Nome}: {ex.Message}");
            }
        }
        DefinirIdentidade(tipo);
    }

    private static double Valor(Parametro p, TipoFamilia? t) => t != null && t.Valores.TryGetValue(p.Nome, out var v) ? v : p.Padrao;

    /// <summary>Dados, identificação, materiais e colunas de tipo viram parâmetros compartilhados (tabeláveis).</summary>
    public static bool Compartilhar(Parametro p) =>
        p.Embutido == Embutido.Nenhum && (p.Grupo is GrupoParametro.Dados or GrupoParametro.Identidade or GrupoParametro.Materiais || p.ColunaDeTipo);

    /// <summary>Preenche os parâmetros de identidade nativos do Revit (descrição, fabricante, modelo, URL, código de montagem, resistência ao fogo).</summary>
    private void DefinirIdentidade(TipoFamilia? tipo)
    {
        string Txt(string n) => _r.Parametro(n)?.PadraoTexto ?? (_r.TextosFixos.TryGetValue(n, out var t) ? t : "");
        void Def(BuiltInParameter bip, string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return;
            try
            {
                var fp = Fm.get_Parameter(bip);
                if (fp != null && !fp.IsReadOnly && !fp.IsDeterminedByFormula && fp.StorageType == StorageType.String) Fm.Set(fp, valor);
            }
            catch
            {
                // parâmetro inexistente na categoria ou valor recusado (ex.: código de montagem fora da tabela)
            }
        }
        Def(BuiltInParameter.ALL_MODEL_DESCRIPTION, _r.Descricao);
        Def(BuiltInParameter.ALL_MODEL_MANUFACTURER, Txt("Fabricante"));
        Def(BuiltInParameter.ALL_MODEL_MODEL, Txt("Modelo"));
        Def(BuiltInParameter.ALL_MODEL_URL, Txt("URL_Produto"));
        Def(BuiltInParameter.ASSEMBLY_CODE, Txt("Codigo_Uniformat"));
        if (_r.Parametro("Resistencia_Fogo") is { } rf && Valor(rf, tipo) > 0)
        {
            var texto = $"{Valor(rf, tipo):0} min";
            Def(BuiltInParameter.DOOR_FIRE_RATING, texto);
            Def(BuiltInParameter.FIRE_RATING, texto);
        }
    }

    private bool ReferenciaInstancia(string formula) => DependeDeInstancia(formula);

    /// <summary>Parâmetro interno (oculto no grupo Geral) com fórmula; reutilizado para fórmulas idênticas.</summary>
    private FamilyParameter? Interno(string prefixo, string formula, TipoParametro tipo)
    {
        var chave = tipo + "|" + Expressao.Canonica(formula);
        if (_internos.TryGetValue(chave, out var existente)) return existente;
        // rótulo direto com parâmetro do usuário quando a fórmula é apenas o nome dele
        var unico = Expressao.Analisar(formula) as NoRef;
        if (unico != null && _params.TryGetValue(unico.Nome, out var direto) && !_relatorio.Contains(unico.Nome)
            && _r.Parametro(unico.Nome) is { Embutido: Embutido.Nenhum } pr && pr.Tipo == tipo)
        {
            _internos[chave] = direto;
            return direto;
        }
        string nome;
        do nome = $"{prefixo}{++_contInterno:000}"; while (Fm.get_Parameter(nome) != null);
        var fp = Fm.AddParameter(nome, GroupTypeId.General, Especie(tipo), ReferenciaInstancia(formula));
        Fm.SetFormula(fp, Traduzir(formula));
        _internos[chave] = fp;
        return fp;
    }

    // =================================================================== materiais e subcategorias

    private ElementId Material(string nome)
    {
        if (_materiais.TryGetValue(nome, out var id)) return id;
        var existente = new FilteredElementCollector(_doc).OfClass(typeof(Autodesk.Revit.DB.Material)).Cast<Autodesk.Revit.DB.Material>()
            .FirstOrDefault(m => string.Equals(m.Name, nome, StringComparison.OrdinalIgnoreCase));
        if (existente == null)
        {
            id = Autodesk.Revit.DB.Material.Create(_doc, nome);
            var m = (Autodesk.Revit.DB.Material)_doc.GetElement(id);
            var n = Texto.SemAcentos(nome).ToLowerInvariant();
            (byte r, byte g, byte b, int t) cor =
                n.Contains("vidro") || n.Contains("policarbonato") || n.Contains("acrilico") ? ((byte)170, (byte)210, (byte)230, 70)
                : n.Contains("madeira") || n.Contains("carvalho") ? ((byte)150, (byte)105, (byte)60, 0)
                : n.Contains("inox") || n.Contains("aluminio") ? ((byte)190, (byte)190, (byte)195, 0)
                : n.Contains("aco") || n.Contains("ferro") ? ((byte)90, (byte)95, (byte)100, 0)
                : n.Contains("pvc") || n.Contains("branco") ? ((byte)245, (byte)245, (byte)245, 0)
                : n.Contains("granito") ? ((byte)120, (byte)115, (byte)110, 0)
                : n.Contains("tela") ? ((byte)60, (byte)60, (byte)60, 60)
                : ((byte)200, (byte)200, (byte)200, 0);
            m.Color = new Color(cor.r, cor.g, cor.b);
            m.Transparency = cor.t;
        }
        else id = existente.Id;
        _materiais[nome] = id;
        return id;
    }

    private Category? Subcategoria(SubcategoriaVetra s)
    {
        var mae = _doc.OwnerFamily.FamilyCategory;
        if (mae == null) return null;
        var nomes = s switch
        {
            SubcategoriaVetra.Moldura => new[] { "Frame/Mullion", "Caixilho/Montante", "Moldura" },
            SubcategoriaVetra.Folha => new[] { "Panel", "Painel", "Folha" },
            SubcategoriaVetra.Vidro => new[] { "Glass", "Vidro" },
            SubcategoriaVetra.Ferragem => new[] { "Hardware", "Ferragens" },
            SubcategoriaVetra.Guarnicao => new[] { "Trim", "Guarnição" },
            SubcategoriaVetra.Peitoril => new[] { "Sill/Head", "Peitoril/Verga", "Peitoril" },
            SubcategoriaVetra.Estrutura => new[] { "Frame/Mullion", "Caixilho/Montante", "Estrutura" },
            SubcategoriaVetra.Painel => new[] { "Panel", "Painel" },
            _ => new[] { "Acessórios" },
        };
        return SubcategoriaPorNome(mae, nomes);
    }

    private Category? SubcategoriaPorNome(Category mae, string[] nomes)
    {
        foreach (var n in nomes)
            if (mae.SubCategories.Contains(n)) return mae.SubCategories.get_Item(n);
        try { return _doc.Settings.Categories.NewSubcategory(mae, nomes[^1]); }
        catch { return null; }
    }

    // =================================================================== planos de referência

    /// <summary>Como o plano é controlado: sem cota (posição fixa ou plano do template), cota travada (distância constante) ou cota rotulada.</summary>
    private enum ModoPlano { Fixo, Modelo, Travado, Rotulado }

    private readonly Dictionary<string, bool> _constante = new(StringComparer.Ordinal);

    /// <summary>A posição absoluta do plano não depende de nenhum parâmetro?</summary>
    private bool PlanoFixo(string plano)
    {
        if (Receita.EhOrigem(plano)) return true;
        if (_constante.TryGetValue(plano, out var c)) return c;
        c = !Expressao.Referencias(Expressao.Analisar(_r.ExpressaoAbsoluta(plano))).Any();
        _constante[plano] = c;
        return c;
    }

    private static bool Constante(string formula) => !Expressao.Referencias(Expressao.Analisar(formula)).Any();

    /// <summary>
    /// Cria os planos em lotes (uma transação e uma regeneração por lote). Se um lote falhar, ele é dividido ao meio
    /// até isolar o plano problemático, que é refeito sozinho (com cota) ou, em último caso, sem cota.
    /// </summary>
    public void CriarPlanos()
    {
        EmLotes(_r.Planos, 40, "planos", lote =>
        {
            var modos = new List<(Plano P, ModoPlano Modo)>();
            foreach (var p in lote) modos.Add((p, PosicionarPlano(p)));
            _doc.Regenerate();
            foreach (var (p, modo) in modos) CotarPlano(p, modo);
            return () =>
            {
                foreach (var (_, modo) in modos)
                {
                    _log.Planos++;
                    if (modo == ModoPlano.Rotulado) _log.PlanosRotulados++;
                    if (modo == ModoPlano.Modelo) _log.PlanosDoModelo++;
                }
            };
        }, PlanoIndividual);
    }

    private void PlanoIndividual(Plano p)
    {
        var ok = Transacao("plano " + p.Nome, true, () =>
        {
            var modo = PosicionarPlano(p);
            _doc.Regenerate();
            CotarPlano(p, modo);
            if (modo == ModoPlano.Rotulado) _log.PlanosRotulados++;
        }, out var c);
        _log.Planos++;
        if (ok) return;
        // sem cota paramétrica: mantém o plano para não perder a geometria
        Transacao("plano livre " + p.Nome, false, () =>
        {
            var rp = CriarPlanoBruto(p.Eixo, PosPlano(p.Nome), p.Nome);
            _planos[p.Nome] = (rp, rp.GetReference());
        }, out _);
        _log.Aviso($"Plano {p.Nome} ({p.Deslocamento}) sem cota paramétrica: {string.Join("; ", c.Erros)}");
    }

    /// <summary>Cria o plano (ou reaproveita um plano do template na mesma posição e controlado pelos mesmos parâmetros).</summary>
    private ModoPlano PosicionarPlano(Plano p)
    {
        var pos = PosPlano(p.Nome);
        if (p.Base == null && PlanoDoModelo(p, pos) is { } existente)
        {
            _planos[p.Nome] = (existente, existente.GetReference());
            return ModoPlano.Modelo;
        }
        var rp = CriarPlanoBruto(p.Eixo, pos, p.Nome);
        _planos[p.Nome] = (rp, rp.GetReference());
        if (PlanoFixo(p.Nome)) return ModoPlano.Fixo;
        return Constante(p.Deslocamento) ? ModoPlano.Travado : ModoPlano.Rotulado;
    }

    /// <summary>
    /// Os templates de porta e janela já têm planos controlados por Largura e Altura (Esquerda, Direita, Topo):
    /// um plano da receita na mesma posição e que depende só desses parâmetros usa o plano do template.
    /// </summary>
    private ReferencePlane? PlanoDoModelo(Plano p, double pos)
    {
        var refs = Expressao.Referencias(Expressao.Analisar(p.Deslocamento)).Distinct().ToList();
        if (refs.Count == 0 || refs.Any(n => _r.Parametro(n) is not { Embutido: not Embutido.Nenhum })) return null;
        var origem = _origens[p.Eixo].Elem.Id;
        return PlanosModelo(p.Eixo).FirstOrDefault(rp => _preexistentes.Contains(rp.Id) && rp.Id != origem && Math.Abs(Coord(rp.BubbleEnd, p.Eixo) - pos) < Tol);
    }

    private void CotarPlano(Plano p, ModoPlano modo)
    {
        if (modo is ModoPlano.Fixo or ModoPlano.Modelo) return;
        var baseNome = p.Base ?? Receita.Origem(p.Eixo);
        var (vista, linha) = LinhaCota(p.Eixo, PosPlano(baseNome), PosPlano(p.Nome));
        if (vista == null) throw new InvalidOperationException("sem vista para cotar o plano");
        var refs = new ReferenceArray();
        refs.Append(RefPlano(baseNome));
        refs.Append(RefPlano(p.Nome));
        var cota = _doc.FamilyCreate.NewDimension(vista, linha, refs);
        if (modo == ModoPlano.Travado)
        {
            // distância constante: cota travada, sem parâmetro
            cota.IsLocked = true;
            return;
        }
        var desloc = _aval.Comprimento(p.Deslocamento);
        var formula = desloc >= 0 ? p.Deslocamento : Expressao.Neg(p.Deslocamento);
        var rotulo = Interno("Cota_", formula, TipoParametro.Comprimento) ?? throw new InvalidOperationException("rótulo indisponível");
        cota.FamilyLabel = rotulo;
    }

    /// <summary>
    /// Executa os itens em lotes, uma transação por lote. A ação do lote devolve o que registrar se ele for confirmado.
    /// Lote com falha é dividido ao meio; um item sozinho que falha vai para <paramref name="individual"/>.
    /// </summary>
    private void EmLotes<T>(IReadOnlyList<T> itens, int tamanho, string nome, Func<IReadOnlyList<T>, Action> lote, Action<T> individual)
    {
        void Processar(IReadOnlyList<T> parte)
        {
            if (parte.Count == 0) return;
            if (parte.Count == 1)
            {
                individual(parte[0]);
                return;
            }
            Action? registrar = null;
            var ok = Transacao($"{nome} ({parte.Count})", true, () => registrar = lote(parte), out _);
            if (ok)
            {
                registrar?.Invoke();
                return;
            }
            var meio = parte.Count / 2;
            Processar(parte.Take(meio).ToList());
            Processar(parte.Skip(meio).ToList());
        }
        for (var i = 0; i < itens.Count; i += tamanho) Processar(itens.Skip(i).Take(tamanho).ToList());
    }

    private (View? Vista, Line Linha) LinhaCota(CoreEixo e, double a, double b)
    {
        var zp = _origens[CoreEixo.Z].Pos;
        return e switch
        {
            CoreEixo.X => (_planta, Line.CreateBound(new XYZ(a, -3, zp), new XYZ(b, -3, zp))),
            CoreEixo.Y => (_planta, Line.CreateBound(new XYZ(-3, a, zp), new XYZ(-3, b, zp))),
            _ => (_frente ?? _lado, _frente != null
                ? Line.CreateBound(new XYZ(-3, 0, a), new XYZ(-3, 0, b))
                : Line.CreateBound(new XYZ(0, -3, a), new XYZ(0, -3, b))),
        };
    }

    // =================================================================== formas

    public void CriarFormas()
    {
        EmLotes(_r.Formas, 15, "formas", lote =>
        {
            var criadas = lote.Select(f => (F: f, E: CriarForma(f))).ToList();
            _doc.Regenerate();
            var resultados = new List<(CoreForma F, Element E, Restricoes R)>();
            foreach (var (f, e) in criadas)
            {
                var restr = Travar(f, e);
                Associar(f, e);
                resultados.Add((f, e, restr));
            }
            return () =>
            {
                foreach (var (f, e, restr) in resultados)
                {
                    _log.Formas++;
                    Registrar(f, e);
                    _log.FormasComRestricoes++;
                    _log.Travamentos += restr.Aplicados;
                    _log.TravamentosFalhos += restr.Falhos;
                    foreach (var m in restr.Mensagens) _log.Aviso($"{f.Nome}: {m}");
                }
            };
        }, FormaIndividual);
        CortarHospedeiro();
    }

    private void FormaIndividual(CoreForma f)
    {
        _log.Formas++;
        var restr = new Restricoes();
        Element? criada = null;
        var ok = Transacao("forma " + f.Nome, true, () =>
        {
            criada = CriarForma(f);
            _doc.Regenerate();
            restr = Travar(f, criada);
            Associar(f, criada);
        }, out var c);
        if (ok && criada != null)
        {
            Registrar(f, criada);
            _log.FormasComRestricoes++;
            _log.Travamentos += restr.Aplicados;
            _log.TravamentosFalhos += restr.Falhos;
            foreach (var m in restr.Mensagens) _log.Aviso($"{f.Nome}: {m}");
            return;
        }
        // segunda tentativa sem travamentos (geometria correta para o tipo atual, mas sem flexibilidade total)
        var erroTravado = string.Join("; ", c.Erros);
        ok = Transacao("forma livre " + f.Nome, true, () =>
        {
            criada = CriarForma(f);
            _doc.Regenerate();
            Associar(f, criada);
        }, out var c2);
        if (ok && criada != null)
        {
            Registrar(f, criada);
            _log.FormasSemRestricoes++;
            _log.Aviso($"{f.Nome}: criada sem travamento nos planos ({erroTravado}).");
        }
        else
        {
            _log.FormasFalhas++;
            _log.Erro($"{f.Nome}: {string.Join("; ", c2.Erros.Concat(c.Erros).Distinct())}");
        }
    }

    private void Registrar(CoreForma f, Element e)
    {
        if (f.Estilo.Vazio) _vazios.Add(e);
        else _solidos.Add(e);
    }

    private Element CriarForma(CoreForma f) => f switch
    {
        Extrusao e => CriarExtrusao(e),
        Revolucao r => CriarRevolucao(r),
        Mistura m => CriarMistura(m),
        _ => throw new NotSupportedException(f.GetType().Name),
    };

    private XYZ Ponto(CoreEixo eixo, double w, string pu, string pv)
    {
        var (eu, ev) = Receita.EixosDoPerfil(eixo);
        var u = PosPlano(pu);
        var v = PosPlano(pv);
        return Montar(eixo, w, eu, u, ev, v);
    }

    private static XYZ Montar(CoreEixo eixo, double w, CoreEixo eu, double u, CoreEixo ev, double v)
    {
        double x = 0, y = 0, z = 0;
        void Por(CoreEixo e, double val)
        {
            switch (e) { case CoreEixo.X: x = val; break; case CoreEixo.Y: y = val; break; default: z = val; break; }
        }
        Por(eixo, w);
        Por(eu, u);
        Por(ev, v);
        return new XYZ(x, y, z);
    }

    /// <summary>Curvas de um contorno no plano perpendicular a <paramref name="eixo"/> na cota <paramref name="w"/>.</summary>
    private CurveArray Curvas(Contorno c, CoreEixo eixo, double w, (CoreEixo U, CoreEixo V)? eixosUV = null)
    {
        var (eu, ev) = eixosUV ?? Receita.EixosDoPerfil(eixo);
        XYZ P(Vertice vt) => Montar(eixo, w, eu, PosPlano(vt.U), ev, PosPlano(vt.V));
        var arr = new CurveArray();
        var atual = c.Inicio;
        foreach (var s in c.Segmentos)
        {
            var p0 = P(atual);
            var p1 = P(s.Fim);
            if (s is SegArco a)
            {
                var r = _aval.Comprimento(a.Raio);
                var (_, meio) = Geometria2D.Arco(Geometria2D.Pt(_aval, atual), Geometria2D.Pt(_aval, s.Fim), r, a.Lado, a.Maior);
                var pm = Montar(eixo, w, eu, PosRevit(eu, meio.U), ev, PosRevit(ev, meio.V));
                arr.Append(Arc.Create(p0, p1, pm));
            }
            else arr.Append(Line.CreateBound(p0, p1));
            atual = s.Fim;
        }
        return arr;
    }

    private XYZ Normal(Element plano) => plano switch
    {
        ReferencePlane rp => rp.Normal,
        _ => XYZ.BasisZ,
    };

    private Extrusion CriarExtrusao(Extrusao e)
    {
        var eixo = Versor(e.Eixo);
        var pIni = PosPlano(e.Inicio);
        var pFim = PosPlano(e.Fim);
        // o plano de esboço é o plano cuja normal aponta para o outro
        var (host, outro) = (e.Inicio, e.Fim);
        var sinal = Normal(ElemPlano(host)).DotProduct(eixo);
        var delta = (pFim - pIni) * Math.Sign(sinal);
        if (delta < 0)
        {
            var sinal2 = Normal(ElemPlano(e.Fim)).DotProduct(eixo);
            var delta2 = (pIni - pFim) * Math.Sign(sinal2);
            if (delta2 > 0) { (host, outro) = (e.Fim, e.Inicio); delta = delta2; }
        }
        var w = PosPlano(host);
        var perfil = new CurveArrArray();
        perfil.Append(Curvas(e.Externo, e.Eixo, w));
        foreach (var furo in e.Furos) perfil.Append(Curvas(furo, e.Eixo, w));
        var sp = SketchPlane.Create(_doc, ElemPlano(host).Id);
        Extrusion ext;
        try
        {
            ext = _doc.FamilyCreate.NewExtrusion(!e.Estilo.Vazio, perfil, sp, delta);
        }
        catch when (delta < 0)
        {
            ext = _doc.FamilyCreate.NewExtrusion(!e.Estilo.Vazio, perfil, sp, -delta);
            ext.StartOffset = 0;
            ext.EndOffset = delta;
        }
        _ = outro;
        return ext;
    }

    private Revolution CriarRevolucao(Revolucao r)
    {
        var y = PosPlano(r.EixoY);
        var x = PosPlano(r.EixoX);
        var perfil = new CurveArrArray();
        perfil.Append(Curvas(r.Perfil, CoreEixo.Y, y));
        var zs = r.Perfil.Vertices().Select(v => PosPlano(v.V)).ToList();
        var eixo = Line.CreateBound(new XYZ(x, y, zs.Min()), new XYZ(x, y, zs.Max() + Mm(1)));
        var sp = SketchPlane.Create(_doc, ElemPlano(r.EixoY).Id);
        return _doc.FamilyCreate.NewRevolution(!r.Estilo.Vazio, perfil, sp, eixo, Graus(r.AnguloInicio), Graus(r.AnguloFim));
    }

    private Blend CriarMistura(Mistura m)
    {
        var zb = PosPlano(m.Base);
        var zt = PosPlano(m.Topo);
        var sp = SketchPlane.Create(_doc, ElemPlano(m.Base).Id);
        // o plano de esboço corresponde ao primeiro perfil (base)
        var blend = _doc.FamilyCreate.NewBlend(!m.Estilo.Vazio, Curvas(m.PerfilBase, CoreEixo.Z, zb), Curvas(m.PerfilTopo, CoreEixo.Z, zt), sp);
        return blend;
    }

    // =================================================================== associação de material, visibilidade e subcategoria

    private void Associar(CoreForma f, Element e)
    {
        if (e is GenericForm g)
        {
            if (!f.Estilo.Vazio)
            {
                var sub = Subcategoria(f.Estilo.Sub);
                if (sub != null)
                {
                    try { g.Subcategory = sub; } catch { /* algumas subcategorias não se aplicam a sólidos */ }
                }
            }
            if (f.Estilo.OcultarEmPlanta || f.Estilo.SomenteDetalheAlto)
            {
                var vis = new FamilyElementVisibility(FamilyElementVisibilityType.Model);
                if (f.Estilo.OcultarEmPlanta)
                {
                    vis.IsShownInPlanRCPCut = false;
                    vis.IsShownInTopBottom = false;
                }
                if (f.Estilo.SomenteDetalheAlto)
                {
                    vis.IsShownInCoarse = false;
                    vis.IsShownInMedium = false;
                }
                g.SetVisibility(vis);
            }
        }
        if (f.Estilo.Material != null && _params.TryGetValue(f.Estilo.Material, out var mat))
        {
            var pm = e.get_Parameter(BuiltInParameter.MATERIAL_ID_PARAM);
            if (pm != null && Fm.CanElementParameterBeAssociated(pm)) Fm.AssociateElementParameterToFamilyParameter(pm, mat);
        }
        if (f.Estilo.Visivel != null && !f.Estilo.Vazio) AssociarVisibilidade(e, f.Estilo.Visivel);
    }

    private void AssociarVisibilidade(Element e, string condicao)
    {
        var pv = e.get_Parameter(BuiltInParameter.IS_VISIBLE_PARAM);
        if (pv == null || !Fm.CanElementParameterBeAssociated(pv)) return;
        var fp = Interno("Vis_", condicao, TipoParametro.SimNao);
        if (fp != null) Fm.AssociateElementParameterToFamilyParameter(pv, fp);
    }

    // =================================================================== travamento (restrições geométricas)

    private sealed class Restricoes
    {
        public int Aplicados, Falhos;
        public List<string> Mensagens { get; } = new();
    }

    private View? VistaFace(CoreEixo normal) => normal switch
    {
        CoreEixo.X => _planta ?? _frente,
        CoreEixo.Y => _planta ?? _lado,
        _ => _frente ?? _lado,
    };

    private View? VistaAresta(CoreEixo aresta, CoreEixo normal)
    {
        // a vista precisa olhar na direção perpendicular à aresta e à normal do plano
        var dir = new[] { CoreEixo.X, CoreEixo.Y, CoreEixo.Z }.First(e => e != aresta && e != normal);
        return dir switch { CoreEixo.Z => _planta, CoreEixo.Y => _frente, _ => _lado };
    }

    private List<(GeometryObject Obj, Reference Ref)> Geometria(Element e, out List<PlanarFace> faces, out List<Edge> arestas)
    {
        faces = new List<PlanarFace>();
        arestas = new List<Edge>();
        var op = new Options { ComputeReferences = true, IncludeNonVisibleObjects = true, DetailLevel = ViewDetailLevel.Fine };
        var r = new List<(GeometryObject, Reference)>();
        var ge = e.get_Geometry(op);
        if (ge == null) return r;
        foreach (var obj in ge)
        {
            if (obj is not Solid s || s.Faces.IsEmpty) continue;
            foreach (Face f in s.Faces)
                if (f is PlanarFace pf && pf.Reference != null) faces.Add(pf);
            foreach (Edge ed in s.Edges)
                if (ed.Reference != null) arestas.Add(ed);
        }
        return r;
    }

    private bool Alinhar(View? vista, Reference plano, Reference geometria, Restricoes res, string descricao)
    {
        if (vista == null)
        {
            res.Falhos++;
            res.Mensagens.Add($"sem vista para travar {descricao}");
            return false;
        }
        try
        {
            var d = _doc.FamilyCreate.NewAlignment(vista, plano, geometria);
            d.IsLocked = true;
            res.Aplicados++;
            return true;
        }
        catch (Exception ex)
        {
            res.Falhos++;
            res.Mensagens.Add($"travar {descricao}: {ex.Message}");
            return false;
        }
    }

    private double? _wMeio;

    private Restricoes Travar(CoreForma f, Element e)
    {
        var res = new Restricoes();
        Geometria(e, out var faces, out var arestas);
        switch (f)
        {
            case Extrusao ex:
            {
                _wMeio = (PosPlano(ex.Inicio) + PosPlano(ex.Fim)) / 2;
                var outro = ex.Fim;
                var host = ((Extrusion)e).Sketch.SketchPlane;
                // a face oposta ao plano de esboço trava no outro plano
                var pHost = Coord(host.GetPlane().Origin, ex.Eixo);
                var alvo = Math.Abs(pHost - PosPlano(ex.Inicio)) < Tol ? ex.Fim : ex.Inicio;
                // profundidade constante: a extrusão acompanha o plano do esboço e mantém a espessura sem travamento
                var profundidadeFixa = Constante(Expressao.Sub(_r.ExpressaoAbsoluta(ex.Fim), _r.ExpressaoAbsoluta(ex.Inicio)));
                if (!profundidadeFixa) TravarFace(alvo, ex.Eixo, faces, res);
                _ = outro;
                var (eu, ev) = Receita.EixosDoPerfil(ex.Eixo);
                foreach (var c in new[] { ex.Externo }.Concat(ex.Furos)) TravarContorno(c, ex.Eixo, eu, ev, faces, arestas, res, prisma: true);
                break;
            }
            case Revolucao rv:
                _wMeio = null;
                TravarContorno(rv.Perfil, CoreEixo.Y, CoreEixo.X, CoreEixo.Z, faces, arestas, res, prisma: false);
                break;
            case Mistura m:
            {
                var bp = e.get_Parameter(BuiltInParameter.BLEND_END_PARAM);
                var sinal = Normal(ElemPlano(m.Base)).DotProduct(XYZ.BasisZ) >= 0 ? 1 : -1;
                var altura = Expressao.Sub(_r.ExpressaoAbsoluta(m.Topo), _r.ExpressaoAbsoluta(m.Base));
                if (sinal < 0) altura = Expressao.Neg(altura);
                if (bp != null && Fm.CanElementParameterBeAssociated(bp))
                {
                    var fp = Interno("Cota_", altura, TipoParametro.Comprimento);
                    if (fp != null) { Fm.AssociateElementParameterToFamilyParameter(bp, fp); res.Aplicados++; }
                }
                TravarArestasHorizontais(m.PerfilBase, PosPlano(m.Base), arestas, res);
                TravarArestasHorizontais(m.PerfilTopo, PosPlano(m.Topo), arestas, res);
                break;
            }
        }
        return res;
    }

    private readonly HashSet<string> _facesTravadas = new(StringComparer.Ordinal);

    /// <summary>Trava no plano a face plana que contém <paramref name="ponto"/> (ou a única face nesse plano).</summary>
    private void TravarFace(string plano, CoreEixo normal, List<PlanarFace> faces, Restricoes res, XYZ? ponto = null)
    {
        var pos = PosPlano(plano);
        var v = Versor(normal);
        var candidatas = faces.Where(pf => Math.Abs(Math.Abs(pf.FaceNormal.DotProduct(v)) - 1) < 1e-6 && Math.Abs(Coord(pf.Origin, normal) - pos) < Tol).ToList();
        PlanarFace? face = null;
        if (ponto != null)
            face = candidatas.FirstOrDefault(pf => pf.Project(ponto) is { } ir && ir.Distance < Tol * 10);
        face ??= candidatas.FirstOrDefault();
        if (face == null)
        {
            res.Falhos++;
            res.Mensagens.Add($"face no plano {plano} não encontrada");
            return;
        }
        var chave = face.Reference.ConvertToStableRepresentation(_doc);
        if (!_facesTravadas.Add(chave)) return;
        Alinhar(VistaFace(normal), RefPlano(plano), face.Reference, res, $"face em {plano}");
    }

    /// <summary>
    /// Trava as faces dos segmentos retos alinhados aos eixos; vértices cujas coordenadas não ficam
    /// determinadas por essas faces têm a aresta correspondente travada no plano; arcos recebem cota de raio rotulada.
    /// </summary>
    private void TravarContorno(Contorno c, CoreEixo eixo, CoreEixo eu, CoreEixo ev, List<PlanarFace> faces, List<Edge> arestas, Restricoes res, bool prisma)
    {
        var segs = new List<(Vertice A, Segmento S)>();
        var atual = c.Inicio;
        foreach (var s in c.Segmentos)
        {
            segs.Add((atual, s));
            atual = s.Fim;
        }
        // um ponto no meio de cada segmento (no meio da extrusão) identifica a face correspondente
        foreach (var (a, s) in segs)
        {
            if (s is not SegLinha) continue;
            if (a.U != s.Fim.U && a.V != s.Fim.V) continue;
            var pu = (PosPlano(a.U) + PosPlano(s.Fim.U)) / 2;
            var pv = (PosPlano(a.V) + PosPlano(s.Fim.V)) / 2;
            var ponto = _wMeio.HasValue ? Montar(eixo, _wMeio.Value, eu, pu, ev, pv) : null;
            if (a.U == s.Fim.U) TravarFace(a.U, eu, faces, res, ponto);
            else TravarFace(a.V, ev, faces, res, ponto);
        }
        if (prisma)
        {
            foreach (var vt in c.Vertices())
            {
                var adj = segs.Where(x => x.A == vt || x.S.Fim == vt).ToList();
                var uFixo = adj.Any(x => x.S is SegLinha && x.A.U == x.S.Fim.U && x.A.U == vt.U);
                var vFixo = adj.Any(x => x.S is SegLinha && x.A.V == x.S.Fim.V && x.A.V == vt.V);
                if (uFixo && vFixo) continue;
                var pu = PosPlano(vt.U);
                var pv = PosPlano(vt.V);
                var aresta = arestas.FirstOrDefault(ed => ed.AsCurve() is Line ln
                    && Math.Abs(Math.Abs(ln.Direction.DotProduct(Versor(eixo))) - 1) < 1e-6
                    && Math.Abs(Coord(ln.GetEndPoint(0), eu) - pu) < Tol && Math.Abs(Coord(ln.GetEndPoint(0), ev) - pv) < Tol);
                if (aresta == null)
                {
                    res.Falhos++;
                    res.Mensagens.Add($"aresta do vértice ({vt.U}, {vt.V}) não encontrada");
                    continue;
                }
                if (!uFixo) Alinhar(VistaAresta(eixo, eu), RefPlano(vt.U), aresta.Reference, res, $"aresta em {vt.U}");
                if (!vFixo) Alinhar(VistaAresta(eixo, ev), RefPlano(vt.V), aresta.Reference, res, $"aresta em {vt.V}");
            }
        }
        // arcos: cota radial rotulada
        atual = c.Inicio;
        foreach (var s in c.Segmentos)
        {
            if (s is SegArco a) CotarRaio(eixo, eu, ev, atual, a, arestas, res, prisma);
            atual = s.Fim;
        }
    }

    private void CotarRaio(CoreEixo eixo, CoreEixo eu, CoreEixo ev, Vertice de, SegArco a, List<Edge> arestas, Restricoes res, bool prisma)
    {
        // raio constante (ferragens, peças redondas): as extremidades travadas mantêm o arco; sem cota nem parâmetro de raio
        if (prisma && Constante(a.Raio)) return;
        var r = Mm(_aval.Comprimento(a.Raio));
        var (centro, _) = Geometria2D.Arco(Geometria2D.Pt(_aval, de), Geometria2D.Pt(_aval, a.Fim), _aval.Comprimento(a.Raio), a.Lado, a.Maior);
        var cu = PosRevit(eu, centro.U);
        var cv = PosRevit(ev, centro.V);
        var aresta = arestas.FirstOrDefault(ed => ed.AsCurve() is Arc arc && Math.Abs(arc.Radius - r) < Tol * 10
            && (prisma
                ? Math.Abs(Coord(arc.Center, eu) - cu) < Tol * 10 && Math.Abs(Coord(arc.Center, ev) - cv) < Tol * 10
                : true));
        var vista = prisma ? eixo switch { CoreEixo.Y => _frente, CoreEixo.Z => _planta, _ => _lado } : _planta;
        if (aresta == null || vista == null)
        {
            res.Falhos++;
            res.Mensagens.Add($"arco de raio {a.Raio} sem cota");
            return;
        }
        try
        {
            var arco = (Arc)aresta.AsCurve();
            var ponto = arco.Evaluate(0.5, true);
            var cota = _doc.FamilyCreate.NewRadialDimension(vista, aresta.Reference, ponto);
            var fp = Interno("Raio_", a.Raio, TipoParametro.Comprimento);
            if (fp != null) cota.FamilyLabel = fp;
            res.Aplicados++;
        }
        catch (Exception ex)
        {
            res.Falhos++;
            res.Mensagens.Add($"cota de raio {a.Raio}: {ex.Message}");
        }
    }

    private void TravarArestasHorizontais(Contorno c, double z, List<Edge> arestas, Restricoes res)
    {
        var atual = c.Inicio;
        foreach (var s in c.Segmentos)
        {
            if (s is SegLinha && (atual.U == s.Fim.U || atual.V == s.Fim.V))
            {
                var porU = atual.U == s.Fim.U;
                var plano = porU ? atual.U : atual.V;
                var eixoN = porU ? CoreEixo.X : CoreEixo.Y;
                var pos = PosPlano(plano);
                var aresta = arestas.FirstOrDefault(ed => ed.AsCurve() is Line ln
                    && Math.Abs(ln.GetEndPoint(0).Z - z) < Tol && Math.Abs(ln.GetEndPoint(1).Z - z) < Tol
                    && Math.Abs(Coord(ln.GetEndPoint(0), eixoN) - pos) < Tol && Math.Abs(Coord(ln.GetEndPoint(1), eixoN) - pos) < Tol);
                if (aresta != null) Alinhar(_planta, RefPlano(plano), aresta.Reference, res, $"aresta em {plano}");
                else { res.Falhos++; res.Mensagens.Add($"aresta em {plano} não encontrada"); }
            }
            atual = s.Fim;
        }
    }

    // =================================================================== vazios

    private void CortarHospedeiro()
    {
        if (_vazios.Count == 0) return;
        ColetorFalhas.Executar(_doc, "recortes", false, () =>
        {
            var hospedeiros = new FilteredElementCollector(_doc).WhereElementIsNotElementType()
                .Where(el => _preexistentes.Contains(el.Id) && (el is HostObject || (el is GenericForm gf && gf.IsSolid)))
                .ToList();
            var cortouAlgum = false;
            foreach (var v in _vazios)
            foreach (var h in hospedeiros)
            {
                try
                {
                    if (SolidSolidCutUtils.CutExistsBetweenElements(v, h, out _)) { cortouAlgum = true; continue; }
                    if (SolidSolidCutUtils.CanElementCutElement(v, h, out _))
                    {
                        SolidSolidCutUtils.AddCutBetweenSolids(_doc, h, v);
                        cortouAlgum = true;
                    }
                }
                catch (Exception ex) { _log.Aviso($"Recorte do hospedeiro: {ex.Message}"); }
            }
            // os vazios não devem recortar as peças da própria esquadria
            foreach (var s in _solidos)
            foreach (var v in _vazios)
            {
                try
                {
                    if (SolidSolidCutUtils.CutExistsBetweenElements(s, v, out _)) SolidSolidCutUtils.RemoveCutBetweenSolids(_doc, s, v);
                }
                catch { /* sem recorte entre os elementos */ }
            }
            if (_r.SubstituirAberturaDoModelo)
            {
                if (cortouAlgum || hospedeiros.Count == 0)
                {
                    var aberturas = new FilteredElementCollector(_doc).OfClass(typeof(Opening)).ToElementIds();
                    if (aberturas.Count > 0) _doc.Delete(aberturas);
                    _log.Info("Abertura retangular do template substituída pelo recorte com a forma da janela.");
                }
                else _log.Aviso("O recorte com a forma especial não pôde ser ligado à parede; a abertura retangular do template foi mantida.");
            }
        }, out var c);
        foreach (var e in c.Erros) _log.Aviso("Recortes: " + e);
    }

    // =================================================================== símbolos 2D

    public void CriarSimbolos()
    {
        EmLotes(_r.Simbolos, 50, "símbolos", lote =>
        {
            foreach (var s in lote) CriarSimbolo(s);
            return () => _log.Simbolos += lote.Count;
        }, s =>
        {
            var ok = Transacao("símbolo " + s.Nome, true, () => CriarSimbolo(s), out var c);
            if (ok) _log.Simbolos++;
            else _log.Aviso($"Símbolo {s.Nome}: {string.Join("; ", c.Erros)}");
        });
    }

    private void CriarSimbolo(Simbolo s)
    {
        var planta = s.Vista == VistaSimbolo.Planta;
        var eixoN = planta ? CoreEixo.Z : CoreEixo.Y;
        var eixos = planta ? (CoreEixo.X, CoreEixo.Y) : (CoreEixo.X, CoreEixo.Z);
        var origem = _origens[eixoN];
        var w = origem.Pos;
        var sp = SketchPlane.Create(_doc, origem.Elem.Id);
        var curvas = Curvas(s.Linhas, eixoN, w, eixos);
        var mae = _doc.OwnerFamily.FamilyCategory;
        var sub = mae == null ? null : SubcategoriaPorNome(mae, planta ? new[] { "Plan Swing", "Giro em planta" } : new[] { "Elevation Swing", "Giro em elevação" });
        var vista = planta ? _planta : _frente;
        var atual = s.Linhas.Inicio;
        var i = 0;
        foreach (Curve curva in curvas)
        {
            var seg = s.Linhas.Segmentos[i++];
            var sc = _doc.FamilyCreate.NewSymbolicCurve(curva, sp);
            if (sub != null)
            {
                try { sc.Subcategory = sub.GetGraphicsStyle(GraphicsStyleType.Projection); } catch { /* estilo indisponível */ }
            }
            if (s.Visivel != null) AssociarVisibilidade(sc, s.Visivel);
            // travamento das linhas alinhadas aos eixos (melhor esforço)
            if (vista != null && seg is SegLinha && sc.GeometryCurve.Reference != null)
            {
                string? plano = atual.U == seg.Fim.U ? atual.U : atual.V == seg.Fim.V ? atual.V : null;
                if (plano != null)
                {
                    try
                    {
                        var d = _doc.FamilyCreate.NewAlignment(vista, RefPlano(plano), sc.GeometryCurve.Reference);
                        d.IsLocked = true;
                    }
                    catch { /* símbolo mantido sem travamento */ }
                }
            }
            atual = seg.Fim;
        }
    }

    // =================================================================== tipos

    public void CriarTipos()
    {
        var nomesExistentes = Fm.Types.Cast<FamilyType>().Select(t => t.Name).ToHashSet();
        Transacao("tipos", false, () =>
        {
            var primeiro = Fm.CurrentType;
            foreach (var t in _r.Tipos.Skip(1))
            {
                FamilyType ft;
                try
                {
                    ft = nomesExistentes.Contains(t.Nome) ? Fm.Types.Cast<FamilyType>().First(x => x.Name == t.Nome) : Fm.NewType(t.Nome);
                }
                catch (Exception ex)
                {
                    _log.Aviso($"Tipo {t.Nome}: {ex.Message}");
                    continue;
                }
                Fm.CurrentType = ft;
                AplicarValores(t);
            }
            if (primeiro != null) Fm.CurrentType = primeiro;
            // remove tipos que vieram do template e não fazem parte da receita
            foreach (var ft in Fm.Types.Cast<FamilyType>().ToList())
            {
                if (_r.Tipos.Any(t => t.Nome == ft.Name) || Fm.Types.Size <= 1) continue;
                try
                {
                    Fm.CurrentType = ft;
                    Fm.DeleteCurrentType();
                }
                catch { /* tipo em uso */ }
            }
            var alvo = Fm.Types.Cast<FamilyType>().FirstOrDefault(t => t.Name == _r.Tipos.FirstOrDefault()?.Nome);
            if (alvo != null) Fm.CurrentType = alvo;
        }, out var c);
        foreach (var e in c.Erros) _log.Aviso("Tipos: " + e);
        _log.Tipos = Fm.Types.Size;
    }

    /// <summary>Grava a especificação (JSON) dentro da família para edição posterior.</summary>
    public void GravarEspecificacao(string json)
    {
        ColetorFalhas.Executar(_doc, "especificação", false, () =>
        {
            var fp = Fm.get_Parameter("Vetra_Especificacao") ?? Fm.AddParameter("Vetra_Especificacao", GroupTypeId.IdentityData, SpecTypeId.String.Text, false);
            var atual = Fm.CurrentType;
            foreach (FamilyType t in Fm.Types)
            {
                Fm.CurrentType = t;
                Fm.Set(fp, json);
            }
            if (atual != null) Fm.CurrentType = atual;
        }, out _);
    }

    /// <summary>Ativa cada tipo e regenera, registrando os tipos que não flexionam.</summary>
    public void TestarTipos()
    {
        var atual = Fm.CurrentType?.Name;
        foreach (var t in Fm.Types.Cast<FamilyType>().ToList())
        {
            var ok = ColetorFalhas.Executar(_doc, "teste do tipo " + t.Name, true, () =>
            {
                Fm.CurrentType = t;
                _doc.Regenerate();
            }, out var c);
            if (!ok)
            {
                _log.TiposComFalha++;
                _log.Aviso($"Tipo '{t.Name}' não flexionou: {string.Join("; ", c.Erros.Distinct())}");
            }
        }
        if (atual != null)
        {
            ColetorFalhas.Executar(_doc, "restaurar tipo", false, () =>
            {
                var ft = Fm.Types.Cast<FamilyType>().FirstOrDefault(x => x.Name == atual);
                if (ft != null) Fm.CurrentType = ft;
            }, out _);
        }
    }
}
