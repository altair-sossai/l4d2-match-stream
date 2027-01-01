# Um worker em .NET

[← SourceMod e SourcePawn](07-sourcemod-e-sourcepawn.md) · [Início](../README.md) · Próximo: [O código, parte por parte →](../03-codigo/README.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o programa é um **worker**: um processo sem tela e sem porta HTTP, sustentado pelo **host genérico** do .NET, com um `BackgroundService` (desde 2026-12-25, há um segundo, só para instalar os addons do jogo) que a cada segundo pergunta ao diretor "o que fazer agora?"; a configuração vem de JSON e de variáveis `Stream__A__B`, o relógio vem de um `TimeProvider` (para os testes adiantarem o tempo) e o trabalho pesado é de **processos filhos** (o jogo e dois `ffmpeg`), com quem ele fala por argumentos, entrada padrão e um socket TCP.

## O problema que isso resolve

Você já sabe C#. O que esta página mostra é como as peças conhecidas foram combinadas para um programa com quatro exigências incomuns:

| Exigência | Peça do .NET |
|---|---|
| Rodar para sempre, sozinho, e **encerrar direito** quando o contêiner para | Host genérico + `BackgroundService` |
| Ser configurado **por contêiner**, sem recompilar, com segredos fora da imagem | Configuração em camadas: JSON + variáveis de ambiente |
| Ser **testável** apesar de viver de esperas (30 s para começar, 5 min para parar, 1 min de atraso) | `TimeProvider` e interfaces com implementações de mentira |
| **Comandar outros programas** que não são .NET | `Process`, `TcpClient`, `HttpClient` |

O programa em si é pequeno. Ele não captura, não comprime e não envia vídeo: ele **manda** o `ffmpeg` fazer isso. Não desenha nada: abre o jogo. O papel dele é decidir **quando**.

## Analogia

> 💡 **Analogia.** É um ASP.NET Core **sem o Kestrel**. O mesmo `builder`, a mesma injeção de dependência, a mesma configuração, o mesmo log. No lugar de *controllers* atendendo requisições, há um laço que roda de segundo em segundo. Se você já escreveu um `IHostedService` dentro de uma API, já escreveu um worker: aqui ele é o programa inteiro.

Onde a analogia deixa de valer: numa API, cada requisição nasce com o estado zerado (o escopo). Aqui não há requisição nem escopo: todos os serviços são *singletons* e o estado **atravessa** os ciclos, guardado em campos (em que fase a sessão está, quando foi a última conferência). Por isso o coração do programa é uma máquina de estados, e não um conjunto de métodos sem memória.

## Como funciona

### O projeto

O [`L4D2MatchStream.csproj`](../../src/L4D2MatchStream/L4D2MatchStream.csproj) inteiro:

```xml
<Project Sdk="Microsoft.NET.Sdk.Worker">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="11.0.1" />
    <PackageReference Include="Microsoft.Extensions.Http" Version="11.0.1" />
    <PackageReference Include="SkiaSharp" Version="4.159.0" />
    <PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" />
  </ItemGroup>

  <ItemGroup>
    <EmbeddedResource Include="Hud\Assets\**\*.png;Hud\Assets\**\*.jpg;Hud\Assets\**\*.ttf" />
  </ItemGroup>

</Project>
```

| Linha | O que traz |
|---|---|
| `Sdk="Microsoft.NET.Sdk.Worker"` | O SDK de worker: copia o `appsettings.json` para a saída e acrescenta `using` implícitos de hospedagem, configuração, injeção de dependência e log |
| `Microsoft.Extensions.Hosting` | O host genérico |
| `Microsoft.Extensions.Http` | `AddHttpClient` (a fábrica de `HttpClient`) |
| `SkiaSharp` e `SkiaSharp.NativeAssets.Linux` | A biblioteca que desenha a imagem da HUD da transmissão, e os arquivos nativos dela para Linux (desde 2026-12-30) |
| `EmbeddedResource` | As figuras e a fonte da HUD (`Hud/Assets`) vão dentro do próprio programa |

Quatro pacotes. Até 2026-12-30 eram os dois da Microsoft, nenhum de terceiros; a HUD da transmissão trouxe o SkiaSharp ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)). O JSON é o `System.Text.Json`; processos e sockets são da biblioteca base.

### O `Program.cs`, linha a linha

O arquivo [`Program.cs`](../../src/L4D2MatchStream/Program.cs) (sem os `using`):

```csharp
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
```

| Trecho | O que faz |
|---|---|
| `Host.CreateApplicationBuilder(args)` | Cria o host genérico com os padrões: configuração (`appsettings.json`, variáveis de ambiente, linha de comando), log no console e o contêiner de injeção de dependência |
| `builder.Configuration["SettingsFile"]` | Lê a chave `SettingsFile`. No contêiner ela vem da linha de comando: `--SettingsFile=/etc/match-stream/appsettings.json` |
| `AddJsonFile(settingsFile, false)` | Acrescenta esse arquivo como mais uma fonte. O `false` é "não é opcional": se o arquivo não existir, o programa não sobe |
| `AddEnvironmentVariables()` | Acrescenta as variáveis de ambiente **de novo**, por cima do arquivo. É o que faz o `.env` do contêiner vencer o JSON da imagem |
| `new StreamSettings()` + `section.Bind(settings)` | Preenche o objeto de configurações com a seção `Stream`. O que não vier da configuração fica com o valor padrão escrito na classe |
| `if (!settings.Hub.ProtectsTheKey() && !settings.Hub.AllowHttp) throw ...` | A única validação de configuração do programa, de 2026-12-24: com um endereço de site que não é `https` (nem `http` da própria máquina, nem liberado por `Stream:Hub:AllowHttp`), o programa **não sobe**, para a chave de transmissão não viajar em texto claro ([Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)) |
| `AddSingleton(settings.Hub)` ... | Registra **cada grupo** de configurações como um serviço. Uma classe que precisa das configurações do jogo pede `GameSettings` no construtor. São seis grupos: `Hub`, `Game`, `Capture`, `Broadcast`, `Addons` (desde 2026-12-25) e `Hud` (desde 2026-12-30); até 2026-12-24 havia um chamado `Match`, que foi para o site (veja a nota mais abaixo) |
| `AddSingleton(TimeProvider.System)` | Registra o relógio de verdade |
| `AddHttpClient<IHubClient, HubClient>(...)` | Registra o `HubClient` como "cliente tipado": ele recebe um `HttpClient` já com o endereço base, o tempo limite e o tamanho máximo de uma resposta (1 MB; uma resposta maior conta como site fora do ar) |
| `if (settings.Broadcast.Kind == ...)` | Escolhe, **na partida**, qual implementação de `IBroadcastService` existe: a do YouTube ou a de RTMP fixo. O cliente do YouTube sai com tempo limite de 30 s (`YouTubeTimeout`) em vez dos 100 s padrão do `HttpClient`, e com tamanho máximo de resposta de 1 MB (`YouTubeResponseMaxBytes`) |
| `AddSingleton<I..., ...>()` | As demais peças, uma instância de cada. `BroadcastWriter` e `BroadcastJournal` são as que escrevem e acompanham o título e a descrição da transmissão ([Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md)). `BroadcastAnnouncer`, da noite de 2026-12-25, é a que diz ao site qual vídeo está no ar ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)). `HudPainter` e `BroadcastHud`, de 2026-12-30, desenham a HUD da transmissão ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)) |
| `AddHostedService<StreamWorker>()` | Registra o serviço de segundo plano que o host inicia e para. Desde 2026-12-25, o programa registra um segundo, o `AddonWorker`, que instala os addons e as fontes do jogo ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#addonworker-quando-conferir)), e, desde 2026-12-30, um terceiro, o `HudWorker`, que manda redesenhar a HUD; o host inicia e para os três |
| `AddHttpClient<WorkshopInstaller>(...)`, `AddHttpClient<FontInstaller>(...)`, `AddSingleton<ChatFontInstaller>()` | Os instaladores de addons e de fontes. Os dois que baixam têm cada um o seu `HttpClient`, com tempo limite (30 s) e tamanho máximo de resposta (8 MB para o que a Steam responde sobre os itens, 64 MB para um arquivo de fontes) |
| `host.Run()` | Inicia os serviços hospedados e **bloqueia** até o processo receber `SIGTERM` ou Ctrl+C |

