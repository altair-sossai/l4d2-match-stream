# O que foi testado

[← Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) · [Início](../README.md) · Próximo: [Teste ponta a ponta →](02-teste-ponta-a-ponta.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o projeto foi testado em quatro níveis, do mais barato ao mais real (testes unitários, contêiner com substitutos, servidor de jogo local, máquina real), e esta página diz o que cada nível prova, o resultado de cada parte e, com a mesma clareza, o que **ainda não foi testado**.

Um projeto como este não cabe num `dotnet test`. O programa depende de um jogo, de uma placa de vídeo, da Steam, de um site e do YouTube. A saída foi testar em camadas: em cada nível, uma parte a mais deixa de ser de mentira.

```mermaid
flowchart TB
    N1["1. Testes unitários<br/>90 testes, poucos segundos, em qualquer máquina<br/>tudo em volta do programa é falso"]
    N2["2. Contêiner com substitutos<br/>a imagem de verdade; jogo, site e YouTube de mentira<br/>qualquer máquina com Docker"]
    N3["3. Servidor de jogo local<br/>os plugins de verdade, com bots e com a conta real"]
    N4["4. Máquina real<br/>Steam, jogo, placa, captura e atraso de verdade<br/>só o site e o YouTube são substitutos"]
    N1 --> N2 --> N3 --> N4
    N4 -.-> X["Ainda não testado:<br/>YouTube de verdade, duas lives, muitas horas,<br/>o workflow de deploy"]
```

O que é de verdade em cada nível:

| Peça | 1. Unitários | 2. Contêiner com substitutos | 3. Servidor de jogo local | 4. Máquina real |
|---|---|---|---|---|
| Regras do programa (.NET) | De verdade, classe a classe | De verdade, inteiro | — | De verdade, inteiro |
| Site | Objeto falso | Arquivo JSON servido por HTTP | — | Arquivo JSON servido por HTTP |
| Jogo | Objeto falso | Uma janela de engrenagens | Jogo de verdade | Jogo de verdade |
| Tela, som, `ffmpeg` | Objeto falso | De verdade (codificando no processador) | — | De verdade (codificando na placa) |
| Destino do vídeo | Objeto falso | Servidor RTMP local | — | Servidor RTMP local |
| Steam e placa de vídeo | — | Desligadas | — | De verdade |
| Plugins SourceMod | — | — | De verdade | De verdade |
| YouTube | Só as requisições, conferidas | — | — | — |

A última linha é o resumo da lacuna: **em nenhum nível o programa falou com o YouTube de verdade**. Fora desses níveis, em 2026-12-24, a configuração do Google foi feita à mão e o *refresh token* do canal foi conferido lendo o canal pela API ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)); isso prova as credenciais, não o programa.

> 💡 **Analogia.** É como testar um carro: primeiro cada peça na bancada, depois o motor num cavalete, depois o carro numa pista fechada. A analogia deixa de valer no fim: a "estrada de verdade" (uma live pública no YouTube, numa noite inteira de jogos) ainda não foi percorrida.

---

## Nível 1: testes unitários

Projeto: [`tests/L4D2MatchStream.Tests`](../../tests/L4D2MatchStream.Tests/), com **90 testes** em 10 classes (eram 42 em 5 classes em 2026-12-23). O framework é o MSTest (`[TestClass]`, `[TestMethod]`).

