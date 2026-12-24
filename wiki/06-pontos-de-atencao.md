# Pontos de atenção

[← Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md) · [Início](README.md) · Próximo: [Plano de estudo →](07-plano-de-estudo.md)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** o que o projeto custa em segurança, o que ele ainda não provou, de quem ele depende e o que pode dar errado sem ninguém ser avisado — dito sem enfeite, para você decidir com os olhos abertos.

Esta página não lista defeitos a corrigir amanhã. Ela lista **limites**: escolhas com preço, partes que ninguém viu funcionar e dependências que podem mudar sem aviso. Cada item diz de onde vem a afirmação: do teste, da leitura do código ou do que **não foi testado**. Nada aqui foi alterado no código.

## Resumo

| # | Tema | Tipo | Impacto |
|---|---|---|---|
| 1 | O isolamento do contêiner foi afrouxado | Segurança (escolha consciente) | **Alto** se algo dentro do contêiner for explorado |
| 2 | A conta Steam mora no volume | Segurança | Médio: quem lê o volume usa a conta |
| 3 | Os segredos ficam no `.env`, e todos os processos os herdam | Segurança | **Alto** para o canal do YouTube |
| 4 | O que ainda tira a conta do servidor | Limite por desenho | Médio: a live fica sem imagem do jogo |
| 5 | O que não foi testado | Lacuna de teste | **Alto**: inclui o YouTube inteiro |
| 6 | Dependências frágeis: Steam, runtime, driver | Manutenção | **Alto**, e sem data marcada |
| 7 | A API do YouTube: limites e repetição de erro | Operação | Médio a alto (cota) |
| 8 | A detecção depende inteira do site | Ponto único de decisão | Médio |
| 9 | A fila não tem limite de tamanho | Robustez | Médio: pode encher o disco |
| 10 | Tudo o que aparece na tela vai ao ar | Comportamento | Baixo a médio |
| 11 | Parar o contêiner corta o último minuto | Comportamento | Baixo |
| 12 | O atraso protege do público, não de quem acessa a máquina | Limite do requisito | Médio |
| 13 | A conta logada pode não ser a cadastrada | Operação, silencioso | Médio |
| 14 | Não há alerta: só logs | Operação | Médio |
| 15 | Uma falha no meio da criação da live deixa uma live órfã | Robustez (lido do código) | Baixo |

---

### 1. O isolamento do contêiner foi afrouxado

- **Onde:** [`deploy/docker-compose.yml`](../deploy/docker-compose.yml).

```yaml
  security_opt:
    - seccomp:unconfined
    - apparmor:unconfined
    - systempaths=unconfined
```

- **Por quê:** a Steam nova roda dentro de um contêiner próprio (pressure-vessel/bubblewrap) e precisa criar *user namespaces*. O Ubuntu 24.04 restringe isso (`kernel.apparmor_restrict_unprivileged_userns=1`) e o perfil padrão do Docker bloqueia `mount`. Sem as três linhas, a Steam para em "Steam now requires user namespaces to be enabled". Com elas, o executável `/usr/games/steam` cai no perfil AppArmor `steam` que o próprio Ubuntu traz, e nada precisa mudar na máquina.
- **O que cada linha tira:**

| Opção | Trava removida | Na prática |
|---|---|---|
| `seccomp:unconfined` | O filtro de chamadas de sistema do Docker | Os processos do contêiner podem pedir ao núcleo qualquer chamada, inclusive as que o Docker normalmente nega |
| `apparmor:unconfined` | O perfil AppArmor padrão do Docker | Os limites de arquivos e montagens desse perfil deixam de valer para o contêiner |
| `systempaths=unconfined` | O mascaramento de partes de `/proc` e `/sys` | Caminhos do sistema que o Docker esconde ou deixa só para leitura ficam à vista |

- **O que continua de pé:** o contêiner **não** é `privileged`; não ganhou capacidades extras; os processos rodam como o usuário `stream`, não como root (`USER stream` no [`Dockerfile`](../Dockerfile)); a única porta publicada é a da tela remota, em `127.0.0.1`.
- **Realidade:** o contêiner executa código que não é do projeto: o cliente da Steam, que se atualiza sozinho, e o jogo, conectado a um servidor. Se um deles for explorado, há menos barreiras entre o invasor e a máquina do que num contêiner comum. Some a isso que `runtime: nvidia` entrega a placa de vídeo ao contêiner e que o usuário do sistema está no grupo `docker`, que na prática equivale a root na máquina.
- **O que fazer:** tratar a máquina inteira como dentro do raio de dano. O que mais estiver nela (outros serviços, outros dados) herda esse risco. Nenhuma análise de segurança foi feita além desta leitura.

