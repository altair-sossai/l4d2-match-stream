# Tela virtual, som e tela remota

[← Contêineres e Docker](01-conteineres-e-docker.md) · [Início](../README.md) · Próximo: [Placa de vídeo no contêiner →](03-placa-de-video-no-conteiner.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o contêiner não tem monitor, caixa de som nem teclado, então o script de entrada cria uma **tela de mentira** na memória (Xvfb), uma **saída de som de mentira** (um *sink* nulo do PulseAudio) e, só quando você pede, uma **janela para olhar essa tela pelo navegador** (x11vnc + websockify + noVNC); o jogo desenha e toca ali sem saber a diferença, e o `ffmpeg` grava os dois.

## O problema que isso resolve

O Left 4 Dead 2 é um programa de desktop. Ao abrir, ele pede ao sistema uma janela para desenhar e um dispositivo de som para tocar. A máquina de transmissão é um servidor sem monitor ligado, e o contêiner tem menos ainda: nenhum dispositivo de vídeo ou de áudio. Sem uma tela, o jogo nem inicia.

E há um segundo problema. Uma vez por servidor, **uma pessoa** precisa digitar a senha da Steam e o código do Steam Guard numa janela. Como clicar numa janela que não aparece em lugar nenhum?

As três peças desta página resolvem isso:

| Falta | Peça | O que ela entrega |
|---|---|---|
| Monitor | **Xvfb** | Uma tela de 1920x1080 que existe só na memória |
| Caixa de som | **PulseAudio** com um *sink* nulo | Uma saída de som que não toca em lugar nenhum, mas pode ser gravada |
| Teclado, mouse e olhos | **x11vnc + websockify + noVNC** | A tela virtual dentro de uma aba do navegador, com teclado e mouse |

## Analogia

> 💡 **Analogia.** Em C#, um método que recebe um `Stream` não sabe se está escrevendo num arquivo ou num `MemoryStream`. O Xvfb é o `MemoryStream` das telas: o jogo "escreve" os quadros nele do mesmo jeito que escreveria numa tela de verdade, e quem quiser (o `ffmpeg`) lê o que foi escrito. O *sink* nulo é o equivalente para o som.

Onde a analogia deixa de valer: uma tela de verdade vem acompanhada de uma **placa de vídeo**, que faz o desenho 3D. O Xvfb não tem placa nenhuma; sozinho, ele faz todo o desenho na CPU. Resolver isso é assunto da [próxima página](03-placa-de-video-no-conteiner.md).

## Como funciona

### X11: quem desenha não é o programa

No Linux tradicional, os programas gráficos não escrevem direto na tela. Existe um programa no meio, o **servidor X** (o sistema se chama **X11**, de *X Window System, versão 11*):

- O **servidor X** é o dono da tela, do teclado e do mouse.
- Cada programa gráfico é um **cliente X**: ele se conecta ao servidor e manda pedidos ("crie uma janela de 1920x1080", "desenhe esta imagem aqui") e recebe eventos ("tecla apertada", "mouse moveu").

```mermaid
flowchart LR
    J["hl2_linux (o jogo)<br/>cliente X"]
    S["Steam<br/>cliente X"]
    F["ffmpeg -f x11grab<br/>cliente X que LÊ a tela"]
    V["x11vnc<br/>cliente X que lê a tela<br/>e injeta teclado e mouse"]
    X["Xvfb<br/>servidor X da tela :0<br/>(1920x1080, na memória)"]
    J -- "janela, imagens" --> X
    S -- "janelas" --> X
    X -- "pixels da tela" --> F
    X -- "pixels da tela" --> V
    V -- "teclas, cliques" --> X
```

Repare na inversão dos nomes para quem vem da web: o **servidor** é o que fica "perto do usuário" (dono da tela), e os **clientes** são os programas.

> 💡 **Analogia.** O servidor X é o `Console` do processo, só que para janelas e compartilhado: vários programas escrevem nele, e ele decide o que aparece. Onde a analogia deixa de valer: a conversa é por um **socket**, então cliente e servidor são processos separados e poderiam até estar em máquinas diferentes.

### `DISPLAY=:0`: o endereço da tela

Como um cliente acha o servidor? Pela variável de ambiente **`DISPLAY`**. O valor `:0` quer dizer "a tela número 0 desta máquina", e isso se traduz num arquivo de socket:

```
DISPLAY=:0   →   /tmp/.X11-unix/X0
```

A imagem define `DISPLAY=:0` no Dockerfile (`ENV DISPLAY=:0`), então **todo** processo do contêiner herda o endereço: o jogo, a Steam, o `ffmpeg`, o `x11vnc`. Ninguém precisa ser configurado um a um.

Cada contêiner tem o próprio `/tmp`, por isso os dois contêineres do Compose usam `:0` sem conflito.

### Xvfb: a tela sem monitor

O **Xvfb** (*X virtual framebuffer*) é um servidor X completo que, em vez de mandar os pixels para uma placa de vídeo, guarda a imagem num bloco de memória (o *framebuffer*). Para os clientes, é uma tela como outra qualquer.

Duas coisas que **não existem** nessa tela, e que explicam detalhes do projeto:

- **Gerenciador de janelas.** Não há barra de título, bordas, nem quem posicione as janelas. O jogo é aberto com `-windowed -noborder -w {width} -h {height} -x 0 -y 0`: sem borda, com o tamanho escolhido no site e encostado no canto superior esquerdo da tela. Em 1080p a janela cobre a tela inteira; em 720p, ocupa só o canto ([a tela é sempre a maior](#a-tela-é-sempre-a-maior-a-janela-é-que-muda)).
- **Bandeja do sistema.** A Steam, iniciada com `-silent`, ficaria "minimizada na bandeja". Sem bandeja, ela fica invisível até alguém pedir uma janela ([caso 3](04-steam-e-o-jogo-no-linux.md#-silent-e-as-urls-steam)).

### A tela é sempre a maior; a janela é que muda

Desde 2026-12-24 o tamanho do vídeo é escolhido no site: 720p (1280x720) ou 1080p (1920x1080). A tela virtual não acompanha essa escolha. Ela tem sempre 1920x1080, o maior dos dois tamanhos, e é criada uma vez, quando o contêiner sobe.

| Peça | Tamanho | Quem decide |
|---|---|---|
| A tela (Xvfb) | Sempre 1920x1080 | `SCREEN_WIDTH` e `SCREEN_HEIGHT`, no `ENV` da imagem |
| A janela do jogo | O escolhido no site | `-w {width} -h {height} -x 0 -y 0`: o programa preenche os números |
| O retângulo que o `ffmpeg` lê | O mesmo da janela | `-video_size {width}x{height}`, a partir do canto superior esquerdo |

```
Tela :0, 1920x1080
┌──────────────────────────┬───────────┐
│                          │           │
│  janela do jogo em 720p  │           │
│  1280x720, em (0,0)      │   preto   │
│  = o que o ffmpeg lê     │           │
├──────────────────────────┘           │
│                 preto                │
└──────────────────────────────────────┘
```

Por que não mudar a tela junto? Porque a tela nasce com o contêiner, e a qualidade pode mudar no site de uma transmissão para a outra, sem reinício. Com a tela do maior tamanho, qualquer das duas janelas cabe. Testado em 2026-12-24: uma janela de 1280x720 dentro da tela de 1920x1080 ficou no canto superior esquerdo e foi capturada certa.

O programa usa o **mesmo** tamanho para abrir o jogo e para iniciar a captura, durante a transmissão inteira ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)). É o que garante que o retângulo lido é exatamente a janela.

### PulseAudio: o som sem caixa

O **PulseAudio** é um servidor de som: fica entre os programas e os dispositivos de áudio, do mesmo jeito que o servidor X fica entre os programas e a tela. O vocabulário dele:

| Termo | O que é | Em casa seria |
|---|---|---|
| ***Sink*** | Um destino de som: os programas tocam **nele** | A caixa de som, o fone |
| ***Source*** | Uma origem de som: os programas gravam **dele** | O microfone |
| ***Monitor*** | Um *source* que todo *sink* ganha automaticamente e que entrega **o que está sendo tocado** nele | Um gravador ligado na saída da caixa |
| ***Sink* nulo** | Um *sink* sem dispositivo: o som que chega é descartado | Uma caixa de som desligada |

O projeto junta essas ideias: cria um *sink* nulo chamado `stream`, torna-o o padrão, e grava do **monitor** dele, que se chama `stream.monitor`.

```mermaid
flowchart LR
    J["hl2_linux (o jogo)"]
    SK["sink nulo 'stream'<br/>(padrão)"]
    L["descartado"]
    M["source 'stream.monitor'"]
    F["ffmpeg -f pulse -i stream.monitor"]
    J -- "toca" --> SK
    SK --> L
    SK -. "cópia" .-> M
    M -- "grava" --> F
```

> 💡 **Analogia.** O *sink* nulo com o monitor é um `Stream.Null` com uma derivação: o som vai para o nada, mas alguém pode ficar escutando a cópia. Onde a analogia deixa de valer: o monitor entrega a **mistura** de tudo o que toca no *sink*. Se outro programa do contêiner tocar um som (um aviso da Steam, por exemplo), ele entra na gravação junto com o jogo.

### `XDG_RUNTIME_DIR`: onde os programas se encontram

Num Linux de desktop, quando você faz login, o sistema cria uma pasta só sua para arquivos temporários de execução (sockets, travas), normalmente `/run/user/<id>`, e avisa os programas pela variável **`XDG_RUNTIME_DIR`**. É uma convenção: o PulseAudio cria o socket dele em `$XDG_RUNTIME_DIR/pulse/native`, e os clientes de som procuram exatamente ali.

Num contêiner ninguém faz login, então ninguém cria essa pasta. O script de entrada cria uma (`/tmp/runtime-stream`), com acesso só para o dono, e exporta a variável. O projeto aproveita a mesma pasta para o arquivo de senha da tela remota (`vnc.pass`) e para a saída do jogo (`game.log`).

### Tela remota: x11vnc, websockify e noVNC

**VNC** (*Virtual Network Computing*) é um jeito de ver e controlar uma tela pela rede: o servidor manda retângulos de pixels, o cliente manda teclas e movimentos do mouse. São três programas em fila:

| Programa | O que faz | Porta |
|---|---|---|
| **x11vnc** | Um servidor VNC que **se pendura numa tela X que já existe** (a `:0` do Xvfb): lê os pixels dela e injeta nela o teclado e o mouse que chegam | `5900`, só em `localhost` do contêiner |
| **websockify** | Uma ponte. O navegador não abre conexões TCP comuns, só HTTP e WebSocket; o websockify recebe WebSocket de um lado e fala TCP com o x11vnc do outro. Com `--web`, também serve arquivos estáticos | `6080` |
| **noVNC** | Um cliente VNC escrito em JavaScript. São os arquivos estáticos (`vnc.html` e companhia) que o websockify serve | no navegador |

Da sua máquina até a tela virtual, o caminho completo é este:

```mermaid
flowchart LR
    subgraph PC["Seu computador"]
        B["Navegador<br/>http://localhost:6081/vnc.html"]
        T1["ssh -L 6081:127.0.0.1:6081"]
    end
    subgraph HOST["Máquina de transmissão"]
        T2["sshd"]
        P["127.0.0.1:6081<br/>(porta publicada pelo Compose)"]
        subgraph C["Contêiner servidor-1"]
            W["websockify :6080<br/>+ arquivos do noVNC"]
            V["x11vnc :5900<br/>(localhost)"]
            X["Xvfb :0"]
        end
    end
    B --> T1
    T1 -- "túnel SSH (criptografado)" --> T2
    T2 --> P
    P --> W
    W --> V
    V --> X
```

Por que tantas camadas de "só local"?

- A senha do VNC é fraca por natureza: o protocolo usa no máximo **8 caracteres** dela, e a conversa não é criptografada.
- Quem alcança essa tela controla a Steam com o login feito.

Por isso: o x11vnc só aceita conexões de dentro do contêiner (`-localhost`), o Compose publica a porta só em `127.0.0.1` da máquina, e você chega lá por um **túnel SSH**, que é quem de fato autentica (pela sua chave) e criptografa. E a tela remota só existe enquanto a variável `VNC_PASSWORD` está definida: terminada a primeira configuração, tira-se a variável e nada disso sobe.

### O `entrypoint.sh`, linha a linha

O script [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh) (dentro da imagem, `/usr/local/bin/stream-entrypoint`) é o que o tini executa quando o contêiner inicia.

```sh
#!/bin/sh
set -eu
```

`#!/bin/sh` escolhe o interpretador. `set -e` faz o script **parar no primeiro comando que falhar**; `set -u` faz o uso de uma variável não definida virar erro. Sem isso, um shell segue em frente depois de um erro, como um `try` com `catch` vazio em cada linha.

```sh
export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/tmp/runtime-stream}"
mkdir -p "$XDG_RUNTIME_DIR"
chmod 700 "$XDG_RUNTIME_DIR"
```

`${VAR:-padrão}` lê "o valor de `VAR` ou, se estiver vazia, `padrão`" (o `??` do C#). `export` faz a variável valer para os processos filhos. `mkdir -p` cria a pasta sem reclamar se ela já existe. `chmod 700` dá acesso só ao dono.

```sh
display_number="${DISPLAY#:}"
rm -f "/tmp/.X${display_number}-lock"
```

`${DISPLAY#:}` remove o `:` do começo: de `:0` sobra `0`. O Xvfb cria um arquivo de trava `/tmp/.X0-lock` para impedir dois servidores na mesma tela. Se o contêiner foi **reiniciado** (e não recriado), o `/tmp` é o mesmo de antes e a trava antiga ainda está lá, de um Xvfb que já morreu. O `rm -f` a apaga para o novo conseguir subir.

```sh
Xvfb "$DISPLAY" -screen 0 "${SCREEN_WIDTH}x${SCREEN_HEIGHT}x24" -nolisten tcp &
```

Sobe a tela. `-screen 0 1920x1080x24` cria a tela 0 com 1920 por 1080 pixels e 24 bits de cor (os valores vêm do `ENV` da imagem). `-nolisten tcp` faz o servidor aceitar conexões só pelo socket em `/tmp/.X11-unix`, não pela rede. O `&` no fim roda o comando **em segundo plano**: o script segue sem esperar o Xvfb terminar (ele nunca termina).

```sh
attempts=0
until [ -S "/tmp/.X11-unix/X${display_number}" ]; do
    attempts=$((attempts + 1))
    if [ "$attempts" -gt 50 ]; then
        echo "The screen did not start." >&2
        exit 1
    fi
    sleep 0.2
done
```

Como o Xvfb subiu em segundo plano, é preciso **esperar** ele ficar pronto. `[ -S arquivo ]` testa se o arquivo existe e é um socket. O laço tenta 50 vezes com 0,2 s entre elas: 10 s no máximo. Se não aparecer, o script escreve o erro na saída de erro (`>&2`) e sai com código 1; o contêiner para e o Docker o reinicia.

```sh
pulseaudio --daemonize=yes --exit-idle-time=-1
pactl load-module module-null-sink sink_name=stream > /dev/null
pactl set-default-sink stream
```

| Comando | O que faz |
|---|---|
| `pulseaudio --daemonize=yes` | Sobe o servidor de som e o manda para segundo plano por conta própria (o comando só retorna quando o servidor está pronto, por isso aqui não há laço de espera) |
| `--exit-idle-time=-1` | Não se encerra por ficar sem clientes. Sem isso, o servidor de um usuário se desliga depois de um tempo ocioso, e entre uma partida e outra não há ninguém tocando som |
| `pactl load-module module-null-sink sink_name=stream` | Cria o *sink* nulo `stream`. O `pactl` é o controle remoto do PulseAudio; `> /dev/null` esconde o número do módulo que ele imprime |
| `pactl set-default-sink stream` | Faz desse *sink* o padrão: um programa que não escolhe destino toca nele |

```sh
if [ -n "${VNC_PASSWORD:-}" ]; then
    x11vnc -storepasswd "$VNC_PASSWORD" "$XDG_RUNTIME_DIR/vnc.pass" > /dev/null
    x11vnc -display "$DISPLAY" -rfbauth "$XDG_RUNTIME_DIR/vnc.pass" -rfbport 5900 -localhost -forever -shared -quiet -bg
    websockify --web /usr/share/novnc 6080 localhost:5900 > /dev/null 2>&1 &
fi

unset VNC_PASSWORD
```

`[ -n "..." ]` é verdadeiro quando o texto **não** é vazio. O `${VNC_PASSWORD:-}` (padrão vazio) evita que o `set -u` acuse erro quando a variável não existe. Então: **sem `VNC_PASSWORD`, nada de tela remota**.

O `unset VNC_PASSWORD` do fim (desde 2026-12-24) apaga a variável do script. A senha já está gravada no arquivo que o `x11vnc` lê; daí em diante, nenhum processo iniciado pelo script (a Steam, o programa, o jogo) a recebe em texto. O `unset` não alcança quem veio **antes** do script: o `tini`, o processo nº 1 do contêiner, recebeu a senha do Docker e fica com ela no próprio ambiente (`/proc/1/environ`, legível por processos do mesmo usuário) enquanto o contêiner existir. É mais um motivo para esvaziar a variável e recriar o contêiner assim que o login terminar.

| Parte | O que faz |
|---|---|
| `x11vnc -storepasswd senha arquivo` | Grava a senha, no formato do VNC, num arquivo |
| `-display "$DISPLAY"` | Qual tela exportar: a `:0` |
| `-rfbauth arquivo` | Exige a senha guardada naquele arquivo |
| `-rfbport 5900` | Porta do VNC (RFB, *Remote Framebuffer*, é o nome do protocolo) |
| `-localhost` | Só aceita conexões vindas do próprio contêiner |
| `-forever` | Continua no ar depois que o primeiro cliente desconecta (o padrão é encerrar) |
| `-shared` | Aceita mais de um cliente ao mesmo tempo |
| `-quiet -bg` | Fala pouco e vai para segundo plano depois de preparado |
| `websockify --web /usr/share/novnc 6080 localhost:5900` | Escuta na `6080`, serve os arquivos do noVNC e repassa o WebSocket para o x11vnc na `5900` |

```sh
if [ "$STREAM_STEAM" = "1" ]; then
    (
        # The program reads these names in any letter case, so Steam must lose them in any case too.
        for name in $(env | sed -n "s/^\([Ss][Tt][Rr][Ee][Aa][Mm]__[^=]*\)=.*/\1/p"); do
            unset "$name"
        done

        exec steam -silent > /dev/null 2>&1
    ) &
fi
```

Sobe o cliente da Steam em segundo plano, sem janela, com a saída descartada. Os parênteses abrem um subshell, e o laço apaga nele as variáveis `Stream__*`, escritas em qualquer caixa de letra, antes de a Steam nascer: ela não precisa das configurações do programa nem dos segredos do YouTube (desde 2026-12-24; o trecho é explicado em [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md)). `STREAM_STEAM=0` pula esta etapa: é o que o teste do contêiner faz, por não ter Steam. Repare que a Steam é iniciada **sem** `vglrun`: ela nunca usa a placa de vídeo ([caso 2](03-placa-de-video-no-conteiner.md#caso-2-a-steam-não-roda-sob-o-virtualgl)).

```sh
exec dotnet /app/L4D2MatchStream.dll --SettingsFile=/etc/match-stream/appsettings.json "$@"
```

A última linha inicia o programa. Dois detalhes:

- **`exec`** não cria um processo filho: ele **substitui** o shell pelo `dotnet`, no mesmo PID. Assim o filho direto do tini é o programa, e o `SIGTERM` de um `docker stop` chega nele, e não num shell que não saberia o que fazer.
- **`"$@"`** são os argumentos que o contêiner recebeu (o `command` do Compose, se houver), repassados ao programa.

A ordem do script inteiro:

```mermaid
sequenceDiagram
    autonumber
    participant T as tini (PID 1)
    participant E as stream-entrypoint
    participant X as Xvfb
    participant PA as PulseAudio
    participant V as x11vnc + websockify
    participant S as Steam
    participant D as dotnet (o programa)
    T->>E: executa
    E->>E: cria /tmp/runtime-stream, apaga a trava antiga da tela
    E->>X: inicia em segundo plano
    E->>E: espera o socket /tmp/.X11-unix/X0 (até 10 s)
    E->>PA: inicia, cria o sink "stream" e o torna padrão
    opt VNC_PASSWORD definida
        E->>V: inicia a tela remota (5900 e 6080)
    end
    E->>E: unset VNC_PASSWORD
    opt STREAM_STEAM = 1
        E->>S: steam -silent, em segundo plano, sem as variáveis Stream__*
    end
    E->>D: exec (o shell vira o dotnet)
    Note over D: daí em diante, o programa abre o jogo<br/>e os ffmpeg, que herdam DISPLAY e XDG_RUNTIME_DIR<br/>(o jogo, sem as variáveis Stream__*)
```

## Exemplo concreto

O caminho de um quadro e de um instante de som, do jogo até o arquivo:

| Passo | Imagem | Som |
|---|---|---|
| 1. O jogo produz | Um quadro do tamanho escolhido no site (1920x1080 no padrão) | Um trecho de áudio |
| 2. Entrega a | Xvfb, pela conexão em `/tmp/.X11-unix/X0` | PulseAudio, pelo socket em `/tmp/runtime-stream/pulse/native` |
| 3. Fica em | O *framebuffer* da tela `:0` | O *sink* `stream` (descartado) e o monitor dele |
| 4. O `ffmpeg` lê com | `-f x11grab -video_size {width}x{height} -i :0`: só o retângulo da janela | `-f pulse -i stream.monitor` |
| 5. Vira | H.264 | AAC |
| 6. Termina em | Um segmento `.ts` de 2 s na pasta de buffer, com os dois juntos | |

No teste ponta a ponta de 2026-12-23, o vídeo que chegou ao servidor RTMP era H.264 em 1280x720 com AAC a 48 kHz e o som do jogo: os dois caminhos funcionaram juntos na máquina real. Naquele dia a tela e a janela tinham o mesmo tamanho, 1280x720.

## 🧪 Experimente

Na máquina de transmissão, na pasta da instalação (`~/l4d2-match-stream`):

```bash
# 1. O socket da tela :0 existe?
docker compose exec servidor-1 ls -l /tmp/.X11-unix
# srwxrwxrwx ... X0      (o "s" do começo é de socket)

# 2. Uma foto da tela virtual, sem tela remota
docker compose exec servidor-1 ffmpeg -loglevel error -f x11grab -video_size 1920x1080 -i :0 -frames:v 1 -y /tmp/tela.png
docker compose cp servidor-1:/tmp/tela.png .
# abra o tela.png: tela preta se nada está aberto, o jogo se há partida
# em 720p o jogo aparece no canto superior esquerdo, com o resto da tela preto

# 3. O servidor de som, o sink e o monitor
docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 pactl info
docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 pactl list short sinks
docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 pactl list short sources
# procure "Default Sink: stream" no primeiro e "stream.monitor" no último

# 4. Cinco segundos do que está tocando
docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 ffmpeg -loglevel error -f pulse -i stream.monitor -t 5 -y /tmp/som.wav
docker compose cp servidor-1:/tmp/som.wav .
```

O `-e XDG_RUNTIME_DIR=...` nos comandos de som tem um motivo que vale entender: essa variável é exportada **pelo script de entrada**, então só existe para os filhos dele. Um `docker compose exec` cria um processo novo, fora dessa família, que só enxerga as variáveis do `ENV` da imagem e do `env_file`. `DISPLAY` está no `ENV`, por isso o passo 2 não precisa de nada.

Para ver a tela remota de verdade:

```bash
# na máquina de transmissão: defina VNC_PASSWORD=<senha de até 8 caracteres> no servidor-1.env e recrie o contêiner
docker compose up -d servidor-1

# no seu computador: o túnel
ssh -L 6081:127.0.0.1:6081 <usuario>@<maquina-de-transmissao>

# no navegador do seu computador
# http://localhost:6081/vnc.html
```

Depois, apague o valor de `VNC_PASSWORD` e rode `docker compose up -d servidor-1` de novo.

Sem a máquina de transmissão, o teste do contêiner roda em qualquer computador com Docker, sem Steam e sem placa de vídeo, com uma janela substituta no lugar do jogo:

```bash
cd tests/container
docker compose up --build -d
# espere uns 30 s: a "partida" do teste começa sozinha e abre a janela substituta
docker compose exec stream ffmpeg -loglevel error -f x11grab -video_size 1280x720 -i :0 -frames:v 1 -y /tmp/tela.png
docker compose cp stream:/tmp/tela.png .
docker compose down
```

No teste a janela substituta tem 1280x720, e é esse retângulo que o comando fotografa.

## E se...?

| Situação | O que acontece |
|---|---|
| **O Xvfb não sobe em 10 s** | O script imprime "The screen did not start." e sai com erro; o contêiner para e o `restart: unless-stopped` tenta de novo |
| **A trava `/tmp/.X0-lock` ficou de uma execução anterior** | É apagada antes de o Xvfb iniciar. Sem essa linha, o Xvfb se recusaria a subir depois de um `restart` |
| **`VNC_PASSWORD` vazia ou ausente** | x11vnc e websockify não são iniciados. A porta `6081` da máquina fica publicada, mas não há ninguém escutando do outro lado |
| **Senha do VNC com mais de 8 caracteres** | Só os 8 primeiros contam. É um limite do protocolo |
| **Uma janela da Steam aparece por cima do jogo** | O `ffmpeg` grava um **retângulo da tela**, não a janela do jogo: o que estiver na frente, dentro do retângulo, vai para a live. Não há gerenciador de janelas para mandar a janela para trás |
| **Outro programa toca um som** | Entra na gravação: o monitor entrega a mistura de tudo o que toca no *sink* padrão |
| **O PulseAudio morre** | A entrada de som do `ffmpeg` falha e a captura para. O programa tenta reiniciar a captura, mas nada no projeto reinicia o PulseAudio: só um reinício do contêiner resolve. Situação **não testada** |
| **Mudar `SCREEN_WIDTH`/`SCREEN_HEIGHT`** | Só a tela muda. O tamanho do jogo e o da captura vêm do site (`{width}` e `{height}`), não destas variáveis. A tela precisa ser pelo menos do tamanho da maior qualidade do site, 1920x1080: é o padrão da imagem. Uma tela menor que a janela do jogo **não foi testada** |
| **A qualidade do site for 720p** | A tela continua com 1920x1080. A janela de 1280x720 fica no canto superior esquerdo e o `ffmpeg` lê só esse retângulo. Testado em 2026-12-24 |
| **Alguém na rede tenta abrir `http://<maquina>:6081`** | Não conecta: a porta está publicada só em `127.0.0.1` |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `Dockerfile`, linha do `apt-get install` | Instala `xvfb`, `pulseaudio`, `x11vnc`, `novnc`, `websockify` | [`Dockerfile`](../../Dockerfile) |
| `Dockerfile`, `ENV` | `DISPLAY=:0`, `SCREEN_WIDTH=1920`, `SCREEN_HEIGHT=1080` | [`Dockerfile`](../../Dockerfile) |
| `Dockerfile`, `mkdir /tmp/.X11-unix` + `chmod 1777` | Deixa pronta a pasta dos sockets para o usuário `stream` | [Contêineres e Docker](01-conteineres-e-docker.md#o-dockerfile-real-em-dois-estágios) |
| `entrypoint.sh` | Sobe tela, som, tela remota opcional, Steam e o programa | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) · [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| `deploy/docker/appsettings.json`, `Game:Arguments` | `-w {width} -h {height} -x 0 -y 0`: a janela do jogo, no canto da tela | [`appsettings.json`](../../deploy/docker/appsettings.json) · [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md) |
| `deploy/docker/appsettings.json`, `Capture:InputArguments` | `-f pulse -i stream.monitor` e `-f x11grab ... -video_size {width}x{height} ... -i :0`: as duas entradas da captura | [`appsettings.json`](../../deploy/docker/appsettings.json) · [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md) |
| `docker-compose.yml`, `ports` | `127.0.0.1:6081:6080` | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| `game.sh` | Usa `$XDG_RUNTIME_DIR` para o `game.log` | [`game.sh`](../../deploy/docker/game.sh) |
| Operação | O login na Steam pela tela remota | [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Servidor X × cliente X** | O servidor é o dono da tela (Xvfb). Os clientes são os programas (jogo, Steam, `ffmpeg`). É o contrário do que "servidor" sugere na web |
| **Xvfb × placa de vídeo** | O Xvfb é só a tela. Quem faz o desenho 3D na placa é outra peça, o VirtualGL |
| **Xvfb × x11vnc** | O Xvfb **é** a tela. O x11vnc só **mostra** uma tela que já existe |
| ***Sink* × *source*** | No *sink* se toca; do *source* se grava |
| ***Sink* `stream` × `stream.monitor`** | O primeiro é o destino do som do jogo. O segundo é o *source* de onde o `ffmpeg` grava esse mesmo som |
| **x11vnc × noVNC × websockify** | Servidor VNC, cliente VNC em JavaScript, e a ponte WebSocket↔TCP entre os dois |
| **Porta `5900` × `6080` × `6081`** | VNC puro dentro do contêiner; WebSocket/HTTP dentro do contêiner; a `6080` publicada em `127.0.0.1` da máquina |
| **`&` × `exec`** | `&` inicia um filho e segue adiante. `exec` troca o processo atual pelo novo: não há "depois" |
| **Variável do `ENV` × variável do `export`** | A do `ENV` da imagem vale para qualquer processo do contêiner, inclusive os do `docker exec`. A do `export` no script só vale para os filhos do script |

## Veja também

- [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md): como o jogo desenha na placa se a tela é o Xvfb.
- [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md): as entradas `x11grab` e `pulse` em detalhe.
- [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md): o que a Steam faz nessa tela.
- [Primeira configuração](../04-operacao/02-primeira-configuracao.md): o passo a passo com a tela remota.
- [Runbook](../04-operacao/04-runbook.md): como olhar a tela e o som quando algo dá errado.

📚 [Xvfb(1)](https://www.x.org/releases/current/doc/man/man1/Xvfb.1.xhtml) · [X(7): visão geral do X11](https://www.x.org/releases/current/doc/man/man7/X.7.xhtml) · [PulseAudio: módulos (`module-null-sink`)](https://www.freedesktop.org/wiki/Software/PulseAudio/Documentation/User/Modules/) · [XDG Base Directory Specification](https://specifications.freedesktop.org/basedir-spec/latest/) · [x11vnc](https://github.com/LibVNC/x11vnc) · [noVNC](https://novnc.com/info.html) · [websockify](https://github.com/novnc/websockify) · [ssh(1), opção `-L`](https://man.openbsd.org/ssh#L)

## ✅ Autoavaliação

1. O jogo "pensa" que está desenhando numa tela. Quem é o servidor X do contêiner, onde está a imagem, e como o jogo sabe onde se conectar?
   <details><summary>Resposta</summary>

   O servidor X é o Xvfb, e a imagem fica num bloco de memória (o *framebuffer*). O jogo lê a variável `DISPLAY=:0`, definida no `ENV` da imagem, e se conecta ao socket `/tmp/.X11-unix/X0`.
   </details>

2. O som do jogo vai para um *sink* nulo, que descarta tudo. Como o `ffmpeg` consegue gravá-lo?
   <details><summary>Resposta</summary>

   Todo *sink* do PulseAudio tem um *source* de monitor, que entrega uma cópia do que é tocado nele. O `ffmpeg` grava de `stream.monitor`.
   </details>

3. Por que o script apaga `/tmp/.X0-lock` antes de iniciar o Xvfb?
   <details><summary>Resposta</summary>

   Porque num reinício do mesmo contêiner o `/tmp` continua igual, e a trava criada pelo Xvfb anterior (que já morreu) ainda está lá. Com ela, o Xvfb novo se recusaria a subir na tela `:0`.
   </details>

4. Cite as três barreiras entre a tela remota e a rede, e diga por que a senha do VNC sozinha não basta.
   <details><summary>Resposta</summary>

   O x11vnc só escuta em `localhost` do contêiner; o Compose publica a porta só em `127.0.0.1` da máquina; e o acesso é por túnel SSH, com a tela remota existindo só enquanto `VNC_PASSWORD` está definida. A senha sozinha não basta porque o VNC usa no máximo 8 caracteres dela e não criptografa a conversa.
   </details>

5. Por que a última linha do script usa `exec dotnet ...` em vez de só `dotnet ...`?
   <details><summary>Resposta</summary>

   Com `exec`, o shell é substituído pelo `dotnet` no mesmo processo. O programa passa a ser o filho direto do tini e recebe o `SIGTERM` de um `docker stop`. Sem `exec`, o sinal chegaria ao shell, que ficaria parado esperando o `dotnet` terminar.
   </details>

6. `docker compose exec servidor-1 pactl info` falha, mas o `ffmpeg` iniciado pelo programa grava o som normalmente. Por quê?
   <details><summary>Resposta</summary>

   O `pactl` procura o socket do PulseAudio em `$XDG_RUNTIME_DIR/pulse/native`. Essa variável é exportada pelo script de entrada, então existe para o programa e para os filhos dele (o `ffmpeg`), mas não para um processo criado por `docker compose exec`. Passando `-e XDG_RUNTIME_DIR=/tmp/runtime-stream`, funciona.
   </details>
