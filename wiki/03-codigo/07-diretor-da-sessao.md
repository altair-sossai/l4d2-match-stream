# Diretor da sessão

[← Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md) · [Início](../README.md) · Próximo: [Imagem e scripts →](08-imagem-e-scripts.md)

Arquivos: [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) · [`Sessions/Enums/SessionState.cs`](../../src/L4D2MatchStream/Sessions/Enums/SessionState.cs) · [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o `StreamDirector` é uma máquina de quatro estados (`Idle`, `Starting`, `Live`, `Draining`) que, uma vez por segundo, olha a situação e dá **no máximo um passo**: abrir o jogo, começar a transmissão, consertar o que quebrou ou encerrar tudo.

## Para que serve

As páginas anteriores mostraram cinco peças que sabem **fazer** coisas. Nenhuma delas sabe **quando**. O diretor é a única classe que conhece a ordem:

```text
esperar partida → abrir o jogo → esperar o jogo entrar → criar a transmissão → capturar e publicar com atraso
→ (a partida acaba) → parar a captura → fechar o jogo → esperar a fila esvaziar → encerrar a transmissão
```

E é a única que decide o que fazer quando algo dá errado no meio.

> 💡 **Analogia.** Pense numa máquina de lavar. Ela tem fases (encher, lavar, enxaguar, centrifugar), e a cada instante o controlador só roda a lógica **da fase atual**: na lavagem ele não olha o sensor da centrífuga. A passagem de uma fase à outra depende de uma condição (encheu? passou o tempo?). A analogia deixa de valer num ponto: a máquina de lavar segue um ciclo de tempo fixo. O diretor não sabe quanto dura uma partida; ele fica na fase `Live` enquanto o detector disser que há partida, seja meia hora ou três.

## Os quatro estados

```csharp
public enum SessionState
{
    Idle,
    Starting,
    Live,
    Draining
}
```

| Estado | Em uma frase | Jogo | Captura | Publicador | Transmissão |
|---|---|---|---|---|---|
| `Idle` | Esperando uma partida | Fechado | Parada | Parado | Não existe |
| `Starting` | O jogo foi aberto e está entrando no servidor | **Aberto** | Parada | Parado | Não existe |
| `Live` | Transmitindo | Aberto | **Ligada** | **Ligado** | **Criada** |
| `Draining` | A partida acabou; a fila está esvaziando | Fechado | Parada | **Ligado** | Criada |

`Idle` é o primeiro valor do enum, portanto o estado inicial: um `StreamDirector` recém-criado está em `Idle` sem que ninguém precise dizer.

```mermaid
stateDiagram-v2
    [*] --> Idle

    Idle --> Starting: há partida e o site informou o endereço
    Starting --> Idle: a partida acabou
    Starting --> Idle: o jogo não entrou em StartTimeout
    Starting --> Live: o jogo entrou no servidor
    Live --> Live: verificação a cada CheckInterval (conserta captura e conexão)
    Live --> Draining: a partida acabou
    Draining --> Idle: fila drenada, ou Delay + DrainGrace estourou

    note right of Live
        Nenhuma falha tira a sessão de Live.
        Só o fim da partida.
    end note
```

Fora do diagrama há um quinto caminho: a parada do programa (`StopAsync`) leva de **qualquer** estado para `Idle`, fechando tudo.

## O estado que o diretor guarda

```csharp
private ServerLive? live;
private ServerSummary? server;
private Broadcast? broadcast;
private DateTimeOffset nextPoll;
private DateTimeOffset nextCheck;
private DateTimeOffset nextJoin;
private DateTimeOffset deadline;
private string address = string.Empty;
private bool joined;

public SessionState State { get; private set; }
```

| Campo | Guarda | Usado em |
|---|---|---|
| `live` | A última resposta do site (ou `null`) | `Idle` |
| `server`, `address` | O servidor da sessão atual, "fotografado" quando a partida foi detectada | O título; `RejoinAsync` |
| `broadcast` | A transmissão criada (endereço e identificador) | `GoLiveAsync`, `EndBroadcastAsync` |
| `nextPoll` | Quando consultar o site de novo | `TickAsync` |
| `nextCheck` | Quando verificar o jogo e a captura de novo | `Starting`, `Live` |
| `nextJoin` | A partir de quando é permitido tentar entrar no servidor de novo | `Live` |
| `deadline` | Um prazo. Em `Starting`: o limite para o jogo entrar. Em `Draining`: o limite para a fila esvaziar | `Starting`, `Draining` |
| `joined` | "Na verificação anterior, o jogo estava no servidor?" | `Live` |

Todos os campos de tempo são **horários absolutos** ("a partir das 20:00:15"), não contadores. A cada passo o diretor só compara `now` com eles. Isso torna cada passo independente do anterior: não importa se o passo passado demorou 1 ou 5 segundos.

## Um passo: `TickAsync`

```csharp
public async Task TickAsync(CancellationToken cancellationToken)
{
    var now = time.GetUtcNow();                              // (1)

    if (now >= nextPoll)                                     // (2)
    {
        live = await hub.LiveAsync(cancellationToken);
        detector.Observe(live, now);
        nextPoll = now + hubSettings.PollInterval;
    }

    switch (State)                                           // (3)
    {
        case SessionState.Idle:
            await IdleAsync(now, cancellationToken);
            break;
        case SessionState.Starting:
            await StartingAsync(now, cancellationToken);
            break;
        case SessionState.Live:
            await LiveAsync(now, cancellationToken);
            break;
        case SessionState.Draining:
            await DrainingAsync(now, cancellationToken);
            break;
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `var now = time.GetUtcNow()` | Lê o relógio **uma vez** | O passo inteiro usa o mesmo instante |
| 2 | `if (now >= nextPoll)` | A cada `PollInterval` (10 s): consulta o site e alimenta o detector | Acontece em **todos** os estados. Mesmo durante a drenagem, o detector continua acompanhando o servidor |
| 3 | `switch (State)` | Roda a lógica **só do estado atual** | Um passo executa um método de estado. Se ele trocar o `State`, o novo estado só roda no passo seguinte |

Quem chama `TickAsync` é o `StreamWorker`, com 1 s de pausa entre um passo e o seguinte ([página 01](01-inicializacao-e-configuracao.md)). A primeira consulta acontece no primeiro passo: `nextPoll` começa no valor zero de `DateTimeOffset`, que é menor que qualquer "agora".

## `Idle`: esperando a partida

```csharp
private async Task IdleAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive || live?.Server.Address is null)      // (1)
        return;

    server = live.Server;                                        // (2)
    address = live.Server.Address;

    await game.StopAsync(cancellationToken);                     // (3)

    game.Start(address);                                         // (4)

    deadline = now + gameSettings.StartTimeout;                  // (5)
    nextCheck = now + gameSettings.CheckInterval;
    State = SessionState.Starting;

    logger.LogInformation("A match started on {Server}. Joining {Address}.", server.Name, address);
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | Duas condições para sair de `Idle` | O detector diz que há partida **e** a última resposta do site trouxe o endereço | Se o detector está ativo mas a última consulta falhou (`live` é `null`), o diretor espera a próxima |
| 2 | Guarda `server` e `address` | A "foto" do servidor desta sessão | É dela que saem o nome e a campanha do título. O endereço é reutilizado nas reconexões, mesmo que o site fique fora do ar |
| 3 | `game.StopAsync` | Fecha qualquer jogo que tenha ficado aberto | Não custa nada se não houver ([página 03](03-cliente-do-jogo.md)). Garante que a sessão começa de um ponto conhecido |
| 4 | `game.Start(address)` | Abre o jogo, já com `+connect` | Se lançar exceção, as linhas seguintes não rodam: o estado continua `Idle` e o próximo passo tenta de novo |
| 5 | Arma os dois relógios e muda de estado | `deadline` = agora + 3 min; `nextCheck` = agora + 15 s | A primeira verificação só acontece 15 s depois: o jogo precisa de tempo para abrir |

