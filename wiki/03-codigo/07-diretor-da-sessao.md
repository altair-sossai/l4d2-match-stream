# Diretor da sessão

[← Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md) · [Início](../README.md) · Próximo: [Imagem e scripts →](08-imagem-e-scripts.md)

Arquivos: [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) · [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) · [`Sessions/Enums/SessionState.cs`](../../src/L4D2MatchStream/Sessions/Enums/SessionState.cs) · [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o `StreamDirector` é uma máquina de quatro estados (`Idle`, `Starting`, `Live`, `Draining`) que, uma vez por segundo, olha a situação e dá **no máximo um passo**: abrir o jogo, começar a transmissão, consertar o que quebrou ou encerrar tudo. Desde 2026-12-24 ele também guarda o **plano de transmissão**, que lê do site: é dali que vêm o servidor a vigiar, as regras do detector, o atraso, o título e a privacidade. Nesta revisão a máquina ganhou um caminho de volta, de `Live` para `Starting`: quando o YouTube encerra sozinho a transmissão no meio da partida, a partida segue numa transmissão nova (**visto no YouTube de verdade em 2027-01-01**, numa live de teste). Desde 2027-01-01 esse caminho tem um limite: uma partida tem no máximo três transmissões, e quando o YouTube encerra a terceira o resto da partida não é transmitido (visto na mesma live, com o limite em 2 no site).

## Para que serve

As páginas anteriores mostraram cinco peças que sabem **fazer** coisas. Nenhuma delas sabe **quando**. O diretor é a única classe que conhece a ordem:

```text
esperar partida → abrir o jogo → esperar o jogo entrar E o mapa carregar → limpar a tela → criar a transmissão
→ capturar e publicar com atraso (e ir reescrevendo o título e a descrição)
→ (a partida acaba) → parar a captura → fechar o jogo → esperar a fila esvaziar → escrever o último resultado → encerrar a transmissão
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
| `Starting` | O jogo foi aberto e está entrando no servidor ou carregando o mapa | **Aberto** | Parada | Parado | Não existe (com uma exceção: veja [Uma transmissão por partida](#uma-transmissão-por-partida)) |
| `Live` | Transmitindo | Aberto | **Ligada** | **Ligado** | **Criada** |
| `Draining` | A partida acabou; a fila está esvaziando | Fechado | Parada | **Ligado** | Criada |

`Idle` é o primeiro valor do enum, portanto o estado inicial: um `StreamDirector` recém-criado está em `Idle` sem que ninguém precise dizer.

```mermaid
stateDiagram-v2
    [*] --> Idle

    Idle --> Starting: há partida e o site informou o endereço
    Starting --> Idle: a partida acabou
    Starting --> Idle: o jogo não ficou pronto em StartTimeout
    Starting --> Live: o jogo está no servidor e o mapa carregou (Playing)
    Live --> Live: verificação a cada CheckInterval (conserta captura e conexão, acompanha o placar)
    Live --> Draining: a partida acabou
    Live --> Starting: o YouTube encerrou a transmissão (StartOverAsync)
    Live --> Idle: o YouTube encerrou a terceira transmissão da partida (StartOverAsync)
    Draining --> Idle: fila drenada, ou Delay + DrainGrace estourou

    note right of Live
        Nenhuma falha do jogo ou da captura
        tira a sessão de Live. Só o fim da partida,
        ou o YouTube encerrar a transmissão.
    end note
```

Fora do diagrama há um quinto caminho: a parada do programa (`StopAsync`) leva de **qualquer** estado para `Idle`, fechando tudo.

## O estado que o diretor guarda

```csharp
private BroadcastPlan? plan;
private ServerLive? serverLive;
private ServerSummary? server;
private Broadcast? broadcast;
private DateTimeOffset nextPlan;
private DateTimeOffset nextPoll;
private DateTimeOffset nextCheck;
private DateTimeOffset nextJoin;
private DateTimeOffset deadline;
private string address = string.Empty;
private VideoFormat video = captureSettings.Video;
private string[] startCommands = [];
private bool startCommandsPending;
private TimeSpan delay;
private GameState previousGameState;
private int broadcastsOfTheMatch;

public SessionState State { get; private set; }
```

| Campo | Guarda | Usado em |
|---|---|---|
| `plan` | O último **plano de transmissão** lido do site (ou `null`, enquanto o site não respondeu nenhuma vez) | `TickAsync` (qual servidor consultar; entregue ao detector); `Starting` e `GoLiveAsync` (o atraso, e o plano que o diário e o serviço de transmissões recebem) |
| `serverLive` | A última resposta do site sobre o servidor (ou `null`). Chamava-se `live` até 2026-12-24; o nome novo evita ler `live` ao lado do método `LiveAsync` na mesma linha | `Idle`; `Live` (entregue ao diário, para o título seguir a campanha) |
| `server`, `address` | O servidor da sessão atual, "fotografado" quando a partida foi detectada | O primeiro título; `RejoinAsync` |
| `broadcast` | A transmissão criada (endereço, identificador e a hora marcada). Volta a `null` quando ela é encerrada, inclusive no meio da partida, pelo `StartOverAsync` | `GoLiveAsync`, `LiveAsync`, `DrainingAsync`, `EndBroadcastAsync` |
| `video` | O vídeo **desta** transmissão (largura, altura, quadros por segundo, taxa de bits), decidido quando o jogo é aberto. Começa com o das configurações (`captureSettings.Video`) | `IdleAsync` (escolhe), `StartGame` (abre e reabre o jogo), `GoLiveAsync` e `LiveAsync` (a captura). Veja [O vídeo da transmissão](#o-vídeo-da-transmissão) |
| `startCommands` | Os `StartCommands` das configurações, já com `{width}` e `{height}` trocados pelo vídeo desta transmissão | `IdleAsync` (monta a lista), `StartGame`, `SendCommandsAsync` |
| `startCommandsPending` | "O jogo aberto por último ainda não recebeu os `StartCommands`?" | `StartGame` (liga), `SendCommandsAsync` (envia e desliga). Veja [Os comandos enviados ao jogo](#os-comandos-enviados-ao-jogo-startgame-e-sendcommandsasync) |
| `delay` | O atraso **desta** transmissão, decidido quando ela é criada | `GoLiveAsync` (publicador e diário), o prazo da drenagem |
| `nextPlan` | Quando ler o plano de novo | `TickAsync` |
| `nextPoll` | Quando consultar o estado ao vivo de novo | `TickAsync` |
| `nextCheck` | Quando verificar o jogo e a captura de novo | `Starting`, `Live` |
| `nextJoin` | A partir de quando é permitido tentar entrar no servidor de novo | `Live` |
| `deadline` | Um prazo. Em `Starting`: o limite para o jogo entrar, armado em `IdleAsync` e, desde 2026-12-25, renovado a cada verificação que encontra o jogo jogando; o `StartOverAsync` também o arma, ao voltar de `Live`. Em `Draining`: o limite para a fila esvaziar | `Idle` (arma), `Starting`, `Live` (`StartOverAsync` e o fim da partida armam), `Draining` |
| `previousGameState` | "Na verificação anterior, o jogo estava `Offline`, `Loading` ou `Playing`?" ([página 03](03-cliente-do-jogo.md)). Chamava-se `gameState` até 2026-12-24 | `Live` (`WatchGameAsync`) |
| `broadcastsOfTheMatch` | Quantas transmissões esta partida já teve (desde 2027-01-01). Cresce em um a cada transmissão criada e volta a zero quando o detector diz que não há partida | `GoLiveAsync` (conta), `StartOverAsync` e `IdleAsync` (comparam com `plan.BroadcastsPerMatch()`), `TickAsync` (zera). Veja [No máximo três transmissões por partida](#no-máximo-três-transmissões-por-partida) |

Todos os campos de tempo são **horários absolutos** ("a partir das 20:00:15"), não contadores. A cada passo o diretor só compara `now` com eles. Isso torna cada passo independente do anterior: não importa se o passo passado demorou 1 ou 5 segundos.

## Um passo: `TickAsync`

```csharp
public async Task TickAsync(CancellationToken cancellationToken)
{
    var now = time.GetUtcNow();                              // (1)

    if (now >= nextPlan)                                     // (P)
    {
        plan = await hub.PlanAsync(cancellationToken) ?? plan;

        // Until the site answers once, it is asked again as often as the live state, not once in each step.
        nextPlan = now + (plan is null ? hubSettings.PollInterval : hubSettings.SettingsInterval);
    }

    if (now >= nextPoll)                                     // (2)
    {
        serverLive = plan is null ? null : await hub.LiveAsync(plan.Server, cancellationToken);
        detector.Observe(plan, serverLive, now);
        nextPoll = now + hubSettings.PollInterval;
    }

    if (!detector.IsActive)                                  // (2b)
        broadcastsOfTheMatch = 0;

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
| P | `if (now >= nextPlan)` | A cada `SettingsInterval` (1 min): lê o plano de transmissão, com a chave de transmissão | `?? plan`: uma leitura que falha **mantém o plano anterior**. Enquanto não houver plano nenhum, a pergunta se repete a cada `PollInterval` (10 s), e não a cada passo. Acontece em todos os estados |
| 2 | `if (now >= nextPoll)` | A cada `PollInterval` (10 s): consulta o estado ao vivo do servidor **do plano** e alimenta o detector com o plano e a resposta | Acontece em **todos** os estados. Mesmo durante a drenagem, o detector continua acompanhando o servidor. Sem plano, o site nem é consultado: `serverLive` fica `null` |
| 2b | `if (!detector.IsActive)` + `broadcastsOfTheMatch = 0` | Sem partida, zera a conta das transmissões da partida (2027-01-01) | Roda a **cada passo**, em todos os estados, e não só quando o site é consultado. É o que faz a partida seguinte começar do zero ([No máximo três transmissões por partida](#no-máximo-três-transmissões-por-partida)) |
| 3 | `switch (State)` | Roda a lógica **só do estado atual** | Um passo executa um método de estado. Se ele trocar o `State`, o novo estado só roda no passo seguinte |

Quem chama `TickAsync` é o `StreamWorker`, com 1 s de pausa entre um passo e o seguinte ([página 01](01-inicializacao-e-configuracao.md)). A primeira leitura do plano e a primeira consulta acontecem no primeiro passo, nessa ordem: `nextPlan` e `nextPoll` começam no valor zero de `DateTimeOffset`, que é menor que qualquer "agora".

O bloco (P) é a novidade de 2026-12-24. O que é o plano, o que cada campo dele controla e a tabela de "quando ele é lido" estão em [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md). Tem testes unitários e foi publicado no fim de 2026-12-24: o site está em produção e o contêiner da máquina roda a imagem publicada. A chave de transmissão foi posta na máquina na mesma noite, e em 2026-12-25 a primeira live de verdade saiu com o plano lido do site de produção. Antes disso, numa rodada de 2026-12-24, o contêiner da máquina (imagem construída do código de trabalho, jogo de verdade) leu o plano de um **site substituto** e transmitiu para um RTMP local; desligar a transmissão no plano a encerrou, e ligar começou outra ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). Aqui importam as consequências para a máquina de estados:

| Situação | Efeito no diretor | Teste |
|---|---|---|
| O site nunca deu um plano (fora do ar desde o início, chave de transmissão recusada) | Fica em `Idle`: sem plano, o detector nunca ativa, e o estado ao vivo nem é pedido | `NothingStartsWhileTheSiteGivesNoPlan` |
| O plano chega depois, com uma partida já em andamento | A partida é detectada a partir daí, com a espera do plano | `APlanThatArrivesLaterStartsTheMatchThatIsOn` |
| O plano para de chegar no meio de uma live | Nada: vale o último plano lido | `APlanThatCannotBeReadKeepsTheLastOne` |
| A transmissão é desligada no site no meio de uma live | O detector desativa depois da espera de parada do plano; `Live` → `Draining`, como no fim de uma partida | `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir` |

## `Idle`: esperando a partida

```csharp
private async Task IdleAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive || serverLive is null || plan is null || !serverLive.Server.HasAddress())   // (1)
        return;

    // A match that used all its broadcasts waits for the next match: the game is not opened for a broadcast that cannot start.
    if (broadcastsOfTheMatch >= plan.BroadcastsPerMatch())   // (1b)
        return;

    server = serverLive.Server;                                  // (2)
    address = serverLive.Server.Address;

    // The picture is chosen once for the whole broadcast: the game and the capture have to agree on its size.
    video = plan.VideoOr(captureSettings.Video);                 // (2b)
    startCommands = gameSettings.StartCommands.Select(video.Fill).ToArray();   // (2c)

    await game.StopAsync(cancellationToken);                     // (3)

    StartGame();                                                 // (4)

    deadline = now + gameSettings.StartTimeout;                  // (5)
    nextCheck = now + gameSettings.CheckInterval;
    State = SessionState.Starting;

    logger.LogInformation("A match started on {Server}. Joining {Address}.", server.Name, address);
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | Quatro condições para sair de `Idle` | O detector diz que há partida, a última consulta ao site deu certo, há um plano **e** o endereço que veio é um `host:porta` | Se o detector está ativo mas a última consulta falhou (`serverLive` é `null`), o diretor espera a próxima. O `plan is null` é de 2026-12-24: na prática o detector nunca ativa sem plano, mas a linha (2b) usa o plano, e sem a conferência o compilador avisaria que ele pode ser nulo. Um endereço fora do formato (com `;`, espaço, quebra de linha, sem porta, começando por hífen) é tratado como "sem endereço": o jogo **nunca** é aberto com ele ([página 02](02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta)) |
| 1b | `if (broadcastsOfTheMatch >= plan.BroadcastsPerMatch())` | Uma quinta condição, de 2027-01-01: a partida ainda não pode ter usado as suas três transmissões | Depois de o YouTube encerrar a terceira, o diretor volta a `Idle` com a partida em andamento. Sem esta linha, ele abriria o jogo de novo para uma transmissão que não pode começar. Espera aqui até o detector dizer que a partida acabou ([No máximo três transmissões por partida](#no-máximo-três-transmissões-por-partida)) |
| 2 | Guarda `server` e `address` | A "foto" do servidor desta sessão | É dela que saem o nome e a campanha do **primeiro** título. O endereço é reutilizado nas reconexões, mesmo que o site fique fora do ar |
| 2b | `video = plan.VideoOr(captureSettings.Video)` | Escolhe o vídeo desta transmissão: o do plano, completado pelo das configurações | **Uma vez**, aqui. O jogo e a captura têm de concordar no tamanho. Veja [O vídeo da transmissão](#o-vídeo-da-transmissão) |
| 2c | `startCommands = gameSettings.StartCommands.Select(video.Fill).ToArray()` | Monta os `StartCommands` desta transmissão, com `{width}` e `{height}` trocados pelo vídeo escolhido na linha de cima | Também uma vez. A lista é vazia por padrão. Veja [Os comandos enviados ao jogo](#os-comandos-enviados-ao-jogo-startgame-e-sendcommandsasync) |
| 3 | `game.StopAsync` | Fecha qualquer jogo que tenha ficado aberto | Não custa nada se não houver ([página 03](03-cliente-do-jogo.md)). Garante que a sessão começa de um ponto conhecido |
| 4 | `StartGame()` | Abre o jogo (`game.Start(address, video)`), já com `+connect` e com a janela do tamanho do vídeo, e marca os `StartCommands` como pendentes | Se `game.Start` lançar exceção, as linhas seguintes não rodam: o estado continua `Idle` e o próximo passo tenta de novo |
| 5 | Arma os dois relógios e muda de estado | `deadline` = agora + 3 min; `nextCheck` = agora + 15 s | A primeira verificação só acontece 15 s depois: o jogo precisa de tempo para abrir |

### O vídeo da transmissão

Desde 2026-12-24 a qualidade do vídeo é escolhida no site: tamanho (720p ou 1080p), quadros por segundo (30 ou 60) e taxa de bits. Esses números chegam no plano, e é o diretor que os transforma no [`VideoFormat`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) da transmissão.

```csharp
video = plan.VideoOr(captureSettings.Video);
```

| Passo | Regra |
|---|---|
| 1. De onde vêm os números | Dos campos `videoWidth`, `videoHeight`, `framesPerSecond` e `videoBitrateInKbps` do **plano de transmissão**. Com a taxa vazia no site, ele manda a automática (12000 kbit/s para 1080p a 60) |
| 2. E se o plano não os trouxer | Um site mais antigo não os manda. Aí vale `Stream:Capture:Video`, das configurações do programa: 1280x720, 60 quadros por segundo, 6000 kbit/s. A troca é campo a campo (`VideoOr`, na [página 02](02-hub-e-deteccao-de-partida.md)) |
| 2b. Em qualquer dos casos | Desde 2026-12-24, cada número é **preso entre limites** antes de chegar ao jogo e ao `ffmpeg`: largura de 640 a 3840, altura de 360 a 2160, de 15 a 60 quadros por segundo, de 500 a 51000 kbit/s (constantes em `AppConsts`). Um número negativo ou enorme, vindo do site por engano ou porque ele foi tomado, quebrava a captura. É o teste `BroadcastPlanTests.APictureOutsideTheLimitsIsBroughtBackToThem` |
| 3. Quando é decidido | Em `IdleAsync`, na hora de abrir o jogo para a partida. **Antes** do atraso, do título e da privacidade, que só são fixados em `GoLiveAsync` |
| 4. Até quando vale | Até a sessão acabar. Cada uso depois disso lê o campo `video`, nunca o plano |

O mesmo `video` aparece em três chamadas, que servem a quatro momentos:

| Chamada | Onde | Para quê |
|---|---|---|
| `game.Start(address, video)` | `StartGame`, chamado por `IdleAsync` | Abrir o jogo com a janela desse tamanho |
| `encoder.Start(video)` | `GoLiveAsync` | Iniciar a captura lendo esse retângulo, nesse ritmo e nessa taxa |
| `encoder.Start(video)` | `LiveAsync` | Reiniciar uma captura que parou |
| `game.Start(address, video)` | O mesmo `StartGame`, chamado por `RejoinAsync` | Reabrir um jogo que fechou no meio |

**Por que uma vez só.** A janela do jogo e o retângulo que o `ffmpeg` lê precisam ter o mesmo tamanho. Se a captura lesse o plano de novo ao reiniciar, uma mudança no site no meio da partida poria um `ffmpeg` de 1080p lendo uma janela de 720p. Com o `video` guardado, isso não acontece: **uma mudança no site vale para a próxima transmissão, nunca para a que está no ar**.

Três testes cobrem a regra:

| Teste | O que prova |
|---|---|
| `TheGameAndTheCaptureUseThePictureOfThePlan` | Com um plano de 1920x1080, 30 quadros e 9000 kbit/s, o jogo e a captura recebem o **mesmo** objeto, com esses números |
| `APlanWithNoPictureUsesTheOneOfTheSettings` | Com um plano sem vídeo, a captura recebe o das configurações |
| `APictureChangedOnTheSiteWaitsForTheNextBroadcast` | No ar em 720p, o plano passa a dizer 1080p; a captura para e o jogo fecha; os dois são reiniciados **em 720p** |

Este caminho rodou em produção na primeira live de verdade, em 2026-12-25 (contêiner, jogo de verdade, partida real): o jogo foi aberto e a captura ligada por ele. A qualidade com que a live saiu no YouTube **não foi registrada**, então o resultado (1080p a 60 no YouTube) continua **não conferido**. Antes disso, as linhas de comando que ele produz foram rodadas à mão no contêiner de teste ([Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)).

## `Starting`: o jogo está entrando

```csharp
private async Task StartingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive)                                      // (1)
    {
        await StopAsync(cancellationToken);

        return;
    }

    if (now < nextCheck)                                         // (2)
        return;

    nextCheck = now + gameSettings.CheckInterval;

    if (server is not null && plan is not null && await game.StateAsync(cancellationToken) == GameState.Playing)   // (3)
    {
        // A game that joined has the whole time again: a broadcast that is refused keeps it here, and a map that loads meanwhile is not a game that never joined.
        deadline = now + gameSettings.StartTimeout;              // (3b)

        await GoLiveAsync(server, plan, now, cancellationToken);

        return;
    }

    if (now < deadline)                                          // (4)
        return;

    logger.LogWarning("The game did not join the server in time and will be started again.");   // (5)

    await StopAsync(cancellationToken);
}
```

As duas saídas para `Idle` (blocos 1 e 5) chamam o `StopAsync` público, o mesmo da [parada do programa](#a-parada-do-programa-stopasync). Até 2026-12-24 cada uma repetia as três linhas dele (fechar o jogo, parar o publicador, encerrar a transmissão) e a troca de estado. A linha (3b) e o comentário acima dela são de 2026-12-25.

A ordem das perguntas importa:

```mermaid
flowchart TD
    A["Passo em Starting"] --> B{"1. Ainda há partida?"}
    B -- não --> I1["Fecha o jogo, o publicador e a transmissão<br/>(se houver) → Idle"]
    B -- sim --> C{"2. Já é hora de verificar?<br/>(a cada CheckInterval)"}
    C -- não --> W["Espera o próximo passo"]
    C -- sim --> D{"3. O jogo está jogando?<br/>(status → hostname: e a conta ativa<br/>getpos → a posição mudou)"}
    D -- "sim (Playing)" --> L["3b. Renova o prazo (agora + StartTimeout)<br/>GoLiveAsync → Live"]
    D -- "não (Offline ou Loading)" --> E{"4. O prazo venceu?<br/>(StartTimeout desde a abertura do jogo ou desde<br/>a última verificação que o viu jogando)"}
    E -- não --> W
    E -- sim --> I2["Aviso no log<br/>Fecha o jogo, o publicador e a transmissão<br/>(se houver) → Idle"]
```

| # | Pergunta | Por que nesta posição |
|---|---|---|
| 1 | Ainda há partida? | Feita **a cada passo** (1 s), antes do portão do intervalo. Se os jogadores foram embora, não faz sentido esperar 15 s para fechar o jogo |
| 2 | Já é hora de verificar? | A verificação custa 2 s (a escuta do `status`, do `getpos` e do `name`). Fazê-la a cada segundo travaria o laço |
| 3 | O jogo está **jogando**? | Vem **antes** do prazo: um jogo que fica pronto exatamente na verificação em que o prazo vence ainda é aproveitado. Só `GameState.Playing` passa: `Loading` (no servidor, mas na tela de carregamento) espera como `Offline`. O `plan is not null` é uma formalidade para o compilador: sem plano o detector não estaria ativo, e a pergunta (1) já teria saído. O plano entregue ao `GoLiveAsync` é o **atual**, não o do instante em que a partida foi detectada |
| 3b | (não é pergunta) `deadline = now + gameSettings.StartTimeout` | Vem **antes** do `GoLiveAsync`, porque ele pode lançar exceção (uma criação recusada), e uma linha escrita depois dele não rodaria justamente nesse caso. Um jogo que foi visto jogando ganha o prazo inteiro de novo: se o `GoLiveAsync` der certo, o estado vira `Live` e o prazo nem é mais olhado; se falhar, a sessão continua em `Starting` com 3 min pela frente, contados desta verificação |
| 4 e 5 | O prazo venceu? | Só se chega aqui com o jogo fora do servidor ou ainda carregando. Fecha e volta a `Idle`. Desde 2026-12-25 o prazo conta da abertura do jogo **ou** da última verificação que o viu jogando, a que for mais recente |

"Voltar a `Idle`" não é desistir. No passo seguinte, se ainda houver partida, `IdleAsync` abre o jogo de novo e arma um prazo novo. O efeito é um laço: **abrir, esperar 3 min, fechar, abrir de novo**, enquanto a partida durar. Não há limite de tentativas.

> 📝 **Mudou em 2026-12-25: um jogo que já entrou ganha o prazo de novo (linha 3b).** Até então o `deadline` era armado uma vez, em `IdleAsync`, e nunca renovado. Ele respondia a "o jogo recém-aberto entrou?", mas continuava valendo depois de o jogo entrar, enquanto a sessão ficasse em `Starting`. E a sessão fica em `Starting` com o jogo dentro do servidor num caso: o YouTube (ou o site) **recusa a criação** da transmissão. Passados 3 min da abertura, bastava uma verificação encontrar o jogo **carregando** (uma troca de mapa) para ele cair no prazo vencido e ser fechado e aberto de novo, embora já tivesse entrado. Foi visto uma vez em produção, na noite de 2026-12-24 ([Uma criação recusada espera um minuto](#uma-criação-recusada-espera-um-minuto)).
>
> | Pergunta | Resposta |
> |---|---|
> | O que a linha faz? | A cada verificação que encontra o jogo em `Playing`, o prazo volta a ser "agora + `StartTimeout`" |
> | O que continua igual? | Um jogo que **nunca** fica `Playing` não renova nada: é fechado 3 min depois da abertura, como antes (teste `AGameThatNeverJoinsIsStartedAgain`) |
> | E um jogo que entrou, e depois ficou 3 min seguidos sem voltar a `Playing`, ainda em `Starting`? | É fechado e aberto de novo. Leitura do código: o teste novo cobre uma verificação com o jogo carregando, não 3 min inteiros |
> | Qual é o teste? | `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`: quatro recusas seguidas (mais de 3 min desde a abertura), depois uma verificação com o jogo carregando; o jogo não é fechado nem aberto de novo |
> | Em que estado está? | Corrigido em 2026-12-25, com teste unitário, e **publicado** no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O teste em produção desse dia não mostrou este caso em particular: quem confere esta linha é o teste unitário |

### Por que esperar o mapa carregar

Até 2026-12-23 a pergunta (3) era "o `status` responde `hostname:`?". O console responde isso **cerca de 20 segundos antes** de o mapa terminar de carregar, e entrar no ar nesse intervalo tinha dois efeitos: a live começava na tela de carregamento e, pior, o `gameui_hide` dos `ConnectedCommands`, enviado durante o carregamento, deixava a visão do jogo **preta pelo resto da sessão**. A explicação completa, com os horários medidos, está em [Cliente do jogo](03-cliente-do-jogo.md#por-que-hostname-não-basta).

A regra agora é uma só, e vale para a entrada e para cada troca de mapa: **comandos e transmissão só com o jogo em `Playing`**. É o teste `TheBroadcastWaitsForTheGameToFinishLoadingTheMap`: com o jogo no servidor mas carregando, o diretor continua em `Starting`, nenhuma transmissão é criada e nenhum comando é enviado; quando o carregamento termina, a verificação seguinte leva a `Live`.

As duas saídas para `Idle` (blocos 1 e 5) também param o publicador e encerram a transmissão: é o que o `StopAsync` faz, além de fechar o jogo e de parar a captura. Em `Starting` normalmente não há captura, publicador nem transmissão, e essas chamadas não fazem nada. Elas existem para o caso da seção [Uma transmissão por partida](#uma-transmissão-por-partida).

## A virada: `GoLiveAsync`

```csharp
private async Task GoLiveAsync(ServerSummary playing, BroadcastPlan current, DateTimeOffset now, CancellationToken cancellationToken)
{
    await SendCommandsAsync(cancellationToken);                                // (1)

    if (broadcast is null)                                                     // (2)
    {
        delay = current.Delay();                                               // (3)

        var description = journal.Open(playing, current, delay);               // (4)

        try
        {
            broadcast = await broadcasts.StartAsync(current, description, cancellationToken);   // (5)
        }
        catch
        {
            // Every attempt spends requests of the daily quota of YouTube, so a refused start waits before the next one.
            nextCheck = now + AppConsts.BroadcastRetryInterval;                // (5b)

            throw;
        }

        broadcastsOfTheMatch++;                                                // (5c)

        logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, delay);
    }

    await publisher.StopAsync(cancellationToken);                              // (6)

    // The publisher empties the folder of the capture when it starts, so it goes first.
    publisher.Start(broadcast.IngestUrl, delay);                               // (7)
    encoder.Start(video);                                                      // (8)

    previousGameState = GameState.Playing;                                     // (9)
    nextCheck = now;
    nextJoin = now;
    State = SessionState.Live;
}
```

| # | Trecho | O que faz | Por que nesta ordem |
|---|---|---|---|
| 1 | `SendCommandsAsync` | Envia os `StartCommands`, se este jogo ainda não os recebeu, e depois os `ConnectedCommands`, que limpam a tela do jogo: fecham o painel de boas-vindas, escondem o console | **Antes de tudo.** O primeiro quadro que a captura gravar já é a partida, sem painel nem console. O método está em [Os comandos enviados ao jogo](#os-comandos-enviados-ao-jogo-startgame-e-sendcommandsasync) |
| 2 | `if (broadcast is null)` | Só cria a transmissão se esta partida ainda não tem uma | Uma segunda passada por aqui (depois de uma falha) **reaproveita** a transmissão |
| 3 | `current.Delay()` | Decide o atraso desta transmissão: o do plano, sempre entre 60 e 900 s | Veja [De onde vem o atraso](#de-onde-vem-o-atraso) |
| 4 | `journal.Open(playing, current, delay)` | Abre o **diário da transmissão** e recebe o primeiro título e a primeira descrição | O diário **guarda o plano** que recebeu aqui: o molde do título desta transmissão não muda mais, mesmo que o site mude ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| 5 | `broadcasts.StartAsync(current, ...)` | Cria a transmissão e recebe o endereço de ingestão | Sem endereço não há para onde enviar. O serviço tira do plano a privacidade e o nome da chave de stream ([página 06](06-transmissoes-youtube-e-rtmp.md)) |
| 5b | `catch { nextCheck = now + BroadcastRetryInterval; throw; }` | Se a criação falhar, marca a próxima tentativa para **1 minuto** depois e deixa o erro subir | Veja [Uma criação recusada espera um minuto](#uma-criação-recusada-espera-um-minuto) |
| 5c | `broadcastsOfTheMatch++` | Conta mais uma transmissão desta partida (2027-01-01) | Só depois de a criação dar certo: uma criação recusada sai pelo `throw` e não conta. Veja [No máximo três transmissões por partida](#no-máximo-três-transmissões-por-partida) |
| 6 | `publisher.StopAsync` | Para o publicador, se estiver ligado | Na primeira passada não faz nada. Numa segunda passada, impede que dois publicadores rodem ao mesmo tempo |
| 7 | `publisher.Start(url, delay)` | Limpa a pasta de buffer e liga a tarefa de publicação, **com o atraso desta transmissão** | **Antes** da captura: a limpeza não pode apagar segmentos novos. Desde 2026-12-24 o código diz isso num comentário, na linha de cima |
| 8 | `encoder.Start(video)` | Liga a captura, com o vídeo escolhido em `IdleAsync` | Por último. A partir daqui há vídeo sendo gravado |
| 9 | `previousGameState = Playing`, `nextCheck = now`, `nextJoin = now` | Prepara a primeira verificação de `Live` | `previousGameState = Playing` diz "na última verificação o jogo estava no servidor": se ele sair logo depois, ganha a verificação de folga. `nextCheck = now` faz a primeira verificação de `Live` acontecer já no passo seguinte; ela envia os `ConnectedCommands` de novo, como toda verificação com o jogo no servidor |

A transmissão só é criada **depois** que o jogo está dentro do servidor e com o mapa carregado. É o teste `TheBroadcastWaitsForTheGameToJoinTheServer`: um minuto com partida e o jogo sem entrar, e nenhuma transmissão foi criada nem a captura ligada. O canal não recebe lives de jogos que não conseguiram conectar.

### Os comandos vêm antes da captura

Até 2026-12-23 os `ConnectedCommands` eram enviados **uma verificação depois** de a transmissão e a captura começarem. Os primeiros segundos gravados podiam ir ao ar com o painel de boas-vindas do servidor e o console na frente da partida. Agora eles saem na linha (1), antes de a transmissão existir. O teste `TheConnectedCommandsAreSentBeforeTheCaptureStarts` prova a ordem de um jeito esperto: faz a captura **falhar ao iniciar** e confere que os comandos já tinham sido enviados.

No teste de 2026-12-24, o primeiro quadro capturado já era o jogo: sem tela de carregamento e sem console.

### De onde vem o atraso

```csharp
delay = current.Delay();
```

A conta mora no próprio plano, em [`Hub/Models/BroadcastPlan.cs`](../../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs). Até 2026-12-24 ela estava escrita nesta linha do diretor; a regra é a mesma:

```csharp
public TimeSpan Delay()
{
    var seconds = Math.Clamp(DelayInSeconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds);

    return TimeSpan.FromSeconds(seconds);
}
```

| Passo | Regra |
|---|---|
| 1. De onde vem o número | Do campo `delayInSeconds` do **plano de transmissão**. Quem define é um administrador, no campo **Atraso da transmissão, em segundos**, na aba **Transmissão** do servidor de jogo, no site (de 60 a 900 segundos, ou vazio) |
| 2. Se o administrador deixou vazio | O **site** põe o padrão dele, 60 s, no plano. O programa não tem mais reserva própria: `Stream:Broadcast:Delay` foi apagado |
| 3. Em qualquer dos casos | O valor é **preso entre 60 e 900 segundos** (`MinimumDelaySeconds` e `MaximumDelaySeconds`, em `AppConsts`). O site já valida a mesma faixa; o programa confere de novo, porque o requisito é dele |
| 4. Quando | **Uma vez**, no momento em que a transmissão é criada. Mudar o valor no site durante a live não muda a live em andamento; vale para a próxima |

O atraso teve três endereços em dois dias, e vale conhecê-los para ler o histórico do repositório:

| Quando | De onde vinha |
|---|---|
| Até 2026-12-23 | Só de `Stream:Broadcast:Delay`, no `.env` |
| Manhã de 2026-12-24 | De `broadcast.delayInSeconds`, na resposta **pública** sobre o servidor; `Stream:Broadcast:Delay` era a reserva |
| Hoje | Só do plano, lido com a chave de transmissão |

O limite dos dois lados tem um motivo cada:

| Limite | Sem ele |
|---|---|
| Mínimo de 1 min | Um valor errado (ou `00:00:05` numa variável de ambiente) poria a partida no ar quase ao vivo. O requisito central do projeto, não servir de espião, cairia sem ninguém perceber |
| Máximo de 15 min | Cada minuto de atraso são cerca de 46 MB de segmentos em disco a 6000 kbit/s, ou cerca de 91 MB a 12000. Um valor absurdo encheria o disco com vídeo esperando a vez |

O teste `TheBroadcastIsAsLateAsThePlanSaysWithinTheLimits` confere quatro casos: 60 s pedidos → 60 s; 300 s → 300 s; 5 s → 60 s; 100.000 s → 900 s.

O atraso é um **dado da transmissão**, e não uma leitura da configuração: o diretor o entrega ao publicador (`publisher.Start(url, delay)`), ao diário (`journal.Open(playing, current, delay)`) e o usa no prazo da drenagem. Como o plano chega do site está em [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md).

### Uma criação recusada espera um minuto

A criação da transmissão pode ser recusada por motivos que **não passam sozinhos em 15 segundos**:

| Quem recusa | Exemplo | O que chega ao programa |
|---|---|---|
| O YouTube | O canal ainda não pode fazer lives (as 24 horas da liberação não venceram); a cota do dia acabou | `YouTube answered <código>: <corpo>` |
| O site | As chaves do YouTube não foram gravadas em **Configurações > Transmissões** | `409`, e depois `The site gave no access to YouTube.` |
| O Google, pelo site | O *refresh token* foi revogado | `502`, e depois `The site gave no access to YouTube.` |
| O site, por causa da chave | A chave de transmissão foi trocada e o `.env` ficou com a antiga | `401`, e depois `The site gave no access to YouTube.` |

Até 2026-12-24, uma criação que falhava era tentada de novo na verificação seguinte, 15 s depois (`CheckInterval`), enquanto a partida durasse. Cada tentativa faz pedidos ao site e ao YouTube, e os do YouTube **gastam a cota diária** ([RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md)). Um erro permanente virava quatro tentativas por minuto, por horas.

O `try`/`catch` da linha (5) troca esse ritmo:

```csharp
catch
{
    // Every attempt spends requests of the daily quota of YouTube, so a refused start waits before the next one.
    nextCheck = now + AppConsts.BroadcastRetryInterval;

    throw;
}
```

| Pergunta | Resposta |
|---|---|
| Quanto espera? | `AppConsts.BroadcastRetryInterval`, **1 minuto**. É uma constante do código, não uma configuração |
| Como a espera acontece? | Pelo mesmo `nextCheck` que já regula as verificações. `StartingAsync` tinha marcado `nextCheck = now + CheckInterval` (15 s); o `catch` empurra para `now + 1 min`. Até lá, `if (now < nextCheck) return;` |
| Por que `throw;`? | O erro não é engolido: sobe até o `StreamWorker`, que registra `The broadcast step failed and will be tried again.` com a causa. O `catch` só acrescenta a espera |
| E o jogo? | Continua **aberto e dentro do servidor**. O estado continua `Starting`; nada foi ligado |
| E se a partida acabar durante a espera? | O teste `!detector.IsActive` vem **antes** do `if (now < nextCheck)`: o jogo é fechado e o diretor volta a `Idle` no passo seguinte, sem esperar o minuto |
| E o prazo de 3 min (`StartTimeout`)? | Continua valendo, e é conferido **depois** do `GoLiveAsync`. Com o jogo jogando, o erro sobe antes de o prazo ser olhado: o jogo não é fechado por causa de uma criação recusada. Desde 2026-12-25, além disso, **cada tentativa renova o prazo**: a linha `deadline = now + gameSettings.StartTimeout;` roda antes do `GoLiveAsync` ([`Starting`](#starting-o-jogo-está-entrando), linha 3b). ⚠️ **Até então o prazo não era renovado**, e isso deixava uma brecha, vista uma vez em produção na noite de 2026-12-24: depois de 3 minutos de recusas, uma verificação que encontrasse o jogo **carregando** (uma troca de mapa) caía no prazo vencido, e o diretor reiniciava o jogo com `The game did not join the server in time and will be started again.`, embora ele já tivesse entrado. Com o YouTube aceitando a criação, o estado vira `Live` e isso não acontece. Teste da correção: `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`. Estado: corrigido em 2026-12-25, com teste unitário, e publicado no mesmo dia (imagem da revisão `61830e7`); o teste em produção desse dia não mostrou este caso em particular, e quem confere a correção é o teste unitário ([Pontos de atenção](../06-pontos-de-atencao.md#um-defeito-visto-em-produção-em-2026-12-24-corrigido-em-2026-12-25)) |
| Vale para qualquer falha do `GoLiveAsync`? | Não. Só para a **criação** (`broadcasts.StartAsync`). Uma falha da captura ou do publicador, depois de a transmissão existir, continua sendo tentada de novo em 15 s: ela não gasta a cota, porque a transmissão é reaproveitada |
| E o tempo limite (YouTube lento)? | Também passa pelo `catch`, e desde 2026-12-24 chega como qualquer outra recusa: o serviço do YouTube troca o `TaskCanceledException` do tempo limite (30 s, `AppConsts.YouTubeTimeout`) por um `HttpRequestException` com `YouTube took too long to answer.` ([página 06](06-transmissoes-youtube-e-rtmp.md)). A nova tentativa vem 1 minuto depois |

> 💡 **Analogia.** É o porteiro que, depois de ouvir "hoje não", para de tocar a campainha de quinze em quinze segundos e volta de minuto em minuto. Onde a analogia falha: o programa não distingue "hoje não" de "tente daqui a pouco". Ele espera o mesmo minuto para qualquer recusa, e nunca desiste enquanto a partida durar.

A conta do que mudou, para uma recusa que dura uma hora:

| | Tentativas em 1 hora |
|---|---|
| Antes (a cada 15 s) | 240 |
| Agora (a cada 1 min) | 60 |

O teste é `ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause`: a criação falha; durante o minuto de pausa há **uma** tentativa registrada; passada a pausa (e com a criação funcionando), a sessão chega a `Live` com **duas**. A pausa foi **vista contra o YouTube de verdade** na noite de 2026-12-24, em produção: com as lives do canal ainda bloqueadas (`403 livePermissionBlocked`), foram 31 tentativas, uma por minuto ([O que a produção mostrou](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). A segunda metade do teste, a criação que dá certo depois da pausa, não foi vista lá. Em 2026-12-25, com as lives do canal já liberadas, a criação **deu certo contra o YouTube de verdade** pela primeira vez: na primeira live real, a transmissão foi criada cerca de 1 min depois de o jogo ser aberto ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). Uma criação que dá certo **logo depois de uma recusa**, na mesma partida, continua sem ter sido vista em produção.

### Uma transmissão por partida

O estado só muda para `Live` na **última** linha útil. Se a criação da transmissão (5) falhar, nada foi ligado e uma nova tentativa vem [um minuto depois](#uma-criação-recusada-espera-um-minuto). O caso delicado é uma falha **depois** de (5): a transmissão já existe no YouTube e o publicador ou a captura não subiu.

Até 2026-12-23, o diretor ficava em `Starting` e repetia o `GoLiveAsync` **inteiro** a cada verificação. Cada repetição criava **outra** transmissão, todas deixadas no canal, e ligava o publicador por cima do que já estava rodando.

| Trecho | O que conserta |
|---|---|
| `if (broadcast is null)` (2) | A tentativa seguinte **usa a transmissão que já tem**: uma partida, uma transmissão |
| `publisher.StopAsync` antes de `publisher.Start` (6) | O publicador da tentativa anterior é parado antes de ligar outro |
| `StopAsync` nas saídas de `Starting`, que para o publicador e chama `EndBroadcastAsync` | Se a partida acabar, ou o jogo nunca ficar pronto, depois de uma falha dessas, a transmissão é **encerrada** em vez de ficar aberta no canal |

Os testes são `ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast` (a captura falha uma vez; na verificação seguinte a sessão chega a `Live` com **um** título registrado) e `AMatchThatEndsAfterTheCaptureFailedToStartEndsTheBroadcast` (a partida acaba depois da falha: volta a `Idle`, um encerramento, publicador parado).

É por isso que a tabela de estados diz "não existe (com uma exceção)" na coluna da transmissão em `Starting`.

Duas coisas mudaram nesta revisão; as duas foram vistas no YouTube de verdade em 2027-01-01, numa [live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01). A transmissão encerrada por essas saídas de `Starting` nunca recebeu vídeo: o `EndAsync` agora pergunta o estado dela e, se o YouTube responder `created` ou `ready`, **apaga** a transmissão em vez de pedir o encerramento ([página 06](06-transmissoes-youtube-e-rtmp.md#endasync-duas-ou-três-requisições)). E "uma partida, uma transmissão" ganhou uma exceção de propósito: a transmissão que o YouTube encerra sozinho no meio da partida é seguida de outra ([abaixo](#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)). Desde 2027-01-01 a exceção tem limite: [no máximo três transmissões por partida](#no-máximo-três-transmissões-por-partida).

## `Live`: transmitindo e consertando

```csharp
private async Task LiveAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!detector.IsActive)                                            // (1) fim da partida
    {
        await StartDrainingAsync(now, cancellationToken);

        return;
    }

    if (now < nextCheck)                                               // (2) portão do intervalo
        return;

    nextCheck = now + gameSettings.CheckInterval;

    if (!encoder.IsCapturing())                                        // (3) captura
    {
        await encoder.StopAsync(cancellationToken);

        encoder.Start(video);
    }

    await WatchGameAsync(now, cancellationToken);                      // (4) a (8) o jogo

    if (broadcast is not null)
    {
        await journal.FollowAsync(broadcast, serverLive, cancellationToken);   // (9) título e descrição
        await announcer.FollowAsync(broadcast, cancellationToken);             // (10) o vídeo no ar
    }

    if (announcer.IsOver)                                              // (11) o YouTube encerrou
        await StartOverAsync(now, cancellationToken);
}