> 💡 **Analogia.** Um contêiner comum é um apartamento com porta, grade e alarme. Este ficou só com a porta: ainda é um apartamento separado, mas quem arromba a porta não encontra mais nada no caminho. **Onde a analogia deixa de valer:** num prédio, tirar a grade de um apartamento não afeta os vizinhos. Aqui, o "prédio" é a máquina, e um invasor que saia do contêiner alcança tudo o que ela guarda.

### 2. A conta Steam mora no volume

- **Onde:** o volume `/home/stream` de cada contêiner (`servidor-1-home`, `servidor-2-home`).
- **Realidade:** o login é feito uma vez por uma pessoa, pela tela remota, com senha e Steam Guard digitados por ela. A sessão ("Remember me") fica gravada no volume. A senha não fica em nenhum arquivo do projeto, mas **quem consegue ler o volume consegue usar a conta**: root, o grupo `docker`, uma cópia de segurança.
- **O que limita o estrago:** a conta é **só de transmissão**. Se for perdida, perde-se uma conta com um jogo.
- **Não testado:** o que acontece quando a sessão da Steam expira ou a Steam pede o login de novo. Pelo código, se o jogo não conseguir entrar no servidor, o programa o reabre a cada 3 minutos (`StartTimeout`), com o aviso `The game did not join the server in time and will be started again.`, e alguém teria de voltar à tela remota.
- **Também:** a imagem responde sozinha à pergunta de licença do instalador da Steam. Usar a imagem é aceitar o Acordo de Assinatura do Steam.
- **Cuidado prático:** `docker compose down -v` apaga o volume: o login e os gigabytes do jogo.

### 3. Os segredos ficam no `.env`, e todos os processos os herdam

- **Onde:** `deploy/servidor-N.env` (fora do git: `deploy/*.env` está no `.gitignore`). Contém `ClientId`, `ClientSecret` e `RefreshToken` do YouTube e, durante a configuração, `VNC_PASSWORD`.
- **Quem enxerga:**

| Quem | Como |
|---|---|
| Quem lê o arquivo na máquina | Direto |
| Quem está no grupo `docker` | As variáveis de ambiente de um contêiner aparecem no `docker inspect` |
| **Todo processo dentro do contêiner** | O [`entrypoint.sh`](../deploy/docker/entrypoint.sh) inicia a Steam, e o programa inicia o jogo; os dois herdam o ambiente, com o refresh token dentro |

- **Realidade:** o refresh token tem o escopo `https://www.googleapis.com/auth/youtube`, que dá para **gerenciar o canal**, não só criar lives. Ele está no ambiente de dois programas que não são do projeto (a Steam e o jogo), num contêiner com o isolamento afrouxado (item 1). Lido do código; nenhuma exploração foi tentada.
- **A tela remota:** só existe com `VNC_PASSWORD` definida; a senha do VNC tem no máximo 8 caracteres; a conexão não é criptografada (por isso o túnel SSH); a porta só responde em `127.0.0.1`. Enquanto está ligada, quem chega nela **vê a partida em tempo real** e controla a Steam logada.
- **O que fazer:** remover `VNC_PASSWORD` assim que o login terminar e recriar o contêiner; usar um projeto do Google Cloud e um cliente OAuth só para isto; se houver suspeita, revogar o acesso na conta Google.
- **Na documentação:** nomes de usuário, IPs, senhas e tokens reais nunca aparecem. No lugar deles há `<...>`.

### 4. O que ainda tira a conta do servidor

- **Onde:** `l4d2_broadcast_accounts` 1.1.0 (repositório do site), função `Protect`.
- **O que foi feito:** a conta recebe uma entrada de admin chamada "Broadcast account", **sem nenhuma permissão** e com **imunidade 101** (o site dá no máximo 100). Com `sm_immunity_mode 1`, `sm_kick`, `sm_ban`, `sm_votekick` e `sm_voteban` recusam o alvo. O `sm_kickspecs` do `caster_system` pula admins e casters. Um *listener* bloqueia `callvote Kick <userid>` contra a conta.
- **O que foi testado** (servidor local, conta real): `sm_who` mostra "Broadcast account / none"; um admin com permissão de expulsar e banir e imunidade 50 recebeu "You cannot target this player" no `sm_kick` e no `sm_ban`; depois de um `sm_kickspecs`, a conta continuou no servidor.
- **O que ainda consegue:**

