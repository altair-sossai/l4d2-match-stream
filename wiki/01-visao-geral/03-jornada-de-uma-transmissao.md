# A jornada de uma transmissão

[← Arquitetura](02-arquitetura.md) · [Início](../README.md) · Próximo: [Glossário →](04-glossario.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** esta página acompanha **uma** partida do começo ao fim — do contêiner parado, passando pelo jogo aberto, pelo minuto de espera e pelo vídeo no ar, até a limpeza — dizendo, em cada passo, qual peça age e qual linha do código decide.

Os horários são os do **teste ponta a ponta de 2026-12-23**, feito na máquina real ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)). Três instantes foram medidos e aparecem em negrito: **23:11:51**, **23:12:08** e **23:13:11**. Os demais passos são descritos pela ordem e pelos intervalos que o código impõe.

> ⚠️ **Atenção: os horários são de um dia, o código é de dias depois.** Os três instantes em negrito foram medidos com o programa **como ele era em 2026-12-23**. O código mostrado nesta página é o de **2026-12-25**. Em 2026-12-24 ele mudou três coisas nesta jornada: o programa agora espera o **mapa carregar** antes de capturar (passo 5), limpa a tela **antes** de a captura começar (passo 6) e escreve o **título e a descrição** a partir do jogo no ar (passos 6 e 10). Em 2026-12-25 mudou mais duas, publicadas no mesmo dia (pull request #8): o detector só conta uma partida num servidor que já carregou o **modo de partida** (passo 2), e um jogo que já entrou no servidor **renova o prazo** de entrada (passo 5). Onde o horário medido não corresponde mais ao que o código faz, o texto avisa. As medições feitas com o código de 2026-12-24 estão na [segunda rodada do teste](../05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24).

**A jornada inteira foi vista de verdade em 2026-12-25.** Na manhã desse dia aconteceu a primeira live no YouTube, em produção, com um jogador real, 300 s sem jogadores para terminar e 60 s de atraso (os padrões do site) e os jogadores necessários postos em 1 só para essa live (depois voltaram a vazio, que vale 4). Os tempos dela aparecem nos passos, ao lado dos do teste:

| O que se viu em 2026-12-25 | Quando | Passo |
|---|---|---|
| O programa registrou o começo da partida e abriu o jogo | Cerca de 30 s depois de o jogador entrar | 2 e 3 |
| A transmissão foi criada no YouTube (a primeira vez em que criar, ligar à chave de stream e entrar no ar deram certo de verdade) | Cerca de 1 min depois | 6 |
| O envio abriu: o vídeo começou a chegar | Cerca de 1 min depois disso (o atraso) | 9 |
| O título ganhou o nome da campanha; uma troca de mapa manteve a live no ar; a câmera foi com o jogador para o lado dos infectados na segunda metade; o Tank ganhou o foco em terceira pessoa | Durante a partida | 10 |
| O último jogador saiu | 10:48:06 | 11 |
| O programa registrou o fim da partida, parou a captura e fechou o jogo (os 300 s sem jogadores) | 10:53:00 | 11 |
| O programa registrou o fim da transmissão (os 60 s de atraso saindo) | 10:54:07 | 12 |

A gravação, de 56 min, ficou no canal. Os únicos avisos do log foram dois do `ffmpeg` ao fechar o envio (`Failed to update header with correct duration/filesize`), esperados numa saída FLV ao vivo. A mesma live mostrou defeitos (a imagem aos trancos, a conta como sobrevivente no começo, a câmera em terceira pessoa olhando o chão, o painel do ready-up, partes do mapa faltando); as correções foram publicadas em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`), e o plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde desse dia, e depois a `1.5.0` (pull request #9). O relato inteiro da live está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25), e a lista dos defeitos, em [Pontos de atenção](../06-pontos-de-atencao.md).

**As correções foram vistas num teste em produção, das 13:19 às 13:31 do mesmo dia, com um jogador de verdade:** com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo (passo 2); com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo (passo 3); a câmera foi vista em primeira e em terceira pessoa, e o painel do ready-up ficou escondido (passo 4); a transmissão encerrou sozinha. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade. O relato está em [O teste de produção com as correções](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331).

**Personagens**

| Quem | Nesta página |
|---|---|
| O servidor de jogo | "Servidor 1" (fictício), identificador público `servidor-1`, endereço `<ip>:<porta>` |
| O contêiner | `servidor-1`, com a conta de transmissão logada na Steam do volume dele |
| A conta de transmissão | SteamID64 `<SteamID64>`, cadastrada no site para o Servidor 1 |
| Quem joga | Ana (fictício), a jogadora humana do teste |

**O teste não usou os valores padrão.** Para caber em poucos minutos e funcionar com um só jogador, alguns tempos foram encurtados:

| O quê | Padrão | No teste |
|---|---|---|
| `Stream:Broadcast:Kind` | `Rtmp` no código; `YouTube` no `.env` de exemplo | `Rtmp`, apontando para um servidor RTMP local (mediamtx) |
| Atraso | 1 min | 1 min |
| Tempo sem jogadores para terminar | 5 min | **20 s** |
| Jogadores necessários | 6 no dia do teste; 4 desde 2026-12-24 | Reduzido (havia um jogador humano); o valor exato não ficou registrado |
| Site | O L4D2 PlayStats Hub | Um "site de mentira": um servidor de arquivos devolvendo um JSON no caminho da API |

> ⚠️ **Atenção: de onde esses valores vêm mudou depois do teste.** Em 2026-12-23 o atraso, os jogadores e os tempos eram configurações do programa (`Stream:Broadcast:Delay`, `Stream:Match:*`), e foi por elas que o teste os encurtou. Desde 2026-12-24 eles vêm **do site**, no **plano de transmissão** que o programa lê com a chave de transmissão (passo 1). A jornada é a mesma; o que mudou é o primeiro pedido e de onde saem os números. Com o plano, esta jornada foi vista depois: em testes unitários, com o programa no Windows lendo um site local, em 2026-12-24 no contêiner da máquina com um site substituto e RTMP local, e em 2026-12-25 **em produção**, com o site e o YouTube de verdade.

O que diz respeito ao YouTube nesta página vinha só da leitura do código e dos testes unitários. Em 2026-12-25 o caminho que dá certo foi visto contra o serviço real: criar a transmissão, ligá-la à chave de stream, entrar no ar, mudar o título e encerrar. Antes disso, a produção só tinha mostrado a criação recusada, na noite de 2026-12-24 ([E se o YouTube recusa criar a transmissão?](#o-youtube-recusa-criar-a-transmissão)). Duas lives ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor. Continuam **não testados**: o YouTube recusando ou deixando de responder no meio de uma live, uma queda de conexão durante uma live de verdade, o placar no título depois do fim de um mapa e o conteúdo da descrição (a live de 2026-12-25 não trouxe relato desses dois).

---

## Visão geral em um diagrama

```mermaid
sequenceDiagram
    autonumber
    participant S as Site
    participant P as Programa (StreamDirector)
    participant J as Jogo
    participant G as Servidor de jogo + plugins
    participant C as ffmpeg nº 1 (captura)
    participant F as Fila em disco
    participant E as ffmpeg nº 2 (envio)
    participant Y as YouTube / RTMP

    loop ao iniciar e a cada 1 min
        P->>S: GET /api/broadcast/settings (chave de transmissão)
        S-->>P: plano de transmissão
    end
    loop a cada 10 s
        P->>S: GET /api/v1/servers/servidor-1
        S-->>P: servidor Online, jogadores nos times
    end
    Note over P: MatchDetector, mínimo do plano atingido pelo tempo de começar
    P->>J: inicia o jogo com +connect (23:11:51)
    J->>G: conecta
    G->>J: caster, espectador, jogador a observar
    P->>J: status + getpos + name (porta de console)
    J-->>P: hostname e uma posição real, o mapa carregou
    P->>J: hidepanel info, hidepanel specgui, gameui_hide, net_graph 0, cl_showpos 0, hud_zombieteam 0
    P->>Y: cria a transmissão, com título e descrição
    Y-->>P: endereço de envio
    P->>C: inicia a captura (23:12:08)
    loop a cada 2 s
        C->>F: um segmento .ts
    end
    Note over F: cada segmento espera 1 min
    P->>E: abre o envio (23:13:11) e escreve o 1º segmento
    E->>Y: vídeo, 63 s atrasado
    loop a cada 1 min
        P->>S: GET /api/v1/matches?server=servidor-1
        S-->>P: as partidas do servidor
    end
    Note over P: um mapa terminou, espera o atraso
    P->>Y: título e descrição novos
    Note over P: MatchDetector, abaixo do mínimo pelo tempo de terminar
    P->>C: para a captura
    P->>J: quit
    Note over F: a fila continua saindo por cerca de 1 min
    P->>E: fecha o envio
    P->>Y: encerra a transmissão
```

## Os estados da sessão

O programa tem, a cada instante, exatamente um de quatro estados. Eles estão em [`SessionState.cs`](../../src/L4D2MatchStream/Sessions/Enums/SessionState.cs):

```csharp
public enum SessionState
{
    Idle,

    Starting,

    Live,

    Draining
}
```

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Starting: há partida e o site informou o endereço
    Starting --> Live: o jogo está no servidor e o mapa carregou
    Starting --> Idle: a partida acabou antes de o jogo entrar
    Starting --> Idle: StartTimeout (3 min) sem entrar
    Live --> Draining: a partida acabou
    Live --> Starting: o YouTube encerrou a transmissão no meio da partida
    Live --> Idle: o YouTube encerrou a terceira transmissão da partida
    Draining --> Idle: a fila esvaziou
    Draining --> Idle: prazo esgotado (atraso + 2 min)
    Live --> Idle: o programa foi parado (StopAsync)
    Starting --> Idle: o programa foi parado (StopAsync)
    Draining --> Idle: o programa foi parado (StopAsync)
```

| Estado | O que existe | O que o programa espera |
|---|---|---|
| `Idle` | Só o programa (e a Steam, parada) | Uma partida |
| `Starting` | O jogo, abrindo, entrando no servidor ou carregando o mapa | O jogo dizer que está no servidor **e** que o mapa já carregou |
| `Live` | Jogo, captura, fila e (depois de 1 min) envio | A partida acabar. Enquanto isso, vigia o jogo e a captura e, uma vez por minuto, pergunta ao YouTube se a transmissão continua no ar |
| `Draining` | Só a fila e o envio. Jogo e captura já fechados | A fila esvaziar |

Quem troca de estado é o `StreamDirector`, chamado uma vez por segundo pelo [`StreamWorker`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs):

```csharp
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
```

- `TickAsync` é **um passo**: olha o relógio, talvez pergunte ao site, e executa o que o estado atual pede.
- O `try/catch` é a rede de segurança do projeto inteiro: se um passo falha (o YouTube respondeu erro ou demorou demais, um arquivo sumiu), o erro vai para o log e **o laço continua**. O próximo passo tenta de novo, no mesmo estado. Só a parada do programa passa pelo filtro.
- `TickInterval` é 1 s. Nada no programa reage mais rápido que isso.

> 💡 **Analogia.** O diretor é um vigia fazendo ronda: a cada segundo ele olha o painel e decide se há algo a fazer. Ele não é acordado por eventos; ele **pergunta**. **Onde a analogia deixa de valer:** o vigia de verdade nota um alarme na hora. O diretor só nota na ronda seguinte, e algumas conferências (o jogo, a captura) ele só faz a cada 15 s.

---

## Passo a passo

### Passo 0 — Estado inicial: tudo parado, tudo pronto

O contêiner `servidor-1` está de pé há tempo. Dentro dele:

- a tela virtual `Xvfb :0` está ligada, vazia;
- o PulseAudio está ligado, em silêncio;
- a Steam está aberta e logada com a conta de transmissão, escondida (`steam -silent`);
- o programa está em `Idle`, dando um passo por segundo;
- **não há jogo e não há `ffmpeg`**; a pasta `/var/lib/match-stream/buffer` está vazia.

No servidor de jogo, o plugin `l4d2_broadcast_accounts` já leu do site que a conta de transmissão do Servidor 1 é `<SteamID64>` e criou para ela uma entrada de admin sem nenhuma permissão e com imunidade 101. Ele repete essa leitura quando os arquivos de configuração rodam, quando o servidor sai da hibernação e a cada 5 minutos. Desde a 1.2.0 ele também vigia a conta: se algo a põe num time, ela volta para os espectadores no frame seguinte; e, se ela ficar sozinha no servidor por `l4d2_broadcast_alone_timeout` segundos (600 por padrão), ele a desconecta.

O estado do diretor na memória:

```
State      = Idle
plan       = (o último plano de transmissão que o site entregou)
serverLive = (a última resposta do site sobre o servidor)
broadcast  = null
```

### Passo 1 — O programa pergunta ao site

O começo de todo passo é igual, em [`StreamDirector.TickAsync`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs). São **duas perguntas**, cada uma com o seu relógio:

```csharp
var now = time.GetUtcNow();

if (now >= nextPlan)
{
    plan = await hub.PlanAsync(cancellationToken) ?? plan;

    // Until the site answers once, it is asked again as often as the live state, not once in each step.
    nextPlan = now + (plan is null ? hubSettings.PollInterval : hubSettings.SettingsInterval);
}

if (now >= nextPoll)
{
    serverLive = plan is null ? null : await hub.LiveAsync(plan.Server, cancellationToken);
    detector.Observe(plan, serverLive, now);
    nextPoll = now + hubSettings.PollInterval;
}
```

**A primeira pergunta: como transmitir.** `hub.PlanAsync` faz `GET api/broadcast/settings`, mandando no cabeçalho `Authorization` a **chave de transmissão** (`Stream:Hub:Key`, no formato `<id público do servidor>:<segredo>`). O site reconhece, pela chave, **qual** servidor de jogo é, e devolve o **plano de transmissão** dele (valores do exemplo; o formato é o de [`tests/container/hub/api/broadcast/settings`](../../tests/container/hub/api/broadcast/settings)):

```json
{ "server": "servidor-1", "enabled": true, "title": "{campaign} {score} | {server}", "privacy": "Public", "minimumPlayers": 4, "startAfterSeconds": 30, "stopAfterSeconds": 300, "delayInSeconds": 60 }
```

| Campo | O que é | Onde é usado nesta jornada |
|---|---|---|
| `server` | O identificador público do servidor de jogo | Na segunda pergunta, na leitura das partidas, no endereço da descrição e no nome da chave de stream |
| `enabled` | A transmissão está ligada no site? | Passo 2 |
| `minimumPlayers`, `startAfterSeconds`, `stopAfterSeconds` | Quantos jogadores, e por quanto tempo, para começar e para terminar | Passos 2 e 11 |
| `delayInSeconds` | O atraso | Passo 6 |
| `title`, `privacy` | O molde do título e quem pode assistir | Passo 6 |

- `?? plan`: se o site **não respondeu** (ou recusou a chave), `PlanAsync` devolve `null` e o programa **fica com o último plano** que tinha.
- `nextPlan`: com um plano na mão, a pergunta se repete a cada `SettingsInterval` (1 min). Enquanto o site **nunca** respondeu, ela se repete a cada `PollInterval` (10 s).
- É por isso que uma mudança feita no site chega ao programa em até um minuto, sem reiniciar nada.

**A segunda pergunta: quem está jogando.**

- `nextPoll` segura a pergunta: mesmo com um passo por segundo, o site só é consultado a cada `PollInterval` (10 s por padrão).
- `plan is null ? null : ...`: sem plano, o programa nem sabe **qual** servidor perguntar. Nada começa.
- `hub.LiveAsync(plan.Server, ...)` faz `GET api/v1/servers/servidor-1`, sem chave (é a API pública), e devolve um `ServerLive`, ou `null` se algo falhou.
- `detector.Observe` recebe o plano e a resposta **mesmo quando são `null`**. Site fora do ar conta como "sem jogadores" (veja [E se o site cai?](#o-site-cai)).

A resposta do site tem esta forma (valores fictícios; o formato é o de [`tests/container/fixtures/playing.json`](../../tests/container/fixtures/playing.json)):

```json
{
  "server": { "publicId": "servidor-1", "name": "Servidor 1", "address": "<ip>:<porta>", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "configuration": "ZoneMod v2.9.2b", "maxPlayers": 30, "players": 1 },
  "survivors": [
    { "name": "Ana", "isBot": false, "isAdmin": false }
  ],
  "infected": [],
  "spectators": []
}
```

De tudo isso, o programa lê **sete** campos: `server.name` e `server.campaign` (para o título), `server.address` (para onde conectar), `server.state`, `server.configuration` (o modo de partida que o servidor carregou; desde 2026-12-25) e `isBot` de cada sobrevivente e de cada infectado. Os espectadores não são lidos: a própria conta de transmissão, quando entrar, não muda a contagem.

O `configuration` é o campo novo. Ele vem vazio enquanto o servidor ainda é o jogo puro, sem modo de partida carregado, e é isso que o passo 2 passou a olhar. Em [`ServerSummary.cs`](../../src/L4D2MatchStream/Hub/Models/ServerSummary.cs) ele é `public string? Configuration { get; init; }`.

Por um curto período, em 2026-12-24, essa resposta trouxe mais um campo, `"broadcast": { "delayInSeconds": 90 }`, com o atraso. No mesmo dia ele **saiu da API pública**: o atraso agora vem só no plano de transmissão.

### Passo 2 — O detector decide que é uma partida

[`MatchDetector.Observe`](../../src/L4D2MatchStream/Matches/MatchDetector.cs) é curto, e é a regra inteira:

```csharp
// A server that has not loaded its match mode yet is still the plain game, where the account that broadcasts would be given a survivor.
var playing = plan is not null && plan.Enabled && live is not null && live.Server.State == ServerState.Online && !string.IsNullOrEmpty(live.Server.Configuration) && live.HumanPlayers() >= plan.MinimumPlayers;

if (playing == IsActive)
{
    changingSince = null;

    return;
}

changingSince ??= now;

var seconds = IsActive ? plan?.StopAfterSeconds : plan?.StartAfterSeconds;
var wait = TimeSpan.FromSeconds(seconds ?? 0);

if (now - changingSince < wait)
    return;

IsActive = playing;
changingSince = null;
```

- `playing` é a foto do momento: há um plano, **a transmissão está ligada no site**, há resposta, o servidor está `Online`, **já carregou um modo de partida** e os humanos nos dois times somam pelo menos o mínimo do plano.
- `!string.IsNullOrEmpty(live.Server.Configuration)` é a condição nova, de 2026-12-25. `Configuration` é o modo de partida que o servidor carregou ("ZoneMod ...", por exemplo). Vazio ou ausente, o servidor ainda é o jogo puro, e a foto é `false`, tenha quantos jogadores tiver. O comentário acima da linha diz o porquê, e ele veio da primeira live de verdade: o programa entrou no servidor **antes** de o modo de partida carregar, o plugin da câmera ainda não estava carregado, e o jogo deu um sobrevivente à conta de transmissão. Ela apareceu como sobrevivente, com o placar aberto, por cerca de um minuto e meio. A consequência do outro lado: um servidor que **nunca** carrega um modo de partida nunca é transmitido. O teste novo é `AServerThatHasNotLoadedItsMatchModeHasNoMatch`. A correção foi publicada no mesmo dia (pull request #8) e vista num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum, o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s ([o relato](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).
- Se a foto **concorda** com o que o detector já achava (`playing == IsActive`), nada muda e o cronômetro `changingSince` é zerado.
- Se **discorda**, o cronômetro começa (só na primeira vez: `??=`).
- A mudança só é aceita quando a discordância dura `StartAfterSeconds` (para ligar) ou `StopAfterSeconds` (para desligar). Uma foto de volta ao normal no meio zera tudo.
- O detector não guarda configuração nenhuma: os números chegam a cada chamada, dentro do plano. Um administrador que muda "Jogadores necessários para transmitir" no site muda a regra na próxima leitura do plano.
- **Desligar a transmissão no site** é só mais um jeito de a foto virar `false`: a partida "acaba" depois de `StopAfterSeconds`, como quando os jogadores saem.

No teste, Ana estava no time dos sobreviventes e o mínimo havia sido reduzido. Passado o tempo de começar, `IsActive` virou `true`.

Na live de verdade de 2026-12-25, com o mínimo em 1 e os 30 s padrão para começar, o programa registrou o começo da partida cerca de **30 s** depois de o jogador entrar. Era o programa sem a condição do modo de partida, e foi aí que a conta entrou cedo demais.

> ⚠️ **Atenção.** `Observe` só roda quando o site é consultado. Com consulta a cada 10 s, os tempos reais são sempre "o configurado, arredondado para cima até a próxima consulta".

### Passo 3 — O jogo é aberto (**23:11:51**)

No passo seguinte, o estado é `Idle` e o detector diz que há partida. Roda `IdleAsync`:

```csharp
if (!detector.IsActive || serverLive is null || plan is null || !serverLive.Server.HasAddress())
    return;

// A match that used all its broadcasts waits for the next match: the game is not opened for a broadcast that cannot start.
if (broadcastsOfTheMatch >= plan.BroadcastsPerMatch())
    return;

server = serverLive.Server;
address = serverLive.Server.Address;

// The picture is chosen once for the whole broadcast: the game and the capture have to agree on its size.
video = plan.VideoOr(captureSettings.Video);
startCommands = gameSettings.StartCommands.Select(video.Fill).ToArray();

await game.StopAsync(cancellationToken);

StartGame();

deadline = now + gameSettings.StartTimeout;
nextCheck = now + gameSettings.CheckInterval;
State = SessionState.Starting;
```

- Sem endereço, não há para onde conectar: o programa espera. E não basta haver um texto: `HasAddress()` só aceita `host:porta` (letras, números, ponto e hífen, sem começar por hífen nem por ponto, dois-pontos e até cinco dígitos). Um endereço com espaço, aspas, ponto e vírgula ou quebra de linha **nunca chega ao jogo**, porque ele viraria comando na linha `+connect`; e, desde 2026-12-24, um que comece por hífen também não, porque o jogo o leria como uma opção de abertura ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)).
- O segundo `return` é de 2027-01-01, e numa partida comum nunca acontece: uma partida tem no máximo três transmissões (`plan.BroadcastsPerMatch()`: o número vem do site, e é três quando ele não diz outro), e a que já usou as três espera a partida seguinte com o jogo fechado ([passo 10](#passo-10--regime-a-partida-no-ar)).
- `server` e `address` são **guardados**. As reconexões usam esse endereço, mesmo que o site mude depois.
- `video` também é guardado, desde 2026-12-24. É o **vídeo da transmissão**: largura, altura, quadros por segundo e taxa de bits. Vem do plano (o que foi escolhido no site); o que o plano não trouxer vem de `Stream:Capture:Video`, nas configurações do programa (1280x720, 60, 6000). Ele é escolhido **uma vez**, aqui, e vale para o jogo, para a captura e para cada reinício dos dois até a transmissão acabar: a janela do jogo e a captura precisam concordar no tamanho. Cada número é preso entre um mínimo e um máximo (640x360 a 3840x2160, 15 a 60 quadros por segundo, 500 a 51000 kbit/s): um plano com um valor absurdo não chega à linha de comando do jogo nem à do `ffmpeg`.
- `startCommands` são os `Stream:Game:StartCommands` com os marcadores do vídeo trocados: comandos de console enviados **uma vez a cada abertura do jogo**, antes dos comandos de limpeza do passo 6. A imagem não define nenhum; a lista fica vazia.
- `game.StopAsync` antes de `StartGame` fecha um jogo que tenha sobrado de uma sessão anterior.
- `StartGame()` é um método do diretor com duas linhas: `game.Start(address, video)` e a anotação de que este jogo, por ser um programa novo, ainda não recebeu os `startCommands`. O passo 10 o usa de novo quando o jogo fecha no meio da partida.
- `deadline`: o jogo tem `StartTimeout` (3 min) para entrar no servidor. Desde 2026-12-25 esse prazo é renovado no passo 5, a cada conferência que encontra o jogo dentro do mapa.
- `nextCheck`: a primeira conferência será daqui a `CheckInterval` (15 s).

`GameClient.Start` monta a linha de comando trocando `{address}`, `{consolePort}`, `{clientPort}`, `{width}` e `{height}` nos argumentos de [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json). O que é executado hoje, com os padrões do site (1080p):

```
stream-game -novid -console -netconport 27999 -windowed -noborder -w 1920 -h 1080 -x 0 -y 0
            +rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033
            +mat_grain_scale_override 0 +mat_queue_mode 0 +crosshair 1 +volume 0.7 +voice_scale 1 +clientport 27667
            +connect <ip>:<porta>
```

No teste de 2026-12-23 o tamanho era fixo: `-w 1280 -h 720`, numa tela virtual do mesmo tamanho, sem `-x`, `-y` nem o argumento do granulado. O `+mat_queue_mode 0` é de 2026-12-25 e está na imagem em produção desde esse dia. O `+crosshair 1` é da noite do mesmo dia, também publicado. O `+clientport` é de 2026-12-26.

| Argumento | Para quê |
|---|---|
| `-novid` | Pula os vídeos de abertura |
| `-console` | Liga o console do jogo |
| `-netconport 27999` | Abre a **porta de console**: o programa vai mandar comandos por ela |
| `-windowed -noborder -w 1920 -h 1080` | Janela sem borda, do tamanho escolhido no site |
| `-x 0 -y 0` | A janela encosta no canto superior esquerdo da tela virtual, que tem sempre 1920x1080. A captura lê um retângulo a partir desse canto |
| `+mat_grain_scale_override 0` | Desliga o granulado de filme do jogo, que mais que dobra os bits que a imagem pede |
| `+mat_queue_mode 0` | Faz o jogo desenhar numa thread só. Com a escolha do próprio jogo (`-1`), ele desenhava cerca de 17 imagens novas por segundo no contêiner (desde 2026-12-25, publicado no mesmo dia) |
| `+crosshair 1` | Liga a mira. O jogo do contêiner de produção tinha `crosshair 0` salvo nas configurações dele, e a visão em primeira pessoa da transmissão saía sem mira; um argumento vale mais que o valor salvo (desde a noite de 2026-12-25) |
| `+volume 0.7 +voice_scale 1` | Deixa o som do jogo abaixo da voz dos jogadores no som da transmissão, sem cortar a voz. O jogo guarda `1.0` e `0.7` como padrão, e a voz saía baixa perto dos tiros e da música. `volume` é o volume geral do jogo e `voice_scale` multiplica só a voz. **O `voice_scale` não passa de 1**: a voz chega ao jogo já perto do máximo, e um multiplicador acima de 1 a corta no teto. Em 2026-12-26 ele foi posto em 2 e, à tarde, em 5, e a voz dos jogadores saiu com chiado na transmissão: numa gravação com 5, a voz de um jogador ficou mais da metade do tempo presa no teto, como uma onda quadrada ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)). Com `0.7` e `1`, o som do jogo cai cerca de 3 dB (numa live com 11 jogadores, `volume 0.5` o abaixou em cerca de 7 dB) e a voz não é cortada. Não foi medido se o `volume` abaixa a voz junto: se abaixa, o que põe a voz acima do padrão do jogo é só o `voice_scale` em 1 no lugar de 0,7, cerca de 3 dB. Os dois vão como argumento porque um argumento vale mais que o valor salvo, e o jogo salva o `volume` nas configurações dele |
| `+clientport 27667` | A porta de onde o jogo fala com o servidor. Cada contêiner tem a sua (`27667` no servidor-1, `27668` no servidor-2), para dois jogos da mesma casa não falarem com o mesmo endereço pela mesma porta (desde 2026-12-26) |
| `+rate`, `+cl_cmdrate`, `+cl_updaterate`, `+cl_interp_ratio`, `+cl_interp` | Configurações de rede. Com os padrões do jogo (*lerp* de 100 ms), o ZoneMod avisava "movido para espectador por lerp" |
| `+connect <ip>:<porta>` | Entra no servidor assim que o jogo abre |

E `stream-game` ([`game.sh`](../../deploy/docker/game.sh)) não pede nada à Steam. Ele entra na pasta do jogo, escreve os gráficos da imagem no arquivo de vídeo do jogo (`GAME_VIDEO_SETTINGS`: antisserrilhado 4x e filtro anisotrópico 16x; veja [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)) e roda o executável dentro do Steam Linux Runtime 1.0, por baixo do VirtualGL:

```sh
cd "$game"

set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"

if [ "$STREAM_GPU" = "1" ]; then
    set -- vglrun "$@"
fi

exec "$@" > "$log" 2>&1
```

(O trecho omite a escrita dos gráficos, que fica entre o `cd` e o `set`. O fim do script foi reescrito em 2026-12-24 para montar a linha de comando uma vez só; essa forma chegou à máquina com o deploy da noite de 2026-12-24. A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. A primeira partida de verdade transmitida depois desse deploy foi a de 2026-12-25. No teste desta jornada o comando executado era o mesmo, escrito numa linha: `exec vglrun "$runtime" ./hl2.sh -game left4dead2 -steam "$@"`. Veja [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#3-o-gamesh-stream-game).)

> ⚠️ **Atenção: o `+mat_queue_mode 0` veio da primeira live de verdade.** Em 2026-12-25 a imagem foi ao ar aos trancos: o jogo desenhava cerca de 17 imagens novas por segundo, com a captura a 60. A causa foi a fila de desenho em várias threads do jogo (`mat_queue_mode -1`, a escolha do próprio jogo) por baixo do VirtualGL, no contêiner; não a placa (13 % de uso), nem um limite de processador, nem o VirtualGL sozinho. Com `mat_queue_mode 0` posto à mão no console do jogo, foi para 53 a 59 e ficou. No código, o valor entrou nos argumentos de abertura do jogo, ao lado do argumento do granulado. Antes disso ele foi escrito como um par de `GAME_VIDEO_SETTINGS`; um teste mostrou que o jogo ignora o valor no `video.txt`, e o par saiu antes de qualquer publicação ([Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)). Antes de publicar, o argumento foi conferido numa cópia do jogo no Windows. A correção foi publicada no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([a medição](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). No teste em produção das 13:19 às 13:31, com um jogador de verdade, a imagem ficou entre 53 e 60 imagens por segundo. Uma partida inteira com o argumento: **não vista**.

No log do programa, às **23:11:51** (o formato das linhas é o real; o nome do servidor é fictício e o endereço foi trocado por `<...>`):

```
2026-12-23 23:11:51 info: L4D2MatchStream.Game.GameClient[0] The game was started to join <ip>:<porta>.
2026-12-23 23:11:51 info: L4D2MatchStream.Sessions.StreamDirector[0] A match started on Servidor 1. Joining <ip>:<porta>.
```

Estado: `Starting`.

### Passo 4 — No servidor de jogo: a conta vira espectadora

Enquanto o programa espera, a ação é toda do outro lado. O jogo carrega o mapa e conecta. Para o servidor, entrou um cliente qualquer. Quem o reconhece são os plugins:

1. **A Steam confirma a conta.** Antes disso, `L4D2Broadcast_IsBroadcastAccount` responde falso: o SteamID de um cliente só vale depois de confirmado.
2. **O `l4d2_stream_camera` age**, no temporizador de 1 s dele ([`l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp)):

```sourcepawn
// For the server a player is in the game while its game still loads the map. One sent back in at that moment stayed on the loading screen, or came back to a black picture: the account is made a caster only some seconds after its game says it is in.
bool isIn = g_fActiveSince[client] > 0.0 && now - g_fActiveSince[client] >= CASTER_DELAY;

if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && isIn && !IsClientCaster(client))
    ServerCommand("sm_caster #%d", GetClientUserId(client));

ShowVGUIPanel(client, WELCOME_PANEL, _, false);

// An older ready-up plugin has the same name and no way to hide its panel.
if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available && IsInReady())
    ToggleReadyPanel(false, client);

if (GetClientTeam(client) != TEAM_SPECTATOR)
{
    ChangeClientTeam(client, TEAM_SPECTATOR);
    continue;
}

Direct(client, tank, now);
```

- Se o modo de partida tem o sistema de casters e a conta ainda não é caster, o plugin a registra (`sm_caster`). Ao ser registrada, ela é **reconectada uma vez**, para que os addons dela possam carregar. Desde a 1.5.2 (noite de 2026-12-25), o registro espera o jogo da conta dizer que entrou e mais 10 s (`CASTER_DELAY`): mandada entrar de novo enquanto ainda carregava o mapa, ela ficava na tela de carregamento ou voltava com a imagem preta ([a espera antes do registro](../03-codigo/09-plugin-stream-camera.md#a-espera-antes-do-registro-152)).
- `ShowVGUIPanel(..., false)` esconde o painel de boas-vindas pelo lado do servidor.
- O `if` do `ToggleReadyPanel` é da versão 1.4.0 (2026-12-25). Enquanto o ready-up está ligado (`IsInReady()`), o plugin pede ao plugin do ready-up que esconda o painel dele da conta de transmissão. Só age com a ConVar `stream_camera_hide_ready_panel` em 1 (o padrão) e com o plugin do ready-up carregado. Desde a 1.5.1 (também de 2026-12-25), só age se esse plugin tem a função `ToggleReadyPanel`: um plugin de ready-up mais antigo tem o mesmo nome e não a tem, e com ele a chamada falhava a cada segundo. Na primeira live de verdade esse painel cobria a esquerda da imagem.
- Se a conta não está nos espectadores, vai para lá. O `continue` deixa a câmera para o segundo seguinte.
- `Direct` escolhe quem ela observa e de que jeito (primeira ou terceira pessoa). O segundo argumento, `tank`, é o Tank vivo, se houver um: ele ganha o foco em terceira pessoa. Desde a versão 1.6.0, um infectado é sempre observado em terceira pessoa.

Também desde a 1.4.0, há um segundo trabalho, feito **a cada frame do servidor** e não a cada segundo (`OnGameFrame` → `StayBehind`): quando a conta está em terceira pessoa, o plugin aponta a visão dela para **trás do jogador assistido**, girando com ele aos poucos e olhando 10° para baixo (`stream_camera_third_person_pitch`). O motivo: em terceira pessoa o jogo desenha a câmera para onde o próprio espectador olha, e ninguém mexe o mouse da conta de transmissão. Na primeira live de verdade, a câmera em terceira pessoa olhava para o chão e não acompanhava o jogador. Quando a câmera troca de jogador, ela vai para trás do novo de uma vez.

> ⚠️ **Atenção.** A versão 1.4.0 foi testada em 2026-12-25 num servidor local, com bots e um jogador de verdade no papel da conta de transmissão, no jogo puro e no ZoneMod: a câmera ficou atrás do jogador no ângulo configurado, e o painel do ready-up apareceu com a ConVar em 0 e sumiu com ela em 1. Ela chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a câmera foi vista em primeira e em terceira pessoa, e o painel do ready-up ficou escondido. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o relato](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

3. **Os outros plugins a ignoram.** A fila não a enfileira, o redirecionamento não a conta como "esperando vaga", o AFK não mexe nela, o confogl não confere os cvars dela.

No teste, a câmera ficou em Ana, com o texto "SPECTATING" do HUD de espectador na tela. Na live de verdade de 2026-12-25, com o plugin 1.3.0, a câmera foi com o jogador para o lado dos infectados na segunda metade, e o Tank ganhou o foco em terceira pessoa. No começo dela, antes de o modo de partida carregar, a conta apareceu como sobrevivente (o defeito do passo 2). Detalhes em [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md).

### Passo 5 — O programa percebe que o jogo entrou e que o mapa carregou

Quinze segundos depois de abrir o jogo, `StartingAsync` faz a primeira conferência, e repete a cada 15 s:

```csharp
if (now < nextCheck)
    return;

nextCheck = now + gameSettings.CheckInterval;

if (server is not null && plan is not null && await game.StateAsync(cancellationToken) == GameState.Playing)
{
    // A game that joined has the whole time again: a broadcast that is refused keeps it here, and a map that loads meanwhile is not a game that never joined.
    deadline = now + gameSettings.StartTimeout;

    await GoLiveAsync(server, plan, now, cancellationToken);

    return;
}
```

O `plan` que segue para `GoLiveAsync` é o plano de transmissão **deste instante**: é dele que saem o atraso, o molde do título e a privacidade da live (passo 6).

A linha `deadline = now + gameSettings.StartTimeout;` é de 2026-12-25. O prazo de 3 min do passo 3 era marcado uma vez só, quando o jogo era aberto. Se a criação da transmissão falha (passo 6), o estado continua `Starting`, e o prazo antigo vencia com o jogo **já dentro** do servidor: bastava uma conferência cair numa troca de mapa (`Loading`) para o programa fechar o jogo e abri-lo de novo. Foi o que a produção mostrou na noite de 2026-12-24, com o YouTube recusando a transmissão. Agora, toda conferência que encontra o jogo em `Playing` dá a ele os 3 min inteiros de novo. O teste é `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`. A correção foi publicada no mesmo dia (pull request #8). Fora o teste unitário, ela não foi vista: o teste de produção da tarde não passou por uma transmissão recusada.

`StateAsync` abre uma conexão TCP em `127.0.0.1:27999`, escreve **três** comandos, `status`, `getpos` e `name` (eram dois até a noite de 2026-12-25), e escuta a resposta por 2 s. A resposta vira um de três estados:

| O que veio na resposta | Estado (`GameState`) | Significa |
|---|---|---|
| A porta nem abriu, ou não há `hostname:` | `Offline` | O jogo não está num servidor |
| Há `hostname:`, mas `getpos` não respondeu ou respondeu a posição zero | `Loading` | Está no servidor, **ainda na tela de carregamento** |
| Há `hostname:` e uma posição, mas a linha da própria conta, na lista de jogadores do `status`, não diz `active` | `Loading` | Está entrando de novo, ou trocando de mapa |
| A conta está `active`, com uma posição, e é a **primeira** verificação que a encontra assim; ou a posição ainda é a mesma dessa primeira vez | `Loading` | O servidor já a lista como ativa, mas o jogo **ainda não desenhou** a partida |
| A posição **mudou** desde essa primeira vez, ou passou 1 minuto | `Playing` | Está dentro do mapa, desenhando |

> ⚠️ **Atenção: as três linhas do meio são da noite de 2026-12-25.** Até então, uma posição diferente de zero bastava. Em produção, um jogo mandado entrar de novo respondeu a posição **anterior** durante todo o carregamento, e apareceu como `active` de 14 a 16 s antes de desenhar: os comandos enviados nesses segundos deixaram a transmissão de uma partida nova inteira preta. A regra de hoje espera a posição da câmera **mudar** (ou 1 minuto, para a partida sem ninguém para assistir), e custa uma verificação a mais, 15 s. Uma troca de mapa durante uma transmissão não foi vista com a regra nova ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha) · [ponto de atenção 47](../06-pontos-de-atencao.md#47-o-jogo-aparece-como-ativo-no-servidor-antes-de-desenhar-a-partida)).

Só `Playing` leva adiante. Por que não basta o `hostname:`, como era em 2026-12-23? Porque o jogo responde ao console **uns 20 segundos antes** de sair da tela de carregamento. Na segunda rodada do teste, o `hostname:` apareceu **14 s** depois de o jogo abrir, e até os **33 s** o estado do próprio jogo era `spawning`, com a posição zerada. Quem começasse a capturar aos 14 s gravaria a tela de carregamento. Pior: o `gameui_hide` mandado durante o carregamento deixava a visão **preta**. A história inteira está em [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta).

> 💡 **Analogia.** É como ligar para alguém e fazer duas perguntas: "em que prédio você está?" e "em que sala?". Quem responde só a primeira ainda está no elevador. **Onde a analogia deixa de valer:** o programa não entende as respostas. Ele só procura pedaços de texto; não confere **qual** servidor é.

> ⚠️ **Atenção.** No teste de 2026-12-23 esta conferência ainda era só o `hostname:`, e por isso a captura daquele dia começou aos 17 s. Com o código de hoje, a virada para `Live` aconteceria na primeira conferência em que o mapa já estivesse carregado.

### Passo 6 — Nasce a transmissão e começa a captura (**23:12:08**)

Com o jogo dentro do mapa, `GoLiveAsync` faz seis coisas, nesta ordem:

```csharp
await SendCommandsAsync(cancellationToken);                                      // 1

if (broadcast is null)
{
    delay = current.Delay();                                                     // 2

    var description = journal.Open(playing, current, delay);                     // 3

    try
    {
        broadcast = await broadcasts.StartAsync(current, description, cancellationToken); // 4
    }
    catch
    {
        // Every attempt spends requests of the daily quota of YouTube, so a refused start waits before the next one.
        nextCheck = now + AppConsts.BroadcastRetryInterval;

        throw;
    }

    broadcastsOfTheMatch++;

    logger.LogInformation("The broadcast \"{Title}\" started. It reaches the viewers {Delay} late.", description.Title, delay);
}

await publisher.StopAsync(cancellationToken);

// The publisher empties the folder of the capture when it starts, so it goes first.
publisher.Start(broadcast.IngestUrl, delay);                                     // 5
encoder.Start(video);                                                            // 6

previousGameState = GameState.Playing;
nextCheck = now;
nextJoin = now;
State = SessionState.Live;
```

1. **A tela é limpa.** `SendCommandsAsync` envia pela porta de console os `StartCommands` (se este jogo ainda não os recebeu; a imagem não define nenhum) e depois os **comandos de conexão**, **antes** de a captura existir:

   | Comando | O que tira da tela |
   |---|---|
   | `hidepanel info` | O painel de boas-vindas do servidor (MOTD, *message of the day*), que cobria a imagem |
   | `gameui_hide` | O console e os menus |
   | `net_graph 0` | O gráfico de rede |
   | `cl_showpos 0` | As coordenadas do jogador |
   | `hidepanel specgui` | O painel de espectador do jogo: as faixas cinzas no alto e embaixo, e o nome de quem a câmera segue |
   | `hud_zombieteam 0` | A fila de infectados do próprio jogo, embaixo, que a [HUD da transmissão](../03-codigo/14-hud-da-transmissao.md) já mostra no alto |

2. **O atraso.** Vem do plano (`current` é o plano de transmissão; `DelayInSeconds` é o "Atraso da transmissão, em segundos" do site, 60 quando o campo está vazio). `BroadcastPlan.Delay()` ainda o limita a ficar entre 60 e 900 segundos (`Math.Clamp` com `MinimumDelaySeconds` e `MaximumDelaySeconds`; até 2026-12-24 essa conta estava escrita aqui, no diretor), e ele **fica fixo** até a transmissão terminar.
3. **O título e a descrição.** `journal.Open` guarda o plano e devolve o primeiro texto. Com os dados acima e o molde do plano (o padrão é `{campaign} {score} | {server}`): `Dark Carnival | Servidor 1`. Ainda não há placar: nenhum mapa terminou. A descrição, por enquanto, tem só o nome do servidor e o endereço da página dele no site. Tudo sobre isso em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).
4. **A transmissão.** `broadcasts.StartAsync` devolve o **endereço de envio**. No teste (`Kind = Rtmp`), é só o endereço configurado. Com `Kind = YouTube`, são quatro etapas: pedir ao **site** um token de acesso ao canal (`POST api/broadcast/youtube-token`, com a chave de transmissão; é o site que troca o *refresh token* no Google), achar (ou criar) no canal a **chave de stream** que tem como nome o identificador público do servidor, criar a live com o título, a descrição e a privacidade do plano, e ligar uma à outra. Contra o serviço real, deu certo pela primeira vez em 2026-12-25: a transmissão foi criada cerca de 1 min depois de o jogo ser aberto.
5. **A fila.** `publisher.Start` esvazia a pasta de buffer, cria uma fila nova com o atraso escolhido e dispara a tarefa que vai vigiar a pasta. Ainda não há nada para enviar.
6. **A captura.** `encoder.Start(video)` inicia o `ffmpeg` nº 1, com o mesmo `video` que abriu o jogo no passo 3.

O plano usado é o que o programa tinha **neste instante**. O atraso, o molde do título e a privacidade ficam com a transmissão até o fim: uma mudança feita no site durante a partida só vale para a transmissão seguinte. O vídeo também, e ele foi fixado ainda antes, quando o jogo foi aberto.

O `if (broadcast is null)` existe para o dia em que o passo 5 ou o 6 falha: a transmissão já criada fica guardada, e a tentativa seguinte **a reaproveita** em vez de criar outra no canal.

O `try`/`catch` em volta do passo 4 não trata o erro, só marca a hora: se a criação falha, a próxima tentativa fica para daqui a um minuto (`BroadcastRetryInterval`), e o erro segue para o `StreamWorker` ([E se o YouTube recusa?](#o-youtube-recusa-criar-a-transmissão)).

A linha `broadcastsOfTheMatch++`, de 2027-01-01, conta as transmissões desta partida, e só roda depois de uma criação que deu certo. Uma partida tem no máximo três ([passo 10](#passo-10--regime-a-partida-no-ar)).

No teste de 2026-12-23 a ordem era outra: a captura começava primeiro e os comandos de limpeza só iam um passo depois, de modo que os primeiros segundos gravados podiam mostrar o painel ou o console. Na segunda rodada, com o código de hoje, o **primeiro quadro capturado já era do jogo**, sem tela de carregamento e sem console.

A linha de comando da captura, montada por [`CaptureEncoder.Start`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) com os argumentos da imagem e o vídeo padrão do site (1080p a 60, 12000 kbit/s):

```
ffmpeg -hide_banner -loglevel warning -nostats
       -thread_queue_size 1024 -f pulse -i stream.monitor
       -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1920x1080 -draw_mouse 0 -i :0
       -vf eq=gamma=1.45
       -c:v h264_nvenc -preset p6 -g 120 -forced-idr 1 -b:v 12000k -maxrate 12000k -bufsize 24000k -pix_fmt yuv420p
       -c:a aac -b:a 160k -ar 48000
       -force_key_frames expr:gte(t,n_forced*2)
       -f segment -segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity -segment_time 2
       /var/lib/match-stream/buffer/0001-%06d.ts
```

| Linha | O que faz |
|---|---|
| `-f pulse -i stream.monitor` | Entrada de **som**: tudo o que foi tocado no dispositivo falso `stream` |
| `-f x11grab ... -i :0` | Entrada de **vídeo**: o retângulo da janela do jogo na tela virtual, 60 vezes por segundo, sem o cursor. O ritmo e o tamanho vêm do site |
| `-vf eq=gamma=1.45` | Clareia a imagem antes de comprimir, porque os mapas noturnos saíam escuros demais na live ([ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md)) |
| `-c:v h264_nvenc ...` | Codifica o vídeo em H.264 **na placa de vídeo**, a 12000 kbit/s. A taxa vem do site; no teste de 2026-12-23 era fixa em 6000 kbit/s, com `-preset p4` e 1280x720 ([Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)) |
| `-c:a aac ...` | Codifica o som em AAC, 160 kbit/s, 48 kHz |
| `-force_key_frames expr:gte(t,n_forced*2)` | Força um **quadro-chave** a cada 2 s, para cada segmento começar num quadro que se decodifica sozinho |
| `-f segment ... -segment_time 2` | Corta a saída em arquivos MPEG-TS de 2 s |
| `0001-%06d.ts` | O nome: `0001` é a **rodada** da captura; `%06d` é o número do segmento |

> ⚠️ **Atenção.** O som vem **antes** do vídeo na linha de comando, e isso não é estilo. Com o vídeo antes, o `ffmpeg` duplicava e descartava cerca de 20% dos quadros. Com o som antes e `-thread_queue_size 1024` em cada entrada: nenhum quadro duplicado, 60 quadros por segundo. Veja [Captura](../03-codigo/04-captura.md).

No log, às **23:12:08**:

```
2026-12-23 23:12:08 info: L4D2MatchStream.Capture.CaptureEncoder[0] The capture was started.
2026-12-23 23:12:08 info: L4D2MatchStream.Sessions.StreamDirector[0] The broadcast "Servidor 1 - Dark Carnival - 2026-12-23 23:12" started. It reaches the viewers 00:01:00 late.
```

As duas linhas acima são as do teste de 2026-12-23, com o título daquele dia. Com o código de hoje a linha da transmissão vem **antes** da linha da captura, e o título seria `Dark Carnival | Servidor 1`.

Entre o jogo aberto (23:11:51) e a captura (23:12:08) passaram-se **17 s**. Com o `CheckInterval` padrão, a conta fechava: 15 s até a primeira conferência, mais os 2 s em que o programa escuta a resposta do console. Era o programa de 2026-12-23, que se contentava com o `hostname:`. Hoje ele espera o mapa carregar: pela medição da segunda rodada (mapa carregado aos 33 s), a virada cairia na conferência dos 30 s ou na dos 45 s, conforme o instante em que o carregamento termina. Essa última conta é feita sobre o código, não é uma medição.

Estado: `Live`. Na memória:

```
State             = Live
broadcast         = { IngestUrl = "<endereço de envio>" }
delay             = 00:01:00
previousGameState = Playing
nextCheck         = agora        ← a próxima conferência é já no passo seguinte
```

### Passo 7 — A primeira ronda, um segundo depois

`GoLiveAsync` deixou `nextCheck = now` de propósito. Um segundo depois, o primeiro passo em `Live` já faz a ronda completa (a do [passo 10](#passo-10--regime-a-partida-no-ar)): confere a captura, pergunta o estado ao jogo e chama o diário do título.

```csharp
var state = await game.StateAsync(cancellationToken);

if (state == GameState.Playing)
    await SendCommandsAsync(cancellationToken);
```

É o começo de `WatchGameAsync`, a parte da ronda que cuida do jogo. O jogo está em `Playing`, então os comandos de limpeza **são mandados de novo**, um segundo depois dos de `GoLiveAsync`, e voltam a ser a cada ronda. Até 2026-12-24 a condição era `state == GameState.Playing && gameState != GameState.Playing`: os comandos só iam quando o jogo **passava a** `Playing` vindo de outro estado, e esta primeira ronda não os mandava.

> ⚠️ **Atenção.** Os comandos de limpeza são do **cliente** e valem para o que está na tela naquele momento. Um mapa novo traz o painel de boas-vindas de volta, e o servidor pode abri-lo depois de o jogo já estar nele; por isso, desde 2026-12-24, eles são repetidos **a cada verificação** (15 s) enquanto o jogo está no servidor (testes `TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer` e `TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading`).

### Passo 8 — O minuto de espera

Daqui em diante, a cada 2 s aparece um arquivo novo na pasta:

```
/var/lib/match-stream/buffer/
  0001-000000.ts     ← pronto
  0001-000001.ts     ← pronto
  0001-000002.ts     ← sendo escrito agora
```

A tarefa do `DelayedPublisher` olha a pasta quatro vezes por segundo e entrega a lista à fila. [`SegmentQueue.Accept`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs):

```csharp
var completed = finished ? files.Count : files.Count - 1;

for (var index = 0; index < completed; index++)
{
    var path = files[index];

    if (string.CompareOrdinal(path, lastPath) <= 0)
        continue;

    var segment = new Segment
    {
        Path = path,
        CompletedAt = now
    };

    segments.Enqueue(segment);
    lastPath = path;
}
```

- `files.Count - 1`: enquanto a captura roda, **o arquivo mais novo ainda está sendo escrito** e fica de fora. Um arquivo só está "pronto" quando aparece o seguinte.
- `CompareOrdinal(path, lastPath) <= 0`: o que já foi aceito não entra de novo. Os nomes crescem em ordem alfabética, então basta lembrar o último.
- `CompletedAt = now`: a hora em que o programa **viu** o segmento pronto. O atraso é contado daqui.

Durante um minuto a fila só cresce. Nada sai da máquina. Ao fim dele há cerca de 30 arquivos, uns 46 MB.

### Passo 9 — O primeiro segmento vence (**23:13:11**)

Quando `CompletedAt + Delay <= now` para o segmento mais antigo, `TryTakeDue` o tira da fila. É a primeira vez que há algo para enviar, e só agora o `ffmpeg` nº 2 é iniciado, por `DelayedPublisher.OutputAsync`:

```
ffmpeg -hide_banner -loglevel warning -nostats
       -f mpegts -i pipe:0
       -c copy -bsf:a aac_adtstoasc
       -flvflags aac_seq_header_detect -f flv
       <endereço de envio>
```

| Trecho | O que faz |
|---|---|
| `-f mpegts -i pipe:0` | Lê MPEG-TS da entrada padrão. É o programa que escreve ali |
| `-c copy` | **Não recodifica.** O vídeo e o som passam como estão |
| `-bsf:a aac_adtstoasc` | Ajusta o empacotamento do som AAC para o formato de saída |
| `-flvflags aac_seq_header_detect` | Faz o FLV **começar** já com a descrição do som (AAC-LC, 48 kHz, estéreo). Entrou em 2026-12-27; a live deste exemplo ainda não o tinha, e o YouTube lia o som dela na frequência errada ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)) |
| `-f flv <endereço>` | Empacota em FLV e envia por RTMP |

O programa lê o arquivo inteiro, escreve os bytes na entrada do `ffmpeg` em 8 fatias espaçadas ao longo de 2 s (para o vídeo sair no ritmo em que foi gravado) e, só depois de escrever tudo, **apaga o arquivo**.

No log, às **23:13:11**:

```
2026-12-23 23:13:11 info: L4D2MatchStream.Publishing.DelayedPublisher[0] The stream was opened.
```

São **63 s** depois do início da captura, e não 60: o primeiro segmento só fica "pronto" quando o segundo começa (2 s), e há o tempo de o `ffmpeg` da captura arrancar. Na live de verdade de 2026-12-25, com 60 s de atraso, o envio abriu cerca de 1 min depois de a transmissão ser criada.

O que foi medido no teste, olhando o que chegava ao servidor RTMP:

- um quadro do vídeo mostrava o relógio do painel do jogo **63 s atrás** da tela ao vivo;
- vídeo H.264 1280x720 e som AAC 48 kHz, com o som do jogo;
- a câmera em Ana.

A partir daqui a fila fica em equilíbrio: a cada 2 s entra um segmento novo e sai o que completou um minuto.

### Passo 10 — Regime: a partida no ar

Durante a partida, três coisas acontecem em ritmos diferentes.

**A cada 1 s**, no servidor de jogo, o plugin da câmera confere a conta: continua nos espectadores? Está na hora de trocar de jogador? Enquanto nada acontece, a troca automática acontece a cada 15 a 30 s, com 30% de chance de mostrar um infectado e, quando o escolhido é um sobrevivente, 30% de chance de terceira pessoa (desde a versão 1.6.0, um infectado é sempre mostrado em terceira pessoa). Ninguém no servidor escolhe quem ela mostra. Desde a versão 1.4.0, **a cada frame** o plugin também mantém a câmera de terceira pessoa atrás do jogador (passo 4). Desde a versão `1.5.0`, quando algo acontece (um infectado ataca, um sobrevivente é agarrado ou cai, o Tank está vivo), o diretor do plugin leva a câmera para lá ([A ação: o interesse de cada jogador](../03-codigo/09-plugin-stream-camera.md#a-ação-o-interesse-de-cada-jogador)). As duas versões chegaram aos servidores de jogo na tarde de 2026-12-25, e o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). O diretor foi testado num servidor local com bots, pelo registro das decisões dele. Em produção, um caso foi visto, no segundo teste da tarde desse dia, com um jogador: a câmera foi para o jogador que atirava ([o relato](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). A imagem dos cortes numa partida de verdade, com os dois times, não foi vista.

**A cada 10 s**, o programa pergunta ao site, e o detector confirma que a partida continua.

**A cada 15 s**, `LiveAsync` faz a ronda de vigilância:

```csharp
if (!encoder.IsCapturing())
{
    await encoder.StopAsync(cancellationToken);

    encoder.Start(video);
}

await WatchGameAsync(now, cancellationToken);

if (broadcast is not null)
{
    await journal.FollowAsync(broadcast, serverLive, cancellationToken);
    await announcer.FollowAsync(broadcast, cancellationToken);
}

if (announcer.IsOver)
    await StartOverAsync(now, cancellationToken);
```

A parte do jogo tem um método só dela, `WatchGameAsync` (desde 2026-12-24; antes as linhas estavam soltas dentro de `LiveAsync`):

```csharp
var state = await game.StateAsync(cancellationToken);

if (state == GameState.Playing)
    await SendCommandsAsync(cancellationToken);

// A game that has just left the server can be changing maps: it gets one check to come back by itself.
if (state == GameState.Offline && previousGameState != GameState.Offline && game.IsRunning)
    nextJoin = now + gameSettings.CheckInterval;

// A server that lost its match mode is the plain game again, where the account that broadcasts would take the place of a player. A site that does not answer says nothing about the server.
var isThePlainGame = serverLive is not null && string.IsNullOrEmpty(serverLive.Server.Configuration);

if (state == GameState.Offline && now >= nextJoin && !isThePlainGame)
{
    await RejoinAsync(cancellationToken);

    nextJoin = now + gameSettings.JoinTimeout;
}

previousGameState = state;
```

- **A captura está viva?** `IsCapturing` é falso se o `ffmpeg` morreu **ou** se nenhum segmento novo apareceu em 15 s. Nesse caso, ela é reiniciada.
- **O jogo está no mapa?** Em toda ronda com o jogo em `Playing`, os comandos de limpeza são enviados outra vez (e os `StartCommands`, se o jogo foi aberto de novo e ainda não os recebeu).
- **Está carregando um mapa?** `Loading` **não** é "fora do servidor". O programa não manda reconectar; só espera. É o que acontece numa troca de mapa.
- **Caiu, mas o jogo está aberto?** Ganha **uma conferência** para voltar sozinho (a reconexão do caster, por exemplo).
- **Não voltou?** `RejoinAsync` manda `connect <endereço>` pelo console, ou abre o jogo de novo se ele fechou. Depois espera `JoinTimeout` (90 s) antes de tentar outra vez. A exceção, de 2026-12-25: se o site mostra o servidor sem modo de partida (`configuration` vazio), o programa não manda a conta de volta, porque no jogo comum ela tomaria o lugar de um jogador; um site que não responde não conta como isso.
- **O título e a descrição.** `journal.FollowAsync` vem depois do jogo. Veja abaixo.
- **O vídeo no ar, dito ao site.** `announcer.FollowAsync` é o último passo da ronda, e é da noite de 2026-12-25: a live e os testes da tarde contados nesta página não passaram por ele. Foi publicado e visto em produção nessa noite ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). O anunciador pergunta ao YouTube se a transmissão já está tocando (ela foi criada no passo 6, mas o vídeo só chega lá no passo 9). Da primeira resposta `live` em diante, pede ao YouTube que o vídeo possa tocar em outros sites (a cada anúncio, no máximo cinco vezes, até ele aceitar) e diz ao site qual é o vídeo, para o site mostrá-lo na página ao vivo do servidor. Como ele só age de 20 em 20 s e a ronda é de 15 em 15, o aviso sai a cada 30 s ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)).
- **O YouTube encerrou a transmissão?** As duas últimas linhas são desta revisão. Com a transmissão no ar, o anunciador segue perguntando ao YouTube, uma vez por minuto. O YouTube encerra sozinho uma transmissão que fica sem receber vídeo, e ela não volta a tocar; quando a resposta é `complete`, `StartOverAsync` registra um erro, para a captura e o envio, encerra a transmissão antiga e volta a sessão a `Starting`. Um segundo depois a partida segue numa **transmissão nova**, criada como no passo 6, com o jogo ainda aberto ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)). Nenhuma das lives contadas nesta página passou por isso. Foi **visto no YouTube de verdade em 2027-01-01**, numa live de teste: o programa soube do encerramento 2 min 11 s depois de o vídeo parar de chegar, e a transmissão nova foi criada 16 s depois ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)).
- **E se isso se repetir?** Desde 2027-01-01 há um limite: uma partida tem no máximo três transmissões, a primeira e mais duas abertas assim (o número vem do site, campo **Transmissões por partida, no máximo** da transmissão do servidor, de 1 a 10; três é o padrão). Quando o YouTube encerra a terceira, `StartOverAsync` registra outro erro, fecha tudo (o jogo também) e a sessão volta a `Idle`: o resto da partida não é transmitido, e a partida seguinte é transmitida de novo. Sem o limite, um envio que cai e volta sem parar abriria uma transmissão atrás da outra, cada uma gastando a cota diária do YouTube e deixando um vídeo curto no canal ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)). Visto na mesma live de teste, com o limite em 2 no site.

Fora os dois últimos casos, nada disso interrompe a captura nem o envio. Enquanto o jogo tenta voltar, o que vai ao ar (um minuto depois) é o que estiver na tela.

Na segunda rodada do teste, uma rodada entrando ao vivo (`sm_forcestart`) e uma troca de mapa (`changelevel`) mantiveram a conta conectada como espectadora, **sem reconexão**, com a câmera nos jogadores. Na live de verdade de 2026-12-25, uma troca de mapa também manteve a live no ar.

**A cada 1 min**, dentro dessa ronda, o diário lê as partidas do servidor no site (`GET /api/v1/matches?server=servidor-1`). Quando um mapa termina, o placar novo entra no título e o jogo ganha um bloco na descrição:

```text
Dark Carnival 812 x 640 | Servidor 1
```

Mas não na hora: a mudança espera **o mesmo atraso do vídeo** antes de ir ao YouTube, para o título não contar o fim de um mapa que o público ainda não viu. No log, quando ela vai:

```
... info: L4D2MatchStream.Broadcasts.BroadcastJournal[0] The title of the broadcast became "Dark Carnival 812 x 640 | Servidor 1".
```

(Linha ilustrativa: o formato é o do código, o nome do servidor é fictício.) Com `Kind = Rtmp` a linha também aparece, mas nada é enviado: um servidor RTMP não tem título. Na segunda rodada, com um atraso de 90 s vindo do site de mentira, o título mudou 2 min 34 s depois de a transmissão entrar no ar: 1 min até as partidas serem lidas, mais os 90 s.

Contra o YouTube de verdade, em 2026-12-25, a mudança de título foi vista uma vez: o título ganhou o nome da campanha alguns minutos depois do começo da live. O placar no título depois do fim de um mapa e o conteúdo da descrição não foram relatados nessa live: no YouTube real, continuam **não testados**.

### Passo 11 — A partida acaba

No teste, o JSON do site de mentira foi trocado por um sem jogadores. O detector passou a ver `playing = false`, discordando de `IsActive = true`, e o cronômetro do tempo de terminar começou (era a configuração `StopAfter` do programa; hoje é `StopAfterSeconds`, do plano). Com 20 s, a captura parou **25 s** depois da troca: os 20 s mais a espera até a consulta seguinte ao site.

Na live de verdade de 2026-12-25, com os 300 s padrão: o último jogador saiu às **10:48:06**, e às **10:53:00** o programa registrou o fim da partida, parou a captura e fechou o jogo (os 300 s sem jogadores).

O primeiro bloco de `LiveAsync` trata disso, chamando `StartDrainingAsync`:

```csharp
if (!detector.IsActive)
{
    await StartDrainingAsync(now, cancellationToken);

    return;
}
```

```csharp
private async Task StartDrainingAsync(DateTimeOffset now, CancellationToken cancellationToken)
{
    await encoder.StopAsync(cancellationToken);
    await game.StopAsync(cancellationToken);

    publisher.Complete();

    deadline = now + delay + AppConsts.DrainGrace;
    State = SessionState.Draining;

    logger.LogInformation("The match ended. The broadcast goes on until what was captured is sent.");
}
```

1. **`encoder.StopAsync`** escreve `q` na entrada do `ffmpeg` nº 1 (a tecla de sair), para ele fechar o último arquivo direito. Se não sair em 10 s, é morto.
2. **`game.StopAsync`** manda `quit` pela porta de console e espera até 10 s. O que sobrar com o nome `hl2_linux` é morto.
3. **`publisher.Complete()`** avisa a fila de que não virão mais arquivos. A partir daí, o arquivo mais novo também conta como pronto.
4. **`deadline`**: a fila tem o atraso desta transmissão + 2 minutos para esvaziar.

No log:

```
... info: L4D2MatchStream.Capture.CaptureEncoder[0] The capture was stopped.
... info: L4D2MatchStream.Game.GameClient[0] The game was closed.
... info: L4D2MatchStream.Sessions.StreamDirector[0] The match ended. The broadcast goes on until what was captured is sent.
```

Estado: `Draining`. Para os jogadores, a conta de transmissão saiu do servidor. Para o público, **nada mudou ainda**: ele está vendo o que aconteceu um minuto atrás.

### Passo 12 — A fila esvazia

O envio continua exatamente como antes: cada segmento sai quando completa um minuto. Só que agora não entram segmentos novos. No teste, a transmissão seguiu por cerca de **64 s** depois de a captura parar. Na live de verdade de 2026-12-25 foram **67 s**: o fim da partida foi registrado às 10:53:00, e o fim da transmissão, às **10:54:07** (os 60 s de atraso saindo).

Quando a fila fica vazia, o `DelayedPublisher` marca `drained = true`, e `DrainingAsync` fecha a sessão:

```csharp
if (!publisher.IsDrained && now < deadline)
{
    if (broadcast is not null)
    {
        await journal.FollowAsync(broadcast, null, cancellationToken);
        await announcer.FollowAsync(broadcast, cancellationToken);
    }

    return;
}

await StopAsync(cancellationToken);

logger.LogInformation("The broadcast ended.");
```

`StopAsync` é o método público do diretor, o mesmo que a parada do programa usa. Desde 2026-12-24 todo fim de sessão passa por ele (antes, este trecho repetia as últimas linhas dele):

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

- Enquanto a fila sai, o diário continua trabalhando (`journal.FollowAsync`): uma mudança de título que ainda esperava o atraso é escrita quando vence.
- O anunciador também continua (`announcer.FollowAsync`, desde a noite de 2026-12-25): o público ainda vê o último minuto, e o site segue sendo avisado do vídeo no ar, agora a cada 20 s.
- `encoder.StopAsync` e `game.StopAsync` não têm o que fazer aqui: a captura e o jogo já foram parados no passo 11.
- `publisher.StopAsync` fecha a entrada do `ffmpeg` nº 2, que termina o envio e sai.
- As três paradas estão num `try`, e o `EndBroadcastAsync` no `finally` dele: se uma delas falhar, a transmissão é encerrada mesmo assim ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#a-parada-do-programa-stopasync)).
- `EndBroadcastAsync` primeiro fecha o diário (`journal.CloseAsync`): ele lê as partidas uma última vez e escreve **na hora** o último resultado, sem esperar o atraso, porque o público já viu tudo. Desde a noite de 2026-12-25, fecha em seguida o anunciador (`announcer.CloseAsync`), que diz ao site que a transmissão saiu do ar. Depois encerra a transmissão. Com `Kind = Rtmp` não há o que encerrar. Com `Kind = YouTube`, era uma chamada que passava a live para `complete`; funcionou contra o YouTube real em 2026-12-25, e a gravação (56 min) ficou no canal. Hoje são duas: o programa primeiro pergunta em que estado a transmissão está, e só então pede o `complete` (ela está no ar), apaga a transmissão (ela nunca entrou no ar) ou não pede nada (o YouTube já a encerrou). A pergunta antes do fim e o apagar só rodaram em testes unitários ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#endasync-duas-ou-três-requisições)). Se o YouTube recusar ou demorar demais (mais de 30 s), o aviso vai para o log e a sessão termina do mesmo jeito: o serviço do YouTube transforma as duas coisas no mesmo erro, e o diretor tem um `catch` só.
- O `now < deadline` é a saída de emergência: se o envio emperrou e a fila não esvazia, a sessão termina depois do atraso + 2 min de qualquer maneira.
- Ao fechar o envio, o `ffmpeg` nº 2 pode escrever dois avisos, `Failed to update header with correct duration` e `Failed to update header with correct filesize`. Foram os únicos avisos do log da live de 2026-12-25, e são esperados: numa saída FLV ao vivo não há como voltar ao começo para corrigir o cabeçalho.
- Ao abrir o envio, desde 2026-12-27, o `ffmpeg` nº 2 escreve um terceiro aviso, também esperado: `AAC sequence header: 11 90.` É a descrição do som que ele pôs no começo do FLV ([ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#o-segundo-ffmpeg-o-envio)).

> ⚠️ **Atenção.** O último resultado pode **faltar** na descrição. O site só recebe o último mapa de um jogo quando a rodada seguinte começa. Se todos saírem do servidor logo depois da final, a leitura de fechamento ainda não encontra esse mapa.

Estado: `Idle`.

### Passo 13 — A limpeza

Conferido no fim do teste:

| O quê | Como ficou |
|---|---|
| O jogo | Fechado |
| O `ffmpeg` da captura | Encerrado |
| O `ffmpeg` do envio | Encerrado |
| A pasta `/var/lib/match-stream/buffer` | **Vazia**: cada segmento foi apagado ao ser enviado |
| A Steam | Aberta e logada, como no passo 0 |
| O programa | Em `Idle`, perguntando ao site |

O contêiner está de volta ao passo 0. Uma partida nova ganha uma sessão nova: outra transmissão, outro título, e os segmentos passam a se chamar `0002-...` (a rodada da captura cresce a cada vez que o `ffmpeg` nº 1 é iniciado).

---

## Linha do tempo resumida

| Quando | O que acontece | Quem | Estado |
|---|---|---|---|
| Antes | Contêiner de pé, Steam logada, programa lendo o plano de transmissão a cada 1 min e perguntando quem está no servidor a cada 10 s | Programa | `Idle` |
| T − tempo de começar | A transmissão está ligada no site e ele passa a mostrar jogadores suficientes; o cronômetro começa | `MatchDetector` | `Idle` |
| **23:11:51** | O jogo é aberto com `+connect` | `GameClient.Start` | `Starting` |
| Em seguida | O jogo carrega, conecta; a conta vira caster e espectadora; a câmera escolhe um jogador | Jogo, plugins | `Starting` |
| ≈ 23:12:06 (calculado: 15 s depois) | Primeira conferência pela porta de console (em 2026-12-23, só `status`; hoje, `status` + `getpos` + `name`, repetida a cada 15 s até o mapa carregar e o jogo desenhar a partida) | `GameClient.StateAsync` | `Starting` |
| **23:12:08** | A tela é limpa, a transmissão é criada com título e descrição, a fila é zerada, a captura começa (nessa ordem, no código de hoje) | `GoLiveAsync` | `Live` |
| A cada 2 s | Um segmento novo na pasta | `ffmpeg` nº 1 | `Live` |
| **23:13:11** (63 s depois) | O primeiro segmento vence; o envio é aberto; o vídeo começa a chegar | `DelayedPublisher` | `Live` |
| Durante a partida | Ronda a cada 15 s; câmera trocando | `LiveAsync`, plugin | `Live` |
| A cada mapa que termina (não ocorreu no teste de 2026-12-23) | As partidas são lidas no site; um atraso depois, o título e a descrição mudam | `BroadcastJournal` | `Live` |
| Depois de o YouTube responder que a transmissão está no ar, e até a fila esvaziar (desde a noite de 2026-12-25; os horários não foram medidos) | O YouTube é pedido para deixar o vídeo tocar em outros sites, até aceitar (no máximo cinco vezes). O site é avisado de qual vídeo está no ar, a cada 30 s na partida e a cada 20 s na drenagem; no fim, de que a transmissão acabou | `BroadcastAnnouncer` | `Live`, `Draining` |
| Fim: o site deixa de mostrar jogadores (ou a transmissão é desligada no site) | O cronômetro do tempo de terminar começa | `MatchDetector` | `Live` |
| 25 s depois (no teste) | Captura parada, jogo fechado, fila avisada | `LiveAsync` → `StartDrainingAsync` | `Draining` |
| Cerca de 64 s depois (no teste) | A fila esvazia; o envio fecha; o último título é escrito; a transmissão é encerrada | `DrainingAsync` → `StopAsync` | `Idle` |

Com os valores **padrão** do site, os intervalos seriam outros: 30 s de espera para começar e 5 minutos sem jogadores para terminar. O minuto de atraso é o mesmo.

Foi o que a live de verdade de 2026-12-25 mostrou, em produção e no YouTube real:

| Quando (2026-12-25) | O que aconteceu | Estado |
|---|---|---|
| Cerca de 30 s depois de o jogador entrar | O programa registrou o começo da partida e abriu o jogo | `Starting` |
| Cerca de 1 min depois | A transmissão foi criada no YouTube | `Live` |
| Cerca de 1 min depois disso | O envio abriu: o vídeo começou a chegar (o atraso) | `Live` |
| Alguns minutos depois | O título ganhou o nome da campanha | `Live` |
| **10:48:06** | O último jogador saiu | `Live` |
| **10:53:00** | Fim da partida no log; captura parada, jogo fechado (os 300 s sem jogadores) | `Draining` |
| **10:54:07** | Fim da transmissão no log (os 60 s de atraso saindo) | `Idle` |

Os defeitos que essa live mostrou, e o estado de cada correção, estão em [Pontos de atenção](../06-pontos-de-atencao.md); o relato inteiro, em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

## O que aparece no log

As mensagens, na ordem de uma sessão sem tropeços (`docker compose logs servidor-1`):

| Mensagem | Quem escreve | Significa |
|---|---|---|
| `The game was started at <largura>x<altura> to join <endereço>.` | `GameClient` | O processo do jogo foi iniciado, com a janela desse tamanho. Antes da qualidade do vídeo configurável a linha era `The game was started to join <endereço>.`, como no log de 2026-12-23 acima |
| `A match started on <servidor>. Joining <endereço>.` | `StreamDirector` | `Idle` → `Starting` |
| `The broadcast "<título>" started. It reaches the viewers 00:01:00 late.` | `StreamDirector` | A transmissão foi criada. O tempo é o atraso **desta** transmissão (do site ou da configuração) |
| `The capture was started at <largura>x<altura>, <quadros> frames per second and <taxa> kbps.` | `CaptureEncoder` | O `ffmpeg` nº 1 foi iniciado: `Starting` → `Live`. Antes era só `The capture was started.` |
| `The stream was opened.` | `DelayedPublisher` | O `ffmpeg` nº 2 foi iniciado: o primeiro segmento venceu |
| `The broadcast is on the air. The site is told while it lasts.` | `BroadcastAnnouncer` | O YouTube respondeu que a transmissão está no ar, e o site passa a ser avisado do vídeo. Só com `Kind = YouTube`. Desde a noite de 2026-12-25: a linha foi vista no log de produção nessa noite |
| `YouTube did not let the broadcast be played on other sites: <mensagem>` | `BroadcastAnnouncer` | Aviso: o YouTube recusou o pedido para o vídeo tocar em outros sites, ou respondeu sem atendê-lo. O site é avisado do vídeo assim mesmo, e mostra a imagem da transmissão e o caminho para o YouTube; o pedido volta no anúncio seguinte, no máximo cinco vezes por transmissão. Vem da leitura do código e dos testes unitários: **não visto** num log |
| `The title of the broadcast became "<título>".` | `BroadcastJournal` | O título e a descrição foram reescritos (um mapa terminou ou a campanha mudou, e o atraso já passou) |
| `The capture was stopped.` | `CaptureEncoder` | O `ffmpeg` nº 1 foi encerrado |
| `The game was closed.` | `GameClient` | O jogo foi fechado |
| `The match ended. The broadcast goes on until what was captured is sent.` | `StreamDirector` | `Live` → `Draining` |
| `The broadcast ended.` | `StreamDirector` | `Draining` → `Idle` |
| `The broadcast never went on the air and was removed from YouTube.` | `YouTubeBroadcastService` | No fim de uma sessão cuja transmissão nunca recebeu vídeo: em vez de pedir o encerramento, o programa a apagou do canal. Desta revisão; **visto** no log de produção em 2027-01-01, 6 s depois de o contêiner ser parado ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |

E as de aviso, que marcam os desvios tratados na próxima seção:

| Mensagem | Significa |
|---|---|
| `The site could not be reached: ...` / `The site answered <status> for <caminho>.` / `The site took too long to answer.` | Uma consulta ao site falhou. Se o caminho é `api/v1/servers/...`, conta como "sem jogadores"; se é `api/v1/matches...`, o título e a descrição ficam como estavam |
| `The game did not join the server in time and will be started again.` | `StartTimeout` estourou em `Starting`. Desde 2026-12-25, o prazo é contado da última conferência em que o jogo estava dentro do mapa |
| `The game is not on the server. Joining <endereço> again.` | O jogo caiu do servidor durante a transmissão |
| `The console of the game did not take the commands: ...` | A porta de console não respondeu |
| `The stream stopped taking data and will be opened again: ...` | O `ffmpeg` nº 2 parou de aceitar dados; o mesmo segmento será reenviado |
| `The stream said: ...` | Uma linha que o `ffmpeg` nº 2 escreveu, com o endereço de envio e a chave de stream trocados por `<hidden>` |
| `A part of what was captured could not be sent and was left out.` | Um segmento falhou de um jeito não previsto; ele fica de fora e o envio continua |
| `The title and the description of the broadcast could not be changed: ...` | O YouTube recusou a mudança ou demorou demais; nova tentativa 30 s depois |
| `YouTube did not say whether the broadcast is on the air: ...` | Desde a noite de 2026-12-25: a pergunta do anunciador ao YouTube falhou; ela é feita de novo no anúncio seguinte, e o site só é avisado depois de uma resposta `live`. Com a transmissão já no ar, a pergunta é de um minuto: o aviso pode se repetir uma vez por minuto enquanto o YouTube não responder, e a transmissão segue |
| `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.` | É um **erro**, não um aviso, e é do `StreamDirector`: o YouTube encerrou a transmissão sozinho (o envio ficou tempo demais sem chegar) ou alguém a encerrou no YouTube Studio. `Live` → `Starting`, e em seguida as linhas de uma transmissão nova. Desta revisão; **visto** no log de produção em 2027-01-01 ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |
| `YouTube ended the broadcast in the middle of the match, which already had 3 broadcasts. The rest of the match is not broadcast.` | Também um **erro** do `StreamDirector`, desde 2027-01-01: a transmissão que o YouTube encerrou era a terceira da partida, e uma partida tem no máximo três. `Live` → `Idle`: a captura para, o jogo fecha, e o resto da partida não é transmitido; a partida seguinte é. **Visto** no log de produção em 2027-01-01, com `2 broadcasts`, porque o limite no site era 2 ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |
| `The broadcast that could not be bound to its stream was removed from YouTube.` | Linha de informação do `YouTubeBroadcastService`: a ligação da transmissão com a chave de stream falhou, e a transmissão recém-criada foi apagada. Vem junto com `The broadcast step failed and will be tried again.` Idem |
| `The broadcast that could not be bound to its stream stays on the channel: ...` | A ligação falhou **e** o apagar também: essa transmissão fica no canal, sem vídeo, para ser apagada à mão no YouTube Studio. Idem |
| `The broadcast could not be ended: ...` | O YouTube recusou o encerramento ou demorou demais; a sessão termina assim mesmo |
| `The broadcast step failed and will be tried again.` | Um passo lançou uma exceção não prevista; o laço continua |

---

## E se...?

Os casos abaixo vêm da leitura do código e dos testes unitários do diretor ([`StreamDirectorTests.cs`](../../tests/L4D2MatchStream.Tests/Sessions/StreamDirectorTests.cs)), que simulam cada um com peças falsas e relógio falso. O nome do teste aparece em cada caso. Na máquina real, só o caminho feliz e o fim da partida foram vistos (em 2026-12-25, também contra o YouTube de verdade), além da criação recusada da noite de 2026-12-24. Em 2027-01-01 uma live de teste acrescentou três: a transmissão apagada por nunca ter entrado no ar, a transmissão nova depois de o YouTube encerrar uma, e o limite de transmissões por partida ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)).

### ...o site cai?

`HubClient.LiveAsync` e `HubClient.PlanAsync` nunca lançam erro: registram um aviso e devolvem `null`. Para o detector, estado ao vivo `null` é "sem jogadores". O plano é diferente: quando a leitura falha, o programa **fica com o último** que tinha.

| Momento | Efeito |
|---|---|
| O programa acabou de subir e o site **nunca** respondeu | Não há plano. Nada começa, e o programa pergunta de novo a cada 10 s |
| Em `Idle`, com um plano já lido | Nada começa. Quando o site voltar, vale a regra normal |
| Em `Live`, queda **menor** que o tempo de terminar (5 min por padrão) | A transmissão segue; quando o site volta, o cronômetro é zerado. Mas, enquanto o site está fora, **não há token de acesso**: uma mudança de título que caia nesse intervalo falha e é tentada de novo depois |
| Em `Live`, queda **maior** que o tempo de terminar | Para o programa, a partida acabou: captura parada, jogo fechado, fila drenada. **Mesmo que a partida continue.** O encerramento da live no YouTube também precisa de um token do site; se o site ainda estiver fora, ele falha (veja abaixo). Quando o site voltar, depois do tempo de começar, começa uma live **nova** |

Testes: `AMatchEndsWhenTheSiteStopsAnsweringForTooLong` (detector), `ASiteThatCannotBeReachedIsNoServer` e `ASiteThatCannotBeReachedIsNoPlan` (cliente do site), `APlanThatCannotBeReadKeepsTheLastOne` e `NothingStartsWhileTheSiteGivesNoPlan` (diretor).

O que acontece com uma live que não pôde ser encerrada por falta de token está em [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) e em [Pontos de atenção](../06-pontos-de-atencao.md): é leitura do código, **não foi observado**.

> ⚠️ **Atenção.** O site é um ponto único de decisão, e desde 2026-12-24 também o único caminho até o YouTube. O programa não tem outra forma de saber que a partida continua, nem de conseguir um token. Veja [Pontos de atenção](../06-pontos-de-atencao.md#8-a-detecção-depende-inteira-do-site).

### ...o jogo fecha sozinho?

Na ronda seguinte (até 15 s depois), `StateAsync` devolve `Offline` e `game.IsRunning` é falso. `RejoinAsync` abre o jogo de novo, com o mesmo endereço. Quando ele entrar no servidor, os comandos de limpeza são reenviados. Se não entrar em 90 s (`JoinTimeout`), nova tentativa.

Durante esse tempo a captura **continua**: grava a tela virtual sem o jogo. É isso que o público vê, um minuto depois, até o jogo voltar.

Teste: `AGameThatClosedIsStartedAgain`.

### ...a conta cai do servidor, mas o jogo continua aberto?

Acontece na reconexão que o registro como caster provoca, ou numa expulsão.

Uma **troca de mapa** não entra aqui: durante o carregamento o jogo continua respondendo `hostname:`, o estado é `Loading`, e o programa só espera. Quando o mapa novo carrega, os comandos de limpeza são reenviados (testes `AGameThatLoadsAnotherMapIsNotToldToJoinAgain` e `TheConnectedCommandsAreSentAgainWhenAnotherMapFinishesLoading`).

1. Na primeira ronda em que o jogo aparece fora do servidor (`Offline`), o programa **só espera**: dá uma conferência (15 s) para o jogo voltar sozinho.
2. Se voltou, os comandos de limpeza vão de novo (como em toda verificação com o jogo no servidor) e a sessão segue.
3. Se não voltou, manda `connect <endereço>` pelo console e espera 90 s antes de tentar outra vez.

Testes: `AGameThatLeavesTheServerHasOneCheckToComeBackByItself`, `AGameThatLeavesTheServerAndDoesNotComeBackJoinsItAgain`, `TheGameHasTimeToJoinBeforeAnotherTry`, `TheConnectedCommandsAreSentAgainAfterJoiningAgain`.

### ...o jogo nunca consegue entrar?

Em `Starting`, se o jogo não chega a `Playing` (no servidor, com o mapa carregado) dentro de `StartTimeout` (3 min), o programa registra o aviso, fecha o jogo e volta a `Idle`. Como a partida continua, o passo seguinte abre o jogo de novo. O ciclo se repete a cada 3 minutos enquanto houver partida.

Se a partida acabar antes de o jogo entrar, o jogo é fechado e nada vai ao ar.

Desde 2026-12-25, "nunca consegue entrar" quer dizer isso mesmo. Uma conferência que encontra o jogo em `Playing` renova o prazo (`deadline = now + gameSettings.StartTimeout`, no passo 5). Assim, um jogo que **já entrou** e continua em `Starting` porque a transmissão está sendo recusada não é reaberto quando uma conferência cai numa troca de mapa: ele tem de novo os 3 min inteiros para voltar a `Playing`. Antes, o prazo era marcado uma vez só, na abertura do jogo, e a produção mostrou o jogo sendo reaberto sem necessidade na noite de 2026-12-24. A correção tem teste unitário e foi publicada em 2026-12-25 (pull request #8); em produção, o caso não se apresentou no teste da tarde desse dia.

Testes: `AGameThatNeverJoinsIsStartedAgain`, `AMatchThatEndsBeforeTheGameJoinsClosesTheGame`, `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`.

### ...a captura trava?

`CaptureEncoder.IsCapturing` responde falso em dois casos: o processo do `ffmpeg` morreu, ou está vivo mas **não produz um arquivo novo há 15 s**. Na ronda seguinte a captura é parada e iniciada de novo.

A captura nova é uma **rodada** nova: os arquivos passam a se chamar `0002-000000.ts`. Quando o primeiro deles vence, um minuto depois, o `DelayedPublisher` nota que a rodada mudou, fecha o `ffmpeg` nº 2 e abre outro (a contagem de tempo do vídeo recomeça a cada rodada, e o envio precisa recomeçar junto). Para o público, é um corte.

Teste: `ACaptureThatStoppedIsStartedAgain`. Como o YouTube reage a esse fechar e abrir do envio: **não testado**.

### ...o envio cai?

Se o `ffmpeg` nº 2 morre ou para de aceitar dados, a escrita falha. O programa registra o aviso, fecha o processo e **tenta o mesmo segmento de novo a cada 2 s**, abrindo um `ffmpeg` novo. O arquivo só é apagado depois de escrito por inteiro.

Visto na segunda rodada do teste: o servidor RTMP foi reiniciado no meio de uma transmissão, e o envio foi reaberto **2 s depois**, sem nenhum segmento deixado de fora.

Enquanto o envio não volta, a captura segue e a fila cresce no disco. Quando volta, os segmentos acumulados saem sem pausa entre as fatias, até a fila alcançar o ritmo normal.

Com `Kind = YouTube` há uma segunda consequência, que o teste com o servidor RTMP local não mostra. A transmissão é criada com `enableAutoStop`: se o vídeo ficar tempo demais sem chegar, o YouTube a encerra sozinho, e uma transmissão encerrada não volta a tocar. Até esta revisão o programa não ficava sabendo, e seguia enviando para uma transmissão sem público até a partida acabar. Agora ele pergunta ao YouTube uma vez por minuto; quando a resposta é `complete`, para a captura e o envio, encerra a transmissão antiga e abre **outra**, na mesma chave de stream. O que estava na fila não é enviado, e a transmissão nova espera o atraso inteiro de novo. Testes: `ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne` e `TheBroadcastThatFollowsOneYouTubeEndedWaitsTheWholeDelayAgain`. Desde 2027-01-01 isso acontece no máximo duas vezes por partida: quando o YouTube encerra a terceira transmissão, o programa fecha tudo e o resto da partida não é transmitido (testes `AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast` e `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain`). **Visto no YouTube de verdade em 2027-01-01**, numa live de teste: com o envio congelado, o programa soube do encerramento 2 min 11 s e 1 min 35 s depois de o vídeo parar; como ele pergunta uma vez por minuto, o YouTube esperou entre 1 e 2 minutos ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01) · [Pontos de atenção](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)).

> ⚠️ **Atenção.** Em `Live`, a fila **não tem limite de tamanho**. Um envio fora do ar por muito tempo enche o disco. Veja [Pontos de atenção](../06-pontos-de-atencao.md#9-a-fila-não-tem-limite-de-tamanho).

### ...a partida acaba e recomeça logo?

Depende de **quando** os jogadores voltam.

| Os jogadores voltam... | O que acontece |
|---|---|
| Antes do tempo de terminar (5 min por padrão) | Para o programa, a partida **nunca acabou**. Mesma live, sem corte. É para isso que a histerese serve |
| Depois do tempo de terminar, com a fila ainda drenando | O jogo já foi fechado. O programa **termina de drenar primeiro**; só em `Idle` ele olha o detector de novo, abre o jogo e cria uma **live nova** |
| Depois de tudo encerrado | Uma sessão nova, do passo 1 |

Nos dois últimos casos há um trecho da partida nova que não é transmitido: o tempo de drenar (cerca de 1 min) mais o de o jogo abrir e entrar.

Teste: `ANewMatchGetsANewBroadcast`; do lado do detector, `AMatchGoesOnWhenThePlayersComeBackInTime`.

### ...a transmissão é desligada no site, com uma partida no ar?

Na próxima leitura do plano (até 1 min), `plan.Enabled` vira `false` e a foto do detector vira "sem partida". Depois de `StopAfterSeconds`, a transmissão termina **como quando os jogadores saem**: captura parada, jogo fechado, fila drenada, live encerrada. Não é um corte seco.

Testes: `AMatchEndsAfterTheWaitWhenTheBroadcastIsTurnedOffOnTheSite` (detector) e `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir` (diretor). Lido do código e dos testes; **não observado** com o programa de verdade.

### ...o site não entrega o token de acesso?

Acontece em três casos, e para o programa os três são iguais: `YouTubeTokenAsync` devolve `null`, e o `YouTubeBroadcastService` lança `The site gave no access to YouTube.` sem chamar o YouTube.

| O site responde | Por quê | O que fazer |
|---|---|---|
| `401` | A chave de transmissão não vale (errada, ou outra foi gerada depois) | Gerar uma chave na aba **Chave de transmissão** do servidor e pôr em `Stream__Hub__Key` |
| `409` (`NotConfigured`) | O site não tem os três valores do YouTube | Digitar em **Administração > Configurações > Transmissões** |
| `502` (`Refused`) | O Google recusou, ou não respondeu | Conferir o *refresh token* ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)) |

Na criação, o efeito é o do caso seguinte: nova tentativa um minuto depois. Teste: `WithoutTheAccessOfTheSiteNothingIsAskedOfYouTube`. Contra o site e o Google de verdade, as recusas da tabela **não foram testadas**; o caminho que dá certo foi visto na noite de 2026-12-24 (o pedido respondeu `200`) e de novo na live de 2026-12-25, em que o programa criou, renomeou e encerrou a transmissão com o acesso que o site entregou. Desde a v0.10.94 do site, o `401` não diz mais o motivo, e há um `429` para quem passa de 60 pedidos por minuto.

### ...o YouTube recusa criar a transmissão?

`broadcasts.StartAsync` lança um erro com o que o YouTube respondeu. O erro sobe até o `StreamWorker`, que registra `The broadcast step failed and will be tried again.` O estado continua `Starting` e o jogo continua aberto, dentro do servidor. O programa tenta de novo **um minuto depois** (`AppConsts.BroadcastRetryInterval`), e assim de minuto em minuto enquanto a partida durar. Até 2026-12-24 a nova tentativa vinha a cada 15 s, e cada uma gastava pedidos da cota diária do YouTube; a pausa está explicada em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#uma-criação-recusada-espera-um-minuto) e é provada pelo teste `ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause`. Foi vista contra o YouTube de verdade na noite de 2026-12-24, em produção: 31 recusas, uma por minuto, com `403 livePermissionBlocked`, porque as lives do canal ainda estavam bloqueadas. O mesmo vale quando o YouTube **não responde**: até 2026-12-23 esse caso parava o programa, depois de 100 s. Hoje o serviço do YouTube desiste em 30 s (`YouTubeTimeout`) e lança o mesmo tipo de erro de uma recusa (teste `YouTubeBroadcastServiceTests.AnAnswerThatTakesTooLongFailsAsARefusedOne`), e o laço segue (teste `StreamWorkerTests.ABroadcastThatYouTubeRefusesToCreateIsTriedAgain`).

O título não é mais um motivo de recusa: ele sai sempre com no máximo 100 caracteres e sem `<` nem `>`.

Lido do código. Contra o YouTube real, só a recusa por canal bloqueado foi vista (a da noite de 2026-12-24); o caso do YouTube que não responde, **não testado**. Com as lives do canal liberadas, a criação deu certo em 2026-12-25, na primeira live de verdade. A noite de 2026-12-24 mostrou também um defeito: enquanto a criação era recusada, uma troca de mapa fez o programa reiniciar o jogo sem necessidade. Ele foi **corrigido no código em 2026-12-25**, com teste unitário (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`): um jogo que já entrou renova o prazo de entrada ([...o jogo nunca consegue entrar?](#o-jogo-nunca-consegue-entrar)). A correção foi publicada em 2026-12-25 (pull request #8, com a imagem nova na máquina), mas **não foi vista em produção**: o teste da tarde desse dia não passou por uma transmissão recusada; a lista central é [Pontos de atenção](../06-pontos-de-atencao.md).

### ...o contêiner é parado no meio da transmissão?

`StreamWorker.StopAsync` chama `director.StopAsync`: para a captura, fecha o jogo, **cancela** o envio, escreve o último título e encerra a transmissão. Cancelar não é drenar: o que estava na fila (o último minuto da partida) **não vai ao ar**.

O Compose dá **45 s** para essa parada (`stop_grace_period`), em vez dos 10 s padrão do Docker. Na segunda rodada do teste, um `docker compose stop` no meio de uma transmissão levou 3,7 s: a captura parou, o jogo fechou e o programa saiu com código 0.

Teste: `StoppingClosesTheGameTheCaptureAndTheBroadcast`.

---

## Roteiro prático: a jornada sem jogo, sem site e sem YouTube

> 🧪 **Experimente.** O repositório traz uma montagem de teste em [`tests/container`](../../tests/container) que percorre esta jornada inteira com substitutos: uma janela qualquer no lugar do jogo, um arquivo no lugar do site e um servidor RTMP local no lugar do YouTube. Precisa só de Docker; não precisa de placa NVIDIA, de Steam nem do jogo.

| Peça real | Substituto | Onde |
|---|---|---|
| O jogo | Um script que abre o `glxgears` (engrenagens girando) e responde, na porta de console, `hostname: stand-in` ao `status` e uma linha `setpos` com uma posição fixa ao `getpos` | [`stand-in-game.py`](../../tests/container/stand-in-game.py) |
| O site | Um servidor de arquivos (`busybox httpd`) com dois JSON nos caminhos das APIs: o plano de transmissão e o estado ao vivo | [`tests/container/hub/api/broadcast/settings`](../../tests/container/hub/api/broadcast/settings) e `tests/container/hub/api/v1/servers/servidor-test`. Este segundo não está no git desde 2026-12-24: o serviço `hub` o cria a cada início, copiando [`fixtures/playing.json`](../../tests/container/fixtures/playing.json) |
| O YouTube | Um servidor RTMP local (`mediamtx`) | [`docker-compose.yml`](../../tests/container/docker-compose.yml) |
| A placa de vídeo | Codificação por software (`libx264`), a 30 quadros por segundo | [`appsettings.json`](../../tests/container/appsettings.json) |

Os tempos dessa montagem: consulta ao site a cada 5 s (no `appsettings.json` do teste) e, no plano de mentira, mínimo de 4 jogadores, 5 s para começar, 20 s para terminar e atraso de 60 s. A chave de transmissão do teste é um texto qualquer (`servidor-test:container-test`): o servidor de arquivos não confere chave nenhuma. O endereço desse site é `http://hub:8080`, outro contêiner da rede do teste, e por isso o `appsettings.json` do teste traz `"AllowHttp": true`: sem ele, desde 2026-12-24, o programa se recusaria a iniciar com um site que não é `https` ([a regra](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)).

Por que o jogo de mentira responde às duas perguntas: desde 2026-12-24 o programa só considera o mapa carregado com o `hostname:` **e** uma posição diferente de zero no `getpos`. Sem a segunda resposta, o estado ficaria em `Loading` para sempre e o programa não passaria de `Starting`. Como o script responde uma posição fixa desde a primeira pergunta, aqui não havia "tela de carregamento": até a noite de 2026-12-25, a primeira conferência já dava `Playing`. Com a regra dessa noite, que espera a posição **mudar**, a posição fixa do script nunca muda: pela leitura do código, a primeira conferência dá `Loading`, e o `Playing` só vem depois de 1 minuto (`GameDrawTimeout`). O teste de contêiner **não foi rodado de novo** com a regra nova.

Pelo mesmo motivo, desde 2026-12-25 o [`fixtures/playing.json`](../../tests/container/fixtures/playing.json) traz `"configuration": "ZoneMod v2.9.2b"`: sem um modo de partida no estado ao vivo, o detector não veria partida nenhuma (passo 2). O `fixtures/empty.json` não traz o campo, e não precisa: ele é o servidor vazio.

O site de mentira só tem esses dois caminhos. Pela leitura do código, a leitura das partidas recebe 404 e vira um aviso no log, sem outro efeito: nesta montagem o título **nunca ganha placar** (fica `Dark Carnival | Container test`). Está anotado em [Pontos de atenção](../06-pontos-de-atencao.md).

**1. Suba tudo.**

```bash
cd tests/container
docker compose up --build
```

**2. Acompanhe o log** do serviço `stream`. Na ordem, devem aparecer as mensagens do [passo 3](#passo-3--o-jogo-é-aberto-231151), do [passo 6](#passo-6--nasce-a-transmissão-e-começa-a-captura-231208) e, cerca de um minuto depois, `The stream was opened.`

**3. Assista**, em outro terminal:

```bash
ffplay rtmp://localhost:1936/live/servidor-test
```

O vídeo traz escrita a hora em que cada quadro foi capturado (`captured HH:MM:SS`). Compare com o relógio: a diferença é o atraso.

**4. Encerre a partida**, trocando o JSON do "site" pelo de servidor vazio:

```bash
cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

Em 20 a 25 s o log mostra `The capture was stopped.`, `The game was closed.` e `The match ended...`. O vídeo no `ffplay` **continua** por mais um minuto, e então vem `The broadcast ended.`

**5. Comece outra**, sem derrubar nada:

```bash
cp fixtures/playing.json hub/api/v1/servers/servidor-test
```

É uma sessão nova: o jogo de mentira abre de novo e, um minuto depois, o envio reabre. Na próxima vez que a montagem subir, não é preciso desfazer nada: o "site" copia `fixtures/playing.json` por cima do arquivo ao iniciar, e a partida está lá de novo.

A mesma jornada, sem contêiner e com relógio falso, está nos testes do diretor:

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
```

São 71 casos em 61 métodos de teste, medidos em 2027-01-01 (eram 68 em 58 em 2026-12-31, e 59 em 49 no código publicado na noite de 2026-12-25; em 2026-12-23 eram 19, e a saída registrada foi `Passed!  - Failed: 0, Passed: 19, Skipped: 0, Total: 19`). O roteiro com Docker acima é o do `README` do repositório. Em 2026-12-24, **antes** de as configurações irem para o site, ele foi rodado, com o programa como estava então, até o passo 2: o jogo de mentira foi aberto e, 15 s depois, o log trouxe `The broadcast "Dark Carnival | Container test" started. It reaches the viewers 00:01:00 late.` e `The capture was started.` A execução parou aí: os passos 3 a 5 não foram repetidos nessa data.

## ✅ Autoavaliação

1. O programa abriu o jogo às 23:11:51 e a captura começou às 23:12:08. De onde vêm esses 17 s?
   <details><summary>Resposta</summary>De <code>CheckInterval</code> (15 s): em <code>Starting</code>, o programa só confere o jogo a cada 15 s. Mais os 2 s em que ele escuta a resposta do console. Isso foi com o programa de 2026-12-23, que seguia em frente ao ver <code>hostname:</code>. O de hoje espera também o mapa carregar (<code>StateAsync</code> devolver <code>Playing</code>), e a virada cairia numa conferência posterior.</details>
2. Por que o envio abriu 63 s depois da captura, e não 60?
   <details><summary>Resposta</summary>O atraso é contado de quando cada segmento fica <b>pronto</b>, e um segmento só é considerado pronto quando o seguinte aparece (2 s depois). Some o tempo de o <code>ffmpeg</code> da captura arrancar. O atraso real é sempre um pouco maior que o atraso pedido, nunca menor.</details>
3. Em que ordem acontecem: criar a transmissão, iniciar a captura, mandar <code>hidepanel info</code>?
   <details><summary>Resposta</summary>Primeiro os comandos de conexão (<code>hidepanel info</code> e os outros), depois criar a transmissão, iniciar a fila e iniciar a captura, tudo em <code>GoLiveAsync</code>. Assim o primeiro quadro gravado já está limpo. Até 2026-12-23 os comandos iam um passo depois da captura, e os primeiros segundos podiam mostrar o painel.</details>
4. A partida acabou. Por que a transmissão não é encerrada na hora?
   <details><summary>Resposta</summary>Porque o público está um minuto atrás. Encerrar na hora cortaria o último minuto da partida. O estado <code>Draining</code> mantém o envio até a fila esvaziar (ou até o atraso + 2 min, se algo emperrar).</details>
5. Durante a transmissão, o site fica 2 minutos fora do ar. O que o público percebe?
   <details><summary>Resposta</summary>Na imagem, nada. Para a partida "acabar" é preciso ficar abaixo do mínimo pelo tempo de terminar (<code>StopAfterSeconds</code> do plano, 300 s por padrão). Respostas nulas contam como "sem jogadores", mas 2 minutos não bastam, e a volta do site zera o cronômetro. O plano não se perde: o programa fica com o último. O que pode atrasar é uma mudança de título que caia nesses 2 minutos, porque sem o site não há token de acesso.</details>
6. O <code>ffmpeg</code> da captura travou e foi reiniciado. Por que o <code>ffmpeg</code> do envio também é reiniciado, um minuto depois?
   <details><summary>Resposta</summary>Porque a captura nova é outra rodada (<code>0002-...</code>), com a contagem de tempo do vídeo recomeçando. Quando o primeiro segmento da rodada nova vence, <code>OutputAsync</code> vê que a rodada mudou, fecha o processo de envio e abre outro.</details>
7. Em qual estado o jogo está aberto? E a captura?
   <details><summary>Resposta</summary>O jogo: em <code>Starting</code> e <code>Live</code>. A captura: só em <code>Live</code>. Em <code>Draining</code> os dois já foram fechados; restam a fila e o envio. Em <code>Idle</code>, nenhum.</details>
8. O que se perde quando o contêiner é parado no meio de uma transmissão?
   <details><summary>Resposta</summary>O que estava na fila: o último minuto capturado. <code>StopAsync</code> cancela o envio em vez de drenar.</details>
9. O jogo respondeu <code>hostname:</code> ao <code>status</code>. Por que o programa ainda não começa a capturar?
   <details><summary>Resposta</summary>Porque o console responde antes de o mapa terminar de carregar. O programa manda também <code>getpos</code> e <code>name</code>, e só segue quando a conta está ativa na lista de jogadores e a posição mudou desde a primeira vez em que foi vista assim (<code>GameState.Playing</code>). Antes disso, capturaria a tela de carregamento, o <code>gameui_hide</code> deixaria a visão preta, e, numa partida nova, os comandos de modo de vídeo deixariam a transmissão inteira preta.</details>
10. Um mapa terminou com 812 x 640. Quando o título da live mostra esse placar?
   <details><summary>Resposta</summary>Depois de três esperas: o site receber as estatísticas do mapa, o programa ler as partidas (uma vez por minuto) e o atraso da transmissão passar. O título nunca muda antes de o público ter visto o mapa terminar.</details>
11. O servidor está online, com 8 humanos nos times, mas ainda é o jogo puro: o modo de partida não foi carregado. O programa abre o jogo?
   <details><summary>Resposta</summary>Com o código de 2026-12-25, não. A foto do detector exige <code>!string.IsNullOrEmpty(live.Server.Configuration)</code>: sem modo de partida, <code>playing</code> é falso, tenha quantos jogadores tiver. O motivo veio da primeira live de verdade: a conta entrou antes de o modo de partida carregar, e o jogo deu um sobrevivente a ela. A correção foi publicada no mesmo dia e vista num teste em produção com um jogador: com o servidor ainda no jogo comum, o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s.</details>
12. O YouTube recusa a criação da transmissão por dez minutos, e no meio disso o servidor troca de mapa. O jogo é reaberto?
   <details><summary>Resposta</summary>Com o código de 2026-12-25, não. Cada conferência que encontra o jogo em <code>Playing</code> renova o prazo (<code>deadline = now + gameSettings.StartTimeout</code>), então a conferência que cai no carregamento do mapa ainda está dentro dos 3 min. Antes, o prazo era marcado só na abertura do jogo, e a produção mostrou o jogo sendo reaberto na noite de 2026-12-24. Teste: <code>AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused</code>.</details>

📚 [`BackgroundService` (.NET)](https://learn.microsoft.com/pt-br/dotnet/api/microsoft.extensions.hosting.backgroundservice) · [`TimeProvider` (.NET)](https://learn.microsoft.com/pt-br/dotnet/standard/datetime/timeprovider-overview) · [ffmpeg: muxer `segment`](https://ffmpeg.org/ffmpeg-formats.html#segment_002c-stream_005fsegment_002c-ssegment) · [Diagramas de estado no Mermaid](https://mermaid.js.org/syntax/stateDiagram.html)
