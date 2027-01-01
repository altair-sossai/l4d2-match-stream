# Primeira configuração

[← Preparar a máquina](01-preparar-a-maquina.md) · [Início](../README.md) · Próximo: [Canal do YouTube →](03-canal-do-youtube.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** para cada servidor de jogo transmitido, você cria uma conta Steam só para isso, registra a conta no site, gera ali a **chave de transmissão** do servidor, sobe o contêiner com a transmissão ainda **desligada no site** (o freio de mão), entra na Steam uma única vez pela tela remota, instala o jogo, e só então tira a senha da tela remota e liga a transmissão.

> ⚠️ **O que mudou em 2026-12-24.** Como um servidor é transmitido (ligado ou desligado, título, quem pode assistir, jogadores, tempos, atraso) passou a ser definido **no site**, na aba Transmissão do servidor, e não mais no `.env`. O `.env` encolheu para cinco linhas. Esta página descreve o desenho novo, **publicado no fim desse dia**: o site está em produção (chegou com a v0.10.92; a versão de hoje é a v0.10.96) e a máquina roda a imagem publicada. Os passos que só o dono do projeto faz (as chaves do YouTube no site, a aba Transmissão, a chave de transmissão no `.env`) foram feitos na noite de 2026-12-24, e a primeira transmissão de verdade aconteceu na manhã de 2026-12-25: a lista, com o que ficou pendente depois dela, está em [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão). No mesmo dia a **qualidade do vídeo** também passou a ser escolhida no site (três campos novos da aba Transmissão), e essa parte foi publicada em seguida (site v0.10.93). Os testes feitos estão em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

> ⚠️ **O que mudou em 2026-12-25.** A primeira transmissão de verdade mostrou cinco defeitos, e duas correções mexem no que esta página descreve: um servidor **sem modo de partida carregado** deixou de contar como partida, e o jogo passou a ser aberto com o argumento `+mat_queue_mode 0`. As correções foram publicadas em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). As duas foram vistas depois disso. No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`. E num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s. Foi um jogador e alguns minutos, não uma partida inteira ([os defeitos e as correções](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25); [o teste de produção](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).
>
> No mesmo dia **o deploy saiu deste repositório**: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados, e quem busca a imagem nova é a própria máquina ([Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)).

Referências no repositório: [`README.pt.md`](../../README.pt.md) (seções *Instalação* e *Configurações*), [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml), [`deploy/server.env.example`](../../deploy/server.env.example), [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh) e [`deploy/docker/game.sh`](../../deploy/docker/game.sh). As telas do site estão no manual dele (`l4d2-playstats-hub: docs/manual/administration.pt.md`).

⚠️ Os comandos `docker ...` rodam **na máquina**, por SSH, dentro da pasta do Compose. Os de `ssh -L` e `scp` rodam **no seu computador**. Os de `sm ...` rodam no console do **servidor de jogo**. A senha da conta Steam e o código do Steam Guard são digitados **por uma pessoa**, na tela remota; eles nunca vão para um arquivo.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Conta de transmissão** | Uma conta Steam usada só para assistir e transmitir | O espectador que o público vê. Uma por servidor de jogo |
| **SteamID64** | O número de 17 dígitos que identifica uma conta Steam | O que se cadastra no site |
| **Steam Guard** | A segunda etapa do login da Steam: um código enviado por e-mail ou gerado no celular | Pedido no primeiro login dentro do contêiner |
| **Volume** | Uma pasta que o Docker guarda fora do contêiner e que sobrevive quando o contêiner é recriado | `servidor-1-home`, montado em `/home/stream`: guarda o login da Steam e o jogo |
| **Chave de transmissão** | O segredo com que o programa se apresenta ao site, na forma `<id público do servidor>:<segredo>` | Gerada na aba **Chave de transmissão** do servidor, mostrada uma única vez. Vai em `Stream__Hub__Key`. Não é a chave do servidor de jogo, nem a chave de stream do YouTube |
| **Plano de transmissão** | A resposta do site à pergunta "como este servidor é transmitido?" | O programa a lê ao iniciar e uma vez por minuto (`GET /api/broadcast/settings`) |
| **`env_file`** | Um arquivo de texto com `NOME=valor` que o Compose transforma em variáveis de ambiente | `servidor-1.env`: o que o contêiner precisa saber **antes** de falar com o site (o endereço e a chave) |
| **VNC / noVNC** | VNC é um protocolo para ver e controlar uma tela a distância; noVNC é um cliente VNC que roda no navegador | A "tela remota": como você enxerga a tela virtual do contêiner |
| **Túnel SSH** | Uma porta do seu computador ligada, por dentro da conexão SSH, a uma porta da máquina | Como a tela remota chega ao seu navegador sem ficar exposta na rede |
| **URL `steam://`** | Um endereço que a Steam entende como comando | `steam://open/main` e `steam://install/550` |
| **Steam Linux Runtime 1.0** | Um pacote da Steam com as bibliotecas antigas de 32 bits de que os jogos antigos precisam | Instalado junto com o jogo; o contêiner precisa dos dois |

## O roteiro em um desenho

```mermaid
flowchart TD
    A["1. Criar a conta Steam<br/>de transmissão"] --> B["2. No site: a conta, a aba Transmissão<br/>(desligada) e a chave de transmissão"]
    B --> C["3. Plugins no servidor de jogo"]
    C --> D["4. Pasta com o Compose e o .env<br/>a chave e VNC_PASSWORD"]
    D --> E["5. Subir o contêiner"]
    E --> F["6. Abrir a tela remota<br/>(túnel SSH + noVNC)"]
    F --> G["7. Login na Steam<br/>(a pessoa digita)"]
    G --> H["8. Abrir a janela da Steam<br/>e instalar o jogo"]
    H --> I{"9. Jogo e Steam Linux<br/>Runtime 1.0 instalados?"}
    I -- "não" --> H
    I -- "sim" --> J["10. Tirar a senha do VNC"]
    J --> K["11. Ligar a transmissão no site"]
    K --> L["12. Preencher o perfil<br/>da conta na Steam"]
```

E quem fala com quem, na ordem do tempo:

```mermaid
sequenceDiagram
    actor P as Você
    participant S as Site (hub)
    participant G as Servidor de jogo
    participant C as Contêiner
    participant ST as Steam
    P->>ST: cria a conta e compra o jogo
    P->>S: cadastra o SteamID64 em Conta de transmissão
    P->>S: gera a chave de transmissão (mostrada uma vez)
    G->>S: GET /api/broadcast-accounts (a cada 5 min)
    S-->>G: a lista com o SteamID64 da conta
    P->>C: docker compose up -d servidor-1 (com a chave no .env)
    C->>S: GET /api/broadcast/settings (com a chave)
    S-->>C: o plano de transmissão, com a transmissão desligada
    C->>ST: baixa o cliente da Steam para o volume
    P->>C: túnel SSH + tela remota
    P->>ST: senha e Steam Guard, digitados na tela remota
    P->>C: steam://install/550
    ST-->>C: jogo + Steam Linux Runtime 1.0 no volume
    P->>C: tira VNC_PASSWORD
    P->>S: liga "Transmitir as partidas deste servidor"
    Note over C,S: o contêiner relê o plano uma vez por minuto e pergunta ao site,<br/>a cada 10 s, se há partida
```

> 💡 **Analogia.** É a instalação de um caixa eletrônico. O técnico (você) abre o equipamento uma vez, com a chave (a senha do VNC), configura, tranca e leva a chave embora. Depois disso a máquina trabalha sozinha. A analogia deixa de valer num ponto: aqui a "chave" não fica guardada com ninguém, ela deixa de existir. Sem `VNC_PASSWORD`, o serviço de tela remota nem é iniciado.

## 1. Criar a conta Steam de transmissão

Crie uma conta Steam nova para **cada** servidor de jogo que será transmitido.

| Regra | Por quê |
|---|---|
| **Uma conta por servidor** | Uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Dois servidores transmitidos ao mesmo tempo pedem duas contas |
| **Com o jogo comprado** | O espectador é um cliente real do jogo, e o Left 4 Dead 2 é pago |
| **Só para isso** | A sessão dessa conta fica gravada no volume de uma máquina que roda sozinha, num contêiner com o isolamento afrouxado (veja [Pontos de atenção](../06-pontos-de-atencao.md)). Uma conta sem amigos, sem inventário e sem outros jogos não tem o que perder |

Três cuidados práticos:

- **Guarde o acesso ao e-mail da conta.** No primeiro login dentro do contêiner a Steam pede o código do Steam Guard, que numa conta nova chega por e-mail.
- **Anote o SteamID64.** É o número de 17 dígitos da conta; ele aparece no endereço do perfil (`https://steamcommunity.com/profiles/<SteamID64>`).
- **Conta nova é "limitada", e isso não atrapalha a transmissão.** A Steam restringe recursos de comunidade (como enviar pedidos de amizade) em contas que ainda não gastaram US$ 5 na loja, e o jogo sozinho pode custar menos que isso. Nada disso é usado aqui: a conta só precisa ter o jogo, entrar num servidor e assistir. O limite aparece num lugar só, o texto do perfil, que perde os links para o site ([etapa 12](#12-preencher-o-perfil-da-conta-na-steam)).

📚 [Steam: contas de usuário limitadas](https://help.steampowered.com/pt-br/faqs/view/71D3-35C2-AD96-AA3A)

## 2. No site: a conta, a aba Transmissão e a chave de transmissão

No site (o L4D2 PlayStats Hub), abra a **Administração** e entre na página do servidor de jogo. Ela tem seis abas: Conexão, Detalhes, **Transmissão**, **Chave de transmissão**, Chave e Excluir. Esta etapa usa as duas do meio.

### A conta de transmissão

Na aba **Transmissão**, preencha **Conta de transmissão (opcional)** com o SteamID64 ou com o link do perfil.

O que esse campo muda:

- o servidor de jogo passa a saber qual jogador é a conta de transmissão (pelo plugin `l4d2_broadcast_accounts`, que pergunta ao site);
- a conta não aparece entre os espectadores da página ao vivo do servidor nem na resposta da API pública;
- num jogo de campeonato com "só os participantes entram", a conta é liberada junto com a equipe do campeonato.

### Como o servidor é transmitido

O resto da aba é para o programa. O site guarda os valores e o programa os lê **ao iniciar e uma vez por minuto**: nada disso é configurado na máquina.

| Campo | Vazio usa | Faixa | O que faz |
|---|---|---|---|
| **Transmitir as partidas deste servidor** | Desligado | — | Ligado, o programa entra no servidor e vai ao ar quando uma partida começa. Desligado, nenhuma partida deste servidor é transmitida |
| **Título da transmissão (opcional)** | `{campaign} {score} \| {server}` | Até 100 caracteres | O molde do título no YouTube. `{campaign}` é a campanha em jogo, `{score}` o placar que o site já publicou (vazio enquanto não há), `{server}` o nome do servidor e `{date}` a data e a hora do começo. O título é reescrito durante a transmissão: veja [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md) |
| **Quem pode assistir à transmissão** | Pública | Pública, Não listada, Privada | Pública aparece no canal; Não listada fica para quem tem o link; Privada, para o dono do canal |
| **Atraso (s)** | 60 | 60 a 900 | Com quanto atraso o público vê a partida. Um minuto é o mínimo combinado contra *ghosting*. O programa ainda confere a faixa do lado dele: nunca menos de 1 minuto nem mais de 15 |
| **Mínimo de jogadores** | 4 (eram 6 até 2026-12-24) | 1 a 30 | Quantos jogadores humanos, sobreviventes mais infectados, fazem uma partida contar. Bots e espectadores não contam. Um servidor **sem modo de partida carregado** (o jogo puro) também não conta, por mais jogadores que tenha: regra de 2026-12-25, publicada na imagem desse dia ([Quem conta como jogador](#revisão-dos-parâmetros-2026-12-24)) |
| **Começa após (s)** | 30 | 0 a 600 | Quanto tempo o servidor precisa ficar com esses jogadores antes de o programa entrar nele |
| **Termina após (s)** | 300 | 30 a 3600 | Quanto tempo sem esses jogadores antes de a transmissão terminar. É o que impede uma pausa ou uma troca de mapa de encerrá-la |
| **Qualidade do vídeo** | 1080p | 720p (1280x720) ou 1080p (1920x1080) | O tamanho do vídeo: o da janela do jogo e o do retângulo capturado. Campo de 2026-12-24 |
| **Quadros por segundo** | 60 | 30 ou 60 | O ritmo da captura. Campo de 2026-12-24 |
| **Taxa de bits (kbps)** | Automática: 4000 (720p a 30), 6000 (720p a 60), 8000 (1080p a 30), 12000 (1080p a 60) | 2000 a 20000 | Quantos kbit por segundo de vídeo saem para o YouTube. É também o que mais pesa no disco da fila e no upload da máquina. Campo de 2026-12-24 |
| **Máx. por partida** | 3 | 1 a 10 | Quantas transmissões uma partida pode ter: a primeira e as que o programa abre depois de o YouTube encerrar uma no meio da partida. Depois da última, o resto da partida não é transmitido ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)). Campo de 2027-01-01 |

> **Os nomes ficaram mais curtos em 2027-01-01** (site v0.10.119). Numa anotação ou numa imagem mais antiga, **Jogadores necessários para transmitir** é o **Mínimo de jogadores**; **Segundos antes de a transmissão começar** e **Segundos antes de a transmissão terminar** são **Começa após (s)** e **Termina após (s)**; **Atraso da transmissão, em segundos** é **Atraso (s)**; **Taxa de bits do vídeo da transmissão, em kbps** é **Taxa de bits (kbps)**; e **Transmissões por partida, no máximo** é **Máx. por partida**. Os campos são os mesmos, e as faixas também; cada um desses seis tem a explicação na ajuda ao lado do nome.

**Salvar** grava a conta e esses valores juntos. Um texto que não é uma conta Steam, ou um número fora da faixa, é recusado, e **nada** é salvo. Nenhum desses valores aparece na API pública do site.

**Por enquanto, deixe "Transmitir as partidas deste servidor" desligado.** É o freio de mão desta página: a etapa 11 o solta.

Três coisas que valem saber desde já:

| Pergunta | Resposta |
|---|---|
| Mudei um campo. Preciso reiniciar o contêiner? | Não. O programa relê o plano de transmissão uma vez por minuto |
| E a transmissão que já está no ar? | Fica com o **atraso**, o **molde do título**, a **privacidade** e a **qualidade do vídeo** com que começou. A mudança vale para a próxima |
| E se eu desligar a transmissão no meio de uma partida? | Ela termina como quando os jogadores saem: depois dos "segundos antes de terminar", com a fila de vídeo esvaziada |

Como o programa usa cada campo está em [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) e em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md). Por que cada padrão tem o valor que tem está logo abaixo, em [Revisão dos parâmetros](#revisão-dos-parâmetros-2026-12-24).

> **Um registro de antes da mudança.** Num teste de 2026-12-24, feito quando o atraso ainda chegava ao programa pela API pública, um site de mentira respondeu 90 segundos: o log disse `It reaches the viewers 00:01:30 late.` e o vídeo começou a sair 93 s depois da captura. Com o desenho de hoje, o atraso vem no plano de transmissão; o caminho novo foi conferido em testes unitários e com o programa lendo um site local de verdade, não numa transmissão inteira.

### Revisão dos parâmetros (2026-12-24)

Em 2026-12-24 o dono do projeto reviu os padrões, um por um. A pergunta de cada linha foi a mesma: **este valor serve a quem espera para jogar e a quem assiste?** Um padrão mudou. Os outros foram conferidos e mantidos. No mesmo dia entraram três campos novos, os do vídeo, nas últimas linhas da tabela.

| Configuração | Padrão | Veredito | Por quê |
|---|---|---|---|
| Quem pode assistir à transmissão | Pública | Mantido | É o que o dono do projeto quer: a transmissão existe para ser achada no canal |
| Mínimo de jogadores | **4** (eram 6) | **Mudou** | Com 4 jogadores nos times a transmissão já começa. Quem está esperando vê no YouTube que tem gente entrando, e entra também |
| Começa após (s) | 30 | Mantido | Só filtra uma visita rápida: quatro pessoas que entram e saem em seguida não abrem o jogo nem criam um vídeo |
| Termina após (s) | 300 | Mantido | Com o mínimo em 4, é o que segura **uma** transmissão só durante as pausas, as trocas de mapa e o intervalo entre duas partidas |
| Atraso (s) | 60 | Mantido | É o mínimo combinado contra *ghosting*. Nunca menos: o site recusa, e o programa confere de novo |
| Título da transmissão | `{campaign} {score} \| {server}` | Mantido | A campanha, o placar que o site já publicou e o servidor. O título acompanha o jogo ([página 12](../03-codigo/12-titulo-e-descricao-da-transmissao.md)) |
| Qualidade do vídeo | **1080p** (era 1280x720, fixo na imagem) | **Novo**, na mesma data | Na medição, 1080p a 12000 kbit/s ficou claramente melhor que 720p a 6000, e a placa aguentou com folga |
| Quadros por segundo | 60 | **Novo**; o valor é o que a imagem já usava | O jogo é rápido; 30 fica como opção para poupar a máquina (o processador caiu de cerca de 300% para 161% na medição) |
| Taxa de bits (kbps) | Automática: **12000 kbit/s** para 1080p a 60 (era 6000, fixo) | **Novo** | Abaixo de cerca de 9000 kbit/s, 1080p não compensa: 720p fica igual ou melhor na mesma taxa |

**Desde 2026-12-27 os dois servidores de produção pedem 6 jogadores.** O dono do projeto pôs **6** em **Mínimo de jogadores**, na aba **Transmissão** de cada servidor. O padrão do site continua 4, e vale para um servidor que deixe o campo vazio.

Os três últimos não existiam como campo: eram números fixos na imagem. As medições que levaram a eles estão em [Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24).

**O que ficou na máquina, e não no site.** Duas variáveis do contêiner, com padrão na imagem. Só entram no `.env` se alguém quiser outro valor.

| Variável | Padrão da imagem | O que é | Por que não está no site |
|---|---|---|---|
| `SCREEN_WIDTH`, `SCREEN_HEIGHT` | `1920`, `1080` | O tamanho da tela virtual. A janela do jogo abre no canto superior esquerdo dela, com o tamanho escolhido no site | É técnico: só precisa comportar a maior qualidade que o site oferece |
| `GAME_VIDEO_SETTINGS` | `mat_antialias=4 mat_forceaniso=16` | Os gráficos do jogo: antisserrilhado 4x e filtro anisotrópico 16x, escritos no `video.txt` do jogo antes de abri-lo | Depende da placa de vídeo da máquina. Entre 8x com filtro 16x e o 2x sem filtro que o jogo tinha, a diferença quase não se viu; 4x deixa folga para um segundo jogo |

**A fila de desenho não está nesta variável.** Em 2026-12-25 a imagem da transmissão saiu aos trancos: com a escolha do próprio jogo (`mat_queue_mode -1`, uma fila de desenho em várias *threads*), ele desenhava cerca de 17 quadros novos por segundo dentro do contêiner, por baixo do VirtualGL, com a captura a 60. Com `0` (uma *thread* só), posto pelo console do jogo, foram 53 a 59. A primeira correção foi um terceiro par nesta variável; um teste mostrou que o jogo ignora o valor escrito no `video.txt`, e o par saiu antes de qualquer publicação. O valor está nos argumentos de abertura do jogo (`+mat_queue_mode 0`, em `Stream:Game:Arguments`, dentro da imagem): não é coisa do `.env`. A imagem com o argumento foi publicada em 2026-12-25 e chegou à máquina (revisão `61830e7`); a de 2026-12-24 não o tinha. No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([a medição](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). Como conferir numa máquina está no [caso 14 do Runbook](04-runbook.md#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60).

O codificador (`h264_nvenc`), o `preset` (`p6`), o brilho da imagem (`eq=gamma=1.45`) e o granulado de filme desligado também ficam na imagem, no `appsettings.json` ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md)).

> 📌 **Dois valores que não são padrão.** Numa captura de tela desse dia aparecem **8** jogadores e **Não listada**. Eram valores digitados só para conferir a tela no navegador. O padrão é 4 e Pública.

**Quem conta como jogador.** A conta é de [`ServerLive`](../../src/L4D2MatchStream/Hub/Models/ServerLive.cs): os humanos dos sobreviventes mais os humanos dos infectados.

| Quem está no servidor | Conta para os 4? |
|---|---|
| Um humano nos sobreviventes ou nos infectados | Sim |
| Um bot num dos times | Não |
| Um espectador | Não |
| Quem está na fila esperando vaga | Não: está entre os espectadores |
| A conta de transmissão | Não: é espectadora. A exceção vista foi a de 2026-12-25, num servidor ainda sem modo de partida (parágrafo abaixo) |

**E o servidor precisa ter um modo de partida carregado.** Desde o código de 2026-12-25, os jogadores só contam se o site informa o modo de partida do servidor (o campo `configuration` do estado ao vivo, como `ZoneMod v2.9.2b`). Um servidor que ainda é o jogo puro não é uma partida, por mais cheio que esteja; um que nunca carrega um modo de partida **nunca é transmitido**. O motivo: na transmissão de 2026-12-25 o programa entrou antes de o modo carregar, o plugin da câmera ainda não estava lá, e o jogo deu um sobrevivente à conta por cerca de um minuto e meio. A regra tem teste unitário e foi publicada na imagem de 2026-12-25 (a de 2026-12-24 entrava em qualquer servidor com jogadores suficientes) ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)). Ela foi vista num teste em produção, das 13:19 às 13:31 desse dia, com um jogador de verdade: com o servidor ainda no jogo comum, o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s. Foi um jogador e alguns minutos, não uma partida inteira. Depois do teste, **Mínimo de jogadores** do servidor voltou a ficar vazio no site: vale o padrão, 4 ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

**De 4 jogadores nos times até o vídeo no YouTube.** A soma abaixo nasceu como uma **estimativa**, feita antes de o YouTube de verdade ser usado:

| Etapa | Tempo |
|---|---|
| A espera de "segundos antes de começar" | 30 s |
| O jogo abre, entra no servidor e carrega o mapa | cerca de 50 s |
| O atraso da transmissão | 60 s |
| O processamento do próprio YouTube | alguns segundos a algumas dezenas |
| **Total** | **cerca de 2,5 a 3 minutos** |

**O que se viu na primeira transmissão de verdade**, em 2026-12-25 (com um jogador, e "Mínimo de jogadores" em 1 só para ela):

| Etapa | Tempo visto |
|---|---|
| Da entrada do jogador até o log registrar a partida e o jogo ser aberto | cerca de 30 s |
| Dali até a transmissão ser criada no YouTube | cerca de 1 min |
| Dali até o envio abrir (o atraso) | cerca de 1 min |
| **Total, até o envio abrir** | **cerca de 2,5 minutos** |

Os tempos são aproximados. Bate com a estimativa. Quanto o YouTube levou, depois disso, para mostrar o vídeo a quem assistia não foi anotado.

**O que o programa pede ao YouTube**, revisto e mantido. Cada valor está no código de [`YouTubeBroadcastService`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), explicado em [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md):

| Pedido | Valor | O que significa para quem assiste |
|---|---|---|
| `enableAutoStart` | `true` | A transmissão entra no ar sozinha quando o vídeo chega |
| `enableAutoStop` | `true` | E termina sozinha quando o vídeo para de chegar |
| `enableDvr` | `true` | Dá para voltar o vídeo durante a live |
| `latencyPreference` | `normal` | Latência normal: melhor qualidade, sem pressa. O atraso de 1 minuto já existe de propósito |
| `frameRate`, `resolution` da chave de stream | `variable` | O YouTube aceita o que o `ffmpeg` enviar |
| `selfDeclaredMadeForKids` | `false` | Não é conteúdo feito para crianças |
| `isReusable` da chave de stream, com o nome do servidor | `true` | Uma chave de stream por servidor de jogo, reaproveitada a cada transmissão |

> ⚠️ **O preço do mínimo mais baixo.** Com 4 em vez de 6, o canal ganha **mais vídeos, e mais curtos**. Um servidor que enche até 4 e esvazia cinco minutos depois deixa um vídeo público no canal. O que limita isso é a espera de 300 s: enquanto os jogadores voltam dentro de cinco minutos, a transmissão é a mesma. Se o canal ficar poluído, o ajuste é subir **Mínimo de jogadores** na aba Transmissão, sem tocar na máquina.

### A chave de transmissão

Na aba **Chave de transmissão**, clique em **Gerar uma chave de transmissão**. O site mostra o token **uma única vez**, nessa aba, na forma:

```text
<id público do servidor>:<segredo>
```

Copie-o agora: ele vai em `Stream__Hub__Key`, na etapa 4.

| Pergunta | Resposta |
|---|---|
| Para que serve? | É como o programa diz ao site **qual servidor** ele transmite e prova que pode ler o plano dele. Não há mais um campo separado com o identificador do servidor: ele é a primeira metade da chave |
| O que ela abre? | Duas coisas, e só elas: ler o plano de transmissão (`GET /api/broadcast/settings`) e pedir ao site o acesso ao canal do YouTube (`POST /api/broadcast/youtube-token`). Desde a noite de 2026-12-25, uma terceira: dizer ao site qual vídeo está no ar neste servidor, e que a transmissão acabou (`PUT` e `DELETE /api/broadcast/on-air`) |
| É a mesma chave do servidor de jogo? | Não. A da aba **Chave** é a que os plugins usam, e ela não faz nenhuma dessas duas coisas. O contrário também vale: a chave de transmissão não serve aos plugins |
| O site guarda a chave? | Não. Guarda só o *hash* dela. Por isso ela aparece uma vez: perdeu, gere outra |
| E se eu gerar outra? | A antiga deixa de valer na hora. O programa fica parado até o `.env` ter a nova |
| E para tirar a chave sem pôr outra? | Desde a v0.10.94 do site (em produção desde a noite de 2026-12-24), a aba tem o botão **Remover a chave de transmissão**: o servidor fica sem chave, e o programa recebe `401` até alguém gerar outra |
| Dá para saber se o programa está usando a chave? | Desde a mesma versão, a aba mostra o **último pedido do programa**, contado desde que o site iniciou |

> ⚠️ **Atenção: é um segredo.** Quem tem a chave de transmissão pode pedir ao site um acesso ao canal do YouTube. Trate-a como senha: só no `.env` da máquina (com `chmod 600`), nunca em conversa, captura de tela ou repositório. Se vazar, gere outra na mesma aba.

> 💡 **Analogia.** É o crachá de um prestador de serviço: abre duas portas do prédio (o plano e o pedido de acesso ao canal), tem o nome de um servidor só, e a portaria o cancela emitindo outro. A analogia deixa de valer num ponto: o crachá não dá o acesso ao canal em si, só o direito de **pedir** um acesso de cerca de uma hora de cada vez.

## 3. Os plugins no servidor de jogo

Três plugins fazem o servidor de jogo cooperar com a transmissão:

| Plugin | De onde vem | O que faz | Detalhes |
|---|---|---|---|
| `l4d2_broadcast_accounts` | Pasta `plugins/` do L4D2 PlayStats Hub, em `plugins/optional` | Lê do site qual é a conta de transmissão e responde aos outros plugins "este jogador é a conta?" | [Plugin broadcast accounts e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| `l4d2_stream_camera` | Pasta [`plugins/`](../../plugins) deste repositório | Mantém a conta nos espectadores e escolhe o jogador que a câmera mostra | [Plugin stream camera](../03-codigo/09-plugin-stream-camera.md) |
| `l4d2_stream_hud` | Pasta [`plugins/`](../../plugins) deste repositório | Escreve o estado da partida no console da conta, de onde o programa o lê para desenhar a HUD do vídeo | [A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md) |

O passo a passo do README:

1. Copie o conteúdo de `plugins/left4dead2` deste repositório por cima da pasta `left4dead2` do servidor de jogo.
2. Acrescente `exec stream_camera.cfg` ao fim de `cfg/server.cfg`.
3. Os modos de partida (ZoneMod e os outros) **descarregam todo plugin que não está na lista deles**. Acrescente estas três linhas à lista de plugins de cada modo transmitido (`cfg/cfgogl/<modo>/shared_plugins.cfg` ou `confogl_plugins.cfg`), com a do `l4d2_broadcast_accounts` antes da fila:

   ```text
   sm plugins load optional/l4d2_broadcast_accounts.smx
   sm plugins load l4d2_stream_camera.smx
   sm plugins load l4d2_stream_hud.smx
   ```

Nos servidores da comunidade, o repositório `l4d2-zone-server` já traz essas linhas nas listas dos modos. E, desde 2026-12-24, o pipeline dele faz o passo 1 sozinho: um passo instala os plugins deste repositório (antes, nada os instalava em produção). Uma mudança num plugin só chega aos servidores quando esse pipeline roda de novo: num push na branch padrão dele, numa *release* do site, numa execução manual ou, desde 2026-12-26, sozinho, quando um `.smx` versionado muda na `main` deste repositório (o `deploy/azure-pipelines.yml` daqui roda nessa hora e confere que cada `.smx` é o resultado do fonte; aquele pipeline o escuta, só começa quando a conferência passa e tira os plugins do commit conferido, não da ponta da `main`: [Pipelines](05-pipelines.md#a-mesma-conferência-no-azure-deployazure-pipelinesyml); com a conferência, o pipeline ainda não rodou). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). Na noite desse dia veio a `1.5.2` (pull request #19), a correção de uma transmissão que saía preta numa partida nova: ela chegou aos servidores com o pipeline **começado à mão**, logo depois do merge.

> ⚠️ **Atenção: confira a versão no servidor, a cada versão de um plugin.** Até 2026-12-25 a entrega era manual: um merge neste repositório não levava o plugin a servidor nenhum, e alguém precisava fazer o pipeline do repositório do servidor de jogo rodar. Desde 2026-12-26 ele roda sozinho quando um `.smx` versionado muda na `main` daqui, e o que sobra para uma pessoa é **conferir a versão no servidor**. Uma partida em andamento continua com o plugin antigo até o modo de partida ser carregado de novo. O programa da máquina e os plugins do servidor de jogo se atualizam por caminhos diferentes: é possível ficar com um novo e o outro antigo ([Runbook, Caso 20](04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)).

**Como conferir**, no console do servidor de jogo, com um modo de partida carregado:

```text
sm plugins list
```

Os três plugins devem aparecer na lista, e a linha do `l4d2_stream_camera` mostra a versão: `1.5.2` ou mais nova, desde a noite de 2026-12-25. O `l4d2_broadcast_accounts` guarda a resposta do site em `addons/sourcemod/data/l4d2_broadcast_accounts_<porta>.txt`: se o SteamID64 estiver nesse arquivo, o caminho site → servidor de jogo está funcionando.

> ⚠️ **Atenção.** Se a câmera funciona antes do `!forcematch` e para depois, as linhas faltam na lista de plugins do modo. Se a HUD do vídeo mostra só o texto do canto, falta a linha do `l4d2_stream_hud`. É o tropeço mais comum desta etapa.

## 4. A pasta com o Compose e o `.env`

### Os arquivos

Na máquina, crie uma pasta e leve para ela dois arquivos da pasta [`deploy/`](../../deploy) do repositório. **No seu computador**, a partir da raiz do repositório:

```powershell
ssh <usuario>@<ip-da-maquina> "mkdir -p ~/l4d2-match-stream"
scp deploy/docker-compose.yml deploy/server.env.example <usuario>@<ip-da-maquina>:l4d2-match-stream/
```

**Na máquina:**

```bash
cd ~/l4d2-match-stream
cp server.env.example servidor-1.env
chmod 600 servidor-1.env
```

O `chmod 600` deixa o arquivo legível só para o seu usuário: ele vai guardar a senha da tela remota e a chave de transmissão.

> 📌 **Um segundo arquivo, opcional (2026-12-25).** Com a imagem que tem o instalador de addons e de fontes, cada servidor pode ter também um `servidor-1.settings.env`, para o que **não** é segredo: os addons, as fontes, o texto da HUD do vídeo, o tamanho da fonte do chat e os comandos de início (até 2026-12-30, os comandos da HUD de casting, que saiu de uso). O modelo é o [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example): leve-o junto no `scp` e faça `cp server.settings.env.example servidor-1.settings.env`. Sem esse arquivo o servidor sobe do mesmo jeito, sem addons. Com ele, ninguém copia um addon nem uma fonte para o volume: o programa os baixa ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)). Estes comandos vêm do modelo e do Compose publicados na noite de 2026-12-25 (pull request #11); esta página não tem registro deles executados na máquina.

> ⚠️ **Atenção.** O nome da pasta vira o nome do **projeto** do Compose, e o projeto dá nome aos volumes (`l4d2-match-stream_servidor-1-home`). Se você renomear a pasta, o Compose cria volumes novos e vazios: o login da Steam e o jogo "somem" (continuam no volume antigo). Escolha o nome uma vez.
>
> `~/l4d2-match-stream` é também a pasta que os comandos de [atualizar à mão](06-deploy-por-pipeline.md#atualizar-à-mão) usam. A variável `STREAM_DIRECTORY`, que apontava outra pasta, era lida pelo `deploy/update.sh`, apagado em 2026-12-25 junto com o deploy deste repositório: ela não existe mais.

### O que o Compose descreve

O [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) tem um bloco comum (`x-stream`) e um serviço por servidor de jogo:

| Linha | O que faz | Por quê |
|---|---|---|
| `image: ghcr.io/altair-sossai/l4d2-match-stream:latest` | A imagem publicada pelo GitHub Actions | Veja [Pipelines](05-pipelines.md) |
| `restart: unless-stopped` | O Docker sobe o contêiner de novo se ele cair e no boot da máquina, a menos que você o tenha parado | A transmissão não depende de alguém ligar nada |
| `shm_size: 1gb` | Memória compartilhada (`/dev/shm`) de 1 GB, no lugar dos 64 MB padrão do Docker | A interface da Steam é feita com um motor de navegador, e navegadores usam bastante memória compartilhada |
| `runtime: nvidia` | Cria o contêiner pelo NVIDIA Container Toolkit | A placa de vídeo dentro do contêiner ([Preparar a máquina](01-preparar-a-maquina.md)) |
| `security_opt` (três linhas) | Desliga os perfis seccomp e AppArmor do Docker e libera os caminhos de sistema | A Steam precisa criar *user namespaces* (caso 1 em [E se...?](#e-se)) |
| `env_file: servidor-1.env` | As variáveis deste contêiner | Uma configuração por servidor. No Compose publicado na noite de 2026-12-25, o `env_file` é uma lista: o `servidor-1.env` e, se existir, o `servidor-1.settings.env` (`required: false`) |
| `environment:` com `Stream__Game__ClientPort: "27667"` | A porta de onde o jogo deste contêiner fala com o servidor de jogo (`27668` no `servidor-2`) | De 2026-12-26: dois jogos atrás do mesmo roteador, falando com o mesmo endereço pela mesma porta, podem não conseguir conectar |
| `ports: "127.0.0.1:6081:6080"` | A porta 6080 do contêiner aparece na 6081 da máquina, **só no loopback** | A tela remota não fica visível na rede |
| `volumes: servidor-1-home:/home/stream` | O volume com a Steam, o login e o jogo | Sobrevive a recriações e a imagens novas |

### Cada variável do `.env`

O `.env` de um contêiner tem só o que o programa precisa saber **antes** de falar com o site: onde o site está e com que chave se apresentar. A regra dos nomes é a do .NET: `Stream:Hub:Url` vira `Stream__Hub__Url`, com dois sublinhados no lugar de cada `:`. O que está no `.env` **vence** o `appsettings.json` da imagem.

| Variável | Exemplo | O que é |
|---|---|---|
| `TZ` | `America/Sao_Paulo` | O fuso horário do contêiner. Vale para o horário dos logs e para a `{date}` do título da transmissão |
| `VNC_PASSWORD` | (vazio) | Com valor, liga a tela remota com essa senha (até 8 caracteres; o protocolo VNC ignora o resto). Vazio, a tela remota **não é iniciada**. O script de entrada apaga a variável do ambiente depois de usá-la: o programa, a Steam e o jogo não a enxergam no próprio ambiente. O primeiro processo do contêiner (`tini`) continua com ela enquanto o contêiner existir: esvaziar a variável e recriar o contêiner (etapa 10) é o que a tira de lá |
| `Stream__Hub__Url` | `https://l4d2.com.br` | O endereço do site. Tem de começar por `https://`: com um endereço `http` o programa se recusa a iniciar, para a chave de transmissão não viajar em texto claro. A regra é de 2026-12-24 e está na imagem publicada desde a noite desse dia (pull request #6). As duas exceções são para testes: um `http` da própria máquina (`localhost`), e qualquer outro endereço com `Stream__Hub__AllowHttp=true` |
| `Stream__Hub__Key` | `<id público do servidor>:<segredo>` | A **chave de transmissão** do servidor de jogo, gerada no site (etapa 2). Ela diz ao site qual servidor este contêiner transmite. É um segredo |
| `Stream__Broadcast__Kind` | `YouTube` | `YouTube` cria a transmissão pela API. `Rtmp` envia para um endereço fixo (`Stream__Broadcast__RtmpUrl`), usado nos testes |

É o arquivo inteiro.

> ⚠️ **Atenção: nada de `STREAM_GPU=0` no `.env` de verdade.** A variável não aparece na tabela porque a imagem já traz `STREAM_GPU=1`. Se uma linha `STREAM_GPU=0` sobrar da fase de preparação, o jogo é desenhado sem a placa de vídeo, fica lento demais para responder ao console, e o programa passa a repetir `The game is not on the server. Joining ... again.`. Aconteceu em 2026-12-24 ([Pontos de atenção](../06-pontos-de-atencao.md)). Em modo real, apague a linha.

O que **saiu** dele em 2026-12-24, e para onde foi:

| Antes, no `.env` | Agora |
|---|---|
| `Stream__Hub__ServerPublicId` | Vem dentro da chave de transmissão e volta no plano |
| `Stream__Match__MinimumPlayers`, `StartAfter`, `StopAfter` | Aba Transmissão do servidor: jogadores necessários, segundos antes de começar e de terminar |
| `Stream__Broadcast__Delay` | Aba Transmissão: atraso da transmissão |
| `Stream__Broadcast__Title` | Aba Transmissão: título da transmissão |
| `Stream__Broadcast__YouTube__Privacy` | Aba Transmissão: quem pode assistir à transmissão |
| `Stream__Broadcast__YouTube__ClientId`, `ClientSecret`, `RefreshToken` | Administração > Configurações > Transmissões, uma vez para o site inteiro ([Canal do YouTube](03-canal-do-youtube.md)) |
| `Stream__Broadcast__YouTube__StreamTitle` | Não existe mais: a chave de stream do YouTube leva o nome do identificador público do servidor |

Uma variável antiga que sobrar no arquivo não quebra nada: o programa simplesmente não a lê. Mas apague as três do YouTube, que são segredos e não têm mais por que estar na máquina.

Outras configurações (os intervalos de leitura do site, o jogo, a captura) têm padrões que servem e raramente mudam. O mesmo vale para duas variáveis do contêiner que não são do programa, `SCREEN_WIDTH`/`SCREEN_HEIGHT` e `GAME_VIDEO_SETTINGS`: a imagem já traz os valores ([Revisão dos parâmetros](#revisão-dos-parâmetros-2026-12-24)). A tabela completa está no [`README.pt.md`](../../README.pt.md) (seção *Configurações*) e em [Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md).

> 💡 **Por que tirar tudo isso do `.env`?** Duas razões. A primeira é de uso: o dono do projeto prefere configurar pela interface do site, com os valores no banco de dados, como todo o resto da comunidade, em vez de editar arquivos por SSH e recriar contêineres. A segunda é de segurança: as chaves do canal do YouTube ficam em **um lugar só**, criptografadas no site, e a máquina que roda a Steam e o jogo guarda apenas uma chave que lê o plano e pede um acesso de cerca de uma hora. O preço: o site virou dependência também para o acesso ao YouTube, e a chave de transmissão passou a ser o segredo a proteger na máquina.

### A fase de preparação: a transmissão desligada no site

Antes de subir o contêiner pela primeira vez, preencha no `servidor-1.env` a chave de transmissão e a senha da tela remota:

```ini
VNC_PASSWORD=<senha-de-ate-8-caracteres>
Stream__Hub__Key=<id público do servidor>:<segredo>
```

E confira, no site, que **Transmitir as partidas deste servidor** está **desligado** (é como um servidor começa). Com a transmissão desligada, o detector de partida **nunca** considera que há partida, e o programa nunca abre o jogo. É o freio de mão.

Por que isso importa:

- o jogo ainda não está instalado, e cada tentativa de abri-lo encheria o log de erros;
- você vai estar com a janela da Steam aberta, e o jogo não pode aparecer por cima no meio do login;
- com as chaves do YouTube já salvas no site, uma partida qualquer criaria uma transmissão pública antes de você ter visto a imagem.

Durante a preparação as chaves do YouTube nem precisam estar no site: o programa só pede o acesso ao canal quando uma partida começa, e com o freio puxado nenhuma começa.

> **Até 2026-12-24** o freio era uma linha no `.env`, `Stream__Match__MinimumPlayers=99` (um servidor de versus nunca chega a 99 jogadores). Essa variável não existe mais. Se você a encontrar num `.env` antigo, ela não faz nada.

## 5. Subir o contêiner

```bash
docker compose up -d servidor-1
docker compose ps
docker compose logs servidor-1
```

| Comando | O que faz | O que esperar |
|---|---|---|
| `up -d servidor-1` | Baixa a imagem (na primeira vez), cria o volume e o contêiner e o inicia em segundo plano (`-d`) | Linhas `Pulled`, `Created`, `Started` |
| `ps` | Lista os contêineres do projeto | `servidor-1` com estado `running` e a porta `127.0.0.1:6081->6080/tcp` |
| `logs servidor-1` | Mostra o que o contêiner escreveu | A linha `Application started` do programa e mais nada: com a chave certa e a transmissão desligada, ele só observa. Se aparecer `The site answered Unauthorized for .../api/broadcast/settings.` a cada 10 segundos, a chave do `.env` está errada ou vazia (veja [E se...?](#e-se)) |

> ⚠️ **Atenção.** Diga sempre o nome do serviço no `up`. O arquivo descreve também o `servidor-2`, que aponta para um `servidor-2.env` que você ainda não criou. `docker compose up -d` sem nome tenta subir os dois e para com `env file ... servidor-2.env not found`. Com o nome, o Compose só lê o `.env` do serviço pedido. (Conferido em simulação, com `--dry-run`, no Compose v5.8.1.)

Se o `up` responder `denied` ou `unauthorized` ao baixar a imagem, veja [Pipelines](05-pipelines.md).

## 6. Abrir a tela remota

A tela do contêiner é virtual: não há monitor. Para vê-la, a imagem traz um servidor VNC e o noVNC, que só são iniciados quando `VNC_PASSWORD` tem valor.

```mermaid
flowchart LR
    B["Navegador<br/>http://localhost:6081/vnc.html"] -- "porta 6081 local" --> T["Túnel SSH<br/>(ssh -L)"]
    T -- "conexão SSH criptografada" --> H["Máquina<br/>127.0.0.1:6081"]
    H -- "porta publicada pelo Docker" --> W["websockify + noVNC<br/>porta 6080 do contêiner"]
    W --> V["x11vnc<br/>localhost:5900, com senha"]
    V --> X["Xvfb<br/>tela virtual :0, 1920x1080"]
```

São três trancas, uma dentro da outra:

1. A porta só existe em `127.0.0.1` da máquina: ninguém na rede chega nela.
2. Para alcançar o `127.0.0.1` da máquina você precisa do SSH, isto é, da sua chave.
3. O VNC ainda pede a senha.

**No seu computador**, abra o túnel e deixe a janela aberta:

```powershell
ssh -L 6081:127.0.0.1:6081 <usuario>@<ip-da-maquina>
```

`-L 6081:127.0.0.1:6081` quer dizer: "a porta 6081 **do meu computador** leva à porta 6081 de `127.0.0.1` **visto pela máquina**". Depois abra no navegador:

```text
http://localhost:6081/vnc.html
```

Clique em **Connect** e digite a senha do `VNC_PASSWORD`.

**Como conferir.** Você vê uma tela preta de 1920x1080 e, em seguida, as janelas do instalador da Steam. Se a página não abrir, o túnel não está de pé ou o `VNC_PASSWORD` está vazio.

Os fundamentos (Xvfb, VNC, noVNC) estão em [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md).

## 7. Login na Steam

Na primeira vez, o instalador da Steam do Ubuntu se apresenta, baixa o cliente de verdade para o volume e abre a janela de login. Pela tela remota:

1. Aceite o instalador da Steam e espere o download terminar.
2. Na janela de login, digite o usuário e a senha da **conta de transmissão**.
3. Digite o código do **Steam Guard** quando ele for pedido.
4. Deixe **Remember me** marcado. É isso que grava a sessão no volume, para a Steam entrar sozinha nas próximas vezes.

> ⚠️ **Atenção.** Quem digita a senha e o código é **você**, na tela remota. Eles não vão para o `.env`, para um script nem para uma conversa. O que fica gravado no volume é a sessão que a própria Steam guarda, e não a senha.

A imagem responde sozinha à pergunta de licença do instalador da Steam do Ubuntu. Ao usá-la, você aceita o [Acordo de Assinatura do Steam](https://store.steampowered.com/subscriber_agreement/).

## 8. Abrir a janela da Steam e instalar o jogo

Depois do login, a tela pode ficar vazia. É o esperado: o contêiner inicia a Steam com `-silent`, que a deixa escondida, e na tela virtual não existe bandeja do sistema para clicar no ícone. As janelas são abertas por **URLs `steam://`**, pedidas de outra sessão SSH:

```bash
docker compose exec servidor-1 steam steam://open/main
docker compose exec servidor-1 steam steam://install/550
```

`docker compose exec servidor-1 <comando>` roda um comando dentro do contêiner que já está de pé. Chamar `steam` com uma URL não abre uma segunda Steam: entrega a URL à que já está rodando. A primeira mostra a janela principal. A segunda abre a instalação do aplicativo **550**, que é o identificador do Left 4 Dead 2 na Steam. Confirme a instalação na tela remota e acompanhe o download na janela da Steam.

A Steam instala o **Steam Linux Runtime 1.0** junto com o jogo. O contêiner precisa dos dois: o jogo é antigo e depende de bibliotecas de 32 bits que o Ubuntu 24.04 não tem mais, e é esse runtime que as traz (a explicação está em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md)).

## 9. Conferir: o jogo e o Steam Linux Runtime 1.0

Espere o download chegar a 100% na janela da Steam. Depois confira as duas pastas:

```bash
docker compose exec servidor-1 sh -c 'ls "$HOME/.steam/debian-installation/steamapps/common"'
```

A lista deve ter `Left 4 Dead 2` e `SteamLinuxRuntime`. O teste abaixo repete exatamente o que o script que abre o jogo ([`deploy/docker/game.sh`](../../deploy/docker/game.sh)) exige antes de começar:

```bash
docker compose exec servidor-1 sh -c 'cd "$HOME/.steam/debian-installation/steamapps/common" && test -x "Left 4 Dead 2/hl2.sh" && test -x "SteamLinuxRuntime/steam-runtime/run.sh" && echo "jogo e runtime instalados"'
```

A resposta esperada é `jogo e runtime instalados`. Sem resposta, um dos dois arquivos falta: volte à etapa 8.

> 🧪 **Experimente.** Antes de tirar a senha da tela remota, prove que o login sobrevive. Reinicie o contêiner (`docker compose restart servidor-1`), reconecte a tela remota e peça `steam steam://open/main` de novo. A janela principal deve aparecer **sem** pedir login. Se pedir, o **Remember me** não estava marcado.

## 10. Tirar a senha do VNC

A tela remota só era necessária para o login. No `servidor-1.env`, deixe a linha vazia:

```ini
VNC_PASSWORD=
```

E recrie o contêiner:

```bash
docker compose up -d servidor-1
```

O `up` percebe que a configuração mudou e **recria** o contêiner. O login e o jogo continuam lá, porque moram no volume.

> ⚠️ **Atenção.** `docker compose restart` **não** relê o `.env`: ele reinicia o mesmo contêiner, com as variáveis antigas. Para uma mudança no `.env` valer, o comando é `docker compose up -d servidor-1`.

**Como conferir**, na máquina:

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:6081/vnc.html
```

Com a tela remota ligada, a resposta é `200`. Depois de tirar a senha, é `000`: a porta continua publicada pelo Docker, mas não há mais nada escutando dentro do contêiner. Feche também o túnel SSH no seu computador.

## 11. Ligar a transmissão no site

Só agora solte o freio. No site, na aba **Transmissão** do servidor, ligue **Transmitir as partidas deste servidor**, confira os outros campos (quem pode assistir, principalmente) e salve. **Não há comando a rodar na máquina**: o programa relê o plano em até um minuto. Para acompanhar:

```bash
docker compose logs -f servidor-1
```

O `-f` acompanha o log ao vivo (`Ctrl+C` sai do acompanhamento, sem parar o contêiner). Na próxima partida com jogadores suficientes, as linhas `A match started on ...` e `The game was started to join ...` aparecem (com a qualidade do vídeo configurável, a segunda diz o tamanho: `The game was started at 1920x1080 to join ...`). O que cada linha significa está no [Runbook](04-runbook.md).

> ⚠️ **Atenção.** Com `Stream__Broadcast__Kind=YouTube`, soltar o freio só faz sentido depois de [Canal do YouTube](03-canal-do-youtube.md): sem as chaves do canal salvas no site, o jogo abre e conecta, mas o site recusa o pedido de acesso ao YouTube e a criação da transmissão falha a cada tentativa (uma por minuto). O padrão de "Quem pode assistir à transmissão" é **Pública**, e é o que o dono do projeto quer; quem preferir ver a primeira transmissão de um servidor sem público pode escolher **Privada** só para ela. (A primeira transmissão de verdade deste projeto foi ao ar em 2026-12-25.) Para ensaiar antes disso, o caminho é o do [teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md): `Kind=Rtmp` apontando para um servidor RTMP local.

## 12. Preencher o perfil da conta na Steam

A conta aparece para os jogadores: na lista de espectadores, no placar e no perfil da Steam, a um clique dali. Um perfil vazio, com a interrogação no lugar da foto, parece uma conta falsa. O perfil preenchido diz o que a conta é e onde assistir. Faça **igual em todas as contas**: só o número do servidor muda.

Esta etapa não mexe em nada da transmissão e pode ser feita a qualquer hora. Feita pela primeira vez em 2026-12-26, na conta do primeiro servidor.

**Onde.** No cliente da Steam de um computador, com a **conta de transmissão**: clique no nome da conta, no alto, depois **View my profile** e **Edit Profile**. Antes de digitar, confira o endereço da página: ele traz o SteamID64 da conta de transmissão (`https://steamcommunity.com/profiles/<SteamID64>/edit/info`), e não o da sua conta pessoal.

| Parte | Campo | O que pôr |
|---|---|---|
| **General** | Profile name | O endereço curto do site que leva ao canal, sem o `https://` (`<site>/yt`): fica mais curto no placar. É o nome que aparece dentro do jogo, e é texto puro: quem lê já sabe onde assistir |
| | Real name | O nome do canal do YouTube |
| | Custom URL | Vazio |
| | Country | `Brazil`. O campo **State/Province**, que aparece em seguida, fica em `(Do not display)` |
| | Summary | O texto abaixo |
| **Avatar** | Upload your avatar | A imagem quadrada do canal do YouTube (a Steam pede pelo menos 184 × 184). O recorte que ela propõe já pega a imagem inteira |
| Profile Background, Mini Profile, Theme, Privacy Settings | | Não mexa: o perfil fica público, como nasce |

Cada parte tem o **seu botão Save**, no fim da página: salve **General** antes de abrir **Avatar**.

> 📌 **A imagem e o texto em uso estão no repositório** desde 2026-12-27, na pasta [`branding`](../../branding/README.md): a imagem quadrada ([`avatar.png`](../../branding/avatar.png)) e o perfil como foi preenchido nas duas contas ([`steam-profile.md`](../../branding/steam-profile.md)).

> 💡 **O nome da conta pode mudar à vontade.** O programa não guarda o nome: ele pergunta ao próprio jogo como a conta se chama e procura essa linha na resposta do servidor. O nome foi trocado em 2026-12-25, e a transmissão seguinte funcionou.

O texto do **Summary**. Troque o que está entre `<` e `>`; o `<N>` é a única coisa que muda de uma conta para a outra:

```text
[h1]Conta de transmissão do <nome do canal>[/h1]
Esta conta não é uma pessoa. É um programa que entra nas partidas como espectador e transmite o jogo ao vivo no YouTube, com um pequeno atraso para ninguém usar a transmissão a seu favor.

Esta conta transmite o [b]servidor <N>[/b].

- Não joga, não fala e não escreve no chat.
- Não lê mensagens nem aceita pedidos de amizade.
- Entra quando a partida começa e sai quando ela termina.

[b]Assista ao vivo:[/b] <endereço do canal no YouTube>
[b]Servidor 1:[/b] connect <endereço do servidor 1>
[b]Servidor 2:[/b] connect <endereço do servidor 2>
[b]Dúvidas e problemas:[/b] <perfil da Steam do responsável>

[h1]English[/h1]
This is the broadcast account of the <nome do canal> servers. It is not a person: a program joins the matches as a spectator and streams them live on YouTube, a little behind the game. It does not play, talk, chat, read messages or accept friend requests.

[b]Watch live:[/b] <endereço do canal no YouTube>
[b]Contact:[/b] <perfil da Steam do responsável>
```

O que a Steam faz com esse texto (visto em 2026-12-26):

| O que se escreve | O que aparece no perfil |
|---|---|
| `[h1]` e `[b]` | Título e negrito |
| `[list]` e `[*]` | O resumo do perfil não os formata: saem como texto. Por isso a lista usa um hífen por linha |
| O endereço do YouTube ou de um perfil da Steam | Vira link, mesmo numa conta limitada |
| O endereço do site, numa **conta limitada** | A Steam troca por `{LINK REMOVED}`. Acontece com ou sem `https://`, e também dentro de `[noparse]`. Numa conta sem limite, o mesmo endereço vira link |
| Acentos | Saem certos |

Por isso o texto **não cita o site**: o endereço dele já está no nome da conta, que a Steam não filtra, e no canal. A conta deixa de ser limitada quando soma US$ 5 gastos na loja; aí dá para acrescentar a linha do site ao texto, nas duas línguas:

```text
[b]Site, ranking e partidas:[/b] https://<site>
```

Para conferir, de qualquer computador, sem entrar em conta nenhuma:

```bash
curl -s "https://steamcommunity.com/profiles/<SteamID64>/?xml=1" | grep -o "<isLimitedAccount>.</isLimitedAccount>"
curl -s "https://steamcommunity.com/profiles/<SteamID64>/?xml=1" | grep -c "bb_removedlink"
```

O primeiro responde `1` para uma conta limitada. O segundo conta os links que a Steam removeu do texto: tem de ser `0`. A resposta pode vir atrasada alguns segundos depois de salvar; repita antes de concluir.

> ⚠️ **Atenção.** Ao terminar, **saia da conta de transmissão** no cliente da Steam do computador e volte para a sua. Com a conta aberta em dois lugares a sessão do contêiner continua conectada (visto em 2026-12-26), mas o jogo só abre em um deles de cada vez: se alguém abrir o jogo no computador com essa conta, o contêiner não consegue abrir o dele.

## Um segundo servidor de jogo

Repita a página inteira com tudo em dobro: outra conta Steam, outro servidor no site com a sua aba Transmissão e a **sua chave de transmissão**, `servidor-2.env` com essa chave, e o serviço `servidor-2`, que já está no Compose com a tela remota na porta **6082** e o volume `servidor-2-home`. O perfil da conta (etapa 12) é o mesmo, com o número do servidor trocado. Os dois contêineres usam o mesmo canal do YouTube, porque as chaves do canal são do site inteiro; cada um ganha a sua chave de stream no canal, com o nome do identificador público do servidor. Duas transmissões ao mesmo tempo: testado em 2026-12-26.

> ✅ **Feito em 2026-12-26**, na máquina do projeto, com a segunda conta e o segundo servidor de jogo. O que se viu, na ordem:
>
> | Etapa | O que aconteceu |
> |---|---|
> | Subir o `servidor-2` | Nasceu ao lado do `servidor-1`, que não foi tocado: rede, volume, tela remota (porta 6082) e porta de cliente (`27668`) próprios, e a placa de vídeo visível dentro dele. Até receber a chave, respondeu `Unauthorized` a cada 10 s, como o esperado |
> | Chave de transmissão e login na Steam | A chave foi aceita pelo site e a Steam entrou com a sessão guardada no volume |
> | Instalar o jogo | 14,4 GB de download, cerca de 25 minutos a 94 Mbit/s; 15 GB em disco. O Steam Linux Runtime 1.0 veio junto |
> | Addons | Com o jogo instalado e o contêiner recriado, o programa instalou os três addons sozinho, em cerca de um minuto |
> | Avisos da Steam | Desligados à mão, como na primeira conta ([`README.pt.md`](../../README.pt.md#5-desligar-os-avisos-da-steam)): a configuração é de cada volume |
> | O jogo, aberto à mão no contêiner com os argumentos da imagem, entrando no segundo servidor vazio | Imagem em 1080p, com a mira e os addons; a porta UDP `27668` aberta; cerca de 1 GB de memória da placa de vídeo |
> | A conta no servidor, **sem** modo de partida carregado | Entrou como um jogador comum, num dos sobreviventes. É o esperado: o plugin que diz ao servidor qual conta é a de transmissão é carregado pelos modos de partida. O programa só entra num servidor com um modo carregado |
> | A conta no servidor, **com** o ZoneMod carregado | Foi para os espectadores em segundos e a câmera automática assumiu |
>
> **Testado na tarde do mesmo dia:** uma transmissão de verdade do segundo servidor até o YouTube, ao mesmo tempo que uma do primeiro, com um jogador em cada servidor ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)).

## E se...?

Os três primeiros casos aconteceram de verdade durante a montagem. A investigação de cada um está contada no [Runbook](04-runbook.md).

| Sintoma | Causa | Como confirmar | O que fazer |
|---|---|---|---|
| **Caso 1.** A Steam mostra `Steam now requires user namespaces to be enabled` e não abre | A Steam atual roda dentro de um contêiner próprio e precisa criar *user namespaces*. O Ubuntu 24.04 restringe isso, e o perfil padrão do Docker bloqueia `mount` | `docker inspect --format '{{.HostConfig.SecurityOpt}}' <nome-do-conteiner>` não mostra as três opções | Usar o `docker-compose.yml` atual: `seccomp:unconfined`, `apparmor:unconfined` e `systempaths=unconfined`. Nada muda no host |
| **Caso 2.** Depois do login, a janela da Steam fica **preta** | O cliente novo da Steam (64 bits) morre quando é iniciado por baixo do VirtualGL | `docker compose exec servidor-1 grep -c vglrun /usr/local/bin/stream-entrypoint` responde um número maior que `0` (imagem antiga) | Atualizar a imagem. Na atual, a Steam roda sempre sem VirtualGL; só o jogo usa a placa |
| **Caso 3.** O login deu certo e a tela ficou vazia, sem janela nenhuma | Não é defeito: a Steam inicia escondida (`-silent`) e a tela virtual não tem bandeja | A tela remota mostra só o fundo preto | `docker compose exec servidor-1 steam steam://open/main` |
| `env file ... servidor-2.env not found` | `docker compose up -d` sem o nome do serviço | A mensagem cita o arquivo | `docker compose up -d servidor-1`, ou criar o `servidor-2.env` |
| A página `vnc.html` não abre | Túnel SSH fechado, ou `VNC_PASSWORD` vazio | Na máquina, o `curl` da etapa 10 responde `000` | Reabrir o túnel; preencher a senha e rodar `up -d servidor-1` |
| O VNC recusa a senha | A senha tem mais de 8 caracteres e o que vale são os 8 primeiros | Tente só os 8 primeiros | Usar uma senha de até 8 caracteres |
| Mudei o `.env` e nada mudou | Foi usado `restart`, que não relê o arquivo | `docker compose exec servidor-1 env \| grep Stream__` mostra os valores antigos | `docker compose up -d servidor-1` |
| Depois de um `stop` e `up -d`, de um `restart` ou de ligar a máquina, o contêiner reinicia sem parar, e o log repete `E: [pulseaudio] main.c: Daemon startup failed.` | A imagem é anterior à noite de 2026-12-25: o mesmo contêiner, iniciado de novo, guarda os arquivos da execução anterior, e o servidor de som não sobe. Visto nessa noite, com `stop` e `up -d` | `docker compose ps` mostra `Restarting`; `docker compose logs --tail 20 servidor-1` | `docker compose up -d --force-recreate servidor-1`, e depois atualizar a imagem ([Runbook, Caso 21](04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)) |
| O contêiner reinicia sem parar e o log traz `Stream:Hub:Url must be an https address.` (**não observado**: vem da leitura do código e dos testes; a regra do `https` está na imagem publicada desde a noite de 2026-12-24) | `Stream__Hub__Url` vazio, sem `https://` ou com `http://` | `docker compose logs --tail 20 servidor-1` | Corrigir o endereço no `.env` e rodar `docker compose up -d servidor-1` |
| O log repete, a cada 10 s, `The site answered Unauthorized for .../api/broadcast/settings.` | `Stream__Hub__Key` vazia, copiada pela metade, de outro servidor, trocada por uma nova no site, ou é a chave do **servidor de jogo** (aba Chave) no lugar da de transmissão. Também acontece quando o servidor está desativado no site | O comando do plano, no [Runbook](04-runbook.md), responde `401`. Desde a v0.10.94 do site o corpo é sempre `{"error":"Unauthorized"}`, sem o motivo (até a v0.10.93 o campo `error` dizia qual); a aba **Chave de transmissão** do servidor mostra o último pedido do programa | Gerar outra chave na aba **Chave de transmissão**, pôr no `.env` e rodar `up -d servidor-1` |
| O log repete `The site answered NotFound for .../api/broadcast/settings.` (**não observado**: vem da leitura do código) | O site ainda não tem a versão com as configurações da transmissão, ou `Stream__Hub__Url` aponta para outro lugar | Abrir a página do servidor na administração: se não há aba **Chave de transmissão**, é a versão | Atualizar o site; conferir o endereço |
| Liguei a transmissão no site e nada começa | O plano é relido uma vez por minuto; a partida ainda precisa dos jogadores e dos segundos antes de começar. Desde a imagem de 2026-12-25, precisa também de um modo de partida carregado no servidor de jogo | Esperar um minuto e olhar o log na próxima partida | Se o log continua mudo com o servidor cheio, veja o [Runbook](04-runbook.md) |
| A transmissão começa com a visão de um sobrevivente e o placar aberto, ou a imagem anda aos trancos | Defeitos vistos na primeira transmissão de verdade, na manhã de 2026-12-25, com a imagem de 2026-12-24. As correções foram publicadas no mesmo dia: numa máquina com a imagem atualizada, a causa é outra | O commit da imagem que a máquina tem, e a tabela de sintomas do [Runbook](04-runbook.md#sintomas-e-causas) | Os [casos 14 a 17](04-runbook.md#caso-14-a-imagem-da-live-engasgava-com-a-captura-a-60) do Runbook |
| A Steam pede login de novo depois de recriar o contêiner | **Remember me** desmarcado, ou a pasta do Compose mudou de nome (volume novo) | `docker volume ls` mostra dois volumes `..._servidor-1-home` | Refazer as etapas 6 e 7; manter o nome da pasta |

## Checklist final

- [ ] A conta de transmissão existe, tem o jogo e é usada só para isso.
- [ ] O SteamID64 está em **Conta de transmissão** na página do servidor, no site.
- [ ] `sm plugins list` mostra `l4d2_broadcast_accounts`, `l4d2_stream_camera` e `l4d2_stream_hud` com um modo de partida carregado, o segundo na versão `1.5.2` ou mais nova.
- [ ] `servidor-1.env` tem permissão `600` e a chave de transmissão **deste** servidor em `Stream__Hub__Key`.
- [ ] O log não mostra `The site answered Unauthorized ...`.
- [ ] O teste da etapa 9 responde `jogo e runtime instalados`.
- [ ] A Steam entra sozinha depois de um `restart`.
- [ ] `VNC_PASSWORD` está vazio, e o `curl` da etapa 10 responde `000`.
- [ ] **Transmitir as partidas deste servidor** só foi ligado, no site, depois de tudo acima.
- [ ] O perfil da conta na Steam tem a imagem do canal e o texto da etapa 12, e nenhum link removido.

## ✅ Autoavaliação

1. Por que uma conta Steam por servidor de jogo, e não uma para todos?
   <details><summary>Resposta</summary>Porque uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Cada contêiner é um cliente real do jogo, com a sua conta. Duas partidas simultâneas pedem duas contas (e dois contêineres).</details>

2. O que a transmissão **desligada no site** garante durante a preparação, e como se solta esse freio?
   <details><summary>Resposta</summary>Que o detector de partida nunca fica ativo: com o plano dizendo "desligada", não há partida para o programa, por mais cheio que o servidor esteja. Sem partida, ele não abre o jogo nem pede o acesso ao YouTube, e você pode instalar e testar sem que uma transmissão comece no meio. Solta-se ligando <strong>Transmitir as partidas deste servidor</strong> na aba Transmissão; o programa relê o plano em até um minuto, sem recriar o contêiner. (Até 2026-12-24 o freio era <code>Stream__Match__MinimumPlayers=99</code> no <code>.env</code>.)</details>

3. Você mudou o `VNC_PASSWORD` no `.env` e rodou `docker compose restart servidor-1`. A tela remota continuou igual. Por quê?
   <details><summary>Resposta</summary>O <code>restart</code> reinicia o mesmo contêiner, que já foi criado com as variáveis antigas. Quem relê o <code>.env</code> e recria o contêiner é <code>docker compose up -d servidor-1</code>.</details>

4. A tela remota está na porta 6081 da máquina. Por que ninguém na rede da sua casa consegue abri-la?
   <details><summary>Resposta</summary>Porque o Compose publica a porta só em <code>127.0.0.1</code>. Ela só existe para quem já está dentro da máquina, e por isso você chega nela pelo túnel SSH (que exige a sua chave). Além disso, o VNC pede senha, e sem <code>VNC_PASSWORD</code> o serviço nem é iniciado.</details>

5. Depois do login na Steam, a tela ficou vazia. O que aconteceu e como você abre a janela?
   <details><summary>Resposta</summary>Nada de errado: a Steam é iniciada com <code>-silent</code> e a tela virtual não tem bandeja. As janelas se abrem por URL: <code>docker compose exec servidor-1 steam steam://open/main</code>, e <code>steam://install/550</code> para a instalação do jogo.</details>

6. Por que o contêiner precisa do Steam Linux Runtime 1.0, se o jogo já está instalado?
   <details><summary>Resposta</summary>Porque o programa abre o jogo direto, sem pedir à Steam, e o jogo é um programa antigo de 32 bits que depende de bibliotecas que o Ubuntu 24.04 não tem mais. O <code>stream-game</code> roda o jogo dentro do <code>run.sh</code> desse runtime, e se recusa a começar se a pasta não existir.</details>

7. A senha da conta Steam fica guardada em algum arquivo?
   <details><summary>Resposta</summary>Não. Ela e o código do Steam Guard são digitados por uma pessoa, na tela remota, uma vez. O que fica no volume é a sessão que a própria Steam grava com o <strong>Remember me</strong>.</details>

8. O que há no `.env` de um contêiner, e por que o atraso, o título e as chaves do YouTube não estão mais lá?
   <details><summary>Resposta</summary>Cinco linhas: <code>TZ</code>, <code>VNC_PASSWORD</code>, <code>Stream__Hub__Url</code>, <code>Stream__Hub__Key</code> e <code>Stream__Broadcast__Kind</code>. O resto passou para o site em 2026-12-24: o que é de um servidor fica na aba Transmissão dele, e as chaves do canal ficam em Administração &gt; Configurações &gt; Transmissões. Duas razões: configurar pela interface do site, como o resto da comunidade, sem editar arquivos nem recriar contêineres; e manter o refresh token do canal num lugar só, criptografado, longe da máquina que roda a Steam e o jogo.</details>

9. Qual é a diferença entre a chave de transmissão, a chave do servidor de jogo e a chave de stream?
   <details><summary>Resposta</summary>A <strong>chave de transmissão</strong> é do programa: gerada na aba Chave de transmissão, vai em <code>Stream__Hub__Key</code>, lê o plano e pede o acesso ao YouTube. A <strong>chave do servidor de jogo</strong> (aba Chave) é dos plugins do servidor de jogo e não faz nenhuma dessas duas coisas. A <strong>chave de stream</strong> é do YouTube: o segredo do endereço para onde o vídeo é enviado; o programa a recebe da API e ninguém a digita.</details>
