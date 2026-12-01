using Vetra.Core.Expressoes;

namespace Vetra.Core.Modelo;

/// <summary>Avalia parâmetros, fórmulas e posições de planos de uma receita para um tipo.</summary>
public sealed class AvaliacaoReceita
{
    private readonly Receita _r;
    private readonly Dictionary<string, Parametro> _params;
    private readonly Dictionary<string, double> _diretos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Valor> _cache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _planos = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pilha = new(StringComparer.Ordinal);

    private AvaliacaoReceita(Receita r)
    {
        _r = r;
        _params = r.Parametros.GroupBy(p => p.Nome).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
    }

    public Receita Receita => _r;

    /// <param name="tipo">Tipo cujos valores sobrescrevem os padrões.</param>
    /// <param name="sobrescritas">Valores lidos do Revit (por exemplo, parâmetros nativos de relatório).</param>
    public static AvaliacaoReceita Avaliar(Receita r, TipoFamilia? tipo = null, IReadOnlyDictionary<string, double>? sobrescritas = null)
    {
        var a = new AvaliacaoReceita(r);
        foreach (var p in r.Parametros)
            if (p.Formula == null) a._diretos[p.Nome] = p.Padrao;
        if (tipo != null)
            foreach (var kv in tipo.Valores)
                if (a._params.TryGetValue(kv.Key, out var p) && p.Formula == null) a._diretos[kv.Key] = kv.Value;
        if (sobrescritas != null)
            foreach (var kv in sobrescritas) a._diretos[kv.Key] = kv.Value;
        return a;
    }

    public static Unidade UnidadeDe(TipoParametro t) => t switch
    {
        TipoParametro.Comprimento => Unidade.Distancia,
        TipoParametro.Angulo => Unidade.Ang,
        TipoParametro.Inteiro or TipoParametro.Numero => Unidade.Numero,
        TipoParametro.SimNao => Unidade.Booleano,
        _ => throw new ErroExpressao($"Parâmetros do tipo {t} não podem ser usados em fórmulas."),
    };

    public Valor Parametro(string nome)
    {
        if (_cache.TryGetValue(nome, out var v)) return v;
        if (!_params.TryGetValue(nome, out var p)) throw new ErroExpressao($"Parâmetro '{nome}' não existe.");
        var u = UnidadeDe(p.Tipo);
        if (p.Formula == null)
        {
            v = new Valor(_diretos.TryGetValue(nome, out var d) ? d : p.Padrao, u);
        }
        else
        {
            if (!_pilha.Add(nome)) throw new ErroExpressao($"Referência circular envolvendo '{nome}'.");
            try
            {
                v = Expressao.Avaliar(p.Formula, Parametro);
            }
            finally
            {
                _pilha.Remove(nome);
            }
            if (v.U != u) throw new ErroExpressao($"Fórmula de '{nome}' resulta em {v.U}, esperado {u}.");
            if (p.Tipo == TipoParametro.Inteiro) v = v with { V = Math.Round(v.V) };
        }
        _cache[nome] = v;
        return v;
    }

    public double Numero(string nome) => Parametro(nome).V;

    public Valor Avaliar(string formula) => Expressao.Avaliar(formula, Parametro);

    public bool Condicao(string? formula)
    {
        if (string.IsNullOrWhiteSpace(formula)) return true;
        var v = Avaliar(formula);
        if (!v.U.Logico) throw new ErroExpressao($"Condição \"{formula}\" não é sim/não.");
        return v.V != 0;
    }

    public double Comprimento(string formula)
    {
        var v = Avaliar(formula);
        if (v.U != Unidade.Distancia) throw new ErroExpressao($"\"{formula}\" resulta em {v.U}, esperado comprimento.");
        return v.V;
    }

    /// <summary>Posição absoluta do plano (mm) em relação à origem do seu eixo.</summary>
    public double Posicao(string plano)
    {
        if (Receita.EhOrigem(plano)) return 0;
        if (_planos.TryGetValue(plano, out var x)) return x;
        var p = _r.PlanoPorNome(plano) ?? throw new ErroExpressao($"Plano '{plano}' não existe.");
        if (!_pilha.Add("plano:" + plano)) throw new ErroExpressao($"Cadeia circular de planos em '{plano}'.");
        try
        {
            x = (p.Base == null ? 0 : Posicao(p.Base)) + Comprimento(p.Deslocamento);
        }
        finally
        {
            _pilha.Remove("plano:" + plano);
        }
        _planos[plano] = x;
        return x;
    }

    public (double U, double V) Ponto(Vertice v) => (Posicao(v.U), Posicao(v.V));
}

