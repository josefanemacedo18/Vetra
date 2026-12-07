namespace Vetra.Core.Modelo;

/// <summary>Categoria de catálogo do Vetra.</summary>
public enum CategoriaVetra { Porta, Janela, Claraboia, Cortina, Vao, GuardaCorpo }

/// <summary>Modelo (template .rft) usado para criar a família no Revit.</summary>
public enum ModeloFamilia
{
    /// <summary>Porta hospedada em parede (categoria Portas).</summary>
    Porta,
    /// <summary>Janela hospedada em parede (categoria Janelas).</summary>
    Janela,
    /// <summary>Baseada em face — usada para claraboias em telhados, lajes e fachadas inclinadas (categoria Janelas).</summary>
    BaseadaEmFace,
    /// <summary>Painel de parede cortina (categoria Painéis de parede cortina ou Janelas).</summary>
    PainelCortina,
    /// <summary>Porta de parede cortina (categoria Portas).</summary>
    PortaCortina,
    /// <summary>Modelo genérico baseado em parede — nichos e passagens de tubulação (categoria Modelos genéricos).</summary>
    BaseadaEmParede,
}

public enum Eixo { X, Y, Z }

public enum TipoParametro { Comprimento, Angulo, Inteiro, Numero, SimNao, Material, Texto }

public enum GrupoParametro { Dimensoes, Construcao, Materiais, Visibilidade, Dados, Identidade, Interno }

/// <summary>Parâmetros que já existem nos templates do Revit e são mapeados em vez de criados.</summary>
public enum Embutido { Nenhum, Largura, Altura, Peitoril }

public enum SubcategoriaVetra { Moldura, Folha, Vidro, Ferragem, Guarnicao, Peitoril, Estrutura, Acessorio, Painel }

public enum VistaSimbolo { Planta, Elevacao }

/// <summary>Lado para o qual o arco "estufa" em relação ao sentido início → fim.</summary>
public enum LadoArco { Esquerda, Direita }

public sealed class Parametro
{
    public required string Nome { get; init; }
    public required TipoParametro Tipo { get; init; }
    public bool Instancia { get; init; }
    public string? Formula { get; set; }
    public double Padrao { get; set; }
    public string? PadraoTexto { get; set; }
    public GrupoParametro Grupo { get; init; } = GrupoParametro.Dimensoes;
    public string? Descricao { get; init; }
    public Embutido Embutido { get; init; }
    /// <summary>Exibido como coluna na tabela de tipos da interface.</summary>
    public bool ColunaDeTipo { get; init; }
    /// <summary>Valor mínimo aceito (validação de especificação).</summary>
    public double? Minimo { get; init; }
    public double? Maximo { get; init; }

    public bool PodeEditar => Formula == null;
}

/// <summary>Plano de referência: posição ao longo do eixo = posição do plano base + deslocamento.</summary>
public sealed class Plano
{
    public required string Nome { get; init; }
    public required Eixo Eixo { get; init; }
    /// <summary>Plano base (mesmo eixo). Nulo = origem do eixo.</summary>
    public string? Base { get; init; }
    /// <summary>Fórmula de comprimento da cota entre a base e este plano (com sinal).</summary>
    public required string Deslocamento { get; init; }
}

/// <summary>Vértice de contorno: interseção de dois planos (eixos U e V do plano do esboço).</summary>
public sealed record Vertice(string U, string V);

public abstract record Segmento(Vertice Fim);

public sealed record SegLinha(Vertice Fim) : Segmento(Fim);

/// <summary>Arco até <see cref="Segmento.Fim"/> com raio paramétrico.</summary>
public sealed record SegArco(Vertice Fim, string Raio, LadoArco Lado, bool Maior = false) : Segmento(Fim);

/// <summary>Contorno fechado (perfil) ou aberto (símbolo).</summary>
public sealed class Contorno
{
    public Vertice Inicio { get; }
    public List<Segmento> Segmentos { get; } = new();

    private Contorno(Vertice inicio) => Inicio = inicio;

    public static Contorno Em(string u, string v) => new(new Vertice(u, v));

    public Contorno Linha(string u, string v)
    {
        Segmentos.Add(new SegLinha(new Vertice(u, v)));
        return this;
    }

    public Contorno Arco(string u, string v, string raio, LadoArco lado, bool maior = false)
    {
        Segmentos.Add(new SegArco(new Vertice(u, v), raio, lado, maior));
        return this;
    }

    public Contorno Fechar()
    {
        Segmentos.Add(new SegLinha(Inicio));
        return this;
    }

