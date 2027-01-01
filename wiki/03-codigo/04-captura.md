# Captura

[← Cliente do jogo](03-cliente-do-jogo.md) · [Início](../README.md) · Próximo: [Atraso e publicação →](05-atraso-e-publicacao.md)

Arquivos: [`Capture/CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) · [`Capture/VideoFormat.cs`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) · [`Capture/SegmentDirectory.cs`](../../src/L4D2MatchStream/Capture/SegmentDirectory.cs) · [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o `CaptureEncoder` inicia **um** `ffmpeg` que grava a janela do jogo na tela virtual e o som, comprime na placa de vídeo e corta o resultado em arquivos de 2 segundos numa pasta; o `VideoFormat` leva para essa linha de comando o tamanho, os quadros por segundo e a taxa de bits escolhidos no site; o `SegmentDirectory` dá nome aos arquivos e sabe listá-los em ordem.

## Para que serve

A captura é a metade "de entrada" do caminho do vídeo. Ela não sabe nada de YouTube, de atraso nem de partida. Seu contrato com o resto do programa é só este: **enquanto estiver ligada, aparece um arquivo `.ts` novo na pasta de buffer a cada 2 segundos.**

```mermaid
flowchart LR
    T["Tela virtual :0<br/>(o jogo)"] --> F
    S["Som<br/>(stream.monitor)"] --> F
    F["ffmpeg da captura<br/>H.264 na placa + AAC"] --> D[("pasta de buffer<br/>0001-000000.ts<br/>0001-000001.ts<br/>0001-000002.ts ...")]
    D -.-> P["DelayedPublisher<br/>(próxima página)"]
```

Este código C# é fino: ele **monta uma linha de comando**, inicia o processo, vigia se continua produzindo e o encerra. Quem faz o trabalho pesado é o `ffmpeg`. Os conceitos de tela virtual, PulseAudio, NVENC e MPEG-TS estão em [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) e [ffmpeg: captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md). Aqui o foco é o que o programa faz com eles.

> 💡 **Analogia.** A captura é uma câmera de segurança que grava em **fitas de 2 segundos**. Quando uma fita enche, a câmera a deixa na prateleira e começa outra, sem parar de filmar. A analogia deixa de valer num ponto: a câmera não escolhe o instante do corte. Um corte só pode acontecer num **quadro-chave**, e por isso o programa obriga a existir um quadro-chave exatamente a cada 2 segundos.

## A interface

```csharp
public interface ICaptureEncoder
{
    bool IsCapturing();
    void Start(VideoFormat video);
    Task StopAsync(CancellationToken cancellationToken);
}
```

| Membro | Quem chama (no `StreamDirector`) | Quando |
|---|---|---|
| `Start(video)` | `GoLiveAsync` | O jogo terminou de carregar o mapa: começa a transmissão. O `video` é o mesmo que abriu o jogo |
| `IsCapturing()` | `LiveAsync` | A cada `CheckInterval` (15 s), para detectar captura morta ou travada |
| `StopAsync` + `Start(video)` | `LiveAsync` | `IsCapturing()` devolveu `false`: reinicia, com o mesmo `video` |
| `StopAsync` | `StartDrainingAsync` (fim da partida) e `StopAsync` (parada do programa e desistências antes de entrar no ar) | |

## `VideoFormat`: o vídeo da transmissão

Arquivo: [`Capture/VideoFormat.cs`](../../src/L4D2MatchStream/Capture/VideoFormat.cs). É de 2026-12-24, quando a qualidade do vídeo deixou de ser fixa na imagem e passou a ser escolhida no site.

```csharp
public class VideoFormat
{
    public int Width { get; init; } = 1280;

    public int Height { get; init; } = 720;

    public int FramesPerSecond { get; init; } = 60;

    public int BitrateInKbps { get; init; } = 6000;

    public string Fill(string argument)
    {
        var width = Width.ToString(CultureInfo.InvariantCulture);
        var height = Height.ToString(CultureInfo.InvariantCulture);
        var framesPerSecond = FramesPerSecond.ToString(CultureInfo.InvariantCulture);
        var bitrate = BitrateInKbps.ToString(CultureInfo.InvariantCulture);
        var buffer = (BitrateInKbps * AppConsts.VideoBufferSeconds).ToString(CultureInfo.InvariantCulture);

        var withWidth = argument.Replace(AppConsts.WidthPlaceholder, width);
        var withHeight = withWidth.Replace(AppConsts.HeightPlaceholder, height);
        var withFramesPerSecond = withHeight.Replace(AppConsts.FramesPerSecondPlaceholder, framesPerSecond);
        var withBitrate = withFramesPerSecond.Replace(AppConsts.VideoBitratePlaceholder, bitrate);

        return withBitrate.Replace(AppConsts.VideoBufferPlaceholder, buffer);
    }
}
```

A classe tem quatro números e um método. Os padrões (1280x720, 60, 6000) são os que a imagem usava antes: é o que vale quando o site não escolhe.

`Fill` recebe **um** argumento e devolve o mesmo texto com cinco marcadores trocados:

| Marcador (`AppConsts.Capture.cs`) | Vira | Com 1080p a 60 e 12000 kbit/s |
|---|---|---|
| `{width}` | `Width` | `1920` |
| `{height}` | `Height` | `1080` |
| `{framesPerSecond}` | `FramesPerSecond` | `60` |
| `{videoBitrate}` | `BitrateInKbps` | `12000` |
| `{videoBuffer}` | `BitrateInKbps × VideoBufferSeconds` (2) | `24000` |

| Argumento da configuração | Depois de `Fill` |
|---|---|
| `{width}x{height}` | `1920x1080` |
| `{videoBitrate}k` | `12000k` |
| `{videoBuffer}k` | `24000k` |
| `-draw_mouse` | `-draw_mouse` (sem marcador, fica como está) |

O `{videoBuffer}` existe para o `-bufsize`: a janela em que o teto da taxa é conferido é sempre dois segundos de vídeo, qualquer que seja a taxa. O `CultureInfo.InvariantCulture` garante que o número saia só com dígitos, em qualquer idioma do sistema.

**De onde o `VideoFormat` vem.** Ele não é montado aqui. O caminho inteiro:

```mermaid
flowchart LR
    SITE["Site<br/>aba Transmissão:<br/>qualidade, quadros, taxa"] -- "GET api/broadcast/settings" --> PLAN["BroadcastPlan<br/>VideoWidth, VideoHeight,<br/>FramesPerSecond, VideoBitrateInKbps"]
    CFG["Stream:Capture:Video<br/>(1280x720, 60, 6000)"] -- "reserva" --> VO
    PLAN --> VO["plan.VideoOr(reserva)<br/>dentro dos limites"]
    VO --> VF["VideoFormat<br/>guardado pelo diretor"]
    VF -- "game.Start(address, video)" --> GAME["janela do jogo<br/>-w -h"]
    VF -- "encoder.Start(video)" --> CAP["ffmpeg da captura<br/>-video_size, -framerate, -b:v"]
```

| Etapa | Quem faz | Onde está explicado |
|---|---|---|
| O site manda os quatro campos, sempre preenchidos | `GET api/broadcast/settings` | [Hub e detecção de partida](02-hub-e-deteccao-de-partida.md#o-plano-de-transmissão-o-que-o-site-manda-fazer) |
| O que faltar no plano sai de `Stream:Capture:Video` | `BroadcastPlan.VideoOr` | A mesma página |
| Cada número é preso entre um mínimo e um máximo (640x360 a 3840x2160, 15 a 60 quadros, 500 a 51000 kbit/s), desde 2026-12-24 | `BroadcastPlan.VideoOr` | [Os limites do vídeo](02-hub-e-deteccao-de-partida.md#o-plano-de-transmissão-o-que-o-site-manda-fazer), na mesma seção |
| O vídeo é escolhido **uma vez** por transmissão | `StreamDirector.IdleAsync` | [Diretor da sessão](07-diretor-da-sessao.md#o-vídeo-da-transmissão) |
| O mesmo objeto abre o jogo e inicia a captura | `GameClient.Start`, `CaptureEncoder.Start` | [Cliente do jogo](03-cliente-do-jogo.md) e esta página |

O mesmo objeto nos dois lados é o ponto central: a janela do jogo e o retângulo que o `ffmpeg` lê **precisam** ter o mesmo tamanho. Por isso uma mudança no site nunca vale para uma transmissão no ar.

## `SegmentDirectory`: a pasta e os nomes

Arquivo: [`Capture/SegmentDirectory.cs`](../../src/L4D2MatchStream/Capture/SegmentDirectory.cs)

```csharp
public class SegmentDirectory(CaptureSettings settings)
{
    private int run;

    public void Clear()
    {
        Directory.CreateDirectory(settings.Directory);

        foreach (var file in Files())
            File.Delete(file);
    }

    public string NextPattern()
    {
        run++;

        var name = run.ToString(AppConsts.RunFormat) + AppConsts.SegmentNumberPattern;

        return Path.Combine(settings.Directory, name);
    }

    public IReadOnlyList<string> Files()
    {
        var files = Directory.GetFiles(settings.Directory, AppConsts.SegmentSearchPattern);

        Array.Sort(files, StringComparer.Ordinal);

        return files;
    }

    public string Newest()
    {
        var files = Files();

        if (files.Count == 0)
            return string.Empty;

        return files[^1];
    }
}
```

| Método | O que faz | Quem chama |
|---|---|---|
| `Clear()` | Cria a pasta se não existir e apaga todo `*.ts` | `DelayedPublisher.Start`, no começo de cada transmissão |
| `NextPattern()` | Soma 1 ao número da execução e devolve o **molde** do nome dos arquivos | `CaptureEncoder.Start`, cada vez que um `ffmpeg` de captura é iniciado |
| `Files()` | Lista os `*.ts`, em ordem | `DelayedPublisher`, a cada varredura; `Newest()` |
| `Newest()` | O último da lista, ou vazio | `CaptureEncoder.IsCapturing` |

### Os nomes dos segmentos

Três constantes definem o formato:

```csharp
public const string RunFormat = "D4";                  // execução com 4 dígitos
public const int RunDigits = 4;
public const string SegmentNumberPattern = "-%06d.ts"; // número do segmento com 6 dígitos
public const string SegmentSearchPattern = "*.ts";
```

Um nome tem duas partes:

```text
0001-000042.ts
└┬─┘ └──┬─┘
 │      └── número do segmento: quem preenche é o ffmpeg (o %06d do molde), começando em 000000
 └── número da execução ("run"): quem preenche é o programa, +1 a cada ffmpeg de captura iniciado
```

`NextPattern()` devolve, por exemplo, `/var/lib/match-stream/buffer/0001-%06d.ts`. O `%06d` **não** é trocado pelo programa: vai assim para o `ffmpeg`, que o substitui pelo número de cada segmento.

Por que dois números?

| Parte | Para quê |
|---|---|
| **Segmento** (`000042`) | Ordem dentro de uma mesma captura |
| **Execução** (`0001`) | Se a captura morrer e for reiniciada no meio da transmissão, o `ffmpeg` novo recomeça a numeração em `000000`. Sem o prefixo, ele escreveria por cima dos arquivos que ainda esperam o atraso. Com o prefixo, os novos são `0002-000000.ts`, `0002-000001.ts`... |

E por que zeros à esquerda? Porque `Files()` ordena por **texto** (`StringComparer.Ordinal`). Com largura fixa, a ordem do texto é a ordem do tempo: `0001-000009` < `0001-000010` < `0002-000000`. Sem os zeros, `10` viria antes de `9`.

O número da execução tem um terceiro uso, na próxima página: quando ele muda de um segmento para o seguinte, o publicador fecha o seu `ffmpeg` e abre outro. O método `Segment.Run()` lê os 4 primeiros caracteres do nome (`RunDigits`).

> ⚠️ **Atenção.** O contador `run` vive na memória e nunca volta a zero enquanto o processo vive. Ele não é limpo entre transmissões, e não precisa: `Clear()` apaga os arquivos antigos no começo de cada uma.

## A linha de comando do `ffmpeg`, peça a peça

Arquivo: [`Capture/CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs), método `Start`:

```csharp
public void Start(VideoFormat video)
{
    process?.Dispose();

    hasHud = !refusesTheHud && hud.Start(video);
    segmentBefore = directory.Newest();

    var frame = new HudFrame(video);
    string[] hudInput = hasHud ? settings.HudInputArguments : [];
    var videoArguments = hasHud ? settings.HudVideoArguments : settings.VideoArguments;
    var seconds = settings.SegmentSeconds.ToString(CultureInfo.InvariantCulture);
    var keyFrames = string.Format(CultureInfo.InvariantCulture, AppConsts.KeyFrameExpression, seconds);

    string[] arguments =
    [
        .. AppConsts.FfmpegQuietArguments,     // (1)
        .. settings.InputArguments.Select(video.Fill),      // (2)
        .. hudInput.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),          // (2) só com a HUD
        .. videoArguments.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),    // (3)
        .. settings.EncoderArguments.Select(video.Fill),    // (3)
        "-force_key_frames",                   // (4)
        keyFrames,
        .. AppConsts.SegmentArguments,         // (5)
        seconds,
        directory.NextPattern()                // (6)
    ];

    var start = new ProcessStartInfo(settings.FfmpegPath, arguments)
    {
        UseShellExecute = false,
        RedirectStandardInput = true           // (7)
    };

    process = Process.Start(start);
    progressedAt = time.GetUtcNow();           // (8)
    lastSegment = string.Empty;

    logger.LogInformation("The capture was started at {Width}x{Height}, {FramesPerSecond} frames per second and {Bitrate} kbps.", video.Width, video.Height, video.FramesPerSecond, video.BitrateInKbps);
}
```

