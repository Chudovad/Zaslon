namespace Zaslon.Domain.Programs;

public enum InstallRoot
{
    ProgramFiles,

    /// <summary>Local application data of the protected user, not of the service account.</summary>
    LocalAppData,
}
