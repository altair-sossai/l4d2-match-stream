# O código, peça por peça

[← .NET Worker](../02-fundamentos/08-dotnet-worker.md) · [Início](../README.md) · Próximo: [Inicialização e configuração →](01-inicializacao-e-configuracao.md)

Pasta: [`src/L4D2MatchStream/`](../../src/L4D2MatchStream/)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o programa é um **worker .NET** pequeno (39 arquivos C#, menos de 1.500 linhas) em que uma classe, o `StreamDirector`, decide **o que fazer agora**, e cinco peças atrás de interfaces fazem o trabalho sujo: perguntar ao site, abrir o jogo, capturar a tela, segurar o vídeo por um minuto e criar a transmissão.

Esta seção percorre o código C# do repositório, uma pasta por página. Cada página mostra o código real, explica linha a linha, diz o que foi testado e termina com perguntas para você conferir se entendeu.

> 💡 **Analogia.** Pense numa pequena equipe de TV sem ninguém na sala. O **diretor** (`StreamDirector`) olha o relógio uma vez por segundo e dá as ordens. O **olheiro** (`HubClient` + `MatchDetector`) avisa se há partida. O **operador de câmera** (`GameClient`) abre o jogo e entra no servidor. O **gravador** (`CaptureEncoder`) grava em fitas de 2 segundos. O **arquivista** (`DelayedPublisher`) guarda cada fita por um minuto antes de colocá-la no ar. O **produtor** (`IBroadcastService`) abre e fecha a transmissão no YouTube. A analogia deixa de valer num ponto: aqui ninguém trabalha em paralelo por conta própria. Só o arquivista tem uma tarefa em segundo plano; todos os outros só agem quando o diretor chama.

## A árvore de pastas

```
src/L4D2MatchStream/
├── Program.cs                  ← monta a configuração e registra os serviços
├── appsettings.json            ← só o formato do log
├── AppConsts.cs                ← constantes gerais (seção "Stream", intervalo do tick, placeholders do título)
├── AppConsts.Game.cs           ← constantes do jogo (comandos do console, tempos de escuta)
├── AppConsts.Capture.cs        ← constantes da captura e da publicação (nomes dos segmentos, argumentos fixos do ffmpeg)
├── AppConsts.YouTube.cs        ← constantes do YouTube (endereços da API)
├── Settings/                   ← as classes que recebem a configuração (uma por assunto)
├── Sessions/                   ← o ciclo de vida de uma transmissão
│   ├── StreamWorker.cs         ← o laço de 1 segundo
│   ├── StreamDirector.cs       ← a máquina de estados
│   └── Enums/SessionState.cs   ← Idle | Starting | Live | Draining
├── Hub/                        ← a pergunta ao site: "como está o servidor agora?"
│   ├── IHubClient.cs, HubClient.cs
│   ├── Enums/ServerState.cs
│   └── Models/                 ← ServerLive, ServerSummary, LivePlayer
├── Matches/
│   └── MatchDetector.cs        ← "isso é uma partida?" (com histerese)
├── Game/
│   └── IGameClient.cs, GameClient.cs       ← abre o jogo, fala com ele pela porta de console, fecha
├── Capture/
│   ├── ICaptureEncoder.cs, CaptureEncoder.cs   ← o ffmpeg que grava tela e som em segmentos
│   └── SegmentDirectory.cs     ← a pasta dos segmentos (nomes, listagem, limpeza)
├── Publishing/
│   ├── IStreamPublisher.cs, DelayedPublisher.cs   ← envia cada segmento só depois do atraso
│   ├── SegmentQueue.cs         ← a fila que mede a idade de cada segmento
│   └── Segment.cs              ← um arquivo + o instante em que ficou completo
└── Broadcasts/                 ← "para onde o vídeo vai"
    ├── IBroadcastService.cs
    ├── RtmpBroadcastService.cs     ← um endereço RTMP fixo
    ├── YouTubeBroadcastService.cs  ← cria e encerra a transmissão pela API do YouTube
    ├── Enums/                  ← BroadcastKind, BroadcastPrivacy
    └── Models/                 ← Broadcast, BroadcastDescription, YouTubeStream
```

Os testes ficam em [`tests/L4D2MatchStream.Tests/`](../../tests/L4D2MatchStream.Tests/), com a mesma divisão de pastas, mais `Fakes/` (as peças de mentira que os testes do diretor usam).

## As páginas desta seção

| # | Página | O que você aprende |
|---|---|---|
| 01 | [Inicialização e configuração](01-inicializacao-e-configuracao.md) | `Program.cs` linha a linha, todas as configurações, de onde vem cada valor, o `StreamWorker` |
| 02 | [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md) | A chamada ao site, o JSON de resposta, a histerese do `MatchDetector` |
| 03 | [Cliente do jogo](03-cliente-do-jogo.md) | Como o programa abre o jogo, conversa com ele por TCP e o fecha |
| 04 | [Captura](04-captura.md) | A linha de comando do `ffmpeg` montada peça a peça, os segmentos, a captura travada |
| 05 | [Atraso e publicação](05-atraso-e-publicacao.md) | O coração do requisito de 1 minuto: a fila em disco e o segundo `ffmpeg` |
| 06 | [Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md) | Cada requisição feita ao YouTube, o título, a chave de transmissão |
| 07 | [Diretor da sessão](07-diretor-da-sessao.md) | A máquina de estados completa e o que acontece em cada falha |
| 08 | [Imagem e scripts](08-imagem-e-scripts.md) | O Dockerfile, o `entrypoint.sh` e o `stream-game` |
| 09 | [Plugin da câmera](09-plugin-stream-camera.md) | O plugin `l4d2_stream_camera` |
| 10 | [Plugin da conta de transmissão e imunidade](10-plugin-broadcast-accounts-e-imunidade.md) | O plugin `l4d2_broadcast_accounts` e a imunidade da conta |
| 11 | [Plugins que ignoram a conta](11-plugins-que-ignoram-a-conta.md) | Os plugins que tratam a conta de transmissão "como se não existisse" |

Ordem sugerida para a primeira leitura: 01 → 02 → 07 (para ter o mapa de estados na cabeça) → 03 → 04 → 05 → 06. Se preferir seguir o caminho do vídeo, leia na ordem numérica.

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

    IH -.implementada por.-> H["HubClient"]
    IG -.-> G["GameClient"]
    IC -.-> C["CaptureEncoder"]
    IP -.-> DP["DelayedPublisher"]
    IB -.-> R["RtmpBroadcastService"]
    IB -.-> Y["YouTubeBroadcastService"]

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

- **Só o `StreamDirector` conhece todo mundo.** `HubClient` não sabe que existe jogo; `CaptureEncoder` não sabe que existe YouTube. Nenhuma peça chama outra peça: quem liga uma à outra é o diretor.
- **A única ligação "por baixo" é a pasta de buffer.** `CaptureEncoder` e `DelayedPublisher` nunca se falam. Um escreve arquivos, o outro lê. O `SegmentDirectory` é o único objeto que os dois compartilham.
- **As configurações não aparecem no diagrama** para não poluir, mas todas as classes recebem a sua (`HubSettings`, `GameSettings`...) no construtor. A tabela de quem usa cada uma está na [página 01](01-inicializacao-e-configuracao.md).

### O que toca o mundo externo

| Classe | Toca em... | Como | Tem interface? |
|---|---|---|---|
| `HubClient` | O site | `HttpClient`, `GET` | `IHubClient` |
| `GameClient` | O processo do jogo e a porta de console dele | `Process`, `TcpClient` | `IGameClient` |
| `CaptureEncoder` | Um processo `ffmpeg` | `Process` (escreve `q` no stdin) | `ICaptureEncoder` |
| `DelayedPublisher` | Outro processo `ffmpeg` e os arquivos dos segmentos | `Process` (escreve os segmentos no stdin), `File` | `IStreamPublisher` |
| `YouTubeBroadcastService` | A API do YouTube | `HttpClient` | `IBroadcastService` |
| `SegmentDirectory` | A pasta de buffer | `Directory`, `File` | Não (só é usada pelas duas classes acima) |
| `MatchDetector`, `SegmentQueue`, `StreamDirector` | Nada | Lógica pura | Não precisam |

A última linha é a que torna o projeto testável: as três classes que **decidem** não tocam em nada. Elas recebem a hora como parâmetro ou por `TimeProvider`, e os testes as exercitam com um relógio de mentira e peças de mentira.

## Quero entender X → leia Y

| Quero entender... | Leia | Arquivo principal |
|---|---|---|
| Por que o programa não abre o jogo assim que alguém entra no servidor | [02 — histerese](02-hub-e-deteccao-de-partida.md) | [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs) |
| Como o programa sabe que o jogo **entrou** no servidor | [03 — `status` e `hostname:`](03-cliente-do-jogo.md) | [`Game/GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) |
| De onde vem o `-netconport 27999` | [03](03-cliente-do-jogo.md) e [01 — placeholders](01-inicializacao-e-configuracao.md) | [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) |
| O que exatamente o `ffmpeg` da captura recebe | [04](04-captura.md) | [`Capture/CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) |
| Onde está o **minuto de atraso** | [05](05-atraso-e-publicacao.md) | [`Publishing/SegmentQueue.cs`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs) |
| O que acontece se a conexão com o YouTube cair no meio | [05 — reconexão](05-atraso-e-publicacao.md) | [`Publishing/DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) |
| Que requisições o programa faz ao YouTube | [06](06-transmissoes-youtube-e-rtmp.md) | [`Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) |
| Como o título da live é montado | [06 — título](06-transmissoes-youtube-e-rtmp.md) e [07](07-diretor-da-sessao.md) | [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) |
| O que acontece se o jogo fechar sozinho durante a live | [07 — falhas](07-diretor-da-sessao.md) | [`Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) |
| Por que a live continua um minuto depois que a partida acaba | [07 — `Draining`](07-diretor-da-sessao.md) e [05 — drenagem](05-atraso-e-publicacao.md) | os dois acima |
| Qual variável de ambiente muda o quê | [01 — tabela completa](01-inicializacao-e-configuracao.md) | [`Settings/`](../../src/L4D2MatchStream/Settings/) |
| Por que uma exceção não derruba o programa | [01 — `StreamWorker`](01-inicializacao-e-configuracao.md) | [`Sessions/StreamWorker.cs`](../../src/L4D2MatchStream/Sessions/StreamWorker.cs) |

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

Nenhuma classe guarda texto ou número "mágico". Tudo que é fixo mora em `AppConsts`, declarada como `public static partial class` em quatro arquivos:

| Arquivo | Exemplos |
|---|---|
| [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs) | `SettingsSection = "Stream"`, `TickInterval` (1 s), `DrainGrace` (2 min), `{server}`, `{campaign}`, `{date}` |
| [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs) | `StatusCommand = "status"`, `ConnectedMarker = "hostname:"`, `GameQuitTimeout` (10 s) |
| [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs) | `SegmentNumberPattern = "-%06d.ts"`, `CaptureStallTimeout` (15 s), os argumentos fixos do `ffmpeg` |
| [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) | Os endereços da API e o `grant_type` |

A divisão entre **constante** e **configuração** é: o que o operador pode querer mudar por servidor está em `Settings/`; o que é detalhe de implementação está em `AppConsts`. As exceções são os nomes de campos de JSON (`"access_token"`, `"items"`) e as mensagens de log, que ficam no lugar onde são usados.

### 3. Enum em vez de texto para conjuntos fechados

`SessionState`, `ServerState`, `BroadcastKind` e `BroadcastPrivacy` são enums. O texto só existe na borda: no JSON do site (lido com `JsonStringEnumConverter`), na configuração (`Stream__Broadcast__Kind=YouTube`, convertido pelo .NET) e no corpo enviado ao YouTube (`privacy.ToLowerInvariant()`).

### 4. O relógio é sempre o `TimeProvider`

Nenhuma classe chama `DateTime.Now` nem `Task.Delay(tempo)` sem relógio. Todas recebem um `TimeProvider`:

```csharp
var now = time.GetUtcNow();
await Task.Delay(AppConsts.TickInterval, time, stoppingToken);
```

Em produção ele é `TimeProvider.System`. Nos testes é um `FakeTimeProvider`, que só anda quando o teste manda. É por isso que os 19 testes do diretor simulam minutos de transmissão em milissegundos. Mais sobre isso em [.NET Worker](../02-fundamentos/08-dotnet-worker.md).

### 5. Interface para o que toca o mundo externo, classe concreta para a lógica

Veja a tabela [O que toca o mundo externo](#o-que-toca-o-mundo-externo). A regra não é "interface para tudo": `MatchDetector` e `SegmentQueue` não têm interface porque não há o que substituir nos testes.

### 6. Outras marcas do estilo

| Marca | Exemplo |
|---|---|
| **Construtor primário**: as dependências viram parâmetros da classe | `public class HubClient(HttpClient http, HubSettings settings, ILogger<HubClient> logger)` |
| **Configuração como objeto simples**, com `init` e valor padrão, sem `IOptions<T>` | `public int ConsolePort { get; init; } = 27999;` |
| **Método assíncrono termina em `Async`** e recebe o `CancellationToken` por último | `Task<bool> IsConnectedAsync(CancellationToken cancellationToken)` |
| **Resultado intermediário ganha nome**, em vez de chamadas encadeadas | `var localNow = time.GetLocalNow();` e, na linha seguinte, `var date = localNow.ToString(...)` |
| **Inicializador de objeto com uma propriedade por linha** | Veja `new ProcessStartInfo { ... }` em `GameClient.Start` |
| **Sem comentários**: o código não tem nenhum; os nomes carregam a intenção | `AGameThatLeavesTheServerHasOneCheckToComeBackByItself` é o nome de um teste |
| **Mensagens de log em inglês, frases inteiras** | `"The game was started to join {Address}."` |

## Testes do módulo

Esta página é um mapa; os testes estão descritos em cada página. O resumo:

| Arquivo de teste | Testes | O que cobre | Página |
|---|---|---|---|
| `Matches/MatchDetectorTests.cs` | 7 | A histerese | [02](02-hub-e-deteccao-de-partida.md) |
| `Hub/HubClientTests.cs` | 4 | A chamada ao site e os erros | [02](02-hub-e-deteccao-de-partida.md) |
| `Publishing/SegmentQueueTests.cs` | 6 | O atraso | [05](05-atraso-e-publicacao.md) |
| `Broadcasts/YouTubeBroadcastServiceTests.cs` | 6 | As requisições ao YouTube (contra um servidor HTTP de mentira) | [06](06-transmissoes-youtube-e-rtmp.md) |
| `Sessions/StreamDirectorTests.cs` | 19 | A máquina de estados, com peças de mentira | [07](07-diretor-da-sessao.md) |

São **42** testes unitários. Não têm teste unitário as classes que só fazem sentido com o mundo real: `GameClient`, `CaptureEncoder`, `SegmentDirectory`, `DelayedPublisher`, `RtmpBroadcastService`, `StreamWorker` e `Program.cs`. Elas foram exercitadas no teste do contêiner e no teste ponta a ponta ([O que foi testado](../05-testes/01-o-que-foi-testado.md)).

> 🧪 **Experimente.** Na raiz do repositório:
>
> ```bash
> dotnet test
> ```
>
> Saída real (2026-12-23): `Passed!  - Failed: 0, Passed: 42, Skipped: 0, Total: 42`. Para rodar uma pasta só: `dotnet test --filter "FullyQualifiedName~MatchDetectorTests"` (7 testes).

## ✅ Autoavaliação

1. Qual é a única classe que conhece todas as outras peças?
   <details><summary>Resposta</summary>O <code>StreamDirector</code>. Ele recebe as cinco interfaces e o <code>MatchDetector</code> no construtor. Nenhuma das peças chama outra.</details>
2. `CaptureEncoder` e `DelayedPublisher` nunca se chamam. Como o vídeo passa de um para o outro?
   <details><summary>Resposta</summary>Pela pasta de buffer. O <code>ffmpeg</code> da captura escreve arquivos <code>.ts</code>; o publicador lista a pasta, espera o atraso e envia cada arquivo. O objeto que os dois compartilham é o <code>SegmentDirectory</code>.</details>
3. Por que `MatchDetector` não tem interface e `GameClient` tem?
   <details><summary>Resposta</summary>O <code>MatchDetector</code> é lógica pura: recebe o estado do servidor e a hora, e não toca em nada. Não há o que trocar num teste. O <code>GameClient</code> inicia processos e abre conexões TCP; nos testes do diretor ele é substituído pelo <code>FakeGameClient</code>.</details>
4. Onde você procura o valor `15 s` do "tempo sem segmento novo para considerar a captura travada"? E os `15 s` entre duas verificações do jogo?
   <details><summary>Resposta</summary>O primeiro é detalhe de implementação: <code>AppConsts.CaptureStallTimeout</code>, em <code>AppConsts.Capture.cs</code>. O segundo é configuração: <code>GameSettings.CheckInterval</code> (<code>Stream:Game:CheckInterval</code>).</details>
5. Quais partes do código **não** têm teste unitário, e por quê?
   <details><summary>Resposta</summary><code>GameClient</code>, <code>CaptureEncoder</code>, <code>SegmentDirectory</code>, <code>DelayedPublisher</code>, <code>RtmpBroadcastService</code>, <code>StreamWorker</code> e <code>Program.cs</code>. Elas iniciam processos, abrem portas e mexem em arquivos; foram exercitadas no teste do contêiner e no teste ponta a ponta.</details>
