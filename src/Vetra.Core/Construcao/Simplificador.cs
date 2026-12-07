using Vetra.Core.Expressoes;
using Vetra.Core.Modelo;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Construcao;

/// <summary>Opções da simplificação de receitas.</summary>
public sealed class OpcoesSimplificacao
{
    /// <summary>Parâmetros que continuam editáveis na família além dos essenciais.</summary>
    public HashSet<string> Manter { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Mantém todos os dados BIM, inclusive os pouco usados (URL, código do fabricante, fator solar...).</summary>
    public bool DadosCompletos { get; init; }

    /// <summary>Fórmulas maiores que isto não são incorporadas: o parâmetro intermediário é mantido.</summary>
    public int TamanhoMaximoFormula { get; init; } = 160;
}

/// <summary>
/// Simplifica uma receita antes de gerar a família: medidas construtivas (espessuras, perfis, folgas, ferragens...)
/// viram constantes dentro das fórmulas, opções desligadas deixam de gerar geometria, planos coincidentes são fundidos
/// e cada plano passa a depender de um único parâmetro (ou de nenhum). A família resultante tem só os parâmetros
/// essenciais (dimensões, materiais, algumas opções e dados BIM) e é muito mais rápida de gerar e de flexionar.
/// </summary>
public static class Simplificador
{
    /// <summary>Opções de visibilidade que continuam como parâmetro sim/não na família simplificada.</summary>
    public static readonly IReadOnlySet<string> VisibilidadeEssencial = new HashSet<string>(StringComparer.Ordinal)
    {
        "Guarnicao", "Soleira", "Peitoril_Externo", "Requadro", "Peitoril_Pedra",
    };

    /// <summary>Dados pouco usados que saem da família simplificada (os textos vão para os parâmetros nativos do Revit).</summary>
    public static readonly IReadOnlySet<string> DadosOpcionais = new HashSet<string>(StringComparer.Ordinal)
    {
        "Usos_Indicados", "Codigo_Fabricante", "URL_Produto", "Fator_Solar",
    };

    /// <summary>Parâmetros lidos pelo plugin pelo nome; nunca são removidos.</summary>
    public static readonly IReadOnlySet<string> Preservados = new HashSet<string>(StringComparer.Ordinal)
    {
        "Vetra_Painel_Original", "Uso", "Tipo_Abertura", "Numero_Folhas",
        // ângulo de abertura: fórmulas intermediárias mantidas deixam as cotas da folha aberta legíveis
        AberturaFolha.Fechada, AberturaFolha.Seno, AberturaFolha.Cosseno,
    };

    private static readonly No Verdadeiro = new NoBinario("=", new NoNumero(1), new NoNumero(1));
    private static readonly No Falso = new NoBinario("=", new NoNumero(1), new NoNumero(0));

    /// <summary>O parâmetro continua na família simplificada?</summary>
    public static bool Essencial(Parametro p, OpcoesSimplificacao op, IReadOnlySet<string> sobrescritos)
    {
        if (p.Embutido != Embutido.Nenhum || p.Instancia || sobrescritos.Contains(p.Nome) || op.Manter.Contains(p.Nome) || Preservados.Contains(p.Nome))
            return true;
        if (p.Tipo == TipoParametro.Angulo) return true;
        return p.Grupo switch
        {
            GrupoParametro.Dimensoes or GrupoParametro.Materiais => true,
            GrupoParametro.Dados or GrupoParametro.Identidade => op.DadosCompletos || !DadosOpcionais.Contains(p.Nome),
            GrupoParametro.Visibilidade => VisibilidadeEssencial.Contains(p.Nome),
            _ => p.Tipo is TipoParametro.Texto or TipoParametro.Material,
        };
    }

