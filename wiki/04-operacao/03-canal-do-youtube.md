# Canal do YouTube

[← Primeira configuração](02-primeira-configuracao.md) · [Início](../README.md) · Próximo: [Runbook →](04-runbook.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o canal já existe e já pediu a liberação de transmissões ao vivo; falta o lado da API (um projeto no Google Cloud, um cliente OAuth e um *refresh token*), que é o que deixa o programa criar e encerrar as transmissões sozinho, e essa parte **ainda não foi testada** contra o YouTube de verdade.

Referências no repositório: [`README.md`](../../README.md) (seções *What you need* e *Installing → 3. YouTube*), [`src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), [`src/L4D2MatchStream/AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs), [`src/L4D2MatchStream/Settings/YouTubeSettings.cs`](../../src/L4D2MatchStream/Settings/YouTubeSettings.cs) e [`deploy/server.env.example`](../../deploy/server.env.example).

## Onde estamos

| Etapa | Estado em 2026-12-23 |
|---|---|
| Canal criado, como conta de marca sob um Gmail | **Feito** |
| Verificação por telefone do canal | **Feito** (no canal novo; a primeira tentativa caiu no canal pessoal, que era o canal ativo no navegador) |
| Pedido de transmissões ao vivo | **Feito.** A liberação leva até 24 horas |
| Identidade do canal (banner, foto, descrição, links, país, palavras-chave) | **Feito.** Publicado pelo YouTube Studio; o e-mail de contato ficou vazio de propósito, porque seria público |
| Projeto no Google Cloud com a YouTube Data API v3 | **Falta** |
| Tela de consentimento OAuth publicada e cliente OAuth | **Falta** |
| *Refresh token* do canal no `.env` | **Falta** |
| Primeira transmissão real criada pelo programa | **Falta. Não testado** |
| Duas transmissões ao mesmo tempo no mesmo canal | **Não testado** |

⚠️ Tudo o que esta página diz sobre a API (da [Parte 2](#parte-2--a-api-falta-não-testado) em diante) vem de duas fontes: o **código**, que foi lido linha a linha e tem testes unitários das requisições, e a **documentação do Google**. Nenhum comando da Parte 2 foi executado neste projeto. Os nomes dos menus do Google Cloud mudam com frequência; a página descreve o conceito de cada passo e aponta a documentação oficial com 📚.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Canal** | O "perfil" no YouTube onde os vídeos e as transmissões aparecem | Um canal basta para todos os servidores de jogo |
| **Conta de marca** | Um canal com nome próprio, separado do nome da pessoa, que pertence a uma conta Google e pode ter vários administradores | O canal da comunidade, criado sob um Gmail |
| **YouTube Studio** | O painel de administração do canal | Onde se confere a identidade e as transmissões |
| **Transmissão** (`liveBroadcast`) | O evento que o público assiste: título, descrição, privacidade, início e fim | Uma por partida, criada pelo programa, que reescreve o título e a descrição enquanto ela está no ar |
| **Fluxo** (`liveStream`) | O "cano" por onde o vídeo entra no YouTube: um endereço de envio mais uma chave | Um por contêiner, reaproveitado em todas as partidas |
| **Chave de transmissão** | O segredo que identifica um fluxo. Quem tem a chave envia vídeo para o canal | O programa a recebe da API; ninguém a digita |
| **RTMP** | O protocolo com que o vídeo é enviado ao YouTube | O segundo `ffmpeg` envia os segmentos por ele |
| **Google Cloud** | A plataforma do Google onde se liga uma API e se criam credenciais | Só para ter um projeto e um cliente OAuth. Nada roda lá |
| **YouTube Data API v3** | A interface com que programas mexem num canal | Criar, ligar e encerrar transmissões |
| **OAuth 2.0** | O protocolo pelo qual o dono de uma conta autoriza um programa a agir por ele, sem entregar a senha | Como o programa ganha acesso ao canal |
| **Escopo** | O "tamanho" da autorização | `https://www.googleapis.com/auth/youtube`: gerenciar a conta do YouTube |
| ***Access token*** | Um crachá de curta duração que acompanha cada chamada à API | O programa pede um novo no início e no fim de cada transmissão |
| ***Refresh token*** | Um token de longa duração que serve só para pedir *access tokens* novos | O valor que fica no `.env` |

As bases estão em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md); o código, em [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md).

### Transmissão, fluxo e chave

```mermaid
flowchart LR
    subgraph Canal["Canal do YouTube"]
        B1["Transmissão (liveBroadcast)<br/>título, privacidade, início e fim<br/>uma por partida"]
        S1["Fluxo (liveStream)<br/>endereço de envio + chave<br/>um por contêiner, reaproveitado"]
        B1 -- "bind" --- S1
    end
    C["Contêiner servidor-1"] -- "vídeo por RTMP, com a chave" --> S1
    V["Público"] -- "assiste" --> B1
```

> 💡 **Analogia.** O fluxo é a **antena** de uma emissora, e a chave é o código que deixa um caminhão de externa transmitir por ela. A transmissão é o **programa na grade**: tem nome, horário e classificação. Ligar um ao outro (`bind`) é dizer "o que chegar por esta antena vai ao ar neste programa". A analogia deixa de valer num ponto: uma emissora tem um programa no ar por vez, e um canal do YouTube aguenta vários ao mesmo tempo, cada um com a sua antena.

---

## Parte 1 — O canal (feito)

### 1. Criar o canal como conta de marca

O canal foi criado como **conta de marca**, sob uma conta Gmail. Uma conta de marca é um canal que pertence a uma conta Google, mas não se confunde com ela:

- tem **nome e identidade próprios**, os da comunidade, e não os de uma pessoa;
- pode ter **mais de um administrador**, cada um entrando com a sua própria conta Google, sem ninguém compartilhar senha;
- a **propriedade pode ser transferida**, se quem criou sair do projeto.

Para um canal de comunidade, que transmite sozinho e pode mudar de mãos, é a escolha natural. O preço é a armadilha dos passos 4 e 10: a mesma conta Google passa a ter **dois** canais, e é preciso escolher o certo.

📚 [Google: gerenciar a sua conta de marca](https://support.google.com/accounts/answer/7001996)

### 2. O nome do canal

O primeiro nome tentado foi **recusado**. O que ficou de lição:

| Tentativa | Resultado |
|---|---|
| Um nome com a barra vertical, como `Comunidade Exemplo \| L4D2` (fictício) | Recusado |
| Um nome com um domínio, como `exemplo.com.br` (fictício) | Recusado |
| Um nome só com letras, números e espaços, como `Comunidade Exemplo L4D2` (fictício) | Aceito |

A regra prática: sem `|` e sem nada que pareça um endereço de site. O endereço do site vai na descrição e nos links do canal, que existem para isso.

### 3. A identidade do canal

Quem chega a uma transmissão automática não tem um apresentador para explicar o que é aquilo. A identidade do canal faz esse papel. No YouTube Studio, em personalização do canal:

| Item | Para que serve | Cuidado |
|---|---|---|
| **Foto** | O ícone que aparece ao lado de cada transmissão e nos comentários | Legível em tamanho pequeno |
| **Banner** | A faixa no topo da página do canal | O YouTube recorta a imagem de forma diferente no celular, no computador e na TV: deixe o conteúdo importante no centro |
| **Descrição** | O texto de "sobre" | Diga o que é o canal, que as transmissões são automáticas e que chegam com atraso de propósito |
| **Links** | Endereços que aparecem no perfil | O site da comunidade e onde entrar para jogar |

Nenhum dado pessoal de quem administra precisa aparecer ali.

### 4. A verificação por telefone, no canal certo

O YouTube só libera transmissões ao vivo para canais **verificados por telefone**. A armadilha encontrada: a verificação vale para o **canal que está ativo no navegador** naquele momento.

Uma conta Google com conta de marca tem dois canais no seletor de contas: o pessoal e o da marca. Se o navegador estiver no canal pessoal, é ele que você verifica, e o canal da comunidade continua sem a liberação.

**Como fazer certo.** Antes de verificar, clique na foto no canto da página, troque de conta e escolha o **canal da comunidade**. Só então abra a verificação.

**Como conferir.** No YouTube Studio do canal da comunidade, a página de recursos do canal mostra os recursos que dependem da verificação como disponíveis.

📚 [YouTube: verificar a sua conta](https://support.google.com/youtube/answer/171664)

### 5. O pedido de transmissões ao vivo e as 24 horas

Com o canal verificado, falta pedir o recurso: ao abrir a opção de transmitir ao vivo pela primeira vez, o YouTube registra o pedido e avisa que a liberação leva **até 24 horas**. O pedido foi feito.

Enquanto a liberação não sai, nenhuma transmissão pode ser criada, nem pela tela nem pela API. Depois da primeira liberação, não há mais espera.

**Como conferir.** No canal da comunidade, a opção de transmitir ao vivo abre o painel de transmissão em vez do aviso de espera.

📚 [YouTube: começar a transmitir ao vivo](https://support.google.com/youtube/answer/2474026)

---

## Parte 2 — A API (falta; não testado)

O programa não usa a tela do YouTube. Ele precisa de três valores para agir em nome do canal:

| Valor | De onde vem | O que é |
|---|---|---|
| `ClientId` | Do cliente OAuth criado no Google Cloud | A identidade do **programa** |
| `ClientSecret` | Do mesmo cliente | A senha do programa |
| `RefreshToken` | Do consentimento dado pelo dono do canal | A prova de que o **canal** autorizou aquele programa |

```mermaid
flowchart TD
    A["6. Projeto no Google Cloud"] --> B["7. Ativar a YouTube Data API v3"]
    B --> C["8. Tela de consentimento OAuth<br/>publicada (em produção)"]
    C --> D["9. Cliente OAuth<br/>ClientId + ClientSecret"]
    D --> E["10. Consentimento no navegador,<br/>com o canal da comunidade"]
    E --> F["Código de autorização"]
    F --> G["Troca do código<br/>por um refresh token"]
    G --> H["11. Os três valores no .env"]
```

### 6. O projeto no Google Cloud

Um **projeto** é a caixa onde o Google guarda as APIs ligadas, as credenciais e a contagem de uso. Crie um, com qualquer nome, no console do Google Cloud. Nada do programa roda no Google Cloud; o projeto só existe para dar identidade às chamadas.

📚 [Console do Google Cloud](https://console.cloud.google.com/)

### 7. Ativar a YouTube Data API v3

Uma API só responde a um projeto que a **ativou**. Na biblioteca de APIs do projeto, procure **YouTube Data API v3** e ative. As transmissões ao vivo fazem parte dela (os recursos `liveBroadcasts` e `liveStreams`).

A API tem uma **cota diária** por projeto (10.000 unidades, por padrão). O programa faz poucas chamadas por partida (veja [o que o programa faz](#12-o-que-o-programa-faz-com-esses-valores)), e cada uma custa 1 unidade pela tabela oficial; a conta está em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api). Uma falha repetida gasta cota a cada tentativa. O consumo real **não foi medido**.

📚 [YouTube Live Streaming API: visão geral](https://developers.google.com/youtube/v3/live/getting-started) · [Cota da YouTube Data API](https://developers.google.com/youtube/v3/getting-started#quota)

### 8. A tela de consentimento OAuth, publicada

A **tela de consentimento** é a página em que o Google pergunta ao dono da conta: "o aplicativo X quer gerenciar a sua conta do YouTube. Você permite?". Antes de criar um cliente OAuth, o projeto precisa dizer que nome e que e-mail de contato aparecem nela, e para quem ela vale (usuários externos).

O ponto que o README destaca é o **estado de publicação**:

| Estado | O que acontece com o *refresh token* |
|---|---|
| **Em teste** | Expira em **7 dias**. A transmissão funcionaria uma semana e pararia |
| **Em produção** | Não tem esse prazo |

Publique a tela (**Em produção**). Um aplicativo publicado mas não verificado pelo Google mostra, no consentimento, um aviso de "aplicativo não verificado", com a opção de prosseguir. Para um aplicativo de uso próprio, em que quem consente é o dono do projeto, é o comportamento esperado segundo a documentação.

📚 [Google: configurar a tela de consentimento OAuth](https://developers.google.com/workspace/guides/configure-oauth-consent)

### 9. O cliente OAuth

O **cliente OAuth** é a credencial do programa. Ao criá-lo, o Google entrega dois valores:

- o **ID do cliente** (`ClientId`), que não é segredo sozinho;
- o **segredo do cliente** (`ClientSecret`), que é.

O tipo do cliente define para onde o Google pode devolver o usuário depois do consentimento. O tipo de **aplicativo para computador** aceita o endereço de *loopback* (`http://127.0.0.1:<porta>`), que é o que o passo seguinte usa.

### 10. Obter o *refresh token*

É o fluxo padrão do OAuth 2.0, chamado **código de autorização**. Ele acontece **uma vez**, com uma pessoa na frente do navegador.

```mermaid
sequenceDiagram
    actor D as Você (dono do canal)
    participant N as Navegador
    participant G as Google (accounts.google.com)
    participant T as Google (oauth2.googleapis.com/token)
    D->>N: abre o endereço de autorização (client_id, scope, access_type=offline)
    N->>G: pedido de autorização
    G-->>D: login, escolha do canal e tela de consentimento
    D->>G: permite
    G-->>N: redireciona para o endereço de loopback, com um código
    D->>T: POST com o código + client_id + client_secret
    T-->>D: access_token + refresh_token
    Note over D: o refresh_token vai para o .env
```

**Passo A: o endereço de autorização.** Monte este endereço, numa linha só, e abra no navegador:

```text
https://accounts.google.com/o/oauth2/v2/auth?client_id=<client-id>&redirect_uri=http://127.0.0.1:<porta>&response_type=code&scope=https://www.googleapis.com/auth/youtube&access_type=offline&prompt=consent
```

| Parâmetro | Valor | Por quê |
|---|---|---|
| `client_id` | O ID do cliente | Diz qual programa está pedindo |
| `redirect_uri` | `http://127.0.0.1:<porta>` | Para onde o Google devolve o navegador. Qualquer porta livre serve |
| `response_type` | `code` | "Quero um código de autorização" |
| `scope` | `https://www.googleapis.com/auth/youtube` | O escopo que o README pede: gerenciar a conta do YouTube |
| `access_type` | `offline` | "Quero também um *refresh token*". Sem isso, vem só o *access token*, que dura cerca de uma hora |
| `prompt` | `consent` | Força a tela de consentimento, o que garante que o *refresh token* venha |

**Passo B: o consentimento.** Entre com o Gmail dono do canal. O Google pergunta **em nome de qual conta** você autoriza: escolha o **canal da comunidade**, e não o pessoal.

> ⚠️ **Atenção.** É a mesma armadilha da verificação por telefone. O *refresh token* fica preso ao canal escolhido nessa tela. Com o canal errado, tudo "funciona" e as transmissões aparecem no canal pessoal.

**Passo C: o código.** Depois do "permitir", o navegador é mandado para `http://127.0.0.1:<porta>/?code=<codigo>&scope=...`. A página **não abre**, porque nada está escutando nessa porta, e isso é o esperado: o que interessa está na barra de endereço. Copie o valor de `code`. Ele vale por pouco tempo e só uma vez.

**Passo D: a troca.** No seu computador, troque o código pelos tokens. No PowerShell, escreva `curl.exe` (no Windows PowerShell, `curl` sozinho é outro comando):

```powershell
curl.exe -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d code=<codigo> -d grant_type=authorization_code -d redirect_uri=http://127.0.0.1:<porta>
```

A resposta é um JSON neste formato (valores fictícios):

```json
{
  "access_token": "<access-token>",
  "expires_in": 3599,
  "refresh_token": "<refresh-token>",
  "scope": "https://www.googleapis.com/auth/youtube",
  "token_type": "Bearer"
}
```

O valor de `refresh_token` é o que vai para o `.env`.

**Como conferir.** Faça o mesmo pedido que o programa faz no início de cada transmissão (`TokenAsync`, em `YouTubeBroadcastService.cs`):

```powershell
curl.exe -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d refresh_token=<refresh-token> -d grant_type=refresh_token
```

Deve voltar um `access_token` novo. Com ele, repita a primeira chamada de leitura do programa, que lista os fluxos do canal sem mudar nada:

```powershell
curl.exe -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50"
```

Um JSON com `"items"` (vazio, num canal novo) prova três coisas de uma vez: o token vale, a API está ativada no projeto e o canal responde.

> ⚠️ **Atenção.** O *refresh token* com esse escopo equivale à senha do canal para tudo o que a API permite: criar, alterar e apagar vídeos e transmissões. Trate-o como senha. Ele mora só no `.env` da máquina (permissão `600`, fora do git: o `.gitignore` do repositório já ignora `deploy/*.env`). Não cole o valor em conversas, capturas de tela ou documentos.

**Quando um *refresh token* deixa de valer**, segundo a documentação do Google: a tela de consentimento está em teste (7 dias); o dono do canal revogou o acesso nas configurações da conta; o token ficou seis meses sem uso. Em qualquer desses casos, o conserto é repetir este passo 10.

📚 [Google: OAuth 2.0 para aplicativos de computador](https://developers.google.com/identity/protocols/oauth2/native-app) · [Google: validade dos refresh tokens](https://developers.google.com/identity/protocols/oauth2#expiration)

### 11. Onde cada valor vai no `.env`

No `servidor-1.env` da máquina ([Primeira configuração](02-primeira-configuracao.md)):

```ini
Stream__Broadcast__Kind=YouTube
Stream__Broadcast__Delay=00:01:00
Stream__Broadcast__Title={campaign} {score} | {server}
Stream__Broadcast__YouTube__ClientId=<client-id>
Stream__Broadcast__YouTube__ClientSecret=<client-secret>
Stream__Broadcast__YouTube__RefreshToken=<refresh-token>
Stream__Broadcast__YouTube__StreamTitle=servidor-1
Stream__Broadcast__YouTube__Privacy=Public
```

| Variável | Valor | Observação |
|---|---|---|
| `Stream__Broadcast__Kind` | `YouTube` | Com `Rtmp`, os campos `YouTube__*` são ignorados |
| `...YouTube__ClientId` | O ID do cliente OAuth (passo 9) | O mesmo em todos os contêineres |
| `...YouTube__ClientSecret` | O segredo do cliente (passo 9) | O mesmo em todos os contêineres |
| `...YouTube__RefreshToken` | O *refresh token* (passo 10) | O mesmo em todos os contêineres que usam o mesmo canal |
| `...YouTube__StreamTitle` | Um nome por contêiner | **Diferente** em cada contêiner (veja abaixo) |
| `...YouTube__Privacy` | `Public`, `Unlisted` ou `Private` | Veja [Privacidade](#14-privacidade) |

Depois de editar, aplique com `docker compose up -d servidor-1` (o `restart` não relê o `.env`).

### 12. O que o programa faz com esses valores

Tudo abaixo está em [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), e os endereços, em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs).

```mermaid
sequenceDiagram
    participant P as Programa (contêiner)
    participant T as oauth2.googleapis.com/token
    participant Y as YouTube Data API v3
    participant I as Endereço de envio (RTMP)
    Note over P: a partida começou e o jogo conectou
    P->>T: POST refresh_token + client_id + client_secret
    T-->>P: access_token
    P->>Y: GET liveStreams (os fluxos do canal)
    Y-->>P: lista de fluxos
    alt nenhum fluxo tem o título StreamTitle
        P->>Y: POST liveStreams (título = StreamTitle, rtmp, reutilizável)
        Y-->>P: fluxo novo, com endereço e chave
    end
    P->>Y: POST liveBroadcasts (título, descrição, privacidade, início e fim automáticos)
    Y-->>P: identificador da transmissão
    P->>Y: POST liveBroadcasts/bind (transmissão + fluxo)
    Note over P: a captura começa. Cada segmento espera o atraso
    P->>I: vídeo, a partir de um minuto depois
    loop quando o título ou a descrição mudam (no máximo a cada 30 s)
        P->>T: POST refresh_token (um access_token novo)
        P->>Y: PUT liveBroadcasts (título e descrição novos)
    end
    Note over P: a partida acabou e a fila esvaziou
    P->>T: POST refresh_token (um access_token novo)
    P->>Y: POST liveBroadcasts/transition (complete)
```

O que o código pede em cada criação:

| Recurso | Campo | Valor | Efeito |
|---|---|---|---|
| Fluxo | `cdn.ingestionType` | `rtmp` | O vídeo entra por RTMP |
| Fluxo | `cdn.frameRate` e `cdn.resolution` | `variable` | O YouTube aceita a resolução e a taxa de quadros que chegarem |
| Fluxo | `contentDetails.isReusable` | `true` | A mesma chave serve para todas as partidas |
| Transmissão | `snippet.title` | O título montado com o molde de `Title` (`{campaign}`, `{score}`, `{server}`, `{date}`), com no máximo 100 caracteres e sem `<` nem `>` | O que o público lê |
| Transmissão | `snippet.description` | O texto com o servidor, o endereço dele no site e as partidas da noite, com no máximo 5000 caracteres | O que aparece embaixo do vídeo |
| Transmissão | `snippet.scheduledStartTime` | A hora atual | A transmissão é "agendada para agora" |
| Transmissão | `status.privacyStatus` | `public`, `unlisted` ou `private` | Vem de `Privacy` |
| Transmissão | `status.selfDeclaredMadeForKids` | `false` | Não é conteúdo feito para crianças |
| Transmissão | `contentDetails.enableAutoStart` | `true` | Entra no ar quando o vídeo começa a chegar |
| Transmissão | `contentDetails.enableAutoStop` | `true` | Sai do ar quando o vídeo para de chegar |
| Transmissão | `contentDetails.enableDvr` | `true` | O público pode voltar no tempo durante a transmissão |
| Transmissão | `contentDetails.latencyPreference` | `normal` | A latência normal do YouTube |

O título e a descrição **não ficam como foram criados**. Enquanto a transmissão está no ar, o programa lê as partidas do servidor no site e reescreve os dois (um `PUT liveBroadcasts` com `snippet.title`, `snippet.description` e o mesmo `snippet.scheduledStartTime` da criação):

| Momento | Título (com o molde padrão) | Descrição |
|---|---|---|
| A transmissão é criada | `Dark Carnival \| Servidor 1` (ainda sem placar) | O nome do servidor e o endereço dele no site |
| O site publica o resultado de um mapa, e o atraso passa | `Dark Carnival 812 x 640 \| Servidor 1` | Ganha o bloco da partida: campanha, placar, os times, o MVP e o endereço da partida no site |
| Outras partidas na mesma noite | O placar da partida que está no ar | As mais recentes com detalhes; as mais antigas viram uma linha cada, para caber nos 5000 caracteres |

Os valores da tabela são exemplos. A mudança espera o mesmo atraso do vídeo, para o título não contar o resultado antes de o público vê-lo. As regras completas (de onde vem o placar, quem é o MVP, o que acontece quando não cabe) estão em [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).

> ⚠️ **Atenção.** A mudança de título e descrição foi vista funcionar em 2026-12-24 contra um site de mentira e um servidor RTMP local (onde "mudar o título" só aparece no log). **Contra a API real do YouTube ela nunca rodou.**

Três consequências desse desenho:

- **A transmissão é criada cerca de um minuto antes de ter vídeo.** O programa cria a transmissão, começa a capturar e só envia o primeiro segmento quando ele completa o atraso. É o `enableAutoStart` que faz a transmissão entrar no ar sozinha quando o vídeo chega.
- **O atraso de um minuto é o piso.** A latência do próprio YouTube soma por cima dele.
- **O endereço de envio leva a chave.** O programa monta `endereço + "/" + chave` (prefere o endereço seguro, `rtmpsIngestionAddress`) e entrega ao `ffmpeg`. A chave nunca é escrita no log pelo programa.

### 13. Uma chave de transmissão por contêiner (`StreamTitle`)

O programa não guarda chave nenhuma. A cada partida ele pergunta à API pelos fluxos do canal e procura um cujo **título** seja igual ao `StreamTitle`. Achou, usa. Não achou, cria um com esse título, e nas próximas partidas ele já existe.

```mermaid
flowchart TD
    A["Partida começou"] --> B["GET liveStreams?mine=true<br/>(até 50 fluxos)"]
    B --> C{"Existe um fluxo com<br/>título = StreamTitle?"}
    C -- "sim" --> D["Usa o endereço e a chave dele"]
    C -- "não" --> E["POST liveStreams<br/>com esse título"]
    E --> D
```

Por isso cada contêiner precisa do **seu** `StreamTitle`:

| Configuração | Resultado |
|---|---|
| `servidor-1` usa `StreamTitle=servidor-1` e `servidor-2` usa `StreamTitle=servidor-2` | Dois fluxos, duas chaves. Cada partida vai para a sua transmissão |
| Os dois usam o mesmo `StreamTitle` | Os dois enviariam vídeo com a **mesma chave**, para o mesmo fluxo |

Os limites que o README registra: um canal aceita várias transmissões ao mesmo tempo, **10 no máximo**, e 3 por chave. Na prática isso nunca foi exercitado: duas transmissões simultâneas num canal estão **não testadas**.

Um detalhe do código: a busca lê só a primeira página da lista, de até 50 fluxos. Um canal usado só por este programa tem um fluxo por contêiner e fica muito longe disso.

### 14. Privacidade

| `Privacy` | Quem vê | Quando usar |
|---|---|---|
| `Public` | Qualquer pessoa; aparece no canal e na busca | A operação normal |
| `Unlisted` | Só quem tem o link | Mostrar a alguém antes de abrir ao público |
| `Private` | Só o dono do canal | O primeiro teste real |

O padrão do código é `Public`. Como a API real ainda não foi testada, o caminho prudente é a primeira transmissão sair com `Private`.

### 15. Roteiro do primeiro teste real (sugerido, ainda não executado)

1. Espere a liberação das transmissões ao vivo (passo 5).
2. Faça os passos 6 a 11, com `Stream__Broadcast__YouTube__Privacy=Private`.
3. Aplique com `docker compose up -d servidor-1` e acompanhe `docker compose logs -f servidor-1`.
4. Numa partida com jogadores suficientes, as linhas esperadas são, em ordem: `The game was started to join ...`, `A match started on ...`, `The broadcast "..." started. It reaches the viewers 00:01:00 late.` (quando o jogo termina de carregar o mapa), `The capture was started.` e, cerca de um minuto depois, `The stream was opened.`
5. No YouTube Studio, a transmissão aparece assim que é criada e entra no ar quando o vídeo chega.
6. Quando o site publicar o resultado do primeiro mapa, espere a linha `The title of the broadcast became "..."` (depois do atraso) e confira no YouTube Studio se o título e a descrição mudaram mesmo. Uma linha `The title and the description of the broadcast could not be changed: ...` diz que a API recusou: anote a mensagem.
7. No fim da partida: `The match ended. ...` e, quando a fila esvazia, `The broadcast ended.`
8. Confira o canal: a transmissão está no canal **da comunidade**, com o título e a descrição certos e privada.
9. Só então troque para `Public`.

Anote o resultado em [O que foi testado](../05-testes/01-o-que-foi-testado.md): esta página deixa de dizer "não testado" quando esse roteiro passar.

## E se...?

Como a API real não foi exercitada, as linhas abaixo combinam o que o **código** faz diante de um erro com os erros que a **documentação do Google** descreve. Nenhuma foi observada neste projeto.

O que é certo, pelo código: qualquer resposta de erro do Google vira uma exceção com o texto `YouTube answered <código>: <corpo>`, e o laço principal a registra como `The broadcast step failed and will be tried again.` Enquanto a partida durar e o jogo estiver conectado, o programa tenta criar a transmissão de novo a cada 15 segundos (`CheckInterval`).

| Sintoma no log | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| `YouTube answered 400` com `invalid_grant` | O *refresh token* não vale mais (tela de consentimento em teste, acesso revogado, seis meses sem uso) | O `curl.exe` de conferência do passo 10 dá o mesmo erro | Publicar a tela de consentimento e refazer o passo 10 |
| `YouTube answered 401` com `invalid_client` | `ClientId` ou `ClientSecret` errados | Comparar com o cliente OAuth no Google Cloud | Corrigir o `.env` e rodar `up -d servidor-1` |
| `YouTube answered 403` dizendo que a API não foi usada ou está desativada no projeto | A YouTube Data API v3 não foi ativada | A biblioteca de APIs do projeto | Passo 7 |
| `YouTube answered 403` com `liveStreamingNotEnabled` | O canal autorizado não tem transmissões ao vivo liberadas: ainda dentro das 24 horas, ou o consentimento foi dado com o canal errado | Abrir a opção de transmitir ao vivo no canal da comunidade | Esperar a liberação; refazer o passo 10 com o canal certo |
| `YouTube answered 403` com `quotaExceeded` | A cota diária do projeto acabou | O painel de cotas da API no Google Cloud | Esperar a virada da cota e descobrir o que estava repetindo chamadas |
| As transmissões aparecem no canal pessoal | O consentimento foi dado com o canal errado | O YouTube Studio do canal pessoal | Refazer o passo 10, escolhendo o canal da comunidade |
| `The title and the description of the broadcast could not be changed: ...` | A chamada que muda o título e a descrição falhou, ou demorou demais | A linha traz a resposta do Google | Nada urgente: a transmissão continua com o título anterior, e o programa tenta de novo na próxima leitura (no mínimo 30 s depois). Se repetir sempre, anotar a mensagem: esta chamada nunca rodou contra a API real |
| `The broadcast could not be ended: ...` no fim da partida | A chamada de encerramento falhou | A linha traz a resposta do Google | Nada urgente: o `enableAutoStop` encerra a transmissão quando o vídeo para. Conferir no YouTube Studio |

## ✅ Autoavaliação

1. O que já está pronto no YouTube e o que falta?
   <details><summary>Resposta</summary>Pronto: o canal (conta de marca sob um Gmail), a verificação por telefone e o pedido de transmissões ao vivo, que leva até 24 horas. Falta, e não foi testado: o projeto no Google Cloud com a YouTube Data API v3, a tela de consentimento publicada, o cliente OAuth, o <em>refresh token</em> no <code>.env</code> e a primeira transmissão real.</details>

2. Por que a tela de consentimento OAuth precisa estar "em produção"?
   <details><summary>Resposta</summary>Porque em modo de teste o <em>refresh token</em> expira em 7 dias. O programa funcionaria uma semana e depois toda transmissão falharia com <code>invalid_grant</code>, até alguém refazer o consentimento.</details>

3. Qual é a diferença entre o *access token* e o *refresh token*, e qual dos dois fica no `.env`?
   <details><summary>Resposta</summary>O <em>access token</em> é o crachá de curta duração que acompanha cada chamada à API. O <em>refresh token</em> dura muito mais e serve só para pedir <em>access tokens</em> novos. No <code>.env</code> fica o <em>refresh token</em>; o programa pede um <em>access token</em> novo no início e no fim de cada transmissão.</details>

4. Dois contêineres usam o mesmo canal. O que precisa ser diferente entre os dois `.env`, e o que pode ser igual?
   <details><summary>Resposta</summary>Diferente: o <code>StreamTitle</code> (e, claro, o <code>ServerPublicId</code>). Com o mesmo <code>StreamTitle</code>, os dois achariam o mesmo fluxo e enviariam vídeo com a mesma chave. Iguais: <code>ClientId</code>, <code>ClientSecret</code> e <code>RefreshToken</code>, que são do programa e do canal.</details>

5. Em que momento a mesma armadilha do "canal ativo" aparece duas vezes?
   <details><summary>Resposta</summary>Na verificação por telefone (vale para o canal ativo no navegador) e no consentimento OAuth (o <em>refresh token</em> fica preso ao canal escolhido na tela). Nas duas, uma conta Google com conta de marca tem dois canais, e é preciso escolher o da comunidade.</details>

6. O programa cria a transmissão e só envia vídeo um minuto depois. Como a transmissão entra no ar?
   <details><summary>Resposta</summary>Pelo <code>enableAutoStart</code>: a transmissão é criada "agendada para agora" e ligada ao fluxo, e o YouTube a põe no ar quando o vídeo começa a chegar. O <code>enableAutoStop</code> faz o inverso no fim, e o programa ainda pede o encerramento explicitamente.</details>

7. Por que a primeira transmissão real deveria ser `Private`?
   <details><summary>Resposta</summary>Porque a API real nunca foi exercitada por este programa. Com <code>Private</code>, um título errado, uma imagem ruim ou uma transmissão criada no canal errado não chegam ao público.</details>
