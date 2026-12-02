using Vetra.Core.Expressoes;
using Vetra.Core.Modelo;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Construcao;

/// <summary>Construtor fluente de receitas: parâmetros, planos de referência, formas e tipos.</summary>
public sealed class ReceitaBuilder
{
    private readonly Dictionary<(Eixo, string?, string), string> _planos = new();
    private readonly Dictionary<Eixo, int> _contador = new() { [Eixo.X] = 0, [Eixo.Y] = 0, [Eixo.Z] = 0 };

    public Receita Receita { get; }

    public ReceitaBuilder(string id, string nome, CategoriaVetra categoria, ModeloFamilia modelo, string grupo, string descricao,
        bool substituirAbertura = false)
    {
        Receita = new Receita
        {
            Id = id,
            Nome = nome,
            Categoria = categoria,
            Modelo = modelo,
            Grupo = grupo,
            Descricao = descricao,
            SubstituirAberturaDoModelo = substituirAbertura,
        };
    }

    /// <summary>Metadados para filtros: movimento, número de folhas e palavras-chave.</summary>
    public ReceitaBuilder Meta(string movimento, int folhas = 0, params string[] etiquetas)
    {
        Receita.Movimento = movimento;
        Receita.Folhas = folhas;
        Receita.Etiquetas.AddRange(etiquetas);
        return this;
    }

    /// <summary>Tipos de imóvel indicados (ver <c>UsosImovel</c>); substitui as regras automáticas do catálogo.</summary>
    public ReceitaBuilder Usos(params string[] usos)
    {
        Receita.Usos.Clear();
        Receita.Usos.AddRange(usos);
        return this;
    }

    public ReceitaBuilder Cobre(params string[] itens)
    {
        Receita.Cobertura.AddRange(itens);
        return this;
    }

    // ------------------------------------------------------------------ parâmetros

    private ReceitaBuilder Add(Parametro p)
    {
        var existente = Receita.Parametro(p.Nome);
        if (existente != null) Receita.Parametros.Remove(existente);
        Receita.Parametros.Add(p);
        return this;
    }

    public ReceitaBuilder Comprimento(string nome, double padrao, string? formula = null, GrupoParametro grupo = GrupoParametro.Dimensoes,
        bool instancia = false, string? descricao = null, Embutido embutido = Embutido.Nenhum, bool coluna = false, double? min = null, double? max = null) =>
        Add(new Parametro
        {
            Nome = nome, Tipo = TipoParametro.Comprimento, Padrao = padrao, Formula = formula, Grupo = grupo, Instancia = instancia,
            Descricao = descricao, Embutido = embutido, ColunaDeTipo = coluna, Minimo = min ?? (formula == null ? 1 : null), Maximo = max,
        });

    public ReceitaBuilder Inteiro(string nome, int padrao, int min, int max, string? descricao = null, bool coluna = false,
        GrupoParametro grupo = GrupoParametro.Construcao, string? formula = null) =>
        Add(new Parametro
        {
            Nome = nome, Tipo = TipoParametro.Inteiro, Padrao = padrao, Formula = formula, Grupo = grupo, Descricao = descricao,
            ColunaDeTipo = coluna, Minimo = min, Maximo = max,
        });

    public ReceitaBuilder Angulo(string nome, double padrao, string? descricao = null, double min = 0, double max = 90) =>
        Add(new Parametro { Nome = nome, Tipo = TipoParametro.Angulo, Padrao = padrao, Grupo = GrupoParametro.Construcao, Descricao = descricao, Minimo = min, Maximo = max });

    public ReceitaBuilder SimNao(string nome, bool padrao, string? descricao = null, string? formula = null,
        GrupoParametro grupo = GrupoParametro.Visibilidade, bool instancia = false) =>
        Add(new Parametro { Nome = nome, Tipo = TipoParametro.SimNao, Padrao = padrao ? 1 : 0, Formula = formula, Grupo = grupo, Descricao = descricao, Instancia = instancia });

    public ReceitaBuilder Material(string nome, string materialPadrao, string? descricao = null, bool instancia = false) =>
        Add(new Parametro
        {
            Nome = nome, Tipo = TipoParametro.Material, PadraoTexto = materialPadrao, Grupo = GrupoParametro.Materiais, Descricao = descricao, Instancia = instancia,
        });