## `Starting`: o jogo está entrando

```csharp
private async Task StartingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive)                                      // (1)
    {
        await game.StopAsync(cancellationToken);

        State = SessionState.Idle;

        return;
    }

    if (now < nextCheck)                                         // (2)
        return;

    nextCheck = now + gameSettings.CheckInterval;

    if (await game.IsConnectedAsync(cancellationToken))          // (3)
    {
        await GoLiveAsync(now, cancellationToken);

        return;
    }

    if (now < deadline)                                          // (4)
        return;

    logger.LogWarning("The game did not join the server in time and will be started again.");   // (5)

    await game.StopAsync(cancellationToken);

    State = SessionState.Idle;
}
```

A ordem das perguntas importa:

```mermaid
flowchart TD
    A["Passo em Starting"] --> B{"1. Ainda há partida?"}
    B -- não --> I1["Fecha o jogo → Idle"]
    B -- sim --> C{"2. Já é hora de verificar?<br/>(a cada CheckInterval)"}
    C -- não --> W["Espera o próximo passo"]
    C -- sim --> D{"3. O jogo está no servidor?<br/>(status → hostname:)"}
    D -- sim --> L["GoLiveAsync → Live"]
    D -- não --> E{"4. Passou do StartTimeout?"}
    E -- não --> W
    E -- sim --> I2["Aviso no log<br/>Fecha o jogo → Idle"]
```

| # | Pergunta | Por que nesta posição |
|---|---|---|
| 1 | Ainda há partida? | Feita **a cada passo** (1 s), antes do portão do intervalo. Se os jogadores foram embora, não faz sentido esperar 15 s para fechar o jogo |
| 2 | Já é hora de verificar? | A verificação custa 2 s (a escuta do `status`). Fazê-la a cada segundo travaria o laço |
| 3 | O jogo entrou? | Vem **antes** do prazo: um jogo que entra exatamente na verificação em que o prazo vence ainda é aproveitado |
| 4 e 5 | O prazo venceu? | Só se chega aqui com o jogo fora do servidor. Fecha e volta a `Idle` |

"Voltar a `Idle`" não é desistir. No passo seguinte, se ainda houver partida, `IdleAsync` abre o jogo de novo e arma um prazo novo. O efeito é um laço: **abrir, esperar 3 min, fechar, abrir de novo**, enquanto a partida durar. Não há limite de tentativas.

## A virada: `GoLiveAsync`

```csharp
private async Task GoLiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    var description = new BroadcastDescription
    {
        Title = Title()                                                   // (1)
    };

    broadcast = await broadcasts.StartAsync(description, cancellationToken);   // (2)

    publisher.Start(broadcast.IngestUrl);                                 // (3)
    encoder.Start();                                                      // (4)

    joined = false;                                                       // (5)
    nextCheck = now;
    nextJoin = now;
    State = SessionState.Live;

    logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, broadcastSettings.Delay);
}
```

