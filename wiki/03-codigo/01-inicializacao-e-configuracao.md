# Inicialização e configuração

[← O código, peça por peça](README.md) · [Início](../README.md) · Próximo: [Hub e detecção de partida →](02-hub-e-deteccao-de-partida.md)

Arquivos: [`Program.cs`](../../src/L4D2MatchStream/Program.cs) · [`Settings/`](../../src/L4D2MatchStream/Settings/) · [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) · [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o `Program.cs` junta a configuração **da máquina** de três lugares (padrões do código, um arquivo JSON da imagem e variáveis de ambiente), entrega cada pedaço dela à classe que precisa e liga um laço que chama o diretor **uma vez por segundo**; o que diz **como** o servidor é transmitido (título, jogadores, tempos, atraso, privacidade, qualidade do vídeo) não está aqui: vem do site, no plano de transmissão.

## Para que serve

Esta é a parte do programa que roda **uma vez**, antes de qualquer transmissão. Ela responde a três perguntas:

1. **De onde vêm os valores?** (Com que site falar e com que chave, como abrir o jogo, como capturar, para onde mandar o vídeo.)
2. **Quem recebe o quê?** (Qual classe é criada, com quais dependências.)
3. **O que mantém o programa vivo?** (O `StreamWorker` e o seu laço.)

> 💡 **Analogia.** É a montagem de um palco antes do show: ler o roteiro (configuração), colocar cada instrumento no lugar (registro de serviços) e ligar o metrônomo (o laço de 1 segundo). Depois disso, o `Program.cs` não toca em mais nada. A analogia deixa de valer num ponto: aqui o "roteiro" é lido uma única vez. Mudar uma variável de ambiente com o programa rodando não tem efeito; é preciso reiniciar o contêiner.

> ⚠️ **Mudou em 2026-12-24: duas configurações, em dois lugares.** Até então, tudo vinha do `.env`: o servidor vigiado, o mínimo de jogadores, o atraso, o título e as três chaves do YouTube. Agora o programa tem **duas** fontes, e elas se comportam de jeitos diferentes:
>
> | | Configuração da máquina (esta página) | Plano de transmissão ([página 02](02-hub-e-deteccao-de-partida.md)) |
> |---|---|---|
> | O que é | Como falar com o site, como abrir o jogo, como capturar, para onde enviar | Como **este servidor de jogo** é transmitido: ligado ou desligado, título, quem pode assistir, jogadores, tempos, atraso e, desde o fim do dia, a qualidade do vídeo (tamanho, quadros por segundo, taxa de bits) |
> | Onde se define | `.env`, arquivo da imagem, padrões do código | No site, na aba **Transmissão** do servidor de jogo, na administração |
> | Quando é lida | Uma vez, na partida do programa | Na partida e de novo a cada minuto (`Stream:Hub:SettingsInterval`) |
> | Mudar pede reinício? | Sim | Não |
>
> As chaves do YouTube saíram da máquina de vez: ficam no site, e o programa recebe dele só um token de acesso de curta duração ([página 06](06-transmissoes-youtube-e-rtmp.md)). O porquê: o dono do projeto prefere configurar pela interface do site e pelo banco de dados, como todo o resto, em vez de arquivos `.env`; e o *refresh token* fica num lugar só, criptografado no site, enquanto a máquina que roda a Steam e o jogo guarda apenas uma chave que lê o plano e pede um token de uma hora. Foi publicado no fim de 2026-12-24: o site foi para produção com a versão v0.10.92, e o contêiner da máquina roda a imagem publicada. A qualidade do vídeo no site veio depois, no mesmo dia, e também foi publicada (site v0.10.93). Na noite do mesmo dia o dono do projeto digitou as chaves do YouTube no site e a chave de transmissão na máquina; a versão do site em produção é a v0.10.96 (de 2026-12-25; ela trouxe os endereços `/youtube` e `/yt`, que levam ao canal salvo nas configurações).

## `Program.cs` completo

São 87 linhas, com as 12 de `using` do começo, que o trecho abaixo deixa de fora; sem classe e sem `Main` (instruções de nível superior). As linhas do passo 12b e a quinta do passo 7 são de 2026-12-25 e foram publicadas na noite desse dia ([Addons e fontes](13-addons-e-fontes.md)). As quatro linhas com `Hud` são de 2026-12-30 ([A HUD da transmissão](14-hud-da-transmissao.md)):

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

// The broadcast key goes to the site with the requests for the plan, for the access to YouTube and about the video on the air, so the address has to hide it on the way.
if (!settings.Hub.ProtectsTheKey() && !settings.Hub.AllowHttp)              // (6b)
    throw new InvalidOperationException("Stream:Hub:Url must be an https address. Stream:Hub:AllowHttp accepts another one, for tests.");

builder.Services.AddSingleton(settings.Hub);                                // (7)
builder.Services.AddSingleton(settings.Game);
builder.Services.AddSingleton(settings.Capture);
builder.Services.AddSingleton(settings.Broadcast);
builder.Services.AddSingleton(settings.Addons);
builder.Services.AddSingleton(settings.Hud);
builder.Services.AddSingleton(TimeProvider.System);                         // (8)

builder.Services.AddHttpClient<IHubClient, HubClient>(client =>             // (9)
{
    client.BaseAddress = new Uri(settings.Hub.Site + AppConsts.UrlSeparator);
    client.Timeout = settings.Hub.Timeout;
    client.MaxResponseContentBufferSize = AppConsts.HubResponseMaxBytes;
});

if (settings.Broadcast.Kind == BroadcastKind.YouTube)                       // (10)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>(client =>
    {
        client.Timeout = AppConsts.YouTubeTimeout;
        client.MaxResponseContentBufferSize = AppConsts.YouTubeResponseMaxBytes;
    });
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();

builder.Services.AddSingleton<MatchDetector>();                             // (11)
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
builder.Services.AddHostedService<StreamWorker>();                          // (12)
builder.Services.AddHostedService<HudWorker>();

