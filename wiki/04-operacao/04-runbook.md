# Runbook

[← Canal do YouTube](03-canal-do-youtube.md) · [Início](../README.md) · Próximo: [Pipelines →](05-pipelines.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o guia do "aconteceu X, o que eu olho?": os comandos do dia a dia, o que cada linha do log quer dizer, uma tabela de sintomas e a história de cada problema já encontrado, com a correção que entrou no código.

Referências no repositório: [`src/L4D2MatchStream/Sessions/StreamDirector.cs`](../../src/L4D2MatchStream/Sessions/StreamDirector.cs) (as reações automáticas), [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh), [`deploy/docker/game.sh`](../../deploy/docker/game.sh), [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json) e [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml).

⚠️ Os comandos `docker ...` rodam **na máquina**, por SSH, dentro da pasta do Compose (`~/l4d2-match-stream`, se você seguiu a [Primeira configuração](02-primeira-configuracao.md)). As saídas mostradas são ilustrativas, com `<...>` no lugar de valores reais. As medições citadas (placa, CPU, tempos) são as dos testes na máquina real em 2026-12-23 e 2026-12-24, as da primeira transmissão de verdade, na manhã de 2026-12-25, e as da tarde desse dia (a medição no contêiner e o teste em produção, com as correções publicadas); cada uma diz de qual. O que **não** foi testado está dito como não testado: o YouTube recusando no meio de uma transmissão, duas partidas cheias ao mesmo tempo e o uso por muitas horas seguidas. Duas transmissões ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor, e Wake on LAN não funciona nesta máquina (testado nesse dia).

> 📌 **O que mudou em 2026-12-25.** A primeira transmissão de verdade foi ao ar: a API real do YouTube aceitou criar, pôr no ar, mudar o título e encerrar. A máquina foi desligada e ligada, e tudo voltou sozinho. A transmissão mostrou cinco defeitos, que ganharam linhas na [tabela de sintomas](#sintomas-e-causas) e os [casos 14 a 17](#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60). As correções foram publicadas no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`).
>
> **O que foi conferido depois de publicar.** No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C. Num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do *ready-up* ficou escondido; a transmissão encerrou sozinha. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o registro do teste](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste em produção, das 15:22 às 15:36, com a imagem que a própria máquina buscou (revisão `651a247`) e de novo com um jogador: nada aberto sem modo de partida; 53,0 e 55,5 imagens novas por segundo no *ready-up* e 49,5 com a rodada em andamento; a placa entre 27 e 32 %; a câmera em terceira pessoa atrás do jogador; o painel do *ready-up* escondido; a live em 1920x1080 na página do YouTube; fim sozinho ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). As correções das revisões de código do fim da tarde (o plugin da câmera `1.5.1` entre elas) **não foram vistas em produção** ([as revisões](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)).
>
> **O deploy saiu deste repositório.** Desde 2026-12-25 este repositório não atualiza nenhuma máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados. Quem busca a imagem é a própria máquina, a cada meia hora (por um job agendado até 2026-12-31; desde então, por um temporizador dela), e a busca rodou de ponta a ponta nesse mesmo dia: trouxe a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar ([Atualizar a imagem](#atualizar-a-imagem)).
>
> **O que a noite de 2026-12-25 fechou.** Dois defeitos foram achados, corrigidos e vistos corrigidos em produção nessa noite. A transmissão de uma partida nova saía com o mundo todo preto: a causa foi provada, três correções no programa não seguraram, e a que segurou está no plugin da câmera `1.5.2` ([Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)). E um contêiner parado e iniciado de novo, sem ser recriado, reiniciava sem parar ([Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)). A lista do que continua sendo feito por uma pessoa está em [O que ainda é feito à mão](#o-que-ainda-é-feito-à-mão).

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
    T -- "o contêiner não fica de pé" --> A10["O contêiner reinicia sem parar"]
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
| O jogo acabou de entrar no servidor e ainda não desenha a partida (desde a noite de 2026-12-25) | Espera. A primeira verificação que encontra o jogo ativo, com uma posição, só **guarda** essa posição; o jogo conta como dentro do mapa quando uma verificação seguinte encontra outra posição, ou depois de 1 minuto, numa partida sem ninguém para assistir. Só então os comandos são enviados e a transmissão é criada ([Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)) | A cada 15 s. Custa uma verificação a mais (15 s) antes de todo começo de transmissão; o limite é `AppConsts.GameDrawTimeout`, 1 min |
| O jogo sai do servidor durante a transmissão | Manda `connect <endereço>` pelo console; se o jogo fechou, abre de novo | Primeira tentativa depois de 15 s; as seguintes a cada 90 s (`JoinTimeout`) |
| A captura morreu, ou ficou 15 s sem gravar um segmento novo | Para e reinicia o `ffmpeg` da captura | Conferido a cada 15 s (`CheckInterval`) |
| O envio parou de aceitar dados | Fecha e reabre o `ffmpeg` do envio, e reenvia o segmento. No teste de 2026-12-24 o servidor RTMP foi reiniciado no meio de uma transmissão: o envio reabriu 2 s depois, sem deixar segmento de fora | A cada 2 s |
| Um segmento não pôde ser lido, ou o `ffmpeg` do envio não pôde ser iniciado | Registra `A part of what was captured could not be sent and was left out.`, deixa aquele segmento de fora e segue com o próximo | A cada 2 s |
| O YouTube demorou demais para responder | Vale como uma falha comum: o programa registra e tenta de novo, em vez de parar. Uma transmissão que demora a encerrar não segura a próxima | Próximo ciclo |
| A criação da transmissão deu certo e a captura ou o envio falharam ao iniciar | A tentativa seguinte **reaproveita** a transmissão que já existe, em vez de criar outra | Próximo ciclo |
| O título ou a descrição não puderam ser mudados | Registra o aviso; a transmissão segue com o título anterior, e o programa tenta de novo | No mínimo 30 s depois |
| O YouTube encerrou a transmissão no meio da partida: o envio ficou tempo demais sem chegar, ou alguém a encerrou no YouTube Studio (desta revisão) | Registra o erro `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.`, para a captura e o envio, e abre **outra transmissão**, na mesma chave de stream. O que estava capturado e ainda não tinha sido enviado, até um atraso inteiro, não vai ao ar. Desde 2027-01-01, no máximo três transmissões por partida (ou o número do campo **Transmissões por partida, no máximo**, na transmissão do servidor, no site): quando o YouTube encerra a terceira, o programa registra `... which already had 3 broadcasts. The rest of the match is not broadcast.`, fecha tudo (o jogo também) e só transmite de novo na partida seguinte. Tem testes unitários e **foi visto** no YouTube de verdade em 2027-01-01, numa live de teste: ele encerra a transmissão entre 1 e 2 minutos depois de o vídeo parar ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01) · [item 51](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) | Percebido em até 1 minuto (`OnAirStatusInterval`); a transmissão nova chega ao público depois do atraso, de novo |
| A transmissão foi criada e não pôde ser ligada à chave de stream, ou chegou ao fim sem nunca ter entrado no ar (desta revisão) | **Apaga** a transmissão do YouTube, para o canal não ficar com uma à espera de um vídeo que não vem. Se o apagar falha, a transmissão fica no canal e o log diz. Tem testes unitários. A transmissão que nunca entrou no ar **foi vista** sendo apagada no YouTube de verdade em 2027-01-01 ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)); a que não pôde ser ligada à chave, não ([item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã)) | Na mesma hora; depois de uma ligação que falhou, a criação é tentada de novo 1 minuto depois |
| Um passo lançou uma exceção | Registra `The broadcast step failed and will be tried again.` e segue | Próximo ciclo |
| Um addon ou uma fonte da lista falta, mudou ou não pôde ser baixado (desde 2026-12-25) | Baixa o que falta ou mudou e remove o que saiu da lista, sempre com o jogo fechado. Um download que falha deixa o addon instalado como estava | Ao iniciar e a cada 6 h; 10 min depois de uma falha; com o jogo aberto, olha de novo a cada minuto |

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

**Parar e iniciar não é recriar.** São duas coisas diferentes, e a diferença já custou uma noite:

| O que você faz | O que acontece com o contêiner | O que fica de uma execução para a outra |
|---|---|---|
| `docker compose stop servidor-1` e depois `docker compose up -d servidor-1`, sem nada ter mudado; `docker compose restart servidor-1`; ou o boot da máquina | **O mesmo** contêiner é iniciado de novo | O volume (o login da Steam e o jogo) **e** os arquivos que a execução anterior deixou dentro do contêiner, em `/tmp` |
| `docker compose up -d --force-recreate servidor-1`; ou `docker compose up -d servidor-1` depois de a imagem, o Compose ou um `.env` mudar | Um contêiner **novo** é criado | Só o volume. O `/tmp` começa vazio, e a fila do atraso também |

Até a noite de 2026-12-25, o primeiro caminho deixava o contêiner reiniciando sem parar: é o [Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar). Desde a imagem dessa noite, o script de início limpa o que a execução anterior deixou, e o mesmo contêiner volta a subir (visto duas vezes em produção, com `stop` seguido de `up -d`). Os dois caminhos encerram uma transmissão que esteja no ar.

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

O jogo é aberto com `-netconport 27999`: uma porta TCP local, de texto puro, que aceita comandos de console e devolve a saída. O programa usa essa porta para perguntar `status`, `getpos` e, desde a noite de 2026-12-25, `name`, enviar os comandos de depois da conexão e mandar `quit`. A imagem não traz uma ferramenta pronta para isso; o comando abaixo usa um recurso do `bash` (`/dev/tcp`) para fazer à mão o que o `GameClient` faz:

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
| `setpos` com uma posição de verdade, e a linha da conta no `status` **sem** `active` (`spawning`, por exemplo) | Idem: o jogo foi mandado entrar de novo, ou está trocando de mapa, e responde a posição antiga enquanto carrega |
| `setpos` com uma posição de verdade, a conta `active`, e é a **primeira** verificação que vê isso | Ainda `Loading`: o programa só guarda a posição |
| A mesma posição da verificação anterior, há menos de 1 minuto | Ainda `Loading`: o jogo está na lista, mas ainda não desenha a partida |
| Uma posição **diferente** da guardada, ou a mesma há mais de 1 minuto | O jogo está dentro do mapa (`Playing`) |

No teste de 2026-12-24, o `hostname:` apareceu 14 s depois de o jogo ser aberto, e a posição só deixou de ser zero aos 33 s. Nesse intervalo, o `status` mostrava o cliente como `spawning`; depois, como `active`. O porquê dessa pergunta dupla está em [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta).

**`active` não quer dizer "com imagem".** Depois que um modo de partida manda a conta entrar de novo, o servidor a lista como `active` cerca de 15 s **antes** de o jogo desenhar a partida (medido quatro vezes na noite de 2026-12-25: de 14 a 16 s). Nesses segundos o quadro é todo preto, e o `getpos` responde uma posição fixa, a do ponto em que o servidor pôs o jogador. Quando a imagem chega, a posição muda, porque a câmera vai para um jogador. É por isso que as três últimas linhas da tabela existem ([Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)). Para ver à mão o que o programa vê, mande os três comandos de uma vez:

```bash
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; printf "status\ngetpos\nname\n" >&3; timeout 2 cat <&3'
```

Na resposta, a linha que começa com `#` e traz o nome da conta é a dela na lista de jogadores: o primeiro número é o que o servidor deu a ela nesta entrada, e `active` ou `spawning` é o estado. Repita o comando alguns segundos depois e compare a linha `setpos`. (São os três comandos que o programa envia numa conexão só; esta linha, escrita assim, não foi executada para esta página.)

### Atualizar a imagem

O `Build and publish` publica uma imagem nova a cada mudança na `main` ([Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina)). **Este repositório não atualiza nenhuma máquina:** desde 2026-12-25 o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` não existem mais, e o repositório público não tem runner, nem ambiente `homelab`, nem workflow que toque numa máquina. O motivo está em [Por que o deploy saiu deste repositório](06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório).

**Na máquina do projeto, quem busca a imagem é a própria máquina.** Um temporizador dela (nos minutos 07 e 37 de cada hora) roda um script que a configuração da própria máquina instalou; essa configuração mora num repositório privado do dono do projeto. O script baixa a imagem. Para cada servidor que está rodando: se ele já está com essa imagem e com o Compose da máquina, nada acontece; se está no ar, é pulado e fica para a rodada seguinte (o script nunca espera); senão, é recriado. Um servidor que reinicia sem parar também é trocado, sem a pergunta "está no ar?". No fim, as imagens antigas são apagadas. Desde 2026-12-31 o script não busca mais o `deploy/docker-compose.yml` daqui: o Compose da máquina é escrito pela configuração dela, e uma mudança no arquivo deste repositório tem de ser copiada à mão para lá. Até esse dia, quem começava o script era um job agendado do repositório privado, num runner dele instalado na máquina. O passo a passo está em [Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem). O conjunto rodou de ponta a ponta em 2026-12-25, com o servidor fora do ar; e, na noite desse dia, uma execução encontrou o servidor no ar, não trocou o contêiner e deixou para uma execução seguinte ([o que foi e o que não foi testado](06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)).

> 📌 **Um servidor pulado não é trocado quando a transmissão acaba.** Ele é trocado na **execução seguinte** da busca, que roda a cada meia hora. Se outra partida começar antes, é pulado de novo. Para não esperar, depois que a transmissão acabar: comece à mão o workflow do repositório privado, ou use os comandos abaixo.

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

> ⚠️ **Atenção.** O `docker-compose.yml` e a imagem **mudam juntos**. Se a imagem nova veio de um commit que mexeu no Compose, pegue o `deploy/docker-compose.yml` desse commit antes do `up -d`. Na máquina do projeto, desde 2026-12-31, o arquivo da pasta é escrito pela configuração dela: lá, a mudança é copiada para o repositório privado, e não para a pasta. O commit está no rótulo da imagem:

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

> 📌 **Publicado na noite de 2026-12-25.** Este roteiro vale para a imagem que tem o instalador de addons e de fontes ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)), publicada nessa noite (pull request #11). Numa imagem anterior, um addon só entra copiando o arquivo para a pasta `addons` do jogo, no volume. O roteiro vem do código e de uma execução do programa novo no contêiner de verdade ([o registro](../05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)). Com a imagem publicada, o que se viu foi o jogo carregando os addons que ela instalou; acrescentar e tirar um item, como nos passos abaixo, **não foi testado** nela.

Um addon da transmissão é um item da Workshop da Steam. Para o programa, ele é **um número numa lista**: o número no fim do endereço do item. A lista fica no `servidor-1.settings.env`, o segundo arquivo do servidor, ao lado do `servidor-1.env`. Esse arquivo não tem segredo.

| Quero... | O que fazer no `servidor-1.settings.env` |
|---|---|
| Acrescentar um addon | Mais uma linha `Stream__Addons__Workshop__N=<número>`, com o índice seguinte (`__0`, `__1`, `__2`...). Antes disso, o addon entra na seção **Créditos** dos três READMEs |
| Tirar um addon | Apagar a linha dele |
| Acrescentar uma fonte | Mais uma linha `Stream__Addons__Fonts__N=<endereço https>`, de um arquivo `.ttf` ou `.otf`, ou de um `.zip` com fontes |
| Aumentar a fonte do chat (2026-12-27) | A linha `Stream__Addons__ChatFontPercent=160`: a porcentagem do tamanho do jogo. `160` leva o 22 de 1920x1080 para 35. Só vale com os comandos `mat_setvideomode` de abertura no mesmo arquivo |
| Voltar o chat ao tamanho do jogo | Apagar essa linha, ou pôr `100`. O programa apaga o `stream_chat_font.vpk` |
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
| A HUD da transmissão | Não é um addon: vem na imagem ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)). A HUD de casting, usada até 2026-12-30, pedia o addon, a fonte e os comandos `-score` e `+score`: as duas não devem ficar ligadas juntas |
| Onde conferir os arquivos | `docker compose exec servidor-1 ls -l "/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2/left4dead2/addons"` (não executado para esta página) |

### Desligar e ligar a máquina

A máquina pode ser desligada quando não há partida. **Desligar durante uma transmissão corta a transmissão**: o contêiner recebe o sinal de parada e tem os 45 s do `stop_grace_period` para encerrar, sem esperar a fila do atraso esvaziar (a regra 2 de [Antes de tudo](#antes-de-tudo-três-regras)).

Desde 2026-12-26 a máquina do projeto também **dorme sozinha** quando nada está em uso e acorda pelo relógio dela ([Preparar a máquina](01-preparar-a-maquina.md#dormir-e-acordar-sozinha)). Dormir não é desligar: o contêiner fica como estava e volta a rodar ao acordar. Desde 2026-12-27, a partir da 00:00, ela **desliga** em vez de dormir quando nada está em uso, e no dia seguinte alguém a liga pelo botão. Se o SSH não responder, ela pode estar dormindo ou desligada: um toque curto no botão a acorda ou a liga.

| O que fazer | Como |
|---|---|
| Desligar | `sudo poweroff`, por SSH (pede a senha do dono da máquina), ou um toque curto no botão de ligar |
| Ligar | Só pelo **botão**. A máquina não tem Wake on LAN e o relógio dela não a liga desligada (testado em 2026-12-26) |
| Acordar, quando ela está dormindo | Um toque curto no botão, ou esperar o próximo despertar pelo relógio |

Depois de ligar, não há nada a fazer à mão. Volta sozinho: o Docker, o firewall, o contêiner (pela política `restart: unless-stopped`, desde que você não o tenha parado antes) e a Steam, que entra na conta com a sessão guardada no volume. Confira com o [checklist rápido de saúde](#checklist-rápido-de-saúde). O runner deste repositório, que também voltava sozinho, não existe mais desde 2026-12-25: a atualização da imagem está em [Atualizar a imagem](#atualizar-a-imagem).

> ✅ **Testado em 2026-12-25.** O dono da máquina a desligou e ligou, e tudo voltou sozinho: o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, e os dois *runners* do GitHub Actions que a máquina tinha naquela manhã (o deste repositório deixou de existir no mesmo dia). Foi o primeiro reinício de verdade desde a correção que entrega a placa de vídeo ao contêiner por `devices:` ([ponto de atenção 28](../06-pontos-de-atencao.md#28-o-contêiner-perde-a-placa-de-vídeo-quando-o-systemd-recarrega-as-unidades-na-máquina)), e o primeiro boot com a espera de até 60 s do Docker pelos arquivos de dispositivo da placa, posta na noite de 2026-12-24. Foi **um** teste: depois de ligar a máquina, o checklist continua valendo. Ligar pela rede (Wake on LAN) continua **não testado**.

> ⚠️ **O que a noite de 2026-12-25 acrescentou.** Ligar a máquina inicia **o mesmo** contêiner de antes, com os arquivos que a execução anterior deixou dentro dele. Nessa noite, parar e iniciar o mesmo contêiner com `docker compose stop` e `docker compose up -d` o deixou reiniciando sem parar ([Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)). O boot da manhã, acima, voltou sozinho com o script de início antigo; por que ele não caiu no mesmo defeito **não foi investigado**. O script foi corrigido nessa noite, e a correção foi vista duas vezes com `stop` e `up -d`. **Desligar e ligar a máquina com a correção foi testado às 23:29 dessa noite:** segundos depois o contêiner estava de pé, sem reiniciar em laço. Depois de ligar a máquina, olhe `docker compose ps`: se o contêiner aparecer como `Restarting`, o caminho é o do Caso 21.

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
| `The broadcast is on the air. The site is told while it lasts.` | `BroadcastAnnouncer` | O YouTube respondeu que a transmissão está no ar, e daí em diante o site é avisado de qual vídeo é, para mostrá-lo na página ao vivo do servidor. Uma vez por transmissão, só com `Kind=YouTube`. Desde a noite de 2026-12-25, e vista em produção nessa noite, sem aviso sobre o site em seguida ([o código](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)) |
| `The capture was stopped.` | `CaptureEncoder` | A captura parou: fim da partida, ou reinício por travamento |
| `The game was closed.` | `GameClient` | O jogo recebeu `quit` (e foi encerrado à força se não saiu em 10 s) |
| `The match ended. The broadcast goes on until what was captured is sent.` | `StreamDirector` | Fim da partida. A fila ainda tem cerca de um minuto para enviar |
| `The broadcast ended.` | `StreamDirector` | A fila esvaziou e a transmissão foi encerrada |
| `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.` | `StreamDirector` | Desta revisão, e uma das duas linhas de **erro** do diretor: com a partida no ar, o YouTube respondeu que a transmissão acabou. A captura e o envio param, e em seguida vêm as linhas de uma transmissão nova (`The broadcast "..." started.` em diante). O canal fica com duas lives dessa partida. Desde 2027-01-01 ela aparece no máximo duas vezes por partida. Procure antes dela o que parou o envio (`The stream stopped taking data ...`); um envio que trava sem fechar não deixa linha nenhuma antes dela. Observado em 2027-01-01, numa live de teste ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |
| `YouTube ended the broadcast in the middle of the match, which already had 3 broadcasts. The rest of the match is not broadcast.` | `StreamDirector` | Desde 2027-01-01, a outra linha de **erro** do diretor: o YouTube encerrou a terceira transmissão da partida, e uma partida tem no máximo três. A captura para e o jogo fecha (`The capture was stopped.`, `The game was closed.`); o resto da partida não é transmitido. Não há o que reiniciar: a partida seguinte é transmitida de novo. Descubra por que o envio caiu três vezes na mesma partida: procure, antes dela e das duas linhas `... The match goes on in a new one.`, o que parou o envio (`The stream stopped taking data ...`). Observado em 2027-01-01, numa live de teste, com `2 broadcasts`, porque o limite no site era 2 ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |
| `The broadcast never went on the air and was removed from YouTube.` | `YouTubeBroadcastService` | Desta revisão: no fim, a transmissão ainda estava em `created` ou `ready`, e foi apagada em vez de encerrada. Observado em 2027-01-01, 6 s depois de um `docker compose stop` ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) |
| `The broadcast that could not be bound to its stream was removed from YouTube.` | `YouTubeBroadcastService` | Desta revisão: a ligação com a chave de stream falhou logo depois da criação, e a transmissão recém-criada foi apagada. A falha da ligação vem em seguida, em `The broadcast step failed and will be tried again.` Não observado |
| `The broadcast that could not be bound to its stream stays on the channel: ...` | `YouTubeBroadcastService` | O mesmo caso, quando o apagar também falhou: a transmissão ficou no canal e precisa ser apagada à mão, no YouTube Studio. Não observado |
| `The site could not be reached: ...` | `HubClient` | Falha de rede até o site |
| `The site took too long to answer.` | `HubClient` | O site não respondeu em 10 s |
| `The site answered <Status> for <endereço>.` | `HubClient` | O site respondeu com erro. O fim do endereço diz qual chamada: `api/broadcast/settings` (o plano; com `Unauthorized`, é a chave de transmissão), `api/broadcast/youtube-token` (o acesso ao YouTube: `Unauthorized`, `Conflict` ou `BadGateway`), `api/v1/servers/...` (quem está no servidor), `api/v1/matches...` (as partidas, usadas no título e na descrição) ou, desde a noite de 2026-12-25, `api/broadcast/on-air` (o aviso do vídeo no ar, e o do fim da transmissão) |
| `The answer of the site could not be read: ...` | `HubClient` | O site respondeu algo que não é o JSON esperado |
| `The game did not join the server in time and will be started again.` | `StreamDirector` | 3 minutos sem o jogo ficar dentro do mapa: sem `hostname:` no `status`, ou sem uma posição de verdade no `getpos`. Até a imagem de 2026-12-24, os 3 minutos contavam desde a abertura do jogo; desde a de 2026-12-25, contam desde a última verificação em que ele estava dentro do mapa. Desde a noite de 2026-12-25, "dentro do mapa" pede também que a conta esteja `active` na lista de jogadores e que a posição tenha mudado desde a primeira verificação (ou 1 minuto). **Vista em produção nessa noite**, numa partida nova, com o plugin da câmera anterior ao `1.5.2`: o jogo ficou 3 minutos na tela de carregamento, com o servidor o listando como `active` e a posição zero; o programa escreveu esta linha, abriu o jogo de novo, e a segunda abertura entrou com imagem ([Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)) |
| `The game is not on the server. Joining ... again.` | `StreamDirector` | O jogo saiu do servidor durante a transmissão |
| `The addon ... (Workshop item ...) was installed.` | `WorkshopInstaller` | Um addon foi baixado, novo ou atualizado. Desde 2026-12-25, como as três linhas de baixo ([todas as linhas](../03-codigo/13-addons-e-fontes.md#o-que-aparece-no-log)) |
| `The addon ... left the list and was removed.` | `WorkshopInstaller` | Um addon que o programa tinha trazido saiu da lista e foi apagado |
| `... font files of ... were installed.` | `FontInstaller` | Um endereço de fonte foi instalado, pela primeira e única vez |
| `The addon of the chat font was built: ...`, `The chat has the font of the game again: ...` | `ChatFontInstaller` | Desde 2026-12-27: o addon da fonte do chat foi montado, ou apagado porque o valor voltou a `100` |
| `The addon of the chat font was not built: ...`, `... could not be built: ...`, `Stream:Addons:ChatFontPercent goes from ...` | `ChatFontInstaller` | O pacote do jogo não pôde ser lido, não tem a fonte do chat, ou o valor está fora de 50 a 300. O chat fica como está; nova tentativa em 10 minutos |
| `The Workshop item ... was not installed: ...`, `... could not be downloaded: ...`, `Steam ... about the Workshop items.` | `WorkshopInstaller` | A Steam não entregou um item, um download falhou ou a Steam não respondeu. O que está instalado fica; nova tentativa em 10 minutos |
| `The console of the game did not take the commands: ...` | `GameClient` | A porta do console não respondeu |
| `The stream stopped taking data and will be opened again: ...` | `DelayedPublisher` | O `ffmpeg` do envio caiu (o destino recusou ou a rede falhou) |
| `The stream said: ...` | `DelayedPublisher` | Uma linha de erro do `ffmpeg` do envio. A chave de stream aparece como `<hidden>` |
| `A part of what was captured could not be sent and was left out.` | `DelayedPublisher` | Um segmento não pôde ser enviado por um erro que não é de rede. Ele foi deixado de fora e o envio seguiu. A causa vem logo abaixo |
| `The title and the description of the broadcast could not be changed: ...` | `BroadcastJournal` | O YouTube recusou a mudança, ou demorou demais. A transmissão segue com o título anterior |
| `YouTube did not say whether the broadcast is on the air: ...` | `BroadcastAnnouncer` | A pergunta "a transmissão já está no ar?" falhou: o YouTube recusou ou demorou, ou o site não entregou o acesso ao YouTube. A transmissão segue; a pergunta é feita de novo no anúncio seguinte. Desde a noite de 2026-12-25; lido do código e de um teste unitário, não observado. Desta revisão: com a transmissão já no ar a pergunta continua, uma vez por minuto, e a linha pode aparecer nesse ritmo enquanto o YouTube ou o site não respondem |
| `YouTube did not let the broadcast be played on other sites: ...` | `BroadcastAnnouncer` | O pedido para o vídeo tocar em outros sites (a incorporação) falhou: o YouTube recusou, demorou, respondeu sem atender, ou o site não entregou o acesso ao YouTube. A transmissão segue e o site é avisado do vídeo do mesmo jeito; na página do servidor aparece a imagem da transmissão com o caminho para o YouTube. O pedido é repetido no anúncio seguinte, no máximo cinco vezes por transmissão. Desde a noite de 2026-12-25; lido do código e dos testes unitários, não observado: nas duas transmissões de produção dessa noite em que o pedido do pull request #15 foi conferido, o YouTube aceitou e a linha não apareceu ([Caso 19](#caso-19-o-vídeo-não-tocava-dentro-do-site)) |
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
| `The site answered NotFound for .../api/broadcast/on-air.`, a cada 30 s durante uma transmissão (a cada 20 s no fim dela) | O site é mais antigo que o programa e não conhece o aviso do vídeo no ar. O site de produção conhece, desde a noite de 2026-12-25. **Não observado**: vem da leitura do código | A versão do site para onde `Stream__Hub__Url` aponta | Nada urgente: a transmissão no YouTube não é afetada; só o vídeo não aparece na página ao vivo do servidor. Publicar a versão do site que tem o aviso ([item 45](../06-pontos-de-atencao.md#45-o-anúncio-do-vídeo-só-serve-com-o-site-novo-no-ar)) |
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
| A mesma linha **uma vez**, numa partida nova, com o jogo parado na tela de carregamento e o servidor listando a conta como `active` | O plugin da câmera do servidor de jogo é anterior ao `1.5.2`: ele registra a conta como caster, e a manda entrar de novo, enquanto o jogo dela ainda carrega o mapa. Visto na noite de 2026-12-25, antes de o `1.5.2` existir | `sm plugins list` no servidor de jogo: a versão do `l4d2_stream_camera` | Nada na hora: o programa abre o jogo de novo sozinho, e a segunda abertura entrou com imagem. Depois, levar o plugin `1.5.2` ao servidor de jogo: [Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) |
| A transmissão demora mais para começar do que antes | Nada: desde 2026-12-24 o programa espera o mapa carregar antes de criar a transmissão. Desde a noite de 2026-12-25 espera também o jogo **desenhar** a partida: uma verificação a mais (15 s) em todo começo e, numa partida nova, os cerca de 10 s que o plugin espera antes de mandar a conta entrar de novo e a segunda entrada dela. Nas duas partidas novas conferidas nessa noite, a transmissão foi criada 1 min 51 s e 1 min 36 s depois de o jogo ser aberto | `getpos` pelo console responde uma posição que muda pouco antes de `The broadcast "..." started.` | Esperar |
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
| A live sai sem as texturas e os céus novos, ou sem outro addon da lista (com a imagem que tem o instalador, desde 2026-12-25) | A lista não chegou ao contêiner (o `servidor-1.settings.env` não existe, ou o contêiner não foi recriado depois da mudança), a Steam não entregou o item, ou o download ainda não terminou | `docker compose exec servidor-1 env \| grep Stream__Addons`; as linhas dos addons no log | [Acrescentar ou tirar um addon](#acrescentar-ou-tirar-um-addon-da-transmissão) |
| A live sai sem a HUD, ou só com a marca (desde 2026-12-30) | O servidor de jogo não carregou o `l4d2_stream_hud`, ou a captura não aceitou a HUD | `sm plugins list` no servidor de jogo; no log do programa, `HUD` | [Quando algo falha](../03-codigo/14-hud-da-transmissao.md#quando-algo-falha) |
| A página ao vivo do servidor mostra uma imagem da transmissão e um botão para assistir no YouTube, em vez do vídeo tocando | O YouTube não deixa essa transmissão tocar em outros sites: ela está com "permitir incorporação" desligado | A linha `YouTube did not let the broadcast be played on other sites: ...` no log; a caixa "permitir incorporação" da transmissão, no YouTube Studio | [Caso 19](#caso-19-o-vídeo-não-tocava-dentro-do-site) |
| A visão em primeira pessoa aparece sem a mira | O jogo tem `crosshair 0` salvo e foi aberto sem `+crosshair 1` (uma imagem anterior à noite de 2026-12-25, ou `Stream__Game__Arguments` trocado no `.env`) | `crosshair` no console do jogo | [Caso 18](#caso-18-a-mira-não-aparecia-na-transmissão) |
| A transmissão de uma partida **nova** sai com o mundo todo preto, do começo ao fim | **Corrigido na noite de 2026-12-25.** Os comandos de abertura, que definem de novo o modo de vídeo, chegavam nos segundos em que o jogo, mandado entrar de novo pelo sistema de casters, já estava na lista de jogadores e ainda não desenhava a partida. Se voltar a acontecer: uma imagem anterior a essa noite, um plugin da câmera anterior ao `1.5.2` no servidor de jogo, ou um caso que a correção não cobre | O retrato da tela mostra o mundo preto, com o console ainda desenhado. O commit da imagem (`org.opencontainers.image.revision`) e, no servidor de jogo, `sm plugins list` | Enviar `retry` ao console do jogo traz a imagem de volta na hora. Depois, conferir as duas versões: [Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) |
| O contêiner reinicia sem parar, e o log repete `E: [pulseaudio] main.c: Daemon startup failed.` | O **mesmo** contêiner foi parado e iniciado de novo (`stop` e `up -d`, ou o boot da máquina) com uma imagem anterior à noite de 2026-12-25: o servidor de som encontra o arquivo de processo da execução anterior e não sobe. Visto nessa noite | `docker compose ps` mostra `Restarting`; `docker compose logs --tail 20 servidor-1` (o `exec` não serve: o contêiner não fica de pé) | `docker compose up -d --force-recreate servidor-1`, fora de partida: [Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) |
| Com o servidor de jogo **sem** modo de partida, o programa abre o jogo mesmo assim, e a conta aparece como sobrevivente | O modo de partida foi descarregado no servidor de jogo, e o site continuou informando o nome dele por um tempo. Visto na noite de 2026-12-25 | O `curl` do site: `"configuration"` ainda traz o nome do modo; no servidor de jogo, nenhum modo carregado | Esperar o site atualizar, ou carregar o modo de partida. O registro está no [ponto de atenção 38](../06-pontos-de-atencao.md#38-o-nome-do-modo-de-partida-pode-sobrar-depois-de-o-modo-ser-descarregado) |
| A transmissão continua cerca de um minuto depois que o jogo fechou | Nada: é a fila esvaziando | `The match ended. ...` seguido de `The broadcast ended.` | Esperar |
| O canal tem duas ou três lives da mesma partida, e a primeira acaba no meio dela (desta revisão) | O YouTube encerrou a primeira, ou alguém a encerrou no YouTube Studio, e o programa abriu outra. Desde 2027-01-01 são no máximo três por partida. **Observado em 2027-01-01**, numa live de teste, com o encerramento automático ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) | A linha de erro `YouTube ended the broadcast in the middle of the match. ...` no log, e o que vem antes dela | Nada na hora: a partida segue na transmissão nova. Para tirar uma live do ar de propósito, desligue a transmissão do servidor no site (ela termina depois do tempo de terminar), e não no YouTube Studio ([itens 51 a 55](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |
| A partida continua no servidor, mas a terceira live dela acabou e nenhuma outra começa (desde 2027-01-01) | O YouTube encerrou três transmissões dessa partida, e uma partida tem no máximo três (ou o número do campo **Transmissões por partida, no máximo**, no site). O programa fechou o jogo e espera a partida seguinte. **Observado em 2027-01-01**, numa live de teste, com o limite em 2 ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) | A linha de erro `... which already had 3 broadcasts. The rest of the match is not broadcast.` no log, depois de duas `... The match goes on in a new one.` | Nada para reiniciar: a partida seguinte é transmitida de novo. Descubra por que o envio caiu três vezes na mesma partida: o que vem antes de cada linha de erro (`The stream stopped taking data ...`), a rede, o YouTube ([o limite](../03-codigo/07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)) |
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

### Caso 18: a mira não aparecia na transmissão

- **Sintoma.** Na visão em primeira pessoa, a transmissão saía sem a mira. Visto na noite de 2026-12-25.
- **Causa.** O jogo de produção tinha `crosshair 0` salvo. O `cl_crosshair_alpha` já estava em 255: não era ele.
- **Correção.** O jogo passou a ser aberto com `+crosshair 1`, em `Stream:Game:Arguments`, logo depois de `+mat_queue_mode 0`. Um argumento da linha de comando vence o valor salvo.
- **Conferido.** Com `crosshair 1`, a mira apareceu na visão em primeira pessoa. A imagem publicada nessa noite abre o jogo com o argumento.
- **Como conferir:**

```bash
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "crosshair" >&3; timeout 2 cat <&3'
```

- **Onde está no código.** [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) e [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json).

### Caso 19: o vídeo não tocava dentro do site

- **Sintoma.** A página ao vivo do servidor mostrava o painel do vídeo com uma imagem da transmissão e um botão para assistir no YouTube, em vez do vídeo tocando. Visto na noite de 2026-12-25, na primeira transmissão de verdade com o aviso do vídeo no ar.
- **Causa.** A transmissão criada pela API nasceu com "permitir incorporação" **desligado**, e o player do YouTube na página respondeu erro 150. Marcar a caixa à mão no YouTube Studio, na transmissão já no ar, fez o vídeo tocar no site na hora.
- **As tentativas.** Pedir a incorporação na criação (`contentDetails.enableEmbed`, pull request #12): o YouTube recusou a transmissão inteira, `400 invalidEmbedSetting`, e nenhuma transmissão começou. Pedir no vídeo logo depois de criar a transmissão (pull request #13): o YouTube respondeu 200 e ignorou. Pedir quando a transmissão entra no ar (pull request #14): funcionou, e a transmissão seguinte tocou dentro do site sozinha.
- **O que o teste não separa.** Nessa mesma noite os recursos avançados do canal passaram de qualificados a ativados no YouTube Studio, depois das duas falhas e antes do acerto, e ninguém registrou quando. Não se sabe se o que decidiu foi a hora do pedido, a ativação, ou as duas ([Canal do YouTube](03-canal-do-youtube.md#5b-os-recursos-avançados-para-o-vídeo-tocar-no-site)).
- **Estado.** O programa pede a incorporação quando a transmissão entra no ar e, desde o pull request #15 (na `main` na mesma noite), repete o pedido a cada anúncio, no máximo cinco vezes, até o YouTube aceitar. O pedido do pull request #15 foi conferido em produção em mais duas transmissões dessa noite: nas duas o YouTube respondeu que o vídeo podia tocar em outros sites (a consulta oEmbed respondeu `200`), e o log não trouxe o aviso. Como o YouTube aceitou, **a repetição depois de uma recusa** continua só com testes unitários. Do lado do site, a versão v0.10.98, em produção, foi conferida num navegador contra uma transmissão de verdade, por volta das 21:50: o vídeo toca dentro da página; esconder e mostrar o vídeo funciona, e a escolha é lembrada depois de recarregar; com o script do player do YouTube preso, sem resposta, o caminho para o YouTube aparece depois do tempo limite do pedido da página; e uma transmissão privada não aparece na página.
- **Se acontecer de novo:**
  1. Confira que os recursos avançados do canal estão ativados (YouTube Studio > Configurações > Canal > Qualificação para recursos).
  2. Procure no log `YouTube did not let the broadcast be played on other sites: ...`: a mensagem diz o que o YouTube respondeu.
  3. Na transmissão que está no ar, marque "permitir incorporação" no YouTube Studio. O site passa a tocar o vídeo.
- **Onde está no código.** [`AllowOnOtherSitesAsync`](../03-codigo/06-transmissoes-youtube-e-rtmp.md#allowonothersitesasync-três-requisições).

### Caso 20: a transmissão de uma partida nova saía preta

> ✅ **Resolvido na noite de 2026-12-25.** A causa foi provada. Três correções no programa não seguraram; a que segurou está no plugin da câmera `1.5.2`. A prova em produção foram **duas** partidas novas seguidas, com um jogador.

- **Sintoma.** A transmissão saía com o mundo do jogo **todo preto**, do começo ao fim. O console do jogo continuava desenhado; `cl_drawhud`, `r_drawvgui` e `r_drawworld` estavam com os valores de sempre; a placa de vídeo e o codificador trabalhavam. Na primeira vez em que foi visto, na noite de 2026-12-25, foram cerca de 12 minutos de transmissão preta, até alguém enviar `retry` ao console do jogo: ele reconectou ao servidor, e a imagem voltou.
- **O primeiro diagnóstico estava errado.** O caso foi registrado como "a primeira transmissão depois de recriar o contêiner", porque foi assim que apareceu, e ficou como defeito aberto, de causa não provada. Enviar de novo os comandos de início, ou `gameui_activate` e `gameui_hide`, com o jogo já na partida, não trazia a tela preta de volta. As rodadas seguintes da noite mostraram que recriar o contêiner não era o que decidia:

  | Rodadas (horário aproximado) | A partida | A conta | A imagem |
  |---|---|---|---|
  | 19:12, 20:44 e 21:03 | **Nova**: o modo de partida tinha acabado de ser carregado, com a lista de casters vazia, e o jogo foi aberto do zero | Foi registrada como caster e mandada entrar de novo | **Preta**, nas três |
  | 19:32, 19:52 e 20:06 | Já em andamento | Já era caster, e não foi mandada entrar de novo | Normal, nas três |

- **Investigação.** Três fatos, medidos em produção nessa noite:
  1. Numa partida nova, o plugin da câmera registrava a conta como caster assim que o servidor a tinha "no jogo". Para o servidor, isso já é verdade **enquanto o jogo da conta ainda carrega o mapa**. O registro manda a conta entrar de novo (é o que deixa os addons de um caster carregarem).
  2. Depois dessa segunda entrada, o servidor lista a conta como `active` cerca de 15 s **antes** de o jogo desenhar a partida. Nesses segundos o quadro é todo preto, e o `getpos` responde uma posição fixa: a do ponto em que o servidor pôs o jogador. Quando a imagem chega, a posição muda, porque a câmera vai para um jogador. Medido quatro vezes: de 14 a 16 s.
  3. Os comandos de abertura do programa (os `Stream__Game__StartCommands` da máquina, enviados uma vez a cada abertura do jogo) definem de novo o modo de vídeo, com dois `mat_setvideomode`: na época, para as fontes da HUD de casting ficarem certas; hoje, para a fonte maior do chat (a HUD de casting saiu de uso em 2026-12-30).
- **Causa.** Os dois `mat_setvideomode`, enviados **nesses segundos pretos**, a um jogo **aberto do zero**, deixavam a imagem preta pelo resto da transmissão. Só um `retry` a trazia de volta. Foi provado por contraste:

  | Experimento (horário aproximado) | Resultado |
  |---|---|
  | Uma partida nova **sem** os dois comandos (21:45) | A imagem veio depois dos 16 s |
  | Os mesmos dois comandos enviados à mão, dois minutos depois | Nenhum efeito ruim |
  | Os mesmos dois comandos enviados nos segundos pretos de um jogo que **já estava na partida havia minutos** (três experimentos, das 21:07 às 21:13) | Nenhum efeito ruim |

- **As três tentativas que não seguraram.** Todas no programa, na pergunta "o jogo já está dentro do mapa?" ([`StateAsync`](../03-codigo/03-cliente-do-jogo.md#o-jogo-entrou-já-dá-para-mostrar-stateasync)):

  | Tentativa | A regra | Testes unitários | O que se viu em produção |
  |---|---|---|---|
  | 1. Pull request #16 | O programa passou a perguntar também o `name` do jogo e a ler a linha **dele** na lista de jogadores do `status`. Se a linha não diz `active`, o jogo está carregando | 199 | Partida nova às 21:03: **preta de novo.** O jogo aparece como `active` na lista antes de desenhar |
  | 2. Pull request #17, primeiro commit | Esperar a posição mudar em relação à vista durante o carregamento, por 1 minuto no máximo | 202 | Às 22:00: **preta de novo.** O programa confere a cada 15 s (`Stream:Game:CheckInterval`) e muitas vezes nem chega a ver a posição do carregamento. A verificação anterior tinha visto a posição zero; então, para a regra, a posição "tinha mudado" |
  | 3. Pull request #18 | A regra que está no código hoje, descrita abaixo | 204 | Às 22:11: **nenhuma tela preta**, e uma cara nova do mesmo problema de fundo. O jogo ficou 3 minutos na tela de carregamento, com o servidor o listando como `active` e a posição zero. O programa desistiu (`The game did not join the server in time and will be started again.`) e abriu o jogo de novo. A segunda abertura, com a conta já caster, entrou com imagem, e a transmissão só começou depois de a posição mudar (22:16) |

- **A regra do programa, como ficou (pull request #18).** A **primeira** verificação que encontra o jogo ativo, com uma posição, só **guarda** essa posição e responde "carregando". O jogo passa a "jogando" quando uma verificação seguinte encontra outra posição, ou depois de 1 minuto (`AppConsts.GameDrawTimeout`), para a partida em que não há ninguém para a câmera mostrar. Uma vez jogando, continua jogando até ser visto carregando ou fora do servidor. Um número diferente na lista de jogadores (a primeira coluna da linha do `status`) recomeça a espera; sem console, fora do servidor ou carregando, também. As expressões que leem a resposta do console foram rodadas também contra uma resposta de verdade do jogo. O custo: **uma verificação a mais (15 s) antes de todo começo de transmissão.** Um limite, visto nas duas rodadas da prova: a reentrada que vem com o registro como caster (`ReconnectClient`) **mantém** o número da conta na lista (o número foi o mesmo antes e depois, nas duas vezes); o número só denuncia um jogo que saiu de verdade e entrou de novo. A reentrada do caster é pega antes, pela linha da conta sem `active`.
- **A correção que segurou (pull request #19): o plugin da câmera `1.5.2`.** A raiz estava no servidor de jogo: a conta era mandada entrar de novo cedo demais. O plugin passou a escutar o evento `player_activate` do motor do jogo, guarda quando cada cliente ficou ativo (`g_fActiveSince`) e só registra a conta como caster `CASTER_DELAY` (10 s) depois disso; o valor é zerado quando o cliente sai. O `.smx` versionado é o do compilador Linux 1.12.0.7260, e a conferência do workflow Plugins passou. O plugin chegou aos servidores de jogo pelo pipeline do repositório do servidor de jogo, **começado à mão** logo depois do merge ([Plugin stream camera](../03-codigo/09-plugin-stream-camera.md#caster-e-reconexão)).
- **Conferido.** Em produção, em duas rodadas seguidas, as duas com partida nova, plugin novo, jogo aberto do zero e os dois comandos de modo de vídeo no lugar. A primeira, das 22:29 às 22:33:

  | Hora | O que aconteceu |
  |---|---|
  | 22:30:05 | A primeira entrada fica `active`, **com imagem** |
  | 22:30:14 | Cerca de 10 s depois, o plugin registra a conta como caster, e ela é mandada entrar de novo |
  | 22:30:30 | `active` de novo; a imagem fica preta por 14 s |
  | 22:30:44 | A imagem chega |
  | 22:31:11 | A câmera já está num jogador (a posição mudou) |
  | 22:31:24 | O programa começa a transmissão, 1 min 51 s depois de abrir o jogo, e envia os comandos de abertura. **A imagem continua**: os quadros foram conferidos até as 22:33:10 |
  | 22:33 | A transmissão entra no ar |

  A segunda, das 22:34 às 22:38:

  | Hora | O que aconteceu |
  |---|---|
  | 22:34:24 | O programa abre o jogo |
  | 22:34:56 | A primeira entrada fica `active`, **com imagem** |
  | 22:35:05 | O plugin registra a conta como caster, e ela é mandada entrar de novo |
  | 22:35:21 | `active` de novo; a imagem ainda está preta |
  | 22:35:37 | A imagem chega, 16 s depois |
  | 22:36:00 | O programa começa a transmissão, 1 min 36 s depois de abrir o jogo |
  | 22:37:38 | A transmissão entra no ar. A imagem continuou até o fim da observação, às 22:38:02 |

  Foram **duas de duas**. Depois do teste, a última transmissão terminou sozinha: a partida acabou às 22:46:11, o programa fechou o jogo, parou a captura, enviou o minuto do atraso e encerrou a transmissão às 22:47:18, e o site tirou o vídeo da página.
- **Não testado.** Uma partida inteira, com 8 jogadores. Uma troca de mapa durante uma transmissão, com a regra nova. Uma partida sem ninguém para assistir: o limite de 1 minuto só tem testes unitários.
- **Se acontecer de novo.** A imagem volta na hora com um `retry` no console do jogo. O comando faz o jogo reconectar ao servidor; a transmissão continua:

  ```bash
  docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; echo "retry" >&3; timeout 2 cat <&3'
  ```

  Depois, confira as duas metades da correção: o commit da imagem na máquina (`org.opencontainers.image.revision`, em [Atualizar a imagem](#atualizar-a-imagem)) e, no servidor de jogo, com um modo de partida carregado, `sm plugins list`, que deve mostrar o `l4d2_stream_camera` na `1.5.2` ou mais nova. Uma partida que já estava em andamento quando o plugin novo chegou continua com o antigo até o modo de partida ser carregado de novo.
- **O precedente.** O [Caso 12](#caso-12-a-transmissão-começava-na-tela-de-carregamento-e-ficava-preta) tinha o mesmo sintoma e a mesma família de causa: comandos enviados antes de o jogo desenhar. A correção dele (esperar uma posição de verdade no `getpos`) continua valendo; este caso mostrou que ela não cobria a segunda entrada da conta.
- **Registro.** [A investigação da transmissão preta](../05-testes/01-o-que-foi-testado.md#a-investigação-da-transmissão-preta-noite-de-2026-12-25), os [pontos de atenção 46 e 47](../06-pontos-de-atencao.md#46-a-transmissão-de-uma-partida-nova-saía-preta) e [o jogo ativo que ainda não desenha](../03-codigo/03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha), em Cliente do jogo.

### Caso 21: o contêiner parado e iniciado de novo reiniciava sem parar

- **Sintoma.** Na noite de 2026-12-25, por volta das 21:42, o contêiner foi parado com `docker compose stop servidor-1` e iniciado com `docker compose up -d servidor-1`. Nada tinha mudado, então o Compose iniciou **o mesmo** contêiner, sem recriá-lo. Ele passou a reiniciar sem parar, e o log repetia:

  ```text
  E: [pulseaudio] main.c: Daemon startup failed.
  ```

- **Investigação.** Um contêiner parado guarda os arquivos da última execução: o `/tmp` dele não é apagado. Só um contêiner **novo** começa com o `/tmp` vazio ([parar e iniciar não é recriar](#subir-parar-e-ver-o-estado)).
- **Causa.** O servidor de som (PulseAudio) encontrou, na pasta dele dentro da pasta de runtime (`/tmp/runtime-stream/pulse`), o arquivo de processo da execução anterior, tomou-o por um servidor que ainda estava rodando e não subiu. O script de início ([`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh)) roda com `set -eu`: o primeiro comando que falha encerra o script, e com ele o contêiner. A política `restart: unless-stopped` o iniciava de novo, com os mesmos arquivos, e assim por diante. Havia um segundo resto, achado na leitura do script: o socket antigo da tela virtual, em `/tmp/.X11-unix`, faria a espera "a tela já subiu?" passar antes de a tela nova existir.
- **A saída na hora.** Recriar o contêiner, que começa com o `/tmp` vazio:

  ```bash
  docker compose up -d --force-recreate servidor-1
  ```

