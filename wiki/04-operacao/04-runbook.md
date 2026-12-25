# Runbook

[← Canal do YouTube](03-canal-do-youtube.md) · [Início](../README.md) · Próximo: [Pipelines →](05-pipelines.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o guia do "aconteceu X, o que eu olho?": os comandos do dia a dia, o que cada linha do log quer dizer, uma tabela de sintomas e a história de cada problema já encontrado, com a correção que entrou no código.

Referências no repositório: [`src/L4D2MatchStream/Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) (as reações automáticas), [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh), [`deploy/docker/game.sh`](../../deploy/docker/game.sh), [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) e [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml).

⚠️ Os comandos `docker ...` rodam **na máquina**, por SSH, dentro da pasta do Compose (`~/l4d2-match-stream`, se você seguiu a [Primeira configuração](02-primeira-configuracao.md)). As saídas mostradas são ilustrativas, com `<...>` no lugar de valores reais. As medições citadas (placa, CPU, tempos) são as dos testes na máquina real em 2026-12-23 e 2026-12-24, as da primeira transmissão de verdade, na manhã de 2026-12-25, e as da tarde desse dia (a medição no contêiner e o teste em produção, com as correções publicadas); cada uma diz de qual. O que **não** foi testado está dito como não testado: o YouTube recusando no meio de uma transmissão, duas transmissões ao mesmo tempo, Wake on LAN e o uso por muitas horas seguidas.

> 📌 **O que mudou em 2026-12-25.** A primeira transmissão de verdade foi ao ar: a API real do YouTube aceitou criar, pôr no ar, mudar o título e encerrar. A máquina foi desligada e ligada, e tudo voltou sozinho. A transmissão mostrou cinco defeitos, que ganharam linhas na [tabela de sintomas](#sintomas-e-causas) e os [casos 14 a 17](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60). As correções foram publicadas no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`).
>
> **O que foi conferido depois de publicar.** No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C. Num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do *ready-up* ficou escondido; a transmissão encerrou sozinha. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o registro do teste](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste em produção, das 15:22 às 15:36, com a imagem que a própria máquina buscou (revisão `651a247`) e de novo com um jogador: nada aberto sem modo de partida; 53,0 e 55,5 imagens novas por segundo no *ready-up* e 49,5 com a rodada em andamento; a placa entre 27 e 32 %; a câmera em terceira pessoa atrás do jogador; o painel do *ready-up* escondido; a live em 1920x1080 na página do YouTube; fim sozinho ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). As correções das revisões de código do fim da tarde (o plugin da câmera `1.5.1` entre elas) **não foram vistas em produção** ([as revisões](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)).
>
> **O deploy saiu deste repositório.** Desde 2026-12-25 este repositório não atualiza nenhuma máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados. Quem busca a imagem é a própria máquina, por um job agendado a cada meia hora, que rodou de ponta a ponta nesse mesmo dia: trouxe a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar ([Atualizar a imagem](#atualizar-a-imagem)).

### Mapa do runbook

```mermaid
flowchart TD
    S["Algo está errado"] --> T{"Onde a sessão parou?"}
    T -- "há partida, e o log não diz nada" --> A1["A partida não é detectada"]
    T -- "o jogo não abre" --> A2["Steam, instalação<br/>ou bibliotecas"]
    T -- "o jogo abre e não entra no servidor" --> A3["O jogo não conecta"]
    T -- "entrou, e a transmissão não aparece" --> A4["A transmissão não inicia"]
    T -- "está no ar, com imagem ruim" --> A5{"O que se vê?"}
    A5 -- "um painel por cima" --> A51["MOTD e menus"]
    A5 -- "tela preta ou tela de carregamento" --> A54["Carregamento do mapa"]
    T -- "no ar, com título ou descrição errados" --> A8["Título e descrição"]
    A5 -- "aos trancos" --> A52["Captura, placa<br/>ou mat_queue_mode"]
    A5 -- "a câmera, um painel<br/>ou a conta num time" --> A55["Câmera, ready-up<br/>e modo de partida"]
    A5 -- "congelada ou caindo" --> A53["Captura travada"]
    T -- "a conta saiu do servidor" --> A6["Conta expulsa"]
    T -- "disco enchendo" --> A7["O buffer"]
    T -- "a main mudou, e a máquina não" --> A9["A imagem nova não chegou"]
```

> 💡 **Analogia.** Um runbook é o checklist do piloto: numa emergência ninguém raciocina bem, então as perguntas já estão escritas na ordem certa. A analogia deixa de valer num ponto bom: aqui ninguém se machuca se você parar, respirar e ler o log com calma. O pior caso é uma partida sem transmissão.

## Antes de tudo: três regras

1. **Olhe antes de mexer.** A ordem é sempre: o log do programa, depois a tela, depois o console do jogo. Reiniciar "para ver se resolve" apaga a evidência.
2. **Parar ou recriar o contêiner durante uma partida corta a transmissão.** Ao receber o sinal de parada, o programa para a captura, fecha o jogo, para o envio e pede o encerramento da transmissão, **sem** esperar a fila esvaziar: o último minuto capturado não chega ao público. `docker compose up -d` depois de mudar o `.env` também recria. Prefira operar fora de partidas. Mudar **como o servidor é transmitido** (título, privacidade, jogadores, tempos, atraso, ligar e desligar) não pede nada disso: é feito no site, e o programa lê sozinho ([Mudar uma configuração da transmissão](#mudar-uma-configuração-da-transmissão)). O Compose dá 45 s ao contêiner para fazer tudo isso (`stop_grace_period`); no teste de 2026-12-24, um `docker compose stop` no meio de uma transmissão levou 3,7 s e o programa saiu com código 0. A atualização automática da máquina foi desenhada para respeitar esta regra sozinha: ela pula o servidor que está no ar e deixa para a rodada seguinte ([Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)).
3. **Nunca use `docker compose down -v`.** O `-v` apaga os volumes, e o volume guarda o login da Steam e o jogo. `down` sem `-v` é seguro.

## O que o programa já resolve sozinho

Antes de agir, saiba o que ele tenta por conta própria. Tudo isto está no [`StreamDirector`](../03-codigo/07-diretor-da-sessao.md) e nos serviços que ele comanda.

| Falha | Reação automática | Ritmo |
|---|---|---|
| O site não responde, ou responde com erro, quando o programa pergunta pelo servidor | Trata como "sem partida". Uma transmissão no ar só é encerrada se isso durar os **Segundos antes de a transmissão terminar** | Pergunta a cada 10 s; 300 s (5 min) por padrão |
| O site não entrega o plano de transmissão (fora do ar, ou a chave de transmissão foi recusada) | Fica com o **último plano lido**. Se nunca leu nenhum, não há partida para ele: nada começa | Tenta de novo a cada 10 s enquanto não tem plano; depois, uma vez por minuto |
| O site não entrega o acesso ao YouTube | A etapa falha com `The site gave no access to YouTube.` e é tentada de novo | A criação, 1 minuto depois (`BroadcastRetryInterval`); a mudança de título, no mínimo 30 s depois |
| O jogo não entra no servidor, ou não termina de carregar o mapa, na primeira vez | Fecha o jogo e começa de novo. Desde a imagem de 2026-12-25, o prazo recomeça a cada verificação em que o jogo está dentro do mapa: um jogo que já entrou não é reiniciado enquanto a transmissão é recusada ([A transmissão não inicia](#a-transmissão-não-inicia)). Tem teste unitário; **não foi visto** em produção com o YouTube recusando | `StartTimeout`: 3 min |
| O jogo está carregando um mapa (no começo, ou numa troca de mapa durante a transmissão) | Espera. Um jogo que só está carregando **não** recebe ordem de conectar de novo. Quando o mapa termina de carregar, os comandos de conexão são enviados outra vez | Conferido a cada 15 s (`CheckInterval`) |
| O jogo sai do servidor durante a transmissão | Manda `connect <endereço>` pelo console; se o jogo fechou, abre de novo | Primeira tentativa depois de 15 s; as seguintes a cada 90 s (`JoinTimeout`) |
| A captura morreu, ou ficou 15 s sem gravar um segmento novo | Para e reinicia o `ffmpeg` da captura | Conferido a cada 15 s (`CheckInterval`) |
| O envio parou de aceitar dados | Fecha e reabre o `ffmpeg` do envio, e reenvia o segmento. No teste de 2026-12-24 o servidor RTMP foi reiniciado no meio de uma transmissão: o envio reabriu 2 s depois, sem deixar segmento de fora | A cada 2 s |
| Um segmento não pôde ser lido, ou o `ffmpeg` do envio não pôde ser iniciado | Registra `A part of what was captured could not be sent and was left out.`, deixa aquele segmento de fora e segue com o próximo | A cada 2 s |
| O YouTube demorou demais para responder | Vale como uma falha comum: o programa registra e tenta de novo, em vez de parar. Uma transmissão que demora a encerrar não segura a próxima | Próximo ciclo |
| A criação da transmissão deu certo e a captura ou o envio falharam ao iniciar | A tentativa seguinte **reaproveita** a transmissão que já existe, em vez de criar outra | Próximo ciclo |
| O título ou a descrição não puderam ser mudados | Registra o aviso; a transmissão segue com o título anterior, e o programa tenta de novo | No mínimo 30 s depois |
| Um passo lançou uma exceção | Registra `The broadcast step failed and will be tried again.` e segue | Próximo ciclo |
| Um addon ou uma fonte da lista falta, mudou ou não pôde ser baixado (na branch de 2026-12-25, ainda não publicada) | Baixa o que falta ou mudou e remove o que saiu da lista, sempre com o jogo fechado. Um download que falha deixa o addon instalado como estava | Ao iniciar e a cada 6 h; 10 min depois de uma falha; com o jogo aberto, olha de novo a cada minuto |

## Onde olhar

| Quero saber... | Comando | Observação |
|---|---|---|
| O contêiner está de pé? | `docker compose ps` | Estado `running` |
| O que o programa fez? | `docker compose logs --tail 100 servidor-1` | Com `-f`, acompanha ao vivo |
| O que o jogo disse? | `docker compose exec servidor-1 tail -n 50 /tmp/runtime-stream/game.log` | Reescrito a cada abertura do jogo |
| O que está na tela? | O retrato da tela (abaixo) | Sem ligar a tela remota |
| O jogo está no servidor? Já carregou o mapa? | `status` e `getpos` pelo console do jogo (abaixo) | São as mesmas perguntas que o programa faz |
| A placa está sendo usada? | `nvidia-smi`, no host | Veja [A placa não é usada](#a-placa-não-é-usada-como-medir) |
| Quanto há na fila do atraso? | `docker compose exec servidor-1 du -sh /var/lib/match-stream/buffer` | Com um minuto de atraso: perto de 46 MB a 6000 kbit/s, perto de 91 MB a 12000 (o padrão do site desde a qualidade do vídeo configurável) |
| O que o site diz do servidor? | `curl -s <Url>/api/v1/servers/<identificador>` | É a mesma resposta que o programa lê para saber quem está jogando. É a API pública: não pede chave e não traz nada da transmissão |
| Como o site manda transmitir este servidor? A chave de transmissão vale? | O comando do plano (abaixo) | É o que o programa lê ao iniciar e uma vez por minuto |
| Que partidas o site já publicou? | `curl -s "<Url>/api/v1/matches?server=<identificador>"` | É de onde saem o placar do título e a descrição |
| Que atraso está valendo? | A linha `The broadcast "..." started. It reaches the viewers <atraso> late.` no log | O valor é fixado quando a transmissão começa |
| De que commit é a imagem que a máquina tem? | O comando do rótulo, em [Atualizar a imagem](#atualizar-a-imagem) | O rótulo `org.opencontainers.image.revision` da imagem |
| Que configuração o contêiner recebeu? | `docker compose exec servidor-1 env \| grep Stream__` | Mostra a chave de transmissão: não cole a saída em lugar nenhum |

**O comando do plano.** Ele faz, de dentro do contêiner, a mesma pergunta que o programa faz: `GET api/broadcast/settings`, com a chave de transmissão no cabeçalho `Authorization`. As aspas simples fazem as duas variáveis serem lidas **dentro** do contêiner, então a chave não aparece na tela nem fica no histórico do terminal:

```bash
docker compose exec servidor-1 sh -c 'curl -s -w "\n%{http_code}\n" -H "Authorization: $Stream__Hub__Key" "$Stream__Hub__Url/api/broadcast/settings"'
```

| Resposta | O que quer dizer |
|---|---|
| `200` e um JSON com `server`, `enabled`, `title`, `privacy`, `minimumPlayers`, `startAfterSeconds`, `stopAfterSeconds` e `delayInSeconds` (e, com a qualidade do vídeo no site, `videoWidth`, `videoHeight`, `framesPerSecond` e `videoBitrateInKbps`) | A chave vale, e esse é o plano. `"enabled":false` é a transmissão desligada no site |
| `401` e `{"error":"Unauthorized"}` | A chave não vale, e a resposta **não diz por quê**. As causas possíveis: `Stream__Hub__Key` está vazia ou não tem a forma `<id público do servidor>:<segredo>`; o identificador que vem antes dos dois-pontos não é de nenhum servidor do site; o segredo não confere (a chave foi trocada por uma nova ou removida no site, foi copiada pela metade, ou é a chave do **servidor de jogo**, da aba Chave, no lugar da de transmissão); ou o servidor de jogo está desativado no site |
| `404` | O site não tem esse endereço: `Stream__Hub__Url` errado, ou o site ainda não recebeu a versão com a transmissão |
| `429` | Mais de 60 pedidos por minuto, do mesmo endereço, nas duas rotas de transmissão do site (limite da v0.10.94). O programa faz, no máximo, cerca de 6 por minuto: se aparecer, algo além dele está pedindo |
| `000` | O contêiner não chega ao site |

> 📝 **Até a v0.10.93 do site, o `401` dizia o motivo** no campo `error`: `MissingToken`, `UnknownServer`, `InvalidKey` ou `Disabled`. Desde a v0.10.94, em produção desde a noite de 2026-12-24, toda recusa das duas rotas de transmissão é o mesmo `401 {"error":"Unauthorized"}` (as rotas do servidor de jogo continuam dizendo o motivo). Para saber qual das causas é, olhe o lado do site: a aba **Chave de transmissão** do servidor mostra o último pedido do programa desde que o site iniciou, e a aba do servidor mostra se ele está ativo.

As respostas `200`, `401` e `429` vêm do código e dos testes do site. O comando, nesta forma, **não foi executado** na máquina, até onde esta página sabe: na rodada de contêiner de 2026-12-24 o site era um substituto, que serve um arquivo e não confere a chave. Desde o fim desse dia o site está publicado. O que se sabe do site de produção: ele responde `401` a esse endereço sem chave; e, desde a noite de 2026-12-24, com a chave de transmissão no `.env`, **o programa** lê o plano dele (é a mesma pergunta que o comando faz).

## Comandos de rotina

### Subir, parar e ver o estado

```bash
docker compose up -d servidor-1
docker compose stop servidor-1
docker compose ps
```

`up -d` cria o contêiner se ele não existe, recria se a configuração ou a imagem mudou, e só inicia se ele estava parado. `stop` para sem apagar nada. Como a política é `restart: unless-stopped`, um contêiner que **você** parou continua parado depois de reiniciar a máquina; um que estava rodando volta sozinho no boot, e a Steam entra sozinha com a sessão do volume (visto em 2026-12-25, quando a máquina foi desligada e ligada).

### Ler os logs

```bash
docker compose logs --tail 100 servidor-1
docker compose logs -f servidor-1
docker compose logs --since 30m servidor-1 | grep -i "warn\|fail"
```

O terceiro mostra só os avisos e as falhas da última meia hora.

### Ver a tela sem ligar o VNC

O mesmo `ffmpeg` que captura a partida tira um retrato da tela virtual:

```bash
docker compose exec servidor-1 ffmpeg -loglevel error -f x11grab -video_size 1280x720 -i :0 -frames:v 1 -y /tmp/tela.png
docker compose cp servidor-1:/tmp/tela.png tela.png
```

`-f x11grab -i :0` lê a tela virtual `:0`; `-video_size 1280x720` lê o retângulo desse tamanho a partir do canto superior esquerdo, que é onde a janela do jogo fica. Com a tela de 1920x1080 e o jogo em 1080p (a qualidade do vídeo configurável), use `-video_size 1920x1080` para ver a janela inteira; `-frames:v 1` grava um quadro só; `-y` sobrescreve o arquivo anterior. O segundo comando copia a imagem do contêiner para a pasta atual da máquina. Para abri-la, traga-a para o seu computador:

```powershell
scp <usuario>@<ip-da-maquina>:l4d2-match-stream/tela.png .
```

É o jeito mais rápido de responder "o que está na tela agora?" sem pôr senha no `.env` nem recriar o contêiner.

### Falar com o console do jogo

O jogo é aberto com `-netconport 27999`: uma porta TCP local, de texto puro, que aceita comandos de console e devolve a saída. O programa usa essa porta para perguntar `status` e `getpos`, enviar os comandos de depois da conexão e mandar `quit`. A imagem não traz uma ferramenta pronta para isso; o comando abaixo usa um recurso do `bash` (`/dev/tcp`) para fazer à mão o que o `GameClient` faz:

```bash
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "status" >&3; timeout 2 cat <&3'
```

| Parte | O que faz |
|---|---|
| `exec 3<>/dev/tcp/127.0.0.1/27999` | Abre uma conexão TCP com a porta do console |
| `echo "status" >&3` | Envia o comando, com a quebra de linha |
| `timeout 2 cat <&3` | Lê a resposta por 2 segundos (o mesmo tempo que o programa espera) |

**Como ler a resposta.** Se a saída tiver uma linha `hostname:`, o jogo está num servidor. `Connection refused` significa que o jogo não está aberto. Troque `status` por outro comando para agir: `hidepanel info`, `gameui_hide`, `connect <endereço>`.

Estar no servidor **não basta** para o programa: ele também quer saber se o mapa terminou de carregar. Para isso, troque `status` por `getpos`:

| Resposta do `getpos` | O que o programa conclui |
|---|---|
| Nenhuma linha `setpos` | O jogo ainda está carregando (`Loading`) |
| `setpos 0.000000 0.000000 0.000000;...` | Idem: a posição zero é a de quem ainda não entrou no mapa |
| `setpos` com uma posição de verdade | O jogo está dentro do mapa (`Playing`) |

No teste de 2026-12-24, o `hostname:` apareceu 14 s depois de o jogo ser aberto, e a posição só deixou de ser zero aos 33 s. Nesse intervalo, o `status` mostrava o cliente como `spawning`; depois, como `active`. O porquê dessa pergunta dupla está em [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta).

### Atualizar a imagem

O `Build and publish` publica uma imagem nova a cada mudança na `main` ([Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina)). **Este repositório não atualiza nenhuma máquina:** desde 2026-12-25 o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` não existem mais, e o repositório público não tem runner, nem ambiente `homelab`, nem workflow que toque numa máquina. O motivo está em [Por que o deploy saiu deste repositório](06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório).

**Na máquina do projeto, quem busca a imagem é a própria máquina.** Um job agendado (a cada meia hora, e à mão) de um repositório privado do dono do projeto, num runner desse repositório instalado na máquina, roda um script que a configuração da própria máquina instalou. O script baixa a imagem, lê de que commit ela foi construída e pega o `deploy/docker-compose.yml` desse commit. Para cada servidor que está rodando: se ele já está com essa imagem e esse Compose, nada acontece; se está no ar, é pulado e fica para a rodada seguinte (o script nunca espera); senão, é recriado. No fim, as imagens antigas são apagadas. O passo a passo está em [Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem). O conjunto rodou de ponta a ponta em 2026-12-25, com o servidor fora do ar; uma execução que encontra o servidor no ar e o pula não foi vista ([o que foi e o que não foi testado](06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)).

**À mão**, em qualquer máquina, são os comandos do [`README.pt.md`](../../README.pt.md) (seção *Atualização*). Primeiro, a pergunta "há transmissão no ar?":

```bash
cd ~/l4d2-match-stream
docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"
```

Sem transmissão no ar, o comando **não imprime nada**. Se imprimir um número, o jogo (`hl2_linux`) ou o codificador (`ffmpeg`) está rodando: espere a transmissão acabar. É a mesma pergunta que o script da máquina faz ([Como o script sabe que um servidor está no ar](06-deploy-por-pipeline.md#como-o-script-sabe-que-um-servidor-está-no-ar)). Depois:

```bash
docker compose pull
docker compose up -d servidor-1
```

| Comando | O que faz |
|---|---|
| `docker compose pull` | Baixa a `latest` nova, se houver. A imagem é pública: não pede chave |
| `docker compose up -d servidor-1` | Recria o contêiner com a imagem nova. **Encerra uma transmissão que está no ar** (a regra 2 de [Antes de tudo](#antes-de-tudo-três-regras)) |

O login e o jogo ficam, porque moram no volume. Para apagar as imagens antigas que ficaram sem uso, `docker image prune -f`.

> ⚠️ **Atenção.** O `docker-compose.yml` e a imagem **mudam juntos**. Se a imagem nova veio de um commit que mexeu no Compose, pegue o `deploy/docker-compose.yml` desse commit antes do `up -d`. O commit está no rótulo da imagem:

```bash
docker image inspect ghcr.io/altair-sossai/l4d2-match-stream:latest --format '{{index .Config.Labels "org.opencontainers.image.revision"}}'
```

A resposta é o commit de que a imagem foi construída (`651a247...` na imagem que a própria máquina buscou na tarde de 2026-12-25; a anterior, do mesmo dia, era a `61830e7...`). É também o jeito de **conferir** qual código a máquina tem. Se a resposta não é o commit que você esperava, veja [A imagem nova não chegou](#a-imagem-nova-não-chegou).

### Mudar uma configuração da transmissão

Desde 2026-12-24, como um servidor é transmitido **não está mais no `.env`**. Está no site, na aba **Transmissão** do servidor de jogo:

| Quero... | Campo no site |
|---|---|
| Parar de transmitir este servidor, ou voltar a transmitir | **Transmitir as partidas deste servidor** |
| Mudar o título | **Título da transmissão** (`{campaign}`, `{score}`, `{server}`, `{date}`; até 100 caracteres) |
| Mudar quem vê | **Quem pode assistir à transmissão** (Pública, Não listada, Privada) |
| Mudar com quantos jogadores a transmissão começa | **Jogadores necessários para transmitir** (1 a 30; 4 por padrão, eram 6 até 2026-12-24) |
| Mudar a espera antes de começar e de terminar | **Segundos antes de a transmissão começar** (0 a 600; 30) e **Segundos antes de a transmissão terminar** (30 a 3600; 300) |
| Mudar o atraso | **Atraso da transmissão, em segundos** (60 a 900; 60) |

Depois de **Salvar**, não há nada a fazer na máquina: o programa relê o plano uma vez por minuto. Não recrie o contêiner por causa disso.

| O que muda | Quando passa a valer |
|---|---|
| Ligar e desligar, jogadores necessários, segundos antes de começar e de terminar | Em até um minuto, inclusive com uma transmissão no ar. Desligar no meio de uma partida encerra a transmissão depois dos segundos de espera do fim, como se a partida tivesse acabado |
| Título, privacidade, atraso | Na **próxima** transmissão. A que está no ar fica com o que tinha ao começar |

**Como conferir:** o comando do plano, em [Onde olhar](#onde-olhar), mostra o que o site está entregando. O programa não escreve linha nenhuma no log quando lê o plano.

O que continua no `.env`, e ainda pede `docker compose up -d servidor-1` para mudar: o endereço do site, a chave de transmissão, `Stream__Broadcast__Kind` e a senha da tela remota. O mesmo vale para o segundo arquivo do servidor, o dos addons, das fontes e dos comandos da HUD ([Acrescentar ou tirar um addon](#acrescentar-ou-tirar-um-addon-da-transmissão)).

### Trocar a chave de transmissão

Para quando a chave vazou, foi perdida, ou o log mostra `Unauthorized` para `api/broadcast/settings`. Faça **fora de partidas**: o último passo recria o contêiner.

1. No site, na aba **Chave de transmissão** do servidor de jogo, use **Gerar uma chave de transmissão**. A chave aparece **uma vez**; copie-a. A antiga deixa de valer nesse instante.
2. Na máquina, abra o `servidor-1.env` num editor e troque o valor de `Stream__Hub__Key`. Não use `echo` com a chave na linha de comando: ela ficaria no histórico do terminal.
3. `docker compose up -d servidor-1`.
4. Confira com o comando do plano: `200`.

Entre o passo 1 e o 3 o programa segue com o último plano que leu, mas o site recusa os pedidos dele: o log mostra `Unauthorized` uma vez por minuto, e nenhuma transmissão é criada pelo YouTube. Não existe "desfazer": o site só guarda o resumo (*hash*) da chave, então a antiga não volta e a nova não pode ser lida de novo. Perdeu, gere outra.

Trocar a chave **não** mexe nas chaves do YouTube nem no canal. Este roteiro vem do código e dos manuais. A primeira chave do servidor foi gerada no site e posta no `.env` pelo dono do projeto na noite de 2026-12-24; a **troca** de uma chave por outra não foi executada.

Desde a v0.10.94 do site, a mesma aba tem o botão **Remover a chave de transmissão**: o servidor fica sem chave nenhuma, e o programa passa a receber `401` até alguém gerar outra e colá-la no `.env`. Serve para cortar o acesso de uma máquina sem pôr outra no lugar. A aba mostra também o último pedido do programa, contado desde que o site iniciou: é um jeito de saber, pelo site, se a máquina está perguntando.

### Acrescentar ou tirar um addon da transmissão

> ⚠️ **Na branch, ainda não publicado (2026-12-25).** Este roteiro vale para a imagem que tem o instalador de addons e de fontes ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)). A imagem publicada nesse dia não tem: nela, um addon só entra copiando o arquivo para a pasta `addons` do jogo, no volume. O roteiro vem do código e de uma execução do programa novo no contêiner de verdade ([o registro](../05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)); na imagem publicada, **não foi testado**.

Um addon da transmissão é um item da Workshop da Steam. Para o programa, ele é **um número numa lista**: o número no fim do endereço do item. A lista fica no `servidor-1.settings.env`, o segundo arquivo do servidor, ao lado do `servidor-1.env`. Esse arquivo não tem segredo.

| Quero... | O que fazer no `servidor-1.settings.env` |
|---|---|
| Acrescentar um addon | Mais uma linha `Stream__Addons__Workshop__N=<número>`, com o índice seguinte (`__0`, `__1`, `__2`...). Antes disso, o addon entra na seção **Créditos** dos três READMEs |
| Tirar um addon | Apagar a linha dele |
| Acrescentar uma fonte | Mais uma linha `Stream__Addons__Fonts__N=<endereço https>`, de um arquivo `.ttf` ou `.otf`, ou de um `.zip` com fontes |
| Tirar todos os addons | Apagar todas as linhas `Stream__Addons__Workshop__N`. O programa remove todo `workshop_*` da pasta |

Depois:

1. **Recriar o contêiner, fora de uma partida.** As variáveis só entram num contêiner quando ele é criado: `docker compose up -d servidor-1`. Recriar encerra uma transmissão que esteja no ar (a regra 2 de [Antes de tudo](#antes-de-tudo-três-regras)). Onde uma automação cuida dos contêineres, é esperar que ela recrie o servidor, com ele fora do ar.
2. **Esperar o programa.** Ele confere as listas ao iniciar: baixa o que falta, baixa de novo o que o autor atualizou e remove o que saiu da lista. Depois confere a cada 6 horas, e 10 minutos depois de uma falha. **Nunca com o jogo aberto**: se há uma partida, ele espera o jogo fechar, olhando a cada minuto.
3. **Ler o log.** `docker compose logs servidor-1 | grep -i -E "addon|workshop|font"`.
4. **Ver na transmissão seguinte.** O jogo só carrega um addon quando é aberto, e liga sozinho todo `.vpk` que encontra na pasta.

O que as linhas do log dizem, no formato das outras (data e hora, nível, classe):

```text
... info: L4D2MatchStream.Addons.FontInstaller[0] 5 font files of <endereço> were installed.
... info: L4D2MatchStream.Addons.WorkshopInstaller[0] The addon <título> (Workshop item <número>) was installed.
... info: L4D2MatchStream.Addons.WorkshopInstaller[0] The addon workshop_<número>.vpk left the list and was removed.
... warn: L4D2MatchStream.Addons.WorkshopInstaller[0] The Workshop item <número> was not installed: Steam gave no file of the game for it.
```

O trecho mostra o **texto** das linhas, lido no código, e não uma saída copiada. Um addon que já está em dia não escreve linha nenhuma: o silêncio, depois da primeira vez, é o normal.

| O que saber | |
|---|---|
| Um `.vpk` posto à mão na pasta | O programa não toca nele, e o jogo o carrega. Só os arquivos `workshop_<número>.vpk` são do programa |
| A Steam fora do ar | Nada é instalado nem removido; o que está na pasta fica. Nova tentativa em 10 minutos |
| Uma fonte | É baixada uma vez por endereço e **nunca** é atualizada nem removida pelo programa |
| O primeiro download num volume novo | Um dos addons em uso tem 603 MB. Espere a linha `was installed` antes de contar com ele ([ponto de atenção 41](../06-pontos-de-atencao.md#41-um-volume-novo-baixa-centenas-de-megabytes-antes-de-ter-os-addons)) |
| A HUD de casting | Além do addon e da fonte, pede quatro linhas de comandos no mesmo arquivo (`Stream__Game__StartCommands__0` a `__2` e `Stream__Game__ConnectedCommands__4`). O modelo `deploy/server.settings.env.example` traz todas |
| Onde conferir os arquivos | `docker compose exec servidor-1 ls -l "/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2/left4dead2/addons"` (não executado para esta página) |

### Desligar e ligar a máquina

A máquina pode ser desligada quando não há partida. **Desligar durante uma transmissão corta a transmissão**: o contêiner recebe o sinal de parada e tem os 45 s do `stop_grace_period` para encerrar, sem esperar a fila do atraso esvaziar (a regra 2 de [Antes de tudo](#antes-de-tudo-três-regras)).

| O que fazer | Como |
|---|---|
| Desligar | `sudo poweroff`, por SSH (pede a senha do dono da máquina), ou um toque curto no botão de ligar |
| Ligar | Só pelo **botão**. O Wake on LAN está desligado na máquina: não há como ligá-la pela rede |

Depois de ligar, não há nada a fazer à mão. Volta sozinho: o Docker, o firewall, o contêiner (pela política `restart: unless-stopped`, desde que você não o tenha parado antes) e a Steam, que entra na conta com a sessão guardada no volume. Confira com o [checklist rápido de saúde](#checklist-rápido-de-saúde). O runner deste repositório, que também voltava sozinho, não existe mais desde 2026-12-25: a atualização da imagem está em [Atualizar a imagem](#atualizar-a-imagem).

> ✅ **Testado em 2026-12-25.** O dono da máquina a desligou e ligou, e tudo voltou sozinho: o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, e os dois *runners* do GitHub Actions que a máquina tinha naquela manhã (o deste repositório deixou de existir no mesmo dia). Foi o primeiro reinício de verdade desde a correção que entrega a placa de vídeo ao contêiner por `devices:` ([ponto de atenção 28](../06-pontos-de-atencao.md#28-o-contêiner-perde-a-placa-de-vídeo-quando-o-systemd-recarrega-as-unidades-na-máquina)), e o primeiro boot com a espera de até 60 s do Docker pelos arquivos de dispositivo da placa, posta na noite de 2026-12-24. Foi **um** teste: depois de ligar a máquina, o checklist continua valendo. Ligar pela rede (Wake on LAN) continua **não testado**.

## As linhas do log

O programa escreve uma linha por acontecimento, em inglês, com data e hora no fuso do `TZ`. Uma sessão saudável, com os horários do teste ponta a ponta de 2026-12-23:

```text
2026-12-23 23:11:51 info: L4D2MatchStream.Game.GameClient[0] The game was started to join <endereço>.
2026-12-23 23:11:51 info: L4D2MatchStream.Sessions.StreamDirector[0] A match started on <servidor>. Joining <endereço>.
2026-12-23 23:12:08 info: L4D2MatchStream.Capture.CaptureEncoder[0] The capture was started.
2026-12-23 23:12:08 info: L4D2MatchStream.Sessions.StreamDirector[0] The broadcast "<título>" started. It reaches the viewers 00:01:00 late.
2026-12-23 23:13:11 info: L4D2MatchStream.Publishing.DelayedPublisher[0] The stream was opened.
```

O jogo levou 17 segundos para entrar no servidor, e o envio abriu 63 segundos depois da captura: o minuto de atraso, mais o tempo de fechar o primeiro segmento.

> ⚠️ **Atenção: a ordem mudou em 2026-12-24.** O trecho acima é do programa de 2026-12-23, que começava a captura assim que o jogo respondia `hostname:`. O programa de hoje espera o mapa terminar de carregar, cria a transmissão e **só então** começa a captura. A ordem das linhas passa a ser:
>
> ```text
> ... GameClient[0] The game was started to join <endereço>.
> ... StreamDirector[0] A match started on <servidor>. Joining <endereço>.
> ... StreamDirector[0] The broadcast "<título>" started. It reaches the viewers 00:01:00 late.
> ... CaptureEncoder[0] The capture was started.
> ... DelayedPublisher[0] The stream was opened.
> ... BroadcastJournal[0] The title of the broadcast became "<título com o placar>".
> ```
>
> A última linha só aparece quando o site publica um resultado e o atraso passa. Os horários foram deixados de fora: o trecho mostra a **ordem** das linhas, lida no código, e não uma medição. Os tempos da segunda rodada estão em [Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24).

| Linha | Quem escreve | O que significa |
|---|---|---|
| `The game was started to join ...` | `GameClient` | O `stream-game` foi chamado. Com a qualidade do vídeo configurável, a linha diz o tamanho: `The game was started at 1920x1080 to join ...` |
| `A match started on ... Joining ...` | `StreamDirector` | O detector viu jogadores suficientes pelo tempo dos **Segundos antes de a transmissão começar**, com a transmissão ligada no site. Desde a imagem de 2026-12-25, também é preciso que o site informe um **modo de partida carregado** no servidor (`configuration` preenchido) |
| `The broadcast "..." started. It reaches the viewers ... late.` | `StreamDirector` | O jogo terminou de carregar o mapa e a transmissão foi criada (no YouTube, ou o endereço RTMP foi escolhido). O tempo no fim é o atraso que vale para esta transmissão: o do site, ou o da configuração |
| `The capture was started.` | `CaptureEncoder` | O `ffmpeg` da captura começou a gravar segmentos. Com a qualidade do vídeo configurável, a linha diz o vídeo: `The capture was started at 1920x1080, 60 frames per second and 12000 kbps.` É o jeito mais rápido de saber com que qualidade uma transmissão foi ao ar |
| `The title of the broadcast became "..."` | `BroadcastJournal` | O título e a descrição foram reescritos (no YouTube; com `Kind=Rtmp`, só a linha aparece) |
| `The stream was opened.` | `DelayedPublisher` | O `ffmpeg` do envio abriu. Aparece cerca de um minuto depois da captura, e de novo a cada reinício da captura |
| `The capture was stopped.` | `CaptureEncoder` | A captura parou: fim da partida, ou reinício por travamento |
| `The game was closed.` | `GameClient` | O jogo recebeu `quit` (e foi encerrado à força se não saiu em 10 s) |
| `The match ended. The broadcast goes on until what was captured is sent.` | `StreamDirector` | Fim da partida. A fila ainda tem cerca de um minuto para enviar |
| `The broadcast ended.` | `StreamDirector` | A fila esvaziou e a transmissão foi encerrada |
| `The site could not be reached: ...` | `HubClient` | Falha de rede até o site |
| `The site took too long to answer.` | `HubClient` | O site não respondeu em 10 s |
| `The site answered <Status> for <endereço>.` | `HubClient` | O site respondeu com erro. O fim do endereço diz qual chamada: `api/broadcast/settings` (o plano; com `Unauthorized`, é a chave de transmissão), `api/broadcast/youtube-token` (o acesso ao YouTube: `Unauthorized`, `Conflict` ou `BadGateway`), `api/v1/servers/...` (quem está no servidor) ou `api/v1/matches...` (as partidas, usadas no título e na descrição) |
| `The answer of the site could not be read: ...` | `HubClient` | O site respondeu algo que não é o JSON esperado |
| `The game did not join the server in time and will be started again.` | `StreamDirector` | 3 minutos sem o jogo ficar dentro do mapa: sem `hostname:` no `status`, ou sem uma posição de verdade no `getpos`. Até a imagem de 2026-12-24, os 3 minutos contavam desde a abertura do jogo; desde a de 2026-12-25, contam desde a última verificação em que ele estava dentro do mapa |
| `The game is not on the server. Joining ... again.` | `StreamDirector` | O jogo saiu do servidor durante a transmissão |
| `The addon ... (Workshop item ...) was installed.` | `WorkshopInstaller` | Um addon foi baixado, novo ou atualizado. Na branch de 2026-12-25, ainda não publicada, como as três linhas de baixo ([todas as linhas](../03-codigo/13-addons-e-fontes.md#o-que-aparece-no-log)) |
| `The addon ... left the list and was removed.` | `WorkshopInstaller` | Um addon que o programa tinha trazido saiu da lista e foi apagado |
| `... font files of ... were installed.` | `FontInstaller` | Um endereço de fonte foi instalado, pela primeira e única vez |
| `The Workshop item ... was not installed: ...`, `... could not be downloaded: ...`, `Steam ... about the Workshop items.` | `WorkshopInstaller` | A Steam não entregou um item, um download falhou ou a Steam não respondeu. O que está instalado fica; nova tentativa em 10 minutos |
| `The console of the game did not take the commands: ...` | `GameClient` | A porta do console não respondeu |
| `The stream stopped taking data and will be opened again: ...` | `DelayedPublisher` | O `ffmpeg` do envio caiu (o destino recusou ou a rede falhou) |
| `The stream said: ...` | `DelayedPublisher` | Uma linha de erro do `ffmpeg` do envio. A chave de stream aparece como `<hidden>` |
| `A part of what was captured could not be sent and was left out.` | `DelayedPublisher` | Um segmento não pôde ser enviado por um erro que não é de rede. Ele foi deixado de fora e o envio seguiu. A causa vem logo abaixo |
| `The title and the description of the broadcast could not be changed: ...` | `BroadcastJournal` | O YouTube recusou a mudança, ou demorou demais. A transmissão segue com o título anterior |
| `The broadcast step failed and will be tried again.` | `StreamWorker` | Uma exceção num passo. A causa vem logo abaixo; com YouTube, é `YouTube answered <código>: ...` |
| `The broadcast could not be ended: ...` | `StreamDirector` | O pedido de encerramento falhou, ou demorou demais |

> **A chave não aparece no log.** O endereço de envio leva a chave de stream do YouTube no fim. Antes de escrever uma linha do `ffmpeg` do envio, o programa troca a chave por `<hidden>`. No teste de 2026-12-24, com um endereço RTMP inalcançável e uma chave de mentira, a chave apareceu **0 vezes** no log do contêiner e `<hidden>` apareceu 42 vezes. Detalhes em [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

As mensagens de erro do `ffmpeg` da captura e as do `stream-game` (`The game is not installed in ...`, `The Steam Linux Runtime 1.0 is not installed in ...`) aparecem no mesmo log, sem data na frente.

## Checklist rápido de saúde

- [ ] `docker compose ps`: `servidor-1` está `running`.
- [ ] `docker compose logs --since 1h servidor-1`: nenhum aviso repetido.
- [ ] `curl -s -o /dev/null -w '%{http_code}\n' <Url>/api/v1/servers/<identificador>`, na máquina: `200`.
- [ ] O comando do plano, em [Onde olhar](#onde-olhar): `200`, com `"enabled":true` se o servidor é para estar sendo transmitido.
- [ ] `nvidia-smi`, no host: a placa aparece.
- [ ] O retrato da tela não mostra uma janela de login da Steam.
- [ ] `df -h /var/lib/docker`: há espaço livre.
- [ ] `VNC_PASSWORD` está vazio no `.env`.

## Sintomas e causas

| Sintoma | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| Há partida no servidor e o log não diz nada | A transmissão está **desligada no site**. É como todo servidor começa, e é o freio da fase de preparação | O comando do plano: `"enabled":false` | Ligar **Transmitir as partidas deste servidor**, na aba Transmissão do servidor. O programa lê em até um minuto |
| Idem | Menos humanos nos times que os **Jogadores necessários para transmitir** (4 por padrão; eram 6 até 2026-12-24), ou ainda não passaram os **Segundos antes de a transmissão começar** (30 por padrão) | O `curl` do site: conte os `"isBot":false` em `survivors` e `infected`. O comando do plano: `minimumPlayers` e `startAfterSeconds` | Esperar, ou ajustar os dois campos no site |
| Idem | O servidor **não tem um modo de partida carregado** (é o jogo puro), ou o site não o informa. A regra é de 2026-12-25 e está na imagem publicada nesse dia (a de 2026-12-24 não conferia isso). **Visto** no teste em produção desse dia, com um jogador: com o servidor ainda no jogo comum, o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s | No `curl` do site, dentro de `"server"`, o campo `"configuration"` vem vazio ou não vem | Carregar o modo de partida no servidor de jogo. Um servidor que nunca carrega um modo de partida nunca é transmitido, de propósito ([caso 15](#caso-15-a-conta-de-transmissão-aparecia-como-sobrevivente-no-começo)) |
| `The site answered Unauthorized for .../api/broadcast/settings.`, a cada 10 s desde que o contêiner subiu; nada começa | A chave de transmissão do `.env` não vale, e o programa nunca leu um plano | O comando do plano responde `401`. Desde a v0.10.94 do site a resposta não diz o motivo: confira a chave do `.env` e, no site, a aba **Chave de transmissão** do servidor | [Trocar a chave de transmissão](#trocar-a-chave-de-transmissão) |
| A mesma linha, uma vez por minuto, num contêiner que funcionava | Alguém gerou outra chave de transmissão no site, removeu a chave (botão **Remover a chave de transmissão**, da v0.10.94), ou desativou o servidor. O programa segue com o último plano que leu, mas não consegue mais o acesso ao YouTube | Idem | Idem |
| Idem | O site não informa o endereço do servidor de jogo | No mesmo `curl`, `"address"` vem `null` | Corrigir o cadastro do servidor no site |
| `The site could not be reached` ou `took too long to answer`, repetidos | **Site fora do ar** ou a máquina sem internet | O `curl` do site, na máquina | Veja [O site fora do ar](#o-site-fora-do-ar) |
| `The site answered NotFound for .../api/broadcast/settings.` | `Stream__Hub__Url` aponta para outro lugar, ou o site ainda não tem a versão com a transmissão. **Não observado**: vem da leitura do código | O comando do plano responde `404` | Corrigir o `.env`, ou atualizar o site |
| O contêiner reinicia sem parar, e o log traz `Stream:Hub:Url must be an https address.` | `Stream__Hub__Url` está vazio ou não é `https`. O programa se recusa a iniciar para não enviar a chave de transmissão em texto claro. **Não observado**: vem da leitura do código e dos testes. A regra é de 2026-12-24 e foi publicada na noite desse dia (pull request #6); desde a segunda revisão, só passa um endereço `https`, ou `http` da própria máquina, e `Stream__Hub__AllowHttp=true` deixa passar qualquer outro, para testes ([Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)) | `docker compose logs --tail 20 servidor-1` (o `exec` não serve: o contêiner não fica de pé) | Corrigir o endereço no `.env` e rodar `docker compose up -d servidor-1` |
| Idem ao primeiro sintoma: há partida e o log não diz nada | O endereço que o site informa não tem a forma `host:porta` (só letras, números, pontos e hífens, sem começar por hífen nem por ponto, e uma porta) | No `curl` do site, olhar `"address"` | Corrigir o cadastro do servidor no site. Veja [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta) |
| `The game is not installed in ...` | **O jogo não abre**: não foi instalado no volume | O teste da etapa 9 da [Primeira configuração](02-primeira-configuracao.md) | Veja [O jogo não abre](#o-jogo-não-abre) |
| `The Steam Linux Runtime 1.0 is not installed in ...` | O runtime não veio com o jogo, ou a instalação não terminou | Idem | [Caso 6](#caso-6-unable-to-load-module-engineso) |
| A Steam mostra `Steam now requires user namespaces to be enabled` | Faltam as opções `security_opt` no Compose | `docker inspect --format '{{.HostConfig.SecurityOpt}}' <contêiner>` | [Caso 1](#caso-1-steam-now-requires-user-namespaces-to-be-enabled) |
| A janela da Steam fica preta depois do login | A Steam foi iniciada por baixo do VirtualGL (imagem antiga) | `grep -c vglrun /usr/local/bin/stream-entrypoint`, dentro do contêiner | [Caso 2](#caso-2-tela-preta-depois-do-login) |
| A Steam "sumiu": nenhuma janela na tela | Ela inicia escondida | O retrato da tela mostra só o fundo | [Caso 3](#caso-3-a-steam-inicia-escondida) |
| O jogo é iniciado e morre em seguida, quando aberto pela Steam | `/etc/machine-id` vazio dentro do contêiner da Steam | `game.log` | [Caso 4](#caso-4-o-jogo-abortava-ao-abrir-pela-steam) |
| Uma janela "Processing Vulkan shaders" fica parada na tela | O jogo foi aberto pela Steam, e não pelo `stream-game` | `docker compose exec servidor-1 env \| grep Stream__Game__Executable` | [Caso 5](#caso-5-processing-vulkan-shaders-e-o-jogo-desenhando-na-cpu) |
| `game.log` diz `Unable to load module engine.so` | O jogo foi aberto fora do Steam Linux Runtime 1.0 | `game.log` | [Caso 6](#caso-6-unable-to-load-module-engineso) |
| `The game did not join the server in time ...` a cada 3 minutos | **O jogo não conecta**: a Steam sem login, o servidor inalcançável ou cheio, ou a conta barrada; ou o mapa não termina de carregar | O retrato da tela; `status` e `getpos` pelo console; `game.log` | Veja [O jogo não conecta](#o-jogo-não-conecta) |
| A transmissão demora mais para começar do que antes | Nada: desde 2026-12-24 o programa espera o mapa carregar antes de criar a transmissão | `getpos` pelo console responde uma posição de verdade pouco antes de `The broadcast "..." started.` | Esperar |
| A imagem da transmissão está preta, ou parada na tela de carregamento | Programa antigo (anterior a 2026-12-24), que ia ao ar durante o carregamento | O commit da imagem (`org.opencontainers.image.revision`) | Atualizar a imagem. Veja [Caso 12](#caso-12-a-transmissão-começava-na-tela-de-carregamento-e-ficava-preta) |
| Mudei o atraso, o título ou a privacidade no site, e a transmissão no ar continua como estava | Uma transmissão no ar fica com o atraso, o molde do título e a privacidade com que começou | O comando do plano mostra o valor novo; a linha `It reaches the viewers ... late.` mostra o atraso que está valendo | Nada: vale na próxima transmissão |
| `The broadcast step failed and will be tried again.`, com `The site gave no access to YouTube.` | O site não entregou o token de acesso: chave de transmissão recusada (`Unauthorized`), chaves do YouTube não salvas no site (`Conflict`) ou recusadas pelo Google (`BadGateway`) | A linha `The site answered ... for .../api/broadcast/youtube-token.`, logo antes | Veja [A transmissão não inicia](#a-transmissão-não-inicia) |
| O título não mostra o placar, ou mostra um placar antigo | O placar vem das estatísticas do site: só muda quando um mapa termina, e ainda espera o atraso. O resultado do último mapa só chega ao site quando a rodada seguinte começa | O `curl` das partidas (em [Onde olhar](#onde-olhar)) | Esperar. Veja [O título ou a descrição estão errados](#o-título-ou-a-descrição-estão-errados) |
| `The site answered ... for api/v1/matches...` | O site recusou a leitura das partidas | O `curl` das partidas | A transmissão segue com o título que tinha. Conferir o site |
| `The title and the description of the broadcast could not be changed: ...` | O YouTube recusou a mudança, ou o site não entregou o acesso ao YouTube | A linha traz a resposta do Google, ou `The site gave no access to YouTube.` | Tabela "E se...?" em [Canal do YouTube](03-canal-do-youtube.md) |
| `A part of what was captured could not be sent and was left out.` | Um segmento da fila não pôde ser lido ou o `ffmpeg` do envio não iniciou | A exceção logo abaixo da linha | Se for uma vez, nada: o público perde 2 s. Se repetir, ler a exceção (disco, permissão, `ffmpeg`) |
| `The broadcast step failed ...` com `YouTube answered ...`, uma vez por minuto | **A transmissão não inicia**: credenciais, API ou liberação do canal | A linha traz a resposta do Google | Tabela "E se...?" em [Canal do YouTube](03-canal-do-youtube.md) |
| A captura começou e nada chega ao destino no primeiro minuto | Nada: é o atraso | `The stream was opened.` aparece cerca de um minuto depois de `The capture was started.` | Esperar |
| `The stream stopped taking data and will be opened again` repetido | O destino recusa o vídeo: endereço RTMP errado, rede, ou o YouTube rejeitando a chave | `du -sh` do buffer cresce | Veja [O disco do buffer](#o-disco-do-buffer) |
| A imagem tem um painel de boas-vindas por cima | O MOTD do servidor não foi fechado | O retrato da tela | [Caso 8](#caso-8-o-painel-de-boas-vindas-cobrindo-a-imagem) |
| Ouve-se a voz dos jogadores na transmissão | O espectador recebe o chat de voz dos dois times, e o som do jogo vai inteiro para a captura | Assistir à transmissão | Por decisão de 2026-12-24, o chat de voz fica ligado por enquanto. Para desligar: veja [Pontos de atenção](../06-pontos-de-atencao.md#16-o-chat-de-voz-dos-dois-times-vai-ao-ar) |
| A imagem anda aos trancos, com som | A ordem das entradas do `ffmpeg` foi trocada por uma configuração sua | `env \| grep Stream__Capture` | [Caso 7](#caso-7-quadros-repetidos-e-perdidos-na-captura) |
| A imagem anda aos trancos, CPU alta, `GPU-Util` em 0% | **A placa não é usada** pelo jogo | `nvidia-smi` e `docker stats` | Veja [A placa não é usada](#a-placa-não-é-usada-como-medir) |
| A imagem anda aos trancos, com a placa **em uso** e com folga (13 % no caso visto) | O jogo desenha poucos quadros novos por segundo (cerca de 17 no caso visto), e a captura, a 60, grava o mesmo quadro várias vezes. A fila de desenho do jogo em várias *threads* (`mat_queue_mode -1`) não anda bem por baixo do VirtualGL. Visto na transmissão da manhã de 2026-12-25, com a imagem de 2026-12-24; a imagem publicada nesse dia já abre o jogo com `0` | `mat_queue_mode` pelo console do jogo: o valor certo é `0`. E o commit da imagem (`org.opencontainers.image.revision`) | [Caso 14](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60) |
| A transmissão começa com a visão de um sobrevivente e o placar aberto | A conta entrou no servidor antes de o modo de partida carregar: sem o plugin da câmera, o jogo deu a ela um sobrevivente. Visto na transmissão da manhã de 2026-12-25, por cerca de um minuto e meio, com a imagem de 2026-12-24. Desde a imagem publicada nesse dia, o programa não entra num servidor sem modo de partida | O commit da imagem (`org.opencontainers.image.revision`): uma imagem anterior a 2026-12-25 não tem a regra. O `curl` do site: `"configuration"` vazio em `"server"`; no servidor de jogo, nenhum modo de partida carregado | [Caso 15](#caso-15-a-conta-de-transmissão-aparecia-como-sobrevivente-no-começo) |
| Em terceira pessoa, a câmera olha para o chão e não acompanha o jogador | O plugin da câmera do servidor de jogo é anterior ao 1.4.0. Visto na transmissão de 2026-12-25, com o 1.3.0 | `sm plugins list` no servidor de jogo: a versão do `l4d2_stream_camera` | [Caso 16](#caso-16-a-câmera-em-terceira-pessoa-olhava-para-o-chão) |
| Um painel com os jogadores e quem está pronto cobre a esquerda da imagem, antes de a rodada começar | O painel do *ready-up* do modo de partida, desenhado para a conta como para qualquer espectador. Visto em 2026-12-24 e, no ar, em 2026-12-25 | `sm plugins list` (a versão do plugin da câmera) e `sm_cvar stream_camera_hide_ready_panel`, no servidor de jogo | [Caso 17](#caso-17-o-painel-do-ready-up-cobria-a-esquerda-da-imagem) |
| Em terceira pessoa, pedaços do mapa não são desenhados | **Não reproduzido.** Visto na transmissão da manhã de 2026-12-25, com o plugin 1.3.0. A hipótese, não provada, é o ângulo solto da câmera antiga; ela continua por ver numa partida de verdade com o plugin novo | Anotar o mapa, o lugar e a versão do plugin da câmera | [Ponto de atenção 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa) |
| `The capture was stopped.` e `The capture was started.` se alternando a cada 15 s | **Captura travada**: o `ffmpeg` morre ou não grava | As linhas de erro do `ffmpeg` no log | Veja [A captura travada](#a-captura-travada) |
| O chat do servidor avisa que a conta foi movida para espectador por *lerp* | O jogo abriu com as configurações de rede padrão | Os argumentos em `Stream__Game__Arguments` | [Caso 10](#caso-10-o-aviso-de-lerp) |
| `The game is not on the server. Joining ... again.` | **A conta foi expulsa** ou caiu | O console e o log do servidor de jogo | Veja [A conta foi expulsa do servidor](#a-conta-foi-expulsa-do-servidor) |
| A mesma linha **repetida a cada 47 s, mais ou menos**, com o jogo aberto | `STREAM_GPU=0` no `.env`: o jogo é desenhado sem a placa de vídeo e fica lento demais para responder ao console. Visto em 2026-12-24 | `docker compose exec servidor-1 printenv STREAM_GPU`; o processo `hl2_linux` acima de 200% de processador (cerca de 245% no caso visto, contra cerca de 120% com a placa) | Apagar a linha `STREAM_GPU=0` do `.env` (vale o `1` da imagem) e aplicar com `docker compose up -d servidor-1` |
| A conta é expulsa por "All players idle" | O servidor está fora de um modo de partida, só com espectadores humanos | O servidor não tem um modo carregado | [Caso 9](#caso-9-all-players-idle) |
| A conta entra na fila, é puxada para um time ou conta como espectador esperando vaga | Plugins antigos, ou `l4d2_broadcast_accounts` fora da lista do modo | `sm plugins list` no servidor de jogo | [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md) |
| A conta sai do servidor com `The server has no players` | Ela ficou sozinha por mais de `l4d2_broadcast_alone_timeout` segundos e o `l4d2_broadcast_accounts` a desconectou | O log do SourceMod do servidor de jogo | [A conta foi expulsa do servidor](#a-conta-foi-expulsa-do-servidor) |
| A live sai sem a HUD de casting, ou sem as texturas e os céus novos (com a imagem que tem o instalador, na branch de 2026-12-25) | A lista não chegou ao contêiner (o `servidor-1.settings.env` não existe, ou o contêiner não foi recriado depois da mudança), a Steam não entregou o item, ou o download ainda não terminou | `docker compose exec servidor-1 env \| grep Stream__Addons`; as linhas dos addons no log | [Acrescentar ou tirar um addon](#acrescentar-ou-tirar-um-addon-da-transmissão) |
| A transmissão continua cerca de um minuto depois que o jogo fechou | Nada: é a fila esvaziando | `The match ended. ...` seguido de `The broadcast ended.` | Esperar |
| Uma mudança entrou na `main` e a máquina continua com o código antigo | A imagem nova ainda não chegou: o build não terminou ou não construiu imagem, a meia hora da busca ainda não passou, ou o servidor estava no ar e foi pulado | O rótulo `org.opencontainers.image.revision` da imagem que a máquina tem, comparado com o commit da `main` | Veja [A imagem nova não chegou](#a-imagem-nova-não-chegou) |
| O disco da máquina enche | O buffer acumulando, ou imagens antigas do Docker | `du -sh` do buffer; `docker system df` | Veja [O disco do buffer](#o-disco-do-buffer) |
| A Steam pede login de novo | A sessão gravada no volume deixou de valer | O retrato da tela mostra a janela de login | Veja [A Steam pede login de novo](#a-steam-pede-login-de-novo) |
| O YouTube recusa o nome do canal, ou a opção de transmitir não aparece | Regras do YouTube | A tela do YouTube | [Caso 11](#caso-11-o-youtube-nome-verificação-e-24-horas) |

## As histórias: os casos que já aconteceram

Cada caso abaixo foi encontrado durante a montagem. O "antes" citado é o do commit `f84e29b`, o primeiro com a imagem e os arquivos de deploy.

### Caso 1: "Steam now requires user namespaces to be enabled"

- **Sintoma.** A Steam baixava, tentava iniciar e parava com essa mensagem.
- **Investigação.** A Steam atual não roda direto no sistema: ela se põe dentro de um contêiner próprio (*pressure-vessel*, sobre o *bubblewrap*), e para isso precisa criar *user namespaces*. Duas travas impediam: o Ubuntu 24.04 restringe a criação por programas comuns (`kernel.apparmor_restrict_unprivileged_userns=1`), e o perfil padrão do Docker bloqueia a chamada `mount`. O Compose da época desligava só o seccomp, e não bastou.
- **Causa.** Um contêiner (o da Steam) tentando nascer dentro de outro (o do Docker), com as duas travas fechadas.
- **Correção.** Sem tocar no host. O Compose ganhou `apparmor:unconfined` e `systempaths=unconfined`, ao lado do `seccomp:unconfined`. Sem o perfil do Docker por cima, o executável `/usr/games/steam` cai no perfil AppArmor `steam` que o próprio Ubuntu traz, e esse perfil libera `userns`.
- **Preço.** As três opções afrouxam o isolamento do contêiner. Está registrado em [Pontos de atenção](../06-pontos-de-atencao.md), e é uma das razões de a conta Steam ser só de transmissão.

### Caso 2: tela preta depois do login

- **Sintoma.** O login na Steam dava certo e a janela ficava preta.
- **Investigação.** O `entrypoint.sh` da época iniciava a Steam por baixo do `vglrun` quando `STREAM_GPU=1`, para ela também usar a placa. O cliente novo da Steam (64 bits, `steamrt64`) morria com `VirtualGL extensions not found on X display`.
- **Causa.** O cliente da Steam não funciona por baixo do VirtualGL.
- **Correção.** O [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) inicia sempre `steam -silent`, sem VirtualGL. Só o jogo usa a placa. Por isso `STREAM_GPU` hoje só afeta o jogo.

### Caso 3: a Steam inicia escondida

- **Sintoma.** Depois do login, nenhuma janela. Parecia travada.
- **Causa.** O `-silent` inicia a Steam minimizada na bandeja do sistema, e a tela virtual (Xvfb) não tem bandeja. Não havia onde clicar.
- **Correção.** Nada no código: é procedimento. As janelas são abertas por URL, `steam steam://open/main` e `steam steam://install/550`, pelo `docker compose exec`.

### Caso 4: o jogo abortava ao abrir pela Steam

- **Sintoma.** Pedir o jogo à Steam (`-applaunch 550`) iniciava o jogo, que abortava.
- **Investigação.** O jogo, aberto pela Steam, roda dentro do contêiner dela. Lá dentro o `/etc/machine-id` estava vazio, e a biblioteca `libdbus` aborta o processo quando não consegue ler esse identificador.
- **Causa.** `/etc/machine-id` vazio no contêiner da Steam.
- **Correção.** Nenhuma dedicada: o problema deixou de importar quando o jogo passou a ser aberto direto (caso 5), fora do contêiner da Steam.

### Caso 5: "Processing Vulkan shaders" e o jogo desenhando na CPU

- **Sintoma.** A cada abertura pela Steam aparecia a janela "Processing Vulkan shaders", esperando um clique que ninguém daria. E, quando o jogo abria, a imagem vinha aos trancos.
- **Investigação.** A medição mostrou o tamanho do segundo problema: CPU perto de 270% e placa em 0%. O jogo estava desenhando por software.
- **Causa.** Aberto pela Steam, o jogo fica atrás das janelas dela e roda no ambiente dela. Como a Steam roda sem VirtualGL (caso 2), o jogo que ela abre também fica sem a placa.
- **Correção.** O programa deixou de pedir o jogo à Steam. O `appsettings.json` da imagem trocou `"Executable": "steam"` com `-applaunch 550` por `"Executable": "stream-game"`, o script [`deploy/docker/game.sh`](../../deploy/docker/game.sh): ele entra na pasta do jogo no volume, define `SteamAppId=550` e roda `hl2.sh -game left4dead2 -steam` por baixo do `vglrun`. A Steam só precisa estar aberta e com o login feito.
- **Medido depois.** Placa entre 13% e 34%, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo.

> ⚠️ **Atenção.** Como esses "60 quadros por segundo" foram medidos não ficou registrado. Em 2026-12-25, contando os quadros **novos** que o jogo desenhava, o número foi cerca de 17, com a placa em uso: é o [caso 14](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60). A placa em uso prova que o jogo não está desenhando por software; não prova que ele desenha 60 quadros novos por segundo.

### Caso 6: "Unable to load module engine.so"

- **Sintoma.** Abrindo o `hl2.sh` direto no Ubuntu 24.04, o jogo parava com `Unable to load module engine.so`.
- **Investigação.** O `engine.so` existia. O que faltava eram as bibliotecas de que ele depende: `libopenal`, `libpng12`, `libgcrypt11` e outras, versões antigas de 32 bits que o Ubuntu 24.04 não tem mais. O caminho óbvio, o `run.sh` em `ubuntu12_32/steam-runtime`, virou um arquivo de fachada nas versões novas da Steam.
- **Causa.** Um jogo antigo de 32 bits num sistema novo, sem o conjunto de bibliotecas com que ele foi feito.
- **Correção.** O runtime verdadeiro é o **Steam Linux Runtime 1.0 (scout)**, que a Steam instala junto com o jogo em `steamapps/common/SteamLinuxRuntime/steam-runtime`. O `stream-game` roda o jogo dentro do `run.sh` de lá, e se recusa a começar se o jogo ou o runtime não estiverem instalados.

### Caso 7: quadros repetidos e perdidos na captura

- **Sintoma.** Sem som, a captura era lisa. Com o som ligado, a imagem engasgava.
- **Investigação.** Com a entrada de vídeo (`x11grab`) antes da de áudio (`pulse`), o `ffmpeg` duplicava e descartava perto de 20% dos quadros. Trocando a ordem, o problema sumia.
- **Causa.** A ordem das entradas na linha de comando do `ffmpeg`. O que ficou registrado é o efeito medido, e não o mecanismo interno do `ffmpeg` que o explica.
- **Correção.** No `InputArguments` do [`appsettings.json`](../../deploy/docker/appsettings.json), o **áudio vem antes do vídeo**, e cada entrada ganhou `-thread_queue_size 1024`. Resultado: 0 quadros duplicados, 60 quadros por segundo.

> 🧪 **Experimente.** Meça você mesmo, por 20 segundos, sem gravar nada (`-f null -` descarta a saída):
>
> ```bash
> docker compose exec servidor-1 ffmpeg -hide_banner -thread_queue_size 1024 -f pulse -i stream.monitor -thread_queue_size 1024 -f x11grab -framerate 60 -video_size 1280x720 -draw_mouse 0 -i :0 -t 20 -c:v h264_nvenc -f null -
> ```
>
> (O comando mede 1280x720, o tamanho em que o problema foi achado. Para o tamanho de 1080p, troque por `-video_size 1920x1080`.)
>
> A última linha de progresso mostra `frame=` perto de 1200 e `fps=` perto de 60. Os campos `dup=` e `drop=` só aparecem quando houve quadros repetidos ou perdidos. Depois inverta as duas entradas (o bloco do `x11grab` antes do bloco do `pulse`) e compare.

> ⚠️ **Atenção.** O `fps=` do `ffmpeg` conta os quadros **capturados**, não os quadros novos que o jogo desenhou. Na transmissão de 2026-12-25 a captura rodava a 60 e o jogo desenhava cerca de 17 quadros novos por segundo: a captura lia a mesma tela várias vezes. Este comando não serve para achar o [caso 14](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60).

### Caso 8: o painel de boas-vindas cobrindo a imagem

- **Sintoma.** A transmissão mostrava o painel de boas-vindas do servidor (o MOTD) por cima do jogo, esperando alguém fechar.
- **Causa.** Todo cliente que entra recebe esse painel. Um jogador clica em "ok"; o espectador automático não clica em nada.
- **Correção.** `hidepanel info` entrou no começo dos `ConnectedCommands`, a lista de comandos que o programa envia pelo console assim que o jogo entra no servidor. Os outros três da lista são `gameui_hide` (esconde o console e os menus), `net_graph 0` e `cl_showpos 0`. Desde 2026-12-24 a lista vai de novo a cada verificação (15 s) enquanto o jogo está no servidor: numa execução desse dia o painel apareceu cerca de 100 s **depois** de a transmissão começar.
- **Segunda correção (2026-12-24).** Os comandos eram enviados uma conferência **depois** de a captura começar: os primeiros segundos gravados podiam ir ao ar com o painel e o console na frente. Agora eles são enviados **antes** de a transmissão ser criada e de a captura começar, e de novo a cada mapa que termina de carregar. Na segunda rodada de testes, o primeiro quadro capturado já era do jogo, sem tela de carregamento e sem console.

### Caso 9: "All players idle"

- **Sintoma.** Num servidor de teste sem modo de partida, a conta entrava e era expulsa com "All players idle".
- **Causa.** Fora de um modo de partida, o jogo expulsa os clientes quando só há espectadores humanos. No ZoneMod isso não acontece.
- **Correção.** Nada no código. É conhecimento de operação: teste sempre com um modo de partida carregado. Em produção a conta só entra quando há jogadores nos times.
- **O que 2026-12-25 acrescentou.** Com jogadores nos times e o servidor ainda sem modo de partida, a conta não é expulsa, mas o jogo dá a ela um sobrevivente: é o [caso 15](#caso-15-a-conta-de-transmissão-aparecia-como-sobrevivente-no-começo). O código desse dia, publicado na imagem do mesmo dia, faz o programa só entrar num servidor com um modo de partida carregado.

### Caso 10: o aviso de lerp

- **Sintoma.** O ZoneMod avisava no chat que a conta tinha sido "movida para espectador por lerp".
- **Investigação.** *Lerp* é o tempo de interpolação do cliente: quanto ele atrasa a imagem para suavizar o movimento dos outros jogadores. O ZoneMod impõe um limite. Um cliente recém-instalado usa as configurações de rede padrão, com lerp de 100 ms.
- **Causa.** A conta entrava com o lerp padrão, acima do que o modo aceita.
- **Correção.** Os argumentos do jogo ganharam `+rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033`: o lerp passa a ser de 33 ms.

### Caso 11: o YouTube: nome, verificação e 24 horas

- **Sintomas.** O nome do canal foi recusado; a verificação por telefone parecia não ter efeito; a opção de transmitir não liberava na hora.
- **Causas.** O YouTube recusou o nome com `|` ou com um domínio; a verificação vale para o canal que está ativo no navegador; a liberação de transmissões ao vivo leva até 24 horas.
- **Correção.** Nada no código. O procedimento certo está em [Canal do YouTube](03-canal-do-youtube.md).

### Caso 12: a transmissão começava na tela de carregamento e ficava preta

- **Sintoma.** A transmissão começava mostrando a tela de carregamento do mapa. Num teste em que o mapa demorou mais a carregar, a imagem do jogo ficou **preta pela partida inteira**.
- **Investigação.** O programa dava o jogo como "no servidor" assim que o console respondia o `status` com `hostname:`. Só que essa resposta chega cerca de vinte segundos **antes** de o mapa terminar de carregar. Medido em 2026-12-24: `hostname:` aos 14 s, mapa carregado aos 33 s.
- **Causa.** Duas coisas aconteciam cedo demais. A transmissão e a captura começavam durante o carregamento. E os comandos de conexão eram enviados naquele momento: o `gameui_hide`, que existe para esconder o console e os menus, escondia a tela de carregamento e deixava a vista do jogo preta.
- **Correção.** O programa passou a distinguir três estados do jogo: fora de um servidor, carregando e jogando. Além do `status`, ele pergunta `getpos`: enquanto o mapa carrega, o console não dá uma posição (ou dá zero). Só com uma posição de verdade o programa envia os comandos e cria a transmissão. Numa troca de mapa, os comandos são enviados de novo quando o mapa novo termina de carregar, e um jogo que só está carregando não recebe ordem de conectar outra vez.
- **Conferido.** Na segunda rodada de testes, o primeiro quadro capturado já era do jogo. Uma troca de mapa (`changelevel`) e o começo de uma rodada (`sm_forcestart`) mantiveram a conta conectada como espectadora, sem reconectar, com a câmera nos jogadores.
- **Onde está no código.** [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta) e [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md).

### Caso 13: o envio que perdia um segmento quando o destino caía

- **Sintoma.** O teste de 2026-12-24 com um endereço RTMP inalcançável expôs um defeito no envio: quando a conexão com o destino caía, o segmento que estava sendo enviado não era enviado de novo.
- **Causa.** Quando a conexão caía, **fechar** a entrada do `ffmpeg` que tinha acabado de falhar levantava um segundo erro de escrita, fora do trecho em que o publicador trata erros de rede. Antes de o publicador aprender a sobreviver a erros, isso o encerrava; depois, o segmento era dado como perdido.
- **Correção.** Fechar um envio que já está quebrado deixou de ser um erro: o segmento espera e é enviado de novo quando o destino volta.
- **Conferido.** Depois da correção, o servidor RTMP foi reiniciado no meio de uma transmissão: o envio reabriu 2 s depois, sem nenhum segmento deixado de fora.
- **Onde está no código.** [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

> 📌 **Os casos 14 a 17 vêm da primeira transmissão de verdade, na manhã de 2026-12-25.** O estado dos quatro é o mesmo: corrigido no código nesse dia, com teste unitário ou teste em servidor local, e **publicado no mesmo dia**. O pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`).
>
> **O que foi visto depois.** Uma medição no contêiner da máquina (caso 14) e um teste em produção, das 13:19 às 13:31, com um jogador de verdade (casos 14 a 17). Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa ([ponto de atenção 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) continuam por ver numa partida de verdade. O registro do teste está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331). Qual versão do plugin da câmera estava carregada durante o teste, esta página não sabe. Houve um segundo teste em produção, das 15:22 às 15:36, com a `1.5.0` no servidor de jogo e de novo com um jogador ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)).

### Caso 14: a imagem da live engasgava, com a captura a 60

- **Sintoma.** Na transmissão de 2026-12-25 a imagem andava aos trancos. A placa de vídeo estava em uso, e o `ffmpeg` da captura rodava a 60 quadros por segundo.
- **Investigação.** A medição foi outra: um pedaço pequeno da tela capturado sem compressão, contando os quadros **diferentes do anterior**. O jogo desenhava cerca de **17 quadros novos por segundo**; a captura gravava cada um várias vezes.
- **O que não era.**

| Suspeito | Por que foi descartado |
|---|---|
| A placa de vídeo | Estava a 13 % de uso: com folga |
| Um limite de processador no contêiner | Não há nenhum |
| O VirtualGL em si | Um programa de teste em 3D chegou a 285 quadros por segundo em 1080p |

- **Causa.** A fila de desenho do jogo em várias *threads* (`mat_queue_mode -1`, que é a escolha do próprio jogo), por baixo do VirtualGL.
- **O que resolveu na hora.** `mat_queue_mode 0` posto pelo console do jogo, com ele aberto: os quadros novos foram para 53 a 59 por segundo e ficaram aí. O uso da placa subiu de cerca de 18 % para 34 %, com 60 a 61 °C.
- **Correção.** No [`appsettings.json`](../../deploy/docker/appsettings.json) da imagem, `Stream:Game:Arguments` ganhou `+mat_queue_mode 0`, logo depois de `+mat_grain_scale_override 0`: o jogo já abre com o valor. A primeira tentativa foi um par `mat_queue_mode=0` em `GAME_VIDEO_SETTINGS`. Um teste numa cópia do jogo no Windows mostrou que o jogo **não obedece** ao valor escrito no `video.txt` (com `0` no arquivo, o console respondeu `-1`), e o par saiu antes de qualquer publicação.
- **Estado.** Publicado em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). Antes de publicar, o argumento tinha sido conferido só na cópia do jogo no Windows, e a medição de 53 a 59 era com o valor posto pelo console.
- **Conferido no contêiner, em 2026-12-25.** No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C.
- **Visto em produção.** No teste das 13:19 às 13:31 do mesmo dia, com um jogador de verdade, a imagem ficou entre 53 e 60 imagens por segundo. Foi um jogador e alguns minutos, não uma partida inteira ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

**Como conferir.** Duas perguntas, do efeito para a causa. A primeira, a do [console do jogo](#falar-com-o-console-do-jogo) com outro comando, foi a usada na conferência de 2026-12-25 no contêiner, com a resposta acima. A segunda, o `grep` no arquivo de configurações dentro do contêiner, **não** foi a conferência que se fez: foi montada com os comandos que o runbook já usa e, nesta forma, não foi executada para esta página.

```bash
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "mat_queue_mode" >&3; timeout 2 cat <&3'
docker compose exec servidor-1 grep mat_queue_mode /etc/match-stream/appsettings.json
```

| Comando | O que responde | Como ler |
|---|---|---|
| `mat_queue_mode`, pelo console (com o jogo aberto) | O valor que o jogo está usando | `0` é o certo. `-1` é a escolha do jogo, a que deu cerca de 17 quadros novos por segundo |
| O `grep` no `appsettings.json` da imagem que está rodando | A linha de `Stream:Game:Arguments`, se ela tiver `+mat_queue_mode` | Sem resposta, a imagem é anterior à correção (é o caso da imagem de 2026-12-24): o jogo abre com `-1` |

O `video.txt` do jogo **não** serve para esta conferência. O arquivo do volume tem a linha `"setting.mat_queue_mode"`, mas o jogo não obedece ao valor escrito nela: olhar o arquivo não diz com que valor o jogo está.

**O que fazer na hora.** Pôr o valor pelo console, como na medição. Ele vale para o jogo que está aberto. Com uma imagem sem o argumento, o jogo abre de novo com `-1` na vez seguinte.

```bash
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "mat_queue_mode 0" >&3; timeout 2 cat <&3'
```

Se o console mostra `0` e a imagem continua aos trancos, a causa é outra: volte à [tabela de sintomas](#sintomas-e-causas) (a ordem das entradas do `ffmpeg`, a placa fora de uso).

- **Onde está registrado.** A medição em [O que foi testado](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo); o defeito em [Pontos de atenção](../06-pontos-de-atencao.md#30-a-imagem-da-live-engasgava).

### Caso 15: a conta de transmissão aparecia como sobrevivente no começo

- **Sintoma.** No começo da transmissão de 2026-12-25, por cerca de um minuto e meio, a conta estava jogando como **sobrevivente**, com o placar aberto na tela.
- **Causa.** O programa entrou no servidor quando ele ainda era o jogo puro: o modo de partida não tinha sido carregado, o plugin da câmera não estava carregado, e o jogo deu um sobrevivente à conta.
- **Correção.** O detector só conta uma partida quando o site informa o modo de partida do servidor: o campo `configuration` da resposta de `api/v1/servers/<identificador>`, dentro de `server`. Um servidor que nunca carrega um modo de partida nunca é transmitido ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)).
- **Estado.** Com teste unitário (`AServerThatHasNotLoadedItsMatchModeHasNoMatch`), e publicado em 2026-12-25, na imagem que chegou à máquina (revisão `61830e7`).
- **Visto em produção.** No teste das 13:19 às 13:31 de 2026-12-25, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s. Foi uma vez, com um jogador ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).
- **Numa máquina com imagem anterior a 2026-12-25.** Essa imagem entra em qualquer servidor com jogadores suficientes. O que evita o defeito é o modo de partida já estar carregado no servidor de jogo **antes** de os jogadores entrarem nos times. Na transmissão da manhã de 2026-12-25 a imagem errada durou cerca de um minuto e meio.
- **Como conferir.** O `curl` do site, em [Onde olhar](#onde-olhar): `"configuration"` com o nome do modo (por exemplo, `"ZoneMod v2.9.2b"`) diz que o site vê um modo de partida carregado.

### Caso 16: a câmera em terceira pessoa olhava para o chão

- **Sintoma.** Na transmissão de 2026-12-25, com a câmera em terceira pessoa, ela mostrava o chão e não acompanhava o jogador. O foco no Tank é sempre em terceira pessoa, e parte das trocas de câmera também.
- **Causa.** Em terceira pessoa o jogo desenha a câmera para onde o próprio espectador olha, e ninguém mexe o mouse da conta de transmissão.
- **Correção.** O plugin `l4d2_stream_camera` **1.4.0** define os ângulos de visão da conta a cada quadro do servidor: atrás do jogador observado, virando com ele de forma suave, com uma inclinação fixa para baixo. A inclinação é a ConVar `stream_camera_third_person_pitch` (10 graus por padrão). As ConVars estão em [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#as-convars).
- **Estado.** Testado em 2026-12-25 num servidor local com bots, no jogo puro e em ZoneMod. O plugin `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`).
- **Visto em produção.** No teste das 13:19 às 13:31 de 2026-12-25, com um jogador de verdade, a câmera foi vista em primeira e em terceira pessoa. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). No segundo teste do dia, das 15:22 às 15:36, a câmera em terceira pessoa ficou atrás do jogador, olhando para a frente, 10° para baixo ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). O diretor da câmera, da `1.5.0`, foi testado num servidor local com bots, pelo log das decisões dele ([O diretor da câmera](../05-testes/01-o-que-foi-testado.md#o-diretor-da-câmera-2026-12-25)); em produção, só um caso foi visto, nesse segundo teste: a câmera foi para o jogador que atirava.
- **Como conferir**, no servidor de jogo: `sm plugins list` mostra a versão do plugin; `sm_cvar stream_camera_third_person_pitch` mostra a inclinação. Não há o que fazer na máquina de transmissão: a câmera é do servidor de jogo.

### Caso 17: o painel do ready-up cobria a esquerda da imagem

- **Sintoma.** Durante o *ready-up*, o painel do modo de partida (a lista dos jogadores e quem está pronto) cobre a esquerda da tela da conta. Visto num quadro capturado na noite de 2026-12-24 e, no ar, na transmissão de 2026-12-25.
- **Causa.** O modo de partida mostra o painel a todo cliente, e a conta é um cliente.
- **Correção.** O plugin da câmera 1.4.0 ganhou a ConVar `stream_camera_hide_ready_panel` (1 por padrão): enquanto o *ready-up* acontece, ele pede ao plugin de *ready-up* que esconda o painel para as contas de transmissão.
- **Estado.** Testado em 2026-12-25 num servidor local em ZoneMod: com a ConVar em `0` o painel apareceu; com `1`, sumiu. O plugin `1.4.0` chegou aos servidores de jogo na tarde desse dia, e depois a `1.5.0`, que o servidor de produção carregou (visto em `sm plugins list`).
- **Visto em produção.** No teste das 13:19 às 13:31 de 2026-12-25, com um jogador de verdade, o painel do *ready-up* ficou escondido ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). No segundo teste do dia, das 15:22 às 15:36, de novo ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). Foram duas vezes, com um jogador.
- **Como conferir**, no servidor de jogo: `sm plugins list` e `sm_cvar stream_camera_hide_ready_panel`. Com o plugin a partir do 1.4.0 e a ConVar em `1`, um painel na imagem diz que o plugin de *ready-up* do modo não é o que o plugin da câmera conhece (a biblioteca `readyup`), ou que é um mais antigo, com o mesmo nome e sem a função que esconde o painel. Com esse mais antigo, até a `1.5.0` a chamada falhava a cada segundo durante o *ready-up* e a câmera deixava de trocar de jogador; a `1.5.1`, de 2026-12-25, só chama a função quando ela existe. Leitura do código; **não observado**.

## Os outros casos

### O site fora do ar

O programa pergunta ao site a cada 10 segundos. Sem resposta, ele trata como "sem partida":

- **sem transmissão no ar**, nada começa, e o log repete um aviso do `HubClient` a cada 10 segundos;
- **com transmissão no ar**, ela **continua**. Só é encerrada se o site ficar fora por mais que os **Segundos antes de a transmissão terminar** (300 por padrão, 5 minutos). Uma queda curta do site não derruba a transmissão.

Desde 2026-12-24 o site também é quem entrega o **plano de transmissão** e o **acesso ao YouTube**. Com ele fora do ar:

- o plano que vale é o último que o programa leu. Um contêiner que subiu **durante** a queda não tem plano nenhum e espera;
- nenhuma transmissão é criada, e o título e a descrição não mudam, porque cada uma dessas operações começa pedindo um token ao site. O vídeo de uma transmissão que já está no ar **continua saindo**: o envio vai direto ao YouTube e não passa pelo site;
- se o site ainda está fora quando a transmissão termina, o pedido de encerramento falha (`The broadcast could not be ended: ...`), e quem a encerra é o próprio YouTube, quando o vídeo para de chegar (`enableAutoStop`).

Este comportamento vem da leitura do código e dos testes unitários; **não foi observado** com o site real fora do ar.

**Como confirmar**, na máquina e de dentro do contêiner (a imagem tem `curl`):

```bash
curl -s -o /dev/null -w '%{http_code}\n' <Url>/api/v1/servers/<identificador>
docker compose exec servidor-1 curl -s -o /dev/null -w '%{http_code}\n' <Url>/api/v1/servers/<identificador>
```

`200` nos dois: o site está bem, e o problema é outro. `000`: a máquina não chega ao site. **O que fazer:** nada na máquina. Quando o site volta, o programa volta sozinho.

### O jogo não abre

O log mostra `The game was started to join ...` e o jogo não aparece. Para saber se o processo existe, sem depender de ferramentas dentro do contêiner:

```bash
docker compose top servidor-1 | grep hl2_linux
```

`docker compose top` lista os processos do contêiner vistos pelo host. `hl2_linux` é o nome do processo do jogo, o mesmo que o programa procura para saber se o jogo está aberto. Sem resposta, o jogo não está rodando. Três perguntas, nesta ordem:

| Pergunta | Onde olhar | Se for isso |
|---|---|---|
| O `stream-game` se recusou a começar? | No log, `The game is not installed in ...` ou `The Steam Linux Runtime 1.0 is not installed in ...` | Instalar o jogo: etapas 8 e 9 da [Primeira configuração](02-primeira-configuracao.md) |
| O jogo começou e morreu? | `game.log` | `Unable to load module engine.so` é o [caso 6](#caso-6-unable-to-load-module-engineso) |
| A Steam está aberta e com o login feito? | O retrato da tela | O jogo é aberto com `-steam` e depende dela: veja [A Steam pede login de novo](#a-steam-pede-login-de-novo) |

Enquanto o jogo não entra, o programa repete o ciclo a cada 3 minutos: fecha o que houver e, se a partida continua ativa, chama o `stream-game` outra vez.

### O jogo não conecta

O log repete `The game did not join the server in time and will be started again.` a cada 3 minutos. O programa considera o jogo pronto quando duas coisas são verdade: a resposta do `status` tem `hostname:` (está num servidor) **e** a resposta do `getpos` tem uma posição diferente de zero (o mapa terminou de carregar). Use os dois comandos pelo console para saber em qual das duas ele parou.

| Hipótese | Como confirmar |
|---|---|
| A Steam não está com o login feito | O retrato da tela mostra a janela de login |
| O jogo abriu e parou numa mensagem de erro de conexão | O retrato da tela; `game.log` |
| O endereço que o site informa não é alcançável da rede da máquina | No `curl` do site, veja `"address"`; pelo console do jogo, tente `connect <endereço>` e leia a resposta |
| O servidor reserva as vagas (jogo de campeonato com "só os participantes entram") e a conta não está cadastrada no site | O campo **Conta de transmissão** na página do servidor |
| O console do jogo não responde | O comando do console devolve `Connection refused` com o jogo aberto |
| O jogo entrou no servidor e o mapa não termina de carregar em 3 minutos | `status` responde `hostname:` e `getpos` não dá uma posição; o retrato da tela mostra a tela de carregamento. Situação **não observada** até agora |

### A transmissão não inicia

Há três situações diferentes com a mesma cara:

1. **Não há partida para o programa.** O log não diz nada. Volte às primeiras linhas da tabela de sintomas.
2. **A partida foi detectada, o jogo conectou e a criação falha.** O log repete `The broadcast step failed and will be tried again.` **uma vez por minuto**: desde 2026-12-24, uma criação recusada espera `BroadcastRetryInterval` (1 minuto) antes da tentativa seguinte, para não gastar a cota diária do YouTube (antes eram 15 segundos). O jogo continua dentro do servidor enquanto isso, sem captura. Com `Kind=YouTube`, a causa vem junto. Se é `YouTube answered ...`, quem recusou foi o YouTube. Se é `The site gave no access to YouTube.`, quem recusou foi o **site**, e a linha anterior diz como: `The site answered Unauthorized ...` (a chave de transmissão não vale: [Trocar a chave de transmissão](#trocar-a-chave-de-transmissão)), `Conflict` (faltam as chaves do YouTube em Administração > Configurações > Transmissões) ou `BadGateway` (o Google recusou as chaves salvas; o motivo está no log do site). A tabela "E se...?" de [Canal do YouTube](03-canal-do-youtube.md) traduz cada uma. Foi o que se viu em produção na noite de 2026-12-24: 31 recusas, uma por minuto, com `YouTube answered 403` e `livePermissionBlocked`, porque as lives do canal só foram liberadas às 22:00. Na manhã de 2026-12-25, com as lives liberadas, a criação deu certo pela primeira vez contra a API real do YouTube; uma recusa **no meio** de uma transmissão continua **não testada**. E um aviso para quem vir as recusas de novo: enquanto a criação é recusada, uma troca de mapa pode fazer o programa reiniciar o jogo sem necessidade (`The game did not join the server in time and will be started again.`). O defeito foi corrigido no código em 2026-12-25, com teste unitário: um jogo que já entrou renova o prazo de `StartTimeout` a cada verificação. A correção foi publicada no mesmo dia, na imagem que chegou à máquina (revisão `61830e7`); com uma imagem anterior, o reinício ainda pode acontecer. Ela **não foi vista** em produção com o YouTube recusando: no teste da tarde desse dia a transmissão abriu ([Pontos de atenção](../06-pontos-de-atencao.md#um-defeito-visto-em-produção-em-2026-12-24-corrigido-em-2026-12-25)).
3. **Tudo certo, e é só o atraso.** `The capture was started.` já apareceu e `The stream was opened.` ainda não. Espere o atraso (um minuto, ou o que o site definiu: a linha `It reaches the viewers ... late.` diz quanto).
4. **O jogo ainda está carregando o mapa.** `A match started on ...` já apareceu e `The broadcast "..." started.` ainda não. É o esperado por algumas dezenas de segundos (33 s no teste de 2026-12-24). Se passar de 3 minutos, é [O jogo não conecta](#o-jogo-não-conecta).

Se a criação falhou no meio (a transmissão foi criada e a captura ou o envio não iniciaram), a tentativa seguinte usa a **mesma** transmissão. Antes de 2026-12-24, cada tentativa criava outra, e todas ficavam no canal.

### O título ou a descrição estão errados

O título e a descrição são reescritos durante a transmissão, a partir das partidas que o site publicou. As regras estão em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md); aqui, o que olhar.

| O que se vê | Por quê | O que fazer |
|---|---|---|
| O título não tem placar no começo | O site ainda não publicou nenhum mapa desta partida | Esperar o fim do primeiro mapa |
| O placar do título está um mapa atrasado | O placar segue as estatísticas, não o jogo ao vivo. E o resultado do último mapa só chega ao site quando a rodada seguinte começa | Nada: é um limite conhecido |
| O placar mudou no site e o título não | A mudança espera o atraso da transmissão, de propósito, para não contar o resultado antes do vídeo. E o programa lê as partidas uma vez por minuto | Esperar. No teste de 2026-12-24, com 90 s de atraso, o título mudou 2 min 34 s depois de a transmissão ir ao ar (1 min até ler as partidas, mais os 90 s) |
| O título saiu cortado | Passou de 100 caracteres | Encurtar o molde em **Título da transmissão**, na aba Transmissão do servidor, no site. Vale na próxima transmissão |
| A descrição mostra as partidas antigas só com uma linha | Com muitas partidas na noite, as mais antigas viram resumo para caber em 5000 caracteres | Nada |
| `The title and the description of the broadcast could not be changed: ...` | O YouTube recusou, ou o site não entregou o acesso ao YouTube | Ler a mensagem. Esta chamada rodou contra a API real pela primeira vez em 2026-12-25 e foi aceita (o título ganhou o nome da campanha); uma recusa dela **nunca foi vista** |
| `The site answered ... for api/v1/matches...` | O site não entregou as partidas | Conferir com o `curl` de [Onde olhar](#onde-olhar) |

### A captura travada

O programa confere a captura a cada 15 segundos. Ela é dada como travada quando o `ffmpeg` saiu, ou quando ficou 15 segundos sem aparecer um segmento novo na pasta do buffer. A reação é parar e iniciar o `ffmpeg` de novo. Se a causa persiste, o log vira uma alternância de `The capture was stopped.` e `The capture was started.`

| Hipótese | Como confirmar | O que fazer |
|---|---|---|
| O `ffmpeg` não abre o codificador da placa (`h264_nvenc`) | As linhas de erro do `ffmpeg` no log; `docker compose exec servidor-1 nvidia-smi` falha | Refazer a conferência da etapa 10 de [Preparar a máquina](01-preparar-a-maquina.md) |
| A tela virtual ou o servidor de som não estão de pé | O retrato da tela falha; `docker compose exec servidor-1 pactl info` falha | `docker compose up -d --force-recreate servidor-1`, fora de partida |
| O disco está cheio | `df -h /var/lib/docker` | [O disco do buffer](#o-disco-do-buffer) |

Cada reinício da captura abre uma numeração nova de arquivos (`0001-000000.ts`, depois `0002-000000.ts`), e o envio abre um `ffmpeg` novo para cada numeração. Para o público, é um soluço na imagem.

### O disco do buffer

O atraso é uma fila de arquivos em disco, em `/var/lib/match-stream/buffer`, dentro do contêiner. A conta, pelos valores do `appsettings.json`:

- vídeo a 6000 kbit/s mais som a 160 kbit/s dão perto de **46 MB por minuto**; a 12000 kbit/s (o padrão do site com a qualidade do vídeo configurável), perto de **91 MB por minuto**;
- com um minuto de atraso e segmentos de 2 segundos, a fila saudável tem cerca de 30 arquivos e **fica nesse tamanho**: cada segmento enviado é apagado.

O buffer só cresce quando a captura grava e o envio não consegue enviar. Nesse caso o log repete `The stream stopped taking data and will be opened again`, e o disco perde perto de 2,8 GB por hora a 6000 kbit/s (perto de 5,5 GB a 12000).

```bash
docker compose exec servidor-1 du -sh /var/lib/match-stream/buffer
docker compose exec servidor-1 sh -c 'ls /var/lib/match-stream/buffer | wc -l'
df -h /var/lib/docker
docker system df
```

**O que fazer.** Descubra por que o envio falha (endereço RTMP, rede, YouTube). O buffer se limpa sozinho de duas formas: toda transmissão nova começa apagando a pasta, e a pasta mora na camada do contêiner, não num volume, então recriar o contêiner (`docker compose up -d --force-recreate servidor-1`) a zera. Se o que ocupa o disco são imagens antigas, `docker image prune -f`.

No fim de uma partida, o programa dá à fila o tempo do atraso mais 2 minutos para esvaziar. Se o envio não terminar nesse prazo, ele encerra a transmissão mesmo assim, e os arquivos que sobraram ficam até a próxima transmissão.

### A conta foi expulsa do servidor

O log mostra `The game is not on the server. Joining ... again.` O programa volta sozinho (`connect` pelo console, e a cada 90 segundos enquanto não entrar). O que interessa é **por que** ela saiu. A conta foi feita para ser tratada "como se não existisse":

| Quem tentaria tirá-la | O que a protege | Estado |
|---|---|---|
| `sm_kick` e `sm_ban` de um admin | A imunidade 101 que o `l4d2_broadcast_accounts` dá à conta desde a 1.1.0 (o site dá no máximo 100), com `sm_immunity_mode 1` | Testado: `You cannot target this player` |
| `sm_votekick` e `sm_voteban` | A mesma imunidade | Testado em 2026-12-24, com um admin de imunidade 50 e os direitos de kick, ban e votação: `You cannot target this player` |
| `sm_kickspecs` do `caster_system` | Ele pula admins e casters | Testado: a conta continuou |
| `callvote Kick` do próprio jogo | Um bloqueio no plugin; e, nesses servidores, a votação nativa de kick já é desligada (`sv_vote_issue_kick_allowed 0`) | Em 2026-12-24 a votação **não começou**. O registro não diz qual das duas travas a segurou |
| O `confoglcompmod`, que confere os cvars de cada cliente | Desde 2026-12-23 ele não confere os da conta | Era o único kick automático que a atingia |
| Um jogo de campeonato reservado aos participantes | O site libera a conta junto com a equipe do campeonato | — |
| Um admin root, ou o console do servidor | Nada: é assim por desenho do SourceMod | — |
| O próprio `l4d2_broadcast_accounts` (1.2.0), quando a conta fica **sozinha** no servidor | Nada: é de propósito. Depois de `l4d2_broadcast_alone_timeout` segundos (600 por padrão; `0` desliga) sem outro humano, ele a desconecta com `The server has no players` | Testado em 2026-12-24 num servidor local: saiu 19 s depois do último jogador, com o limite em 20 |
| "All players idle", fora de um modo de partida | Nada | [Caso 9](#caso-9-all-players-idle) |

**Se o motivo foi `The server has no players`.** A linha `The broadcast account was disconnected: no other player on the server for <N> seconds`, no log do SourceMod do servidor de jogo, confirma. Numa noite comum isso não deveria acontecer: o programa fecha o jogo sozinho 5 minutos depois de a partida ficar com menos de 4 jogadores (o padrão do site), antes dos 600 s do plugin. Se a conta sai e volta várias vezes no fim de uma partida, confira a ConVar no servidor de jogo (`sm_cvar l4d2_broadcast_alone_timeout`): ela precisa ficar **acima** de 300.

**Se a conta apareceu num time.** Desde a 1.2.0 o plugin a devolve aos espectadores no frame seguinte, seja quem for que a moveu (testado com um plugin e com o `sm_swapto`). Se ela fica num time, o plugin não está carregado no modo ou não a reconhece; ou o servidor ainda não carregou modo de partida nenhum, como na transmissão de 2026-12-25 ([caso 15](#caso-15-a-conta-de-transmissão-aparecia-como-sobrevivente-no-começo)).

**Como confirmar**, no servidor de jogo: `sm_who` deve mostrar a conta como `Broadcast account`, sem permissões (`none`). Se não mostra, o `l4d2_broadcast_accounts` não está carregado no modo, ou o site não tem a conta cadastrada. Os detalhes estão em [Plugin broadcast accounts e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md).

### A Steam pede login de novo

**Não observado até agora.** Se acontecer, o sinal é o jogo não conectar (a cada 3 minutos) e o retrato da tela mostrar a janela de login. O caminho de volta é o da [Primeira configuração](02-primeira-configuracao.md), das etapas 6 e 7: pôr `VNC_PASSWORD`, `up -d`, túnel, login digitado por uma pessoa com **Remember me** marcado, tirar a senha. Confira antes se o volume é o mesmo de sempre (`docker volume ls`): uma pasta do Compose renomeada cria um volume novo e vazio, que também pede login.

### A placa não é usada: como medir

Com uma partida no ar, rode **no host**:

```bash
nvidia-smi
docker stats --no-stream
```

| O que olhar | Com a placa em uso | Jogo desenhando por software |
|---|---|---|
| `GPU-Util` no `nvidia-smi` | Entre 13% e 34% (medido) | 0% (medido) |
| `Memory-Usage` no `nvidia-smi` | Cerca de 880 MiB (medido) | Não registrado |
| Processos listados no `nvidia-smi` | O processo do jogo (`hl2_linux`) deve aparecer | O jogo não aparece |
| `CPU %` do contêiner no `docker stats` | Não registrado; bem abaixo do outro caso | Perto de 270% (medido) |

Para acompanhar segundo a segundo, `nvidia-smi dmon -s u` mostra o uso da placa (`sm`) e do codificador (`enc`).

A placa em uso diz que o jogo não desenha por software. **Não diz** quantos quadros novos ele desenha por segundo: em 2026-12-25, com a placa a 13 %, eram cerca de 17 ([caso 14](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60)).

Se o jogo não usa a placa, confira nesta ordem:

1. `STREAM_GPU` não está em `0` no `.env` (`0` faz o jogo desenhar sem a placa, de propósito).
2. O `mode = "legacy"` e as bibliotecas `:i386` do host ([Preparar a máquina](01-preparar-a-maquina.md), etapas 7, 9 e 10).
3. O jogo foi aberto pelo `stream-game`, e não pela Steam ([Caso 5](#caso-5-processing-vulkan-shaders-e-o-jogo-desenhando-na-cpu)).

### A imagem nova não chegou

Uma mudança entrou na `main` e a máquina continua com o código antigo. Comece pela pergunta "que código a máquina tem?": o rótulo `org.opencontainers.image.revision` da imagem diz de que commit ela foi construída.

```bash
docker image inspect ghcr.io/altair-sossai/l4d2-match-stream:latest --format '{{index .Config.Labels "org.opencontainers.image.revision"}}'
docker compose images servidor-1
```

O primeiro mostra o commit da `latest` que a máquina **baixou**. O segundo mostra a imagem com que o contêiner está **rodando** (a coluna `IMAGE ID`): se a máquina baixou a imagem nova e o contêiner ainda não foi recriado, os dois diferem. Compare o identificador com o de `docker image ls ghcr.io/altair-sossai/l4d2-match-stream`.

| Hipótese | Como confirmar | O que fazer |
|---|---|---|
| A mudança não constrói imagem | O `Build and publish` ignora mudanças só em `.md` e em `plugins/` | Nada: não há imagem nova para chegar. Um plugin chega aos servidores de jogo por outro caminho ([Primeira configuração](02-primeira-configuracao.md#3-os-plugins-no-servidor-de-jogo)) |
| O build ainda não terminou, ou falhou | A aba **Actions** do repositório: o `Build and publish` do commit | Esperar, ou corrigir o build ([Pipelines](05-pipelines.md)) |
| A meia hora ainda não passou | A máquina do projeto busca a imagem a cada meia hora: uma imagem nova pode levar até esse tempo para ser notada | Esperar a próxima meia hora, ou rodar o job privado à mão |
| O servidor estava no ar | O comando do "no ar", em [Atualizar a imagem](#atualizar-a-imagem), imprime um número | Nada: um servidor no ar é pulado, e a rodada seguinte tenta de novo. Não recrie o contêiner no meio de uma partida |
| A busca automática não está rodando | O commit da imagem não muda de uma meia hora para a outra, com um build verde e nenhuma transmissão no ar | [Atualizar à mão](#atualizar-a-imagem), fora de partidas, e depois olhar o lado privado |

Como olhar o job privado, o runner dele e o script da máquina **não está nesta wiki**: eles moram num repositório privado do dono do projeto, e este repositório é público. O que se pode dizer daqui está em [Deploy por pipeline](06-deploy-por-pipeline.md#operar-no-dia-a-dia). Em outra máquina, sem essa automação, a imagem só chega pelos comandos de [Atualizar a imagem](#atualizar-a-imagem).

> ⚠️ **Atenção.** Esta seção vem da leitura do desenho novo, de 2026-12-25. Na máquina foram experimentadas as partes que só leem (o Compose do commit da imagem baixado e validado, a comparação "está atualizado?" e a pergunta "está no ar?"), e depois, no mesmo dia, **o conjunto rodou de ponta a ponta**: trouxe a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar. Deu certo: nenhuma das hipóteses da tabela foi observada com ele ([o que foi e o que não foi testado](06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). O `docker compose images` também não foi executado para esta página: é um comando do próprio Compose.

## Depois do incidente

- Anote a data, o sintoma, a causa e o que resolveu. Se a causa for nova, ela ganha uma linha na tabela e uma história nesta página.
- Se a causa foi um comportamento do código, registre em [Pontos de atenção](../06-pontos-de-atencao.md).
- Se algo marcado como "não testado" foi exercitado pela primeira vez, atualize [O que foi testado](../05-testes/01-o-que-foi-testado.md).

## ✅ Autoavaliação

1. O log repete `The game did not join the server in time and will be started again.` Quais são os três lugares em que você olha, e em que ordem?
   <details><summary>Resposta</summary>O log do programa (o que ele tentou), depois o retrato da tela com o <code>ffmpeg -f x11grab ... -frames:v 1</code> (janela de login da Steam? mensagem de erro do jogo?), depois o console do jogo pela porta 27999 (<code>status</code>) e o <code>game.log</code>. Reiniciar antes de olhar apaga a evidência.</details>

2. O site saiu do ar por dois minutos no meio de uma partida transmitida. O que acontece com a transmissão?
   <details><summary>Resposta</summary>Nada. Sem resposta do site, o detector vê "sem partida", mas só muda de estado depois dos "Segundos antes de a transmissão terminar" do plano (300 por padrão, 5 minutos). A transmissão continua, e o log mostra avisos do <code>HubClient</code> a cada 10 segundos. Se o título tivesse de mudar nesses dois minutos, a mudança falharia (o token de acesso vem do site) e seria tentada de novo depois.</details>

3. Por que `The stream was opened.` aparece cerca de um minuto depois de `The capture was started.`?
   <details><summary>Resposta</summary>Porque o envio só abre quando o primeiro segmento completa a idade do atraso. No teste de 2026-12-23 foram 63 segundos: o minuto de atraso mais o tempo de fechar o primeiro segmento. Não é defeito.</details>

4. O buffer tem 46 MB numa hora e 3 GB na seguinte. O que mudou?
   <details><summary>Resposta</summary>O envio parou de conseguir enviar. A fila saudável fica em cerca de um minuto de vídeo (perto de 46 MB a 6000 kbit/s; o dobro a 12000), porque cada segmento enviado é apagado. Se cresce, a captura segue gravando e o destino recusa os dados: o log deve estar repetindo <code>The stream stopped taking data and will be opened again</code>.</details>

5. A imagem está aos trancos. Como você distingue "captura ruim" de "jogo desenhando por software"?
   <details><summary>Resposta</summary>Pelo <code>nvidia-smi</code> do host e pelo <code>docker stats</code>. Desenho por software: <code>GPU-Util</code> em 0%, o jogo fora da lista de processos da placa e CPU perto de 270%. Com a placa em uso (13% a 34%, cerca de 880 MiB) e a imagem ainda ruim, há dois suspeitos. A captura: a ordem das entradas do <code>ffmpeg</code> (caso 7). E o próprio jogo desenhando poucos quadros novos por segundo, com a captura a 60 (caso 14, visto em 2026-12-25): pergunte <code>mat_queue_mode</code> pelo console do jogo; o valor certo é <code>0</code>.</details>

6. Por que `docker compose restart servidor-1` no meio de uma partida é uma decisão cara?
   <details><summary>Resposta</summary>Porque a parada não espera a fila: a captura para, o jogo fecha e a transmissão é encerrada sem enviar o último minuto. Depois o contêiner sobe, lê o plano no site, espera os "Segundos antes de a transmissão começar", abre o jogo de novo e cria <strong>outra</strong> transmissão.</details>

7. A transmissão começou e o log mostra `A match started on ...`, mas trinta segundos depois ainda não há `The broadcast "..." started.` É um defeito?
   <details><summary>Resposta</summary>Não. O programa espera o jogo terminar de carregar o mapa antes de criar a transmissão: ele pergunta <code>status</code> e <code>getpos</code>, e só segue quando há <code>hostname:</code> e uma posição diferente de zero. No teste de 2026-12-24 isso levou 33 s. Vira problema se passar de 3 minutos (<code>StartTimeout</code>).</details>

8. O placar do site mudou e o título da live continua o mesmo. Cite duas razões normais.
   <details><summary>Resposta</summary>O programa lê as partidas uma vez por minuto, e a mudança ainda espera o atraso da transmissão, para o título não contar o resultado antes de o vídeo mostrá-lo. Além disso, o resultado do último mapa só chega ao site quando a rodada seguinte começa.</details>

9. A conta de transmissão foi tirada do servidor por um admin. O que deveria ter impedido, e quem ainda consegue?
   <details><summary>Resposta</summary>A imunidade 101 que o <code>l4d2_broadcast_accounts</code> dá à conta (desde a 1.1.0): com <code>sm_immunity_mode 1</code>, <code>sm_kick</code> e <code>sm_ban</code> respondem <code>You cannot target this player</code>. Um admin root e o console do servidor ainda conseguem, por desenho do SourceMod. Se um admin comum conseguiu, confira com <code>sm_who</code> se a conta aparece como <code>Broadcast account</code>.</details>

10. Dos treze primeiros casos, quais foram resolvidos por uma mudança no código e quais são só procedimento? E em que estado estão os casos 14 a 17?
   <details><summary>Resposta</summary>Código ou arquivos de deploy: 1 (<code>security_opt</code> no Compose), 2 (Steam sem VirtualGL no <code>entrypoint.sh</code>), 5 e 6 (o <code>stream-game</code> abre o jogo direto, dentro do Steam Linux Runtime 1.0), 7 (ordem das entradas do <code>ffmpeg</code>), 8 (<code>hidepanel info</code>, e depois o envio dos comandos antes da captura), 10 (argumentos de rede), 12 (esperar o mapa carregar) e 13 (reenviar o segmento quando o destino cai). O caso 4 sumiu por consequência do 5. Procedimento: 3 (abrir janelas por URL), 9 (testar com modo de partida) e 11 (regras do YouTube). Os casos 14 a 17, da transmissão de 2026-12-25, foram corrigidos no código (os argumentos de abertura do jogo no <code>appsettings.json</code>, o detector e o plugin da câmera 1.4.0) e publicados no mesmo dia: o pull request #8 entrou na <code>main</code>, a imagem chegou à máquina (revisão <code>61830e7</code>), e o plugin da câmera chegou aos servidores de jogo (a 1.4.0 e depois a 1.5.0, que o servidor de produção carregou). Conferido depois: no contêiner, o console respondeu <code>"mat_queue_mode" = "0"</code> e a captura sem compressão deu 55 imagens distintas por segundo; num teste em produção das 13:19 às 13:31, com um jogador de verdade, o programa não abriu o jogo com o servidor sem modo de partida, a imagem ficou entre 53 e 60 imagens por segundo, a câmera foi vista em primeira e em terceira pessoa e o painel do <i>ready-up</i> ficou escondido. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver.</details>

11. Você quer que a próxima transmissão saia como não listada e com 120 s de atraso. Que comandos roda na máquina?
   <details><summary>Resposta</summary>Nenhum. Os dois valores são campos da aba Transmissão do servidor, no site. O programa relê o plano uma vez por minuto, sem recriar o contêiner. Uma transmissão que já está no ar fica com a privacidade e o atraso com que começou; a mudança vale na seguinte.</details>

12. O log mostra <code>The site answered Unauthorized for .../api/broadcast/settings.</code> uma vez por minuto, num contêiner que ontem funcionava. O que aconteceu, e como você confirma?
   <details><summary>Resposta</summary>A chave de transmissão do <code>.env</code> deixou de valer: alguém gerou outra no site, removeu a chave, ou o servidor foi desativado. "Uma vez por minuto" diz que o programa já tinha um plano (sem plano, ele tentaria a cada 10 s). O comando do plano responde <code>401</code>; desde a v0.10.94 do site o corpo é sempre <code>{"error":"Unauthorized"}</code> e não diz qual das causas foi (até a v0.10.93 dizia: <code>InvalidKey</code> ou <code>Disabled</code>), então o resto se confere no site, na aba Chave de transmissão e no cadastro do servidor. Conserto: gerar uma chave nova, pôr em <code>Stream__Hub__Key</code> e recriar o contêiner, fora de partidas.</details>
