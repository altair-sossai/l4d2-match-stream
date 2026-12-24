# Hub e detecção de partida

[← Inicialização e configuração](01-inicializacao-e-configuracao.md) · [Início](../README.md) · Próximo: [Cliente do jogo →](03-cliente-do-jogo.md)

Arquivos: [`Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) · [`Hub/Models/`](../../src/L4D2MatchStream/Hub/Models/) · [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** a cada 10 segundos o programa pergunta ao site "como está o servidor agora?", e o `MatchDetector` transforma essas respostas soltas numa decisão estável ("há partida" / "não há"), que só muda depois de a novidade **se manter** por um tempo.

## Para que serve

O programa não está dentro do servidor de jogo. Para saber se há partida, ele depende de quem já sabe: o **L4D2 PlayStats Hub** (o site), que recebe o estado ao vivo de cada servidor e o expõe numa API pública.

Duas classes dividem o trabalho:

| Classe | Pergunta que responde | Toca o mundo externo? |
|---|---|---|
| `HubClient` | "O que o site diz sobre o servidor **agora**?" | Sim (HTTP) |
| `MatchDetector` | "Juntando as últimas respostas, isso é uma **partida**?" | Não (lógica pura) |

Quem as conecta é o `StreamDirector`, no início de cada passo:

```csharp
if (now >= nextPoll)
{
    live = await hub.LiveAsync(cancellationToken);
    detector.Observe(live, now);
    nextPoll = now + hubSettings.PollInterval;
}
```

O resto do diretor só olha `detector.IsActive`.

> 💡 **Analogia.** O `HubClient` é alguém que olha pela janela a cada 10 segundos e descreve o que vê. O `MatchDetector` é um **termostato**: ele não liga o aquecedor no instante em que a temperatura cai um grau, nem desliga quando sobe um grau. Espera a mudança se firmar. A analogia deixa de valer num ponto: um termostato usa duas temperaturas diferentes para ligar e desligar; o detector usa **o mesmo** limite de jogadores e dois **tempos** diferentes.

## Tipos

```csharp
public class ServerLive                       // Hub/Models/ServerLive.cs
{
    public required ServerSummary Server { get; init; }
    public IReadOnlyList<LivePlayer> Survivors { get; init; } = [];
    public IReadOnlyList<LivePlayer> Infected { get; init; } = [];

    public int HumanPlayers()
    {
        var survivors = Survivors.Count(player => !player.IsBot);
        var infected = Infected.Count(player => !player.IsBot);

        return survivors + infected;
    }
}

public class ServerSummary                    // Hub/Models/ServerSummary.cs
{
    public required string Name { get; init; }
    public string? Address { get; init; }
    public required ServerState State { get; init; }
    public string? Campaign { get; init; }
}

public class LivePlayer                       // Hub/Models/LivePlayer.cs
{
    public required bool IsBot { get; init; }
}

public enum ServerState { Waiting, Online, Offline, InvalidKey }   // Hub/Enums/ServerState.cs
```

O programa modela **só o que usa**. A resposta do site tem muito mais (o mapa, a rodada, a vida de cada jogador, os espectadores); tudo isso é ignorado na leitura.

| Campo | Para que o programa usa |
|---|---|
| `Server.Name` | `{server}` no título da transmissão; mensagens de log |
| `Server.Address` | O endereço que o jogo recebe no `+connect`. Sem ele (`null`) o diretor não abre o jogo |
| `Server.State` | Só `Online` conta como servidor em que pode haver partida |
| `Server.Campaign` | `{campaign}` no título |
| `Survivors[].IsBot`, `Infected[].IsBot` | Contar os jogadores **humanos** |

Repare no que **não** está modelado: os **espectadores**. A conta de transmissão entra no servidor como espectadora, então ela nunca conta como jogador. Se contasse, a própria transmissão poderia manter "viva" uma partida que já esvaziou.

A palavra `required` tem efeito na leitura do JSON: se a resposta não trouxer `server`, `server.name`, `server.state` ou o `isBot` de algum jogador, a leitura falha (e, como você verá, vira `null`).

## A chamada

O site expõe o estado ao vivo de um servidor em:

```http
GET /api/v1/servers/{publicId} HTTP/1.1
Host: <endereço do site>
```

É uma rota **pública**: a requisição não leva token nem chave. O `{publicId}` é o identificador público do servidor de jogo no site (`Stream:Hub:ServerPublicId`).

### Um exemplo de resposta (fictício)

Este é o JSON usado no teste `TheLiveServerOfTheSiteIsRead`, com endereço e identificadores de exemplo:

```json
{
  "server": { "publicId": "competitive-1", "name": "Competitive 1", "address": "203.0.113.10:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "maxPlayers": 30, "players": 3 },
  "round": { "isInReady": false, "isInPause": false, "inSecondHalf": false, "maxChapterProgressPoints": 500, "tankPercent": 0.4, "witchPercent": 0.7 },
  "survivors": [
    { "communityId": "76561198000000001", "name": "One", "isBot": false, "isAdmin": false, "character": "Nick", "isAlive": true, "health": 100, "maxHealth": 100, "progress": 0.2 },
    { "name": "Rochelle", "isBot": true, "isAdmin": false, "character": "Rochelle", "isAlive": true, "health": 100, "maxHealth": 100, "progress": 0.2 }
  ],
  "infected": [
    { "communityId": "76561198000000002", "name": "Two", "isBot": false, "isAdmin": false },
    { "communityId": "76561198000000003", "name": "Three", "isBot": false, "isAdmin": true }
  ],
  "spectators": [
    { "communityId": "76561198000000004", "name": "Stream", "isBot": false, "isAdmin": false }
  ]
}
```

Como o programa lê isso:

| Parte do JSON | Vira | Valor neste exemplo |
|---|---|---|
| `server.name` | `live.Server.Name` | `Competitive 1` |
| `server.address` | `live.Server.Address` | `203.0.113.10:27015` |
| `server.state` | `live.Server.State` | `ServerState.Online` |
| `server.campaign` | `live.Server.Campaign` | `Dark Carnival` |
| `survivors` | 2 itens, 1 humano | |
| `infected` | 2 itens, 2 humanos | |
| `live.HumanPlayers()` | | **3** |
| `round`, `spectators`, `map`, `players`, `health`... | Ignorados | |

Com `MinimumPlayers = 6`, este servidor **não** tem partida: são 3 humanos. O bot Rochelle não conta, e o espectador `Stream` nem é lido.

## `HubClient` completo

Arquivo: [`Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs)

```csharp
public class HubClient(HttpClient http, HubSettings settings, ILogger<HubClient> logger) : IHubClient
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)      // (1)
    {
        Converters =
        {
            new JsonStringEnumConverter()                                                        // (2)
        }
    };

    public async Task<ServerLive?> LiveAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(AppConsts.ServerLivePath + settings.ServerPublicId, cancellationToken);   // (3)

            var text = await response.Content.ReadAsStringAsync(cancellationToken);              // (4)

            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<ServerLive>(text, Options);                    // (5)

            logger.LogWarning("The site answered {Status} for the server {Server}.", response.StatusCode, settings.ServerPublicId);   // (6)
        }
        catch (HttpRequestException exception)                                                   // (7)
        {
            logger.LogWarning("The site could not be reached: {Message}", exception.Message);
        }
        catch (JsonException exception)                                                          // (8)
        {
            logger.LogWarning("The answer of the site could not be read: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)          // (9)
        {
            logger.LogWarning("The site took too long to answer.");
        }

        return null;                                                                             // (10)
    }
}
```

### Linha a linha

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `new(JsonSerializerDefaults.Web)` | Opções "web" do `System.Text.Json` | Nomes em camelCase e sem diferenciar maiúsculas: `server.name` casa com `Server.Name` |
| 2 | `JsonStringEnumConverter` | Lê enum a partir de **texto** | `"state": "Online"` vira `ServerState.Online`. Um texto que não é nome do enum faz a leitura falhar |
| 3 | `http.GetAsync("api/v1/servers/" + id, ...)` | Faz o `GET` | O caminho é **relativo**; o endereço base (com `/` no fim) e o tempo limite foram postos no `HttpClient` pelo `Program.cs` |
| 4 | `ReadAsStringAsync` | Lê o corpo inteiro como texto | Feito antes de olhar o código de resposta |
| 5 | `Deserialize<ServerLive>(text, Options)` | Texto → objeto | Só se o código for de sucesso (2xx) |
| 6 | `LogWarning("The site answered {Status}...")` | Resposta sem sucesso (404, 500...) | Um aviso, e segue para o `return null` |
| 7 | `catch (HttpRequestException)` | Sem conexão, DNS falhou, conexão recusada | Só a mensagem vai para o log, sem a pilha |
| 8 | `catch (JsonException)` | O corpo não é o JSON esperado | Uma página HTML de erro com código 200, um campo `required` ausente, um `state` desconhecido |
| 9 | `catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)` | Tempo limite (`Stream:Hub:Timeout`, 10 s) | O `HttpClient` sinaliza tempo limite com `TaskCanceledException`. O filtro separa os dois casos: se quem cancelou foi a **parada do programa**, a exceção segue adiante e encerra o laço |
| 10 | `return null` | Toda falha termina aqui | **O método nunca lança por causa do site.** Quem chama só precisa saber lidar com `null` |

### Tratamento de erro: o que acontece em cada caso

| Situação | Linha no log (nível `warn`) | Devolve |
|---|---|---|
| 200 com o JSON esperado | — (consulta bem-sucedida não gera log) | O `ServerLive` |
| 404 (o site não conhece o identificador) | `The site answered NotFound for the server <id>.` | `null` |
| 500, 502, 503... | `The site answered <código> for the server <id>.` | `null` |
| Site fora do ar, sem rede, DNS falhou | `The site could not be reached: <mensagem>` | `null` |
| 200 com HTML, JSON truncado ou sem um campo obrigatório | `The answer of the site could not be read: <mensagem>` | `null` |
| Sem resposta em 10 s | `The site took too long to answer.` | `null` |
| O programa está parando | — | Não devolve: a exceção de cancelamento sobe |

Para o `MatchDetector`, `null` significa a mesma coisa que "servidor sem jogadores". Isso tem uma consequência importante, que aparece mais abaixo: **uma queda longa do site encerra a transmissão**.

## `MatchDetector` completo

Arquivo: [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs)

```csharp
public class MatchDetector(MatchSettings settings)
{
    private DateTimeOffset? changingSince;

    public bool IsActive { get; private set; }

    public void Observe(ServerLive? live, DateTimeOffset now)
    {
        var playing = live is not null && live.Server.State == ServerState.Online && live.HumanPlayers() >= settings.MinimumPlayers;   // (1)

        if (playing == IsActive)                 // (2)
        {
            changingSince = null;

            return;
        }

        changingSince ??= now;                   // (3)

        var wait = IsActive ? settings.StopAfter : settings.StartAfter;   // (4)

        if (now - changingSince < wait)          // (5)
            return;

        IsActive = playing;                      // (6)
        changingSince = null;
    }
}
```

São duas variáveis de estado e uma função. Vale ler devagar.

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| — | `IsActive` | A **decisão estável**: "há partida" | Começa `false`. Só muda na linha (6) |
| — | `changingSince` | Desde quando o que se observa **discorda** da decisão | `null` = a observação concorda com a decisão |
| 1 | `playing = ...` | A **observação crua** deste instante | Três condições: houve resposta, o servidor está `Online`, e há humanos suficientes |
| 2 | `if (playing == IsActive)` | A observação concorda com a decisão | Zera o cronômetro. **Uma única** observação concordante apaga qualquer contagem em andamento |
| 3 | `changingSince ??= now` | Primeira observação discordante: liga o cronômetro | `??=` só atribui se for `null`: observações discordantes seguidas não reiniciam a contagem |
| 4 | `wait = IsActive ? StopAfter : StartAfter` | Escolhe o tempo de espera conforme a **direção** | Para começar: 30 s. Para terminar: 5 min |
| 5 | `if (now - changingSince < wait) return` | Ainda não discordou por tempo suficiente | A decisão fica como está |
| 6 | `IsActive = playing` | A discordância durou: a decisão muda | E o cronômetro zera |

A classe não tem relógio próprio: recebe `now` como parâmetro. Por isso os testes passam horários fixos (`Start.AddSeconds(29)`) sem precisar de relógio de mentira.

### A histerese numa máquina de estados

```mermaid
stateDiagram-v2
    direction LR
    [*] --> SemPartida
    SemPartida: IsActive = false
    Partida: IsActive = true

    SemPartida --> SemPartida: sem jogadores (zera o cronômetro)
    SemPartida --> Partida: com jogadores por StartAfter (30 s) seguidos
    Partida --> Partida: com jogadores (zera o cronômetro)
    Partida --> SemPartida: sem jogadores por StopAfter (5 min) seguidos
```

### Tabela de decisão

| `IsActive` | Observação (`playing`) | Tempo discordando | Resultado | `changingSince` |
|---|---|---|---|---|
| `false` | `false` | — | Fica `false` | zerado |
| `false` | `true` | menos de `StartAfter` | Fica `false` | mantido (ou ligado, se era a primeira) |
| `false` | `true` | `StartAfter` ou mais | **Vira `true`** | zerado |
| `true` | `true` | — | Fica `true` | zerado |
| `true` | `false` | menos de `StopAfter` | Fica `true` | mantido (ou ligado) |
| `true` | `false` | `StopAfter` ou mais | **Vira `false`** | zerado |

E `playing` é `false` em qualquer um destes casos:

| Motivo | Exemplo |
|---|---|
| O site não respondeu (`live` é `null`) | Queda de rede, 404, tempo limite |
| O servidor não está `Online` | `Offline`, `Waiting`, `InvalidKey` |
| Humanos abaixo do mínimo | 5 humanos e 3 bots, com mínimo 6 |

### Linha do tempo: uma noite de jogo

Com os padrões (`MinimumPlayers = 6`, `StartAfter = 30 s`, `StopAfter = 5 min`, consulta a cada 10 s). Os horários são fictícios.

| Hora | O site diz | `playing` | Cronômetro | `IsActive` | O que aconteceu |
|---|---|---|---|---|---|
| 20:00:00 | 2 humanos | não | — | `false` | Servidor quase vazio |
| 20:03:10 | 8 humanos | **sim** | ligado às 20:03:10 | `false` | Encheu. Ainda não é partida |
| 20:03:20 | 8 humanos | sim | 10 s | `false` | |
| 20:03:30 | 5 humanos | não | **zerado** | `false` | Três saíram. A contagem recomeça do zero |
| 20:03:40 | 8 humanos | sim | ligado às 20:03:40 | `false` | |
| 20:04:10 | 8 humanos | sim | 30 s | **`true`** | **Partida.** O diretor abre o jogo |
| 20:31:00 | 3 humanos | **não** | ligado às 20:31:00 | `true` | Metade caiu. A transmissão continua |
| 20:34:00 | 8 humanos | sim | **zerado** | `true` | Voltaram em 3 minutos. Ninguém percebeu nada |
| 21:15:00 | 0 humanos | não | ligado às 21:15:00 | `true` | Acabou de verdade |
| 21:20:00 | 0 humanos | não | 5 min | **`false`** | **Fim.** O diretor para a captura e fecha o jogo |

### Por que `StartAfter` e `StopAfter` existem

Sem eles, o diretor reagiria a cada resposta do site. Veja o que cada tempo evita:

| Sem... | O que aconteceria | Custo |
|---|---|---|
| `StartAfter` | O programa abriria o jogo no instante em que o sexto jogador entrasse | Abrir o jogo, entrar no servidor e criar uma transmissão no YouTube para um grupo que talvez se desfaça em 20 segundos. Cada falso começo deixaria uma transmissão vazia no canal |
| `StopAfter` | A transmissão terminaria na primeira resposta com menos de 6 humanos | Uma queda de dois jogadores, uma resposta do site que falhou, e a live acabaria. A volta criaria **outra** transmissão, com outro endereço |

Os dois tempos são **assimétricos de propósito**: é barato esperar meio minuto para começar, e é caro encerrar por engano. Uma transmissão cortada ao meio vira duas lives no canal, e o público perde o endereço.

O teste `AMatchEndsWhenTheSiteStopsAnsweringForTooLong` deixa explícito o caso que mais surpreende: para o detector, **site fora do ar é igual a servidor vazio**. Com os padrões, o site pode ficar 5 minutos sem responder e a transmissão segue; passou disso, ela é encerrada, mesmo que a partida continue.

### Quanto tempo leva, de verdade

O detector só "vê" o mundo quando o diretor o chama, a cada `PollInterval`. Isso acrescenta um arredondamento:

- **Para começar:** entre `StartAfter` e `StartAfter + PollInterval` depois da **primeira consulta** que viu jogadores suficientes. Com os padrões: de 30 a 40 s. E a primeira consulta pode ter acontecido até 10 s depois de o sexto jogador entrar.
- **Para terminar:** a mesma conta com `StopAfter`.

O teste ponta a ponta mostra esse arredondamento: com `StopAfter = 20 s`, a captura parou **25 s** depois de a partida sair do JSON ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)). No arquivo de configuração do teste do contêiner, a consulta é a cada 5 s: até 5 s para a primeira consulta notar, mais os 20 s.

