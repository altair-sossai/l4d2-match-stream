# Cliente do jogo

[← Hub e detecção de partida](02-hub-e-deteccao-de-partida.md) · [Início](../README.md) · Próximo: [Captura →](04-captura.md)

Arquivos: [`Game/GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) · [`Game/IGameClient.cs`](../../src/L4D2MatchStream/Game/IGameClient.cs) · [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o `GameClient` é o "controle remoto" do jogo: inicia o processo com o endereço do servidor, descobre se o jogo já entrou perguntando `status` por uma porta TCP local, envia comandos de console por essa mesma porta e, na hora de fechar, pede `quit` com educação antes de matar o processo.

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
    void Start(string address);
    Task<bool> IsConnectedAsync(CancellationToken cancellationToken);
    Task SendAsync(IReadOnlyList<string> commands, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}
```

| Membro | Pergunta ou ordem | Quem chama (no `StreamDirector`) |
|---|---|---|
| `IsRunning` | "O processo do jogo existe?" | `LiveAsync` e `RejoinAsync` |
| `Start(address)` | "Abra o jogo e entre neste servidor" | `IdleAsync` (começo da sessão) e `RejoinAsync` (o jogo fechou no meio) |
| `IsConnectedAsync` | "O jogo está **dentro** de um servidor?" | `StartingAsync` e `LiveAsync`, a cada `CheckInterval` |
| `SendAsync(commands)` | "Execute estes comandos de console" | `LiveAsync` (os `ConnectedCommands`) e `RejoinAsync` (`connect <endereço>`) |
| `StopAsync` | "Feche o jogo" | `IdleAsync` (antes de abrir), `StartingAsync`, `LiveAsync` (fim da partida) e `StopAsync` (parada do programa) |

Nos testes do diretor, quem está atrás dessa interface é o `FakeGameClient`. A classe de verdade só roda com um jogo de verdade (ou com o dublê do teste do contêiner).

## Os tempos de `AppConsts.Game`

```csharp
public const string AddressPlaceholder = "{address}";
public const string ConsolePortPlaceholder = "{consolePort}";
public const string StatusCommand = "status";
public const string ConnectCommand = "connect ";
public const string QuitCommand = "quit";
public const string ConnectedMarker = "hostname:";
public const char ConsoleLineBreak = '\n';
public const int ConsoleBufferSize = 65536;

public static readonly TimeSpan ConsoleStatusListen = TimeSpan.FromSeconds(2);
public static readonly TimeSpan ConsoleCommandListen = TimeSpan.FromMilliseconds(500);
public static readonly TimeSpan GameQuitTimeout = TimeSpan.FromSeconds(10);
public static readonly TimeSpan ProcessPollInterval = TimeSpan.FromMilliseconds(500);
```

| Constante | Valor | Efeito |
|---|---|---|
| `ConsoleStatusListen` | 2 s | Tempo ouvindo a resposta do `status` |
| `ConsoleCommandListen` | 500 ms | Tempo ouvindo depois de enviar comandos que não precisam de resposta |
| `GameQuitTimeout` | 10 s | Quanto o jogo tem para sair sozinho depois do `quit` |
| `ProcessPollInterval` | 500 ms | Intervalo entre duas olhadas "o processo ainda existe?" durante essa espera |
| `ConsoleBufferSize` | 65.536 bytes | Tamanho do bloco de leitura da resposta |
| `ConsoleLineBreak` | `\n` | Fim de cada comando |

Os três tempos que você **configura** (`StartTimeout`, `CheckInterval`, `JoinTimeout`) não são usados aqui. São do diretor, que decide **quando** chamar o `GameClient` ([página 07](07-diretor-da-sessao.md)).

## Iniciar o processo: `Start`

```csharp
public void Start(string address)
{
    var start = new ProcessStartInfo
    {
        FileName = settings.Executable,                 // (1)
        WorkingDirectory = settings.WorkingDirectory,
        UseShellExecute = false                         // (2)
    };

    var consolePort = settings.ConsolePort.ToString(CultureInfo.InvariantCulture);

    foreach (var argument in settings.Arguments)        // (3)
    {
        var withAddress = argument.Replace(AppConsts.AddressPlaceholder, address);
        var withPort = withAddress.Replace(AppConsts.ConsolePortPlaceholder, consolePort);

        start.ArgumentList.Add(withPort);               // (4)
    }

    using var process = Process.Start(start);           // (5)

    logger.LogInformation("The game was started to join {Address}.", address);
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `FileName = settings.Executable` | O que executar | Na imagem é `stream-game`, um script, não o jogo em si ([Imagem e scripts](08-imagem-e-scripts.md)) |
| 2 | `UseShellExecute = false` | Inicia o processo direto, sem passar por um shell | É o que permite usar `ArgumentList` |
| 3 | `foreach (var argument in settings.Arguments)` | Percorre os argumentos configurados | Cada argumento passa pelas duas trocas, mesmo que não tenha placeholder |
| 4 | `start.ArgumentList.Add(withPort)` | Um item da lista = um argumento do processo | Não há texto único a ser "quebrado" por espaços ou aspas. Um endereço estranho não vira dois argumentos |
| 5 | `using var process = Process.Start(start)` | Inicia e **solta** o objeto | O `using` descarta o `Process` ao sair do método. Isso não fecha o jogo: só libera o "cabo" que o .NET tinha para ele |

### Os argumentos, com os valores da imagem

Com o endereço fictício `203.0.113.10:27015` e a porta padrão, os argumentos de [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) viram:

```text
stream-game -novid -console -netconport 27999 -windowed -noborder -w 1280 -h 720
            +rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033
            +connect 203.0.113.10:27015
```

| Argumento | Para quê |
|---|---|
| `-novid` | Pula o vídeo de abertura |
| `-console` | Habilita o console do jogo |
| `-netconport 27999` | Abre a **console de rede** nessa porta TCP. É por ela que o programa conversa com o jogo |
| `-windowed -noborder -w 1280 -h 720` | Janela sem borda, do tamanho exato da tela virtual |
| `+rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033` | Configurações de rede do cliente. Com as do padrão do jogo (lerp de 100 ms), o ZoneMod avisava que o cliente seria movido para espectador por lerp; estas resolveram |
| `+connect 203.0.113.10:27015` | Entra no servidor assim que o jogo abre |

Os que começam com `-` são opções de inicialização; os que começam com `+` são comandos de console executados na abertura.

### Por que o programa não guarda o processo que iniciou

Repare na linha (5): o `Process` é descartado na hora. O programa **nunca** pergunta "o processo que eu iniciei ainda vive?". Ele pergunta "existe algum processo chamado `hl2_linux`?":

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
    P->>J: "status\n"
    Note over P: escuta por 2 s
    J-->>P: "hostname: ...\nversion : ...\n..."
    Note over P: tempo esgotado
    P->>J: fecha a conexão
    Note over P: a resposta contém "hostname:"? → conectado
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

Como não existe marca de "fim da resposta", o método **sempre** escuta o tempo todo quando o jogo mantém a conexão aberta. Uma verificação de `status` custa 2 segundos, e durante esses 2 segundos o passo do diretor fica parado.

## "O jogo entrou?": `IsConnectedAsync` e o marcador `hostname:`

```csharp
public async Task<bool> IsConnectedAsync(CancellationToken cancellationToken)
{
    try
    {
        var output = await ConsoleAsync([AppConsts.StatusCommand], AppConsts.ConsoleStatusListen, cancellationToken);

        return output.Contains(AppConsts.ConnectedMarker);
    }
    catch (SocketException)
    {
        return false;
    }
}
```

`status` é um comando de console do jogo. Quando o cliente está num servidor, a resposta traz uma linha `hostname:` com o nome do servidor. O programa não interpreta a resposta: só procura esse pedaço de texto.

### Tabela de decisão

| Situação do jogo | O que acontece na conversa | Resultado | Quanto demora |
|---|---|---|---|
| Fechado, ou ainda abrindo (a porta não existe) | `ConnectAsync` lança `SocketException` | `false` | Imediato |
| Aberto, mas fora de um servidor (menu, carregando, conectando) | A resposta chega sem `hostname:` | `false` | 2 s |
| Dentro de um servidor | A resposta traz `hostname:` | `true` | 2 s |
| O programa está parando | O cancelamento sobe | — | — |

Três observações sobre o que `true` **não** garante:

- **Não diz em qual servidor.** O código não compara o `hostname:` com o servidor esperado. Na prática o jogo só recebe um endereço (o do `+connect`), então não há outro servidor em que ele pudesse estar.
- **Não diz que a imagem está boa.** O jogo pode estar no servidor com um painel cobrindo a tela. Para isso existem os `ConnectedCommands`.
- **Não diz em que time.** Manter a conta nos espectadores é trabalho do plugin ([Plugin stream camera](09-plugin-stream-camera.md)).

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
| Os `ConnectedCommands` | Cada vez que o diretor vê o jogo **entrar** no servidor (na primeira vez e depois de cada reconexão) | Limpar a tela |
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

O terminal 1 mostra `Recebido: status`. Agora rode só o terminal 2, sem o dublê: a primeira linha falha com "conexão recusada". É o caso da `SocketException`, que o `IsConnectedAsync` transforma em `false`.

**2. Com o jogo de verdade.** Abra o Left 4 Dead 2 no seu computador com as opções de inicialização `-console -netconport 27999` e rode o terminal 2. No menu, o resultado esperado é `False`; dentro de um servidor, `True`. O controle do jogo pela porta de console foi testado no Windows durante o desenvolvimento (tabela "What was verified" do [README](../../README.md)); este roteiro em PowerShell não foi repetido com o jogo aberto nesta data.

**3. Veja o dublê usado no teste do contêiner.** [`tests/container/stand-in-game.py`](../../tests/container/stand-in-game.py) é um "jogo" de 25 linhas que fala este mesmo protocolo: abre uma janela (`glxgears`), escuta na porta recebida, responde `hostname: stand-in` ao `status` e termina ao receber `quit`. É a menor implementação possível do que o `GameClient` espera de um jogo.

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| Um **cliente real** do jogo, e não o SourceTV | Está na ficha do projeto: o SourceTV do L4D2 é limitado, e a visão de espectador de um cliente real (com o HUD de espectador do ZoneMod) é a que a comunidade conhece. Daí a necessidade de controlar um jogo de verdade |
| Falar com o jogo pela **console de rede** | O jogo já oferece a porta; basta um argumento. O programa não precisa simular teclado nem mouse numa tela virtual |
| Executável, argumentos e nome do processo **na configuração** | A mesma classe controla o jogo no contêiner (`stream-game` / `hl2_linux`), um dublê no teste (`python3` / `glxgears`) e o jogo no Windows durante o desenvolvimento. Nenhum caminho está fixo no código |
| Achar o jogo pelo **nome do processo** | Funciona mesmo quando o que se inicia é um script que passa a vez a outros programas |
| Uma conexão TCP por chamada | Não há estado de conexão para manter em sincronia com um jogo que pode fechar e reabrir |
| Escutar por tempo fixo | O protocolo não marca o fim da resposta. O preço são 2 s por verificação |
| `quit` e depois `Kill` | Saída limpa quando possível, garantia de que nada sobra quando não |

A ficha de fatos não registra alternativas avaliadas para a forma de conversar com o jogo.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O executável não existir? | `Process.Start` lança uma exceção. No começo da sessão ela acontece antes de o diretor mudar de estado; o `StreamWorker` registra o erro e a tentativa se repete a cada segundo (leitura do código, não testado) |
| O script `stream-game` existir, mas o jogo não estiver instalado? | O script termina com erro (`The game is not installed in ...`), mas `Process.Start` deu certo. O programa não percebe na hora: `IsConnectedAsync` devolve `false` até estourar o `StartTimeout` (3 min), e o diretor tenta de novo |
| O jogo demorar para abrir a porta de console? | Cada verificação nesse intervalo dá `SocketException` → `false`, sem log. É o caso normal dos primeiros segundos |
| Outro programa estiver usando a porta 27999? | A conexão é aceita por esse outro programa, que provavelmente não responde `hostname:` → `false` para sempre. Troque `Stream:Game:ConsolePort`; o `{consolePort}` nos argumentos acompanha |
| O jogo estiver num servidor e alguém escrever `hostname:` no chat? | Não muda nada: o resultado já seria `true`. O caso inverso (texto com `hostname:` aparecendo no console com o jogo **fora** de um servidor) daria um falso `true`; não foi observado |
| A conexão cair **durante a escrita** do comando? | `WriteAsync` lança `IOException`, que não é tratada em `ConsoleAsync` (só a leitura tem `catch`) nem em `IsConnectedAsync`. A exceção sobe até o `StreamWorker`, que registra o erro; a verificação seguinte acontece no próximo `CheckInterval` (leitura do código, não testado) |
| Os `ConnectedCommands` forem enviados e a porta falhar? | Sai o aviso `The console of the game did not take the commands`. O diretor considera os comandos enviados e só os manda de novo depois de uma reconexão |
| A lista de `ConnectedCommands` estiver vazia? | É enviada uma linha em branco. Sem efeito |
| O `quit` funcionar em 1 segundo? | O laço de espera sai na primeira ou segunda olhada, o `foreach` não encontra nada para matar, e o log diz `The game was closed.` |
| O programa parar (`docker stop`) durante a espera do `quit`? | O `Task.Delay` daquele passo é cancelado e a exceção sobe sem matar o processo. Em seguida o desligamento chama `StreamDirector.StopAsync`, que, se havia sessão em andamento, chama `GameClient.StopAsync` de novo: `quit`, espera e `Kill`. Dentro do contêiner, de todo modo, o jogo morre junto com o contêiner |

## Testes do módulo

O `GameClient` **não tem teste unitário**. Ele é feito de `Process` e `TcpClient`: um teste unitário dele seria um teste do sistema operacional. O que existe:

| Onde | O que exercita |
|---|---|
| [`Fakes/FakeGameClient.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeGameClient.cs) | Não testa o `GameClient`: **substitui** o `GameClient` nos 19 testes do diretor. Guarda os endereços de `Start`, os comandos de `SendAsync` e quantas vezes fechou. `IsConnectedAsync` devolve `IsRunning && IsConnected` |
| Teste do contêiner ([`tests/container/`](../../tests/container/)) | O `GameClient` de verdade contra o dublê `stand-in-game.py`: `Start` com `{consolePort}`, `status` → `hostname:`, `quit`, procura por nome (`glxgears`) |
| Desenvolvimento no Windows | "Game controlled through the console port: Tested on Windows" (README) |
| Teste ponta a ponta na máquina real | O `GameClient` contra o jogo de verdade dentro do contêiner: abriu, entrou num servidor em ZoneMod, recebeu os `ConnectedCommands`, foi fechado no fim ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |

