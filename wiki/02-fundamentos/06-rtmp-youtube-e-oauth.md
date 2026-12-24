# RTMP, YouTube e OAuth

[← ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md) · [Início](../README.md) · Próximo: [SourceMod e SourcePawn →](07-sourcemod-e-sourcepawn.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** **RTMP** é o protocolo com que um codificador envia vídeo ao vivo a uma plataforma; no YouTube, o vídeo chega a um **fluxo** (a chave de transmissão), que precisa estar **vinculado** a uma **transmissão** (a página que o público abre); o programa cria e vincula as duas pela **YouTube Data API**, autorizado por um **refresh token** do **OAuth 2.0**, sem nunca conhecer a senha da conta Google.

> ⚠️ **Atenção.** O **programa** ainda não falou com o YouTube de verdade. Em 2026-12-24 a configuração do Google foi feita (projeto, tela de consentimento publicada, cliente OAuth) e o *refresh token* do canal foi obtido e conferido lendo o canal pela API, à mão ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)). Criar, vincular, renomear e encerrar uma transmissão **não foram testados contra o serviço real**. O que existe para isso são nove testes unitários que conferem as requisições que o programa monta, com respostas de mentira. O envio por RTMP foi testado de ponta a ponta contra um servidor RTMP local. Tudo o que esta página diz sobre o comportamento do YouTube vem da documentação dele e da leitura do código, não de uma live que foi ao ar.

## O problema que isso resolve

Depois da [página anterior](05-ffmpeg-captura-e-segmentos.md), o vídeo existe: segmentos de 2 segundos numa pasta. Faltam três coisas para ele virar uma live:

1. **Levar o vídeo até o YouTube.** Não é um upload de arquivo: é um fluxo contínuo, que não tem fim conhecido.
2. **Criar a live.** Cada partida é uma transmissão nova, com título próprio ("campanha placar | servidor") e uma descrição, e os dois são reescritos enquanto ela está no ar. No uso normal, alguém abre o YouTube Studio e clica. Aqui ninguém clica.
3. **Agir em nome do canal.** Criar uma live é uma ação do dono do canal. O programa precisa dessa permissão sem guardar a senha da conta Google, e sem poder fazer mais do que precisa.

| Problema | Tecnologia |
|---|---|
| Levar o vídeo | **RTMP**, com o vídeo embalado em **FLV** |
| Criar, vincular e encerrar a live | **YouTube Data API v3** (recursos `liveStreams` e `liveBroadcasts`) |
| Permissão para agir no canal | **OAuth 2.0**, com um refresh token |

## Analogia

> 💡 **Analogia.** O OAuth é uma **procuração**. O dono do canal vai uma vez ao cartório (a tela de consentimento do Google) e assina: "autorizo o programa X a gerenciar as transmissões do meu canal". O papel que sai dali é o **refresh token**: fica guardado e vale até ser revogado. Cada vez que o programa precisa agir, ele mostra a procuração no balcão e recebe um **crachá de visitante** válido por uma hora, o **access token**. É o crachá que abre as portas; a procuração nunca circula pelo prédio.

Onde a analogia deixa de valer: uma procuração traz o nome de quem pode usá-la. O refresh token é **ao portador**: quem o tiver, junto com a identificação do programa (o *client id* e o *client secret*), age no canal. Por isso os três ficam só no arquivo `.env` da máquina, fora do git.

> 💡 **Analogia.** No YouTube, o **fluxo** é uma doca de carga com endereço fixo: o caminhão (o `ffmpeg`) sempre entrega na mesma. A **transmissão** é o evento da noite, com nome e plateia. O **vínculo** é o aviso "o que chegar na doca 3 vai para o palco do evento de hoje". Onde deixa de valer: uma doca aceita qualquer caminhão. O fluxo só aceita quem conhece a chave, que é parte do endereço.

## Como funciona

### RTMP e FLV

**RTMP** (*Real-Time Messaging Protocol*) nasceu para o Flash Player. O Flash morreu, mas o protocolo sobreviveu numa função: é o padrão para um codificador **enviar** vídeo ao vivo a uma plataforma. O nome dessa etapa é **ingestão**.

- Roda sobre **TCP** (porta padrão `1935`). O **RTMPS** é o mesmo protocolo dentro de TLS, como o HTTPS em relação ao HTTP.
- O vídeo viaja no formato **FLV** (*Flash Video*), que carrega H.264 e AAC. Por isso o `ffmpeg` do envio termina com `-f flv`.
- O endereço tem três partes:

