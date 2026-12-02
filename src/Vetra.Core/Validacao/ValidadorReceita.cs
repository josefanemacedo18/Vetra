using System.Text.RegularExpressions;
using Vetra.Core.Expressoes;
using Vetra.Core.Modelo;

namespace Vetra.Core.Validacao;

/// <summary>
/// Verifica se uma receita gera uma família consistente em todos os tipos: fórmulas válidas no Revit,
/// unidades coerentes, cotas sempre positivas e do mesmo lado, perfis fechados e não degenerados.
/// </summary>
public static partial class ValidadorReceita
{
    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex NomeValido();

    public const double Tolerancia = 0.5; // mm

    public static List<string> Validar(Receita r)
    {
        var erros = new List<string>();
        void Erro(string m) => erros.Add($"[{r.Id}] {m}");

        // ---------------- nomes
        foreach (var g in r.Parametros.GroupBy(p => p.Nome).Where(g => g.Count() > 1)) Erro($"Parâmetro duplicado '{g.Key}'.");
        foreach (var g in r.Planos.GroupBy(p => p.Nome).Where(g => g.Count() > 1)) Erro($"Plano duplicado '{g.Key}'.");
        foreach (var g in r.Formas.Select(f => f.Nome).Concat(r.Simbolos.Select(s => s.Nome)).GroupBy(n => n).Where(g => g.Count() > 1))
            Erro($"Forma/símbolo duplicado '{g.Key}'.");
        foreach (var p in r.Parametros.Where(p => !NomeValido().IsMatch(p.Nome))) Erro($"Nome de parâmetro inválido '{p.Nome}'.");
        if (r.Tipos.Count == 0) Erro("Receita sem tipos.");
        foreach (var g in r.Tipos.GroupBy(t => t.Nome).Where(g => g.Count() > 1)) Erro($"Tipo duplicado '{g.Key}'.");

        // ---------------- fórmulas
        var formulas = new List<(string Onde, string Formula, Unidade? Esperada)>();
        foreach (var p in r.Parametros.Where(p => p.Formula != null))
        {
            Unidade? u = null;
            try { u = AvaliacaoReceita.UnidadeDe(p.Tipo); } catch (ErroExpressao e) { Erro($"Parâmetro '{p.Nome}': {e.Message}"); }
            formulas.Add(($"parâmetro '{p.Nome}'", p.Formula!, u));
        }
        foreach (var pl in r.Planos) formulas.Add(($"plano '{pl.Nome}'", pl.Deslocamento, Unidade.Distancia));
        foreach (var f in r.Formas)
        {
            if (f.Estilo.Visivel != null) formulas.Add(($"visibilidade de '{f.Nome}'", f.Estilo.Visivel, Unidade.Booleano));
            foreach (var c in Contornos(f))
            foreach (var s in c.Segmentos.OfType<SegArco>())
                formulas.Add(($"raio em '{f.Nome}'", s.Raio, Unidade.Distancia));
        }
        foreach (var s in r.Simbolos)
        {
            if (s.Visivel != null) formulas.Add(($"visibilidade de '{s.Nome}'", s.Visivel, Unidade.Booleano));
            foreach (var a in s.Linhas.Segmentos.OfType<SegArco>()) formulas.Add(($"raio em '{s.Nome}'", a.Raio, Unidade.Distancia));
        }

        var nomesParam = r.Parametros.ToDictionary(p => p.Nome, p => p);
        foreach (var (onde, formula, _) in formulas)
        {
            try
            {
                var no = Expressao.Analisar(formula);
                foreach (var prob in Expressao.ProblemasRevit(no)) Erro($"{onde}: {prob} em \"{formula}\".");
                foreach (var refNome in Expressao.Referencias(no))
                {
                    if (!nomesParam.TryGetValue(refNome, out var pr)) Erro($"{onde}: parâmetro '{refNome}' inexistente em \"{formula}\".");
                    else if (pr.Tipo is TipoParametro.Material or TipoParametro.Texto) Erro($"{onde}: '{refNome}' não pode ser usado em fórmula.");
                }
            }
            catch (ErroExpressao e) { Erro($"{onde}: {e.Message}"); }
        }

        // ---------------- referências estruturais
        foreach (var pl in r.Planos.Where(p => p.Base != null))
        {
            var eb = r.EixoDoPlano(pl.Base!);
            if (eb == null) Erro($"Plano '{pl.Nome}' tem base inexistente '{pl.Base}'.");
            else if (eb != pl.Eixo) Erro($"Plano '{pl.Nome}' ({pl.Eixo}) tem base '{pl.Base}' de outro eixo.");
        }

        void ExigirPlano(string onde, string plano, Eixo eixo)
        {
            var e = r.EixoDoPlano(plano);
            if (e == null) Erro($"{onde}: plano '{plano}' inexistente.");
            else if (e != eixo) Erro($"{onde}: plano '{plano}' é do eixo {e}, esperado {eixo}.");
        }

        void ExigirContorno(string onde, Contorno c, Eixo u, Eixo v, bool fechado)
        {
            foreach (var vert in c.Vertices())
            {
                ExigirPlano(onde, vert.U, u);
                ExigirPlano(onde, vert.V, v);
            }
            if (fechado && !c.Fechado) Erro($"{onde}: contorno não está fechado.");
            if (c.Segmentos.Count == 0) Erro($"{onde}: contorno vazio.");
        }

        foreach (var f in r.Formas)
        {
            var onde = $"forma '{f.Nome}'";
            if (f.Estilo.Material != null)
            {
                if (!nomesParam.TryGetValue(f.Estilo.Material, out var m)) Erro($"{onde}: material '{f.Estilo.Material}' inexistente.");
                else if (m.Tipo != TipoParametro.Material) Erro($"{onde}: '{f.Estilo.Material}' não é parâmetro de material.");
            }
            if (f.Estilo.Vazio && f.Estilo.Visivel != null) Erro($"{onde}: vazios não aceitam parâmetro de visibilidade no Revit.");
            switch (f)
            {
                case Extrusao e:
                {
                    ExigirPlano(onde, e.Inicio, e.Eixo);
                    ExigirPlano(onde, e.Fim, e.Eixo);
                    var (u, v) = Receita.EixosDoPerfil(e.Eixo);
                    ExigirContorno(onde, e.Externo, u, v, true);
                    foreach (var furo in e.Furos) ExigirContorno(onde + " (furo)", furo, u, v, true);
                    break;
                }
                case Revolucao rv:
                    ExigirPlano(onde, rv.EixoX, Eixo.X);
                    ExigirPlano(onde, rv.EixoY, Eixo.Y);
                    ExigirContorno(onde, rv.Perfil, Eixo.X, Eixo.Z, true);
                    break;
                case Mistura m:
                    ExigirPlano(onde, m.Base, Eixo.Z);
                    ExigirPlano(onde, m.Topo, Eixo.Z);
                    ExigirContorno(onde + " (base)", m.PerfilBase, Eixo.X, Eixo.Y, true);
                    ExigirContorno(onde + " (topo)", m.PerfilTopo, Eixo.X, Eixo.Y, true);
                    break;
            }
        }
        foreach (var s in r.Simbolos)
        {
            var (u, v) = s.Vista == VistaSimbolo.Planta ? (Eixo.X, Eixo.Y) : (Eixo.X, Eixo.Z);
            ExigirContorno($"símbolo '{s.Nome}'", s.Linhas, u, v, false);
        }

        // ---------------- tipos
        foreach (var t in r.Tipos)
        foreach (var kv in t.Valores)
        {
            if (!nomesParam.TryGetValue(kv.Key, out var p)) Erro($"Tipo '{t.Nome}': parâmetro '{kv.Key}' inexistente.");
            else if (p.Formula != null) Erro($"Tipo '{t.Nome}': '{kv.Key}' é calculado por fórmula e não pode receber valor.");
            else if (p.Tipo is TipoParametro.Material or TipoParametro.Texto) Erro($"Tipo '{t.Nome}': '{kv.Key}' não é numérico.");
        }

        if (erros.Count > 0) return erros;

        // ---------------- avaliação por tipo
        var sinais = new Dictionary<string, int>();
        var areas = new Dictionary<string, int>();
        foreach (var t in Cenarios(r))
        {
            AvaliacaoReceita a;
            try { a = AvaliacaoReceita.Avaliar(r, t); }
            catch (ErroExpressao e) { Erro($"Tipo '{t.Nome}': {e.Message}"); continue; }
            erros.AddRange(ValidarTipo(r, t, a, sinais, areas));
        }
        return erros;
    }