Depois que `IsActive` vira `true`, ainda há o tempo de abrir o jogo e entrar no servidor. Isso é assunto do [Diretor da sessão](07-diretor-da-sessao.md).

## 🧪 Experimente

**1. Rode os testes do detector e leia os nomes.** Eles contam a regra em frases:

```bash
dotnet test --filter "FullyQualifiedName~MatchDetectorTests"
```

Saída real (2026-12-23): `Passed!  - Failed: 0, Passed: 7`.

**2. Quebre a histerese de propósito.** Numa cópia local, troque a linha (4) por `var wait = TimeSpan.Zero;` e rode de novo. Devem falhar os testes que dependem da espera, entre eles `AServerWithEnoughPlayersIsAMatchAfterTheWait` e `AMatchGoesOnWhenThePlayersComeBackInTime`. Desfaça a mudança depois.

**3. Veja as consultas acontecendo, com um site de mentira.** Em um terminal PowerShell, na raiz do repositório, sirva o arquivo de exemplo do teste do contêiner (o laço atende 6 consultas e termina sozinho):

```powershell
$listener = [Net.HttpListener]::new()
$listener.Prefixes.Add('http://localhost:8080/')
$listener.Start()
1..6 | ForEach-Object {
    $context = $listener.GetContext()
    $bytes = [IO.File]::ReadAllBytes("$PWD\tests\container\fixtures\playing.json")
    $context.Response.OutputStream.Write($bytes, 0, $bytes.Length)
    $context.Response.Close()
}
$listener.Stop()
```

