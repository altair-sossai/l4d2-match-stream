# Placa de vídeo no contêiner

[← Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md) · [Início](../README.md) · Próximo: [Steam e o jogo no Linux →](04-steam-e-o-jogo-no-linux.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** um contêiner não enxerga a placa de vídeo sozinho, e uma tela virtual não tem placa nenhuma; o projeto usa o **NVIDIA Container Toolkit** para entregar a placa ao contêiner, o **VirtualGL** para o jogo desenhar nela mesmo com a janela na tela virtual, e o **NVENC** para o `ffmpeg` comprimir o vídeo nela também.

## O problema que isso resolve

A [página anterior](02-tela-virtual-som-e-tela-remota.md) deu ao jogo uma tela. Falta dar a ele quem desenhe. Um jogo 3D manda dezenas de milhares de triângulos por quadro para uma **GPU** (*Graphics Processing Unit*, o processador da placa de vídeo), 60 vezes por segundo. Sem ela, a CPU faz esse trabalho, e faz mal.

Isso foi medido no projeto. Com o jogo desenhando por software, a CPU ficava em cerca de **270%** (quase três núcleos inteiros) e a placa em **0%**. E ainda faltava comprimir 60 quadros de 1280x720 por segundo para o vídeo, outro trabalho pesado. Em 1920x1080, o padrão desde 2026-12-24, a conta piora: o desenho por software ocupou as oito *threads* da máquina.

São três problemas separados, cada um com a sua peça:

| Problema | Peça | Onde é configurada |
|---|---|---|
| O contêiner não vê a placa | NVIDIA Container Toolkit | A máquina (`config.toml`) e o Compose (`runtime: nvidia`) |
| A tela virtual não tem placa: o desenho cai na CPU | VirtualGL (`vglrun`) | A imagem e o `game.sh` |
| Comprimir o vídeo na CPU é caro | NVENC (`h264_nvenc`) | Os argumentos do `ffmpeg` no `appsettings.json` |

## Analogia

> 💡 **Analogia.** Em C#, pense numa interface `IDesenho` com duas implementações: `DesenhoPorCpu` e `DesenhoNaPlaca`. O jogo pede um `IDesenho` **à tela**. A tela é o Xvfb, que só tem a implementação por CPU para oferecer. O VirtualGL é um **decorador** posto na frente: ele recebe as chamadas do jogo, manda o trabalho para `DesenhoNaPlaca` e, quando o quadro fica pronto, devolve a imagem pronta à tela, que só precisa mostrá-la.

Onde a analogia deixa de valer: não existe contêiner de injeção de dependência registrando esse decorador. Ele é enfiado **à força** dentro do processo do jogo pelo carregador de bibliotecas do Linux, sem o jogo saber. Funciona com programas que usam o OpenGL do jeito clássico (o jogo) e quebra com os que não usam (o cliente novo da Steam, [caso 2](#caso-2-a-steam-não-roda-sob-o-virtualgl)).

## Como funciona

### Por que um contêiner não enxerga a placa sozinho

Para um programa usar uma placa NVIDIA no Linux, ele precisa de três coisas:

| O quê | Onde mora | Um contêiner comum tem? |
|---|---|---|
| O **módulo do kernel** do driver | No kernel da máquina | Sim, sem fazer nada: o kernel é o da máquina |
| Os **arquivos de dispositivo** (`/dev/nvidia0`, `/dev/nvidiactl`...) | Em `/dev` | **Não.** O contêiner tem um `/dev` próprio, só com o básico |
| As **bibliotecas do driver** (`libGLX_nvidia.so`, `libEGL_nvidia.so`, `libnvidia-encode.so`...) | Em `/usr/lib` da máquina | **Não.** O contêiner tem os arquivos da imagem, não os da máquina |

O terceiro item tem uma armadilha: as bibliotecas precisam ser **exatamente da mesma versão** do módulo do kernel. Não dá para instalá-las na imagem, porque a imagem não sabe qual driver a máquina tem (na máquina do projeto, o 580; em outra, outro).

### NVIDIA Container Toolkit

O **NVIDIA Container Toolkit** resolve isso no momento em que o contêiner é **criado**: ele copia para dentro (por montagem) os arquivos de dispositivo e as bibliotecas do driver **da máquina**. A imagem continua genérica; a parte que depende do driver chega de fora.

```mermaid
flowchart TB
    subgraph HOST["Máquina (Ubuntu Server 24.04)"]
        K["Módulo do kernel NVIDIA (driver 580)"]
        L["Bibliotecas do driver<br/>64 bits e 32 bits (:i386)"]
        D["/dev/nvidia*"]
        T["NVIDIA Container Toolkit<br/>(runtime 'nvidia', modo legacy)"]
        subgraph C["Contêiner servidor-1 (runtime: nvidia)"]
            CL["as mesmas bibliotecas, montadas"]
            CD["os mesmos /dev/nvidia*"]
            G["hl2_linux (32 bits) + VirtualGL"]
            F["ffmpeg (64 bits) + h264_nvenc"]
        end
    end
    L -- "montadas na criação" --> T
    D --> T
    T --> CL
    T --> CD
    G --> CL
    F --> CL
    CL --> K
    CD --> K
```

Dois pontos de configuração fazem isso acontecer:

**No Compose**, `runtime: nvidia`. O Docker normalmente cria contêineres com um programa chamado `runc`. O Toolkit instala um substituto, registrado com o nome `nvidia`, que faz o mesmo trabalho e mais a entrega da placa.

**Na imagem**, duas variáveis que o Toolkit lê ([`Dockerfile`](../../Dockerfile)):

```dockerfile
    NVIDIA_VISIBLE_DEVICES=all \
    NVIDIA_DRIVER_CAPABILITIES=all
```

| Variável | Significado |
|---|---|
| `NVIDIA_VISIBLE_DEVICES=all` | Quais placas entregar: todas (a máquina tem uma) |
| `NVIDIA_DRIVER_CAPABILITIES=all` | Quais **partes do driver** entregar. O padrão não inclui tudo. Entre as partes estão `graphics` (OpenGL e EGL, para o jogo), `video` (codificação e decodificação, para o NVENC), `utility` (o `nvidia-smi`) e `compat32` (bibliotecas de 32 bits) |

### Modo `legacy`, CDI e as bibliotecas de 32 bits

O Toolkit sabe entregar a placa de mais de um jeito. O jeito é escolhido em `/etc/nvidia-container-runtime/config.toml`, na máquina:

```toml
[nvidia-container-runtime]
mode = "legacy"
```

| Modo | Como entrega | O que foi observado no projeto (Toolkit 1.20) |
|---|---|---|
| `legacy` | Um programa do Toolkit roda logo antes de o contêiner iniciar, descobre o que o driver da máquina tem e monta tudo lá dentro | O contêiner recebe as bibliotecas de 64 **e de 32 bits** |
| CDI (*Container Device Interface*), o caminho do modo padrão | Uma descrição pronta do dispositivo (um arquivo com a lista do que montar) é aplicada ao contêiner | O contêiner **não recebia** as bibliotecas de 32 bits |

Isso importa porque **o jogo é um programa de 32 bits**. Um processo de 32 bits só consegue carregar bibliotecas de 32 bits. Com só as de 64, o `ffmpeg` (64 bits) usaria a placa normalmente, mas o jogo não.

Para a cadeia fechar, a **máquina** também precisa ter as bibliotecas de 32 bits do driver instaladas (o pacote `libnvidia-gl-<versão>:i386`): o Toolkit só monta o que existe. E é pelo mesmo motivo que o Compose usa `runtime: nvidia`, e não a outra forma de pedir uma placa (`gpus` ou uma reserva de dispositivo). O passo a passo está em [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md).

### OpenGL, GLX e EGL

Três siglas que aparecem juntas e são coisas diferentes:

| Sigla | O que é | Pergunta que responde |
|---|---|---|
| **OpenGL** | A API de desenho 3D: funções como "use esta textura", "desenhe estes triângulos". É uma especificação; quem a implementa é o driver da placa (ou uma biblioteca que desenha por software) | **Como** desenhar |
| **GLX** | A cola entre o OpenGL e o X11. É por ela que um programa diz "quero desenhar com OpenGL **nesta janela** do servidor X" | **Onde** desenhar, quando há um servidor X |
| **EGL** | Uma cola mais nova e independente de sistema de janelas. Consegue criar uma superfície de desenho **direto num dispositivo de vídeo**, sem servidor X e sem janela | **Onde** desenhar, com ou sem janela |

O Left 4 Dead 2 no Linux usa OpenGL com GLX: ele pede ao servidor X da variável `DISPLAY` uma janela e um contexto de desenho.

A imagem instala as partes genéricas dessas bibliotecas, de 64 e de 32 bits (`libgl1`, `libegl1`, `libglx-mesa0`, `libgl1-mesa-dri` e os pares `:i386`). Os pacotes `mesa` trazem o **Mesa**, a implementação aberta do OpenGL, que inclui o **llvmpipe**: um desenhista que faz tudo na CPU.

### Por que o Xvfb desenha por software

Quando o jogo pede GLX ao Xvfb, a pergunta de fundo é "qual placa está por trás desta tela?". A resposta honesta do Xvfb é "nenhuma": ele é um bloco de memória. O que há para oferecer é o llvmpipe do Mesa. O jogo aceita, e cada triângulo passa a ser calculado pela CPU.

Não adianta a placa estar **visível** no contêiner. O jogo não escolhe a placa; ele pergunta à tela, e a tela não a conhece.

### VirtualGL: desenhar na placa, mostrar no Xvfb

O **VirtualGL** se põe entre o jogo e as bibliotecas de OpenGL. O comando `vglrun programa` inicia o programa com a variável `LD_PRELOAD` apontando para as bibliotecas do VirtualGL. `LD_PRELOAD` é uma instrução ao carregador do Linux: "carregue esta biblioteca **antes** de todas as outras". Como ela define funções com os mesmos nomes das do GLX, o jogo passa a chamar as do VirtualGL sem saber.

```mermaid
sequenceDiagram
    autonumber
    participant J as hl2_linux (o jogo)
    participant V as VirtualGL (dentro do processo do jogo)
    participant E as EGL + driver NVIDIA
    participant P as Placa de vídeo
    participant X as Xvfb (tela :0)
    participant F as ffmpeg (x11grab)
    J->>V: glXCreateContext / glXMakeCurrent ("quero desenhar nesta janela")
    V->>E: cria um contexto EGL e uma superfície fora da tela, na placa
    loop a cada quadro
        J->>E: chamadas de desenho do OpenGL (passam direto)
        E->>P: a placa desenha
        J->>V: glXSwapBuffers ("quadro pronto")
        V->>P: lê os pixels do quadro pronto
        P-->>V: imagem do tamanho da janela (1920x1080 no padrão)
        V->>X: entrega a imagem à janela, como um desenho 2D comum
    end
    X-->>F: pixels da tela
```

O que cada lado enxerga:

- **O jogo** acha que desenhou numa janela do X com GLX. Não foi modificado.
- **O Xvfb** só recebe imagens prontas, que é o que ele sabe fazer.
- **A placa** fez o trabalho 3D, numa superfície que nunca aparece em monitor nenhum.

A variável `VGL_DISPLAY=egl`, definida no `ENV` da imagem, escolhe **como** o VirtualGL alcança a placa: pelo EGL, direto no dispositivo. A alternativa clássica do VirtualGL exige um segundo servidor X ligado à placa, o que num contêiner sem monitor seria mais uma peça para manter.

A imagem instala o VirtualGL **duas vezes**, o pacote de 64 bits e o de 32 (`virtualgl` e `virtualgl32`, versão 3.1.5). A biblioteca interposta é carregada **dentro** do processo, então precisa ter a arquitetura dele: 32 bits para o jogo.

No projeto, isso é o fim do [`deploy/docker/game.sh`](../../deploy/docker/game.sh):

```sh
set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"

if [ "$STREAM_GPU" = "1" ]; then
    set -- vglrun "$@"
fi

exec "$@" > "$log" 2>&1
```

O `set --` monta a linha de comando do jogo; com `STREAM_GPU=1` (o padrão da imagem), o `vglrun` entra **na frente** dela, e o jogo é iniciado por baixo dele. Com `0`, a mesma linha sem ele: o jogo desenha pelo llvmpipe. (Até 2026-12-24 a linha estava escrita duas vezes, uma com `vglrun` e uma sem. O comando que resulta é o mesmo; a forma nova chegou à máquina com o deploy da noite de 2026-12-24. A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. A primeira partida de verdade transmitida com ele foi a da live de 2026-12-25, que rodou com a imagem desse deploy.) O resto da linha está explicado em [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md#o-gamesh-linha-a-linha).

> ⚠️ **Atenção.** O quadro faz uma volta: é desenhado na placa, lido de volta para a memória, entregue ao Xvfb, lido pelo `ffmpeg` e enviado **de novo** à placa para ser comprimido. Não é o caminho mais curto possível, mas é o que permite usar peças comuns (um servidor X, o `x11grab`) sem modificar o jogo. Em 720p, a medição anotou o jogo a 60 quadros por segundo. Em 1080p, a primeira live de verdade (2026-12-25) saiu travada, com cerca de 17 imagens novas por segundo, mas a culpa não foi desta volta: pelo mesmo caminho, um programa de teste 3D chegou a 285 imagens por segundo. A causa foi a fila de desenho do próprio jogo ([Como medir](#como-medir)).

### Caso 2: a Steam não roda sob o VirtualGL

A primeira ideia foi rodar **tudo** por baixo do `vglrun`: a Steam e, por herança, o jogo aberto por ela. O resultado foi uma **tela preta depois do login**. O cliente novo da Steam (de 64 bits) morria com:

```
VirtualGL extensions not found on X display
```

O `LD_PRELOAD` do `vglrun` é herdado por todos os processos filhos, e a Steam inicia muitos, dentro de um contêiner próprio. Qual deles falha, e por quê, não foi investigado. A decisão foi separar:

| Programa | Usa a placa? | Como |
|---|---|---|
| Steam | **Não.** Desenha por software | `steam -silent`, sem `vglrun`, no `entrypoint.sh` |
| Jogo | **Sim** | `vglrun ... hl2.sh`, no `game.sh` |

A interface da Steam fica parada quase o tempo todo (ela só precisa estar aberta e com o login feito), então desenhá-la por software não pesa.

### Caso 5: aberto pela Steam, o jogo desenhava na CPU

Com a Steam fora do VirtualGL, pedir a ela que abrisse o jogo dava dois problemas. O jogo nascia como **filho da Steam**, portanto também sem VirtualGL: ninguém interceptava o GLX, e o desenho caía no llvmpipe. Foi aí que se mediram os 270% de CPU e 0% de placa. E a cada abertura aparecia uma janela "Processing Vulkan shaders" esperando um clique.

A solução dos dois foi o programa abrir o jogo **direto**, com o script `stream-game`, que aplica o `vglrun` só nele. Os detalhes estão em [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md#por-que-abrir-o-jogo-direto).

### NVENC × libx264: quem comprime o vídeo

Comprimir vídeo em H.264 é procurar, quadro a quadro, o que mudou em relação aos quadros vizinhos. É conta pesada. Há dois jeitos de fazê-la:

| | **libx264** | **NVENC** (`h264_nvenc`) |
|---|---|---|
| Onde roda | Na CPU | Num circuito da placa NVIDIA feito só para comprimir vídeo, separado da parte que desenha 3D |
| Custo | Vários núcleos de CPU a 720p e 60 quadros por segundo, e mais em 1080p | Quase nada de CPU |
| Precisa de | Nada | A placa visível no contêiner e a parte `video` do driver |
| No projeto | Usado no teste do contêiner (`tests/container`), que roda em qualquer máquina | Usado na imagem real |

Os dois produzem o mesmo formato (H.264); muda quem faz a conta. No `ffmpeg`, a troca é o nome do codificador: `-c:v libx264` ou `-c:v h264_nvenc`. Os outros argumentos estão em [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md).

O NVENC dentro do contêiner foi testado no Ubuntu Server 24.04 com uma GTX 1060 e o driver 580.

> ⚠️ **Atenção.** O driver das placas GeForce limita quantas sessões de NVENC podem existir ao mesmo tempo, e cada contêiner transmitindo usa uma. Duas transmissões simultâneas na mesma placa foram testadas em 2026-12-26: duas sessões de NVENC ao mesmo tempo, com a placa em 52 a 53 % de uso. A tabela oficial está nos links do fim da página.

### Como medir

Não confie em "parece liso". O `nvidia-smi`, que vem com o driver, mostra quem está usando a placa:

```bash
nvidia-smi                 # um retrato: uso, memória e a lista de processos
nvidia-smi dmon -s um      # uma linha por segundo
```

No `dmon`, as colunas que interessam: `sm` é o uso do processador gráfico (o desenho 3D), `enc` é o uso do codificador (o NVENC), `fb` é a memória de vídeo ocupada, em MiB.

O que foi medido no projeto, na GTX 1060 de 6 GB:

| Situação | CPU do jogo | Uso da placa | Memória de vídeo | Quadros por segundo do jogo |
|---|---|---|---|---|
| Jogo aberto pela Steam, sem VirtualGL (desenho por software) | ~270% | 0% | | |
| Jogo aberto direto, com `vglrun` | | ~13% a 34% | ~880 MiB | 60 |

As células vazias não foram anotadas. As duas linhas são de 1280x720.

Em 2026-12-24 a medição foi refeita para escolher a qualidade do vídeo, com o jogo e a captura juntos, por 30 s, na cena mais pesada que se conseguiu montar (horda e câmera girando):

| Situação | Processador (média, em % de um núcleo) | Uso da placa (média / máximo) | Quadros perdidos |
|---|---|---|---|
| 720p a 60, 6000 kbit/s, `preset p4` | 266% | 13% / 18% | Nenhum |
| 1080p a 60, 12000 kbit/s, `preset p6` | 305% | 25% / 28% | Nenhum |
| A configuração final: 1080p a 60, 12000 kbit/s, `p6`, antisserrilhado 4x, anisotrópico 16x, sem granulado | 298% | 26% / 30% | Nenhum |
| 1080p, jogo desenhando por software (`STREAM_GPU=0`) | Cerca de 760% (as oito *threads*) | 0% | Não medido |
| 1080p, jogo na placa (`STREAM_GPU=1`), parado | Cerca de 130% | Não anotado | Não medido |

Passar de 720p para 1080p dobrou o uso da placa, e a média ficou em cerca de um quarto dela. As tabelas completas, com os outros *presets* e a qualidade por taxa de bits, estão em [Como a qualidade foi escolhida](05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24).

**O uso da placa não diz quantas imagens novas chegam à tela.** Em 2026-12-25, a primeira live de verdade saiu **travada**, e nada do que está acima mostrava o motivo: a placa estava a 13 % de uso, o processador não estava no limite e a captura rodava a 60 quadros por segundo. "Quadros perdidos: nenhum" fala do `ffmpeg`: ele leu a tela 60 vezes por segundo. Se o jogo não trocou a imagem entre duas leituras, o `ffmpeg` grava a mesma imagem de novo, sem reclamar. Os "quadros distintos" das medições de 2026-12-24 também não mostravam: foram contados no arquivo já codificado, onde uma imagem repetida ainda sai um pouco diferente. Não se sabe se o jogo já desenhava assim naquele dia ([a nota das medições](05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)).

Por isso a medição foi feita **na tela**: grava-se uma região pequena dela, sem compressão, e conta-se quantas imagens são diferentes da anterior.

| Situação | Imagens novas por segundo | Uso da placa |
|---|---|---|
| O jogo como estava na live: `mat_queue_mode -1` (a escolha do próprio jogo), sob o VirtualGL | Cerca de 17, com a captura a 60 | Cerca de 18 % |
| O mesmo jogo, com `mat_queue_mode 0` digitado no console dele | De 53 a 59, e ficou aí | Cerca de 34 %, com a placa entre 60 e 61 °C |
| Depois da correção publicada: um jogo aberto à mão no contêiner, num mapa local, com `+mat_queue_mode 0` nos argumentos e a visão girando | 55 (552 imagens distintas de 600 em 10 s) | 24 %, com a placa a 56 °C |

O que os números dizem:

- **`mat_queue_mode`** escolhe como o jogo entrega os comandos de desenho. Com `-1`, o jogo decide sozinho, e aqui ele usava a **fila de desenho em várias *threads***. Com `0`, o desenho é feito numa *thread* só.
- **A causa** foi essa fila, sob o VirtualGL, dentro do contêiner. O que se mediu foi o efeito de trocar o valor; o mecanismo por trás não está explicado aqui.
- **Não foi a placa**: 13 % de uso durante a live. Com `0` o uso **subiu**, o que combina com uma placa que passou a ter mais imagens para desenhar.
- **Não foi o processador**: ele não estava no limite.
- **Não foi o VirtualGL sozinho**: um programa de teste 3D, por baixo dele, chegou a 285 imagens por segundo em 1080p.

A correção está no código desde 2026-12-25: `+mat_queue_mode 0` entrou nos argumentos de abertura do jogo (`Stream:Game:Arguments`, no `appsettings.json` da imagem), ao lado do argumento do granulado. A primeira tentativa foi um par em `GAME_VIDEO_SETTINGS`, para o `game.sh` escrever no arquivo de vídeo do jogo; um teste mostrou que o jogo ignora o valor ali, e o par saiu antes de qualquer publicação ([Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)). Antes de publicar, o argumento tinha sido conferido só numa cópia do jogo no Windows, e a medição de 53 a 59 era a da live, com o valor digitado no console; um argumento `+comando` é um comando de console executado na abertura, o mesmo caminho.

A correção foi **publicada** no mesmo dia: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). Aí veio a conferência que faltava, no contêiner Linux. Com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([O que foi testado](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a imagem ficou entre 53 e 60 imagens por segundo. Foi um jogador e alguns minutos, não uma partida inteira ([o teste](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). O defeito está em [Pontos de atenção](../06-pontos-de-atencao.md).

## Exemplo concreto

Um quadro do jogo, do triângulo ao segmento de vídeo, com quem trabalha em cada etapa:

| Etapa | Quem faz | Onde |
|---|---|---|
| 1. Calcular e desenhar a cena 3D | Driver NVIDIA de **32 bits**, chamado pelo jogo | Placa |
| 2. Ler o quadro pronto de volta | VirtualGL (32 bits, dentro do jogo) | Placa → memória |
| 3. Pôr a imagem na janela | VirtualGL → Xvfb | Memória |
| 4. Ler a tela | `ffmpeg`, entrada `x11grab` | Memória |
| 5. Comprimir em H.264 | `ffmpeg`, `h264_nvenc`, com a biblioteca de **64 bits** do driver | Memória → placa (NVENC) |
| 6. Gravar o segmento `.ts` | `ffmpeg` | Disco |

Repare nas etapas 1 e 5: a mesma placa, o mesmo contêiner, mas uma biblioteca de 32 bits de um lado e de 64 do outro. É por isso que o modo `legacy` era necessário: no outro modo, a etapa 5 funcionaria e a etapa 1 não.

## 🧪 Experimente

Na máquina de transmissão:

```bash
# 1. A placa está visível dentro do contêiner?
cd deploy
docker compose exec servidor-1 nvidia-smi

# 2. Quem desenha: sem e com o VirtualGL
docker compose exec servidor-1 glxinfo -B | grep "renderer string"
#   esperado: llvmpipe (o desenho por software do Mesa)
docker compose exec servidor-1 vglrun glxinfo -B | grep "renderer string"
#   esperado: o nome da placa NVIDIA

# 3. As bibliotecas de 32 bits do driver chegaram?
docker compose exec servidor-1 sh -c 'ls /usr/lib/i386-linux-gnu | grep -i nvidia'
#   lista vazia = o contêiner não recebeu as de 32 bits (veja o modo "legacy")

# 4. O ffmpeg tem o NVENC, e ele funciona?
docker compose exec servidor-1 sh -c 'ffmpeg -hide_banner -encoders | grep -E "h264_nvenc|libx264"'
docker compose exec servidor-1 ffmpeg -hide_banner -loglevel error -f lavfi -i testsrc2=size=1920x1080:rate=60 -t 5 -c:v h264_nvenc -f null -
#   sem nenhuma mensagem = cinco segundos de vídeo de teste comprimidos na placa

# 5. Durante uma partida, na máquina (fora do contêiner)
nvidia-smi dmon -s um
#   sm acima de zero = o jogo desenha na placa; enc acima de zero = o NVENC está comprimindo
```

O `glxinfo` vem do pacote `mesa-utils`, que a imagem instala. O passo 2 é o mais didático: é o mesmo programa, na mesma tela, e só o `vglrun` muda a resposta.

## E se...?

| Situação | O que acontece |
|---|---|
| **Compose sem `runtime: nvidia`** | O contêiner não tem `/dev/nvidia*` nem as bibliotecas do driver. O `vglrun` não acha a placa e o `h264_nvenc` não abre: sem jogo na placa e sem captura |
| **Toolkit fora do modo `legacy`** | Pelo que foi observado, o contêiner fica sem as bibliotecas de 32 bits do driver: o `ffmpeg` usa a placa, o jogo não |
| **Máquina sem `libnvidia-gl-<versão>:i386`** | Mesmo efeito: o Toolkit só monta o que a máquina tem |
| **`STREAM_GPU=0`** | O jogo abre sem `vglrun` e desenha por software. Com o jogo de verdade isso **não se sustenta**: em 2026-12-24 a linha tinha ficado no `.env` da máquina desde a preparação, o `hl2_linux` foi a cerca de 245% de processador (cerca de 120% com a placa), parou de responder ao console, e o programa repetia `The game is not on the server. Joining ... again.` a cada 47 s, mais ou menos. Sem a linha, a mesma execução ficou estável. `0` serve ao teste com substitutos, não ao modo real. A Steam não muda (ela nunca usa a placa). O codificador **não** muda sozinho: continua `h264_nvenc` no `appsettings.json`; para um contêiner sem placa é preciso trocar os argumentos para `libx264`, como faz o teste do contêiner |
| **O driver da máquina é atualizado** | As bibliotecas foram montadas na **criação** do contêiner. Depois de atualizar o driver, recrie os contêineres, para que recebam as da versão nova |
| **Rodar a Steam com `vglrun`** | O caso 2: tela preta depois do login |
| **Pedir à Steam para abrir o jogo** | O caso 5: desenho por software e uma janela esperando clique |
| **Dois jogos na mesma placa** | Um jogo ocupou cerca de 880 MiB dos 6 GB em 720p. Em 1080p a 60, um jogo e uma captura usaram cerca de um quarto da placa. Dois ao mesmo tempo **não foram testados**: há uma conta de transmissão só. O antisserrilhado ficou em 4x, e não em 8x, para deixar folga para o segundo jogo. Com `mat_queue_mode 0` o jogo desenha mais imagens e o uso foi a cerca de 34 % na live, e a 24 % na conferência do contêiner, num mapa local ([Como medir](#como-medir)) |
| **Subir os gráficos do jogo** | `GAME_VIDEO_SETTINGS`, no `ENV` da imagem, leva antisserrilhado e filtro anisotrópico ao arquivo de vídeo do jogo. É configuração da imagem, e não do site, porque depende da placa ([Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md#os-gráficos-do-jogo-game_video_settings)) |
| **A live sai travada, com a placa folgada e a captura a 60** | Foi o que a primeira live de verdade mostrou (2026-12-25): o jogo desenhava cerca de 17 imagens novas por segundo. Não era a placa, nem o processador, nem o VirtualGL sozinho: era a fila de desenho em várias *threads* do jogo (`mat_queue_mode -1`). Com `mat_queue_mode 0`, de 53 a 59. A correção (`+mat_queue_mode 0` nos argumentos do jogo) foi publicada em 2026-12-25 e conferida no contêiner: 55 imagens novas por segundo num mapa local, e de 53 a 60 num teste em produção com um jogador, por alguns minutos ([Como medir](#como-medir)) |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `Dockerfile`, `curl ... virtualgl*.deb` | Instala o VirtualGL 3.1.5 de 64 e de 32 bits | [`Dockerfile`](../../Dockerfile) |
| `Dockerfile`, pacotes `libgl1`, `libegl1`, `libglx-mesa0`... e `:i386` | As bibliotecas genéricas de OpenGL e o Mesa, nas duas arquiteturas | [`Dockerfile`](../../Dockerfile) |
| `Dockerfile`, `ENV` | `STREAM_GPU=1`, `VGL_DISPLAY=egl`, `NVIDIA_VISIBLE_DEVICES=all`, `NVIDIA_DRIVER_CAPABILITIES=all`, `GAME_VIDEO_SETTINGS="mat_antialias=4 mat_forceaniso=16"` | [`Dockerfile`](../../Dockerfile) |
| `docker-compose.yml` | `runtime: nvidia` | [`docker-compose.yml`](../../deploy/docker-compose.yml) |
| `game.sh` | `vglrun` na frente do jogo quando `STREAM_GPU=1` | [`game.sh`](../../deploy/docker/game.sh) |
| `entrypoint.sh` | `steam -silent`, **sem** `vglrun` | [`entrypoint.sh`](../../deploy/docker/entrypoint.sh) |
| `deploy/docker/appsettings.json` | `-c:v h264_nvenc -preset p6 ...`, com a taxa de bits vinda do site | [`appsettings.json`](../../deploy/docker/appsettings.json) |
| `tests/container` | `STREAM_GPU=0` e `libx264`: a mesma imagem sem placa | [`tests/container`](../../tests/container/docker-compose.yml) |
| A máquina | Driver 580, bibliotecas de 32 bits, Toolkit 1.20 em modo `legacy` | [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Driver × Toolkit** | O driver faz a placa funcionar na máquina. O Toolkit só leva o driver que já existe para dentro do contêiner |
| **Módulo do kernel × bibliotecas do driver** | O módulo é um só, no kernel da máquina. As bibliotecas são arquivos, e precisam chegar ao contêiner na mesma versão |
| **`runtime: nvidia` × `STREAM_GPU`** | O primeiro entrega a placa ao contêiner. O segundo decide se o **jogo** vai usá-la (pelo `vglrun`) |
| **OpenGL × GLX × EGL** | OpenGL é como desenhar. GLX e EGL são como conseguir um lugar para desenhar: o GLX numa janela do X, o EGL com ou sem janela |
| **Xvfb × VirtualGL** | O Xvfb é a tela. O VirtualGL desvia o desenho para a placa e devolve a imagem à tela |
| **VirtualGL × NVENC** | Usam a mesma placa para coisas diferentes: o VirtualGL para **desenhar** o jogo, o NVENC para **comprimir** o vídeo |
| **`h264_nvenc` × `libx264`** | O mesmo formato de saída (H.264). Um comprime na placa, o outro na CPU |
| **32 bits × 64 bits** | O jogo é de 32 bits; o `ffmpeg`, a Steam nova e o programa são de 64. Cada um só carrega bibliotecas da própria arquitetura |

## Veja também

- [Tela virtual, som e tela remota](02-tela-virtual-som-e-tela-remota.md): o Xvfb, a tela em que a imagem pronta é posta.
- [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md): por que o jogo é de 32 bits e como ele é aberto.
- [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md): os argumentos do `h264_nvenc`.
- [Preparar a máquina](../04-operacao/01-preparar-a-maquina.md): instalar o driver, as bibliotecas de 32 bits e o Toolkit.
- [O que foi testado](../05-testes/01-o-que-foi-testado.md): as medidas na máquina real.

📚 [NVIDIA Container Toolkit: instalação](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/install-guide.html) · [Toolkit: variáveis `NVIDIA_VISIBLE_DEVICES` e `NVIDIA_DRIVER_CAPABILITIES`](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/docker-specialized.html) · [Toolkit: CDI](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/cdi-support.html) · [VirtualGL: documentação](https://virtualgl.org/Documentation/Documentation) · [Mesa: llvmpipe](https://docs.mesa3d.org/drivers/llvmpipe.html) · [Khronos: EGL](https://www.khronos.org/egl) · [NVIDIA: tabela de suporte a codificação e decodificação](https://developer.nvidia.com/video-encode-and-decode-gpu-support-matrix-new) · [`nvidia-smi`](https://docs.nvidia.com/deploy/nvidia-smi/index.html)

## ✅ Autoavaliação

1. O módulo do driver NVIDIA está no kernel, e o contêiner usa o kernel da máquina. Por que, mesmo assim, um contêiner comum não consegue usar a placa?
   <details><summary>Resposta</summary>

   Faltam duas coisas que não vêm com o kernel: os arquivos de dispositivo `/dev/nvidia*` (o contêiner tem um `/dev` próprio) e as bibliotecas do driver, que precisam ser da mesma versão do módulo e ficam nos arquivos da máquina, não nos da imagem. O NVIDIA Container Toolkit monta as duas no contêiner quando ele é criado.
   </details>

2. A placa está visível no contêiner e, mesmo assim, o jogo aberto sem `vglrun` desenha na CPU. Por quê?
   <details><summary>Resposta</summary>

   O jogo não escolhe a placa: ele pede GLX ao servidor X da variável `DISPLAY`, que é o Xvfb. O Xvfb não tem placa por trás e oferece o desenho por software do Mesa (llvmpipe). Só com o VirtualGL interceptando o GLX o desenho vai para a placa.
   </details>

3. Descreva em três passos o que o VirtualGL faz com cada quadro.
   <details><summary>Resposta</summary>

   (1) Deixa o jogo desenhar numa superfície fora da tela, na placa, alcançada por EGL. (2) Quando o jogo avisa que o quadro está pronto, lê os pixels de volta da placa. (3) Entrega essa imagem à janela do jogo no Xvfb, como um desenho 2D comum, de onde o `ffmpeg` a captura.
   </details>

4. Por que o Toolkit precisou do modo `legacy`, e quem seria prejudicado sem ele: o jogo ou o `ffmpeg`?
   <details><summary>Resposta</summary>

   No modo padrão (CDI), o contêiner não recebia as bibliotecas de 32 bits do driver. O prejudicado é o jogo, que é um programa de 32 bits. O `ffmpeg` é de 64 bits e usaria a placa normalmente.
   </details>

5. Por que a Steam roda sem VirtualGL, e que consequência isso teve para a forma de abrir o jogo?
   <details><summary>Resposta</summary>

   Porque o cliente novo da Steam morria sob o `vglrun` (tela preta depois do login). Como consequência, um jogo aberto pela Steam nascia filho dela, também sem VirtualGL, e desenhava por software. Por isso o programa abre o jogo direto, com o `stream-game`, que põe o `vglrun` só no jogo.
   </details>

6. Você olha o `nvidia-smi dmon -s um` durante uma partida e vê `sm` em 0 e `enc` acima de zero. O que está funcionando e o que não está?
   <details><summary>Resposta</summary>

   O NVENC está comprimindo o vídeo na placa (`enc`), mas o jogo não está desenhando nela (`sm` em 0): ele está no desenho por software. Vale conferir `STREAM_GPU`, as bibliotecas de 32 bits no contêiner e o `game.log`.
   </details>

7. A captura roda a 60 quadros por segundo, sem perder nenhum, e a placa está a 13 % de uso. Dá para concluir que a live está lisa? Como se mede?
   <details><summary>Resposta</summary>

   Não. A captura a 60 só diz que o `ffmpeg` leu a tela 60 vezes por segundo; se o jogo não trocou a imagem, ele grava a mesma de novo. Mede-se na tela: grava-se uma região pequena, sem compressão, e conta-se quantas imagens diferem da anterior. Na primeira live de verdade eram cerca de 17 por segundo, por causa da fila de desenho em várias *threads* do jogo (`mat_queue_mode -1`) sob o VirtualGL; com `mat_queue_mode 0`, de 53 a 59. Com a correção publicada, a mesma conta no contêiner deu 55.
   </details>
