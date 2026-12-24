namespace L4D2MatchStream.Hub.Models;

public class MatchPlayerStatistics
{
    public int MvpSiDamage { get; init; }

    public int MvpCommon { get; init; }

    public int SiDamage { get; init; }

    public int Awards()
    {
        return MvpSiDamage + MvpCommon;
    }
}
