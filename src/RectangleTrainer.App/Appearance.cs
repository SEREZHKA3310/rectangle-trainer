using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace RectangleTrainer.App;

internal static class Appearance
{
    public static void Apply(Application application, bool dark, string accentColor)
    {
        application.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        var resources = application.Resources;
        void Set(string key, string light, string night) =>
            resources[key] = new SolidColorBrush(Color.Parse(dark ? night : light));
        Set("PageBrush", "#EFF3F5", "#101C29");
        Set("CardBrush", "#FFFFFF", "#203043");
        Set("InkBrush", "#182F42", "#F1F6F9");
        Set("MutedBrush", "#475F71", "#BAD0E0");
        Set("RuleBrush", "#CCD9E0", "#3B5061");
        Set("SuccessBrush", "#D7F5E6", "#1A493C");
        Set("SuccessInkBrush", "#164C37", "#9DECC3");
        Set("ErrorBrush", "#FCE6DE", "#58352F");
        Set("ErrorInkBrush", "#823B24", "#FFCAAF");

        Set("FigurePaper1", "#E3F5F0", "#20403F");
        SetFigureTint(1, "#087E82", "#6DE5D5");
        Set("FigurePaper2", "#FFF0D7", "#433B2D");
        SetFigureTint(2, "#A36413", "#FFC968");
        Set("FigurePaper3", "#F1EAFB", "#39334E");
        SetFigureTint(3, "#7655BD", "#C6A9FF");
        void SetFigureTint(int index, string light, string night)
        {
            var tint = Color.Parse(dark ? night : light);
            resources[$"FigureTint{index}"] = tint;
            resources[$"FigureRule{index}"] = new SolidColorBrush(tint, .55);
        }

        var accent = Color.Parse(accentColor);
        var ink = ContrastInk(accent);
        resources["ActionBrush"] = new SolidColorBrush(accent);
        resources["ActionInkBrush"] = ink;
        // Blending with the surface keeps selection legible for old custom accents.
        var surface = Color.Parse(dark ? "#24384A" : "#FFFFFF");
        resources["SelectionBrush"] = new SolidColorBrush(Color.FromRgb(
            (byte)((accent.R + 3 * surface.R) / 4),
            (byte)((accent.G + 3 * surface.G) / 4),
            (byte)((accent.B + 3 * surface.B) / 4)));
    }

    private static IBrush ContrastInk(Color color)
    {
        static double Linear(byte channel)
        {
            var x = channel / 255.0;
            return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
        }
        double luminance = .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        return luminance > .179 ? Brushes.Black : Brushes.White;
    }
}
