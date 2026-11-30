using Windows.Win32;
using Windows.Win32.NetworkManagement.WindowsFilteringPlatform;

namespace Zaslon.Infrastructure.Windows.Firewall;

/// <summary>A session with the Windows Filtering Platform.</summary>
internal sealed unsafe class WfpEngine : IDisposable
{
    private const uint DefaultAuthentication = 0xFFFFFFFF;
    private const uint PageSize = 256;

    private readonly FwpmEngineClose0SafeHandle _handle;

    public WfpEngine()
    {
        WfpError.ThrowIfFailed(
            PInvoke.FwpmEngineOpen0(DefaultAuthentication, null, null, out _handle),
            nameof(PInvoke.FwpmEngineOpen0));
    }

    private FWPM_ENGINE_HANDLE RawHandle => new(_handle.DangerousGetHandle());

    /// <summary>Applies all changes or none of them.</summary>
    public void InTransaction(Action change)
    {
        WfpError.ThrowIfFailed(PInvoke.FwpmTransactionBegin0(_handle, 0), nameof(PInvoke.FwpmTransactionBegin0));
        try
        {
            change();
            WfpError.ThrowIfFailed(PInvoke.FwpmTransactionCommit0(_handle), nameof(PInvoke.FwpmTransactionCommit0));
        }
        catch
        {
            _ = PInvoke.FwpmTransactionAbort0(_handle);
            throw;
        }
    }

    public void AddProvider(in FWPM_PROVIDER0 provider) =>
        WfpError.ThrowIfFailed(PInvoke.FwpmProviderAdd0(_handle, provider), nameof(PInvoke.FwpmProviderAdd0));

    public void AddSubLayer(in FWPM_SUBLAYER0 subLayer) =>
        WfpError.ThrowIfFailed(PInvoke.FwpmSubLayerAdd0(_handle, subLayer), nameof(PInvoke.FwpmSubLayerAdd0));

    public void AddFilter(in FWPM_FILTER0 filter) =>
        WfpError.ThrowIfFailed(PInvoke.FwpmFilterAdd0(_handle, filter), nameof(PInvoke.FwpmFilterAdd0));

    public void DeleteFilter(ulong id) => WfpError.ThrowIfFailed(
        PInvoke.FwpmFilterDeleteById0(_handle, id),
        nameof(PInvoke.FwpmFilterDeleteById0),
        WfpError.FilterNotFound);

    public void DeleteSubLayer(Guid key) => WfpError.ThrowIfFailed(
        PInvoke.FwpmSubLayerDeleteByKey0(_handle, key),
        nameof(PInvoke.FwpmSubLayerDeleteByKey0),
        WfpError.SubLayerNotFound);

    public void DeleteProvider(Guid key) => WfpError.ThrowIfFailed(
        PInvoke.FwpmProviderDeleteByKey0(_handle, key),
        nameof(PInvoke.FwpmProviderDeleteByKey0),
        WfpError.ProviderNotFound);

    public IReadOnlyList<ulong> FindFilters(Guid provider)
    {
        FWPM_FILTER_ENUM_HANDLE enumeration;
        WfpError.ThrowIfFailed(
            PInvoke.FwpmFilterCreateEnumHandle0(RawHandle, null, &enumeration),
            nameof(PInvoke.FwpmFilterCreateEnumHandle0));
        try
        {
            var filters = new List<ulong>();
            while (ReadPage(enumeration, provider, filters) == PageSize)
            {
            }

            return filters;
        }
        finally
        {
            _ = PInvoke.FwpmFilterDestroyEnumHandle0(RawHandle, enumeration);
        }
    }

    public void Dispose() => _handle.Dispose();

    private uint ReadPage(FWPM_FILTER_ENUM_HANDLE enumeration, Guid provider, List<ulong> filters)
    {
        FWPM_FILTER0** entries;
        uint count;
        WfpError.ThrowIfFailed(
            PInvoke.FwpmFilterEnum0(RawHandle, enumeration, PageSize, &entries, &count),
            nameof(PInvoke.FwpmFilterEnum0));
        try
        {
            for (var index = 0; index < count; index++)
            {
                var filter = entries[index];
                if (filter->providerKey != null && *filter->providerKey == provider)
                {
                    filters.Add(filter->filterId);
                }
            }

            return count;
        }
        finally
        {
            PInvoke.FwpmFreeMemory0((void**)&entries);
        }
    }
}