### Configuração: as camadas e quem vence

A configuração do .NET é uma **pilha de fontes**. Todas viram um dicionário de chaves com `:` (`Stream:Hub:Url`), e para cada chave vale a fonte adicionada **por último**. Lendo o `Program.cs`, a pilha deste programa é:

| Ordem | Fonte | O que vem dela, na prática |
|---|---|---|
| 1 | `appsettings.json` ao lado do programa ([este](../../src/L4D2MatchStream/appsettings.json)) | Só o formato do log |
| 2 | Variáveis de ambiente | |
| 3 | Linha de comando | A chave `SettingsFile` |
| 4 | O arquivo de `--SettingsFile` ([`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json)) | O que é da imagem: como abrir o jogo, os argumentos do `ffmpeg`, a pasta de buffer |
| 5 | Variáveis de ambiente, **de novo** | O que é de cada contêiner: o endereço do site, a chave de transmissão, o tipo de destino |

A fonte 5 é a que tem a última palavra. Uma consequência menos óbvia da ordem: uma configuração passada na linha de comando (`--Stream:Hub:Url=...`) **perde** para o arquivo e para as variáveis de ambiente.

**Como uma variável de ambiente vira uma chave.** Dois sublinhados (`__`) fazem o papel do `:`, porque `:` não é aceito em nome de variável em todo sistema:

```
Stream__Hub__SettingsInterval=00:02:00     →     Stream:Hub:SettingsInterval = "00:02:00"
```

**Como uma chave vira uma propriedade.** O `Bind` percorre as classes de [`Settings`](../../src/L4D2MatchStream/Settings/StreamSettings.cs) e converte o texto para o tipo da propriedade:

```csharp
public class HubSettings
{
    public string Url { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan SettingsInterval { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan MatchesInterval { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
}
```

| Tipo da propriedade | Texto na configuração |
|---|---|
| `string` | O próprio texto |
| `int` (por exemplo, `GameSettings.ConsolePort`) | `27999` |
| `TimeSpan` | `00:05:00` |
| `enum` (`BroadcastKind`) | O nome do valor: `YouTube`, `Rtmp` |
| `string[]` | No JSON, um vetor. Em variável de ambiente, um índice por variável: `Stream__Game__Arguments__0`, `Stream__Game__Arguments__1`... |

As propriedades são `init`: depois da carga, ninguém muda uma configuração. O programa não usa `IOptions<T>`: lê tudo uma vez, na partida, e registra os objetos prontos. É mais simples, e o preço é conhecido: mudar uma configuração exige reiniciar o contêiner.

> 📝 **Nem tudo o que o programa obedece é configuração do .NET.** Desde 2026-12-24, o que diz respeito à **transmissão de um servidor** (se ela está ligada, quantos jogadores, as duas esperas, o título, a privacidade, o atraso e a qualidade do vídeo) não passa por nada desta seção. Esses valores ficam no site, na aba **Transmissão** do servidor de jogo, e chegam ao programa por HTTP, num objeto chamado **plano de transmissão**, relido a cada minuto ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)). As classes `MatchSettings` e `YouTubeSettings` foram apagadas, e com elas as variáveis `Stream__Match__...` e `Stream__Broadcast__YouTube__...`. Ficou na configuração do .NET o que é **da máquina**: onde está o site, com que chave falar com ele, como abrir o jogo, como capturar. A diferença prática é a da frase acima: mudar uma configuração exige reiniciar o contêiner; mudar o plano, não. Publicado no fim de 2026-12-24 (site em produção, imagem nova na máquina); a qualidade do vídeo, feita no mesmo dia, foi publicada em seguida (site v0.10.93).

> ⚠️ **Atenção.** Vetores em variáveis de ambiente **não substituem** o vetor do JSON: eles o sobrescrevem **posição por posição**. Definir só `Stream__Game__Arguments__0` troca o primeiro argumento e mantém os outros vinte. Para trocar a lista de argumentos inteira, monte outro arquivo JSON, como faz o [teste do contêiner](../../tests/container/docker-compose.yml).

### Injeção de dependência: quem recebe o quê

```mermaid
flowchart TB
    W["StreamWorker<br/>(BackgroundService)"]
    D["StreamDirector<br/>(a máquina de estados)"]
    H["IHubClient → HubClient<br/>(HttpClient)"]
    M["MatchDetector"]
    G["IGameClient → GameClient<br/>(Process, TcpClient)"]
    E["ICaptureEncoder → CaptureEncoder<br/>(Process: ffmpeg)"]
    P["IStreamPublisher → DelayedPublisher<br/>(Process: ffmpeg)"]
    B["IBroadcastService →<br/>YouTubeBroadcastService ou RtmpBroadcastService"]
    S["SegmentDirectory"]
    T["TimeProvider"]
    W --> D
    W --> T
    D --> H
    D --> M
    D --> G
    D --> E
    D --> P
    D --> B
    D --> T
    B -.->|"só a do YouTube:<br/>pede o token de acesso"| H
    E --> S
    P --> S
    G --> T
    E --> T
    P --> T
    B --> T
```

As classes usam **construtores primários**: os parâmetros do construtor aparecem na própria declaração da classe e ficam disponíveis no corpo.

```csharp
public class StreamWorker(StreamDirector director, TimeProvider time, ILogger<StreamWorker> logger) : BackgroundService
```

A seta pontilhada é de 2026-12-24: o `YouTubeBroadcastService` passou a receber um `IHubClient`, porque é ao site que ele pede o token de acesso ao YouTube ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md)). Um detalhe do `AddHttpClient`: um cliente tipado é registrado como **transitório**, e não como instância única. Cada classe que pede um `IHubClient` recebe o seu `HubClient`, com o seu `HttpClient`. Como quem pede são singletons, cada um desses `HubClient` vive o programa inteiro.

Por que tudo o que toca o mundo de fora está atrás de uma **interface** (`IHubClient`, `IGameClient`, `ICaptureEncoder`, `IStreamPublisher`, `IBroadcastService`)? Para os testes. O `StreamDirector` é testado com implementações de mentira de cada uma: um jogo que "conecta" quando o teste manda, uma captura que "para" quando o teste manda. Nenhum teste abre o jogo ou o `ffmpeg`.

### `BackgroundService`: o laço

O [`StreamWorker`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) inteiro:

```csharp
public class StreamWorker(StreamDirector director, TimeProvider time, ILogger<StreamWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await director.TickAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "The broadcast step failed and will be tried again.");
            }

            await Task.Delay(AppConsts.TickInterval, time, stoppingToken);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await director.StopAsync(cancellationToken);
    }
}
```

| Trecho | O que faz |
|---|---|
| `: BackgroundService` | A classe base que implementa `IHostedService`. O host chama `StartAsync`, que dispara o `ExecuteAsync` |
| `stoppingToken` | O aviso de encerramento. O host o cancela quando o processo recebe `SIGTERM` |
| `await director.TickAsync(...)` | Um passo da máquina de estados. Todo o comportamento do programa está atrás dessa chamada ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)) |
| `catch ... when (!stoppingToken.IsCancellationRequested)` | Qualquer erro num passo é registrado e o laço **continua**. O filtro só deixa passar uma exceção quando o **próprio programa** está encerrando |
| `Task.Delay(AppConsts.TickInterval, time, stoppingToken)` | Espera 1 s. A sobrecarga com `TimeProvider` faz a espera obedecer ao relógio injetado; o token interrompe a espera na hora do encerramento |

Por que o `try/catch` **dentro** do laço? Porque, por padrão, uma exceção que escapa do `ExecuteAsync` **derruba o host inteiro**. Um site fora do ar por dez segundos não pode encerrar o programa. Com o `catch` por passo, a falha vira uma linha no log e uma nova tentativa um segundo depois.

> ⚠️ **Atenção: o filtro mudou em 2026-12-24, e a diferença ensina.** Até 2026-12-23 ele era `when (exception is not OperationCanceledException)`: "registre tudo, menos cancelamentos". Parece certo, e tem uma armadilha. Quando uma chamada HTTP estoura o tempo limite do `HttpClient`, o .NET lança `TaskCanceledException`, que **é** uma `OperationCanceledException`, embora ninguém tenha pedido para o programa parar. O filtro antigo a deixava passar, o `ExecuteAsync` terminava com erro e o host encerrava o programa: um YouTube lento derrubava a transmissão. O filtro novo pergunta outra coisa: "o **meu** token de parada foi cancelado?". Um cancelamento que não veio dele é só mais uma falha, registrada e tentada de novo. Na noite de 2026-12-24 o caso de origem deixou de chegar ao laço: o `HubClient` já devolvia `null` num tempo limite, e o `YouTubeBroadcastService` passou a trocá-lo por um `HttpRequestException`. O filtro ficou como rede de segurança, e o teste do laço (`StreamWorkerTests`) hoje exercita uma criação **recusada**, não mais um cancelamento.

> 💡 **Analogia.** É o laço de um jogo: ler o mundo, decidir, agir, dormir, repetir. Onde a analogia deixa de valer: um jogo roda dezenas de vezes por segundo e mede o tempo de cada volta. Aqui uma volta por segundo basta, e uma volta que demora (uma chamada ao site) só atrasa a próxima.

### O encerramento

O caminho de um `docker stop` até o jogo fechar:

```mermaid
sequenceDiagram
    autonumber
    participant DK as Docker
    participant T as tini (PID 1)
    participant H as Host genérico
    participant W as StreamWorker
    participant D as StreamDirector
    DK->>T: SIGTERM
    T->>H: SIGTERM (repassado ao dotnet)
    H->>W: StopAsync
    W->>W: base.StopAsync: cancela o stoppingToken e espera o laço sair
    W->>D: StopAsync
    D->>D: para a captura (q no ffmpeg), fecha o jogo (quit),<br/>para o envio, encerra a transmissão
    H-->>DK: o processo termina
    Note over DK: se passar do prazo do Docker (45 s no Compose do projeto), SIGKILL
```

O `StopAsync` sobrescrito existe por causa dos **processos filhos**. Sem ele, o programa sairia e deixaria o jogo e o `ffmpeg` rodando. Com ele, o diretor para a captura, fecha o jogo, para o envio e pede o encerramento da transmissão. O que estava na fila esperando o atraso **não** é enviado: num encerramento, o último minuto capturado se perde.

Dois prazos correm em paralelo: o do host (a opção `HostOptions.ShutdownTimeout`, 30 s por padrão) e o do Docker (10 s por padrão, antes do `SIGKILL`). Com o padrão do Docker, o segundo era menor que o primeiro: o contêiner podia ser morto antes de o programa terminar de encerrar a transmissão. Desde 2026-12-24 o Compose do projeto define `stop_grace_period: 45s`, mais que os 30 s do host. Parar o contêiner no meio de uma transmissão foi testado em 2026-12-24, com destino RTMP: levou 3,7 s e o programa saiu com código 0. Com o YouTube, **não foi medido**.

### `TimeProvider`: o tempo como dependência

O programa é feito de esperas: 30 s com jogadores para começar, 5 min sem jogadores para parar, 1 min de atraso, 15 s entre conferências. Se o código chamasse `DateTimeOffset.UtcNow` e `Task.Delay` direto, um teste de "a partida acaba depois de 5 minutos vazia" levaria 5 minutos.

O **`TimeProvider`** é uma classe abstrata da biblioteca base que representa "o relógio". O programa recebe um por injeção e pergunta a hora **a ele**:

| No lugar de | O código usa |
|---|---|
| `DateTimeOffset.UtcNow` | `time.GetUtcNow()` |
| `DateTimeOffset.Now` | `time.GetLocalNow()` (a hora local, que vai no título da live) |
| `Task.Delay(intervalo, token)` | `Task.Delay(intervalo, time, token)` |

Em produção, o relógio é `TimeProvider.System`. Nos testes, é um `FakeTimeProvider` (do pacote `Microsoft.Extensions.TimeProvider.Testing`), que só anda quando o teste manda. De [`DirectorScenario.cs`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs):

```csharp
public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 23, 20, 0, 0, TimeSpan.Zero));

