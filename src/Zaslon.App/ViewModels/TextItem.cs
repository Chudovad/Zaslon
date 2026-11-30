using System.Windows.Input;

namespace Zaslon.App.ViewModels;

internal sealed record TextItem(string Value, string Title, ICommand RemoveCommand);
