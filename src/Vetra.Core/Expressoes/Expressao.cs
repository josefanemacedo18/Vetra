using System.Globalization;
using System.Text;

namespace Vetra.Core.Expressoes;

/// <summary>Unidade dimensional de um valor de fórmula (compatível com as regras do Revit).</summary>
public readonly record struct Unidade(int Comprimento, int Angulo, bool Logico)
{
    public static readonly Unidade Numero = new(0, 0, false);
    public static readonly Unidade Distancia = new(1, 0, false);
    public static readonly Unidade Ang = new(0, 1, false);
    public static readonly Unidade Booleano = new(0, 0, true);

    public override string ToString() => Logico
        ? "sim/não"
        : (Comprimento, Angulo) switch
        {
            (0, 0) => "número",
            (1, 0) => "comprimento",
            (2, 0) => "área",
            (3, 0) => "volume",
            (0, 1) => "ângulo",
            _ => $"comprimento^{Comprimento}·ângulo^{Angulo}",
        };
}

public readonly record struct Valor(double V, Unidade U);

public sealed class ErroExpressao(string mensagem) : Exception(mensagem);

public abstract record No;
public sealed record NoNumero(double Valor) : No;
/// <summary>Comprimento literal em milímetros (impresso como "80mm", sintaxe aceita pelas fórmulas do Revit).</summary>
public sealed record NoMedida(double Mm) : No;
public sealed record NoRef(string Nome) : No;
public sealed record NoNegativo(No A) : No;
public sealed record NoBinario(string Op, No A, No B) : No;
public sealed record NoFuncao(string Nome, IReadOnlyList<No> Args) : No;

/// <summary>
/// Analisador, impressor canônico e avaliador de fórmulas no subconjunto aceito pelo Revit:
/// + - * / ^, comparações &lt; &gt; =, if(), and(), or(), not() e funções matemáticas.
/// Comprimentos são avaliados em milímetros e ângulos em graus.
/// </summary>
public static class Expressao
{
    public static readonly IReadOnlySet<string> FuncoesRevit = new HashSet<string>(StringComparer.Ordinal)
    {
        "if", "and", "or", "not", "sin", "cos", "tan", "asin", "acos", "atan",
        "sqrt", "abs", "round", "roundup", "rounddown", "exp", "ln", "log", "pi",
    };

    // ---------------------------------------------------------------- análise