Os comportamentos do diretor que **dependem** do cliente do jogo (abrir de novo um jogo que não entra, mandar `connect`, reenviar os comandos) têm teste, com o dublê:

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests&Name~Game"
```

Saída real (2026-12-23): 11 testes, todos com `Game` no nome (`AGameThatNeverJoinsIsStartedAgain`, `AGameThatClosedIsStartedAgain`...).

## ✅ Autoavaliação

1. O programa inicia `stream-game`, mas procura por `hl2_linux`. Por quê?
   <details><summary>Resposta</summary>Porque o que ele inicia é um script, que passa a vez a outros programas até chegar ao executável do jogo. O processo que interessa vigiar e fechar é o do jogo, e ele é encontrado pelo nome (<code>Stream:Game:ProcessName</code>).</details>
2. Quanto tempo leva uma chamada de `IsConnectedAsync` quando o jogo está aberto? E quando está fechado?
   <details><summary>Resposta</summary>Aberto: 2 segundos (<code>ConsoleStatusListen</code>), porque não há marca de fim de resposta e o método escuta o tempo todo. Fechado: é imediato, a conexão é recusada (<code>SocketException</code> → <code>false</code>).</details>
3. O que exatamente o programa procura na resposta do `status`?
   <details><summary>Resposta</summary>O texto <code>hostname:</code> (<code>AppConsts.ConnectedMarker</code>), em qualquer lugar da resposta. Não interpreta mais nada.</details>
4. Em que ordem o `StopAsync` age, e por que não mata o processo direto?
   <details><summary>Resposta</summary>Confere se há processo; envia <code>quit</code>; espera até 10 s olhando a cada 500 ms; mata o que sobrou (com os filhos). Pedir primeiro deixa o jogo sair do jeito normal; matar depois garante que nada fique aberto.</details>
5. Os argumentos têm `{address}` e `{consolePort}`. Onde são trocados, e por que usar `ArgumentList` em vez de montar um texto único?
   <details><summary>Resposta</summary>Em <code>GameClient.Start</code>, argumento por argumento. Com <code>ArgumentList</code>, cada item é entregue ao processo como um argumento inteiro: não há regra de aspas ou espaços para errar.</details>
6. Por que os `ConnectedCommands` são mandados de novo depois de uma reconexão?
   <details><summary>Resposta</summary>Porque ao entrar de novo no servidor o jogo mostra outra vez o painel de boas-vindas (e o que mais aparecer na entrada). Os comandos limpam a tela a cada entrada. Quem decide quando reenviar é o diretor.</details>
