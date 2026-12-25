# Glossário

[← A jornada de uma transmissão](03-jornada-de-uma-transmissao.md) · [Início](../README.md) · Próximo: [Contêineres e Docker →](../02-fundamentos/01-conteineres-e-docker.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** todos os termos de Linux, Docker, vídeo, Steam, SourceMod e do próprio projeto que aparecem nesta wiki, em ordem alfabética, cada um com uma definição curta e o link da página que o explica de verdade.

Use esta página como dicionário, não como leitura corrida. A coluna **Onde** aponta para a página em que o termo é ensinado; a definição daqui é só o suficiente para não travar a leitura.

## Termos

| Termo | Significado | Onde |
|---|---|---|
| **AAC** | *Advanced Audio Coding*, o formato em que o som é comprimido (160 kbit/s, 48 kHz). | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Addon** | Conteúdo extra que o jogo carrega da pasta `left4dead2/addons` (um HUD diferente, por exemplo). O servidor só deixa casters carregarem os seus, e só com um modo de partida ativo. O carregamento depois do registro como caster: **não testado**. | [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md) |
| **Anti-ghosting** | Impedir o *ghosting*: usar a transmissão para ver onde o outro time está. A defesa do projeto é o atraso de pelo menos 1 minuto. | [O projeto](01-o-projeto.md#2-o-atraso-anti-ghosting) |
| **AppArmor** | Mecanismo de segurança do Linux que limita, por um perfil, o que cada programa pode fazer (arquivos, montagens, capacidades). O Docker aplica um perfil padrão aos contêineres; o projeto o desliga (`apparmor:unconfined`) para a Steam funcionar. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **Atraso** | Tempo mínimo entre um segmento ficar pronto e ser enviado. Vem do site, por servidor ("Atraso da transmissão, em segundos", de 60 a 900; vazio vale 60), dentro do plano de transmissão (`DelayInSeconds`). Desde 2026-12-24 não é mais uma configuração do programa nem aparece na API pública. Sempre limitado a ficar entre 1 e 15 min, e fixo do começo ao fim de cada transmissão. O mesmo atraso segura as mudanças de título. | [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md), [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md) |
| **Biblioteca opcional** | Jeito de um plugin SourceMod usar a função de outro **se ele estiver carregado** e funcionar igual se não estiver (`#undef REQUIRE_PLUGIN`, `LibraryExists`, `OnLibraryAdded`/`OnLibraryRemoved`). | [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md) |
| **bubblewrap** | Programa do Linux que cria um ambiente isolado sem precisar ser root, usando *user namespaces*. É a base do pressure-vessel. | [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) |
| **Buffer (pasta de)** | `/var/lib/match-stream/buffer`: onde os segmentos esperam o atraso. Fica fora do volume e é esvaziada a cada transmissão. | [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |
| **`callvote`** | Comando com que um jogador abre uma votação nativa do jogo. `callvote Kick <userid>` contra a conta de transmissão é bloqueado pelo `l4d2_broadcast_accounts` (em 2026-12-24 a votação não começou). | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **Caster** | Papel do `caster_system` (o do comando `!cast`) para quem transmite: não é tirado pelo `sm_kickspecs` e pode carregar addons. O plugin da câmera registra a conta de transmissão como caster. | [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md) |
| **Chave de stream** | No YouTube, o ponto fixo para onde o vídeo é enviado (um `liveStream` da API). É reaproveitada entre lives. Cada servidor de jogo tem a sua, que o programa acha ou cria no canal com o **identificador público do servidor** como nome. Até 2026-12-24 esta wiki a chamava de "chave de transmissão", e o nome vinha da configuração `StreamTitle`, que não existe mais. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Chave de transmissão** | A chave com que o programa se apresenta ao **site** (`Stream__Hub__Key`), no formato `<id público do servidor>:<segredo>`. É gerada na aba **Chave de transmissão** do servidor de jogo, na administração, e mostrada uma única vez (o site guarda só o *hash*). Serve para duas coisas: ler o plano de transmissão e pedir o token de acesso ao canal. Não é a chave do servidor de jogo (aba **Chave**), nem a chave de stream do YouTube. | [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md), [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| **Comandos de conexão (`ConnectedCommands`)** | Comandos de console enviados quando o jogo termina de carregar um mapa, antes de a captura começar, e de novo a cada verificação (15 s) enquanto o jogo está no servidor: `hidepanel info`, `gameui_hide`, `net_graph 0`, `cl_showpos 0`. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **Compose (Docker Compose)** | Arquivo que descreve vários contêineres de uma vez. Aqui, um serviço por servidor de jogo. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **confogl** | O sistema (`confoglcompmod`) que carrega um modo de partida: fixa ConVars, carrega os plugins da lista do modo e descarrega os outros. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **Conta de transmissão** | A conta Steam usada só para transmitir, uma por servidor de jogo. O SteamID64 dela fica no campo "Conta de transmissão" do servidor, no site. | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **Contêiner** | Um processo (ou grupo de processos) rodando isolado do resto da máquina, com os próprios arquivos, rede e processos, mas usando o mesmo núcleo do sistema. Aqui, um por servidor de jogo. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **ConVar** | *Console variable*: uma variável de configuração do jogo ou de um plugin, mudada pelo console ou por um `.cfg` (`stream_camera_min_seconds`, por exemplo). | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **Cota (da API do YouTube)** | O limite diário de uso da YouTube Data API por projeto do Google Cloud, medido em unidades (10.000 por dia, por padrão). | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Deploy** | Levar uma versão nova do programa para a máquina onde ele roda. Aqui: baixar a imagem nova e recriar cada contêiner, feito por uma pipeline que roda na própria máquina. | [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) |
| **Diário da transmissão (`BroadcastJournal`)** | A classe que acompanha uma transmissão: lê as partidas do servidor no site, uma vez por minuto, e decide **quando** o título e a descrição mudam (com o atraso). | [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md) |
| **Diretor da câmera** | A parte do plugin `l4d2_stream_camera` que leva a câmera para a ação, desde a versão `1.5.0`: soma pontos (interesse) a cada jogador pelo que acontece com ele e mostra quem tem mais. Desliga com `stream_camera_director 0`. | [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#a-ação-o-interesse-de-cada-jogador) |
| **Drenar (`Draining`)** | O estado depois de a partida acabar: jogo e captura fechados, a fila ainda sendo enviada. Termina quando a fila esvazia ou depois do atraso + 2 min. | [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md) |
| **Entrypoint** | O comando que roda quando o contêiner sobe. Aqui, `tini -- stream-entrypoint`, que liga a tela, o som, a Steam e o programa. | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **Environment (do GitHub)** | Um "ambiente" de um repositório no GitHub, com regras próprias. O ambiente `homelab` só aceita a branch `main`. Ele não exige mais a aprovação de uma pessoa: o revisor obrigatório foi tirado em 2026-12-24, e o deploy é automático. | [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) |
| **Espectador** | Quem está no servidor sem estar em um time (time 1). Assiste pela câmera de um jogador, em primeira ou terceira pessoa. A conta de transmissão fica sempre aqui. | [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md) |
| **Estado do jogo (`GameState`)** | O que o programa sabe sobre o jogo ao perguntar pelo console: `Offline` (fora de um servidor), `Loading` (no servidor, ainda carregando o mapa) ou `Playing` (dentro do mapa). A captura só começa em `Playing`. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **ffmpeg** | Programa de linha de comando que lê, converte e envia áudio e vídeo. O projeto usa dois: um captura e codifica, o outro envia. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Fila de segmentos** | A estrutura (`SegmentQueue`) que guarda cada segmento com a hora em que ficou pronto e só o libera depois do atraso. | [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |
| **FLV** | *Flash Video*, o formato de empacotamento que o RTMP transporta. O `ffmpeg` do envio reempacota de MPEG-TS para FLV. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **`getpos`** | Comando de console que imprime a posição do jogador (`setpos x y z`). Enquanto o mapa carrega, não responde ou responde zero; é como o programa sabe que o carregamento terminou. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **GHCR** | *GitHub Container Registry*, onde a pipeline publica a imagem (`ghcr.io/altair-sossai/l4d2-match-stream`). | [Pipelines](../04-operacao/05-pipelines.md) |
| **H.264** | O formato em que o vídeo é comprimido. Aqui é codificado pela placa de vídeo (`h264_nvenc`), na taxa de bits escolhida no site (12000 kbit/s no padrão; 6000 até 2026-12-24). | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Hibernação** | Estado em que o servidor de jogo vazio para de processar. Ao sair dela (`OnServerExitHibernation`), o `l4d2_broadcast_accounts` relê a conta do site. Uma conta de transmissão esquecida no servidor o impede de hibernar; por isso o plugin a desconecta depois de `l4d2_broadcast_alone_timeout` segundos sozinha. | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **Histerese** | Exigir um tempo para ligar (`StartAfterSeconds`, 30 s por padrão) e outro, maior, para desligar (`StopAfterSeconds`, 300 s), para a decisão não oscilar. Os dois vêm do site, no plano de transmissão. | [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| **`hl2_linux`** | O nome do processo do jogo no Linux (iniciado por `hl2.sh`). O programa sabe que o jogo está aberto procurando um processo com esse nome. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **Hub (o site)** | O L4D2 PlayStats Hub: a aplicação web que sabe quem está em cada servidor, guarda a conta de transmissão e o atraso de cada um e publica as estatísticas das partidas. | [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| **HUD de espectador** | As informações que o ZoneMod desenha na tela de quem assiste (plugin `spechud`). É parte do que a comunidade espera ver na transmissão. | [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md) |
| **Imagem** | O pacote, só de leitura, a partir do qual um contêiner é criado: sistema, programas e arquivos. A deste projeto não tem o jogo nem conta. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **Imunidade** | Número de um admin do SourceMod. Com `sm_immunity_mode 1`, um admin não consegue usar comandos contra outro de imunidade maior. A conta de transmissão recebe 101; o site dá no máximo 100. | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **Ingestão (endereço de envio)** | O endereço RTMP para onde o vídeo é mandado. No YouTube, é o endereço do servidor mais o nome da chave de stream. | [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| **Lerp** | O tempo de interpolação do cliente: quanto ele desenha os outros jogadores "no passado" para suavizar o movimento. Com o padrão do jogo (100 ms), o ZoneMod avisava "movido para espectador por lerp"; os argumentos `+cl_interp...` resolvem. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **Linger** | Opção do `systemd` (`loginctl enable-linger`) que mantém os serviços de um usuário rodando mesmo sem ele estar logado, e os inicia quando a máquina liga. É o que deixa o runner do deploy funcionar sem direitos de administrador. | [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) |
| **Live (transmissão)** | No YouTube, o evento que o público abre (um `liveBroadcast` da API), com título, descrição e privacidade. Cada partida ganha uma. `Live` também é o nome de um estado da sessão. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Modo de partida** | Uma configuração competitiva carregada no servidor (ZoneMod, NeoMod). Ao carregar, descarrega todo plugin que não está na lista dela. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **Modo `legacy`** | Modo do NVIDIA Container Toolkit (`mode = "legacy"`) em que o contêiner recebe também as bibliotecas de 32 bits do driver. No modo padrão elas não vinham, e o jogo é de 32 bits. | [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md) |
| **MOTD** | *Message of the day*: o painel de boas-vindas que o servidor mostra a quem entra. Cobria a imagem; é fechado com `hidepanel info`. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **MPEG-TS** | *MPEG Transport Stream*, formato de empacotamento feito para transmissão: arquivos `.ts` podem ser emendados um no outro. É o formato dos segmentos. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **MVP** | *Most valuable player*: o jogador de mais destaque de uma partida. Aqui, quem tem mais prêmios de MVP na partida (dano a infectados especiais + infectados comuns); no empate, quem causou mais dano aos especiais. Aparece na descrição da live. | [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md) |
| **Native** | Função que um plugin SourceMod oferece aos outros. `L4D2Broadcast_IsBroadcastAccount(client)` é a native deste projeto. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **noVNC** | Cliente VNC que roda no navegador. Com o `websockify`, serve a tela remota em `http://localhost:6081/vnc.html`. | [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) |
| **NVENC** | O codificador de vídeo que fica dentro das placas NVIDIA. O `ffmpeg` o usa como `h264_nvenc`. | [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md) |
| **NVIDIA Container Toolkit** | O componente que entrega a placa de vídeo e as bibliotecas do driver a um contêiner (`runtime: nvidia` no Compose). | [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md) |
| **OAuth** | O protocolo pelo qual o dono do canal autoriza o programa a agir em nome dele, sem entregar a senha. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Placar (no título)** | Os pontos de cada time no jogo que está no ar, como `812 x 640`. Vem das estatísticas do site: muda quando um mapa termina, não durante a rodada. | [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md) |
| **Plano de transmissão** | O que o site responde a `GET /api/broadcast/settings`, pedido com a chave de transmissão: o identificador público do servidor, se a transmissão está ligada, o molde do título, a privacidade, os jogadores necessários, os segundos para começar e para terminar, o atraso e, desde 2026-12-24, o vídeo (largura, altura, quadros por segundo e taxa de bits). No código, `BroadcastPlan`. O programa o lê ao iniciar e a cada 1 min (`SettingsInterval`), e fica com o último quando o site não responde. | [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| **Porta de console** | Porta TCP local (`-netconport 27999`) em que o jogo aceita comandos de console em texto puro. É como o programa pergunta `status` e `getpos`, limpa a tela e manda `quit`. | [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| **pressure-vessel** | A ferramenta com que a Steam roda programas dentro de um contêiner próprio (via bubblewrap). É por causa dela que a Steam exige *user namespaces*. | [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) |
| **PulseAudio** | Servidor de som do Linux. No contêiner ele tem um dispositivo falso (`stream`); o `ffmpeg` grava de `stream.monitor` o que o jogo tocou. | [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) |
| **Quadro-chave** | Um quadro do vídeo que se decodifica sozinho, sem depender dos anteriores. Cada segmento precisa começar com um (`-force_key_frames`). | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Qualidade do vídeo** | Três campos da aba **Transmissão** do servidor de jogo, no site: o tamanho (720p ou 1080p; padrão 1080p), os quadros por segundo (30 ou 60; padrão 60) e a taxa de bits (de 2000 a 20000 kbit/s, ou automática: 12000 para 1080p a 60). Chegam ao programa no plano de transmissão e valem a partir da transmissão seguinte. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24) |
| **Refresh token** | Credencial de longa duração do OAuth: equivale à senha do canal para o que a API permite. Desde 2026-12-24 fica **só no site**, criptografada (Administração > Configurações > Transmissões), e é o site que a troca no Google por um token de acesso. Nunca chega à máquina que transmite. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Rodada (da captura)** | Os quatro dígitos no começo do nome do segmento (`0001-`). Cresce a cada vez que o `ffmpeg` da captura é iniciado; quando muda, o `ffmpeg` do envio é reaberto. | [Captura](../03-codigo/04-captura.md) |
| **RTMP** | *Real-Time Messaging Protocol*, o protocolo (sobre TCP) pelo qual o vídeo ao vivo é enviado ao YouTube. RTMPS é o mesmo com criptografia. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md) |
| **Runner (auto-hospedado)** | O programa do GitHub Actions que executa os passos de um workflow. "Auto-hospedado" (*self-hosted*) é o que roda numa máquina sua, em vez de numa máquina do GitHub. O do projeto roda na máquina de transmissão, com a etiqueta `homelab`, e é quem faz o deploy. | [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) |
| **seccomp** | Filtro do núcleo do Linux que limita quais chamadas de sistema um processo pode fazer. O Docker aplica um filtro padrão; o projeto o desliga (`seccomp:unconfined`). | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **Segmento** | Um pedaço de 2 s de vídeo e som, num arquivo `.ts` que começa em um quadro-chave. A unidade da fila. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Sessão** | Uma transmissão do começo ao fim, do ponto de vista do programa. Passa pelos estados `Idle`, `Starting`, `Live` e `Draining`. | [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md) |
| **SHA-256 (resumo)** | Um número calculado a partir do conteúdo de um arquivo; qualquer mudança no arquivo muda o número. O `Dockerfile` confere o dos dois pacotes do VirtualGL antes de instalar. | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **`.smx`** | O plugin SourceMod compilado (o `.sp` é o fonte). Fica versionado no git, e a pipeline confere que ele é o resultado do fonte. | [Pipelines](../04-operacao/05-pipelines.md) |
| **SourceMod** | A plataforma de plugins para servidores de jogos do motor Source. Os plugins rodam dentro do servidor de jogo. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **SourcePawn** | A linguagem em que os plugins SourceMod são escritos. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |
| **SourceTV** | O recurso do motor Source em que o próprio servidor gera uma câmera para espectadores. **Não é usado** aqui. | [O projeto](01-o-projeto.md#1-cliente-real--sourcetv) |
| **SSIM** | Medida de quanto um vídeo comprimido se parece com o original, quadro a quadro: quanto mais perto de 1, mais parecido. Foi a régua usada em 2026-12-24 para escolher a taxa de bits e o `preset`. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24) |
| **Steam Guard** | A segunda etapa do login da Steam (um código). É digitada pela pessoa, uma vez, pela tela remota. | [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |
| **Steam Linux Runtime 1.0 (scout)** | Um conjunto de bibliotecas antigas de 32 bits (libpng12, libgcrypt11, gtk2...) que a Steam instala junto com o jogo. O jogo é aberto dentro dele, pelo `run.sh`. | [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) |
| **SteamID64** | O número de 17 dígitos que identifica uma conta Steam. É o que o site guarda e o que os plugins comparam. | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| **`stop_grace_period`** | No Compose, quanto tempo o Docker espera um contêiner parar sozinho antes de matá-lo. Aqui, 45 s, para o programa fechar o jogo e encerrar a transmissão. | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **`stream-game`** | O script da imagem ([`game.sh`](../../deploy/docker/game.sh)) que abre o jogo direto, sem pedir à Steam. | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **`systempaths=unconfined`** | Opção do Docker que deixa de esconder e de travar partes de `/proc` e `/sys` dentro do contêiner. Uma das três opções afrouxadas para a Steam. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **Tick (passo)** | Uma volta do laço do programa: uma chamada a `StreamDirector.TickAsync`, a cada 1 s. | [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md) |
| **tini** | Um "init" mínimo para contêineres: é o primeiro processo, repassa sinais aos outros e recolhe processos órfãos. | [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| **Token de acesso** | Credencial de curta duração (cerca de uma hora) que acompanha cada chamada à API do YouTube. O programa a pede ao site (`POST /api/broadcast/youtube-token`, com a chave de transmissão) antes de criar, renomear e encerrar cada live. É a única credencial do YouTube que chega à máquina. | [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md), [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| **User namespace** | Recurso do Linux em que um processo ganha a própria tabela de usuários (pode ser "root" lá dentro sem ser root fora). A Steam nova exige criar um; o Ubuntu 24.04 e o perfil padrão do Docker dificultam. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **`VideoFormat`** | A classe que carrega o vídeo de uma transmissão (largura, altura, quadros por segundo, taxa de bits) e troca os marcadores `{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}` e `{videoBuffer}` nos argumentos do jogo e do `ffmpeg`. O diretor escolhe um por transmissão. | [Captura](../03-codigo/04-captura.md#videoformat-o-vídeo-da-transmissão) |
| **`video.txt`** | O arquivo em que o jogo guarda os gráficos (`left4dead2/cfg/video.txt`). O `stream-game` escreve nele o antisserrilhado e o filtro anisotrópico de `GAME_VIDEO_SETTINGS`, porque o jogo não os aceita pela linha de comando. | [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings) |
| **VirtualGL** | Programa (`vglrun`) que faz um aplicativo desenhar na placa de vídeo e copia o resultado para uma tela que não tem placa (o `Xvfb`). Só o jogo passa por ele; a Steam, não. | [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md) |
| **VNC** | Protocolo para ver e controlar uma tela à distância. No contêiner, `x11vnc` mostra a tela virtual; só liga com `VNC_PASSWORD`. | [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) |
| **Volume** | Uma pasta que o Docker guarda fora do contêiner e que sobrevive quando ele é recriado. Aqui: `/home/stream`, com o login da Steam e o jogo. | [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) |
| **Wake on LAN** | Ligar um computador mandando um pacote pela rede. Ideia para ligar a máquina só quando houver jogo; **não testado**. | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |
| **Worker** | Um programa .NET sem tela e sem API, que roda um serviço em segundo plano (`BackgroundService`) até ser parado. | [Um worker em .NET](../02-fundamentos/08-dotnet-worker.md) |
| **`x11grab`** | A entrada do `ffmpeg` que grava uma tela X11. Aqui, a tela virtual `:0`, a 60 quadros por segundo. | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md) |
| **Xvfb** | *X virtual framebuffer*: um servidor de tela que desenha só na memória, sem monitor e sem placa de vídeo. No contêiner a tela tem sempre 1920x1080; a janela do jogo ocupa o canto superior esquerdo, com o tamanho escolhido no site. | [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md) |
| **YouTube Data API v3** | A API pela qual o programa acha ou cria a chave de stream, cria a live, liga as duas, muda o título e a descrição e encerra. Contra o serviço real: **não testado**. | [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| **ZoneMod** | A configuração competitiva de versus usada nos servidores da comunidade. Traz o `caster_system`, o HUD de espectador e as verificações de que a conta precisou ser poupada. | [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Imagem** × **contêiner** × **volume** | A imagem é o molde (igual para todos). O contêiner é o molde rodando (um por servidor). O volume é o que cada contêiner guarda para não perder (login e jogo) |
| **seccomp** × **AppArmor** | seccomp filtra **chamadas de sistema** (o que o processo pede ao núcleo). AppArmor limita **recursos** por perfil (arquivos, montagens). São duas travas diferentes, e as duas foram desligadas |
| **Xvfb** × **VirtualGL** | Xvfb é **onde** a janela aparece (uma tela na memória, sem placa). VirtualGL é **quem desenha** o conteúdo do jogo na placa e copia para essa tela |
| **VirtualGL** × **NVENC** | Os dois usam a placa, para coisas diferentes: VirtualGL **desenha** o jogo; NVENC **comprime** o vídeo capturado |
| **MPEG-TS** × **FLV** × **RTMP** | MPEG-TS e FLV são **embalagens** de vídeo (a dos segmentos e a do envio). RTMP é o **transporte**. O conteúdo (H.264 + AAC) é o mesmo nos três |
| **Segmento** × **quadro-chave** | O segmento é um arquivo de 2 s. O quadro-chave é o primeiro quadro dele, o que permite começar a ver o vídeo a partir dali |
| **Chave de stream** × **live** | A chave de stream é o encanamento (fixa, uma por servidor de jogo). A live é o evento (nova a cada partida). A API liga uma à outra |
| **Chave de transmissão** × **chave de stream** × **chave do servidor de jogo** | A de transmissão é do site, para o **programa** (vai no `.env`). A de stream é do **YouTube**, para o vídeo (o programa a recebe da API). A do servidor de jogo é do site, para o **`srcds` e os plugins**. Três chaves, três donos |
| **Refresh token** × **token de acesso** | O refresh token dura muito e fica só no site. O token de acesso dura cerca de uma hora, é o site que o obtém, e o programa pede um novo a cada vez que vai falar com o YouTube |
| **Configuração do programa** × **plano de transmissão** | A primeira vem da imagem e do `.env`, e é lida uma vez, ao iniciar. O segundo vem do site, e é relido a cada minuto |
| **Diretor da sessão** × **diretor da câmera** | O da sessão é do **programa** (`StreamDirector`): decide quando abrir o jogo e quando a transmissão começa e termina. O da câmera é do **plugin**, no servidor de jogo: decide qual jogador aparece |
| **Atraso** × **latência** | Atraso é o minuto **de propósito**, na fila. Latência é a demora **inevitável** do caminho (codificar, enviar, o YouTube processar). O público sente a soma |
| **Tick** × **`PollInterval`** × **`CheckInterval`** | O programa dá um passo a cada 1 s; pergunta ao site a cada 10 s; confere o jogo e a captura a cada 15 s |
| **SourceMod** × **SourcePawn** × **ZoneMod** × **confogl** | SourceMod é a plataforma de plugins. SourcePawn é a linguagem. ZoneMod é uma configuração competitiva feita de plugins e arquivos `.cfg`. confogl é o plugin que carrega essa configuração |
| **Native** × **ConVar** × **comando** | Native é uma função chamada por **outro plugin**. ConVar é uma **variável** de configuração. Comando é algo que **alguém digita** (`!cast`, `sm_kick`) |
| **Conta de transmissão** × **caster** × **admin** | A conta é uma conta Steam. Caster é um papel que o plugin dá a ela. A entrada de admin "Broadcast account" existe só para carregar a imunidade 101: não dá permissão nenhuma |
| **Steam** × **Steam Linux Runtime** × **pressure-vessel** | A Steam é o cliente (login, download). O Steam Linux Runtime é um pacote de bibliotecas para jogos. O pressure-vessel é a ferramenta que a Steam usa para rodar coisas isoladas. O projeto usa as duas primeiras e contorna a terceira ao abrir o jogo direto |
| **Captura** × **envio** | A captura grava **agora** e escreve no disco. O envio lê do disco o que foi gravado **há um minuto**. São dois processos, e um não conhece o outro |

## Números que aparecem na wiki

| Número | O que é | Definido em |
|---|---|---|
| 1 s | Intervalo entre dois passos do programa (`TickInterval`) | [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs) |
| 10 s | Intervalo entre duas perguntas ao site (`PollInterval`) e tempo limite de cada uma (`Timeout`) | [`HubSettings.cs`](../../src/L4D2MatchStream/Settings/HubSettings.cs) |
| 1 min | Intervalo entre duas leituras do plano de transmissão (`SettingsInterval`); 10 s enquanto o site ainda não respondeu nenhuma vez | `HubSettings.cs`, `StreamDirector.cs` |
| 4 (de 1 a 30; eram 6 até 2026-12-24) | Jogadores humanos nos dois times para contar como partida ("Jogadores necessários para transmitir"; `MinimumPlayers` no plano) | O site: aba **Transmissão** do servidor de jogo |
| 30 s (de 0 a 600) / 300 s (de 30 a 3600) | Tempo para a partida "começar" (`StartAfterSeconds`) / "acabar" (`StopAfterSeconds`) | O site: aba **Transmissão** |
| ≈ 1 hora | Validade do token de acesso que o site entrega ao programa | A resposta do Google, repassada pelo site |
| 1 min | Pausa depois de uma criação de transmissão recusada, antes da tentativa seguinte (`BroadcastRetryInterval`) | `AppConsts.cs` |
| 3 min | Prazo para o jogo entrar no servidor na primeira vez (`StartTimeout`) | [`GameSettings.cs`](../../src/L4D2MatchStream/Settings/GameSettings.cs) |
| 15 s | Intervalo das conferências do jogo e da captura (`CheckInterval`) | `GameSettings.cs` |
| 90 s | Espera entre duas tentativas de entrar de novo (`JoinTimeout`) | `GameSettings.cs` |
| 27999 | Porta de console do jogo (`ConsolePort`) | `GameSettings.cs` |
| 1 min | Intervalo entre duas leituras das partidas do servidor (`MatchesInterval`) | `HubSettings.cs` |
| 1 MB | Tamanho máximo de uma resposta do site (`HubResponseMaxBytes`) | `AppConsts.cs` |
| 2 s / 0,5 s | Quanto o programa escuta a resposta do `status` e do `getpos` / de outros comandos | [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs) |
| 10 s | Prazo para o jogo fechar depois do `quit`; prazo para um `ffmpeg` sair antes de ser morto | `AppConsts.Game.cs`, [`AppConsts.Capture.cs`](../../src/L4D2MatchStream/AppConsts.Capture.cs) |
| 2 s | Duração de um segmento (`SegmentSeconds`) | [`CaptureSettings.cs`](../../src/L4D2MatchStream/Settings/CaptureSettings.cs) |
| 15 s | Sem segmento novo por esse tempo, a captura é dada como travada (`CaptureStallTimeout`) | `AppConsts.Capture.cs` |
| 250 ms | Intervalo em que a pasta de segmentos é olhada (`PublisherScanInterval`) | `AppConsts.Capture.cs` |
| 2 s | Espera antes de reenviar um segmento que falhou (`PublisherRetryInterval`) | `AppConsts.Capture.cs` |
| 8 | Fatias em que cada segmento é escrito no envio (`PublishSlices`) | `AppConsts.Capture.cs` |
| **60 s** | O atraso, quando o campo do site está vazio (`DelayInSeconds` no plano) | O site: aba **Transmissão** |
| 60 a 900 s | Os limites do atraso: o site só aceita valores nessa faixa, e o programa confere de novo (`MinimumDelaySeconds`, `MaximumDelaySeconds`) | `AppConsts.cs` |
| 640x360 a 3840x2160, 15 a 60, 500 a 51000 | Os limites do vídeo do plano (largura e altura, quadros por segundo, kbit/s): um número fora deles vira o limite mais próximo. De 2026-12-24 | `AppConsts.cs` |
| 30 s | Quanto o programa espera por uma resposta do YouTube (`YouTubeTimeout`). De 2026-12-24 | `AppConsts.YouTube.cs` |
| 100 / 5000 | Máximo de caracteres do título / da descrição da live (`TitleMaxLength`, `DescriptionMaxLength`) | `AppConsts.cs` |
| 30 s | Intervalo mínimo entre duas mudanças de título e descrição (`DescriptionSendInterval`) | `AppConsts.cs` |
| 45 s | Prazo que o Docker dá ao contêiner para parar (`stop_grace_period`) | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| 2 min | Folga para a fila esvaziar depois do atraso (`DrainGrace`) | `AppConsts.cs` |
| 1920x1080 | Tamanho da tela virtual, fixo (`SCREEN_WIDTH`, `SCREEN_HEIGHT`). Era 1280x720 até 2026-12-24 | [`Dockerfile`](../../Dockerfile) |
| **1080p, 60, 12000 kbit/s** | O vídeo padrão do site: tamanho, quadros por segundo e taxa automática. As outras taxas automáticas: 4000 (720p a 30), 6000 (720p a 60), 8000 (1080p a 30) | O site: aba **Transmissão** |
| 2000 a 20000 kbit/s | A faixa que o site aceita para a taxa de bits do vídeo | O site: aba **Transmissão** |
| 1280x720, 60, 6000 kbit/s | O vídeo que o programa usa quando o site não o manda (`Stream:Capture:Video`). Era o vídeo fixo da imagem até 2026-12-24 | [`VideoFormat.cs`](../../src/L4D2MatchStream/Capture/VideoFormat.cs) |
| 2 s | A janela do teto da taxa de bits (`-bufsize`): sempre dois segundos da taxa (`VideoBufferSeconds`) | `AppConsts.Capture.cs` |
| `p6` | O `preset` do NVENC (era `p4` até 2026-12-24) | `deploy/docker/appsettings.json` |
| 4x / 16x | Antisserrilhado / filtro anisotrópico do jogo (`GAME_VIDEO_SETTINGS`) | [`Dockerfile`](../../Dockerfile) |
| 160k | Taxa de bits do som | `deploy/docker/appsettings.json` |
| 120 | Quadros entre dois quadros-chave (`-g 120`): 2 s a 60 quadros por segundo | `deploy/docker/appsettings.json` |
| ≈ 46 MB / ≈ 91 MB | Um minuto de fila em disco a 6000 kbit/s (60 s × 6160 kbit/s) / a 12000 kbit/s (60 s × 12160 kbit/s) | Conta |
| 0,9296 / 0,9197 | SSIM, na cena rápida, de 1080p a 12000 kbit/s / de 720p a 6000 kbit/s (medição de 2026-12-24) | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24) |
| 6080 / 6081, 6082 | Porta da tela remota no contêiner / na máquina, só em `127.0.0.1` | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| 550 | Identificador do Left 4 Dead 2 na Steam (`SteamAppId`) | [`game.sh`](../../deploy/docker/game.sh) |
| 101 / 100 | Imunidade da conta de transmissão / a maior que o site dá a um admin | `l4d2_broadcast_accounts.sp` |
| 5 min | Intervalo em que o `l4d2_broadcast_accounts` relê a conta do site | `l4d2_broadcast_accounts.sp` |
| 600 s / 5 s | Tempo que a conta de transmissão pode ficar sozinha no servidor (`l4d2_broadcast_alone_timeout`; `0` é nunca) / intervalo em que o plugin confere | `l4d2_broadcast_accounts.sp`, `cfg/playstats.cfg` do site |
| 1 s | Intervalo em que o `l4d2_stream_camera` confere a conta e a câmera | [`l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) |
| 15 a 30 s | Tempo que a câmera automática fica em um jogador enquanto nada acontece | `stream_camera_min_seconds` / `_max_seconds` |
| 4 s | Menor tempo num jogador antes de a ação em outro lugar levar a câmera | `stream_camera_action_seconds` |
| 30 | Interesse a partir do qual um jogador é "ação" para o diretor da câmera; cai pela metade a cada 5 s | `ACTION_INTEREST` em `l4d2_stream_camera.sp` |
| 30% / 30% | Chance de terceira pessoa / de mostrar um infectado | `stream_camera_third_person_chance` / `_infected_chance` |
| 20 s / 50% | Tempo que a câmera fica no Tank quando ele nasce / chance de voltar a ele em cada troca enquanto está vivo | `stream_camera_tank_seconds` / `_tank_chance` |
| 10 | Fluxos ativos ao mesmo tempo que um canal do YouTube aguenta | Limite do YouTube |
| 140 | Testes unitários, todos passando em 2026-12-24 (eram 42 em 2026-12-23; 128 antes da revisão de organização, publicada na noite de 2026-12-24) | [`tests/L4D2MatchStream.Tests`](../../tests/L4D2MatchStream.Tests) |
| **63 s** | Atraso medido no teste ponta a ponta de 2026-12-23 | [Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md) |
| **≈ 64 s** | Atraso medido na segunda rodada, em 2026-12-24, com atraso de 1 min | idem |
| 14 s / 33 s | Na segunda rodada: quando o jogo respondeu `hostname:` / quando terminou de carregar o mapa, contados de quando foi aberto | idem |
| 3,7 s | Na segunda rodada: quanto levou um `docker compose stop` no meio de uma transmissão | idem |
| 17 s | Do jogo aberto à captura iniciada, no teste de 2026-12-23 (com o programa daquele dia, que não esperava o mapa carregar) | idem |
| 25 s / ≈ 64 s | Da partida tirada do site à captura parada (com o tempo de terminar em 20 s) / da captura parada ao fim do envio | idem |
| ≈ 25% | Uso médio da placa com o jogo e a captura em 1080p a 60 quadros por segundo (medição de 2026-12-24; 13% em 720p) | [ffmpeg, captura e segmentos](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24) |
| 13% a 34%, ≈ 880 MiB | Uso da placa e memória de vídeo com o jogo desenhando por ela | [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md) |
| 1.12.0.7260 | Versão do compilador (`spcomp64`) com que o `.smx` versionado é gerado | [`plugins.yml`](../../.github/workflows/plugins.yml) |
| 3.1.5 | Versão do VirtualGL na imagem (com o SHA-256 dos dois pacotes fixado) | `Dockerfile` |
| 1.5.0 | Versão do plugin `l4d2_stream_camera` | `l4d2_stream_camera.sp` |
| 580 / 1.20 | Versão do driver NVIDIA / do NVIDIA Container Toolkit na máquina usada | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |

## ✅ Autoavaliação

1. Sem olhar a tabela: qual a diferença entre **chave de stream** e **live**? E entre **chave de stream** e **chave de transmissão**?
   <details><summary>Resposta</summary>A chave de stream é o ponto fixo de envio no YouTube, uma por servidor de jogo, reaproveitada entre partidas. A live é o evento que o público abre, criada a cada partida. A API liga uma à outra. A chave de transmissão não é do YouTube: é a chave com que o programa se apresenta ao site, para ler o plano de transmissão e pedir o token de acesso.</details>
2. Três termos desta página nomeiam travas de segurança que o projeto desligou no contêiner. Quais?
   <details><summary>Resposta</summary>seccomp (o filtro de chamadas de sistema), AppArmor (o perfil padrão do Docker) e o mascaramento de caminhos do sistema (<code>systempaths=unconfined</code>). O motivo é outro termo: <i>user namespace</i>, que a Steam precisa criar.</details>
3. Quais termos daqui são **estados da sessão**, e em que ordem eles acontecem numa transmissão sem tropeços?
   <details><summary>Resposta</summary><code>Idle</code> → <code>Starting</code> → <code>Live</code> → <code>Draining</code> (drenar) → <code>Idle</code>.</details>
4. Qual número é maior: o intervalo em que o programa pergunta ao site ou o intervalo em que ele confere o jogo?
   <details><summary>Resposta</summary>O de conferir o jogo: 15 s (<code>CheckInterval</code>), contra 10 s do site (<code>PollInterval</code>). Nenhum dos dois é mais fino que o passo de 1 s do programa.</details>
5. Dos termos desta página, quais credenciais ficam na máquina que transmite e quais ficam só no site?
   <details><summary>Resposta</summary>Na máquina: a chave de transmissão (no <code>.env</code>) e, de passagem, um token de acesso de cerca de uma hora. Só no site: o <em>refresh token</em>, o <em>client secret</em> e o <em>client ID</em> do canal. A chave de stream do YouTube o programa recebe da API a cada transmissão e não guarda em arquivo.</details>

📚 [Glossário do Docker](https://docs.docker.com/reference/glossary/) · [Documentação do ffmpeg](https://ffmpeg.org/documentation.html) · [Wiki do SourceMod](https://wiki.alliedmods.net/Category:SourceMod_Documentation) · [Glossário da API de transmissões do YouTube](https://developers.google.com/youtube/v3/live/getting-started)