Em outro terminal, rode o programa apontando para ele. `MinimumPlayers=99` garante que nenhum jogo será aberto, e a última opção liga o log de cada requisição:

```bash
dotnet run --project src/L4D2MatchStream -- --Stream:Hub:Url=http://localhost:8080 --Stream:Hub:ServerPublicId=servidor-test --Stream:Match:MinimumPlayers=99 --Logging:LogLevel:System.Net.Http.HttpClient=Information
```

Saída real (2026-12-23), só as linhas do `ClientHandler`: duas consultas com 10 s de intervalo.

```text
2026-12-23 23:34:11 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[100] Sending HTTP request GET http://localhost:8080/api/v1/servers/servidor-test
2026-12-23 23:34:11 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[101] Received HTTP response headers after 49.3076ms - 200
2026-12-23 23:34:21 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[100] Sending HTTP request GET http://localhost:8080/api/v1/servers/servidor-test
2026-12-23 23:34:21 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[101] Received HTTP response headers after 4.504ms - 200
```

Quando o laço do PowerShell terminar (depois de 6 consultas), o programa passa a registrar `The site could not be reached`. Pare com Ctrl+C.

**4. Consulte o site de verdade.** `curl -s https://<endereço do site>/api/v1/servers/<publicId>` devolve o mesmo formato do exemplo acima.

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Perguntar ao **site**, e não ao servidor de jogo | O site já recebe o estado ao vivo de cada servidor. O programa só precisa de uma rota HTTP pública: sem senha de servidor no contêiner, sem falar o protocolo do jogo |
| Consultar de tempos em tempos (*polling*) | Uma requisição simples a cada 10 s. Não há conexão permanente para manter nem para reconectar |
| Toda falha vira `null` | O diretor tem **um** caminho para "não sei" e "não há ninguém": o detector decide o que fazer com o tempo |
| Contar só humanos de sobreviventes e infectados | Bots não fazem partida, e a conta de transmissão (espectadora) não pode manter a própria transmissão viva |
| `Observe` recebe a hora por parâmetro | A regra inteira é testável com horários escritos à mão |
| Dois tempos em vez de um | Começar e terminar têm custos diferentes (tabela acima) |