    /// <summary>
    /// Tipos da receita e, para ângulos de instância (ex.: abertura da folha), cada tipo com o ângulo no mínimo,
    /// no meio e no máximo — o usuário muda esses valores no projeto, então as cotas precisam valer em toda a faixa.
    /// </summary>
    public static IEnumerable<TipoFamilia> Cenarios(Receita r)
    {
        var angulos = r.Parametros.Where(p => p.Instancia && p.Tipo == TipoParametro.Angulo && p.Formula == null && p.Minimo != null && p.Maximo != null).ToList();
        foreach (var t in r.Tipos)
        {
            yield return t;
            foreach (var p in angulos)
            foreach (var v in new[] { p.Minimo!.Value, (p.Minimo.Value + p.Maximo!.Value) / 2, p.Maximo.Value })
            {
                var c = new TipoFamilia { Nome = $"{t.Nome} ({p.Nome} {v:0})", Valores = new Dictionary<string, double>(t.Valores, StringComparer.Ordinal) };
                c.Valores[p.Nome] = v;
                yield return c;
            }
        }
    }

    private static IEnumerable<Contorno> Contornos(Forma f) => f switch
    {
        Extrusao e => new[] { e.Externo }.Concat(e.Furos),
        Revolucao r => new[] { r.Perfil },
        Mistura m => new[] { m.PerfilBase, m.PerfilTopo },
        _ => Array.Empty<Contorno>(),
    };

