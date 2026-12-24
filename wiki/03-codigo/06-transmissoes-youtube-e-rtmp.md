# Transmissões: YouTube e RTMP

[← Atraso e publicação](05-atraso-e-publicacao.md) · [Início](../README.md) · Próximo: [Diretor da sessão →](07-diretor-da-sessao.md)

Arquivos: [`Broadcasts/IBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs) · [`Broadcasts/RtmpBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/RtmpBroadcastService.cs) · [`Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) · [`Broadcasts/Models/`](../../src/L4D2MatchStream/Broadcasts/Models/) · [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** antes de enviar vídeo, o programa pergunta a um `IBroadcastService` "para onde eu mando?"; a versão `Rtmp` devolve um endereço fixo, e a versão `YouTube` cria uma transmissão nova no canal pela API, liga a ela a chave deste contêiner e devolve o endereço de ingestão.

> ⚠️ **Não testado contra o YouTube real.** Tudo o que esta página diz sobre o `YouTubeBroadcastService` foi conferido contra o **código** e contra os **testes unitários**, que usam um servidor HTTP de mentira. Nenhuma requisição deste programa chegou ao YouTube de verdade até 2026-12-23. O comportamento do lado do YouTube (quando a live entra no ar, o que acontece numa reconexão, o que o público vê) é o que a API documenta, **não** o que foi observado. A versão `Rtmp` foi a usada no teste do contêiner e no teste ponta a ponta.

## Para que serve

O [publicador](05-atraso-e-publicacao.md) só sabe enviar vídeo para um endereço RTMP. Alguém precisa lhe dar esse endereço, e, no caso do YouTube, alguém precisa **criar a live** (com título e privacidade) antes e **encerrá-la** depois. Esse alguém é o `IBroadcastService`.

```csharp
public interface IBroadcastService
{
    Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken);
    Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken);
}
```

| Método | Quando o diretor chama | O que devolve ou faz |
|---|---|---|
| `StartAsync` | O jogo entrou no servidor (`GoLiveAsync`) | Um `Broadcast`: o endereço para onde enviar e, se houver, o identificador da live |
| `EndAsync` | A fila esvaziou (`DrainingAsync`) ou o programa está parando | Encerra a live |

> 💡 **Analogia.** Pense num salão de festas. A versão `Rtmp` é ter a chave de um salão que é sempre o mesmo: você chega e entra. A versão `YouTube` é ligar para a administração a cada festa: "abra um evento com este nome, no meu salão de sempre", e no fim "pode fechar o evento". A analogia deixa de valer num ponto: no YouTube, o **evento** (a transmissão) e o **salão** (a chave de transmissão) são duas coisas separadas, criadas por chamadas separadas e ligadas por uma terceira.

## Tipos

```csharp
public class BroadcastDescription              // o pedido
{
    public required string Title { get; init; }
}

public class Broadcast                         // a resposta
{
    public string? Id { get; init; }
    public required string IngestUrl { get; init; }
}

public enum BroadcastKind { Rtmp, YouTube }
public enum BroadcastPrivacy { Public, Unlisted, Private }

public class YouTubeStream                     // uma chave de transmissão do canal
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string IngestUrl { get; init; }

    public static YouTubeStream From(JsonNode item) { ... }   // mais abaixo
}
```

| Campo | Significado |
|---|---|
| `BroadcastDescription.Title` | O título já pronto, com os placeholders trocados |
| `Broadcast.IngestUrl` | O endereço completo para o `ffmpeg` publicador, **incluindo a chave**. É um segredo |
| `Broadcast.Id` | O identificador da live no YouTube. `null` na versão `Rtmp`, que não tem live para encerrar |

## Qual das duas é usada

Decidido uma vez, no `Program.cs`:

```csharp
if (settings.Broadcast.Kind == BroadcastKind.YouTube)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>();
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();
```

| `Stream:Broadcast:Kind` | Implementação | Usada em |
|---|---|---|
| `Rtmp` (padrão do código) | `RtmpBroadcastService` | Teste do contêiner, teste ponta a ponta, desenvolvimento |
| `YouTube` (valor do modelo de `.env`) | `YouTubeBroadcastService` | Produção |

## `RtmpBroadcastService`: o caso simples

```csharp
public class RtmpBroadcastService(BroadcastSettings settings) : IBroadcastService
{
    public Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken)
    {
        var broadcast = new Broadcast
        {
            IngestUrl = settings.RtmpUrl
        };

        return Task.FromResult(broadcast);
    }

    public Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
