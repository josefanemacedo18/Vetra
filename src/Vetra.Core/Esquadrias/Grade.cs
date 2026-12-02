using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vetra.Core.Esquadrias;

/// <summary>O que a esquadria personalizada é no Revit.</summary>
public enum TipoEsquadria { Janela, Porta, Painel }

/// <summary>Onde a esquadria é colocada: em parede comum ou no lugar de um painel de parede cortina.</summary>
public enum HospedagemEsquadria { Parede, Cortina }

/// <summary>Como um nó da grade é dividido: em colunas (lado a lado) ou em linhas (empilhadas, de baixo para cima).</summary>
public enum DivisaoGrade { Nenhuma, Colunas, Linhas }

/// <summary>Movimento de uma célula.</summary>
public enum AberturaCelula
{
    Fixo, GiroEsquerda, GiroDireita, MaximAr, Basculante, PivoHorizontal, PivoVertical, OsciloBatente, Correr,
    PortaGiroEsquerda, PortaGiroDireita, PortaVaivem, PortaPivotante, PortaCorrer, Passagem,
}

/// <summary>O que preenche uma célula (vidro, painel cego, ripas, lâminas...).</summary>
public enum PreenchimentoCelula { Vidro, Cego, Almofadado, RipadoVertical, RipadoHorizontal, Veneziana, Trelica, Grade, Vazio }

/// <summary>Fundo atrás de ripas, lâminas, treliça ou grade.</summary>
public enum FundoCelula { Nenhum, Vidro, Cego }

/// <summary>Topo da esquadria.</summary>
public enum TopoGrade { Reto, ArcoPleno, ArcoAbatido }

/// <summary>
/// Nó da árvore de divisões. Uma folha da árvore é uma célula da esquadria; um nó dividido tem filhos
/// em colunas (da esquerda para a direita) ou em linhas (de baixo para cima).
/// </summary>
public sealed class NoGrade
{
    public string? Rotulo { get; set; }
    public DivisaoGrade Divisao { get; set; }
    /// <summary>Filhos deslizam em trilhos (só para colunas): janela ou porta de correr.</summary>
    public bool Correr { get; set; }
    public List<NoGrade> Filhos { get; set; } = new();
    /// <summary>Medida fixa (mm) ao longo da direção do pai; nula = divide o espaço restante pelo peso.</summary>
    public double? Medida { get; set; }
    /// <summary>Peso inteiro na divisão do espaço restante.</summary>
    public int Peso { get; set; } = 1;
    public AberturaCelula Abertura { get; set; }
    public PreenchimentoCelula Preenchimento { get; set; }
    public FundoCelula Fundo { get; set; }
    /// <summary>Pinázios (vidro) ou ripas da treliça na vertical.</summary>
    public int DivisoesV { get; set; }
    /// <summary>Pinázios (vidro), ripas da treliça ou travessas da grade na horizontal.</summary>
    public int DivisoesH { get; set; }
    /// <summary>Quantidade de ripas, lâminas ou barras; 0 = automático pela medida.</summary>
    public int Elementos { get; set; }
    /// <summary>Material próprio da célula (ex.: "Vidro canelado"); nulo = material comum.</summary>
    public string? Material { get; set; }

    [JsonIgnore] public bool EhCelula => Divisao == DivisaoGrade.Nenhuma;

    public NoGrade Copiar() => JsonSerializer.Deserialize<NoGrade>(JsonSerializer.Serialize(this, GradeEsquadria.Json), GradeEsquadria.Json)!;

    /// <summary>Copia o conteúdo de uma célula (abertura e preenchimento), sem medidas nem filhos.</summary>
    public void CopiarConteudo(NoGrade de)
    {
        Abertura = de.Abertura;
        Preenchimento = de.Preenchimento;
        Fundo = de.Fundo;
        DivisoesV = de.DivisoesV;
        DivisoesH = de.DivisoesH;
        Elementos = de.Elementos;
        Material = de.Material;
    }

