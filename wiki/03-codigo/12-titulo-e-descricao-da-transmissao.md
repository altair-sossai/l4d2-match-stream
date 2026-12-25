# Título e descrição da transmissão

[← Plugins que ignoram a conta](11-plugins-que-ignoram-a-conta.md) · [Início](../README.md) · Próximo: [Preparar a máquina →](../04-operacao/01-preparar-a-maquina.md)

Arquivos: [`Broadcasts/BroadcastWriter.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastWriter.cs) · [`Broadcasts/BroadcastJournal.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastJournal.cs) · [`Broadcasts/Models/BroadcastDescription.cs`](../../src/L4D2MatchStream/Broadcasts/Models/BroadcastDescription.cs) · [`Broadcasts/Models/ScheduledDescription.cs`](../../src/L4D2MatchStream/Broadcasts/Models/ScheduledDescription.cs) · [`Hub/Models/MatchDetails.cs`](../../src/L4D2MatchStream/Hub/Models/MatchDetails.cs) · [`Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) · [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o título da live acompanha o jogo que está no ar (`Dark Carnival 812 x 640 | Competitive 1`) e a descrição lista cada jogo da transmissão com placar, times, MVP e o endereço das estatísticas; os dados vêm do site, uma vez por minuto, e cada mudança chega ao YouTube **tão atrasada quanto o vídeo**, para o título nunca contar o que o público ainda não viu.

> ⚠️ **Visto contra o YouTube real só em parte (2026-12-25).** As duas classes desta página têm 16 testes unitários, e o caminho inteiro (ler as partidas de um site de mentira, atrasar, escrever) foi visto funcionar em 2026-12-24 com um destino RTMP, onde só o **log** mostra o título. Até então, a chamada que troca o título e a descrição no YouTube nunca tinha chegado ao YouTube de verdade. Na primeira live de verdade, em 2026-12-25, o título **ganhou o nome da campanha** alguns minutos depois do começo: a chamada chegou ao YouTube real e foi aceita. O que essa live **não** registrou, e continua **não testado** contra o YouTube real: o placar no título depois de um mapa terminar e o conteúdo da descrição ([O que foi testado](../05-testes/01-o-que-foi-testado.md)).

> 📝 **Mudou em 2026-12-24: o molde do título vem do site.** O molde deixou de ser a variável `Stream__Broadcast__Title` do `.env` e passou a ser o campo **Título da transmissão**, na aba **Transmissão** do servidor de jogo, na administração do site. Ele chega ao programa dentro do **plano de transmissão** ([Hub e detecção de partida](02-hub-e-deteccao-de-partida.md)), junto com o identificador do servidor, que também saiu do `.env`. As regras de escrita desta página não mudaram; mudou de onde vêm essas duas entradas. Publicado no fim de 2026-12-24: o site está em produção (v0.10.92) e o contêiner da máquina roda a imagem nova. A chave de transmissão foi posta na máquina na mesma noite, e a primeira live de verdade (2026-12-25) saiu com o plano lido do site de produção.

## Para que serve

Até 2026-12-23 a transmissão tinha um título fixo, montado na criação (`Competitive 1 - Dark Carnival - 2026-12-23 20:00`), e nenhuma descrição. Quem abria o canal não sabia o que estava em jogo nem como estava o placar, e o vídeo gravado ficava sem nenhuma informação sobre as partidas.

O que se quer agora:

| Onde | O que mostrar |
|---|---|
| **Título** | A campanha em jogo, o placar daquele jogo e o servidor. Curto, para caber nos 100 caracteres do YouTube |
| **Descrição** | Para cada jogo da transmissão: a campanha, o placar, quem jogou em cada time, quem foi o MVP (*most valuable player*, o jogador de mais destaque) e o endereço da partida no site de estatísticas |

Três dificuldades moram aí, e cada uma virou uma regra do código:

| Dificuldade | Regra |
|---|---|
| A live tem **atraso**. Se o título mudasse na hora, ele contaria o resultado de um mapa um minuto antes de o público vê-lo terminar | Toda mudança é **segurada pelo atraso da transmissão** antes de ir ao YouTube |
| O YouTube **limita** o título a 100 caracteres e a descrição a 5000, e recusa `<` e `>` | O texto é limpo e cortado; quando os jogos de uma noite longa não cabem, os mais antigos viram **uma linha cada** |
| Um servidor pode ter **dez jogos numa noite** | A descrição lista todos, do mais novo ao mais antigo, e encolhe sozinha |

Duas classes dividem o trabalho, com a mesma separação do resto do projeto:

| Classe | Responde a | Toca o mundo externo? | Testes |
|---|---|---|---|
| `BroadcastWriter` | "**O que** escrever, com o que eu sei agora?" | Não (lógica pura: entra o servidor e a lista de jogos, sai o texto) | 7 |
| `BroadcastJournal` | "**Quando** ler o site e **quando** escrever no YouTube?" | Só por interfaces (`IHubClient`, `IBroadcastService`) | 7 |

> 💡 **Analogia.** Pense no operador do placar de uma partida que passa na TV com um minuto de atraso. Ele está no estádio e vê o gol na hora. Se trocasse o placar na tela naquele instante, o telespectador veria "1 x 0" antes do gol. Então ele anota o gol num papel com a hora, e só troca o placar quando o relógio diz que a imagem do gol já passou na TV. O `BroadcastWriter` é quem desenha o placar; o `BroadcastJournal` é o operador com o papel e o relógio. A analogia deixa de valer num ponto: o operador vê o lance. O programa **não vê** o jogo: ele só fica sabendo do placar quando o site publica as estatísticas, e isso acontece quando um **mapa termina**, não a cada ponto.

## De onde vêm os dados: duas chamadas novas ao site

O programa já perguntava ao site "como está o servidor agora?" ([Hub e detecção de partida](02-hub-e-deteccao-de-partida.md)). Essa resposta traz a campanha em jogo, mas não traz placar, times nem prêmios. Para isso o `HubClient` ganhou duas chamadas, as duas **públicas** (sem token):

| Chamada | Método | Devolve | Para quê |
|---|---|---|---|
| `GET /api/v1/matches?server={publicId}` | `MatchesAsync` | A primeira página das partidas do servidor, as mais novas primeiro | Saber **quais** partidas existem e **quando** o último mapa de cada uma terminou |
| `GET /api/v1/matches/{id}` | `MatchAsync(id)` | Uma partida inteira | O placar, os times, os jogadores e as estatísticas |

```csharp
public async Task<IReadOnlyList<MatchSummary>?> MatchesAsync(string server, CancellationToken cancellationToken)
{
    var escaped = Uri.EscapeDataString(server);
    var page = await GetAsync<MatchPage>(AppConsts.MatchesPath + AppConsts.MatchesOfServerQuery + escaped, cancellationToken);

    return page?.Items;
}

public async Task<MatchDetails?> MatchAsync(int id, CancellationToken cancellationToken)
{
    var number = id.ToString(CultureInfo.InvariantCulture);

    return await GetAsync<MatchDetails>(AppConsts.MatchesPath + AppConsts.UrlSeparator + number, cancellationToken);
}
```

As duas passam pelo mesmo `GetAsync<T>` da consulta ao vivo: tempo limite de 10 s, resposta limitada a 1 MB e **`null` em qualquer falha**, com um aviso no log. `Uri.EscapeDataString` garante que o identificador do servidor vá para a URL como um valor, mesmo que tenha caracteres especiais.

O `server` que `MatchesAsync` recebe é o identificador público do servidor de jogo. Quem o passa é o diário, que o tira do plano (`plan.Server`); até 2026-12-24 o método não tinha esse parâmetro e lia `Stream:Hub:ServerPublicId`. As duas chamadas continuam **sem** a chave de transmissão: são leituras que qualquer um pode fazer (teste `WhatAnyoneCanReadIsAskedWithoutTheKey`).

### A lista (fictícia, a mesma do teste)

```json
{
  "items": [
    { "id": 1532, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "campaign": "Dark Carnival", "competitive": true, "teamSize": 4, "mapCount": 3, "startedAt": "2026-12-23T22:00:00Z", "lastMapAt": "2026-12-23T22:40:00Z", "teams": [], "winner": "A", "url": "/matches/1532" },
    { "id": 1531, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "competitive": true, "teamSize": 4, "mapCount": 5, "startedAt": "2026-12-23T20:00:00Z", "endedAt": "2026-12-23T21:50:00Z", "lastMapAt": "2026-12-23T21:50:00Z", "teams": [], "url": "/matches/1531" }
  ],
  "page": 1, "pageSize": 25, "total": 2, "totalPages": 1
}
```

Da lista o programa lê **só dois campos** de cada item:

```csharp
public class MatchSummary                     // Hub/Models/MatchSummary.cs
{
    public required int Id { get; init; }
    public required DateTimeOffset LastMapAt { get; init; }
}
```

| Campo | Para que serve |
|---|---|
| `id` | Para pedir o detalhe |
| `lastMapAt` | Quando terminou o último mapa **que o site já recebeu**. É a peça central: diz se a partida pertence a esta transmissão e se há algo novo para ler |

### O detalhe (fictício, o mesmo do teste)

```json
{
  "id": 1532, "server": { "publicId": "competitive-1", "name": "Competitive 1" }, "seasonId": 12, "campaign": "Dark Carnival", "competitive": true, "teamSize": 4, "mapCount": 3,
  "startedAt": "2026-12-23T22:00:00Z", "lastMapAt": "2026-12-23T22:40:00Z", "winner": "A", "url": "/matches/1532",
  "teams": [
    { "code": "A", "score": 2850, "totals": { "siDamage": 5000 }, "players": [
      { "player": { "communityId": "76561198000000001", "name": "One" }, "statistics": { "mvpSiDamage": 1, "mvpCommon": 1, "siDamage": 2400 } },
      { "player": { "communityId": "76561198000000002", "name": "Two" }, "statistics": { "mvpSiDamage": 0, "mvpCommon": 0, "siDamage": 2600 } } ] },
    { "code": "B", "score": 2400, "totals": { "siDamage": 4000 }, "players": [
      { "player": { "communityId": "76561198000000003", "name": "Three" }, "statistics": { "mvpSiDamage": 2, "mvpCommon": 1, "siDamage": 3000 } } ] }
  ],
  "maps": [ { "fileId": 8841, "number": 1, "mapName": "c2m1_highway", "teamAScore": 600, "teamBScore": 500, "url": "/matches/1532/statistics/8841" } ]
}
```

Como no resto do projeto, o programa modela **só o que usa**:

| Parte do JSON | Vira | Valor neste exemplo |
|---|---|---|
| `id` | `MatchDetails.Id` | `1532` |
| `campaign` | `MatchDetails.Campaign` (opcional) | `Dark Carnival` |
| `lastMapAt` | `MatchDetails.LastMapAt` | 22:40 UTC |
| `url` | `MatchDetails.Url` | `/matches/1532` (relativo ao endereço do site) |
| `teams[].code` | `MatchTeam.Code` | `A`, `B` |
| `teams[].score` | `MatchTeam.Score` | `2850`, `2400` |
| `teams[].players[].player.name` | `MatchPlayer.Name` | `One`, `Two`, `Three` |
| `teams[].players[].statistics.mvpSiDamage`, `mvpCommon`, `siDamage` | `MatchPlayerStatistics` | veja [Quem é o MVP](#quem-é-o-mvp) |
| `maps`, `winner`, `totals`, `communityId`, `seasonId`... | Ignorados | |

Os modelos carregam três pequenos métodos, cada um no tipo dono do dado:

```csharp
// MatchDetails
public string Score()                          // "2850 x 2400"
{
    var scores = Teams.Select(team => team.Score);

    return string.Join(AppConsts.ScoreSeparator, scores);
}

public string Headline()                       // "Dark Carnival | 2850 x 2400"
{
    string?[] parts = [Campaign, Score()];

    var present = parts.Where(part => !string.IsNullOrEmpty(part));

    return string.Join(AppConsts.PartSeparator, present);
}

// MatchTeam
public string Names()                          // "One, Two"
{
    var names = Players.Select(player => player.Player.Name);

    return string.Join(AppConsts.NameSeparator, names);
}
```

O placar é o de cada time, na ordem em que o site manda os times, separado por ` x `. É o placar **acumulado da partida**, não o do último mapa.

### Quem é o MVP

O site não diz "o MVP da partida é fulano". Ele dá, por jogador, quantos **prêmios de MVP** ele ganhou ao longo dos mapas, de dois tipos, e o dano total. O programa aplica uma regra simples, a mesma com que o site ordena os jogadores de um campeonato:

```csharp
// MatchPlayerStatistics
public int Awards()
{
    return MvpSiDamage + MvpCommon;
}

// MatchDetails
public MatchTeamPlayer? Mvp()
{
    return Teams
        .SelectMany(team => team.Players)
        .Where(player => player.Statistics.Awards() > 0)
        .OrderByDescending(player => player.Statistics.Awards())
        .ThenByDescending(player => player.Statistics.SiDamage)
        .FirstOrDefault();
}
```

| Passo | Regra |
|---|---|
| 1 | Junta os jogadores dos dois times |
| 2 | Só entra quem tem **pelo menos um** prêmio |
| 3 | Ganha quem tem **mais prêmios**: `mvpSiDamage` (MVP em dano aos infectados especiais) + `mvpCommon` (MVP em infectados comuns) |
| 4 | Empate: ganha quem causou **mais dano aos infectados especiais** (`siDamage`) |
| 5 | Ninguém tem prêmio: **não há MVP**, e a linha `MVP:` não aparece na descrição |

Com os dados do exemplo acima:

| Jogador | `mvpSiDamage` | `mvpCommon` | Prêmios | `siDamage` | |
|---|---|---|---|---|---|
| One | 1 | 1 | 2 | 2400 | |
| Two | 0 | 0 | 0 | 2600 | Fora: nenhum prêmio, apesar do dano |
| Three | 2 | 1 | **3** | 3000 | **MVP** |

E o desempate, com a partida fictícia que os outros testes usam (`Games.Of`): Alice tem 2 prêmios e 900 de dano; Carol tem 2 prêmios e 1200. Empatam em prêmios; **Carol** é a MVP pelo dano.

## `BroadcastWriter`: o que escrever

Arquivo: [`Broadcasts/BroadcastWriter.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastWriter.cs)