    public static Receita Simplificar(Receita original, OpcoesSimplificacao? opcoes = null)
    {
        var op = opcoes ?? new OpcoesSimplificacao();
        var r = original;
        var sobrescritos = r.Tipos.SelectMany(t => t.Valores.Keys).ToHashSet(StringComparer.Ordinal);
        var manter = r.Parametros.Where(p => Essencial(p, op, sobrescritos)).Select(p => p.Nome).ToHashSet(StringComparer.Ordinal);
        var avalPadrao = AvaliacaoReceita.Avaliar(r, r.Tipos.FirstOrDefault());

        // fórmulas intermediárias muito longas continuam como parâmetro (evita fórmulas gigantes no Revit)
        Substituidor sub;
        while (true)
        {
            sub = new Substituidor(r, avalPadrao, manter);
            var longas = r.Parametros
                .Where(p => p.Formula != null && !manter.Contains(p.Nome))
                .Where(p => sub.Expressao(p) is { } e && Referencias(e).Any() && Imprimir(e).Length > op.TamanhoMaximoFormula)
                .Select(p => p.Nome).ToList();
            if (longas.Count == 0) break;
            manter.UnionWith(longas);
        }

        var nova = r.Clonar();
        nova.Parametros.Clear();
        nova.Planos.Clear();
        nova.Formas.Clear();
        nova.Simbolos.Clear();
        nova.Simplificada = true;

        // ------------------------------------------------ parâmetros mantidos (fórmulas com constantes)
        foreach (var p in r.Parametros.Where(p => manter.Contains(p.Nome)))
        {
            var c = Copiar(p);
            if (p.Formula != null)
            {
                var e = sub.Processar(p.Formula);
                if (!Referencias(e).Any() && avalPadrao.Parametro(p.Nome) is var v && p.Tipo != TipoParametro.Angulo)
                {
                    c.Formula = null;
                    c.Padrao = v.V;
                }
                else c.Formula = Texto(e);
            }
            nova.Parametros.Add(c);
        }
        foreach (var p in r.Parametros.Where(p => !manter.Contains(p.Nome) && p.Tipo == TipoParametro.Texto && !string.IsNullOrWhiteSpace(p.PadraoTexto)))
            nova.TextosFixos[p.Nome] = p.PadraoTexto!;

        // ------------------------------------------------ formas e símbolos (nomes de planos originais por enquanto)
        string? Condicao(string? vis, out bool oculta)
        {
            oculta = false;
            if (vis == null) return null;
            var e = sub.Processar(vis);
            if (ConstanteLogica(e) is { } k)
            {
                oculta = !k;
                return null;
            }
            return Texto(e);
        }

        string Raio(string raio) => Texto(sub.Processar(raio));

        var formas = new List<Forma>();
        foreach (var f in r.Formas)
        {
            var vis = Condicao(f.Estilo.Visivel, out var oculta);
            if (oculta) continue;
            formas.Add(Remapear(f, f.Estilo with { Visivel = vis }, n => n, Raio));
        }
        var simbolos = new List<Simbolo>();
        foreach (var s in r.Simbolos)
        {
            var vis = Condicao(s.Visivel, out var oculta);
            if (oculta) continue;
            simbolos.Add(new Simbolo { Nome = s.Nome, Vista = s.Vista, Visivel = vis, Linhas = Contornar(s.Linhas, n => n, Raio) });
        }

        // ------------------------------------------------ planos: fusão e reestruturação
        var usados = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in formas) usados.UnionWith(PlanosDe(f));
        foreach (var s in simbolos) usados.UnionWith(s.Linhas.Vertices().SelectMany(v => new[] { v.U, v.V }));
        usados.RemoveWhere(Receita.EhOrigem);

        var avaliacoes = (r.Tipos.Count > 0 ? Validacao.ValidadorReceita.Cenarios(r).ToList() : new List<TipoFamilia> { new() { Nome = "" } })
            .Select(t => AvaliacaoReceita.Avaliar(r, t)).ToList();
        var planos = new ReestruturacaoPlanos(r, sub, avaliacoes);
        var mapa = planos.Reestruturar(usados);
        nova.Planos.AddRange(planos.Resultado);

        string M(string n) => Receita.EhOrigem(n) ? n : mapa[n];
        foreach (var f in formas) nova.Formas.Add(Remapear(f, f.Estilo, M, x => x));
        foreach (var s in simbolos) nova.Simbolos.Add(new Simbolo { Nome = s.Nome, Vista = s.Vista, Visivel = s.Visivel, Linhas = Contornar(s.Linhas, M, x => x) });

