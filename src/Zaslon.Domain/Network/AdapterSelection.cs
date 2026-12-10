using Zaslon.Domain.Settings;

namespace Zaslon.Domain.Network;

/// <summary>Finds the adapters chosen by the user among the present ones.</summary>
public static class AdapterSelection
{
    public static IReadOnlyList<NetworkAdapter> FindPresent(
        IReadOnlyList<SelectedAdapter> selected, IReadOnlyList<NetworkAdapter> present) =>
        [.. selected.Select(choice => Find(choice, present)).OfType<NetworkAdapter>().Distinct()];

    private static NetworkAdapter? Find(SelectedAdapter choice, IReadOnlyList<NetworkAdapter> present) =>
        present.FirstOrDefault(adapter => string.Equals(adapter.Id, choice.Id, StringComparison.OrdinalIgnoreCase))
        ?? present.FirstOrDefault(adapter => adapter.Name == choice.Name && adapter.Description == choice.Description);
}