```

Não faz nenhuma chamada de rede. Devolve `Stream:Broadcast:RtmpUrl` e ignora o título. `EndAsync` não faz nada: num servidor RTMP comum, a transmissão termina quando o envio para.

Serve para qualquer destino que aceite RTMP com um endereço fixo. Foi o que permitiu medir o atraso de ponta a ponta contra um servidor RTMP local, sem depender do YouTube.

## O vocabulário do YouTube: transmissão × chave

A API de lives do YouTube separa duas coisas que, na tela do YouTube Studio, parecem uma só:

| Na API | Nesta wiki | O que é | Quanto dura |
|---|---|---|---|
| `liveBroadcast` | **Transmissão** (a live) | O evento que o público abre: título, privacidade, página, vídeo gravado depois | Uma por partida |
| `liveStream` | **Chave de transmissão** | O ponto de entrada do vídeo: um endereço de ingestão + um nome secreto | Reutilizável: a mesma para todas as partidas deste contêiner |
| `bind` | **Ligar** | "O vídeo que chegar por esta chave pertence a esta transmissão" | Uma ligação por partida |

Daí o desenho do programa: **a chave é achada (ou criada uma vez); a transmissão é criada a cada partida.**

Os conceitos de RTMP e OAuth estão em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md); a preparação do canal e das credenciais, em [Canal do YouTube](../04-operacao/03-canal-do-youtube.md).

## `YouTubeBroadcastService.StartAsync`: quatro ou cinco requisições

```csharp
public async Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken)
{
    var token = await TokenAsync(cancellationToken);                                                   // 1
    var stream = await FindStreamAsync(token, cancellationToken) ?? await CreateStreamAsync(token, cancellationToken);   // 2 (e 3)
    var id = await CreateBroadcastAsync(token, description, cancellationToken);                        // 4
    var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

    await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);                         // 5

    return new Broadcast
    {
        Id = id,
        IngestUrl = stream.IngestUrl
    };
}
```

```mermaid
sequenceDiagram
    participant P as YouTubeBroadcastService
    participant G as oauth2.googleapis.com
    participant Y as www.googleapis.com/youtube/v3

    P->>G: 1. POST /token (refresh token)
    G-->>P: access_token
    P->>Y: 2. GET liveStreams?mine=true
    Y-->>P: as chaves do canal
    alt nenhuma chave com o nome configurado
        P->>Y: 3. POST liveStreams (cria a chave)
        Y-->>P: a chave nova
    end
    P->>Y: 4. POST liveBroadcasts (cria a transmissão)
    Y-->>P: id da transmissão
    P->>Y: 5. POST liveBroadcasts/bind (liga chave e transmissão)
    Y-->>P: ok
    Note over P: devolve Broadcast { Id, IngestUrl }
```

Com a chave já existente são **4** requisições; na primeira vez de um contêiner, **5**. Os testes conferem essa contagem (`Assert.HasCount(4, handler.Requests)`).

Nos exemplos abaixo, os valores entre `<...>` são segredos ou identificadores; os demais são os textos exatos que o código envia.

### 1. Trocar o refresh token por um access token

```csharp
private async Task<string> TokenAsync(CancellationToken cancellationToken)
{
    var form = new Dictionary<string, string>
    {
        ["client_id"] = settings.YouTube.ClientId,
        ["client_secret"] = settings.YouTube.ClientSecret,
        ["refresh_token"] = settings.YouTube.RefreshToken,
        ["grant_type"] = AppConsts.YouTubeRefreshGrant
    };

    using var request = new HttpRequestMessage(HttpMethod.Post, AppConsts.YouTubeTokenUrl);
    request.Content = new FormUrlEncodedContent(form);

    var answer = await SendAsync(request, cancellationToken);
    var token = answer["access_token"] ?? throw new JsonException("YouTube sent no access token.");

    return token.GetValue<string>();
}
```

```http
POST https://oauth2.googleapis.com/token
Content-Type: application/x-www-form-urlencoded

