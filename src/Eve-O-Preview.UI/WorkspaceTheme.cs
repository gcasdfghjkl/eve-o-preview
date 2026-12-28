using Avalonia;
using Avalonia.Media;

namespace EveOPreview.UI;

public sealed record WorkspaceTheme(string Name, string Background, string Sidebar, string Surface,
    string Inset, string Border, string Text, string Muted, string Accent, string AccentSurface, string Positive,
    string Danger, double Radius)
{
    public bool Legacy => Name == "Legacy";
    public bool IsDark => Name is "Dark" or "Obsidian";
    public bool Obsidian => Name == "Obsidian";
    public static readonly string[] AllNames = ["Obsidian", "Dark", "Light", "Legacy"];
    public static WorkspaceTheme Get(string? name) => name switch
    {
        "Light" => new("Light", "#F4F6FB", "#FFFFFF", "#FFFFFF", "#F4F6FB", "#DFE5EF", "#20283B", "#66728A", "#4D60CE", "#E9EDFF", "#18795A", "#BE3548", 12),
        "Legacy" => new("Legacy", "#F0F0F0", "#E8E8E8", "#FFFFFF", "#F5F5F5", "#B8B8B8", "#202020", "#585858", "#1E61AA", "#DCEBFA", "#247142", "#B62333", 2),
        "Obsidian" => new("Obsidian", "#070A11", "#0C111C", "#111827", "#0D1422", "#1F2E46", "#F1F5FD", "#8CA2C0", "#38BDF8", "#122B42", "#34D399", "#FB7185", 10),
        _ => new("Dark", "#10141E", "#141925", "#1B2231", "#151C29", "#2C3549", "#ECF0FA", "#A2AFC5", "#9CABFF", "#2B3657", "#7ED6B4", "#FF9BA6", 12),
    };
    public static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
    public IBrush ShellBackground => Obsidian
        ? new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#080C15"), 0.0),
                new GradientStop(Color.Parse("#0A101D"), 0.5),
                new GradientStop(Color.Parse("#06090F"), 1.0)
            }
        }
        : Brush(Background);
    public IBrush HeroBackground => Obsidian
        ? new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.8, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse("#112138"), 0.0),
                new GradientStop(Color.Parse("#101A2D"), 0.55),
                new GradientStop(Color.Parse("#0D1523"), 1.0)
            }
        }
        : Brush(Surface);
}