    public IEnumerable<NoGrade> Celulas() => EhCelula ? new[] { this } : Filhos.SelectMany(f => f.Celulas());
    public IEnumerable<NoGrade> Todos() => new[] { this }.Concat(Filhos.SelectMany(f => f.Todos()));

    // ------------------------------------------------------------------ construção fluente

    public NoGrade Mm(double medida) { Medida = medida; return this; }
    public NoGrade P(int peso) { Peso = peso; return this; }
    public NoGrade Div(int v, int h) { DivisoesV = v; DivisoesH = h; return this; }
    public NoGrade Com(FundoCelula fundo) { Fundo = fundo; return this; }
    public NoGrade Mat(string material) { Material = material; return this; }
    public NoGrade Elem(int n) { Elementos = n; return this; }
    public NoGrade Nome(string rotulo) { Rotulo = rotulo; return this; }
}

/// <summary>Atalhos para montar grades no código (modelos prontos e testes).</summary>
public static class G
{
    public static NoGrade C(AberturaCelula a = AberturaCelula.Fixo, PreenchimentoCelula p = PreenchimentoCelula.Vidro) =>
        new() { Abertura = a, Preenchimento = p };

    public static NoGrade Colunas(params NoGrade[] filhos) => new() { Divisao = DivisaoGrade.Colunas, Filhos = filhos.ToList() };

    /// <summary>Linhas de baixo para cima.</summary>
    public static NoGrade Linhas(params NoGrade[] filhos) => new() { Divisao = DivisaoGrade.Linhas, Filhos = filhos.ToList() };

    public static NoGrade Correr(params NoGrade[] filhos) => new() { Divisao = DivisaoGrade.Colunas, Correr = true, Filhos = filhos.ToList() };
}

/// <summary>Um tamanho adicional (vira um tipo da família).</summary>
public sealed class TamanhoGrade
{
    public double Largura { get; set; }
    public double Altura { get; set; }
}

/// <summary>
/// Esquadria personalizada: contorno, perfis, materiais e a árvore de células. É salva em JSON
/// (biblioteca do usuário e dentro da família gerada) e convertida em receita paramétrica pelo <see cref="ConstrutorGrade"/>.
/// </summary>
public sealed class GradeEsquadria
{
    public int Formato { get; set; } = 1;
    public string Nome { get; set; } = "Minha esquadria";
    public string Descricao { get; set; } = "";
    public TipoEsquadria Tipo { get; set; } = TipoEsquadria.Janela;
    public HospedagemEsquadria Hospedagem { get; set; } = HospedagemEsquadria.Parede;
    public double Largura { get; set; } = 1500;
    public double Altura { get; set; } = 1200;
    public double Peitoril { get; set; } = 1100;
    public TopoGrade Topo { get; set; } = TopoGrade.Reto;
    /// <summary>Altura do arco (arco abatido); no arco pleno é metade da largura.</summary>
    public double Flecha { get; set; } = 300;
    /// <summary>Raios da bandeira em leque (arco pleno): 0, 1, 2, 3 ou 5.</summary>
    public int RaiosTopo { get; set; }
    public PreenchimentoCelula PreenchimentoTopo { get; set; } = PreenchimentoCelula.Vidro;
    /// <summary>Largura aparente do marco (batente).</summary>
    public double Marco { get; set; } = 50;
    public double Profundidade { get; set; } = 100;
    /// <summary>Montantes e travessas entre células.</summary>
    public double Montante { get; set; } = 50;
    /// <summary>Perfil das folhas que abrem.</summary>
    public double Perfil { get; set; } = 45;
    public double PerfilProfundidade { get; set; } = 40;
    public double FolhaPortaEspessura { get; set; } = 40;
    public double Transpasse { get; set; } = 40;
    public string MaterialMarco { get; set; } = "Alumínio anodizado";
    public string MaterialFolha { get; set; } = "Alumínio anodizado";
    public string MaterialVidro { get; set; } = "Vidro";
    public string MaterialPainel { get; set; } = "Alumínio composto";
    public string MaterialRipas { get; set; } = "Madeira";
    public NoGrade Raiz { get; set; } = G.C();
    public List<TamanhoGrade> Tamanhos { get; set; } = new();

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string ParaJson() => JsonSerializer.Serialize(this, Json);