    public ReceitaBuilder Texto(string nome, string padrao, string? descricao = null, GrupoParametro grupo = GrupoParametro.Dados, bool instancia = false) =>
        Add(new Parametro { Nome = nome, Tipo = TipoParametro.Texto, PadraoTexto = padrao, Grupo = grupo, Descricao = descricao, Instancia = instancia });

    public ReceitaBuilder Numero(string nome, double padrao, string? descricao = null, GrupoParametro grupo = GrupoParametro.Dados) =>
        Add(new Parametro { Nome = nome, Tipo = TipoParametro.Numero, Padrao = padrao, Grupo = grupo, Descricao = descricao });

    /// <summary>Altera o padrão de um parâmetro já definido.</summary>
    public ReceitaBuilder Padrao(string nome, double valor)
    {
        var p = Receita.Parametro(nome) ?? throw new ArgumentException($"Parâmetro '{nome}' não definido em {Receita.Id}.");
        p.Padrao = valor;
        return this;
    }

    public ReceitaBuilder PadraoTexto(string nome, string valor)
    {
        var p = Receita.Parametro(nome) ?? throw new ArgumentException($"Parâmetro '{nome}' não definido em {Receita.Id}.");
        p.PadraoTexto = valor;
        return this;
    }

    public ReceitaBuilder Formula(string nome, string formula)
    {
        var p = Receita.Parametro(nome) ?? throw new ArgumentException($"Parâmetro '{nome}' não definido em {Receita.Id}.");
        p.Formula = formula;
        return this;
    }

    public bool Tem(string nome) => Receita.Parametro(nome) != null;

    // ------------------------------------------------------------------ planos

    public string X(string deslocamento) => Plano(Eixo.X, null, deslocamento);
    public string X(string? basePlano, string deslocamento) => Plano(Eixo.X, basePlano, deslocamento);
    public string Y(string deslocamento) => Plano(Eixo.Y, null, deslocamento);
    public string Y(string? basePlano, string deslocamento) => Plano(Eixo.Y, basePlano, deslocamento);
    public string Z(string deslocamento) => Plano(Eixo.Z, null, deslocamento);
    public string Z(string? basePlano, string deslocamento) => Plano(Eixo.Z, basePlano, deslocamento);

    /// <summary>Cria (ou reutiliza) um plano a <paramref name="deslocamento"/> do plano base.</summary>
    public string Plano(Eixo eixo, string? basePlano, string deslocamento)
    {
        if (basePlano != null && Receita.EhOrigem(basePlano))
        {
            if (Receita.EixoDaOrigem(basePlano) != eixo) throw new ArgumentException($"Origem {basePlano} não é do eixo {eixo}.");
            basePlano = null;
        }
        if (basePlano != null && Receita.PlanoPorNome(basePlano)?.Eixo is { } eb && eb != eixo)
            throw new ArgumentException($"Plano base '{basePlano}' é do eixo {eb}, esperado {eixo} ({Receita.Id}).");
        var d = Canonica(deslocamento);
        if (d == "0") return basePlano ?? Receita.Origem(eixo);
        var chave = (eixo, basePlano, d);
        if (_planos.TryGetValue(chave, out var nome)) return nome;
        nome = $"V{eixo}{++_contador[eixo]:00}";
        Receita.Planos.Add(new Plano { Nome = nome, Eixo = eixo, Base = basePlano, Deslocamento = d });
        _planos[chave] = nome;
        return nome;
    }

    /// <summary>Expressão da posição absoluta de um plano.</summary>
    public string Abs(string plano)
    {
        if (Receita.EhOrigem(plano)) return "0";
        var p = Receita.PlanoPorNome(plano) ?? throw new ArgumentException($"Plano '{plano}' não existe.");
        return p.Base == null ? p.Deslocamento : Soma(Abs(p.Base), p.Deslocamento);
    }

    /// <summary>Expressão da distância com sinal entre dois planos (b − a).</summary>
    public string Dist(string a, string b) => Sub(Abs(b), Abs(a));

