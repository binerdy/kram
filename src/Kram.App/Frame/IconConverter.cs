using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Kram.App.Frame;

public static class IconConverter
{
    public static IValueConverter Instance { get; } =
        new FuncValueConverter<string?, Geometry?>(name => name is not null && Application.Current!.TryFindResource(name, out var icon) ? icon as Geometry : null);
}