A ficha de fatos não registra alternativas avaliadas e descartadas para esta parte.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O site cair por 2 minutos durante uma partida? | Nada visível. O cronômetro de parada liga, o site volta, a primeira resposta com jogadores zera o cronômetro. No log ficam os avisos `The site could not be reached` |
| O site cair por 6 minutos durante uma partida? | Aos 5 minutos `IsActive` vira `false`: o diretor para a captura, fecha o jogo e encerra a transmissão. Quando o site voltar, depois de `StartAfter`, começa **outra** transmissão |
| O site cair **antes** de a partida começar? | Cada resposta `null` zera a contagem de `StartAfter`. A partida só é detectada 30 s depois de o site voltar a responder com jogadores |
| A partida tiver 5 humanos e 3 bots? | Não é partida com o mínimo 6 (teste `BotsDoNotCountAsPlayers`). Para transmitir jogos menores, baixe `Stream:Match:MinimumPlayers` |
| O servidor estiver `Offline` no site, mas a lista de jogadores vier cheia? | Não é partida (teste `AnOfflineServerHasNoMatch`). O estado vem antes da contagem |
| O site passar a devolver um `state` novo, que o enum não conhece? | A leitura falha com `JsonException`, vira `null` e um aviso por consulta. Com isso, nunca há partida até o enum ser atualizado |
| O site mandar `"address": null`? | A leitura funciona (`Address` é opcional) e o detector pode ficar ativo, mas o diretor não abre o jogo enquanto não houver endereço |
| Os jogadores oscilarem entre 5 e 6 a cada consulta? | A partida nunca começa: cada observação com 5 zera a contagem. É o comportamento do teste `PlayersWhoLeaveBeforeTheWaitAreNotAMatch` |
| Eu puser `StartAfter = 0`? | A primeira observação com jogadores suficientes já ativa. É o que o `DirectorScenario` faz nos testes do diretor, para não esperar |
| O endereço do site mudar de IP? | O `HttpClient` do `HubClient` vive o processo inteiro (foi criado uma vez, dentro de um singleton). Uma conexão já aberta continua no endereço antigo até cair; a nova resolve o nome de novo. Não testado |

