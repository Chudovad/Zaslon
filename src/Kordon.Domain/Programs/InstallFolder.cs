namespace Kordon.Domain.Programs;

/// <summary>
/// Where versions of a program appear. Lets the firewall restrict a new version before its first start.
/// </summary>
public sealed record InstallFolder(InstallRoot Root, string Parent, string NamePattern);