    public Contorno FecharComArco(string raio, LadoArco lado, bool maior = false)
    {
        Segmentos.Add(new SegArco(Inicio, raio, lado, maior));
        return this;
    }

    public bool Fechado => Segmentos.Count > 0 && Segmentos[^1].Fim == Inicio;

    public IEnumerable<Vertice> Vertices()
    {
        yield return Inicio;
        foreach (var s in Segmentos)
            if (s.Fim != Inicio) yield return s.Fim;
    }

    public static Contorno Retangulo(string u0, string u1, string v0, string v1) =>
        Em(u0, v0).Linha(u1, v0).Linha(u1, v1).Linha(u0, v1).Fechar();

    public static Contorno Poligono(params (string U, string V)[] pts)
    {
        var c = Em(pts[0].U, pts[0].V);
        foreach (var p in pts.Skip(1)) c.Linha(p.U, p.V);
        return c.Fechar();
    }
}

public sealed record EstiloForma(
    SubcategoriaVetra Sub,
    string? Material = null,
    string? Visivel = null,
    bool Vazio = false,
    bool OcultarEmPlanta = false,
    bool SomenteDetalheAlto = false)
{
    public static EstiloForma Corte => new(SubcategoriaVetra.Estrutura, Vazio: true);
}

public abstract class Forma
{
    public required string Nome { get; init; }
    public required EstiloForma Estilo { get; init; }
}

/// <summary>Extrusão de um perfil (com furos opcionais) entre dois planos perpendiculares ao eixo.</summary>
public sealed class Extrusao : Forma
{
    public required Eixo Eixo { get; init; }
    public required string Inicio { get; init; }
    public required string Fim { get; init; }
    public required Contorno Externo { get; init; }
    public List<Contorno> Furos { get; init; } = new();
}

/// <summary>Revolução de um perfil no plano XZ em torno de um eixo vertical.</summary>
public sealed class Revolucao : Forma
{
    /// <summary>Plano X que contém o eixo de revolução.</summary>
    public required string EixoX { get; init; }
    /// <summary>Plano Y que contém o eixo e o perfil.</summary>
    public required string EixoY { get; init; }
    /// <summary>Perfil (U = planos X, V = planos Z), todo de um lado do eixo.</summary>
    public required Contorno Perfil { get; init; }
    public double AnguloInicio { get; init; }
    public double AnguloFim { get; init; } = 360;
}

/// <summary>Mistura (blend) entre um perfil de base e um perfil de topo, ambos horizontais.</summary>
public sealed class Mistura : Forma
{
    public required string Base { get; init; }
    public required string Topo { get; init; }
    /// <summary>Perfil inferior (U = planos X, V = planos Y).</summary>
    public required Contorno PerfilBase { get; init; }
    public required Contorno PerfilTopo { get; init; }
}

/// <summary>Linhas simbólicas 2D (giro de porta em planta, sentido de abertura em elevação).</summary>
public sealed class Simbolo
{
    public required string Nome { get; init; }
    public required VistaSimbolo Vista { get; init; }
    public required Contorno Linhas { get; init; }
    public string? Visivel { get; init; }
}

public sealed class TipoFamilia
{
    public required string Nome { get; set; }
    public Dictionary<string, double> Valores { get; init; } = new(StringComparer.Ordinal);
}

/// <summary>Receita completa e independente do Revit de uma família paramétrica.</summary>
public sealed class Receita
{
    public required string Id { get; init; }
    public required string Nome { get; set; }
    public required CategoriaVetra Categoria { get; init; }
    public required ModeloFamilia Modelo { get; init; }
    public required string Grupo { get; init; }
    public string Descricao { get; init; } = "";
    /// <summary>Substitui a abertura retangular do template por vazios próprios (janelas com formas especiais).</summary>
    public bool SubstituirAberturaDoModelo { get; init; }

    public List<Parametro> Parametros { get; } = new();
    public List<Plano> Planos { get; } = new();
    public List<Forma> Formas { get; } = new();
    public List<Simbolo> Simbolos { get; } = new();
    public List<TipoFamilia> Tipos { get; } = new();
    /// <summary>Itens do catálogo (docs/catalogo.md) atendidos por esta receita.</summary>
    public List<string> Cobertura { get; } = new();
    /// <summary>Tipo de movimento/abertura (filtro do catálogo e parâmetro Tipo_Abertura).</summary>
    public string Movimento { get; set; } = "";
    /// <summary>Número de folhas (0 = não se aplica).</summary>
    public int Folhas { get; set; }
    /// <summary>Palavras-chave adicionais para busca.</summary>
    public List<string> Etiquetas { get; } = new();
    /// <summary>Tipos de imóvel indicados (residencial, comercial, industrial, saúde...). Vazio = definido pelas regras do catálogo.</summary>
    public List<string> Usos { get; } = new();
    /// <summary>Textos de parâmetros removidos na simplificação (gravados nos parâmetros nativos de identidade do Revit).</summary>
    public Dictionary<string, string> TextosFixos { get; } = new(StringComparer.Ordinal);
    /// <summary>Receita já simplificada (parâmetros construtivos fixos e formas ocultas removidas).</summary>
    public bool Simplificada { get; set; }
    /// <summary>
    /// A origem X é a borda esquerda (painéis de parede cortina): as posições X são medidas a partir dela,
    /// e não do centro. O motor usa o plano de borda esquerda do template como origem.
    /// </summary>
    public bool OrigemXNaBorda { get; set; }

