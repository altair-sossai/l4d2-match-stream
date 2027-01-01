# RTMP, YouTube e OAuth

[← ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md) · [Início](../README.md) · Próximo: [SourceMod e SourcePawn →](07-sourcemod-e-sourcepawn.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** **RTMP** é o protocolo com que um codificador envia vídeo ao vivo a uma plataforma; no YouTube, o vídeo chega a um **fluxo** (o da chave de stream), que precisa estar **vinculado** a uma **transmissão** (a página que o público abre); o programa cria e vincula as duas pela **YouTube Data API**, com um **access token** que pede ao site; quem guarda o **refresh token** do **OAuth 2.0** e o troca no Google é o **site**, e ninguém nessa cadeia conhece a senha da conta Google.

> ⚠️ **Atenção.** O **programa** pôs a primeira live de verdade no ar em **2026-12-25**, em produção, com um jogador. Foi a primeira vez em que criar a transmissão, vinculá-la ao fluxo e entrar no ar deram certo no YouTube real. A mesma live mostrou a mudança de título (ele ganhou o nome da campanha minutos depois), uma troca de mapa sem a live cair e o encerramento (`complete`); a gravação, de 56 min, ficou no canal. Antes disso, do YouTube de verdade o programa só tinha recebido recusas, na noite de 2026-12-24, com as lives do canal ainda bloqueadas (`403 livePermissionBlocked`). A configuração do Google (projeto, tela de consentimento publicada, cliente OAuth e *refresh token* do canal) é de 2026-12-24 ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)). Duas lives simultâneas num canal e uma live com 4 ou mais jogadores de verdade foram vistas em 2026-12-26 ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)). **Continuam não testados:** o YouTube recusar ou não responder no meio de uma live e a conexão cair durante uma live de verdade. Três coisas não foram relatadas nessa live e também seguem em aberto: o placar no título depois do fim de um mapa, o conteúdo da descrição e a qualidade da imagem em 1080p. Para essas situações, o que esta página diz sobre o comportamento do YouTube vem da documentação dele e da leitura do código. Além da live, existem 13 testes unitários que conferem as requisições que o programa monta, com respostas de mentira (24 desde a noite de 2026-12-25, com a pergunta "a transmissão já está no ar?" e o pedido de incorporação, os dois vistos contra o YouTube de verdade nessa noite; 36 casos em 2026-12-31, com os desta revisão: o apagar de uma transmissão que não foi vinculada ou nunca entrou no ar, o fim que pergunta o estado antes de agir e a transmissão nova depois de o YouTube encerrar uma no meio da partida, com o limite de três por partida, de 2027-01-01; esses foram vistos no YouTube de verdade em 2027-01-01, numa live de teste, menos o apagar da transmissão que não foi vinculada), e o envio por RTMP foi testado de ponta a ponta contra um servidor RTMP local. O relato da live está em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

## O problema que isso resolve

Depois da [página anterior](05-ffmpeg-captura-e-segmentos.md), o vídeo existe: segmentos de 2 segundos numa pasta. Faltam três coisas para ele virar uma live:

1. **Levar o vídeo até o YouTube.** Não é um upload de arquivo: é um fluxo contínuo, que não tem fim conhecido.
2. **Criar a live.** Cada partida é uma transmissão nova, com título próprio ("campanha placar | servidor") e uma descrição, e os dois são reescritos enquanto ela está no ar. No uso normal, alguém abre o YouTube Studio e clica. Aqui ninguém clica.
3. **Agir em nome do canal.** Criar uma live é uma ação do dono do canal. O programa precisa dessa permissão sem guardar a senha da conta Google, e sem poder fazer mais do que precisa.

| Problema | Tecnologia |
|---|---|
| Levar o vídeo | **RTMP**, com o vídeo embalado em **FLV** |
| Criar, vincular e encerrar a live | **YouTube Data API v3** (recursos `liveStreams` e `liveBroadcasts`) |
| Permissão para agir no canal | **OAuth 2.0**, com um refresh token |

## Analogia

> 💡 **Analogia.** O OAuth é uma **procuração**. O dono do canal vai uma vez ao cartório (a tela de consentimento do Google) e assina: "autorizo o programa X a gerenciar as transmissões do meu canal". O papel que sai dali é o **refresh token**: fica guardado e vale até ser revogado. Cada vez que é preciso agir, quem guarda a procuração (neste projeto, o site) a mostra no balcão e recebe um **crachá de visitante** válido por uma hora, o **access token**. É o crachá que abre as portas; a procuração nunca circula pelo prédio.

Onde a analogia deixa de valer: uma procuração traz o nome de quem pode usá-la. O refresh token é **ao portador**: quem o tiver, junto com a identificação do programa (o *client id* e o *client secret*), age no canal. Por isso os três ficam num lugar só: no site, com os dois segredos criptografados. Até 2026-12-24 eles ficavam no arquivo `.env` de cada contêiner.

> 💡 **Analogia.** No YouTube, o **fluxo** é uma doca de carga com endereço fixo: o caminhão (o `ffmpeg`) sempre entrega na mesma. A **transmissão** é o evento da noite, com nome e plateia. O **vínculo** é o aviso "o que chegar na doca 3 vai para o palco do evento de hoje". Onde deixa de valer: uma doca aceita qualquer caminhão. O fluxo só aceita quem conhece a chave, que é parte do endereço.

## Como funciona

### RTMP e FLV

**RTMP** (*Real-Time Messaging Protocol*) nasceu para o Flash Player. O Flash morreu, mas o protocolo sobreviveu numa função: é o padrão para um codificador **enviar** vídeo ao vivo a uma plataforma. O nome dessa etapa é **ingestão**.

