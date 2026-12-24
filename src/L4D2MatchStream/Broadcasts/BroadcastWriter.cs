using System.Globalization;
using L4D2MatchStream.Broadcasts.Models;
using L4D2MatchStream.Hub.Models;
using L4D2MatchStream.Settings;

namespace L4D2MatchStream.Broadcasts;

public class BroadcastWriter(HubSettings hubSettings)
{
    public BroadcastDescription Write(BroadcastPlan plan, ServerSummary server, DateTimeOffset startedAt, IReadOnlyList<MatchDetails> matches)
    {
        return new BroadcastDescription
        {
            Title = Title(plan, server, startedAt, matches),
            Text = Text(plan, server, matches)
        };
    }

    private static string Title(BroadcastPlan plan, ServerSummary server, DateTimeOffset startedAt, IReadOnlyList<MatchDetails> matches)
    {
        var newest = matches.FirstOrDefault();
        var isOnAir = newest is not null && string.Equals(newest.Campaign, server.Campaign, StringComparison.OrdinalIgnoreCase);
        var score = newest is not null && isOnAir ? newest.Score() : string.Empty;
        var date = startedAt.ToString(AppConsts.TitleDateFormat, CultureInfo.InvariantCulture);

        var withServer = plan.Title.Replace(AppConsts.ServerPlaceholder, server.Name);
        var withCampaign = withServer.Replace(AppConsts.CampaignPlaceholder, server.Campaign);
        var withScore = withCampaign.Replace(AppConsts.ScorePlaceholder, score);
        var withDate = withScore.Replace(AppConsts.DatePlaceholder, date);

        var clean = WithoutBrackets(withDate);
        var words = clean.Split(AppConsts.WordSeparator, StringSplitOptions.RemoveEmptyEntries);
        var spaced = string.Join(AppConsts.WordSeparator, words);
        var title = spaced.Trim(AppConsts.TitleEdges);

        return title.Length > AppConsts.TitleMaxLength ? title[..AppConsts.TitleMaxLength] : title;
    }

    private string Text(BroadcastPlan plan, ServerSummary server, IReadOnlyList<MatchDetails> matches)
    {
        var site = hubSettings.Url.TrimEnd(AppConsts.UrlSeparator);
        var header = server.Name + AppConsts.LineBreak + site + AppConsts.ServerPagePath + plan.Server;
        var blocks = matches.Select(match => Block(match, site)).ToList();
        var lines = matches.Select(match => Line(match, site)).ToList();

        for (var detailed = matches.Count; detailed > 0; detailed--)
        {
            var text = Text(header, blocks.Take(detailed), lines.Skip(detailed));

            if (text.Length <= AppConsts.DescriptionMaxLength)
                return text;
        }

        var summary = Text(header, [], lines);

        return summary.Length > AppConsts.DescriptionMaxLength ? summary[..AppConsts.DescriptionMaxLength] : summary;
    }

    private static string Text(string header, IEnumerable<string> blocks, IEnumerable<string> lines)
    {
        var summary = string.Join(AppConsts.LineBreak, lines);

        var parts = blocks
            .Prepend(header)
            .Append(summary)
            .Where(part => part.Length > 0);

        var text = string.Join(AppConsts.BlockBreak, parts);

        return WithoutBrackets(text);
    }

    private static string Block(MatchDetails match, string site)
    {
        var mvp = match.Mvp();

        var lines = match.Teams
            .Select(team => AppConsts.TeamLabel + team.Code + AppConsts.LabelSeparator + team.Names())
            .Prepend(match.Headline())
            .ToList();

        if (mvp is not null)
            lines.Add(AppConsts.MvpLabel + AppConsts.LabelSeparator + mvp.Player.Name);

        lines.Add(site + match.Url);

        return string.Join(AppConsts.LineBreak, lines);
    }

    private static string Line(MatchDetails match, string site)
    {
        return match.Headline() + AppConsts.PartSeparator + site + match.Url;
    }

    private static string WithoutBrackets(string text)
    {
        var withoutOpening = text.Replace(AppConsts.OpeningBracket, string.Empty);

        return withoutOpening.Replace(AppConsts.ClosingBracket, string.Empty);
    }
}
