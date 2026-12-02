namespace Vetra.Core.Esquadrias;

/// <summary>Célula posicionada (mm). X centrado na esquadria; Z a partir da base (piso nas portas, peitoril nas janelas).</summary>
public sealed record CelulaLayout(int[] Caminho, NoGrade No, double X0, double X1, double Z0, double Z1, int Trilho, bool TocaPiso, bool EmCorrer)
{
    public double Largura => X1 - X0;
    public double Altura => Z1 - Z0;
}

/// <summary>Divisória entre dois filhos de um grupo (para arrastar no editor).</summary>
public sealed record DivisoriaLayout(int[] Grupo, int Indice, bool Vertical, double Posicao, double Inicio, double Fim);

/// <summary>Retângulo em mm (montantes, travessas, marco).</summary>
public readonly record struct RetMm(double X0, double X1, double Z0, double Z1);

/// <summary>Cálculo numérico da grade (mesma regra das fórmulas geradas no Revit).</summary>
public sealed class LayoutGrade
{
    public List<CelulaLayout> Celulas { get; } = new();
    public List<RetMm> Montantes { get; } = new();
    public List<DivisoriaLayout> Divisorias { get; } = new();
    public Dictionary<string, RetMm> Nos { get; } = new();
    public Dictionary<string, double> Medidas { get; } = new();
    public RetMm Raiz { get; private set; }
    public double Largura { get; private set; }
    public double Altura { get; private set; }
    /// <summary>Linha de arranque do arco (topo em arco), ou altura total quando o topo é reto.</summary>
    public double Arranque { get; private set; }
    public List<string> Problemas { get; } = new();

    public static string Chave(IReadOnlyList<int> caminho) => string.Join("/", caminho);

    public double Medida(IReadOnlyList<int> caminho) => Medidas.TryGetValue(Chave(caminho), out var m) ? m : 0;

    public static LayoutGrade Calcular(GradeEsquadria g, double? largura = null, double? altura = null)
    {
        var l = new LayoutGrade { Largura = largura ?? g.Largura, Altura = altura ?? g.Altura };
        var porta = g.Tipo == TipoEsquadria.Porta;
        var flecha = g.Topo switch { TopoGrade.ArcoPleno => l.Largura / 2, TopoGrade.ArcoAbatido => g.Flecha, _ => 0 };
        l.Arranque = l.Altura - flecha;
        var z0 = porta ? 0 : g.Marco;
        var z1 = g.Topo == TopoGrade.Reto ? l.Altura - g.Marco : l.Arranque - g.Montante;
        l.Raiz = new RetMm(-l.Largura / 2 + g.Marco, l.Largura / 2 - g.Marco, z0, z1);
        l.Distribuir(g, g.Raiz, Array.Empty<int>(), l.Raiz, false, 0, porta);
        return l;
    }

    private void Distribuir(GradeEsquadria g, NoGrade no, int[] caminho, RetMm r, bool emCorrer, int trilho, bool porta)
    {
        Nos[Chave(caminho)] = r;
        if (no.EhCelula)
        {
            Celulas.Add(new CelulaLayout(caminho, no, r.X0, r.X1, r.Z0, r.Z1, trilho, porta && Math.Abs(r.Z0 - Raiz.Z0) < 1e-6, emCorrer));
            return;
        }
        var n = no.Filhos.Count;
        if (n == 0) { Problemas.Add($"Grupo {Rotulo(caminho)} sem células."); return; }
        var colunas = no.Divisao == DivisaoGrade.Colunas;
        var correr = no.Correr && colunas;
        var a0 = colunas ? r.X0 : r.Z0;
        var a1 = colunas ? r.X1 : r.Z1;
        var vao = correr ? -g.Transpasse : g.Montante;
        var disponivel = a1 - a0 - (n - 1) * vao;
        var fixo = no.Filhos.Where(f => f.Medida != null).Sum(f => f.Medida!.Value);
        var pesos = no.Filhos.Where(f => f.Medida == null).Sum(f => Math.Max(1, f.Peso));
        var resto = disponivel - fixo;
        if (pesos == 0 && Math.Abs(resto) > 0.5) Problemas.Add($"As medidas fixas do grupo {Rotulo(caminho)} não fecham o vão (sobra {resto:0} mm).");
        if (pesos > 0 && resto <= 0) Problemas.Add($"As medidas fixas do grupo {Rotulo(caminho)} ocupam todo o vão: diminua alguma medida.");
        var inicio = a0;
        for (var k = 0; k < n; k++)
        {
            var f = no.Filhos[k];
            var tamanho = f.Medida ?? (pesos > 0 ? resto * Math.Max(1, f.Peso) / pesos : 0);
            var fim = k == n - 1 && !correr ? a1 : inicio + tamanho;
            if (k == n - 1 && correr) fim = a1;
            var filhoCam = caminho.Append(k).ToArray();
            Medidas[Chave(filhoCam)] = fim - inicio;
            var rf = colunas ? new RetMm(inicio, fim, r.Z0, r.Z1) : new RetMm(r.X0, r.X1, inicio, fim);
            Distribuir(g, f, filhoCam, rf, correr, correr ? k % 2 : trilho, porta);
            if (k < n - 1)
            {
                var proximo = fim + vao;
                Divisorias.Add(new DivisoriaLayout(caminho, k, colunas, correr ? (fim + proximo) / 2 : (fim + proximo) / 2, colunas ? r.Z0 : r.X0, colunas ? r.Z1 : r.X1));
                if (!correr) Montantes.Add(colunas ? new RetMm(fim, proximo, r.Z0, r.Z1) : new RetMm(r.X0, r.X1, fim, proximo));
                inicio = proximo;
            }
        }
    }

