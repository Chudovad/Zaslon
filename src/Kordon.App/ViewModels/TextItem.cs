using System.Windows.Input;

namespace Kordon.App.ViewModels;

internal sealed record TextItem(string Value, string Title, ICommand RemoveCommand);