        // ------------------------------------------------ limpeza: materiais e opções sem uso
        var referenciados = new HashSet<string>(StringComparer.Ordinal);
        void Refs(string? formula)
        {
            if (formula != null) referenciados.UnionWith(Referencias(Analisar(formula)));
        }
        foreach (var p in nova.Parametros) Refs(p.Formula);
        foreach (var pl in nova.Planos) Refs(pl.Deslocamento);
        foreach (var f in nova.Formas)
        {
            Refs(f.Estilo.Visivel);
            if (f.Estilo.Material != null) referenciados.Add(f.Estilo.Material);
            foreach (var c in Contornos(f)) foreach (var a in c.Segmentos.OfType<SegArco>()) Refs(a.Raio);
        }
        foreach (var s in nova.Simbolos)
        {
            Refs(s.Visivel);
            foreach (var a in s.Linhas.Segmentos.OfType<SegArco>()) Refs(a.Raio);
        }
        nova.Parametros.RemoveAll(p =>
            !referenciados.Contains(p.Nome) && !op.Manter.Contains(p.Nome) && !Preservados.Contains(p.Nome) && p.Embutido == Embutido.Nenhum
            && !sobrescritos.Contains(p.Nome)
            && (p.Tipo == TipoParametro.Material || p.Grupo is GrupoParametro.Visibilidade or GrupoParametro.Construcao or GrupoParametro.Interno));

        var finais = nova.Parametros.Select(p => p.Nome).ToHashSet(StringComparer.Ordinal);
        foreach (var t in nova.Tipos)
            foreach (var k in t.Valores.Keys.Where(k => !finais.Contains(k)).ToList()) t.Valores.Remove(k);
        return nova;
    }

    // =================================================================== substituição de constantes

    private sealed class Substituidor(Receita r, AvaliacaoReceita aval, IReadOnlySet<string> manter)
    {
        private readonly Dictionary<string, No> _memo = new(StringComparer.Ordinal);

        /// <summary>Expressão (sem parâmetros não essenciais) equivalente ao parâmetro.</summary>
        public No? Expressao(Parametro p)
        {
            if (_memo.TryGetValue(p.Nome, out var e)) return e;
            if (p.Tipo is TipoParametro.Texto or TipoParametro.Material) return null;
            No? res;
            if (p.Formula == null) res = Literal(aval.Parametro(p.Nome));
            else
            {
                res = Processar(p.Formula);
                if (!Referencias(res).Any()) res = Literal(aval.Parametro(p.Nome)) ?? res;
                else if (p.Tipo == TipoParametro.Inteiro) res = new NoFuncao("round", new[] { res });
            }
            if (res == null) return null;
            _memo[p.Nome] = res;
            return res;
        }

        public No Processar(string formula) => Dobrar(Sub(Analisar(formula)));

        private No Sub(No n) => n switch
        {
            NoRef rf when !manter.Contains(rf.Nome) && r.Parametro(rf.Nome) is { } p && Expressao(p) is { } e => e,
            NoNegativo u => new NoNegativo(Sub(u.A)),
            NoBinario b => new NoBinario(b.Op, Sub(b.A), Sub(b.B)),
            NoFuncao f => new NoFuncao(f.Nome, f.Args.Select(Sub).ToList()),
            _ => n,
        };
    }