| Classe | Testes | O que cobre |
|---|---|---|
| `MatchDetectorTests` | 7 | Quando uma partida começa e quando acaba: jogadores suficientes pelo tempo de espera, bots não contam, servidor offline, jogadores que saem e voltam a tempo, site que para de responder |
| `StreamDirectorTests` | 40 | A máquina de estados da sessão inteira, do "nada começa sem partida" ao "uma partida nova ganha uma transmissão nova". São 32 métodos; dois deles rodam com vários valores (`[DataRow]`): 7 endereços que não são `host:porta` e 3 atrasos pedidos pelo site. Novos em 2026-12-24: esperar o mapa carregar, o atraso do site dentro dos limites, os comandos antes da captura e de novo a cada mapa, não mandar reconectar um jogo que só está carregando, uma transmissão só mesmo quando a captura falha ao iniciar, o YouTube que demora a encerrar |
| `SegmentQueueTests` | 6 | A regra do atraso: o arquivo mais novo ainda está sendo escrito, um segmento é segurado pelo atraso inteiro, o atraso conta de quando o segmento ficou completo, um arquivo só é aceito uma vez |
| `DelayedPublisherTests` | 1 | Um segmento que não pode ser enviado é deixado de fora e o publicador segue. O teste usa um `ffmpeg` que não existe |
| `HubClientTests` | 8 | Ler o estado ao vivo do site, o atraso da transmissão quando o site tem um, a lista de partidas do servidor e uma partida com os times, o placar e os prêmios; site que não conhece o servidor, que não responde ou que responde outra coisa viram "sem servidor" ou "sem partidas" |
| `GameClientTests` | 4 | Os três estados do jogo, contra um console de mentira (um socket TCP local): sem console e fora de um servidor é `Offline`; no servidor e sem posição é `Loading`; com posição é `Playing` |
| `BroadcastWriterTests` | 7 | O **texto** do título e da descrição: campanha e servidor enquanto nenhum mapa terminou, o placar do jogo que está no ar, o placar do jogo anterior fora do título, quem jogou, o MVP e o endereço das estatísticas, o jogo sem prêmios, as partidas mais antigas virando uma linha, e o que o YouTube recusa (`<` e `>`) |
| `BroadcastJournalTests` | 7 | **Quando** o título muda: o placar chega tão atrasado quanto o vídeo, nada é lido nem enviado de novo sem mudança, um jogo que acabou antes da transmissão fica de fora, uma mudança recusada é enviada de novo, o site fora do ar não apaga o que já foi lido, e o fim envia o que se sabe sem esperar |
| `YouTubeBroadcastServiceTests` | 9 | As **requisições** ao YouTube: usar a chave de transmissão com o nome configurado, criar uma quando não há, o token em cada chamada, criar a transmissão com título e descrição, mudar os dois na transmissão que está no ar, não mudar uma transmissão que não é do YouTube, encerrar, dizer o que o YouTube respondeu num erro |
| `StreamWorkerTests` | 1 | Uma transmissão que o YouTube demora demais para criar é tentada de novo, em vez de derrubar o programa |

A conta: 7 + 40 + 6 + 1 + 8 + 4 + 7 + 7 + 9 + 1 = **90**.

Os nomes dos testes são frases. Alguns, de `StreamDirectorTests`:

```text
NothingStartsWithoutAMatch
TheBroadcastWaitsForTheGameToJoinTheServer
TheBroadcastWaitsForTheGameToFinishLoadingTheMap
TheConnectedCommandsAreSentBeforeTheCaptureStarts
AGameThatLoadsAnotherMapIsNotToldToJoinAgain
ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast
TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent
ABroadcastThatYouTubeTakesTooLongToEndDoesNotHoldTheNextOne
```

### Como um teste do diretor funciona

O diretor conversa com cinco coisas de fora: o site, o jogo, a captura, o publicador e o serviço de transmissão. Cada uma é uma interface, e os testes entregam **objetos falsos** que só anotam o que foi pedido (pasta `Fakes`). O relógio também é falso: o `FakeTimeProvider` só anda quando o teste manda.

```csharp
[TestMethod]
public async Task TheBroadcastWaitsForTheGameToJoinTheServer()
{
    var scenario = new DirectorScenario();

    scenario.MatchStarts();

    await scenario.RunAsync(TimeSpan.FromMinutes(1));

    Assert.AreEqual(SessionState.Starting, scenario.Director.State);
    Assert.IsEmpty(scenario.Broadcasts.Titles);
    Assert.AreEqual(0, scenario.Encoder.Starts);
}
```

| Linha | O que faz |
|---|---|
| `new DirectorScenario()` | Monta um diretor com os cinco objetos falsos e o relógio falso |
| `scenario.MatchStarts()` | O site falso passa a dizer que há 8 jogadores humanos |
| `scenario.RunAsync(TimeSpan.FromMinutes(1))` | Chama o diretor 60 vezes, avançando o relógio 1 s a cada vez. **Um minuto de transmissão roda em milissegundos** |
| Os três `Assert` | O jogo falso nunca "entrou no servidor", então o diretor continua esperando: nenhuma transmissão criada, nenhuma captura iniciada |

### Como rodar

```bash
dotnet test
```