client_id=<...>&client_secret=<...>&refresh_token=<...>&grant_type=refresh_token
```

| Detalhe | Explicação |
|---|---|
| Corpo em formulário, não JSON | É o formato do OAuth 2 para esse pedido |
| Sem cabeçalho `Authorization` | Esta é a chamada que **obtém** a credencial. O teste `EveryCallCarriesTheAccessTokenOfTheRefreshToken` confere que o cabeçalho é nulo aqui |
| Só `access_token` é lido | O `expires_in` da resposta é ignorado. O programa não guarda o token: pede um novo a cada `StartAsync` e a cada `EndAsync` |

Por que não guardar o token? Um access token dura cerca de uma hora (o exemplo do teste traz `"expires_in": 3599`), e uma partida pode durar mais do que isso. O `EndAsync` pede o seu próprio token justamente porque o do começo da partida pode já ter vencido. São duas chamadas a mais por partida, em troca de nunca lidar com token vencido.

### 2. Achar a chave deste contêiner

```csharp
private async Task<YouTubeStream?> FindStreamAsync(string token, CancellationToken cancellationToken)
{
    var answer = await SendAsync(HttpMethod.Get, AppConsts.YouTubeOwnStreamsUrl, token, null, cancellationToken);
    var items = answer["items"]?.AsArray() ?? [];

    return items
        .OfType<JsonNode>()
        .Select(YouTubeStream.From)
        .FirstOrDefault(stream => stream.Title == settings.YouTube.StreamTitle);
}
```

```http
GET https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50
Authorization: Bearer <access token>
```

| Detalhe | Explicação |
|---|---|
| `mine=true` | As chaves do canal dono da credencial |
| `maxResults=50` | Até 50 chaves, numa página só. O código não pede a página seguinte |
| `stream.Title == settings.YouTube.StreamTitle` | A chave é achada **pelo nome**, com comparação exata (maiúsculas contam) |
| `FirstOrDefault` | A primeira que casar. Se não houver, `null`, e o `??` do `StartAsync` chama a criação |

É aqui que mora a configuração `Stream:Broadcast:YouTube:StreamTitle`. Ela é o **nome da chave** deste contêiner no canal (`servidor-1` no modelo de `.env`; `l4d2-match-stream` se você não configurar).

### 3. Criar a chave (só se não existir)

```csharp
var body = new JsonObject
{
    ["snippet"] = new JsonObject
    {
        ["title"] = settings.YouTube.StreamTitle
    },
    ["cdn"] = new JsonObject
    {
        ["ingestionType"] = AppConsts.YouTubeIngestionType,
        ["frameRate"] = AppConsts.YouTubeVariable,
        ["resolution"] = AppConsts.YouTubeVariable
    },
    ["contentDetails"] = new JsonObject
    {
        ["isReusable"] = true
    }
};

var answer = await SendAsync(HttpMethod.Post, AppConsts.YouTubeStreamsUrl, token, body, cancellationToken);

return YouTubeStream.From(answer);
```

```http
POST https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails
Authorization: Bearer <access token>
Content-Type: application/json

{
  "snippet": { "title": "servidor-1" },
  "cdn": { "ingestionType": "rtmp", "frameRate": "variable", "resolution": "variable" },
  "contentDetails": { "isReusable": true }
}
```

| Campo | Valor | Significado |
|---|---|---|
| `snippet.title` | O `StreamTitle` | O nome pelo qual a chave será achada da próxima vez |
| `cdn.ingestionType` | `rtmp` | O vídeo chega por RTMP |
| `cdn.frameRate`, `cdn.resolution` | `variable` | O YouTube aceita o que chegar, em vez de exigir um formato fixo |
| `contentDetails.isReusable` | `true` | A mesma chave pode ser ligada a uma transmissão depois da outra |

Esta requisição acontece **uma vez na vida** de cada contêiner (enquanto ninguém apagar a chave no canal).

### Ler a chave: `YouTubeStream.From`

O mesmo método lê um item da lista (passo 2) e a resposta da criação (passo 3):

```csharp
public static YouTubeStream From(JsonNode item)
{
    var ingestion = item["cdn"]?["ingestionInfo"];
    var address = ingestion?["rtmpsIngestionAddress"] ?? ingestion?["ingestionAddress"];   // (1)
    var name = ingestion?["streamName"];

    if (item["id"] is null || item["snippet"]?["title"] is null || address is null || name is null)   // (2)
        throw new JsonException("YouTube sent a stream without its address.");

    return new YouTubeStream
    {
        Id = item["id"]!.GetValue<string>(),
        Title = item["snippet"]!["title"]!.GetValue<string>(),
        IngestUrl = address.GetValue<string>() + AppConsts.IngestSeparator + name.GetValue<string>()   // (3)
    };
}
```

| # | Trecho | O que faz |
|---|---|---|
| 1 | `rtmpsIngestionAddress ?? ingestionAddress` | Prefere o endereço **RTMPS** (RTMP sobre TLS, cifrado). Só usa o RTMP simples se o outro não vier |
| 2 | A verificação | Sem identificador, título, endereço ou nome, lança `JsonException` |
| 3 | `endereço + "/" + nome` | O endereço de ingestão completo |

Com os dados do teste (fictícios): `rtmps://a.rtmps.youtube.com/live2` + `/` + `key-1` = `rtmps://a.rtmps.youtube.com/live2/key-1`. O `streamName` é a **chave de transmissão** de verdade: quem a tem pode enviar vídeo para o canal.