    /// <summary>Avalia subexpressões constantes e simplifica if/and/or/not com condições conhecidas.</summary>
    public static No Dobrar(No n)
    {
        switch (n)
        {
            case NoNegativo u:
                n = new NoNegativo(Dobrar(u.A));
                break;
            case NoBinario b:
                n = new NoBinario(b.Op, Dobrar(b.A), Dobrar(b.B));
                break;
            case NoFuncao f:
            {
                var args = f.Args.Select(Dobrar).ToList();
                switch (f.Nome)
                {
                    case "if" when args.Count == 3 && ConstanteLogica(args[0]) is { } c:
                        return c ? args[1] : args[2];
                    case "and":
                    case "or":
                    {
                        var neutro = f.Nome == "and";
                        if (args.Any(a => ConstanteLogica(a) == !neutro)) return neutro ? Falso : Verdadeiro;
                        args = args.Where(a => ConstanteLogica(a) != neutro).ToList();
                        if (args.Count == 0) return neutro ? Verdadeiro : Falso;
                        if (args.Count == 1) return args[0];
                        return new NoFuncao(f.Nome, args);
                    }
                    case "not" when args.Count == 1 && ConstanteLogica(args[0]) is { } c:
                        return c ? Falso : Verdadeiro;
                }
                n = new NoFuncao(f.Nome, args);
                break;
            }
        }
        if (n is NoNumero or NoMedida or NoRef || n == Verdadeiro || n == Falso || Referencias(n).Any()) return n;
        try
        {
            // constantes irracionais (raízes, senos) ficam como expressão para não perder precisão
            return Literal(Avaliar(n, nome => throw new ErroExpressao(nome)), aproximar: false) ?? n;
        }
        catch (ErroExpressao)
        {
            return n;
        }
    }

    /// <summary>Valor lógico de uma expressão constante; nulo se depender de parâmetros.</summary>
    public static bool? ConstanteLogica(No n)
    {
        if (Referencias(n).Any()) return null;
        try
        {
            var v = Avaliar(n, nome => throw new ErroExpressao(nome));
            return v.U.Logico ? v.V != 0 : null;
        }
        catch (ErroExpressao)
        {
            return null;
        }
    }

    /// <summary>Literal equivalente a um valor (comprimentos como "80mm", frações inteiras para decimais).</summary>
    public static No? Literal(Valor v, bool aproximar = true)
    {
        if (v.U.Logico) return v.V != 0 ? Verdadeiro : Falso;
        if (v.U == Unidade.Distancia) return Fracao(v.V, x => new NoMedida(x), aproximar);
        if (v.U == Unidade.Numero) return Fracao(v.V, x => new NoNumero(x), aproximar);
        return null;
    }

    private static No? Fracao(double v, Func<double, No> literal, bool aproximar)
    {
        var neg = v < 0;
        var a = Math.Abs(v);
        long num = 0, den = 1;
        var achou = false;
        foreach (var d in new long[] { 1, 2, 3, 4, 5, 6, 8, 10, 12, 16, 20, 25, 32, 40, 50, 64, 100, 1000 })
        {
            var n = a * d;
            if (Math.Abs(n - Math.Round(n)) < 1e-6)
            {
                num = (long)Math.Round(n);
                den = d;
                achou = true;
                break;
            }
        }
        if (!achou)
        {
            if (!aproximar) return null;
            den = 10000;
            num = (long)Math.Round(a * den);
        }
        var g = Mdc(num, den);
        if (g > 1) { num /= g; den /= g; }
        No no = literal(num);
        if (den != 1) no = new NoBinario("/", no, new NoNumero(den));
        return neg && num != 0 ? new NoNegativo(no) : no;
    }

    private static long Mdc(long a, long b)
    {
        while (b != 0) (a, b) = (b, a % b);
        return Math.Max(a, 1);
    }

    private static string Texto(No n) => Imprimir(Normalizar(n));

    // =================================================================== planos

    private sealed class ReestruturacaoPlanos(Receita r, Substituidor sub, List<AvaliacaoReceita> avaliacoes)
    {
        public List<Plano> Resultado { get; } = new();
        private readonly Dictionary<string, string> _grupoPorChave = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _mapa = new(StringComparer.Ordinal);
        private readonly Dictionary<string, No> _abs = new(StringComparer.Ordinal);
        private readonly HashSet<string> _nomes = new(StringComparer.Ordinal);
        private int _aux;

        private No Absoluta(string plano)
        {
            if (Receita.EhOrigem(plano)) return new NoMedida(0);
            if (_abs.TryGetValue(plano, out var a)) return a;
            a = Normalizar(sub.Processar(r.ExpressaoAbsoluta(plano)));
            _abs[plano] = a;
            return a;
        }

        private bool DependeDeInstancia(No abs) =>
            Referencias(abs).Any(n => r.Parametro(n) is { Instancia: true, Tipo: TipoParametro.Angulo });

