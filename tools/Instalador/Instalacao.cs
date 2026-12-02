using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using Microsoft.Win32;

namespace Vetra.Instalador;

/// <summary>Instala, atualiza e remove o Vetra nas pastas de add-ins do Revit.</summary>
internal static class Instalacao
{
    /// <summary>Versões do Revit compatíveis com esta compilação do plugin (.NET 10 = Revit 2027).</summary>
    public static readonly string[] VersoesCompativeis = { "2027" };

    public const string ChaveDesinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Vetra";
    public const string NomeExibido = "Vetra para Revit";

    public static string Versao
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v == null ? "?" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public static bool EhAdministrador()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>Pasta de add-ins: do usuário (%AppData%) ou de todos os usuários (%ProgramData%).</summary>
    public static string PastaAddins(bool todos, string versao) =>
        Path.Combine(Environment.GetFolderPath(todos ? Environment.SpecialFolder.CommonApplicationData : Environment.SpecialFolder.ApplicationData),
            "Autodesk", "Revit", "Addins", versao);

    /// <summary>Pasta onde fica a cópia do instalador usada para desinstalar.</summary>
    public static string PastaInstalador(bool todos) =>
        Path.Combine(Environment.GetFolderPath(todos ? Environment.SpecialFolder.CommonApplicationData : Environment.SpecialFolder.LocalApplicationData),
            "Vetra", "Instalador");

