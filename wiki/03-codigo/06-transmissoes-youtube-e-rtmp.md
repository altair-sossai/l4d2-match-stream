# Transmissões: YouTube e RTMP

[← Atraso e publicação](05-atraso-e-publicacao.md) · [Início](../README.md) · Próximo: [Diretor da sessão →](07-diretor-da-sessao.md)

Arquivos: [`Broadcasts/IBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs) · [`Broadcasts/RtmpBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/RtmpBroadcastService.cs) · [`Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) · [`Broadcasts/BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs) · [`Broadcasts/Models/`](../../src/L4D2MatchStream/Broadcasts/Models/) · [`Broadcasts/Enums/BroadcastStage.cs`](../../src/L4D2MatchStream/Broadcasts/Enums/BroadcastStage.cs) · [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** antes de enviar vídeo, o programa pergunta a um `IBroadcastService` "para onde eu mando?"; a versão `Rtmp` devolve um endereço fixo, e a versão `YouTube` pede ao site um token de acesso, cria uma transmissão nova no canal pela API, liga a ela a chave de stream deste servidor, devolve o endereço de ingestão e, durante a partida, **reescreve o título e a descrição** quando o programa pede. Desde a noite de 2026-12-25, ele também responde a uma pergunta ("o YouTube já está tocando esta transmissão?") e atende a um pedido ("deixe este vídeo tocar em outros sites"), e uma classe vizinha, o `BroadcastAnnouncer`, usa os dois para **dizer ao site qual vídeo está no ar**. Três comportamentos são mais novos: uma transmissão criada que não pôde ser ligada à chave é apagada (só testes unitários; **não visto no YouTube de verdade**); o encerramento pergunta primeiro o estado da transmissão (a que nunca entrou no ar é apagada, a que já acabou fica como está); e a pergunta continua uma vez por minuto com a transmissão no ar, para o programa perceber quando o YouTube a encerra sozinho e seguir a partida numa transmissão nova (desde 2027-01-01, no máximo três transmissões por partida). Os dois últimos foram **vistos no YouTube de verdade em 2027-01-01**, numa [live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01).

> ⚠️ **Visto contra o YouTube real em poucas transmissões, todas de 2026-12-25.** Tudo o que esta página diz sobre o `YouTubeBroadcastService` foi conferido contra o **código** e contra os **testes unitários**, que usam um servidor HTTP de mentira. Até a noite de 2026-12-24, nenhuma requisição deste programa tinha chegado ao YouTube de verdade. Nessa data as credenciais foram criadas e conferidas à mão (o *refresh token* do canal, lendo o canal pela API: [Canal do YouTube](../04-operacao/03-canal-do-youtube.md)). No mesmo dia as credenciais **saíram do programa**: hoje o site as guarda e entrega ao programa só um token de acesso. A mudança foi publicada no fim de 2026-12-24 (site v0.10.92, imagem nova na máquina; o site em produção é hoje o v0.10.96), e à noite o dono do projeto digitou as chaves no site: o pedido de token respondeu `200`. **O que a produção mostrou nessa noite:** com uma partida de verdade no servidor, o programa pediu a criação da transmissão 31 vezes, uma por minuto, e o YouTube recusou todas com `403 livePermissionBlocked` (`The user is blocked from live streaming`), porque as lives do canal só foram liberadas às 22:00. **Nenhuma transmissão foi criada** nessa noite ([O que a produção mostrou](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). **A primeira live de verdade** saiu na manhã de 2026-12-25, em produção: criar a transmissão, ligá-la à chave de stream, entrar no ar, mudar o título (a campanha entrou no título alguns minutos depois do começo) e encerrar **funcionaram contra o serviço real**, e a gravação, de 56 min, ficou no canal ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). Num teste em produção do mesmo dia (13:19 a 13:31, um jogador, alguns minutos), o programa abriu e encerrou sozinho mais uma transmissão; esta página não tira dele nenhuma conclusão nova sobre o YouTube ([o teste](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). O que a primeira live **não** mostrou continua **não testado**, menos as duas lives ao mesmo tempo, vistas em 2026-12-26: o YouTube recusando ou não respondendo no meio de uma live, uma queda de conexão durante uma live de verdade, o placar no título depois de um mapa terminar e o conteúdo da descrição (os dois últimos não foram registrados). O que acontece do lado do YouTube numa reconexão continua sendo o que a API documenta, **não** o que foi observado. Na noite de 2026-12-25, com transmissões públicas de verdade, a pergunta "já está no ar?" e o pedido de incorporação também foram vistos contra o serviço real ([o teste de produção da noite](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). Em 2027-01-01, numa live de teste, o serviço real mostrou mais três coisas: o apagar de uma transmissão que nunca entrou no ar, a resposta `complete` depois de ele encerrar sozinho uma transmissão sem vídeo, e a transmissão nova que segue ([a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)). A versão `Rtmp` foi a usada no teste do contêiner e no teste ponta a ponta.

## Para que serve

O [publicador](05-atraso-e-publicacao.md) só sabe enviar vídeo para um endereço RTMP. Alguém precisa lhe dar esse endereço, e, no caso do YouTube, alguém precisa **criar a live** (com título, descrição e privacidade) antes, **mudar o título e a descrição** enquanto ela acontece e **encerrá-la** depois. Esse alguém é o `IBroadcastService`.

```csharp
public interface IBroadcastService
{
    Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken);
    Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken);
    Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken);
    Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken);
    Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken);
}
```

| Método | Quem chama, e quando | O que devolve ou faz |
|---|---|---|
| `StartAsync` | O diretor, quando o jogo está no servidor com o mapa carregado (`GoLiveAsync`). Recebe o **plano de transmissão** ([página 02](02-hub-e-deteccao-de-partida.md)), de onde saem a privacidade e o nome da chave de stream | Um `Broadcast`: o endereço para onde enviar e, se houver, o identificador da live |
| `UpdateAsync` | O `BroadcastJournal`, quando o título ou a descrição mudou e o atraso já passou ([página 12](12-titulo-e-descricao-da-transmissao.md)) | Troca o título e a descrição da live que está no ar |
| `LiveStatusAsync` (noite de 2026-12-25) | O `BroadcastAnnouncer`: a cada anúncio (20 s) enquanto ainda não sabe que a transmissão entrou no ar nem quando o vídeo começou; depois disso, uma vez por minuto ([a seção dele](#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)) | Um `LiveStatus`: até onde a transmissão foi (`Stage`: por vir, no ar, encerrada ou desconhecido) e a que horas o vídeo começou (`StartedAt`). Não muda nada no YouTube |
| `AllowOnOtherSitesAsync` (noite de 2026-12-25) | O `BroadcastAnnouncer`, a partir da primeira resposta de que a transmissão está no ar, a cada anúncio, até dar certo (no máximo cinco vezes) ([a seção dele](#allowonothersitesasync-três-requisições)) | Pede ao YouTube que o vídeo possa tocar em outros sites. Lança `HttpRequestException` se o YouTube recusar ou responder sem atender |
| `EndAsync` | O diretor, quando a fila esvaziou (`DrainingAsync`), quando o programa está parando ou quando o YouTube encerrou a transmissão no meio da partida (`StartOverAsync`) | Pergunta ao YouTube o estado da live e, conforme a resposta, a encerra, a apaga (a que nunca entrou no ar) ou a deixa como está (a que já acabou) |

> 💡 **Analogia.** Pense num salão de festas. A versão `Rtmp` é ter a chave de um salão que é sempre o mesmo: você chega e entra. A versão `YouTube` é ligar para a administração a cada festa: "abra um evento com este nome, no meu salão de sempre", e no fim "pode fechar o evento". A analogia deixa de valer num ponto: no YouTube, o **evento** (a transmissão) e o **salão** (a chave de stream) são duas coisas separadas, criadas por chamadas separadas e ligadas por uma terceira.

> 📝 **Dois nomes parecidos.** Desde 2026-12-24 esta wiki reserva **chave de transmissão** para a chave do programa no site (`Stream:Hub:Key`, gerada na aba **Chave de transmissão** do servidor de jogo). A chave do YouTube, que esta página chamava assim, passou a ser **chave de stream** (ou só "chave", quando o contexto é o YouTube). As duas se encontram nesta página: a primeira é o que o programa mostra ao site para receber o token de acesso; a segunda é o que ele recebe do YouTube para enviar o vídeo.

## Tipos

```csharp
public record BroadcastDescription             // o pedido
{
    public required string Title { get; init; }
    public required string Text { get; init; }
}

public class Broadcast                         // a resposta
{
    public string? Id { get; init; }
    public DateTimeOffset? ScheduledAt { get; init; }
    public required string IngestUrl { get; init; }
}

public enum BroadcastKind { Rtmp, YouTube }
public enum BroadcastPrivacy { Public, Unlisted, Private }

public class YouTubeStream                     // uma chave de stream do canal
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string IngestUrl { get; init; }

    public static YouTubeStream From(JsonNode item) { ... }   // mais abaixo
}
```

| Campo | Significado |
|---|---|
| `BroadcastDescription.Title` | O título já pronto, com os placeholders trocados, sem `<` nem `>` e com no máximo 100 caracteres |
| `BroadcastDescription.Text` | A descrição já pronta, com no máximo 5000 caracteres |
| `Broadcast.IngestUrl` | O endereço completo para o `ffmpeg` publicador, **incluindo a chave**. É um segredo |
| `Broadcast.Id` | O identificador da live no YouTube. `null` na versão `Rtmp`, que não tem live para encerrar nem para mudar |
| `Broadcast.ScheduledAt` | O horário de início que foi enviado ao criar a live. O YouTube exige o mesmo horário de volta a cada mudança de título. `null` na versão `Rtmp` |

`BroadcastDescription` é um **`record`**, e não uma `class`, por um motivo prático: dois `record` com o mesmo título e o mesmo texto são **iguais** para o `==`. O `BroadcastJournal` compara descrições o tempo todo ("o que eu quero escrever é diferente do que já escrevi?"), e com `record` essa comparação é por conteúdo, sem código a mais.

Quem **monta** o título e o texto não é esta pasta de serviços, e sim duas classes vizinhas, `BroadcastWriter` e `BroadcastJournal`, que têm uma página própria: [Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md).

## Qual das duas é usada

Decidido uma vez, no `Program.cs`:

```csharp
if (settings.Broadcast.Kind == BroadcastKind.YouTube)
    builder.Services.AddHttpClient<IBroadcastService, YouTubeBroadcastService>(client =>
    {
        client.Timeout = AppConsts.YouTubeTimeout;
        client.MaxResponseContentBufferSize = AppConsts.YouTubeResponseMaxBytes;
    });
else
    builder.Services.AddSingleton<IBroadcastService, RtmpBroadcastService>();
```

O `client.Timeout` é de 2026-12-24: cada chamada ao YouTube tem **30 segundos** (`AppConsts.YouTubeTimeout`) para responder. Até então o cliente esperava os 100 s padrão do `HttpClient`, e um passo do diretor podia ficar parado esse tempo todo. O `MaxResponseContentBufferSize` limita uma resposta do YouTube a 1 MB (`AppConsts.YouTubeResponseMaxBytes`), como o cliente do site: uma resposta maior falha como um pedido recusado (`HttpRequestException`). Esse limite não tem teste unitário: ele é posto no `Program.cs`, que nenhum teste monta.

| `Stream:Broadcast:Kind` | Implementação | Usada em |
|---|---|---|
| `Rtmp` (padrão do código) | `RtmpBroadcastService` | Teste do contêiner, teste ponta a ponta, desenvolvimento |
| `YouTube` (valor do modelo de `.env`) | `YouTubeBroadcastService` | Produção |

`Kind` é uma das poucas coisas da transmissão que **continuam** na máquina: é uma decisão de montagem (qual classe registrar), tomada antes de o programa falar com o site. O resto (título, privacidade, atraso, quem é o servidor) vem no plano.

## `RtmpBroadcastService`: o caso simples

```csharp
public class RtmpBroadcastService(BroadcastSettings settings) : IBroadcastService
{
    public Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
    {
        var broadcast = new Broadcast
        {
            IngestUrl = settings.RtmpUrl
        };

        return Task.FromResult(broadcast);
    }

    public Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.FromResult(new LiveStatus());
    }

    public Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
```

Não faz nenhuma chamada de rede. Devolve `Stream:Broadcast:RtmpUrl` e ignora o plano, o título e a descrição. `UpdateAsync` e `EndAsync` não fazem nada: um servidor RTMP comum não tem título para mudar, e a transmissão termina quando o envio para. `LiveStatusAsync` responde sempre um `LiveStatus` vazio (fora do ar): o modo de teste não tem vídeo no YouTube, e por isso o site nunca é avisado de vídeo nenhum. `AllowOnOtherSitesAsync`, da mesma noite, também não faz nada.

> ⚠️ **Atenção.** Com `Kind = Rtmp`, o título e a descrição continuam sendo **calculados**: o `BroadcastJournal` chama `UpdateAsync`, que não faz nada, e registra no log `The title of the broadcast became "..."`. É assim que dá para ver o título funcionando sem YouTube: só o log o mostra.

Serve para qualquer destino que aceite RTMP com um endereço fixo. Foi o que permitiu medir o atraso de ponta a ponta contra um servidor RTMP local, sem depender do YouTube.

## O vocabulário do YouTube: transmissão × chave

A API de lives do YouTube separa duas coisas que, na tela do YouTube Studio, parecem uma só:

| Na API | Nesta wiki | O que é | Quanto dura |
|---|---|---|---|
| `liveBroadcast` | **Transmissão** (a live) | O evento que o público abre: título, privacidade, página, vídeo gravado depois | Uma por partida |
| `liveStream` | **Chave de stream** | O ponto de entrada do vídeo: um endereço de ingestão + um nome secreto | Reutilizável: a mesma para todas as partidas deste servidor de jogo |
| `bind` | **Ligar** | "O vídeo que chegar por esta chave pertence a esta transmissão" | Uma ligação por partida |

Daí o desenho do programa: **a chave é achada (ou criada uma vez); a transmissão é criada a cada partida.**

Os conceitos de RTMP e OAuth estão em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md); a preparação do canal e das credenciais, em [Canal do YouTube](../04-operacao/03-canal-do-youtube.md).

## `YouTubeBroadcastService.StartAsync`: quatro ou cinco requisições

```csharp
public async Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
{
    var token = await TokenAsync(cancellationToken);                                                   // 1
    var stream = await FindStreamAsync(token, plan.Server, cancellationToken) ?? await CreateStreamAsync(token, plan.Server, cancellationToken);   // 2 (e 3)
    var scheduledAt = time.GetUtcNow();
    var id = await CreateBroadcastAsync(token, plan.Privacy, description, scheduledAt, cancellationToken);   // 4
    var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

    try
    {
        await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);                     // 5
    }
    catch (HttpRequestException)
    {
        // Whoever asked for the broadcast never learns of one that failed here, and asks for another: each try would leave one more on the channel, waiting for a video that never comes.
        try
        {
            await DeleteAsync(id, token, cancellationToken);                                           // 6, só quando a 5 falha

            logger.LogInformation("The broadcast that could not be bound to its stream was removed from YouTube.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The broadcast that could not be bound to its stream stays on the channel: {Message}", exception.Message);
        }

        throw;
    }

    return new Broadcast
    {
        Id = id,
        ScheduledAt = scheduledAt,
        IngestUrl = stream.IngestUrl
    };
}
```

O horário de início (`scheduledAt`) é lido **uma vez**, aqui, e guardado no `Broadcast` devolvido. Ele vai no corpo da criação e, depois, no corpo de cada mudança de título. Do plano, o serviço usa dois campos: `plan.Server` (o nome da chave de stream) e `plan.Privacy`.

O `try` em volta da requisição 5 fecha um vazamento. Se a ligação falhar (uma recusa do YouTube, ou uma resposta que demora, que o `SendAsync` também transforma em `HttpRequestException`), a transmissão que acabou de ser criada é **apagada** (`DeleteAsync`) e a falha da ligação é lançada de novo, com o `throw;`: o diretor espera o minuto dele e tenta outra vez, como sempre fez. Antes, cada tentativa deixava no canal uma transmissão agendada, à espera de um vídeo que nunca chegaria. Se o próprio apagar falhar, a falha vai para o log como aviso e **não** toma o lugar da falha da ligação: quem chamou continua vendo o que a ligação respondeu. Dois casos ainda deixam uma transmissão para trás: a criação cuja **resposta** se perde (o programa nunca fica sabendo o identificador) e o programa parado no meio da ligação (um cancelamento não é uma `HttpRequestException`). Os testes são `ABroadcastThatCannotBeBoundToItsStreamIsRemoved` e `ABroadcastThatCannotBeRemovedStillFailsWithWhatTheBindAnswered`. Contra o YouTube de verdade isto **não foi visto**: uma ligação que falha não se provoca de fora ([Pontos de atenção, item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã)).

```mermaid
sequenceDiagram
    participant P as YouTubeBroadcastService
    participant S as Site (L4D2 PlayStats Hub)
    participant G as Google (OAuth)
    participant Y as www.googleapis.com/youtube/v3

    P->>S: 1. POST api/broadcast/youtube-token, com a chave de transmissão
    S->>G: refresh token + client secret (guardados no site)
    G-->>S: token de acesso (cerca de 1 h)
    S-->>P: accessToken
    P->>Y: 2. GET liveStreams?mine=true
    Y-->>P: as chaves do canal
    alt nenhuma chave com o nome do servidor
        P->>Y: 3. POST liveStreams (cria a chave)
        Y-->>P: a chave nova
    end
    P->>Y: 4. POST liveBroadcasts (cria a transmissão)
    Y-->>P: id da transmissão
    P->>Y: 5. POST liveBroadcasts/bind (liga chave e transmissão)
    alt a ligação deu certo
        Y-->>P: ok
        Note over P: devolve Broadcast { Id, ScheduledAt, IngestUrl }
    else a ligação falhou
        P->>Y: 6. DELETE liveBroadcasts (apaga a transmissão criada)
        Note over P: lança de novo a falha da ligação
    end
```

Com a chave já existente são **4** requisições: **uma ao site** (o token) e **três ao YouTube**. Na primeira vez de um servidor de jogo, **5** (quatro ao YouTube). Uma ligação que falha custa mais uma, a que apaga a transmissão. Os testes conferem as duas contas separadamente: `Assert.AreEqual(1, hub.TokenReads)` para o site e `Assert.HasCount(3, handler.Requests)` para o YouTube.

Nos exemplos abaixo, os valores entre `<...>` são segredos ou identificadores; os demais são os textos exatos que o código envia.

### 1. Pedir o token de acesso ao site

```csharp
private async Task<string> TokenAsync(CancellationToken cancellationToken)
{
    var token = await hub.YouTubeTokenAsync(cancellationToken) ?? throw new HttpRequestException("The site gave no access to YouTube.");

    return token.AccessToken;
}
```

```http
POST https://<endereço do site>/api/broadcast/youtube-token
Authorization: <id público do servidor>:<segredo>
```

```json
{ "accessToken": "<token de acesso>", "expiresInSeconds": 3599 }
```

Até a manhã de 2026-12-24 este método tinha quinze linhas: montava um formulário com `client_id`, `client_secret` e `refresh_token`, tirados do `.env`, e o enviava ao Google. Hoje ele tem duas, e **o programa não conhece mais nenhuma dessas três credenciais**. Quem fala com o Google é o site.

| Quem | O que guarda | O que faz |
|---|---|---|
| O site | O Client ID, o Client secret e o Refresh token do canal, em **Administração > Configurações > Transmissões**. O client secret e o refresh token ficam criptografados no banco | A cada pedido do programa, troca o refresh token por um token de acesso no Google e o devolve. Não guarda o token entre um pedido e outro |
| O programa | Só a **chave de transmissão** (`Stream:Hub:Key`) | Pede o token ao site (o método `YouTubeTokenAsync` do `HubClient`, [página 02](02-hub-e-deteccao-de-partida.md)) e o usa nas chamadas ao YouTube |

O que o site responde, e o que o programa faz com cada resposta:

| Resposta do site | Quando | No programa |
|---|---|---|
| `200` com `accessToken` e `expiresInSeconds` | O Google aceitou | O `accessToken` é usado. O `expiresInSeconds` **não é lido** (a classe `YouTubeToken` só tem `AccessToken`) |
| `401` com `{ "error": ... }` | A chave de transmissão falta, está errada ou foi trocada no site | `YouTubeTokenAsync` devolve `null` |
| `409` com `{ "error": "NotConfigured" }` | Falta alguma das três credenciais nas configurações do site | `null` |
| `502` com `{ "error": "Refused" }` | O Google recusou as credenciais, ou o site não conseguiu falar com o Google | `null` |
| Nenhuma em 10 s (`Stream:Hub:Timeout`) | O site demorou | `null` |

Todo `null` vira a mesma exceção: `HttpRequestException("The site gave no access to YouTube.")`. O **motivo** não está nela: está uma linha acima no log, no aviso do `HubClient` (`The site answered Conflict for .../api/broadcast/youtube-token.`). E **nada é pedido ao YouTube** (teste `WithoutTheAccessOfTheSiteNothingIsAskedOfYouTube`).

| Detalhe | Explicação |
|---|---|
| `POST` sem corpo | O site sabe qual é o servidor pela chave. Não há nada a enviar (teste `TheAccessToYouTubeIsAskedWithTheKey`) |
| O token **não** é guardado | O serviço pede um novo a cada `StartAsync`, a cada `UpdateAsync` e a cada `EndAsync`. Do lado do site também não há cache: cada pedido do programa vira um pedido ao Google |
| O que chega à máquina é só o token de acesso | Ele vale cerca de uma hora. O refresh token, que não vence sozinho, e o client secret nunca saem do site |

Por que não guardar o token? Um token de acesso dura cerca de uma hora (o exemplo do teste traz `"expiresInSeconds": 3599`), e uma partida pode durar mais do que isso. O `EndAsync` pede o seu próprio token justamente porque o do começo da partida pode já ter vencido. São chamadas a mais por partida, em troca de nunca lidar com token vencido.

> 💡 **Analogia.** O refresh token é a **chave-mestra** do canal; o token de acesso é um **crachá de visitante** que vale uma hora. Antes, a chave-mestra ficava numa gaveta da máquina que roda o Steam e o jogo. Agora ela fica no cofre da portaria (o site), e a máquina recebe um crachá por vez, mostrando a sua chave de transmissão. A analogia deixa de valer num ponto: quem tem a chave de transmissão pode pedir **quantos crachás quiser**. Ela continua sendo um segredo; a diferença é que trocá-la é um clique no site (**Gerar uma chave de transmissão**), e não uma autorização nova no Google.

> ⚠️ **Pouco testado contra o Google.** A troca feita pelo site (refresh token → token de acesso) tem teste unitário no site, e o pedido do programa ao site tem teste unitário aqui. O caminho com o Google de verdade foi visto na noite de 2026-12-24, em produção: o pedido de token respondeu `200`. O que se fez com esse token, nessa noite, foi pedir a criação de uma transmissão que o YouTube recusou, com as lives do canal ainda bloqueadas. Um token usado numa chamada que dá certo só foi visto em 2026-12-25, na primeira live de verdade: a criação, a ligação com a chave de stream, a mudança de título e o encerramento deram certo, cada um com o token pedido ao site. Uma recusa do Google ao site (refresh token revogado ou vencido) continua **não observada**. Desde a v0.10.94 o site guarda o acesso em memória até 5 minutos antes de vencer, em vez de perguntar ao Google a cada pedido.

### 2. Achar a chave deste contêiner

```csharp
private async Task<YouTubeStream?> FindStreamAsync(string token, string title, CancellationToken cancellationToken)
{
    var items = await ItemsAsync(AppConsts.YouTubeOwnStreamsUrl, token, cancellationToken);

    return items
        .Select(YouTubeStream.From)
        .FirstOrDefault(stream => stream.Title == title);
}

private async Task<List<JsonNode>> ItemsAsync(string url, string token, CancellationToken cancellationToken)
{
    var answer = await SendAsync(HttpMethod.Get, url, token, null, cancellationToken);
    var items = answer["items"]?.AsArray() ?? [];

    return items
        .OfType<JsonNode>()
        .ToList();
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
| `stream.Title == title` | A chave é achada **pelo nome**, com comparação exata (maiúsculas contam). O `title` é o `plan.Server` que o `StartAsync` passou |
| `FirstOrDefault` | A primeira que casar. Se não houver, `null`, e o `??` do `StartAsync` chama a criação |
| `ItemsAsync` | Pede com um `GET` e devolve a lista `items` da resposta: uma resposta sem a lista vale como lista vazia, e os itens vazios ficam de fora. As três leituras do serviço passam por ele: esta, a de [`LiveStatusAsync`](#livestatusasync-duas-requisições) e a de [`AllowOnOtherSitesAsync`](#allowonothersitesasync-três-requisições), que antes repetiam essas linhas |

O **nome da chave** no canal é o identificador público do servidor de jogo no site (o campo `server` do plano; `competitive-1` nos testes). Até a manhã de 2026-12-24 era uma configuração à parte, `Stream:Broadcast:YouTube:StreamTitle`, com o padrão `l4d2-match-stream`. Ela foi apagada: o nome agora vem de quem já é único por definição.

### 3. Criar a chave (só se não existir)

```csharp
var body = new JsonObject
{
    ["snippet"] = new JsonObject
    {
        ["title"] = title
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
  "snippet": { "title": "competitive-1" },
  "cdn": { "ingestionType": "rtmp", "frameRate": "variable", "resolution": "variable" },
  "contentDetails": { "isReusable": true }
}
```

| Campo | Valor | Significado |
|---|---|---|
| `snippet.title` | O identificador público do servidor (`plan.Server`) | O nome pelo qual a chave será achada da próxima vez |
| `cdn.ingestionType` | `rtmp` | O vídeo chega por RTMP |
| `cdn.frameRate`, `cdn.resolution` | `variable` | O YouTube aceita o que chegar, em vez de exigir um formato fixo |
| `contentDetails.isReusable` | `true` | A mesma chave pode ser ligada a uma transmissão depois da outra |

Esta requisição acontece **uma vez na vida** de cada servidor de jogo (enquanto ninguém apagar a chave no canal, e enquanto o identificador público do servidor não mudar).

### Ler a chave: `YouTubeStream.From`

O mesmo método lê um item da lista (passo 2) e a resposta da criação (passo 3):

```csharp
public static YouTubeStream From(JsonNode item)
{
    var ingestion = item["cdn"]?["ingestionInfo"];
    var address = ingestion?["rtmpsIngestionAddress"] ?? ingestion?["ingestionAddress"];   // (1)
    var name = ingestion?["streamName"];

    if (item["id"] is null || item["snippet"]?["title"] is null || address is null || name is null)   // (2)
        throw new HttpRequestException("YouTube sent a stream without its address.");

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
| 2 | A verificação | Sem identificador, título, endereço ou nome, lança `HttpRequestException` (era `JsonException` até 2026-12-24; veja [Todas as falhas viram `HttpRequestException`](#todas-as-falhas-viram-httprequestexception)) |
| 3 | `endereço + "/" + nome` | O endereço de ingestão completo |

Com os dados do teste (fictícios): `rtmps://a.rtmps.youtube.com/live2` + `/` + `key-1` = `rtmps://a.rtmps.youtube.com/live2/key-1`. O `streamName` é a **chave de stream** de verdade: quem a tem pode enviar vídeo para o canal.

### 4. Criar a transmissão

```csharp
// CreateBroadcastAsync(token, privacy, description, scheduledAt, cancellationToken): privacy é o plan.Privacy
var status = privacy.ToString();

var body = new JsonObject
{
    ["snippet"] = Snippet(description, scheduledAt),
    ["status"] = new JsonObject
    {
        ["privacyStatus"] = status.ToLowerInvariant(),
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
var id = answer["id"] ?? throw new HttpRequestException("YouTube sent a broadcast without its identifier.");
```

A parte `snippet` é montada por um método privado, usado aqui e na atualização ([`UpdateAsync`](#updateasync-duas-requisições)). Até 2026-12-24 as três linhas dele estavam escritas nos dois lugares:

```csharp
private static JsonObject Snippet(BroadcastDescription description, DateTimeOffset scheduledAt)
{
    return new JsonObject
    {
        ["title"] = description.Title,
        ["description"] = description.Text,
        ["scheduledStartTime"] = scheduledAt.ToString(AppConsts.YouTubeDateFormat, CultureInfo.InvariantCulture)
    };
}
```

`AppConsts.YouTubeDateFormat` vale `"O"`, o formato de ida e volta do .NET (ISO 8601 com sete casas de fração de segundo e o deslocamento), que é o que aparece no corpo abaixo.

```http
POST https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status,contentDetails
Authorization: Bearer <access token>
Content-Type: application/json

{
  "snippet": {
    "title": "Dark Carnival | Competitive 1",
    "description": "Competitive 1\nhttps://stats.example.com/servers/competitive-1",
    "scheduledStartTime": "2026-12-23T20:00:00.0000000+00:00"
  },
  "status": { "privacyStatus": "public", "selfDeclaredMadeForKids": false },
  "contentDetails": { "enableAutoStart": true, "enableAutoStop": true, "enableDvr": true, "latencyPreference": "normal" }
}
```

(Título, descrição e horário fictícios. No começo de uma transmissão ainda não há partida terminada: o título tem só a campanha e o servidor, e a descrição tem só o nome do servidor e o endereço da página dele no site.)

| Campo | Valor | Significado, segundo a documentação da API |
|---|---|---|
| `snippet.title` | O título pronto | O nome da live |
| `snippet.description` | A descrição pronta | O texto abaixo do vídeo |
| `snippet.scheduledStartTime` | Agora, em UTC, no formato ISO 8601 | A API exige um horário de início. "Agora" = começa já |
| `status.privacyStatus` | `public`, `unlisted` ou `private` | Quem pode ver. Vem do campo `privacy` do plano, em minúsculas |
| `status.selfDeclaredMadeForKids` | `false` | Declaração obrigatória: o conteúdo não é feito para crianças |
| `contentDetails.enableAutoStart` | `true` | A live **entra no ar sozinha** quando o vídeo começa a chegar pela chave ligada |
| `contentDetails.enableAutoStop` | `true` | A live **termina sozinha** algum tempo depois de o vídeo parar de chegar |
| `contentDetails.enableDvr` | `true` | O público pode voltar no tempo durante a live |
| `contentDetails.latencyPreference` | `normal` | A latência normal do YouTube (não a baixa nem a ultrabaixa) |

Os dois `enableAuto...` são o que dispensa um operador: o programa não precisa dizer "entre no ar agora". Ele cria a transmissão e, cerca de um minuto depois, o vídeo atrasado começa a chegar.

Repare no que **não** está no corpo: nenhum pedido de atraso ao YouTube. O minuto de atraso é feito inteiro dentro do programa ([página 05](05-atraso-e-publicacao.md)).

Também **não** há `contentDetails.enableEmbed`, o campo que pediria a incorporação (o vídeo tocando em outros sites) já na criação. Na noite de 2026-12-25 o programa chegou a mandá-lo (pull request #12), e o YouTube recusou a transmissão **inteira**: `400 invalidEmbedSetting` ("Embed setting was invalid"). Nenhuma transmissão começou com essa versão. O pedido passou a ser feito depois, no vídeo, por [`AllowOnOtherSitesAsync`](#allowonothersitesasync-três-requisições). O teste `TheBroadcastIsCreatedWithoutAskingForEmbedding` confere que o campo não vai no corpo.

### 5. Ligar a chave à transmissão

```http
POST https://www.googleapis.com/youtube/v3/liveBroadcasts/bind?part=id,contentDetails&id=<id da transmissão>&streamId=<id da chave>
Authorization: Bearer <access token>
```

Sem corpo: tudo vai na URL. A partir daqui, o que chegar pela chave pertence a esta transmissão. O teste `TheBroadcastUsesTheStreamOfTheChannelNamedAfterTheServer` confere os dois identificadores na URL.

Quando esta requisição falha, a transmissão do passo 4 é apagada antes de a falha subir:

```http
DELETE https://www.googleapis.com/youtube/v3/liveBroadcasts?id=<id da transmissão>
Authorization: Bearer <access token>
```

Pela referência da API, o YouTube responde a um apagar que deu certo com `204`, sem conteúdo; o `SendAsync` lê essa resposta como um objeto vazio. É o que o servidor de mentira dos testes responde. O YouTube de verdade aceitou um apagar em 2027-01-01 ([a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)); o código da resposta não fica no log.

## `UpdateAsync`: duas requisições

Esta é a chamada nova de 2026-12-24. Ela troca o título e a descrição de uma transmissão que já existe. Repare que ela **não recebe o plano**: não precisa do nome da chave nem da privacidade, que já ficaram definidos na criação.

```csharp
public async Task UpdateAsync(Broadcast broadcast, BroadcastDescription description, CancellationToken cancellationToken)
{
    if (broadcast.Id is null || broadcast.ScheduledAt is null)      // (1)
        return;

    var token = await TokenAsync(cancellationToken);                // (2)
    var scheduledAt = broadcast.ScheduledAt.Value;

    var body = new JsonObject
    {
        ["id"] = broadcast.Id,                                      // (3)
        ["snippet"] = Snippet(description, scheduledAt)             // (4)
    };

    await SendAsync(HttpMethod.Put, AppConsts.YouTubeSnippetUrl, token, body, cancellationToken);   // (5)
}
```

```http
POST https://<endereço do site>/api/broadcast/youtube-token   (um token novo, como no passo 1)

PUT https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet
Authorization: Bearer <access token>
Content-Type: application/json

{
  "id": "<id da transmissão>",
  "snippet": {
    "title": "Dark Carnival 812 x 640 | Competitive 1",
    "description": "Competitive 1\nhttps://stats.example.com/servers/competitive-1\n\nDark Carnival | 812 x 640\n...",
    "scheduledStartTime": "2026-12-23T20:00:00.0000000+00:00"
  }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `if (broadcast.Id is null \|\| broadcast.ScheduledAt is null) return` | Uma transmissão que não é do YouTube não tem o que mudar | É o teste `ABroadcastThatIsNotOfYouTubeIsNotChanged`: nenhuma requisição é feita |
| 2 | `TokenAsync` | Um token de acesso novo, pedido ao site | A mudança pode acontecer horas depois da criação; o token do começo já venceu |
| 3 | `["id"] = broadcast.Id` | Diz **qual** transmissão mudar | Numa atualização, o identificador vai no corpo |
| 4 | `Snippet(description, scheduledAt)`, que põe o `scheduledStartTime` | O **mesmo** horário enviado na criação, pelo mesmo método que montou o corpo dela | A API de atualização exige esse campo sempre que a parte `snippet` é enviada. Sem ele, o YouTube recusa. Por isso o `Broadcast` guarda `ScheduledAt` |
| 5 | `PUT ...liveBroadcasts?part=id,snippet` | Atualiza só a parte `snippet` | `part=id,snippet` diz ao YouTube que só o título, a descrição e o horário estão no corpo. Privacidade e demais opções ficam como estavam |

| Pergunta | Resposta |
|---|---|
| Quanto custa em cota? | Pela tabela oficial de custos consultada em 2026-12-24, `liveBroadcasts.update` custa **1 unidade** (das 10.000 por dia do projeto). Veja [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api) |
| Com que frequência é chamada? | No máximo **uma vez a cada 30 segundos**, e só quando o que há para escrever é diferente do que já foi escrito. Na prática: quando um mapa termina ou a campanha muda |
| O que acontece se o YouTube recusar, demorar demais ou responder algo ilegível? | `SendAsync` lança `HttpRequestException`, nos três casos. Quem pega é o `BroadcastJournal`: vira um aviso no log, e a mesma mudança é tentada de novo 30 s depois. A live e o envio do vídeo não são afetados |
| E se o **site** não der o token? | A mesma coisa: `TokenAsync` lança `HttpRequestException("The site gave no access to YouTube.")`, o `BroadcastJournal` registra o aviso e tenta de novo 30 s depois |
| O título ainda pode "contar o que o público não viu"? | Não: quem decide **quando** chamar é o `BroadcastJournal`, que segura cada mudança pelo atraso da transmissão |
| Foi testado contra o YouTube? | **Em parte.** Na primeira live de verdade (2026-12-25) o título ganhou o nome da campanha alguns minutos depois do começo. O placar no título depois de um mapa terminar e o conteúdo da descrição não foram registrados |

## `EndAsync`: duas ou três requisições

```csharp
public async Task EndAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (broadcast.Id is null)
        return;

    var token = await TokenAsync(cancellationToken);
    var status = await StatusAsync(broadcast.Id, token, cancellationToken);              // (1)

    // YouTube has nothing to finish in a broadcast it never played. Left as upcoming, it would keep the stream of the server, where the next match sends its video.
    if (status.Stage == BroadcastStage.Upcoming)                                          // (2)
    {
        await DeleteAsync(broadcast.Id, token, cancellationToken);

        logger.LogInformation("The broadcast never went on the air and was removed from YouTube.");

        return;
    }

    if (status.Stage == BroadcastStage.Over)                                              // (3)
        return;

    var completeUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeCompleteUrl, broadcast.Id);

    await SendAsync(HttpMethod.Post, completeUrl, token, null, cancellationToken);        // (4)
}
```

Até esta revisão o método pedia o encerramento sem perguntar nada. Agora ele pergunta primeiro o estado da transmissão, com a mesma leitura do [`LiveStatusAsync`](#livestatusasync-duas-requisições) (o método privado `StatusAsync`), e a resposta decide o resto:

```http
POST https://<endereço do site>/api/broadcast/youtube-token   (um token novo, como no passo 1)

GET https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status&id=<id da transmissão>
Authorization: Bearer <access token>
```

| O que o YouTube responde (`lifeCycleStatus`) | `Stage` | O que o `EndAsync` faz | Requisição |
|---|---|---|---|
| `created` ou `ready`: a transmissão nunca entrou no ar | `Upcoming` | **Apaga** a transmissão e registra `The broadcast never went on the air and was removed from YouTube.` | `DELETE ...liveBroadcasts?id=<id da transmissão>` |
| `complete`: a transmissão já acabou | `Over` | Nada | Nenhuma |
| Qualquer outra coisa: `live`, `liveStarting`, `testStarting`, `testing`, `revoked`, ou uma transmissão que o YouTube não conhece | `Live` ou `Unknown` | Pede o encerramento, como antes | `POST ...liveBroadcasts/transition?part=id,status&broadcastStatus=complete&id=<id da transmissão>` |

`transition` com `broadcastStatus=complete` é o pedido "encerre esta live". A chave **não** é apagada nem desligada: fica no canal para a próxima partida.

Por que apagar a que nunca entrou no ar: o YouTube não tem o que encerrar numa transmissão que nunca tocou, e, deixada como agendada, ela continuaria ligada à chave do servidor, por onde a partida seguinte manda o vídeo. Só os dois estados que dizem com todas as letras "nunca entrou no ar" levam ao apagar: **o programa nunca apaga uma transmissão que pode estar no ar**. A que já acabou é o caso do YouTube que encerrou a transmissão sozinho (`enableAutoStop`): pedir `complete` de novo só renderia uma recusa.

Se o YouTube não responder à pergunta, o `EndAsync` falha com a `HttpRequestException` de sempre: o diretor registra `The broadcast could not be ended: ...` e não tenta de novo, como já acontecia com um `complete` recusado.

Os testes: `EndingCompletesABroadcastThatIsOnTheAir`, `EndingRemovesABroadcastThatNeverWentOnTheAir` (dois casos: `created` e `ready`), `EndingLeavesABroadcastYouTubeAlreadyEndedAsItIs` e `EndingNeverRemovesABroadcastThatMayBeOnTheAir` (dois casos: `testing` e `liveStarting`). No YouTube de verdade, até 2026-12-31, o que tinha sido visto era o encerramento de antes desta mudança (o `complete` de uma transmissão no ar, sem a pergunta). **Em 2027-01-01 o YouTube aceitou apagar uma transmissão que nunca entrou no ar**, criada e ligada à chave 16 s antes ([a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)); o log não diz qual estado ele respondeu (`created` ou `ready`), nem o código da resposta. A referência da API descreve o método, mas não diz em que estados ele é aceito (o erro que ela nomeia para a recusa é `liveBroadcastDeletionNotAllowed`).

## `LiveStatusAsync`: duas requisições

Esta é uma chamada da noite de 2026-12-25, publicada nessa mesma noite com o nome `IsLiveAsync`. Em 2026-12-29 ela passou a responder também **a que horas o vídeo começou**, para os clipes do site ([abaixo](#onde-o-vídeo-está-num-momento-da-partida)). Ela não muda nada no YouTube: só pergunta "até onde esta transmissão foi, e desde quando está no ar?". Até esta revisão a resposta era um sim ou não (`IsLive`); hoje é um de quatro valores (`Stage`), porque o encerramento e o anunciador precisam distinguir a transmissão que ainda não começou da que já acabou. Quem pergunta é o [`BroadcastAnnouncer`](#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar), antes de dizer ao site qual vídeo mostrar.

A pergunta existe por causa do atraso. A transmissão é **criada** quando o jogo entra no servidor, mas o primeiro segmento só é enviado um atraso depois, e é a chegada do vídeo que a põe no ar (`enableAutoStart`). Nesse meio-tempo o identificador já existe, e o vídeo ainda não toca.

```csharp
public async Task<LiveStatus> LiveStatusAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (broadcast.Id is null)                                       // (1)
        return new LiveStatus();

    var token = await TokenAsync(cancellationToken);                // (2)

    return await StatusAsync(broadcast.Id, token, cancellationToken);
}

private async Task<LiveStatus> StatusAsync(string id, string token, CancellationToken cancellationToken)
{
    var statusUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeStatusUrl, id);
    var items = await ItemsAsync(statusUrl, token, cancellationToken);   // (3) e (4)

    var item = items.FirstOrDefault();
    var lifeCycle = item?["status"]?["lifeCycleStatus"]?.GetValue<string>();
    var startTime = item?["snippet"]?["actualStartTime"]?.GetValue<string>();
    var hasStartTime = DateTimeOffset.TryParse(startTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var startedAt);

    // Only what YouTube says in so many words moves a broadcast: one that is starting, or that YouTube does not know, is neither upcoming nor over.
    var stage = lifeCycle switch                                    // (5)
    {
        AppConsts.YouTubeCreatedStatus or AppConsts.YouTubeReadyStatus => BroadcastStage.Upcoming,
        AppConsts.YouTubeLiveStatus => BroadcastStage.Live,
        AppConsts.YouTubeCompleteStatus => BroadcastStage.Over,
        _ => BroadcastStage.Unknown
    };

    return new LiveStatus
    {
        Stage = stage,
        StartedAt = hasStartTime ? startedAt : null                 // (6)
    };
}
```

A leitura mora no método privado `StatusAsync` porque o [`EndAsync`](#endasync-duas-ou-três-requisições) faz a mesma pergunta, com o token que já tem.

```http
POST https://<endereço do site>/api/broadcast/youtube-token   (um token novo, como no passo 1)

GET https://www.googleapis.com/youtube/v3/liveBroadcasts?part=id,snippet,status&id=<id da transmissão>
Authorization: Bearer <access token>
```

A resposta, na forma que o teste usa:

```json
{ "items": [ { "id": "<id da transmissão>", "snippet": { "actualStartTime": "2026-12-23T20:01:12Z" }, "status": { "lifeCycleStatus": "live" } } ] }
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `if (broadcast.Id is null) return new LiveStatus()` | Uma transmissão que não é do YouTube não está no ar em lugar nenhum (um `LiveStatus` vazio tem `Stage` `Unknown`, o primeiro valor do enum) | É o teste `ABroadcastThatIsNotOfYouTubeIsNotAskedAbout`: nenhuma requisição chega ao YouTube |
| 2 | `TokenAsync` | Um token de acesso novo, pedido ao site | Como em todo método deste serviço. O site entrega o acesso que guardou enquanto ele vale (desde a v0.10.94) |
| 3 | `GET ...liveBroadcasts?part=id,snippet,status&id=<id>` (`AppConsts.YouTubeStatusUrl`) | Lê as partes `status` e `snippet` de **uma** transmissão, a deste contêiner | É uma leitura: nada no canal muda. Passa pelo [`ItemsAsync`](#2-achar-a-chave-deste-contêiner) e, por ele, pelo mesmo `SendAsync` das outras chamadas, e falha do mesmo jeito (`HttpRequestException`) |
| 4 | `answer["items"]?.AsArray() ?? []`, dentro do `ItemsAsync` | Uma resposta sem a transmissão vale como "não está no ar" | É o teste `ABroadcastYouTubeDoesNotKnowIsNotLive`, com a resposta `{ "items": [] }` |
| 5 | `lifeCycle switch { ... }` | Traduz o texto do YouTube para o `BroadcastStage` do programa | Só o que o YouTube diz com todas as letras move a transmissão: `created` e `ready` são `Upcoming`, `live` é `Live`, `complete` é `Over`. Todo o resto, incluída a transmissão que o YouTube não conhece, é `Unknown`, e com `Unknown` ninguém apaga, encerra antes da hora nem começa outra transmissão |
| 6 | `actualStartTime` | A hora em que o YouTube pôs o vídeo no ar, ou seja, o segundo zero do vídeo | Sem ela `StartedAt` fica `null`: o vídeo é anunciado do mesmo jeito, só sem a posição (2026-12-29) |

Os oito estados que a API tem, e que o teste `YouTubeSaysHowFarTheBroadcastWent` confere, um por linha de dados (ele tomou o lugar do `ABroadcastIsLiveOnlyWhenYouTubePlaysIt`, que conferia quatro):

| `lifeCycleStatus` | O que quer dizer, pela documentação da API (lida em 2026-12-31) | `Stage` |
|---|---|---|
| `created` | Criada, com as configurações incompletas | `Upcoming` |
| `ready` | Criada e pronta, à espera do vídeo | `Upcoming` |
| `testStarting` | Em passagem para o teste | `Unknown` |
| `testing` | Em teste, visível só para quem transmite | `Unknown` |
| `liveStarting` | Em passagem para o ar | `Unknown` |
| `live` | No ar | `Live` |
| `complete` | Encerrada | `Over` |
| `revoked` | Removida por uma ação administrativa | `Unknown` |

| Pergunta | Resposta |
|---|---|
| Quanto custa em cota? | É o método `liveBroadcasts.list`. Pela tabela oficial de custos consultada em 2026-12-24, todos os métodos de `liveBroadcasts` custam **1 unidade**, leitura ou escrita. Veja [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api) |
| Com que frequência é chamada? | No máximo uma vez a cada **20 segundos** (`AppConsts.OnAirReportInterval`) **até a primeira resposta `live` com a hora do começo**; em `Live` o diretor só chama o anunciador nas verificações do jogo (15 s por padrão), então essas perguntas saem a cada 30 s. Daí em diante, **uma vez por minuto** (`AppConsts.OnAirStatusInterval`) enquanto a transmissão durar: é o que deixa o programa perceber que o YouTube a encerrou sozinho. Uma partida de 3 horas gasta cerca de 180 unidades só nisso ([a conta](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api)). Quantas perguntas uma transmissão de verdade gasta **não foi medido** |
| O que acontece se o YouTube recusar, demorar demais ou responder algo ilegível? | `SendAsync` lança `HttpRequestException`. Quem pega é o `BroadcastAnnouncer`: vira um aviso no log, e a pergunta é feita de novo no anúncio seguinte. A live e o envio do vídeo não são afetados |
| E se o **site** não der o token? | A mesma coisa: `TokenAsync` lança `HttpRequestException("The site gave no access to YouTube.")`, e o anunciador registra o mesmo aviso, com essa mensagem |
| E com `Kind = Rtmp`? | `RtmpBroadcastService.LiveStatusAsync` devolve um `LiveStatus` vazio sem rede nenhuma. Na prática nem é chamado: o anunciador desiste antes, porque a transmissão não tem `Id` |
| Foi testado contra o YouTube? | **Sim**, na noite de 2026-12-25, em produção: o programa perguntou, o YouTube respondeu `live`, e o site foi avisado. Quantas perguntas saíram antes disso não foi contado ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)) |

## `AllowOnOtherSitesAsync`: três requisições

Chamada da noite de 2026-12-25. É o pedido "deixe este vídeo tocar em outros sites": a **incorporação**, de que o site precisa para mostrar a transmissão dentro da página ao vivo do servidor. Quem pede é o [`BroadcastAnnouncer`](#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar), depois de o YouTube responder que a transmissão está no ar.

Ela mexe no **vídeo** (o recurso `videos` da API), e não na transmissão (`liveBroadcasts`). O identificador é o mesmo.

```csharp
public async Task AllowOnOtherSitesAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (broadcast.Id is null)                                       // (1)
        return;

    var token = await TokenAsync(cancellationToken);                // (2)
    var videoUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeVideoUrl, broadcast.Id);
    var items = await ItemsAsync(videoUrl, token, cancellationToken);   // (3)
    var video = items.FirstOrDefault() ?? throw new HttpRequestException("YouTube does not know the video of the broadcast.");   // (4)
    var status = video["status"]?.AsObject() ?? [];

    if (status["privacyStatus"] is null)                            // (5)
        throw new HttpRequestException("YouTube sent the video of the broadcast without its privacy.");

    var wish = new JsonObject
    {
        ["selfDeclaredMadeForKids"] = false
    };

    // YouTube takes what is left out of the status as a wish for its default, so what the channel chose goes back as it was read.
    foreach (var field in AppConsts.YouTubeVideoStatusFields)       // (6)
        if (status[field] is { } value)
            wish[field] = value.DeepClone();

    wish["embeddable"] = true;                                      // (7)

    var body = new JsonObject
    {
        ["id"] = broadcast.Id,
        ["status"] = wish
    };

    var changed = await SendAsync(HttpMethod.Put, AppConsts.YouTubeVideoStatusUrl, token, body, cancellationToken);   // (8)
    var embeddable = changed["status"]?["embeddable"]?.GetValue<bool>() ?? false;

    // YouTube answers a wish it does not grant as if it had: the answer tells what the video became.
    if (!embeddable)                                                // (9)
        throw new HttpRequestException("YouTube answered without allowing the video on other sites.");
}
```

```http
POST https://<endereço do site>/api/broadcast/youtube-token   (um token novo, como no passo 1)

GET https://www.googleapis.com/youtube/v3/videos?part=id,status&id=<id da transmissão>
Authorization: Bearer <access token>

PUT https://www.googleapis.com/youtube/v3/videos?part=id,status
Authorization: Bearer <access token>
Content-Type: application/json

{
  "id": "<id da transmissão>",
  "status": { "selfDeclaredMadeForKids": false, "privacyStatus": "unlisted", "license": "creativeCommon", "publicStatsViewable": false, "embeddable": true }
}
```

(Os valores de `privacyStatus`, `license` e `publicStatsViewable` são os do teste: no pedido de verdade vão os que o `GET` trouxe.)

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `if (broadcast.Id is null) return` | Uma transmissão que não é do YouTube não tem vídeo para mudar | Nenhuma requisição sai |
| 2 | `TokenAsync` | Um token de acesso novo, pedido ao site | Um por chamada: as duas requisições ao YouTube usam o mesmo |
| 3 | `GET ...videos?part=id,status&id=<id>` (`AppConsts.YouTubeVideoUrl`), pelo `ItemsAsync` | Lê o estado do vídeo | É daqui que saem os valores que voltam no `PUT` |
| 4 | `FirstOrDefault() ?? throw` | Um vídeo que o YouTube não conhece não é mudado | `YouTube does not know the video of the broadcast.`, e só uma requisição sai (teste `AVideoYouTubeDoesNotKnowIsNotChanged`) |
| 5 | `status["privacyStatus"] is null` | Sem a privacidade do vídeo, nada é enviado | `YouTube sent the video of the broadcast without its privacy.` (teste `AVideoWithoutItsPrivacyIsNotChanged`) |
| 6 | `foreach (var field in AppConsts.YouTubeVideoStatusFields)` | Copia para o pedido o que o canal escolheu para o vídeo: `privacyStatus`, `license`, `publicStatsViewable` e `selfDeclaredMadeForKids` | É o comentário do código: o YouTube toma o que falta no `status` como um pedido do padrão dele. `selfDeclaredMadeForKids` começa em `false` e só muda se o vídeo lido trouxer o campo |
| 7 | `wish["embeddable"] = true` | O pedido em si | É o campo `status.embeddable` do vídeo |
| 8 | `PUT ...videos?part=id,status` (`AppConsts.YouTubeVideoStatusUrl`) | Envia o estado de volta, com a incorporação ligada | É o método `videos.update` da API |
| 9 | `if (!embeddable) throw` | Lê a resposta: sem `embeddable: true` nela, o pedido não foi atendido | O YouTube responde 200 também a um pedido que não atende. `YouTube answered without allowing the video on other sites.` (teste `AnAnswerThatLeavesTheVideoOffOtherSitesIsARefusal`) |

O teste `TheVideoOfTheBroadcastIsAllowedOnOtherSitesWithWhatTheChannelChoseForIt` confere as duas requisições: o `GET` com o identificador na URL, e o `PUT` com `embeddable` verdadeiro, a privacidade, a licença e as estatísticas públicas como foram lidas, `selfDeclaredMadeForKids` falso e **só** esses cinco campos no `status`.

### Por que o pedido é feito com a transmissão no ar

Foi o que a produção mostrou na noite de 2026-12-25, com transmissões públicas de verdade:

| O pedido de incorporação | O que o YouTube fez |
|---|---|
| Nenhum: a transmissão foi criada sem dizer nada (pull request #11) | A transmissão nasceu com "permitir incorporação" **desligado**. O player do YouTube na página do site respondeu erro 150, e o site mostrou a saída dele. Marcar "permitir incorporação" à mão no YouTube Studio, nessa transmissão já no ar, fez o vídeo tocar no site na hora |
| Na criação: `contentDetails.enableEmbed = true` (pull request #12) | Recusou a transmissão **inteira**: `400 invalidEmbedSetting`. Nenhuma transmissão começou |
| No vídeo, logo depois de criar a transmissão e ligar a chave (pull request #13) | Respondeu 200 e **ignorou**: a caixa continuou desmarcada, e o site continuou recebendo a recusa do player |
| No vídeo, quando a transmissão entra no ar (pull request #14) | **Funcionou**: a transmissão seguinte tocou dentro do site sozinha, sem ninguém abrir o YouTube Studio. O oEmbed do YouTube respondeu 200 para ela, e o player da página ao vivo tocou |

> ⚠️ **Atenção: isto é o que foi observado, não uma regra provada.** Entre as duas falhas e o acerto mudaram **duas** coisas. Uma é o momento do pedido. A outra, talvez, é o canal: a ajuda do YouTube lista a incorporação de transmissões ao vivo entre os recursos avançados de um canal; mais cedo nesse dia o YouTube Studio mostrava esses recursos como qualificados, mas não ativados, e mais tarde nessa noite, depois das duas falhas e antes do acerto, como ativados. Ninguém registrou a hora da mudança. O teste não diz qual das duas decidiu, nem se as duas são necessárias. **Não testado:** o pedido na criação (`enableEmbed`) num canal com os recursos avançados já ativados ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md#5b-os-recursos-avançados-para-o-vídeo-tocar-no-site) · [item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)).

| Pergunta | Resposta |
|---|---|
| Quantas vezes é chamada? | A partir da primeira resposta `live`, uma vez a cada anúncio do `BroadcastAnnouncer` (30 s na partida, 20 s na drenagem), até dar certo. No máximo **cinco** vezes por transmissão (`AppConsts.EmbedTries`). Depois de dar certo, não é mais chamada |
| O que acontece numa recusa? | `SendAsync` ou a linha 9 lançam `HttpRequestException`, e o anunciador registra o aviso `YouTube did not let the broadcast be played on other sites: ...`. O site é avisado do vídeo do mesmo jeito, e mostra a saída dele: a imagem da transmissão e o caminho para o YouTube |
| E se as cinco tentativas acabarem? | O programa não pede mais nessa transmissão. Marque "permitir incorporação" nela, no YouTube Studio |
| Muda a privacidade do vídeo? | Não: ela volta como foi lida, com a licença e as estatísticas públicas |
| Quanto custa em cota? | `videos.list` e `videos.update` não são métodos de transmissão ao vivo. O custo deles não foi conferido na tabela oficial para esta página ([Cotas da API](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api)) |
| E com `Kind = Rtmp`? | `RtmpBroadcastService.AllowOnOtherSitesAsync` devolve na hora, sem rede. Na prática nem é chamado: o anunciador desiste antes, porque a transmissão não tem `Id` |
| Foi testado contra o YouTube? | **Em parte.** O teste de produção da noite de 2026-12-25 foi com a primeira forma deste método (pull request #14): uma tentativa só, só a privacidade de volta, sem ler a resposta. Com ela, uma transmissão pública tocou dentro do site. A forma de hoje (pull request #15, na `main` na mesma noite: até cinco tentativas, a licença e as estatísticas públicas de volta, a resposta lida) tem testes unitários, e o pedido dela foi aceito pelo YouTube em mais duas transmissões de produção, mais tarde nessa noite (a consulta oEmbed do vídeo respondeu `200`, sem aviso no log). A repetição depois de uma recusa não foi exercitada em produção. **Não testado:** uma transmissão privada ou não listada |

## `BroadcastAnnouncer`: dizer ao site qual vídeo está no ar

Arquivo: [`Broadcasts/BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs)

> 📌 **Estado: publicado e visto em produção na noite de 2026-12-25.** O pull request #11 levou esta classe à `main`, a imagem foi publicada, e o lado do site foi para produção na mesma noite. Com uma partida de verdade, transmissões públicas de verdade e o site de verdade, a cadeia inteira funcionou: o programa perguntou ao YouTube, o YouTube respondeu `live`, o programa avisou o site, e a página ao vivo do servidor mostrou o painel do vídeo; no fim, o vídeo saiu da página sozinho. O pedido de incorporação veio em três correções da mesma noite (pull requests #12 a #14) e numa revisão (pull request #15), cujo pedido foi aceito em mais duas transmissões de produção nessa noite; a repetição depois de uma recusa só tem testes unitários. O registro está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25); o que ficou aberto, nos itens 44 e 45 de [Pontos de atenção](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal).

O site tem uma página ao vivo para cada servidor de jogo. Com esta classe, o programa passa a contar ao site **qual vídeo do YouTube** está transmitindo aquele servidor, e o site pode mostrar o vídeo nessa página. Quem sabe qual é o vídeo é o programa: o identificador da transmissão que ele criou (`Broadcast.Id`) é o que ele manda ao site como identificador do vídeo (`videoId`).

É a segunda classe que **acompanha** uma transmissão, ao lado do diário. O `BroadcastJournal` cuida do texto, o título e a descrição ([página 12](12-titulo-e-descricao-da-transmissao.md)); o `BroadcastAnnouncer`, o anunciador, de avisar o site. Como o diário, ele só age quando o diretor o chama, e só fala com o mundo por interfaces (`IHubClient` e `IBroadcastService`).

```csharp
public class BroadcastAnnouncer(
    IHubClient hub,
    IBroadcastService broadcasts,
    IStreamPublisher publisher,
    TimeProvider time,
    ILogger<BroadcastAnnouncer> logger)
{
    private DateTimeOffset nextReport;
    private DateTimeOffset nextStatus;
    private DateTimeOffset? startedAt;
    private bool onAir;
    private int embedTries = AppConsts.EmbedTries;

    public bool IsOver { get; private set; }

    public async Task FollowAsync(Broadcast broadcast, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        if (broadcast.Id is null || now < nextReport)                // (1)
            return;

        nextReport = now + AppConsts.OnAirReportInterval;            // (2)

        // The video reaches YouTube only after the delay, and the site shows it to its visitors: it is told once YouTube plays it. YouTube goes on being asked after that, less often, because it ends by itself a broadcast that stops receiving video.
        if (!onAir || startedAt is null || now >= nextStatus)        // (3)
        {
            var wasOnAir = onAir;

            nextStatus = now + AppConsts.OnAirStatusInterval;        // (3b)

            try
            {
                var status = await broadcasts.LiveStatusAsync(broadcast, cancellationToken);

                onAir = onAir || status.Stage == BroadcastStage.Live;
                startedAt = status.StartedAt ?? startedAt;           // (3c)
                IsOver = status.Stage == BroadcastStage.Over;        // (3d)
            }
            catch (HttpRequestException exception)                   // (4)
            {
                logger.LogWarning("YouTube did not say whether the broadcast is on the air: {Message}", exception.Message);
            }

            if (onAir && !wasOnAir)                                  // (5)
                logger.LogInformation("The broadcast is on the air. The site is told while it lasts.");
        }

        // The site plays the broadcast on the page of the server. YouTube refuses a broadcast created with embedding and ignores the wish on a video that is not on the air yet, so it is asked from now on, at each report, until YouTube accepts or the tries run out. A refusal leaves the site with the picture of the broadcast and the way to YouTube.
        if (onAir && embedTries > 0)                                 // (5b)
        {
            embedTries--;

            try
            {
                await broadcasts.AllowOnOtherSitesAsync(broadcast, cancellationToken);

                embedTries = 0;                                      // (5c)
            }
            catch (HttpRequestException exception)                   // (5d)
            {
                logger.LogWarning("YouTube did not let the broadcast be played on other sites: {Message}", exception.Message);
            }
        }

        // The site forgets a broadcast it stops hearing about, so it is told again at every report.
        if (!onAir)                                                  // (6)
            return;

        var opening = publisher.Opening;                             // (6b)
        var position = opening?.StreamStartedAt + opening?.SentBefore - startedAt;

        // Where the video is at a moment of the match is what lets the site cut a stretch of it: the video starts when YouTube puts it on the air, what was captured is only sent after the delay, and the time the stream was stopped is not in it.
        var report = new OnAirReport
        {
            VideoId = broadcast.Id,
            CapturedAt = position is null ? null : opening?.CapturedAt,
            PositionInSeconds = position?.TotalSeconds
        };

        await hub.OnAirAsync(report, cancellationToken);
    }

    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        nextReport = default;                                        // (7)
        embedTries = AppConsts.EmbedTries;
        startedAt = null;
        IsOver = false;

        if (!onAir)                                                  // (8)
            return;

        onAir = false;

        await hub.OffAirAsync(cancellationToken);                    // (9)
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `broadcast.Id is null \|\| now < nextReport` | Sem um vídeo do YouTube não há o que anunciar; e nada acontece antes da hora do anúncio seguinte | O modo `Rtmp` para aqui, sempre. É o teste `ABroadcastWithoutAVideoOfYouTubeIsNotTold` |
| 2 | `nextReport = now + AppConsts.OnAirReportInterval` | Marca o anúncio seguinte para **20 s** adiante | É armado **antes** das chamadas: uma pergunta ou um anúncio que falha não se repete a cada passo do diretor, só no anúncio seguinte |
| 3 | `if (!onAir \|\| startedAt is null \|\| now >= nextStatus)` + `LiveStatusAsync` | Pergunta ao YouTube enquanto não sabe que a transmissão está no ar, ou desde quando; depois disso, uma vez por minuto | A pergunta de um minuto é desta revisão: o YouTube encerra sozinho uma transmissão que para de receber vídeo, e só perguntando o programa fica sabendo (teste `ABroadcastOnTheAirIsAskedAboutAgainOnceAMinute`: três perguntas em três minutos). Um `onAir` que já é `true` nunca volta a `false` aqui: um YouTube que para de responder não tira do ar uma transmissão que já estava (teste `ABroadcastOnTheAirStaysOnTheAirWhenYouTubeStopsAnswering`) |
| 3b | `nextStatus = now + AppConsts.OnAirStatusInterval` | Marca a pergunta seguinte para **1 minuto** adiante | Armado antes da chamada, como o `nextReport`: com a transmissão no ar, uma pergunta que falha só volta um minuto depois |
| 3c | `startedAt = status.StartedAt ?? startedAt` | Guarda a hora em que o vídeo começou | Uma resposta posterior sem a hora não apaga a que já se sabia, e a posição dos clipes continua sendo calculada (teste `TheStartOfTheVideoIsKeptWhenYouTubeStopsSayingIt`) |
| 3d | `IsOver = status.Stage == BroadcastStage.Over` | Guarda se o YouTube disse que **esta** transmissão acabou | Só a resposta `complete` liga o `IsOver` (teste `ABroadcastYouTubeEndedByItselfIsOver`); uma pergunta que falha não mexe nele (teste `ABroadcastOnTheAirIsNotOverWhenYouTubeStopsAnswering`). Quem lê é o diretor, que segue a partida numa transmissão nova ([Diretor da sessão](07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)) |
| 4 | `catch (HttpRequestException)` | O YouTube (ou o site, no pedido do token) não respondeu à pergunta | Vira aviso. Antes da entrada no ar, `onAir` continua `false`, o site não é avisado e a pergunta volta no anúncio seguinte (teste `ABroadcastYouTubeSaysNothingAboutIsNotOnTheAir`). Com a transmissão já no ar, o aviso se repete uma vez por minuto enquanto o YouTube não responder, o site continua sendo avisado e nada é encerrado |
| 5 | `LogInformation(...)` | Registra a entrada no ar | Uma vez por transmissão: só na passagem de `false` para `true` |
| 5b | `if (onAir && embedTries > 0)` + `AllowOnOtherSitesAsync` | Com a transmissão no ar, pede ao YouTube que o vídeo possa tocar em outros sites | Só **depois** de o YouTube responder `live`: pedido antes, ele foi recusado ou ignorado ([acima](#por-que-o-pedido-é-feito-com-a-transmissão-no-ar)). O anúncio que descobre a entrada no ar já faz o primeiro pedido. Cada tentativa gasta uma das cinco (`AppConsts.EmbedTries`), dê certo ou não (teste `YouTubeIsAskedOnceToAllowTheBroadcastOnOtherSitesWhenItGoesOnTheAir`) |
| 5c | `embedTries = 0` | O YouTube aceitou: não pede mais nesta transmissão | Sem isto, o pedido sairia de novo a cada anúncio |
| 5d | `catch (HttpRequestException)` | O YouTube recusou, demorou ou respondeu sem atender | Vira aviso, e o pedido volta no anúncio seguinte, enquanto houver tentativas (testes `YouTubeIsAskedAgainAtTheNextReportAfterARefusalUntilItAccepts` e `YouTubeIsNotAskedForeverWhenItKeepsRefusing`). O site é avisado do vídeo do mesmo jeito, na linha 6 (teste `TheSiteIsToldTheVideoEvenWhenYouTubeDoesNotAllowItOnOtherSites`) |
| 6b | `publisher.Opening` e `startedAt` | Calcula em que segundo do vídeo está o que foi capturado num certo horário | [Abaixo](#onde-o-vídeo-está-num-momento-da-partida). Sem uma das duas horas, o aviso vai só com o vídeo (teste `WithoutTheStartOfTheVideoTheSiteIsStillToldAndYouTubeIsAskedAgain`) |
| 6 | `hub.OnAirAsync(report, ...)` | Diz ao site qual vídeo está no ar | A **cada** anúncio, e não só no primeiro: o site esquece um vídeo de que para de ouvir falar (depois de 90 s), então o anúncio funciona como um sinal de vida. O anúncio que descobre a entrada no ar já avisa, na mesma chamada (testes `TheSiteIsToldTheVideoOnceYouTubePlaysTheBroadcast` e `TheSiteIsToldAgainAtEveryReportWhileTheBroadcastLasts`) |
| 7 | `nextReport = default`, `embedTries = AppConsts.EmbedTries` e `IsOver = false` | Zera o relógio do anúncio, devolve as cinco tentativas e esquece que a transmissão acabou | A transmissão seguinte não nasce encerrada (teste `TheNextBroadcastIsNotOverBecauseTheLastOneWas`). Ela é perguntada já na primeira chamada, sem esperar o resto dos 20 s (teste `TheNextBroadcastIsAskedAboutAgain`), e ganha o pedido de incorporação dela (teste `TheNextBroadcastIsToldAndAllowedOnOtherSitesAgain`) |
| 8 | `if (!onAir) return` | Uma transmissão que nunca entrou no ar não tem o que desfazer | Nenhuma chamada ao site (teste `ClosingABroadcastThatNeverWentOnTheAirTellsNothing`) |
| 9 | `onAir = false` + `hub.OffAirAsync` | Diz ao site, **uma vez**, que a transmissão saiu do ar | O site não precisa esperar os 90 s para tirar o vídeo da página (teste `ClosingTellsTheSiteTheBroadcastLeftTheAir`) |

O estado são seis campos:

| Campo | Guarda | Muda em |
|---|---|---|
| `nextReport` | A partir de quando o anúncio seguinte pode sair | `FollowAsync` (agora + 20 s); `CloseAsync` (volta ao zero) |
| `nextStatus` | A partir de quando o YouTube é perguntado de novo sobre uma transmissão que já está no ar | `FollowAsync` (agora + 1 min, a cada pergunta) |
| `IsOver` | "O YouTube disse que esta transmissão acabou?" É a única coisa que o diretor lê do anunciador | `FollowAsync` (a cada resposta do YouTube); `CloseAsync` (de volta a `false`) |
| `onAir` | "O YouTube já respondeu que esta transmissão está no ar?" | `FollowAsync` (de `false` para `true`, uma vez); `CloseAsync` (de volta a `false`) |
| `startedAt` | A que horas o YouTube pôs o vídeo no ar (2026-12-29) | `FollowAsync` (com a resposta do YouTube); `CloseAsync` (volta a `null`) |
| `embedTries` | Quantas vezes ainda pode pedir a incorporação nesta transmissão. Começa em 5 | `FollowAsync` (menos uma a cada pedido; vai a zero quando o YouTube aceita); `CloseAsync` (de volta a 5) |

### Onde o vídeo está num momento da partida

> 📌 **Estado em 2026-12-29: publicado na revisão `d017291`, com testes unitários.** O desconto das quedas do envio veio depois, no mesmo dia, na revisão `f380979`. Serve a duas coisas do site: aos clipes (`!clip`), em que o jogador marca um momento, e ao botão do YouTube das partidas, que abre a live no começo da partida. Nos dois, o site precisa saber em que segundo do vídeo o momento está. Nenhum vídeo é guardado.

Dois relógios separam a partida do vídeo: o **atraso** (o que é capturado agora só é enviado depois) e o **começo do vídeo** (o segundo zero é a hora em que o YouTube pôs a transmissão no ar, e não a hora em que o jogo entrou no servidor). O programa conhece os dois:

- o `DelayedPublisher` guarda, cada vez que abre o envio, um `StreamOpening`: quando a primeira imagem daquele envio foi capturada (`CapturedAt`), quando o envio foi aberto pela **primeira** vez nesta transmissão (`StreamStartedAt`) e quanto vídeo já tinha sido enviado até ali (`SentBefore`, zero na primeira vez);
- o YouTube diz a que horas o vídeo começou (`actualStartTime`).

A conta é uma só: `posição = StreamStartedAt + SentBefore - startedAt`. O programa manda ao site a dupla **(`capturedAt`, `positionInSeconds`)**: "o que foi capturado a esta hora está neste segundo do vídeo". A posição pode ser negativa, porque a primeira imagem costuma ser enviada um pouco antes de o YouTube pôr a transmissão no ar.

Dali em diante os dois relógios andam juntos, então uma dupla basta para qualquer momento: `segundo do vídeo = positionInSeconds + (momento - capturedAt)`. Se o envio cai e é aberto de novo, a distância muda, o `Opening` é outro e o site recebe uma dupla nova, que vale do horário dela em diante.

**Por que o tempo enviado, e não o relógio.** Quando o envio para por alguns segundos, o YouTube emenda o que vem depois no que veio antes: o tempo parado não existe no vídeo gravado. Contada pelo relógio, a posição de depois da queda ficava adiantada exatamente esse tempo, e o botão e os clipes abriam tarde demais. Por isso o programa pergunta ao `ffmpeg` quanto vídeo ele enviou ([como](05-atraso-e-publicacao.md#quanto-vídeo-foi-enviado)) e continua a conta dali.

| O que se sabe | O que se faz |
|---|---|
| Há uma diferença constante de cerca de **15 s** entre a conta e o vídeo de verdade. Medida em 2026-12-29 nas gravações de 7 lives de 26 a 28 de dezembro, pelo "Round is live!" na tela: de 74 a 79,5 s entre a captura e o vídeo, dos quais 60 s são o atraso | O ajuste da posição, em **Administração > Configurações > Transmissões** do site, desloca todos de uma vez. Está em 15 desde 2026-12-29 |
| O YouTube tira do vídeo gravado o buraco de uma queda do envio. Visto em 2 dessas 7 lives: depois da queda, a diferença caiu para 56 e 62 s | O programa conta o que foi enviado. Falta ver a correção numa live de verdade com queda |

### As duas chamadas ao site

O anunciador não fala HTTP: chama dois métodos do `IHubClient`, descritos na [página 02](02-hub-e-deteccao-de-partida.md#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync). O que sai na rede:

```http
PUT https://<endereço do site>/api/broadcast/on-air
Authorization: <id público do servidor>:<segredo>
Content-Type: application/json; charset=utf-8

{"videoId":"<id da transmissão>"}
```

```http
DELETE https://<endereço do site>/api/broadcast/on-air
Authorization: <id público do servidor>:<segredo>
```

As duas levam a **chave de transmissão**, como a leitura do plano e o pedido do token, e o site responde `204` (sem corpo) às duas. O que o site faz com elas está no outro repositório (`l4d2-playstats-hub`), numa mudança que foi para produção na mesma noite:

| O site... | Como |
|---|---|
| Guarda o vídeo | Em memória, por servidor de jogo: o servidor é o da chave de transmissão |
| Esquece o vídeo | Quando recebe o `DELETE`, ou quando passa **90 segundos** sem ouvir um `PUT` |
| Mostra o vídeo | Num painel na página ao vivo daquele servidor, abaixo dos botões dos servidores e acima do conteúdo que já existia, com um botão para esconder e mostrar o vídeo e outro para se inscrever no canal. Visto em produção na noite de 2026-12-25; a página do outro servidor, sem transmissão, não mostrou painel |
| Lida com um vídeo que o YouTube não deixa tocar dentro do site | Mostra uma imagem da transmissão e um botão para assistir no YouTube. Visto na mesma noite, com o player respondendo erro 150 |

### Quem chama, e quando

| Onde, no `StreamDirector` | Chamada | Com que frequência o anúncio sai |
|---|---|---|
| `LiveAsync`, logo depois de `journal.FollowAsync` | `announcer.FollowAsync(broadcast, ...)` | O diretor chama a cada verificação do jogo (`CheckInterval`, 15 s por padrão), e o anunciador só age de 20 em 20 s: na prática, uma verificação sim, uma não, ou seja, a cada **30 s** |
| `DrainingAsync`, logo depois de `journal.FollowAsync` | `announcer.FollowAsync(broadcast, ...)` | O diretor chama a cada passo (1 s): o anúncio sai a cada **20 s** |
| `LiveAsync`, logo depois de `announcer.FollowAsync` | `announcer.IsOver` | Lido a cada verificação do jogo. Verdadeiro, o diretor chama `StartOverAsync`: a partida segue numa transmissão nova. Desde 2027-01-01, se a encerrada já era a terceira da partida, o mesmo método fecha tudo e o resto da partida não é transmitido |
| `EndBroadcastAsync`, logo depois de `journal.CloseAsync` e antes de `broadcasts.EndAsync` | `announcer.CloseAsync(...)` | Uma vez: quando a fila esvaziou, quando o prazo da drenagem venceu, quando o programa está parando ou quando o YouTube encerrou a transmissão no meio da partida |

O anúncio continua durante a drenagem de propósito: a partida acabou, mas o público ainda vê o último minuto, e o vídeo fica na página do site até a transmissão terminar. É o que o teste `StreamDirectorTests.TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent` confere ([página 07](07-diretor-da-sessao.md)).

Uma transmissão no relógio, com os padrões (leitura do código; a ordem foi vista em produção na noite de 2026-12-25, os tempos **não foram medidos**):

| Momento | O anunciador | O site |
|---|---|---|
| A transmissão é criada (`GoLiveAsync`) | Na primeira verificação de `Live`, pergunta ao YouTube: ainda não está no ar | Nada |
| A cada 30 s, enquanto o vídeo não chega | Pergunta de novo | Nada |
| O vídeo chega ao YouTube, um atraso depois, e o YouTube responde `live` | Registra `The broadcast is on the air. The site is told while it lasts.`, pede a incorporação ao YouTube e manda o primeiro `PUT` | Passa a ter o vídeo daquele servidor |
| Durante a partida | Um `PUT` a cada 30 s, e uma pergunta ao YouTube por minuto. Se o pedido de incorporação falhou, repete-o junto, até dar certo ou as cinco tentativas acabarem | Mantém o vídeo |
| O YouTube encerra a transmissão sozinho, com a partida em andamento (testes unitários; **visto em 2027-01-01**, numa live de teste) | A pergunta seguinte volta `complete` e `IsOver` fica verdadeiro. O diretor fecha o anunciador (um `DELETE`) e abre outra transmissão; quando ela entra no ar, o anúncio recomeça com o vídeo novo. Desde 2027-01-01, se a encerrada era a terceira da partida, não há outra: o `DELETE` é o último anúncio dessa partida | Esquece o vídeo antigo; passa a ter o novo (depois da terceira, fica sem vídeo até a partida seguinte) |
| A partida acaba; a fila drena | Um `PUT` a cada 20 s | Mantém o vídeo |
| A fila esvaziou | Um `DELETE`, antes de pedir o encerramento ao YouTube | Esquece o vídeo |

### Perguntas "e se...?" do anúncio

As respostas são leitura do código e dos testes unitários. Só duas foram observadas, na noite de 2026-12-25: o contêiner trocado no meio de uma transmissão e o vídeo que o YouTube não deixa tocar dentro do site.

| E se... | Resposta |
|---|---|
| O site for mais antigo que o programa e não tiver a rota? | Cada anúncio vira um aviso do `HubClient`: `The site answered NotFound for <site>/api/broadcast/on-air.`, a cada 30 s durante a partida, a cada 20 s na drenagem e mais uma vez no fim. Mais nada muda: o `HubClient` não lança, e a transmissão segue igual |
| O site ficar fora do ar durante a live? | Cada anúncio vira `The site could not be reached: ...` ou `The site took too long to answer.` Quando o site volta, o anúncio seguinte põe o vídeo de novo (se o site reiniciou, ele perdeu o que tinha em memória; o anúncio seguinte repõe) |
| O YouTube não disser se a transmissão está no ar? | Aviso `YouTube did not say whether the broadcast is on the air: <mensagem>`, e a pergunta é feita de novo no anúncio seguinte. Enquanto isso o site não é avisado. Com a transmissão já no ar, o aviso sai uma vez por minuto enquanto durar a falha, e o site continua sendo avisado do vídeo |
| O programa for morto sem chance de avisar? | O `DELETE` não sai. O site esquece o vídeo sozinho, 90 s depois do último `PUT` |
| O programa for parado do jeito certo (`docker compose stop`) no meio da live? | `StopAsync` → `EndBroadcastAsync` → `announcer.CloseAsync`: o `DELETE` sai antes do pedido de encerramento ao YouTube. Na noite de 2026-12-25, com o contêiner trocado durante uma transmissão, o vídeo saiu da página do servidor na hora |
| A transmissão for encerrada por fora (no YouTube Studio) durante a partida? | Em até um minuto a pergunta volta `complete`, e o diretor segue a partida numa **transmissão nova**, cerca de um minuto depois. O programa não distingue uma pessoa do encerramento automático do YouTube. Desde 2027-01-01 isso acontece no máximo duas vezes por partida: encerrada a terceira transmissão, o programa não abre outra. Para parar uma transmissão de vez: desligar a transmissão do servidor no site, ou parar o contêiner. Leitura do código e testes unitários. O encerramento automático foi visto em 2027-01-01; o feito à mão, no YouTube Studio, não ([Pontos de atenção](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |
| A captura falhar depois de a transmissão ser criada, e a partida acabar antes de dar certo? | `EndBroadcastAsync` chama `CloseAsync`, que não faz chamada nenhuma: a transmissão nunca entrou no ar |
| O YouTube tocar o vídeo no próprio YouTube, mas não deixar tocá-lo dentro do site? | O site é avisado assim mesmo, e é ele que mostra a imagem da transmissão e o botão para assistir no YouTube. Foi o que se viu na primeira transmissão da noite de 2026-12-25, que nasceu com a incorporação desligada. Hoje o programa pede a incorporação quando a transmissão entra no ar; se o YouTube recusar, o log ganha `YouTube did not let the broadcast be played on other sites: <mensagem>`, e o pedido volta no anúncio seguinte, no máximo cinco vezes. Veja o item 44 de [Pontos de atenção](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal) |

## O envio comum: `SendAsync`

Todas as chamadas ao YouTube passam por um método pequeno. (Eram dois: o segundo, sem o cabeçalho `Authorization`, só servia ao pedido de token ao Google, que saiu do programa.)

```csharp
private async Task<JsonNode> SendAsync(HttpMethod method, string url, string token, JsonObject? body, CancellationToken cancellationToken)
{
    using var request = new HttpRequestMessage(method, url);
    request.Headers.Authorization = new AuthenticationHeaderValue(AppConsts.YouTubeBearerScheme, token);   // "Bearer <token>"

    if (body is not null)
        request.Content = JsonContent.Create(body);

    // Whoever calls this service handles one kind of failure: a late or unreadable answer fails as a refused one does.
    try
    {
        using var response = await http.SendAsync(request, cancellationToken);

        var text = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"YouTube answered {(int)response.StatusCode}: {text}");

        // YouTube answers a broadcast it deleted with no content at all.
        if (response.StatusCode == HttpStatusCode.NoContent)
            return new JsonObject();

        return JsonNode.Parse(text) ?? throw new HttpRequestException("YouTube sent an empty answer.");
    }
    catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
    {
        throw new HttpRequestException("YouTube took too long to answer.", exception);
    }
    catch (JsonException exception)
    {
        throw new HttpRequestException("YouTube sent an answer that could not be read.", exception);
    }
}
```

Ao contrário do `HubClient`, que engole os erros e devolve `null`, este serviço **lança**. A diferença é de propósito: "não consegui saber se há partida" tem uma resposta razoável (trate como se não houvesse); "não consegui criar a transmissão" não tem: sem endereço, não há para onde enviar. É por isso que o `TokenAsync` transforma o `null` do `HubClient` numa exceção: aqui, "o site não deu o token" tem de interromper o que vinha depois.

A mensagem da exceção leva o **código** e o **corpo** da resposta. Como o YouTube explica os erros no corpo, o log passa a dizer o motivo. É o que o teste `AnErrorSaysWhatYouTubeAnswered` confere, com a mensagem de um canal sem lives liberadas: `The user is not enabled for live streaming.`

O que vai para o log é a **resposta**. A requisição, com o token de acesso, nunca é registrada.

O `if` do `NoContent` veio com o apagar: a resposta a um `DELETE` que deu certo é `204`, sem corpo nenhum, e sem esse `if` ela seria lida como "uma resposta que não pôde ser lida". Ela vira um objeto vazio, que ninguém usa.

### Todas as falhas viram `HttpRequestException`

Desde a noite de 2026-12-24 o serviço falha **de um jeito só**. O comentário acima do `try` diz a regra: quem chama este serviço trata um tipo de falha; uma resposta atrasada ou ilegível falha como uma recusada.

| O que aconteceu | Exceção até então | Agora | Mensagem |
|---|---|---|---|
| O YouTube respondeu sem sucesso (401, 403, 500...) | `HttpRequestException` | `HttpRequestException` | `YouTube answered <código>: <corpo>` |
| O YouTube não respondeu dentro do tempo limite | `TaskCanceledException`, depois de 100 s | `HttpRequestException`, depois de **30 s** | `YouTube took too long to answer.` |
| A resposta não é JSON (uma página de erro em HTML, por exemplo) | `JsonException` | `HttpRequestException` | `YouTube sent an answer that could not be read.` |
| A resposta é JSON, mas vazia (`null`) | `JsonException` | `HttpRequestException` | `YouTube sent an empty answer.` |
| A transmissão criada veio sem identificador | `JsonException` | `HttpRequestException` | `YouTube sent a broadcast without its identifier.` |
| Uma chave de stream veio sem identificador, título, endereço ou nome | `JsonException` | `HttpRequestException` | `YouTube sent a stream without its address.` |
| O site não deu o token | `HttpRequestException` | `HttpRequestException` | `The site gave no access to YouTube.` |

Os dois `catch` do `SendAsync` fazem a troca, e cada um guarda a exceção original como causa (`InnerException`):

| `catch` | Detalhe que importa |
|---|---|
| `catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)` | O `HttpClient` transforma o estouro do tempo limite num cancelamento. O filtro separa esse cancelamento do da **parada do programa**: se o `cancellationToken` de quem chamou foi cancelado, a exceção passa sem troca, e o laço do `StreamWorker` a reconhece como parada. Desde a segunda revisão de 2026-12-24 esse lado do filtro tem teste: `ARequestCancelledByTheProgramStaysACancellation` |
| `catch (JsonException exception)` | `JsonNode.Parse` lança isso quando o texto não é JSON. O `HttpRequestException` da resposta sem sucesso, lançado dentro do mesmo `try`, não é apanhado por nenhum dos dois e sobe como está |

O ganho está em quem chama. O diretor (`EndBroadcastAsync`) e o diário (`SendAsync` do `BroadcastJournal`) tinham **dois** `catch` cada, um para a recusa e outro para o tempo limite, e nenhum dos dois apanhava a `JsonException`: uma resposta ilegível no fim de uma transmissão não era apanhada, e o encerramento era pedido de novo a cada passo. Hoje cada um tem **um** `catch (HttpRequestException)`. Os testes são `AnAnswerThatTakesTooLongFailsAsARefusedOne` e `AnAnswerThatCannotBeReadFailsAsARefusedOne`. Contra o YouTube real, não foi testado.

### Quem trata cada erro

A exceção é sempre `HttpRequestException`; o que muda é quem a pega e o que faz com ela.

| Onde falhou | O que aconteceu | Quem pega | Efeito |
|---|---|---|---|
| Qualquer um dos três | O site não deu o token (`The site gave no access to YouTube.`) | O mesmo de cada linha abaixo, conforme o método | O mesmo efeito de uma resposta sem sucesso do YouTube, sem nenhuma requisição ao YouTube |
| `StartAsync` | Resposta sem sucesso, sem um campo esperado, ilegível, ou sem resposta em 30 s | O `StreamWorker`, depois de o `catch` do `GoLiveAsync` marcar a pausa. Quando o que falhou foi a ligação com a chave, o próprio `StartAsync` apaga antes a transmissão que criou | Erro no log. O diretor continua em `Starting` e tenta de novo **1 minuto depois** (`BroadcastRetryInterval`; eram 15 s até 2026-12-24). Veja [Diretor da sessão](07-diretor-da-sessao.md#uma-criação-recusada-espera-um-minuto) |
| `UpdateAsync` | Idem | O `BroadcastJournal` | Aviso `The title and the description of the broadcast could not be changed: <mensagem>`. Nova tentativa 30 s depois |
| `EndAsync` | Idem, em qualquer das requisições dele: a pergunta do estado, o apagar ou o `complete` | O `StreamDirector` (`EndBroadcastAsync`) | Aviso `The broadcast could not be ended: <mensagem>` e a sessão segue para `Idle`. Não trava a próxima partida |

A demora teve três fins em dois dias. Até 2026-12-23, o `TaskCanceledException` do tempo limite passava pelo laço do `StreamWorker` como se fosse a parada do programa, e o host do .NET parava. Em 2026-12-24 o laço passou a deixar passar só o cancelamento da própria parada ([Diretor da sessão](07-diretor-da-sessao.md#quem-chama-o-diretor-o-streamworker-e-os-cancelamentos)), e o diretor e o diário ganharam um `catch` a mais cada. Na noite do mesmo dia a troca de tipo passou para dentro deste serviço, e os `catch` a mais saíram.

> ⚠️ **Atenção (testes unitários; não visto no YouTube).** `StartAsync` não é "tudo ou nada", e por isso desfaz o que fez. Se a transmissão for criada (passo 4) e a **ligação** (passo 5) falhar, ele apaga a transmissão antes de a exceção subir ([acima](#youtubebroadcastservicestartasync-quatro-ou-cinco-requisições)); um minuto depois (`BroadcastRetryInterval`), o diretor chama `StartAsync` de novo, que cria outra. Até esta revisão a primeira ficava no canal, sem vídeo, uma por tentativa. Ela ainda fica quando a **resposta** da criação se perde, ou quando o programa é parado no meio da ligação. Já a falha **depois** de `StartAsync` devolver (a captura ou o publicador que não sobe) foi corrigida em 2026-12-24: o diretor guarda a transmissão e a reaproveita na tentativa seguinte ([Diretor da sessão](07-diretor-da-sessao.md#uma-transmissão-por-partida)).

## O ciclo de vida de uma transmissão

```mermaid
stateDiagram-v2
    [*] --> Criada: 4. liveBroadcasts (insert)
    Criada --> Ligada: 5. bind com a chave
    Criada --> Apagada: o bind falhou (delete, no StartAsync)
    Ligada --> NoAr: o vídeo chega pela chave (enableAutoStart)
    Ligada --> Apagada: a sessão acabou sem o vídeo chegar (delete, no EndAsync)
    NoAr --> NoAr: liveBroadcasts (update): título e descrição novos
    NoAr --> Encerrada: transition complete (EndAsync)
    NoAr --> Encerrada: o vídeo para de chegar (enableAutoStop)
    Encerrada --> [*]
    Apagada --> [*]

    note right of Ligada
        Dura cerca de um minuto:
        o primeiro segmento só é enviado
        depois do atraso
    end note

    note right of Encerrada
        Encerrada pelo YouTube com a partida
        em andamento: o programa percebe em
        até um minuto e abre outra transmissão,
        na mesma chave (no máximo três
        transmissões por partida)
    end note
```

Os estados `Criada` e `Ligada` são efeito das chamadas do programa. `NoAr` e a segunda seta para `Encerrada` acontecem **dentro do YouTube**: o programa não os provoca. Desde a noite de 2026-12-25, ele **observa** a entrada no ar: [`LiveStatusAsync`](#livestatusasync-duas-requisições) pergunta pelo estado da transmissão até o YouTube responder `live`. Agora observa também a segunda seta: a pergunta continua, uma vez por minuto, e quando o YouTube responde `complete` com a partida em andamento o diretor fecha aquela transmissão e abre **outra**, na mesma chave ([Diretor da sessão](07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)); desde 2027-01-01, no máximo três transmissões por partida ([o limite](07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)). `Apagada` também é novo: a transmissão que não pôde ser ligada e a que nunca entrou no ar saem do canal, em vez de ficar agendadas. A seta para `Apagada` da transmissão que nunca entrou no ar e a transmissão nova foram **vistas no YouTube de verdade em 2027-01-01** ([a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)); a seta da transmissão que não pôde ser ligada continua só nos testes unitários.

Na linha do tempo de uma sessão:

| Momento | O programa | A transmissão no YouTube |
|---|---|---|
| O jogo está no servidor, com o mapa carregado | `StartAsync`: 4 ou 5 requisições (a primeira, ao site) | Criada e ligada à chave |
| Cerca de 1 min depois | O publicador envia o primeiro segmento | Entra no ar sozinha (visto em 2026-12-25, na primeira live de verdade) |
| Durante a partida | Vídeo o tempo todo. `UpdateAsync` (2 requisições: uma ao site, uma ao YouTube) quando um mapa termina ou a campanha muda, com o atraso da transmissão e no máximo uma vez a cada 30 s. `LiveStatusAsync` (2 requisições) uma vez por minuto | No ar; o título e a descrição acompanham o jogo |
| A partida acaba | Para a captura; a fila drena por cerca de 1 min | No ar, mostrando o último minuto |
| A fila esvaziou | Fecha o publicador; `UpdateAsync` com o último resultado, se ainda não foi escrito; `EndAsync`: 3 requisições (uma ao site, a pergunta do estado e o `complete`) | Encerrada |

A primeira live de verdade (2026-12-25) percorreu esta tabela inteira contra o YouTube real: a transmissão foi criada cerca de 1 min depois de o jogo ser aberto, o fluxo abriu cerca de 1 min depois disso, o título ganhou o nome da campanha alguns minutos mais tarde, uma troca de mapa não derrubou a live, e no fim o programa registrou `The match ended...` às 10:53:00 e `The broadcast ended.` às 10:54:07. A gravação ficou no canal. O que **não** foi registrado nessa live: o placar no título depois de um mapa terminar e o conteúdo da descrição.

Desde a noite de 2026-12-25 (publicado e visto em produção nessa noite), a tabela ganha quatro coisas, descritas na [seção do `BroadcastAnnouncer`](#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar): depois de criar a transmissão, o programa pergunta ao YouTube se ela já está no ar (`LiveStatusAsync`: 2 requisições, uma ao site e uma ao YouTube, a cada 30 s); na primeira resposta `live`, pede ao YouTube que o vídeo possa tocar em outros sites (`AllowOnOtherSitesAsync`: 3 requisições, uma ao site e duas ao YouTube; repetido a cada anúncio se falhar, no máximo cinco vezes); da primeira resposta `live` até a fila esvaziar, diz ao site qual vídeo está no ar; e, no fim, entre a última escrita do título e o `EndAsync`, diz ao site que a transmissão saiu do ar. Depois da entrada no ar, a pergunta ao YouTube continua, uma vez por minuto (só testes unitários).

Até 2026-12-23 o programa não falava com a API do YouTube durante a partida. Agora fala, mas pouco, e uma falha da API no meio da live continua **sem afetar o envio do vídeo**: a mudança de título que falha vira um aviso e é tentada de novo. O mesmo vale para o site: se ele ficar fora do ar no meio da live, o vídeo segue (o envio usa só o endereço de ingestão, recebido no começo); o que para são as mudanças de título e, no fim, o pedido de encerramento.

## O título e a descrição

Até 2026-12-23 o título era montado uma vez, no `StreamDirector`, com o molde `{server} - {campaign} - {date}`, e a transmissão não tinha descrição. Desde 2026-12-24 o título e a descrição são escritos **a partir do jogo que está no ar** e reescritos durante a transmissão. O assunto ganhou uma página inteira: [Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md). O resumo:

| Item | Como é hoje |
|---|---|
| Molde do título | Vem no plano (campo `title`; no site, **Título da transmissão**, na aba **Transmissão** do servidor de jogo). Vazio no site vale `{campaign} {score} \| {server}`. Até a manhã de 2026-12-24 era `Stream:Broadcast:Title` |
| Placeholders | `{campaign}`, `{score}`, `{server}` e `{date}` |
| Exemplo no começo | `Dark Carnival \| Competitive 1` |
| Exemplo depois do primeiro mapa | `Dark Carnival 812 x 640 \| Competitive 1` |
| Limites | Título: 100 caracteres, sem `<` nem `>`. Descrição: 5000 caracteres, sem `<` nem `>` |
| Descrição | O servidor e a página dele no site; depois, cada jogo da transmissão, do mais novo ao mais antigo: campanha, placar, quem jogou em cada time, MVP e o endereço da partida no site |
| Quem monta | `BroadcastWriter` |
| Quem decide quando escrever | `BroadcastJournal`, com o atraso da transmissão |
| `{date}` | Continua existindo: a hora **local** de início da transmissão, no formato `yyyy-MM-dd HH:mm`. O fuso vem da variável `TZ` do contêiner |
| `scheduledStartTime` | Em **UTC**. São dois relógios para dois usos: um para pessoas lerem, outro para a API |

## Privacidade

A privacidade vem no plano (`plan.Privacy`), no enum `BroadcastPrivacy`. No site, é o campo **Quem pode assistir à transmissão**, na aba **Transmissão** do servidor de jogo. O texto enviado ao YouTube é o nome do valor em minúsculas:

| No site | No plano | Enviado | Quem vê |
|---|---|---|---|
| Pública (o que vale quando nada foi escolhido) | `Public` | `public` | Todos |
| Não listada | `Unlisted` | `unlisted` | Quem tiver o endereço |
| Privada | `Private` | `private` | Só o dono do canal e quem ele convidar |

Para os primeiros testes contra o YouTube real, `Unlisted` ou `Private` evitam que uma live de teste apareça para os inscritos do canal. E a troca agora é pela tela, sem recriar o contêiner.

A privacidade é enviada **na criação** e só nela (o `UpdateAsync` manda `part=id,snippet`). Mudar o campo no site durante uma live não muda a live que está no ar: vale para a próxima (teste `TheBroadcastIsCreatedWithThePrivacyAndTheServerOfThePlan`, do diretor).

## Uma chave por contêiner: o nome do servidor

Um canal aceita várias lives ao mesmo tempo (até 10 fluxos ativos, segundo a ficha do projeto). Por isso dois servidores de jogo podem dividir **um** canal. Mas cada contêiner precisa da **sua** chave de stream:

```mermaid
flowchart LR
    subgraph Canal["Um canal do YouTube"]
        K1["chave 'competitive-1'"] --- B1["transmissão da partida do servidor 1"]
        K2["chave 'competitive-2'"] --- B2["transmissão da partida do servidor 2"]
    end
    C1["contêiner 1<br/>chave de transmissão do servidor competitive-1"] -->|RTMPS| K1
    C2["contêiner 2<br/>chave de transmissão do servidor competitive-2"] -->|RTMPS| K2
```

O nome da chave de stream é o identificador público do servidor de jogo, que chega no plano. Como cada contêiner tem a chave de transmissão de **um** servidor, e o site não tem dois servidores com o mesmo identificador, os nomes não se repetem por construção.

| Situação | O que acontece |
|---|---|
| Cada contêiner com a chave de transmissão do seu servidor | Cada um acha (ou cria) a sua chave de stream e envia por ela |
| Dois contêineres com a **mesma** chave de transmissão | Os dois recebem o mesmo plano, acham a mesma chave de stream e enviam vídeo para o mesmo ponto de entrada. É o erro que restou possível: uma chave de transmissão copiada para dois arquivos `.env` |
| Ninguém configura um nome | Não existe mais esse caso. Antes, com `StreamTitle` esquecido, todos usavam o padrão `l4d2-match-stream` e caíam na linha acima |
| O contêiner já tinha uma chave com o nome antigo (de `StreamTitle`) | Ela fica no canal, sem uso. Na primeira partida depois da mudança, o passo 2 não acha uma chave com o identificador do servidor e o passo 3 cria outra. Leitura do código; não observado |

Duas lives simultâneas no mesmo canal foram testadas em 2026-12-26, uma de cada servidor de jogo.

## 🧪 Experimente

**1. Rode os testes e leia as requisições neles.** O arquivo de teste é a melhor documentação executável desta página:

```bash
dotnet test --filter "FullyQualifiedName~YouTubeBroadcastServiceTests"
```

São 27 métodos de teste, que o executor conta como **36** casos (três deles rodam com linhas de dados: oito, duas e duas), medidos em 2026-12-31 (eram 21 e 24 na `main` na noite de 2026-12-25, e 22 e 25 em 2026-12-29; em 2026-12-23 eram 6, e a saída registrada foi `Passed!  - Failed: 0, Passed: 6`; eram 10 antes de as falhas do serviço virarem um tipo só, 12 antes do teste do cancelamento, da segunda revisão de 2026-12-24, 13 antes dos três de `LiveStatusAsync` e 19 casos antes dos cinco do pedido de incorporação). Os do anunciador rodam com `dotnet test --filter "FullyQualifiedName~BroadcastAnnouncerTests"`: são 17 desde 2026-12-29 (eram 14).

**2. Mude uma constante e veja qual teste protege o quê.** Numa cópia local, troque `YouTubeLatency = "normal"` por `"low"` em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) e rode de novo. Deve falhar `TheBroadcastStartsAndStopsByItselfWithNormalLatencyAndThePrivacyOfThePlan`, e só ele. Desfaça a mudança.

**3. Entenda o servidor HTTP de mentira.** Abra [`Fakes/FakeHttpHandler.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeHttpHandler.cs). São 49 linhas: uma fila de respostas (`Answer`), uma lista das requisições recebidas (`Requests`) e, desde 2026-12-24, o interruptor `TimesOut`, que faz o envio lançar o mesmo `TaskCanceledException` de um `HttpClient` que estourou o tempo limite. Depois leia o teste `AStreamNamedAfterTheServerIsCreatedWhenTheChannelHasNone` e responda: por que ele enfileira **quatro** respostas e os outros, três? E por que nenhum deles enfileira a resposta do token?

<details><summary>Resposta</summary>Quatro porque, sem a chave de stream no canal, há uma requisição a mais ao YouTube: a criação da chave. E nenhum enfileira o token porque ele não vem mais por HTTP dentro deste serviço: vem do <code>IHubClient</code>, que nos testes é o <code>FakeHubClient</code> com <code>Token = "token-1"</code>.</details>

**4. Use a versão `Rtmp`.** O teste do contêiner roda o programa com `Kind = Rtmp` contra um servidor RTMP local: veja o experimento 4 da [página 05](05-atraso-e-publicacao.md).

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Uma interface com duas implementações | O programa inteiro pôde ser testado de ponta a ponta sem YouTube. O `StreamDirector` não sabe qual está em uso |
| Chamadas HTTP diretas, sem biblioteca do Google | O projeto não tem nenhum pacote do Google (tem quatro: `Hosting`, `Http` e os dois do SkiaSharp, da HUD). São dez tipos de chamada ao YouTube (seis no começo; nove desde a noite de 2026-12-25, com a leitura do estado da transmissão e a leitura e a mudança do vídeo; dez com o apagar), todos visíveis em 300 linhas |
| As credenciais do canal no site, e só um token de acesso na máquina (2026-12-24) | O refresh token fica em **um** lugar, criptografado no banco do site, em vez de em um `.env` por contêiner. A máquina que roda o Steam e o jogo guarda só uma chave que lê o plano e pede um token de uma hora. Trocar essa chave é um clique no site, sem autorizar nada de novo no Google. E segue a preferência do dono do projeto: configurar pela interface do site e pelo banco, como o resto, e não em arquivos `.env` |
| O nome da chave de stream é o identificador do servidor | Uma configuração a menos, e sem risco de dois contêineres ficarem com o mesmo nome padrão |
| Um canal para vários servidores, uma chave por contêiner | Está na ficha: um canal aguenta várias lives ao mesmo tempo |
| Chave **reutilizável**, achada pelo nome | Nenhum identificador do YouTube precisa ser guardado em arquivo: o contêiner pode ser recriado do zero e reencontra a sua chave |
| Transmissão nova a cada partida | Cada partida vira um vídeo próprio no canal, com o seu título |
| Título e descrição reescritos pela mesma interface (`UpdateAsync`) | Quem decide o texto e a hora (`BroadcastJournal`) não sabe se o destino é o YouTube ou um RTMP: chama a interface, e a versão `Rtmp` não faz nada |
| O horário de início guardado no `Broadcast` | A atualização exige o mesmo `scheduledStartTime`; guardá-lo evita uma leitura a mais no YouTube antes de cada mudança |
| `enableAutoStart` e `enableAutoStop` | Ninguém precisa "apertar o botão" de entrar no ar; e, se o programa morrer sem encerrar, a live não fica aberta para sempre |
| Token novo a cada uso | Nunca há token vencido para tratar. O custo: cada uso depende de o site e o Google responderem naquele momento |
| Erro ao **encerrar** vira aviso | Uma live que o YouTube se recusa a encerrar não pode impedir a partida seguinte |
| A transmissão que não pôde ser ligada à chave é apagada na hora | Quem pediu a transmissão nunca fica sabendo dela e pede outra: cada tentativa deixaria mais uma agendada no canal, à espera de um vídeo que não vem. É o que diz o comentário do código |
| O fim pergunta o estado antes de agir | A transmissão que nunca entrou no ar é apagada, em vez de ficar agendada e presa à chave do servidor; a que o YouTube já encerrou não recebe um pedido que só renderia uma recusa. Custa uma unidade de cota a mais por transmissão |
| A pergunta ao YouTube continua depois da entrada no ar, uma vez por minuto | O YouTube encerra sozinho uma transmissão que para de receber vídeo e não a toca de novo: sem perguntar, o programa seguiria mandando vídeo para uma transmissão sem público até o fim da partida. Custa 60 unidades de cota por hora no ar, por servidor |
| Só `complete` faz o programa abrir outra transmissão | Uma transmissão sã nunca é encerrada nem trocada: uma resposta que falha, uma transmissão que o YouTube não conhece ou qualquer outro estado não mudam nada |
| O site só é avisado do vídeo depois de o YouTube responder `live` (noite de 2026-12-25) | O vídeo só chega ao YouTube um atraso depois da criação, e o site o mostra aos visitantes: avisado antes, o site mostraria um vídeo que ainda não toca. É o que diz o comentário do código |
| A incorporação pedida no vídeo, com a transmissão já no ar, e não na criação (idem) | Foi a ordem que funcionou em produção: pedida na criação, o YouTube recusou a transmissão inteira; pedida logo depois da criação, respondeu 200 e ignorou. O que o teste não separa está [na seção do método](#por-que-o-pedido-é-feito-com-a-transmissão-no-ar) |
| O pedido de incorporação repetido até cinco vezes, com a resposta lida (idem, pull request #15) | Uma tentativa só deixava a transmissão inteira sem tocar no site por causa de um momento sem o acesso do site ou de uma resposta atrasada. E o YouTube responde 200 a um pedido que não atende: só a resposta diz como o vídeo ficou |
| Uma recusa da incorporação é só um aviso (idem) | O site é avisado do vídeo do mesmo jeito e mostra a imagem da transmissão e o caminho para o YouTube: o visitante ainda chega à transmissão |
| O anúncio repetido a cada 20 s, em vez de um aviso de começo e outro de fim (idem) | O site esquece sozinho um vídeo de que para de ouvir falar: um programa que morre, ou um aviso de fim que se perde, não deixa um vídeo parado na página do servidor |
| O anúncio numa classe à parte (`BroadcastAnnouncer`), chamada pelo diretor como o diário (idem) | O diretor só diz "acompanhe" e "feche"; a regra de quando avisar o site não entra na máquina de estados, e tem os seus próprios testes |
| Preferência por RTMPS | O vídeo e a chave trafegam cifrados |

O preço da decisão das credenciais: o site passou a estar **no caminho** de toda chamada ao YouTube. Antes, com o site fora do ar, o programa ainda conseguia encerrar uma live ou mudar um título; hoje não consegue pedir o token. O vídeo em si não depende disso.

A ficha de fatos não registra outras alternativas avaliadas para esta parte.

## Perguntas "e se...?"

Quase todas as respostas sobre o `YouTubeBroadcastService` são leitura do código. Só uma foi observada contra o YouTube real: o canal sem lives liberadas, na noite de 2026-12-24. A primeira live de verdade (2026-12-25) não passou por nenhum destes casos, pelo que o log registrou: os únicos avisos foram dois do `ffmpeg`, ao fechar o fluxo.

| E se... | Resposta |
|---|---|
| O refresh token for revogado ou vencer? | O Google recusa o pedido **do site**, que responde `502` (`Refused`) ao programa e registra o motivo no log **dele**. No programa, `The site answered BadGateway for ...` e `The site gave no access to YouTube.` uma vez por minuto enquanto houver partida. Nenhuma transmissão é criada. O jogo fica aberto no servidor, sem captura. O conserto é no site: gravar um refresh token novo em **Administração > Configurações > Transmissões** |
| Ninguém preencheu as credenciais do YouTube no site? | `409` (`NotConfigured`): o mesmo efeito no programa, com `Conflict` no log |
| A chave de transmissão for trocada no site e o `.env` ficar com a antiga? | `401` no pedido de token (e na leitura do plano). O programa segue detectando partidas com o último plano que leu, abre o jogo, e falha ao criar a transmissão uma vez por minuto. Reiniciado, não lê plano nenhum e fica parado |
| O site estiver fora do ar na hora de encerrar a live? | `EndAsync` lança, o diretor registra `The broadcast could not be ended` e segue para `Idle`. Se a live estava no ar, o `enableAutoStop` deve encerrá-la quando o vídeo parar |
| Alguém tiver a chave de transmissão? | Pode ler o plano e pedir tokens de acesso ao canal, de uma hora cada, enquanto a chave valer. Não consegue o refresh token nem o client secret. Gerar outra chave no site invalida a anterior na hora |
| O canal não tiver lives liberadas? | O YouTube recusa com 403, e a mensagem aparece no log (teste `AnErrorSaysWhatYouTubeAnswered`). A liberação de lives num canal novo leva até 24 h |
| Alguém apagar a chave de stream no YouTube Studio? | Na partida seguinte o passo 2 não a encontra, e o passo 3 cria outra com o mesmo nome |
| Houver duas chaves com o mesmo nome no canal? | Vale a primeira que o YouTube listar |
| O canal tiver mais de 50 chaves? | Só a primeira página é lida. Se a chave deste contêiner não estiver nela, o programa cria outra a cada partida |
| Uma das chaves listadas vier sem endereço ou sem nome? | `YouTubeStream.From` lança `HttpRequestException` (`YouTube sent a stream without its address.`) ao ler esse item, e a busca inteira falha, mesmo que a chave certa esteja na lista (os itens depois da chave encontrada não chegam a ser lidos) |
| A partida durar 3 horas? | Nada muda: cada `UpdateAsync` e o `EndAsync` pedem um token novo ao site |
| O YouTube recusar a mudança de título? | Aviso no log e nova tentativa 30 s depois, até dar certo ou a transmissão terminar. O vídeo não é afetado |
| O YouTube recusar o encerramento, ou não responder à pergunta do estado que agora vem antes dele? | Aviso no log, sessão encerrada do lado do programa (teste `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne`). O encerramento não é tentado de novo. Se a live chegou a entrar no ar, o `enableAutoStop` deve encerrá-la quando o vídeo parar |
| O publicador não conseguir enviar nada? | A transmissão foi criada e ligada, mas nunca recebe vídeo. No fim, o programa pergunta o estado; se o YouTube responder `ready`, a transmissão é **apagada** do canal, com `The broadcast never went on the air and was removed from YouTube.` no log (testes unitários; o apagar foi visto no YouTube em 2027-01-01, numa transmissão parada antes de receber vídeo: [a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)). Se a rede inteira estiver fora, a pergunta falha, sai `The broadcast could not be ended`, e a transmissão fica agendada no canal |
| O YouTube encerrar a transmissão sozinho no meio da partida (o envio ficou mais de um minuto sem chegar)? | Em até um minuto o programa fica sabendo, registra o erro `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.`, para a captura e o envio e abre **outra transmissão**, na mesma chave; o jogo continua aberto. O que tinha sido capturado e ainda não enviado (no máximo um atraso) se perde. Desde 2027-01-01 uma partida tem no máximo três transmissões: quando o YouTube encerra a terceira, o erro é `YouTube ended the broadcast in the middle of the match, which already had 3 broadcasts. The rest of the match is not broadcast.`, o programa fecha tudo (o jogo também) e só transmite de novo na partida seguinte. Testes unitários; visto no YouTube em 2027-01-01 ([a live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01) · [Diretor da sessão](07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)) |
| A transmissão for removida pelo YouTube (`revoked`) ou apagada por alguém durante a partida? | Nada muda: o estado não é `complete`, e só `complete` abre outra transmissão. O programa segue enviando para uma chave sem transmissão até a partida acabar |
| O programa for morto sem chance de encerrar? | A live fica como estava. Se estava no ar, depende do `enableAutoStop`. Desde a noite de 2026-12-25, o site deixa de mostrar o vídeo sozinho, 90 s depois do último anúncio ([as perguntas do anúncio](#perguntas-e-se-do-anúncio)) |
| `Kind` for `Rtmp` e `RtmpUrl` estiver vazio? | `StartAsync` devolve um endereço vazio. O `ffmpeg` publicador falha ao abrir e o publicador tenta de novo a cada 2 s, com um aviso por tentativa |
| O título passar do tamanho que o YouTube aceita? | Não passa: o `BroadcastWriter` tira `<` e `>` e corta em 100 caracteres. Antes de 2026-12-24, um nome de servidor comprido fazia **toda** tentativa de criar a transmissão falhar, a partida inteira |
| A descrição passar de 5000 caracteres numa noite com muitos jogos? | Não passa: os jogos mais antigos viram uma linha cada, e em último caso o texto é cortado ([página 12](12-titulo-e-descricao-da-transmissao.md)) |

## Testes do módulo

### `YouTubeBroadcastServiceTests` — 27 testes, 36 casos

Arquivo: [`tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs). O serviço é criado com um `HttpClient` sobre o `FakeHttpHandler` (que faz o papel do YouTube), um `FakeHubClient` que entrega o token `token-1` (o papel do site) e um relógio parado em 2026-12-23 20:00 UTC (`Clock.Start`). O plano é `Plans.Of(Plans.Title, BroadcastPrivacy.Unlisted, 60)`: servidor `competitive-1`, privacidade `Unlisted`. A descrição usada tem o título `Dark Carnival 812 x 640 | Competitive 1` e um texto de duas linhas. As respostas enfileiradas são **só as do YouTube**: o token não passa pelo `FakeHttpHandler`.

| Teste | Respostas enfileiradas | O que prova |
|---|---|---|
| `TheBroadcastUsesTheStreamOfTheChannelNamedAfterTheServer` | lista com **duas** chaves (`competitive-2` e `competitive-1`); transmissão; ligação | Escolhe a chave pelo nome do servidor, e não a primeira da lista. Devolve o endereço **RTMPS** + `/key-1`. Faz exatamente 3 requisições ao YouTube. A URL da ligação leva `id=broadcast-1` e `streamId=stream-1` |
| `AStreamNamedAfterTheServerIsCreatedWhenTheChannelHasNone` | lista só com a chave de outro servidor; chave criada; transmissão; ligação | A segunda requisição é um `POST` com o título `competitive-1` e `isReusable: true` |
| `TheBroadcastStartsAndStopsByItselfWithNormalLatencyAndThePrivacyOfThePlan` | lista; transmissão; ligação | O corpo da criação: título, `scheduledStartTime` = `2026-12-23T20:00:00.0000000+00:00`, `privacyStatus` = `unlisted` (a do plano), `enableAutoStart` e `enableAutoStop` verdadeiros, `latencyPreference` = `normal` |
| `EveryCallCarriesTheAccessTokenOfTheSite` | lista vazia; chave criada; transmissão; ligação | O token é pedido ao site **uma** vez; as 4 requisições levam `Bearer token-1` e todas vão para `https://www.googleapis.com/youtube/v3/`: o serviço não fala mais com o endereço de token do Google |
| `WithoutTheAccessOfTheSiteNothingIsAskedOfYouTube` | nenhuma | Com o site sem dar o token, `StartAsync`, `UpdateAsync` e `EndAsync` lançam `HttpRequestException` (`The site gave no access to YouTube.`) e **nenhuma** requisição chega ao YouTube |
| `TheBroadcastIsCreatedWithItsTitleAndItsDescription` | lista; transmissão; ligação | O corpo da criação leva o título em `snippet.title` e o texto em `snippet.description` |
| `TheTitleAndTheDescriptionAreChangedOnTheBroadcastThatIsOnAir` | as três da criação; resposta da atualização | O token foi pedido **duas** vezes (uma por método). A quarta requisição é um `PUT` em `liveBroadcasts?part=id,snippet`, com `Bearer token-1`, o `id` da transmissão, o título, a descrição e o **mesmo** `scheduledStartTime` da criação |
| `ABroadcastThatIsNotOfYouTubeIsNotChanged` | nenhuma | `UpdateAsync` numa transmissão sem `Id` não pede token nem faz requisição |
| `EndingCompletesABroadcastThatIsOnTheAir` (era `EndingCompletesTheBroadcast`) | a transmissão `broadcast-1` com `lifeCycleStatus` = `live`; resposta do encerramento | Duas requisições e um token: um `GET` em `liveBroadcasts?part=id,snippet,status` com `id=broadcast-1`, e depois um `POST` cuja URL tem `liveBroadcasts/transition`, `broadcastStatus=complete` e `id=broadcast-1`, com `Bearer token-1` |
| `EndingRemovesABroadcastThatNeverWentOnTheAir` (2 casos) | a transmissão com `lifeCycleStatus` = `created` ou `ready`; um `204` sem corpo | A segunda requisição é um `DELETE` em `https://www.googleapis.com/youtube/v3/liveBroadcasts?id=broadcast-1`, com `Bearer token-1`, e o log ganha uma linha com `never went on the air` |
| `EndingLeavesABroadcastYouTubeAlreadyEndedAsItIs` | a transmissão com `lifeCycleStatus` = `complete` | Uma requisição só, o `GET` da pergunta: nada é pedido a uma transmissão que já acabou |
| `EndingNeverRemovesABroadcastThatMayBeOnTheAir` (2 casos) | a transmissão com `lifeCycleStatus` = `testing` ou `liveStarting`; resposta do encerramento | A segunda requisição é o `POST` com `broadcastStatus=complete`, e não um `DELETE`. É uma guarda: passa antes e depois da mudança, e falha se a regra do apagar for alargada |
| `ABroadcastThatCannotBeBoundToItsStreamIsRemoved` | lista; transmissão; um `403` na ligação; um `204` sem corpo | `StartAsync` lança exatamente `HttpRequestException`, com a mensagem da **ligação**. Quatro requisições; a quarta é um `DELETE` em `liveBroadcasts?id=broadcast-1`, com `Bearer token-1`, e o log ganha uma linha com `was removed` |
| `ABroadcastThatCannotBeRemovedStillFailsWithWhatTheBindAnswered` | lista; transmissão; um `403` na ligação; um `503` no apagar | A exceção continua sendo a da ligação. A falha do apagar vai para o log, numa linha com `stays on the channel` e a resposta do YouTube (`Backend error`) |
| `AnErrorSaysWhatYouTubeAnswered` | 403 com uma mensagem de erro | `StartAsync` lança `HttpRequestException` cuja mensagem contém `403` e o texto do YouTube |
| `AnAnswerThatTakesTooLongFailsAsARefusedOne` | nenhuma; o `FakeHttpHandler` com `TimesOut` ligado | `StartAsync` lança **exatamente** `HttpRequestException` (`Assert.ThrowsExactlyAsync`), com `too long` na mensagem: o cancelamento do tempo limite não sai do serviço. Teste novo de 2026-12-24 |
| `ARequestCancelledByTheProgramStaysACancellation` | nenhuma; o `FakeHttpHandler` com `TimesOut` ligado, e um `CancellationTokenSource` **já cancelado** passado a `StartAsync` | `StartAsync` lança `OperationCanceledException` (`Assert.ThrowsAsync`, que aceita também um tipo derivado): só a resposta que demora vira uma recusa; quando é o programa que cancela, ao ser desligado, o cancelamento continua sendo um cancelamento. Teste novo da segunda revisão de 2026-12-24: até então nada provava que parar o programa não era lido como "o YouTube demorou" |
| `AnAnswerThatCannotBeReadFailsAsARefusedOne` | 200 com o corpo `<html>` | `StartAsync` lança exatamente `HttpRequestException`, com `could not be read` na mensagem. Teste novo de 2026-12-24 |
| `YouTubeSaysHowFarTheBroadcastWent` (8 casos; era `ABroadcastIsLiveOnlyWhenYouTubePlaysIt`, com 4) | a transmissão `broadcast-1` com o `lifeCycleStatus` da linha de dados, um para cada valor da API | `Stage` do `LiveStatus` é `Upcoming` para `created` e `ready`, `Live` para `live`, `Over` para `complete` e `Unknown` para `testStarting`, `testing`, `liveStarting` e `revoked`. A requisição é um `GET` com `Bearer token-1`, e a URL tem `liveBroadcasts?part=id,snippet,status` e `id=broadcast-1`. Teste novo da noite de 2026-12-25 |
| `YouTubeSaysWhenTheVideoStarted` | a transmissão `broadcast-1` no ar, com `actualStartTime` | `StartedAt` é a hora que o YouTube respondeu. Teste novo de 2026-12-29 |
| `ABroadcastYouTubeDoesNotKnowIsNotLive` | `{ "items": [] }` | Uma resposta sem a transmissão dá um `LiveStatus` com `Stage` `Unknown` e sem hora de começo. Idem |
| `ABroadcastThatIsNotOfYouTubeIsNotAskedAbout` | nenhuma | `LiveStatusAsync` numa transmissão sem `Id` devolve um `LiveStatus` com `Stage` `Unknown` e não faz requisição. Idem |
| `TheVideoOfTheBroadcastIsAllowedOnOtherSitesWithWhatTheChannelChoseForIt` | o vídeo `broadcast-1` com `privacyStatus` = `unlisted`, `license` = `creativeCommon`, `embeddable` e `publicStatsViewable` falsos; a resposta da mudança, com `embeddable` verdadeiro | `AllowOnOtherSitesAsync` faz um `GET` em `videos?part=id,status&id=broadcast-1` e um `PUT` em `videos?part=id,status`. O corpo do `PUT` leva o `id`, `embeddable` verdadeiro, a privacidade, a licença e as estatísticas públicas como foram lidas, `selfDeclaredMadeForKids` falso, e só esses cinco campos no `status`. Teste da noite de 2026-12-25 |
| `AnAnswerThatLeavesTheVideoOffOtherSitesIsARefusal` | o vídeo público com `embeddable` falso; a resposta da mudança **também** com `embeddable` falso | `AllowOnOtherSitesAsync` lança exatamente `HttpRequestException`, com `without allowing` na mensagem: um 200 que não atende o pedido vale como recusa. Idem |
| `AVideoWithoutItsPrivacyIsNotChanged` | o vídeo sem a parte `status` | Lança exatamente `HttpRequestException`, com `without its privacy` na mensagem, e só **uma** requisição sai: o `PUT` não é enviado. Idem |
| `AVideoYouTubeDoesNotKnowIsNotChanged` | `{ "items": [] }` | Lança exatamente `HttpRequestException`, com `does not know the video` na mensagem, e só uma requisição sai. Idem |
| `TheBroadcastIsCreatedWithoutAskingForEmbedding` | lista; transmissão; ligação | O corpo da criação **não** tem `contentDetails.enableEmbed`, e a criação faz só as 3 requisições de sempre: o pedido de incorporação não sai junto. Idem |

O que esses testes garantem: **o programa envia o que o código diz que envia**. O que eles não garantem: que o YouTube aceite essas requisições e reaja como esperado, nem que o site consiga de fato o token no Google. Isso só os serviços reais dizem, e a live de 2026-12-25 disse para o caminho sem falhas: o site conseguiu o token, e o YouTube aceitou a criação, a ligação com a chave de stream, a mudança de título e o encerramento. Para os caminhos de falha (uma recusa ou uma demora no meio de uma live), continua valendo só o que os testes unitários provam. O que esta revisão trouxe foi visto em parte, na live de teste de 2027-01-01: o apagar da transmissão que nunca entrou no ar, o fim que pergunta o estado antes de agir e a resposta `complete` de uma transmissão que o YouTube encerrou sozinho ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)). O apagar da transmissão que não foi ligada e os outros estados lidos **não foram vistos contra o YouTube de verdade**. Duas lives ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor.

O pedido do token em si (método, endereço, cabeçalho com a chave, respostas 401, 409 e 502) é testado em `HubClientTests` ([página 02](02-hub-e-deteccao-de-partida.md)).

### `BroadcastAnnouncerTests` — 22 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Broadcasts/BroadcastAnnouncerTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/BroadcastAnnouncerTests.cs), da noite de 2026-12-25. Um anunciador de verdade, com `FakeHubClient` (que guarda em `OnAir` cada vídeo anunciado e conta em `OffAir` os avisos de fim), `FakeBroadcastService` (com os interruptores `IsLive`, `EndedByYouTube`, `FailsToSayWhetherItIsLive` e `FailsToAllowOnOtherSites`; `EndedByYouTube` é o identificador da transmissão que o YouTube encerrou, e só ela é respondida como encerrada; `StatusReads` conta as perguntas; os dois últimos fazem `LiveStatusAsync` e `AllowOnOtherSitesAsync` lançar `HttpRequestException`; a lista `AllowedOnOtherSites` guarda cada pedido de incorporação aceito, e `AllowOnOtherSitesTries` conta as tentativas) e o relógio de mentira. O apoio `FollowAsync(anunciador, transmissão, duração)` faz o papel do diretor: chama `FollowAsync` uma vez por segundo e adianta o relógio 1 s. A transmissão dos testes tem o identificador `broadcast-1`; a "sem vídeo" não tem `Id`.

| Teste | Cenário | O que prova |
|---|---|---|
| `TheSiteIsNotToldWhileYouTubeDoesNotPlayTheBroadcast` | O YouTube responde "não está no ar"; 40 s | Nenhum anúncio ao site |
| `TheSiteIsToldTheVideoOnceYouTubePlaysTheBroadcast` | 20 s sem estar no ar; o YouTube passa a responder `live`; mais 20 s | Um anúncio, com `broadcast-1` |
| `YouTubeIsAskedOnceToAllowTheBroadcastOnOtherSitesWhenItGoesOnTheAir` | 20 s sem estar no ar; o YouTube passa a responder `live`; mais 41 s | Nenhum pedido de incorporação antes de a transmissão entrar no ar; depois, **um** só, com `broadcast-1`, mesmo com mais anúncios |
| `TheSiteIsToldTheVideoEvenWhenYouTubeDoesNotAllowItOnOtherSites` | No ar; o pedido de incorporação falha; 1 s | Um anúncio ao site, com `broadcast-1`: a recusa não cala o aviso |
| `YouTubeIsAskedAgainAtTheNextReportAfterARefusalUntilItAccepts` | No ar; o pedido falha por 20 s; depois passa a dar certo; mais 40 s | Duas tentativas, e um pedido aceito: depois de aceito, não é repetido. Teste do pull request #15 |
| `YouTubeIsNotAskedForeverWhenItKeepsRefusing` | No ar; o pedido falha sempre; oito anúncios | Cinco tentativas (`AppConsts.EmbedTries`) e oito anúncios ao site: o pedido para, o aviso não. Idem |
| `TheNextBroadcastIsToldAndAllowedOnOtherSitesAgain` | No ar; 1 s; `CloseAsync`; mais 1 s | Dois anúncios e dois pedidos de incorporação: a transmissão seguinte ganha o dela. Idem |
| `TheSiteIsToldAgainAtEveryReportWhileTheBroadcastLasts` | No ar desde o começo; 41 s | Três anúncios: aos 0, aos 20 e aos 40 s |
| `ABroadcastOnTheAirStaysOnTheAirWhenYouTubeStopsAnswering` | No ar; 1 s; o YouTube passa a falhar; mais 21 s | Dois anúncios: uma transmissão que já está no ar continua sendo anunciada quando o YouTube para de responder |
| `ABroadcastYouTubeSaysNothingAboutIsNotOnTheAir` | O YouTube falha desde o começo; 20 s | Nenhum anúncio, e nenhuma exceção sai do anunciador |
| `ABroadcastWithoutAVideoOfYouTubeIsNotTold` | Uma transmissão sem `Id`, com o serviço respondendo `live`; 20 s | Nenhum anúncio |
| `ClosingTellsTheSiteTheBroadcastLeftTheAir` | No ar; 1 s; `CloseAsync` | Um aviso de fim |
| `ClosingABroadcastThatNeverWentOnTheAirTellsNothing` | Fora do ar; 1 s; `CloseAsync` | Nenhum aviso de fim |
| `TheNextBroadcastIsAskedAboutAgain` | No ar; 1 s; `CloseAsync`; o YouTube volta a responder "não está no ar"; 1 s | Continua com **um** anúncio só: a transmissão seguinte não herda o "no ar" da anterior, e é perguntada de novo |
| `TheSiteIsToldWhereTheVideoIsAtAMomentOfTheMatch` | No ar, com o vídeo começado 72 s depois da captura e 60 s de atraso no envio; mais tarde o envio abre outra vez, com 585 s de vídeo já enviados | O primeiro anúncio leva a posição −12 e o segundo a 573, cada um com o horário da captura; o YouTube é perguntado uma vez só. Os três últimos são de 2026-12-29 |
| `WithoutTheStartOfTheVideoTheSiteIsStillToldAndYouTubeIsAskedAgain` | No ar, mas o YouTube ainda não diz quando o vídeo começou; ele passa a dizer no anúncio seguinte | O primeiro anúncio vai sem a posição, e o segundo com ela |
| `TheStartOfTheVideoIsAskedAgainForTheNextBroadcast` | No ar; 1 s; `CloseAsync`; outra transmissão, começada 40 s depois | A segunda transmissão usa a hora em que ela começou, e não a da anterior |
| `ABroadcastOnTheAirIsAskedAboutAgainOnceAMinute` | No ar, com a hora do começo conhecida; 3 minutos | Três perguntas ao YouTube (`StatusReads`), e `IsOver` falso. Os cinco últimos são desta revisão |
| `ABroadcastYouTubeEndedByItselfIsOver` | No ar; 1 s; o YouTube passa a responder que a transmissão acabou; o resto do minuto | `IsOver` continua falso até a pergunta seguinte, e fica verdadeiro com ela |
| `ABroadcastOnTheAirIsNotOverWhenYouTubeStopsAnswering` | No ar; 1 s; o YouTube passa a falhar; 3 minutos | `IsOver` falso: uma pergunta sem resposta não encerra nada |
| `TheNextBroadcastIsNotOverBecauseTheLastOneWas` | Uma transmissão que o YouTube encerrou; 1 s; `CloseAsync` | `IsOver` era verdadeiro antes de fechar e é falso depois |
| `TheStartOfTheVideoIsKeptWhenYouTubeStopsSayingIt` | No ar, com o vídeo começado 50 s depois da captura e 60 s de atraso; o YouTube deixa de dizer a hora do começo; mais 1 minuto | Duas perguntas, e o último anúncio ainda leva a posição (10): a hora que já se sabia não é apagada |

O que esses testes **não** provam: que o YouTube responda `live` no momento em que o vídeo começa a tocar para o público, que ele atenda o pedido de incorporação, que o site aceite as duas chamadas, e que a página do servidor mostre o vídeo. Isso só os serviços reais dizem, e o teste de produção da noite de 2026-12-25 disse para o caminho sem falhas: o YouTube respondeu `live`, o site foi avisado, a página mostrou o vídeo e, com o pedido feito na entrada no ar, o vídeo tocou dentro dela ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)).

### O resto

| O quê | Como é exercitado |
|---|---|
| `RtmpBroadcastService` | Sem teste unitário (são 38 linhas sem lógica, com o `LiveStatusAsync` e o `AllowOnOtherSitesAsync` da noite de 2026-12-25). Usado no teste do contêiner e no teste ponta a ponta |
| As duas chamadas ao site do vídeo no ar | `HubClientTests.TheVideoOnTheAirIsToldWithTheKey`, `TheEndOfTheBroadcastIsToldWithTheKey` e `ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast` ([página 02](02-hub-e-deteccao-de-partida.md)) |
| O anúncio ligado ao diretor | `StreamDirectorTests.TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent` ([página 07](07-diretor-da-sessao.md)) |
| A transmissão que o YouTube encerra no meio da partida | Oito testes de `StreamDirectorTests` (seis desta revisão e os dois do limite de três transmissões por partida, de 2027-01-01), a começar por `ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne` ([página 07](07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)) |
| A privacidade e o nome da chave saindo do plano | `StreamDirectorTests.TheBroadcastIsCreatedWithThePrivacyAndTheServerOfThePlan` ([página 07](07-diretor-da-sessao.md)) |
| O título e a descrição | `BroadcastWriterTests` (8) e `BroadcastJournalTests` (8), descritos na [página 12](12-titulo-e-descricao-da-transmissao.md); e `StreamDirectorTests.TheTitleHasTheCampaignAndTheServer`: o primeiro título é `Dark Carnival \| Competitive 1` |
| O encerramento que falha | `StreamDirectorTests.ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne`, com o `FakeBroadcastService` configurado para lançar `HttpRequestException("YouTube answered 403.")`. O teste `...TakesTooLongToEndDoesNotHoldTheNextOne`, com `TaskCanceledException`, foi apagado em 2026-12-24: o diretor não recebe mais esse tipo do serviço, e a troca é provada aqui, pelos dois testes novos da tabela de cima |
| A criação que falha e é tentada de novo pelo laço | `StreamWorkerTests.ABroadcastThatYouTubeRefusesToCreateIsTriedAgain` (até 2026-12-24, `...TakesTooLongToCreateIsTriedAgain`, com `TaskCanceledException`) |
| Uma transmissão por partida | `StreamDirectorTests.ANewMatchGetsANewBroadcast`: duas partidas, dois títulos registrados |

## ✅ Autoavaliação

1. Qual é a diferença entre "transmissão" e "chave de stream", e qual das duas é criada a cada partida?
   <details><summary>Resposta</summary>A transmissão (<code>liveBroadcast</code>) é o evento que o público abre, com título e privacidade. A chave de stream (<code>liveStream</code>) é o ponto de entrada do vídeo. A transmissão é criada a cada partida; a chave é reutilizada, e só é criada se não existir uma com o nome do servidor (o identificador público dele no site).</details>
2. Quantas requisições `StartAsync` faz, e do que depende o número?
   <details><summary>Resposta</summary>Quatro quando a chave de stream já existe: uma ao site (o token) e três ao YouTube (lista de chaves, criação da transmissão, ligação). Cinco quando precisa criar a chave. Uma a mais, a que apaga a transmissão recém-criada, quando a ligação falha.</details>
3. Onde está, nas requisições ao YouTube, o pedido de 1 minuto de atraso?
   <details><summary>Resposta</summary>Em lugar nenhum. O atraso é feito inteiro pelo programa, na fila de segmentos. O YouTube recebe o vídeo já atrasado.</details>
4. Por que `EndAsync` pede um token de acesso novo, em vez de usar o do `StartAsync`?
   <details><summary>Resposta</summary>Porque o serviço não guarda token, e o do começo provavelmente já venceu: um token de acesso dura cerca de uma hora, e a partida pode durar mais.</details>
5. Dois contêineres dividem um canal. O que impede que os dois usem a mesma chave de stream, e em que caso isso ainda pode acontecer?
   <details><summary>Resposta</summary>O nome da chave de stream é o identificador público do servidor de jogo, que vem no plano; cada contêiner tem a chave de transmissão de um servidor, então os nomes são diferentes. Ainda pode acontecer se a <strong>mesma</strong> chave de transmissão for posta em dois contêineres: os dois recebem o mesmo plano e enviam para o mesmo ponto de entrada.</details>
6. O YouTube responde 403 ao pedido de encerramento. O programa fica preso?
   <details><summary>Resposta</summary>Não. O <code>StreamDirector</code> captura a <code>HttpRequestException</code>, registra um aviso e volta para <code>Idle</code>, pronto para a próxima partida.</details>
7. O que, nesta página, foi verificado contra o YouTube de verdade?
   <details><summary>Resposta</summary>O caminho sem falhas, uma vez. As requisições foram verificadas por testes unitários contra um servidor HTTP de mentira. Do serviço real viram-se duas coisas. Na noite de 2026-12-24, o site entregou um token (o pedido respondeu <code>200</code>) e o YouTube <strong>recusou</strong> a criação da transmissão 31 vezes, com as lives do canal ainda bloqueadas. Na manhã de 2026-12-25, a primeira live de verdade: a criação aceita, a ligação com a chave de stream, a entrada no ar, a mudança de título (a campanha entrou no título) e o encerramento funcionaram, e a gravação ficou no canal. Duas lives ao mesmo tempo foram vistas em 2026-12-26. Em 2027-01-01, numa live de teste, o YouTube aceitou apagar uma transmissão que nunca entrou no ar e respondeu <code>complete</code> depois de encerrar sozinho uma transmissão sem vídeo. Continuam não testados: o YouTube recusando ou não respondendo no meio de uma live, uma queda de conexão durante uma live de verdade, o placar no título depois de um mapa terminar e o conteúdo da descrição (não registrados nessa live). Na noite de 2026-12-25, com transmissões públicas de verdade: a pergunta "está no ar?" (<code>LiveStatusAsync</code>) respondida com <code>live</code>, o anúncio do vídeo ao site e o pedido de incorporação feito com a transmissão no ar (<code>AllowOnOtherSitesAsync</code>, na forma do pull request #14), depois do qual o vídeo tocou dentro do site. A forma de hoje desse pedido (pull request #15) foi aceita pelo YouTube em mais duas transmissões de produção nessa noite; a repetição depois de uma recusa só tem testes unitários, e uma transmissão privada ou não listada com ele não foi testada. Também não foram vistos no YouTube, só nos testes unitários: o apagar de uma transmissão que não pôde ser ligada ou que nunca entrou no ar, o fim que pergunta o estado antes, e a transmissão nova depois de o YouTube encerrar uma no meio da partida, com o limite de três transmissões por partida (2027-01-01).</details>
8. Por que o `Broadcast` guarda `ScheduledAt`?
   <details><summary>Resposta</summary>Porque a atualização de uma transmissão (<code>liveBroadcasts.update</code> com <code>part=id,snippet</code>) exige o <code>scheduledStartTime</code> de novo. O programa envia de volta o mesmo horário usado na criação, sem precisar ler a transmissão antes.</details>
9. Com `Kind = Rtmp`, o que acontece com o título e a descrição?
   <details><summary>Resposta</summary>São calculados do mesmo jeito, mas <code>RtmpBroadcastService.UpdateAsync</code> não faz nada. O único lugar em que o título aparece é o log: <code>The title of the broadcast became "..."</code>.</details>
10. Quais credenciais do YouTube existem na máquina que transmite, e quais ficam só no site?
    <details><summary>Resposta</summary>Na máquina, nenhuma credencial do Google fica guardada: ela recebe, a cada uso, um token de acesso que vale cerca de uma hora. O Client ID, o Client secret e o Refresh token ficam só no site, em Administração &gt; Configurações &gt; Transmissões. O que a máquina guarda é a chave de transmissão, que é do site, não do Google.</details>
11. O log mostra `The site gave no access to YouTube.`. Onde procurar o motivo?
    <details><summary>Resposta</summary>Na linha de aviso logo antes, do <code>HubClient</code>: <code>The site answered Unauthorized</code> (a chave de transmissão), <code>Conflict</code> (faltam as credenciais no site) ou <code>BadGateway</code> (o Google recusou, ou o site não o alcançou), ou então <code>The site could not be reached</code> / <code>took too long to answer</code>. No caso do <code>BadGateway</code>, o detalhe está no log do site.</details>
12. O programa pede a incorporação do vídeo só quando a transmissão entra no ar, e não na criação. Por quê, e o que esse porquê **não** prova?
    <details><summary>Resposta</summary>Porque foi a ordem que funcionou em produção, na noite de 2026-12-25. Sem pedido, a transmissão nasceu com a incorporação desligada (o player respondeu erro 150). Pedida na criação (<code>contentDetails.enableEmbed</code>), o YouTube recusou a transmissão inteira (<code>400 invalidEmbedSetting</code>). Pedida no vídeo logo depois da criação, respondeu 200 e ignorou. Pedida com a transmissão no ar, funcionou. O que isso não prova: que o momento do pedido seja a causa. Nessa mesma noite os recursos avançados do canal passaram de qualificados a ativados, e ninguém registrou quando; o teste não diz qual das duas mudanças decidiu, nem se as duas são necessárias.</details>
