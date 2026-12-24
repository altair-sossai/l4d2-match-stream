# O que foi testado

[← Pipelines](../04-operacao/05-pipelines.md) · [Início](../README.md) · Próximo: [Teste ponta a ponta →](02-teste-ponta-a-ponta.md)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o projeto foi testado em quatro níveis, do mais barato ao mais real (testes unitários, contêiner com substitutos, servidor de jogo local, máquina real), e esta página diz o que cada nível prova, o resultado de cada parte e, com a mesma clareza, o que **ainda não foi testado**.

Um projeto como este não cabe num `dotnet test`. O programa depende de um jogo, de uma placa de vídeo, da Steam, de um site e do YouTube. A saída foi testar em camadas: em cada nível, uma parte a mais deixa de ser de mentira.

```mermaid
flowchart TB
    N1["1. Testes unitários<br/>42 testes, milissegundos, em qualquer máquina<br/>tudo em volta do programa é falso"]
    N2["2. Contêiner com substitutos<br/>a imagem de verdade; jogo, site e YouTube de mentira<br/>qualquer máquina com Docker"]
    N3["3. Servidor de jogo local<br/>os plugins de verdade, com bots e com a conta real"]
    N4["4. Máquina real<br/>Steam, jogo, placa, captura e atraso de verdade<br/>só o site e o YouTube são substitutos"]
    N1 --> N2 --> N3 --> N4
    N4 -.-> X["Ainda não testado:<br/>YouTube de verdade, duas lives, muitas horas"]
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

A última linha é o resumo da lacuna: **nenhum nível falou com o YouTube de verdade**.

> 💡 **Analogia.** É como testar um carro: primeiro cada peça na bancada, depois o motor num cavalete, depois o carro numa pista fechada. A analogia deixa de valer no fim: a "estrada de verdade" (uma live pública no YouTube, numa noite inteira de jogos) ainda não foi percorrida.

---

## Nível 1: testes unitários

Projeto: [`tests/L4D2MatchStream.Tests`](../../tests/L4D2MatchStream.Tests/), com **42 testes** em 5 classes. O framework é o MSTest (`[TestClass]`, `[TestMethod]`).

| Classe | Testes | O que cobre |
|---|---|---|
| `MatchDetectorTests` | 7 | Quando uma partida começa e quando acaba: jogadores suficientes pelo tempo de espera, bots não contam, servidor offline, jogadores que saem e voltam a tempo, site que para de responder |
| `StreamDirectorTests` | 19 | A máquina de estados da sessão inteira, do "nada começa sem partida" ao "uma partida nova ganha uma transmissão nova": abrir o jogo, esperar ele entrar, mandar os comandos, reabrir o jogo ou a captura que caiu, continuar transmitindo até a fila esvaziar |
| `SegmentQueueTests` | 6 | A regra do atraso: o arquivo mais novo ainda está sendo escrito, um segmento é segurado pelo atraso inteiro, o atraso conta de quando o segmento ficou completo, um arquivo só é aceito uma vez |
| `HubClientTests` | 4 | Ler o estado ao vivo do site; site que não conhece o servidor, que não responde ou que responde outra coisa viram "sem servidor" |
| `YouTubeBroadcastServiceTests` | 6 | As **requisições** ao YouTube: usar a chave de transmissão com o nome configurado, criar uma quando não há, o token em cada chamada, encerrar a transmissão, dizer o que o YouTube respondeu num erro |

Os nomes dos testes são frases. Alguns, de `StreamDirectorTests`:

```text
NothingStartsWithoutAMatch
TheBroadcastWaitsForTheGameToJoinTheServer
AGameThatClosedIsStartedAgain
ACaptureThatStoppedIsStartedAgain
TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent
ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne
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
| Que o `ffmpeg` captura e envia | `CaptureEncoder` e `DelayedPublisher` iniciam processos de verdade; nos testes são trocados por objetos falsos |
| Que o jogo responde pela porta de console | `GameClient` é trocado por um objeto falso |
| Que o YouTube aceita as requisições | O teste confere o que foi **enviado** a um manipulador HTTP falso, com respostas escritas no próprio teste |
| Os scripts, a imagem e os plugins | Não são código .NET |

---

## Nível 2: contêiner com substitutos

Pasta: [`tests/container`](../../tests/container/). É um teste **manual**: a pipeline constrói a imagem, mas não roda este teste.

A ideia: rodar **a imagem de verdade**, com o entrypoint, a tela virtual, o som e o `ffmpeg` de verdade, trocando só o que exige conta, placa ou internet.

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
      - "1936:1935"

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
| `rtmp` | O MediaMTX, um servidor de mídia que aceita RTMP | Faz o papel do YouTube. A porta 1935 do contêiner sai na **1936** da máquina, para você assistir de fora |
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