private async Task StartDrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    await encoder.StopAsync(cancellationToken);
    await game.StopAsync(cancellationToken);

    publisher.Complete();

    deadline = now + delay + AppConsts.DrainGrace;
    State = SessionState.Draining;

    logger.LogInformation("The match ended. The broadcast goes on until what was captured is sent.");
}

private async Task WatchGameAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    var state = await game.StateAsync(cancellationToken);              // (4) estado do jogo

    if (state == GameState.Playing)                                    // (5)
        await SendCommandsAsync(cancellationToken);

    // A game that has just left the server can be changing maps: it gets one check to come back by itself.
    if (state == GameState.Offline && previousGameState != GameState.Offline && game.IsRunning)   // (6)
        nextJoin = now + gameSettings.CheckInterval;

    // A server that lost its match mode is the plain game again, where the account that broadcasts would take the place of a player. A site that does not answer says nothing about the server.
    var isThePlainGame = serverLive is not null && string.IsNullOrEmpty(serverLive.Server.Configuration);

    if (state == GameState.Offline && now >= nextJoin && !isThePlainGame)   // (7)
    {
        await RejoinAsync(cancellationToken);

        nextJoin = now + gameSettings.JoinTimeout;
    }

    previousGameState = state;                                         // (8)
}
```

O passo tem três partes: **o fim da partida** (bloco 1, olhado a cada segundo), **a manutenção** (blocos 3 a 8, a cada `CheckInterval`) e **o diário** (bloco 9, também a cada `CheckInterval`). Desde a noite de 2026-12-25, o diário ganhou um vizinho, **o anunciador** (bloco 10), chamado logo depois dele. Desde 2026-12-24 duas delas têm nome: `StartDrainingAsync` é o que o bloco 1 faz, e `WatchGameAsync` reúne os blocos 4 a 8 (o estado do jogo, os comandos, a saída e a volta). Até então as linhas dos dois estavam escritas dentro de `LiveAsync`; os números dos blocos são os mesmos de antes. Nesta revisão veio o bloco 11: se o anunciador ouviu do YouTube que a transmissão acabou, o diretor chama `StartOverAsync`, que tem [a sua própria seção](#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida).

### O fim da partida (bloco 1, `StartDrainingAsync`)

| Ação | Efeito |
|---|---|
| `encoder.StopAsync` | A captura fecha o último segmento (tecla `q`) |
| `game.StopAsync` | O jogo é fechado **já**: a conta sai do servidor e libera a vaga de espectador |
| `publisher.Complete()` | Avisa: "não virão mais segmentos; o último está completo" |
| `deadline = now + delay + DrainGrace` | Prazo da drenagem: o atraso desta transmissão (1 min por padrão) + 2 min |
| `State = Draining` | |

O jogo fecha de imediato; a **transmissão** continua. O público ainda vai ver o último minuto.

### A manutenção (blocos 3 a 8)

**Captura (bloco 3).** Se `IsCapturing()` devolve `false` (o `ffmpeg` morreu ou travou), para e inicia outro. Os segmentos já gravados continuam na fila ([página 04](04-captura.md)).

**Estado do jogo (blocos 4 a 8, `WatchGameAsync`).** São três `if` independentes, avaliados em sequência. A tabela mostra todas as combinações. Desde 2026-12-25 o bloco 7 tem mais uma condição, que a tabela não repete em cada linha: o site não pode ter respondido que o servidor está sem modo de partida (a nota logo abaixo da tabela).

| Estado agora (`state`) | Estado na verificação anterior (`previousGameState`) | O processo existe? | Já pode tentar de novo? (`now >= nextJoin`) | O que o diretor faz |
|---|---|---|---|---|
| `Playing` | qualquer | — | — | **Envia os `ConnectedCommands`** (bloco 5, por `SendCommandsAsync`), em **toda** verificação, precedidos dos `StartCommands` se o jogo foi aberto de novo. Vale para o jogo que segue no servidor, para o mapa que acabou de carregar e para o jogo que voltou |
| `Loading` | qualquer | — | — | **Nada.** O jogo está no servidor, carregando. Não é hora de comandos nem de `connect` |
| `Offline` | `Playing` ou `Loading` | Sim | — | **Dá uma verificação de folga** (bloco 6): empurra `nextJoin` para daqui a 15 s. Acabou de sair; talvez volte sozinho |
| `Offline` | `Playing` ou `Loading` | Não | Sim | **Abre o jogo de novo** (bloco 7). O jogo fechou |
| `Offline` | `Offline` | Sim | Sim | **Envia `connect <endereço>`** (bloco 7). A folga passou e ele não voltou |
| `Offline` | `Offline` | Não | Sim | **Abre o jogo de novo** (bloco 7) |
| `Offline` | qualquer | qualquer | Não | Nada. A tentativa anterior ainda está no prazo (`JoinTimeout`) |

No fim, `previousGameState = state`: a "memória" para a próxima verificação.

> 📝 **Mudou em 2026-12-25: o jogo só volta a um servidor que tem modo de partida.** Uma revisão de código desse dia achou um caso: o jogo sai do servidor durante uma transmissão, e o servidor volta como o jogo comum (reiniciou, por exemplo). O bloco 7 mandava o jogo entrar de novo fosse qual fosse o estado do servidor. No jogo comum o plugin da câmera pode não estar carregado, e a conta de transmissão tomaria o lugar de um jogador, no ar, enquanto a espera de parada corria. Agora o bloco 7 tem uma terceira condição, `!isThePlainGame`: o servidor é "o jogo comum" quando o site **respondeu** e a resposta veio sem modo de partida (`serverLive is not null && string.IsNullOrEmpty(serverLive.Server.Configuration)`).
>
> A primeira forma da condição, do mesmo dia, era `!string.IsNullOrEmpty(serverLive?.Server.Configuration)`. Ela lia um site que não respondeu como um servidor sem modo de partida: um jogo que saísse do servidor durante uma falha curta do site ficava de fora até o site voltar. Um site que não responde não diz nada sobre o servidor, e a segunda forma, a de cima, deixa o jogo entrar de novo como sempre entrou. A segunda forma foi publicada na noite de 2026-12-25 (pull request #11).
>
> | Pergunta | Resposta |
> |---|---|
> | O que acontece sem modo de partida? | Nada: nem `connect`, nem reabertura do jogo. `nextJoin` não é empurrado: na primeira verificação em que o modo estiver de volta, o bloco 7 age |
> | E se o modo não voltar? | A transmissão termina pela espera de parada do plano, como em qualquer fim de partida: o detector também conta um servidor sem modo de partida como "sem partida" ([página 02](02-hub-e-deteccao-de-partida.md)) |
> | E se o site não responder? | `serverLive` é `null`, e `isThePlainGame` é falso: o jogo é mandado entrar de novo, como antes da regra. Teste `AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`: em `Live`, o jogo sai e o site para de responder; 31 s depois (a folga e mais uma verificação), exatamente um `connect` |
> | Qual é o teste da regra? | `AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack`: em `Live`, o jogo sai e o servidor fica com 8 jogadores e sem modo de partida; em 90 s (`JoinTimeout`), nenhum comando; o modo volta e, 16 s depois, exatamente um `connect` |
> | Foi visto em produção? | **Não.** A imagem que a máquina tinha no segundo teste de produção desse dia (revisão `651a247`) é anterior a esta mudança, e a do terceiro teste, das 17:00, era a mesma ([as revisões](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)) |

> 📝 **Entrou em 2026-12-24: os `StartCommands`, uma vez a cada abertura do jogo.** Além dos `ConnectedCommands`, que se repetem, o diretor tem uma segunda lista, `Stream:Game:StartCommands`, vazia por padrão. Ela vai **uma vez** depois de cada `game.Start`, na primeira vez em que o jogo está `Playing`, e sempre **antes** dos `ConnectedCommands`: em `GoLiveAsync`, antes de a captura começar, e no bloco 5, para um jogo que fechou e foi aberto de novo no meio da transmissão. O campo `startCommandsPending` é a memória disso: `StartGame` o liga logo depois do `game.Start` (se a lista não for vazia) e o envio, em `SendCommandsAsync`, o desliga, então uma troca de mapa ou uma reconexão do mesmo jogo não repetem os comandos. Os dois métodos estão em [Os comandos enviados ao jogo](#os-comandos-enviados-ao-jogo-startgame-e-sendcommandsasync). `{width}` e `{height}` são trocados pela imagem da transmissão. Existe para o que só pode ser feito uma vez e não a cada 15 s, como definir de novo o modo de vídeo, que a HUD de casting pedia para acertar as fontes (ela saiu de uso em 2026-12-30; hoje quem pede é a fonte maior do chat) e que pisca a imagem ([Pontos de atenção, item 29](../06-pontos-de-atencao.md#29-a-hud-de-casting-depende-de-arquivos-de-terceiros-no-volume-e-até-2026-12-24-só-tinha-sido-testada-com-bots)). Testes: `TheStartCommandsAreSentBeforeTheConnectedCommandsWithThePictureOfTheBroadcast`, `TheStartCommandsAreSentOnlyOnceWhileTheSameGameIsOpen` e `TheStartCommandsAreSentAgainToAGameThatWasStartedAgain`.

> 📝 **Mudou em 2026-12-24: os comandos vão a cada verificação.** Até então o bloco 5 só enviava os `ConnectedCommands` quando o estado **virava** `Playing` (na chegada, no fim de um carregamento, na volta de uma reconexão). Numa execução de contêiner desse dia, o painel de boas-vindas do servidor (MOTD) apareceu por cima do jogo cerca de 100 s depois de a transmissão começar, embora `hidepanel info` tivesse sido enviado ao ir ao ar: o servidor pode abrir o painel **depois** de o jogo já estar nele. Agora o bloco 5 não olha mais o estado anterior: enquanto o jogo está no servidor, os comandos vão a cada `CheckInterval` (15 s por padrão).
>
> | Pergunta | Resposta |
> |---|---|
> | Repetir os comandos faz mal? | São comandos de limpeza do cliente (`hidepanel info`, `hidepanel specgui`, `gameui_hide`, `net_graph 0`, `cl_showpos 0`, `hud_zombieteam 0`): repetidos, deixam a tela como já estava |
> | E durante um carregamento? | Nada é enviado: o estado é `Loading`, não `Playing`. É a mesma regra que impede o `gameui_hide` de esconder a tela de carregamento |
> | Quanto tempo um painel pode ficar no ar? | Até a verificação seguinte, pela leitura do código |
> | Foi reproduzido? | **Não.** O painel nunca foi pego abrindo e sendo fechado. A correção se apoia em uma execução ruim antes e uma limpa depois (contêiner novo, tela amostrada a cada 5 s por 150 s) |

A linha do `Loading` é a novidade de 2026-12-24, e ela resolve a **troca de mapa**. Numa partida de versus o servidor troca de mapa várias vezes, e a cada troca o cliente carrega de novo:

| Instante | `state` | O que o diretor faz | Teste |
|---|---|---|---|
| O mapa acaba; o servidor carrega o próximo | `Loading` | Nada. Não manda `connect`: o jogo **não saiu** do servidor | `AGameThatLoadsAnotherMapIsNotToldToJoinAgain` (3 min carregando: nenhum comando, o jogo aberto uma vez só) |
| O novo mapa termina de carregar | `Playing` | Envia os `ConnectedCommands` (como em toda verificação com o jogo no servidor), e a entrada no mapa novo pode trazer o painel de volta | `TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading` |

Antes disso, o diretor só sabia "conectado ou não". Como o console continua respondendo `hostname:` durante o carregamento, ele não reenviava os comandos na troca de mapa. Desde a mudança do bloco 5, o reenvio na troca de mapa deixou de ser um caso especial: é só a primeira verificação em `Playing` depois do carregamento.

> ⚠️ **Atenção: isto depende de o `GameClient` dizer `Loading` enquanto o jogo carrega.** Na noite de 2026-12-25, em produção, um `retry` (reconexão) recarregou o mapa, e o `getpos` respondeu a posição **anterior** durante todo o carregamento, cerca de 35 s. Com a regra de então (posição diferente de zero), o `state` continuou `Playing` para o diretor: a linha `Loading` da tabela acima não aconteceu. A regra foi trocada na mesma noite (pull requests #16 a #18): o `GameClient` agora lê a linha da própria conta na lista de jogadores, responde `Loading` enquanto ela não diz `active`, e depois espera a posição mudar. Os dois testes da tabela usam um jogo de mentira que **diz** `Loading`; não provam o que o jogo de verdade responde. **Uma troca de mapa durante uma transmissão não foi vista com a regra nova** ([Cliente do jogo](03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha) · [ponto de atenção 47](../06-pontos-de-atencao.md#47-o-jogo-aparece-como-ativo-no-servidor-antes-de-desenhar-a-partida)).

**Diário (bloco 9).** `journal.FollowAsync` é a porta de entrada do [título e da descrição](12-titulo-e-descricao-da-transmissao.md): a cada verificação o diário decide se há algo novo a ler do site ou a escrever no YouTube. Ele recebe `serverLive` (a última resposta do site), para que o título acompanhe a **campanha** em jogo. Uma falha do site ou do YouTube ali vira aviso no log, dentro do próprio diário; não interrompe a manutenção.

**Anunciador (bloco 10).** Noite de 2026-12-25; publicado e visto em produção nessa noite. `announcer.FollowAsync` vem logo depois do diário e cuida de outra coisa: dizer ao **site** qual vídeo do YouTube está no ar, para o site mostrá-lo na página ao vivo do servidor. O [`BroadcastAnnouncer`](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar) tem o seu próprio relógio (`AppConsts.OnAirReportInterval`, 20 s): primeiro pergunta ao YouTube se a transmissão já está no ar; da primeira resposta `live` em diante, pede a ele que o vídeo possa tocar em outros sites (até ele aceitar, no máximo cinco vezes) e avisa o site a cada anúncio. Como o diretor só o chama nas verificações (15 s por padrão), em `Live` o anúncio sai a cada 30 s. Ele não recebe `serverLive`: só precisa da transmissão. E, como o diário, não interrompe a manutenção: uma falha do YouTube vira aviso dentro dele, e uma falha do site, aviso dentro do `HubClient`.

```csharp
private async Task RejoinAsync(CancellationToken cancellationToken)
{
    logger.LogWarning("The game is not on the server. Joining {Address} again.", address);

    if (!game.IsRunning)
    {
        StartGame();

        return;
    }

    await game.SendAsync([AppConsts.ConnectCommand + address], cancellationToken);
}
```

`RejoinAsync` escolhe o remédio mais leve que funciona: se o jogo ainda está aberto, basta um comando de console; se fechou, abre de novo, com o mesmo `video` da abertura.

### Os comandos enviados ao jogo: `StartGame` e `SendCommandsAsync`

Desde 2026-12-24, abrir o jogo e enviar os comandos são um método cada. Antes, as linhas de um e de outro se repetiam: a abertura em `IdleAsync` e em `RejoinAsync`, o envio em `GoLiveAsync` e em `LiveAsync`.

```csharp
private void StartGame()
{
    game.Start(address, video);

    // A game that was just started is a new program, which lost what the start commands had set.
    startCommandsPending = startCommands.Length > 0;
}

