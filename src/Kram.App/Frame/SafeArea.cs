using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;

namespace Kram.App.Frame;

// Keeps its content clear of the status bar, the navigation bar and the keyboard of a phone.
// It has the class "typing" while the keyboard is open.
public sealed class SafeArea : Decorator
{
    private TopLevel? window;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        this.window = TopLevel.GetTopLevel(this);
        if (this.window?.InsetsManager is { } bars)
        {
            bars.SafeAreaChanged += this.OnBarsChanged;
        }

        if (this.window?.InputPane is { } keyboard)
        {
            keyboard.StateChanged += this.OnKeyboardChanged;
        }

        // The sizes of the bars are wrong until the phone has told how dense its screen is.
        this.window?.ScalingChanged += this.OnScalingChanged;

        this.Update();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (this.window?.InsetsManager is { } bars)
        {
            bars.SafeAreaChanged -= this.OnBarsChanged;
        }

        if (this.window?.InputPane is { } keyboard)
        {
            keyboard.StateChanged -= this.OnKeyboardChanged;
        }

        this.window?.ScalingChanged -= this.OnScalingChanged;
        this.window = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnBarsChanged(object? sender, SafeAreaChangedArgs e) => this.Update();

    private void OnKeyboardChanged(object? sender, InputPaneStateEventArgs e) => this.Update();

    private void OnScalingChanged(object? sender, EventArgs e) => this.Update();

    private void Update()
    {
        var bars = this.window?.InsetsManager?.SafeAreaPadding ?? default;
        var keyboard = this.window is { InputPane: { State: InputPaneState.Open } open } ? this.window.ClientSize.Height - open.OccludedRect.Top : 0;
        this.Classes.Set("typing", keyboard > 0);
        this.Padding = new Thickness(bars.Left, bars.Top, bars.Right, Math.Max(bars.Bottom, keyboard));
    }
}
