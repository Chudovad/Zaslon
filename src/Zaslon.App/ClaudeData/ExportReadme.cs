using System.Text;

namespace Zaslon.App.ClaudeData;

/// <summary>Explains inside the archive how to restore Claude or move to another agent.</summary>
internal static class ExportReadme
{
    public static string Build(ExportSummary summary, IReadOnlyDictionary<string, string> renamed)
    {
        var text = new StringBuilder($"""
            # Данные Claude от {DateTime.Now:dd.MM.yyyy HH:mm}

            **В архиве пароли и токены MCP-серверов и скиллов. Храните его как секрет.**
            Токены входа в Claude не сохраняются.

            ## raw/ — восстановление в Claude
            - `raw/home/.claude` → `~/.claude`, `raw/home/.claude.json` → `~/.claude.json`.
            - `raw/home/.claude/projects` — все сессии (jsonl) и память по проектам.
            - `raw/desktop` — настройки и сессии Claude Desktop.
            - `raw/projects/<путь>` — CLAUDE.md, .mcp.json и папки .claude проектов, разделитель пути `__`.
            - Плагины лежат в `raw/home/.claude/plugins/cache`. Локальным MCP-серверам без node_modules нужен `npm install`.

            ## portable/ — перенос в другого агента
            | Что | Codex | OpenCode | Другие |
            |---|---|---|---|
            | `AGENTS.md`, глобальные инструкции | `~/.codex/AGENTS.md` | `~/.config/opencode/AGENTS.md` | файл правил агента |
            | `skills/`, {summary.Skills} шт. | `~/.agents/skills/` | `~/.config/opencode/skills/` | любой, кто понимает SKILL.md |
            | `mcp/`, {summary.McpServers} шт. | `codex-config.toml` → `~/.codex/config.toml` | `opencode.json` → `~/.config/opencode/opencode.json` | `mcp.json`, формат mcpServers |
            | `commands/`, `agents/` | промпты из плагинов | `~/.config/opencode/command/`, `agent/` | вручную |
            | `memory/` | память Claude по проектам: нужное перенести в AGENTS.md проекта | | |

            CLAUDE.md проектов можно переименовать в AGENTS.md: многие агенты читают оба.

            """);

        if (renamed.Count > 0)
        {
            text.Append("\n## Сокращённые имена папок\nПроводник не открывает архив с путями длиннее 260 символов. При восстановлении вернуть имена:\n");
            foreach (var (original, shortName) in renamed)
            {
                text.Append($"- `{shortName}` → `{original}`\n");
            }
        }

        text.Append("\n## Не попало в архив\n");
        text.Append(summary.Errors.Count == 0 ? "- Всё сохранено.\n" : string.Concat(summary.Errors.Select(error => $"- {error}\n")));
        return text.ToString();
    }
}
