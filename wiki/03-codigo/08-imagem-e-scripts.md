# Imagem e scripts

[← Diretor da sessão](07-diretor-da-sessao.md) · [Início](../README.md) · Próximo: [Plugin da câmera →](09-plugin-stream-camera.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** a imagem é um Ubuntu 24.04 com tela virtual, som, `ffmpeg`, Steam e o programa .NET; dois scripts de shell ligam tudo (`stream-entrypoint` sobe o ambiente, `stream-game` abre o jogo) e um arquivo JSON diz ao programa como abrir o jogo e como capturar.

Esta página lê cinco arquivos, na ordem em que eles entram em cena:

| Arquivo | O que é | Onde fica dentro da imagem |
|---|---|---|
| [`Dockerfile`](../../Dockerfile) | A receita da imagem | — |
| [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh) | O que roda quando o contêiner inicia | `/usr/local/bin/stream-entrypoint` |
| [`deploy/docker/game.sh`](../../deploy/docker/game.sh) | Como o jogo é aberto | `/usr/local/bin/stream-game` |
| [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) | Configurações que valem para todo contêiner | `/etc/match-stream/appsettings.json` |
| [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) | Um contêiner por servidor de jogo | fica na máquina, fora da imagem |

Os conceitos (o que é uma imagem, uma camada, um volume) estão em [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md). Aqui o assunto é **este** Dockerfile, linha por linha.

```mermaid
flowchart TB
    subgraph build["docker build"]
        S1["Estágio 1: SDK do .NET<br/>dotnet restore + publish"] -->|"/app"| S2["Estágio 2: Ubuntu 24.04<br/>pacotes + VirtualGL + runtime do .NET"]
    end
    S2 --> IMG["Imagem<br/>ghcr.io/altair-sossai/l4d2-match-stream"]
    IMG -->|"docker compose up"| C["Contêiner"]
    subgraph run["Dentro do contêiner"]
        T["tini (PID 1)"] --> E["stream-entrypoint"]
        E --> X["Xvfb :0"]
        E --> P["PulseAudio + sink 'stream'"]
        E -. "só com VNC_PASSWORD" .-> V["x11vnc + websockify"]
        E --> ST["steam -silent"]
        E ==>|"exec"| D["dotnet L4D2MatchStream.dll"]
        D -->|"partida detectada"| G["stream-game → hl2_linux"]
        D --> F["ffmpeg (captura e envio)"]
    end
    C --> T
```

---

## 1. O `Dockerfile`

> 💡 **Analogia.** `dotnet publish` gera uma pasta com o seu programa. O Dockerfile gera essa pasta **mais** o sistema operacional inteiro, já com tudo instalado: é um "instalador que traz a máquina junto". A analogia deixa de valer num ponto importante: o contêiner **não tem kernel próprio**, usa o do host. É por isso que o driver da NVIDIA é instalado na máquina, e não na imagem ([Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md)).

O arquivo tem **dois estágios**. Cada `FROM` começa uma imagem nova; só a última vira a imagem final.

### Estágio 1: compilar (linhas 1 a 6)

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/L4D2MatchStream/L4D2MatchStream.csproj src/L4D2MatchStream/
RUN dotnet restore src/L4D2MatchStream/L4D2MatchStream.csproj --runtime linux-x64
COPY src/ src/
RUN dotnet publish src/L4D2MatchStream --configuration Release --no-restore --runtime linux-x64 --no-self-contained --output /app -p:UseAppHost=false
```

| Linha | O que faz | Por quê |
|---|---|---|
| `FROM ...sdk:11.0 AS build` | Parte da imagem oficial com o **SDK** do .NET 11 e dá a ela o nome `build` | O SDK (compilador, NuGet) pesa centenas de MB e só serve para compilar. Com o nome, o estágio 2 copia dele só o resultado |
| `WORKDIR /source` | Cria a pasta e entra nela (um `cd` que vale para as próximas instruções) | — |
| `COPY ...csproj ...` + `RUN dotnet restore` | Copia **só** o `.csproj` e baixa os pacotes NuGet | Cache de camadas: o Docker só refaz uma instrução quando algo que ela usa mudou. Mudar um `.cs` não muda o `.csproj`, então o `restore` (lento) vem do cache |
| `COPY src/ src/` | Copia o código | A partir daqui toda mudança de código invalida o cache |
| `dotnet publish ... --no-restore --output /app` | Compila em Release para `/app` | `--no-restore` porque a camada anterior já restaurou |
| `--runtime linux-x64`, no `restore` e no `publish` | Publica para Linux de 64 bits: das bibliotecas com uma parte nativa por sistema, só a de Linux x64 vai para `/app` | De 2026-12-30: a biblioteca que desenha a HUD (SkiaSharp) tem uma parte nativa ([A HUD da transmissão](14-hud-da-transmissao.md)). O `restore` leva a mesma opção porque o `publish` usa `--no-restore` |
| `--no-self-contained` | O runtime do .NET **não** vai junto na pasta | Ele é copiado da imagem `runtime:11.0`, no estágio 2 |
| `-p:UseAppHost=false` | Não gera o executável nativo `L4D2MatchStream` | O programa é iniciado com `dotnet L4D2MatchStream.dll`; o lançador nativo seria um arquivo a mais sem uso |

O [`.dockerignore`](../../.dockerignore) deixa de fora do build `bin`, `obj`, `.git`, `.github`, `wiki`, `branding`, `plugins`, `tests` e todo `*.md`: o que não é enviado ao Docker não invalida cache nem entra na imagem por engano.

### Estágio 2: a imagem que roda (linhas 8 a 58)

```dockerfile
FROM ubuntu:24.04
ARG VIRTUALGL_VERSION=3.1.5
ARG VIRTUALGL_SHA256=df3f7788ce41b182a47c0d298e5cd6d2d63579522cb41825970b7726e825485e
ARG VIRTUALGL32_SHA256=7dc63ecb47d7ab9cb486bb21a9a968dee853380da760cc7f36f616d09ec62b9e
ENV DEBIAN_FRONTEND=noninteractive
```

| Linha | O que faz |
|---|---|
| `FROM ubuntu:24.04` | Começa de novo, de um Ubuntu limpo. Nada do estágio 1 vem junto, a não ser o que for copiado com `COPY --from=build` |
| `ARG VIRTUALGL_VERSION=3.1.5` | Variável que só existe **durante o build**. Trocar a versão do VirtualGL é `docker build --build-arg VIRTUALGL_VERSION=...` (e os dois resumos abaixo, juntos) |
| `ARG VIRTUALGL_SHA256=...` e `ARG VIRTUALGL32_SHA256=...` | O resumo SHA-256 esperado de cada um dos dois pacotes do VirtualGL. Veja [a conferência dos pacotes](#a-conferência-dos-pacotes-baixados) |
| `ENV DEBIAN_FRONTEND=noninteractive` | Variável que fica **na imagem**. Diz ao `apt` para nunca abrir uma pergunta na tela (num build não há ninguém para responder) |

#### O `RUN` grande (linhas 13 a 36)

É **uma instrução só**, com os comandos ligados por `&&` (o seguinte só roda se o anterior deu certo) e quebrada em linhas com `\`. O motivo é o modo como as camadas funcionam: cada instrução gera uma camada, e um arquivo apagado numa camada posterior continua ocupando espaço na anterior. Baixar, instalar e limpar no mesmo `RUN` é o que impede os `.deb` e as listas do `apt` de ficarem na imagem.

```dockerfile
RUN dpkg --add-architecture i386 \
    && apt-get update \
    && echo steam steam/question select "I AGREE" | debconf-set-selections \
    && echo steam steam/license note "" | debconf-set-selections \
    && apt-get install --yes --no-install-recommends \
        ca-certificates curl dbus-x11 ffmpeg fonts-dejavu-core fonts-noto-cjk fonts-noto-core libfontconfig1 libicu74 locales mesa-utils novnc pulseaudio \
        steam-installer tini tzdata websockify x11-xserver-utils x11vnc xvfb xz-utils zenity \
        libegl1 libegl1:i386 libgl1 libgl1:i386 libgl1-mesa-dri libgl1-mesa-dri:i386 libglx-mesa0 libglx-mesa0:i386 \
        libglu1-mesa libglu1-mesa:i386 libxtst6 libxtst6:i386 libxv1 libxv1:i386 \
```

| Trecho | O que faz | Por quê |
|---|---|---|
| `dpkg --add-architecture i386` | Autoriza instalar pacotes de **32 bits** (os que terminam em `:i386`) | O Left 4 Dead 2 é um programa de 32 bits |
| `apt-get update` | Baixa a lista de pacotes | Sem isso o `apt` da imagem base não conhece pacote nenhum |
| `echo steam steam/question select "I AGREE" \| debconf-set-selections` e a linha de baixo | Grava de antemão a resposta à pergunta de licença do pacote `steam-installer` | O instalador pergunta se você aceita o acordo da Steam; num build a pergunta travaria. Por isso o README diz que usar a imagem é aceitar o Acordo de Assinatura do Steam |
| `--yes` | Responde "sim" ao "deseja continuar?" | — |
| `--no-install-recommends` | Instala só as dependências obrigatórias | Imagem menor; o que é necessário está na lista de forma explícita |

O Dockerfile não tem comentários. A tabela abaixo diz o que cada pacote entrega e quem, na imagem, o usa:

| Grupo | Pacotes | Para quê |
|---|---|---|
| Base | `ca-certificates`, `curl`, `xz-utils` | Certificados para HTTPS (o programa fala com o site e com o YouTube; a Steam se baixa); `curl` baixa o VirtualGL neste mesmo `RUN`; `xz` descompacta o pacote com que a Steam se instala |
| Sistema | `locales`, `tzdata`, `tini` | Gerar o locale `en_US.UTF-8`; fuso horário pela variável `TZ` (a data do título da transmissão é a hora local); `tini` é o processo nº 1 do contêiner |
| .NET | `libicu74` | A biblioteca de internacionalização que o runtime do .NET procura no Linux |
| Tela | `xvfb`, `x11-xserver-utils`, `mesa-utils`, `fonts-dejavu-core`, `zenity`, `dbus-x11` | `Xvfb` é a tela virtual; utilitários do X (`xrandr`, `xset`...); `mesa-utils` traz o `glxgears`, que faz o papel do jogo no [teste de contêiner](../05-testes/01-o-que-foi-testado.md), e o `glxinfo`, para diagnóstico; fontes; `zenity` desenha os diálogos do instalador da Steam; `dbus-x11` dá à Steam o barramento de sessão que ela procura |
| HUD (2026-12-30) | `fonts-noto-core`, `fonts-noto-cjk`, `libfontconfig1` | As fontes Noto desenham, na HUD da transmissão, os caracteres que a fonte dela não tem (chinês, russo, árabe); a `libfontconfig1` é a biblioteca com que o desenho encontra as fontes instaladas ([A HUD da transmissão](14-hud-da-transmissao.md#as-letras-e-as-imagens)) |
| Som | `pulseaudio` | O servidor de som e o `pactl`, que o `entrypoint.sh` chama |
| Tela remota | `x11vnc`, `novnc`, `websockify` | Ver e clicar na tela virtual pelo navegador ([Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md)) |
| Vídeo | `ffmpeg` | Captura e envio ([Captura](04-captura.md), [Atraso e publicação](05-atraso-e-publicacao.md)) |
| Steam | `steam-installer` | O instalador da Steam do Ubuntu: põe o comando `steam` em `/usr/games`. Não traz a Steam em si, que é baixada no primeiro uso |
| OpenGL, 64 e 32 bits | `libegl1`, `libgl1`, `libgl1-mesa-dri`, `libglx-mesa0`, `libglu1-mesa` e os mesmos com `:i386` | As bibliotecas de desenho 3D que o jogo (32 bits) e a Steam (64 bits) carregam. As do Mesa também desenham por software quando não há placa (`STREAM_GPU=0`) |
| X, 64 e 32 bits | `libxtst6`, `libxv1` e os mesmos com `:i386` | Bibliotecas do X de que o VirtualGL depende |

```dockerfile
    && curl --fail --silent --show-error --location --output /tmp/virtualgl.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl_${VIRTUALGL_VERSION}_amd64.deb" \
    && curl --fail --silent --show-error --location --output /tmp/virtualgl32.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl32_${VIRTUALGL_VERSION}_amd64.deb" \
    && echo "${VIRTUALGL_SHA256}  /tmp/virtualgl.deb" | sha256sum --check \
    && echo "${VIRTUALGL32_SHA256}  /tmp/virtualgl32.deb" | sha256sum --check \
    && apt-get install --yes --no-install-recommends /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --force /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --recursive --force /var/lib/apt/lists/* \
```

| Trecho | O que faz | Por quê |
|---|---|---|
| `curl --fail` | Sai com erro quando o servidor responde 404 ou 500 | Sem `--fail` o `curl` gravaria a página de erro no `.deb` e o build só quebraria depois, com uma mensagem confusa |
| `--silent --show-error` | Sem barra de progresso, mas com a mensagem de erro | Log de build legível |
| `--location` | Segue redirecionamentos | O link de release do GitHub redireciona |
| Dois downloads | `virtualgl` (64 bits) e `virtualgl32` (32 bits) | O VirtualGL não está nos repositórios do Ubuntu; e o jogo, de 32 bits, só carrega a versão de 32 |
| `echo "<resumo>  <arquivo>" \| sha256sum --check` | Calcula o SHA-256 do arquivo baixado e compara com o esperado | Se for diferente, o comando falha e o build **para** antes de instalar |
| `apt-get install ... /tmp/*.deb` | Instala os arquivos locais | Diferente de `dpkg -i`, o `apt` resolve as dependências deles |
| Os dois `rm` | Apagam os `.deb` e as listas do `apt` | Limpeza na mesma camada |

##### A conferência dos pacotes baixados

Os pacotes do `apt` são conferidos pelo próprio `apt`, com as assinaturas do Ubuntu. Os dois `.deb` do VirtualGL **não**: vêm de um endereço de release no GitHub, baixados com `curl`, e são instalados como `root` durante o build. Até 2026-12-23 a imagem instalava o que viesse.

| | Antes | Desde 2026-12-24 |
|---|---|---|
| O que garante o conteúdo do `.deb` | Só o HTTPS (o arquivo veio daquele endereço) | O HTTPS **e** o resumo fixado no `Dockerfile` (o arquivo é **aquele** arquivo) |
| Se o arquivo da release for trocado | A imagem nova sairia com o pacote trocado, sem aviso | `sha256sum --check` falha, o build para, a pipeline fica vermelha |

`sha256sum --check` lê linhas no formato `<resumo>  <arquivo>` (dois espaços) e sai com erro se algum arquivo não bater. Como os comandos do `RUN` estão ligados por `&&`, a falha interrompe tudo.

> ⚠️ **Atenção.** Trocar `VIRTUALGL_VERSION` exige trocar os **dois** resumos junto. Com a versão nova e os resumos velhos, o build falha na conferência: é o comportamento certo, não um defeito. Calcule os resumos novos com `sha256sum` sobre os arquivos baixados de uma fonte em que você confia.

O que **não** foi fixado: as imagens de base (`ubuntu:24.04`, as imagens do .NET) continuam referenciadas por *tag*, que pode mudar de conteúdo com o tempo. Está em [Pontos de atenção](../06-pontos-de-atencao.md).

```dockerfile
    && locale-gen en_US.UTF-8 \
    && usermod --login stream --home /home/stream --move-home ubuntu \
    && groupmod --new-name stream ubuntu \
    && mkdir --parents /tmp/.X11-unix /var/lib/match-stream/buffer \
    && chmod 1777 /tmp/.X11-unix \
    && chown --recursive stream:stream /var/lib/match-stream
```

| Trecho | O que faz | Por quê |
|---|---|---|
| `locale-gen en_US.UTF-8` | Gera o locale que a variável `LANG` vai apontar | Sem ele programas avisam que o locale não existe e caem para ASCII |
| `usermod ... ubuntu` e `groupmod ...` | **Renomeiam** o usuário `ubuntu`, que a imagem do Ubuntu 24.04 já traz, para `stream`, com a pasta em `/home/stream` | O contêiner não roda como `root`. A Steam, aliás, se recusa a rodar como root |
| `mkdir ... /tmp/.X11-unix` + `chmod 1777` | Cria a pasta onde o X põe o socket da tela, com permissão de escrita para todos | O `Xvfb` vai rodar como `stream`, que não poderia criar essa pasta com as permissões certas |
| `mkdir ... /var/lib/match-stream/buffer` + `chown` | Cria a pasta dos segmentos de vídeo e a entrega ao usuário `stream` | É a fila do atraso ([Atraso e publicação](05-atraso-e-publicacao.md)) |

#### O runtime do .NET e o programa (linhas 37 a 43)

```dockerfile
COPY --from=mcr.microsoft.com/dotnet/runtime:11.0 /usr/share/dotnet /usr/share/dotnet
RUN ln --symbolic /usr/share/dotnet/dotnet /usr/bin/dotnet
WORKDIR /app
COPY --from=build /app .
COPY deploy/docker/appsettings.json /etc/match-stream/appsettings.json
COPY --chmod=755 deploy/docker/entrypoint.sh /usr/local/bin/stream-entrypoint
COPY --chmod=755 deploy/docker/game.sh /usr/local/bin/stream-game
```

| Linha | O que faz |
|---|---|
| `COPY --from=mcr.microsoft.com/dotnet/runtime:11.0 ...` | `--from` aceita também **outra imagem**, não só um estágio. Aqui ele copia a pasta do runtime do .NET 11 direto da imagem oficial da Microsoft. É mais simples do que configurar o repositório de pacotes da Microsoft dentro do Ubuntu |
| `ln --symbolic ...` | Cria o atalho `/usr/bin/dotnet`, para o comando `dotnet` estar no `PATH` |
| `COPY --from=build /app .` | Traz o programa compilado no estágio 1. O SDK fica para trás |
| `COPY deploy/docker/appsettings.json ...` | As configurações comuns a todo contêiner (seção 4) |
| `COPY --chmod=755 ...` | Copia os dois scripts já com permissão de execução e **sem a extensão `.sh`**: viram os comandos `stream-entrypoint` e `stream-game` |

#### Variáveis de ambiente (linhas 44 a 54)

```dockerfile
ENV DISPLAY=:0 \
    LANG=en_US.UTF-8 \
    PATH=/usr/games:$PATH \
    SCREEN_WIDTH=1920 \
    SCREEN_HEIGHT=1080 \
    GAME_VIDEO_SETTINGS="mat_antialias=4 mat_forceaniso=16" \
    STREAM_GPU=1 \
    STREAM_STEAM=1 \
    VGL_DISPLAY=egl \
    NVIDIA_VISIBLE_DEVICES=all \
    NVIDIA_DRIVER_CAPABILITIES=all
```

| Variável | Quem lê | O que faz |
|---|---|---|
| `DISPLAY=:0` | Todo programa gráfico, e o `entrypoint.sh` | O "endereço" da tela. Steam, jogo e `x11vnc` abrem a tela `:0`, que é a que o `Xvfb` cria |
| `LANG=en_US.UTF-8` | Todos | Idioma e codificação de texto |
| `PATH=/usr/games:$PATH` | O shell | O instalador do Ubuntu põe o comando `steam` em `/usr/games`, que não está no `PATH` padrão |
| `SCREEN_WIDTH=1920`, `SCREEN_HEIGHT=1080` | `entrypoint.sh` | Tamanho da tela virtual. É o da **maior** qualidade de vídeo que o site oferece: a janela do jogo abre no canto superior esquerdo, com o tamanho escolhido, e a tela precisa comportá-la |
| `GAME_VIDEO_SETTINGS` | `game.sh` | Gráficos do jogo, como pares `nome=valor` separados por espaços. O script os escreve no arquivo de vídeo do jogo antes de abri-lo. A imagem define antisserrilhado 4x e filtro anisotrópico 16x |
| `STREAM_GPU=1` | `game.sh` | `1`: o jogo roda por baixo do `vglrun` (desenha na placa). `0`: desenha por software |
| `STREAM_STEAM=1` | `entrypoint.sh` | `1`: inicia a Steam. `0`: não inicia (o teste de contêiner usa `0`) |
| `VGL_DISPLAY=egl` | VirtualGL | Diz ao VirtualGL para desenhar na placa pela interface EGL, que não precisa de um servidor X ligado à placa |
| `NVIDIA_VISIBLE_DEVICES=all`, `NVIDIA_DRIVER_CAPABILITIES=all` | O runtime `nvidia` do Docker, **no host** | Quais placas e quais partes do driver (desenho, vídeo/NVENC...) entram no contêiner |

> ⚠️ **Atenção.** Até 2026-12-24 a resolução estava escrita em **três** lugares, e os três precisavam mudar juntos: `SCREEN_WIDTH`/`SCREEN_HEIGHT` (a tela), `-w 1280 -h 720` (o jogo) e `-video_size 1280x720` (a captura). Hoje o tamanho do jogo e o da captura vêm do **site**, pelo mesmo `VideoFormat` (`{width}` e `{height}` no `appsettings.json`), e não podem se desencontrar. A tela ficou fixa em 1920x1080. Mudar `SCREEN_WIDTH`/`SCREEN_HEIGHT` não muda o vídeo: só a tela.

#### As quatro últimas linhas (55 a 58)

```dockerfile
USER stream
VOLUME ["/home/stream"]
EXPOSE 6080
ENTRYPOINT ["tini", "--", "stream-entrypoint"]
```

| Linha | O que faz |
|---|---|
| `USER stream` | Daqui em diante, e quando o contêiner rodar, o usuário é `stream` |
| `VOLUME ["/home/stream"]` | Declara que essa pasta guarda dados que **sobrevivem** ao contêiner. É onde a Steam se instala, guarda o login e baixa o jogo |
| `EXPOSE 6080` | Documenta a porta da tela remota. Não publica nada; quem publica é o `ports` do Compose |
| `ENTRYPOINT ["tini", "--", "stream-entrypoint"]` | O comando do contêiner. O `tini` é um "init" mínimo: como processo nº 1 ele repassa sinais (o `SIGTERM` do `docker stop`) e recolhe processos órfãos que terminaram. A Steam cria muitos |

### O que a imagem **não** tem

| Não tem | De onde vem |
|---|---|
| O jogo | A Steam baixa para o volume `/home/stream`, na [primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| A Steam em si | O `steam-installer` é só o lançador; a Steam se baixa no primeiro arranque, também para o volume |
| Conta Steam, senha, chave de transmissão | O login é feito uma vez por uma pessoa, pela tela remota; a chave de transmissão vem do arquivo `.env`. O acesso ao YouTube não fica na imagem nem na máquina: o programa o pede ao site |
| Driver da NVIDIA | Fica no host; o runtime `nvidia` monta as bibliotecas no contêiner quando ele inicia |

Por isso a imagem pode ser pública: não carrega nada que seja de alguém.

---

## 2. O `entrypoint.sh`

> 💡 **Analogia.** É o `Program.Main` do contêiner: a primeira coisa do projeto que roda. A analogia deixa de valer no fim do arquivo: um `Main` chama o resto do programa e continua existindo; este script **se transforma** no programa .NET (o `exec` da última linha) e deixa de existir.

```sh
#!/bin/sh
set -eu
```

| Linha | O que faz |
|---|---|
| `#!/bin/sh` | A "shebang": diz ao sistema qual interpretador roda o arquivo. `sh` é o shell básico, sem os extras do `bash` |
| `set -e` | O script **para** no primeiro comando que falhar. Sem isso o shell segue em frente depois de um erro, como um `On Error Resume Next` |
| `set -u` | Usar uma variável que não existe vira **erro**, em vez de texto vazio. Pega erro de digitação em nome de variável |

```sh
export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/tmp/runtime-stream}"
mkdir -p "$XDG_RUNTIME_DIR"
chmod 700 "$XDG_RUNTIME_DIR"
```

`XDG_RUNTIME_DIR` é a pasta onde programas de desktop guardam sockets e arquivos temporários da sessão. O PulseAudio põe o socket dele lá, e é por ele que o jogo e o `ffmpeg` o encontram. Num desktop quem cria essa pasta é o login; num contêiner não há login.

| Trecho | O que faz |
|---|---|
| `${XDG_RUNTIME_DIR:-/tmp/runtime-stream}` | "O valor da variável ou, se ela não existir ou estiver vazia, este padrão". É o `??` do shell, e o jeito de ler uma variável opcional sem esbarrar no `set -u` |
| `export` | Torna a variável visível para os processos **filhos** (PulseAudio, Steam, o programa e, por ele, o jogo e o `ffmpeg`) |
| `mkdir -p` | Cria a pasta; não reclama se já existe |
| `chmod 700` | Só o dono entra. É o que a convenção dessa pasta pede, e programas como o PulseAudio conferem a pasta antes de usá-la |

```sh
display_number="${DISPLAY#:}"

rm -rf "$XDG_RUNTIME_DIR/pulse"
rm -f "/tmp/.X${display_number}-lock" "/tmp/.X11-unix/X${display_number}"
```

(O script tem um comentário antes dos dois `rm`, que diz o porquê; ele foi tirado da listagem e está na tabela.)

| Trecho | O que faz |
|---|---|
| `${DISPLAY#:}` | Remove o `:` do começo: `:0` vira `0` |
| `rm -rf "$XDG_RUNTIME_DIR/pulse"` | Apaga a pasta que o servidor de som (PulseAudio) deixou na execução anterior, com o arquivo de processo dele. **Desde a noite de 2026-12-25.** `-r`: a pasta e o que há dentro; `-f`: sem erro se ela não existe |
| `rm -f /tmp/.X0-lock` | Apaga a trava que um `Xvfb` anterior deixou. Sem isso, o `Xvfb` novo se recusaria a subir. Esta linha é a mais antiga das três |
| `rm -f /tmp/.X11-unix/X0` | Apaga o socket que a tela anterior deixou. **Desde a noite de 2026-12-25.** O laço de espera, logo abaixo, pergunta "o socket existe?": com o socket antigo no lugar, a resposta seria "sim" antes de a tela nova estar pronta |

**Por que esses três restos existem.** Um contêiner que é **parado e iniciado de novo** (`docker compose stop` e `up -d` sem nada ter mudado, `docker compose restart`, ou a máquina ligando) é o **mesmo** contêiner: o `/tmp` dele continua lá, com os arquivos de processos que não existem mais. Só um contêiner **recriado** começa com o `/tmp` vazio. O volume não entra nessa conta: ele guarda o login da Steam e o jogo, e sobrevive aos dois casos.

**O que aconteceu sem as duas linhas novas.** Na noite de 2026-12-25, por volta das 21:42, um `docker compose stop` seguido de `docker compose up -d` no mesmo contêiner o deixou reiniciando sem parar, com o log cheio de `E: [pulseaudio] main.c: Daemon startup failed.`. O servidor de som achou o arquivo de processo antigo, tomou-o por um servidor rodando e não subiu; como o script roda com `set -e`, ele terminou ali; e o `restart: unless-stopped` iniciou o contêiner de novo, com os mesmos arquivos. A saída na hora foi recriar o contêiner (`docker compose up -d --force-recreate servidor-1`).

| O quê | Estado |
|---|---|
| A correção (pull request #17, segundo commit) | Vista em produção duas vezes na mesma noite (22:24 e 22:28): `stop` e `up -d` do mesmo contêiner, que voltou e funcionou |
| O socket antigo da tela enganando a espera | Achado na leitura do script. Não foi visto acontecer |
| Um reinício da máquina com a correção | **Feito em 2026-12-25, às 23:29:** segundos depois o contêiner estava de pé, sem reiniciar em laço. O reinício da manhã desse dia tinha voltado sozinho com o script antigo, e por que ele não caiu no defeito não foi investigado |

O relato de operação está no [Caso 21](../04-operacao/04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) do Runbook.

```sh
Xvfb "$DISPLAY" -screen 0 "${SCREEN_WIDTH}x${SCREEN_HEIGHT}x24" -nolisten tcp &
```

Sobe a tela virtual `:0` com 1920x1080 e 24 bits de cor. `-nolisten tcp` faz a tela aceitar conexões só pelo socket local. O `&` no fim manda o comando para **segundo plano**: o script não espera o `Xvfb` terminar (ele nunca termina).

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

Como o `Xvfb` foi para segundo plano, o script precisa **esperar a tela ficar pronta** antes de iniciar quem a usa.

| Trecho | O que faz |
|---|---|
| `[ -S arquivo ]` | Verdadeiro quando o arquivo existe e é um **socket**. O socket `/tmp/.X11-unix/X0` aparece quando o `Xvfb` está aceitando conexões |
| `until ...; do ... done` | Repete **até** a condição ser verdadeira (o contrário do `while`) |
| `$((attempts + 1))` | Conta aritmética |
| `-gt 50` com `sleep 0.2` | Desiste depois de 50 tentativas de 0,2 s: 10 segundos |
| `>&2` | Escreve na saída de **erro** |
| `exit 1` | Encerra com código de falha. O contêiner para, e o `restart: unless-stopped` do Compose o inicia de novo |

```sh
pulseaudio --daemonize=yes --exit-idle-time=-1
pactl load-module module-null-sink sink_name=stream > /dev/null
pactl set-default-sink stream
```

| Linha | O que faz |
|---|---|
| `pulseaudio --daemonize=yes` | Inicia o servidor de som e volta só quando ele está pronto (por isso não precisa de `&` nem de laço de espera) |
| `--exit-idle-time=-1` | Nunca encerra por falta de uso. O padrão é desligar depois de um tempo sem ninguém tocando som |
| `pactl load-module module-null-sink sink_name=stream` | Cria uma "caixa de som" chamada `stream` que não toca em lugar nenhum. Toda saída de som tem um **monitor**, uma entrada que ouve o que ela toca: aqui, `stream.monitor`, que é de onde o `ffmpeg` grava |
| `> /dev/null` | Joga fora o que o comando imprime (o número do módulo) |
| `pactl set-default-sink stream` | Faz dela a saída padrão: o jogo toca nela sem configurar nada |

```sh
if [ -n "${VNC_PASSWORD:-}" ]; then
    x11vnc -storepasswd "$VNC_PASSWORD" "$XDG_RUNTIME_DIR/vnc.pass" > /dev/null
    x11vnc -display "$DISPLAY" -rfbauth "$XDG_RUNTIME_DIR/vnc.pass" -rfbport 5900 -localhost -forever -shared -quiet -bg
    websockify --web /usr/share/novnc 6080 localhost:5900 > /dev/null 2>&1 &
fi
```

A tela remota só existe quando `VNC_PASSWORD` tem valor (`-n` = "texto não vazio"; o `:-` evita o erro do `set -u` quando a variável nem foi definida).

| Trecho | O que faz |
|---|---|
| `x11vnc -storepasswd` | Grava a senha, embaralhada, num arquivo. O protocolo VNC só usa os 8 primeiros caracteres |
| `-rfbauth arquivo` | Exige essa senha |
| `-rfbport 5900 -localhost` | Escuta na porta 5900, **só para conexões de dentro do contêiner** |
| `-forever -shared` | Não encerra quando o primeiro visitante sai; aceita mais de um ao mesmo tempo |
| `-bg` | Vai para segundo plano sozinho, depois de pronto |
| `websockify --web /usr/share/novnc 6080 localhost:5900` | Serve a página do noVNC na porta 6080 e traduz o WebSocket do navegador para a porta 5900 |
| `> /dev/null 2>&1` | Descarta a saída normal **e** a de erro (`2>&1` = "a saída 2, de erro, vai para onde a 1 está indo") |

```sh
unset VNC_PASSWORD
```

Uma linha só, acrescentada em 2026-12-24. A senha da tela remota já foi gravada (embaralhada) no arquivo que o `x11vnc` usa; a partir daqui ninguém mais precisa dela em texto. `unset` a apaga do ambiente do script, e tudo o que o script iniciar **depois** desta linha (a Steam, o programa, e por herança o jogo) nasce sem ela. O `unset` fica fora do `if` de propósito: vale também quando a variável está vazia.

> ⚠️ **O `unset` não alcança quem veio antes.** O script é filho do `tini`, o processo nº 1 do contêiner, e o `tini` recebeu do Docker o ambiente **original**, com a senha e com todas as `Stream__*`. Ele fica com esse ambiente enquanto o contêiner existir, e o Linux o mostra em `/proc/1/environ` a qualquer processo do mesmo usuário; no contêiner, todos rodam como `stream`. O `unset` tira a senha do que nasce **daqui em diante**; não a tira do contêiner.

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

| Trecho | O que faz |
|---|---|
| `( ... ) &` | Roda o bloco num **subshell**, em segundo plano. Um subshell é uma cópia do shell: o que ele muda no próprio ambiente não volta para o script principal |
| `env` | Lista as variáveis de ambiente, uma por linha, como `NOME=valor` |
| `sed -n "s/^\([Ss][Tt][Rr][Ee][Aa][Mm]__[^=]*\)=.*/\1/p"` | De cada linha que começa com `Stream__`, em qualquer caixa de letra (`STREAM__` e `stream__` também), deixa só o **nome**. O `-n` com o `p` do fim imprime só as linhas em que a troca aconteceu. Cada `[Ss]` aceita a letra maiúscula ou a minúscula: o programa lê esses nomes sem olhar a caixa, então uma variável `STREAM__HUB__KEY` também é configuração dele, e também precisa sumir |
| `for name in $(...)` + `unset "$name"` | Apaga cada uma dessas variáveis, **só dentro do subshell** |
| `exec steam -silent` | Troca o subshell pela Steam, que nasce sem nenhuma `Stream__*` |

Por que tudo isso? As variáveis `Stream__...` do arquivo `.env` configuram o programa, e uma delas é **segredo**: a **chave de transmissão** (`Stream__Hub__Key`), com que o programa lê no site o plano de transmissão e pede o acesso ao canal do YouTube. (Até 2026-12-24 os segredos eram outros: o segredo do cliente OAuth e o refresh token do YouTube ficavam aqui. Hoje eles moram no site, e a máquina nunca os vê.) O Docker entrega as variáveis a **todos** os processos do contêiner. Até 2026-12-23 a Steam as herdava, e o jogo também. Nenhum dos dois precisa delas, e os dois são programas de terceiros que carregam código que não é deste projeto.

```mermaid
flowchart TD
    D["Docker<br/>(.env: Stream__*, VNC_PASSWORD)"] --> T["tini (PID 1)<br/>fica com tudo"]
    T --> E["entrypoint.sh"]
    E -->|"unset VNC_PASSWORD"| E2["o resto do script"]
    E2 -->|"subshell sem Stream__*"| S["Steam<br/>0 variáveis Stream__*"]
    E2 -->|"exec, ambiente inteiro"| P["dotnet (o programa)<br/>todas as Stream__*"]
    P -->|"GameClient.Start remove Stream__*"| G["stream-game → hl2_linux<br/>0 variáveis Stream__*"]
```

| Processo | `Stream__*` | `VNC_PASSWORD` | Quem tira |
|---|---|---|---|
| O `tini` (PID 1) | **Todas** | **Sim**, se foi definida | Ninguém: é o ambiente que o Docker entregou, e dura o contêiner inteiro |
| O programa (`dotnet`) | Todas, entre elas `Stream__Hub__Key` | Não | O `unset` tira a senha; as `Stream__*` ficam (ele precisa delas) |
| A Steam | Nenhuma | Não | O subshell do `entrypoint.sh` |
| O jogo (`hl2_linux`) | Nenhuma | Não | `GameClient.Start` ([Cliente do jogo](03-cliente-do-jogo.md)) |

Foi conferido no teste de 2026-12-24, lendo o ambiente dos processos dentro do contêiner: a Steam e o `hl2_linux` tinham **0** variáveis `Stream__*` e nenhuma `VNC_PASSWORD`; o programa manteve as suas **9**. O ambiente do `tini` **não foi lido** naquele teste; a linha dele na tabela vem de como o Linux funciona.

O que essa proteção garante, então, é que a Steam e o jogo **não carregam** os segredos no próprio ambiente: não os repassam aos processos que iniciam e não os deixam num relatório de erro. Ela **não** impede um processo do usuário `stream` de ler `/proc/1/environ`, nem o ambiente do `dotnet`. Fechar isso pede outra coisa, que **não está feita**: entregar os segredos por arquivo, e não por variável de ambiente (está em [Pontos de atenção](../06-pontos-de-atencao.md)).

O subshell é o que permite tirar as variáveis **só da Steam**: se o `unset` fosse feito no script principal, o `dotnet` da última linha também nasceria sem configuração.

A Steam nasce em segundo plano, sem janela (`-silent`) e **sem VirtualGL**. O cliente novo da Steam, de 64 bits, morre por baixo do `vglrun` (era a "tela preta depois do login"); só o jogo usa a placa. Como a Steam nasce escondida, as janelas dela são abertas por endereço: `steam steam://open/main`. A história completa está em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md).