### 4. Criar a transmissão

```csharp
var now = time.GetUtcNow();
var privacy = settings.YouTube.Privacy.ToString();

var body = new JsonObject
{
    ["snippet"] = new JsonObject
    {
        ["title"] = description.Title,
        ["scheduledStartTime"] = now.ToString("O", CultureInfo.InvariantCulture)
    },
    ["status"] = new JsonObject
    {
        ["privacyStatus"] = privacy.ToLowerInvariant(),
        ["selfDeclaredMadeForKids"] = false
    },
    ["contentDetails"] = new JsonObject
    {
        ["enableAutoStart"] = true,
        ["enableAutoStop"] = true,
        ["enableDvr"] = true,
        ["latencyPreference"] = AppConsts.YouTubeLatency
    }
};

var answer = await SendAsync(HttpMethod.Post, AppConsts.YouTubeBroadcastsUrl, token, body, cancellationToken);
var id = answer["id"] ?? throw new JsonException("YouTube sent a broadcast without its identifier.");
```

```http
POST https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status,contentDetails
Authorization: Bearer <access token>
Content-Type: application/json

{
  "snippet": { "title": "Competitive 1 - Dark Carnival - 2026-12-23 20:00", "scheduledStartTime": "2026-12-23T20:00:00.0000000+00:00" },
  "status": { "privacyStatus": "public", "selfDeclaredMadeForKids": false },
  "contentDetails": { "enableAutoStart": true, "enableAutoStop": true, "enableDvr": true, "latencyPreference": "normal" }
}
```

(Título e horário fictícios, os mesmos do teste.)

| Campo | Valor | Significado, segundo a documentação da API |
|---|---|---|
| `snippet.title` | O título pronto | O nome da live |
| `snippet.scheduledStartTime` | Agora, em UTC, no formato ISO 8601 | A API exige um horário de início. "Agora" = começa já |
| `status.privacyStatus` | `public`, `unlisted` ou `private` | Quem pode ver. Vem de `Stream:Broadcast:YouTube:Privacy`, em minúsculas |
| `status.selfDeclaredMadeForKids` | `false` | Declaração obrigatória: o conteúdo não é feito para crianças |
| `contentDetails.enableAutoStart` | `true` | A live **entra no ar sozinha** quando o vídeo começa a chegar pela chave ligada |
| `contentDetails.enableAutoStop` | `true` | A live **termina sozinha** algum tempo depois de o vídeo parar de chegar |
| `contentDetails.enableDvr` | `true` | O público pode voltar no tempo durante a live |
| `contentDetails.latencyPreference` | `normal` | A latência normal do YouTube (não a baixa nem a ultrabaixa) |

Os dois `enableAuto...` são o que dispensa um operador: o programa não precisa dizer "entre no ar agora". Ele cria a transmissão e, cerca de um minuto depois, o vídeo atrasado começa a chegar.

Repare no que **não** está no corpo: nenhum pedido de atraso ao YouTube. O minuto de atraso é feito inteiro dentro do programa ([página 05](05-atraso-e-publicacao.md)).

### 5. Ligar a chave à transmissão

```http
POST https://www.googleapis.com/youtube/v3/liveBroadcasts/bind?part=id,contentDetails&id=<id da transmissão>&streamId=<id da chave>
Authorization: Bearer <access token>
```

Sem corpo: tudo vai na URL. A partir daqui, o que chegar pela chave pertence a esta transmissão. O teste `TheBroadcastUsesTheStreamOfTheChannelWithTheConfiguredTitle` confere os dois identificadores na URL.

## `EndAsync`: duas requisições

```csharp
public async Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (broadcast.Id is null)
        return;

    var token = await TokenAsync(cancellationToken);
    var completeUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeCompleteUrl, broadcast.Id);

    await SendAsync(HttpMethod.Post, completeUrl, token, null, cancellationToken);
}
```

```http
POST https://oauth2.googleapis.com/token                    (um token novo, como no passo 1)

POST https://www.googleapis.com/youtube/v3/liveBroadcasts/transition?part=id,status&broadcastStatus=complete&id=<id da transmissão>
Authorization: Bearer <access token>
```

`transition` com `broadcastStatus=complete` é o pedido "encerre esta live". A chave **não** é apagada nem desligada: fica no canal para a próxima partida.

## O envio comum: `SendAsync`

Todas as chamadas passam por dois métodos pequenos:

```csharp
private async Task<JsonNode> SendAsync(HttpMethod method, string url, string token, JsonObject? body, CancellationToken cancellationToken)
{
    using var request = new HttpRequestMessage(method, url);
    request.Headers.Authorization = new AuthenticationHeaderValue(AppConsts.YouTubeBearerScheme, token);   // "Bearer <token>"

    if (body is not null)
        request.Content = JsonContent.Create(body);

    return await SendAsync(request, cancellationToken);
}

private async Task<JsonNode> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
{
    using var response = await http.SendAsync(request, cancellationToken);

    var text = await response.Content.ReadAsStringAsync(cancellationToken);

    if (!response.IsSuccessStatusCode)
        throw new HttpRequestException($"YouTube answered {(int)response.StatusCode}: {text}");

    return JsonNode.Parse(text) ?? throw new JsonException("YouTube sent an empty answer.");
}
```

Ao contrário do `HubClient`, que engole os erros e devolve `null`, este serviço **lança**. A diferença é de propósito: "não consegui saber se há partida" tem uma resposta razoável (trate como se não houvesse); "não consegui criar a transmissão" não tem: sem endereço, não há para onde enviar.

A mensagem da exceção leva o **código** e o **corpo** da resposta. Como o YouTube explica os erros no corpo, o log passa a dizer o motivo. É o que o teste `AnErrorSaysWhatYouTubeAnswered` confere, com a mensagem de um canal sem lives liberadas: `The user is not enabled for live streaming.`

O que vai para o log é a **resposta**. A requisição, com os segredos, nunca é registrada.

### Quem trata cada erro

| Onde falhou | Exceção | Quem pega | Efeito |
|---|---|---|---|
| `StartAsync`, resposta sem sucesso (401, 403, 500...) | `HttpRequestException` | O `StreamWorker` | Erro no log. O diretor continua em `Starting` e tenta de novo na verificação seguinte (15 s) |
| `StartAsync`, resposta sem um campo esperado | `JsonException` | O `StreamWorker` | Idem |
| `EndAsync`, resposta sem sucesso | `HttpRequestException` | O `StreamDirector` (`EndBroadcastAsync`) | Aviso `The broadcast could not be ended` e a sessão segue para `Idle`. Não trava a próxima partida |
| Qualquer chamada, sem resposta em 100 s | `TaskCanceledException` (tempo limite padrão do `HttpClient`) | **Ninguém** | Veja o aviso em [Inicialização — `StreamWorker`](01-inicializacao-e-configuracao.md): encerra o laço, e o host do .NET para o programa. A reação do host foi reproduzida num programa de teste à parte; no programa real, contra o YouTube, não testado |

> ⚠️ **Atenção (leitura do código, não testado).** `StartAsync` não é "tudo ou nada". Se a transmissão for criada (passo 4) e a ligação (passo 5) falhar, a exceção sobe e, 15 s depois, o diretor chama `StartAsync` de novo, que cria **outra** transmissão. A primeira fica no canal, sem vídeo. O mesmo vale se o `ffmpeg` da captura falhar ao iniciar logo depois.

## O ciclo de vida de uma transmissão

```mermaid
stateDiagram-v2
    [*] --> Criada: 4. liveBroadcasts (insert)
    Criada --> Ligada: 5. bind com a chave
    Ligada --> NoAr: o vídeo chega pela chave (enableAutoStart)
    NoAr --> Encerrada: transition complete (EndAsync)
    NoAr --> Encerrada: o vídeo para de chegar (enableAutoStop)
    Encerrada --> [*]

    note right of Ligada
        Dura cerca de um minuto:
        o primeiro segmento só é enviado
        depois do atraso
    end note
```

Os estados `Criada` e `Ligada` são efeito das chamadas do programa. `NoAr` e a segunda seta para `Encerrada` acontecem **dentro do YouTube**: o programa não os provoca nem os observa.

Na linha do tempo de uma sessão:

| Momento | O programa | A transmissão no YouTube |
|---|---|---|
| O jogo entra no servidor | `StartAsync`: 4 ou 5 requisições | Criada e ligada à chave |
| Cerca de 1 min depois | O publicador envia o primeiro segmento | Entra no ar sozinha (esperado; não testado) |
| Durante a partida | Só vídeo; **nenhuma** chamada à API | No ar |
| A partida acaba | Para a captura; a fila drena por cerca de 1 min | No ar, mostrando o último minuto |
| A fila esvaziou | Fecha o publicador; `EndAsync`: 2 requisições | Encerrada |

Durante a partida inteira, o programa não fala com a API do YouTube. Uma falha da API no meio da live não afeta o envio do vídeo.

## O título e os placeholders

O título não é montado nesta pasta, e sim no `StreamDirector`, logo antes de chamar `StartAsync`:

