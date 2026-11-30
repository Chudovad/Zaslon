using System.Net;

namespace Kordon.TestApp;

internal sealed record TestAppOptions
{
    /// <summary>How many generations of child processes to start.</summary>
    public int Depth { get; init; }

    /// <summary>Start children from a copy with another name, so that they differ from the parent.</summary>
    public bool RenameChildren { get; init; }

    /// <summary>Skip network requests and only report being alive.</summary>
    public bool Offline { get; init; }

    public int? Seconds { get; init; }

    public string? LogPath { get; init; }

    /// <summary>Local address to bind sockets to, as a program bypassing the VPN would.</summary>
    public IPAddress? BindTo { get; init; }

    /// <summary>Local network endpoint to connect to.</summary>
    public IPEndPoint? Lan { get; init; }

    public static TestAppOptions Parse(string[] args)
    {
        var options = new TestAppOptions();
        for (var index = 0; index < args.Length; index++)
        {
            options = args[index] switch
            {
                "--depth" => options with { Depth = int.Parse(args[++index]) },
                "--rename-children" => options with { RenameChildren = true },
                "--offline" => options with { Offline = true },
                "--seconds" => options with { Seconds = int.Parse(args[++index]) },
                "--log" => options with { LogPath = args[++index] },
                "--bind" => options with { BindTo = IPAddress.Parse(args[++index]) },
                "--lan" => options with { Lan = IPEndPoint.Parse(args[++index]) },
                var unknown => throw new ArgumentException($"Unknown option: {unknown}"),
            };
        }

        return options;
    }
}