Só uma classe:

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
```

Como a pipeline roda:

```bash
dotnet restore
dotnet build --no-restore --configuration Release
dotnet test --no-build --configuration Release
```

### O que eles **não** provam

| Não provam | Por quê |
|---|---|
| Que o `ffmpeg` captura e envia | `CaptureEncoder` e `DelayedPublisher` iniciam processos de verdade; nos testes do diretor são trocados por objetos falsos. O único teste do `DelayedPublisher` exercita justamente o `ffmpeg` que **não** inicia |
| Que o jogo de verdade responde como o teste supõe | Nos testes do diretor, `GameClient` é trocado por um objeto falso. Os `GameClientTests` usam um console de mentira, com respostas escritas no próprio teste. Que o jogo real responde assim foi visto na máquina real ([segunda rodada](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)) |
| Que o YouTube aceita as requisições | O teste confere o que foi **enviado** a um manipulador HTTP falso, com respostas escritas no próprio teste. Vale também para a mudança de título e descrição |
| Que o site responde as partidas no formato esperado | Os `HubClientTests` leem JSON escrito no próprio teste. O site de verdade não participou |
| O limite de tamanho da resposta do site (1 MB) | Não há teste para ele; é configuração do cliente HTTP |
| Os scripts, a imagem e os plugins | Não são código .NET |

---

## Nível 2: contêiner com substitutos

Pasta: [`tests/container`](../../tests/container/). É um teste **manual**: a pipeline constrói a imagem, mas não roda este teste.

A ideia: rodar **a imagem de verdade**, com o entrypoint, a tela virtual, o som e o `ffmpeg` de verdade, trocando só o que exige conta, placa ou internet.

**Rodado de novo em 2026-12-24, com o programa de hoje.** Desde essa data o programa só vai ao ar quando o `getpos` dá uma posição ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)), e o jogo de mentira passou a responder também a essa pergunta. Na execução, o "jogo" foi iniciado e, 15 s depois, o log trouxe `The broadcast "Dark Carnival | Container test" started. It reaches the viewers 00:01:00 late.`, seguido de `The capture was started.` A execução foi parada aí: o fluxo RTMP **não foi conferido** nessa data. O envio com atraso e o fim da partida, neste nível, são resultados de 2026-12-23.

> ⚠️ **Atenção.** O site de mentira só tem o arquivo de `api/v1/servers/...`: ele **não serve as partidas**. Neste nível o título nunca ganha placar (fica `Dark Carnival | Container test`), e a descrição nunca ganha os jogos. Essa parte foi vista na máquina real, com outro site de mentira ([Teste ponta a ponta](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)).

| De verdade na produção | Substituto no teste |
|---|---|
| O site (L4D2 PlayStats Hub) | Um servidor HTTP mínimo que entrega um arquivo JSON |
| O Left 4 Dead 2 | Uma janela de engrenagens girando, mais um script que finge a porta de console |
| O YouTube | Um servidor RTMP local |
| A placa (NVENC, VirtualGL) | Codificação no processador (`libx264`) |

### Os três serviços do Compose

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
    build: ../..
    image: l4d2-match-stream:test
    depends_on:
      - rtmp
      - hub
    environment:
      STREAM_STEAM: "0"
      STREAM_GPU: "0"
      TZ: ${TZ:-UTC}
    volumes:
      - ./appsettings.json:/etc/match-stream/appsettings.json:ro
      - ./stand-in-game.py:/opt/stand-in/game.py:ro
```

| Serviço | O que é | Detalhes |
|---|---|---|
| `rtmp` | O MediaMTX, um servidor de mídia que aceita RTMP | Faz o papel do YouTube. A porta 1935 do contêiner sai na **1936** da máquina, para você assistir de fora do contêiner. Desde 2026-12-24 ela é publicada só em `127.0.0.1`: esse servidor não pede senha, e antes ficava aberto em todas as interfaces de rede da máquina do teste |
| `hub` | O `httpd` do BusyBox, um servidor HTTP de poucas linhas | Serve a pasta `./hub`. Dentro dela existe o arquivo `api/v1/servers/servidor-test`, **sem extensão**: o caminho do arquivo é igual ao caminho da API de verdade, então o programa não percebe a diferença. `:ro` = somente leitura |
| `stream` | A imagem deste repositório, construída na hora (`build: ../..`) | `STREAM_STEAM=0` não inicia a Steam; `STREAM_GPU=0` não usa o VirtualGL. Dois arquivos são montados **por cima** dos da imagem: as configurações e o jogo de mentira |

Dentro da rede do Compose cada serviço é alcançado pelo nome: por isso as configurações do teste apontam para `http://hub:8080` e `rtmp://rtmp:1935/...`.

### O site de mentira

Dois arquivos em `fixtures/` dizem "há partida" e "não há partida". O `playing.json`:

```json
{
  "server": { "publicId": "servidor-test", "name": "Container test", "address": "127.0.0.1:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "maxPlayers": 30, "players": 4 },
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

O arquivo que o `hub` serve, `hub/api/v1/servers/servidor-test`, começa como uma cópia do `playing.json`. "Encerrar a partida" é copiar o `empty.json` por cima dele: o programa lê o arquivo de novo a cada 5 s.

### O jogo de mentira

[`stand-in-game.py`](../../tests/container/stand-in-game.py), inteiro:

```python
import socket
import subprocess
import sys

port = int(sys.argv[1])
gears = subprocess.Popen(["glxgears", "-geometry", "1280x720"])

server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
server.bind(("127.0.0.1", port))
server.listen()

while True:
    connection, _ = server.accept()

    with connection:
        commands = connection.recv(4096).decode()

        if "quit" in commands:
            break

        if "status" in commands:
            connection.sendall(b"hostname: stand-in\n")

        if "getpos" in commands:
            connection.sendall(b"setpos 100.000000 200.000000 300.000000;setang 0.000000 90.000000 0.000000\n")