    public static GradeEsquadria DeJson(string json) =>
        JsonSerializer.Deserialize<GradeEsquadria>(json, Json) ?? throw new InvalidDataException("Esquadria vazia.");

    public GradeEsquadria Copiar() => DeJson(ParaJson());

    [JsonIgnore] public bool EmCortina => Hospedagem == HospedagemEsquadria.Cortina;

    /// <summary>Altura efetiva da flecha do topo (arco pleno = meia largura).</summary>
    [JsonIgnore] public double FlechaEfetiva => Topo switch { TopoGrade.ArcoPleno => Largura / 2, TopoGrade.ArcoAbatido => Flecha, _ => 0 };

    /// <summary>Profundidade efetiva do marco (aumenta quando há folhas de correr em dois trilhos).</summary>
    public double ProfundidadeEfetiva()
    {
        var correr = Raiz.Todos().Any(n => n.Correr);
        if (!correr) return Profundidade;
        var porta = Tipo == TipoEsquadria.Porta;
        var folha = porta ? FolhaPortaEspessura : PerfilProfundidade;
        return Math.Max(Profundidade, 2 * folha + 3 * ConstrutorGrade.FolgaTrilho);
    }

    // ------------------------------------------------------------------ navegação e edição

    public NoGrade No(IReadOnlyList<int> caminho)
    {
        var n = Raiz;
        foreach (var i in caminho) n = n.Filhos[i];
        return n;
    }

    public NoGrade? Pai(IReadOnlyList<int> caminho) => caminho.Count == 0 ? null : No(caminho.Take(caminho.Count - 1).ToList());

    /// <summary>Divide uma célula em <paramref name="partes"/>. Se o pai já é dividido na mesma direção, as novas células entram como irmãs.</summary>
    public void Dividir(IReadOnlyList<int> caminho, DivisaoGrade direcao, int partes)
    {
        if (direcao == DivisaoGrade.Nenhuma || partes < 2) return;
        var no = No(caminho);
        if (!no.EhCelula) throw new InvalidOperationException("Selecione uma célula (não um grupo) para dividir.");
        var pai = Pai(caminho);
        NoGrade Nova() { var c = new NoGrade(); c.CopiarConteudo(no); if (c.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) c.Abertura = AberturaCelula.Fixo; return c; }
        if (pai != null && pai.Divisao == direcao && !pai.Correr)
        {
            var i = caminho[^1];
            var novas = Enumerable.Range(0, partes).Select(_ => Nova()).ToList();
            if (no.Medida is { } m) foreach (var c in novas) c.Medida = Math.Round(m / partes);
            else foreach (var c in novas) c.Peso = no.Peso;
            pai.Filhos.RemoveAt(i);
            pai.Filhos.InsertRange(i, novas);
            return;
        }
        var filhos = Enumerable.Range(0, partes).Select(_ => Nova()).ToList();
        no.Divisao = direcao;
        no.Correr = false;
        no.Filhos = filhos;
        no.Abertura = AberturaCelula.Fixo;
    }

