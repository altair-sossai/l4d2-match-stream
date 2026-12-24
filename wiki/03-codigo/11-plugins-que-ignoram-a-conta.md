# Plugins que ignoram a conta

[← Plugin da conta de transmissão e imunidade](10-plugin-broadcast-accounts-e-imunidade.md) · [Início](../README.md) · Próximo: [Título e descrição da transmissão →](12-titulo-e-descricao-da-transmissao.md)

> Conferida contra o código em 2026-12-23.

> **Em uma frase:** a conta de transmissão é um espectador que nunca vai jogar, e seis plugins (mais dois pontos do site) aprenderam a tratá-la **como se não existisse**, todos pelo mesmo padrão: perguntar ao `l4d2_broadcast_accounts`, se ele estiver carregado, e seguir como antes se não estiver.

## O problema, visto de cima

Os servidores competitivos têm muitos plugins que olham para os espectadores e tiram conclusões: "tem alguém esperando vaga", "este cliente precisa ser conferido", "este jogador estava no time antes da troca de mapa". Todas essas conclusões são erradas para uma conta que fica nos espectadores **o tempo todo** e nunca joga.

| Plugin | Repositório | Versão | O que acontecia com a conta | O que mudou |
|---|---|---|---|---|
| `l4d2_shared_queue` | hub | 1.2.0 | Entrava na fila como qualquer jogador e podia ser puxada para um time | Não conta como jogador |
| `l4d2_server_redirect` | hub | 1.3.0 | Sozinha, fazia um servidor cheio parecer ter gente esperando | Não conta como espectador esperando, nem recebe o aviso |
| `l4d2_afk_to_spec` | zone | 1.2.0 | Sozinha, fazia jogadores AFK serem movidos para espectador sem ninguém esperando a vaga | Não conta como espectador esperando |
| `confoglcompmod` (módulo ClientSettings) | zone | 2.7.0 | Tinha as configurações de cliente conferidas a cada 5 s, com kick para valor fora do permitido | Não é conferida |
| `l4d2_fix_team_shuffle` | zone | 1.1.0 | Podia ser mandada para um time depois da troca de mapa; era forçada a rodar `sm_spectate` ao entrar | Nunca é movida; não roda o comando |
| `spechud` | zone | 3.10.0 | Era forçada a rodar `sm_spectate` quando a rodada começava | Não roda o comando |
| Página ao vivo | site | — | Aparecia na lista de espectadores | O site a tira da lista |
| Acesso em campeonato | site | — | Seria expulsa de um jogo reservado aos participantes | Entra junto com a equipe do campeonato |

"hub" é o `l4d2-playstats-hub` (pasta `plugins/left4dead2/addons/sourcemod/scripting`); "zone" é o `l4d2-zone-server` (pasta `addons/sourcemod/scripting`). As mudanças do zone são de 2026-12-23.

> 💡 **Desde 2026-12-24 há uma rede por baixo desta lista.** Cada plugin acima aprendeu a **não mover** a conta. O `l4d2_broadcast_accounts` 1.2.0 cobre o que ninguém adaptou: se um comando (`sm_swapto`) ou outro plugin a coloca num time, ele a devolve aos espectadores no frame seguinte. E, se a conta ficar sozinha no servidor, ele a desconecta depois de `l4d2_broadcast_alone_timeout` segundos. Os detalhes e os testes estão na [página 10](10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120).

A proteção contra kicks e bans **feitos por pessoas** é outro assunto, na [página 10](10-plugin-broadcast-accounts-e-imunidade.md). Aqui o assunto são os plugins que agem sozinhos.

## O padrão da biblioteca opcional

Todos os seis usam as mesmas quatro peças. O exemplo é o `l4d2_afk_to_spec` (`l4d2-zone-server: addons/sourcemod/scripting/l4d2_afk_to_spec.sp`), o mais curto:

```sourcepawn
#include <colors>
#undef REQUIRE_PLUGIN
#include <l4d2_broadcast_accounts>
#define REQUIRE_PLUGIN

// ...
#define BROADCAST_ACCOUNTS_LIBRARY "l4d2_broadcast_accounts"

// ...
bool g_bBroadcastAccountsIsAvailable;

// ...
public void OnAllPluginsLoaded()
{
    g_bBroadcastAccountsIsAvailable = LibraryExists(BROADCAST_ACCOUNTS_LIBRARY);
}

public void OnLibraryAdded(const char[] name)
{
    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = true;
}

public void OnLibraryRemoved(const char[] name)
{
    if (StrEqual(name, BROADCAST_ACCOUNTS_LIBRARY))
        g_bBroadcastAccountsIsAvailable = false;
}
```

| Peça | O que faz |
|---|---|
| 1. `#undef REQUIRE_PLUGIN` antes do include, `#define` depois | Torna a dependência **opcional**. `REQUIRE_PLUGIN` vem definido pelo SourceMod; o `.inc` olha para ele no instante em que é incluído |
| 2. Uma variável `bool` | Guarda "o plugin da conta está carregado agora?" |
| 3. `OnAllPluginsLoaded`, `OnLibraryAdded`, `OnLibraryRemoved` | Mantêm a variável certa: no início, quando o plugin aparece e quando ele some |
| 4. `!disponível \|\| !L4D2Broadcast_IsBroadcastAccount(client)` no ponto de uso | Só chama a função do outro plugin se ele existir |

A peça 1 funciona por causa do fim do `.inc`:

```sourcepawn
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

| Com `REQUIRE_PLUGIN` definido | Sem (`#undef`) |
|---|---|
| `required = 1`: o plugin **não carrega** se o `l4d2_broadcast_accounts.smx` não estiver lá | `required = 0`: carrega de qualquer jeito |
| A native é obrigatória | `MarkNativeAsOptional`: a native pode ficar "sem dono" |

E a peça 4 existe porque chamar uma native opcional que ficou sem dono é um **erro em tempo de execução**, que aborta a função no meio. O `||` do SourcePawn tem curto-circuito, como o do C#: se a primeira metade já é verdadeira, a segunda nem roda.

```sourcepawn
if (!g_bBroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client))
    return true;
```

Leia assim: "se o plugin da conta não está carregado, **ou** se este cliente não é a conta, trate como um jogador normal".