    public Parametro? Parametro(string nome) => Parametros.FirstOrDefault(p => p.Nome == nome);

    /// <summary>
    /// Cópia independente para edição: parâmetros, tipos e metadados são copiados; planos, formas e símbolos
    /// (imutáveis depois de construídos) são compartilhados.
    /// </summary>
    public Receita Clonar()
    {
        var c = new Receita
        {
            Id = Id, Nome = Nome, Categoria = Categoria, Modelo = Modelo, Grupo = Grupo, Descricao = Descricao,
            SubstituirAberturaDoModelo = SubstituirAberturaDoModelo, Movimento = Movimento, Folhas = Folhas,
        };
        foreach (var p in Parametros)
            c.Parametros.Add(new Parametro
            {
                Nome = p.Nome, Tipo = p.Tipo, Instancia = p.Instancia, Formula = p.Formula, Padrao = p.Padrao, PadraoTexto = p.PadraoTexto,
                Grupo = p.Grupo, Descricao = p.Descricao, Embutido = p.Embutido, ColunaDeTipo = p.ColunaDeTipo, Minimo = p.Minimo, Maximo = p.Maximo,
            });
        c.Planos.AddRange(Planos);
        c.Formas.AddRange(Formas);
        c.Simbolos.AddRange(Simbolos);
        foreach (var t in Tipos) c.Tipos.Add(new TipoFamilia { Nome = t.Nome, Valores = new Dictionary<string, double>(t.Valores, StringComparer.Ordinal) });
        c.Cobertura.AddRange(Cobertura);
        c.Etiquetas.AddRange(Etiquetas);
        c.Usos.AddRange(Usos);
        foreach (var kv in TextosFixos) c.TextosFixos[kv.Key] = kv.Value;
        c.Simplificada = Simplificada;
        c.OrigemXNaBorda = OrigemXNaBorda;
        return c;
    }
    public Plano? PlanoPorNome(string nome) => Planos.FirstOrDefault(p => p.Nome == nome);

    public const string OrigemX = "Origem_X";
    public const string OrigemY = "Origem_Y";
    public const string OrigemZ = "Origem_Z";

    public static string Origem(Eixo e) => e switch { Eixo.X => OrigemX, Eixo.Y => OrigemY, _ => OrigemZ };

    public static bool EhOrigem(string plano) => plano is OrigemX or OrigemY or OrigemZ;

    public static Eixo EixoDaOrigem(string plano) => plano switch
    {
        OrigemX => Eixo.X,
        OrigemY => Eixo.Y,
        OrigemZ => Eixo.Z,
        _ => throw new ArgumentException(plano),
    };

    /// <summary>Fórmula da posição absoluta de um plano em relação à origem do eixo.</summary>
    public string ExpressaoAbsoluta(string plano)
    {
        if (EhOrigem(plano)) return "0";
        var p = PlanoPorNome(plano) ?? throw new ArgumentException($"Plano '{plano}' não existe.");
        return p.Base == null ? p.Deslocamento : Expressoes.Expressao.Soma(ExpressaoAbsoluta(p.Base), p.Deslocamento);
    }

    /// <summary>Eixo de um plano (inclui as origens).</summary>
    public Eixo? EixoDoPlano(string nome) => EhOrigem(nome) ? EixoDaOrigem(nome) : PlanoPorNome(nome)?.Eixo;

    /// <summary>Eixos (U, V) do plano de esboço de uma extrusão ao longo de <paramref name="eixo"/>.</summary>
    public static (Eixo U, Eixo V) EixosDoPerfil(Eixo eixo) => eixo switch
    {
        Eixo.X => (Eixo.Y, Eixo.Z),
        Eixo.Y => (Eixo.X, Eixo.Z),
        _ => (Eixo.X, Eixo.Y),
    };
}
