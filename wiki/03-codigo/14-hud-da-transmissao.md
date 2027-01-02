# A HUD da transmissão

[← Addons e fontes](13-addons-e-fontes.md) · [Início](../README.md) · Próximo: [Preparar a máquina →](../04-operacao/01-preparar-a-maquina.md)

Arquivos: [`Hud/`](../../src/L4D2MatchStream/Hud/) · [`Settings/HudSettings.cs`](../../src/L4D2MatchStream/Settings/HudSettings.cs) · [`AppConsts.Hud.cs`](../../src/L4D2MatchStream/AppConsts.Hud.cs) · [`Capture/CaptureEncoder.cs`](../../src/L4D2MatchStream/Capture/CaptureEncoder.cs) · [`l4d2_stream_hud.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_hud.sp) · [`Hud/HudImageTests.cs`](../../tests/L4D2MatchStream.Tests/Hud/HudImageTests.cs)

> Conferida contra o código em 2027-01-02.

> **Em uma frase:** um plugin do servidor de jogo escreve o estado da partida no console da conta de transmissão, o programa lê esse texto no arquivo do console e desenha, em C#, duas faixas que o `ffmpeg` põe sobre o vídeo. Não há addon, e quem joga não vê nem baixa nada.

![A HUD, com nomes e números inventados, sobre uma imagem do jogo de verdade](../imagens/hud/00-game.jpg)

## O que ela mostra

O desenho segue a [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), o addon que as transmissões usavam antes, e acrescenta o que só o painel do `spechud` mostrava. A parte do meio, entre os dois times, é um arranjo nosso, em três blocos. Tudo em inglês, porque quem assiste vem de vários países. O chat continua visível: o canto dele fica livre.

| Onde | O que |
|---|---|
| Alto, à esquerda | Os quatro sobreviventes, um embaixo do outro: personagem, nome, quantas vezes caiu, vida, armas e itens |
| Alto, primeiro bloco do meio | Os pontos de distância sobre o máximo do mapa e, embaixo, a barra do caminho, com o Tank e a Witch. A barra só avança: ela guarda o ponto mais longe da rodada |
| Alto, no centro | O mapa e o tempo, os pontos dos dois times lado a lado e, no segundo tempo, quanto falta para os sobreviventes passarem o outro time (ou de quanto já passaram) |
| Alto, terceiro bloco do meio | O bônus sobre o máximo do mapa e o Tank por escrito: quem será o próximo ou, com ele vivo, em que controle está |
| Alto, à direita | Os quatro infectados: a classe pela imagem, nome, dano na rodada, vida, fantasma, a recarga da habilidade ou o tempo para renascer |
| Embaixo, no meio | O jogador que a câmera mostra: a foto à esquerda e, ao lado, numa linha, o nome e todos os itens do sobrevivente, ou o dano e o estado do infectado; na outra, a vida e a conexão em milissegundos |
| Embaixo, à esquerda | A marca (`Stream:Hud:Brand`) |
| Embaixo, à direita | Quem assiste, com a quantidade entre parênteses e os nomes na ordem da fila, com o mesmo número do `!fila`. Cabem 8 nomes; com mais gente, o último lugar diz quantos faltam. Quem não está na fila, como um titular que foi para os espectadores, vem no fim, sem número. Sem ninguém assistindo, o painel some. A conta de transmissão não conta |

O Tank é uma linha como as outras, com o controle escrito e uma segunda barra, mais fina. O Tank de um bot não tem controle, e com o time cheio vira a quinta linha. A recarga da habilidade de um infectado é a mesma barra fina, em azul: começa cheia, vai diminuindo e some quando ele pode usar a habilidade de novo. As listas continuam no *ready-up* e na pausa. O painel de baixo segue as mesmas cores das linhas (vermelho para quem caiu, preto e branco na última vida) e some quando a câmera não está em ninguém vivo. As imagens são sempre as dos **personagens e das classes**, nunca a foto de um jogador.

O **dano** é a vida que o infectado tirou dos sobreviventes desde o começo da rodada, pelo `dmg_health` do evento `player_hurt`. O golpe que derruba não entra, como no `l4d2_playstats`.

### Exemplos

As imagens abaixo saem dos testes unitários, com nomes inventados.

| Situação | Imagem |
|---|---|
| Partida normal | ![Partida normal](../imagens/hud/01-normal.png) |
| O time dos sobreviventes já passou o outro | ![Na frente](../imagens/hud/03-ahead.png) |
| Tank vivo, no segundo controle | ![Tank](../imagens/hud/04-tank.png) |
| Última vida: a linha fica preta e branca, como a tela do jogador | ![Última vida](../imagens/hud/05-last-life.png) |
| Caído ou pendurado: a linha fica vermelha | ![Caído](../imagens/hud/06-down.png) |
| Final da campanha, com o Tank de um bot | ![Final](../imagens/hud/07-finale.png) |
| Antes de a rodada começar | ![Ready-up](../imagens/hud/08-ready-up.png) |
| Nomes longos e de outros alfabetos: o nome é cortado com reticências | ![Nomes longos](../imagens/hud/11-long-names.png) |
| A câmera num sobrevivente caído | ![Câmera num caído](../imagens/hud/16-watched-down.png) |
| A câmera no Tank | ![Câmera no Tank](../imagens/hud/17-watched-tank.png) |
| A câmera num infectado | ![Câmera num infectado](../imagens/hud/20-watched-infected.png) |
| Sete espectadores, dois deles fora da fila | ![Espectadores](../imagens/hud/30-spectators.png) |
| Mais espectadores do que cabem | ![Muitos espectadores](../imagens/hud/31-many-spectators.png) |

## O caminho dos dados

```mermaid
flowchart LR
    P["l4d2_stream_hud<br/>servidor de jogo"] -- "PrintToConsole, 2 vezes por segundo" --> J["Left 4 Dead 2<br/>conta de transmissão"]
    J -- "-condebug" --> L["console.log"]
    L --> R["GameLog + HudReader"]
    R --> D["HudPainter<br/>SkiaSharp"]
    D -- "/dev/shm/hud.raw" --> F["ffmpeg"]
    J -- "tela" --> F
    F --> V["segmentos do vídeo"]
```

1. **O plugin** escreve, a cada 0,5 s e só para a conta de transmissão, um conjunto de linhas que começam com `L4D2HUD:`. Nenhum outro jogador recebe. Um conjunto em cada dez, a cada 5 s, tem todas as linhas (`start`); os outros, só as que mudaram (`changes`). Quando alguém entra ou sai de um time, o conjunto seguinte também é inteiro. Os espectadores só vão nos inteiros.
2. **O jogo**, aberto com `-condebug`, grava o console em `left4dead2/console.log`. O `stream-game` apaga o arquivo antes de abrir o jogo.
3. **O programa** lê só o que chegou de novo, dez vezes por segundo, o mesmo ritmo do `ffmpeg`, e só aceita um conjunto que chegou completo, da primeira linha ao `end`. As linhas que não vieram continuam como estavam ([como nada se perde](#como-nada-se-perde)).
4. **Os tempos** (renascer e recarga) são contados pelo programa (`HudClock`): a primeira leitura diz quando cada um acaba, e as seguintes só corrigem uma diferença de mais de 1 s. Numa pausa, ele não conta.
5. **O desenho** só é refeito quando algo mudou. A imagem tem as duas faixas, uma embaixo da outra, e a troca do arquivo é atômica: o `ffmpeg` nunca encontra meia imagem.
6. **O `ffmpeg`** relê a imagem 10 vezes por segundo e a põe sobre o vídeo, depois do ajuste de brilho do jogo.

```text
L4D2HUD:start|set=0|at=812500
L4D2HUD:match|phase=live|half=2|chapter=3|chapters=5|survivors=1842|infected=2105|distance=152|fulldistance=400|bonus=742|fullbonus=905|progress=38|tank=flow|tankat=57|witchat=24|tankcontrol=0|watching=3
L4D2HUD:next|name=Kaiju
L4D2HUD:survivor|id=2|character=coach|state=up|health=92|buffer=0|falls=0|lastlife=0|primary=shotgun_chrome|secondary=pistol|dual=1|throwable=|kit=|pills=pain_pills|ping=18|name=Falcão
L4D2HUD:infected|id=6|class=3|state=up|health=250|fullhealth=250|waitms=0|rechargems=0|fullrechargems=0|control=-1|damage=118|ping=31|bot=0|name=Kaiju
L4D2HUD:spectators|count=2
L4D2HUD:spectator|place=1|name=Jota
L4D2HUD:spectator|place=0|name=Lua
L4D2HUD:end|lines=7
L4D2HUD:changes|set=1|at=813000
L4D2HUD:survivor|id=2|character=coach|state=up|health=85|buffer=0|falls=0|lastlife=0|primary=shotgun_chrome|secondary=pistol|dual=1|throwable=|kit=|pills=pain_pills|ping=18|name=Falcão
L4D2HUD:end|lines=1
```

### Como nada se perde

| Campo | Para que serve |
|---|---|
| `set` | O número do conjunto, de 0 (o inteiro) a 9. Se um faltar, o programa ignora as mudanças até o próximo inteiro, no máximo 5 s depois, e mantém na tela o que já sabia |
| `lines` | Quantas linhas o conjunto tem. Se o programa leu outro número, o conjunto é descartado do mesmo jeito |
| `at` | O relógio do jogo, em milissegundos. Um tempo de renascer ou de recarga não é mandado de novo só porque diminuiu: o programa desconta o que passou desde a linha |

O `ping` muda a cada conjunto, e sozinho não faz a linha ser mandada: ele vai junto com a próxima mudança, ou no conjunto inteiro.

O nome vem sempre por último: assim um `|` dentro de um nome não estraga os outros campos.

Quem escrevesse o marcador no chat, ou no próprio nome, poderia se passar pelo plugin na tela da transmissão: o jogo escreve no console o nome de quem fala, no começo da linha, antes da mensagem. Por isso o plugin recusa as mensagens de chat com o marcador e, desde a `1.3.1`, toda mensagem de quem tem o marcador **no nome**; a mensagem some em silêncio, sem aviso no chat. O programa tem mais duas defesas. Uma linha com um espaço antes do `|name=` é descartada: o plugin não escreve nenhum ali, e o jogo sempre põe um depois do nome de quem fala. E o próximo Tank só é mostrado quando é o nome de um dos infectados do mesmo conjunto: a linha `next|name=` é a única curta o bastante para caber inteira num nome. O que continua possível é uma linha `next` forjada com o nome de um infectado de verdade. As duas defesas do programa têm teste unitário, em `HudReaderTests`; a do plugin não tem, e a `1.3.1` ainda não foi vista numa transmissão.

Um campo novo que falta vale zero: o programa lê também o plugin `1.0.0`, sem dano nem pontos de distância, e o programa antigo ignora os campos que não conhece. A `1.3.0` manda os tempos em milissegundos: `waitms`, `rechargems` e `fullrechargems`, a recarga inteira. Até a `1.3.1`, o plugin também mandava o `wait`, em segundos, e `ability=0`, para os programas antigos. A `1.3.1` não muda as linhas: além de recusar o chat de quem tem o marcador no nome, ela esquece na troca de rodada que o Tank da rodada já saiu (antes, só quando a rodada seguinte começava de verdade), para o próximo Tank voltar a aparecer no *ready-up* do segundo tempo depois de o Tank do primeiro ter sido morto.

> ⚠️ **Atenção: a `1.4.0` do plugin precisa do programa de 2027-01-02 ou mais novo.** Um programa anterior não entende os conjuntos dela, e o vídeo fica só com a marca. Atualize primeiro o programa: ele lê também os plugins antigos, que mandam tudo sempre.

A ordem da fila vem do `l4d2_shared_queue` `1.4.0`, pela native `L4D2Queue_GetPlayers`. Sem ele, com um mais antigo ou num jogo de campeonato, em que a fila fica desligada, a lista aparece sem números.

> ⚠️ **Atenção: esses dados não podem ir para uma página pública.** Fantasmas, vida e próximo Tank em tempo real são vantagem para quem joga. Eles só saem do servidor para a conta de transmissão e só aparecem no vídeo, que tem o atraso de um minuto ou mais.

## Quando algo falha

A regra é que a HUD nunca pode derrubar a transmissão.

| O que acontece | O que o vídeo mostra |
|---|---|
| O servidor não tem o plugin, ou o mapa está carregando | Depois de 5 s sem dados, só a marca |
| O desenho falha no meio da partida | A última imagem, e uma linha no log |
| O desenho falha logo no começo | A transmissão sem HUD. É também o caso de uma máquina em que a fonte ou as imagens não carregam: elas só são carregadas no primeiro desenho |
| O `ffmpeg` não grava nada com a HUD | A captura seguinte vai sem ela, até o contêiner ser reiniciado |
| `Stream:Hud:Enabled` em `false` | O vídeo de antes, com `VideoArguments` no lugar de `HudVideoArguments` |

## As configurações

A imagem já traz tudo, menos a marca, que é de cada servidor: `Stream__Hud__Brand=...` no `servidor-N.settings.env`.

| Configuração | O que é |
|---|---|
| `Stream:Hud:Enabled` | Liga a HUD |
| `Stream:Hud:GameLog` | O `console.log` do jogo |
| `Stream:Hud:Image` | O arquivo da imagem, na memória da máquina |
| `Stream:Hud:Brand` | O texto ao lado de "L4D2", embaixo à esquerda; vazio, a marca não aparece |
| `Stream:Capture:HudInputArguments`, `HudVideoArguments` | A imagem como mais uma entrada do `ffmpeg`, e os filtros que a põem sobre o jogo. `{hudTopHeight}` é a altura da faixa do alto: o resto da imagem é a de baixo |

No servidor de jogo, `stream_hud_enabled 0` para o plugin sem descarregá-lo. O `spechud` do ZoneMod, desde a 3.12.0, não desenha o painel dele para a conta quando o `l4d2_stream_hud` está carregado.

## As letras e as imagens

A fonte é a Roboto Condensed, dentro do programa, num arquivo só com todos os pesos; a HUD usa um, o 500. O que ela não tem (chinês, russo, árabe) é desenhado com as fontes Noto, instaladas na imagem; um caractere que nenhuma tem é deixado de fora. As imagens dos personagens, das classes e das armas são do próprio jogo. A fonte e as imagens são carregadas no **primeiro desenho**, e não quando o programa sobe: com a HUD desligada elas nunca são carregadas, e uma falha ao carregá-las acontece onde a transmissão segue sem a HUD, em vez de impedir o programa de subir (teste `Loads_the_fonts_only_for_the_first_drawing`; o caso da máquina que não as carrega não foi visto num contêiner). Os autores estão nos **Créditos** do [`README.pt.md`](../../README.pt.md#créditos).

## Ver a HUD sem transmitir nada

```bash
dotnet test --filter "FullyQualifiedName~Tests.Hud"
```

Os testes gravam uma imagem de cada situação em `artifacts/hud`, uma pasta fora do git. Eles conferem que todas as linhas da cena foram lidas e que saiu delas um desenho (a imagem tem de ser diferente da que só tem a marca, e igual a ela apenas na cena sem partida), não se ficou bonita: **isso se confere olhando**. Ao mudar o desenho, rode os testes, olhe as imagens e copie para `wiki/imagens/hud` as que aparecem nesta página.

## O que custa

Medido em 2026-12-30, na máquina de transmissão, em 1920x1080 a 60 quadros por segundo:

| O que | Com a HUD |
|---|---|
| `ffmpeg`, em 30 s de captura | 47 a 49 s de processador; sem a HUD, 50 s. A diferença é ruído |
| O programa, com o desenho | 5% a 9% de um núcleo |
| Os quadros do vídeo | 60 por segundo |
| O servidor de jogo, com uma conta, 8 bots e 12 s por medida | 24% e 25% de um núcleo com o plugin; 27% e 24% sem ele. A diferença é ruído |

## Por que foi feito assim

| Decisão | Por quê |
|---|---|
| Sobre o vídeo, e não um addon | Um addon só mostra o que o cliente do jogo sabe, depende de o jogo desenhar o placar e muda com a resolução. Sobre o vídeo, o desenho é nosso |
| Pelo console da conta, e não por uma porta ou por HTTP | Nenhuma porta nova, nenhum segredo novo, e o dado chega junto com a imagem que o `ffmpeg` captura |
| Pelo arquivo, e não pela porta `27999` | Aquela porta é dos comandos; ler o jogo inteiro por ela atrapalharia as respostas |
| O desenho de um addon conhecido | Quem assiste já sabe onde olhar. Outros layouts foram desenhados e recusados em 2026-12-30 |
| O meio em três blocos, diferente do addon | Pedido de 2026-12-30: no addon os pontos dos infectados eram bem maiores que os dos sobreviventes, e o resto se espalhava em quatro linhas. Agora os dois placares têm o mesmo tamanho, e cada bloco responde uma pergunta. Foi escolhido entre três desenhos |
| Uma barra só, a do caminho | Pedido de 2026-12-30: a distância e o bônus tinham uma barra cada, e a do Tank repetia a da distância. As duas primeiras, juntas, pareciam invertidas, porque uma só sobe e a outra só desce. O bônus ficou só no número |
| A barra do caminho não recua (`HudReader`) | Pedido de 2026-12-30. O plugin manda onde está o sobrevivente da frente, e ele volta para lutar; o programa guarda o ponto mais longe até a rodada ou o mapa mudar. O número e a barra podem não bater: os pontos somam os quatro sobreviventes, e a barra segue quem foi mais longe. Se a transmissão começa no meio da rodada, a barra parte de onde eles estão |
| Duas faixas, e não a tela toda | O `ffmpeg` mistura só o que tem desenho |
| A faixa do alto a 85% (`HudTopZoom`) | No tamanho do desenho original ela cobria demais o jogo |
| Só as linhas que mudaram, com um conjunto inteiro a cada 5 s | Pedido de 2027-01-02, para reduzir os dados. Nomes e personagens eram só uns 10% do volume: o que pesava era repetir linhas iguais. Nas linhas de partidas de verdade (13 mil conjuntos), o cálculo caiu de 3,2 para 0,8 KB por segundo. Mandar só os campos que mudaram economizaria menos de 0,1 KB a mais e deixaria as linhas mais difíceis de ler |
| O jogador da câmera embaixo, e não destacado na lista | Pedido de 2026-12-30, como no Counter-Strike: a lista fica mais estreita sem a conexão. O primeiro painel tinha a foto grande no meio e as armas em duas linhas, e ocupava 150 px de altura; o de hoje, escolhido no mesmo dia entre três, tem 84. Ele começa em 980 de 1080, abaixo do chat do jogo, que termina em 889 (`hudlayout.res`: `ypos` 275 mais `tall` 120, de 480) |
| A fila de infectados do jogo desligada (`hud_zombieteam 0`, nos `ConnectedCommands`) | O jogo mostra a quem assiste uma fila com o nome e a vida dos infectados, no mesmo lugar do painel de baixo e da marca. Ela repete a lista do alto. É uma opção do cliente do jogo: só vale para a conta de transmissão. Com `Stream__Hud__Enabled=false`, tire o comando da lista para a fila voltar |
| A recarga da habilidade numa barra, sem número | Pedido de 2026-12-30, no lugar de "ABILITY 13": quanto falta se vê sem ler. É a barra do controle do Tank, com outra cor, e as duas nunca aparecem juntas |
| Os tempos contados no programa | Pedido de 2026-12-30: o número de renascer dava pulos. As leituras chegavam a cada 0,5 s certos, mas o desenho tinha outro ritmo, e no vídeo cada segundo durava de 0,8 a 1,1 s. O controle do Tank fica de fora: ele não cai com o tempo, e sim conforme o que o jogador faz |
| A cor da vida sem a vida temporária | É a regra do jogo, lida no `client.so`: verde a partir de 40, amarela de 25 a 39 e vermelha abaixo de 25, só pela vida que não some. A dos comprimidos e da adrenalina aumenta o número e a barra, na mesma cor. O contorno dos personagens no jogo é diferente: ele soma a temporária (`cl_glow_survivor_health_include_buffer 1`) |
| A vida escrita dentro da barra | Sobra lugar para o nome e as armas, e a barra já diz o que importa quando o número não se lê, como num celular em pé |

## ✅ Autoavaliação

1. Quem recebe as linhas `L4D2HUD:`?
   <details><summary>Resposta</summary>Só a conta de transmissão do servidor, confirmada pelo <code>l4d2_broadcast_accounts</code>. Nenhum jogador as vê.</details>
2. O plugin parou no meio da partida. O que quem assiste vê?
   <details><summary>Resposta</summary>Por 5 segundos, os últimos números; depois, só a marca. O jogo continua no vídeo.</details>
3. Por que a imagem é gravada com outro nome e depois trocada?
   <details><summary>Resposta</summary>Porque o <code>ffmpeg</code> relê o arquivo 10 vezes por segundo. Com a troca atômica ele encontra sempre uma imagem inteira.</details>
4. Os testes passaram. A HUD está bonita?
   <details><summary>Resposta</summary>Eles não dizem. Provam que cada cena foi lida inteira e que saiu dela um desenho, diferente da imagem só com a marca; quem julga é quem olha a pasta <code>artifacts/hud</code>.</details>
