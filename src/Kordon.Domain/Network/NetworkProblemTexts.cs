namespace Kordon.Domain.Network;

/// <summary>Descriptions shown both in the journal and in the window.</summary>
public static class NetworkProblemTexts
{
    public static string Describe(this NetworkProblem problem) => problem switch
    {
        NetworkProblem.None => "Сеть разрешена.",
        NetworkProblem.AdapterMissing => "VPN-адаптер недоступен: программы заблокированы.",
        NetworkProblem.ProxyUnsupported => "Прокси через сценарий или автоопределение не поддерживается.",
        NetworkProblem.Offline => "Нет интернета.",
        NetworkProblem.AddressUnconfirmed => "Адрес не подтверждён: сервисы расходятся или ответил только один.",
        NetworkProblem.AddressNotAllowed => "Адрес не разрешён.",
        NetworkProblem.Ipv6NotAllowed => "Адрес IPv6 не разрешён.",
        NetworkProblem.ServiceAddressNotAllowed => "Защищаемый сервис видит неразрешённый адрес.",
        NetworkProblem.ServicesSilent => "Защищаемые сервисы не отвечают.",
        _ => problem.ToString(),
    };
}