public async Task RunAsync(TimeSpan duration)
{
    var ticks = (int)(duration / Tick);

    for (var tick = 0; tick < ticks; tick++)
    {
        await Director.TickAsync(CancellationToken.None);

        Time.Advance(Tick);
    }
}
```

O teste chama o passo do diretor e **adianta o relógio um segundo**, quantas vezes quiser. `RunAsync(TimeSpan.FromMinutes(5))` simula cinco minutos em microssegundos. Em 2026-12-23, os 42 testes que o projeto tinha rodavam, juntos, em cerca de um décimo de segundo. Hoje são 359, medidos em 2027-01-01: a rodada inteira levou de 10 s a 14 s, em três execuções num computador com Windows, porque nem todos os testes de hoje são só relógio (há os que desenham as imagens da HUD e os que iniciam um programa de verdade).

Repare que o diretor não tem laço nem espera dentro dele: ele recebe "agora" e decide. Quem tem o laço é o `StreamWorker`. Essa separação é o que torna o diretor testável.

### Processos filhos: `Process` e `ProcessStartInfo`

O programa inicia três tipos de processo: o jogo, o `ffmpeg` da captura e o `ffmpeg` do envio. O do jogo, em [`GameClient.Start`](../../src/L4D2MatchStream/Game/GameClient.cs):

```csharp
public void Start(string address, VideoFormat video)
{
    var start = new ProcessStartInfo
    {
        FileName = settings.Executable,
        WorkingDirectory = settings.WorkingDirectory,
        UseShellExecute = false
    };

    var settingsVariables = start.Environment.Keys
        .Where(name => name.StartsWith(AppConsts.SettingsVariablePrefix, StringComparison.OrdinalIgnoreCase))
        .ToList();

    foreach (var name in settingsVariables)
        start.Environment.Remove(name);

    var consolePort = settings.ConsolePort.ToString(CultureInfo.InvariantCulture);
    var clientPort = settings.ClientPort.ToString(CultureInfo.InvariantCulture);

    foreach (var argument in settings.Arguments)
    {
        var withAddress = argument.Replace(AppConsts.AddressPlaceholder, address);
        var withConsolePort = withAddress.Replace(AppConsts.ConsolePortPlaceholder, consolePort);
        var withClientPort = withConsolePort.Replace(AppConsts.ClientPortPlaceholder, clientPort);
        var withVideo = video.Fill(withClientPort);

        start.ArgumentList.Add(withVideo);
    }

    using var process = Process.Start(start);

    logger.LogInformation("The game was started at {Width}x{Height} to join {Address}.", video.Width, video.Height, address);
}
```

| Trecho | O que faz, e por quê |
|---|---|
| `FileName = settings.Executable` | O comando: `stream-game`, achado pelo `PATH` |
| `UseShellExecute = false` | Inicia o programa **direto**, sem passar por um shell. O filho herda as variáveis de ambiente do pai: é assim que o jogo e o `ffmpeg` recebem `DISPLAY` e `XDG_RUNTIME_DIR` |
| `start.Environment.Keys ... Remove(name)` | `start.Environment` começa como uma **cópia** do ambiente do programa. O trecho tira dessa cópia toda variável que começa com `Stream__`: as configurações do programa, entre elas a chave de transmissão (até a manhã de 2026-12-24, os segredos do YouTube). O jogo, que entra em servidores de outras pessoas, é iniciado sem elas (desde 2026-12-24). `DISPLAY` e `XDG_RUNTIME_DIR` ficam |
| `start.ArgumentList.Add(...)` | Cada argumento é entregue ao programa **separado**, exatamente como está. Com a propriedade `Arguments` (um texto só) seria preciso cuidar de aspas e espaços. Um argumento como `expr:gte(t,n_forced*2)` passa intacto. Os dois `ffmpeg` chegam à mesma lista por outro caminho: `new ProcessStartInfo(caminho, argumentos)`, que recebe a lista inteira no construtor (desde 2026-12-24) |
| `Replace("{address}", ...)` / `Replace("{consolePort}", ...)` / `Replace("{clientPort}", ...)` | Troca os marcadores da configuração pelos valores da vez |
| `video.Fill(withClientPort)` | O mesmo, para os marcadores de vídeo (`{width}`, `{height}`...), desde 2026-12-24: o tamanho da janela vem do site ([Captura](../03-codigo/04-captura.md#videoformat-o-vídeo-da-transmissão)) |
| `using var process = Process.Start(start)` | Inicia e **descarta o objeto**. Descartar um `Process` não mata o processo: só solta os recursos do lado do .NET. O jogo segue rodando |

O `GameClient` não guarda o processo que iniciou. O `stream-game` é uma fila de scripts que terminam no `hl2_linux`; o que interessa é saber se **esse** está vivo:

```csharp
public bool IsRunning
{
    get
    {
        var processes = Process.GetProcessesByName(settings.ProcessName);

        foreach (var process in processes)
            process.Dispose();

        return processes.Length > 0;
    }
}
```

Para o `ffmpeg` é diferente: o [`CaptureEncoder`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) **guarda** o `Process`, porque precisa falar com ele:

| Recurso | Uso |
|---|---|
| `RedirectStandardInput = true` | O programa passa a ter um *pipe* para a entrada padrão do `ffmpeg` |
| `process.StandardInput.WriteAsync("q")` | Manda o `ffmpeg` da captura encerrar com calma |
| `process.StandardInput.BaseStream` | No `ffmpeg` do envio, é por onde os bytes de cada segmento são escritos |
| `process.WaitForExitOrKillAsync(prazo, token)` | Método de extensão do projeto ([`Extensions/ProcessExtensions.cs`](../../src/L4D2MatchStream/Extensions/ProcessExtensions.cs), de 2026-12-24): espera a saída com `WaitForExitAsync`, com prazo (10 s)... |
| ...e `process.Kill(true)` | ...e, se o prazo estourar, ou se quem esperava desistir antes dele (a parada do programa), mata o processo **e os descendentes**. A captura e o envio usam o mesmo método |
| `process.HasExited` | Saber se morreu sozinho |

A saída padrão e a de erro **não** são redirecionadas: o `ffmpeg` escreve direto no log do contêiner. É por isso que ele é iniciado com `-loglevel warning -nostats`.

### `TcpClient`: conversar com o jogo

A porta de console do jogo (`-netconport 27999`) é um socket TCP de texto puro. O método que fala com ela, em [`GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs):