/// <summary>Geometria 2D de contornos (usada na validação e na criação no Revit).</summary>
public static class Geometria2D
{
    public readonly record struct P(double U, double V)
    {
        public static P operator +(P a, P b) => new(a.U + b.U, a.V + b.V);
        public static P operator -(P a, P b) => new(a.U - b.U, a.V - b.V);
        public static P operator *(P a, double k) => new(a.U * k, a.V * k);
        public double Norma => Math.Sqrt(U * U + V * V);
    }

    /// <summary>Centro e ponto médio de um arco definido por extremidades, raio e lado de bojo.</summary>
    public static (P Centro, P Meio) Arco(P a, P b, double raio, LadoArco lado, bool maior)
    {
        var d = b - a;
        var corda = d.Norma;
        if (corda < 1e-9) throw new ErroExpressao("Arco com extremidades coincidentes.");
        if (raio < corda / 2 - 1e-6) throw new ErroExpressao($"Raio {raio:0.##} menor que metade da corda {corda / 2:0.##}.");
        var h = Math.Sqrt(Math.Max(0, raio * raio - corda * corda / 4));
        var n = new P(-d.V / corda, d.U / corda); // normal à esquerda
        var s = lado == LadoArco.Esquerda ? 1.0 : -1.0;
        var m = (a + b) * 0.5;
        var centro = maior ? m + n * (s * h) : m - n * (s * h);
        var meio = centro + n * (s * raio);
        return (centro, meio);
    }

    /// <summary>Pontos amostrados do contorno (arcos discretizados).</summary>
    public static List<P> Amostrar(Contorno c, AvaliacaoReceita a, int passosArco = 16)
    {
        var pts = new List<P>();
        var atual = Pt(a, c.Inicio);
        pts.Add(atual);
        foreach (var s in c.Segmentos)
        {
            var fim = Pt(a, s.Fim);
            if (s is SegArco arco)
            {
                var r = a.Comprimento(arco.Raio);
                var (centro, meio) = Arco(atual, fim, r, arco.Lado, arco.Maior);
                var a0 = Math.Atan2(atual.V - centro.V, atual.U - centro.U);
                var a1 = Math.Atan2(fim.V - centro.V, fim.U - centro.U);
                var am = Math.Atan2(meio.V - centro.V, meio.U - centro.U);
                // escolhe o sentido que passa pelo ponto médio
                var ccw = Normalizar(a1 - a0);
                var ccwMeio = Normalizar(am - a0);
                var varredura = ccwMeio <= ccw ? ccw : ccw - 2 * Math.PI;
                for (var i = 1; i < passosArco; i++)
                {
                    var t = a0 + varredura * i / passosArco;
                    pts.Add(new P(centro.U + r * Math.Cos(t), centro.V + r * Math.Sin(t)));
                }
            }
            if (s.Fim != c.Inicio) pts.Add(fim);
            atual = fim;
        }
        return pts;
    }

    private static double Normalizar(double ang)
    {
        while (ang < 0) ang += 2 * Math.PI;
        while (ang >= 2 * Math.PI) ang -= 2 * Math.PI;
        return ang;
    }

    public static P Pt(AvaliacaoReceita a, Vertice v) => new(a.Posicao(v.U), a.Posicao(v.V));

    public static double Area(IReadOnlyList<P> pts)
    {
        double s = 0;
        for (var i = 0; i < pts.Count; i++)
        {
            var p = pts[i];
            var q = pts[(i + 1) % pts.Count];
            s += p.U * q.V - q.U * p.V;
        }
        return s / 2;
    }

    public static bool Dentro(P p, IReadOnlyList<P> poli)
    {
        var dentro = false;
        for (int i = 0, j = poli.Count - 1; i < poli.Count; j = i++)
        {
            if ((poli[i].V > p.V) != (poli[j].V > p.V) &&
                p.U < (poli[j].U - poli[i].U) * (p.V - poli[i].V) / (poli[j].V - poli[i].V) + poli[i].U)
                dentro = !dentro;
        }
        return dentro;
    }

    /// <summary>Verifica se segmentos não adjacentes do polígono se cruzam.</summary>
    public static bool AutoIntersecta(IReadOnlyList<P> pts)
    {
        var n = pts.Count;
        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
        {
            if (j == i + 1 || (i == 0 && j == n - 1)) continue;
            if (Cruzam(pts[i], pts[(i + 1) % n], pts[j], pts[(j + 1) % n])) return true;
        }
        return false;
    }

    private static bool Cruzam(P a, P b, P c, P d)
    {
        static double Cr(P o, P p, P q) => (p.U - o.U) * (q.V - o.V) - (p.V - o.V) * (q.U - o.U);
        var d1 = Cr(c, d, a);
        var d2 = Cr(c, d, b);
        var d3 = Cr(a, b, c);
        var d4 = Cr(a, b, d);
        const double eps = 1e-7;
        return ((d1 > eps && d2 < -eps) || (d1 < -eps && d2 > eps)) && ((d3 > eps && d4 < -eps) || (d3 < -eps && d4 > eps));
    }
}
