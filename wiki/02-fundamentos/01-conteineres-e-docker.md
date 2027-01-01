# Contêineres e Docker

[← Glossário](../01-visao-geral/04-glossario.md) · [Início](../README.md) · Próximo: [Tela virtual, som e tela remota →](02-tela-virtual-som-e-tela-remota.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** um **contêiner** é um processo comum do Linux que o kernel isola dos outros (ele enxerga só os próprios arquivos, processos e rede), uma **imagem** é o pacote de arquivos de onde esse processo nasce e um **volume** é a pasta que sobrevive quando o contêiner é apagado; o projeto entrega o programa, o `ffmpeg`, a tela virtual e o instalador da Steam numa imagem, e guarda o jogo e o login da Steam num volume.

## O problema que isso resolve

Para transmitir **um** servidor de jogo, a máquina precisa ter, ao mesmo tempo: o runtime do .NET 11, o `ffmpeg`, um servidor de tela virtual, um servidor de som, um servidor de tela remota, o cliente da Steam com as bibliotecas de 32 bits dele, o VirtualGL e o próprio jogo. Tudo em versões que funcionam juntas.

Para transmitir **dois** servidores, tudo isso existe duas vezes, e cada cópia quer as mesmas coisas: a tela `:0`, a porta de console `27999`, a pasta `~/.steam`, uma conta Steam só dela. Instalado direto no Ubuntu, isso vira dois usuários, duas telas com números diferentes, portas trocadas à mão e um "na minha máquina funciona" a cada atualização.

O contêiner resolve os dois problemas de uma vez:

1. **Empacotar.** A imagem leva o programa e tudo de que ele depende. A máquina só precisa do Docker e do driver da placa de vídeo.
2. **Repetir.** A mesma imagem vira dois contêineres. Cada um acha que está sozinho na máquina: tem a própria tela `:0`, a própria porta `27999` e a própria pasta `/home/stream`.

## Analogia

> 💡 **Analogia.** Pense no `dotnet publish --self-contained`: a pasta publicada leva o runtime junto, e roda em qualquer máquina sem instalar o .NET. A **imagem** é essa ideia levada até o fim: ela leva também as bibliotecas do sistema, o `ffmpeg`, o `apt` inteiro de um Ubuntu. O **contêiner** é o processo que você inicia a partir dela. E o **volume** é o banco de dados: você publica uma versão nova do programa quantas vezes quiser, e os dados continuam lá.

Onde a analogia deixa de valer: a imagem **não** leva o kernel. Todos os contêineres usam o kernel da máquina hospedeira. É por isso que um contêiner inicia em menos de um segundo (não há sistema operacional para ligar), e é por isso também que uma configuração de segurança **do Ubuntu da máquina** conseguiu impedir a Steam de rodar **dentro** do contêiner (o [caso 1](#o-que-as-três-security_opt-desligam-e-por-quê), mais abaixo).

## Como funciona

### Imagem, contêiner e volume

| Peça | O que é | Em C#, lembra | No projeto |
|---|---|---|---|
| **Imagem** | Um pacote só de leitura com arquivos (um Ubuntu mínimo + o que você instalou) e metadados (qual comando rodar, com qual usuário, quais variáveis) | A pasta de `dotnet publish`, ou um pacote NuGet: imutável e versionado | `ghcr.io/altair-sossai/l4d2-match-stream:latest` |
| **Contêiner** | Um processo (e os filhos dele) iniciado a partir da imagem, com uma camada de escrita própria por cima | Uma instância em execução; apagar e criar de novo é barato | `servidor-1`, `servidor-2` |
| **Volume** | Uma pasta administrada pelo Docker, montada dentro do contêiner, que **não** é apagada com ele | O banco de dados ou o disco de dados | `servidor-1-home`, montado em `/home/stream` |
| **Registro** (*registry*) | O servidor de onde se baixam imagens | O nuget.org | GHCR (GitHub Container Registry) |

```mermaid
flowchart LR
    REG["Registro (GHCR)<br/>imagem l4d2-match-stream"]
    subgraph HOST["Máquina (Ubuntu Server, um kernel só)"]
        IMG["Imagem baixada<br/>(só leitura)"]
        subgraph C1["Contêiner servidor-1"]
            P1["tini → dotnet, Xvfb,<br/>PulseAudio, Steam, jogo, ffmpeg"]
        end
        subgraph C2["Contêiner servidor-2"]
            P2["tini → dotnet, Xvfb,<br/>PulseAudio, Steam, jogo, ffmpeg"]
        end
        V1[("Volume servidor-1-home<br/>Steam, login, jogo")]
        V2[("Volume servidor-2-home<br/>Steam, login, jogo")]
    end
    REG -- "docker compose pull" --> IMG
    IMG --> C1
    IMG --> C2
    V1 -- "/home/stream" --- C1
    V2 -- "/home/stream" --- C2
```

O que o contêiner escreve fora do volume (por exemplo `/tmp` e a pasta de buffer `/var/lib/match-stream/buffer`) vai para a **camada de escrita** dele. Essa camada sobrevive a um `restart`, mas some quando o contêiner é **recriado** (`docker compose up` depois de baixar uma imagem nova, ou `docker compose down`).

### Camadas e cache

Uma imagem é uma pilha de **camadas**. Cada instrução do Dockerfile que muda arquivos (`RUN`, `COPY`) cria uma camada com a diferença em relação à anterior. Duas consequências práticas:

- **Cache de build.** Se a instrução e os arquivos que ela usa não mudaram, o Docker reaproveita a camada pronta. Por isso a ordem das instruções importa: o que muda pouco vai em cima, o que muda sempre vai embaixo.
- **Download só do que mudou.** Ao atualizar a imagem, a máquina baixa só as camadas novas. Mudou uma linha do programa? As camadas com o Ubuntu, o `ffmpeg` e a Steam já estão lá.

### O Dockerfile real, em dois estágios

O [`Dockerfile`](../../Dockerfile) do projeto tem dois `FROM`. Cada `FROM` começa um **estágio**; só o último vira a imagem final. É o jeito de usar o SDK do .NET (grande) para compilar sem levá-lo para a imagem que roda.

**Estágio 1: compilar.**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/L4D2MatchStream/L4D2MatchStream.csproj src/L4D2MatchStream/
RUN dotnet restore src/L4D2MatchStream/L4D2MatchStream.csproj --runtime linux-x64
COPY src/ src/
RUN dotnet publish src/L4D2MatchStream --configuration Release --no-restore --runtime linux-x64 --no-self-contained --output /app -p:UseAppHost=false
```

| Linha | O que faz |
|---|---|
| `FROM ... sdk:11.0 AS build` | Parte da imagem oficial com o SDK do .NET 11 e dá o nome `build` ao estágio |
| `WORKDIR /source` | Cria a pasta e passa a trabalhar nela (um `cd` que vale para as próximas linhas) |
| `COPY ...csproj` + `RUN dotnet restore` | Copia **só** o `.csproj` e baixa os pacotes NuGet. Como o `.csproj` muda pouco, essa camada fica em cache: mexer num `.cs` não baixa os pacotes de novo |
| `COPY src/ src/` | Agora sim, o código todo |
| `RUN dotnet publish ... --output /app` | Publica em `/app`. `--no-restore` porque o restore já foi feito. `-p:UseAppHost=false` não gera o executável nativo `L4D2MatchStream`: fica só o `L4D2MatchStream.dll`, que será aberto com `dotnet L4D2MatchStream.dll`. `--runtime linux-x64` (também no `restore`) publica para Linux de 64 bits, e `--no-self-contained` deixa o runtime do .NET fora da pasta: ele vem da imagem `runtime:11.0`, mais abaixo. Os dois são de 2026-12-30, quando a HUD da transmissão trouxe uma biblioteca com uma parte nativa por sistema |

**Estágio 2: a imagem que roda.**

```dockerfile
FROM ubuntu:24.04
ARG VIRTUALGL_VERSION=3.1.5
ARG VIRTUALGL_SHA256=df3f7788ce41b182a47c0d298e5cd6d2d63579522cb41825970b7726e825485e
ARG VIRTUALGL32_SHA256=7dc63ecb47d7ab9cb486bb21a9a968dee853380da760cc7f36f616d09ec62b9e
ENV DEBIAN_FRONTEND=noninteractive
RUN dpkg --add-architecture i386 \
    && apt-get update \
    && echo steam steam/question select "I AGREE" | debconf-set-selections \
    && echo steam steam/license note "" | debconf-set-selections \
    && apt-get install --yes --no-install-recommends \
        ca-certificates curl dbus-x11 ffmpeg fonts-dejavu-core fonts-noto-cjk fonts-noto-core libfontconfig1 libicu74 locales mesa-utils novnc pulseaudio \
        steam-installer tini tzdata websockify x11-xserver-utils x11vnc xvfb xz-utils zenity \
        libegl1 libegl1:i386 libgl1 libgl1:i386 libgl1-mesa-dri libgl1-mesa-dri:i386 libglx-mesa0 libglx-mesa0:i386 \
        libglu1-mesa libglu1-mesa:i386 libxtst6 libxtst6:i386 libxv1 libxv1:i386 \
    && curl --fail --silent --show-error --location --output /tmp/virtualgl.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl_${VIRTUALGL_VERSION}_amd64.deb" \
    && curl --fail --silent --show-error --location --output /tmp/virtualgl32.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl32_${VIRTUALGL_VERSION}_amd64.deb" \
    && echo "${VIRTUALGL_SHA256}  /tmp/virtualgl.deb" | sha256sum --check \
    && echo "${VIRTUALGL32_SHA256}  /tmp/virtualgl32.deb" | sha256sum --check \
    && apt-get install --yes --no-install-recommends /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --force /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --recursive --force /var/lib/apt/lists/* \
    && locale-gen en_US.UTF-8 \
    && usermod --login stream --home /home/stream --move-home ubuntu \
    && groupmod --new-name stream ubuntu \
    && mkdir --parents /tmp/.X11-unix /var/lib/match-stream/buffer \
    && chmod 1777 /tmp/.X11-unix \
    && chown --recursive stream:stream /var/lib/match-stream
```

É um `RUN` só, com tudo encadeado por `&&`. Motivo: cada `RUN` é uma camada, e um arquivo apagado numa camada **posterior** continua ocupando espaço na anterior. Baixando, instalando e apagando na mesma instrução, os `.deb` e as listas do `apt` não ficam na imagem.

| Trecho | O que faz | Por quê |
|---|---|---|
| `ARG VIRTUALGL_VERSION=3.1.5` | Variável que só existe durante o build | Trocar a versão do VirtualGL sem editar as URLs |
| `ARG VIRTUALGL_SHA256=...` e `ARG VIRTUALGL32_SHA256=...` | O resumo SHA-256 esperado de cada um dos dois pacotes do VirtualGL | Para conferir o que foi baixado (duas linhas abaixo). Trocar a versão exige trocar também os dois resumos |
| `ENV DEBIAN_FRONTEND=noninteractive` | Faz o `apt` não abrir perguntas na tela | Num build não há ninguém para responder |
| `dpkg --add-architecture i386` | Permite instalar pacotes de 32 bits (`pacote:i386`) ao lado dos de 64 | O jogo é um programa de 32 bits ([Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md)) |
| `debconf-set-selections` (duas linhas) | Responde de antemão à pergunta de licença do pacote `steam-installer` | Sem isso a instalação pararia esperando o "I AGREE". Quem usa a imagem está aceitando o Acordo de Assinatura do Steam |
| `apt-get install ... --no-install-recommends` | Instala só as dependências obrigatórias | Imagem menor |
| `ffmpeg`, `xvfb`, `pulseaudio`, `x11vnc`, `novnc`, `websockify` | Captura, tela virtual, som e tela remota | [Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md), [ffmpeg](05-ffmpeg-captura-e-segmentos.md) |
| `steam-installer`, `zenity`, `dbus-x11`, `xz-utils`, `fonts-dejavu-core` | O instalador da Steam do Ubuntu e utilitários de desktop que ele espera encontrar | [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md) |
| `libgl1`, `libegl1`, `libglx-mesa0`... e os pares `:i386` | As bibliotecas de OpenGL de 64 e de 32 bits | [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md) |
| `fonts-noto-core`, `fonts-noto-cjk`, `libfontconfig1` | As fontes que desenham, na HUD da transmissão, os caracteres que a fonte dela não tem, e a biblioteca com que o desenho encontra as fontes instaladas (2026-12-30) | [A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md#as-letras-e-as-imagens) |
| `libicu74`, `ca-certificates`, `tzdata`, `locales` | Dependências do runtime do .NET no Linux (globalização), certificados para HTTPS, fusos horários (a variável `TZ`) e o locale `en_US.UTF-8` | O programa fala HTTPS com o site e com o YouTube e põe a hora local no título da live |
| `curl ... virtualgl*.deb` + `apt-get install` | Baixa e instala o VirtualGL de 64 e de 32 bits direto das releases do projeto | Ele não está nos repositórios do Ubuntu |
| `echo "<resumo>  <arquivo>" \| sha256sum --check` (duas linhas) | Calcula o SHA-256 de cada pacote baixado e compara com o esperado. Se um diferir, o comando falha e a construção **para** | Os pacotes são instalados como root, e antes de 2026-12-24 nada distinguia um arquivo trocado no caminho daquele com que a imagem foi construída e testada ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#a-conferência-dos-pacotes-baixados)) |
| `rm ... /var/lib/apt/lists/*` | Apaga o índice de pacotes do `apt` | Só serve durante a instalação |
| `usermod --login stream ...` + `groupmod` | Renomeia o usuário `ubuntu`, que a imagem `ubuntu:24.04` já traz, para `stream`, com a pasta `/home/stream` | O contêiner não roda como `root` |
| `mkdir /tmp/.X11-unix` + `chmod 1777` | Cria a pasta dos sockets do servidor de tela, com as permissões de `/tmp` | O usuário `stream` vai iniciar o Xvfb e precisa conseguir criar o socket ali |
| `mkdir .../buffer` + `chown` | Cria a pasta dos segmentos de vídeo e a entrega ao usuário `stream` | É onde o vídeo espera o atraso |

O resto do estágio monta o programa em cima disso:

```dockerfile
COPY --from=mcr.microsoft.com/dotnet/runtime:11.0 /usr/share/dotnet /usr/share/dotnet
RUN ln --symbolic /usr/share/dotnet/dotnet /usr/bin/dotnet
WORKDIR /app
COPY --from=build /app .
COPY deploy/docker/appsettings.json /etc/match-stream/appsettings.json
COPY --chmod=755 deploy/docker/entrypoint.sh /usr/local/bin/stream-entrypoint
COPY --chmod=755 deploy/docker/game.sh /usr/local/bin/stream-game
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
USER stream
VOLUME ["/home/stream"]
EXPOSE 6080
ENTRYPOINT ["tini", "--", "stream-entrypoint"]
```

| Linha | O que faz |
|---|---|
| `COPY --from=mcr.microsoft.com/dotnet/runtime:11.0 ...` | `--from` aceita também **outra imagem**: copia a pasta do runtime do .NET 11 da imagem oficial, em vez de instalá-lo pelo `apt` |
| `RUN ln --symbolic ...` | Deixa o comando `dotnet` no `PATH` |
| `COPY --from=build /app .` | Traz do estágio 1 **só** o resultado do `publish`. O SDK e o código-fonte ficam para trás |
| `COPY deploy/docker/appsettings.json ...` | As configurações que valem dentro da imagem (argumentos do jogo e do `ffmpeg`) |
| `COPY --chmod=755 ... stream-entrypoint` / `stream-game` | Os dois scripts da imagem, já executáveis e com nomes de comando. Explicados em [Tela virtual](02-tela-virtual-som-e-tela-remota.md#o-entrypointsh-linha-a-linha) e em [Steam e o jogo](04-steam-e-o-jogo-no-linux.md#o-gamesh-linha-a-linha) |
| `ENV ...` | Variáveis que todo processo do contêiner herda: a tela (`DISPLAY=:0`), o tamanho dela (1920x1080, o da maior qualidade de vídeo), `/usr/games` no `PATH` (é onde o Ubuntu instala o comando `steam`), os gráficos do jogo (`GAME_VIDEO_SETTINGS`, que o `game.sh` escreve no arquivo de vídeo do jogo), os interruptores `STREAM_GPU` e `STREAM_STEAM`, e as três da placa de vídeo |
| `USER stream` | Dali em diante (e ao rodar) o usuário é `stream`, não `root` |
| `VOLUME ["/home/stream"]` | Declara que essa pasta guarda dados que devem ficar fora do contêiner. Se ninguém montar um volume ali, o Docker cria um anônimo |
| `EXPOSE 6080` | Só **documenta** que o contêiner escuta nessa porta (a tela remota). Quem publica a porta de verdade é o Compose |
| `ENTRYPOINT ["tini", "--", "stream-entrypoint"]` | O comando que roda quando o contêiner inicia: o `tini`, que por sua vez roda o script de entrada |

> ⚠️ **Atenção.** A imagem **não tem o jogo nem conta Steam**. Ela tem o *instalador* da Steam. O cliente, o login e o jogo aparecem no volume na primeira configuração ([Primeira configuração](../04-operacao/02-primeira-configuracao.md)).

O arquivo [`.dockerignore`](../../.dockerignore) diz o que **não** enviar para o build: `bin`, `obj`, `.git`, `.github`, `wiki`, `branding`, `plugins`, `tests` e os `.md`. Assim o pacote de arquivos enviado ao build (o *contexto*) fica pequeno, e nada disso entra na imagem por engano.

### O Compose: um serviço por servidor de jogo

O `docker run` aceita dezenas de opções na linha de comando. O **Docker Compose** põe essas opções num arquivo YAML, para vários contêineres de uma vez. O do projeto é o [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml):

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

| Trecho | O que significa |
|---|---|
| `x-stream: &stream` | Um bloco que o Compose **ignora** (toda chave de topo que começa com `x-` é livre). O `&stream` é uma **âncora** do YAML: dá um nome ao bloco |
| `<<: *stream` | "Copie aqui tudo o que está na âncora `stream`". É a herança do YAML: o que é igual para todos os servidores fica escrito uma vez |
| `image` | De qual imagem criar o contêiner |
| `restart: unless-stopped` | Se o processo principal morrer ou a máquina reiniciar, o Docker sobe o contêiner de novo. Só não sobe se você mesmo o parou. A parte da máquina foi testada em 2026-12-25: ela foi desligada e ligada, e o contêiner voltou sozinho, com a placa de vídeo visível lá dentro e a Steam rodando ([O que foi testado](../05-testes/01-o-que-foi-testado.md)) |
| `stop_grace_period: 45s` | Quanto o Docker espera, depois de pedir ao contêiner que pare, antes de matá-lo. O padrão é 10 s. O programa se dá 30 s para fechar a captura, o jogo e o envio e encerrar a transmissão; com o padrão, podia ser morto no meio (desde 2026-12-24) |
| `shm_size: 1gb` | Tamanho de `/dev/shm`, a pasta de **memória compartilhada**. O padrão do Docker é 64 MB. Programas gráficos trocam imagens com o servidor de tela por memória compartilhada, e a interface da Steam é um navegador embutido, que usa muito essa pasta. A ficha do projeto não registra um teste com o valor padrão |
| `runtime: nvidia` | Entrega a placa de vídeo ao contêiner ([Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md)) |
| `devices` | Nomeia os dispositivos da placa que o contêiner usa. Sem isso ele perdia a placa quando o systemd da máquina recarregava as unidades ([Pontos de atenção](../06-pontos-de-atencao.md)) |
| `security_opt` | Afrouxa três mecanismos de isolamento. É a seção seguinte |
| `env_file: servidor-1.env` | Cada linha `NOME=valor` do arquivo vira uma variável de ambiente do contêiner. É por onde entram o endereço do site e a **chave de transmissão**, que diz ao site qual servidor de jogo este contêiner transmite. (Até 2026-12-24 entravam por aqui também as chaves do YouTube; hoje elas ficam no site.) Desde o Compose publicado na noite de 2026-12-25, o `env_file` é uma lista: esse arquivo e, se existir (`required: false`), o `servidor-1.settings.env`, com o que não é segredo ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#o-segundo-arquivo-de-configurações)). O arquivo fica fora do git (`deploy/*.env` está no `.gitignore`); o modelo é o [`server.env.example`](../../deploy/server.env.example) |
| `environment:` com `Stream__Game__ClientPort` | Uma variável de ambiente escrita no próprio Compose: a porta de onde o jogo de cada contêiner fala com o servidor de jogo, `27667` num e `27668` no outro (desde 2026-12-26). Dois jogos atrás do mesmo roteador, falando com o mesmo endereço pela mesma porta, podem não conseguir conectar |
| `ports: "127.0.0.1:6081:6080"` | Publica a porta `6080` **do contêiner** na porta `6081` **da máquina**, mas só no endereço `127.0.0.1`. De outra máquina da rede ninguém alcança a tela remota; só por um túnel SSH ([Tela remota](02-tela-virtual-som-e-tela-remota.md#tela-remota-x11vnc-websockify-e-novnc)) |
| `volumes: servidor-1-home:/home/stream` | Monta o volume `servidor-1-home` na pasta `/home/stream` do contêiner |
| `volumes:` (no fim) | Declara os volumes com nome. O Docker os cria na primeira vez |
| `networks: - servidor-1` e `networks:` (no fim) | Declara uma **rede do Docker para cada serviço** e liga cada contêiner só à sua |

Repare que **nenhuma** outra porta é publicada. A porta de console do jogo (`27999`) é a mesma nos dois contêineres e não há conflito: cada contêiner tem a própria pilha de rede (o *namespace* de rede da próxima seção), com as próprias portas.

**Uma rede por servidor.** Ter a própria pilha de rede não impede dois contêineres de conversar: o Docker os liga a uma **rede virtual**, e quem está na mesma rede se alcança pelo nome. Sem nada escrito, o Compose cria uma rede só para o projeto e põe todos os serviços nela; os dois contêineres ficavam, então, um ao alcance do outro, tela remota inclusive. Desde 2026-12-24 o arquivo declara duas redes, e cada serviço entra só na sua: o jogo de um contêiner não tem caminho até o outro. A saída para a internet continua igual. A mudança é da revisão de organização, publicada na noite de 2026-12-24 (pull request #6): o deploy levou o arquivo à máquina, e foi a primeira vez em que as redes novas foram usadas lá. Que um contêiner deixou de alcançar o outro não foi experimentado ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#uma-rede-por-servidor)).

### O que isola um contêiner

"Isolado" não é uma coisa só. São vários mecanismos do kernel, cada um cuidando de um aspecto:

| Mecanismo | O que faz | Exemplo |
|---|---|---|
| **Namespaces** | Dão ao processo uma **visão própria** de um recurso | Namespace de PID: o contêiner só vê os próprios processos, e o primeiro deles é o PID 1. De rede: tem as próprias portas. De montagem (*mount*): tem a própria árvore de arquivos |
| **cgroups** | **Limitam e medem** o uso de CPU, memória e disco | O projeto não define limites |
| **Capabilities** | Dividem o poder do `root` em dezenas de pedaços; o Docker tira a maioria | `CAP_SYS_ADMIN` (montar discos, entre muitas outras coisas) não é dada |
| **seccomp** (*secure computing mode*) | Um **filtro de chamadas de sistema**: uma lista do que o processo pode pedir ao kernel | O perfil padrão do Docker recusa dezenas de chamadas, entre elas as que criam namespaces novos |
| **AppArmor** | Um módulo de segurança que aplica um **perfil por programa**: quais arquivos pode abrir, se pode montar, se pode criar namespaces | O Docker aplica o perfil `docker-default` a todo contêiner |
| **Caminhos mascarados** | O Docker cobre ou deixa só para leitura partes de `/proc` e `/sys` | `/proc/kcore`, `/proc/sys` |

> 💡 **Analogia.** Os namespaces são as **paredes** do apartamento: você não vê o vizinho. Seccomp e AppArmor são o **regulamento do prédio**: mesmo dentro do seu apartamento, há coisas que você não pode fazer (derrubar uma parede, por exemplo). Onde a analogia deixa de valer: o regulamento não é do prédio (do Docker) só. O AppArmor é do **kernel da máquina**, e os perfis carregados no Ubuntu hospedeiro valem para programas de dentro do contêiner também.

Um **user namespace** é um tipo especial: dentro dele, um usuário comum pode ser "root de mentira" e, com isso, criar outros namespaces (de montagem, por exemplo) sem ser root de verdade. É a base dos contêineres sem privilégio. Guarde esse nome: a Steam precisa dele.

### O que as três `security_opt` desligam, e por quê

**O sintoma (caso 1).** Na primeira tentativa, a Steam parava com a mensagem:

```
Steam now requires user namespaces to be enabled
```

**A causa.** O cliente novo da Steam roda **dentro de um contêiner próprio**, montado por duas ferramentas da Valve e do mundo Linux: o **pressure-vessel** e o **bubblewrap** ([Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md)). Para montar esse contêiner, o bubblewrap cria um user namespace e, dentro dele, monta pastas. É um contêiner dentro de um contêiner, e o de fora barra o de dentro em três pontos:

| Barreira | O que ela impede | Opção que a remove |
|---|---|---|
| Perfil **seccomp** padrão do Docker | As chamadas de sistema que criam namespaces novos, para quem não tem `CAP_SYS_ADMIN` | `seccomp:unconfined` |
| Perfil **AppArmor** `docker-default` | `mount` dentro do contêiner. Além disso, o Ubuntu 24.04 vem com `kernel.apparmor_restrict_unprivileged_userns=1`: um programa sem privilégio só cria user namespaces se o perfil AppArmor **dele** permitir | `apparmor:unconfined` |
| **Caminhos mascarados** de `/proc` e `/sys` | O bubblewrap monta um `/proc` novo no namespace dele, e o kernel recusa essa montagem quando o `/proc` que o processo enxerga está parcialmente coberto | `systempaths=unconfined` |

**Por que funciona sem mexer na máquina.** Com `apparmor:unconfined`, o contêiner deixa de estar sob o `docker-default`. Mas o AppArmor continua ligado no kernel, e o Ubuntu 24.04 já traz um perfil chamado `steam`, associado ao caminho do executável. Quando `/usr/games/steam` roda dentro do contêiner, ele cai nesse perfil, que libera `userns`. Resultado: a restrição do Ubuntu continua valendo para o resto da máquina, e a Steam passa por ter um perfil que a autoriza.

As alternativas seriam piores: desligar a restrição na máquina inteira (`sysctl kernel.apparmor_restrict_unprivileged_userns=0`) ou rodar o contêiner com `--privileged`, que entrega todas as capabilities e todos os dispositivos.

> ⚠️ **Atenção.** Essas três opções **afrouxam o isolamento** do contêiner: sem filtro de chamadas de sistema, sem perfil AppArmor do Docker, com `/proc` e `/sys` descobertos. É o preço para a Steam rodar ali. O contêiner continua com namespaces próprios e sem capabilities extras, e roda como o usuário `stream`, mas um programa malicioso lá dentro teria mais superfície para atacar o kernel. Por isso a conta Steam é só de transmissão e a imagem só roda o que o projeto põe nela. O assunto está em [Pontos de atenção](../06-pontos-de-atencao.md).

A ficha do projeto registra a solução com as três opções juntas. Qual erro cada uma, sozinha, deixaria de fora não foi anotado.

### tini: o PID 1

Dentro do namespace de PID, o primeiro processo do contêiner é o **PID 1**. No Linux, o PID 1 tem duas obrigações que um programa comum não cumpre:

1. **Adotar órfãos e recolher zumbis.** Quando um processo morre, ele vira um *zumbi* até o pai ler o código de saída dele. Se o pai já morreu, o processo é adotado pelo PID 1, que precisa fazer essa leitura. Um PID 1 que não faz isso acumula zumbis.
2. **Tratar sinais.** Para o PID 1, um sinal sem tratador registrado é **ignorado** (para os outros processos, o padrão de `SIGTERM` é encerrar). Um `docker stop` manda `SIGTERM` ao PID 1; se ele ignorar, o Docker espera o tempo limite (10 s por padrão; 45 s no Compose deste projeto) e mata com `SIGKILL`.

O **tini** é um programa minúsculo feito só para ser PID 1: inicia **um** filho, repassa a ele os sinais que recebe e recolhe os zumbis. No projeto isso importa de verdade, porque o contêiner tem muitos processos que nascem e morrem: a Steam e os ajudantes dela, o jogo, um `ffmpeg` de captura e outro de envio a cada partida.

```mermaid
flowchart TB
    T["PID 1: tini"]
    E["stream-entrypoint (sh)<br/>depois vira dotnet (exec)"]
    X["Xvfb"]
    PA["pulseaudio"]
    V["x11vnc + websockify<br/>(só com VNC_PASSWORD)"]
    S["steam -silent<br/>e os processos dela"]
    G["stream-game → hl2_linux"]
    F1["ffmpeg (captura)"]
    F2["ffmpeg (envio)"]
    T --> E
    E -. "iniciados em segundo plano" .-> X
    E -.-> PA
    E -.-> V
    E -.-> S
    E -- "Process.Start" --> G
    E -- "Process.Start" --> F1
    E -- "Process.Start" --> F2
```

O `--` em `tini -- stream-entrypoint` separa as opções do tini do comando que ele deve rodar.

### Por que o jogo e a conta ficam no volume

| Se estivessem na imagem... | Com o volume |
|---|---|
| A imagem é **pública** (GHCR). O login da Steam iria junto, para qualquer um baixar | O login fica só na máquina, dentro do volume |
| O jogo é **pago** e tem vários gigabytes. Distribuí-lo numa imagem não é permitido, nem prático | A Steam baixa o jogo com a conta que o comprou |
| A Steam e o jogo **se atualizam sozinhos**. Numa imagem (só leitura), a atualização se perderia a cada recriação do contêiner | As atualizações ficam gravadas |
| Cada servidor de jogo precisa de **outra conta** | Um volume por serviço: `servidor-1-home`, `servidor-2-home` |
| Atualizar o programa exigiria refazer login e baixar o jogo | Imagem nova, mesmo volume: o login continua lá |

Um detalhe do Docker ajuda aqui: quando um volume **com nome** e **vazio** é montado sobre uma pasta que já tem conteúdo na imagem, o Docker copia esse conteúdo para o volume, com dono e permissões. Por isso `/home/stream` nasce pertencendo ao usuário `stream`, e a Steam consegue escrever nela.

## Exemplo concreto

Dois serviços no ar, lado a lado. O que cada um tem de **próprio** e o que é **da máquina**:

| Recurso | `servidor-1` | `servidor-2` | Compartilhado? |
|---|---|---|---|
| Imagem | `l4d2-match-stream:latest` | a mesma | Sim, uma cópia no disco |
| Tela | `:0` (1920x1080) | `:0` (1920x1080) | Não: cada contêiner tem o próprio `/tmp/.X11-unix` |
| Porta de console do jogo | `27999` | `27999` | Não: redes separadas |
| Tela remota, dentro | `6080` | `6080` | Não |
| Tela remota, na máquina | `127.0.0.1:6081` | `127.0.0.1:6082` | A máquina é uma só, por isso os números mudam |
| `/home/stream` | volume `servidor-1-home` | volume `servidor-2-home` | Não |
| Configuração | `servidor-1.env` | `servidor-2.env` | Não |
| Conta Steam | uma | outra | Não: uma conta não abre o jogo em dois lugares |
| Kernel, driver e placa de vídeo | | | **Sim** |

Dois contêineres ao mesmo tempo, com duas lives, foram testados em 2026-12-26, com um jogador em cada servidor ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)).

## 🧪 Experimente

Na máquina de transmissão, na pasta da instalação, `~/l4d2-match-stream` (o nome do serviço é o do Compose):

```bash
# 1. O que o Compose entende depois de expandir a âncora x-stream
docker compose config

# 2. Quem é o PID 1 do contêiner
docker compose exec servidor-1 sh -c 'tr "\0" " " < /proc/1/cmdline; echo'
# tini -- stream-entrypoint

# 3. O filtro de chamadas de sistema e o perfil AppArmor deste contêiner
docker compose exec servidor-1 grep Seccomp: /proc/self/status   # Seccomp: 0  (sem filtro)
docker compose exec servidor-1 cat /proc/self/attr/current       # unconfined

# 4. Os mesmos dois comandos num contêiner comum, para comparar
docker run --rm ubuntu:24.04 grep Seccomp: /proc/self/status     # Seccomp: 2  (com filtro)
docker run --rm ubuntu:24.04 cat /proc/self/attr/current         # docker-default (enforce)

# 5. Os volumes e quanto eles ocupam
docker volume ls
docker compose exec servidor-1 du -sh /home/stream
```

Em qualquer máquina com Docker (Windows inclusive), dá para ver as camadas e o cache funcionando. Na raiz do repositório:

```bash
docker build -t l4d2-match-stream:estudo .     # a primeira vez demora
docker build -t l4d2-match-stream:estudo .     # a segunda termina em segundos: tudo em cache
docker history l4d2-match-stream:estudo        # uma linha por camada, com o tamanho de cada uma
```

Mude um espaço em qualquer `.cs` e construa de novo: só as camadas a partir de `COPY src/ src/` são refeitas no estágio de build, e a camada grande do `apt-get` continua em cache.

## E se...?

| Situação | O que acontece |
|---|---|
| **`docker compose down`** | Os contêineres são apagados; os volumes ficam. No próximo `up -d` a Steam continua com o login feito e o jogo instalado |
| **`docker compose down -v`** | Apaga também os volumes: login e jogo vão embora. É preciso refazer a [primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| **Sai uma imagem nova** | `docker compose pull` e `docker compose up -d` recriam os contêineres com a imagem nova. O volume é o mesmo. A pasta de buffer some junto com o contêiner antigo, sem prejuízo: ela é esvaziada a cada transmissão. Desde 2026-12-25 quem busca a imagem é a própria máquina, a cada meia hora (desde 2026-12-31, por um temporizador dela), e a busca pula um servidor que está no ar; este repositório não atualiza mais nenhuma máquina ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)) |
| **O programa (`dotnet`) morre** | O tini sai com ele, o contêiner para e o `restart: unless-stopped` o sobe de novo, do zero: tela, som, Steam e programa |
| **O contêiner reinicia sem ser recriado** | A camada de escrita é a mesma, então sobras em `/tmp` continuam lá. É por isso que o script de entrada apaga o arquivo de trava da tela antes de iniciar o Xvfb |
| **Tirar as `security_opt`** | A Steam volta a parar com "Steam now requires user namespaces to be enabled" |
| **Um terceiro servidor de jogo** | Mais um serviço (`servidor-3`), mais um `.env`, mais um volume, outra porta na máquina (`6083`) e outra conta Steam |
| **Dois serviços apontando para o mesmo volume** | Duas Steams escrevendo nos mesmos arquivos, com a mesma conta. Não faça |
| **`docker stop` no meio de uma partida** | O tini repassa o `SIGTERM` ao programa, que começa a encerrar ([Um worker em .NET](08-dotnet-worker.md#o-encerramento)). O Docker espera 45 s antes do `SIGKILL` (`stop_grace_period`; o padrão seria 10 s). Testado em 2026-12-24 com destino RTMP: 3,7 s, a captura parou, o jogo fechou, código de saída 0. O último minuto capturado não vai ao ar, por desenho. Com o YouTube: não medido |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `Dockerfile` | Os dois estágios: compilar com o SDK, montar a imagem sobre o Ubuntu 24.04 | [`Dockerfile`](../../Dockerfile) · [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| `deploy/docker-compose.yml` | Um serviço por servidor de jogo, com a âncora `x-stream` | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| `deploy/server.env.example` | Modelo do `.env` de cada serviço | [`server.env.example`](../../deploy/server.env.example) · [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| `deploy/docker/entrypoint.sh` | O que roda dentro do contêiner, na ordem | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) |
| `tests/container/docker-compose.yml` | Um Compose de teste: a mesma imagem, sem Steam e sem placa de vídeo, com um "site de mentira" e um servidor RTMP local | [`tests/container`](../../tests/container/docker-compose.yml) · [O que foi testado](../05-testes/01-o-que-foi-testado.md) |
| `.github/workflows/build.yml` | Constrói a imagem e a publica no GHCR | [Pipelines](../04-operacao/05-pipelines.md) |
| A máquina | Docker, driver e NVIDIA Container Toolkit instalados | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Imagem × contêiner** | A imagem é o molde, só de leitura. O contêiner é uma execução dele. De uma imagem saem quantos contêineres você quiser |
| **Contêiner × máquina virtual** | A máquina virtual tem um kernel próprio e hardware simulado. O contêiner é um processo do kernel da máquina, com a visão restrita |
| **Volume × camada de escrita** | Os dois aceitam escrita. A camada some quando o contêiner é recriado; o volume fica |
| **`restart` × recriar** | `restart` reinicia o **mesmo** contêiner (mesma camada de escrita). `up` depois de um `pull` cria **outro** |
| **`EXPOSE` × `ports`** | `EXPOSE` é uma anotação na imagem. `ports` é o que abre a porta na máquina |
| **`env_file` × `.env`** | `env_file` entrega variáveis **ao contêiner**. Um arquivo chamado `.env` ao lado do Compose serve para preencher `${VARIAVEL}` **dentro do YAML**. O projeto usa o primeiro |
| **`ARG` × `ENV`** | `ARG` existe só durante o build. `ENV` fica na imagem e chega aos processos |
| **`ENTRYPOINT` × `CMD`** | O `ENTRYPOINT` é o comando fixo. O `CMD` (ou o `command` do Compose) são argumentos extras, que aqui chegam ao programa pelo `"$@"` do script de entrada |
| **seccomp × AppArmor** | O seccomp filtra **quais chamadas de sistema** existem para o processo. O AppArmor decide **sobre o quê** elas podem agir (arquivos, montagens, namespaces) |
| **`--privileged` × `security_opt`** | `--privileged` entrega tudo (capabilities, dispositivos, sem filtros). As três `security_opt` desligam só três filtros |

## Veja também

- [Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md): o que o script de entrada sobe dentro do contêiner.
- [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md): o `runtime: nvidia` e as três variáveis `NVIDIA_*` e `VGL_*`.
- [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md): quem é o pressure-vessel e por que ele pede user namespaces.
- [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md): os mesmos arquivos, do ponto de vista do código.
- [Pontos de atenção](../06-pontos-de-atencao.md): o que o isolamento afrouxado significa na prática.

📚 [Visão geral do Docker](https://docs.docker.com/get-started/docker-overview/) · [Referência do Dockerfile](https://docs.docker.com/reference/dockerfile/) · [Builds em vários estágios](https://docs.docker.com/build/building/multi-stage/) · [Referência do arquivo Compose](https://docs.docker.com/reference/compose-file/) · [Perfis seccomp no Docker](https://docs.docker.com/engine/security/seccomp/) · [AppArmor no Docker](https://docs.docker.com/engine/security/apparmor/) · [tini](https://github.com/krallin/tini) · [user_namespaces(7)](https://man7.org/linux/man-pages/man7/user_namespaces.7.html)

## ✅ Autoavaliação

1. A imagem do projeto tem o Left 4 Dead 2 dentro? Onde ele fica, e quem o põe lá?
   <details><summary>Resposta</summary>

   Não. A imagem tem só o instalador da Steam. O cliente da Steam, o login e o jogo ficam no volume montado em `/home/stream`. Quem os põe lá é a própria Steam, na primeira configuração, com a conta em que a pessoa entra pela tela remota.
   </details>

2. Por que o Dockerfile copia o `.csproj` e roda `dotnet restore` **antes** de copiar o resto do código?
   <details><summary>Resposta</summary>

   Por causa do cache de camadas. O `.csproj` muda pouco, então a camada do `restore` é reaproveitada na maioria dos builds. Se o código inteiro fosse copiado antes, qualquer mudança num `.cs` invalidaria essa camada e os pacotes NuGet seriam baixados de novo.
   </details>

3. Os dois contêineres usam a tela `:0` e a porta `27999`. Por que não há conflito? E por que a tela remota precisa de números diferentes (`6081` e `6082`)?
   <details><summary>Resposta</summary>

   Cada contêiner tem os próprios namespaces de rede e de montagem: a porta `27999` e o socket da tela `:0` de um não existem para o outro. Já `6081` e `6082` são portas **da máquina**, onde só há uma rede; duas publicações não podem usar o mesmo número.
   </details>

4. O que cada uma das três `security_opt` desliga, e qual programa precisava disso?
   <details><summary>Resposta</summary>

   `seccomp:unconfined` tira o filtro de chamadas de sistema do Docker (que recusa a criação de namespaces); `apparmor:unconfined` tira o perfil `docker-default` (que recusa `mount`), deixando o executável da Steam cair no perfil `steam` do próprio Ubuntu, que libera user namespaces; `systempaths=unconfined` descobre os caminhos mascarados de `/proc` e `/sys`. Quem precisava é o cliente da Steam, que roda num contêiner próprio (pressure-vessel/bubblewrap) e parava com "Steam now requires user namespaces to be enabled".
   </details>

5. Para que serve o tini, se o programa em .NET já sabe encerrar com `SIGTERM`?
   <details><summary>Resposta</summary>

   Para ser o PID 1. O PID 1 adota os processos órfãos e precisa recolher os zumbis; o contêiner tem muitos processos de vida curta (Steam, jogo, dois `ffmpeg` por partida). O tini faz isso e repassa os sinais ao filho, que é o script de entrada e depois o `dotnet`.
   </details>

6. Você rodou `docker compose down` e depois `docker compose up -d`. A Steam pede login de novo? E se tivesse sido `down -v`?
   <details><summary>Resposta</summary>

   Não pede: `down` apaga os contêineres, mas os volumes com nome ficam, e o login está no volume. Com `-v` os volumes também são apagados: login e jogo se perdem e a primeira configuração precisa ser refeita.
   </details>