        private static string Chave(Eixo e, No abs) => e + "|" + Imprimir(abs);

        private static bool Zero(No abs) => !Referencias(abs).Any() && SepararMedida(abs) is { Variavel: null, Mm: var mm } && Math.Abs(mm) < 1e-9;

        /// <summary>A cota com esta fórmula é sempre não nula e do mesmo lado em todos os tipos?</summary>
        private bool Estavel(No expr)
        {
            var texto = Imprimir(expr);
            var sinal = 0;
            foreach (var a in avaliacoes)
            {
                double v;
                try { v = a.Comprimento(texto); }
                catch (ErroExpressao) { return false; }
                if (Math.Abs(v) < Validacao.ValidadorReceita.Tolerancia) return false;
                var s = Math.Sign(v);
                if (sinal != 0 && s != sinal) return false;
                sinal = s;
            }
            return true;
        }

        public Dictionary<string, string> Reestruturar(IEnumerable<string> usados)
        {
            foreach (var p in r.Planos.Where(p => usados.Contains(p.Nome))) Grupo(p.Nome);
            // bases antes dos planos que dependem delas
            var ordenados = new List<Plano>();
            var feitos = new HashSet<string>(StringComparer.Ordinal);
            var porNome = Resultado.ToDictionary(p => p.Nome, StringComparer.Ordinal);
            void Visitar(Plano p)
            {
                if (!feitos.Add(p.Nome)) return;
                if (p.Base != null && porNome.TryGetValue(p.Base, out var b)) Visitar(b);
                ordenados.Add(p);
            }
            foreach (var p in Resultado) Visitar(p);
            Resultado.Clear();
            Resultado.AddRange(ordenados);
            return _mapa;
        }