A classe tem **um** método público, e ele não guarda estado: com as mesmas entradas, devolve sempre o mesmo texto.

```csharp
public BroadcastDescription Write(BroadcastPlan plan, ServerSummary server, DateTimeOffset startedAt, IReadOnlyList<MatchDetails> matches)
{
    return new BroadcastDescription
    {
        Title = Title(plan, server, startedAt, matches),
        Text = Text(plan, server, matches)
    };
}
```

| Entrada | O que é |
|---|---|
| `plan` | O plano de transmissão **com que esta transmissão começou**. O redator usa dois campos: `Title` (o molde) e `Server` (o identificador público, para o endereço da página do servidor) |
| `server` | O servidor como o site o descreve **agora**: nome e campanha em jogo |
| `startedAt` | Quando a transmissão começou (para o `{date}`) |
| `matches` | Os jogos desta transmissão, **do mais novo para o mais antigo** |

### O título

```csharp
private static string Title(BroadcastPlan plan, ServerSummary server, DateTimeOffset startedAt, IReadOnlyList<MatchDetails> matches)
{
    var newest = matches.FirstOrDefault();                                                                  // (1)
    var isOnAir = newest is not null && string.Equals(newest.Campaign, server.Campaign, StringComparison.OrdinalIgnoreCase);   // (2)
    var score = newest is not null && isOnAir ? newest.Score() : string.Empty;                              // (3)
    var date = startedAt.ToString(AppConsts.TitleDateFormat, CultureInfo.InvariantCulture);

    var withServer = plan.Title.Replace(AppConsts.ServerPlaceholder, server.Name);                          // (4)
    var withCampaign = withServer.Replace(AppConsts.CampaignPlaceholder, server.Campaign);
    var withScore = withCampaign.Replace(AppConsts.ScorePlaceholder, score);
    var withDate = withScore.Replace(AppConsts.DatePlaceholder, date);

    var clean = WithoutBrackets(withDate);                                                                  // (5)
    var words = clean.Split(AppConsts.WordSeparator, StringSplitOptions.RemoveEmptyEntries);                // (6)
    var spaced = string.Join(AppConsts.WordSeparator, words);
    var title = spaced.Trim(AppConsts.TitleEdges);                                                          // (7)

    return title.Length > AppConsts.TitleMaxLength ? title[..AppConsts.TitleMaxLength] : title;             // (8)
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `matches.FirstOrDefault()` | O jogo mais novo desta transmissão | `null` enquanto nenhum mapa terminou |
| 2 | `isOnAir` | "O jogo mais novo que eu conheço é **o que está no ar**?" | Compara a campanha do jogo com a campanha que o servidor joga agora, sem diferenciar maiúsculas |
| 3 | `score` | O placar só entra se o jogo mais novo é o que está no ar | Senão, vazio |
| 4 | As quatro trocas, a partir de `plan.Title` | Cada placeholder vira o seu valor | Um valor ausente (`null`) apaga o placeholder. O método virou `static`: não usa mais nenhuma configuração do programa, só o que recebe |
| 5 | `WithoutBrackets` | Tira `<` e `>` | O YouTube recusa um título com eles |
| 6 | `Split` + `Join` | Junta espaços repetidos em um só | Um `{score}` vazio deixaria dois espaços seguidos |
| 7 | `Trim(' ', '\|', '-')` | Tira espaços, barras e hífens **das pontas** | Um placeholder vazio na ponta deixaria um separador solto |
| 8 | O corte | No máximo 100 caracteres | O YouTube recusa um título maior |

O molde vem do plano (`plan.Title`): é o campo **Título da transmissão** do servidor de jogo, no site, com até 100 caracteres. Vazio no site, o plano traz o padrão `{campaign} {score} | {server}`:

| Placeholder | Trocado por | Exemplo (fictício) |
|---|---|---|
| `{campaign}` | A campanha que o servidor joga agora, como o site a informa | `Dark Carnival` |
| `{score}` | O placar do jogo no ar, depois que o primeiro mapa dele terminou | `812 x 640` |
| `{server}` | O nome do servidor no site | `Competitive 1` |
| `{date}` | A hora **local** em que a transmissão começou, `yyyy-MM-dd HH:mm` | `2026-12-23 20:00` |

O título em cada momento, com o molde padrão:

| Momento | Antes da limpeza | Título |
|---|---|---|
| A transmissão começa; nenhum mapa terminou | `Dark Carnival  \| Competitive 1` (dois espaços) | `Dark Carnival \| Competitive 1` |
| O primeiro mapa termina | `Dark Carnival 812 x 640 \| Competitive 1` | `Dark Carnival 812 x 640 \| Competitive 1` |
| Outro mapa termina | `Dark Carnival 1530 x 1290 \| Competitive 1` | `Dark Carnival 1530 x 1290 \| Competitive 1` |
| O jogo acaba e outro começa, em `The Parish`; nenhum mapa do novo terminou | `The Parish  \| Competitive 1` | `The Parish \| Competitive 1` |
| O site não informa a campanha | `  \| Competitive 1` | `Competitive 1` |

A quarta linha é o motivo do passo (2). Quando um jogo novo começa, o jogo mais novo **que o site conhece** ainda é o anterior, até o primeiro mapa do novo terminar. Sem a comparação, o título diria `The Parish 2850 x 2400`: a campanha nova com o placar do jogo velho. É o teste `TheScoreOfTheGameBeforeStaysOutOfTheTitle`.

> ⚠️ **Atenção (leitura do código).** A comparação é só pela **campanha**. Se dois jogos seguidos forem na **mesma** campanha, o placar final do primeiro fica no título até o primeiro mapa do segundo terminar.

### A descrição

A descrição tem uma forma fixa: um **cabeçalho**, um **bloco** por jogo detalhado e, se faltar espaço, uma **linha** por jogo antigo.

```csharp
private string Text(BroadcastPlan plan, ServerSummary server, IReadOnlyList<MatchDetails> matches)
{
    var site = hubSettings.Site;                                                                                      // (0)
    var header = server.Name + AppConsts.LineBreak + site + AppConsts.ServerPagePath + plan.Server;                   // (1)
    var blocks = matches.Select(match => Block(match, site)).ToList();                                                // (2)
    var lines = matches.Select(match => Line(match, site)).ToList();                                                  // (3)

    for (var detailed = matches.Count; detailed > 0; detailed--)                                                      // (4)
    {
        var text = Join(header, blocks.Take(detailed), lines.Skip(detailed));

        if (text.Length <= AppConsts.DescriptionMaxLength)
            return text;
    }

    var summary = Join(header, [], lines);                                                                            // (5)

    return summary.Length > AppConsts.DescriptionMaxLength ? summary[..AppConsts.DescriptionMaxLength] : summary;     // (6)
}
```

| # | Trecho | O que faz |
|---|---|---|
| 0 | `hubSettings.Site` | O endereço do site **sem a barra final**: `Stream:Hub:Url` com `TrimEnd('/')`. Desde 2026-12-24 essa conta mora em `HubSettings` (a propriedade `Site`), e não mais aqui nem no `Program.cs`, que a repetiam |
| 1 | `header` | Duas linhas: o nome do servidor e o endereço da página dele no site (`<site>/servers/<publicId>`) |
| 2 | `blocks` | A forma **longa** de cada jogo |
| 3 | `lines` | A forma **curta** de cada jogo |
| 4 | O laço | Tenta com **todos** os jogos detalhados. Se não couber em 5000 caracteres, tenta com um a menos (o mais antigo vira linha), e assim por diante |
| 5 | `summary` | Nem com um só jogo detalhado coube: todos viram linha |
| 6 | O corte | Último recurso: se nem assim couber, corta em 5000 |

Quem junta as três partes é `Join`, um método estático da mesma classe: o cabeçalho, os blocos e as linhas (estas juntas num parágrafo só), separados por uma linha em branco, já sem `<` e `>`. Até 2026-12-24 ele também se chamava `Text`, como o método acima, e a classe tinha dois métodos com o mesmo nome e papéis diferentes.

```csharp
private static string Join(string header, IEnumerable<string> blocks, IEnumerable<string> lines)
{
    var summary = string.Join(AppConsts.LineBreak, lines);

    var parts = blocks
        .Prepend(header)
        .Append(summary)
        .Where(part => part.Length > 0);

    var text = string.Join(AppConsts.BlockBreak, parts);

    return WithoutBrackets(text);
}
```

Um **bloco** (`Block`) e uma **linha** (`Line`):

```csharp
private static string Block(MatchDetails match, string site)
{
    var mvp = match.Mvp();

    var lines = match.Teams
        .Select(team => AppConsts.TeamLabel + team.Code + AppConsts.LabelSeparator + team.Names())
        .Prepend(match.Headline())
        .ToList();

    if (mvp is not null)
        lines.Add(AppConsts.MvpLabel + AppConsts.LabelSeparator + mvp.Player.Name);

    lines.Add(site + match.Url);

    return string.Join(AppConsts.LineBreak, lines);
}

