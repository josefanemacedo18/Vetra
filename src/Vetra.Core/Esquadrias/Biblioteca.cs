namespace Vetra.Core.Esquadrias;

/// <summary>Item da biblioteca de esquadrias do usuário.</summary>
public sealed record ItemBiblioteca(string Nome, string Caminho, GradeEsquadria Grade, DateTime Alterado);

/// <summary>
/// Biblioteca de esquadrias personalizadas: um arquivo <c>.vetra.json</c> por modelo numa pasta
/// (padrão %AppData%\Vetra\Modelos). A pasta pode ser compartilhada pela equipe.
/// </summary>
public sealed class BibliotecaGrades
{
    public const string Extensao = ".vetra.json";

    public string Pasta { get; }

    public BibliotecaGrades(string pasta) => Pasta = pasta;

    public IReadOnlyList<ItemBiblioteca> Listar()
    {
        if (!Directory.Exists(Pasta)) return Array.Empty<ItemBiblioteca>();
        var itens = new List<ItemBiblioteca>();
        foreach (var arq in Directory.EnumerateFiles(Pasta, "*" + Extensao))
        {
            try
            {
                var g = GradeEsquadria.DeJson(File.ReadAllText(arq));
                itens.Add(new ItemBiblioteca(g.Nome, arq, g, File.GetLastWriteTime(arq)));
            }
            catch
            {
                // arquivo corrompido ou de outra versão: ignorado na lista
            }
        }
        return itens.OrderBy(i => i.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Salva (sobrescreve um modelo com o mesmo nome) e retorna o caminho.</summary>
    public string Salvar(GradeEsquadria g)
    {
        Directory.CreateDirectory(Pasta);
        var caminho = Path.Combine(Pasta, NomeArquivo(g.Nome) + Extensao);
        File.WriteAllText(caminho, g.ParaJson());
        return caminho;
    }

    public static GradeEsquadria Abrir(string caminho) => GradeEsquadria.DeJson(File.ReadAllText(caminho));

    public void Excluir(string caminho)
    {
        var cheio = Path.GetFullPath(caminho);
        if (!cheio.StartsWith(Path.GetFullPath(Pasta), StringComparison.OrdinalIgnoreCase) || !cheio.EndsWith(Extensao, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Só é possível excluir modelos da biblioteca.");
        File.Delete(cheio);
    }

    public static string NomeArquivo(string nome)
    {
        var invalidos = Path.GetInvalidFileNameChars();
        var s = new string((nome ?? "").Trim().Select(c => invalidos.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(s) ? "Esquadria" : s;
    }
}