## Testes do módulo

### `HubClientTests` — 4 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Hub/HubClientTests.cs`](../../tests/L4D2MatchStream.Tests/Hub/HubClientTests.cs). Usam o `FakeHttpHandler`: um `HttpMessageHandler` de mentira que guarda as requisições enviadas e devolve as respostas enfileiradas pelo teste. Se a fila está vazia, ele lança `HttpRequestException("No connection.")`.

| Teste | O que prova |
|---|---|
| `TheLiveServerOfTheSiteIsRead` | O JSON do exemplo acima é lido: nome, endereço, estado, campanha, **3** humanos. E a URL chamada é exatamente `https://stats.example.com/api/v1/servers/competitive-1` |
| `AServerTheSiteDoesNotKnowIsNoServer` | 404 → `null` |
| `ASiteThatCannotBeReachedIsNoServer` | Sem conexão (fila vazia) → `null`, sem exceção |
| `AnAnswerThatIsNotTheLiveServerIsNoServer` | 200 com `<html></html>` → `null` |

Não há teste para o tempo limite (linha 9 do código).

### `MatchDetectorTests` — 7 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Matches/MatchDetectorTests.cs`](../../tests/L4D2MatchStream.Tests/Matches/MatchDetectorTests.cs). Todos usam os valores padrão de produção (6 / 30 s / 5 min) e o construtor de cenários `Servers.Live(humanos, bots, estado)`.

