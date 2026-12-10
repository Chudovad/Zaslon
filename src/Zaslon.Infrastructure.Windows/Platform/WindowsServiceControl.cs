using System.ServiceProcess;
using Zaslon.Application.Abstractions;

namespace Zaslon.Infrastructure.Windows.Platform;

internal sealed class WindowsServiceControl(string serviceName) : IServiceControl
{
    public void Stop(TimeSpan timeout)
    {
        using var service = new ServiceController(serviceName);
        if (service.Status != ServiceControllerStatus.Stopped)
        {
            service.Stop();
            service.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
        }
    }
}