    /// <summary>
    /// Acrescenta uma célula com o mesmo conteúdo ao lado (<see cref="DivisaoGrade.Colunas"/>) ou acima/abaixo
    /// (<see cref="DivisaoGrade.Linhas"/>) da célula. Folhas de giro vizinhas ficam espelhadas (par de folhas) e,
    /// num grupo de correr, a nova folha também corre. Retorna o caminho da nova célula.
    /// </summary>
    public int[] Inserir(IReadOnlyList<int> caminho, DivisaoGrade direcao, bool depois)
    {
        if (direcao == DivisaoGrade.Nenhuma) throw new ArgumentException("Escolha colunas ou linhas.");
        var no = No(caminho);
        if (!no.EhCelula) throw new InvalidOperationException("Selecione uma célula (não um grupo).");
        var pai = Pai(caminho);
        var nova = new NoGrade();
        nova.CopiarConteudo(no);
        nova.Medida = null;
        nova.Rotulo = null;
        if (direcao == DivisaoGrade.Colunas) nova.Abertura = Espelhar(no.Abertura, depois);
        if (pai != null && pai.Divisao == direcao)
        {
            if (!pai.Correr && nova.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) nova.Abertura = AberturaCelula.Fixo;
            if (pai.Correr) nova.Abertura = Tipo == TipoEsquadria.Porta ? AberturaCelula.PortaCorrer : AberturaCelula.Correr;
            nova.Peso = no.Medida == null ? no.Peso : Math.Max(1, (int)Math.Round(LayoutGrade.Calcular(this).Medida(caminho) / 10));
            var i = caminho[^1] + (depois ? 1 : 0);
            pai.Filhos.Insert(i, nova);
            Normalizar(pai);
            return caminho.Take(caminho.Count - 1).Append(i).ToArray();
        }
        var antiga = new NoGrade();
        antiga.CopiarConteudo(no);
        antiga.Medida = null;
        if (nova.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) nova.Abertura = AberturaCelula.Fixo;
        if (antiga.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) antiga.Abertura = AberturaCelula.Fixo;
        no.Divisao = direcao;
        no.Correr = false;
        no.Filhos = depois ? new List<NoGrade> { antiga, nova } : new List<NoGrade> { nova, antiga };
        no.Abertura = AberturaCelula.Fixo;
        return caminho.Append(depois ? 1 : 0).ToArray();
    }

    /// <summary>Folha de giro ao lado de outra abre para o lado oposto (par de folhas com encontro no meio).</summary>
    private static AberturaCelula Espelhar(AberturaCelula a, bool depois) => a switch
    {
        AberturaCelula.GiroEsquerda when depois => AberturaCelula.GiroDireita,
        AberturaCelula.GiroDireita when !depois => AberturaCelula.GiroEsquerda,
        AberturaCelula.PortaGiroEsquerda when depois => AberturaCelula.PortaGiroDireita,
        AberturaCelula.PortaGiroDireita when !depois => AberturaCelula.PortaGiroEsquerda,
        _ => a,
    };

    /// <summary>Transforma a célula em <paramref name="folhas"/> folhas de correr (2 a 6); com 4 ou mais, as das pontas ficam fixas.</summary>
    public void FolhasDeCorrer(IReadOnlyList<int> caminho, int folhas)
    {
        if (folhas < 2 || folhas > 6) throw new ArgumentOutOfRangeException(nameof(folhas), "De 2 a 6 folhas.");
        var no = No(caminho);
        if (!no.EhCelula) throw new InvalidOperationException("Selecione uma célula (não um grupo).");
        var movel = Tipo == TipoEsquadria.Porta ? AberturaCelula.PortaCorrer : AberturaCelula.Correr;
        var filhos = Enumerable.Range(0, folhas).Select(i =>
        {
            var c = new NoGrade();
            c.CopiarConteudo(no);
            c.Rotulo = null;
            c.Abertura = folhas >= 4 && (i == 0 || i == folhas - 1) ? AberturaCelula.Fixo : movel;
            return c;
        }).ToList();
        no.Divisao = DivisaoGrade.Colunas;
        no.Correr = true;
        no.Filhos = filhos;
        no.Abertura = AberturaCelula.Fixo;
    }

    /// <summary>Remove a célula; as irmãs ocupam o espaço. Se sobrar só uma, o grupo vira essa célula.</summary>
    public void Remover(IReadOnlyList<int> caminho)
    {
        var pai = Pai(caminho) ?? throw new InvalidOperationException("A esquadria inteira não pode ser removida.");
        pai.Filhos.RemoveAt(caminho[^1]);
        if (pai.Filhos.Count == 1) Recolher(pai);
        else Normalizar(pai);
    }

