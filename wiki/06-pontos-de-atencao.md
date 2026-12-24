# Pontos de atenção

[← Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md) · [Início](README.md) · Próximo: [Plano de estudo →](07-plano-de-estudo.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o que o projeto custa em segurança, o que ele ainda não provou, de quem ele depende e o que pode dar errado sem ninguém ser avisado — dito sem enfeite, para você decidir com os olhos abertos.

Esta página não lista defeitos a corrigir amanhã. Ela lista **limites**: escolhas com preço, partes que ninguém viu funcionar e dependências que podem mudar sem aviso. Cada item diz de onde vem a afirmação: do teste, da leitura do código ou do que **não foi testado**.

Em 2026-12-24 vários pontos desta página viraram correção no código. Eles **não foram apagados**: cada um diz o que mudou e o que sobrou, para a história ficar inteira. Os que continuam abertos estão marcados como abertos.

## Resumo

| # | Tema | Tipo | Impacto |
|---|---|---|---|
| 1 | O isolamento do contêiner foi afrouxado | Segurança (escolha consciente) | **Alto** se algo dentro do contêiner for explorado |
| 2 | A conta Steam mora no volume | Segurança | Médio: quem lê o volume usa a conta |
| 3 | Os segredos ficam no `.env`; a Steam e o jogo não os herdam mais | Segurança (corrigido em parte) | Médio para o canal do YouTube |
| 4 | O que ainda tira a conta do servidor | Limite por desenho | Médio: a live fica sem imagem do jogo |
| 5 | O que não foi testado | Lacuna de teste | **Alto**: inclui tudo o que o programa faz no YouTube |
| 6 | Dependências frágeis: Steam, runtime, driver | Manutenção | **Alto**, e sem data marcada |
| 7 | A API do YouTube: limites e repetição de erro | Operação | Médio a alto (cota) |
| 8 | A detecção depende inteira do site | Ponto único de decisão | Médio |
| 9 | A fila não tem limite de tamanho | Robustez | Médio: pode encher o disco |
| 10 | Tudo o que aparece na tela vai ao ar | Comportamento | Baixo a médio |
| 11 | Parar o contêiner corta o último minuto | Comportamento (o prazo da parada foi corrigido) | Baixo |
| 12 | O atraso protege do público, não de quem acessa a máquina | Limite do requisito | Médio |
| 13 | A conta logada pode não ser a cadastrada | Operação, silencioso | Médio |
| 14 | Não há alerta: só logs | Operação | Médio |
| 15 | Uma falha na ligação com a chave deixa uma live órfã | Robustez (lido do código; corrigido em parte) | Baixo |
| 16 | O chat de voz dos dois times vai ao ar | Comportamento (decidido em 2026-12-24: fica ligado por enquanto) | Médio: é informação de jogo e é a voz das pessoas |
| 17 | Endurecimento do contêiner que ficou como recomendação | Segurança | Médio |
| 18 | A conta de transmissão conta como admin para o `l4d2_setscores` | Limite por desenho | Baixo a médio |
| 19 | O site não valida o endereço do servidor do lado dele | Segurança (defesa em uma camada só) | Baixo |
| 20 | O placar do título anda atrás do jogo, e o último mapa chega tarde | Limite do desenho | Baixo |
| 21 | O teste de contêiner não exercita o título com placar | Lacuna de teste | Baixo |
| 22 | Um runner próprio num repositório público, com deploy automático | Segurança (escolha consciente) | **Alto** se um pull request malicioso for aprovado sem leitura |
| 23 | O jogo aberto à mão caiu sem os comandos de depois da conexão | Observação de teste (causa não investigada) | Desconhecido: o programa sempre manda os comandos |
| 24 | O que ficou pendente no Google: a política de privacidade e o app não verificado | Operação | Baixo |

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

### 3. Os segredos ficam no `.env`; a Steam e o jogo não os herdam mais

- **Onde:** `deploy/servidor-N.env` (fora do git: `deploy/*.env` está no `.gitignore`). Contém `ClientId`, `ClientSecret` e `RefreshToken` do YouTube e, durante a configuração, `VNC_PASSWORD`.
- **Quem enxerga, hoje:**

| Quem | Como | Estado |
|---|---|---|
| Quem lê o arquivo na máquina | Direto | Aberto |
| Quem está no grupo `docker` | As variáveis de ambiente de um contêiner aparecem no `docker inspect` | Aberto |
| O programa | Recebe as variáveis: é ele quem precisa delas | Por desenho |
| A Steam e o jogo | Até 2026-12-23 herdavam o ambiente inteiro, com o refresh token e a senha da tela remota dentro | **Corrigido em 2026-12-24** |

- **O que mudou:** o [`entrypoint.sh`](../deploy/docker/entrypoint.sh) apaga o `VNC_PASSWORD` do ambiente depois de guardar a senha e inicia a Steam **sem** as variáveis `Stream__*`; o programa inicia o jogo sem elas. Conferido na máquina real: a Steam e o `hl2_linux` com 0 variáveis `Stream__*` e sem `VNC_PASSWORD`; o programa com as 9 dele ([segunda rodada](05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)).
- **O que sobrou:** o refresh token tem o escopo `https://www.googleapis.com/auth/youtube`, que dá para **gerenciar o canal**, não só criar lives. Ele continua no ambiente do programa, num contêiner com o isolamento afrouxado (item 1), onde também rodam a Steam e o jogo, com o mesmo usuário. Um processo do mesmo usuário pode, em princípio, ler o ambiente de outro (`/proc/<pid>/environ`): tirar a herança fecha o caminho fácil, não todos. Lido do código; nenhuma exploração foi tentada.
- **A chave de transmissão:** continua indo como argumento do `ffmpeg` do envio, e por isso aparece na lista de processos do contêiner. No **log** ela não aparece mais: o programa a troca por `<hidden>` (0 ocorrências da chave e 42 de `<hidden>` no teste com o destino inalcançável).
- **A tela remota:** só existe com `VNC_PASSWORD` definida; a senha do VNC tem no máximo 8 caracteres; a conexão não é criptografada (por isso o túnel SSH); a porta só responde em `127.0.0.1`. Enquanto está ligada, quem chega nela **vê a partida em tempo real** e controla a Steam logada.
- **O que fazer:** remover `VNC_PASSWORD` assim que o login terminar e recriar o contêiner; usar um projeto do Google Cloud e um cliente OAuth só para isto; se houver suspeita, revogar o acesso na conta Google.
- **Na documentação:** nomes de usuário, IPs, senhas e tokens reais nunca aparecem. No lugar deles há `<...>`.

### 4. O que ainda tira a conta do servidor

- **Onde:** `l4d2_broadcast_accounts` 1.2.0 (repositório do site), funções `Protect` e `Timer_Watch`.
- **O que foi feito:** a conta recebe uma entrada de admin chamada "Broadcast account", **sem nenhuma permissão** e com **imunidade 101** (o site dá no máximo 100). Com `sm_immunity_mode 1`, `sm_kick`, `sm_ban`, `sm_votekick` e `sm_voteban` recusam o alvo. O `sm_kickspecs` do `caster_system` pula admins e casters. Um *listener* bloqueia `callvote Kick <userid>` contra a conta.
- **O que foi testado** (servidor local, conta real): `sm_who` mostra "Broadcast account / none"; um admin com permissão de expulsar e banir e imunidade 50 recebeu "You cannot target this player" no `sm_kick` e no `sm_ban`; depois de um `sm_kickspecs`, a conta continuou no servidor. Em 2026-12-24, o mesmo valeu para `sm_votekick` e `sm_voteban` (admin com os direitos de kick, ban e votação e imunidade 50), e a votação de kick do próprio jogo não começou.
- **O que ainda consegue:**

| Quem ou o quê | Por quê |
|---|---|
| Um **admin root** | Por desenho do SourceMod, root não é barrado por imunidade |
| O **console do servidor** (ou quem tem acesso remoto a ele) | Também por desenho |
| Um admin com imunidade **101 ou mais**, cadastrado fora do site | A regra compara os números |
| Um servidor com `sm_immunity_mode` diferente de `1` | A recusa depende desse modo |
| A **votação nativa de expulsão**, num servidor que a deixe ligada | Em 2026-12-24 a votação contra a conta não começou, mas nesses servidores ela já é desligada por `sv_vote_issue_kick_allowed 0`, e o registro não diz qual das duas travas a segurou. O bloqueio do plugin, **sozinho**, continua sem ter sido observado |
| Um **plugin que expulsa por conta própria** | A imunidade só vale para comandos que escolhem um alvo. Na auditoria, o único que atingia a conta era a conferência de cvars do `confoglcompmod`, já ajustada. Um plugin novo pode trazer outro |
| Um **modo de partida sem o plugin na lista** | Ao carregar, o modo descarrega o `l4d2_broadcast_accounts`: somem a native, a imunidade, a volta aos espectadores e o limite de tempo sozinha |
| O **próprio plugin**, quando a conta fica sozinha (desde a 1.2.0) | De propósito: depois de `l4d2_broadcast_alone_timeout` segundos (600 por padrão, `0` nunca) sem nenhum outro humano no servidor, ele desconecta a conta com `The server has no players`, para o servidor esvaziar e hibernar. Testado num servidor local em 2026-12-24 |

- **A ConVar precisa ficar acima do tempo do programa.** O programa sai sozinho 5 minutos depois de a partida ficar com menos de 6 jogadores. Com `l4d2_broadcast_alone_timeout` abaixo disso, o plugin desconecta a conta e o programa a reconecta, até a partida ser dada como encerrada. Leitura do código; não observado.
- **A conta também não fica mais num time.** Desde a 1.2.0, se um comando (`sm_swapto`) ou outro plugin a move, ela volta para os espectadores no frame seguinte. Testado em 2026-12-24 num servidor local; não num servidor de produção nem numa partida real ([Plugin da conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120)).

- **Se acontecer:** o programa nota em até 15 s, espera mais uma conferência e manda `connect` de novo; repete a cada 90 s. Se a conta foi **banida**, ele tenta enquanto a partida durar, e a live mostra o que estiver na tela do jogo.

### 5. O que não foi testado

| O quê | O que existe | O que pode surpreender |
|---|---|---|
| **A API do YouTube contra o serviço real** | O código e 9 testes unitários das requisições, com respostas inventadas. Desde 2026-12-24, também as credenciais de verdade: o *refresh token* do canal foi obtido e conferido à mão. O programa ainda não fez nenhuma chamada | Qualquer detalhe do contrato: campos, permissões, o início e o fim automáticos da live, o tempo que o YouTube leva para pôr no ar |
| **A mudança de título e descrição no YouTube** | O texto e o momento foram vistos com um site de mentira e um servidor RTMP, onde a mudança é só uma linha no log | O YouTube pode recusar a atualização; a cota gasta numa noite longa |
| **As partidas lidas do site de verdade** | Testes unitários com JSON escrito à mão; um site de mentira na máquina real | O formato real; mais partidas do que cabem na primeira página (só ela é lida) |
| **O workflow de deploy** | O runner registrado e online; o script rodado à mão | O gatilho, a regra de branches do ambiente, o login no GHCR: só serão vistos na primeira execução, depois de o workflow chegar à `main`. O deploy não pede aprovação desde 2026-12-24 |
| **Duas lives ao mesmo tempo** no mesmo canal | Dois serviços no Compose, uma chave por contêiner | Limites do canal; a placa de vídeo desenhando e codificando dois jogos de uma vez |
| **Uso por muitas horas** | O teste real durou minutos | Vazamento de memória, disco, o cliente da Steam se atualizando no meio, a sessão da Steam expirando |
| **Wake on LAN** | Só a ideia de ligar a máquina quando houver jogo | Tudo |
| **Addons da transmissão** depois do registro como caster | O plugin registra a conta e a reconecta uma vez | Os addons podem não carregar |
| **`callvote Kick`** contra a conta, isolado | Em 2026-12-24 a votação não começou; o registro não separa o bloqueio do plugin da trava do servidor | Ver o item 4 |
| **Uma partida real**, com 8 jogadores, do começo ao fim | Os testes reais tiveram um jogador humano e tempos encurtados. Uma troca de mapa (`changelevel`) e uma virada de rodada (`sm_forcestart`) foram vistas em 2026-12-24 | Pausas, a câmera com dois times cheios, 5 minutos de `StopAfter`, uma campanha inteira |
| **O contêiner com substitutos, com o programa de hoje, do envio em diante** | Em 2026-12-24 rodou até o começo da captura; o envio e o fim da partida, neste nível, são de 2026-12-23 | Ver o item 21 |
| **`l4d2_broadcast_accounts` 1.2.0 em produção** | Sete testes num servidor local, com a conta real e um segundo cliente, em 2026-12-24 | Uma partida real; a ConVar abaixo dos 5 minutos do programa; qual camada recusa o `jointeam` da própria conta |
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
| **Nomes do jogo** | `hl2_linux` (nome do processo), `hostname:` (texto do `status`), `setpos` (texto do `getpos`), `-netconport` | Se algum mudar, o programa acha que o jogo não abriu, nunca conectou ou nunca terminou de carregar | Reaberturas a cada 3 min |
| **A versão do jogo** | Nenhum controle: o jogo é aberto direto, sem pedir à Steam | Como o jogo se atualiza quando a Valve publica uma versão nova: **não testado**. Cliente e servidor em versões diferentes não se conectam | O jogo abre e não entra no servidor |
| **O driver NVIDIA da máquina** | `mode = "legacy"` no NVIDIA Container Toolkit; bibliotecas de 32 bits do driver instaladas na máquina | Atualizar o driver sem as bibliotecas de 32 bits faz o jogo desenhar por software (processador a cerca de 270%, placa a 0%) | `nvidia-smi` sem o jogo na lista; vídeo travando |
| **A imagem `latest`** | `image: ghcr.io/altair-sossai/l4d2-match-stream:latest` no Compose | Um `docker compose pull` traz o que estiver na `main` naquele dia | Comportamento novo depois de recriar o contêiner |
| **O formato da resposta do site** | `ServerLive`, `ServerSummary`, `LivePlayer`, `LiveBroadcast` e, para o título e a descrição, `MatchPage`, `MatchSummary`, `MatchDetails` | Um campo renomeado vira "sem jogadores", atraso ignorado, título sem placar ou erro de leitura | `The answer of the site could not be read: ...` |
| **As imagens de base e as actions** | `ubuntu:24.04` e `mcr.microsoft.com/dotnet/sdk:11.0` no `Dockerfile`; `actions/checkout@v4` e as outras nos workflows | São presas por **tag**, e uma tag pode passar a apontar para outro conteúdo (item 17) | Uma construção que muda sem o repositório mudar |
| **Os plugins ajustados do ZoneMod** | `confoglcompmod`, `l4d2_fix_team_shuffle`, `spechud`, `l4d2_afk_to_spec` no `l4d2-zone-server` | Uma atualização vinda de fora pode desfazer o ajuste | A conta sendo movida ou expulsa |

O que está **preso de propósito**: o VirtualGL (3.1.5, baixado por versão no `Dockerfile` e, desde 2026-12-24, conferido pelo SHA-256 dos dois pacotes antes de instalar) e o compilador dos plugins (`spcomp64` 1.12.0.7260, conferido por soma de verificação na pipeline).

### 7. A API do YouTube: limites e repetição de erro

Tudo neste item é leitura do código e do que se aprendeu configurando o canal. Contra o serviço real: **não testado**.

- **Chamadas por partida.** No começo: uma troca do refresh token, uma listagem das chaves, a criação da chave (só na primeira vez), a criação da live e a ligação das duas. No fim: outra troca do token e o encerramento. São **3 ou 4 chamadas** à YouTube Data API no começo e **1** no fim. Desde 2026-12-24 há mais uma a cada mudança de título e descrição, com outra troca do token: no máximo uma a cada 30 s, e só quando o texto muda (o site publicou um resultado, ou a campanha no ar mudou).
- **A cota.** A API tem uma cota diária por projeto, de 10.000 unidades por padrão. Pela tabela oficial de custos, consultada em 2026-12-24, cada método de `liveBroadcasts` e de `liveStreams` usado aqui custa **1 unidade**. Uma partida gasta poucas unidades; a conta está em [RTMP, YouTube e OAuth](02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api). O consumo real **não foi medido**.
- **Repetição de erro.** Se a criação falha, o programa tenta de novo a cada 15 s **enquanto a partida durar** (ver [E se o YouTube recusa?](01-visao-geral/03-jornada-de-uma-transmissao.md#o-youtube-recusa-criar-a-transmissão)). Um erro permanente (cota esgotada, permissão negada) vira uma chamada falha a cada 15 s por horas. Um título longo demais ou com `<` e `>` era um desses erros permanentes: desde 2026-12-24 o título perde esses caracteres e é cortado em 100.
- **Resposta que demora.** Uma chamada que estourava o tempo limite derrubava o programa. Corrigido em 2026-12-24: vira uma falha comum, registrada e tentada de novo (risco A, abaixo).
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
| Site fora só para a leitura das partidas | A live segue com o título e a descrição que tinha |
| O site informa um atraso | O programa usa esse atraso, dentro de 1 a 15 min. Quem administra o servidor no site decide o atraso da transmissão |
| O site informa um endereço que não é `host:porta` | O servidor é tratado como sem endereço: nenhuma transmissão começa (item 19) |
| O site responde mais de 1 MB | Conta como site fora do ar |
| Site mostrando dados velhos | O programa acredita neles |
| Seis humanos no servidor fora de uma partida competitiva | Uma live começa: o programa não confere o modo de jogo |
| Uma partida com menos de `MinimumPlayers` humanos | Nunca é transmitida |

- **O que observar:** avisos `The site could not be reached` em sequência; duas lives para a mesma partida.

### 9. A fila não tem limite de tamanho

- **Onde:** [`DelayedPublisher`](../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) e a pasta `/var/lib/match-stream/buffer`.
- **Realidade:** se o envio cai, o programa tenta o mesmo segmento a cada 2 s, para sempre, enquanto a captura continua gravando. (Um segmento que falha por outro motivo, como um arquivo que não pôde ser lido, é deixado de fora desde 2026-12-24; a queda do destino continua sendo tentada sem fim, de propósito, para não perder vídeo.) Em `Live` não há teto nem prazo. Com os valores padrão a fila cresce cerca de **46 MB por minuto**, perto de **2,8 GB por hora**. A pasta fica na camada gravável do contêiner, isto é, no disco onde o Docker guarda os dados.
- **O prazo só existe no fim:** em `Draining`, a sessão termina depois de `Delay` + 2 min, mesmo com a fila cheia. O que sobrou é apagado no começo da transmissão seguinte.
- **Lido do código.** Em 2026-12-24 o destino foi derrubado por pouco tempo na máquina real (o envio reabriu em 2 s, sem perder segmento) e um teste rodou com o destino inalcançável; o crescimento da fila até encher o disco **não** foi provocado.
- **O que observar:** `The stream stopped taking data and will be opened again` repetido; o espaço em disco da máquina.

### 10. Tudo o que aparece na tela vai ao ar

- **Onde:** a entrada `x11grab` grava a tela `:0` inteira.
- **Realidade:** o `ffmpeg` não sabe o que é o jogo. Vai ao ar, um minuto depois, o que estiver na tela virtual:
  - ~~os primeiros segundos, antes de `hidepanel info` e `gameui_hide` fazerem efeito~~ (corrigido em 2026-12-24: os comandos vão antes de a captura começar, e a captura só começa com o mapa carregado; na segunda rodada o primeiro quadro já era do jogo);
  - telas de carregamento nas **trocas de mapa** durante a transmissão, e o menu, enquanto o jogo tenta voltar ao servidor;
  - a tela vazia (ou uma janela da Steam, se houver uma aberta), quando o jogo fecha;
  - uma caixa de erro do jogo;
  - o chat e os nomes dos jogadores, como qualquer espectador os vê;
  - **o som** inteiro do jogo, incluído o chat de voz (item 16).
- **O que fazer:** não deixar janelas abertas na tela remota depois da configuração.

### 11. Parar o contêiner corta o último minuto

- **Onde:** `StreamDirector.StopAsync`.
- **Realidade:** ao ser parado, o programa para a captura, fecha o jogo, **cancela** o envio e encerra a live. O que estava na fila não é enviado.
- **O prazo da parada (corrigido em 2026-12-24).** O Docker mata um contêiner 10 s depois de pedir que pare, e o programa pode precisar de mais para fechar a captura, o jogo e o envio e encerrar a live. O Compose passou a dar **45 s** (`stop_grace_period`), mais que os 30 s que o programa se dá. Medido com destino RTMP: um `docker compose stop` no meio da transmissão levou 3,7 s, com código de saída 0. Com o YouTube, onde encerrar a live são requisições pela internet, **não foi medido**.
- **O que não mudou:** o último minuto capturado continua sem ir ao ar. Isso é o desenho, não um defeito.
- **O que fazer:** para manutenção, esperar o programa voltar a `Idle` (`The broadcast ended.` no log). O [deploy por pipeline](04-operacao/06-deploy-por-pipeline.md) faz essa espera sozinho.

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

### 15. Uma falha na ligação com a chave deixa uma live órfã

- **Onde:** [`YouTubeBroadcastService.StartAsync`](../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs).
- **Realidade:** a live é criada e, em seguida, ligada à chave. Se a criação dá certo e a ligação falha, o erro sobe, o programa tenta tudo de novo em 15 s e cria **outra** live. A primeira fica no canal, sem vídeo.
- **O que foi corrigido em 2026-12-24:** o caso vizinho, em que a live era criada **e ligada** e depois a captura ou o envio falhavam ao iniciar. Ali, cada tentativa criava outra live; agora a tentativa seguinte reaproveita a que já existe, e uma partida que acaba nesse estado encerra a live em vez de deixá-la aberta.
- **O que continua aberto:** a falha entre a criação e a ligação, dentro do serviço do YouTube. O diretor não chega a receber a live, então não tem o que reaproveitar.
- **Lido do código;** nunca observado, porque o programa ainda não chamou a API real.

### 16. O chat de voz dos dois times vai ao ar

- **Onde:** a entrada de som da captura (`stream.monitor`) e o cliente do jogo, que entra como espectador.
- **Realidade:** a captura grava **todo** o som que o jogo toca. Um espectador ouve o chat de voz, e a conta de transmissão é um espectador: a voz dos dois times vai para a live. São dois problemas diferentes. Um é de jogo: o que um time combina por voz chega ao outro pela live, depois do atraso. O outro é das pessoas: a voz de cada jogador é publicada num canal, e nem todos sabem ou concordaram.
- **Decisão (2026-12-24):** o chat de voz **fica ligado por enquanto**. A alternativa era acrescentar `voice_enable 0` aos `ConnectedCommands`, o que desligaria o chat de voz no cliente da conta; o dono do projeto escolheu não fazer isso agora, e o código não mudou. Os dois efeitos descritos acima continuam valendo, e a decisão pode ser revista.
- **Se a decisão mudar:** quem quiser desligar já pode, sem mudar o código, acrescentando o comando à lista em `Stream__Game__ConnectedCommands__4` no `.env`. Decorre de como as listas são configuradas ([Inicialização e configuração](03-codigo/01-inicializacao-e-configuracao.md)); **não testado**.
- **Origem:** levantado na revisão de 2026-12-24. Esta wiki não tem uma medição registrada para este ponto.

### 17. Endurecimento do contêiner que ficou como recomendação

As correções de 2026-12-24 trataram do que tinha correção direta (itens 3, 11 e 19, e a tabela de riscos mais abaixo). Quatro pontos ficaram como **recomendação**, sem mudança no código:

| Ponto | Como está | O que se recomenda | Observação |
|---|---|---|---|
| Capacidades do contêiner | O Compose não tem `cap_drop`: o contêiner fica com as capacidades padrão do Docker | `cap_drop: [ALL]` e devolver só as necessárias | A Steam cria *user namespaces* e monta coisas; quais capacidades ela usa não foi levantado |
| A rede entre os servidores | `servidor-1` e `servidor-2` ficam na **mesma rede** do Compose e se alcançam pelo nome | Uma rede por serviço | Os dois não precisam se falar; se um for explorado, o outro está a um salto |
| `NVIDIA_DRIVER_CAPABILITIES=all` | A imagem pede todas as capacidades do driver | Só as usadas: desenho e codificação de vídeo | Qual é o conjunto mínimo com o modo `legacy` e as bibliotecas de 32 bits não foi testado |
| Imagens de base e actions presas por **tag** | `ubuntu:24.04`, `dotnet/sdk:11.0`, `actions/checkout@v4`... | Prender pelo resumo (`@sha256:...`) ou pelo commit | Uma tag pode passar a apontar para outro conteúdo. Prender pelo resumo exige uma rotina para atualizar |

- **Leitura do código;** nada disto foi explorado.

### 18. A conta de transmissão conta como admin para o `l4d2_setscores`

- **Onde:** o plugin `l4d2_setscores`, do pacote de servidores (`l4d2-zone-server`), e a entrada de admin que o `l4d2_broadcast_accounts` dá à conta ([Plugin da conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md)).
- **Realidade:** para proteger a conta, ela ganha uma entrada de admin **sem nenhuma permissão** e com imunidade 101. Quase todo plugin pergunta "este admin tem a permissão X?", e a resposta é não. O `l4d2_setscores` pergunta outra coisa: "este cliente **é** um admin?". Para ele, a conta é. Com a configuração padrão (`setscore_force_admin_vote 0`), um admin muda o placar sem votação.
- **Na prática:** a conta é um programa, não digita no chat, e ninguém joga com ela. O risco é alguém com acesso à conta (ou ao console do jogo dela) usar o comando. É baixo, mas é uma permissão que ninguém quis dar.
- **O que fazer:** nada urgente. A correção seria no `l4d2_setscores` (conferir uma permissão, e não só a existência do admin) ou em `setscore_force_admin_vote 1`.
- **Lido do código** do plugin; não foi tentado em jogo.

### 19. O site não valida o endereço do servidor do lado dele

- **Onde:** [`ServerSummary.HasAddress`](../src/L4D2MatchStream/Hub/Models/ServerSummary.cs) e o cadastro do servidor no site.
- **O que era:** o endereço do servidor vem do site e ia, como chegava, para os argumentos do jogo e, numa reconexão, para uma linha escrita no console do jogo. No console, um ponto e vírgula ou uma quebra de linha começa **outro comando**: quem conseguisse mudar o endereço no site podia fazer a conta de transmissão executar comandos de console.
- **O que foi corrigido em 2026-12-24:** o programa só aceita um endereço que seja um nome de host ou IP e uma porta. Qualquer outro é tratado como servidor sem endereço ([Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta)).
- **O que continua aberto:** a conferência existe **só no programa**. O site aceita e devolve o endereço como foi cadastrado. Outro consumidor da mesma API não está protegido, e a defesa tem uma camada só. E um endereço **bem formado** mas de outro servidor continua sendo obedecido: quem administra o servidor no site decide para onde a conta vai (item 8).

### 20. O placar do título anda atrás do jogo, e o último mapa chega tarde

- **Onde:** [`BroadcastJournal`](../src/L4D2MatchStream/Broadcasts/BroadcastJournal.cs) e [`BroadcastWriter`](../src/L4D2MatchStream/Broadcasts/BroadcastWriter.cs).
- **Realidade:** o título e a descrição saem das **estatísticas** que o site publica, não do jogo ao vivo.

| Limite | Por quê |
|---|---|
| O placar não acompanha a rodada | Ele vem das estatísticas: só muda quando o site recebe o resultado de um mapa |
| O resultado de um mapa chega **tarde** ao site | O site só o recebe quando a rodada seguinte começa. No último mapa de uma partida, pode não haver "rodada seguinte" antes de a transmissão acabar |
| O título ainda espera o atraso | De propósito: ele não pode contar o resultado antes de o vídeo mostrá-lo |
| As partidas são lidas uma vez por minuto | `MatchesInterval` |
| Só a primeira página de partidas do servidor é lida | Lido do código |
| Dois jogos seguidos da **mesma** campanha | O título compara a campanha do jogo mais recente do site com a que está no ar; enquanto o jogo novo não tiver estatísticas, o placar do anterior pode aparecer. Lido do código |

- **O que o programa faz no fim:** ao encerrar, envia o que sabe sem esperar o atraso, e continua lendo as partidas enquanto a fila esvazia. Se o resultado do último mapa chegar ao site depois disso, a descrição da live fica sem ele.
- **Não testado contra o YouTube.** O texto e o momento foram vistos com um site de mentira; a chamada que muda o título no YouTube nunca rodou ([Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md)).

### 21. O teste de contêiner não exercita o título com placar

- **Onde:** a pasta `tests/container/hub` e [`tests/container/stand-in-game.py`](../tests/container/stand-in-game.py).
- **Realidade:** o site de mentira desse teste só tem o arquivo do servidor. Ele não serve as partidas: pela leitura do código, a leitura delas recebe `404`, e o título fica sem placar (`Dark Carnival | Container test`) e a descrição sem os jogos. O caminho "título com placar" só foi visto na máquina real, com outro site de mentira.
- **O que já foi acertado:** o jogo de mentira passou a responder também ao `getpos`, com uma posição fixa. Sem isso, o programa de 2026-12-24 o veria para sempre como "carregando". Em 2026-12-24 o teste foi rodado com o programa de hoje: a transmissão e a captura começaram 15 s depois de o "jogo" ser aberto.
- **O que essa execução não viu:** ela foi parada no começo da captura. O envio com atraso e o fim da partida, neste nível, são resultados de 2026-12-23. E, como o jogo de mentira responde a posição desde a primeira pergunta, a espera pelo carregamento do mapa não é exercitada aqui.
- **O que seria preciso:** arquivos no site de mentira para os caminhos de partidas.

### 22. Um runner próprio num repositório público, com deploy automático

- **Onde:** [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml) e o runner instalado na máquina de transmissão.
- **Realidade:** o deploy roda num runner do GitHub Actions instalado **na máquina**, com o usuário que usa o Docker. O repositório é público: qualquer pessoa pode abrir um pull request, e um pull request pode trazer um workflow que peça esse runner. Código de um desconhecido rodando ali alcança os `.env`, o Docker (e, por ele, a máquina) e a rede de casa.
- **O que segura:** a regra `Require approval for all external contributors` (nenhum workflow de fork roda sem aprovação); o fato de só o dono escrever na `main`; o ambiente `homelab`, que só aceita a `main`, no job de deploy; as permissões mínimas do workflow. E, acima de tudo, **não aprovar um pull request que não foi lido**.
- **O deploy é automático (escolha de 2026-12-24).** O ambiente `homelab` tinha um revisor obrigatório: cada deploy esperava uma aprovação. O dono do repositório escolheu tirá-lo. Desde então, **o que chega à `main` chega à máquina** sem um segundo olhar, assim que o build passa e a transmissão no ar termina. A decisão passou a morar no merge. Para voltar: Settings > Environments > `homelab` > Required reviewers.
- **O que não segura:** um clique de aprovação dado sem ler, num pull request de fora; um merge na `main` feito sem ler. O ambiente protege o job que o declara, não o runner.
- **A alternativa:** um repositório privado só para o deploy. Não foi implementada.
- **Detalhes:** [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md#o-risco-um-runner-seu-num-repositório-público).

### 23. O jogo aberto à mão caiu sem os comandos de depois da conexão

- **Onde:** os testes do `l4d2_broadcast_accounts` 1.2.0, em 2026-12-24, com o jogo aberto **à mão** dentro do contêiner, sem o programa.
- **O que foi observado:** em **3 de 3** execuções em que os comandos que o programa manda depois de conectar (`hidepanel info` e `gameui_hide`) **não** foram enviados, o jogo parou de responder de 65 a 95 s depois de entrar no servidor, e o servidor o derrubou por tempo esgotado (*timed out*). O `game.log` terminava com `malloc(): unaligned tcache chunk detected`. Nas **2** execuções em que os dois comandos foram enviados pela porta do console logo depois de entrar, o jogo ficou (150 s ou mais).
- **O que isso não é:** uma conclusão. Cinco execuções são pouco, e **a causa não foi investigada**. A mensagem do `malloc` indica memória corrompida dentro do processo do jogo; por que os dois comandos fariam diferença não se sabe.
- **Por que não apareceu antes:** o programa **sempre** manda esses comandos (`ConnectedCommands`, em [Cliente do jogo](03-codigo/03-cliente-do-jogo.md)), e o teste ponta a ponta feito pelo programa não mostrou a queda.
- **O que fazer:** em teste manual, mande os dois comandos pelo console logo depois de entrar. Se um dia o jogo cair do servidor pouco mais de um minuto depois de conectar, olhe o fim do `game.log` e confira se os comandos chegaram.

### 24. O que ficou pendente no Google: a política de privacidade e o app não verificado

- **Onde:** a configuração do Google Auth Platform, feita em 2026-12-24 ([Canal do YouTube](04-operacao/03-canal-do-youtube.md#8-a-tela-de-consentimento-no-google-auth-platform)).
- **A política de privacidade:** o link cadastrado aponta para o [`PRIVACY.md`](../PRIVACY.md) na branch `main`. O arquivo só chega lá no merge; até então o endereço não abre.
- **O app não verificado:** o console mostra "Seu aplicativo precisa ser verificado" (escopo confidencial e logotipo). Para o canal do próprio dono isso não é necessário: a tela "O Google não verificou este app" aparece uma vez, no consentimento. Um app não verificado serve até 100 contas; aqui é uma.
- **O acesso dado por engano:** a primeira autorização foi dada com a conta pessoal em vez do canal. O token foi refeito; o acesso da conta pessoal pode ser removido em Apps e serviços de terceiros, na conta Google. Se foi removido, a ficha do projeto não diz.
- **O arquivo JSON do cliente OAuth:** traz o segredo do cliente e fica fora de qualquer repositório. É mais um lugar onde o segredo mora, além do `.env` (item 3).

---

## Riscos vistos na leitura do código (não testados)

Estes pontos saíram da leitura linha a linha do programa, feita em 2026-12-23 para escrever as páginas de [código](03-codigo/README.md). Naquele dia, **nenhum tinha sido observado acontecendo**: eram caminhos que o código permitia e que os testes não cobriam. Estavam aqui para virar correção ou teste, na ordem em que mais podiam doer.

Em 2026-12-24, **quatro viraram correção**, um foi corrigido pela metade e um em parte; quatro continuam abertos. A coluna "Estado" diz qual é qual; a descrição de cada risco ficou como era, para se entender o que foi corrigido.

| # | Risco | Onde | O que acontecia (ou acontece) | Estado em 2026-12-24 | Página que explica |
|---|---|---|---|---|---|
| A | Tempo limite do YouTube derruba o programa | `YouTubeBroadcastService`, `StreamWorker` | Uma chamada HTTP que estoura o tempo (100 s) vira `TaskCanceledException`, que não é tratada como erro de rede. O filtro do `StreamWorker` deixava passar e o host encerrava. No contêiner o programa reiniciava sozinho (`restart: unless-stopped`), mas a sessão era cortada | ✅ **Corrigido.** O `StreamWorker` só deixa passar o cancelamento do próprio desligamento; o resto é registrado e tentado de novo. Uma live que demora a encerrar não segura a próxima. Há um teste para cada caso | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md), [Inicialização](03-codigo/01-inicializacao-e-configuracao.md#o-filtro-do-catch-uma-correção-de-2026-12-24) |
| B | A tarefa do publicador não tem vigia | `DelayedPublisher` | Uma exceção que não seja cancelamento nem erro de escrita (por exemplo, um segmento apagado antes de ser lido) encerrava a tarefa em silêncio. No fim da partida, a parada relançava a exceção a cada passo e o diretor ficava preso até o contêiner reiniciar | ✅ **Corrigido.** O publicador registra o erro (`A part of what was captured could not be sent and was left out.`), deixa aquele segmento de fora, espera e segue com o próximo. Há um teste | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| C | Entrar no ar não é atômico | `StreamDirector` | Se a ligação com a chave ou o início da captura falha depois de a transmissão ser criada, cada nova tentativa (a cada 15 s) cria outra transmissão no canal, que fica órfã | ⚠️ **Corrigido pela metade.** Captura ou envio que falham ao iniciar: a tentativa seguinte reaproveita a transmissão, e a partida que acaba nesse estado a encerra (dois testes). A falha **na ligação com a chave**, dentro do serviço do YouTube, continua criando outra transmissão (item 15) | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md#uma-transmissão-por-partida) |
| D | Jogo aberto mas sem conectar | `StreamDirector` | Com o processo vivo e fora do servidor, o programa só manda `connect` a cada `JoinTimeout`; não reabre o jogo | **Aberto.** O que mudou por perto: um jogo que está só **carregando** um mapa deixou de receber `connect` | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |
| E | Parar o contêiner pode não encerrar a transmissão | `StreamDirector`, Compose | O desligamento limpo pode levar cerca de 30 s e o Docker mata o contêiner em 10 s por padrão; o Compose não definia `stop_grace_period` | ✅ **Corrigido.** `stop_grace_period: 45s` no Compose. Medido com destino RTMP: 3,7 s, código de saída 0. Com o YouTube: não medido | [Imagem e scripts](03-codigo/08-imagem-e-scripts.md#o-prazo-da-parada) |
| F | Configuração não é validada | `Program.cs`, classes de `Settings` | Endereço do site vazio só dá erro quando a partida começa; uma chave com o nome errado é ignorada; `Kind` `Rtmp` sem `RtmpUrl` vira tentativa sem fim | **Aberto.** Dois valores passaram a ser ajustados em vez de aceitos como vêm: o atraso (sempre entre 1 e 15 min) e o título (sem `<` e `>`, até 100 caracteres) | [Inicialização](03-codigo/01-inicializacao-e-configuracao.md) |
| G | Busca da chave de transmissão | `YouTubeBroadcastService` | Só a primeira página (50 chaves) é lida | **Aberto** | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| H | Escrita no publicador sem tempo limite | `DelayedPublisher` | Uma conexão RTMP que trava sem fechar não é percebida | **Aberto** | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| I | Chave de transmissão e token à vista dentro do contêiner | `DelayedPublisher`, `entrypoint.sh` | A chave vai como argumento do `ffmpeg` (aparece na lista de processos do contêiner), e a Steam e o jogo herdavam as variáveis de ambiente do contêiner, entre elas o *refresh token* | ⚠️ **Corrigido em parte.** A Steam e o jogo não recebem mais as variáveis `Stream__*` nem o `VNC_PASSWORD` (medido: 0 variáveis), e a chave não aparece mais no log (medido: 0 ocorrências). A chave **continua** como argumento do `ffmpeg`, visível na lista de processos do contêiner | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md), [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) |
| J | Os comandos pós-conexão saem um passo depois da captura | `StreamDirector` | Os primeiros segundos gravados podiam ir ao ar com o painel de boas-vindas do servidor na frente | ✅ **Corrigido.** Os comandos são enviados antes de a transmissão ser criada e de a captura começar, e de novo a cada mapa carregado. Na segunda rodada, o primeiro quadro capturado já era do jogo | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |

Em resumo: **corrigidos** A, B, E e J; **pela metade ou em parte** C e I; **abertos** D, F, G e H.

Dois riscos que não estavam nesta lista também foram corrigidos em 2026-12-24, porque só apareceram depois:

| Risco | O que acontecia | Correção |
|---|---|---|
| A transmissão começava durante o carregamento do mapa | O programa tomava o `hostname:` do `status` por "pronto"; a live começava na tela de carregamento, e os comandos enviados ali podiam deixar a imagem preta pela partida inteira | O programa pergunta também `getpos` e só vai ao ar com uma posição ([Cliente do jogo](03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)) |
| O segmento em envio se perdia quando o destino caía | Fechar o `ffmpeg` que tinha acabado de falhar levantava outro erro, fora do trecho que trata a queda | Fechar um envio já quebrado não é mais um erro; o segmento é enviado de novo ([Atraso e publicação](03-codigo/05-atraso-e-publicacao.md)) |

> ⚠️ **Atenção.** Em 2026-12-23, o item A era o único que tinha sido reproduzido, e fora do projeto: um programa à parte, com o mesmo filtro de exceções do `StreamWorker`, encerrou o host ao receber um `TaskCanceledException`. Os demais eram leitura do código. As correções feitas no programa têm testes unitários; as de E, I e J foram vistas na máquina real. Nenhuma foi vista contra o YouTube.


## O que o projeto garante, e o que não

| Garante | Não garante | Quem cobre a lacuna |
|---|---|---|
| Nenhum segmento é enviado antes de `Delay` depois de ficar pronto (regra testada; 63 s medidos) | Que ninguém veja a partida ao vivo por outro caminho: tela remota, pasta de buffer, espectador no servidor | Quem opera: desligar a tela remota; restringir o acesso à máquina |
| A live continua até o último segmento capturado sair (visto no teste) | Que o último minuto saia se o contêiner for parado ou o envio emperrar além do prazo | Quem opera: não parar o contêiner durante uma partida. O deploy por pipeline espera sozinho |
| A live só começa com o mapa carregado (testes unitários; visto na máquina real) | Que uma tela de carregamento nunca apareça: numa troca de mapa durante a transmissão ela aparece | — |
| O atraso fica entre 1 e 15 minutos, venha do site ou da configuração (testes unitários; 90 s vistos na máquina real) | Que quem administra o servidor no site escolha um atraso sensato dentro desses limites | Quem administra o site |
| O título e a descrição não contam um resultado antes de o vídeo mostrá-lo (testes unitários; visto com um site de mentira) | Que o placar esteja em dia; **que o YouTube aceite a mudança** | O primeiro teste real |
| A conta não é expulsa por `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` nem pelo `sm_kickspecs` (testado em servidor local) | Proteção contra root, contra o console do servidor e contra a votação nativa num servidor que a deixe ligada | Os donos do servidor: quem tem root sabe o que a conta é; manter `sv_vote_issue_kick_allowed 0` |
| A conta não entra na fila, não conta como "esperando vaga", não é movida pelos plugins ajustados | Que um plugin novo ou atualizado a ignore também | Quem mantém os servidores: rever cada plugin novo que conta, move ou expulsa jogadores |
| O jogo é reaberto ou reconectado sozinho se cair; a captura é reiniciada se travar (testes unitários) | Que isso funcione igual na máquina real: só o caminho feliz foi visto lá | Um teste longo, ainda por fazer |
| Uma partida é detectada com histerese: nem falsos começos, nem cortes por oscilação (testes unitários) | Que seja uma partida competitiva; que o site esteja no ar | O site; a escolha de `MinimumPlayers` |
| A imagem não leva o jogo, conta, senha nem token | Que os segredos estejam protegidos **dentro** do contêiner em execução | Quem opera: `.env` com acesso restrito; credenciais só para este uso |
| A Steam e o jogo não recebem os segredos no ambiente, e a chave de transmissão não vai para o log (medido na máquina real) | Que nenhum processo do contêiner consiga chegar a eles por outro caminho; a chave continua na lista de processos | Idem |
| O endereço que vai para o jogo é sempre um `host:porta` (testes unitários) | Que seja o endereço **certo**: o site decide para onde a conta vai | Quem administra o site |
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
| Duas lives para a mesma partida | O canal | O site ficou fora mais de `StopAfter` (item 8), o contêiner reiniciou (item 14) ou a ligação com a chave falhou (item 15) |
| O título da live sem placar, ou com o placar atrasado | O canal; `The title of the broadcast became ...` no log | Normal até o site publicar um mapa e o atraso passar (item 20). Se nunca muda: `The site answered ... for api/v1/matches...` ou `The title and the description of the broadcast could not be changed` |
| `A part of what was captured could not be sent and was left out.` | Log do programa, com a exceção | Um segmento não pôde ser lido ou enviado por um erro que não é de rede. Uma vez, são 2 s a menos na live; repetido, é disco ou `ffmpeg` |
| Ouve-se a voz dos jogadores na live | O canal | O chat de voz chega ao espectador e é capturado (item 16) |
| Um pull request de um desconhecido pede para rodar workflows | O GitHub | A trava do item 22 funcionando. Ler antes de aprovar |
| O deploy fica horas em `... is on air. Waiting for the broadcast to end.` | A execução do workflow, no GitHub | Há mesmo uma transmissão, ou sobrou um jogo ou um `ffmpeg` preso no contêiner |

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
   <details><summary>Resposta</summary>Desde 2026-12-24, nenhum outro processo o recebe: a Steam e o jogo são iniciados sem as variáveis <code>Stream__*</code> (medido: 0 em cada um). Antes, os dois herdavam o ambiente inteiro. Fora do contêiner, quem está no grupo <code>docker</code> continua vendo as variáveis pelo <code>docker inspect</code>, e quem lê o <code>.env</code> as lê direto.</details>
3. Um admin com imunidade 50 tenta <code>sm_kick</code> na conta. E um admin root?
   <details><summary>Resposta</summary>O primeiro recebe "You cannot target this player" (testado). O root consegue: por desenho do SourceMod, root não é barrado por imunidade. O console do servidor também consegue.</details>
4. O envio para o YouTube cai por uma hora no meio de uma partida. O que acontece com o disco?
   <details><summary>Resposta</summary>A captura continua e a fila cresce cerca de 46 MB por minuto, uns 2,8 GB na hora. Em <code>Live</code> não há limite nem prazo. (Lido do código; não provocado na máquina real.)</details>
5. Cite três coisas que podem aparecer na live e não são o jogo em andamento.
   <details><summary>Resposta</summary>Telas de carregamento numa troca de mapa e o menu durante uma reconexão; a tela vazia, uma janela da Steam ou uma caixa de erro se o jogo fechar; e, no som, o chat de voz dos times. O painel de boas-vindas e o console nos primeiros segundos saíram da lista em 2026-12-24: os comandos vão antes de a captura começar.</details>
6. O que significa, nesta wiki, dizer que a integração com o YouTube "tem testes" mas "não foi testada"?
   <details><summary>Resposta</summary>Há 9 testes unitários que conferem as requisições que o programa monta, contra respostas inventadas. Nenhuma chamada foi feita ao serviço real. O contrato pode diferir em algum detalhe, e o comportamento do início e do fim automáticos nunca foi visto.</details>
7. A live está no ar, mas a câmera não troca de jogador. Qual é a primeira hipótese?
   <details><summary>Resposta</summary>O plugin da câmera não reconhece a conta: a conta logada no volume não é a cadastrada no site para aquele servidor, o <code>l4d2_broadcast_accounts</code> não está na lista de plugins do modo de partida, ou o campo "Conta de transmissão" está vazio.</details>
8. Dos dez riscos de A a J, quais continuam abertos?
   <details><summary>Resposta</summary>D (jogo aberto e sem conectar não é reaberto), F (a configuração não é validada), G (só a primeira página de chaves é lida) e H (escrita no envio sem tempo limite). C ficou pela metade: a falha na ligação com a chave ainda cria outra transmissão. I ficou em parte: a chave ainda aparece na lista de processos do contêiner.</details>
9. Por que um runner próprio num repositório público é um risco, e qual é a proteção que não pode falhar?
   <details><summary>Resposta</summary>Porque ele executa na sua máquina o que um workflow mandar, e um pull request de qualquer pessoa pode trazer um workflow. A regra de aprovação para colaboradores externos garante que nada roda sem um clique seu; a proteção que não pode falhar é ler o pull request antes desse clique.</details>

📚 [Docker: opções de segurança do `docker run`](https://docs.docker.com/engine/containers/run/#security-configuration) · [Docker: perfil seccomp padrão](https://docs.docker.com/engine/security/seccomp/) · [Ubuntu 24.04: restrição de user namespaces sem privilégio](https://ubuntu.com/blog/ubuntu-23-10-restricted-unprivileged-user-namespaces) · [SourceMod: imunidade de admins](https://wiki.alliedmods.net/Adding_Admins_(SourceMod)#Immunity) · [YouTube Data API: cotas](https://developers.google.com/youtube/v3/getting-started#quota)
