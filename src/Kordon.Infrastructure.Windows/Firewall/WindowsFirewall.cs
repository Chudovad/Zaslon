using System.Net;
using Kordon.Application.Abstractions;
using Kordon.Domain.Firewall;
using Windows.Win32;
using Windows.Win32.NetworkManagement.WindowsFilteringPlatform;

namespace Kordon.Infrastructure.Windows.Firewall;

/// <summary>Restricts programs with persistent WFP filters.</summary>
public sealed unsafe class WindowsFirewall : IFirewall
{
    private const uint PersistentObject = 1;
    private const byte BlockWeight = 0;
    private const byte PermitWeight = 15;

    private static readonly (Guid Key, IReadOnlyList<IPNetwork> LocalNetworks)[] Layers =
    [
        (PInvoke.FWPM_LAYER_ALE_AUTH_CONNECT_V4, LocalNetworks.V4),
        (PInvoke.FWPM_LAYER_ALE_AUTH_CONNECT_V6, LocalNetworks.V6),
        (PInvoke.FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V4, LocalNetworks.V4),
        (PInvoke.FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V6, LocalNetworks.V6),
    ];

    public void Apply(FirewallPolicy policy)
    {
        var adapters = AdapterLuids.Resolve(policy.AdapterIds);
        using var engine = new WfpEngine();
        using var arena = new NativeArena();
        engine.InTransaction(() =>
        {
            Remove(engine);
            AddContainers(engine, arena);
            foreach (var path in policy.ExecutablePaths.Where(File.Exists))
            {
                AddFilters(engine, arena, path, adapters);
            }
        });
    }

    public void RemoveAll()
    {
        using var engine = new WfpEngine();
        engine.InTransaction(() => Remove(engine));
    }

    public int CountRules()
    {
        using var engine = new WfpEngine();
        return engine.FindFilters(WfpKeys.Provider).Count;
    }

    private static void Remove(WfpEngine engine)
    {
        foreach (var filter in engine.FindFilters(WfpKeys.Provider))
        {
            engine.DeleteFilter(filter);
        }

        engine.DeleteSubLayer(WfpKeys.SubLayer);
        engine.DeleteProvider(WfpKeys.Provider);
    }

    private static void AddContainers(WfpEngine engine, NativeArena arena)
    {
        engine.AddProvider(new FWPM_PROVIDER0
        {
            providerKey = WfpKeys.Provider,
            displayData = { name = arena.StoreText("Kordon") },
            flags = PersistentObject,
        });
        engine.AddSubLayer(new FWPM_SUBLAYER0
        {
            subLayerKey = WfpKeys.SubLayer,
            displayData = { name = arena.StoreText("Kordon") },
            flags = PersistentObject,
            providerKey = arena.Store(WfpKeys.Provider),
            weight = ushort.MaxValue,
        });
    }

    private static void AddFilters(WfpEngine engine, NativeArena arena, string path, IReadOnlyList<ulong> adapters)
    {
        var conditions = new WfpConditions(arena);
        var executable = conditions.Executable(path);
        FWPM_FILTER_CONDITION0[] adapterConditions = [.. adapters.Select(conditions.Adapter)];

        foreach (var (layer, localNetworks) in Layers)
        {
            void Add(FWP_ACTION_TYPE action, params FWPM_FILTER_CONDITION0[] extra) =>
                engine.AddFilter(CreateFilter(arena, layer, action, [executable, .. extra]));

            Add(FWP_ACTION_TYPE.FWP_ACTION_BLOCK);
            Add(FWP_ACTION_TYPE.FWP_ACTION_PERMIT, WfpConditions.Loopback());
            Add(FWP_ACTION_TYPE.FWP_ACTION_PERMIT, [.. localNetworks.Select(conditions.RemoteNetwork)]);
            if (adapterConditions.Length > 0)
            {
                Add(FWP_ACTION_TYPE.FWP_ACTION_PERMIT, adapterConditions);
            }
        }
    }

    /// <summary>WFP joins conditions on the same field with OR and on different fields with AND.</summary>
    private static FWPM_FILTER0 CreateFilter(
        NativeArena arena, Guid layer, FWP_ACTION_TYPE action, ReadOnlySpan<FWPM_FILTER_CONDITION0> conditions)
    {
        var isBlock = action == FWP_ACTION_TYPE.FWP_ACTION_BLOCK;
        var weight = new FWP_VALUE0 { type = FWP_DATA_TYPE.FWP_UINT8 };
        weight.Anonymous.uint8 = isBlock ? BlockWeight : PermitWeight;

        return new FWPM_FILTER0
        {
            displayData = { name = arena.StoreText(isBlock ? "Kordon: block" : "Kordon: permit") },
            flags = FWPM_FILTER_FLAGS.FWPM_FILTER_FLAG_PERSISTENT,
            providerKey = arena.Store(WfpKeys.Provider),
            layerKey = layer,
            subLayerKey = WfpKeys.SubLayer,
            weight = weight,
            numFilterConditions = (uint)conditions.Length,
            filterCondition = arena.Store(conditions),
            action = { type = action },
        };
    }
}
