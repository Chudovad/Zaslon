using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Windows.Win32;
using Windows.Win32.NetworkManagement.WindowsFilteringPlatform;

namespace Kordon.Infrastructure.Windows.Firewall;

/// <summary>Creates filter conditions whose data lives in the arena.</summary>
internal sealed unsafe class WfpConditions(NativeArena arena)
{
    private const int V6AddressLength = 16;

    public static FWPM_FILTER_CONDITION0 Loopback()
    {
        var value = new FWP_CONDITION_VALUE0 { type = FWP_DATA_TYPE.FWP_UINT32 };
        value.Anonymous.uint32 = PInvoke.FWP_CONDITION_FLAG_IS_LOOPBACK;
        return Create(PInvoke.FWPM_CONDITION_FLAGS, value, FWP_MATCH_TYPE.FWP_MATCH_FLAGS_ALL_SET);
    }

    public FWPM_FILTER_CONDITION0 Executable(string path)
    {
        WfpError.ThrowIfFailed(
            PInvoke.FwpmGetAppIdFromFileName0(path, out var appId),
            nameof(PInvoke.FwpmGetAppIdFromFileName0));
        try
        {
            var data = arena.Store(new ReadOnlySpan<byte>(appId->data, (int)appId->size));
            var value = new FWP_CONDITION_VALUE0 { type = FWP_DATA_TYPE.FWP_BYTE_BLOB_TYPE };
            value.Anonymous.byteBlob = arena.Store(new FWP_BYTE_BLOB { size = appId->size, data = data });
            return Create(PInvoke.FWPM_CONDITION_ALE_APP_ID, value);
        }
        finally
        {
            PInvoke.FwpmFreeMemory0((void**)&appId);
        }
    }

    public FWPM_FILTER_CONDITION0 Adapter(ulong luid)
    {
        var value = new FWP_CONDITION_VALUE0 { type = FWP_DATA_TYPE.FWP_UINT64 };
        value.Anonymous.uint64 = arena.Store(luid);
        return Create(PInvoke.FWPM_CONDITION_IP_LOCAL_INTERFACE, value);
    }

    public FWPM_FILTER_CONDITION0 RemoteNetwork(IPNetwork network)
    {
        var value = network.BaseAddress.AddressFamily == AddressFamily.InterNetwork ? NetworkV4(network) : NetworkV6(network);
        return Create(PInvoke.FWPM_CONDITION_IP_REMOTE_ADDRESS, value);
    }

    private FWP_CONDITION_VALUE0 NetworkV4(IPNetwork network)
    {
        var value = new FWP_CONDITION_VALUE0 { type = FWP_DATA_TYPE.FWP_V4_ADDR_MASK };
        value.Anonymous.v4AddrMask = arena.Store(new FWP_V4_ADDR_AND_MASK
        {
            addr = BinaryPrimitives.ReadUInt32BigEndian(network.BaseAddress.GetAddressBytes()),
            mask = network.PrefixLength == 0 ? 0 : uint.MaxValue << (32 - network.PrefixLength),
        });
        return value;
    }

    private FWP_CONDITION_VALUE0 NetworkV6(IPNetwork network)
    {
        var addressAndMask = arena.Store(new FWP_V6_ADDR_AND_MASK { prefixLength = (byte)network.PrefixLength });
        network.BaseAddress.TryWriteBytes(new Span<byte>(&addressAndMask->addr, V6AddressLength), out _);

        var value = new FWP_CONDITION_VALUE0 { type = FWP_DATA_TYPE.FWP_V6_ADDR_MASK };
        value.Anonymous.v6AddrMask = addressAndMask;
        return value;
    }

    private static FWPM_FILTER_CONDITION0 Create(
        Guid field, FWP_CONDITION_VALUE0 value, FWP_MATCH_TYPE match = FWP_MATCH_TYPE.FWP_MATCH_EQUAL) =>
        new() { fieldKey = field, matchType = match, conditionValue = value };
}