        /// <summary>Nome do plano (ou origem) que representa a posição de <paramref name="plano"/>.</summary>
        private string Grupo(string plano)
        {
            if (Receita.EhOrigem(plano)) return plano;
            if (_mapa.TryGetValue(plano, out var m)) return m;
            var orig = r.PlanoPorNome(plano)!;
            var abs = Absoluta(plano);
            if (Zero(abs)) return _mapa[plano] = Receita.Origem(orig.Eixo);
            var chave = Chave(orig.Eixo, abs);
            if (_grupoPorChave.TryGetValue(chave, out var rep)) return _mapa[plano] = rep;
            _grupoPorChave[chave] = plano;
            _mapa[plano] = plano;
            _nomes.Add(plano);

            var (variavel, mm) = SepararMedida(abs);
            Plano novo;
            if (DependeDeInstancia(abs))
            {
                // parâmetros de instância (ex.: ângulo de abertura) não são cobertos pelos tipos: mantém a cadeia original,
                // cujas cotas foram construídas para não mudar de lado
                var baseOrig = orig.Base ?? Receita.Origem(orig.Eixo);
                var b = Grupo(baseOrig);
                var desloc = Normalizar(new NoBinario("-", abs, Absoluta(baseOrig)));
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = Receita.EhOrigem(b) ? null : b, Deslocamento = Imprimir(desloc) };
            }
            else if (variavel == null)
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = null, Deslocamento = Imprimir(abs) };
            else if (Math.Abs(mm) < 1e-9 && Estavel(abs))
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = null, Deslocamento = Imprimir(abs) };
            else if (Math.Abs(mm) >= Validacao.ValidadorReceita.Tolerancia && Estavel(variavel) && Puro(orig.Eixo, variavel) is { } puro)
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = puro, Deslocamento = Imprimir(Normalizar(Literal(new Valor(mm, Unidade.Distancia))!)) };
            else if (Estavel(abs))
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = null, Deslocamento = Imprimir(abs) };
            else
            {
                // cadeia original: a cota em relação à base é a mesma da receita validada
                var baseOrig = orig.Base ?? Receita.Origem(orig.Eixo);
                var b = Grupo(baseOrig);
                var desloc = Normalizar(new NoBinario("-", abs, Absoluta(baseOrig)));
                novo = new Plano { Nome = plano, Eixo = orig.Eixo, Base = Receita.EhOrigem(b) ? null : b, Deslocamento = Imprimir(desloc) };
            }
            Resultado.Add(novo);
            return plano;
        }

        /// <summary>Plano na posição da parte variável (sem constantes); reutiliza um plano existente na mesma posição.</summary>
        private string? Puro(Eixo eixo, No variavel)
        {
            var chave = Chave(eixo, variavel);
            if (_grupoPorChave.TryGetValue(chave, out var rep)) return rep;
            // procura um plano da receita exatamente nessa posição
            foreach (var p in r.Planos.Where(p => p.Eixo == eixo))
                if (Chave(eixo, Absoluta(p.Nome)) == chave)
                    return Grupo(p.Nome);
            string nome;
            do nome = $"Ref_{eixo}{++_aux}"; while (_nomes.Contains(nome) || r.PlanoPorNome(nome) != null);
            _nomes.Add(nome);
            _grupoPorChave[chave] = nome;
            Resultado.Add(new Plano { Nome = nome, Eixo = eixo, Base = null, Deslocamento = Imprimir(variavel) });
            return nome;
        }
    }

    // =================================================================== cópia de formas

    private static Parametro Copiar(Parametro p) => new()
    {
        Nome = p.Nome, Tipo = p.Tipo, Instancia = p.Instancia, Formula = p.Formula, Padrao = p.Padrao, PadraoTexto = p.PadraoTexto,
        Grupo = p.Grupo, Descricao = p.Descricao, Embutido = p.Embutido, ColunaDeTipo = p.ColunaDeTipo, Minimo = p.Minimo, Maximo = p.Maximo,
    };

    public static IEnumerable<Contorno> Contornos(Forma f) => f switch
    {
        Extrusao e => new[] { e.Externo }.Concat(e.Furos),
        Revolucao rv => new[] { rv.Perfil },
        Mistura m => new[] { m.PerfilBase, m.PerfilTopo },
        _ => Array.Empty<Contorno>(),
    };

    public static IEnumerable<string> PlanosDe(Forma f)
    {
        foreach (var c in Contornos(f))
        foreach (var v in c.Vertices())
        {
            yield return v.U;
            yield return v.V;
        }
        switch (f)
        {
            case Extrusao e:
                yield return e.Inicio;
                yield return e.Fim;
                break;
            case Revolucao rv:
                yield return rv.EixoX;
                yield return rv.EixoY;
                break;
            case Mistura m:
                yield return m.Base;
                yield return m.Topo;
                break;
        }
    }

    internal static Contorno Contornar(Contorno c, Func<string, string> m, Func<string, string> raio)
    {
        var n = Contorno.Em(m(c.Inicio.U), m(c.Inicio.V));
        foreach (var s in c.Segmentos)
        {
            if (s is SegArco a) n.Arco(m(a.Fim.U), m(a.Fim.V), raio(a.Raio), a.Lado, a.Maior);
            else n.Linha(m(s.Fim.U), m(s.Fim.V));
        }
        return n;
    }

    internal static Forma Remapear(Forma f, EstiloForma estilo, Func<string, string> m, Func<string, string> raio) => f switch
    {
        Extrusao e => new Extrusao
        {
            Nome = e.Nome, Estilo = estilo, Eixo = e.Eixo, Inicio = m(e.Inicio), Fim = m(e.Fim),
            Externo = Contornar(e.Externo, m, raio), Furos = e.Furos.Select(x => Contornar(x, m, raio)).ToList(),
        },
        Revolucao rv => new Revolucao
        {
            Nome = rv.Nome, Estilo = estilo, EixoX = m(rv.EixoX), EixoY = m(rv.EixoY), Perfil = Contornar(rv.Perfil, m, raio),
            AnguloInicio = rv.AnguloInicio, AnguloFim = rv.AnguloFim,
        },
        Mistura mi => new Mistura
        {
            Nome = mi.Nome, Estilo = estilo, Base = m(mi.Base), Topo = m(mi.Topo),
            PerfilBase = Contornar(mi.PerfilBase, m, raio), PerfilTopo = Contornar(mi.PerfilTopo, m, raio),
        },
        _ => throw new NotSupportedException(f.GetType().Name),
    };
}