| Teste | O que prova |
|---|---|
| `AServerWithEnoughPlayersIsAMatchAfterTheWait` | 8 humanos: inativo aos 0 s e aos 29 s, **ativo aos 30 s**. O limite é "maior ou igual" |
| `PlayersWhoLeaveBeforeTheWaitAreNotAMatch` | 8 → 2 (aos 20 s) → 8 (aos 40 s): inativo. A observação contrária zerou a contagem |
| `BotsDoNotCountAsPlayers` | 5 humanos + 3 bots por 1 minuto: inativo |
| `AnOfflineServerHasNoMatch` | 8 humanos com o servidor `Offline`: inativo |
| `AMatchGoesOnWhenThePlayersComeBackInTime` | Ativo; 3 humanos aos 10 min, 8 aos 14 min, 3 aos 16 min: continua ativo. A segunda queda começou uma contagem **nova** |
| `AMatchEndsWhenThePlayersStayAway` | Ativo; 3 humanos aos 10 min e aos 15 min: inativo |
| `AMatchEndsWhenTheSiteStopsAnsweringForTooLong` | Ativo; `null` aos 10 min (continua ativo) e aos 15 min (inativo) |

```bash
dotnet test --filter "FullyQualifiedName~HubClientTests|FullyQualifiedName~MatchDetectorTests"
```