| # | Trecho | O que faz | Por que nesta ordem |
|---|---|---|---|
| 1 | `Title()` | Monta o título ([página 06](06-transmissoes-youtube-e-rtmp.md)) | |
| 2 | `broadcasts.StartAsync` | Cria a transmissão e recebe o endereço de ingestão | **Primeiro**: sem endereço não há para onde enviar. Se falhar, nada mais foi ligado |
| 3 | `publisher.Start` | Limpa a pasta de buffer e liga a tarefa de publicação | **Antes** da captura: a limpeza não pode apagar segmentos novos |
| 4 | `encoder.Start` | Liga a captura | Por último. A partir daqui há vídeo sendo gravado |
| 5 | `joined = false`, `nextCheck = now`, `nextJoin = now` | Prepara a primeira verificação de `Live` | `joined = false` faz a primeira verificação **enviar os `ConnectedCommands`**. `nextCheck = now` faz essa verificação acontecer já no passo seguinte |

A transmissão só é criada **depois** que o jogo está dentro do servidor. É o teste `TheBroadcastWaitsForTheGameToJoinTheServer`: um minuto com partida e o jogo sem entrar, e nenhuma transmissão foi criada nem a captura ligada. O canal não recebe lives de jogos que não conseguiram conectar.

O estado só muda para `Live` na **última** linha útil. Se qualquer uma das chamadas (2), (3) ou (4) lançar exceção, o diretor continua em `Starting` e repete o `GoLiveAsync` inteiro na verificação seguinte.

## `Live`: transmitindo e consertando

```csharp
private async Task LiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive)                                            // (1) fim da partida
    {
        await encoder.StopAsync(cancellationToken);
        await game.StopAsync(cancellationToken);

        publisher.Complete();

        deadline = now + broadcastSettings.Delay + AppConsts.DrainGrace;
        State = SessionState.Draining;

        logger.LogInformation("The match ended. The broadcast goes on until what was captured is sent.");

        return;
    }

    if (now < nextCheck)                                               // (2) portão do intervalo
        return;

    nextCheck = now + gameSettings.CheckInterval;

    if (!encoder.IsCapturing())                                        // (3) captura
    {
        await encoder.StopAsync(cancellationToken);

        encoder.Start();
    }

    var connected = await game.IsConnectedAsync(cancellationToken);    // (4) conexão

    if (connected && !joined)                                          // (5)
        await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);

    if (!connected && joined && game.IsRunning)                        // (6)
        nextJoin = now + gameSettings.CheckInterval;

    if (!connected && now >= nextJoin)                                 // (7)
    {
        await RejoinAsync(cancellationToken);

        nextJoin = now + gameSettings.JoinTimeout;
    }

    joined = connected;                                                // (8)
}
```

O método tem duas metades: **o fim da partida** (bloco 1, olhado a cada segundo) e **a manutenção** (blocos 3 a 8, a cada `CheckInterval`).

### O fim da partida (bloco 1)

| Ação | Efeito |
|---|---|
| `encoder.StopAsync` | A captura fecha o último segmento (tecla `q`) |
| `game.StopAsync` | O jogo é fechado **já**: a conta sai do servidor e libera a vaga de espectador |
| `publisher.Complete()` | Avisa: "não virão mais segmentos; o último está completo" |
| `deadline = now + Delay + DrainGrace` | Prazo da drenagem: 1 min + 2 min |
| `State = Draining` | |

O jogo fecha de imediato; a **transmissão** continua. O público ainda vai ver o último minuto.

### A manutenção (blocos 3 a 8)

**Captura (bloco 3).** Se `IsCapturing()` devolve `false` (o `ffmpeg` morreu ou travou), para e inicia outro. Os segmentos já gravados continuam na fila ([página 04](04-captura.md)).

**Conexão (blocos 4 a 8).** São três `if` independentes, avaliados em sequência. A tabela mostra todas as combinações:

| O jogo está no servidor? (`connected`) | Estava na verificação anterior? (`joined`) | O processo existe? | Já pode tentar de novo? (`now >= nextJoin`) | O que o diretor faz |
|---|---|---|---|---|
| Sim | Não | — | — | **Envia os `ConnectedCommands`** (bloco 5). Acabou de entrar |
| Sim | Sim | — | — | Nada. Tudo bem |
| Não | Sim | Sim | — | **Dá uma verificação de folga** (bloco 6): empurra `nextJoin` para daqui a 15 s. Acabou de sair; talvez volte sozinho |
| Não | Sim | Não | Sim | **Abre o jogo de novo** (bloco 7). O jogo fechou |
| Não | Não | Sim | Sim | **Envia `connect <endereço>`** (bloco 7). A folga passou e ele não voltou |
| Não | Não | Não | Sim | **Abre o jogo de novo** (bloco 7) |
| Não | qualquer | qualquer | Não | Nada. A tentativa anterior ainda está no prazo (`JoinTimeout`) |

No fim, `joined = connected`: a "memória" para a próxima verificação.

```csharp
private async Task RejoinAsync(CancellationToken cancellationToken)
{
    logger.LogWarning("The game is not on the server. Joining {Address} again.", address);

    if (!game.IsRunning)
    {
        game.Start(address);

        return;
    }

    await game.SendAsync([AppConsts.ConnectCommand + address], cancellationToken);
}
```