```csharp
private async Task<string> ConsoleAsync(IReadOnlyList<string> commands, TimeSpan listen, CancellationToken cancellationToken)
{
    using var client = new TcpClient();

    await client.ConnectAsync(IPAddress.Loopback, settings.ConsolePort, cancellationToken);

    var stream = client.GetStream();
    var text = string.Join(AppConsts.ConsoleLineBreak, commands) + AppConsts.ConsoleLineBreak;
    var bytes = Encoding.UTF8.GetBytes(text);

    await stream.WriteAsync(bytes, cancellationToken);

    using var listening = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    listening.CancelAfter(listen);

    var output = new StringBuilder();
    var buffer = new byte[AppConsts.ConsoleBufferSize];

    try
    {
        while (true)
        {
            var read = await stream.ReadAsync(buffer, listening.Token);

            if (read == 0)
                break;

            var received = Encoding.UTF8.GetString(buffer, 0, read);

            output.Append(received);
        }
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
    }
    catch (IOException)
    {
    }

    return output.ToString();
}
```

| Trecho | O que faz |
|---|---|
| `ConnectAsync(IPAddress.Loopback, ...)` | Conecta em `127.0.0.1:27999`. Se o jogo não estiver aberto, lança `SocketException`, que quem chama trata como "não conectado" |
| `string.Join('\n', commands) + '\n'` | Um comando por linha |
| `CreateLinkedTokenSource` + `CancelAfter(listen)` | Um token que cancela em **dois** casos: o programa está encerrando, **ou** o tempo de escuta acabou |
| `while (true) ... ReadAsync` | Lê até a conexão fechar (`read == 0`) ou o tempo acabar |
| `catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)` | Engole o cancelamento **só** se foi o tempo de escuta. Se foi o encerramento do programa, a exceção segue |

