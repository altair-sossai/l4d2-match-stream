# Plugin da câmera: `l4d2_stream_camera`

[← Imagem e scripts](08-imagem-e-scripts.md) · [Início](../README.md) · Próximo: [Plugin da conta de transmissão e imunidade →](10-plugin-broadcast-accounts-e-imunidade.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** um plugin SourceMod que roda **no servidor de jogo**, mantém a conta de transmissão nos espectadores e, uma vez por segundo, decide qual jogador ela mostra: o Tank quando ele nasce, quem está na ação quando algo acontece, ou um revezamento com tempo mínimo e máximo quando nada acontece. Em terceira pessoa, a cada frame do servidor, ele mantém a câmera atrás do jogador. Ninguém no servidor escolhe quem ela mostra.

O contêiner abre o jogo e grava a tela. Mas **o que** aparece na tela não é decidido lá: um espectador de Left 4 Dead 2 vê o jogador que o servidor disser. Quem diz é este plugin, versão `1.6.0`. Até 2026-12-30 era o único que morava neste repositório; desde então divide a pasta `plugins/` com o `l4d2_stream_hud`, que escreve o estado da partida para a HUD do vídeo ([A HUD da transmissão](14-hud-da-transmissao.md)).

> ⚠️ **Estado em 2026-12-27.** Esta página descreve a versão `1.6.0`, desse dia: ela mostra um infectado **sempre em terceira pessoa**, e foi testada só num servidor local com bots, pelo registro das decisões, sem a imagem ([o registro](../05-testes/01-o-que-foi-testado.md#os-infectados-em-terceira-pessoa-2026-12-27)). A `1.5.2`, da noite de 2026-12-25, muda **quando** a conta é registrada como caster, e está em [Caster e reconexão](#caster-e-reconexão). A `1.5.0` juntou as duas novidades desse dia: o que a `1.4.0` trouxe, com teste em servidor local, e o diretor da câmera, testado num servidor local só com bots, sem a imagem. A `1.4.0` chegou à `main` em 2026-12-25 (pull request #8) e aos servidores de jogo na tarde desse dia, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a câmera foi vista em primeira e em terceira pessoa, atrás do jogador, e o painel do ready-up ficou escondido. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank, as escolhas do diretor e a hipótese das partes do mapa faltando em terceira pessoa continuam **por ver numa partida de verdade** ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste em produção, das 15:22 às 15:36, com a `1.5.0` no servidor de jogo, a câmera em terceira pessoa ficou atrás do jogador, o painel do ready-up ficou escondido, e o diretor foi visto num caso: a câmera foi para o jogador que atirava, em primeira pessoa ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). A `1.5.1`, do mesmo dia, corrige três pontos achados numa revisão de código e só foi testada num servidor local. O que é só da `1.4.0`, da `1.5.0` ou da `1.5.1` está marcado ao longo da página.

A versão `1.2.0`, de 2026-12-24, deu foco ao Tank: a câmera vai para ele, em terceira pessoa, quando ele nasce, e volta a ele com mais frequência enquanto está vivo. Está em [O Tank em foco](#o-tank-em-foco-livingtank-linhas-539-a-548).

A versão `1.3.0`, do mesmo dia, **removeu o comando de chat `!cam`**, com que um jogador do servidor pedia quem a transmissão mostrava (a `1.1.0` tinha corrigido duas falhas de segurança nele), e, junto, as três ConVars e as frases de chat dele. O motivo: o dono do projeto nunca quis que os jogadores do servidor de jogo conduzissem a câmera da transmissão. A ideia original era quem **assiste**, pelo site, escolher a câmera de um jogador; isso não foi construído e não está sendo feito por enquanto. Hoje não há como pedir um jogador. A `1.3.0` foi experimentada no mesmo dia num servidor local, com bots (ver [o que foi testado](../05-testes/01-o-que-foi-testado.md)). Em 2026-12-25 ela foi vista numa partida de verdade, na primeira live em produção: a câmera acompanhou o jogador para o lado dos infectados na segunda metade, e o Tank ganhou o foco em terceira pessoa.

Essa mesma live mostrou dois defeitos da câmera, e a versão `1.4.0`, de 2026-12-25, corrige os dois:

| O que a live mostrou | Por quê | O que a `1.4.0` faz | Onde está |
|---|---|---|---|
| Em terceira pessoa, a câmera olhava para o chão e não acompanhava o jogador | Em terceira pessoa o jogo desenha a câmera para onde **o próprio espectador** olha, e ninguém mexe o mouse da conta de transmissão | A cada frame do servidor, vira a visão da conta para trás do jogador mostrado, com uma inclinação fixa para baixo (ConVar nova `stream_camera_third_person_pitch`) | [A câmera atrás do jogador](#a-câmera-atrás-do-jogador-ongameframe-e-staybehind-linhas-201-a-211-e-285-a-327) |
| O painel do ready-up do modo de partida cobria a esquerda da imagem | O painel é mostrado a todo espectador enquanto os jogadores se preparam | Enquanto o ready-up está ligado, pede ao plugin do ready-up que esconda o painel da conta (ConVar nova `stream_camera_hide_ready_panel`) | [O painel do ready-up](#o-painel-do-ready-up) |

A `1.4.0` foi experimentada em 2026-12-25 num servidor local com bots, com um jogador de verdade no lugar da conta de transmissão, no jogo puro e em ZoneMod: a câmera ficou atrás do jogador, na inclinação configurada, e o painel do ready-up apareceu com a ConVar em `0` e sumiu com ela em `1`. Os outros defeitos dessa live, que não são do plugin, estão em [Pontos de atenção](../06-pontos-de-atencao.md).

A versão `1.5.0`, de 2026-12-25, deu à câmera um **diretor**: o plugin passou a ouvir o que acontece na partida (um infectado que toma um corpo ou ataca, um sobrevivente agarrado ou caído, uma horda, a Witch, o Tank vivo) e leva a câmera para lá, em vez de trocar só por relógio e por sorteio. A câmera continua sendo sempre a de um jogador: a câmera livre ficou de fora. Está em [A ação: o interesse de cada jogador](#a-ação-o-interesse-de-cada-jogador). A `1.5.0` foi experimentada num servidor local só com bots e sem o jogo aberto: as decisões da câmera foram conferidas num registro, e **a imagem dos cortes não foi vista** ([O diretor da câmera](../05-testes/01-o-que-foi-testado.md#o-diretor-da-câmera-2026-12-25)).

A versão `1.5.1`, do mesmo dia, veio de uma **revisão de código** da `1.5.0`. Ela corrige três pontos:

| O que a revisão achou | O que a `1.5.1` faz | Onde está |
|---|---|---|
| O giro que o plugin guarda para a câmera em terceira pessoa somava cada volta que o jogador mostrado dava, e nunca voltava. Nada de errado se via na imagem, mas dois laços rodavam uma vez a mais por volta acumulada, a cada frame | Mantém o giro guardado dentro de meia volta (de -180 a 180) | [A câmera atrás do jogador](#a-câmera-atrás-do-jogador-ongameframe-e-staybehind-linhas-201-a-211-e-285-a-327) |
| O interesse de quem "acabou de tomar um corpo" (60 pontos) ia também para um fantasma movido para os sobreviventes, numa troca de lados ou por um admin: a câmera cortava para um sobrevivente parado na sala segura | Só dá esse interesse a quem está no time dos infectados | [O timer diretor](#o-timer-diretor-linhas-329-a-384) |
| Um plugin de ready-up mais antigo registra o mesmo nome de biblioteca **sem** a função que esconde o painel. Com ele, a chamada falhava a cada segundo durante o ready-up, o que também impedia a câmera de trocar de jogador | Só chama a função quando o plugin de ready-up a tem | [O painel do ready-up](#o-painel-do-ready-up) |

A `1.5.1` foi testada em 2026-12-25 num servidor local; os três testes estão em [As revisões de código da tarde](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções). **Em produção ela não foi vista**: o segundo teste de produção desse dia rodou com a `1.5.0` no servidor de jogo.

A versão `1.5.2`, da noite de 2026-12-25 (pull request #19), é a correção de raiz de um defeito de produção: a transmissão de uma partida nova saía preta, ou o jogo ficava parado na tela de carregamento. O plugin registrava a conta como caster, e com isso a mandava entrar de novo, assim que o servidor a tinha "no jogo", o que para o servidor já é verdade **enquanto o jogo dela ainda carrega o mapa**. A `1.5.2` espera 10 segundos depois de o jogo da conta dizer que está ativo. Foi vista em produção nessa noite, em duas partidas novas seguidas. Está em [A espera antes do registro](#a-espera-antes-do-registro-152).

A versão `1.6.0`, de 2026-12-27, muda **como um infectado é mostrado**: sempre em terceira pessoa, no revezamento e nos cortes para a ação. Até a `1.5.2`, o infectado que tomava um corpo ou atacava aparecia em primeira pessoa, e no revezamento o modo dele era sorteado como o de qualquer jogador. Nas lives, um ataque visto pelos olhos do infectado mostrava pouco mais que os braços dele; a investida do Charger foi o caso que motivou a mudança. Por trás do infectado aparecem ele e quem ele ataca. A chance de `stream_camera_third_person_chance` passou a valer só para os sobreviventes. Está em [`Direct` e `Show`](#direct-e-show-linhas-386-a-437). Foi testada num servidor local só com bots, ao lado da `1.5.2`, pelo registro das decisões: **a imagem não foi vista** ([o registro](../05-testes/01-o-que-foi-testado.md#os-infectados-em-terceira-pessoa-2026-12-27)).

| Arquivo | O que é |
|---|---|
| [`plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) | O código (616 linhas) |
| `plugins/left4dead2/addons/sourcemod/plugins/l4d2_stream_camera.smx` | O plugin compilado, que o servidor carrega |
| [`plugins/left4dead2/cfg/stream_camera.cfg`](../../plugins/left4dead2/cfg/stream_camera.cfg) | As configurações, com o padrão de cada uma em comentário |
| `plugins/left4dead2/addons/sourcemod/scripting/include/` | Os contratos de outros plugins que este usa: `caster_system.inc`, `l4d2_broadcast_accounts.inc` e, desde a `1.4.0`, `readyup.inc` |
| [`plugins/build.sh`](../../plugins/build.sh), [`plugins/build.ps1`](../../plugins/build.ps1) | Compilam e conferem o `.smx` |

Dois desses contratos são de **outros autores** e foram copiados como são, só para este plugin compilar:

| Arquivo | Autores | De onde vem |
|---|---|---|
| `caster_system.inc` | CanadaRox e Forgetest | Do MoYu_Server_Stupid_Plugins, distribuído com o L4D2-Competitive-Rework, sob a GPL-3.0 |
| `readyup.inc` | CanadaRox e Target | A mesma origem e a mesma licença |

Desde 2026-12-25 os dois arquivos e os autores estão também na seção **Créditos** dos três READMEs ([`README.pt.md`](../../README.pt.md#créditos)), ao lado dos addons da Workshop que a transmissão usa, que **não** estão no repositório nem na imagem (até 2026-12-30, também a HUD de casting e a fonte dela, que saíram de uso). A regra escrita lá: um arquivo de outro autor fica aqui só versionado, continua sendo do autor, e sai se o autor pedir numa issue.

O terceiro, `l4d2_broadcast_accounts.inc`, é do site ([página 10](10-plugin-broadcast-accounts-e-imunidade.md)).

Se SourcePawn é novidade, leia antes [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md).

> 💡 **Analogia.** O plugin é o diretor de TV de um jogo de futebol, que corta de uma câmera para outra. Até a versão `1.4.0` a analogia deixava de valer logo, porque esse diretor não assistia ao jogo: trocava por relógio e por sorteio. Desde a `1.5.0` ele acompanha, mas do jeito dele: não vê a imagem, **ouve os avisos** que o servidor dá ("fulano foi agarrado", "fulano caiu", "fulano atirou") e soma pontos para cada jogador. Ele não sabe **onde** cada um está nem para onde olha; por isso só escolhe **de quem** é a câmera, nunca um enquadramento.

## O que o plugin faz, e de quem depende

| Tarefa | Como | Depende de |
|---|---|---|
| Saber quem é a conta de transmissão | Pergunta ao `l4d2_broadcast_accounts` | Biblioteca opcional do hub ([página 10](10-plugin-broadcast-accounts-e-imunidade.md)) |
| Manter a conta nos espectadores | `ChangeClientTeam` quando ela está em outro time | — |
| Tirar o painel de boas-vindas da frente | `ShowVGUIPanel(..., false)` | — |
| Registrar a conta como *caster* e reconectá-la | `sm_caster` pelo console do servidor, desde a `1.5.2` só 10 s depois de o jogo da conta dizer que está ativo | Biblioteca opcional `caster_system` (ZoneMod) |
| Escolher o jogador mostrado | Timer de 1 s + sorteio | — |
| Dar foco ao Tank | O mesmo timer procura um Tank vivo e leva a câmera a ele, em terceira pessoa | — |
| Levar a câmera para a ação (`1.5.0`) | Os eventos do jogo somam interesse a cada jogador, e o mesmo timer leva a câmera a quem tem mais | — |
| Manter a câmera atrás do jogador, em terceira pessoa (`1.4.0`) | A cada frame do servidor, vira a visão da conta para onde o jogador mostrado olha | — |
| Esconder o painel do ready-up (`1.4.0`) | `ToggleReadyPanel(false, ...)`, a cada segundo, enquanto o ready-up está ligado | Biblioteca opcional `readyup` (ZoneMod), numa versão que tenha essa função (conferido desde a `1.5.1`) |

Sem o `l4d2_broadcast_accounts` carregado, ou sem conta escolhida no site, o plugin **não faz nada**: nenhum cliente é "conta de transmissão".

O plugin não tem comando nenhum e não escreve nada no chat: ninguém fala com ele durante a partida. Tudo o que se ajusta é por ConVar.

## Cabeçalho e constantes (linhas 1 a 50)

```sourcepawn
#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <caster_system>
#include <l4d2_broadcast_accounts>
#include <readyup>
#define REQUIRE_PLUGIN

#define TEAM_SPECTATOR 1
#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define OBSERVER_FIRST_PERSON 4
#define OBSERVER_THIRD_PERSON 5
#define DIRECTOR_INTERVAL 1.0
// The time a player is left alone after it is in the game, before it is made a caster and sent back in.
#define CASTER_DELAY 10.0
#define PERCENT 100
#define PITCH 0
#define YAW 1
#define HALF_TURN 180.0
#define FULL_TURN 360.0
// The share of the angle left that the camera turns in one second: it stays behind the player without copying every flick of the mouse.
#define FOLLOW_SPEED 4.0
```

| Trecho | O que é |
|---|---|
| `#undef REQUIRE_PLUGIN` ... `#define REQUIRE_PLUGIN` | Os três includes entre essas linhas viram dependências **opcionais**: o plugin carrega mesmo sem `caster_system.smx`, sem `l4d2_broadcast_accounts.smx` e sem `readyup.smx`. O mecanismo está em [Plugins que ignoram a conta](11-plugins-que-ignoram-a-conta.md#o-padrão-da-biblioteca-opcional) |
| `#include <readyup>` | Novo na `1.4.0`: o contrato do plugin do ready-up, de onde vêm `IsInReady` e `ToggleReadyPanel` |
| `TEAM_*` | Os números dos times no jogo: 1 espectador, 2 sobrevivente, 3 infectado |
| `OBSERVER_FIRST_PERSON 4`, `OBSERVER_THIRD_PERSON 5` | Os modos de câmera de um espectador no motor Source: 4 é "pelos olhos do jogador", 5 é "por trás do jogador". Existe também a câmera livre, que o plugin nunca escolhe |
| `DIRECTOR_INTERVAL 1.0` | De quanto em quanto tempo o diretor roda |
| `CASTER_DELAY 10.0` | Novo na `1.5.2`: quantos segundos o plugin deixa a conta em paz depois de o jogo dela dizer que está ativo, antes de registrá-la como caster e mandá-la entrar de novo. Está em [A espera antes do registro](#a-espera-antes-do-registro-152) |
| `PERCENT 100` | O número de lados do dado de `HasChance` |
| `PITCH 0`, `YAW 1` | Novos na `1.4.0`. Um ângulo de visão no Source é um vetor de três números. A posição 0 é a inclinação (para cima ou para baixo) e a posição 1 é o giro (para os lados). As constantes dão nome aos índices |
| `HALF_TURN 180.0`, `FULL_TURN 360.0` | Novos na `1.4.0`: meia volta e uma volta inteira, em graus. Servem para a câmera virar pelo lado mais curto |
| `FOLLOW_SPEED 4.0` | Novo na `1.4.0`: a rapidez com que a câmera acompanha o giro do jogador. É uma das três constantes com comentário (as outras são `INTEREST_KEPT_PER_SECOND`, da `1.5.0`, e `CASTER_DELAY`, da `1.5.2`), porque o número sozinho não diz o que mede. Está explicada em [A câmera atrás do jogador](#a-câmera-atrás-do-jogador-ongameframe-e-staybehind-linhas-201-a-211-e-285-a-327) |
| `ZOMBIE_CLASS_TANK 8` (fora do trecho acima) | O número que o jogo dá à classe do Tank na propriedade `m_zombieClass` de um infectado |
| `READY_UP_LIBRARY "readyup"` (fora do trecho acima) | Novo na `1.4.0`: o nome com que o plugin do ready-up se registra como biblioteca |
| `INTEREST_KEPT_PER_SECOND`, `INTEREST_LIMIT`, `ACTION_INTEREST`, `ACTION_LEAD` e as que terminam em `_INTEREST` ou `_INTEREST_PER_DAMAGE` (fora do trecho acima) | Novos na `1.5.0`. Os números do diretor: quanto o interesse cai por segundo, a partir de quanto ele é "ação", e quanto vale cada situação. Estão em [A ação: o interesse de cada jogador](#a-ação-o-interesse-de-cada-jogador) |

Constante em SourcePawn é `#define`, uma troca de texto feita pelo compilador. O plugin dá nome até às propriedades do jogo que lê (`OBSERVER_MODE_PROPERTY "m_iObserverMode"`), para o nome estranho aparecer num lugar só.

## As ConVars

Uma **ConVar** é uma variável de console do servidor: tem nome, valor em texto, padrão e limites. É o `IOptions` do SourceMod, com a diferença de que pode mudar com o servidor rodando (`sm_cvar nome valor`).

| ConVar | Padrão | Limites | O que faz |
|---|---|---|---|
| `stream_camera_enabled` | `1` | 0 ou 1 | `0` desliga tudo: o timer não mexe em ninguém |
| `stream_camera_min_seconds` | `15` | mínimo 3 | Menor tempo num jogador, enquanto nada acontece |
| `stream_camera_max_seconds` | `30` | mínimo 3 | Maior tempo num jogador, enquanto nada acontece |
| `stream_camera_third_person_chance` | `50` | 0 a 100 | Chance, em %, de um sobrevivente ser mostrado em terceira pessoa. Eram `30` até a `1.5.2`: a terceira pessoa agradou mais a quem assistiu às lives. Desde a `1.6.0` não vale para um infectado, que é sempre mostrado em terceira pessoa |
| `stream_camera_infected_chance` | `30` | 0 a 100 | Chance, em %, de a troca **começar procurando** entre os infectados |
| `stream_camera_tank_seconds` | `20` | mínimo 0 | Quanto tempo a câmera fica no Tank, em terceira pessoa, quando ele nasce ou troca de jogador. `0` deixa o Tank por conta do sorteio |
| `stream_camera_tank_chance` | `50` | 0 a 100 | Chance, em %, de o revezamento ir para o Tank, em terceira pessoa, enquanto ele está vivo |
| `stream_camera_caster` | `1` | 0 ou 1 | Registra a conta como caster e a reconecta |
| `stream_camera_third_person_pitch` | `10` | -89 a 89 | Nova na `1.4.0`. Quanto a câmera olha para baixo em terceira pessoa, em graus. `0` olha reto para a frente; um valor negativo olha para cima |
| `stream_camera_hide_ready_panel` | `1` | 0 ou 1 | Nova na `1.4.0`. Esconde da conta o painel do ready-up, que cobre a esquerda da imagem enquanto os jogadores se preparam |
| `stream_camera_director` | `1` | 0 ou 1 | Nova na `1.5.0`. Leva a câmera para a ação. `0` deixa só o foco no Tank e o revezamento, como na versão `1.4.0` |
| `stream_camera_action_seconds` | `6` | mínimo 1 | Nova na `1.5.0`. Menor tempo num jogador antes de a ação em outro lugar levar a câmera. Eram `4` até a `1.5.2`: num teste com ataques o tempo todo, a câmera cortou a cada 6 s em mediana, rápido demais para quem assiste |

São doze (eram oito até a `1.3.0` e dez na `1.4.0`). Todas são criadas no `OnPluginStart` com `FCVAR_NOTIFY` (o servidor avisa no chat quando o valor muda):

```sourcepawn
g_hMinSeconds = CreateConVar("stream_camera_min_seconds", "15", "Shortest time the camera stays on one player while nothing happens, in seconds", FCVAR_NOTIFY, true, 3.0);
```

Os dois últimos argumentos são "tem mínimo?" e o mínimo. O valor é lido na hora do uso (`g_hMinSeconds.FloatValue`), então uma mudança vale na troca seguinte.

O `stream_camera.cfg` não define nada: cada linha está comentada e mostra o padrão. Ele existe para você tirar o `//` da linha que quiser mudar, e é executado por `exec stream_camera.cfg` no fim do `cfg/server.cfg`.

## O início: `OnPluginStart` (linhas 103 a 143)

```sourcepawn
public void OnPluginStart()
{
    // ... as doze CreateConVar ...

    g_hMoments = new StringMap();

    AddMoment("ability_use", "userid", "", 40.0, 0.0);
    AddMoment("lunge_pounce", "userid", "victim", 60.0, 80.0);
    // ... os outros catorze AddMoment ...

    HookEvent("player_hurt", PlayerHurt_Event);
    HookEvent("player_activate", PlayerActivate_Event);
    HookEvent("round_start", RoundStart_Event);

    CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
}
```

| Linha | O que faz |
|---|---|
| As doze `CreateConVar` | Criam as ConVars da tabela acima |
| `AddMoment(evento, quem fez, quem sofreu, pontos de quem fez, pontos de quem sofreu)` | Novo na `1.5.0`. Guarda no mapa `g_hMoments` quanto vale um evento do jogo e pede ao SourceMod para avisar quando ele acontecer. São dezesseis, todos na tabela de [A ação](#a-ação-o-interesse-de-cada-jogador) |
| `HookEvent("player_hurt", ...)` e `HookEvent("round_start", ...)` | Novos na `1.5.0`. Os dois eventos que não cabem na tabela: o dano, que vale conforme o tamanho, e o começo da rodada, que zera o interesse de todos |
| `HookEvent("player_activate", ...)` | Novo na `1.5.2`. Não tem a ver com o interesse: é o aviso do motor do jogo de que o jogo de um cliente terminou de entrar. O plugin guarda a hora, para só registrar a conta como caster algum tempo depois ([A espera antes do registro](#a-espera-antes-do-registro-152)) |
| `CreateTimer(1.0, Director_Timer, _, TIMER_REPEAT)` | Chama `Director_Timer` a cada segundo, para sempre. O `_` é "use o padrão deste argumento" |

As duas ConVars da `1.4.0`, como estão no código:

```sourcepawn
g_hThirdPersonPitch = CreateConVar("stream_camera_third_person_pitch", "10", "How far down the camera looks in third person, in degrees: 0 looks straight ahead", FCVAR_NOTIFY, true, -89.0, true, 89.0);
g_hHideReadyPanel = CreateConVar("stream_camera_hide_ready_panel", "1", "Hides the panel of the ready-up from the broadcast accounts, which covers the left of the picture", FCVAR_NOTIFY, true, 0.0, true, 1.0);
```

Aqui os quatro últimos argumentos são "tem mínimo?", o mínimo, "tem máximo?" e o máximo. A inclinação vai de -89 a 89: em 90 a câmera olharia exatamente para baixo, e o giro deixaria de fazer sentido.

Os eventos do jogo só **somam interesse** aos jogadores; nenhum deles mexe na câmera. A decisão continua num lugar só, o timer: **quem** é mostrado é conferido de novo a cada segundo. (Desde a `1.4.0` existe uma segunda batida, mais rápida, só para o ângulo da câmera em terceira pessoa: [A câmera atrás do jogador](#a-câmera-atrás-do-jogador-ongameframe-e-staybehind-linhas-201-a-211-e-285-a-327).) É menos elegante do que reagir a eventos, mas não há estado para ficar errado: se alguma coisa tirar a conta dos espectadores, ou mudar a câmera dela, o segundo seguinte conserta. (Desde a versão 1.2.0, o `l4d2_broadcast_accounts` também devolve a conta aos espectadores, pelo evento de troca de time e no frame seguinte: [página 10](10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120). As duas redes se somam.)

## Quem é a conta de transmissão (linhas 280 a 283)

```sourcepawn
bool IsBroadcastAccount(int client)
{
    return g_bBroadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client);
}
```

Em SourcePawn um jogador conectado é um **índice** de 1 a `MaxClients` (o "slot"). O timer anda por todos os slots e, a cada segundo, faz esta pergunta a cada cliente que está no jogo. Não há lista guardada de quem é a conta: a pergunta é feita de novo a cada segundo.

O `&&` de `IsBroadcastAccount` é o que protege a chamada: `L4D2Broadcast_IsBroadcastAccount` é uma função de **outro plugin**, e chamá-la sem ele carregado seria um erro em tempo de execução. A variável `g_bBroadcastAccountsIsAvailable` é mantida por `OnAllPluginsLoaded`, `OnLibraryAdded` e `OnLibraryRemoved` (linhas 159 a 188). As mesmas três funções mantêm, do mesmo jeito, `g_bCasterSystemIsAvailable` e, desde a `1.4.0`, `g_bReadyUpIsAvailable`.

O código fala em contas, no plural, e anda por todos os slots. Hoje o site guarda **uma** conta por servidor.

## O timer diretor (linhas 329 a 384)

```sourcepawn
Action Director_Timer(Handle timer)
{
    if (!g_hEnabled.BoolValue)
        return Plugin_Continue;

    float now = GetEngineTime();
    int tank = LivingTank();
    int tankUserId = tank > 0 ? GetClientUserId(tank) : 0;

    if (tankUserId != g_iTankUserId)
    {
        g_iTankUserId = tankUserId;
        g_fTankUntil = now + g_hTankSeconds.FloatValue;
    }

    for (int player = 1; player <= MaxClients; player++)
    {
        g_fInterest[player] *= INTEREST_KEPT_PER_SECOND;

        bool ghost = IsClientInGame(player) && GetClientTeam(player) == TEAM_INFECTED && GetEntProp(player, Prop_Send, GHOST_PROPERTY) == 1;

        // An infected player who has just taken a body is about to attack.
        if (g_bWasGhost[player] && !ghost && IsWatchable(player) && GetClientTeam(player) == TEAM_INFECTED)
            AddInterest(player, SPAWN_INTEREST);

        g_bWasGhost[player] = ghost;
    }

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || !IsBroadcastAccount(client))
            continue;

        // For the server a player is in the game while its game still loads the map. One sent back in at that moment stayed on the loading screen, or came back to a black picture: the account is made a caster only some seconds after its game says it is in.
        bool isIn = g_fActiveSince[client] > 0.0 && now - g_fActiveSince[client] >= CASTER_DELAY;

        if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && isIn && !IsClientCaster(client))
            ServerCommand("sm_caster #%d", GetClientUserId(client));

        ShowVGUIPanel(client, WELCOME_PANEL, _, false);

        // An older ready-up plugin has the same name and no way to hide its panel.
        if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available && IsInReady())
            ToggleReadyPanel(false, client);

        if (GetClientTeam(client) != TEAM_SPECTATOR)
        {
            ChangeClientTeam(client, TEAM_SPECTATOR);
            continue;
        }

        Direct(client, tank, now);
    }

    return Plugin_Continue;
}
```

| Linha | O que faz | Por quê |
|---|---|---|
| `return Plugin_Continue` | Mantém o timer vivo (`Plugin_Stop` o encerraria) | Com a ConVar desligada o timer continua batendo, só não faz nada |
| `GetEngineTime()` | Segundos, com fração, desde que o servidor iniciou | Um relógio que só anda para a frente; todos os prazos do plugin são comparados com ele |
| `LivingTank()` | O jogador que é o Tank vivo agora, ou 0 | Calculado **uma vez** por segundo, fora do laço |
| `tankUserId != g_iTankUserId` | Nota que o Tank **mudou**: nasceu, morreu ou passou para outro jogador | É o que dispara o foco: o prazo `g_fTankUntil` começa a contar de novo. O plugin guarda o `userid`, que não se repete, e não o slot, que outro jogador pode ocupar depois |
| `g_fInterest[player] *= INTEREST_KEPT_PER_SECOND` | Multiplica o interesse de todo jogador por 0,87 | A cada segundo ele perde 13%: em 5 s sobra a metade. O que acabou de acontecer vale mais do que o que aconteceu há meio minuto |
| `g_bWasGhost[player] && !ghost && IsWatchable(player) && GetClientTeam(player) == TEAM_INFECTED` | Nota o infectado que era fantasma no segundo anterior e agora tem corpo | É o aviso de que um ataque vem aí: ele ganha `SPAWN_INTEREST` (60 pontos) e a câmera vai para a visão dele. O timer compara o segundo atual com o anterior, guardado em `g_bWasGhost`. A última condição é da `1.5.1`: um fantasma movido para os sobreviventes (numa troca de lados, ou por um admin) também deixava de ser fantasma, ganhava os 60 pontos, e a câmera cortava para um sobrevivente parado na sala segura |
| `!IsClientInGame(client) \|\| !IsBroadcastAccount(client)` + `continue` | Pula os slots vazios e todo cliente que não é a conta de transmissão | É a pergunta da seção anterior, feita a cada slot, a cada segundo |
| `bool isIn = g_fActiveSince[client] > 0.0 && now - g_fActiveSince[client] >= CASTER_DELAY` | Novo na `1.5.2`: o jogo da conta disse que está ativo, e isso foi há pelo menos 10 s | `IsClientInGame` já é verdade enquanto o jogo do cliente ainda carrega o mapa. Registrar a conta nessa hora a mandava entrar de novo no meio do carregamento |
| `ServerCommand("sm_caster #%d", ...)` | Registra a conta como caster, desde a `1.5.2` só quando `isIn` é verdade | Seção [Caster e reconexão](#caster-e-reconexão), abaixo |
| `ShowVGUIPanel(client, "info", _, false)` | Manda o cliente **esconder** o painel `info`, o de boas-vindas (MOTD) | O painel cobria a imagem. O programa também manda `hidepanel info` pelo console do jogo ([Imagem e scripts](08-imagem-e-scripts.md#gameconnectedcommands)); aqui o servidor repete o pedido a cada segundo |
| `ToggleReadyPanel(false, client)` | Novo na `1.4.0`: esconde da conta o painel do ready-up, enquanto ele está ligado. Desde a `1.5.1`, só quando o plugin de ready-up tem essa função (`GetFeatureStatus`) | Seção [O painel do ready-up](#o-painel-do-ready-up), abaixo |
| `ChangeClientTeam(client, TEAM_SPECTATOR)` + `continue` | Leva a conta para os espectadores e deixa a câmera para o segundo seguinte | A troca de time não é instantânea; mexer na câmera no mesmo instante seria mexer num jogador que ainda não é espectador |
| `Direct(client, tank, now)` | Decide a câmera | Próxima seção |

## A decisão da câmera

```mermaid
flowchart TD
    T["A cada 1 s"] --> EN{"stream_camera_enabled = 1?"}
    EN -- "não" --> FIM["Não faz nada"]
    EN -- "sim" --> LOOP["Para cada conta de transmissão no jogo"]
    LOOP --> CAS{"caster_system carregado<br/>e a conta ainda não é caster?"}
    CAS -- "sim" --> REG["Pede o registro: sm_caster"]
    CAS -- "não" --> PAN
    REG --> PAN["Esconde o painel de boas-vindas"]
    PAN --> RDY{"stream_camera_hide_ready_panel = 1,<br/>readyup carregado<br/>e o ready-up ligado?"}
    RDY -- "sim" --> HID["Esconde o painel do ready-up"]
    RDY -- "não" --> SPEC
    HID --> SPEC{"Está nos espectadores?"}
    SPEC -- "não" --> MOVE["Move para espectador<br/>(câmera só no segundo seguinte)"]
    SPEC -- "sim" --> TNK{"Há um Tank vivo que nasceu<br/>há menos de 20 s?"}
    TNK -- "sim" --> W3["Mostra o Tank,<br/>em terceira pessoa"]
    TNK -- "não" --> ACT{"Há ação em outro jogador<br/>(interesse de 30 ou mais)?"}
    ACT -- "sim" --> CUT{"O plano na tela acabou, ou já tem 6 s<br/>e a ação vale 1,5 vez a de quem está na tela?"}
    CUT -- "sim" --> W5["Mostra quem está na ação: 3ª pessoa se é o Tank,<br/>está agarrado ou caído; 1ª pessoa no resto"]
    CUT -- "não" --> KEEP
    ACT -- "não" --> KEEP{"A ação está em quem está na tela,<br/>ou o plano ainda não acabou?"}
    KEEP -- "sim" --> STAY["Deixa como está<br/>(passa para 3ª pessoa se ele foi agarrado ou caiu)"]
    KEEP -- "não" --> DICE{"Há um Tank vivo, a câmera não está nele<br/>e o dado de 50% deu sim?"}
    DICE -- "sim" --> W4["Mostra o Tank, em terceira pessoa;<br/>próxima troca em 15 a 30 s"]
    DICE -- "não" --> PICK["Sorteia o time, o jogador e o modo"]
    PICK --> ANY{"Achou alguém?"}
    ANY -- "não" --> STAY
    ANY -- "sim" --> W2["Mostra o sorteado;<br/>próxima troca em 15 a 30 s"]
```

A ordem das decisões, desde a versão `1.5.0`: o foco no Tank, depois a ação em outro jogador, depois manter o jogador atual (enquanto a ação está nele ou o plano não acabou), depois o revezamento (o Tank pelo dado, ou um jogador qualquer). Até a `1.3.0` a ordem era o foco no Tank, manter o jogador atual até o tempo acabar e o sorteio; a `1.4.0` não a mudou: só acrescentou o passo do painel do ready-up, antes dela.

### `Direct` e `Show` (linhas 386 a 437)

```sourcepawn
void Direct(int client, int tank, float now)
{
    int current = GetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY);

    if (tank > 0 && now < g_fTankUntil)
    {
        if (current != tank || GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) != OBSERVER_THIRD_PERSON)
            Watch(client, tank, OBSERVER_THIRD_PERSON);

        g_fNextSwitch[client] = 0.0;

        return;
    }

    bool onAPlayer = IsWatchable(current) && IsDirectedMode(client);
    bool onTheAction = onAPlayer && g_hDirector.BoolValue && Interest(current) >= ACTION_INTEREST;
    bool canLeave = onAPlayer && now - g_fShotStart[client] >= g_hActionSeconds.FloatValue;

    // The shot ends with its time, or sooner when it went to an action that is over.
    bool isOver = !onAPlayer || now >= g_fNextSwitch[client] || (g_bIsOnTheAction[client] && !onTheAction && canLeave);
    int action = g_hDirector.BoolValue ? MostInteresting(current) : 0;

    if (action > 0 && (isOver || (canLeave && Interest(action) >= Interest(current) * ACTION_LEAD)))
    {
        Show(client, action, ActionMode(action), true, now);

        return;
    }

    // The player on screen was caught or went down: third person shows who has them.
    if (onAPlayer && g_hDirector.BoolValue && GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) == OBSERVER_FIRST_PERSON && ActionMode(current) == OBSERVER_THIRD_PERSON)
        Watch(client, current, OBSERVER_THIRD_PERSON);

    // While the action is on the player on screen and nowhere else, the camera stays past the time of the shot.
    if (onTheAction || !isOver)
        return;

    int target = tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current);
    if (target <= 0)
        return;

    Show(client, target, GetClientTeam(target) == TEAM_INFECTED ? OBSERVER_THIRD_PERSON : RandomMode(), false, now);
}

void Show(int client, int target, int mode, bool action, float now)
{
    Watch(client, target, mode);

    g_bIsOnTheAction[client] = action;
    g_fShotStart[client] = now;
    g_fNextSwitch[client] = now + GetRandomFloat(g_hMinSeconds.FloatValue, g_hMaxSeconds.FloatValue);
}
```

Um **plano** é o tempo que a câmera passa num jogador, de um corte ao seguinte. `Show` começa um plano; `Direct` decide, a cada segundo, se o plano atual continua.

| Trecho | O que faz |
|---|---|
| `GetEntPropEnt(client, Prop_Send, "m_hObserverTarget")` | Lê do jogo **quem** a conta está assistindo agora. Devolve o slot do jogador, ou -1 |
| Bloco `tank > 0 && now < g_fTankUntil` | O foco no Tank: enquanto o prazo de `stream_camera_tank_seconds` não acaba, a câmera vai para ele **em terceira pessoa** e fica. Só mexe se ainda não está nele ou se o modo não é terceira pessoa, para não reiniciar a câmera a cada segundo. É a primeira decisão: nada passa na frente do Tank que acabou de nascer |
| `g_fNextSwitch[client] = 0.0` | Zera o prazo: quando o foco acabar, o plano do Tank já conta como terminado, e a câmera pode ir para a ação de outro jogador. Nesse primeiro corte a folga de 1,5 vez não vale: qualquer jogador com 30 ou mais leva a câmera, e o Tank a retoma cerca de 6 s depois ([ponto de atenção 36](../06-pontos-de-atencao.md#36-depois-do-foco-no-tank-qualquer-ação-leva-a-câmera-por-alguns-segundos)) |
| `onAPlayer` | A câmera está num jogador que ainda pode ser mostrado, em primeira ou terceira pessoa |
| `onTheAction` | O jogador na tela tem interesse de 30 ou mais (`ACTION_INTEREST`): a ação está nele |
| `canLeave` | O plano já tem `stream_camera_action_seconds` (6 s; 4 s até a `1.5.2`). Antes disso nenhuma ação tira a câmera de um jogador: é o que impede cortes de um segundo |
| `isOver` | O plano acabou. Três motivos: não há jogador na tela; o tempo sorteado passou; ou o plano foi um corte para a ação (`g_bIsOnTheAction`), ela esfriou e os 6 s já passaram. O terceiro é o que devolve a câmera ao revezamento logo depois de um ataque, em vez de deixá-la 15 a 30 s em quem já não faz nada |
| `MostInteresting(current)` | O jogador com mais interesse, fora o que está na tela, se algum tem 30 ou mais. Desde a `1.6.0` também fica de fora quem segura o jogador da tela e quem é seguro por ele (`IsHolding`): os dois são a mesma cena, e um corte entre eles a mostraria duas vezes. Com o diretor desligado, ninguém |
| `isOver \|\| (canLeave && Interest(action) >= Interest(current) * ACTION_LEAD)` | Quando a câmera vai para a ação: se o plano acabou, vai mesmo que quem está na tela valha mais (é a vez de outro); no meio do plano, só se a ação vale **1,5 vez** a de quem está na tela. Sem essa folga, dois jogadores com interesse parecido fariam a câmera ir e voltar |
| `Show(client, action, ActionMode(action), true, now)` | O corte para a ação. O modo vem de `ActionMode`: terceira pessoa para um infectado (desde a `1.6.0`; antes, só para o Tank) e para o sobrevivente agarrado ou caído, primeira pessoa no resto |
| O `Watch(client, current, OBSERVER_THIRD_PERSON)` do meio | O jogador **já na tela** em primeira pessoa foi agarrado ou caiu: a câmera sai dos olhos dele e vai para trás, onde aparece quem o segura. Não começa um plano novo |
| `onTheAction \|\| !isOver` → `return` | As duas razões para ficar: a ação está em quem está na tela (mesmo com o tempo esgotado: a câmera não abandona um ataque no meio), ou o plano ainda não acabou |
| `tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current)` | O revezamento, quando nada acontece: com um Tank vivo que não é o alvo atual, um dado de `stream_camera_tank_chance` decide se a câmera vai a ele. Senão, sorteia outro jogador |
| `GetClientTeam(target) == TEAM_INFECTED ? OBSERVER_THIRD_PERSON : RandomMode()` | Um infectado, o Tank incluído, é sempre mostrado em terceira pessoa (desde a `1.6.0`; antes, só o Tank); um sobrevivente tem o modo sorteado |
| `target <= 0` → `return` | Ninguém para mostrar (servidor vazio, todos mortos): deixa como está e tenta de novo em 1 s |
| `Show`: `g_bIsOnTheAction`, `g_fShotStart`, `g_fNextSwitch` | O que a câmera guarda de cada plano: se foi um corte para a ação, quando começou, e quando termina (`GetRandomFloat(min, max)`, entre 15 e 30 s) |

Repare na consequência do `IsWatchable(current)` dentro de `onAPlayer`: quando o jogador mostrado **morre** ou sai do servidor, `onAPlayer` fica falso, o plano acaba e a câmera troca no segundo seguinte, sem esperar o tempo. O mesmo quando o jogo, por conta própria, joga o espectador para a câmera livre.

### A ação: o interesse de cada jogador

O diretor não entende a partida: ele **conta pontos**. Cada jogador tem um número, o interesse, guardado em `g_fInterest`. O servidor avisa o plugin de cada coisa que acontece (os *eventos* do jogo), cada aviso soma pontos a quem fez e a quem sofreu, e o timer tira 13% por segundo. A câmera vai para quem tem mais.

```mermaid
flowchart LR
    EV["Evento do jogo<br/>(pulo do Hunter, dano, tiro, ...)"] --> ADD["Soma pontos a quem fez<br/>e a quem sofreu"]
    ADD --> INT["Interesse de cada jogador<br/>(no máximo 200)"]
    TIMER["A cada 1 s"] --> DECAY["Tira 13%:<br/>metade a cada 5 s"]
    DECAY --> INT
    INT --> STATE["Soma o que ele está passando agora:<br/>agarrado +50, caído +15, Tank vivo +30"]
    STATE --> BOT["Bot: vale a metade"]
    BOT --> PICK["30 ou mais = ação.<br/>O maior leva a câmera"]
```

O que vale pontos (`AddMoment`, em `OnPluginStart`):

| Evento do jogo | O que aconteceu | Quem fez | Quem sofreu |
|---|---|---|---|
| `ability_use` | Um infectado usou o ataque da classe: o pulo, a língua, o vômito, a investida, a pedra | 40 | — |
| `lunge_pounce`, `tongue_grab`, `jockey_ride`, `charger_carry_start` | O ataque **pegou** um sobrevivente | 60 | 80 |
| `charger_pummel_start` | O Charger começou a bater o sobrevivente no chão | 20 | 30 |
| `player_now_it` | O vômito do Boomer acertou | 40 | 40 |
| `player_incapacitated` | Um sobrevivente caiu | 40 | 60 |
| `player_ledge_grab` | Um sobrevivente ficou pendurado numa beirada | — | 30 |
| `player_death` | Um jogador morreu (o morto não pode ser mostrado, só quem matou ganha) | 20 | — |
| `revive_begin`, `revive_success` | Um sobrevivente começou a levantar um companheiro, e terminou | 30 e 20 | 20 e 20 |
| `witch_harasser_set`, `witch_killed` | Um sobrevivente acordou a Witch, ou a matou | 70 e 40 | — |
| `infected_death` | Um sobrevivente matou um infectado comum | 5 | — |
| `weapon_fire` | Um tiro | 0,3 | — |

O dano tem conta própria (`PlayerHurt_Event`), porque um arranhão e uma pancada do Tank não valem o mesmo:

```sourcepawn
void PlayerHurt_Event(Event event, const char[] name, bool dontBroadcast)
{
    int victim = GetClientOfUserId(event.GetInt("userid"));
    int attacker = GetClientOfUserId(event.GetInt("attacker"));

    if (!IsOnATeam(victim) || !IsOnATeam(attacker) || GetClientTeam(victim) == GetClientTeam(attacker))
        return;

    float damage = float(event.GetInt("dmg_health"));
    if (damage > DAMAGE_LIMIT)
        damage = DAMAGE_LIMIT;

    // The survivors hit far more often, and for far more, than the infected: a point of their damage is worth less.
    float interest = damage * (GetClientTeam(attacker) == TEAM_SURVIVOR ? SHOT_INTEREST_PER_DAMAGE : HIT_INTEREST_PER_DAMAGE);

    AddInterest(attacker, interest);
    AddInterest(victim, interest);
}
```

| Trecho | O que faz |
|---|---|
| `GetClientTeam(victim) == GetClientTeam(attacker)` → `return` | Fogo amigo não conta: só dano entre os dois times |
| `DAMAGE_LIMIT` (300) | Um golpe só não vale mais que isso, por maior que seja |
| `SHOT_INTEREST_PER_DAMAGE` (0,02) e `HIT_INTEREST_PER_DAMAGE` (0,5) | Cada ponto de dano de um sobrevivente vale 0,02 e o de um infectado vale 0,5: vinte e cinco vezes mais. Os sobreviventes atiram o tempo todo, e sem essa diferença a câmera nunca sairia deles |
| Os dois `AddInterest` | O mesmo valor para quem bateu e para quem apanhou |

Um tiro vale pouco e um infectado comum morto vale pouco, de propósito: um sobrevivente andando e dando uns tiros não é ação. Só quando ele atira sem parar numa horda os pontos se acumulam mais rápido do que caem, passam de 30, e a câmera vai para a visão dele.

O número que a câmera compara não é só o guardado. `Interest` soma o que o jogador **está passando agora**:

```sourcepawn
float Interest(int client)
{
    float interest = g_fInterest[client];

    if (IsHeld(client) || IsHoldingASurvivor(client))
        interest += HELD_INTEREST;
    else if (GetClientTeam(client) == TEAM_SURVIVOR && GetEntProp(client, Prop_Send, INCAPACITATED_PROPERTY) == 1)
        interest += DOWN_INTEREST;
    else if (GetClientTeam(client) == TEAM_INFECTED && GetEntProp(client, Prop_Send, ZOMBIE_CLASS_PROPERTY) == ZOMBIE_CLASS_TANK)
        interest += TANK_INTEREST;

    return IsFakeClient(client) ? interest * BOT_INTEREST : interest;
}
```

| Trecho | O que faz |
|---|---|
| `IsHeld(client)` → `+ HELD_INTEREST` (50) | O sobrevivente está preso por um Hunter, um Jockey, um Charger ou um Smoker. `IsHeld` lê do jogo as cinco propriedades que dizem quem o segura (`m_pounceAttacker`, `m_tongueOwner`, ...). Enquanto estiver preso ele tem ao menos 50: a câmera não o larga. Desde a `1.6.0`, o infectado que o segura (`IsHoldingASurvivor`, no fim do arquivo) ganha os mesmos 50: a cena dura para os dois enquanto ele segura |
| `m_isIncapacitated` → `+ DOWN_INTEREST` (15) | O sobrevivente está caído. Vale menos que preso: um jogador caído e esquecido não segura a câmera para sempre, mas volta a ser ação com qualquer coisa que aconteça com ele |
| Tank vivo → `+ TANK_INTEREST` (30) | Só por estar vivo, o Tank de um jogador já é ação. Depois do foco inicial a câmera fica nele, e sai para o que valer 1,5 vez mais ou, ao fim de cada plano, para a ação de outro jogador |
| `IsFakeClient(client) ? interest * BOT_INTEREST : interest` | Um bot vale a metade (`BOT_INTEREST` 0,5). Numa partida os oito são pessoas; o bot que cobre um lugar vago só leva a câmera quando algo forte acontece com ele |

O que isso dá na transmissão:

| O que acontece | Para onde a câmera vai |
|---|---|
| Nada | Reveza entre os jogadores, 15 a 30 s em cada um, como antes |
| Um infectado toma um corpo, ou usa o ataque da classe | Para ele, em terceira pessoa (desde a `1.6.0`): por trás dele aparecem o infectado e quem ele ataca. Até a `1.5.2` era em primeira pessoa |
| O ataque pega um sobrevivente | Se a câmera já está no infectado, fica nele; senão, vai para o sobrevivente ou para o infectado, o que valer mais. Em terceira pessoa, que mostra os dois, enquanto ele estiver preso. Desde a `1.6.0` a câmera não corta de um para o outro |
| Um sobrevivente cai ou fica pendurado | Para ele, em terceira pessoa |
| O Tank nasce | Para ele, em terceira pessoa, por 20 s, sem exceção. Depois ele segue sendo ação enquanto vive |
| Um sobrevivente enfrenta uma horda, fere um infectado especial, acorda a Witch, levanta um companheiro | Para ele, em primeira pessoa |
| A ação acaba | Quando o interesse cai abaixo de 30 e o plano já tem 6 s, a câmera volta ao revezamento |
| Duas ações ao mesmo tempo | Fica na que começou, até a outra valer 1,5 vez mais ou o plano acabar; depois vai para a outra |

| Limite | Por quê |
|---|---|
| A câmera só corta depois de 6 s no jogador (`stream_camera_action_seconds`) | Um corte por segundo cansa quem assiste. O preço: um ataque que começa logo depois de um corte só aparece até 6 s depois |
| Só a câmera de um jogador | O plugin sabe **quem** fez o quê, não **onde**. Um enquadramento de câmera livre precisa de posições, paredes e distâncias; ficou de fora |
| Os números são um primeiro ajuste | Foram escolhidos com bots, num servidor local. Uma partida de pessoas pode pedir outros; mudá-los hoje é mudar os `#define` e compilar |
| O atraso de um minuto da transmissão não é usado | O diretor decide no instante em que as coisas acontecem. Ele não "volta no tempo" para mostrar o começo de um ataque que só ficou claro depois |

### Quem pode ser mostrado: `IsOnATeam` e `IsWatchable` (linhas 521 a 537)

```sourcepawn
bool IsOnATeam(int client)
{
    if (client <= 0 || client > MaxClients || !IsClientInGame(client))
        return false;

    int team = GetClientTeam(client);

    return team == TEAM_SURVIVOR || team == TEAM_INFECTED;
}

bool IsWatchable(int client)
{
    if (!IsOnATeam(client) || !IsPlayerAlive(client))
        return false;

    return GetClientTeam(client) == TEAM_SURVIVOR || GetEntProp(client, Prop_Send, GHOST_PROPERTY) == 0;
}
```

São duas funções, mas hoje a câmera faz uma pergunta só, `IsWatchable`: "a câmera pode mostrá-lo **agora**?". (Desde a `1.4.0`, `StayBehind` faz a mesma pergunta, a cada frame, antes de ler para onde o jogador olha.) `IsOnATeam` ("é um jogador que está num dos dois times?") é o primeiro passo dela; desde a `1.5.0` a conta do dano (`PlayerHurt_Event`) também a usa, para saber se quem bateu e quem apanhou são jogadores de times diferentes. As duas foram separadas na versão `1.1.0`, quando o comando `!cam` usava `IsOnATeam` para dizer quem podia ser pedido; a `1.3.0` removeu o comando, e a função ficou.

| Jogador | `IsWatchable` (pode ser mostrado agora) |
|---|---|
| Sobrevivente vivo (humano ou bot) | Sim |
| Sobrevivente morto | Não |
| Infectado já nascido | Sim |
| Infectado morto, esperando para nascer | Não |
| Infectado "fantasma" (escolhendo onde nascer, `m_isGhost` = 1) | **Não** |
| Espectador | Não |

O efeito de deixar o fantasma de fora da câmera: a transmissão nunca mostra onde um infectado pretende nascer. O atraso de um minuto já impede que isso ajude o outro time; esta regra soma a ele.

### O Tank em foco: `LivingTank` (linhas 539 a 548)

```sourcepawn
int LivingTank()
{
    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsWatchable(client) && GetClientTeam(client) == TEAM_INFECTED && GetEntProp(client, Prop_Send, ZOMBIE_CLASS_PROPERTY) == ZOMBIE_CLASS_TANK)
            return client;
    }

    return 0;
}
```

O Tank é o momento mais importante de um mapa, e o sorteio comum quase nunca o mostrava: ele era só mais um infectado entre quatro, com 30% de chance de o sorteio sequer começar pelos infectados. Desde a versão `1.2.0` a câmera o trata de dois jeitos:

| Quando | O que a câmera faz | ConVar |
|---|---|---|
| O Tank nasce, ou passa para outro jogador | Vai para ele em até 1 s, **em terceira pessoa**, e fica 20 s | `stream_camera_tank_seconds` |
| Depois disso, enquanto ele está vivo | Com o diretor ligado, o Tank de um jogador **é a ação** enquanto vive: a câmera fica nele e sai para o que valer 1,5 vez mais (um sobrevivente que caiu, por exemplo) ou, ao fim do plano, para a ação de outro jogador; depois volta. Quando a câmera está em outro jogador e nada acontece, cada revezamento tem 50% de chance de ir a ele, em terceira pessoa | `stream_camera_director`, `stream_camera_tank_chance` |
| O Tank morre | `IsWatchable` falha e a câmera troca no segundo seguinte | — |

| Detalhe | Por quê |
|---|---|
| `IsWatchable(client)` | O Tank precisa estar vivo e fora do fantasma, como qualquer infectado mostrado |
| `m_zombieClass == 8` | É como o jogo marca a classe de um infectado; 8 é o Tank em Left 4 Dead 2 |
| Vale para o Tank de um jogador e para o de um bot | A função não olha `IsFakeClient`: nos modos de partida o Tank é sempre de um jogador, mas um Tank de bot num teste também ganha o foco |
| Terceira pessoa | Em primeira pessoa quase só se veem os braços do Tank; por trás dele aparecem o Tank e os sobreviventes que ele persegue |
| Não há evento `tank_spawn` | O foco não usa eventos: o timer de 1 s nota o Tank, e o `userid` guardado em `g_iTankUserId` diz se é um Tank novo |

O Tank da final de uma campanha e o segundo Tank de um mapa são Tanks novos: cada um ganha os 20 s. O mesmo vale quando o Tank passa de um jogador para outro (o jogador anterior perdeu o controle): o `userid` muda e o prazo recomeça.

### O sorteio: `RandomTarget` e `Candidates` (linhas 550 a 590)

```sourcepawn
int RandomTarget(int current)
{
    int firstTeam = HasChance(g_hInfectedChance) ? TEAM_INFECTED : TEAM_SURVIVOR;
    int secondTeam = firstTeam == TEAM_INFECTED ? TEAM_SURVIVOR : TEAM_INFECTED;

    int[] candidates = new int[MaxClients];

    int count = Candidates(firstTeam, false, candidates);

    if (count == 0)
        count = Candidates(secondTeam, false, candidates);

    if (count == 0)
        count = Candidates(TEAM_SURVIVOR, true, candidates);

    if (count == 0)
        count = Candidates(TEAM_INFECTED, true, candidates);

    if (count == 0)
        return 0;

    int index = GetRandomInt(0, count - 1);

    if (candidates[index] == current)
        index = (index + 1) % count;

    return candidates[index];
}
```

`HasChance(convar)` é um dado de 100 lados: `GetRandomInt(1, 100) <= convar.IntValue`. Com o valor 30, dá verdadeiro em 30% das vezes.

A busca é uma escada de quatro degraus. `Candidates(time, bots, lista)` enche a lista com quem é `IsWatchable`, está no time e é bot ou humano conforme o segundo argumento:

| Degrau | Quem entra na lista | Quando é usado |
|---|---|---|
| 1 | **Humanos** do time sorteado (30% infectados, 70% sobreviventes) | Sempre primeiro |
| 2 | Humanos do outro time | Se o degrau 1 veio vazio (por exemplo, sorteou infectados e todos são fantasmas) |
| 3 | **Bots** sobreviventes | Se não há humano nenhum para mostrar |
| 4 | Bots infectados | Último recurso |

Por isso `stream_camera_infected_chance` não é "30% do tempo nos infectados": é a chance de **começar** por eles. Se todos os infectados estiverem mortos ou em fantasma, a câmera vai para um sobrevivente de qualquer jeito.

As duas últimas linhas evitam repetir: se o sorteado é quem já está na tela, pega o **próximo da lista** (`% count` dá a volta no fim). Com um candidato só, não há outro, e a câmera fica nele por mais uma tomada.

```csharp
// Ilustrativo: a mesma escada em C#
int[] candidates =
    Humans(firstTeam) is { Length: > 0 } a ? a :
    Humans(secondTeam) is { Length: > 0 } b ? b :
    Bots(Team.Survivor) is { Length: > 0 } c ? c :
    Bots(Team.Infected);
```

### Quem segura quem: `IsHolding` e `IsHoldingASurvivor` (linhas 592 a 616)

Novas na `1.6.0`. Com o infectado mostrado por trás, um agarrão é **a mesma cena** vista de dois lugares: atrás de quem segura ou atrás de quem é seguro. Até então a câmera pulava de um para o outro, e quem assistia via a cena duas vezes.

```sourcepawn
bool IsHolding(int holder, int held)
{
    if (holder <= 0 || !IsOnATeam(held) || GetClientTeam(held) != TEAM_SURVIVOR)
        return false;

    for (int property = 0; property < sizeof(g_sHolders); property++)
    {
        if (GetEntPropEnt(held, Prop_Send, g_sHolders[property]) == holder)
            return true;
    }

    return false;
}

bool IsHoldingASurvivor(int client)
{
    for (int survivor = 1; survivor <= MaxClients; survivor++)
    {
        if (IsHolding(client, survivor))
            return true;
    }

    return false;
}
```

| Função | O que responde | Quem usa |
|---|---|---|
| `IsHolding(holder, held)` | `held` é um sobrevivente e uma das cinco propriedades de `g_sHolders` aponta para `holder`? São as mesmas que `IsHeld` lê; aqui importa **quem** segura, não só se alguém segura | `MostInteresting`: quem segura o jogador da tela, e quem é seguro por ele, não é candidato a um corte |
| `IsHoldingASurvivor(client)` | `client` segura algum sobrevivente agora? | `Interest`: quem segura ganha os mesmos 50 de quem é seguro, e a câmera que já está no infectado fica nele enquanto ele segura |

O que isso muda na transmissão: se a câmera está no infectado quando ele agarra, ela **fica** nele; se está em outro jogador, vai para o agarrado ou para quem agarrou, o que valer mais, e não troca entre os dois enquanto o agarrão durar. Depois que ele acaba, os dois voltam a ser jogadores comuns.

### Mudar a câmera: `Watch` (linhas 439 a 445)

```sourcepawn
void Watch(int client, int target, int mode)
{
    SetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY, mode);
    SetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY, target);

    g_bCameraIsBehind[client] = false;
}
```

São duas escritas no jogo e, desde a `1.4.0`, uma anotação do plugin: `g_bCameraIsBehind[client] = false` diz "a câmera acabou de trocar de jogador e ainda não foi posta atrás dele". Quem lê essa anotação é `StayBehind`, na seção seguinte. Todo jogador é uma **entidade** do jogo, com propriedades. As marcadas como `Prop_Send` são as que o servidor **envia ao cliente**: ao mudar `m_iObserverMode` e `m_hObserverTarget` no servidor, o jogo aberto no contêiner recebe os valores novos e passa a desenhar a visão daquele jogador. Não é enviado nenhum comando ao cliente e nada é feito no contêiner.

No revezamento o modo de um sobrevivente vem de `RandomMode()`: terceira pessoa quando o dado de `stream_camera_third_person_chance` dá verdadeiro, primeira pessoa no resto. Num corte para a ação vem de `ActionMode`. Um infectado, o Tank incluído, é sempre em terceira (desde a `1.6.0`; até a `1.5.2`, só o Tank).

## A câmera atrás do jogador: `OnGameFrame` e `StayBehind` (linhas 201 a 211 e 285 a 327)

Novo na versão `1.4.0`. As duas escritas de `Watch` dizem **quem** a conta assiste e em que modo. Em primeira pessoa isso basta: o jogo desenha o que o jogador vê. Em terceira pessoa falta uma coisa: **de que lado** a câmera fica. O jogo a desenha para onde o próprio espectador olha, como quando um espectador de carne e osso gira o mouse em volta do jogador. Ninguém mexe o mouse da conta de transmissão. Sem ajuda, a câmera fica com o último ângulo que teve, muitas vezes olhando para o chão. Foi o que a live de 2026-12-25 mostrou.

A solução é o plugin fazer o papel do mouse: a cada frame do servidor, ele vira a visão da conta para onde o jogador mostrado está olhando.

```sourcepawn
public void OnGameFrame()
{
    if (!g_hEnabled.BoolValue)
        return;

    for (int client = 1; client <= MaxClients; client++)
    {
        if (IsClientInGame(client) && IsBroadcastAccount(client))
            StayBehind(client);
    }
}
```

`OnGameFrame` é um **forward** do SourceMod, como `OnPluginStart`: basta declarar a função com esse nome, e o SourceMod a chama a cada frame do servidor (dezenas de vezes por segundo). É a segunda batida do plugin. O timer de 1 s decide quem é mostrado; esta só cuida do ângulo. Um segundo seria tempo demais para o ângulo: a câmera viraria aos trancos.

| Linha | O que faz |
|---|---|
| `if (!g_hEnabled.BoolValue) return;` | Com `stream_camera_enabled 0`, nada é feito, como no timer |
| `IsClientInGame(client) && IsBroadcastAccount(client)` | A mesma pergunta do timer, agora a cada frame: só a conta de transmissão tem a visão mexida. A visão de nenhum jogador é tocada. A pergunta vai a outro plugin, para cada cliente, a cada frame: o custo foi estimado como muito pequeno e não foi medido ([ponto de atenção 37](../06-pontos-de-atencao.md#37-a-cada-frame-o-plugin-pergunta-a-outro-plugin-quem-é-a-conta-de-transmissão)) |
| `StayBehind(client)` | Põe a câmera atrás do jogador mostrado |

```sourcepawn
// In third person the game draws the camera where the spectator looks, and nobody moves the mouse of a broadcast account: without this the camera keeps the last angle it had, often looking at the ground.
void StayBehind(int client)
{
    if (GetClientTeam(client) != TEAM_SPECTATOR || GetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY) != OBSERVER_THIRD_PERSON)
        return;                                                                  // (1)

    int target = GetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY);
    if (!IsWatchable(target))
        return;                                                                  // (2)

    float eyes[3];
    GetClientEyeAngles(target, eyes);                                            // (3)

    float turn = eyes[YAW] - g_fCameraYaw[client];                               // (4)

    while (turn > HALF_TURN)
        turn -= FULL_TURN;

    while (turn < -HALF_TURN)
        turn += FULL_TURN;                                                       // (5)

    float share = FOLLOW_SPEED * GetGameFrameTime();                             // (6)

    // A camera that has just changed player goes behind the new one at once.
    if (!g_bCameraIsBehind[client] || share > 1.0)
        share = 1.0;                                                             // (7)

    g_fCameraYaw[client] += turn * share;                                        // (8)

    // The angle kept stays within half a turn: without this it would add up every turn the player makes.
    if (g_fCameraYaw[client] > HALF_TURN)
        g_fCameraYaw[client] -= FULL_TURN;
    else if (g_fCameraYaw[client] < -HALF_TURN)
        g_fCameraYaw[client] += FULL_TURN;                                       // (9)

    g_bCameraIsBehind[client] = true;

    float angles[3];
    angles[PITCH] = g_hThirdPersonPitch.FloatValue;
    angles[YAW] = g_fCameraYaw[client];                                          // (10)

    TeleportEntity(client, NULL_VECTOR, angles, NULL_VECTOR);                    // (11)
}
```

(Os números entre parênteses são desta página; no arquivo não há esses comentários. O passo 9 entrou na `1.5.1`, e os dois seguintes ganharam um número a mais.)

| # | O que faz | Por quê |
|---|---|---|
| 1 | Sai se a conta não está nos espectadores ou se o modo não é terceira pessoa | Em primeira pessoa o jogo já desenha pelos olhos do jogador: não há o que virar |
| 2 | Lê quem a conta assiste e sai se ele não pode ser mostrado | Um alvo morto, fantasma ou vazio (-1) não tem para onde olhar. O timer troca de jogador no segundo seguinte |
| 3 | `GetClientEyeAngles` lê para onde o **jogador mostrado** olha | É um vetor de três números: inclinação, giro e uma terceira rotação que aqui não importa |
| 4 | `turn` é quanto falta a câmera girar: o giro do jogador menos o giro que a câmera tem | Só o giro (`YAW`) é copiado. A inclinação do jogador **não**: se ele olha para o chão, a câmera não olha junto |
| 5 | Traz `turn` para a faixa de -180 a 180 graus | Para a câmera virar pelo lado mais curto. O giro vai de -180 a 180: com a câmera em 170 e o jogador em -170, a conta dá -340; somando uma volta, dá 20. São 20 graus para um lado, e não 340 para o outro |
| 6 | `share` é a parte do que falta que a câmera gira **neste frame**: `FOLLOW_SPEED` (4.0) vezes a duração do frame | É o que deixa o movimento suave. Veja a tabela abaixo |
| 7 | Se a câmera acabou de trocar de jogador (`Watch` baixou a anotação), ou se o frame foi longo demais, gira tudo de uma vez | Na troca não há o que suavizar: a câmera estava atrás de outro jogador, e deslizar de um para o outro seria uma volta sem sentido. O `share > 1.0` impede que um frame muito longo faça a câmera passar do ponto |
| 8 | Soma ao giro da câmera a parte calculada | É o passo do movimento suave |
| 9 | Novo na `1.5.1`: traz o giro guardado de volta para a faixa de -180 a 180. Depois, a linha seguinte levanta a anotação `g_bCameraIsBehind` | Sem isso o giro guardado somava cada volta que o jogador dava e nunca voltava. Nada de errado se via na imagem, mas os dois `while` do passo 5 rodavam uma vez a mais por volta acumulada, a cada frame. Com a anotação levantada, o movimento é suave até a próxima troca |
| 10 | Monta o ângulo: a inclinação vem da ConVar `stream_camera_third_person_pitch`, o giro é o da câmera | No Source, inclinação **positiva** olha para **baixo**: o padrão `10` olha 10 graus para baixo, por cima do ombro do jogador. A terceira posição fica em zero (um vetor novo em SourcePawn nasce zerado) |
| 11 | `TeleportEntity` com `NULL_VECTOR` na posição e na velocidade | `NULL_VECTOR` é "não mexa nisto". Só o ângulo de visão da conta muda; ela não sai do lugar |

**O movimento suave, em números.** A câmera não copia o giro do jogador: a cada frame ela anda uma parte do que falta. Com um frame de 1/30 de segundo, a parte é 4.0 × 1/30 ≈ 13%. Se o jogador vira 90 graus de uma vez:

| Frame | Faltava | A câmera gira | Fica faltando |
|---|---|---|---|
| 1 | 90° | 12° | 78° |
| 2 | 78° | 10,4° | 67,6° |
| 3 | 67,6° | 9° | 58,6° |
| 15 (meio segundo) | — | — | cerca de 11° |
| 30 (um segundo) | — | — | cerca de 1° |

A câmera anda rápido no começo e devagar no fim, e nunca passa do ponto. Um movimento curto e nervoso do mouse quase não aparece: antes de a câmera ir, o jogador já voltou. É o que o comentário de `FOLLOW_SPEED` diz. Como a parte é proporcional à duração do frame, o resultado é quase o mesmo num servidor com mais frames por segundo (leitura do código; a conta acima não foi medida num servidor).

Duas variáveis guardam o estado, uma posição por slot:

| Variável | O que guarda | Quem escreve |
|---|---|---|
| `g_fCameraYaw[client]` | O giro que a câmera da conta tem agora (desde a `1.5.1`, sempre entre -180 e 180) | `StayBehind`, a cada frame |
| `g_bCameraIsBehind[client]` | "A câmera já foi posta atrás do jogador atual?" | `Watch` baixa (a cada troca); `StayBehind` levanta |

O que foi visto e o que não foi:

| Situação | Estado |
|---|---|
| Servidor local com bots, um jogador de verdade no lugar da conta de transmissão, jogo puro e ZoneMod | Testado em 2026-12-25: a câmera ficou atrás do jogador, na inclinação configurada |
| Os bots atravessando o primeiro mapa de Dark Carnival, com a câmera em terceira pessoa atrás do jogador | Testado em 2026-12-25, junto com a conferência das partes do mapa (abaixo) |
| Em produção, com a conta vinda do contêiner | Visto num teste de 2026-12-25 (13:19 a 13:31), com um jogador de verdade, por alguns minutos: a câmera em terceira pessoa ficou atrás do jogador. No segundo teste do dia (15:22 a 15:36), com a `1.5.0` no servidor de jogo: atrás do jogador, olhando para a frente, 10° para baixo |
| O giro guardado depois de muitas voltas (`1.5.1`) | Testado em 2026-12-25 num servidor local com bots: o bot mostrado foi girado 24 vezes, 100° de cada vez (mais de seis voltas inteiras). Depois de cada giro, o giro guardado estava dentro de ±180 e era igual ao ângulo de visão do bot, com os 10° para baixo. Em produção: **não visto** |
| Numa partida inteira, e com um Tank na imagem | **Não visto** |

> ⚠️ **Partes do mapa faltando em terceira pessoa: uma hipótese.** Na live de 2026-12-25, em terceira pessoa, partes do mapa apareceram sem ser desenhadas. Com a câmera nova isso **não foi reproduzido**: no teste local, com os bots atravessando o primeiro mapa de Dark Carnival, inclusive o motel, foram tirados 50 pares de imagens com o jogo pausado, cada par com o jogo escondendo as áreas como sempre faz e depois com todas as áreas desenhadas (`r_portalsopenall 1`). Nenhum par mostrou diferença. A causa provável na live é o ângulo solto da câmera antiga, que via áreas que o jogador mostrado não vê, e que o jogo por isso não desenhava. Isso **não foi provado**. Os dois testes em produção de 2026-12-25, cada um com um jogador e alguns minutos, não bastaram para conferir: continua por ver numa partida de verdade ([Pontos de atenção](../06-pontos-de-atencao.md)).

## O painel do ready-up

Novo na versão `1.4.0`. Nos modos de partida, antes de cada rodada, os jogadores dizem que estão prontos (o **ready-up**). Enquanto isso, o plugin `readyup` mostra a todos um painel com a lista de quem está pronto. Para um jogador, é útil. Para a transmissão, ele cobria a esquerda da imagem: foi outro defeito visto na live de 2026-12-25.

```sourcepawn
// no timer, a cada segundo:
// An older ready-up plugin has the same name and no way to hide its panel.
if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available && IsInReady())
    ToggleReadyPanel(false, client);
```

| Trecho | O que faz |
|---|---|
| `g_hHideReadyPanel.BoolValue` | A ConVar `stream_camera_hide_ready_panel`. Com `0`, o plugin não mexe no painel |
| `g_bReadyUpIsAvailable` | "O plugin `readyup` está carregado?" Mantida por `OnAllPluginsLoaded`, `OnLibraryAdded` e `OnLibraryRemoved`, como as outras duas bibliotecas opcionais |
| `GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available` | Novo na `1.5.1`. Pergunta ao SourceMod se a função `ToggleReadyPanel` existe de verdade. Um plugin de ready-up mais antigo registra a mesma biblioteca `readyup` **sem** ela: `g_bReadyUpIsAvailable` ficava verdadeiro e a chamada falhava |
| `IsInReady()` | Função do `readyup`: "o jogo está esperando os jogadores ficarem prontos?" |
| `ToggleReadyPanel(false, client)` | Função do `readyup`: esconde (`false`) o painel de **um** cliente. Sem o segundo argumento ela valeria para todos; com ele, só a conta de transmissão deixa de ver o painel |

A ordem do `&&` importa, pelo mesmo motivo de `IsBroadcastAccount`: `IsInReady` e `ToggleReadyPanel` são funções de **outro plugin**. Se `g_bReadyUpIsAvailable` é falso, a avaliação para ali e nenhuma das duas é chamada. Fora de um modo de partida (o jogo puro) não há `readyup`, e a linha não faz nada.

A terceira condição entrou na `1.5.1`, depois de uma revisão de código. Com um plugin de ready-up mais antigo, que tem o mesmo nome e não tem `ToggleReadyPanel`, a chamada falhava a cada segundo durante o ready-up. A linha fica **antes** de `Direct` no laço do timer: com o erro, a câmera também deixava de trocar de jogador. Agora, sem a função, a linha não faz nada: o painel aparece, e o resto funciona.

O pedido é repetido a cada segundo enquanto o ready-up dura, como o do painel de boas-vindas. O plugin nunca pede o contrário (`ToggleReadyPanel(true, ...)`): com a ConVar em `0`, ele só deixa de esconder.

O contrato dessas duas funções está em `readyup.inc`, copiado como é para a pasta `include` (os autores estão na tabela do começo da página). Testado em 2026-12-25 num servidor local em ZoneMod, com um jogador de verdade no lugar da conta: o painel apareceu com a ConVar em `0` e sumiu com ela em `1`. Em produção, com a conta vinda do contêiner: o painel ficou escondido no teste de 2026-12-25 (13:19 a 13:31), com um jogador de verdade, por alguns minutos, e de novo no segundo teste do dia (15:22 a 15:36). A conferência da `1.5.1` foi testada no mesmo dia num servidor local em ZoneMod: a função foi encontrada, o painel ficou escondido com a ConVar em `1` e apareceu com `0`, e não houve erro do plugin no log de erros do SourceMod. Um servidor com o plugin de ready-up antigo **não foi testado**.

## Caster e reconexão

No ZoneMod existe o `caster_system`, o plugin por trás do `!cast`. Um **caster** é um espectador com tratamento especial: o `sm_kickspecs` (a votação para tirar os espectadores) não o expulsa, e o servidor deixa os *addons* dele carregarem. A conta de transmissão é exatamente esse tipo de espectador.

```sourcepawn
// no timer, a cada segundo:
bool isIn = g_fActiveSince[client] > 0.0 && now - g_fActiveSince[client] >= CASTER_DELAY;

if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && isIn && !IsClientCaster(client))
    ServerCommand("sm_caster #%d", GetClientUserId(client));

// quando o caster_system avisa que registrou alguém:
public void OnCasterRegistered(int client)
{
    if (g_hEnabled.BoolValue && g_hCaster.BoolValue && IsBroadcastAccount(client))
        ReconnectClient(client);
}
```

| Trecho | O que faz |
|---|---|
| `isIn` | Novo na `1.5.2`: o jogo da conta está ativo há pelo menos `CASTER_DELAY` (10 s). Sem isso, nada de registro neste segundo |
| `IsClientCaster(client)` | Função do `caster_system`: "este cliente já é caster?" |
| `ServerCommand("sm_caster #%d", userid)` | Executa `sm_caster` **como o console do servidor**. `#123` é o jeito do SourceMod de apontar um jogador pelo userid. O comando é de admin, mas o console pode tudo. Ele entra na fila de comandos e roda logo depois, não dentro desta linha |
| `OnCasterRegistered` | Um **forward**: um evento que o `caster_system` dispara e que qualquer plugin recebe só por declarar uma função pública com esse nome. É o equivalente a assinar um evento em C#, sem a linha do `+=` |
| `ReconnectClient(client)` | Manda o cliente sair e entrar de novo |

Por que reconectar: o servidor decide se um cliente pode usar addons **no momento em que ele conecta**. A conta só vira caster depois de já estar dentro, então precisa entrar de novo para a decisão ser refeita.

```mermaid
sequenceDiagram
    participant C as Conta de transmissão
    participant SC as l4d2_stream_camera
    participant CS as caster_system
    C->>SC: entra no servidor (Steam confirma a conta)
    C->>SC: player_activate: o jogo dela terminou de entrar
    Note over SC: espera 10 s (CASTER_DELAY), desde a 1.5.2
    SC->>CS: IsClientCaster? → não
    SC->>CS: sm_caster (pelo console do servidor)
    CS->>CS: guarda o SteamID na lista de casters
    CS-->>SC: OnCasterRegistered
    SC->>C: ReconnectClient
    C->>SC: entra de novo
    C->>SC: player_activate, e mais 10 s
    SC->>CS: IsClientCaster? → sim
    Note over SC,CS: nenhum sm_caster novo, nenhuma reconexão nova
```

A reconexão acontece **uma vez por registro**: a lista de casters é guardada por SteamID e sobrevive à reconexão, então na volta `IsClientCaster` já responde "sim". Pelo código, se a lista for esvaziada (o comando `sm_resetcasters`, ou o `caster_system` ser recarregado), a conta é registrada e reconectada de novo.

O registro e a reconexão foram testados num servidor local em ZoneMod, com a conta real entrando a partir do contêiner. O carregamento dos addons depois da reconexão não foi testado nesse servidor local. **Foi visto em produção em 2026-12-25**, em ZoneMod, com um jogador: três addons carregaram, e a conta não foi recusada nem expulsa ([o registro](../05-testes/01-o-que-foi-testado.md#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)). Outros modos de partida não foram testados.

### A espera antes do registro (`1.5.2`)

Até a `1.5.1`, o timer registrava a conta como caster no primeiro segundo em que `IsClientInGame` era verdade. O problema: para o servidor, um cliente está "no jogo" **enquanto o jogo dele ainda carrega o mapa**. Numa partida nova (o modo de partida acabou de ser carregado, e a lista de casters está vazia), a conta era mandada entrar de novo no meio do primeiro carregamento. Na noite de 2026-12-25 isso apareceu de dois jeitos em produção:

| O que se viu | Como |
|---|---|
| A transmissão inteira com o mundo preto | Depois da segunda entrada, o servidor lista a conta como ativa cerca de 15 s antes de o jogo desenhar a partida. Os comandos de abertura do programa, que definem de novo o modo de vídeo, chegavam nesses segundos |
| O jogo parado 3 minutos na tela de carregamento | Com o programa já esperando o jogo desenhar, o jogo não saiu do carregamento; o programa desistiu e o abriu de novo |

A história inteira, com as três correções do programa que vieram antes, está no [Caso 20](../04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) do Runbook e em [Cliente do jogo](03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha). A `1.5.2` (pull request #19) é a correção de raiz, e são três trechos:

```sourcepawn
float g_fActiveSince[MAXPLAYERS + 1];

void PlayerActivate_Event(Event event, const char[] name, bool dontBroadcast)
{
    int client = GetClientOfUserId(event.GetInt("userid"));

    if (client > 0)
        g_fActiveSince[client] = GetEngineTime();
}

public void OnClientDisconnect(int client)
{
    g_fInterest[client] = 0.0;
    g_bWasGhost[client] = false;
    g_fActiveSince[client] = 0.0;
}
```

| Trecho | O que faz |
|---|---|
| `g_fActiveSince` | Uma hora por slot: quando o jogo daquele cliente ficou ativo. Zero quer dizer "ainda não ficou" |
| `player_activate` | Um evento do motor do jogo, disparado quando o jogo do cliente termina de entrar no servidor. É diferente de `IsClientInGame`, que já é verdade antes |
| `GetClientOfUserId(event.GetInt("userid"))` | O evento traz o `userid`; a função o troca pelo slot. Devolve 0 se o jogador já saiu, daí o `client > 0` |
| `OnClientDisconnect` | Zera a hora quando o cliente sai. Como a reentrada é uma saída e uma entrada, a conta espera os 10 s **de novo** na volta; aí ela já é caster, e nada é pedido |
| `isIn`, no timer | A hora existe, e já se passaram `CASTER_DELAY` segundos desde ela |

**Visto em produção, em duas rodadas seguidas, na noite de 2026-12-25**, as duas com uma partida nova e o jogo aberto do zero. A primeira, das 22:29 às 22:33:

| Hora | O que aconteceu |
|---|---|
| 22:30:05 | A primeira entrada da conta fica ativa, **com imagem** |
| 22:30:14 | Cerca de 10 s depois, o plugin a registra como caster, e ela é mandada entrar de novo |
| 22:30:30 | Ativa de novo; a imagem fica preta por 14 s |
| 22:30:44 | A imagem chega |
| 22:31:24 | O programa começa a transmissão e envia os comandos de abertura. A imagem continua |

A segunda, das 22:34 às 22:38:

| Hora | O que aconteceu |
|---|---|
| 22:34:56 | A primeira entrada da conta fica ativa, **com imagem** |
| 22:35:05 | O plugin a registra como caster, e ela é mandada entrar de novo |
| 22:35:21 | Ativa de novo; a imagem ainda está preta |
| 22:35:37 | A imagem chega, 16 s depois |
| 22:36:00 | O programa começa a transmissão. A imagem continua até o fim da observação (22:38:02) |

Foram **duas de duas**, com um jogador. Nas duas, a reentrada manteve o número da conta na lista de jogadores do servidor. Não testado: uma partida inteira com 8 jogadores, e outros modos de partida.

O que a espera custa: numa partida nova, a transmissão começa mais tarde, porque a conta entra, espera 10 s, entra de novo, e só então o programa espera o jogo desenhar. Nessas duas rodadas, a transmissão foi criada 1 min 51 s e 1 min 36 s depois de o jogo ser aberto.

## Compilar e instalar

O servidor não lê o `.sp`: lê o `.smx`, gerado pelo compilador `spcomp`. O repositório guarda os dois, e a regra é que **o `.smx` do repositório seja o resultado do `.sp` do repositório**. Os scripts cuidam disso:

| Comando | O que faz |
|---|---|
| `bash plugins/build.sh` | Compila e grava o `.smx` em `plugins/left4dead2/addons/sourcemod/plugins` |
| `bash plugins/build.sh --check` | Compila numa pasta temporária e **falha** se o resultado for diferente do `.smx` que está no repositório. É o que as [pipelines](../04-operacao/05-pipelines.md) rodam: o workflow Plugins, no GitHub, e o pipeline do Azure que libera a entrega aos servidores de jogo |
| `plugins\build.ps1` e `plugins\build.ps1 -Check` | O mesmo, no PowerShell |

Três cuidados dos scripts para o resultado sair igual, byte a byte, em qualquer máquina:

| Cuidado | Como |
|---|---|
| Versão fixa do compilador | Esperam o SourceMod `1.12.0.7260`; com outra versão avisam, e no `--check` falham |
| Data e hora fora do arquivo | Passam `__DATE__="reproducible"` e `__TIME__="build"`, no lugar da data e da hora reais que o compilador gravaria |
| Mesma pasta de trabalho | Copiam o fonte e os includes para uma pasta temporária e compilam de lá, com caminhos relativos |

Antes de gerar o `.smx` há um primeiro passe com `--syntax-only -E`, em que **aviso vira erro**: o plugin não compila com avisos. A pipeline compila no Linux; se o `.smx` gerado no Windows não bater, compile no Linux (WSL) antes do commit. O `.smx` da `1.5.2` que está no repositório foi compilado com o `spcomp64` 1.12.0.7260 do Linux, como os da `1.5.0` e da `1.5.1`, e a conferência do workflow Plugins passou.

Os includes que os scripts copiam são os três da pasta `include`. Dois são de outros autores, copiados como são (a tabela está no [começo da página](#plugin-da-câmera-l4d2_stream_camera)): sem o `readyup.inc`, o plugin não compila desde a `1.4.0`, mesmo que o servidor onde ele vai rodar não tenha o `readyup.smx`.

Para instalar:

1. Copie o conteúdo de `plugins/left4dead2` sobre a pasta `left4dead2` do servidor de jogo.
2. Acrescente `exec stream_camera.cfg` no fim do `cfg/server.cfg`.
3. Os modos de partida descarregam todo plugin que não está na lista deles. No `l4d2-zone-server`, a linha `sm plugins load l4d2_stream_camera.smx` está em `cfg/cfgogl/zonemod/shared_plugins.cfg` e em `cfg/cfgogl/neomod/shared_plugins.cfg` desde 2026-12-23.

Nos servidores da comunidade ninguém copia a pasta à mão: desde 2026-12-24 o pipeline do `l4d2-zone-server` tem um passo que instala este plugin a partir deste repositório. A versão `1.2.0` chegou à `main` nesse dia (pull request #2), e a `1.3.0`, sem o `!cam`, depois dela (pull request #5); o pipeline do `l4d2-zone-server` a entregou aos servidores de jogo no mesmo dia. Um servidor carrega a versão nova na troca de mapa seguinte à entrega, e as ConVars antigas, as três do `!cam`, continuam aparecendo na lista até o servidor reiniciar. Uma mudança posterior só chega aos servidores quando aquele pipeline roda de novo (push na branch padrão dele, *release* do site ou execução manual): um commit só de `plugins/` aqui não constrói imagem, e sem imagem nova a máquina que transmite não muda. **Desde 2026-12-26 esse pipeline roda sozinho quando o plugin muda aqui**: o `deploy/azure-pipelines.yml` deste repositório roda quando um `.smx` versionado muda na `main` (o gatilho é a pasta `plugins/left4dead2/addons/sourcemod/plugins`; nunca num pull request, nem por uma mudança só no fonte ou no `.cfg`), e o pipeline do `l4d2-zone-server` o escuta, como já escutava as *releases* do site. No começo esse pipeline não tinha nada para construir, e o outro baixava a ponta da `main`. Agora ele roda a conferência do workflow Plugins (`plugins/sourcemod.sh` e `build.sh --check`), o pipeline do `l4d2-zone-server` só começa quando ela passa, e os plugins saem do commit conferido: um `.smx` que não é o resultado do fonte não chega aos servidores ([Pipelines](../04-operacao/05-pipelines.md#a-mesma-conferência-no-azure-deployazure-pipelinesyml)). O disparo foi visto com uma execução manual do pipeline, quando ele ainda não conferia nada, e disparou o outro sozinho; por um commit de verdade em `plugins/` ainda não foi visto. A conferência foi rodada à mão, num disco Linux (passa com o repositório como está; falha com um `.smx` alterado e com um `.smx` sem fonte); no Azure ela ainda não rodou. Cada entrega reinicia os servidores de jogo.

> 📝 **A `1.4.0` e a `1.5.0` fizeram o caminho inteiro em 2026-12-25.** A `1.4.0` chegou à `main` deste repositório nesse dia (pull request #8) e aos servidores de jogo na tarde do mesmo dia; depois veio a `1.5.0` (pull request #9), e o servidor de produção a carregou (visto em `sm plugins list`). As quatro ConVars novas valem com os padrões (`10`, `1`, `1` e `4`) mesmo que ninguém mexa no `stream_camera.cfg`. No ZoneMod o `readyup` já vem carregado: foi assim no teste local. Num teste em produção do mesmo dia (13:19 a 13:31, um jogador de verdade, alguns minutos), a câmera em terceira pessoa atrás do jogador e o painel do ready-up escondido **foram vistos**; o enquadramento do Tank e as escolhas do diretor, **não** ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste em produção, das 15:22 às 15:36, o servidor de jogo tinha a `1.5.0`, e uma escolha do diretor foi vista: a câmera foi para o jogador que atirava ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). Até a tarde desse dia, a `1.5.1` só tinha sido testada num servidor local.

> 📝 **A `1.5.2` fez o caminho inteiro na noite de 2026-12-25, e um passo dele foi à mão.** O pull request #19 entrou na `main`; o workflow Plugins conferiu o `.smx`; e o plugin só chegou aos servidores de jogo porque o pipeline do repositório do servidor de jogo foi **começado à mão** logo depois do merge. As duas partidas novas da prova, das 22:29 e das 22:34, já rodaram com ele.

**O que fica com uma pessoa, a cada mudança do plugin:**

| Passo | Como | Por quê |
|---|---|---|
| 1. Fazer o pipeline do repositório do servidor de jogo rodar | Desde 2026-12-26, sozinho: um merge na `main` que muda um `.smx` versionado roda o pipeline deste repositório, que confere os `.smx` contra os fontes, e o do servidor de jogo o escuta e começa se a conferência passar. Também roda num push na branch padrão dele, numa *release* do site ou numa execução manual | Na noite de 2026-12-25 este passo ainda era à mão. Não foi preciso token nenhum: os dois pipelines ficam no mesmo projeto, e um escuta o outro |
| 2. Carregar o modo de partida de novo, se havia uma partida em andamento | No servidor de jogo, pelo comando de sempre do modo de partida | Uma partida em andamento continua com o plugin antigo até o modo de partida ser carregado de novo |
| 3. Conferir a versão no servidor de jogo | `sm plugins list`, no console do servidor, com um modo de partida carregado: a linha do `l4d2_stream_camera` mostra a versão | É a única prova de que o servidor carregou o plugin novo. A versão no repositório não diz nada sobre o servidor |

Esses três passos estão também na lista do Runbook ([O que ainda é feito à mão](../04-operacao/04-runbook.md#o-que-ainda-é-feito-à-mão)).

## E se...?

| Pergunta | Resposta |
|---|---|
| ...a conta de transmissão apertar uma tecla e mudar de câmera? | Não há ninguém no teclado do contêiner. Mas se o modo ou o alvo mudarem por qualquer motivo, o segundo seguinte nota (`IsDirectedMode` ou `IsWatchable` falham) e sorteia de novo |
| ...um jogador quiser escolher quem a transmissão mostra? | Não há como. O comando `!cam`, que fazia isso, foi removido na versão `1.3.0`. Escolher a câmera pelo site, por quem assiste, é uma ideia que não foi construída |
| ...o jogador mostrado morrer? | `IsWatchable` falha e a câmera troca no segundo seguinte, sem esperar o tempo acabar |
| ...`min_seconds` for maior que `max_seconds`? | O plugin não confere. As duas têm mínimo de 3 s, mas nada obriga uma a ser menor que a outra |
| ...o `caster_system` não existir (fora de um modo de partida)? | A conta não é registrada nem reconectada; o resto funciona igual |
| ...o servidor de jogo ainda estiver com um plugin anterior à `1.5.2`? | Numa partida nova, a conta é mandada entrar de novo enquanto ainda carrega o mapa. Com o programa da noite de 2026-12-25, o que se viu foi o jogo parado 3 minutos na tela de carregamento, até o programa abri-lo de novo; com um programa anterior, a transmissão saía preta. Confira com `sm plugins list` |
| ...o plugin for carregado com a conta **já dentro** do servidor? | Pelo código, `g_fActiveSince` dela está em zero, porque o evento `player_activate` já passou: a conta não é registrada como caster até entrar de novo, numa troca de mapa por exemplo. Leitura do código, **não testado** |
| ...eu quiser mudar os 10 s? | `CASTER_DELAY` é uma constante do código, não uma ConVar: mudar pede compilar o plugin de novo. Só o valor `10.0` foi visto |
| ...o `l4d2_broadcast_accounts` for descarregado? | `OnLibraryRemoved` desliga a variável, nenhum cliente é mais conta de transmissão, e o plugin deixa de agir |
| ...a conta entrar num time (alguém a mover com um comando de admin)? | Em até 1 s o plugin a devolve aos espectadores |
| ...o Tank ficar vivo por vários minutos? | Com o diretor, a câmera fica nele enquanto ele for a ação e sai para um sobrevivente que caiu ou, ao fim de cada plano de 15 a 30 s, para outro jogador que esteja na ação; depois volta. Com `stream_camera_director 0`, alterna como até a `1.4.0`: depois dos 20 s iniciais, a cada troca, 50% de chance de voltar ao Tank |
| ...eu não quiser o foco no Tank? | `stream_camera_tank_seconds 0` e `stream_camera_tank_chance 0` tiram o foco e o dado. Com o diretor ligado, o Tank de um jogador ainda é ação enquanto vive; para ele ser um infectado como os outros no sorteio, desligue também o diretor |
| ...o jogador mostrado em terceira pessoa der meia-volta? | A câmera vai atrás dele pelo lado mais curto, rápido no começo e devagar no fim: em cerca de um segundo está de novo às costas dele (`1.4.0`) |
| ...o jogador mostrado olhar para o chão ou para o céu? | A câmera não acompanha: só o giro é copiado. A inclinação é sempre a de `stream_camera_third_person_pitch` (`1.4.0`) |
| ...eu puser `stream_camera_third_person_pitch 0`? | A câmera olha reto para a frente, na altura do jogador. Um valor negativo olha para cima. Só o padrão `10` foi experimentado; outros valores **não foram testados** |
| ...o jogo trocar o alvo da câmera por conta própria, sem passar por `Watch`? | A anotação `g_bCameraIsBehind` continua levantada: a câmera desliza até as costas do alvo novo, em cerca de um segundo, em vez de ir de uma vez. Leitura do código, não testado |
| ...o servidor não tiver o `readyup` (o jogo puro)? | `g_bReadyUpIsAvailable` é falso e a linha do painel não faz nada. O resto funciona igual (`1.4.0`) |
| ...o servidor tiver um plugin de ready-up mais antigo, sem `ToggleReadyPanel`? | Desde a `1.5.1`, a linha do painel não faz nada: o painel aparece, e a câmera troca normalmente. Até a `1.5.0`, a chamada falhava a cada segundo durante o ready-up, e a câmera deixava de trocar. Leitura do código: com um plugin antigo de verdade, **não testado** |
| ...um jogador em fantasma for movido para os sobreviventes (troca de lados, ou um admin)? | Desde a `1.5.1`, nada: o interesse de quem "acabou de tomar um corpo" só vai para quem está no time dos infectados. Até a `1.5.0`, ele ganhava 60 pontos e a câmera cortava para ele, parado na sala segura |
| ...eu quiser ver o painel do ready-up na transmissão? | `stream_camera_hide_ready_panel 0`: o plugin deixa de escondê-lo (`1.4.0`) |
| ...a câmera estiver em primeira pessoa? | `StayBehind` sai na primeira linha: o jogo já desenha pelos olhos do jogador, e a inclinação da ConVar não é usada |
| ...eu quiser a câmera como era antes do diretor? | `stream_camera_director 0`: ficam o foco no Tank e o revezamento. O interesse continua sendo contado, só não é usado (`1.5.0`) |
| ...a câmera cortar demais? | Aumente `stream_camera_action_seconds`: nenhum corte para a ação acontece antes desse tempo no jogador (`1.5.0`) |
| ...dois ataques acontecerem ao mesmo tempo? | A câmera fica no que começou, até o outro valer 1,5 vez mais ou o plano acabar; depois vai para o outro. Ela não mostra os dois: não há câmera livre (`1.5.0`) |
| ...um ataque começar um segundo depois de um corte? | Ele só aparece quando o plano atual completar 6 s. Se o ataque acabar antes, não aparece (`1.5.0`; eram 4 s até a `1.5.2`) |
| ...o servidor ainda estiver com a `1.3.0`? | As quatro ConVars novas não existem lá: em terceira pessoa a câmera fica com o último ângulo que teve, o painel do ready-up aparece, e não há diretor, só o foco no Tank e o sorteio. Foi assim na primeira live de verdade, na manhã de 2026-12-25; desde a tarde desse dia os servidores de jogo receberam a `1.4.0` e depois a `1.5.0` |

## 🧪 Experimente

Num servidor de jogo de teste com o plugin, o `l4d2_broadcast_accounts` e uma conta de transmissão conectada. Os comandos são do console do servidor (ou por rcon):

1. Confira que os dois plugins estão rodando:

   ```text
   sm plugins list
   ```

2. Veja as ConVars e os valores atuais:

   ```text
   sm_cvar stream_camera_min_seconds
   sm_cvar stream_camera_max_seconds
   ```

3. Faça a câmera trocar rápido e observe a tela da conta (ou a live):

   ```text
   sm_cvar stream_camera_min_seconds 3
   sm_cvar stream_camera_max_seconds 5
   ```

4. Só infectados primeiro, sempre em terceira pessoa:

   ```text
   sm_cvar stream_camera_infected_chance 100
   sm_cvar stream_camera_third_person_chance 100
   ```

5. Com a versão `1.4.0`, deixe a câmera sempre em terceira pessoa (o passo 4) e mude a inclinação. Olhe a tela da conta a cada valor:

   ```text
   sm_cvar stream_camera_third_person_pitch 0
   sm_cvar stream_camera_third_person_pitch 30
   sm_cvar stream_camera_third_person_pitch 10
   ```

6. Com a versão `1.4.0`, num modo de partida, durante o ready-up, mostre e esconda o painel na tela da conta:

   ```text
   sm_cvar stream_camera_hide_ready_panel 0
   sm_cvar stream_camera_hide_ready_panel 1
   ```

7. Com a versão `1.5.0`, compare a câmera com e sem o diretor durante um ataque:

   ```text
   sm_cvar stream_camera_director 0
   sm_cvar stream_camera_director 1
   ```

8. No repositório, confira que o `.smx` corresponde ao fonte (precisa do `spcomp` 1.12.0.7260):

   ```bash
   bash plugins/build.sh --check
   ```

## ✅ Autoavaliação

1. Por que o plugin confere tudo a cada segundo, em vez de reagir a eventos como "o jogador morreu"?
   <details><summary>Resposta</summary>Os eventos só somam interesse aos jogadores; a decisão da câmera fica no timer, porque assim não há estado da câmera para ficar errado. Qualquer coisa que tire a conta dos espectadores ou mude a câmera dela (outro plugin, a troca de mapa, o próprio jogo) é consertada no segundo seguinte, sem o plugin precisar conhecer cada caso.</details>

2. `stream_camera_infected_chance` está em 30. A câmera passa 30% do tempo nos infectados?
   <details><summary>Resposta</summary>Não necessariamente. 30% é a chance de o sorteio <strong>começar</strong> pelos infectados. Se nenhum infectado humano puder ser mostrado (mortos ou em fantasma), a busca desce para os sobreviventes. E o tempo de cada tomada é sorteado à parte.</details>

3. Como o plugin nota que o Tank é novo, se não há evento ligado ao nascimento dele?
   <details><summary>Resposta</summary>A cada segundo, <code>LivingTank()</code> devolve o jogador que é o Tank vivo, e o plugin compara o userid dele com o guardado em <code>g_iTankUserId</code>. Quando muda (o Tank nasceu, morreu ou passou para outro jogador), o prazo <code>g_fTankUntil</code> recomeça. Guarda-se o userid, único por conexão, e não o slot (índice de 1 a <code>MaxClients</code>), que outro jogador pode ocupar depois.</details>

4. O que impede a conta de ser reconectada em laço, já que o timer roda a cada segundo?
   <details><summary>Resposta</summary>O timer só manda <code>sm_caster</code> quando <code>IsClientCaster</code> responde "não". Depois do primeiro registro o SteamID fica na lista do <code>caster_system</code>, que sobrevive à reconexão; na volta a resposta é "sim", não há comando novo e o forward <code>OnCasterRegistered</code> não dispara de novo.</details>

5. Como a câmera muda no jogo que roda dentro do contêiner, se o plugin está no servidor de jogo?
   <details><summary>Resposta</summary>O plugin escreve duas propriedades da entidade do espectador, <code>m_iObserverMode</code> e <code>m_hObserverTarget</code>. Elas são propriedades de rede (<code>Prop_Send</code>): o servidor as envia ao cliente, e o jogo passa a desenhar a visão daquele jogador. Nada é feito no contêiner.</details>

6. O que foi testado e o que não foi, na parte de caster?
   <details><summary>Resposta</summary>Testado: registro como caster e reconexão, em servidor local no ZoneMod, com a conta real vinda do contêiner. O carregamento dos addons depois da reconexão não foi testado nesse servidor local; foi visto em produção em 2026-12-25, em ZoneMod, com um jogador e três addons. A espera de 10 s da <code>1.5.2</code> foi vista em produção na noite desse dia, em duas partidas novas seguidas. Outros modos de partida, não.</details>

7. Um jogador do servidor consegue escolher quem a transmissão mostra?
   <details><summary>Resposta</summary>Não. O comando <code>!cam</code>, que fazia isso, foi removido na versão <code>1.3.0</code>: o dono do projeto nunca quis que os jogadores do servidor de jogo conduzissem a câmera da transmissão. Escolher a câmera pelo site, por quem assiste, é uma ideia que não foi construída.</details>

8. Por que, em terceira pessoa, a câmera da conta de transmissão olhava para o chão, e o que a versão `1.4.0` faz a respeito?
   <details><summary>Resposta</summary>Em terceira pessoa o jogo desenha a câmera para onde o próprio espectador olha, e ninguém mexe o mouse da conta de transmissão: ela ficava com o último ângulo que teve. A <code>1.4.0</code> faz o papel do mouse. A cada frame do servidor (<code>OnGameFrame</code>), <code>StayBehind</code> lê para onde o jogador mostrado olha e vira a visão da conta para lá, com a inclinação fixa de <code>stream_camera_third_person_pitch</code>.</details>

9. Por que o ângulo da câmera é cuidado a cada frame, e a escolha do jogador só a cada segundo?
   <details><summary>Resposta</summary>Quem é mostrado muda poucas vezes por minuto: um segundo de demora não se nota. O ângulo muda o tempo todo, com o mouse do jogador: corrigido uma vez por segundo, a câmera viraria aos trancos. Por isso o timer decide o jogador e o <code>OnGameFrame</code> só cuida do giro.</details>

10. A câmera está em 170 graus e o jogador mostrado vira para -170. Quantos graus a câmera gira, e para que servem os dois <code>while</code>?
    <details><summary>Resposta</summary>20 graus. A conta direta dá -340; os dois <code>while</code> trazem a diferença para a faixa de -180 a 180 (somando ou tirando uma volta inteira), para a câmera virar pelo lado mais curto.</details>

11. O que acontece com o ângulo no frame seguinte a uma troca de jogador, e por quê?
    <details><summary>Resposta</summary><code>Watch</code> baixa a anotação <code>g_bCameraIsBehind</code>. No frame seguinte, <code>StayBehind</code> vê a anotação baixa e gira tudo o que falta de uma vez (<code>share = 1.0</code>), em vez de uma parte. A câmera estava atrás de outro jogador: deslizar de um para o outro seria uma volta sem sentido.</details>

12. A linha do painel do ready-up chama duas funções de outro plugin. O que impede um erro quando esse plugin não está carregado?
    <details><summary>Resposta</summary>A ordem do <code>&amp;&amp;</code>: <code>g_bReadyUpIsAvailable</code> vem antes de <code>IsInReady()</code>. Se a biblioteca <code>readyup</code> não existe, a avaliação para ali e nenhuma das duas funções é chamada. Desde a <code>1.5.1</code> há mais uma guarda, <code>GetFeatureStatus</code>, para o plugin de ready-up mais antigo, que existe com esse nome e não tem <code>ToggleReadyPanel</code>. O include está entre <code>#undef REQUIRE_PLUGIN</code> e <code>#define REQUIRE_PLUGIN</code>, o que deixa o plugin carregar sem ela.</details>

13. O que da versão <code>1.4.0</code> foi testado, e o que não foi?
    <details><summary>Resposta</summary>Testado em 2026-12-25, num servidor local com bots e um jogador de verdade no lugar da conta, no jogo puro e em ZoneMod: a câmera atrás do jogador na inclinação configurada, e o painel do ready-up aparecendo com a ConVar em 0 e sumindo com ela em 1. Visto depois em produção, num teste do mesmo dia com um jogador de verdade, por alguns minutos: a câmera em terceira pessoa atrás do jogador e o painel do ready-up escondido. Não visto: uma partida inteira e o enquadramento do Tank. E a causa das partes do mapa que faltaram em terceira pessoa na live é só uma hipótese: não foi reproduzida com a câmera nova.</details>

14. A câmera está num sobrevivente há 1 s, em primeira pessoa, e um Hunter pula em **outro** sobrevivente. O que a transmissão mostra?
    <details><summary>Resposta</summary>Por mais 5 s, o mesmo sobrevivente: nenhuma ação tira a câmera de um jogador antes de <code>stream_camera_action_seconds</code> (6 s). Depois a câmera corta para o agarrado, que ganhou 80 pontos pelo pulo e tem mais 50 enquanto está preso, bem mais que 1,5 vez o de quem estava na tela. Ele é mostrado em terceira pessoa, onde aparece também o Hunter, e a câmera fica enquanto ele estiver preso.</details>

15. Por que o interesse cai aos poucos, em vez de zerar quando o momento acaba?
    <details><summary>Resposta</summary>Porque o plugin não sabe quando um momento "acaba": ele só recebe avisos soltos. Com a queda pela metade a cada 5 s, um aviso isolado some sozinho em poucos segundos, e uma sequência de avisos (um ataque que continua, uma horda) mantém o jogador acima de 30. O mesmo número serve para comparar dois jogadores e para saber quando a câmera pode voltar ao revezamento.</details>

16. Por que a câmera nunca enquadra um ataque "de fora", mostrando todos?
    <details><summary>Resposta</summary>Porque o diretor só sabe <strong>quem</strong> fez o quê, pelos eventos do jogo. Ele não sabe onde cada jogador está, o que há entre eles nem para onde olham, e um enquadramento de câmera livre depende disso. Por isso ele só escolhe de quem é a câmera, em primeira ou terceira pessoa.</details>

17. O que a versão <code>1.5.1</code> corrige, e onde ela foi testada?
    <details><summary>Resposta</summary>Três pontos achados numa revisão de código da <code>1.5.0</code>, em 2026-12-25: o giro guardado da câmera em terceira pessoa, que somava cada volta do jogador (agora fica entre -180 e 180); o interesse de quem acabou de tomar um corpo, que ia também para um fantasma movido para os sobreviventes (agora só para quem está nos infectados); e a chamada que esconde o painel do ready-up, que falhava com um plugin de ready-up mais antigo (agora só é feita quando a função existe). Foi testada num servidor local. Em produção, não: o segundo teste de produção desse dia rodou com a <code>1.5.0</code> no servidor de jogo.</details>

18. O que a versão <code>1.5.2</code> muda, e por que dez segundos de espera resolvem uma transmissão preta?
    <details><summary>Resposta</summary>Ela só registra a conta como caster <code>CASTER_DELAY</code> (10 s) depois de o jogo da conta dizer que está ativo, o que o plugin fica sabendo pelo evento <code>player_activate</code> e guarda em <code>g_fActiveSince</code>. Antes, o registro vinha assim que <code>IsClientInGame</code> era verdade, o que já vale enquanto o jogo do cliente carrega o mapa; e o registro manda a conta entrar de novo. Entrar de novo no meio do carregamento deixava o jogo na tela de carregamento, ou trazia a conta de volta com a imagem preta nos segundos em que o programa enviava os comandos que definem o modo de vídeo. Foi vista em produção em duas partidas novas seguidas, na noite de 2026-12-25.</details>

19. A <code>1.5.2</code> entrou na <code>main</code>. O que falta para o servidor de jogo usá-la, e como você prova que ele usa?
    <details><summary>Resposta</summary>O pipeline do repositório do servidor de jogo precisa rodar (um push lá, uma release do site ou uma execução manual; na noite de 2026-12-25 foi manual), e uma partida em andamento só passa a usar o plugin novo quando o modo de partida é carregado de novo. A prova é <code>sm plugins list</code> no console do servidor de jogo, com um modo de partida carregado: a linha do <code>l4d2_stream_camera</code> mostra a versão.</details>
