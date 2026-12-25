# Plugin da câmera: `l4d2_stream_camera`

[← Imagem e scripts](08-imagem-e-scripts.md) · [Início](../README.md) · Próximo: [Plugin da conta de transmissão e imunidade →](10-plugin-broadcast-accounts-e-imunidade.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** um plugin SourceMod que roda **no servidor de jogo**, mantém a conta de transmissão nos espectadores e, uma vez por segundo, decide qual jogador ela mostra: o Tank quando ele nasce, ou um sorteio com tempo mínimo e máximo. Ninguém no servidor escolhe quem ela mostra.

O contêiner abre o jogo e grava a tela. Mas **o que** aparece na tela não é decidido lá: um espectador de Left 4 Dead 2 vê o jogador que o servidor disser. Quem diz é este plugin, versão `1.3.0`, o único que mora neste repositório.

A versão `1.2.0`, de 2026-12-24, deu foco ao Tank: a câmera vai para ele, em terceira pessoa, quando ele nasce, e volta a ele com mais frequência enquanto está vivo. Está em [O Tank em foco](#o-tank-em-foco-livingtank-linhas-212-a-221).

A versão `1.3.0`, do mesmo dia, **removeu o comando de chat `!cam`**, com que um jogador do servidor pedia quem a transmissão mostrava (a `1.1.0` tinha corrigido duas falhas de segurança nele), e, junto, as três ConVars e as frases de chat dele. O motivo: o dono do projeto nunca quis que os jogadores do servidor de jogo conduzissem a câmera da transmissão. A ideia original era quem **assiste**, pelo site, escolher a câmera de um jogador; isso não foi construído e não está sendo feito por enquanto. Hoje não há como pedir um jogador. A `1.3.0` foi experimentada no mesmo dia num servidor local, com bots (ver [o que foi testado](../05-testes/01-o-que-foi-testado.md)); **não** foi vista numa partida com jogadores de verdade.

| Arquivo | O que é |
|---|---|
| [`plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) | O código (263 linhas) |
| `plugins/left4dead2/addons/sourcemod/plugins/l4d2_stream_camera.smx` | O plugin compilado, que o servidor carrega |
| [`plugins/left4dead2/cfg/stream_camera.cfg`](../../plugins/left4dead2/cfg/stream_camera.cfg) | As configurações, com o padrão de cada uma em comentário |
| `plugins/left4dead2/addons/sourcemod/scripting/include/` | Os contratos de outros plugins que este usa: `caster_system.inc`, `l4d2_broadcast_accounts.inc` |
| [`plugins/build.sh`](../../plugins/build.sh), [`plugins/build.ps1`](../../plugins/build.ps1) | Compilam e conferem o `.smx` |

Se SourcePawn é novidade, leia antes [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md).

> 💡 **Analogia.** O plugin é o diretor de TV de um jogo de futebol, que corta de uma câmera para outra. A analogia deixa de valer logo: esse diretor **não assiste ao jogo**. Ele não sabe onde está a ação; troca de jogador por relógio e por sorteio. As únicas "inteligências" são não mostrar quem está morto ou ainda não nasceu, e ir para o Tank quando ele aparece.

## O que o plugin faz, e de quem depende

| Tarefa | Como | Depende de |
|---|---|---|
| Saber quem é a conta de transmissão | Pergunta ao `l4d2_broadcast_accounts` | Biblioteca opcional do hub ([página 10](10-plugin-broadcast-accounts-e-imunidade.md)) |
| Manter a conta nos espectadores | `ChangeClientTeam` quando ela está em outro time | — |
| Tirar o painel de boas-vindas da frente | `ShowVGUIPanel(..., false)` | — |
| Registrar a conta como *caster* e reconectá-la | `sm_caster` pelo console do servidor | Biblioteca opcional `caster_system` (ZoneMod) |
| Escolher o jogador mostrado | Timer de 1 s + sorteio | — |
| Dar foco ao Tank | O mesmo timer procura um Tank vivo e leva a câmera a ele, em terceira pessoa | — |

Sem o `l4d2_broadcast_accounts` carregado, ou sem conta escolhida no site, o plugin **não faz nada**: nenhum cliente é "conta de transmissão".

O plugin não tem comando nenhum e não escreve nada no chat: ninguém fala com ele durante a partida. Tudo o que se ajusta é por ConVar.

## Cabeçalho e constantes (linhas 1 a 25)

```sourcepawn
#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <caster_system>
#include <l4d2_broadcast_accounts>
#define REQUIRE_PLUGIN

#define TEAM_SPECTATOR 1
#define TEAM_SURVIVOR 2
#define TEAM_INFECTED 3
#define OBSERVER_FIRST_PERSON 4
#define OBSERVER_THIRD_PERSON 5
#define DIRECTOR_INTERVAL 1.0
```

| Trecho | O que é |
|---|---|
| `#undef REQUIRE_PLUGIN` ... `#define REQUIRE_PLUGIN` | Os dois includes entre essas linhas viram dependências **opcionais**: o plugin carrega mesmo sem `caster_system.smx` e sem `l4d2_broadcast_accounts.smx`. O mecanismo está em [Plugins que ignoram a conta](11-plugins-que-ignoram-a-conta.md#o-padrão-da-biblioteca-opcional) |
| `TEAM_*` | Os números dos times no jogo: 1 espectador, 2 sobrevivente, 3 infectado |
| `OBSERVER_FIRST_PERSON 4`, `OBSERVER_THIRD_PERSON 5` | Os modos de câmera de um espectador no motor Source: 4 é "pelos olhos do jogador", 5 é "por trás do jogador". Existe também a câmera livre, que o plugin nunca escolhe |
| `DIRECTOR_INTERVAL 1.0` | De quanto em quanto tempo o diretor roda |
| `ZOMBIE_CLASS_TANK 8` (fora do trecho acima) | O número que o jogo dá à classe do Tank na propriedade `m_zombieClass` de um infectado |

Constante em SourcePawn é `#define`, uma troca de texto feita pelo compilador. O plugin dá nome até às propriedades do jogo que lê (`OBSERVER_MODE_PROPERTY "m_iObserverMode"`), para o nome estranho aparecer num lugar só.

## As ConVars

Uma **ConVar** é uma variável de console do servidor: tem nome, valor em texto, padrão e limites. É o `IOptions` do SourceMod, com a diferença de que pode mudar com o servidor rodando (`sm_cvar nome valor`).

| ConVar | Padrão | Limites | O que faz |
|---|---|---|---|
| `stream_camera_enabled` | `1` | 0 ou 1 | `0` desliga tudo: o timer não mexe em ninguém |
| `stream_camera_min_seconds` | `15` | mínimo 3 | Menor tempo num jogador |
| `stream_camera_max_seconds` | `30` | mínimo 3 | Maior tempo num jogador |
| `stream_camera_third_person_chance` | `30` | 0 a 100 | Chance, em %, de a troca ser em terceira pessoa |
| `stream_camera_infected_chance` | `30` | 0 a 100 | Chance, em %, de a troca **começar procurando** entre os infectados |
| `stream_camera_tank_seconds` | `20` | mínimo 0 | Quanto tempo a câmera fica no Tank, em terceira pessoa, quando ele nasce ou troca de jogador. `0` deixa o Tank por conta do sorteio |
| `stream_camera_tank_chance` | `50` | 0 a 100 | Chance, em %, de a troca ir para o Tank, em terceira pessoa, enquanto ele está vivo |
| `stream_camera_caster` | `1` | 0 ou 1 | Registra a conta como caster e a reconecta |

Todas são criadas no `OnPluginStart` com `FCVAR_NOTIFY` (o servidor avisa no chat quando o valor muda):

```sourcepawn
g_hMinSeconds = CreateConVar("stream_camera_min_seconds", "15", "Shortest time the camera stays on one player, in seconds", FCVAR_NOTIFY, true, 3.0);
```

Os dois últimos argumentos são "tem mínimo?" e o mínimo. O valor é lido na hora do uso (`g_hMinSeconds.FloatValue`), então uma mudança vale na troca seguinte.

O `stream_camera.cfg` não define nada: cada linha está comentada e mostra o padrão. Ele existe para você tirar o `//` da linha que quiser mudar, e é executado por `exec stream_camera.cfg` no fim do `cfg/server.cfg`.

## O início: `OnPluginStart` (linhas 54 a 66)

```sourcepawn
public void OnPluginStart()
{
    // ... as oito CreateConVar ...

    CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
}
```

| Linha | O que faz |
|---|---|
| As oito `CreateConVar` | Criam as ConVars da tabela acima |
| `CreateTimer(1.0, Director_Timer, _, TIMER_REPEAT)` | Chama `Director_Timer` a cada segundo, para sempre. O `_` é "use o padrão deste argumento" |

Não há evento de "jogador entrou" nem de "jogador morreu" ligado à câmera. Tudo é conferido de novo a cada segundo. É menos elegante do que reagir a eventos, mas não há estado para ficar errado: se alguma coisa tirar a conta dos espectadores, ou mudar a câmera dela, o segundo seguinte conserta. (Desde a versão 1.2.0, o `l4d2_broadcast_accounts` também devolve a conta aos espectadores, pelo evento de troca de time e no frame seguinte: [página 10](10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120). As duas redes se somam.)

## Quem é a conta de transmissão (linhas 103 a 106)

```sourcepawn
bool IsBroadcastAccount(int client)
{
    return g_bBroadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client);
}
```

Em SourcePawn um jogador conectado é um **índice** de 1 a `MaxClients` (o "slot"). O timer anda por todos os slots e, a cada segundo, faz esta pergunta a cada cliente que está no jogo. Não há lista guardada de quem é a conta: a pergunta é feita de novo a cada segundo.

O `&&` de `IsBroadcastAccount` é o que protege a chamada: `L4D2Broadcast_IsBroadcastAccount` é uma função de **outro plugin**, e chamá-la sem ele carregado seria um erro em tempo de execução. A variável `g_bBroadcastAccountsIsAvailable` é mantida por `OnAllPluginsLoaded`, `OnLibraryAdded` e `OnLibraryRemoved` (linhas 68 a 90).

O código fala em contas, no plural, e anda por todos os slots. Hoje o site guarda **uma** conta por servidor.

## O timer diretor (linhas 108 a 143)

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

    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || !IsBroadcastAccount(client))
            continue;

        if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && !IsClientCaster(client))
            ServerCommand("sm_caster #%d", GetClientUserId(client));

        ShowVGUIPanel(client, WELCOME_PANEL, _, false);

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
| `!IsClientInGame(client) \|\| !IsBroadcastAccount(client)` + `continue` | Pula os slots vazios e todo cliente que não é a conta de transmissão | É a pergunta da seção anterior, feita a cada slot, a cada segundo |
| `ServerCommand("sm_caster #%d", ...)` | Registra a conta como caster | Seção "Caster e reconexão", abaixo |
| `ShowVGUIPanel(client, "info", _, false)` | Manda o cliente **esconder** o painel `info`, o de boas-vindas (MOTD) | O painel cobria a imagem. O programa também manda `hidepanel info` pelo console do jogo ([Imagem e scripts](08-imagem-e-scripts.md#gameconnectedcommands)); aqui o servidor repete o pedido a cada segundo |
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
    PAN --> SPEC{"Está nos espectadores?"}
    SPEC -- "não" --> MOVE["Move para espectador<br/>(câmera só no segundo seguinte)"]
    SPEC -- "sim" --> TNK{"Há um Tank vivo que nasceu<br/>há menos de 20 s?"}
    TNK -- "sim" --> W3["Mostra o Tank,<br/>em terceira pessoa"]
    TNK -- "não" --> KEEP{"O alvo atual ainda serve,<br/>o modo é 1ª ou 3ª pessoa<br/>e o tempo não acabou?"}
    KEEP -- "sim" --> STAY["Deixa como está"]
    KEEP -- "não" --> DICE{"Há um Tank vivo, a câmera não está nele<br/>e o dado de 50% deu sim?"}
    DICE -- "sim" --> W4["Mostra o Tank, em terceira pessoa;<br/>próxima troca em 15 a 30 s"]
    DICE -- "não" --> PICK["Sorteia o time, o jogador e o modo"]
    PICK --> ANY{"Achou alguém?"}
    ANY -- "não" --> STAY
    ANY -- "sim" --> W2["Mostra o sorteado;<br/>próxima troca em 15 a 30 s"]
```

A ordem das decisões, desde a versão `1.3.0`: o foco no Tank, depois manter o jogador atual até o tempo acabar, depois o sorteio (o Tank pelo dado, ou um jogador qualquer).

### `Direct` (linhas 145 a 169)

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

    if (IsWatchable(current) && IsDirectedMode(client) && now < g_fNextSwitch[client])
        return;

    int target = tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current);
    if (target <= 0)
        return;

    Watch(client, target, target == tank ? OBSERVER_THIRD_PERSON : RandomMode());

    g_fNextSwitch[client] = now + GetRandomFloat(g_hMinSeconds.FloatValue, g_hMaxSeconds.FloatValue);
}
```

| Trecho | O que faz |
|---|---|
| `GetEntPropEnt(client, Prop_Send, "m_hObserverTarget")` | Lê do jogo **quem** a conta está assistindo agora. Devolve o slot do jogador, ou -1 |
| Bloco `tank > 0 && now < g_fTankUntil` | O foco no Tank: enquanto o prazo de `stream_camera_tank_seconds` não acaba, a câmera vai para ele **em terceira pessoa** e fica. Só mexe se ainda não está nele ou se o modo não é terceira pessoa, para não reiniciar a câmera a cada segundo. É a primeira decisão: nada passa na frente do Tank |
| `g_fNextSwitch[client] = 0.0` | Zera o prazo: quando o foco no Tank acabar, o `now < 0.0` da linha de baixo é falso e o sorteio volta **no segundo seguinte** |
| `IsWatchable(current) && IsDirectedMode(client) && now < g_fNextSwitch[client]` | As três condições para **não** trocar: o alvo ainda pode ser mostrado, a câmera está em primeira ou terceira pessoa, e o tempo sorteado não acabou |
| `tank > 0 && tank != current && HasChance(g_hTankChance) ? tank : RandomTarget(current)` | Na hora de trocar, com um Tank vivo que não é o alvo atual, um dado de `stream_camera_tank_chance` decide se a câmera volta a ele. Senão, sorteia outro jogador |
| `target == tank ? OBSERVER_THIRD_PERSON : RandomMode()` | O Tank é sempre mostrado em terceira pessoa, mesmo quando sai do sorteio comum; os outros jogadores têm o modo sorteado |
| `target <= 0` → `return` | Ninguém para mostrar (servidor vazio, todos mortos): deixa como está e tenta de novo em 1 s |
| `GetRandomFloat(min, max)` | Sorteia a duração desta tomada, entre 15 e 30 s |

Repare na consequência do `IsWatchable(current)`: quando o jogador mostrado **morre**, a condição falha e a câmera troca no segundo seguinte, sem esperar o tempo acabar. O mesmo quando o jogo, por conta própria, joga o espectador para a câmera livre.

### Quem pode ser mostrado: `IsOnATeam` e `IsWatchable` (linhas 194 a 210)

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

São duas funções, mas hoje a câmera faz uma pergunta só, `IsWatchable`: "a câmera pode mostrá-lo **agora**?". `IsOnATeam` ("é um jogador que está num dos dois times?") é o primeiro passo dela, e ninguém mais a chama. As duas foram separadas na versão `1.1.0`, quando o comando `!cam` usava `IsOnATeam` para dizer quem podia ser pedido; a `1.3.0` removeu o comando, e a função ficou.

| Jogador | `IsWatchable` (pode ser mostrado agora) |
|---|---|
| Sobrevivente vivo (humano ou bot) | Sim |
| Sobrevivente morto | Não |
| Infectado já nascido | Sim |
| Infectado morto, esperando para nascer | Não |
| Infectado "fantasma" (escolhendo onde nascer, `m_isGhost` = 1) | **Não** |
| Espectador | Não |

O efeito de deixar o fantasma de fora da câmera: a transmissão nunca mostra onde um infectado pretende nascer. O atraso de um minuto já impede que isso ajude o outro time; esta regra soma a ele.

### O Tank em foco: `LivingTank` (linhas 212 a 221)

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
| Depois disso, enquanto ele está vivo | A cada troca (15 a 30 s), 50% de chance de voltar a ele, em terceira pessoa; no resto, o sorteio comum | `stream_camera_tank_chance` |
| O Tank morre | `IsWatchable` falha e a câmera troca no segundo seguinte | — |

| Detalhe | Por quê |
|---|---|
| `IsWatchable(client)` | O Tank precisa estar vivo e fora do fantasma, como qualquer infectado mostrado |
| `m_zombieClass == 8` | É como o jogo marca a classe de um infectado; 8 é o Tank em Left 4 Dead 2 |
| Vale para o Tank de um jogador e para o de um bot | A função não olha `IsFakeClient`: nos modos de partida o Tank é sempre de um jogador, mas um Tank de bot num teste também ganha o foco |
| Terceira pessoa | Em primeira pessoa quase só se veem os braços do Tank; por trás dele aparecem o Tank e os sobreviventes que ele persegue |
| Não há evento `tank_spawn` | O plugin continua sem eventos: o timer de 1 s nota o Tank, e o `userid` guardado em `g_iTankUserId` diz se é um Tank novo |

O Tank da final de uma campanha e o segundo Tank de um mapa são Tanks novos: cada um ganha os 20 s. O mesmo vale quando o Tank passa de um jogador para outro (o jogador anterior perdeu o controle): o `userid` muda e o prazo recomeça.

### O sorteio: `RandomTarget` e `Candidates` (linhas 223 a 263)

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

`HasChance(convar)` é um dado de 100 lados: `GetRandomInt(1, 100) <= convar.IntValue`. Com o padrão 30, dá verdadeiro em 30% das vezes.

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

### Mudar a câmera: `Watch` (linhas 171 a 175)

```sourcepawn
void Watch(int client, int target, int mode)
{
    SetEntProp(client, Prop_Send, OBSERVER_MODE_PROPERTY, mode);
    SetEntPropEnt(client, Prop_Send, OBSERVER_TARGET_PROPERTY, target);
}
```

São só duas escritas. Todo jogador é uma **entidade** do jogo, com propriedades. As marcadas como `Prop_Send` são as que o servidor **envia ao cliente**: ao mudar `m_iObserverMode` e `m_hObserverTarget` no servidor, o jogo aberto no contêiner recebe os valores novos e passa a desenhar a visão daquele jogador. Não é enviado nenhum comando ao cliente e nada é feito no contêiner.

O modo vem de `RandomMode()`: terceira pessoa quando o dado de `stream_camera_third_person_chance` dá verdadeiro, primeira pessoa no resto. O Tank é sempre em terceira.

## Caster e reconexão

No ZoneMod existe o `caster_system`, o plugin por trás do `!cast`. Um **caster** é um espectador com tratamento especial: o `sm_kickspecs` (a votação para tirar os espectadores) não o expulsa, e o servidor deixa os *addons* dele carregarem. A conta de transmissão é exatamente esse tipo de espectador.

```sourcepawn
// no timer, a cada segundo:
if (g_hCaster.BoolValue && g_bCasterSystemIsAvailable && !IsClientCaster(client))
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
    SC->>CS: IsClientCaster? → não
    SC->>CS: sm_caster (pelo console do servidor)
    CS->>CS: guarda o SteamID na lista de casters
    CS-->>SC: OnCasterRegistered
    SC->>C: ReconnectClient
    C->>SC: entra de novo
    SC->>CS: IsClientCaster? → sim
    Note over SC,CS: nenhum sm_caster novo, nenhuma reconexão nova
```

A reconexão acontece **uma vez por registro**: a lista de casters é guardada por SteamID e sobrevive à reconexão, então na volta `IsClientCaster` já responde "sim". Pelo código, se a lista for esvaziada (o comando `sm_resetcasters`, ou o `caster_system` ser recarregado), a conta é registrada e reconectada de novo.

O registro e a reconexão foram testados num servidor local em ZoneMod, com a conta real entrando a partir do contêiner. **O carregamento dos addons depois da reconexão não foi testado.**

## Compilar e instalar

O servidor não lê o `.sp`: lê o `.smx`, gerado pelo compilador `spcomp`. O repositório guarda os dois, e a regra é que **o `.smx` do repositório seja o resultado do `.sp` do repositório**. Os scripts cuidam disso:

| Comando | O que faz |
|---|---|
| `bash plugins/build.sh` | Compila e grava o `.smx` em `plugins/left4dead2/addons/sourcemod/plugins` |
| `bash plugins/build.sh --check` | Compila numa pasta temporária e **falha** se o resultado for diferente do `.smx` que está no repositório. É o que a [pipeline](../04-operacao/05-pipelines.md) roda |
| `plugins\build.ps1` e `plugins\build.ps1 -Check` | O mesmo, no PowerShell |

Três cuidados dos scripts para o resultado sair igual, byte a byte, em qualquer máquina:

| Cuidado | Como |
|---|---|
| Versão fixa do compilador | Esperam o SourceMod `1.12.0.7260`; com outra versão avisam, e no `--check` falham |
| Data e hora fora do arquivo | Passam `__DATE__="reproducible"` e `__TIME__="build"`, no lugar da data e da hora reais que o compilador gravaria |
| Mesma pasta de trabalho | Copiam o fonte e os includes para uma pasta temporária e compilam de lá, com caminhos relativos |

Antes de gerar o `.smx` há um primeiro passe com `--syntax-only -E`, em que **aviso vira erro**: o plugin não compila com avisos. A pipeline compila no Linux; se o `.smx` gerado no Windows não bater, compile no Linux (WSL) antes do commit.

Para instalar:

1. Copie o conteúdo de `plugins/left4dead2` sobre a pasta `left4dead2` do servidor de jogo.
2. Acrescente `exec stream_camera.cfg` no fim do `cfg/server.cfg`.
3. Os modos de partida descarregam todo plugin que não está na lista deles. No `l4d2-zone-server`, a linha `sm plugins load l4d2_stream_camera.smx` está em `cfg/cfgogl/zonemod/shared_plugins.cfg` e em `cfg/cfgogl/neomod/shared_plugins.cfg` desde 2026-12-23.

Nos servidores da comunidade ninguém copia a pasta à mão: desde 2026-12-24 o pipeline do `l4d2-zone-server` tem um passo que instala este plugin a partir da `main` deste repositório. A versão `1.2.0` chegou à `main` nesse dia (pull request #2), e a `1.3.0`, sem o `!cam`, depois dela (pull request #5); o pipeline do `l4d2-zone-server` a entregou aos servidores de jogo no mesmo dia. Um servidor carrega a versão nova na troca de mapa seguinte à entrega, e as ConVars antigas, as três do `!cam`, continuam aparecendo na lista até o servidor reiniciar. Uma mudança posterior só chega aos servidores quando aquele pipeline roda de novo (push na branch padrão dele, *release* do site ou execução manual): um commit só de `plugins/` aqui não constrói imagem nem dispara deploy.

## E se...?

| Pergunta | Resposta |
|---|---|
| ...a conta de transmissão apertar uma tecla e mudar de câmera? | Não há ninguém no teclado do contêiner. Mas se o modo ou o alvo mudarem por qualquer motivo, o segundo seguinte nota (`IsDirectedMode` ou `IsWatchable` falham) e sorteia de novo |
| ...um jogador quiser escolher quem a transmissão mostra? | Não há como. O comando `!cam`, que fazia isso, foi removido na versão `1.3.0`. Escolher a câmera pelo site, por quem assiste, é uma ideia que não foi construída |
| ...o jogador mostrado morrer? | `IsWatchable` falha e a câmera troca no segundo seguinte, sem esperar o tempo acabar |
| ...`min_seconds` for maior que `max_seconds`? | O plugin não confere. As duas têm mínimo de 3 s, mas nada obriga uma a ser menor que a outra |
| ...o `caster_system` não existir (fora de um modo de partida)? | A conta não é registrada nem reconectada; o resto funciona igual |
| ...o `l4d2_broadcast_accounts` for descarregado? | `OnLibraryRemoved` desliga a variável, nenhum cliente é mais conta de transmissão, e o plugin deixa de agir |
| ...a conta entrar num time (alguém a mover com um comando de admin)? | Em até 1 s o plugin a devolve aos espectadores |
| ...o Tank ficar vivo por vários minutos? | Depois dos 20 s iniciais a câmera alterna: a cada troca, 50% de chance de voltar ao Tank. Ela nunca fica presa nele |
| ...eu não quiser o foco no Tank? | `stream_camera_tank_seconds 0` e `stream_camera_tank_chance 0`: o Tank volta a ser um infectado como os outros no sorteio |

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

5. No repositório, confira que o `.smx` corresponde ao fonte (precisa do `spcomp` 1.12.0.7260):

   ```bash
   bash plugins/build.sh --check
   ```

## ✅ Autoavaliação

1. Por que o plugin confere tudo a cada segundo, em vez de reagir a eventos como "o jogador morreu"?
   <details><summary>Resposta</summary>Porque assim não há estado para ficar errado. Qualquer coisa que tire a conta dos espectadores ou mude a câmera dela (outro plugin, a troca de mapa, o próprio jogo) é consertada no segundo seguinte, sem o plugin precisar conhecer cada caso.</details>

2. `stream_camera_infected_chance` está em 30. A câmera passa 30% do tempo nos infectados?
   <details><summary>Resposta</summary>Não necessariamente. 30% é a chance de o sorteio <strong>começar</strong> pelos infectados. Se nenhum infectado humano puder ser mostrado (mortos ou em fantasma), a busca desce para os sobreviventes. E o tempo de cada tomada é sorteado à parte.</details>

3. Como o plugin nota que o Tank é novo, se não há evento ligado ao nascimento dele?
   <details><summary>Resposta</summary>A cada segundo, <code>LivingTank()</code> devolve o jogador que é o Tank vivo, e o plugin compara o userid dele com o guardado em <code>g_iTankUserId</code>. Quando muda (o Tank nasceu, morreu ou passou para outro jogador), o prazo <code>g_fTankUntil</code> recomeça. Guarda-se o userid, único por conexão, e não o slot (índice de 1 a <code>MaxClients</code>), que outro jogador pode ocupar depois.</details>

4. O que impede a conta de ser reconectada em laço, já que o timer roda a cada segundo?
   <details><summary>Resposta</summary>O timer só manda <code>sm_caster</code> quando <code>IsClientCaster</code> responde "não". Depois do primeiro registro o SteamID fica na lista do <code>caster_system</code>, que sobrevive à reconexão; na volta a resposta é "sim", não há comando novo e o forward <code>OnCasterRegistered</code> não dispara de novo.</details>

5. Como a câmera muda no jogo que roda dentro do contêiner, se o plugin está no servidor de jogo?
   <details><summary>Resposta</summary>O plugin escreve duas propriedades da entidade do espectador, <code>m_iObserverMode</code> e <code>m_hObserverTarget</code>. Elas são propriedades de rede (<code>Prop_Send</code>): o servidor as envia ao cliente, e o jogo passa a desenhar a visão daquele jogador. Nada é feito no contêiner.</details>

6. O que foi testado e o que não foi, na parte de caster?
   <details><summary>Resposta</summary>Testado: registro como caster e reconexão, em servidor local no ZoneMod, com a conta real vinda do contêiner. Não testado: o carregamento dos addons depois da reconexão.</details>

7. Um jogador do servidor consegue escolher quem a transmissão mostra?
   <details><summary>Resposta</summary>Não. O comando <code>!cam</code>, que fazia isso, foi removido na versão <code>1.3.0</code>: o dono do projeto nunca quis que os jogadores do servidor de jogo conduzissem a câmera da transmissão. Escolher a câmera pelo site, por quem assiste, é uma ideia que não foi construída.</details>
