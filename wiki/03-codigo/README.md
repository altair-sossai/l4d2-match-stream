# O código, peça por peça

[← .NET Worker](../02-fundamentos/08-dotnet-worker.md) · [Início](../README.md) · Próximo: [Inicialização e configuração →](01-inicializacao-e-configuracao.md)

Pasta: [`src/L4D2MatchStream/`](../../src/L4D2MatchStream/)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o programa é um **worker .NET** pequeno (102 arquivos C#, cerca de 5.500 linhas, medidos em 2026-12-31 no código desta revisão; a HUD da transmissão, de 2026-12-30, é a maior pasta, com 32 arquivos e cerca de 1.900 linhas; eram 99 arquivos e cerca de 5.300 linhas na `main` desse dia, 62 arquivos e cerca de 2.800 linhas na noite de 2026-12-25, 62 e cerca de 2.750 antes do pedido de incorporação, 60 e cerca de 2.600 antes do aviso do vídeo no ar, e 52 e cerca de 2.200 antes do instalador de addons e de fontes) em que uma classe, o `StreamDirector`, decide **o que fazer agora**, e cinco peças atrás de interfaces fazem o trabalho sujo: perguntar ao site, abrir o jogo, capturar a tela, segurar o vídeo por um minuto e criar a transmissão. Uma sexta peça, o `BroadcastJournal`, mantém o título e a descrição da transmissão em dia com o jogo. Uma sétima, o `BroadcastAnnouncer` (noite de 2026-12-25), diz ao site qual vídeo do YouTube está no ar e pede ao YouTube que ele possa tocar dentro do site. Desde 2026-12-24, **como** transmitir cada servidor (ligado ou não, quantos jogadores, título, privacidade, atraso) não está mais no programa: ele lê do site, com uma chave, o **plano de transmissão**.

Esta seção percorre o código C# do repositório, uma pasta por página. Cada página mostra o código real, explica linha a linha, diz o que foi testado e termina com perguntas para você conferir se entendeu.

> 💡 **Analogia.** Pense numa pequena equipe de TV sem ninguém na sala. O **diretor** (`StreamDirector`) olha o relógio uma vez por segundo e dá as ordens. O **olheiro** (`HubClient` + `MatchDetector`) avisa se há partida. O **operador de câmera** (`GameClient`) abre o jogo e entra no servidor. O **gravador** (`CaptureEncoder`) grava em fitas de 2 segundos. O **arquivista** (`DelayedPublisher`) guarda cada fita por um minuto antes de colocá-la no ar. O **produtor** (`IBroadcastService`) abre e fecha a transmissão no YouTube. O **redator** (`BroadcastJournal` + `BroadcastWriter`) escreve o título e a descrição, e os reescreve quando um mapa termina. O **anunciador** (`BroadcastAnnouncer`, desde a noite de 2026-12-25) avisa o site de que a transmissão entrou no ar, e de qual vídeo é. A analogia deixa de valer num ponto: aqui ninguém trabalha em paralelo por conta própria. Só o arquivista tem uma tarefa em segundo plano; todos os outros só agem quando o diretor chama.

## A árvore de pastas

```
src/L4D2MatchStream/
├── Program.cs                  ← monta a configuração e registra os serviços
├── appsettings.json            ← só o formato do log
├── AppConsts.cs                ← constantes gerais (seção "Stream", intervalo do tick, caminhos do site, placeholders e limites do título e da descrição, limites do atraso e do vídeo)
├── AppConsts.Game.cs           ← constantes do jogo (comandos do console, padrões das respostas, formato do endereço, tempos de escuta)
├── AppConsts.Capture.cs        ← constantes da captura e da publicação (nomes dos segmentos, argumentos fixos do ffmpeg)
├── AppConsts.YouTube.cs        ← constantes do YouTube (endereços da API)
├── AppConsts.Addons.cs         ← constantes dos addons e das fontes (o endereço da Steam, nomes de arquivo, limites e intervalos)
├── AppConsts.Hud.cs            ← constantes da HUD (o marcador das linhas do plugin, os marcadores da imagem, as medidas do desenho, os intervalos)
├── Settings/                   ← as classes que recebem a configuração da máquina: Hub, Game, Capture, Broadcast, Addons, Hud
├── Extensions/                 ← ProcessExtensions: esperar um processo sair e matá-lo se passar do prazo; IntExtensions e
│                                 InfectedClassExtensions: o número com separador de milhar e o nome da imagem de cada classe, para a HUD
├── Sessions/                   ← o ciclo de vida de uma transmissão
│   ├── StreamWorker.cs         ← o laço de 1 segundo
│   ├── StreamDirector.cs       ← a máquina de estados
│   └── Enums/SessionState.cs   ← Idle | Starting | Live | Draining
├── Hub/                        ← as perguntas ao site: "como transmitir este servidor?", "como ele está agora?",
│   │                             "que partidas ele jogou?" e "me dê o acesso ao YouTube"; e, desde a noite de 2026-12-25,
│   │                             dois avisos: "este vídeo está no ar" e "a transmissão saiu do ar"
│   ├── IHubClient.cs, HubClient.cs
│   ├── Enums/ServerState.cs
│   └── Models/                 ← BroadcastPlan (o plano de transmissão), YouTubeToken (o token de acesso), OnAirReport (o vídeo no ar),
│                                 ServerLive, ServerSummary, LivePlayer,
│                                 MatchPage, MatchSummary, MatchDetails, MatchTeam, MatchTeamPlayer, MatchPlayer, MatchPlayerStatistics
├── Matches/
│   └── MatchDetector.cs        ← "isso é uma partida?" (com histerese)
├── Game/
│   ├── IGameClient.cs, GameClient.cs       ← abre o jogo, fala com ele pela porta de console, fecha
│   └── Enums/GameState.cs      ← Offline | Loading | Playing
├── Capture/
│   ├── ICaptureEncoder.cs, CaptureEncoder.cs   ← o ffmpeg que grava tela e som em segmentos
│   ├── VideoFormat.cs          ← o vídeo de uma transmissão (tamanho, quadros por segundo, taxa de bits)
│   └── SegmentDirectory.cs     ← a pasta dos segmentos (nomes, listagem, limpeza)
├── Publishing/
│   ├── IStreamPublisher.cs, DelayedPublisher.cs   ← envia cada segmento só depois do atraso
│   ├── SegmentQueue.cs         ← a fila que mede a idade de cada segmento
│   ├── Segment.cs              ← um arquivo + o instante em que ficou completo
│   └── StreamOpening.cs        ← uma abertura do envio: quando foi e quanto vídeo já tinha saído até ali
└── Broadcasts/                 ← "para onde o vídeo vai"
    ├── IBroadcastService.cs
    ├── RtmpBroadcastService.cs     ← um endereço RTMP fixo
    ├── YouTubeBroadcastService.cs  ← cria, atualiza, encerra e apaga a transmissão pela API do YouTube
    ├── BroadcastWriter.cs          ← escreve o título e a descrição a partir do jogo no ar
    ├── BroadcastJournal.cs         ← lê as partidas no site e decide quando o título e a descrição mudam
    ├── BroadcastAnnouncer.cs       ← pergunta ao YouTube se a transmissão já está no ar, pede que o vídeo possa tocar em outros sites e diz ao site qual vídeo é (noite de 2026-12-25); com ela no ar, segue perguntando se o YouTube a encerrou
    ├── Enums/                  ← BroadcastKind, BroadcastPrivacy, BroadcastStage
    └── Models/                 ← Broadcast, BroadcastDescription, ScheduledDescription, YouTubeStream, LiveStatus
```

Desde 2026-12-25, há mais uma pasta, que não depende das outras:

```
src/L4D2MatchStream/
└── Addons/                     ← os addons e as fontes do jogo, instalados pelo programa
    ├── AddonWorker.cs          ← o segundo serviço em segundo plano: confere ao iniciar e a cada 6 h, só com o jogo fechado
    ├── WorkshopInstaller.cs    ← pergunta à Steam, baixa os itens da Workshop, remove os que saíram da lista
    ├── FontInstaller.cs        ← baixa cada endereço de fonte uma vez
    ├── ChatFontInstaller.cs    ← monta o addon que aumenta a fonte do chat, a partir do pacote do jogo
    └── Models/                 ← WorkshopAnswer, WorkshopResponse, WorkshopFile (a resposta da Steam)
```

Desde 2026-12-30, há outra, a maior de todas, que fora dela só o `CaptureEncoder` e o `Program.cs` conhecem:

```
src/L4D2MatchStream/
└── Hud/                        ← a HUD que o programa desenha sobre o vídeo
    ├── HudWorker.cs            ← o terceiro serviço em segundo plano: manda redesenhar dez vezes por segundo
    ├── IBroadcastHud.cs, BroadcastHud.cs   ← começa e para com a captura, lê o estado da partida e grava a imagem que o ffmpeg lê
    ├── GameLog.cs, HudReader.cs            ← leem do console.log do jogo as linhas que o plugin escreve
    ├── HudClock.cs             ← conta os tempos entre duas leituras
    ├── HudFrame.cs             ← o tamanho das duas faixas para o vídeo da transmissão
    ├── HudPainter.cs           ← desenha a imagem
    ├── HudCanvas.cs, HudAssets.cs, HudStrip.cs, HudScoreboard.cs, HudSurvivorTeam.cs, HudInfectedTeam.cs,
    │   HudWatchedPlayer.cs, HudSpectators.cs, HudBrand.cs, HudHealthBar.cs, HudRow.cs, HudLine.cs, HudRun.cs, HudText.cs,
    │   HudColors.cs, HudFilters.cs         ← as partes do desenho
    ├── Assets/                 ← a fonte e as imagens dos sobreviventes, dos infectados e dos itens, guardadas dentro do programa
    ├── Enums/                  ← HudPhase, InfectedClass, InfectedState, SurvivorState, TankPlan
    └── Models/                 ← HudState, HudMatch, HudSurvivor, HudInfected, HudSpectator
```

Os testes ficam em [`tests/L4D2MatchStream.Tests/`](../../tests/L4D2MatchStream.Tests/), com a mesma divisão de pastas, mais `Fakes/`: as peças de mentira que os testes do diretor usam e o que os testes repetiam em cada classe (`Clock`, com o instante em que o relógio falso começa e o laço que o adianta; `Plans`, `Servers` e `Games`, com os dados de exemplo).

## As páginas desta seção

| # | Página | O que você aprende |
|---|---|---|
| 01 | [Inicialização e configuração](01-inicializacao-e-configuracao.md) | `Program.cs` linha a linha, as configurações que ficaram na máquina, o que foi para o site, o `StreamWorker` |
| 02 | [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md) | O plano de transmissão e a chave de transmissão, a chamada ao vivo, o JSON de resposta, o endereço conferido, a histerese do `MatchDetector` |
| 03 | [Cliente do jogo](03-cliente-do-jogo.md) | Como o programa abre o jogo, conversa com ele por TCP, sabe se o mapa já carregou e o fecha |
| 04 | [Captura](04-captura.md) | A linha de comando do `ffmpeg` montada peça a peça, os segmentos, a captura travada |
| 05 | [Atraso e publicação](05-atraso-e-publicacao.md) | O coração do requisito de 1 minuto: a fila em disco e o segundo `ffmpeg` |
| 06 | [Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md) | O token de acesso pedido ao site, cada requisição feita ao YouTube, a chave de stream, a mudança de título e descrição |
| 07 | [Diretor da sessão](07-diretor-da-sessao.md) | A máquina de estados completa e o que acontece em cada falha |
| 08 | [Imagem e scripts](08-imagem-e-scripts.md) | O Dockerfile, o `entrypoint.sh` e o `stream-game` |
| 09 | [Plugin da câmera](09-plugin-stream-camera.md) | O plugin `l4d2_stream_camera` |
| 10 | [Plugin da conta de transmissão e imunidade](10-plugin-broadcast-accounts-e-imunidade.md) | O plugin `l4d2_broadcast_accounts` (1.2.0): a imunidade da conta, a conta sempre nos espectadores e a desconexão quando ela fica sozinha |
| 11 | [Plugins que ignoram a conta](11-plugins-que-ignoram-a-conta.md) | Os plugins que tratam a conta de transmissão "como se não existisse" |
| 12 | [Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md) | Como o título segue a campanha e o placar, o que vai na descrição, o MVP, e por que tudo chega tão atrasado quanto o vídeo |
| 13 | [Addons e fontes](13-addons-e-fontes.md) | Como o programa instala sozinho as texturas, os céus e os outros addons (até 2026-12-30, também a HUD de casting e a fonte dela): a pergunta à Steam, o download, a remoção, o segundo arquivo de configurações (2026-12-25) |
| 14 | [A HUD da transmissão](14-hud-da-transmissao.md) | O placar e os jogadores desenhados em C# sobre o vídeo: de onde vêm os dados, como o desenho chega ao `ffmpeg`, exemplos de cada situação e o que acontece quando algo falha (2026-12-30) |

Ordem sugerida para a primeira leitura: 01 → 02 → 07 (para ter o mapa de estados na cabeça) → 03 → 04 → 05 → 06 → 12. A 13 não depende das outras: pode ficar para o fim. Se preferir seguir o caminho do vídeo, leia na ordem numérica.

## Quem depende de quem

O diagrama mostra o que cada classe recebe no construtor. As setas cheias são dependências; as caixas em itálico são interfaces.

```mermaid
flowchart TB
    P["Program.cs"] -->|registra tudo| W

    W["StreamWorker<br/>(laço de 1 s)"] --> D["StreamDirector<br/>(máquina de estados)"]

    D --> IH["IHubClient"]
    D --> MD["MatchDetector"]
    D --> IG["IGameClient"]
    D --> IC["ICaptureEncoder"]
    D --> IP["IStreamPublisher"]
    D --> IB["IBroadcastService"]
    D --> BJ["BroadcastJournal<br/>(título e descrição)"]
    D --> BA["BroadcastAnnouncer<br/>(o vídeo no ar)"]

    BJ --> IH
    BJ --> IB
    BJ --> BW["BroadcastWriter"]

    BA --> IH
    BA --> IB

    IH -.implementada por.-> H["HubClient"]
    IG -.-> G["GameClient"]
    IC -.-> C["CaptureEncoder"]
    IP -.-> DP["DelayedPublisher"]
    IB -.-> R["RtmpBroadcastService"]
    IB -.-> Y["YouTubeBroadcastService"]
    Y -->|pede o token de acesso| IH

    C --> SD["SegmentDirectory"]
    DP --> SD
    DP --> SQ["SegmentQueue"]

    H -->|HTTP| SITE(("site<br/>L4D2 PlayStats Hub"))
    G -->|processo + TCP local| JOGO(("jogo"))
    C -->|processo| F1(("ffmpeg<br/>captura"))
    DP -->|processo + stdin| F2(("ffmpeg<br/>publicador"))
    SD -->|arquivos .ts| DISCO[("pasta de buffer")]
    Y -->|HTTPS| YT(("API do YouTube"))
```

Três coisas para reparar:

- **Só o `StreamDirector` conhece todo mundo.** `HubClient` não sabe que existe jogo; `CaptureEncoder` não sabe que existe YouTube. Quem liga uma peça à outra é o diretor. A exceção, desde 2026-12-24, é o `BroadcastJournal`: ele fala com o site e com o serviço de transmissão por conta própria, mas só quando o diretor o chama. O `BroadcastAnnouncer`, da noite de 2026-12-25, é a segunda exceção, do mesmo jeito: pergunta ao serviço de transmissão se o YouTube já toca a transmissão, pede a ele que o vídeo possa tocar em outros sites e avisa o site. E o `YouTubeBroadcastService` passou a receber um `IHubClient`: é ao site que ele pede o token de acesso ao YouTube.
- **A única ligação "por baixo" é a pasta de buffer.** `CaptureEncoder` e `DelayedPublisher` nunca se falam. Um escreve arquivos, o outro lê. O `SegmentDirectory` é o único objeto que os dois compartilham.
- **As configurações não aparecem no diagrama** para não poluir, mas as classes que precisam recebem a sua (`HubSettings`, `GameSettings`...) no construtor. A tabela de quem usa cada uma está na [página 01](01-inicializacao-e-configuracao.md).
- **O plano de transmissão também não aparece**, porque não é uma classe registrada: é um objeto (`BroadcastPlan`) que o diretor lê do site e **passa por parâmetro** ao detector, ao diário e ao serviço de transmissão ([página 02](02-hub-e-deteccao-de-partida.md)).
- **O instalador de addons também não aparece** (2026-12-25). É um segundo ramo, pequeno, que sai do `Program.cs`: `AddonWorker` → `WorkshopInstaller`, `FontInstaller` e, desde 2026-12-27, `ChatFontInstaller`. A única peça que ele divide com o resto é o `IGameClient`, para perguntar se o jogo está aberto. O diretor não sabe que ele existe ([página 13](13-addons-e-fontes.md)).
- **A HUD também não aparece** (2026-12-30). O `HudWorker` manda redesenhá-la dez vezes por segundo; o `CaptureEncoder` a liga e a desliga junto com a captura, e o diretor não sabe que ela existe: o que ela mostra vem do console do jogo, não do diretor ([página 14](14-hud-da-transmissao.md)).

### O que toca o mundo externo

| Classe | Toca em... | Como | Tem interface? |
|---|---|---|---|
| `HubClient` | O site | `HttpClient`: quatro `GET` e um `POST` (o pedido do token de acesso); desde a noite de 2026-12-25, também um `PUT` e um `DELETE` (o aviso do vídeo no ar e o do fim) | `IHubClient` |
| `GameClient` | O processo do jogo e a porta de console dele | `Process`, `TcpClient` | `IGameClient` |
| `CaptureEncoder` | Um processo `ffmpeg` | `Process` (escreve `q` no stdin) | `ICaptureEncoder` |
| `DelayedPublisher` | Outro processo `ffmpeg` e os arquivos dos segmentos | `Process` (escreve os segmentos no stdin), `File` | `IStreamPublisher` |
| `YouTubeBroadcastService` | A API do YouTube (e o site, por meio do `IHubClient`, para o token de acesso) | `HttpClient` | `IBroadcastService` |
| `SegmentDirectory` | A pasta de buffer | `Directory`, `File` | Não (só é usada pelas duas classes acima) |
| `WorkshopInstaller` (2026-12-25) | A API pública da Steam, o endereço de cada arquivo e a pasta de addons do jogo | `HttpClient` (um `POST` de formulário e um `GET` por item), `File` | Não (só o `AddonWorker` a usa; os testes trocam o `HttpClient`) |
| `FontInstaller` (idem) | O endereço de cada fonte e a pasta das fontes | `HttpClient`, `ZipArchive`, `File` | Não (idem) |
| `ChatFontInstaller` (2026-12-27) | O pacote do jogo instalado e a pasta de addons | `File`, `BinaryReader`, `BinaryWriter` | Não (só o `AddonWorker` a usa; os testes montam um pacote numa pasta temporária) |
| `MatchDetector`, `SegmentQueue`, `BroadcastWriter`, `BroadcastJournal`, `BroadcastAnnouncer`, `StreamDirector` | Nada (o diário, o anunciador e o diretor só por interfaces) | Lógica pura | Não precisam |

A última linha é a que torna o projeto testável: as classes que **decidem** não tocam em nada. Elas recebem a hora como parâmetro ou por `TimeProvider`, e os testes as exercitam com um relógio de mentira e peças de mentira.

## Quero entender X → leia Y

| Quero entender... | Leia | Arquivo principal |
|---|---|---|
| Por que o programa não abre o jogo assim que alguém entra no servidor | [02 — histerese](02-hub-e-deteccao-de-partida.md) | [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs) |
| Como o programa sabe que o jogo **entrou** no servidor e que o mapa **já carregou** | [03 — `StateAsync`: `status` + `getpos` + `name`](03-cliente-do-jogo.md) | [`Game/GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) |
| Por que um endereço estranho vindo do site não chega ao jogo | [02 — `host:porta`](02-hub-e-deteccao-de-partida.md) | [`Hub/Models/ServerSummary.cs`](../../src/L4D2MatchStream/Hub/Models/ServerSummary.cs) |
| De onde vem o atraso de cada transmissão | [07 — de onde vem o atraso](07-diretor-da-sessao.md) e [02 — o plano](02-hub-e-deteccao-de-partida.md) | [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) |
| Onde se liga ou desliga a transmissão de um servidor, e onde ficam o mínimo de jogadores, o título e a privacidade | [02 — o plano de transmissão](02-hub-e-deteccao-de-partida.md) | [`Hub/Models/BroadcastPlan.cs`](../../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs) |
| O que é a chave de transmissão, e em quais chamadas ela vai | [02](02-hub-e-deteccao-de-partida.md) e [01](01-inicializacao-e-configuracao.md) | [`Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) |
| Como o programa consegue acesso ao YouTube sem guardar as credenciais do canal | [06 — o token de acesso](06-transmissoes-youtube-e-rtmp.md) | [`Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) |
| De onde vem o `-netconport 27999` | [03](03-cliente-do-jogo.md) e [01 — placeholders](01-inicializacao-e-configuracao.md) | [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) |
| O que exatamente o `ffmpeg` da captura recebe | [04](04-captura.md) | [`Capture/CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) |
| De onde vêm o tamanho, os quadros por segundo e a taxa de bits do vídeo | [04 — `VideoFormat`](04-captura.md#videoformat-o-vídeo-da-transmissão) e [07 — o vídeo da transmissão](07-diretor-da-sessao.md#o-vídeo-da-transmissão) | [`Capture/VideoFormat.cs`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) |
| Onde está o **minuto de atraso** | [05](05-atraso-e-publicacao.md) | [`Publishing/SegmentQueue.cs`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs) |
| O que acontece se a conexão com o YouTube cair no meio | [05 — reconexão](05-atraso-e-publicacao.md) | [`Publishing/DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) |
| Que requisições o programa faz ao YouTube | [06](06-transmissoes-youtube-e-rtmp.md) | [`Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) |
| Como o título e a descrição da live são montados | [12](12-titulo-e-descricao-da-transmissao.md) | [`Broadcasts/BroadcastWriter.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastWriter.cs) |
| Por que o placar demora a aparecer no título | [12 — do mapa ao título](12-titulo-e-descricao-da-transmissao.md) | [`Broadcasts/BroadcastJournal.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastJournal.cs) |
| Como o site fica sabendo qual vídeo do YouTube mostrar na página do servidor (desde a noite de 2026-12-25) | [06 — `BroadcastAnnouncer`](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar) e [02 — as duas chamadas](02-hub-e-deteccao-de-partida.md#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync) | [`Broadcasts/BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs) |
| Por que a chave de stream (a do YouTube, no fim do endereço RTMP) não aparece no log | [05 — a chave fora do log](05-atraso-e-publicacao.md) | [`Publishing/DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) |
| O que acontece se o jogo fechar sozinho durante a live | [07 — falhas](07-diretor-da-sessao.md) | [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) |
| Por que a live continua um minuto depois que a partida acaba | [07 — `Draining`](07-diretor-da-sessao.md) e [05 — drenagem](05-atraso-e-publicacao.md) | os dois acima |
| Qual variável de ambiente muda o quê, e o que deixou de ser variável | [01 — tabela completa](01-inicializacao-e-configuracao.md) | [`Settings/`](../../src/L4D2MatchStream/Settings/) |
| Por que uma exceção não derruba o programa | [01 — `StreamWorker`](01-inicializacao-e-configuracao.md) | [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) |
| Como as texturas, os céus e os outros addons chegam ao jogo sem ninguém copiar arquivo | [13](13-addons-e-fontes.md) | [`Addons/WorkshopInstaller.cs`](../../src/L4D2MatchStream/Addons/WorkshopInstaller.cs) |
| Como acrescentar ou tirar um addon da transmissão | [13 — o segundo arquivo](13-addons-e-fontes.md#o-segundo-arquivo-de-configurações) e o [Runbook](../04-operacao/04-runbook.md#acrescentar-ou-tirar-um-addon-da-transmissão) | [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example) |
| Por que um download de addon não acontece no meio de uma partida | [13 — `AddonWorker`](13-addons-e-fontes.md#addonworker-quando-conferir) | [`Addons/AddonWorker.cs`](../../src/L4D2MatchStream/Addons/AddonWorker.cs) |
| De onde vêm os números da HUD, e como mudar o desenho | [14](14-hud-da-transmissao.md) | [`Hud/HudPainter.cs`](../../src/L4D2MatchStream/Hud/HudPainter.cs) |

## As regras de estilo que o código segue

Você vai reconhecer estas regras em todos os arquivos. Conhecê-las antes poupa tempo na leitura.

### 1. Um tipo por arquivo, em pastas por papel

Cada classe, interface e enum tem o seu arquivo. Dentro de cada assunto, `Enums/` guarda os enums e `Models/` guarda os objetos de dados. Não há classes aninhadas. Por isso `LivePlayer`, que tem **uma** propriedade, ganhou um arquivo só para ela:

```csharp
// Hub/Models/LivePlayer.cs
public class LivePlayer
{
    public required bool IsBot { get; init; }
}
```

### 2. Constantes em `AppConsts`, uma classe parcial dividida por assunto

Nenhuma classe guarda texto ou número "mágico". Tudo que é fixo mora em `AppConsts`, declarada como `public static partial class` em seis arquivos (o quinto, de 2026-12-25; o sexto, de 2026-12-30):

| Arquivo | Exemplos |
|---|---|
| [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs) | `SettingsSection = "Stream"`, `TickInterval` (1 s), `DrainGrace` (2 min), `BroadcastPlanPath`, `YouTubeTokenPath`, `KeyHeader = "Authorization"`, desde a noite de 2026-12-25 `OnAirPath`, `OnAirReportInterval` (20 s) e `EmbedTries` (5, as tentativas do pedido de incorporação por transmissão), desta revisão `OnAirStatusInterval` (1 min, a pergunta ao YouTube com a transmissão no ar), desde 2027-01-01 `DefaultBroadcastsPerMatch` (3, as transmissões por partida, no máximo, quando o site não diz outro número), `MinimumBroadcastsPerMatch` (1) e `MaximumBroadcastsPerMatch` (10), os limites do número que o site diz, `{server}`, `{campaign}`, `{score}`, `{date}`, `TitleMaxLength` (100), `DescriptionMaxLength` (5000), `MinimumDelaySeconds` (60), `MaximumDelaySeconds` (900) e, desde 2026-12-24, os limites do vídeo do plano (`MinimumVideoWidth` 640 a `MaximumVideoWidth` 3840, altura de 360 a 2160, de 15 a 60 quadros por segundo, de 500 a 51000 kbit/s) |
| [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs) | `StatusCommand = "status"`, `PositionCommand = "getpos"`, `ConnectedPattern = "^hostname:"`, `AddressPattern` (`host:porta`, sem começar por hífen), `GameQuitTimeout` (10 s) |
| [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs) | `SegmentNumberPattern = "-%06d.ts"`, `CaptureStallTimeout` (15 s), os argumentos fixos do `ffmpeg`, os marcadores de vídeo (`{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}`, `{videoBuffer}`) e `VideoBufferSeconds` (2) |
| [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) | Os endereços da API do YouTube (desde a noite de 2026-12-25, também `YouTubeStatusUrl`, o da leitura do estado, com `YouTubeLiveStatus = "live"`, e `YouTubeVideoUrl` e `YouTubeVideoStatusUrl`, os do pedido de incorporação, com `YouTubeVideoStatusFields`, os campos do vídeo que voltam como foram lidos; desta revisão, `YouTubeDeleteUrl`, o que apaga uma transmissão, e `YouTubeCreatedStatus`, `YouTubeReadyStatus` e `YouTubeCompleteStatus`, os outros estados que o programa distingue), `YouTubeTimeout` (30 s, o limite de cada chamada) e `YouTubeDateFormat`. O endereço de token do Google e o `grant_type` saíram daqui em 2026-12-24: quem troca o refresh token é o site |
| [`AppConsts.Addons.cs`](../../src/L4D2MatchStream/AppConsts.Addons.cs) | `WorkshopDetailsUrl`, `WorkshopFilePrefix = "workshop_"`, `GameAppId` (550), `AddonDownloadTimeout` (30 min), `AddonsInterval` (6 h), `AddonsRetryInterval` (10 min), `AddonsBusyInterval` (1 min) |
| [`AppConsts.Hud.cs`](../../src/L4D2MatchStream/AppConsts.Hud.cs) | `HudMarker = "L4D2HUD:"`, os marcadores `{hudImage}`, `{hudHeight}` e `{hudTopHeight}`, `HudRefreshInterval` (100 ms), `HudStateLifetime` (5 s), as medidas do desenho (`HudDesignTop`, 272; `HudDesignBottom`, 174) |

A divisão, desde 2026-12-24, tem **três** lugares: o que é da máquina (onde está o site, como abrir o jogo, como capturar) está em `Settings/`; o que é detalhe de implementação está em `AppConsts`; e o que o administrador de um servidor de jogo pode querer mudar (ligar a transmissão, jogadores, título, privacidade, atraso) está no **site** e chega no plano de transmissão. As exceções são os nomes de campos de JSON (`"items"`, `"snippet"`) e as mensagens de log, que ficam no lugar onde são usados.

### 3. Enum em vez de texto para conjuntos fechados

`SessionState`, `ServerState`, `GameState`, `BroadcastKind` e `BroadcastPrivacy` são enums. O texto só existe na borda: no JSON do site (lido com `JsonStringEnumConverter`), na configuração (`Stream__Broadcast__Kind=YouTube`, convertido pelo .NET) e no corpo enviado ao YouTube (`status.ToLowerInvariant()`, sobre o nome da privacidade do plano).

### 4. O relógio é sempre o `TimeProvider`

Nenhuma classe chama `DateTime.Now` nem `Task.Delay(tempo)` sem relógio. Todas recebem um `TimeProvider`:

```csharp
var now = time.GetUtcNow();
await Task.Delay(AppConsts.TickInterval, time, stoppingToken);
```

Em produção ele é `TimeProvider.System`. Nos testes é um `FakeTimeProvider`, que só anda quando o teste manda. É por isso que os testes do diretor (61 métodos, 71 casos) simulam minutos de transmissão em milissegundos. Mais sobre isso em [.NET Worker](../02-fundamentos/08-dotnet-worker.md).

### 5. Interface para o que toca o mundo externo, classe concreta para a lógica

Veja a tabela [O que toca o mundo externo](#o-que-toca-o-mundo-externo). A regra não é "interface para tudo": `MatchDetector` e `SegmentQueue` não têm interface porque não há o que substituir nos testes.

### 6. Outras marcas do estilo

| Marca | Exemplo |
|---|---|
| **Construtor primário**: as dependências viram parâmetros da classe | `public class HubClient(HttpClient http, HubSettings settings, ILogger<HubClient> logger)` |
| **Configuração como objeto simples**, com `init` e valor padrão, sem `IOptions<T>` | `public int ConsolePort { get; init; } = 27999;` |
| **Método assíncrono termina em `Async`** e recebe o `CancellationToken` por último | `Task<GameState> StateAsync(CancellationToken cancellationToken)` |
| **Resultado intermediário ganha nome**, em vez de chamadas encadeadas | `var number = id.ToString(CultureInfo.InvariantCulture);` e, na linha seguinte, `GetAsync<MatchDetails>(... + number, ...)` em `HubClient.MatchAsync` |
| **Inicializador de objeto com uma propriedade por linha** | Veja `new ProcessStartInfo { ... }` em `GameClient.Start` |
| **Pequenos métodos no tipo dono do dado**, em vez de funções auxiliares soltas | `ServerSummary.HasAddress()`, `MatchDetails.Score()`, `MatchDetails.Mvp()` |
| **Poucos comentários**: o código inteiro tem **26** linhas de comentário (contagem da noite de 2026-12-25; sete delas nos addons, três no `BroadcastAnnouncer` e três no `YouTubeBroadcastService`), e cada uma diz um porquê que os nomes não dizem (por exemplo, em `BroadcastJournal.FollowAsync` e em `MatchDetector.Observe`); no resto, os nomes carregam a intenção | `AGameThatLeavesTheServerHasOneCheckToComeBackByItself` é o nome de um teste |
| **Mensagens de log em inglês, frases inteiras** | `"The game was started at {Width}x{Height} to join {Address}."` |

## Testes do módulo

Esta página é um mapa; os testes estão descritos em cada página. O resumo:

| Arquivo de teste | Testes | O que cobre | Página |
|---|---|---|---|
| `Matches/MatchDetectorTests.cs` | 13 | A histerese, com as regras vindas do plano; a transmissão desligada; a falta de plano; desde 2026-12-25, o servidor que ainda não carregou o modo de partida | [02](02-hub-e-deteccao-de-partida.md) |
| `Hub/HubClientTests.cs` | 21 (19 métodos; um deles com três linhas de dados) | As chamadas ao site (sete, desde a noite de 2026-12-25; cinco antes), a chave de transmissão no cabeçalho (e só nas chamadas que a pedem), os erros, desde 2026-12-24 o vídeo do plano (com e sem os campos) e, desde a noite de 2026-12-25, os dois avisos do vídeo no ar | [02](02-hub-e-deteccao-de-partida.md) |
| `Hub/BroadcastPlanTests.cs` | 9 (4 métodos; um deles com seis linhas de dados) | O vídeo do plano vem antes do das configurações; sem ele, vale o das configurações; um número fora dos limites volta para o limite; as transmissões por partida ficam entre 1 e 10 e são três quando o site não diz | [02](02-hub-e-deteccao-de-partida.md) |
| `Capture/VideoFormatTests.cs` | 3 | A troca dos marcadores de vídeo nos argumentos; a folga de dois segundos; um argumento sem marcador fica como está | [04](04-captura.md) |
| `Capture/CaptureEncoderTests.cs` | 6 | O `CaptureEncoder` de verdade, com um script no lugar do `ffmpeg`: a captura que não grava nada, a que fechou e a que foi parada não estão capturando; a que é iniciada de novo; e a HUD que sai da captura seguinte quando a anterior não gravou nada com ela | [04](04-captura.md) |
| `Extensions/ProcessExtensionsTests.cs` | 3 | Esperar um programa fechar: o que fecha a tempo é deixado fechar, o que demora é morto, e também quando quem esperava desiste | [04](04-captura.md) |
| `Game/GameClientTests.cs` | 17 | Os três estados do jogo, contra um console de mentira numa porta TCP de verdade. Eram 4; os 8 da noite de 2026-12-25 são da regra que espera o jogo desenhar a partida; quatro são desta revisão: três de uma linha de chat que imita uma resposta do console e um do jogo iniciado sem as configurações do programa | [03](03-cliente-do-jogo.md) |
| `Publishing/SegmentQueueTests.cs` | 6 | O atraso | [05](05-atraso-e-publicacao.md) |
| `Publishing/DelayedPublisherTests.cs` | 5 | O publicador sobrevive a um segmento que não pôde ser enviado, e diz quanto vídeo já saiu quando o envio é aberto de novo; desta revisão, a chave de stream escondida no que o `ffmpeg` do envio diz e a parada de que se desiste | [05](05-atraso-e-publicacao.md) |
| `Broadcasts/YouTubeBroadcastServiceTests.cs` | 36 (27 métodos; três deles com linhas de dados: oito, duas e duas) | As requisições ao YouTube (contra um servidor HTTP de mentira), com o token de acesso vindo do site; uma resposta que demora ou que não pode ser lida falha como uma recusada; um pedido cancelado pelo próprio programa continua sendo um cancelamento; desde a noite de 2026-12-25, a pergunta "esta transmissão já está no ar?" e o pedido para o vídeo tocar em outros sites; desta revisão, os oito estados da transmissão, o fim que pergunta o estado antes de agir e o apagar da transmissão que não pôde ser ligada à chave ou nunca entrou no ar | [06](06-transmissoes-youtube-e-rtmp.md) |
| `Broadcasts/BroadcastWriterTests.cs` | 8 | O título (com o molde do plano), a descrição, o MVP e os limites do YouTube | [12](12-titulo-e-descricao-da-transmissao.md) |
| `Broadcasts/BroadcastJournalTests.cs` | 8 | Quando ler o site e quando escrever, com o atraso | [12](12-titulo-e-descricao-da-transmissao.md) |
| `Broadcasts/BroadcastAnnouncerTests.cs` | 22 | Quando dizer ao site qual vídeo está no ar: só depois de o YouTube tocar a transmissão, de novo a cada anúncio, e o aviso de fim uma vez; e o pedido de incorporação, repetido depois de uma recusa, cinco vezes no máximo (noite de 2026-12-25); a posição do vídeo para os clipes (2026-12-29); desta revisão, a pergunta de um minuto com a transmissão no ar e a transmissão que o YouTube encerrou | [06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncertests--22-testes) |
| `Sessions/StreamDirectorTests.cs` | 71 (61 métodos; dois deles com várias linhas de dados) | A máquina de estados, com peças de mentira; a leitura do plano; o vídeo escolhido uma vez por transmissão; os comandos enviados ao jogo; desde 2026-12-25, o jogo que não é reiniciado enquanto a criação da transmissão é recusada e o jogo que só volta a um servidor com modo de partida; do fim desse dia, o jogo que entra de novo enquanto o site não responde e o site avisado do vídeo no ar até a fila esvaziar; desta revisão, a parada que falha e a transmissão que o YouTube encerra no meio da partida, seguida de outra; de 2027-01-01, o limite de três transmissões por partida | [07](07-diretor-da-sessao.md) |
| `Sessions/StreamWorkerTests.cs` | 2 | O laço sobrevive a uma criação que o YouTube recusa, e tenta de novo; a parada do serviço fecha o que está aberto e encerra a transmissão no ar | [01](01-inicializacao-e-configuracao.md) |
| `Settings/HubSettingsTests.cs` | 8 (1 método com oito linhas de dados) | A chave só vai para um endereço `https`, ou `http` da própria máquina; `ftp://localhost` não passa. `AllowHttp` não entra no teste: é lido pelo `Program.cs` | [01](01-inicializacao-e-configuracao.md) |
| `Addons/WorkshopInstallerTests.cs` | 16 (13 métodos; um deles com quatro linhas de dados) | Os addons da Workshop, contra um servidor HTTP de mentira e uma pasta temporária: baixar, não baixar de novo, atualizar, remover o que saiu da lista, deixar o que foi copiado à mão, e não mexer em nada quando a Steam não responde (2026-12-25); desta revisão, o download que passa do tamanho que a Steam informou | [13](13-addons-e-fontes.md) |
| `Addons/FontInstallerTests.cs` | 9 (8 métodos; um deles com duas linhas de dados) | As fontes: só os arquivos de fonte de um `.zip`, sem as pastas dele; cada endereço uma vez; só `https` (2026-12-25); desta revisão, o `.zip` cujas fontes ocupam mais do que o limite | [13](13-addons-e-fontes.md) |
| `Addons/ChatFontInstallerTests.cs` | 17 (13 métodos; dois deles com três linhas de dados cada) | A fonte maior do chat: o addon montado a partir do pacote do próprio jogo, refeito quando o percentual muda e removido no tamanho do jogo; e os casos em que nada é montado (2026-12-27) | [13](13-addons-e-fontes.md) |
| `Addons/AddonWorkerTests.cs` | 1 | Nada é baixado enquanto o jogo está aberto | [13](13-addons-e-fontes.md) |
| `Hud/HudImageTests.cs`, `HudReaderTests.cs`, `HudFrameTests.cs`, `BroadcastHudTests.cs`, `HudClockTests.cs`, `HudHealthBarTests.cs`, `HudPainterTests.cs` | 78 (56 métodos, em sete arquivos) | A HUD: uma imagem de cada situação em `artifacts/hud`, para comparar olhando, num teste que falha se uma linha da cena não for lida ou se o desenho sair só com a marca; a leitura das linhas do plugin, com a linha que começa pelo nome de um jogador e o próximo Tank que não é um dos infectados; os tempos contados entre duas leituras; a cor da barra de vida; a fonte e as imagens carregadas só no primeiro desenho; e o que acontece quando os dados param ou o desenho falha (2026-12-30) | [14](14-hud-da-transmissao.md) |

São **370** casos de teste (305 métodos), em 27 classes, medidos em 2027-01-02, com os dos espectadores e do envio menor da HUD: `dotnet test --configuration Release` mostrou `Passed: 370`. Eram 359 (296 métodos) em 2027-01-01, com os do limite de transmissões por partida, 350 (292 métodos) em 2026-12-31, no código desta revisão, e 296 na `main` desse dia. Eram 204, em 16 classes, com o código da `main` no fim da noite de 2026-12-25 (8 vieram com a regra que espera o jogo desenhar a partida, dos pull requests #16 a #18, todos em `GameClientTests`; antes deles, `dotnet test` mostrou `Passed: 196`; eram 191 antes da revisão do pedido de incorporação, do pull request #15, que trouxe 5; eram 186 antes das correções da incorporação, dos pull requests #12 a #14, que trouxeram 5; eram 167 em 15 classes antes do aviso do vídeo no ar, que trouxe 19; eram 143 em 13 classes antes do instalador de addons e de fontes, que trouxe 23, e do ajuste da regra de reentrada, que trouxe 1, os três publicados nessa noite pelo pull request #11; eram 142 antes da revisão de código da tarde desse dia, que trouxe um; eram 42 em 2026-12-23; 115 antes da qualidade do vídeo configurável; 128 antes da revisão de organização; 139 antes da segunda revisão, que veio logo depois; 140 no fim de 2026-12-24, com as duas revisões publicadas nessa noite, pelo pull request #6). Dois dos testes novos de 2026-12-25 acompanham correções de defeitos vistos em produção, na noite de 2026-12-24 e na primeira live de verdade; o código delas foi **publicado** no mesmo dia (pull request #8; a imagem chegou à máquina na revisão `61830e7`). Num teste em produção desse dia, com um jogador de verdade, a regra do modo de partida foi vista: com o servidor ainda no jogo comum, o programa não abriu o jogo. A do prazo renovado não apareceu nesse teste em particular: quem a confere é o teste unitário ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331) · [Pontos de atenção](../06-pontos-de-atencao.md)). Não têm teste unitário as classes que só fazem sentido com o mundo real: `RtmpBroadcastService` e `Program.cs`. O `SegmentDirectory` não tem uma classe de teste só dele, mas é usado de verdade nos testes da captura e do publicador. O `CaptureEncoder` e o `AddonWorker` estavam nesta lista até ganharem os seus, que cobrem uma parte do que fazem. `GameClient`, `DelayedPublisher` e `StreamWorker` têm teste só para uma parte do que fazem (a leitura do estado do jogo; a falha de um segmento, a posição do vídeo, a chave escondida e a parada do envio; a nova tentativa depois de um erro e a parada do serviço); o resto delas, como iniciar o jogo ou enviar vídeo de verdade, foi exercitado no teste do contêiner e no teste ponta a ponta ([O que foi testado](../05-testes/01-o-que-foi-testado.md)).

> 🧪 **Experimente.** Na raiz do repositório:
>
> ```bash
> dotnet test
> ```
>
> São 370 casos, medidos em 2027-01-02 (a saída registrada em 2026-12-23, com o código daquele dia, foi `Passed!  - Failed: 0, Passed: 42, Skipped: 0, Total: 42`). Para rodar uma pasta só: `dotnet test --filter "FullyQualifiedName~MatchDetectorTests"` (13 testes).

## ✅ Autoavaliação

1. Qual é a única classe que conhece todas as outras peças?
   <details><summary>Resposta</summary>O <code>StreamDirector</code>. Ele recebe as cinco interfaces, o <code>MatchDetector</code>, o <code>BroadcastJournal</code> e, desde a noite de 2026-12-25, o <code>BroadcastAnnouncer</code> no construtor. As peças não se chamam entre si; as exceções são o <code>BroadcastJournal</code> e o <code>BroadcastAnnouncer</code>, que usam o cliente do site e o serviço de transmissão.</details>
2. `CaptureEncoder` e `DelayedPublisher` nunca se chamam. Como o vídeo passa de um para o outro?
   <details><summary>Resposta</summary>Pela pasta de buffer. O <code>ffmpeg</code> da captura escreve arquivos <code>.ts</code>; o publicador lista a pasta, espera o atraso e envia cada arquivo. O objeto que os dois compartilham é o <code>SegmentDirectory</code>.</details>
3. Por que `MatchDetector` não tem interface e `GameClient` tem?
   <details><summary>Resposta</summary>O <code>MatchDetector</code> é lógica pura: recebe o plano de transmissão, o estado do servidor e a hora, e não toca em nada. Não há o que trocar num teste. O <code>GameClient</code> inicia processos e abre conexões TCP; nos testes do diretor ele é substituído pelo <code>FakeGameClient</code>.</details>
4. Onde você procura o valor `15 s` do "tempo sem segmento novo para considerar a captura travada"? E os `15 s` entre duas verificações do jogo?
   <details><summary>Resposta</summary>O primeiro é detalhe de implementação: <code>AppConsts.CaptureStallTimeout</code>, em <code>AppConsts.Capture.cs</code>. O segundo é configuração: <code>GameSettings.CheckInterval</code> (<code>Stream:Game:CheckInterval</code>).</details>
5. Quais partes do código **não** têm teste unitário, e por quê?
   <details><summary>Resposta</summary><code>RtmpBroadcastService</code> e <code>Program.cs</code> não têm nenhum, e o <code>SegmentDirectory</code> só aparece dentro dos testes da captura e do publicador. <code>CaptureEncoder</code>, <code>GameClient</code>, <code>DelayedPublisher</code>, <code>StreamWorker</code> e <code>AddonWorker</code> têm teste só para uma parte; nos da captura, do publicador e do jogo, um script ou um console de mentira fica no lugar do <code>ffmpeg</code> e do jogo. O que inicia o jogo e envia vídeo de verdade foi exercitado no teste do contêiner e no teste ponta a ponta.</details>
6. Um administrador quer que um servidor só seja transmitido com 8 jogadores. Onde ele muda isso, e por qual objeto o número chega ao `MatchDetector`?
   <details><summary>Resposta</summary>No site, na aba Transmissão do servidor de jogo (campo "Mínimo de jogadores"). O programa lê o <strong>plano de transmissão</strong> (<code>BroadcastPlan</code>) a cada minuto, com a chave de transmissão, e o diretor o entrega ao detector a cada observação. Não há variável de ambiente para isso desde 2026-12-24.</details>