private static string Line(MatchDetails match, string site)
{
    return match.Headline() + AppConsts.PartSeparator + site + match.Url;
}
```

#### Um exemplo exato

Com um jogo terminado, a descrição é esta, caractere por caractere (é a do teste `TheDescriptionTellsWhoPlayedTheScoreTheMvpAndWhereTheStatisticsAre`; site, servidor e nomes fictícios):

```text
Competitive 1
https://stats.example.com/servers/competitive-1

Dark Carnival | 812 x 640
Team A: Alice, Bob
Team B: Carol, Dave
MVP: Carol
https://stats.example.com/matches/7
```

| Linha | De onde vem |
|---|---|
| `Competitive 1` | `server.Name` |
| `https://stats.example.com/servers/competitive-1` | `Stream:Hub:Url` + `/servers/` + o identificador do servidor (`plan.Server`) |
| (linha em branco) | Separador entre partes (`BlockBreak`) |
| `Dark Carnival \| 812 x 640` | `match.Headline()`: campanha e placar |
| `Team A: Alice, Bob` | `Team ` + código do time + `: ` + os nomes, separados por vírgula |
| `Team B: Carol, Dave` | Idem, uma linha por time |
| `MVP: Carol` | Só aparece se houver MVP |
| `https://stats.example.com/matches/7` | O endereço do site + `match.Url` |

