using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Vetra.Revit.UI;

/// <summary>
/// Base das janelas do Vetra: enquanto a janela está aberta, qualquer erro não tratado na interface é mostrado
/// numa mensagem e registrado em %AppData%\Vetra\erros.log, em vez de subir para o Revit (que encerraria o programa).
/// </summary>
public class JanelaVetra : Window
{
    private static int _abertas;
    private static bool _mostrando;

    public JanelaVetra()
    {
        Loaded += (_, _) =>
        {
            if (_abertas++ == 0) Dispatcher.UnhandledException += Capturar;
        };
        Closed += (_, _) =>
        {
            if (--_abertas == 0) Dispatcher.UnhandledException -= Capturar;
        };
    }

    private static void Capturar(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        Registrar(e.Exception);
        if (_mostrando) return;
        _mostrando = true;
        try
        {
            MessageBox.Show(
                "O Vetra encontrou um erro na janela e o evitou para o Revit não fechar:\n\n" + e.Exception.Message +
                "\n\nO detalhe foi salvo em %AppData%\\Vetra\\erros.log. Você pode continuar usando a janela.",
                "Vetra", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch
        {
            // sem mensagem: o erro já foi registrado
        }
        finally
        {
            _mostrando = false;
        }
    }

    /// <summary>Registra o erro completo (com a pilha de chamadas) para diagnóstico.</summary>
    public static void Registrar(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(ConfiguracaoVetra.Pasta);
            File.AppendAllText(Path.Combine(ConfiguracaoVetra.Pasta, "erros.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  Vetra {Vetra.Core.Catalogo.CatalogoVetra.Versao}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // registro é opcional
        }
    }
}