    /// <summary>Caminho do Revit.exe da versão, se encontrado.</summary>
    public static string? CaminhoRevit(string versao)
    {
        foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            try
            {
                using var k = hive.OpenSubKey($@"SOFTWARE\Autodesk\Revit\Autodesk Revit {versao}");
                var local = k?.GetValue("InstallationLocation") as string ?? k?.GetValue("Location") as string;
                if (!string.IsNullOrEmpty(local) && File.Exists(Path.Combine(local, "Revit.exe"))) return Path.Combine(local, "Revit.exe");
            }
            catch
            {
                // registro inacessível: tenta a pasta padrão
            }
        }
        var padrao = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Autodesk", $"Revit {versao}", "Revit.exe");
        return File.Exists(padrao) ? padrao : null;
    }

    public static bool RevitAberto() => Process.GetProcessesByName("Revit").Length > 0;

    /// <summary>Instalação existente (versão do registro e onde está), ou nulo.</summary>
    public static (string Versao, bool Todos)? Instalado()
    {
        foreach (var (hive, todos) in new[] { (Registry.CurrentUser, false), (Registry.LocalMachine, true) })
        {
            using var k = hive.OpenSubKey(ChaveDesinstalar);
            if (k?.GetValue("DisplayVersion") is string v) return (v, todos);
        }
        foreach (var versao in VersoesCompativeis)
        {
            if (File.Exists(Path.Combine(PastaAddins(false, versao), "Vetra.addin"))) return ("?", false);
            if (File.Exists(Path.Combine(PastaAddins(true, versao), "Vetra.addin"))) return ("?", true);
        }
        return null;
    }

    private static IEnumerable<(string Nome, Func<Stream> Abrir)> Carga()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var r in asm.GetManifestResourceNames().Where(n => n.StartsWith("carga/", StringComparison.Ordinal)))
        {
            var nome = r.Substring("carga/".Length);
            yield return (nome, () => asm.GetManifestResourceStream(r) ?? throw new InvalidDataException("Recurso ausente: " + r));
        }
    }

    private static Stream Manifesto() =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("manifesto/Vetra.addin") ?? throw new InvalidDataException("Manifesto Vetra.addin ausente no instalador.");

    /// <summary>Copia o plugin e o manifesto para as versões do Revit indicadas e registra o desinstalador.</summary>
    public static void Instalar(bool todos, IReadOnlyCollection<string> versoes, Action<string> log)
    {
        if (versoes.Count == 0) throw new InvalidOperationException("Escolha ao menos uma versão do Revit.");
        if (todos && !EhAdministrador()) throw new UnauthorizedAccessException("Instalar para todos os usuários exige executar como administrador.");
        if (!Carga().Any()) throw new InvalidDataException("O instalador não contém os arquivos do plugin. Recompile tools/Instalador.");
        if (RevitAberto()) throw new InvalidOperationException("Feche o Revit antes de instalar (os arquivos do plugin ficam em uso enquanto ele está aberto).");

        // remove a instalação do outro escopo para o Revit não carregar o Vetra duas vezes
        var outro = Instalado();
        if (outro is { } o && o.Todos != todos)
        {
            if (o.Todos && !EhAdministrador())
                throw new UnauthorizedAccessException("O Vetra já está instalado para todos os usuários. Desinstale essa instalação (como administrador) ou instale para todos os usuários.");
            log("Removendo a instalação anterior em outro escopo...");
            Remover(o.Todos, log, removerRegistro: true);
        }

        foreach (var versao in versoes)
        {
            var addins = PastaAddins(todos, versao);
            var destino = Path.Combine(addins, "Vetra");
            Directory.CreateDirectory(destino);
            foreach (var (nome, abrir) in Carga())
            {
                var arq = Path.Combine(destino, nome);
                PermitirEscrita(arq);
                using var origem = abrir();
                using var saida = File.Create(arq);
                origem.CopyTo(saida);
            }
            // símbolos de depuração antigos (versões instaladas pelo script de desenvolvedor) não servem mais
            foreach (var pdb in Directory.GetFiles(destino, "*.pdb")) TentarApagar(pdb);
            PermitirEscrita(Path.Combine(addins, "Vetra.addin"));
            using (var m = Manifesto())
            using (var f = File.Create(Path.Combine(addins, "Vetra.addin")))
                m.CopyTo(f);
            log($"Revit {versao}: plugin copiado para {destino}");
        }

        // cópia do instalador para desinstalar pelo Windows (Configurações › Aplicativos)
        var pastaInst = PastaInstalador(todos);
        Directory.CreateDirectory(pastaInst);
        var exe = Path.Combine(pastaInst, "VetraSetup.exe");
        var atual = Assembly.GetExecutingAssembly().Location;
        if (!string.Equals(Path.GetFullPath(atual), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase))
        {
            // a cópia serve só para desinstalar pelo Windows: se não puder ser trocada, o plugin continua instalado
            if (!CopiarInstalador(atual, exe, log))
            {
                exe = atual;
                log("Aviso: a cópia do instalador para desinstalação não pôde ser atualizada; o registro aponta para este arquivo. O plugin foi instalado normalmente.");
            }
        }

        var hive = todos ? Registry.LocalMachine : Registry.CurrentUser;
        using (var k = hive.CreateSubKey(ChaveDesinstalar))
        {
            k.SetValue("DisplayName", NomeExibido);
            k.SetValue("DisplayVersion", Versao);
            k.SetValue("Publisher", "Vetra");
            k.SetValue("DisplayIcon", exe);
            k.SetValue("InstallLocation", PastaAddins(todos, versoes.First()));
            k.SetValue("UninstallString", $"\"{exe}\" /uninstall" + (todos ? " /allusers" : ""));
            k.SetValue("QuietUninstallString", $"\"{exe}\" /uninstall /silent" + (todos ? " /allusers" : ""));
            k.SetValue("VersoesRevit", string.Join(";", versoes));
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("EstimatedSize", 2048, RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        log($"Vetra {Versao} instalado. Abra o Revit: a aba \"Vetra\" aparece na faixa de opções.");
    }

    /// <summary>Remove o plugin de todas as versões compatíveis no escopo indicado.</summary>
    public static void Desinstalar(bool todos, bool removerDados, Action<string> log)
    {
        if (todos && !EhAdministrador()) throw new UnauthorizedAccessException("Desinstalar a instalação de todos os usuários exige executar como administrador.");
        if (RevitAberto()) throw new InvalidOperationException("Feche o Revit antes de desinstalar.");
        Remover(todos, log, removerRegistro: true);
        if (removerDados)
        {
            var dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vetra");
            if (Directory.Exists(dados))
            {
                ApagarPasta(dados);
                log("Configurações, biblioteca de esquadrias e parâmetros compartilhados do Vetra removidos.");
            }
        }
        else log("Suas configurações e a biblioteca de esquadrias (%AppData%\\Vetra) foram mantidas.");
        ApagarCopiaDoInstalador(todos);
        log("Vetra desinstalado.");
    }

    private static void Remover(bool todos, Action<string> log, bool removerRegistro)
    {
        foreach (var versao in VersoesCompativeis)
        {
            var addins = PastaAddins(todos, versao);
            var manifesto = Path.Combine(addins, "Vetra.addin");
            var pasta = Path.Combine(addins, "Vetra");
            if (File.Exists(manifesto))
            {
                PermitirEscrita(manifesto);
                File.Delete(manifesto);
            }
            if (Directory.Exists(pasta)) ApagarPasta(pasta);
            log($"Revit {versao}: plugin removido de {addins}");
        }
        if (!removerRegistro) return;
        try { (todos ? Registry.LocalMachine : Registry.CurrentUser).DeleteSubKeyTree(ChaveDesinstalar, false); }
        catch { /* sem registro */ }
    }

    /// <summary>O executável em uso não pode se apagar: agenda a remoção para alguns segundos depois.</summary>
    private static void ApagarCopiaDoInstalador(bool todos)
    {
        var pasta = PastaInstalador(todos);
        var exe = Path.Combine(pasta, "VetraSetup.exe");
        if (!File.Exists(exe)) return;
        var atual = Assembly.GetExecutingAssembly().Location;
        if (!string.Equals(Path.GetFullPath(atual), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase))
        {
            TentarApagar(exe);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping 127.0.0.1 -n 3 > nul & del /f /q \"{exe}\" & rmdir \"{pasta}\"")
            {
                CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden,
            });
        }
        catch
        {
            // fica a cópia do instalador; não atrapalha nada
        }
    }

    /// <summary>Apaga a pasta inteira, inclusive arquivos marcados como somente leitura.</summary>
    private static void ApagarPasta(string pasta)
    {
        foreach (var arq in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories)) PermitirEscrita(arq);
        Directory.Delete(pasta, true);
    }

    /// <summary>Tira o atributo somente leitura (arquivos extraídos de .zip ou copiados de mídia podem vir assim).</summary>
    private static void PermitirEscrita(string arq)
    {
        try
        {
            if (File.Exists(arq) && (File.GetAttributes(arq) & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(arq, File.GetAttributes(arq) & ~FileAttributes.ReadOnly);
        }
        catch
        {
            // sem permissão para mudar atributos: a cópia informa o erro
        }
    }

    /// <summary>
    /// Copia o instalador para a pasta de desinstalação. Se a cópia antiga estiver somente leitura, em uso (aberta por
    /// outra janela do instalador) ou bloqueada pelo antivírus, ela é renomeada (o Windows permite renomear um .exe em
    /// execução) e a nova é gravada no lugar. Retorna false se mesmo assim não der.
    /// </summary>
    private static bool CopiarInstalador(string origem, string destino, Action<string> log)
    {
        var pasta = Path.GetDirectoryName(destino)!;
        foreach (var velho in Directory.GetFiles(pasta, "VetraSetup.antigo-*.exe")) TentarApagar(velho);
        try
        {
            PermitirEscrita(destino);
            File.Copy(origem, destino, true);
            PermitirEscrita(destino);
            return true;
        }
        catch (Exception e1) when (e1 is UnauthorizedAccessException or IOException)
        {
            try
            {
                var antigo = Path.Combine(pasta, $"VetraSetup.antigo-{DateTime.Now:yyyyMMddHHmmss}.exe");
                File.Move(destino, antigo);
                File.Copy(origem, destino, true);
                PermitirEscrita(destino);
                TentarApagar(antigo);
                return true;
            }
            catch (Exception e2)
            {
                log($"Cópia do instalador em {destino}: {e1.Message} / {e2.Message}");
                return false;
            }
        }
    }

    private static void TentarApagar(string arq)
    {
        PermitirEscrita(arq);
        try { File.Delete(arq); }
        catch { /* em uso ou sem permissão */ }
    }

    /// <summary>Reabre o instalador como administrador (para instalar ou remover para todos os usuários).</summary>
    public static bool ReabrirComoAdministrador(string argumentos)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, argumentos) { UseShellExecute = true, Verb = "runas" });
            return true;
        }
        catch
        {
            return false; // o usuário recusou a elevação
        }
    }
}