`.Select(video.Fill)` passa cada argumento das listas da configuração pelo `Fill`: é ali que `{width}x{height}` vira `1920x1080`. Os argumentos fixos do programa, (1), (4) e (5), não passam.

As três primeiras linhas e as duas listas com `frame.Fill` são de 2026-12-30, da HUD da transmissão ([A HUD da transmissão](14-hud-da-transmissao.md)). `hud.Start(video)` desenha a primeira imagem da HUD e diz se há HUD nesta captura. Com ela, a imagem entra como mais uma entrada do `ffmpeg` (`HudInputArguments`) e a lista `HudVideoArguments` a põe sobre o jogo; sem ela, vale a lista `VideoArguments`, que só clareia a imagem. O `frame.Fill` troca os três marcadores da HUD: `{hudImage}`, `{hudHeight}` e `{hudTopHeight}`. O `refusesTheHud` e o `segmentBefore` estão em [Parar a captura](#parar-a-captura-a-tecla-q).

`new ProcessStartInfo(settings.FfmpegPath, arguments)` recebe o executável e a **lista** de argumentos de uma vez (desde 2026-12-24; antes havia `FileName = ...` e um `foreach` com `start.ArgumentList.Add(argument)`). O efeito é o mesmo: esse construtor preenche a `ArgumentList`, e cada item chega ao `ffmpeg` como um argumento inteiro, sem regra de aspas ou de espaços. O `GameClient` continua com o `foreach`, porque troca os marcadores de cada argumento dentro do laço ([Cliente do jogo](03-cliente-do-jogo.md)).

Com os valores da imagem ([`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json)), o vídeo padrão do site (1080p a 60, 12000 kbit/s) e na primeira execução, o comando que roda, com a HUD, é este (quebrado em linhas para leitura; sem a HUD, as duas linhas dela dão lugar a `-vf eq=gamma=1.45`):

```text
ffmpeg
  -hide_banner -loglevel warning -nostats                                        (1) fixo
  -thread_queue_size 1024 -f pulse -i stream.monitor                             (2) configuração: som
  -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1920x1080
      -draw_mouse 0 -i :0                                                        (2) configuração + site: tela
  -thread_queue_size 1 -f image2 -loop 1 -framerate 10 -video_size 1920x372
      -pixel_format bgra -c:v rawvideo -i /dev/shm/hud.raw                       (2) configuração + programa: a imagem da HUD
  -filter_complex [1:v]format=yuv420p,eq=gamma=1.45[game];
      [2:v]format=yuva420p,split[first][second];
      [first]crop=iw:272:0:0[top];[second]crop=iw:ih-272:0:272[bottom];
      [game][top]overlay=0:0[upper];
      [upper][bottom]overlay=0:main_h-overlay_h[video]
      -map [video] -map 0:a                                                      (3) configuração + programa: brilho e HUD
  -c:v h264_nvenc -preset p6 -g 120 -forced-idr 1
      -b:v 12000k -maxrate 12000k -bufsize 24000k -pix_fmt yuv420p               (3) configuração + site: vídeo
  -c:a aac -b:a 160k -ar 48000                                                   (3) configuração: som
  -force_key_frames expr:gte(t,n_forced*2)                                       (4) programa
  -f segment -segment_format mpegts
      -segment_format_options mpegts_flags=+initial_discontinuity
      -segment_time 2                                                            (5) fixo + SegmentSeconds
  /var/lib/match-stream/buffer/0001-%06d.ts                                      (6) SegmentDirectory
```

Metade da linha vem da **configuração** (o que depende da máquina: de onde capturar, com que codificador) e metade do **programa** (o que o resto do código pressupõe: segmentos MPEG-TS de duração fixa, com aquele nome). Desde 2026-12-24 há uma terceira origem: quatro números da metade da configuração vêm do **site** (o tamanho, os quadros por segundo, a taxa e a janela dela).

### (1) Silêncio: `AppConsts.FfmpegQuietArguments`

| Argumento | Efeito |
|---|---|
| `-hide_banner` | Não imprime o cabeçalho de versão e bibliotecas |
| `-loglevel warning` | Só avisos e erros |
| `-nostats` | Sem a linha de progresso que se atualiza várias vezes por segundo |

O programa não redireciona a saída do `ffmpeg`. O que ele imprimir vai para a mesma saída do programa, isto é, para o log do contêiner. Com esses três argumentos, só aparece ali o que merece atenção.

### (2) As entradas: `Stream:Capture:InputArguments`

| Argumento | Efeito |
|---|---|
| `-f pulse -i stream.monitor` | Entrada de **som**: o monitor do dispositivo de saída virtual `stream` do PulseAudio, onde o jogo toca |
| `-f x11grab -i :0` | Entrada de **vídeo**: a tela virtual `:0` |
| `-framerate {framesPerSecond}` | Quantas vezes por segundo ler a tela: 30 ou 60, do site |
| `-video_size {width}x{height}` | O tamanho da área capturada, a partir do canto superior esquerdo da tela. É o tamanho da janela do jogo, que abre nesse canto. Em 1080p é a tela inteira; em 720p, um pedaço dela |
| `-draw_mouse 0` | Não desenha o ponteiro do mouse |
| `-thread_queue_size 1024` (em cada entrada) | Aumenta a fila de pacotes entre a leitura da entrada e o resto do `ffmpeg` |
| `-f image2 -loop 1 -framerate 10 -video_size {width}x{hudHeight} -pixel_format bgra -c:v rawvideo -i {hudImage}` (`Stream:Capture:HudInputArguments`, só com a HUD) | A terceira entrada, desde 2026-12-30: a imagem da HUD, um arquivo de pixels sem compressão que o programa reescreve quando algo muda e que o `ffmpeg` relê 10 vezes por segundo ([A HUD da transmissão](14-hud-da-transmissao.md#o-caminho-dos-dados)) |

> ⚠️ **Atenção: a ordem das entradas foi aprendida do jeito difícil.** Com o vídeo declarado **antes** do som, o `ffmpeg` duplicava e descartava cerca de 20% dos quadros assim que o som entrava. Com o **som antes do vídeo** e `-thread_queue_size 1024` nas duas entradas: zero quadros duplicados, 60 quadros por segundo. Não troque a ordem. O caso está contado em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

### (3) Os codificadores: `Stream:Capture:EncoderArguments`

| Argumento | Efeito |
|---|---|
| `-vf eq=gamma=1.45` (`Stream:Capture:VideoArguments`, sem a HUD) | Clareia a imagem antes de comprimir: os tons escuros sobem e os claros quase não mudam (`1.0` não muda nada). O jogo roda em janela numa tela virtual, onde o brilho do próprio jogo (`mat_monitorgamma`) não altera o que é capturado, e os mapas noturnos saíam escuros demais na live. Escolhido em 2026-12-26, numa transmissão de verdade. Até 2026-12-30 era o primeiro item de `EncoderArguments` |
| `-filter_complex ... -map [video] -map 0:a` (`Stream:Capture:HudVideoArguments`, com a HUD) | O mesmo clareamento, só na imagem do jogo, e depois as duas faixas da HUD por cima: a do alto em cima, a outra embaixo. Os dois `-map` dizem o que sai: o vídeo do filtro e o som da entrada 0 |
| `-c:v h264_nvenc` | Vídeo em H.264, comprimido **pela placa de vídeo** (NVENC) |
| `-preset p6` | Perto do fim da escala do NVENC, que vai de `p1` (mais rápido) a `p7` (melhor qualidade). Era `p4` até 2026-12-24. Na medição, o `p6` custou o mesmo à placa e rendeu o que o `p4` só dava com cerca de 900 kbit/s a mais |
| `-g 120` | No máximo 120 quadros entre dois quadros-chave. A 60 quadros por segundo, **2 segundos**. A 30, seriam 4 segundos; o corte continua a cada 2, pelo item (4) |
| `-forced-idr 1` | Quando um quadro-chave é forçado, ele sai como IDR: um quadro a partir do qual dá para começar a decodificar sem nada do que veio antes |
| `-b:v {videoBitrate}k -maxrate {videoBitrate}k -bufsize {videoBuffer}k` | A taxa de vídeo e o teto, iguais, do site (12 Mbit/s no padrão), e a janela de dois segundos em que o teto é conferido |
| `-pix_fmt yuv420p` | O formato de cor que os reprodutores esperam |
| `-c:a aac -b:a 160k -ar 48000` | Som em AAC, 160 kbit/s, 48 kHz |

Por que 1080p, 60 quadros, 12000 kbit/s e `p6`: as medições estão em [Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24).

### (4) Quadro-chave a cada segmento: `-force_key_frames`

```csharp
public const string KeyFrameExpression = "expr:gte(t,n_forced*{0})";
```

Com `SegmentSeconds = 2`, o argumento fica `expr:gte(t,n_forced*2)`. É uma expressão que o `ffmpeg` avalia para **cada quadro**:

| Símbolo | Significado |
|---|---|
| `t` | O instante do quadro, em segundos |
| `n_forced` | Quantos quadros-chave já foram forçados |
| `gte(a,b)` | "a é maior ou igual a b" |

Leitura: "force um quadro-chave quando o tempo alcançar `n_forced × 2`". No início `n_forced = 0`, então força em `t = 0`. Depois `n_forced = 1`: força em `t ≥ 2`. Depois em `t ≥ 4`, `6`, `8`... O resultado é um quadro-chave **exatamente** a cada 2 segundos.

### (5) Cortar em arquivos: `AppConsts.SegmentArguments`

```csharp
public static readonly string[] SegmentArguments =
    ["-f", "segment", "-segment_format", "mpegts", "-segment_format_options", "mpegts_flags=+initial_discontinuity", "-segment_time"];
```

| Argumento | Efeito |
|---|---|
| `-f segment` | Em vez de um arquivo só, escreve uma **sequência** de arquivos |
| `-segment_format mpegts` | Cada arquivo é um MPEG-TS: um formato feito para ser transmitido em pedaços, que podem ser colados um atrás do outro e lidos de um fluxo |
| `-segment_format_options mpegts_flags=+initial_discontinuity` | Marca o começo de cada arquivo como uma descontinuidade, para o leitor não estranhar a emenda entre um arquivo e o seguinte |
| `-segment_time 2` | Duração-alvo de cada arquivo. O `2` é o `seconds` que o código acrescenta logo depois da lista fixa |

### Por que quadro-chave e segmento precisam andar juntos

O segmentador só pode cortar **num quadro-chave**: cada arquivo tem que começar com um quadro que se decodifica sozinho. Então `-segment_time 2` é um pedido ("corte perto dos 2 s"), e quem decide onde o corte é possível são os quadros-chave.

| Quadros-chave | `-segment_time` | Resultado |
|---|---|---|
| A cada 2 s | 2 | Arquivos de 2 s. É o que o programa pressupõe |
| A cada 5 s | 2 | Arquivos de **5 s** (veja o 🧪 abaixo) |

O programa pressupõe arquivos de `SegmentSeconds` em dois lugares: no ritmo de envio do publicador e na precisão do atraso ([Atraso e publicação](05-atraso-e-publicacao.md)). Por isso existem **duas** garantias sobrepostas: o `-g 120` da configuração e o `-force_key_frames` do programa. Com 30 quadros por segundo escolhidos no site, só a segunda vale: o `-g 120` passa a significar 4 segundos, e quem põe o quadro-chave a cada 2 é o `-force_key_frames`, que conta tempo. E é por isso que o README avisa: o intervalo entre quadros-chave em `EncoderArguments` precisa ser igual a `SegmentSeconds`.

### (7) e (8) O que o programa guarda

| Trecho | Para quê |
|---|---|
| `RedirectStandardInput = true` | O programa fica com a ponta de escrita da entrada padrão do `ffmpeg`. É por ela que a captura é parada |
| `progressedAt = time.GetUtcNow()` | Marca "a captura progrediu agora", para a detecção de travamento começar a contar daqui |
| `lastSegment = string.Empty` | Ainda não viu nenhum arquivo desta execução |
| `process?.Dispose()` (no início) | Solta o objeto de um processo anterior, se ainda houver um. Não mata nada: quem para é o `StopAsync` |

## Captura travada: `IsCapturing`

Um processo pode estar **vivo e parado**: a entrada de vídeo sumiu, o codificador travou. Olhar só "o processo existe?" não basta.

```csharp
public bool IsCapturing()
{
    if (process is not { HasExited: false })      // (1)
        return false;

    var now = time.GetUtcNow();
    var newest = directory.Newest();              // (2)

    if (newest != lastSegment)                    // (3)
    {
        lastSegment = newest;
        progressedAt = now;
    }

    return now - progressedAt < AppConsts.CaptureStallTimeout;   // (4)
}
```

| # | Trecho | O que faz |
|---|---|---|
| 1 | `process is not { HasExited: false }` | Sem processo, ou processo terminado: não está capturando |
| 2 | `directory.Newest()` | O nome do arquivo mais novo da pasta |
| 3 | `if (newest != lastSegment)` | O arquivo mais novo **mudou** desde a última olhada: houve progresso. Anota o nome e a hora |
| 4 | `now - progressedAt < 15 s` | Capturando = o último progresso foi há menos de 15 segundos (`CaptureStallTimeout`) |

A ideia: uma captura saudável cria um arquivo novo a cada 2 s. Se o arquivo mais novo é o mesmo há 15 s, algo parou.

O método **tem memória** (`lastSegment`, `progressedAt`) e só é chamado pelo diretor a cada `CheckInterval` (15 s). Na prática ele responde à pergunta: "o arquivo mais novo é o mesmo da verificação anterior?".

| Situação | Processo | Arquivo mais novo desde a última verificação | `IsCapturing()` | O diretor faz |
|---|---|---|---|---|
| Captura saudável | Vivo | Mudou | `true` | Nada |
| Acabou de iniciar, ainda sem arquivo (menos de 15 s) | Vivo | Vazio, como antes | `true` | Nada |
| Iniciou e nunca produziu arquivo (15 s ou mais) | Vivo | Vazio, como antes | `false` | Para e inicia de novo |
| Travou no meio | Vivo | O mesmo | `false` | Para e inicia de novo |
| O `ffmpeg` morreu | Terminado | — | `false` | Para e inicia de novo |

Reiniciar significa `StopAsync` + `Start`: um `ffmpeg` novo, com o número de execução seguinte (`0002-...`). Os arquivos da execução anterior continuam na fila, esperando o atraso; nada do que já foi capturado se perde.

## Parar a captura: a tecla `q`

```csharp
public async Task StopAsync(CancellationToken cancellationToken)
{
    if (process is null)
        return;

    // A capture that wrote nothing with the HUD may be refusing it, and would go on refusing it at every new start.
    var isStuck = process.HasExited || time.GetUtcNow() - progressedAt >= AppConsts.CaptureStallTimeout;

    if (hasHud && isStuck && directory.Newest() == segmentBefore)
    {
        refusesTheHud = true;

        logger.LogWarning("The capture wrote nothing with the HUD: the next one goes without it.");
    }

    if (!process.HasExited)
    {
        await process.StandardInput.WriteAsync(AppConsts.EncoderQuitKey);     // (1) "q"
        await process.StandardInput.FlushAsync(cancellationToken);
        await process.WaitForExitOrKillAsync(AppConsts.FfmpegExitTimeout, cancellationToken);   // (2) e (3)
    }

    process.Dispose();
    process = null;

    hud.Stop();

    logger.LogInformation("The capture was stopped.");
}
```

A espera e a morte estão num método de extensão, em [`Extensions/ProcessExtensions.cs`](../../src/L4D2MatchStream/Extensions/ProcessExtensions.cs), um dos três arquivos da pasta `Extensions`:

```csharp
public static async Task WaitForExitOrKillAsync(this Process process, TimeSpan timeout, CancellationToken cancellationToken)
{
    using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    waiting.CancelAfter(timeout);                                             // (2) 10 s

    try
    {
        await process.WaitForExitAsync(waiting.Token);
    }
    catch (OperationCanceledException)
    {
        // Whoever asked may have given up before the time was over: the program is closed then too, so it is never left running with nobody waiting for it.
        process.Kill(true);                                                   // (3)

        cancellationToken.ThrowIfCancellationRequested();                     // (4)
    }
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | Escreve `q` na entrada padrão | É a tecla com que se encerra o `ffmpeg` quando ele roda num terminal | O `ffmpeg` **termina o arquivo em andamento do jeito certo** e sai. O último segmento fica completo e utilizável |
| 2 | Espera até 10 s | `FfmpegExitTimeout`, passado como `timeout` | O mesmo "cancelamento com dois motivos" do [cliente do jogo](03-cliente-do-jogo.md): o `waiting` cancela pelo prazo **ou** pela desistência de quem chamou (a parada do programa). Aqui o `catch` não tem filtro: apanha os dois |
| 3 | `Kill(true)` | Se não saiu em 10 s, **ou se quem esperava desistiu antes**, mata | Aqui o último arquivo pode ficar cortado. Antes desta mudança o `catch` só apanhava o prazo: quando quem chamou desistia, o `ffmpeg` não era morto nem esperado, e ficava rodando sem ninguém |
| 4 | `ThrowIfCancellationRequested()` | Se foi quem chamou que desistiu, o cancelamento é lançado de novo, depois de matar | Quem chamou segue como seguia: nada novo é iniciado depois de uma parada cancelada |

Até 2026-12-24 essas linhas estavam escritas duas vezes, iguais: aqui e no `StopAsync` do publicador ([Atraso e publicação](05-atraso-e-publicacao.md)). O método de extensão é a mesma lógica num lugar só, e os dois o chamam com o mesmo `FfmpegExitTimeout`. Tem três testes unitários, em [`Extensions/ProcessExtensionsTests.cs`](../../tests/L4D2MatchStream.Tests/Extensions/ProcessExtensionsTests.cs), com um programa do sistema no lugar do `ffmpeg` (`findstr` no Windows, `cat` no Linux): o programa que fecha a tempo é deixado fechar (`AProgramThatClosesInTimeIsLeftToClose`), o que demora é morto (`AProgramThatTakesTooLongIsClosed`), e o programa é morto quando quem esperava desiste (`AProgramIsClosedWhenWhoeverWaitsForItGivesUp`). As linhas do prazo são as mesmas que os testes do contêiner e da máquina exercitaram quando estavam escritas nas duas classes; depois da mudança, esses testes não foram repetidos para esta página. O ramo de quem desiste **só foi visto nos testes unitários**: nem no contêiner, nem numa transmissão.

**A captura que não grava nada com a HUD (2026-12-30).** O `Start` guarda em `segmentBefore` o arquivo mais novo da pasta. Se, na hora de parar, a captura tinha a HUD, está parada (o processo saiu, ou o último progresso foi há 15 s ou mais) e o arquivo mais novo ainda é aquele, ela não gravou nada: o programa marca `refusesTheHud`, e as capturas seguintes vão sem a HUD, até o contêiner ser reiniciado. Sem isso, um `ffmpeg` que recusasse a entrada ou o filtro da HUD seria reiniciado para sempre, e a partida ficaria sem transmissão. O `hud.Stop()` faz o programa parar de desenhar ([A HUD da transmissão](14-hud-da-transmissao.md#quando-algo-falha)).

É o mesmo desenho do fechamento do jogo: **pedir primeiro, matar depois**. O pedido importa por um motivo concreto: o último segmento contém os segundos finais da partida, e eles ainda vão ao ar um minuto depois.

Uma tecla tem outra vantagem sobre um sinal do sistema operacional: funciona igual no Linux e no Windows. A captura foi testada nos dois (o desenvolvimento foi no Windows; a produção é no contêiner Linux).

## Quanto disco isso usa

Uma conta, não uma medição, e ela depende da taxa escolhida no site. Com 6.000 kbit/s de vídeo + 160 kbit/s de som (720p a 60): cerca de 770 kB por segundo, **1,5 MB** por segmento de 2 s e, com o atraso de 1 minuto, uns 30 segmentos: cerca de **46 MB**, estáveis durante toda a transmissão. Com 12.000 kbit/s (1080p a 60, o padrão do site): cerca de 1,5 MB por segundo, **3 MB** por segmento e cerca de **91 MB** na pasta. A pasta só cresce além disso se o envio parar (página seguinte).

Na imagem, a pasta é `/var/lib/match-stream/buffer`, dentro do próprio contêiner (não é um volume). Ela é esvaziada no começo de cada transmissão.

## 🧪 Experimente

Os experimentos usam o `ffmpeg` instalado no seu computador. No lugar da tela e do som entram uma imagem de teste e um tom; no lugar do NVENC, o `libx264` (para rodar sem placa NVIDIA). O resto da linha é **idêntico** ao que o programa monta.

**1. Gere 10 segundos em segmentos de 2 s.** Numa pasta vazia (Bash):

```bash
mkdir -p buffer
ffmpeg -hide_banner -loglevel warning -nostats \
  -f lavfi -i "sine=frequency=440:sample_rate=48000" \
  -f lavfi -i "testsrc=size=1280x720:rate=60" -t 10 \
  -c:v libx264 -preset veryfast -g 120 -b:v 6000k -maxrate 6000k -bufsize 12000k -pix_fmt yuv420p \
  -c:a aac -b:a 160k -ar 48000 \
  -force_key_frames "expr:gte(t,n_forced*2)" \
  -f segment -segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity -segment_time 2 \
  "buffer/0001-%06d.ts"

for f in buffer/*.ts; do echo "$f $(ffprobe -v error -show_entries format=start_time,duration -of csv=p=0 "$f")"; done
```

Saída real (2026-12-23, ffmpeg 8.1.2): cinco arquivos, e para cada um o instante inicial e a duração.

```text
buffer/0001-000000.ts 1.412000,2.021333
buffer/0001-000001.ts 3.417333,2.016000
buffer/0001-000002.ts 5.401333,2.032000
buffer/0001-000003.ts 7.406667,2.026666
buffer/0001-000004.ts 9.412000,2.021333
```

Cada arquivo dura 2 s e começa 2 s depois do anterior. (O primeiro não começa em zero porque o MPEG-TS acrescenta um deslocamento inicial.) Os arquivos têm cerca de 480 kB, bem menos que a conta acima: a imagem de teste é muito mais fácil de comprimir do que um jogo.

**2. Quebre a regra do quadro-chave.** Apague a linha do `-force_key_frames`, troque `-g 120` por `-g 300` (um quadro-chave a cada 5 s) e escreva em outra pasta. Saída real:

```text
b2/0001-000000.ts 1.412000,5.021333
b2/0001-000001.ts 6.404000,5.029333
```

Pediu-se `-segment_time 2` e saíram dois arquivos de **5 segundos**. O segmentador esperou o quadro-chave.

**3. Veja os segmentos de verdade no teste do contêiner.** Com Docker:

```bash
cd tests/container
docker compose up --build -d
docker compose exec stream ls -l /var/lib/match-stream/buffer
```

Repita o `ls` algumas vezes: os números crescem e, depois do primeiro minuto, os mais antigos somem (foram enviados). O roteiro é o do README; não foi repetido nesta data. Esse teste usa um [arquivo de configuração próprio](../../tests/container/appsettings.json), com `libx264` a 30 quadros por segundo e a hora da captura escrita na imagem. Encerre com `docker compose down`.

Desde 2026-12-24 a captura só começa quando o jogo responde ao `getpos` com uma posição; o jogo de mentira desse teste responde. Na execução daquele dia, com o programa de hoje, o log chegou a `The capture was started.` 15 s depois de o "jogo" ser aberto; a pasta de buffer não foi listada nessa execução ([O que foi testado](../05-testes/01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos)).

## Por que foi feito assim

| Decisão (visível no código ou na ficha do projeto) | O que ela traz |
|---|---|
| **Um** `ffmpeg` para tela + som + compressão + corte | Um processo só para vigiar. Som e imagem saem sincronizados do mesmo lugar |
| Compressão **na placa de vídeo** (`h264_nvenc`) | A CPU fica para o jogo. A placa é a mesma que desenha o jogo |
| Segmentos **MPEG-TS** de duração fixa, começando em quadro-chave | Cada arquivo se decodifica sozinho e pode ser colado no seguinte sem recodificar. É o que permite o atraso "sem recodificar" da próxima página |
| Entradas e codificadores **na configuração**; segmentação **no código** | Trocar de codificador ou de tela não exige recompilar. Já o formato dos segmentos é um contrato com o publicador: mexer nele por configuração quebraria o programa |
| Execução no nome do arquivo | Reiniciar a captura não sobrescreve o que ainda está na fila |
| Detectar travamento por "arquivo novo apareceu?" | Mede o que interessa (está saindo vídeo?), e não um sintoma (o processo existe?) |
| Parar com `q` | O último segmento é fechado corretamente; funciona igual em Linux e Windows |

A ficha de fatos registra um caminho descartado nesta área, e é sobre a ordem das entradas: **vídeo antes do som** foi abandonado por duplicar e perder quadros.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O `ffmpeg` não existir no caminho configurado? | `Process.Start` lança uma exceção dentro do `GoLiveAsync`, depois de a transmissão já ter sido criada e de o publicador ter sido iniciado. O diretor continua em `Starting` e tenta tudo de novo na verificação seguinte. Na imagem o `ffmpeg` está instalado; o caso não foi testado |
| A placa de vídeo não aceitar o NVENC? | O `ffmpeg` termina com erro logo depois de iniciar. `IsCapturing()` devolve `false` na verificação seguinte e o diretor reinicia, a cada 15 s, indefinidamente. O erro do `ffmpeg` aparece no log do contêiner |
| A tela virtual ou o som não existirem? | Igual ao caso acima: o `ffmpeg` sai com erro e é reiniciado a cada verificação |
| A captura reiniciada (execução 2) também não produzir nada? | Na primeira verificação depois do reinício, o arquivo mais novo da pasta é o último da execução 1, que é diferente de "vazio": conta como progresso. Só na verificação seguinte o travamento é percebido. A detecção leva duas verificações em vez de uma (leitura do código, não testado) |
| Eu mudar `SegmentSeconds` para 4 sem mexer no `-g`? | O `-force_key_frames` passa a forçar a cada 4 s, mas o `-g 120` continua criando um quadro-chave a cada 2 s. O `-segment_time 4` corta de 4 em 4 s. Funciona, com quadros-chave sobrando. O caso ruim é o inverso: quadros-chave **mais espaçados** que o segmento |
| O disco encher? | O `ffmpeg` falha ao escrever e sai; o diretor o reinicia e ele falha de novo. Nada no programa mede espaço livre |
| A transmissão durar muitas horas? | Uma execução comporta 1.000.000 de segmentos com 6 dígitos: cerca de 23 dias a 2 s cada. O uso contínuo por muitas horas **não foi testado** |
| Alguém apagar arquivos da pasta durante a transmissão? | Os segundos apagados nunca vão ao ar. Se o apagado for o arquivo que o publicador está prestes a ler, a leitura falha (próxima página) |
| O programa parar com a captura ligada? | O diretor chama `StopAsync`: tecla `q`, espera de até 10 s, e mata se preciso |

## Testes do módulo

O `SegmentDirectory` **não tem teste unitário** próprio: mexe em arquivos (os testes do `CaptureEncoder` usam um de verdade, numa pasta temporária). O `CaptureEncoder`, que inicia processos, tem seis testes, com um script no lugar do `ffmpeg`. O `VideoFormat`, que é só texto que entra e texto que sai, tem três. O que existe:

| Onde | O que exercita |
|---|---|
| [`Capture/VideoFormatTests.cs`](../../tests/L4D2MatchStream.Tests/Capture/VideoFormatTests.cs) | Os três testes do `Fill` (2026-12-24): `TheSizeTheFramesAndTheBitrateFillTheirPlaces` (`{width}x{height}` vira `1920x1080`, `{framesPerSecond}` vira `30`, `{videoBitrate}k` vira `9000k`), `TheBufferIsTwoSecondsOfTheBitrate` (`{videoBuffer}k` vira `18000k` com 9000 kbit/s) e `AnArgumentWithNoPlaceStaysAsItIs` |
| [`Capture/CaptureEncoderTests.cs`](../../tests/L4D2MatchStream.Tests/Capture/CaptureEncoderTests.cs) | Os seis testes do `CaptureEncoder` de verdade, com um script no lugar do `ffmpeg` (ele grava os argumentos com que foi iniciado e espera uma tecla, como o `ffmpeg` espera o `q`), uma pasta temporária e um `FakeTimeProvider`. A captura que não grava nada por 15 s não está capturando, e um segmento novo recomeça a contagem (`ACaptureThatWritesNothingForAWhileIsNotCapturing`). A captura cujo programa fechou e a que foi parada não estão capturando (`ACaptureWhoseProgramClosedIsNotCapturing`, `ACaptureThatWasStoppedIsNotCapturing`). A captura iniciada de novo leva o vídeo pedido (`1280x720`, `6000k`) e grava a execução `0002` (`ACaptureStartedAgainHasThePictureAskedAndWritesAnotherRunOfSegments`). A que não gravou nada com a HUD vai sem ela na vez seguinte, e a que gravou continua com ela (`ACaptureThatWroteNothingWithTheHudGoesWithoutItTheNextTime`, `ACaptureThatWroteWithTheHudKeepsItTheNextTime`) |
| [`Fakes/FakeCaptureEncoder.cs`](../../tests/L4D2MatchStream.Tests/Fakes/FakeCaptureEncoder.cs) | **Substitui** a captura nos testes do diretor. Tem um interruptor `Capturing`, conta os `Start` e guarda o `VideoFormat` de cada um; `FailsToStart` e `FailsToStop` fazem o início ou a parada lançar um erro |
| `StreamDirectorTests.TheGameAndTheCaptureUseThePictureOfThePlan` | Com os dublês: o jogo e a captura recebem o **mesmo** `VideoFormat`, o do plano |
| `StreamDirectorTests.ACaptureThatStoppedIsStartedAgain` | Com o dublê: se `IsCapturing()` devolve `false`, o diretor inicia a captura de novo (`Starts` passa de 1 para 2) |
| `StreamDirectorTests.TheBroadcastStartsWhenTheGameJoinsTheServer` | A captura só é iniciada quando o jogo entra no servidor (`Encoder.Starts == 1`) |
| `SegmentQueueTests.TheRunOfASegmentIsTheStartOfItsName` | O único teste que toca no **formato do nome**: de `0007-000012.ts`, a execução é `0007` |
| Teste do contêiner ([`tests/container/`](../../tests/container/)) | A captura de verdade, com `libx264`, tela e som virtuais (rodado em 2026-12-23; em 2026-12-24, com o programa de hoje, até o começo da captura) |
| Teste ponta a ponta | A captura de verdade com o jogo e o NVENC: H.264 1280x720 + AAC 48 kHz com o som do jogo ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)) |
| Desenvolvimento no Windows | "Capture, delay of one minute, end of the match, game or capture that stops: Tested on Windows against a local RTMP server" (README) |

```bash
dotnet test --filter "Name=ACaptureThatStoppedIsStartedAgain|Name=TheRunOfASegmentIsTheStartOfItsName"
```

O que **não** tem teste automático: a **ordem** dos argumentos na linha de comando que o `Start` monta (os testes de `CaptureEncoderTests` conferem que os pedaços estão lá, não a ordem deles). Ela só foi exercitada com o `ffmpeg` de verdade. A detecção de travamento (`IsCapturing`), que também só tinha sido exercitada assim, tem teste unitário agora. A linha de comando com os marcadores preenchidos foi rodada **à mão** no contêiner de teste, nas medições de 2026-12-24. O `CaptureEncoder` novo rodou dentro do contêiner, numa partida real, pela primeira vez em 2026-12-25, na primeira live de verdade (56 min de gravação no canal). A captura rodou a 60 quadros por segundo, mas a imagem saiu **travando**: o jogo desenhava só cerca de 17 imagens novas por segundo. A causa estava no jogo, não na captura, e a correção (o argumento `+mat_queue_mode 0` na abertura do jogo) foi publicada no mesmo dia ([Imagem e scripts](08-imagem-e-scripts.md)). Com ela, uma captura da tela sem compressão, no contêiner, deu 55 imagens novas por segundo, e num teste em produção com um jogador, por alguns minutos, a imagem ficou entre 53 e 60 ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). A qualidade com que a primeira live saiu no YouTube **não foi registrada**.

## ✅ Autoavaliação

1. De onde vem cada metade do nome `0003-000117.ts`?
   <details><summary>Resposta</summary><code>0003</code> é a execução: o programa soma 1 a cada <code>ffmpeg</code> de captura iniciado (<code>SegmentDirectory.NextPattern</code>). <code>000117</code> é o número do segmento, preenchido pelo próprio <code>ffmpeg</code> no lugar do <code>%06d</code>.</details>
2. Por que os números têm zeros à esquerda?
   <details><summary>Resposta</summary>Porque a lista de arquivos é ordenada como texto (<code>StringComparer.Ordinal</code>). Com largura fixa, a ordem do texto coincide com a ordem do tempo.</details>
3. A imagem tem `-g 120` e o programa acrescenta `-force_key_frames expr:gte(t,n_forced*2)`. O que cada um garante?
   <details><summary>Resposta</summary><code>-g 120</code> limita a distância entre quadros-chave a 120 quadros (2 s a 60 quadros por segundo). <code>-force_key_frames</code> força um quadro-chave nos instantes exatos 0, 2, 4, 6... Juntos garantem que o segmentador possa cortar a cada 2 s. A 30 quadros por segundo, o <code>-g 120</code> vale 4 s e só o <code>-force_key_frames</code> garante o corte.</details>
4. O processo do `ffmpeg` está vivo, mas `IsCapturing()` devolve `false`. O que aconteceu?
   <details><summary>Resposta</summary>O arquivo mais novo da pasta é o mesmo há 15 s ou mais (<code>CaptureStallTimeout</code>): a captura está viva, mas parou de produzir. O diretor a para e inicia outra.</details>
5. Por que a captura é parada com a tecla `q`, e não matando o processo?
   <details><summary>Resposta</summary>Com <code>q</code> o <code>ffmpeg</code> fecha corretamente o segmento em andamento, que contém os últimos segundos da partida e ainda vai ao ar. Matar o processo pode deixar esse arquivo cortado. O <code>Kill</code> só vem se o <code>ffmpeg</code> não sair em 10 s.</details>
6. Qual é o efeito de declarar a tela antes do som em `InputArguments`?
   <details><summary>Resposta</summary>Foi o problema encontrado no projeto: cerca de 20% dos quadros duplicados ou descartados quando o som entrava. A ordem que funciona é som antes da tela, com <code>-thread_queue_size 1024</code> em cada entrada.</details>