Por que ler "até o tempo acabar"? Porque o protocolo não tem marcador de fim de resposta: o jogo escreve a saída do comando e fica esperando o próximo. O programa escuta por 2 s depois de perguntar `status`, `getpos` e `name` (os três vão juntos, na mesma conexão; o `name` é da noite de 2026-12-25) e por meio segundo depois dos outros comandos, e fica com o que chegou.

### `HttpClient`: perguntar ao site

O [`HubClient`](../../src/L4D2MatchStream/Hub/HubClient.cs) é um **cliente tipado**: recebe no construtor um `HttpClient` já configurado pelo `Program.cs`.

```csharp
client.BaseAddress = new Uri(settings.Hub.Site + AppConsts.UrlSeparator);   // Site = Url.TrimEnd(AppConsts.UrlSeparator), em HubSettings
```

```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, path);   // path = AppConsts.ServerLivePath + escaped

using var response = await http.SendAsync(request, cancellationToken);
```

A barra no fim do endereço base e o caminho relativo **sem** barra no começo (`api/v1/servers/`) não são acaso. É a regra de combinação de endereços: um caminho relativo substitui o último pedaço da base, a menos que a base termine em `/`; e um caminho começando em `/` descarta tudo o que a base tinha depois do domínio. A propriedade `HubSettings.Site` tira a barra do fim do endereço configurado, e o `Program.cs` põe uma de volta: a configuração pode ser escrita com ou sem barra.

O `escaped` do caminho é o identificador do servidor depois de `Uri.EscapeDataString` (desde 2026-12-24), para que um `/` ou um `?` nele não mude o endereço pedido. Esse identificador não é mais uma configuração: é o que o site devolve no plano de transmissão. E duas das cinco chamadas do `HubClient` (ler o plano e pedir o token de acesso ao YouTube) levam um cabeçalho a mais, `Authorization`, com a chave de transmissão (`Stream:Hub:Key`); as outras três são leituras públicas e vão sem ele. Desde a noite de 2026-12-25 as chamadas são sete: as duas novas, que avisam o site do vídeo no ar e do fim da transmissão, também levam a chave.

A política de erro do `HubClient` é não deixar erro nenhum subir: resposta sem sucesso, falha de rede, JSON inválido e tempo esgotado viram um **aviso no log** e o retorno `null`. Para o detector de partida, `null` é "não há partida agora". Como o detector exige um tempo contínuo antes de mudar de ideia, um tropeço do site não inicia nem derruba uma transmissão.

### Cancelamento: três padrões no mesmo código

| Padrão | Onde | Para quê |
|---|---|---|
| **Repassar o token**, sempre como último parâmetro | Em todo método assíncrono | Um `docker stop` interrompe qualquer espera em andamento |
| **Token ligado com prazo** (`CreateLinkedTokenSource` + `CancelAfter`) | `GameClient.ConsoleAsync`, `CaptureEncoder.StopAsync`, `DelayedPublisher.CloseAsync` | Dar um prazo a uma operação sem perder o cancelamento de fora |
| **Filtro de exceção** (`when (!cancellationToken.IsCancellationRequested)`) | Nos mesmos lugares | Distinguir "o **meu** prazo acabou" (segue a vida) de "o programa está encerrando" (deixa subir) |

### Log

O log usa o formatador simples do console, numa linha por evento, configurado no [`appsettings.json`](../../src/L4D2MatchStream/appsettings.json) do programa:

```json
"Console": {
  "FormatterName": "simple",
  "FormatterOptions": {
    "SingleLine": true,
    "TimestampFormat": "yyyy-MM-dd HH:mm:ss "
  }
}
```

No contêiner, a saída do processo **é** o log: `docker compose logs servidor-1`.

## Exemplo concreto

A viagem de um valor, da operação até o código. O valor é a **chave de transmissão**, que o operador gera no site e cola no arquivo do contêiner:

| Etapa | Onde | Valor |
|---|---|---|
| 1. Arquivo do contêiner | `deploy/servidor-1.env` | `Stream__Hub__Key=<id público do servidor>:<segredo>` |
| 2. Compose | `env_file: servidor-1.env` (desde 2026-12-25, uma lista: esse arquivo e, se existir, o `servidor-1.settings.env`) | Vira variável de ambiente do contêiner |
| 3. Fonte de configuração | `AddEnvironmentVariables()` (a segunda) | Chave `Stream:Hub:Key` |
| 4. Vínculo | `section.Bind(settings)` | `settings.Hub.Key` (`string`) |
| 5. Registro | `AddSingleton(settings.Hub)` | O objeto `HubSettings` |
| 6. Uso | `HubClient(HttpClient http, HubSettings settings, ...)` | `request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key)`: a chave vai no cabeçalho `Authorization` |