gears.terminate()
```

| Trecho | O que imita |
|---|---|
| `glxgears -geometry 1280x720` | A **imagem** do jogo: uma janela do tamanho da tela, com algo se mexendo para a captura ter o que gravar |
| O socket em `127.0.0.1:<porta>` | A **porta de console** do jogo (`-netconport`) |
| Responder `hostname: stand-in` ao `status` | É o que o programa procura para concluir "o jogo está num servidor": a palavra `hostname:`. Até 2026-12-23 isso bastava para ir ao ar |
| Responder `setpos 100.000000 200.000000 300.000000;setang ...` ao `getpos` | A outra metade, desde 2026-12-24: uma linha `setpos` com uma posição **diferente de zero** é o que diz "o mapa terminou de carregar". Sem ela o programa ficaria em "carregando" e nunca iria ao ar. Os números são fixos e não significam nada; só não podem ser zero |
| Sair no `quit` e fechar as engrenagens | O jogo fechando |

As configurações do teste ligam os pontos: `Executable` é `python3`, os argumentos são o script e `{consolePort}`, e `ProcessName` é `glxgears`, o processo que o programa procura para saber se "o jogo" está aberto.

### O que as configurações do teste mudam

| Configuração | Em produção | No teste | Por quê |
|---|---|---|---|
| Codificador | `h264_nvenc` (placa) | `libx264 -preset veryfast` (processador) | Roda em qualquer máquina |
| Quadros por segundo | 60, `-g 120` | 30, `-g 60 -keyint_min 60 -sc_threshold 0` | Mais leve; o quadro-chave continua a cada 2 s |
| Filtro de vídeo | — | `drawtext` com `captured %{localtime...}` | **Escreve no vídeo a hora em que cada quadro foi capturado.** Comparar com o relógio da parede mostra o atraso |
| Jogadores mínimos | 6 | 4 | O `playing.json` tem 4 |
| Esperas | 30 s para começar, 5 min para acabar | 5 s e 20 s | Para o teste não demorar |
| Destino | YouTube | `Rtmp`, `rtmp://rtmp:1935/live/servidor-test` | — |
| Atraso | 1 min | 1 min | Igual: é o que se quer medir |

> ⚠️ **Atenção.** Neste arquivo a entrada de **vídeo** ainda vem antes da de **som**, sem `-thread_queue_size`. Foi com o jogo de verdade e o som dele que essa ordem se mostrou um problema, e a correção entrou nas configurações da imagem ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#captureinputarguments)). As engrenagens não fazem som.

### Como rodar

```bash
cd tests/container
docker compose up --build
```

Em outro terminal, assista (precisa do `ffplay`, que vem com o `ffmpeg`):

```bash
ffplay rtmp://localhost:1936/live/servidor-test
```

A imagem só aparece cerca de um minuto depois de a captura começar: é o atraso funcionando. Para encerrar a "partida" e ver a transmissão continuar até a fila esvaziar:

```bash
cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

Ao terminar, devolva o arquivo ao estado do repositório e derrube tudo:

```bash
cp fixtures/playing.json hub/api/v1/servers/servidor-test
docker compose down
```

### O que este nível prova, e o que não prova

| Prova | Não prova |
|---|---|
| A imagem constrói e inicia: tela virtual, servidor de som | A Steam e o login |
| O programa lê o site por HTTP e detecta a partida | O jogo de verdade abrindo e entrando num servidor |
| O programa abre "o jogo" e fala com ele pela porta de console | A placa: NVENC e VirtualGL |
| O `ffmpeg` captura tela e som dentro do contêiner e corta em segmentos | Os plugins |
| O atraso de um minuto e o envio por RTMP | O YouTube |
| O fim da partida: a transmissão segue até a fila esvaziar | — |

Tudo o que a coluna "Prova" lista foi visto com o programa de 2026-12-23. Com o de hoje, a execução de 2026-12-24 foi até o começo da captura: a imagem, a leitura do site, a detecção da partida, "o jogo" aberto e respondendo às duas perguntas, a transmissão criada e a captura iniciada. O envio com atraso e o fim da partida não foram repetidos neste nível nessa data; com o programa de hoje, foram vistos na máquina real (nível 4).

Uma coisa este nível não prova nem de um jeito nem de outro: o jogo de mentira responde uma posição desde a primeira pergunta, então a **espera pelo carregamento do mapa** não é exercitada aqui. Ela tem testes unitários e foi vista com o jogo de verdade.

---

## Nível 3: servidor de jogo local

Plugin de SourceMod não tem teste unitário neste projeto. O que a pipeline garante é só que o `.smx` do repositório é o resultado de compilar o `.sp` do repositório ([Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)). O comportamento foi conferido **em jogo**, num servidor de Left 4 Dead 2 local.

| O que | Como | Resultado |
|---|---|---|
| Câmera: manter nos espectadores, trocar de jogador, `!cam` | Servidor local com bots | Funcionou |
| Câmera 1.1.0: `!cam auto`, pedido de um jogador morto, nome desconhecido | Servidor local, em 2026-12-24 | `!cam auto` sem pedido em vigor não foi mostrado aos outros clientes; o pedido de um sobrevivente morto foi aceito; um nome desconhecido recebeu "is not a player on a team" |
| Câmera: registro como caster e reconexão | Servidor local em ZoneMod, com a conta de transmissão real entrando a partir do contêiner | Funcionou. O carregamento dos addons depois da reconexão **não foi testado** |
| Imunidade: a entrada de admin | `sm_who` com a conta real conectada | Mostra `Broadcast account`, acesso `none` |
| Imunidade: `sm_kick` e `sm_ban` | Admin com as flags de kick e ban e imunidade 50 | "You cannot target this player" |
| Imunidade: `sm_votekick` e `sm_voteban` | Em 2026-12-24, admin com os direitos de kick, ban e votação e imunidade 50 | "You cannot target this player" |
| Imunidade: `sm_kickspecs` | Rodado por um admin | A conta continuou no servidor |
| Imunidade: `callvote Kick` | Em 2026-12-24, com o plugin carregado | A votação de kick do jogo **não começou**. O registro não diz se quem a segurou foi o bloqueio do plugin ou o `sv_vote_issue_kick_allowed 0` desses servidores |
| Conta conectada numa virada de rodada e numa troca de mapa | Em 2026-12-24: `sm_forcestart` e `changelevel` | A conta continuou conectada como espectadora, sem reconectar, com a câmera nos jogadores |

Os detalhes de cada caso de imunidade estão em [Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#o-que-acontece-em-cada-caso).

**Em 2026-12-24, o `l4d2_broadcast_accounts` 1.2.0.** Com a conta de transmissão real entrando a partir do contêiner e um segundo cliente real como jogador:

| O que se queria ver | Como | Resultado |
|---|---|---|
| Sempre espectadora: movida por um plugin | Um plugin moveu a conta para os infectados | Voltou para os espectadores no mesmo instante (time 3 → 1) |
| Sempre espectadora: movida por um admin | O `sm_swapto` do ZoneMod a moveu para os sobreviventes | Voltou 20 ms depois |
| Sempre espectadora: a própria conta pede um time | O jogo dela mandou `jointeam 3` e `jointeam 2` | Ficou nos espectadores, e o servidor não registrou troca nenhuma: o plugin não precisou agir. **Qual camada recusou não foi determinado** |
| Sozinha no servidor: com um jogador presente | `l4d2_broadcast_alone_timeout 20`, um jogador no servidor, 50 s | A conta ficou |
| Sozinha no servidor: o jogador sai | O mesmo limite | Desconectada 19 s depois, com `The server has no players`; a linha foi para o log; o servidor hibernou |
| Sozinha no servidor: limite em `0` | ZoneMod carregado, 150 s sozinha | A conta ficou |
| Sozinha no servidor: baixar o limite depois | Em seguida, o limite foi para 20 | Desconectada na hora: já estava sozinha havia mais tempo |

O porquê de cada resultado está em [Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120).

> ⚠️ **Observação sobre o método (não é uma conclusão).** Nesses testes o jogo foi aberto **à mão** dentro do contêiner, sem o programa. Em **3 de 3** execuções em que os comandos que o programa manda depois de conectar (`hidepanel info` e `gameui_hide`) **não** foram enviados, o jogo parou de responder de 65 a 95 s depois de entrar e o servidor o derrubou por tempo esgotado (*timed out*); o `game.log` terminava com `malloc(): unaligned tcache chunk detected`. Nas **2** execuções em que os dois comandos foram enviados pela porta do console logo depois de entrar, o jogo ficou (150 s ou mais). O programa sempre os envia ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md)), e o teste ponta a ponta feito pelo programa não mostrou esse problema. **A causa não foi investigada**, e cinco execuções são pouco para afirmar que os comandos são a causa.

## Nível 4: a máquina real

O notebook de transmissão (Ubuntu Server 24.04, GTX 1060, driver 580), com o contêiner de verdade:

| O que | Resultado |
|---|---|
| Cliente da Steam dentro do contêiner | Instala, faz login, guarda o login no volume e baixa o jogo. A Steam em si desenha sem a placa |
| NVENC dentro do contêiner | Funcionou |
| Jogo desenhado pela placa (VirtualGL) | Placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo. Antes da correção (jogo aberto pela Steam): processador a ~270%, placa a 0% |
| A sessão inteira, da detecção ao fim | O [teste ponta a ponta](02-teste-ponta-a-ponta.md) de 2026-12-23 |
| O que mudou em 2026-12-24: esperar o mapa, o atraso do site, título e descrição, segredos fora do jogo, a chave fora do log, a parada do contêiner, a queda do destino | A [segunda rodada](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24), em 2026-12-24 |
| O runner do deploy e o script `deploy/update.sh` | Runner 2.339.1 registrado e online; o script, rodado à mão, esperou duas vezes por uma transmissão (simulada) e depois recriou o servidor com a imagem publicada. **O workflow em si não rodou** ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md)) |

O caminho até esses resultados passou por vários problemas (user namespaces, tela preta, bibliotecas de 32 bits...). Cada um está contado em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) e em [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md).

Antes da máquina existir, duas partes foram conferidas no Windows, segundo o README do repositório: o jogo controlado pela porta de console, e a captura com o atraso de um minuto contra um servidor RTMP local.

---

## A tabela completa

| Parte | Como foi testada | Resultado |
|---|---|---|
| Detecção de partida | 7 testes unitários | Passam |
| Estados da sessão (diretor) | 40 testes unitários, com objetos falsos e relógio falso | Passam |
| Fila do atraso | 6 testes unitários | Passam |
| Publicador que sobrevive a um segmento com erro | 1 teste unitário | Passa |
| Leitura do site: servidor, atraso, partidas | 8 testes unitários | Passam |
| Estado do jogo (fora, carregando, jogando) | 4 testes unitários, contra um console de mentira | Passam |
| Texto do título e da descrição | 7 testes unitários | Passam |
| Quando o título e a descrição mudam | 7 testes unitários | Passam |
| Requisições ao YouTube | 9 testes unitários, contra um manipulador HTTP falso | Passam. Provam o que o programa **envia**, não o que o YouTube responde |
| O programa não para quando o YouTube demora | 1 teste unitário | Passa |
| Jogo controlado pela porta de console | No Windows | Funcionou |
| Captura, atraso de um minuto, fim da partida, jogo ou captura que para | No Windows, contra um servidor RTMP local | Funcionou |
| Imagem do contêiner: tela, som, captura, atraso | Contêiner com substitutos (`tests/container`) | Funcionou com o programa de 2026-12-23. Em 2026-12-24, com o programa de hoje, foi até o começo da captura: `The broadcast "Dark Carnival \| Container test" started.` e `The capture was started.` 15 s depois de o jogo de mentira ser aberto. O fluxo RTMP não foi conferido nessa execução |
| Cliente da Steam no contêiner | Máquina real | Instala, faz login, guarda o login, baixa o jogo |
| NVENC no contêiner | Máquina real, GTX 1060, driver 580 | Funcionou |
| Desenho pela placa (VirtualGL) | Máquina real, com o jogo | Placa a 13–34%, ~880 MiB, 60 quadros por segundo |
| O jogo no contêiner, ponta a ponta | Máquina real + site de mentira + RTMP local + servidor de jogo de teste em ZoneMod com um jogador humano | Vídeo 63 s atrasado, H.264 1280x720 + AAC 48 kHz com o som do jogo, câmera no jogador; no fim, captura parada em 25 s, cerca de 64 s de transmissão até a fila esvaziar, pasta de segmentos vazia |
| Esperar o mapa carregar antes de ir ao ar | Máquina real, 2026-12-24 | O primeiro quadro capturado já era do jogo. `hostname:` aos 14 s; posição de verdade aos 33 s |
| Segunda rodada: vídeo, som, atraso e placa | Máquina real, 2026-12-24, RTMP local | H.264 1280x720 a 60 quadros por segundo + AAC 48 kHz; volume médio −37,0 dB, máximo −24,8 dB; atraso ≈ 64 s com `Delay` de 1 min; placa a 9 %, codificador a 9 %, 885 MiB |
| Segredos fora da Steam e do jogo | Máquina real, 2026-12-24 | A Steam e o `hl2_linux` com 0 variáveis `Stream__*` e sem `VNC_PASSWORD`; o programa com as 9 dele |
| A chave fora do log | Máquina real, 2026-12-24, endereço RTMP inalcançável e chave de mentira | A chave apareceu 0 vezes no log do contêiner; `<hidden>`, 42 vezes |
| Destino que cai no meio da transmissão | Máquina real, 2026-12-24: o servidor RTMP reiniciado | O envio reabriu 2 s depois, sem segmento deixado de fora (depois da correção que este teste motivou) |
| Parada do contêiner no meio da transmissão | Máquina real, 2026-12-24: `docker compose stop` | 3,7 s; captura parada, jogo fechado, código de saída 0 |
| Fim da partida | Máquina real, 2026-12-24, `StopAfter` de 20 s | Captura parada 24 s depois de o servidor esvaziar; transmissão encerrada 64 s depois |
| Atraso vindo do site | Máquina real, 2026-12-24, site de mentira respondendo 90 s | Log: "reaches the viewers 00:01:30 late"; envio aberto 93 s depois da captura |
| Título com o placar | Máquina real, 2026-12-24, site de mentira e RTMP local | O título virou "Dark Carnival 812 x 640 \| Local test" 2 min 34 s depois de ir ao ar (1 min até ler as partidas + 90 s de atraso). Com RTMP, a mudança só aparece no log |
| Virada de rodada e troca de mapa | Máquina real, 2026-12-24: `sm_forcestart` e `changelevel` | A conta continuou conectada como espectadora, sem reconectar, com a câmera nos jogadores |
| Plugin da câmera: espectador, troca, `!cam` | Servidor de jogo local com bots | Funcionou |
| Plugin da câmera 1.1.0: `!cam auto`, jogador morto, nome desconhecido | Em jogo, 2026-12-24 | `!cam auto` sem pedido em vigor não é mostrado aos outros; o pedido de um sobrevivente morto é aceito; nome desconhecido: "is not a player on a team" |
| Plugin da câmera: caster e reconexão | Servidor local em ZoneMod, conta real vinda do contêiner | Funcionou |
| Imunidade: `sm_who`, `sm_kick`, `sm_ban`, `sm_kickspecs` por admin | Servidor local, conta real | Entrada `Broadcast account` / `none`; "You cannot target this player"; a conta continuou |
| Imunidade: `sm_votekick`, `sm_voteban` e a votação de kick do jogo | Em jogo, 2026-12-24, admin com imunidade 50 e os direitos de kick, ban e votação | "You cannot target this player" nos dois comandos; a votação de kick do jogo não começou |
| A conta volta para os espectadores (`l4d2_broadcast_accounts` 1.2.0) | Servidor local, conta real, 2026-12-24: movida por um plugin e pelo `sm_swapto` | Voltou no mesmo instante e em 20 ms. O `jointeam` do próprio jogo dela não chegou a trocar o time |
| A conta sozinha é desconectada (`l4d2_broadcast_alone_timeout`) | Servidor local, conta real e um segundo cliente, 2026-12-24 | Com jogador: ficou. Sem jogador, limite 20: saiu em 19 s, com `The server has no players`. Limite `0`: ficou 150 s |
| Site: campo da conta, API, página ao vivo, acesso em campeonato | Testes automatizados do repositório do site (`BroadcastAccountTests`, 5 testes, e um teste em `ChampionshipServerRulesTests`) | Existem no repositório do site; não foram rodados para esta página |
| `.smx` igual ao fonte | Pipeline **Plugins** (`build.sh --check`) | Roda a cada mudança em `plugins/` |
| Build, testes unitários e construção da imagem | Pipeline **Build and publish** | Roda em pull requests, na `main` e em tags |
| Deploy: runner e script | Máquina real, 2026-12-24 | Runner 2.339.1 registrado e online; `deploy/update.sh`, à mão, esperou duas vezes por uma transmissão (simulada) e recriou o servidor com a imagem publicada |

## O que não foi testado

Dito sem rodeios, para ninguém descobrir numa noite de campeonato:

| Parte | Situação | O risco |
|---|---|---|
| **API do YouTube contra o serviço real** | Não testado pelo programa. Só o formato das requisições, em testes unitários. As credenciais foram obtidas e conferidas à mão em 2026-12-24 (a troca do código pelo token e a leitura do canal) | Criar a live, ligar a chave e encerrar podem falhar por um detalhe que só o serviço de verdade mostra |
| **Mudança de título e descrição no YouTube** | Não testado contra o serviço real. O texto e o momento foram vistos com um site de mentira e RTMP local, onde a mudança só aparece no log | O YouTube pode recusar a atualização (um campo obrigatório, um caractere, a cota), e a live ficaria com o título inicial |
| **As partidas lidas do site de verdade** | Não testado. O teste usou um site de mentira | O formato real das partidas pode diferir do que o teste escreveu |
| **O workflow de deploy** (`Deploy to the homelab`) | Não rodou: ele só existe para o GitHub depois de chegar à `main`. O runner e o script foram testados à parte | O gatilho, a regra de branches do ambiente e o login no GHCR só serão vistos na primeira execução. Desde 2026-12-24 o deploy não pede aprovação |
| **O contêiner com substitutos, com o programa de hoje, do envio em diante** | Em 2026-12-24 rodou até `The capture was started.`; o fluxo RTMP não foi conferido nessa execução | O envio e o fim da partida com o programa de hoje só foram vistos na máquina real. E o site de mentira deste nível não serve as partidas: o título com placar não é exercitado aqui |
| **Duas transmissões ao mesmo tempo num canal** | Não testado | O desenho (uma chave de transmissão por contêiner) segue a regra do YouTube, mas nunca rodou |
| **Uso por muitas horas** | Não testado. Os testes registrados duraram minutos | Vazamento de memória, disco, Steam pedindo login, o jogo travando |
| **Wake on LAN** (ligar a máquina só quando houver jogo) | Não testado; é só uma ideia | — |
| **Addons da conta depois do registro como caster** | Não testado | A reconexão acontece; se os addons carregam, ninguém viu |
| **Bloqueio do `callvote Kick`**, isolado | Em 2026-12-24 a votação não começou, mas o registro não separa o bloqueio do plugin do `sv_vote_issue_kick_allowed 0` | Só importa num servidor com a votação de kick do jogo ligada |
| A votação do `!kickspecs` | Não observada em jogo; a conclusão vem da leitura do código | — |
| **`l4d2_broadcast_accounts` 1.2.0 em produção** | Não testado: os testes foram num servidor local, sem uma partida real | A conta desconectada no meio de uma noite de jogos, ou a ConVar abaixo dos 5 minutos do programa (a conta sai e volta) |
| **O jogo aberto sem os comandos de depois da conexão** | Observado, não investigado: em 3 de 3 execuções à mão sem `hidepanel info` e `gameui_hide`, o jogo caiu em 65 a 95 s | A causa. O programa sempre manda os dois |
| `sm_immunity_mode` 2 e 3 | Não testados; pela regra do SourceMod também protegem | — |
| Plugins que ignoram a conta (fila, redirect, AFK, Confogl, troca de times, `spechud`) | A ficha do projeto não registra um teste em jogo para cada mudança | As mudanças são pequenas e seguem o mesmo padrão, mas "pequena" não é "testada" |

## ✅ Autoavaliação

1. Os testes unitários do YouTube passam. O que isso garante, e o que não garante?
   <details><summary>Resposta</summary>Garante que o programa monta e envia as requisições esperadas (procurar ou criar a chave, criar a transmissão, ligar as duas, encerrar, mandar o token). Não garante que o YouTube de verdade as aceita: as respostas do teste foram escritas por quem escreveu o teste. O programa ainda não chamou a API real; o que foi feito de verdade, à mão, em 2026-12-24, é obter e conferir as credenciais.</details>

2. Como um teste do diretor "espera" um minuto sem demorar um minuto?
   <details><summary>Resposta</summary>O diretor recebe um <code>TimeProvider</code>. Nos testes ele é um <code>FakeTimeProvider</code>, que só anda quando o teste chama <code>Advance</code>. O cenário chama o diretor uma vez por "segundo" e avança o relógio falso; 60 voltas do laço são um minuto para o diretor e milissegundos para você.</details>

3. No teste de contêiner, como o programa conclui que "o jogo entrou no servidor"?
   <details><summary>Resposta</summary>Ele manda <code>status</code> pela porta de console e procura <code>hostname:</code> na resposta. O jogo de mentira responde <code>hostname: stand-in</code>. E sabe que "o jogo" está aberto porque existe um processo chamado <code>glxgears</code>, o <code>ProcessName</code> das configurações do teste. Mas desde 2026-12-24 "entrou no servidor" não basta: o programa também manda <code>getpos</code> e espera uma posição diferente de zero. O jogo de mentira responde <code>setpos 100.000000 200.000000 300.000000;setang ...</code>, e o programa conclui que o mapa carregou. Na execução de 2026-12-24, a transmissão e a captura começaram 15 s depois de o jogo de mentira ser aberto.</details>

4. Por que o arquivo do site de mentira não tem extensão `.json`?
   <details><summary>Resposta</summary>Porque o programa pede <code>api/v1/servers/servidor-test</code>, sem extensão, como na API de verdade. O servidor HTTP entrega o arquivo que tem exatamente esse caminho. O programa lê o corpo como JSON de qualquer jeito.</details>

5. O teste de contêiner passa numa máquina sem placa de vídeo. Isso prova que a transmissão funciona?
   <details><summary>Resposta</summary>Prova a imagem, a tela, o som, a captura, o atraso e o envio. Não prova a Steam, o jogo, o NVENC nem o VirtualGL, que no teste estão desligados ou trocados (<code>STREAM_STEAM=0</code>, <code>STREAM_GPU=0</code>, <code>libx264</code>). Essas partes só foram provadas na máquina real.</details>

6. Cite três coisas que ainda não foram testadas.
   <details><summary>Resposta</summary>Entre outras: a API do YouTube contra o serviço real, incluída a mudança de título e descrição; duas transmissões simultâneas no mesmo canal; o workflow de deploy; o uso por muitas horas; Wake on LAN; o carregamento de addons depois do registro como caster.</details>

7. Os testes unitários passaram de 42 para 90. Cite duas classes novas e o que cada uma prova.
   <details><summary>Resposta</summary>Por exemplo: <code>GameClientTests</code> (os três estados do jogo, contra um console de mentira), <code>BroadcastWriterTests</code> (o texto do título e da descrição), <code>BroadcastJournalTests</code> (quando o título muda, com o atraso), <code>DelayedPublisherTests</code> (um segmento com erro não para o envio) e <code>StreamWorkerTests</code> (o YouTube que demora não derruba o programa).</details>
