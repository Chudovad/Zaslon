using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Infrastructure.Windows.Ipc;

/// <summary>Creates pipes open only to the protected user, administrators and the system.</summary>
internal sealed class SecurePipeFactory(string name, ProtectedUser user)
{
    private bool _isFirst = true;

    public NamedPipeServerStream Create()
    {
        var options = PipeOptions.Asynchronous;
        if (_isFirst)
        {
            // Fails if somebody has already created a pipe with this name to impersonate the service.
            options |= PipeOptions.FirstPipeInstance;
        }

        var pipe = NamedPipeServerStreamAcl.Create(
            name,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            options,
            inBufferSize: 0,
            outBufferSize: 0,
            CreateSecurity());
        _isFirst = false;
        return pipe;
    }

    private PipeSecurity CreateSecurity()
    {
        var security = new PipeSecurity();
        Deny(security, WellKnownSidType.NetworkSid);
        Allow(security, user.Sid, PipeAccessRights.ReadWrite);
        Allow(security, new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.FullControl);
        Allow(security, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl);

        using var current = WindowsIdentity.GetCurrent();
        Allow(security, current.User!, PipeAccessRights.FullControl);
        return security;
    }

    private static void Allow(PipeSecurity security, SecurityIdentifier sid, PipeAccessRights rights) =>
        security.AddAccessRule(new PipeAccessRule(sid, rights, AccessControlType.Allow));

    private static void Deny(PipeSecurity security, WellKnownSidType sid) =>
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(sid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
}