- Roda sobre **TCP** (porta padrão `1935`). O **RTMPS** é o mesmo protocolo dentro de TLS, como o HTTPS em relação ao HTTP.
- O vídeo viaja no formato **FLV** (*Flash Video*), que carrega H.264 e AAC. Por isso o `ffmpeg` do envio termina com `-f flv`. Ao fechar uma live, ele deixa dois avisos esperados sobre o cabeçalho do FLV (`Failed to update header with correct duration` e `... filesize`) e, ao abrir, desde 2026-12-27, um terceiro (`AAC sequence header: 11 90.`), explicados em [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md#o-segundo-ffmpeg-o-envio).
- O endereço tem três partes:

```
rtmps://a.rtmps.youtube.com/live2/<chave-de-transmissão>
└─┬──┘  └────────┬────────┘ └─┬─┘ └──────────┬─────────┘
protocolo     servidor     aplicação   nome do fluxo (a chave)
```

A **chave** é um segredo: quem a conhece pode transmitir no canal. Ela nunca deve aparecer em log, print ou documentação. O `ffmpeg` do envio escreve o endereço inteiro, com a chave, quando não consegue abrir o destino; por isso, desde 2026-12-24, o programa lê as mensagens dele e troca o endereço e a chave por `<hidden>` antes de pôr no log ([Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md)).

O RTMP só cobre o caminho **até** a plataforma. O público não assiste por RTMP: o YouTube recebe, recomprime em várias qualidades e distribui por HTTP.

```mermaid
flowchart LR
    S["Segmentos .ts<br/>(com 1 min de espera)"]
    F["ffmpeg do envio<br/>-c copy -f flv"]
    Y["YouTube<br/>ingestão RTMP(S)"]
    T["YouTube<br/>recompressão e distribuição"]
    P["Público"]
    S -- "pipe" --> F
    F -- "RTMP(S): FLV com H.264 + AAC" --> Y
    Y --> T
    T -- "HTTP, com o atraso do próprio YouTube" --> P
```

Repare no último trecho: o YouTube soma o atraso **dele** ao minuto do projeto. O público vê a partida com *pelo menos* um minuto de atraso, nunca menos.

### YouTube: transmissão, fluxo e vínculo

No YouTube Studio, "criar uma live" parece uma coisa só. Na API são três:

| Recurso da API | Nome nesta wiki | O que é | Vive quanto tempo |
|---|---|---|---|
| `liveBroadcast` | **Transmissão** | O evento que o público vê: título, descrição, privacidade, horário, a página com o player e o chat | Uma por partida (e mais uma a cada vez que o YouTube encerra a anterior no meio dela; desde 2027-01-01, no máximo três por partida) |
| `liveStream` | **Fluxo** (a sua chave é a **chave de stream**) | O ponto de entrada do vídeo: um endereço de ingestão e uma chave | Reutilizável: o mesmo para todas as partidas de um servidor de jogo |
| `bind` | **Vínculo** | A ligação "esta transmissão recebe o vídeo deste fluxo" | Enquanto durar a transmissão |

```mermaid
flowchart TB
    subgraph CANAL["Canal do YouTube"]
        subgraph F1["Fluxo 'servidor-1' (reutilizável)"]
            K1["endereço de ingestão + chave"]
        end
        subgraph F2["Fluxo 'servidor-2' (reutilizável)"]
            K2["endereço de ingestão + chave"]
        end
        B1["Transmissão<br/>'Dark Carnival 812 x 640 | Servidor 1'"]
        B2["Transmissão<br/>'No Mercy | Servidor 1'"]
        B3["Transmissão<br/>'The Parish 420 x 388 | Servidor 2'"]
    end
    C1["Contêiner servidor-1"] -- "RTMP" --> K1
    C2["Contêiner servidor-2"] -- "RTMP" --> K2
    K1 -. "vínculo (1ª partida)" .-> B1
    K1 -. "vínculo (2ª partida)" .-> B2
    K2 -. "vínculo" .-> B3
```

Os títulos da figura são fictícios.

Por que separar? Porque o que muda a cada partida (título, horário) é diferente do que não muda (para onde o codificador envia). O programa procura o fluxo **pelo título**, que é o identificador público do servidor de jogo; se não acha, cria. Assim, a chave é a mesma entre partidas, e cada partida ganha uma transmissão nova.

### O ciclo de vida de uma transmissão

Uma transmissão passa por estados: criada, pronta (já vinculada), **ao vivo**, **encerrada**. A API tem oito valores para esse estado (`lifeCycleStatus`); o que o programa faz com cada um está em [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#livestatusasync-duas-requisições). O programa não empurra cada passo. Ele cria a transmissão com duas opções ligadas e deixa o YouTube fazer o resto:

| Opção | O que faz, segundo a documentação da API |
|---|---|
| `enableAutoStart: true` | A transmissão entra no ar sozinha quando o vídeo começa a chegar no fluxo vinculado |
| `enableAutoStop: true` | A transmissão se encerra sozinha pouco depois de o vídeo parar de chegar |
| `enableDvr: true` | O público pode voltar no tempo durante a live |
| `latencyPreference: "normal"` | A latência padrão do YouTube (a menor delas não interessa: o projeto **quer** atraso) |
| `privacyStatus` | `public`, `unlisted` ou `private`, do campo **Quem pode assistir à transmissão**, que vem do site no plano |
| `selfDeclaredMadeForKids: false` | Declaração obrigatória: o conteúdo não é feito para crianças |

No fim da partida, depois de enviar o último segmento, o programa pergunta ao YouTube em que estado a transmissão está e age conforme a resposta. No ar, pede explicitamente o encerramento (`transition` para `complete`), como sempre. Se ela nunca entrou no ar (`created` ou `ready`), **apaga** a transmissão, para que não fique agendada no canal. Se o YouTube já a encerrou, não pede nada. O `enableAutoStop` fica como rede de segurança.

O programa também passou a observar essa rede: com a transmissão no ar, ele pergunta o estado uma vez por minuto. Se o YouTube a encerrar sozinho com a partida em andamento (o vídeo ficou tempo demais sem chegar), a partida segue numa **transmissão nova**, no mesmo fluxo, porque uma transmissão encerrada não volta a tocar ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#quando-o-youtube-encerra-a-transmissão-no-meio-da-partida)). Desde 2027-01-01 isso tem um limite: uma partida tem no máximo três transmissões, e quando o YouTube encerra a terceira o resto da partida não é transmitido ([o limite](../03-codigo/07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)). A pergunta antes do fim, o apagar e a transmissão nova são desta revisão. Foram **vistos no YouTube de verdade em 2027-01-01**, numa live de teste, como o limite; o apagar da transmissão que não pôde ser ligada à chave continua só nos testes unitários ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)).

Visto na primeira live de verdade (2026-12-25): a transmissão foi criada, vinculada e entrou no ar sem ninguém clicar. No fim, o programa parou a captura às 10:53:00 e registrou o encerramento da transmissão às 10:54:07, depois de enviar o minuto de vídeo que ainda esperava na fila.

### Incorporação: o vídeo tocando em outro site

**Incorporar** um vídeo é fazê-lo tocar dentro de outra página, com o player do YouTube. O site faz isso na página ao vivo do servidor. Cada vídeo do YouTube tem uma opção "permitir incorporação", que na API é o campo `status.embeddable` do **vídeo** (o recurso `videos`), e não da transmissão. Com ela desligada, o player dentro de outro site recusa o vídeo (erro 150), e o site mostra a saída dele: a imagem da transmissão e o caminho para o YouTube.

O que se viu na noite de 2026-12-25, em produção, com transmissões públicas de verdade:

| O que o programa fez | O que o YouTube fez |
|---|---|
| Criou a transmissão sem dizer nada sobre incorporação | A transmissão nasceu com a opção **desligada**. Marcada à mão no YouTube Studio, na transmissão já no ar, o vídeo passou a tocar no site na hora |
| Pediu na criação: `contentDetails.enableEmbed = true` (pull request #12) | Recusou a transmissão **inteira**: `400 invalidEmbedSetting` ("Embed setting was invalid"). Nenhuma transmissão começou com essa versão |
| Criou como antes e pediu no vídeo (`videos.update`, `status.embeddable`), logo depois de criar e vincular (pull request #13) | Respondeu 200 e **ignorou**: a opção continuou desligada |
| Fez o mesmo pedido quando a transmissão entrou no ar (pull request #14; o código de hoje, do pull request #15, repete esse pedido até o YouTube aceitar) | **Funcionou**: a transmissão seguinte tocou dentro do site sozinha |

É por isso que o programa cria a transmissão **sem** `enableEmbed` e faz o pedido da primeira resposta `live` em diante, a cada anúncio, até o YouTube aceitar ou as cinco tentativas acabarem ([`AllowOnOtherSitesAsync`](../03-codigo/06-transmissoes-youtube-e-rtmp.md#allowonothersitesasync-três-requisições)).

> ⚠️ **Atenção: isto é o que foi observado, não uma regra provada.** A ajuda do YouTube lista a incorporação de transmissões ao vivo entre os **recursos avançados** de um canal. Mais cedo em 2026-12-25 o YouTube Studio mostrava esses recursos, no canal das transmissões, como qualificados, mas não ativados; mais tarde nessa noite, depois das duas falhas e antes do acerto, como ativados. Ninguém registrou a hora da mudança. Entre as falhas e o acerto mudaram duas coisas: o momento do pedido e, talvez, a ativação dos recursos. O teste não diz qual decidiu, nem se as duas são necessárias. Outro projeto relata a mesma ordem: a incorporação só é ligada depois de a transmissão estar no ar. **Não testado:** o pedido na criação (`enableEmbed`) num canal com os recursos avançados já ativados, e uma transmissão privada ou não listada com o pedido ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md#5b-os-recursos-avançados-para-o-vídeo-tocar-no-site)).

### Várias lives num mesmo canal

Um canal aguenta várias lives ao mesmo tempo (até 10 fluxos ativos). Por isso os contêineres podem **compartilhar um canal**, desde que cada um use o **seu** fluxo. O programa cuida disso sozinho: o nome do fluxo é o **identificador público do servidor de jogo** que o contêiner transmite, e ele vem do site, junto com o resto do plano de transmissão.

```
contêiner servidor-1 → chave de transmissão do servidor "competitive-1" → fluxo "competitive-1"
contêiner servidor-2 → chave de transmissão do servidor "competitive-2" → fluxo "competitive-2"
```

Os identificadores são fictícios. Só haveria dois contêineres no mesmo fluxo se os dois recebessem a chave de transmissão do **mesmo** servidor de jogo. Duas lives simultâneas num canal foram testadas em 2026-12-26, uma de cada servidor de jogo.

> **Até 2026-12-24** o nome do fluxo era uma configuração de cada contêiner (`Stream:Broadcast:YouTube:StreamTitle`), e era preciso dar um valor diferente a cada um. Ela não existe mais.

### OAuth 2.0: os papéis

O OAuth 2.0 é um padrão para **delegar** acesso: o dono de um recurso autoriza um programa a agir em nome dele, com limites, sem entregar a senha. Quatro papéis:

| Papel | Quem é, no projeto |
|---|---|
| **Dono do recurso** | A pessoa dona do canal do YouTube |
| **Cliente** | O aplicativo registrado no Google Cloud, que o Google conhece por um par: o **client id** (público) e o **client secret** (segredo). Quem guarda esse par e o usa diante do Google é o **site** (o L4D2 PlayStats Hub) |
| **Servidor de autorização** | O Google: mostra a tela de consentimento e emite os tokens |
| **Servidor do recurso** | A YouTube Data API: aceita pedidos que trazem um token válido |

E um quinto conceito, o **escopo**: a lista do que foi autorizado. O projeto pede `https://www.googleapis.com/auth/youtube`, que cobre gerenciar a conta do YouTube. O token não serve para ler e-mails, por exemplo.

**Onde entra o programa que transmite?** Ele não é o cliente OAuth: nunca fala com o servidor de autorização. Ele pede ao site um access token já pronto e o usa na YouTube Data API. Desde 2026-12-24 o desenho tem, então, duas camadas:

| Camada | Quem pede a quem | Com que credencial | O que recebe |
|---|---|---|---|
| **Programa → site** | O programa, no contêiner, pede ao site | A **chave de transmissão** do servidor de jogo (um segredo do site, não do Google) | O plano de transmissão e, quando precisa, um access token |
| **Site → Google** | O site pede ao servidor de autorização | *Client id*, *client secret* e *refresh token* | Um access token de cerca de uma hora |

A camada de cima **não é OAuth**: é uma chave simples, que o site confere. A de baixo é o OAuth de sempre, só que feito pelo site.

> 💡 **Analogia.** A procuração (o refresh token) fica no cofre do escritório (o site). O motorista (o programa) não a carrega: ele passa no escritório, mostra o crachá da empresa (a chave de transmissão) e sai com um crachá de visitante válido por uma hora (o access token). Se o caminhão for roubado, o ladrão leva o crachá da empresa, que o escritório cancela na hora, e não a procuração. Onde deixa de valer: enquanto ninguém cancela, o crachá roubado ainda consegue pedir crachás de visitante.

### Access token × refresh token

O consentimento acontece **uma vez**, com uma pessoa na frente do navegador. Dele saem dois tokens:

| | **Access token** | **Refresh token** |
|---|---|---|
| Para que serve | Vai em cada chamada à API, no cabeçalho `Authorization: Bearer ...` | Serve só para pedir um access token novo |
| Validade | Curta: cerca de uma hora | Longa: até ser revogado (com as exceções da próxima seção) |
| Quem vê | O site (que o recebe do Google e o repassa), o programa e a API do YouTube | Só o site e o servidor de autorização do Google |
| Onde fica | Na memória do programa, durante uma operação. Ninguém o guarda | No banco de dados do site, criptografado. **Não chega à máquina que transmite** |

```mermaid
sequenceDiagram
    autonumber
    participant D as Dono do canal (na configuração)
    participant G as Google (autorização)
    participant S as Site (hub)
    participant P as Programa
    participant Y as YouTube Data API
    Note over D,G: Uma vez, na configuração
    D->>G: abre a tela de consentimento (client id, escopo, acesso "offline")
    G-->>D: "Permitir que este app gerencie seu canal?"
    D->>G: Permitir
    G-->>D: código de autorização
    D->>G: troca o código por tokens (client id + client secret)
    G-->>D: access token + refresh token
    D->>S: digita client id, client secret e refresh token na administração
    Note over S: o site guarda os dois segredos criptografados
    Note over P,Y: A cada partida, sem ninguém
    P->>S: POST api/broadcast/youtube-token (chave de transmissão)
    S->>G: POST /token (client id, client secret, refresh token)
    G-->>S: access token (vale ~1 h)
    S-->>P: access token
    P->>Y: chamadas com Authorization: Bearer <access token>
```

A metade de cima do diagrama é feita por uma pessoa, uma vez; o passo a passo está em [Canal do YouTube](../04-operacao/03-canal-do-youtube.md). A metade de baixo é o que o código das duas partes faz.

| Pergunta | Resposta |
|---|---|
| Por que o programa não guarda o refresh token, como fazia até 2026-12-24? | Porque ele é a senha do canal, e a máquina que transmite roda a Steam e o jogo, programas de terceiros. No site ele fica num lugar só, criptografado, e serve a todos os servidores de jogo. E o dono do projeto prefere configurar pela tela do site a editar arquivos `.env` |
| O que isso custa? | O site passou a ser necessário também para falar com o YouTube: fora do ar, nenhuma transmissão é criada, renomeada ou encerrada pelo programa. E quem tiver a chave de transmissão de um servidor consegue pedir access tokens do canal |
| O site guarda o access token para reaproveitar? | Sim, desde a v0.10.94 do site (em produção desde a noite de 2026-12-24): ele guarda o acesso em memória até 5 minutos antes de vencer e só pergunta ao Google quando não tem um que ainda valha. Até a v0.10.93, cada pedido do programa virava uma troca nova no Google. O **programa** continua sem guardar nada: pede ao site a cada operação |

### "Testing" × "In production": o token que expira em 7 dias

Todo cliente OAuth do Google pertence a um projeto, e o projeto tem uma tela de consentimento com um **estado de publicação**:

| Estado | Efeito no refresh token |
|---|---|
| **Testing** (o inicial) | O refresh token **expira em 7 dias** |
| **In production** | O refresh token não tem esse prazo |

"In production" aqui é só o nome do estado da tela de consentimento no Google Cloud (no console em português, "Testando" e "Em produção"). Não quer dizer que o programa está pronto para produção. Neste projeto o app foi publicado em 2026-12-24 e está "Em produção", sem verificação do Google, o que basta para o canal do próprio dono. Sem publicar, a transmissão automática pararia de funcionar uma semana depois de configurada, com o Google respondendo que a concessão é inválida.

Mesmo publicado, um refresh token deixa de valer se o dono revogar o acesso na conta Google ou se ficar muito tempo sem uso (a documentação do Google fala em seis meses).

### Cotas da API

A YouTube Data API não cobra por chamada, mas tem uma **cota diária por projeto**, medida em unidades. O valor padrão é de 10.000 unidades por dia para os métodos usados aqui. Cada operação custa um número de unidades. Pela tabela oficial de custos, consultada em 2026-12-24 e lida de novo em 2026-12-31, **todos os métodos de `liveBroadcasts` e de `liveStreams` custam 1 unidade**, leitura ou escrita; `videos.list` custa 1 e `videos.update` custa **50**. O que o programa chama (confira os valores atuais no link do fim da página):

| Chamada | Quando | Custo |
|---|---|---|
| `liveStreams.list` | Toda transmissão | 1 |
| `liveStreams.insert` | Só na primeira vez (o fluxo é reutilizável) | 1 |
| `liveBroadcasts.insert` | Toda transmissão | 1 |
| `liveBroadcasts.bind` | Toda transmissão | 1 |
| `liveBroadcasts.delete` | Desta revisão: quando o vínculo falha, e no fim de uma transmissão que nunca entrou no ar | 1 |
| `liveBroadcasts.update` | A cada mudança de título e descrição: no máximo uma a cada 30 s, e só quando o texto muda | 1 por mudança |
| `liveBroadcasts.list` | A pergunta do estado. Desde a noite de 2026-12-25, até a transmissão entrar no ar: no máximo uma a cada 20 s (durante a partida, a cada 30 s). Desta revisão em diante ela **continua** depois disso, uma por minuto enquanto a transmissão durar, e há mais uma no fim, antes do encerramento | 1 por pergunta |
| `liveBroadcasts.transition` | No fim de uma transmissão que está no ar | 1 |
| `videos.list` e `videos.update` | Desde a noite de 2026-12-25: o pedido de incorporação, a partir da entrada no ar: uma leitura e uma escrita por tentativa, no máximo cinco tentativas por transmissão, e uma só quando o YouTube aceita de primeira | 1 + 50: **51 por tentativa** |

A conta de uma partida de **3 horas**, num servidor, feita sobre o código e sobre essa tabela (o consumo real **não foi medido**):

| Parte | Como costuma ser | No pior caso |
|---|---|---|
| O começo (achar o fluxo, criar a transmissão, vincular) | 3 | 4 (o fluxo ainda não existe) |
| As perguntas até entrar no ar | 4 (atraso de 1 min) | 32 (atraso de 15 min) |
| O pedido de incorporação | 51 (aceito de primeira) | 255 (cinco tentativas) |
| As mudanças de título e descrição | cerca de 30 (suposição) | 360 (uma a cada 30 s, as três horas) |
| As perguntas com a transmissão no ar | 180 | 180 |
| O fim (a pergunta e o encerramento, ou o apagar) | 2 | 2 |
| **Total** | **cerca de 270** | **cerca de 830** |

Com dois servidores e uma partida dessas em cada um: cerca de 540 unidades, 5,4 % da cota padrão (no pior caso, cerca de 1.660, 17 %). A pergunta de um minuto é a parcela que cresce com o tempo no ar: 60 unidades por hora, por servidor. Dois servidores no ar 24 horas gastariam 2.880 unidades só com ela (29 %). E cada transmissão aberta no meio de uma partida, depois de o YouTube encerrar a anterior, paga o começo de novo: 3 unidades, as perguntas até entrar no ar e pelo menos 51 do pedido de incorporação. Desde 2027-01-01 são no máximo duas dessas por partida (três transmissões ao todo).

> ⚠️ **Atenção: esta conta foi corrigida.** Até 2026-12-23, esta página dizia que as escritas custavam 50 unidades (151 por partida, cerca de 66 partidas por dia). A tabela oficial não diz isso para os métodos de transmissão ao vivo: são de 1 unidade. O número 50 vale para outros métodos da API, que o programa não usava. Desde a noite de 2026-12-25 ele usa dois métodos de fora desse grupo, `videos.list` e `videos.update`, de uma a cinco vezes por transmissão: o segundo é um desses de 50 unidades (lido em 2026-12-31).

Com esses custos, a cota padrão está longe de ser um limite numa noite normal: uma partida de três horas gasta cerca de 270 unidades. Numa partida sem falhas, o que mais pesa é a pergunta de um minuto e o pedido de incorporação. O que pode consumir cota sem medida é a **repetição de erro**: uma criação que falha é tentada de novo enquanto a partida durar, e cada tentativa faz uma ou mais chamadas. Por isso o programa espera **1 minuto** entre uma tentativa recusada e a seguinte (`AppConsts.BroadcastRetryInterval`; até 2026-12-24 eram 15 s, quatro tentativas por minuto). A pausa está em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#uma-criação-recusada-espera-um-minuto). O consumo real **não foi medido**. As chamadas rodaram contra a API real, com sucesso, pela primeira vez na live de 2026-12-25: achar ou criar o fluxo, criar a transmissão, vincular, mudar o título e encerrar.

A troca do refresh token por um access token é feita em outro serviço do Google e não entra nessa cota. Hoje quem a faz é o site. O programa pede um access token ao site uma vez no início, uma por mudança de título e uma no fim de cada transmissão (desde a noite de 2026-12-25, também uma por pergunta "já está no ar?" e uma por tentativa do pedido de incorporação); o site, desde a v0.10.94, responde com o acesso que guardou enquanto ele vale e só faz a troca no Google quando precisa de um novo.

### O que o código chama

Tudo está em [`YouTubeBroadcastService`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs). O método que inicia uma transmissão:

```csharp
public async Task<Broadcast> StartAsync(BroadcastPlan plan, BroadcastDescription description, CancellationToken cancellationToken)
{
    var token = await TokenAsync(cancellationToken);
    var stream = await FindStreamAsync(token, plan.Server, cancellationToken) ?? await CreateStreamAsync(token, plan.Server, cancellationToken);
    var scheduledAt = time.GetUtcNow();
    var id = await CreateBroadcastAsync(token, plan.Privacy, description, scheduledAt, cancellationToken);
    var bindUrl = string.Format(CultureInfo.InvariantCulture, AppConsts.YouTubeBindUrl, id, stream.Id);

    try
    {
        await SendAsync(HttpMethod.Post, bindUrl, token, null, cancellationToken);
    }
    catch (HttpRequestException)
    {
        // Whoever asked for the broadcast never learns of one that failed here, and asks for another: each try would leave one more on the channel, waiting for a video that never comes.
        try
        {
            await DeleteAsync(id, token, cancellationToken);

            logger.LogInformation("The broadcast that could not be bound to its stream was removed from YouTube.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("The broadcast that could not be bound to its stream stays on the channel: {Message}", exception.Message);
        }

        throw;
    }

    return new Broadcast
    {
        Id = id,
        ScheduledAt = scheduledAt,
        IngestUrl = stream.IngestUrl
    };
}
```

| Linha | O que faz |
|---|---|
| `BroadcastPlan plan` | O plano de transmissão que o programa leu do site. Daqui saem o nome do fluxo (`plan.Server`) e a privacidade (`plan.Privacy`) |
| `TokenAsync` | Pede um access token **ao site**. Acontece em **toda** chamada de `StartAsync`, de `UpdateAsync` e de `EndAsync`: o programa não guarda o access token |
| `FindStreamAsync(...) ?? CreateStreamAsync(...)` | Procura, entre os fluxos do canal, o que tem como título o identificador público do servidor de jogo. Se não houver, cria um, marcado como reutilizável |
| `scheduledAt = time.GetUtcNow()` | O horário de agora, guardado numa variável porque vai ser usado de novo |
| `CreateBroadcastAsync(token, plan.Privacy, ...)` | Cria a transmissão com o título e a descrição da partida, o horário e a privacidade do plano |
| `bindUrl` + `SendAsync` | Vincula a transmissão ao fluxo |
| `catch (HttpRequestException)` + `DeleteAsync` + `throw;` | Desta revisão. Se o vínculo falha, a transmissão recém-criada é **apagada** antes de o erro subir: quem pediu a transmissão nunca fica sabendo dela e vai pedir outra, e sem isso cada tentativa deixaria mais uma no canal. Se o apagar também falha, sai um aviso e a falha que sobe continua sendo a do vínculo. Só testes unitários; não visto no YouTube |
| `return new Broadcast` | Devolve ao resto do programa o identificador (para mudar o título e encerrar depois), o **horário agendado** e o **endereço de ingestão** (para o `ffmpeg` do envio) |

Por que guardar o horário: para mudar o título e a descrição de uma transmissão, a API exige que o pedido repita o `scheduledStartTime` dela. O `UpdateAsync` manda o mesmo horário da criação, com o título e a descrição novos, num `PUT liveBroadcasts?part=id,snippet`. Quando e com que texto isso acontece está em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).

O pedido do token. No serviço do YouTube ele tem duas linhas:

```csharp
private async Task<string> TokenAsync(CancellationToken cancellationToken)
{
    var token = await hub.YouTubeTokenAsync(cancellationToken) ?? throw new HttpRequestException("The site gave no access to YouTube.");

    return token.AccessToken;
}
```

E quem fala com o site é o [`HubClient`](../../src/L4D2MatchStream/Hub/HubClient.cs):

```csharp
public async Task<YouTubeToken?> YouTubeTokenAsync(CancellationToken cancellationToken)
{
    return await SendWithKeyAsync<YouTubeToken>(HttpMethod.Post, AppConsts.YouTubeTokenPath, cancellationToken);
}

private async Task<T?> SendWithKeyAsync<T>(HttpMethod method, string path, CancellationToken cancellationToken) where T : class
{
    using var request = KeyedRequest(method, path);

    return await SendAsync<T>(request, cancellationToken);
}

private HttpRequestMessage KeyedRequest(HttpMethod method, string path)
{
    var request = new HttpRequestMessage(method, path);

    request.Headers.TryAddWithoutValidation(AppConsts.KeyHeader, settings.Key);

    return request;
}
```

| Trecho | O que faz |
|---|---|
| `AppConsts.YouTubeTokenPath` | `api/broadcast/youtube-token`, no endereço do site |
| `SendWithKeyAsync<T>` | O caminho das chamadas com a chave que leem uma resposta: esta e a leitura do plano (desde 2026-12-24) |
| `KeyedRequest` | O único lugar do `HubClient` que põe a chave numa requisição. Além dessas duas, passam por ele os avisos do vídeo no ar (`OnAirAsync` e `OffAirAsync`, da noite de 2026-12-25), que não leem resposta |
| `AppConsts.KeyHeader`, `settings.Key` | O cabeçalho `Authorization` leva a chave de transmissão (`Stream:Hub:Key`), pura, sem `Bearer` na frente. Por ela viajar assim, o programa só inicia com um site `https` ([a regra](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)) |
| `SendAsync<YouTubeToken>` | Devolve `null` quando o site não responde com sucesso, depois de registrar `The site answered <estado> for <endereço>.` |
| `?? throw new HttpRequestException(...)` | Sem token não há o que fazer: a operação falha com `The site gave no access to YouTube.` e é tentada de novo depois |

O programa não tem mais o *client id*, o *client secret* nem o *refresh token*: procure por eles no código e não vai achar. A troca no Google mudou de lado. O site, ao receber esse pedido, confere a chave e, se não tem um acesso guardado que ainda valha, lê os três valores salvos na administração e faz um `POST` de formulário (`application/x-www-form-urlencoded`, não JSON) para `https://oauth2.googleapis.com/token`, com `grant_type=refresh_token`. Da resposta do Google ele repassa ao programa só o `access_token` e a validade. Esse código está no outro repositório, o do site (`l4d2-playstats-hub`).

| O site responde | Quando |
|---|---|
| `200`, com `accessToken` e `expiresInSeconds` | O Google entregou o token |
| `401` | A chave de transmissão não vale |
| `409`, com `NotConfigured` | Falta algum dos três valores na administração do site |
| `502`, com `Refused` | O Google recusou os valores, ou não respondeu a tempo |

O endereço de ingestão é montado em [`YouTubeStream.From`](../../src/L4D2MatchStream/Broadcasts/Models/YouTubeStream.cs):

```csharp
var ingestion = item["cdn"]?["ingestionInfo"];
var address = ingestion?["rtmpsIngestionAddress"] ?? ingestion?["ingestionAddress"];
var name = ingestion?["streamName"];
...
IngestUrl = address.GetValue<string>() + AppConsts.IngestSeparator + name.GetValue<string>()
```

O programa prefere o endereço **RTMPS** (com TLS) e só cai para o RTMP simples se a resposta não o trouxer. O endereço final é `endereço + "/" + chave`.

A sequência completa de uma partida:

```mermaid
sequenceDiagram
    autonumber
    participant P as Programa
    participant S as Site (hub)
    participant G as oauth2.googleapis.com
    participant Y as YouTube Data API v3
    participant I as Ingestão RTMP(S)
    Note over P,S: ao iniciar e uma vez por minuto
    P->>S: GET api/broadcast/settings (chave de transmissão)
    S-->>P: o plano de transmissão
    Note over P: o jogo entrou no servidor
    P->>S: POST api/broadcast/youtube-token (chave de transmissão)
    S->>G: POST /token (refresh token)
    G-->>S: access token
    S-->>P: access token
    P->>Y: GET liveStreams?mine=true (procura o fluxo pelo título)
    opt não existe
        P->>Y: POST liveStreams (cria o fluxo reutilizável)
    end
    P->>Y: POST liveBroadcasts (título, descrição, privacidade, auto start/stop)
    Y-->>P: id da transmissão
    P->>Y: POST liveBroadcasts/bind (transmissão + fluxo)
    opt o vínculo falha (desta revisão)
        P->>Y: DELETE liveBroadcasts?id=... (apaga a transmissão recém-criada)
    end
    Note over P: captura começa; 1 min depois, o envio
    P->>I: RTMP(S): vídeo com atraso
    Note over Y: a transmissão entra no ar sozinha (enableAutoStart)
    loop desde 2026-12-25, a cada 20 s, até a resposta ser live
        P->>S: POST api/broadcast/youtube-token
        S-->>P: access token (o guardado no site, ou um novo pedido ao Google)
        P->>Y: GET liveBroadcasts?part=id,snippet,status (a transmissão já está no ar?)
    end
    loop uma vez por minuto, enquanto a transmissão está no ar (desta revisão)
        P->>S: POST api/broadcast/youtube-token
        S-->>P: access token (o guardado no site, ou um novo pedido ao Google)
        P->>Y: GET liveBroadcasts?part=id,snippet,status (o YouTube encerrou a transmissão?)
    end
    loop desde 2026-12-25, da primeira resposta live até o YouTube aceitar (no máximo 5 vezes)
        P->>S: POST api/broadcast/youtube-token
        S-->>P: access token (o guardado no site, ou um novo pedido ao Google)
        P->>Y: GET videos?part=id,status (lê a privacidade do vídeo)
        P->>Y: PUT videos?part=id,status (o que foi lido, e embeddable: true)
        Y-->>P: o vídeo como ficou (embeddable)
    end
    loop desde 2026-12-25, enquanto a transmissão está no ar
        P->>S: PUT api/broadcast/on-air (chave de transmissão, id do vídeo)
    end
    opt o título ou a descrição mudaram
        P->>S: POST api/broadcast/youtube-token
        S-->>P: access token (o guardado no site, ou um novo pedido ao Google)
        P->>Y: PUT liveBroadcasts (id, título, descrição, scheduledStartTime)
    end
    Note over P: a partida acaba e a fila esvazia
    P->>S: DELETE api/broadcast/on-air (desde 2026-12-25)
    P->>S: POST api/broadcast/youtube-token
    S-->>P: access token (o guardado no site, ou um novo pedido ao Google)
    P->>Y: GET liveBroadcasts?part=id,snippet,status (desta revisão: em que estado ela está?)
    alt nunca entrou no ar (created ou ready)
        P->>Y: DELETE liveBroadcasts?id=... (apaga a transmissão)
    else o YouTube já a encerrou (complete)
        Note over P: nada a pedir
    else qualquer outro estado
        P->>Y: POST liveBroadcasts/transition?broadcastStatus=complete
    end
```

Os passos marcados "desta revisão" (os dois `DELETE`, a pergunta de um minuto e a pergunta antes do fim) nasceram só com testes unitários. Em 2027-01-01 uma live de teste os mostrou no YouTube de verdade, menos o `DELETE` da transmissão que não pôde ser ligada à chave ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)). Os passos marcados "desde 2026-12-25" são da noite desse dia: a pergunta ao YouTube, o pedido de incorporação e os dois avisos ao site. Foram publicados e vistos em produção nessa mesma noite, com transmissões públicas de verdade ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25) · [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)).

| Passo | Método e endereço (constantes em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs); os do site, em [`AppConsts.cs`](../../src/L4D2MatchStream/AppConsts.cs)) | Corpo |
|---|---|---|
| Plano | `GET <site>/api/broadcast/settings`, com a chave de transmissão no cabeçalho `Authorization` | |
| Token | `POST <site>/api/broadcast/youtube-token`, com o mesmo cabeçalho | Vazio. (É o site que manda ao Google o formulário com `client_id`, `client_secret`, `refresh_token` e `grant_type`) |
| Achar o fluxo | `GET .../youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50` | |
| Criar o fluxo | `POST .../youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails` | `snippet.title`, `cdn` (`ingestionType: rtmp`, resolução e taxa de quadros `variable`), `contentDetails.isReusable: true` |
| Criar a transmissão | `POST .../youtube/v3/liveBroadcasts?part=id,snippet,status,contentDetails` | `snippet` (título, descrição, `scheduledStartTime`), `status` (privacidade), `contentDetails` (auto start/stop, DVR, latência) |
| Vincular | `POST .../youtube/v3/liveBroadcasts/bind?part=id,contentDetails&id=<transmissão>&streamId=<fluxo>` | |
| Mudar o título e a descrição | `PUT .../youtube/v3/liveBroadcasts?part=id,snippet` | `id`, `snippet` (título, descrição e o mesmo `scheduledStartTime` da criação) |
| Encerrar | `POST .../youtube/v3/liveBroadcasts/transition?part=id,status&broadcastStatus=complete&id=<transmissão>` | |
| Apagar a transmissão (desta revisão: a que não pôde ser vinculada e a que nunca entrou no ar) | `DELETE .../youtube/v3/liveBroadcasts?id=<transmissão>` | |
| Perguntar em que estado a transmissão está (desde a noite de 2026-12-25, até ela entrar no ar; desta revisão em diante, também uma vez por minuto com ela no ar e uma vez antes do fim) | `GET .../youtube/v3/liveBroadcasts?part=id,snippet,status&id=<transmissão>` | |
| Pedir que o vídeo possa tocar em outros sites (idem; da entrada no ar em diante, até o YouTube aceitar, no máximo cinco vezes) | `GET .../youtube/v3/videos?part=id,status&id=<transmissão>` e, em seguida, `PUT .../youtube/v3/videos?part=id,status` | No `PUT`: `id` e `status` (`privacyStatus`, `license` e `publicStatsViewable` como vieram no `GET`; `selfDeclaredMadeForKids` também, ou `false` se o vídeo não o trouxer; e `embeddable: true`). A resposta é lida: sem `embeddable: true` nela, vale como recusa |
| Dizer ao site qual vídeo está no ar (idem) | `PUT <site>/api/broadcast/on-air`, com a chave de transmissão no cabeçalho `Authorization` | `{"videoId":"<transmissão>"}`, e desde 2026-12-29 também `capturedAt` e `positionInSeconds` ([para os clipes](../03-codigo/06-transmissoes-youtube-e-rtmp.md#onde-o-vídeo-está-num-momento-da-partida)) |
| Dizer ao site que a transmissão acabou (idem) | `DELETE <site>/api/broadcast/on-air`, com o mesmo cabeçalho | |

Qualquer resposta do YouTube que não seja de sucesso vira uma exceção com o código e o texto que ele mandou (`YouTube answered 403: ...`), que aparece no log do contêiner. Uma recusa do **site** no pedido do token aparece de outro jeito: `The site answered <estado> for .../api/broadcast/youtube-token.`, seguida de `The site gave no access to YouTube.`

### O modo `Rtmp`: sem API nenhuma

`Stream:Broadcast:Kind` escolhe entre duas implementações da mesma interface ([`IBroadcastService`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs)):

| `Kind` | Classe | O que faz |
|---|---|---|
| `YouTube` | `YouTubeBroadcastService` | Tudo o que esta página descreve |
| `Rtmp` (o padrão do código) | `RtmpBroadcastService` | Nada de API: devolve o endereço fixo de `Stream:Broadcast:RtmpUrl`. Não cria nem encerra nada, e não pede token ao site. Desde a noite de 2026-12-25, responde sempre "não" à pergunta "já está no ar?", e por isso o site nunca é avisado de vídeo nenhum neste modo. O plano de transmissão continua sendo lido: é ele que diz se o servidor é transmitido, com quantos jogadores e com que atraso |

O modo `Rtmp` é o que os testes usam: o envio vai para um servidor RTMP local (o **mediamtx**), e dá para assistir com um player. Foi assim que o atraso de 63 segundos foi medido no teste ponta a ponta. O que esse teste prova é a metade de baixo desta página (FLV sobre RTMP, com o atraso certo). A metade de cima (API e OAuth) foi vista funcionando na primeira live de verdade, em 2026-12-25, em produção, com `Kind=YouTube`.

### Caso 11: o canal também dá trabalho

Três tropeços ao preparar o canal, antes de qualquer linha de código rodar:

| O que aconteceu | O que aprender |
|---|---|
| O nome do canal com `\|` ou com um domínio foi recusado | Escolha um nome simples |
| A verificação por telefone não "pegou" | Ela vale para o **canal ativo no navegador** naquele momento. Com mais de um canal na conta, confira qual está selecionado |
| As lives não estavam disponíveis logo depois de ativar | A liberação leva **até 24 horas** |

## Exemplo concreto

O pedido do token, como vai pela rede, nos seus dois trechos. Os valores entre `<...>` são segredos e nunca aparecem em documentação. Primeiro, do programa ao site:

```http
POST /api/broadcast/youtube-token HTTP/1.1
Host: example.com
Authorization: <id público do servidor>:<segredo>
```

Depois, do site ao Google:

```http
POST /token HTTP/1.1
Host: oauth2.googleapis.com
Content-Type: application/x-www-form-urlencoded

client_id=<client-id>&client_secret=<client-secret>&refresh_token=<refresh-token>&grant_type=refresh_token
```

O Google responde ao site:

```json
{ "access_token": "<access-token>", "expires_in": 3599, "token_type": "Bearer" }
```

E o site responde ao programa, só com o que ele precisa:

```json
{ "accessToken": "<access-token>", "expiresInSeconds": 3599 }
```

E o corpo que o programa manda para criar a transmissão, com um título **fictício** (o dos testes unitários) e a privacidade `Unlisted`:

```json
{
  "snippet": {
    "title": "Dark Carnival 812 x 640 | Competitive 1",
    "description": "Competitive 1\nhttps://stats.example.com/servers/competitive-1",
    "scheduledStartTime": "2026-12-23T20:00:00.0000000+00:00"
  },
  "status": {
    "privacyStatus": "unlisted",
    "selfDeclaredMadeForKids": false
  },
  "contentDetails": {
    "enableAutoStart": true,
    "enableAutoStop": true,
    "enableDvr": true,
    "latencyPreference": "normal"
  }
}
```

O título vem do modelo que o site manda no plano (o campo **Título da transmissão** do servidor de jogo; sem nada definido, `{campaign} {score} | {server}`): a campanha e o nome do servidor são os que o site informa, e o placar é o que o site já publicou do jogo que está no ar (vazio no começo). O modelo também aceita `{date}`, a hora local do contêiner (a variável `TZ`) no começo da transmissão. O título é cortado em 100 caracteres e perde os sinais `<` e `>`, que o YouTube recusa; a descrição vai até 5000 caracteres.

## 🧪 Experimente

**Os testes unitários das requisições** (em qualquer máquina com o SDK do .NET 11), na raiz do repositório:

```bash
dotnet test --filter "FullyQualifiedName~YouTubeBroadcastServiceTests"
```

Eram 13 testes até a tarde de 2026-12-25; desde a noite desse dia eram 24 casos (21 métodos), com os da pergunta "já está no ar?" e os do pedido de incorporação; em 2026-12-31 são **36 casos (27 métodos)**, com os do apagar, os do fim que pergunta o estado e os dos oito estados da transmissão. Abra [`YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs) ao lado: cada um enfileira respostas de mentira e confere o que o programa enviou.

**RTMP de verdade, sem YouTube** (precisa de Docker e do `ffmpeg`). Suba um servidor RTMP local, envie uma imagem de teste e assista:

```bash
# terminal 1: o servidor RTMP (o mesmo usado nos testes do projeto)
docker run --rm --name rtmp-estudo -p 1935:1935 bluenviron/mediamtx:latest

# terminal 2: um "codificador" enviando imagem e som de teste em FLV por RTMP
ffmpeg -hide_banner -re -f lavfi -i sine=frequency=440 -re -f lavfi -i testsrc2=size=1280x720:rate=30 \
  -c:v libx264 -preset veryfast -g 60 -pix_fmt yuv420p -c:a aac -f flv rtmp://localhost:1935/live/estudo

# terminal 3: o "público"
ffplay rtmp://localhost:1935/live/estudo
```

`live` é a aplicação e `estudo` faz o papel da chave. Pare o terminal 2 com `q` e veja o player parar: é o que o `enableAutoStop` observa do lado do YouTube.

**O programa inteiro com o atraso**, ainda sem YouTube:

```bash
cd tests/container
docker compose up --build
# em outro terminal, um minuto depois de a "partida" começar:
ffplay rtmp://localhost:1936/live/servidor-test
```

A porta 1936 é publicada só em `127.0.0.1`: o `ffplay` precisa rodar na mesma máquina. Em 2026-12-24, com o programa de hoje, essa montagem foi rodada até o começo da captura; o que chega ao servidor RTMP não foi conferido nessa execução ([O que foi testado](../05-testes/01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos)).

O vídeo tem escrita a hora em que foi capturado. Compare com o relógio: a diferença é o atraso.

**A troca de token à mão**, quando você tiver as credenciais (não cole os valores em lugar nenhum além do terminal). É a chamada que o **site** faz ao Google quando precisa de um access token novo:

```bash
curl --silent https://oauth2.googleapis.com/token \
  --data-urlencode "client_id=<client-id>" \
  --data-urlencode "client_secret=<client-secret>" \
  --data-urlencode "refresh_token=<refresh-token>" \
  --data-urlencode "grant_type=refresh_token"
```

Uma resposta com `access_token` quer dizer que as três credenciais estão certas. `invalid_grant` quer dizer que o refresh token não vale mais.

## E se...?

O que acontece **no programa** sai da leitura do código. O que acontece **no YouTube** vem da documentação dele. A primeira live de verdade (2026-12-25) correu sem nenhuma destas situações; a única já vista em produção é a do canal sem lives liberadas, na noite de 2026-12-24.

| Situação | O que acontece |
|---|---|
| **O refresh token expirou** (app em "Testing" há mais de 7 dias) ou foi revogado | O Google recusa a troca. O site registra o motivo no log **dele** e responde `502` ao programa. `StartAsync` lança `The site gave no access to YouTube.`, o passo falha e é tentado de novo a cada conferência (15 s). Não há live até alguém gerar outro token e salvá-lo no site |
| **As chaves do YouTube não foram salvas no site** | O site responde `409` sem perguntar nada ao Google. No programa, o efeito é o mesmo da linha de cima |
| **A chave de transmissão não vale** (vazia, trocada por outra no site, de outro servidor) | O site responde `401` tanto ao plano quanto ao token. Um programa que nunca leu um plano não vê partida nenhuma; um que já tinha lido segue detectando partidas, mas não consegue criar a transmissão |
| **O site está fora do ar** | Não há token: nenhuma transmissão é criada, renomeada ou encerrada pelo programa. O vídeo de uma transmissão que já está no ar continua indo para o YouTube, que não depende do site |
| **O canal não tem lives liberadas** | O YouTube recusa a criação da transmissão, e o texto da recusa aparece no log. Visto em produção na noite de 2026-12-24 (`403 livePermissionBlocked`). Nessa noite apareceu um defeito: enquanto a criação era recusada, o jogo era aberto de novo. Corrigido em 2026-12-25, com teste unitário, e publicado no mesmo dia (imagem da revisão `61830e7`). O teste em produção desse dia não mostrou este caso em particular: quem confere esta correção é o teste unitário ([Pontos de atenção](../06-pontos-de-atencao.md)) |
| **A cota do dia acabou** | As chamadas passam a ser recusadas até a cota ser renovada. As partidas desse intervalo não são transmitidas |
| **Dois contêineres com a chave de transmissão do mesmo servidor de jogo** | Os dois recebem o mesmo identificador, acham o mesmo fluxo e enviam vídeo com a mesma chave de stream |
| **A criação da transmissão funciona, mas o vínculo falha** | O serviço **apaga** a transmissão que acabou de criar e deixa o erro subir; o passo é repetido um minuto depois e cria outra. Até esta revisão sobrava uma transmissão vazia no canal a cada tentativa; agora só sobra se o apagar também falhar (o log diz `...stays on the channel`). Cada tentativa gasta uma unidade de cota a mais, a do apagar. Só testes unitários; não visto no YouTube |
| **O YouTube encerra a transmissão sozinho no meio da partida** (o vídeo ficou tempo demais sem chegar) | Em até um minuto o programa fica sabendo, registra um erro e abre **outra transmissão**, no mesmo fluxo. Um trecho da partida não vai ao ar. Desde 2027-01-01, no máximo três transmissões por partida: encerrada a terceira, o resto da partida não é transmitido. Visto no YouTube em 2027-01-01, numa live de teste: ele encerrou a transmissão entre 1 e 2 minutos depois de o vídeo parar ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01) · [Pontos de atenção](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |
| **A mudança de título e descrição falha** | O programa registra `The title and the description of the broadcast could not be changed: ...`, a transmissão segue com o título anterior e a mudança é tentada de novo (no mínimo 30 s depois) |
| **O YouTube demora demais para responder** | Depois de 30 s (`YouTubeTimeout`, de 2026-12-24; antes eram os 100 s padrão do `HttpClient`) o serviço desiste e lança o mesmo tipo de erro de uma recusa (`YouTube took too long to answer.`): registrada e tentada de novo. Até 2026-12-23, uma resposta que estourava o tempo limite derrubava o programa |
| **O pedido de encerramento falha**, ou a pergunta do estado que vem antes dele | O programa registra um aviso e segue. Pela documentação, o `enableAutoStop` encerra a transmissão quando o vídeo para de chegar |
| **O programa é morto no meio de uma live** (queda de energia, `SIGKILL`) | Ao voltar, ele não lembra da transmissão que tinha criado (ela fica só na memória): não pede o encerramento dela e, ao detectar a partida de novo, cria **outra**. Num encerramento normal é diferente: ele para a captura e o envio e pede o encerramento antes de sair |
| **A conexão RTMP cai** | O `ffmpeg` do envio morre, o programa percebe ao escrever nele, abre outro e tenta de novo a cada 2 s, a partir do segmento em que parou. Testado em 2026-12-24 com um servidor RTMP local reiniciado no meio da transmissão: o envio abriu de novo 2 s depois, sem deixar segmento de fora (o teste achou e corrigiu um defeito que deixava um de fora). Como o YouTube trata a reconexão não foi testado |
| **`Kind=Rtmp` com `RtmpUrl` vazio** | O `ffmpeg` do envio não tem para onde enviar e falha a cada tentativa |

## Onde isso aparece no projeto

| Onde | O que faz | Link |
|---|---|---|
| `IBroadcastService` | O contrato: `StartAsync` devolve onde enviar; `UpdateAsync` muda o título e a descrição; `EndAsync` encerra | [`IBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/IBroadcastService.cs) |
| `YouTubeBroadcastService` | Fluxo, transmissão, vínculo, mudança de título e descrição, encerramento, cada um com um token pedido ao site | [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs) · [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md) |
| `RtmpBroadcastService` | O endereço fixo dos testes | [`RtmpBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/RtmpBroadcastService.cs) |
| `YouTubeStream.From` | Lê o endereço de ingestão e a chave da resposta | [`YouTubeStream.cs`](../../src/L4D2MatchStream/Broadcasts/Models/YouTubeStream.cs) |
| `AppConsts.YouTube.cs` | Os endereços da API e os valores fixos | [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs) |
| `HubClient` | `PlanAsync` lê o plano de transmissão e `YouTubeTokenAsync` pede o access token, os dois com a chave de transmissão | [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) · [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) |
| `BroadcastPlan`, `YouTubeToken` | O que o site responde: o identificador do servidor, ligada ou não, o molde do título, a privacidade, os jogadores, os tempos e o atraso; e o access token | [`BroadcastPlan.cs`](../../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs) · [`YouTubeToken.cs`](../../src/L4D2MatchStream/Hub/Models/YouTubeToken.cs) |
| `HubSettings`, `BroadcastSettings` | `Url`, `Key` (a chave de transmissão) e os intervalos; `Kind` e `RtmpUrl`. As configurações do YouTube saíram do programa em 2026-12-24 | [`HubSettings.cs`](../../src/L4D2MatchStream/Settings/HubSettings.cs) · [`BroadcastSettings.cs`](../../src/L4D2MatchStream/Settings/BroadcastSettings.cs) |
| `Program.cs` | Escolhe a implementação conforme `Kind` | [`Program.cs`](../../src/L4D2MatchStream/Program.cs) |
| `DelayedPublisher` | O `ffmpeg` que envia em FLV para o endereço de ingestão | [`DelayedPublisher.cs`](../../src/L4D2MatchStream/Publishing/DelayedPublisher.cs) · [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md) |
| `deploy/server.env.example` | O endereço do site, a chave de transmissão e `Kind=YouTube`. Nenhuma variável do YouTube | [`server.env.example`](../../deploy/server.env.example) |
| Testes | Treze testes das requisições, com respostas de mentira | [`YouTubeBroadcastServiceTests.cs`](../../tests/L4D2MatchStream.Tests/Broadcasts/YouTubeBroadcastServiceTests.cs) · [O que foi testado](../05-testes/01-o-que-foi-testado.md) |
| Operação | Ativar as lives, criar o projeto e o cliente OAuth, obter o refresh token e salvar os três valores no site | [Canal do YouTube](../04-operacao/03-canal-do-youtube.md) |

## Confusões comuns

| Par | A diferença |
|---|---|
| **Transmissão × fluxo** | A transmissão (`liveBroadcast`) é o evento que o público vê, um por partida. O fluxo (`liveStream`) é a entrada do vídeo, reutilizada |
| **Fluxo × chave de stream** | A chave de stream é um campo do fluxo (`streamName`). No dia a dia os dois nomes se confundem |
| **Chave de stream × chave de transmissão** | A **chave de stream** é do YouTube: o segredo do fluxo, que vai no endereço RTMP; o programa a recebe da API e ninguém a digita. A **chave de transmissão** é do site: o segredo com que o programa se apresenta a ele (`Stream:Hub:Key`), gerado na administração e posto no `.env`. Até 2026-12-24 esta wiki chamava a primeira de "chave de transmissão" |
| **Nome do fluxo × título da transmissão** | O nome do **fluxo** é o identificador público do servidor de jogo (identifica o servidor no canal; o público não o vê). O título da **transmissão** sai do molde definido no site |
| **RTMP × RTMPS** | O mesmo protocolo, sem e com TLS |
| **RTMP × o que o público recebe** | RTMP é só a entrega do codificador à plataforma. O público recebe por HTTP |
| **Access token × refresh token** | O primeiro abre a API e dura cerca de uma hora. O segundo só serve para pedir o primeiro e dura até ser revogado |
| **Client secret × refresh token × chave de stream × chave de transmissão** | Quatro segredos diferentes: o do **aplicativo** perante o Google, o da **autorização** do dono do canal (os dois guardados no site), o do **ponto de ingestão** no YouTube, e o do **programa** perante o site |
| **OAuth × chave de API** | Uma chave de API identifica só o projeto e serve para dados públicos. Para agir **em nome de um canal** é preciso OAuth |
| **"Testing" × "In production"** | Estados da tela de consentimento no Google Cloud. Mudam a validade do refresh token; não dizem nada sobre a maturidade do programa |
| **Atraso da transmissão × `latencyPreference`** | O atraso da transmissão é o minuto do projeto (ou mais, se o site definir), feito com a fila de segmentos. `latencyPreference` é o atraso do próprio YouTube, que se soma |
| **Privacidade `Unlisted` × `Private`** | `Unlisted`: quem tem o link assiste. `Private`: só quem o dono autorizar |

## Veja também

- [ffmpeg, captura e segmentos](05-ffmpeg-captura-e-segmentos.md): o `-c copy -f flv` do envio.
- [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md): as duas implementações no código.
- [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md): quando cada segmento é enviado.
- [Canal do YouTube](../04-operacao/03-canal-do-youtube.md): o passo a passo no Google Cloud e no YouTube.
- [Pontos de atenção](../06-pontos-de-atencao.md): os segredos e o que ainda não foi testado.

📚 [YouTube Live Streaming API: visão geral](https://developers.google.com/youtube/v3/live/getting-started) · [`liveBroadcasts`](https://developers.google.com/youtube/v3/live/docs/liveBroadcasts) · [`liveStreams`](https://developers.google.com/youtube/v3/live/docs/liveStreams) · [Custos de cota da YouTube Data API](https://developers.google.com/youtube/v3/determine_quota_cost) · [OAuth 2.0 no Google](https://developers.google.com/identity/protocols/oauth2) · [OAuth 2.0 para aplicativos de servidor web (refresh token)](https://developers.google.com/identity/protocols/oauth2/web-server) · [RFC 6749 (OAuth 2.0)](https://www.rfc-editor.org/rfc/rfc6749) · [Configurações de codificador para lives do YouTube](https://support.google.com/youtube/answer/2853702) · [mediamtx](https://github.com/bluenviron/mediamtx)

## ✅ Autoavaliação

1. O que foi testado e o que não foi, nesta parte do projeto?
   <details><summary>Resposta</summary>

   Testado: o envio por RTMP com o atraso, de ponta a ponta, contra um servidor RTMP local; e as requisições que o programa monta para o YouTube, em 13 testes unitários com respostas de mentira (24 desde a noite de 2026-12-25, com a pergunta "a transmissão já está no ar?" e o pedido de incorporação; 36 casos em 2026-12-31). Feito à mão em 2026-12-24, fora do programa: o consentimento OAuth, a troca do código pelo refresh token e a leitura do canal pela API. Visto em produção na noite de 2026-12-24: o site entregando o access token (o pedido respondeu <code>200</code>) e o YouTube recusando a criação da transmissão, com as lives do canal ainda bloqueadas. Visto em produção em 2026-12-25, na primeira live de verdade: o programa chamando a API real do YouTube com sucesso (criação, vínculo, entrada no ar, mudança de título, encerramento), e a gravação no canal. Visto em produção na noite de 2026-12-25: o YouTube respondendo <code>live</code> à pergunta "já está no ar?" e aceitando o pedido de incorporação feito nessa hora. Visto em 2026-12-26: duas lives simultâneas num canal. Não testado: uma transmissão privada ou não listada com o pedido de incorporação; o YouTube recusar ou não responder no meio de uma live; a conexão cair durante uma live de verdade. Não relatado nessa live: o placar no título depois do fim de um mapa, o conteúdo da descrição e a qualidade da imagem em 1080p.
   </details>

2. Qual é a diferença entre uma transmissão (`liveBroadcast`) e um fluxo (`liveStream`)? Qual dos dois o programa cria a cada partida?
   <details><summary>Resposta</summary>

   A transmissão é o evento que o público vê (título, privacidade, página). O fluxo é a entrada do vídeo (endereço de ingestão e chave). A cada partida o programa cria uma transmissão nova e a vincula ao fluxo, que é reutilizado: ele só é criado na primeira vez, quando não existe um cujo título seja o identificador público do servidor de jogo.
   </details>

3. Dois contêineres transmitem para o mesmo canal. O que garante que cada um use o seu fluxo?
   <details><summary>Resposta</summary>

   O programa acha o fluxo pelo título, e o título é o identificador público do servidor de jogo, que o site devolve conforme a chave de transmissão de cada contêiner. Chaves de servidores diferentes, fluxos diferentes, sem ninguém configurar nome nenhum. Só com a chave de transmissão do mesmo servidor nos dois é que eles usariam o mesmo fluxo e enviariam vídeo com a mesma chave de stream ao mesmo tempo.
   </details>

4. Quem guarda o refresh token, e o que o programa faz a cada partida para falar com o YouTube?
   <details><summary>Resposta</summary>

   O site, criptografado, junto com o client secret; o programa não guarda nenhum dos dois, nem o access token. A cada início, a cada mudança de título e a cada fim de transmissão, o programa pede ao site um access token (`POST api/broadcast/youtube-token`, com a chave de transmissão). O site manda o refresh token, o client id e o client secret ao servidor de autorização do Google, recebe um access token de cerca de uma hora e o repassa; desde a v0.10.94 ele guarda esse acesso em memória e o entrega de novo enquanto vale, sem perguntar ao Google a cada pedido. É com ele que o programa chama a API.
   </details>

5. Por que a tela de consentimento precisa estar "In production"?
   <details><summary>Resposta</summary>

   Porque, no estado "Testing", o refresh token expira em 7 dias. A transmissão automática pararia uma semana depois de configurada: o Google recusaria a troca, e o site responderia `502` a cada pedido do programa.
   </details>

6. O vídeo sai do disco em MPEG-TS e chega ao YouTube em FLV. Houve recompressão? O atraso que o público vê é exatamente um minuto?
   <details><summary>Resposta</summary>

   Não houve recompressão: o `ffmpeg` do envio usa `-c copy` e só troca a embalagem. E o atraso é de **pelo menos** um minuto: o YouTube soma a latência dele (aqui, `normal`) ao minuto feito pela fila de segmentos.
   </details>