    /// <summary>Valida um tipo (também usado para validar especificações do usuário).</summary>
    public static List<string> ValidarTipo(Receita r, TipoFamilia t, AvaliacaoReceita a,
        Dictionary<string, int>? sinais = null, Dictionary<string, int>? areas = null)
    {
        var erros = new List<string>();
        void Erro(string m) => erros.Add($"[{r.Id}] Tipo '{t.Nome}': {m}");

        foreach (var p in r.Parametros)
        {
            if (p.Tipo is TipoParametro.Material or TipoParametro.Texto) continue;
            try
            {
                var v = a.Parametro(p.Nome).V;
                if (p.Minimo is { } min && v < min - 1e-9) Erro($"'{p.Nome}' = {v:0.##} abaixo do mínimo {min:0.##}.");
                if (p.Maximo is { } max && v > max + 1e-9) Erro($"'{p.Nome}' = {v:0.##} acima do máximo {max:0.##}.");
            }
            catch (ErroExpressao e) { Erro($"'{p.Nome}': {e.Message}"); }
        }

        foreach (var pl in r.Planos)
        {
            double d;
            try { d = a.Comprimento(pl.Deslocamento); a.Posicao(pl.Nome); }
            catch (ErroExpressao e) { Erro($"plano '{pl.Nome}': {e.Message}"); continue; }
            if (Math.Abs(d) < Tolerancia)
            {
                Erro($"plano '{pl.Nome}' coincide com a base (cota nula: {pl.Deslocamento}).");
                continue;
            }
            var s = Math.Sign(d);
            if (sinais != null)
            {
                if (sinais.TryGetValue(pl.Nome, out var s0) && s0 != s)
                    Erro($"plano '{pl.Nome}' muda de lado em relação à base entre tipos ({pl.Deslocamento}).");
                else sinais[pl.Nome] = s;
            }
        }
        if (erros.Count > 0) return erros;

        foreach (var f in r.Formas)
        {
            var onde = $"forma '{f.Nome}'";
            try
            {
                if (!f.Estilo.Vazio) a.Condicao(f.Estilo.Visivel);
                switch (f)
                {
                    case Extrusao e:
                    {
                        if (Math.Abs(a.Posicao(e.Fim) - a.Posicao(e.Inicio)) < Tolerancia) Erro($"{onde}: extrusão com espessura nula.");
                        VerificarContorno(onde, e.Externo, a, Erro, areas, f.Nome);
                        var ext = Geometria2D.Amostrar(e.Externo, a);
                        var i = 0;
                        foreach (var furo in e.Furos)
                        {
                            VerificarContorno(onde + " furo", furo, a, Erro, areas, f.Nome + "#" + i++);
                            foreach (var p in Geometria2D.Amostrar(furo, a))
                                if (!Geometria2D.Dentro(p, ext) && !NaBorda(p, ext))
                                {
                                    Erro($"{onde}: furo fora do contorno externo.");
                                    break;
                                }
                        }
                        break;
                    }
                    case Revolucao rv:
                    {
                        VerificarContorno(onde, rv.Perfil, a, Erro, areas, f.Nome);
                        var ex = a.Posicao(rv.EixoX);
                        var pts = Geometria2D.Amostrar(rv.Perfil, a);
                        if (pts.Any(p => p.U < ex - Tolerancia) && pts.Any(p => p.U > ex + Tolerancia))
                            Erro($"{onde}: perfil atravessa o eixo de revolução.");
                        break;
                    }
                    case Mistura m:
                        if (a.Posicao(m.Topo) - a.Posicao(m.Base) < Tolerancia) Erro($"{onde}: topo abaixo da base.");
                        VerificarContorno(onde + " base", m.PerfilBase, a, Erro, areas, f.Nome + "#b");
                        VerificarContorno(onde + " topo", m.PerfilTopo, a, Erro, areas, f.Nome + "#t");
                        break;
                }
            }
            catch (ErroExpressao e) { Erro($"{onde}: {e.Message}"); }
        }

        foreach (var s in r.Simbolos)
        {
            try
            {
                a.Condicao(s.Visivel);
                Geometria2D.Amostrar(s.Linhas, a);
            }
            catch (ErroExpressao e) { Erro($"símbolo '{s.Nome}': {e.Message}"); }
        }
        return erros;
    }