- **Correção** (pull request #17, segundo commit). Antes de subir a tela, o script apaga a pasta do servidor de som, dentro da pasta de runtime, e o socket antigo da tela, além da trava da tela, que ele já apagava ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#2-o-entrypointsh)).
- **Conferido.** Em produção, duas vezes na mesma noite (22:24 e 22:28): `stop` e `up -d` do mesmo contêiner. Ele voltou e funcionou.
- **O que isso diz de um reinício da máquina.** Ligar a máquina também inicia o mesmo contêiner. Antes desta correção, um reinício estava exposto a este defeito. O reinício da manhã de 2026-12-25 voltou sozinho, com o script antigo ([Desligar e ligar a máquina](#desligar-e-ligar-a-máquina)); por que ele não caiu no defeito **não foi investigado**.
- **Testado em 2026-12-25, às 23:29.** Desligar e ligar a máquina com a correção: o contêiner voltou sozinho, sem reiniciar em laço.
- **Se acontecer de novo.** `docker compose ps` mostra o contêiner como `Restarting`, e o `exec` não serve, porque ele não fica de pé. Leia `docker compose logs --tail 20 servidor-1`. Se a linha for a do servidor de som, a imagem é anterior a essa noite: recrie o contêiner, com o comando acima, e depois [atualize a imagem](#atualizar-a-imagem). Desde 2026-12-31 a busca automática da máquina também troca a imagem de um contêiner nesse estado, quando há uma nova (até esse dia ela só olhava os que estavam rodando, e a imagem que o conserta não chegava a ele). Se for `Stream:Hub:Url must be an https address.`, é outro caso: a [tabela de sintomas](#sintomas-e-causas) tem a linha.
- **Registro.** [Ponto de atenção 48](../06-pontos-de-atencao.md#48-um-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) e [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-contêiner-parado-e-iniciado-de-novo-noite-de-2026-12-25).

## Os outros casos

### O site fora do ar

O programa pergunta ao site a cada 10 segundos. Sem resposta, ele trata como "sem partida":

- **sem transmissão no ar**, nada começa, e o log repete um aviso do `HubClient` a cada 10 segundos;
- **com transmissão no ar**, ela **continua**. Só é encerrada se o site ficar fora por mais que os **Segundos antes de a transmissão terminar** (300 por padrão, 5 minutos). Uma queda curta do site não derruba a transmissão.

Desde 2026-12-24 o site também é quem entrega o **plano de transmissão** e o **acesso ao YouTube**. Com ele fora do ar:

- o plano que vale é o último que o programa leu. Um contêiner que subiu **durante** a queda não tem plano nenhum e espera;
- nenhuma transmissão é criada, e o título e a descrição não mudam, porque cada uma dessas operações começa pedindo um token ao site. O vídeo de uma transmissão que já está no ar **continua saindo**: o envio vai direto ao YouTube e não passa pelo site;
- se o site ainda está fora quando a transmissão termina, o pedido de encerramento falha (`The broadcast could not be ended: ...`), e quem a encerra é o próprio YouTube, quando o vídeo para de chegar (`enableAutoStop`);
- desta revisão: a pergunta que o programa faz ao YouTube uma vez por minuto, com a transmissão no ar, também começa por um token do site. Com o site fora ela falha e deixa `YouTube did not say whether the broadcast is on the air: ...` no log, uma vez por minuto; a transmissão segue;
- desde a noite de 2026-12-25, o aviso do vídeo no ar também não chega: cada tentativa deixa um aviso do `HubClient` no log e nada mais. O site esquece o vídeo 90 s depois do último aviso que recebeu e volta a mostrá-lo no primeiro aviso que chegar.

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

O log repete `The game did not join the server in time and will be started again.` a cada 3 minutos. O programa considera o jogo pronto quando a resposta do `status` tem `hostname:` (está num servidor), a resposta do `getpos` tem uma posição diferente de zero (o mapa terminou de carregar) **e**, desde a noite de 2026-12-25, a conta aparece como `active` na lista de jogadores e a posição mudou desde a primeira verificação, ou passou 1 minuto (o jogo já desenha a partida). Use os comandos pelo [console do jogo](#falar-com-o-console-do-jogo) para saber em qual delas ele parou.

| Hipótese | Como confirmar |
|---|---|
| A Steam não está com o login feito | O retrato da tela mostra a janela de login |
| O jogo abriu e parou numa mensagem de erro de conexão | O retrato da tela; `game.log` |
| O endereço que o site informa não é alcançável da rede da máquina | No `curl` do site, veja `"address"`; pelo console do jogo, tente `connect <endereço>` e leia a resposta |
| O servidor reserva as vagas (jogo de campeonato com "só os participantes entram") e a conta não está cadastrada no site | O campo **Conta de transmissão** na página do servidor |
| O console do jogo não responde | O comando do console devolve `Connection refused` com o jogo aberto |
| O jogo entrou no servidor e o mapa não termina de carregar em 3 minutos | `status` responde `hostname:` e `getpos` não dá uma posição; o retrato da tela mostra a tela de carregamento. **Observada uma vez**, na noite de 2026-12-25, numa partida nova, com o plugin da câmera anterior ao `1.5.2`: o servidor listava a conta como `active`, o `getpos` respondia a posição zero, e o jogo ficou na tela de carregamento. O programa abriu o jogo de novo sozinho, e a segunda abertura entrou. A causa era a conta ser mandada entrar de novo enquanto ainda carregava o mapa, corrigida no plugin `1.5.2` ([Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)): confira a versão com `sm plugins list` no servidor de jogo |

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
| A meia hora ainda não passou | A máquina do projeto busca a imagem a cada meia hora: uma imagem nova pode levar até esse tempo para ser notada | Esperar a próxima meia hora, ou começar à mão o workflow do repositório privado |
| O servidor estava no ar | O comando do "no ar", em [Atualizar a imagem](#atualizar-a-imagem), imprime um número | Nada: um servidor no ar é pulado, e a rodada seguinte tenta de novo. Não recrie o contêiner no meio de uma partida |
| A busca automática não está rodando | O commit da imagem não muda de uma meia hora para a outra, com um build verde e nenhuma transmissão no ar | [Atualizar à mão](#atualizar-a-imagem), fora de partidas, e depois olhar o lado privado |

Como olhar o temporizador, o script da máquina e o workflow privado **não está nesta wiki**: eles moram num repositório privado do dono do projeto, e este repositório é público. O que se pode dizer daqui está em [Deploy por pipeline](06-deploy-por-pipeline.md#operar-no-dia-a-dia). Em outra máquina, sem essa automação, a imagem só chega pelos comandos de [Atualizar a imagem](#atualizar-a-imagem).

> ⚠️ **Atenção.** Esta seção vem da leitura do desenho novo, de 2026-12-25. Na máquina foram experimentadas as partes que só leem (o Compose do commit da imagem baixado e validado, a comparação "está atualizado?" e a pergunta "está no ar?"), e depois, no mesmo dia, **o conjunto rodou de ponta a ponta**: trouxe a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar. Deu certo: nenhuma das hipóteses da tabela foi observada com ele ([o que foi e o que não foi testado](06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). O `docker compose images` também não foi executado para esta página: é um comando do próprio Compose. Desde 2026-12-31 o Compose não é mais baixado do commit da imagem, e quem começa a busca é um temporizador da máquina: esse arranjo foi testado num contêiner descartável e **não foi visto** na máquina.

## O que ainda é feito à mão

O programa resolve sozinho o que está em [O que o programa já resolve sozinho](#o-que-o-programa-já-resolve-sozinho), e a máquina busca a própria imagem. O que sobra para uma pessoa está aqui, uma linha por item, com o lugar em que cada um está explicado. A última coluna é uma **ideia**: nenhuma dessas automações está feita.

**No dia a dia e depois de uma mudança:**

| O que se faz à mão | Quando | Onde está explicado | Daria para automatizar? |
|---|---|---|---|
| **Conferir a versão** do plugin da câmera nos servidores de jogo, com `sm plugins list`. A entrega em si deixou de ser manual em 2026-12-26 | A cada mudança em `plugins/`. Uma partida em andamento fica com o plugin antigo até o modo de partida ser carregado de novo | [Plugin stream camera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar) e [Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina) | A entrega **está automatizada desde 2026-12-26**, sem token nenhum: este repositório ganhou um pipeline pequeno (`deploy/azure-pipelines.yml`), que roda quando um `.smx` versionado muda na `main`, e o pipeline do repositório do servidor de jogo passou a escutá-lo, do mesmo jeito que já escutava as *releases* do site. Esse pipeline agora repete a conferência dos `.smx` contra os fontes, e o do servidor de jogo só começa quando ela passa, com os plugins do commit conferido; com a conferência ele ainda não rodou. Visto com uma execução manual do pipeline novo, quando ele não conferia nada, que disparou o do servidor de jogo sozinho; o disparo por um commit de verdade em `plugins/` ainda **não foi visto**. Cada entrega reinicia os servidores de jogo. A conferência da versão continua com uma pessoa |
| Trocar o contêiner que a atualização pulou por estar no ar | Quando uma imagem nova sai durante uma transmissão. A execução seguinte troca sozinha, em até meia hora, se não houver outra transmissão | [Atualizar a imagem](#atualizar-a-imagem) e [Deploy por pipeline](06-deploy-por-pipeline.md#operar-no-dia-a-dia) | Em parte: a automação da máquina poderia tentar de novo logo depois de a transmissão acabar, em vez de esperar a meia hora |
| Trazer de volta uma imagem preta, com `retry` no console do jogo | Só se o [Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) voltar: é uma saída de emergência, não uma rotina | [Caso 20](#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) | Não hoje: o programa não olha a imagem que captura, então não sabe que ela está preta |
| Recriar um contêiner que reinicia sem parar | Só com uma imagem anterior à noite de 2026-12-25 | [Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) | Já está: o script de início limpa o que a execução anterior deixou |
| Fazer um teste em produção com um jogador: pôr **Jogadores necessários para transmitir** em 1, entrar no servidor, carregar o modo de partida e, no fim, **devolver o campo ao vazio** | A cada teste em produção | [Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md#o-teste-em-produção-com-um-jogador) | Não: pede uma pessoa no servidor de jogo. Esquecer o campo em 1 faz toda partida de um jogador ir ao ar |
| Apagar do canal as transmissões de teste | Depois de cada teste: uma transmissão pública fica no canal como um vídeo público | [Canal do YouTube](03-canal-do-youtube.md#16-apagar-as-transmissões-de-teste) | Em parte: um teste com **Quem pode assistir** em privada não deixa um vídeo público, mas não serve para testar o vídeo na página do servidor, que não mostra uma transmissão privada. Apagar pela API não é algo que o programa faça |
| Marcar "permitir incorporação" numa transmissão que não toca dentro do site | Só se o [Caso 19](#caso-19-o-vídeo-não-tocava-dentro-do-site) voltar | [Caso 19](#caso-19-o-vídeo-não-tocava-dentro-do-site) | Já está: o programa pede a incorporação sozinho, até cinco vezes |
| Acertar o `.env` e o `servidor-N.settings.env` quando uma versão muda o que o programa espera deles | Raro: a atualização troca a imagem e o Compose, nunca esses arquivos | [Deploy por pipeline](06-deploy-por-pipeline.md#o-que-fica-na-máquina) | Não: os arquivos guardam o segredo da máquina, e nenhum workflow daqui chega a ela |
| Mudar a lista de addons e recriar o contêiner | Quando a lista muda | [Acrescentar ou tirar um addon](#acrescentar-ou-tirar-um-addon-da-transmissão) | Não vale a pena: é uma linha num arquivo |
| Ligar a máquina pelo botão | Todo dia em que se quer transmissão: desde 2026-12-27 ela desliga sozinha a partir da 00:00, quando nada está em uso. Também depois de desligá-la à mão ou de uma falta de luz. Dormindo, antes da 00:00, ela acorda sozinha pelo relógio | [Desligar e ligar a máquina](#desligar-e-ligar-a-máquina) | Ligar pela rede ou pelo relógio não funciona nesta máquina (testado em 2026-12-26) |
| Conferir que os contêineres voltam sozinhos depois de a máquina ser desligada e ligada | **Feito em 2026-12-25, às 23:29**, já com o script de início corrigido: a máquina foi reiniciada e, segundos depois, o contêiner estava de pé, sem reiniciar em laço, com a placa de vídeo dentro dele, a Steam aberta e o programa iniciado | [Desligar e ligar a máquina](#desligar-e-ligar-a-máquina) e [Caso 21](#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) | Não: é um teste, e pede alguém para reiniciar a máquina |

**Uma vez, na montagem, e de novo só se algo se perder** (são manuais por natureza):

| O que se faz à mão | Por que não tem como ser automático | Onde está explicado |
|---|---|---|
| O login da Steam dentro do contêiner, com **Remember me** | A Steam pede a senha e o código do Steam Guard a uma pessoa. A sessão fica no volume; se ela cair, o login é refeito | [Primeira configuração](02-primeira-configuracao.md#7-login-na-steam) e [A Steam pede login de novo](#a-steam-pede-login-de-novo) |
| O perfil da conta de transmissão na Steam: nome, imagem e o texto que diz o que ela é | É uma tela da Steam, com a conta aberta por uma pessoa | [Primeira configuração](02-primeira-configuracao.md#12-preencher-o-perfil-da-conta-na-steam) |
| Desligar os avisos da Steam, que aparecem por cima do jogo | É uma tela da Steam, dentro do contêiner | [`README.pt.md`](../../README.pt.md#5-desligar-os-avisos-da-steam) |
| As chaves do YouTube digitadas no site | São segredos do dono do canal, e a autorização do canal é dada por uma pessoa, no navegador | [Canal do YouTube](03-canal-do-youtube.md#11-onde-cada-valor-vai-no-site) |
| A transmissão ao vivo e os recursos avançados ativados no canal | O YouTube pede a verificação do dono do canal | [Canal do YouTube](03-canal-do-youtube.md#5b-os-recursos-avançados-para-o-vídeo-tocar-no-site) |
| A conta de transmissão, a aba Transmissão e a chave de transmissão, no site | São decisões de um administrador do site | [Primeira configuração](02-primeira-configuracao.md#2-no-site-a-conta-a-aba-transmissão-e-a-chave-de-transmissão) e [Trocar a chave de transmissão](#trocar-a-chave-de-transmissão) |
| As três linhas de plugin na lista de cada modo de partida transmitido | Só numa instalação fora dos servidores da comunidade, que já as trazem | [Primeira configuração](02-primeira-configuracao.md#3-os-plugins-no-servidor-de-jogo) |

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
   <details><summary>Resposta</summary>Não. O programa espera o jogo terminar de carregar o mapa antes de criar a transmissão: ele pergunta <code>status</code> e <code>getpos</code>, e só segue quando há <code>hostname:</code> e uma posição diferente de zero. No teste de 2026-12-24 isso levou 33 s. Desde a noite de 2026-12-25 ele espera também o jogo desenhar a partida (a conta <code>active</code> na lista e a posição diferente da primeira que viu, ou 1 minuto): nas duas partidas novas conferidas nessa noite, a transmissão foi criada 1 min 51 s e 1 min 36 s depois de o jogo ser aberto. Vira problema se passar de 3 minutos sem o jogo ficar dentro do mapa (<code>StartTimeout</code>).</details>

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

13. A transmissão de uma partida nova saía preta. Por que três correções no programa não seguraram, e qual segurou?
   <details><summary>Resposta</summary>A causa eram os dois <code>mat_setvideomode</code> dos comandos de abertura chegando nos cerca de 15 s em que o jogo, mandado entrar de novo pelo sistema de casters, já aparece como <code>active</code> na lista de jogadores e ainda não desenha a partida. A primeira correção (pull request #16) passou a ler a linha da conta no <code>status</code>, mas o jogo fica <code>active</code> antes de desenhar. A segunda (#17) esperava a posição mudar, mas o programa confere a cada 15 s e comparava com a posição zero da verificação anterior. A terceira (#18), que é a regra de hoje, só guarda a posição na primeira verificação e espera outra: acabou com a tela preta, e mostrou outra cara do mesmo problema, o jogo parado 3 minutos na tela de carregamento. A que segurou foi no servidor de jogo: o plugin da câmera <code>1.5.2</code> (#19) só registra a conta como caster 10 s depois de o jogo dela dizer que está ativo. A prova em produção foram duas partidas novas seguidas, com um jogador.</details>

14. Você rodou <code>docker compose stop servidor-1</code> e depois <code>docker compose up -d servidor-1</code>, e o contêiner ficou em <code>Restarting</code>. O que aconteceu, e o que você faz?
   <details><summary>Resposta</summary>Parar e iniciar não é recriar: o mesmo contêiner volta com os arquivos que a execução anterior deixou no <code>/tmp</code>. Com uma imagem anterior à noite de 2026-12-25, o servidor de som encontra o arquivo de processo antigo e não sobe (<code>E: [pulseaudio] main.c: Daemon startup failed.</code>), o script de início termina, e a política de reinício o inicia de novo, sem fim. A saída é recriar: <code>docker compose up -d --force-recreate servidor-1</code>, fora de partida, e depois atualizar a imagem. Com a imagem dessa noite o script apaga esses restos; isso foi visto duas vezes com <code>stop</code> e <code>up -d</code> e, às 23:29 dessa noite, com um reinício da máquina.</details>

15. Uma mudança no plugin da câmera entrou na <code>main</code>. O que falta para ela valer numa partida?
   <details><summary>Resposta</summary>Três coisas, todas fora deste repositório. O pipeline do repositório do servidor de jogo precisa rodar (num push lá, numa release do site ou à mão): é ele que instala o plugin nos servidores. O modo de partida precisa ser carregado de novo: uma partida em andamento fica com o plugin antigo. E alguém confere a versão, com <code>sm plugins list</code> no console do servidor de jogo. O <code>Build and publish</code> daqui nem roda para uma mudança só em <code>plugins/</code>.</details>
