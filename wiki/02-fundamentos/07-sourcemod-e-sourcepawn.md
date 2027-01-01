# SourceMod e SourcePawn

[← RTMP, YouTube e OAuth](06-rtmp-youtube-e-oauth.md) · [Início](../README.md) · Próximo: [Um worker em .NET →](08-dotnet-worker.md)

> Conferida contra o código em 2026-12-25 (`l4d2_stream_camera` 1.5.1). Os trechos do `l4d2_broadcast_accounts` são os da versão 1.2.0, conferidos em 2026-12-24.

> **Em uma frase:** o **SourceMod** é a plataforma de plugins que roda dentro do servidor de jogo, e **SourcePawn** é a linguagem deles; é com plugins que o servidor descobre qual conta é a de transmissão, escolhe o que ela filma e a trata "como se não existisse", e a peça que amarra tudo é uma **native** exposta como **biblioteca opcional**: os outros plugins perguntam "este cliente é a conta de transmissão?" e continuam funcionando se ninguém souber responder.

## O problema que isso resolve

A conta de transmissão é um **cliente de verdade** conectado ao servidor. Para o servidor de jogo, ela é só mais um jogador nos espectadores. E um servidor competitivo está cheio de plugins que fazem coisas com jogadores:

- a fila puxa quem está nos espectadores para um time quando abre vaga;
- o plugin de ausência move e expulsa quem não se mexe;
- um admin limpa os espectadores com um comando;
- qualquer um pode abrir uma votação para expulsar alguém.

Cada um desses, sozinho, estragaria a transmissão. E do lado do jogo, um espectador parado não filma nada de útil: alguém precisa escolher **quem** a câmera segue.

Nada disso se resolve no contêiner. Resolve-se **no servidor de jogo**, com plugins. Esta página dá o vocabulário para ler as páginas [09](../03-codigo/09-plugin-stream-camera.md), [10](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) e [11](../03-codigo/11-plugins-que-ignoram-a-conta.md) do código.

## Analogia

> 💡 **Analogia.** Pense no ASP.NET Core. O SourceMod é o **host**. Um plugin é um serviço registrado nele. Os **forwards** são os métodos do ciclo de vida que o host chama (`StartAsync`, um manipulador de evento). As **natives** são a API pública que um serviço oferece aos outros. Um ***listener* de comando** é um *middleware*: vê o pedido antes e pode barrá-lo. E uma **biblioteca opcional** é a diferença entre `GetRequiredService<T>()`, que explode se o serviço não existe, e `GetService<T>()`, que devolve `null` e deixa você seguir sem ele.

Onde a analogia deixa de valer: não há contêiner de injeção de dependência nem interfaces. O contrato entre dois plugins é um arquivo de cabeçalho (`.inc`) **copiado** para quem consome, o serviço é achado **por nome**, em tempo de execução, e pode aparecer e sumir com o servidor rodando. Além disso, tudo roda numa **única thread**, e não há exceções para tratar: um erro aborta a função em andamento e pronto.

## Como funciona

### As camadas

```mermaid
flowchart TB
    SRCDS["srcds<br/>(o servidor dedicado: motor Source + código do L4D2)"]
    MM["Metamod:Source<br/>(carrega extensões binárias dentro do servidor)"]
    SM["SourceMod<br/>(máquina virtual do SourcePawn, admins, comandos, timers, ConVars)"]
    EXT["Extensões (.so)<br/>ex.: REST in Pawn (HTTP e JSON)"]
    PL["Plugins (.smx)<br/>l4d2_broadcast_accounts, l4d2_stream_camera, l4d2_shared_queue, ..."]
    SRCDS --> MM --> SM
    SM --> EXT
    SM --> PL
    PL -. "natives" .-> SM
    PL -. "natives" .-> EXT
    PL -. "natives de outro plugin" .-> PL
```

| Camada | O que é |
|---|---|
| **srcds** | O servidor dedicado do jogo. Não sabe nada de plugins |
| **Metamod:Source** | Uma camada fina que se encaixa entre o motor e o código do jogo e permite carregar extensões escritas em C++ |
| **SourceMod** | Uma dessas extensões, e a que importa: traz uma máquina virtual para rodar plugins e uma API enorme (jogadores, times, comandos, admins, arquivos) |
| **Extensões** | Bibliotecas nativas que **acrescentam** funções à API. Os plugins do site usam uma para falar HTTP |
| **Plugins** | Os arquivos `.smx`. É onde mora a lógica deste projeto |

Um plugin nunca chama o motor direto. Ele chama **natives**: funções declaradas para o SourcePawn e implementadas por outra pessoa (o SourceMod, uma extensão, ou **outro plugin**).

### Do `.sp` ao `.smx`

| Arquivo | O que é | Em C#, lembra |
|---|---|---|
| `scripting/nome.sp` | O código-fonte, em SourcePawn | O `.cs` |
| `scripting/include/nome.inc` | Um cabeçalho: declarações que outros plugins incluem | Uma interface num pacote de contratos |
| `plugins/nome.smx` | O plugin compilado, que o servidor carrega | A `.dll` |
| `plugins/optional/nome.smx` | Um plugin compilado que o SourceMod **não** carrega sozinho | Uma `.dll` que só entra se alguém pedir |
| `translations/*.phrases.txt` | As frases, por idioma | Os `.resx` |
| `cfg/*.cfg` | Arquivos de comandos de console (configurações) | O `appsettings.json` |

O compilador se chama **`spcomp`**. O repositório guarda o `.smx` compilado junto com o fonte, e uma pipeline confere que um é o resultado do outro (com o SourceMod 1.12.0.7260). Os scripts estão em [`plugins/build.sh`](../../plugins/build.sh) e `plugins/build.ps1`; a pipeline, em [Pipelines](../04-operacao/05-pipelines.md).

O SourceMod carrega sozinho tudo o que está em `plugins/`, **menos** o que está nas subpastas `disabled` e `optional`. O `l4d2_broadcast_accounts` fica em `optional`: só é carregado quando um arquivo de configuração manda (`sm plugins load optional/l4d2_broadcast_accounts.smx`).

### Forwards: o SourceMod chama o plugin

Um plugin não tem `Main`. Ele declara funções com nomes combinados, e o SourceMod as chama quando algo acontece. Essas funções são os **forwards**. Os que aparecem nos dois plugins do projeto:

| Forward | Quando é chamado | Uso no projeto |
|---|---|---|
| `AskPluginLoad2` | Logo ao carregar, antes de tudo | `l4d2_broadcast_accounts` cria a native e registra a biblioteca |
| `OnPluginStart` | O plugin iniciou | Criar ConVars, comandos, timers, *listeners* |
| `OnAllPluginsLoaded` | Todos os plugins da carga inicial estão carregados | Perguntar "a biblioteca X existe?" |
| `OnLibraryAdded` / `OnLibraryRemoved` | Uma biblioteca apareceu ou sumiu, a qualquer momento | Manter essa resposta em dia |
| `OnConfigsExecuted` | Os arquivos de configuração do mapa já rodaram | `l4d2_broadcast_accounts` pergunta a conta ao site |
| `OnServerExitHibernation` | O servidor vazio "acordou" porque alguém entrou | Perguntar de novo (um servidor hibernando não roda timers) |
| `OnRebuildAdminCache` | O cache de admins foi esvaziado e precisa ser refeito | Recriar a proteção da conta |
| `OnClientPostAdminCheck` | Um jogador terminou de entrar | `l4d2_stream_camera` zera o estado daquele jogador |
| `OnGameFrame` | A cada **frame** do servidor, dezenas de vezes por segundo | `l4d2_stream_camera`, desde a 1.4.0: mantém a câmera em terceira pessoa atrás do jogador filmado |

Um plugin também pode **criar** forwards para os outros. O `l4d2_stream_camera` implementa `OnCasterRegistered`, que não é do SourceMod: é um forward do plugin `caster_system`, chamado quando alguém é registrado como caster.

### ConVars, comandos e timers

