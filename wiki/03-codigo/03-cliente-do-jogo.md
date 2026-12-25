# Cliente do jogo

[← Hub e detecção de partida](02-hub-e-deteccao-de-partida.md) · [Início](../README.md) · Próximo: [Captura →](04-captura.md)

Arquivos: [`Game/GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) · [`Game/IGameClient.cs`](../../src/L4D2MatchStream/Game/IGameClient.cs) · [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o `GameClient` é o "controle remoto" do jogo: inicia o processo com o endereço do servidor, descobre se o jogo está **fora do servidor, carregando o mapa ou jogando** perguntando `status` e `getpos` por uma porta TCP local, envia comandos de console por essa mesma porta e, na hora de fechar, pede `quit` com educação antes de matar o processo.

## Para que serve

O programa precisa de um jogo aberto, dentro do servidor, mostrando a partida. Mas ele não tem mãos: não clica em menus nem digita no console. Tudo o que ele faz com o jogo passa por duas vias:

| Via | Para quê | API do .NET |
|---|---|---|
| **Processo** | Abrir o jogo, saber se está aberto, matar | `System.Diagnostics.Process` |
| **Console de rede** | Perguntar e mandar comandos com o jogo aberto | `System.Net.Sockets.TcpClient` |

> 💡 **Analogia.** Pense num carro de controle remoto com um interfone. Ligar e desligar o carro é a via do **processo**. O interfone é a **console de rede**: você fala um comando por vez e ouve o que o carro responde. A analogia deixa de valer num ponto: o interfone não avisa quando a resposta terminou. Você fala, escuta por um tempo fixo e desliga. O programa faz exatamente isso.

## A interface

```csharp
public interface IGameClient
{
    bool IsRunning { get; }
    void Start(string address, VideoFormat video);
    Task<GameState> StateAsync(CancellationToken cancellationToken);
    Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}
```

| Membro | Pergunta ou ordem | Quem chama (no `StreamDirector`) |
|---|---|---|
| `IsRunning` | "O processo do jogo existe?" | `WatchGameAsync` (a verificação do jogo dentro de `LiveAsync`) e `RejoinAsync` |
| `Start(address, video)` | "Abra o jogo, com uma janela deste tamanho, e entre neste servidor" | `StartGame`, o único lugar que abre o jogo desde 2026-12-24. Quem o chama: `IdleAsync` (começo da sessão) e `RejoinAsync` (o jogo fechou no meio), as duas com o **mesmo** `video` |
| `StateAsync` | "O jogo está **fora** de um servidor, **carregando** o mapa ou **jogando**?" | `StartingAsync` e `WatchGameAsync`, a cada `CheckInterval` |
| `SendAsync(commands)` | "Execute estes comandos de console" | `SendCommandsAsync` (os `StartCommands`, uma vez a cada abertura do jogo, e os `ConnectedCommands`; chamado por `GoLiveAsync`, antes de criar a transmissão, e por `WatchGameAsync`, a cada verificação em que o jogo está no servidor) e `RejoinAsync` (`connect <endereço>`) |
| `StopAsync` | "Feche o jogo" | `IdleAsync` (antes de abrir), `StartDrainingAsync` (fim da partida) e o `StopAsync` do diretor (as desistências de `StartingAsync` e a parada do programa) |

A resposta de `StateAsync` é um enum de três valores, em [`Game/Enums/GameState.cs`](../../src/L4D2MatchStream/Game/Enums/GameState.cs):

```csharp
public enum GameState
{
    Offline,
    Loading,
    Playing
}
```

| Valor | Quer dizer | O que o diretor faz com ele |
|---|---|---|
| `Offline` | O jogo está fechado, abrindo, no menu ou ainda conectando: **não está num servidor** | Espera (em `Starting`) ou manda entrar de novo (em `Live`) |
| `Loading` | O jogo já está no servidor, mas **a tela ainda é a de carregamento** | Espera. Não entra no ar, não envia comandos e não manda entrar de novo |
| `Playing` | O jogo está no servidor **e o mapa terminou de carregar** | Envia os `ConnectedCommands` e entra no ar |

> ⚠️ **Atenção.** Até 2026-12-23 o método se chamava `IsConnectedAsync` e devolvia `bool`. Ele só olhava a linha `hostname:` do `status`, e por isso a transmissão começava na tela de carregamento. O porquê da troca está em [Por que `hostname:` não basta](#por-que-hostname-não-basta).

Nos testes do diretor, quem está atrás dessa interface é o `FakeGameClient`. A classe de verdade roda com um jogo de verdade (ou com o dublê do teste do contêiner) e, desde 2026-12-24, tem quatro testes unitários só para o `StateAsync`, contra uma porta de console de mentira ([Testes do módulo](#testes-do-módulo)).

## Os tempos de `AppConsts.Game`

```csharp
public const string AddressPlaceholder = "{address}";
public const string ConsolePortPlaceholder = "{consolePort}";
public const string AddressPattern = @"\A[A-Za-z0-9][A-Za-z0-9.-]*:[0-9]{1,5}\z";
public const string StatusCommand = "status";
public const string PositionCommand = "getpos";
public const string ConnectCommand = "connect ";
public const string QuitCommand = "quit";
public const string ConnectedMarker = "hostname:";
public const string PositionMarker = "setpos ";
public const string LoadingPosition = "setpos 0.000000 0.000000 0.000000";
public const char ConsoleLineBreak = '\n';
public const int ConsoleBufferSize = 65536;

public static readonly TimeSpan ConsoleStatusListen = TimeSpan.FromSeconds(2);
public static readonly TimeSpan ConsoleCommandListen = TimeSpan.FromMilliseconds(500);
public static readonly TimeSpan GameQuitTimeout = TimeSpan.FromSeconds(10);
public static readonly TimeSpan ProcessPollInterval = TimeSpan.FromMilliseconds(500);
```

| Constante | Valor | Efeito |
|---|---|---|
| `ConsoleStatusListen` | 2 s | Tempo ouvindo a resposta do `status` e do `getpos` |
| `ConsoleCommandListen` | 500 ms | Tempo ouvindo depois de enviar comandos que não precisam de resposta |
| `GameQuitTimeout` | 10 s | Quanto o jogo tem para sair sozinho depois do `quit` |
| `ProcessPollInterval` | 500 ms | Intervalo entre duas olhadas "o processo ainda existe?" durante essa espera |
| `ConsoleBufferSize` | 65.536 bytes | Tamanho do bloco de leitura da resposta |
| `ConsoleLineBreak` | `\n` | Fim de cada comando |
| `AddressPattern` | `\A[A-Za-z0-9][A-Za-z0-9.-]*:[0-9]{1,5}\z` | O formato que um endereço precisa ter para chegar ao jogo: um nome ou IP que **não começa por hífen nem por ponto** (desde 2026-12-24), dois-pontos e uma porta. Quem aplica é `ServerSummary.HasAddress()` ([Hub e detecção](02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta)) |
| `ConnectedMarker` | `hostname:` | O que a resposta do `status` tem quando o jogo está num servidor |
| `PositionMarker` | `setpos ` | O que a resposta do `getpos` tem |
| `LoadingPosition` | `setpos 0.000000 0.000000 0.000000` | A posição que o `getpos` dá **enquanto o mapa carrega** |

Os três tempos que você **configura** (`StartTimeout`, `CheckInterval`, `JoinTimeout`) não são usados aqui. São do diretor, que decide **quando** chamar o `GameClient` ([página 07](07-diretor-da-sessao.md)).

## Iniciar o processo: `Start`

```csharp
public void Start(string address, VideoFormat video)
{
    var start = new ProcessStartInfo
    {
        FileName = settings.Executable,                 // (1)
        WorkingDirectory = settings.WorkingDirectory,
        UseShellExecute = false                         // (2)
    };

    var settingsVariables = start.Environment.Keys      // (3)
        .Where(name => name.StartsWith(AppConsts.SettingsVariablePrefix, StringComparison.OrdinalIgnoreCase))
        .ToList();

    foreach (var name in settingsVariables)
        start.Environment.Remove(name);

    var consolePort = settings.ConsolePort.ToString(CultureInfo.InvariantCulture);

    foreach (var argument in settings.Arguments)        // (4)
    {
        var withAddress = argument.Replace(AppConsts.AddressPlaceholder, address);
        var withPort = withAddress.Replace(AppConsts.ConsolePortPlaceholder, consolePort);
        var withVideo = video.Fill(withPort);

        start.ArgumentList.Add(withVideo);              // (5)
    }

    using var process = Process.Start(start);           // (6)

    logger.LogInformation("The game was started at {Width}x{Height} to join {Address}.", video.Width, video.Height, address);
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `FileName = settings.Executable` | O que executar | Na imagem é `stream-game`, um script, não o jogo em si ([Imagem e scripts](08-imagem-e-scripts.md)) |
| 2 | `UseShellExecute = false` | Inicia o processo direto, sem passar por um shell | É o que permite usar `ArgumentList` e mexer em `Environment` |
| 3 | `start.Environment.Remove(name)` | Tira do ambiente do jogo toda variável que começa com `Stream__` | O jogo **não herda** as configurações do programa. Veja [O jogo não recebe os segredos](#o-jogo-não-recebe-os-segredos) |
| 4 | `foreach (var argument in settings.Arguments)` | Percorre os argumentos configurados | Cada argumento passa pelas três trocas (endereço, porta e vídeo), mesmo que não tenha placeholder |
| 5 | `start.ArgumentList.Add(withVideo)` | Um item da lista = um argumento do processo | Não há texto único a ser "quebrado" por espaços ou aspas. Um endereço estranho não vira dois argumentos. O que a lista não impede é um argumento que **começa por hífen** ser lido pelo jogo como opção; disso cuida a regra do endereço, mais abaixo |
| 6 | `using var process = Process.Start(start)` | Inicia e **solta** o objeto | O `using` descarta o `Process` ao sair do método. Isso não fecha o jogo: só libera o "cabo" que o .NET tinha para ele |

### O jogo não recebe os segredos

Todo processo filho **herda** as variáveis de ambiente de quem o iniciou. O programa recebe as suas configurações por variáveis `Stream__...`, e entre elas está a **chave de transmissão** (`Stream__Hub__Key`): com ela, qualquer um pode ler o plano de transmissão do servidor e pedir ao site um token de acesso ao canal do YouTube. Sem o trecho (3), o jogo carregaria esse segredo no próprio ambiente, e o jogo é justamente o processo que **entra em servidores de outras pessoas** e carrega o que eles mandam.

Até a manhã de 2026-12-24 o que estava em jogo era ainda mais sério: as variáveis traziam o client secret e o *refresh token* do canal. Eles saíram da máquina (hoje ficam só no site, que entrega ao programa um token de acesso de cerca de uma hora: [Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md)). A proteção continua igual e continua necessária, agora para um segredo menor.

`AppConsts.SettingsVariablePrefix` é `"Stream__"` (a seção `Stream` mais os dois sublinhados). `start.Environment` começa como uma cópia do ambiente do programa; o código lista os nomes com esse prefixo e remove cada um **só da cópia** que vai para o jogo. O programa continua com as suas.

| Processo | Variáveis `Stream__*` no ambiente | `VNC_PASSWORD` |
|---|---|---|
| O `tini` (PID 1) | **Todas**, do início ao fim do contêiner | **Sim**, do início ao fim do contêiner, se ela foi definida |
| O programa (`dotnet`) | Todas (9 no teste, feito com o `.env` daquele dia; o modelo de `.env` de hoje tem 3), entre elas `Stream__Hub__Key` | Não (o `entrypoint.sh` a apaga para o que inicia depois de guardar a senha) |
| A Steam | Nenhuma (o `entrypoint.sh` a inicia sem elas) | Não |
| O jogo (`hl2_linux`) | Nenhuma (este trecho) | Não |

Os números da tabela foram medidos no teste de 2026-12-24 ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)), menos a linha do `tini`, que **não foi medida**: ela vem de como o Linux funciona. A outra metade dessa proteção, a da Steam, está em [Imagem e scripts](08-imagem-e-scripts.md).

> ⚠️ **O que esta proteção não cobre.** Tirar uma variável do ambiente de um processo não a tira dos outros. O `tini`, o primeiro processo do contêiner, recebeu do Docker o ambiente **original** e fica com ele enquanto o contêiner existir: o `unset` do `entrypoint.sh` vale para o script e para o que ele inicia, não para quem o iniciou. O ambiente de um processo fica em `/proc/<pid>/environ`, e todos os processos do contêiner rodam com o mesmo usuário (`stream`). Em princípio, então, um processo desse usuário que queira ler `/proc/1/environ` encontra ali a chave de transmissão e, se estiver definida, a senha da tela remota; e o `dotnet` guarda a `Stream__Hub__Key` no próprio ambiente. O que a proteção garante é mais estreito: a Steam e o jogo **não carregam** os segredos no ambiente deles, e por isso não os repassam aos processos que iniciam nem os deixam num despejo de memória ou num relatório de erro. A leitura de `/proc/1/environ` de dentro do jogo **não foi testada**. Está em [Pontos de atenção](../06-pontos-de-atencao.md).

### O tamanho da janela vem do site

Desde 2026-12-24 o `Start` recebe um segundo parâmetro, o [`VideoFormat`](../../src/L4D2MatchStream/Capture/VideoFormat.cs): o vídeo da transmissão, com largura, altura, quadros por segundo e taxa de bits. O `video.Fill` troca os marcadores do vídeo em cada argumento. Na imagem, o jogo usa dois deles:

| Nos argumentos | Com 1080p | Com 720p |
|---|---|---|
| `-w {width}` | `-w 1920` | `-w 1280` |
| `-h {height}` | `-h 1080` | `-h 720` |

O `GameClient` não escolhe nada: quem monta o `VideoFormat` é o diretor, uma vez por transmissão, a partir do plano ([Diretor da sessão](07-diretor-da-sessao.md#o-vídeo-da-transmissão)). O mesmo objeto vai depois para a captura. É isso que garante que a janela aberta aqui tem o tamanho do retângulo que o `ffmpeg` vai ler ([Captura](04-captura.md)).

A linha de log passou a dizer o tamanho: `The game was started at 1920x1080 to join <endereço>.`

### O endereço chega aqui já conferido

`Start` troca `{address}` pelo endereço sem conferir nada. Quem confere é o diretor, **antes** de chamar: ele só abre o jogo quando `serverLive.Server.HasAddress()` é verdadeiro, e esse método exige o formato `host:porta` (`AppConsts.AddressPattern`). São dois motivos. O primeiro é este método: um endereço que começasse por hífen (`-novid:27015`) chegaria ao jogo como uma **opção de abertura**, e não como o servidor a entrar; desde 2026-12-24 a expressão o recusa. O segundo é o `RejoinAsync`, mais abaixo: o mesmo endereço é escrito numa **linha de console** (`connect <endereço>`), e num console um ponto e vírgula ou uma quebra de linha começa outro comando. A explicação completa está em [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta).

### Os argumentos, com os valores da imagem

Com o endereço fictício `203.0.113.10:27015` e a porta padrão, os argumentos de [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) viram:

```text
stream-game -novid -console -netconport 27999 -windowed -noborder -w 1920 -h 1080 -x 0 -y 0
            +rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033
            +mat_grain_scale_override 0 +mat_queue_mode 0
            +connect 203.0.113.10:27015
```

O exemplo usa 1080p, o padrão do site.

| Argumento | Para quê |
|---|---|
| `-novid` | Pula o vídeo de abertura |
| `-console` | Habilita o console do jogo |
| `-netconport 27999` | Abre a **console de rede** nessa porta TCP. É por ela que o programa conversa com o jogo |
| `-windowed -noborder -w 1920 -h 1080` | Janela sem borda, do tamanho escolhido no site (`{width}` e `{height}`) |
| `-x 0 -y 0` | A janela no canto superior esquerdo da tela virtual, que tem sempre 1920x1080. É dali que a captura lê ([Tela virtual](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md#a-tela-é-sempre-a-maior-a-janela-é-que-muda)) |
| `+mat_grain_scale_override 0` | Desliga o granulado de filme do jogo. É um comando de console, por isso cabe aqui; o antisserrilhado e o filtro anisotrópico não cabem, e vão pelo arquivo de vídeo do jogo ([Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)) |
| `+mat_queue_mode 0` | Faz o jogo desenhar numa linha de execução só. Com a escolha do próprio jogo (`-1`), ele desenhava cerca de 17 imagens novas por segundo no contêiner, com a captura a 60. Também é um comando de console: escrito no arquivo de vídeo, o jogo não o obedeceu. Entrou em 2026-12-25 e foi publicado no mesmo dia. Conferido no contêiner, com um jogo aberto à mão num mapa local: o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e o jogo desenhou 55 imagens novas por segundo ([Imagem e scripts](08-imagem-e-scripts.md) · [a medição](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)) |
| `+rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033` | Configurações de rede do cliente. Com as do padrão do jogo (lerp de 100 ms), o ZoneMod avisava que o cliente seria movido para espectador por lerp; estas resolveram |
| `+connect 203.0.113.10:27015` | Entra no servidor assim que o jogo abre |

Os que começam com `-` são opções de inicialização; os que começam com `+` são comandos de console executados na abertura.

### Por que o programa não guarda o processo que iniciou

Repare na linha (6): o `Process` é descartado na hora. O programa **nunca** pergunta "o processo que eu iniciei ainda vive?". Ele pergunta "existe algum processo chamado `hl2_linux`?":

```csharp
public bool IsRunning
{
    get
    {
        var processes = Process.GetProcessesByName(settings.ProcessName);

        foreach (var process in processes)
            process.Dispose();

        return processes.Length > 0;
    }
}
```

O motivo está na imagem: o que o programa inicia é o script `stream-game`, que por sua vez passa a vez a outros programas até chegar ao executável do jogo. O processo que importa não é o que o `Process.Start` devolveu. Daí as duas configurações separadas:

| Configuração | Na imagem | No teste do contêiner |
|---|---|---|
| `Executable` (o que **iniciar**) | `stream-game` | `python3` (um dublê) |
| `ProcessName` (o que **procurar** e **matar**) | `hl2_linux` | `glxgears` (a janela que o dublê abre) |

Procurar pelo nome tem outro efeito: um jogo que já estava aberto antes de o programa subir é enxergado normalmente.

> ⚠️ **Atenção.** `StopAsync` mata **todo** processo com o nome configurado, não só o que o programa abriu. Dentro do contêiner isso é o desejado: só existe um jogo. Se você rodar o programa no seu computador com `ProcessName` apontando para o jogo, ele vai fechar o **seu** jogo no começo de cada sessão.

## A console de rede

Quando o jogo é aberto com `-netconport <porta>`, ele passa a aceitar conexões **TCP** nessa porta. O protocolo é o mais simples possível:

- o que chega pela conexão é tratado como **linhas de console**: cada linha terminada em `\n` é um comando;
- o que o console imprime é devolvido pela mesma conexão, como **texto puro**.

Não há cabeçalho, tamanho de mensagem nem marca de fim de resposta. O código também não envia senha: abre a conexão e já escreve o comando.

```mermaid
sequenceDiagram
    participant P as GameClient
    participant J as Jogo (porta 27999, 127.0.0.1)

    P->>J: abre conexão TCP
    P->>J: "status\ngetpos\n"
    Note over P: escuta por 2 s
    J-->>P: "hostname: ...\nversion : ...\n..."
    J-->>P: "setpos 10715.87 7907.87 -480.50;setang ..."
    Note over P: tempo esgotado
    P->>J: fecha a conexão
    Note over P: sem "hostname:" → Offline<br/>com "hostname:" e posição zero → Loading<br/>com "hostname:" e posição de verdade → Playing
```

### `ConsoleAsync`: a conversa inteira

```csharp
private async Task<string> ConsoleAsync(IReadOnlyList<string> commands, TimeSpan listen, CancellationToken cancellationToken)
{
    using var client = new TcpClient();                                               // (1)

    await client.ConnectAsync(IPAddress.Loopback, settings.ConsolePort, cancellationToken);   // (2)

    var stream = client.GetStream();
    var text = string.Join(AppConsts.ConsoleLineBreak, commands) + AppConsts.ConsoleLineBreak;   // (3)
    var bytes = Encoding.UTF8.GetBytes(text);

    await stream.WriteAsync(bytes, cancellationToken);                                // (4)

    using var listening = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);   // (5)
    listening.CancelAfter(listen);

    var output = new StringBuilder();
    var buffer = new byte[AppConsts.ConsoleBufferSize];

    try
    {
        while (true)
        {
            var read = await stream.ReadAsync(buffer, listening.Token);               // (6)

            if (read == 0)                                                            // (7)
                break;

            var received = Encoding.UTF8.GetString(buffer, 0, read);

            output.Append(received);
        }
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)   // (8)
    {
    }
    catch (IOException)                                                               // (9)
    {
    }

    return output.ToString();
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `using var client = new TcpClient()` | Uma conexão **nova a cada chamada** | Nada fica aberto entre uma verificação e outra. Se o jogo reiniciar, a próxima chamada simplesmente conecta no jogo novo |
| 2 | `ConnectAsync(IPAddress.Loopback, ...)` | Conecta em `127.0.0.1` | Sempre a própria máquina (o próprio contêiner). Se ninguém escuta na porta, lança `SocketException` |
| 3 | `string.Join('\n', commands) + '\n'` | Junta os comandos, um por linha | `["hidepanel info", "gameui_hide"]` vira `"hidepanel info\ngameui_hide\n"` |
| 4 | `stream.WriteAsync(bytes, ...)` | Envia tudo de uma vez | |
| 5 | `CreateLinkedTokenSource` + `CancelAfter(listen)` | Um cancelamento que dispara por **dois** motivos: a parada do programa ou o fim do tempo de escuta | É a forma de dizer "leia por no máximo 2 s" |
| 6 | `stream.ReadAsync(buffer, listening.Token)` | Lê o que chegar | Cada volta do laço acrescenta um pedaço ao `StringBuilder` |
| 7 | `if (read == 0) break` | O outro lado fechou a conexão | Acontece, por exemplo, quando o jogo sai depois do `quit` |
| 8 | `catch (OperationCanceledException) when (...)` | O tempo de escuta acabou: é o fim **normal** da leitura | O filtro deixa passar o cancelamento da parada do programa |
| 9 | `catch (IOException)` | A conexão caiu no meio | Devolve o que já tinha lido |

Como não existe marca de "fim da resposta", o método **sempre** escuta o tempo todo quando o jogo mantém a conexão aberta. Uma verificação de estado custa 2 segundos, e durante esses 2 segundos o passo do diretor fica parado.

## "O jogo entrou? Já dá para mostrar?": `StateAsync`

```csharp
public async Task<GameState> StateAsync(CancellationToken cancellationToken)
{
    try
    {
        var output = await ConsoleAsync([AppConsts.StatusCommand, AppConsts.PositionCommand], AppConsts.ConsoleStatusListen, cancellationToken);   // (1)

        if (!output.Contains(AppConsts.ConnectedMarker))                                                         // (2)
            return GameState.Offline;

        var spawned = output.Contains(AppConsts.PositionMarker) && !output.Contains(AppConsts.LoadingPosition);   // (3)

        return spawned ? GameState.Playing : GameState.Loading;
    }
    catch (SocketException)                                                                                      // (4)
    {
        return GameState.Offline;
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `ConsoleAsync(["status", "getpos"], ...)` | Envia **dois** comandos na mesma conexão e escuta 2 s | As duas respostas chegam no mesmo texto; o custo continua sendo 2 s por verificação |
| 2 | `!output.Contains("hostname:")` | Sem a linha `hostname:`, o jogo não está num servidor | É a pergunta antiga, que continua valendo como primeiro filtro |
| 3 | `Contains("setpos ") && !Contains("setpos 0.000000 0.000000 0.000000")` | Há uma posição, e ela **não é a origem** | É o que separa "carregando" de "jogando" |
| 4 | `catch (SocketException)` | Ninguém escuta na porta | O jogo está fechado ou ainda abrindo: `Offline`, sem log |

Dois comandos de console do jogo estão em uso:

- **`status`** imprime os dados do servidor em que o cliente está. Quando o cliente está num servidor, a resposta traz uma linha `hostname:` com o nome do servidor.
- **`getpos`** imprime onde a câmera do cliente está, no formato `setpos <x> <y> <z>;setang <a> <b> <c>` (é um comando pensado para copiar e colar: `setpos` leva o jogador de volta àquele ponto).

O programa não interpreta nenhuma das duas respostas: só procura três pedaços de texto.

### Por que `hostname:` não basta

Até 2026-12-23 o programa considerava o jogo "no servidor" assim que o `status` respondia `hostname:`. Um teste com um carregamento mais lento mostrou que isso acontece **cerca de 20 segundos antes** de o mapa terminar de carregar. Nesse intervalo:

- o console já responde `hostname:` (o cliente já "assinou" a conexão com o servidor);
- na lista de jogadores do `status`, o estado do próprio cliente é `spawning`, e não `active`;
- o `getpos` devolve a origem: `setpos 0.000000 0.000000 0.000000`;
- **a tela é a de carregamento.**

Os horários medidos em 2026-12-24, contados a partir da abertura do jogo:

| Instante | `status` | Estado do próprio cliente | `getpos` | Tela | `StateAsync` |
|---|---|---|---|---|---|
| Antes de 14 s | sem `hostname:` (ou porta fechada) | — | — | Abrindo, conectando | `Offline` |
| De 14 s a 33 s | `hostname:` presente | `spawning` | posição zero | **Tela de carregamento** | `Loading` |
| Depois de 33 s | `hostname:` presente | `active` | posição de verdade | A partida | `Playing` |

Entrar no ar nesses 19 segundos tinha **dois** defeitos, e o segundo era muito pior que o primeiro:

1. **A live começava na tela de carregamento.** Feio, mas passageiro.
2. **A tela ficava preta a sessão inteira.** Um dos `ConnectedCommands` é `gameui_hide`, que esconde o console e os menus. Enviado **durante** o carregamento, ele escondia a própria tela de carregamento, e a visão do jogo ficava preta dali até o fim da partida. O som continuava; a imagem não voltava.

Por isso o programa passou a distinguir os dois momentos, e a regra do diretor ficou: **só `Playing` libera os comandos e a transmissão**.

> 💡 **Analogia.** É a diferença entre o ator já estar no teatro (`hostname:`) e já estar no palco com a cortina aberta (`getpos` com posição). Abrir a transmissão quando ele ainda está no camarim mostra a cortina fechada. A analogia deixa de valer num ponto: aqui, mandar "apagar as luzes da plateia" (`gameui_hide`) cedo demais apagava o palco também.

Por que a posição, e não a palavra `spawning`? O `getpos` dá uma resposta de uma linha, com formato fixo, que não depende do nome que a conta tem no servidor. Achar a linha do próprio cliente na lista do `status` exigiria saber esse nome e interpretar a tabela.

### Tabela de decisão

| Situação do jogo | O que acontece na conversa | Resultado | Quanto demora |
|---|---|---|---|
| Fechado, ou ainda abrindo (a porta não existe) | `ConnectAsync` lança `SocketException` | `Offline` | Imediato |
| Aberto, mas fora de um servidor (menu, conectando) | A resposta chega sem `hostname:` (o `status` diz `Not connected to server.`) | `Offline` | 2 s |
| No servidor, **carregando o mapa** | `hostname:` presente; `getpos` dá a posição zero (ou ainda não respondeu) | `Loading` | 2 s |
| No servidor, **com o mapa carregado** | `hostname:` presente; `getpos` dá uma posição diferente de zero | `Playing` | 2 s |
| O programa está parando | O cancelamento sobe | — | — |

Quatro observações sobre o que `Playing` **não** garante:

- **Não diz em qual servidor.** O código não compara o `hostname:` com o servidor esperado. Na prática o jogo só recebe um endereço (o do `+connect`), então não há outro servidor em que ele pudesse estar.
- **Não diz que a imagem está boa.** O jogo pode estar no servidor com um painel cobrindo a tela. Para isso existem os `ConnectedCommands`.
- **Não diz em que time.** Manter a conta nos espectadores é trabalho do plugin ([Plugin stream camera](09-plugin-stream-camera.md)).
- **Depende de a câmera não estar exatamente na origem do mapa.** Um espectador parado no ponto `0 0 0` seria lido como `Loading`. Não foi observado: a câmera do plugin acompanha jogadores.

> ⚠️ **Atenção.** `Loading` não acontece só na entrada. A cada **troca de mapa** o cliente carrega de novo, e por alguns segundos volta a responder `hostname:` com posição zero. O diretor trata isso: não manda `connect` (o jogo não saiu do servidor) e reenvia os `ConnectedCommands` quando o novo mapa termina de carregar ([Diretor da sessão](07-diretor-da-sessao.md)).

## Comandos pós-conexão: `SendAsync`

```csharp
public async Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken)
{
    try
    {
        await ConsoleAsync(commands, AppConsts.ConsoleCommandListen, cancellationToken);
    }
    catch (SocketException exception)
    {
        logger.LogWarning("The console of the game did not take the commands: {Message}", exception.Message);
    }
}
```

É a mesma conversa, com duas diferenças: escuta só 500 ms e **joga fora** o que ouviu. O efeito prático da escuta é manter a conexão aberta por meio segundo depois de escrever, em vez de fechá-la no mesmo instante.

O método é usado para três coisas:

| Comandos | Quando | Para quê |
|---|---|---|
| Os `ConnectedCommands` | Na entrada (antes de criar a transmissão e de iniciar a captura) e, desde 2026-12-24, **a cada verificação** (`CheckInterval`, 15 s) em que o jogo está em `Playing`: isso cobre a troca de mapa, a reconexão e o painel que o servidor abre depois da chegada | Limpar a tela |
| `connect <endereço>` | O jogo está aberto mas saiu do servidor | Entrar de novo sem reabrir o jogo |
| `quit` | No `StopAsync` | Fechar o jogo |

Os `ConnectedCommands` da imagem:

| Comando | Efeito |
|---|---|
| `hidepanel info` | Fecha o painel de boas-vindas (MOTD) que cobre a imagem ao entrar |
| `gameui_hide` | Esconde o console e os menus |
| `net_graph 0` | Desliga o gráfico de rede |
| `cl_showpos 0` | Desliga o mostrador de posição |

Se a porta não responder, os comandos se perdem: sai um aviso no log e a vida segue. O `SendAsync` não tenta de novo.

> ⚠️ **Atenção.** Nenhum desses comandos mexe no **som**. O jogo toca o chat de voz dos dois times, e a transmissão leva esse som ao ar. Desligar com `voice_enable 0` nos `ConnectedCommands` era uma decisão em aberto; em 2026-12-24 ficou decidido **manter o chat de voz ligado, por enquanto** ([Pontos de atenção](../06-pontos-de-atencao.md#16-o-chat-de-voz-dos-dois-times-vai-ao-ar)).

## Fechar: `quit` e depois matar

```csharp
public async Task StopAsync(CancellationToken cancellationToken)
{
    if (!IsRunning)                                                       // (1)
        return;

    await SendAsync([AppConsts.QuitCommand], cancellationToken);          // (2)

    var deadline = time.GetUtcNow() + AppConsts.GameQuitTimeout;          // (3)

    while (IsRunning && time.GetUtcNow() < deadline)
        await Task.Delay(AppConsts.ProcessPollInterval, time, cancellationToken);

    foreach (var process in Process.GetProcessesByName(settings.ProcessName))   // (4)
    {
        process.Kill(true);
        process.Dispose();
    }

    logger.LogInformation("The game was closed.");
}
```

```mermaid
flowchart TD
    A["StopAsync"] --> B{"Existe processo<br/>com o nome?"}
    B -- não --> Z["Sai sem fazer nada<br/>(e sem log)"]
    B -- sim --> C["Envia quit pela console"]
    C --> D{"O processo sumiu?"}
    D -- sim --> F
    D -- "não, e ainda não deu 10 s" --> E["Espera 500 ms"] --> D
    D -- "não, e já deu 10 s" --> F["Mata todo processo com o nome<br/>(com os filhos)"]
    F --> G["Log: The game was closed."]
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `if (!IsRunning) return` | Nada a fechar | Por isso o diretor pode chamar `StopAsync` "por garantia" antes de abrir o jogo, sem custo |
| 2 | `SendAsync(["quit"])` | Pede para o jogo sair | Se a console não responder (jogo travado), é só um aviso; a espera e a morte vêm a seguir |
| 3 | O laço de espera | Dá até 10 s para o jogo sair por conta própria | Olha a cada 500 ms; sai antes se o processo sumir |
| 4 | `process.Kill(true)` | Mata o que sobrou | O `true` é "a árvore inteira": o processo e os filhos. Se o `quit` funcionou, a lista está vazia e nada é morto |

Pedir antes de matar dá ao jogo a chance de fechar do jeito normal. Matar depois garante que, de um jeito ou de outro, **não sobra jogo aberto**. Isso importa mais do que parece: a conta Steam não abre o jogo em dois lugares, e um jogo esquecido aberto seguraria a vaga de espectador no servidor.

No pior caso (o jogo travado, sem responder), o `StopAsync` leva cerca de 10 segundos. O passo do diretor fica parado nesse tempo.

## 🧪 Experimente

**1. Converse com um "jogo" de mentira.** O experimento reproduz, em PowerShell, o que o `ConsoleAsync` faz. Não precisa do jogo.

Terminal 1, o dublê do jogo (atende uma conexão e termina):

```powershell
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 27999)
$listener.Start()
$connection = $listener.AcceptTcpClient()
$stream = $connection.GetStream()
$buffer = New-Object byte[] 4096
$read = $stream.Read($buffer, 0, $buffer.Length)
"Recebido: " + [Text.Encoding]::UTF8.GetString($buffer, 0, $read)
$answer = [Text.Encoding]::UTF8.GetBytes("hostname: Servidor de teste`nversion : 2.2.4.3`n")
$stream.Write($answer, 0, $answer.Length)
Start-Sleep 4
$connection.Close(); $listener.Stop()
```

Terminal 2, o papel do `GameClient`:

```powershell
$client = [Net.Sockets.TcpClient]::new('127.0.0.1', 27999)
$stream = $client.GetStream()
$bytes  = [Text.Encoding]::UTF8.GetBytes("status`n")
$stream.Write($bytes, 0, $bytes.Length)
Start-Sleep -Seconds 2                      # ConsoleStatusListen
$buffer = New-Object byte[] 65536           # ConsoleBufferSize
$read   = if ($stream.DataAvailable) { $stream.Read($buffer, 0, $buffer.Length) } else { 0 }
$text   = [Text.Encoding]::UTF8.GetString($buffer, 0, $read)
$client.Close()
$text
"Conectado a um servidor: $($text.Contains('hostname:'))"
```

Saída real do terminal 2 (2026-12-23; a linha `version` é texto inventado pelo dublê):

```text
hostname: Servidor de teste
version : 2.2.4.3

Conectado a um servidor: True
```

O terminal 1 mostra `Recebido: status`. Agora rode só o terminal 2, sem o dublê: a primeira linha falha com "conexão recusada". É o caso da `SocketException`, que o `StateAsync` transforma em `Offline`.

Este roteiro é de 2026-12-23 e reproduz só a **primeira metade** da pergunta (`status` → `hostname:`). Para ver a segunda, troque no terminal 2 `"status`n"` por `"status`ngetpos`n"` e, no terminal 1, acrescente à resposta uma linha `setpos 0.000000 0.000000 0.000000;setang 0.000000 0.000000 0.000000` (o programa leria `Loading`) ou `setpos 10715.875000 7907.875000 -480.500000;setang 0.000000 160.499268 0.000000` (leria `Playing`). São os mesmos textos que os testes de [`GameClientTests.cs`](../../tests/L4D2MatchStream.Tests/Game/GameClientTests.cs) usam. Essa variação não foi rodada nesta data.

**2. Com o jogo de verdade.** Abra o Left 4 Dead 2 no seu computador com as opções de inicialização `-console -netconport 27999` e rode o terminal 2. No menu, o resultado esperado é `False`; dentro de um servidor, `True`. O controle do jogo pela porta de console foi testado no Windows durante o desenvolvimento (tabela "What was verified" do [README](../../README.md)); este roteiro em PowerShell não foi repetido com o jogo aberto nesta data.

**3. Veja o dublê usado no teste do contêiner.** [`tests/container/stand-in-game.py`](../../tests/container/stand-in-game.py) é um "jogo" de 28 linhas que fala este mesmo protocolo: abre uma janela (`glxgears`), escuta na porta recebida, responde `hostname: stand-in` ao `status`, responde `setpos 100.000000 200.000000 300.000000;setang 0.000000 90.000000 0.000000` ao `getpos` e termina ao receber `quit`. É a menor implementação possível do que o `GameClient` espera de um jogo.

A resposta ao `getpos` entrou em 2026-12-24, junto com a detecção de carregamento. Sem ela, o `StateAsync` veria o dublê sempre como `Loading` (há `hostname:`, não há `setpos`), e o teste do contêiner nunca entraria no ar. Com ela, o dublê é `Playing` desde a primeira conferência: ele não imita a tela de carregamento. Na execução de 2026-12-24, a transmissão e a captura começaram 15 s depois de o dublê ser iniciado.

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Um **cliente real** do jogo, e não o SourceTV | Está na ficha do projeto: o SourceTV do L4D2 é limitado, e a visão de espectador de um cliente real (com o HUD de espectador do ZoneMod) é a que a comunidade conhece. Daí a necessidade de controlar um jogo de verdade |
| Falar com o jogo pela **console de rede** | O jogo já oferece a porta; basta um argumento. O programa não precisa simular teclado nem mouse numa tela virtual |
| Executável, argumentos e nome do processo **na configuração** | A mesma classe controla o jogo no contêiner (`stream-game` / `hl2_linux`), um dublê no teste (`python3` / `glxgears`) e o jogo no Windows durante o desenvolvimento. Nenhum caminho está fixo no código |
| Achar o jogo pelo **nome do processo** | Funciona mesmo quando o que se inicia é um script que passa a vez a outros programas |
| Uma conexão TCP por chamada | Não há estado de conexão para manter em sincronia com um jogo que pode fechar e reabrir |
| Escutar por tempo fixo | O protocolo não marca o fim da resposta. O preço são 2 s por verificação |
| Três estados (`GameState`) em vez de um `bool` | "No servidor" e "pronto para mostrar" são momentos diferentes, separados por cerca de 20 s. Com um `bool` a live começava na tela de carregamento e ficava preta |
| `getpos` para saber se o mapa carregou | Uma linha de formato fixo, que não depende do nome da conta no servidor |
| Tirar as variáveis `Stream__*` do ambiente do jogo | O jogo entra em servidores de terceiros; não há motivo para ele carregar a chave de transmissão, que dá acesso ao plano do servidor e, por meio do site, ao canal do YouTube |
| `quit` e depois `Kill` | Saída limpa quando possível, garantia de que nada sobra quando não |

A ficha de fatos não registra alternativas avaliadas para a forma de conversar com o jogo.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O executável não existir? | `Process.Start` lança uma exceção. No começo da sessão ela acontece antes de o diretor mudar de estado; o `StreamWorker` registra o erro e a tentativa se repete a cada segundo (leitura do código, não testado) |
| O script `stream-game` existir, mas o jogo não estiver instalado? | O script termina com erro (`The game is not installed in ...`), mas `Process.Start` deu certo. O programa não percebe na hora: `StateAsync` devolve `Offline` até estourar o `StartTimeout` (3 min), e o diretor tenta de novo |
| O jogo demorar para abrir a porta de console? | Cada verificação nesse intervalo dá `SocketException` → `Offline`, sem log. É o caso normal dos primeiros segundos |
| O mapa demorar muito para carregar? | `StateAsync` devolve `Loading` a cada verificação. Em `Starting`, o diretor espera até o `StartTimeout` (3 min contados da abertura do jogo; ou, desde 2026-12-25, da última verificação que o encontrou jogando, quando ele já tinha entrado e a transmissão ainda não foi criada: [página 07](07-diretor-da-sessao.md#starting-o-jogo-está-entrando)); se passar disso, fecha o jogo e começa de novo. Em `Live` (troca de mapa), só espera: não manda `connect` |
| Outro programa estiver usando a porta 27999? | A conexão é aceita por esse outro programa, que provavelmente não responde `hostname:` → `Offline` para sempre. Troque `Stream:Game:ConsolePort`; o `{consolePort}` nos argumentos acompanha |
| O jogo estiver num servidor e alguém escrever `hostname:` no chat? | Não muda nada: o jogo já está num servidor. O caso inverso (texto com `hostname:` aparecendo no console com o jogo **fora** de um servidor) daria um falso `Loading`; não foi observado |
| O endereço que veio do site tiver um `;` ou uma quebra de linha? | Ele nunca chega aqui: `HasAddress()` o recusa e o diretor trata o servidor como "sem endereço" ([Hub e detecção](02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta)) |
| A conexão cair **durante a escrita** do comando? | `WriteAsync` lança `IOException`, que não é tratada em `ConsoleAsync` (só a leitura tem `catch`) nem em `StateAsync`. A exceção sobe até o `StreamWorker`, que registra o erro; a verificação seguinte acontece no próximo `CheckInterval` (leitura do código, não testado) |
| Os `ConnectedCommands` forem enviados e a porta falhar? | Sai o aviso `The console of the game did not take the commands`. O diretor considera os comandos enviados e os manda de novo na verificação seguinte em que o jogo estiver em `Playing` (desde 2026-12-24, 15 s depois) |
| A lista de `ConnectedCommands` estiver vazia? | É enviada uma linha em branco. Sem efeito |
| O `quit` funcionar em 1 segundo? | O laço de espera sai na primeira ou segunda olhada, o `foreach` não encontra nada para matar, e o log diz `The game was closed.` |
| O programa parar (`docker stop`) durante a espera do `quit`? | O `Task.Delay` daquele passo é cancelado e a exceção sobe sem matar o processo. Em seguida o desligamento chama `StreamDirector.StopAsync`, que, se havia sessão em andamento, chama `GameClient.StopAsync` de novo: `quit`, espera e `Kill`. Dentro do contêiner, de todo modo, o jogo morre junto com o contêiner |

## Testes do módulo

A maior parte do `GameClient` é feita de `Process` e `TcpClient`, e um teste unitário disso seria um teste do sistema operacional. A exceção é a **leitura do estado**, que é só texto que entra e enum que sai. Desde 2026-12-24 ela tem quatro testes, em [`Game/GameClientTests.cs`](../../tests/L4D2MatchStream.Tests/Game/GameClientTests.cs):

| Teste | O console de mentira responde | Resultado esperado |
|---|---|---|
| `AGameWithNoConsoleIsOffline` | Nada: a porta foi fechada antes da chamada | `Offline` |
| `AGameThatIsNotOnAServerIsOffline` | `Not connected to server.` e a posição zero | `Offline` |
| `AGameOnTheServerWithNoPositionYetIsLoading` | `hostname: Competitive 1` e a posição zero | `Loading` |
| `AGameOnTheServerWithAPositionIsPlaying` | `hostname: Competitive 1` e `setpos 10715.875000 7907.875000 -480.500000;...` | `Playing` |

O console de mentira é o [`Fakes/FakeGameConsole.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeGameConsole.cs): um `TcpListener` numa **porta livre escolhida pelo sistema** (`new TcpListener(IPAddress.Loopback, 0)`), que aceita uma conexão, lê o que chegar e escreve a resposta combinada. O teste cria um `GameClient` de verdade com `ConsolePort` apontando para essa porta. Cada um desses testes leva os 2 s de `ConsoleStatusListen`, porque o console de mentira mantém a conexão aberta (o primeiro é imediato).

O resto:

| Onde | O que exercita |
|---|---|
| [`Fakes/FakeGameClient.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeGameClient.cs) | Não testa o `GameClient`: **substitui** o `GameClient` nos testes do diretor. Guarda os endereços e os vídeos de `Start`, os comandos de `SendAsync` e quantas vezes fechou. `StateAsync` devolve `Offline` quando `IsRunning` ou `IsConnected` é falso; senão, `Loading` se `IsLoading` for verdadeiro e `Playing` se não |
| Teste do contêiner ([`tests/container/`](../../tests/container/)) | O `GameClient` de verdade contra o dublê `stand-in-game.py`: `Start` com `{consolePort}`, `status` → `hostname:`, `getpos` → `setpos`, `quit`, procura por nome (`glxgears`). Rodado em 2026-12-23, antes da detecção de carregamento, e em 2026-12-24, com ela, até o começo da captura |
| Desenvolvimento no Windows | "Game controlled through the console port: Tested on Windows" (README) |
| Teste ponta a ponta na máquina real | O `GameClient` contra o jogo de verdade dentro do contêiner: abriu, entrou num servidor em ZoneMod, recebeu os `ConnectedCommands`, foi fechado no fim. Na segunda rodada (2026-12-24), o primeiro quadro capturado já era o jogo, sem tela de carregamento e sem console ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |

Os comportamentos do diretor que **dependem** do cliente do jogo (abrir de novo um jogo que não entra, esperar o mapa carregar, mandar `connect`, reenviar os comandos) têm teste, com o dublê:

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests&Name~Game"
```

São os testes de `StreamDirectorTests` com `Game` no nome (`AGameThatNeverJoinsIsStartedAgain`, `AGameThatLoadsAnotherMapIsNotToldToJoinAgain`, `AGameThatClosedIsStartedAgain`...).

## ✅ Autoavaliação

1. O programa inicia `stream-game`, mas procura por `hl2_linux`. Por quê?
   <details><summary>Resposta</summary>Porque o que ele inicia é um script, que passa a vez a outros programas até chegar ao executável do jogo. O processo que interessa vigiar e fechar é o do jogo, e ele é encontrado pelo nome (<code>Stream:Game:ProcessName</code>).</details>
2. Quanto tempo leva uma chamada de `StateAsync` quando o jogo está aberto? E quando está fechado?
   <details><summary>Resposta</summary>Aberto: 2 segundos (<code>ConsoleStatusListen</code>), porque não há marca de fim de resposta e o método escuta o tempo todo. Fechado: é imediato, a conexão é recusada (<code>SocketException</code> → <code>Offline</code>).</details>
3. O que exatamente o programa procura na resposta do `status` e do `getpos`?
   <details><summary>Resposta</summary>Três textos, em qualquer lugar da resposta: <code>hostname:</code> (sem ele, <code>Offline</code>), <code>setpos </code> (há uma posição) e <code>setpos 0.000000 0.000000 0.000000</code> (a posição é a origem). Com <code>hostname:</code> e uma posição diferente de zero, <code>Playing</code>; com <code>hostname:</code> e sem isso, <code>Loading</code>. Não interpreta mais nada.</details>
4. Em que ordem o `StopAsync` age, e por que não mata o processo direto?
   <details><summary>Resposta</summary>Confere se há processo; envia <code>quit</code>; espera até 10 s olhando a cada 500 ms; mata o que sobrou (com os filhos). Pedir primeiro deixa o jogo sair do jeito normal; matar depois garante que nada fique aberto.</details>
5. Os argumentos têm `{address}`, `{consolePort}`, `{width}` e `{height}`. Onde são trocados, e por que usar `ArgumentList` em vez de montar um texto único?
   <details><summary>Resposta</summary>Em <code>GameClient.Start</code>, argumento por argumento (os dois do vídeo, por <code>VideoFormat.Fill</code>). Com <code>ArgumentList</code>, cada item é entregue ao processo como um argumento inteiro: não há regra de aspas ou espaços para errar.</details>
6. Por que os `ConnectedCommands` são mandados de novo depois de uma reconexão?
   <details><summary>Resposta</summary>Porque ao entrar de novo no servidor o jogo mostra outra vez o painel de boas-vindas (e o que mais aparecer na entrada). Os comandos limpam a tela a cada entrada. Quem decide quando reenviar é o diretor: desde 2026-12-24, em toda verificação em que o jogo está em <code>Playing</code>, e não só quando ele chega a esse estado, porque o servidor pode abrir o painel depois da chegada.</details>
7. Por cerca de 20 segundos o `status` já responde `hostname:` e o jogo ainda não está pronto. O que se vê na tela nesse intervalo, e o que acontecia quando o programa enviava `gameui_hide` ali?
   <details><summary>Resposta</summary>A tela de carregamento. O <code>gameui_hide</code> escondia a tela de carregamento e a visão do jogo ficava preta pelo resto da sessão. Por isso o <code>StateAsync</code> devolve <code>Loading</code> nesse intervalo (o <code>getpos</code> dá a posição zero) e o diretor só envia os comandos e entra no ar em <code>Playing</code>.</details>
8. Por que o jogo é iniciado sem as variáveis `Stream__*`?
   <details><summary>Resposta</summary>Porque um processo filho herda o ambiente de quem o inicia, e entre essas variáveis está a chave de transmissão (<code>Stream__Hub__Key</code>), com a qual se pede ao site um token de acesso ao canal. O jogo entra em servidores de outras pessoas; ele não precisa desse segredo e não deve carregá-lo. (Antes de 2026-12-24 eram o client secret e o refresh token do canal.)</details>
