# Addons e fontes

[← Título e descrição da transmissão](12-titulo-e-descricao-da-transmissao.md) · [Início](../README.md) · Próximo: [A HUD da transmissão →](14-hud-da-transmissao.md)

Arquivos: [`Addons/WorkshopInstaller.cs`](../../src/L4D2MatchStream/Addons/WorkshopInstaller.cs) · [`Addons/FontInstaller.cs`](../../src/L4D2MatchStream/Addons/FontInstaller.cs) · [`Addons/AddonWorker.cs`](../../src/L4D2MatchStream/Addons/AddonWorker.cs) · [`Addons/Models/`](../../src/L4D2MatchStream/Addons/Models/) · [`Settings/AddonSettings.cs`](../../src/L4D2MatchStream/Settings/AddonSettings.cs) · [`AppConsts.Addons.cs`](../../src/L4D2MatchStream/AppConsts.Addons.cs) · [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o programa instala sozinho os addons e as fontes do jogo a partir de duas listas nas configurações: pergunta à Steam onde está o arquivo de cada item da Workshop, baixa o que falta ou mudou, remove o que saiu da lista, nunca mexe com o jogo aberto, e uma máquina reinstalada recebe tudo de volta sem nenhum passo manual.

> 📌 **Estado: publicado na noite de 2026-12-25.** O pull request #11 levou à `main` tudo o que esta página descreve, e a imagem publicada tem o instalador. O que foi visto: os testes unitários (23 dos 204 de então eram desta página; hoje são 43 de 370); antes da publicação, o programa novo rodando **uma vez** dentro do contêiner de verdade, ao lado do publicado, e um teste em produção com um jogador e os addons que ele deixou na pasta; e, na noite da publicação, os addons instalados pela imagem publicada (o HUD, as texturas em alta definição e o céu) carregados pelo jogo, conectado como narrador ao servidor de verdade, com modo de partida. **Não testado:** uma partida inteira com 8 jogadores e os addons, e outros modos de partida. O registro está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25).

> 📌 **Desde 2026-12-30 a HUD da transmissão não é mais um addon:** o programa a desenha sobre o vídeo ([A HUD da transmissão](14-hud-da-transmissao.md)). A The Neutral Casting HUD, a fonte Highway Gothic e os comandos `-score` e `+score` desta página saíram do modelo de configuração. O que ela conta sobre eles fica como registro de como era; o instalador continua o mesmo, com os outros addons.

## Para que serve

A conta de transmissão é *caster* no servidor de jogo, e um modo de partida deixa os addons de um caster carregarem ([Plugin da câmera](09-plugin-stream-camera.md)). É assim que a transmissão ganha a HUD de casting, com os dois times e o placar no topo da imagem.

Até 2026-12-25 o arquivo da HUD e a fonte dela eram **copiados à mão** para o volume do contêiner ([ponto de atenção 29](../06-pontos-de-atencao.md#29-a-hud-de-casting-depende-de-arquivos-de-terceiros-no-volume-e-até-2026-12-24-só-tinha-sido-testada-com-bots)). Isso tinha três defeitos:

| Defeito | O que a mudança faz |
|---|---|
| Um volume novo (máquina reinstalada, segundo servidor) vinha sem a HUD, e ninguém era avisado | As listas ficam nas configurações: o programa baixa o que falta ao iniciar |
| O autor publica uma versão nova, e a máquina fica com a antiga | O programa confere a cada seis horas e baixa de novo o item que mudou |
| Tirar um addon era apagar um arquivo dentro do volume | Sair da lista basta: o programa remove o que ele mesmo trouxe |

> 💡 **Analogia.** É uma lista de compras presa na geladeira. O programa confere a despensa contra a lista: compra o que falta, troca o que venceu e joga fora o que saiu da lista. O que alguém pôs na despensa por conta própria ele não toca. A analogia deixa de valer num ponto: ele só vai às compras quando o jogo está fechado, para não disputar a conexão com a transmissão.

Quatro classes dividem o trabalho:

| Classe | Responde a | Toca o mundo externo? | Testes |
|---|---|---|---|
| `WorkshopInstaller` | "A pasta de addons está igual à lista?" | Sim: a API pública da Steam, o endereço de cada arquivo e a pasta de addons | 13 métodos, 16 casos |
| `FontInstaller` | "As fontes da lista já foram instaladas?" | Sim: o endereço de cada fonte e a pasta das fontes | 8 métodos, 9 casos |
| `ChatFontInstaller` (2026-12-27) | "O addon da fonte do chat está montado, do tamanho pedido?" | Sim: o pacote do jogo e a pasta de addons. Nenhuma rede | 13 métodos, 17 casos |
| `AddonWorker` | "**Quando** conferir?" | Só pelas três de cima e pelo `IGameClient` | 1 |

Nenhuma delas tem interface: ninguém mais no programa as usa. O diretor da sessão não sabe que elas existem.

## As configurações

A seção é `Stream:Addons`, lida para a classe `AddonSettings`:

```csharp
public class AddonSettings
{
    public string Directory { get; init; } = string.Empty;

    public string[] Workshop { get; init; } = [];

    public string FontsDirectory { get; init; } = string.Empty;

    public string[] Fonts { get; init; } = [];

    public int ChatFontPercent { get; init; } = AppConsts.ChatFontGamePercent;
}
```

| Chave | Padrão | Na imagem | Efeito | Quem usa |
|---|---|---|---|---|
| `Stream:Addons:Directory` | vazio | `/home/stream/.steam/debian-installation/steamapps/common/Left 4 Dead 2/left4dead2/addons` | A pasta de addons do jogo. Vazia, nenhum addon é instalado nem removido | `WorkshopInstaller` |
| `Stream:Addons:Workshop` | lista vazia | — | Os números dos itens da Workshop da Steam: o número no fim do endereço de cada item | `WorkshopInstaller` |
| `Stream:Addons:FontsDirectory` | vazio | `/home/stream/.fonts` | A pasta das fontes do jogo | `FontInstaller` |
| `Stream:Addons:Fonts` | lista vazia | — | Endereços `https` de um arquivo de fonte (`.ttf`, `.otf`) ou de um `.zip` com fontes | `FontInstaller` |
| `Stream:Addons:ChatFontPercent` | `100` | — | O tamanho da fonte do chat do jogo, em porcentagem do tamanho que o jogo dá a ela. `100` deixa o chat como é | `ChatFontInstaller` |

A divisão é a mesma do resto da configuração da máquina ([Inicialização e configuração](01-inicializacao-e-configuracao.md)): a imagem diz **onde** ficam as pastas, que são iguais em todo contêiner, e cada servidor diz **o que** quer nelas. Um contêiner só precisa da lista.

As listas são variáveis de ambiente com índice, como toda lista da configuração do .NET:

```ini
Stream__Addons__Workshop__0=545743473
Stream__Addons__Fonts__0=https://dl.dafont.com/dl/?f=highway_gothic
```

Elas não são segredo, e por isso moram num arquivo à parte, que esta página explica em [O segundo arquivo de configurações](#o-segundo-arquivo-de-configurações).

## `WorkshopInstaller`: a pasta igual à lista

O método público é um só, `InstallAsync`, e devolve `true` quando a pasta ficou como a lista pede.

```csharp
public async Task<bool> InstallAsync(CancellationToken cancellationToken)
{
    if (settings.Directory.Length == 0)                                    // (1)
        return true;

    // The folder only exists after the game was installed, at the first sign-in to Steam.
    if (!Directory.Exists(settings.Directory))                             // (2)
        return false;

    var ids = settings.Workshop
        .Where(id => Regex.IsMatch(id, AppConsts.WorkshopIdPattern))       // (3)
        .Distinct()
        .ToList();

    if (ids.Count != settings.Workshop.Length)
        logger.LogWarning("The Workshop items are numbers, one each: the others in Stream:Addons:Workshop were left out.");

    var files = ids.Count == 0 ? [] : await FilesAsync(ids, cancellationToken);   // (4)

    if (files is null)                                                     // (5)
        return false;

    var installed = true;

    foreach (var id in ids)                                                // (6)
    {
        var file = files.FirstOrDefault(found => found.Id == id);

        installed &= file is not null && await InstallAsync(file, cancellationToken);
    }

    RemoveWhatLeftTheList(ids);                                            // (7)

    return installed;
}
```

(Os números entre parênteses são desta página; no arquivo não há esses comentários.)

| # | O que faz | Por quê |
|---|---|---|
| 1 | Sem pasta configurada, não faz nada e responde "tudo certo" | É o caso do programa fora do contêiner (no Windows, nos testes do diretor): a imagem é quem diz a pasta |
| 2 | Se a pasta não existe, responde "não deu" | A pasta só aparece depois que o jogo foi instalado, no primeiro login na Steam. "Não deu" faz o `AddonWorker` tentar de novo em dez minutos |
| 3 | Só passam itens que são **números** (`\A[0-9]{1,20}\z`), sem repetição | O número entra no nome de um arquivo e num pedido à Steam. Um valor como `../outside` nunca chega a nenhum dos dois. O aviso sai quando a lista encolheu: por um valor que não é número ou por um número repetido |
| 4 | Com a lista vazia, não pergunta nada à Steam. Com itens, uma pergunta só, para todos | Um pedido por conferência, e nenhum quando não há o que perguntar |
| 5 | Sem resposta da Steam, para aqui: **nada é instalado e nada é removido** | Uma falha da Steam não pode apagar o que está funcionando |
| 6 | Para cada item, instala o arquivo. Um item sobre o qual a Steam não respondeu conta como falha, e os outros seguem | `&=` e não `&&`: um item que falha não impede os seguintes |
| 7 | Remove o que o programa trouxe e saiu da lista | Depois das instalações, e só quando a Steam respondeu |

### A pergunta à Steam

```csharp
var fields = new Dictionary<string, string>
{
    [AppConsts.WorkshopCountField] = ids.Count.ToString(CultureInfo.InvariantCulture)
};

for (var index = 0; index < ids.Count; index++)
    fields[string.Format(CultureInfo.InvariantCulture, AppConsts.WorkshopItemField, index)] = ids[index];

using var form = new FormUrlEncodedContent(fields);
using var response = await http.PostAsync(AppConsts.WorkshopDetailsUrl, form, cancellationToken);
```

É um `POST` de formulário para `https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/`, **sem chave e sem conta**. O corpo, para um item, é `itemcount=1&publishedfileids%5B0%5D=545743473` (é o que o teste confere).

Da resposta, o programa lê sete campos de cada item (`WorkshopFile`):

| Campo do JSON | Propriedade | Para quê |
|---|---|---|
| `publishedfileid` | `Id` | Casar a resposta com o item da lista |
| `result` | `Result` | `1` é "encontrado" (`AppConsts.WorkshopFound`) |
| `consumer_app_id` | `Game` | Tem de ser `550`, o Left 4 Dead 2 (`AppConsts.GameAppId`) |
| `title` | `Title` | Só para a linha do log |
| `file_url` | `Address` | De onde baixar. Tem de ser `https` |
| `file_size` | `Size` | O tamanho esperado, em bytes. Vem como texto, e o leitor de JSON aceita números em texto (`AllowReadingFromString`) |
| `time_updated` | `UpdatedAt` | Quando o autor publicou a versão atual, em segundos desde 1970 |

Quatro coisas podem dar errado na pergunta, e todas viram um aviso no log e a resposta "sem resposta" (`null`): a Steam responde um código de erro, não é alcançada, manda algo que não se lê como JSON, ou demora mais que 30 s (`AddonRequestTimeout`).

> ⚠️ **Atenção.** Esse endereço da Steam responde a qualquer um, e é isso que o programa usa. Um item que precisa do cliente da Steam para ser baixado vem sem `file_url`, e é recusado. O comportamento não é um contrato escrito para este projeto: se a Steam mudar o que responde, os addons deixam de ser atualizados, e os que já estão na pasta ficam ([ponto de atenção 40](../06-pontos-de-atencao.md#40-os-addons-vêm-de-um-endereço-público-da-steam-que-pode-mudar)).

### Um item: baixar inteiro, ou não trocar

```csharp
var hasAddress = Uri.TryCreate(file.Address, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps;

if (file.Result != AppConsts.WorkshopFound || file.Game != AppConsts.GameAppId || !hasAddress)   // (1)
{
    logger.LogWarning("The Workshop item {Id} was not installed: Steam gave no file of the game for it.", file.Id);

    return false;
}

var path = Path.Combine(settings.Directory, AppConsts.WorkshopFilePrefix + file.Id + AppConsts.AddonExtension);   // (2)
var updatedAt = DateTimeOffset.FromUnixTimeSeconds(file.UpdatedAt).UtcDateTime;
var current = new FileInfo(path);

if (current.Exists && current.Length == file.Size && current.LastWriteTimeUtc == updatedAt)       // (3)
    return true;

// The game only finds whole files: the download goes to another name and takes the place of the addon when it is complete.
var partial = path + AppConsts.PartialExtension;                                                  // (4)

// The time limit of the requests ends when the answer starts, and an addon can be hundreds of megabytes: this one covers the whole download.
using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

limit.CancelAfter(AppConsts.AddonDownloadTimeout);                                                // (5)
```

Depois vem o download (`GetAsync` com `ResponseHeadersRead`, copiado para o arquivo `.part` em pedaços de até 80 KB; a cópia **para** assim que passa do tamanho que a Steam informou, em vez de encher o disco), e o fim:

```csharp
var downloaded = new FileInfo(partial);

if (downloaded.Length != file.Size)                                                               // (6)
{
    logger.LogWarning("The Workshop item {Id} came with {Length} bytes instead of {Size} and was discarded.", file.Id, downloaded.Length, file.Size);

    File.Delete(partial);

    return false;
}

File.SetLastWriteTimeUtc(partial, updatedAt);                                                     // (7)
File.Move(partial, path, true);                                                                   // (8)

logger.LogInformation("The addon {Title} (Workshop item {Id}) was installed.", file.Title, file.Id);
```

| # | O que faz | Por quê |
|---|---|---|
| 1 | Recusa o item que a Steam não encontrou, que é de outro jogo ou que não tem um endereço `https` | Um número qualquer na lista não pode pôr na pasta do jogo um arquivo de outro lugar. No contêiner de verdade, o item `1` foi recusado com esse aviso |
| 2 | O arquivo se chama `workshop_<número>.vpk` | O prefixo é a marca do que **o programa** trouxe. É por ele que a remoção sabe o que pode apagar |
| 3 | Se o arquivo existe com o **mesmo tamanho** e a **mesma data** que a Steam informa, não baixa | É assim que 603 MB não são baixados de novo a cada seis horas |
| 4 | O download vai para `workshop_<número>.vpk.part` | O jogo só enxerga arquivos `.vpk`. Um download pela metade nunca é carregado |
| 5 | O download inteiro tem 30 minutos (`AddonDownloadTimeout`) | O limite de 30 s do `HttpClient` acaba quando a resposta **começa** a chegar; sem um segundo limite, um download parado ficaria parado para sempre |
| 6 | Confere o tamanho do que chegou contra o que a Steam informou | Um download cortado é jogado fora, e o addon instalado fica. O mesmo vale para uma resposta maior que o informado: a cópia parou no pedaço que passou do tamanho, e o que foi gravado tem outro tamanho (teste `ADownloadThatGoesPastTheSizeSteamGaveIsStoppedAndTheInstalledAddonStays`). O aviso desse caso diz quantos bytes foram gravados até a parada, e não o tamanho da resposta |
| 7 | Dá ao arquivo a data de publicação que a Steam informou | É essa data que a conferência (3) compara da próxima vez |
| 8 | `File.Move(..., true)` troca o arquivo de uma vez | O addon antigo só sai quando o novo está inteiro no lugar |

Um erro de rede, de disco ou o estouro dos 30 minutos apaga o `.part`, escreve `The Workshop item {Id} could not be downloaded: ...` e deixa o addon instalado como estava.

### O que saiu da lista

```csharp
private void RemoveWhatLeftTheList(List<string> ids)
{
    var kept = ids
        .Select(id => AppConsts.WorkshopFilePrefix + id + AppConsts.AddonExtension)
        .ToHashSet();

    // Only the files this program brought have this prefix: an addon copied by hand stays.
    var files = Directory.EnumerateFiles(settings.Directory, AppConsts.WorkshopFilePrefix + "*");

    foreach (var file in files)
    {
        var name = Path.GetFileName(file);

        if (kept.Contains(name))
            continue;

        File.Delete(file);

        if (name.EndsWith(AppConsts.AddonExtension, StringComparison.Ordinal))
            logger.LogInformation("The addon {Name} left the list and was removed.", name);
    }
}
```

| Arquivo na pasta | O que acontece |
|---|---|
| `workshop_545743473.vpk`, com `545743473` na lista | Fica |
| `workshop_1985052342.vpk`, fora da lista | É apagado, e o log diz `The addon workshop_1985052342.vpk left the list and was removed.` |
| `workshop_1985052342.vpk.part` (sobra de um download interrompido) | É apagado, sem linha no log |
| `copied_by_hand.vpk` | **Fica.** Não tem o prefixo |

> ⚠️ **Atenção.** A lista vazia também é uma lista. Um contêiner com a pasta configurada (a imagem a configura) e **sem** nenhum item apaga todo `workshop_*` que encontrar, sem perguntar nada à Steam (teste `AnEmptyListRemovesTheAddonsWithoutAskingSteam`). Tirar o segundo arquivo de configurações de um servidor desinstala os addons dele.

## `FontInstaller`: cada endereço, uma vez

```csharp
// An address is downloaded once: the mark left beside the fonts says it was already installed.
var hash = SHA256.HashData(Encoding.UTF8.GetBytes(address));
var name = Convert.ToHexString(hash)[..AppConsts.FontMarkerLength];
var marker = Path.Combine(settings.FontsDirectory, AppConsts.FontMarkerPrefix + name + AppConsts.FontMarkerExtension);

if (File.Exists(marker))
    return true;
```

Para cada endereço da lista:

| Passo | O que faz |
|---|---|
| 1 | Recusa o que não é um endereço `https` (aviso `A font of Stream:Addons:Fonts is not an https address and was left out.`), sem pedir nada à rede |
| 2 | Procura a **marca**: um arquivo escondido na pasta das fontes, `.<16 primeiros caracteres do SHA-256 do endereço>.installed`. Se existe, o endereço já foi instalado e nada é baixado |
| 3 | Baixa o endereço inteiro para a memória (limite de 64 MB, `FontResponseMaxBytes`; 30 s) |
| 4 | Olha os quatro primeiros bytes. Se são os de um `.zip` (`PK\x03\x04`), abre o arquivo e extrai **só** os `.ttf` e `.otf`, até 256 MB ao todo. Senão, salva o conteúdo com o nome que está no fim do endereço, se ele terminar em `.ttf` ou `.otf` |
| 5 | Se saiu ao menos uma fonte, grava a marca (com o endereço dentro) e escreve `{Fonts} font files of {Address} were installed.` Se não saiu nenhuma, avisa `The address {Address} has no font file (.ttf or .otf).` e não grava a marca |

A extração de um `.zip` tem dois cuidados:

```csharp
// The name of an entry has no folder, so a file of the archive never lands outside the folder of the fonts.
var fonts = archive.Entries
    .Where(entry => IsAFont(entry.Name))
    .ToList();

var room = AppConsts.FontArchiveMaxBytes;

foreach (var font in fonts)
{
    // An archive can open into far more than it weighs: a font is written only while what the fonts say they take fits.
    room -= font.Length;

    if (room < 0)
        throw new InvalidDataException("The fonts of the archive take more room than this program gives them.");

    font.ExtractToFile(Path.Combine(settings.FontsDirectory, font.Name), true);
}
```

`entry.Name` é só o nome do arquivo, sem as pastas. Uma entrada chamada `../outside.ttf` vira `outside.ttf` **dentro** da pasta das fontes, e `folder/Wide.otf` vira `Wide.otf`. O teste `TheFontsOfAnArchiveAreInstalledWithoutItsOtherFilesNorItsFolders` confere as duas coisas, e que um `readme.txt` do mesmo `.zip` não é extraído.

O segundo cuidado é o tamanho. Um `.zip` pode abrir em muito mais do que pesa, e o limite de 64 MB só vale para o download. Antes de gravar cada fonte, o programa soma o que as fontes do arquivo dizem ocupar depois de abertas; quando a soma passa de 256 MB (`FontArchiveMaxBytes`, quatro vezes o limite do download), o endereço é recusado com o aviso `The fonts of {Address} could not be installed: ...`, e a marca não é gravada. As fontes gravadas antes de a soma passar do limite ficam na pasta (leitura do código). O teste é `AnArchiveWhoseFontsTakeMoreRoomThanTheyAreGivenIsNotInstalled`. A conta confia no tamanho que cada entrada do arquivo declara.

Três diferenças para os addons, que saem da leitura do código:

| | Addons | Fontes |
|---|---|---|
| Uma versão nova é baixada? | Sim, quando a data ou o tamanho muda | **Não.** A marca diz "já instalado", e o endereço não é pedido de novo |
| O que sai da lista é removido? | Sim | **Não.** As fontes e as marcas ficam na pasta |
| Como forçar de novo | — | Apagar a marca do endereço (leitura do código; não testado) |

## `ChatFontInstaller`: a fonte do chat, maior

De 2026-12-27. O chat do jogo é pequeno para quem assiste, principalmente no celular: em 1920x1080 a fonte dele tem 22 de altura. O jogo não tem comando de console para isso. O tamanho vem de um arquivo dele, o `resource/chatscheme.res`, e a única forma de trocar esse arquivo é com um addon.

O programa **monta** esse addon, em vez de baixar um:

| Passo | O que acontece |
|---|---|
| 1 | Lê o `resource/chatscheme.res` do pacote do jogo instalado (`pak01_dir.vpk`, na pasta acima da de addons) |
| 2 | Acha o bloco da fonte `"ChatFont"` e multiplica todo `"tall"` dentro dele por `Stream:Addons:ChatFontPercent` |
| 3 | Monta um pacote com dois arquivos, o `addoninfo.txt` e o esquema alterado, e o salva como `stream_chat_font.vpk` na pasta de addons |

Por que montar a partir do jogo instalado: o esquema é um arquivo do jogo, e assim nenhum arquivo do jogo fica no repositório nem na imagem. Uma atualização do jogo que mude o esquema é acompanhada na conferência seguinte.

```csharp
for (var match = sizes.Match(text, start, end - start); match.Success; match = match.NextMatch())
{
    var tall = match.Groups[AppConsts.FontTallGroup];
    var size = int.Parse(tall.Value, CultureInfo.InvariantCulture);
    var scaled = (int)Math.Round(size * settings.ChatFontPercent / (double)AppConsts.ChatFontGamePercent, MidpointRounding.AwayFromZero);
```

O valor é uma **porcentagem**, e não um tamanho, porque a fonte tem um tamanho para cada faixa de altura de tela, e mais de um por faixa (Windows, Linux, Steam Deck). Com `160`, o 22 de 1920x1080 vira 35 e o 14 de 1280x720 vira 22: a proporção entre as resoluções fica a do jogo.

| Valor | O que o programa faz |
|---|---|
| `100` (o padrão) | Nada a montar. Se o `stream_chat_font.vpk` existe, é apagado |
| de `50` a `300` | Monta o addon. Se o arquivo que já está na pasta é igual, byte a byte, não escreve de novo |
| fora dessa faixa | Aviso no log, nada é montado, nova tentativa em dez minutos |

Quatro coisas para reparar:

- **O addon sozinho não muda nada.** O jogo lê as fontes antes de carregar os addons. O tamanho novo só vale depois que o modo de vídeo é definido de novo, o que os dois comandos de abertura do segundo arquivo fazem (`mat_setvideomode`, duas vezes, em `Stream:Game:StartCommands`). Eles vieram com a HUD de casting e ficaram quando ela saiu de uso, em 2026-12-30: sem esses comandos no segundo arquivo, o chat fica do tamanho de sempre.
- **Só vale para um caster num modo de partida**, como todo addon. Num servidor em que a conta não é caster, o jogo não lê os arquivos dos addons: definir o modo de vídeo de novo lá dentro devolve ao chat o tamanho do jogo (visto no servidor de produção vazio, em 2026-12-27). Numa transmissão a conta é caster, e o chat fica maior (visto na primeira transmissão de verdade, na mesma noite).
- **A caixa do chat continua do mesmo tamanho.** Com a fonte maior, cabem menos linhas nela e as mensagens compridas quebram em mais linhas.
- **O formato do pacote é o da versão 1**, a do Left 4 Dead 2: três números no começo, a lista de arquivos em três níveis (extensão, pasta, nome) e o conteúdo. O `chatscheme.res` do jogo vem inteiro dentro do arquivo da lista. O programa também lê o conteúdo que está num arquivo numerado ao lado (`pak01_000.vpk`), que é como a maioria dos arquivos do jogo é guardada. O tamanho que a lista dá para o esquema é conferido antes de o programa separar memória para ele: negativo, ou acima de 1 MB (`ChatSchemeMaxBytes`), o pacote é tratado como ilegível, com o aviso `The addon of the chat font could not be built: ...` (teste `ASchemeWithASizeNoSchemeHasBuildsNothing`).

O nome `stream_chat_font.vpk` não começa com `workshop_`, então o `WorkshopInstaller` não o apaga.

## `AddonWorker`: quando conferir

```csharp
public class AddonWorker(WorkshopInstaller workshop, FontInstaller fonts, ChatFontInstaller chatFont, IGameClient game, TimeProvider time, ILogger<AddonWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = AppConsts.AddonsBusyInterval;

            // A download during a match would take the connection the broadcast needs.
            if (!game.IsRunning)
                wait = await InstallAsync(stoppingToken) ? AppConsts.AddonsInterval : AppConsts.AddonsRetryInterval;

            await Task.Delay(wait, time, stoppingToken);
        }
    }
```

É o **segundo** serviço em segundo plano do programa, ao lado do `StreamWorker` ([Inicialização e configuração](01-inicializacao-e-configuracao.md#o-registro-de-serviços-visto-de-perto)). Os dois laços rodam ao mesmo tempo e não se falam.

```mermaid
flowchart TB
    A["O jogo está aberto?"] -->|sim| B["Espera 1 min"]
    B --> A
    A -->|não| C["Fontes, addons, fonte do chat"]
    C -->|tudo certo| D["Espera 6 h"]
    C -->|algo falhou| E["Espera 10 min"]
    D --> A
    E --> A
```

| Situação | Próxima conferência | Constante |
|---|---|---|
| O jogo está aberto (`game.IsRunning`: existe um processo com o nome do jogo) | Em 1 min | `AddonsBusyInterval` |
| As três instalações deram certo | Em 6 h | `AddonsInterval` |
| Alguma falhou (ou a pasta do jogo ainda não existe) | Em 10 min | `AddonsRetryInterval` |

Quatro coisas para reparar:

- **A primeira conferência é na partida do programa.** O laço não espera antes da primeira volta.
- **As fontes vêm antes dos addons, e a fonte do chat por último**, e as três instalações rodam sempre: uma falha nas fontes não pula os addons.
- **O jogo aberto só é olhado antes de começar.** Se uma partida começar no meio de um download, o download termina. O jogo é aberto pelo diretor, que não sabe do instalador (leitura do código; não testado).
- **Uma exceção não derruba o laço.** O `catch` escreve `The addons could not be installed and will be tried again.` e a volta conta como falha. É o mesmo cuidado do `StreamWorker`.

O jogo só carrega um addon quando é aberto. Como o programa abre o jogo a cada transmissão, um addon instalado agora vale a partir da transmissão seguinte.

## O registro no `Program.cs`

```csharp
builder.Services.AddSingleton(settings.Addons);

// The limit holds the answer of Steam about the items. The download of an addon is not kept in memory: its limit is the size Steam gave for it.
builder.Services.AddHttpClient<WorkshopInstaller>(client =>
{
    client.Timeout = AppConsts.AddonRequestTimeout;
    client.MaxResponseContentBufferSize = AppConsts.WorkshopResponseMaxBytes;
});
builder.Services.AddHttpClient<FontInstaller>(client =>
{
    client.Timeout = AppConsts.AddonRequestTimeout;
    client.MaxResponseContentBufferSize = AppConsts.FontResponseMaxBytes;
});
builder.Services.AddSingleton<ChatFontInstaller>();
builder.Services.AddHostedService<AddonWorker>();
```

O `ChatFontInstaller` não fala com a rede, e por isso é um registro simples. Cada um dos outros dois tem o seu `HttpClient`, com 30 s de limite e um tamanho máximo de resposta. O das fontes guarda o arquivo inteiro na memória antes de salvar: o limite dele é 64 MB (`FontResponseMaxBytes`). O dos addons limita em 8 MB (`WorkshopResponseMaxBytes`) o que a Steam responde **sobre os itens**. O download de um addon não passa por esse limite, porque não fica na memória: é copiado para o disco, e o limite dele é o tamanho que a Steam informou. Uma resposta acima do limite falha como um pedido recusado, que os dois instaladores já tratavam. Os dois limites são postos aqui, no `Program.cs`, que nenhum teste monta.

## O segundo arquivo de configurações

Até aqui cada servidor tinha um arquivo, o `servidor-N.env`, com a chave de transmissão: um segredo, fora do git. As listas de addons não são segredo. Desde esta mudança o Compose lê **dois** arquivos por servidor:

```yaml
# Each server reads two files: servidor-N.env, with its broadcast key, and servidor-N.settings.env, which has no secret and may not exist.
services:
  servidor-1:
    <<: *stream
    env_file:
      - servidor-1.env
      - path: servidor-1.settings.env
        required: false
```

| Arquivo | O que guarda | Segredo? | Modelo |
|---|---|---|---|
| `servidor-N.env` | O endereço do site, a chave de transmissão, o tipo de destino | **Sim** | [`deploy/server.env.example`](../../deploy/server.env.example) |
| `servidor-N.settings.env` | Os addons, as fontes e os comandos de console do jogo | Não | [`deploy/server.settings.env.example`](../../deploy/server.settings.env.example) |

O segundo pode não existir (`required: false`): um servidor sem ele sobe como antes, sem addons. Por não ter segredo, quem roda os contêineres pode manter esse arquivo sob controle de versão, num repositório privado. Neste repositório, o `.gitignore` continua deixando `deploy/*.env` de fora, e isso inclui os dois.

O modelo que vem no repositório:

```ini
# Settings of a server that are not a secret. Copy as servidor-1.settings.env, beside servidor-1.env.

# Items of the Steam Workshop the program installs in the game. Each one is the work of its author: see Credits in the README.
# The Neutral Casting HUD, by Zeon, published by Xbye: https://steamcommunity.com/sharedfiles/filedetails/?id=545743473
Stream__Addons__Workshop__0=545743473

# Fonts the program installs for the game.
# Highway Gothic, by Ash Pikachu, the font of that HUD: https://www.dafont.com/highway-gothic.font
Stream__Addons__Fonts__0=https://dl.dafont.com/dl/?f=highway_gothic

# The casting HUD is the scoreboard of the game redrawn: it is kept open, and the video mode is set again once so that its fonts are right.
Stream__Game__StartCommands__0=-score
Stream__Game__StartCommands__1=mat_setvideomode {width} {height} 0
Stream__Game__StartCommands__2=mat_setvideomode {width} {height} 1
Stream__Game__ConnectedCommands__4=+score
```

As quatro últimas linhas são os comandos da HUD, que antes ficavam no arquivo do segredo. O que cada um faz está em [Diretor da sessão](07-diretor-da-sessao.md).

> ⚠️ **Atenção: o `__4` não é um detalhe.** A imagem já traz quatro `ConnectedCommands` (índices 0 a 3). A variável `Stream__Game__ConnectedCommands__4` **acrescenta** um quinto. Se um dia a imagem passar a ter cinco, a mesma linha **troca** o quinto comando dela, em silêncio. Veja o [ponto de atenção 42](../06-pontos-de-atencao.md#42-o-índice-do-comando-da-hud-supõe-que-a-imagem-tem-quatro-comandos).

Na máquina, o Compose novo e o segundo arquivo **não foram vistos em uso**: a máquina usava, na época, o arquivo de Compose do commit da imagem que ela rodava (desde 2026-12-31 ela tem um Compose próprio: [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md)), e até a noite de 2026-12-25 a mudança não estava publicada. Nessa noite ela foi publicada, e o jogo carregou os addons instalados pela imagem publicada; se o segundo arquivo estava em uso na máquina nessa hora não foi registrado nesta página. A forma longa do `env_file` (com `path` e `required`) não é aceita por versões antigas do Docker Compose; a máquina tinha a versão 5.8.1 em 2026-12-25, que aceita.

## Os addons que a transmissão usa

Nenhum deles está neste repositório nem na imagem. São trabalho dos seus autores, e o programa os baixa para o volume do contêiner. Todos estão na seção **Créditos** dos três READMEs ([`README.pt.md`](../../README.pt.md#créditos)), e a regra de lá vale aqui: um addon entra nessa lista antes de ser usado.

| O que é | Número na Workshop | O que a Workshop diz de quem é | Tamanho |
|---|---|---|---|
| [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), a HUD da transmissão | `545743473` | Feita por Zeon; publicada por Xbye | — |
| [Left 4 Dead 2 HD REMASTERED 2.0](https://steamcommunity.com/sharedfiles/filedetails/?id=312294075), texturas e modelos dos mapas em definição maior | `312294075` | Publicado por ClipoDEL | 603 MB |
| [Informal Skyboxes v2 [Quality4Dead] w/o Color Correction](https://steamcommunity.com/sharedfiles/filedetails/?id=1992392095), os céus dos mapas | `1992392095` | Publicado por Szalik | 47 MB |
| [Bill The Insane Rat](https://steamcommunity.com/sharedfiles/filedetails/?id=2988139377), o sobrevivente Bill como um rato (desde 2026-12-28) | `2988139377` | Publicado por Dastan | 4 MB |
| [Ellis The Insane Rat](https://steamcommunity.com/sharedfiles/filedetails/?id=3000749287), o sobrevivente Ellis como um rato (desde 2026-12-29) | `3000749287` | Publicado por Dastan | 3 MB |
| [HD Smoother Loading Icon](https://steamcommunity.com/sharedfiles/filedetails/?id=2888955831), o ícone de carregamento em definição maior (desde 2026-12-28) | `2888955831` | Publicado por ozni | 21 MB |
| [HD RNG Stuffed Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=793890031), outras pelúcias no Dark Carnival (desde 2026-12-28) | `793890031` | Publicado por Eileen | 7 MB |
| [Highway Gothic](https://www.dafont.com/highway-gothic.font), a fonte da HUD | — (dafont) | Ash Pikachu | — |

"Publicado por" é o que a Workshop mostra: quem publicou um item não é necessariamente quem o fez ([ponto de atenção 43](../06-pontos-de-atencao.md#43-quem-publicou-um-addon-não-é-necessariamente-o-autor)).

Um quarto item foi comparado e **não** escolhido: o Informal Skyboxes v4 [Quality4Dead] (`1985052342`, do mesmo publicador), que além dos céus muda as cores dos mapas. A comparação, com 64 imagens e a memória de vídeo de cada conjunto, está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#a-comparação-dos-addons-visuais).

O modelo do repositório só traz a HUD e a fonte. Os outros addons são uma escolha de quem opera a máquina: são mais seis linhas `Stream__Addons__Workshop__N` no segundo arquivo.

O jogo liga sozinho todo `.vpk` que encontra na pasta. Isso foi **visto**: depois que o programa trouxe os arquivos, o `addonlist.txt` do jogo ganhou os nomes novos com `"1"`.

## O que aparece no log

| Linha | Nível | Quando |
|---|---|---|
| `The addon {Title} (Workshop item {Id}) was installed.` | Informação | Um item foi baixado, novo ou atualizado |
| `The addon {Name} left the list and was removed.` | Informação | Um `workshop_*.vpk` que não está mais na lista foi apagado |
| `{Fonts} font files of {Address} were installed.` | Informação | Um endereço de fonte foi instalado pela primeira vez |
| `The Workshop items are numbers, one each: the others in Stream:Addons:Workshop were left out.` | Aviso | A lista tem um valor que não é número, ou um número repetido |
| `Steam answered {Status} about the Workshop items.` | Aviso | A Steam respondeu um código de erro |
| `Steam could not be reached about the Workshop items: {Message}` | Aviso | Sem conexão com a Steam |
| `The answer of Steam about the Workshop items could not be read: {Message}` | Aviso | A resposta não é o JSON esperado |
| `Steam took too long to answer about the Workshop items.` | Aviso | Mais de 30 s sem resposta |
| `The Workshop item {Id} was not installed: Steam gave no file of the game for it.` | Aviso | Item não encontrado, de outro jogo ou sem endereço `https` |
| `The Workshop item {Id} could not be downloaded: {Message}` | Aviso | O download falhou ou passou de 30 min |
| `The Workshop item {Id} came with {Length} bytes instead of {Size} and was discarded.` | Aviso | O download veio com outro tamanho |
| `A font of Stream:Addons:Fonts is not an https address and was left out.` | Aviso | Um endereço de fonte que não é `https` |
| `The address {Address} has no font file (.ttf or .otf).` | Aviso | O endereço não é uma fonte nem um `.zip` com fontes |
| `The fonts of {Address} could not be installed: {Message}` | Aviso | O download ou a extração falhou |
| `The addon of the chat font was built: the font of the chat is at {Percent}% of the size the game gives it.` | Informação | O `stream_chat_font.vpk` foi montado, novo ou com outro valor |
| `The chat has the font of the game again: the addon of the chat font was removed.` | Informação | O valor voltou a `100` e o arquivo foi apagado |
| `Stream:Addons:ChatFontPercent goes from {Minimum} to {Maximum}: the font of the chat was left as it is.` | Aviso | O valor está fora de 50 a 300 |
| `The addon of the chat font was not built: the game has no chat font to enlarge.` | Aviso | O pacote do jogo não tem o esquema do chat, ou o esquema não tem a `ChatFont` |
| `The addon of the chat font could not be built: {Message}` | Aviso | O pacote do jogo não pôde ser lido, ou o addon não pôde ser escrito |
| `The addons could not be installed and will be tried again.` | Erro | Uma exceção que nenhum dos casos acima previu |

Quatro situações **não** escrevem nada: o addon da fonte do chat que já está igual, um item que já está em dia, um item sobre o qual a Steam não devolveu nenhum detalhe, e a pasta do jogo que ainda não existe. Nas duas últimas a conferência conta como falha e volta em dez minutos, em silêncio (leitura do código).

## As constantes

Ficam em [`AppConsts.Addons.cs`](../../src/L4D2MatchStream/AppConsts.Addons.cs):

| Constante | Valor | Para quê |
|---|---|---|
| `WorkshopDetailsUrl` | `https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/` | A pergunta à Steam |
| `WorkshopCountField` / `WorkshopItemField` | `itemcount` / `publishedfileids[{0}]` | Os campos do formulário |
| `WorkshopIdPattern` | `\A[0-9]{1,20}\z` | O que é um número de item |
| `WorkshopFilePrefix` / `AddonExtension` / `PartialExtension` | `workshop_` / `.vpk` / `.part` | O nome do arquivo de um addon e o do download em andamento |
| `WorkshopFound` / `GameAppId` | `1` / `550` | "Encontrado", e o número do Left 4 Dead 2 na Steam |
| `FontMarkerPrefix` / `FontMarkerExtension` / `FontMarkerLength` | `.` / `.installed` / `16` | O nome da marca de um endereço de fonte |
| `FontExtensions` | `.ttf`, `.otf` | O que é um arquivo de fonte |
| `ZipSignature` | `50 4B 03 04` | Os quatro primeiros bytes de um `.zip` |
| `FontResponseMaxBytes` | 64 MB | O maior arquivo de fontes aceito |
| `FontArchiveMaxBytes` | 256 MB (quatro vezes `FontResponseMaxBytes`) | O máximo que as fontes de um `.zip` podem ocupar depois de abertas |
| `WorkshopResponseMaxBytes` | 8 MB | A maior resposta aceita da Steam sobre os itens |
| `AddonCopyBufferSize` | 81.920 bytes (80 KB) | O pedaço em que o download de um addon é copiado para o disco |
| `ChatSchemeMaxBytes` | 1 MB | O maior esquema do chat aceito no pacote do jogo |
| `ChatFontAddon` / `ChatFontAddonInformation` | `stream_chat_font.vpk` / o texto do `addoninfo.txt` | O addon da fonte do chat |
| `ChatFontGamePercent` / `ChatFontMinPercent` / `ChatFontMaxPercent` | `100` / `50` / `300` | O tamanho do jogo e a faixa aceita |
| `ChatFontKey` / `FontTallPattern` / `FontTallGroup` / `BlockStart` / `BlockEnd` | `"ChatFont"` / `"tall"\s+"(?<tall>[0-9]+)"` / `tall` / `{` / `}` | Como achar a fonte no esquema e cada tamanho dela |
| `GamePackage` / `PackageDirectorySuffix` / `PackageArchiveSuffix` | `../pak01_dir.vpk` / `_dir.vpk` / `_{0:000}.vpk` | O pacote do jogo, a partir da pasta de addons, e os arquivos numerados ao lado dele |
| `ChatSchemeExtension` / `ChatSchemeFolder` / `ChatSchemeName` | `res` / `resource` / `chatscheme` | O esquema do chat, como a lista do pacote o guarda |
| `AddonInformationExtension` / `AddonInformationName` / `PackageRootFolder` / `PackageEntryNames` | `txt` / `addoninfo` / um espaço / `{0}\0{1}\0{2}\0` | O `addoninfo.txt`, na raiz do pacote, e os três nomes de uma entrada |
| `PackageSignature` / `PackageFirstVersion` / `PackageHeaderLength` | `0x55AA1234` / `1` / `12` | Os três números do começo de um pacote |
| `PackageOwnArchive` / `PackageEntryEnd` | `0x7FFF` / `0xFFFF` | "O conteúdo está neste arquivo", e o fim de uma entrada |
| `ChecksumPolynomial` / `BitsOfAByte` | `0xEDB88320` / `8` | A soma de verificação (CRC-32) de cada arquivo do pacote |
| `AddonRequestTimeout` | 30 s | O limite de cada pedido |
| `AddonDownloadTimeout` | 30 min | O limite do download inteiro de um addon |
| `AddonsInterval` / `AddonsRetryInterval` / `AddonsBusyInterval` | 6 h / 10 min / 1 min | Os três intervalos do `AddonWorker` |

## 🧪 Experimente

1. Rode só os testes desta página. Na raiz do repositório:

   ```bash
   dotnet test --filter "FullyQualifiedName~Addons"
   ```

   São 43 casos, contados no código em 2026-12-31 (eram 23 em 2026-12-25, antes dos testes da fonte do chat). Em 2026-12-25, antes da publicação, `dotnet test -c Release` mostrou `Passed: 167` para o projeto inteiro (204 no fim da noite do mesmo dia, com os testes do aviso do vídeo no ar, os do pedido de incorporação e os da regra que espera o jogo desenhar a partida, que não são desta página).

2. Faça à Steam a mesma pergunta que o programa faz (não executado para esta página; é o pedido que o teste `AnAddonOfTheListIsDownloadedFromTheAddressSteamGives` confere):

   ```bash
   curl -s -d "itemcount=1" -d "publishedfileids[0]=545743473" https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/
   ```

   Procure na resposta os sete campos da tabela de [A pergunta à Steam](#a-pergunta-à-steam).

3. Leia o teste `AnAddonThatLeftTheListIsRemovedAndOneCopiedByHandStays`. Antes de rodar, diga quais dos três arquivos que ele cria sobram na pasta.

## Por que foi feito assim

| Decisão | Motivo | O que se abre mão |
|---|---|---|
| Baixar pela API pública da Steam, e não pelo cliente da Steam do contêiner | Não pede conta, não pede inscrição da conta de transmissão em cada item, e é um pedido HTTP que se testa com um servidor de mentira | Depende de um comportamento da Steam que não é um contrato; um item que só o cliente baixa fica de fora |
| A lista nas configurações, e não um arquivo copiado para o volume | Uma máquina reinstalada recebe tudo de volta; a lista pode ficar sob controle de versão | Um volume novo começa com um download de centenas de megabytes ([ponto de atenção 41](../06-pontos-de-atencao.md#41-um-volume-novo-baixa-centenas-de-megabytes-antes-de-ter-os-addons)) |
| Um prefixo no nome (`workshop_`) | A remoção sabe o que é dela sem guardar uma lista do que instalou | Um arquivo com esse prefixo posto à mão seria apagado |
| Tamanho e data no lugar de um resumo (*hash*) do arquivo | A Steam informa os dois; não é preciso ler 603 MB do disco a cada conferência | Um arquivo corrompido com o tamanho e a data certos não é notado |
| Nunca com o jogo aberto | Um download grande disputaria a conexão com a transmissão | Um addon novo espera a partida acabar |
| Um serviço em segundo plano próprio, e não um passo do diretor | O diretor decide a transmissão a cada segundo e não pode esperar um download | Os dois laços não se coordenam além do "o jogo está aberto?" |

## Perguntas "e se...?"

| E se... | Resposta |
|---|---|
| ...a Steam estiver fora do ar na partida do contêiner? | Nada é instalado nem removido; o que está na pasta fica. Nova tentativa em dez minutos. Teste `WithoutAnAnswerOfSteamNothingIsInstalledOrRemoved` |
| ...o download cair no meio? | O `.part` é apagado e o addon instalado fica. Testes `ADownloadThatFailsKeepsTheInstalledAddon` e `ADownloadWithAnotherSizeIsDiscardedAndTheInstalledAddonStays` |
| ...o download vier maior do que a Steam informou? | A cópia para logo depois de passar do tamanho informado, o `.part` é apagado e o addon instalado fica. Teste `ADownloadThatGoesPastTheSizeSteamGaveIsStoppedAndTheInstalledAddonStays` |
| ...o autor publicar uma versão nova? | A data e o tamanho mudam, e a conferência seguinte (até seis horas depois, com o jogo fechado) baixa de novo. Teste `AnAddonThatItsAuthorUpdatedIsDownloadedAgain` |
| ...o autor apagar o item da Workshop? | A Steam responde "não encontrado": o aviso sai a cada dez minutos, e o arquivo que já está na pasta **fica**, porque o número continua na lista (leitura do código) |
| ...alguém puser um `.vpk` à mão na pasta? | Fica, e o jogo o carrega. O programa só mexe em `workshop_*` |
| ...eu quiser a fonte do chat maior? | `Stream__Addons__ChatFontPercent=160` no segundo arquivo ([`ChatFontInstaller`](#chatfontinstaller-a-fonte-do-chat-maior)). Um addon posto à mão com o esquema alterado não basta: no primeiro teste de 2026-12-27 o jogo o carregou e o chat ficou do mesmo tamanho, porque as fontes já tinham sido lidas. Está em [O que foi testado](../05-testes/01-o-que-foi-testado.md) |
| ...o jogo for atualizado e o esquema do chat mudar? | A conferência seguinte monta o addon de novo, a partir do arquivo novo (leitura do código; não testado) |
| ...o `ChatFontPercent` estiver ligado sem os comandos `mat_setvideomode` de abertura? | O addon é montado e carregado, mas o chat fica do tamanho de sempre. Visto no teste de 2026-12-27 |
| ...o segundo arquivo de configurações sumir? | A lista fica vazia, e todo `workshop_*` é apagado na conferência seguinte. As fontes ficam |
| ...uma partida começar durante um download de 603 MB? | O download continua: o jogo aberto só é olhado antes de a conferência começar. Não testado |
| ...a pasta do jogo ainda não existir (volume novo, antes do login na Steam)? | A conferência falha em silêncio e volta a cada dez minutos, até o jogo estar instalado. Teste `AGameThatIsNotInstalledYetIsTriedAgainLater` |
| ...o endereço de uma fonte for uma página, e não um arquivo? | Aviso `has no font file`, nenhuma marca, e nova tentativa a cada dez minutos enquanto o endereço estiver na lista. Teste `AnAddressWithoutAFontIsNotInstalled` |
| ...um addon fizer o servidor recusar a conta? | Não foi visto: no teste em produção de 2026-12-25, em ZoneMod, a conta entrou como caster com os três addons e não foi recusada nem expulsa. Outros modos de partida não foram testados |

## Testes do módulo

Arquivos: [`Addons/WorkshopInstallerTests.cs`](../../tests/L4D2MatchStream.Tests/Addons/WorkshopInstallerTests.cs) e [`Addons/FontInstallerTests.cs`](../../tests/L4D2MatchStream.Tests/Addons/FontInstallerTests.cs). Os dois usam uma pasta temporária de verdade e um servidor HTTP de mentira (`FakeHttpHandler`), que responde o que o teste enfileirou e guarda os pedidos feitos.

### `WorkshopInstallerTests` — 13 métodos, 16 casos

| Teste | O que confere |
|---|---|
| `AnAddonOfTheListIsDownloadedFromTheAddressSteamGives` | O pedido é um `POST` com `itemcount=1&publishedfileids%5B0%5D=545743473`; o arquivo é baixado do endereço que a Steam deu, com o conteúdo certo e a data de `time_updated`; só há um arquivo na pasta |
| `AnAddonThatIsUpToDateIsNotDownloadedAgain` | Na segunda conferência há a pergunta à Steam e nenhum download (três pedidos no total) |
| `AnAddonThatItsAuthorUpdatedIsDownloadedAgain` | Com outro tamanho e outra data, o arquivo é trocado pelo novo |
| `AnAddonThatLeftTheListIsRemovedAndOneCopiedByHandStays` | O `workshop_*` fora da lista e o `.part` dele somem; `copied_by_hand.vpk` fica |
| `AnEmptyListRemovesTheAddonsWithoutAskingSteam` | Lista vazia: nenhum pedido, pasta sem `workshop_*` |
| `ADownloadWithAnotherSizeIsDiscardedAndTheInstalledAddonStays` | 5 bytes onde a Steam prometeu 9: o addon antigo fica, e não sobra `.part` |
| `ADownloadThatFailsKeepsTheInstalledAddon` | O download responde 404: o addon antigo fica |
| `ADownloadThatGoesPastTheSizeSteamGaveIsStoppedAndTheInstalledAddonStays` | A Steam promete 9 bytes e a resposta do download tem 8 MB: a conferência falha, **menos** do que a resposta inteira é lido, o addon antigo fica, e não sobra `.part` |
| `WithoutAnAnswerOfSteamNothingIsInstalledOrRemoved` | Sem conexão: um `workshop_*` fora da lista **não** é removido |
| `AnItemSteamGivesNoFileOfTheGameForIsNotDownloaded` | Quatro linhas de dados: item não encontrado, item de outro jogo (`730`), endereço `http`, endereço vazio. Em todos: um pedido só, pasta vazia |
| `AnItemThatIsNotANumberNeverReachesSteamNorTheFolder` | `../outside` na lista: o pedido à Steam só leva o outro item, e só um arquivo é criado |
| `AnItemThatSteamDidNotAnswerAboutKeepsItsFile` | Dois itens na lista, resposta só sobre um: a conferência conta como falha, e os dois arquivos ficam |
| `AGameThatIsNotInstalledYetIsTriedAgainLater` | Sem a pasta: falha, nenhum pedido, e a pasta não é criada |

### `FontInstallerTests` — 8 métodos, 9 casos

| Teste | O que confere |
|---|---|
| `TheFontsOfAnArchiveAreInstalledWithoutItsOtherFilesNorItsFolders` | De um `.zip` com `NARROW.TTF`, `folder/Wide.otf`, `readme.txt` e `../outside.ttf`: as três fontes ficam **dentro** da pasta, o texto não, e nada aparece na pasta de cima |
| `AnAddressOfAFontFileIsSavedWithItsName` | Um endereço que termina em `Wide.otf` é salvo como `Wide.otf` |
| `AnAddressAlreadyInstalledIsNotDownloadedAgain` | Na segunda vez, nenhum pedido |
| `AnAddressThatFailsIsTriedAgain` | Um 404 não deixa marca: a tentativa seguinte baixa e instala |
| `AnAddressThatIsNotHttpsIsNeverAsked` | Duas linhas de dados: um endereço `http` e um caminho sem esquema. Nenhum pedido |
| `AnAddressWithoutAFontIsNotInstalled` | Um `.zip` só com `readme.txt` e uma página `.html`: falha, pasta vazia |
| `AnArchiveWhoseFontsTakeMoreRoomThanTheyAreGivenIsNotInstalled` | Um `.zip` pequeno cuja única fonte abre em 256 MB + 1 byte: falha, pasta vazia |
| `WithoutFontsNothingIsAskedNorCreated` | Lista vazia: nenhum pedido, e a pasta das fontes nem é criada |

### `ChatFontInstallerTests` — 13 métodos, 17 casos

Arquivo: [`Addons/ChatFontInstallerTests.cs`](../../tests/L4D2MatchStream.Tests/Addons/ChatFontInstallerTests.cs). Cada teste monta, numa pasta temporária, um pacote de jogo de mentira como o de verdade: a lista num arquivo, com os primeiros bytes do esquema, e o resto do conteúdo num arquivo numerado ao lado. A lista tem outros arquivos antes, um deles com o mesmo nome em outra pasta, e a pasta do esquema em maiúsculas.

| Teste | O que confere |
|---|---|
| `TheChatFontIsEnlargedAndTheRestOfTheSchemeStays` | Com `160`, o 14, o 20 e o 22 da `ChatFont` viram 22, 32 e 35; as outras fontes e os outros `tall` do esquema ficam como eram; o addon tem o `addoninfo`, e não sobra `.part` |
| `TheAddonBuiltIsAPackageThisProgramReads` | O addon montado é posto no lugar do pacote do jogo e lido de volta pelas mesmas regras: com `200`, os tamanhos dobram de novo |
| `TheAddonAlreadyBuiltIsNotWrittenAgain` | Na segunda conferência com o mesmo valor, a data do arquivo não muda |
| `AnotherPercentBuildsTheAddonAgain` | De `160` para `200`: o addon passa a ter 28, 40 e 44 |
| `TheSizeOfTheGameRemovesTheAddon` | Com `100` o arquivo é apagado, e uma segunda vez não falha |
| `APercentOutOfTheRangeBuildsNothing` | Três linhas de dados: `0`, `49` e `301`. Falha, pasta vazia |
| `APackageWithoutTheChatSchemeBuildsNothing` | O pacote não tem o esquema do chat: falha, pasta vazia |
| `ASchemeWithoutTheChatFontBuildsNothing` | O esquema só tem a `HL2ChatFont`: falha, pasta vazia |
| `AFileThatIsNotAPackageBuildsNothing` | O `pak01_dir.vpk` é um arquivo qualquer: falha, pasta vazia |
| `ASchemeWithASizeNoSchemeHasBuildsNothing` | Três linhas de dados: a lista do pacote diz que o resto do esquema tem `-1`, 1 MB + 1 ou `int.MaxValue` bytes. Falha, pasta vazia |
| `AGameWithoutItsPackageIsTriedAgainLater` | Sem o `pak01_dir.vpk`: falha, pasta vazia |
| `AGameThatIsNotInstalledYetIsTriedAgainLater` | Sem a pasta de addons: falha, e a pasta não é criada |
| `WithoutAFolderOfAddonsNothingIsBuilt` | `Stream:Addons:Directory` vazio: sucesso, nada é montado |

### O resto

| O quê | Como é exercitado |
|---|---|
| `AddonWorker` | Um teste, em [`Addons/AddonWorkerTests.cs`](../../tests/L4D2MatchStream.Tests/Addons/AddonWorkerTests.cs): `NothingIsDownloadedWhileTheGameIsOpen`. Com os três instaladores de verdade sobre o `FakeHttpHandler` e um `FakeGameClient` com o jogo aberto, três conferências com um minuto de intervalo não fazem nenhum pedido; com o jogo fechado, o primeiro pedido sai. Os três intervalos continuam sendo leitura do código |
| O `ChatFontInstaller` com o pacote do jogo de verdade | Em 2026-12-27: o código rodou uma vez contra o `pak01_dir.vpk` do jogo instalado, e o esquema que ele montou saiu igual, byte a byte, ao do addon de teste que tinha funcionado no jogo. Esse arquivo, posto no contêiner do segundo servidor, levou a fonte do chat de 22 para 35 ([o registro](../05-testes/01-o-que-foi-testado.md)) |
| O chat maior numa transmissão de verdade | Na noite de 2026-12-27, com a imagem publicada e 12 jogadores no servidor 1: nas imagens da tela do jogo, tiradas no contêiner, as linhas do chat tinham a mesma altura do teste com 35 ([o registro](../05-testes/01-o-que-foi-testado.md)) |
| O registro no `Program.cs` e a leitura das listas das variáveis de ambiente | No contêiner de verdade, em 2026-12-25, quando o programa novo rodou uma vez ao lado do publicado ([o registro](../05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)). Os limites de tamanho das respostas vieram depois e não foram vistos no contêiner |
| A API de verdade da Steam e o endereço de verdade da fonte | Na mesma execução: a HUD veio byte a byte igual ao arquivo copiado à mão em 2026-12-24, e a fonte Narrow veio com o mesmo md5 |
| O jogo carregando os addons instalados assim | No teste em produção das 17:00 de 2026-12-25, com um jogador ([o registro](../05-testes/01-o-que-foi-testado.md#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)) |
| O instalador dentro da imagem publicada | Na noite de 2026-12-25, em produção: o HUD, as texturas em alta definição e o céu, instalados pela imagem publicada, foram carregados pelo jogo, conectado como narrador ao servidor de verdade, com modo de partida ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). Uma partida inteira com 8 jogadores e os addons: **não testada** |

## ✅ Autoavaliação

1. A lista tem três itens, e a Steam não responde. O que acontece com a pasta de addons?
   <details><summary>Resposta</summary>Nada: nenhum arquivo é instalado nem removido. A conferência conta como falha e volta em dez minutos. Uma falha da Steam não apaga o que está funcionando.</details>
2. Por que o download vai para um arquivo <code>.part</code> antes de virar <code>.vpk</code>?
   <details><summary>Resposta</summary>Porque o jogo só enxerga arquivos <code>.vpk</code> inteiros. O download pela metade fica com outro nome; só quando o tamanho confere ele toma o lugar do addon, de uma vez (<code>File.Move</code> com substituição). Se falhar, o addon antigo continua lá.</details>
3. Como o programa sabe que um addon de 603 MB não precisa ser baixado de novo?
   <details><summary>Resposta</summary>Compara o tamanho e a data do arquivo com o <code>file_size</code> e o <code>time_updated</code> que a Steam informa. Ao instalar, ele mesmo grava essa data no arquivo. Iguais os dois, nada é baixado.</details>
4. Quais arquivos da pasta de addons o programa pode apagar?
   <details><summary>Resposta</summary>Só os que começam com <code>workshop_</code> e não correspondem a um item da lista (incluídas as sobras <code>.part</code>). Um <code>.vpk</code> copiado à mão, com outro nome, nunca é tocado.</details>
5. Um <code>.zip</code> de fontes traz uma entrada chamada <code>../../etc/x.ttf</code>. Onde ela vai parar?
   <details><summary>Resposta</summary>Dentro da pasta das fontes, como <code>x.ttf</code>. A extração usa só o nome do arquivo da entrada, sem as pastas.</details>
6. Por que o instalador não roda com o jogo aberto, e de quanto em quanto tempo ele olha?
   <details><summary>Resposta</summary>Porque um download durante uma partida disputaria a conexão de que a transmissão precisa. Com o jogo aberto, ele espera um minuto e olha de novo; com o jogo fechado, confere e volta em seis horas (ou em dez minutos, se algo falhou).</details>
7. Diga duas diferenças entre o tratamento dos addons e o das fontes.
   <details><summary>Resposta</summary>Uma fonte é baixada uma vez por endereço e nunca atualizada (a marca diz "já instalado"); um addon é baixado de novo quando o autor publica outra versão. E o que sai da lista de addons é removido; as fontes ficam.</details>
8. O que o <code>Stream__Game__ConnectedCommands__4</code> do segundo arquivo supõe sobre a imagem?
   <details><summary>Resposta</summary>Que a imagem tem exatamente quatro <code>ConnectedCommands</code> (índices 0 a 3), de modo que o índice 4 acrescenta um quinto. Com cinco na imagem, a linha trocaria o quinto em silêncio.</details>
9. Em que estado estava esta funcionalidade em 2026-12-25, e o que ainda não tinha sido testado?
   <details><summary>Resposta</summary>Publicada na noite de 2026-12-25 (pull request #11). Testes unitários; antes da publicação, uma execução do programa novo dentro do contêiner de verdade e um teste em produção com um jogador e os addons já na pasta; e, nessa noite, os addons instalados pela imagem publicada carregados pelo jogo, conectado como narrador ao servidor de verdade. Não testado: uma partida inteira com 8 jogadores e os addons, e outros modos de partida.</details>