`RejoinAsync` escolhe o remédio mais leve que funciona: se o jogo ainda está aberto, basta um comando de console; se fechou, abre de novo.

### Linha do tempo: o jogo sai do servidor e não volta

Com os padrões (`CheckInterval` = 15 s, `JoinTimeout` = 90 s). Os instantes são contados a partir da última verificação boa.

| Instante | `connected` | `joined` antes | O que acontece | `nextJoin` depois |
|---|---|---|---|---|
| 0 s | sim | sim | Tudo bem | — |
| (o jogo cai do servidor) | | | | |
| 15 s | não | sim | **Folga**: nada é enviado | 30 s |
| 30 s | não | não | **`connect <endereço>`** | 120 s |
| 45 s a 105 s | não | não | Nada: a tentativa tem 90 s para dar certo | 120 s |
| 120 s | não | não | **`connect <endereço>`** de novo | 210 s |
| ... | | | A cada 90 s, enquanto a partida durar | |

E quando ele volta:

| Instante | `connected` | `joined` antes | O que acontece |
|---|---|---|---|
| 135 s | sim | não | **Reenvia os `ConnectedCommands`** (o painel de boas-vindas voltou a aparecer) |

Por que a folga de uma verificação? Porque há saídas que se resolvem sozinhas. Um caso conhecido do projeto: o plugin `l4d2_stream_camera` registra a conta como *caster* e a **reconecta uma vez** ([Plugin stream camera](09-plugin-stream-camera.md)). Mandar um `connect` por cima de uma reconexão em andamento só atrapalharia.

Durante tudo isso, **a captura não para**. Se o jogo ficou um minuto fora do servidor, o público verá (um minuto depois) o que estava na tela nesse intervalo.

## `Draining`: a fila esvazia

