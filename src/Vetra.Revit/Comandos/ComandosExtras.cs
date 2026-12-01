using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;
using Vetra.Revit.Motor;
using Vetra.Revit.UI;
using ComboBox = System.Windows.Controls.ComboBox;
using ComboBoxItem = System.Windows.Controls.ComboBoxItem;
using TextBox = System.Windows.Controls.TextBox;

namespace Vetra.Revit.Comandos;

[Transaction(TransactionMode.Manual)]
public sealed class CmdVaos : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.Vao; }

/// <summary>Cria um shaft (abertura vertical nativa) atravessando lajes, forros e telhados entre dois níveis.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdShaft : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var uidoc = data.Application.ActiveUIDocument;
        var doc = uidoc?.Document;
        if (doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto e uma vista de planta para criar o shaft.");
            return Result.Cancelled;
        }
        if (uidoc!.ActiveView is not ViewPlan)
        {
            TaskDialog.Show("Vetra", "Ative uma vista de planta e execute o comando novamente.");
            return Result.Cancelled;
        }
        var niveis = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().OrderBy(l => l.Elevation).ToList();
        if (niveis.Count < 2)
        {
            TaskDialog.Show("Vetra", "O projeto precisa de pelo menos dois níveis.");
            return Result.Cancelled;
        }
        var cfg = ConfiguracaoVetra.Carregar();
        var janela = new JanelaShaft(niveis, cfg);
        Execucao.Dono(janela, data.Application);
        if (janela.ShowDialog() != true) return Result.Cancelled;

        XYZ centro;
        try
        {
            centro = uidoc.Selection.PickPoint(ObjectSnapTypes.Endpoints | ObjectSnapTypes.Intersections | ObjectSnapTypes.Midpoints | ObjectSnapTypes.Centers,
                "Vetra: clique no centro do shaft");
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Cancelled;
        }

        var l = Unidades.Mm(janela.LarguraMm) / 2;
        var c = Unidades.Mm(janela.ComprimentoMm) / 2;
        var z = janela.Base.Elevation;
        var perfil = new CurveArray();
        if (janela.Circular)
        {
            perfil.Append(Arc.Create(new XYZ(centro.X - l, centro.Y, z), new XYZ(centro.X + l, centro.Y, z), new XYZ(centro.X, centro.Y + l, z)));
            perfil.Append(Arc.Create(new XYZ(centro.X + l, centro.Y, z), new XYZ(centro.X - l, centro.Y, z), new XYZ(centro.X, centro.Y - l, z)));
        }
        else
        {
            var p = new[] { new XYZ(centro.X - l, centro.Y - c, z), new XYZ(centro.X + l, centro.Y - c, z), new XYZ(centro.X + l, centro.Y + c, z), new XYZ(centro.X - l, centro.Y + c, z) };
            for (var i = 0; i < 4; i++) perfil.Append(Line.CreateBound(p[i], p[(i + 1) % 4]));
        }
        var ok = ColetorFalhas.Executar(doc, "shaft", false, () =>
        {
            var abertura = doc.Create.NewOpening(janela.Base, janela.Topo, perfil);
            abertura.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)?.Set("Vetra — shaft " + (janela.Circular ? "circular" : "retangular"));
        }, out var coletor);
        if (!ok)
        {
            message = string.Join("; ", coletor.Erros);
            TaskDialog.Show("Vetra", "Não foi possível criar o shaft: " + message);
            return Result.Failed;
        }
        return Result.Succeeded;
    }
}

/// <summary>Dimensões, forma e níveis do shaft.</summary>
public sealed class JanelaShaft : Window
{
    private readonly TextBox _largura = new() { Text = "800", Width = 120 };
    private readonly TextBox _comprimento = new() { Text = "1200", Width = 120 };
    private readonly ComboBox _forma = new() { Width = 160 };
    private readonly ComboBox _base = new() { Width = 220 };
    private readonly ComboBox _topo = new() { Width = 220 };
    private readonly ConfiguracaoVetra _cfg;