```csharp
private string Title()
{
    var localNow = time.GetLocalNow();
    var date = localNow.ToString(AppConsts.TitleDateFormat, CultureInfo.InvariantCulture);
    var withServer = broadcastSettings.Title.Replace(AppConsts.ServerPlaceholder, server?.Name);
    var withCampaign = withServer.Replace(AppConsts.CampaignPlaceholder, server?.Campaign);

    return withCampaign.Replace(AppConsts.DatePlaceholder, date);
}
```

Com o molde padrão `{server} - {campaign} - {date}`:

| Placeholder | Trocado por | Exemplo (fictício) |
|---|---|---|
| `{server}` | `Server.Name`, como veio do site | `Competitive 1` |
| `{campaign}` | `Server.Campaign` | `Dark Carnival` |
| `{date}` | A hora **local** no formato `yyyy-MM-dd HH:mm` | `2026-12-23 20:00` |

Resultado: `Competitive 1 - Dark Carnival - 2026-12-23 20:00`.

| Detalhe | Explicação |
|---|---|
| O servidor e a campanha são os do **momento em que a partida foi detectada** | O diretor guarda o `ServerSummary` ao sair de `Idle`. Se a campanha mudar durante a live, o título não muda: ele é enviado uma vez, na criação |
| A hora é **local** | `time.GetLocalNow()`. O fuso vem da variável `TZ` do contêiner (`America/Sao_Paulo` no modelo). Sem `TZ`, a data sai em UTC |
| A data usa cultura invariante | O formato não muda com o idioma do sistema |
| Um valor ausente apaga o placeholder | Se o site não mandar a campanha, `{campaign}` vira vazio: `Competitive 1 -  - 2026-12-23 20:00` |
| Já o `scheduledStartTime` é em **UTC** | São dois relógios para dois usos: um para pessoas lerem, outro para a API |

## Privacidade

`Stream:Broadcast:YouTube:Privacy` é o enum `BroadcastPrivacy`. O texto enviado é o nome do valor em minúsculas:

| Configuração | Enviado | Quem vê |
|---|---|---|
| `Public` (padrão) | `public` | Todos |
| `Unlisted` | `unlisted` | Quem tiver o endereço |
| `Private` | `private` | Só o dono do canal e quem ele convidar |

Para os primeiros testes contra o YouTube real, `Unlisted` ou `Private` evitam que uma live de teste apareça para os inscritos do canal.

## Uma chave por contêiner: `StreamTitle`

Um canal aceita várias lives ao mesmo tempo (até 10 fluxos ativos, segundo a ficha do projeto). Por isso dois servidores de jogo podem dividir **um** canal. Mas cada contêiner precisa da **sua** chave:

```mermaid
flowchart LR
    subgraph Canal["Um canal do YouTube"]
        K1["chave 'servidor-1'"] --- B1["transmissão da partida do servidor 1"]
        K2["chave 'servidor-2'"] --- B2["transmissão da partida do servidor 2"]
    end
    C1["contêiner servidor-1<br/>StreamTitle=servidor-1"] -->|RTMPS| K1
    C2["contêiner servidor-2<br/>StreamTitle=servidor-2"] -->|RTMPS| K2
```

| Situação | O que acontece |
|---|---|
| Cada contêiner com o seu `StreamTitle` | Cada um acha (ou cria) a sua chave e envia por ela |
| Dois contêineres com o **mesmo** `StreamTitle` | Os dois acham a mesma chave e enviam vídeo para o mesmo ponto de entrada. É o erro que a configuração existe para evitar |
| Ninguém configura `StreamTitle` | Todos usam o padrão `l4d2-match-stream`: o caso acima |

Duas lives simultâneas no mesmo canal ainda **não foram testadas**.

## 🧪 Experimente

**1. Rode os testes e leia as requisições neles.** O arquivo de teste é a melhor documentação executável desta página:

```bash
dotnet test --filter "FullyQualifiedName~YouTubeBroadcastServiceTests"
```

Saída real (2026-12-23): `Passed!  - Failed: 0, Passed: 6`.

**2. Mude uma constante e veja qual teste protege o quê.** Numa cópia local, troque `YouTubeLatency = "normal"` por `"low"` em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) e rode de novo. Deve falhar `TheBroadcastStartsAndStopsByItselfWithNormalLatency`, e só ele. Desfaça a mudança.