Três ferramentas básicas. A ConVar e o timer são do [`l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp). O comando não: esse plugin não tem nenhum (o que tinha, `sm_cam`, foi removido na versão 1.3.0), então o exemplo é o do plugin de bolso da seção "Experimente", mais abaixo:

```sourcepawn
g_hEnabled = CreateConVar("stream_camera_enabled", "1", "Keeps the broadcast accounts as spectators and chooses which player they watch", FCVAR_NOTIFY, true, 0.0, true, 1.0);

RegConsoleCmd("sm_quem_transmite", Command_Who);

CreateTimer(DIRECTOR_INTERVAL, Director_Timer, _, TIMER_REPEAT);
```

| Ferramenta | O que é | No exemplo |
|---|---|---|
| **ConVar** (*console variable*) | Uma variável de configuração do servidor, com nome, valor padrão, descrição e limites. Muda-se pelo console ou num `.cfg`, e o plugin lê o valor atual quando precisa (`g_hEnabled.BoolValue`) | `stream_camera_enabled`, de `0` a `1`. As do plugin (doze, desde a 1.5.0) estão no [`stream_camera.cfg`](../../plugins/left4dead2/cfg/stream_camera.cfg) |
| **Comando** | Uma função ligada a um nome de comando de console (`RegConsoleCmd`). O SourceMod também aceita comandos `sm_x` digitados no chat como `!x` | `sm_quem_transmite` no console é `!quem_transmite` no chat |
| **Timer** | Uma função chamada depois de um intervalo, uma vez ou repetidamente (`TIMER_REPEAT`). Roda na mesma thread de tudo | A cada 1 s, o "diretor" confere a conta e escolhe a câmera |

**Timer × `OnGameFrame`.** Uma vez por segundo basta para **escolher** quem filmar. Não basta para **acompanhar** um jogador que gira: em terceira pessoa, o jogo desenha a câmera para onde o próprio espectador olha, e ninguém mexe o mouse da conta de transmissão. Por isso a versão 1.4.0 do plugin usa também o forward `OnGameFrame`, que o SourceMod chama a cada frame do servidor:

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

| | Timer (`CreateTimer`) | `OnGameFrame` |
|---|---|---|
| Quem chama | O SourceMod, no intervalo que o plugin pediu | O SourceMod, a cada frame do servidor, sem pedido nenhum: basta a função existir com esse nome |
| Ritmo | O que você escolher (aqui, 1 s) | O do servidor: dezenas de vezes por segundo |
| Serve para | Decisões espaçadas: trocar de jogador, conferir a conta | O que precisa ser liso: virar a câmera aos poucos |
| Cuidado | Um servidor hibernando não roda timers | Roda tantas vezes que o corpo tem de ser barato: aqui, sai na primeira linha se o plugin está desligado e só age sobre a conta de transmissão |

O que o `StayBehind` faz com os ângulos está em [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md).

> ⚠️ **Atenção.** A 1.4.0 foi escrita em 2026-12-25, depois que a primeira live de verdade mostrou a câmera em terceira pessoa olhando para o chão. Foi testada num servidor local, com bots e uma conta de verdade como conta de transmissão. Chegou à `main` no mesmo dia (pull request #8) e aos servidores de jogo na tarde desse dia; depois veio a 1.5.0 (pull request #9), e o servidor de produção a carregou (visto em `sm plugins list`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade, a câmera foi vista em primeira e em terceira pessoa, atrás do jogador, e o painel do *ready-up* ficou escondido. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e as escolhas do diretor da 1.5.0 continuam por ver numa partida de verdade ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331) · [Pontos de atenção](../06-pontos-de-atencao.md)).

### Eventos do jogo e "no próximo frame"

Duas ferramentas a mais, usadas pelo `l4d2_broadcast_accounts` desde a versão 1.2.0 (no repositório do site):

```sourcepawn
HookEvent("player_team", Event_PlayerTeam);

RequestFrame(Frame_Spectate, userId);
```

| Ferramenta | O que é | No exemplo |
|---|---|---|
| **Evento do jogo** (`HookEvent`) | O jogo anuncia o que acontece nele por eventos com nome e campos (`player_team`, `player_death`, ...). `HookEvent` liga uma função a um deles; a função lê os campos com `event.GetInt("...")` e `event.GetBool("...")` | `player_team` é disparado quando um jogador muda de time. Os campos usados são `userid`, `team` (o time de destino) e `disconnect` |
| **`RequestFrame`** | "Chame esta função no **próximo frame** do servidor, com este valor." Serve para agir **logo depois** de uma coisa terminar, e não no meio dela | O plugin espera a troca de time acabar para devolver a conta aos espectadores |

A diferença para um forward: o forward é uma função com nome fixo que o **SourceMod** chama (`OnPluginStart`); o evento é um aviso do **jogo**, e o plugin escolhe a quais quer ser ligado. O uso completo está em [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#sempre-espectadora-player_team-requestframe-e-spectate-linhas-117-a-140).

### Três jeitos de apontar um jogador

| Identificador | O que é | Quando usar |
|---|---|---|
| **Índice do cliente** (`client`) | A posição do jogador no servidor, de `1` a `MaxClients`. É reaproveitada quando alguém sai | Em quase toda chamada da API, **agora** |
| **UserID** | Um número dado a cada conexão, que não é reaproveitado quando o jogador sai | Para guardar "aquele jogador" e conferir depois (`GetClientOfUserId` devolve `0` se ele saiu) |
| **SteamID64** | A identidade da conta Steam, um número de 17 dígitos, tratado como texto | Para comparar com o que veio do site |

Um detalhe que o projeto usa a favor: o SteamID de um jogador só é confiável **depois de a Steam confirmar a conta**. Antes disso, `GetClientAuthId` devolve `false`. É por isso que a native só responde "sim" para uma conta confirmada: ninguém vira conta de transmissão só por dizer que é.

### Natives e bibliotecas opcionais

Esta é a peça central. O plugin `l4d2_broadcast_accounts` sabe qual é a conta de transmissão (ele lê do site). Meia dúzia de outros plugins precisam dessa resposta. Em vez de cada um perguntar ao site, um plugin **expõe uma função** e os outros a chamam.

São três partes: quem oferece, o contrato, e quem consome.

**1. Quem oferece.** Do `l4d2_broadcast_accounts.sp` (no repositório do site, [l4d2-playstats-hub](https://github.com/altair-sossai/l4d2-playstats-hub), em `plugins/left4dead2/addons/sourcemod/scripting`):

```sourcepawn
#define LIBRARY "l4d2_broadcast_accounts"

public APLRes AskPluginLoad2(Handle myself, bool late, char[] error, int err_max)
{
    CreateNative("L4D2Broadcast_IsBroadcastAccount", Native_IsBroadcastAccount);
    RegPluginLibrary(LIBRARY);

    return APLRes_Success;
}

any Native_IsBroadcastAccount(Handle plugin, int numParams)
{
    return IsBroadcastAccount(GetNativeCell(1));
}
```

| Linha | O que faz |
|---|---|
| `AskPluginLoad2` | O lugar certo para criar natives: roda antes de os outros plugins tentarem usá-las |
| `CreateNative("nome", função)` | Publica a função com um nome global. Dali em diante, qualquer plugin que declare essa native a enxerga |
| `RegPluginLibrary("l4d2_broadcast_accounts")` | Registra um **nome de biblioteca**. É por esse nome que os outros perguntam "esse plugin está aí?" |
| `Native_IsBroadcastAccount(Handle plugin, int numParams)` | A assinatura é sempre essa: quem chamou e quantos parâmetros vieram. Os parâmetros são lidos por posição: `GetNativeCell(1)` é o primeiro |

**2. O contrato.** O arquivo [`l4d2_broadcast_accounts.inc`](../../plugins/left4dead2/addons/sourcemod/scripting/include/l4d2_broadcast_accounts.inc), copiado para cada repositório que tem um plugin consumidor:

```sourcepawn
native bool L4D2Broadcast_IsBroadcastAccount(int client);

public SharedPlugin __pl_l4d2_broadcast_accounts =
{
	name = "l4d2_broadcast_accounts",
	file = "l4d2_broadcast_accounts.smx",
#if defined REQUIRE_PLUGIN
	required = 1,
#else
	required = 0,
#endif
};

#if !defined REQUIRE_PLUGIN
public void __pl_l4d2_broadcast_accounts_SetNTVOptional()
{
	MarkNativeAsOptional("L4D2Broadcast_IsBroadcastAccount");
}
#endif
```

| Trecho | O que faz |
|---|---|
| `native bool ...;` | Declara a função sem corpo: "alguém vai implementar isso em tempo de execução" |
| `SharedPlugin __pl_...` | Um registro que o SourceMod lê ao carregar **quem incluiu**: "dependo do plugin de nome tal". O campo `required` decide se a dependência é obrigatória |
| `#if defined REQUIRE_PLUGIN` | O interruptor. Com o símbolo `REQUIRE_PLUGIN` definido (o normal), `required = 1`: sem o outro plugin, este **não carrega** |
| `MarkNativeAsOptional` | Com o símbolo indefinido, a native é marcada como opcional: o plugin carrega mesmo que ninguém a implemente |

**3. Quem consome.** Do `l4d2_stream_camera.sp`:

```sourcepawn
#include <sourcemod>
#include <sdktools>
#undef REQUIRE_PLUGIN
#include <caster_system>
#include <l4d2_broadcast_accounts>
#include <readyup>
#define REQUIRE_PLUGIN
```

O `#undef REQUIRE_PLUGIN` antes e o `#define REQUIRE_PLUGIN` depois formam um "parêntese": só os includes **entre** eles viram dependências opcionais. Desde a 1.4.0 são três: o sistema de casters e o *ready-up* (os dois do modo de partida) e a conta de transmissão (do site).

```sourcepawn
#define BROADCAST_ACCOUNTS_LIBRARY "l4d2_broadcast_accounts"

bool g_bBroadcastAccountsIsAvailable;

public void OnAllPluginsLoaded()
{
    g_bCasterSystemIsAvailable = LibraryExists(CASTER_LIBRARY);
    g_bBroadcastAccountsIsAvailable = LibraryExists(BROADCAST_ACCOUNTS_LIBRARY);
    g_bReadyUpIsAvailable = LibraryExists(READY_UP_LIBRARY);
}

public void OnLibraryAdded(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = true;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = true;

    if (StrEqual(name, READY_UP_LIBRARY))
        g_bReadyUpIsAvailable = true;
}

public void OnLibraryRemoved(const char[] name)
{
    if (StrEqual(name, CASTER_LIBRARY))
        g_bCasterSystemIsAvailable = false;

    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = false;

    if (StrEqual(name, READY_UP_LIBRARY))
        g_bReadyUpIsAvailable = false;
}

bool IsBroadcastAccount(int client)
{
    return g_bBroadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client);
}
```

| Trecho | O que faz |
|---|---|
| `LibraryExists(nome)` em `OnAllPluginsLoaded` | A foto inicial: a biblioteca está carregada agora? |
| `OnLibraryAdded` / `OnLibraryRemoved` | O filme: o outro plugin pode ser carregado ou descarregado **depois**, com o servidor rodando |
| `g_bBroadcastAccountsIsAvailable && ...` | A guarda. Chamar uma native opcional que ninguém implementa é um **erro em tempo de execução**. O `&&` garante que a chamada só acontece quando a biblioteca existe |

A mesma guarda protege as natives do *ready-up*, dentro do timer do diretor (1.4.0; a condição do `GetFeatureStatus` é da 1.5.1):

```sourcepawn
// An older ready-up plugin has the same name and no way to hide its panel.
if (g_hHideReadyPanel.BoolValue && g_bReadyUpIsAvailable && GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available && IsInReady())
    ToggleReadyPanel(false, client);
```

`IsInReady` e `ToggleReadyPanel` são natives do plugin `readyup`, o do modo de partida. A ordem do `&&` importa: `IsInReady()` só é chamada se `g_bReadyUpIsAvailable` for verdadeiro. Num servidor sem esse plugin, a linha não faz nada e o resto da câmera funciona igual.

A biblioteca existir não basta: um plugin de ready-up mais antigo registra o mesmo nome `readyup` **sem** a native `ToggleReadyPanel`. Com ele, a guarda da biblioteca passava e a chamada falhava a cada segundo, durante o ready-up; como a linha vem antes da escolha da câmera, a câmera também deixava de trocar de jogador. Uma revisão de código de 2026-12-25 achou o caso, e a 1.5.1 pergunta ao SourceMod pela native em si: `GetFeatureStatus(FeatureType_Native, "ToggleReadyPanel") == FeatureStatus_Available`. Testado nesse dia num servidor local em ZoneMod, onde a função existe; com um plugin antigo de verdade, não testado.

Os três `.inc` ficam em [`scripting/include`](../../plugins/left4dead2/addons/sourcemod/scripting/include). O `l4d2_broadcast_accounts.inc` é do site. O `caster_system.inc` (de CanadaRox e Forgetest) e o `readyup.inc` (de CanadaRox e Target) vêm do MoYu_Server_Stupid_Plugins, são distribuídos com o L4D2-Competitive-Rework sob a licença GPL-3.0 e foram copiados como estão. Desde 2026-12-25 os dois estão também na seção Créditos dos READMEs do repositório ([`README.pt.md`](../../README.pt.md#créditos)).

```mermaid
sequenceDiagram
    autonumber
    participant SM as SourceMod
    participant B as l4d2_broadcast_accounts
    participant C as plugin consumidor
    SM->>C: carrega (a native é opcional: carrega mesmo sem B)
    SM->>C: OnAllPluginsLoaded → LibraryExists? não
    Note over C: funciona como antes: ninguém é conta de transmissão
    SM->>B: carrega → AskPluginLoad2: CreateNative + RegPluginLibrary
    SM->>C: OnLibraryAdded("l4d2_broadcast_accounts")
    Note over C: disponível = true
    C->>B: L4D2Broadcast_IsBroadcastAccount(client)
    B-->>C: true só para a conta confirmada pela Steam
    SM->>B: descarrega
    SM->>C: OnLibraryRemoved("l4d2_broadcast_accounts")
    Note over C: disponível = false: volta a funcionar como antes
```

O ganho desse desenho é a regra que vale para todos os plugins alterados: **sem o `l4d2_broadcast_accounts`, tudo funciona como antes**. A fila, por exemplo ([`l4d2_shared_queue.sp`](https://github.com/altair-sossai/l4d2-playstats-hub), 1.2.0), só acrescentou uma linha à pergunta "isto é um jogador?":

```sourcepawn
bool IsPlayerClient(int client)
{
    if (!IsValidClient(client) || IsFakeClient(client))
        return false;

    return !g_bBroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client);
}
```

"É jogador se a biblioteca não existe, ou se existe e ele não é a conta de transmissão."

### O cache de admins e a imunidade

O SourceMod mantém em memória uma lista de **admins**: o **cache de admins**. Cada entrada tem:

| Parte | O que é | Exemplo |
|---|---|---|
| **Nome** | Um rótulo | `Broadcast account` |
| **Identidade** | Como reconhecer a pessoa: um método (`steam`, `name`, `ip`) e um valor | `steam` + o SteamID |
| ***Flags*** | As permissões, uma letra cada | `c` expulsar, `d` banir, `z` *root* (tudo) |
| **Imunidade** | Um número. Protege o admin de ser **alvo** de outros admins | `101` |

Dois fatos sobre a imunidade explicam a solução do projeto:

1. **Só admin tem imunidade.** Um jogador comum pode ser alvo de qualquer admin. Para proteger a conta de transmissão, ela precisa **ser** um admin, mesmo que sem permissão nenhuma.
2. **A regra é configurável.** A ConVar `sm_immunity_mode` decide como comparar:

| `sm_immunity_mode` | Regra |
|---|---|
| `0` | Ignora os níveis de imunidade |
| `1` (o padrão) | Protege de admins com imunidade **menor** |
| `2` | Protege de admins com imunidade **menor ou igual** |
| `3` | Como o `2`, mas admins sem imunidade podem agir uns sobre os outros |

Os comandos de admin (`sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban`) passam o alvo por essa conferência (a native `CanUserTarget` é a forma de um plugin perguntar a mesma coisa). Se o alvo está protegido, o comando responde "You cannot target this player" e não faz nada.

O cache **não é permanente**. Ele é esvaziado e refeito quando alguém pede (o comando `sm_reloadadmins`, ou um plugin chamando `DumpAdminCache`). Na reconstrução, o SourceMod chama o forward `OnRebuildAdminCache` em todos os plugins, e cada um recoloca as **suas** entradas. É o que o `l4d2_broadcast_accounts` faz desde a versão 1.1.0:

```sourcepawn
#define ADMIN_NAME "Broadcast account"
#define ADMIN_IMMUNITY 101

public void OnRebuildAdminCache(AdminCachePart part)
{
    if (part != AdminCache_Admins)
        return;

    char steamId[STEAM_ID_LENGTH];

    for (int i = 0; i < g_hAccounts.Length; i++)
    {
        g_hAccounts.GetString(i, steamId, sizeof(steamId));

        Protect(steamId);
    }
}

void Protect(const char[] steamId)
{
    AdminId admin = FindAdminByIdentity(AUTHMETHOD_STEAM, steamId);

    if (admin == INVALID_ADMIN_ID)
    {
        admin = CreateAdmin(ADMIN_NAME);

        if (!admin.BindIdentity(AUTHMETHOD_STEAM, steamId))
        {
            RemoveAdmin(admin);
            LogError("Could not protect the broadcast account %s from kicks and bans", steamId);
            return;
        }
    }

    if (admin.ImmunityLevel < ADMIN_IMMUNITY)
        admin.ImmunityLevel = ADMIN_IMMUNITY;
}
```

| Trecho | O que faz |
|---|---|
| `if (part != AdminCache_Admins) return;` | O cache tem partes (permissões de comandos, grupos, admins). Só a parte dos admins interessa |
| `FindAdminByIdentity(AUTHMETHOD_STEAM, steamId)` | A conta já é um admin (por exemplo, vinda do site)? Então não se cria outra entrada |
| `CreateAdmin` + `BindIdentity` | Cria a entrada "Broadcast account" e a liga ao SteamID. Sem nenhuma *flag*: a conta não ganha permissão alguma |
| `RemoveAdmin` + `LogError` | Se a ligação falhar, desfaz a entrada pela metade e registra o erro |
| `if (admin.ImmunityLevel < ADMIN_IMMUNITY)` | Sobe a imunidade para **101**. O site dá no máximo 100 aos admins dele: com `sm_immunity_mode 1`, ninguém vindo do site alcança a conta |

Quando a lista de contas muda (ou no início, se havia cópia em disco), o plugin chama `DumpAdminCache(AdminCache_Admins, true)`: esvazia a parte dos admins e pede a reconstrução, o que dispara o `OnRebuildAdminCache` de todo mundo, o dele inclusive.

> ⚠️ **Atenção.** A imunidade não é absoluta, por desenho do SourceMod: um admin ***root*** (*flag* `z`) e o **console do servidor** ainda conseguem expulsar ou banir a conta. E com `sm_immunity_mode 0` os níveis são ignorados.

### *Listeners* de comando: barrar o que o jogo aceitaria

A imunidade vale para os comandos **do SourceMod**. Mas o jogo tem uma votação própria de expulsão, que não sabe o que é SourceMod: o comando de cliente `callvote Kick <userid>`.

Um ***listener* de comando** deixa o plugin ver um comando **antes** de o jogo executá-lo, e decidir o destino dele:

```sourcepawn
#define VOTE_COMMAND "callvote"
#define VOTE_KICK "Kick"

// em OnPluginStart
AddCommandListener(Listener_CallVote, VOTE_COMMAND);

Action Listener_CallVote(int client, const char[] command, int argc)
{
    char issue[VOTE_ARGUMENT_LENGTH];
    GetCmdArg(1, issue, sizeof(issue));

    if (!StrEqual(issue, VOTE_KICK, false))
        return Plugin_Continue;

    char userId[VOTE_ARGUMENT_LENGTH];
    GetCmdArg(2, userId, sizeof(userId));

    int target = GetClientOfUserId(StringToInt(userId));

    return IsBroadcastAccount(target) ? Plugin_Handled : Plugin_Continue;
}
```

| Trecho | O que faz |
|---|---|
| `AddCommandListener(função, "callvote")` | "Me avise sempre que um cliente mandar `callvote`" |
| `GetCmdArg(1, ...)` | O primeiro argumento: o assunto da votação. Só `Kick` interessa (o `false` do `StrEqual` ignora maiúsculas) |
| `GetCmdArg(2, ...)` + `GetClientOfUserId` | O segundo argumento é o UserID do alvo, convertido para o índice do cliente |
| `Plugin_Continue` | "Não é comigo": o comando segue normalmente |
| `Plugin_Handled` | "Já tratei": o comando **para aqui**. A votação nem começa |

É a diferença entre `RegConsoleCmd` e `AddCommandListener`: o primeiro **cria** um comando novo; o segundo **escuta** um comando que já existe.

### Modos de partida: os plugins vão e voltam

Nos servidores competitivos, um plugin chamado **Confogl** carrega "modos de partida" (o **ZoneMod** é um). Ao iniciar um modo (`!match zonemod`), ele **descarrega todos os plugins** e carrega só os da **lista do modo**: linhas `sm plugins load ...` nos arquivos `cfg/cfgogl/<modo>/confogl_plugins.cfg` e `shared_plugins.cfg`. Ao fim da partida, descarrega tudo de novo e volta ao conjunto normal.

Duas consequências para o projeto:

- Um plugin **fora da lista** some quando a partida começa, justamente quando a transmissão precisa dele. Por isso a instalação pede duas linhas na lista de cada modo transmitido: `sm plugins load optional/l4d2_broadcast_accounts.smx` e `sm plugins load l4d2_stream_camera.smx`.
- Plugins aparecem e somem **com o servidor rodando**. É exatamente o cenário para o qual existem `OnLibraryAdded` e `OnLibraryRemoved`: a foto de `OnAllPluginsLoaded` não basta.
- **Antes** de o modo carregar, o servidor é o jogo puro. A primeira live de verdade (2026-12-25) caiu nessa janela: o programa entrou com o modo de partida ainda por carregar, o plugin da câmera não estava carregado, e o jogo deu um sobrevivente à conta de transmissão por cerca de um minuto e meio. A correção não é um plugin: é o **programa**, que passou a só contar uma partida quando o site informa o modo de partida do servidor. Corrigido em 2026-12-25, com teste unitário, e publicado no mesmo dia. Visto num teste em produção, com um jogador de verdade: com o servidor ainda no jogo comum, o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) · [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)).

### SourcePawn para quem vem do C#

| Em C# | Em SourcePawn |
|---|---|
| `string` | Não existe. Texto é um vetor de `char` de tamanho fixo: `char steamId[32];`. Toda função que escreve texto recebe o vetor **e o tamanho** dele (`sizeof(steamId)`) |
| `int`, `float`, `bool` | Iguais no nome. Os inteiros têm 32 bits: por isso o SteamID64, que não cabe neles, é tratado como texto |
| Classes e objetos | Não existem. O estado fica em **variáveis globais**, muitas vezes um vetor com uma posição por jogador: `float g_fNextSwitch[MAXPLAYERS + 1];` |
| `List<T>`, `Dictionary<K,V>` | *Handles* para objetos do SourceMod: `ArrayList`, `StringMap`. Parecem objetos (`g_hAccounts.Length`), mas são números que apontam para algo do lado do SourceMod |
| Coletor de lixo | Não existe. Um *handle* criado com `new` é liberado com `delete` |
| `const` | `#define NOME valor`: substituição de texto antes de compilar |
| `async`/`await` | Não existe. Uma operação demorada (HTTP) recebe uma **função de retorno**, chamada mais tarde: `request.Get(Refresh_Response);` |
| Threads | Uma só. Nada roda em paralelo, então não há `lock` |
| Exceções | Não existem. Um erro numa native aborta a função em andamento e vai para o log de erros |
| `public` = visível de fora da classe | `public` = "o SourceMod acha esta função **pelo nome**" (os forwards). As outras são passadas por referência (`CreateTimer(..., Director_Timer, ...)`) |
| Parâmetro com valor padrão omitido | `_` no lugar do argumento: `CreateTimer(1.0, Director_Timer, _, TIMER_REPEAT)` |
| `enum` de resultado | `Action`: `Plugin_Continue` (segue), `Plugin_Handled` (para aqui), `Plugin_Stop` |
| Interface num pacote compartilhado | Um `.inc` copiado para cada repositório que o usa |
| Prefixo nos nomes | Convenção: `g_` para global, depois o tipo (`g_bFlag`, `g_hHandle`, `g_fTempo`, `g_iNumero`, `g_sTexto`) |

## Exemplo concreto

O que foi testado num servidor local, com a conta de transmissão real conectada e `sm_immunity_mode 1` (em 2026-12-23 e de novo em 2026-12-24):

| Quem tenta | O quê | Resultado |
|---|---|---|
| `sm_who` | Listar os admins conectados | A conta aparece como "Broadcast account", com permissões "none" |
| Admin com *flags* de expulsar e banir e imunidade **50** | `sm_kick` na conta | "You cannot target this player" |
| O mesmo admin | `sm_ban` na conta | "You cannot target this player" |
| O mesmo admin, também com a *flag* de votação (2026-12-24) | `sm_votekick` e `sm_voteban` na conta | "You cannot target this player" nos dois |
| Um admin | `sm_kickspecs` (limpar os espectadores, do `caster_system`) | A conta continuou no servidor: esse comando pula admins e casters |
| Um jogador | `callvote Kick <userid da conta>` | A votação **não começou** (2026-12-24). Qual das duas travas a parou não dá para dizer: nesses servidores a votação de expulsão do jogo já é desligada (`sv_vote_issue_kick_allowed 0`), e o *listener* também estava carregado |
| Um admin (2026-12-24) | `sm_forcestart` e `changelevel` | A conta continuou conectada, como espectadora, sem reconectar, com a câmera nos jogadores |
| Admin *root* ou o console do servidor | `sm_kick` na conta | Conseguem, por desenho do SourceMod |

A conta por trás de "50 não alcança 101": com `sm_immunity_mode 1`, o alvo está protegido de quem tem imunidade **menor** que a dele. 50 < 101, protegido. O máximo que o site dá é 100, e 100 < 101: protegido também.

## 🧪 Experimente

Num **servidor de teste local**, nunca no de produção. No console do servidor:

```
sm plugins list
sm plugins info l4d2_broadcast_accounts
sm_cvar sm_immunity_mode
sm_who
```

Depois, descarregue e recarregue o plugin e veja os consumidores seguirem em pé:

```
sm plugins unload optional/l4d2_broadcast_accounts
sm plugins list
sm plugins load optional/l4d2_broadcast_accounts
```

**Um plugin de bolso** para sentir a biblioteca opcional. Salve como `quem_transmite.sp`:

```sourcepawn
#pragma semicolon 1
#pragma newdecls required

#include <sourcemod>
#undef REQUIRE_PLUGIN
#include <l4d2_broadcast_accounts>
#define REQUIRE_PLUGIN

#define LIBRARY "l4d2_broadcast_accounts"

public Plugin myinfo = { name = "quem_transmite", author = "voce", description = "", version = "0.1", url = "" };

bool g_bAvailable;

public void OnPluginStart()
{
    RegConsoleCmd("sm_quem_transmite", Command_Who);
}

public void OnAllPluginsLoaded()
{
    g_bAvailable = LibraryExists(LIBRARY);
}

public void OnLibraryAdded(const char[] name)
{
    if (StrEqual(name, LIBRARY))
        g_bAvailable = true;
}

public void OnLibraryRemoved(const char[] name)
{
    if (StrEqual(name, LIBRARY))
        g_bAvailable = false;
}

Action Command_Who(int client, int args)
{
    if (!g_bAvailable)
    {
        ReplyToCommand(client, "l4d2_broadcast_accounts nao esta carregado: ninguem e tratado como conta de transmissao");
        return Plugin_Handled;
    }

    for (int i = 1; i <= MaxClients; i++)
    {
        if (IsClientInGame(i) && L4D2Broadcast_IsBroadcastAccount(i))
            ReplyToCommand(client, "%N e a conta de transmissao", i);
    }

    return Plugin_Handled;
}
```

Compile apontando para a pasta de includes do SourceMod e para a do projeto (o código acima compila sem avisos no `spcomp` 1.12):

```bash
spcomp quem_transmite.sp -i <sourcemod>/addons/sourcemod/scripting/include -i plugins/left4dead2/addons/sourcemod/scripting/include -o quem_transmite.smx
```

Ponha o `.smx` em `addons/sourcemod/plugins/` do servidor de teste e:

1. Rode `sm_quem_transmite` com o `l4d2_broadcast_accounts` carregado e depois descarregado. O plugin de bolso não quebra em nenhum dos dois casos.
2. Agora apague a guarda `if (!g_bAvailable) { ... }`, recompile e rode o comando com a biblioteca descarregada. O erro que aparece no log de erros do SourceMod é o que a guarda evita.
3. Apague as linhas `#undef REQUIRE_PLUGIN` e `#define REQUIRE_PLUGIN`, recompile e tente carregar o plugin sem o `l4d2_broadcast_accounts`: ele se recusa a carregar. Essa é a diferença entre dependência obrigatória e opcional.

E para conferir que os `.smx` do repositório correspondem aos fontes (precisa do `spcomp` do SourceMod 1.12.0.7260):

```bash
plugins/build.sh --check
```

## E se...?

| Situação | O que acontece |
|---|---|
| **O `l4d2_broadcast_accounts` não está carregado** | Os consumidores veem `LibraryExists` falso e funcionam como antes: ninguém é conta de transmissão. A câmera não age, e a fila trata a conta como um jogador qualquer |
| **Um consumidor chama a native sem conferir a biblioteca** | Erro em tempo de execução: a função em andamento é abortada e o erro vai para o log |
| **O modo de partida não tem as linhas `sm plugins load`** (três, desde 2026-12-30, com a do `l4d2_stream_hud`) | Ao iniciar a partida, os plugins fora da lista são descarregados: a câmera para, a proteção some e a HUD do vídeo fica só com o texto dela, bem na hora da transmissão |
| **A conta entrou, mas a Steam ainda não a confirmou** | A native responde `false`. Passa a responder `true` depois da confirmação |
| **O servidor não tem o plugin `readyup`** (ou o modo de partida não o carrega) | `LibraryExists("readyup")` é falso e a câmera nunca chama `IsInReady` nem `ToggleReadyPanel`. Não há painel para esconder, e o resto funciona igual |
| **O servidor tem um plugin de ready-up mais antigo**, com o nome `readyup` e sem a native `ToggleReadyPanel` | Desde a 1.5.1, `GetFeatureStatus` responde que a native não existe, e a linha não faz nada: o painel aparece, e o resto funciona igual. Até a 1.5.0, a chamada falhava a cada segundo durante o ready-up. Leitura do código: com um plugin antigo de verdade, não testado |
| **O site está fora do ar** | O plugin usa a cópia da lista guardada em `addons/sourcemod/data` e tenta de novo a cada 5 minutos |
| **A conta de transmissão já é um admin no site** | `FindAdminByIdentity` acha a entrada, e o plugin só sobe a imunidade dela para 101 se estiver abaixo |
| **Alguém roda `sm_reloadadmins`** | O cache é refeito, `OnRebuildAdminCache` é chamado e a proteção é recriada |
| **`sm_immunity_mode 0`** | Os níveis de imunidade são ignorados: `sm_kick` alcança a conta |
| **Um admin *root* expulsa a conta** | Consegue. O programa, do outro lado, percebe que o jogo saiu do servidor e manda reconectar |
| **O servidor de jogo está vazio e hibernando** | Os timers não rodam. Quando alguém entra, `OnServerExitHibernation` pede a lista de novo |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `l4d2_broadcast_accounts.sp` (repositório do site) | Lê a conta do site, guarda cópia, expõe a native, cria a imunidade 101, bloqueia `callvote Kick`; desde a 1.2.0, devolve a conta aos espectadores (`player_team` + `RequestFrame`) e a desconecta quando fica sozinha (`l4d2_broadcast_alone_timeout`) | [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| `l4d2_broadcast_accounts.inc` | O contrato da native, copiado para este repositório | [`l4d2_broadcast_accounts.inc`](../../plugins/left4dead2/addons/sourcemod/scripting/include/l4d2_broadcast_accounts.inc) |
| `l4d2_stream_camera.sp` | Consome a native; mantém a conta nos espectadores, escolhe a câmera, registro como caster; desde a 1.4.0, mantém a câmera em terceira pessoa atrás do jogador (`OnGameFrame`) e esconde o painel do *ready-up* | [`l4d2_stream_camera.sp`](../../plugins/left4dead2/addons/sourcemod/scripting/l4d2_stream_camera.sp) · [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md) |
| `caster_system.inc` | Outro contrato opcional: `IsClientCaster` e o forward `OnCasterRegistered`. De CanadaRox e Forgetest, do MoYu_Server_Stupid_Plugins, distribuído com o L4D2-Competitive-Rework (GPL-3.0) | [`caster_system.inc`](../../plugins/left4dead2/addons/sourcemod/scripting/include/caster_system.inc) |
| `readyup.inc` | O terceiro contrato opcional, desde a 1.4.0: `IsInReady` e `ToggleReadyPanel`. De CanadaRox e Target, da mesma origem e com a mesma licença, copiado como está | [`readyup.inc`](../../plugins/left4dead2/addons/sourcemod/scripting/include/readyup.inc) |
| `stream_camera.cfg` | As doze ConVars da câmera, comentadas | [`stream_camera.cfg`](../../plugins/left4dead2/cfg/stream_camera.cfg) |
| `l4d2_shared_queue` 1.2.0, `l4d2_server_redirect` 1.3.0 (site), `l4d2_afk_to_spec` 1.2.0 e outros (servidores) | Consomem a mesma native para ignorar a conta | [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md) |
| `plugins/build.sh`, `build.ps1`, `plugins.yml` | Compilam e conferem o `.smx` | [`build.sh`](../../plugins/build.sh) · [Pipelines](../04-operacao/05-pipelines.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Metamod:Source × SourceMod** | O Metamod só carrega extensões no servidor. O SourceMod é uma dessas extensões, e é quem roda os plugins |
| **Extensão × plugin** | A extensão é binária, em C++, e acrescenta natives. O plugin é SourcePawn compilado (`.smx`) |
| **Forward × native** | No forward, o SourceMod chama o plugin. Na native, o plugin chama alguém |
| **Timer × `OnGameFrame`** | O timer roda no intervalo que o plugin pediu (o diretor, a cada 1 s). `OnGameFrame` é um forward chamado a cada frame do servidor: serve para o que precisa ser liso, e o corpo tem de ser barato |
| **Native × função comum** | A native é implementada **fora** do plugin que a chama (no SourceMod, numa extensão ou em outro plugin) e resolvida em tempo de execução |
| **`plugins/` × `plugins/optional/`** | O que está em `plugins/` carrega sozinho. O que está em `optional/` só com `sm plugins load` |
| **Dependência obrigatória × opcional** | Com `REQUIRE_PLUGIN` definido, o plugin não carrega sem o outro. Com `#undef`, carrega e precisa conferir `LibraryExists` antes de chamar |
| **`OnAllPluginsLoaded` × `OnLibraryAdded`** | O primeiro é uma foto, tirada uma vez. O segundo avisa de cada mudança depois |
| ***Flags* × imunidade** | As *flags* dizem o que o admin **pode fazer**. A imunidade diz quem pode **fazer com ele** |
| **`sm_kick` × `callvote Kick`** | O primeiro é do SourceMod e respeita a imunidade. O segundo é do jogo e só é barrado pelo *listener* |
| **`RegConsoleCmd` × `AddCommandListener`** | Criar um comando novo × escutar (e talvez barrar) um comando que já existe |
| **Índice do cliente × UserID** | O índice é reaproveitado quando alguém sai. O UserID é de uma conexão só |
| **`Plugin_Continue` × `Plugin_Handled`** | "Segue o caminho normal" × "para aqui" |

## Veja também

- [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md): o `l4d2_stream_camera` inteiro.
- [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md): o `l4d2_broadcast_accounts` inteiro.
- [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md): o que mudou em cada consumidor.
- [Steam e o jogo no Linux](04-steam-e-o-jogo-no-linux.md): o lado do cliente que entra no servidor.
- [O que foi testado](../05-testes/01-o-que-foi-testado.md): os testes dos plugins em servidor local.

📚 [SourceMod](https://www.sourcemod.net/) · [Introdução a plugins do SourceMod](https://wiki.alliedmods.net/Introduction_to_SourceMod_Plugins) · [Introdução ao SourcePawn 1.7+](https://wiki.alliedmods.net/Introduction_to_SourcePawn_1.7) · [Criando natives](https://wiki.alliedmods.net/Creating_Natives_(SourceMod_Scripting)) · [Dependências opcionais entre plugins](https://wiki.alliedmods.net/Optional_Requirements_(SourceMod_Scripting)) · [Admins: *flags* e imunidade](https://wiki.alliedmods.net/Adding_Admins_(SourceMod)) · [API de admins (`admin.inc`)](https://sm.alliedmods.net/new-api/admin) · [Comandos (`console.inc`)](https://sm.alliedmods.net/new-api/console) · [Metamod:Source](https://www.metamodsource.net/)

## ✅ Autoavaliação

1. Qual é a diferença entre um forward e uma native? Dê um exemplo de cada no `l4d2_broadcast_accounts`.
   <details><summary>Resposta</summary>

   No forward, o SourceMod chama o plugin quando algo acontece: `OnRebuildAdminCache`, `OnConfigsExecuted`. Na native, um plugin chama uma função implementada por outro: `L4D2Broadcast_IsBroadcastAccount`, que este plugin cria com `CreateNative` e os outros chamam.
   </details>

2. O que as linhas `#undef REQUIRE_PLUGIN` e `#define REQUIRE_PLUGIN` em volta de um `#include` mudam?
   <details><summary>Resposta</summary>

   Tornam opcional a dependência dos includes que ficam entre elas. O `.inc` usa o símbolo para preencher `required = 0` e marcar a native como opcional (`MarkNativeAsOptional`). O plugin passa a carregar mesmo sem o outro, e fica responsável por conferir `LibraryExists` antes de chamar a native.
   </details>

3. Por que não basta conferir `LibraryExists` em `OnAllPluginsLoaded`?
   <details><summary>Resposta</summary>

   Porque plugins são carregados e descarregados com o servidor rodando, principalmente quando um modo de partida começa ou termina. `OnLibraryAdded` e `OnLibraryRemoved` mantêm a resposta em dia depois da foto inicial.
   </details>

4. A conta de transmissão não tem nenhuma permissão. Por que ela é criada como admin?
   <details><summary>Resposta</summary>

   Porque a imunidade é uma propriedade de admins: um jogador comum pode ser alvo de qualquer admin. Criando uma entrada de admin sem *flags* e com imunidade 101, a conta fica protegida de `sm_kick`, `sm_ban` e das votações do SourceMod sem ganhar poder nenhum.
   </details>

5. Por que 101, e quem ainda consegue expulsar a conta?
   <details><summary>Resposta</summary>

   O site dá no máximo 100 de imunidade aos admins dele. Com `sm_immunity_mode 1` (protege de quem tem imunidade menor), 101 fica acima de todos. Ainda conseguem: um admin *root*, o console do servidor, e qualquer admin se `sm_immunity_mode` for `0`.
   </details>

6. O `sm_kick` já respeita a imunidade. Para que serve o *listener* de `callvote`, e o que se pode afirmar sobre ele?
   <details><summary>Resposta</summary>

   A votação de expulsão `callvote Kick` é do jogo, não do SourceMod, e não conhece imunidade. O *listener* vê o comando antes e devolve `Plugin_Handled` quando o alvo é a conta de transmissão. No teste, a votação contra a conta não começou, mas não dá para atribuir isso ao *listener*: nesses servidores a votação de expulsão do jogo já é desligada por `sv_vote_issue_kick_allowed 0`.
   </details>

7. O que acontece com a transmissão se as linhas `sm plugins load` não forem postas na lista do modo de partida?
   <details><summary>Resposta</summary>

   Ao iniciar a partida, o modo descarrega todos os plugins e carrega só os da lista. O `l4d2_broadcast_accounts` e o `l4d2_stream_camera` ficam de fora: a câmera para de ser dirigida e a conta perde a proteção, exatamente quando a transmissão começa.
   </details>

8. O diretor da câmera roda num timer de 1 s. Por que a versão 1.4.0 do plugin precisou também de `OnGameFrame`, e que cuidado esse forward pede?
   <details><summary>Resposta</summary>

   Em terceira pessoa o jogo desenha a câmera para onde o espectador olha, e ninguém mexe o mouse da conta de transmissão: a câmera ficava com o último ângulo, muitas vezes olhando para o chão. Para ficar atrás de um jogador que gira, o ângulo precisa ser ajustado muitas vezes por segundo, e não uma: `OnGameFrame` é chamado a cada frame do servidor. Por rodar tanto, o corpo tem de ser barato: sai logo se o plugin está desligado e só age sobre a conta de transmissão.
   </details>
