using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace Vetra.Revit.Motor;

/// <summary>
/// Arquivo de parâmetros compartilhados do Vetra (%AppData%\Vetra). Os GUIDs são derivados do nome e do tipo de dado,
/// portanto são sempre os mesmos em qualquer computador: famílias geradas em máquinas diferentes compartilham os parâmetros
/// e aparecem juntas em tabelas e etiquetas.
/// </summary>
internal sealed class ParametrosCompartilhados : IDisposable
{
    private const string Cabecalho =
        "# This is a Revit shared parameter file.\r\n# Do not edit manually.\r\n*META\tVERSION\tMINVERSION\r\nMETA\t2\t1\r\n" +
        "*GROUP\tID\tNAME\r\n*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\r\n";

    private readonly Application _app;
    private readonly string _original;
    private readonly DefinitionGroup _grupo;

    public static string Caminho => Path.Combine(ConfiguracaoVetra.Pasta, "Vetra_ParametrosCompartilhados.txt");

    public ParametrosCompartilhados(Application app)
    {
        _app = app;
        _original = app.SharedParametersFilename ?? "";
        Directory.CreateDirectory(ConfiguracaoVetra.Pasta);
        if (!File.Exists(Caminho) || new FileInfo(Caminho).Length == 0) File.WriteAllText(Caminho, Cabecalho, Encoding.Unicode);
        app.SharedParametersFilename = Caminho;
        var arquivo = app.OpenSharedParameterFile() ?? throw new InvalidOperationException("Não foi possível abrir o arquivo de parâmetros compartilhados do Vetra.");
        _grupo = arquivo.Groups.get_Item("Vetra") ?? arquivo.Groups.Create("Vetra");
    }

    /// <summary>GUID estável a partir do nome e do tipo de dado.</summary>
    public static Guid Guid(string nome, ForgeTypeId especie)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes("Vetra|" + nome + "|" + especie.TypeId));
        return new Guid(bytes);
    }

    public ExternalDefinition Definicao(string nome, ForgeTypeId especie, string? descricao)
    {
        if (_grupo.Definitions.get_Item(nome) is ExternalDefinition existente) return existente;
        var op = new ExternalDefinitionCreationOptions(nome, especie) { GUID = Guid(nome, especie), Description = descricao ?? "" };
        return (ExternalDefinition)_grupo.Definitions.Create(op);
    }

    public void Dispose()
    {
        try { _app.SharedParametersFilename = _original; } catch { /* arquivo original removido */ }
    }
}