    /// <summary>Transforma um grupo em uma única célula com o conteúdo da primeira célula.</summary>
    public void Mesclar(IReadOnlyList<int> caminho)
    {
        var no = No(caminho);
        if (no.EhCelula)
        {
            if (caminho.Count == 0) return;
            no = Pai(caminho)!;
        }
        var primeira = no.Celulas().First();
        var conteudo = new NoGrade();
        conteudo.CopiarConteudo(primeira);
        if (conteudo.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) conteudo.Abertura = AberturaCelula.Fixo;
        no.Divisao = DivisaoGrade.Nenhuma;
        no.Correr = false;
        no.Filhos = new List<NoGrade>();
        no.CopiarConteudo(conteudo);
    }

    private static void Recolher(NoGrade pai)
    {
        var unico = pai.Filhos[0];
        pai.Divisao = unico.Divisao;
        pai.Correr = unico.Correr;
        pai.Filhos = unico.Filhos;
        pai.CopiarConteudo(unico);
        if (!pai.Correr && pai.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) pai.Abertura = AberturaCelula.Fixo;
    }

    /// <summary>Garante que nem todas as irmãs tenham medida fixa (a última passa a ocupar o restante).</summary>
    public static void Normalizar(NoGrade pai)
    {
        if (pai.Filhos.Count > 0 && pai.Filhos.All(f => f.Medida != null)) pai.Filhos[^1].Medida = null;
        foreach (var f in pai.Filhos) if (f.Peso < 1) f.Peso = 1;
    }

    /// <summary>Divide igualmente o grupo que contém o nó.</summary>
    public void Igualar(IReadOnlyList<int> caminho)
    {
        var no = No(caminho);
        var grupo = no.EhCelula ? Pai(caminho) : no;
        if (grupo == null) return;
        foreach (var f in grupo.Filhos) { f.Medida = null; f.Peso = 1; }
    }

    /// <summary>Liga/desliga o deslizamento (correr) do grupo de colunas que contém a célula.</summary>
    public void AlternarCorrer(IReadOnlyList<int> caminho)
    {
        var no = No(caminho);
        var grupo = no.EhCelula ? Pai(caminho) : no;
        if (grupo == null || grupo.Divisao != DivisaoGrade.Colunas)
            throw new InvalidOperationException("Correr vale para um grupo de colunas: divida a célula em colunas primeiro.");
        if (grupo.Filhos.Any(f => !f.EhCelula)) throw new InvalidOperationException("As folhas de correr precisam ser células simples.");
        grupo.Correr = !grupo.Correr;
        var movel = Tipo == TipoEsquadria.Porta ? AberturaCelula.PortaCorrer : AberturaCelula.Correr;
        for (var i = 0; i < grupo.Filhos.Count; i++)
        {
            var f = grupo.Filhos[i];
            if (grupo.Correr) f.Abertura = grupo.Filhos.Count >= 4 && (i == 0 || i == grupo.Filhos.Count - 1) ? AberturaCelula.Fixo : movel;
            else if (f.Abertura is AberturaCelula.Correr or AberturaCelula.PortaCorrer) f.Abertura = AberturaCelula.Fixo;
            f.Medida = null;
            f.Peso = 1;
        }
    }

    /// <summary>Move a divisória entre os filhos <paramref name="indice"/> e <paramref name="indice"/>+1 do grupo.</summary>
    public void MoverDivisoria(IReadOnlyList<int> grupoCaminho, int indice, double deltaMm, double passo = 10)
    {
        var grupo = No(grupoCaminho);
        if (grupo.EhCelula || indice < 0 || indice + 1 >= grupo.Filhos.Count) return;
        var layout = LayoutGrade.Calcular(this);
        var medidas = grupo.Filhos.Select((_, k) => layout.Medida(grupoCaminho.Append(k).ToArray())).ToList();
        var a = grupo.Filhos[indice];
        var c = grupo.Filhos[indice + 1];
        var d = Math.Round(deltaMm / passo) * passo;
        var na = medidas[indice] + d;
        var nc = medidas[indice + 1] - d;
        if (na < 100 || nc < 100) return;
        if (a.Medida != null || c.Medida != null)
        {
            if (a.Medida != null) a.Medida = Math.Round(na);
            if (c.Medida != null) c.Medida = Math.Round(nc);
            if (a.Medida == null || c.Medida == null)
            {
                // a outra é proporcional: recalcula os pesos das proporcionais pelo tamanho atual
                PesosPorMedida(grupo, medidas, indice, na, nc);
            }
            return;
        }
        PesosPorMedida(grupo, medidas, indice, na, nc);
    }