    /// <summary>Caminho da célula que contém o ponto (mm), ou nulo.</summary>
    public int[]? Localizar(double x, double z) =>
        Celulas.LastOrDefault(c => x >= c.X0 && x <= c.X1 && z >= c.Z0 && z <= c.Z1)?.Caminho;

    /// <summary>Divisória mais próxima do ponto, dentro da tolerância (mm).</summary>
    public DivisoriaLayout? DivisoriaEm(double x, double z, double tolerancia)
    {
        DivisoriaLayout? melhor = null;
        var dist = tolerancia;
        foreach (var d in Divisorias)
        {
            var (p, q) = d.Vertical ? (x, z) : (z, x);
            if (q < d.Inicio || q > d.Fim) continue;
            var e = Math.Abs(p - d.Posicao);
            if (e <= dist) { dist = e; melhor = d; }
        }
        return melhor;
    }

    public static string Rotulo(IReadOnlyList<int> caminho) => caminho.Count == 0 ? "principal" : string.Join(".", caminho.Select(i => i + 1));
}

/// <summary>Validação da esquadria personalizada antes de gerar a receita (mensagens em português com a célula indicada).</summary>
public static class ValidadorGrade
{
    public static readonly int[] RaiosPermitidos = { 0, 1, 2, 3, 5 };
    public const int MaximoCelulas = 60;