> 💡 **Analogia (C#).** É uma dependência opcional de injeção: `IBroadcastAccounts? accounts = provider.GetService<IBroadcastAccounts>()` e, no uso, `accounts?.IsBroadcastAccount(client) ?? false`. A analogia deixa de valer num detalhe que dói: em C# esquecer o `?.` dá um erro de compilação ou um aviso de nulo. Em SourcePawn o compilador não avisa nada; o erro só aparece no servidor, no dia em que o plugin faltar.

| Sem a peça... | O que acontece |
|---|---|
| 1 (`#undef`) | O plugin passa a **exigir** o `l4d2_broadcast_accounts.smx`: num servidor sem ele, o plugin inteiro não carrega. Um plugin do ZoneMod quebraria em toda comunidade que não transmite |
| 3 (`OnLibrary...`) | A variável ficaria com o valor do início. Se o plugin da conta fosse recarregado ou descarregado depois, o outro continuaria achando o contrário |
| 4 (o `\|\|`) | Erro em tempo de execução quando o plugin da conta não está carregado |

É isso que garante a frase que aparece em todos os commits: **sem o `l4d2_broadcast_accounts`, o plugin funciona como antes**.

Duas variações do mesmo padrão:

| Plugin | Variação |
|---|---|
| `spechud` | O include entrou numa lista que **já estava** depois de um `#undef REQUIRE_PLUGIN` (o plugin já tinha outras dependências opcionais). E em vez de comparar o nome, ele chama `LibraryExists` de novo nos três eventos, pela função `FindBroadcastAccounts` |
| `confoglcompmod` | O plugin é dividido em módulos. O arquivo principal recebe os três eventos e repassa ao módulo (`CLS_OnAllPluginsLoaded`, `CLS_OnLibraryAdded`, `CLS_OnLibraryRemoved`), que guarda a variável |

---

## Plugin por plugin

### 1. `l4d2_shared_queue` 1.2.0: a fila

A fila compartilhada guarda a ordem de quem espera para jogar e, no começo de um jogo novo, monta os times a partir dela. Um espectador é, por definição, alguém na fila.

**Antes:** a conta entrava na fila ao conectar, aparecia no `!fila`, contava para a dica do `!vaga` e podia ser **puxada para um time**.

**Depois:** o plugin tem uma função que responde "este cliente é um jogador?", usada em todos os pontos em que ele percorre os clientes. A mudança foi nela (`l4d2-playstats-hub: .../l4d2_shared_queue.sp`):

```sourcepawn
bool IsPlayerClient(int client)
{
    if (!IsValidClient(client) || IsFakeClient(client))
        return false;

    return !g_bBroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client);
}
```

**Por quê assim:** uma mudança em um lugar só. Todo o resto do plugin (entrar na fila, listar, mover, contar) já passava por essa função, então a conta some de todos de uma vez. É o conselho de dar ao filtro o nome do que ele filtra: `IsPlayerClient` passou a significar "humano que joga".

### 2. `l4d2_server_redirect` 1.3.0: o aviso de outro servidor

Quando os dois times estão completos e há espectadores esperando (por padrão, `l4d2_redirect_min_spectators 4`), o plugin pergunta ao site por outro servidor com vaga e mostra o endereço **só aos espectadores**.

**Antes:** a conta contava como um espectador esperando, o que aproximava o servidor do limite sem ninguém a mais querendo jogar, e recebia o aviso.

**Depois:**

```sourcepawn
bool IsPlayerInTeam(int client, int team)
{
    if (!IsClientInGame(client) || IsFakeClient(client) || GetClientTeam(client) != team)
        return false;

    return !g_bBroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client);
}
```

`CountPlayers(TEAM_SPECTATOR)` e `IsPendingSpectator` passam por essa função: a conta não é contada e não recebe a mensagem.

### 3. `l4d2_afk_to_spec` 1.2.0: jogadores parados

Durante o ready-up, se os times estão cheios e **há um espectador esperando**, o plugin move para espectador quem está parado há tempo demais, para abrir a vaga.

**Antes:** a conta era "um espectador esperando" permanente. Com os times cheios, bastava ela para o plugin começar a tirar jogadores AFK dos times, sem ninguém para ocupar a vaga.

**Depois** (`l4d2-zone-server: .../l4d2_afk_to_spec.sp`):

```sourcepawn
bool HasWaitingSpectator()
{
    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsHumanClient(client) || GetClientTeam(client) != L4D_TEAM_SPECTATOR)
            continue;

        if (!g_bBroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client))
            return true;
    }

    return false;
}
```

| Linha | O que faz |
|---|---|
| Primeiro `if` | Pula quem não é humano ou não está nos espectadores |
| Segundo `if` | Achou um espectador que **não** é a conta: há alguém esperando |
| `return false` | Percorreu todos e só havia a conta (ou ninguém) |

### 4. `confoglcompmod` 2.7.0: a conferência das configurações do cliente

O Confogl, a base do ZoneMod, confere a cada 5 segundos uma lista de variáveis de console **do cliente** de cada humano no jogo (a lista está em `l4d2-zone-server: cfg/cvar_tracking.cfg`: `cl_interpolate`, `cl_lagcompensation` e dezenas de outras). Um valor fora do permitido, ou uma variável que o cliente não devolve, termina em **kick**.

**Antes:** era o único kick automático dos modos de partida que alcançava a conta. Ela só assiste; não há vantagem a tirar de uma variável de cliente.

**Depois** (`l4d2-zone-server: .../confoglcompmod/ClientSettings.sp`):

```sourcepawn
static void EnforceAllCliSettings()
{
	for (int i = 1; i <= MaxClients; i++) {
		if (IsClientInGame(i) && !IsFakeClient(i)
			&& (!BroadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(i))
		) {
			EnforceCliSettings(i);
		}
	}
}
```

**Por quê assim:** este kick é um `KickClient` direto, que não pergunta nada ao SourceMod. A imunidade 101 da [página 10](10-plugin-broadcast-accounts-e-imunidade.md) não o impede; por isso a exceção teve que ser escrita aqui.

> ⚠️ **Atenção.** Não confunda com o aviso de lerp. O problema "movido para espectador por lerp" foi resolvido de outro jeito: com os `+cl_interp...` nos argumentos do jogo ([Imagem e scripts](08-imagem-e-scripts.md#gamearguments)), para a conta ter de fato um lerp aceito.

### 5. `l4d2_fix_team_shuffle` 1.1.0: os times depois da troca de mapa

Na troca de mapa o jogo às vezes embaralha os times. Este plugin anota quem estava em cada time no fim do mapa e recoloca todo mundo no começo do seguinte.

**Antes, dois problemas:**

1. O plugin lembra os times **pelo slot** do cliente (`PushArrayCell(arrayList, client)`). Se um jogador saísse e a conta, ao reconectar, ocupasse o slot dele, ela seria mandada para o time daquele jogador.
2. Quando um humano entra no servidor direto como espectador, o plugin o faz rodar `sm_spectate`. Para quem já é espectador, esse comando é **ir para o time dos infectados e voltar** (veja o item 6).

**Depois** (`l4d2-zone-server: .../l4d2_fix_team_shuffle.sp`):

```sourcepawn
void MoveSpectatorsToTheCorrectTeam(ArrayList arrayList, int team)
{
    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || IsFakeClient(client) || GetClientTeam(client) != L4D2_TEAM_SPECTATOR)
            continue;

        if (broadcastAccountsIsAvailable && L4D2Broadcast_IsBroadcastAccount(client))
            continue;

        if (FindValueInArray(arrayList, client) != -1)
            MovePlayerToTeam(client, team);
    }
}
```

e, no timer que roda meio segundo depois de alguém entrar:

```sourcepawn
	&& FindValueInArray(losers, client) == -1
	&& (!broadcastAccountsIsAvailable || !L4D2Broadcast_IsBroadcastAccount(client)))
	{
		FakeClientCommand(client, "sm_spectate");
	}
```

Repare que a condição aparece nas duas formas: `disponível && é a conta → pula` e `!disponível || !é a conta → segue`. São a mesma regra, escrita do lado que cada trecho precisava. Nas duas a native só é chamada com o plugin carregado.

### 6. `spechud` 3.10.0: o painel dos espectadores

O `spechud` desenha o painel de informações que os espectadores veem no ZoneMod. Quando a rodada começa, ele faz cada espectador rodar `sm_spectate`, 0,2 s depois.

Para um espectador, `sm_spectate` não é "ficar onde está". O comando é do `playermanagement` (`l4d2-zone-server: .../playermanagement.sp`), e o ramo de quem já é espectador é este:

```sourcepawn
	else
	{
		blockVotes[client] = true;
		ChangeClientTeamEx(client, L4D2Team_Infected, true);
		CreateTimer(0.1, RespecDelay_Timer, client);
	}
```

O cliente vai para o **time dos infectados** e, um décimo de segundo depois, volta aos espectadores.

**Antes:** a cada começo de rodada a conta fazia essa ida e volta: a câmera era cortada e o plugin da câmera precisava recolocá-la num jogador.

**Depois** (`l4d2-zone-server: .../spechud.sp`):

```sourcepawn
Action Timer_RespectateSpecs(Handle hTimer)
{
	for (int i = 1; i <= MaxClients; i++)
	{
		if (IsClientInGame(i) && !IsFakeClient(i) && GetClientTeam(i) == L4D2Team_Spectator
			&& (!bBroadcastAccounts || !L4D2Broadcast_IsBroadcastAccount(i)))
		{
			FakeClientCommand(i, "sm_spectate");
		}
	}

	return Plugin_Stop;
}
```

`FakeClientCommand` executa um comando **como se o jogador o tivesse digitado**. A conta agora fica de fora.

### 7. No site: a página ao vivo

O servidor de jogo envia ao site, a cada poucos segundos, quem está em cada time. O site tira a conta da lista de espectadores **antes de guardar** (`l4d2-playstats-hub: src/L4D2PlayStats.Hub.Core/Modules/Live/Services/LiveDataService.cs`):

```csharp
players.Spectators?.RemoveAll(spectator => spectator.Id != null && spectator.Id == server.BroadcastCommunityId);
```

Quem abre a página ao vivo do servidor não vê a conta entre os espectadores. Para o programa de transmissão isso não muda nada: a detecção de partida conta só sobreviventes e infectados ([Hub e detecção de partida](02-hub-e-deteccao-de-partida.md)).

### 8. No site: o acesso em jogo de campeonato

Um campeonato pode ligar "Só os participantes podem entrar no servidor". O plugin `l4d2_championship_access` pede ao site a lista de quem pode entrar e **expulsa todo o resto**: a conta de transmissão, que não é jogadora nem da equipe do campeonato, seria expulsa justo do jogo que mais interessa transmitir.

O site resolve na origem, somando a conta à lista da equipe (`l4d2-playstats-hub: src/L4D2PlayStats.Hub.Core/Modules/Championships/Services/ChampionshipServerService.cs`):

```csharp
var broadcastAccount = await dbContext.GameServers.AsNoTracking().Where(item => item.Id == serverId).Select(item => item.BroadcastCommunityId).FirstOrDefaultAsync(cancellationToken);
// ...
if (broadcastAccount != null && !staff.Contains(broadcastAccount.Value))
    staff.Add(broadcastAccount.Value);
```

O plugin `l4d2_championship_access` não mudou: ele continua liberando "jogadores dos dois times e equipe", e a conta chega dentro de "equipe". É a conta **do servidor daquele jogo**, não a de qualquer servidor.

```mermaid
flowchart TB
    BA["l4d2_broadcast_accounts<br/>IsBroadcastAccount(client)?"]
    Q["l4d2_shared_queue<br/>fila e times"] -.-> BA
    R["l4d2_server_redirect<br/>espectadores esperando"] -.-> BA
    A["l4d2_afk_to_spec<br/>espectador esperando vaga"] -.-> BA
    C["confoglcompmod<br/>conferência de cvars do cliente"] -.-> BA
    F["l4d2_fix_team_shuffle<br/>times na troca de mapa"] -.-> BA
    S["spechud<br/>sm_spectate no começo da rodada"] -.-> BA
    K["l4d2_stream_camera<br/>quem deve ser dirigido"] -.-> BA
    BA --> SITE["Site: conta de transmissão do servidor"]
    SITE --> L["Página ao vivo<br/>sem a conta"]
    SITE --> CH["Campeonato<br/>conta entra com a equipe"]
```

As setas tracejadas são dependências **opcionais**: cada plugin da esquerda funciona sem o do meio.

---

## A auditoria das votações

Uma votação que inclui a conta entre os votantes teria um eleitor que nunca vota. Em votações que exigem maioria **dos votantes chamados**, isso dificulta a aprovação. Por isso as votações dos plugins carregados foram lidas uma a uma. A conclusão da auditoria: **nenhuma inclui espectadores, e nada precisou mudar**.

O padrão é o mesmo em todas as que usam o painel de votação do jogo (`builtinvotes`): o plugin monta a lista de quem vota e deixa os espectadores de fora. Dois exemplos:

```sourcepawn
// caster_system.sp: a votação do !kickspecs
if (!IsClientInGame(i) || IsFakeClient(i) || GetClientTeam(i) == L4D2Team_Spectator)
    continue;
players[total++] = i;
```

```sourcepawn
// slots_vote.sp: a votação do número de vagas
if (!IsClientInGame(i) || IsFakeClient(i) || GetClientTeam(i) <= L4D2Team_Spectator)
{
	continue;
}

iPlayers[iNumPlayers++] = i;
```

Uma observação da leitura do código, à parte dessa conclusão: o `basevotes` do SourceMod (`sm_vote`, `sm_votekick`, `sm_voteban`, `sm_votemap`), que o ZoneMod carrega, mostra o menu a **todos** os clientes (`DisplayVoteToAll`), espectadores inclusive. São comandos de admin, e o resultado é calculado sobre os votos **dados** (`float(votes) / float(totalVotes)`), não sobre quem foi chamado. Uma conta que não aperta tecla nenhuma não pesa no resultado.

## O que ficou de fora, de propósito

| O que | Por que ficou de fora |
|---|---|
| Comandos de admin que movem jogadores (`sm_swap`, `sm_swapto`, `sm_swapteams`) | Um admin que move a conta fez isso de propósito. E o plugin da câmera a devolve aos espectadores em até 1 s |
| Kicks do motor do jogo (`sv_pure`, arquivos que não conferem, perda de conexão) | Acontecem abaixo do SourceMod; nenhum plugin os intercepta. A instalação do jogo no contêiner é a que a Steam baixou |
| Admin root e console do servidor | Por desenho do SourceMod, passam por cima da imunidade ([página 10](10-plugin-broadcast-accounts-e-imunidade.md#os-limites)) |
| Plugins que não olham para espectadores | Nada a mudar |

O programa também tem a sua rede de segurança: se a conta sair do servidor por qualquer motivo, ele manda o jogo entrar de novo ([Diretor da sessão](07-diretor-da-sessao.md)).

## Onde cada plugin é carregado

Os modos de partida descarregam todo plugin que não está na lista deles. No `l4d2-zone-server`, em `cfg/cfgogl/zonemod/shared_plugins.cfg` (e no de `neomod`):

```text
sm plugins load optional/l4d2_broadcast_accounts.smx
sm plugins load optional/l4d2_shared_queue.smx
```

A linha do `l4d2_broadcast_accounts` vem **antes** da do `l4d2_shared_queue`, como o guia dos plugins do site pede: a fila já nasce sabendo quem é a conta. Sem essas linhas, o plugin da conta seria descarregado quando o modo carregasse, e a conta voltaria a ser tratada como jogador.

## E se...?

| Pergunta | Resposta |
|---|---|
| ...uma comunidade usar o ZoneMod sem transmitir nada? | Nada muda. O `l4d2_broadcast_accounts.smx` não está lá, as variáveis ficam `false` e cada plugin segue pelo caminho antigo |
| ...o plugin da conta estiver carregado, mas sem conta escolhida no site? | A native responde `false` para todo mundo. Mesmo resultado |
| ...o plugin da conta for descarregado no meio de uma partida? | Cada plugin recebe `OnLibraryRemoved` e para de chamar a native. A conta volta a ser um espectador comum: entra na fila, conta como "esperando vaga", é conferida pelo Confogl |
| ...a Steam ainda não confirmou a conta? | A native responde `false` nesse intervalo. Por alguns segundos depois de conectar, a conta é vista como jogador |
| ...eu escrever um plugin novo que percorre espectadores? | Use as quatro peças. Sem a quarta, o plugin quebra nos servidores sem transmissão |
| ...a conta de transmissão de **outro** servidor entrar aqui? | Para este servidor ela é um jogador comum: o site devolve a cada servidor só a conta dele |

## 🧪 Experimente

1. Ache todo mundo que usa a native. Na raiz de cada repositório:

   ```bash
   grep -rln "L4D2Broadcast_IsBroadcastAccount" --include=*.sp .
   ```

   Esperado no `l4d2-zone-server`: `l4d2_afk_to_spec.sp`, `l4d2_fix_team_shuffle.sp`, `spechud.sp` e `confoglcompmod/ClientSettings.sp`. No `l4d2-playstats-hub`: `l4d2_shared_queue.sp`, `l4d2_server_redirect.sp` e o próprio `l4d2_broadcast_accounts.sp`. Neste repositório: `l4d2_stream_camera.sp`.

2. Veja exatamente o que mudou em cada plugin do zone em 2026-12-23:

   ```bash
   git -C <pasta-do-l4d2-zone-server> log --since="2026-12-23 00:00" --until="2026-12-24 00:00" --patch -- "addons/sourcemod/scripting/*.sp" "addons/sourcemod/scripting/confoglcompmod/*.sp"
   ```

   As horas são necessárias: com a data sozinha o git usa a hora atual do dia e pode esconder commits. A lista traz também uma mudança do mesmo dia no `l4d2_playstats`, que não tem relação com a conta.

3. Num servidor de teste em ZoneMod, descarregue o plugin da conta e confira que os outros seguem de pé. No console do servidor:

   ```text
   sm plugins unload optional/l4d2_broadcast_accounts.smx
   sm plugins list
   sm plugins load optional/l4d2_broadcast_accounts.smx
   ```

   Depois olhe o log de erros do dia em `addons/sourcemod/logs/`: não deve haver nenhum erro de native sem dono.

## ✅ Autoavaliação

1. O que acontece com o `l4d2_afk_to_spec` num servidor que não tem o `l4d2_broadcast_accounts.smx`?
   <details><summary>Resposta</summary>Carrega e funciona como antes. O include está entre <code>#undef REQUIRE_PLUGIN</code> e <code>#define REQUIRE_PLUGIN</code>, então a dependência é opcional; <code>LibraryExists</code> devolve <code>false</code>, a variável fica <code>false</code>, e o <code>||</code> nunca chega a chamar a native.</details>

2. Por que não basta checar `LibraryExists` uma vez, em `OnAllPluginsLoaded`?
   <details><summary>Resposta</summary>Porque plugins são carregados e descarregados com o servidor rodando (os modos de partida fazem isso). <code>OnLibraryAdded</code> e <code>OnLibraryRemoved</code> mantêm a variável certa depois do início. Sem eles, o plugin poderia chamar uma native que não existe mais, ou ignorar uma que acabou de chegar.</details>

3. A imunidade 101 impede o kick do Confogl por configuração de cliente?
   <details><summary>Resposta</summary>Não. A imunidade só vale para comandos que perguntam ao SourceMod se podem mirar no alvo. O módulo ClientSettings chama <code>KickClient</code> direto. Por isso a exceção foi escrita dentro dele.</details>

4. O que `sm_spectate` faz com quem já é espectador, e por que isso atrapalhava a transmissão?
   <details><summary>Resposta</summary>Manda o cliente para o time dos infectados e, 0,1 s depois, de volta aos espectadores. Para a conta, era um corte na câmera a cada começo de rodada (<code>spechud</code>) e a cada entrada no servidor (<code>l4d2_fix_team_shuffle</code>).</details>

5. Por que o `l4d2_fix_team_shuffle` podia mandar a conta para um time?
   <details><summary>Resposta</summary>Ele guarda os times pelo slot do cliente, não pelo SteamID. Se um jogador saísse e a conta ocupasse o slot dele, o plugin a veria como "o jogador que estava naquele time" e a moveria para lá.</details>

6. Para a conta entrar num jogo de campeonato reservado, o plugin `l4d2_championship_access` precisou mudar?
   <details><summary>Resposta</summary>Não. O site passou a incluir a conta de transmissão do servidor do jogo na lista da equipe do campeonato, que o plugin já liberava.</details>

7. Por que os comandos `sm_swap` e os kicks de `sv_pure` não foram tratados?
   <details><summary>Resposta</summary>De propósito. Um admin que move a conta agiu por vontade própria (e o plugin da câmera a devolve aos espectadores em até 1 s). Os kicks do motor acontecem abaixo do SourceMod, onde nenhum plugin alcança.</details>