| Quem ou o quê | Por quê |
|---|---|
| Um **admin root** | Por desenho do SourceMod, root não é barrado por imunidade |
| O **console do servidor** (ou quem tem acesso remoto a ele) | Também por desenho |
| Um admin com imunidade **101 ou mais**, cadastrado fora do site | A regra compara os números |
| Um servidor com `sm_immunity_mode` diferente de `1` | A recusa depende desse modo |
| A **votação nativa de expulsão** | O bloqueio do `callvote Kick` foi carregado, mas **não foi observado em jogo**: nesses servidores a votação já é desligada por `sv_vote_issue_kick_allowed 0` |
| Um **plugin que expulsa por conta própria** | A imunidade só vale para comandos que escolhem um alvo. Na auditoria, o único que atingia a conta era a conferência de cvars do `confoglcompmod`, já ajustada. Um plugin novo pode trazer outro |
| Um **modo de partida sem o plugin na lista** | Ao carregar, o modo descarrega o `l4d2_broadcast_accounts`: somem a native e a imunidade |

- **Se acontecer:** o programa nota em até 15 s, espera mais uma conferência e manda `connect` de novo; repete a cada 90 s. Se a conta foi **banida**, ele tenta enquanto a partida durar, e a live mostra o que estiver na tela do jogo.

### 5. O que não foi testado

| O quê | O que existe | O que pode surpreender |
|---|---|---|
| **A API do YouTube contra o serviço real** | O código e 6 testes unitários das requisições, com respostas inventadas | Qualquer detalhe do contrato: campos, permissões, o início e o fim automáticos da live, o tempo que o YouTube leva para pôr no ar |
| **Duas lives ao mesmo tempo** no mesmo canal | Dois serviços no Compose, uma chave por contêiner | Limites do canal; a placa de vídeo desenhando e codificando dois jogos de uma vez |
| **Uso por muitas horas** | O teste real durou minutos | Vazamento de memória, disco, o cliente da Steam se atualizando no meio, a sessão da Steam expirando |
| **Wake on LAN** | Só a ideia de ligar a máquina quando houver jogo | Tudo |
| **Addons da transmissão** depois do registro como caster | O plugin registra a conta e a reconecta uma vez | Os addons podem não carregar |
| **`callvote Kick`** contra a conta | O *listener* está carregado | Ver o item 4 |
| **Uma partida real**, com 8 jogadores, do começo ao fim | O teste real teve um jogador humano e tempos encurtados | Trocas de mapa, pausas, a câmera com dois times cheios, 5 minutos de `StopAfter` |
| **A fila sob falha de envio** na máquina real | Testes unitários da fila; o envio foi testado no caminho feliz | Ver o item 9 |

Regra para ler o resto da wiki: o que não está nesta tabela nem em [O que foi testado](05-testes/01-o-que-foi-testado.md) como "testado" deve ser lido como "o código diz que faz".

### 6. Dependências frágeis: Steam, runtime, driver

O projeto se apoia em coisas que mudam sem avisar. Várias delas **já deram trabalho** durante a construção.

