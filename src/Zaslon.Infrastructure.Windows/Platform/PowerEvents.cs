using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Power;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Zaslon.Infrastructure.Windows.Platform;

/// <summary>Sleep notifications. Windows waits for the handlers, so they must be quick.</summary>
internal sealed unsafe class PowerEvents : IDisposable
{
    private readonly PDEVICE_NOTIFY_CALLBACK_ROUTINE _callback;
    private readonly SubscribeParameters* _parameters;
    private readonly void* _registration;

    public PowerEvents()
    {
        _callback = OnNotification;
        _parameters = (SubscribeParameters*)NativeMemory.AllocZeroed((nuint)sizeof(SubscribeParameters));
        *_parameters = new SubscribeParameters(Marshal.GetFunctionPointerForDelegate(_callback), 0);

        void* registration;
        var result = PInvoke.PowerRegisterSuspendResumeNotification(
            REGISTER_NOTIFICATION_FLAGS.DEVICE_NOTIFY_CALLBACK, new HANDLE(_parameters), &registration);
        if (result != WIN32_ERROR.NO_ERROR)
        {
            NativeMemory.Free(_parameters);
            throw new Win32Exception((int)result);
        }

        _registration = registration;
    }

    public event Action? Suspending;

    public event Action? Resumed;

    public void Dispose()
    {
        PInvoke.PowerUnregisterSuspendResumeNotification(new HPOWERNOTIFY((nint)_registration));
        NativeMemory.Free(_parameters);
        GC.KeepAlive(_callback);
    }

    private uint OnNotification(void* context, uint type, void* setting)
    {
        switch (type)
        {
            case PInvoke.PBT_APMSUSPEND:
                Suspending?.Invoke();
                break;
            case PInvoke.PBT_APMRESUMEAUTOMATIC:
                Resumed?.Invoke();
                break;
        }

        return 0;
    }

    /// <summary>DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS with a blittable callback.</summary>
    private readonly record struct SubscribeParameters(nint Callback, nint Context);
}
