using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Views;

internal sealed partial class ExitFailureWindow : Window
{
    private bool _mustExit;

    public ExitFailureWindow()
    {
        AvaloniaXamlLoader.Load(this);
        this.GetControl<Button>("ExitButton").Click += (_, _) => Close(mustExit: true);
        this.GetControl<Button>("CancelButton").Click += (_, _) => Close(mustExit: false);
    }

    /// <summary>Returns true when the user wants to leave anyway.</summary>
    public static Task<bool> AskAsync(string error)
    {
        var answer = new TaskCompletionSource<bool>();
        var window = new ExitFailureWindow();
        window.GetControl<TextBlock>("ErrorText").Text = error;
        window.Closed += (_, _) => answer.TrySetResult(window._mustExit);
        window.Show();
        return answer.Task;
    }

    private void Close(bool mustExit)
    {
        _mustExit = mustExit;
        Close();
    }
}