No começo da transmissão, sem nenhum mapa terminado, a descrição tem só as duas primeiras linhas.

#### Uma noite longa

Com vários jogos, os blocos vêm um depois do outro, **o mais novo em cima**, separados por uma linha em branco. Quando o texto passaria de 5000 caracteres, os jogos mais antigos são rebaixados a linhas, juntas no fim:

```text
Competitive 1
https://stats.example.com/servers/competitive-1

The Parish | 3120 x 2980
Team A: Alice, Bob, Erin, Frank
Team B: Carol, Dave, Gina, Hugo
MVP: Carol
https://stats.example.com/matches/60

Dead Center | 2410 x 2655
Team A: ...
Team B: ...
MVP: ...
https://stats.example.com/matches/59

        ... os outros jogos detalhados ...

Dark Carnival | 812 x 640 | https://stats.example.com/matches/2
No Mercy | 1904 x 2210 | https://stats.example.com/matches/1
```

(Exemplo montado à mão para mostrar a forma; os números são inventados.)

Ninguém some da descrição: o jogo antigo perde os nomes e o MVP, mas mantém a campanha, o placar e o endereço das estatísticas, onde está todo o resto. Quanto cabe? Um bloco com dois times de quatro jogadores fica na casa de 150 a 250 caracteres, conforme o tamanho dos nomes. Em 5000 caracteres cabem, então, umas duas dezenas de jogos detalhados (estimativa; depende dos nomes). O teste `TheOldestGamesBecomeOneLineEachWhenTheDescriptionWouldNotFit` usa **60** jogos: confere que o texto não passa de 5000, que pelo menos um jogo ficou detalhado, que nem todos ficaram, que o mais novo é um bloco e que a última linha é o jogo mais antigo, na forma curta.

Os rótulos `Team` e `MVP` são fixos, em inglês (`AppConsts.TeamLabel` e `AppConsts.MvpLabel`). Não há configuração para traduzi-los. Traduzir foi considerado, e em 2026-12-24 o dono do projeto decidiu **manter os rótulos em inglês**.

### Os limites, num lugar só

| Limite | Valor | Constante | Por quê |
|---|---|---|---|
| Tamanho do título | 100 caracteres | `TitleMaxLength` | O YouTube recusa um título maior |
| Tamanho da descrição | 5000 caracteres | `DescriptionMaxLength` | O YouTube recusa uma descrição maior |
| `<` e `>` | Removidos do título e da descrição | `OpeningBracket`, `ClosingBracket` | O YouTube recusa os dois caracteres |

Antes de 2026-12-24 o título não passava por nenhuma conferência. Como ele leva o nome do servidor, que vem do site, um nome comprido (ou com `<`) fazia o YouTube recusar a criação, e o diretor tentava de novo a cada 15 s, a partida inteira, sem nunca entrar no ar. O teste `WhatYouTubeRefusesStaysOutOfTheTitleAndTheDescription` usa um servidor chamado `<b>` + 200 letras + `</b>`: o título sai com exatamente 100 caracteres, e nem ele nem a descrição têm `<` ou `>`.

## `BroadcastJournal`: quando ler e quando escrever

Arquivo: [`Broadcasts/BroadcastJournal.cs`](../../src/L4D2MatchStream/Broadcasts/BroadcastJournal.cs)

O `BroadcastWriter` sabe escrever, mas não sabe de onde vêm os jogos nem quando o texto pode ir ao ar. Isso é com o diário (*journal*): ele acompanha **uma** transmissão do começo ao fim.

O diretor só o chama em três momentos:

| Método | Quando o diretor chama | O que faz |
|---|---|---|
| `Open(server, plan, delay)` | Ao criar a transmissão (`GoLiveAsync`) | Zera tudo, **guarda o plano**, anota a hora de início e devolve o **primeiro** título e a primeira descrição |
| `FollowAsync(broadcast, live)` | A cada verificação de `Live` (15 s) e a cada passo de `Draining` (1 s) | Lê o site quando é hora, agenda as mudanças e escreve as que venceram |
| `CloseAsync(broadcast)` | Logo antes de encerrar a transmissão | Lê o site uma última vez e escreve **já** o que faltar |

### O estado

```csharp
private readonly Dictionary<int, MatchDetails> matches = [];
private readonly Queue<ScheduledDescription> scheduled = new();
private ServerSummary? server;
private BroadcastPlan? plan;
private BroadcastDescription? written;
private BroadcastDescription? wanted;
private BroadcastDescription? sent;
private DateTimeOffset startedAt;
private DateTimeOffset nextRead;
private DateTimeOffset nextSend;
private TimeSpan delay;
```

O coração da classe são **três descrições** e **uma fila**. Vale entender cada uma antes de ler o código:

| Campo | Guarda | Em palavras |
|---|---|---|
| `written` | A última descrição que o redator produziu | "O que é **verdade agora**, no servidor" |
| `scheduled` | Uma fila de descrições, cada uma com o horário em que pode ir ao ar (`Due`) | "O que é verdade, mas o público **ainda não viu**" |
| `wanted` | A descrição mais recente cujo horário já venceu | "O que o público **já pode saber**" |
| `sent` | A última descrição que o YouTube aceitou | "O que **está escrito** na live" |
| `matches` | Os jogos desta transmissão, por identificador | |
| `server` | O servidor como o site o descreveu por último | `null` = o diário está fechado |
| `plan` | O plano de transmissão recebido no `Open` | "As regras **desta** transmissão": o molde do título e o identificador do servidor. Não é trocado até o próximo `Open` |
| `startedAt`, `delay` | Quando a transmissão começou, e o atraso dela | |
| `nextRead`, `nextSend` | Quando ler o site de novo; a partir de quando é permitido escrever no YouTube de novo | |

```mermaid
flowchart LR
    S(("site")) -->|"a cada MatchesInterval"| M["matches<br/>(os jogos desta transmissão)"]
    M --> W["BroadcastWriter.Write"]
    L["a campanha no ar<br/>(resposta ao vivo do site)"] --> W
    W -->|"mudou?"| WR["written<br/>(verdade agora)"]
    WR -->|"entra na fila com<br/>Due = agora + atraso"| Q["scheduled<br/>(esperando o atraso)"]
    Q -->|"Due venceu"| WA["wanted<br/>(o público já pode saber)"]
    WA -->|"diferente de sent,<br/>e já passaram 30 s"| Y(("YouTube"))
    Y -->|"aceitou"| SE["sent<br/>(o que está na live)"]
```

### `Open`: o começo