```sh
exec dotnet /app/L4D2MatchStream.dll --SettingsFile=/etc/match-stream/appsettings.json "$@"
```

| Trecho | O que faz |
|---|---|
| `exec` | **Substitui** o shell pelo `dotnet`, no mesmo processo. Sem `exec` o shell ficaria no meio do caminho (`tini → sh → dotnet`) e o `SIGTERM` do `docker stop` pararia nele. Com `exec` o sinal chega ao programa, que encerra a sessão com calma: para a captura, fecha o jogo, encerra a transmissão |
| `--SettingsFile=...` | Aponta o arquivo de configurações da imagem ([Inicialização e configuração](01-inicializacao-e-configuracao.md)) |
| `"$@"` | Repassa ao programa os argumentos que o contêiner recebeu, um por um e com as aspas preservadas |

Quando o `dotnet` termina, o `tini` termina e o contêiner para. Os processos em segundo plano não são vigiados por ninguém: se o `Xvfb` ou a Steam morrerem, o contêiner continua de pé (veja "E se...?").

---

## 3. O `game.sh` (`stream-game`)

O programa não pede à Steam para abrir o jogo. Ele roda este script, que abre o jogo **direto** da pasta onde a Steam o instalou. Os dois motivos estão na ficha de problemas: aberto pela Steam, o jogo parava atrás de uma janela "Processing Vulkan shaders" à espera de um clique, e desenhava por software (processador a ~270%, placa a 0%). Aberto direto: placa entre 13% e 34%, ~880 MiB de memória de vídeo, 60 quadros por segundo. (Em 2026-12-25, na primeira live de verdade, contaram-se as imagens **novas** que o jogo desenhava: cerca de 17 por segundo, com a captura a 60. A causa e a correção estão na nota do argumento `+mat_queue_mode 0`, na [seção 4](#gamearguments).)

```sh
#!/bin/sh
set -eu

steam_root="${STEAM_ROOT:-$HOME/.steam/debian-installation}"
game="$steam_root/steamapps/common/Left 4 Dead 2"
runtime="$steam_root/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh"
```

| Linha | O que é |
|---|---|
| `steam_root` | Onde o instalador do Ubuntu põe a Steam: `~/.steam/debian-installation`, dentro do volume. `STEAM_ROOT` permite apontar outra pasta |
| `game` | A pasta do jogo. O nome tem espaços; por isso toda variável aparece **entre aspas** daqui em diante |
| `runtime` | O `run.sh` do **Steam Linux Runtime 1.0 (scout)**: um script que roda um programa com um conjunto de bibliotecas antigas de 32 bits (libpng12, libgcrypt11, gtk2, libopenal...) que o Ubuntu 24.04 não tem mais e de que o jogo precisa. Ele é instalado pela Steam junto com o jogo |

> ⚠️ **Atenção.** Existe outro `run.sh`, em `ubuntu12_32/steam-runtime`, na pasta da própria Steam. Ele virou um stub, um script que não faz mais esse trabalho. O runtime verdadeiro é o de `steamapps/common/SteamLinuxRuntime`. Sem ele o jogo para com "Unable to load module engine.so".

```sh
if [ ! -x "$game/hl2.sh" ]; then
    echo "The game is not installed in $game." >&2
    exit 1
fi

if [ ! -x "$runtime" ]; then
    echo "The Steam Linux Runtime 1.0 is not installed in $steam_root/steamapps/common." >&2
    exit 1
fi
```

`[ ! -x arquivo ]` é "o arquivo **não** existe ou não é executável". As duas conferências trocam um erro obscuro por uma frase que diz o que falta. É o que acontece num contêiner novo, antes de alguém instalar o jogo.

```sh
log="${XDG_RUNTIME_DIR:-/tmp}/game.log"

export SteamAppId=550
export SteamGameId=550

cd "$game"
```

| Linha | O que faz |
|---|---|
| `log=...` | A saída do jogo vai para `game.log` na pasta de runtime: `/tmp/runtime-stream/game.log`, porque o script herda o `XDG_RUNTIME_DIR` exportado pelo entrypoint |
| `SteamAppId=550`, `SteamGameId=550` | 550 é o número do Left 4 Dead 2 na Steam. Com essas variáveis o jogo se apresenta à Steam que já está aberta como "sou o app 550", sem ter sido aberto por ela. A Steam continua necessária: é ela que diz que a conta tem o jogo |
| `cd "$game"` | O `hl2.sh` espera ser chamado de dentro da pasta do jogo |

```sh
# The game only reads these from its video file, never from the command line.
video="$game/left4dead2/cfg/video.txt"

if [ -f "$video" ]; then
    for setting in ${GAME_VIDEO_SETTINGS:-}; do
        name="${setting%%=*}"
        value="${setting#*=}"

        sed --in-place --regexp-extended "s/^([[:space:]]*\"setting\.$name\"[[:space:]]+)\"[^\"]*\"/\\1\"$value\"/" "$video"
    done
fi
```

Este bloco é de 2026-12-24. O jogo guarda os gráficos em `left4dead2/cfg/video.txt`, em linhas `"setting.<nome>" "<valor>"`, e **não aceita** o antisserrilhado nem o filtro anisotrópico pela linha de comando nem pelo console (`Unknown command`). Então o script edita o arquivo antes de abrir o jogo.

| Trecho | O que faz |
|---|---|
| `[ -f "$video" ]` | Só mexe se o arquivo existir. Num volume novo, com o jogo nunca aberto, ele não existe: nada é escrito daquela vez |
| `for setting in ${GAME_VIDEO_SETTINGS:-}` | Um giro por par `nome=valor`. A variável vai **sem aspas** de propósito: é o shell que separa os pares nos espaços. O `:-` dá vazio se a variável não existir, em vez do erro do `set -u` |
| `name="${setting%%=*}"` | Apaga do **fim** o maior trecho que começa em `=`: sobra o nome (`mat_antialias`) |
| `value="${setting#*=}"` | Apaga do **começo** o menor trecho que termina em `=`: sobra o valor (`4`) |
| `sed --in-place --regexp-extended "s/.../.../"` | Edita o arquivo no lugar. Acha a linha que começa (depois de espaços) com `"setting.<nome>"` e troca só o valor entre aspas que vem em seguida. O `\1` devolve o começo da linha como estava |

Com o padrão da imagem (`mat_antialias=4 mat_forceaniso=16`), duas linhas do arquivo mudam:

```
"setting.mat_antialias"    "4"
"setting.mat_forceaniso"   "16"
```

Uma linha que não existe no arquivo não é criada: o `sed` só troca o que encontra. E dois valores **não** entram aqui, porque o jogo não os obedece quando vêm do arquivo: o granulado de filme (escrito no `video.txt`, a variável continuou em 1) e, visto em 2026-12-25, a fila de desenho (`mat_queue_mode`). Os dois vão por argumento, `+mat_grain_scale_override 0` e `+mat_queue_mode 0`, na seção 4. O porquê dos valores está em [Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24).

```sh
# The HUD reads what the game writes here, and the game would go on adding to the file of the last match.
rm -f "$game/left4dead2/console.log"
```

Estas duas linhas são de 2026-12-30. Aberto com `-condebug` (seção 4), o jogo grava o console em `left4dead2/console.log` e **acrescenta** ao arquivo que já existe. A HUD da transmissão lê esse arquivo ([A HUD da transmissão](14-hud-da-transmissao.md#o-caminho-dos-dados)): sem o `rm`, o jogo continuaria escrevendo no arquivo da partida anterior. O `-f` não reclama quando o arquivo não existe.

```sh
set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"

if [ "$STREAM_GPU" = "1" ]; then
    set -- vglrun "$@"
fi

exec "$@" > "$log" 2>&1
```

A linha de comando é montada **uma vez** e executada num lugar só. `set --` troca os argumentos do script (`"$@"`) pelo que vem depois dele:

| Linha | O que `"$@"` passa a ser |
|---|---|
| `set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"` | O `run.sh`, o lançador e as duas opções fixas, seguidos dos argumentos que o programa passou |
| `set -- vglrun "$@"` | O mesmo, com `vglrun` na frente. Só com `STREAM_GPU=1` |
| `exec "$@" > "$log" 2>&1` | Executado como está: cada item é um argumento, com as aspas preservadas |

> 📝 **Mudou em 2026-12-24, e chegou à máquina na noite do mesmo dia.** Até então o fim do script tinha a linha de comando escrita **duas vezes**, uma com `vglrun` e uma sem (`exec vglrun "$runtime" ./hl2.sh ... "$@"` dentro do `if`, e `exec "$runtime" ./hl2.sh ... "$@"` depois dele). O comando que resulta é o mesmo nos dois casos; o que muda é que uma opção nova agora entra num lugar só. A forma nova é da revisão de organização, publicada na noite de 2026-12-24 (pull request #6, mesclado na `main`): a imagem foi reconstruída e levada à máquina pelo deploy, e foi a primeira vez em que o script novo foi usado lá. A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. Nenhuma partida de verdade foi transmitida com ele ainda.

Leia o comando de dentro para fora:

```mermaid
flowchart LR
    A["vglrun<br/>(desvia o desenho 3D para a placa)"] --> B["run.sh<br/>(bibliotecas antigas de 32 bits)"] --> C["hl2.sh<br/>(lançador do jogo)"] --> D["hl2_linux<br/>(o jogo)"]
```

| Trecho | O que faz |
|---|---|
| `vglrun` | Só com `STREAM_GPU=1`. Carrega o VirtualGL dentro do jogo ([Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md)) |
| `-game left4dead2` | Qual jogo do motor Source carregar |
| `-steam` | Usar a Steam para autenticar |
| `"$@"` | Os argumentos que vieram do `appsettings.json` (seção 4) |
| `> "$log" 2>&1` | Saída normal e de erro para o `game.log`. O `>` **zera** o arquivo: cada abertura do jogo começa um log novo |
| `exec` | O script vira o jogo: o processo do shell é substituído pela cadeia abaixo, e nada mais do arquivo roda |

O processo que fica no fim da cadeia chama-se `hl2_linux`. É por esse nome (`ProcessName`) que o programa sabe se o jogo está aberto ([Cliente do jogo](03-cliente-do-jogo.md)).

---

## 4. O `appsettings.json` da imagem

```json
{
  "Stream": {
    "Game": {
      "Executable": "stream-game",
      "Arguments": [ "-novid", "-console", "-condebug", "-netconport", "{consolePort}", "-windowed", "-noborder", "-w", "{width}", "-h", "{height}", "-x", "0", "-y", "0", "+rate", "100000", "+cl_cmdrate", "100", "+cl_updaterate", "100", "+cl_interp_ratio", "2", "+cl_interp", "0.033", "+mat_grain_scale_override", "0", "+mat_queue_mode", "0", "+crosshair", "1", "+volume", "0.7", "+voice_scale", "1", "+clientport", "{clientPort}", "+connect", "{address}" ],
      "ProcessName": "hl2_linux",
      "ConnectedCommands": [ "hidepanel info", "hidepanel specgui", "gameui_hide", "net_graph 0", "cl_showpos 0", "hud_zombieteam 0" ]
    },
    "Addons": {
      "Directory": "/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2/left4dead2/addons",
      "FontsDirectory": "/home/stream/.fonts"
    },
    "Capture": {
      "InputArguments": [ "-thread_queue_size", "1024", "-f", "pulse", "-i", "stream.monitor", "-thread_queue_size", "1024", "-f", "x11grab", "-framerate", "{framesPerSecond}", "-video_size", "{width}x{height}", "-draw_mouse", "0", "-i", ":0" ],
      "VideoArguments": [ "-vf", "eq=gamma=1.45" ],
      "HudInputArguments": [ "-thread_queue_size", "1", "-f", "image2", "-loop", "1", "-framerate", "10", "-video_size", "{width}x{hudHeight}", "-pixel_format", "bgra", "-c:v", "rawvideo", "-i", "{hudImage}" ],
      "HudVideoArguments": [ "-filter_complex", "[1:v]format=yuv420p,eq=gamma=1.45[game];[2:v]format=yuva420p,split[first][second];[first]crop=iw:{hudTopHeight}:0:0[top];[second]crop=iw:ih-{hudTopHeight}:0:{hudTopHeight}[bottom];[game][top]overlay=0:0[upper];[upper][bottom]overlay=0:main_h-overlay_h[video]", "-map", "[video]", "-map", "0:a" ],
      "EncoderArguments": [ "-c:v", "h264_nvenc", "-preset", "p6", "-g", "120", "-forced-idr", "1", "-b:v", "{videoBitrate}k", "-maxrate", "{videoBitrate}k", "-bufsize", "{videoBuffer}k", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-ar", "48000" ],
      "Directory": "/var/lib/match-stream/buffer"
    },
    "Hud": {
      "Enabled": true,
      "GameLog": "/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2/left4dead2/console.log",
      "Image": "/dev/shm/hud.raw"
    }
  }
}
```

O arquivo só tem o que é **igual em todo contêiner**. O que muda por servidor (endereço do site, identificador do servidor, chave de transmissão) vem de variáveis de ambiente, e o resto usa os padrões do código.

A seção `Addons` é de 2026-12-25, publicada na noite desse dia (pull request #11). Ela segue a mesma divisão: a imagem diz as **duas pastas** (a de addons do jogo e a das fontes), que são as mesmas em todo contêiner; as **listas** do que instalar vêm do ambiente de cada servidor. Uma imagem com as pastas e um servidor sem lista não instalam nada ([Addons e fontes](13-addons-e-fontes.md)).

A seção `Hud` e as duas listas `HudInputArguments` e `HudVideoArguments` são de 2026-12-30: a HUD da transmissão ligada, o arquivo de onde ela lê o estado da partida (o `console.log` que o `-condebug` faz o jogo gravar) e o arquivo da imagem dela, na memória (`/dev/shm`) ([A HUD da transmissão](14-hud-da-transmissao.md#as-configurações)).

Desde 2026-12-24 há cinco **marcadores** de vídeo no arquivo: `{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}` e `{videoBuffer}`. O programa os troca pelo vídeo escolhido no site, na aba **Transmissão** do servidor de jogo (1920, 1080, 60, 12000 e 24000 com os padrões). O arquivo guarda o que depende da máquina (o codificador, o `preset`, a ordem das entradas); os números da qualidade são de quem administra o servidor. Quem faz a troca é o `VideoFormat.Fill` ([Captura](04-captura.md#videoformat-o-vídeo-da-transmissão)). O arquivo não tem `Capture:Video`: a reserva para um site antigo usa os padrões do código (1280x720, 60, 6000). Os argumentos são listas, e não um texto só, para o programa passar cada um ao processo como item separado, sem depender de aspas.

### `Game:Arguments`

No motor Source, o que começa com `-` é **opção de inicialização** e o que começa com `+` é **comando de console** executado logo que o jogo abre.

| Argumento | O que faz | Por quê |
|---|---|---|
| `-novid` | Pula os vídeos de abertura | O jogo chega mais rápido ao servidor |
| `-console` | Liga o console | Os comandos enviados pelo programa são comandos de console |
| `-condebug` | Grava tudo o que o console mostra em `left4dead2/console.log` | De 2026-12-30: é desse arquivo que o programa lê o estado da partida que o plugin `l4d2_stream_hud` escreve no console da conta, para desenhar a HUD ([A HUD da transmissão](14-hud-da-transmissao.md#o-caminho-dos-dados)) |
| `-netconport {consolePort}` | Abre o console numa porta TCP local | É como o programa conversa com o jogo: `status`, comandos, `quit`. `{consolePort}` vira `27999` (padrão de `Game:ConsolePort`) |
| `-windowed -noborder` | Janela sem borda | No `Xvfb` não há gerenciador de janelas; uma janela sem borda do tamanho da tela é uma tela cheia |
| `-w {width} -h {height}` | Tamanho da janela: o do vídeo escolhido no site (`-w 1920 -h 1080` no padrão) | O mesmo `VideoFormat` vai para a captura; os dois nunca se desencontram |
| `-x 0 -y 0` | A janela no canto superior esquerdo da tela | A tela tem sempre 1920x1080. Em 720p a janela ocupa só o canto, e é a partir do canto que o `ffmpeg` lê. Testado em 2026-12-24 |
| `+rate 100000`, `+cl_cmdrate 100`, `+cl_updaterate 100` | Banda e taxas de envio e de recebimento de atualizações | Taxas de rede altas, no lugar dos padrões do cliente; a de atualização entra na conta do lerp, logo abaixo |
| `+cl_interp_ratio 2`, `+cl_interp 0.033` | Interpolação ("lerp") | Com o padrão do cliente o lerp é de 100 ms, e o ZoneMod avisava "movido para espectador por lerp". Pela fórmula do motor, lerp = maior entre `cl_interp` e `cl_interp_ratio / cl_updaterate` = maior entre 0,033 e 2/100 = **33 ms** |
| `+mat_grain_scale_override 0` | Desliga o granulado de filme do jogo | A mesma imagem parada pediu 6804 kbit/s com granulado e 2797 kbit/s sem: 2,4 vezes mais. Este o jogo aceita como comando; escrito no `video.txt`, não foi obedecido |
| `+mat_queue_mode 0` | Faz o jogo desenhar numa linha de execução só | Com a escolha do próprio jogo (`-1`), ele desenhava cerca de 17 imagens novas por segundo no contêiner, com a captura a 60. Como o granulado, o jogo aceita este como comando; escrito no `video.txt`, não foi obedecido. Entrou em 2026-12-25, foi publicado no mesmo dia e conferido dentro do contêiner: a nota abaixo |
| `+crosshair 1` | Liga a mira | O jogo do contêiner de produção tinha `crosshair 0` salvo nas configurações dele, e a visão em primeira pessoa da transmissão saía sem mira. Um argumento vale mais que o valor salvo. `cl_crosshair_alpha` já estava em 255: não era a causa. Entrou na noite de 2026-12-25, foi publicado e visto em produção nessa noite |
| `+volume 0.7 +voice_scale 1` | Deixa o som do jogo abaixo da voz dos jogadores, sem cortar a voz | O jogo guarda `1.0` e `0.7` como padrão, e a voz saía baixa perto dos tiros e da música. `volume` é o volume geral do jogo e `voice_scale` multiplica só a voz. **O `voice_scale` não passa de 1**: a voz chega ao jogo já perto do máximo, e um multiplicador acima de 1 a corta no teto. Em 2026-12-26 ele foi posto em 2 e, à tarde, em 5, e a voz dos jogadores saiu com chiado na transmissão: numa gravação com 5, a voz de um jogador ficou mais da metade do tempo presa no teto, como uma onda quadrada ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)). Com `0.7` e `1`, o som do jogo cai cerca de 3 dB (numa live com 11 jogadores, `volume 0.5` o abaixou em cerca de 7 dB) e a voz não é cortada. Não foi medido se o `volume` abaixa a voz junto: se abaixa, o que põe a voz acima do padrão do jogo é só o `voice_scale` em 1 no lugar de 0,7, cerca de 3 dB. Os dois vão como argumento porque um argumento vale mais que o valor salvo, e o jogo salva o `volume` nas configurações dele |
| `+clientport {clientPort}` | A porta UDP de onde o jogo fala com o servidor | `{clientPort}` vira `Game:ClientPort`, que o Compose define para cada servidor. Dois jogos atrás do mesmo roteador falando com o mesmo endereço pela mesma porta podem não conseguir conectar ([as opções que ficaram de fora](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) estão na mesma página). Desde 2026-12-26 |
| `+connect {address}` | Entra no servidor | `{address}` é o endereço que o site informou |

> 📝 **Entrou em 2026-12-25: `+mat_queue_mode 0`.** Na primeira live de verdade a imagem saiu **travando**. A captura rodava a 60 quadros por segundo, mas o jogo só desenhava cerca de **17 imagens novas por segundo**: o resto eram repetições.
>
> | Pergunta | Resposta |
> |---|---|
> | Como foi medido? | Gravando uma região pequena da tela, sem compressão, e contando as imagens diferentes da anterior |
> | Qual era a causa? | A fila de desenho do jogo com várias linhas de execução (`mat_queue_mode -1`, a escolha do próprio jogo), por baixo do VirtualGL, dentro do contêiner |
> | O que foi descartado? | A placa de vídeo (estava a 13 % de uso), um limite de processador e o VirtualGL em si (um programa de teste em 3D chegou a 285 imagens por segundo em 1080p) |
> | O que `mat_queue_mode 0` mudou? | Posto **ao vivo, pelo console do jogo**, levou a contagem para 53 a 59 imagens novas por segundo, e ela ficou aí. O uso da placa foi de cerca de 18 % para 34 %, a 60–61 °C |
> | Como a imagem o aplica? | Pelo argumento `+mat_queue_mode 0`, logo depois do argumento do granulado: um comando de console executado quando o jogo abre |
> | Por que não pelo `video.txt`? | Foi a primeira tentativa: um par `mat_queue_mode=0` em `GAME_VIDEO_SETTINGS`, para o `game.sh` escrever no arquivo. O `video.txt` do volume tem a linha `"setting.mat_queue_mode"`, com `-1`, mas um teste numa cópia do jogo no Windows mostrou que o jogo **não obedece** ao valor escrito ali: com `0` no arquivo, o console respondeu `"mat_queue_mode" = "-1"`. Com `-1` no arquivo e `+mat_queue_mode 0` nos argumentos, respondeu `"mat_queue_mode" = "0" ( def. "-1" )`. O par saiu do `Dockerfile` antes de qualquer publicação ([a história](../02-fundamentos/04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)) |
> | Foi conferido no contêiner Linux? | Sim, em 2026-12-25, depois de a imagem nova chegar à máquina. Com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C. Antes disso o argumento só tinha sido conferido na cópia do jogo no Windows |
> | Em que estado está? | Publicado em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a transmissão ficou entre 53 e 60 imagens por segundo. Foi um jogador e alguns minutos, **não uma partida inteira** ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)) |

### `Game:ConnectedCommands`

Enviados pela porta de console na primeira verificação em que o jogo aparece **dentro do servidor**, e de novo depois de cada reconexão.

| Comando | O que faz |
|---|---|
| `hidepanel info` | Fecha o painel de boas-vindas (MOTD), que cobria a imagem |
| `gameui_hide` | Esconde o console e os menus |
| `net_graph 0` | Desliga o gráfico de rede |
| `cl_showpos 0` | Desliga o texto de posição no canto |
| `hidepanel specgui` | Fecha o painel de espectador do jogo, com as faixas cinzas no alto e embaixo |
| `hud_zombieteam 0` | Desliga a fila de infectados do jogo, embaixo, que a HUD da transmissão já mostra no alto |

> ⚠️ **Atenção: são seis, e até 2026-12-30 isso era contado fora daqui.** A lista tinha quatro itens, e quem ligava a HUD de casting acrescentava um quinto comando com a variável `Stream__Game__ConnectedCommands__4`, no arquivo do servidor. O índice `4` supunha uma lista de quatro itens. Hoje ela tem seis: uma linha `Stream__Game__ConnectedCommands__4` num arquivo de servidor trocaria o quinto comando (`cl_showpos 0`), em silêncio ([ponto de atenção 42](../06-pontos-de-atencao.md#42-o-índice-do-comando-da-hud-supõe-que-a-imagem-tem-quatro-comandos)).
>
> Desde 2026-12-30 a transmissão tem uma HUD própria, e essa linha saiu do modelo. Com ela a imagem ganhou o `-condebug` nos argumentos do jogo, a seção `Hud`, os argumentos do `ffmpeg` da HUD e as fontes Noto ([A HUD da transmissão](14-hud-da-transmissao.md)).

### `Capture:InputArguments`

São as **entradas** do `ffmpeg`. Cada `-i` é uma entrada, e as opções antes dele valem para ela.

| Argumento | Entrada | O que faz |
|---|---|---|
| `-thread_queue_size 1024` | som | Fila maior entre a leitura da entrada e o resto do `ffmpeg` |
| `-f pulse -i stream.monitor` | som | Grava do PulseAudio, do monitor da saída `stream` |
| `-thread_queue_size 1024` | vídeo | A mesma fila, para a tela |
| `-f x11grab` | vídeo | Captura uma tela do X |
| `-framerate {framesPerSecond}` | vídeo | 30 ou 60 quadros por segundo, conforme o site (60 no padrão) |
| `-video_size {width}x{height}` | vídeo | O retângulo capturado, a partir do canto superior esquerdo: o tamanho da janela do jogo |
| `-draw_mouse 0` | vídeo | Sem o ponteiro do mouse |
| `-i :0` | vídeo | A tela `:0` |

> ⚠️ **Atenção.** A **ordem** importa: o som vem **antes** do vídeo. Com o vídeo primeiro, o `ffmpeg` duplicava e descartava cerca de 20% dos quadros assim que o som entrava. Com o som primeiro e `-thread_queue_size 1024` nas duas entradas: zero quadros duplicados, 60 quadros por segundo. Detalhes em [FFmpeg: captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md).

### `Capture:VideoArguments`, `HudInputArguments` e `HudVideoArguments`

| Argumento | O que faz |
|---|---|
| `-vf eq=gamma=1.45` | Clareia a imagem antes de comprimir: os tons escuros sobem e os claros quase não mudam (`1.0` não muda nada). O jogo roda em janela numa tela virtual, onde o brilho do próprio jogo (`mat_monitorgamma`) não altera o que é capturado, e os mapas noturnos saíam escuros demais na live. Escolhido em 2026-12-26, numa transmissão de verdade |

`VideoArguments` é o que a captura usa **sem** a HUD. Com a HUD (desde 2026-12-30), o programa usa as outras duas listas no lugar dela: `HudInputArguments` acrescenta a imagem da HUD como a terceira entrada do `ffmpeg`, e `HudVideoArguments` é o filtro que clareia o jogo com o mesmo `eq=gamma=1.45` e põe por cima as duas faixas da HUD, que não são clareadas. Os marcadores `{hudImage}`, `{hudHeight}` e `{hudTopHeight}` são trocados pelo programa ([A HUD da transmissão](14-hud-da-transmissao.md#as-configurações)). Até 2026-12-30 o `-vf` era o primeiro item de `EncoderArguments`.

### `Capture:EncoderArguments`

| Argumento | O que faz |
|---|---|
| `-c:v h264_nvenc` | Codifica o vídeo em H.264 **na placa** (NVENC), sem gastar processador |
| `-preset p6` | Qualidade alta (a escala vai de `p1`, mais rápido, a `p7`, melhor). Era `p4` até 2026-12-24: na medição, o `p6` custou o mesmo à placa e valeu cerca de 900 kbit/s; o `p7` fez o chip codificador chegar a 42% por quase nada a mais |
| `-g 120` | Um quadro-chave a cada 120 quadros: 2 s a 60 quadros por segundo. Tem que ser igual a `SegmentSeconds` (padrão 2), porque cada segmento começa num quadro-chave. A 30 quadros por segundo ele vale 4 s, e ficou assim: o programa força um quadro-chave a cada segmento de qualquer jeito (`-force_key_frames`, logo abaixo) |
| `-forced-idr 1` | Faz os quadros-chave forçados serem do tipo IDR, em que um vídeo pode ser cortado e retomado |
| `-b:v {videoBitrate}k -maxrate {videoBitrate}k -bufsize {videoBuffer}k` | A taxa de vídeo e o teto, iguais, vindos do site (12 Mbit/s no padrão), e 2 s de folga (`{videoBuffer}` é sempre o dobro da taxa) |
| `-pix_fmt yuv420p` | O formato de cor que os players e o YouTube esperam |
| `-c:a aac -b:a 160k -ar 48000` | Som em AAC, 160 kbit/s, 48 kHz |

O programa monta a linha de comando final somando o que é fixo no código (as duas primeiras e as três últimas linhas abaixo) ao que está no JSON:

```text
ffmpeg -hide_banner -loglevel warning -nostats
       <InputArguments>
       <HudInputArguments>                      (só com a HUD)
       <HudVideoArguments> ou <VideoArguments>  (com a HUD ou sem ela)
       <EncoderArguments>
       -force_key_frames expr:gte(t,n_forced*2)
       -f segment -segment_format mpegts -segment_format_options mpegts_flags=+initial_discontinuity -segment_time 2
       /var/lib/match-stream/buffer/0001-%06d.ts
```

`Directory` é a pasta dos segmentos. Ela **não** é um volume: fica na camada de escrita do contêiner. Um minuto de vídeo a 6 Mbit/s dá perto de 46 MB (a 12 Mbit/s, o padrão do site, perto de 91 MB), e a pasta é esvaziada no começo de cada transmissão.

---

## 5. O Compose de produção

```yaml
x-stream: &stream
  image: ghcr.io/altair-sossai/l4d2-match-stream:latest
  restart: unless-stopped
  stop_grace_period: 45s
  shm_size: 1gb
  runtime: nvidia
  # Named here so that the container keeps the video card when systemd reloads its units on the machine.
  devices:
    - /dev/nvidia0:/dev/nvidia0
    - /dev/nvidiactl:/dev/nvidiactl
    - /dev/nvidia-modeset:/dev/nvidia-modeset
    - /dev/nvidia-uvm:/dev/nvidia-uvm
    - /dev/nvidia-uvm-tools:/dev/nvidia-uvm-tools
  security_opt:
    - seccomp:unconfined
    - apparmor:unconfined
    - systempaths=unconfined

# Each server reads two files: servidor-N.env, with its broadcast key, and servidor-N.settings.env, which has no secret and may not exist.
services:
  servidor-1:
    <<: *stream
    env_file:
      - servidor-1.env
      - path: servidor-1.settings.env
        required: false
    # The port the game talks from. One for each server, and none the one a player of the same house uses: two games
    # behind the same router that talk to the same address from the same port can fail to connect.
    environment:
      Stream__Game__ClientPort: "27667"
    ports:
      - "127.0.0.1:6081:6080"
    volumes:
      - servidor-1-home:/home/stream
    networks:
      - servidor-1

  servidor-2:
    <<: *stream
    env_file:
      - servidor-2.env
      - path: servidor-2.settings.env
        required: false
    environment:
      Stream__Game__ClientPort: "27668"
    ports:
      - "127.0.0.1:6082:6080"
    volumes:
      - servidor-2-home:/home/stream
    networks:
      - servidor-2

volumes:
  servidor-1-home:
  servidor-2-home:

# One network for each server, so that a game cannot reach the console or the remote screen of the other.
networks:
  servidor-1:
  servidor-2:
```

| Trecho | O que faz | Por quê |
|---|---|---|
| `x-stream: &stream` | Um bloco que o Compose ignora (todo nome que começa com `x-`) e que o YAML guarda com o apelido `stream` | Evita repetir as mesmas linhas em cada serviço |
| `<<: *stream` | Cola o bloco dentro do serviço | É uma "classe base" de YAML |
| `image: ...:latest` | A imagem publicada pela [pipeline](../04-operacao/05-pipelines.md) | — |
| `restart: unless-stopped` | Reinicia o contêiner se ele cair e quando a máquina liga; não reinicia se você o parou | A máquina fica sem ninguém olhando. A volta depois de a máquina ligar foi **testada de verdade** em 2026-12-25: a máquina foi desligada e ligada pelo dono, e tudo voltou sozinho (contêiner de pé, placa de vídeo visível dentro dele, Steam rodando, firewall e Docker ativos, os dois runners que a máquina tinha naquele momento ativos; este repositório não tem mais runner nenhum). Esse teste foi com o script de início antigo; com o da noite de 2026-12-25, que limpa os restos da execução anterior, a volta depois de ligar a máquina **não foi testada** ([acima](#2-o-entrypointsh)) |
| `stop_grace_period: 45s` | Quanto tempo o Docker espera, depois do `SIGTERM`, antes de matar o contêiner à força (`SIGKILL`) | O padrão é 10 s. Veja [o prazo da parada](#o-prazo-da-parada) |
| `shm_size: 1gb` | Tamanho da memória compartilhada (`/dev/shm`) | O padrão do Docker é 64 MB; a interface da Steam é um navegador embutido, que usa bem mais |
| `runtime: nvidia` | Usa o runtime da NVIDIA no lugar do padrão | Com `mode = "legacy"` na máquina, é ele que entrega ao contêiner as bibliotecas do driver, inclusive as de **32 bits**. No modo padrão o contêiner só recebia as de 64, e o jogo é de 32 ([Preparar a máquina](../04-operacao/01-preparar-a-maquina.md)) |
| `seccomp:unconfined`, `apparmor:unconfined`, `systempaths=unconfined` | Desligam três proteções do Docker **para este contêiner** | A Steam nova roda dentro de um contêiner próprio e precisa criar *user namespaces*; com as proteções ligadas ela para em "Steam now requires user namespaces to be enabled". Sem o perfil do Docker por cima, o comando `/usr/games/steam` cai no perfil de AppArmor `steam` que o próprio Ubuntu traz, e que libera isso. Nada muda no host |
| `env_file:` com `servidor-1.env` | Lê as variáveis de um arquivo | Segredos ficam fora do Compose e fora do git (`deploy/*.env` está no `.gitignore`) |
| `- path: servidor-1.settings.env` com `required: false` | Lê um **segundo** arquivo, se ele existir | De 2026-12-25, publicado na noite desse dia. É o arquivo do que **não** é segredo: os addons, as fontes e os comandos da HUD. Sem ele o servidor sobe como antes. Veja [os dois arquivos](#o-arquivo-env-de-cada-servidor) |
| `environment:` com `Stream__Game__ClientPort` | Dá a cada servidor a porta de onde o jogo dele fala: `27667` e `27668` | De 2026-12-26. É o único valor que muda de um servidor para o outro e não é segredo, por isso fica no próprio Compose. Nenhuma porta é publicada por causa dele: a conexão sai do contêiner |
| `"127.0.0.1:6081:6080"` | Publica a porta 6080 do contêiner na 6081 da máquina, **só no endereço local** | A tela remota nunca fica aberta para a rede; chega-se a ela por túnel SSH |
| `servidor-1-home:/home/stream` | Um volume com nome, por serviço | Cada contêiner tem a sua Steam, o seu login e a sua cópia do jogo |
| `devices:` com os cinco `/dev/nvidia*` | Nomeia os dispositivos da placa que o contêiner usa | Sem isso o contêiner perdia a placa quando o systemd da máquina recarregava as unidades ([Pontos de atenção](../06-pontos-de-atencao.md)) |
| `networks: - servidor-1` e o bloco `networks:` do fim | Põe cada serviço numa rede **só dele** | Veja [uma rede por servidor](#uma-rede-por-servidor) |

### Uma rede por servidor

Sem nada escrito, o Compose cria **uma** rede para o projeto e liga todos os serviços a ela. Os dois contêineres ficavam então na mesma rede, cada um alcançando as portas do outro pelo nome do serviço. Nenhuma dessas portas precisa ser alcançada pelo vizinho:

| O que escuta no contêiner | Onde | Alcançável pelo outro contêiner, na rede única? |
|---|---|---|
| A tela remota (`websockify`, porta 6080), só com `VNC_PASSWORD` | Em todos os endereços do contêiner | **Sim** |
| O console do jogo (`-netconport 27999`) | O `GameClient` o usa por `127.0.0.1`; em que endereços o jogo escuta **não foi conferido** | Não conferido |
| O `x11vnc` (porta 5900) | Só em `localhost` (`-localhost`) | Não |

Desde 2026-12-24 o arquivo declara duas redes, `servidor-1` e `servidor-2`, e cada serviço entra só na sua. Um jogo que carregasse algo malicioso de um servidor de terceiros deixa de ter caminho de rede até a tela remota ou o console do **outro** contêiner. A saída para a internet não muda: cada rede continua tendo a sua.

O que a mudança **não** faz: não isola o contêiner da rede da casa nem da própria máquina (isso é assunto do firewall da máquina, em [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md)), e não toca nas três opções de `security_opt`.

> ⚠️ **Estado.** A mudança foi publicada na noite de 2026-12-24, com a revisão de organização (pull request #6), e o deploy dessa noite a levou à máquina: foi a primeira vez em que as redes novas foram usadas lá. Quem a levou foi o deploy daquela época: o script `deploy/update.sh`, apagado em 2026-12-25, copiava o Compose para a pasta da instalação e rodava `docker compose up -d` em cada serviço que estava de pé, esperando o fim de uma transmissão no ar. Hoje é a própria máquina que busca o Compose, do commit de que a imagem foi construída ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)). O esperado, pela documentação do Compose, é que cada contêiner seja recriado na rede nova e que a rede antiga do projeto fique sem uso, até um `docker network prune`. O que **não foi conferido**: que um contêiner deixou mesmo de alcançar o outro, e se a rede antiga ficou para trás. Conferido na máquina depois do deploy: o contêiner está na rede `l4d2-match-stream_servidor-1`, a rede antiga `l4d2-match-stream_default` foi removida, a rede da casa não responde de dentro dele (o roteador e outro computador deram tempo esgotado) e a internet responde. A primeira partida de verdade transmitida com as redes novas foi a live de 2026-12-25 ([O que foi testado](../05-testes/01-o-que-foi-testado.md)).

> ⚠️ **Atenção.** As três opções de `security_opt` afrouxam o isolamento do contêiner. É o preço para a Steam rodar sem mexer na configuração do host. Por isso a conta Steam é só de transmissão, e a tela remota fica só em `127.0.0.1`. Veja [Pontos de atenção](../06-pontos-de-atencao.md).

### O prazo da parada

Quando alguém roda `docker compose stop` (ou a atualização da máquina recria o contêiner), o Docker manda `SIGTERM` e espera. Se o processo não sair no prazo, vem o `SIGKILL`, que não pode ser tratado: o processo morre onde estiver.

O programa precisa de tempo para parar direito. O `StopAsync` do diretor faz, em ordem ([Diretor da sessão](07-diretor-da-sessao.md)):

| Etapa | Pode levar até |
|---|---|
| Parar a captura (esperar o `ffmpeg` sair) | 10 s (`FfmpegExitTimeout`) |
| Fechar o jogo (`quit` pelo console) | 10 s (`GameQuitTimeout`) |
| Parar o publicador | 10 s (`FfmpegExitTimeout`) |
| Escrever o último título e encerrar a transmissão | Chamadas de rede: uma leitura das partidas no site e, com o YouTube, de duas a quatro requisições |

Com o prazo padrão de 10 s, uma parada no meio de uma transmissão podia ser cortada antes do fim, e a live do YouTube ficava **sem o pedido de encerramento**. Com `stop_grace_period: 45s` o caminho inteiro cabe.

No teste de 2026-12-24, um `docker compose stop` no meio de uma transmissão (destino RTMP) levou **3,7 s**: a captura parou, o jogo fechou e o programa saiu com código **0**. Com o YouTube, que acrescenta chamadas de rede, não foi testado.

### O arquivo `.env` de cada servidor

O modelo é [`deploy/server.env.example`](../../deploy/server.env.example):

```text
TZ=America/Sao_Paulo
VNC_PASSWORD=

Stream__Hub__Url=https://l4d2.com.br
Stream__Hub__Key=

Stream__Broadcast__Kind=YouTube
```

| Variável | Para quê |
|---|---|
| `TZ` | O fuso horário do contêiner |
| `VNC_PASSWORD` | A senha da tela remota, só enquanto a Steam precisa de uma pessoa |
| `Stream__Hub__Url` | O endereço do site. Tem de ser `https`: com um endereço `http` que não seja o da própria máquina o programa se recusa a iniciar, para a chave não viajar em texto claro ([a regra](01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)) |
| `Stream__Hub__Key` | A **chave de transmissão** do servidor de jogo, `<id público do servidor>:<segredo>`, gerada no site. É ela que diz ao site qual servidor este contêiner transmite |
| `Stream__Broadcast__Kind` | `YouTube` na vida real; `Rtmp` nos testes, com `Stream__Broadcast__RtmpUrl` |

Uma sexta variável só aparece em testes: `Stream__Hub__AllowHttp=true`, que aceita um site `http` em outra máquina (um site de mentira na rede do teste, por exemplo). Não a use em produção.

É o arquivo inteiro. Até 2026-12-24 ele trazia também o identificador do servidor, o atraso, o molde do título, as três chaves do YouTube, o nome da chave de stream e a privacidade. Tudo isso passou para o site: o que é de **um servidor** fica na aba Transmissão dele, e as chaves do canal ficam em Administração > Configurações > Transmissões ([Primeira configuração](../04-operacao/02-primeira-configuracao.md), [Canal do YouTube](../04-operacao/03-canal-do-youtube.md)).

Para quem vem do .NET, nada de novo: `__` em variável de ambiente é o `:` da configuração. `Stream__Hub__Url` é `Stream:Hub:Url`, a mesma árvore do `appsettings.json`, e a variável vence o arquivo. `TZ` e `VNC_PASSWORD` não são do programa: a primeira é do sistema, a segunda é do `entrypoint.sh`, que a apaga do ambiente do que inicia depois de usar (o `tini`, que veio antes, fica com ela).

**O segundo arquivo (2026-12-25).** Ao lado do `servidor-1.env` pode haver um `servidor-1.settings.env`, sem segredo nenhum. O modelo é o [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example), que até 2026-12-30 trazia a HUD de casting:

```text
Stream__Addons__Workshop__0=545743473
Stream__Addons__Fonts__0=https://dl.dafont.com/dl/?f=highway_gothic

Stream__Game__StartCommands__0=-score
Stream__Game__StartCommands__1=mat_setvideomode {width} {height} 0
Stream__Game__StartCommands__2=mat_setvideomode {width} {height} 1
Stream__Game__ConnectedCommands__4=+score
```

(O arquivo de verdade tem também os comentários, com o nome e o endereço de cada item.)

| Variável | Para quê |
|---|---|
| `Stream__Addons__Workshop__N` | O número de um item da Workshop da Steam que o programa instala no jogo |
| `Stream__Addons__Fonts__N` | O endereço `https` de uma fonte, ou de um `.zip` com fontes |
| `Stream__Addons__ChatFontPercent` | Desde 2026-12-27: o tamanho da fonte do chat, em porcentagem do tamanho do jogo. No modelo a linha vem comentada: sem ela, o chat fica como é |
| `Stream__Game__StartCommands__0` a `__2` e `Stream__Game__ConnectedCommands__4` | Os comandos da HUD de casting, que até aqui ficavam no arquivo do segredo |

Por que dois arquivos: o primeiro tem a chave de transmissão e não pode sair da máquina; o segundo não tem segredo, e quem roda os contêineres pode manter esse arquivo sob controle de versão, num repositório privado. Neste repositório os dois continuam fora do git (`deploy/*.env`). A forma longa do `env_file`, com `path` e `required`, não é aceita por versões antigas do Docker Compose. O Compose novo **não foi visto em uso na máquina**: chega com a imagem nova. O que o programa faz com as listas está em [Addons e fontes](13-addons-e-fontes.md).

O atraso, o molde do título e os tempos da partida não têm mais variável: o programa os lê do site, no plano de transmissão, ao iniciar e uma vez por minuto ([Inicialização e configuração](01-inicializacao-e-configuracao.md)). A qualidade do vídeo (tamanho, quadros por segundo, taxa de bits) nasceu assim, em 2026-12-24: nunca teve variável no `.env`, vem no plano. O molde do título e os seus placeholders estão em [Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md).

---

## E se...?

| Pergunta | Resposta |
|---|---|
| ...o contêiner iniciar sem placa (sem `runtime: nvidia`)? | Ele sobe. Com `STREAM_GPU=0` o jogo desenharia por software. Mas a captura da imagem usa `h264_nvenc`, que precisa da placa: sem ela o `ffmpeg` falha, e o programa tenta de novo a cada verificação |
| ...o jogo ainda não estiver instalado no volume? | O `stream-game` sai com "The game is not installed in ...". O programa não vê o processo `hl2_linux`, espera `StartTimeout` (3 min) e tenta de novo. Para preparar um contêiner sem esse ciclo, deixe **Transmitir as partidas deste servidor** desligado no site ([Runbook](../04-operacao/04-runbook.md)) |
| ...a Steam morrer com o contêiner rodando? | Nada a reinicia: o contêiner só para quando o `dotnet` termina. O jogo não consegue autenticar. A saída é `docker compose restart servidor-1` |
| ...o `Xvfb` não subir em 10 s? | O entrypoint sai com erro, o contêiner para e o Compose o reinicia |
| ...eu parar o contêiner e iniciá-lo de novo, sem recriar? | Com a imagem da noite de 2026-12-25, ele volta: o script apaga o que a execução anterior deixou (visto duas vezes). Com uma imagem anterior, ele pode ficar reiniciando sem parar, com `E: [pulseaudio] main.c: Daemon startup failed.` no log; a saída é `docker compose up -d --force-recreate servidor-1` ([Caso 21](../04-operacao/04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)) |
| ...a máquina for desligada e ligada? | O Docker inicia o **mesmo** contêiner. Voltou sozinho em 2026-12-25 de manhã, com o script antigo, e de novo às 23:29 desse dia, já com o script corrigido |
| ...eu esquecer `VNC_PASSWORD` preenchida? | A tela remota fica ligada, protegida pela senha e alcançável só de dentro da máquina (`127.0.0.1`). Funciona, mas é uma porta a mais; o combinado é esvaziar a variável depois do login |
| ...o arquivo do VirtualGL na release do GitHub mudar? | O build falha em `sha256sum --check`, antes de instalar. A imagem publicada continua a anterior |
| ...eu der `docker compose stop` no meio de uma transmissão? | O programa tem 45 s para parar a captura, fechar o jogo e encerrar a transmissão. No teste com RTMP levou 3,7 s |
| ...eu quiser outros gráficos no jogo? | Defina `GAME_VIDEO_SETTINGS` no ambiente do contêiner (no `.env`, por exemplo), com os pares `nome=valor` que o `video.txt` do jogo tiver. Como toda variável do `.env`, pede recriar o contêiner. Nas medições de 2026-12-24 foram usados 4x com filtro 16x (o padrão) e 8x com filtro 16x; outros valores **não foram testados**. Um par cujo nome não está no `video.txt` não tem efeito: o script só troca linhas que já existem. E nem todo valor do arquivo é obedecido pelo jogo: o granulado e a fila de desenho (`mat_queue_mode`) não foram, e vão pelos argumentos |
| ...o `video.txt` ainda não existir? | O `stream-game` não escreve nada e abre o jogo assim mesmo. É o caso de um volume novo, com o jogo nunca aberto |
| ...eu mudar `SCREEN_WIDTH` e `SCREEN_HEIGHT`? | Só a tela muda. O jogo e a captura seguem o site. Uma tela menor que a janela do jogo **não foi testada** |
| ...eu quiser ver o que o jogo imprimiu? | `docker compose exec servidor-1 cat /tmp/runtime-stream/game.log` |
| ...eu rodar `stream-game` à mão com `docker compose exec`? | Funciona, mas esse shell não tem o `XDG_RUNTIME_DIR` do entrypoint: o log vai para `/tmp/game.log` e o jogo não acha o servidor de som. Passe `-e XDG_RUNTIME_DIR=/tmp/runtime-stream` |

## 🧪 Experimente

Em qualquer máquina com Docker, na raiz do repositório (não precisa de placa de vídeo):

1. Construa a imagem e veja as camadas, uma por instrução:

   ```bash
   docker build -t l4d2-match-stream:local .
   docker history l4d2-match-stream:local
   ```

2. Entre na imagem **sem** rodar o entrypoint e confira usuário, variáveis e comandos:

   ```bash
   docker run --rm --entrypoint sh l4d2-match-stream:local -c 'id; echo "$DISPLAY $VGL_DISPLAY"; for c in steam vglrun ffmpeg dotnet stream-game; do command -v "$c"; done'
   ```

   Esperado: usuário `stream`, `:0 egl`, e `steam` em `/usr/games`.

3. Veja o que o `stream-game` responde quando não há jogo:

   ```bash
   docker run --rm --entrypoint stream-game l4d2-match-stream:local
   ```

   Esperado: `The game is not installed in /home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2.`

Na máquina de transmissão, com um contêiner rodando, na pasta da instalação (`~/l4d2-match-stream`):

4. A árvore de processos que o entrypoint montou:

   ```bash
   docker compose top servidor-1
   ```

5. A saída de som `stream` (note a variável que o `exec` não herda):

   ```bash
   docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream servidor-1 pactl list short sinks
   ```

6. O arquivo do Compose depois de os blocos `<<: *stream` serem colados:

   ```bash
   docker compose config
   ```

   Cuidado ao copiar essa saída para alguém: ela inclui os valores dos arquivos `.env`, com os segredos.

## ✅ Autoavaliação

1. Por que o `.csproj` é copiado e restaurado **antes** do resto do código?
   <details><summary>Resposta</summary>Por causa do cache de camadas. O Docker só refaz uma instrução quando algo que ela usa mudou. Uma mudança num <code>.cs</code> não altera o <code>.csproj</code>, então a camada do <code>dotnet restore</code> vem do cache e só o <code>publish</code> roda de novo.</details>

2. O SDK do .NET está na imagem final? Como você conferiria?
   <details><summary>Resposta</summary>Não. O estágio 2 começa de <code>ubuntu:24.04</code> e copia só <code>/app</code> do estágio <code>build</code> e a pasta do <strong>runtime</strong> da imagem <code>dotnet/runtime:11.0</code>. Para conferir: <code>docker run --rm --entrypoint dotnet l4d2-match-stream:local --list-sdks</code> não lista nenhum.</details>

3. O que quebraria se a última linha do `entrypoint.sh` não tivesse `exec`?
   <details><summary>Resposta</summary>O programa rodaria, mas como filho do shell. O <code>SIGTERM</code> do <code>docker stop</code> chegaria ao shell, não ao <code>dotnet</code>: o programa não encerraria a sessão com calma (parar a captura, fechar o jogo, encerrar a transmissão) e seria morto à força quando o prazo do Docker acabasse.</details>

4. Por que o script espera o socket `/tmp/.X11-unix/X0` em vez de dar um `sleep 2` depois do `Xvfb`?
   <details><summary>Resposta</summary>Porque o socket aparece exatamente quando a tela está aceitando conexões. Um tempo fixo seria longo demais numa máquina rápida e curto demais numa lenta. O laço espera o necessário e desiste, com erro, depois de 10 s. Desde a noite de 2026-12-25 o script apaga, antes de subir a tela, o socket que uma execução anterior possa ter deixado: sem isso, num contêiner iniciado de novo, o laço acharia o socket antigo e passaria cedo demais.</details>

5. Por que o som vem antes do vídeo em `InputArguments`?
   <details><summary>Resposta</summary>Foi o que resolveu um problema medido: com o vídeo primeiro, o <code>ffmpeg</code> duplicava e descartava cerca de 20% dos quadros quando o som entrava. Com o som primeiro e <code>-thread_queue_size 1024</code> em cada entrada, zero duplicados e 60 quadros por segundo.</details>

6. `-g 120` e `SegmentSeconds = 2` precisam combinar. Se você mudasse a captura para 30 quadros por segundo, qual seria o `-g`?
   <details><summary>Resposta</summary>60. O intervalo entre quadros-chave, em segundos, tem que ser igual à duração do segmento: 2 s × 30 quadros por segundo = 60 quadros. (As configurações do teste de contêiner, que captura a 30, usam exatamente <code>-g 60</code>.) Na imagem, quando o site pede 30 quadros por segundo, o <code>-g 120</code> fica como está: quem garante o quadro-chave a cada 2 s é o <code>-force_key_frames</code> do programa.</details>

   6b. Por que o antisserrilhado vai pelo `video.txt` e o granulado vai por um argumento `+`?
   <details><summary>Resposta</summary>Porque o jogo só lê o antisserrilhado e o filtro anisotrópico do arquivo de vídeo: na linha de comando e no console, responde <code>Unknown command</code>. O granulado e a fila de desenho são o contrário: como comando (<code>+mat_grain_scale_override 0</code>, <code>+mat_queue_mode 0</code>) funcionam; escritos no arquivo, não foram obedecidos.</details>

   6c. A imagem passou a abrir o jogo com `+mat_queue_mode 0`. Que problema isso ataca, por que o valor não foi pelo `video.txt`, e onde o argumento foi conferido?
   <details><summary>Resposta</summary>Na primeira live de verdade (2026-12-25) a imagem saiu travando: o jogo desenhava cerca de 17 imagens novas por segundo, embora a captura rodasse a 60. A causa era a fila de desenho do jogo com várias linhas de execução (<code>mat_queue_mode -1</code>) por baixo do VirtualGL, no contêiner; com <code>mat_queue_mode 0</code>, posto ao vivo pelo console, a contagem foi para 53 a 59. A primeira tentativa foi um par em <code>GAME_VIDEO_SETTINGS</code>, mas um teste numa cópia do jogo no Windows mostrou que o jogo não obedece ao valor escrito no <code>video.txt</code>; como argumento, obedeceu. Com a imagem nova na máquina (2026-12-25), o argumento foi conferido dentro do contêiner Linux: o console respondeu <code>"mat_queue_mode" = "0" ( def. "-1" )</code>, e uma captura da tela sem compressão deu 552 imagens distintas de 600 em 10 s (55 por segundo). Num teste em produção com um jogador de verdade, a transmissão ficou entre 53 e 60. Falta ver uma partida inteira.</details>

7. Onde ficam o login da Steam e o jogo, e o que acontece com eles num `docker compose pull` seguido de `up -d`?
   <details><summary>Resposta</summary>No volume <code>servidor-N-home</code>, montado em <code>/home/stream</code>. A imagem nova troca o contêiner, mas o volume é o mesmo: login e jogo continuam lá. Só <code>docker compose down -v</code> ou <code>docker volume rm</code> os apagam.</details>

8. A Steam e o jogo enxergam a chave de transmissão que está no `.env`? Como isso é garantido? E o refresh token do YouTube?
   <details><summary>Resposta</summary>Não a recebem, mas poderiam alcançá-la. O refresh token nem está na máquina: desde 2026-12-24 ele fica no site, que entrega ao programa só um token de acesso de cerca de uma hora. Quanto à chave de transmissão: o <code>entrypoint.sh</code> inicia a Steam num subshell que apaga todas as variáveis <code>Stream__*</code> antes do <code>exec</code>, e o <code>GameClient</code> remove as mesmas variáveis do ambiente do processo do jogo. Dos processos que o script inicia, só o programa fica com elas. A <code>VNC_PASSWORD</code> é apagada do ambiente do script, e de tudo o que ele inicia, logo depois de a tela remota ser configurada. O que a garantia <b>não</b> cobre: o primeiro processo do contêiner (<code>tini</code>) foi iniciado antes e guarda o ambiente original inteiro, que um processo do mesmo usuário pode ler em <code>/proc/1/environ</code>; o do programa também traz a chave.</details>

9. Por que o Compose define `stop_grace_period: 45s`?
   <details><summary>Resposta</summary>Porque o padrão do Docker é matar o contêiner 10 s depois do pedido de parada, e o programa pode precisar de mais do que isso para parar a captura, fechar o jogo, parar o publicador e encerrar a transmissão no YouTube. Morto antes do fim, a live ficaria sem o pedido de encerramento.</details>

10. O que acontece no build se alguém trocar `VIRTUALGL_VERSION` e esquecer os resumos?
   <details><summary>Resposta</summary>Os pacotes da versão nova têm outro SHA-256. O <code>sha256sum --check</code> falha e o build para antes de instalar. É preciso trocar os dois resumos junto com a versão.</details>

11. Um contêiner parado e iniciado de novo reiniciava sem parar. O que sobrava da execução anterior, e por que um contêiner recriado não tinha o problema?
   <details><summary>Resposta</summary>Um contêiner parado guarda o <code>/tmp</code> da última execução. Lá ficava a pasta do servidor de som, com o arquivo de processo dele: o PulseAudio novo o tomava por um servidor rodando e não subia, o script terminava (<code>set -e</code>), e o <code>restart: unless-stopped</code> iniciava o mesmo contêiner de novo. Um contêiner recriado começa com o <code>/tmp</code> vazio. Desde a noite de 2026-12-25 o script apaga essa pasta e o socket antigo da tela, além da trava da tela. Visto duas vezes com <code>stop</code> e <code>up -d</code> e, às 23:29 dessa noite, com um reinício da máquina.</details>
