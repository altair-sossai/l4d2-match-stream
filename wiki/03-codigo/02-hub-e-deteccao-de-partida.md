# Hub e detecção de partida

[← Inicialização e configuração](01-inicializacao-e-configuracao.md) · [Início](../README.md) · Próximo: [Cliente do jogo →](03-cliente-do-jogo.md)

Arquivos: [`Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) · [`Hub/Models/`](../../src/L4D2MatchStream/Hub/Models/) · [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o programa faz duas perguntas ao site. Uma vez por minuto, com a chave de transmissão: "**como** este servidor é transmitido?" (o plano). A cada 10 segundos, sem chave: "como está o servidor **agora**?". O `MatchDetector` junta o plano e essas respostas soltas numa decisão estável ("há partida" / "não há"), que só muda depois de a novidade **se manter** por um tempo. A resposta ao vivo traz também o **endereço** do servidor (aceito só no formato `host:porta`).

## Para que serve

O programa não está dentro do servidor de jogo. Para saber se há partida, ele depende de quem já sabe: o **L4D2 PlayStats Hub** (o site), que recebe o estado ao vivo de cada servidor e o expõe numa API pública. Desde 2026-12-24 o site diz mais uma coisa: **o que conta como partida** e como transmiti-la. Isso deixou de ser configuração do programa.

Duas classes dividem o trabalho:

| Classe | Pergunta que responde | Toca o mundo externo? |
|---|---|---|
| `HubClient` | "Como este servidor é transmitido?" (o plano), "o que o site diz sobre o servidor **agora**?", "que partidas esse servidor jogou?" e "me dê o acesso ao YouTube". Desde a noite de 2026-12-25, também dois avisos: "este vídeo está no ar" e "a transmissão saiu do ar" | Sim (HTTP) |
| `MatchDetector` | "Juntando o plano e as últimas respostas, isso é uma **partida**?" | Não (lógica pura) |

Quem as conecta é o `StreamDirector`, no início de cada passo:

```csharp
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

O resto do diretor só olha `detector.IsActive`. O primeiro bloco é explicado em [O plano de transmissão](#o-plano-de-transmissão-o-que-o-site-manda-fazer).

O `HubClient` tem cinco chamadas. Duas **não** participam da detecção e alimentam o título e a descrição da transmissão: a lista de partidas do servidor e o detalhe de uma partida ([página 12](12-titulo-e-descricao-da-transmissao.md)). Uma terceira, o pedido de acesso ao YouTube, é usada pelo serviço de transmissão ([página 06](06-transmissoes-youtube-e-rtmp.md)). Esta página cobre o plano, a consulta ao vivo e o que todas têm em comum: o método `SendAsync<T>`, que faz as cinco.

Desde a noite de 2026-12-25, as chamadas são **sete**. As duas novas não perguntam nada: avisam o site de qual vídeo do YouTube está no ar e de que a transmissão acabou ([As duas chamadas do vídeo no ar](#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync)). Para elas, o envio e o tratamento de erro saíram de `SendAsync<T>` para um método próprio, `TextAsync`, que serve às sete.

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
    public string? Configuration { get; init; }

    [MemberNotNullWhen(true, nameof(Address))]
    public bool HasAddress()
    {
        return Address is not null && Regex.IsMatch(Address, AppConsts.AddressPattern);
    }
}

public class BroadcastPlan                    // Hub/Models/BroadcastPlan.cs
{
    public required string Server { get; init; }
    public required bool Enabled { get; init; }
    public required string Title { get; init; }
    public required BroadcastPrivacy Privacy { get; init; }
    public required int MinimumPlayers { get; init; }
    public required int StartAfterSeconds { get; init; }
    public required int StopAfterSeconds { get; init; }
    public required int DelayInSeconds { get; init; }
    public int? VideoWidth { get; init; }
    public int? VideoHeight { get; init; }
    public int? FramesPerSecond { get; init; }
    public int? VideoBitrateInKbps { get; init; }
    public int? MaximumPerMatch { get; init; }

    public TimeSpan Delay()
    {
        var seconds = Math.Clamp(DelayInSeconds, AppConsts.MinimumDelaySeconds, AppConsts.MaximumDelaySeconds);

        return TimeSpan.FromSeconds(seconds);
    }

    // A site older than this field does not send it.
    public int BroadcastsPerMatch()
    {
        return Math.Clamp(MaximumPerMatch ?? AppConsts.DefaultBroadcastsPerMatch, AppConsts.MinimumBroadcastsPerMatch, AppConsts.MaximumBroadcastsPerMatch);
    }

    public VideoFormat VideoOr(VideoFormat fallback)
    {
        return new VideoFormat
        {
            Width = Math.Clamp(VideoWidth ?? fallback.Width, AppConsts.MinimumVideoWidth, AppConsts.MaximumVideoWidth),
            Height = Math.Clamp(VideoHeight ?? fallback.Height, AppConsts.MinimumVideoHeight, AppConsts.MaximumVideoHeight),
            FramesPerSecond = Math.Clamp(FramesPerSecond ?? fallback.FramesPerSecond, AppConsts.MinimumFramesPerSecond, AppConsts.MaximumFramesPerSecond),
            BitrateInKbps = Math.Clamp(VideoBitrateInKbps ?? fallback.BitrateInKbps, AppConsts.MinimumVideoBitrateInKbps, AppConsts.MaximumVideoBitrateInKbps)
        };
    }
}

public class LivePlayer                       // Hub/Models/LivePlayer.cs
{
    public required bool IsBot { get; init; }
}

public enum ServerState { Waiting, Online, Offline, InvalidKey }   // Hub/Enums/ServerState.cs
```

O programa modela **só o que usa**. A resposta ao vivo do site tem muito mais (o mapa, a rodada, a vida de cada jogador, os espectadores); tudo isso é ignorado na leitura. A classe `LiveBroadcast`, que carregava o atraso dentro da resposta ao vivo, foi apagada em 2026-12-24: o atraso passou para o plano.

| Campo | Para que o programa usa |
|---|---|
| `Server.Name` | `{server}` no título da transmissão; a primeira linha da descrição; mensagens de log |
| `Server.Address` | O endereço que o jogo recebe no `+connect`. Sem ele (`null`), ou fora do formato `host:porta`, o diretor não abre o jogo |
| `Server.State` | Só `Online` conta como servidor em que pode haver partida |
| `Server.Campaign` | `{campaign}` no título, e a pista para saber de qual partida é o placar ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| `Server.Configuration` | O **modo de partida** que o site mostra para o servidor (por exemplo, `ZoneMod v2.9.2b`). Fica vazio enquanto o servidor ainda é o jogo puro, sem modo de partida carregado. Desde 2026-12-25, sem ele o detector não conta partida. O programa só olha se há texto; o texto em si não é usado |
| `Survivors[].IsBot`, `Infected[].IsBot` | Contar os jogadores **humanos** |

Repare no que **não** está modelado: os **espectadores**. A conta de transmissão entra no servidor como espectadora, então ela nunca conta como jogador. Se contasse, a própria transmissão poderia manter "viva" uma partida que já esvaziou.

A palavra `required` tem efeito na leitura do JSON: se a resposta não trouxer `server`, `server.name`, `server.state` ou o `isBot` de algum jogador, a leitura falha (e, como você verá, vira `null`). No `BroadcastPlan`, **os oito** primeiros campos são `required`: um plano pela metade não é um plano (teste `APlanWithoutAllItsFieldsIsNoPlan`). Os quatro do vídeo, de 2026-12-24, são o contrário: `int?`, sem `required`. Um site mais antigo, que não os manda, continua dando um plano válido (teste `APlanOfASiteThatDoesNotChooseThePictureHasNone`). No `ServerSummary`, `Address`, `Campaign` e `Configuration` são opcionais (`string?`): uma resposta sem eles é lida normalmente, e o campo fica `null`.

### O endereço só vale se for `host:porta`

O endereço do servidor vem do site e vai para **dois** lugares dentro do jogo:

| Destino | Como | O risco |
|---|---|---|
| Os argumentos de abertura do jogo (`+connect {address}`) | Um item de `ArgumentList` | Pequeno, mas não nulo: cada item é um argumento inteiro, só que o jogo lê um argumento que **começa por hífen** como uma opção de abertura (`-novid`, `-insecure`...), e não como o endereço |
| **Uma linha escrita no console do jogo** (`connect <endereço>`), quando o jogo precisa entrar de novo | Texto enviado pela porta de console | **Grande**: no console, um ponto e vírgula ou uma quebra de linha **começa outro comando** |

Sem conferência, quem conseguisse mudar o endereço do servidor no site poderia fazer a conta de transmissão executar comandos de console: `203.0.113.10:27015;quit`, por exemplo, ou coisa pior. O site é outro sistema, com outras pessoas com acesso, e o programa não deve confiar cegamente no que vem dele.

A defesa é uma regra de formato, aplicada pelo próprio modelo:

```csharp
public const string AddressPattern = @"\A[A-Za-z0-9][A-Za-z0-9.-]*:[0-9]{1,5}\z";   // AppConsts.Game.cs
```

| Pedaço da expressão | Aceita |
|---|---|
| `\A` ... `\z` | A expressão tem de casar o texto **inteiro**. `\z` é o fim absoluto: diferente de `$`, não tolera uma quebra de linha no final |
| `[A-Za-z0-9]` | O **primeiro** caractere do host: letra ou dígito. Nem ponto, nem hífen. É de 2026-12-24: até então a expressão era `[A-Za-z0-9.-]+`, e `-novid:27015` passava |
| `[A-Za-z0-9.-]*` | O resto do host: letras, dígitos, ponto e hífen. Serve para um IP (`203.0.113.10`) e para um nome (`play.example.com`) |
| `:` | Os dois-pontos |
| `[0-9]{1,5}` | A porta: de 1 a 5 dígitos |

| Endereço que o site informa | `HasAddress()` | O diretor |
|---|---|---|
| `203.0.113.10:27015` | `true` | Abre o jogo |
| `play.example.com:27015` | `true` | Abre o jogo |
| `203.0.113.10:27015;quit` | `false` | Não abre |
| `203.0.113.10:27015` + quebra de linha + `quit` | `false` | Não abre |
| `203.0.113.10:27015 +quit` | `false` | Não abre |
| `203.0.113.10:27015"` | `false` | Não abre |
| `203.0.113.10` (sem porta) | `false` | Não abre |
| `-novid:27015` (começa por hífen) | `false` | Não abre |
| vazio ou `null` | `false` | Não abre |

São exatamente os casos do teste `AnAddressThatIsNotAHostAndAPortNeverReachesTheGame` (8 linhas de dados; a do hífen é de 2026-12-24) e de `AnAddressWithAHostNameStartsTheGame`. Um endereço recusado é tratado como **servidor sem endereço**: o diretor fica em `Idle`, sem log. Se o detector estiver ativo e o jogo nunca abrir, confira o endereço cadastrado no site.

O atributo `[MemberNotNullWhen(true, nameof(Address))]` é só um recado para o compilador: "se este método devolver `true`, `Address` não é nulo". É o que deixa o diretor escrever `address = serverLive.Server.Address;` logo depois do `if`, sem aviso de nulidade.

**Por que o hífen.** O endereço vira um argumento de abertura do jogo, depois de `+connect`. Um endereço como `-novid:27015` tem o formato `host:porta` da expressão antiga, e o jogo o leria como uma opção de abertura em vez do endereço a entrar. Um nome de host de verdade nunca começa por hífen, então a regra nova não recusa nenhum endereço legítimo.

> ⚠️ **Atenção.** A conferência é feita **no programa**. O site, do lado dele, não valida o formato do endereço que guarda. Está registrado em [Pontos de atenção](../06-pontos-de-atencao.md).

### O atraso que vem do site

O atraso da transmissão continua vindo do site, mas **mudou de resposta**. Por algumas horas de 2026-12-24 ele veio dentro do estado ao vivo, num objeto `broadcast` (`"broadcast": { "delayInSeconds": 120 }`), com `Stream:Broadcast:Delay` de reserva. Hoje:

| | Antes (manhã de 2026-12-24) | Hoje |
|---|---|---|
| Onde chega | `broadcast.delayInSeconds`, na resposta **pública** de `GET /api/v1/servers/{publicId}` | `delayInSeconds`, no plano de transmissão, lido **com a chave** |
| E se o site não definir | Valia `Stream:Broadcast:Delay`, do `.env` | O site põe o padrão dele (60 s) no plano. O programa não tem reserva |
| Na API pública | O objeto `broadcast` aparecia quando havia atraso | Não há mais `broadcast` na resposta |

Quem prende o número entre 60 e 900 s é o próprio plano, no método `Delay()` (desde 2026-12-24; antes a conta estava escrita no diretor). O diretor o chama uma vez por transmissão: veja [Diretor da sessão](07-diretor-da-sessao.md#de-onde-vem-o-atraso).

Por que no site, e não numa variável de ambiente? Porque o atraso era uma configuração **da máquina** que roda o contêiner: para mudar, alguém precisava entrar nela por SSH, editar o `.env` e recriar o contêiner. Agora quem administra o servidor de jogo muda o valor pela tela, e ele vale a partir da próxima transmissão. O mesmo raciocínio foi estendido, no mesmo dia, a **todas** as configurações da transmissão: é o assunto da próxima seção.

## O plano de transmissão: o que o site manda fazer

O **plano de transmissão** é a resposta do site à pergunta "como este servidor de jogo é transmitido?". É um objeto pequeno, com oito campos obrigatórios e, desde 2026-12-24, quatro opcionais com o vídeo, que o programa guarda e consulta o tempo todo.

```http
GET /api/broadcast/settings HTTP/1.1
Host: <endereço do site>
Authorization: <id público do servidor>:<segredo>
```

```json
{
  "server": "competitive-1",
  "enabled": true,
  "title": "{campaign} {score} | {server}",
  "privacy": "Unlisted",
  "minimumPlayers": 4,
  "startAfterSeconds": 45,
  "stopAfterSeconds": 240,
  "delayInSeconds": 120,
  "maximumPerMatch": 5
}
```

O exemplo é o do teste `ThePlanOfTheBroadcastIsAskedWithTheKeyAndReadWhole`. Um site com as configurações de vídeo manda mais quatro campos, sempre preenchidos (teste `ThePictureOfThePlanIsRead`):

```json
  "videoWidth": 1920,
  "videoHeight": 1080,
  "framesPerSecond": 60,
  "videoBitrateInKbps": 12000
```

Cada campo, de onde vem no site e quem o usa no programa:

| Campo | No site, aba **Transmissão** do servidor de jogo | Vazio no site vira | Quem usa |
|---|---|---|---|
| `server` | O identificador público do servidor (não é um campo da aba: o site o tira da chave) | — | `StreamDirector` (URL do estado ao vivo), `BroadcastJournal` (leitura das partidas), `BroadcastWriter` (endereço na descrição), `YouTubeBroadcastService` (nome da chave de stream) |
| `enabled` | Transmitir as partidas deste servidor | Desligado | `MatchDetector` |
| `title` | Título da transmissão | `{campaign} {score} \| {server}` | `BroadcastWriter` ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| `privacy` | Quem pode assistir à transmissão (Pública, Não listada, Privada) | Sempre tem um valor; começa em `Public` | `YouTubeBroadcastService` ([página 06](06-transmissoes-youtube-e-rtmp.md)) |
| `minimumPlayers` | Jogadores necessários para transmitir (1 a 30) | `4` (era `6` até 2026-12-24) | `MatchDetector` |
| `startAfterSeconds` | Segundos antes de a transmissão começar (0 a 600) | `30` | `MatchDetector` |
| `stopAfterSeconds` | Segundos antes de a transmissão terminar (30 a 3600) | `300` | `MatchDetector` |
| `delayInSeconds` | Atraso da transmissão, em segundos (60 a 900) | `60` | `StreamDirector.GoLiveAsync`, por `Delay()` ([página 07](07-diretor-da-sessao.md)) |
| `maximumPerMatch` | Transmissões por partida, no máximo (1 a 10; campo de 2027-01-01) | `3` | `StreamDirector`, por `BroadcastsPerMatch()` ([página 07](07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)). É opcional no programa: um site mais antigo não o manda, e vale 3 |
| `videoWidth`, `videoHeight` | Qualidade do vídeo: 720p (1280x720) ou 1080p (1920x1080) | 1080p: `1920` e `1080` | `StreamDirector.IdleAsync`, por `VideoOr`; daí para o jogo e para a captura ([página 07](07-diretor-da-sessao.md#o-vídeo-da-transmissão)) |
| `framesPerSecond` | Quadros por segundo: 30 ou 60 | `60` | O mesmo caminho; só a captura o usa |
| `videoBitrateInKbps` | Taxa de bits do vídeo, em kbps (2000 a 20000) | Automática: 4000 (720p a 30), 6000 (720p a 60), 8000 (1080p a 30), 12000 (1080p a 60) | O mesmo caminho; só a captura a usa |

Os padrões e as faixas são do **site** (estão no código dele e no manual de administração). Por que cada padrão tem o valor que tem está em [Revisão dos parâmetros](../04-operacao/02-primeira-configuracao.md#revisão-dos-parâmetros-2026-12-24). O programa não tem padrão nenhum para os oito primeiros: sem plano, ele não transmite.

**O vídeo é a exceção.** Os quatro campos do vídeo são opcionais no programa, e ele tem uma reserva: `Stream:Capture:Video`, nas próprias configurações (1280x720, 60 quadros por segundo, 6000 kbit/s). `BroadcastPlan.VideoOr(fallback)` monta um [`VideoFormat`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) campo a campo: o que veio no plano vale; o que não veio sai da reserva.

| O plano traz | `VideoOr` devolve | Teste |
|---|---|---|
| Os quatro campos (1920, 1080, 30, 9000) | 1920x1080, 30, 9000 | `ThePictureOfThePlanComesBeforeTheOneOfTheSettings` |
| Nenhum (site anterior a estas configurações) | A reserva inteira: 1280x720, 60, 6000 | `APlanWithNoPictureUsesTheOneOfTheSettings` |
| Números pequenos demais (-1, 0, 1, -9000) | O mínimo de cada um: 640x360, 15, 500 | `APictureOutsideTheLimitsIsBroughtBackToThem` |
| Números grandes demais (100000, 100000, 1000, `int.MaxValue`) | O máximo de cada um: 3840x2160, 60, 51000 | O mesmo teste |

**Os limites do vídeo.** Desde 2026-12-24, `VideoOr` prende cada número com `Math.Clamp` antes de devolvê-lo, venha ele do plano ou da reserva:

| Número | Mínimo | Máximo | Constantes em `AppConsts` |
|---|---|---|---|
| Largura | 640 | 3840 | `MinimumVideoWidth`, `MaximumVideoWidth` |
| Altura | 360 | 2160 | `MinimumVideoHeight`, `MaximumVideoHeight` |
| Quadros por segundo | 15 | 60 | `MinimumFramesPerSecond`, `MaximumFramesPerSecond` |
| Taxa de bits, em kbit/s | 500 | 51000 | `MinimumVideoBitrateInKbps`, `MaximumVideoBitrateInKbps` |

É a mesma ideia do atraso e do endereço: o site valida as faixas dele (720p ou 1080p, 30 ou 60, 2000 a 20000 kbps), e o programa confere de novo, porque os números vão direto para a linha de comando do jogo e do `ffmpeg`. Um plano com largura negativa ou taxa de bits enorme, por engano ou porque o site foi tomado, quebrava a captura. Os limites do programa são mais largos que as faixas do site: a intenção é barrar o absurdo, não repetir a regra de negócio. Duas coisas que a trava **não** faz: não confere a proporção (640x2160 passa) e não troca um valor fora da faixa pela reserva; ele vira o limite mais próximo.

Por que a reserva existe: para o programa novo continuar funcionando com um site que ainda não tem os campos. Por que os padrões do site (1080p, 60, 12000) são diferentes dos da reserva (720p, 60, 6000): a reserva repete o que a imagem fazia antes; os do site saíram das medições de 2026-12-24 ([Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)).

**A chave de transmissão.** A requisição leva o cabeçalho `Authorization` com o valor de `Stream:Hub:Key`, sem prefixo (`Bearer` ou outro): é o texto `<id público do servidor>:<segredo>` inteiro. A chave é gerada na aba **Chave de transmissão** do servidor de jogo, na administração do site, e mostrada uma única vez; o site guarda só o *hash* dela. É ela que diz ao site **qual** servidor este contêiner transmite. Por isso o programa não tem mais uma configuração com o identificador do servidor: ele usa o `server` que volta no plano.

Não confunda com as outras duas chaves do projeto:

| Chave | De quem é | Para quê |
|---|---|---|
| **Chave de transmissão** (`Stream:Hub:Key`) | Do programa que transmite | Ler o plano e pedir o acesso ao YouTube. Só isso |
| Chave do servidor de jogo (aba **Chave**) | Dos plugins do servidor de jogo | Enviar o estado ao vivo, ler a conta de transmissão. O site **não** aceita esta chave nas duas rotas do programa, nem a de transmissão nas rotas dos plugins |
| **Chave de stream** | Do YouTube | O segredo no fim do endereço RTMP. O programa a recebe da API ([página 06](06-transmissoes-youtube-e-rtmp.md)) |

**Quando o plano é lido.** O diretor guarda o plano e a hora da próxima leitura (`nextPlan`):

| Situação | Próxima leitura em | Por quê |
|---|---|---|
| O programa acabou de iniciar | No primeiro passo | `nextPlan` começa em zero |
| Ainda não há plano nenhum (o site não respondeu, a chave foi recusada) | `PollInterval` (10 s) | Para não perguntar a cada passo, de 1 em 1 segundo, e também não esperar um minuto inteiro para começar a funcionar |
| Já há um plano | `SettingsInterval` (1 min) | É o ritmo normal |
| Já há um plano e a leitura falhou | `SettingsInterval` (1 min), **mantendo o plano anterior** | `plan = await hub.PlanAsync(...) ?? plan`: um `null` não apaga o que já se sabia |

```mermaid
sequenceDiagram
    participant D as StreamDirector
    participant H as HubClient
    participant S as Site
    D->>H: PlanAsync()
    H->>S: GET api/broadcast/settings, com a chave de transmissão no cabeçalho Authorization
    S-->>H: 200 + plano (server, enabled, title, ...)
    H-->>D: BroadcastPlan
    loop a cada PollInterval (10 s)
        D->>H: LiveAsync(plan.Server)
        H->>S: GET api/v1/servers/ + plan.Server, sem chave
        S-->>H: estado ao vivo
        D->>D: detector.Observe(plan, serverLive, now)
    end
    Note over D,S: a cada SettingsInterval (1 min) o plano é lido de novo
```

**O que muda na hora e o que espera a próxima transmissão.** O plano é relido a cada minuto, mas nem tudo nele vale no meio de uma transmissão:

| Campo mudado no site | Quando vale |
|---|---|
| `enabled`, `minimumPlayers`, `startAfterSeconds`, `stopAfterSeconds` | Na leitura seguinte do plano (até 1 min). O detector recebe o plano **atual** a cada observação |
| `title`, `privacy`, `delayInSeconds` | Na **próxima** transmissão. A que está no ar fica com o que tinha ao começar: o diário guarda o plano do início, a privacidade é definida na criação, e o atraso é fixado em `GoLiveAsync` |
| `maximumPerMatch` | Na leitura seguinte do plano (até 1 min), também para a partida que está no ar: o diretor compara a conta das transmissões com o plano **atual** |
| `videoWidth`, `videoHeight`, `framesPerSecond`, `videoBitrateInKbps` | Na **próxima** transmissão. O vídeo é fixado ainda antes, em `IdleAsync`, quando o jogo é aberto, e vale até para os reinícios do jogo e da captura (teste `APictureChangedOnTheSiteWaitsForTheNextBroadcast`) |

Desligar **Transmitir as partidas deste servidor** durante uma transmissão não a corta na hora: para o detector é uma observação "sem partida", e a transmissão termina depois de `stopAfterSeconds`, como quando os jogadores saem (testes `AMatchEndsAfterTheWaitWhenTheBroadcastIsTurnedOffOnTheSite` e `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir`).

> 💡 **Analogia.** O plano é a **ordem de serviço** que a equipe de transmissão pega na recepção: "transmitam a sala 1, com este título, só com 4 pessoas ou mais, um minuto atrasado". A equipe passa na recepção de minuto em minuto para ver se a ordem mudou. A analogia deixa de valer num ponto: se a recepção estiver fechada, a equipe **continua com a última ordem**; só não começa a trabalhar se nunca recebeu ordem nenhuma.

> ⚠️ **Estado em 2026-12-24.** O plano (os oito campos) foi **publicado** no fim do dia: o site foi para produção com a versão v0.10.92 (`GET /api/broadcast/settings` responde `401` sem chave) e o contêiner da máquina roda a imagem publicada. Os quatro campos do vídeo vieram depois, no mesmo dia, e também foram publicados (site v0.10.93). O que foi exercitado antes de publicar: os testes unitários dos dois lados e, pelo relato do dia, o programa de verdade no Windows lendo o plano de um site local de verdade com uma chave gerada (resposta 200, releitura a cada intervalo, estado ao vivo pedido com o identificador que veio no plano). Numa rodada de 2026-12-24, o contêiner da máquina (imagem construída do código de trabalho, jogo de verdade) leu o plano de um **site substituto** e transmitiu para um RTMP local; desligar a transmissão no plano a encerrou, e ligar começou outra ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). **O plano lido do site de produção:** visto na noite de 2026-12-24, depois de o dono do projeto colar a chave de transmissão na máquina. Entre 20:16 e 20:49 o programa detectou uma partida de verdade no servidor 1, quando ela chegou a 4 jogadores, e abriu o jogo ([O que a produção mostrou](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). O YouTube de verdade, além da recusa de um canal ainda bloqueado, não tinha sido testado nesse dia; em 2026-12-25 saiu a **primeira live de verdade**, com o plano lido do site de produção, do começo ao encerramento no YouTube ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). Na mesma noite de 2026-12-24 o site em produção passou a ser o v0.10.94, que mudou duas coisas nas duas rotas de transmissão: toda recusa é `401` com o mesmo corpo, `{"error":"Unauthorized"}`, e há um limite de 60 pedidos por minuto por endereço de quem pede (resposta `429`).

## A chamada

O site expõe o estado ao vivo de um servidor em:

```http
GET /api/v1/servers/{publicId} HTTP/1.1
Host: <endereço do site>
```

É uma rota **pública**: a requisição não leva token nem chave (teste `WhatAnyoneCanReadIsAskedWithoutTheKey`). O `{publicId}` é o identificador público do servidor de jogo no site: o campo `server` do plano. Sem plano, esta chamada **não é feita**.

### Um exemplo de resposta (fictício)

Este é o JSON usado no teste `TheLiveServerOfTheSiteIsRead`, com endereço e identificadores de exemplo:

```json
{
  "server": { "publicId": "competitive-1", "name": "Competitive 1", "address": "203.0.113.10:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "configuration": "ZoneMod v2.9.2b", "maxPlayers": 30, "players": 3 },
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
| `server.configuration` | `live.Server.Configuration` | `ZoneMod v2.9.2b` (entrou no exemplo e no teste em 2026-12-25) |
| `survivors` | 2 itens, 1 humano | |
| `infected` | 2 itens, 2 humanos | |
| `live.HumanPlayers()` | | **3** |
| `round`, `spectators`, `map`, `players`, `health`... | Ignorados | |

Com `minimumPlayers = 4` no plano (o padrão do site), este servidor **não** tem partida: são 3 humanos. O bot Rochelle não conta, e o espectador `Stream` nem é lido. O modo de partida está carregado (`configuration` veio preenchido); o que falta são jogadores.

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

    public async Task<BroadcastPlan?> PlanAsync(CancellationToken cancellationToken)
    {
        return await SendWithKeyAsync<BroadcastPlan>(HttpMethod.Get, AppConsts.BroadcastPlanPath, cancellationToken);
    }

    public async Task<YouTubeToken?> YouTubeTokenAsync(CancellationToken cancellationToken)
    {
        return await SendWithKeyAsync<YouTubeToken>(HttpMethod.Post, AppConsts.YouTubeTokenPath, cancellationToken);
    }

    public async Task<ServerLive?> LiveAsync(string server, CancellationToken cancellationToken)
    {
        var escaped = Uri.EscapeDataString(server);                                              // (C)

        return await GetAsync<ServerLive>(AppConsts.ServerLivePath + escaped, cancellationToken);
    }

    // MatchesAsync(server) e MatchAsync(id): veja a página 12

    public async Task OnAirAsync(OnAirReport report, CancellationToken cancellationToken)       // (D)
    {
        using var request = KeyedRequest(HttpMethod.Put, AppConsts.OnAirPath);
        request.Content = JsonContent.Create(report, options: Options);

        await TextAsync(request, cancellationToken);
    }

    public async Task OffAirAsync(CancellationToken cancellationToken)                           // (E)
    {
        using var request = KeyedRequest(HttpMethod.Delete, AppConsts.OnAirPath);

        await TextAsync(request, cancellationToken);
    }

    private async Task<T?> SendWithKeyAsync<T>(HttpMethod method, string path, CancellationToken cancellationToken) where T : class
    {
        using var request = KeyedRequest(method, path);

        return await SendAsync<T>(request, cancellationToken);
    }

    private HttpRequestMessage KeyedRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);

        request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key);              // (A)

        return request;
    }

    private async Task<T?> GetAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);                        // (B)

        return await SendAsync<T>(request, cancellationToken);
    }

    private async Task<T?> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken) where T : class
    {
        var text = await TextAsync(request, cancellationToken);                                  // (F)

        if (text is null)
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(text, Options);                                 // (5)
        }
        catch (JsonException exception)                                                          // (8)
        {
            logger.LogWarning("The answer of the site could not be read: {Message}", exception.Message);
        }

        return null;                                                                             // (10)
    }

    private async Task<string?> TextAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);               // (3)

            var text = await response.Content.ReadAsStringAsync(cancellationToken);              // (4)

            if (response.IsSuccessStatusCode)
                return text;

            logger.LogWarning("The site answered {Status} for {Url}.", response.StatusCode, request.RequestUri);   // (6)
        }
        catch (HttpRequestException exception)                                                   // (7)
        {
            logger.LogWarning("The site could not be reached: {Message}", exception.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)          // (9)
        {
            logger.LogWarning("The site took too long to answer.");
        }

        return null;                                                                             // (10)
    }
}
```

A listagem é a do código de hoje. `OnAirAsync`, `OffAirAsync` e `TextAsync` vieram com o código publicado na noite de 2026-12-25: antes dele, as linhas 3 a 10 ficavam todas dentro de `SendAsync<T>`, com os três `catch` juntos. O `KeyedRequest` veio depois e juntou num método a linha do cabeçalho, que estava escrita em três. O que cada linha faz não mudou; mudou o método em que ela mora.

### Linha a linha

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `new(JsonSerializerDefaults.Web)` | Opções "web" do `System.Text.Json` | Nomes em camelCase e sem diferenciar maiúsculas: `server.name` casa com `Server.Name` |
| 2 | `JsonStringEnumConverter` | Lê enum a partir de **texto** | `"state": "Online"` vira `ServerState.Online`, e `"privacy": "Unlisted"` vira `BroadcastPrivacy.Unlisted`. Um texto que não é nome do enum faz a leitura falhar |
| A | `request.Headers.TryAddWithoutValidation("Authorization", settings.Key)` | Põe a chave de transmissão no cabeçalho | Está num método só, `KeyedRequest`, o único lugar da classe que cria uma requisição com a chave. Quatro chamadas passam por ele: `PlanAsync` e `YouTubeTokenAsync`, por `SendWithKeyAsync<T>`, e os dois avisos das linhas D e E, que não leem resposta e por isso pedem a requisição ao `KeyedRequest` direto. Quem lê a classe vê num lugar só quais chamadas levam a chave. Até 2026-12-24 cada chamada montava a requisição e punha o cabeçalho por conta própria; da noite de 2026-12-25 até o `KeyedRequest`, a linha do cabeçalho estava escrita em três lugares. O valor não segue o formato padrão do cabeçalho (`esquema credencial`): é o texto `<id>:<segredo>` puro. `TryAddWithoutValidation` o aceita como está |
| D | `OnAirAsync`: `PUT api/broadcast/on-air`, com a chave e o corpo `{"videoId":"...","capturedAt":"...","positionInSeconds":...}` | Diz ao site qual vídeo do YouTube está no ar | Noite de 2026-12-25. O corpo é um `OnAirReport`, escrito com as mesmas `Options` da leitura (daí o nome `videoId`, em camelCase). Não devolve nada: uma falha vira um aviso no log, dentro de `TextAsync`, e quem chamou não fica sabendo. Veja [abaixo](#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync) |
| E | `OffAirAsync`: `DELETE api/broadcast/on-air`, com a chave e sem corpo | Diz ao site que a transmissão saiu do ar | Idem |
| F | `TextAsync(request, ...)` | Envia a requisição e devolve o **texto** da resposta, ou `null` se algo falhou | Noite de 2026-12-25. `SendAsync<T>` ficou só com a leitura do JSON (linhas 5 e 8); o envio e os outros avisos (linhas 3, 4, 6, 7 e 9) passaram para `TextAsync`, que também serve aos dois avisos, que não têm JSON para ler |
| C | `Uri.EscapeDataString(server)` | Escapa o identificador do servidor antes de colá-lo no caminho | De 2026-12-24. O identificador vem do plano, ou seja, do site. Um valor com `/`, `?` ou `#` mudaria o endereço pedido (`../outra-rota`, por exemplo); escapado, ele é sempre **um** pedaço do caminho. `MatchesAsync` já escapava o dele. Não há teste unitário com um identificador desses: os testes usam `competitive-1`, que sai igual |
| B | `new HttpRequestMessage(HttpMethod.Get, path)` | Monta um `GET` **sem** a chave | É o caminho das três leituras públicas: estado ao vivo, lista de partidas, detalhe de partida |
| 3 | `http.SendAsync(request, ...)` | Envia a requisição | O caminho é **relativo** (`api/v1/servers/<id>` na consulta ao vivo); o endereço base (com `/` no fim), o tempo limite e o **tamanho máximo da resposta** foram postos no `HttpClient` pelo `Program.cs` |
| 4 | `ReadAsStringAsync` | Lê o corpo inteiro como texto | Feito antes de olhar o código de resposta |
| 5 | `Deserialize<T>(text, Options)` | Texto → objeto | Só se o código for de sucesso (2xx). `T` é `BroadcastPlan`, `YouTubeToken`, `ServerLive`, `MatchPage` ou `MatchDetails`, conforme a chamada |
| 6 | `LogWarning("The site answered {Status} for {Url}.")` | Resposta sem sucesso (401, 404, 500...) | Um aviso, e segue para o `return null`. A mensagem mostra o **endereço** pedido, porque o método serve a todas as chamadas (sete, desde a noite de 2026-12-25; cinco antes). O cabeçalho com a chave **não** vai para o log |
| 7 | `catch (HttpRequestException)` | Sem conexão, DNS falhou, conexão recusada, **resposta grande demais** | Só a mensagem vai para o log, sem a pilha |
| 8 | `catch (JsonException)` | O corpo não é o JSON esperado | Uma página HTML de erro com código 200, um campo `required` ausente, um `state` desconhecido |
| 9 | `catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)` | Tempo limite (`Stream:Hub:Timeout`, 10 s) | O `HttpClient` sinaliza tempo limite com `TaskCanceledException`. O filtro separa os dois casos: se quem cancelou foi a **parada do programa**, a exceção segue adiante e encerra o laço |
| 10 | `return null` | Toda falha termina aqui | **O método nunca lança por causa do site.** Quem chama só precisa saber lidar com `null` |

### O tamanho máximo da resposta

```csharp
// Program.cs
client.MaxResponseContentBufferSize = AppConsts.HubResponseMaxBytes;   // 1024 * 1024
```

O `HttpClient` do .NET, por padrão, aceita guardar em memória uma resposta de até **2 gigabytes**. O programa consulta o site a cada 10 segundos, para sempre. Um site com defeito (ou alguém no caminho) que devolvesse uma resposta enorme faria o programa engolir essa resposta inteira, a cada consulta.

O limite agora é **1 megabyte**, muito mais do que a resposta jamais tem. Uma resposta maior faz o `HttpClient` lançar `HttpRequestException`, que cai no `catch` (7): o programa a trata como **site fora do ar** (`The site could not be reached: ...`) e devolve `null`. Não há teste unitário para esse limite; ele é uma propriedade do `HttpClient`, configurada no `Program.cs`.

### Tratamento de erro: o que acontece em cada caso

| Situação | Linha no log (nível `warn`) | Devolve |
|---|---|---|
| 200 com o JSON esperado | — (consulta bem-sucedida não gera log) | O `ServerLive` |
| 401 no plano (chave ausente, errada ou trocada no site) | `The site answered Unauthorized for <site>/api/broadcast/settings.` | `null` |
| 429 no plano ou no pedido de acesso (desde o site v0.10.94: mais de 60 pedidos por minuto vindos do mesmo endereço) | `The site answered TooManyRequests for <endereço pedido>.` Lido do código: é uma resposta sem sucesso como as outras. **Não observado**: o programa faz, no máximo, cerca de 6 pedidos por minuto | `null` |
| 200 no plano, mas sem algum dos oito campos obrigatórios | `The answer of the site could not be read: <mensagem>` | `null` |
| 404 (o site não conhece o identificador) | `The site answered NotFound for <site>/api/v1/servers/<id>.` | `null` |
| 500, 502, 503... | `The site answered <código> for <endereço pedido>.` | `null` |
| Site fora do ar, sem rede, DNS falhou | `The site could not be reached: <mensagem>` | `null` |
| Resposta com mais de 1 MB | `The site could not be reached: <mensagem>` | `null` |
| 200 com HTML, JSON truncado ou sem um campo obrigatório | `The answer of the site could not be read: <mensagem>` | `null` |
| Sem resposta em 10 s | `The site took too long to answer.` | `null` |
| 204 no aviso do vídeo no ar ou no do fim da transmissão (desde a noite de 2026-12-25) | — | Nada: os dois métodos não devolvem valor |
| 404 num dos dois avisos (um site anterior à rota) | `The site answered NotFound for <site>/api/broadcast/on-air.` Lido do código; **não observado** | Nada. Quem chamou não fica sabendo, e nada mais muda |
| O programa está parando | — | Não devolve: a exceção de cancelamento sobe |

Para o `MatchDetector`, um estado ao vivo `null` significa a mesma coisa que "servidor sem jogadores". Isso tem uma consequência importante, que aparece mais abaixo: **uma queda longa do site encerra a transmissão**.

O plano tem um tratamento a mais, no diretor: um `null` **não substitui** o plano que já existe (`?? plan`). Uma queda do site, então, afeta as duas perguntas de jeitos diferentes: o plano antigo continua valendo, e o estado ao vivo vira "sem jogadores".

### As duas chamadas do vídeo no ar: `OnAirAsync` e `OffAirAsync`

> 📌 **Publicado e visto em produção na noite de 2026-12-25.** O programa (pull request #11) e o lado do site foram para produção nessa noite. Com uma partida e uma transmissão de verdade, o site aceitou o aviso (nenhuma linha de aviso sobre o site no log), a página ao vivo do servidor mostrou o vídeo, e o vídeo saiu da página quando a transmissão acabou ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). As falhas desta seção continuam lidas do código e dos testes unitários.

São as únicas chamadas do `HubClient` que **dizem** algo ao site em vez de perguntar. Quem as usa é o `BroadcastAnnouncer` ([página 06](06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)): com elas, o site sabe qual vídeo do YouTube mostrar na página ao vivo do servidor.

```csharp
// Hub/Models/OnAirReport.cs
public class OnAirReport
{
    public required string VideoId { get; init; }

    public DateTimeOffset? CapturedAt { get; init; }

    public double? PositionInSeconds { get; init; }
}
```

```http
PUT /api/broadcast/on-air HTTP/1.1
Host: <endereço do site>
Authorization: <id público do servidor>:<segredo>
Content-Type: application/json; charset=utf-8

{"videoId":"<id da transmissão no YouTube>","capturedAt":"2026-12-23T20:00:00+00:00","positionInSeconds":-12.5}
```

Os dois últimos campos são de 2026-12-29 (publicados nesse dia, na revisão `d017291`) e dizem em que segundo do vídeo está o que foi capturado naquele horário ([a conta](06-transmissoes-youtube-e-rtmp.md#onde-o-vídeo-está-num-momento-da-partida)). Vão os dois ou nenhum. Um site anterior a eles os ignora, e um site novo aceita um programa que não os manda: a ordem da publicação não importa.

```http
DELETE /api/broadcast/on-air HTTP/1.1
Host: <endereço do site>
Authorization: <id público do servidor>:<segredo>
```

| Pergunta | Resposta |
|---|---|
| O que o site responde? | `204`, sem corpo, às duas. O programa não lê nada da resposta: só olha se o código é de sucesso |
| Como o site sabe de qual servidor é o vídeo? | Pela chave de transmissão, como no plano. O corpo só leva o identificador do vídeo e a posição |
| Com que frequência o `PUT` é enviado? | Enquanto a transmissão está no ar, a cada anúncio do `BroadcastAnnouncer`: 30 s durante a partida e 20 s na drenagem. O site esquece um vídeo de que não ouve falar há 90 s, então o `PUT` repetido é um sinal de vida |
| E o `DELETE`? | Uma vez, quando a transmissão termina, e só se ela chegou a entrar no ar |
| O que acontece numa falha? | O mesmo aviso das outras chamadas (`The site answered ...`, `The site could not be reached: ...`, `The site took too long to answer.`), e mais nada: os métodos não devolvem valor nem lançam. O anúncio seguinte tenta de novo por si |
| E num site que ainda não tem a rota? | `The site answered NotFound for <site>/api/broadcast/on-air.` a cada anúncio, enquanto a transmissão durar. Lido do código, não observado. O site de produção tem a rota desde a noite de 2026-12-25; o caso vale para um site de uma versão anterior ([Pontos de atenção](../06-pontos-de-atencao.md#45-o-anúncio-do-vídeo-só-serve-com-o-site-novo-no-ar)) |
| Por que não passam por `SendWithKeyAsync<T>`? | Porque ele lê um JSON da resposta, e estas não têm resposta para ler. Elas pedem ao `KeyedRequest` a requisição já com a chave e chamam `TextAsync` direto |

Os testes são três, em `HubClientTests`: `TheVideoOnTheAirIsToldWithTheKey`, `TheEndOfTheBroadcastIsToldWithTheKey` e `ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast` ([abaixo](#testes-do-módulo)).

## `MatchDetector` completo

Arquivo: [`Matches/MatchDetector.cs`](../../src/L4D2MatchStream/Matches/MatchDetector.cs)

```csharp
public class MatchDetector
{
    private DateTimeOffset? changingSince;

    public bool IsActive { get; private set; }

    public void Observe(BroadcastPlan? plan, ServerLive? live, DateTimeOffset now)
    {
        // A server that has not loaded its match mode yet is still the plain game, where the account that broadcasts would be given a survivor.
        var playing = plan is not null && plan.Enabled && live is not null && live.Server.State == ServerState.Online && !string.IsNullOrEmpty(live.Server.Configuration) && live.HumanPlayers() >= plan.MinimumPlayers;   // (1)

        if (playing == IsActive)                 // (2)
        {
            changingSince = null;

            return;
        }

        changingSince ??= now;                   // (3)

        var seconds = IsActive ? plan?.StopAfterSeconds : plan?.StartAfterSeconds;   // (4)
        var wait = TimeSpan.FromSeconds(seconds ?? 0);

        if (now - changingSince < wait)          // (5)
            return;

        IsActive = playing;                      // (6)
        changingSince = null;
    }
}
```

São duas variáveis de estado e uma função. Vale ler devagar. A classe não recebe mais nada no construtor: até 2026-12-24 recebia `MatchSettings`, com o mínimo de jogadores e os dois tempos. Hoje esses três números chegam **em cada chamada**, dentro do plano, e podem mudar de uma observação para a outra.

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| — | `IsActive` | A **decisão estável**: "há partida" | Começa `false`. Só muda na linha (6) |
| — | `changingSince` | Desde quando o que se observa **discorda** da decisão | `null` = a observação concorda com a decisão |
| 1 | `playing = ...` | A **observação crua** deste instante | Seis condições, nesta ordem: há um plano, a transmissão está **ligada** no plano, houve resposta do estado ao vivo, o servidor está `Online`, o servidor já carregou o **modo de partida** (`Configuration` não é `null` nem vazio; condição de 2026-12-25, explicada pelo comentário da linha de cima), e há humanos suficientes para o mínimo **do plano**. Como são ligadas por `&&`, a primeira que falha encerra a conta: sem resposta do site, por exemplo, `live.Server` nem é lido |
| 2 | `if (playing == IsActive)` | A observação concorda com a decisão | Zera o cronômetro. **Uma única** observação concordante apaga qualquer contagem em andamento |
| 3 | `changingSince ??= now` | Primeira observação discordante: liga o cronômetro | `??=` só atribui se for `null`: observações discordantes seguidas não reiniciam a contagem |
| 4 | `seconds = IsActive ? plan?.StopAfterSeconds : plan?.StartAfterSeconds` | Escolhe o tempo de espera conforme a **direção**, do plano | Com os padrões do site, para começar: 30 s; para terminar: 300 s (5 min). **Sem plano, a espera é zero** (`seconds ?? 0`): veja a nota abaixo |
| 5 | `if (now - changingSince < wait) return` | Ainda não discordou por tempo suficiente | A decisão fica como está |
| 6 | `IsActive = playing` | A discordância durou: a decisão muda | E o cronômetro zera |

A classe não tem relógio próprio: recebe `now` como parâmetro. Por isso os testes passam horários fixos (`Start.AddSeconds(29)`) sem precisar de relógio de mentira.

> 📝 **Sem plano, a espera é zero.** Se o detector estiver ativo e receber `plan = null`, a partida termina **na hora** (teste `AMatchEndsAtOnceWhenThereIsNoPlanAnymore`): não há de onde tirar o tempo de espera. No programa de hoje isso não acontece no meio de uma partida, porque o diretor nunca troca um plano por `null`. O caso real de "sem plano" é o do começo: enquanto o site não responde uma primeira vez, `playing` é sempre `false` e nada começa (testes `WithoutAPlanThereIsNoMatch` e, no diretor, `NothingStartsWhileTheSiteGivesNoPlan`).

> 📝 **Entrou em 2026-12-25: só há partida com o modo de partida carregado.** Um servidor de jogo pode estar, por um tempo, como o **jogo puro**: o modo de partida (um ZoneMod, por exemplo), que traz os plugins da partida, ainda não foi carregado. O site mostra esse modo no campo `configuration` do estado ao vivo; enquanto o servidor é o jogo puro, o campo não vem.
>
> | Pergunta | Resposta |
> |---|---|
> | O que se viu? | Na primeira live de verdade (2026-12-25), o programa entrou no servidor enquanto ele ainda era o jogo puro. O plugin da câmera ainda não estava carregado, e o jogo deu um **sobrevivente** à conta de transmissão. Ela apareceu como sobrevivente, com o placar aberto, por cerca de um minuto e meio no começo da live |
> | O que a condição faz? | `!string.IsNullOrEmpty(live.Server.Configuration)`: sem modo de partida, a observação é "sem partida", por mais jogadores que haja. O programa nem abre o jogo |
> | E quando o modo é carregado? | A observação passa a "há partida" e a espera de início (`startAfterSeconds`) começa a contar daí |
> | E se o modo sair no meio de uma transmissão? | A observação vira "sem partida", como numa queda de jogadores: a transmissão só termina se isso durar `stopAfterSeconds`. Leitura do código, não testado. Desde 2026-12-25 (revisão de código), um jogo que saia do servidor nesse intervalo não é mandado entrar de novo enquanto o modo não volta ([diretor](07-diretor-da-sessao.md#a-manutenção-blocos-3-a-8)) |
> | De onde o site tira o nome do modo? | O jogo manda o nome do modo de partida ao site só quando uma rodada começa, e o site o guarda na memória. Até 2026-12-25, um site que reiniciasse no meio de uma rodada respondia "jogadores, sem modo de partida" até a rodada seguinte; passada a espera de parada (300 s), o programa encerrava a transmissão que estava no ar e abria outra na rodada seguinte. Corrigido no site nesse dia: enquanto o jogo não mandou o nome, a resposta sobre o servidor (`GET /api/v1/servers/{id}` e o estado ao vivo dele) usa o que o próprio servidor de jogo conta ao site a cada 30 s. Tem teste unitário no site; em produção, o caso **não foi visto** |
> | E se o modo for descarregado sem o servidor reiniciar? | O servidor pode continuar informando o nome do modo antigo por alguns segundos. Deixado aberto de propósito ([ponto de atenção 38](../06-pontos-de-atencao.md#38-o-nome-do-modo-de-partida-pode-sobrar-depois-de-o-modo-ser-descarregado)) |
> | Qual é o teste? | `AServerThatHasNotLoadedItsMatchModeHasNoMatch`: 8 humanos, servidor `Online`, sem modo de partida, por 1 minuto: inativo |
> | Em que estado está? | Corrigido em 2026-12-25, com teste unitário, e **publicado** no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`) |
> | Foi visto em produção? | Sim, num teste das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s. Foi um jogador e alguns minutos, não uma partida inteira ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste, das 15:22 às 15:36, de novo com um jogador: mais de 100 s no jogo comum sem o programa abrir nada; com o ZoneMod carregado, a partida foi detectada às 15:23:24 e a transmissão criada às 15:24:01 ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) |
>
> A consequência a conhecer: **um servidor que nunca carrega um modo de partida nunca é transmitido**. O defeito está em [Pontos de atenção](../06-pontos-de-atencao.md).

### A histerese numa máquina de estados

```mermaid
stateDiagram-v2
    direction LR
    [*] --> SemPartida
    SemPartida: IsActive = false
    Partida: IsActive = true

    SemPartida --> SemPartida: sem jogadores (zera o cronômetro)
    SemPartida --> Partida: ligada e com jogadores por startAfterSeconds (30 s) seguidos
    Partida --> Partida: com jogadores (zera o cronômetro)
    Partida --> SemPartida: desligada ou sem jogadores por stopAfterSeconds (300 s) seguidos
```

No diagrama, "com jogadores" quer dizer a observação inteira da linha (1): servidor `Online`, modo de partida carregado e humanos suficientes.

### Tabela de decisão

| `IsActive` | Observação (`playing`) | Tempo discordando | Resultado | `changingSince` |
|---|---|---|---|---|
| `false` | `false` | — | Fica `false` | zerado |
| `false` | `true` | menos de `StartAfterSeconds` | Fica `false` | mantido (ou ligado, se era a primeira) |
| `false` | `true` | `StartAfterSeconds` ou mais | **Vira `true`** | zerado |
| `true` | `true` | — | Fica `true` | zerado |
| `true` | `false` | menos de `StopAfterSeconds` | Fica `true` | mantido (ou ligado) |
| `true` | `false` | `StopAfterSeconds` ou mais | **Vira `false`** | zerado |

E `playing` é `false` em qualquer um destes casos:

| Motivo | Exemplo |
|---|---|
| Não há plano (`plan` é `null`) | O site ainda não respondeu nenhuma vez; a chave de transmissão foi recusada desde a partida do programa |
| A transmissão está desligada no plano (`Enabled` é `false`) | **Transmitir as partidas deste servidor** desmarcado no site |
| O site não respondeu ao estado ao vivo (`live` é `null`) | Queda de rede, 404, tempo limite |
| O servidor não está `Online` | `Offline`, `Waiting`, `InvalidKey` |
| O servidor ainda não carregou o modo de partida (`Configuration` é `null` ou vazio; desde 2026-12-25) | O servidor acabou de ligar e ainda é o jogo puro; o site não mandou `configuration` |
| Humanos abaixo do mínimo | 3 humanos e 5 bots, com o mínimo 4 do site |

### Linha do tempo: uma noite de jogo

Com os padrões do site no plano (`minimumPlayers = 4`, `startAfterSeconds = 30`, `stopAfterSeconds = 300`), a transmissão ligada e a consulta a cada 10 s. Os horários são fictícios. Fora a linha das 20:02:00, o servidor está com o modo de partida carregado.

| Hora | O site diz | `playing` | Cronômetro | `IsActive` | O que aconteceu |
|---|---|---|---|---|---|
| 20:00:00 | 2 humanos | não | — | `false` | Servidor quase vazio |
| 20:02:00 | 8 humanos, sem modo de partida | não | — | `false` | Encheu, mas o servidor ainda é o jogo puro. Não conta (desde 2026-12-25) |
| 20:03:10 | 8 humanos, modo de partida carregado | **sim** | ligado às 20:03:10 | `false` | O modo de partida chegou. Ainda não é partida |
| 20:03:20 | 8 humanos | sim | 10 s | `false` | |
| 20:03:30 | 3 humanos | não | **zerado** | `false` | Cinco saíram. A contagem recomeça do zero |
| 20:03:40 | 8 humanos | sim | ligado às 20:03:40 | `false` | |
| 20:04:10 | 8 humanos | sim | 30 s | **`true`** | **Partida.** O diretor abre o jogo |
| 20:31:00 | 3 humanos | **não** | ligado às 20:31:00 | `true` | Mais da metade caiu. A transmissão continua |
| 20:34:00 | 8 humanos | sim | **zerado** | `true` | Voltaram em 3 minutos. Ninguém percebeu nada |
| 21:15:00 | 0 humanos | não | ligado às 21:15:00 | `true` | Acabou de verdade |
| 21:20:00 | 0 humanos | não | 5 min | **`false`** | **Fim.** O diretor para a captura e fecha o jogo |

### Por que `StartAfter` e `StopAfter` existem

São os dois tempos do plano: `StartAfterSeconds` ("Segundos antes de a transmissão começar", no site) e `StopAfterSeconds` ("Segundos antes de a transmissão terminar"). Os nomes curtos ficaram de quando eram configuração do programa (`Stream:Match:StartAfter` e `StopAfter`); a ideia é a mesma.

Sem eles, o diretor reagiria a cada resposta do site. Veja o que cada tempo evita:

| Sem... | O que aconteceria | Custo |
|---|---|---|
| `StartAfter` | O programa abriria o jogo no instante em que o quarto jogador entrasse | Abrir o jogo, entrar no servidor e criar uma transmissão no YouTube para um grupo que talvez se desfaça em 20 segundos. Cada falso começo deixaria uma transmissão vazia no canal |
| `StopAfter` | A transmissão terminaria na primeira resposta com menos de 4 humanos | Uma queda de alguns jogadores, uma resposta do site que falhou, e a live acabaria. A volta criaria **outra** transmissão, com outro endereço |

Os dois tempos são **assimétricos de propósito**: é barato esperar meio minuto para começar, e é caro encerrar por engano. Uma transmissão cortada ao meio vira duas lives no canal, e o público perde o endereço.

O teste `AMatchEndsWhenTheSiteStopsAnsweringForTooLong` deixa explícito o caso que mais surpreende: para o detector, **site fora do ar é igual a servidor vazio**. Com os padrões, o site pode ficar 5 minutos sem responder e a transmissão segue; passou disso, ela é encerrada, mesmo que a partida continue. O tempo de espera usado nessa conta é o do **último plano lido**, que o diretor mantém enquanto o site está fora.

### Quanto tempo leva, de verdade

O detector só "vê" o mundo quando o diretor o chama, a cada `PollInterval`. Isso acrescenta um arredondamento:

- **Para começar:** entre `StartAfter` e `StartAfter + PollInterval` depois da **primeira consulta** que viu jogadores suficientes (e, desde 2026-12-25, o modo de partida carregado). Com os padrões: de 30 a 40 s. E a primeira consulta pode ter acontecido até 10 s depois de o quarto jogador entrar. Na primeira live de verdade (2026-12-25, com a imagem de 2026-12-24 e o mínimo baixado para 1 jogador durante o teste), o programa registrou a partida cerca de 30 s depois de o jogador entrar.
- **Para terminar:** a mesma conta com `StopAfter`.

O teste ponta a ponta mostra esse arredondamento: com 20 s para terminar, a captura parou **25 s** depois de a partida sair do JSON ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)); essa medição é de quando o tempo era `StopAfter`, no arquivo de configuração. No teste do contêiner, a consulta é a cada 5 s: até 5 s para a primeira consulta notar, mais os 20 s, que hoje estão no plano servido pelo site de mentira (`stopAfterSeconds: 20`).

Desde 2026-12-24 há mais um arredondamento, do lado do plano: uma mudança feita no site (ligar a transmissão, baixar o mínimo de jogadores) só chega ao detector na leitura seguinte do plano, até `SettingsInterval` (1 min) depois.

Depois que `IsActive` vira `true`, ainda há o tempo de abrir o jogo e entrar no servidor. Isso é assunto do [Diretor da sessão](07-diretor-da-sessao.md).

## 🧪 Experimente

**1. Rode os testes do detector e leia os nomes.** Eles contam a regra em frases:

```bash
dotnet test --filter "FullyQualifiedName~MatchDetectorTests"
```

Saída real (2026-12-23): `Passed!  - Failed: 0, Passed: 7`. Hoje a classe tem **13** testes (cinco vieram com o plano, em 2026-12-24, e um com o modo de partida, em 2026-12-25); o número de 13 vem da contagem no código-fonte, não de uma execução registrada nesta página.

**2. Quebre a histerese de propósito.** Numa cópia local, troque a linha (4) por `var wait = TimeSpan.Zero;` e rode de novo. Devem falhar os testes que dependem da espera, entre eles `AServerWithEnoughPlayersIsAMatchAfterTheWait` e `AMatchGoesOnWhenThePlayersComeBackInTime`. Desfaça a mudança depois.

**3. Veja as consultas acontecendo, com um site de mentira.** Em um terminal PowerShell, na raiz do repositório, sirva um plano **desligado** para a rota do plano e o arquivo de exemplo do teste do contêiner para o resto (o laço atende 8 consultas e termina sozinho):

```powershell
$plan = '{ "server": "servidor-test", "enabled": false, "title": "{campaign} {score} | {server}", "privacy": "Private", "minimumPlayers": 4, "startAfterSeconds": 30, "stopAfterSeconds": 300, "delayInSeconds": 60 }'
$listener = [Net.HttpListener]::new()
$listener.Prefixes.Add('http://localhost:8080/')
$listener.Start()
1..8 | ForEach-Object {
    $context = $listener.GetContext()
    $isPlan = $context.Request.Url.AbsolutePath -eq '/api/broadcast/settings'
    $bytes = if ($isPlan) { [Text.Encoding]::UTF8.GetBytes($plan) } else { [IO.File]::ReadAllBytes("$PWD\tests\container\fixtures\playing.json") }
    $context.Response.OutputStream.Write($bytes, 0, $bytes.Length)
    $context.Response.Close()
}
$listener.Stop()
```

Em outro terminal, rode o programa apontando para ele. O `"enabled": false` do plano garante que nenhum jogo será aberto (é a trava que antes era `MinimumPlayers=99`), a chave pode ser qualquer texto porque este site de mentira não a confere, e a última opção liga o log de cada requisição. O endereço é `http`, mas é `localhost`: a [regra do https](01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https) aceita o endereço desta própria máquina sem `Stream:Hub:AllowHttp`:

```bash
dotnet run --project src/L4D2MatchStream -- --Stream:Hub:Url=http://localhost:8080 --Stream:Hub:Key=servidor-test:teste --Logging:LogLevel:System.Net.Http.HttpClient=Information
```

O esperado, pela leitura do código: primeiro um `GET .../api/broadcast/settings` e, a cada 10 s, um `GET .../api/v1/servers/servidor-test`, com o `servidor-test` vindo do campo `server` do plano. **Este roteiro com o plano não foi executado para esta página.** A saída abaixo é de 2026-12-23, com o programa daquele dia (que recebia `--Stream:Hub:ServerPublicId=servidor-test --Stream:Match:MinimumPlayers=99` e não pedia plano): só as linhas do `ClientHandler`, duas consultas com 10 s de intervalo.

```text
2026-12-23 23:34:11 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[100] Sending HTTP request GET http://localhost:8080/api/v1/servers/servidor-test
2026-12-23 23:34:11 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[101] Received HTTP response headers after 49.3076ms - 200
2026-12-23 23:34:21 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[100] Sending HTTP request GET http://localhost:8080/api/v1/servers/servidor-test
2026-12-23 23:34:21 info: System.Net.Http.HttpClient.IHubClient.ClientHandler[101] Received HTTP response headers after 4.504ms - 200
```

Quando o laço do PowerShell terminar, o programa passa a registrar `The site could not be reached`. Pare com Ctrl+C.

**4. Consulte o site de verdade.** `curl -s https://<endereço do site>/api/v1/servers/<publicId>` devolve o mesmo formato do exemplo acima. O plano pede a chave: `curl -s -H "Authorization: <id público do servidor>:<segredo>" https://<endereço do site>/api/broadcast/settings`. Sem o cabeçalho, ou com uma chave errada, o site responde `401`. Não cole a chave de verdade num terminal compartilhado nem num print.

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Perguntar ao **site**, e não ao servidor de jogo | O site já recebe o estado ao vivo de cada servidor. O programa só precisa de HTTP: sem senha do servidor de jogo no contêiner, sem falar o protocolo do jogo |
| O plano no site, lido com uma chave própria (2026-12-24) | Quem administra o servidor de jogo decide pela tela se ele é transmitido, com quantos jogadores, com que título e atraso. O dono do projeto prefere a interface do site e o banco de dados a arquivos `.env`, como no resto do site. A mudança vale em até um minuto, sem tocar na máquina |
| A chave diz qual é o servidor; o programa usa o `server` do plano | Uma configuração a menos para errar: não há como a chave ser de um servidor e o identificador de outro |
| Um plano que falha não apaga o anterior | Uma queda do site no meio da noite não muda as regras da partida em andamento |
| Consultar de tempos em tempos (*polling*) | Uma requisição simples a cada 10 s. Não há conexão permanente para manter nem para reconectar |
| Toda falha vira `null` | O diretor tem **um** caminho para "não sei" e "não há ninguém": o detector decide o que fazer com o tempo |
| Um só método (`SendAsync<T>`) para as cinco rotas | O tratamento de erro é escrito uma vez. Uma rota nova já nasce com tempo limite, limite de tamanho e `null` na falha. Foi o que aconteceu com o plano e com o pedido de acesso ao YouTube. Desde a noite de 2026-12-25 o envio desceu para `TextAsync`, e os dois avisos do vídeo no ar nasceram do mesmo jeito, sem escrever tratamento de erro nenhum |
| Endereço aceito só como `host:porta` | O que vem do site vira argumento do jogo e linha de console. Um formato fechado impede que um endereço adulterado vire um comando |
| Resposta limitada a 1 MB | Uma resposta absurda não vira consumo de memória a cada 10 s |
| Atraso por servidor, vindo do site | Quem administra o servidor de jogo ajusta pela tela, sem acesso à máquina da transmissão. Hoje ele é um dos campos do plano |
| Contar só humanos de sobreviventes e infectados | Bots não fazem partida, e a conta de transmissão (espectadora) não pode manter a própria transmissão viva |
| Só há partida com o modo de partida carregado (2026-12-25) | A conta de transmissão não entra num servidor que ainda é o jogo puro, onde o plugin da câmera não está carregado e o jogo lhe daria um sobrevivente. O preço: um servidor sem modo de partida nunca é transmitido |
| `Observe` recebe a hora por parâmetro | A regra inteira é testável com horários escritos à mão |
| Dois tempos em vez de um | Começar e terminar têm custos diferentes (tabela acima) |

O preço da decisão do plano, dito sem enfeite: o programa passou a depender do site para **mais uma coisa**. Antes, com o site fora desde a partida do programa, ele só não detectava partida. Hoje, além disso, ele não sabe nem qual servidor vigiar. E a chave de transmissão virou o segredo da máquina: quem a tem lê o plano e pode pedir o acesso ao canal. Desde a noite de 2026-12-25, pode também dizer ao site qual vídeo mostrar na página ao vivo do servidor.

A ficha de fatos não registra outras alternativas avaliadas e descartadas para esta parte.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O site cair por 2 minutos durante uma partida? | Nada visível. O cronômetro de parada liga, o site volta, a primeira resposta com jogadores zera o cronômetro. No log ficam os avisos `The site could not be reached` |
| O site cair por 6 minutos durante uma partida? | Aos 5 minutos `IsActive` vira `false`: o diretor para a captura, fecha o jogo e encerra a transmissão. Quando o site voltar, depois de `StartAfter`, começa **outra** transmissão |
| O site cair **antes** de a partida começar? | Cada resposta `null` zera a contagem de `StartAfter`. A partida só é detectada 30 s depois de o site voltar a responder com jogadores |
| A partida tiver 3 humanos e 5 bots? | Não é partida com o mínimo 4 do site: os bots não contam. O teste `BotsDoNotCountAsPlayers` prova a regra com um plano de mínimo 6 (5 humanos e 3 bots). Para transmitir jogos menores, baixe **Jogadores necessários para transmitir**, no site; vale em até um minuto |
| A chave de transmissão estiver errada, ou for trocada no site? | O plano responde `401` e vira `null`. Se o programa **nunca** leu um plano, nada começa, e a pergunta se repete a cada 10 s. Se já tinha lido, ele segue com o plano antigo e tenta de novo a cada minuto; o que para de funcionar é o pedido de acesso ao YouTube ([página 06](06-transmissoes-youtube-e-rtmp.md)) |
| Alguém desligar a transmissão no site no meio de uma partida? | O detector passa a ver "sem partida" e a transmissão termina depois de `stopAfterSeconds`, como quando os jogadores saem. Não é um corte imediato |
| Alguém mudar o mínimo de 4 para 8 com 6 jogadores no servidor e a transmissão no ar? | Na leitura seguinte do plano a observação vira "sem partida"; se ninguém mais entrar, a transmissão termina depois de `stopAfterSeconds` |
| O site mandar um plano sem um dos campos? | A leitura falha (`required`), vira `null` e um aviso. Vale a regra do plano que falhou: o anterior continua |
| O servidor estiver `Offline` no site, mas a lista de jogadores vier cheia? | Não é partida (teste `AnOfflineServerHasNoMatch`). O estado vem antes da contagem |
| O servidor estiver cheio, mas ainda como o jogo puro, sem modo de partida? | Não é partida (teste `AServerThatHasNotLoadedItsMatchModeHasNoMatch`): o jogo não é aberto. Quando o modo é carregado, a espera de início começa a contar. É a correção de 2026-12-25: na primeira live de verdade, a conta entrou antes do modo de partida, ganhou um sobrevivente e ficou cerca de um minuto e meio no ar assim, com o placar aberto. Publicada no mesmo dia e vista num teste em produção, com um jogador: com o servidor ainda no jogo comum, o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s |
| O servidor **nunca** carregar um modo de partida? | Nunca é transmitido, tenha quantos jogadores tiver. O mesmo vale para um site que não mande `configuration` no estado ao vivo: o campo fica `null`. Para o programa não há como distinguir os dois casos |
| O site passar a devolver um `state` novo, que o enum não conhece? | A leitura falha com `JsonException`, vira `null` e um aviso por consulta. Com isso, nunca há partida até o enum ser atualizado |
| O site mandar `"address": null`? | A leitura funciona (`Address` é opcional) e o detector pode ficar ativo, mas o diretor não abre o jogo enquanto não houver endereço |
| O site mandar um endereço com `;`, espaço ou quebra de linha? | `HasAddress()` devolve `false`: é como se não houvesse endereço. O jogo não é aberto e nada é escrito no console |
| O plano trouxer `"delayInSeconds": 5`? | A leitura funciona; `BroadcastPlan.Delay()` sobe o valor para 60 s. Com `100000`, desce para 900 s. O site, do lado dele, só aceita de 60 a 900 |
| A resposta do site tiver 5 MB? | O `HttpClient` desiste ao passar de 1 MB; vira o aviso `The site could not be reached` e `null` |
| Os jogadores oscilarem entre 5 e 6 a cada consulta? | A partida nunca começa: cada observação com 5 zera a contagem. É o comportamento do teste `PlayersWhoLeaveBeforeTheWaitAreNotAMatch` |
| O plano trouxer `startAfterSeconds = 0`? | A primeira observação com jogadores suficientes já ativa. O site aceita `0` nesse campo. É o que o `DirectorScenario` faz nos testes do diretor, para não esperar |
| O endereço do site mudar de IP? | O `HttpClient` do `HubClient` vive o processo inteiro (foi criado uma vez, dentro de um singleton). Uma conexão já aberta continua no endereço antigo até cair; a nova resolve o nome de novo. Não testado |

## Testes do módulo

### `HubClientTests` — 19 testes, 21 casos

Arquivo: [`tests/L4D2MatchStream.Tests/Hub/HubClientTests.cs`](../../tests/L4D2MatchStream.Tests/Hub/HubClientTests.cs). Usam o `FakeHttpHandler`: um `HttpMessageHandler` de mentira que guarda as requisições enviadas e devolve as respostas enfileiradas pelo teste. Se a fila está vazia, ele lança `HttpRequestException("No connection.")`.

| Teste | O que prova |
|---|---|
| `TheLiveServerOfTheSiteIsRead` | O JSON do exemplo acima é lido: nome, endereço, estado, campanha, modo de partida (`ZoneMod v2.9.2b`, conferência de 2026-12-25), **3** humanos. E a URL chamada é exatamente `https://stats.example.com/api/v1/servers/competitive-1` |
| `AServerTheSiteDoesNotKnowIsNoServer` | 404 → `null` |
| `ThePlanOfTheBroadcastIsAskedWithTheKeyAndReadWhole` | O plano é pedido com `GET` em `.../api/broadcast/settings`, com a chave inteira no cabeçalho `Authorization`, e os oito campos são lidos (entre eles `Unlisted`, 4 jogadores, 45 s, 240 s, 120 s) |
| `ThePictureOfThePlanIsRead` | Um plano com os quatro campos do vídeo é lido: 1920, 1080, 60 e 12000 |
| `APlanOfASiteThatDoesNotChooseThePictureHasNone` | Um plano sem os campos do vídeo continua sendo um plano, e os quatro ficam `null` |
| `AKeyTheSiteRefusesIsNoPlan` | 401 → `null` |
| `APlanWithoutAllItsFieldsIsNoPlan` | 200 com só `server` e `enabled` → `null` |
| `ASiteThatCannotBeReachedIsNoPlan` | Sem conexão → `null`, sem exceção |
| `TheAccessToYouTubeIsAskedWithTheKey` | O acesso ao YouTube é pedido com `POST` em `.../api/broadcast/youtube-token`, com a chave no cabeçalho e **sem corpo**; o `accessToken` da resposta é lido ([página 06](06-transmissoes-youtube-e-rtmp.md)) |
| `ASiteThatRefusesGivesNoAccessToYouTube` (3 casos) | 401, 409 e 502 → `null` |
| `WhatAnyoneCanReadIsAskedWithoutTheKey` | O estado ao vivo, a lista de partidas e o detalhe de uma partida saem **sem** o cabeçalho `Authorization` |
| `TheMatchesOfTheServerAreRead` | A lista de partidas é lida (2 itens, com `id` e `lastMapAt`), e a URL chamada é `.../api/v1/matches?server=competitive-1` ([página 12](12-titulo-e-descricao-da-transmissao.md)) |
| `AMatchIsReadWithItsTeamsItsScoreAndItsAwards` | O detalhe de uma partida é lido: campanha e placar, os nomes de um time, o MVP e o endereço da página. A URL é `.../api/v1/matches/1532` |
| `ASiteThatCannotBeReachedHasNoMatches` | Sem conexão → `null` para a lista e para o detalhe, sem exceção |
| `ASiteThatCannotBeReachedIsNoServer` | Sem conexão (fila vazia) → `null`, sem exceção |
| `AnAnswerThatIsNotTheLiveServerIsNoServer` | 200 com `<html></html>` → `null` |
| `TheVideoOnTheAirIsToldWithTheKey` | O vídeo no ar é dito com `PUT` em `https://stats.example.com/api/broadcast/on-air`, com a chave inteira no cabeçalho `Authorization` e o corpo exatamente `{"videoId":"video-1","capturedAt":"2026-12-23T20:00:00+00:00","positionInSeconds":-12.5}`; a resposta de mentira é um `204` sem corpo. Teste novo da noite de 2026-12-25 |
| `TheEndOfTheBroadcastIsToldWithTheKey` | O fim é dito com `DELETE` no mesmo endereço, com a chave no cabeçalho. Idem |
| `ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast` | Sem conexão, `OnAirAsync` e `OffAirAsync` voltam **sem exceção**; as duas requisições foram tentadas. Idem |

Eram 16 testes e 18 casos até os três do vídeo no ar. O teste `TheDelayOfTheBroadcastIsReadWhenTheSiteHasOne`, que lia o atraso de dentro do estado ao vivo, foi removido junto com o campo. Não há teste para o tempo limite (linha 9 do código), para o limite de 1 MB nem para o identificador escapado na consulta ao vivo (linha C). A regra do endereço é testada pelo lado do diretor (`AnAddressThatIsNotAHostAndAPortNeverReachesTheGame`, [página 07](07-diretor-da-sessao.md)).

### `MatchDetectorTests` — 13 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Matches/MatchDetectorTests.cs`](../../tests/L4D2MatchStream.Tests/Matches/MatchDetectorTests.cs). Quase todos usam um plano de mentira (`Plans.Detecting(true, 6, 30, 300)`: ligado, 6 jogadores, 30 s, 300 s; os tempos são os padrões do site, e o 6 era o padrão de jogadores até 2026-12-24, hoje 4) e o construtor de cenários `Servers.Live(humanos, bots, estado)`. Desde 2026-12-25 esse construtor monta o servidor com o modo de partida `ZoneMod` carregado (`Servers.Configuration`); o apoio novo `Servers.LiveWithoutMatchMode(humanos)` monta o mesmo servidor, `Online` e sem bots, **sem** o modo de partida. Os dois estão em [`Fakes/Servers.cs`](../../tests/L4D2MatchStream.Tests/Fakes/Servers.cs).

| Teste | O que prova |
|---|---|
| `AServerWithEnoughPlayersIsAMatchAfterTheWait` | 8 humanos: inativo aos 0 s e aos 29 s, **ativo aos 30 s**. O limite é "maior ou igual" |
| `PlayersWhoLeaveBeforeTheWaitAreNotAMatch` | 8 → 2 (aos 20 s) → 8 (aos 40 s): inativo. A observação contrária zerou a contagem |
| `BotsDoNotCountAsPlayers` | 5 humanos + 3 bots por 1 minuto: inativo |
| `AServerThatHasNotLoadedItsMatchModeHasNoMatch` | 8 humanos por 1 minuto, servidor `Online`, **sem modo de partida** (`Servers.LiveWithoutMatchMode(8)`): inativo. Teste novo de 2026-12-25 |
| `AnOfflineServerHasNoMatch` | 8 humanos com o servidor `Offline`: inativo |
| `AMatchGoesOnWhenThePlayersComeBackInTime` | Ativo; 3 humanos aos 10 min, 8 aos 14 min, 3 aos 16 min: continua ativo. A segunda queda começou uma contagem **nova** |
| `AMatchEndsWhenThePlayersStayAway` | Ativo; 3 humanos aos 10 min e aos 15 min: inativo |
| `AMatchEndsWhenTheSiteStopsAnsweringForTooLong` | Ativo; estado ao vivo `null` aos 10 min (continua ativo) e aos 15 min (inativo) |
| `ABroadcastTurnedOffOnTheSiteHasNoMatch` | 8 humanos por 1 minuto com o plano **desligado**: inativo |
| `AMatchEndsAfterTheWaitWhenTheBroadcastIsTurnedOffOnTheSite` | Ativo; plano desligado aos 10 min (continua ativo) e aos 15 min (inativo). Desligar no site respeita a espera de parada |
| `WithoutAPlanThereIsNoMatch` | 8 humanos por 1 minuto com `plan = null`: inativo |
| `AMatchEndsAtOnceWhenThereIsNoPlanAnymore` | Ativo; `plan = null` com 8 humanos: inativo **na mesma chamada**. Sem plano, a espera é zero |
| `ThePlayersNeededAndTheWaitsAreTheOnesOfThePlan` | Um plano com 2 jogadores, 5 s e 10 s: inativo aos 4 s, ativo aos 5 s; com 1 jogador desde os 20 s, ativo aos 29 s e inativo aos 30 s. Os três números vêm do plano, não de uma constante |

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
7. O site informa o endereço `203.0.113.10:27015;quit`. O que o programa faz, e que estrago esse endereço faria sem a conferência?
   <details><summary>Resposta</summary>Não faz nada: <code>HasAddress()</code> devolve <code>false</code> e o diretor trata o servidor como sem endereço. Sem a conferência, quando o jogo precisasse entrar de novo, o programa escreveria <code>connect 203.0.113.10:27015;quit</code> no console, e o ponto e vírgula faria o jogo executar <code>quit</code> (ou qualquer outro comando que estivesse ali).</details>
8. De onde vem o atraso de uma transmissão, e quem pode mudá-lo sem tocar na máquina?
   <details><summary>Resposta</summary>Do campo <code>delayInSeconds</code> do plano de transmissão, que o programa lê do site com a chave de transmissão. Um administrador define o valor (60 a 900 s; vazio vale 60) na aba Transmissão do servidor de jogo, no site. Não há mais reserva no <code>.env</code>, e a API pública não traz mais o atraso.</details>
9. Quais chamadas do `HubClient` levam a chave de transmissão, e quais não?
   <details><summary>Resposta</summary>Levam: a leitura do plano (<code>GET api/broadcast/settings</code>) e o pedido de acesso ao YouTube (<code>POST api/broadcast/youtube-token</code>). Desde a noite de 2026-12-25, levam também os dois avisos do vídeo no ar (<code>PUT</code> e <code>DELETE api/broadcast/on-air</code>). Não levam: o estado ao vivo, a lista de partidas e o detalhe de uma partida, que são rotas públicas.</details>
10. O site fica fora do ar por 3 minutos durante uma partida. O que acontece com o plano e com a partida?
    <details><summary>Resposta</summary>O plano que o diretor já tinha continua valendo: um <code>null</code> não o substitui. O estado ao vivo vira <code>null</code>, o detector liga o cronômetro de parada e, como 3 minutos é menos que os 300 s do plano, a partida segue. Quando o site volta, a primeira resposta com jogadores zera o cronômetro.</details>
11. O programa acabou de iniciar e a chave de transmissão está errada. De quanto em quanto tempo ele pergunta pelo plano, e o que ele pergunta sobre o estado ao vivo?
    <details><summary>Resposta</summary>A cada <code>PollInterval</code> (10 s), porque ainda não há plano nenhum. Sobre o estado ao vivo ele não pergunta nada: sem plano não sabe qual é o servidor, e o detector recebe <code>null</code> nos dois.</details>
12. O site responde: servidor `Online`, 8 humanos, e o campo `configuration` não vem. Com o mínimo 4 no plano, há partida? Por que a regra existe?
    <details><summary>Resposta</summary>Não. Desde 2026-12-25 a observação exige <code>!string.IsNullOrEmpty(live.Server.Configuration)</code>: sem modo de partida carregado, o servidor ainda é o jogo puro. Na primeira live de verdade a conta de transmissão entrou nesse intervalo, o plugin da câmera ainda não estava carregado, e o jogo lhe deu um sobrevivente: ela ficou cerca de um minuto e meio no ar como sobrevivente, com o placar aberto. A consequência é que um servidor que nunca carrega um modo de partida nunca é transmitido. A correção tem teste unitário (<code>AServerThatHasNotLoadedItsMatchModeHasNoMatch</code>) e foi publicada em 2026-12-25; num teste em produção desse dia, com o servidor ainda no jogo comum, o programa não abriu o jogo.</details>
