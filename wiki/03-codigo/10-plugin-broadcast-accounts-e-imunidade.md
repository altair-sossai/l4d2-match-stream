# Plugin da conta de transmissão e imunidade: `l4d2_broadcast_accounts`

[← Plugin da câmera](09-plugin-stream-camera.md) · [Início](../README.md) · Próximo: [Plugins que ignoram a conta →](11-plugins-que-ignoram-a-conta.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** este plugin, do repositório do site, descobre qual conta Steam transmite as partidas do servidor, responde aos outros plugins "este cliente é a conta de transmissão?" e, desde a versão 1.1.0, protege a conta de kicks, bans e votações dando a ela uma entrada de admin **sem nenhuma permissão e com imunidade 101**.

O plugin não está neste repositório. Ele é do site (L4D2 PlayStats Hub), porque é o site que sabe qual é a conta:

| Arquivo | Onde |
|---|---|
| O código (275 linhas, versão `1.1.0`) | `l4d2-playstats-hub: plugins/left4dead2/addons/sourcemod/scripting/l4d2_broadcast_accounts.sp` |
| O contrato para outros plugins | `l4d2-playstats-hub: plugins/left4dead2/addons/sourcemod/scripting/include/l4d2_broadcast_accounts.inc` |
| Funções comuns aos plugins do site | `l4d2-playstats-hub: plugins/left4dead2/addons/sourcemod/scripting/include/l4d2_playstats_hub.inc` |
| O plugin compilado | `plugins/optional/l4d2_broadcast_accounts.smx`, na pasta do SourceMod do servidor de jogo |

Ele tem dois papéis, e a página segue essa ordem:

1. **Informar**: de onde vem a conta e como os outros plugins perguntam por ela.
2. **Proteger** (1.1.0): como a conta fica fora do alcance de admins e de votações.

Sozinho, o papel 1 não muda nada para os jogadores. Quem muda o comportamento são os plugins que fazem a pergunta ([página 11](11-plugins-que-ignoram-a-conta.md)) e o plugin da câmera ([página 9](09-plugin-stream-camera.md)).

---

## Parte 1: de onde vem a conta

```mermaid
flowchart LR
    A["Admin do site<br/>preenche 'Conta de transmissão'<br/>(SteamID64) na página do servidor"] --> B[("Banco do site<br/>GameServer.BroadcastCommunityId")]
    B --> C["GET /api/broadcast-accounts<br/>(token do servidor de jogo)"]
    C -->|"lista de contas, em JSON"| D["l4d2_broadcast_accounts<br/>lista em memória"]
    D --> E[("Cópia em arquivo<br/>data/l4d2_broadcast_accounts_PORTA.txt")]
    E -. "ao carregar, antes de o site responder" .-> D
    D --> F["Native<br/>L4D2Broadcast_IsBroadcastAccount"]
    F --> G["Fila, redirect, AFK, câmera..."]
    D --> H["Entrada de admin<br/>imunidade 101"]
```

### O lado do site, em poucas linhas

| Peça | Onde (em `l4d2-playstats-hub: src/`) | O que faz |
|---|---|---|
| O campo | `L4D2PlayStats.Hub.Core/Modules/Servers/GameServer.cs` | `public long? BroadcastCommunityId`: o SteamID64 da conta, ou `null` |
| Gravar | `GameServerService.SetBroadcastAccountAsync` | Chamado pela aba Broadcast da página do servidor, na administração |
| A API | `L4D2PlayStats.Hub.Web/Controllers/Api/BroadcastAccountsServerApiController.cs` | `GET /api/broadcast-accounts`, com `[GameServerAuthorize]`: só responde a um servidor de jogo que mande o token dele |
| A resposta | `Models/Servers/BroadcastAccountsResult.cs` | `{"accounts":["<SteamID64>"]}`, ou `{"accounts":[]}` quando o servidor não tem conta |

O servidor de jogo não diz **qual** servidor ele é: o site descobre pelo token e devolve só a conta daquele servidor. A resposta é uma lista, embora hoje cada servidor tenha no máximo uma conta.

### O contrato: o arquivo `.inc`

```sourcepawn
/**
 * Returns whether the client is the Steam account that broadcasts the matches of this server,
 * as chosen on L4D2 PlayStats Hub. A plugin that counts or moves players leaves it out.
 * It is false until Steam confirms the account of the client.
 */
native bool L4D2Broadcast_IsBroadcastAccount(int client);
```

Um `.inc` é o "arquivo de interface" de um plugin: declara as funções que ele oferece. Quem quiser usá-las inclui o `.inc`. `native` quer dizer "esta função existe, mas o corpo está em outro lugar": aqui, dentro do `l4d2_broadcast_accounts.smx`. O resto do arquivo (o bloco `SharedPlugin`) é o que permite a dependência ser **opcional**, e está explicado na [página 11](11-plugins-que-ignoram-a-conta.md#o-padrão-da-biblioteca-opcional).

### Registrar a função: `AskPluginLoad2` (linhas 35 a 41)

```sourcepawn
public APLRes AskPluginLoad2(Handle myself, bool late, char[] error, int err_max)
{
    CreateNative("L4D2Broadcast_IsBroadcastAccount", Native_IsBroadcastAccount);
    RegPluginLibrary(LIBRARY);

    return APLRes_Success;
}
```

| Linha | O que faz |
|---|---|
| `AskPluginLoad2` | A primeira função que o SourceMod chama num plugin, **antes** do `OnPluginStart`. É o lugar de registrar o que outros plugins vão procurar |
| `CreateNative(nome, função)` | Publica a função com esse nome. A partir daqui, qualquer plugin que chamar `L4D2Broadcast_IsBroadcastAccount` cai em `Native_IsBroadcastAccount` |
| `RegPluginLibrary("l4d2_broadcast_accounts")` | Anuncia a **biblioteca**: um nome que os outros plugins consultam com `LibraryExists` para saber se este plugin está carregado |

> 💡 **Analogia (C#).** `RegPluginLibrary` é o `services.AddSingleton<IBroadcastAccounts, ...>()`, e `LibraryExists` é o `GetService<IBroadcastAccounts>()` que pode devolver `null`. A analogia deixa de valer no tipo: não há interface nem verificação de tipos entre plugins. O "contrato" é um nome em texto e um `.inc` que os dois lados precisam copiar igual.

### O início: `OnPluginStart` (linhas 43 a 57)

```sourcepawn
public void OnPluginStart()
{
    PlayStatsHub_CreateConVars();

    g_hAccounts = new ArrayList(ByteCountToCells(STEAM_ID_LENGTH));

    AddCommandListener(Listener_CallVote, VOTE_COMMAND);

    CreateTimer(REFRESH_INTERVAL, Timer_Refresh, _, TIMER_REPEAT);

    LoadCache();

    if (g_hAccounts.Length > 0)
        DumpAdminCache(AdminCache_Admins, true);
}
```

| Linha | O que faz |
|---|---|
| `PlayStatsHub_CreateConVars()` | Cria (ou reaproveita) as ConVars comuns aos plugins do site: `playstats_url` (endereço do site) e `playstats_token` (o token deste servidor). O plugin não tem configuração própria |
| `new ArrayList(ByteCountToCells(32))` | Uma lista de textos de até 32 caracteres: os SteamID64. `ByteCountToCells` converte bytes em "células", a unidade de memória do SourcePawn (4 bytes) |
| `AddCommandListener(..., "callvote")` | Escuta o comando de votação do jogo (parte 2) |
| `CreateTimer(300.0, ..., TIMER_REPEAT)` | Pergunta ao site de novo a cada 5 minutos |
| `LoadCache()` | Lê a cópia em arquivo: a conta já é conhecida antes de o site responder |
| `DumpAdminCache(AdminCache_Admins, true)` | Se a cópia trouxe alguma conta, manda o SourceMod refazer a lista de admins, para a proteção valer desde já (parte 2) |

### Perguntar ao site: `Refresh` e `Refresh_Response` (linhas 124 a 182)

O plugin pergunta em três momentos:

| Quando | Função do SourceMod | Por quê |
|---|---|---|
| Os arquivos de configuração terminaram de rodar (todo começo de mapa) | `OnConfigsExecuted` | Só aqui `playstats_url` e `playstats_token` já têm valor |
| O servidor sai da hibernação | `OnServerExitHibernation` | Um servidor vazio "dorme" e os timers param; ao acordar, a lista pode estar velha |
| A cada 5 minutos | `Timer_Refresh` | Pega uma troca de conta feita no site sem esperar o próximo mapa |

```sourcepawn
void Refresh()
{
    if (g_bPending || !PlayStatsHub_IsConfigured())
        return;

    HTTPRequest request = PlayStatsHub_CreateRequest(ACCOUNTS_PATH);
    if (request == null)
        return;

    g_bPending = true;
    request.Get(Refresh_Response);
}
```

| Linha | O que faz |
|---|---|
| `g_bPending` | Uma requisição por vez: se a anterior ainda não voltou, não manda outra |
| `PlayStatsHub_IsConfigured()` | `playstats_url` tem valor? Sem endereço não há o que perguntar |
| `PlayStatsHub_CreateRequest("/api/broadcast-accounts")` | Monta a requisição para `playstats_url` + caminho, com o cabeçalho `Authorization` levando o `playstats_token` |
| `request.Get(Refresh_Response)` | Envia e **volta na hora**. A resposta chega depois, na função `Refresh_Response`. HTTP em SourcePawn é sempre por callback; não existe `await` |

O HTTP vem da extensão REST in Pawn (`ripext`), que os plugins do site já usam.

```sourcepawn
void Refresh_Response(HTTPResponse response, any value)
{
    g_bPending = false;

    if (response.Status != HTTPStatus_OK || !PlayStatsHub_HasJson(response))
    {
        if (!g_bFailing)
            LogError("The site did not give the broadcast accounts (HTTP %d); the last list read stays in use", response.Status);

        g_bFailing = true;
        return;
    }

    g_bFailing = false;
    // ... lê o vetor "accounts" para a lista 'read' ...

    if (IsSameList(read))
    {
        delete read;
        return;
    }

    delete g_hAccounts;
    g_hAccounts = read;

    SaveCache();
    DumpAdminCache(AdminCache_Admins, true);

    LogMessage("%d broadcast accounts read from the site", g_hAccounts.Length);
}
```

| Situação | O que o plugin faz |
|---|---|
| O site não respondeu `200` com JSON | **Mantém a última lista**. Registra o erro **uma vez** (`g_bFailing`), e não a cada 5 minutos |
| Respondeu, e a lista é a mesma | Nada (`IsSameList` compara tamanho e conteúdo) |
| Respondeu, e a lista mudou | Troca a lista, grava a cópia em arquivo, refaz a lista de admins e registra no log |
| Respondeu com a lista **vazia** (a conta foi removida no site) | É uma mudança como outra: a lista fica vazia, a cópia é regravada vazia e a proteção some |

`delete` libera um objeto. SourcePawn não tem coletor de lixo para `ArrayList` e JSON: quem cria, apaga.

### A cópia em arquivo (linhas 222 a 275)

```sourcepawn
#define CACHE_FILE "data/l4d2_broadcast_accounts_%d.txt"
```

`PlayStatsHub_BuildCachePath` troca o `%d` pela **porta** do servidor (`hostport`) e monta o caminho dentro da pasta do SourceMod. O resultado, para um servidor na porta 27015:

```text
addons/sourcemod/data/l4d2_broadcast_accounts_27015.txt
```

```text
"BroadcastAccounts"
{
	"<SteamID64>"		"1"
}
```

| Pergunta | Resposta |
|---|---|
| Por que a porta no nome? | Vários servidores de jogo podem rodar da mesma pasta de instalação; cada um tem a sua conta |
| Que formato é esse? | **KeyValues**, o formato de texto dos jogos da Valve. Cada conta é uma chave; o valor `"1"` só está lá porque toda chave precisa de um valor |
| Para que serve? | Para o servidor reiniciar com o site fora do ar e ainda saber quem é a conta. Sem a cópia, a conta seria tratada como um jogador comum até o site voltar |

### A resposta: a native (linhas 84 a 87 e 105 a 115)

```sourcepawn
any Native_IsBroadcastAccount(Handle plugin, int numParams)
{
    return IsBroadcastAccount(GetNativeCell(1));
}

bool IsBroadcastAccount(int client)
{
    if (client < 1 || client > MaxClients || !IsClientConnected(client) || IsFakeClient(client))
        return false;

    char steamId[STEAM_ID_LENGTH];
    if (!GetClientAuthId(client, AuthId_SteamID64, steamId, sizeof(steamId)))
        return false;

    return g_hAccounts.FindString(steamId) != -1;
}
```

| Linha | O que faz |
|---|---|
| `any Native_...(Handle plugin, int numParams)` | A assinatura fixa de toda native: `plugin` é quem chamou, `numParams` é quantos argumentos vieram |
| `GetNativeCell(1)` | Lê o primeiro argumento de quem chamou (o `client`). Os argumentos não chegam como parâmetros da função |
| Primeiro `if` | Índice fora da faixa, slot vazio ou bot: não é a conta. Um índice inválido devolve `false` em vez de dar erro, então quem chama não precisa conferir antes |
| `GetClientAuthId(..., AuthId_SteamID64, ...)` | Pede o SteamID64 do cliente. **Devolve `false` enquanto a Steam não confirmou a conta** |
| `FindString` | Está na lista? |

#### Por que só vale depois de a Steam confirmar

Quando um cliente conecta, o SteamID que ele apresenta é só o que **ele diz** ser. Pouco depois o servidor recebe da Steam a confirmação de que aquele cliente está mesmo logado naquela conta. `GetClientAuthId` tem um quinto parâmetro, `validate`, que por padrão é `true`: sem a confirmação, a função devolve `false`.

Isso importa aqui mais do que em outros plugins. Ser "a conta de transmissão" dá vantagens: ela fica fora da fila, o ZoneMod não confere as configurações de cliente dela, e um admin não consegue expulsá-la. Se bastasse **dizer** o SteamID, alguém poderia tentar se passar pela conta. Com a confirmação, só quem está logado nela recebe o tratamento.

A consequência prática: nos primeiros instantes depois de conectar, a conta ainda **não** é reconhecida. Os plugins que perguntam precisam aceitar um "não" que vira "sim" segundos depois. O plugin da câmera, por exemplo, pergunta de novo a cada segundo.

---

## Parte 2: a imunidade (versão 1.1.0)

### O problema

A conta de transmissão é, para o servidor, **um espectador qualquer**. Tudo o que tira um espectador do servidor também a tira, e com ela a transmissão:

| Quem | Como tiraria a conta |
|---|---|
| Um admin | `sm_kick`, `sm_ban` (por engano, ou limpando os espectadores) |
| Um admin com as flags de votação | `sm_votekick`, `sm_voteban` |
| Os jogadores | `!kickspecs`, a votação do ZoneMod para tirar os espectadores |
| Os jogadores | A votação de kick do próprio jogo (`callvote Kick`) |

O programa até volta a entrar quando a conta cai ([Diretor da sessão](07-diretor-da-sessao.md)), mas contra um ban não há volta, e cada kick é um buraco na transmissão.

### Como o SourceMod decide quem pode mirar em quem

Um jogador, para o SourceMod, **tem ou não tem uma entrada de admin**. A entrada carrega:

| Parte | O que é |
|---|---|
| Identidade | A quem a entrada pertence. Aqui, um SteamID |
| Flags | As permissões, uma letra cada: `c` kick, `d` ban, `k` votações... e `z`, **root**, que vale por todas |
| Imunidade | Um número. Quanto maior, mais difícil de ser alvo |

Todo comando de admin que recebe um alvo (`sm_kick <alvo>`) pergunta ao SourceMod se **quem manda** pode mirar **no alvo**. As regras, na ordem em que o SourceMod as aplica (são as da documentação de `CanAdminTarget`):

| # | Regra | Resultado |
|---|---|---|
| 0 | Quem manda não tem entrada de admin | Não pode |
| 1 | **O alvo não tem entrada de admin** | **Pode** |
| 2 | O alvo é ele mesmo | Pode |
| 3 | Quem manda é **root** | Pode |
| 4 | O alvo tem imunidade "mais alta", segundo `sm_immunity_mode` | Não pode |
| 5 | Imunidade específica entre grupos | Não pode |
| 6 | Nenhuma das anteriores | Pode |

E o console do servidor (ou o rcon) não é um admin: ele passa por fora dessa conta e pode sempre.

A regra 4 depende de uma ConVar:

| `sm_immunity_mode` | O alvo fica protegido quando... |
|---|---|
| `0` | Nunca: a imunidade é ignorada |
| `1` (padrão; é o valor do `l4d2-zone-server`, em `cfg/sourcemod/sourcemod.cfg`) | A imunidade do alvo é **maior** que a de quem manda |
| `2` | É maior **ou igual** |
| `3` | Como o `2`, mas dois admins sem imunidade podem se atingir |

Agora a regra 1 explica o problema: um jogador **sem entrada de admin não tem imunidade nenhuma**. Imunidade não é uma propriedade do jogador; é uma propriedade da entrada de admin. Para proteger a conta, ela precisa de uma entrada.

### A solução: uma entrada sem permissões, com imunidade 101

| Decisão | Por quê |
|---|---|
| Criar uma entrada de admin para a conta | Sem entrada, a regra 1 deixa qualquer admin mirar nela |
| **Nenhuma flag** | A conta não precisa mandar em nada. Sem flags ela não consegue rodar nenhum comando de admin; a entrada só serve de "escudo" |
| Imunidade **101** | O site dá aos administradores imunidade de 0 a **100**. No modo 1 o alvo precisa ter imunidade *maior*: com 100 um admin de imunidade 100 ainda a atingiria; com 101, nenhum admin do site atinge |
| Nome `Broadcast account` | É o que aparece no `sm_who`, para quem olhar a lista entender o que é aquela entrada |

> 💡 **Analogia.** É um crachá que não abre porta nenhuma, mas que tem escrito "segurança: não retire esta pessoa do prédio". A analogia deixa de valer para quem não lê crachás: a proteção só existe para os comandos que **perguntam** ao SourceMod se podem mirar no alvo. Um plugin que chama `KickClient` direto não pergunta nada (é o caso da [página 11](11-plugins-que-ignoram-a-conta.md)).

### O código: `OnRebuildAdminCache` e `Protect` (linhas 69 a 82 e 184 a 202)

```sourcepawn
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
```

O SourceMod guarda os admins **em memória**: é o "cache de admins". Ele é esvaziado e refeito quando alguém roda `sm_reloadadmins`, quando o mapa troca, ou quando um plugin pede. Ao refazer, o SourceMod chama `OnRebuildAdminCache` em **todos** os plugins, e cada um recoloca os seus: o plugin padrão lê os arquivos de admins, o `l4d2_admins` do site recoloca os administradores do site, e este recoloca a entrada da conta.

É por isso que a entrada é criada **dentro desse evento**, e não uma vez no início: criada em outro lugar, ela sumiria na primeira vez que qualquer um refizesse o cache.

```sourcepawn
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

| Linha | O que faz | Por quê |
|---|---|---|
| `FindAdminByIdentity(AUTHMETHOD_STEAM, steamId)` | Já existe uma entrada para este SteamID? | A conta pode também ser um administrador do site. Nesse caso outro plugin já criou a entrada, e criar outra para a mesma identidade falharia |
| `CreateAdmin("Broadcast account")` | Cria uma entrada vazia: sem flags, imunidade 0 | — |
| `admin.BindIdentity(AUTHMETHOD_STEAM, steamId)` | Liga a entrada ao SteamID | Sem identidade a entrada não pertence a ninguém |
| `RemoveAdmin` + `LogError` | Se não deu para ligar, desfaz e registra | Não deixa uma entrada órfã no cache |
| `if (admin.ImmunityLevel < 101)` | Só **sobe** a imunidade, nunca baixa | Se a entrada já existia com mais, fica como estava |

O `l4d2_admins` do site faz o mesmo desenho (procura, cria se não achar, só sobe a imunidade). Por isso a **ordem** em que os dois plugins são chamados não importa: quem chegar primeiro cria a entrada, quem chegar depois a completa.

```csharp
// Ilustrativo: a mesma ideia em C#
var admin = admins.FindByIdentity("steam", steamId) ?? admins.Create("Broadcast account", steamId);

admin.ImmunityLevel = Math.Max(admin.ImmunityLevel, 101);
```

### `DumpAdminCache`: pedir para refazer

```sourcepawn
DumpAdminCache(AdminCache_Admins, true);
```

"Esvazie a lista de admins" e, por causa do `true`, "avise todos os plugins para recolocarem os seus". O plugin chama isso em dois momentos: no início, se a cópia em arquivo trouxe uma conta, e sempre que a lista vinda do site **muda**. Sem essa chamada, uma conta nova só ganharia a proteção no próximo mapa.

```mermaid
sequenceDiagram
    participant S as Site
    participant B as l4d2_broadcast_accounts
    participant SM as SourceMod (cache de admins)
    participant O as Outros plugins de admin
    B->>S: GET /api/broadcast-accounts
    S-->>B: lista com a conta
    B->>B: a lista mudou → grava a cópia
    B->>SM: DumpAdminCache(Admins, true)
    SM->>SM: esvazia os admins
    SM->>O: OnRebuildAdminCache
    O->>SM: recolocam os admins deles
    SM->>B: OnRebuildAdminCache
    B->>SM: Protect: entrada sem flags, imunidade 101
    Note over SM: quando a conta está conectada e confirmada pela Steam,<br/>o SourceMod a liga a essa entrada
```

### A votação do jogo: o listener de `callvote` (linhas 89 a 103)

A votação de kick do próprio Left 4 Dead 2 não passa pelo SourceMod: quando um jogador escolhe "expulsar jogador" no menu, o jogo dele manda ao servidor o comando `callvote Kick <userid>`. A imunidade não vale para isso. O plugin então **escuta** o comando:

```sourcepawn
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

| Linha | O que faz |
|---|---|
| `AddCommandListener(..., "callvote")` (no `OnPluginStart`) | Faz esta função rodar **antes** do comando, mesmo ele não sendo do plugin |
| `GetCmdArg(1, ...)` | O primeiro argumento: o tipo da votação |
| `StrEqual(issue, "Kick", false)` | É uma votação de kick? (sem diferenciar maiúsculas) Se não for, `Plugin_Continue`: deixa passar |
| `GetCmdArg(2, ...)` + `GetClientOfUserId` | O segundo argumento é o userid do alvo; converte para o slot. Um userid inválido vira 0 |
| `Plugin_Handled` | "Este comando já foi tratado": o jogo não chega a vê-lo, e a votação **não começa** |

> ⚠️ **Atenção.** Na rodada de 2026-12-24 a votação de kick do jogo contra a conta **não começou**, mas o registro do teste não diz se quem a barrou foi este bloqueio ou a ConVar abaixo. Nos servidores da comunidade a votação de kick do jogo já é desligada por `sv_vote_issue_kick_allowed 0` (em `l4d2-zone-server: cfg/server.cfg`), então o comando nem chega a iniciar uma votação. O listener é uma segunda trava, para o dia em que essa ConVar estiver ligada.

### O que acontece em cada caso

Testes feitos num servidor de jogo local, com a conta real conectada e `sm_immunity_mode 1`. A segunda rodada, de 2026-12-24, observou em jogo os casos que em 2026-12-23 estavam só na leitura do código:

| Ação | Quem tenta | O que acontece | Como foi verificado |
|---|---|---|---|
| `sm_who` | — | A conta aparece como `Broadcast account`, com acesso `none` | Observado no servidor local |
| `sm_kick <conta>` | Admin com as flags de kick e ban, imunidade 50 | "You cannot target this player" | Observado |
| `sm_ban <conta>` | O mesmo admin | "You cannot target this player" | Observado |
| `sm_votekick`, `sm_voteban` | Admin com as flags de votação e de kick ou ban, imunidade 50 | "You cannot target this player" (os dois comandos fazem a mesma pergunta ao SourceMod antes de abrir a votação) | Observado em 2026-12-24 |
| `sm_kickspecs` | Admin | A conta continuou no servidor | Observado |
| `!kickspecs` com votação | Jogadores | A votação termina na mesma função do caso anterior, que pula casters e quem tem entrada de admin | Leitura do código; a votação **não foi observada** |
| `callvote Kick <conta>` | Qualquer jogador | A votação de kick do jogo **não começou** | Observado em 2026-12-24. O registro do teste não diz qual das duas travas barrou (o listener ou a ConVar `sv_vote_issue_kick_allowed`) |
| Qualquer um dos anteriores | Admin **root** | Consegue | Por desenho do SourceMod (regra 3) |
| `sm_kick`, `kickid`, `banid` | Console do servidor ou rcon | Consegue | Por desenho do SourceMod |

O `sm_kickspecs` merece uma nota. Ele não usa a regra de alvo: percorre os espectadores e expulsa cada um, menos dois grupos (`l4d2-zone-server: addons/sourcemod/scripting/caster_system.sp`):

```sourcepawn
if (IsClientCaster(i)) { continue; }
if (GetUserAdmin(i) != INVALID_ADMIN_ID) { continue; }

KickClient(i, "%t", "KickSpecsReason");
```

A conta escapa pelas **duas** linhas: é caster (o plugin da câmera a registra) e tem uma entrada de admin (esta página). A segunda vale mesmo num servidor sem o plugin da câmera.

### Os limites

| Limite | Por quê | O que fazer |
|---|---|---|
| Um admin **root** tira a conta | A regra 3 vem antes da imunidade. Não há número que proteja contra root | Root é para poucos; é uma decisão de quem dá a flag |
| O **console** do servidor e o rcon tiram a conta | Não passam pela regra de alvo | Quem tem o console já pode tudo |
| `sm_immunity_mode 0` desliga a proteção | O modo 0 ignora a imunidade | Manter o padrão `1`. Os modos 2 e 3 também protegem pela regra, mas **não foram testados** |
| Um admin definido **fora do site** com imunidade acima de 100 | A conta só está acima dos 100 que o site permite | Não dar imunidade acima de 100 nos arquivos de admins |
| Plugins que expulsam **sem perguntar** | `KickClient` direto não consulta imunidade | Cada um foi tratado à parte ([página 11](11-plugins-que-ignoram-a-conta.md)) |
| Kicks do **motor** do jogo (arquivos modificados, perda de conexão) | Acontecem abaixo do SourceMod | Ficaram de fora de propósito |
| A conta passa a ter uma entrada de admin | Um plugin que só pergunta "tem entrada de admin?" a trata como admin, mesmo sem flags | É o que a faz escapar do `sm_kickspecs`. O lado ruim conhecido é o `l4d2_setscores`, abaixo |

> ⚠️ **Atenção: a conta conta como admin para o `l4d2_setscores`.** O plugin que muda o placar da partida decide se quem pediu é admin com a mesma pergunta simples (`l4d2-zone-server: addons/sourcemod/scripting/l4d2_setscores.sp`):
>
> ```sourcepawn
> if (!client || GetUserAdmin(client) != INVALID_ADMIN_ID) {
> ```
>
> Um admin, para ele, muda o placar **sem votação** (com `setscore_force_admin_vote 0`, o padrão). A conta de transmissão não tem nenhuma flag, mas tem uma entrada de admin, e isso basta para essa pergunta. Na prática ninguém digita comandos na conta: só quem alcança a tela remota do contêiner ou o console do jogo dele conseguiria. Fica registrado como ponto em aberto em [Pontos de atenção](../06-pontos-de-atencao.md); não foi testado em jogo.

---

## E se...?

| Pergunta | Resposta |
|---|---|
| ...o site estiver fora do ar quando o servidor liga? | `LoadCache` já leu a cópia em arquivo. A conta é conhecida e protegida; o erro vai para o log uma vez |
| ...o site estiver fora do ar e não houver cópia (primeira vez)? | A lista fica vazia. A conta é um jogador comum até o site responder |
| ...eu trocar a conta no site? | Em até 5 minutos (ou no próximo mapa) a lista muda, a cópia é regravada e o cache de admins é refeito: a conta nova ganha a entrada e a antiga a perde |
| ...eu tirar a conta no site? | A lista fica vazia, a entrada some e a native passa a responder `false`. Os outros plugins voltam a tratar aquele cliente como jogador |
| ...a conta também for administradora do site? | As duas coisas se somam na mesma entrada: as flags que o site deu e a imunidade 101 |
| ...alguém rodar `sm_reloadadmins`? | O cache é refeito e `OnRebuildAdminCache` recoloca a entrada |
| ...a Steam demorar a confirmar a conta? | Até lá a native responde `false` e o SourceMod ainda não ligou o cliente à entrada. A conta é tratada como jogador nesse intervalo |
| ...outro plugin chamar a native com um índice inválido? | Recebe `false`. Não há erro |
| ...o plugin for descarregado? | A native deixa de existir; os plugins que a usam como opcional percebem (`OnLibraryRemoved`) e voltam ao comportamento antigo |

## 🧪 Experimente

Num servidor de jogo de teste com os plugins do site configurados e uma conta de transmissão escolhida. No console do servidor:

1. O plugin está carregado, e em que versão:

   ```text
   sm plugins list
   ```

2. A cópia em arquivo (troque a porta pela do seu servidor), a partir da pasta `left4dead2` do servidor:

   ```bash
   cat addons/sourcemod/data/l4d2_broadcast_accounts_27015.txt
   ```

3. A resposta do site, com o token do servidor de jogo:

   ```bash
   curl --header "Authorization: <identificador>:<chave>" https://<endereço-do-site>/api/broadcast-accounts
   ```

   Esperado: `{"accounts":["<SteamID64>"]}`. Sem o cabeçalho, o site recusa.

4. Com a conta conectada, veja a entrada de admin:

   ```text
   sm_who
   ```

   Esperado: a conta com o nome de admin `Broadcast account` e acesso `none`.

5. Refaça o cache e confira que a entrada volta:

   ```text
   sm_reloadadmins
   sm_who
   ```

6. O modo de imunidade em uso:

   ```text
   sm_cvar sm_immunity_mode
   ```

7. Dentro do jogo, como um admin que **não** é root: `sm_kick <nome da conta>`. Esperado: "You cannot target this player".

## ✅ Autoavaliação

1. Por que dar à conta uma entrada de admin, se ela não precisa de permissão nenhuma?
   <details><summary>Resposta</summary>Porque no SourceMod a imunidade pertence à entrada de admin, não ao jogador. Pela regra 1, um alvo sem entrada pode ser atingido por qualquer admin. A entrada sem flags existe só para carregar o número de imunidade.</details>

2. Por que 101, e não 100 ou 99?
   <details><summary>Resposta</summary>O site permite imunidade de 0 a 100 para os administradores. No modo 1 (o padrão), o alvo só fica protegido quando a imunidade dele é <strong>maior</strong> que a de quem manda. Com 100, um admin de imunidade 100 ainda atingiria a conta; 101 fica acima de todos.</details>

3. Por que a entrada é criada em `OnRebuildAdminCache`, e não uma vez no `OnPluginStart`?
   <details><summary>Resposta</summary>O cache de admins é esvaziado e refeito várias vezes (<code>sm_reloadadmins</code>, troca de mapa, outro plugin pedindo). Uma entrada criada fora do evento sumiria na primeira dessas vezes. Dentro dele, ela é recolocada sempre.</details>

4. Um admin root roda `sm_kick` na conta. O que acontece, e dá para evitar com uma imunidade maior?
   <details><summary>Resposta</summary>O kick funciona. A regra "quem manda é root → pode" vem antes da comparação de imunidade, então nenhum número protege contra root. O mesmo vale para o console do servidor.</details>

5. A native responde `false` para a conta nos primeiros segundos depois de ela conectar. É um defeito?
   <details><summary>Resposta</summary>Não. Até a Steam confirmar a conta, o SteamID é só o que o cliente diz ser, e <code>GetClientAuthId</code> (com a validação padrão) devolve <code>false</code>. Como ser a conta de transmissão dá vantagens, o plugin só as dá a quem a Steam confirmou. Quem pergunta precisa perguntar de novo depois.</details>

6. O bloqueio do `callvote Kick` foi testado?
   <details><summary>Resposta</summary>Em parte. Na rodada de 2026-12-24 a votação de kick do jogo contra a conta não começou. Mas o registro do teste não separa as duas travas: nos servidores da comunidade a votação de kick do jogo já é desligada por <code>sv_vote_issue_kick_allowed 0</code>, e o listener do plugin é a segunda.</details>

7. O site está fora do ar e o servidor de jogo reinicia. A conta fica protegida?
   <details><summary>Resposta</summary>Sim, se já houve uma resposta do site antes. O plugin lê a cópia em <code>data/l4d2_broadcast_accounts_&lt;porta&gt;.txt</code> no início e, como a lista não está vazia, manda refazer o cache de admins na mesma hora.</details>
