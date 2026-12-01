using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Vetra.Instalador;

/// <summary>
/// VetraSetup.exe
///   (sem argumentos)          abre o instalador
///   /uninstall                abre já desinstalando
///   /silent                   instala sem janela (com /uninstall, desinstala sem janela)
///   /allusers                 para todos os usuários (exige administrador)
///   /removerdados             ao desinstalar sem janela, apaga também %AppData%\Vetra
///   /revit:2027               versão do Revit (padrão: todas as compatíveis)
/// Código de saída: 0 = sucesso, 1 = erro.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool Tem(params string[] opcoes) => args.Any(a => opcoes.Any(o => string.Equals(a, o, StringComparison.OrdinalIgnoreCase)));
        var desinstalar = Tem("/uninstall", "/desinstalar", "-uninstall");
        var silencioso = Tem("/silent", "/s", "/quiet", "/q", "-silent");
        var todos = Tem("/allusers", "/todos");
        var removerDados = Tem("/removerdados", "/purge");
        var versoes = args.Where(a => a.StartsWith("/revit:", StringComparison.OrdinalIgnoreCase)).Select(a => a.Substring(7)).ToList();
        if (versoes.Count == 0) versoes = Instalacao.VersoesCompativeis.ToList();

        if (silencioso)
        {
            var log = Path.Combine(Path.GetTempPath(), "Vetra-instalador.log");
            void Log(string s)
            {
                try { File.AppendAllText(log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {s}{Environment.NewLine}"); }
                catch { /* log é opcional */ }
            }
            try
            {
                var invalidas = versoes.Except(Instalacao.VersoesCompativeis).ToList();
                if (invalidas.Count > 0) throw new ArgumentException($"Versão do Revit não suportada: {string.Join(", ", invalidas)}.");
                if (desinstalar) Instalacao.Desinstalar(todos, removerDados, Log);
                else Instalacao.Instalar(todos, versoes, Log);
                return 0;
            }
            catch (Exception ex)
            {
                Log("ERRO: " + ex.Message);
                return 1;
            }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new JanelaInstalador(desinstalar, todos));
        return 0;
    }
}