    /// <summary>Plano a uma fração da distância entre <paramref name="a"/> e <paramref name="b"/> (medido a partir de a).</summary>
    public string Fracao(Eixo eixo, string a, string b, int num, int den) =>
        num == 0 ? a : Plano(eixo, a, Escala(Dist(a, b), num, den));

    /// <summary>Plano no ponto médio entre dois planos.</summary>
    public string Meio(Eixo eixo, string a, string b) => Fracao(eixo, a, b, 1, 2);

    // ------------------------------------------------------------------ formas

    private readonly List<string> _condicoes = new();

    /// <summary>
    /// Enquanto o escopo estiver aberto, toda forma sólida e todo símbolo criado só aparece quando
    /// <paramref name="condicao"/> for verdadeira (combinada com a visibilidade própria de cada peça).
    /// </summary>
    public IDisposable SomenteSe(string condicao)
    {
        _condicoes.Add(condicao);
        return new Escopo(() => _condicoes.RemoveAt(_condicoes.Count - 1));
    }

    private sealed class Escopo(Action fim) : IDisposable
    {
        public void Dispose() => fim();
    }

    private EstiloForma NoEscopo(EstiloForma e) =>
        e.Vazio || _condicoes.Count == 0 ? e : e with { Visivel = E(new[] { e.Visivel }.Concat(_condicoes).ToArray()) };

    public ReceitaBuilder Extrusao(string nome, Eixo eixo, string inicio, string fim, Contorno externo, EstiloForma estilo, params Contorno[] furos)
    {
        estilo = NoEscopo(estilo);
        Receita.Formas.Add(new Extrusao
        {
            Nome = Unico(nome), Eixo = eixo, Inicio = inicio, Fim = fim, Externo = externo, Furos = furos.ToList(), Estilo = estilo,
        });
        return this;
    }

    /// <summary>Caixa retangular entre seis planos, extrudada ao longo de <paramref name="eixo"/>.</summary>
    public ReceitaBuilder Caixa(string nome, Eixo eixo, (string A, string B) x, (string A, string B) y, (string A, string B) z, EstiloForma estilo)
    {
        var (perfil, ini, fim) = eixo switch
        {
            Eixo.X => (Contorno.Retangulo(y.A, y.B, z.A, z.B), x.A, x.B),
            Eixo.Y => (Contorno.Retangulo(x.A, x.B, z.A, z.B), y.A, y.B),
            _ => (Contorno.Retangulo(x.A, x.B, y.A, y.B), z.A, z.B),
        };
        return Extrusao(nome, eixo, ini, fim, perfil, estilo);
    }

    public ReceitaBuilder Revolucao(string nome, string eixoX, string eixoY, Contorno perfil, EstiloForma estilo, double angIni = 0, double angFim = 360)
    {
        estilo = NoEscopo(estilo);
        Receita.Formas.Add(new Revolucao
        {
            Nome = Unico(nome), EixoX = eixoX, EixoY = eixoY, Perfil = perfil, Estilo = estilo, AnguloInicio = angIni, AnguloFim = angFim,
        });
        return this;
    }

    public ReceitaBuilder Mistura(string nome, string zBase, string zTopo, Contorno perfilBase, Contorno perfilTopo, EstiloForma estilo)
    {
        estilo = NoEscopo(estilo);
        Receita.Formas.Add(new Mistura { Nome = Unico(nome), Base = zBase, Topo = zTopo, PerfilBase = perfilBase, PerfilTopo = perfilTopo, Estilo = estilo });
        return this;
    }

    public ReceitaBuilder Simbolo(string nome, VistaSimbolo vista, Contorno linhas, string? visivel = null)
    {
        if (_condicoes.Count > 0) visivel = E(new[] { visivel }.Concat(_condicoes).ToArray());
        Receita.Simbolos.Add(new Simbolo { Nome = Unico(nome), Vista = vista, Linhas = linhas, Visivel = visivel });
        return this;
    }

    private string Unico(string nome)
    {
        var existentes = new HashSet<string>(Receita.Formas.Select(f => f.Nome).Concat(Receita.Simbolos.Select(s => s.Nome)));
        if (!existentes.Contains(nome)) return nome;
        for (var i = 2; ; i++)
            if (!existentes.Contains($"{nome} {i}")) return $"{nome} {i}";
    }

    // ------------------------------------------------------------------ tipos