Nenhuma linha de código conhece a variável de ambiente pelo nome. O nome dela é **derivado** do caminho das classes: `Stream` → `Hub` → `Key`.

Compare com a viagem de um valor que **saiu** da configuração. Até 2026-12-24, o mínimo de jogadores fazia exatamente o caminho acima (`Stream__Match__MinimumPlayers` → `MatchSettings` → `MatchDetector`). Hoje:

| Etapa | Onde | Valor |
|---|---|---|
| 1. Tela do site | Aba **Transmissão** do servidor de jogo, campo **Jogadores necessários para transmitir** | `8` |
| 2. Banco do site | Uma coluna do servidor de jogo | `8` |
| 3. Resposta HTTP | `GET api/broadcast/settings`, com a chave de transmissão | `"minimumPlayers": 8` |
| 4. Leitura | `JsonSerializer.Deserialize<BroadcastPlan>` no `HubClient` | `plan.MinimumPlayers` = `8` (`int`) |
| 5. Uso | `detector.Observe(plan, live, now)` | `live.HumanPlayers() >= plan.MinimumPlayers` |

Não há `Bind`, não há `AddSingleton`, e o valor pode mudar com o programa rodando. A "trava" antiga da preparação (`Stream__Match__MinimumPlayers=99`, para o programa nunca abrir o jogo) também mudou de lugar: hoje é deixar desmarcado **Transmitir as partidas deste servidor**, no site.

