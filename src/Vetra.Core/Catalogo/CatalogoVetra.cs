using Vetra.Core.Modelo;

namespace Vetra.Core.Catalogo;

/// <summary>Resumo de um item do catálogo (sem a geometria).</summary>
/// <param name="Categoria">Grupo do catálogo (componentes de parede cortina ficam em <see cref="CategoriaVetra.Cortina"/>).</param>
/// <param name="CategoriaRevit">Categoria da família no Revit.</param>
public sealed record ItemCatalogo(string Id, CategoriaVetra Categoria, CategoriaVetra CategoriaRevit, ModeloFamilia Modelo, string Grupo, string Nome,
    string Descricao, IReadOnlyList<string> Cobertura);

/// <summary>Registro de todas as receitas do Vetra.</summary>
public static class CatalogoVetra
{
    public const string Versao = "1.0.0";

    private static readonly Lazy<IReadOnlyList<ItemCatalogo>> _itens = new(() =>
        Todas().Select(r => new ItemCatalogo(r.Id, CategoriaDoCatalogo(r), r.Categoria, r.Modelo, r.Grupo, r.Nome, r.Descricao, r.Cobertura.ToList())).ToList());

    /// <summary>Componentes de parede cortina são agrupados juntos, qualquer que seja a categoria Revit.</summary>
    public static CategoriaVetra CategoriaDoCatalogo(Receita r) =>
        r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina ? CategoriaVetra.Cortina : r.Categoria;

    /// <summary>Gera (novas instâncias de) todas as receitas.</summary>
    public static IEnumerable<Receita> Todas() =>
        Portas.Todas().Concat(Janelas.Todas()).Concat(Claraboias.Todas()).Concat(Cortina.Todas());

    public static IReadOnlyList<ItemCatalogo> Itens => _itens.Value;

    /// <summary>Cria uma nova receita a partir do identificador.</summary>
    public static Receita Criar(string id) =>
        Todas().FirstOrDefault(r => r.Id == id) ?? throw new KeyNotFoundException($"Receita '{id}' não existe no catálogo Vetra.");

    public static string NomeCategoria(CategoriaVetra c) => c switch
    {
        CategoriaVetra.Porta => "Portas",
        CategoriaVetra.Janela => "Janelas",
        CategoriaVetra.Claraboia => "Claraboias",
        _ => "Parede cortina",
    };
}