```csharp
public BroadcastDescription Open(ServerSummary playing, BroadcastPlan current, TimeSpan viewersDelay)
{
    matches.Clear();
    scheduled.Clear();

    server = playing;
    plan = current;                                              // (P)
    delay = viewersDelay;
    startedAt = time.GetLocalNow();                              // (1)
    nextRead = startedAt + hubSettings.MatchesInterval;          // (2)
    nextSend = startedAt;

    var description = writer.Write(current, playing, startedAt, []);   // (3)

    written = description;
    wanted = description;
    sent = description;                                          // (4)

    return description;
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `time.GetLocalNow()` | A hora de início, **local** | É ela que aparece no `{date}`, e por isso precisa do fuso do contêiner (`TZ`). Nas comparações com `lastMapAt`, o que conta é o instante, não o fuso |
| 2 | `nextRead = startedAt + MatchesInterval` | A primeira leitura das partidas é **um minuto depois** | No instante zero não há o que ler: nenhum mapa terminou depois do começo |
| P | `plan = current` | Guarda o plano do início | O diretor relê o plano do site a cada minuto, mas o diário **não** recebe as releituras: fica com este até a transmissão acabar. Uma transmissão no ar não troca de molde pela metade |
| 3 | `writer.Write(current, playing, startedAt, [])` | O primeiro texto, com a lista de jogos **vazia** | Título só com campanha e servidor; descrição só com o cabeçalho |
| 4 | `written = wanted = sent = description` | As três descrições começam iguais | O diretor vai criar a transmissão com esse texto. Do ponto de vista do diário, ele "já foi enviado" |

### `FollowAsync`: um passo do diário

```csharp
public async Task FollowAsync(Broadcast broadcast, ServerLive? live, CancellationToken cancellationToken)
{
    if (server is null || plan is null)                              // (1)
        return;

    var now = time.GetUtcNow();

    if (live is not null)                                            // (2)
        server = live.Server;

    if (now >= nextRead)                                             // (3)
    {
        await ReadMatchesAsync(plan.Server, cancellationToken);

        nextRead = now + hubSettings.MatchesInterval;
    }

    var description = writer.Write(plan, server, startedAt, Newest());   // (4)

    if (description != written)                                      // (5)
    {
        var later = new ScheduledDescription
        {
            Due = now + delay,
            Description = description
        };

        scheduled.Enqueue(later);

        written = description;
    }

    // What happens in the game reaches the viewers late, and so does what the title says about it.
    while (scheduled.TryPeek(out var next) && next.Due <= now)       // (6)
    {
        wanted = next.Description;

        scheduled.Dequeue();
    }

    if (wanted == sent || now < nextSend)                            // (7)
        return;

    nextSend = now + AppConsts.DescriptionSendInterval;              // (8)

    await SendAsync(broadcast, cancellationToken);
}
```

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| 1 | `if (server is null \|\| plan is null) return` | O diário está fechado | Chamar fora de uma transmissão não faz nada |
| 2 | `server = live.Server` | Atualiza a campanha (e o nome) com a última resposta ao vivo do site | É o que faz o título seguir a **campanha**. Se a consulta ao vivo falhou (`null`), fica o que já tinha |
| 3 | `ReadMatchesAsync(plan.Server, ...)` | A cada `MatchesInterval` (1 min): relê as partidas do servidor do plano | Veja abaixo. É o teste `TheMatchesReadAreTheOnesOfTheServerOfThePlan` |
| 4 | `writer.Write(...)` | Escreve o texto com o que se sabe **agora** | É barato: só monta texto |
| 5 | `description != written` | O texto mudou em relação ao último? | Se mudou, **não vai para o YouTube**: entra na fila, com `Due = agora + atraso` |
| 6 | O laço da fila | Tira da fila tudo o que já venceu; o último vira `wanted` | Se duas mudanças venceram juntas, só a mais nova interessa |
| 7 | `wanted == sent \|\| now < nextSend` | Nada novo para o público, ou cedo demais para escrever de novo | A comparação é por conteúdo (`record`) |
| 8 | `nextSend = now + 30 s` e `SendAsync` | Escreve no YouTube | O intervalo é armado **antes** do envio: dando certo ou errado, a próxima tentativa só vem 30 s depois |

A única linha de comentário do método é também a única do programa inteiro, e diz o porquê: *o que acontece no jogo chega ao público atrasado, e o que o título diz sobre isso também*.

### `ReadMatchesAsync`: o que entra na transmissão

```csharp
private async Task ReadMatchesAsync(string publicId, CancellationToken cancellationToken)
{
    var summaries = await hub.MatchesAsync(publicId, cancellationToken);

    if (summaries is null)                                           // (1)
        return;

    var played = summaries
        .Where(summary => summary.LastMapAt >= startedAt)            // (2)
        .ToList();

    var gone = matches.Keys
        .Except(played.Select(summary => summary.Id))                // (3)
        .ToList();

    foreach (var id in gone)
        matches.Remove(id);

    foreach (var summary in played)
    {
        if (matches.TryGetValue(summary.Id, out var known) && known.LastMapAt == summary.LastMapAt)   // (4)
            continue;

        var details = await hub.MatchAsync(summary.Id, cancellationToken);                            // (5)

        if (details is not null)
            matches[summary.Id] = details;
    }
}
```

| # | Trecho | Regra | Por quê |
|---|---|---|---|
| 1 | `summaries is null` | O site não respondeu: **fica tudo como está** | Uma queda do site não apaga o que já foi lido nem faz o título voltar atrás (teste `ASiteThatCannotBeReachedKeepsWhatWasAlreadyRead`) |
| 2 | `LastMapAt >= startedAt` | Só entram partidas cujo último mapa terminou **depois** de a transmissão começar | A partida de ontem, ou a que acabou cinco minutos antes de a live abrir, não pertence a este vídeo (teste `AGameThatEndedBeforeTheBroadcastStaysOut`) |
| 3 | `gone` | Uma partida conhecida que sumiu da lista é esquecida | Se um administrador apagar a partida no site, ela sai da descrição |
| 4 | `known.LastMapAt == summary.LastMapAt` | Se o último mapa conhecido é o mesmo, **não relê** o detalhe | O detalhe só muda quando um mapa termina |
| 5 | `hub.MatchAsync` | Lê o detalhe só das partidas novas ou que ganharam um mapa | Uma chamada por mapa terminado, e não uma por minuto por partida |

O resultado em números, numa noite: **uma** chamada à lista por minuto, mais **uma** chamada de detalhe a cada mapa que termina. O teste `WhatDidNotChangeIsNeitherReadNorSentAgain` roda 10 minutos com uma partida parada: um único detalhe lido, uma única mudança escrita.

### `SendAsync` e `CloseAsync`

```csharp
private async Task SendAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (wanted is null)
        return;

    try
    {
        await broadcasts.UpdateAsync(broadcast, wanted, cancellationToken);

        sent = wanted;                                                                  // (1)

        logger.LogInformation("The title of the broadcast became \"{Title}\".", wanted.Title);
    }
    catch (HttpRequestException exception)                                              // (2)
    {
        logger.LogWarning("The title and the description of the broadcast could not be changed: {Message}", exception.Message);
    }
}

