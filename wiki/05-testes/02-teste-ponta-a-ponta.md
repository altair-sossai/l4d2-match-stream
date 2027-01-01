# Teste ponta a ponta

[← O que foi testado](01-o-que-foi-testado.md) · [Início](../README.md) · Próximo: [Pontos de atenção →](../06-pontos-de-atencao.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** em 2026-12-23, na máquina real, o contêiner abriu o jogo de verdade, entrou num servidor de teste em ZoneMod, capturou tela e som, e entregou o vídeo a um servidor RTMP local **63 segundos depois**; esta página é o roteiro para repetir o teste e conferir cada resultado. Em 2026-12-24 houve uma [segunda rodada](#segunda-rodada-2026-12-24), para o que mudou no programa naquele dia.

Este é o teste em que quase tudo é de verdade: a imagem, a Steam, o jogo, a placa de vídeo, a captura, o atraso, o plugin da câmera. Só duas peças são substitutas, as mesmas do [teste de contêiner](01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos): o site e o YouTube.

> ⚠️ **Atenção: as rodadas registradas usaram as configurações antigas.** Em 2026-12-23 e 2026-12-24 (as duas rodadas desta página), os jogadores necessários, os tempos e o atraso eram configurações **do programa** (`Stream__Match__...`, `Stream__Broadcast__Delay`), o servidor era apontado por `Stream__Hub__ServerPublicId`, e o site de mentira tinha um arquivo só. Depois disso, no mesmo 2026-12-24, essas configurações foram para o site: o programa passou a ler um **plano de transmissão** com uma **chave de transmissão**. Nesta página:
>
> - o **roteiro** (passos 1 a 9) mostra como montar o mesmo teste **hoje**, com o plano. Uma rodada com o plano foi feita ainda em 2026-12-24, numa montagem como esta (site substituto com o plano num arquivo, RTMP local), e está em [O que foi testado](01-o-que-foi-testado.md#a-rodada-de-contêiner-com-o-plano-2026-12-24); o roteiro, passo a passo como está escrito aqui, não foi conferido contra ela;
> - os **horários e resultados** são os das rodadas feitas com as configurações antigas. O que eles medem (captura, atraso, som, fim da partida) não depende de onde os números vêm.

| O teste prova | O teste **não** prova |
|---|---|
| O programa detecta a partida e abre o jogo | A API do YouTube (o destino foi um servidor RTMP local) |
| O jogo entra no servidor como espectador, desenhado pela placa | Duas transmissões ao mesmo tempo |
| A câmera acompanha um jogador | Muitas horas seguidas |
| O vídeo chega em H.264 1280x720 com o som do jogo em AAC 48 kHz | O site de verdade (o estado ao vivo foi um arquivo escrito à mão) |
| O atraso de um minuto existe de fato | |
| No fim da partida: a captura para, o jogo fecha, a fila esvazia | |
| Na segunda rodada: a transmissão só começa com o mapa carregado; o atraso vem do site; o título ganha o placar; os segredos não chegam ao jogo; a chave não aparece no log; o envio se recupera de uma queda do destino | A mudança de título e descrição **no YouTube**; um deploy com uma transmissão no ar (não pelo workflow de então, apagado em 2026-12-25; no arranjo de hoje, a atualização que pula um servidor no ar foi vista em produção, na noite de 2026-12-25); o vídeo em 1080p (as rodadas foram em 1280x720) |

## A montagem

```mermaid
flowchart LR
    subgraph maq["Máquina de transmissão (Ubuntu Server 24.04, GTX 1060)"]
        HUB["hub<br/>busybox httpd<br/>dois arquivos JSON nos caminhos das APIs"]
        ST["stream<br/>a imagem construída do código atual<br/>Steam + jogo + ffmpeg"]
        RT["rtmp<br/>mediamtx"]
        ST -- "GET /api/broadcast/settings<br/>ao iniciar e a cada 1 min" --> HUB
        ST -- "GET /api/v1/servers/servidor-test<br/>a cada 5 s" --> HUB
        ST -- "RTMP, um minuto atrasado" --> RT
    end
    GS["Servidor de jogo de teste<br/>outra máquina da rede<br/>ZoneMod, um jogador humano"]
    ST -- "o jogo entra como espectador" --> GS
    VC["Você<br/>ffmpeg e ffprobe"] -- "lê o fluxo" --> RT
```

| Peça | De verdade ou substituta | Papel |
|---|---|---|
| `stream` | **De verdade** | O contêiner de produção, com a imagem construída do código do dia |
| Servidor de jogo | **De verdade** (de teste) | Em outra máquina da rede, em ZoneMod, com um jogador humano num time |
| `hub` | Substituta | Diz ao programa como transmitir (o plano) e "há uma partida neste endereço" |
| `rtmp` | Substituta | Recebe o vídeo no lugar do YouTube |

> ⚠️ **Atenção.** O arquivo de Compose usado no dia não está no repositório. O que segue é uma montagem **equivalente**, feita com as peças de [`tests/container/docker-compose.yml`](../../tests/container/docker-compose.yml) e de [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml). Os **horários e resultados** são os do teste de 2026-12-23; os **comandos** são o roteiro para chegar a eles. Só o `StopAfter` de 20 s está registrado como valor do dia; as outras esperas do roteiro são as do teste de contêiner. No dia, as configurações foram: `PollInterval` de 5 s, `MinimumPlayers` 1 com um JSON que dizia um sobrevivente humano (o roteiro abaixo usa 4 e um JSON com quatro, como o de `tests/container`; o efeito é o mesmo), `StartAfter` de 5 s, `StopAfter` de 20 s e `Delay` de 1 minuto.

## Antes de começar

| Precisa | Onde está explicado |
|---|---|
| A máquina preparada: driver, Docker, NVIDIA Container Toolkit em modo `legacy` | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |
| Um volume com a Steam logada na conta de transmissão, o jogo e o Steam Linux Runtime 1.0 instalados | [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| Um servidor de jogo de teste **em ZoneMod**, alcançável pela rede, com os plugins `l4d2_broadcast_accounts` e `l4d2_stream_camera` e a conta de transmissão escolhida no site que ele usa | Páginas [9](../03-codigo/09-plugin-stream-camera.md) e [10](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| Um jogador humano num dos times | — |
| O contêiner de produção do mesmo servidor **parado** | Uma conta Steam não abre o jogo em dois lugares, e o volume será usado pelo teste |

Dois detalhes que parecem pequenos e não são:

- **ZoneMod, e não o jogo puro.** Fora de um modo de partida, o jogo expulsa todo mundo com "All players idle" quando os únicos humanos são espectadores. No ZoneMod isso não acontece.
- **O site de mentira só engana o programa.** O servidor de jogo continua lendo a conta de transmissão do site dele; é assim que o plugin da câmera sabe quem dirigir.

## Passo 1: o site de mentira

Na máquina de transmissão, crie uma pasta de trabalho fora do repositório:

```bash
mkdir -p ~/e2e/hub/api/v1/servers ~/e2e/hub/api/broadcast
cd ~/e2e
```

O site de mentira responde a duas perguntas do programa. A primeira é **como transmitir**: crie `hub/api/broadcast/settings`, no formato de [`tests/container/hub/api/broadcast/settings`](../../tests/container/hub/api/broadcast/settings):

```json
{ "server": "servidor-test", "enabled": true, "title": "{campaign} {score} | {server}", "privacy": "Public", "minimumPlayers": 4, "startAfterSeconds": 5, "stopAfterSeconds": 20, "delayInSeconds": 60 }
```

| Campo | No site de verdade | Aqui | Por quê |
|---|---|---|---|
| `server` | O identificador público do servidor de jogo | `servidor-test` | É com ele que o programa monta a segunda pergunta |
| `enabled` | "Transmitir as partidas deste servidor" | `true` | Desligada, nada começa |
| `minimumPlayers` | 4 (era 6 até 2026-12-24) | 4 | O `playing.json` abaixo tem 4 |
| `startAfterSeconds`, `stopAfterSeconds` | 30 e 300 | 5 e 20 | Para o teste não demorar |
| `delayInSeconds` | 60 | 60 | Igual: é o que se quer medir |

O programa só aceita o plano **com todos esses campos**: faltando um, ele o trata como "sem plano" e nada começa.

> 📝 **E o vídeo?** Desde 2026-12-24 o plano do site de verdade traz mais quatro campos, opcionais para o programa: `videoWidth`, `videoHeight`, `framesPerSecond` e `videoBitrateInKbps`. O plano acima não os tem, e o programa usa a reserva: **1280x720, 60 quadros por segundo, 6000 kbit/s**, os números das rodadas desta página. A tela virtual da imagem agora tem 1920x1080; a janela do jogo fica no canto superior esquerdo, e é esse canto que os comandos com `-video_size 1280x720` leem. Para testar em 1080p, acrescente ao plano `"videoWidth": 1920, "videoHeight": 1080, "framesPerSecond": 60, "videoBitrateInKbps": 12000` e troque o tamanho nos comandos. Este roteiro **não foi rodado** com a tela nova nem com esses campos.

A segunda pergunta é **quem está jogando**. Crie `playing.json`, no formato de [`tests/container/fixtures/playing.json`](../../tests/container/fixtures/playing.json). A única diferença que importa é o `address`, que aponta para o servidor de jogo de teste:

```json
{
  "server": { "publicId": "servidor-test", "name": "Servidor de teste (fictício)", "address": "<ip-do-servidor-de-teste>:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "configuration": "ZoneMod v2.9.2b", "maxPlayers": 30, "players": 4 },
  "survivors": [
    { "name": "One", "isBot": false, "isAdmin": false },
    { "name": "Two", "isBot": false, "isAdmin": false },
    { "name": "Three", "isBot": false, "isAdmin": false },
    { "name": "Four", "isBot": false, "isAdmin": false }
  ],
  "infected": [],
  "spectators": []
}
```

E `empty.json`, igual, com `"players": 0` e `"survivors": []`.

> ⚠️ **Atenção: o campo `configuration` é de 2026-12-25.** Com o código desse dia, o programa só conta uma partida num servidor que informa um modo de partida carregado. Sem `"configuration"` no arquivo, ou com ele vazio, **nada começa**, e o log não diz por quê. As duas rodadas desta página são anteriores à regra e usaram o arquivo sem o campo; o roteiro **não foi rodado** com ele. O motivo da regra está em [Pontos de atenção](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live).

| Campo | O programa usa? | Para quê |
|---|---|---|
| `server.address` | Sim | O endereço do `+connect` |
| `server.state` | Sim | Só `Online` conta como partida |
| `server.configuration` | Sim, desde 2026-12-25 | O modo de partida carregado no servidor. Vazio ou ausente, não há partida |
| `server.name`, `server.campaign` | Sim | O título da transmissão |
| `survivors[].isBot`, `infected[].isBot` | Sim | Contar os jogadores humanos |
| O resto (`publicId`, `map`, `players`, `name`, `isAdmin`, `spectators`) | Não | Estão lá porque a API de verdade os devolve |

Repare: o arquivo diz **quatro** humanos, e o servidor de teste tem **um**. O programa acredita no site; ele não confere com o servidor de jogo. É isso que permite testar com uma pessoa só.

Comece **sem partida**:

```bash
cp empty.json hub/api/v1/servers/servidor-test
```

Os arquivos servidos não têm extensão: o caminho de cada um dentro de `hub/` é igual ao caminho da API.

## Passo 2: a imagem do código atual

Na raiz do repositório, na máquina de transmissão:

```bash
docker build -t l4d2-match-stream:e2e .
```

## Passo 3: o Compose do teste

Em `~/e2e/docker-compose.yml`:

```yaml
services:
  rtmp:
    image: bluenviron/mediamtx:latest
    ports:
      - "127.0.0.1:1936:1935"

  hub:
    image: busybox:latest
    command: ["httpd", "-f", "-p", "8080", "-h", "/www"]
    volumes:
      - ./hub:/www:ro

  stream:
    image: l4d2-match-stream:e2e
    depends_on:
      - rtmp
      - hub
    shm_size: 1gb
    runtime: nvidia
    security_opt:
      - seccomp:unconfined
      - apparmor:unconfined
      - systempaths=unconfined
    environment:
      TZ: America/Sao_Paulo
      Stream__Hub__Url: http://hub:8080
      Stream__Hub__AllowHttp: "true"
      Stream__Hub__Key: servidor-test:e2e
      Stream__Hub__PollInterval: "00:00:05"
      Stream__Broadcast__Kind: Rtmp
      Stream__Broadcast__RtmpUrl: rtmp://rtmp:1935/live/servidor-test
    volumes:
      - steam-home:/home/stream

volumes:
  steam-home:
    name: l4d2-match-stream_servidor-1-home
    external: true
```

| Trecho | De onde veio | Por quê |
|---|---|---|
| `rtmp` e `hub` | `tests/container` | Os dois substitutos. A porta do servidor RTMP é publicada só em `127.0.0.1`: ele não pede senha. O `hub` daqui é o mais simples: só serve a pasta, e é você quem copia o arquivo do servidor (passos 1 e 5). O de `tests/container`, desde 2026-12-24, copia o `playing.json` sozinho a cada início |
| `shm_size`, `runtime`, `security_opt` | `deploy/docker-compose.yml` | O que a Steam e a placa exigem ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#5-o-compose-de-produção)) |
| As variáveis `Stream__...` | As configurações de `tests/container/appsettings.json`, escritas como variáveis | O `appsettings.json` da imagem fica intacto: jogo de verdade, NVENC, 60 quadros por segundo |
| `Stream__Hub__AllowHttp: "true"` | A regra do `https`, de 2026-12-24 | O site de mentira é `http` e fica em outro contêiner (`hub`). Sem esta linha, o programa com a regra **não inicia**: `Stream:Hub:Url must be an https address.` ([a regra](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)). As rodadas registradas nesta página são de antes dela e não tinham a linha; um programa de antes da regra a ignora |
| `Stream__Hub__Key: servidor-test:e2e` | Um texto qualquer no formato `<id>:<segredo>` | O servidor de arquivos não confere a chave. Com o site de verdade, aqui iria a chave gerada na aba **Chave de transmissão** |
| Os jogadores, as esperas e o atraso | **Não estão aqui**: ficam no plano do passo 1 | Em 2026-12-23 eram variáveis deste arquivo (`Stream__Match__MinimumPlayers: "4"`, `...StartAfter: "00:00:05"`, `...StopAfter: "00:00:20"`, `Stream__Broadcast__Delay: "00:01:00"`). Essas variáveis não existem mais |
| O volume `external` | O volume de produção | Reaproveita a Steam logada e o jogo já baixado. O nome é `<pasta-do-compose>_<volume>`; confira o seu com `docker volume ls` |

## Passo 4: subir e esperar a Steam

```bash
cd ~/e2e
docker compose up -d
docker compose logs -f stream
```

Deixe a Steam iniciar antes de criar a partida: o jogo precisa dela para autenticar. Em outro terminal, `docker compose top stream` mostra os processos da Steam quando ela está de pé.

## Passo 5: começar a partida e acompanhar

```bash
cp playing.json hub/api/v1/servers/servidor-test
```

As mensagens do programa são em inglês. Os horários são os do teste de 2026-12-23:

| Horário | Mensagem no log | O que aconteceu | Por que esse intervalo |
|---|---|---|---|
| 23:11:51 | `A match started on ...` e `The game was started to join ...` | O programa decidiu que há partida e abriu o jogo | Depois de ler o JSON (a cada 5 s) e de ver jogadores suficientes pelo tempo de começar (5 s) |
| 23:12:08 | `The broadcast "..." started. It reaches the viewers 00:01:00 late.` e `The capture was started.` | O jogo estava dentro do servidor; a captura começou | **17 s**: a primeira conferência acontece 15 s depois de abrir o jogo (`CheckInterval`), e a pergunta `status` escuta a resposta por 2 s |
| 23:13:11 | `The stream was opened.` | O primeiro segmento foi enviado ao servidor RTMP | **63 s**: o primeiro segmento, de 2 s, precisa ficar completo; depois espera os 60 s do atraso |

> ⚠️ **Atenção: com o programa de hoje, a segunda linha muda.** Em 2026-12-23 o programa ia ao ar assim que o jogo respondia `hostname:` ao `status`, e por isso os 17 s. Desde 2026-12-24 ele espera também o mapa terminar de carregar (uma posição de verdade no `getpos`), cria a transmissão e só então começa a captura: `The broadcast "..." started.` aparece **antes** de `The capture was started.`, e mais tarde do que os 17 s. Na segunda rodada, o mapa terminou de carregar 33 s depois de o jogo ser aberto.

Os 63 s não são folga nem erro: são o atraso funcionando. Nenhum byte sai antes de o segmento mais antigo ter um minuto de idade ([Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md)).

Entre a segunda e a terceira linha, a pasta de segmentos enche. Dá para ver:

```bash
docker compose exec stream ls /var/lib/match-stream/buffer
```

Cerca de 30 arquivos `0001-000000.ts`, `0001-000001.ts`... de 2 s cada: um minuto de vídeo esperando a vez.

## Passo 6: provar o atraso

A prova usa o próprio jogo como relógio. O painel do jogo mostra um relógio (no ZoneMod, o painel de ready-up traz a hora e um contador em minutos e segundos). Tire **dois retratos no mesmo instante**: um da tela ao vivo, outro do fluxo que chega ao servidor RTMP.

```bash
docker compose exec stream ffmpeg -hide_banner -loglevel error -y -f x11grab -video_size 1280x720 -i :0 -frames:v 1 /tmp/ao-vivo.png
docker compose exec stream ffmpeg -hide_banner -loglevel error -y -i rtmp://rtmp:1935/live/servidor-test -frames:v 1 /tmp/atrasado.png
docker compose cp stream:/tmp/ao-vivo.png .
docker compose cp stream:/tmp/atrasado.png .
```

| Comando | O que faz |
|---|---|
| O primeiro `ffmpeg` | Lê a tela virtual `:0` (`x11grab`) e grava **um** quadro: o que o jogo mostra agora |
| O segundo `ffmpeg` | Lê o fluxo RTMP e grava **um** quadro: o que o público veria agora |
| `docker compose cp` | Traz os arquivos de dentro do contêiner |

Abra as duas imagens e leia o relógio do painel em cada uma. **No teste, o quadro do RTMP mostrava o relógio 63 s atrás do da tela ao vivo.** A diferença entre rodar um comando e o outro (1 a 2 s) é pequena perto do minuto que se quer medir.

```mermaid
sequenceDiagram
    participant J as Jogo (tela :0)
    participant F as Fila de segmentos
    participant R as Servidor RTMP
    Note over J: relógio do painel marca T
    J->>F: quadro capturado em T
    Note over F: espera 60 s (mais o segmento de 2 s)
    F->>R: quadro enviado em T + 63 s
    Note over J,R: no mesmo instante: a tela mostra T + 63 s, o fluxo mostra T
```

> 💡 **Analogia.** É a prova do jornal na foto: a data do jornal diz quando a foto foi tirada. Aqui o "jornal" é o relógio que o jogo desenha na própria imagem. A analogia deixa de valer na precisão: a hora do painel só muda a cada minuto; quem dá os segundos é o contador ao lado dela.

## Passo 7: provar o som e os codecs

O que há dentro do fluxo:

```bash
docker compose exec stream ffprobe -v error -show_entries stream=codec_type,codec_name,width,height,sample_rate -of default=noprint_wrappers=1 rtmp://rtmp:1935/live/servidor-test
```

No teste: vídeo **H.264, 1280x720**, e som **AAC, 48 kHz**.

Ter uma trilha de som não prova que ela tem som. O filtro `volumedetect` mede o volume:

```bash
docker compose exec stream ffmpeg -hide_banner -t 10 -i rtmp://rtmp:1935/live/servidor-test -vn -af volumedetect -f null -
```

| Trecho | O que faz |
|---|---|
| `-t 10` | Lê 10 s |
| `-vn` | Ignora o vídeo |
| `-af volumedetect` | Mede o volume médio e o máximo |
| `-f null -` | Não grava nada; só interessa o relatório |

No fim aparecem `mean_volume` e `max_volume`, em dB. Uma trilha muda fica no fundo da escala (silêncio digital, perto de -91 dB): foi o que uma captura deu enquanto o jogo estava sem saída de som. No teste do dia, medindo 6 segundos do fluxo recebido, o resultado foi `mean_volume: -41.6 dB` e `max_volume: -25.3 dB`: som do jogo de verdade.

A câmera também se confere no retrato: o quadro mostrava a visão do jogador humano, com o aviso "SPECTATING" do jogo. Era o plugin `l4d2_stream_camera` dirigindo a conta.

## Passo 8: encerrar a partida

```bash
cp empty.json hub/api/v1/servers/servidor-test
```

| Quando | Mensagem no log | O que aconteceu |
|---|---|---|
| **25 s** depois | `The capture was stopped.`, `The game was closed.` e `The match ended. The broadcast goes on until what was captured is sent.` | O programa leu o JSON vazio (até 5 s) e esperou o tempo de terminar (20 s) para ter certeza. Parou a captura e fechou o jogo |
| Por cerca de **64 s** | — | A transmissão **continuou**: o que já estava capturado ainda tinha que cumprir o seu minuto de atraso |
| Ao final | `The broadcast ended.` | A fila esvaziou e o envio foi fechado |

Confira que não sobrou nada:

```bash
docker compose exec stream ls /var/lib/match-stream/buffer
docker compose top stream
```

Esperado: a pasta **vazia** e nenhum processo `hl2_linux` na lista.

Esse fim em duas etapas é de propósito. Se a transmissão fechasse junto com a captura, o público perderia o último minuto da partida, justamente o do resultado.

## Passo 9: desmontar

```bash
docker compose down
cd ~/l4d2-match-stream
docker compose up -d servidor-1
```

O `down` remove os três contêineres do teste. O volume, por ser `external`, fica intacto: a Steam e o jogo continuam lá para a produção. O `up -d` é dado na **pasta da instalação** (`~/l4d2-match-stream`, a que a [Primeira configuração](../04-operacao/02-primeira-configuracao.md) cria): é do nome dela que sai o nome do volume do passo 3.

## Segunda rodada (2026-12-24)

No dia seguinte, o programa mudou em vários pontos: passou a esperar o mapa carregar, a ler o atraso do site, a reescrever o título e a descrição, a esconder a chave no log, a não entregar os segredos ao jogo. O teste foi repetido na máquina real, com a mesma montagem (jogo, Steam e placa de verdade; site e YouTube substituídos), para conferir cada mudança.

> ⚠️ **Como ler esta seção.** Os **resultados** abaixo são os registrados no dia. Os **comandos** são um roteiro para repetir cada conferência; os comandos exatos do dia não ficaram registrados, nem os arquivos do site de mentira (que nesta rodada respondia também o atraso e as partidas). Esta rodada também é **anterior** à ida das configurações para o site: os tempos ainda eram variáveis do programa.

### O que foi conferido, em uma tabela

| # | O que | Resultado |
|---|---|---|
| 1 | A transmissão só começa com o mapa carregado | O primeiro quadro capturado já era do jogo: sem tela de carregamento, sem console |
| 2 | O que o console responde durante o carregamento | `hostname:` aos **14 s** depois de o jogo ser aberto; estado `spawning` e posição zero até os **33 s**; depois `active`, com uma posição de verdade |
| 3 | O fluxo | H.264 1280x720 a 60 quadros por segundo + AAC 48 kHz |
| 4 | O som | Volume médio **−37,0 dB**, máximo **−24,8 dB** |
| 5 | O atraso, pedido de 1 min | **≈ 64 s**: o relógio do painel marcava 25:19 no fluxo e 26:23 na tela ao vivo |
| 6 | A placa | 9 % de uso, 9 % do codificador, 885 MiB |
| 7 | Os segredos fora da Steam e do jogo | A Steam e o `hl2_linux` com **0** variáveis `Stream__*` e sem `VNC_PASSWORD`; o programa manteve as **9** dele (as do Compose de então) |
| 8 | A chave fora do log | Com um endereço RTMP inalcançável e uma chave de mentira: a chave apareceu **0** vezes no log do contêiner; `<hidden>`, **42** vezes |
| 9 | O destino que cai no meio da transmissão | Depois da correção que este teste motivou: o servidor RTMP foi reiniciado no meio da transmissão e o envio reabriu **2 s** depois, sem segmento deixado de fora |
| 10 | A imunidade | Um admin com os direitos de kick, ban e votação e imunidade 50 recebeu "You cannot target this player" em `sm_kick`, `sm_ban`, `sm_votekick` e `sm_voteban`; o `sm_kickspecs` deixou a conta conectada; a votação de kick do jogo não começou |
| 11 | Virada de rodada e troca de mapa | `sm_forcestart` e `changelevel` mantiveram a conta conectada como espectadora, sem reconectar, com a câmera nos jogadores |
| 12 | `docker compose stop` no meio da transmissão | **3,7 s**; a captura parou, o jogo fechou, código de saída 0 |
| 13 | O fim da partida, com o tempo de terminar em 20 s | A captura parou **24 s** depois de o servidor esvaziar; a transmissão foi encerrada **64 s** depois |
| 14 | O atraso vindo do site (de mentira), 90 s | O log disse `reaches the viewers 00:01:30 late`; o envio abriu **93 s** depois da captura |
| 15 | O título com o placar | O título virou `Dark Carnival 812 x 640 \| Local test` **2 min 34 s** depois de a transmissão ir ao ar: 1 min até as partidas serem lidas, mais os 90 s do atraso |
| 16 | O deploy, como era então (o arranjo foi apagado em 2026-12-25) | Runner 2.339.1 registrado e online; `deploy/update.sh`, rodado à mão, esperou duas vezes por uma transmissão (simulada) e depois recriou o servidor com a imagem publicada |

### O mapa carregado (linhas 1 e 2)

A pergunta é a mesma que o programa faz, feita à mão pela porta de console ([Runbook](../04-operacao/04-runbook.md#falar-com-o-console-do-jogo)):

```bash
docker compose exec stream bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "status" >&3; echo "getpos" >&3; timeout 2 cat <&3'
```

Repetida a cada poucos segundos depois de `The game was started to join ...`, a resposta passou por três fases:

```mermaid
sequenceDiagram
    participant P as Você (ou o programa)
    participant J as Console do jogo
    Note over J: 0 s: o jogo é aberto
    P->>J: status, getpos
    J-->>P: (nada: o console ainda não responde, ou não há servidor)
    Note over J: 14 s
    P->>J: status, getpos
    J-->>P: hostname: ... / cliente "spawning" / posição zero
    Note over P: para o programa: Loading. Ainda não vai ao ar
    Note over J: 33 s
    P->>J: status, getpos
    J-->>P: hostname: ... / cliente "active" / setpos com uma posição de verdade
    Note over P: para o programa: Playing. Envia os comandos, cria a transmissão, começa a captura
```

| Fase | `status` | `getpos` | Estado para o programa |
|---|---|---|---|
| Até 14 s | Sem `hostname:` | — | `Offline` |
| De 14 s a 33 s | `hostname:`; o cliente aparece como `spawning` | Posição zero | `Loading` |
| Depois de 33 s | `hostname:`; o cliente aparece como `active` | Uma posição de verdade | `Playing` |

São **19 segundos** entre uma resposta e a outra. O programa de 2026-12-23 ia ao ar na primeira conferência em que via `hostname:`, ou seja, podia começar dentro desse intervalo, mostrando a tela de carregamento. Pior: os comandos enviados naquele momento escondiam a tela de carregamento e podiam deixar a imagem preta pela partida inteira (o [problema 5](#5-a-transmissão-começava-na-tela-de-carregamento-e-ficava-preta), abaixo).

A conferência do resultado é um retrato: o **primeiro** segmento gravado já mostra o jogo.

### O fluxo, o som, o atraso e a placa (linhas 3 a 6)

Os comandos são os dos [passos 6](#passo-6-provar-o-atraso) e [7](#passo-7-provar-o-som-e-os-codecs). Comparando as duas rodadas:

| Medida | 2026-12-23 | 2026-12-24 |
|---|---|---|
| Vídeo | H.264, 1280x720 | H.264, 1280x720, 60 quadros por segundo |
| Som | AAC, 48 kHz | AAC, 48 kHz |
| Volume médio / máximo | −41,6 dB / −25,3 dB | −37,0 dB / −24,8 dB |
| Atraso medido, pedido de 1 min | 63 s | ≈ 64 s (25:19 no fluxo, 26:23 ao vivo) |
| Placa | 13 % a 34 %, cerca de 880 MiB | 9 %, codificador a 9 %, 885 MiB |

Os volumes são diferentes porque o que tocava no jogo era diferente; o que importa é estarem longe do silêncio digital. O uso da placa depende da cena. A placa se mede no host, com `nvidia-smi` e `nvidia-smi dmon -s u` ([Runbook](../04-operacao/04-runbook.md#a-placa-não-é-usada-como-medir)).

### Os segredos fora da Steam e do jogo (linha 7)

O contêiner recebe as configurações como variáveis de ambiente, e entre elas há um segredo: no dia do teste, os três valores do YouTube; hoje, a **chave de transmissão** (`Stream__Hub__Key`), que também começa com `Stream__` e é escondida do mesmo jeito. Até 2026-12-23, todo processo iniciado no contêiner as herdava, incluídos a Steam e o jogo, que são programas de terceiros. Agora o script de entrada inicia a Steam sem as variáveis `Stream__*`, e apaga o `VNC_PASSWORD` depois de usá-lo ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md)).

Para contar as variáveis de um processo, leia o ambiente dele em `/proc`:

```bash
docker compose exec stream sh -c 'tr "\0" "\n" < /proc/$(pidof hl2_linux)/environ | grep -c "^Stream__"'
docker compose exec stream sh -c 'tr "\0" "\n" < /proc/$(pidof hl2_linux)/environ | grep -c "^VNC_PASSWORD"'
docker compose exec stream sh -c 'tr "\0" "\n" < /proc/$(pidof dotnet)/environ | grep -c "^Stream__"'
```

| Trecho | O que faz |
|---|---|
| `/proc/<pid>/environ` | O ambiente com que o processo foi iniciado, com as variáveis separadas por um byte zero |
| `tr "\0" "\n"` | Troca o byte zero por quebra de linha, para o `grep` contar linhas |
| `grep -c "^Stream__"` | Conta as que começam com `Stream__` |

| Processo | `Stream__*` | `VNC_PASSWORD` |
|---|---|---|
| A Steam | 0 | Não |
| O jogo (`hl2_linux`) | 0 | Não |
| O programa (`dotnet`) | 9 | — |
| O primeiro processo do contêiner (`tini`, PID 1) | **Não medido** | **Não medido** |

O programa fica com as dele: é ele quem precisa delas. O 9 é a conta das variáveis `Stream__` do Compose daquele dia; com o Compose do passo 3, são 6.

> ⚠️ **O que esta medição não olhou.** Ela conta o que a Steam e o jogo **herdam**. O primeiro processo do contêiner (`tini`) é iniciado antes do script de entrada e guarda o ambiente como o Docker o montou, com todas as `Stream__*` e o `VNC_PASSWORD`, enquanto o contêiner existir; um processo do mesmo usuário pode lê-lo. A conta seria a mesma dos comandos acima, com `/proc/1/environ` no lugar de `/proc/$(pidof ...)/environ`. Esse comando **não foi rodado**: a afirmação vem de como o Linux funciona e do `ENTRYPOINT` da imagem ([Pontos de atenção, item 3](../06-pontos-de-atencao.md)).

### A chave fora do log (linha 8)

O endereço de envio termina com a chave de stream. Quando o envio falha, o `ffmpeg` escreve o endereço inteiro na mensagem de erro, e o programa repassa essa mensagem ao log. Para provocar isso, o teste apontou o destino para um endereço que não responde, com uma chave de mentira:

```yaml
      Stream__Broadcast__RtmpUrl: rtmp://<endereço-inalcançável>/live/<chave-de-mentira>
```

Depois de alguns minutos de tentativas:

```bash
docker compose logs stream | grep -c "<chave-de-mentira>"
docker compose logs stream | grep -c "<hidden>"
```

Resultado: **0** e **42**. A chave não aparece nenhuma vez; no lugar dela, `<hidden>`. A regra está em [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

### O destino que cai (linha 9)

Esse mesmo teste expôs um defeito ([problema 6](#6-o-segmento-que-não-era-enviado-de-novo), abaixo). Depois da correção, a conferência foi derrubar o destino de propósito, com a transmissão no ar:

```bash
docker compose restart rtmp
docker compose logs -f stream
```

Esperado no log: `The stream stopped taking data and will be opened again: ...` e, em seguida, `The stream was opened.` No teste, **2 s** separaram as duas linhas, e nenhum segmento ficou de fora: a linha `A part of what was captured could not be sent and was left out.` não apareceu.

### A imunidade, a virada de rodada e a troca de mapa (linhas 10 e 11)

Feito em jogo, pelo chat e pelo console do servidor de teste.

| Ação | Resultado | Por que importa |
|---|---|---|
| `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` contra a conta, por um admin com imunidade 50 e os direitos de kick, ban e votação | "You cannot target this player" nos quatro | A imunidade 101 da conta vence a do admin |
| `sm_kickspecs` | A conta continuou conectada | O comando pula admins |
| A votação de kick do próprio jogo contra a conta | Não começou | O registro não diz qual das duas travas a segurou: o bloqueio do plugin ou o `sv_vote_issue_kick_allowed 0` do servidor |
| `sm_forcestart` (a rodada começa) | A conta continuou como espectadora, sem reconectar, com a câmera nos jogadores | A virada de rodada não derruba a transmissão |
| `changelevel` (troca de mapa) | Idem | A troca de mapa é o caso em que o jogo volta a carregar; o programa espera, em vez de mandar conectar de novo |

### Parar o contêiner e encerrar a partida (linhas 12 e 13)

```bash
time docker compose stop stream
docker compose ps -a stream
```

| Medida | Resultado |
|---|---|
| Tempo do `stop` | 3,7 s |
| O que o programa fez nesse tempo | Parou a captura e fechou o jogo |
| Código de saída | 0 |

O Compose de produção dá **45 s** para isso (`stop_grace_period`), mais que os 30 s que o programa se dá para parar. O padrão do Docker é 10 s. Os 3,7 s mostram que, **com um destino RTMP local**, sobra tempo; com o YouTube, encerrar a transmissão acrescenta requisições pela internet. Medido uma vez, em 2027-01-01: com a transmissão criada e ainda fora do ar, a parada levou 6 s, com código de saída 0 (uma pergunta e um apagar; [o registro](01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)). Com a transmissão no ar, **não foi medido**.

O fim normal de uma partida repetiu o da primeira rodada:

| | 2026-12-23 | 2026-12-24 |
|---|---|---|
| Da partida vazia à captura parada (tempo de terminar de 20 s) | 25 s | 24 s |
| Da captura parada ao fim da transmissão | Cerca de 64 s | 64 s |

### O atraso do site e o título com o placar (linhas 14 e 15)

O site de mentira desta rodada respondia duas coisas a mais: o atraso da transmissão, na resposta do servidor, e as partidas do servidor.

> ⚠️ **Atenção: o atraso não vem mais por aqui.** No dia do teste, o atraso de cada servidor vinha na **API pública**, dentro da resposta do servidor. No mesmo dia ele saiu de lá e passou a vir no plano de transmissão. Para repetir a conferência hoje, troque `"delayInSeconds": 60` por `90` no arquivo `hub/api/broadcast/settings` **antes** de começar a partida; o resto (o log, os 93 s, o título) deve se repetir. Dessa forma, **não foi rodado**.

O trecho que carregava o atraso, como era:

```json
{
  "server": { "...": "..." },
  "broadcast": { "delayInSeconds": 90 }
}
```

```mermaid
sequenceDiagram
    participant S as Site (de mentira)
    participant P as Programa
    participant R as Servidor RTMP
    P->>S: GET api/v1/servers/servidor-test
    S-->>P: partida + atraso de 90 s (hoje, no plano)
    Note over P: mapa carregado: cria a transmissão<br/>"... It reaches the viewers 00:01:30 late."
    Note over P: título inicial, sem placar
    Note over P: a captura começa
    P->>R: o envio abre 93 s depois da captura
    P->>S: GET api/v1/matches?server=... (1 min depois)
    S-->>P: uma partida de Dark Carnival, 812 x 640
    Note over P: a mudança espera os 90 s do atraso
    Note over P: 2 min 34 s depois de ir ao ar:<br/>The title of the broadcast became "Dark Carnival 812 x 640 | Local test".
```

| O que se viu | Valor | De onde vem |
|---|---|---|
| O atraso no log | `00:01:30` | Os 90 s do site venceram o atraso que o programa tinha na configuração dele (hoje não há mais essa configuração: só o site diz o atraso) |
| Do começo da captura à abertura do envio | 93 s | 90 s de atraso, mais o tempo de fechar o primeiro segmento (os mesmos 3 s da primeira rodada) |
| Do ar à mudança do título | 2 min 34 s | 1 min até as partidas serem lidas (`MatchesInterval`), mais os 90 s de atraso |
| O título | `Dark Carnival 812 x 640 \| Local test` | O molde padrão, `{campaign} {score} \| {server}` |

O destino era um servidor RTMP, e um servidor RTMP não tem título. Com `Kind=Rtmp`, "mudar o título" é só a linha no log. **A mudança de verdade, no YouTube, não foi vista neste teste.** Foi vista depois, em produção, em 2026-12-25: o título da primeira transmissão ganhou o nome da campanha ([O que foi testado](01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)). As regras do título e da descrição estão em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).

### O deploy (linha 16)

> ⚠️ **Atenção: esta linha é história.** O que ela conferiu não existe mais. Desde 2026-12-25 este repositório não atualiza nenhuma máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados. O repositório público não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina ([Por que o deploy saiu deste repositório](../04-operacao/06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório)).

**Como foi, em 2026-12-24.** O runner do GitHub Actions (versão 2.339.1) foi registrado na máquina e apareceu online. O script `deploy/update.sh` foi rodado à mão: esperou **duas vezes** por uma transmissão (simulada) e, quando ela terminou, recriou o servidor com a imagem publicada. Naquele momento o workflow que chamava o script não tinha rodado: ele só passava a valer quando chegasse à `main`. No fim do mesmo dia chegou (pull request #1) e **rodou pela primeira vez, com sucesso**: a máquina baixou a imagem e recriou o contêiner sozinha. O arranjo inteiro está contado em [Como era até 2026-12-25](../04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório).

**Como é hoje.** Quem busca a imagem é a própria máquina: um job agendado (a cada meia hora, e à mão) de um repositório privado do dono do projeto, num runner desse repositório instalado na máquina, roda um script que a configuração da própria máquina instalou ([Como é hoje](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)). Duas diferenças do script antigo: o novo nunca espera uma transmissão acabar (pula o servidor que está no ar e deixa para a execução seguinte), e pode levar até meia hora para notar uma imagem nova. Desde 2026-12-31 quem começa o script é um temporizador da própria máquina, e ela usa um Compose próprio, que não é mais baixado do commit da imagem.

Do arranjo novo, em 2026-12-25 as partes só de leitura foram experimentadas na máquina: o arquivo de Compose do commit da imagem foi baixado e validado, e era idêntico ao que estava em uso; a comparação "está atualizado?" respondeu "atualizado"; "não está no ar" respondeu certo. Os testes do próprio repositório privado passam. Depois, no mesmo dia, o conjunto rodou de ponta a ponta: a máquina baixou a imagem nova, trocou o Compose pelo do commit dela e recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`; mais tarde, uma execução agendada achou tudo em dia ([O que foi e o que não foi testado](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)).

### O que continua sem teste

| Parte | Situação |
|---|---|
| O programa chamando a API real do YouTube, incluída a mudança de título e descrição | Não testado **neste roteiro**. Visto em produção, na primeira transmissão de verdade, em 2026-12-25: criar, ligar, entrar no ar, mudar o título e encerrar ([O que foi testado](01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)). O YouTube recusando no meio de uma transmissão continua não testado |
| Este roteiro com o plano de transmissão (passos 1 e 3 como estão hoje) | Os passos, como escritos, não foram rodados: as duas rodadas desta página usaram as configurações antigas. Uma terceira rodada, com o plano lido de um site substituto, está em [O que foi testado](01-o-que-foi-testado.md#a-rodada-de-contêiner-com-o-plano-2026-12-24) |
| O site de verdade entregando o plano e o token de acesso ao contêiner | Não testado neste roteiro. Visto em produção: o plano lido desde a noite de 2026-12-24, e o token usado na transmissão de 2026-12-25 ([O que foi testado](01-o-que-foi-testado.md)) |
| Este roteiro com o campo `configuration` (a regra do modo de partida, de 2026-12-25) | Não rodado. A regra tem teste unitário, foi publicada em 2026-12-25 (pull request #8) e foi vista em produção no mesmo dia, fora deste roteiro: com o servidor ainda no jogo comum o programa não abriu o jogo, e com o ZoneMod carregado a transmissão abriu ([O que foi testado](01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| Duas transmissões ao mesmo tempo | Não testadas neste roteiro. Vistas em produção em 2026-12-26, com um jogador em cada servidor ([O que foi testado](01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)) |
| Um deploy com uma transmissão no ar | Não visto neste roteiro. O workflow de então foi apagado em 2026-12-25 sem que isso tivesse acontecido diante de alguém: a espera só foi vista com o script rodado à mão e a transmissão simulada. No arranjo de hoje, que rodou de ponta a ponta em 2026-12-25 com o servidor fora do ar, uma execução que encontra um servidor no ar e o pula **foi vista** na noite desse dia, em produção, fora deste roteiro: a atualização não trocou o contêiner e deixou para uma execução seguinte ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)) |
| O vídeo em 1080p, de ponta a ponta | Não conferido neste roteiro. As rodadas desta página foram em 1280x720; a transmissão da manhã de 2026-12-25 chegou ao YouTube, mas com que qualidade ela saiu não foi relatado; num segundo teste em produção, na tarde desse dia, a página de exibição do YouTube mostrou a live em 1920x1080, por alguns minutos ([o registro](01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)); as medições de 1080p gravaram num arquivo local ([O que foi testado](01-o-que-foi-testado.md#a-qualidade-do-vídeo-2026-12-24)) |

## O teste em produção, com um jogador

O roteiro acima troca o site e o YouTube por substitutos. Os testes de 2026-12-25 foram de outro tipo: **em produção, com tudo de verdade**, e com um jogador só. Foi assim que a primeira transmissão de verdade foi feita, e foi assim que a transmissão preta de uma partida nova foi achada e corrigida ([a investigação](01-o-que-foi-testado.md#a-investigação-da-transmissão-preta-noite-de-2026-12-25)). Esta seção é a receita, escrita de forma genérica: ela é toda feita **à mão**.

> ⚠️ **Atenção: é produção.** A transmissão vai para o canal de verdade e aparece na página do servidor, no site. Faça fora de partidas, num servidor de jogo vazio, e desfaça os dois passos do fim.

| # | O que fazer | Onde | Detalhe |
|---|---|---|---|
| 1 | Conferir que não há transmissão no ar e que o contêiner está com a imagem que você quer testar | Na máquina | `docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux \|\| pgrep -x ffmpeg"` não imprime nada; o commit da imagem está no rótulo `org.opencontainers.image.revision` ([Runbook](../04-operacao/04-runbook.md#atualizar-a-imagem)) |
| 2 | Se o teste é do plugin da câmera, conferir a versão dele no servidor de jogo | No console do servidor de jogo | `sm plugins list`, com um modo de partida carregado ([Plugin stream camera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)) |
| 3 | Pôr **Jogadores necessários para transmitir** em `1` | No site, na aba **Transmissão** do servidor de jogo | O padrão é 4. O programa relê o plano uma vez por minuto: não precisa mexer no contêiner |
| 4 | Entrar no servidor de jogo, num time | No jogo, com uma conta de jogador | Bots e espectadores não contam |
| 5 | Carregar o modo de partida | No servidor de jogo, pelo comando de sempre (`!forcematch`, no chat) | Sem modo de partida o programa não abre o jogo. Carregar o modo começa uma **partida nova**, com a lista de casters vazia |
| 6 | Acompanhar | Na máquina, no site e no YouTube | A tabela abaixo |
| 7 | Encerrar: sair do servidor de jogo | No jogo | O programa espera os **Segundos antes de a transmissão terminar** do plano, fecha o jogo, envia o minuto do atraso e encerra a transmissão sozinho (`The broadcast ended.`) |
| 8 | **Devolver Jogadores necessários para transmitir ao vazio** | No site | Vazio vale o padrão. Com o campo esquecido em `1`, toda partida de um jogador vai ao ar |
| 9 | **Apagar a transmissão de teste do canal** | No YouTube Studio | Uma transmissão pública de teste fica no canal como um vídeo público ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md#16-apagar-as-transmissões-de-teste)) |

**O que acompanhar, no passo 6:**

| Onde | Como | O que esperar |
|---|---|---|
| O log do programa | `docker compose logs -f --tail 50 servidor-1` | `A match started on ...`, depois `The broadcast "..." started.`, e mais tarde `The broadcast is on the air. The site is told while it lasts.` |
| A imagem que o jogo desenha | O retrato da tela ([Runbook](../04-operacao/04-runbook.md#ver-a-tela-sem-ligar-o-vnc)) | A partida, e não uma tela preta nem a de carregamento |
| O que o programa vê do jogo | `status`, `getpos` e `name` pelo console ([Runbook](../04-operacao/04-runbook.md#falar-com-o-console-do-jogo)) | A conta `active` na lista de jogadores, e uma posição que muda de uma leitura para a outra |
| O site | A página ao vivo do servidor | O vídeo tocando, depois de a transmissão entrar no ar |
| O canal | O YouTube | A transmissão no ar, com o atraso |

> 📌 **O caso a testar é a partida nova.** A transmissão preta só aparecia numa partida **nova**, com o jogo **aberto do zero**: é aí que a conta é registrada como caster e mandada entrar de novo. Um teste numa partida que já estava em andamento, com a conta já na lista de casters, **não passa por esse caminho**: três rodadas assim saíram com imagem na mesma noite em que três partidas novas saíram pretas. Para exercitar a reentrada:
>
> - **deixe a lista de casters vazia**: carregue o modo de partida de novo antes do teste, em vez de reaproveitar uma partida em andamento;
> - **deixe o programa abrir o jogo do zero**: espere a transmissão anterior terminar (`The broadcast ended.`), porque o programa fecha o jogo no fim de cada partida.

O que esta receita **não** prova: uma partida inteira com 8 jogadores, uma troca de mapa durante a transmissão, duas transmissões ao mesmo tempo e uma transmissão privada ou não listada de ponta a ponta. Nada disso foi testado até a noite de 2026-12-25.

## Os problemas que o teste revelou

Os quatro primeiros só apareceram com o jogo de verdade, na primeira rodada. Nenhum teste anterior os pegaria. Os dois últimos são da segunda rodada.

### 1. Quadros repetidos e perdidos quando o som entrou

| | |
|---|---|
| **Sintoma** | Com a entrada de vídeo antes da de som, o `ffmpeg` duplicava e descartava cerca de **20%** dos quadros |
| **Correção** | Som (`pulse`) **antes** do vídeo (`x11grab`), e `-thread_queue_size 1024` em cada entrada |
| **Resultado** | 0 quadros duplicados, 60 quadros por segundo |
| **Onde ficou** | `Capture:InputArguments` em [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) |
| **Por que só agora** | O teste de contêiner usa engrenagens, que não fazem som |

### 2. O painel de boas-vindas cobrindo a imagem

| | |
|---|---|
| **Sintoma** | O painel de boas-vindas do servidor (MOTD) ficava aberto na frente do jogo. Ninguém está lá para clicar em "fechar" |
| **Correção** | O comando `hidepanel info`, enviado pela porta de console assim que o jogo entra no servidor |
| **Onde ficou** | `Game:ConnectedCommands` no mesmo arquivo. O plugin da câmera também pede ao cliente, a cada segundo, que esconda o painel |
| **Segunda correção (2026-12-24)** | Os comandos eram enviados uma conferência depois de a captura começar, e os primeiros segundos podiam ir ao ar com o painel e o console na frente. Agora vão **antes** de a transmissão ser criada e de a captura começar, e de novo quando outro mapa termina de carregar |
| **Terceira correção (2026-12-24, à tarde)** | Numa execução, o painel estava aberto cerca de 100 s **depois** de a transmissão começar. Os comandos passaram a ir **a cada verificação** (15 s) enquanto o jogo está no servidor. O painel não foi reproduzido: uma execução depois da correção ficou limpa |

### 3. "All players idle"

| | |
|---|---|
| **Sintoma** | Fora de um modo de partida, o jogo expulsa todos quando só há espectadores humanos |
| **Correção** | Nenhuma no código: no ZoneMod isso não acontece |
| **Consequência** | O teste precisa de um servidor em ZoneMod. E a transmissão é para servidores em modo de partida, que é onde estão as partidas que interessam |

### 4. O aviso de lerp

| | |
|---|---|
| **Sintoma** | Com as configurações de rede padrão do cliente (lerp de 100 ms), o ZoneMod avisava "movido para espectador por lerp" |
| **Correção** | `+rate`, `+cl_cmdrate`, `+cl_updaterate`, `+cl_interp_ratio` e `+cl_interp` nos argumentos do jogo |
| **Onde ficou** | `Game:Arguments` ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#gamearguments)) |

### 5. A transmissão começava na tela de carregamento e ficava preta

| | |
|---|---|
| **Sintoma** | A transmissão começava na tela de carregamento do mapa. Num teste com um carregamento mais lento, a imagem do jogo ficou preta pela partida inteira |
| **Causa** | O console responde o `status` com `hostname:` cerca de vinte segundos antes de o mapa terminar de carregar, e o programa tomava isso por "pronto". Os comandos de conexão enviados naquele momento escondiam a tela de carregamento e deixavam a vista preta |
| **Correção** | O programa pergunta também `getpos` e só vai ao ar com uma posição de verdade. Envia os comandos de novo a cada mapa carregado, e não manda conectar de novo um jogo que só está carregando |
| **Resultado** | O primeiro quadro capturado já é do jogo. `hostname:` aos 14 s; posição de verdade aos 33 s |
| **Onde ficou** | `GameClient.StateAsync` ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)) e o diretor ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)) |

### 6. O segmento que não era enviado de novo

| | |
|---|---|
| **Sintoma** | Com o destino inalcançável, o segmento que estava sendo enviado quando a conexão caía não era enviado de novo |
| **Causa** | Fechar a entrada do `ffmpeg` que tinha acabado de falhar levantava outro erro de escrita, fora do trecho que trata a queda do destino |
| **Correção** | Fechar um envio que já está quebrado não é mais um erro: o segmento espera e vai de novo quando o destino volta |
| **Resultado** | Servidor RTMP reiniciado no meio da transmissão: envio reaberto 2 s depois, nenhum segmento de fora |
| **Onde ficou** | `DelayedPublisher` ([Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md)) |
| **Por que só agora** | Nenhum teste anterior tinha derrubado o destino com o jogo de verdade no ar |

## 🧪 Experimente

Com o teste montado e a partida rodando:

1. Veja com os próprios olhos o primeiro problema. Rode um `ffmpeg` à mão por 10 s, na ordem **antiga** das entradas, e leia a última linha de estatísticas (`dup=` e `drop=`):

   ```bash
   docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream stream ffmpeg -hide_banner -f x11grab -framerate 60 -video_size 1280x720 -draw_mouse 0 -i :0 -f pulse -i stream.monitor -t 10 -c:v h264_nvenc -c:a aac -f null -
   ```

   Depois na ordem **atual**:

   ```bash
   docker compose exec -e XDG_RUNTIME_DIR=/tmp/runtime-stream stream ffmpeg -hide_banner -thread_queue_size 1024 -f pulse -i stream.monitor -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1280x720 -draw_mouse 0 -i :0 -t 10 -c:v h264_nvenc -c:a aac -f null -
   ```

   O `-e XDG_RUNTIME_DIR=...` é necessário: sem ele o `ffmpeg` não encontra o servidor de som.

2. Mude o atraso para 2 min (`"delayInSeconds": 120` no arquivo do plano, com a partida parada; o programa lê o plano de novo em até 1 min), repita os passos 5 e 6 e confira que os dois números mudam juntos: o fluxo abre cerca de 123 s depois da captura, e o relógio do quadro recebido fica cerca de 123 s atrás. Não adianta tentar 30 s: desde 2026-12-24 o programa não aceita menos de 1 minuto, e um valor menor vira 60 s (a linha `It reaches the viewers 00:01:00 late.` mostra).

3. Com a partida rodando, derrube o jogo e veja o programa reabri-lo numa das conferências seguintes (ele confere a cada 15 s). A regra está em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md):

   ```bash
   docker compose exec stream sh -c 'kill $(pidof hl2_linux)'
   docker compose logs -f stream
   ```

## ✅ Autoavaliação

1. Entre "captura iniciada" (23:12:08) e "fluxo aberto" (23:13:11) passaram 63 s, não 60. De onde vêm os 3 s?
   <details><summary>Resposta</summary>O atraso conta a partir do momento em que um segmento fica <strong>completo</strong>. O primeiro segmento tem 2 s e só é dado como completo quando o seguinte aparece; a partir daí ele espera os 60 s. Somando a partida do <code>ffmpeg</code> e o intervalo em que a pasta é conferida, dá os 63 s.</details>

2. O servidor de teste tinha um jogador humano e a partida exige quatro. Por que o programa abriu o jogo?
   <details><summary>Resposta</summary>Porque o programa conta os jogadores pelo que o <strong>site</strong> diz, e o site de mentira dizia quatro sobreviventes humanos. Ele não confere com o servidor de jogo.</details>

3. Como o teste prova o atraso sem cronômetro?
   <details><summary>Resposta</summary>Com dois retratos tirados no mesmo instante: um da tela ao vivo (<code>x11grab</code>) e um do fluxo RTMP. O jogo desenha um relógio na imagem; a diferença entre o relógio dos dois retratos é o atraso. No teste, 63 s.</details>

4. `ffprobe` mostra uma trilha AAC de 48 kHz. Isso prova que a transmissão tem som?
   <details><summary>Resposta</summary>Não. Prova que existe uma trilha de som; ela poderia estar muda. O <code>volumedetect</code> mede o volume: uma trilha muda fica perto de -91 dB, e com o som do jogo os valores ficam bem acima.</details>

5. Depois de a partida "acabar", a transmissão continuou por cerca de 64 s. É um defeito?
   <details><summary>Resposta</summary>Não, é o desenho. O que foi capturado no último minuto ainda não tinha sido enviado. Se a transmissão fechasse junto com a captura, o público perderia o fim da partida. Ela só encerra quando a fila esvazia.</details>

6. Por que o teste precisa de um servidor em ZoneMod, e não de um servidor comum?
   <details><summary>Resposta</summary>Fora de um modo de partida, o jogo expulsa todos com "All players idle" quando os únicos humanos são espectadores, e a conta de transmissão é sempre espectadora. No ZoneMod isso não acontece. Com o código de 2026-12-25 há mais um motivo: o programa só conta uma partida num servidor que informa um modo de partida carregado.</details>

7. O que este teste deixou sem provar?
   <details><summary>Resposta</summary>Neste roteiro: a API do YouTube contra o serviço real (incluída a mudança de título e descrição), duas transmissões simultâneas, o uso por muitas horas, o site de verdade como fonte do estado ao vivo e das partidas, um deploy com uma transmissão no ar (o workflow de então foi apagado em 2026-12-25 sem que isso fosse visto), e o vídeo em 1080p de ponta a ponta. A primeira dessas partes foi vista depois, fora do roteiro: em 2026-12-25 a primeira transmissão de verdade foi criada, posta no ar, renomeada e encerrada pelo programa, com o estado ao vivo lido do site de verdade.</details>

8. Na segunda rodada, o console respondeu `hostname:` aos 14 s e o programa só foi ao ar depois dos 33 s. O que ele esperava?
   <details><summary>Resposta</summary>O mapa terminar de carregar. Entre os 14 s e os 33 s o jogo já estava no servidor, mas o <code>getpos</code> dava posição zero e o cliente aparecia como <code>spawning</code>. Ir ao ar ali mostraria a tela de carregamento, e os comandos de conexão podiam deixar a imagem preta.</details>

9. Com 90 s de atraso vindos do site, o título ganhou o placar 2 min 34 s depois de a transmissão ir ao ar. De onde vem esse tempo?
   <details><summary>Resposta</summary>De duas esperas somadas: o programa lê as partidas do site uma vez por minuto, e a mudança ainda espera o atraso da transmissão (90 s), para o título não contar o resultado antes de o vídeo mostrá-lo.</details>

10. Como o teste provou que a chave de stream não vai para o log?
   <details><summary>Resposta</summary>Apontando o destino para um endereço inalcançável com uma chave de mentira, o que faz o <code>ffmpeg</code> escrever o endereço nas mensagens de erro, e contando no log: a chave apareceu 0 vezes e <code>&lt;hidden&gt;</code>, 42 vezes.</details>

11. Você quer conferir, em produção, que a transmissão de uma partida nova não sai preta. Por que não serve testar numa partida que já está em andamento, e o que você desfaz no fim?
   <details><summary>Resposta</summary>Porque numa partida em andamento a conta já está na lista de casters e não é mandada entrar de novo: o teste não passa pelo caminho em que o defeito aparecia. O caso a testar é a partida nova (o modo de partida carregado de novo, com a lista de casters vazia) e o jogo aberto do zero pelo programa. No fim: devolver <strong>Jogadores necessários para transmitir</strong> ao vazio, no site, e apagar a transmissão de teste do canal, no YouTube Studio.</details>
