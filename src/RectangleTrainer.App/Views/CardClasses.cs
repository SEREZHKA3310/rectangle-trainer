using Avalonia;
using Avalonia.Controls;

namespace RectangleTrainer.App;

internal sealed class CardClasses : AvaloniaObject
{
    public static readonly AttachedProperty<bool> ReachedProperty =
        AvaloniaProperty.RegisterAttached<CardClasses, Control, bool>("Reached");
    public static readonly AttachedProperty<bool> CurrentProperty =
        AvaloniaProperty.RegisterAttached<CardClasses, Control, bool>("Current");
    public static readonly AttachedProperty<bool> SelectedProperty =
        AvaloniaProperty.RegisterAttached<CardClasses, Control, bool>("Selected");
    public static readonly AttachedProperty<bool> AssignedProperty =
        AvaloniaProperty.RegisterAttached<CardClasses, Control, bool>("Assigned");

    static CardClasses()
    {
        BindClass(ReachedProperty, "reached");
        BindClass(CurrentProperty, "current");
        BindClass(SelectedProperty, "selected");
        BindClass(AssignedProperty, "assigned");
    }

    private static void BindClass(AttachedProperty<bool> property, string name) =>
        property.Changed.AddClassHandler<Control>((control, _) => control.Classes.Set(name, control.GetValue(property)));
}
