using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using L4D2MatchStream.Hub.Enums;

namespace L4D2MatchStream.Hub.Models;

public class ServerSummary
{
    public required string Name { get; init; }

    public string? Address { get; init; }

    public required ServerState State { get; init; }

    public string? Campaign { get; init; }

    public string? Configuration { get; init; }

    [MemberNotNullWhen(true, nameof(Address))]
    public bool HasAddress()
    {
        return Address is not null && Regex.IsMatch(Address, AppConsts.AddressPattern);
    }
}
