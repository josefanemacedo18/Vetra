using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vetra.Instalador;

/// <summary>Janela do instalador: versões do Revit, escopo (usuário ou todos), instalar, desinstalar e registro do que foi feito.</summary>
internal sealed class JanelaInstalador : Form
{
    private readonly Dictionary<string, CheckBox> _versoes = new();
    private readonly RadioButton _usuario = new() { Text = "Somente para mim (recomendado, não pede administrador)", AutoSize = true, Checked = true };
    private readonly RadioButton _todos = new() { Text = "Para todos os usuários deste computador (pede administrador)", AutoSize = true };
    private readonly TextBox _log = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
    private readonly Button _instalar = new() { AutoSize = true, Padding = new Padding(10, 3, 10, 3) };
    private readonly Button _desinstalar = new() { Text = "Desinstalar", AutoSize = true, Padding = new Padding(10, 3, 10, 3) };
    private readonly Button _fechar = new() { Text = "Fechar", AutoSize = true, Padding = new Padding(10, 3, 10, 3) };
    private readonly Label _situacao = new() { AutoSize = true, ForeColor = Color.DimGray };

    public JanelaInstalador(bool modoDesinstalar, bool todos)
    {
        Text = $"Vetra {Instalacao.Versao} — instalador";
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(640, 560);
        Icon = Icone();

        // layout com medidas explícitas (quadros de tamanho fixo, registro com altura fixa e botões sempre visíveis)
        const int largura = 600;
        var raiz = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18, 14, 18, 10), AutoScroll = true };
        raiz.Controls.Add(new Label { Text = "Vetra para Revit", Font = new Font("Segoe UI Semibold", 18f), AutoSize = true, ForeColor = Color.FromArgb(31, 78, 121) });
        raiz.Controls.Add(new Label
        {
            Text = $"Versão {Instalacao.Versao} — famílias paramétricas de portas, janelas, claraboias, parede cortina, vãos e guarda-corpos.",
            AutoSize = true, MaximumSize = new Size(largura, 0),
        });
        _situacao.Margin = new Padding(3, 4, 3, 8);
        raiz.Controls.Add(_situacao);

        var versoes = Instalacao.VersoesCompativeis;
        var grpRevit = new GroupBox { Text = "Revit", Size = new Size(largura, 34 + versoes.Length * 28) };
        for (var i = 0; i < versoes.Length; i++)
        {
            var v = versoes[i];
            var achado = Instalacao.CaminhoRevit(v) != null;
            var cb = new CheckBox
            {
                Text = achado ? $"Revit {v} — encontrado" : $"Revit {v} — não encontrado (pode instalar mesmo assim, se ele estiver em outra pasta)",
                Checked = true, Location = new Point(14, 24 + i * 28), Size = new Size(largura - 30, 24),
            };
            _versoes[v] = cb;
            grpRevit.Controls.Add(cb);
        }
        raiz.Controls.Add(grpRevit);

        var grpEscopo = new GroupBox { Text = "Instalar para", Size = new Size(largura, 84), Margin = new Padding(3, 8, 3, 3) };
        _usuario.AutoSize = false;
        _todos.AutoSize = false;
        _usuario.Location = new Point(14, 24);
        _usuario.Size = new Size(largura - 30, 24);
        _todos.Location = new Point(14, 52);
        _todos.Size = new Size(largura - 30, 24);
        grpEscopo.Controls.Add(_usuario);
        grpEscopo.Controls.Add(_todos);
        raiz.Controls.Add(grpEscopo);

        raiz.Controls.Add(new Label { Text = "Andamento:", AutoSize = true, Margin = new Padding(3, 10, 3, 2) });
        _log.Dock = DockStyle.None;
        _log.Size = new Size(largura, 170);
        raiz.Controls.Add(_log);

        var botoes = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Size = new Size(largura, 40), Margin = new Padding(3, 10, 3, 3) };
        botoes.Controls.Add(_fechar);
        botoes.Controls.Add(_desinstalar);
        botoes.Controls.Add(_instalar);
        raiz.Controls.Add(botoes);
        Controls.Add(raiz);
        AcceptButton = _instalar;
        CancelButton = _fechar;

        _todos.Checked = todos;
        _usuario.Checked = !todos;
        _instalar.Click += (_, _) => Executar(instalar: true);
        _desinstalar.Click += (_, _) => Executar(instalar: false);
        _fechar.Click += (_, _) => Close();
        AtualizarSituacao();

        Shown += (_, _) =>
        {
            Log("Pronto. Feche o Revit antes de instalar ou desinstalar.");
            if (modoDesinstalar) Executar(instalar: false);
        };
    }

    private void AtualizarSituacao()
    {
        var inst = Instalacao.Instalado();
        if (inst is { } i)
        {
            _situacao.Text = $"Instalado: versão {i.Versao} ({(i.Todos ? "todos os usuários" : "somente este usuário")}).";
            _instalar.Text = i.Versao == Instalacao.Versao ? "Reparar" : "Atualizar";
            _desinstalar.Enabled = true;
            if (i.Todos) _todos.Checked = true;
        }
        else
        {
            _situacao.Text = "O Vetra ainda não está instalado.";
            _instalar.Text = "Instalar";
            _desinstalar.Enabled = false;
        }
    }

    private void Log(string texto)
    {
        _log.AppendText($"{DateTime.Now:HH:mm:ss}  {texto}{Environment.NewLine}");
    }

    private void Executar(bool instalar)
    {
        var todos = _todos.Checked;
        if (todos && !Instalacao.EhAdministrador())
        {
            Log("Pedindo permissão de administrador...");
            var args = (instalar ? "" : "/uninstall ") + "/allusers";
            if (Instalacao.ReabrirComoAdministrador(args)) Close();
            else Log("Permissão de administrador recusada. Escolha \"Somente para mim\" ou tente de novo.");
            return;
        }
        while (Instalacao.RevitAberto())
        {
            var r = MessageBox.Show(this, "O Revit está aberto. Feche o Revit (salve seu trabalho) e clique em Repetir.", "Vetra",
                MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.Retry) return;
        }
        var removerDados = false;
        if (!instalar)
        {
            var r = MessageBox.Show(this,
                "Desinstalar o Vetra?\n\nDeseja apagar também suas configurações e a biblioteca de esquadrias criadas no criador (%AppData%\\Vetra)?\n\n" +
                "Sim = desinstalar e apagar   •   Não = desinstalar e manter   •   Cancelar = não desinstalar",
                "Vetra", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Cancel) return;
            removerDados = r == DialogResult.Yes;
        }
        UseWaitCursor = true;
        _instalar.Enabled = _desinstalar.Enabled = false;
        try
        {
            if (instalar)
            {
                var versoes = _versoes.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToList();
                Instalacao.Instalar(todos, versoes, Log);
                MessageBox.Show(this,
                    "Vetra instalado.\n\nAbra o Revit: a aba \"Vetra\" aparece na faixa de opções.\n\n" +
                    "Na primeira abertura o Revit pode perguntar sobre o add-in não assinado: escolha \"Sempre carregar\".",
                    "Vetra", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                Instalacao.Desinstalar(todos, removerDados, Log);
                MessageBox.Show(this, "Vetra desinstalado.", "Vetra", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            Log("ERRO: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Vetra", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
            _instalar.Enabled = true;
            AtualizarSituacao();
        }
    }

    /// <summary>Ícone desenhado em código (janela com caixilho), sem arquivo de imagem.</summary>
    private static Icon Icone()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var vidro = new SolidBrush(Color.FromArgb(160, 205, 235));
            using var caneta = new Pen(Color.FromArgb(31, 78, 121), 3);
            g.FillRectangle(vidro, 4, 4, 24, 24);
            g.DrawRectangle(caneta, 4, 4, 24, 24);
            g.DrawLine(caneta, 16, 4, 16, 28);
            g.DrawLine(caneta, 4, 16, 28, 16);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