```csharp
private async Task DrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!publisher.IsDrained && now < deadline)        // (1)
        return;

    await publisher.StopAsync(cancellationToken);      // (2)
    await EndBroadcastAsync(cancellationToken);        // (3)

    State = SessionState.Idle;

    logger.LogInformation("The broadcast ended.");
}

private async Task EndBroadcastAsync(CancellationToken cancellationToken)
{
    if (broadcast is null)
        return;

    try
    {
        await broadcasts.EndAsync(broadcast, cancellationToken);
    }
    catch (HttpRequestException exception)             // (4)
    {
        logger.LogWarning("The broadcast could not be ended: {Message}", exception.Message);
    }

    broadcast = null;
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | Espera | Fica em `Draining` enquanto a fila **não** esvaziou **e** o prazo **não** venceu | Duas saídas: a boa (`IsDrained`) e a de segurança (`deadline`) |
| 2 | `publisher.StopAsync` | Fecha o `ffmpeg` publicador | Só agora: o último segmento já foi entregue |
| 3 | `EndBroadcastAsync` | Encerra a transmissão no YouTube | Depois de fechar o envio |
| 4 | `catch (HttpRequestException)` | O YouTube recusou o encerramento | Vira aviso. `broadcast = null` roda de qualquer jeito: a sessão termina |

`Draining` **não reage a uma partida nova**. Se o servidor encher de novo durante a drenagem, o detector registra (o `TickAsync` continua consultando), mas o diretor só age quando voltar a `Idle`. A partida nova ganha uma transmissão nova (teste `ANewMatchGetsANewBroadcast`).

## A parada do programa: `StopAsync`

```csharp
public async Task StopAsync(CancellationToken cancellationToken)
{
    if (State == SessionState.Idle)
        return;

    await encoder.StopAsync(cancellationToken);
    await game.StopAsync(cancellationToken);
    await publisher.StopAsync(cancellationToken);
    await EndBroadcastAsync(cancellationToken);

    State = SessionState.Idle;
}
```

É o "fecha tudo" para qualquer estado. Cada chamada é inofensiva se a peça já estava parada. A diferença para o fim normal de uma partida: aqui **não há drenagem**. O que estava na fila não vai ao ar.

## Todas as transições, com a condição exata

| De | Para | Condição no código | Método | O que é feito na passagem |
|---|---|---|---|---|
| `Idle` | `Starting` | `detector.IsActive && live?.Server.Address is not null` | `IdleAsync` | Fecha jogo que tenha sobrado; abre o jogo; arma `deadline` (`StartTimeout`) e `nextCheck` |
| `Starting` | `Idle` | `!detector.IsActive` | `StartingAsync` | Fecha o jogo |
| `Starting` | `Live` | `now >= nextCheck` e `game.IsConnectedAsync()` | `StartingAsync` → `GoLiveAsync` | Cria a transmissão; liga publicador e captura |
| `Starting` | `Idle` | `now >= nextCheck`, não conectado e `now >= deadline` | `StartingAsync` | Aviso; fecha o jogo |
| `Live` | `Live` | `now >= nextCheck` | `LiveAsync` | Reinicia a captura se parou; envia comandos, dá folga ou reconecta |
| `Live` | `Draining` | `!detector.IsActive` | `LiveAsync` | Para a captura; fecha o jogo; `publisher.Complete()`; arma `deadline` (`Delay + DrainGrace`) |
| `Draining` | `Idle` | `publisher.IsDrained \|\| now >= deadline` | `DrainingAsync` | Para o publicador; encerra a transmissão |
| qualquer, menos `Idle` | `Idle` | O programa está parando | `StopAsync` | Para captura, jogo e publicador; encerra a transmissão |

Repare no que **não existe**: nenhuma seta de `Live` para `Starting` e nenhuma de `Live` direto para `Idle`. Uma vez no ar, a sessão só termina pelo fim da partida, passando pela drenagem.

## Os tempos que governam o diretor

| Tempo | Padrão | Onde está | O que controla |
|---|---|---|---|
| `TickInterval` | 1 s | `AppConsts` | A pausa entre dois passos (no `StreamWorker`) |
| `PollInterval` | 10 s | `Stream:Hub` | A frequência das consultas ao site |
| `StartAfter` / `StopAfter` | 30 s / 5 min | `Stream:Match` | Quando o detector muda de opinião ([página 02](02-hub-e-deteccao-de-partida.md)) |
| `CheckInterval` | 15 s | `Stream:Game` | A frequência das verificações do jogo (`Starting` e `Live`) e da captura (`Live`); e o tamanho da "folga" quando o jogo sai do servidor |
| `StartTimeout` | 3 min | `Stream:Game` | Quanto o jogo tem para entrar no servidor na abertura |
| `JoinTimeout` | 90 s | `Stream:Game` | Em `Live`, o intervalo mínimo entre duas tentativas de reconexão |
| `Delay` | 1 min | `Stream:Broadcast` | O atraso; entra no prazo da drenagem |
| `DrainGrace` | 2 min | `AppConsts` | A folga, além do atraso, para a fila esvaziar |

Dois deles merecem uma comparação, porque parecem a mesma coisa:

| | `StartTimeout` | `JoinTimeout` |
|---|---|---|
| Estado | `Starting` | `Live` |
| Pergunta | "O jogo **recém-aberto** entrou?" | "A **última tentativa** de reconexão deu certo?" |
| Quando vence | Fecha o jogo e abre outro | Tenta de novo (`connect`, ou abre o jogo se ele fechou) |
| A transmissão | Ainda não existe | Está no ar, e continua |

### Uma sessão inteira no relógio

Com os padrões, contando do instante em que o sexto jogador entra (valores aproximados; o que varia é quanto o jogo demora para abrir):

| Instante | O que acontece | Estado depois |
|---|---|---|
| 0 s | O sexto jogador entra no servidor | `Idle` |
| até 10 s | A primeira consulta ao site que vê os 6 | `Idle` |
| 30 a 40 s depois disso | O detector ativa; o diretor abre o jogo | `Starting` |
| + 15 s | Primeira verificação. Se o jogo já entrou: cria a transmissão, liga publicador e captura | `Live` |
| + 1 s | Primeira verificação de `Live`: envia os `ConnectedCommands` | `Live` |
| + cerca de 62 s | O primeiro segmento vence; o publicador abre o fluxo; o público começa a ver | `Live` |
| ... | A partida | `Live` |
| fim + 5 min | O detector desativa; captura parada, jogo fechado | `Draining` |
| + cerca de 1 min | A fila esvazia; transmissão encerrada | `Idle` |

No teste ponta a ponta, as três primeiras marcas do log foram: jogo iniciado às 23:11:51, captura iniciada às 23:12:08, fluxo aberto às 23:13:11. Os **17 s** entre abrir o jogo e ligar a captura são o que o código prevê: 15 s até a primeira verificação mais 2 s de escuta do `status`. Os **63 s** seguintes são o atraso.

### O que aparece no log

As mensagens de uma sessão sem incidentes, na ordem em que o código as escreve (nome, endereço e título fictícios; formato simplificado, sem data, hora nem o nome completo de cada classe):

```text
info: GameClient      The game was started to join 203.0.113.10:27015.
info: StreamDirector  A match started on Competitive 1. Joining 203.0.113.10:27015.
info: CaptureEncoder  The capture was started.
info: StreamDirector  The broadcast "Competitive 1 - Dark Carnival - 2026-12-23 20:00" started. It reaches the viewers 00:01:00 late.
info: DelayedPublisher The stream was opened.
        ... a partida ...