    public static No Analisar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) throw new ErroExpressao("Fórmula vazia.");
        var p = new Analisador(texto);
        var no = p.Comparacao();
        p.ExigirFim();
        return no;
    }

    private sealed class Analisador(string t)
    {
        private int _i;

        private void Espacos() { while (_i < t.Length && char.IsWhiteSpace(t[_i])) _i++; }

        private char Espiar() { Espacos(); return _i < t.Length ? t[_i] : '\0'; }

        public void ExigirFim()
        {
            if (Espiar() != '\0') throw new ErroExpressao($"Caractere inesperado '{t[_i]}' na posição {_i + 1} de \"{t}\".");
        }

        private void Exigir(char c)
        {
            if (Espiar() != c) throw new ErroExpressao($"Esperado '{c}' na posição {_i + 1} de \"{t}\".");
            _i++;
        }

        public No Comparacao()
        {
            var a = Soma();
            var c = Espiar();
            if (c is '<' or '>' or '=')
            {
                _i++;
                var b = Soma();
                return new NoBinario(c.ToString(), a, b);
            }
            return a;
        }

        private No Soma()
        {
            var a = Produto();
            while (true)
            {
                var c = Espiar();
                if (c is not ('+' or '-')) return a;
                _i++;
                a = new NoBinario(c.ToString(), a, Produto());
            }
        }

        private No Produto()
        {
            var a = Unario();
            while (true)
            {
                var c = Espiar();
                if (c is not ('*' or '/')) return a;
                _i++;
                a = new NoBinario(c.ToString(), a, Unario());
            }
        }

        private No Unario()
        {
            var c = Espiar();
            if (c == '-') { _i++; return new NoNegativo(Unario()); }
            if (c == '+') { _i++; return Unario(); }
            return Potencia();
        }

        private No Potencia()
        {
            var b = Primario();
            if (Espiar() == '^')
            {
                _i++;
                return new NoBinario("^", b, Unario());
            }
            return b;
        }

        private No Primario()
        {
            var c = Espiar();
            if (c == '(')
            {
                _i++;
                var e = Comparacao();
                Exigir(')');
                return e;
            }
            if (char.IsDigit(c) || c == '.')
            {
                var ini = _i;
                while (_i < t.Length && (char.IsDigit(t[_i]) || t[_i] == '.')) _i++;
                var s = t[ini.._i];
                if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                    throw new ErroExpressao($"Número inválido \"{s}\" em \"{t}\".");
                // sufixo de unidade: 80mm ou 80 mm
                var j = _i;
                while (j < t.Length && t[j] == ' ') j++;
                if (j + 1 < t.Length && t[j] == 'm' && t[j + 1] == 'm' && (j + 2 == t.Length || !(char.IsLetterOrDigit(t[j + 2]) || t[j + 2] == '_')))
                {
                    _i = j + 2;
                    return new NoMedida(v);
                }
                return new NoNumero(v);
            }
            if (char.IsLetter(c) || c == '_')
            {
                var ini = _i;
                while (_i < t.Length && (char.IsLetterOrDigit(t[_i]) || t[_i] == '_')) _i++;
                var nome = t[ini.._i];
                if (Espiar() == '(')
                {
                    _i++;
                    var args = new List<No>();
                    if (Espiar() != ')')
                    {
                        args.Add(Comparacao());
                        while (Espiar() == ',') { _i++; args.Add(Comparacao()); }
                    }
                    Exigir(')');
                    return new NoFuncao(nome, args);
                }
                return new NoRef(nome);
            }
            throw new ErroExpressao(c == '\0'
                ? $"Fórmula incompleta: \"{t}\"."
                : $"Caractere inesperado '{c}' na posição {_i + 1} de \"{t}\".");
        }
    }

    // ---------------------------------------------------------------- impressão

    public static string Imprimir(No no) => Imprimir(no, 0);

    private static int Precedencia(No no) => no switch
    {
        NoBinario { Op: "<" or ">" or "=" } => 1,
        NoBinario { Op: "+" or "-" } => 2,
        NoBinario { Op: "*" or "/" } => 3,
        NoNegativo => 4,
        NoNumero n when n.Valor < 0 => 4,
        NoMedida m when m.Mm < 0 => 4,
        NoBinario { Op: "^" } => 5,
        _ => 6,
    };

    private static string Imprimir(No no, int minimo)
    {
        var s = no switch
        {
            NoNumero n => Numero(n.Valor),
            NoMedida m => Numero(m.Mm) + "mm",
            NoRef r => r.Nome,
            // "-(x ^ 2)": a precedência do sinal diante da potência varia entre calculadoras; os parênteses evitam ambiguidade
            NoNegativo u => "-" + Imprimir(u.A, u.A is NoBinario { Op: "^" } ? 7 : 4),
            NoFuncao f => f.Nome + "(" + string.Join(", ", f.Args.Select(a => Imprimir(a, 0))) + ")",
            NoBinario b => b.Op switch
            {
                "^" => Imprimir(b.A, 6) + " ^ " + Imprimir(b.B, 6),
                "-" or "/" => Imprimir(b.A, Precedencia(b)) + $" {b.Op} " + Imprimir(b.B, Direito(b.B, Precedencia(b) + 1)),
                "<" or ">" or "=" => Imprimir(b.A, 2) + $" {b.Op} " + Imprimir(b.B, Direito(b.B, 2)),
                _ => Imprimir(b.A, Precedencia(b)) + $" {b.Op} " + Imprimir(b.B, Direito(b.B, Precedencia(b))),
            },
            _ => throw new InvalidOperationException(),
        };
        return Precedencia(no) < minimo ? "(" + s + ")" : s;
    }

    // operando direito negativo sempre entre parênteses: "a * (-b)" em vez de "a * -b"
    private static int Direito(No no, int minimo) => no is NoNegativo || no is NoNumero { Valor: < 0 } || no is NoMedida { Mm: < 0 } ? 7 : minimo;

    public static string Numero(double v)
    {
        if (Math.Abs(v - Math.Round(v)) < 1e-12 && Math.Abs(v) < 1e15)
            return ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
        return v.ToString("R", CultureInfo.InvariantCulture);
    }

    // ---------------------------------------------------------------- canonização

    /// <summary>Normaliza a fórmula: agrupa termos lineares, cancela opostos e remove parênteses supérfluos.</summary>
    public static string Canonica(string texto) => Imprimir(Normalizar(Analisar(texto)));

    public static No Normalizar(No no) => Linear.DeNo(no).ParaNo();

    /// <summary>Divide uma expressão de comprimento em parte variável (nula se não houver) e constante em mm.</summary>
    public static (No? Variavel, double Mm) SepararMedida(No no) => Linear.DeNo(no).SepararMedida();

    private static readonly NoMedida MilimetroUnitario = new(1);

    /// <summary>Combinação linear Σ coef·termo com coeficientes racionais.</summary>
    private sealed class Linear
    {
        private readonly SortedDictionary<string, (Racional C, No T)> _termos = new(StringComparer.Ordinal);
        private Racional _const = Racional.Zero;

        public static Linear Constante(Racional r) => new() { _const = r };

        public static Linear Termo(No t)
        {
            var l = new Linear();
            l._termos[Imprimir(t)] = (Racional.Um, t);
            return l;
        }

        public bool EhConstante => _termos.Count == 0;

        /// <summary>Separa a parte em milímetros constantes (termos "k·1mm") do restante.</summary>
        public (No? Variavel, double Mm) SepararMedida()
        {
            var resto = new Linear { _const = _const };
            var mm = 0.0;
            foreach (var kv in _termos)
            {
                if (kv.Value.T == MilimetroUnitario) mm = (double)kv.Value.C.Num / kv.Value.C.Den;
                else resto._termos[kv.Key] = kv.Value;
            }
            return (resto._termos.Count == 0 && resto._const.EhZero ? null : resto.ParaNo(), mm);
        }
        public Racional ValorConstante => _const;

        public static Linear Somar(Linear a, Linear b, Racional fatorB)
        {
            var r = new Linear { _const = a._const + b._const * fatorB };
            foreach (var kv in a._termos) r._termos[kv.Key] = kv.Value;
            foreach (var kv in b._termos)
            {
                var c = kv.Value.C * fatorB;
                if (r._termos.TryGetValue(kv.Key, out var ex)) c = ex.C + c;
                if (c.EhZero) r._termos.Remove(kv.Key); else r._termos[kv.Key] = (c, kv.Value.T);
            }
            return r;
        }

        public Linear Escalar(Racional f)
        {
            var r = new Linear { _const = _const * f };
            if (f.EhZero) return r;
            foreach (var kv in _termos) r._termos[kv.Key] = (kv.Value.C * f, kv.Value.T);
            return r;
        }

        public static Linear DeNo(No no)
        {
            switch (no)
            {
                case NoNumero n when Racional.TentarDe(n.Valor, out var r):
                    return Constante(r);
                case NoNumero n:
                    return Termo(n);
                case NoMedida m when Racional.TentarDe(m.Mm, out var rm):
                    return Termo(MilimetroUnitario).Escalar(rm);
                case NoMedida m:
                    return Termo(m);
                case NoRef:
                    return Termo(no);
                case NoNegativo u:
                    return DeNo(u.A).Escalar(-Racional.Um);
                case NoBinario { Op: "+" } b:
                    return Somar(DeNo(b.A), DeNo(b.B), Racional.Um);
                case NoBinario { Op: "-" } b:
                    return Somar(DeNo(b.A), DeNo(b.B), -Racional.Um);
                case NoBinario { Op: "*" } b:
                {
                    var la = DeNo(b.A);
                    var lb = DeNo(b.B);
                    if (la.EhConstante) return lb.Escalar(la._const);
                    if (lb.EhConstante) return la.Escalar(lb._const);
                    return Termo(new NoBinario("*", la.ParaNo(), lb.ParaNo()));
                }
                case NoBinario { Op: "/" } b:
                {
                    var la = DeNo(b.A);
                    var lb = DeNo(b.B);
                    if (lb.EhConstante && !lb._const.EhZero) return la.Escalar(lb._const.Inverso());
                    return Termo(new NoBinario("/", la.ParaNo(), lb.ParaNo()));
                }
                case NoBinario b:
                    return Termo(new NoBinario(b.Op, DeNo(b.A).ParaNo(), DeNo(b.B).ParaNo()));
                case NoFuncao f:
                    return Termo(new NoFuncao(f.Nome, f.Args.Select(a => DeNo(a).ParaNo()).ToList()));
                default:
                    throw new InvalidOperationException();
            }
        }

        public No ParaNo()
        {
            No? acc = null;
            // termos em mm por último, como as constantes: "Largura - 80mm"
            foreach (var (c, t) in _termos.Values.OrderBy(x => x.T == MilimetroUnitario))
            {
                var abs = c.Abs();
                No termo = t;
                if (t == MilimetroUnitario) termo = new NoMedida(abs.Num);
                else if (abs.Num != 1) termo = new NoBinario("*", new NoNumero(abs.Num), termo);
                if (abs.Den != 1) termo = new NoBinario("/", termo, new NoNumero(abs.Den));
                if (acc == null) acc = c.Negativo ? new NoNegativo(termo) : termo;
                else acc = new NoBinario(c.Negativo ? "-" : "+", acc, termo);
            }
            if (!_const.EhZero || acc == null)
            {
                No k = _const.Den == 1
                    ? new NoNumero(Math.Abs((double)_const.Num))
                    : new NoBinario("/", new NoNumero(Math.Abs((double)_const.Num)), new NoNumero(_const.Den));
                if (acc == null) return _const.Negativo ? new NoNegativo(k) : k;
                acc = new NoBinario(_const.Negativo ? "-" : "+", acc, k);
            }
            return acc;
        }
    }

    private readonly record struct Racional(long Num, long Den)
    {
        public static readonly Racional Zero = new(0, 1);
        public static readonly Racional Um = new(1, 1);
        public bool EhZero => Num == 0;
        public bool Negativo => Num < 0;

        public static Racional Criar(long n, long d)
        {
            if (d == 0) throw new DivideByZeroException();
            if (d < 0) { n = -n; d = -d; }
            var g = Mdc(Math.Abs(n), d);
            return g == 0 ? Zero : new Racional(n / g, d / g);
        }

        private static long Mdc(long a, long b) { while (b != 0) (a, b) = (b, a % b); return a; }

        public static bool TentarDe(double v, out Racional r)
        {
            r = Zero;
            if (Math.Abs(v - Math.Round(v)) < 1e-12 && Math.Abs(v) < 1e12) { r = Criar((long)Math.Round(v), 1); return true; }
            return false;
        }

        public Racional Abs() => new(Math.Abs(Num), Den);
        public Racional Inverso() => Criar(Den, Num);
        public static Racional operator +(Racional a, Racional b) => Criar(checked(a.Num * b.Den + b.Num * a.Den), checked(a.Den * b.Den));
        public static Racional operator *(Racional a, Racional b) => Criar(checked(a.Num * b.Num), checked(a.Den * b.Den));
        public static Racional operator -(Racional a) => new(-a.Num, a.Den);
    }

    // ---------------------------------------------------------------- utilitários de construção

    public static string Soma(string a, string b) => Canonica($"({a}) + ({b})");
    public static string Sub(string a, string b) => Canonica($"({a}) - ({b})");
    public static string Neg(string a) => Canonica($"-({a})");
    public static string Mul(string a, string b) => Canonica($"({a}) * ({b})");
    public static string Div(string a, string b) => Canonica($"({a}) / ({b})");
    public static string Escala(string a, int num, int den = 1) => Canonica($"({a}) * {num} / {den}");

    /// <summary>Combina condições de visibilidade com and(); valores nulos são ignorados.</summary>
    public static string? E(params string?[] condicoes)
    {
        var c = condicoes.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        return c.Count switch { 0 => null, 1 => c[0], _ => "and(" + string.Join(", ", c) + ")" };
    }

    public static IEnumerable<string> Referencias(No no)
    {
        switch (no)
        {
            case NoRef r: yield return r.Nome; break;
            case NoNegativo u: foreach (var x in Referencias(u.A)) yield return x; break;
            case NoBinario b:
                foreach (var x in Referencias(b.A)) yield return x;
                foreach (var x in Referencias(b.B)) yield return x;
                break;
            case NoFuncao f:
                foreach (var a in f.Args) foreach (var x in Referencias(a)) yield return x;
                break;
        }
    }

    /// <summary>Retorna problemas de compatibilidade com o editor de fórmulas do Revit.</summary>
    public static IEnumerable<string> ProblemasRevit(No no)
    {
        switch (no)
        {
            case NoMedida m when Math.Abs(m.Mm - Math.Round(m.Mm)) > 1e-12:
                yield return $"medida decimal {Numero(m.Mm)}mm (use frações inteiras)";
                break;
            case NoNumero n when Math.Abs(n.Valor - Math.Round(n.Valor)) > 1e-12:
                yield return $"número decimal {Numero(n.Valor)} (use frações inteiras, o separador decimal varia com o idioma do Revit)";
                break;
            case NoFuncao f when !FuncoesRevit.Contains(f.Nome):
                yield return $"função '{f.Nome}' não existe no Revit";
                break;
        }
        var filhos = no switch
        {
            NoNegativo u => new[] { u.A },
            NoBinario b => new[] { b.A, b.B },
            NoFuncao f => f.Args.ToArray(),
            _ => Array.Empty<No>(),
        };
        foreach (var f in filhos) foreach (var p in ProblemasRevit(f)) yield return p;
    }

    // ---------------------------------------------------------------- avaliação

    public static Valor Avaliar(string texto, Func<string, Valor> resolver) => Avaliar(Analisar(texto), resolver);

    public static Valor Avaliar(No no, Func<string, Valor> resolver)
    {
        switch (no)
        {
            case NoNumero n: return new Valor(n.Valor, Unidade.Numero);
            case NoMedida m: return new Valor(m.Mm, Unidade.Distancia);
            case NoRef r: return resolver(r.Nome);
            case NoNegativo u:
            {
                var a = Avaliar(u.A, resolver);
                if (a.U.Logico) throw new ErroExpressao("Sinal negativo aplicado a valor sim/não.");
                return a with { V = -a.V };
            }
            case NoBinario b: return Binario(b, resolver);
            case NoFuncao f: return Funcao(f, resolver);
            default: throw new InvalidOperationException();
        }
    }

    private static Valor Binario(NoBinario b, Func<string, Valor> resolver)
    {
        var a = Avaliar(b.A, resolver);
        var c = Avaliar(b.B, resolver);
        if (a.U.Logico || c.U.Logico)
            throw new ErroExpressao($"Operador '{b.Op}' aplicado a valor sim/não em \"{Imprimir(b)}\".");
        switch (b.Op)
        {
            case "+":
            case "-":
                if (a.U != c.U) throw new ErroExpressao($"Unidades incompatíveis ({a.U} {b.Op} {c.U}) em \"{Imprimir(b)}\".");
                return new Valor(b.Op == "+" ? a.V + c.V : a.V - c.V, a.U);
            case "*":
                return new Valor(a.V * c.V, new Unidade(a.U.Comprimento + c.U.Comprimento, a.U.Angulo + c.U.Angulo, false));
            case "/":
                if (Math.Abs(c.V) < 1e-12) throw new ErroExpressao($"Divisão por zero em \"{Imprimir(b)}\".");
                return new Valor(a.V / c.V, new Unidade(a.U.Comprimento - c.U.Comprimento, a.U.Angulo - c.U.Angulo, false));
            case "^":
            {
                if (c.U != Unidade.Numero) throw new ErroExpressao($"Expoente deve ser número em \"{Imprimir(b)}\".");
                var e = c.V;
                var inteiro = Math.Abs(e - Math.Round(e)) < 1e-12;
                if (a.U != Unidade.Numero && !inteiro) throw new ErroExpressao($"Expoente não inteiro sobre grandeza com unidade em \"{Imprimir(b)}\".");
                var u = a.U == Unidade.Numero ? a.U : new Unidade(a.U.Comprimento * (int)Math.Round(e), a.U.Angulo * (int)Math.Round(e), false);
                return new Valor(Math.Pow(a.V, e), u);
            }
            case "<":
            case ">":
            case "=":
                if (a.U != c.U) throw new ErroExpressao($"Comparação entre unidades diferentes ({a.U} e {c.U}) em \"{Imprimir(b)}\".");
                var r = b.Op switch { "<" => a.V < c.V - 1e-9, ">" => a.V > c.V + 1e-9, _ => Math.Abs(a.V - c.V) <= 1e-9 };
                return new Valor(r ? 1 : 0, Unidade.Booleano);
            default:
                throw new ErroExpressao($"Operador desconhecido '{b.Op}'.");
        }
    }

    private static Valor Funcao(NoFuncao f, Func<string, Valor> resolver)
    {
        void Aridade(int n)
        {
            if (f.Args.Count != n) throw new ErroExpressao($"Função {f.Nome} espera {n} argumento(s).");
        }

        Valor Arg(int i) => Avaliar(f.Args[i], resolver);

        Valor Logico(int i)
        {
            var v = Arg(i);
            if (!v.U.Logico) throw new ErroExpressao($"Função {f.Nome} espera condição sim/não em \"{Imprimir(f.Args[i])}\".");
            return v;
        }

        static double Rad(Valor v) => v.V * Math.PI / 180.0;

        switch (f.Nome)
        {
            case "if":
            {
                Aridade(3);
                var c = Logico(0);
                var a = Arg(1);
                var b = Arg(2);
                if (a.U != b.U) throw new ErroExpressao($"Ramos de if() com unidades diferentes ({a.U} e {b.U}) em \"{Imprimir(f)}\".");
                return c.V != 0 ? a : b;
            }
            case "and":
            case "or":
            {
                if (f.Args.Count < 2) throw new ErroExpressao($"Função {f.Nome} espera pelo menos 2 argumentos.");
                var vs = Enumerable.Range(0, f.Args.Count).Select(Logico).ToList();
                var r = f.Nome == "and" ? vs.All(v => v.V != 0) : vs.Any(v => v.V != 0);
                return new Valor(r ? 1 : 0, Unidade.Booleano);
            }
            case "not":
                Aridade(1);
                return new Valor(Logico(0).V != 0 ? 0 : 1, Unidade.Booleano);
            case "sin":
            case "cos":
            case "tan":
            {
                Aridade(1);
                var a = Arg(0);
                if (a.U != Unidade.Ang && a.U != Unidade.Numero) throw new ErroExpressao($"{f.Nome} espera ângulo.");
                var r = Rad(a);
                return new Valor(f.Nome == "sin" ? Math.Sin(r) : f.Nome == "cos" ? Math.Cos(r) : Math.Tan(r), Unidade.Numero);
            }
            case "asin":
            case "acos":
            case "atan":
            {
                Aridade(1);
                var a = Arg(0);
                if (a.U != Unidade.Numero) throw new ErroExpressao($"{f.Nome} espera número adimensional.");
                var r = f.Nome == "asin" ? Math.Asin(a.V) : f.Nome == "acos" ? Math.Acos(a.V) : Math.Atan(a.V);
                return new Valor(r * 180.0 / Math.PI, Unidade.Ang);
            }
            case "sqrt":
            {
                Aridade(1);
                var a = Arg(0);
                if (a.U.Comprimento % 2 != 0 || a.U.Angulo % 2 != 0) throw new ErroExpressao($"sqrt de grandeza com unidade ímpar em \"{Imprimir(f)}\".");
                if (a.V < 0) throw new ErroExpressao($"Raiz de número negativo em \"{Imprimir(f)}\".");
                return new Valor(Math.Sqrt(a.V), new Unidade(a.U.Comprimento / 2, a.U.Angulo / 2, false));
            }
            case "abs":
                Aridade(1);
                var x = Arg(0);
                return x with { V = Math.Abs(x.V) };
            case "round":
            case "roundup":
            case "rounddown":
            {
                Aridade(1);
                var a = Arg(0);
                if (a.U != Unidade.Numero) throw new ErroExpressao($"{f.Nome} deve ser usado com números adimensionais nesta biblioteca.");
                var v = f.Nome == "round" ? Math.Round(a.V, MidpointRounding.AwayFromZero) : f.Nome == "roundup" ? Math.Ceiling(a.V) : Math.Floor(a.V);
                return new Valor(v, Unidade.Numero);
            }
            case "exp":
            case "ln":
            case "log":
            {
                Aridade(1);
                var a = Arg(0);
                if (a.U != Unidade.Numero) throw new ErroExpressao($"{f.Nome} espera número adimensional.");
                return new Valor(f.Nome == "exp" ? Math.Exp(a.V) : f.Nome == "ln" ? Math.Log(a.V) : Math.Log10(a.V), Unidade.Numero);
            }
            case "pi":
                Aridade(0);
                return new Valor(Math.PI, Unidade.Numero);
            default:
                throw new ErroExpressao($"Função desconhecida '{f.Nome}'.");
        }
    }

    /// <summary>Substitui nomes de parâmetros (palavra inteira) — usado para mapear parâmetros nativos do modelo.</summary>
    public static string SubstituirNomes(string formula, IReadOnlyDictionary<string, string> mapa)
    {
        if (mapa.Count == 0) return formula;
        var sb = new StringBuilder();
        var i = 0;
        while (i < formula.Length)
        {
            var c = formula[i];
            if (char.IsLetter(c) || c == '_')
            {
                var ini = i;
                while (i < formula.Length && (char.IsLetterOrDigit(formula[i]) || formula[i] == '_')) i++;
                var nome = formula[ini..i];
                var j = i;
                while (j < formula.Length && char.IsWhiteSpace(formula[j])) j++;
                var ehFuncao = j < formula.Length && formula[j] == '(';
                sb.Append(!ehFuncao && mapa.TryGetValue(nome, out var novo) ? novo : nome);
            }
            else if (char.IsDigit(c))
            {
                while (i < formula.Length && (char.IsDigit(formula[i]) || formula[i] == '.')) sb.Append(formula[i++]);
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }
        return sb.ToString();
    }
}