## ✅ Autoavaliação

1. O site responde com 7 sobreviventes humanos, 0 infectados e 12 espectadores. Quanto vale `HumanPlayers()`?
   <details><summary>Resposta</summary>7. Espectadores não são lidos; a classe <code>ServerLive</code> nem tem essa lista.</details>
2. O detector está inativo. Chegam observações "com jogadores" aos 0 s, 10 s e 20 s, "sem jogadores" aos 30 s e "com jogadores" aos 40 s, 50 s, 60 s e 70 s. Em que instante `IsActive` vira `true`?
   <details><summary>Resposta</summary>Aos 70 s. A observação dos 30 s zerou o cronômetro; ele foi religado aos 40 s, e 40 + 30 = 70.</details>
3. Por que o `HubClient` devolve `null` em vez de lançar exceção quando o site está fora do ar?
   <details><summary>Resposta</summary>Para que "não sei" seja tratado pelo mesmo caminho de "não há jogadores": o <code>MatchDetector</code> aplica a histerese e decide. Uma falha de alguns segundos não muda nada; uma falha de mais de <code>StopAfter</code> encerra a transmissão.</details>
4. Qual é a diferença entre os dois `TaskCanceledException` que o `HubClient` pode ver, e como o código os separa?
   <details><summary>Resposta</summary>Um é o tempo limite do <code>HttpClient</code> (vira aviso e <code>null</code>); o outro é a parada do programa (precisa subir para encerrar o laço). O filtro <code>when (!cancellationToken.IsCancellationRequested)</code> só captura o primeiro.</details>
5. Por que `StopAfter` (5 min) é dez vezes maior que `StartAfter` (30 s)?
   <details><summary>Resposta</summary>Porque os erros custam diferente. Esperar para começar custa meio minuto de partida não transmitida. Encerrar por engano parte a transmissão em duas lives e fecha o jogo no meio da partida.</details>
6. Com os padrões, qual é o maior tempo que o site pode ficar fora do ar sem encerrar uma transmissão em andamento?
   <details><summary>Resposta</summary>Pouco menos de 5 minutos (<code>StopAfter</code>), contados a partir da primeira consulta que falhou.</details>