public async Task CloseAsync(Broadcast broadcast, CancellationToken cancellationToken)
{
    if (server is null || plan is null)
        return;

    await ReadMatchesAsync(plan.Server, cancellationToken);                             // (3)

    scheduled.Clear();                                                                  // (4)

    wanted = writer.Write(plan, server, startedAt, Newest());

    // No server means the journal is closed: nothing is followed or closed again until it is opened.
    server = null;                                                                      // (5)

    if (wanted != sent)
        await SendAsync(broadcast, cancellationToken);
}
```

| # | Trecho | O que faz |
|---|---|---|
| 1 | `sent = wanted` | Só depois de o YouTube aceitar. É isso que torna a nova tentativa automática |
| 2 | O `catch` | O YouTube recusou, demorou demais ou respondeu algo que não dá para ler: um aviso no log, com o motivo na mensagem. `sent` **não muda**, então `wanted != sent` continua verdadeiro e o próximo `FollowAsync` (depois dos 30 s) tenta de novo. É o teste `AChangeThatYouTubeRefusesIsSentAgain`. Há **um** `catch` só porque o serviço de transmissões entrega toda falha como `HttpRequestException` ([página 06](06-transmissoes-youtube-e-rtmp.md#todas-as-falhas-viram-httprequestexception)). Entre a manhã e a noite de 2026-12-24 havia um segundo, `catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)`, para o tempo limite; ele saiu quando a troca de tipo passou para dentro do serviço |
| 3 | `ReadMatchesAsync` em `CloseAsync` | Uma última leitura, **fora** do intervalo de um minuto |
| 4 | `scheduled.Clear()` | Joga fora a fila de espera: o que vale agora é o texto final |
| 5 | `server = null` | Fecha o diário. Um `FollowAsync` ou outro `CloseAsync` depois disso não faz nada, até o próximo `Open`. Desde 2026-12-24 um comentário no código diz isso |

Por que o fechamento **não espera** o atraso? Porque `CloseAsync` só é chamado quando a transmissão vai ser encerrada: a fila de vídeo já esvaziou (ou o prazo venceu), e o público já viu tudo o que havia para ver. Segurar o último resultado seria perder a única chance de escrevê-lo: depois do encerramento ninguém mais mexe nessa live. É o teste `ClosingSendsWhatIsKnownWithoutWaiting`, e, pelo lado do diretor, `TheScoreOfTheLastMapIsOnTheBroadcastBeforeItEnds`.

Com um destino RTMP, `UpdateAsync` não faz nada, mas a linha `The title of the broadcast became "..."` sai no log do mesmo jeito. É como o título foi visto funcionar no teste de 2026-12-24.

## Uma mudança de placar, do mapa ao título

Com os padrões (`MatchesInterval` 1 min, atraso de 1 min, verificação a cada 15 s). Os horários são fictícios.

```mermaid
sequenceDiagram
    participant J as Jogo (servidor)
    participant S as Site
    participant D as BroadcastJournal
    participant Y as YouTube
    participant P as Público

    Note over J: 20:30:00 o mapa termina
    J->>S: as estatísticas do mapa
    Note over D: 20:30:40 leitura das partidas (uma por minuto)
    D->>S: GET matches?server=...
    S-->>D: lastMapAt mudou
    D->>S: GET matches/{id}
    S-->>D: placar, times, prêmios
    Note over D: o texto mudou: entra na fila<br/>Due = 20:31:40
    Note over P: 20:31:02 o público vê o mapa terminar<br/>(1 min + um segmento depois)
    Note over D: 20:31:45 primeira verificação depois do Due
    D->>Y: PUT liveBroadcasts (título e descrição)
    Note over P: o título mostra o placar novo
