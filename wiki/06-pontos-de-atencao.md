# Pontos de atenção

[← Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md) · [Início](README.md) · Próximo: [Plano de estudo →](07-plano-de-estudo.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o que o projeto custa em segurança, o que ele ainda não provou, de quem ele depende e o que pode dar errado sem ninguém ser avisado — dito sem enfeite, para você decidir com os olhos abertos.

Esta página não lista defeitos a corrigir amanhã. Ela lista **limites**: escolhas com preço, partes que ninguém viu funcionar e dependências que podem mudar sem aviso. Cada item diz de onde vem a afirmação: do teste, da leitura do código ou do que **não foi testado**.

Em 2026-12-24 vários pontos desta página viraram correção no código. Eles **não foram apagados**: cada um diz o que mudou e o que sobrou, para a história ficar inteira. Os que continuam abertos estão marcados como abertos.

Em 2026-12-25 aconteceu a **primeira transmissão de verdade** no YouTube, e a máquina foi desligada e ligada pela primeira vez. Várias linhas de "não testado" desta página mudaram por causa disso. A live também mostrou **cinco defeitos**, que entraram como os itens 30 a 34. As correções deles (e a do defeito da noite de 2026-12-24) têm teste unitário ou teste em servidor local. Chegaram à `main` em 2026-12-25 (pull request #8), e a imagem nova foi levada à máquina no mesmo dia; o plugin da câmera 1.4.0 ainda não está nos servidores de jogo, que rodam o 1.3.0. Nenhuma **foi vista numa partida de verdade**.

> 📌 **A revisão de organização.** Mais tarde em 2026-12-24 o código passou por uma revisão de organização, que mexeu em alguns pontos desta página (itens 3, 7, 8, 17, 19, 22 e 25, e os riscos A, F e I). Ela foi **publicada na noite de 2026-12-24**: o pull request #6 deste repositório foi mesclado na `main`, a imagem foi reconstruída pelo **Build and publish** e levada à máquina pelo **Deploy to the homelab**. Até então ela estava só na branch `feature/organization-review`, e a imagem publicada e a máquina eram de antes dela. Onde esta página diz "a revisão de organização", é disso que fala. As redes novas do Compose e o `game.sh` novo foram usados na máquina pela primeira vez por esse deploy. A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. Conferido na máquina depois do deploy: o contêiner está na rede `l4d2-match-stream_servidor-1`, a rede antiga `l4d2-match-stream_default` foi removida, a rede da casa não responde de dentro dele (o roteador e outro computador deram tempo esgotado) e a internet responde. A primeira partida de verdade transmitida com o script novo e com as redes novas foi a live de 2026-12-25: a máquina rodava a imagem desse deploy.
>
> Depois dela veio uma **segunda revisão**, que mudou três coisas no código que hoje está na `main`: a regra do endereço `https` passou a olhar só o endereço, e a liberação para testes (`Stream:Hub:AllowHttp`) é lida pelo `Program.cs` ([a regra](03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)); o teste da regra trocou uma linha por `ftp://localhost`; e o serviço do YouTube ganhou um teste (`ARequestCancelledByTheProgramStaysACancellation`), o que levou os testes unitários de 139 para 140 (hoje são 142: dois vieram em 2026-12-25, com as correções da primeira live). Ela não achou nada que quebrasse em produção. Deixou os testes do diretor como estão: os que parecem repetir os de outra classe provam a ligação entre as peças, não a peça. E anotou um ponto que ficou como está, no item 8: o limite do tamanho do vídeo.

## O que falta para a primeira transmissão

> Estado em 2026-12-25. Esta é a **única** lista de pendências da wiki: as outras páginas apontam para cá. Quando um passo for feito, risque-o aqui.

> ✅ **A primeira transmissão aconteceu, na manhã de 2026-12-25.** O passo 6 está feito: o programa criou a transmissão no YouTube, ligou a chave de stream, entrou no ar, mudou o título e encerrou, com um jogador de verdade no servidor ([O que a produção mostrou em 2026-12-25](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)). O título desta seção ficou como era, porque outras páginas apontam para ele. O que está pendente agora são os passos 6b e 7.

**O que já está pronto.** O canal e a API do YouTube ([Canal do YouTube](04-operacao/03-canal-do-youtube.md)), com as lives do canal liberadas pelo YouTube às 22:00 de 2026-12-24; o site publicado (a versão em produção é a v0.10.95; a mudança chegou com a v0.10.92); os plugins publicados nos servidores de jogo; este repositório na `main`, com a imagem publicada e levada à máquina pelo pipeline; as três chaves do YouTube digitadas no site de produção e a chave de transmissão na máquina, pelo dono do projeto (passos 3a, 3b, 3c e 5). O site entrega o token: o pedido respondeu `200`.

**O que a produção já mostrou.** Na noite de 2026-12-24, entre 20:16 e 20:49, o programa rodou pela primeira vez contra uma partida de verdade: detectou a partida, abriu o jogo, entrou no servidor, e a conta ficou entre os espectadores. O YouTube recusou a criação da transmissão 31 vezes, porque as lives do canal ainda estavam bloqueadas, e **nenhuma transmissão foi criada** ([O que a produção mostrou](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). Na manhã de 2026-12-25, com as lives liberadas, a primeira transmissão foi ao ar e ficou gravada no canal, com 56 minutos. Ela mostrou cinco defeitos (itens 30 a 34).

**O que faltava** era o passo 6, a primeira transmissão de verdade, que o dono do projeto marcou para **2026-12-25** e que foi feita nesse dia. **O que falta agora** é publicar as correções que ela motivou (passo 6b) e, mais tarde, o segundo servidor (passo 7). A lista está na ordem em que precisou ser feita (os passos riscados já foram feitos):

| # | Passo | Onde | Quem | Por que nesta ordem |
|---|---|---|---|---|
| 1 | ~~Fazer o merge e publicar o **site** (a branch `feature/broadcast-accounts` do repositório `l4d2-playstats-hub`)~~ ✅ feito em 2026-12-24: a versão v0.10.92 está em produção, e `GET /api/broadcast/settings` do site de produção responde `401` sem chave (a rota existe). As migrações não pedem passo à parte: a produção usa SQLite e as aplica sozinha quando o site inicia. **Correção:** o workflow **Databases** do site **não** aplica migrações; é uma suíte de testes contra PostgreSQL, SQL Server e MySQL (passou na branch) | Repositório do site | Publicar em produção só com a palavra do **dono do projeto**; a execução pode ser do assistente | Sem as telas e as duas rotas novas (`GET /api/broadcast/settings` e `POST /api/broadcast/youtube-token`), o programa novo não recebe plano nenhum e nunca transmite |
| 2 | ~~Publicar no **servidor de jogo** os plugins dessa branch e da branch do `l4d2-zone-server`~~ ✅ feito em 2026-12-24: o pull request do `l4d2-zone-server` foi mesclado e o pipeline dele rodou com sucesso. Foram `l4d2_broadcast_accounts` 1.2.0 e os outros plugins do site (os da *release* do site), os plugins do ZoneMod/NeoMod que ignoram a conta e, novidade, um passo do pipeline que instala o `l4d2_stream_camera` e as traduções dele a partir da `main` deste repositório. Antes desse passo, nada instalava o plugin da câmera nos servidores de produção | Servidor de jogo | Com a palavra do dono do projeto | É o que mantém a conta entre os espectadores, fora da fila e a salvo de expulsão ([página 10](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md), [página 11](03-codigo/11-plugins-que-ignoram-a-conta.md)). Depende do passo 1: o plugin pergunta ao site qual é a conta. ⚠️ Uma mudança posterior no plugin da câmera só chega aos servidores quando esse pipeline roda de novo: um push na branch padrão do `l4d2-zone-server`, uma *release* do site ou uma execução manual |
| 3a | ~~No site de produção, em **Administração > Configurações > Transmissões**: digitar o *client ID*, o *client secret* e o *refresh token*~~ ✅ feito em 2026-12-24: o dono do projeto digitou os três valores no site de produção, e o site entrega um token (o pedido respondeu `200`). O arquivo antigo da máquina que ainda guardava os três valores (`chaves-do-youtube.env`, ao lado do arquivo do Compose) foi apagado | Site | **O dono do projeto digita cada segredo.** Ninguém mais os vê | Sem eles o pedido de token responde `409` e nenhuma live é criada |
| 3b | ~~Na página do servidor, aba **Transmissão**: a conta de transmissão, ligar **Transmitir as partidas deste servidor** e conferir os padrões (4 jogadores, Pública, 30 s, 300 s, 60 s)~~ ✅ feito em 2026-12-24 | Site | O dono do projeto | Os padrões estão em [Revisão dos parâmetros](04-operacao/02-primeira-configuracao.md#revisão-dos-parâmetros-2026-12-24). Ligar aqui não transmite nada sozinho: o programa só lê o plano com a chave de transmissão, que chegou à máquina no passo 5 |
| 3c | ~~Na página do servidor, aba **Chave de transmissão**: gerar a chave e copiá-la na hora~~ ✅ feito em 2026-12-24 | Site | O dono do projeto | Ela é mostrada **uma única vez**, e é o que o passo 5 colou |
| 4 | ~~Fazer o merge de `feature/game-in-container` na `main` deste repositório~~ ✅ feito em 2026-12-24 (pull request #1): o **Build and publish** publicou a imagem e o **Deploy to the homelab** rodou pela primeira vez, com sucesso: a máquina baixou a imagem e recriou o contêiner sozinha. O plugin da câmera `l4d2_stream_camera` 1.2.0 (foco no Tank) entrou na `main` em seguida (pull request #2), e a versão 1.3.0, sem o comando `!cam`, depois dela (pull request #5); mudança só de plugin ou de `.md` não constrói a imagem nem faz deploy. Na noite do mesmo dia a revisão de organização chegou à `main` (pull request #6), com imagem nova e outro deploy | Este repositório | Com a palavra do dono do projeto | Publica a imagem nova, o pipeline atualiza a máquina ([Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md)) e o link da política de privacidade passa a abrir (item 24) |
| 5 | ~~Na máquina, na pasta do Compose: colar a chave do passo 3c em `Stream__Hub__Key`, no `servidor-1.env`, e recriar o contêiner~~ ✅ feito em 2026-12-24: o dono do projeto digitou a chave na máquina, e na mesma noite o programa leu o plano do site de produção e detectou uma partida de verdade | Máquina de transmissão | **O dono do projeto cola a chave** | Desde a noite de 2026-12-24 o `.env` preparado é o `servidor-1.env` (veja abaixo) e o contêiner roda com ele. Nesta máquina há um script ao lado do arquivo do Compose, `chave.sh`, que pede a chave sem mostrá-la, grava a linha, pergunta ao site se a chave e as chaves do YouTube valem, e recria o contêiner |
| 5b | ~~Publicar a **qualidade do vídeo configurável**: os três campos novos da aba **Transmissão** no site (qualidade, quadros por segundo, taxa de bits) e o programa que os lê~~ ✅ feito em 2026-12-24: o site v0.10.93 está em produção e o pull request #3 deste repositório foi mesclado e instalado na máquina pelo **Deploy to the homelab** | Repositório do site e este repositório | Com a palavra do dono do projeto | Sem ela a transmissão sai como antes, em 1280x720 a 6000 kbit/s. O site vem primeiro; um programa novo com o site antigo usa o vídeo das próprias configurações ([Como a qualidade foi escolhida](02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)) |
| 5c | ~~Desligar os avisos da Steam no contêiner~~ ✅ feito em 2026-12-24: **Show Notification Toasts...** em **Never** (item 10) | Máquina de transmissão | O assistente, a pedido do dono do projeto | Sem isso um pedido de amizade para a conta de transmissão vai ao ar |
| 5d | ~~Ligar a HUD de casting~~ ✅ feito em 2026-12-24: o arquivo da HUD está na pasta `addons` do jogo, a fonte em `/home/stream/.fonts` e as quatro linhas no `servidor-1.env` (item 29) | Máquina de transmissão | O assistente, com a palavra do dono do projeto | Foi vista numa partida de verdade pela primeira vez na noite de 2026-12-24, num quadro capturado da tela do contêiner: desenhada certa, com jogadores de verdade (item 29). Pelo que está registrado, ela continuava ligada na máquina quando a primeira live foi ao ar, em 2026-12-25; o relato dessa live não fala da HUD. Para desligar: tirar as quatro linhas `Stream__Game__*` do `servidor-1.env`, tirar o `.vpk` da pasta `addons` e recriar o contêiner |
| 6 | ~~**A primeira transmissão de verdade**, em 2026-12-25 (decisão do dono do projeto: não foi feita no dia 24): esperar 4 jogadores nos times, ou baixar **Jogadores necessários** no site para um teste, e assistir à primeira transmissão~~ ✅ feito na manhã de 2026-12-25, com um jogador de verdade: **Jogadores necessários** foi posto em 1 só para esta live e devolvido a vazio (4, o padrão) depois dela. Criar, ligar, entrar no ar, mudar o título e encerrar funcionaram contra o YouTube de verdade; a gravação, de 56 min, ficou no canal | Site, YouTube Studio e o log | O dono do projeto, com o [roteiro do primeiro teste](04-operacao/03-canal-do-youtube.md#15-roteiro-do-primeiro-teste-real-sugerido-ainda-não-executado) | Foi o primeiro teste de verdade da API do YouTube quando ela aceita o pedido: criar, ligar, entrar no ar e encerrar (item 5). O YouTube tinha liberado as lives do canal às 22:00 de 2026-12-24; antes disso recusou as 31 tentativas da noite, uma por minuto |
| 6b | **Publicar as correções da primeira transmissão** (itens 30 a 34 e o defeito da noite de 2026-12-24): a imagem nova, que abre o jogo com `+mat_queue_mode 0`, a regra do modo de partida e o prazo de início renovado; e o plugin da câmera 1.4.0 nos servidores de jogo. Depois, **conferir na próxima live de verdade** a imagem sem engasgos, a conta entrando já como espectadora, a câmera atrás do jogador, o painel do *ready-up* escondido e o mapa inteiro em terceira pessoa | Este repositório (merge na `main`, que constrói a imagem e faz o deploy) e o pipeline do `l4d2-zone-server` (que leva o plugin aos servidores de jogo) | Com a palavra do dono do projeto | A primeira parte foi feita em 2026-12-25: o pull request #8 foi mesclado na `main`, e a imagem nova foi levada à máquina. Falta o pipeline do `l4d2-zone-server` rodar de novo, para o plugin chegar aos servidores de jogo, e a conferência na próxima live: nada disso foi visto numa partida de verdade. Pela leitura do código, a imagem e o plugin podem ser publicados em qualquer ordem: um não depende do outro |
| 7 | Mais tarde: a segunda conta Steam e o segundo servidor, com duas lives ao mesmo tempo | Site e máquina | O dono do projeto | Duas transmissões simultâneas no mesmo canal nunca foram testadas |

**O `.env` da máquina.** O arquivo `servidor-1.env` está ao lado do arquivo do Compose (até a noite de 2026-12-24 ele se chamava `servidor-1.env.real` e esperava ao lado do antigo). Tem estas linhas:

| Linha | Valor |
|---|---|
| `TZ` | O fuso horário |
| `Stream__Hub__Url` | O endereço do site |
| `Stream__Hub__Key` | A chave de transmissão do passo 3c, digitada pelo dono do projeto na noite de 2026-12-24 (até então a linha estava vazia) |
| `Stream__Broadcast__Kind` | `YouTube` |
| `Stream__Game__StartCommands__0` a `__2` e `Stream__Game__ConnectedCommands__4` | Os comandos da HUD de casting (item 29) |

| O que ele **não** tem | Por quê |
|---|---|
| `STREAM_GPU` | Sem a linha vale o `1` da imagem. Com `0`, o jogo de verdade fica lento e cai do servidor (item 23) |
| `VNC_PASSWORD` | Sem a linha, a tela remota fica desligada ([Primeira configuração](04-operacao/02-primeira-configuracao.md#10-tirar-a-senha-do-vnc)) |
| Qualquer valor do YouTube | Eles moram no site (item 25) |
| As configurações antigas (`Stream__Match__*`, o atraso, o título) | O programa novo não as lê: vêm no plano de transmissão |

Esta página não viu os arquivos da máquina: o que está aqui vem do relato de 2026-12-24. Pelo mesmo relato, o `docker-compose.override.yml` não existe mais. O `.env` antigo (com os três valores do YouTube) ficou lá **de propósito**, com o nome `chaves-do-youtube.env` e sem ser lido por nenhum contêiner, até as chaves serem digitadas no site (passo 3a); **foi apagado** na noite de 2026-12-24, com as chaves já no site e o site entregando um token.

**O risco do meio do caminho.** As duas metades não combinam entre si. Um contêiner novo com o site antigo não transmite; um contêiner antigo com o site novo continua lendo o próprio `.env` e ignora o que for mudado na tela. Por isso o site veio antes (passo 1) e a máquina depois (passo 4). Desde 2026-12-24 as duas metades estão publicadas, e o que só o dono do projeto digita (passos 3a, 3b, 3c e 5) foi digitado na noite do mesmo dia.

**Sobre a privacidade da primeira transmissão.** O padrão é **Pública**, e é o que o dono do projeto pediu. Quem preferir ver a primeira sem público pode pôr **Privada** só para ela, na aba Transmissão, e voltar para Pública depois: é uma cautela opcional, não um passo da lista.

## Resumo

| # | Tema | Tipo | Impacto |
|---|---|---|---|
| 1 | O isolamento do contêiner foi afrouxado | Segurança (escolha consciente) | **Alto** se algo dentro do contêiner for explorado |
| 2 | A conta Steam mora no volume | Segurança | Médio: quem lê o volume usa a conta |
| 3 | Os segredos ficam no `.env`; a Steam e o jogo não os herdam mais | Segurança (corrigido em parte; desde 2026-12-24 o segredo do `.env` é a chave de transmissão, não mais as chaves do YouTube; o primeiro processo do contêiner ainda guarda o ambiente inteiro) | Médio para o canal do YouTube |
| 4 | O que ainda tira a conta do servidor | Limite por desenho | Médio: a live fica sem imagem do jogo |
| 5 | O que não foi testado | Lacuna de teste | Era **alto** até 2026-12-25, quando a primeira live mostrou o caminho do YouTube que dá certo. Hoje, médio: faltam as correções desse dia em produção, duas lives, times cheios no ar e muitas horas |
| 6 | Dependências frágeis: Steam, runtime, driver | Manutenção | **Alto**, e sem data marcada |
| 7 | A API do YouTube: limites e repetição de erro | Operação | Médio a alto (cota) |
| 8 | A detecção depende inteira do site | Ponto único de decisão (desde 2026-12-24, também as configurações e o acesso ao YouTube) | Médio |
| 9 | A fila não tem limite de tamanho | Robustez | Médio: pode encher o disco |
| 10 | Tudo o que aparece na tela vai ao ar | Comportamento | Baixo a médio |
| 11 | Parar o contêiner corta o último minuto | Comportamento (o prazo da parada foi corrigido) | Baixo |
| 12 | O atraso protege do público, não de quem acessa a máquina | Limite do requisito | Médio |
| 13 | A conta logada pode não ser a cadastrada | Operação, silencioso | Médio |
| 14 | Não há alerta: só logs | Operação | Médio |
| 15 | Uma falha na ligação com a chave deixa uma live órfã | Robustez (lido do código; corrigido em parte) | Baixo |
| 16 | O chat de voz dos dois times vai ao ar | Comportamento (decidido em 2026-12-24: fica ligado por enquanto) | Médio: é informação de jogo e é a voz das pessoas |
| 17 | Endurecimento do contêiner que ficou como recomendação | Segurança (um dos quatro pontos, a rede por servidor, feito em 2026-12-24 e levado à máquina pelo deploy da noite do mesmo dia) | Médio |
| 18 | A conta de transmissão conta como admin para o `l4d2_setscores` | Limite por desenho | Baixo a médio |
| 19 | O site não validava o endereço do servidor do lado dele | Segurança (fechado do lado do site na v0.10.94, em 2026-12-24: agora são duas camadas) | Baixo |
| 20 | O placar do título anda atrás do jogo, e o último mapa chega tarde | Limite do desenho | Baixo |
| 21 | O teste de contêiner não exercita o título com placar | Lacuna de teste | Baixo |
| 22 | Um runner próprio num repositório público, com deploy automático | Segurança (escolha consciente) | **Alto** se um pull request malicioso for aprovado sem leitura |
| 23 | Com `STREAM_GPU=0`, o jogo de verdade fica lento demais e cai do servidor | Operação (causa achada em 2026-12-24; o `.env` da máquina não tem a linha, e o antigo, que a tinha, foi apagado) | **Alto** se a linha voltar: o jogo sai e volta sem parar |
| 24 | O que ficou pendente no Google: a política de privacidade e o app não verificado | Operação | Baixo |
| 25 | A chave de transmissão abre o canal, e o site virou o guardião do refresh token | Segurança (escolha consciente) | Médio para o canal do YouTube |
| 26 | A ida das configurações para o site está publicada, e as chaves foram digitadas pelo dono | Operação (publicada em 2026-12-24; as chaves digitadas na noite do mesmo dia; a primeira transmissão foi em 2026-12-25) | Era **alto** enquanto durou: sem a chave de transmissão o contêiner não transmitia |
| 27 | O painel de boas-vindas apareceu por cima do jogo numa execução | Comportamento (corrigido sem reprodução) | Baixo a médio: o painel vai ao ar |
| 28 | O contêiner perde a placa de vídeo quando o systemd recarrega as unidades na máquina | Operação (causa achada em 2026-12-24; corrigido no Compose, visto resistir uma vez; em 2026-12-25 a máquina foi desligada e ligada, e o contêiner voltou sozinho, com a placa) | **Alto**: o jogo congela até o contêiner ser recriado |
| 29 | A HUD de casting depende de arquivos de terceiros no volume e até 2026-12-24 só tinha sido testada com bots | Comportamento (testada em 2026-12-24, ligada para a primeira transmissão e vista uma vez com jogadores de verdade) | Baixo a médio: sem ela a live sai com a tela normal de espectador |
| 30 | A imagem da live engasgava | Defeito visto na live de 2026-12-25 (causa medida; corrigido nos argumentos de abertura do jogo; imagem nova ainda não construída) | **Alto** para quem assiste: cerca de 17 quadros novos por segundo |
| 31 | A conta de transmissão apareceu como sobrevivente, com o placar aberto, no começo da live | Defeito visto na live de 2026-12-25 (corrigido no código, com teste unitário; ainda não publicado) | Médio: um minuto e meio de imagem errada, e a conta ocupando um lugar de sobrevivente |
| 32 | A câmera em terceira pessoa olhava para o chão | Defeito visto na live de 2026-12-25 (corrigido no plugin 1.4.0, testado em servidor local; ainda não está nos servidores de jogo) | Médio: o foco no Tank e parte das trocas de câmera são em terceira pessoa |
| 33 | O painel do ready-up cobria a esquerda da imagem | Defeito visto em 2026-12-24 e na live de 2026-12-25 (corrigido no plugin 1.4.0, testado em servidor local; ainda não está nos servidores de jogo) | Baixo a médio: só durante o *ready-up* |
| 34 | Partes do mapa faltando em terceira pessoa | Defeito visto na live de 2026-12-25 (**não reproduzido**; a causa é uma hipótese, a conferir na próxima live de verdade) | Médio, se voltar |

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

- **Onde:** `deploy/servidor-N.env` (fora do git: `deploy/*.env` está no `.gitignore`). Desde 2026-12-24 o segredo dele é a **chave de transmissão** (`Stream__Hub__Key`) e, durante a configuração, `VNC_PASSWORD`. Até então eram o `ClientId`, o `ClientSecret` e o `RefreshToken` do YouTube, que foram para o site (item 25).
- **Quem enxerga, hoje:**

| Quem | Como | Estado |
|---|---|---|
| Quem lê o arquivo na máquina | Direto | Aberto |
| Quem está no grupo `docker` | As variáveis de ambiente de um contêiner aparecem no `docker inspect` | Aberto |
| O programa | Recebe as variáveis: é ele quem precisa delas | Por desenho |
| A Steam e o jogo | Até 2026-12-23 herdavam o ambiente inteiro, com o refresh token e a senha da tela remota dentro | **Corrigido em 2026-12-24** |
| O primeiro processo do contêiner (`tini`, PID 1) | Guarda o ambiente **original** inteiro, com `VNC_PASSWORD` e todas as `Stream__*`, enquanto o contêiner existir. Um processo do mesmo usuário (`stream`), como a Steam e o jogo, pode lê-lo em `/proc/1/environ` | **Aberto.** Registrado em 2026-12-24; nada mudou no código |

- **O que mudou:** o [`entrypoint.sh`](../deploy/docker/entrypoint.sh) apaga o `VNC_PASSWORD` do **próprio** ambiente depois de guardar a senha (com `unset`, que vale para ele e para tudo o que ele inicia dali em diante) e inicia a Steam **sem** as variáveis `Stream__*`; o programa inicia o jogo sem elas. Conferido na máquina real: a Steam e o `hl2_linux` com 0 variáveis `Stream__*` e sem `VNC_PASSWORD`; o programa com as 9 dele ([segunda rodada](05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)). O `entrypoint.sh` esconde **toda** variável que começa com `Stream__`, então a chave de transmissão é escondida do mesmo jeito; com ela, a medição não foi refeita.
- **O que a ida das chaves para o site mudou, e o que não mudou:**

| | Antes (até 2026-12-24) | Agora |
|---|---|---|
| O que há no `.env` | O *client ID*, o *client secret* e o *refresh token* do canal | A chave de transmissão |
| O que quem copia o `.env` consegue | Acesso ao canal **sem prazo**, de qualquer lugar | Pedir ao site tokens de acesso de cerca de uma hora, **enquanto a chave valer** |
| Como cortar | Revogar o acesso na conta Google e refazer o *refresh token* | Gerar outra chave na aba **Chave de transmissão** do servidor, no site: a antiga para de valer |
| O que o token permite | Gerenciar o canal (escopo `https://www.googleapis.com/auth/youtube`), não só criar lives | **O mesmo.** O token de acesso que o site entrega tem o escopo do *refresh token* |

- **O que sobrou:** a chave de transmissão continua no ambiente do programa (o `dotnet` precisa dela, e o ambiente dele traz `Stream__Hub__Key` enquanto ele viver), e os tokens de acesso passam pela memória dele, num contêiner com o isolamento afrouxado (item 1), onde também rodam a Steam e o jogo, com o mesmo usuário. Um processo do mesmo usuário pode, em princípio, ler o ambiente de outro (`/proc/<pid>/environ`): tirar a herança fecha o caminho fácil, não todos. Lido do código; nenhuma exploração foi tentada.
- **O que o `unset` não alcança (registrado em 2026-12-24):** o `unset` do `entrypoint.sh` muda o ambiente do próprio script e do que ele inicia depois. O processo que veio **antes** dele não muda: o contêiner começa por `tini` (`ENTRYPOINT ["tini", "--", "stream-entrypoint"]`), que recebe o ambiente como o Docker o montou e o guarda até o contêiner acabar. Lá continuam `VNC_PASSWORD` e as `Stream__*`, legíveis em `/proc/1/environ` por qualquer processo do usuário `stream`. Ou seja: a medição da linha acima ("0 variáveis") diz o que a Steam e o jogo **herdam**, não o que eles **conseguem ler**. Fechar isso pede entregar os segredos por arquivo (os *secrets* do Compose, lidos pelo programa e apagados do ambiente antes de tudo) ou rodar o jogo com outro usuário; nenhum dos dois foi feito. Sobre o segundo caminho há uma decisão do dono do projeto, de 2026-12-24: usuários separados dentro do contêiner, **agora não**. Vem de como o Linux funciona e da leitura do `Dockerfile`: **não foi medido** de dentro do jogo. Para a senha da tela remota, a saída já é a do passo a passo: esvaziar `VNC_PASSWORD` e **recriar** o contêiner.
- **A chave de stream** (a do YouTube, que esta wiki chamava de "chave de transmissão" até 2026-12-24): continua indo como argumento do `ffmpeg` do envio, e por isso aparece na lista de processos do contêiner. No **log** ela não aparece mais: o programa a troca por `<hidden>` (0 ocorrências da chave e 42 de `<hidden>` no teste com o destino inalcançável).
- **A tela remota:** só existe com `VNC_PASSWORD` definida; a senha do VNC tem no máximo 8 caracteres; a conexão não é criptografada (por isso o túnel SSH); a porta só responde em `127.0.0.1`. Enquanto está ligada, quem chega nela **vê a partida em tempo real** e controla a Steam logada.
- **O que fazer:** remover `VNC_PASSWORD` assim que o login terminar e recriar o contêiner; usar um projeto do Google Cloud e um cliente OAuth só para isto; se houver suspeita sobre a **máquina**, gerar outra chave de transmissão no site; se a suspeita for sobre o **site** ou sobre o *refresh token*, revogar o acesso na conta Google.
- **A transição, que terminou:** o `.env` da máquina recebeu os três valores do YouTube antes desta mudança, e enquanto eles estiveram lá valeu a coluna "Antes" da tabela. Na noite de 2026-12-24 os valores foram digitados no site e o arquivo que os guardava na máquina (`chaves-do-youtube.env`) foi apagado (item 26). Desde então vale a coluna "Agora".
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
| O **jogo puro**, antes de o modo de partida carregar | Não tira a conta do servidor, mas tira dela o lugar de espectadora: sem o modo de partida o plugin da câmera não estava carregado, e o jogo deu à conta um sobrevivente. **Visto na live de 2026-12-25** (item 31). A correção faz o programa só entrar quando o site informa um modo de partida carregado; ainda não publicada |
| O **próprio plugin**, quando a conta fica sozinha (desde a 1.2.0) | De propósito: depois de `l4d2_broadcast_alone_timeout` segundos (600 por padrão, `0` nunca) sem nenhum outro humano no servidor, ele desconecta a conta com `The server has no players`, para o servidor esvaziar e hibernar. Testado num servidor local em 2026-12-24 |

- **A ConVar precisa ficar acima do tempo do programa.** O programa sai sozinho 5 minutos depois de a partida ficar com menos de 4 jogadores (os padrões de "Segundos antes de a transmissão terminar" e de "Jogadores necessários para transmitir", na aba **Transmissão** do servidor, no site; se o site tiver outro tempo, a conta é com ele). Com `l4d2_broadcast_alone_timeout` abaixo disso, o plugin desconecta a conta e o programa a reconecta, até a partida ser dada como encerrada. Leitura do código; não observado.
- **A conta também não fica mais num time.** Desde a 1.2.0, se um comando (`sm_swapto`) ou outro plugin a move, ela volta para os espectadores no frame seguinte. Testado em 2026-12-24 num servidor local; não num servidor de produção nem numa partida real ([Plugin da conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120)).

- **Se acontecer:** o programa nota em até 15 s, espera mais uma conferência e manda `connect` de novo; repete a cada 90 s. Se a conta foi **banida**, ele tenta enquanto a partida durar, e a live mostra o que estiver na tela do jogo.

### 5. O que não foi testado

> 📌 **O que mudou nesta tabela em 2026-12-25.** A primeira live de verdade tirou da lista o caminho do YouTube que dá certo, e a máquina foi desligada e ligada. As linhas dizem o que foi visto e o que **ainda** falta. As quatro primeiras são novas: as correções desse dia, que ainda não foram publicadas. A lista completa, com o que a live mostrou e o que não mostrou, está em [O que foi testado](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25).

| O quê | O que existe | O que pode surpreender |
|---|---|---|
| **A imagem nova, com `+mat_queue_mode 0` nos argumentos do jogo** (item 30) | A medição de 2026-12-25, com o valor posto pelo console do jogo: de cerca de 17 para 53 a 59 quadros novos por segundo. Numa cópia do jogo no Windows, o argumento valeu (o console respondeu `0`) e o valor escrito no `video.txt` não | A imagem nova não foi construída nem rodada, e o argumento não foi conferido no contêiner Linux |
| **A regra do modo de partida em produção** (item 31) | O código e um teste unitário (`AServerThatHasNotLoadedItsMatchModeHasNoMatch`) | O que o site de verdade informa em `configuration` em cada momento de um servidor: antes do modo, durante a carga, entre duas partidas. Um campo vazio com o modo carregado, e nenhuma partida seria transmitida |
| **O prazo de início renovado em produção** (o defeito da noite de 2026-12-24) | O código e um teste unitário (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`) | Só aparece com o YouTube recusando a criação por mais de 3 minutos |
| **O plugin da câmera 1.4.0 nos servidores de jogo e numa partida de verdade** (itens 32, 33 e 34) | Testes num servidor local com bots, em 2026-12-25, no jogo puro e em ZoneMod | A câmera atrás do jogador com dois times de verdade; o painel do *ready-up* escondido em produção; as partes do mapa que faltaram na live, que não foram reproduzidas |
| **A API do YouTube contra o serviço real** | O código e 13 testes unitários das requisições, com respostas inventadas. Desde 2026-12-24, também as credenciais de verdade: o *refresh token* do canal foi obtido e conferido à mão. **Na noite de 2026-12-24 o programa chamou o serviço real pela primeira vez**, com uma partida de verdade, e o YouTube recusou criar a transmissão 31 vezes, uma por minuto, com `403 livePermissionBlocked` (`The user is blocked from live streaming`): as lives do canal só foram liberadas às 22:00. **Na manhã de 2026-12-25 o caminho que dá certo foi visto pela primeira vez**: criar, ligar a chave de stream, entrar no ar, mudar o título e encerrar | O YouTube recusando ou não respondendo **no meio** de uma live; a ligação com a chave que falha (item 15); o início e o fim automáticos quando o envio é fechado e reaberto no meio |
| **O token de acesso pedido ao site, com o Google de verdade** | Testes unitários no programa e no site, com o Google trocado por respostas escritas no teste. **Visto em produção**: na noite de 2026-12-24, com as chaves digitadas pelo dono do projeto, o pedido respondeu `200`; e a live de 2026-12-25 foi criada, renomeada e encerrada com tokens pedidos assim | O Google recusando a troca (o site responde `502`) continua sem ter sido visto |
| **O contêiner, na máquina, com as configurações no site de verdade** | O programa no Windows leu o plano de um site local com uma chave gerada na tela; e o contêiner da máquina leu o plano de um **site substituto**, com o jogo de verdade e RTMP local: a partida virou transmissão, e desligar a transmissão no plano a encerrou (2026-12-24). No mesmo dia o site foi publicado e o contêiner passou a rodar a imagem publicada. **Na noite de 2026-12-24, em produção, com a chave de verdade:** o programa leu o plano do site, detectou uma partida 2 contra 2 em ZoneMod quando ela chegou a 4 jogadores, abriu o jogo, entrou, e a conta ficou entre os espectadores; quando a partida acabou, fechou o jogo e voltou a esperar ([O que a produção mostrou](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). **Na manhã de 2026-12-25 o resto foi visto**: a transmissão criada, a captura, o envio com atraso, o título e o encerramento, em produção | Com 4 ou mais jogadores de verdade, não: a live teve um jogador, com o mínimo baixado para 1 só para ela |
| **A mudança de título e descrição no YouTube** | O texto e o momento foram vistos com um site de mentira e um servidor RTMP, onde a mudança é só uma linha no log. **Em 2026-12-25 a mudança chegou ao YouTube de verdade**: o título ganhou o nome da campanha alguns minutos depois de a live começar | O placar no título depois de um mapa terminar e o conteúdo da descrição não foram relatados. O YouTube pode recusar uma atualização; a cota gasta numa noite longa |
| **As partidas lidas do site de verdade** | Testes unitários com JSON escrito à mão; um site de mentira na máquina real | O formato real; mais partidas do que cabem na primeira página (só ela é lida) |
| **O workflow de deploy esperando uma transmissão no ar** | O workflow rodou pela primeira vez em 2026-12-24, com sucesso: a máquina baixou a imagem e recriou o contêiner sozinha. A espera foi vista só no script rodado à mão, com uma transmissão simulada | Um deploy que chega no meio de uma transmissão de verdade e espera ela acabar. O deploy não pede aprovação desde 2026-12-24 |
| **A qualidade de vídeo configurável, numa partida real** | Testes unitários dos *placeholders* e do plano; as linhas de comando do jogo e do `ffmpeg` rodadas à mão num contêiner de teste, com medições ([Como a qualidade foi escolhida](02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)). O caminho novo do programa dentro do contêiner rodou numa partida de verdade em 2026-12-25, na primeira live | Com que tamanho e taxa a live saiu não foi relatado: 1080p no YouTube real continua sem conferência. Dois jogos e duas capturas em 1080p a 60 quadros na mesma placa. E as medições contaram os quadros **capturados**, não os quadros novos do jogo (item 30) |
| **Duas lives ao mesmo tempo** no mesmo canal | Dois serviços no Compose, uma chave de stream por servidor de jogo | Limites do canal; a placa de vídeo desenhando e codificando dois jogos de uma vez |
| **Uso por muitas horas** | Os testes duraram minutos; a live de 2026-12-25, 56 minutos | Vazamento de memória, disco, o cliente da Steam se atualizando no meio, a sessão da Steam expirando |
| **Wake on LAN** | Só a ideia de ligar a máquina quando houver jogo. Na máquina ele está desligado: ela só liga pelo botão ([Runbook](04-operacao/04-runbook.md#desligar-e-ligar-a-máquina)) | Tudo |
| **Addons da transmissão** depois do registro como caster | O plugin registra a conta e a reconecta uma vez | Os addons podem não carregar |
| **`callvote Kick`** contra a conta, isolado | Em 2026-12-24 a votação não começou; o registro não separa o bloqueio do plugin da trava do servidor | Ver o item 4 |
| **Uma partida real**, com 8 jogadores, do começo ao fim | Os testes reais tiveram um jogador humano e tempos encurtados. Uma troca de mapa (`changelevel`) e uma virada de rodada (`sm_forcestart`) foram vistas em 2026-12-24. Na noite do mesmo dia o programa acompanhou uma partida de verdade com 4 jogadores, de 20:16 a 20:49, **sem transmissão**: o YouTube recusou criá-la. Em 2026-12-25 uma partida com **um** jogador foi transmitida do começo ao fim: uma troca de mapa manteve a live no ar, a câmera (plugin 1.3.0) acompanhou o jogador para o lado dos infectados, o Tank ganhou o foco em terceira pessoa, e os 5 minutos do tempo de terminar foram vistos (do último jogador fora, às 10:48:06, ao fim da partida, às 10:53:00). O chat de voz no ar não foi relatado | Pausas, a câmera com dois times cheios, uma campanha inteira, uma queda de conexão no meio |
| **O contêiner com substitutos, com o programa de hoje, do envio em diante** | Em 2026-12-24 rodou até o começo da captura; o envio e o fim da partida, neste nível, são de 2026-12-23 | Ver o item 21 |
| **`l4d2_broadcast_accounts` 1.2.0 em produção** | Sete testes num servidor local, com a conta real e um segundo cliente, em 2026-12-24. Em produção, na noite do mesmo dia, a conta ficou entre os espectadores numa partida de verdade; mais nada do plugin foi visto lá | A volta aos espectadores e o limite de tempo sozinha numa partida real; a ConVar abaixo dos 5 minutos do programa; qual camada recusa o `jointeam` da própria conta |
| **A fila sob falha de envio** na máquina real | Testes unitários da fila; o envio foi testado no caminho feliz | Ver o item 9 |
| **A revisão de organização**, fora dos testes unitários | Os 140 testes unitários de então (`dotnet test -c Release` mostrou `Passed: 140` em 2026-12-24; com os dois de 2026-12-25, `Passed: 142`). Publicada na noite de 2026-12-24 (pull request #6): o deploy levou a imagem e o Compose à máquina, e foi a primeira vez em que o `game.sh` novo e as redes novas foram usados lá. A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. Conferido na máquina depois do deploy: o contêiner está na rede `l4d2-match-stream_servidor-1`, a rede antiga `l4d2-match-stream_default` foi removida, a rede da casa não responde de dentro dele (o roteador e outro computador deram tempo esgotado) e a internet responde. A primeira partida de verdade transmitida com o script novo e com as redes novas foi a live de 2026-12-25: a máquina rodava a imagem desse deploy. O contêiner com substitutos não rodou com esse código | O `game.sh` que monta a linha de comando uma vez só (um erro ali e o jogo não abre); uma rede por servidor no Compose (item 17); o programa que não inicia com um endereço `http`; o tempo limite de 30 s do YouTube |
| ~~**Um reinício de verdade da máquina**~~ ✅ testado em 2026-12-25 | O dono da máquina a desligou e ligou. Tudo voltou sozinho: o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, os dois *runners* ativos (item 28) | Ligar a máquina pela rede (Wake on LAN) continua não testado |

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
| **O formato da resposta do site** | `ServerLive`, `ServerSummary`, `LivePlayer`, `LiveBroadcast` e, para o título e a descrição, `MatchPage`, `MatchSummary`, `MatchDetails` | Um campo renomeado vira "sem jogadores", atraso ignorado, título sem placar ou erro de leitura. Desde 2026-12-25 (no código de trabalho, ainda não publicado) há mais um campo de que tudo depende: `configuration`, o modo de partida do servidor. Se ele sumir da resposta, ou vier vazio, **nenhuma partida é detectada**, e nada no log avisa | `The answer of the site could not be read: ...`; para o `configuration`, o log mudo com o servidor cheio |
| **As imagens de base e as actions** | `ubuntu:24.04` e `mcr.microsoft.com/dotnet/sdk:11.0` no `Dockerfile`; `actions/checkout@v4` e as outras nos workflows | São presas por **tag**, e uma tag pode passar a apontar para outro conteúdo (item 17) | Uma construção que muda sem o repositório mudar |
| **Os plugins ajustados do ZoneMod** | `confoglcompmod`, `l4d2_fix_team_shuffle`, `spechud`, `l4d2_afk_to_spec` no `l4d2-zone-server` | Uma atualização vinda de fora pode desfazer o ajuste | A conta sendo movida ou expulsa |

O que está **preso de propósito**: o VirtualGL (3.1.5, baixado por versão no `Dockerfile` e, desde 2026-12-24, conferido pelo SHA-256 dos dois pacotes antes de instalar) e o compilador dos plugins (`spcomp64` 1.12.0.7260, conferido por soma de verificação na pipeline).

### 7. A API do YouTube: limites e repetição de erro

Quase tudo neste item é leitura do código e do que se aprendeu configurando o canal. Contra o serviço real, viram-se duas coisas. A **recusa**: na noite de 2026-12-24 o YouTube negou a criação de uma transmissão 31 vezes, com as lives do canal ainda bloqueadas. E o **caminho que dá certo**: na manhã de 2026-12-25 a primeira live foi criada, ligada, posta no ar, renomeada e encerrada. Uma recusa ou uma demora **no meio** de uma live: **não testado**.

- **Chamadas por partida.** No começo: um pedido de token de acesso ao site (é o site que troca o *refresh token* no Google), uma listagem das chaves de stream, a criação da chave (só na primeira vez), a criação da live e a ligação das duas. No fim: outro pedido de token e o encerramento. São **3 ou 4 chamadas** à YouTube Data API no começo e **1** no fim. Desde 2026-12-24 há mais uma a cada mudança de título e descrição, com outro pedido de token: no máximo uma a cada 30 s, e só quando o texto muda (o site publicou um resultado, ou a campanha no ar mudou).
- **A cota.** A API tem uma cota diária por projeto, de 10.000 unidades por padrão. Pela tabela oficial de custos, consultada em 2026-12-24, cada método de `liveBroadcasts` e de `liveStreams` usado aqui custa **1 unidade**. Uma partida gasta poucas unidades; a conta está em [RTMP, YouTube e OAuth](02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api). O consumo real **não foi medido**.
- **Repetição de erro.** Se a criação falha, o programa tenta de novo **enquanto a partida durar**, uma vez por minuto (ver [E se o YouTube recusa?](01-visao-geral/03-jornada-de-uma-transmissao.md#o-youtube-recusa-criar-a-transmissão)). Um erro permanente (cota esgotada, permissão negada, canal ainda sem liberação) vira uma tentativa falha por minuto, por horas. Até 2026-12-24 eram quatro por minuto (uma a cada 15 s): a pausa de `AppConsts.BroadcastRetryInterval` foi posta em `StreamDirector.GoLiveAsync` para poupar a cota, e é provada pelo teste `ABroadcastThatFailsToStartIsTriedAgainOnlyAfterAPause`. **Vista contra o YouTube de verdade na noite de 2026-12-24:** com o canal ainda sem liberação (`403 livePermissionBlocked`), foram 31 tentativas em cerca de meia hora, uma por minuto. No mesmo caminho apareceu um defeito: depois de 3 minutos de recusas, uma troca de mapa fez o programa reiniciar o jogo ([abaixo](#um-defeito-visto-em-produção-em-2026-12-24-ainda-não-corrigido)). Foi corrigido no código em 2026-12-25, com teste unitário; a correção ainda não foi publicada. Um título longo demais ou com `<` e `>` era um desses erros permanentes: desde 2026-12-24 o título perde esses caracteres e é cortado em 100.
- **Resposta que demora.** Uma chamada que estourava o tempo limite derrubava o programa. Corrigido em 2026-12-24: vira uma falha comum, registrada e tentada de novo (risco A, abaixo). Desde a revisão do mesmo dia, o tempo limite das chamadas ao YouTube é de **30 s** (`AppConsts.YouTubeTimeout`; antes valia o padrão do .NET, 100 s), e é o próprio `YouTubeBroadcastService` que transforma a demora numa recusa (`HttpRequestException`). Enquanto uma chamada espera, o passo do diretor espera junto: 30 s é o máximo que o laço fica parado por causa do YouTube. É da revisão de organização.
- **O acesso expira em modo de teste.** Com a tela de consentimento OAuth em modo de teste, o refresh token vale 7 dias. Ela precisa estar "Em produção".
- **O canal.** A liberação das lives leva até 24 h (a deste canal, pedida às 22:00 de 2026-12-23, veio às 22:00 de 2026-12-24); a verificação por telefone vale para o canal ativo no navegador; um nome de canal com `|` ou com domínio foi recusado.
- **Limite do canal.** Até 10 fluxos ativos ao mesmo tempo.
- **A live nasce pública.** O padrão de "Quem pode assistir à transmissão" é **Pública**, e a revisão de 2026-12-24 o manteve: é o que o dono do projeto quer. Para o primeiro teste real, quem preferir pode escolher **Privada** ou **Não listada** na aba **Transmissão** do servidor, no site. A escolha vale para a próxima transmissão; a que já está no ar fica como começou.
- **Cada chamada passa antes pelo site.** O programa não guarda o token de acesso: pede um ao site antes de criar, renomear e encerrar. Com o site fora do ar, nenhuma dessas três coisas acontece (item 8). Desde a v0.10.94 do site (noite de 2026-12-24) é o site que guarda o acesso em memória, até 5 minutos antes de ele vencer, em vez de perguntar ao Google a cada pedido (item 25).
- **Início e fim automáticos.** A live é criada com `enableAutoStart` e `enableAutoStop`. Entre a criação e o primeiro vídeo passa pelo menos 1 minuto (o atraso), e o envio pode ser fechado e reaberto no meio (captura reiniciada). O primeiro caso foi visto em 2026-12-25: a live foi criada, o envio abriu cerca de 1 minuto depois, e ela entrou no ar. O segundo, o envio fechado e reaberto no meio de uma live: **não testado**. No fim, o programa pediu o encerramento e o YouTube aceitou; o fim automático sozinho, sem esse pedido, não foi visto.

### 8. A detecção depende inteira do site

- **Onde:** [`HubClient`](../src/L4D2MatchStream/Hub/HubClient.cs) e [`MatchDetector`](../src/L4D2MatchStream/Matches/MatchDetector.cs).
- **Realidade:** o programa só sabe que há partida pelo que o site responde. Uma resposta que falha conta como "sem jogadores". Desde 2026-12-24 o site decide mais duas coisas: **como** transmitir (o plano de transmissão: ligada ou não, jogadores, tempos, atraso, título, privacidade) e **se** o programa consegue falar com o YouTube (o token de acesso). São três dependências do mesmo site, e não mais uma.

| Situação | Efeito |
|---|---|
| Site fora por menos que o tempo de terminar (5 min por padrão) | Para a detecção, nenhum. Mas, enquanto ele está fora, não há token: uma mudança de título nesse intervalo falha e é tentada de novo |
| Site fora por mais que o tempo de terminar, com a partida rolando | A captura para e o jogo fecha. Quando o site volta, começa **outra** live |
| Site fora na hora de **encerrar** a live | O encerramento precisa de um token e falha: o log mostra `The broadcast could not be ended: ...`. A live foi criada para terminar sozinha quando o vídeo para (`enableAutoStop`); se o YouTube faz isso mesmo, **não foi testado** |
| Site fora na hora de **criar** a live | Sem token, a criação falha e é tentada de novo uma vez por minuto, enquanto a partida durar |
| Site fora só para a leitura das partidas | A live segue com o título e a descrição que tinha |
| Site fora só para a leitura do plano | O programa fica com o **último plano** lido. O que foi mudado no site não chega até ele voltar |
| O programa inicia (ou reinicia) com o site fora | Não há plano nenhum: **nada começa**, mesmo com uma partida acontecendo. O programa pergunta de novo a cada 10 s |
| O site recusa a chave de transmissão (`401`) | Igual ao site fora: no início, nada começa; depois, o último plano fica valendo e nenhum token é entregue. O log mostra `The site answered Unauthorized for ...` |
| O site recusa por excesso de pedidos (`429`; desde a v0.10.94, mais de 60 pedidos por minuto do mesmo endereço nas duas rotas de transmissão) | Para o programa é uma resposta sem sucesso como as outras: sem plano novo, ou sem token, até a próxima tentativa. Lido do código; não observado. O programa faz, no máximo, cerca de 6 pedidos por minuto |
| A transmissão é desligada no site, com uma partida no ar | A live termina como quando os jogadores saem, depois do tempo de terminar. De propósito |
| O plano traz o atraso | O programa usa esse atraso, dentro de 1 a 15 min. Quem administra o servidor no site decide o atraso da transmissão, e também o título, a privacidade e quando ela começa e termina |
| O plano traz o vídeo (tamanho, quadros por segundo, taxa de bits) | O programa o usa, **dentro de limites**: de 640x360 a 3840x2160, de 15 a 60 quadros por segundo, de 500 a 51.000 kbps. Um valor fora é trazido para o limite mais próximo, sem aviso no log. Os limites são da revisão de organização, publicada na noite de 2026-12-24; até então, no programa publicado, o que o site mandava ia como chegava para a linha de comando do jogo e do `ffmpeg`. Dentro dos limites, quem administra o servidor no site ainda escolhe um vídeo que a máquina pode não aguentar (item 5). **Um ponto que a segunda revisão anotou e ficou como está:** o limite de cima é 3840x2160, e a tela do contêiner tem 1920x1080 por padrão; um plano com um tamanho maior que a tela passaria pelo limite. Hoje isso não é alcançável: o site só manda 1280x720 ou 1920x1080 |
| O site informa um endereço que não é `host:porta`, ou que começa por hífen | O servidor é tratado como sem endereço: nenhuma transmissão começa (item 19). Desde a v0.10.94 o site também recusa, no cadastro, um endereço que não seja um nome DNS ou um IPv4, com ou sem porta |
| O site responde mais de 1 MB | Conta como site fora do ar |
| Site mostrando dados velhos | O programa acredita neles |
| Quatro humanos (o padrão do site; eram seis até 2026-12-24) num servidor **sem modo de partida carregado** (o jogo puro) | Na imagem publicada, uma live começa: o programa não confere o modo de jogo. Foi assim que, em 2026-12-25, a conta entrou antes do modo de partida e apareceu como sobrevivente (item 31). No código de 2026-12-25, ainda não publicado, **nada começa**: o detector só conta uma partida quando o site informa um modo de partida (`configuration` preenchido) |
| Quatro humanos num servidor com um modo de partida carregado, fora de uma partida competitiva | Uma live começa: o programa confere que **há** um modo de partida, não qual, nem o que os jogadores estão fazendo |
| O site não informa o modo de partida de um servidor que o tem carregado (`configuration` vazio ou ausente) | Com o código de 2026-12-25, o servidor nunca é transmitido, e o log não diz nada. Lido do código; **não observado** |
| Uma partida com menos humanos que "Jogadores necessários para transmitir" (4 por padrão; eram 6 até 2026-12-24) | Nunca é transmitida |

- **De onde vem cada linha:** as do plano e do token saíram da leitura do código e dos testes unitários (`NothingStartsWhileTheSiteGivesNoPlan`, `APlanThatCannotBeReadKeepsTheLastOne`, `ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir`, `WithoutTheAccessOfTheSiteNothingIsAskedOfYouTube`). Nenhuma foi provocada com o site e o YouTube de verdade. A partida de verdade da noite de 2026-12-24 passou só pelo caminho comum: plano lido, partida detectada, jogo aberto. A live de 2026-12-25 também: plano lido, partida detectada, transmissão criada e encerrada, com o site no ar o tempo todo. As linhas do modo de partida vêm do código de 2026-12-25 e do teste `AServerThatHasNotLoadedItsMatchModeHasNoMatch`.
- **O que observar:** avisos `The site could not be reached` ou `The site answered ...` em sequência; duas lives para a mesma partida; uma live que ficou aberta no canal depois de a partida acabar.

### 9. A fila não tem limite de tamanho

- **Onde:** [`DelayedPublisher`](../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) e a pasta `/var/lib/match-stream/buffer`.
- **Realidade:** se o envio cai, o programa tenta o mesmo segmento a cada 2 s, para sempre, enquanto a captura continua gravando. (Um segmento que falha por outro motivo, como um arquivo que não pôde ser lido, é deixado de fora desde 2026-12-24; a queda do destino continua sendo tentada sem fim, de propósito, para não perder vídeo.) Em `Live` não há teto nem prazo. Com os valores padrão a fila cresce cerca de **46 MB por minuto**, perto de **2,8 GB por hora**. A pasta fica na camada gravável do contêiner, isto é, no disco onde o Docker guarda os dados.
- **O prazo só existe no fim:** em `Draining`, a sessão termina depois do atraso + 2 min, mesmo com a fila cheia. O que sobrou é apagado no começo da transmissão seguinte.
- **Lido do código.** Em 2026-12-24 o destino foi derrubado por pouco tempo na máquina real (o envio reabriu em 2 s, sem perder segmento) e um teste rodou com o destino inalcançável; o crescimento da fila até encher o disco **não** foi provocado.
- **O que observar:** `The stream stopped taking data and will be opened again` repetido; o espaço em disco da máquina.

### 10. Tudo o que aparece na tela vai ao ar

- **Onde:** a entrada `x11grab` grava a tela `:0` inteira.
- **Realidade:** o `ffmpeg` não sabe o que é o jogo. Vai ao ar, um minuto depois, o que estiver na tela virtual:
  - ~~os primeiros segundos, antes de `hidepanel info` e `gameui_hide` fazerem efeito~~ (corrigido em 2026-12-24: os comandos vão antes de a captura começar, e a captura só começa com o mapa carregado; na segunda rodada o primeiro quadro já era do jogo);
  - telas de carregamento nas **trocas de mapa** durante a transmissão, e o menu, enquanto o jogo tenta voltar ao servidor;
  - a tela vazia (ou uma janela da Steam, se houver uma aberta), quando o jogo fecha;
  - uma caixa de erro do jogo;
  - o chat e os nomes dos jogadores, como qualquer espectador os vê. **Visto em 2026-12-24, em produção:** num quadro capturado da tela do contêiner durante uma partida de verdade, o chat de texto dos jogadores estava na imagem; e, durante o *ready-up*, o painel de *ready-up* do modo de partida cobria a esquerda dela. Nada disso foi ao ar nessa noite, porque nenhuma transmissão foi criada. **Em 2026-12-25 foi ao ar**: na primeira live, o painel do *ready-up* cobriu a esquerda da imagem (item 33), e, no começo, a conta apareceu como sobrevivente, com o placar aberto, por cerca de um minuto e meio (item 31);
  - **o som** inteiro do jogo, incluído o chat de voz (item 16);
  - **as janelas e os avisos da Steam**: a Steam desenha na mesma tela `:0` e toca na mesma saída de áudio. **Visto em 2026-12-24:** `steam steam://open/settings` abriu a janela de configurações em cima da tela capturada, com o e-mail da conta na primeira página. Um pedido de amizade para a conta de transmissão, que qualquer pessoa pode enviar, abriria um aviso com o nome e a foto de quem enviou, e tocaria um som; isso **nunca foi visto acontecer**, porque a conta não tem amigos. O jogo é aberto por fora da Steam, então a sobreposição da Steam dentro do jogo não entra.
- **O que fazer:** não deixar janelas abertas na tela remota depois da configuração, e desligar os avisos da Steam (**Settings > Notifications > Show Notification Toasts... > Never**), como no passo 5 da instalação do `README.pt.md`.
- **O que foi feito, em 2026-12-24:** na máquina de transmissão a opção está em **Never**, e o som dos avisos foi desligado junto. Ela continuou assim depois de a Steam ser fechada e o contêiner reiniciado, e a tela ficou vazia depois de a janela ser fechada.
- **O limite:** a própria Steam avisa que, mesmo em **Never**, ainda mostra avisos de problemas que impedem de jogar. E nenhum aviso foi provocado para conferir que não aparece. O que acaba com o risco de vez é a Steam rodar numa tela só dela, fora da captura, o que ainda não foi feito.

### 11. Parar o contêiner corta o último minuto

- **Onde:** `StreamDirector.StopAsync`.
- **Realidade:** ao ser parado, o programa para a captura, fecha o jogo, **cancela** o envio e encerra a live. O que estava na fila não é enviado.
- **O prazo da parada (corrigido em 2026-12-24).** O Docker mata um contêiner 10 s depois de pedir que pare, e o programa pode precisar de mais para fechar a captura, o jogo e o envio e encerrar a live. O Compose passou a dar **45 s** (`stop_grace_period`), mais que os 30 s que o programa se dá. Medido com destino RTMP: um `docker compose stop` no meio da transmissão levou 3,7 s, com código de saída 0. Com o YouTube, onde encerrar a live são requisições pela internet, **não foi medido**.
- **O que não mudou:** o último minuto capturado continua sem ir ao ar. Isso é o desenho, não um defeito.
- **O que fazer:** para manutenção, esperar o programa voltar a `Idle` (`The broadcast ended.` no log). O [deploy por pipeline](04-operacao/06-deploy-por-pipeline.md) faz essa espera sozinho.

### 12. O atraso protege do público, não de quem acessa a máquina

- **O que é garantido:** nenhum segmento sai da máquina antes do atraso depois de ficar pronto.
- **O que não é:**
  - **A tela remota** mostra o jogo em tempo real (item 3).
  - **A pasta de buffer** tem o último minuto em arquivos que qualquer tocador abre.
  - **O relógio.** A conta `CompletedAt + delay <= now` usa o relógio do contêiner. Um salto do relógio para a frente libera segmentos mais cedo. Lido do código; não observado.
  - **Outros espectadores.** A conta de transmissão é um espectador entre outros. Quem entra no servidor como espectador vê ao vivo, com ou sem este projeto.
- O atraso que o público sente é **maior** que o atraso configurado no site: soma-se o processamento do YouTube, que não foi medido.

### 13. A conta logada pode não ser a cadastrada

- **Realidade:** o programa não sabe qual conta Steam usa: é a que está logada no volume. O site guarda o SteamID64 da conta de cada servidor. Se as duas não coincidem (as contas dos servidores 1 e 2 trocadas, por exemplo), **nada dá erro**: a live vai ao ar, mas os plugins tratam o espectador como um jogador qualquer. Sem câmera dirigida, sem imunidade, com fila.
- **O que observar:** a live parada num jogador só, ou na câmera livre; `sm_who` no servidor sem a linha "Broadcast account".

### 14. Não há alerta: só logs

- **Realidade:** quando algo falha, o programa escreve uma linha e segue. Ninguém é avisado. Uma live que não entrou só é notada por quem for olhar o canal.
- **O que existe:** `docker compose logs`, o `game.log`, a tela remota, `nvidia-smi` na máquina. A seção [O que observar em produção](#o-que-observar-em-produção) junta os sinais.
- `restart: unless-stopped` no Compose sobe o contêiner de novo se o programa morrer, mas uma partida em andamento recomeça do zero: jogo aberto de novo, live nova.

### 15. Uma falha na ligação com a chave deixa uma live órfã

- **Onde:** [`YouTubeBroadcastService.StartAsync`](../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs).
- **Realidade:** a live é criada e, em seguida, ligada à chave de stream. Se a criação dá certo e a ligação falha, o erro sobe, o programa tenta tudo de novo e cria **outra** live. A primeira fica no canal, sem vídeo. Desde 2026-12-24 a tentativa seguinte vem 1 minuto depois, e não mais em 15 s (a pausa de uma criação recusada, item 7): o defeito continua, quatro vezes mais devagar.
- **O que foi corrigido em 2026-12-24:** o caso vizinho, em que a live era criada **e ligada** e depois a captura ou o envio falhavam ao iniciar. Ali, cada tentativa criava outra live; agora a tentativa seguinte reaproveita a que já existe, e uma partida que acaba nesse estado encerra a live em vez de deixá-la aberta.
- **O que continua aberto:** a falha entre a criação e a ligação, dentro do serviço do YouTube. O diretor não chega a receber a live, então não tem o que reaproveitar.
- **Lido do código;** nunca observado. Na noite de 2026-12-24 o serviço real recusou a criação, e nenhuma transmissão chegou a existir para ser ligada. Na live de 2026-12-25 a criação e a ligação deram certo: a falha **entre** as duas continua sem ter sido vista.

### 16. O chat de voz dos dois times vai ao ar

- **Onde:** a entrada de som da captura (`stream.monitor`) e o cliente do jogo, que entra como espectador.
- **Realidade:** a captura grava **todo** o som que o jogo toca. Um espectador ouve o chat de voz, e a conta de transmissão é um espectador: a voz dos dois times vai para a live. São dois problemas diferentes. Um é de jogo: o que um time combina por voz chega ao outro pela live, depois do atraso. O outro é das pessoas: a voz de cada jogador é publicada num canal, e nem todos sabem ou concordaram.
- **Decisão (2026-12-24):** o chat de voz **fica ligado por enquanto**. A alternativa era acrescentar `voice_enable 0` aos `ConnectedCommands`, o que desligaria o chat de voz no cliente da conta; o dono do projeto escolheu não fazer isso agora, e o código não mudou. Os dois efeitos descritos acima continuam valendo, e a decisão pode ser revista.
- **Se a decisão mudar:** quem quiser desligar já pode, sem mudar o código, acrescentando o comando à lista em `Stream__Game__ConnectedCommands__4` no `.env`. Decorre de como as listas são configuradas ([Inicialização e configuração](03-codigo/01-inicializacao-e-configuracao.md)); **não testado**.
- **Origem:** levantado na revisão de 2026-12-24. Esta wiki não tem uma medição registrada para este ponto. Na partida de verdade da noite de 2026-12-24 nada foi ao ar. Na live de 2026-12-25 havia um jogador só, e o relato não fala do chat de voz. O chat de voz na transmissão continua sem ter sido ouvido.

### 17. Endurecimento do contêiner que ficou como recomendação

As correções de 2026-12-24 trataram do que tinha correção direta (itens 3, 11 e 19, e a tabela de riscos mais abaixo). Quatro pontos ficaram como **recomendação**, sem mudança no código. Um deles, a rede entre os servidores, **foi feito no arquivo** mais tarde no mesmo dia e chegou à máquina com o deploy da noite; os outros três continuam como recomendação:

| Ponto | Como está | O que se recomenda | Observação |
|---|---|---|---|
| Capacidades do contêiner | O Compose não tem `cap_drop`: o contêiner fica com as capacidades padrão do Docker | `cap_drop: [ALL]` e devolver só as necessárias | A Steam cria *user namespaces* e monta coisas; quais capacidades ela usa não foi levantado |
| A rede entre os servidores | **Feito no Compose em 2026-12-24**: cada serviço tem a sua rede (`networks: - servidor-1`, `- servidor-2`), e um não alcança mais o outro pelo nome nem pelo endereço. É da revisão de organização, publicada na noite de 2026-12-24 (pull request #6): o deploy dessa noite levou o arquivo à máquina, e foi a primeira vez em que as redes novas foram usadas lá | Conferir na máquina que um contêiner não alcança mais o outro | Os dois não precisam se falar; com uma rede só, se um fosse explorado o outro estaria a um salto. Que um contêiner deixa de alcançar o outro **não foi experimentado**. A regra de firewall da máquina não separa contêineres da mesma rede ([Preparar a máquina](04-operacao/01-preparar-a-maquina.md#isolar-o-contêiner-da-rede-de-casa)); detalhes em [Imagem e scripts](03-codigo/08-imagem-e-scripts.md#uma-rede-por-servidor) |
| `NVIDIA_DRIVER_CAPABILITIES=all` | A imagem pede todas as capacidades do driver | Só as usadas: desenho e codificação de vídeo | Qual é o conjunto mínimo com o modo `legacy` e as bibliotecas de 32 bits não foi testado |
| Imagens de base e actions presas por **tag** | `ubuntu:24.04`, `dotnet/sdk:11.0`, `actions/checkout@v4`... | Prender pelo resumo (`@sha256:...`) ou pelo commit | Uma tag pode passar a apontar para outro conteúdo. Prender pelo resumo exige uma rotina para atualizar |

- **Leitura do código;** nada disto foi explorado. Os outros três pontos (capacidades, `NVIDIA_DRIVER_CAPABILITIES` e as tags) estão como estavam.
- **Na máquina, fora deste repositório (noite de 2026-12-24):** todo o tráfego IPv6 que sai de um contêiner passou a ser descartado ([Preparar a máquina](04-operacao/01-preparar-a-maquina.md#isolar-o-contêiner-da-rede-de-casa)). **Ficou para depois da primeira transmissão**, como achado aberto: as atualizações automáticas do Docker e do NVIDIA Container Toolkit e o reinício automático da máquina não foram configurados.
- **Uma decisão do mesmo dia:** usuários separados dentro do contêiner (o jogo com um usuário, o programa com outro), **agora não** (item 3).

### 18. A conta de transmissão conta como admin para o `l4d2_setscores`

- **Onde:** o plugin `l4d2_setscores`, do pacote de servidores (`l4d2-zone-server`), e a entrada de admin que o `l4d2_broadcast_accounts` dá à conta ([Plugin da conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md)).
- **Realidade:** para proteger a conta, ela ganha uma entrada de admin **sem nenhuma permissão** e com imunidade 101. Quase todo plugin pergunta "este admin tem a permissão X?", e a resposta é não. O `l4d2_setscores` pergunta outra coisa: "este cliente **é** um admin?". Para ele, a conta é. Com a configuração padrão (`setscore_force_admin_vote 0`), um admin muda o placar sem votação.
- **Na prática:** a conta é um programa, não digita no chat, e ninguém joga com ela. O risco é alguém com acesso à conta (ou ao console do jogo dela) usar o comando. É baixo, mas é uma permissão que ninguém quis dar.
- **O que fazer:** nada urgente. A correção seria no `l4d2_setscores` (conferir uma permissão, e não só a existência do admin) ou em `setscore_force_admin_vote 1`.
- **Lido do código** do plugin; não foi tentado em jogo.

### 19. O site não validava o endereço do servidor do lado dele

- **Estado:** fechado do lado do site na versão v0.10.94, em produção desde a noite de 2026-12-24. O item fica aqui com a história; o que continua aberto está no fim.
- **Onde:** [`ServerSummary.HasAddress`](../src/L4D2MatchStream/Hub/Models/ServerSummary.cs) e o cadastro do servidor no site.
- **O que era:** o endereço do servidor vem do site e ia, como chegava, para os argumentos do jogo e, numa reconexão, para uma linha escrita no console do jogo. No console, um ponto e vírgula ou uma quebra de linha começa **outro comando**: quem conseguisse mudar o endereço no site podia fazer a conta de transmissão executar comandos de console.
- **O que foi corrigido em 2026-12-24:** o programa só aceita um endereço que seja um nome de host ou IP e uma porta. Qualquer outro é tratado como servidor sem endereço ([Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md#o-endereço-só-vale-se-for-hostporta)). Desde 2026-12-24, mais tarde, o endereço também não pode **começar por hífen**: ele vai como argumento na linha de comando do jogo (`+connect <endereço>`), e um texto que começa por `-` seria lido pelo jogo como uma opção dele, não como um endereço (esta parte é da revisão de organização).
- **O que estava aberto até a noite de 2026-12-24:** a conferência existia **só no programa**. O site aceitava e devolvia o endereço como tinha sido cadastrado. Outro consumidor da mesma API não estava protegido, e a defesa tinha uma camada só.
- **O que o site fechou, na v0.10.94:** o endereço de um servidor tem de ser um nome DNS ou um IPv4, com ou sem porta. São duas camadas agora: o site recusa no cadastro, e o programa confere de novo o que recebe. Vem do registro da mudança do site; não foi experimentado para esta página, e o que acontece com um endereço cadastrado antes da regra não foi conferido.
- **O que continua aberto:** um endereço **bem formado** mas de outro servidor continua sendo obedecido: quem administra o servidor no site decide para onde a conta vai (item 8).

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
- **Contra o YouTube, visto em parte.** O texto e o momento foram vistos com um site de mentira. A chamada que muda o título rodou contra o YouTube de verdade pela primeira vez em 2026-12-25: o título ganhou o nome da campanha alguns minutos depois de a live começar. O placar no título, depois de um mapa terminar, e o conteúdo da descrição **não foram relatados** ([Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md)).

### 21. O teste de contêiner não exercita o título com placar

- **Onde:** a pasta `tests/container/hub` e [`tests/container/stand-in-game.py`](../tests/container/stand-in-game.py).
- **Realidade:** o site de mentira desse teste só tem o plano de transmissão e o arquivo do servidor (que, desde 2026-12-24, não está no git: o serviço `hub` o cria a cada início, a partir de `fixtures/playing.json`). Ele não serve as partidas: pela leitura do código, a leitura delas recebe `404`, e o título fica sem placar (`Dark Carnival | Container test`) e a descrição sem os jogos. O caminho "título com placar" só foi visto na máquina real, com outro site de mentira.
- **O que já foi acertado:** o jogo de mentira passou a responder também ao `getpos`, com uma posição fixa. Sem isso, o programa de 2026-12-24 o veria para sempre como "carregando". Em 2026-12-24 o teste foi rodado com o programa de hoje: a transmissão e a captura começaram 15 s depois de o "jogo" ser aberto.
- **O que essa execução não viu:** ela foi parada no começo da captura. O envio com atraso e o fim da partida, neste nível, são resultados de 2026-12-23. E, como o jogo de mentira responde a posição desde a primeira pergunta, a espera pelo carregamento do mapa não é exercitada aqui.
- **O que seria preciso:** arquivos no site de mentira para os caminhos de partidas.

### 22. Um runner próprio num repositório público, com deploy automático

- **Onde:** [`.github/workflows/deploy.yml`](../.github/workflows/deploy.yml) e o runner instalado na máquina de transmissão.
- **Realidade:** o deploy roda num runner do GitHub Actions instalado **na máquina**, com o usuário que usa o Docker. O repositório é público: qualquer pessoa pode abrir um pull request, e um pull request pode trazer um workflow que peça esse runner. Código de um desconhecido rodando ali alcança os `.env`, o Docker (e, por ele, a máquina) e a rede de casa.
- **O que segura:** a regra `Require approval for all external contributors` (nenhum workflow de fork roda sem aprovação); o fato de só o dono escrever na `main`; o ambiente `homelab`, que só aceita a `main`, no job de deploy; as permissões mínimas do workflow; e, desde 2026-12-24, o checkout que não deixa o `GITHUB_TOKEN` gravado na pasta de trabalho (`persist-credentials: false`) e o passo do `docker login`, que recebe o token e o usuário por variáveis de ambiente (`env:`), e não mais escritos no texto do comando. E, acima de tudo, **não aprovar um pull request que não foi lido**.
- **O deploy é automático (escolha de 2026-12-24).** O ambiente `homelab` tinha um revisor obrigatório: cada deploy esperava uma aprovação. O dono do repositório escolheu tirá-lo. Desde então, **o que chega à `main` chega à máquina** sem um segundo olhar, assim que o build passa e a transmissão no ar termina. A decisão passou a morar no merge. Para voltar: Settings > Environments > `homelab` > Required reviewers.
- **O que não segura:** um clique de aprovação dado sem ler, num pull request de fora; um merge na `main` feito sem ler. O ambiente protege o job que o declara, não o runner.
- **O que as duas mudanças de 2026-12-24 no workflow não mudam:** elas tiram o token de dois lugares onde ele ficava à toa (a configuração do git da pasta de trabalho e o arquivo de script que o runner grava). **O risco deste item é o mesmo:** quem consegue rodar um workflow neste runner continua alcançando os `.env`, o Docker e a rede de casa, com ou sem esse token. São da revisão de organização, publicada na noite de 2026-12-24: o **Deploy to the homelab** que se seguiu ao merge do pull request #6 foi a primeira execução do workflow com elas.
- **A alternativa:** um repositório privado só para o deploy. Não foi implementada. **Decisão de 2026-12-24:** o deploy fica, por enquanto, no runner deste repositório público; mudá-lo para o repositório privado é o recomendado, e não foi feito.
- **Na máquina (noite de 2026-12-24):** o arquivo do runner, baixado na instalação, passou a ser conferido contra a soma de verificação publicada pelo GitHub antes de ser usado. Isso protege a instalação do runner, não o que ele executa depois.
- **Detalhes:** [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md#o-risco-um-runner-seu-num-repositório-público).

### 23. Com `STREAM_GPU=0`, o jogo de verdade fica lento demais e cai do servidor

- **Onde:** o `.env` do contêiner na máquina, e o [`game.sh`](../deploy/docker/game.sh), que só põe o `vglrun` na frente do jogo quando `STREAM_GPU` é `1` (o padrão da imagem).
- **O que aconteceu, em 2026-12-24:** o `.env` da máquina tinha `STREAM_GPU=0`, sobra da fase de preparação. Com isso o **jogo** era desenhado sem a placa de vídeo: `hl2_linux` a cerca de 245% de processador, lento demais para responder ao próprio console. O jogo parava de responder de 65 a 95 s depois de entrar e o servidor o derrubava por tempo esgotado; com o programa, o log repetia `The game is not on the server. Joining ... again.` a cada 47 s, mais ou menos.
- **A primeira leitura estava errada.** De manhã, com o jogo aberto à mão, a queda apareceu em 3 de 3 execuções sem os comandos `hidepanel info` e `gameui_hide`, e não apareceu em 2 execuções com eles. Esta página registrou isso como "o jogo cai sem os comandos, causa não investigada". Os comandos não eram a causa: com `STREAM_GPU=1` a mesma execução ficou estável (jogo a cerca de 120% de processador, placa em uso, nenhum aviso em mais de 3 minutos). Por que as duas execuções com os comandos ficaram de pé, e de onde veio a linha `malloc(): unaligned tcache chunk detected` no fim do `game.log`, o registro não explica.
- **A lição:** cinco execuções pareciam apontar uma causa, e a causa era uma variável de ambiente esquecida. A anotação da manhã já dizia "não é uma conclusão"; a conclusão é esta.
- **O que fazer (feito em 2026-12-24):** no `.env` de verdade, a linha `STREAM_GPU=0` não pode existir: sem ela, vale o `1` da imagem. O `servidor-1.env` da máquina não tem a linha, e o arquivo antigo, que a tinha, foi apagado na noite de 2026-12-24 (passos 3a e 5 da [lista do que falta](#o-que-falta-para-a-primeira-transmissão)).
- **Medido de novo em 2026-12-24, em 1080p:** com `STREAM_GPU=0` o jogo desenhou por software e usou cerca de 760% de processador (as oito *threads*), com a placa em 0%; com `STREAM_GPU=1`, cerca de 130% com o jogo parado ([Como a qualidade foi escolhida](02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)). `STREAM_GPU=0` é só para o teste com substitutos, em máquina sem placa ([O que foi testado](05-testes/01-o-que-foi-testado.md)).
- **Como reconhecer:** `Joining ... again.` repetido com o jogo aberto, o processo `hl2_linux` acima de 200% de processador e a placa parada ([Placa de vídeo no contêiner](02-fundamentos/03-placa-de-video-no-conteiner.md)).

### 24. O que ficou pendente no Google: a política de privacidade e o app não verificado

- **Onde:** a configuração do Google Auth Platform, feita em 2026-12-24 ([Canal do YouTube](04-operacao/03-canal-do-youtube.md#8-a-tela-de-consentimento-no-google-auth-platform)).
- **A política de privacidade:** o link cadastrado aponta para o [`PRIVACY.md`](../PRIVACY.md) na branch `main`. O arquivo chegou lá no merge de 2026-12-24 (pull request #1). Se o endereço passou a abrir, ninguém conferiu depois do merge.
- **O app não verificado:** o console mostra "Seu aplicativo precisa ser verificado" (escopo confidencial e logotipo); na revisão de 2026-12-24 o aviso lido foi "Sua marca precisa ser verificada antes de ser mostrada aos usuários" ([a revisão](04-operacao/03-canal-do-youtube.md#revisão-do-app-do-google-e-do-canal-2026-12-24)). Para o canal do próprio dono isso não é necessário: a tela "O Google não verificou este app" aparece uma vez, no consentimento. Um app não verificado serve até 100 contas; aqui é uma.
- **O acesso dado por engano:** a primeira autorização foi dada com a conta pessoal em vez do canal. O token foi refeito; o acesso da conta pessoal pode ser removido em Apps e serviços de terceiros, na conta Google. Se foi removido, a ficha do projeto não diz.
- **O arquivo JSON do cliente OAuth:** traz o segredo do cliente e fica fora de qualquer repositório. É mais um lugar onde o segredo mora, além do site (item 25). O terceiro lugar, o `.env` antigo da máquina, deixou de existir na noite de 2026-12-24 (item 26).

### 25. A chave de transmissão abre o canal, e o site virou o guardião do refresh token

- **Onde:** no programa, [`HubClient`](../src/L4D2MatchStream/Hub/HubClient.cs) e [`YouTubeBroadcastService`](../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs); no site, a aba **Chave de transmissão** de cada servidor de jogo e **Administração > Configurações > Transmissões**. A decisão está em [O projeto](01-visao-geral/01-o-projeto.md#9-as-configurações-e-as-chaves-moram-no-site).
- **O que o site fechou na v0.10.94 (em produção desde a noite de 2026-12-24).** Até a v0.10.93, a rota do token perguntava ao Google a cada pedido, não limitava os pedidos e não deixava rastro de quem tinha pedido. Do lado do site, os três pontos foram fechados, e mais dois:

| O que faltava | Como ficou na v0.10.94 |
|---|---|
| Cada pedido de token virava uma pergunta ao Google | `POST /api/broadcast/youtube-token` guarda o acesso em memória até 5 minutos antes de ele vencer e entrega o mesmo a quem pedir nesse intervalo. A resposta sai com `Cache-Control: no-store` |
| Nada limitava a quantidade de pedidos | As duas rotas de transmissão têm um limite: 60 pedidos por minuto por endereço de quem pede; acima disso, `429`. O programa faz, no máximo, cerca de 6 por minuto |
| (v0.10.95, noite de 2026-12-24) O limite contava por id de servidor e endereço, com o id lido antes de a chave ser conferida | Conta só por endereço: quem inventava um id a cada pedido nunca era limitado. Programas no mesmo endereço dividem os 60 pedidos |
| (v0.10.95) Um pedido que ainda esperava o Google quando as chaves do canal eram trocadas podia deixar guardado o acesso do canal anterior | O acesso guardado só é entregue com as chaves com que foi pedido |
| Nada registrava quem pediu um token | O site registra no log cada acesso que entrega, e a aba **Chave de transmissão** mostra o último pedido do programa desde que o site iniciou |
| A recusa dizia o motivo (`MissingToken`, `UnknownServer`, `InvalidKey`...) | Toda recusa nas duas rotas de transmissão é `401 {"error":"Unauthorized"}`, sem dizer o motivo. As rotas do servidor de jogo continuam dizendo o delas |
| Uma chave de transmissão só saía de uso sendo trocada por outra | A aba **Chave de transmissão** ganhou o botão **Remover a chave de transmissão** |

  Tudo isso vem do registro da mudança do site; nada foi experimentado para esta página. O que **não mudou**: quem tem a chave de transmissão continua conseguindo um token com o escopo inteiro do canal, dentro do limite de pedidos.
- **Realidade:** desde 2026-12-24 o *refresh token* do canal não fica mais na máquina que transmite. Ele mora no site, e o programa recebe só tokens de acesso de cerca de uma hora. Isso tira um segredo de longa duração de dentro do contêiner afrouxado (item 1). Não tira o risco: muda de lugar e de forma.

```mermaid
flowchart LR
    ENV["Máquina de transmissão<br/>.env: chave de transmissão"] -- "pede o token<br/>(a chave vai junto)" --> SITE["Site<br/>client secret e refresh token<br/>criptografados"]
    SITE -- "troca o refresh token" --> G["Google"]
    SITE -- "token de acesso, ~1 h" --> ENV
    ENV -- "cria, renomeia, encerra" --> YT["YouTube"]
```

| O segredo | Onde fica | O que quem o tem consegue | Como cortar |
|---|---|---|---|
| A **chave de transmissão** | No `.env` da máquina (e no ambiente do programa). No site, só o *hash* | Ler as configurações da transmissão daquele servidor e **pedir tokens de acesso ao canal** enquanto a chave valer (desde a v0.10.94 do site, até 60 pedidos por minuto por endereço) | **Gerar uma chave de transmissão** de novo na aba do servidor: a antiga para de valer. O programa fica sem plano novo e sem token até o `.env` ter a nova. Desde a v0.10.94 há também **Remover a chave de transmissão**, que a tira de uso sem pôr outra no lugar |
| O **token de acesso** | Na memória do programa, por instantes | Gerenciar o canal por cerca de uma hora | Espera-se vencer; ou revoga-se o acesso na conta Google |
| O ***refresh token*** e o ***client secret*** | No banco de dados do site, criptografados com a chave de segredos dele | Acesso ao canal sem prazo | Revogar o acesso na conta Google e refazer o token ([Canal do YouTube](04-operacao/03-canal-do-youtube.md)) |
| A **chave de segredos do site** | Num arquivo fora da pasta de dados do site, e fora do zip de backup | Com um backup do banco, ler os segredos guardados | É assunto da operação do site: guardar uma cópia à parte, e separada dos backups |

- **O que a chave de transmissão não é:** não é a chave do servidor de jogo (a da aba **Chave**, que o `srcds` e os plugins usam). Uma não serve no lugar da outra: há um teste no repositório do site para isso. Uma chave de transmissão só lê o plano do **seu** servidor.
- **O que ela é, na prática:** uma senha do canal com um intermediário. Quem a copia não leva o *refresh token*, mas consegue tokens com o mesmo escopo enquanto ninguém notar. A diferença para antes é o corte: um clique no site, sem mexer no Google. Lido do código. Até a v0.10.93 o site não limitava a quantidade de pedidos de token; a v0.10.94 limita (a tabela acima).
- **Um canal, vários servidores:** as chaves do YouTube são **do site**, não de um servidor. Toda chave de transmissão, de qualquer servidor de jogo habilitado no site, pede token para o mesmo canal.
- **O site passou a concentrar:** quem administra o site (ou quem o invade) alcança o canal do YouTube, o que antes exigia a máquina de transmissão. A tela não escreve de volta o *client secret* nem o *refresh token* (um campo vazio mantém o salvo), e os dois são guardados criptografados. O *client ID* não é segredo e é guardado como texto comum.
- **Por onde a chave viaja:** ela vai no cabeçalho `Authorization` das duas chamadas que a pedem (o plano e o token). Num endereço `http`, iria em texto claro, à vista de quem estivesse no caminho. Desde 2026-12-24 o programa **não inicia** com um `Stream:Hub:Url` que não seja `https`; as exceções são um endereço `http` desta máquina (`localhost`, `127.0.0.1`) e a configuração `Stream:Hub:AllowHttp`, que existe para os testes ([a regra](03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)). É da revisão de organização, publicada na noite de 2026-12-24: até então a imagem publicada aceitava `http`. A segunda revisão, publicada junto, separou as duas metades: a regra só olha o endereço (e um endereço desta máquina com outro esquema, como `ftp://localhost`, deixou de passar), e `AllowHttp` é lido pelo `Program.cs`. O `.env` de exemplo já traz um endereço `https`.
- **O que fazer:** tratar `Stream__Hub__Key` como senha (o `.env` com acesso restrito, nunca num repositório, nunca num print); gerar outra chave quando a máquina mudar de mãos ou houver suspeita; guardar a chave de segredos do site como o manual dele manda; manter um cliente OAuth só para isto.
- **A troca de verdade com o Google:** vista na noite de 2026-12-24, com as chaves digitadas pelo dono do projeto no site de produção: o pedido de token respondeu `200`. A live de 2026-12-25 foi criada, renomeada e encerrada com tokens pedidos assim.
- **Não testado:** a rotação da chave com o programa rodando (o comportamento esperado vem do código: plano antigo mantido, nenhum token, avisos no log); o limite de pedidos e a memória do token, do lado do site, vistos pelo programa.

### 26. A ida das configurações para o site está publicada, e as chaves foram digitadas pelo dono

- **Estado:** o que este item pedia foi feito na noite de 2026-12-24, e a primeira transmissão (passo 6 da lista do começo desta página) aconteceu na manhã de 2026-12-25. Ele fica aqui com a história.
- **Onde:** os dois repositórios. No programa, o `.env` de exemplo ([`deploy/server.env.example`](../deploy/server.env.example)) já tem só cinco linhas; no site, as telas e as duas rotas (`GET /api/broadcast/settings` e `POST /api/broadcast/youtube-token`).
- **Realidade, em 2026-12-24:** o código dos dois lados está escrito e tem testes, mas **não estava no site de produção**. No contêiner da máquina ele rodou uma vez, numa rodada de teste: imagem construída do código de trabalho, jogo de verdade, um site substituto servindo o plano e RTMP local. Ali o plano foi lido, a partida virou transmissão, e desligar a transmissão no plano a encerrou ([O que foi testado](05-testes/01-o-que-foi-testado.md)). Depois a máquina voltou ao modo de espera, com a imagem de antes.
- **O que mudou no mesmo dia, mais tarde:** o site foi publicado (versão v0.10.92; `GET /api/broadcast/settings` responde `401` sem chave), os plugins foram publicados nos servidores de jogo, e este repositório chegou à `main`: a imagem nova foi publicada e o pipeline a levou à máquina. Naquele momento o contêiner rodava a imagem publicada e esperava, porque ainda não tinha a chave de transmissão.

- **O que faltava, e foi feito na noite de 2026-12-24:** os passos que só o dono do projeto faz: digitar os três valores do YouTube no site, ajustar a aba Transmissão, gerar a chave de transmissão e colá-la na máquina (passos 3a, 3b, 3c e 5 da [lista do começo desta página](#o-que-falta-para-a-primeira-transmissão)). O site entrega um token: o pedido respondeu `200`. O `.env` antigo da máquina (com os três valores do YouTube, as variáveis antigas e a linha `STREAM_GPU=0` do item 23) tinha ficado lá de propósito, com o nome `chaves-do-youtube.env`, até os valores serem digitados no site; **foi apagado**. Um arquivo novo, o `servidor-1.env`, está no lugar dele.
- **O que a produção mostrou em seguida:** entre 20:16 e 20:49 o programa leu o plano do site de produção com a chave de verdade, detectou uma partida, abriu o jogo e pediu a transmissão ao YouTube, que a recusou porque as lives do canal ainda estavam bloqueadas ([O que a produção mostrou](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)).
- **O que faltava, e foi feito em 2026-12-25:** a primeira transmissão de verdade (passo 6). O contêiner da máquina, com as configurações e as chaves no site, foi até o fim: transmissão criada, no ar, renomeada e encerrada ([O que a produção mostrou em 2026-12-25](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)).
- **O risco do meio do caminho:** as duas metades não combinam entre si. Um contêiner novo com o site antigo não transmite; um contêiner antigo com o site novo continua lendo o próprio `.env` e ignora o que for mudado na tela. Desde 2026-12-24 as duas metades estão publicadas e a chave está na máquina: esse risco passou.
- **O passo a passo** está em [Primeira configuração](04-operacao/02-primeira-configuracao.md) e em [Canal do YouTube](04-operacao/03-canal-do-youtube.md).

### 27. O painel de boas-vindas apareceu por cima do jogo numa execução

- **Onde:** `StreamDirector`, na manutenção do estado `Live` ([Diretor da sessão](03-codigo/07-diretor-da-sessao.md)), e os `Stream:Game:ConnectedCommands` (`hidepanel info`, `gameui_hide`, ...).
- **O que apareceu, em 2026-12-24:** numa execução da rodada de contêiner (a primeira abertura do jogo num contêiner novo), o painel de boas-vindas do servidor (MOTD) estava aberto por cima do jogo cerca de 100 s depois de a transmissão começar. O programa tinha mandado `hidepanel info` ao ir ao ar. Em outra execução o painel nunca apareceu.
- **O que mudou:** o programa manda os comandos **a cada verificação** (`CheckInterval`) enquanto o jogo está no servidor, e não só na chegada, na volta de um carregamento ou de uma reconexão. O servidor pode abrir o painel depois de o jogo já estar nele; os comandos repetidos o fecham na verificação seguinte.
- **O que sustenta a correção:** uma execução ruim antes e uma limpa depois (contêiner novo, tela amostrada a cada 5 s por 150 s, sem o painel), mais o teste unitário `TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer`.
- **O limite:** o painel **nunca foi pego abrindo e sendo fechado**. Não houve reprodução. Se ele abre entre duas verificações, fica no ar até a seguinte.
- **O que observar:** a live com um painel por cima do jogo. É a mesma linha de "A live mostra painel, console ou menu", na tabela do fim desta página.

### 28. O contêiner perde a placa de vídeo quando o systemd recarrega as unidades na máquina

- **Onde:** `deploy/docker-compose.yml` (`runtime: nvidia` e `devices:`).
- **O que apareceu, em 2026-12-24:** depois de uma aplicação das regras de firewall da máquina, que faz o systemd recarregar as unidades (`systemctl daemon-reload`), o contêiner que já estava rodando ficou sem a placa de vídeo: `nvidia-smi` dentro dele respondia `Failed to initialize NVML: Unknown Error`, o jogo passou a ser desenhado pelo processador (mais de 700% de CPU, 0% de placa) e congelava ao carregar um mapa. Nada no log do programa aponta para isso. Recriar o contêiner devolveu a placa.
- **O que mudou:** o arquivo do Compose nomeia os dispositivos da placa (`/dev/nvidia0`, `/dev/nvidiactl`, `/dev/nvidia-modeset`, `/dev/nvidia-uvm`, `/dev/nvidia-uvm-tools`). É a saída que a documentação do NVIDIA Container Toolkit dá para esse problema conhecido.
- **O que sustenta a correção:** uma vez. Com os dispositivos nomeados, outra aplicação da máquina recarregou o systemd (uma recarga no journal) e `nvidia-smi` continuou respondendo dentro do contêiner.
- **O limite:** a perda foi vista uma vez e a correção resistiu uma vez. Com o jogo aberto durante a recarga não foi testado.
- **O que mudou na máquina, na noite de 2026-12-24** (fora deste repositório): as unidades do systemd passaram a ser recarregadas **só quando um arquivo de unidade muda** (foi uma recarga que tirou a placa do contêiner); e o Docker passou a esperar, ao iniciar, até 60 s pelos arquivos de dispositivo da placa de vídeo, para o contêiner voltar com a placa depois de um reinício da máquina.
- **O reinício de verdade da máquina, testado em 2026-12-25:** até essa data a espera nunca tinha sido usada, e ninguém tinha visto a máquina reiniciar desde que o Compose passou a nomear os dispositivos (`devices:`). Em 2026-12-25 o dono da máquina a desligou e ligou, e **tudo voltou sozinho**: o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, os dois *runners* ativos ([o registro](05-testes/01-o-que-foi-testado.md#o-reinício-da-máquina)).
- **O que observar:** imagem congelada na live com o programa dizendo que está tudo bem. Conferir com `docker exec <contêiner> nvidia-smi`; se falhar, recriar o contêiner (`docker compose up -d --force-recreate <serviço>`).

### 29. A HUD de casting depende de arquivos de terceiros no volume e até 2026-12-24 só tinha sido testada com bots

- **Onde:** `Stream:Game:StartCommands` e `Stream:Game:ConnectedCommands` ([Diretor da sessão](03-codigo/07-diretor-da-sessao.md)), e duas pastas do volume: `left4dead2/addons` do jogo e `/home/stream/.fonts`.
- **O que é:** a [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), feita por Zeon e publicada na Workshop da Steam por Xbye, com a fonte [Highway Gothic](https://www.dafont.com/highway-gothic.font) de Ash Pikachu. Nenhum dos dois arquivos está neste repositório nem na imagem: são trabalho dos autores e ficam só no volume da máquina. Um volume novo não os tem.
- **O que foi testado, em 2026-12-24:** o jogo real no contêiner, em 1920x1080, num servidor de teste com ZoneMod e a conta registrada como *caster*. A HUD carregou no versus (sem o *caster* o modo não deixa addons carregarem), mostrou os sobreviventes e o placar no topo com o placar aberto (`+score`), ficou com a fonte certa depois de o modo de vídeo ser definido de novo com o placar fechado, e continuou aberta e certa numa troca de câmera, numa troca de mapa e numa reconexão. Na ordem e no intervalo em que o programa manda os comandos, num mapa local, ela abriu certa já no primeiro envio.
- **O que não tinha sido testado até ali:** uma partida de verdade. O servidor de teste só tinha bots sobreviventes: o lado dos infectados da HUD ficou vazio, e o painel do `spechud` com a rodada em andamento não foi visto junto dela.
- **O que a produção mostrou, na noite de 2026-12-24:** numa partida de verdade (2 contra 2, em ZoneMod), um quadro capturado da tela do contêiner mostrou a HUD desenhada certa com jogadores de verdade: o placar dos times, os pontos de distância, a vida dos sobreviventes com os avatares, os infectados com o estado de cada um e a porcentagem do Tank. Na mesma imagem estava o chat de texto dos jogadores (item 10), e, durante o *ready-up*, o painel de *ready-up* do modo de partida cobre a esquerda da imagem. É **um** quadro de **uma** partida.
- **O que continua sem conferência:** a HUD **no ar**. Nenhuma transmissão foi criada nessa noite (o YouTube recusou). Pelo estado registrado abaixo, a HUD estava ligada na máquina quando a primeira live foi ao ar, em 2026-12-25; o relato dessa live não fala da HUD, e esta página não afirma como ela ficou na imagem. O que o relato diz: o painel do *ready-up* cobriu a esquerda da imagem (item 33), e a conta apareceu como sobrevivente, com o placar aberto, no começo (item 31).
- **O que custa:** definir o modo de vídeo de novo pisca a imagem por um instante. Acontece uma vez a cada abertura do jogo, antes de a captura começar; se o jogo fechar e for aberto de novo no meio da transmissão, o pisca vai ao ar.
- **Estado:** ligada na máquina de transmissão desde a noite de 2026-12-24, com a palavra do dono do projeto, para a primeira transmissão de teste (passo 5d da lista do começo desta página). Uma cópia do arquivo da HUD fica guardada no volume, em `/home/stream/hud-pending`. Como ligar e desligar: seção **Uma HUD para quem assiste** do `README.pt.md`.

> 📌 **Os itens 30 a 34 são os defeitos que a primeira live mostrou, em 2026-12-25** ([O que a produção mostrou em 2026-12-25](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)). O estado dos quatro primeiros é o mesmo: corrigido no código em 2026-12-25, com teste unitário ou teste em servidor local, e mesclado na `main` no mesmo dia (pull request #8), com a imagem nova levada à máquina; o plugin 1.4.0 ainda não está nos servidores de jogo, e nada foi **visto numa partida de verdade**. O quinto não foi reproduzido. O que falta está no passo 6b da [lista do começo desta página](#o-que-falta-para-a-primeira-transmissão).

### 30. A imagem da live engasgava

- **Onde:** [`Dockerfile`](../Dockerfile) (`GAME_VIDEO_SETTINGS`) e [`deploy/docker/game.sh`](../deploy/docker/game.sh), que escreve esses valores no `video.txt` do jogo.
- **O que apareceu, em 2026-12-25:** na primeira live a imagem andava aos trancos. A captura rodava a 60 quadros por segundo, mas o jogo desenhava cerca de **17 quadros novos por segundo**: a captura gravava o mesmo quadro várias vezes.
- **Como foi medido:** um pedaço pequeno da tela capturado sem compressão, contando os quadros diferentes do anterior.
- **A causa:** a fila de desenho em várias *threads* do jogo (`mat_queue_mode -1`, a escolha do próprio jogo) por baixo do VirtualGL, no contêiner.
- **O que foi descartado:**

| Suspeito | Por que não é |
|---|---|
| A placa de vídeo | Estava a 13 % de uso |
| Um limite de processador no contêiner | Não há |
| O VirtualGL em si | Um programa de teste em 3D chegou a 285 quadros por segundo em 1080p |

- **O que resolveu, na medição:** `mat_queue_mode 0` (uma *thread* só), posto pelo console do jogo com ele aberto. Os quadros novos foram para 53 a 59 por segundo e ficaram aí. O uso da placa foi de cerca de 18 % para 34 %, com 60 a 61 °C.
- **O que mudou no código:** `+mat_queue_mode 0` entrou em `Stream:Game:Arguments`, no `appsettings.json` da imagem, logo depois do argumento do granulado ([Imagem e scripts](03-codigo/08-imagem-e-scripts.md)).
- **A primeira tentativa:** um par `mat_queue_mode=0` em `GAME_VIDEO_SETTINGS`, para o `stream-game` escrever no `video.txt`. Saiu antes de qualquer publicação: o arquivo da máquina real tem a linha `"setting.mat_queue_mode"`, mas um teste numa cópia do jogo no Windows mostrou que o jogo não obedece ao valor escrito ali (com `0` no arquivo, o console respondeu `-1`; com o argumento, respondeu `0`). O granulado de filme já tinha mostrado o mesmo ([as medições da qualidade](05-testes/01-o-que-foi-testado.md#a-qualidade-do-vídeo-2026-12-24)).
- **O limite:** a imagem nova **não foi construída nem rodada**. O argumento foi conferido na cópia do jogo no Windows, **não** no contêiner Linux, e a medição de 53 a 59 foi com o valor posto pelo console. Um argumento `+comando` é um comando de console executado na abertura, o mesmo caminho. Depois do deploy, confere-se perguntando `mat_queue_mode` ao console do jogo e medindo os quadros novos por segundo.
- **O que isso diz das medições anteriores:** os "60 quadros por segundo" registrados em 2026-12-23 e 2026-12-24 são quadros capturados e codificados. Os "quadros distintos" de 2026-12-24 foram contados no arquivo já codificado, onde uma imagem repetida ainda sai um pouco diferente: não mostram quantos eram quadros novos do jogo. Não se sabe se o jogo já desenhava cerca de 17 naquele dia; na tela, ninguém contou até 2026-12-25.
- **O que observar:** a live aos trancos com a placa de vídeo com folga. Como conferir e o que fazer na hora estão no [Runbook](04-operacao/04-runbook.md#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60).

### 31. A conta de transmissão apareceu como sobrevivente, com o placar aberto, no começo da live

- **Onde:** [`MatchDetector.Observe`](../src/L4D2MatchStream/Matches/MatchDetector.cs) e [`ServerSummary`](../src/L4D2MatchStream/Hub/Models/ServerSummary.cs).
- **O que apareceu, em 2026-12-25:** no começo da primeira live, por cerca de um minuto e meio, a conta de transmissão estava jogando como **sobrevivente**, com o placar aberto na tela.
- **A causa:** o programa entrou no servidor quando ele ainda era o **jogo puro**: o modo de partida não tinha sido carregado. Sem o modo de partida, o plugin da câmera não estava carregado, ninguém pôs a conta entre os espectadores, e o jogo deu a ela um sobrevivente.
- **O que mudou no código:** o detector só conta uma partida quando o estado ao vivo do servidor traz o modo de partida. A condição de `MatchDetector.Observe` ganhou `&& !string.IsNullOrEmpty(live.Server.Configuration)`, e `ServerSummary` ganhou a propriedade `public string? Configuration { get; init; }`, lida do campo `configuration` da resposta do site (por exemplo, `"ZoneMod v2.9.2b"`). Os detalhes estão em [Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md).
- **A consequência, de propósito:** um servidor que nunca carrega um modo de partida **nunca é transmitido**.
- **O que sustenta a correção:** o teste unitário `AServerThatHasNotLoadedItsMatchModeHasNoMatch` (um servidor com 8 humanos e sem modo de partida não tem partida).
- **O limite:** não publicado, e não visto contra o site de verdade. O programa confia no que o site informa: se o `configuration` aparecer antes de os plugins do modo terminarem de carregar, a janela encolhe, mas não some. Leitura do código; não medido.
- **O que observar:** a live começando com a visão de um sobrevivente e o placar aberto.

### 32. A câmera em terceira pessoa olhava para o chão

- **Onde:** o plugin [`l4d2_stream_camera`](03-codigo/09-plugin-stream-camera.md), versão 1.4.0.
- **O que apareceu, em 2026-12-25:** na primeira live, com o plugin 1.3.0, a câmera em terceira pessoa olhava para o chão e não acompanhava o jogador.
- **A causa:** em terceira pessoa o jogo desenha a câmera **para onde o próprio espectador olha**, e ninguém mexe o mouse da conta de transmissão. A câmera ficava com o último ângulo que tinha.
- **O que mudou no plugin (1.4.0):** a cada quadro do servidor (`OnGameFrame`, que chama `StayBehind`), o plugin define os ângulos de visão da conta: atrás do jogador observado, virando com ele de forma suave (`FOLLOW_SPEED`), com uma inclinação fixa para baixo. A inclinação vem da ConVar nova `stream_camera_third_person_pitch` (10 graus por padrão; `0` olha reto). Quando a câmera troca de jogador, ela vai para trás do novo de uma vez.
- **O que sustenta a correção:** teste em 2026-12-25 num servidor local com bots, um jogador real como conta de transmissão, no jogo puro e em ZoneMod: a câmera ficou atrás do jogador, na inclinação configurada.
- **O limite:** o plugin 1.4.0 **não está nos servidores de jogo**, que continuam com o 1.3.0. Com jogadores de verdade nos dois times, não foi visto.
- **O que observar:** em terceira pessoa (o foco no Tank, por exemplo), a imagem mostrando o chão em vez do jogador.

### 33. O painel do ready-up cobria a esquerda da imagem

- **Onde:** o plugin `l4d2_stream_camera`, versão 1.4.0, e o plugin de *ready-up* do modo de partida.
- **O que apareceu:** durante o *ready-up*, o painel do modo de partida cobre a esquerda da tela da conta. Tinha sido visto num quadro capturado na noite de 2026-12-24 (itens 10 e 29), e **foi ao ar** na primeira live, em 2026-12-25.
- **O que mudou no plugin (1.4.0):** uma ConVar nova, `stream_camera_hide_ready_panel` (1 por padrão). Enquanto o *ready-up* está acontecendo, o plugin chama `ToggleReadyPanel(false, client)`, do plugin de *ready-up*, para as contas de transmissão. Só faz isso quando a biblioteca `readyup` está carregada.
- **De onde vem o contrato:** o arquivo `readyup.inc` foi copiado como está para `plugins/left4dead2/addons/sourcemod/scripting/include/`, ao lado do `caster_system.inc`. Os autores são CanadaRox e Target; vem do MoYu_Server_Stupid_Plugins, distribuído com o L4D2-Competitive-Rework, sob a licença GPL-3.0.
- **O que sustenta a correção:** teste em 2026-12-25 num servidor local em ZoneMod: com a ConVar em `0` o painel apareceu; com `1`, sumiu.
- **O limite:** o mesmo do item 32: o plugin 1.4.0 não está nos servidores de jogo, e não foi visto numa partida de verdade.
- **O que observar:** um painel com a lista dos jogadores e quem está pronto, na esquerda da live, antes de a rodada começar.

### 34. Partes do mapa faltando em terceira pessoa

- **O que apareceu, em 2026-12-25:** na primeira live, com a câmera em terceira pessoa, partes do mapa não eram desenhadas.
- **Estado:** **não reproduzido.** O que segue é uma **hipótese**, não uma causa provada.
- **A hipótese:** o jogo só desenha as áreas do mapa que o jogador observado pode ver. A câmera antiga, solta, olhando para onde a conta "olhava" (item 32), enxergava áreas que o jogador observado não vê, e essas áreas ficavam sem desenho. Com a câmera nova atrás do jogador, isso deixaria de acontecer.
- **O teste feito, em 2026-12-25:** num servidor local, bots atravessaram o primeiro mapa de Dark Carnival, o motel incluído, com a câmera 1.4.0 em terceira pessoa atrás do jogador. Foram 50 pares de capturas de tela, com o jogo pausado: em cada par, uma com o jogo escondendo as áreas como sempre e outra com todas as áreas desenhadas (`r_portalsopenall 1`). **Nenhuma diferença em nenhum par.**
- **O que o teste prova, e o que não prova:** prova que, nesse mapa e com a câmera nova, nada faltou. **Não prova** que a causa na live era o ângulo solto da câmera antiga: o defeito não foi reproduzido nem com a câmera antiga.
- **O que fazer:** conferir na próxima live de verdade, com o plugin 1.4.0 já nos servidores de jogo. Se partes do mapa faltarem de novo, a hipótese está errada.
- **O que observar:** em terceira pessoa, pedaços do cenário sumindo (paredes, salas, o céu aparecendo onde não devia).

---

## Riscos vistos na leitura do código (não testados)

Estes pontos saíram da leitura linha a linha do programa, feita em 2026-12-23 para escrever as páginas de [código](03-codigo/README.md). Naquele dia, **nenhum tinha sido observado acontecendo**: eram caminhos que o código permitia e que os testes não cobriam. Estavam aqui para virar correção ou teste, na ordem em que mais podiam doer.

Em 2026-12-24, **quatro viraram correção**, um foi corrigido pela metade e um em parte; quatro continuam abertos. A coluna "Estado" diz qual é qual; a descrição de cada risco ficou como era, para se entender o que foi corrigido.

| # | Risco | Onde | O que acontecia (ou acontece) | Estado em 2026-12-24 | Página que explica |
|---|---|---|---|---|---|
| A | Tempo limite do YouTube derruba o programa | `YouTubeBroadcastService`, `StreamWorker` | Uma chamada HTTP que estoura o tempo (100 s) vira `TaskCanceledException`, que não é tratada como erro de rede. O filtro do `StreamWorker` deixava passar e o host encerrava. No contêiner o programa reiniciava sozinho (`restart: unless-stopped`), mas a sessão era cortada | ✅ **Corrigido.** O `StreamWorker` só deixa passar o cancelamento do próprio desligamento; o resto é registrado e tentado de novo. Uma live que demora a encerrar não segura a próxima. Há um teste para cada caso. **Mudou de forma na revisão de organização:** o tempo limite do YouTube passou a 30 s, e o `YouTubeBroadcastService` apanha a demora e lança `HttpRequestException` no lugar, de modo que o diretor e o diário do título tratam um tipo só de falha. O filtro do `StreamWorker` continua como rede de segurança, mas deixou de ter um teste que faça um cancelamento chegar até ele: os testes de hoje são `AnAnswerThatTakesTooLongFailsAsARefusedOne` (no serviço) e `ABroadcastThatYouTubeRefusesToCreateIsTriedAgain` (no laço). A segunda revisão do mesmo dia acrescentou o outro lado, no serviço: `ARequestCancelledByTheProgramStaysACancellation` prova que só a resposta que demora vira uma recusa, e que um pedido cancelado pelo próprio programa (a parada) continua sendo um cancelamento | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md), [Inicialização](03-codigo/01-inicializacao-e-configuracao.md#o-filtro-do-catch-uma-correção-de-2026-12-24) |
| B | A tarefa do publicador não tem vigia | `DelayedPublisher` | Uma exceção que não seja cancelamento nem erro de escrita (por exemplo, um segmento apagado antes de ser lido) encerrava a tarefa em silêncio. No fim da partida, a parada relançava a exceção a cada passo e o diretor ficava preso até o contêiner reiniciar | ✅ **Corrigido.** O publicador registra o erro (`A part of what was captured could not be sent and was left out.`), deixa aquele segmento de fora, espera e segue com o próximo. Há um teste | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| C | Entrar no ar não é atômico | `StreamDirector` | Se a ligação com a chave ou o início da captura falha depois de a transmissão ser criada, cada nova tentativa (a cada 15 s) cria outra transmissão no canal, que fica órfã | ⚠️ **Corrigido pela metade.** Captura ou envio que falham ao iniciar: a tentativa seguinte reaproveita a transmissão, e a partida que acaba nesse estado a encerra (dois testes). A falha **na ligação com a chave**, dentro do serviço do YouTube, continua criando outra transmissão (item 15), agora uma por minuto e não mais uma a cada 15 s | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md#uma-transmissão-por-partida) |
| D | Jogo aberto mas sem conectar | `StreamDirector` | Com o processo vivo e fora do servidor, o programa só manda `connect` a cada `JoinTimeout`; não reabre o jogo | **Aberto.** O que mudou por perto: um jogo que está só **carregando** um mapa deixou de receber `connect` | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |
| E | Parar o contêiner pode não encerrar a transmissão | `StreamDirector`, Compose | O desligamento limpo pode levar cerca de 30 s e o Docker mata o contêiner em 10 s por padrão; o Compose não definia `stop_grace_period` | ✅ **Corrigido.** `stop_grace_period: 45s` no Compose. Medido com destino RTMP: 3,7 s, código de saída 0. Com o YouTube: não medido | [Imagem e scripts](03-codigo/08-imagem-e-scripts.md#o-prazo-da-parada) |
| F | Configuração não é validada | `Program.cs`, classes de `Settings` | Endereço do site vazio só dá erro quando a partida começa; uma chave com o nome errado é ignorada; `Kind` `Rtmp` sem `RtmpUrl` vira tentativa sem fim | **Aberto.** Dois valores passaram a ser ajustados em vez de aceitos como vêm: o atraso (sempre entre 1 e 15 min) e o título (sem `<` e `>`, até 100 caracteres). Os jogadores, os tempos, o atraso e o molde do título saíram da configuração do programa: quem os valida agora é a tela do site, que recusa um valor fora da faixa. **Na revisão de organização** entraram a primeira validação na partida e mais um ajuste: o programa **não inicia** se `Stream:Hub:Url` não for `https` (ou `http` desta máquina, ou com `Stream:Hub:AllowHttp`), o que também pega o endereço vazio; e o vídeo do plano é trazido para dentro de limites. A segunda revisão apertou a regra: um endereço desta máquina com outro esquema (`ftp://localhost`) passava por ela, e o programa iniciava só para falhar a cada pedido; agora não passa. As duas revisões estão publicadas desde a noite de 2026-12-24. Uma chave com o nome errado e `Kind` `Rtmp` sem `RtmpUrl` continuam como eram | [Inicialização](03-codigo/01-inicializacao-e-configuracao.md) |
| G | Busca da chave de stream | `YouTubeBroadcastService` | Só a primeira página (50 chaves) é lida | **Aberto** | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| H | Escrita no publicador sem tempo limite | `DelayedPublisher` | Uma conexão RTMP que trava sem fechar não é percebida | **Aberto** | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| I | Chave de stream e token à vista dentro do contêiner | `DelayedPublisher`, `entrypoint.sh` | A chave vai como argumento do `ffmpeg` (aparece na lista de processos do contêiner), e a Steam e o jogo herdavam as variáveis de ambiente do contêiner, entre elas o *refresh token* | ⚠️ **Corrigido em parte.** A Steam e o jogo não recebem mais as variáveis `Stream__*` nem o `VNC_PASSWORD` (medido: 0 variáveis), e a chave não aparece mais no log (medido: 0 ocorrências). A chave **continua** como argumento do `ffmpeg`, visível na lista de processos do contêiner. O *refresh token* saiu do contêiner de vez em 2026-12-24 (item 25); no lugar dele, o ambiente do programa tem a chave de transmissão. **O que a medição não cobre:** o primeiro processo do contêiner (`tini`) guarda o ambiente original, com `VNC_PASSWORD` e as `Stream__*`, e a Steam e o jogo podem lê-lo em `/proc/1/environ` (item 3). Aberto | [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md), [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) |
| J | Os comandos pós-conexão saem um passo depois da captura | `StreamDirector` | Os primeiros segundos gravados podiam ir ao ar com o painel de boas-vindas do servidor na frente | ✅ **Corrigido.** Os comandos são enviados antes de a transmissão ser criada e de a captura começar, e de novo a cada mapa carregado. Na segunda rodada, o primeiro quadro capturado já era do jogo | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |

Em resumo: **corrigidos** A, B, E e J; **pela metade ou em parte** C e I; **abertos** D, F, G e H.

Dois riscos que não estavam nesta lista também foram corrigidos em 2026-12-24, porque só apareceram depois:

| Risco | O que acontecia | Correção |
|---|---|---|
| A transmissão começava durante o carregamento do mapa | O programa tomava o `hostname:` do `status` por "pronto"; a live começava na tela de carregamento, e os comandos enviados ali podiam deixar a imagem preta pela partida inteira | O programa pergunta também `getpos` e só vai ao ar com uma posição ([Cliente do jogo](03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)) |
| O segmento em envio se perdia quando o destino caía | Fechar o `ffmpeg` que tinha acabado de falhar levantava outro erro, fora do trecho que trata a queda | Fechar um envio já quebrado não é mais um erro; o segmento é enviado de novo ([Atraso e publicação](03-codigo/05-atraso-e-publicacao.md)) |

> ⚠️ **Atenção.** Em 2026-12-23, o item A era o único que tinha sido reproduzido, e fora do projeto: um programa à parte, com o mesmo filtro de exceções do `StreamWorker`, encerrou o host ao receber um `TaskCanceledException`. Os demais eram leitura do código. As correções feitas no programa têm testes unitários; as de E, I e J foram vistas na máquina real. Nenhuma foi vista contra o YouTube.

### Um defeito visto em produção em 2026-12-24, ainda não corrigido

Este não saiu da leitura do código: apareceu no log, **uma vez**, na primeira noite em que o programa rodou contra uma partida de verdade ([O que a produção mostrou](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). Não é um dos dez riscos de A a J.

> 📌 **O título desta seção ficou como era**, porque outras páginas apontam para ele. O defeito foi **corrigido no código em 2026-12-25**, com teste unitário. A correção **ainda não foi publicada**: a máquina roda a imagem de 2026-12-24, que ainda tem o defeito.

| | |
|---|---|
| O que apareceu | Às 20:35 de 2026-12-24, o log mostrou `The game did not join the server in time and will be started again.`, e o programa fechou o jogo e o abriu de novo. O jogo **já tinha entrado** no servidor |
| Em que situação | O YouTube estava recusando a criação da transmissão (`403 livePermissionBlocked`), uma tentativa por minuto, e o servidor trocou de mapa |
| Por quê (no código publicado) | Enquanto a criação falha, o diretor continua no estado `Starting`. O prazo de `Stream:Game:StartTimeout` (3 minutos) é marcado uma vez, quando o jogo é aberto, e não é renovado. Depois que ele passa, `StartingAsync` reinicia o jogo em qualquer verificação que não o encontre em `Playing`; durante uma troca de mapa o jogo fica carregando, e isso basta |
| Quando **não** acontece | Com o YouTube aceitando a criação: o estado sai de `Starting` para `Live`, onde um jogo que está carregando outro mapa não é reiniciado |
| O que custa | Um reinício do jogo sem necessidade, quando uma verificação cai numa troca de mapa enquanto a criação da transmissão está sendo recusada. Nada vai ao ar nesse estado: ainda não há transmissão |
| A correção, em 2026-12-25 | Em `StartingAsync`, um jogo que está em `Playing` **renova o prazo**: `deadline = now + gameSettings.StartTimeout;`, logo antes de chamar `GoLiveAsync`. Uma transmissão recusada, ou um mapa que carrega no meio das recusas, deixou de contar como "o jogo nunca entrou". O prazo volta a valer inteiro a partir da última verificação em que o jogo estava no servidor |
| O teste | `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` (`StreamDirectorTests`): o jogo entra, o YouTube falso recusa a criação por mais de 3 minutos, o jogo passa a carregar um mapa, e o teste confere que ele não foi fechado nem aberto de novo e que o diretor continua em `Starting` |
| Estado | Visto uma vez, em 2026-12-24. **Corrigido no código em 2026-12-25, com teste unitário; ainda não publicado** (sem imagem nova) e não visto em produção. Na live de 2026-12-25 o YouTube aceitou a criação, e esse caminho não foi percorrido |
| Onde | [`StreamDirector.StartingAsync` e `GoLiveAsync`](../src/L4D2MatchStream/Sessions/StreamDirector.cs); a máquina de estados está em [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) |


## O que o projeto garante, e o que não

| Garante | Não garante | Quem cobre a lacuna |
|---|---|---|
| Nenhum segmento é enviado antes do atraso depois de ficar pronto (regra testada; 63 s medidos) | Que ninguém veja a partida ao vivo por outro caminho: tela remota, pasta de buffer, espectador no servidor | Quem opera: desligar a tela remota; restringir o acesso à máquina |
| A live continua até o último segmento capturado sair (visto no teste) | Que o último minuto saia se o contêiner for parado ou o envio emperrar além do prazo | Quem opera: não parar o contêiner durante uma partida. O deploy por pipeline espera sozinho |
| A live só começa com o mapa carregado (testes unitários; visto na máquina real) | Que uma tela de carregamento nunca apareça: numa troca de mapa durante a transmissão ela aparece | — |
| O atraso fica entre 1 e 15 minutos: o site só aceita de 60 a 900 s, e o programa confere de novo (testes unitários; 90 s vistos na máquina real, quando o atraso ainda vinha pela API pública) | Que quem administra o servidor no site escolha um atraso sensato dentro desses limites | Quem administra o site |
| O título e a descrição não contam um resultado antes de o vídeo mostrá-lo (testes unitários; visto com um site de mentira) | Que o placar esteja em dia; que o YouTube aceite **toda** mudança (aceitou a do nome da campanha, na live de 2026-12-25; o placar e a descrição não foram relatados) | As próximas lives |
| A conta não é expulsa por `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` nem pelo `sm_kickspecs` (testado em servidor local) | Proteção contra root, contra o console do servidor e contra a votação nativa num servidor que a deixe ligada | Os donos do servidor: quem tem root sabe o que a conta é; manter `sv_vote_issue_kick_allowed 0` |
| A conta não entra na fila, não conta como "esperando vaga", não é movida pelos plugins ajustados | Que um plugin novo ou atualizado a ignore também | Quem mantém os servidores: rever cada plugin novo que conta, move ou expulsa jogadores |
| O jogo é reaberto ou reconectado sozinho se cair; a captura é reiniciada se travar (testes unitários) | Que isso funcione igual na máquina real: só o caminho feliz foi visto lá | Um teste longo, ainda por fazer |
| Uma partida é detectada com histerese: nem falsos começos, nem cortes por oscilação (testes unitários) | Que seja uma partida competitiva; que o site esteja no ar | O site; a escolha de "Jogadores necessários para transmitir" |
| Um servidor sem modo de partida carregado não é transmitido (teste unitário; do código de 2026-12-25, **ainda não publicado**) | Que o site informe o modo de partida certo, na hora certa; que os plugins do modo já estejam carregados quando a conta entra | O site; a próxima live de verdade |
| A imagem não leva o jogo, conta, senha nem token | Que os segredos estejam protegidos **dentro** do contêiner em execução | Quem opera: `.env` com acesso restrito; credenciais só para este uso |
| O *refresh token* e o *client secret* do canal não ficam na máquina que transmite (desenho; testes do site) | Que quem tem a chave de transmissão não consiga um token de acesso ao canal (item 25) | Quem opera: `.env` restrito; gerar outra chave na suspeita |
| A Steam e o jogo não recebem os segredos no ambiente, e a chave de stream não vai para o log (medido na máquina real) | Que nenhum processo do contêiner consiga chegar a eles por outro caminho: o ambiente do primeiro processo (`/proc/1/environ`) e o do programa continuam com a chave de transmissão, e a chave de stream continua na lista de processos (item 3) | Idem |
| A chave de transmissão só é enviada a um site `https`: com outro endereço o programa não inicia (teste unitário da regra; da revisão de organização, publicada na noite de 2026-12-24) | Que o endereço seja o do site **certo**; e nada disso vale com `Stream:Hub:AllowHttp` ligado ou com um endereço `http` desta máquina | Quem opera: conferir o `.env`; `AllowHttp` só em teste |
| O vídeo pedido pelo site fica entre 640x360 e 3840x2160, 15 e 60 quadros por segundo, 500 e 51.000 kbps (teste unitário; da revisão de organização, publicada na noite de 2026-12-24) | Que a máquina aguente o vídeo escolhido dentro desses limites; que o tamanho caiba na tela do contêiner (o limite vai a 3840x2160 e a tela tem 1920x1080 por padrão; o site só manda 1280x720 ou 1920x1080, item 8) | Quem administra o site; as medições de [O que foi testado](05-testes/01-o-que-foi-testado.md#a-qualidade-do-vídeo-2026-12-24) |
| O endereço que vai para o jogo é sempre um `host:porta`, que não começa por hífen (testes unitários) | Que seja o endereço **certo**: o site decide para onde a conta vai | Quem administra o site |
| O `.smx` versionado é o resultado do fonte (pipeline) | Que o servidor de jogo esteja com esse `.smx`, e com os plugins na lista do modo de partida | Quem instala no servidor |
| A criação e o encerramento da live seguem o que a API documenta (testes unitários das requisições; **visto contra o YouTube real uma vez**, na live de 2026-12-25) | Que funcione sempre: uma recusa ou uma demora do YouTube no meio de uma live nunca foi vista | As próximas lives; para um teste, a transmissão **Privada** no site |
| A tela remota só liga com senha e só responde em `127.0.0.1` | Sigilo do tráfego do VNC; uma senha forte (máximo de 8 caracteres) | O túnel SSH; desligar depois do uso |

## O que observar em produção

| Sinal | Onde ver | O que provavelmente é |
|---|---|---|
| Nenhuma linha `A match started on...` com o servidor cheio | `docker compose logs servidor-1` | O site não responde; a chave de transmissão é recusada (`The site answered Unauthorized for ...api/broadcast/settings`); a transmissão está **desligada** na aba **Transmissão** do servidor (ela nasce desligada, e é o freio da fase de preparação); ou "Jogadores necessários para transmitir" está acima do que há no servidor. Com o código de 2026-12-25 (ainda não publicado), também: o servidor não tem um modo de partida carregado, ou o site não o informa (item 31) |
| `The game did not join the server in time...` a cada 3 min | Log do programa | O jogo não abre ou não conecta: Steam deslogada, runtime ausente, versão do jogo, servidor cheio ou com senha. Ver o `game.log` |
| `The game did not join the server in time...` uma vez, numa troca de mapa, com `The broadcast step failed and will be tried again.` se repetindo antes | Log do programa | O defeito visto em 2026-12-24: a criação da transmissão está sendo recusada há mais de 3 minutos, e a troca de mapa fez o programa reiniciar o jogo ([o defeito](#um-defeito-visto-em-produção-em-2026-12-24-ainda-não-corrigido)). O problema a resolver é a recusa, não o jogo. Corrigido no código em 2026-12-25; enquanto a imagem nova não for publicada, ainda pode aparecer |
| A live aos trancos, com a placa de vídeo com folga (13 % de uso, no dia) | O canal; `nvidia-smi` na máquina | O jogo desenhando poucos quadros novos por segundo, com a captura a 60: `mat_queue_mode` fora de `0` (item 30). Visto na live de 2026-12-25 |
| A live começa com a visão de um sobrevivente e o placar aberto | O canal | A conta entrou antes de o modo de partida carregar e recebeu um sobrevivente (item 31). Visto na live de 2026-12-25 |
| Em terceira pessoa, a live mostra o chão em vez do jogador | O canal | O plugin da câmera nos servidores de jogo ainda é o 1.3.0 (item 32) |
| Um painel com a lista dos jogadores na esquerda da live, antes de a rodada começar | O canal | O painel do *ready-up*: plugin da câmera 1.3.0, ou `stream_camera_hide_ready_panel` em `0` (item 33) |
| Em terceira pessoa, pedaços do cenário somem | O canal | Não reproduzido; a hipótese está no item 34. Se aparecer com o plugin 1.4.0, anotar o mapa e o lugar |
| `The game is not on the server. Joining ... again.` repetido | Log do programa | A conta está sendo tirada do servidor (item 4) ou o jogo está caindo |
| `The capture was started.` várias vezes na mesma partida | Log do programa | A captura trava e é reiniciada; cada vez é um corte na live |
| `The stream stopped taking data...` repetido | Log do programa | O envio não chega ao destino: rede, chave errada, live encerrada do outro lado. A fila está crescendo (item 9) |
| `The broadcast step failed and will be tried again.` | Log do programa, com a exceção | Em geral o YouTube recusando (item 7); a mensagem traz o código e a resposta. Com `The site gave no access to YouTube.`, foi o **site** que não entregou o token: a linha anterior do log (`The site answered ...`) diz se foi `Unauthorized` (a chave), `Conflict` (faltam as chaves do YouTube no site) ou `BadGateway` (o Google recusou) |
| Processador alto e placa de vídeo parada durante uma partida | `nvidia-smi` e `top` na máquina | O jogo está desenhando por software: `STREAM_GPU`, VirtualGL ou as bibliotecas de 32 bits do driver |
| Disco enchendo | `df -h` na máquina | A fila (item 9) ou logs |
| A live no ar, mas parada num jogador ou em câmera livre | O canal | O plugin da câmera não reconhece a conta: conta errada (item 13), plugin fora da lista do modo, ou conta não cadastrada no site |
| A live mostra painel, console ou menu | O canal | Os comandos de conexão não foram aceitos (`The console of the game did not take the commands`), o jogo saiu do servidor, ou o servidor abriu o painel depois da chegada (item 27; os comandos repetidos devem fechá-lo na verificação seguinte) |
| `The game is not on the server. Joining ... again.` a cada 47 s, mais ou menos, com o jogo aberto | Log do programa; `hl2_linux` acima de 200% de processador | `STREAM_GPU=0` no `.env`: o jogo está sendo desenhado sem a placa (item 23) |
| Duas lives para a mesma partida | O canal | O site ficou fora mais que o tempo de terminar (item 8), o contêiner reiniciou (item 14) ou a ligação com a chave falhou (item 15) |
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
> dotnet test --filter "Name=NothingStartsWhileTheSiteGivesNoPlan"                # item 8: sem plano, nada começa
> dotnet test --filter "Name=ABroadcastThatCannotSendWhatIsLeftEndsAfterTheGrace" # item 9: o prazo só existe no fim
> dotnet test --filter "Name=StoppingClosesTheGameTheCaptureAndTheBroadcast"      # item 11
> ```
>
> Cada um deve terminar com `Passed: 1`. (O segundo não foi rodado para esta página.) Abra o teste em [`tests/L4D2MatchStream.Tests`](../tests/L4D2MatchStream.Tests) e leia o que ele afirma: é a especificação do comportamento.

## ✅ Autoavaliação

1. Por que as três opções de `security_opt` existem, e o que continua protegendo a máquina?
   <details><summary>Resposta</summary>Porque a Steam nova precisa criar <i>user namespaces</i>, e o Ubuntu 24.04 mais o perfil padrão do Docker bloqueiam isso. Continuam valendo: o contêiner não é <code>privileged</code>, não tem capacidades extras, roda como o usuário <code>stream</code> e só publica uma porta, em <code>127.0.0.1</code>.</details>
2. Quem tem o refresh token do YouTube no ambiente? E a chave de transmissão?
   <details><summary>Resposta</summary>O refresh token, ninguém na máquina: desde 2026-12-24 ele mora só no site, criptografado. A chave de transmissão está no ambiente do programa e no do primeiro processo do contêiner (<code>tini</code>), que guarda o ambiente original. A Steam e o jogo são iniciados sem as variáveis <code>Stream__*</code> (medido com as variáveis de então: 0 em cada um), mas, por rodarem com o mesmo usuário, poderiam ler o ambiente desses dois processos em <code>/proc</code>: não herdar não é o mesmo que não alcançar. Fora do contêiner, quem está no grupo <code>docker</code> continua vendo as variáveis pelo <code>docker inspect</code>, e quem lê o <code>.env</code> as lê direto.</details>
3. Um admin com imunidade 50 tenta <code>sm_kick</code> na conta. E um admin root?
   <details><summary>Resposta</summary>O primeiro recebe "You cannot target this player" (testado). O root consegue: por desenho do SourceMod, root não é barrado por imunidade. O console do servidor também consegue.</details>
4. O envio para o YouTube cai por uma hora no meio de uma partida. O que acontece com o disco?
   <details><summary>Resposta</summary>A captura continua e a fila cresce cerca de 46 MB por minuto, uns 2,8 GB na hora. Em <code>Live</code> não há limite nem prazo. (Lido do código; não provocado na máquina real.)</details>
5. Cite três coisas que podem aparecer na live e não são o jogo em andamento.
   <details><summary>Resposta</summary>Telas de carregamento numa troca de mapa e o menu durante uma reconexão; a tela vazia, uma janela da Steam ou uma caixa de erro se o jogo fechar; e, no som, o chat de voz dos times. O painel de boas-vindas e o console nos primeiros segundos saíram da lista em 2026-12-24: os comandos vão antes de a captura começar.</details>
6. O que significa, nesta wiki, dizer que a integração com o YouTube "tem testes" mas "não foi testada"?
   <details><summary>Resposta</summary>Há 13 testes unitários que conferem as requisições que o programa monta, contra respostas inventadas. Era a situação até 2026-12-24: do serviço real o programa só tinha recebido recusas (31 pedidos de criação negados, com as lives do canal ainda bloqueadas). Na manhã de 2026-12-25 a primeira live foi criada, ligada, posta no ar, renomeada e encerrada: o caminho que dá certo foi visto uma vez. O que os testes continuam sem provar, e a produção ainda não mostrou: o YouTube recusando ou demorando no meio de uma live, e duas lives ao mesmo tempo.</details>
7. A live está no ar, mas a câmera não troca de jogador. Qual é a primeira hipótese?
   <details><summary>Resposta</summary>O plugin da câmera não reconhece a conta: a conta logada no volume não é a cadastrada no site para aquele servidor, o <code>l4d2_broadcast_accounts</code> não está na lista de plugins do modo de partida, ou o campo "Conta de transmissão" está vazio.</details>
8. Dos dez riscos de A a J, quais continuam abertos?
   <details><summary>Resposta</summary>D (jogo aberto e sem conectar não é reaberto), F (a configuração não é validada), G (só a primeira página de chaves de stream é lida) e H (escrita no envio sem tempo limite). C ficou pela metade: a falha na ligação com a chave ainda cria outra transmissão. I ficou em parte: a chave ainda aparece na lista de processos do contêiner.</details>
9. Por que um runner próprio num repositório público é um risco, e qual é a proteção que não pode falhar?
   <details><summary>Resposta</summary>Porque ele executa na sua máquina o que um workflow mandar, e um pull request de qualquer pessoa pode trazer um workflow. A regra de aprovação para colaboradores externos garante que nada roda sem um clique seu; a proteção que não pode falhar é ler o pull request antes desse clique.</details>
10. Alguém copiou o `.env` da máquina de transmissão. O que essa pessoa consegue, e como você corta?
   <details><summary>Resposta</summary>Com a chave de transmissão, ela consegue ler as configurações da transmissão daquele servidor e pedir ao site tokens de acesso ao canal, de cerca de uma hora cada, enquanto a chave valer. Ela não leva o refresh token. O corte é gerar outra chave na aba <b>Chave de transmissão</b> do servidor, no site, e pôr a nova no <code>.env</code>. Se o <code>.env</code> ainda tinha os três valores antigos do YouTube, é preciso também revogar o acesso na conta Google.</details>
11. O programa reinicia no meio de uma partida, e o site está fora do ar. O que acontece?
   <details><summary>Resposta</summary>Nada começa: sem nunca ter lido um plano de transmissão, o programa não sabe nem qual servidor perguntar. Ele pede o plano de novo a cada 10 s; quando o site volta, vale a regra normal, e a partida que ainda estiver acontecendo ganha uma transmissão nova. (Lido do código e dos testes unitários.)</details>

📚 [Docker: opções de segurança do `docker run`](https://docs.docker.com/engine/containers/run/#security-configuration) · [Docker: perfil seccomp padrão](https://docs.docker.com/engine/security/seccomp/) · [Ubuntu 24.04: restrição de user namespaces sem privilégio](https://ubuntu.com/blog/ubuntu-23-10-restricted-unprivileged-user-namespaces) · [SourceMod: imunidade de admins](https://wiki.alliedmods.net/Adding_Admins_(SourceMod)#Immunity) · [YouTube Data API: cotas](https://developers.google.com/youtube/v3/getting-started#quota)
