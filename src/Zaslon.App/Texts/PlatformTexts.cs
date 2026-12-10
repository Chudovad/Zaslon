namespace Zaslon.App.Texts;

/// <summary>
/// Texts that depend on the system. On macOS there is no network filter: programs are only frozen,
/// so the texts do not promise rules.
/// </summary>
internal static class PlatformTexts
{
    private static readonly bool IsMac = OperatingSystem.IsMacOS();

    public static string Autostart { get; } = IsMac
        ? "Запускать Zaslon в строке меню при входе в систему"
        : "Запускать окно Zaslon в трее при входе в Windows";

    public static string VpnExit { get; } = IsMac
        ? "При обрыве VPN macOS сама отправит трафик через обычную сеть. Фильтра сети на macOS нет: Zaslon замораживает программы, как только заметит обрыв, и доли секунды трафик может идти мимо VPN."
        : "При обрыве VPN Windows сама отправит трафик через обычную сеть. Фаервол этого не даст: он выпускает программы только так, как выбрано здесь.";

    public static string ProxyWarning { get; } = IsMac
        ? "Только если VPN работает как прокси и не создаёт адаптер. Проверка идёт через этот прокси: без него программы будут заморожены."
        : "Только если VPN работает как прокси и не создаёт адаптер. Программам доступны лишь этот компьютер и локальная сеть: без включённого прокси интернета у них не будет.";

    public static string ServiceSilent { get; } = IsMac
        ? "Замороженные программы остаются, пока служба Zaslon не запустится."
        : "Замороженные программы и правила фаервола остаются, пока служба Zaslon не запустится.";

    public static string ExitFailure { get; } = IsMac
        ? "Программы могут остаться замороженными, пока служба не запустится или пока не выполнена команда снятия блокировок."
        : "Программы могут остаться замороженными, а правила фаервола — действовать, пока служба не запустится или пока не выполнена команда снятия блокировок.";

    public static string ExecutableExample { get; } = IsMac ? "app" : "app.exe";

    public static string PathExample { get; } = IsMac ? "/App.app/" : @"\Programs\App\";

    public static string CommandLineHint { get; } = IsMac
        ? "Программа узнаётся по аргументам запуска"
        : "Только заморозка: фаервол такие программы не ограничивает";
}