```

| Parcela | Quanto | De onde vem |
|---|---|---|
| Do fim do mapa até o site ter as estatísticas | Depende do servidor de jogo e do site | Fora deste programa |
| Até o diário ler | De 0 a 1 min | `Stream:Hub:MatchesInterval` |
| A espera do atraso | O atraso da transmissão (1 min por padrão; 60 a 900 s) | `Due = agora + delay` |
| Até a verificação seguinte | De 0 a 15 s | O diário só roda a cada `CheckInterval` em `Live` |
| O intervalo entre duas escritas | Até 30 s, se outra mudança acabou de ser escrita | `DescriptionSendInterval` |

No teste de 2026-12-24, com um atraso de **90 s** vindo do site (de mentira), o título virou `Dark Carnival 812 x 640 | Local test` **2 min 34 s** depois de a transmissão entrar no ar: 1 min até as partidas serem lidas, mais os 90 s de atraso.

A garantia que importa é de um lado só: o título **nunca** muda antes de `atraso` depois de o programa saber da novidade, e o programa só sabe depois que o mapa terminou.

## Os limites, ditos sem enfeite

| Limite | O que significa na prática |
|---|---|
| **O placar segue as estatísticas** | O título muda quando um **mapa termina**, não durante a rodada. Entre dois mapas, o placar do título é o do fim do mapa anterior. O programa não lê o placar ao vivo do jogo |
| **O último mapa pode chegar tarde ao site** | O site só recebe o último mapa de um jogo quando a **rodada seguinte começa**. Se todo mundo sair do servidor logo depois da final, esse mapa não chega a tempo, e o último resultado pode **faltar** na descrição do vídeo, mesmo com a leitura extra do `CloseAsync` |
| **Pouco visto contra o YouTube** | Até 2026-12-24 a chamada de atualização tinha sido conferida só contra o servidor HTTP de mentira. Na primeira live de verdade (2026-12-25) o YouTube aceitou o corpo como está: a campanha entrou no título alguns minutos depois do começo. Não se sabe, por observação, quanto tempo o título novo leva para aparecer a quem está assistindo. E o placar no título e o conteúdo da descrição **não foram registrados** nessa live |
| **Só a primeira página das partidas é lida** | A lista vem paginada (25 por página, no exemplo). O programa não pede a página seguinte. Um servidor com mais partidas que isso numa única transmissão perderia as mais antigas na descrição (leitura do código) |
| **Dois jogos seguidos na mesma campanha** | O placar do jogo anterior fica no título até o primeiro mapa do novo terminar (leitura do código) |
| **A partida que já estava em andamento** | Se a transmissão começa no meio de um jogo, ele só entra quando o próximo mapa dele terminar; a partir daí aparece com o placar acumulado do jogo inteiro |
| **O título acompanha o `delay`, o vídeo um pouco mais** | O vídeo chega ao público com o atraso mais a duração de um segmento e a latência do YouTube. O título é segurado pelo atraso exato. Na situação mais apertada, o título poderia mudar poucos segundos antes de o público ver a tela de fim do mapa (leitura do código, não medido) |

## As configurações e as constantes

| Nome | Padrão | Onde | O que controla |
|---|---|---|---|
| `title`, no plano | `{campaign} {score} \| {server}` (padrão do site) | O site: **Título da transmissão**, na aba **Transmissão** do servidor de jogo | O molde do título |
| `server`, no plano | — | O site: o identificador público do servidor de jogo | De qual servidor ler as partidas, e o endereço da página dele na descrição |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Configuração | De quanto em quanto tempo as partidas do servidor são lidas |
| `Stream:Hub:Url` | — | Configuração | Além de dizer a quem perguntar, forma os endereços que aparecem na descrição |
| `DescriptionSendInterval` | 30 s | `AppConsts` | O intervalo mínimo entre duas escritas no YouTube |
| `TitleMaxLength` / `DescriptionMaxLength` | 100 / 5000 | `AppConsts` | Os limites do YouTube |
| `TitleDateFormat` | `yyyy-MM-dd HH:mm` | `AppConsts` | O formato do `{date}` |
| `ScoreSeparator`, `PartSeparator`, `NameSeparator`, `LabelSeparator` | ` x `, ` \| `, `, `, `: ` | `AppConsts` | A pontuação do texto |
| `TeamLabel`, `MvpLabel` | `Team `, `MVP` | `AppConsts` | Os rótulos da descrição |

Para trocar o molde de um servidor, um administrador abre o servidor de jogo na administração do site, aba **Transmissão**, e escreve o molde em **Título da transmissão**, por exemplo:

```text
{server} - {campaign} {score}
```

Não há mais variável no `.env` para isso (`Stream__Broadcast__Title` foi apagada, e uma que tenha sobrado num arquivo antigo não é lida). O que acontece depois de salvar:

| Situação | Quando o molde novo vale |
|---|---|
| Não há transmissão no ar | Na próxima: o diretor lê o plano novo em até um minuto, e o `GoLiveAsync` seguinte o entrega ao diário |
| Há uma transmissão no ar | **Não vale para ela.** O diário guardou o plano do início. Vale para a próxima transmissão |

O `{date}` continua disponível para quem quiser a data no título (`{campaign} {score} | {server} | {date}`), mas não está mais no padrão.

## 🧪 Experimente

**1. Rode os testes e leia os nomes.** Eles contam as regras em frases:

```bash
dotnet test --filter "FullyQualifiedName~BroadcastWriterTests|FullyQualifiedName~BroadcastJournalTests"
```

São 16 testes (8 de cada classe), contados no código-fonte.

**2. Tire o atraso do título e veja o teste que o protege.** Numa cópia local, em `FollowAsync`, troque `Due = now + delay` por `Due = now` e rode de novo. Deve falhar `TheScoreReachesTheTitleAsLateAsTheVideo`: ele exige que **nada** seja escrito até faltar 1 s para o atraso vencer. Desfaça a mudança.

**3. Tire a comparação de campanha.** Em `Title`, troque a linha do `isOnAir` por `var isOnAir = newest is not null;`. Deve falhar `TheScoreOfTheGameBeforeStaysOutOfTheTitle`. Desfaça.

**4. Veja o que o site devolve.** As duas rotas são públicas:

```bash
curl -s "https://<endereço do site>/api/v1/matches?server=<publicId>"
curl -s "https://<endereço do site>/api/v1/matches/<id>"
```

Procure `lastMapAt` na primeira e `teams[].score` e `statistics.mvpSiDamage` na segunda.

**5. Veja o título no log, sem YouTube.** Com `Kind = Rtmp`, procure no log do contêiner:

```bash
docker compose logs servidor-1 | grep "The title of the broadcast became"
```

## Por que foi feito assim

| Decisão (visível no código) | O que ela traz |
|---|---|
| Duas classes: uma escreve, a outra decide quando | O redator é lógica pura e se testa com dados escritos à mão; o diário se testa com um relógio de mentira. Nenhuma das duas precisa de rede |
| O placar vem das **estatísticas do site**, e não do jogo | O programa já fala com o site, por uma rota pública. Ler o placar ao vivo exigiria outra fonte e daria um placar que muda no meio da rodada, mais difícil de atrasar com segurança |
| Ler a lista a cada minuto e o detalhe só quando `lastMapAt` muda | Uma chamada leve por minuto; a pesada só quando há novidade |
| O atraso do texto é o **mesmo** atraso do vídeo | Uma regra só para o que o público vê e para o que o público lê |
| Três descrições (`written`, `wanted`, `sent`) em vez de uma | Separa três perguntas: o que é verdade, o que o público já pode saber, o que o YouTube tem. Cada falha mexe em uma só |
| No máximo uma escrita a cada 30 s, e só quando o texto muda | A API não é chamada à toa, e uma falha repetida não vira uma enxurrada |
| Falha ao escrever vira aviso e nova tentativa | O título é enfeite; a live não pode cair por causa dele |
| No fim, escrever na hora | Depois do encerramento não há segunda chance |
| Rebaixar os jogos antigos a uma linha, em vez de cortar o texto | Todo jogo da noite continua na descrição, com o endereço das estatísticas |
| Limpar e cortar **no redator** | O limite do YouTube é respeitado antes de a requisição sair; um nome de servidor comprido não impede mais a live |
| O molde do título no site, por servidor (2026-12-24) | Quem administra o servidor de jogo muda o título pela tela, sem acesso à máquina. É a preferência do dono do projeto: configurar pela interface do site e pelo banco, como o resto, e não em arquivos `.env` |
| O diário guarda o plano do início | Uma live não muda de molde no meio. O preço: para ver um molde novo, é preciso esperar a próxima transmissão |

A ficha de fatos não registra alternativas avaliadas para esta parte.

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| O site cair durante a live? | A leitura devolve `null` e nada muda: o título e a descrição ficam como estavam. Quando o site voltar, a próxima leitura traz o que faltou |
| O YouTube recusar a mudança (cota esgotada, erro 500)? | Aviso `The title and the description of the broadcast could not be changed: ...` e nova tentativa a cada 30 s. O vídeo segue |
| Dois mapas terminarem dentro de um mesmo minuto? | A leitura seguinte traz o estado mais novo; só uma mudança é agendada |
| Duas mudanças vencerem na mesma verificação? | O laço da fila consome as duas e só a mais nova vira `wanted`: uma escrita só |
| A campanha mudar e o primeiro mapa ainda não tiver terminado? | O título passa a `<campanha nova> \| <servidor>`, sem placar, um atraso depois da troca (teste `TheTitleFollowsTheCampaignOnAir`) |
| Nenhum jogador tiver prêmio de MVP? | O bloco sai sem a linha `MVP:` (teste `AGameWithoutAwardsHasNoMvp`) |
| O nome de um jogador tiver `<` ou `>`? | Os dois caracteres são removidos da descrição inteira |
| O nome do servidor tiver 200 caracteres? | O título é cortado em 100. A descrição não é cortada por isso: ela só perde os `<` e `>` |
| Um administrador apagar uma partida no site durante a live? | Na leitura seguinte ela some da lista, é esquecida, e a descrição é reescrita sem ela (um atraso depois) |
| A transmissão durar a noite inteira, com dez jogos? | A descrição lista os dez. Se passar de 5000 caracteres, os mais antigos viram uma linha cada |
| Eu puser `Stream:Hub:MatchesInterval=00:00:10`? | O placar chega ao título até 50 s mais cedo (ainda com o atraso). Em troca, são seis chamadas à lista por minuto, por contêiner |
| Eu configurar um molde sem nenhum placeholder? | O título fica fixo. A descrição continua acompanhando os jogos |
| Alguém mudar o molde no site durante a live? | O título desta live continua no molde antigo até ela acabar. A próxima transmissão usa o novo |
| O molde do site tiver `<` ou `>`, ou resultar num título com mais de 100 caracteres? | O redator tira os dois caracteres e corta em 100, como sempre. O site já limita o **molde** a 100 caracteres, mas o título depois das trocas pode ficar maior que o molde |
| Sobrar `Stream__Broadcast__Title` num `.env` antigo? | Nada: ninguém lê essa variável. O título segue o plano |
| O programa for parado no meio da live? | `StopAsync` do diretor passa por `EndBroadcastAsync`, que chama `CloseAsync`: o último resultado conhecido é escrito antes do encerramento, se der tempo dentro dos 45 s da parada |
| Todos saírem logo depois da final? | É o limite da tabela acima: o site pode ainda não ter o último mapa, e a descrição fica sem o resultado final |

## Testes do módulo

### `BroadcastWriterTests` — 8 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Broadcasts/BroadcastWriterTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/BroadcastWriterTests.cs). Usam o servidor fictício `Competitive 1` jogando `Dark Carnival`, o site `https://stats.example.com/` (`Plans.Site` com uma barra no fim), um plano de mentira (`Plans.Of(...)`, servidor `competitive-1`, molde padrão) e as partidas de `Games.Of(...)` (Time A: Alice e Bob; Time B: Carol e Dave).

| Teste | O que prova |
|---|---|
| `TheTitleHasTheCampaignAndTheServerWhileNoMapHasEnded` | Sem jogos: `Dark Carnival \| Competitive 1` (o `{score}` vazio não deixa espaço sobrando) |
| `TheTitleFollowsTheTemplateOfThePlan` | Com o molde `{server} {date} - {campaign}` no plano: `Competitive 1 2026-12-23 20:00 - Dark Carnival` |
| `TheTitleHasTheScoreOfTheGameOnAir` | Com um jogo da mesma campanha: `Dark Carnival 812 x 640 \| Competitive 1` |
| `TheScoreOfTheGameBeforeStaysOutOfTheTitle` | Com um jogo de **outra** campanha (`The Parish`): o placar fica de fora |
| `TheDescriptionTellsWhoPlayedTheScoreTheMvpAndWhereTheStatisticsAre` | A descrição inteira, caractere por caractere (o exemplo exato desta página) |
| `AGameWithoutAwardsHasNoMvp` | Um jogo em que ninguém tem prêmio: o texto não contém `MVP` |
| `TheOldestGamesBecomeOneLineEachWhenTheDescriptionWouldNotFit` | 60 jogos: no máximo 5000 caracteres; alguns detalhados, não todos; o mais novo é um bloco; a última linha é o mais antigo, na forma curta |
| `WhatYouTubeRefusesStaysOutOfTheTitleAndTheDescription` | Servidor chamado `<b>` + 200 letras + `</b>`: título com 100 caracteres; nenhum `<` ou `>` no título nem na descrição |