```
rtmps://a.rtmps.youtube.com/live2/<chave-de-transmissão>
└─┬──┘  └────────┬────────┘ └─┬─┘ └──────────┬─────────┘
protocolo     servidor     aplicação   nome do fluxo (a chave)
```

A **chave** é um segredo: quem a conhece pode transmitir no canal. Ela nunca deve aparecer em log, print ou documentação. O `ffmpeg` do envio escreve o endereço inteiro, com a chave, quando não consegue abrir o destino; por isso, desde 2026-12-24, o programa lê as mensagens dele e troca o endereço e a chave por `<hidden>` antes de pôr no log ([Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md)).

O RTMP só cobre o caminho **até** a plataforma. O público não assiste por RTMP: o YouTube recebe, recomprime em várias qualidades e distribui por HTTP.

```mermaid
flowchart LR
    S["Segmentos .ts<br/>(com 1 min de espera)"]
    F["ffmpeg do envio<br/>-c copy -f flv"]
    Y["YouTube<br/>ingestão RTMP(S)"]
    T["YouTube<br/>recompressão e distribuição"]
    P["Público"]
    S -- "pipe" --> F
    F -- "RTMP(S): FLV com H.264 + AAC" --> Y
    Y --> T
    T -- "HTTP, com o atraso do próprio YouTube" --> P
```

Repare no último trecho: o YouTube soma o atraso **dele** ao minuto do projeto. O público vê a partida com *pelo menos* um minuto de atraso, nunca menos.

### YouTube: transmissão, fluxo e vínculo

No YouTube Studio, "criar uma live" parece uma coisa só. Na API são três:

| Recurso da API | Nome nesta wiki | O que é | Vive quanto tempo |
|---|---|---|---|
| `liveBroadcast` | **Transmissão** | O evento que o público vê: título, descrição, privacidade, horário, a página com o player e o chat | Uma por partida |
| `liveStream` | **Fluxo** (ou chave de transmissão) | O ponto de entrada do vídeo: um endereço de ingestão e uma chave | Reutilizável: o mesmo para todas as partidas de um contêiner |
| `bind` | **Vínculo** | A ligação "esta transmissão recebe o vídeo deste fluxo" | Enquanto durar a transmissão |

```mermaid
flowchart TB
    subgraph CANAL["Canal do YouTube"]
        subgraph F1["Fluxo 'servidor-1' (reutilizável)"]
            K1["endereço de ingestão + chave"]
        end
        subgraph F2["Fluxo 'servidor-2' (reutilizável)"]
            K2["endereço de ingestão + chave"]
        end
        B1["Transmissão<br/>'Dark Carnival 812 x 640 | Servidor 1'"]
        B2["Transmissão<br/>'No Mercy | Servidor 1'"]
        B3["Transmissão<br/>'The Parish 420 x 388 | Servidor 2'"]
    end
    C1["Contêiner servidor-1"] -- "RTMP" --> K1
    C2["Contêiner servidor-2"] -- "RTMP" --> K2
    K1 -. "vínculo (1ª partida)" .-> B1
    K1 -. "vínculo (2ª partida)" .-> B2
    K2 -. "vínculo" .-> B3
```

Os títulos da figura são fictícios.

Por que separar? Porque o que muda a cada partida (título, horário) é diferente do que não muda (para onde o codificador envia). O programa procura o fluxo **pelo título** (`Stream:Broadcast:YouTube:StreamTitle`); se não acha, cria. Assim, a chave é a mesma entre partidas, e cada partida ganha uma transmissão nova.

### O ciclo de vida de uma transmissão

Uma transmissão passa por estados: criada, pronta (já vinculada), **ao vivo**, **encerrada**. O programa não empurra cada passo. Ele cria a transmissão com duas opções ligadas e deixa o YouTube fazer o resto:

| Opção | O que faz, segundo a documentação da API |
|---|---|
| `enableAutoStart: true` | A transmissão entra no ar sozinha quando o vídeo começa a chegar no fluxo vinculado |
| `enableAutoStop: true` | A transmissão se encerra sozinha pouco depois de o vídeo parar de chegar |
| `enableDvr: true` | O público pode voltar no tempo durante a live |
| `latencyPreference: "normal"` | A latência padrão do YouTube (a menor delas não interessa: o projeto **quer** atraso) |
| `privacyStatus` | `public`, `unlisted` ou `private`, de `Stream:Broadcast:YouTube:Privacy` |
| `selfDeclaredMadeForKids: false` | Declaração obrigatória: o conteúdo não é feito para crianças |

No fim da partida, depois de enviar o último segmento, o programa ainda pede explicitamente o encerramento (`transition` para `complete`). O `enableAutoStop` fica como rede de segurança.

