# Atraso e publicação

[← Captura](04-captura.md) · [Início](../README.md) · Próximo: [Transmissões: YouTube e RTMP →](06-transmissoes-youtube-e-rtmp.md)

Arquivos: [`Publishing/SegmentQueue.cs`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs) · [`Publishing/DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) · [`Publishing/Segment.cs`](../../src/L4D2MatchStream/Publishing/Segment.cs) · [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** cada segmento gravado fica parado na pasta de buffer até completar **um minuto de idade** (ou o atraso que o site definiu para o servidor, de 1 a 15 minutos); só então um segundo `ffmpeg`, que recebe os segmentos pela entrada padrão, o envia por RTMP, sem recodificar nada.

## Para que serve

Este é o coração do requisito mais duro do projeto: **a transmissão chega ao público com pelo menos 1 minuto de atraso**. Sem isso, quem joga poderia abrir a live e ver onde está o outro time (*ghosting*).

O atraso não é um parâmetro passado a alguém. Ele é uma **fila**: o vídeo entra por um lado na hora em que é gravado e só sai pelo outro um minuto depois.

```mermaid
flowchart LR
    C["ffmpeg da captura"] -->|"escreve .ts"| D[("pasta de buffer")]
    D -->|"lista a pasta"| Q["SegmentQueue<br/>(quem já pode sair?)"]
    Q -->|"segmento com 1 min de idade"| P["DelayedPublisher"]
    P -->|"bytes pela entrada padrão"| F["ffmpeg publicador<br/>(-c copy)"]
    F -->|RTMP| Y(("YouTube<br/>ou servidor RTMP"))
```

Duas classes dividem o trabalho, com a mesma separação do resto do projeto:

| Classe | Responde a | Toca o mundo externo? | Tem teste unitário? |
|---|---|---|---|
| `SegmentQueue` | "**Quando** cada segmento pode sair?" | Não (lógica pura) | Sim, 6 |
| `DelayedPublisher` | "**Como** o segmento sai?" | Sim (arquivos e um processo) | Um, desde 2026-12-24 (o publicador sobrevive a um segmento que não pode ser enviado) |

> 💡 **Analogia.** Um arquivista recebe fitas de 2 segundos numa prateleira. Em cada fita que chega ele carimba a hora. Só leva ao ar as fitas cujo carimbo tem um minuto ou mais, sempre a mais antiga primeiro. A analogia deixa de valer num ponto importante: o carimbo não é a hora em que a fita foi **gravada**, e sim a hora em que o arquivista **percebeu** que ela estava completa. Isso sempre acontece um pouco depois. O erro é sempre para o lado seguro: o atraso real nunca fica menor que o configurado.

## Tipos

```csharp
public class Segment                                   // Publishing/Segment.cs
{
    public required string Path { get; init; }
    public required DateTimeOffset CompletedAt { get; init; }

    public string Run()
    {
        var name = System.IO.Path.GetFileName(Path);

        return name[..AppConsts.RunDigits];            // os 4 primeiros caracteres: "0001"
    }
}

public interface IStreamPublisher                      // Publishing/IStreamPublisher.cs
{
    bool IsDrained { get; }
    void Start(string ingestUrl, TimeSpan delay);
    void Complete();
    Task StopAsync(CancellationToken cancellationToken);
}
```

Um `Segment` é só isto: **um caminho de arquivo e um carimbo de hora**. O vídeo em si nunca entra na fila; fica no disco.

| Membro de `IStreamPublisher` | Significado | Quem chama (no `StreamDirector`) |
|---|---|---|
| `Start(ingestUrl, delay)` | "Comece a publicar neste endereço, segurando cada segmento por este tempo" | `GoLiveAsync` |
| `Complete()` | "A captura terminou; não virão mais arquivos" | `StartDrainingAsync` (chamado por `LiveAsync` quando a partida acaba) |
| `IsDrained` | "Tudo o que foi capturado já foi enviado?" | `DrainingAsync`, a cada passo |
| `StopAsync` | "Pare e feche o envio" | O `StopAsync` do diretor, que desde 2026-12-24 é o caminho único de parada (quem o chama: `DrainingAsync`, quando a fila esvaziou ou o prazo venceu, as duas desistências de `StartingAsync` e a parada do programa), e `GoLiveAsync`, logo antes de iniciar o publicador (para não deixar um publicador ligado depois de uma entrada no ar que falhou no meio) |

O atraso é um **parâmetro do `Start`**, e não uma leitura da configuração. Até 2026-12-23 o publicador recebia o `BroadcastSettings` e lia `Delay` dele. Agora quem decide o atraso é o diretor, uma vez por transmissão: o valor que vem no **plano de transmissão** lido do site, sempre preso entre 1 e 15 minutos ([Diretor da sessão](07-diretor-da-sessao.md#de-onde-vem-o-atraso)). Desde 2026-12-24 não há mais reserva no `.env`: `Stream:Broadcast:Delay` foi apagado, e quem não define um atraso no site recebe o padrão dele, 60 s. O publicador só obedece.

## `SegmentQueue`: quando cada segmento pode sair

Arquivo: [`Publishing/SegmentQueue.cs`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs)

```csharp
public class SegmentQueue(TimeSpan delay)
{
    private readonly Queue<Segment> segments = new();

    private string lastPath = string.Empty;

    public bool IsEmpty => segments.Count == 0;

    public void Accept(IReadOnlyList<string> files, bool finished, DateTimeOffset now)
    {
        var completed = finished ? files.Count : files.Count - 1;      // (1)

        for (var index = 0; index < completed; index++)
        {
            var path = files[index];

            if (string.CompareOrdinal(path, lastPath) <= 0)            // (2)
                continue;

            var segment = new Segment
            {
                Path = path,
                CompletedAt = now                                      // (3)
            };

            segments.Enqueue(segment);
            lastPath = path;
        }
    }

    public bool HasDue(DateTimeOffset now)
    {
        return segments.TryPeek(out var segment) && segment.CompletedAt + delay <= now;   // (4)
    }

    public bool TryTakeDue(DateTimeOffset now, [NotNullWhen(true)] out Segment? segment)
    {
        segment = null;

        return HasDue(now) && segments.TryDequeue(out segment);        // (5)
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `completed = finished ? files.Count : files.Count - 1` | Quantos arquivos da lista estão **completos** | Enquanto a captura roda, o arquivo mais novo é o que o `ffmpeg` está escrevendo: fica de fora. Quando a captura terminou (`finished`), todos estão completos |
| 2 | `CompareOrdinal(path, lastPath) <= 0` | Pula o que já foi aceito | A lista vem ordenada, e os nomes só crescem. Basta lembrar o **último** nome aceito para nunca aceitar o mesmo arquivo duas vezes |
| 3 | `CompletedAt = now` | **O carimbo.** A idade do segmento conta a partir daqui | Não é a data do arquivo no disco. É o instante em que a fila o viu completo pela primeira vez |
| 4 | `CompletedAt + delay <= now` | "O primeiro da fila já tem a idade?" | Só olha o **primeiro**. Como os carimbos nunca diminuem ao longo da fila, se o primeiro não venceu, nenhum outro venceu |
| 5 | `HasDue(now) && TryDequeue(...)` | Tira o primeiro, se já venceu | Um por chamada |

A classe recebe `now` por parâmetro e a lista de arquivos pronta. Não lê disco, não tem relógio. É por isso que os testes escrevem cenários inteiros com caminhos inventados (`/buffer/0001-000000.ts`) e horários escritos à mão.

### Como a idade é medida

Como a fila sabe que um arquivo está completo? Ela **não sabe pelo arquivo**. Ela deduz pela chegada do seguinte:

```text
Varredura 1:   [0001-000000.ts]                    → nenhum completo (o único é o mais novo)
Varredura 2:   [0001-000000.ts, 0001-000001.ts]    → 000000 está completo: carimba AGORA
Varredura 3:   [0001-000000.ts, 0001-000001.ts]    → nada novo (000000 já foi aceito)
Varredura 4:   [..., 0001-000002.ts]               → 000001 está completo: carimba AGORA
```

O carimbo é sempre **igual ou posterior** ao instante real em que o arquivo ficou pronto. Daí a garantia central desta página:

> O último quadro de um segmento foi gravado **antes** de o segmento ficar completo. O segmento ficou completo **antes** (ou no mesmo instante) do carimbo. O envio só começa em `carimbo + Delay`. Logo, **nenhum quadro sai com menos de `Delay` de idade.** Todos os desvios (varredura atrasada, vários arquivos aceitos de uma vez) empurram o carimbo para mais tarde, nunca para mais cedo.

### O atraso real é um pouco maior que o configurado

Siga o segmento que contém os segundos 0 a 2 da captura, com `Delay = 60 s`:

| Instante (s) | O que acontece |
|---|---|
| 0 | A captura começa a escrever `000000` |
| 2 | A captura começa `000001`. Agora `000000` está completo |
| 2 (e um pouquinho) | A fila vê os dois arquivos: aceita `000000`, carimbo ≈ 2 |
| 62 | `carimbo + 60` venceu: começa o envio de `000000` |
| 62 a 64 | O segmento é enviado no ritmo normal, ao longo de 2 s |

O quadro gravado no instante 0 sai no instante 62. O quadro gravado em 1,9 sai em 63,9. **Cada quadro sai cerca de 62 s depois de gravado**: `Delay` + a duração de um segmento. A isso se somam a folga da varredura e o caminho até o público.

No teste ponta a ponta, o relógio que aparecia no jogo estava **63 s** atrás da tela ao vivo, com `Delay` de 60 s. É exatamente o que a conta prevê.

### Diagrama de tempo

```mermaid
sequenceDiagram
    participant C as Captura (ffmpeg)
    participant D as Pasta de buffer
    participant P as DelayedPublisher + SegmentQueue
    participant R as RTMP

    Note over C,R: t = 0 s
    C->>D: cria 000000 (escrevendo)
    Note over C,R: t = 2 s
    C->>D: cria 000001 (000000 ficou completo)
    P->>D: lista a pasta
    Note over P: aceita 000000, carimbo = 2 s
    Note over C,R: t = 4 s
    C->>D: cria 000002
    Note over P: aceita 000001, carimbo = 4 s
    Note over C,R: ... a pasta chega a uns 30 arquivos ...
    Note over C,R: t = 62 s
    Note over P: 000000 venceu (2 + 60)
    P->>R: envia 000000 (leva 2 s) e apaga o arquivo
    Note over C,R: t = 64 s
    Note over P: 000001 venceu (4 + 60)
    P->>R: envia 000001 e apaga o arquivo
```

Depois do primeiro minuto o sistema entra em regime: a cada 2 s entra um arquivo novo por um lado e sai (e é apagado) um arquivo antigo pelo outro. A pasta fica com cerca de 30 arquivos.

## `DelayedPublisher`: como o segmento sai

Arquivo: [`Publishing/DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs)

### O estado da classe

```csharp
private SegmentQueue queue = new(TimeSpan.Zero);
private CancellationTokenSource? stopping;
private Task? publishing;
private Process? process;
private string run = string.Empty;
private string ingestUrl = string.Empty;
private volatile bool finished;
private volatile bool drained;
private volatile StreamOpening? opening;
private DateTimeOffset streamStartedAt;
private TimeSpan sentBefore;
private long sentInMicroseconds;

public bool IsDrained => drained;

public StreamOpening? Opening => opening;
```

| Campo | Guarda |
|---|---|
| `queue` | A fila desta transmissão (uma nova a cada `Start`, com o atraso recebido). A fila inicial, de atraso zero, nunca é usada: ninguém publica antes do `Start` |
| `publishing` + `stopping` | A **tarefa em segundo plano** que publica, e o meio de cancelá-la |
| `process` + `run` | O `ffmpeg` publicador aberto e a execução da captura que ele está recebendo |
| `ingestUrl` | Para onde enviar (veio do `IBroadcastService`) |
| `finished` | "A captura terminou" (ligado por `Complete()`) |
| `drained` | "Tudo foi enviado" (ligado pela tarefa) |
| `opening` | A última abertura do envio, para o anunciador dizer ao site onde o vídeo está |
| `streamStartedAt` + `sentBefore` | Quando o envio foi aberto pela primeira vez, e quanto vídeo os envios anteriores desta transmissão mandaram |
| `sentInMicroseconds` | Quanto vídeo o `ffmpeg` publicador de agora diz que já mandou |

`finished` e `drained` são `volatile` porque são escritos por um lado e lidos pelo outro: o diretor escreve `finished` e lê `drained`; a tarefa de publicação faz o contrário.

> ⚠️ **Atenção.** Esta é a **única** parte do programa que roda em paralelo com o laço de 1 segundo. O diretor não envia vídeo: ele só liga a tarefa (`Start`), avisa que a captura acabou (`Complete`), pergunta se esvaziou (`IsDrained`) e a desliga (`StopAsync`).

### `Start`, `Complete` e `StopAsync`

```csharp
public void Start(string url, TimeSpan delay)
{
    directory.Clear();                                         // (1)

    ingestUrl = url;
    finished = false;
    drained = false;
    queue = new SegmentQueue(delay);                           // (2)
    stopping = new CancellationTokenSource();

    var token = stopping.Token;

    publishing = Task.Run(() => PublishAsync(token), token);   // (3)
}

public void Complete()
{
    finished = true;
}

public async Task StopAsync(CancellationToken cancellationToken)
{
    if (stopping is null || publishing is null)
        return;

    await stopping.CancelAsync();                              // (4)
    await publishing;

    // A stream that could not be closed is closed by the next stop, so what was started is only forgotten after it.
    await CloseAsync(cancellationToken);                       // (5)

    stopping.Dispose();
    stopping = null;
    publishing = null;
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `directory.Clear()` | Cria a pasta e apaga os `.ts` que houver | Restos de uma transmissão anterior (interrompida) nunca vão ao ar numa transmissão nova. O diretor chama `publisher.Start` **antes** de `encoder.Start`, então a limpeza acontece antes de a captura escrever |
| 2 | `new SegmentQueue(delay)` | Fila zerada, com o atraso **desta** transmissão | Inclusive o "último nome aceito" |
| 3 | `Task.Run(...)` | Liga a tarefa de publicação | A partir daqui ela roda sozinha |
| 4 | `CancelAsync` + `await publishing` | Manda parar e **espera** a tarefa terminar | Depois disso ninguém mais mexe no processo nem na fila |
| 5 | `CloseAsync` | Fecha o `ffmpeg` publicador | Veja [fechar o fluxo](#fechar-o-fluxo-closeasync). Vem **antes** de os dois campos serem esquecidos: se o fechamento falhar ou for cancelado, `stopping` e `publishing` continuam preenchidos, e o `StopAsync` seguinte fecha o que ficou, em vez de voltar na primeira linha |

### O laço de publicação

```csharp
private async Task PublishAsync(CancellationToken cancellationToken)
{
    try
    {
        while (!drained)
            await TryStepAsync(cancellationToken);
    }
    catch (OperationCanceledException)
    {
    }
}

private async Task TryStepAsync(CancellationToken cancellationToken)
{
    try
    {
        await StepAsync(cancellationToken);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)   // (0)
    {
        logger.LogError(exception, "A part of what was captured could not be sent and was left out.");

        await Task.Delay(AppConsts.PublisherRetryInterval, time, cancellationToken);
    }
}

private async Task StepAsync(CancellationToken cancellationToken)
{
    var complete = finished;                               // (1)
    var files = directory.Files();
    var now = time.GetUtcNow();

    queue.Accept(files, complete, now);                    // (2)

    if (queue.TryTakeDue(now, out var segment))            // (3)
    {
        await SendAsync(segment, cancellationToken);

        return;
    }

    if (complete && queue.IsEmpty)                         // (4)
    {
        drained = true;

        return;
    }

    await Task.Delay(AppConsts.PublisherScanInterval, time, cancellationToken);   // (5)
}
```

```mermaid
flowchart TD
    A["Lê 'finished'<br/>lista a pasta<br/>lê o relógio"] --> B["queue.Accept:<br/>carimba os arquivos completos novos"]
    B --> C{"O primeiro da fila<br/>já venceu?"}
    C -- sim --> D["SendAsync:<br/>envia e apaga o arquivo"] --> A
    C -- não --> E{"A captura terminou<br/>e a fila está vazia?"}
    E -- sim --> F["drained = true<br/>(fim do laço)"]
    E -- não --> G["Espera 250 ms"] --> A
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `var complete = finished` | Lê o aviso de "captura terminou" **uma vez**, antes de listar | Se o aviso chegar no meio do passo, este passo ainda trata o último arquivo como incompleto (o lado seguro); o passo seguinte o aceita |
| 2 | `queue.Accept(...)` | Carimba o que ficou completo desde a última varredura | |
| 3 | `TryTakeDue` → `SendAsync` | Há um segmento vencido: envia e volta ao começo **sem esperar** | |
| 4 | `complete && queue.IsEmpty` | Nada para enviar e nada mais virá | É a condição de "drenado" |
| 5 | `Task.Delay(250 ms)` | Nada a fazer agora | `PublisherScanInterval` |
| 0 | `catch (Exception) when (... is not OperationCanceledException)` em `TryStepAsync` | Um passo que falhou por um motivo inesperado **não mata a tarefa** | Registra o erro, espera 2 s e segue com o próximo segmento. Veja [O publicador sobrevive a um segmento que falha](#o-publicador-sobrevive-a-um-segmento-que-falha) |

Quando há segmento a enviar, a varredura acontece uma vez por segmento (o envio leva cerca de 2 s). Quando não há, acontece a cada 250 ms.

### O publicador sobrevive a um segmento que falha

Até 2026-12-23, o laço chamava `StepAsync` direto, e a tarefa só tratava dois casos: o cancelamento e a `IOException` da escrita. Qualquer **outro** erro (um segmento que não pôde ser lido, um `ffmpeg` que não pôde ser iniciado) encerrava a tarefa **em silêncio**:

| Antes | Consequência |
|---|---|
| A tarefa morria, sem log | A captura continuava; nada mais era enviado; ninguém ficava sabendo |
| No fim da partida, a fila nunca esvaziava | A drenagem estourava o prazo |
| `StopAsync` fazia `await publishing`, que relançava o erro guardado | O diretor ficava **preso** no mesmo erro a cada passo, até o contêiner ser reiniciado |

O `TryStepAsync` fecha esse buraco. O segmento já tinha sido **tirado da fila** quando o erro aconteceu (`TryTakeDue` vem antes de `SendAsync`), então o passo seguinte pega o próximo: o segmento com problema é **deixado de fora** (cerca de 2 s de vídeo a menos), e o resto da transmissão segue.

| Erro | O que acontece agora |
|---|---|
| O arquivo do segmento sumiu ou não pode ser lido | Erro no log (`A part of what was captured could not be sent and was left out.`), 2 s de espera, próximo segmento |
| O `ffmpeg` publicador não pôde ser iniciado (executável ausente) | O mesmo, a cada segmento, até a fila esvaziar: a tarefa termina normalmente e o diretor encerra a sessão |
| A conexão caiu durante a escrita (`IOException`) | **Não** é este caminho: o segmento é reenviado. Veja [Se o RTMP cair](#se-o-rtmp-cair) |
| A tarefa foi cancelada (`StopAsync`) | O cancelamento passa pelo filtro e encerra o laço |

O teste `DelayedPublisherTests.ASegmentThatCannotBeSentIsLeftOutAndThePublisherGoesOn` monta um publicador de verdade com um `ffmpeg` que **não existe** (`ffmpeg-that-does-not-exist`), põe um segmento na pasta, chama `Complete()` e espera `IsDrained`. Antes da correção a tarefa morreria no primeiro passo e `IsDrained` nunca viria.

### Enviar um segmento

```csharp
private async Task SendAsync(Segment segment, CancellationToken cancellationToken)
{
    var bytes = await File.ReadAllBytesAsync(segment.Path, cancellationToken);     // (1)

    while (!await TryWriteAsync(segment, bytes, cancellationToken))                // (2)
        await Task.Delay(AppConsts.PublisherRetryInterval, time, cancellationToken);

    File.Delete(segment.Path);                                                     // (3)
}

private async Task<bool> TryWriteAsync(Segment segment, byte[] bytes, CancellationToken cancellationToken)
{
    try
    {
        var output = await OutputAsync(segment, cancellationToken);                // (4)
        var size = (bytes.Length + AppConsts.PublishSlices - 1) / AppConsts.PublishSlices;   // (5)
        var pause = TimeSpan.FromSeconds(capture.SegmentSeconds) / AppConsts.PublishSlices;

        for (var offset = 0; offset < bytes.Length; offset += size)
        {
            var count = Math.Min(size, bytes.Length - offset);

            await output.WriteAsync(bytes.AsMemory(offset, count), cancellationToken);
            await output.FlushAsync(cancellationToken);

            if (!queue.HasDue(time.GetUtcNow()))                                   // (6)
                await Task.Delay(pause, time, cancellationToken);
        }

        return true;
    }
    catch (IOException exception)                                                  // (7)
    {
        logger.LogWarning("The stream stopped taking data and will be opened again: {Message}", exception.Message);

        await CloseAsync(cancellationToken);

        return false;
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `ReadAllBytesAsync` | Carrega o segmento inteiro na memória | Um segmento por vez (cerca de 1,5 MB a 6000 kbit/s; cerca de 3 MB a 12000, o padrão do site). É o único vídeo que o programa segura em memória |
| 2 | `while (!await TryWriteAsync(...))` | Tenta até conseguir, esperando 2 s entre as tentativas | `PublisherRetryInterval`. Não há limite de tentativas |
| 3 | `File.Delete` | Apaga o arquivo | **Só depois** de o segmento inteiro ter sido entregue ao `ffmpeg` publicador |
| 4 | `OutputAsync(segment)` | Obtém a entrada padrão do `ffmpeg` publicador | Abre um, se não houver, ou se a execução da captura mudou |
| 5 | `size` e `pause` | Divide o segmento em **8 fatias** (`PublishSlices`) e calcula a pausa: 2 s ÷ 8 = 250 ms | A conta `(n + 7) / 8` é a divisão arredondada para cima |
| 6 | `if (!queue.HasDue(...)) await Task.Delay(pause)` | Pausa entre fatias, **a não ser que** já haja outro segmento vencido esperando | É o regulador de ritmo |
| 7 | `catch (IOException)` | O `ffmpeg` publicador não aceita mais dados | Fecha, avisa e devolve `false`: quem chamou tenta de novo |

### O ritmo de envio: por que 8 fatias

O `ffmpeg` publicador não tem relógio próprio: ele copia para o RTMP o que chega pela entrada padrão, na velocidade em que chega. Quem dita o ritmo é o programa.

| Situação | O que o código faz | Efeito |
|---|---|---|
| **Em dia** (nenhum outro segmento vencido) | Escreve uma fatia, pausa 250 ms, 8 vezes | Um segmento de 2 s leva 2 s para ser enviado: tempo real, em pedaços pequenos em vez de uma rajada a cada 2 s |
| **Atrasado** (o próximo já venceu) | Escreve as fatias **sem pausa** | Envia o mais rápido que consegue, até alcançar |

Isso se regula sozinho. Enviar um segmento leva um pouquinho mais de 2 s (as 8 pausas mais o tempo das escritas). Quando esse excesso faz o próximo segmento vencer antes do fim, as últimas pausas são puladas e o atraso acumulado some. Depois de uma queda de conexão, o mesmo mecanismo descarrega a fila acumulada em velocidade máxima.

### O `ffmpeg` publicador

```csharp
private async Task<Stream> OutputAsync(Segment segment, CancellationToken cancellationToken)
{
    var segmentRun = segment.Run();

    if (process is { HasExited: false } && run == segmentRun)       // (1)
        return process.StandardInput.BaseStream;

    await CloseAsync(cancellationToken);                            // (2)

    sentBefore += TimeSpan.FromMicroseconds(Interlocked.Exchange(ref sentInMicroseconds, 0));   // (6)

    string[] arguments =
    [
        .. AppConsts.FfmpegQuietArguments,
        .. AppConsts.PublishProgressArguments,
        .. AppConsts.PublishInputArguments,
        .. AppConsts.PublishOutputArguments,
        ingestUrl
    ];

    var start = new ProcessStartInfo(capture.FfmpegPath, arguments)
    {
        UseShellExecute = false,
        RedirectStandardInput = true,                               // (3)
        RedirectStandardOutput = true,                              // (6)
        RedirectStandardError = true                                // (4)
    };

    process = Process.Start(start) ?? throw new IOException("The stream could not be opened.");
    process.ErrorDataReceived += LogWithoutIngest;                  // (5)
    process.OutputDataReceived += FollowSent;                       // (6)
    process.BeginErrorReadLine();
    process.BeginOutputReadLine();
    run = segmentRun;

    // A stream that was refused sent nothing: the video starts with the first one that is taken.
    if (sentBefore == TimeSpan.Zero)
        streamStartedAt = time.GetUtcNow();

    // A part is known only when it is complete, so its first image is as old as the part is long.
    opening = new StreamOpening                                     // (7)
    {
        CapturedAt = segment.CompletedAt - TimeSpan.FromSeconds(capture.SegmentSeconds),
        StreamStartedAt = streamStartedAt,
        SentBefore = sentBefore
    };

    logger.LogInformation("The stream was opened.");

    return process.StandardInput.BaseStream;
}
```

O executável e a lista de argumentos entram juntos no construtor do `ProcessStartInfo`, como na captura (desde 2026-12-24; antes havia `FileName = ...` e um `foreach` sobre a `ArgumentList`). Cada item continua chegando ao `ffmpeg` como um argumento inteiro.

A linha de comando, inteira em constantes (nada aqui é configurável, fora o endereço):

```text
ffmpeg
  -hide_banner -loglevel warning -nostats        FfmpegQuietArguments (as mesmas da captura)
  -progress pipe:1                               PublishProgressArguments
  -f mpegts -i pipe:0                            PublishInputArguments
  -c copy -bsf:a aac_adtstoasc                   PublishOutputArguments
  -flvflags aac_seq_header_detect -f flv         (a mesma constante)
  <endereço de ingestão>                         veio do IBroadcastService
```

| Argumento | Efeito |
|---|---|
| `-progress pipe:1` | O `ffmpeg` escreve na saída padrão, a cada meio segundo, quanto vídeo já enviou. O programa lê e nada disso vai para o log (2026-12-29) |
| `-f mpegts -i pipe:0` | A entrada é um fluxo MPEG-TS lido da **entrada padrão** (`pipe:0`) |
| `-c copy` | **Não recodifica.** O vídeo e o som saem como a captura os produziu. Este `ffmpeg` quase não usa CPU |
| `-bsf:a aac_adtstoasc` | Ajusta o empacotamento do som AAC: o formato usado dentro do MPEG-TS é diferente do que o FLV exige. É uma troca de embalagem, não de conteúdo |
| `-flvflags aac_seq_header_detect` | Faz o FLV começar já com a descrição do som. Sem ele, o primeiro cabeçalho do som saía vazio, e o YouTube lia o som de 48 kHz como se fosse de 44,1 kHz: a live inteira saía mais grave e áspera. Entrou em 2026-12-27 ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)) |
| `-f flv` | O formato de saída. É o que o RTMP transporta |
| O endereço | `rtmp://...` ou `rtmps://...`, incluindo a chave de stream |

| # | Trecho | O que faz |
|---|---|---|
| 1 | Processo vivo **e** mesma execução | Reaproveita: é o caso de quase todos os segmentos |
| 2 | `CloseAsync` | Fecha o anterior, se houver |
| 3 | `RedirectStandardInput = true` | O programa fica com a ponta de escrita |
| 4 | `RedirectStandardError = true` | O que o `ffmpeg` escreveria direto no log do contêiner passa a ser entregue ao programa |
| 5 | `ErrorDataReceived += LogWithoutIngest` e `BeginErrorReadLine()` | Cada linha de mensagem do `ffmpeg` é lida, **limpa** e só então registrada |
| 6 | `sentBefore`, `RedirectStandardOutput` e `FollowSent` | Quanto vídeo cada envio mandou ([abaixo](#quanto-vídeo-foi-enviado)) |
| 7 | `opening` | O que o anunciador usa para dizer ao site [onde o vídeo está](06-transmissoes-youtube-e-rtmp.md#onde-o-vídeo-está-num-momento-da-partida) |

Do ponto de vista desse `ffmpeg`, ele está lendo **um único fluxo MPEG-TS contínuo**. Ele não sabe que existem arquivos, nem atraso. Os segmentos são colados byte a byte pela escrita do programa. É a propriedade do MPEG-TS vista na [página anterior](04-captura.md) que torna isso possível.

O `ffmpeg` publicador só é iniciado quando o **primeiro segmento vence**: cerca de um minuto depois de a captura começar. No teste ponta a ponta: captura iniciada às 23:12:08, linha `The stream was opened.` às 23:13:11, **63 s** depois.

> ⚠️ **Atenção.** O endereço de ingestão contém a **chave de stream** e é passado como argumento de processo. Quem listar os processos dentro do contêiner o vê. Nunca cole a linha de comando do publicador em documentação, print ou pedido de ajuda.

### Quanto vídeo foi enviado

> 📌 **Estado em 2026-12-29:** publicado na revisão `f380979`, em uso nos dois servidores desde esse dia. Tem teste unitário e foi provado com o `ffmpeg` de verdade e um destino RTMP local.

O YouTube emenda o vídeo quando o envio para e volta: o tempo parado some da gravação. Para saber onde o vídeo está depois de uma queda, o relógio não serve; é preciso saber quanto vídeo saiu. O `ffmpeg` diz isso nas linhas `out_time_us=` do `-progress`:

```csharp
private void FollowSent(object sender, DataReceivedEventArgs line)
{
    if (line.Data is null || !line.Data.StartsWith(AppConsts.PublishProgressPrefix, StringComparison.Ordinal))
        return;

    if (long.TryParse(line.Data.AsSpan(AppConsts.PublishProgressPrefix.Length), CultureInfo.InvariantCulture, out var microseconds))
        Interlocked.Exchange(ref sentInMicroseconds, microseconds);
}
```

Cada linha traz o total daquele `ffmpeg`, então vale sempre a última. Na abertura seguinte, o total vai para `sentBefore` e a contagem recomeça do zero. Um destino que recusa a conexão não recebe vídeo: o `ffmpeg` não escreve `out_time_us` (ou escreve `N/A`), e a tentativa não conta.

O teste com o destino local, em 2026-12-29:

| Queda provocada | Posição pelo relógio (como era) | `SentBefore` | O que o destino recebeu |
|---|---|---|---|
| A captura parou por 8 s e recomeçou | 21,5 s | 13,89 s | 13,96 s |
| O destino sumiu por 8 s, com uma tentativa recusada no meio | 40,0 s | 21,15 s | 20,97 s |

O que ainda pode errar é pouco: o que o `ffmpeg` já tinha entregue ao sistema quando a conexão caiu conta como enviado, mesmo que não tenha chegado.

### A chave de stream não vai para o log

> 📝 **Sobre o nome.** Até 2026-12-24 esta seção dizia "chave de transmissão". Esse nome passou a ser só o da chave do programa no site (`Stream:Hub:Key`). A chave que vai no fim do endereço RTMP, e que o YouTube chama de *stream key*, é a **chave de stream** ([Transmissões: YouTube e RTMP](06-transmissoes-youtube-e-rtmp.md)).

O `ffmpeg` publicador, quando **não consegue abrir a saída**, imprime o endereço inteiro na mensagem de erro, e o endereço termina com a chave de stream. Até 2026-12-23 essas mensagens iam direto para a saída do contêiner. Numa queda de conexão, a chave seria escrita no log **a cada nova tentativa** (uma a cada 2 s), e um log colado num pedido de ajuda entregaria a chave do canal.

```csharp
private void LogWithoutIngest(object sender, DataReceivedEventArgs line)
{
    if (string.IsNullOrEmpty(line.Data))
        return;

    var keyStart = ingestUrl.LastIndexOf(AppConsts.IngestSeparator, StringComparison.Ordinal) + 1;   // (1)
    var key = ingestUrl[keyStart..];
    var withoutUrl = ingestUrl.Length == 0 ? line.Data : line.Data.Replace(ingestUrl, AppConsts.HiddenIngest);   // (2)
    var text = key.Length == 0 ? withoutUrl : withoutUrl.Replace(key, AppConsts.HiddenIngest);       // (3)

    logger.LogWarning("The stream said: {Line}", text);                                              // (4)
}
```

| # | Trecho | O que faz |
|---|---|---|
| 1 | `LastIndexOf("/") + 1` | A chave é o que vem depois da **última barra** do endereço |
| 2 | `Replace(ingestUrl, "<hidden>")` | Troca o endereço inteiro, quando ele aparece |
| 3 | `Replace(key, "<hidden>")` | Troca a chave sozinha, caso apareça fora do endereço |
| 4 | `LogWarning("The stream said: ...")` | A mensagem do `ffmpeg`, já limpa, entra no log como um aviso do programa |

Um exemplo, com um endereço e uma chave fictícios (ilustrativo: o texto exato que o `ffmpeg` escreve varia com a versão e com o erro):

```text
o ffmpeg escreveu:   [out#0/flv] Error opening output rtmp://ingest.example/live/chave-ficticia: Connection refused
o log mostra:        warn: DelayedPublisher  The stream said: [out#0/flv] Error opening output <hidden>: Connection refused
```

No teste de 2026-12-24, o programa foi apontado para um endereço RTMP inalcançável, com uma chave falsa. No log do contêiner a chave apareceu **0 vezes**, e `<hidden>` apareceu **42 vezes**. Há também um teste unitário: `TheKeyOfTheStreamIsHiddenInWhatTheSenderSays` ([Testes do módulo](#testes-do-módulo)).

> ⚠️ **Atenção.** Isso protege o **log**. A chave continua nos argumentos do processo `ffmpeg` (visível para quem listar os processos dentro do contêiner) e no ambiente do programa. O log do `ffmpeg` da **captura** não passa por esse filtro, mas ele não recebe o endereço.

### Quando o publicador é trocado

`OutputAsync` abre um `ffmpeg` novo em três situações:

| Situação | Como é percebida | Por quê |
|---|---|---|
| Primeiro segmento da transmissão | `process` é `null` | Ainda não há fluxo |
| O `ffmpeg` publicador morreu (a conexão RTMP caiu) | `HasExited` é `true`, ou a escrita lançou `IOException` | Precisa de uma conexão nova |
| A captura foi reiniciada no meio da transmissão | `run != segmentRun`: o segmento a enviar tem outro prefixo (`0002-...`) | A captura nova recomeça a contagem de tempo do vídeo do zero. O publicador não recebe essa quebra no meio de um fluxo: fecha um e abre outro |

### Fechar o fluxo: `CloseAsync`

```csharp
private async Task CloseAsync(CancellationToken cancellationToken)
{
    if (process is null)
        return;

    if (!process.HasExited)
    {
        try
        {
            process.StandardInput.Close();                 // (1)
        }
        catch (IOException)                                // (1b)
        {
        }
    }

    // Even a program that already closed is waited for, so the last it said about what was sent is read.
    await process.WaitForExitOrKillAsync(AppConsts.FfmpegExitTimeout, cancellationToken);   // (2) e (3)

    process.Dispose();
    process = null;
}
```

A captura é parada com a tecla `q`. O publicador é parado de outro jeito: **fechando a entrada**. Para um programa que lê da entrada padrão, entrada fechada significa "acabou o arquivo": o `ffmpeg` envia o que ainda tinha, encerra a conexão RTMP e sai. Se não sair em 10 s, é morto; se quem pediu a parada desistir antes disso, também. É o mesmo "pedir primeiro, matar depois" do jogo e da captura.

A espera de 10 s (2) e a morte (3) são o método de extensão `WaitForExitOrKillAsync`, de [`Extensions/ProcessExtensions.cs`](../../src/L4D2MatchStream/Extensions/ProcessExtensions.cs), o mesmo que a captura usa; o código dele está em [Captura](04-captura.md#parar-a-captura-a-tecla-q). Até 2026-12-24 as mesmas linhas estavam escritas aqui e lá.

O `try`/`catch` em volta do `Close()` (1b) é de 2026-12-24, e conserta um defeito que só aparece **junto** com uma queda de conexão. Quando a conexão cai, fechar a entrada do `ffmpeg` que acabou de falhar levanta **outro** erro de escrita. Essa segunda `IOException` sai de dentro do `CloseAsync`, que é chamado justamente de dentro do `catch (IOException)` de `TryWriteAsync`, e por isso escapava do tratamento:

| Código | O que acontecia quando o fluxo caía ao ser fechado |
|---|---|
| Até 2026-12-23 | A exceção encerrava a tarefa de publicação (o caso da seção [O publicador sobrevive...](#o-publicador-sobrevive-a-um-segmento-que-falha)) |
| Com o `TryStepAsync`, sem o `try` do `Close()` | A tarefa sobrevivia, mas o segmento era **deixado de fora** em vez de reenviado: 2 s de vídeo perdidos a cada queda |
| Hoje | Fechar um fluxo que já está quebrado **não é erro**. O `TryWriteAsync` devolve `false`, o segmento espera 2 s e é **enviado de novo** |

Quem expôs o defeito foi o teste do endereço inalcançável de 2026-12-24. Depois da correção, o servidor RTMP foi **reiniciado no meio de uma transmissão**: o fluxo foi aberto de novo 2 s depois, sem nenhum segmento deixado de fora.

## Se o RTMP cair

```mermaid
flowchart TD
    A["Escrevendo uma fatia<br/>na entrada do ffmpeg publicador"] --> B{"Deu IOException?"}
    B -- não --> C["Próxima fatia"]
    B -- sim --> D["Log: The stream stopped taking data<br/>and will be opened again"]
    D --> E["CloseAsync: fecha o ffmpeg que caiu"]
    E --> F["Espera 2 s"]
    F --> G["Abre outro ffmpeg publicador<br/>Log: The stream was opened."]
    G --> H["Reenvia o MESMO segmento<br/>desde o primeiro byte"]
    H --> B
```

O que acontece, passo a passo:

1. A conexão RTMP cai. O `ffmpeg` publicador termina.
2. A próxima escrita do programa na entrada dele falha com `IOException` ("o outro lado do cano fechou").
3. O programa registra o aviso, fecha o processo e espera 2 s.
4. Abre um `ffmpeg` novo e **recomeça o segmento do início**. Um segmento começa num quadro-chave, então a conexão nova começa com vídeo decodificável.
5. Se falhar de novo, repete. Não há limite de tentativas.

Enquanto isso:

| O que | Acontece |
|---|---|
| A captura | Continua normalmente. Ela nem fica sabendo |
| A pasta de buffer | **Cresce**: entram arquivos e não sai nenhum. Pela conta da página anterior, cerca de 46 MB por minuto a 6000 kbit/s (91 MB a 12000) |
| O arquivo do segmento em envio | Continua no disco. Só é apagado depois de entregue por inteiro |
| Quando a conexão volta | Há vários segmentos vencidos: as pausas são puladas e a fila acumulada é enviada em velocidade máxima, até o envio voltar a ficar em dia |

Nenhum segundo capturado é descartado por causa da queda. Isso foi **visto** em 2026-12-24: com o servidor RTMP de teste reiniciado no meio de uma transmissão, o fluxo foi aberto de novo 2 s depois, e nenhum segmento foi deixado de fora. O que o público percebe durante e depois de uma queda, numa live do YouTube, **não foi testado**.

No log, uma queda deixa estas mensagens, nesta ordem (formato simplificado; `<mensagem>` é o texto do erro, que varia):

```text
warn: DelayedPublisher  The stream said: <o que o ffmpeg escreveu, com o endereço trocado por <hidden>>
warn: DelayedPublisher  The stream stopped taking data and will be opened again: <mensagem>
info: DelayedPublisher  The stream was opened.
```

## Como a fila é drenada no fim

Quando a partida acaba, o diretor para a captura, fecha o jogo e chama `publisher.Complete()`. Mas na pasta ainda está **o último minuto da partida**. A transmissão não pode terminar agora.

```mermaid
sequenceDiagram
    participant Dir as StreamDirector
    participant Pub as DelayedPublisher (tarefa)
    participant R as RTMP

    Note over Dir: a partida acabou
    Dir->>Dir: para a captura (tecla q) e fecha o jogo
    Dir->>Pub: Complete()  → finished = true
    Note over Pub: próxima varredura: TODOS os arquivos estão completos,<br/>inclusive o último (carimbado agora)
    loop cerca de 1 minuto
        Pub->>R: envia cada segmento quando ele vence
    end
    Note over Pub: fila vazia e captura terminada → drained = true
    Dir->>Pub: IsDrained? sim
    Dir->>Pub: StopAsync()  → fecha a entrada do ffmpeg
    Dir->>Dir: encerra a transmissão
```

Dois detalhes:

- **O último segmento também espera o minuto inteiro.** Ele é carimbado na primeira varredura depois do `Complete()`, e sai `Delay` depois. O atraso vale até o último quadro.
- **`drained` não fecha o `ffmpeg`.** A tarefa só levanta a bandeira e termina. Quem fecha o fluxo é o `StopAsync`, chamado pelo diretor no passo seguinte.

No teste ponta a ponta, depois que a captura parou e o jogo foi fechado, a transmissão seguiu por cerca de **64 s** até a fila esvaziar, e a pasta de buffer terminou vazia.

E se a fila não esvaziar (o RTMP está fora)? O diretor não espera para sempre: o limite é `Delay + DrainGrace` (1 min + 2 min). Passado isso, ele chama `StopAsync` assim mesmo. Os arquivos que sobrarem ficam na pasta até a próxima transmissão começar e o `Clear()` apagá-los. Detalhes em [Diretor da sessão](07-diretor-da-sessao.md).

## Por que a fila é em disco

Porque o disco **já é** o ponto de encontro dos dois processos. O `ffmpeg` da captura sabe, por conta própria, escrever uma sequência de arquivos; o programa não precisa encostar no vídeo enquanto ele é gravado. O que o programa mantém em memória é mínimo:

| Em memória | Em disco |
|---|---|
| A `SegmentQueue`: uns 30 pares (caminho, carimbo) | Os cerca de 30 segmentos que esperam (uns 46 MB a 6000 kbit/s; uns 91 MB a 12000) |
| Um segmento por vez, enquanto é enviado (cerca de 1,5 MB; cerca de 3 MB a 12000 kbit/s) | |

O que esse desenho dá, olhando o código:

| Propriedade | Onde se vê |
|---|---|
| **A captura e o envio não dependem um do outro.** Qualquer um dos dois `ffmpeg` pode cair e ser reiniciado sem derrubar o outro | A captura é reiniciada em `StreamDirector.LiveAsync`; o publicador, em `TryWriteAsync` |
| **Uma queda de conexão não perde vídeo**, só acumula | O arquivo só é apagado depois de entregue |
| **O atraso é observável.** Dá para ver a fila: `ls` na pasta | [Experimente da página anterior](04-captura.md) |
| **Nada é recodificado.** O segmento que sai é, byte a byte, o que entrou | `-c copy` |

O disco **não** serve para sobreviver a um reinício do programa: a pasta é limpa no começo de cada transmissão. O que estava nela quando o programa parou não vai ao ar.

## E se o atraso fosse feito de outro jeito?

A ficha de fatos do projeto descreve o desenho adotado ("uma fila de arquivos em disco, sem recodificar") e **não registra** outras formas de atraso como avaliadas e descartadas. A tabela abaixo não conta uma história de decisão: ela compara, a partir do código, o que cada caminho mudaria.

| Outro jeito | Como seria | O que mudaria em relação ao código de hoje |
|---|---|---|
| **Buffer em memória dentro do programa** | A captura escreveria num cano para o programa, que guardaria um minuto de vídeo em memória e o repassaria depois | O programa passaria a receber o vídeo o tempo todo, e teria de encontrar por conta própria os pontos de corte (os quadros-chave) para poder recomeçar um envio. Hoje quem corta é o `ffmpeg`. Numa queda de conexão, o que hoje acumula em disco acumularia em memória. E um reinício da captura deixaria de ser "só mais um prefixo no nome do arquivo" |
| **Atraso do próprio YouTube** | O vídeo sairia da máquina ao vivo, e o YouTube o seguraria antes de mostrar | O requisito passaria a depender de uma configuração **fora** do programa. Hoje o corpo enviado ao YouTube não pede atraso nenhum ([página 06](06-transmissoes-youtube-e-rtmp.md)), e o atraso vale igual para **qualquer** destino: foi medido (63 s) contra um servidor RTMP local, sem YouTube. Além disso, o vídeo "fresco" nunca sai da máquina. Contra o YouTube real, o atraso foi visto na primeira live de verdade (2026-12-25): o fluxo só abriu cerca de 1 min depois de a transmissão ser criada |

## 🧪 Experimente

**1. Leia a regra do atraso nos testes.**

```bash
dotnet test --filter "FullyQualifiedName~SegmentQueueTests"
```

Saída real (2026-12-23): `Passed!  - Failed: 0, Passed: 6`.

**2. Mude o limite e veja o teste certo quebrar.** Numa cópia local, troque `<= now` por `< now` em `HasDue` e rode de novo. Devem falhar os testes que tiram um segmento no instante exato do vencimento, a começar por `ASegmentIsHeldForTheWholeDelay`: ele exige que o segmento saia **exatamente** ao completar 1 minuto, e não um instante depois. Desfaça a mudança.

**3. Cole segmentos por um cano, como o publicador faz.** Use os cinco arquivos gerados no [experimento 1 da página de captura](04-captura.md). No lugar do endereço RTMP, um arquivo `.flv`:

```bash
cat buffer/*.ts | ffmpeg -hide_banner -loglevel warning -nostats -f mpegts -i pipe:0 -c copy -bsf:a aac_adtstoasc -flvflags aac_seq_header_detect -f flv saida.flv

ffprobe -v error -show_entries format=duration:stream=codec_name,width,height,sample_rate -of default=nw=1 saida.flv
```

Saída real (2026-12-23, ffmpeg 8.1.2, ainda sem o `-flvflags aac_seq_header_detect`; com ele, em 2026-12-27, no ffmpeg 6.1.1 do contêiner, o `ffprobe` respondeu o mesmo `aac` a `48000`, e o `ffmpeg` escreveu a mais o aviso `AAC sequence header: 11 90.`):

```text
codec_name=h264
width=1280
height=720
codec_name=aac
sample_rate=48000
duration=10.038000
```

Cinco arquivos de 2 s, colados byte a byte por um cano, viraram um vídeo contínuo de 10 s, sem recodificar. O `cat` fez o papel do `DelayedPublisher`; a única coisa que faltou foi **esperar um minuto** antes de cada arquivo.

**4. Meça o atraso com os próprios olhos.** O teste do contêiner escreve a hora da captura dentro da imagem (roteiro do README; não repetido nesta data):

```bash
cd tests/container
docker compose up --build
# em outro terminal, depois de pouco mais de um minuto:
ffplay rtmp://localhost:1936/live/servidor-test
```

Compare a hora escrita no vídeo com o relógio do seu computador. Para encerrar a "partida" e ver a drenagem: `cp fixtures/empty.json hub/api/v1/servers/servidor-test`. Esse arquivo não está mais no git (desde 2026-12-24): o serviço `hub` do teste o cria a cada início, copiando `fixtures/playing.json`, e por isso cada `docker compose up` começa de novo com uma partida.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O publicador recebesse um atraso zero? | Cada segmento sairia assim que fosse percebido como completo, e o atraso real ficaria em torno da duração de um segmento: o requisito de anti-ghosting deixaria de ser cumprido. Pelo programa isso não acontece: o diretor nunca entrega menos de 60 s ao `Start`, diga o plano o que disser. Só um teste que chame `Start` direto consegue |
| O administrador puser 300 s de atraso no site? | A pasta passa a guardar uns 150 segmentos (cerca de 230 MB, pela mesma conta), e a transmissão continua 5 minutos depois do fim da partida. O prazo de drenagem acompanha: o atraso + 2 min. Vale a partir da próxima transmissão |
| A varredura atrasar (a máquina engasgou por 3 s)? | Os arquivos que ficaram prontos nesse intervalo recebem o carimbo da varredura atrasada. Saem 3 s mais tarde do que poderiam. Nunca mais cedo |
| Dois arquivos ficarem completos entre duas varreduras? | Os dois recebem o **mesmo** carimbo e vencem juntos. O primeiro é enviado sem pausas (porque o segundo já está vencido atrás dele); o segundo, no ritmo normal |
| O endereço RTMP estiver errado? | O `ffmpeg` publicador abre, não conecta e sai. A escrita falha, o programa espera 2 s e tenta de novo, para sempre, com um aviso por tentativa. A captura segue e a pasta cresce. No fim da partida, a drenagem estoura o prazo e a sessão é encerrada assim mesmo |
| A conexão cair por 10 minutos numa partida longa? | A pasta acumula uns 460 MB. Quando a conexão volta, tudo é enviado em sequência, sem pausas, até ficar em dia |
| O `ffmpeg` publicador travar **sem** fechar a entrada (conexão pendurada)? | A escrita do programa fica esperando, sem tempo limite. Nada detecta isso durante a partida; a pasta cresce. Não testado |
| Alguém apagar o arquivo que está para ser lido? | `ReadAllBytesAsync` lança uma exceção fora do `try` de `TryWriteAsync`. O `TryStepAsync` a pega: erro no log, 2 s de espera, e o publicador segue com o segmento seguinte. Aquele segmento não vai ao ar |
| O `ffmpeg` não puder ser iniciado (executável ausente, sem permissão)? | `Process.Start` lança uma exceção que não é `IOException`. O `TryStepAsync` a pega: cada segmento é deixado de fora, com um erro no log, até a fila esvaziar. Antes de 2026-12-24 isso matava a tarefa em silêncio e prendia o diretor em `Draining` |
| O atraso vier do site com outro valor? | O publicador nem sabe: ele recebe o atraso pronto no `Start`. Com 90 s vindos do site, no teste de 2026-12-24, o fluxo abriu **93 s** depois da captura |
| A captura for reiniciada duas vezes no mesmo minuto? | Haverá segmentos `0001-`, `0002-` e `0003-` na fila, em ordem. A cada mudança de prefixo, o publicador fecha o `ffmpeg` e abre outro. O efeito disso numa live do YouTube não foi testado |
| O programa for parado (`docker stop`) com segmentos na fila? | `StopAsync` cancela a tarefa e fecha o fluxo **sem drenar**. O que estava na fila não vai ao ar, e é apagado no começo da transmissão seguinte. O Compose dá 45 s para essa parada (`stop_grace_period`); no teste levou 3,7 s |

## Testes do módulo

### `SegmentQueueTests` — 6 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Publishing/SegmentQueueTests.cs`](../../tests/L4D2MatchStream.Tests/Publishing/SegmentQueueTests.cs). Todos usam `Delay` de 1 minuto e três caminhos fictícios: `First` (`0001-000000.ts`), `Second` e `Third`.

| Teste | Cenário | O que prova |
|---|---|---|
| `TheNewestFileIsStillBeingWritten` | Aceita `[First]` com a captura rodando | A fila fica vazia: o único arquivo é o mais novo, ainda em escrita |
| `ASegmentIsHeldForTheWholeDelay` | Aceita `[First, Second]` no instante 0 | `First` **não** sai aos 59,9 s e **sai** aos 60 s exatos |
| `TheDelayCountsFromTheMomentTheSegmentWasComplete` | `[First, Second]` no instante 0; `[First, Second, Third]` aos 2 s | `First` sai aos 60 s. `Second` (que só ficou completo aos 2 s) **não** sai aos 60 s; sai aos 62 s. Cada segmento tem o seu carimbo |
| `EveryFileIsCompleteWhenTheCaptureEnded` | Aceita `[First, Second]` com `finished = true` | Os **dois** saem aos 60 s, e a fila fica vazia. É a regra da drenagem |
| `AFileIsAcceptedOnlyOnce` | A mesma lista duas vezes; depois `[Second, Third]` (o `First` já foi apagado) | Só dois segmentos saem. Reapresentar um arquivo não o duplica, e a lista pode encolher pelo começo |
| `TheRunOfASegmentIsTheStartOfItsName` | `0007-000012.ts` | `Segment.Run()` devolve `0007` |

### `DelayedPublisherTests` — 5 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Publishing/DelayedPublisherTests.cs`](../../tests/L4D2MatchStream.Tests/Publishing/DelayedPublisherTests.cs).

| Teste | Cenário | O que prova |
|---|---|---|
| `ASegmentThatCannotBeSentIsLeftOutAndThePublisherGoesOn` | Um `DelayedPublisher` de verdade, numa pasta temporária, com atraso zero e um `ffmpeg` que não existe; um segmento de 1 byte; `Complete()`; `Clock.AdvanceUntilAsync` adianta o relógio falso até a fila esvaziar | `IsDrained` chega a `true`: o erro de iniciar o `ffmpeg` não matou a tarefa, e o segmento foi deixado de fora |
| `ThePublisherSaysWhenWhatItSendsWasCaptured` | Um programa que abre e fecha, no lugar do `ffmpeg`, com 60 s de atraso | O `Opening` só existe depois do primeiro envio, e a distância entre a captura e o envio é pelo menos o atraso mais o segmento |
| `AStreamOpenedAgainGoesOnFromWhatWasSentAndNotFromTheClock` | Um programa que lê a entrada e responde `out_time_us=4000000`, como o `ffmpeg`; um segmento de outra execução da captura abre o envio outra vez | O segundo `Opening` tem o mesmo começo do primeiro e 4 s já enviados, por mais que o relógio tenha andado |
| `TheKeyOfTheStreamIsHiddenInWhatTheSenderSays` | Um script no lugar do `ffmpeg`, que escreve na saída de erro os argumentos que recebeu (o endereço com a chave está entre eles) e depois uma linha só com a chave; um registrador de mentira ([`Fakes/FakeLogger.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeLogger.cs)) guarda o que o publicador registra | As duas linhas chegam ao log com `<hidden>`, e nenhuma linha registrada traz a chave |
| `AStopThatIsGivenUpClosesTheStreamAndTheNextOneStillEnds` | Um programa que **não fecha** quando a entrada acaba, e que grava num arquivo o próprio número de processo; um `StopAsync` com um token que desiste em 50 ms e, depois, outro `StopAsync`, sem prazo | O primeiro lança o cancelamento e o programa deixa de existir; o segundo termina |

O resto da classe é processo, cano e arquivos, e é exercitado assim:

| Onde | O quê |
|---|---|
| [`Fakes/FakeStreamPublisher.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeStreamPublisher.cs) | **Substitui** o publicador nos testes do diretor. Guarda o endereço e o **atraso** recebidos e as bandeiras `IsComplete`, `IsStopped`; o teste liga `IsDrained` à mão |
| `StreamDirectorTests.TheBroadcastIsAsLateAsThePlanSaysWithinTheLimits` | Com o dublê: o atraso que chega ao `Start` é o do site, preso entre 60 e 900 s |
| `StreamDirectorTests.TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent` | Com o dublê: a ordem `Complete()` → espera `IsDrained` → `StopAsync` → encerra a transmissão |
| `StreamDirectorTests.ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace` | Com o dublê: se `IsDrained` nunca vier, o diretor desiste depois de `Delay + DrainGrace` |
| Teste do contêiner | O publicador de verdade contra um servidor RTMP local (mediamtx) |
| Teste ponta a ponta (2026-12-23) | O publicador de verdade com o jogo: fluxo aberto 63 s depois da captura, relógio do jogo 63 s atrás, cerca de 64 s de drenagem, pasta vazia no fim ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |
| Segunda rodada (2026-12-24) | Atraso medido de cerca de 64 s com `Delay` de 1 min; com 90 s vindos do site, fluxo aberto 93 s depois da captura; chave de stream 0 vezes no log; servidor RTMP reiniciado no meio da transmissão e fluxo reaberto 2 s depois, sem segmento deixado de fora; transmissão encerrada 64 s depois do fim da captura |
| Primeira live de verdade (2026-12-25, em produção) | O publicador de verdade contra o **YouTube real**, de ponta a ponta, com o jogo de verdade e uma partida real: o fluxo abriu cerca de 1 min depois de a transmissão ser criada (o atraso); no fim, a captura parou às 10:53:00 e a transmissão foi encerrada às 10:54:07 (os 60 s de atraso que faltava enviar). Os únicos avisos foram dois do `ffmpeg` ao fechar o fluxo (`Failed to update header with correct duration/filesize`), esperados numa saída FLV ao vivo. A gravação, de 56 min, ficou no canal ([O que foi testado](../05-testes/01-o-que-foi-testado.md)) |

O que **não** foi testado: uma queda de conexão durante uma live de verdade no YouTube e o uso por muitas horas. Duas transmissões ao mesmo tempo foram testadas em 2026-12-26.

## ✅ Autoavaliação

1. A partir de que instante a idade de um segmento é contada?
   <details><summary>Resposta</summary>A partir do carimbo <code>CompletedAt</code>: o instante em que a fila viu o arquivo completo pela primeira vez (<code>Accept</code>). Não é a data do arquivo nem a hora da gravação.</details>
2. Como a fila sabe que um arquivo está completo, se ela não abre o arquivo?
   <details><summary>Resposta</summary>Pela existência de um arquivo mais novo. Enquanto a captura roda, o último da lista é o que está sendo escrito; todos os anteriores estão completos. Quando a captura termina (<code>finished</code>), o último também está.</details>
3. Com `Delay = 60 s` e segmentos de 2 s, um quadro gravado sai quanto tempo depois, no mínimo e no caso típico?
   <details><summary>Resposta</summary>Nunca menos de 60 s. No caso típico, cerca de 62 s: o segmento só fica completo 2 s depois do seu primeiro quadro, espera 60 s e é enviado ao longo de 2 s. No teste ponta a ponta foram medidos 63 s.</details>
4. O que o `ffmpeg` publicador recodifica?
   <details><summary>Resposta</summary>Nada. <code>-c copy</code> copia vídeo e som como vieram. Ele só troca a embalagem: de MPEG-TS para FLV, com o ajuste do AAC (<code>aac_adtstoasc</code>) e a descrição do som posta no começo (<code>aac_seq_header_detect</code>).</details>
5. A conexão RTMP caiu no meio de um segmento. O que acontece com esse segmento?
   <details><summary>Resposta</summary>A escrita falha com <code>IOException</code>; o programa fecha o <code>ffmpeg</code> (e, se fechar o fluxo quebrado também falhar, isso não conta como erro), espera 2 s, abre outro e reenvia o segmento <strong>desde o início</strong>. O arquivo só é apagado depois de entregue por inteiro.</details>
6. Por que há pausas entre as 8 fatias, e quando elas são puladas?
   <details><summary>Resposta</summary>As pausas (250 ms) fazem um segmento de 2 s ser enviado em 2 s: quem dita o ritmo é o programa, porque o publicador só copia o que chega. Elas são puladas quando já existe outro segmento vencido na fila, para o envio alcançar o atraso acumulado.</details>
7. A partida acabou. Por que a transmissão ainda dura um minuto, e quem decide que ela pode terminar?
   <details><summary>Resposta</summary>Porque o último minuto capturado ainda está na pasta, esperando o atraso. Depois do <code>Complete()</code>, a tarefa envia tudo e liga <code>drained</code>. O diretor vê <code>IsDrained</code> e chama <code>StopAsync</code>; se a fila não esvaziar, ele desiste depois de <code>Delay + DrainGrace</code>.</details>
8. Qual é a diferença entre um segmento que falha por `IOException` na escrita e um que falha por qualquer outro erro?
   <details><summary>Resposta</summary>A <code>IOException</code> da escrita quer dizer "o fluxo caiu": o segmento é <strong>reenviado</strong> até dar certo. Qualquer outro erro (arquivo ilegível, <code>ffmpeg</code> que não inicia) é tratado no <code>TryStepAsync</code>: vai para o log, o segmento é <strong>deixado de fora</strong> e o publicador segue. Em nenhum dos dois casos a tarefa morre.</details>
9. Como a chave de stream é mantida fora do log do contêiner?
   <details><summary>Resposta</summary>A saída de erro do <code>ffmpeg</code> publicador é redirecionada para o programa (<code>RedirectStandardError</code>). Cada linha passa por <code>LogWithoutIngest</code>, que troca o endereço de ingestão e a chave (o que vem depois da última barra) por <code>&lt;hidden&gt;</code> antes de registrar.</details>
10. De onde o publicador tira o atraso?
    <details><summary>Resposta</summary>Do parâmetro <code>delay</code> de <code>Start</code>. Quem decide o valor é o diretor, uma vez por transmissão: o que vem no plano de transmissão lido do site, preso entre 1 e 15 minutos. Não há mais um atraso na configuração do programa.</details>