### `BroadcastJournalTests` — 8 testes

Arquivo: [`tests/L4D2MatchStream.Tests/Broadcasts/BroadcastJournalTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/BroadcastJournalTests.cs). Um diário de verdade, com `FakeHubClient`, `FakeBroadcastService`, um relógio de mentira, `MatchesInterval` de 1 min e um atraso de **2 min**. O teste avança o relógio de segundo em segundo, chamando `FollowAsync` a cada um.

| Teste | Cenário | O que prova |
|---|---|---|
| `TheScoreReachesTheTitleAsLateAsTheVideo` | Um mapa termina logo depois da abertura | Até 1 s antes de `1 min + 2 min`: **nenhuma** escrita. Dois segundos depois: uma escrita, com o placar no título e `MVP: Carol` na descrição |
| `WhatDidNotChangeIsNeitherReadNorSentAgain` | O mesmo, por 10 min | Uma escrita só, e o detalhe da partida foi lido **uma** vez |
| `TheMatchesReadAreTheOnesOfTheServerOfThePlan` | Abre, acompanha por 1 min e fecha | As duas leituras da lista (a do minuto e a do fechamento) pediram `competitive-1`, o servidor do plano |
| `AGameThatEndedBeforeTheBroadcastStaysOut` | O site lista uma partida terminada 1 min antes da abertura | 10 min depois, nenhuma escrita |
| `TheTitleFollowsTheCampaignOnAir` | A resposta ao vivo passa a dizer `The Parish` | Um atraso depois, o título é `The Parish \| Competitive 1` |
| `AChangeThatYouTubeRefusesIsSentAgain` | O YouTube recusa por 5 min, depois aceita | Nenhuma escrita registrada enquanto recusa; depois, a escrita certa |
| `ASiteThatCannotBeReachedKeepsWhatWasAlreadyRead` | Depois de escrever o placar, o site sai do ar por 10 min | Continua havendo uma escrita só: o placar não é desfeito |
| `ClosingSendsWhatIsKnownWithoutWaiting` | Um mapa termina e o diário é fechado em seguida | O placar é escrito na hora, sem esperar o minuto da leitura nem os 2 min do atraso |

### O resto

| O quê | Como é exercitado |
|---|---|
| As duas rotas novas do site | `HubClientTests`: `TheMatchesOfTheServerAreRead`, `AMatchIsReadWithItsTeamsItsScoreAndItsAwards`, `ASiteThatCannotBeReachedHasNoMatches` ([página 02](02-hub-e-deteccao-de-partida.md)) |
| A chamada de atualização | `YouTubeBroadcastServiceTests`: três testes ([página 06](06-transmissoes-youtube-e-rtmp.md)) |
| O diário ligado ao diretor | `StreamDirectorTests.TheTitleHasTheCampaignAndTheServer`, `TheTitleFollowsTheTemplateOfThePlan`, `TheTitleFitsWhatYouTubeTakes`, `TheScoreOfTheLastMapIsOnTheBroadcastBeforeItEnds` ([página 07](07-diretor-da-sessao.md)) |
| Na máquina real | Segunda rodada, 2026-12-24: site de mentira, destino RTMP, título visto no log ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)) |
| Contra o YouTube | Primeira live de verdade, 2026-12-25: o título ganhou o nome da campanha alguns minutos depois do começo. O placar no título depois de um mapa terminar e o conteúdo da descrição: **não registrados**, continuam não testados |

## ✅ Autoavaliação

1. Um mapa termina às 20:30:00 e o programa fica sabendo às 20:30:40. Com atraso de 1 min, a partir de que horas o título pode mudar? Por que não antes?
   <details><summary>Resposta</summary>A partir das 20:31:40 (<code>Due = agora + atraso</code>, contado de quando o programa soube). Antes disso o público ainda não viu o mapa terminar: o vídeo chega com o mesmo atraso, e o título contaria o resultado antes da imagem.</details>
2. Qual é a diferença entre `written`, `wanted` e `sent`?
   <details><summary>Resposta</summary><code>written</code> é o que é verdade agora (o último texto que o redator produziu). <code>wanted</code> é o texto mais recente cujo atraso já venceu: o que o público já pode saber. <code>sent</code> é o que o YouTube aceitou por último. Uma mudança passa de <code>written</code> para a fila, da fila para <code>wanted</code>, e vira <code>sent</code> quando o YouTube aceita.</details>
3. Por que só entram na descrição as partidas com `lastMapAt >= startedAt`?
   <details><summary>Resposta</summary>Porque a lista do site traz todas as partidas do servidor, as de ontem inclusive. A que terminou antes de a transmissão começar não está neste vídeo.</details>
4. Quantas vezes o detalhe de uma partida é lido ao longo de um jogo de cinco mapas?
   <details><summary>Resposta</summary>Uma vez por mapa terminado que o site recebe: o detalhe só é relido quando o <code>lastMapAt</code> da lista é diferente do conhecido. A lista, essa sim, é lida a cada minuto.</details>
5. O jogo de `Dark Carnival` acabou em 2850 x 2400 e começou um de `The Parish`. O que o título mostra antes de o primeiro mapa do novo jogo terminar, e por quê?
   <details><summary>Resposta</summary><code>The Parish | Competitive 1</code>, sem placar. O jogo mais novo que o site conhece ainda é o de <code>Dark Carnival</code>; como a campanha dele é diferente da que está no ar, o placar fica de fora.</details>
6. Dois jogadores têm 2 prêmios de MVP cada; um causou 900 de dano aos infectados especiais e o outro 1200. Quem é o MVP? E se ninguém tivesse prêmio?
   <details><summary>Resposta</summary>O de 1200: mais prêmios primeiro, depois mais dano. Sem nenhum prêmio não há MVP, e a linha <code>MVP:</code> não aparece.</details>
7. A descrição de uma noite com 30 jogos passaria de 5000 caracteres. O que o redator faz?
   <details><summary>Resposta</summary>Tenta com todos os jogos detalhados; não cabendo, rebaixa o mais antigo a uma linha (campanha, placar e endereço) e tenta de novo, até caber. Se nem com todos em uma linha couber, corta em 5000.</details>
8. O YouTube respondeu 403 à mudança de título. O que acontece com a live e com a mudança?
   <details><summary>Resposta</summary>A live segue: o erro vira um aviso no log, dentro do diário. Como <code>sent</code> não mudou, a mesma mudança é tentada de novo depois de 30 s, a cada verificação, até dar certo.</details>
9. Um administrador troca o **Título da transmissão** no site às 21:00, com uma live no ar desde as 20:00. Quando o título muda?
   <details><summary>Resposta</summary>Nesta live, não muda de molde: o diário guardou o plano com que a transmissão começou e escreve com ele até o fim (o placar e a campanha continuam sendo atualizados, no molde antigo). O molde novo vale a partir da próxima transmissão.</details>
10. Diga dois limites desta funcionalidade que um operador precisa conhecer.
   <details><summary>Resposta</summary>O placar só muda quando um mapa termina (segue as estatísticas, não o jogo ao vivo). O último mapa de um jogo só chega ao site quando a rodada seguinte começa, então o resultado final pode faltar se todos saírem logo depois da final. E, contra o YouTube de verdade, só se viu a campanha entrar no título (primeira live, 2026-12-25): o placar no título e o conteúdo da descrição não foram registrados.</details>