### Várias lives num mesmo canal

Um canal aguenta várias lives ao mesmo tempo (até 10 fluxos ativos). Por isso os contêineres podem **compartilhar um canal**, desde que cada um use o **seu** fluxo:

```
servidor-1.env:  Stream__Broadcast__YouTube__StreamTitle=servidor-1
servidor-2.env:  Stream__Broadcast__YouTube__StreamTitle=servidor-2
```

Com o mesmo valor nos dois, os dois contêineres achariam o mesmo fluxo e enviariam vídeo com a mesma chave. Duas lives simultâneas num canal **não foram testadas**.

### OAuth 2.0: os papéis

O OAuth 2.0 é um padrão para **delegar** acesso: o dono de um recurso autoriza um programa a agir em nome dele, com limites, sem entregar a senha. Quatro papéis:

| Papel | Quem é, no projeto |
|---|---|
| **Dono do recurso** | A pessoa dona do canal do YouTube |
| **Cliente** | O programa. O Google o conhece por um par criado no Google Cloud: o **client id** (público) e o **client secret** (segredo) |
| **Servidor de autorização** | O Google: mostra a tela de consentimento e emite os tokens |
| **Servidor do recurso** | A YouTube Data API: aceita pedidos que trazem um token válido |

E um quinto conceito, o **escopo**: a lista do que foi autorizado. O projeto pede `https://www.googleapis.com/auth/youtube`, que cobre gerenciar a conta do YouTube. O token não serve para ler e-mails, por exemplo.

### Access token × refresh token

O consentimento acontece **uma vez**, com uma pessoa na frente do navegador. Dele saem dois tokens:

| | **Access token** | **Refresh token** |
|---|---|---|
| Para que serve | Vai em cada chamada à API, no cabeçalho `Authorization: Bearer ...` | Serve só para pedir um access token novo |
| Validade | Curta: cerca de uma hora | Longa: até ser revogado (com as exceções da próxima seção) |
| Quem vê | A API do YouTube | Só o servidor de autorização do Google |
| Onde fica | Na memória, durante a chamada | No `.env` do contêiner (`Stream__Broadcast__YouTube__RefreshToken`) |

```mermaid
sequenceDiagram
    autonumber
    participant D as Dono do canal (na configuração)
    participant G as Google (autorização)
    participant P as Programa
    participant Y as YouTube Data API
    Note over D,G: Uma vez, na configuração
    D->>G: abre a tela de consentimento (client id, escopo, acesso "offline")
    G-->>D: "Permitir que este app gerencie seu canal?"
    D->>G: Permitir
    G-->>D: código de autorização
    D->>G: troca o código por tokens (client id + client secret)
    G-->>D: access token + refresh token
    Note over D,P: o refresh token vai para o .env
    Note over P,Y: A cada partida, sem ninguém
    P->>G: POST /token (client id, client secret, refresh token)
    G-->>P: access token (vale ~1 h)
    P->>Y: chamadas com Authorization: Bearer <access token>
```

A metade de cima do diagrama é feita por uma pessoa, uma vez; o passo a passo está em [Canal do YouTube](../04-operacao/03-canal-do-youtube.md). A metade de baixo é o que o código faz.

### "Testing" × "In production": o token que expira em 7 dias

Todo cliente OAuth do Google pertence a um projeto, e o projeto tem uma tela de consentimento com um **estado de publicação**:

| Estado | Efeito no refresh token |
|---|---|
| **Testing** (o inicial) | O refresh token **expira em 7 dias** |
| **In production** | O refresh token não tem esse prazo |

"In production" aqui é só o nome do estado da tela de consentimento no Google Cloud (no console em português, "Testando" e "Em produção"). Não quer dizer que o programa está pronto para produção. Neste projeto o app foi publicado em 2026-12-24 e está "Em produção", sem verificação do Google, o que basta para o canal do próprio dono. Sem publicar, a transmissão automática pararia de funcionar uma semana depois de configurada, com o Google respondendo que a concessão é inválida.

Mesmo publicado, um refresh token deixa de valer se o dono revogar o acesso na conta Google ou se ficar muito tempo sem uso (a documentação do Google fala em seis meses).

### Cotas da API

A YouTube Data API não cobra por chamada, mas tem uma **cota diária por projeto**, medida em unidades. O valor padrão é de 10.000 unidades por dia para os métodos usados aqui. Cada operação custa um número de unidades. Pela tabela oficial de custos, consultada em 2026-12-24, **todos os métodos de `liveBroadcasts` e de `liveStreams` custam 1 unidade**, leitura ou escrita. A conta de uma partida, por essa tabela (confira os valores atuais no link do fim da página):