private async Task SendCommandsAsync(CancellationToken cancellationToken)
{
    if (startCommandsPending)
    {
        await game.SendAsync(startCommands, cancellationToken);

        startCommandsPending = false;
    }

    // The server can open its welcome window after the game is already on it, so these go at every check.
    await game.SendAsync(gameSettings.ConnectedCommands, cancellationToken);
}
```

| Método | Quem chama | O que garante |
|---|---|---|
| `StartGame` | `IdleAsync` (a abertura) e `RejoinAsync` (o jogo fechou no meio) | Toda abertura do jogo arma os `StartCommands` de novo: o lugar que abre o jogo é o mesmo que liga `startCommandsPending`, e não há como abrir sem armar |
| `SendCommandsAsync` | `GoLiveAsync` (linha 1) e `WatchGameAsync` (bloco 5, só com o jogo em `Playing`) | Os `StartCommands` vão uma vez por abertura e sempre **antes** dos `ConnectedCommands`; estes vão em toda chamada |

Quem chama `SendCommandsAsync` já conferiu que o jogo está em `Playing`: em `StartingAsync`, a pergunta (3); em `WatchGameAsync`, o `if` do bloco 5. O método em si não olha o estado do jogo.

### Linha do tempo: o jogo sai do servidor e não volta

Com os padrões (`CheckInterval` = 15 s, `JoinTimeout` = 90 s) e com o servidor em modo de partida o tempo todo. Os instantes são contados a partir da última verificação boa.

| Instante | `state` | `previousGameState` antes | O que acontece | `nextJoin` depois |
|---|---|---|---|---|
| 0 s | `Playing` | `Playing` | Tudo bem | — |
| (o jogo cai do servidor) | | | | |
| 15 s | `Offline` | `Playing` | **Folga**: nada é enviado | 30 s |
| 30 s | `Offline` | `Offline` | **`connect <endereço>`** | 120 s |
| 45 s a 105 s | `Offline` | `Offline` | Nada: a tentativa tem 90 s para dar certo | 120 s |
| 120 s | `Offline` | `Offline` | **`connect <endereço>`** de novo | 210 s |
| ... | | | A cada 90 s, enquanto a partida durar | |

E quando ele volta:

| Instante | `state` | `previousGameState` antes | O que acontece |
|---|---|---|---|
| 135 s | `Loading` | `Offline` | Nada: está no servidor, carregando o mapa |
| 150 s | `Playing` | `Loading` | **Reenvia os `ConnectedCommands`** (o painel de boas-vindas voltou a aparecer) |

Por que a folga de uma verificação? Porque há saídas que se resolvem sozinhas. Um caso conhecido do projeto: o plugin `l4d2_stream_camera` registra a conta como *caster* e a **reconecta uma vez** ([Plugin stream camera](09-plugin-stream-camera.md)). Mandar um `connect` por cima de uma reconexão em andamento só atrapalharia.

Durante tudo isso, **a captura não para**. Se o jogo ficou um minuto fora do servidor, o público verá (um minuto depois) o que estava na tela nesse intervalo.

### Quando o YouTube encerra a transmissão no meio da partida

```csharp
// YouTube ends by itself a broadcast that stops receiving video, and never plays it again: what is sent from then on has no viewers. The match goes on in another broadcast, opened the way the first one was, so what it sends waits the whole delay again and nothing captured for the old one is in it.
private async Task StartOverAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    // A sending that falls and comes back without end would open one broadcast after the other: each one spends the daily quota of YouTube and leaves a short video on the channel.
    if (plan is not null && broadcastsOfTheMatch >= plan.BroadcastsPerMatch())   // (L)
    {
        logger.LogError("YouTube ended the broadcast in the middle of the match, which already had {Broadcasts} broadcasts. The rest of the match is not broadcast.", broadcastsOfTheMatch);

        await StopAsync(cancellationToken);

        return;
    }

    logger.LogError("YouTube ended the broadcast in the middle of the match. The match goes on in a new one.");

    await encoder.StopAsync(cancellationToken);        // (a)
    await publisher.StopAsync(cancellationToken);      // (b)
    await EndBroadcastAsync(cancellationToken);        // (c)

    deadline = now + gameSettings.StartTimeout;        // (d)
    nextCheck = now;
    State = SessionState.Starting;                     // (e)
}
```

É o bloco 11 do `LiveAsync`, desta revisão. A transmissão é criada com `enableAutoStop`: o YouTube a encerra sozinho quando o vídeo para de chegar, e uma transmissão encerrada **não volta a tocar**. Até esta revisão o diretor não ficava sabendo: seguia em `Live`, capturando e enviando para uma transmissão sem público, até a partida acabar. Agora o anunciador pergunta ao YouTube uma vez por minuto e guarda a resposta em `IsOver` ([página 06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)); o diretor lê esse valor no fim de cada verificação. O bloco (L), do começo do método, é de 2027-01-01: é o limite de transmissões por partida, que tem [a sua própria seção](#no-máximo-três-transmissões-por-partida).

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| L | `if (plan is not null && broadcastsOfTheMatch >= plan.BroadcastsPerMatch())` | Se a partida já teve três transmissões, registra outro erro, chama o `StopAsync` e sai | A partida não ganha uma quarta transmissão: tudo é fechado, o jogo também, e o estado vira `Idle`. As linhas de baixo não rodam |
| — | `logger.LogError(...)` | Registra um **erro**, não um aviso | O envio falhou a ponto de o YouTube desistir da transmissão: quem opera precisa ver. As duas linhas de erro escritas pelo próprio diretor estão neste método: esta e a do bloco (L) |
| a | `encoder.StopAsync` | Para a captura | Ela é ligada de novo junto com a transmissão nova |
| b | `publisher.StopAsync` | Para o envio | O que estava na fila à espera do atraso **não é enviado**: com o envio em dia, é um atraso de vídeo (1 min por padrão). O `publisher.Start` da transmissão nova esvazia a pasta, e por isso nada capturado para a antiga entra na nova |
| c | `EndBroadcastAsync` | Fecha o diário, fecha o anunciador (o site é avisado de que o vídeo saiu do ar, e o `IsOver` volta a `false`) e chama `EndAsync` | O `EndAsync` pergunta o estado, ouve `complete` e não pede mais nada. O diário, ao fechar, ainda tenta escrever na transmissão antiga o que faltava; o que o YouTube responde a uma escrita numa transmissão encerrada não foi visto (uma recusa é só um aviso do diário). `broadcast` volta a `null` |
| d | `deadline = now + StartTimeout` e `nextCheck = now` | Arma de novo o prazo de `Starting` e libera a verificação seguinte para já | Sem o `nextCheck = now`, a transmissão nova esperaria os 15 s do `CheckInterval` |
| e | `State = Starting` | Volta um estado | O jogo **não é fechado**: continua aberto e dentro do servidor |

No passo seguinte (1 s depois), `StartingAsync` encontra o jogo em `Playing` e chama o [`GoLiveAsync`](#a-virada-goliveasync) de sempre: como `broadcast` é `null`, ele decide o atraso pelo plano, abre o diário, **cria outra transmissão**, liga o publicador e a captura, e a sessão volta a `Live`. É o mesmo caminho da primeira transmissão, sem código novo para abrir. A chave de stream é a mesma, a do servidor. O diário abre do zero: o título novo começa sem placar e só volta a tê-lo quando um mapa termina depois da abertura, porque o diário só conta as partidas cujo último mapa é posterior a ela.

Com os padrões (conta feita sobre o código; nenhum destes instantes foi medido):

| Instante | O que acontece | Estado depois |
|---|---|---|
| 0 | O vídeo para de chegar ao YouTube (a rede, ou o `ffmpeg` que envia) | `Live` |
| não medido | O YouTube encerra a transmissão sozinho | `Live` |
| até 1 min depois | A pergunta do anunciador volta `complete`; `StartOverAsync` para a captura e o envio e encerra a transmissão antiga | `Starting` |
| + 1 s | `GoLiveAsync`: a transmissão nova é criada; publicador e captura ligados | `Live` |
| + cerca de 1 min (o atraso) | O primeiro segmento da transmissão nova é enviado; o público dela começa a ver | `Live` |

O que **não** abre outra transmissão:

| Situação | O que acontece | Teste |
|---|---|---|
| A transmissão segue no ar | Nada: em 10 minutos, nenhum encerramento, nenhuma criação, nenhum erro no log | `ABroadcastYouTubeKeepsOnTheAirIsNeverEndedOrFollowedByAnother` |
| O YouTube para de responder à pergunta | Aviso do anunciador, uma vez por minuto; a transmissão continua. Uma pergunta sem resposta não encerra nada | `ABroadcastOnTheAirGoesOnWhenYouTubeStopsAnsweringAboutIt` |
| O YouTube encerra a transmissão durante a drenagem | Nada: em `Draining` ninguém lê o `IsOver`. A sessão termina pelo caminho normal, e o site continua ouvindo "no ar" até lá | `ABroadcastYouTubeEndedWhileWhatIsLeftIsBeingSentIsNotFollowedByAnother` |
| A transmissão é removida pelo YouTube (`revoked`) ou apagada | Nada: só `complete` conta. O programa segue enviando até a partida acabar | — (leitura do código; o estado lido é `Unknown`) |

E quando o YouTube recusa a transmissão nova? A sessão fica em `Starting` com **nada ligado** (captura e envio parados, o jogo aberto no servidor) e pede a criação de novo [um minuto depois](#uma-criação-recusada-espera-um-minuto), como em qualquer criação recusada. É o teste `ABroadcastThatYouTubeRefusesAfterItEndedTheLastOneIsAskedForAgainWithNothingRunning`: passada a recusa, a sessão volta a `Live` com três títulos registrados e o jogo aberto uma vez só.

Os dois testes do caminho principal são `ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne` (dois títulos, o jogo aberto uma vez, a captura iniciada duas, um aviso de fim ao site, o anúncio seguinte já com `broadcast-2` e uma linha de erro com `YouTube ended the broadcast`) e `TheBroadcastThatFollowsOneYouTubeEndedWaitsTheWholeDelayAgain` (o publicador iniciado duas vezes, com o atraso do plano e o endereço da transmissão).

> ✅ **Visto no YouTube de verdade em 2027-01-01**, numa [live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01): com o envio congelado, o programa soube do encerramento 2 min 11 s e 1 min 35 s depois de o vídeo parar (o YouTube espera entre 1 e 2 minutos, e responde `complete`); a transmissão nova foi criada 16 s depois do erro e entrou no ar 1 min 55 s depois dele. Três consequências a conhecer: quem **encerra a live à mão** no YouTube Studio durante a partida ganha outra cerca de um minuto depois (o programa não distingue a pessoa do encerramento automático; para parar de vez, desligue a transmissão do servidor no site ou pare o contêiner); isso se repete **no máximo duas vezes** numa partida (até 2027-01-01 não havia limite: veja a seção seguinte), e cada vez gasta a cota de uma criação; e um trecho da partida **não vai ao ar** em nenhuma das duas transmissões. Estão em [Pontos de atenção](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra).

### No máximo três transmissões por partida

Desde 2027-01-01 a volta de `Live` para `Starting` tem um limite: uma partida tem **no máximo três transmissões**, a primeira e mais duas que seguem uma que o YouTube encerrou. O número vem do site: é o campo **Transmissões por partida, no máximo** da transmissão do servidor, de 1 a 10, que chega no plano como `maximumPerMatch` ([página 02](02-hub-e-deteccao-de-partida.md)). O diretor lê `plan.BroadcastsPerMatch()`, que prende o número entre `MinimumBroadcastsPerMatch` (1) e `MaximumBroadcastsPerMatch` (10) e usa `DefaultBroadcastsPerMatch` (3) quando o plano não traz o campo, como o de um site mais antigo; com o campo vazio, o site atual manda 3. Esta página conta com o padrão, três. Como o plano é lido de novo a cada minuto, um número trocado no site vale também para a partida que está no ar. Na manhã de 2027-01-01 o número era uma constante do código; virou campo do site à tarde. O motivo está no comentário do bloco (L) do `StartOverAsync`: um envio que cai e volta sem parar abriria uma transmissão atrás da outra, e cada uma gasta a cota diária do YouTube e deixa um vídeo curto no canal.

A conta mora no campo `broadcastsOfTheMatch` e aparece em quatro lugares:

| Onde | Trecho | O que faz |
|---|---|---|
| `GoLiveAsync` (5c) | `broadcastsOfTheMatch++` | Conta uma transmissão, logo depois de `broadcasts.StartAsync` dar certo. Uma criação recusada não conta |
| `StartOverAsync` (L) | `if (plan is not null && broadcastsOfTheMatch >= plan.BroadcastsPerMatch())` | O YouTube encerrou a transmissão e a partida já teve três. O diretor registra o erro `YouTube ended the broadcast in the middle of the match, which already had 3 broadcasts. The rest of the match is not broadcast.` e chama o [`StopAsync`](#a-parada-do-programa-stopasync): a captura para, o jogo fecha, o envio para, o site é avisado de que o vídeo saiu do ar e o estado vira `Idle`. O `EndAsync` pergunta o estado da transmissão, ouve `complete` e não pede mais nada |
| `IdleAsync` (1b) | O mesmo `if`, com `return` | Enquanto a partida durar, o jogo não é aberto de novo: não haveria transmissão para ele |
| `TickAsync` (2b) | `if (!detector.IsActive)` + `broadcastsOfTheMatch = 0` | Quando o detector diz que não há partida, a conta volta a zero |

Uma partida em que o envio cai sem parar, contada (leitura do código e dos dois testes; nada disto foi medido):

| O que acontece | A conta depois | O que o diretor faz |
|---|---|---|
| A partida começa e a primeira transmissão é criada | 1 | `Live` |
| O YouTube encerra a primeira | 2 | Erro `... The match goes on in a new one.`; cria a segunda; `Live` |
| O YouTube encerra a segunda | 3 | O mesmo erro; cria a terceira; `Live` |
| O YouTube encerra a terceira | 3 | Erro `... The rest of the match is not broadcast.`; fecha tudo; `Idle` |
| A partida continua | 3 | Nada: o jogo não é aberto, e o diretor não escreve mais nada sobre essa partida |
| A partida acaba para o detector | 0 | Nada |
| A partida seguinte começa | 1 | Abre o jogo e transmite, como sempre |

| Pergunta | Resposta |
|---|---|
| O resto da partida vai ao ar? | Não. O jogo fecha e a conta de transmissão sai do servidor |
| O que estava na fila é enviado? | Não: o `StopAsync` não drena. A transmissão já tinha sido encerrada pelo YouTube, e o que chegasse a ela não teria público |
| E a partida seguinte? | É transmitida como qualquer outra: a conta voltou a zero |
| É preciso reiniciar alguma coisa? | Não. O que merece atenção é por que o envio caiu três vezes na mesma partida |

Dois limites da conta:

- **Ela fica na memória.** Um programa (contêiner) que reinicia no meio da partida começa do zero.
- **"Partida" é o que o detector vê.** Se o site ficar sem responder por mais que a espera de parada do plano (5 min por padrão), o detector dá a partida por encerrada e a conta zera. Quando o site volta, a mesma partida começa uma conta nova.

E um detalhe, lido do código: a conta não olha por que a transmissão anterior acabou. Toda transmissão criada na partida conta, também a que foi encerrada porque o prazo de `Starting` venceu ([Uma transmissão por partida](#uma-transmissão-por-partida)). Se a terceira acabar assim, o jogo também não é aberto de novo, e não há linha de erro: o último registro do diretor é o aviso `The game did not join the server in time and will be started again.`, que nesse caso não se cumpre. Nenhum teste passa por esse caminho.

Os testes são `AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast` (o YouTube encerra três transmissões seguidas, e a partida dura mais 3 min: `Idle`, três títulos e nenhuma quarta transmissão, o jogo aberto uma vez só e fechado, a captura e o envio parados, três avisos de fim ao site e três linhas de erro, a última com `The rest of the match is not broadcast.`) e `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain` (o mesmo começo; a partida acaba e outra começa: `Live`, com um quarto título e o jogo aberto pela segunda vez).

Um terceiro teste, `TheSiteSaysHowManyBroadcastsAMatchCanHave`, usa um plano com o limite em 1: o YouTube encerra a primeira transmissão, e a partida não ganha outra (`Idle`, um título só, o jogo aberto uma vez e fechado, uma linha de erro com `The rest of the match is not broadcast.`). O número que o plano traz é testado em `BroadcastPlanTests` (de 1 a 10; três quando o site não manda o campo).

> ✅ **Visto no YouTube de verdade em 2027-01-01.** Numa [live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01), com o limite em 2 no site, o YouTube encerrou a segunda transmissão da partida; o programa registrou `...which already had 2 broadcasts. The rest of the match is not broadcast.`, fechou o jogo e não abriu mais nada enquanto a partida durou. Na mesma live, o campo voltou a vazio (3) com a partida ainda dentro do tempo de terminar, e segundos depois o programa abriu o jogo de novo para outra transmissão: **subir o limite no meio de uma partida que já gastou as suas transmissões abre outra na hora**.

## `Draining`: a fila esvazia

```csharp
private async Task DrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    if (!publisher.IsDrained && now < deadline)        // (1)
    {
        if (broadcast is not null)
        {
            await journal.FollowAsync(broadcast, null, cancellationToken);   // (2)
            await announcer.FollowAsync(broadcast, cancellationToken);       // (2b)
        }

        return;
    }

    await StopAsync(cancellationToken);                // (3) e (4)

    logger.LogInformation("The broadcast ended.");
}