| Dependência | Onde o projeto se prende a ela | O que já aconteceu ou pode acontecer | Sinal |
|---|---|---|---|
| **O cliente da Steam** (atualiza-se sozinho) | `steam -silent` no `entrypoint.sh` | O cliente novo já trouxe dois problemas: exige *user namespaces* e morre sob VirtualGL (tela preta). Uma atualização futura pode trazer o terceiro | Tela remota preta ou a Steam fechada; o jogo não conecta |
| **O perfil AppArmor `steam` do Ubuntu** | Implícito: é ele que libera `userns` para `/usr/games/steam` | Se o Ubuntu mudar ou remover o perfil, a mensagem dos *user namespaces* volta | "Steam now requires user namespaces to be enabled" |
| **O local do Steam Linux Runtime 1.0** | Caminho fixo em [`game.sh`](../deploy/docker/game.sh): `steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh` | O `run.sh` de `ubuntu12_32/steam-runtime` já tinha virado um arquivo sem função. Este pode mudar também | `The Steam Linux Runtime 1.0 is not installed in ...` no `game.log` |
| **A pasta da Steam** | `~/.steam/debian-installation` em `game.sh` (trocável por `STEAM_ROOT`) | Depende do instalador da Steam do Ubuntu | `The game is not installed in ...` |
| **Nomes do jogo** | `hl2_linux` (nome do processo), `hostname:` (texto do `status`), `-netconport` | Se algum mudar, o programa acha que o jogo não abriu ou nunca conectou | Reaberturas a cada 3 min |
| **A versão do jogo** | Nenhum controle: o jogo é aberto direto, sem pedir à Steam | Como o jogo se atualiza quando a Valve publica uma versão nova: **não testado**. Cliente e servidor em versões diferentes não se conectam | O jogo abre e não entra no servidor |
| **O driver NVIDIA da máquina** | `mode = "legacy"` no NVIDIA Container Toolkit; bibliotecas de 32 bits do driver instaladas na máquina | Atualizar o driver sem as bibliotecas de 32 bits faz o jogo desenhar por software (processador a cerca de 270%, placa a 0%) | `nvidia-smi` sem o jogo na lista; vídeo travando |
| **A imagem `latest`** | `image: ghcr.io/altair-sossai/l4d2-match-stream:latest` no Compose | Um `docker compose pull` traz o que estiver na `main` naquele dia | Comportamento novo depois de recriar o contêiner |
| **O formato da resposta do site** | `ServerLive`, `ServerSummary`, `LivePlayer` | Um campo renomeado vira "sem jogadores" ou erro de leitura | `The answer of the site could not be read: ...` |
| **Os plugins ajustados do ZoneMod** | `confoglcompmod`, `l4d2_fix_team_shuffle`, `spechud`, `l4d2_afk_to_spec` no `l4d2-zone-server` | Uma atualização vinda de fora pode desfazer o ajuste | A conta sendo movida ou expulsa |

O que está **preso de propósito**: o VirtualGL (3.1.5, baixado por versão no `Dockerfile`) e o compilador dos plugins (`spcomp64` 1.12.0.7260, conferido por soma de verificação na pipeline).

### 7. A API do YouTube: limites e repetição de erro

Tudo neste item é leitura do código e do que se aprendeu configurando o canal. Contra o serviço real: **não testado**.