| Chamada | Quando | Custo |
|---|---|---|
| `liveStreams.list` | Toda partida | 1 |
| `liveStreams.insert` | Só na primeira vez (o fluxo é reutilizável) | 1 |
| `liveBroadcasts.insert` | Toda partida | 1 |
| `liveBroadcasts.bind` | Toda partida | 1 |
| `liveBroadcasts.update` | A cada mudança de título e descrição: no máximo uma a cada 30 s, e só quando o texto muda | 1 por mudança |
| `liveBroadcasts.transition` | Toda partida, no fim | 1 |
| **Total por partida** | | **4, mais 1 por mudança de título** (5 na primeira partida de um fluxo) |

> ⚠️ **Atenção: esta conta foi corrigida.** Até 2026-12-23, esta página dizia que as escritas custavam 50 unidades (151 por partida, cerca de 66 partidas por dia). A tabela oficial não diz isso para os métodos de transmissão ao vivo: são de 1 unidade. O número 50 vale para outros métodos da API, que o programa não usa.

Com esses custos, a cota padrão está longe de ser um limite numa noite normal: uma partida com dez mudanças de título gasta 14 unidades. O que consome cota de verdade é a **repetição de erro**: uma criação que falha é tentada de novo a cada 15 s enquanto a partida durar, e cada tentativa faz uma ou mais chamadas. O consumo real **não foi medido**, e nenhuma dessas chamadas rodou contra a API real.

A troca do refresh token por um access token é feita em outro serviço do Google e não entra nessa cota.

### O que o código chama

Tudo está em [`YouTubeBroadcastService`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs). O método que inicia uma transmissão:

```csharp
public async Task<Broadcast> StartAsync(BroadcastDescription description, CancellationToken cancellationToken)
{
    var token = await TokenAsync(cancellationToken);
    var stream = await FindStreamAsync(token, cancellationToken) ?? await CreateStreamAsync(token, cancellationToken);
    var scheduledAt = time.GetUtcNow();
    var id = await CreateBroadcastAsync(token, description, scheduledAt, cancellationToken);
    var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

    await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);

    return new Broadcast
    {
        Id = id,
        ScheduledAt = scheduledAt,
        IngestUrl = stream.IngestUrl
    };
}
```

| Linha | O que faz |
|---|---|
| `TokenAsync` | Troca o refresh token por um access token. Acontece em **toda** chamada de `StartAsync`, de `UpdateAsync` e de `EndAsync`: o programa não guarda o access token |
| `FindStreamAsync(...) ?? CreateStreamAsync(...)` | Procura, entre os fluxos do canal, o que tem o título de `StreamTitle`. Se não houver, cria um, marcado como reutilizável |
| `scheduledAt = time.GetUtcNow()` | O horário de agora, guardado numa variável porque vai ser usado de novo |
| `CreateBroadcastAsync` | Cria a transmissão com o título e a descrição da partida e esse horário |
| `bindUrl` + `SendAsync` | Vincula a transmissão ao fluxo |
| `return new Broadcast` | Devolve ao resto do programa o identificador (para mudar o título e encerrar depois), o **horário agendado** e o **endereço de ingestão** (para o `ffmpeg` do envio) |

Por que guardar o horário: para mudar o título e a descrição de uma transmissão, a API exige que o pedido repita o `scheduledStartTime` dela. O `UpdateAsync` manda o mesmo horário da criação, com o título e a descrição novos, num `PUT liveBroadcasts?part=id,snippet`. Quando e com que texto isso acontece está em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).

A troca de token:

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

É um `POST` de formulário (`application/x-www-form-urlencoded`, não JSON) para `https://oauth2.googleapis.com/token`, com `grant_type=refresh_token`. A resposta é um JSON, do qual só interessa o campo `access_token`.

O endereço de ingestão é montado em [`YouTubeStream.From`](../../src/L4D2MatchStream/Broadcasts/Models/YouTubeStream.cs):

```csharp
var ingestion = item["cdn"]?["ingestionInfo"];
var address = ingestion?["rtmpsIngestionAddress"] ?? ingestion?["ingestionAddress"];
var name = ingestion?["streamName"];
...
IngestUrl = address.GetValue<string>() + AppConsts.IngestSeparator + name.GetValue<string>()
```

O programa prefere o endereço **RTMPS** (com TLS) e só cai para o RTMP simples se a resposta não o trouxer. O endereço final é `endereço + "/" + chave`.

A sequência completa de uma partida:

```mermaid
sequenceDiagram
    autonumber
    participant P as Programa
    participant G as oauth2.googleapis.com
    participant Y as YouTube Data API v3
    participant I as Ingestão RTMP(S)
    Note over P: o jogo entrou no servidor
    P->>G: POST /token (refresh token)
    G-->>P: access token
    P->>Y: GET liveStreams?mine=true (procura o fluxo pelo título)
    opt não existe
        P->>Y: POST liveStreams (cria o fluxo reutilizável)
    end
    P->>Y: POST liveBroadcasts (título, descrição, privacidade, auto start/stop)
    Y-->>P: id da transmissão
    P->>Y: POST liveBroadcasts/bind (transmissão + fluxo)
    Note over P: captura começa; 1 min depois, o envio
    P->>I: RTMP(S): vídeo com atraso
    Note over Y: a transmissão entra no ar sozinha (enableAutoStart)
    opt o título ou a descrição mudaram
        P->>G: POST /token
        G-->>P: access token
        P->>Y: PUT liveBroadcasts (id, título, descrição, scheduledStartTime)
    end
    Note over P: a partida acaba e a fila esvazia
    P->>G: POST /token
    G-->>P: access token
    P->>Y: POST liveBroadcasts/transition?broadcastStatus=complete
```

| Passo | Método e endereço (constantes em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs)) | Corpo |
|---|---|---|
| Token | `POST https://oauth2.googleapis.com/token` | Formulário: `client_id`, `client_secret`, `refresh_token`, `grant_type` |
| Achar o fluxo | `GET .../youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50` | |
| Criar o fluxo | `POST .../youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails` | `snippet.title`, `cdn` (`ingestionType: rtmp`, resolução e taxa de quadros `variable`), `contentDetails.isReusable: true` |
| Criar a transmissão | `POST .../youtube/v3/liveBroadcasts?part=id,snippet,status,contentDetails` | `snippet` (título, descrição, `scheduledStartTime`), `status` (privacidade), `contentDetails` (auto start/stop, DVR, latência) |
| Vincular | `POST .../youtube/v3/liveBroadcasts/bind?part=id,contentDetails&id=<transmissão>&streamId=<fluxo>` | |
| Mudar o título e a descrição | `PUT .../youtube/v3/liveBroadcasts?part=id,snippet` | `id`, `snippet` (título, descrição e o mesmo `scheduledStartTime` da criação) |
| Encerrar | `POST .../youtube/v3/liveBroadcasts/transition?part=id,status&broadcastStatus=complete&id=<transmissão>` | |

Qualquer resposta que não seja de sucesso vira uma exceção com o código e o texto que o YouTube mandou (`YouTube answered 403: ...`), que aparece no log do contêiner.

### O modo `Rtmp`: sem API nenhuma

`Stream:Broadcast:Kind` escolhe entre duas implementações da mesma interface ([`IBroadcastService`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs)):

| `Kind` | Classe | O que faz |
|---|---|---|
| `YouTube` | `YouTubeBroadcastService` | Tudo o que esta página descreve |
| `Rtmp` (o padrão do código) | `RtmpBroadcastService` | Nada de API: devolve o endereço fixo de `Stream:Broadcast:RtmpUrl`. Não cria nem encerra nada |

O modo `Rtmp` é o que os testes usam: o envio vai para um servidor RTMP local (o **mediamtx**), e dá para assistir com um player. Foi assim que o atraso de 63 segundos foi medido no teste ponta a ponta. O que esse teste prova é a metade de baixo desta página (FLV sobre RTMP, com o atraso certo). A metade de cima (API e OAuth) continua por testar.

### Caso 11: o canal também dá trabalho

Três tropeços ao preparar o canal, antes de qualquer linha de código rodar:

| O que aconteceu | O que aprender |
|---|---|
| O nome do canal com `|` ou com um domínio foi recusado | Escolha um nome simples |
| A verificação por telefone não "pegou" | Ela vale para o **canal ativo no navegador** naquele momento. Com mais de um canal na conta, confira qual está selecionado |
| As lives não estavam disponíveis logo depois de ativar | A liberação leva **até 24 horas** |

## Exemplo concreto

A troca de token, como vai pela rede. Os valores entre `<...>` são segredos e nunca aparecem em documentação:

```http
POST /token HTTP/1.1
Host: oauth2.googleapis.com
Content-Type: application/x-www-form-urlencoded

client_id=<client-id>&client_secret=<client-secret>&refresh_token=<refresh-token>&grant_type=refresh_token
```

```json
{ "access_token": "<access-token>", "expires_in": 3599, "token_type": "Bearer" }
```

E o corpo que o programa manda para criar a transmissão, com um título **fictício** (o dos testes unitários) e a privacidade `Unlisted`:

```json
{
  "snippet": {
    "title": "Dark Carnival 812 x 640 | Competitive 1",
    "description": "Competitive 1\nhttps://stats.example.com/servers/competitive-1",
    "scheduledStartTime": "2026-12-23T20:00:00.0000000+00:00"
  },
  "status": {
    "privacyStatus": "unlisted",
    "selfDeclaredMadeForKids": false
  },
  "contentDetails": {
    "enableAutoStart": true,
    "enableAutoStop": true,
    "enableDvr": true,
    "latencyPreference": "normal"
  }
}
```

O título vem do modelo `Stream:Broadcast:Title` (padrão `{campaign} {score} | {server}`): a campanha e o nome do servidor são os que o site informa, e o placar é o que o site já publicou do jogo que está no ar (vazio no começo). O modelo também aceita `{date}`, a hora local do contêiner (a variável `TZ`) no começo da transmissão. O título é cortado em 100 caracteres e perde os sinais `<` e `>`, que o YouTube recusa; a descrição vai até 5000 caracteres.

## 🧪 Experimente

**Os testes unitários das requisições** (em qualquer máquina com o SDK do .NET 11), na raiz do repositório:

```bash
dotnet test --filter "FullyQualifiedName~YouTubeBroadcastServiceTests"
```

São nove testes. Abra [`YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs) ao lado: cada um enfileira respostas de mentira e confere o que o programa enviou.

**RTMP de verdade, sem YouTube** (precisa de Docker e do `ffmpeg`). Suba um servidor RTMP local, envie uma imagem de teste e assista:

```bash
# terminal 1: o servidor RTMP (o mesmo usado nos testes do projeto)
docker run --rm --name rtmp-estudo -p 1935:1935 bluenviron/mediamtx:latest

# terminal 2: um "codificador" enviando imagem e som de teste em FLV por RTMP
ffmpeg -hide_banner -re -f lavfi -i sine=frequency=440 -re -f lavfi -i testsrc2=size=1280x720:rate=30 \
  -c:v libx264 -preset veryfast -g 60 -pix_fmt yuv420p -c:a aac -f flv rtmp://localhost:1935/live/estudo

# terminal 3: o "público"
ffplay rtmp://localhost:1935/live/estudo
```

`live` é a aplicação e `estudo` faz o papel da chave. Pare o terminal 2 com `q` e veja o player parar: é o que o `enableAutoStop` observa do lado do YouTube.

**O programa inteiro com o atraso**, ainda sem YouTube:

```bash
cd tests/container
docker compose up --build
# em outro terminal, um minuto depois de a "partida" começar:
ffplay rtmp://localhost:1936/live/servidor-test
```

A porta 1936 é publicada só em `127.0.0.1`: o `ffplay` precisa rodar na mesma máquina. Em 2026-12-24, com o programa de hoje, essa montagem foi rodada até o começo da captura; o que chega ao servidor RTMP não foi conferido nessa execução ([O que foi testado](../05-testes/01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos)).

O vídeo tem escrita a hora em que foi capturado. Compare com o relógio: a diferença é o atraso.

**A troca de token à mão**, quando você tiver as credenciais (não cole os valores em lugar nenhum além do terminal):

```bash
curl --silent https://oauth2.googleapis.com/token \
  --data-urlencode "client_id=<client-id>" \
  --data-urlencode "client_secret=<client-secret>" \
  --data-urlencode "refresh_token=<refresh-token>" \
  --data-urlencode "grant_type=refresh_token"
```

Uma resposta com `access_token` quer dizer que as três credenciais estão certas. `invalid_grant` quer dizer que o refresh token não vale mais.

## E se...?

O que acontece **no programa** sai da leitura do código. O que acontece **no YouTube** vem da documentação dele e não foi observado.

| Situação | O que acontece |
|---|---|
| **O refresh token expirou** (app em "Testing" há mais de 7 dias) ou foi revogado | A troca de token responde com erro. `StartAsync` lança a exceção, o passo falha e é tentado de novo a cada conferência (15 s), com o erro no log. Não há live até alguém gerar outro token |
| **O canal não tem lives liberadas** | O YouTube recusa a criação da transmissão, e o texto da recusa aparece no log |
| **A cota do dia acabou** | As chamadas passam a ser recusadas até a cota ser renovada. As partidas desse intervalo não são transmitidas |
| **Dois contêineres com o mesmo `StreamTitle`** | Os dois acham o mesmo fluxo e enviam vídeo com a mesma chave |
| **A criação da transmissão funciona, mas o vínculo falha** | A exceção faz o passo ser repetido, e a repetição **cria outra transmissão**. Enquanto o erro durar, sobra uma transmissão vazia no canal a cada tentativa, e cada uma gasta cota |
| **A mudança de título e descrição falha** | O programa registra `The title and the description of the broadcast could not be changed: ...`, a transmissão segue com o título anterior e a mudança é tentada de novo (no mínimo 30 s depois) |
| **O YouTube demora demais para responder** | Vale como uma falha comum: registrada e tentada de novo. Até 2026-12-23, uma resposta que estourava o tempo limite derrubava o programa |
| **O pedido de encerramento falha** | O programa registra um aviso e segue. Pela documentação, o `enableAutoStop` encerra a transmissão quando o vídeo para de chegar |
| **O programa é morto no meio de uma live** (queda de energia, `SIGKILL`) | Ao voltar, ele não lembra da transmissão que tinha criado (ela fica só na memória): não pede o encerramento dela e, ao detectar a partida de novo, cria **outra**. Num encerramento normal é diferente: ele para a captura e o envio e pede o encerramento antes de sair |
| **A conexão RTMP cai** | O `ffmpeg` do envio morre, o programa percebe ao escrever nele, abre outro e tenta de novo a cada 2 s, a partir do segmento em que parou. Testado em 2026-12-24 com um servidor RTMP local reiniciado no meio da transmissão: o envio abriu de novo 2 s depois, sem deixar segmento de fora (o teste achou e corrigiu um defeito que deixava um de fora). Como o YouTube trata a reconexão não foi testado |
| **`Kind=Rtmp` com `RtmpUrl` vazio** | O `ffmpeg` do envio não tem para onde enviar e falha a cada tentativa |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `IBroadcastService` | O contrato: `StartAsync` devolve onde enviar; `UpdateAsync` muda o título e a descrição; `EndAsync` encerra | [`IBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs) |
| `YouTubeBroadcastService` | Token, fluxo, transmissão, vínculo, mudança de título e descrição, encerramento | [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) · [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| `RtmpBroadcastService` | O endereço fixo dos testes | [`RtmpBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/RtmpBroadcastService.cs) |
| `YouTubeStream.From` | Lê o endereço de ingestão e a chave da resposta | [`YouTubeStream.cs`](../../src/L4D2MatchStream/Broadcasts/Models/YouTubeStream.cs) |
| `AppConsts.YouTube.cs` | Os endereços da API e os valores fixos | [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) |
| `YouTubeSettings`, `BroadcastSettings` | `ClientId`, `ClientSecret`, `RefreshToken`, `StreamTitle`, `Privacy`; `Kind`, `Delay`, `Title`, `RtmpUrl` | [`YouTubeSettings.cs`](../../src/L4D2MatchStream/Settings/YouTubeSettings.cs) · [`BroadcastSettings.cs`](../../src/L4D2MatchStream/Settings/BroadcastSettings.cs) |
| `Program.cs` | Escolhe a implementação conforme `Kind` | [`Program.cs`](../../src/L4D2MatchStream/Program.cs) |
| `DelayedPublisher` | O `ffmpeg` que envia em FLV para o endereço de ingestão | [`DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) · [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |
| `deploy/server.env.example` | As variáveis do YouTube de cada contêiner | [`server.env.example`](../../deploy/server.env.example) |
| Testes | Seis testes das requisições, com respostas de mentira | [`YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs) · [O que foi testado](../05-testes/01-o-que-foi-testado.md) |
| Operação | Ativar as lives, criar o projeto e o cliente OAuth, obter o refresh token | [Canal do YouTube](../04-operacao/03-canal-do-youtube.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Transmissão × fluxo** | A transmissão (`liveBroadcast`) é o evento que o público vê, um por partida. O fluxo (`liveStream`) é a entrada do vídeo, reutilizada |
| **Fluxo × chave de transmissão** | A chave é um campo do fluxo (`streamName`). No dia a dia os dois nomes se confundem |
| **`StreamTitle` × `Title`** | `StreamTitle` é o nome do **fluxo** (identifica o contêiner no canal). `Title` é o modelo do título da **transmissão** |
| **RTMP × RTMPS** | O mesmo protocolo, sem e com TLS |
| **RTMP × o que o público recebe** | RTMP é só a entrega do codificador à plataforma. O público recebe por HTTP |
| **Access token × refresh token** | O primeiro abre a API e dura cerca de uma hora. O segundo só serve para pedir o primeiro e dura até ser revogado |
| **Client secret × refresh token × chave de transmissão** | Três segredos diferentes: o do **programa** perante o Google, o da **autorização** do dono do canal, e o do **ponto de ingestão** |
| **OAuth × chave de API** | Uma chave de API identifica só o projeto e serve para dados públicos. Para agir **em nome de um canal** é preciso OAuth |
| **"Testing" × "In production"** | Estados da tela de consentimento no Google Cloud. Mudam a validade do refresh token; não dizem nada sobre a maturidade do programa |
| **`Delay` × `latencyPreference`** | `Delay` é o minuto do projeto, feito com a fila de segmentos. `latencyPreference` é o atraso do próprio YouTube, que se soma |
| **Privacidade `Unlisted` × `Private`** | `Unlisted`: quem tem o link assiste. `Private`: só quem o dono autorizar |

## Veja também

- [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md): o `-c copy -f flv` do envio.
- [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md): as duas implementações no código.
- [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md): quando cada segmento é enviado.
- [Canal do YouTube](../04-operacao/03-canal-do-youtube.md): o passo a passo no Google Cloud e no YouTube.
- [Pontos de atenção](../06-pontos-de-atencao.md): os segredos e o que ainda não foi testado.

📚 [YouTube Live Streaming API: visão geral](https://developers.google.com/youtube/v3/live/getting-started) · [`liveBroadcasts`](https://developers.google.com/youtube/v3/live/docs/liveBroadcasts) · [`liveStreams`](https://developers.google.com/youtube/v3/live/docs/liveStreams) · [Custos de cota da YouTube Data API](https://developers.google.com/youtube/v3/determine_quota_cost) · [OAuth 2.0 no Google](https://developers.google.com/identity/protocols/oauth2) · [OAuth 2.0 para aplicativos de servidor web (refresh token)](https://developers.google.com/identity/protocols/oauth2/web-server) · [RFC 6749 (OAuth 2.0)](https://www.rfc-editor.org/rfc/rfc6749) · [Configurações de codificador para lives do YouTube](https://support.google.com/youtube/answer/2853702) · [mediamtx](https://github.com/bluenviron/mediamtx)

## ✅ Autoavaliação

1. O que foi testado e o que não foi, nesta parte do projeto?
   <details><summary>Resposta</summary>

   Testado: o envio por RTMP com o atraso, de ponta a ponta, contra um servidor RTMP local; e as requisições que o programa monta para o YouTube, em nove testes unitários com respostas de mentira. Feito à mão em 2026-12-24, fora do programa: o consentimento OAuth, a troca do código pelo refresh token e a leitura do canal pela API. Não testado: o programa chamando a API real do YouTube (a troca do refresh token feita por ele, criação, vínculo, mudança de título e descrição, encerramento) e duas lives simultâneas num canal.
   </details>

2. Qual é a diferença entre uma transmissão (`liveBroadcast`) e um fluxo (`liveStream`)? Qual dos dois o programa cria a cada partida?
   <details><summary>Resposta</summary>

   A transmissão é o evento que o público vê (título, privacidade, página). O fluxo é a entrada do vídeo (endereço de ingestão e chave). A cada partida o programa cria uma transmissão nova e a vincula ao fluxo, que é reutilizado: ele só é criado na primeira vez, quando não existe um com o título de `StreamTitle`.
   </details>

3. Por que dois contêineres no mesmo canal precisam de valores diferentes em `StreamTitle`?
   <details><summary>Resposta</summary>

   Porque o programa acha o fluxo pelo título. Com o mesmo valor, os dois usariam o mesmo fluxo e enviariam vídeo com a mesma chave ao mesmo tempo.
   </details>

4. O programa guarda o refresh token, e não o access token. Por quê? E o que ele faz a cada partida?
   <details><summary>Resposta</summary>

   O access token dura cerca de uma hora; o refresh token dura até ser revogado. A cada início, a cada mudança de título e a cada fim de transmissão, o programa manda o refresh token (com o client id e o client secret) ao servidor de autorização do Google e recebe um access token novo, que usa nas chamadas à API.
   </details>

5. Por que a tela de consentimento precisa estar "In production"?
   <details><summary>Resposta</summary>

   Porque, no estado "Testing", o refresh token expira em 7 dias. A transmissão automática pararia uma semana depois de configurada.
   </details>

6. O vídeo sai do disco em MPEG-TS e chega ao YouTube em FLV. Houve recompressão? O atraso que o público vê é exatamente um minuto?
   <details><summary>Resposta</summary>

   Não houve recompressão: o `ffmpeg` do envio usa `-c copy` e só troca a embalagem. E o atraso é de **pelo menos** um minuto: o YouTube soma a latência dele (aqui, `normal`) ao minuto feito pela fila de segmentos.
   </details>