    public static (List<string> Erros, List<string> Avisos) Validar(GradeEsquadria g)
    {
        var erros = new List<string>();
        var avisos = new List<string>();
        if (g.Largura < 200 || g.Largura > 12000) erros.Add("Largura deve ficar entre 200 e 12000 mm.");
        if (g.Altura < 200 || g.Altura > 8000) erros.Add("Altura deve ficar entre 200 e 8000 mm.");
        if (g.Marco < 10 || g.Montante < 10 || g.Perfil < 10) erros.Add("Marco, montante e perfil precisam ter ao menos 10 mm.");
        if (g.Profundidade < 30) erros.Add("Profundidade do marco precisa ter ao menos 30 mm.");
        if (g.Tipo == TipoEsquadria.Painel && !g.EmCortina) erros.Add("Painel só existe em parede cortina: escolha a hospedagem 'Cortina'.");
        if (g.EmCortina && g.Topo != TopoGrade.Reto) erros.Add("Em parede cortina o topo precisa ser reto (o painel é retangular).");
        if (g.Topo == TopoGrade.ArcoAbatido && (g.Flecha <= g.Marco + g.Montante + 50 || g.Flecha >= g.Largura / 2))
            erros.Add($"A flecha do arco abatido deve ficar entre {g.Marco + g.Montante + 50:0} mm e metade da largura.");
        if (!RaiosPermitidos.Contains(g.RaiosTopo)) erros.Add("A bandeira em leque aceita 0, 1, 2, 3 ou 5 raios.");
        if (g.RaiosTopo > 0 && g.Topo != TopoGrade.ArcoPleno) erros.Add("Raios (leque) só no topo em arco pleno.");
        if (g.Topo != TopoGrade.Reto && g.PreenchimentoTopo is not (PreenchimentoCelula.Vidro or PreenchimentoCelula.Cego))
            erros.Add("O arco do topo aceita vidro ou painel cego.");

        var celulas = g.Raiz.Celulas().ToList();
        if (celulas.Count > MaximoCelulas) erros.Add($"A esquadria tem {celulas.Count} células; o máximo é {MaximoCelulas}.");
        foreach (var no in g.Raiz.Todos())
        {
            if (!no.EhCelula && no.Filhos.Count < 2) erros.Add("Um grupo precisa de ao menos duas células.");
            if (no.Medida is <= 0) erros.Add("Medidas fixas precisam ser maiores que zero.");
            if (no.Correr)
            {
                if (no.Divisao != DivisaoGrade.Colunas) erros.Add("Correr só vale para grupos de colunas.");
                if (no.Filhos.Any(f => !f.EhCelula)) erros.Add("Folhas de correr precisam ser células simples (sem subdivisões).");
                if (no.Filhos.Count > 6) erros.Add("Um grupo de correr aceita até 6 folhas.");
                var movel = g.Tipo == TipoEsquadria.Porta ? AberturaCelula.PortaCorrer : AberturaCelula.Correr;
                if (!no.Filhos.Any(f => f.Abertura == movel)) erros.Add("Um grupo de correr precisa de ao menos uma folha que corre.");
                if (no.Filhos.Any(f => f.Abertura != AberturaCelula.Fixo && f.Abertura != movel))
                    erros.Add($"No grupo de correr cada folha é fixa ou de correr ({GradeEsquadria.NomeAbertura(movel)}).");
            }
        }

        var layout = LayoutGrade.Calcular(g);
        erros.AddRange(layout.Problemas);
        var temPorta = false;
        foreach (var c in layout.Celulas)
        {
            var nome = $"Célula {LayoutGrade.Rotulo(c.Caminho)}";
            var a = c.No.Abertura;
            var p = c.No.Preenchimento;
            if (a is AberturaCelula.Correr or AberturaCelula.PortaCorrer && !c.EmCorrer)
                erros.Add($"{nome}: folha de correr fora de um grupo de correr (use 'Correr' no grupo de colunas).");
            if (GradeEsquadria.EhPorta(a) || a == AberturaCelula.Passagem)
            {
                temPorta = true;
                if (g.Tipo != TipoEsquadria.Porta) erros.Add($"{nome}: folha de porta só em esquadria do tipo Porta.");
                else if (!c.TocaPiso) erros.Add($"{nome}: a folha de porta precisa chegar ao piso (deixe-a na linha de baixo).");
                if (GradeEsquadria.EhPorta(a) && (c.Largura < 400 || c.Largura > 1500)) erros.Add($"{nome}: folha de porta com {c.Largura:0} mm; use de 400 a 1500 mm.");
                if (GradeEsquadria.EhPorta(a) && c.Altura < 1800) erros.Add($"{nome}: folha de porta com {c.Altura:0} mm de altura; o mínimo é 1800 mm.");
            }
            if (GradeEsquadria.EhJanelaMovel(a) && g.Tipo == TipoEsquadria.Painel) erros.Add($"{nome}: painel de cortina só tem células fixas.");
            if (g.Tipo == TipoEsquadria.Painel && a == AberturaCelula.Passagem) erros.Add($"{nome}: painel de cortina não tem passagem.");
            if (c.Largura < 100 || c.Altura < 100) erros.Add($"{nome}: muito pequena ({c.Largura:0} x {c.Altura:0} mm); o mínimo é 100 mm.");
            if (GradeEsquadria.EhJanelaMovel(a) && (c.Largura < 2 * g.Perfil + 100 || c.Altura < 2 * g.Perfil + 100))
                erros.Add($"{nome}: folha que abre precisa de ao menos {2 * g.Perfil + 100:0} mm em cada direção.");
            if (c.No.DivisoesV is < 0 or > 12 || c.No.DivisoesH is < 0 or > 12) erros.Add($"{nome}: divisões entre 0 e 12.");
            if (c.No.Elementos is < 0 or > 60) erros.Add($"{nome}: elementos entre 0 e 60.");
            var (n, passo, ehX) = ConstrutorGrade.Elementos(g, c.No, c.Largura, c.Altura);
            if (n > 0 && passo <= ConstrutorGrade.LarguraElemento(c.No.Preenchimento) + 2)
                erros.Add($"{nome}: {n} elementos não cabem em {(ehX ? c.Largura : c.Altura):0} mm; diminua a quantidade.");
            if (p == PreenchimentoCelula.Almofadado)
            {
                // almofadas em grade: margem de 100 mm entre elas e ao menos 60 mm de almofada (folga do quadro incluída)
                var cols = c.No.DivisoesV + 1;
                var linhas = c.No.DivisoesV == 0 && c.No.DivisoesH == 0 ? 2 : c.No.DivisoesH + 1;
                var quadro = 2 * Math.Max(g.Montante, g.Perfil);
                if (c.Largura - quadro < (cols + 1) * 100 + cols * 60 || c.Altura - quadro < (linhas + 1) * 100 + linhas * 60)
                    erros.Add($"{nome}: {cols} x {linhas} almofadas não cabem em {c.Largura:0} x {c.Altura:0} mm; diminua as divisões.");
            }
            if (p == PreenchimentoCelula.Vazio && a != AberturaCelula.Passagem && c.No.Fundo == FundoCelula.Nenhum && g.Tipo != TipoEsquadria.Porta)
                avisos.Add($"{nome}: célula vazia (sem vidro nem painel).");
        }
        if (g.Tipo == TipoEsquadria.Porta && !temPorta) erros.Add("Uma porta precisa de ao menos uma folha de porta (ou passagem) na linha de baixo.");
        if (g.Tipo == TipoEsquadria.Porta && g.Altura < 1800) erros.Add("A altura de uma porta deve ser de ao menos 1800 mm.");
        var raiz = layout.Raiz;
        if (raiz.Z1 - raiz.Z0 < 200) erros.Add("Sobra pouca altura abaixo do arco: aumente a altura ou diminua a flecha.");

        foreach (var t in g.Tamanhos)
        {
            var copia = g.Copiar();
            copia.Largura = t.Largura;
            copia.Altura = t.Altura;
            copia.Tamanhos.Clear();
            var (e, _) = Validar(copia);
            foreach (var x in e) erros.Add($"Tamanho {t.Largura:0} x {t.Altura:0}: {x}");
        }
        return (erros.Distinct().ToList(), avisos.Distinct().ToList());
    }
}
