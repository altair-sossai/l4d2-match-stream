# Arquitetura

[← O projeto](01-o-projeto.md) · [Início](../README.md) · Próximo: [A jornada de uma transmissão →](03-jornada-de-uma-transmissao.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** quatro peças em três repositórios, espalhadas por cinco lugares (a máquina de transmissão, o contêiner, o servidor de jogo, o site e o YouTube), que se falam por HTTP, pelo protocolo do jogo, por uma porta de console e por RTMP — e cujo único contrato em comum é o SteamID64 de uma conta.

## As peças

O trabalho ficou dividido em **quatro peças**, guardadas em **três repositórios** (os plugins do site moram no repositório do site):

| # | Peça | Repositório | O que é | Linguagem |
|---|---|---|---|---|
| 1 | **L4D2 Match Stream** | `l4d2-match-stream` (este; público) | O programa (worker), a imagem Docker, o Compose, os plugins `l4d2_stream_camera` e `l4d2_stream_hud` e as pipelines (duas no GitHub: uma constrói e publica a imagem, a outra confere os plugins; e, desde 2026-12-26, uma no Azure, que repete a conferência dos plugins e que o deploy dos servidores de jogo escuta; nenhuma toca numa máquina) | C# (.NET 11), shell, SourcePawn |
| 2 | **O site** (L4D2 PlayStats Hub) | `l4d2-playstats-hub` | Guarda, para cada servidor de jogo, a "Conta de transmissão" e **como ele é transmitido** (ligado ou desligado, título, quem pode assistir, jogadores, tempos, atraso e, desde 2026-12-24, a qualidade do vídeo: tamanho, quadros por segundo e taxa de bits); guarda as **chaves do canal do YouTube**; e responde às APIs que o projeto usa: o plano de transmissão e o acesso ao YouTube (para o programa, com a chave de transmissão), o estado ao vivo do servidor, as partidas do servidor (de onde saem o placar e a descrição da live) e a lista de contas de transmissão | C# |
| 3 | **Plugins do site** | `l4d2-playstats-hub`, pasta `plugins/` | `l4d2_broadcast_accounts` (novo), `l4d2_shared_queue` 1.2.0 e `l4d2_server_redirect` 1.3.0 | SourcePawn |
| 4 | **Configuração dos servidores** (ZoneMod) | `l4d2-zone-server` | Carrega os plugins nas listas dos modos de partida; `l4d2_afk_to_spec` 1.2.0 e os ajustes em `confoglcompmod`, `l4d2_fix_team_shuffle` e `spechud` | SourcePawn, arquivos `.cfg` |

O que cada uma faz pela transmissão:

| Peça | Responsabilidade | Sem ela... |
|---|---|---|
| Programa | Decide quando transmitir, abre o jogo, captura, atrasa, envia, cria e encerra a live | Não há transmissão |
| Imagem / contêiner | Dá ao programa uma tela, um som, a placa de vídeo, a Steam e o `ffmpeg` | O programa não tem onde abrir o jogo |
| `l4d2_stream_camera` | No servidor de jogo: põe a conta em espectador e escolhe o jogador mostrado. Desde a 1.4.0 (2026-12-25, nos servidores de jogo desde a tarde desse dia), mantém a câmera atrás do jogador em terceira pessoa e esconde da conta o painel do ready-up | A conta entra no servidor e fica parada onde o jogo a puser |
| `l4d2_stream_hud` (2026-12-30) | No servidor de jogo: escreve o estado da partida no console da conta, de onde o programa tira os números da HUD | O vídeo sai só com a marca |
| Site | Diz ao programa como transmitir (o plano de transmissão), quem está no servidor e lhe entrega o acesso ao YouTube; diz aos plugins qual é a conta | O programa não começa nada: sem plano não há partida, e sem o token não há live. Os plugins não reconhecem a conta |
| `l4d2_broadcast_accounts` | Lê a conta do site e responde "este cliente é a conta de transmissão?"; dá a ela imunidade; desde a 1.2.0, a devolve aos espectadores e a desconecta quando fica sozinha no servidor | A câmera não age e a conta é tratada como um espectador comum |
| Plugins que ignoram a conta | Fila, redirecionamento, AFK, verificações e troca de times pulam a conta | A conta entra em fila, parece "alguém esperando vaga", pode ser movida ou expulsa |

## O que roda onde

```mermaid
flowchart TB
    subgraph MAQ["Máquina de transmissão (Ubuntu Server 24.04, placa NVIDIA)"]
        direction TB
        HOST["Sistema: driver NVIDIA, Docker,<br/>NVIDIA Container Toolkit, OpenSSH"]
        subgraph C1["Contêiner servidor-1"]
            W1["Programa + jogo + ffmpeg<br/>conta Steam A"]
        end
        subgraph C2["Contêiner servidor-2"]
            W2["Programa + jogo + ffmpeg<br/>conta Steam B"]
        end
        V1[("Volume servidor-1-home<br/>login da Steam + jogo")]
        V2[("Volume servidor-2-home")]
        W1 --- V1
        W2 --- V2
    end

    subgraph SJ["Servidor de jogo (outra máquina)"]
        SRCDS["srcds (L4D2) + SourceMod"]
        PL["Plugins: l4d2_broadcast_accounts,<br/>l4d2_stream_camera, fila, redirect, ..."]
        SRCDS --- PL
    end

    SITE["Site (L4D2 PlayStats Hub)<br/>configurações da transmissão,<br/>chaves do YouTube, conta de transmissão<br/>+ as APIs"]
    GOOG["Google (OAuth)"]
    YT["YouTube<br/>API + ingestão de vídeo"]
    PUB["Público"]
    ADM["Pessoa (só na 1ª configuração)<br/>navegador + túnel SSH"]

    W1 -- "HTTPS: plano de transmissão,<br/>estado ao vivo, token de acesso" --> SITE
    SITE -- "HTTPS: troca o refresh token" --> GOOG
    W1 -- "protocolo do jogo (UDP)" --> SRCDS
    PL -- "HTTPS: contas de transmissão" --> SITE
    SRCDS -- "HTTPS: quem está jogando" --> SITE
    W1 -- "HTTPS: cria e encerra a live" --> YT
    W1 -- "RTMP: vídeo com 1 min de atraso" --> YT
    YT --> PUB
    ADM -. "tela remota (porta 6081)" .-> W1
```

Cinco lugares, e o que vive em cada um:

| Lugar | O que roda | Quem cuida |
|---|---|---|
| **Máquina de transmissão** | O sistema operacional, o driver da placa, o Docker. Do projeto, nada roda direto nela: tudo roda em contêiner. Até 2026-12-25 havia uma exceção, o *runner* do deploy deste repositório, que deixou de existir ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório)) | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |
| **Contêiner** (um por servidor de jogo) | Tela virtual, som, Steam, o jogo, o programa e os dois `ffmpeg` | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **Servidor de jogo** | O servidor dedicado do L4D2 (`srcds`) com SourceMod e os plugins | [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md), [Conta de transmissão](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **Site** | A conta de transmissão e as configurações da transmissão de cada servidor, as chaves do canal do YouTube (criptografadas), as estatísticas das partidas e as APIs | [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| **YouTube** | A live e o vídeo que o público vê | [Canal do YouTube](../04-operacao/03-canal-do-youtube.md) |

> 📌 **Como uma imagem nova chega à máquina.** Não é por este repositório. Desde 2026-12-25 ele não atualiza nenhuma máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados, e o repositório público não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina. Quem busca a imagem é a própria máquina: um temporizador dela (a cada meia hora) roda um script que a configuração da própria máquina instalou, e essa configuração mora num repositório privado do dono do projeto. O script baixa a imagem e recria cada servidor que não está no ar. Desde 2026-12-31 ele não baixa mais o `deploy/docker-compose.yml` daqui: a máquina usa o Compose que a configuração dela escreve, e o deste repositório é o exemplo para outra máquina. Até esse dia, quem começava o script era um job agendado do repositório privado, num runner dele instalado na máquina, e o Compose vinha do commit gravado no rótulo `org.opencontainers.image.revision` da imagem. O conjunto rodou de ponta a ponta em 2026-12-25 e trouxe a imagem da revisão `651a247`; na noite desse dia, com uma transmissão no ar, a atualização não trocou o contêiner e deixou para uma execução seguinte. Veja [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem) e, sobre o que ainda liga a máquina a este repositório, [O que ainda depende deste repositório](../04-operacao/06-deploy-por-pipeline.md#o-que-ainda-depende-deste-repositório).

> 💡 **Analogia.** Pense numa emissora que cobre jogos em vários estádios. O **site** é a central de escalas ("tem jogo no estádio 1"). O **contêiner** é a unidade móvel estacionada, com câmera, mesa de corte e antena. A **conta de transmissão** é o cinegrafista que entra no estádio. Os **plugins** são a organização do estádio, que dá um crachá ao cinegrafista e avisa os seguranças para não o tirarem de lá. **Onde a analogia deixa de valer:** o cinegrafista não decide para onde aponta a câmera. Quem decide é o estádio (o plugin, no servidor de jogo); a unidade móvel só grava o que aparece.

## Dentro do contêiner

Um contêiner é uma pequena máquina sem monitor, sem caixa de som e sem teclado. Para o jogo abrir ali, cada uma dessas coisas precisa ser fingida por um processo. São até dez processos principais:

```mermaid
flowchart TB
    TINI["tini (PID 1)"]
    TINI --> ENT["stream-entrypoint<br/>(sobe tudo e vira o programa)"]

    subgraph BASE["Processos de base (iniciados pelo entrypoint)"]
        XVFB["Xvfb :0<br/>tela virtual 1920x1080"]
        PULSE["PulseAudio<br/>dispositivo falso: stream"]
        VNC["x11vnc + websockify/noVNC<br/>(só com VNC_PASSWORD)"]
        STEAM["Steam (steam -silent)<br/>sem VirtualGL"]
    end

    subgraph PROG["O programa e os filhos dele"]
        WORKER["dotnet L4D2MatchStream.dll<br/>(worker .NET)"]
        GAME["stream-game → hl2_linux<br/>o jogo, por baixo do VirtualGL"]
        CAP["ffmpeg nº 1: captura<br/>x11grab + pulse → h264_nvenc + aac → segmentos .ts"]
        PUBL["ffmpeg nº 2: envio<br/>stdin (mpegts) → -c copy → flv → RTMP"]
    end

    BUF[("/var/lib/match-stream/buffer<br/>fila de segmentos")]
    GPU["Placa de vídeo<br/>(desenho + NVENC)"]

    ENT --> XVFB
    ENT --> PULSE
    ENT --> VNC
    ENT --> STEAM
    ENT --> WORKER

    WORKER -- "inicia" --> GAME
    WORKER -- "TCP 27999: status, comandos, quit" --> GAME
    WORKER -- "inicia e para" --> CAP
    WORKER -- "inicia e escreve os segmentos no stdin" --> PUBL
    GAME -- "desenha na tela" --> XVFB
    GAME -- "toca o som" --> PULSE
    GAME -- "confirma a conta" --> STEAM
    GAME -. "OpenGL" .-> GPU
    XVFB -- "x11grab" --> CAP
    PULSE -- "stream.monitor" --> CAP
    CAP -. "NVENC" .-> GPU
    CAP -- "grava" --> BUF
    BUF -- "o programa lê depois do atraso" --> WORKER
    VNC -- "mostra" --> XVFB
```

Cada processo, de onde vem e para que serve:

| Processo | Quem inicia | Papel | Página |
|---|---|---|---|
| `tini` | O `ENTRYPOINT` da imagem | Primeiro processo do contêiner: repassa sinais e recolhe processos órfãos | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| `Xvfb :0` | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) | Uma tela de 1920x1080 que só existe na memória. É onde o jogo abre a janela, no canto superior esquerdo, com o tamanho escolhido no site | [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) |
| `pulseaudio` | `entrypoint.sh` | Servidor de som com um dispositivo falso chamado `stream`. O jogo "toca" nele; o `ffmpeg` grava o que foi tocado | idem |
| `x11vnc` + `websockify` | `entrypoint.sh`, **só se** `VNC_PASSWORD` estiver definida | Tela remota pelo navegador, para o login na Steam | idem |
| `steam -silent` | `entrypoint.sh`, se `STREAM_STEAM=1` | O cliente da Steam, aberto e logado. O jogo precisa dele para provar quem é a conta | [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) |
| `dotnet L4D2MatchStream.dll` | `entrypoint.sh` (com `exec`, tomando o lugar do script) | **O programa.** Decide tudo e controla os três processos abaixo | [O código](../03-codigo/README.md) |
| `hl2_linux` (via `stream-game`) | O programa (`GameClient.Start`) | O jogo. Só existe enquanto há partida | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| `ffmpeg` nº 1 (captura) | O programa (`CaptureEncoder.Start`) | Grava tela e som, codifica e corta em segmentos | [Captura](../03-codigo/04-captura.md) |
| `ffmpeg` nº 2 (envio) | O programa (`DelayedPublisher`) | Recebe os segmentos vencidos e os envia por RTMP, sem recodificar | [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |

A ordem em que tudo sobe está em [`entrypoint.sh`](../../deploy/docker/entrypoint.sh), e as últimas linhas mostram a regra "o que é opcional e o que não é":

```sh
if [ -n "${VNC_PASSWORD:-}" ]; then
    x11vnc -storepasswd "$VNC_PASSWORD" "$XDG_RUNTIME_DIR/vnc.pass" > /dev/null
    x11vnc -display "$DISPLAY" -rfbauth "$XDG_RUNTIME_DIR/vnc.pass" -rfbport 5900 -localhost -forever -shared -quiet -bg
    websockify --web /usr/share/novnc 6080 localhost:5900 > /dev/null 2>&1 &
fi

unset VNC_PASSWORD

if [ "$STREAM_STEAM" = "1" ]; then
    (
        # The program reads these names in any letter case, so Steam must lose them in any case too.
        for name in $(env | sed -n "s/^\([Ss][Tt][Rr][Ee][Aa][Mm]__[^=]*\)=.*/\1/p"); do
            unset "$name"
        done

        exec steam -silent > /dev/null 2>&1
    ) &
fi

exec dotnet /app/L4D2MatchStream.dll --SettingsFile=/etc/match-stream/appsettings.json "$@"
```

O miolo novo (de 2026-12-24) é uma regra de segurança: a senha da tela remota some do ambiente depois de usada, e a Steam nasce **sem** as variáveis `Stream__*`, que carregam os segredos do YouTube. Só o programa fica com elas. A explicação linha a linha está em [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md).

- O primeiro `if` só roda quando há senha: **sem `VNC_PASSWORD`, não existe tela remota**. O `-localhost` faz o `x11vnc` aceitar conexão só de dentro do contêiner; quem fala com o mundo é o `websockify`, na porta 6080.
- O segundo `if` sobe a Steam escondida (`-silent`). Repare que não há `vglrun` aqui: a Steam roda **sem** VirtualGL, porque o cliente novo morre com ele (a tela fica preta). Só o jogo usa a placa.
- O `exec` troca o script pelo programa. A partir daí, quem está "no comando" do contêiner é o worker .NET.

> ⚠️ **Atenção.** Enquanto não há partida, o contêiner tem a Steam aberta e o programa perguntando ao site, e mais nada: sem jogo e sem `ffmpeg`. O jogo e a captura só existem entre o começo de uma partida e o fim dela.

> 🧪 **Experimente.** Dá para ver essa lista de processos sem placa NVIDIA, sem Steam e sem o jogo, com a montagem de teste do repositório (um substituto no lugar de cada um; detalhes no [roteiro prático da jornada](03-jornada-de-uma-transmissao.md#roteiro-prático-a-jornada-sem-jogo-sem-site-e-sem-youtube)):
>
> ```bash
> cd tests/container
> docker compose up --build        # terminal 1
> docker compose top stream        # terminal 2, um minuto e meio depois
> ```
>
> Pela configuração dessa montagem, a lista deve trazer `tini`, `Xvfb`, `pulseaudio`, `dotnet`, o substituto do jogo (`python3` e `glxgears`) e **dois** `ffmpeg`. Não há `steam` nem `x11vnc`: ali `STREAM_STEAM` é `0` e não há `VNC_PASSWORD`. Antes de um minuto, só há **um** `ffmpeg`: o do envio só nasce quando o primeiro segmento vence.

## Quem fala com quem

| # | De | Para | Protocolo | O que trafega | No código |
|---|---|---|---|---|---|
| 0 | Programa | Site | HTTP(S), `GET /api/broadcast/settings`, com a **chave de transmissão** no cabeçalho `Authorization`. Ao iniciar e a cada 1 min (`SettingsInterval`); a cada 10 s enquanto o site não respondeu nenhuma vez | O **plano de transmissão**: o identificador público do servidor, ligada ou desligada, título, privacidade, jogadores, segundos para começar e para terminar, atraso e o vídeo (largura, altura, quadros por segundo, taxa de bits) | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (`PlanAsync`) |
| 1 | Programa | Site | HTTP(S), `GET /api/v1/servers/{publicId}` a cada 10 s, sem chave (é a API pública). O `publicId` é o que veio no plano | Estado ao vivo: servidor, sobreviventes, infectados, espectadores. Desde 2026-12-24 **não traz mais o atraso**. Desde 2026-12-25 o programa lê dele também o modo de partida do servidor (`configuration`, por exemplo "ZoneMod ..."): vazio, não há partida | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (`LiveAsync`) |
| 1b | Programa | Site | HTTP(S), `GET /api/v1/matches?server={publicId}` a cada 1 min durante a transmissão, e `GET /api/v1/matches/{id}` quando um mapa termina | As partidas do servidor: campanha, placar, times, jogadores e prêmios | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs), [`BroadcastJournal.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastJournal.cs) |
| 2 | Programa | Jogo | **TCP local**, porta 27999, texto puro (a porta de console, `-netconport`) | `status`, `getpos` e `name`, os comandos de limpeza da tela, `connect`, `quit` | [`GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) |
| 3 | Jogo | Servidor de jogo | O protocolo de rede do jogo, sobre **UDP**, no endereço que o site informou | A partida: posições, eventos, chat, som | (é o próprio jogo) |
| 4 | Jogo | Steam (no mesmo contêiner) | Comunicação local entre processos | A identidade da conta | [`game.sh`](../../deploy/docker/game.sh) (`-steam`, `SteamAppId=550`) |
| 5 | Jogo | `Xvfb` | X11, por um soquete local (`/tmp/.X11-unix/X0`) | A janela do jogo | `DISPLAY=:0` no [`Dockerfile`](../../Dockerfile) |
| 6 | Jogo | PulseAudio | Soquete local | O som do jogo, no dispositivo `stream` | `entrypoint.sh` |
| 7 | `ffmpeg` nº 1 | `Xvfb` e PulseAudio | `x11grab` e `pulse` (entradas do `ffmpeg`) | O retângulo da janela do jogo, 30 ou 60 vezes por segundo (o tamanho e o ritmo vêm do site), e o som de `stream.monitor` | [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) |
| 8 | `ffmpeg` nº 1 | Disco | Arquivos MPEG-TS | Um `.ts` a cada 2 s | [`CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) |
| 9 | Programa | `ffmpeg` nº 2 | *Pipe* na entrada padrão (stdin) | Os bytes de cada segmento vencido | [`DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) |
| 10 | `ffmpeg` nº 2 | YouTube (ou outro servidor RTMP) | **RTMP** (ou RTMPS, com criptografia), sobre TCP | O vídeo, em formato FLV | idem |
| 11a | Programa | Site | HTTP(S), `POST /api/broadcast/youtube-token`, com a chave de transmissão. Antes de criar, de renomear e de encerrar cada live | Um **token de acesso** ao canal, que dura cerca de uma hora. `401` se a chave não vale, `409` se o site não tem as chaves do YouTube, `502` se o Google recusou | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (`YouTubeTokenAsync`) |
| 11b | Site | Google | HTTPS (`oauth2.googleapis.com`) | A troca do *refresh token* pelo token de acesso. O *refresh token* e o *client secret* **não saem do site** | `YouTubeTokenClient.cs` (repositório do site) |
| 11c | Programa | YouTube | HTTPS (YouTube Data API v3), com o token de acesso | Procura ou criação da chave de stream, criação da live, ligação, mudança de título e descrição, encerramento | [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) |
| 11d | Programa | YouTube | HTTPS (YouTube Data API v3), `GET liveBroadcasts?part=id,snippet,status&id=<transmissão>`, com o token de acesso. No máximo uma vez a cada 20 s (`OnAirReportInterval`; durante a partida, a cada 30 s), e **só até** o YouTube responder que a live está no ar. Desde a noite de 2026-12-25 | O estado da live (`lifeCycleStatus`): o programa espera por `live`. Desde 2026-12-29, também a hora em que o vídeo começou (`actualStartTime`) | [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) (`LiveStatusAsync`), [`BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs) |
| 11e | Programa | Site | HTTP(S), `PUT /api/broadcast/on-air`, com a chave de transmissão, enquanto a live está no ar (a cada 30 s durante a partida e a cada 20 s enquanto a fila esvazia); e `DELETE /api/broadcast/on-air`, uma vez, quando ela termina. Idem: desde a noite de 2026-12-25 | O identificador do vídeo no YouTube (`{"videoId":"..."}`), para o site mostrar o vídeo na página ao vivo do servidor, e desde 2026-12-29 em que segundo do vídeo está o que foi capturado num certo horário, para os clipes. O site responde `204` e esquece o vídeo se passar 90 s sem ouvir falar dele | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (`OnAirAsync`, `OffAirAsync`), [`BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs) |
| 11f | Programa | YouTube | HTTPS (YouTube Data API v3), com o token de acesso: `GET videos?part=id,status&id=<transmissão>` e `PUT videos?part=id,status`. A partir da primeira resposta de que a transmissão está no ar, a cada anúncio, **no máximo cinco vezes**, até o YouTube aceitar. Idem: desde a noite de 2026-12-25 | O pedido para o vídeo poder tocar em outros sites (`embeddable`), com a privacidade, a licença e as estatísticas públicas que o vídeo tem, lidas na primeira chamada. Uma recusa é só um aviso no log | [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) (`AllowOnOtherSitesAsync`), [`BroadcastAnnouncer.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastAnnouncer.cs) |
| 12 | `l4d2_broadcast_accounts` | Site | HTTPS, `GET /api/broadcast-accounts`, com o token do servidor de jogo | `{"accounts":[...]}`: os SteamID64 das contas de transmissão daquele servidor | `l4d2_broadcast_accounts.sp` (repositório do site) |
| 13 | `l4d2_stream_camera` e os outros plugins | `l4d2_broadcast_accounts` | Chamada de **native** (função entre plugins, dentro do mesmo servidor) | `L4D2Broadcast_IsBroadcastAccount(client)` → verdadeiro ou falso | [`l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) |
| 14 | Pessoa | Tela remota | Navegador → túnel SSH → porta 6081 da máquina → 6080 do contêiner | A tela do contêiner, para o login na Steam | `entrypoint.sh`, [`docker-compose.yml`](../../deploy/docker-compose.yml) |

Três observações sobre essa tabela:

**O programa nunca fala com o servidor de jogo.** Ele sabe da partida pelo site (linhas 0 e 1) e "entra" no servidor só por intermédio do jogo (linhas 2 e 3). Também nunca fala com os plugins.

**O programa nunca fala com o Google para pedir acesso.** Até 2026-12-24 ele trocava o *refresh token* direto no Google. Agora pede um token de acesso ao site (linha 11a), e é o site que fala com o Google (linha 11b). Só as chamadas à API do YouTube, já com o token, saem da máquina (linha 11c).

**O programa passa a contar uma coisa ao site, em vez de só perguntar** (linhas 11d a 11f; noite de 2026-12-25). Depois de o YouTube responder que a live está no ar, o programa pede a ele que o vídeo possa tocar em outros sites (a cada anúncio, no máximo cinco vezes, até o YouTube aceitar), diz ao site qual é o vídeo e repete o aviso enquanto ela durar. É o que deixa o site mostrar o vídeo na página ao vivo do servidor. Publicado e visto em produção nessa mesma noite, com transmissões públicas de verdade ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25) · [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)).

**Os plugins nunca falam com o programa.** A câmera é decidida inteira no servidor de jogo. O programa nem sabe quem está sendo mostrado: ele grava a tela, seja o que for.

**O único contrato entre os dois lados é um SteamID64.** O site guarda, para cada servidor de jogo, o SteamID64 da conta de transmissão. O plugin lê esse número e passa a reconhecer a conta quando ela conecta. Do outro lado, o programa não tem esse número em lugar nenhum: a conta dele é simplesmente **a que está logada na Steam daquele volume**.

> ⚠️ **Atenção.** Daí sai uma consequência prática. Se a conta logada no volume do contêiner não for a mesma cadastrada no site para aquele servidor, nada dá erro: o jogo abre, entra no servidor e a live vai ao ar. Mas, para os plugins, quem entrou é um espectador qualquer: a câmera não é dirigida, a conta entra na fila e não tem imunidade. A conferência é manual, na [Primeira configuração](../04-operacao/02-primeira-configuracao.md).

### A mesma coisa, em sequência

```mermaid
sequenceDiagram
    participant P as Programa
    participant S as Site
    participant J as Jogo (no contêiner)
    participant G as Servidor de jogo + plugins
    participant Y as YouTube

    G->>S: quem está jogando (periodicamente)
    G->>S: GET /api/broadcast-accounts
    S-->>G: lista com o SteamID64 da conta
    loop ao iniciar e a cada 1 min
        P->>S: GET /api/broadcast/settings (chave de transmissão)
        S-->>P: plano de transmissão
    end
    loop a cada 10 s
        P->>S: GET /api/v1/servers/{publicId}
        S-->>P: servidor, sobreviventes, infectados
    end
    P->>J: inicia com +connect e o endereço
    J->>G: conecta (UDP)
    G->>J: espectador + jogador a observar
    P->>J: status + getpos + name (TCP 27999)
    J-->>P: hostname e uma posição real (o mapa carregou)
    P->>S: POST /api/broadcast/youtube-token (chave de transmissão)
    Note over S: o site troca o refresh token no Google
    S-->>P: token de acesso (cerca de 1 hora)
    P->>Y: cria a live, com título e descrição (HTTPS, com o token)
    Y-->>P: endereço de envio
    Note over P: captura, fila de 1 min
    P->>Y: vídeo atrasado (RTMP)
    loop desde 2026-12-25, a cada 20 s, até a resposta ser live
        P->>Y: a live já está no ar? (HTTPS, com o token)
        Y-->>P: o estado da live
    end
    P->>Y: desde 2026-12-25, até o YouTube aceitar: o vídeo pode tocar em outros sites (HTTPS)
    loop desde 2026-12-25, enquanto a live está no ar
        P->>S: PUT /api/broadcast/on-air (chave de transmissão, id do vídeo)
    end
    loop a cada 1 min
        P->>S: GET /api/v1/matches?server={publicId}
        S-->>P: partidas, placar, times
    end
    P->>Y: título e descrição novos, tão atrasados quanto o vídeo (HTTPS)
    P->>J: quit
    P->>S: DELETE /api/broadcast/on-air (desde 2026-12-25)
    P->>Y: encerra a live (HTTPS)
```

O pedido do token (`POST /api/broadcast/youtube-token`) aparece uma vez no desenho, mas se repete: o programa pede um token novo ao site **antes de cada** criação, mudança de título e encerramento (e, desde a noite de 2026-12-25, antes de cada pergunta "a live já está no ar?" e do pedido de incorporação).

Essa sequência inteira foi vista de verdade, em produção e com o YouTube real, na manhã de 2026-12-25: da detecção ao encerramento da live. Os passos marcados "desde 2026-12-25" (a pergunta ao YouTube, o pedido de incorporação e os dois avisos ao site) são da noite desse dia e foram vistos em produção nessa mesma noite, com transmissões públicas de verdade ([o teste de produção da noite](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). O passo a passo com os horários está em [A jornada de uma transmissão](03-jornada-de-uma-transmissao.md), e o relato, em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

## Dentro do programa

O programa é um **worker**: um processo sem tela e sem API, que roda um laço para sempre. As classes e quem depende de quem:

```mermaid
flowchart TB
    SW["StreamWorker<br/>BackgroundService: 1 passo por segundo"]
    SD["StreamDirector<br/>máquina de estados da sessão"]
    HC["HubClient<br/>pergunta ao site"]
    MD["MatchDetector<br/>há partida? (histerese)"]
    GC["GameClient<br/>abre, consulta e fecha o jogo"]
    CE["CaptureEncoder<br/>ffmpeg nº 1"]
    DP["DelayedPublisher<br/>ffmpeg nº 2"]
    SQ["SegmentQueue<br/>a regra do atraso"]
    SDIR["SegmentDirectory<br/>a pasta dos segmentos"]
    BS["IBroadcastService"]
    YB["YouTubeBroadcastService"]
    RB["RtmpBroadcastService"]
    BJ["BroadcastJournal<br/>quando o título e a descrição mudam"]
    BW["BroadcastWriter<br/>o que o título e a descrição dizem"]
    BA["BroadcastAnnouncer<br/>diz ao site qual vídeo está no ar"]

    SW --> SD
    SD --> HC
    SD --> MD
    SD --> GC
    SD --> CE
    SD --> DP
    SD --> BS
    SD --> BJ
    SD --> BA
    BJ --> HC
    BJ --> BS
    BJ --> BW
    BA --> HC
    BA --> BS
    CE --> SDIR
    DP --> SDIR
    DP --> SQ
    BS -. "Kind = YouTube" .-> YB
    BS -. "Kind = Rtmp" .-> RB
    YB -- "pede o token de acesso" --> HC
```

- **Só o `StreamDirector` conhece o todo.** Cada uma das outras classes faz uma coisa e não sabe das demais. Isso é o que permite testar o diretor com substitutos (*fakes*) de todas elas: 71 dos 359 testes são dele (medidos em 2027-01-01; eram 68 de 350 em 2026-12-31 e 59 de 204 no código da `main` no fim da noite de 2026-12-25).
- **O `HubClient` é a porta única para o site.** O diretor lê por ele o plano de transmissão e o estado ao vivo; o `BroadcastJournal`, as partidas; e o `YouTubeBroadcastService`, o token de acesso ao canal. Desde a noite de 2026-12-25, o `BroadcastAnnouncer` avisa por ele qual vídeo está no ar.
- **O `MatchDetector` não tem mais configuração própria.** Os jogadores e os tempos chegam a cada observação, dentro do plano de transmissão. Desde 2026-12-25 ele também exige que o estado ao vivo traga o modo de partida do servidor (`live.Server.Configuration`): um servidor que ainda é o jogo puro não conta como partida. A mudança tem teste unitário, foi publicada no mesmo dia (pull request #8) e foi vista num teste de produção com um jogador: com o servidor ainda no jogo comum, o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)).
- **O `BroadcastJournal` usa outras duas peças.** Ele lê as partidas pelo `HubClient` e escreve pelo `IBroadcastService`, mas só quando o diretor o chama. Veja [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).
- **O `BroadcastAnnouncer` usa as mesmas duas** (noite de 2026-12-25). Ele pergunta ao `IBroadcastService` se o YouTube já toca a transmissão; da primeira resposta "sim" em diante, pede ao mesmo serviço que o vídeo possa tocar em outros sites (até ele aceitar, no máximo cinco vezes) e diz ao site pelo `HubClient` qual vídeo está no ar; no fim, diz que ela saiu do ar. Também só age quando o diretor o chama. Veja [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar).
- **`IBroadcastService` tem duas implementações**, escolhidas em [`Program.cs`](../../src/L4D2MatchStream/Program.cs) por `Stream:Broadcast:Kind`. `Rtmp` devolve um endereço fixo e foi a usada nos testes; `YouTube` cria a live pela API e **funcionou contra o serviço real em 2026-12-25**, na primeira live de verdade: criar, ligar à chave de stream, entrar no ar, mudar o título e encerrar. Na noite de 2026-12-24, em produção, o YouTube tinha recusado a criação, com as lives do canal ainda bloqueadas. Continua **não testado** o YouTube recusando ou deixando de responder no meio de uma live.
- **O relógio é injetado** (`TimeProvider`). Nenhuma classe chama `DateTime.Now`; nos testes, o tempo avança por comando.

A leitura guiada está em [O código, parte por parte](../03-codigo/README.md) e a máquina de estados em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md).

### De onde vem a configuração

```mermaid
flowchart LR
    A["Padrões no código<br/>Settings/*.cs"] --> B["/etc/match-stream/appsettings.json<br/>(da imagem: jogo e captura)"]
    B --> C["Variáveis de ambiente<br/>Stream__... (o .env do servidor)"]
    C --> D["StreamSettings<br/>em memória"]
    E["Site: aba Transmissão<br/>do servidor de jogo"] -- "GET api/broadcast/settings<br/>a cada 1 min" --> F["BroadcastPlan<br/>em memória"]
```

São **dois caminhos**, desde 2026-12-24. O de cima é a configuração **do programa** (como abrir o jogo, como capturar, onde está o site, qual chave usar): é lida uma vez, ao iniciar. O de baixo é a configuração **da transmissão** (ligada ou desligada, jogadores, tempos, atraso, título, privacidade): mora no site, e o programa a relê a cada minuto, sem reiniciar.

Sobre o caminho de cima:

Cada camada sobrescreve a anterior. O trecho de [`Program.cs`](../../src/L4D2MatchStream/Program.cs) que faz isso:

```csharp
var settingsFile = builder.Configuration[AppConsts.SettingsFileKey];

if (settingsFile is not null)
{
    builder.Configuration.AddJsonFile(settingsFile, false);
    builder.Configuration.AddEnvironmentVariables();
}
```

- `SettingsFileKey` é `"SettingsFile"`: o valor vem do argumento `--SettingsFile=...` que o `entrypoint.sh` passa.
- `AddJsonFile(settingsFile, false)`: o `false` torna o arquivo obrigatório. Se ele não existir, o programa não sobe.
- `AddEnvironmentVariables()` vem **depois** do arquivo de propósito: na configuração do .NET, a última fonte adicionada ganha. Assim, o `.env` de cada servidor vence o arquivo da imagem.

Na prática, cada coisa tem a sua casa:

| Onde | O que traz | Muda como |
|---|---|---|
| **Imagem** (`appsettings.json`) | O que é igual para todos: como abrir o jogo, como capturar | Com uma imagem nova |
| **`.env`** do servidor | O mínimo de cada contêiner: `TZ`, `VNC_PASSWORD`, `Stream__Hub__Url`, `Stream__Hub__Key` (a chave de transmissão, que diz ao site **qual** servidor de jogo é) e `Stream__Broadcast__Kind` | Editando o arquivo e recriando o contêiner |
| **Site**, aba **Transmissão** do servidor de jogo | Como o servidor é transmitido: ligar e desligar, título, quem pode assistir, jogadores, segundos para começar e para terminar, atraso, conta de transmissão | Num formulário; o programa lê em até um minuto |
| **Site**, **Administração > Configurações > Transmissões** | As chaves do canal do YouTube: *client ID*, *client secret* e *refresh token* | Num formulário; valem para todos os servidores |

Veja [Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md) e [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md).

## Portas

| Porta | Onde | Protocolo | Quem escuta | Quem conecta | Sai do contêiner? |
|---|---|---|---|---|---|
| **6080** | Contêiner | HTTP + WebSocket | `websockify` (noVNC) | O navegador da pessoa, por túnel SSH | Sim, mas **só em `127.0.0.1`** da máquina: `6081` (servidor-1) e `6082` (servidor-2). E só existe com `VNC_PASSWORD` |
| 5900 | Contêiner | VNC | `x11vnc` (`-localhost`) | `websockify` | Não |
| **27999** | Contêiner | TCP, texto puro | O jogo (`-netconport`) | O programa, em `127.0.0.1` | Não (o Compose não a publica) |
| A do servidor de jogo | Servidor de jogo | UDP | `srcds` | O jogo | É uma conexão de saída; a porta vem no `address` que o site devolve. O jogo fala de uma porta só dele: `27667` no servidor-1 e `27668` no servidor-2 (`+clientport`) |
| 443 | Site | HTTPS | O site | O programa; os plugins | Saída |
| 443 | Google | HTTPS | `www.googleapis.com` (a API do YouTube) | O programa | Saída. O `oauth2.googleapis.com` quem chama agora é o site |
| A do endereço de envio | YouTube | RTMP ou RTMPS, sobre TCP | A ingestão do YouTube | O `ffmpeg` nº 2 | Saída; o endereço completo vem da API |
| 22 | Máquina | SSH | OpenSSH | A pessoa (administração e túnel) | — |
| 1936 → 1935 | Só no teste de [`tests/container`](../../tests/container/docker-compose.yml) | RTMP | `mediamtx` | `ffplay`, para assistir | Só no computador de desenvolvimento |

O Compose publica **uma única porta por contêiner**, e presa ao endereço local:

```yaml
services:
  servidor-1:
    <<: *stream
    env_file:
      - servidor-1.env
      - path: servidor-1.settings.env
        required: false
    ports:
      - "127.0.0.1:6081:6080"
    volumes:
      - servidor-1-home:/home/stream
    networks:
      - servidor-1
```

- `<<: *stream` copia o bloco comum (imagem, `runtime: nvidia`, os dispositivos da placa, `shm_size`, `security_opt`).
- `env_file` é o arquivo de configuração daquele servidor, com um segredo: a chave de transmissão (e a senha da tela remota, enquanto existir). Fica fora do git (`deploy/*.env` no `.gitignore`).
- `"127.0.0.1:6081:6080"`: a porta 6080 do contêiner aparece como 6081 na máquina, **só para quem está na própria máquina**. De outro computador da rede, ela não responde. Por isso o acesso é por túnel SSH.
- `servidor-1-home:/home/stream` é o volume com o login da Steam e o jogo.
- `networks: - servidor-1` põe o contêiner numa rede **só dele** (o `servidor-2` tem a `servidor-2`). Sem isso o Compose ligava os dois à mesma rede, e de dentro de um dava para alcançar a porta 6080 do outro. É de 2026-12-24, da revisão de organização, publicada na noite desse dia (pull request #6): o deploy que este repositório tinha na época levou o arquivo à máquina, e foi a primeira vez em que as redes novas foram usadas lá. Que um contêiner deixou de alcançar o outro não foi experimentado ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#uma-rede-por-servidor)).

## Arquivos e pastas

### No contêiner

| Caminho | O que é | Sobrevive a recriar o contêiner? |
|---|---|---|
| `/app/L4D2MatchStream.dll` | O programa | Vem da imagem |
| `/etc/match-stream/appsettings.json` | Configuração da imagem: argumentos do jogo, do `ffmpeg` e a pasta de buffer | Vem da imagem |
| `/usr/local/bin/stream-entrypoint` | O [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) | Vem da imagem |
| `/usr/local/bin/stream-game` | O [`game.sh`](../../deploy/docker/game.sh), que abre o jogo | Vem da imagem |
| `/home/stream` | **Volume.** A Steam, o login e o jogo | **Sim** |
| `/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2` | O jogo (`hl2.sh`, `hl2_linux`, `left4dead2/addons`). Desde 2026-12-25, o programa instala em `left4dead2/addons` os addons da lista, como `workshop_<número>.vpk`, e as fontes em `/home/stream/.fonts` ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)) | Sim (está no volume) |
| `/home/stream/.steam/debian-installation/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh` | O Steam Linux Runtime 1.0, as bibliotecas antigas de que o jogo precisa | Sim |
| `/var/lib/match-stream/buffer` | **A fila de segmentos**: arquivos como `0001-000000.ts`, `0001-000001.ts`... | Não. E é limpa a cada transmissão nova |
| `/tmp/runtime-stream/game.log` | A saída do jogo | Não |
| `/tmp/runtime-stream/vnc.pass` | A senha da tela remota, no formato do `x11vnc` | Não |
| `/tmp/.X11-unix/X0` | O soquete da tela virtual `:0` | Não |

> ⚠️ **Atenção.** A pasta de buffer **não está no volume**. Ela é temporária por natureza: guarda só o último minuto, e `DelayedPublisher.Start` a esvazia no começo de cada transmissão.

### Na máquina de transmissão

| Caminho | O que é |
|---|---|
| `deploy/docker-compose.yml` | Um serviço por servidor de jogo. Na máquina, fica na pasta da instalação (`~/l4d2-match-stream`). É o exemplo para outra máquina: desde 2026-12-31 a máquina do projeto usa um Compose próprio, escrito pela configuração dela, e uma mudança neste arquivo tem de ser copiada à mão para lá ([O que ainda depende deste repositório](../04-operacao/06-deploy-por-pipeline.md#o-que-ainda-depende-deste-repositório)) |
| `deploy/servidor-1.env`, `servidor-2.env` | O endereço do site e a **chave de transmissão** de cada servidor (copiados de [`server.env.example`](../../deploy/server.env.example)). Fora do git. As chaves do YouTube não ficam mais aqui |
| `deploy/servidor-1.settings.env`, `servidor-2.settings.env` (2026-12-25) | O que não é segredo: os addons, as fontes e os comandos da HUD de cada servidor (copiados de [`server.settings.env.example`](../../deploy/server.settings.env.example)). Podem não existir. Fora do git neste repositório; quem roda os contêineres pode manter esse arquivo sob controle de versão, num repositório privado |
| `/etc/nvidia-container-runtime/config.toml` | Onde fica `mode = "legacy"`, sem o qual o contêiner não recebe as bibliotecas de 32 bits do driver |
| Volumes `servidor-1-home`, `servidor-2-home` | Guardados pelo Docker |

### No servidor de jogo

| Caminho (a partir de `left4dead2/`) | O que é |
|---|---|
| `addons/sourcemod/plugins/l4d2_stream_camera.smx` | O plugin da câmera, compilado |
| `addons/sourcemod/plugins/l4d2_stream_hud.smx` | O plugin que escreve o estado da partida no console da conta, para a HUD da transmissão, compilado |
| `addons/sourcemod/plugins/optional/l4d2_broadcast_accounts.smx` | O plugin que conhece a conta |
| `cfg/stream_camera.cfg` | As ConVars (variáveis de console) da câmera, com os padrões comentados. São doze desde a versão 1.5.0 do plugin (eram dez na 1.4.0) ([as ConVars](../03-codigo/09-plugin-stream-camera.md#as-convars)) |
| `addons/sourcemod/data/l4d2_broadcast_accounts_<porta>.txt` | Cópia da lista de contas, para quando o site não responde |
| `cfg/cfgogl/<modo>/shared_plugins.cfg` | A lista de plugins de cada modo de partida. **Os três plugins precisam estar nela**: um modo de partida descarrega todo plugin que não está na lista |

## Fronteiras: o que cada peça sabe

| Peça | Sabe | Não sabe |
|---|---|---|
| **Programa** | A chave de transmissão e, pelo plano que o site devolve, o identificador público do servidor e como transmiti-lo; um token de acesso ao canal de cada vez; quantos humanos há nos times e se o servidor já carregou um modo de partida; se o jogo está aberto, conectado e com o mapa carregado; quais segmentos existem; o placar das partidas que o site já publicou | O *refresh token* e o *client secret* do canal; qual é a conta Steam; quem está sendo mostrado; se a partida é de campeonato; o que os plugins fazem |
| **Jogo** | O servidor a que está conectado; o que desenhar | Que está sendo gravado; que existe um atraso |
| **`ffmpeg` nº 1** | A tela `:0` e o som `stream.monitor` | Que existe um jogo: ele grava a tela, com o que estiver nela |
| **`ffmpeg` nº 2** | Um fluxo de bytes MPEG-TS e um endereço | Que os bytes estão atrasados |
| **Site** | Quem está em cada servidor; qual é a conta de transmissão e como cada um é transmitido; as chaves do canal do YouTube; o placar de cada partida | Se há uma transmissão no ar (ele entrega o plano e os tokens, mas não acompanha o que o programa faz com eles) |
| **`l4d2_broadcast_accounts`** | Os SteamID64 das contas do **seu** servidor | Se a conta está transmitindo |
| **`l4d2_stream_camera`** | Qual cliente é a conta; quem está vivo em cada time; desde a 1.4.0, para onde o jogador assistido olha e se o ready-up está ligado | Se alguém está gravando; qual é o atraso |
| **YouTube** | Uma live com um título, uma descrição e um vídeo chegando | Que o vídeo é de um minuto atrás |

Essa separação tem um efeito bom e um ruim. O bom: cada peça pode ser testada e trocada sozinha (o programa foi testado com um jogo de mentira; o plugin, sem programa nenhum). O ruim: **nenhuma peça enxerga o todo**, então nenhuma percebe quando o conjunto falha de um jeito que cada parte, isolada, acha normal. O caso da conta errada, acima, é o exemplo.

## Confusões comuns

| Par | A diferença |
|---|---|
| **Máquina** × **contêiner** | A máquina é o computador com Ubuntu. O contêiner é um ambiente isolado dentro dela. O projeto roda no contêiner; na máquina ficam só o driver e o Docker. O runner do deploy, que também ficava nela, saiu deste repositório em 2026-12-25 |
| **Imagem** × **volume** | A imagem é igual para todos e não guarda nada. O volume é de cada contêiner e guarda o que não pode se perder: o login da Steam e o jogo |
| **`Xvfb`** × **VNC** | `Xvfb` **é** a tela (sempre ligada). VNC é uma **janela para ver** essa tela de fora (ligada só durante a configuração) |
| **Cliente da Steam** × **jogo** | A Steam é o programa que guarda o login e baixa o jogo; roda sem a placa. O jogo é outro processo (`hl2_linux`), aberto direto, e usa a placa |
| **`ffmpeg` nº 1** × **`ffmpeg` nº 2** | O primeiro grava e **codifica** (pesado, usa a placa). O segundo só **reempacota e envia** (leve, `-c copy`). Entre os dois fica a fila |
| **Porta de console (27999)** × **porta do servidor de jogo** | A primeira é TCP, local, e serve para o programa mandar comandos ao jogo. A segunda é UDP, na internet, e é por onde o jogo joga |
| **`/api/v1/servers/{publicId}`** × **`/api/broadcast-accounts`** × **`/api/broadcast/settings`** | A primeira é pública e é o programa que chama (há partida?). A segunda exige a chave do **servidor de jogo** e é o plugin que chama (qual é a conta?). A terceira exige a **chave de transmissão** e é o programa que chama (como transmitir?) |
| **Chave do servidor de jogo** × **chave de transmissão** | As duas são do site e do mesmo servidor de jogo, com o mesmo formato. A primeira é do `srcds` e dos plugins (aba **Chave**). A segunda é do programa que transmite (aba **Chave de transmissão**). Uma não serve no lugar da outra |
| **Chave de transmissão** × **chave de stream** | A de transmissão é do site e vai no `.env`. A de stream é do YouTube (para onde o vídeo é enviado) e o programa a recebe da API; o nome dela no canal é o identificador público do servidor |
| **`servidor-1` no Compose** × **identificador público do servidor** | O primeiro é o nome do serviço no Docker. O segundo é o identificador do servidor de jogo no site: é a primeira metade da chave de transmissão (`<id público>:<segredo>`) e volta no plano. Podem ser iguais, mas são coisas diferentes |

## ✅ Autoavaliação

1. Quantos processos `ffmpeg` existem durante uma transmissão, e o que cada um faz?
   <details><summary>Resposta</summary>Dois. O primeiro captura tela (<code>x11grab</code>) e som (<code>pulse</code>), codifica (<code>h264_nvenc</code> + <code>aac</code>) e corta em segmentos <code>.ts</code>. O segundo recebe pelo stdin os segmentos que já cumpriram o atraso e os envia por RTMP com <code>-c copy</code>, sem recodificar.</details>
2. Como o programa sabe que o jogo entrou no servidor?
   <details><summary>Resposta</summary>Ele conecta na porta de console do jogo (TCP 27999, em <code>127.0.0.1</code>), manda <code>status</code>, <code>getpos</code> e <code>name</code>, e procura <code>hostname:</code>, a própria conta ativa na lista de jogadores e uma posição de verdade na resposta. Só o <code>hostname:</code> quer dizer "no servidor, ainda carregando"; com a conta ativa e a posição <strong>mudando</strong> de uma verificação para a outra, "dentro do mapa, desenhando" (a espera pela mudança é da noite de 2026-12-25). É <code>GameClient.StateAsync</code>.</details>
3. O programa fala com o servidor de jogo? E com os plugins?
   <details><summary>Resposta</summary>Não, com nenhum dos dois. Ele pergunta ao site se há partida e entra no servidor por intermédio do jogo. A câmera é decidida inteira pelo plugin, no servidor de jogo.</details>
4. Onde está escrito, na configuração do programa, o SteamID da conta de transmissão?
   <details><summary>Resposta</summary>Em lugar nenhum. A conta do programa é a que está logada na Steam do volume. O SteamID64 fica no site (campo "Conta de transmissão") e é lido pelo plugin <code>l4d2_broadcast_accounts</code>. Se as duas não forem a mesma conta, a live vai ao ar, mas os plugins não reconhecem o espectador.</details>
5. Por que a porta da tela remota é publicada como <code>127.0.0.1:6081:6080</code> e não <code>6081:6080</code>?
   <details><summary>Resposta</summary>Para ela responder só na própria máquina. Quem está em outro computador precisa de um túnel SSH, ou seja, precisa ter acesso por SSH. E a porta só existe enquanto <code>VNC_PASSWORD</code> está definida.</details>
6. O contêiner é recriado. O que se perde e o que fica?
   <details><summary>Resposta</summary>Fica o volume <code>/home/stream</code>: a Steam, o login e o jogo. Perde-se o que não está no volume: a fila de segmentos em <code>/var/lib/match-stream/buffer</code>, o <code>game.log</code> e a senha do VNC em <code>/tmp/runtime-stream</code>.</details>
7. Uma variável <code>Stream__Hub__PollInterval=00:00:05</code> no <code>.env</code> vence o valor do arquivo JSON da imagem. Por quê?
   <details><summary>Resposta</summary>Porque <code>Program.cs</code> chama <code>AddEnvironmentVariables()</code> depois de <code>AddJsonFile(...)</code>, e na configuração do .NET a última fonte adicionada ganha.</details>
8. Quero que o servidor só transmita com 8 jogadores. Onde mudo, e preciso reiniciar o contêiner?
   <details><summary>Resposta</summary>No site, na aba Transmissão do servidor de jogo ("Jogadores necessários para transmitir"). Não precisa reiniciar: o programa relê o plano de transmissão a cada minuto. Até 2026-12-24 isso era uma variável do <code>.env</code> (<code>Stream__Match__MinimumPlayers</code>) e pedia recriar o contêiner. O "freio" da fase de preparação também mudou de lugar: é a transmissão desligada no site.</details>
9. Quais pedidos o programa faz ao site com a chave de transmissão, e qual faz sem chave?
   <details><summary>Resposta</summary>Com a chave: <code>GET /api/broadcast/settings</code> (o plano) e <code>POST /api/broadcast/youtube-token</code> (o token de acesso ao canal). Desde a noite de 2026-12-25, também <code>PUT</code> e <code>DELETE /api/broadcast/on-air</code> (qual vídeo está no ar, e que a transmissão acabou). Sem chave, pela API pública: o estado ao vivo do servidor e as partidas.</details>

📚 [Docker Compose: referência do arquivo](https://docs.docker.com/reference/compose-file/) · [Configuração no .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/configuration) · [Worker Services no .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/workers) · [Xvfb (manual)](https://www.x.org/releases/current/doc/man/man1/Xvfb.1.xhtml)