- **Chamadas por partida.** No começo: uma troca do refresh token, uma listagem das chaves, a criação da chave (só na primeira vez), a criação da live e a ligação das duas. No fim: outra troca do token e o encerramento. São **3 ou 4 chamadas** à YouTube Data API no começo e **1** no fim. A API tem uma cota diária por projeto; quanto cada chamada pesa nela não foi levantado.
- **Repetição de erro.** Se a criação falha, o programa tenta de novo a cada 15 s **enquanto a partida durar** (ver [E se o YouTube recusa?](01-visao-geral/03-jornada-de-uma-transmissao.md#o-youtube-recusa-criar-a-transmissão)). Um erro permanente (cota esgotada, permissão negada) vira uma chamada falha a cada 15 s por horas.
- **O acesso expira em modo de teste.** Com a tela de consentimento OAuth em modo de teste, o refresh token vale 7 dias. Ela precisa estar "Em produção".
- **O canal.** A liberação das lives leva até 24 h; a verificação por telefone vale para o canal ativo no navegador; um nome de canal com `|` ou com domínio foi recusado.
- **Limite do canal.** Até 10 fluxos ativos ao mesmo tempo.
- **A live nasce pública.** O padrão de `Privacy` é `Public`. Para o primeiro teste real, vale `Stream__Broadcast__YouTube__Privacy=Private` ou `Unlisted`.
- **Início e fim automáticos.** A live é criada com `enableAutoStart` e `enableAutoStop`. Entre a criação e o primeiro vídeo passa pelo menos 1 minuto (o atraso), e o envio pode ser fechado e reaberto no meio (captura reiniciada). Como o YouTube trata esses dois casos: **não testado**.

### 8. A detecção depende inteira do site

- **Onde:** [`HubClient`](../src/L4D2MatchStream/Hub/HubClient.cs) e [`MatchDetector`](../src/L4D2MatchStream/Matches/MatchDetector.cs).
- **Realidade:** o programa só sabe que há partida pelo que o site responde. Uma resposta que falha conta como "sem jogadores".

| Situação | Efeito |
|---|---|
| Site fora por menos de `StopAfter` (5 min) | Nenhum |
| Site fora por mais de `StopAfter`, com a partida rolando | A live é encerrada. Quando o site volta, começa **outra** live |
| Site mostrando dados velhos | O programa acredita neles |
| Seis humanos no servidor fora de uma partida competitiva | Uma live começa: o programa não confere o modo de jogo |
| Uma partida com menos de `MinimumPlayers` humanos | Nunca é transmitida |

- **O que observar:** avisos `The site could not be reached` em sequência; duas lives para a mesma partida.

### 9. A fila não tem limite de tamanho

- **Onde:** [`DelayedPublisher`](../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) e a pasta `/var/lib/match-stream/buffer`.
- **Realidade:** se o envio cai, o programa tenta o mesmo segmento a cada 2 s, para sempre, enquanto a captura continua gravando. Em `Live` não há teto nem prazo. Com os valores padrão a fila cresce cerca de **46 MB por minuto**, perto de **2,8 GB por hora**. A pasta fica na camada gravável do contêiner, isto é, no disco onde o Docker guarda os dados.
- **O prazo só existe no fim:** em `Draining`, a sessão termina depois de `Delay` + 2 min, mesmo com a fila cheia. O que sobrou é apagado no começo da transmissão seguinte.
- **Lido do código;** não foi provocado na máquina real.
- **O que observar:** `The stream stopped taking data and will be opened again` repetido; o espaço em disco da máquina.

### 10. Tudo o que aparece na tela vai ao ar

- **Onde:** a entrada `x11grab` grava a tela `:0` inteira.
- **Realidade:** o `ffmpeg` não sabe o que é o jogo. Vai ao ar, um minuto depois, o que estiver na tela virtual:
  - os primeiros segundos, antes de `hidepanel info` e `gameui_hide` fazerem efeito;
  - telas de carregamento e o menu, enquanto o jogo tenta voltar ao servidor;
  - a tela vazia (ou uma janela da Steam, se houver uma aberta), quando o jogo fecha;
  - uma caixa de erro do jogo;
  - o chat e os nomes dos jogadores, como qualquer espectador os vê.
- **O que fazer:** não deixar janelas abertas na tela remota depois da configuração.

### 11. Parar o contêiner corta o último minuto

- **Onde:** `StreamDirector.StopAsync`.
- **Realidade:** ao ser parado, o programa para a captura, fecha o jogo, **cancela** o envio e encerra a live. O que estava na fila não é enviado.
- **Não testado:** se o tempo que o Docker dá para um contêiner parar basta para tudo isso. Fechar a captura e o jogo pode levar até 10 s cada um. Se o contêiner for morto antes, a live não é encerrada pelo programa.
- **O que fazer:** para manutenção, esperar o programa voltar a `Idle` (`The broadcast ended.` no log).

### 12. O atraso protege do público, não de quem acessa a máquina

- **O que é garantido:** nenhum segmento sai da máquina antes de `Delay` depois de ficar pronto.
- **O que não é:**
  - **A tela remota** mostra o jogo em tempo real (item 3).
  - **A pasta de buffer** tem o último minuto em arquivos que qualquer tocador abre.
  - **O relógio.** A conta `CompletedAt + delay <= now` usa o relógio do contêiner. Um salto do relógio para a frente libera segmentos mais cedo. Lido do código; não observado.
  - **Outros espectadores.** A conta de transmissão é um espectador entre outros. Quem entra no servidor como espectador vê ao vivo, com ou sem este projeto.
- O atraso que o público sente é **maior** que `Delay`: soma-se o processamento do YouTube, que não foi medido.

### 13. A conta logada pode não ser a cadastrada

- **Realidade:** o programa não sabe qual conta Steam usa: é a que está logada no volume. O site guarda o SteamID64 da conta de cada servidor. Se as duas não coincidem (as contas dos servidores 1 e 2 trocadas, por exemplo), **nada dá erro**: a live vai ao ar, mas os plugins tratam o espectador como um jogador qualquer. Sem câmera dirigida, sem imunidade, com fila.
- **O que observar:** a live parada num jogador só, ou na câmera livre; `sm_who` no servidor sem a linha "Broadcast account".

### 14. Não há alerta: só logs

- **Realidade:** quando algo falha, o programa escreve uma linha e segue. Ninguém é avisado. Uma live que não entrou só é notada por quem for olhar o canal.
- **O que existe:** `docker compose logs`, o `game.log`, a tela remota, `nvidia-smi` na máquina. A seção [O que observar em produção](#o-que-observar-em-produção) junta os sinais.
- `restart: unless-stopped` no Compose sobe o contêiner de novo se o programa morrer, mas uma partida em andamento recomeça do zero: jogo aberto de novo, live nova.

### 15. Uma falha no meio da criação da live deixa uma live órfã

- **Onde:** [`YouTubeBroadcastService.StartAsync`](../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs).
- **Realidade:** a live é criada e, em seguida, ligada à chave. Se a criação dá certo e a ligação falha, o erro sobe, o programa tenta tudo de novo em 15 s e cria **outra** live. A primeira fica no canal, sem vídeo.
- **Lido do código;** nunca observado, porque a API real nunca foi usada.

---

## Riscos vistos na leitura do código (não testados)

Estes pontos saíram da leitura linha a linha do programa, feita para escrever as páginas de [código](03-codigo/README.md). **Nenhum foi observado acontecendo**: são caminhos que o código permite e que os testes de hoje não cobrem. Estão aqui para virar correção ou teste, na ordem em que mais podem doer.

| # | Risco | Onde | O que acontece | Página que explica |
|---|---|---|---|---|
| A | Tempo limite do YouTube derruba o programa | `YouTubeBroadcastService`, `StreamWorker` | Uma chamada HTTP que estoura o tempo (100 s) vira `TaskCanceledException`, que não é tratada como erro de rede. O filtro do `StreamWorker` deixa passar e o host encerra. No contêiner o programa reinicia sozinho (`restart: unless-stopped`), mas a sessão é cortada | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md), [Inicialização](03-codigo/01-inicializacao-e-configuracao.md) |
| B | A tarefa do publicador não tem vigia | `DelayedPublisher` | Uma exceção que não seja cancelamento nem erro de escrita (por exemplo, um segmento apagado antes de ser lido) encerra a tarefa em silêncio. No fim da partida, a parada relança a exceção a cada passo e o diretor fica preso até o contêiner reiniciar | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| C | Entrar no ar não é atômico | `StreamDirector` | Se a ligação com a chave ou o início da captura falha depois de a transmissão ser criada, cada nova tentativa (a cada 15 s) cria outra transmissão no canal, que fica órfã | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |
| D | Jogo aberto mas sem conectar | `StreamDirector` | Com o processo vivo e fora do servidor, o programa só manda `connect` a cada `JoinTimeout`; não reabre o jogo | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |
| E | Parar o contêiner pode não encerrar a transmissão | `StreamDirector`, Compose | O desligamento limpo pode levar cerca de 30 s e o Docker mata o contêiner em 10 s por padrão; o Compose não define `stop_grace_period` | [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) |
| F | Configuração não é validada | `Program.cs`, classes de `Settings` | Endereço do site vazio só dá erro quando a partida começa; uma chave com o nome errado é ignorada; `Kind` `Rtmp` sem `RtmpUrl` vira tentativa sem fim | [Inicialização](03-codigo/01-inicializacao-e-configuracao.md) |
| G | Busca da chave de transmissão | `YouTubeBroadcastService` | Só a primeira página (50 chaves) é lida | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| H | Escrita no publicador sem tempo limite | `DelayedPublisher` | Uma conexão RTMP que trava sem fechar não é percebida | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| I | Chave de transmissão e token à vista dentro do contêiner | `DelayedPublisher`, `entrypoint.sh` | A chave vai como argumento do `ffmpeg` (aparece na lista de processos do contêiner), e a Steam e o jogo herdam as variáveis de ambiente do contêiner, entre elas o *refresh token* | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md), [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) |
| J | Os comandos pós-conexão saem um passo depois da captura | `StreamDirector` | Os primeiros segundos gravados podem ir ao ar com o painel de boas-vindas do servidor na frente | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |

> ⚠️ **Atenção.** O item A é o único que foi reproduzido, e fora do projeto: um programa à parte, com o mesmo filtro de exceções do `StreamWorker`, encerrou o host ao receber um `TaskCanceledException`. Os demais são leitura do código.


## O que o projeto garante, e o que não

| Garante | Não garante | Quem cobre a lacuna |
|---|---|---|
| Nenhum segmento é enviado antes de `Delay` depois de ficar pronto (regra testada; 63 s medidos) | Que ninguém veja a partida ao vivo por outro caminho: tela remota, pasta de buffer, espectador no servidor | Quem opera: desligar a tela remota; restringir o acesso à máquina |
| A live continua até o último segmento capturado sair (visto no teste) | Que o último minuto saia se o contêiner for parado ou o envio emperrar além do prazo | Quem opera: não parar o contêiner durante uma partida |
| A conta não é expulsa por `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` nem pelo `sm_kickspecs` (testado em servidor local) | Proteção contra root, contra o console do servidor e contra a votação nativa (não observada) | Os donos do servidor: quem tem root sabe o que a conta é; manter `sv_vote_issue_kick_allowed 0` |
| A conta não entra na fila, não conta como "esperando vaga", não é movida pelos plugins ajustados | Que um plugin novo ou atualizado a ignore também | Quem mantém os servidores: rever cada plugin novo que conta, move ou expulsa jogadores |
| O jogo é reaberto ou reconectado sozinho se cair; a captura é reiniciada se travar (testes unitários) | Que isso funcione igual na máquina real: só o caminho feliz foi visto lá | Um teste longo, ainda por fazer |
| Uma partida é detectada com histerese: nem falsos começos, nem cortes por oscilação (testes unitários) | Que seja uma partida competitiva; que o site esteja no ar | O site; a escolha de `MinimumPlayers` |
| A imagem não leva o jogo, conta, senha nem token | Que os segredos estejam protegidos **dentro** do contêiner em execução | Quem opera: `.env` com acesso restrito; credenciais só para este uso |
| O `.smx` versionado é o resultado do fonte (pipeline) | Que o servidor de jogo esteja com esse `.smx`, e com os plugins na lista do modo de partida | Quem instala no servidor |
| A criação e o encerramento da live seguem o que a API documenta (testes unitários das requisições) | **Que funcione contra o YouTube real** | O primeiro teste real, com `Privacy=Private` |
| A tela remota só liga com senha e só responde em `127.0.0.1` | Sigilo do tráfego do VNC; uma senha forte (máximo de 8 caracteres) | O túnel SSH; desligar depois do uso |

## O que observar em produção

| Sinal | Onde ver | O que provavelmente é |
|---|---|---|
| Nenhuma linha `A match started on...` com o servidor cheio | `docker compose logs servidor-1` | O site não responde, `ServerPublicId` errado, ou `MinimumPlayers` acima do que há no servidor (o valor `99` da fase de preparação ficou no `.env`?) |
| `The game did not join the server in time...` a cada 3 min | Log do programa | O jogo não abre ou não conecta: Steam deslogada, runtime ausente, versão do jogo, servidor cheio ou com senha. Ver o `game.log` |
| `The game is not on the server. Joining ... again.` repetido | Log do programa | A conta está sendo tirada do servidor (item 4) ou o jogo está caindo |
| `The capture was started.` várias vezes na mesma partida | Log do programa | A captura trava e é reiniciada; cada vez é um corte na live |
| `The stream stopped taking data...` repetido | Log do programa | O envio não chega ao destino: rede, chave errada, live encerrada do outro lado. A fila está crescendo (item 9) |
| `The broadcast step failed and will be tried again.` | Log do programa, com a exceção | Em geral o YouTube recusando (item 7); a mensagem traz o código e a resposta |
| Processador alto e placa de vídeo parada durante uma partida | `nvidia-smi` e `top` na máquina | O jogo está desenhando por software: `STREAM_GPU`, VirtualGL ou as bibliotecas de 32 bits do driver |
| Disco enchendo | `df -h` na máquina | A fila (item 9) ou logs |
| A live no ar, mas parada num jogador ou em câmera livre | O canal | O plugin da câmera não reconhece a conta: conta errada (item 13), plugin fora da lista do modo, ou conta não cadastrada no site |
| A live mostra painel, console ou menu | O canal | Os comandos de conexão não foram aceitos (`The console of the game did not take the commands`) ou o jogo saiu do servidor |
| Duas lives para a mesma partida | O canal | O site ficou fora mais de `StopAfter` (item 8), o contêiner reiniciou (item 14) ou a criação falhou no meio (item 15) |

O passo a passo para cada um está no [Runbook](04-operacao/04-runbook.md).

> 🧪 **Experimente.** Três perguntas desta página têm resposta em um teste unitário, sem máquina nenhuma. Na raiz do repositório:
>
> ```bash
> dotnet test --filter "Name=AMatchEndsWhenTheSiteStopsAnsweringForTooLong"       # item 8
> dotnet test --filter "Name=ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace" # item 9: o prazo só existe no fim
> dotnet test --filter "Name=StoppingClosesTheGameTheCaptureAndTheBroadcast"      # item 11
> ```
>
> Cada um deve terminar com `Passed: 1`. Abra o teste em [`tests/L4D2MatchStream.Tests`](../tests/L4D2MatchStream.Tests) e leia o que ele afirma: é a especificação do comportamento.

## ✅ Autoavaliação

1. Por que as três opções de `security_opt` existem, e o que continua protegendo a máquina?
   <details><summary>Resposta</summary>Porque a Steam nova precisa criar <i>user namespaces</i>, e o Ubuntu 24.04 mais o perfil padrão do Docker bloqueiam isso. Continuam valendo: o contêiner não é <code>privileged</code>, não tem capacidades extras, roda como o usuário <code>stream</code> e só publica uma porta, em <code>127.0.0.1</code>.</details>
2. Quem, além do programa, tem o refresh token do YouTube no ambiente?
   <details><summary>Resposta</summary>Todos os processos do contêiner que herdam o ambiente: a Steam (iniciada pelo <code>entrypoint.sh</code>) e o jogo (iniciado pelo programa). E quem está no grupo <code>docker</code> o vê pelo <code>docker inspect</code>.</details>
3. Um admin com imunidade 50 tenta <code>sm_kick</code> na conta. E um admin root?
   <details><summary>Resposta</summary>O primeiro recebe "You cannot target this player" (testado). O root consegue: por desenho do SourceMod, root não é barrado por imunidade. O console do servidor também consegue.</details>
4. O envio para o YouTube cai por uma hora no meio de uma partida. O que acontece com o disco?
   <details><summary>Resposta</summary>A captura continua e a fila cresce cerca de 46 MB por minuto, uns 2,8 GB na hora. Em <code>Live</code> não há limite nem prazo. (Lido do código; não provocado na máquina real.)</details>
5. Cite três coisas que podem aparecer na live e não são o jogo em andamento.
   <details><summary>Resposta</summary>O painel de boas-vindas ou o console nos primeiros segundos; telas de carregamento e menu durante uma reconexão; a tela vazia, uma janela da Steam ou uma caixa de erro se o jogo fechar.</details>
6. O que significa, nesta wiki, dizer que a integração com o YouTube "tem testes" mas "não foi testada"?
   <details><summary>Resposta</summary>Há 6 testes unitários que conferem as requisições que o programa monta, contra respostas inventadas. Nenhuma chamada foi feita ao serviço real. O contrato pode diferir em algum detalhe, e o comportamento do início e do fim automáticos nunca foi visto.</details>
7. A live está no ar, mas a câmera não troca de jogador. Qual é a primeira hipótese?
   <details><summary>Resposta</summary>O plugin da câmera não reconhece a conta: a conta logada no volume não é a cadastrada no site para aquele servidor, o <code>l4d2_broadcast_accounts</code> não está na lista de plugins do modo de partida, ou o campo "Conta de transmissão" está vazio.</details>

📚 [Docker: opções de segurança do `docker run`](https://docs.docker.com/engine/containers/run/#security-configuration) · [Docker: perfil seccomp padrão](https://docs.docker.com/engine/security/seccomp/) · [Ubuntu 24.04: restrição de user namespaces sem privilégio](https://ubuntu.com/blog/ubuntu-23-10-restricted-unprivileged-user-namespaces) · [SourceMod: imunidade de admins](https://wiki.alliedmods.net/Adding_Admins_(SourceMod)#Immunity) · [YouTube Data API: cotas](https://developers.google.com/youtube/v3/getting-started#quota)