// The limit holds the answer of Steam about the items. The download of an addon is not kept in memory: its limit is the size Steam gave for it.
builder.Services.AddHttpClient<WorkshopInstaller>(client =>                 // (12b)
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

host.Run();                                                                 // (13)
```

### Linha a linha

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `Host.CreateApplicationBuilder(args)` | Cria o **host genérico** do .NET: configuração, log, injeção de dependência e ciclo de vida | Já vem com fontes de configuração padrão. As que importam aqui, nesta ordem: `appsettings.json` da pasta do programa, variáveis de ambiente e linha de comando |
| 2 | `builder.Configuration["SettingsFile"]` | Procura a chave `SettingsFile` no que já foi lido | Na imagem ela vem da linha de comando: `--SettingsFile=/etc/match-stream/appsettings.json` (está no [`entrypoint.sh`](../../deploy/docker/entrypoint.sh)) |
| 3 | `AddJsonFile(settingsFile, false)` | Acrescenta esse arquivo como mais uma fonte | O `false` é `optional: false`: se o arquivo não existir, o programa nem inicia |
| 4 | `AddEnvironmentVariables()` | Acrescenta as variáveis de ambiente **de novo**, depois do arquivo | É o que faz a variável de ambiente **vencer** o arquivo. Veja [a ordem importa](#a-ordem-importa-quem-vence-quem) |
| 5 | `new StreamSettings()` | Cria o objeto raiz, já com todos os padrões do código | Cada propriedade tem o seu valor inicial (`= 27999`, `= TimeSpan.FromSeconds(10)`...) |
| 6 | `section.Bind(settings)` | Copia a seção `Stream` da configuração para o objeto | Só sobrescreve o que a configuração traz; o resto fica com o padrão |
| 6b | `if (!settings.Hub.ProtectsTheKey() && !settings.Hub.AllowHttp) throw ...` | **Recusa-se a iniciar** se o endereço do site não protege a chave de transmissão e ninguém ligou a exceção para testes | De 2026-12-24. Antes de registrar qualquer serviço. As duas perguntas ficam nesta linha: a regra (`ProtectsTheKey()`) e a exceção (`AllowHttp`). Veja [O endereço do site tem de ser https](#o-endereço-do-site-tem-de-ser-https) |
| 7 | `AddSingleton(settings.Hub)` ... | Registra **cada pedaço** como um objeto único | Uma classe pede só o pedaço que usa: `RtmpBroadcastService(BroadcastSettings settings)`. São seis pedaços (o quinto, `settings.Addons`, é de 2026-12-25; o sexto, `settings.Hud`, de 2026-12-30); `MatchSettings` deixou de existir em 2026-12-24, quando o que ela guardava foi para o plano |
| 8 | `AddSingleton(TimeProvider.System)` | O relógio de verdade | Nos testes, as classes recebem um `FakeTimeProvider` no lugar |
| 9 | `AddHttpClient<IHubClient, HubClient>(...)` | Registra o `HubClient` com um `HttpClient` próprio | O endereço base sempre termina em `/`, para que os caminhos relativos (`api/broadcast/settings`, `api/v1/servers/...`) sejam **acrescentados** e não substituam o caminho do site. `settings.Hub.Site` é o endereço sem a barra final (uma propriedade de `HubSettings` desde 2026-12-24; antes a linha fazia o `TrimEnd('/')` ela mesma) e `AppConsts.UrlSeparator` é a `/`. `MaxResponseContentBufferSize` limita a resposta do site a 1 MB ([página 02](02-hub-e-deteccao-de-partida.md#o-tamanho-máximo-da-resposta)) |
| 10 | `if (settings.Broadcast.Kind == ...)` | Escolhe **uma** implementação de `IBroadcastService` | A decisão é tomada aqui, na partida do programa. Nenhuma outra classe sabe qual das duas está em uso. O `HttpClient` do YouTube tem tempo limite de 30 s (`AppConsts.YouTubeTimeout`, de 2026-12-24; antes, os 100 s padrão) e, como o do site, um tamanho máximo de resposta: 1 MB (`AppConsts.YouTubeResponseMaxBytes`). Uma resposta maior falha como um pedido recusado (`HttpRequestException`) |
| 11 | `AddSingleton<...>` | Um objeto de cada para o processo inteiro | Faz sentido: existe **uma** sessão de transmissão por contêiner. `BroadcastWriter` e `BroadcastJournal`, que escrevem o título e a descrição, entraram em 2026-12-24 ([página 12](12-titulo-e-descricao-da-transmissao.md)). `BroadcastAnnouncer`, que diz ao site qual vídeo está no ar, é da noite de 2026-12-25 ([página 06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)). `HudPainter` e `BroadcastHud`, que desenham a HUD da transmissão, são de 2026-12-30 ([página 14](14-hud-da-transmissao.md)) |
| 12 | `AddHostedService<StreamWorker>()` | Diz ao host: "inicie este serviço quando subir e pare quando descer" | Até 2026-12-25 era o único serviço em segundo plano registrado; o passo 12b registra o segundo. A linha logo abaixo dele, `AddHostedService<HudWorker>()`, é de 2026-12-30 e registra o terceiro: o que manda redesenhar a HUD dez vezes por segundo |
| 12b | `AddHttpClient<WorkshopInstaller>(...)`, `AddHttpClient<FontInstaller>(...)`, `AddSingleton<ChatFontInstaller>()`, `AddHostedService<AddonWorker>()` | Registra os dois instaladores que baixam, cada um com o seu `HttpClient` (30 s de limite, e um tamanho máximo de resposta: 8 MB para o que a Steam responde sobre os itens, 64 MB para um arquivo de fontes; o download de um addon não fica na memória, e o limite dele é o tamanho que a Steam informou), o que monta o addon da fonte do chat (2026-12-27, sem rede) e o **segundo** serviço em segundo plano, que os chama | De 2026-12-25. O `AddonWorker` roda ao lado do `StreamWorker` e só instala com o jogo fechado ([Addons e fontes](13-addons-e-fontes.md#addonworker-quando-conferir)) |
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
| Padrões do código | [`Settings/*.cs`](../../src/L4D2MatchStream/Settings/) | Intervalos de consulta ao site, tempos do jogo, porta de console | O programador |
| Arquivo da imagem | [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json), copiado para `/etc/match-stream/appsettings.json` | Como abrir o jogo e como capturar: `Game` e `Capture`. Desde 2026-12-25, também as duas pastas de `Addons` | O programador (vale para todos os contêineres) |
| Arquivo `.env` do servidor | `deploy/servidor-1.env` (modelo: [`server.env.example`](../../deploy/server.env.example)) | O endereço do site, a **chave de transmissão** do servidor (um segredo) e o tipo de destino | O operador. Fica **fora do git** |
| Segundo arquivo do servidor (2026-12-25) | `deploy/servidor-1.settings.env` (modelo: [`server.settings.env.example`](../../deploy/server.settings.env.example)). Pode não existir | O que não é segredo: os addons, as fontes e os comandos da HUD | O operador. Sem segredo: quem roda os contêineres pode manter esse arquivo sob controle de versão, num repositório privado |

O `.env` não é lido pelo programa. Quem o lê é o Docker Compose (`env_file: servidor-1.env`), que transforma cada linha numa **variável de ambiente** do contêiner. O programa só enxerga variáveis de ambiente.

Há uma quarta "camada" que **não** passa por aqui: o plano de transmissão, que o diretor lê do site com a chave. Ele não é configuração do .NET (não passa pelo `Bind`, não tem padrão no código do programa); é um objeto que chega por HTTP e é trocado a cada minuto.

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
| `string` | Qualquer | `Stream__Hub__Url=https://example.com` |
| `int` | Número inteiro | `Stream__Game__ConsolePort=27999` |
| `TimeSpan` | `hh:mm:ss` | `Stream__Hub__PollInterval=00:00:10` |
| Enum (`BroadcastKind`) | O **nome** do valor | `Stream__Broadcast__Kind=YouTube` |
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

> ⚠️ **Atenção: listas são combinadas item a item.** Uma lista vira várias chaves: `Stream:Game:Arguments:0`, `Stream:Game:Arguments:1`... Cada **índice** é uma chave separada. Se você definir `Stream__Game__Arguments__0=-insecure` no `.env`, só o **primeiro** argumento do arquivo da imagem é trocado; os outros 27 continuam lá. Não existe "substituir a lista inteira" por variável de ambiente. Para trocar uma lista inteira, monte outro arquivo JSON no lugar de `/etc/match-stream/appsettings.json` (é o que o teste do contêiner faz, em [`tests/container/docker-compose.yml`](../../tests/container/docker-compose.yml)).

## As classes de `Settings`, uma a uma

Todas seguem o mesmo molde: classe simples, propriedades com `init` e um valor padrão. Não usam `IOptions<T>`: são registradas como objetos comuns e recebidas direto no construtor.

Nas tabelas abaixo, **Padrão** é o valor no código; **Na imagem** é o valor de [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json), quando existe.

### `StreamSettings` — a raiz

```csharp
public class StreamSettings
{
    public HubSettings Hub { get; init; } = new();
    public GameSettings Game { get; init; } = new();
    public CaptureSettings Capture { get; init; } = new();
    public BroadcastSettings Broadcast { get; init; } = new();
    public AddonSettings Addons { get; init; } = new();
    public HudSettings Hud { get; init; } = new();
}
```

Ela só existe durante o `Program.cs`. Nenhuma classe recebe `StreamSettings`; cada uma recebe só os pedaços que usa, dos seis.

### `HubSettings` — o site

| Chave | Padrão | Efeito | Quem usa |
|---|---|---|---|
| `Stream:Hub:Url` | vazio | Endereço do site (L4D2 PlayStats Hub). Tem de ser `https`, ou desta própria máquina; senão o programa não inicia | `Program.cs`, na conferência da partida e no endereço base do `HttpClient`; `BroadcastWriter`, nos endereços da descrição |
| `Stream:Hub:Key` | vazio | A **chave de transmissão** do servidor de jogo, gerada no site: `<id público do servidor>:<segredo>`. Diz ao site qual servidor este contêiner transmite | `HubClient`, no cabeçalho `Authorization` de duas chamadas |
| `Stream:Hub:AllowHttp` | `false` | `true` deixa o programa iniciar com um endereço `http` que não é desta máquina. Só para testes: a chave de transmissão viaja em texto claro. De 2026-12-24 | `Program.cs`, na conferência da partida, ao lado de `HubSettings.ProtectsTheKey()` |
| `Stream:Hub:PollInterval` | `00:00:10` | Tempo entre duas consultas ao site ("como está o servidor agora?") | `StreamDirector.TickAsync` |
| `Stream:Hub:SettingsInterval` | `00:01:00` | Tempo entre duas leituras do **plano de transmissão** | `StreamDirector.TickAsync` |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Tempo entre duas leituras das **partidas** do servidor, de onde saem o placar e a descrição da transmissão | `BroadcastJournal` |
| `Stream:Hub:Timeout` | `00:00:10` | Tempo máximo de espera por uma resposta do site | `Program.cs`, no `HttpClient` |

`Url` e `Key` não têm padrão útil: sem eles o programa não tem o que vigiar. Vêm do `.env`. `Timeout` existe no código mas não aparece na tabela do README.

A classe tem, além das propriedades que a configuração preenche, uma propriedade calculada e, abaixo de todas as propriedades, um método:

```csharp
public bool AllowHttp { get; init; }

public string Site => Url.TrimEnd(AppConsts.UrlSeparator);

// ... PollInterval, SettingsInterval, MatchesInterval, Timeout ...

public bool ProtectsTheKey()
{
    if (!Uri.TryCreate(Site, UriKind.Absolute, out var site))
        return false;

    return site.Scheme == Uri.UriSchemeHttps || (site.Scheme == Uri.UriSchemeHttp && site.IsLoopback);
}
```

| Membro | O que é | Quem usa |
|---|---|---|
| `Site` | O endereço do site **sem a barra final**. `https://stats.example.com/` e `https://stats.example.com` dão o mesmo valor | `Program.cs` (o endereço base do `HttpClient`) e `BroadcastWriter` (os endereços da descrição). Até 2026-12-24 cada um tirava a barra por conta própria |
| `ProtectsTheKey()` | "Este endereço esconde a chave de transmissão no caminho?" Só olha o endereço: `true` para `https`, e para `http` quando o endereço é desta própria máquina. Não olha `AllowHttp` | `Program.cs`, uma vez, na partida |
| `AllowHttp` | A exceção para testes: "inicie mesmo com um endereço que não esconde a chave" | `Program.cs`, na mesma linha, ao lado da regra |

#### O endereço do site tem de ser https

Desde 2026-12-24 o programa **não inicia** se o endereço do site não protege a chave de transmissão. A chave vai no cabeçalho `Authorization` de duas chamadas (ler o plano, a cada minuto, e pedir o acesso ao YouTube) e, desde a noite de 2026-12-25, de mais duas (dizer ao site qual vídeo está no ar, e que a transmissão acabou); por `http`, qualquer ponto do caminho a lê. O caso que a regra evita é um erro de digitação: `http://` no lugar de `https://` no `.env` enviava a chave em texto claro, e nada avisava.

A decisão tem duas metades, e desde a segunda revisão do mesmo dia cada uma mora num lugar. **A regra** é o método `ProtectsTheKey()`, que só olha o endereço. **A exceção** é `Stream:Hub:AllowHttp`, que o `Program.cs` lê ao lado da regra: `if (!settings.Hub.ProtectsTheKey() && !settings.Hub.AllowHttp)`.

| `Stream:Hub:Url` | `ProtectsTheKey()` | A conferência deixa iniciar com `AllowHttp` em `false` (o padrão)? | E com `AllowHttp` em `true`? | Por quê |
|---|---|---|---|---|
| `https://stats.example.com` | `true` | Sim | Sim | `https` |
| `https://stats.example.com/` | `true` | Sim | Sim | `https`; a barra do fim não conta |
| `http://stats.example.com` | `false` | **Não** | Sim | `http` para outra máquina. Com `AllowHttp`, alguém disse, por escrito, que é um teste |
| `http://localhost:5211` | `true` | Sim | Sim | `http` e `IsLoopback`: o endereço é desta própria máquina, e o pedido não sai dela |
| `http://127.0.0.1:5211` | `true` | Sim | Sim | Idem |
| `ftp://localhost` | `false` | **Não** | Sim, mas o endereço não serve | É desta máquina, mas não é `http` nem `https`: o programa não fala esse esquema. Era o caso que, antes da segunda revisão, iniciava só para falhar a cada pedido |
| `stats.example.com` (sem `https://`) | `false` | **Não** | Sim, mas o endereço não serve | Não é um endereço absoluto: `Uri.TryCreate` falha. Com `AllowHttp` a conferência deixa passar um endereço que o programa não consegue usar; o que acontece depois não foi observado |
| vazio | `false` | **Não** | Sim, mas o endereço não serve | Idem |

As duas primeiras colunas são as oito linhas de dados do teste `HubSettingsTests.TheKeyOnlyGoesToAnAddressThatHidesIt`, que só tem o endereço e o resultado esperado: o teste não tem coluna para `AllowHttp`, porque o método não o lê mais. As duas colunas do meio vêm da leitura da linha do `Program.cs`, que não tem teste unitário, e dizem só o que **a conferência** decide: com `AllowHttp` ligado ela não recusa nada, nem um endereço que não serve.

> 📝 **O que a segunda revisão de 2026-12-24 mudou aqui.** Na primeira versão o método terminava em `site.Scheme == Uri.UriSchemeHttps || site.IsLoopback || AllowHttp`. Dois defeitos: um endereço desta máquina com **outro esquema** (`ftp://localhost`) passava pela regra, e o programa iniciava só para falhar a cada pedido; e o nome dizia "protege a chave" de um endereço que era apenas **liberado para testes**. Agora o método responde só pelo endereço, exige `http` no caso desta máquina, e a liberação para testes é lida pelo `Program.cs`. O teste perdeu a coluna `allowHttp` e ganhou a linha `ftp://localhost`; continua com oito.

Quando a conferência recusa, o programa termina na partida com esta exceção (o texto é do código; o resto da saída não foi registrado):

```text
System.InvalidOperationException: Stream:Hub:Url must be an https address. Stream:Hub:AllowHttp accepts another one, for tests.
```

| Pergunta | Resposta |
|---|---|
| Onde `AllowHttp` é usado de verdade? | No teste do contêiner, em que o "site" é um servidor de arquivos na rede do Compose, em `http://hub:8080`: [`tests/container/appsettings.json`](../../tests/container/appsettings.json) traz `"AllowHttp": true`. Num teste com um site substituto em outra máquina por `http`, a linha é `Stream__Hub__AllowHttp=true` no `.env` |
| E dentro de um contêiner, `localhost` serve? | Só se o site substituto rodar **no mesmo contêiner**. `localhost` de um contêiner é ele mesmo, não a máquina. O endereço da máquina vista de dentro (o da ponte do Docker, ou `host.docker.internal`) não é de laço: precisa de `AllowHttp` |
| A regra confere o certificado? | Não é ela: o `HttpClient` já recusa um certificado inválido numa conexão `https`. A regra só olha o esquema do endereço |
| Vale para o endereço RTMP? | Não. `Stream:Broadcast:RtmpUrl` não passa por ela |
| Foi publicada? | Sim. Veio com a revisão de organização (pull request #6), mesclada na `main` na noite de 2026-12-24; a imagem foi reconstruída e levada à máquina pelo deploy. Até então a imagem em produção não tinha a regra. O modelo de `.env` ([`server.env.example`](../../deploy/server.env.example)) já traz um endereço `https`; um `.env` feito a partir dele não é afetado |

Três coisas sobre a chave:

| Pergunta | Resposta |
|---|---|
| De onde ela vem? | Da aba **Chave de transmissão** do servidor de jogo, na administração do site (**Gerar uma chave de transmissão**). O site a mostra **uma única vez** e guarda só o *hash* dela |
| Para onde ela é enviada? | No código publicado, só em duas chamadas: `GET api/broadcast/settings` (ler o plano) e `POST api/broadcast/youtube-token` (pedir o acesso ao YouTube). Desde a noite de 2026-12-25, em mais duas, no mesmo caminho: `PUT api/broadcast/on-air` (dizer qual vídeo está no ar) e `DELETE api/broadcast/on-air` (dizer que a transmissão acabou). As leituras públicas (estado ao vivo, partidas) vão **sem** a chave |
| E o identificador do servidor, que era `Stream:Hub:ServerPublicId`? | Não é mais configurado. Ele é a primeira metade da chave, mas o programa **não a desmonta**: usa o campo `server` que o site devolve no plano. É esse valor que entra na URL do estado ao vivo, na leitura das partidas, no endereço da página do servidor que vai na descrição e no nome da chave de stream no YouTube |

> ⚠️ **Atenção.** A chave de transmissão é um segredo: quem a tem pode pedir ao site um token de acesso ao canal do YouTube. Nunca cole o valor real em documentação, print ou log; use `<...>`. Se vazar, gere outra na mesma aba: a antiga para de valer na hora. O programa segue com o último plano que leu, mas não lê mais nenhum nem consegue o acesso ao YouTube até o `.env` receber a nova e o contêiner ser recriado.

### `MatchSettings` — o que conta como partida

**Esta classe não existe mais.** Foi apagada em 2026-12-24. O que ela guardava passou a vir do site, no plano de transmissão:

| Era, no `.env` | É, no plano (`BroadcastPlan`) | No site, aba **Transmissão** do servidor | Padrão do site |
|---|---|---|---|
| `Stream:Match:MinimumPlayers` | `MinimumPlayers` | Jogadores necessários para transmitir | `4` (de 1 a 30; era `6` até 2026-12-24) |
| `Stream:Match:StartAfter` | `StartAfterSeconds` | Segundos antes de a transmissão começar | `30` (de 0 a 600) |
| `Stream:Match:StopAfter` | `StopAfterSeconds` | Segundos antes de a transmissão terminar | `300` (de 30 a 3600) |

Uma variável `Stream__Match__...` que tenha sobrado num `.env` antigo não dá erro: o `Bind` ignora chave que não conhece. Ela só não faz mais nada. Explicação completa em [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md).

> 💡 **A trava de segurança mudou de lugar.** Na fase de preparação usava-se `Stream__Match__MinimumPlayers=99`, para o programa nunca abrir o jogo. Hoje a trava é o interruptor **Transmitir as partidas deste servidor**, no site: desligado, o plano chega com `enabled: false` e nenhuma partida é detectada, mas o contêiner fica de pé para você entrar na Steam e instalar o jogo. Veja [Primeira configuração](../04-operacao/02-primeira-configuracao.md).

### `GameSettings` — como abrir e vigiar o jogo

| Chave | Padrão | Na imagem | Efeito | Quem usa |
|---|---|---|---|---|
| `Stream:Game:Executable` | vazio | `stream-game` | O programa que abre o jogo | `GameClient.Start` |
| `Stream:Game:Arguments` | lista vazia | `-novid -console -condebug -netconport {consolePort} ... -w {width} -h {height} -x 0 -y 0 ... +mat_grain_scale_override 0 +mat_queue_mode 0 +crosshair 1 +volume 0.7 +voice_scale 1 +clientport {clientPort} +connect {address}` | Argumentos passados ao executável. Aceita [placeholders](#os-placeholders) | `GameClient.Start` |
| `Stream:Game:WorkingDirectory` | vazio | — | Pasta de trabalho do processo. Vazio = a pasta atual do programa | `GameClient.Start` |
| `Stream:Game:ProcessName` | vazio | `hl2_linux` | Nome do processo do jogo, para saber se está aberto e para fechá-lo | `GameClient.IsRunning`, `StopAsync` |
| `Stream:Game:ConsolePort` | `27999` | — | Porta TCP da console de rede do jogo. Substitui `{consolePort}` | `GameClient` |
| `Stream:Game:ClientPort` | `27005` | — (o Compose define `27667` no servidor-1 e `27668` no servidor-2) | Porta UDP de onde o jogo fala com o servidor. Substitui `{clientPort}`. Uma por contêiner, desde 2026-12-26 | `GameClient.Start` |
| `Stream:Game:StartCommands` | lista vazia | — (o segundo arquivo de um servidor pode trazer os dois `mat_setvideomode`, para a fonte do chat) | Comandos enviados uma vez a cada abertura do jogo, quando ele chega ao servidor pela primeira vez, antes dos `ConnectedCommands`. `{width}` e `{height}` são trocados | `StreamDirector` |
| `Stream:Game:ConnectedCommands` | lista vazia | `hidepanel info`, `hidepanel specgui`, `gameui_hide`, `net_graph 0`, `cl_showpos 0`, `hud_zombieteam 0` | Comandos enviados quando o jogo entra no servidor | `StreamDirector.LiveAsync` |
| `Stream:Game:StartTimeout` | `00:03:00` | — | Tempo que o jogo tem para entrar no servidor na primeira vez. Estourou: fecha e abre de novo. Desde 2026-12-25, enquanto a sessão espera a transmissão ser criada, o prazo recomeça a cada verificação que encontra o jogo jogando: uma criação recusada pelo YouTube não faz mais o jogo ser reiniciado (publicado no mesmo dia, na imagem da revisão `61830e7`, com teste unitário; [página 07](07-diretor-da-sessao.md#starting-o-jogo-está-entrando)) | `StreamDirector` |
| `Stream:Game:CheckInterval` | `00:00:15` | — | Tempo entre duas verificações do jogo e da captura | `StreamDirector` |
| `Stream:Game:JoinTimeout` | `00:01:30` | — | Durante a transmissão, tempo entre duas tentativas de entrar de novo no servidor | `StreamDirector` |

Detalhes em [Cliente do jogo](03-cliente-do-jogo.md) e [Diretor da sessão](07-diretor-da-sessao.md).

### `CaptureSettings` — como capturar

| Chave | Padrão | Na imagem | Efeito | Quem usa |
|---|---|---|---|---|
| `Stream:Capture:FfmpegPath` | `ffmpeg` | — | O executável do `ffmpeg` (o mesmo para capturar e para publicar) | `CaptureEncoder`, `DelayedPublisher` |
| `Stream:Capture:InputArguments` | lista vazia | Som (`pulse`) e tela (`x11grab`), com `{framesPerSecond}` e `{width}x{height}` | Argumentos das **entradas** do `ffmpeg`. Aceita [placeholders](#os-placeholders) | `CaptureEncoder.Start` |
| `Stream:Capture:VideoArguments` | lista vazia | O filtro de brilho, `-vf eq=gamma=1.45` | O que fazer com a imagem antes de comprimir, **sem** a HUD. Até 2026-12-30 o filtro era o começo de `EncoderArguments` | `CaptureEncoder.Start` |
| `Stream:Capture:HudInputArguments` | lista vazia | A imagem da HUD como mais uma entrada (`image2`, 10 vezes por segundo), com `{hudImage}` e `{width}x{hudHeight}` | Com a HUD, vai logo depois de `InputArguments` (2026-12-30) | `CaptureEncoder.Start` |
| `Stream:Capture:HudVideoArguments` | lista vazia | Um `-filter_complex` com o mesmo `eq=gamma=1.45` no jogo e as duas faixas da HUD por cima, com `{hudTopHeight}` | Com a HUD, toma o lugar de `VideoArguments` (2026-12-30) | `CaptureEncoder.Start` |
| `Stream:Capture:EncoderArguments` | lista vazia | `h264_nvenc` (`preset p6`) + `aac`, com `{videoBitrate}` e `{videoBuffer}` | Argumentos dos **codificadores**. Aceita [placeholders](#os-placeholders) | `CaptureEncoder.Start` |
| `Stream:Capture:Video:Width`, `Height`, `FramesPerSecond`, `BitrateInKbps` | `1280`, `720`, `60`, `6000` | — | O vídeo usado quando o site **não** o escolhe (um site anterior a estas configurações). Com o site de hoje, vale o do plano | `StreamDirector`, por `BroadcastPlan.VideoOr` |
| `Stream:Capture:SegmentSeconds` | `2` | — | Duração de cada segmento | `CaptureEncoder.Start`; `DelayedPublisher` (ritmo de envio) |
| `Stream:Capture:Directory` | vazio | `/var/lib/match-stream/buffer` | Pasta dos segmentos que esperam o atraso | `SegmentDirectory` |

> ⚠️ **Atenção.** O intervalo entre quadros-chave em `EncoderArguments` precisa bater com `SegmentSeconds`. Na imagem: `-g 120` a 60 quadros por segundo = 2 segundos. Se mudar um, mude o outro. A razão está em [Captura](04-captura.md). A 30 quadros por segundo, que o site também oferece, o `-g 120` vale 4 segundos; o corte continua a cada 2 segundos, porque o programa força um quadro-chave por **tempo** (`-force_key_frames`).

### `BroadcastSettings` — para onde o vídeo vai

| Chave | Padrão | Efeito | Quem usa |
|---|---|---|---|
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` cria a transmissão pela API, com a chave de stream do canal que tem como nome o identificador público do servidor de jogo. `Rtmp` envia para `RtmpUrl` | `Program.cs` |
| `Stream:Broadcast:RtmpUrl` | vazio | Para onde enviar quando `Kind` é `Rtmp` | `RtmpBroadcastService` |

A classe ficou com **duas** propriedades. `Delay`, `Title` e o bloco `YouTube` saíram em 2026-12-24:

| Era, no `.env` | É, no plano (`BroadcastPlan`) | No site, aba **Transmissão** do servidor | Padrão do site |
|---|---|---|---|
| `Stream:Broadcast:Delay` | `DelayInSeconds` | Atraso da transmissão, em segundos | `60` (de 60 a 900) |
| `Stream:Broadcast:Title` | `Title` | Título da transmissão | `{campaign} {score} \| {server}` (até 100 caracteres) |
| `Stream:Broadcast:YouTube:Privacy` | `Privacy` | Quem pode assistir à transmissão | Pública |

#### O atraso: o site manda, a configuração é a reserva

Este título ficou de quando o atraso tinha duas fontes. **Hoje ele tem uma só: o plano.** A história, em três tempos:

| Quando | De onde vinha o atraso |
|---|---|
| Até 2026-12-23 | Só de `Stream:Broadcast:Delay`, no `.env` |
| Na manhã de 2026-12-24 | Do site, em `broadcast.delayInSeconds` na resposta **pública** de `GET /api/v1/servers/{publicId}`; o `.env` era a reserva |
| Hoje | Do campo `delayInSeconds` do plano de transmissão, lido com a chave. A API pública **não traz mais** o bloco `broadcast`, e `Stream:Broadcast:Delay` não existe |

O valor do plano é **limitado** pelo programa a ficar entre 1 e 15 minutos (`MinimumDelaySeconds = 60`, `MaximumDelaySeconds = 900`), mesmo que o site já só aceite essa faixa, e é **fixado quando a transmissão começa**: mudar o atraso no site durante uma partida só vale para a próxima. O porquê e o código estão em [Diretor da sessão](07-diretor-da-sessao.md#de-onde-vem-o-atraso).

> ⚠️ **Atenção.** O padrão de `Kind` é `Rtmp` e o de `RtmpUrl` é vazio. Um contêiner sem nenhuma das duas configurações captura normalmente e não tem para onde enviar. O modelo [`server.env.example`](../../deploy/server.env.example) já traz `Stream__Broadcast__Kind=YouTube`.

### `YouTubeSettings` — acesso ao canal

**Esta classe também não existe mais.** Foi apagada em 2026-12-24, e com ela saíram da máquina os três segredos do canal:

| Era, no `.env` | Onde está hoje |
|---|---|
| `...YouTube:ClientId`, `ClientSecret`, `RefreshToken` | No site, em **Administração > Configurações > Transmissões**. O *client secret* e o *refresh token* são salvos criptografados. O programa **nunca os recebe**: pede ao site um token de acesso, que vale cerca de uma hora (`POST api/broadcast/youtube-token`) |
| `...YouTube:StreamTitle` (o nome da chave de stream do contêiner no canal) | Não é configurado. O nome é o identificador público do servidor de jogo, o campo `server` do plano. Cada servidor tem o seu, então dois contêineres nunca usam a mesma chave de stream |
| `...YouTube:Privacy` | No plano (`Privacy`), definido na aba **Transmissão** do servidor |

> 📝 **Dois nomes parecidos.** A **chave de transmissão** é a do site: `Stream__Hub__Key`, o segredo com que o programa se apresenta. A **chave de stream** é a do YouTube: o segredo no fim do endereço RTMP, que o programa recebe da API e ninguém digita. Até 2026-12-24 a wiki chamava a segunda de "chave de transmissão"; o nome mudou para não confundir as duas.

Detalhes em [Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md).

### `AddonSettings` — os addons e as fontes

De 2026-12-25, publicada na noite desse dia. Cinco chaves, na seção `Stream:Addons` (a quinta é de 2026-12-27):

| Chave | Padrão | Na imagem | Efeito |
|---|---|---|---|
| `Directory` | vazio | A pasta `left4dead2/addons` do jogo, no volume | Onde os addons são instalados. Vazia, nada é instalado nem removido |
| `Workshop` | lista vazia | — | Os números dos itens da Workshop da Steam |
| `FontsDirectory` | vazio | `/home/stream/.fonts` | Onde as fontes são instaladas |
| `Fonts` | lista vazia | — | Endereços `https` de um arquivo de fonte ou de um `.zip` com fontes |
| `ChatFontPercent` | `100` | — | O tamanho da fonte do chat do jogo, em porcentagem do que o jogo dá a ela. `100` deixa o chat como é |

A imagem diz as duas pastas; as duas listas e a porcentagem vêm do ambiente de cada servidor. Quem as usa, e como, está em [Addons e fontes](13-addons-e-fontes.md).

### `HudSettings` — a HUD da transmissão

De 2026-12-30. Quatro chaves, na seção `Stream:Hud`:

| Chave | Padrão | Na imagem | Efeito |
|---|---|---|---|
| `Enabled` | `false` | `true` | Liga a HUD que o programa desenha sobre o vídeo |
| `GameLog` | vazio | O `console.log` do jogo, no volume | O arquivo em que o jogo grava o console (`-condebug`), de onde o programa lê o estado da partida |
| `Image` | vazio | `/dev/shm/hud.raw` | O arquivo em que o programa desenha a HUD e de onde o `ffmpeg` a lê |
| `Brand` | vazio | — | O texto ao lado de "L4D2", embaixo à esquerda do vídeo. Vem do ambiente de cada servidor |

Quem as usa, e como, está em [A HUD da transmissão](14-hud-da-transmissao.md).

### O modelo de `.env`

O arquivo [`deploy/server.env.example`](../../deploy/server.env.example), com os segredos em branco. Ele encolheu de doze variáveis para cinco:

```ini
TZ=America/Sao_Paulo
VNC_PASSWORD=

Stream__Hub__Url=https://l4d2.com.br
Stream__Hub__Key=

Stream__Broadcast__Kind=YouTube
```

| Linha | O que é |
|---|---|
| `TZ` | Fuso horário do contêiner |
| `VNC_PASSWORD` | Senha da tela remota, só enquanto a Steam precisa de uma pessoa |
| `Stream__Hub__Url` | Endereço do site. Tem de ser `https` ([a regra](#o-endereço-do-site-tem-de-ser-https)) |
| `Stream__Hub__Key` | A chave de transmissão do servidor de jogo, `<id público do servidor>:<segredo>` |
| `Stream__Broadcast__Kind` | `YouTube` em produção. Nos testes, `Rtmp` e mais uma linha, `Stream__Broadcast__RtmpUrl`; e, se o site do teste for `http` em outra máquina, `Stream__Hub__AllowHttp=true` |

Desde 2026-12-25, o repositório tem um **segundo modelo**, o [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example), para o que não é segredo: os addons, o texto da HUD do vídeo, o tamanho da fonte do chat e os comandos de início que ele pede (até 2026-12-30, os comandos da HUD de casting, que saiu de uso). O Compose lê os dois arquivos de cada servidor, e o segundo pode não existir ([Addons e fontes](13-addons-e-fontes.md#o-segundo-arquivo-de-configurações)).

`TZ` e `VNC_PASSWORD` não começam com `Stream__`: não são lidas pelo `Bind`. `VNC_PASSWORD` é do `entrypoint.sh` ([Imagem e scripts](08-imagem-e-scripts.md)), que a apaga do próprio ambiente logo depois de usar (o primeiro processo do contêiner continua com ela: veja a página). `TZ` é do sistema, mas **afeta o programa**: é ela que define o fuso da data que entra no título, quando o molde usa `{date}`.

> ⚠️ **Atenção.** As variáveis `Stream__...` carregam um segredo: a chave de transmissão (até 2026-12-24 eram também as três chaves do YouTube). Só o programa precisa delas. Desde 2026-12-24 nem o Steam nem o jogo as recebem: o `entrypoint.sh` as tira do ambiente do Steam, e o `GameClient` as tira do ambiente do jogo ([Cliente do jogo](03-cliente-do-jogo.md)).

## Os placeholders

São textos entre chaves que o programa troca por um valor na hora de usar. Existem quinze, em três lugares: os argumentos do jogo e os da captura, que são configuração da máquina, e o molde do título, que desde 2026-12-24 vem do plano (o campo **Título da transmissão** do site):

| Placeholder | Onde vale | Trocado por | Quem troca |
|---|---|---|---|
| `{address}` | `Stream:Game:Arguments` | Endereço do servidor de jogo (`ip:porta`), como veio do site | `GameClient.Start` |
| `{consolePort}` | `Stream:Game:Arguments` | `Stream:Game:ConsolePort` | `GameClient.Start` |
| `{clientPort}` | `Stream:Game:Arguments` | `Stream:Game:ClientPort` | `GameClient.Start` |
| `{width}`, `{height}` | `Stream:Game:Arguments` e `StartCommands`, e as listas de argumentos de `Stream:Capture` | Largura e altura do vídeo da transmissão (do site; 1920 e 1080 no padrão) | `VideoFormat.Fill`, chamado por `GameClient.Start` e `CaptureEncoder.Start` |
| `{framesPerSecond}` | Os mesmos | Quadros por segundo (30 ou 60) | `VideoFormat.Fill` |
| `{videoBitrate}` | Os mesmos | Taxa de bits do vídeo, em kbit/s | `VideoFormat.Fill` |
| `{videoBuffer}` | Os mesmos | Dois segundos da taxa de bits, em kbit/s (`AppConsts.VideoBufferSeconds`) | `VideoFormat.Fill` |
| `{hudImage}` | `Stream:Capture:HudInputArguments` e `HudVideoArguments` | `Stream:Hud:Image`, o arquivo da imagem da HUD (2026-12-30) | `HudFrame.Fill`, chamado por `CaptureEncoder.Start` |
| `{hudHeight}`, `{hudTopHeight}` | Os mesmos dois | A altura da imagem da HUD, com as duas faixas, e a da faixa do alto (372 e 272 em 1080p) | `HudFrame.Fill` |
| `{campaign}` | Título do plano | Campanha que o servidor joga **agora**, como o site informa. O título é reescrito quando ela muda | `BroadcastWriter` |
| `{score}` | Título do plano | Placar do jogo que está no ar (`812 x 640`). Vazio até o primeiro mapa dele terminar | `BroadcastWriter` |
| `{server}` | Título do plano | Nome do servidor, como veio do site | `BroadcastWriter` |
| `{date}` | Título do plano | Data e hora locais do começo da transmissão, no formato `yyyy-MM-dd HH:mm` | `BroadcastWriter` |

Os nomes estão em `AppConsts` (`AddressPlaceholder`, `ServerPlaceholder`, `ScorePlaceholder`, `WidthPlaceholder`...). Os cinco do vídeo são trocados por um método só, [`VideoFormat.Fill`](../../src/L4D2MatchStream/Capture/VideoFormat.cs), e por isso valem igual nos argumentos do jogo e nos da captura; na imagem, o jogo usa só `{width}` e `{height}`. Um placeholder usado no lugar errado (`{server}` nos argumentos do jogo, por exemplo) não é trocado: chega ao destino como texto literal.

O título pronto nunca passa de 100 caracteres nem leva `<` ou `>`, e um placeholder vazio não deixa separador sobrando. As regras estão em [Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md).

## O que **não** é configuração

Alguns números governam o programa mas não podem ser mudados sem recompilar. Ficam em `AppConsts`:

| Constante | Valor | Para quê | Página |
|---|---|---|---|
| `TickInterval` | 1 s | Pausa entre duas chamadas ao diretor | esta |
| `DrainGrace` | 2 min | Folga, além do atraso, para a fila esvaziar no fim | [07](07-diretor-da-sessao.md) |
| `DefaultBroadcastsPerMatch` | 3 | Quantas transmissões uma partida pode ter, no máximo, quando o site não diz outro número (o do site fica entre `MinimumBroadcastsPerMatch`, 1, e `MaximumBroadcastsPerMatch`, 10). Depois de o YouTube encerrar a terceira no meio da partida, o resto dela não é transmitido (2027-01-01) | [07](07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida) |
| `ConsoleStatusListen` | 2 s | Tempo ouvindo a resposta do `status` | [03](03-cliente-do-jogo.md) |
| `ConsoleCommandListen` | 500 ms | Tempo ouvindo depois de enviar comandos | [03](03-cliente-do-jogo.md) |
| `GameQuitTimeout` | 10 s | Espera pelo `quit` antes de matar o jogo | [03](03-cliente-do-jogo.md) |
| `CaptureStallTimeout` | 15 s | Sem segmento novo por esse tempo = captura travada | [04](04-captura.md) |
| `FfmpegExitTimeout` | 10 s | Espera o `ffmpeg` sair antes de matá-lo | [04](04-captura.md), [05](05-atraso-e-publicacao.md) |
| `PublisherScanInterval` | 250 ms | Pausa do publicador quando não há nada a enviar | [05](05-atraso-e-publicacao.md) |
| `PublisherRetryInterval` | 2 s | Espera antes de reabrir o fluxo que caiu | [05](05-atraso-e-publicacao.md) |
| `MinimumDelaySeconds` / `MaximumDelaySeconds` | 60 / 900 | Os limites que o programa impõe ao atraso do plano | [07](07-diretor-da-sessao.md) |
| `MinimumVideoWidth` / `MaximumVideoWidth` | 640 / 3840 | Os limites da largura do vídeo do plano (2026-12-24) | [02](02-hub-e-deteccao-de-partida.md), [07](07-diretor-da-sessao.md#o-vídeo-da-transmissão) |
| `MinimumVideoHeight` / `MaximumVideoHeight` | 360 / 2160 | Os limites da altura | idem |
| `MinimumFramesPerSecond` / `MaximumFramesPerSecond` | 15 / 60 | Os limites dos quadros por segundo | idem |
| `MinimumVideoBitrateInKbps` / `MaximumVideoBitrateInKbps` | 500 / 51000 | Os limites da taxa de bits, em kbit/s | idem |
| `YouTubeTimeout` | 30 s | Quanto o programa espera por uma resposta do YouTube (2026-12-24; antes, os 100 s padrão do `HttpClient`) | [06](06-transmissoes-youtube-e-rtmp.md) |
| `BroadcastPlanPath` / `YouTubeTokenPath` | `api/broadcast/settings` / `api/broadcast/youtube-token` | Os dois caminhos do site que pedem a chave de transmissão | [02](02-hub-e-deteccao-de-partida.md), [06](06-transmissoes-youtube-e-rtmp.md) |
| `OnAirPath` | `api/broadcast/on-air` | O terceiro caminho que pede a chave: o aviso do vídeo no ar (`PUT`) e o do fim da transmissão (`DELETE`). Noite de 2026-12-25 | [02](02-hub-e-deteccao-de-partida.md#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync) |
| `OnAirReportInterval` | 20 s | Intervalo mínimo entre dois anúncios do `BroadcastAnnouncer`: a pergunta ao YouTube e, depois, o aviso ao site (idem) | [06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar) |
| `OnAirStatusInterval` | 1 min | De quanto em quanto tempo o `BroadcastAnnouncer` pergunta de novo ao YouTube sobre uma transmissão que já está no ar, para saber se ele a encerrou (desta revisão) | [06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar) |
| `YouTubeStatusUrl` / `YouTubeLiveStatus` | `.../youtube/v3/liveBroadcasts?part=id,snippet,status&id={0}` / `live` | O endereço da pergunta "esta transmissão já está no ar, e desde quando?" e o estado que conta como sim. Ficam em `AppConsts.YouTube.cs` (idem) | [06](06-transmissoes-youtube-e-rtmp.md#livestatusasync-duas-requisições) |
| `YouTubeCreatedStatus` / `YouTubeReadyStatus` / `YouTubeCompleteStatus` | `created` / `ready` / `complete` | Os outros estados que o programa distingue na mesma resposta: os dois primeiros são "ainda não entrou no ar", o último é "acabou" (desta revisão) | [06](06-transmissoes-youtube-e-rtmp.md#livestatusasync-duas-requisições) |
| `YouTubeDeleteUrl` | `.../youtube/v3/liveBroadcasts?id={0}` | O endereço que apaga uma transmissão: a que não pôde ser ligada à chave de stream e a que nunca entrou no ar (desta revisão) | [06](06-transmissoes-youtube-e-rtmp.md#endasync-duas-ou-três-requisições) |
| `DescriptionSendInterval` | 30 s | Intervalo mínimo entre duas mudanças de título e descrição | [12](12-titulo-e-descricao-da-transmissao.md) |
| `TitleMaxLength` / `DescriptionMaxLength` | 100 / 5000 | Os limites do YouTube para o título e a descrição | [12](12-titulo-e-descricao-da-transmissao.md) |
| `HubResponseMaxBytes` | 1 MB | Tamanho máximo de uma resposta do site | [02](02-hub-e-deteccao-de-partida.md) |
| `AddressPattern` | `host:porta`, sem começar por hífen | O formato que o endereço do servidor precisa ter para chegar ao jogo | [02](02-hub-e-deteccao-de-partida.md) |
| `AddonsInterval` / `AddonsRetryInterval` / `AddonsBusyInterval` | 6 h / 10 min / 1 min | De quanto em quanto tempo os addons e as fontes são conferidos: em dia, depois de uma falha, com o jogo aberto (2026-12-25) | [13](13-addons-e-fontes.md#as-constantes) |
| `AddonRequestTimeout` / `AddonDownloadTimeout` | 30 s / 30 min | O limite de um pedido e o do download inteiro de um addon. As outras constantes dos addons ficam em `AppConsts.Addons.cs` | [13](13-addons-e-fontes.md#as-constantes) |

## O registro de serviços, visto de perto

| Registro | Tempo de vida | Observação |
|---|---|---|
| `settings.Hub`, `.Game`, `.Capture`, `.Broadcast`, `.Addons`, `.Hud` | Singleton (o objeto já criado) | Seis objetos (`.Addons` é de 2026-12-25; `.Hud`, de 2026-12-30). `MatchSettings` e `YouTubeSettings` foram apagadas em 2026-12-24 |
| `TimeProvider.System` | Singleton | |
| `IHubClient` → `HubClient` | Transitório (padrão do `AddHttpClient`) | Na prática é criado um para cada classe que o pede, uma vez só: um para o `StreamDirector`, um para o `BroadcastJournal`, desde a noite de 2026-12-25 um para o `BroadcastAnnouncer` e, com `Kind=YouTube`, um para cada `YouTubeBroadcastService`. O `HubClient` não guarda estado, então tanto faz |
| `IBroadcastService` → `YouTubeBroadcastService` | Transitório (idem) | Só se `Kind` for `YouTube`. São dois (o do diretor e o do diário; três desde a noite de 2026-12-25, com o do anunciador), pelo mesmo motivo; a classe não guarda estado (pede um token novo **ao site** a cada operação, pelo `IHubClient` que recebe). Sem `Timeout` configurado: vale o padrão do `HttpClient`, 100 s |
| `IBroadcastService` → `RtmpBroadcastService` | Singleton | Só se `Kind` não for `YouTube` |
| `MatchDetector`, `SegmentDirectory`, `IGameClient`, `ICaptureEncoder`, `IStreamPublisher`, `BroadcastJournal`, `BroadcastAnnouncer`, `StreamDirector` | Singleton | Guardam estado (o processo do `ffmpeg`, o estado da sessão, o contador de execuções da captura, os jogos da transmissão e, no anunciador, da noite de 2026-12-25, se a transmissão já está no ar) |
| `BroadcastWriter` | Singleton | Não guarda estado: só monta texto |
| `HudPainter`, `IBroadcastHud` → `BroadcastHud` | Singleton | De 2026-12-30. O `BroadcastHud` guarda o estado da partida lido do jogo e o que já desenhou; o `CaptureEncoder` e o `HudWorker` recebem o mesmo objeto |
| `StreamWorker` | Serviço hospedado | Criado quando o host sobe |
| `HudWorker` | Serviço hospedado | De 2026-12-30. Manda o `BroadcastHud` redesenhar dez vezes por segundo (`HudRefreshInterval`, 100 ms); fora de uma captura, a chamada não faz nada |
| `WorkshopInstaller`, `FontInstaller` | Transitório (padrão do `AddHttpClient`) | De 2026-12-25. Sem interface: só o `AddonWorker` os usa, e é criado um de cada |
| `ChatFontInstaller` | Único (`AddSingleton`) | De 2026-12-27. Sem interface e sem rede: só o `AddonWorker` o usa |
| `AddonWorker` | Serviço hospedado | O segundo. Recebe o mesmo `IGameClient` do diretor, só para perguntar se o jogo está aberto |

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

| Trecho | O que faz | Detalhe que importa |
|---|---|---|
| `: BackgroundService` | Classe base do .NET para um serviço que roda enquanto o host vive | O host chama `ExecuteAsync` ao subir e `StopAsync` ao descer |
| `while (!stoppingToken.IsCancellationRequested)` | O laço principal | `stoppingToken` é cancelado quando o processo recebe o sinal de parar (`docker stop`, Ctrl+C) |
| `await director.TickAsync(stoppingToken)` | **Um passo** da máquina de estados | Todo o trabalho do programa acontece dentro dessa chamada. Veja [Diretor da sessão](07-diretor-da-sessao.md) |
| `catch (...) when (!stoppingToken.IsCancellationRequested)` | Qualquer erro num passo vira uma linha de log, e o laço continua | O filtro pergunta **"o programa está parando?"**, e não "que tipo de exceção é esta?". Enquanto o programa não está parando, toda exceção é segurada, as de cancelamento inclusive |
| `Task.Delay(AppConsts.TickInterval, time, stoppingToken)` | Espera 1 segundo | A pausa é contada **depois** que o passo termina: um passo que leva 2 s faz o ciclo durar 3 s. Os passos nunca se sobrepõem |
| `base.StopAsync` e depois `director.StopAsync` | Primeiro para o laço, depois manda o diretor fechar tudo | A ordem garante que nenhum `TickAsync` esteja rodando enquanto o diretor fecha jogo, captura e transmissão |

> 💡 **Analogia.** O `try/catch` é o disjuntor de uma casa: um curto num cômodo (um erro num passo) desarma só aquele circuito, e um segundo depois a luz volta. A analogia deixa de valer num ponto: o disjuntor não conserta nada. Se a causa do erro continuar (o `ffmpeg` não existe, por exemplo), o mesmo erro vai para o log a cada tentativa.

### O filtro do `catch`: uma correção de 2026-12-24

Até 2026-12-23 o filtro era `when (exception is not OperationCanceledException)`. A ideia era deixar passar o cancelamento da parada do programa. Só que um **tempo limite de HTTP** no `HttpClient` também é um cancelamento (`TaskCanceledException`, que é uma `OperationCanceledException`), e não tem nada a ver com a parada.

| | Filtro antigo | Filtro de hoje |
|---|---|---|
| Código | `when (exception is not OperationCanceledException)` | `when (!stoppingToken.IsCancellationRequested)` |
| Pergunta que faz | "É uma exceção de cancelamento?" | "O programa está parando?" |
| Uma chamada HTTP estoura o tempo limite e o cancelamento chega ao laço (o caso de origem: o YouTube sem responder em 100 s) | A exceção **passava**, o `ExecuteAsync` terminava e o host do .NET **parava o programa** | A exceção é segurada: erro no log, e o passo é tentado de novo 1 s depois |
| `docker stop` | O cancelamento passa e o laço termina | Igual |

A reação do host ao filtro antigo foi reproduzida em 2026-12-23 num programa de teste à parte: o host registrou `BackgroundService failed` e `the IHost instance is stopping`. Contra o YouTube de verdade, o caso **não foi testado**.

Na noite de 2026-12-24 o tempo limite passou a ser tratado **antes** de chegar aqui, em dois lugares: o `HubClient` o apanha e devolve `null` ([página 02](02-hub-e-deteccao-de-partida.md)), e o `YouTubeBroadcastService` o troca por um `HttpRequestException`, com limite de 30 s em vez de 100 ([página 06](06-transmissoes-youtube-e-rtmp.md#todas-as-falhas-viram-httprequestexception)). Com isso, o `EndBroadcastAsync` do diretor e o `BroadcastJournal`, que tinham um `catch` próprio para o tempo limite, ficaram só com o da recusa. O filtro do `StreamWorker` continua sendo a rede de segurança para o que sobrar, mas o teste unitário dele mudou: `StreamWorkerTests.ABroadcastThatYouTubeTakesTooLongToCreateIsTriedAgain`, que fazia um `TaskCanceledException` chegar ao laço, virou `ABroadcastThatYouTubeRefusesToCreateIsTriedAgain`, com um `HttpRequestException`. Um cancelamento que chega ao laço **não tem mais teste**.

## 🧪 Experimente

Os dois experimentos rodam fora do contêiner, na raiz do repositório, e não abrem jogo nenhum (o site consultado não existe).

**1. Ver o laço e a consulta ao site falhando.**

```bash
dotnet run --project src/L4D2MatchStream -- --Stream:Hub:Url=http://127.0.0.1:9 --Stream:Hub:Key=teste:teste
```

Saída real (2026-12-23, Windows; caminho da pasta trocado por `<...>`), registrada com o programa daquele dia, que levava `--Stream:Hub:ServerPublicId=teste` no lugar da chave:

```text
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Application started. Press Ctrl+C to shut down.
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Hosting environment: Production
2026-12-23 23:31:57 info: Microsoft.Hosting.Lifetime[0] Content root path: <...>
2026-12-23 23:31:59 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
2026-12-23 23:32:09 warn: L4D2MatchStream.Hub.HubClient[0] The site could not be reached: No connection could be made because the target machine actively refused it. (127.0.0.1:9)
```

Repare: os dois avisos estão a **10 segundos** um do outro (`PollInterval`), não a 1 segundo. O laço roda a cada segundo, mas o diretor só consulta o site quando o intervalo vence. Acrescente `--Stream:Hub:PollInterval=00:00:03` e veja os avisos se aproximarem. Pare com Ctrl+C.

Com o programa de hoje, a pergunta que falha é outra: a do **plano** (`api/broadcast/settings`). Enquanto o site não responde uma primeira vez, o diretor a repete a cada `PollInterval`, e não pergunta o estado ao vivo, porque ainda não sabe qual é o servidor. Pela leitura do código o aviso e o ritmo são os mesmos; a saída acima **não foi registrada de novo** depois da mudança.

O endereço do experimento é `http`, e mesmo assim o programa inicia: `127.0.0.1` é desta própria máquina, e a [regra do https](#o-endereço-do-site-tem-de-ser-https) o aceita. Troque por `http://stats.example.com` e o programa nem sobe; acrescente `--Stream:Hub:AllowHttp=true` e ele sobe de novo (leitura do código e do teste `HubSettingsTests`; não rodado).

**2. Ver um erro de configuração aparecer na partida.**

```bash
dotnet run --project src/L4D2MatchStream
```

Sem `Stream:Hub:Url`, o programa cai antes de consultar qualquer coisa. Com o código de hoje quem o derruba é a linha (6b): um endereço vazio não é um endereço `https`, e o `Program.cs` lança `InvalidOperationException` com o texto `Stream:Hub:Url must be an https address. Stream:Hub:AllowHttp accepts another one, for tests.`, antes de o host ser montado. Essa saída **não foi registrada**: é leitura do código.

A saída registrada é a de 2026-12-23 (Windows, resumida), com o código daquele dia, em que o erro só aparecia mais tarde, quando a linha (9) tentava criar uma `Uri` a partir de `"/"`:

```text
fail: Microsoft.Extensions.Hosting.Internal.Host[11] Hosting failed to start System.UriFormatException: Invalid URI: The format of the URI could not be determined.
   at Program.<>c__DisplayClass0_0.<<Main>$>b__0(HttpClient client) in <...>\Program.cs:line 36
```

No Linux (dentro do contêiner) o mesmo caso **não foi testado**.

## Por que foi feito assim

A ficha de fatos do projeto não registra alternativas avaliadas para esta parte. O que dá para afirmar é o que cada escolha visível no código traz:

| Escolha | O que ela traz | O preço |
|---|---|---|
| O plano de transmissão no site, e não no `.env` (2026-12-24) | O dono configura pela interface do site, como todo o resto, e a mudança vale em até um minuto, sem reinício. As chaves do YouTube ficam num lugar só | O programa passa a depender do site também para saber **como** transmitir e para falar com o YouTube. Sem uma primeira resposta do site, nada começa |
| Arquivo da imagem para `Game` e `Capture`, `.env` para o resto | A linha de comando do jogo e do `ffmpeg` (dezenas de argumentos, iguais em todos os contêineres) fica versionada junto com a imagem. O `.env` fica curto e só tem o que muda por servidor | Para mexer num argumento do jogo sem reconstruir a imagem é preciso montar outro arquivo JSON, por causa da [regra das listas](#a-ordem-importa-quem-vence-quem) |
| Variáveis de ambiente lidas de novo depois do arquivo | O operador sempre consegue sobrepor um valor simples sem tocar na imagem | A linha de comando perde para o arquivo |
| Objetos de configuração simples, sem `IOptions<T>` | Construtores diretos: `new HubSettings { ... }` nos testes, sem embrulho | Não há recarga de configuração em tempo de execução nem validação automática |
| A implementação de `IBroadcastService` escolhida no `Program.cs` | O resto do código não tem `if (Kind == ...)` | Trocar de `Rtmp` para `YouTube` exige reiniciar |
| Tudo singleton | Combina com a realidade: um contêiner = um servidor de jogo = uma sessão por vez | Dois servidores exigem dois contêineres |
| `try/catch` por passo no `StreamWorker` | Um erro passageiro (o YouTube recusou uma chamada) não derruba o programa | Um erro permanente se repete no log até alguém olhar |

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| Eu mudar o `.env` com o contêiner rodando? | Nada muda. A configuração é lida uma vez. Recrie o contêiner (`docker compose up -d servidor-1`) |
| Eu mudar o título, o atraso ou o mínimo de jogadores **no site**? | Vale em até um minuto, sem reinício: é o plano, relido a cada `SettingsInterval`. Uma transmissão que já está no ar fica com o título, a privacidade e o atraso com que começou |
| Eu escrever `Stream__Hub__PollInterval=dez`? | O `Bind` lança uma exceção de conversão e o programa não inicia |
| Eu escrever o nome de uma chave errado (`Stream__Hub__PoolInterval=00:00:05`)? | Nada acusa o erro. A chave desconhecida é ignorada e `PollInterval` fica com o padrão, 10 s. Confira o comportamento, não só o arquivo |
| Sobrar um `Stream__Match__MinimumPlayers=99` de um `.env` antigo? | Pelo mesmo motivo, nada acontece: a chave não existe mais e é ignorada. **A trava não trava mais.** O que segura o programa agora é o interruptor do site |
| Eu escrever `Stream__Hub__Url=http://...` em vez de `https://...`? | O programa não inicia: `Stream:Hub:Url must be an https address.` O contêiner reinicia e cai de novo, até o `.env` ser corrigido. Antes de 2026-12-24 ele subia e enviava a chave de transmissão em texto claro ([a regra](#o-endereço-do-site-tem-de-ser-https)) |
| Eu esquecer `Stream__Hub__Key`, ou ela estiver errada? | O programa sobe. O site responde `401` ao pedido do plano, o `HubClient` registra `The site answered Unauthorized for ...` e devolve `null`. Sem plano, o diretor não pergunta o estado ao vivo e nunca há partida. Ele repete a pergunta a cada `PollInterval` |
| `Stream:Game:Executable` estiver vazio (rodando sem o arquivo da imagem)? | O programa sobe e funciona até a primeira partida. Aí `Process.Start` lança uma exceção, o `StreamWorker` registra o erro e tenta de novo a cada segundo (leitura do código, não testado) |
| O arquivo do `--SettingsFile` não existir? | `AddJsonFile(..., false)` lança `FileNotFoundException` e o programa não inicia |
| Um passo do diretor demorar 30 s (uma chamada lenta ao YouTube)? | O laço espera. Nada roda em paralelo: nem consulta ao site, nem verificação do jogo. A exceção é o publicador, que tem a sua própria tarefa ([página 05](05-atraso-e-publicacao.md)) |
| O contêiner receber `docker stop` no meio de uma transmissão? | O host cancela o laço e chama `director.StopAsync`: para a captura, fecha o jogo, para o publicador (**sem** esperar a fila esvaziar) e encerra a transmissão (desde a noite de 2026-12-25, avisando antes o site de que ela saiu do ar, se tinha entrado). Se uma das três paradas falhar, o encerramento da transmissão é pedido mesmo assim ([página 07](07-diretor-da-sessao.md)). Cada uma dessas etapas pode levar até 10 s. O Docker, por padrão, mata o contêiner 10 s depois do pedido; por isso o Compose do projeto define `stop_grace_period: 45s` desde 2026-12-24. No teste de 2026-12-24, com destino RTMP, a parada levou **3,7 s** e o programa saiu com código 0. Com o YouTube, onde o encerramento são duas chamadas de rede a mais, não testado |
| O YouTube demorar demais para responder à criação da transmissão? | Depois de 30 s (`YouTubeTimeout`; eram 100 s até 2026-12-24) o serviço lança `HttpRequestException`, que o `StreamWorker` segura: erro no log e nova tentativa um minuto depois. Até 2026-12-23 o tempo limite **parava o programa** |
| O site definir um atraso de 5 minutos para o servidor e um `.env` antigo ainda disser `Stream__Broadcast__Delay=00:01:00`? | Vale o do site: 5 minutos. A linha do `.env` é ignorada; o atraso só vem do plano |

## Testes do módulo

Não há teste unitário para `Program.cs`. Das classes de `Settings`, só `HubSettings` tem o seu, de 2026-12-24, o mesmo dia em que o `StreamWorker` ganhou o dele.

### `HubSettingsTests` — 1 teste, 8 casos

Arquivo: [`tests/L4D2MatchStream.Tests/Settings/HubSettingsTests.cs`](../../tests/L4D2MatchStream.Tests/Settings/HubSettingsTests.cs)

| Teste | Cenário | O que prova |
|---|---|---|
| `TheKeyOnlyGoesToAnAddressThatHidesIt` (8 casos) | Um `HubSettings` com cada `Url` da [tabela da regra](#o-endereço-do-site-tem-de-ser-https) | `ProtectsTheKey()` devolve `true` para `https` (com ou sem barra no fim) e para `http://localhost` e `http://127.0.0.1`; e `false` para `http` de outra máquina, para `ftp://localhost`, para um endereço sem esquema e para o vazio |

O teste cobre o método, e só ele: `AllowHttp` não aparece no teste. A linha do `Program.cs` que chama o método, lê `AllowHttp` e lança a exceção não tem teste unitário. No teste do contêiner o programa passa por ela a cada partida, com `AllowHttp` ligado no `appsettings.json` do teste.

### `StreamWorkerTests` — 2 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Sessions/StreamWorkerTests.cs`](../../tests/L4D2MatchStream.Tests/Sessions/StreamWorkerTests.cs)

| Teste | Cenário | O que prova |
|---|---|---|
| `ABroadcastThatYouTubeRefusesToCreateIsTriedAgain` | Um `StreamWorker` de verdade sobre o diretor do `DirectorScenario`; o serviço de transmissão de mentira lança `HttpRequestException` a cada criação; `Clock.AdvanceUntilAsync` adianta o relógio falso até haver duas tentativas | A criação é tentada **duas** vezes: o laço sobreviveu à primeira. Até a noite de 2026-12-24 o teste se chamava `ABroadcastThatYouTubeTakesTooLongToCreateIsTriedAgain` e lançava `TaskCanceledException` (um tempo limite); com o filtro antigo, o laço terminaria na primeira e aquele teste falharia. O de hoje passaria também com o filtro antigo: ele prova a nova tentativa, não o filtro |
| `StoppingTheServiceClosesWhatIsOpenAndEndsTheBroadcastOnAir` | O `DirectorScenario` no ar; um `StreamWorker` de verdade é iniciado e parado | A parada do serviço para o diretor: estado `Idle`, jogo fechado, captura parada, publicador parado e a transmissão encerrada **uma** vez |

### O resto

| O quê | Como é exercitado |
|---|---|
| As classes de `Settings` | Indiretamente, em todos os testes: cada um monta os objetos à mão. [`DirectorScenario`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs) cria `HubSettings` e `GameSettings`. O que antes vinha de `MatchSettings` e `BroadcastSettings` agora vem de um plano de mentira, montado em [`Plans.cs`](../../tests/L4D2MatchStream.Tests/Fakes/Plans.cs): `Plans.Of(...)` no cenário do diretor (6 jogadores, esperas zeradas, o título, a privacidade e o atraso que o teste pedir) e `Plans.Detecting(...)` nos `MatchDetectorTests` (6 jogadores, 30 s e 300 s; os tempos são os padrões do site, e o 6 era o padrão de jogadores até 2026-12-24, hoje 4) |
| A leitura de `--SettingsFile` + JSON + conversão de tipos | No teste do contêiner ([`tests/container/`](../../tests/container/)), que monta um `appsettings.json` próprio com `Key`, `PollInterval`, `Kind`, listas de argumentos. Os tempos de partida do teste saíram desse arquivo: estão no plano que o site de mentira serve |
| As variáveis `Stream__...` | No teste ponta a ponta na máquina real ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |
| O laço do `StreamWorker` | Nos dois testes unitários acima, nos dois testes desta tabela e nos 🧪 desta página. A lógica que ele chama (`TickAsync`) tem 61 métodos de teste, 71 casos ([página 07](07-diretor-da-sessao.md)) |
| `AddonSettings`, os instaladores e o `AddonWorker` | Os três instaladores têm 42 casos de teste, e o `AddonWorker` tem um; o registro no `Program.cs` (os limites dos clientes HTTP entre eles) não tem teste unitário ([página 13](13-addons-e-fontes.md#testes-do-módulo)) |
| O atraso vindo do plano e os seus limites | `StreamDirectorTests.TheBroadcastIsAsLateAsThePlanSaysWithinTheLimits`, com quatro valores ([página 07](07-diretor-da-sessao.md)) |
| A chave de transmissão no cabeçalho, e só onde deve | `HubClientTests`: `ThePlanOfTheBroadcastIsAskedWithTheKeyAndReadWhole`, `TheAccessToYouTubeIsAskedWithTheKey`, `WhatAnyoneCanReadIsAskedWithoutTheKey` ([página 02](02-hub-e-deteccao-de-partida.md)) |

Os outros testes do diretor **não** usam o `StreamWorker`: o `DirectorScenario.RunAsync` faz o papel dele, chamando `TickAsync` e avançando o relógio de mentira de 1 em 1 segundo.

## ✅ Autoavaliação

1. A imagem define `Stream:Game:ProcessName` como `hl2_linux`. Você quer outro valor num contêiner. Onde coloca, e por que funciona?
   <details><summary>Resposta</summary>No <code>.env</code> do servidor: <code>Stream__Game__ProcessName=...</code>. Funciona porque o <code>Program.cs</code> acrescenta as variáveis de ambiente <strong>depois</strong> do arquivo do <code>--SettingsFile</code>, e a fonte acrescentada por último vence.</details>
2. Por que `Stream__Game__Arguments__0=-insecure` não substitui a lista de argumentos do jogo?
   <details><summary>Resposta</summary>Porque cada item da lista é uma chave separada (<code>Stream:Game:Arguments:0</code>, <code>:1</code>...). A variável troca só o índice 0; os outros itens do arquivo da imagem continuam valendo.</details>
3. O `.env` tem `TZ=America/Sao_Paulo`. Isso muda algo no programa?
   <details><summary>Resposta</summary>Sim, uma coisa: a data do título da transmissão, quando o molde usa <code>{date}</code> (o padrão de hoje não usa). O <code>{date}</code> é a hora <strong>local</strong> (<code>time.GetLocalNow()</code>), e o fuso local vem de <code>TZ</code>.</details>
4. Um passo do diretor lança `HttpRequestException`. O programa cai?
   <details><summary>Resposta</summary>Não. O <code>catch</code> do <code>StreamWorker</code> registra o erro (<code>The broadcast step failed and will be tried again.</code>), espera 1 segundo e chama <code>TickAsync</code> de novo.</details>
5. Quantos objetos `StreamDirector` existem num contêiner? E quantos contêineres são necessários para dois servidores de jogo?
   <details><summary>Resposta</summary>Um <code>StreamDirector</code> (singleton). Dois servidores exigem dois contêineres, cada um com a sua configuração (e a sua conta Steam).</details>
6. O site define 300 s de atraso para o servidor e um `.env` antigo ainda tem `Stream__Broadcast__Delay=00:01:00`. Qual vale? E se o campo do site ficar vazio?
   <details><summary>Resposta</summary>No primeiro caso, 5 minutos: o atraso só vem do plano, e a linha do <code>.env</code> é uma chave desconhecida, ignorada. No segundo, 60 segundos: é o padrão que o <strong>site</strong> põe no plano quando o campo está vazio. Em qualquer caso o programa mantém o valor entre 60 e 900 segundos.</details>
7. Por que o filtro do `catch` do `StreamWorker` pergunta se o programa está parando, em vez de olhar o tipo da exceção?
   <details><summary>Resposta</summary>Porque um tempo limite de HTTP também é uma exceção de cancelamento. Com o filtro pelo tipo, ele passava, o laço terminava e o host parava o programa. Perguntando se o programa está parando, só o cancelamento da parada passa.</details>
8. Onde é decidido se o programa fala com a API do YouTube ou só envia para um endereço RTMP?
   <details><summary>Resposta</summary>No <code>Program.cs</code>, pelo valor de <code>Stream:Broadcast:Kind</code>, uma única vez, na partida. Ele registra <code>YouTubeBroadcastService</code> ou <code>RtmpBroadcastService</code> como <code>IBroadcastService</code>.</details>
9. O que ficou no `.env` depois de 2026-12-24, e o que saiu dele?
   <details><summary>Resposta</summary>Ficou o que é da máquina: <code>TZ</code>, <code>VNC_PASSWORD</code>, o endereço do site, a chave de transmissão e o tipo de destino. Saiu o que diz como o servidor é transmitido (mínimo de jogadores, tempos, atraso, título, privacidade), que agora vem do site no plano de transmissão, e saíram as três chaves do YouTube, que ficam no site; o programa recebe só um token de acesso.</details>
10. Você muda o atraso no site de 60 para 120 segundos durante uma transmissão. Quando ele passa a valer, e é preciso reiniciar o contêiner?
    <details><summary>Resposta</summary>Não é preciso reiniciar: o plano é relido a cada minuto. Mas a transmissão que está no ar fica com o atraso com que começou; os 120 segundos valem a partir da próxima.</details>
