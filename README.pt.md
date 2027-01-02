# L4D2 Match Stream

🌐 [English](README.md) | **Português** | [Español](README.es.md)

[![Build and publish](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml)
[![Plugins](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml)

> [!WARNING]
> **Experimental.** Este projeto ainda está sendo construído. Ele transmite as partidas de uma comunidade desde 2026-12-25, mas partes dele nunca foram testadas (veja [O que foi verificado](#o-que-foi-verificado)), e as configurações, os nomes dos arquivos e a forma de instalar ainda podem mudar. Ainda não conte com ele.

Transmite as partidas de um servidor de Left 4 Dead 2 para o YouTube de dentro do jogo, sem nenhuma pessoa operando. Um programa acompanha o servidor, abre o jogo quando uma partida começa, entra como espectador, captura a tela e a envia para o YouTube **com pelo menos um minuto de atraso**, para que a transmissão não possa ser usada para ver onde o outro time está.

## Conteúdo

- [Como funciona](#como-funciona)
- [O que há neste repositório](#o-que-há-neste-repositório)
- [Do que você precisa](#do-que-você-precisa)
- [A imagem do contêiner](#a-imagem-do-contêiner)
- [Instalação](#instalação)
- [Atualização](#atualização)
- [Configurações](#configurações)
- [O plugin](#o-plugin)
- [Desenvolvimento](#desenvolvimento)
- [O que foi verificado](#o-que-foi-verificado)
- [Créditos](#créditos)
- [Licença](#licença)

## Como funciona

```
L4D2 PlayStats Hub ──(há uma partida?)──► L4D2 Match Stream ──(vídeo com atraso)──► YouTube
                                               │
                                               ▼
                                      Left 4 Dead 2 (espectador)
                                               ▲
                                               │ qual jogador assistir
                            servidor de jogo + plugin l4d2_stream_camera
```

1. O programa pergunta ao [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub), com a chave de transmissão de um servidor de jogo, como esse servidor é transmitido (`GET /api/broadcast/settings`), e depois pede o estado ao vivo do servidor (`GET /api/v1/servers/{publicId}`).
2. Quando a transmissão está ligada e o servidor tem um modo de partida carregado e jogadores humanos suficientes por tempo suficiente, o programa inicia o jogo com uma conta Steam usada só para transmitir e conecta ao servidor.
3. No servidor de jogo, o plugin `l4d2_stream_camera` move essa conta para os espectadores e alterna a câmera dela entre os jogadores: um sobrevivente em primeira ou terceira pessoa, um infectado sempre em terceira pessoa (em terceira pessoa ele mantém a câmera atrás do jogador, virando com ele). Ninguém no servidor escolhe quem ela mostra. Quando um modo de partida com o sistema de casters está carregado (o ZoneMod e os outros), o plugin também registra a conta como caster, como o `!cast` faz, e a reconecta uma vez, para que os addons da transmissão (um HUD, por exemplo) carreguem e o `!kickspecs` a deixe no servidor. Desde a versão 1.5.2, o plugin só faz esse registro 10 segundos depois de o jogo da conta estar ativo no servidor, e o programa só começa a transmissão quando o jogo já desenha a partida (a conta ativa na lista de jogadores e a posição da câmera mudando).
4. O `ffmpeg` captura a tela e o som em pedaços curtos no disco.
5. Cada pedaço espera o atraso definido no hub (um minuto no mínimo) e então é enviado ao YouTube. A transmissão no YouTube é criada quando a partida começa e encerrada quando o último pedaço é enviado. Enquanto o YouTube exibe a transmissão, o programa diz ao hub qual vídeo está no ar (`PUT /api/broadcast/on-air`, com a chave de transmissão, repetido enquanto a transmissão dura) e, no fim, que ela saiu do ar (`DELETE /api/broadcast/on-air`), para que o hub mostre o vídeo na página ao vivo do servidor. Quando o YouTube diz pela primeira vez que a transmissão está no ar, o programa também pede a ele que o vídeo possa tocar em outros sites (incorporação), de novo a cada aviso até o YouTube aceitar, cinco vezes no máximo: uma transmissão criada pela API nasceu com a incorporação desligada, e aí o hub mostra uma imagem da transmissão com o caminho para o YouTube, em vez do vídeo.
6. Quando a partida termina, o jogo é fechado.

Um contêiner transmite um servidor de jogo. Dois servidores precisam de dois contêineres e duas contas Steam. Eles podem compartilhar um canal do YouTube: o YouTube permite várias transmissões ao mesmo tempo em um canal (10 no máximo, e 3 para cada chave de stream), então cada contêiner cria a própria transmissão e usa a própria chave de stream, que tem como nome o identificador público do servidor de jogo dele. Duas transmissões ao mesmo tempo em um canal foram testadas em 2026-12-26, com um jogador em cada servidor; duas partidas cheias ao mesmo tempo, por horas, ainda não foram vistas.

## O que há neste repositório

| Pasta | O que tem |
| --- | --- |
| `src/L4D2MatchStream` | O programa (worker .NET 11). |
| `tests/L4D2MatchStream.Tests` | Testes unitários. |
| `tests/container` | Teste manual da imagem do contêiner com um substituto no lugar do jogo. |
| `plugins` | Os plugins SourceMod `l4d2_stream_camera` e `l4d2_stream_hud`, e configurações de exemplo. |
| `deploy` | Ponto de entrada do contêiner, configurações da imagem, o arquivo do Docker Compose e exemplos dos dois arquivos de configuração de um servidor. Também o `azure-pipelines.yml`, que o deploy dos servidores de jogo desta comunidade escuta (veja [Pipelines](#pipelines)). |
| `.github/workflows` | As pipelines: build e testes, a imagem do contêiner e a verificação do plugin compilado. |
| `branding` | As imagens e os textos em uso no canal do YouTube e no perfil da Steam das contas de transmissão. |
| `wiki` | Documentação aprofundada, em português: como cada parte funciona, as tecnologias por trás, como operar e o que foi testado. Comece por [`wiki/README.md`](wiki/README.md). |

## Do que você precisa

| O quê | Por quê |
| --- | --- |
| Uma conta Steam para cada servidor de jogo transmitido, usada só para isso | É o espectador que o público assiste. Cada uma precisa ter o Left 4 Dead 2, que é um jogo pago. |
| Um canal do YouTube com a transmissão ao vivo ativada | Um canal basta para todos os servidores. |
| Um projeto do Google Cloud com a **YouTube Data API v3** e um cliente OAuth | O programa cria e encerra as transmissões por ela. |
| Uma máquina Linux com uma placa de vídeo NVIDIA que fica ligada enquanto há partidas | Ela roda um contêiner para cada servidor de jogo. |
| [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub) com o módulo Servidor ao vivo, e o SourceMod nos servidores de jogo | O programa fica sabendo pelo hub como cada servidor é transmitido e quando há uma partida, e recebe dele o acesso ao YouTube. Os plugins rodam no servidor de jogo. |

## A imagem do contêiner

A imagem é construída pelo GitHub Actions e publicada no GitHub Container Registry:

```bash
docker pull ghcr.io/altair-sossai/l4d2-match-stream:latest
```

| Tag | O que é |
| --- | --- |
| `latest` | O último commit da `main` que passou nos testes. |
| `sha-<commit>` | Um commit da `main`. |
| `<version>` | Uma versão publicada, a partir de uma tag `v<version>`. |

A imagem tem o programa, o `ffmpeg`, uma tela virtual, o servidor de som e o instalador da Steam do Ubuntu. Ela **não tem o jogo nem conta Steam**: a Steam baixa a si mesma e o Left 4 Dead 2 para o volume do contêiner na primeira vez, com a conta em que você entra. A imagem responde à pergunta de licença do instalador da Steam, então ao usá-la você aceita o [Acordo de Assinatura do Steam](https://store.steampowered.com/subscriber_agreement/).

## Instalação

### 1. A máquina

- Um computador com uma placa de vídeo NVIDIA (o codificador usado é o NVENC).
- Ubuntu Server 24.04, o driver da NVIDIA, o Docker e o [NVIDIA Container Toolkit](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/install-guide.html).
- As bibliotecas de 32 bits do driver da NVIDIA (`libnvidia-gl-<version>:i386`): o jogo é um programa de 32 bits.
- Os dispositivos da placa de vídeo nomeados no arquivo do Compose (`devices:`), como em [`deploy/docker-compose.yml`](deploy/docker-compose.yml). Sem eles o contêiner perde a placa de vídeo quando o systemd recarrega as unidades na máquina (`Failed to initialize NVML: Unknown Error`), e o jogo congela até o contêiner ser criado de novo.
- `mode = "legacy"` em `/etc/nvidia-container-runtime/config.toml`. No modo padrão o contêiner recebe só as bibliotecas de 64 bits do driver, e o jogo não seria desenhado pela placa de vídeo. Pelo mesmo motivo o arquivo do Compose usa `runtime: nvidia`, e não `gpus`.
- O Ubuntu 24.04 não deixa um programa dentro de um contêiner criar user namespaces, de que a Steam precisa. O arquivo do Compose desliga os perfis de seccomp e de AppArmor do Docker para o contêiner e libera os caminhos de sistema dele (`security_opt`), e a Steam passa a rodar sob o perfil de AppArmor `steam` que o Ubuntu já tem. Nada precisa mudar na máquina.
- Nada precisa chegar à máquina vindo da internet: o jogo conecta para fora no servidor de jogo e o vídeo sai para o YouTube, então nenhuma porta é redirecionada no roteador. Como o contêiner roda um jogo antigo com esses perfis desligados, mantenha-o longe do resto da sua rede: uma regra de firewall na máquina que descarta o que as redes do Docker enviam para endereços privados (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`) deixa ao contêiner a internet e mais nada. Um servidor de jogo na mesma rede precisa então ter o endereço e a porta liberados.

### 2. O plugin, em cada servidor de jogo

1. Copie o conteúdo de `plugins/left4dead2` sobre a pasta `left4dead2` do servidor de jogo.
2. Adicione `exec stream_camera.cfg` no fim de `cfg/server.cfg`.
3. No L4D2 PlayStats Hub, abra o servidor de jogo na administração e, na aba **Transmissão**, preencha **Conta de transmissão** com o SteamID64 da conta que transmite. O servidor de jogo precisa do plugin `l4d2_broadcast_accounts` do hub, que lê essa conta.
4. Os modos de partida descarregam todo plugin que não está na lista deles. Adicione `sm plugins load optional/l4d2_broadcast_accounts.smx`, `sm plugins load l4d2_stream_camera.smx` e `sm plugins load l4d2_stream_hud.smx` à lista de plugins de cada modo de partida transmitido (`cfg/cfgogl/<mode>/shared_plugins.cfg` ou `confogl_plugins.cfg`), ou a câmera para e a HUD do vídeo mostra só o texto dela quando o modo de partida carrega.
5. Depois de instalar ou atualizar um plugin, confira a versão que o servidor carregou: `sm plugins list` no console dele, com um modo de partida carregado. Uma partida em andamento continua com o plugin antigo até o modo de partida ser carregado de novo. Os plugins não vêm na imagem do contêiner: atualizar a imagem não os atualiza, e levar uma versão nova a cada servidor de jogo é um passo à parte. Nos servidores de jogo desta comunidade uma pipeline faz isso (veja [Pipelines](#pipelines)).

### 3. YouTube

O programa cria e encerra as transmissões pela YouTube Data API v3, em nome do canal. Para isso ele precisa de três valores: o **client ID** e o **client secret** de um cliente OAuth de um projeto do Google Cloud, e um **refresh token** do canal. Eles são criados uma vez, digitados no hub (passo 3.6) e servem a todos os servidores de jogo transmitidos para o canal.

**Não custa nada.** O projeto não precisa de conta de faturamento (não vincule uma), a YouTube Data API v3 não tem plano pago, e as telas de OAuth são gratuitas. Cada projeto tem 10.000 unidades de cota por dia e cada requisição do programa custa 1, menos a que deixa o vídeo tocar em outros sites, que custa 50; quando a cota de um dia acaba, a API recusa as requisições até a meia-noite do fuso do Pacífico, e nada é cobrado. Uma transmissão que o YouTube ou o site se recusa a iniciar é tentada de novo um minuto depois, e não a cada verificação, para que uma recusa que dura não gaste a cota do dia.

**3.1 O canal.** Ele precisa estar com a transmissão ao vivo ativada, o que pede um número de telefone verificado, e o YouTube leva até 24 horas para liberar a primeira transmissão. Para o vídeo tocar na página ao vivo do hub, o canal também precisa estar com os recursos avançados ativados (YouTube Studio > Configurações > Canal > Qualificação para recursos): o YouTube lista a incorporação de transmissões ao vivo entre eles. O programa pede a incorporação sozinho quando a transmissão entra no ar; se uma transmissão ainda mostrar só a imagem no hub, marque "Permitir incorporação" nela, no YouTube Studio.

**3.2 O projeto.** No [console do Google Cloud](https://console.cloud.google.com), com a conta Google dona do canal, crie um projeto:

| Campo | Valor |
| --- | --- |
| Nome do projeto | Qualquer um, como `l4d2-match-stream`. O ID do projeto fica fixo quando o projeto é criado. |
| Organização | Nenhuma. |
| Conta de faturamento | Nenhuma. |

Depois abra **APIs e serviços > Biblioteca**, encontre **YouTube Data API v3** e clique em **Ativar**.

**3.3 A tela de consentimento.** Abra **Google Auth Platform** e clique em **Vamos começar**:

| Campo | Valor |
| --- | --- |
| Nome do app | Qualquer um, como `L4D2 Match Stream`. É o que a tela de consentimento mostra. |
| E-mail para suporte do usuário | O seu e-mail. |
| Público | **Externo**. Interno só existe no Google Workspace. |
| Dados de contato | O seu e-mail. O Google escreve para ele sobre o projeto. |
| Política de dados do usuário dos serviços de API do Google | Aceite. |

Em **Branding**, preencha o resto. Em 2026-12-24 o botão **Publicar app** do passo seguinte ficou desligado, com a mensagem "conclua a configuração na página de branding", enquanto só a página inicial e o domínio dela estavam salvos, e ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos juntos:

| Campo | Valor |
| --- | --- |
| Logotipo do app | Opcional. Uma imagem quadrada, 120 x 120, de até 1 MB. |
| Página inicial do aplicativo | O site da comunidade, como `https://example.com`. |
| Link da Política de Privacidade do aplicativo | Uma página pública. O [`PRIVACY.pt.md`](PRIVACY.pt.md) deste repositório diz o que o programa faz com o acesso: `https://github.com/altair-sossai/l4d2-match-stream/blob/main/PRIVACY.md`. |
| Link dos Termos de Serviço do aplicativo | Opcional. Pode ficar vazio. |
| Domínios autorizados | O domínio de cada link acima: `example.com` e `github.com`. |

Em **Acesso a dados**, clique em **Adicionar ou remover escopos**, cole `https://www.googleapis.com/auth/youtube` na caixa do fim da lista, clique em **Adicionar à tabela**, **Atualizar** e **Save**. É o escopo "Gerenciar sua conta do YouTube", que o Google chama de confidencial.

Em **Público-alvo**, clique em **Publicar app** e confirme, para o status virar **Em produção**. Em **Testando** a autorização expira 7 dias depois de dada, e o refresh token junto. Daqui em diante o console diz que o app precisa ser verificado, por causa do escopo confidencial e do logotipo: para o canal do dono do projeto não é necessário. Um app não verificado serve até 100 contas e mostra a tela "O Google não verificou este app" uma vez, no passo 3.5.

**3.4 O cliente OAuth.** Em **Clientes**, clique em **Criar cliente**:

| Campo | Valor |
| --- | --- |
| Tipo de aplicativo | **App para computador**. É o tipo que aceita o endereço `http://127.0.0.1` do passo 3.5. |
| Nome | Qualquer um, como `l4d2-match-stream`. Só o console mostra. |

Clique em **Criar** e em seguida em **Fazer o download do JSON**, na hora: o Google mostra o client secret só nesse momento. O arquivo tem `client_id` e `client_secret`. Guarde-o num lugar seguro e nunca faça commit dele.

**3.5 O refresh token.** Uma vez, num computador com navegador:

1. Abra este endereço no navegador, com o client ID no lugar de `<client-id>`:

   ```
   https://accounts.google.com/o/oauth2/v2/auth?client_id=<client-id>&redirect_uri=http://127.0.0.1:53682&response_type=code&scope=https://www.googleapis.com/auth/youtube&access_type=offline&prompt=select_account%20consent
   ```

2. Escolha a conta Google e depois **o canal**. Quando o canal é uma conta de marca, o Google lista a conta pessoal e o canal: a escolha da conta pessoal dá um refresh token do canal pessoal, e as transmissões seriam criadas lá. Em "O Google não verificou este app", clique em **Avançado** e em **Acessar** o app, e permita o acesso.
3. O navegador vai para `http://127.0.0.1:53682/?code=<codigo>&scope=...` e mostra que a página não pode ser aberta, porque nada responde nesse endereço. É o esperado. Copie o valor de `code` da barra de endereço.
4. Troque o código pelo refresh token. O código vale por alguns minutos e uma vez só:

   ```bash
   curl -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d code=<codigo> -d grant_type=authorization_code -d redirect_uri=http://127.0.0.1:53682
   ```

   A resposta traz `refresh_token`, que não expira enquanto o app está em produção e o acesso não é removido, e `access_token`, que vale por uma hora.
5. Confira que é o canal certo. A resposta traz o título do canal:

   ```bash
   curl -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true"
   ```

**3.6 Onde cada valor vai.** No L4D2 PlayStats Hub, em **Administração > Configurações > Transmissões**, digite os três valores: `client_id`, `client_secret` e `refresh_token`. Nenhum deles vai em arquivo da máquina que transmite.

O hub guarda o client secret e o refresh token criptografados, nunca mais os mostra, e entrega ao programa só um token de acesso, que vale por pouco tempo. O refresh token nunca chega à máquina que transmite. Para tirar o acesso, remova o app em [Apps e serviços de terceiros](https://myaccount.google.com/connections) da conta Google, com o canal escolhido.

### 4. O contêiner

No L4D2 PlayStats Hub, abra o servidor de jogo na administração:

1. Na aba **Transmissão**, ligue a transmissão e escolha como o servidor é transmitido (veja [Configurações](#configurações)).
2. Na aba **Chave de transmissão**, gere a **chave de transmissão** do servidor. Ela tem a forma `<server public id>:<secret>` e é o que diz ao hub qual servidor de jogo o contêiner transmite.

Depois, na máquina:

```bash
cd deploy
cp server.env.example servidor-1.env
# preencha o servidor-1.env
cp server.settings.env.example servidor-1.settings.env
docker compose up -d servidor-1
```

O arquivo `.env` de um contêiner tem só isto:

| Variável | Valor |
| --- | --- |
| `TZ` | Fuso horário da máquina, como `America/Sao_Paulo`. |
| `VNC_PASSWORD` | Só enquanto a Steam precisa de uma pessoa, como descrito abaixo. |
| `Stream__Hub__Url` | Endereço do hub, como `https://example.com`. |
| `Stream__Hub__Key` | A chave de transmissão do servidor de jogo, `<server public id>:<secret>`. Guarde em segredo: com ela, qualquer um pode pedir ao hub o acesso ao canal. |
| `Stream__Broadcast__Kind` | `YouTube`. |

Um segundo arquivo, `servidor-1.settings.env`, guarda o que não é segredo: os addons e as fontes que o programa instala e comandos de console para o jogo (veja [Addons e fontes](#addons-e-fontes)). O contêiner lê os dois, e o segundo pode não existir. Por não ter segredo, ele pode ficar sob controle de versão, o que o `servidor-1.env` não pode.

Na primeira vez, a Steam precisa de uma pessoa: defina `VNC_PASSWORD` (até 8 caracteres) no arquivo `.env`, abra um túnel SSH para a porta 6081 da máquina e abra `http://localhost:6081/vnc.html`. Aceite o instalador da Steam, espere o download, entre na Steam com a conta de transmissão e deixe "Remember me" marcado. A Steam inicia escondida: `docker compose exec servidor-1 steam steam://open/main` mostra a janela dela e `docker compose exec servidor-1 steam steam://install/550` abre a instalação do Left 4 Dead 2. A Steam instala o Steam Linux Runtime 1.0 junto com o jogo, e o contêiner precisa dos dois. O login e o jogo ficam no volume do contêiner. Depois, remova `VNC_PASSWORD`.

O programa não pede à Steam para abrir o jogo: ele roda o `stream-game`, um script da imagem que inicia o jogo a partir do volume com as bibliotecas do Steam Linux Runtime 1.0 e, quando `STREAM_GPU` é `1`, pelo VirtualGL. A Steam só precisa estar aberta e com o login feito. Aberto pela Steam, o jogo fica esperando atrás de uma janela sobre shaders e desenha sem a placa de vídeo. A saída do jogo vai para `game.log` em `/tmp/runtime-stream`.

### 5. Desligar os avisos da Steam

A captura pega a tela inteira do contêiner e tudo o que ele toca, e a Steam desenha as janelas e os avisos dela nessa mesma tela. Um pedido de amizade enviado para a conta de transmissão, que qualquer pessoa pode enviar, iria ao ar com o nome e a foto de quem enviou, e com o som. Desligue os avisos uma vez, antes da primeira transmissão. A configuração fica no volume.

Sem transmissão no ar e com a tela remota ligada, como no primeiro login:

1. `docker compose exec servidor-1 steam steam://open/settings` abre as configurações da Steam.
2. Em **Notifications**, coloque **Show Notification Toasts...** em **Never**. O som dos avisos é desligado junto.
3. Feche a janela. Uma janela da Steam deixada aberta fica na tela que vai ao ar, e a primeira página das configurações mostra o e-mail da conta.

## Atualização

O `Build and publish` publica uma imagem nova a cada mudança na `main`. Este repositório não atualiza nenhuma máquina: quem roda os contêineres traz a imagem nova, à mão ou com uma automação própria.

```bash
cd ~/l4d2-match-stream
docker compose pull
docker compose up -d servidor-1
```

O `docker compose up -d` recria o contêiner, o que encerra uma transmissão que está no ar. Sem transmissão no ar, `docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"` não imprime nada. O `deploy/docker-compose.yml` muda junto com a imagem: quando ele mudar aqui, copie a mudança à mão para o arquivo da máquina. Não deixe uma automação pegar o arquivo do commit que a imagem diz (o rótulo `org.opencontainers.image.revision` dela): o arquivo decide o que o contêiner alcança da máquina.

Parar e iniciar não é recriar. `docker compose stop` seguido de `up -d`, `docker compose restart` e ligar a máquina de novo iniciam o **mesmo** contêiner, que guarda os arquivos da execução anterior. Com uma imagem anterior à noite de 2026-12-25, um contêiner parado e iniciado de novo (`stop` e `up -d`, o caso visto) reiniciava sem parar, com `E: [pulseaudio] main.c: Daemon startup failed.` no log; a saída é `docker compose up -d --force-recreate servidor-1`. O script de início de hoje apaga esses arquivos.

Uma automação que faça isso sozinha não cabe aqui. Este repositório é público, e um runner do GitHub Actions de um repositório público, instalado na máquina, pode ser levado a rodar o código de um pull request de outra pessoa. Deixe-a num repositório privado ou na própria máquina.

## Configurações

### No hub

Como um servidor de jogo é transmitido se define no L4D2 PlayStats Hub, na aba **Transmissão** do servidor de jogo, na administração. O programa lê isso com a chave de transmissão quando inicia e uma vez por minuto, então uma mudança não pede reinício. Uma transmissão que já está no ar fica com o atraso, o título, a privacidade e o vídeo com que começou.

| Configuração | O que é |
| --- | --- |
| Transmissão ligada ou desligada | Desligada, nenhuma partida do servidor é transmitida. Desligada durante uma transmissão, ela termina como quando os jogadores saem. |
| Título | Título da transmissão. `{campaign}`, `{score}` (do jogo no ar, depois que o primeiro mapa termina), `{server}` e `{date}` são trocados. O título acompanha o jogo durante a transmissão, com o mesmo atraso do vídeo. |
| Privacidade | `Public`, `Unlisted` ou `Private`. |
| Mínimo de jogadores | Jogadores humanos, sobreviventes mais infectados, para uma partida contar. Bots e espectadores não contam, e um servidor sem modo de partida carregado (o site não mostra configuração para ele) também não, porque nele o jogo daria um sobrevivente à conta de transmissão. O site usa 4 quando o campo está vazio, para a transmissão começar enquanto o servidor ainda está enchendo. |
| Segundos para começar | Tempo com jogadores suficientes antes de a transmissão começar. |
| Segundos para parar | Tempo sem jogadores suficientes antes de a transmissão terminar. |
| Atraso | Com quanto atraso o público vê a partida. O programa sempre o mantém entre 1 e 15 minutos. |
| Qualidade do vídeo | `720p` (1280x720) ou `1080p` (1920x1080). O site usa 1080p quando nada é escolhido. |
| Quadros por segundo | `30` ou `60`. O site usa 60 quando nada é escolhido. |
| Taxa de bits do vídeo | Em kbps. Vazia, o site usa 4000 para 720p a 30, 6000 para 720p a 60, 8000 para 1080p a 30 e 12000 para 1080p a 60. |
| Conta de transmissão | SteamID64 da conta que transmite, que os plugins do servidor de jogo leem. |

O acesso ao YouTube se define em **Administração > Configurações > Transmissões** (passo 3.6 de [Instalação](#instalação)), e a chave de transmissão de cada servidor de jogo é gerada na aba **Chave de transmissão** dele e vai em `Stream__Hub__Key`.

### Na máquina

Toda configuração abaixo pode ser passada como variável de ambiente, com `__` entre os níveis (`Stream__Hub__Url`), ou no arquivo JSON passado com `--SettingsFile`. A imagem já traz as do jogo e as da captura.

| Configuração | Padrão | O que é |
| --- | --- | --- |
| `Stream:Hub:Url` | | Endereço do hub. |
| `Stream:Hub:Key` | | Chave de transmissão do servidor de jogo, gerada no hub. Ela diz ao hub qual servidor é transmitido e só é enviada para ler as configurações da transmissão, para pedir o acesso ao YouTube e para dizer ao hub qual vídeo está no ar. |
| `Stream:Hub:AllowHttp` | `false` | O programa só inicia com um endereço `https` do hub, ou um desta própria máquina, porque a chave de transmissão vai para ele. `true` aceita outro endereço, para testes. |
| `Stream:Hub:PollInterval` | `00:00:10` | Tempo entre duas perguntas ao hub sobre o estado ao vivo do servidor. |
| `Stream:Hub:SettingsInterval` | `00:01:00` | Tempo entre duas leituras das configurações da transmissão no hub. |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Tempo entre duas leituras das partidas do servidor, de onde saem o título e a descrição da transmissão. |
| `Stream:Hub:Timeout` | `00:00:10` | Tempo que o programa espera por uma resposta do hub. |
| `Stream:Game:Executable`, `Arguments` | | Como o jogo é iniciado. `{address}`, `{consolePort}`, `{clientPort}`, `{width}` e `{height}` são substituídos. |
| `Stream:Game:WorkingDirectory` | | Pasta em que o jogo é iniciado. Vazia, é a pasta em que o programa roda. |
| `Stream:Game:ProcessName` | | Nome do processo do jogo, para saber que ele está aberto e para fechá-lo. |
| `Stream:Game:ConsolePort` | `27999` | Porta do console do jogo (`-netconport`). |
| `Stream:Game:ClientPort` | `27005` | Porta de onde o jogo fala com o servidor de jogo (`{clientPort}`, em `+clientport`). O arquivo do Compose dá uma a cada contêiner, `27667` e `27668`: dois jogos atrás do mesmo roteador que falam com o mesmo endereço pela mesma porta podem não conseguir conectar. |
| `Stream:Game:StartCommands` | | Comandos de console enviados uma vez depois de cada abertura do jogo, quando ele chega ao servidor pela primeira vez. Vão antes de `ConnectedCommands`, e `{width}` e `{height}` são substituídos. |
| `Stream:Game:ConnectedCommands` | | Comandos de console enviados assim que o jogo está no servidor e de novo a cada verificação enquanto ele está lá, porque o servidor pode abrir a janela de boas-vindas depois. |
| `Stream:Game:StartTimeout` | `00:03:00` | Tempo que o jogo tem para entrar no servidor na primeira vez. |
| `Stream:Game:CheckInterval` | `00:00:15` | Tempo entre duas verificações do jogo e da captura. |
| `Stream:Game:JoinTimeout` | `00:01:30` | Tempo entre duas tentativas de entrar de novo durante uma transmissão. |
| `Stream:Capture:FfmpegPath` | `ffmpeg` | O programa `ffmpeg` que captura e envia o vídeo. |
| `Stream:Capture:InputArguments` | | Argumentos do `ffmpeg` das entradas de tela e de som. |
| `Stream:Capture:VideoArguments` | | Argumentos do `ffmpeg` dos filtros da imagem, usados quando a transmissão vai sem a HUD. |
| `Stream:Capture:HudInputArguments`, `HudVideoArguments` | | Argumentos do `ffmpeg` de uma transmissão com a HUD: a imagem dela como mais uma entrada, e os filtros que a põem sobre o jogo no lugar de `VideoArguments`. `{hudImage}`, `{hudHeight}` e `{hudTopHeight}`, a altura da faixa do alto, são substituídos. |
| `Stream:Capture:EncoderArguments` | | Argumentos do `ffmpeg` dos codificadores. O intervalo entre quadros-chave precisa ser `SegmentSeconds`. Nas duas listas, `{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}` (kbps) e `{videoBuffer}` (dois segundos da taxa de bits, em kbps) são substituídos pelo que o site escolheu. |
| `Stream:Capture:Video:Width`, `Height`, `FramesPerSecond`, `BitrateInKbps` | `1280`, `720`, `60`, `6000` | O vídeo usado quando o site não o escolhe, como um hub anterior a estas configurações. |
| `Stream:Capture:SegmentSeconds` | `2` | Duração de cada pedaço. |
| `Stream:Capture:Directory` | | Pasta dos pedaços que esperam o atraso. |
| `Stream:Hud:Enabled` | `false` | Desenha a HUD sobre o vídeo (veja [Uma HUD para quem assiste](#uma-hud-para-quem-assiste)). A imagem a liga. |
| `Stream:Hud:GameLog` | | Arquivo onde o jogo grava o console (`-condebug`), de onde o programa lê o estado da partida. A imagem o define. |
| `Stream:Hud:Image` | | Arquivo onde o programa desenha a HUD e de onde o `ffmpeg` a lê. A imagem o define, na memória da máquina. |
| `Stream:Hud:Brand` | | Texto ao lado de "L4D2" embaixo à esquerda do vídeo, como o endereço de um site. Vazio, nada é escrito ali. |
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` cria a transmissão pela API, com a chave de stream do canal que tem como nome o identificador público do servidor de jogo, que o programa encontra ou cria. `Rtmp` envia para `RtmpUrl`. |
| `Stream:Broadcast:RtmpUrl` | | Para onde o vídeo é enviado quando `Kind` é `Rtmp`. |
| `Stream:Addons:Directory` | | Pasta de addons do jogo. A imagem a define. Vazia, nenhum addon é instalado nem removido. |
| `Stream:Addons:Workshop` | | Números dos itens da Workshop da Steam que o programa instala nessa pasta (veja [Addons e fontes](#addons-e-fontes)). |
| `Stream:Addons:FontsDirectory` | | Pasta das fontes do jogo. A imagem a define. |
| `Stream:Addons:Fonts` | | Endereços `https` de arquivos de fonte (`.ttf`, `.otf`) ou de arquivos `.zip` com fontes, que o programa instala nessa pasta. |
| `Stream:Addons:ChatFontPercent` | `100` | Tamanho da fonte do chat do jogo, em porcentagem do tamanho que o jogo dá a ela. `100` deixa o chat como é (veja [Um chat maior](#um-chat-maior)). |

O contêiner também lê `VNC_PASSWORD` (liga a tela remota), `STREAM_GPU` (`0` faz o jogo desenhar sem a placa de vídeo; a Steam em si nunca a usa), `STREAM_STEAM` (`0` não inicia a Steam), `SCREEN_WIDTH` e `SCREEN_HEIGHT` (a tela do contêiner, `1920` e `1080`: a janela do jogo é desenhada no canto superior esquerdo dela, então precisa ser pelo menos do tamanho da maior qualidade de vídeo) e `GAME_VIDEO_SETTINGS` (valores escritos no arquivo de vídeo do jogo antes de ele iniciar, como `nome=valor` separados por espaços; a imagem define `mat_antialias=4 mat_forceaniso=16`). O granulado de filme do jogo é desligado em `Stream:Game:Arguments` (`+mat_grain_scale_override 0`), porque mais que dobra a taxa de bits que uma imagem parada pede. Os mesmos argumentos fazem o jogo desenhar em uma única thread (`+mat_queue_mode 0`): com a escolha dele o jogo desenhava cerca de 17 imagens por segundo dentro do contêiner, em vez de 60, e num teste ele não pegou esse valor do arquivo de vídeo. Eles também ligam a mira (`+crosshair 1`): o jogo de produção tinha `crosshair 0` salvo nas configurações dele, então a visão em primeira pessoa da transmissão saía sem mira, e um argumento vale mais que o valor salvo. Eles também acertam o som: `+volume 0.7` deixa os sons do jogo abaixo da voz dos jogadores, e `+voice_scale 1` deixa essa voz como ela vem, porque acima de `1` ela é cortada. E `+clientport` dá ao jogo a porta de `Stream:Game:ClientPort`.

### Addons e fontes

A conta de transmissão é caster no servidor de jogo, então um modo de partida deixa os addons dela carregarem. O programa instala sozinho os addons e as fontes do jogo, a partir de duas listas nas configurações, de modo que uma máquina reinstalada os recebe de volta sem nenhum passo manual.

- `Stream:Addons:Workshop` tem os números dos itens da Workshop da Steam, o número no fim do endereço de cada item. O programa pergunta à Steam onde está o arquivo de cada um e o baixa como `workshop_<número>.vpk` na pasta de addons do jogo. Ele baixa um item de novo quando o autor publica uma versão nova e remove os que saíram da lista. Um `.vpk` colocado na pasta à mão não é tocado.
- `Stream:Addons:Fonts` tem endereços `https` de um arquivo de fonte ou de um arquivo `.zip` com fontes. Cada endereço é baixado uma vez, e de um `.zip` só os arquivos de fonte são aproveitados.

O programa confere as listas ao iniciar e a cada seis horas, nunca com o jogo aberto, e tenta de novo dez minutos depois de uma falha. Um download só toma o lugar de um addon quando chegou inteiro, e enquanto a Steam não responde o que está instalado fica. O jogo liga sozinho todo addon que encontra na pasta. A Steam entrega o arquivo de um item a qualquer um, sem conta, e é isso que o programa usa: um item que precisa do cliente da Steam para ser baixado é recusado, e a saída do contêiner diz isso.

As listas não são segredo, então vão no `servidor-1.settings.env` (o `deploy/server.settings.env.example` tem as de baixo):

```ini
Stream__Addons__Workshop__0=312294075
```

Um addon é trabalho do seu autor, e nenhum deles faz parte deste repositório nem da imagem. Antes de ser usado aqui, ele é listado em [Créditos](#créditos), com os autores e o endereço.

### Uma HUD para quem assiste

O programa desenha uma HUD própria sobre o vídeo, numa faixa no alto: o placar, os pontos de distância, o bônus, até onde os sobreviventes foram, onde vêm o Tank e a Witch, quem pega o Tank, e os jogadores de cada time, um embaixo do outro, com a vida, as armas dos sobreviventes, e a classe e o dano dos infectados. O jogador que a câmera mostra tem um painel embaixo, com a foto, o nome, todos os itens, a vida e a conexão. O desenho segue a [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), usada antes nas transmissões, e acrescenta o que só o painel de espectador do ZoneMod mostrava; o meio, entre os dois times, é nosso, em três blocos: a distância sobre o caminho com o Tank e a Witch, o placar, e o bônus sobre o próximo Tank. Não é um addon: nada é instalado no jogo, e quem joga não a vê nem baixa nada. A fila de infectados que o próprio jogo mostra a um espectador, embaixo, fica desligada na conta de transmissão (`hud_zombieteam 0`, em `Stream:Game:ConnectedCommands`). Os textos dela são em inglês.

![A HUD, com nomes e números inventados, sobre uma imagem do jogo de verdade](wiki/imagens/hud/00-game.jpg)

| O Tank está vivo | Um sobrevivente na última vida |
| --- | --- |
| ![Tank](wiki/imagens/hud/04-tank.png) | ![Última vida](wiki/imagens/hud/05-last-life.png) |

O plugin `l4d2_stream_hud`, no servidor de jogo, escreve o estado da partida duas vezes por segundo no console da conta de transmissão, e de mais ninguém. A cada 5 segundos ele escreve tudo, e entre uma vez e outra só as linhas que mudaram. O jogo grava o console num arquivo, o programa o lê dali e desenha, e o `ffmpeg` põe o desenho sobre a imagem. As imagens são sempre as dos personagens e das classes, nunca a foto de um jogador.

A imagem do contêiner já a traz ligada. Só o texto ao lado de "L4D2", embaixo à esquerda, é uma escolha de cada servidor, no `servidor-1.settings.env`:

```ini
Stream__Hud__Brand=example.com
```

Um servidor sem o plugin mostra só esse texto. Se a HUD não puder ser desenhada, a transmissão segue sem ela. `Stream__Hud__Enabled=false` a desliga. Mais exemplos, e como ela funciona, estão na [wiki](wiki/03-codigo/14-hud-da-transmissao.md).

### Um chat maior

O chat do jogo é pequeno para quem assiste a uma transmissão, principalmente no celular. `Stream:Addons:ChatFontPercent` aumenta a fonte dele: `160` leva o 22 de uma imagem de 1920x1080 para 35.

```ini
Stream__Addons__ChatFontPercent=160
Stream__Game__StartCommands__0=mat_setvideomode {width} {height} 0
Stream__Game__StartCommands__1=mat_setvideomode {width} {height} 1
```

O jogo só pega a fonte do chat de um arquivo dele, então o programa monta um addon pequeno, `stream_chat_font.vpk`, na pasta de addons: o esquema do chat do jogo instalado (`resource/chatscheme.res`, lido do pacote do jogo) com todos os tamanhos da fonte `ChatFont` multiplicados. Nenhum arquivo do jogo fica neste repositório nem na imagem, e uma atualização do jogo é acompanhada na conferência seguinte. `100`, o padrão, remove o addon. Os valores vão de `50` a `300`.

O jogo lê as fontes antes de carregar os addons, então o tamanho novo só aparece depois que o modo de vídeo é definido de novo, o que os dois comandos de abertura fazem, uma vez a cada vez que o jogo é aberto. A caixa do chat continua do mesmo tamanho: com a fonte maior, cabem menos linhas nela.

Testado com o jogo real no contêiner, em 1920x1080: com o arquivo que o programa monta e os dois comandos de modo de vídeo enviados no menu, a fonte do chat foi de 22 para 35, vista num mapa local. Na mesma noite, a primeira transmissão de verdade com ele mostrou o chat no tamanho novo. O tamanho vale para um caster num modo de partida, como todo addon: num servidor em que a conta não é caster, definir o modo de vídeo de novo devolve ao chat o tamanho do jogo, o que foi visto no servidor de produção vazio.

## O plugin

O `l4d2_stream_camera` só age sobre a conta de transmissão escolhida para o servidor de jogo no L4D2 PlayStats Hub, que ele fica sabendo pelo plugin `l4d2_broadcast_accounts` do hub, e só depois que a Steam confirma a conta. Os plugins do hub deixam essa conta fora da fila, da página do servidor ao vivo e dos espectadores que esperam uma vaga.

| ConVar | Padrão | O que é |
| --- | --- | --- |
| `stream_camera_enabled` | `1` | `0` desliga o plugin. |
| `stream_camera_min_seconds` / `stream_camera_max_seconds` | `15` / `30` | Tempo que a câmera fica em um jogador enquanto nada acontece. |
| `stream_camera_third_person_chance` | `50` | Chance, de 0 a 100, de mostrar um sobrevivente em terceira pessoa. Era `30` até a versão 1.5.2. Um infectado é sempre mostrado em terceira pessoa (desde a versão 1.6.0). |
| `stream_camera_infected_chance` | `30` | Chance, de 0 a 100, de mostrar um jogador infectado. |
| `stream_camera_tank_seconds` | `20` | Tempo que a câmera fica no Tank, em terceira pessoa, quando ele nasce ou troca de jogador, em segundos. `0` deixa o Tank por conta do sorteio. |
| `stream_camera_tank_chance` | `50` | Chance, de 0 a 100, de mostrar o Tank, em terceira pessoa, a cada vez que a câmera reveza enquanto ele está vivo. Com o diretor ligado, um Tank jogado por uma pessoa é a ação enquanto estiver vivo. |
| `stream_camera_director` | `1` | Leva a câmera para a ação, como descrito abaixo. `0` só reveza entre os jogadores. |
| `stream_camera_action_seconds` | `6` | Menor tempo que a câmera fica em um jogador antes de a ação em outro lugar levá-la, em segundos. Era `4` até a versão 1.5.2. |
| `stream_camera_caster` | `1` | Registra as contas de transmissão como casters quando o modo de partida tem o sistema de casters, e as reconecta uma vez para que os addons delas carreguem. Desde a versão 1.5.2, o registro vem 10 segundos depois de o jogo da conta estar ativo no servidor. |
| `stream_camera_third_person_pitch` | `10` | Quanto a câmera olha para baixo em terceira pessoa, em graus. A câmera fica atrás do jogador e vira com ele; `0` olha reto para a frente. |
| `stream_camera_hide_ready_panel` | `1` | Esconde das contas de transmissão o painel do ready-up, que cobre a esquerda da imagem enquanto os jogadores se preparam. |

Enquanto nada acontece, a câmera reveza entre os jogadores. Quando algo acontece, o diretor a leva para lá: o servidor de jogo avisa o plugin do que cada jogador faz, e cada um desses momentos dá ao jogador um interesse que cai pela metade a cada 5 segundos. O jogador com mais interesse é a ação, e a câmera vai para ele quando o plano na tela termina ou quando o interesse dele é uma vez e meia o de quem está na tela, nunca antes de `stream_camera_action_seconds`. Enquanto a ação está no jogador da tela a câmera fica, e quando ela acaba a câmera volta a revezar.

| O que acontece | Para onde a câmera vai |
| --- | --- |
| Um jogador infectado toma um corpo, ou usa o ataque da sua classe | Para esse infectado, em terceira pessoa: a câmera atrás dele mostra o infectado e quem ele ataca. |
| Um sobrevivente é agarrado: pulo do Hunter, língua do Smoker, Jockey ou Charger | Para o sobrevivente ou para o infectado que o segura, em terceira pessoa, enquanto ele estiver preso. A câmera não corta de um para o outro: os dois mostram a mesma cena (desde a versão 1.6.0). |
| Um sobrevivente cai ou fica pendurado numa beirada | Para o sobrevivente, em terceira pessoa. |
| O Tank está vivo | Para o Tank, em terceira pessoa: depois do foco de `stream_camera_tank_seconds`, ele conta como ação enquanto estiver vivo, então a câmera sempre volta para ele. Durante um plano a câmera só o deixa por algo mais forte, como um sobrevivente que caiu; quando um plano termina, ela pode ir para a ação de outro jogador. |
| Um sobrevivente enfrenta uma horda, fere um infectado especial, acorda ou mata a Witch, ou levanta um companheiro | Para esse sobrevivente, em primeira pessoa. |

Um bot conta a metade de uma pessoa. A câmera continua sendo sempre a de um jogador: não há câmera livre.

O `l4d2_stream_hud` escreve o estado da partida no console da mesma conta, para a [HUD do vídeo](#uma-hud-para-quem-assiste). `stream_hud_enabled` (`1`) em `0` o para. Ele pergunta aos plugins do modo de partida o bônus e o lugar do Tank e da Witch, e deixa de fora o que o modo não tem. A lista de espectadores segue a ordem da fila com o `l4d2_shared_queue` 1.4.0 ou mais novo, e sai sem números sem ele. Atualize o programa antes deste plugin: a 1.4.0 precisa do programa de 2027-01-02 ou mais novo.

Os addons da transmissão ficam na pasta `left4dead2/addons` do jogo, dentro do volume do contêiner. O servidor só os deixa carregar para casters, e só enquanto um modo de partida está carregado.

Compilação: `plugins/build.sh` (Linux, ou WSL no Windows) ou `plugins/build.ps1` (Windows), com `SPCOMP` apontando para o compilador do SourceMod 1.12.0.7260. O `.smx` do repositório tem de ser o que o `spcomp64` do Linux dessa versão gera: o workflow Plugins compila com ele (`build.sh --check`) e falha com qualquer byte diferente. Compile com o `build.sh` antes de um commit; o `build.ps1` serve para compilar durante o desenvolvimento. A pasta `include` tem os contratos de dois plugins de outros autores, copiados como são para que os plugins compilem: `caster_system.inc` (de CanadaRox e Forgetest) e `readyup.inc` (de CanadaRox e Target), ambos do [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins) e distribuídos com o [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), sob a GPL-3.0. Tem também dois contratos nossos: `l4d2_broadcast_accounts.inc`, do plugin do hub, e `l4d2_match_natives.inc`, com o que os plugins pedem aos plugins dos modos de partida.

## Desenvolvimento

```bash
dotnet build
dotnet test
```

Para testar a imagem sem o jogo, com uma janela substituta, um arquivo no lugar do hub e um servidor RTMP local no lugar do YouTube:

```bash
cd tests/container
docker compose up --build
# assista: ffplay rtmp://localhost:1936/live/servidor-test
# encerre a partida: cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

O vídeo tem escrita nele a hora em que foi capturado, para comparar com o relógio.

Os testes da HUD gravam uma imagem de cada situação em `artifacts/hud`. Eles conferem que a imagem foi gerada, não como ela ficou: isso é uma pessoa que compara.

```bash
dotnet test --filter "FullyQualifiedName~Tests.Hud"
```

### Pipelines

| Workflow | Quando | O que faz |
| --- | --- | --- |
| **Build and publish** (`build.yml`) | Pull requests, commits na `main` e tags `v*`, exceto mudanças só na documentação, nos arquivos de `branding`, nos exemplos de `deploy` ou nos plugins | Compila o programa e roda os testes unitários, depois constrói a imagem do contêiner. Na `main` e nas tags também publica a imagem. |
| **Plugins** (`plugins.yml`) | Mudanças em `plugins` | Compila os plugins com o SourceMod 1.12.0.7260 e falha quando um `.smx` que está no repositório não é o resultado do fonte que está no repositório. |
| `deploy/azure-pipelines.yml`, no Azure Pipelines | Mudanças num `.smx` do repositório na `main` | Roda a mesma verificação do **Plugins**, com o mesmo compilador (`plugins/sourcemod.sh` e depois `build.sh --check`). O deploy dos servidores de jogo desta comunidade o escuta: só começa quando uma execução passa e pega os plugins do commit dessa execução, então uma versão nova de um plugin chega a eles sem passo manual, e um `.smx` que não é o resultado do fonte não chega a eles. A verificação foi rodada à mão num disco Linux (o repositório como está passa; um `.smx` alterado e um `.smx` sem fonte falham); no Azure ela ainda não rodou. |

A imagem sempre vai para o GitHub Container Registry, com o token do workflow. Ela também vai para o Docker Hub, como `<user>/l4d2-match-stream`, quando o repositório tem a variável `DOCKERHUB_USERNAME` e o segredo `DOCKERHUB_TOKEN` (um token de acesso dessa conta com permissão de escrita).

## O que foi verificado

| Parte | Situação |
| --- | --- |
| Detecção de partida, estados da sessão, fila do atraso, requisições ao YouTube | Testes unitários. |
| Configurações da transmissão e acesso ao YouTube lidos do hub com a chave de transmissão | Testes unitários. As configurações foram lidas de um hub real com uma chave de transmissão gerada, e no contêiner de um site substituto, onde desligar a transmissão a encerrou e ligar iniciou outra. O acesso ao YouTube pelo hub foi pedido em produção em 2026-12-24, e o hub respondeu `200`. |
| Plugin: espectador, troca de câmera | Testado em um servidor de jogo local com bots. |
| Plugin: registro como caster e reconexão no ZoneMod | Testado em um servidor de jogo local no ZoneMod, com uma conta de transmissão real que entrou a partir do contêiner. O carregamento dos addons da conta depois disso foi visto num servidor de produção (a linha de baixo). |
| Addons e fontes instalados pelo programa | Testes unitários. Em 2026-12-25 o programa novo rodou no contêiner de verdade, ao lado do publicado: baixou a HUD da Workshop (byte a byte o arquivo que tinha sido copiado à mão), não tocou em dois addons que estavam atualizados, removeu um que saiu da lista e o baixou de novo quando voltou, recusou um número que não é item e instalou a fonte. O jogo ligou sozinho os arquivos novos. Com a HUD, as texturas HD e os céus instalados assim, a conta entrou num servidor de produção em ZoneMod, os addons carregaram, e o jogo desenhou de 53 a 57 quadros por segundo em 1920x1080, com cerca de 120 MiB a mais de memória de vídeo. Publicado na noite de 2026-12-25: os addons instalados pela imagem publicada (a HUD, as texturas HD e o céu) foram carregados pelo jogo, ligado ao servidor de verdade com o modo de partida, como caster. **Não testado:** uma partida inteira de 8 jogadores com os addons. |
| A HUD sobre o vídeo | Testes unitários, que também gravam uma imagem de cada situação. Em 2026-12-30, com o jogo real no contêiner e um servidor de teste em ZoneMod com bots: os números seguiram a partida nos dois tempos de um mapa, com um Tank, um sobrevivente caído, um na última vida e um morto; o vídeo manteve 60 quadros por segundo em 1920x1080, e nem o codificador nem o servidor de jogo usaram mais processador de forma mensurável. No mesmo dia, em produção, uma transmissão não listada no YouTube com um jogador e três bots: a HUD saiu certa no ready-up e na rodada ao vivo. O desenho usado hoje, do mesmo dia, foi visto em outra transmissão não listada, com o jogo real e 23 situações de dados inventados; depois dela a faixa do alto ficou 15% menor e entrou o painel do jogador que a câmera mostra: os dois foram vistos depois numa partida com jogadores de verdade nos dois times, em que o painel cobria a fila de infectados do jogo, agora desligada. **Não testado:** a passagem do Tank de um jogador para outro. |
| Fonte maior no chat | Testes unitários. Em 2026-12-27, no contêiner de verdade, o arquivo montado pelo programa a partir do pacote do jogo real levou a fonte do chat de 22 para 35, com o modo de vídeo definido de novo no menu. Na mesma noite foi visto numa transmissão de verdade, com 12 jogadores: as linhas do chat estavam no tamanho novo. |
| Vídeo no ar informado ao hub | Testes unitários, e visto em produção na noite de 2026-12-25, com uma partida de verdade, transmissões públicas de verdade e o hub de verdade: o programa perguntou ao YouTube, o YouTube respondeu `live`, o programa avisou o hub, e a página ao vivo do servidor mostrou o vídeo; a página de um servidor sem transmissão não mostrou nada. Quando a transmissão acabou, o vídeo saiu da página sozinho. |
| O vídeo tocando dentro do hub (incorporação) | Visto em produção na noite de 2026-12-25, na terceira tentativa de o programa pedi-la. Uma transmissão criada sem dizer nada sobre incorporação nasceu com ela desligada: o player respondeu erro 150, o hub mostrou a imagem da transmissão com o caminho para o YouTube, e marcar "Permitir incorporação" à mão no YouTube Studio, na transmissão já no ar, fez o vídeo tocar na hora. Pedida na criação da transmissão (`contentDetails.enableEmbed`), o YouTube recusou a transmissão inteira (`400 invalidEmbedSetting`). Pedida no vídeo logo depois de a transmissão ser criada (`videos.update`, `status.embeddable`), o YouTube respondeu 200 e ignorou. Pedida quando a transmissão entra no ar, funcionou: a transmissão seguinte tocou dentro do hub sozinha. Na mesma noite os recursos avançados do canal passaram de qualificados a ativados, e ninguém registrou quando; por isso o teste não diz qual das duas mudanças decidiu, nem se as duas são necessárias. Mais tarde nessa noite, com o pedido repetido até cinco vezes, o YouTube o aceitou em mais duas transmissões de produção; a repetição depois de uma recusa só tem testes unitários. O hub, conferido num navegador: o vídeo toca na página, esconder e mostrar é lembrado, e uma transmissão privada não aparece. **Não testado:** uma transmissão privada ou não listada de ponta a ponta, e o pedido na criação num canal com os recursos avançados já ativados. |
| Mira na visão em primeira pessoa | Vista na noite de 2026-12-25 depois de `crosshair 1`; a imagem publicada já abre o jogo com ela. |
| Transmissão preta numa partida nova | **Corrigido na noite de 2026-12-25.** Numa partida nova, com o jogo aberto do zero, o jogo mostrava o mundo todo preto (o console dele continuava desenhado, e a placa de vídeo e o codificador funcionavam) e a transmissão saía preta inteira; mandar `retry` ao console do jogo trazia a imagem de volta. A causa foi provada: numa partida nova o sistema de casters manda a conta entrar de novo no servidor; nessa reentrada o servidor já a lista como ativa cerca de 15 segundos antes de o jogo desenhar a partida, e os dois comandos de modo de vídeo enviados nesses segundos a um jogo recém-aberto deixavam a imagem preta. A correção tem duas metades: o plugin 1.5.2 só registra a conta como caster 10 segundos depois de o jogo dela estar ativo, e o programa só toma o jogo por pronto quando a posição da câmera muda (ou depois de um minuto). Visto em produção em duas partidas novas seguidas, com um jogador: a transmissão começou 1 min 51 s e 1 min 36 s depois de o jogo ser aberto, com imagem. **Não testado:** uma partida inteira de 8 jogadores, uma troca de mapa durante uma transmissão com a regra nova, e uma partida sem ninguém para assistir (o limite de um minuto só tem testes unitários). Se uma transmissão sair preta mesmo assim, mande `retry` ao console do jogo e confira a versão do plugin no servidor de jogo. |
| Contêiner parado e iniciado de novo | Na noite de 2026-12-25, um contêiner parado e iniciado de novo (o mesmo contêiner, não um recriado) reiniciava sem parar: o servidor de som não subia com os arquivos da execução anterior. O script de início passou a apagá-los, e com ele o mesmo contêiner voltou duas vezes em produção. Desligar e ligar a máquina com o script corrigido foi testado na mesma noite, às 23:29: o contêiner voltou sozinho, sem os reinícios. |
| Jogo controlado pela porta do console | Testado no Windows. |
| Captura, atraso de um minuto, fim da partida, jogo ou captura que para | Testado no Windows contra um servidor RTMP local. |
| Imagem do contêiner: tela, som, captura, atraso | Testado com um substituto no lugar do jogo. |
| Duas transmissões ao mesmo tempo em um canal do YouTube | Vistas em produção em 2026-12-26, por cerca de 25 minutos, com um jogador em cada servidor de jogo: as duas abriram e encerraram sozinhas, e a placa de vídeo ficou em cerca de metade do uso, com duas sessões de NVENC. **Não visto:** duas partidas cheias ao mesmo tempo, por horas. |
| Cliente da Steam dentro do contêiner | Testado no Ubuntu Server 24.04: instala, faz login, guarda o login no volume e baixa o jogo. A Steam em si desenha sem a placa de vídeo. |
| O jogo dentro do contêiner | Testado na mesma máquina contra um servidor de jogo local no ZoneMod: o programa abriu o jogo, a conta entrou e ficou nos espectadores, a câmera acompanhou um jogador, e o vídeo chegou a um servidor RTMP local em 1280x720 com som, um minuto atrasado. Quando a partida acabou, a transmissão seguiu até a fila esvaziar e o jogo foi fechado. |
| NVENC dentro do contêiner | Testado no Ubuntu Server 24.04 com uma GTX 1060 e o driver 580. |
| Desenho pela placa de vídeo dentro do contêiner (VirtualGL) | Testado com o jogo, na mesma máquina. |
| Projeto no Google Cloud, tela de consentimento, cliente OAuth e refresh token do canal | Feito de verdade em 2026-12-24, como o passo 3 de [Instalação](#instalação) descreve. O refresh token foi conferido lendo o canal pela API. |
| API do YouTube contra o serviço real | Visto em produção em 2026-12-25, com partidas de verdade e transmissões públicas de verdade: criar a transmissão, ligá-la à chave de stream, entrar no ar, mudar o título e encerrar funcionaram. Em 2026-12-24, com as transmissões ao vivo ainda bloqueadas no canal, o YouTube tinha recusado criar a transmissão (`403 livePermissionBlocked`) e o programa tentou de novo uma vez por minuto até a partida acabar. Depois disso o programa passou também a apagar a transmissão que não pôde ser ligada à chave de stream ou que nunca entrou no ar, e a seguir numa transmissão nova quando o YouTube encerra uma no meio da partida, até as transmissões por partida que o site diz (três quando ele não diz): depois da última, o resto da partida não é transmitido. **Visto** contra o YouTube em 2027-01-01, numa live de teste, menos a transmissão apagada porque não pôde ser ligada à chave de stream, que só tem testes unitários. |

## Créditos

Este projeto usa o trabalho de outras pessoas. Nada disso é meu: cada item pertence ao seu autor, e está citado aqui para que ninguém o tome por parte deste projeto.

| O que | Autores | De onde vem | Está neste repositório? |
| --- | --- | --- | --- |
| As imagens dos sobreviventes, dos infectados e das armas na HUD | Valve, do Left 4 Dead 2 | O jogo | Sim, em `src/L4D2MatchStream/Hud/Assets` |
| Roboto Condensed, a fonte da HUD | The Roboto Project Authors | [github.com/googlefonts/roboto-classic](https://github.com/googlefonts/roboto-classic), SIL Open Font License 1.1 | Sim, em `src/L4D2MatchStream/Hud/Assets/fonts`, com a licença dela |
| Noto, a fonte dos nomes para os quais a Roboto Condensed não tem letras | Google e Adobe | Os pacotes `fonts-noto-core` e `fonts-noto-cjk` do Ubuntu, SIL Open Font License 1.1 | Não. Está na imagem do contêiner |
| Left 4 Dead 2 HD REMASTERED 2.0, as texturas e os modelos dos mapas em definição maior | Publicado na Workshop da Steam por ClipoDEL | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=312294075) | Não. O programa o baixa para a máquina que transmite |
| Informal Skyboxes v2 [Quality4Dead] w/o Color Correction, os céus dos mapas | Publicado na Workshop da Steam por Szalik | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=1992392095) | Não. O programa o baixa para a máquina que transmite |
| Bill The Insane Rat, o sobrevivente Bill como um rato | Publicado na Workshop da Steam por Dastan | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=2988139377) | Não. O programa o baixa para a máquina que transmite |
| Ellis The Insane Rat, o sobrevivente Ellis como um rato | Publicado na Workshop da Steam por Dastan | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3000749287) | Não. O programa o baixa para a máquina que transmite |
| HD Smoother Loading Icon, o ícone de carregamento do jogo em definição maior | Publicado na Workshop da Steam por ozni; texturas de Royami-kun | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=2888955831) | Não. O programa o baixa para a máquina que transmite |
| HD RNG Stuffed Animals, outras pelúcias no Dark Carnival | Publicado na Workshop da Steam por Eileen; modelos de StarMarine614 (Roblox), levados ao Garry's Mod por Pinkolol16 | [Workshop da Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=793890031) | Não. O programa o baixa para a máquina que transmite |
| `caster_system.inc` | CanadaRox, Forgetest | [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins), distribuído com o [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), GPL-3.0 | Sim, em `plugins/left4dead2/addons/sourcemod/scripting/include`, copiado como é, só para o plugin da câmera compilar |
| `readyup.inc` | CanadaRox, Target | O mesmo | Sim, na mesma pasta, copiado como é, pelo mesmo motivo |

Um arquivo de outro autor que está neste repositório está aqui apenas versionado: continua sendo propriedade do autor. Se você é autor de um deles e quer que seja removido, ou creditado de outra forma, abra uma [issue](https://github.com/altair-sossai/l4d2-match-stream/issues) e isso é feito. O mesmo vale para qualquer addon acrescentado depois: ele entra nesta lista, com os autores e o endereço na Workshop, antes de ser usado.

## Licença

O programa está sob a [licença MIT](LICENSE). Os plugins estão sob a [GPL-3.0](plugins/LICENSE), como o SourceMod exige.