**3. Entenda o servidor HTTP de mentira.** Abra [`Fakes/FakeHttpHandler.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeHttpHandler.cs). São 41 linhas: uma fila de respostas (`Answer`) e uma lista das requisições recebidas (`Requests`). Depois leia o teste `AStreamIsCreatedWhenTheChannelHasNone` e responda: por que ele enfileira **cinco** respostas e os outros, quatro?

**4. Use a versão `Rtmp`.** O teste do contêiner roda o programa com `Kind = Rtmp` contra um servidor RTMP local: veja o experimento 4 da [página 05](05-atraso-e-publicacao.md).

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Uma interface com duas implementações | O programa inteiro pôde ser testado de ponta a ponta sem YouTube. O `StreamDirector` não sabe qual está em uso |
| Chamadas HTTP diretas, sem biblioteca do Google | O projeto tem só dois pacotes (`Hosting` e `Http`). São seis tipos de chamada, todos visíveis em 150 linhas |
| Um canal para vários servidores, uma chave por contêiner | Está na ficha: um canal aguenta várias lives ao mesmo tempo |
| Chave **reutilizável**, achada pelo nome | Nenhum identificador do YouTube precisa ser guardado em arquivo: o contêiner pode ser recriado do zero e reencontra a sua chave |
| Transmissão nova a cada partida | Cada partida vira um vídeo próprio no canal, com o seu título |
| `enableAutoStart` e `enableAutoStop` | Ninguém precisa "apertar o botão" de entrar no ar; e, se o programa morrer sem encerrar, a live não fica aberta para sempre |
| Token novo a cada uso | Nunca há token vencido para tratar |
| Erro ao **encerrar** vira aviso | Uma live que o YouTube se recusa a encerrar não pode impedir a partida seguinte |
| Preferência por RTMPS | O vídeo e a chave trafegam cifrados |

A ficha de fatos não registra alternativas avaliadas para esta parte.

## Perguntas "e se...?"

Todas as respostas sobre o `YouTubeBroadcastService` são leitura do código; nenhuma foi observada contra o YouTube real.

| E se... | Resposta |
|---|---|
| O refresh token for revogado ou vencer? | O passo 1 recebe um erro; `HttpRequestException` com o corpo da resposta vai para o log a cada 15 s enquanto houver partida. Nenhuma transmissão é criada. O jogo fica aberto no servidor, sem captura |
| O canal não tiver lives liberadas? | O YouTube recusa com 403, e a mensagem aparece no log (teste `AnErrorSaysWhatYouTubeAnswered`). A liberação de lives num canal novo leva até 24 h |
| Alguém apagar a chave no YouTube Studio? | Na partida seguinte o passo 2 não a encontra, e o passo 3 cria outra com o mesmo nome |
| Houver duas chaves com o mesmo nome no canal? | Vale a primeira que o YouTube listar |
| O canal tiver mais de 50 chaves? | Só a primeira página é lida. Se a chave deste contêiner não estiver nela, o programa cria outra a cada partida |
| Uma das chaves listadas vier sem endereço ou sem nome? | `YouTubeStream.From` lança `JsonException` ao ler esse item, e a busca inteira falha, mesmo que a chave certa esteja na lista (os itens depois da chave encontrada não chegam a ser lidos) |
| A partida durar 3 horas? | Nada muda: não há chamada à API durante a partida, e o `EndAsync` pede um token novo |
| O YouTube recusar o encerramento? | Aviso no log, sessão encerrada do lado do programa (teste `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne`). Se a live chegou a entrar no ar, o `enableAutoStop` deve encerrá-la quando o vídeo parar |
| O publicador não conseguir enviar nada (rede fora)? | A transmissão foi criada e ligada, mas nunca recebe vídeo. No fim, o programa pede o encerramento de uma live que nunca entrou no ar; o que o YouTube responde a isso não foi testado |
| O programa for morto sem chance de encerrar? | A live fica como estava. Se estava no ar, depende do `enableAutoStop` |
| `Kind` for `Rtmp` e `RtmpUrl` estiver vazio? | `StartAsync` devolve um endereço vazio. O `ffmpeg` publicador falha ao abrir e o publicador tenta de novo a cada 2 s, com um aviso por tentativa |
| O título passar do tamanho que o YouTube aceita? | O programa não valida o título. O YouTube responderia com erro no passo 4, tratado como qualquer falha de `StartAsync` |

## Testes do módulo

### `YouTubeBroadcastServiceTests` — 6 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs). O serviço é criado com um `HttpClient` sobre o `FakeHttpHandler`, credenciais fictícias (`client-1`, `secret-1`, `refresh-1`), privacidade `Unlisted` e um relógio parado em 2026-12-23 20:00 UTC.

| Teste | Respostas enfileiradas | O que prova |
|---|---|---|
| `TheBroadcastUsesTheStreamOfTheChannelWithTheConfiguredTitle` | token; lista com **duas** chaves (`Another stream` e `l4d2-match-stream`); transmissão; ligação | Escolhe a chave pelo título, e não a primeira da lista. Devolve o endereço **RTMPS** + `/key-1`. Faz exatamente 4 requisições. A URL da ligação leva `id=broadcast-1` e `streamId=stream-1` |
| `AStreamIsCreatedWhenTheChannelHasNone` | token; lista vazia; chave criada; transmissão; ligação | A terceira requisição é um `POST` com o título `l4d2-match-stream` e `isReusable: true` |
| `TheBroadcastStartsAndStopsByItselfWithNormalLatency` | token; lista; transmissão; ligação | O corpo da criação: título, `scheduledStartTime` = `2026-12-23T20:00:00.0000000+00:00`, `privacyStatus` = `unlisted`, `enableAutoStart` e `enableAutoStop` verdadeiros, `latencyPreference` = `normal` |
| `EveryCallCarriesTheAccessTokenOfTheRefreshToken` | idem | O pedido de token leva `refresh_token=refresh-1` e `client_id=client-1` no corpo e **não** leva `Authorization`. As outras chamadas levam `Bearer token-1` |
| `EndingCompletesTheBroadcast` | token; resposta do encerramento | A URL tem `liveBroadcasts/transition`, `broadcastStatus=complete` e `id=broadcast-1` |
| `AnErrorSaysWhatYouTubeAnswered` | 403 com uma mensagem de erro | `StartAsync` lança `HttpRequestException` cuja mensagem contém `403` e o texto do YouTube |

O que esses testes garantem: **o programa envia o que o código diz que envia**. O que eles não garantem: que o YouTube aceite essas requisições e reaja como esperado. Isso só o teste contra o serviço real dirá.

### O resto

| O quê | Como é exercitado |
|---|---|
| `RtmpBroadcastService` | Sem teste unitário (são 22 linhas sem lógica). Usado no teste do contêiner e no teste ponta a ponta |
| O título | `StreamDirectorTests.TheTitleHasTheServerTheCampaignAndTheDate`: o título começa com `Competitive 1 - Dark Carnival - 2026-12-23 ` (a hora depende do fuso da máquina que roda o teste) |
| O encerramento que falha | `StreamDirectorTests.ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne`, com o `FakeBroadcastService` configurado para lançar `HttpRequestException("YouTube answered 403.")` |
| Uma transmissão por partida | `StreamDirectorTests.ANewMatchGetsANewBroadcast`: duas partidas, dois títulos registrados |

## ✅ Autoavaliação

1. Qual é a diferença entre "transmissão" e "chave de transmissão", e qual das duas é criada a cada partida?
   <details><summary>Resposta</summary>A transmissão (<code>liveBroadcast</code>) é o evento que o público abre, com título e privacidade. A chave (<code>liveStream</code>) é o ponto de entrada do vídeo. A transmissão é criada a cada partida; a chave é reutilizada, e só é criada se não existir uma com o nome configurado.</details>
2. Quantas requisições `StartAsync` faz, e do que depende o número?
   <details><summary>Resposta</summary>Quatro quando a chave já existe (token, lista de chaves, criação da transmissão, ligação); cinco quando precisa criar a chave.</details>
3. Onde está, nas requisições ao YouTube, o pedido de 1 minuto de atraso?
   <details><summary>Resposta</summary>Em lugar nenhum. O atraso é feito inteiro pelo programa, na fila de segmentos. O YouTube recebe o vídeo já atrasado.</details>
4. Por que `EndAsync` pede um access token novo, em vez de usar o do `StartAsync`?
   <details><summary>Resposta</summary>Porque o serviço não guarda token, e o do começo provavelmente já venceu: um access token dura cerca de uma hora, e a partida pode durar mais.</details>
5. Dois contêineres dividem um canal e os dois ficaram com `StreamTitle` padrão. O que acontece?
   <details><summary>Resposta</summary>Os dois acham a mesma chave (<code>l4d2-match-stream</code>) e enviam vídeo para o mesmo ponto de entrada. Cada contêiner precisa de um <code>StreamTitle</code> diferente.</details>
6. O YouTube responde 403 ao pedido de encerramento. O programa fica preso?
   <details><summary>Resposta</summary>Não. O <code>StreamDirector</code> captura a <code>HttpRequestException</code>, registra um aviso e volta para <code>Idle</code>, pronto para a próxima partida.</details>
7. O que, nesta página, foi verificado contra o YouTube de verdade?
   <details><summary>Resposta</summary>Nada. As requisições foram verificadas por testes unitários contra um servidor HTTP de mentira. O teste contra o serviço real ainda não foi feito.</details>