info: CaptureEncoder  The capture was stopped.
info: GameClient      The game was closed.
info: StreamDirector  The match ended. The broadcast goes on until what was captured is sent.
info: StreamDirector  The broadcast ended.
```

## O que acontece em cada falha

| Falha | Estado | Como é percebida | Reação | Em quanto tempo | Teste |
|---|---|---|---|---|---|
| O jogo não chega a abrir (executável ausente) | `Idle` | `game.Start` lança exceção | Erro no log; nova tentativa no passo seguinte | 1 s | — (leitura do código) |
| O jogo abre mas não entra no servidor | `Starting` | `IsConnectedAsync` segue `false` até o prazo | Aviso; fecha o jogo; `Idle`; abre de novo | `StartTimeout` (3 min) | `AGameThatNeverJoinsIsStartedAgain` |
| A partida acaba antes de o jogo entrar | `Starting` | `!detector.IsActive` | Fecha o jogo; `Idle`. Nenhuma transmissão foi criada | Até 1 s depois do detector | `AMatchThatEndsBeforeTheGameJoinsClosesTheGame` |
| A criação da transmissão falha (YouTube recusa) | `Starting` | Exceção em `GoLiveAsync` | Erro no log; continua em `Starting`; tenta na próxima verificação | 15 s | — (leitura do código) |
| O jogo cai do servidor, mas continua aberto | `Live` | `connected` = `false` | Uma verificação de folga; depois `connect`; depois a cada `JoinTimeout` | 15 s de folga + 15 s | `AGameThatLeavesTheServerHasOneCheckToComeBackByItself`, `...AndDoesNotComeBackJoinsItAgain`, `TheGameHasTimeToJoinBeforeAnotherTry` |
| O jogo fecha no meio | `Live` | `connected` = `false` e `IsRunning` = `false` | Abre o jogo de novo, sem folga | Na verificação seguinte (até 15 s) | `AGameThatClosedIsStartedAgain` |
| O jogo volta ao servidor | `Live` | `connected` = `true` com `joined` = `false` | Reenvia os `ConnectedCommands` | Na verificação seguinte | `TheConnectedCommandsAreSentAgainAfterJoiningAgain` |
| A captura morre ou trava | `Live` | `IsCapturing()` = `false` | Para e inicia outra (nova execução) | Na verificação seguinte | `ACaptureThatStoppedIsStartedAgain` |
| A conexão RTMP cai | `Live` | O diretor **não percebe** | O publicador reconecta sozinho, a cada 2 s ([página 05](05-atraso-e-publicacao.md)) | — | — |
| O site fica fora do ar | qualquer | `live` = `null` → o detector conta como "sem jogadores" | Nada até `StopAfter`; depois, o mesmo que o fim da partida | 5 min | `MatchDetectorTests.AMatchEndsWhenTheSiteStopsAnsweringForTooLong` |
| A fila não esvazia no fim | `Draining` | `IsDrained` não vem | Encerra assim mesmo no prazo | `Delay + DrainGrace` (3 min) | `ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace` |
| O YouTube recusa encerrar a transmissão | `Draining` | `HttpRequestException` | Aviso; `Idle` | Imediato | `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne` |
| O programa é parado | qualquer, menos `Idle` | `StopAsync` | Fecha tudo, sem drenar | Até 10 s por peça | `StoppingClosesTheGameTheCaptureAndTheBroadcast` |

A regra geral que a tabela mostra: **em `Starting`, uma falha desfaz e recomeça; em `Live`, uma falha é consertada no lugar.** Antes de haver transmissão, recomeçar é barato. Depois que há público, o importante é manter a live de pé.

## 🧪 Experimente

**1. Rode os 19 testes do diretor.**

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
```

Eles simulam, somados, cerca de 20 minutos de relógio e terminam em milissegundos: o relógio é de mentira.

**2. Tire a folga e veja o teste que a protege.** Numa cópia local, apague o bloco (6) de `LiveAsync` (as duas linhas do `if (!connected && joined && game.IsRunning)`) e rode de novo. Deve falhar `AGameThatLeavesTheServerHasOneCheckToComeBackByItself`: sem a folga, o `connect` é enviado já na primeira verificação. Desfaça a mudança.

**3. Troque a ordem do `GoLiveAsync` no papel.** Sem mexer no código, responda: o que aconteceria se `encoder.Start()` viesse antes de `publisher.Start(...)`? (Dica: o que `publisher.Start` faz com a pasta de buffer?) A resposta está na autoavaliação.

