using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Zaslon.App.ClaudeData;

/// <summary>Writes Claude's MCP servers in the config formats of other agents.</summary>
internal static class McpConfigs
{
    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>The common "mcpServers" format that most agents read.</summary>
    public static string ToCommon(JsonObject servers) =>
        new JsonObject { ["mcpServers"] = servers.DeepClone() }.ToJsonString(Indented);

    /// <summary>Tables for ~/.codex/config.toml.</summary>
    public static string ToCodex(JsonObject servers)
    {
        var toml = new StringBuilder("# Вставить в ~/.codex/config.toml\n");
        foreach (var (name, server) in servers)
        {
            toml.Append($"\n[mcp_servers.{TomlString(name)}]\n");
            if (server?["url"] is { } url)
            {
                toml.Append($"url = {TomlString(Text(url))}\n");
                AppendTable(toml, "http_headers", server["headers"]);
            }
            else
            {
                toml.Append($"command = {TomlString(Text(server?["command"]))}\n");
                toml.Append($"args = [{string.Join(", ", Strings(server?["args"]).Select(TomlString))}]\n");
                AppendTable(toml, "env", server?["env"]);
            }
        }

        return toml.ToString();
    }

    /// <summary>The "mcp" section of opencode.json.</summary>
    public static string ToOpenCode(JsonObject servers)
    {
        var mcp = new JsonObject();
        foreach (var (name, server) in servers)
        {
            mcp[name] = server?["url"] is { } url
                ? new JsonObject
                {
                    ["type"] = "remote",
                    ["url"] = Text(url),
                    ["headers"] = server["headers"]?.DeepClone() ?? new JsonObject(),
                    ["enabled"] = true,
                }
                : new JsonObject
                {
                    ["type"] = "local",
                    ["command"] = new JsonArray([.. Strings(server?["args"]).Prepend(Text(server?["command"])).Select(arg => JsonValue.Create(arg))]),
                    ["environment"] = server?["env"]?.DeepClone() ?? new JsonObject(),
                    ["enabled"] = true,
                };
        }

        return new JsonObject { ["$schema"] = "https://opencode.ai/config.json", ["mcp"] = mcp }.ToJsonString(Indented);
    }

    private static void AppendTable(StringBuilder toml, string key, JsonNode? values)
    {
        if (values is JsonObject { Count: > 0 } table)
        {
            toml.Append($"{key} = {{ {string.Join(", ", table.Select(pair => $"{TomlString(pair.Key)} = {TomlString(Text(pair.Value))}"))} }}\n");
        }
    }

    /// <summary>A JSON string is also a valid TOML basic string.</summary>
    private static string TomlString(string value) => JsonValue.Create(value).ToJsonString(Indented);

    private static string Text(JsonNode? node) => node?.ToString() ?? string.Empty;

    private static IEnumerable<string> Strings(JsonNode? array) => array is JsonArray items ? items.Select(Text) : [];
}