    public double LarguraMm { get; private set; }
    public double ComprimentoMm { get; private set; }
    public bool Circular => _forma.SelectedIndex == 1;
    public Level Base => (Level)((ComboBoxItem)_base.SelectedItem).Tag;
    public Level Topo => (Level)((ComboBoxItem)_topo.SelectedItem).Tag;

    public JanelaShaft(IReadOnlyList<Level> niveis, ConfiguracaoVetra cfg)
    {
        _cfg = cfg;
        Title = "Vetra — Shaft multipavimento";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _forma.Items.Add("Retangular");
        _forma.Items.Add("Circular");
        _forma.SelectedIndex = 0;
        foreach (var n in niveis)
        {
            _base.Items.Add(new ComboBoxItem { Content = n.Name, Tag = n });
            _topo.Items.Add(new ComboBoxItem { Content = n.Name, Tag = n });
        }
        _base.SelectedIndex = 0;
        _topo.SelectedIndex = niveis.Count - 1;
        _largura.Text = (800 / cfg.FatorUnidade).ToString("0.##");
        _comprimento.Text = (1200 / cfg.FatorUnidade).ToString("0.##");
        var p = new StackPanel { Margin = new Thickness(14) };
        UIElement Linha(string rotulo, System.Windows.Controls.Control c)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            sp.Children.Add(new TextBlock { Text = rotulo, Width = 170, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(c);
            return sp;
        }
        p.Children.Add(Linha("Forma:", _forma));
        p.Children.Add(Linha($"Largura / diâmetro ({cfg.Unidade}):", _largura));
        p.Children.Add(Linha($"Comprimento ({cfg.Unidade}):", _comprimento));
        p.Children.Add(Linha("Nível da base:", _base));
        p.Children.Add(Linha("Nível do topo:", _topo));
        p.Children.Add(new TextBlock { Text = "Depois de OK, clique na planta no centro do shaft.", Foreground = System.Windows.Media.Brushes.DimGray, Margin = new Thickness(0, 4, 0, 8) });
        var ok = new Button { Content = "OK", IsDefault = true, Padding = new Thickness(16, 4, 16, 4), HorizontalAlignment = HorizontalAlignment.Right };
        ok.Click += (_, _) => Confirmar();
        p.Children.Add(ok);
        Content = p;
    }

    private void Confirmar()
    {
        double Ler(TextBox t) => double.TryParse(t.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v * _cfg.FatorUnidade : 0;
        LarguraMm = Ler(_largura);
        ComprimentoMm = Circular ? LarguraMm : Ler(_comprimento);
        if (LarguraMm < 10 || ComprimentoMm < 10)
        {
            MessageBox.Show(this, "Informe dimensões válidas.", "Vetra");
            return;
        }
        if (Topo.Elevation <= Base.Elevation)
        {
            MessageBox.Show(this, "O nível do topo precisa estar acima do nível da base.", "Vetra");
            return;
        }
        DialogResult = true;
    }
}

/// <summary>Cria tabelas de quantitativos de portas, janelas e claraboias, vãos e painéis com os parâmetros Vetra.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdTabelas : IExternalCommand
{
    private static readonly (BuiltInCategory Cat, string Nome, string? Uso)[] Categorias =
    {
        (BuiltInCategory.OST_Doors, "Vetra - Quadro de portas", null),
        (BuiltInCategory.OST_Windows, "Vetra - Quadro de janelas e claraboias", null),
        (BuiltInCategory.OST_GenericModel, "Vetra - Quadro de vãos e alçapões", null),
        (BuiltInCategory.OST_CurtainWallPanels, "Vetra - Quadro de painéis de parede cortina", null),
        (BuiltInCategory.OST_GenericModel, "Vetra - Quadro de guarda-corpos", "Guarda-corpo"),
    };

    /// <summary>Campos Vetra (nome do núcleo, tipo de dado) incluídos nas tabelas, na ordem.</summary>
    private static readonly (string Nome, ForgeTypeId Especie)[] CamposVetra =
    {
        ("Tipo_Abertura", SpecTypeId.String.Text), ("Numero_Folhas", SpecTypeId.Int.Integer), ("Uso", SpecTypeId.String.Text), ("Usos_Indicados", SpecTypeId.String.Text),
        ("Material_Folha", SpecTypeId.Reference.Material), ("Material_Marco", SpecTypeId.Reference.Material), ("Material_Vidro", SpecTypeId.Reference.Material),
        ("Tipo_Vidro", SpecTypeId.String.Text), ("Resistencia_Fogo", SpecTypeId.Int.Integer), ("Isolamento_Acustico_Rw", SpecTypeId.Int.Integer),
        ("Transmitancia_U", SpecTypeId.Number), ("Classificacao_OmniClass", SpecTypeId.String.Text), ("Codigo_Uniformat", SpecTypeId.String.Text),
    };

    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var doc = data.Application.ActiveUIDocument?.Document;
        if (doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto para criar as tabelas.");
            return Result.Cancelled;
        }
        var cfg = ConfiguracaoVetra.Carregar();
        var criadas = new List<string>();
        var ok = ColetorFalhas.Executar(doc, "tabelas", false, () =>
        {
            foreach (var (cat, nome, usoFiltro) in Categorias)
            {
                var existente = new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule)).Cast<ViewSchedule>().FirstOrDefault(v => v.Name == nome);
                if (existente != null) continue;
                var t = ViewSchedule.CreateSchedule(doc, new ElementId(cat));
                t.Name = nome;
                var def = t.Definition;
                var disponiveis = def.GetSchedulableFields();
                ScheduleField? Adicionar(ElementId id)
                {
                    var f = disponiveis.FirstOrDefault(x => x.ParameterId == id);
                    return f == null ? null : def.AddField(f);
                }
                var familiaTipo = Adicionar(new ElementId(BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM));
                foreach (var bip in new[] { BuiltInParameter.ALL_MODEL_TYPE_MARK, BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM,
                             BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.WINDOW_HEIGHT, BuiltInParameter.FAMILY_HEIGHT_PARAM })
                    Adicionar(new ElementId(bip));
                foreach (var (n, esp) in CamposVetra)
                {
                    var spe = SharedParameterElement.Lookup(doc, ParametrosCompartilhados.Guid(cfg.NomeParametro(n), esp));
                    if (spe != null) Adicionar(spe.Id);
                }
                if (usoFiltro != null)
                {
                    var speUso = SharedParameterElement.Lookup(doc, ParametrosCompartilhados.Guid(cfg.NomeParametro("Uso"), SpecTypeId.String.Text));
                    var campoUso = speUso == null ? null : Enumerable.Range(0, def.GetFieldCount()).Select(def.GetField).FirstOrDefault(f => f.ParameterId == speUso.Id);
                    if (campoUso != null) def.AddFilter(new ScheduleFilter(campoUso.FieldId, ScheduleFilterType.Equal, usoFiltro));
                }
                def.AddField(ScheduleFieldType.Count);
                def.IsItemized = false;
                def.ShowGrandTotal = true;
                def.ShowGrandTotalCount = true;
                if (familiaTipo != null) def.AddSortGroupField(new ScheduleSortGroupField(familiaTipo.FieldId));
                criadas.Add(nome);
            }
        }, out var c);
        if (!ok)
        {
            message = string.Join("; ", c.Erros);
            TaskDialog.Show("Vetra", "Não foi possível criar as tabelas: " + message);
            return Result.Failed;
        }
        TaskDialog.Show("Vetra", criadas.Count == 0
            ? "As tabelas Vetra já existem neste projeto."
            : "Tabelas criadas:\n" + string.Join("\n", criadas) +
              "\n\nOs campos Vetra aparecem quando o projeto contém famílias geradas com parâmetros compartilhados.");
        return Result.Succeeded;
    }
}