gears.terminate()
```

| Trecho | O que imita |
|---|---|
| `glxgears -geometry 1280x720` | A **imagem** do jogo: uma janela do tamanho da tela, com algo se mexendo para a captura ter o que gravar |
| O socket em `127.0.0.1:<porta>` | A **porta de console** do jogo (`-netconport`) |
| Responder `hostname: stand-in` ao `status` | É exatamente o que o programa procura para concluir "o jogo está dentro do servidor": a palavra `hostname:` |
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

---

## Nível 3: servidor de jogo local

Plugin de SourceMod não tem teste unitário neste projeto. O que a pipeline garante é só que o `.smx` do repositório é o resultado de compilar o `.sp` do repositório ([Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)). O comportamento foi conferido **em jogo**, num servidor de Left 4 Dead 2 local.

| O que | Como | Resultado |
|---|---|---|
| Câmera: manter nos espectadores, trocar de jogador, `!cam` | Servidor local com bots | Funcionou |
| Câmera: registro como caster e reconexão | Servidor local em ZoneMod, com a conta de transmissão real entrando a partir do contêiner | Funcionou. O carregamento dos addons depois da reconexão **não foi testado** |
| Imunidade: a entrada de admin | `sm_who` com a conta real conectada | Mostra `Broadcast account`, acesso `none` |
| Imunidade: `sm_kick` e `sm_ban` | Admin com as flags de kick e ban e imunidade 50 | "You cannot target this player" |
| Imunidade: `sm_kickspecs` | Rodado por um admin | A conta continuou no servidor |
| Imunidade: `callvote Kick` | Plugin carregado | **Não observado em jogo**: nesses servidores a votação de kick do jogo já está desligada (`sv_vote_issue_kick_allowed 0`) |

Os detalhes de cada caso de imunidade estão em [Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#o-que-acontece-em-cada-caso).

## Nível 4: a máquina real

O notebook de transmissão (Ubuntu Server 24.04, GTX 1060, driver 580), com o contêiner de verdade:

| O que | Resultado |
|---|---|
| Cliente da Steam dentro do contêiner | Instala, faz login, guarda o login no volume e baixa o jogo. A Steam em si desenha sem a placa |
| NVENC dentro do contêiner | Funcionou |
| Jogo desenhado pela placa (VirtualGL) | Placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo. Antes da correção (jogo aberto pela Steam): processador a ~270%, placa a 0% |
| A sessão inteira, da detecção ao fim | O [teste ponta a ponta](02-teste-ponta-a-ponta.md) de 2026-12-23 |

O caminho até esses resultados passou por vários problemas (user namespaces, tela preta, bibliotecas de 32 bits...). Cada um está contado em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) e em [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md).

Antes da máquina existir, duas partes foram conferidas no Windows, segundo o README do repositório: o jogo controlado pela porta de console, e a captura com o atraso de um minuto contra um servidor RTMP local.

---

## A tabela completa

| Parte | Como foi testada | Resultado |
|---|---|---|
| Detecção de partida | 7 testes unitários | Passam |
| Estados da sessão (diretor) | 19 testes unitários, com objetos falsos e relógio falso | Passam |
| Fila do atraso | 6 testes unitários | Passam |
| Leitura do site | 4 testes unitários | Passam |
| Requisições ao YouTube | 6 testes unitários, contra um manipulador HTTP falso | Passam. Provam o que o programa **envia**, não o que o YouTube responde |
| Jogo controlado pela porta de console | No Windows | Funcionou |
| Captura, atraso de um minuto, fim da partida, jogo ou captura que para | No Windows, contra um servidor RTMP local | Funcionou |
| Imagem do contêiner: tela, som, captura, atraso | Contêiner com substitutos (`tests/container`) | Funcionou |
| Cliente da Steam no contêiner | Máquina real | Instala, faz login, guarda o login, baixa o jogo |
| NVENC no contêiner | Máquina real, GTX 1060, driver 580 | Funcionou |
| Desenho pela placa (VirtualGL) | Máquina real, com o jogo | Placa a 13–34%, ~880 MiB, 60 quadros por segundo |
| O jogo no contêiner, ponta a ponta | Máquina real + site de mentira + RTMP local + servidor de jogo de teste em ZoneMod com um jogador humano | Vídeo 63 s atrasado, H.264 1280x720 + AAC 48 kHz com o som do jogo, câmera no jogador; no fim, captura parada em 25 s, cerca de 64 s de transmissão até a fila esvaziar, pasta de segmentos vazia |
| Plugin da câmera: espectador, troca, `!cam` | Servidor de jogo local com bots | Funcionou |
| Plugin da câmera: caster e reconexão | Servidor local em ZoneMod, conta real vinda do contêiner | Funcionou |
| Imunidade: `sm_who`, `sm_kick`, `sm_ban`, `sm_kickspecs` por admin | Servidor local, conta real | Entrada `Broadcast account` / `none`; "You cannot target this player"; a conta continuou |
| Site: campo da conta, API, página ao vivo, acesso em campeonato | Testes automatizados do repositório do site (`BroadcastAccountTests`, 5 testes, e um teste em `ChampionshipServerRulesTests`) | Existem no repositório do site; não foram rodados para esta página |
| `.smx` igual ao fonte | Pipeline **Plugins** (`build.sh --check`) | Roda a cada mudança em `plugins/` |
| Build, testes unitários e construção da imagem | Pipeline **Build and publish** | Roda em pull requests, na `main` e em tags |

## O que não foi testado

Dito sem rodeios, para ninguém descobrir numa noite de campeonato:

| Parte | Situação | O risco |
|---|---|---|
| **API do YouTube contra o serviço real** | Não testado. Só o formato das requisições, em testes unitários | Criar a live, ligar a chave e encerrar podem falhar por um detalhe que só o serviço de verdade mostra |
| **Duas transmissões ao mesmo tempo num canal** | Não testado | O desenho (uma chave de transmissão por contêiner) segue a regra do YouTube, mas nunca rodou |
| **Uso por muitas horas** | Não testado. Os testes registrados duraram minutos | Vazamento de memória, disco, Steam pedindo login, o jogo travando |
| **Wake on LAN** (ligar a máquina só quando houver jogo) | Não testado; é só uma ideia | — |
| **Addons da conta depois do registro como caster** | Não testado | A reconexão acontece; se os addons carregam, ninguém viu |
| **Bloqueio do `callvote Kick`** | Carregado, não observado em jogo | Só importa num servidor com a votação de kick do jogo ligada |
| `sm_votekick` e `sm_voteban` contra a conta; a votação do `!kickspecs` | Não observados em jogo; a conclusão vem da leitura do código | — |
| `sm_immunity_mode` 2 e 3 | Não testados; pela regra do SourceMod também protegem | — |
| Plugins que ignoram a conta (fila, redirect, AFK, Confogl, troca de times, `spechud`) | A ficha do projeto não registra um teste em jogo para cada mudança | As mudanças são pequenas e seguem o mesmo padrão, mas "pequena" não é "testada" |

## ✅ Autoavaliação

1. Os testes unitários do YouTube passam. O que isso garante, e o que não garante?
   <details><summary>Resposta</summary>Garante que o programa monta e envia as requisições esperadas (procurar ou criar a chave, criar a transmissão, ligar as duas, encerrar, mandar o token). Não garante que o YouTube de verdade as aceita: as respostas do teste foram escritas por quem escreveu o teste. A API real não foi testada.</details>

2. Como um teste do diretor "espera" um minuto sem demorar um minuto?
   <details><summary>Resposta</summary>O diretor recebe um <code>TimeProvider</code>. Nos testes ele é um <code>FakeTimeProvider</code>, que só anda quando o teste chama <code>Advance</code>. O cenário chama o diretor uma vez por "segundo" e avança o relógio falso; 60 voltas do laço são um minuto para o diretor e milissegundos para você.</details>

3. No teste de contêiner, como o programa conclui que "o jogo entrou no servidor"?
   <details><summary>Resposta</summary>Ele manda <code>status</code> pela porta de console e procura <code>hostname:</code> na resposta. O jogo de mentira responde <code>hostname: stand-in</code>. E sabe que "o jogo" está aberto porque existe um processo chamado <code>glxgears</code>, o <code>ProcessName</code> das configurações do teste.</details>

4. Por que o arquivo do site de mentira não tem extensão `.json`?
   <details><summary>Resposta</summary>Porque o programa pede <code>api/v1/servers/servidor-test</code>, sem extensão, como na API de verdade. O servidor HTTP entrega o arquivo que tem exatamente esse caminho. O programa lê o corpo como JSON de qualquer jeito.</details>

5. O teste de contêiner passa numa máquina sem placa de vídeo. Isso prova que a transmissão funciona?
   <details><summary>Resposta</summary>Prova a imagem, a tela, o som, a captura, o atraso e o envio. Não prova a Steam, o jogo, o NVENC nem o VirtualGL, que no teste estão desligados ou trocados (<code>STREAM_STEAM=0</code>, <code>STREAM_GPU=0</code>, <code>libx264</code>). Essas partes só foram provadas na máquina real.</details>

6. Cite três coisas que ainda não foram testadas.
   <details><summary>Resposta</summary>Entre outras: a API do YouTube contra o serviço real; duas transmissões simultâneas no mesmo canal; o uso por muitas horas; Wake on LAN; o carregamento de addons depois do registro como caster; o bloqueio do <code>callvote Kick</code> em jogo.</details>
