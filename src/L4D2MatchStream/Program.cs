using L4D2MatchStream;
using L4D2MatchStream.Addons;
using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Game;
using L4D2MatchStream.Hub;
using L4D2MatchStream.Hud;
using L4D2MatchStream.Matches;
using L4D2MatchStream.Publishing;
using L4D2MatchStream.Sessions;
using L4D2MatchStream.Settings;

var builder = Host.CreateApplicationBuilder(args);

var settingsFile = builder.Configuration[AppConsts.SettingsFileKey];

if (settingsFile is not null)
{
    builder.Configuration.AddJsonFile(settingsFile, false);
    builder.Configuration.AddEnvironmentVariables();
}

var settings = new StreamSettings();
var section = builder.Configuration.GetSection(AppConsts.SettingsSection);

section.Bind(settings);

// The broadcast key goes to the site with the requests for the plan, for the access to YouTube and about the video on the air, so the address has to hide it on the way.
if (!settings.Hub.ProtectsTheKey() && !settings.Hub.AllowHttp)
    throw new InvalidOperationException("Stream:Hub:Url must be an https address. Stream:Hub:AllowHttp accepts another one, for tests.");

builder.Services.AddSingleton(settings.Hub);
builder.Services.AddSingleton(settings.Game);
builder.Services.AddSingleton(settings.Capture);
builder.Services.AddSingleton(settings.Broadcast);
builder.Services.AddSingleton(settings.Addons);
builder.Services.AddSingleton(settings.Hud);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpClient<IHubClient, HubClient>(client =>
{
    client.BaseAddress = new Uri(settings.Hub.Site + AppConsts.UrlSeparator);
    client.Timeout = settings.Hub.Timeout;
    client.MaxResponseContentBufferSize = AppConsts.HubResponseMaxBytes;
});

if (settings.Broadcast.Kind == BroadcastKind.YouTube)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>(client =>
    {
        client.Timeout = AppConsts.YouTubeTimeout;
        client.MaxResponseContentBufferSize = AppConsts.YouTubeResponseMaxBytes;
    });
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();

builder.Services.AddSingleton<MatchDetector>();
builder.Services.AddSingleton<SegmentDirectory>();
builder.Services.AddSingleton<IGameClient, GameClient>();
builder.Services.AddSingleton<HudPainter>();
builder.Services.AddSingleton<IBroadcastHud, BroadcastHud>();
builder.Services.AddSingleton<ICaptureEncoder, CaptureEncoder>();
builder.Services.AddSingleton<IStreamPublisher, DelayedPublisher>();
builder.Services.AddSingleton<BroadcastWriter>();
builder.Services.AddSingleton<BroadcastJournal>();
builder.Services.AddSingleton<BroadcastAnnouncer>();
builder.Services.AddSingleton<StreamDirector>();
builder.Services.AddHostedService<StreamWorker>();
builder.Services.AddHostedService<HudWorker>();

// The limit holds the answer of Steam about the items. The download of an addon is not kept in memory: its limit is the size Steam gave for it.
builder.Services.AddHttpClient<WorkshopInstaller>(client =>
{
    client.Timeout = AppConsts.AddonRequestTimeout;
    client.MaxResponseContentBufferSize = AppConsts.WorkshopResponseMaxBytes;
});
builder.Services.AddHttpClient<FontInstaller>(client =>
{
    client.Timeout = AppConsts.AddonRequestTimeout;
    client.MaxResponseContentBufferSize = AppConsts.FontResponseMaxBytes;
});
builder.Services.AddSingleton<ChatFontInstaller>();
builder.Services.AddHostedService<AddonWorker>();

var host = builder.Build();

host.Run();
