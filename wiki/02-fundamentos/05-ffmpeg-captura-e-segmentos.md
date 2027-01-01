# ffmpeg, captura e segmentos

[← Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md) · [Início](../README.md) · Próximo: [RTMP, YouTube e OAuth →](06-rtmp-youtube-e-oauth.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o `ffmpeg` lê a tela e o som, comprime o vídeo em **H.264** e o áudio em **AAC**, e grava o resultado em arquivos **MPEG-TS** de 2 segundos, cada um começando num **quadro-chave**; como esses arquivos podem ser colados um atrás do outro sem recomprimir nada, o atraso de um minuto da transmissão é só uma fila de arquivos esperando em disco.

## O problema que isso resolve

São dois problemas.

**Tamanho.** Um quadro de 1280x720 com 3 bytes por pixel tem 2.764.800 bytes. A 60 quadros por segundo, são cerca de **166 MB por segundo**, ou 1,3 gigabit por segundo. Ninguém transmite isso. O vídeo precisa ser **comprimido**: nesse tamanho o projeto usa 6 megabits por segundo, umas 220 vezes menos. Em 1920x1080, o padrão do site desde 2026-12-24, a conta sobe para cerca de 373 MB por segundo de vídeo cru, e o projeto usa 12 megabits por segundo: umas 250 vezes menos.

**Atraso.** A live precisa chegar ao público pelo menos um minuto depois do jogo. Segurar um minuto de vídeo **cru** de 1280x720 na memória seriam 10 GB. Segurar vídeo **já comprimido** são uns 46 MB (uns 91 MB em 1080p a 12 megabits). Mas vídeo comprimido não se corta em qualquer lugar, nem todo formato de arquivo aceita ser cortado e colado. Escolher o formato e o ponto de corte certos é o que torna o atraso simples.

## Analogia

> 💡 **Analogia.** Vídeo comprimido funciona como **backup completo e backups incrementais**. De tempos em tempos grava-se um quadro inteiro (o backup completo); entre eles, só o que mudou em relação ao anterior (os incrementais). Para restaurar, você precisa começar de um completo. Um pacote de incrementais sem o completo que veio antes não serve para nada. É por isso que cada segmento precisa **começar** num quadro inteiro.

Onde a analogia deixa de valer: um backup incremental só olha para trás. No vídeo existem quadros que dependem também de quadros **futuros** (os quadros B), e a ordem em que os quadros são gravados no arquivo não é sempre a ordem em que aparecem na tela.

## Como funciona

### O `ffmpeg` em uma figura

O `ffmpeg` é um programa de linha de comando que converte áudio e vídeo. Tudo o que ele faz cabe num encadeamento:

```mermaid
flowchart LR
    I1["Entrada 0<br/>-f pulse -i stream.monitor"]
    I2["Entrada 1<br/>-f x11grab -i :0"]
    E1["Codificador de áudio<br/>-c:a aac"]
    E2["Codificador de vídeo<br/>-c:v h264_nvenc"]
    M["Empacotador (muxer)<br/>-f segment → MPEG-TS"]
    O["0001-000000.ts<br/>0001-000001.ts<br/>..."]
    I1 -- "som cru" --> E1
    I2 -- "quadros crus" --> E2
    E1 -- "AAC" --> M
    E2 -- "H.264" --> M
    M --> O
```

A linha de comando segue a mesma ordem, e a regra que mais confunde é esta: **uma opção vale para o próximo arquivo que aparecer**. O que vem antes de um `-i` configura aquela entrada; o que vem depois de todas as entradas configura a saída.

```
ffmpeg [opções gerais] [opções da entrada 0] -i entrada0 [opções da entrada 1] -i entrada1 [opções da saída] saída
```

### Contêiner × codec

Duas palavras que se misturam o tempo todo:

| | **Codec** | **Contêiner** (formato de arquivo) |
|---|---|---|
| O que é | O jeito de **comprimir** um tipo de mídia | O jeito de **embalar** vídeo, áudio e os tempos de cada pedaço num só fluxo |
| Em C#, lembra | O serializador (JSON, MessagePack): como o dado vira bytes | O envelope que leva vários dados juntos e diz onde cada um começa |
| No projeto | **H.264** para o vídeo, **AAC** para o áudio | **MPEG-TS** nos segmentos em disco, **FLV** no envio |
| Quem faz | Codificador (*encoder*) e decodificador | Empacotador (*muxer*) e desempacotador (*demuxer*) |

A palavra "contêiner" aqui não tem nada a ver com Docker. E é a separação entre os dois que permite ao projeto **trocar a embalagem sem recomprimir**: o mesmo H.264 sai do MPEG-TS e entra no FLV intacto.

### H.264: quadros I, P e B

O H.264 comprime de dois jeitos: dentro de um quadro (como uma foto JPEG) e **entre** quadros (guardando só as diferenças). Disso saem três tipos de quadro:

| Tipo | O que guarda | Tamanho | Depende de |
|---|---|---|---|
| **I** (*intra*) | A imagem inteira | Grande | Ninguém |
| **P** (*predicted*) | A diferença para quadros **anteriores** | Pequeno | Quadros de antes |
| **B** (*bidirectional*) | A diferença para quadros de antes **e de depois** | O menor | Quadros dos dois lados |

Um **GOP** (*group of pictures*) é o trecho que vai de um quadro I até o próximo. Um **quadro-chave** (*keyframe*) é um quadro I por onde um decodificador pode **começar**. No H.264 o nome exato desse quadro é **IDR**: um I que, além de ser completo, garante que nenhum quadro depois dele vai consultar algo de antes.

```mermaid
flowchart LR
    subgraph S1["Segmento 0 (2 s, 120 quadros)"]
        I1["I (IDR)"] --> P1["P"] --> B1["B"] --> B2["B"] --> P2["P"] --> X1["..."]
    end
    subgraph S2["Segmento 1 (2 s, 120 quadros)"]
        I2["I (IDR)"] --> P3["P"] --> B3["B"] --> B4["B"] --> P4["P"] --> X2["..."]
    end
    X1 -. "corte" .-> I2
```

Daí a regra do projeto: **cada segmento começa num quadro-chave**. Um segmento que começasse num P ou num B dependeria de quadros que ficaram no arquivo anterior.

### Taxa de bits

A **taxa de bits** (*bitrate*) é quantos bits por segundo o vídeo comprimido ocupa. Mais bits, mais qualidade e mais banda. O codificador é quem decide, quadro a quadro, quanto gastar; três opções o mantêm na linha:

| Opção | Significado | Valor (1080p a 60, o padrão do site) |
|---|---|---|
| `-b:v 12000k` | Taxa média que o codificador persegue | 12 Mbit/s |
| `-maxrate 12000k` | Teto | 12 Mbit/s |
| `-bufsize 24000k` | O tamanho da "janela" em que o teto é conferido: aqui, dois segundos de vídeo | 24 Mbit |

Com média e teto iguais, a taxa fica quase constante, que é o que uma transmissão ao vivo quer: a banda de envio não tem picos.

Desde 2026-12-24 a taxa não está mais escrita na imagem. Ela é escolhida **no site**, na aba **Transmissão** do servidor de jogo, junto com o tamanho e os quadros por segundo:

| Campo no site | Valores | Padrão |
|---|---|---|
| **Qualidade do vídeo** | 720p (1280x720) ou 1080p (1920x1080) | 1080p |
| **Quadros por segundo** | 30 ou 60 | 60 |
| **Taxa de bits do vídeo, em kbps** | De 2000 a 20000, ou vazio (automática) | Vazio |

Com o campo da taxa vazio, o site escolhe pelo tamanho e pelo ritmo:

| | 30 quadros por segundo | 60 quadros por segundo |
|---|---|---|
| **720p** | 4000 kbit/s | 6000 kbit/s |
| **1080p** | 8000 kbit/s | 12000 kbit/s |

De onde esses números saíram está em [Como a qualidade foi escolhida](#como-a-qualidade-foi-escolhida-2026-12-24). Como eles chegam à linha de comando está em [A linha de comando real](#a-linha-de-comando-real).

### `yuv420p` e AAC, rapidamente

- **`-pix_fmt yuv420p`.** A tela entrega pixels em RGB. O vídeo comprimido usa outro formato: um canal de brilho por pixel e dois canais de cor com **metade da resolução** em cada direção (o olho percebe menos detalhe de cor que de brilho). `yuv420p` é o nome desse formato, e é o que os players e o YouTube esperam de um H.264 comum.
- **AAC.** O codec de áudio. `-c:a aac -b:a 160k -ar 48000` pede AAC a 160 kbit/s com 48.000 amostras por segundo.

### As duas entradas: `pulse` e `x11grab`

Para o `ffmpeg`, uma "entrada" não precisa ser um arquivo. O `-f` antes do `-i` diz **de que tipo** ela é, e alguns tipos são **dispositivos**:

| Entrada | O que lê | O `-i` é |
|---|---|---|
| `-f pulse` | Som de um *source* do PulseAudio | O nome do *source*: `stream.monitor` |
| `-f x11grab` | A imagem de uma tela X | O endereço da tela: `:0` |

As duas peças foram montadas em [Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md). O `x11grab` tem três opções próprias: `-framerate 60` (quantas vezes por segundo ler a tela), `-video_size 1920x1080` (o tamanho do retângulo) e `-draw_mouse 0` (não desenhar o ponteiro do mouse no vídeo).

O retângulo não precisa ser a tela inteira. A tela virtual tem sempre 1920x1080; a janela do jogo abre no canto superior esquerdo dela, com o tamanho escolhido no site, e o `x11grab` lê só esse retângulo, a partir do canto. Em 720p ele lê 1280x720 de uma tela de 1920x1080. Testado em 2026-12-24: a janela de 1280x720 ficou no canto e foi capturada certa.

### A ordem das entradas (caso 7)

Com a tela como primeira entrada e o som como segunda, a captura do jogo saía ruim: o `ffmpeg` **repetia e descartava cerca de 20% dos quadros** assim que o som entrava na gravação.

O que são quadros repetidos e descartados: a saída tem um ritmo fixo (60 quadros por segundo). Para cada instante, o `ffmpeg` olha a marca de tempo dos quadros que chegaram. Se falta um quadro para aquele instante, ele **repete** o último; se chegaram dois para o mesmo instante, ele **descarta** um. O resultado é um vídeo que engasga, mesmo com o jogo liso.

A correção teve duas partes:

| Antes | Depois |
|---|---|
| Vídeo (`x11grab`) primeiro, áudio (`pulse`) depois | **Áudio primeiro, vídeo depois** |
| Fila padrão em cada entrada | `-thread_queue_size 1024` em **cada** entrada |
| ~20% dos quadros repetidos ou descartados | **0 repetidos**, 60 quadros por segundo |

`-thread_queue_size` é o tamanho da fila em que cada entrada guarda o que leu até o resto do `ffmpeg` consumir. Os números da tabela foram medidos numa captura do jogo; o mecanismo interno que faz a ordem importar não foi investigado.

> ⚠️ **Atenção.** "0 repetidos, 60 quadros por segundo" fala do `ffmpeg`, não do jogo. O `x11grab` lê a tela 60 vezes por segundo, haja imagem nova ou não. Se o jogo demora a trocar a imagem, o `ffmpeg` lê a mesma tela várias vezes e conta cada leitura como um quadro bom: nada aparece como repetido nem descartado. Foi o que a primeira live de verdade mostrou em 2026-12-25: captura a 60, e o jogo desenhando cerca de 17 imagens novas por segundo. **Uma captura a 60 não prova que o jogo desenha 60.** A medição e a causa estão em [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md#como-medir).

### O muxer `segment` e o MPEG-TS

O `ffmpeg` tem um empacotador especial, o **`segment`**, que não grava um arquivo: grava uma **sequência** deles, trocando de arquivo a cada tantos segundos. O nome da saída é um molde com um contador:

```
/var/lib/match-stream/buffer/0001-%06d.ts   →   0001-000000.ts, 0001-000001.ts, 0001-000002.ts, ...
```

Duas propriedades dele importam:

- Ele **só corta num quadro-chave**. Se o próximo quadro-chave demorar, o segmento fica mais longo. Por isso o projeto força um quadro-chave exatamente a cada 2 segundos (a seção seguinte).
- As marcas de tempo **continuam** de um arquivo para o outro. O segundo arquivo não recomeça do zero: ele começa onde o primeiro parou.

O formato de cada arquivo é o **MPEG-TS** (*MPEG Transport Stream*, extensão `.ts`), feito para **transmissão**: TV digital, satélite. Quem liga a TV no meio do programa precisa conseguir assistir, então o formato não tem começo especial nem fim especial:

- O arquivo é uma fila de **pacotes de 188 bytes**, cada um começando pelo byte `0x47`.
- As tabelas que dizem "há um vídeo H.264 e um áudio AAC aqui" se **repetem** ao longo do fluxo.
- Não existe índice.

### Por que o TS se cola e o MP4 não

| | **MPEG-TS** | **MP4** |
|---|---|---|
| Estrutura | Pacotes independentes, um atrás do outro | Os dados de um lado e um **índice** do outro (onde está cada quadro, quanto dura) |
| Arquivo ainda sendo gravado | Já dá para ler o que foi escrito | Em geral ilegível: o índice só é gravado no fechamento |
| Colar dois arquivos (`a + b`) | Dá um fluxo válido com a soma dos dois | O player lê o índice do primeiro e ignora o resto |
| Feito para | Transmissão | Arquivo guardado |

Colar segmentos é exatamente o que o projeto faz na hora de enviar: um segundo `ffmpeg` recebe os arquivos `.ts`, um depois do outro, por um *pipe*, como se fossem um fluxo só.

Há um detalhe na colagem. Cada arquivo é escrito por um empacotador novo, cujos contadores internos recomeçam. A opção `mpegts_flags=+initial_discontinuity` marca os primeiros pacotes de cada segmento com um aviso de **descontinuidade**: "os contadores pulam aqui, e é de propósito". Quem lê não trata o salto como perda de dados.

### Quadro-chave no lugar certo: `-g`, `-forced-idr` e `-force_key_frames`

Três opções garantem um quadro-chave a cada 2 segundos, alinhado com o corte:

| Opção | O que faz |
|---|---|
| `-g 120` | Tamanho do GOP em **quadros**: um quadro-chave a cada 120 quadros. A 60 por segundo, 2 segundos |
| `-force_key_frames expr:gte(t,n_forced*2)` | Força um quadro-chave por **tempo**. A expressão é avaliada a cada quadro: `t` é o tempo do quadro em segundos, `n_forced` é quantos já foram forçados. Fica verdadeira em `t ≥ 0`, depois em `t ≥ 2`, depois em `t ≥ 4`... |
| `-forced-idr 1` | Opção do `h264_nvenc`: os quadros-chave **forçados** saem como IDR, e não como um I comum |

O `-g` conta quadros; o `-force_key_frames` conta tempo. Se a captura perder quadros, só a contagem por tempo continua batendo com o relógio do corte. O `2` da expressão não é fixo: o programa o monta a partir de `Stream:Capture:SegmentSeconds`. O `-g 120`, por outro lado, está escrito no `appsettings.json`: quem mudar a duração do segmento precisa mudar o `-g` junto.

E a 30 quadros por segundo, que o site também oferece? O `-g 120` continua lá, e passa a valer 4 segundos. O corte não muda: quem põe o quadro-chave a cada 2 segundos é o `-force_key_frames`, que conta tempo.

### A linha de comando real

Quem monta o comando é o [`CaptureEncoder`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs):

```csharp
var frame = new HudFrame(video);
string[] hudInput = hasHud ? settings.HudInputArguments : [];
var videoArguments = hasHud ? settings.HudVideoArguments : settings.VideoArguments;
var seconds = settings.SegmentSeconds.ToString(CultureInfo.InvariantCulture);
var keyFrames = string.Format(CultureInfo.InvariantCulture, AppConsts.KeyFrameExpression, seconds);

string[] arguments =
[
    .. AppConsts.FfmpegQuietArguments,
    .. settings.InputArguments.Select(video.Fill),
    .. hudInput.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),
    .. videoArguments.Select(argument => frame.Fill(video.Fill(argument), hudSettings.Image)),
    .. settings.EncoderArguments.Select(video.Fill),
    "-force_key_frames",
    keyFrames,
    .. AppConsts.SegmentArguments,
    seconds,
    directory.NextPattern()
];
```

São quatro blocos: os argumentos fixos de silêncio, as entradas e os codificadores (que vêm da **configuração**, porque dependem da máquina) e os argumentos do corte (que são **constantes do programa**, porque o resto do código depende deles). Desde 2026-12-30, o bloco das entradas e o dos codificadores têm uma lista a mais cada um, da HUD da transmissão: com ela, a imagem da HUD é mais uma entrada (`HudInputArguments`), e `HudVideoArguments` toma o lugar de `VideoArguments` ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)).

O `video` é um [`VideoFormat`](../../src/L4D2MatchStream/Capture/VideoFormat.cs): largura, altura, quadros por segundo e taxa de bits, vindos do site. O `video.Fill` troca cinco marcadores em cada argumento da configuração:

| Marcador | Vira | Exemplo (1080p a 60, 12000 kbit/s) |
|---|---|---|
| `{width}` | A largura | `1920` |
| `{height}` | A altura | `1080` |
| `{framesPerSecond}` | Os quadros por segundo | `60` |
| `{videoBitrate}` | A taxa de bits, em kbit/s | `12000` |
| `{videoBuffer}` | Dois segundos da taxa de bits, em kbit/s | `24000` |

Os argumentos continuam na configuração; só os números mudam de dono. O que depende da **máquina** (o codificador, o `preset`) fica na imagem. O que é **escolha de quem administra o servidor** (tamanho, ritmo, taxa) fica no site. O caminho do site até aqui está em [Captura](../03-codigo/04-captura.md).

As constantes estão em [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs):

```csharp
public const string SegmentNumberPattern = "-%06d.ts";
public const string KeyFrameExpression = "expr:gte(t,n_forced*{0})";

public static readonly string[] FfmpegQuietArguments = ["-hide_banner", "-loglevel", "warning", "-nostats"];
public static readonly string[] SegmentArguments = ["-f", "segment", "-segment_format", "mpegts", "-segment_format_options", "mpegts_flags=+initial_discontinuity", "-segment_time"];
```

E a configuração da imagem, em [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json):

```json
"InputArguments": [ "-thread_queue_size", "1024", "-f", "pulse", "-i", "stream.monitor", "-thread_queue_size", "1024", "-f", "x11grab", "-framerate", "{framesPerSecond}", "-video_size", "{width}x{height}", "-draw_mouse", "0", "-i", ":0" ],
"VideoArguments": [ "-vf", "eq=gamma=1.45" ],
"HudInputArguments": [ "-thread_queue_size", "1", "-f", "image2", "-loop", "1", "-framerate", "10", "-video_size", "{width}x{hudHeight}", "-pixel_format", "bgra", "-c:v", "rawvideo", "-i", "{hudImage}" ],
"HudVideoArguments": [ "-filter_complex", "[1:v]format=yuv420p,eq=gamma=1.45[game];[2:v]format=yuva420p,split[first][second];[first]crop=iw:{hudTopHeight}:0:0[top];[second]crop=iw:ih-{hudTopHeight}:0:{hudTopHeight}[bottom];[game][top]overlay=0:0[upper];[upper][bottom]overlay=0:main_h-overlay_h[video]", "-map", "[video]", "-map", "0:a" ],
"EncoderArguments": [ "-c:v", "h264_nvenc", "-preset", "p6", "-g", "120", "-forced-idr", "1", "-b:v", "{videoBitrate}k", "-maxrate", "{videoBitrate}k", "-bufsize", "{videoBuffer}k", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-ar", "48000" ],
```

Juntando tudo, com os padrões do site (1080p a 60 quadros por segundo, taxa automática de 12000 kbit/s), o comando que roda, **sem a HUD da transmissão**, é este (as quebras de linha são só para leitura):

```bash
ffmpeg -hide_banner -loglevel warning -nostats \
  -thread_queue_size 1024 -f pulse -i stream.monitor \
  -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1920x1080 -draw_mouse 0 -i :0 \
  -vf eq=gamma=1.45 \
  -c:v h264_nvenc -preset p6 -g 120 -forced-idr 1 -b:v 12000k -maxrate 12000k -bufsize 24000k -pix_fmt yuv420p \
  -c:a aac -b:a 160k -ar 48000 \
  -force_key_frames "expr:gte(t,n_forced*2)" \
  -f segment -segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity -segment_time 2 \
  /var/lib/match-stream/buffer/0001-%06d.ts
```

| Argumento | Bloco | O que faz |
|---|---|---|
| `-hide_banner` | Geral | Não imprime o cabeçalho com versão e opções de compilação |
| `-loglevel warning` | Geral | Só avisos e erros no log |
| `-nostats` | Geral | Sem a linha de progresso que se repete a cada meio segundo |
| `-thread_queue_size 1024` | Entrada 0 | Fila maior para a entrada de som |
| `-f pulse -i stream.monitor` | Entrada 0 | O som que toca no *sink* `stream` |
| `-thread_queue_size 1024` | Entrada 1 | Fila maior para a entrada de tela |
| `-f x11grab -framerate 60 -video_size 1920x1080 -draw_mouse 0 -i :0` | Entrada 1 | A tela `:0`, 60 vezes por segundo, sem ponteiro. O ritmo e o tamanho vêm do site (`{framesPerSecond}`, `{width}x{height}`) |
| `-vf eq=gamma=1.45` | Saída, vídeo (`VideoArguments`) | Clareia a imagem antes de comprimir: os tons escuros sobem e os claros quase não mudam (`1.0` não muda nada). O jogo roda em janela numa tela virtual, onde o brilho do próprio jogo (`mat_monitorgamma`) não altera o que é capturado, e os mapas noturnos saíam escuros demais na live. Escolhido em 2026-12-26, numa transmissão de verdade |
| `-c:v h264_nvenc` | Saída, vídeo | Comprimir em H.264 na placa ([Placa de vídeo](03-placa-de-video-no-conteiner.md#nvenc--libx264-quem-comprime-o-vídeo)) |
| `-preset p6` | Saída, vídeo | O ponto entre velocidade e qualidade do NVENC. A escala vai de `p1` (mais rápido) a `p7` (melhor qualidade). Era `p4` até 2026-12-24; o `p6` custou o mesmo à placa e rendeu mais ([a medição](#como-a-qualidade-foi-escolhida-2026-12-24)) |
| `-g 120` | Saída, vídeo | Quadro-chave a cada 120 quadros |
| `-forced-idr 1` | Saída, vídeo | Quadro-chave forçado sai como IDR |
| `-b:v 12000k -maxrate 12000k -bufsize 24000k` | Saída, vídeo | 12 Mbit/s, quase constante. A taxa vem do site (`{videoBitrate}`); a janela é sempre dois segundos dela (`{videoBuffer}`) |
| `-pix_fmt yuv420p` | Saída, vídeo | O formato de cor que os players esperam |
| `-c:a aac -b:a 160k -ar 48000` | Saída, áudio | AAC, 160 kbit/s, 48 kHz |
| `-force_key_frames expr:gte(t,n_forced*2)` | Saída, vídeo | Quadro-chave a cada 2 s de **tempo** |
| `-f segment` | Saída, embalagem | Usar o empacotador que corta em vários arquivos |
| `-segment_format mpegts` | Saída, embalagem | Cada arquivo é um MPEG-TS |
| `-segment_format_options mpegts_flags=+initial_discontinuity` | Saída, embalagem | Marca o começo de cada arquivo como descontinuidade |
| `-segment_time 2` | Saída, embalagem | Trocar de arquivo a cada 2 s (no quadro-chave seguinte) |
| `/var/lib/match-stream/buffer/0001-%06d.ts` | Saída | O molde do nome. `0001` é o número da **captura** (sobe a cada vez que a captura é reiniciada); `%06d` é o contador de segmentos |

Com a HUD da transmissão, que a imagem liga desde 2026-12-30, a linha `-vf eq=gamma=1.45` dá lugar a duas: uma terceira entrada, a imagem da HUD (`-f image2 -loop 1 -framerate 10 ... -i /dev/shm/hud.raw`), e um `-filter_complex` que clareia o jogo com o mesmo `eq=gamma=1.45` e põe as duas faixas da HUD por cima. O comando inteiro está em [Captura](../03-codigo/04-captura.md#a-linha-de-comando-do-ffmpeg-peça-a-peça).

O programa inicia esse processo com a entrada padrão redirecionada. Para parar, ele escreve a letra `q` nela: é o comando do `ffmpeg` para **encerrar com calma**, fechando direito o último segmento. Se em 10 segundos o processo não sair, é morto.

### O segundo `ffmpeg`: o envio

A captura não fala com a rede. Quem envia é outro processo `ffmpeg`, iniciado pelo `DelayedPublisher`, com estes argumentos:

```bash
ffmpeg -hide_banner -loglevel warning -nostats -progress pipe:1 -f mpegts -i pipe:0 -c copy -bsf:a aac_adtstoasc -flvflags aac_seq_header_detect -f flv <endereço de envio>
```

| Argumento | O que faz |
|---|---|
| `-progress pipe:1` | Diz na saída padrão quanto vídeo já enviou; o programa usa isso para saber onde o vídeo está depois de uma queda (2026-12-29) |
| `-f mpegts -i pipe:0` | Lê MPEG-TS da **entrada padrão**. O programa escreve ali os bytes de cada segmento, quando chega a hora dele |
| `-c copy` | **Não recomprime**: copia o H.264 e o AAC como estão. Este processo quase não usa CPU |
| `-bsf:a aac_adtstoasc` | Um ajuste de embalagem do áudio: no MPEG-TS, cada pedaço de AAC leva um cabeçalho próprio; no FLV, essa informação vai uma vez só, no começo |
| `-flvflags aac_seq_header_detect` | Faz essa informação ir **já no primeiro cabeçalho** do FLV. Sem ele, o primeiro cabeçalho do som saía vazio (desde 2026-12-27; a explicação está logo abaixo) |
| `-f flv <endereço>` | Empacota em FLV e envia por RTMP ([RTMP, YouTube e OAuth](06-rtmp-youtube-e-oauth.md)) |

O que este `ffmpeg` escreve na saída de erro não vai mais direto para o log do contêiner. Quando ele não consegue abrir o destino, a mensagem traz o endereço inteiro, **com a chave de stream** do YouTube. Desde 2026-12-24 o programa lê essas linhas, troca o endereço e a chave por `<hidden>` e só então as registra (`The stream said: ...`).

**Dois avisos que são esperados.** Quando o envio da primeira live de verdade foi fechado, em 2026-12-25, este `ffmpeg` deixou dois avisos, e foram os únicos da live: `Failed to update header with correct duration` e `Failed to update header with correct filesize`. Ao fechar um FLV, o empacotador tenta **voltar ao começo** para escrever no cabeçalho a duração e o tamanho finais. Num arquivo em disco isso funciona. Numa saída ao vivo por RTMP não há como voltar: o começo já foi enviado. O aviso só diz isso, e o vídeo que foi ao ar não muda.

**A descrição do som tem de ir no primeiro cabeçalho.** No MPEG-TS, cada pedaço de AAC diz sozinho o que é: perfil, frequência e canais. No FLV, isso vai uma vez, num cabeçalho próprio do som (o *AAC sequence header*), antes dos dados. Como este `ffmpeg` só copia, ele escreve o começo do FLV **antes** de ler o primeiro pedaço de som, e o `aac_adtstoasc` só monta a descrição quando esse pedaço chega. Até 2026-12-27 o resultado eram **dois** cabeçalhos de som: um **vazio**, no instante zero, e o certo, alguns milissegundos depois.

| Cabeçalho do som | Sem o `aac_seq_header_detect` | Com ele |
|---|---|---|
| O primeiro, no instante zero | Vazio | `11 90`: AAC-LC, 48 kHz, estéreo |
| O segundo, com o primeiro pedaço de som | `11 90` | `11 90`, igual ao primeiro |

O YouTube ficava com o vazio e lia o som de 48 kHz como se fosse de 44,1 kHz: toda live saía cerca de 8 % mais grave e áspera, como um chiado em tudo. Com o `-flvflags aac_seq_header_detect`, o empacotador escreve a descrição já no primeiro cabeçalho, com o que ele sabe da entrada. As medidas, a prova numa live de verdade e o jeito de repetir o teste estão no [ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão).

**Um terceiro aviso esperado, ao abrir (desde 2026-12-27).** `AAC sequence header: 11 90.` É o empacotador dizendo qual descrição escreveu no primeiro cabeçalho; no log do programa a linha aparece uma vez a cada abertura do envio, como `The stream said: [flv @ ...] AAC sequence header: 11 90.` Os dois bytes dizem AAC-LC, 48 kHz, estéreo. Se forem outros, a captura mudou de frequência ou de canais. Se a linha faltar, o envio está sem o argumento.

A lógica de **quando** cada segmento é escrito no *pipe* (a fila, o atraso) está em [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

## Exemplo concreto

Um minuto de partida na pasta de buffer, em 720p a 60 quadros por segundo e 6000 kbit/s (o vídeo de todos os testes até 2026-12-24, e o que o programa usa quando o site não escolhe). Os tamanhos são **calculados** a partir das taxas, não medidos:

| Conta | Resultado |
|---|---|
| Vídeo + áudio | 6000 + 160 = 6160 kbit/s |
| Um segmento de 2 s | 6160 × 2 = 12.320 kbit ≈ **1,5 MB** (mais uma pequena sobra da embalagem) |
| Segmentos esperando, com atraso de 1 min | 60 ÷ 2 = **30 arquivos** (e mais um, o que está sendo gravado) |
| Espaço ocupado pelo atraso | 30 × 1,5 MB ≈ **46 MB** |
| Quadros por segmento | 2 s × 60 = 120: 1 quadro I e 119 quadros P ou B |

A mesma conta com os padrões do site (1080p a 60, 12000 kbit/s): 12.160 kbit/s, cerca de **3 MB** por segmento e cerca de **91 MB** por minuto de atraso. O número de arquivos não muda: ele depende só da duração do segmento.

```
/var/lib/match-stream/buffer/
  0001-000000.ts     ← o mais antigo: o próximo a ser enviado
  0001-000001.ts
  ...
  0001-000029.ts
  0001-000030.ts     ← sendo gravado agora
```

No teste ponta a ponta de 2026-12-23, a captura começou às 23:12:08 e o fluxo de envio abriu às 23:13:11, 63 segundos depois. Ao fim da partida, a transmissão seguiu por cerca de 64 segundos até a fila esvaziar, e a pasta de buffer ficou vazia. A segunda rodada, em 2026-12-24, mediu o mesmo: atraso de cerca de 64 s com `Delay` de 1 min, e 64 s entre o fim da captura e o fim da transmissão.

O atraso de 1 min é o padrão. Desde 2026-12-24 ele pode vir do site, por servidor, entre 60 e 900 s ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#de-onde-vem-o-atraso)); com 900 s, a mesma conta dá 450 arquivos e cerca de 690 MB em disco a 6000 kbit/s, ou cerca de 1,4 GB a 12000 kbit/s (calculado, não medido).

## Como a qualidade foi escolhida (2026-12-24)

Até 2026-12-24 tudo era fixo na imagem: tela virtual de 1280x720, jogo em `-w 1280 -h 720`, captura a 60 quadros por segundo e NVENC no `preset p4` a 6000 kbit/s. Nesse dia a qualidade virou **configuração do site**, e os padrões novos saíram de medições, não de palpite. Esta seção guarda as medições. As outras páginas apontam para cá.

> ⚠️ **Estado em 2026-12-24.** A mudança (os três campos no site e o programa que os lê) foi escrita e testada como descrito aqui e **publicada no mesmo dia**: o site v0.10.93 foi para produção, e o pull request #3 deste repositório foi mesclado e levado à máquina pelo deploy. É o passo 5b, já riscado, de [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão).

**O que mudou, em resumo:**

| | Antes | Agora |
|---|---|---|
| Tamanho do vídeo | 1280x720, fixo | **No site**: 720p ou 1080p (padrão 1080p) |
| Quadros por segundo | 60, fixo | **No site**: 30 ou 60 (padrão 60) |
| Taxa de bits do vídeo | 6000 kbit/s, fixa | **No site**: de 2000 a 20000 kbit/s, ou automática (1080p a 60: 12000) |
| Tela virtual | 1280x720 | Sempre 1920x1080; a janela do jogo fica no canto superior esquerdo |
| `preset` do NVENC | `p4` | `p6` |
| Gráficos do jogo | Os que o jogo tinha: antisserrilhado 2x, sem filtro anisotrópico, granulado de filme ligado | Antisserrilhado 4x e filtro anisotrópico 16x (`GAME_VIDEO_SETTINGS`); granulado de filme desligado ([Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md)). Em 2026-12-25 o código ganhou mais um argumento de abertura do jogo, `+mat_queue_mode 0`, por causa da imagem travada da primeira live; publicado no mesmo dia e conferido no contêiner |

**Por que uma parte está no site e outra na imagem.** Qualidade, quadros por segundo e taxa de bits são escolhas de quem administra o servidor: ficam no site. Os argumentos do codificador, o `preset`, o tamanho da tela e os gráficos do jogo dependem da máquina (da placa de vídeo) e são técnicos: ficam no programa e na imagem.

### Como foi medido

Tudo na máquina do projeto (GTX 1060 de 6 GB, 8 *threads* de processador), em 2026-12-24. O jogo de verdade, num contêiner de teste, num mapa local com bots, uma horda e a câmera girando sem parar: o pior caso para o codificador. A captura usou os argumentos de produção do `ffmpeg`, gravando num arquivo local, por 30 s em cada execução.

### A placa aguenta?

"Quadros / quadros distintos" compara o total gravado com quantos são imagens diferentes entre si. O processador está em % de **um** núcleo (300% são três núcleos).

| Execução | Quadros / quadros distintos | Placa (média / máximo) | Processador (média) | Resultado |
|---|---|---|---|---|
| 720p a 60, 6000 kbit/s, `p4` | 1800 / 1768 | 13% / 18% | 266% | Nenhum quadro perdido |
| 1080p a 60, 12000 kbit/s, `p4` (duas execuções) | 1800 / 1754 e 1800 / 1788 | 26% / 31% e 24% / 28% | 294% e 308% | Nenhum quadro perdido, velocidade 1x |
| 1080p a 60, 12000 kbit/s, `p6` | 1800 / 1792 | 25% / 28% | 305% | O mesmo custo do `p4`; pico do chip codificador 26% (com `p4`, 27%) |
| 1080p a 60, 12000 kbit/s, `p7` | 1799 / 1790 | 22% / 27% | 302% | Pico do chip codificador 42% |
| Configuração final (antisserrilhado 4x, anisotrópico 16x, sem granulado), 1080p a 60, 12000, `p6` | 1800 / 1786 | 26% / 30% | 298% | Nenhum quadro perdido |
| Configuração final, 1080p a 30, 8000, `p6` | 600 / 600 | 26% / 27% | 161% | Nenhum quadro perdido |

Leitura: passar de 720p para 1080p dobrou o uso da placa, de 13% para cerca de 25%, e sobra muito. O `p6` custou o mesmo que o `p4`. O `p7` fez o chip codificador trabalhar bem mais (42% de pico) por um ganho pequeno, como mostra a tabela dos *presets* abaixo.

> 📝 **Nota.** A última linha foi gravada por 20 s, e não 30: 600 quadros a 30 por segundo.

> ⚠️ **Atenção.** Os "quadros distintos" desta tabela **não provam** que o jogo desenhava 60 imagens por segundo. Eles foram contados no arquivo já codificado, e o codificador entrega um quadro um pouco diferente mesmo quando a tela repetiu a imagem anterior; contados assim, quase todos parecem distintos. Na primeira live de verdade, em 2026-12-25, a contagem foi feita na tela, sem codificar (um pedaço pequeno da tela gravado cru, contando as imagens que diferem da anterior), e mostrou cerca de 17 imagens novas por segundo com a captura a 60. Não se sabe se em 2026-12-24 o jogo já desenhava assim: aquela medição não tinha como ver. A causa apontada na live foi a fila de desenho do jogo. A correção foi publicada no mesmo dia, e a mesma contagem na tela, no contêiner, deu 552 imagens distintas de 600 em 10 s: 55 por segundo ([Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md#como-medir)).

Um achado no meio do teste: com `STREAM_GPU=0` o jogo desenhou por software e usou cerca de **760%** de processador (as oito *threads*), com a placa em 0%, em 1080p. Com `STREAM_GPU=1`, cerca de 130% com o jogo parado. O `.env` antigo da máquina tinha `STREAM_GPU=0`; o novo não tem a linha ([Pontos de atenção, item 23](../06-pontos-de-atencao.md#23-com-stream_gpu0-o-jogo-de-verdade-fica-lento-demais-e-cai-do-servidor)).

### Quantos bits valem a pena?

A medida é o **SSIM**, um número que compara cada quadro comprimido com o original: quanto mais perto de 1, mais parecido. O original foi uma gravação quase sem perdas dos mesmos 20 s. Nas linhas "720p", o vídeo foi comprimido em 720p e ampliado de volta para 1080p, como vê quem assiste em tela cheia.

**Cena rápida** (câmera girando, horda, borrão de movimento, granulado ligado), `preset p4`:

| Vídeo | SSIM |
|---|---|
| 1080p a 4500 kbit/s | 0,9049 |
| 1080p a 6000 kbit/s | 0,9134 |
| 1080p a 8000 kbit/s | 0,9207 |
| 1080p a 9000 kbit/s | 0,9235 |
| 1080p a 10000 kbit/s | 0,9259 |
| 1080p a 12000 kbit/s | 0,9296 |
| 1080p a 15000 kbit/s | 0,9343 |
| 720p a 4500 kbit/s | 0,9139 |
| 720p a 6000 kbit/s | 0,9197 |
| 720p a 8000 kbit/s | 0,9252 |

**Os *presets*, em 1080p, na cena rápida:**

| Taxa | `p4` | `p5` | `p6` | `p7` |
|---|---|---|---|---|
| 9000 kbit/s | 0,9235 | 0,9240 | 0,9256 | 0,9261 |
| 12000 kbit/s | 0,9296 | 0,9300 | 0,9317 | 0,9321 |

O `p6` a 9000 kbit/s (0,9256) empata com o `p4` a 10000 (0,9259): vale cerca de 900 kbit/s de graça.

**Outras opções do codificador, a 9000 kbit/s** (o `p4` puro deu 0,9235):

| Opção | SSIM | Leitura |
|---|---|---|
| Quadros B | 0,9242 | Ganho mínimo |
| *Lookahead* (olhar quadros à frente) | 0,9256 | O mesmo que o `p6` |
| Quantização adaptativa | 0,9227 | Pior, nesta medida |
| Modo CBR (taxa constante) | 0,9236 | Igual |

Nenhuma delas entrou: o `p6` sozinho dá o ganho.

**Cena calma** (câmera andando devagar, granulado desligado), `preset p6`:

| Vídeo | SSIM |
|---|---|
| 1080p a 6000 kbit/s | 0,9449 |
| 1080p a 9000 kbit/s | 0,9535 |
| 1080p a 12000 kbit/s | 0,9595 |
| 720p a 4000 kbit/s | 0,9420 |
| 720p a 6000 kbit/s | 0,9488 |

### As conclusões

| Pergunta | Resposta | De onde vem |
|---|---|---|
| 720p ou 1080p, com a mesma taxa? | 720p é igual ou melhor. A 6000 kbit/s, o 1080p **perde** para o 720p nas duas cenas | 0,9134 contra 0,9197 (rápida); 0,9449 contra 0,9488 (calma) |
| A partir de quanto o 1080p compensa? | De cerca de 9000 kbit/s. A 12000 ele é claramente melhor | Por isso a taxa automática de 1080p a 60 é **12000** |
| Vale trocar o `preset`? | Sim: `p6` no lugar do `p4`, sem custo medido na placa | As duas tabelas acima |
| E o granulado de filme do jogo? | Desligado. A mesma imagem parada pediu 6804 kbit/s com granulado e 2797 kbit/s sem, em qualidade constante: 2,4 vezes mais | O granulado é ruído novo a cada quadro, e ruído não se comprime |
| E o antisserrilhado e o filtro anisotrópico? | 4x e 16x. Comparando 8x + 16x com o 2x e nenhum filtro do jogo, no mesmo quadro congelado, a diferença quase não se vê: bordas um pouco mais lisas e a textura da estrada um pouco mais nítida | O jogo já estava em detalhe alto de *shader*, efeitos e textura (`gpu_level 3`, `cpu_level 2`, `gpu_mem_level 2`). O 4x foi escolhido para deixar folga para um segundo jogo na mesma placa |

### O que não foi testado

- **Dois jogos e duas capturas em 1080p a 60 ao mesmo tempo**, na mesma placa. Há uma conta de transmissão só.
- **1080p no YouTube de verdade.** Uma live de verdade aconteceu em 2026-12-25, mas a qualidade da imagem dela no YouTube não foi relatada. No segundo teste em produção da tarde desse dia, a página de exibição do YouTube mostrou a live tocando em 1920x1080, por alguns minutos ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). Uma partida inteira em 1080p, e a taxa com que o vídeo sai, continuam abertas.

O terceiro item desta lista saiu dela em 2026-12-25. Era "o caminho novo do programa dentro do contêiner, com uma partida real": até então os testes unitários cobriam os marcadores e o plano, e as linhas de comando exatas do jogo e do `ffmpeg` tinham sido rodadas à mão no contêiner de teste. A primeira live de verdade passou por esse caminho, em produção: o programa abriu o jogo, capturou, enviou com o atraso e encerrou, e a gravação ficou no canal. Ela também mostrou um defeito que a medição acima não previu: a captura rodou a 60 quadros por segundo e o jogo desenhou cerca de 17 imagens novas por segundo. O relato completo está em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

## 🧪 Experimente

**No seu computador**, só com o `ffmpeg` instalado (não precisa de tela virtual nem de placa). O comando gera 10 segundos de imagem e som de teste e os corta do mesmo jeito que o projeto, trocando só as entradas e o codificador:

```bash
mkdir segmentos && cd segmentos

ffmpeg -hide_banner -loglevel warning \
  -f lavfi -i sine=frequency=440 \
  -f lavfi -i testsrc2=size=1280x720:rate=60 \
  -t 10 -c:v libx264 -preset veryfast -g 120 -b:v 3000k -pix_fmt yuv420p \
  -c:a aac -b:a 160k -ar 48000 \
  -force_key_frames "expr:gte(t,n_forced*2)" \
  -f segment -segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity -segment_time 2 \
  parte-%03d.ts
```

Saem cinco arquivos, `parte-000.ts` a `parte-004.ts`. Agora confira cada afirmação desta página:

```bash
# 1. Cada segmento começa num quadro-chave? (colunas: é chave?, tempo, tipo)
ffprobe -v error -select_streams v:0 -show_entries frame=key_frame,pts_time,pict_type -of csv=p=0 parte-003.ts | head -n 3
# 1,7.433333,I
# 0,7.450000,B
# 0,7.466667,B

# 2. Quantos quadros de cada tipo há num segmento?
ffprobe -v error -select_streams v:0 -show_entries frame=pict_type -of csv=p=0 parte-001.ts | sort | uniq -c
#      88 B
#       1 I
#      31 P

# 3. Colar os cinco e ver se o resultado é um vídeo inteiro
cat parte-*.ts > tudo.ts
ffprobe -v error -show_entries format=duration -of csv=p=0 tudo.ts
# 10.021333
ffplay tudo.ts
```

A saída mostrada é a de uma execução real (ffmpeg 8.1). Repare no passo 1: o tempo do primeiro quadro do quarto arquivo é `7.43`, e não zero. As marcas de tempo continuam de um segmento para o outro. (Elas começam um pouco acima de zero porque o empacotador MPEG-TS do `ffmpeg` soma um deslocamento inicial.)

No PowerShell, o passo 3 é `cmd /c copy /b parte-*.ts tudo.ts`.

Agora o contraste com o MP4. Repita o comando trocando `-segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity` por `-segment_format mp4` e o molde por `parte-%03d.mp4`, cole os cinco e meça:

```bash
cat parte-*.mp4 > tudo.mp4
ffprobe -v error -show_entries format=duration -of csv=p=0 tudo.mp4
# 2.021008      ← só o primeiro pedaço: o resto é ignorado
```

**Na máquina de transmissão**, durante uma partida:

```bash
cd deploy
# a fila do atraso, ao vivo
docker compose exec servidor-1 ls -l /var/lib/match-stream/buffer

# medir a captura à mão por 20 s, com a linha de progresso ligada e sem gravar nada
docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 ffmpeg -hide_banner \
  -thread_queue_size 1024 -f pulse -i stream.monitor \
  -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1920x1080 -draw_mouse 0 -i :0 \
  -t 20 -c:v h264_nvenc -c:a aac -f null -
# na última linha: fps=60 e nenhum "dup=" ou "drop=" (quadros repetidos ou descartados)
# isso mede o ffmpeg, não o jogo: fps=60 aparece mesmo que o jogo troque a imagem só 17 vezes por segundo
# -video_size é o tamanho escolhido no site; em 720p, use 1280x720
```

## E se...?

| Situação | O que acontece |
|---|---|
| **A tela vier antes do som nos argumentos** | O **caso 7**: cerca de 20% dos quadros repetidos ou descartados |
| **Mudar `SegmentSeconds` para 4 sem mudar o `-g`** | O `-force_key_frames` acompanha sozinho (ele é montado a partir de `SegmentSeconds`), então o corte continua certo. Mas o `-g 120` segue pondo um quadro-chave a cada 2 s, sem necessidade. O README pede para manter os dois iguais |
| **Tirar o `-force_key_frames` e o `-g`** | O codificador escolhe onde pôr quadros-chave, e o `segment` só corta neles: os segmentos saem com durações irregulares, e o atraso deixa de ser previsível |
| **A máquina não tem placa NVIDIA** | `h264_nvenc` não abre. Troque os `EncoderArguments` por `libx264`, como faz o teste do contêiner ([`tests/container/appsettings.json`](../../tests/container/appsettings.json)) |
| **O `ffmpeg` da captura morre** | O programa vê que o processo saiu, para e inicia outro. O prefixo dos arquivos sobe (`0002-`), e o envio abre um `ffmpeg` novo, porque as marcas de tempo recomeçam |
| **O `ffmpeg` trava sem morrer** | O programa confere se apareceu um arquivo novo. Quinze segundos sem nenhum, e ele trata a captura como parada e a reinicia |
| **O disco enche** | O `ffmpeg` não consegue gravar e cai num dos dois casos acima. Com 46 a 91 MB por minuto de atraso, é improvável |
| **Quero 1080p** | Escolha no site: **Qualidade do vídeo**, na aba **Transmissão** do servidor de jogo (é o padrão). O programa leva o tamanho à janela do jogo e à captura; a tela virtual já tem 1920x1080. Vale a partir da próxima transmissão. Medido na máquina com o jogo de verdade. A primeira live de verdade foi ao ar em 2026-12-25; a qualidade da imagem dela no YouTube **não foi relatada**; num segundo teste em produção, na tarde desse dia, a página de exibição do YouTube mostrou a live em 1920x1080 ([Como a qualidade foi escolhida](#como-a-qualidade-foi-escolhida-2026-12-24)) |
| **A captura roda a 60 e a live sai travada** | A captura a 60 só diz que a tela foi lida 60 vezes por segundo. Na primeira live de verdade o jogo desenhava cerca de 17 imagens novas por segundo, e o `ffmpeg` não acusou nada. A causa foi a fila de desenho do jogo, não a captura; a correção foi publicada em 2026-12-25 ([Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md#como-medir)) |
| **Mudar a qualidade no site com uma transmissão no ar** | Nada muda nela. O vídeo é escolhido uma vez, quando o jogo é aberto para a partida: a janela do jogo e a captura precisam concordar no tamanho. A mudança vale na transmissão seguinte |
| **O site for mais antigo e não mandar o vídeo** | O programa usa `Stream:Capture:Video` das próprias configurações: 1280x720, 60 quadros por segundo, 6000 kbit/s |
| **Abrir um `.ts` da pasta de buffer num player** | Toca. Cada segmento é um vídeo completo de 2 s. É um bom jeito de ver o que está indo para a live |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `CaptureEncoder.Start` | Monta os argumentos e inicia o `ffmpeg` da captura | [`CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) · [Captura](../03-codigo/04-captura.md) |
| `CaptureEncoder.StopAsync` | Escreve `q` na entrada padrão e espera até 10 s | [`CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) |
| `CaptureEncoder.IsCapturing` | Processo vivo **e** arquivo novo nos últimos 15 s | [`CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) |
| `SegmentDirectory` | O molde do nome (`0001-%06d.ts`), a lista ordenada dos arquivos, a limpeza da pasta | [`SegmentDirectory.cs`](../../src/L4D2MatchStream/Capture/SegmentDirectory.cs) |
| `AppConsts.Capture.cs` | Os argumentos fixos do corte e do envio | [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs) |
| `deploy/docker/appsettings.json` | Entradas e codificadores da imagem real (NVENC `p6`, com os marcadores de tamanho, ritmo e taxa) | [`appsettings.json`](../../deploy/docker/appsettings.json) |
| `VideoFormat` | Largura, altura, quadros por segundo e taxa de bits; `Fill` troca os marcadores | [`VideoFormat.cs`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) |
| `BroadcastPlan.VideoOr` | Monta o `VideoFormat` com o que veio do site, completa com o das configurações e, desde 2026-12-24, prende cada número entre um mínimo e um máximo (640x360 a 3840x2160, 15 a 60 quadros por segundo, 500 a 51000 kbit/s) | [`BroadcastPlan.cs`](../../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs) · [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| `tests/container/appsettings.json` | Entradas e codificadores do teste (`libx264`, 30 quadros por segundo, com a hora escrita no vídeo) | [`appsettings.json`](../../tests/container/appsettings.json) |
| `CaptureSettings` | `FfmpegPath`, `InputArguments`, `EncoderArguments`, `Video` (padrão 1280x720, 60, 6000), `SegmentSeconds` (padrão 2), `Directory` | [`CaptureSettings.cs`](../../src/L4D2MatchStream/Settings/CaptureSettings.cs) |
| `DelayedPublisher` | O segundo `ffmpeg`, que recebe os segmentos por *pipe* e envia | [`DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) · [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Codec × contêiner** | H.264 e AAC são codecs: como comprimir. MPEG-TS, FLV e MP4 são contêineres: como embalar |
| **Contêiner (vídeo) × contêiner (Docker)** | Só o nome é igual |
| **Quadro I × IDR × quadro-chave** | Todo IDR é um I. Um IDR ainda garante que nada depois dele depende de algo de antes. "Quadro-chave" é o nome geral para "por aqui se pode começar" |
| **`-g` × `-force_key_frames`** | O primeiro conta quadros; o segundo conta tempo |
| **`-framerate` × `-r`** | `-framerate` é opção da **entrada** `x11grab`: com que frequência ler a tela. `-r`, na saída, fixaria o ritmo do vídeo gravado; o projeto não o usa |
| **`-b:v` × `-maxrate` × `-bufsize`** | Média, teto, e a janela em que o teto é conferido |
| **Recomprimir × `-c copy`** | Recomprimir decodifica e codifica de novo (caro, perde qualidade). `-c copy` só troca a embalagem |
| **`ffmpeg` da captura × `ffmpeg` do envio** | O primeiro comprime e grava em disco, o tempo todo. O segundo só reembala e envia, com um minuto de atraso |
| **`.ts` de vídeo × `.ts` de TypeScript** | A extensão é a mesma por coincidência |
| **Segmento × GOP** | No projeto os dois têm 2 s e começam juntos, mas são coisas diferentes: o GOP é do codec, o segmento é do arquivo |
| **Tela virtual × janela do jogo × retângulo capturado** | A tela tem sempre 1920x1080. A janela do jogo e o retângulo da captura têm o tamanho escolhido no site, e os dois começam no canto superior esquerdo |
| **Qualidade do vídeo × gráficos do jogo** | A primeira é o tamanho, o ritmo e a taxa do vídeo enviado: fica no site. Os segundos são como o jogo desenha (antisserrilhado, filtro, granulado): ficam na imagem |

## Veja também

- [Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md): de onde vêm `:0` e `stream.monitor`.
- [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md): o NVENC.
- [RTMP, YouTube e OAuth](06-rtmp-youtube-e-oauth.md): para onde o FLV vai.
- [Captura](../03-codigo/04-captura.md): o `CaptureEncoder` e o `SegmentDirectory` no código.
- [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md): a fila que segura cada segmento por um minuto.

📚 [Documentação do `ffmpeg`](https://ffmpeg.org/ffmpeg.html) · [Formatos: muxers `segment` e `mpegts`](https://ffmpeg.org/ffmpeg-formats.html) · [Dispositivos: `x11grab` e `pulse`](https://ffmpeg.org/ffmpeg-devices.html) · [Codecs: `h264_nvenc`, `libx264` e `aac`](https://ffmpeg.org/ffmpeg-codecs.html) · [Wiki do FFmpeg: codificar H.264](https://trac.ffmpeg.org/wiki/Encode/H.264) · [`ffprobe`](https://ffmpeg.org/ffprobe.html)

## ✅ Autoavaliação

1. Qual é a diferença entre H.264 e MPEG-TS? Qual dos dois muda quando o vídeo vai do disco para o YouTube?
   <details><summary>Resposta</summary>

   H.264 é o codec: como o vídeo é comprimido. MPEG-TS é o contêiner: como vídeo e áudio são embalados num arquivo. No envio só o contêiner muda (de MPEG-TS para FLV); o H.264 e o AAC são copiados sem recomprimir (`-c copy`).
   </details>

2. Por que cada segmento precisa começar num quadro-chave?
   <details><summary>Resposta</summary>

   Porque os quadros P e B guardam só diferenças em relação a outros quadros. Um segmento que começasse num deles dependeria de quadros que ficaram no arquivo anterior. O quadro-chave (IDR) é completo e garante que nada depois dele depende de algo de antes.
   </details>

3. Com 60 quadros por segundo e segmentos de 2 s, qual é o valor certo de `-g`? E o que a expressão `gte(t,n_forced*2)` faz?
   <details><summary>Resposta</summary>

   `-g 120` (2 s × 60 quadros). A expressão força um quadro-chave sempre que o tempo do quadro (`t`) alcança `n_forced × 2` segundos, sendo `n_forced` o número de quadros-chave já forçados: em 0 s, 2 s, 4 s, e assim por diante.
   </details>

4. Por que os segmentos são MPEG-TS e não MP4?
   <details><summary>Resposta</summary>

   O MPEG-TS é uma fila de pacotes independentes, sem índice: dá para ler um arquivo ainda em gravação e para colar vários arquivos num fluxo só. O MP4 tem um índice gravado no fechamento; colar dois arquivos MP4 dá um arquivo em que o player só enxerga o primeiro.
   </details>

5. O que foi o caso 7, e como foi resolvido?
   <details><summary>Resposta</summary>

   Com a entrada de tela antes da de som, o `ffmpeg` repetia e descartava cerca de 20% dos quadros. Pondo o som (`pulse`) antes da tela (`x11grab`) e `-thread_queue_size 1024` em cada entrada, a captura passou a ter 0 quadros repetidos, a 60 quadros por segundo.
   </details>

6. Quanto espaço em disco o atraso de um minuto ocupa, aproximadamente, e por que isso é melhor do que segurar o vídeo cru?
   <details><summary>Resposta</summary>

   Cerca de 46 MB em 720p a 6000 kbit/s: 30 segmentos de 2 s a 6160 kbit/s, uns 1,5 MB cada. Com os padrões do site (1080p, 12000 kbit/s), cerca de 91 MB. O vídeo cru de 1280x720 a 60 quadros por segundo são cerca de 166 MB por **segundo**: um minuto seriam 10 GB.
   </details>

7. Por que a taxa automática de 1080p a 60 quadros por segundo é 12000 kbit/s, e não os 6000 de antes?
   <details><summary>Resposta</summary>

   Porque, na medição de 2026-12-24, o 1080p a 6000 kbit/s perdeu para o 720p a 6000 nas duas cenas. O 1080p só compensa a partir de cerca de 9000 kbit/s e é claramente melhor a 12000.
   </details>

8. O tamanho do vídeo é mudado no site no meio de uma transmissão. O que acontece?
   <details><summary>Resposta</summary>

   Nada, nessa transmissão. O vídeo é escolhido uma vez, quando o jogo é aberto para a partida, e vale para o jogo, para a captura e para cada reinício dos dois. A mudança entra na transmissão seguinte.
   </details>
