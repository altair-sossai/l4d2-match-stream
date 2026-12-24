# Teste ponta a ponta

[← O que foi testado](01-o-que-foi-testado.md) · [Início](../README.md) · Próximo: [Pontos de atenção →](../06-pontos-de-atencao.md)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** em 2026-12-23, na máquina real, o contêiner abriu o jogo de verdade, entrou num servidor de teste em ZoneMod, capturou tela e som, e entregou o vídeo a um servidor RTMP local **63 segundos depois**; esta página é o roteiro para repetir o teste e conferir cada resultado.

Este é o teste em que quase tudo é de verdade: a imagem, a Steam, o jogo, a placa de vídeo, a captura, o atraso, o plugin da câmera. Só duas peças são substitutas, as mesmas do [teste de contêiner](01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos): o site e o YouTube.

| O teste prova | O teste **não** prova |
|---|---|
| O programa detecta a partida e abre o jogo | A API do YouTube (o destino foi um servidor RTMP local) |
| O jogo entra no servidor como espectador, desenhado pela placa | Duas transmissões ao mesmo tempo |
| A câmera acompanha um jogador | Muitas horas seguidas |
| O vídeo chega em H.264 1280x720 com o som do jogo em AAC 48 kHz | O site de verdade (o estado ao vivo foi um arquivo escrito à mão) |
| O atraso de um minuto existe de fato | |
| No fim da partida: a captura para, o jogo fecha, a fila esvazia | |

## A montagem

```mermaid
flowchart LR
    subgraph maq["Máquina de transmissão (Ubuntu Server 24.04, GTX 1060)"]
        HUB["hub<br/>busybox httpd<br/>um arquivo JSON no caminho da API"]
        ST["stream<br/>a imagem construída do código atual<br/>Steam + jogo + ffmpeg"]
        RT["rtmp<br/>mediamtx"]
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
| `hub` | Substituta | Diz ao programa "há uma partida neste endereço" |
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
mkdir -p ~/e2e/hub/api/v1/servers
cd ~/e2e
```

Crie `playing.json`, no formato de [`tests/container/fixtures/playing.json`](../../tests/container/fixtures/playing.json). A única diferença que importa é o `address`, que aponta para o servidor de jogo de teste:

```json
{
  "server": { "publicId": "servidor-test", "name": "Servidor de teste (fictício)", "address": "<ip-do-servidor-de-teste>:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "maxPlayers": 30, "players": 4 },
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

| Campo | O programa usa? | Para quê |
|---|---|---|
| `server.address` | Sim | O endereço do `+connect` |
| `server.state` | Sim | Só `Online` conta como partida |
| `server.name`, `server.campaign` | Sim | O título da transmissão |
| `survivors[].isBot`, `infected[].isBot` | Sim | Contar os jogadores humanos |
| O resto (`publicId`, `map`, `players`, `name`, `isAdmin`, `spectators`) | Não | Estão lá porque a API de verdade os devolve |

Repare: o arquivo diz **quatro** humanos, e o servidor de teste tem **um**. O programa acredita no site; ele não confere com o servidor de jogo. É isso que permite testar com uma pessoa só.

Comece **sem partida**:

```bash
cp empty.json hub/api/v1/servers/servidor-test
```

O arquivo servido não tem extensão: o caminho dele dentro de `hub/` é igual ao caminho da API.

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
      - "1936:1935"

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
      Stream__Hub__ServerPublicId: servidor-test
      Stream__Hub__PollInterval: "00:00:05"
      Stream__Match__MinimumPlayers: "4"
      Stream__Match__StartAfter: "00:00:05"
      Stream__Match__StopAfter: "00:00:20"
      Stream__Broadcast__Kind: Rtmp
      Stream__Broadcast__Delay: "00:01:00"
      Stream__Broadcast__RtmpUrl: rtmp://rtmp:1935/live/servidor-test
    volumes:
      - steam-home:/home/stream

volumes:
  steam-home:
    name: deploy_servidor-1-home
    external: true
```

| Trecho | De onde veio | Por quê |
|---|---|---|
| `rtmp` e `hub` | `tests/container` | Os dois substitutos |
| `shm_size`, `runtime`, `security_opt` | `deploy/docker-compose.yml` | O que a Steam e a placa exigem ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#5-o-compose-de-produção)) |
| As variáveis `Stream__...` | As configurações de `tests/container/appsettings.json`, escritas como variáveis | O `appsettings.json` da imagem fica intacto: jogo de verdade, NVENC, 60 quadros por segundo |
| `Stream__Match__StopAfter: "00:00:20"` | O valor do teste de 2026-12-23 | Para o fim da partida ser visto em segundos, e não em 5 minutos |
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
| 23:11:51 | `A match started on ...` e `The game was started to join ...` | O programa decidiu que há partida e abriu o jogo | Depois de ler o JSON (a cada 5 s) e de ver jogadores suficientes por `StartAfter` (5 s) |
| 23:12:08 | `The broadcast "..." started. It reaches the viewers 00:01:00 late.` e `The capture was started.` | O jogo estava dentro do servidor; a captura começou | **17 s**: a primeira conferência acontece 15 s depois de abrir o jogo (`CheckInterval`), e a pergunta `status` escuta a resposta por 2 s |
| 23:13:11 | `The stream was opened.` | O primeiro segmento foi enviado ao servidor RTMP | **63 s**: o primeiro segmento, de 2 s, precisa ficar completo; depois espera os 60 s do atraso |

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
| **25 s** depois | `The capture was stopped.`, `The game was closed.` e `The match ended. The broadcast goes on until what was captured is sent.` | O programa leu o JSON vazio (até 5 s) e esperou `StopAfter` (20 s) para ter certeza. Parou a captura e fechou o jogo |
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
cd <pasta-do-repositório>/deploy
docker compose up -d servidor-1
```

O `down` remove os três contêineres do teste. O volume, por ser `external`, fica intacto: a Steam e o jogo continuam lá para a produção.

## Os problemas que o teste revelou

Os quatro só apareceram com o jogo de verdade. Nenhum teste anterior os pegaria.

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

2. Mude o atraso para 30 s (`Stream__Broadcast__Delay: "00:00:30"`), repita os passos 5 e 6 e confira que os dois números mudam juntos: o fluxo abre cerca de 33 s depois da captura, e o relógio do quadro recebido fica cerca de 33 s atrás.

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
   <details><summary>Resposta</summary>Fora de um modo de partida, o jogo expulsa todos com "All players idle" quando os únicos humanos são espectadores, e a conta de transmissão é sempre espectadora. No ZoneMod isso não acontece.</details>

7. O que este teste deixou sem provar?
   <details><summary>Resposta</summary>A API do YouTube contra o serviço real, duas transmissões simultâneas, o uso por muitas horas e o site de verdade como fonte do estado ao vivo.</details>