A comparação da etapa 5 é só um pedaço da condição do `MatchDetector`. A condição inteira também pede o plano ligado, o servidor online e, desde 2026-12-25, o modo de partida carregado: `!string.IsNullOrEmpty(live.Server.Configuration)`. Um servidor que ainda é o jogo puro não conta como partida, com quantos jogadores for. A mudança veio da primeira live de verdade, em que o programa entrou cedo demais e a conta de transmissão ficou como sobrevivente. Corrigido em 2026-12-25, com teste unitário (`AServerThatHasNotLoadedItsMatchModeHasNoMatch`), e publicado no mesmo dia (imagem da revisão `61830e7`). Visto num teste em produção, com um jogador de verdade: com o servidor ainda no jogo comum, o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) · [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

## 🧪 Experimente

Na raiz do repositório, em qualquer máquina com o SDK do .NET 11.

**Os testes**, com o relógio de mentira:

```bash
dotnet test
# Passed!  - Failed: 0, Passed: 90, Skipped: 0, Total: 90, Duration: <tempo>
```

Testes que simulam minutos de partida sem esperar por eles. A linha acima foi registrada quando eram 90; hoje são **359** casos, medidos em 2027-01-01. A última saída copiada inteira para esta página, de 2026-12-24 e anterior aos mais recentes, terminou em `Passed!  - Failed: 0, Passed: 125, Skipped: 0, Total: 125`; no mesmo dia, depois da segunda revisão, `dotnet test -c Release` mostrou `Passed: 140`; em 2026-12-25, com os dois testes das correções da primeira live, `Passed: 142`; o teste da revisão de código da tarde desse dia fez 143; com o instalador de addons e de fontes e o ajuste da regra de reentrada, `Passed: 167`; à noite, com os 19 testes do aviso do vídeo no ar, `dotnet test` mostrou `Passed: 186`; e as correções da incorporação, dessa mesma noite, trouxeram mais 5, que fazem 191; a revisão do pedido de incorporação (pull request #15), mais 5: `dotnet test` mostrou `Passed: 196`; e a regra que espera o jogo desenhar a partida (pull requests #16 a #18), mais 8, que fazem 204, no fim da noite de 2026-12-25. Dos 146 que vieram depois, a saída registrada é a de 2026-12-31: `Passed!  - Failed: 0, Passed: 350, Skipped: 0, Total: 350`, com `dotnet test --configuration Release`, num computador com Windows. Em 2027-01-01, com os testes do limite de transmissões por partida, que o site passou a dizer, o mesmo comando mostrou `Passed!  - Failed: 0, Passed: 359, Skipped: 0, Total: 359`. (Em 2026-12-23, com 42 testes, a duração foi de 104 ms; em 2026-12-31, com 350, foi de 12 s e de 14 s, em duas execuções.)

**O programa, sem jogo, sem `ffmpeg` e sem site.** O arquivo de configurações é o do teste do contêiner; uma variável de ambiente passa por cima dele: um site que não existe. Sem site não há plano de transmissão, e sem plano o programa não abre jogo nenhum.

```bash
# bash
Stream__Hub__Url=http://127.0.0.1:9 \
  dotnet run --project src/L4D2MatchStream -- --SettingsFile="$PWD/tests/container/appsettings.json"
```

```powershell
# PowerShell
$env:Stream__Hub__Url = "http://127.0.0.1:9"
dotnet run --project src/L4D2MatchStream -- --SettingsFile="$PWD/tests/container/appsettings.json"
```

Saída real de 2026-12-23 (no Windows; o texto do erro de rede muda no Linux). Ela é do programa daquele dia, que recebia também `Stream__Match__MinimumPlayers=99` e perguntava pelo estado ao vivo. O programa de hoje, pela leitura do código, escreve o mesmo aviso no mesmo ritmo, mas a pergunta que falha é a do **plano**; a execução não foi registrada de novo:

```
2026-12-23 23:56:38 info: Microsoft.Hosting.Lifetime[0] Application started. Press Ctrl+C to shut down.
2026-12-23 23:56:38 info: Microsoft.Hosting.Lifetime[0] Hosting environment: Production
2026-12-23 23:56:40 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
2026-12-23 23:56:45 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
```

O que observar:

1. O endereço do log é `127.0.0.1:9`, e não o `http://hub:8080` que está no JSON: a variável de ambiente venceu o arquivo.
2. O aviso se repete a cada 5 s, o `PollInterval` **do arquivo**: o que a variável de ambiente não trocou continua valendo. (Enquanto não há plano nenhum, é nesse intervalo que o programa de hoje repete a leitura do plano.)
3. O programa não cai. O `HubClient` transforma a falha em aviso, e o laço segue.
4. Aperte Ctrl+C: o host cancela o `stoppingToken`, o laço sai e o processo termina limpo.

Depois, tire o `--SettingsFile` e rode de novo com uma variável só, para ver que as camadas são independentes:

```bash
Stream__Hub__Url=http://127.0.0.1:9 dotnet run --project src/L4D2MatchStream
```

Agora o aviso vem a cada 10 s: sem o arquivo, vale o padrão escrito em `HubSettings.PollInterval`.

Os dois comandos usam um endereço `http`, e o programa inicia assim mesmo: `127.0.0.1` é esta própria máquina, que a regra do `https` aceita (e o arquivo do teste do contêiner ainda traz `"AllowHttp": true`). Com `Stream__Hub__Url=http://stats.example.com` e sem o arquivo, o programa pararia antes de subir, com `Stream:Hub:Url must be an https address.` Isso é leitura do código e do teste `HubSettingsTests`; não foi rodado.

## E se...?

O que segue sai da leitura do código.

| Situação | O que acontece |
|---|---|
| **Um passo lança uma exceção** (por exemplo, o YouTube recusa a criação da live) | O `catch` do `StreamWorker` registra "The broadcast step failed and will be tried again." e o laço continua. O estado do diretor não mudou, então a mesma ação é tentada de novo. Quando o que falhou foi a criação da transmissão, o diretor espera 1 minuto antes da tentativa seguinte, para não gastar a cota do YouTube. Na noite de 2026-12-24, em produção, essa repetição mostrou um defeito: enquanto o YouTube recusava, o prazo de partida do jogo vencia e o jogo era aberto de novo. Corrigido no código em 2026-12-25 (um jogo que já está no servidor renova o prazo), com teste unitário (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`), e publicado no mesmo dia (imagem da revisão `61830e7`). O teste em produção desse dia não mostrou este caso em particular: quem confere esta correção é o teste unitário ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)) |
| **O site fica fora do ar** | O `HubClient` devolve `null` com um aviso. O detector só muda de ideia depois da espera de parada do plano (300 s, pelo padrão do site), e o último plano lido continua valendo: uma queda curta do site não encerra a live |
| **O site está fora do ar quando o programa inicia** | Sem plano, nada começa. O programa repete a leitura do plano a cada `PollInterval` até o site responder |
| **A chave de transmissão (`Stream:Hub:Key`) está vazia ou errada** | O site responde `401` à leitura do plano; vira aviso e `null`, como qualquer falha. O programa fica rodando sem transmitir. A chave não é validada na partida |
| **`Stream:Hub:Url` não foi definido, ou é um endereço `http` de outra máquina** | O programa **não sobe**: o `Program.cs` lança `InvalidOperationException` (`Stream:Hub:Url must be an https address. Stream:Hub:AllowHttp accepts another one, for tests.`) antes de montar o host. É a única validação de configuração na partida, de 2026-12-24; antes, um endereço vazio só dava erro mais tarde, e um `http` era aceito, com a chave em texto claro |
| **O arquivo de `--SettingsFile` não existe** | `AddJsonFile(..., false)` lança uma exceção e o programa não sobe |
| **Uma chamada ao YouTube estoura o tempo limite do `HttpClient`** (30 s desde 2026-12-24; antes, 100 s) | O tempo esgotado nasce como `TaskCanceledException`, que **é** uma `OperationCanceledException`. Hoje o `YouTubeBroadcastService` a apanha e lança um `HttpRequestException` no lugar (`YouTube took too long to answer.`): quem o chama trata um tipo só de falha, e o `StreamWorker` registra e tenta de novo. **Até 2026-12-23**, o filtro do laço deixava o cancelamento passar, o `ExecuteAsync` terminava com erro e o host encerrava o programa (conferido, na época, num programa de teste com o mesmo laço: o host registrava "BackgroundService failed" e o processo saía com erro). A conversão tem teste unitário (`AnAnswerThatTakesTooLongFailsAsARefusedOne`); com o YouTube de verdade, **não testado** |
| **`docker stop` no meio de uma partida** | O diretor para a captura, fecha o jogo e pede o encerramento da live, sem enviar o que estava na fila. O Compose dá 45 s para isso. Testado em 2026-12-24 com destino RTMP: 3,7 s, código de saída 0. Com o YouTube: não medido |
| **O programa é morto com `SIGKILL`** | Nenhum `StopAsync` roda. O jogo e os `ffmpeg` morrem junto, porque o contêiner inteiro para |
| **O endereço do site muda de IP** | O `HubClient` é criado uma vez e vive enquanto o programa viver, com o mesmo `HttpClient`. A documentação da Microsoft avisa que, nessa situação, uma mudança de DNS pode não ser percebida. Um reinício do contêiner resolve |
| **Alguém muda uma variável no `.env`** | Nada, até o contêiner ser recriado: a configuração é lida uma vez, na partida |
| **Alguém muda uma configuração da transmissão no site** | Vale sem reinício: o plano é relido a cada `SettingsInterval` (1 min). O título, a privacidade e o atraso de uma transmissão que já está no ar não mudam; valem para a próxima |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `Program.cs` | Monta o host: configuração, serviços, o worker | [`Program.cs`](../../src/L4D2MatchStream/Program.cs) · [Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md) |
| `Settings/*.cs` | As classes de configuração e os valores padrão | [`StreamSettings.cs`](../../src/L4D2MatchStream/Settings/StreamSettings.cs) |
| `AppConsts*.cs` | O que **não** é configurável: intervalos, argumentos fixos, endereços da API | [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs) |
| `StreamWorker` | O laço de 1 s e o encerramento | [`StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) |
| `StreamDirector` | A máquina de estados chamada a cada passo | [`StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) · [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md) |
| `GameClient` | `Process` para abrir o jogo, `TcpClient` para a porta de console | [`GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) · [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| `CaptureEncoder`, `DelayedPublisher` | `Process` com a entrada padrão redirecionada | [`CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) · [`DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) |
| `HubClient`, `YouTubeBroadcastService` | Clientes tipados de `HttpClient` | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) · [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| `tests/L4D2MatchStream.Tests` | 359 casos de teste (medidos em 2027-01-01), com `FakeTimeProvider` e implementações de mentira | [`DirectorScenario.cs`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs) · [O que foi testado](../05-testes/01-o-que-foi-testado.md) |
| `entrypoint.sh` | `exec dotnet /app/L4D2MatchStream.dll --SettingsFile=...` | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) |
| `deploy/server.env.example` | As variáveis `Stream__...` de um contêiner | [`server.env.example`](../../deploy/server.env.example) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Worker × API** | O mesmo host. A API tem um servidor HTTP e trata requisições; o worker tem um laço |
| **`IHostedService` × `BackgroundService`** | A interface tem `StartAsync` e `StopAsync`. A classe base implementa as duas e pede só o `ExecuteAsync` |
| **`StreamWorker` × `StreamDirector`** | O worker tem o laço e a espera. O diretor tem as decisões, sem laço e sem espera: por isso é ele que os testes exercitam |
| **`Stream:Hub:Url` × `Stream__Hub__Url`** | A mesma chave: a primeira forma é a da configuração, a segunda é a escrita possível numa variável de ambiente |
| **`appsettings.json` do programa × o de `--SettingsFile`** | O primeiro fica ao lado da `.dll` e só tem o log. O segundo é o da imagem (`/etc/match-stream/appsettings.json`), com o jogo e a captura |
| **`AppConsts` × `Settings`** | `AppConsts` é fixo no código. `Settings` vem da configuração |
| **`IOptions<T>` × objeto registrado** | Com `IOptions<T>` a configuração pode ser recarregada e validada. Aqui o objeto é lido uma vez e registrado como está |
| **`Arguments` × `ArgumentList`** | Um texto único, com aspas por sua conta × uma lista, um item por argumento |
| **`Dispose()` × `Kill()` num `Process`** | `Dispose` solta o objeto do .NET; o processo continua. `Kill` encerra o processo |
| **`stoppingToken` × token ligado com prazo** | O primeiro é "o programa está encerrando". O segundo é "esta operação tem até tantos segundos", e também obedece ao primeiro |
| **`TimeProvider.System` × `FakeTimeProvider`** | O relógio da máquina × um relógio que só anda quando o teste chama `Advance` |

## Veja também

- [O código, parte por parte](../03-codigo/README.md): o mapa das pastas e das classes.
- [Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md): cada configuração e o seu padrão.
- [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md): o que acontece dentro de `TickAsync`.
- [Contêineres e Docker](01-conteineres-e-docker.md): o `tini`, o `SIGTERM` e o `env_file`.
- [O que foi testado](../05-testes/01-o-que-foi-testado.md): os testes, classe por classe.

📚 [Host genérico do .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/generic-host) · [Serviços de trabalho (*worker services*)](https://learn.microsoft.com/pt-br/dotnet/core/extensions/workers) · [Configuração no .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/configuration) · [Provedores de configuração (variáveis de ambiente)](https://learn.microsoft.com/pt-br/dotnet/core/extensions/configuration-providers) · [Injeção de dependência](https://learn.microsoft.com/pt-br/dotnet/core/extensions/dependency-injection) · [`IHttpClientFactory`](https://learn.microsoft.com/pt-br/dotnet/core/extensions/httpclient-factory) · [`TimeProvider`](https://learn.microsoft.com/pt-br/dotnet/standard/datetime/timeprovider-overview) · [`ProcessStartInfo.ArgumentList`](https://learn.microsoft.com/pt-br/dotnet/api/system.diagnostics.processstartinfo.argumentlist) · [Cancelamento em threads gerenciadas](https://learn.microsoft.com/pt-br/dotnet/standard/threading/cancellation-in-managed-threads)

## ✅ Autoavaliação

1. O JSON da imagem diz uma coisa e o `.env` do contêiner diz outra para a mesma chave. Quem vence, e qual linha do `Program.cs` garante isso?
   <details><summary>Resposta</summary>

   A variável de ambiente. O `Program.cs` acrescenta o arquivo de `--SettingsFile` e, **depois** dele, chama `AddEnvironmentVariables()` de novo. Na configuração do .NET, vale a fonte adicionada por último.
   </details>

2. Como se escreve `Stream:Hub:SettingsInterval` numa variável de ambiente? E o segundo argumento do jogo?
   <details><summary>Resposta</summary>

   `Stream__Hub__SettingsInterval` (dois sublinhados no lugar de cada `:`). O segundo argumento do jogo é `Stream__Game__Arguments__1`: vetores usam o índice como último pedaço, começando em 0. Atenção: isso troca **só aquela posição** do vetor do JSON.
   </details>

3. Por que o `try/catch` do `StreamWorker` fica dentro do laço, e o que o filtro `when (!stoppingToken.IsCancellationRequested)` deixa de fora? Por que ele não é mais `when (exception is not OperationCanceledException)`?
   <details><summary>Resposta</summary>

   Porque uma exceção que escapa do `ExecuteAsync` derruba o host. Dentro do laço, um passo que falha vira uma linha no log e é tentado de novo um segundo depois. O filtro só deixa passar o que acontece quando o próprio programa está encerrando, para o encerramento não ser tratado como erro. O filtro antigo deixava passar **todo** cancelamento, e o tempo esgotado de uma chamada HTTP também chega como cancelamento (`TaskCanceledException`): um YouTube lento encerrava o programa.
   </details>

4. Por que o programa recebe um `TimeProvider` em vez de usar `DateTimeOffset.UtcNow` e `Task.Delay` direto?
   <details><summary>Resposta</summary>

   Porque o comportamento dele é feito de esperas (30 s, 5 min, 1 min de atraso). Com o relógio injetado, os testes usam um `FakeTimeProvider` e adiantam o tempo com `Advance`: simulam minutos sem esperar.
   </details>

5. `using var process = Process.Start(start);` no `GameClient.Start` descarta o objeto logo em seguida. O jogo fecha? Como o programa sabe depois se o jogo está aberto?
   <details><summary>Resposta</summary>

   Não fecha: `Dispose` só solta os recursos do lado do .NET. O programa procura depois um processo com o nome configurado (`hl2_linux`) usando `Process.GetProcessesByName`. O comando iniciado é o `stream-game`, uma fila de scripts que termina no executável do jogo.
   </details>

6. No `ConsoleAsync`, para que servem o `CreateLinkedTokenSource` com `CancelAfter` e o filtro `when (!cancellationToken.IsCancellationRequested)`?
   <details><summary>Resposta</summary>

   A porta de console não avisa quando a resposta terminou, então o programa lê por um tempo fixo. O token ligado cancela a leitura quando esse tempo acaba **ou** quando o programa está encerrando. O filtro engole a exceção só no primeiro caso; no segundo, ela sobe e o encerramento segue.
   </details>

7. O que o `StopAsync` sobrescrito do `StreamWorker` faz, e o que se perde num encerramento no meio de uma partida?
   <details><summary>Resposta</summary>

   Depois de parar o laço (`base.StopAsync`), ele chama `director.StopAsync`, que para a captura, fecha o jogo, para o envio e pede o encerramento da transmissão. Sem isso, os processos filhos ficariam rodando. O que estava na fila esperando o atraso não é enviado: o último minuto capturado se perde. Parar o contêiner no meio de uma transmissão foi testado em 2026-12-24 com destino RTMP (3,7 s, código de saída 0); com o YouTube, não foi medido.
   </details>
