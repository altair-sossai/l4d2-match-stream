# Canal do YouTube

[← Primeira configuração](02-primeira-configuracao.md) · [Início](../README.md) · Próximo: [Runbook →](04-runbook.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** o canal existe e já pediu a liberação de transmissões ao vivo, e o lado da API (um projeto no Google Cloud, um cliente OAuth e um *refresh token* do canal) foi configurado de verdade em 2026-12-24, sem custo; o que **ainda não aconteceu** é o programa criar uma transmissão no YouTube com esses valores.

Referências no repositório: [`README.pt.md`](../../README.pt.md) (seções *Do que você precisa* e *Instalação → 3. YouTube*, com cada campo e cada valor), [`PRIVACY.pt.md`](../../PRIVACY.pt.md) (a política de privacidade que a tela de consentimento aponta), [`src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), [`src/L4D2MatchStream/AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs), [`src/L4D2MatchStream/Settings/YouTubeSettings.cs`](../../src/L4D2MatchStream/Settings/YouTubeSettings.cs) e [`deploy/server.env.example`](../../deploy/server.env.example).

## Onde estamos

| Etapa | Estado em 2026-12-24 |
|---|---|
| Canal criado, como conta de marca sob um Gmail | **Feito** |
| Verificação por telefone do canal | **Feito** (no canal novo; a primeira tentativa caiu no canal pessoal, que era o canal ativo no navegador) |
| Pedido de transmissões ao vivo | **Feito.** A liberação leva até 24 horas; estava prevista para cerca das 22:00 de 2026-12-24 |
| Identidade do canal (banner, foto, descrição, links, país, palavras-chave) | **Feito.** Publicado pelo YouTube Studio; o e-mail de contato ficou vazio de propósito, porque seria público |
| Projeto no Google Cloud com a YouTube Data API v3 | **Feito** em 2026-12-24. Sem organização e **sem conta de faturamento** |
| Tela de consentimento OAuth publicada e cliente OAuth | **Feito** em 2026-12-24. App **Em produção**, não verificado (o esperado); cliente do tipo "App para computador" |
| *Refresh token* do canal no `.env` | **Feito** em 2026-12-24, na segunda tentativa: a primeira autorização saiu do canal pessoal. Os três valores estão no `.env` do contêiner, com permissão `600` |
| Política de privacidade no endereço público | **Pendente.** O link aponta para o `PRIVACY.md` da branch `main`, e o arquivo só chega lá no merge |
| Primeira transmissão real criada pelo programa | **Falta. Não testado.** O contêiner continua em modo de espera (`Kind=Rtmp`, `MinimumPlayers=99`) |
| Duas transmissões ao mesmo tempo no mesmo canal | **Não testado** |

⚠️ O que esta página diz tem agora duas origens, e vale saber qual é qual. Os passos 6 a 11 da [Parte 2](#parte-2--a-api-feito-em-2026-12-24) foram **executados** em 2026-12-24: o que está escrito ali é o que aconteceu. Do passo 12 em diante (o que o **programa** faz com os três valores) a fonte continua sendo o **código**, lido linha a linha e com testes unitários das requisições, e a **documentação do Google**: o programa ainda não fez nenhuma chamada ao YouTube. Os nomes dos menus do Google mudam com frequência; a página descreve o conceito de cada passo e aponta a documentação oficial com 📚.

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

Com o canal verificado, falta pedir o recurso: ao abrir a opção de transmitir ao vivo pela primeira vez, o YouTube registra o pedido e avisa que a liberação leva **até 24 horas**. O pedido foi feito, e a liberação estava prevista para cerca das 22:00 de 2026-12-24.

Enquanto a liberação não sai, nenhuma transmissão pode ser criada, nem pela tela nem pela API. Depois da primeira liberação, não há mais espera.

**Como conferir.** No canal da comunidade, a opção de transmitir ao vivo abre o painel de transmissão em vez do aviso de espera.

📚 [YouTube: começar a transmitir ao vivo](https://support.google.com/youtube/answer/2474026)

---

## Parte 2 — A API (feito em 2026-12-24)

O programa não usa a tela do YouTube. Ele precisa de três valores para agir em nome do canal:

| Valor | De onde vem | O que é |
|---|---|---|
| `ClientId` | Do cliente OAuth criado no Google Cloud | A identidade do **programa** |
| `ClientSecret` | Do mesmo cliente | A senha do programa |
| `RefreshToken` | Do consentimento dado pelo dono do canal | A prova de que o **canal** autorizou aquele programa |

Os três são criados **uma vez** e servem a todos os contêineres que transmitem para o canal.

```mermaid
flowchart TD
    A["6. Projeto no Google Cloud<br/>sem organização, sem faturamento"] --> B["7. Ativar a YouTube Data API v3"]
    B --> C["8. Google Auth Platform:<br/>começar, branding, escopo"]
    C --> C2["8. Publicar o app<br/>(Em produção)"]
    C2 --> D["9. Cliente OAuth (App para computador)<br/>ClientId + ClientSecret, no JSON"]
    D --> E["10. Consentimento no navegador,<br/>escolhendo o canal da comunidade"]
    E --> F["Código de autorização"]
    F --> G["Troca do código<br/>por um refresh token"]
    G --> G2["Conferir pela API<br/>que o canal é o certo"]
    G2 --> H["11. Os três valores no .env"]
```

Esta parte segue a mesma ordem da seção **3. YouTube** do [`README.pt.md`](../../README.pt.md), que traz cada campo e cada valor numa tabela. Aqui a ênfase é o **porquê** de cada passo e o que aconteceu de verdade. Os nomes das telas são os do console em português, em 2026-12-24; o Google os muda com frequência.

### Quanto custa

**Nada.** É uma dúvida razoável, porque "Google Cloud" lembra fatura:

| Pergunta | Resposta |
|---|---|
| O projeto pode gerar cobrança? | Não. O projeto **não tem conta de faturamento** vinculada (o campo ficou em "nenhuma" de propósito). Sem conta de faturamento não há o que cobrar |
| A YouTube Data API v3 é paga? | Não tem plano pago. Cada projeto ganha uma **cota** grátis de 10.000 unidades por dia |
| E se a cota acabar? | A API recusa as requisições até a virada do dia (meia-noite do fuso do Pacífico), e nada é cobrado. Mais cota não se compra: pede-se por um formulário, com uma auditoria do Google |
| As telas de OAuth custam? | Não |

Cada requisição do programa custa 1 unidade; a conta de uma partida está em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api).

### 6. O projeto no Google Cloud

Um **projeto** é a caixa onde o Google guarda as APIs ligadas, as credenciais e a contagem de uso. Nada do programa roda no Google Cloud; o projeto só existe para dar identidade às chamadas.

Foi criado no [console do Google Cloud](https://console.cloud.google.com/), com a conta Google dona do canal:

| Campo | Valor usado | Por quê |
|---|---|---|
| Nome do projeto | `l4d2-match-stream` | Qualquer nome serve. O **ID** do projeto fica fixo na criação |
| Organização | Nenhuma | Uma conta Google comum não tem organização |
| Conta de faturamento | **Nenhuma** | É o que garante o "não custa nada" acima |

**Como conferir.** O seletor de projetos do console mostra o projeto, e a página de faturamento diz que ele não tem conta vinculada.

### 7. Ativar a YouTube Data API v3

Uma API só responde a um projeto que a **ativou**. Em **APIs e serviços > Biblioteca**, procure **YouTube Data API v3** e clique em **Ativar**. As transmissões ao vivo fazem parte dela (os recursos `liveBroadcasts` e `liveStreams`). Foi ativada.

A **cota diária** é do projeto (10.000 unidades, por padrão). O programa faz poucas chamadas por partida (veja [o que o programa faz](#12-o-que-o-programa-faz-com-esses-valores)), e cada uma custa 1 unidade pela tabela oficial. Uma falha repetida gasta cota a cada tentativa. O consumo real **não foi medido**: o programa ainda não fez nenhuma chamada.

📚 [YouTube Live Streaming API: visão geral](https://developers.google.com/youtube/v3/live/getting-started) · [Cota da YouTube Data API](https://developers.google.com/youtube/v3/getting-started#quota)

### 8. A tela de consentimento, no Google Auth Platform

A **tela de consentimento** é a página em que o Google pergunta ao dono da conta: "o aplicativo X quer gerenciar a sua conta do YouTube. Você permite?". Antes de criar um cliente OAuth, o projeto precisa dizer **quem é o aplicativo** (nome, contato, links), **o que ele pede** (o escopo) e **para quem ele vale** (o público). No console de hoje isso tudo mora em **Google Auth Platform**, em quatro lugares:

| Lugar no console | O que se decide ali |
|---|---|
| **Vamos começar** (só na primeira vez) | Nome do app, e-mails, público externo |
| **Branding** | Logotipo, página inicial, política de privacidade, domínios |
| **Acesso a dados** | O escopo |
| **Público-alvo** | Testando ou Em produção |

**8.1 Vamos começar.**

| Campo | Valor usado | Por quê |
|---|---|---|
| Nome do app | O nome do projeto | É o que a tela de consentimento mostra |
| E-mail para suporte do usuário | `<seu-e-mail>` | Aparece para quem consente |
| Público | **Externo** | "Interno" só existe para contas de Google Workspace |
| Dados de contato | `<seu-e-mail>` | Para onde o Google escreve sobre o projeto |
| Política de dados do usuário dos serviços de API do Google | Aceita | É um aceite pessoal: quem marcou a caixa foi o próprio dono da conta |

**8.2 Branding.**

| Campo | Valor usado | Observação |
|---|---|---|
| Logotipo do app | Uma imagem quadrada de 120 x 120, feita a partir da foto do canal | Opcional para o Google; veja o achado abaixo |
| Página inicial do aplicativo | O site da comunidade (algo como `https://example.com`) | Uma página pública |
| Link da Política de Privacidade | O [`PRIVACY.md`](../../PRIVACY.md) deste repositório, pelo endereço público dele na branch `main` (`https://github.com/<owner>/l4d2-match-stream/blob/main/PRIVACY.md`) | Diz o que o programa faz com o acesso. Em português: [`PRIVACY.pt.md`](../../PRIVACY.pt.md) |
| Link dos Termos de Serviço | Vazio | Opcional |
| Domínios autorizados | O domínio do site e `github.com` | Um para cada link acima |

> ⚠️ **Pendência.** O link da política de privacidade aponta para a branch `main`, e o arquivo `PRIVACY.md` ainda está só na branch de trabalho. **Até o merge na `main`, esse endereço não abre.** O console aceitou o link mesmo assim; quem clicar nele na tela de consentimento, antes do merge, cai numa página de "não encontrado".

> ⚠️ **Achado: o botão "Publicar app" desligado.** No passo 8.4, o botão **Publicar app** ficou **desligado**, com a mensagem "Para publicar o app, conclua a configuração na página de branding". Naquele momento só a página inicial e o domínio dela estavam salvos. O botão ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos **juntos**.
>
> O que foi observado é só essa sequência. **Não dá para dizer qual desses campos, sozinho, destrava o botão**: os três entraram de uma vez. É uma reclamação conhecida em fóruns, sem resposta oficial do Google. Na prática: se o botão estiver desligado, preencha o Branding inteiro antes de procurar outro motivo.

**8.3 Acesso a dados.** O **escopo** é o tamanho da autorização que o programa pede. Em **Adicionar ou remover escopos**, o escopo `https://www.googleapis.com/auth/youtube` foi colado à mão na caixa do fim da lista, adicionado à tabela e salvo. É o escopo "Gerenciar sua conta do YouTube", que o Google classifica como **confidencial**.

Por que colar à mão, e por que esse escopo: a lista do console não o oferece de pronto, e é ele que cobre criar, ligar, alterar e encerrar transmissões. Um escopo menor (só leitura, por exemplo) não deixaria o programa criar nada.

**8.4 Público-alvo: publicar.** O ponto que decide se a transmissão automática dura mais de uma semana é o **estado de publicação**:

| Estado | O que acontece com o *refresh token* |
|---|---|
| **Testando** | A autorização expira **7 dias** depois de dada, e o *refresh token* junto. A transmissão funcionaria uma semana e pararia |
| **Em produção** | Não tem esse prazo |

O app foi publicado: o status ficou **Em produção**.

Daí em diante o console passa a mostrar **"Seu aplicativo precisa ser verificado"**. É o esperado, e não é um erro:

| O que o console diz | Por quê | O que isso muda aqui |
|---|---|---|
| O app precisa ser verificado | Ele pede um escopo confidencial e tem logotipo | Nada. A verificação é para apps que **outras pessoas** vão usar. Quem consente aqui é o dono do projeto, para o próprio canal |
| (na hora do consentimento) "O Google não verificou este app" | O app está publicado, mas não verificado | A tela aparece **uma vez**, no passo 10: clica-se em **Avançado** e segue-se em frente |
| Limite de usuários | Um app não verificado serve até **100** contas | O programa usa uma: o canal |

"Em produção" é só o nome do estado da tela de consentimento. Não quer dizer que o programa está pronto para produção.

📚 [Google: configurar a tela de consentimento OAuth](https://developers.google.com/workspace/guides/configure-oauth-consent)

### 9. O cliente OAuth

O **cliente OAuth** é a credencial do programa. Em **Clientes > Criar cliente**:

| Campo | Valor usado | Por quê |
|---|---|---|
| Tipo de aplicativo | **App para computador** | É o tipo que aceita o endereço de *loopback* (`http://127.0.0.1:<porta>`) do passo 10. O programa não tem página na internet para onde o Google pudesse devolver o navegador |
| Nome | O nome do projeto | Só o console mostra |

Ao criar, o Google entrega dois valores:

- o **ID do cliente** (`ClientId`), que não é segredo sozinho;
- o **segredo do cliente** (`ClientSecret`), que é.

> ⚠️ **Atenção: baixe o JSON na hora.** O Google mostra o segredo do cliente **só no momento da criação**. O botão **Fazer o download do JSON** entrega um arquivo com `client_id` e `client_secret`. Quem perde esse momento precisa criar outro segredo. O cliente foi criado e o JSON foi baixado pelo próprio dono do canal, e o arquivo fica **fora de qualquer repositório**.

### 10. Obter o *refresh token*

É o fluxo padrão do OAuth 2.0, chamado **código de autorização**. Ele acontece **uma vez**, com uma pessoa na frente do navegador.

```mermaid
sequenceDiagram
    actor D as Você (dono do canal)
    participant N as Navegador
    participant G as Google (accounts.google.com)
    participant T as Google (oauth2.googleapis.com/token)
    participant Y as YouTube Data API v3
    D->>N: abre o endereço de autorização (client_id, scope, access_type=offline, prompt)
    N->>G: pedido de autorização
    G-->>D: escolha da conta: a pessoal OU o canal
    D->>G: escolhe o canal da comunidade
    G-->>D: "O Google não verificou este app" (uma vez)
    D->>G: Avançado, acessar o app, permitir
    G-->>N: redireciona para o endereço de loopback, com um código
    D->>T: POST com o código + client_id + client_secret
    T-->>D: access_token + refresh_token
    D->>Y: GET channels (mine=true), com o access_token
    Y-->>D: o título do canal autorizado
    Note over D: é o canal da comunidade? Então o refresh_token vai para o .env
```

**Passo A: o endereço de autorização.** Monte este endereço, numa linha só, e abra no navegador:

```text
https://accounts.google.com/o/oauth2/v2/auth?client_id=<client-id>&redirect_uri=http://127.0.0.1:<porta>&response_type=code&scope=https://www.googleapis.com/auth/youtube&access_type=offline&prompt=select_account%20consent
```

| Parâmetro | Valor | Por quê |
|---|---|---|
| `client_id` | O ID do cliente | Diz qual programa está pedindo |
| `redirect_uri` | `http://127.0.0.1:<porta>` | Para onde o Google devolve o navegador. Qualquer porta livre serve (o README usa `53682`) |
| `response_type` | `code` | "Quero um código de autorização" |
| `scope` | `https://www.googleapis.com/auth/youtube` | O mesmo escopo do passo 8.3 |
| `access_type` | `offline` | "Quero também um *refresh token*". Sem isso, vem só o *access token*, que dura cerca de uma hora |
| `prompt` | `select_account consent` (o espaço vira `%20`) | Duas ordens. `select_account`: **mostre sempre a escolha de conta**, em vez de usar a que já está ativa no navegador. `consent`: mostre sempre a tela de consentimento, o que garante que o *refresh token* venha |

**Passo B: a escolha da conta.** Entre com a conta Google dona do canal. Como o canal é uma **conta de marca**, o Google lista **dois** itens: a conta pessoal e o canal. Escolha o **canal da comunidade**.

> ⚠️ **Lição de 2026-12-24: o primeiro refresh token saiu do canal errado.** Na primeira autorização, o item escolhido foi a **conta pessoal**. Tudo "funcionou": veio um código, a troca deu um *refresh token* válido. Só que ele era do **canal pessoal**: com ele, o programa criaria as transmissões lá.
>
> O erro foi notado **lendo o canal pela API** (o passo E, abaixo): o título devolvido não era o da comunidade. A autorização foi refeita, desta vez escolhendo o canal.
>
> É por isso que o endereço leva `prompt=select_account` e que o passo E existe. Sem a conferência, o erro só apareceria na primeira transmissão, no canal errado. O acesso dado por engano à conta pessoal pode ser removido em [Apps e serviços de terceiros](https://myaccount.google.com/connections), na conta Google.

É a mesma armadilha da verificação por telefone (passo 4): uma conta Google com conta de marca tem dois canais, e o Google não escolhe por você.

Em seguida vem a tela **"O Google não verificou este app"** (passo 8.4): clique em **Avançado**, depois em acessar o app, e permita o acesso.

**Passo C: o código.** Depois do "permitir", o navegador é mandado para `http://127.0.0.1:<porta>/?code=<codigo>&scope=...`. Se nada estiver escutando nessa porta, a página **não abre**, e isso é o esperado: o que interessa está na barra de endereço. Copie o valor de `code`. Ele vale por alguns minutos e só uma vez.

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

O valor de `refresh_token` é o que vai para o `.env`. O `access_token` vale por uma hora e serve para o passo E.

**Passo E: conferir o canal.** Antes de guardar o token, pergunte à API **de quem ele é**:

```powershell
curl.exe -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true"
```

A resposta traz o **título do canal** autorizado. Se não for o da comunidade, volte ao passo A.

**Como foi feito neste projeto.** Os passos A a E não foram digitados à mão, um a um. Foram feitos com um pequeno ajudante pessoal em PowerShell, que **escuta na porta de *loopback*** (por isso, com ele, a página do passo C abre em vez de dar erro) e grava os três valores **direto no `.env` da máquina, por SSH, sem mostrá-los na tela**. Esse ajudante **não está no repositório**. Os comandos `curl` acima, que são os do README, fazem a mesma coisa, com a diferença de que os valores passam pelo seu terminal.

**Outra conferência possível.** O pedido que o programa faz no início de cada transmissão (`TokenAsync`, em `YouTubeBroadcastService.cs`) é a troca do *refresh token* por um *access token* novo:

```powershell
curl.exe -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d refresh_token=<refresh-token> -d grant_type=refresh_token
```

E a primeira chamada de leitura do programa lista os fluxos do canal, sem mudar nada:

```powershell
curl.exe -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50"
```

Um JSON com `"items"` (vazio, num canal novo) diz que o token vale, que a API está ativada no projeto e que o canal responde. Estas duas chamadas **não foram registradas** como executadas em 2026-12-24; ficam como roteiro.

> ⚠️ **Atenção.** O *refresh token* com esse escopo equivale à senha do canal para tudo o que a API permite: criar, alterar e apagar vídeos e transmissões. Trate-o como senha. Ele mora só no `.env` da máquina (permissão `600`, fora do git: o `.gitignore` do repositório já ignora `deploy/*.env`). Não cole o valor em conversas, capturas de tela ou documentos.

**Quando um *refresh token* deixa de valer**, segundo a documentação do Google: a tela de consentimento está em teste (7 dias); o dono do canal removeu o acesso nas configurações da conta; o token ficou seis meses sem uso. Em qualquer desses casos, o conserto é repetir este passo 10.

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

**Estado em 2026-12-24.** Os três valores (`ClientId`, `ClientSecret`, `RefreshToken`) já estão no `.env` do contêiner, na máquina, e o arquivo tem permissão `600`. Mas o contêiner continua em **modo de espera**: `Stream__Broadcast__Kind=Rtmp` (os campos `YouTube__*` são ignorados) e `Stream__Match__MinimumPlayers=99` (nenhuma partida é detectada). Por isso **o programa ainda não criou nenhuma transmissão**. Para tirar o acesso um dia: remova o app em [Apps e serviços de terceiros](https://myaccount.google.com/connections), com o canal escolhido, e apague os três valores.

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

O padrão do código é `Public`. Como o programa ainda não criou nenhuma transmissão no YouTube, o caminho prudente é a primeira sair com `Private`.

### 15. Roteiro do primeiro teste real (sugerido, ainda não executado)

1. Espere a liberação das transmissões ao vivo (passo 5).
2. Os passos 6 a 11 já estão feitos. No `.env`, tire o contêiner do modo de espera: `Stream__Broadcast__Kind=YouTube`, `Stream__Broadcast__YouTube__Privacy=Private`, e `Stream__Match__MinimumPlayers` de volta ao valor de verdade.
3. Aplique com `docker compose up -d servidor-1` e acompanhe `docker compose logs -f servidor-1`.
4. Numa partida com jogadores suficientes, as linhas esperadas são, em ordem: `The game was started to join ...`, `A match started on ...`, `The broadcast "..." started. It reaches the viewers 00:01:00 late.` (quando o jogo termina de carregar o mapa), `The capture was started.` e, cerca de um minuto depois, `The stream was opened.`
5. No YouTube Studio, a transmissão aparece assim que é criada e entra no ar quando o vídeo chega.
6. Quando o site publicar o resultado do primeiro mapa, espere a linha `The title of the broadcast became "..."` (depois do atraso) e confira no YouTube Studio se o título e a descrição mudaram mesmo. Uma linha `The title and the description of the broadcast could not be changed: ...` diz que a API recusou: anote a mensagem.
7. No fim da partida: `The match ended. ...` e, quando a fila esvazia, `The broadcast ended.`
8. Confira o canal: a transmissão está no canal **da comunidade**, com o título e a descrição certos e privada.
9. Só então troque para `Public`.

Anote o resultado em [O que foi testado](../05-testes/01-o-que-foi-testado.md): esta página deixa de dizer "não testado" quando esse roteiro passar.

## E se...?

As três primeiras linhas são da configuração do Google e **foram observadas** em 2026-12-24. As outras combinam o que o **código** faz diante de um erro com os erros que a **documentação do Google** descreve: como o programa ainda não chamou a API, nenhuma delas foi observada.

| O que aparece na configuração | Causa | Como confirmar | O que fazer |
|---|---|---|---|
| O botão **Publicar app** está desligado: "Para publicar o app, conclua a configuração na página de branding" | O Branding estava incompleto. Só a página inicial e o domínio dela estavam salvos | A página de Branding | Preencher o Branding inteiro. O botão ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos juntos; não se sabe qual deles, sozinho, o destrava ([passo 8](#8-a-tela-de-consentimento-no-google-auth-platform)) |
| O console diz "Seu aplicativo precisa ser verificado" | O app pede um escopo confidencial e tem logotipo | A página de Público-alvo | Nada. Para o canal do próprio dono a verificação não é necessária |
| O *refresh token* é do canal **pessoal** | Na escolha de conta, foi escolhida a conta pessoal em vez do canal (conta de marca) | `channels?part=snippet&mine=true` devolve o título do canal errado ([passo E](#10-obter-o-refresh-token)) | Refazer o passo 10 escolhendo o canal. Remover o acesso dado por engano em Apps e serviços de terceiros, na conta Google |

O que é certo, pelo código: qualquer resposta de erro do Google vira uma exceção com o texto `YouTube answered <código>: <corpo>`, e o laço principal a registra como `The broadcast step failed and will be tried again.` Enquanto a partida durar e o jogo estiver conectado, o programa tenta criar a transmissão de novo a cada 15 segundos (`CheckInterval`).

| Sintoma no log | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| `YouTube answered 400` com `invalid_grant` | O *refresh token* não vale mais (tela de consentimento em teste, acesso revogado, seis meses sem uso) | O `curl.exe` de conferência do passo 10 dá o mesmo erro | Publicar a tela de consentimento e refazer o passo 10 |
| `YouTube answered 401` com `invalid_client` | `ClientId` ou `ClientSecret` errados | Comparar com o cliente OAuth no Google Cloud | Corrigir o `.env` e rodar `up -d servidor-1` |
| `YouTube answered 403` dizendo que a API não foi usada ou está desativada no projeto | A YouTube Data API v3 não foi ativada | A biblioteca de APIs do projeto | Passo 7 |
| `YouTube answered 403` com `liveStreamingNotEnabled` | O canal autorizado não tem transmissões ao vivo liberadas: ainda dentro das 24 horas, ou o consentimento foi dado com o canal errado | Abrir a opção de transmitir ao vivo no canal da comunidade | Esperar a liberação; refazer o passo 10 com o canal certo |
| `YouTube answered 403` com `quotaExceeded` | A cota diária do projeto acabou | O painel de cotas da API no Google Cloud | Esperar a virada da cota e descobrir o que estava repetindo chamadas |
| As transmissões aparecem no canal pessoal | O consentimento foi dado com o canal errado, e o passo E não foi feito | O YouTube Studio do canal pessoal | Refazer o passo 10, escolhendo o canal da comunidade |
| `The title and the description of the broadcast could not be changed: ...` | A chamada que muda o título e a descrição falhou, ou demorou demais | A linha traz a resposta do Google | Nada urgente: a transmissão continua com o título anterior, e o programa tenta de novo na próxima leitura (no mínimo 30 s depois). Se repetir sempre, anotar a mensagem: esta chamada nunca rodou contra a API real |
| `The broadcast could not be ended: ...` no fim da partida | A chamada de encerramento falhou | A linha traz a resposta do Google | Nada urgente: o `enableAutoStop` encerra a transmissão quando o vídeo para. Conferir no YouTube Studio |

## ✅ Autoavaliação

1. O que já está pronto no YouTube e o que falta?
   <details><summary>Resposta</summary>Pronto: o canal (conta de marca sob um Gmail), a verificação por telefone, o pedido de transmissões ao vivo e, desde 2026-12-24, o lado da API: o projeto no Google Cloud com a YouTube Data API v3, a tela de consentimento publicada, o cliente OAuth e o <em>refresh token</em> do canal no <code>.env</code>. Falta, e não foi testado: o programa criar a primeira transmissão real (o contêiner está em modo de espera) e duas transmissões ao mesmo tempo. Pendente: o link da política de privacidade só abre depois do merge na <code>main</code>.</details>

2. Por que a tela de consentimento OAuth precisa estar "em produção"?
   <details><summary>Resposta</summary>Porque em modo de teste o <em>refresh token</em> expira em 7 dias. O programa funcionaria uma semana e depois toda transmissão falharia com <code>invalid_grant</code>, até alguém refazer o consentimento.</details>

3. Qual é a diferença entre o *access token* e o *refresh token*, e qual dos dois fica no `.env`?
   <details><summary>Resposta</summary>O <em>access token</em> é o crachá de curta duração que acompanha cada chamada à API. O <em>refresh token</em> dura muito mais e serve só para pedir <em>access tokens</em> novos. No <code>.env</code> fica o <em>refresh token</em>; o programa pede um <em>access token</em> novo no início e no fim de cada transmissão.</details>

4. Dois contêineres usam o mesmo canal. O que precisa ser diferente entre os dois `.env`, e o que pode ser igual?
   <details><summary>Resposta</summary>Diferente: o <code>StreamTitle</code> (e, claro, o <code>ServerPublicId</code>). Com o mesmo <code>StreamTitle</code>, os dois achariam o mesmo fluxo e enviariam vídeo com a mesma chave. Iguais: <code>ClientId</code>, <code>ClientSecret</code> e <code>RefreshToken</code>, que são do programa e do canal.</details>

5. Em que momento a mesma armadilha do "canal ativo" aparece duas vezes, e o que a pegou na segunda vez?
   <details><summary>Resposta</summary>Na verificação por telefone (vale para o canal ativo no navegador) e no consentimento OAuth (o <em>refresh token</em> fica preso à conta escolhida na tela). Uma conta Google com conta de marca aparece como dois itens, a conta pessoal e o canal. Em 2026-12-24 a primeira autorização escolheu a conta pessoal e gerou um token do canal pessoal. Quem pegou o erro foi a leitura do canal pela API (<code>channels?part=snippet&amp;mine=true</code>), antes de qualquer transmissão. Por isso o endereço leva <code>prompt=select_account</code> e o passo E existe.</details>

6. O programa cria a transmissão e só envia vídeo um minuto depois. Como a transmissão entra no ar?
   <details><summary>Resposta</summary>Pelo <code>enableAutoStart</code>: a transmissão é criada "agendada para agora" e ligada ao fluxo, e o YouTube a põe no ar quando o vídeo começa a chegar. O <code>enableAutoStop</code> faz o inverso no fim, e o programa ainda pede o encerramento explicitamente.</details>

7. Por que a primeira transmissão real deveria ser `Private`?
   <details><summary>Resposta</summary>Porque o programa ainda não fez nenhuma chamada à API real: a configuração do Google foi feita, mas criar, ligar, renomear e encerrar uma transmissão nunca rodaram. Com <code>Private</code>, um título errado, uma imagem ruim ou uma transmissão criada no canal errado não chegam ao público.</details>

8. Quanto custa usar a YouTube Data API neste projeto, e o que acontece se a cota acabar?
   <details><summary>Resposta</summary>Nada. O projeto não tem conta de faturamento vinculada, então não há o que cobrar; a API não tem plano pago e dá 10.000 unidades de cota por dia, com cada requisição do programa custando 1. Sem cota, a API recusa as requisições até a virada do dia. Mais cota só por um formulário com auditoria.</details>

9. O botão "Publicar app" está desligado. O que foi observado, e o que <strong>não</strong> se pode concluir?
   <details><summary>Resposta</summary>Observado: com só a página inicial e o domínio dela salvos, o botão ficou desligado, pedindo para concluir o Branding; ele ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos juntos. Não se pode concluir qual desses campos, sozinho, é o que destrava: os três entraram de uma vez.</details>

10. Por que baixar o JSON do cliente OAuth no momento da criação?
    <details><summary>Resposta</summary>Porque o Google só mostra o segredo do cliente nesse momento. O arquivo traz <code>client_id</code> e <code>client_secret</code> e deve ficar fora de qualquer repositório.</details>