    private static bool NaBorda(Geometria2D.P p, IReadOnlyList<Geometria2D.P> poli)
    {
        for (var i = 0; i < poli.Count; i++)
        {
            var a = poli[i];
            var b = poli[(i + 1) % poli.Count];
            var ab = b - a;
            var len = ab.Norma;
            if (len < 1e-9) continue;
            var t = ((p.U - a.U) * ab.U + (p.V - a.V) * ab.V) / (len * len);
            if (t < -1e-6 || t > 1 + 1e-6) continue;
            var proj = a + ab * t;
            if ((p - proj).Norma < Tolerancia) return true;
        }
        return false;
    }

    private static void VerificarContorno(string onde, Contorno c, AvaliacaoReceita a, Action<string> erro, Dictionary<string, int>? areas, string chave)
    {
        var pts = Geometria2D.Amostrar(c, a);
        for (var i = 0; i < pts.Count; i++)
            if ((pts[i] - pts[(i + 1) % pts.Count]).Norma < Tolerancia)
            {
                erro($"{onde}: vértices coincidentes no perfil.");
                return;
            }
        var area = Geometria2D.Area(pts);
        if (Math.Abs(area) < 1) { erro($"{onde}: perfil com área nula."); return; }
        if (Geometria2D.AutoIntersecta(pts)) { erro($"{onde}: perfil se autointersecta."); return; }
        if (areas != null)
        {
            var s = Math.Sign(area);
            if (areas.TryGetValue(chave, out var s0) && s0 != s) erro($"{onde}: perfil inverte de orientação entre tipos.");
            else areas[chave] = s;
        }
    }
}
