using Kordon.Domain.Network;
using Kordon.Domain.Settings;

namespace Kordon.App.ViewModels;

internal static class AdapterOptions
{
    /// <summary>Present adapters, and selected ones even if they are absent now.</summary>
    public static IEnumerable<SelectableViewModel<SelectedAdapter>> Create(
        IReadOnlyList<NetworkAdapter> present, IReadOnlyList<SelectedAdapter> selected)
    {
        var chosen = selected.ToLookup(choice => AdapterSelection.FindPresent([choice], present).FirstOrDefault());
        var known = present.OrderByDescending(adapter => adapter.LeadsToInternet).ThenByDescending(adapter => adapter.IsUp).ThenBy(adapter => adapter.Name)
            .Select(adapter => Create(adapter, chosen[adapter].FirstOrDefault()));
        var absent = chosen[null].Select(choice => Create(choice, "не найден", isSelected: true));
        return known.Concat(absent);
    }

    private static SelectableViewModel<SelectedAdapter> Create(NetworkAdapter adapter, SelectedAdapter? choice) =>
        Create(
            choice ?? new SelectedAdapter(adapter.Id, adapter.Name, adapter.Description),
            DescribeState(adapter),
            choice is not null);

    private static string DescribeState(NetworkAdapter adapter) => adapter switch
    {
        { LeadsToInternet: true } => "сейчас интернет идёт через него",
        { IsUp: true } => "подключён",
        _ => "отключён",
    };

    private static SelectableViewModel<SelectedAdapter> Create(SelectedAdapter value, string state, bool isSelected) =>
        new(value, value.Name, $"{value.Description}, {state}") { IsSelected = isSelected };
}
