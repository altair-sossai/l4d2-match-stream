# Steam e o jogo no Linux

[← Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md) · [Início](../README.md) · Próximo: [ffmpeg, captura e segmentos →](05-ffmpeg-captura-e-segmentos.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** a Steam fica aberta dentro do contêiner só para dizer ao jogo **quem é a conta**, e o programa abre o Left 4 Dead 2 **direto**, por um script que junta três coisas: as bibliotecas antigas de 32 bits que o jogo exige (o **Steam Linux Runtime 1.0**), a placa de vídeo (o `vglrun`) e os argumentos do motor Source que fazem o jogo entrar no servidor já pronto para ser filmado.

## O problema que isso resolve

O projeto escolheu transmitir com um **cliente de verdade** do jogo, como espectador. Isso traz para dentro de um contêiner sem monitor dois programas que nunca foram pensados para viver ali:

- O **cliente da Steam**, um programa de desktop que se atualiza sozinho, se esconde na bandeja, abre janelas pedindo cliques e, desde a versão nova, roda dentro de um contêiner próprio.
- O **Left 4 Dead 2**, um jogo de 2009, de 32 bits, que no Linux depende de bibliotecas que o Ubuntu 24.04 não traz mais.

Quase todos os problemas da montagem do projeto vieram daqui. Esta página explica cada peça e conta os casos na ordem em que apareceram.

| Caso | Sintoma | Onde é explicado |
|---|---|---|
| 1 | "Steam now requires user namespaces to be enabled" | [O cliente novo e os user namespaces](#o-cliente-novo-o-pressure-vessel-e-os-user-namespaces) |
| 2 | Tela preta depois do login, com a Steam sob o `vglrun` | [Placa de vídeo](03-placa-de-video-no-conteiner.md#caso-2-a-steam-não-roda-sob-o-virtualgl) |
| 3 | A Steam inicia e nenhuma janela aparece | [`-silent` e as URLs `steam://`](#-silent-e-as-urls-steam) |
| 4 | O jogo abortava ao ser aberto pela Steam | [Por que abrir o jogo direto](#por-que-abrir-o-jogo-direto) |
| 5 | Janela "Processing Vulkan shaders" e desenho por software | [Por que abrir o jogo direto](#por-que-abrir-o-jogo-direto) |
| 6 | "Unable to load module engine.so" | [Bibliotecas antigas](#um-jogo-de-32-bits-de-2009-e-as-bibliotecas-antigas) |
| 8 | Painel de boas-vindas cobrindo a imagem | [Depois de conectar](#depois-de-conectar-os-connectedcommands) |
| 9 | "All players idle" | [E se...?](#e-se) |
| 10 | "Movido para espectador por lerp" | [As configurações de rede e o lerp](#as-configurações-de-rede-e-o-lerp) |

## Analogia

> 💡 **Analogia.** Pense na Steam como um **provedor de identidade** rodando na própria máquina, e no jogo como uma aplicação que confia nele. O jogo não tem login próprio: ao abrir, ele pergunta à Steam "quem está logado, e essa conta tem o aplicativo 550?". A Steam responde com uma credencial, que o jogo apresenta ao servidor. E pense no **Steam Linux Runtime** como o instalador de um runtime antigo: a aplicação foi compilada contra bibliotecas de 2012, o sistema operacional de hoje não as tem, então alguém precisa entregá-las numa pasta à parte.

Onde a analogia deixa de valer: não há protocolo aberto nem endereço configurável. O jogo acha a Steam por mecanismos locais (os dois precisam rodar na mesma máquina e com o mesmo usuário), e o "runtime antigo" não é instalado no sistema: é só uma pasta que entra na frente das outras por uma variável de ambiente.

## Como funciona

### As peças e onde cada uma mora

```mermaid
flowchart TB
    subgraph IMG["Na imagem (só leitura)"]
        INST["/usr/games/steam<br/>(pacote steam-installer do Ubuntu)"]
        SG["/usr/local/bin/stream-game<br/>(o game.sh)"]
        VGL["VirtualGL (vglrun)"]
    end
    subgraph VOL["No volume /home/stream"]
        CLI["Cliente da Steam<br/>~/.steam/debian-installation"]
        LOGIN["Login lembrado"]
        GAME["steamapps/common/Left 4 Dead 2<br/>hl2.sh, hl2_linux (32 bits)"]
        SLR["steamapps/common/SteamLinuxRuntime<br/>steam-runtime/run.sh (bibliotecas antigas)"]
    end
    INST -- "na primeira vez, baixa" --> CLI
    CLI -- "com a conta, baixa" --> GAME
    CLI -- "junto com o jogo" --> SLR
    SG -- "usa" --> VGL
    SG -- "usa" --> SLR
    SG -- "abre" --> GAME
    GAME -. "pergunta quem é a conta" .-> CLI
    CLI --- LOGIN
```

A divisão segue a regra da [página de contêineres](01-conteineres-e-docker.md#por-que-o-jogo-e-a-conta-ficam-no-volume): o que é genérico e pode ser público fica na imagem; o que é da conta ou se atualiza sozinho fica no volume.

### O instalador do Ubuntu e o cliente de verdade

O pacote `steam-installer`, do Ubuntu, **não é a Steam**. É um lançador pequeno, instalado em `/usr/games/steam`. Na primeira vez que roda, ele baixa o cliente de verdade para a pasta do usuário (aqui, `/home/stream/.steam/debian-installation`) e daí em diante só o inicia. O cliente se atualiza sozinho, nessa mesma pasta.

Três linhas do [`Dockerfile`](../../Dockerfile) existem por causa dele:

```dockerfile
RUN dpkg --add-architecture i386 \
    ...
    && echo steam steam/question select "I AGREE" | debconf-set-selections \
    && echo steam steam/license note "" | debconf-set-selections \
```

O pacote exige a arquitetura de 32 bits habilitada e faz uma pergunta de licença na instalação. As duas linhas do `debconf-set-selections` respondem a ela de antemão, porque num build não há ninguém na frente da tela. E o `ENV PATH=/usr/games:$PATH` põe o comando `steam` ao alcance.

### O cliente novo, o pressure-vessel e os user namespaces

O cliente atual da Steam é de 64 bits e não roda solto no sistema. A Valve o põe dentro de um **contêiner próprio**, com as bibliotecas de um sistema de referência dela (o *Steam Runtime*), para que a Steam se comporte igual em qualquer distribuição. Duas ferramentas montam esse contêiner:

- **pressure-vessel**: a ferramenta da Valve que prepara o ambiente.
- **bubblewrap** (`bwrap`): o programa que cria o contêiner de fato, sem precisar de `root`. Para isso ele usa **user namespaces**.

Então a situação do projeto é um contêiner (o da Steam) **dentro de** outro (o do Docker). O de fora barrava o de dentro, e a Steam parava com:

```
Steam now requires user namespaces to be enabled
```

Esse é o **caso 1**. A causa (o filtro seccomp e o perfil AppArmor do Docker, mais uma restrição do Ubuntu 24.04) e a solução (as três `security_opt` do Compose) estão em [Contêineres e Docker](01-conteineres-e-docker.md#o-que-as-três-security_opt-desligam-e-por-quê).

### `-silent` e as URLs `steam://`

O script de entrada inicia a Steam assim ([`entrypoint.sh`](../../deploy/docker/entrypoint.sh)):

```sh
if [ "$STREAM_STEAM" = "1" ]; then
    (
        # The program reads these names in any letter case, so Steam must lose them in any case too.
        for name in $(env | sed -n "s/^\([Ss][Tt][Rr][Ee][Aa][Mm]__[^=]*\)=.*/\1/p"); do
            unset "$name"
        done

        exec steam -silent > /dev/null 2>&1
    ) &
fi
```

Os parênteses abrem um **subshell**: uma cópia do script, com as próprias variáveis. Dentro dela, o laço apaga toda variável que começa com `Stream__`, em qualquer caixa de letra (as configurações do programa, entre elas a chave de transmissão, o segredo com que ele pede ao site o acesso ao canal do YouTube) e só então o `exec` troca a cópia pela Steam. O script principal continua com as variáveis, e o programa as lê. Uma linha antes, o script também faz `unset VNC_PASSWORD`. Assim a Steam e os processos que ela inicia não recebem nenhum desses valores no próprio ambiente (desde 2026-12-24; conferido no teste daquele dia: 0 variáveis `Stream__*` e nenhuma `VNC_PASSWORD` no ambiente da Steam e do `hl2_linux`). Não é o mesmo que os valores terem sumido do contêiner: o `tini`, o processo nº 1, fica com o ambiente original, que o Linux mostra em `/proc/1/environ` a processos do mesmo usuário. Detalhes em [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md).

`-silent` manda a Steam iniciar **sem abrir a janela principal**, só com o ícone na bandeja do sistema. Na tela virtual não existe bandeja ([Tela virtual](02-tela-virtual-som-e-tela-remota.md#xvfb-a-tela-sem-monitor)). Resultado: a Steam está rodando e não há nada para clicar. Foi o **caso 3**.

A saída é pedir janelas por **URL**. Rodar `steam` de novo com uma URL `steam://` não abre uma segunda Steam: o comando entrega a URL à que já está aberta e termina.

```bash
docker compose exec servidor-1 steam steam://open/main      # mostra a janela principal
docker compose exec servidor-1 steam steam://install/550    # abre a instalação do aplicativo 550
```

**550** é o identificador (*AppID*) do Left 4 Dead 2 na Steam. Ele aparece de novo mais abaixo.

### O login lembrado no volume

Na primeira configuração, uma pessoa abre a tela remota, digita a senha e o código do Steam Guard e deixa "Remember me" marcado. A Steam guarda esse login nos arquivos dela, que estão no volume. Nas próximas vezes que o contêiner sobe, `steam -silent` entra sozinho.

Três consequências:

- A senha e o código **nunca** passam pelo projeto: não estão em variável de ambiente, em arquivo de configuração nem na imagem.
- O volume **é** a credencial. Quem copia o volume leva a conta. Por isso a conta é usada só para transmitir.
- Uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Por isso cada servidor transmitido tem a sua conta e o seu volume.

### Um jogo de 32 bits de 2009 e as bibliotecas antigas

O executável do jogo no Linux se chama `hl2_linux` e é um programa de **32 bits**. Ele foi compilado contra bibliotecas da época: `libpng12`, `libgcrypt11`, `gtk2`, `libopenal`. O Ubuntu 24.04 não traz mais essas versões. Abrir o jogo direto no sistema terminava assim (o **caso 6**):

```
Unable to load module engine.so
```

A mensagem engana: o `engine.so` está lá. O que falta são as bibliotecas de que **ele** depende, e o carregador desiste do conjunto.

A Valve resolve isso há anos com o **Steam Runtime**: uma pasta com as bibliotecas de um sistema antigo de referência, que entra na frente das do sistema. A versão de que o jogo precisa é a **1.0**, apelidada de *scout*, baseada no Ubuntu 12.04. Ela vem com um script `run.sh`:

```
run.sh <comando> <argumentos>
```

O `run.sh` ajusta as variáveis de ambiente (a principal é `LD_LIBRARY_PATH`, a lista de pastas onde o carregador procura bibliotecas) e executa o comando. Não cria contêiner nenhum: é só um ambiente preparado.

Havia uma segunda armadilha. O caminho tradicional desse script, dentro da pasta do cliente (`ubuntu12_32/steam-runtime/run.sh`), virou um arquivo de fachada no cliente novo. O runtime de verdade passou a ser um item da biblioteca, o **Steam Linux Runtime 1.0 (scout)**, que a Steam instala **junto com o jogo**, em:

```
<pasta da Steam>/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh
```

É esse o caminho que o projeto usa.

### `SteamAppId`: como o jogo acha a Steam

Quando a Steam abre um jogo, ela define variáveis de ambiente que dizem ao jogo qual aplicativo ele é. A biblioteca da Steam embutida no jogo lê essas variáveis, procura o cliente da Steam em execução e pede a ele a identidade da conta.

Abrindo o jogo por fora, alguém precisa definir essas variáveis. É o que o script faz:

```sh
export SteamAppId=550
export SteamGameId=550
```

Isso explica a regra do projeto: **a Steam não abre o jogo, mas precisa estar aberta e com o login feito**. Sem ela, o jogo não tem conta para apresentar ao servidor, e os plugins do servidor só tratam a conta de transmissão como tal depois de a Steam confirmá-la.

### Por que abrir o jogo direto

O caminho óbvio seria pedir à Steam: `steam -applaunch 550 <argumentos>`. Foi a primeira versão, e deu três problemas:

| Caso | O que acontecia | Por quê |
|---|---|---|
| 4 | O jogo abortava ao abrir | Dentro do contêiner da Steam, o arquivo `/etc/machine-id` estava vazio, e a biblioteca `libdbus` aborta o programa nessa situação |
| 5 | A cada abertura, uma janela "Processing Vulkan shaders" esperava um clique | É uma etapa da Steam antes de iniciar o jogo. Sem ninguém para clicar, o jogo ficava atrás dela |
| 5 | O jogo desenhava por software: CPU em ~270%, placa em 0% | A Steam roda sem VirtualGL ([caso 2](03-placa-de-video-no-conteiner.md#caso-2-a-steam-não-roda-sob-o-virtualgl)), e o jogo nascia como filho dela |

Abrir o jogo direto resolve os três de uma vez: não há etapa da Steam no caminho, o jogo não roda dentro do contêiner dela, e o `vglrun` é aplicado só nele. Medido depois da mudança: placa entre ~13% e 34% de uso, ~880 MiB de memória de vídeo, jogo a 60 quadros por segundo. (A medida é de 1280x720. Em 1080p, a primeira live de verdade mostrou cerca de 17 imagens novas por segundo, por outro motivo: a fila de desenho do jogo, em [Os gráficos do jogo](#os-gráficos-do-jogo-game_video_settings).)

```mermaid
flowchart LR
    subgraph ANTES["Antes: pela Steam"]
        A1["programa"] --> A2["steam -applaunch 550"]
        A2 --> A3["janela de shaders<br/>(espera clique)"]
        A3 --> A4["jogo dentro do contêiner da Steam<br/>sem VirtualGL"]
    end
    subgraph DEPOIS["Depois: direto"]
        B1["programa"] --> B2["stream-game"]
        B2 --> B3["vglrun → run.sh → hl2.sh → hl2_linux"]
        B3 -. "só pergunta a conta" .-> B4["Steam aberta"]
    end
```

### O `game.sh`, linha a linha

O script [`deploy/docker/game.sh`](../../deploy/docker/game.sh) entra na imagem como o comando `stream-game`. É ele que o programa executa (`Stream:Game:Executable` vale `stream-game` no `appsettings.json` da imagem).

```sh
#!/bin/sh
set -eu

steam_root="${STEAM_ROOT:-$HOME/.steam/debian-installation}"
game="$steam_root/steamapps/common/Left 4 Dead 2"
runtime="$steam_root/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh"
```

`set -eu` para no primeiro erro e trata variável indefinida como erro. `steam_root` é a pasta da Steam: a variável `STEAM_ROOT`, se alguém a definir, ou o lugar onde o instalador do Ubuntu a põe. As outras duas são os caminhos do jogo e do `run.sh` do runtime dentro dela. As aspas existem porque "Left 4 Dead 2" tem espaços.

```sh
if [ ! -x "$game/hl2.sh" ]; then
    echo "The game is not installed in $game." >&2
    exit 1
fi

if [ ! -x "$runtime" ]; then
    echo "The Steam Linux Runtime 1.0 is not installed in $steam_root/steamapps/common." >&2
    exit 1
fi
```

`[ -x arquivo ]` testa se o arquivo existe e é executável. As duas conferências trocam um erro obscuro ("engine.so") por uma frase que diz o que falta. Essas mensagens vão para a saída de erro do script, que é a do contêiner: aparecem em `docker compose logs`.

```sh
log="${XDG_RUNTIME_DIR:-/tmp}/game.log"

export SteamAppId=550
export SteamGameId=550

cd "$game"
```

O arquivo de log fica na pasta de execução (`/tmp/runtime-stream/game.log`). As duas variáveis dizem ao jogo qual aplicativo ele é. O `cd` entra na pasta do jogo, e é dali que o script do jogo é chamado (`./hl2.sh`).

```sh
# The game only reads these from its video file, never from the command line.
video="$game/left4dead2/cfg/video.txt"

if [ -f "$video" ]; then
    for setting in ${GAME_VIDEO_SETTINGS:-}; do
        name="${setting%%=*}"
        value="${setting#*=}"

        sed --in-place --regexp-extended "s/^([[:space:]]*\"setting\.$name\"[[:space:]]+)\"[^\"]*\"/\\1\"$value\"/" "$video"
    done
fi
```

Este bloco é de 2026-12-24. Antes de abrir o jogo, ele escreve os gráficos da imagem no arquivo de vídeo do jogo. A explicação está em [Os gráficos do jogo](#os-gráficos-do-jogo-game_video_settings), mais abaixo.

```sh
set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"

if [ "$STREAM_GPU" = "1" ]; then
    set -- vglrun "$@"
fi

exec "$@" > "$log" 2>&1
```

`set --` troca os argumentos do script pelo que vem depois dele. A primeira linha põe o `run.sh`, o `hl2.sh` e as duas opções fixas **na frente** dos argumentos que o programa passou; a segunda, só com `STREAM_GPU=1`, põe o `vglrun` na frente de tudo. O `exec "$@"` executa o resultado. Com a placa, o comando que roda é:

```sh
vglrun "$runtime" ./hl2.sh -game left4dead2 -steam <os argumentos do programa> > "$log" 2>&1
```

> 📝 **Mudou em 2026-12-24.** Até então o script trazia esse comando escrito por extenso, duas vezes: `exec vglrun "$runtime" ./hl2.sh -game left4dead2 -steam "$@" > "$log" 2>&1` dentro do `if`, e a mesma linha sem `vglrun` depois dele. Montar a linha uma vez só não muda o comando executado. A forma nova chegou à máquina real com o deploy da noite de 2026-12-24: naquela noite o jogo foi aberto à mão por ela, e a live de 2026-12-25 rodou com ela. Os testes desta página com data anterior rodaram com a forma antiga.

O comando, lido da esquerda para a direita, é uma fila de programas em que cada um prepara o ambiente e executa o próximo:

| Pedaço | O que faz |
|---|---|
| `exec` | Substitui o shell pelo comando. Não sobra um processo de script esperando |
| `vglrun` | Põe o VirtualGL na frente do OpenGL, para o desenho ir para a placa ([Placa de vídeo](03-placa-de-video-no-conteiner.md#virtualgl-desenhar-na-placa-mostrar-no-xvfb)). Só com `STREAM_GPU=1` |
| `"$runtime"` | O `run.sh` do Steam Linux Runtime 1.0: põe as bibliotecas antigas na frente das do sistema |
| `./hl2.sh` | O script de partida do próprio jogo, que executa o `hl2_linux` |
| `-game left4dead2` | Qual jogo o motor deve carregar. O mesmo executável serve a mais de um jogo do motor Source |
| `-steam` | O argumento com que os jogos do motor Source são iniciados pela Steam |
| `"$@"` | Todos os argumentos que o programa passou ao `stream-game` (os de `Stream:Game:Arguments`) |
| `> "$log" 2>&1` | Saída normal e de erro do jogo vão para o `game.log`, e não para o log do contêiner |

O programa não guarda o processo que iniciou. Para saber se o jogo está aberto, ele procura um processo chamado `hl2_linux` (`Stream:Game:ProcessName`). Detalhes em [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md).

### O motor Source: argumentos com `-` e comandos com `+`

O Left 4 Dead 2 roda no motor **Source**, da Valve. A linha de comando dele tem duas famílias:

- **`-opção`**: lida uma vez, na partida do motor. Configura coisas que não mudam depois (janela, portas).
- **`+comando`**: um **comando de console**, executado assim que o motor termina de iniciar. Tudo o que se digita no console do jogo pode vir aqui.

Os argumentos da imagem estão em [`deploy/docker/appsettings.json`](../../deploy/docker/appsettings.json):

```json
"Arguments": [ "-novid", "-console", "-netconport", "{consolePort}", "-windowed", "-noborder", "-w", "{width}", "-h", "{height}", "-x", "0", "-y", "0", "+rate", "100000", "+cl_cmdrate", "100", "+cl_updaterate", "100", "+cl_interp_ratio", "2", "+cl_interp", "0.033", "+mat_grain_scale_override", "0", "+mat_queue_mode", "0", "+crosshair", "1", "+volume", "0.7", "+voice_scale", "1", "+clientport", "{clientPort}", "+connect", "{address}" ],
```

| Argumento | O que faz | Por que está aqui |
|---|---|---|
| `-novid` | Pula os vídeos de abertura | Ninguém vai assistir, e eles atrasam a entrada |
| `-console` | Habilita o console do jogo | Os comandos que o programa manda dependem dele |
| `-netconport {consolePort}` | Abre uma **porta TCP** que aceita comandos de console em texto puro e devolve a saída. O programa troca `{consolePort}` por `27999` | É o controle remoto do jogo: perguntar se conectou, mandar comandos, mandar sair |
| `-windowed -noborder` | Janela, sem borda | Não há gerenciador de janelas na tela virtual |
| `-w {width} -h {height}` | Tamanho da janela. O programa troca os dois marcadores pelo tamanho escolhido no site (1920 e 1080 no padrão) | O mesmo tamanho vai para a captura: os dois precisam concordar |
| `-x 0 -y 0` | Posição da janela: o canto superior esquerdo da tela | A tela tem sempre 1920x1080, e a captura lê um retângulo a partir do canto ([Tela virtual](02-tela-virtual-som-e-tela-remota.md#a-tela-é-sempre-a-maior-a-janela-é-que-muda)) |
| `+rate`, `+cl_cmdrate`, `+cl_updaterate`, `+cl_interp_ratio`, `+cl_interp` | Configurações de rede | A seção seguinte |
| `+mat_grain_scale_override 0` | Desliga o granulado de filme do jogo | O granulado mais que dobra a taxa de bits que a imagem pede ([Os gráficos do jogo](#os-gráficos-do-jogo-game_video_settings)) |
| `+mat_queue_mode 0` | Faz o jogo desenhar numa *thread* só | Com a escolha do próprio jogo (`-1`), ele desenhava cerca de 17 imagens novas por segundo dentro do contêiner, com a captura a 60. O jogo não lê este valor do arquivo de vídeo ([Os gráficos do jogo](#os-gráficos-do-jogo-game_video_settings)). Entrou em 2026-12-25, foi publicado no mesmo dia e conferido no contêiner: 55 imagens novas por segundo |
| `+crosshair 1` | Liga a mira | O jogo do contêiner de produção tinha `crosshair 0` salvo nas configurações dele, e a visão em primeira pessoa da transmissão saía sem mira. Um argumento vale mais que o valor salvo. Entrou na noite de 2026-12-25 e foi visto em produção nessa noite: a mira apareceu |
| `+volume 0.7 +voice_scale 1` | Deixa o som do jogo abaixo da voz dos jogadores, sem cortar a voz | O jogo guarda `1.0` e `0.7` como padrão, e a voz saía baixa perto dos tiros e da música. `volume` é o volume geral do jogo e `voice_scale` multiplica só a voz. **O `voice_scale` não passa de 1**: a voz chega ao jogo já perto do máximo, e um multiplicador acima de 1 a corta no teto. Em 2026-12-26 ele foi posto em 2 e, à tarde, em 5, e a voz dos jogadores saiu com chiado na transmissão: numa gravação com 5, a voz de um jogador ficou mais da metade do tempo presa no teto, como uma onda quadrada ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)). Com `0.7` e `1`, o som do jogo cai cerca de 3 dB (numa live com 11 jogadores, `volume 0.5` o abaixou em cerca de 7 dB) e a voz não é cortada. Não foi medido se o `volume` abaixa a voz junto: se abaixa, o que põe a voz acima do padrão do jogo é só o `voice_scale` em 1 no lugar de 0,7, cerca de 3 dB. Os dois vão como argumento porque um argumento vale mais que o valor salvo, e o jogo salva o `volume` nas configurações dele |
| `+clientport {clientPort}` | A porta UDP **de onde** o jogo fala com o servidor (o padrão do jogo é `27005`). O programa troca `{clientPort}` por `Stream__Game__ClientPort`, que o Compose define para cada servidor: `27667` no servidor-1 e `27668` no servidor-2 | Dois jogos atrás do mesmo roteador que falam com o mesmo endereço pela mesma porta podem não conseguir conectar (o erro é o jogo repetindo "Retrying" até desistir). Os dois contêineres e os computadores da casa ficam atrás do mesmo roteador, então cada contêiner usa uma porta só dele, diferente da de quem joga na casa. Entrou em 2026-12-26, conferido no contêiner: o console responde `"clientport" = "27667"` e a porta UDP 27667 aparece aberta |
| `+connect {address}` | Conecta ao servidor. O programa troca `{address}` pelo endereço que o site informou | É o objetivo de abrir o jogo |

Do que os jogadores costumam pôr nas opções de inicialização, o resto ficou de fora de propósito:

| Opção | Por que não entrou |
|---|---|
| `-lv` | Tira o sangue e a violência da imagem. Quem assiste tem de ver o jogo como ele é |
| `+precache_all_survivors 1` | É uma variável protegida por *cheats* e do lado do servidor: num servidor de verdade o valor volta ao padrão ao conectar. Só faz efeito em quem hospeda a partida no próprio jogo |
| `-nojoy` | Desliga o suporte a controle. O contêiner não tem controle nenhum |
| `-noforcemaccel`, `-noforcemparms`, `-noforcemspd` | Impedem o jogo de mexer na aceleração do mouse do Windows. O contêiner é Linux e ninguém usa o mouse nele |

A porta de console merece atenção. Ela não tem senha. O que a protege é o lugar: ela existe só dentro do contêiner, e o Compose **não a publica**. O programa fala com ela por `127.0.0.1`.

### Os gráficos do jogo: `GAME_VIDEO_SETTINGS`

O jogo guarda as opções de vídeo num arquivo, `left4dead2/cfg/video.txt`, dentro da pasta dele no volume. Cada opção é uma linha `"setting.<nome>" "<valor>"`. Duas delas interessam à transmissão, e têm uma pegadinha: o jogo **não as aceita** pela linha de comando nem pelo console. Digitadas ali, a resposta é `Unknown command`. Só valem se estiverem no arquivo quando o jogo abre.

Por isso o `game.sh` edita o arquivo antes de abrir o jogo. A variável de ambiente `GAME_VIDEO_SETTINGS` traz pares `nome=valor` separados por espaços. O padrão da imagem:

```
GAME_VIDEO_SETTINGS="mat_antialias=4 mat_forceaniso=16"
```

| Par | O que é | Valor |
|---|---|---|
| `mat_antialias=4` | Antisserrilhado: suaviza as bordas em escada dos objetos | 4x |
| `mat_forceaniso=16` | Filtro anisotrópico: deixa nítidas as texturas vistas de lado, como o chão ao longe | 16x |

**A fila de desenho (`mat_queue_mode`) passou por aqui em 2026-12-25, e saiu.** A primeira live de verdade saiu travada: o jogo desenhava cerca de 17 imagens novas por segundo, com a captura a 60. A causa foi a fila de desenho em várias *threads* (`mat_queue_mode -1`, a escolha do próprio jogo) sob o VirtualGL, dentro do contêiner. Com `mat_queue_mode 0` (uma *thread* só), digitado no console do jogo, foi a 53–59 e ficou aí. Como se mediu, e o que foi descartado (a placa, o processador, o VirtualGL sozinho), está em [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md#como-medir).

A primeira correção foi escrever o valor como um terceiro par de `GAME_VIDEO_SETTINGS` (`mat_queue_mode=0`), para o `game.sh` gravá-lo no `video.txt`. Um teste mostrou que o jogo **ignora** o valor ali, e o par saiu do `Dockerfile` antes de qualquer publicação. O valor passou para os argumentos, ao lado do granulado: `+mat_queue_mode 0`, em `Stream:Game:Arguments`.

| O que foi feito (2026-12-25) | O que se viu |
|---|---|
| Leitura do `video.txt` do volume da máquina real | O arquivo **tem** a linha `"setting.mat_queue_mode"`, com `-1`: o `sed` do `game.sh` teria o que trocar |
| Numa cópia do jogo no Windows: `"setting.mat_queue_mode" "0"` no `video.txt` | O jogo abriu e o console respondeu `"mat_queue_mode" = "-1"`: o valor do arquivo **não** foi obedecido. Com o jogo fechado, o arquivo ainda tinha `0` |
| Na mesma cópia: `-1` no arquivo e `+mat_queue_mode 0` nos argumentos | O console respondeu `"mat_queue_mode" = "0" ( def. "-1" )` |
| Depois da publicação, no contêiner Linux da máquina: um jogo aberto à mão num mapa local, com os argumentos de produção | O console respondeu `"mat_queue_mode" = "0" ( def. "-1" )` |
| No mesmo jogo: uma captura da tela sem compressão, com a visão girando | 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C |

> ⚠️ **Atenção: o que foi conferido, e onde.** Até a publicação, o argumento só tinha sido conferido na cópia do jogo no Windows, e a medição de 53–59 era a da live, com o valor digitado no console. Um argumento `+comando` é um comando de console executado na abertura: é o mesmo caminho dessa medição, mas faltava ver no contêiner. As correções foram publicadas em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). As duas últimas linhas da tabela são a conferência no contêiner Linux, feita no mesmo dia: o jogo obedeceu ao argumento e desenhou 55 imagens novas por segundo ([a medição](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a imagem ficou entre 53 e 60 imagens por segundo. Foi um jogador e alguns minutos, não uma partida inteira ([o teste](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

O bloco do script, pedaço a pedaço:

| Pedaço | O que faz |
|---|---|
| `[ -f "$video" ]` | Só mexe se o arquivo existir. Num volume novo, com o jogo nunca aberto, ele ainda não existe: nada é escrito daquela vez |
| `for setting in ${GAME_VIDEO_SETTINGS:-}` | Um giro por par. Sem aspas de propósito: o shell separa os pares nos espaços. O `:-` evita o erro do `set -u` se a variável não existir |
| `${setting%%=*}` | O que vem **antes** do primeiro `=`: o nome |
| `${setting#*=}` | O que vem **depois** do primeiro `=`: o valor |
| `sed --in-place ...` | Na linha `"setting.<nome>"` do arquivo, troca o valor entre aspas pelo novo. Uma linha que não existe no arquivo não é criada |

**E o granulado de filme?** Ele é diferente. O jogo aceita `mat_grain_scale_override` como comando, então ele vai na linha de comando: `+mat_grain_scale_override 0`, em `Stream:Game:Arguments`. Escrito no `video.txt`, ele **não** foi obedecido: a variável continuou em 1. A fila de desenho (`mat_queue_mode`) é do mesmo tipo, como o teste acima mostrou.

| Opção | Onde é definida | Por quê |
|---|---|---|
| Antisserrilhado, filtro anisotrópico | `GAME_VIDEO_SETTINGS` → `video.txt` | O jogo só lê do arquivo |
| Granulado de filme | `+mat_grain_scale_override 0` nos argumentos | O jogo aceita como comando; no arquivo não valeu |
| Fila de desenho (`mat_queue_mode`), desde 2026-12-25 | `+mat_queue_mode 0` nos argumentos | O jogo aceita como comando; no arquivo não valeu (teste numa cópia do jogo no Windows). Como argumento, conferido depois no contêiner Linux |

Por que estes valores, e por que o granulado saiu, está em [Como a qualidade foi escolhida](05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24). Em resumo: com granulado, a mesma imagem parada pediu 2,4 vezes mais bits; e o antisserrilhado ficou em 4x, e não em 8x, para sobrar placa para um segundo jogo.

Estas opções ficam na imagem, e não no site, porque dependem da placa de vídeo da máquina. O que fica no site é a qualidade do **vídeo**: tamanho, quadros por segundo e taxa de bits.

### As configurações de rede e o lerp

Num jogo online, o servidor manda ao cliente "fotos" do estado do mundo (*snapshots*) várias vezes por segundo. O cliente não mostra a foto mais nova: ele mostra o mundo **um pouco no passado**, para ter sempre duas fotos entre as quais desenhar o movimento com suavidade. Esse recuo se chama **interpolação**, e o tamanho dele é o **lerp**.

| Variável | O que é | Valor |
|---|---|---|
| `rate` | Quantos bytes por segundo o cliente aceita receber | `100000` |
| `cl_cmdrate` | Quantas vezes por segundo o cliente manda comandos ao servidor | `100` |
| `cl_updaterate` | Quantos *snapshots* por segundo o cliente pede | `100` |
| `cl_interp_ratio` | Quantos *snapshots* de folga a interpolação quer | `2` |
| `cl_interp` | O recuo mínimo da interpolação, em segundos | `0.033` |

A conta do lerp:

```
lerp = max(cl_interp, cl_interp_ratio / cl_updaterate)
     = max(0.033, 2 / 100)
     = max(0.033, 0.020)
     = 0.033 s = 33 ms
```

O servidor pode limitar o que o cliente pede; os valores acima são o pedido.

Com as configurações padrão do cliente, o lerp é de **100 ms**. Servidores competitivos não aceitam isso em jogadores, e o ZoneMod avisava que a conta tinha sido **movida para espectador por causa do lerp**. A conta já é espectadora, mas o aviso aparecia e o valor estava fora do que o modo de partida espera. Foi o **caso 10**, resolvido com os cinco argumentos `+` da tabela.

### Depois de conectar: os `ConnectedCommands`

Entrar no servidor não deixa a tela pronta para filmar. Quando o programa percebe que o jogo **terminou de carregar o mapa**, ele manda pela porta de console os comandos de `Stream:Game:ConnectedCommands` e só depois cria a transmissão e inicia a captura. Se o jogo passar por outra tela de carregamento (troca de mapa) ou cair e voltar, os comandos são mandados de novo:

```json
"ConnectedCommands": [ "hidepanel info", "hidepanel specgui", "gameui_hide", "net_graph 0", "cl_showpos 0", "hud_zombieteam 0" ]
```

| Comando | O que faz | Por quê |
|---|---|---|
| `hidepanel info` | Fecha o painel de boas-vindas do servidor (o MOTD, *message of the day*) | **Caso 8**: o painel cobria a imagem até alguém clicar |
| `gameui_hide` | Esconde o console e os menus | O console aberto por `-console` ficaria na frente. Mandado **durante** o carregamento do mapa, deixava a visão preta: por isso o programa espera o mapa carregar (ver abaixo) |
| `net_graph 0` | Desliga o gráfico de rede | Limpa a tela |
| `cl_showpos 0` | Desliga o mostrador de posição | Limpa a tela |
| `hidepanel specgui` | Fecha o painel de espectador do jogo: as faixas cinzas no alto e embaixo | Elas escureciam a imagem em volta da HUD. Voltam num mapa novo, e os comandos repetidos as tiram de novo |
| `hud_zombieteam 0` | Desliga a fila de infectados do jogo, embaixo | A HUD da transmissão já mostra os infectados, e o painel de baixo dela ficava por cima da fila (visto numa partida em 2026-12-30) |

E como o programa sabe em que ponto o jogo está? Mandando `status`, `getpos` e `name` (o terceiro, desde a noite de 2026-12-25) pela mesma porta, numa conexão só, e lendo a resposta:

| O que a resposta tem | Estado | O que o programa faz |
|---|---|---|
| Nenhuma linha `hostname:` (ou a porta nem responde) | `Offline`: fora de um servidor | Espera; se já estava no ar, manda `connect` de novo (ou abre o jogo de novo, se ele fechou) |
| `hostname:`, mas a posição é `setpos 0.000000 0.000000 0.000000` (ou não veio) | `Loading`: no servidor, ainda na tela de carregamento | Espera, sem mandar nada |
| `hostname:` e uma posição, mas a linha da própria conta na lista de jogadores não diz `active`; ou diz, e a posição ainda é a da primeira vez em que foi vista assim | `Loading`: o jogo está entrando, ou já consta como ativo e ainda não desenhou a partida | Espera, sem mandar nada |
| `hostname:`, a conta `active`, e um `setpos` com uma posição que **mudou** desde a primeira vez (ou 1 minuto depois dela) | `Playing`: o mapa carregou e o jogo desenha | Manda os `ConnectedCommands`, cria a transmissão e inicia a captura |

Por que não basta o `hostname:`? Porque ele aparece assim que o servidor aceita o cliente, **antes** de o mapa carregar. No teste de 2026-12-24, o `hostname:` apareceu 14 s depois de o jogo ser iniciado, e a posição só deixou de ser zero aos 33 s. Até 2026-12-23 o programa ia ao ar no `hostname:`: a transmissão começava na tela de carregamento, e o `gameui_hide` mandado nesse intervalo deixava a visão preta ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)).

E por que não basta a posição diferente de zero, como foi de 2026-12-24 até a noite de 2026-12-25? Porque um jogo mandado entrar de novo no servidor (é o que o sistema de casters faz com a conta numa partida nova) continua respondendo a posição **anterior** enquanto carrega, e o servidor já o lista como `active` de 14 a 16 s antes de ele desenhar a partida. Os dois `mat_setvideomode` da abertura, enviados nesses segundos a um jogo aberto do zero, deixavam a imagem preta pela transmissão inteira. Por isso a regra de hoje olha a linha da conta na lista de jogadores e espera a posição **mudar** ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha)).

## Exemplo concreto

Do programa até o processo do jogo, com um endereço **fictício** (`203.0.113.10:27015`):

| Passo | Comando |
|---|---|
| 1. O programa executa | `stream-game -novid -console -netconport 27999 -windowed -noborder -w 1920 -h 1080 -x 0 -y 0 +rate 100000 +cl_cmdrate 100 +cl_updaterate 100 +cl_interp_ratio 2 +cl_interp 0.033 +mat_grain_scale_override 0 +mat_queue_mode 0 +crosshair 1 +volume 0.7 +voice_scale 1 +clientport 27667 +connect 203.0.113.10:27015` |
| 1b. O `stream-game`, antes de abrir o jogo | Escreve `mat_antialias` 4 e `mat_forceaniso` 16 no `video.txt` do jogo |
| 2. O `stream-game` vira | `vglrun <steam>/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh ./hl2.sh -game left4dead2 -steam -novid -console ... +connect 203.0.113.10:27015` |
| 3. No fim da fila | O processo `hl2_linux`, de 32 bits, com o VirtualGL carregado, as bibliotecas do runtime 1.0 e `SteamAppId=550` no ambiente |
| 4. O jogo | Pergunta a conta à Steam, abre a janela de 1920x1080 no canto da tela `:0`, abre a porta `27999` e conecta ao servidor |
| 5. O programa, a cada 15 s | Manda `status`, `getpos` e `name` para `127.0.0.1:27999` e procura `hostname:`, a própria conta `active` na lista de jogadores e um `setpos` que mudou desde a primeira vez |
| 6. Ao encontrar os dois | Manda `hidepanel info`, `hidepanel specgui`, `gameui_hide`, `net_graph 0`, `cl_showpos 0`, `hud_zombieteam 0`, cria a transmissão e inicia a captura |

No teste ponta a ponta de 2026-12-23, com o programa daquele dia (que só olhava o `hostname:`), o jogo foi iniciado às 23:11:51 e a captura começou às 23:12:08, 17 segundos depois: a primeira conferência acontece 15 s depois de abrir o jogo, e nela o jogo já estava no servidor. Com o programa de hoje, a captura espera o mapa: no teste de 2026-12-24, o primeiro quadro capturado já era do jogo.

## 🧪 Experimente

Na máquina de transmissão, na pasta da instalação (`~/l4d2-match-stream`):

```bash
# 1. O jogo e o runtime estão no volume?
docker compose exec servidor-1 sh -c 'ls "$HOME/.steam/debian-installation/steamapps/common"'
#   esperado: "Left 4 Dead 2" e "SteamLinuxRuntime"

# 2. O jogo é mesmo de 32 bits? O quinto byte de um executável do Linux diz: 01 = 32 bits, 02 = 64 bits
docker compose exec servidor-1 sh -c 'od -An -tx1 -j4 -N1 "$HOME/.steam/debian-installation/steamapps/common/Left 4 Dead 2/hl2_linux"'
#   01
docker compose exec servidor-1 od -An -tx1 -j4 -N1 /usr/bin/ffmpeg
#   02

# 3. Pedir uma janela à Steam que já está aberta (olhe pela tela remota)
docker compose exec servidor-1 steam steam://open/main

# 4. O que o jogo escreveu na última vez que abriu
docker compose exec servidor-1 tail -n 30 /tmp/runtime-stream/game.log

# 5. Com o jogo aberto: falar com ele pela porta de console, como o programa faz
docker compose exec servidor-1 bash -c 'exec 3<>/dev/tcp/127.0.0.1/27999; printf "status\ngetpos\n" >&3; timeout 2 cat <&3'
#   conectado a um servidor, a resposta tem uma linha "hostname: ..."
#   com o mapa carregado, tem também "setpos <x> <y> <z>; setang ..." com números diferentes de zero
```

O passo 5 abre uma conexão TCP só com o `bash` (o caminho `/dev/tcp/...` é um recurso dele), escreve `status` e `getpos` e lê a resposta por 2 segundos. É, em essência, o que o `GameClient` faz em C#.

E a conta do lerp você pode refazer no papel: troque `cl_updaterate` por `30` e mantenha o resto. O resultado passa a ser `max(0.033, 2/30) = 0.067 s`: quem manda agora é a razão, não o mínimo.

## E se...?

| Situação | O que acontece |
|---|---|
| **O jogo não está instalado no volume** | O `stream-game` escreve "The game is not installed in ..." no log do contêiner e sai. O programa não vê o jogo conectar, espera o tempo de partida (3 min) e tenta de novo |
| **O jogo está instalado, mas o Steam Linux Runtime 1.0 não** | Mesma coisa, com a mensagem "The Steam Linux Runtime 1.0 is not installed in ..." |
| **A Steam não está aberta ou perdeu o login** | O jogo não tem conta para apresentar ao servidor. Uma pessoa precisa voltar à tela remota e entrar de novo. O que exatamente aparece nesse caso não foi anotado |
| **A mesma conta abre o jogo em outro computador** | A Steam não deixa uma conta jogar em dois lugares ao mesmo tempo. Por isso a conta é só de transmissão |
| **Uma atualização da Steam muda as pastas de novo** | Já aconteceu uma vez (o `run.sh` antigo virou fachada). As conferências do começo do `stream-game` dizem o que não foi encontrado |
| **O servidor não está num modo de partida** (**caso 9**) | Fora do modo de partida, o jogo expulsa com "All players idle" quando só há espectadores humanos. No ZoneMod isso não acontece. A live de 2026-12-25 mostrou outro efeito: o programa entrou quando o servidor ainda era o jogo puro, sem o modo de partida carregado, e a conta de transmissão ficou cerca de um minuto e meio como sobrevivente, com o placar aberto. Corrigido em 2026-12-25, com teste unitário, e publicado no mesmo dia (imagem da revisão `61830e7`): o programa só conta uma partida quando o site informa o modo de partida do servidor. Visto num teste em produção, com um jogador de verdade: com o servidor ainda no jogo comum, o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331) · [Pontos de atenção](../06-pontos-de-atencao.md)) |
| **Tirar os argumentos `+cl_interp...`** | O **caso 10** volta: lerp de 100 ms e o aviso do ZoneMod |
| **Tirar `hidepanel info` dos `ConnectedCommands`** | O **caso 8** volta: o painel de boas-vindas fica na frente da imagem |
| **O `video.txt` ainda não existe** (volume novo, jogo nunca aberto) | O `stream-game` não escreve nada daquela vez: o jogo abre com os gráficos que ele mesmo escolher. Os valores entram numa abertura em que o arquivo já exista |
| **Pôr `mat_grain_scale_override=0` em `GAME_VIDEO_SETTINGS`** | Não funciona: escrito no `video.txt`, o valor não foi obedecido (a variável ficou em 1). O granulado se desliga pelo argumento `+mat_grain_scale_override 0` |
| **Tentar `+mat_antialias 4` na linha de comando** | O jogo responde `Unknown command`. Só vale pelo arquivo de vídeo |
| **A imagem sai travada, com a captura a 60** | Foi a primeira live de verdade (2026-12-25): cerca de 17 imagens novas por segundo, por causa da fila de desenho em várias *threads*. `mat_queue_mode 0` no console levou a 53–59. O argumento `+mat_queue_mode 0` foi publicado em 2026-12-25 e conferido no contêiner: 55 imagens novas por segundo num mapa local, e de 53 a 60 num teste em produção com um jogador, por alguns minutos ([Os gráficos do jogo](#os-gráficos-do-jogo-game_video_settings)) |
| **Pôr `mat_queue_mode=0` em `GAME_VIDEO_SETTINGS`** | Não funciona, como o granulado. Foi a primeira tentativa, em 2026-12-25. O `video.txt` da máquina real tem a linha `"setting.mat_queue_mode"`, mas numa cópia do jogo no Windows o valor `0` escrito ali não foi obedecido: o console respondeu `-1`. O valor vai pelo argumento `+mat_queue_mode 0` |
| **`STREAM_STEAM=0`** | O script de entrada não inicia a Steam. Serve para o teste do contêiner, que usa uma janela substituta no lugar do jogo |
| **O jogo trava ou fecha no meio da partida** | O programa percebe pelo `status` sem resposta e pelo processo que sumiu, e abre o jogo de novo ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)) |
| **O servidor troca de mapa no meio da partida** | A resposta passa a ter `hostname:` sem posição: é `Loading`, não queda. O programa espera e, quando o mapa carrega, manda os `ConnectedCommands` de novo. Não manda `connect` (testado em 2026-12-24 com `changelevel`: a conta continuou conectada, sem reconectar) |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `Dockerfile` | `steam-installer`, a resposta à licença, `PATH=/usr/games`, `STREAM_STEAM=1`, `GAME_VIDEO_SETTINGS` | [`Dockerfile`](../../Dockerfile) |
| `entrypoint.sh` | `steam -silent`, sem VirtualGL e sem as variáveis `Stream__*` | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) |
| `game.sh` (`stream-game`) | Escreve os gráficos no `video.txt` e abre o jogo direto, com o runtime 1.0 e o `vglrun` | [`game.sh`](../../deploy/docker/game.sh) · [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md) |
| `deploy/docker/appsettings.json` | `Executable`, `Arguments`, `ProcessName`, `ConnectedCommands` | [`appsettings.json`](../../deploy/docker/appsettings.json) |
| `GameClient` | Inicia o `stream-game`, fala com a porta de console, fecha o jogo | [`GameClient.cs`](../../src/L4D2MatchStream/Game/GameClient.cs) · [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md) |
| `AppConsts.Game.cs` | `status`, `getpos`, `quit`, `connect `, os marcadores `hostname:` e `setpos ` | [`AppConsts.Game.cs`](../../src/L4D2MatchStream/AppConsts.Game.cs) |
| `docker-compose.yml` | As `security_opt` de que a Steam precisa; um volume por conta | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| Operação | Login na Steam e instalação do jogo pela tela remota | [Primeira configuração](../04-operacao/02-primeira-configuracao.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **`steam-installer` × cliente da Steam** | O primeiro é um pacote do Ubuntu, na imagem. O segundo é o que ele baixa, no volume |
| **Contêiner do Docker × contêiner da Steam** | O do Docker é o do projeto. O da Steam (pressure-vessel/bubblewrap) é criado por ela, lá dentro, para o próprio cliente |
| **Steam Runtime × Steam Linux Runtime 1.0 (scout)** | "Steam Runtime" é o nome geral das bibliotecas de referência da Valve. O "1.0 (scout)" é a versão antiga, a de que este jogo precisa, instalada como um item da biblioteca junto com o jogo |
| **`run.sh` × pressure-vessel** | O `run.sh` do runtime 1.0 só ajusta variáveis de ambiente. O pressure-vessel cria um contêiner |
| **`hl2.sh` × `hl2_linux` × `stream-game`** | `hl2_linux` é o executável do jogo. `hl2.sh` é o script do jogo que o inicia. `stream-game` é o script **do projeto**, que chama o `hl2.sh` com o ambiente certo |
| **`steam -applaunch 550` × `SteamAppId=550`** | O primeiro pede à Steam para abrir o jogo. O segundo só diz ao jogo, aberto por fora, qual aplicativo ele é |
| **`-opção` × `+comando`** | `-` configura o motor na partida. `+` é um comando de console executado depois |
| **`+comando` × `video.txt`** | Nem tudo é comando. O antisserrilhado e o filtro anisotrópico só são lidos do arquivo de vídeo; o granulado e a fila de desenho (`mat_queue_mode`) só valeram como comando |
| **`-console` × `-netconport`** | O primeiro habilita o console na tela. O segundo abre uma porta TCP para o mesmo console |
| **Lerp × ping** | O ping é o tempo de ida e volta até o servidor, coisa da rede. O lerp é um recuo escolhido pelo cliente para suavizar o movimento |
| **Porta do servidor de jogo × porta de console** | `27015` (ou outra) é onde o **servidor** atende, do outro lado. `27999` é local, do **cliente**, para receber comandos |

## Veja também

- [Contêineres e Docker](01-conteineres-e-docker.md): o caso 1 por dentro (seccomp, AppArmor, user namespaces).
- [Placa de vídeo no contêiner](03-placa-de-video-no-conteiner.md): o `vglrun` e os casos 2 e 5 do lado da placa.
- [Cliente do jogo](../03-codigo/03-cliente-do-jogo.md): o `GameClient` e a porta de console no código.
- [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md): o que o servidor faz com a conta depois que ela entra.
- [Primeira configuração](../04-operacao/02-primeira-configuracao.md): o login e a instalação do jogo.
- [Runbook](../04-operacao/04-runbook.md): o que olhar quando o jogo não entra.

📚 [Steam Runtime (Valve)](https://github.com/ValveSoftware/steam-runtime) · [steam-runtime-tools (pressure-vessel)](https://gitlab.steamos.cloud/steamrt/steam-runtime-tools) · [bubblewrap](https://github.com/containers/bubblewrap) · [Protocolo `steam://`](https://developer.valvesoftware.com/wiki/Steam_browser_protocol) · [Opções de linha de comando do motor Source](https://developer.valvesoftware.com/wiki/Command_line_options) · [Rede no motor Source (interpolação)](https://developer.valvesoftware.com/wiki/Source_Multiplayer_Networking) · [Steamworks: `SteamAPI_Init`](https://partner.steamgames.com/doc/api/steam_api#SteamAPI_Init)

## ✅ Autoavaliação

1. A Steam não abre o jogo. Por que, então, ela precisa estar aberta e com o login feito?
   <details><summary>Resposta</summary>

   Porque o jogo não tem login próprio: ao iniciar, ele procura o cliente da Steam em execução e pede a identidade da conta (as variáveis `SteamAppId=550` e `SteamGameId=550` dizem qual aplicativo ele é). Sem a Steam, o jogo não tem conta para apresentar ao servidor.
   </details>

2. O que é o Steam Linux Runtime 1.0, e que erro aparecia sem ele?
   <details><summary>Resposta</summary>

   É uma pasta com bibliotecas antigas de referência (da época do Ubuntu 12.04), que o `run.sh` põe na frente das do sistema. O jogo é de 32 bits e depende de versões que o Ubuntu 24.04 não traz (`libpng12`, `libgcrypt11`, `gtk2`, `libopenal`). Sem o runtime, o erro era "Unable to load module engine.so".
   </details>

3. Cite os três problemas de pedir à Steam para abrir o jogo, e diga como abrir direto resolve cada um.
   <details><summary>Resposta</summary>

   (1) O jogo abortava por causa do `/etc/machine-id` vazio dentro do contêiner da Steam: aberto direto, ele não roda nesse contêiner. (2) A janela "Processing Vulkan shaders" esperava um clique: é uma etapa da Steam, que deixa de existir. (3) O jogo desenhava por software, por nascer filho de uma Steam sem VirtualGL: o `stream-game` põe o `vglrun` só no jogo.
   </details>

4. Com `STREAM_GPU=1`, o fim do `game.sh` executa o equivalente a `exec vglrun "$runtime" ./hl2.sh -game left4dead2 -steam "$@" > "$log" 2>&1`. Diga o papel de cada pedaço.
   <details><summary>Resposta</summary>

   `exec` troca o shell pelo comando; `vglrun` manda o desenho para a placa; `"$runtime"` (o `run.sh`) entrega as bibliotecas antigas; `./hl2.sh` é o script do jogo que inicia o `hl2_linux`; `-game left4dead2 -steam` são os argumentos fixos do jogo; `"$@"` são os argumentos vindos do programa; `> "$log" 2>&1` manda toda a saída para o `game.log`.
   </details>

5. Com `cl_interp 0.033`, `cl_interp_ratio 2` e `cl_updaterate 100`, qual é o lerp? E por que o projeto se preocupou com isso, se a conta é espectadora?
   <details><summary>Resposta</summary>

   `max(0.033, 2/100) = 0.033 s`, ou 33 ms. Com os valores padrão do cliente o lerp é de 100 ms, e o ZoneMod avisava que a conta tinha sido movida para espectador por causa do lerp. Os argumentos deixam a conta dentro do que o modo de partida espera.
   </details>

6. Como o programa sabe que o jogo entrou no servidor, e o que ele faz em seguida?
   <details><summary>Resposta</summary>

   Ele manda `status` e `getpos` pela porta de console (`-netconport 27999`, TCP local). `hostname:` na resposta diz que o jogo está num servidor; um `setpos` com posição diferente de zero diz que o mapa terminou de carregar; e, desde a noite de 2026-12-25, o programa pergunta também `name`, confere que a própria conta está `active` na lista de jogadores e espera a posição **mudar** (ou 1 minuto), porque o jogo consta como ativo alguns segundos antes de desenhar a partida. Só então ele manda os `ConnectedCommands` (`hidepanel info`, `gameui_hide`, `net_graph 0`, `cl_showpos 0`) para limpar a tela, cria a transmissão e inicia a captura.
   </details>
