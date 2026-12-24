# Inicialização e configuração

[← O código, peça por peça](README.md) · [Início](../README.md) · Próximo: [Hub e detecção de partida →](02-hub-e-deteccao-de-partida.md)

Arquivos: [`Program.cs`](../../src/L4D2MatchStream/Program.cs) · [`Settings/`](../../src/L4D2MatchStream/Settings/) · [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) · [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o `Program.cs` junta a configuração de três lugares (padrões do código, um arquivo JSON da imagem e variáveis de ambiente), entrega cada pedaço dela à classe que precisa e liga um laço que chama o diretor **uma vez por segundo**.

## Para que serve

Esta é a parte do programa que roda **uma vez**, antes de qualquer transmissão. Ela responde a três perguntas:

1. **De onde vêm os valores?** (Qual servidor vigiar, quantos jogadores fazem uma partida, como abrir o jogo, para onde mandar o vídeo.)
2. **Quem recebe o quê?** (Qual classe é criada, com quais dependências.)
3. **O que mantém o programa vivo?** (O `StreamWorker` e o seu laço.)

> 💡 **Analogia.** É a montagem de um palco antes do show: ler o roteiro (configuração), colocar cada instrumento no lugar (registro de serviços) e ligar o metrônomo (o laço de 1 segundo). Depois disso, o `Program.cs` não toca em mais nada. A analogia deixa de valer num ponto: aqui o "roteiro" é lido uma única vez. Mudar uma variável de ambiente com o programa rodando não tem efeito; é preciso reiniciar o contêiner.

## `Program.cs` completo

São 55 linhas, sem classe e sem `Main` (instruções de nível superior):

```csharp
var builder = Host.CreateApplicationBuilder(args);                          // (1)

var settingsFile = builder.Configuration[AppConsts.SettingsFileKey];        // (2)

if (settingsFile is not null)
{
    builder.Configuration.AddJsonFile(settingsFile, false);                 // (3)
    builder.Configuration.AddEnvironmentVariables();                        // (4)
}

var settings = new StreamSettings();                                        // (5)
var section = builder.Configuration.GetSection(AppConsts.SettingsSection);

section.Bind(settings);                                                     // (6)

builder.Services.AddSingleton(settings.Hub);                                // (7)
builder.Services.AddSingleton(settings.Match);
builder.Services.AddSingleton(settings.Game);
builder.Services.AddSingleton(settings.Capture);
builder.Services.AddSingleton(settings.Broadcast);
builder.Services.AddSingleton(TimeProvider.System);                         // (8)

builder.Services.AddHttpClient<IHubClient, HubClient>(client =>             // (9)
{
    client.BaseAddress = new Uri(settings.Hub.Url.TrimEnd('/') + '/');
    client.Timeout = settings.Hub.Timeout;
});

if (settings.Broadcast.Kind == BroadcastKind.YouTube)                       // (10)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>();
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();

builder.Services.AddSingleton<MatchDetector>();                             // (11)
builder.Services.AddSingleton<SegmentDirectory>();
builder.Services.AddSingleton<IGameClient, GameClient>();
builder.Services.AddSingleton<ICaptureEncoder, CaptureEncoder>();
builder.Services.AddSingleton<IStreamPublisher, DelayedPublisher>();
builder.Services.AddSingleton<StreamDirector>();
builder.Services.AddHostedService<StreamWorker>();                          // (12)

var host = builder.Build();

host.Run();                                                                 // (13)
```

### Linha a linha

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `Host.CreateApplicationBuilder(args)` | Cria o **host genérico** do .NET: configuração, log, injeção de dependência e ciclo de vida | Já vem com fontes de configuração padrão. As que importam aqui, nesta ordem: `appsettings.json` da pasta do programa, variáveis de ambiente e linha de comando |
| 2 | `builder.Configuration["SettingsFile"]` | Procura a chave `SettingsFile` no que já foi lido | Na imagem ela vem da linha de comando: `--SettingsFile=/etc/match-stream/appsettings.json` (está no [`entrypoint.sh`](../../deploy/docker/entrypoint.sh)) |
| 3 | `AddJsonFile(settingsFile, false)` | Acrescenta esse arquivo como mais uma fonte | O `false` é `optional: false`: se o arquivo não existir, o programa nem inicia |
| 4 | `AddEnvironmentVariables()` | Acrescenta as variáveis de ambiente **de novo**, depois do arquivo | É o que faz a variável de ambiente **vencer** o arquivo. Veja [a ordem importa](#a-ordem-importa-quem-vence-quem) |
| 5 | `new StreamSettings()` | Cria o objeto raiz, já com todos os padrões do código | Cada propriedade tem o seu valor inicial (`= 6`, `= TimeSpan.FromSeconds(30)`...) |
| 6 | `section.Bind(settings)` | Copia a seção `Stream` da configuração para o objeto | Só sobrescreve o que a configuração traz; o resto fica com o padrão |
| 7 | `AddSingleton(settings.Hub)` ... | Registra **cada pedaço** como um objeto único | Uma classe pede só o pedaço que usa: `MatchDetector(MatchSettings settings)` |
| 8 | `AddSingleton(TimeProvider.System)` | O relógio de verdade | Nos testes, as classes recebem um `FakeTimeProvider` no lugar |
| 9 | `AddHttpClient<IHubClient, HubClient>(...)` | Registra o `HubClient` com um `HttpClient` próprio | O endereço base sempre termina em `/`, para que o caminho relativo `api/v1/servers/...` seja **acrescentado** e não substitua o caminho do site |
| 10 | `if (settings.Broadcast.Kind == ...)` | Escolhe **uma** implementação de `IBroadcastService` | A decisão é tomada aqui, na partida do programa. Nenhuma outra classe sabe qual das duas está em uso |
| 11 | `AddSingleton<...>` | Um objeto de cada para o processo inteiro | Faz sentido: existe **uma** sessão de transmissão por contêiner |
| 12 | `AddHostedService<StreamWorker>()` | Diz ao host: "inicie este serviço quando subir e pare quando descer" | É o único serviço em segundo plano registrado |
| 13 | `host.Run()` | Sobe o host e bloqueia até o processo receber o sinal de parar | Ao parar, o host chama `StreamWorker.StopAsync` |

O `appsettings.json` da pasta do programa ([`src/L4D2MatchStream/appsettings.json`](../../src/L4D2MatchStream/appsettings.json)) **não tem** a seção `Stream`. Ele só configura o log: uma linha por mensagem, com data e hora, e as mensagens do `HttpClient` só a partir de `Warning` (senão cada consulta ao site geraria quatro linhas).

## De onde vem cada valor

```mermaid
flowchart LR
    A["1. Padrões no código<br/>(Settings/*.cs)"] --> Z
    B["2. Variáveis de ambiente<br/>(1ª leitura)"] --> Z
    C["3. Linha de comando<br/>(--Chave=valor)"] --> Z
    D["4. Arquivo do --SettingsFile<br/>(na imagem: /etc/match-stream/appsettings.json)"] --> Z
    E["5. Variáveis de ambiente<br/>(2ª leitura: Stream__A__B)"] --> Z
    Z(["Valor final:<br/>vence o de número maior"])
```

No contêiner de produção, cada camada tem um papel:

| Camada | Arquivo | O que costuma estar nela | Quem escreve |
|---|---|---|---|
| Padrões do código | [`Settings/*.cs`](../../src/L4D2MatchStream/Settings/) | Tempos, mínimo de jogadores, atraso de 1 minuto, porta de console | O programador |
| Arquivo da imagem | [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json), copiado para `/etc/match-stream/appsettings.json` | Como abrir o jogo e como capturar: `Game` e `Capture` | O programador (vale para todos os contêineres) |
| Arquivo `.env` do servidor | `deploy/servidor-1.env` (modelo: [`server.env.example`](../../deploy/server.env.example)) | O que muda de um servidor para outro: `Hub`, `Broadcast`, segredos do YouTube | O operador. Fica **fora do git** |

O `.env` não é lido pelo programa. Quem o lê é o Docker Compose (`env_file: servidor-1.env`), que transforma cada linha numa **variável de ambiente** do contêiner. O programa só enxerga variáveis de ambiente.

### Como `Stream__Hub__Url` vira `settings.Hub.Url`

A configuração do .NET é uma lista plana de pares chave/valor, com `:` separando os níveis: `Stream:Hub:Url`. Como `:` não é permitido em nome de variável em alguns sistemas, o provedor de variáveis de ambiente aceita `__` (dois sublinhados) no lugar:

```text
Stream__Hub__Url=https://exemplo        →  chave "Stream:Hub:Url"
                                        →  seção "Stream"  →  StreamSettings
                                        →  "Hub"           →  propriedade Hub (HubSettings)
                                        →  "Url"           →  propriedade Url
```

No JSON, os mesmos níveis são objetos aninhados:

```json
{ "Stream": { "Hub": { "Url": "https://exemplo" } } }
```

As chaves não diferenciam maiúsculas de minúsculas.

### Como o texto vira tipo

Toda fonte entrega **texto**. O `Bind` converte para o tipo da propriedade:

| Tipo da propriedade | Texto aceito | Exemplo |
|---|---|---|
| `string` | Qualquer | `Stream__Hub__ServerPublicId=servidor-1` |
| `int` | Número inteiro | `Stream__Match__MinimumPlayers=6` |
| `TimeSpan` | `hh:mm:ss` | `Stream__Broadcast__Delay=00:01:00` |
| Enum (`BroadcastKind`, `BroadcastPrivacy`) | O **nome** do valor | `Stream__Broadcast__Kind=YouTube` |
| `string[]` | Um item por índice | JSON: `[ "-novid", "-console" ]`; ambiente: `Stream__Game__Arguments__0=-novid` |

Um texto que não converte faz o `Bind` lançar uma exceção, e o programa não inicia. É melhor assim do que iniciar com um valor errado em silêncio. Mensagem real (2026-12-23) com `--Stream:Broadcast:Kind=Twitch`:

```text
System.InvalidOperationException: Failed to convert configuration value 'Twitch' at 'Stream:Broadcast:Kind' to type 'L4D2MatchStream.Broadcasts.Enums.BroadcastKind'.
```

### A ordem importa: quem vence quem

As fontes são consultadas da última para a primeira; a primeira que tiver a chave vence. Daí saem três consequências práticas:

| Situação | Quem vence | Por quê |
|---|---|---|
| A chave está no arquivo da imagem **e** numa variável de ambiente | A variável de ambiente | O passo (4) do `Program.cs` acrescenta as variáveis **depois** do arquivo |
| A chave está no arquivo da imagem **e** na linha de comando | O arquivo da imagem | A linha de comando foi acrescentada pelo host **antes** do arquivo. Uma chave que esteja no arquivo só pode ser trocada por variável de ambiente |
| O programa roda **sem** `--SettingsFile` | Padrões do código, variáveis de ambiente e linha de comando (as três fontes padrão do host) | O `if` nem entra. É assim que os 🧪 desta página rodam o programa fora do contêiner |

> ⚠️ **Atenção: listas são combinadas item a item.** Uma lista vira várias chaves: `Stream:Game:Arguments:0`, `Stream:Game:Arguments:1`... Cada **índice** é uma chave separada. Se você definir `Stream__Game__Arguments__0=-insecure` no `.env`, só o **primeiro** argumento do arquivo da imagem é trocado; os outros 21 continuam lá. Não existe "substituir a lista inteira" por variável de ambiente. Para trocar uma lista inteira, monte outro arquivo JSON no lugar de `/etc/match-stream/appsettings.json` (é o que o teste do contêiner faz, em [`tests/container/docker-compose.yml`](../../tests/container/docker-compose.yml)).

## As classes de `Settings`, uma a uma

Todas seguem o mesmo molde: classe simples, propriedades com `init` e um valor padrão. Não usam `IOptions<T>`: são registradas como objetos comuns e recebidas direto no construtor.

Nas tabelas abaixo, **Padrão** é o valor no código; **Na imagem** é o valor de [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json), quando existe.

### `StreamSettings` — a raiz

```csharp
public class StreamSettings
{
    public HubSettings Hub { get; init; } = new();
    public MatchSettings Match { get; init; } = new();
    public GameSettings Game { get; init; } = new();
    public CaptureSettings Capture { get; init; } = new();
    public BroadcastSettings Broadcast { get; init; } = new();
}
```

Ela só existe durante o `Program.cs`. Nenhuma classe recebe `StreamSettings`; cada uma recebe um dos cinco pedaços.

### `HubSettings` — o site

| Chave | Padrão | Efeito | Quem usa |
|---|---|---|---|
| `Stream:Hub:Url` | vazio | Endereço do site (L4D2 PlayStats Hub) | `Program.cs`, no endereço base do `HttpClient` |
| `Stream:Hub:ServerPublicId` | vazio | Identificador público do servidor de jogo no site. É o final da URL consultada | `HubClient` |
| `Stream:Hub:PollInterval` | `00:00:10` | Tempo entre duas consultas ao site | `StreamDirector.TickAsync` |
| `Stream:Hub:Timeout` | `00:00:10` | Tempo máximo de espera por uma resposta do site | `Program.cs`, no `HttpClient` |

`Url` e `ServerPublicId` não têm padrão útil: sem eles o programa não tem o que vigiar. Vêm do `.env`. `Timeout` existe no código mas não aparece na tabela do README.

### `MatchSettings` — o que conta como partida

| Chave | Padrão | Efeito | Quem usa |
|---|---|---|---|
| `Stream:Match:MinimumPlayers` | `6` | Jogadores **humanos** (sobreviventes + infectados) para contar como partida | `MatchDetector` |
| `Stream:Match:StartAfter` | `00:00:30` | Tempo com jogadores suficientes antes de considerar que a partida começou | `MatchDetector` |
| `Stream:Match:StopAfter` | `00:05:00` | Tempo sem jogadores suficientes antes de considerar que a partida acabou | `MatchDetector` |

Explicação completa em [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md).

> 💡 **Truque de operação.** `Stream__Match__MinimumPlayers=99` é a "trava de segurança" usada na fase de preparação: como nenhum servidor chega a 99 jogadores, o programa nunca abre o jogo, mas o contêiner fica de pé para você entrar na Steam e instalar o jogo. Veja [Primeira configuração](../04-operacao/02-primeira-configuracao.md).

### `GameSettings` — como abrir e vigiar o jogo

| Chave | Padrão | Na imagem | Efeito | Quem usa |
|---|---|---|---|---|
| `Stream:Game:Executable` | vazio | `stream-game` | O programa que abre o jogo | `GameClient.Start` |
| `Stream:Game:Arguments` | lista vazia | `-novid -console -netconport {consolePort} ... +connect {address}` | Argumentos passados ao executável. Aceita [placeholders](#os-placeholders) | `GameClient.Start` |
| `Stream:Game:WorkingDirectory` | vazio | — | Pasta de trabalho do processo. Vazio = a pasta atual do programa | `GameClient.Start` |
| `Stream:Game:ProcessName` | vazio | `hl2_linux` | Nome do processo do jogo, para saber se está aberto e para fechá-lo | `GameClient.IsRunning`, `StopAsync` |
| `Stream:Game:ConsolePort` | `27999` | — | Porta TCP da console de rede do jogo. Substitui `{consolePort}` | `GameClient` |
| `Stream:Game:ConnectedCommands` | lista vazia | `hidepanel info`, `gameui_hide`, `net_graph 0`, `cl_showpos 0` | Comandos enviados quando o jogo entra no servidor | `StreamDirector.LiveAsync` |
| `Stream:Game:StartTimeout` | `00:03:00` | — | Tempo que o jogo tem para entrar no servidor na primeira vez. Estourou: fecha e abre de novo | `StreamDirector` |
| `Stream:Game:CheckInterval` | `00:00:15` | — | Tempo entre duas verificações do jogo e da captura | `StreamDirector` |
| `Stream:Game:JoinTimeout` | `00:01:30` | — | Durante a transmissão, tempo entre duas tentativas de entrar de novo no servidor | `StreamDirector` |

Detalhes em [Cliente do jogo](03-cliente-do-jogo.md) e [Diretor da sessão](07-diretor-da-sessao.md). `WorkingDirectory` existe no código mas não aparece na tabela do README.

### `CaptureSettings` — como capturar

| Chave | Padrão | Na imagem | Efeito | Quem usa |
|---|---|---|---|---|
| `Stream:Capture:FfmpegPath` | `ffmpeg` | — | O executável do `ffmpeg` (o mesmo para capturar e para publicar) | `CaptureEncoder`, `DelayedPublisher` |
| `Stream:Capture:InputArguments` | lista vazia | Som (`pulse`) e tela (`x11grab`) | Argumentos das **entradas** do `ffmpeg` | `CaptureEncoder.Start` |
| `Stream:Capture:EncoderArguments` | lista vazia | `h264_nvenc` + `aac` | Argumentos dos **codificadores** | `CaptureEncoder.Start` |
| `Stream:Capture:SegmentSeconds` | `2` | — | Duração de cada segmento | `CaptureEncoder.Start`; `DelayedPublisher` (ritmo de envio) |
| `Stream:Capture:Directory` | vazio | `/var/lib/match-stream/buffer` | Pasta dos segmentos que esperam o atraso | `SegmentDirectory` |

> ⚠️ **Atenção.** O intervalo entre quadros-chave em `EncoderArguments` precisa bater com `SegmentSeconds`. Na imagem: `-g 120` a 60 quadros por segundo = 2 segundos. Se mudar um, mude o outro. A razão está em [Captura](04-captura.md). `FfmpegPath` existe no código mas não aparece na tabela do README.

### `BroadcastSettings` — para onde o vídeo vai

| Chave | Padrão | Efeito | Quem usa |
|---|---|---|---|
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` cria a transmissão pela API. `Rtmp` envia para `RtmpUrl` | `Program.cs` |
| `Stream:Broadcast:Delay` | `00:01:00` | Quanto tempo depois o público vê a partida | `DelayedPublisher` (a fila), `StreamDirector` (prazo da drenagem) |
| `Stream:Broadcast:Title` | `{server} - {campaign} - {date}` | Título da transmissão. Aceita [placeholders](#os-placeholders) | `StreamDirector.Title()` |
| `Stream:Broadcast:RtmpUrl` | vazio | Para onde enviar quando `Kind` é `Rtmp` | `RtmpBroadcastService` |

> ⚠️ **Atenção.** O padrão de `Kind` é `Rtmp` e o de `RtmpUrl` é vazio. Um contêiner sem nenhuma das duas configurações captura normalmente e não tem para onde enviar. O modelo [`server.env.example`](../../deploy/server.env.example) já traz `Stream__Broadcast__Kind=YouTube`.

### `YouTubeSettings` — acesso ao canal

Fica dentro de `BroadcastSettings` (`Stream:Broadcast:YouTube:...`).

| Chave | Padrão | Efeito |
|---|---|---|
| `Stream:Broadcast:YouTube:ClientId` | vazio | Identificador do cliente OAuth (Google Cloud) |
| `Stream:Broadcast:YouTube:ClientSecret` | vazio | Segredo do cliente OAuth |
| `Stream:Broadcast:YouTube:RefreshToken` | vazio | O token de longa duração que dá acesso ao canal |
| `Stream:Broadcast:YouTube:StreamTitle` | `l4d2-match-stream` | Nome da **chave de transmissão** deste contêiner no canal. O programa acha a chave com esse nome ou a cria. Cada contêiner que divide um canal precisa do seu |
| `Stream:Broadcast:YouTube:Privacy` | `Public` | `Public`, `Unlisted` ou `Private` |

Os três primeiros são segredos: só no `.env`, que fica fora do git. Nunca cole o valor real em documentação, print ou log; use `<...>`. Detalhes em [Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md).

### O modelo de `.env`

O arquivo [`deploy/server.env.example`](../../deploy/server.env.example), com os segredos em branco:

```ini
TZ=America/Sao_Paulo
VNC_PASSWORD=

Stream__Hub__Url=https://l4d2.com.br
Stream__Hub__ServerPublicId=servidor-1

Stream__Broadcast__Kind=YouTube
Stream__Broadcast__Delay=00:01:00
Stream__Broadcast__Title={server} - {campaign} - {date}
Stream__Broadcast__YouTube__ClientId=
Stream__Broadcast__YouTube__ClientSecret=
Stream__Broadcast__YouTube__RefreshToken=
Stream__Broadcast__YouTube__StreamTitle=servidor-1
Stream__Broadcast__YouTube__Privacy=Public
```

`TZ` e `VNC_PASSWORD` não começam com `Stream__`: não são lidas pelo `Bind`. `VNC_PASSWORD` é do `entrypoint.sh` ([Imagem e scripts](08-imagem-e-scripts.md)). `TZ` é do sistema, mas **afeta o programa**: é ela que define o fuso da data que entra no título (`{date}`).

## Os placeholders

São textos entre chaves que o programa troca por um valor na hora de usar. Existem cinco, em dois lugares:

| Placeholder | Onde vale | Trocado por | Quem troca |
|---|---|---|---|
| `{address}` | `Stream:Game:Arguments` | Endereço do servidor de jogo (`ip:porta`), como veio do site | `GameClient.Start` |
| `{consolePort}` | `Stream:Game:Arguments` | `Stream:Game:ConsolePort` | `GameClient.Start` |
| `{server}` | `Stream:Broadcast:Title` | Nome do servidor, como veio do site | `StreamDirector.Title()` |
| `{campaign}` | `Stream:Broadcast:Title` | Campanha em jogo quando a partida foi detectada | `StreamDirector.Title()` |
| `{date}` | `Stream:Broadcast:Title` | Data e hora locais, no formato `yyyy-MM-dd HH:mm` | `StreamDirector.Title()` |

Os nomes estão em `AppConsts` (`AddressPlaceholder`, `ServerPlaceholder`...). Um placeholder usado no lugar errado (`{server}` nos argumentos do jogo, por exemplo) não é trocado: chega ao destino como texto literal.

## O que **não** é configuração

Alguns números governam o programa mas não podem ser mudados sem recompilar. Ficam em `AppConsts`:

| Constante | Valor | Para quê | Página |
|---|---|---|---|
| `TickInterval` | 1 s | Pausa entre duas chamadas ao diretor | esta |
| `DrainGrace` | 2 min | Folga, além do atraso, para a fila esvaziar no fim | [07](07-diretor-da-sessao.md) |
| `ConsoleStatusListen` | 2 s | Tempo ouvindo a resposta do `status` | [03](03-cliente-do-jogo.md) |
| `ConsoleCommandListen` | 500 ms | Tempo ouvindo depois de enviar comandos | [03](03-cliente-do-jogo.md) |
| `GameQuitTimeout` | 10 s | Espera pelo `quit` antes de matar o jogo | [03](03-cliente-do-jogo.md) |
| `CaptureStallTimeout` | 15 s | Sem segmento novo por esse tempo = captura travada | [04](04-captura.md) |
| `FfmpegExitTimeout` | 10 s | Espera o `ffmpeg` sair antes de matá-lo | [04](04-captura.md), [05](05-atraso-e-publicacao.md) |
| `PublisherScanInterval` | 250 ms | Pausa do publicador quando não há nada a enviar | [05](05-atraso-e-publicacao.md) |
| `PublisherRetryInterval` | 2 s | Espera antes de reabrir o fluxo que caiu | [05](05-atraso-e-publicacao.md) |

## O registro de serviços, visto de perto

| Registro | Tempo de vida | Observação |
|---|---|---|
| `settings.Hub`, `.Match`, `.Game`, `.Capture`, `.Broadcast` | Singleton (o objeto já criado) | `YouTubeSettings` não é registrada: quem precisa dela recebe `BroadcastSettings` e lê `settings.YouTube` |
| `TimeProvider.System` | Singleton | |
| `IHubClient` → `HubClient` | Transitório (padrão do `AddHttpClient`) | Na prática só é criado **uma vez**: quem o pede é o `StreamDirector`, que é singleton |
| `IBroadcastService` → `YouTubeBroadcastService` | Transitório (idem) | Só se `Kind` for `YouTube`. Sem `Timeout` configurado: vale o padrão do `HttpClient`, 100 s |
| `IBroadcastService` → `RtmpBroadcastService` | Singleton | Só se `Kind` não for `YouTube` |
| `MatchDetector`, `SegmentDirectory`, `IGameClient`, `ICaptureEncoder`, `IStreamPublisher`, `StreamDirector` | Singleton | Guardam estado (o processo do `ffmpeg`, o estado da sessão, o contador de execuções da captura) |
| `StreamWorker` | Serviço hospedado | Criado quando o host sobe |

Dois detalhes:

- **`SegmentDirectory` é singleton de propósito.** `CaptureEncoder` e `DelayedPublisher` precisam do **mesmo** objeto: ele guarda o número da execução da captura, que entra no nome dos arquivos ([Captura](04-captura.md)).
- **Os serviços são criados na subida do host.** Ao criar o `StreamWorker`, o contêiner de injeção cria o `StreamDirector` e, em cascata, tudo de que ele depende. Por isso um erro de configuração que impeça criar o `HttpClient` aparece **na partida**, e não na primeira partida de jogo (veja o segundo 🧪).

## `StreamWorker`: o metrônomo

Arquivo: [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs)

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
            catch (Exception exception) when (exception is not OperationCanceledException)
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

| Trecho | O que faz | Detalhe que importa |
|---|---|---|
| `: BackgroundService` | Classe base do .NET para um serviço que roda enquanto o host vive | O host chama `ExecuteAsync` ao subir e `StopAsync` ao descer |
| `while (!stoppingToken.IsCancellationRequested)` | O laço principal | `stoppingToken` é cancelado quando o processo recebe o sinal de parar (`docker stop`, Ctrl+C) |
| `await director.TickAsync(stoppingToken)` | **Um passo** da máquina de estados | Todo o trabalho do programa acontece dentro dessa chamada. Veja [Diretor da sessão](07-diretor-da-sessao.md) |
| `catch (...) when (exception is not OperationCanceledException)` | Qualquer erro num passo vira uma linha de log, e o laço continua | O filtro deixa passar o cancelamento, que é como o laço termina na parada |
| `Task.Delay(AppConsts.TickInterval, time, stoppingToken)` | Espera 1 segundo | A pausa é contada **depois** que o passo termina: um passo que leva 2 s faz o ciclo durar 3 s. Os passos nunca se sobrepõem |
| `base.StopAsync` e depois `director.StopAsync` | Primeiro para o laço, depois manda o diretor fechar tudo | A ordem garante que nenhum `TickAsync` esteja rodando enquanto o diretor fecha jogo, captura e transmissão |

> 💡 **Analogia.** O `try/catch` é o disjuntor de uma casa: um curto num cômodo (um erro num passo) desarma só aquele circuito, e um segundo depois a luz volta. A analogia deixa de valer num ponto: o disjuntor não conserta nada. Se a causa do erro continuar (o `ffmpeg` não existe, por exemplo), o mesmo erro vai para o log a cada tentativa.

> ⚠️ **Atenção.** Há um tipo de erro que o filtro **não** segura: `OperationCanceledException` que não veio da parada do programa. Um tempo limite de HTTP no `HttpClient` é exatamente isso (`TaskCanceledException`). O `HubClient` trata o seu ([página 02](02-hub-e-deteccao-de-partida.md)). O `YouTubeBroadcastService` não trata: se o YouTube demorar mais de 100 s para responder, a exceção atravessa o `StreamDirector` e o `StreamWorker` e encerra o `ExecuteAsync`. O host do .NET, por padrão, reage a isso **parando o programa**. Essa reação foi reproduzida em 2026-12-23 num programa de teste à parte, com o mesmo filtro de `catch` e um tempo limite de HTTP: o host registrou `BackgroundService failed` e `the IHost instance is stopping`. No programa real, contra o YouTube, o caso **não foi testado**. No contêiner, o `restart: unless-stopped` do Compose subiria o programa de novo. Está anotado em [Pontos de atenção](../06-pontos-de-atencao.md).

## 🧪 Experimente

Os dois experimentos rodam fora do contêiner, na raiz do repositório, e não abrem jogo nenhum (o site consultado não existe).

**1. Ver o laço e a consulta ao site falhando.**

```bash
dotnet run --project src/L4D2MatchStream -- --Stream:Hub:Url=http://127.0.0.1:9 --Stream:Hub:ServerPublicId=teste
```

Saída real (2026-12-23, Windows; caminho da pasta trocado por `<...>`):

```text
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Application started. Press Ctrl+C to shut down.
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Hosting environment: Production
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Content root path: <...>
2026-12-23 23:31:59 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
2026-12-23 23:32:09 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
```

Repare: os dois avisos estão a **10 segundos** um do outro (`PollInterval`), não a 1 segundo. O laço roda a cada segundo, mas o diretor só consulta o site quando o intervalo vence. Acrescente `--Stream:Hub:PollInterval=00:00:03` e veja os avisos se aproximarem. Pare com Ctrl+C.

**2. Ver um erro de configuração aparecer na partida.**

```bash
dotnet run --project src/L4D2MatchStream
```

Sem `Stream:Hub:Url`, a linha (9) do `Program.cs` tenta criar uma `Uri` a partir de `"/"`. Saída real (2026-12-23, Windows), resumida:

```text
fail: Microsoft.Extensions.Hosting.Internal.Host[11] Hosting failed to start System.UriFormatException: Invalid URI: The format of the URI could not be determined.
   at Program.<>c__DisplayClass0_0.<<Main>$>b__0(HttpClient client) in <...>\Program.cs:line 36
```

O programa cai antes de consultar qualquer coisa. No Linux (dentro do contêiner) o mesmo caso **não foi testado**.

## Por que foi feito assim

A ficha de fatos do projeto não registra alternativas avaliadas para esta parte. O que dá para afirmar é o que cada escolha visível no código traz:

| Escolha | O que ela traz | O preço |
|---|---|---|
| Arquivo da imagem para `Game` e `Capture`, `.env` para o resto | A linha de comando do jogo e do `ffmpeg` (dezenas de argumentos, iguais em todos os contêineres) fica versionada junto com a imagem. O `.env` fica curto e só tem o que muda por servidor | Para mexer num argumento do jogo sem reconstruir a imagem é preciso montar outro arquivo JSON, por causa da [regra das listas](#a-ordem-importa-quem-vence-quem) |
| Variáveis de ambiente lidas de novo depois do arquivo | O operador sempre consegue sobrepor um valor simples sem tocar na imagem | A linha de comando perde para o arquivo |
| Objetos de configuração simples, sem `IOptions<T>` | Construtores diretos: `new MatchDetector(new MatchSettings { ... })` nos testes, sem embrulho | Não há recarga de configuração em tempo de execução nem validação automática |
| A implementação de `IBroadcastService` escolhida no `Program.cs` | O resto do código não tem `if (Kind == ...)` | Trocar de `Rtmp` para `YouTube` exige reiniciar |
| Tudo singleton | Combina com a realidade: um contêiner = um servidor de jogo = uma sessão por vez | Dois servidores exigem dois contêineres |
| `try/catch` por passo no `StreamWorker` | Um erro passageiro (o YouTube recusou uma chamada) não derruba o programa | Um erro permanente se repete no log até alguém olhar |

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| Eu mudar o `.env` com o contêiner rodando? | Nada muda. A configuração é lida uma vez. Recrie o contêiner (`docker compose up -d servidor-1`) |
| Eu escrever `Stream__Match__MinimumPlayers=seis`? | O `Bind` lança uma exceção de conversão e o programa não inicia |
| Eu escrever o nome de uma chave errado (`Stream__Match__MinPlayers=4`)? | Nada acusa o erro. A chave desconhecida é ignorada e `MinimumPlayers` fica com o padrão, `6`. Confira o comportamento, não só o arquivo |
| Eu esquecer `Stream__Hub__ServerPublicId`? | O programa sobe e consulta `api/v1/servers/` sem identificador. O que o site responde a isso não foi testado; qualquer resposta que não seja o estado de um servidor vira `null`, e nunca há partida |
| `Stream:Game:Executable` estiver vazio (rodando sem o arquivo da imagem)? | O programa sobe e funciona até a primeira partida. Aí `Process.Start` lança uma exceção, o `StreamWorker` registra o erro e tenta de novo a cada segundo (leitura do código, não testado) |
| O arquivo do `--SettingsFile` não existir? | `AddJsonFile(..., false)` lança `FileNotFoundException` e o programa não inicia |
| Um passo do diretor demorar 30 s (uma chamada lenta ao YouTube)? | O laço espera. Nada roda em paralelo: nem consulta ao site, nem verificação do jogo. A exceção é o publicador, que tem a sua própria tarefa ([página 05](05-atraso-e-publicacao.md)) |
| O contêiner receber `docker stop` no meio de uma transmissão? | O host cancela o laço e chama `director.StopAsync`: para a captura, fecha o jogo, para o publicador (**sem** esperar a fila esvaziar) e encerra a transmissão. Cada uma dessas etapas pode levar até 10 s, e o Docker, por padrão, mata o contêiner 10 s depois do pedido; o Compose do projeto não define `stop_grace_period`. Se o processo for morto antes do fim, a transmissão do YouTube fica sem o pedido de encerramento. Não testado |

## Testes do módulo

Não há teste unitário para `Program.cs`, para as classes de `Settings` nem para o `StreamWorker`. O que os exercita:

| O quê | Como é exercitado |
|---|---|
| As classes de `Settings` | Indiretamente, em todos os testes: cada um monta os objetos à mão. [`DirectorScenario`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs) cria `HubSettings`, `MatchSettings`, `GameSettings` e `BroadcastSettings`; `MatchDetectorTests` cria `MatchSettings` com os padrões de produção (6 jogadores, 30 s, 5 min) |
| A leitura de `--SettingsFile` + JSON + conversão de tipos | No teste do contêiner ([`tests/container/`](../../tests/container/)), que monta um `appsettings.json` próprio com `PollInterval`, `StartAfter`, `Kind`, listas de argumentos |
| As variáveis `Stream__...` | No teste ponta a ponta na máquina real ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |
| O laço do `StreamWorker` | Nos dois testes acima e nos 🧪 desta página. A lógica que ele chama (`TickAsync`) tem 19 testes ([página 07](07-diretor-da-sessao.md)) |

Os testes do diretor **não** usam o `StreamWorker`: o `DirectorScenario.RunAsync` faz o papel dele, chamando `TickAsync` e avançando o relógio de mentira de 1 em 1 segundo.

## ✅ Autoavaliação

1. A imagem define `Stream:Game:ProcessName` como `hl2_linux`. Você quer outro valor num contêiner. Onde coloca, e por que funciona?
   <details><summary>Resposta</summary>No <code>.env</code> do servidor: <code>Stream__Game__ProcessName=...</code>. Funciona porque o <code>Program.cs</code> acrescenta as variáveis de ambiente <strong>depois</strong> do arquivo do <code>--SettingsFile</code>, e a fonte acrescentada por último vence.</details>
2. Por que `Stream__Game__Arguments__0=-insecure` não substitui a lista de argumentos do jogo?
   <details><summary>Resposta</summary>Porque cada item da lista é uma chave separada (<code>Stream:Game:Arguments:0</code>, <code>:1</code>...). A variável troca só o índice 0; os outros itens do arquivo da imagem continuam valendo.</details>
3. O `.env` tem `TZ=America/Sao_Paulo`. Isso muda algo no programa?
   <details><summary>Resposta</summary>Sim, uma coisa: a data do título da transmissão. O <code>{date}</code> é a hora <strong>local</strong> (<code>time.GetLocalNow()</code>), e o fuso local vem de <code>TZ</code>.</details>
4. Um passo do diretor lança `HttpRequestException`. O programa cai?
   <details><summary>Resposta</summary>Não. O <code>catch</code> do <code>StreamWorker</code> registra o erro (<code>The broadcast step failed and will be tried again.</code>), espera 1 segundo e chama <code>TickAsync</code> de novo.</details>
5. Quantos objetos `StreamDirector` existem num contêiner? E quantos contêineres são necessários para dois servidores de jogo?
   <details><summary>Resposta</summary>Um <code>StreamDirector</code> (singleton). Dois servidores exigem dois contêineres, cada um com a sua configuração (e a sua conta Steam).</details>
6. Onde é decidido se o programa fala com a API do YouTube ou só envia para um endereço RTMP?
   <details><summary>Resposta</summary>No <code>Program.cs</code>, pelo valor de <code>Stream:Broadcast:Kind</code>, uma única vez, na partida. Ele registra <code>YouTubeBroadcastService</code> ou <code>RtmpBroadcastService</code> como <code>IBroadcastService</code>.</details>
