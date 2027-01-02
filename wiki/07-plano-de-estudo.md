# Plano de estudo

[← Pontos de atenção](06-pontos-de-atencao.md) · [Início](README.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** oito etapas, na ordem em que as coisas dependem umas das outras, para você sair de "sei C#" e chegar a "sei explicar cada peça desta transmissão, do pedido ao site até o vídeo no YouTube".

## Como usar este plano

- **Tempo estimado:** 17 a 20 horas no total. Cada etapa cabe em uma ou duas sessões.
- **Ordem:** as etapas 1 e 2 são a base de todas. Da 3 à 7, cada uma se apoia nas anteriores, mas dá para pular a 7 (plugins) se o seu interesse for só o programa e o contêiner. A 8 fecha tudo.
- **Cada etapa tem quatro partes:** o **objetivo** (o que você deve conseguir fazer no fim), a **leitura** (marque os `- [ ]`), a **prática** (comandos que rodam de verdade e exercícios com o código aberto) e o **teste de compreensão** (responda antes de abrir a resposta).
- **O que você precisa ter:** o repositório clonado e o SDK do .NET 11 para as etapas 1, 5 e 6. Docker (sem placa NVIDIA, sem Steam e sem o jogo) para as práticas das etapas 2 a 5, que usam a montagem de teste de [`tests/container`](../tests/container). A máquina real só é necessária na etapa 8, e só se você for operá-la.

```mermaid
flowchart LR
    E1["Etapa 1: Panorama"] --> E2["Etapa 2: Contêineres"]
    E2 --> E3["Etapa 3: Tela, som e placa"]
    E3 --> E4["Etapa 4: Steam e o jogo"]
    E4 --> E5["Etapa 5: Vídeo e atraso"]
    E5 --> E6["Etapa 6: O programa"]
    E1 --> E7["Etapa 7: Plugins"]
    E6 --> E8["Etapa 8: Operação, testes e riscos"]
    E7 --> E8
```

> **A montagem de teste.** Várias práticas usam [`tests/container`](../tests/container), com um jogo de mentira que responde ao `status` e ao `getpos`, as duas perguntas que o programa fazia antes de ir ao ar. Em 2026-12-24, com o programa daquele dia, ela foi rodada até o começo da captura. Desde a noite de 2026-12-25 o programa pergunta também `name` e espera a posição mudar, ou 1 minuto: com a posição fixa do jogo de mentira, pela leitura do código, a transmissão do teste começa 1 minuto mais tarde do que antes, e a montagem não foi rodada com a regra nova. Desde 2026-12-25 o estado ao vivo de mentira traz também o modo de partida (`configuration`), que o detector passou a exigir. O site de mentira dela não serve as partidas: ali o título nunca ganha placar ([Pontos de atenção, item 21](06-pontos-de-atencao.md#21-o-teste-de-contêiner-não-exercita-o-título-com-placar)).

> ⚠️ **Atenção.** Em todas as etapas vale a mesma leitura crítica: quando uma página diz "**não testado**", o que vem depois é o que o código pretende fazer, não o que alguém viu acontecer. A lista está em [Pontos de atenção](06-pontos-de-atencao.md#5-o-que-não-foi-testado).

> **O estado em 2026-12-25.** A primeira live de verdade no YouTube aconteceu na manhã desse dia, em produção, e funcionou do começo ao fim ([O que foi testado](05-testes/01-o-que-foi-testado.md)). Ela também mostrou defeitos, e as correções estão no código que você vai ler (`+mat_queue_mode 0` nos argumentos de abertura do jogo, a condição do modo de partida no detector, o prazo renovado no diretor, o plugin da câmera 1.4.0). As correções foram publicadas nesse dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`); o plugin da câmera `1.4.0` chegou aos servidores de jogo à tarde, e depois a `1.5.0` (pull request #9), que o servidor de produção carregou (visto em `sm plugins list`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do ready-up ficou escondido; a transmissão encerrou sozinha. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o relato](05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Houve um segundo teste em produção, das 15:22 às 15:36, com a imagem que a própria máquina buscou ([o relato](05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)), e, no fim da tarde, duas revisões de código, cujas correções (o plugin da câmera 1.5.1 entre elas) estão no código que você vai ler e ainda não foram vistas em produção ([as revisões](05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)). Ao estudar, separe sempre as duas coisas: o que o código faz e o que a produção já mostrou.

> **O deploy saiu deste repositório em 2026-12-25.** O workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados: não há mais o que ler deles aqui. Quem busca a imagem nova é a própria máquina, por uma automação de um repositório privado do dono do projeto (desde 2026-12-31, um temporizador da máquina), que esta wiki descreve só em linhas gerais. Na etapa 8 você estuda o porquê e o arranjo novo pela página [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md).

---

## Etapa 1 — Panorama (1 h 30)

**Objetivo.** Explicar a alguém, em dois minutos e sem olhar nada, o que o projeto faz, por que existe o atraso e quais são as peças.

**Leitura**

- [ ] [Início da wiki](README.md), até "Trilhas por objetivo"
- [ ] [O projeto](01-visao-geral/01-o-projeto.md)
- [ ] [Arquitetura](01-visao-geral/02-arquitetura.md)
- [ ] [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md) (uma leitura corrida; você volta a ela na etapa 6)
- [ ] [Glossário](01-visao-geral/04-glossario.md) (só passe os olhos; é para consulta)

**Prática**

- [ ] Rode os testes e confira o número:

  ```bash
  dotnet test
  ```

  Esperado: `Passed: 370` (são 370 testes, medidos em 2027-01-02; eram 350 em 2026-12-31, no código desta revisão, e 204 com o código da `main` no fim da noite de 2026-12-25. Esse dia trouxe 61: os dos addons e das fontes, o do ajuste da regra de reentrada, os 19 do aviso do vídeo no ar, os 10 do pedido de incorporação e os 8 da regra que espera o jogo desenhar a partida; eram 143 depois da revisão de código da tarde desse dia, que trouxe um; eram 142 depois das correções desse dia, que trouxeram dois testes e foram publicadas no mesmo dia; eram 140 depois da revisão de organização e da segunda revisão, as duas publicadas em 2026-12-24, e 128 antes delas; se o seu for outro, os testes mudaram depois desta página).
- [ ] Abra [`src/L4D2MatchStream`](../src/L4D2MatchStream) e leia só os **nomes** das pastas e dos arquivos. Para cada pasta, diga em uma frase o que deve haver ali. Confira com o diagrama "Dentro do programa" da [Arquitetura](01-visao-geral/02-arquitetura.md#dentro-do-programa).
- [ ] Sem olhar, desenhe no papel o diagrama "O que roda onde". Compare.

**Teste de compreensão**

1. O que é *ghosting* e por que um anti-cheat não resolve?
   <details><summary>Resposta</summary>É usar a transmissão para ver onde o outro time está. Não altera o jogo nem o computador de ninguém: é só abrir a live. A defesa é o público ver o que já passou, daí o atraso.</details>
2. Quais são as quatro peças e em quantos repositórios elas estão?
   <details><summary>Resposta</summary>O L4D2 Match Stream (programa, imagem, plugin da câmera), o site, os plugins do site e a configuração dos servidores (ZoneMod). Três repositórios: os plugins do site moram no repositório do site.</details>
3. Qual é o único dado que liga o lado do programa ao lado dos plugins?
   <details><summary>Resposta</summary>O SteamID64 da conta de transmissão, cadastrado no site. O plugin o lê; o programa nem o conhece: usa a conta logada na Steam do volume.</details>

---

## Etapa 2 — Contêineres e Docker (2 h)

**Objetivo.** Ler o `Dockerfile` e o Compose do projeto e dizer o que cada linha faz; explicar por que três travas de segurança foram desligadas.

**Leitura**

- [ ] [Contêineres e Docker](02-fundamentos/01-conteineres-e-docker.md)
- [ ] [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) (as partes do `Dockerfile` e do Compose; `entrypoint.sh` e `game.sh` ficam para as etapas 3 e 4)
- [ ] [Pontos de atenção, item 1](06-pontos-de-atencao.md#1-o-isolamento-do-contêiner-foi-afrouxado)
- [ ] Os arquivos: [`Dockerfile`](../Dockerfile) e [`deploy/docker-compose.yml`](../deploy/docker-compose.yml)

**Prática**

- [ ] Veja o Compose "por extenso", com o bloco comum (`<<: *stream`) já copiado para cada serviço. Os dois arquivos `.env` precisam existir. No computador de desenvolvimento, copie o exemplo (eles ficam fora do git; o `-n` não sobrescreve um arquivo que já exista, como os da máquina real, que têm segredos):

  ```bash
  cd deploy
  cp -n server.env.example servidor-1.env
  cp -n server.env.example servidor-2.env
  docker compose config
  ```

  Ache na saída: as três linhas de `security_opt`, o `runtime`, as duas portas presas a `127.0.0.1` e os dois volumes.
- [ ] Construa a imagem de teste e suba a montagem sem jogo (a primeira vez demora: baixa o Ubuntu, a Steam e o VirtualGL):

  ```bash
  cd tests/container
  docker compose up --build
  ```

- [ ] Com ela no ar, em outro terminal, liste os processos do contêiner e identifique cada um na tabela "Dentro do contêiner" da Arquitetura:

  ```bash
  docker compose top stream
  ```

- [ ] No `Dockerfile`, ache: onde o usuário deixa de ser root; onde o volume é declarado; qual é o primeiro processo.

**Teste de compreensão**

1. Qual a diferença entre imagem, contêiner e volume neste projeto?
   <details><summary>Resposta</summary>A imagem é uma só, publicada pela pipeline, sem jogo e sem conta. Cada servidor de jogo tem um contêiner criado dela. Cada contêiner tem um volume (<code>/home/stream</code>) com o login da Steam e o jogo, que sobrevive quando o contêiner é recriado.</details>
2. Por que a imagem tem dois `FROM`?
   <details><summary>Resposta</summary>É uma construção em duas fases. A primeira (<code>dotnet/sdk</code>) compila o programa. A segunda (<code>ubuntu:24.04</code>) é a imagem final, que recebe só o resultado da compilação e o runtime do .NET. O SDK não vai para a imagem final.</details>
3. O que faz `"127.0.0.1:6081:6080"` e por que não `"6081:6080"`?
   <details><summary>Resposta</summary>Publica a porta 6080 do contêiner como 6081 na máquina, respondendo só no endereço local. Sem o <code>127.0.0.1</code>, qualquer computador da rede alcançaria a tela remota.</details>
4. Qual mensagem a Steam mostrava sem as opções de `security_opt`, e por quê?
   <details><summary>Resposta</summary>"Steam now requires user namespaces to be enabled". A Steam nova roda dentro de um contêiner próprio e precisa criar <i>user namespaces</i>; o Ubuntu 24.04 restringe isso e o perfil padrão do Docker bloqueia <code>mount</code>.</details>

---

## Etapa 3 — Tela, som e placa de vídeo (2 h)

**Objetivo.** Explicar como um jogo abre uma janela numa máquina sem monitor, de onde vem o som que o `ffmpeg` grava e como a placa de vídeo chega a um programa de 32 bits dentro de um contêiner.

**Leitura**

- [ ] [Tela virtual, som e tela remota](02-fundamentos/02-tela-virtual-som-e-tela-remota.md)
- [ ] [Placa de vídeo no contêiner](02-fundamentos/03-placa-de-video-no-conteiner.md)
- [ ] [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) (agora a parte do `entrypoint.sh`)
- [ ] O arquivo: [`deploy/docker/entrypoint.sh`](../deploy/docker/entrypoint.sh)

**Prática**

- [ ] Com a montagem de teste no ar e a "partida" ativa, tire uma foto da tela virtual e traga para o seu computador:

  ```bash
  cd tests/container
  docker compose exec stream ffmpeg -loglevel error -f x11grab -video_size 1280x720 -i :0 -frames:v 1 -y /tmp/tela.png
  docker compose cp stream:/tmp/tela.png .
  ```

  Abra `tela.png`: são as engrenagens do `glxgears`, o substituto do jogo. Ninguém ligou um monitor. (Desde 2026-12-24 a tela virtual tem 1920x1080; o comando fotografa só o retângulo de 1280x720 do canto superior esquerdo, o mesmo que o teste de contêiner captura.)
- [ ] No `entrypoint.sh`, ache: o laço que espera a tela ficar pronta (e quanto tempo ele espera no máximo); as duas linhas que criam o dispositivo de som falso; a condição que liga a tela remota.
- [ ] No `Dockerfile`, liste os pacotes que terminam em `:i386` e explique, com as suas palavras, por que estão ali.
- [ ] (Só na máquina real.) Durante uma transmissão, rode `nvidia-smi` na máquina e ache o jogo e o `ffmpeg` na lista de processos.

**Teste de compreensão**

1. Qual a diferença entre `Xvfb` e VNC?
   <details><summary>Resposta</summary><code>Xvfb</code> é a tela (na memória, sempre ligada). VNC é um jeito de olhar essa tela de fora; só liga quando <code>VNC_PASSWORD</code> está definida.</details>
2. O que é `stream.monitor`?
   <details><summary>Resposta</summary>É a "saída de gravação" do dispositivo de som falso <code>stream</code>. O jogo toca em <code>stream</code>; o <code>ffmpeg</code> grava de <code>stream.monitor</code> exatamente o que foi tocado.</details>
3. Por que a Steam roda sem VirtualGL e o jogo roda com?
   <details><summary>Resposta</summary>O cliente novo da Steam (64 bits) morre sob <code>vglrun</code>, com tela preta. Ele não precisa da placa. O jogo precisa: sem VirtualGL, desenhava por software, com o processador a cerca de 270%.</details>
4. O que o `mode = "legacy"` do NVIDIA Container Toolkit resolveu?
   <details><summary>Resposta</summary>No modo padrão, o contêiner não recebia as bibliotecas de 32 bits do driver, e o jogo é um programa de 32 bits. No modo <code>legacy</code>, com <code>runtime: nvidia</code> no Compose, elas chegam.</details>

---

## Etapa 4 — A Steam e o jogo no Linux (2 h)

**Objetivo.** Contar a história de como o jogo passou a abrir no contêiner (cada problema e a sua solução) e explicar como o programa conversa com o jogo.

**Leitura**

- [ ] [Steam e o jogo no Linux](02-fundamentos/04-steam-e-o-jogo-no-linux.md)
- [ ] [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) (a parte do `game.sh`)
- [ ] [Cliente do jogo](03-codigo/03-cliente-do-jogo.md)
- [ ] Os arquivos: [`deploy/docker/game.sh`](../deploy/docker/game.sh) e [`GameClient.cs`](../src/L4D2MatchStream/Game/GameClient.cs)

**Prática**

- [ ] Fale com a porta de console na mão, como o programa faz. Com a montagem de teste no ar e a "partida" ativa:

  ```bash
  cd tests/container
  docker compose exec stream bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo status >&3; head -n 1 <&3'
  ```

  A resposta é `hostname: stand-in`: é o que o substituto do jogo devolve, e é o primeiro dos dois textos que `StateAsync` procura. Troque `status` por `getpos` e repita: vem `setpos 100.000000 200.000000 300.000000;setang ...`, o segundo texto. Com os dois, o programa concluía `Playing` na hora. Desde a noite de 2026-12-25 ele espera também a posição **mudar**, ou 1 minuto (`GameDrawTimeout`): com a posição fixa do substituto, pela leitura do código, o `Playing` só vem depois desse minuto. O teste de contêiner não foi rodado de novo com a regra nova.
- [ ] Leia [`tests/container/stand-in-game.py`](../tests/container/stand-in-game.py) (28 linhas). Liste o que um "jogo" precisa fazer para o programa acreditar nele. Depois abra [`GameClient.cs`](../src/L4D2MatchStream/Game/GameClient.cs), ache `StateAsync` e responda: qual resposta do script leva o programa a concluir `Playing`? Em que estado o programa ficaria se o script respondesse `setpos 0.000000 0.000000 0.000000`, ou não respondesse ao `getpos`?
- [ ] Rode os testes do cliente do jogo e leia os quatro nomes como a definição dos três estados:

  ```bash
  dotnet test --filter "FullyQualifiedName~GameClientTests"
  ```

  Esperado: `Passed: 4`.
- [ ] Em [`deploy/docker/appsettings.json`](../deploy/docker/appsettings.json), separe os argumentos do jogo em três grupos: janela, console e rede. Diga qual problema cada argumento de rede resolve.
- [ ] No `game.sh`, ache as duas mensagens de erro e diga o que falta instalar em cada caso.

**Teste de compreensão**

1. Por que o programa não pede à Steam para abrir o jogo?
   <details><summary>Resposta</summary>Pela Steam, o jogo abortava dentro do contêiner dela; depois parava numa janela "Processing Vulkan shaders" esperando um clique; e desenhava por software. Aberto direto pelo <code>stream-game</code>, nada disso acontece.</details>
2. Se o jogo é aberto direto, por que a Steam ainda precisa estar aberta?
   <details><summary>Resposta</summary>Porque é ela que tem o login. O jogo é iniciado com <code>-steam</code> e <code>SteamAppId=550</code> e depende do cliente aberto e logado para entrar no servidor com a conta.</details>
3. O que é o Steam Linux Runtime 1.0 e onde ele fica?
   <details><summary>Resposta</summary>Um conjunto de bibliotecas antigas de 32 bits que o jogo espera (libpng12, libgcrypt11, gtk2...). A Steam o instala junto com o jogo, em <code>steamapps/common/SteamLinuxRuntime/steam-runtime</code>; o <code>game.sh</code> roda o jogo pelo <code>run.sh</code> dele.</details>
4. Como o programa fecha o jogo?
   <details><summary>Resposta</summary>Manda <code>quit</code> pela porta de console, espera até 10 s e mata o que sobrar com o nome de processo configurado (<code>hl2_linux</code>).</details>

---

## Etapa 5 — Vídeo: captura, segmentos, atraso e envio (3 h)

**Objetivo.** Ler as duas linhas de comando do `ffmpeg` e explicar cada argumento; explicar, com o código aberto, por que nenhum segmento sai antes de um minuto.

**Leitura**

- [ ] [ffmpeg, captura e segmentos](02-fundamentos/05-ffmpeg-captura-e-segmentos.md)
- [ ] [RTMP, YouTube e OAuth](02-fundamentos/06-rtmp-youtube-e-oauth.md)
- [ ] [Captura](03-codigo/04-captura.md)
- [ ] [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) ⭐ (a página mais importante do projeto)
- [ ] [Transmissões: YouTube e RTMP](03-codigo/06-transmissoes-youtube-e-rtmp.md)

**Prática**

- [ ] Rode os testes da fila e leia cada um como uma frase sobre o atraso:

  ```bash
  dotnet test --filter "FullyQualifiedName~SegmentQueueTests"
  ```

  Esperado: `Passed: 6`. Os nomes dizem a regra: `TheNewestFileIsStillBeingWritten`, `ASegmentIsHeldForTheWholeDelay`, `TheDelayCountsFromTheMomentTheSegmentWasComplete`...
- [ ] Veja a fila crescer. Com a montagem de teste no ar, logo depois de `The capture was started.`, repita algumas vezes:

  ```bash
  cd tests/container
  docker compose exec stream ls /var/lib/match-stream/buffer
  ```

  A lista cresce por um minuto e depois fica estável, com cerca de 30 arquivos: a cada 2 s entra um e sai outro.
- [ ] Assista ao resultado e meça o atraso pelo relógio escrito no vídeo:

  ```bash
  ffplay rtmp://localhost:1936/live/servidor-test
  ```

- [ ] Monte no papel as duas linhas de comando do `ffmpeg` a partir de `CaptureEncoder.Start`, `DelayedPublisher.OutputAsync`, [`AppConsts.Capture.cs`](../src/L4D2MatchStream/AppConsts.Capture.cs) e [`deploy/docker/appsettings.json`](../deploy/docker/appsettings.json). Confira com a [jornada, passos 6 e 9](01-visao-geral/03-jornada-de-uma-transmissao.md#passo-6--nasce-a-transmissão-e-começa-a-captura-231208).
- [ ] Em [`YouTubeBroadcastServiceTests.cs`](../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs), liste as chamadas que o programa faz ao YouTube para começar uma live, para mudar o título e a descrição e para encerrar.

**Teste de compreensão**

1. Por que cada segmento precisa começar com um quadro-chave?
   <details><summary>Resposta</summary>Porque um quadro-chave se decodifica sozinho. Um segmento que começasse no meio de uma sequência dependeria de quadros do arquivo anterior. Por isso <code>-force_key_frames</code> força um a cada <code>SegmentSeconds</code>.</details>
2. Por que o arquivo mais novo da pasta não entra na fila?
   <details><summary>Resposta</summary>Porque o <code>ffmpeg</code> ainda está escrevendo nele. <code>Accept</code> considera prontos todos menos o último, até a captura ser dada como encerrada (<code>finished</code>).</details>
3. O que `-c copy` significa no envio, e o que isso diz sobre o custo do atraso?
   <details><summary>Resposta</summary>Que o vídeo e o som não são recodificados, só reempacotados de MPEG-TS para FLV. O atraso custa disco (cerca de 46 MB por minuto a 6000 kbit/s; cerca de 91 MB a 12000, o padrão do site), não processador nem placa.</details>
4. Por que o som vem antes do vídeo nos argumentos da captura?
   <details><summary>Resposta</summary>Com o vídeo antes, o <code>ffmpeg</code> duplicava e descartava cerca de 20% dos quadros. Com o som antes e <code>-thread_queue_size 1024</code> em cada entrada, zero duplicados a 60 quadros por segundo.</details>
5. Qual a diferença entre a chave de stream e a live, na API do YouTube?
   <details><summary>Resposta</summary>A chave de stream (<code>liveStream</code>) é o ponto de envio, reaproveitado, um por servidor de jogo, achado no canal pelo nome, que é o identificador público do servidor. A live (<code>liveBroadcast</code>) é o evento que o público abre, criado a cada partida. Uma chamada liga as duas. Contra o serviço real, tudo isso funcionou pela primeira vez em 2026-12-25, na primeira live de verdade, com uma transmissão; duas ao mesmo tempo foram vistas em 2026-12-26.</details>

---

## Etapa 6 — O programa .NET (3 h)

**Objetivo.** Seguir uma sessão inteira pelo código, de `Program.cs` ao `Draining`, e prever o que o programa faz em cada situação de "E se...?".

**Leitura**

- [ ] [Um worker em .NET](02-fundamentos/08-dotnet-worker.md)
- [ ] [Índice do código](03-codigo/README.md)
- [ ] [Inicialização e configuração](03-codigo/01-inicializacao-e-configuracao.md)
- [ ] [Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md)
- [ ] [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) ⭐
- [ ] [Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md)
- [ ] [Addons e fontes](03-codigo/13-addons-e-fontes.md) (uma peça à parte: o segundo serviço em segundo plano)
- [ ] [A HUD da transmissão](03-codigo/14-hud-da-transmissao.md) (do servidor de jogo ao vídeo, com imagens)
- [ ] [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md), agora devagar, com [`StreamDirector.cs`](../src/L4D2MatchStream/Sessions/StreamDirector.cs) aberto ao lado

**Prática**

- [ ] Rode os testes do detector e do diretor:

  ```bash
  dotnet test --filter "FullyQualifiedName~MatchDetectorTests"
  dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
  ```

  Esperado: `Passed: 13` e `Passed: 56` (contados no código dos testes em 2026-12-25, não numa execução registrada aqui; eram 12 e 55 até 2026-12-24). Os dois testes novos são `AServerThatHasNotLoadedItsMatchModeHasNoMatch` e `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`.
- [ ] Rode os testes do título e da descrição. Os de `BroadcastWriterTests` dizem **o que** é escrito; os de `BroadcastJournalTests`, **quando**:

  ```bash
  dotnet test --filter "FullyQualifiedName~BroadcastWriterTests"
  dotnet test --filter "FullyQualifiedName~BroadcastJournalTests"
  ```

  Esperado: `Passed: 8` em cada um. Ache o teste que prova que o placar chega ao título tão atrasado quanto o vídeo.
- [ ] Em `GoLiveAsync`, ache a linha que decide o atraso (`delay = current.Delay();`) e siga a chamada até [`BroadcastPlan`](../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs). De onde vem o número, e entre quais limites ele fica? No mesmo arquivo, ache os limites do vídeo.
- [ ] No começo de `TickAsync`, ache as duas perguntas ao site. Qual delas leva a chave de transmissão? De quanto em quanto tempo cada uma se repete, e o que muda enquanto o site ainda não respondeu nenhuma vez?
- [ ] Abra [`Plans.cs`](../tests/L4D2MatchStream.Tests/Fakes/Plans.cs) e `MatchDetectorTests`. Ache o teste que prova que desligar a transmissão no site encerra a partida **depois** da espera, e não na hora.
- [ ] Em [`MatchDetector.cs`](../src/L4D2MatchStream/Matches/MatchDetector.cs), ache a condição que entrou em 2026-12-25 (`live.Server.Configuration`). Em [`Servers.cs`](../tests/L4D2MatchStream.Tests/Fakes/Servers.cs), compare `Live` com `LiveWithoutMatchMode`. O que a primeira live de verdade mostrou que levou a essa condição? Confira com o [passo 2 da jornada](01-visao-geral/03-jornada-de-uma-transmissao.md#passo-2--o-detector-decide-que-é-uma-partida).
- [ ] Em `StartingAsync`, ache a linha que renova o prazo (`deadline = now + gameSettings.StartTimeout;`). Leia o teste `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` e diga, passo a passo, o que ele faz com o relógio, com o YouTube de mentira e com o jogo de mentira.
- [ ] Para cada seção ["E se...?"](01-visao-geral/03-jornada-de-uma-transmissao.md#e-se) da jornada, abra o teste citado em [`StreamDirectorTests.cs`](../tests/L4D2MatchStream.Tests/Sessions/StreamDirectorTests.cs) e ache: o que o teste prepara, quanto tempo ele faz passar e o que afirma.
- [ ] Leia [`DirectorScenario.cs`](../tests/L4D2MatchStream.Tests/Sessions/DirectorScenario.cs). Explique como um teste faz "passar" 3 minutos em milissegundos.
- [ ] Sem olhar a wiki, monte a tabela "estado → o que existe → o que faz sair dele" para `Idle`, `Starting`, `Live` e `Draining`. Confira com a jornada.
- [ ] Exercício de leitura: em `LiveAsync` e em `WatchGameAsync`, que ele chama, por que existem duas variáveis de tempo (`nextCheck` e `nextJoin`) e não uma?

**Teste de compreensão**

1. O que acontece se `TickAsync` lança uma exceção?
   <details><summary>Resposta</summary>O <code>StreamWorker</code> a captura, registra <code>The broadcast step failed and will be tried again.</code> e segue o laço. O estado não muda; o passo seguinte tenta de novo.</details>
2. Por que o programa usa `TimeProvider` em vez de `DateTime.UtcNow`?
   <details><summary>Resposta</summary>Para os testes controlarem o relógio. Com <code>FakeTimeProvider</code>, um teste avança o tempo por comando e confere regras de 1, 3 ou 5 minutos sem esperar.</details>
3. Por que `AddEnvironmentVariables()` é chamado depois de `AddJsonFile(...)` em `Program.cs`?
   <details><summary>Resposta</summary>Porque a última fonte adicionada ganha. Assim o <code>.env</code> de cada servidor vence o arquivo da imagem.</details>
4. A resposta do site é `null`. O detector trata isso como o quê? Qual a consequência depois de 5 minutos?
   <details><summary>Resposta</summary>Como "sem jogadores". Depois do tempo de terminar do plano (<code>StopAfterSeconds</code>, 300 s por padrão) seguidos, a partida é dada como encerrada e a live é drenada e fechada, mesmo que a partida continue.</details>
5. A resposta do exercício de leitura: por que `nextCheck` e `nextJoin`?
   <details><summary>Resposta</summary><code>nextCheck</code> marca a ronda (a cada 15 s). <code>nextJoin</code> marca quando é permitido <b>tentar entrar de novo</b>: uma conferência de tolerância quando o jogo cai mas está aberto, e 90 s entre duas tentativas. Com uma variável só, ou o programa mandaria <code>connect</code> a cada 15 s, ou conferiria a captura só a cada 90 s.</details>

---

## Etapa 7 — SourceMod e os plugins (3 h)

**Objetivo.** Ler os três grupos de plugins e explicar como a conta de transmissão é reconhecida, dirigida, protegida e ignorada.

**Leitura**

- [ ] [SourceMod e SourcePawn](02-fundamentos/07-sourcemod-e-sourcepawn.md)
- [ ] [Plugin da câmera](03-codigo/09-plugin-stream-camera.md)
- [ ] [Conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md)
- [ ] [Plugins que ignoram a conta](03-codigo/11-plugins-que-ignoram-a-conta.md)
- [ ] [Pontos de atenção, item 4](06-pontos-de-atencao.md#4-o-que-ainda-tira-a-conta-do-servidor)
- [ ] O arquivo: [`l4d2_stream_camera.sp`](../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) (616 linhas na versão 1.6.0, de 2026-12-27; eram 590 na 1.5.2, da noite de 2026-12-25; eram 574 na 1.5.1, 566 na 1.5.0 e 339 na 1.4.0, as três do mesmo dia, e 263 na 1.3.0; a 1.5.0 é a que o servidor de produção carregou na tarde de 2026-12-25), de ponta a ponta

**Prática**

- [ ] No `l4d2_stream_camera.sp`, ache um exemplo de cada: uma ConVar sendo criada, um temporizador que se repete, uma chamada à native de outro plugin, a checagem de que a biblioteca do outro plugin existe.
- [ ] Siga `Director_Timer` linha a linha e escreva, em português, o que acontece a cada segundo com a conta.
- [ ] Siga `OnGameFrame` e `StayBehind` (da versão 1.4.0) e escreva o que acontece **a cada frame** com a conta em terceira pessoa. Por que isso não podia ficar no temporizador de 1 s? O que `Watch` muda para a câmera ir de uma vez para trás de um jogador novo?
- [ ] Ache as duas ConVars novas da 1.4.0 (`stream_camera_third_person_pitch` e `stream_camera_hide_ready_panel`) no `.sp` e em [`stream_camera.cfg`](../plugins/left4dead2/cfg/stream_camera.cfg). Qual defeito da primeira live de verdade cada uma resolve?
- [ ] Em `RandomTarget`, descubra a ordem de preferência dos candidatos (time sorteado com humanos, o outro time com humanos, bots). O que acontece quando só há um candidato?
- [ ] Leia [`l4d2_broadcast_accounts.inc`](../plugins/left4dead2/addons/sourcemod/scripting/include/l4d2_broadcast_accounts.inc). O que muda no arquivo quando quem o inclui fez `#undef REQUIRE_PLUGIN` antes? Na mesma pasta estão os outros dois contratos que o plugin da câmera inclui, copiados como são de outros projetos: `caster_system.inc` (de CanadaRox e Forgetest) e, desde a 1.4.0, `readyup.inc` (de CanadaRox e Target). Os dois vêm do MoYu_Server_Stupid_Plugins, distribuído com o L4D2-Competitive-Rework, sob a GPL-3.0.
- [ ] Se você tem o compilador (`spcomp64` 1.12.0.7260), confira que o `.smx` versionado é o resultado do fonte:

  ```bash
  SPCOMP=/caminho/para/spcomp64 bash plugins/build.sh --check
  ```

  Esperado: `All 2 committed plugins match their sources.`

**Teste de compreensão**

1. O que a native `L4D2Broadcast_IsBroadcastAccount` responde para um cliente que acabou de conectar e ainda não foi confirmado pela Steam?
   <details><summary>Resposta</summary>Falso. Ela só responde verdadeiro depois de a Steam confirmar a conta do cliente; antes disso o SteamID não é confiável.</details>
2. O que quer dizer "biblioteca opcional" e por que os plugins foram escritos assim?
   <details><summary>Resposta</summary>O plugin usa a native se o <code>l4d2_broadcast_accounts</code> estiver carregado (<code>LibraryExists</code>, <code>OnLibraryAdded</code>/<code>OnLibraryRemoved</code>) e se comporta como antes se não estiver. Assim, um servidor sem transmissão não muda em nada.</details>
3. A conta recebe uma entrada de admin. Quais permissões ela ganha?
   <details><summary>Resposta</summary>Nenhuma. A entrada "Broadcast account" existe só para carregar a imunidade 101, maior que a de qualquer admin do site (máximo 100).</details>
4. Por que os plugins da transmissão (o da conta, o da câmera e, desde 2026-12-30, o da HUD) precisam estar na lista de plugins de cada modo de partida?
   <details><summary>Resposta</summary>Porque um modo de partida, ao carregar, descarrega todo plugin que não está na lista dele. Sem as linhas, a câmera e o reconhecimento da conta parariam justamente quando a partida competitiva começa, e a HUD do vídeo ficaria só com o texto dela.</details>
5. Por que o `spechud` e o `l4d2_fix_team_shuffle` deixaram de fazer a conta rodar `sm_spectate`?
   <details><summary>Resposta</summary>Para quem já é espectador, esse comando é ir ao time infectado e voltar. A conta tem de ficar parada nos espectadores.</details>

---

## Etapa 8 — Operação, testes e riscos (2 h)

**Objetivo.** Saber montar a máquina, fazer a primeira configuração, diagnosticar os problemas conhecidos e dizer, sem exagero para nenhum lado, o que o projeto já provou.

**Leitura**

- [ ] [Preparar a máquina](04-operacao/01-preparar-a-maquina.md)
- [ ] [Primeira configuração](04-operacao/02-primeira-configuracao.md)
- [ ] [Canal do YouTube](04-operacao/03-canal-do-youtube.md)
- [ ] [Runbook](04-operacao/04-runbook.md)
- [ ] [Pipelines](04-operacao/05-pipelines.md)
- [ ] [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md): [como é hoje](04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem), [por que o deploy saiu deste repositório](04-operacao/06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório) e [o que foi e o que não foi testado](04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado). A parte [como era até 2026-12-25](04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório) é história: os arquivos de que ela fala não existem mais
- [ ] A seção "Atualização" do [`README.pt.md`](../README.pt.md#atualização), na raiz do repositório
- [ ] [O que foi testado](05-testes/01-o-que-foi-testado.md)
- [ ] [Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md)
- [ ] [Pontos de atenção](06-pontos-de-atencao.md), inteira

**Prática**

- [ ] Refaça o fim de uma partida na montagem de teste e acompanhe pelo log o que a [jornada](01-visao-geral/03-jornada-de-uma-transmissao.md#passo-11--a-partida-acaba) descreve nos passos 11 a 13:

  ```bash
  cd tests/container
  cp fixtures/empty.json hub/api/v1/servers/servidor-test
  docker compose logs -f stream
  ```

  Depois, devolva a "partida": `cp fixtures/playing.json hub/api/v1/servers/servidor-test`. (Esse arquivo não está no git: o serviço `hub` o recria com uma partida a cada subida.)
- [ ] Leia [`.github/workflows/build.yml`](../.github/workflows/build.yml) e responda: em que situação a imagem é construída mas **não** publicada? Que mudanças não disparam a pipeline?
- [ ] Com as seções [Como é hoje](04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem) e [Como o script sabe que um servidor está no ar](04-operacao/06-deploy-por-pipeline.md#como-o-script-sabe-que-um-servidor-está-no-ar) abertas, responda: por que um runner do GitHub Actions deste repositório, instalado na máquina, era um risco? De onde a máquina tira o `docker-compose.yml` que roda, e por que não basta pegar o da `main`? O que acontece com um servidor que está no ar quando chega uma imagem nova? Por que se procura também o `ffmpeg`, e não só o jogo? (Os arquivos `deploy.yml` e `update.sh`, que este exercício mandava ler, foram apagados em 2026-12-25.)
- [ ] No papel: escreva os comandos para atualizar um servidor à mão e diga o que conferir antes do `docker compose up -d`. Confira com [Atualizar à mão](04-operacao/06-deploy-por-pipeline.md#atualizar-à-mão).
- [ ] O Compose que a máquina roda vem do commit de que a imagem foi construída, ou seja, da `main` deste repositório. Diga, em duas frases, o que isso exige da proteção da branch `main`. Confira com [Pontos de atenção, item 35](06-pontos-de-atencao.md#35-o-compose-que-a-máquina-roda-vem-da-main-deste-repositório).
- [ ] Escreva a sua lista de conferência para **uma live com o YouTube real**. Ela deve cobrir, no mínimo: a privacidade da live e os jogadores necessários (os dois na aba **Transmissão** do servidor, no site), se o site tem as três chaves do YouTube, como saber pelo log se o token não veio ou se a criação falhou, e o que olhar no canal depois. A primeira live de verdade aconteceu em 2026-12-25: compare a sua lista com o que ela mostrou, em [O que foi testado](05-testes/01-o-que-foi-testado.md).
- [ ] Liste os defeitos que a primeira live de verdade mostrou e, para cada um, diga: qual foi a causa, onde está a correção no código e até onde ela foi vista: no teste unitário, no servidor local, no contêiner da máquina, no teste de produção das 13:19 às 13:31 (um jogador, alguns minutos) ou numa partida inteira (nenhuma, ainda). Separe o que foi provado do que é hipótese. Confira com [Pontos de atenção](06-pontos-de-atencao.md).
- [ ] Escolha três linhas da tabela "O que observar em produção" e, para cada uma, diga qual comando você rodaria primeiro.
- [ ] (Só na máquina real.) Com "Transmitir as partidas deste servidor" **desligado** na aba **Transmissão** do servidor, no site, suba o contêiner e confirme no log que o jogo nunca é aberto. É a fase de preparação segura.
- [ ] No papel: liste o que existe no `.env` de um contêiner hoje e o que saiu dele em 2026-12-24. Para cada coisa que saiu, diga em qual tela do site ela está. Confira com [O projeto](01-visao-geral/01-o-projeto.md#9-as-configurações-e-as-chaves-moram-no-site).

**Teste de compreensão**

1. Para que serve deixar "Transmitir as partidas deste servidor" desligado no site?
   <details><summary>Resposta</summary>Para a fase de preparação: com a transmissão desligada, o detector nunca vê uma partida e o jogo nunca abre. Dá para subir o contêiner, fazer o login na Steam e instalar o jogo sem risco de uma live começar. Até 2026-12-24 esse freio era um mínimo de jogadores impossível, no <code>.env</code>.</details>
2. Quais são os passos da primeira configuração de um contêiner?
   <details><summary>Resposta</summary>Definir <code>VNC_PASSWORD</code> no <code>.env</code>; abrir um túnel SSH para a porta 6081; abrir <code>http://localhost:6081/vnc.html</code>; entrar na Steam (senha e Steam Guard digitados pela pessoa); instalar o jogo; tirar <code>VNC_PASSWORD</code>.</details>
3. O teste ponta a ponta de 2026-12-23 provou o quê, e não provou o quê?
   <details><summary>Resposta</summary>Provou, na máquina real: o jogo aberto pelo programa, a conta em espectador com a câmera num jogador, vídeo 1280x720 com som chegando 63 s atrasado a um servidor RTMP local, e o fim limpo (fila esvaziada, jogo fechado). Não provou: o YouTube real, duas lives ao mesmo tempo, uso por muitas horas, uma partida com dois times cheios. A segunda rodada, em 2026-12-24, acrescentou: a transmissão só começa com o mapa carregado, o atraso vindo do site, o título com o placar (só no log), os segredos fora do jogo, a chave fora do log e a recuperação de uma queda do destino. E continuou sem provar o YouTube real, duas lives e o workflow de deploy que este repositório tinha na época (ele rodou pela primeira vez na noite desse dia, depois do merge na <code>main</code>, e foi apagado em 2026-12-25). O YouTube real só foi provado depois, em 2026-12-25, na primeira live de verdade em produção, com um jogador; duas lives ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor.</details>
4. Onde você olha primeiro quando a live não entrou?
   <details><summary>Resposta</summary>No log do programa (<code>docker compose logs servidor-1</code>): há a linha <code>A match started on...</code>? Se não, o problema é a detecção (o site, a chave de transmissão, a transmissão desligada, o mínimo de jogadores ou, desde 2026-12-25, um servidor que ainda não carregou o modo de partida). Se há, o próximo é o <code>game.log</code> e as linhas de aviso.</details>
5. Qual é, na sua avaliação, o maior risco do projeto hoje? Justifique com um item de Pontos de atenção.
   <details><summary>Resposta</summary>Não há uma resposta única. Até 2026-12-24 uma candidata forte era a integração com o YouTube, que o programa nunca tinha usado de verdade; em 2026-12-25 a primeira live funcionou do começo ao fim, e o que resta dela é o que essa live não mostrou e ninguém viu depois: o YouTube recusando ou deixando de responder no meio de uma live (item 5; as duas lives ao mesmo tempo foram vistas em 2026-12-26). As candidatas fortes hoje: o isolamento afrouxado do contêiner, onde rodam programas de terceiros ao lado dos segredos do canal (itens 1 e 3; a herança dos segredos pela Steam e pelo jogo foi corrigida, o resto não); o Compose que a máquina roda, que vem da <code>main</code> deste repositório (item 35; o risco maior de antes, o runner próprio no repositório público, foi resolvido em 2026-12-25, item 22); e as correções de 2026-12-25, publicadas e vistas num teste de produção de um jogador e alguns minutos, mas ainda não numa partida inteira (o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa, item 34, continuam por ver). O que importa é a justificativa.</details>

---

## Depois das oito etapas

Você deve conseguir, sem consultar nada:

- [ ] desenhar as peças e dizer quem fala com quem, e por qual protocolo;
- [ ] contar uma transmissão do começo ao fim, com os quatro estados;
- [ ] explicar a regra do atraso apontando a linha do código;
- [ ] dizer onde mora cada configuração e cada segredo: na imagem, no `.env` ou no site;
- [ ] ler as duas linhas de comando do `ffmpeg`;
- [ ] dizer por que a Steam exigiu afrouxar o contêiner e o que isso custa;
- [ ] explicar como os plugins reconhecem, dirigem, protegem e ignoram a conta;
- [ ] listar o que não foi testado.

Se algum desses ainda está nebuloso, a tabela "Trilhas por objetivo" do [Início](README.md#trilhas-por-objetivo) aponta as páginas certas para reler.

📚 [Documentação do Docker: primeiros passos](https://docs.docker.com/get-started/) · [ffmpeg: documentação](https://ffmpeg.org/documentation.html) · [Introdução ao SourcePawn](https://wiki.alliedmods.net/Introduction_to_SourcePawn_1.7) · [Worker Services no .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/workers) · [YouTube Live Streaming API](https://developers.google.com/youtube/v3/live/getting-started)