**4. Veja a máquina de estados de verdade.** O teste do contêiner percorre os quatro estados com um dublê no lugar do jogo: suba-o como no experimento 4 da [página 05](05-atraso-e-publicacao.md) e acompanhe as mensagens da seção [O que aparece no log](#o-que-aparece-no-log) com `docker compose logs -f stream`.

## Por que foi feito assim

| Decisão (visível no código) | O que ela traz |
|---|---|
| Máquina de estados **explícita**, com um enum e um método por estado | Em qualquer instante dá para responder "em que fase estamos?" com uma palavra. Cada método só trata do seu estado |
| Um passo por segundo, sem tarefas paralelas no diretor | Não há duas decisões acontecendo ao mesmo tempo, logo não há corrida entre "abrir o jogo" e "fechar o jogo". A única tarefa paralela é a do publicador, que não decide nada |
| Prazos como horários absolutos | O passo não precisa saber quanto tempo passou desde o anterior. E os testes só precisam avançar o relógio |
| Todas as dependências externas por interface | Os 19 testes exercitam a máquina inteira com cinco dublês, sem jogo, sem `ffmpeg`, sem rede |
| Transmissão criada só depois de o jogo entrar | O canal não acumula lives de tentativas que falharam |
| Em `Live`, consertar em vez de recomeçar | Uma queda do jogo não parte a live em duas |
| O jogo fecha no fim da partida; a transmissão não | A conta sai do servidor na hora, e o público ainda vê o último minuto |
| Prazo de drenagem (`Delay + DrainGrace`) | A sessão sempre termina, mesmo que o envio nunca se recupere |
| Erro ao encerrar a transmissão vira aviso | Uma partida não pode impedir a seguinte |

A ficha de fatos não registra alternativas avaliadas para esta parte.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O jogo entrar no servidor aos 2 min 50 s? | Na verificação seguinte (3 min), o passo (3) vê o jogo conectado **antes** de olhar o prazo: vai para `Live` |
| O jogo demorar 4 min para abrir? | Aos 3 min é fechado e aberto de novo, e o ciclo se repete. Seria preciso aumentar `Stream:Game:StartTimeout` |
| O jogo estiver aberto mas travado, sem entrar em servidor nenhum, em `Live`? | O diretor manda `connect` a cada 90 s. Ele **não** fecha e reabre um jogo que está aberto: em `Live` só existe reabertura quando o processo some. Leitura do código, não testado |
| O jogo fechar logo depois de uma tentativa de reconexão? | Não é reaberto na hora: `nextJoin` ainda aponta para o fim do `JoinTimeout` da tentativa anterior. Espera até lá (no máximo 90 s) |
| O site cair por 2 min durante a live? | Nada. O detector segura (`StopAfter` = 5 min) e o diretor nem usa `live` em `Live`: o endereço está guardado em `address` |
| A partida recomeçar 3 min depois de "acabar"? | Não chegou a acabar para o diretor: `StopAfter` é 5 min. É a mesma live |
| Uma partida nova começar durante a drenagem? | Espera a drenagem terminar (cerca de 1 min). Depois `Idle` → `Starting`. O começo dessa partida não é transmitido |
| A campanha mudar durante a live? | O título não muda: foi montado no `GoLiveAsync` com a "foto" tirada em `IdleAsync` |
| `ConnectedCommands` estiver vazio? | A primeira verificação de `Live` envia uma linha em branco para o console. Sem efeito |
| Uma exceção estourar no meio de `LiveAsync`? | O `StreamWorker` registra e o passo seguinte roda `LiveAsync` de novo. Como `nextCheck` já foi adiantado, a manutenção só se repete 15 s depois |
| A tarefa do publicador morrer? | O diretor não percebe em `Live` (ele só pergunta `IsDrained` em `Draining`). Veja o caso em [Atraso e publicação](05-atraso-e-publicacao.md) |
| Dois contêineres vigiarem o mesmo servidor? | Dois jogos tentariam entrar. Com a mesma conta Steam isso não funciona (uma conta não abre o jogo em dois lugares ao mesmo tempo); com contas diferentes, seriam duas transmissões da mesma partida. Nada no programa impede essa configuração |

## Testes do módulo

Arquivos: [`Sessions/StreamDirectorTests.cs`](../../tests/L4D2MatchStream.Tests/Sessions/StreamDirectorTests.cs) (19 testes) e [`Sessions/DirectorScenario.cs`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs) (a bancada).

### A bancada: `DirectorScenario`

Cada teste cria um `DirectorScenario`, que monta um `StreamDirector` de verdade cercado de dublês:

| Peça | No cenário | O que o teste controla ou observa |
|---|---|---|
| Relógio | `FakeTimeProvider`, parado em 2026-12-23 20:00 UTC | Só anda quando o cenário manda |
| Site | `FakeHubClient` | `Live`: o que o "site" responde |
| Detector | `MatchDetector` **de verdade**, com `StartAfter` e `StopAfter` = **zero** | Reage na hora, para os testes não esperarem a histerese |
| Jogo | `FakeGameClient` | `IsRunning`, `IsConnected` (interruptores); `Starts`, `Commands`, `Stops` (registros) |
| Captura | `FakeCaptureEncoder` | `Capturing` (interruptor); `Starts` (contador) |
| Publicador | `FakeStreamPublisher` | `IsDrained` (interruptor); `IngestUrl`, `IsComplete`, `IsStopped` |
| Transmissões | `FakeBroadcastService` | `FailsToEnd` (interruptor); `Titles`, `Ended` |

Os tempos são os padrões de produção: `Delay` 1 min, `StartTimeout` 3 min, `CheckInterval` 15 s, `JoinTimeout` 90 s. Só o `PollInterval` é 1 s.

| Método do cenário | O que faz |
|---|---|
| `MatchStarts()` | O site passa a responder 8 humanos, servidor `Online` |
| `MatchEnds()` | O site passa a responder 0 humanos |
| `RunAsync(duração)` | Faz o papel do `StreamWorker`: para cada segundo, chama `TickAsync` e avança o relógio 1 s |
| `GoLiveAsync()` | Atalho até `Live`: começa a partida, roda 1 s (o jogo é aberto), liga `IsConnected`, roda 17 s (a verificação dos 15 s vê o jogo conectado e a seguinte envia os comandos) |

### Os 19 cenários

| Teste | Cenário | O que prova |
|---|---|---|
| `NothingStartsWithoutAMatch` | 1 min sem partida | Fica em `Idle`; nenhum jogo aberto, nenhuma transmissão |
| `AMatchStartsTheGameOnTheAddressOfTheServer` | Partida; 1 passo | `Starting`; o jogo foi aberto **uma** vez, com o endereço que veio do site |
| `TheBroadcastWaitsForTheGameToJoinTheServer` | Partida; 1 min sem o jogo conectar | Continua em `Starting`; nenhuma transmissão, captura não ligada |
| `TheBroadcastStartsWhenTheGameJoinsTheServer` | `GoLiveAsync()` | `Live`; o publicador recebeu o endereço devolvido pelo serviço; captura ligada 1 vez |
| `TheTitleHasTheServerTheCampaignAndTheDate` | `GoLiveAsync()` | O título começa com `Competitive 1 - Dark Carnival - 2026-12-23 ` |
| `TheConnectedCommandsAreSentOnceTheGameIsOnTheServer` | `GoLiveAsync()` + 2 min | Os comandos foram enviados **uma** vez, e não a cada verificação |
| `AGameThatNeverJoinsIsStartedAgain` | Partida; `StartTimeout` + 17 s sem conectar | 1 fechamento, 2 aberturas, de volta em `Starting` |
| `AMatchThatEndsBeforeTheGameJoinsClosesTheGame` | Partida; 1 passo; a partida acaba; 2 passos | `Idle`; o jogo foi fechado |
| `AGameThatLeavesTheServerHasOneCheckToComeBackByItself` | `Live`; o jogo sai; 16 s | Nenhum comando enviado: é a verificação de folga |
| `AGameThatLeavesTheServerAndDoesNotComeBackJoinsItAgain` | `Live`; o jogo sai; 31 s | Exatamente um comando: `connect 203.0.113.10:27015` |
| `TheGameHasTimeToJoinBeforeAnotherTry` | `Live`; o jogo sai; 90 s; mais 30 s | Aos 90 s, 1 `connect`; 30 s depois, 2. O intervalo entre tentativas é o `JoinTimeout` |
| `TheConnectedCommandsAreSentAgainAfterJoiningAgain` | `Live`; o jogo sai (16 s); volta (16 s) | Os `ConnectedCommands` são enviados de novo |
| `AGameThatClosedIsStartedAgain` | `Live`; o processo some; 16 s | 2 aberturas no total; continua em `Live` |
| `ACaptureThatStoppedIsStartedAgain` | `Live`; a captura para; 16 s | 2 inícios de captura |
| `TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent` | `Live`; a partida acaba; 1 min; a fila esvazia; 1 passo | Durante o minuto: `Draining`, jogo fechado, captura parada, `Complete()` chamado, publicador **não** parado, transmissão **não** encerrada. Depois: `Idle`, publicador parado, 1 encerramento |
| `ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace` | `Live`; a partida acaba; a fila nunca esvazia; `Delay + DrainGrace` + 2 s | `Idle`; o publicador foi parado assim mesmo |
| `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne` | O encerramento lança `HttpRequestException`; partida inteira | Termina em `Idle` |
| `ANewMatchGetsANewBroadcast` | Duas partidas seguidas | 2 títulos registrados; `Live` na segunda |
| `StoppingClosesTheGameTheCaptureAndTheBroadcast` | `Live`; `StopAsync` | `Idle`; jogo fechado, captura parada, publicador parado, 1 encerramento |

O que os testes **não** cobrem: uma exceção no meio do `GoLiveAsync`; a parada do programa em `Starting` ou `Draining`; o detector ativo com `live` nulo em `Idle`. São caminhos lidos no código, não exercitados.

## ✅ Autoavaliação

1. Em que estado a transmissão do YouTube é criada, e por que não antes?
   <details><summary>Resposta</summary>Na passagem de <code>Starting</code> para <code>Live</code> (<code>GoLiveAsync</code>), só depois de o jogo responder que está no servidor. Antes disso não há o que mostrar, e uma transmissão criada para um jogo que não conecta ficaria vazia no canal.</details>
2. Por que, em `GoLiveAsync`, `publisher.Start` vem antes de `encoder.Start`?
   <details><summary>Resposta</summary>Porque <code>publisher.Start</code> limpa a pasta de buffer. Na ordem inversa, a limpeza poderia apagar os primeiros segmentos da captura nova.</details>
3. O jogo caiu do servidor, mas o processo continua aberto. O que o diretor faz nas três verificações seguintes?
   <details><summary>Resposta</summary>Primeira: nada (a folga; <code>nextJoin</code> vai para 15 s adiante). Segunda: envia <code>connect &lt;endereço&gt;</code> e arma <code>nextJoin</code> para 90 s adiante. Terceira: nada, a tentativa ainda está no prazo.</details>
4. Qual é a diferença de reação entre "o jogo não entra" em `Starting` e em `Live`?
   <details><summary>Resposta</summary>Em <code>Starting</code>, vencido o <code>StartTimeout</code>, o jogo é fechado e a sessão volta a <code>Idle</code> para recomeçar. Em <code>Live</code>, a sessão nunca sai do ar por isso: o diretor manda <code>connect</code> (ou reabre o jogo, se o processo sumiu) a cada <code>JoinTimeout</code>.</details>
5. A partida acabou. Em que ordem as coisas são desligadas, e o que fica ligado?
   <details><summary>Resposta</summary>Captura (tecla <code>q</code>), depois o jogo, depois <code>publisher.Complete()</code>. Ficam ligados o publicador e a transmissão, até a fila esvaziar ou o prazo <code>Delay + DrainGrace</code> vencer. Só então o publicador é parado e a transmissão encerrada.</details>
6. O campo `deadline` é usado em dois estados. Com que significado em cada um?
   <details><summary>Resposta</summary>Em <code>Starting</code>: o limite para o jogo recém-aberto entrar no servidor (agora + <code>StartTimeout</code>). Em <code>Draining</code>: o limite para a fila esvaziar (agora + <code>Delay</code> + <code>DrainGrace</code>).</details>
7. Por que os testes do diretor usam o `MatchDetector` de verdade, mas com `StartAfter` e `StopAfter` em zero?
   <details><summary>Resposta</summary>Para exercitar a ligação real entre site, detector e diretor sem esperar a histerese: com zero, a primeira observação já muda a decisão. A histerese em si tem os seus próprios testes (<code>MatchDetectorTests</code>).</details>
8. No teste ponta a ponta, a captura começou 17 s depois de o jogo ser aberto. De onde vêm esses 17 s?
   <details><summary>Resposta</summary>15 s até a primeira verificação de <code>Starting</code> (<code>CheckInterval</code>) mais 2 s de escuta da resposta do <code>status</code> (<code>ConsoleStatusListen</code>).</details>