    public ReceitaBuilder Tipo(string nome, params (string Param, double Valor)[] valores)
    {
        var t = new TipoFamilia { Nome = nome };
        foreach (var (p, v) in valores) t.Valores[p] = v;
        Receita.Tipos.Add(t);
        return this;
    }

    /// <summary>Tipo nomeado automaticamente pelas medidas efetivas ("LLLL x AAAA").</summary>
    public ReceitaBuilder TipoMedidas(params (string Param, double Valor)[] valores)
    {
        var t = new TipoFamilia { Nome = "?" };
        foreach (var (p, v) in valores) t.Valores[p] = v;
        var a = AvaliacaoReceita.Avaliar(Receita, t);
        var segundo = Receita.Parametro("Comprimento") != null && (Receita.Categoria == CategoriaVetra.Claraboia || Receita.Parametro("Altura") == null)
            ? "Comprimento" : "Altura";
        string Dim(string p) => Receita.Parametro(p) != null ? a.Numero(p).ToString("0000", System.Globalization.CultureInfo.InvariantCulture) : "";
        var nome = Receita.Parametro("Largura") != null ? $"{Dim("Largura")} x {Dim(segundo)}" : $"Altura {Dim(segundo)}";
        var extras = valores.Where(v => v.Param != "Largura" && v.Param != segundo).Select(v => $"{v.Param.Replace('_', ' ')} {Expressoes.Expressao.Numero(v.Valor)}");
        var sufixo = string.Join(", ", extras);
        if (sufixo.Length > 0) nome += " - " + sufixo;
        var final = nome;
        for (var i = 2; Receita.Tipos.Any(x => x.Nome == final); i++) final = $"{nome} ({i})";
        t.Nome = final;
        Receita.Tipos.Add(t);
        return this;
    }

    /// <summary>Avaliação do estado atual da receita com os valores padrão.</summary>
    public AvaliacaoReceita AvaliarPadrao() => AvaliacaoReceita.Avaliar(Receita);

    /// <summary>
    /// Arco de <paramref name="de"/> até <paramref name="ate"/> com centro em <paramref name="centro"/>.
    /// O lado do bojo é escolhido avaliando a receita nos valores padrão.
    /// </summary>
    public Contorno ArcoPeloCentro(Contorno c, Vertice de, Vertice ate, Vertice centro, string raio, bool maior = false)
    {
        var a = AvaliarPadrao();
        var p0 = Geometria2D.Pt(a, de);
        var p1 = Geometria2D.Pt(a, ate);
        var pc = Geometria2D.Pt(a, centro);
        var r = a.Comprimento(raio);
        var lado = LadoArco.Esquerda;
        var melhor = double.MaxValue;
        foreach (var l in new[] { LadoArco.Esquerda, LadoArco.Direita })
        {
            var (cc, _) = Geometria2D.Arco(p0, p1, r, l, maior);
            var dist = (cc - pc).Norma;
            if (dist < melhor) { melhor = dist; lado = l; }
        }
        return c.Arco(ate.U, ate.V, raio, lado, maior);
    }

    /// <summary>Arco de <paramref name="de"/> até <paramref name="ate"/> cujo ponto médio fica do lado do vértice <paramref name="bojo"/>.</summary>
    public Contorno ArcoComBojo(Contorno c, Vertice de, Vertice ate, string raio, Vertice bojo, bool maior = false)
    {
        var a = AvaliarPadrao();
        var p0 = Geometria2D.Pt(a, de);
        var p1 = Geometria2D.Pt(a, ate);
        var pb = Geometria2D.Pt(a, bojo);
        var r = a.Comprimento(raio);
        var lado = LadoArco.Esquerda;
        var melhor = double.MaxValue;
        foreach (var l in new[] { LadoArco.Esquerda, LadoArco.Direita })
        {
            var (_, meio) = Geometria2D.Arco(p0, p1, r, l, maior);
            var dist = (meio - pb).Norma;
            if (dist < melhor) { melhor = dist; lado = l; }
        }
        return c.Arco(ate.U, ate.V, raio, lado, maior);
    }

    public Receita Construir()
    {
        if (Receita.Tipos.Count == 0) TipoMedidas();
        return Receita;
    }
}
