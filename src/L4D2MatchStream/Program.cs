using L4D2MatchStream;
using L4D2MatchStream.Broadcasts;
using L4D2MatchStream.Broadcasts.Enums;
using L4D2MatchStream.Capture;
using L4D2MatchStream.Game;
using L4D2MatchStream.Hub;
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

builder.Services.AddSingleton(settings.Hub);
builder.Services.AddSingleton(settings.Match);
builder.Services.AddSingleton(settings.Game);
builder.Services.AddSingleton(settings.Capture);
builder.Services.AddSingleton(settings.Broadcast);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpClient<IHubClient, HubClient>(client =>
{
    client.BaseAddress = new Uri(settings.Hub.Url.TrimEnd('/') + '/');
    client.Timeout = settings.Hub.Timeout;
    client.MaxResponseContentBufferSize = AppConsts.HubResponseMaxBytes;
});

if (settings.Broadcast.Kind == BroadcastKind.YouTube)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>();
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();

builder.Services.AddSingleton<MatchDetector>();
builder.Services.AddSingleton<SegmentDirectory>();
builder.Services.AddSingleton<IGameClient, GameClient>();
builder.Services.AddSingleton<ICaptureEncoder, CaptureEncoder>();
builder.Services.AddSingleton<IStreamPublisher, DelayedPublisher>();
builder.Services.AddSingleton<BroadcastWriter>();
builder.Services.AddSingleton<BroadcastJournal>();
builder.Services.AddSingleton<StreamDirector>();
builder.Services.AddHostedService<StreamWorker>();

var host = builder.Build();

host.Run();