    private static void PesosPorMedida(NoGrade grupo, List<double> medidas, int indice, double na, double nc)
    {
        var novas = medidas.ToList();
        novas[indice] = na;
        novas[indice + 1] = nc;
        for (var k = 0; k < grupo.Filhos.Count; k++)
            if (grupo.Filhos[k].Medida == null) grupo.Filhos[k].Peso = Math.Max(1, (int)Math.Round(novas[k] / 10));
    }

    /// <summary>Fixa a medida atual da célula (deixa de ser proporcional).</summary>
    public void FixarMedida(IReadOnlyList<int> caminho, double? medida = null)
    {
        if (caminho.Count == 0) return;
        var pai = Pai(caminho)!;
        var no = No(caminho);
        var atual = LayoutGrade.Calcular(this).Medida(caminho);
        no.Medida = Math.Round(medida ?? atual);
        if (pai.Filhos.All(f => f.Medida != null))
        {
            var outra = pai.Filhos.LastOrDefault(f => !ReferenceEquals(f, no)) ?? no;
            outra.Medida = null;
        }
    }

    // ------------------------------------------------------------------ resumo

    public IEnumerable<AberturaCelula> Aberturas() => Raiz.Celulas().Select(c => c.Abertura);

    public static bool EhPorta(AberturaCelula a) =>
        a is AberturaCelula.PortaGiroEsquerda or AberturaCelula.PortaGiroDireita or AberturaCelula.PortaVaivem or AberturaCelula.PortaPivotante or AberturaCelula.PortaCorrer;

    public static bool EhJanelaMovel(AberturaCelula a) =>
        a is AberturaCelula.GiroEsquerda or AberturaCelula.GiroDireita or AberturaCelula.MaximAr or AberturaCelula.Basculante or AberturaCelula.PivoHorizontal
            or AberturaCelula.PivoVertical or AberturaCelula.OsciloBatente or AberturaCelula.Correr;

    public static string NomeAbertura(AberturaCelula a) => a switch
    {
        AberturaCelula.Fixo => "Fixo",
        AberturaCelula.GiroEsquerda => "Giro (dobradiça à esquerda)",
        AberturaCelula.GiroDireita => "Giro (dobradiça à direita)",
        AberturaCelula.MaximAr => "Maxim-ar",
        AberturaCelula.Basculante => "Basculante",
        AberturaCelula.PivoHorizontal => "Pivotante horizontal",
        AberturaCelula.PivoVertical => "Pivotante vertical",
        AberturaCelula.OsciloBatente => "Oscilo-batente",
        AberturaCelula.Correr => "Correr (janela)",
        AberturaCelula.PortaGiroEsquerda => "Porta de giro (dobradiça à esquerda)",
        AberturaCelula.PortaGiroDireita => "Porta de giro (dobradiça à direita)",
        AberturaCelula.PortaVaivem => "Porta vaivém",
        AberturaCelula.PortaPivotante => "Porta pivotante",
        AberturaCelula.PortaCorrer => "Porta de correr",
        _ => "Passagem (vão livre)",
    };

    public static string NomePreenchimento(PreenchimentoCelula p) => p switch
    {
        PreenchimentoCelula.Vidro => "Vidro",
        PreenchimentoCelula.Cego => "Painel cego",
        PreenchimentoCelula.Almofadado => "Almofadado",
        PreenchimentoCelula.RipadoVertical => "Ripado vertical",
        PreenchimentoCelula.RipadoHorizontal => "Ripado horizontal (lambril)",
        PreenchimentoCelula.Veneziana => "Veneziana",
        PreenchimentoCelula.Trelica => "Treliça (muxarabi)",
        PreenchimentoCelula.Grade => "Grade (barras)",
        _ => "Vazio",
    };
}