private async Task EndBroadcastAsync(CancellationToken cancellationToken)
{
    if (broadcast is null)
        return;

    await journal.CloseAsync(broadcast, cancellationToken);   // (5)
    await announcer.CloseAsync(cancellationToken);            // (5b)

    try
    {
        await broadcasts.EndAsync(broadcast, cancellationToken);
    }
    catch (HttpRequestException exception)             // (6)
    {
        logger.LogWarning("The broadcast could not be ended: {Message}", exception.Message);
    }

    broadcast = null;
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | Espera | Fica em `Draining` enquanto a fila **não** esvaziou **e** o prazo **não** venceu | Duas saídas: a boa (`IsDrained`) e a de segurança (`deadline`) |
| 2 | `journal.FollowAsync(broadcast, null, ...)` | O diário continua trabalhando durante a drenagem | O placar do último mapa, que ficou "agendado" com o atraso, ainda precisa chegar ao título. O `null` diz "não há resposta nova do site sobre o servidor": o diário fica com a última campanha que viu |
| 2b | `announcer.FollowAsync(broadcast, ...)` | O anunciador continua avisando o site durante a drenagem (noite de 2026-12-25) | A partida acabou, mas o público ainda vê o último minuto: o vídeo fica na página do servidor até a transmissão terminar. Aqui o diretor chama a cada passo (1 s), então o anúncio sai a cada 20 s. A pergunta ao YouTube continua (uma por minuto), mas na drenagem ninguém lê o `IsOver`: uma transmissão que o YouTube encerra enquanto o resto é enviado não é seguida de outra |
| 3 | `StopAsync` → `publisher.StopAsync` | Fecha o `ffmpeg` publicador | Só agora: o último segmento já foi entregue. O `StopAsync` também manda parar a captura e fechar o jogo, que já estavam parados desde o fim da partida: essas duas chamadas não fazem nada |
| 4 | `StopAsync` → `EndBroadcastAsync` | Encerra a transmissão no YouTube e põe o estado em `Idle` | Depois de fechar o envio |
| 5 | `journal.CloseAsync` | Lê as partidas uma última vez e escreve **na hora**, sem esperar o atraso, o que ainda não foi escrito | O vídeo já foi todo entregue: não há mais o que estragar. É o teste `TheScoreOfTheLastMapIsOnTheBroadcastBeforeItEnds` |
| 5b | `announcer.CloseAsync` | Diz ao site, uma vez, que a transmissão saiu do ar; não faz nada se ela nunca entrou (noite de 2026-12-25) | Vem **antes** do pedido de encerramento ao YouTube: o site tira o vídeo da página sem esperar os 90 s que levaria para esquecê-lo sozinho. É o teste `TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent` |
| 6 | `catch (HttpRequestException)` | O YouTube não encerrou a transmissão, **por qualquer motivo**: recusou, demorou demais ou respondeu algo que não dá para ler | Vira aviso. `broadcast = null` roda de qualquer jeito: a sessão termina |

**Um `catch` só, e por quê.** Entre a manhã e a noite de 2026-12-24 este método teve dois: o de cima e um `catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)`, para o YouTube que demorava demais. Sem ele, um YouTube lento na hora de encerrar deixava a exceção subir, o diretor continuava em `Draining` e repetia a tentativa a cada segundo, segurando a partida seguinte. O segundo `catch` saiu porque a regra mudou de lugar: o `YouTubeBroadcastService` passou a transformar **toda** falha em `HttpRequestException` ([página 06](06-transmissoes-youtube-e-rtmp.md#todas-as-falhas-viram-httprequestexception)).

| Falha do YouTube | Antes | Agora |
|---|---|---|
| Recusou (4xx, 5xx) | `HttpRequestException`, apanhada aqui | Igual |
| Demorou demais | `TaskCanceledException`, apanhada aqui pelo segundo `catch` | `HttpRequestException` (`YouTube took too long to answer.`), apanhada pelo único `catch` |
| Respondeu algo que não é JSON | `JsonException`, que **ninguém apanhava**: o encerramento era pedido de novo a cada passo | `HttpRequestException` (`YouTube sent an answer that could not be read.`), apanhada pelo único `catch` |

O terceiro caso é o ganho: quem chama o serviço não precisa mais saber a lista das exceções que ele pode lançar. O mesmo vale para o diário, que também ficou com um `catch` só ([página 12](12-titulo-e-descricao-da-transmissao.md)). Os testes estão do lado do serviço (`AnAnswerThatTakesTooLongFailsAsARefusedOne` e `AnAnswerThatCannotBeReadFailsAsARefusedOne`, em `YouTubeBroadcastServiceTests`); do lado do diretor ficou `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne`, e o teste `ABroadcastThatYouTubeTakesTooLongToEndDoesNotHoldTheNextOne` foi apagado junto com o `catch` que ele cobria.

A saída de `Draining` chama o `StopAsync` público, como as duas saídas de `Starting`: até 2026-12-24 as três repetiam as linhas dele.

`Draining` **não reage a uma partida nova**. Se o servidor encher de novo durante a drenagem, o detector registra (o `TickAsync` continua consultando), mas o diretor só age quando voltar a `Idle`. A partida nova ganha uma transmissão nova (teste `ANewMatchGetsANewBroadcast`).

## A parada do programa: `StopAsync`

```csharp
public async Task StopAsync(CancellationToken cancellationToken)
{
    if (State == SessionState.Idle)
        return;

    // What fails to close here is closed by the next stop, but there is no next one when the service itself is ending: the broadcast is ended either way.
    try
    {
        await encoder.StopAsync(cancellationToken);
        await game.StopAsync(cancellationToken);
        await publisher.StopAsync(cancellationToken);
    }
    finally
    {
        await EndBroadcastAsync(cancellationToken);
    }

    State = SessionState.Idle;
}
```

É o "fecha tudo" para qualquer estado. Cada chamada é inofensiva se a peça já estava parada, e é por isso que o mesmo método serve a cinco chamadores: a parada do programa (pelo `StreamWorker`), as duas desistências de `Starting`, o fim de `Draining` e, desde 2027-01-01, o `StartOverAsync`, quando o YouTube encerra a [terceira transmissão da partida](#no-máximo-três-transmissões-por-partida). A diferença da parada do programa para o fim normal de uma partida: nela **não há drenagem**. O que estava na fila não vai ao ar. A transmissão, porém, é encerrada do jeito certo: `EndBroadcastAsync` passa pelo diário (o último resultado é escrito) e chama o YouTube. Desde a noite de 2026-12-25, entre uma coisa e outra, passa também pelo anunciador, que diz ao site que a transmissão saiu do ar.

As três paradas estão num `try`, e o `EndBroadcastAsync` no `finally` dele: se uma delas falhar, a transmissão é encerrada mesmo assim. O erro continua subindo e o estado **não** vira `Idle`; dentro de um passo, a parada é tentada de novo no passo seguinte, como antes. O que muda é a parada do próprio serviço, que não tem passo seguinte: sem o `finally`, uma captura que não fechasse deixaria a transmissão aberta no canal. Como o `EndBroadcastAsync` esquece a transmissão depois de encerrá-la, a tentativa seguinte não a encerra duas vezes (testes `StoppingEndsTheBroadcastWhenTheCaptureDoesNotStop` e `AStopThatFailedIsFinishedByTheNextOneWithoutEndingTheBroadcastAgain`). O reinício de uma captura durante `Live` não passa por este método: chama `encoder.StopAsync` direto, e uma falha ali **não** encerra a transmissão que está no ar (teste `ABroadcastOnAirIsNotEndedWhenTheCaptureThatStoppedDoesNotClose`). O `try`/`finally` só foi exercitado nos testes unitários: não foi visto no contêiner nem numa transmissão.

Tudo isso leva tempo: até 10 s para a captura fechar, até 10 s para o jogo sair, até 10 s para o publicador, mais as chamadas ao YouTube. O .NET dá **30 segundos** a um serviço para parar. O Docker, por padrão, dá só **10** antes de matar o contêiner, e por isso uma parada no meio de uma partida deixava a transmissão **aberta** no YouTube. O Compose do projeto agora diz `stop_grace_period: 45s` ([Imagem e scripts](08-imagem-e-scripts.md)). No teste de 2026-12-24, um `docker compose stop` no meio de uma transmissão levou 3,7 s: captura parada, jogo fechado, código de saída 0.

## Quem chama o diretor: o `StreamWorker` e os cancelamentos

O laço que chama `TickAsync` é explicado na [página 01](01-inicializacao-e-configuracao.md). Um detalhe dele mudou em 2026-12-24 e pertence a esta página, porque decide o que acontece quando o YouTube demora:

```csharp
try
{
    await director.TickAsync(stoppingToken);
}
catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
{
    logger.LogError(exception, "The broadcast step failed and will be tried again.");
}
```

Antes, o filtro era `when (exception is not OperationCanceledException)`: **todo** cancelamento passava direto. Só que um `HttpClient` que estoura o tempo limite lança `TaskCanceledException`, que **é** um `OperationCanceledException`. Uma chamada lenta ao YouTube terminava como "cancelamento", o laço deixava passar, o serviço morria e o host parava. A sessão era cortada até o contêiner reiniciar.

| Cancelamento | De onde vem | O que o laço faz agora |
|---|---|---|
| A parada do programa | `stoppingToken` foi cancelado | Deixa passar: é a saída normal do laço |
| O tempo limite de uma chamada HTTP | O `HttpClient` desistiu de esperar | **Registra o erro e tenta de novo** no passo seguinte. Desde a noite de 2026-12-24 as chamadas ao YouTube nem chegam aqui como cancelamento (veja abaixo) |

O filtro novo pergunta a única coisa que importa: "**eu** estou parando?". Se não, qualquer exceção, cancelamento incluído, é um passo que falhou.

O teste do laço é `StreamWorkerTests.ABroadcastThatYouTubeRefusesToCreateIsTriedAgain`: o serviço de transmissões de mentira lança `HttpRequestException` ao criar, e o teste confere que houve uma **segunda** tentativa. Ele se chamava `ABroadcastThatYouTubeTakesTooLongToCreateIsTriedAgain` e lançava `TaskCanceledException`; mudou na noite de 2026-12-24, quando o serviço do YouTube passou a entregar o tempo limite como `HttpRequestException` e o dublê perdeu o interruptor `TimesOut`. Consequência a conhecer: o filtro continua no código, mas **nenhum teste unitário faz mais um cancelamento chegar ao laço**. As duas origens conhecidas de `TaskCanceledException` são tratadas antes de chegar aqui: o cliente do site o apanha e devolve `null` ([página 02](02-hub-e-deteccao-de-partida.md)), e o serviço do YouTube o troca de tipo ([página 06](06-transmissoes-youtube-e-rtmp.md)).

## Todas as transições, com a condição exata

| De | Para | Condição no código | Método | O que é feito na passagem |
|---|---|---|---|---|
| `Idle` | `Starting` | `detector.IsActive && serverLive is not null && plan is not null && serverLive.Server.HasAddress()` e, desde 2027-01-01, `broadcastsOfTheMatch < plan.BroadcastsPerMatch()` | `IdleAsync` | Escolhe o vídeo e monta os `StartCommands`; fecha jogo que tenha sobrado; abre o jogo (`StartGame`); arma `deadline` (`StartTimeout`) e `nextCheck` |
| `Starting` | `Idle` | `!detector.IsActive` | `StartingAsync` → `StopAsync` | Fecha o jogo; para o publicador e encerra a transmissão, se uma tentativa anterior os deixou |
| `Starting` | `Live` | `now >= nextCheck`, há plano e `game.StateAsync() == Playing` | `StartingAsync` → `GoLiveAsync` | Renova `deadline` (`StartTimeout`, desde 2026-12-25: só importa se a entrada no ar falhar e a sessão continuar em `Starting`); envia os `StartCommands` pendentes e os `ConnectedCommands` (`SendCommandsAsync`); decide o atraso pelo plano; abre o diário; cria a transmissão (se ainda não há); liga publicador e captura |
| `Starting` | `Idle` | `now >= nextCheck`, não está `Playing` e `now >= deadline` | `StartingAsync` → `StopAsync` | Aviso; fecha o jogo; para o publicador e encerra a transmissão, se houver |
| `Live` | `Live` | `now >= nextCheck` | `LiveAsync` → `WatchGameAsync` | Reinicia a captura se parou; envia comandos, espera o carregamento, dá folga ou reconecta; chama o diário e, desde a noite de 2026-12-25, o anunciador |
| `Live` | `Draining` | `!detector.IsActive` | `LiveAsync` → `StartDrainingAsync` | Para a captura; fecha o jogo; `publisher.Complete()`; arma `deadline` (`delay + DrainGrace`) |
| `Live` | `Starting` | `now >= nextCheck` e `announcer.IsOver` (o YouTube respondeu `complete`); desde 2027-01-01, também `broadcastsOfTheMatch < plan.BroadcastsPerMatch()` | `LiveAsync` → `StartOverAsync` | Erro no log; para a captura e o publicador; fecha o diário e o anunciador; encerra a transmissão antiga; arma `deadline` (`StartTimeout`) e põe `nextCheck` em agora. O jogo continua aberto |
| `Live` | `Idle` | `now >= nextCheck`, `announcer.IsOver` e `broadcastsOfTheMatch >= plan.BroadcastsPerMatch()` (2027-01-01) | `LiveAsync` → `StartOverAsync` → `StopAsync` | Outro erro no log; para a captura; fecha o jogo; para o publicador; fecha o diário e o anunciador; encerra a transmissão. O jogo não é aberto de novo enquanto a partida durar |
| `Draining` | `Draining` | `!publisher.IsDrained && now < deadline` | `DrainingAsync` | Chama o diário e, desde a noite de 2026-12-25, o anunciador |
| `Draining` | `Idle` | `publisher.IsDrained \|\| now >= deadline` | `DrainingAsync` → `StopAsync` | Para o publicador; fecha o diário (último resultado); desde a noite de 2026-12-25, fecha o anunciador (o site é avisado do fim); encerra a transmissão |
| qualquer, menos `Idle` | `Idle` | O programa está parando | `StopAsync` | Para captura, jogo e publicador; fecha o diário; desde a noite de 2026-12-25, fecha o anunciador; encerra a transmissão |

Repare na seta de `Live` direto para `Idle`: até 2027-01-01 ela não existia, e tem uma causa só, o YouTube ter encerrado a terceira transmissão da partida. Fora esse caso, uma vez no ar, a sessão só termina pelo fim da partida, passando pela drenagem. A seta de `Live` para `Starting` é desta revisão e tem a mesma causa, o YouTube ter encerrado a transmissão; nenhuma falha do jogo, da captura ou do site passa por nenhuma das duas.

## Os tempos que governam o diretor

| Tempo | Padrão | Onde está | O que controla |
|---|---|---|---|
| `TickInterval` | 1 s | `AppConsts` | A pausa entre dois passos (no `StreamWorker`) |
| `PollInterval` | 10 s | `Stream:Hub` | A frequência das consultas ao estado ao vivo; e da leitura do plano, enquanto não houver nenhum |
| `SettingsInterval` | 1 min | `Stream:Hub` | A frequência da leitura do plano de transmissão |
| `startAfterSeconds` / `stopAfterSeconds` | 30 s / 300 s (padrões do site) | O plano | Quando o detector muda de opinião ([página 02](02-hub-e-deteccao-de-partida.md)). Até 2026-12-24 eram `StartAfter` / `StopAfter`, em `Stream:Match` |
| `CheckInterval` | 15 s | `Stream:Game` | A frequência das verificações do jogo (`Starting` e `Live`), da captura, do diário e, desde a noite de 2026-12-25, do anunciador (`Live`); e o tamanho da "folga" quando o jogo sai do servidor |
| `StartTimeout` | 3 min | `Stream:Game` | Quanto o jogo tem para entrar no servidor **e carregar o mapa** na abertura. Desde 2026-12-25, em `Starting`, o prazo recomeça a cada verificação que encontra o jogo jogando. O `StartOverAsync` também o arma, quando a sessão volta de `Live` |
| `BroadcastRetryInterval` | 1 min | `AppConsts` | Depois de uma criação de transmissão recusada, quanto esperar antes da tentativa seguinte ([a pausa](#uma-criação-recusada-espera-um-minuto)) |
| `JoinTimeout` | 90 s | `Stream:Game` | Em `Live`, o intervalo mínimo entre duas tentativas de reconexão |
| `delayInSeconds` | 60 s (padrão do site) | O plano | O atraso da transmissão. Fixado na criação de cada transmissão; entra no prazo da drenagem |
| `videoWidth`, `videoHeight`, `framesPerSecond`, `videoBitrateInKbps` | 1920, 1080, 60, 12000 (padrões do site) | O plano; a reserva é `Stream:Capture:Video` | O vídeo da transmissão. Não são tempos, mas seguem a mesma regra do atraso, um passo antes: fixados quando o jogo é aberto |
| `MinimumDelaySeconds` / `MaximumDelaySeconds` | 60 / 900 | `AppConsts` | Os limites do atraso, diga o plano o que disser |
| `MinimumVideoWidth` a `MaximumVideoBitrateInKbps` (oito constantes) | 640 a 3840, 360 a 2160, 15 a 60, 500 a 51000 | `AppConsts` | Os limites da largura, da altura, dos quadros por segundo e da taxa de bits, diga o plano o que disser (2026-12-24) |
| `YouTubeTimeout` | 30 s | `AppConsts` | Quanto cada chamada ao YouTube pode demorar antes de falhar. Até 2026-12-24 valiam os 100 s padrão do `HttpClient`. Um passo do diretor que cria ou encerra uma transmissão fica parado, no pior caso, esse tempo por chamada |
| `DrainGrace` | 2 min | `AppConsts` | A folga, além do atraso, para a fila esvaziar |
| `MatchesInterval` | 1 min | `Stream:Hub` | De quanto em quanto tempo o diário lê as partidas do servidor ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| `DescriptionSendInterval` | 30 s | `AppConsts` | O intervalo mínimo entre duas mudanças de título e descrição no YouTube |
| `OnAirReportInterval` | 20 s | `AppConsts` | Noite de 2026-12-25. O intervalo mínimo entre dois anúncios do `BroadcastAnnouncer`: a pergunta ao YouTube ("já está no ar?") e, depois, o aviso ao site do vídeo no ar. O pedido de incorporação sai no mesmo ritmo, a partir do primeiro aviso, até o YouTube aceitar (no máximo `EmbedTries`, cinco vezes). Em `Live`, onde o anunciador só é chamado a cada `CheckInterval`, dá 30 s |
| `OnAirStatusInterval` | 1 min | `AppConsts` | De quanto em quanto tempo o `BroadcastAnnouncer` pergunta de novo ao YouTube sobre uma transmissão que já está no ar. É quanto o diretor pode levar para saber que o YouTube encerrou a transmissão |
| `DefaultBroadcastsPerMatch` | 3 | `AppConsts` | Não é um tempo: é quantas transmissões uma partida pode ter, no máximo, quando o site não diz outro número (2027-01-01; o do site, de 1 a 10, chega por `plan.BroadcastsPerMatch()`). Depois de o YouTube encerrar a terceira, o resto da partida não é transmitido ([o limite](#no-máximo-três-transmissões-por-partida)) |

Dois deles merecem uma comparação, porque parecem a mesma coisa:

| | `StartTimeout` | `JoinTimeout` |
|---|---|---|
| Estado | `Starting` | `Live` |
| Pergunta | "O jogo **recém-aberto** entrou?" | "A **última tentativa** de reconexão deu certo?" |
| Conta a partir de | A abertura do jogo; ou, desde 2026-12-25, a última verificação que o viu jogando | A última tentativa de reconexão |
| Quando vence | Fecha o jogo e abre outro | Tenta de novo (`connect`, ou abre o jogo se ele fechou) |
| A transmissão | Ainda não existe | Está no ar, e continua |

### Uma sessão inteira no relógio

Com os padrões, o plano já lido, a transmissão ligada no site e o modo de partida já carregado no servidor, contando do instante em que o quarto jogador entra (valores aproximados; o que varia é quanto o jogo demora para abrir):

| Instante | O que acontece | Estado depois |
|---|---|---|
| 0 s | O quarto jogador entra no servidor | `Idle` |
| até 10 s | A primeira consulta ao site que vê os 4 | `Idle` |
| 30 a 40 s depois disso | O detector ativa; o diretor abre o jogo | `Starting` |
| + 15 s, + 30 s, + 45 s... | Uma verificação a cada 15 s. Na primeira em que o jogo está `Playing`: envia os `ConnectedCommands`, cria a transmissão, liga publicador e captura | `Live` |
| + cerca de 62 s | O primeiro segmento vence; o publicador abre o fluxo; o público começa a ver | `Live` |
| na verificação seguinte em que o YouTube responde `live` (desde a noite de 2026-12-25; não medido) | O anunciador registra a entrada no ar, pede ao YouTube que o vídeo possa tocar em outros sites, e passa a dizer ao site, a cada 30 s, qual vídeo está no ar | `Live` |
| + 1 min depois de entrar no ar, e a cada minuto | O diário lê as partidas do servidor | `Live` |
| ... | A partida. Quando um mapa termina, o placar novo chega ao título com o atraso da transmissão | `Live` |
| fim + 5 min | O detector desativa; captura parada, jogo fechado | `Draining` |
| + cerca de 1 min | A fila esvazia; o último resultado é escrito; o site é avisado de que a transmissão saiu do ar (desde a noite de 2026-12-25); transmissão encerrada | `Idle` |

No primeiro teste ponta a ponta (2026-12-23, com o código **anterior** à detecção de carregamento), as três primeiras marcas do log foram: jogo iniciado às 23:11:51, captura iniciada às 23:12:08, fluxo aberto às 23:13:11. Os **17 s** entre abrir o jogo e ligar a captura eram o que aquele código previa: 15 s até a primeira verificação mais 2 s de escuta do `status`. Os **63 s** seguintes são o atraso.

Com o código de hoje, a captura só liga na primeira verificação em que o mapa já carregou. Na segunda rodada (2026-12-24) o console respondeu `hostname:` aos 14 s e o jogo só ficou jogando aos 33 s: a verificação dos 15 s e a dos 30 s veem `Loading`, e a entrada no ar fica para a seguinte (conta feita sobre o código; o horário exato da captura não foi anotado nessa rodada).

A primeira live de verdade (2026-12-25, em produção, com a imagem de 2026-12-24) seguiu a tabela. Havia um jogador real só, e por isso **Jogadores necessários para transmitir** foi baixado para 1 no site durante o teste e depois voltou a ficar vazio (4):

| Marca | O que o log e o YouTube mostraram |
|---|---|
| Cerca de 30 s depois de o jogador entrar | O programa registrou a partida e abriu o jogo (`Idle` → `Starting`) |
| Cerca de 1 min depois | A transmissão foi criada no YouTube (`Starting` → `Live`) |
| Cerca de 1 min depois disso | O fluxo foi aberto: é o atraso |
| Uma troca de mapa no meio | A live continuou no ar |
| O último jogador saiu às 10:48:06 | Nada ainda: é a espera de parada do plano (300 s) |
| 10:53:00 | `The match ended...`: captura parada, jogo fechado (`Live` → `Draining`) |
| 10:54:07 | `The broadcast ended.` (`Draining` → `Idle`): os 60 s de atraso que faltava enviar |

O resto do que essa live mostrou, e os defeitos vistos nela, estão em [O que foi testado](../05-testes/01-o-que-foi-testado.md) e em [Pontos de atenção](../06-pontos-de-atencao.md).

As correções desses defeitos foram publicadas no mesmo dia (imagem da revisão `61830e7`), e houve um teste em produção com elas, das 13:19 às 13:31, de novo com um jogador de verdade. Com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo: pelo código, a sessão fica em `Idle`. Com o ZoneMod carregado, a transmissão abriu em cerca de 50 s, e no fim encerrou sozinha. Depois do teste, **Jogadores necessários para transmitir** voltou a ficar vazio no site. Foi um jogador e alguns minutos, não uma partida inteira ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

### O que aparece no log

As mensagens de uma sessão sem incidentes, na ordem em que o código as escreve (nome, endereço e título fictícios; formato simplificado, sem data, hora nem o nome completo de cada classe):

```text
info: GameClient      The game was started at 1920x1080 to join 203.0.113.10:27015.
info: StreamDirector  A match started on Competitive 1. Joining 203.0.113.10:27015.
info: StreamDirector  The broadcast "Dark Carnival | Competitive 1" started. It reaches the viewers 00:01:00 late.
info: CaptureEncoder  The capture was started at 1920x1080, 60 frames per second and 12000 kbps.
info: DelayedPublisher The stream was opened.
        ... o primeiro mapa termina; um atraso depois ...
info: BroadcastJournal The title of the broadcast became "Dark Carnival 812 x 640 | Competitive 1".
        ... a partida ...
info: CaptureEncoder  The capture was stopped.
info: GameClient      The game was closed.
info: StreamDirector  The match ended. The broadcast goes on until what was captured is sent.
info: StreamDirector  The broadcast ended.
```

Desde a noite de 2026-12-25 a lista ganha uma linha, depois de `The stream was opened.`, quando o YouTube responde que a transmissão está no ar. Ela foi vista no log de produção nessa noite, sem nenhum aviso do site depois dela (o momento exato não foi medido):

```text
info: BroadcastAnnouncer The broadcast is on the air. The site is told while it lasts.
```

Quando o YouTube encerra a transmissão no meio da partida, o diretor escreve um erro e as linhas de uma entrada no ar se repetem (o erro e as linhas da transmissão nova foram **vistos no log de produção em 2027-01-01**, [na live de teste](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)):

```text
fail: StreamDirector  YouTube ended the broadcast in the middle of the match. The match goes on in a new one.
info: CaptureEncoder  The capture was stopped.
info: StreamDirector  The broadcast "Dark Carnival | Competitive 1" started. It reaches the viewers 00:01:00 late.
info: CaptureEncoder  The capture was started at 1920x1080, 60 frames per second and 12000 kbps.
info: DelayedPublisher The stream was opened.
```

Desde 2027-01-01, quando a transmissão que o YouTube encerra é a terceira da partida, o erro é outro, e depois dele vêm as linhas de uma parada. Não há `The broadcast ended.`, que só é escrita no fim da drenagem, e o diretor não escreve mais nada até a partida seguinte (as três linhas foram vistas no mesmo dia, com `2 broadcasts` no lugar de `3`, porque o limite no site era 2):

```text
fail: StreamDirector  YouTube ended the broadcast in the middle of the match, which already had 3 broadcasts. The rest of the match is not broadcast.
info: CaptureEncoder  The capture was stopped.
info: GameClient      The game was closed.
```

Três diferenças para o log de antes de 2026-12-24: a linha `The broadcast ... started` agora sai **antes** de `The capture was started` (ela é escrita logo que a transmissão é criada), o título não tem mais a data, e as linhas do jogo e da captura dizem o vídeo usado. O `{Delay}` dessa linha é o atraso **desta** transmissão: com 90 s vindos do site, o log do teste disse `reaches the viewers 00:01:30 late`.

## O que acontece em cada falha

| Falha | Estado | Como é percebida | Reação | Em quanto tempo | Teste |
|---|---|---|---|---|---|
| O jogo não chega a abrir (executável ausente) | `Idle` | `game.Start` lança exceção | Erro no log; nova tentativa no passo seguinte | 1 s | — (leitura do código) |
| O endereço que veio do site não é `host:porta` | `Idle` | `HasAddress()` = `false` | Nada: o jogo não é aberto | Enquanto o endereço for esse | `AnAddressThatIsNotAHostAndAPortNeverReachesTheGame` (8 casos) |
| O jogo abre mas não entra no servidor, ou não termina de carregar | `Starting` | `StateAsync` não chega a `Playing` até o prazo | Aviso; fecha o jogo; `Idle`; abre de novo | `StartTimeout` (3 min) | `AGameThatNeverJoinsIsStartedAgain` |
| A partida acaba antes de o jogo entrar | `Starting` | `!detector.IsActive` | Fecha o jogo; `Idle`. Nenhuma transmissão foi criada | Até 1 s depois do detector | `AMatchThatEndsBeforeTheGameJoinsClosesTheGame` |
| O site nunca deu o plano (fora do ar desde o início, ou chave de transmissão recusada) | `Idle` | `plan` = `null` → o detector nunca ativa | Nada começa; a leitura do plano se repete | A cada `PollInterval` (10 s) | `NothingStartsWhileTheSiteGivesNoPlan`, `APlanThatArrivesLaterStartsTheMatchThatIsOn` |
| O servidor tem jogadores, mas ainda não carregou o modo de partida (é o jogo puro) | `Idle` | O estado ao vivo vem sem `configuration` → o detector não conta partida (desde 2026-12-25; publicado no mesmo dia e visto num teste em produção, com um jogador) | Nada começa. Quando o modo é carregado, a espera de início do plano começa a contar | A cada `PollInterval` (10 s) | `MatchDetectorTests.AServerThatHasNotLoadedItsMatchModeHasNoMatch` ([página 02](02-hub-e-deteccao-de-partida.md)) |
| A leitura do plano falha depois de já haver um | qualquer | `PlanAsync` devolve `null` | Segue com o plano anterior | Nova leitura em `SettingsInterval` (1 min) | `APlanThatCannotBeReadKeepsTheLastOne` |
| A criação da transmissão falha (YouTube recusa, ou o site não dá o token de acesso) | `Starting` | Exceção em `broadcasts.StartAsync`, dentro de `GoLiveAsync` | Erro no log; continua em `Starting`, com o jogo no servidor; espera antes de tentar de novo. Desde 2026-12-25 cada tentativa renova o prazo de entrada, e o jogo não é reiniciado por causa das recusas (publicado no mesmo dia, com o teste unitário) | `BroadcastRetryInterval` (1 min; eram 15 s até 2026-12-24) | `ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause`, `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` |
| A criação da transmissão demora demais (YouTube lento) | `Starting` | `HttpRequestException` em `broadcasts.StartAsync`, depois de 30 s (`YouTubeTimeout`): o serviço troca o cancelamento do tempo limite por ela | Erro no log; **o programa continua**; espera antes de tentar de novo | `BroadcastRetryInterval` (1 min) | `YouTubeBroadcastServiceTests.AnAnswerThatTakesTooLongFailsAsARefusedOne` (a troca); `StreamWorkerTests.ABroadcastThatYouTubeRefusesToCreateIsTriedAgain` (a nova tentativa) |
| A captura ou o publicador não sobe depois de a transmissão ter sido criada | `Starting` | Exceção em `GoLiveAsync`, com `broadcast` já preenchido | Erro no log; a tentativa seguinte **reaproveita** a transmissão e para o publicador antes de ligá-lo | 15 s | `ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast` |
| ...e a partida acaba antes de dar certo | `Starting` | `!detector.IsActive` | Fecha o jogo; para o publicador; **encerra a transmissão**; `Idle` | Até 1 s depois do detector | `AMatchThatEndsAfterTheCaptureFailedToStartEndsTheBroadcast` |
| O servidor troca de mapa | `Live` | `state` = `Loading` | Nada enquanto carrega; reenvia os `ConnectedCommands` quando volta a `Playing` | Na verificação seguinte ao fim do carregamento | `AGameThatLoadsAnotherMapIsNotToldToJoinAgain`, `TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading` |
| O jogo cai do servidor, mas continua aberto | `Live` | `state` = `Offline` | Uma verificação de folga; depois `connect`; depois a cada `JoinTimeout` | 15 s de folga + 15 s | `AGameThatLeavesTheServerHasOneCheckToComeBackByItself`, `...AndDoesNotComeBackJoinsItAgain`, `TheGameHasTimeToJoinBeforeAnotherTry` |
| O jogo cai do servidor, e o site não responde | `Live` | `state` = `Offline` e `serverLive` = `null` | O mesmo de sempre: a folga, depois `connect`. Um site que não responde não diz que o servidor é o jogo comum (desde 2026-12-25) | 15 s de folga + 15 s | `AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer` |
| O jogo cai do servidor, e o servidor está sem modo de partida | `Live` | `state` = `Offline` e o estado ao vivo, **respondido pelo site**, sem `configuration` | Nada: nem `connect`, nem reabertura (desde 2026-12-25). Quando o modo volta, o jogo é mandado entrar; se não volta, a transmissão termina pela espera de parada | Na verificação seguinte à volta do modo | `AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack` |
| O jogo fecha no meio | `Live` | `state` = `Offline` e `IsRunning` = `false` | Abre o jogo de novo, sem folga | Na verificação seguinte (até 15 s) | `AGameThatClosedIsStartedAgain` |
| O jogo volta ao servidor | `Live` | `state` = `Playing` | Envia os `ConnectedCommands`, como em toda verificação com o jogo no servidor | Na verificação seguinte | `TheConnectedCommandsAreSentAgainAfterJoiningAgain` |
| O servidor abre o painel de boas-vindas com o jogo já nele | `Live` | Nada: o programa não vê a tela | Os `ConnectedCommands` da verificação seguinte fecham o painel | Até 15 s | `TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer` (o envio; o painel em si não foi reproduzido) |
| A captura morre ou trava | `Live` | `IsCapturing()` = `false` | Para e inicia outra (nova execução) | Na verificação seguinte | `ACaptureThatStoppedIsStartedAgain` |
| A conexão RTMP cai | `Live` | O diretor **não percebe** | O publicador reconecta sozinho, a cada 2 s ([página 05](05-atraso-e-publicacao.md)) | — | — |
| O site fica fora do ar | qualquer | `serverLive` = `null` → o detector conta como "sem jogadores"; o plano anterior continua valendo | Nada até a espera de parada do plano; depois, o mesmo que o fim da partida | 5 min (padrão do site) | `MatchDetectorTests.AMatchEndsWhenTheSiteStopsAnsweringForTooLong` |
| A transmissão é desligada no site durante a live | `Live` | O plano lido traz `enabled` = `false` → o detector conta como "sem partida" | O mesmo que o fim da partida, depois da espera de parada | Até 1 min para ler o plano + a espera de parada | `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir` |
| A fila não esvazia no fim | `Draining` | `IsDrained` não vem | Encerra assim mesmo no prazo | `Delay + DrainGrace` (3 min) | `ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace` |
| O YouTube recusa encerrar a transmissão | `Draining` | `HttpRequestException` | Aviso; `Idle` | Imediato | `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne` |
| O YouTube demora demais para encerrar a transmissão, ou responde algo que não dá para ler | `Draining` | A mesma `HttpRequestException`: o serviço entrega toda falha com esse tipo | Aviso; `Idle` | Até 30 s (`YouTubeTimeout`), no caso da demora | `YouTubeBroadcastServiceTests.AnAnswerThatTakesTooLongFailsAsARefusedOne` e `AnAnswerThatCannotBeReadFailsAsARefusedOne` (a troca de tipo, exercitada na criação); no diretor, o teste da linha de cima |
| O YouTube recusa a mudança de título e descrição | `Live`, `Draining` | `HttpRequestException` dentro do diário | Aviso; o diário tenta de novo 30 s depois | 30 s | `BroadcastJournalTests.AChangeThatYouTubeRefusesIsSentAgain` |
| O YouTube recusa o pedido para o vídeo tocar em outros sites (noite de 2026-12-25) | `Live`, `Draining` | `HttpRequestException` dentro do anunciador | Aviso `YouTube did not let the broadcast be played on other sites: ...`; o site é avisado do vídeo assim mesmo, e mostra a imagem da transmissão e o caminho para o YouTube; o pedido é repetido no anúncio seguinte, no máximo cinco vezes por transmissão | 30 s em `Live`, 20 s em `Draining` | `BroadcastAnnouncerTests.TheSiteIsToldTheVideoEvenWhenYouTubeDoesNotAllowItOnOtherSites`, `YouTubeIsAskedAgainAtTheNextReportAfterARefusalUntilItAccepts`, `YouTubeIsNotAskedForeverWhenItKeepsRefusing` |
| O YouTube não diz se a transmissão já está no ar (noite de 2026-12-25) | `Live`, `Draining` | `HttpRequestException` dentro do anunciador | Aviso `YouTube did not say whether the broadcast is on the air: ...`; o site não é avisado; a pergunta é feita de novo no anúncio seguinte | 30 s em `Live`, 20 s em `Draining` | `BroadcastAnnouncerTests.ABroadcastYouTubeSaysNothingAboutIsNotOnTheAir` |
| O YouTube para de responder sobre uma transmissão que já está no ar | `Live`, `Draining` | A mesma `HttpRequestException`, na pergunta de um minuto | O mesmo aviso, uma vez por minuto enquanto durar; o site continua sendo avisado e a transmissão segue | 1 min (`OnAirStatusInterval`) | `ABroadcastOnTheAirGoesOnWhenYouTubeStopsAnsweringAboutIt` |
| O YouTube encerra a transmissão sozinho, com a partida em andamento | `Live` | `announcer.IsOver`: a pergunta de um minuto voltou `complete` | Erro no log; para a captura e o envio; encerra a transmissão antiga; `Starting`; no passo seguinte cria outra e volta a `Live`. O jogo não fecha | Até 1 min para perceber + 1 s | `ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne`, `TheBroadcastThatFollowsOneYouTubeEndedWaitsTheWholeDelayAgain` (testes unitários; visto no YouTube de verdade em 2027-01-01) |
| ...e o YouTube recusa a transmissão nova | `Starting` | Exceção em `broadcasts.StartAsync` | Erro no log; `Starting` com nada ligado e o jogo no servidor; espera antes de tentar de novo | `BroadcastRetryInterval` (1 min) | `ABroadcastThatYouTubeRefusesAfterItEndedTheLastOneIsAskedForAgainWithNothingRunning` |
| ...e a transmissão encerrada era a terceira da partida (desde 2027-01-01) | `Live` | O mesmo `announcer.IsOver`, com `broadcastsOfTheMatch` em `plan.BroadcastsPerMatch()` (3, o padrão) | Outro erro no log; para a captura, fecha o jogo e para o envio; encerra a transmissão; `Idle`. O jogo não é aberto de novo enquanto a partida durar, e a partida seguinte é transmitida | Até 1 min para perceber | `AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast`, `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain` (testes unitários; o limite foi visto no YouTube de verdade em 2027-01-01, a partida seguinte não) |
| O YouTube encerra a transmissão sozinho durante a drenagem | `Draining` | Ninguém lê o `IsOver` | Nada; a sessão termina pelo caminho normal | — | `ABroadcastYouTubeEndedWhileWhatIsLeftIsBeingSentIsNotFollowedByAnother` |
| O site não recebe o aviso do vídeo no ar: fora do ar, ou anterior à rota (idem) | `Live`, `Draining` | O diretor **não percebe**: o `HubClient` registra o aviso e não lança | Nada; o anúncio seguinte tenta de novo | 30 s em `Live`, 20 s em `Draining` | `HubClientTests.ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast` |
| O programa é parado | qualquer, menos `Idle` | `StopAsync` | Fecha tudo, sem drenar; encerra a transmissão | Até 10 s por peça (o Compose espera 45 s) | `StoppingClosesTheGameTheCaptureAndTheBroadcast` |

A regra geral que a tabela mostra: **em `Starting`, uma falha desfaz e recomeça; em `Live`, uma falha é consertada no lugar.** Antes de haver transmissão, recomeçar é barato. Depois que há público, o importante é manter a live de pé. A exceção é a transmissão que o YouTube encerrou: ali não há o que consertar no lugar, e a sessão volta a `Starting` para abrir outra. Desde 2027-01-01, no máximo duas vezes por partida: encerrada a terceira transmissão, a sessão termina e o resto da partida fica sem transmissão.

## 🧪 Experimente

**1. Rode os testes do diretor.**

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
```

São 61 métodos de teste, que o executor conta como **71** casos (dois deles rodam com várias linhas de dados: um com 8, outro com 4). A contagem foi medida em 2027-01-01, com os testes do limite de transmissões por partida, que o site passou a dizer (eram 58 e 68 em 2026-12-31, com os três testes da parada que falha e os seis da transmissão que o YouTube encerra; 49 e 59 desde a noite de 2026-12-25, com o teste do site que não responde e o do aviso do vídeo no ar; 45 e 55 até 2026-12-24, 46 e 56 antes da revisão de código da tarde de 2026-12-25, 47 e 57 com ela, e 48 e 58 antes do teste do aviso). Eles simulam minutos de relógio e terminam em milissegundos: o relógio é de mentira.

**2. Tire a folga e veja o teste que a protege.** Numa cópia local, apague o bloco (6) de `WatchGameAsync` (as duas linhas do `if (state == GameState.Offline && previousGameState != GameState.Offline && game.IsRunning)`) e rode de novo. Deve falhar `AGameThatLeavesTheServerHasOneCheckToComeBackByItself`: sem a folga, o `connect` é enviado já na primeira verificação. Desfaça a mudança.

**3. Troque a ordem do `GoLiveAsync` no papel.** Sem mexer no código, responda: o que aconteceria se `encoder.Start(video)` viesse antes de `publisher.Start(...)`? (Dica: o que `publisher.Start` faz com a pasta de buffer?) A resposta está na autoavaliação.

**4. Veja a máquina de estados de verdade.** O teste do contêiner percorre os quatro estados com um dublê no lugar do jogo: suba-o como no experimento 4 da [página 05](05-atraso-e-publicacao.md) e acompanhe as mensagens da seção [O que aparece no log](#o-que-aparece-no-log) com `docker compose logs -f stream`.

## Por que foi feito assim

| Decisão (visível no código) | O que ela traz |
|---|---|
| Máquina de estados **explícita**, com um enum e um método por estado | Em qualquer instante dá para responder "em que fase estamos?" com uma palavra. Cada método só trata do seu estado |
| Um passo por segundo, sem tarefas paralelas no diretor | Não há duas decisões acontecendo ao mesmo tempo, logo não há corrida entre "abrir o jogo" e "fechar o jogo". A única tarefa paralela é a do publicador, que não decide nada |
| Prazos como horários absolutos | O passo não precisa saber quanto tempo passou desde o anterior. E os testes só precisam avançar o relógio |
| Todas as dependências externas por interface | Os testes exercitam a máquina inteira com cinco dublês, sem jogo, sem `ffmpeg`, sem rede |
| Transmissão criada só depois de o jogo entrar **e o mapa carregar** | O canal não acumula lives de tentativas que falharam, e a live não começa na tela de carregamento |
| Comandos de tela antes da captura | O primeiro quadro gravado já é a partida |
| `if (broadcast is null)` no `GoLiveAsync` | Uma partida, uma transmissão, mesmo quando a entrada no ar falha no meio |
| Uma criação recusada espera 1 min antes da tentativa seguinte (2026-12-24) | Um erro que não passa sozinho (canal sem liberação, chaves ausentes, cota) não gasta a cota diária do YouTube quatro vezes por minuto |
| Um jogo visto jogando ganha o prazo de entrada de novo (2026-12-25) | Uma criação recusada, ou um mapa que carrega durante a espera, não é confundida com "o jogo nunca entrou": a conta não sai e entra de novo no servidor à toa |
| O atraso decidido na criação da transmissão e preso entre 1 e 15 min | O administrador ajusta pelo site sem tocar na máquina, e um valor errado não quebra o requisito nem enche o disco |
| O plano inteiro lido do site, e relido a cada minuto (2026-12-24) | Ligar ou desligar a transmissão de um servidor, mudar o mínimo de jogadores, o título, a privacidade ou o atraso é uma tela do site, sem `.env` nem reinício. É a preferência do dono do projeto: o que é configurável fica na interface do site e no banco, como o resto |
| Um plano que falha não substitui o anterior | Uma queda do site não muda as regras no meio de uma live |
| Título, privacidade e atraso fixados na criação | Uma transmissão no ar não muda de regra pela metade: o que o administrador muda no site vale para a próxima |
| O vídeo escolhido uma vez, ao abrir o jogo, e o mesmo objeto para o jogo e para a captura (2026-12-24) | A janela e o retângulo capturado nunca se desencontram, nem num reinício no meio da partida |
| Qualidade, quadros por segundo e taxa de bits no site; codificador, `preset`, tela e gráficos do jogo na imagem (2026-12-24) | O que é escolha de quem administra o servidor fica na tela do site. O que depende da placa de vídeo da máquina fica com a máquina |
| Título e descrição numa classe à parte (`BroadcastJournal`) | O diretor só diz "abra", "acompanhe" e "feche"; as regras do texto e do atraso do texto não entram na máquina de estados |
| O aviso ao site do vídeo no ar em outra classe à parte (`BroadcastAnnouncer`), chamada logo depois do diário (noite de 2026-12-25) | O diretor ganhou três chamadas e nenhuma regra: quando perguntar ao YouTube e quando avisar o site ficam fora da máquina de estados, com os seus próprios testes |
| O laço só deixa passar o cancelamento da própria parada | Um YouTube lento não derruba o programa |
| Em `Live`, consertar em vez de recomeçar | Uma queda do jogo não parte a live em duas |
| A transmissão que o YouTube encerrou é seguida de outra, aberta pelo mesmo caminho da primeira (`Starting` → `GoLiveAsync`) | Uma queda longa do envio não deixa o resto da partida sem público. Como a nova passa pela abertura de sempre, o que ela envia espera o atraso inteiro de novo e nada capturado para a antiga entra nela. É o que diz o comentário do código |
| No máximo três transmissões por partida, contadas pelo diretor (`plan.BroadcastsPerMatch()`, 2027-01-01; o número vem do site) | Um envio que cai e volta sem parar não abre uma transmissão atrás da outra: cada uma gasta a cota diária do YouTube e deixa um vídeo curto no canal. É o que diz o comentário do código. O preço: depois da terceira, o resto da partida não é transmitido |
| O jogo fecha no fim da partida; a transmissão não | A conta sai do servidor na hora, e o público ainda vê o último minuto |
| Prazo de drenagem (`Delay + DrainGrace`) | A sessão sempre termina, mesmo que o envio nunca se recupere |
| Erro ao encerrar a transmissão vira aviso | Uma partida não pode impedir a seguinte |
| O serviço do YouTube falha de um jeito só, com `HttpRequestException` (2026-12-24) | O diretor e o diário têm um `catch` cada, e uma falha de tipo novo não escapa de nenhum dos dois |
| As três saídas para `Idle` chamam o `StopAsync` público; abrir o jogo e enviar os comandos são um método cada (2026-12-24) | Cada coisa é dita uma vez: quem abre o jogo sempre arma os `StartCommands`, e uma mudança no "fecha tudo" vale para todos os caminhos |
| Os números do vídeo presos entre limites (2026-12-24) | Um valor absurdo no plano não quebra a captura nem a janela do jogo |

A ficha de fatos não registra alternativas avaliadas para esta parte.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O jogo entrar no servidor aos 2 min 50 s? | Na verificação seguinte (3 min), o passo (3) vê o jogo conectado **antes** de olhar o prazo: vai para `Live` |
| O jogo demorar 4 min para abrir? | Aos 3 min é fechado e aberto de novo, e o ciclo se repete. Seria preciso aumentar `Stream:Game:StartTimeout` |
| O jogo estiver aberto mas travado, sem entrar em servidor nenhum, em `Live`? | O diretor manda `connect` a cada 90 s. Ele **não** fecha e reabre um jogo que está aberto: em `Live` só existe reabertura quando o processo some. Leitura do código, não testado |
| O jogo fechar logo depois de uma tentativa de reconexão? | Não é reaberto na hora: `nextJoin` ainda aponta para o fim do `JoinTimeout` da tentativa anterior. Espera até lá (no máximo 90 s) |
| O site cair por 2 min durante a live? | Nada. O detector segura (a espera de parada do plano, 5 min por padrão), o plano anterior continua valendo, e o endereço para reconectar está guardado em `address`. O bloco 7 olha em `serverLive` se o servidor tem modo de partida, mas só quando há resposta: sem resposta do site, um jogo que saia do servidor nesses 2 min é mandado de volta como sempre (teste `AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`; a primeira forma da regra, do mesmo dia, o deixava de fora até o site voltar) |
| A partida recomeçar 3 min depois de "acabar"? | Não chegou a acabar para o diretor: a espera de parada é de 5 min (padrão do site). É a mesma live |
| O programa iniciar com o site fora do ar? | Fica em `Idle`, perguntando pelo plano a cada 10 s. Quando o site volta, o plano chega e a detecção começa dali |
| Alguém desligar a transmissão do servidor no site durante a live? | Em até 1 min o plano novo chega; o detector passa a ver "sem partida" e, depois da espera de parada, a live termina pelo caminho normal (`Draining`). Não é um corte seco |
| Alguém mudar o título ou a privacidade no site durante a live? | Nada muda nesta live: o diário guardou o plano do início, e a privacidade só é enviada na criação. Vale para a próxima |
| Uma partida nova começar durante a drenagem? | Espera a drenagem terminar (cerca de 1 min). Depois `Idle` → `Starting`. O começo dessa partida não é transmitido |
| A campanha mudar durante a live? | O título **muda**: o diário recebe a resposta do site a cada verificação e reescreve o título com a campanha nova, com o atraso da transmissão ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| O administrador mudar o atraso no site durante a live? | Nada muda nesta live: o atraso foi decidido no `GoLiveAsync`. A próxima transmissão usa o valor novo |
| O administrador mudar a qualidade do vídeo no site durante a live? | Nada muda nesta live, nem se a captura ou o jogo forem reiniciados: o vídeo foi decidido no `IdleAsync`. A próxima transmissão usa o valor novo (teste `APictureChangedOnTheSiteWaitsForTheNextBroadcast`) |
| O site for anterior às configurações de vídeo? | O plano chega sem os quatro campos e o programa usa `Stream:Capture:Video`: 1280x720, 60 quadros por segundo, 6000 kbit/s |
| O YouTube recusar a criação da transmissão a noite inteira? | Uma tentativa por minuto, enquanto a partida durar, com `The broadcast step failed and will be tried again.` no log a cada uma. O jogo fica no servidor, sem captura. Quando a recusa acabar, a tentativa seguinte entra no ar. Com o código de 2026-12-25, publicado no mesmo dia, o jogo não é reiniciado nesse meio-tempo, nem numa troca de mapa: cada tentativa renova o prazo de entrada. Na imagem de 2026-12-24, que ficou em produção até essa publicação, uma troca de mapa depois de 3 min de recusas reiniciava o jogo; foi o que se viu na noite de 2026-12-24 |
| O plano trouxer um atraso de 5 s? | Vira 60 s. E um de 100.000 s vira 900 s. (O site só aceita de 60 a 900; a trava do programa é a segunda barreira) |
| `ConnectedCommands` estiver vazio? | O `GoLiveAsync` envia uma linha em branco para o console. Sem efeito |
| O mapa trocar durante a live? | O diretor vê `Loading`, espera, e reenvia os `ConnectedCommands` quando o mapa novo termina de carregar. A captura não para: o público vê a tela de carregamento, um atraso depois |
| O YouTube encerrar a transmissão no meio da partida? | Em até um minuto o diretor fica sabendo, registra um erro, para a captura e o envio, encerra a transmissão antiga e abre **outra**; o jogo continua no servidor. Um trecho da partida não vai ao ar. Visto no YouTube de verdade em 2027-01-01 ([a seção](#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)) |
| Isso acontecer várias vezes na mesma partida? | Nas duas primeiras vezes, abre mais uma transmissão, e cada uma gasta a cota de uma criação e de um pedido de incorporação. Na terceira (desde 2027-01-01; antes não havia limite), o diretor registra outro erro, fecha tudo, e o resto da partida não é transmitido; a partida seguinte é ([o limite](#no-máximo-três-transmissões-por-partida) · [Pontos de atenção](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |
| Alguém encerrar a live à mão no YouTube Studio durante a partida? | O programa lê o mesmo `complete` e abre outra, cerca de um minuto depois. Desde 2027-01-01, a terceira live da partida encerrada assim não é seguida de outra. Para parar de vez: desligar a transmissão do servidor no site, ou parar o contêiner |
| Uma exceção estourar no meio de `LiveAsync`? | O `StreamWorker` registra e o passo seguinte roda `LiveAsync` de novo. Como `nextCheck` já foi adiantado, a manutenção só se repete 15 s depois |
| O site for anterior ao aviso do vídeo no ar (o programa de hoje com um site que ainda não tem a rota)? | A máquina de estados não muda em nada. O log ganha `The site answered NotFound for .../api/broadcast/on-air.` a cada anúncio, enquanto a transmissão durar ([página 06](06-transmissoes-youtube-e-rtmp.md#perguntas-e-se-do-anúncio)). Leitura do código, não observado |
| A tarefa do publicador morrer? | O diretor não percebe em `Live` (ele só pergunta `IsDrained` em `Draining`). Veja o caso em [Atraso e publicação](05-atraso-e-publicacao.md) |
| Dois contêineres vigiarem o mesmo servidor? | Dois jogos tentariam entrar. Com a mesma conta Steam isso não funciona (uma conta não abre o jogo em dois lugares ao mesmo tempo); com contas diferentes, seriam duas transmissões da mesma partida. Nada no programa impede essa configuração |

## Testes do módulo

Arquivos: [`Sessions/StreamDirectorTests.cs`](../../tests/L4D2MatchStream.Tests/Sessions/StreamDirectorTests.cs) (61 métodos, 71 casos), [`Sessions/StreamWorkerTests.cs`](../../tests/L4D2MatchStream.Tests/Sessions/StreamWorkerTests.cs) (2 testes) e [`Sessions/DirectorScenario.cs`](../../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs) (a bancada).

> 📝 **A segunda revisão de 2026-12-24 deixou estes testes como estão.** Alguns parecem repetir o que os testes de outra classe já provam (o detector, o diário, o serviço do YouTube). Não são duplicados: aqueles provam **a peça**; estes provam **a ligação** entre o diretor e a peça.

### A bancada: `DirectorScenario`

Cada teste cria um `DirectorScenario`, que monta um `StreamDirector` de verdade cercado de dublês:

| Peça | No cenário | O que o teste controla ou observa |
|---|---|---|
| Relógio | `FakeTimeProvider`, parado em 2026-12-23 20:00 UTC (`Clock.Start`, em [`Fakes/Clock.cs`](../../tests/L4D2MatchStream.Tests/Fakes/Clock.cs), o mesmo instante para todas as classes de teste desde 2026-12-24) | Só anda quando o cenário manda |
| Site | `FakeHubClient` | `Plan`: o plano que o "site" entrega (ou `null`); `Live`: o que ele responde sobre o servidor; `Matches`: as partidas que ele lista; `IsOffline` (interruptor); `PlanReads`, `MatchReads` (contadores); `LiveAsked`, `MatchesAsked` (os identificadores pedidos); desde a noite de 2026-12-25, `OnAir` (cada vídeo anunciado) e `OffAir` (quantos avisos de fim) |
| Plano | `Plans.Of(Plans.Title, BroadcastPrivacy.Public, 60)`: servidor `competitive-1`, ligado, 6 jogadores, esperas **zero**, atraso de 1 min | Cada teste pode trocar `Hub.Plan` por outro |
| Detector | `MatchDetector` **de verdade**; as esperas zero vêm do plano | Reage na hora, para os testes não esperarem a histerese |
| Jogo | `FakeGameClient` | `IsRunning`, `IsConnected`, `IsLoading` (interruptores); `Starts`, `Videos`, `Commands`, `Stops` (registros) |
| Captura | `FakeCaptureEncoder` | `Capturing`, `FailsToStart`, `FailsToStop` (interruptores); `Starts` (contador); `Videos` (o vídeo de cada início) |
| Vídeo das configurações | `DirectorScenario.Video`: 1280x720, 60, 6000 | É a reserva. `Plans.Of` não traz vídeo; `Plans.Filming(largura, altura, quadros, taxa)` traz |
| Publicador | `FakeStreamPublisher` | `IsDrained` (interruptor); `IngestUrl`, `Delay`, `IsComplete`, `IsStopped`; `Starts` (quantas vezes foi iniciado) |
| Transmissões | `FakeBroadcastService` | `FailsToStart`, `FailsToEnd`, `FailsToUpdate` (interruptores, os três lançam `HttpRequestException`); `Started` (os planos recebidos), `Titles`, `Updates`, `Ended`. `EndedByYouTube` é o identificador da transmissão que o "YouTube" encerrou sozinho: só ela é respondida como encerrada, e a que vem depois começa do zero. O interruptor `TimesOut` saiu em 2026-12-24: o tempo limite passou a ser simulado um nível abaixo, em `FakeHttpHandler.TimesOut`, nos testes do serviço do YouTube |
| Diário e redator | `BroadcastJournal` e `BroadcastWriter` **de verdade** | Recebem o site e o serviço de mentira; o que eles escrevem aparece em `Titles` e `Updates` |
| Anunciador | `BroadcastAnnouncer` **de verdade** (noite de 2026-12-25) | Recebe o site e o serviço de mentira. O interruptor `Broadcasts.IsLive` faz o papel do YouTube que já toca a transmissão (e `FailsToSayWhetherItIsLive`, o do YouTube que não responde; `Broadcasts.EndedByYouTube`, o do YouTube que encerrou a transmissão); o que ele avisa aparece em `Hub.OnAir` e `Hub.OffAir` |
| Log | `FakeLogger<StreamDirector>`, em `DirectorScenario.Log` | Guarda as linhas escritas pelo diretor; `Errors` separa as de erro |

Os tempos são os padrões de produção: atraso de 1 min (no plano), `SettingsInterval` 1 min, `StartTimeout` 3 min, `CheckInterval` 15 s, `JoinTimeout` 90 s. Só o `PollInterval` é 1 s. O cenário tem dois construtores: o sem argumentos deixa os `StartCommands` vazios, e `new DirectorScenario(startCommands)` os recebe. Quatro apoios moram em `Fakes/`: `Clock` (o instante inicial `Start`, a constante `Second` e `AdvanceUntilAsync`, o laço que adianta o relógio falso até uma condição valer, usado onde o trabalho roda em outra tarefa), `Plans` (os planos de teste, o identificador `competitive-1` e, desde 2026-12-24, o endereço do site `Plans.Site`), `Servers` (o servidor fictício `Competitive 1`, em `203.0.113.10:27015`, jogando `Dark Carnival` e, desde 2026-12-25, com o modo de partida `ZoneMod` carregado, que o detector passou a exigir) e `Games` (uma partida fictícia com dois times e quatro jogadores).

| Método do cenário | O que faz |
|---|---|
| `MatchStarts()` | O site passa a responder 8 humanos, servidor `Online`, com o modo de partida carregado |
| `MatchEnds()` | O site passa a responder 0 humanos |
| `RunAsync(duração)` | Faz o papel do `StreamWorker`: para cada segundo, chama `TickAsync` e avança o relógio 1 s |
| `GoLiveAsync()` | Atalho até `Live`: começa a partida, roda 1 s (o jogo é aberto), liga `IsConnected`, roda 17 s (a verificação dos 15 s vê o jogo jogando, envia os comandos e entra no ar) |

### Os cenários

| Teste | Cenário | O que prova |
|---|---|---|
| `NothingStartsWithoutAMatch` | 1 min sem partida | Fica em `Idle`; nenhum jogo aberto, nenhuma transmissão |
| `AMatchStartsTheGameOnTheAddressOfTheServer` | Partida; 1 passo | `Starting`; o jogo foi aberto **uma** vez, com o endereço que veio do site |
| `AnAddressThatIsNotAHostAndAPortNeverReachesTheGame` (8 casos) | O site informa um endereço com `;quit`, com quebra de linha, com ` +quit`, com aspas, sem porta, começando por hífen (`-novid:27015`, linha nova de 2026-12-24) ou vazio; 1 min | Fica em `Idle`; o jogo **nunca** é aberto |
| `AnAddressWithAHostNameStartsTheGame` | O endereço é `play.example.com:27015` | O jogo é aberto: um nome de host vale tanto quanto um IP |
| `TheBroadcastWaitsForTheGameToJoinTheServer` | Partida; 1 min sem o jogo conectar | Continua em `Starting`; nenhuma transmissão, captura não ligada |
| `TheBroadcastWaitsForTheGameToFinishLoadingTheMap` | O jogo conecta, mas fica carregando | Continua em `Starting`; nenhuma transmissão, **nenhum comando**. Quando o carregamento termina, 16 s depois está em `Live` |
| `TheBroadcastStartsWhenTheGameJoinsTheServer` | `GoLiveAsync()` | `Live`; o publicador recebeu o endereço devolvido pelo serviço; captura ligada 1 vez |
| `TheTitleHasTheCampaignAndTheServer` | `GoLiveAsync()` | O título é exatamente `Dark Carnival \| Competitive 1` |
| `TheTitleFollowsTheTemplateOfThePlan` | O plano traz o molde `{server} - {campaign}` | O título é `Competitive 1 - Dark Carnival` |
| `TheBroadcastIsCreatedWithThePrivacyAndTheServerOfThePlan` | O plano traz a privacidade `Unlisted` | O serviço de transmissões recebeu um plano com `Unlisted` e o servidor `competitive-1` |
| `TheBroadcastIsAsLateAsThePlanSaysWithinTheLimits` (4 casos) | O plano traz 60, 300, 5 e 100.000 s | O publicador recebeu 60, 300, 60 e 900 s |
| `NothingStartsWhileTheSiteGivesNoPlan` | Sem plano; partida; 1 min | `Idle`; o jogo não foi aberto e o estado ao vivo **não foi pedido** nenhuma vez |
| `APlanThatArrivesLaterStartsTheMatchThatIsOn` | Sem plano e com partida por 3 s; o plano chega; 1 s | O plano foi pedido 4 vezes (uma por `PollInterval`, que no cenário é 1 s) e a sessão está em `Starting` |
| `ThePlanIsAskedAgainOnlyAfterItsInterval` | 1 min; mais 1 s | 1 leitura do plano no primeiro minuto; a segunda só depois do `SettingsInterval` |
| `TheServerAskedAboutIsTheOneOfThePlan` | 2 s | As duas consultas ao estado ao vivo pediram `competitive-1`, o servidor do plano |
| `APlanThatCannotBeReadKeepsTheLastOne` | `Live`; o site deixa de dar o plano; 2 min | Continua em `Live` |
| `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir` | `Live`; o plano passa a vir desligado (espera zero); 1 min + 1 s | `Draining` |
| `TheScoreOfTheLastMapIsOnTheBroadcastBeforeItEnds` | `Live`; o site passa a listar uma partida 812 x 640; a partida acaba; a fila esvazia | Uma única mudança de título, `Dark Carnival 812 x 640 \| Competitive 1`, escrita **antes** do encerramento, sem esperar o atraso |
| `TheTitleFitsWhatYouTubeTakes` | O nome do servidor é `<b>` + 200 letras + `</b>` | O título tem 100 caracteres e nenhum `<` ou `>` |
| `TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer` | `GoLiveAsync()`; limpa a lista de comandos; mais uma verificação (16 s) | Os comandos foram enviados **de novo**. Este teste tomou o lugar de `TheConnectedCommandsAreSentOnceTheGameIsOnTheServer`, que até 2026-12-24 exigia o contrário (uma vez só) |
| `TheStartCommandsAreSentBeforeTheConnectedCommandsWithThePictureOfTheBroadcast` | Cenário com os `StartCommands` `-score` e `mat_setvideomode {width} {height} 0`; `GoLiveAsync()` | Os primeiros comandos enviados são `-score`, `mat_setvideomode 1280 720 0` e, só depois, os `ConnectedCommands`. Teste de 2026-12-24 |
| `TheStartCommandsAreSentOnlyOnceWhileTheSameGameIsOpen` | `Live`; o jogo carrega outro mapa (16 s) e termina de carregar (16 s) | `-score` foi enviado **uma** vez: a troca de mapa não repete os `StartCommands`. Teste de 2026-12-24 |
| `TheStartCommandsAreSentAgainToAGameThatWasStartedAgain` | `Live`; o processo some; 16 s (o jogo é aberto de novo, nenhum comando ainda); o jogo conecta; 16 s | Os `StartCommands` e depois os `ConnectedCommands`, nessa ordem: o jogo novo recebe tudo de novo. Teste de 2026-12-24 |
| `TheConnectedCommandsAreSentBeforeTheCaptureStarts` | A captura falha ao iniciar | Mesmo assim os comandos já tinham sido enviados: eles vêm antes |
| `AGameThatNeverJoinsIsStartedAgain` | Partida; `StartTimeout` + 17 s sem conectar | 1 fechamento, 2 aberturas, de volta em `Starting` |
| `AMatchThatEndsBeforeTheGameJoinsClosesTheGame` | Partida; 1 passo; a partida acaba; 2 passos | `Idle`; o jogo foi fechado |
| `AGameThatLeavesTheServerHasOneCheckToComeBackByItself` | `Live`; o jogo sai; 16 s | Nenhum comando enviado: é a verificação de folga |
| `AGameThatLoadsAnotherMapIsNotToldToJoinAgain` | `Live`; o jogo passa a carregar; 3 min | Nenhum comando (nem `connect`), e o jogo foi aberto uma vez só |
| `TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading` | `Live`; carrega (16 s); termina de carregar (16 s) | Os `ConnectedCommands` são enviados de novo |
| `AGameThatLeavesTheServerAndDoesNotComeBackJoinsItAgain` | `Live`; o jogo sai; 31 s | Exatamente um comando: `connect 203.0.113.10:27015` |
| `AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack` | `Live`, com a espera de parada em 300 s; o jogo sai e o servidor fica com 8 jogadores e sem modo de partida; 90 s; o modo volta; 16 s | Nos 90 s, nenhum comando. Depois da volta do modo, exatamente um: `connect 203.0.113.10:27015`. Teste novo de 2026-12-25, da revisão de código |
| `AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer` | `Live`, com a espera de parada em 300 s; o jogo sai e o site para de responder; 31 s | Exatamente um comando: `connect 203.0.113.10:27015`. Teste novo de 2026-12-25, do ajuste da regra acima |
| `TheGameHasTimeToJoinBeforeAnotherTry` | `Live`; o jogo sai; 90 s; mais 30 s | Aos 90 s, 1 `connect`; 30 s depois, 2. O intervalo entre tentativas é o `JoinTimeout` |
| `TheConnectedCommandsAreSentAgainAfterJoiningAgain` | `Live`; o jogo sai (16 s); volta (16 s) | Os `ConnectedCommands` são enviados de novo |
| `AGameThatClosedIsStartedAgain` | `Live`; o processo some; 16 s | 2 aberturas no total; continua em `Live` |
| `TheGameAndTheCaptureUseThePictureOfThePlan` | O plano traz 1920x1080, 30 quadros, 9000 kbit/s; `GoLiveAsync()` | O jogo e a captura receberam o **mesmo** `VideoFormat`, com esses números. Teste novo de 2026-12-24 |
| `APlanWithNoPictureUsesTheOneOfTheSettings` | O plano não traz vídeo; `GoLiveAsync()` | A captura recebeu o vídeo das configurações (1280x720, 60, 6000). Teste novo de 2026-12-24 |
| `APictureChangedOnTheSiteWaitsForTheNextBroadcast` | `Live` em 720p; o plano passa a dizer 1080p; `SettingsInterval`; a captura para e o jogo fecha; uma verificação | 2 inícios de captura e 2 aberturas do jogo, **todos em 720p**. Teste novo de 2026-12-24 |
| `ACaptureThatStoppedIsStartedAgain` | `Live`; a captura para; 16 s | 2 inícios de captura |
| `TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent` | `Live`; a partida acaba; 1 min; a fila esvazia; 1 passo | Durante o minuto: `Draining`, jogo fechado, captura parada, `Complete()` chamado, publicador **não** parado, transmissão **não** encerrada. Depois: `Idle`, publicador parado, 1 encerramento |
| `TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent` | O YouTube já toca a transmissão (`Broadcasts.IsLive`); `GoLiveAsync()`; uma verificação (15 s); a partida acaba; 1 min de drenagem; a fila esvazia; 1 passo | Houve anúncio durante a partida, e **mais** anúncios durante a drenagem; todos com o mesmo vídeo, `broadcast-1`; e **um** aviso de fim. Teste novo da noite de 2026-12-25 |
| `ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace` | `Live`; a partida acaba; a fila nunca esvazia; `Delay + DrainGrace` + 2 s | `Idle`; o publicador foi parado assim mesmo |
| `ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne` | O encerramento lança `HttpRequestException`; partida inteira | Termina em `Idle` |
| `ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause` | A criação da transmissão falha (`HttpRequestException`); roda `BroadcastRetryInterval` menos uma verificação; a criação volta a funcionar; mais 16 s | Durante a pausa, **uma** tentativa só. Depois dela, `Live`, com **duas** tentativas registradas. Teste novo de 2026-12-24 |
| `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` | A criação da transmissão falha sempre: na entrada e em mais três tentativas, uma a cada `BroadcastRetryInterval` (a quarta recusa já passa de 3 min, o `StartTimeout`, desde a abertura do jogo); então o jogo passa a **carregar** (`IsLoading`); mais `BroadcastRetryInterval` + 1 s | Nenhum fechamento do jogo, **uma** abertura só, continua em `Starting`: a verificação que vê o jogo carregando não o trata como "nunca entrou". Sem a linha (3b) de `StartingAsync`, o jogo seria fechado nessa verificação. Teste novo de 2026-12-25 |
| `ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast` | A captura falha na primeira entrada no ar e funciona na seguinte | `Live`, com **um** título registrado: a transmissão foi reaproveitada |
| `AMatchThatEndsAfterTheCaptureFailedToStartEndsTheBroadcast` | A captura falha; a partida acaba | `Idle`; 1 encerramento; publicador parado |
| `ANewMatchGetsANewBroadcast` | Duas partidas seguidas | 2 títulos registrados; `Live` na segunda |
| `StoppingClosesTheGameTheCaptureAndTheBroadcast` | `Live`; `StopAsync` | `Idle`; jogo fechado, captura parada, publicador parado, 1 encerramento |
| `StoppingEndsTheBroadcastWhenTheCaptureDoesNotStop` | `Live`; a parada da captura lança `IOException`; `StopAsync` | O `StopAsync` lança o erro e o estado continua `Live`, mas houve **1** encerramento: a transmissão não fica aberta |
| `AStopThatFailedIsFinishedByTheNextOneWithoutEndingTheBroadcastAgain` | O mesmo; depois a captura volta a parar bem e o `StopAsync` é chamado de novo | `Idle`; jogo fechado, captura parada, publicador parado e, ao todo, **1** encerramento |
| `ABroadcastOnAirIsNotEndedWhenTheCaptureThatStoppedDoesNotClose` | `Live`; a captura para de capturar e a parada dela lança `IOException`; uma verificação | O passo lança o erro, o estado continua `Live` e houve **0** encerramentos: o reinício da captura não encerra a transmissão no ar |
| `ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne` | `Live`, com a transmissão no ar; uma verificação; o YouTube encerra `broadcast-1`; `OnAirStatusInterval` + duas verificações | `Live` de novo; **dois** títulos registrados; o jogo aberto uma vez; a captura iniciada duas vezes e capturando; um aviso de fim ao site; o último anúncio com `broadcast-2`; uma linha de erro com `YouTube ended the broadcast`. Este e os cinco seguintes são desta revisão |
| `TheBroadcastThatFollowsOneYouTubeEndedWaitsTheWholeDelayAgain` | O mesmo | O publicador foi iniciado duas vezes, não está parado, e recebeu o atraso do plano e o endereço da transmissão |
| `ABroadcastYouTubeKeepsOnTheAirIsNeverEndedOrFollowedByAnother` | `Live`, com a transmissão no ar; 10 min | `Live`; um título; nenhum encerramento; captura e publicador iniciados uma vez; nenhum aviso de fim; nenhum erro no log. É a guarda: uma transmissão sã nunca é trocada |
| `ABroadcastOnTheAirGoesOnWhenYouTubeStopsAnsweringAboutIt` | `Live`; uma verificação; o YouTube passa a falhar na pergunta; 5 min | `Live`; um título; nenhum encerramento; o publicador iniciado uma vez |
| `ABroadcastYouTubeEndedWhileWhatIsLeftIsBeingSentIsNotFollowedByAnother` | `Live`; a partida acaba; o YouTube encerra `broadcast-1` durante a drenagem; `OnAirStatusInterval` + uma verificação; a fila esvazia | `Draining` enquanto drenava, `Idle` no fim; um título; o publicador iniciado uma vez; nenhum erro no log |
| `ABroadcastThatYouTubeRefusesAfterItEndedTheLastOneIsAskedForAgainWithNothingRunning` | `Live`; o YouTube encerra `broadcast-1` e passa a recusar a criação; depois a recusa acaba; `BroadcastRetryInterval` + 1 s | Durante a recusa: `Starting`, sem captura e sem envio. Depois: `Live`, com **três** títulos registrados e o jogo aberto uma vez |
| `AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast` | `Live`, com a transmissão no ar; uma verificação; três vezes seguidas o YouTube encerra a transmissão que está no ar (`broadcast-1`, `broadcast-2` e `broadcast-3`), cada vez com `OnAirStatusInterval` + duas verificações; depois, `StartTimeout` (3 min) com a partida em andamento | `Idle`; **três** títulos registrados (`DefaultBroadcastsPerMatch`), e nenhum quarto; o jogo aberto uma vez só e fechado; a captura parada; o publicador parado; três avisos de fim ao site; três linhas de erro, a última com `The rest of the match is not broadcast.` Teste novo de 2027-01-01 |
| `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain` | O mesmo, até o YouTube encerrar a terceira transmissão; a partida acaba; 3 s; `GoLiveAsync()` | `Live`; **quatro** títulos registrados; o jogo aberto duas vezes: a partida seguinte é transmitida. Teste novo de 2027-01-01 |
| `TheSiteSaysHowManyBroadcastsAMatchCanHave` | O plano do site com `maximumPerMatch` em 1; `Live`, com a transmissão no ar; uma verificação; o YouTube encerra `broadcast-1`; `OnAirStatusInterval` + duas verificações; depois, `StartTimeout` (3 min) com a partida em andamento | `Idle`; **um** título registrado, e nenhum segundo; o jogo aberto uma vez só e fechado; uma linha de erro, com `The rest of the match is not broadcast.`: o limite é o que o site diz. Teste novo de 2027-01-01 |

E os testes do laço, em `StreamWorkerTests`:

| Teste | Cenário | O que prova |
|---|---|---|
| `ABroadcastThatYouTubeRefusesToCreateIsTriedAgain` | Um `StreamWorker` de verdade roda o diretor; a criação da transmissão lança `HttpRequestException`; `Clock.AdvanceUntilAsync` adianta o relógio falso até haver duas tentativas | Houve uma segunda tentativa de criar: o laço **não morreu** com a falha do passo. Até 2026-12-24 chamava-se `ABroadcastThatYouTubeTakesTooLongToCreateIsTriedAgain` e a criação lançava `TaskCanceledException` |
| `StoppingTheServiceClosesWhatIsOpenAndEndsTheBroadcastOnAir` | `GoLiveAsync()`; um `StreamWorker` de verdade é iniciado e parado | A parada do serviço chega ao diretor: `Idle`, jogo fechado, captura parada, publicador parado, 1 encerramento |

O que os testes **não** cobrem: o aviso de fim ao site quando o programa é parado no meio de uma transmissão no ar (o caminho é o mesmo `EndBroadcastAsync`, mas nenhum teste confere `OffAir` depois de `StopAsync`); a parada do programa em `Starting` ou `Draining`; o detector ativo com `serverLive` nulo em `Idle`; um plano que **muda** de servidor entre duas leituras; uma falha do **publicador** (e não da captura) no meio do `GoLiveAsync`; uma transmissão que conta para o limite da partida sem ter sido encerrada pelo YouTube (a que o prazo de `Starting` encerra). São caminhos lidos no código, não exercitados.

## ✅ Autoavaliação

1. Em que estado a transmissão do YouTube é criada, e por que não antes?
   <details><summary>Resposta</summary>Na passagem de <code>Starting</code> para <code>Live</code> (<code>GoLiveAsync</code>), só depois de o jogo responder que está no servidor <strong>e</strong> que o mapa carregou (<code>GameState.Playing</code>). Antes disso não há o que mostrar: uma transmissão criada para um jogo que não conecta ficaria vazia no canal, e uma criada durante o carregamento começaria na tela de carregamento.</details>
2. Por que, em `GoLiveAsync`, `publisher.Start` vem antes de `encoder.Start`?
   <details><summary>Resposta</summary>Porque <code>publisher.Start</code> limpa a pasta de buffer. Na ordem inversa, a limpeza poderia apagar os primeiros segmentos da captura nova.</details>
3. O jogo caiu do servidor, mas o processo continua aberto. O que o diretor faz nas três verificações seguintes?
   <details><summary>Resposta</summary>Primeira: nada (a folga; <code>nextJoin</code> vai para 15 s adiante). Segunda: envia <code>connect &lt;endereço&gt;</code> e arma <code>nextJoin</code> para 90 s adiante (desde 2026-12-25, a não ser que o site tenha respondido que o servidor está sem modo de partida; aí nada é enviado até o modo voltar). Terceira: nada, a tentativa ainda está no prazo.</details>
4. Qual é a diferença de reação entre "o jogo não entra" em `Starting` e em `Live`?
   <details><summary>Resposta</summary>Em <code>Starting</code>, vencido o <code>StartTimeout</code>, o jogo é fechado e a sessão volta a <code>Idle</code> para recomeçar. Em <code>Live</code>, a sessão nunca sai do ar por isso: o diretor manda <code>connect</code> (ou reabre o jogo, se o processo sumiu) a cada <code>JoinTimeout</code>.</details>
5. A partida acabou. Em que ordem as coisas são desligadas, e o que fica ligado?
   <details><summary>Resposta</summary>Captura (tecla <code>q</code>), depois o jogo, depois <code>publisher.Complete()</code>. Ficam ligados o publicador e a transmissão, até a fila esvaziar ou o prazo <code>Delay + DrainGrace</code> vencer. Só então o publicador é parado e a transmissão encerrada.</details>
6. O campo `deadline` é usado em dois estados. Com que significado em cada um?
   <details><summary>Resposta</summary>Em <code>Starting</code>: o limite para o jogo recém-aberto entrar no servidor (agora + <code>StartTimeout</code>), armado em <code>IdleAsync</code> e, desde 2026-12-25, renovado a cada verificação que encontra o jogo jogando. Em <code>Draining</code>: o limite para a fila esvaziar (agora + <code>Delay</code> + <code>DrainGrace</code>).</details>
7. Por que os testes do diretor usam o `MatchDetector` de verdade, mas com as duas esperas do plano em zero?
   <details><summary>Resposta</summary>Para exercitar a ligação real entre site, detector e diretor sem esperar a histerese: com zero, a primeira observação já muda a decisão. A histerese em si tem os seus próprios testes (<code>MatchDetectorTests</code>).</details>
8. No primeiro teste ponta a ponta (2026-12-23), a captura começou 17 s depois de o jogo ser aberto. De onde vêm esses 17 s? E por que hoje seria mais?
   <details><summary>Resposta</summary>15 s até a primeira verificação de <code>Starting</code> (<code>CheckInterval</code>) mais 2 s de escuta da resposta do <code>status</code> (<code>ConsoleStatusListen</code>). Naquele código bastava o <code>hostname:</code>. Hoje o diretor espera <code>Playing</code>: se o mapa ainda está carregando na primeira verificação, a entrada no ar fica para uma das seguintes.</details>
9. A captura falhou ao iniciar logo depois de a transmissão ter sido criada no YouTube. O que acontece na verificação seguinte, e o que acontecia antes de 2026-12-24?
   <details><summary>Resposta</summary>Hoje: o <code>GoLiveAsync</code> roda de novo, vê que <code>broadcast</code> não é nulo e <strong>não cria outra</strong>; para o publicador que tinha ligado, liga de novo e inicia a captura. Antes: criava uma transmissão nova a cada tentativa, todas deixadas no canal, e ligava o publicador por cima do que já rodava.</details>
10. O plano traz `delayInSeconds: 30` e alguém deixou `Stream__Broadcast__Delay=00:02:00` num `.env` antigo. Com que atraso a live vai ao ar?
    <details><summary>Resposta</summary>60 s. Só o plano conta: a variável do <code>.env</code> não é mais lida por ninguém. E o valor do plano é preso entre 60 e 900 s.</details>
11. Por que um tempo limite estourado numa chamada ao YouTube derrubava o programa, e o que mudou?
    <details><summary>Resposta</summary>O <code>HttpClient</code> lança <code>TaskCanceledException</code> quando estoura o tempo limite, e o laço do <code>StreamWorker</code> deixava passar todo cancelamento, como se fosse a parada do programa. O serviço terminava e o host parava. Agora o filtro é <code>when (!stoppingToken.IsCancellationRequested)</code>: só passa o cancelamento da parada de verdade; o resto vira erro no log e nova tentativa. Na noite de 2026-12-24 veio uma segunda barreira, um nível abaixo: o serviço do YouTube troca esse <code>TaskCanceledException</code> por um <code>HttpRequestException</code>, com tempo limite de 30 s, de modo que a demora chega ao diretor como qualquer outra recusa.</details>
12. O programa inicia e o site está fora do ar. De quanto em quanto tempo ele pergunta pelo plano? E depois que o plano chega?
    <details><summary>Resposta</summary>A cada <code>PollInterval</code> (10 s) enquanto não há plano nenhum; depois, a cada <code>SettingsInterval</code> (1 min). Enquanto não há plano, o estado ao vivo nem é consultado e o diretor fica em <code>Idle</code>.</details>
13. Durante uma live, um administrador muda no site o atraso, o título e o mínimo de jogadores. O que vale para a live que está no ar?
    <details><summary>Resposta</summary>Só o mínimo de jogadores (e as outras regras do detector), a partir da leitura seguinte do plano. O atraso foi fixado no <code>GoLiveAsync</code>, o molde do título ficou no plano que o diário guardou, e a privacidade só é enviada na criação: os três valem para a próxima transmissão.</details>
14. O YouTube recusa a criação da transmissão (o canal ainda não pode fazer lives). De quanto em quanto tempo o programa tenta de novo, e o que acontece com o jogo enquanto isso?
    <details><summary>Resposta</summary>De 1 em 1 minuto (<code>AppConsts.BroadcastRetryInterval</code>): o <code>catch</code> em volta de <code>broadcasts.StartAsync</code> empurra o <code>nextCheck</code> e relança o erro, que o <code>StreamWorker</code> registra. Até 2026-12-24 era a cada 15 s, e cada tentativa gastava pedidos da cota diária do YouTube. O jogo continua aberto e dentro do servidor, em <code>Starting</code>, sem captura. Se a partida acabar durante a espera, o jogo é fechado no passo seguinte: o teste do detector vem antes do <code>nextCheck</code>.</details>
15. Em `StartingAsync`, por que `deadline = now + gameSettings.StartTimeout;` vem **antes** de `GoLiveAsync`, e que defeito essa linha conserta?
    <details><summary>Resposta</summary>Porque o <code>GoLiveAsync</code> pode lançar exceção (a criação recusada), e uma linha depois dele não rodaria justamente no caso que importa. O defeito: o prazo era armado uma vez, na abertura do jogo, e nunca renovado. Com o YouTube recusando a criação por mais de 3 min, uma verificação que encontrasse o jogo carregando (uma troca de mapa) caía no prazo vencido, e o jogo era fechado e aberto de novo, embora já tivesse entrado. Foi visto em produção na noite de 2026-12-24. Agora cada verificação com o jogo jogando dá o prazo inteiro de novo (teste <code>AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused</code>). A correção é de 2026-12-25 e foi publicada no mesmo dia, com o teste unitário.</details>
16. Desde a noite de 2026-12-25, o diretor chama `announcer.FollowAsync` em dois estados. Quais, com que frequência o site acaba sendo avisado em cada um, e por que o aviso continua depois de a partida acabar?
    <details><summary>Resposta</summary>Em <code>Live</code> e em <code>Draining</code>, logo depois de <code>journal.FollowAsync</code>. O anunciador só age de 20 em 20 s (<code>AppConsts.OnAirReportInterval</code>). Em <code>Live</code> ele só é chamado nas verificações (15 s), então o aviso sai a cada 30 s; em <code>Draining</code> é chamado a cada passo, e o aviso sai a cada 20 s. Continua na drenagem porque a transmissão ainda está no ar: o público vê o último minuto, e o site esquece um vídeo de que não ouve falar há 90 s. O aviso de fim (<code>announcer.CloseAsync</code>) sai em <code>EndBroadcastAsync</code>, depois de fechar o diário e antes de pedir o encerramento ao YouTube. Tudo isso tem testes unitários, e foi visto em produção na noite de 2026-12-25: o painel do vídeo apareceu na página do servidor e saiu sozinho quando a transmissão acabou.</details>
