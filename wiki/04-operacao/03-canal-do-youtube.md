# Canal do YouTube

[← Primeira configuração](02-primeira-configuracao.md) · [Início](../README.md) · Próximo: [Runbook →](04-runbook.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o canal existe e teve as transmissões ao vivo liberadas pelo YouTube às 22:00 de 2026-12-24, e o lado da API (um projeto no Google Cloud, um cliente OAuth e um *refresh token* do canal) foi configurado de verdade em 2026-12-24, sem custo; desde a mudança desse mesmo dia, os três valores que saem dessa configuração são digitados **no site** (e não mais no `.env`), o que o dono do projeto fez na noite do mesmo dia, e o programa recebe do site só um token de acesso de cerca de uma hora; o programa tentou criar uma transmissão nessa noite, antes da liberação, e o YouTube recusou; **na manhã de 2026-12-25 a primeira transmissão de verdade foi criada, entrou no ar, teve o título mudado e foi encerrada pelo programa**.

Referências no repositório: [`README.pt.md`](../../README.pt.md) (seções *Do que você precisa* e *Instalação → 3. YouTube*, com cada campo e cada valor), [`PRIVACY.pt.md`](../../PRIVACY.pt.md) (a política de privacidade que a tela de consentimento aponta), [`src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), [`src/L4D2MatchStream/AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs), [`src/L4D2MatchStream/Hub/HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (o pedido do token ao site) e [`deploy/server.env.example`](../../deploy/server.env.example). O lado do site está em `l4d2-playstats-hub: docs/manual/administration.pt.md` (seção *Transmissões*).

## Onde estamos

| Etapa | Estado no fim de 2026-12-24 |
|---|---|
| Canal criado, como conta de marca sob um Gmail | **Feito** |
| Verificação por telefone do canal | **Feito** (no canal novo; a primeira tentativa caiu no canal pessoal, que era o canal ativo no navegador) |
| Pedido de transmissões ao vivo | **Feito** em 2026-12-23, às 22:00, e **liberado** às 22:00 de 2026-12-24. A liberação levou 24 horas: o YouTube Studio do canal mostrava uma contagem regressiva que terminava às 22:00 (e não às 20:00). Antes disso, na mesma noite, o YouTube recusou as tentativas do programa com `403 livePermissionBlocked` |
| Identidade do canal (banner, foto, descrição, links, país, palavras-chave) | **Feito.** Publicado pelo YouTube Studio; o e-mail de contato ficou vazio de propósito, porque seria público |
| Projeto no Google Cloud com a YouTube Data API v3 | **Feito** em 2026-12-24. Sem organização e **sem conta de faturamento** |
| Tela de consentimento OAuth publicada e cliente OAuth | **Feito** em 2026-12-24. App **Em produção**, não verificado (o esperado); cliente do tipo "App para computador" |
| *Refresh token* do canal obtido e conferido | **Feito** em 2026-12-24, na segunda tentativa: a primeira autorização saiu do canal pessoal. Naquele momento os três valores foram gravados no `.env` do contêiner (permissão `600`), que era o destino deles no desenho de então |
| Os três valores salvos **no site** (Administração > Configurações > Transmissões) e apagados do `.env` | **Feito** na noite de 2026-12-24. O destino mudou nesse dia, e no fim dele a mudança foi publicada: o site de produção ganhou a tela na v0.10.92 (a versão em produção é hoje a v0.10.96, que deu ao site os endereços `/youtube` e `/yt`: eles redirecionam para o canal salvo nas configurações), e a máquina passou a rodar a imagem desse dia. O dono do projeto **digitou** os três valores no site, e o site entrega um token: o pedido respondeu `200`. O `.env` antigo, que tinha ficado na máquina de propósito com eles (`chaves-do-youtube.env`), foi apagado |
| Chave de transmissão do servidor gerada no site e posta em `Stream__Hub__Key` | **Feito** na noite de 2026-12-24, pelo dono do projeto. Com ela o programa leu o plano do site de produção |
| Política de privacidade no endereço público | O link aponta para o `PRIVACY.md` da branch `main`. O arquivo chegou lá no merge do fim de 2026-12-24 (pull request #1). **Não conferido** depois disso: ninguém abriu o link |
| Revisão do app do Google e do canal | **Feita** em 2026-12-24, no navegador: veja [a revisão](#revisão-do-app-do-google-e-do-canal-2026-12-24). Três achados, nenhum que impeça a transmissão |
| Primeira transmissão real criada pelo programa | **Feito** na manhã de 2026-12-25, com um jogador de verdade no servidor. O programa criou a transmissão, ligou a chave de stream e entrou no ar; o título ganhou o nome da campanha alguns minutos depois; no fim, o programa encerrou a transmissão, e a gravação, de 56 minutos, ficou no canal ([o registro](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25)). Antes disso, na noite de 2026-12-24, entre 20:16 e 20:49, o programa tinha detectado uma partida de verdade, aberto o jogo e pedido a transmissão 31 vezes, uma por minuto; o YouTube recusou todas (`403 livePermissionBlocked`, `The user is blocked from live streaming`), porque a liberação só veio às 22:00 |
| O YouTube recusando ou não respondendo **no meio** de uma transmissão | **Não testado** |
| Recursos avançados do canal, que incluem incorporar transmissões ao vivo em outros sites | **Ativados** na noite de 2026-12-25, pelo que o YouTube Studio mostrou. Mais cedo nesse dia o canal os mostrava como qualificados, mas não ativados; ninguém registrou a hora em que mudaram. Importa para o vídeo da transmissão na página ao vivo do servidor, no site: nessa noite, uma transmissão de verdade tocou dentro da página, com o pedido de incorporação feito pelo programa quando ela entrou no ar. O teste não diz se os recursos ativados foram necessários para isso ([o passo 5b](#5b-os-recursos-avançados-para-o-vídeo-tocar-no-site) · [item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)) |
| Transmissões de teste apagadas do canal | **Manual, a cada teste.** O programa não apaga nada: uma transmissão pública de teste fica no canal como um vídeo público até alguém apagá-la no YouTube Studio ([passo 16](#16-apagar-as-transmissões-de-teste)) |
| Duas transmissões ao mesmo tempo no mesmo canal | **Vistas em 2026-12-26**, por cerca de 25 minutos, com um jogador em cada servidor ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)). Duas partidas cheias, por horas: não |

⚠️ O que esta página diz tem agora duas origens, e vale saber qual é qual. Os passos 6 a 10 da [Parte 2](#parte-2--a-api-feito-em-2026-12-24) foram **executados** em 2026-12-24: o que está escrito ali é o que aconteceu. O passo 11 (onde os três valores ficam) mudou no mesmo dia, do `.env` para o site, e na forma nova foi **feito na noite de 2026-12-24**. Do passo 12 em diante (o que o **programa** e o **site** fazem com os valores) a fonte é o **código** das duas partes, lido linha a linha e com testes unitários, e a **documentação do Google**. De verdade, viram-se três coisas. Duas nessa mesma noite: o site entregou um token (o pedido respondeu `200`), e o YouTube **recusou** a criação de uma transmissão, com as lives do canal ainda bloqueadas. A terceira, na manhã de 2026-12-25: **criar, ligar, renomear e encerrar uma transmissão deram certo**, uma vez, na primeira transmissão de verdade. O que o código faz quando o YouTube recusa ou demora no meio de uma transmissão continua sendo leitura do código. Os nomes dos menus do Google mudam com frequência; a página descreve o conceito de cada passo e aponta a documentação oficial com 📚.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Canal** | O "perfil" no YouTube onde os vídeos e as transmissões aparecem | Um canal basta para todos os servidores de jogo |
| **Conta de marca** | Um canal com nome próprio, separado do nome da pessoa, que pertence a uma conta Google e pode ter vários administradores | O canal da comunidade, criado sob um Gmail |
| **YouTube Studio** | O painel de administração do canal | Onde se confere a identidade e as transmissões |
| **Transmissão** (`liveBroadcast`) | O evento que o público assiste: título, descrição, privacidade, início e fim | Uma por partida, criada pelo programa, que reescreve o título e a descrição enquanto ela está no ar |
| **Fluxo** (`liveStream`) | O "cano" por onde o vídeo entra no YouTube: um endereço de envio mais uma chave | Um por servidor de jogo, reaproveitado em todas as partidas |
| **Chave de stream** | O segredo que identifica um fluxo. Quem tem a chave envia vídeo para o canal | O programa a recebe da API; ninguém a digita. (Esta wiki a chamava de "chave de transmissão" até 2026-12-24; hoje esse nome é só da chave do site) |
| **RTMP** | O protocolo com que o vídeo é enviado ao YouTube | O segundo `ffmpeg` envia os segmentos por ele |
| **Google Cloud** | A plataforma do Google onde se liga uma API e se criam credenciais | Só para ter um projeto e um cliente OAuth. Nada roda lá |
| **YouTube Data API v3** | A interface com que programas mexem num canal | Criar, ligar e encerrar transmissões |
| **OAuth 2.0** | O protocolo pelo qual o dono de uma conta autoriza um programa a agir por ele, sem entregar a senha | Como o programa ganha acesso ao canal |
| **Escopo** | O "tamanho" da autorização | `https://www.googleapis.com/auth/youtube`: gerenciar a conta do YouTube |
| ***Access token*** (token de acesso) | Um crachá de curta duração (cerca de uma hora) que acompanha cada chamada à API | O programa pede um **ao site** antes de criar, renomear e encerrar cada transmissão |
| ***Refresh token*** | Um token de longa duração que serve só para pedir *access tokens* novos | Fica **no site**, criptografado. É o site que o troca no Google; ele nunca chega à máquina que transmite |
| **Chave de transmissão** | O segredo com que o programa se apresenta ao site (`Stream__Hub__Key`) | Com ela o programa lê como o servidor é transmitido e pede o token de acesso. Não é do YouTube |

As bases estão em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md); o código, em [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md).

### Transmissão, fluxo e chave

```mermaid
flowchart LR
    subgraph Canal["Canal do YouTube"]
        B1["Transmissão (liveBroadcast)<br/>título, privacidade, início e fim<br/>uma por partida"]
        S1["Fluxo (liveStream)<br/>endereço de envio + chave de stream<br/>um por servidor de jogo, reaproveitado"]
        B1 -- "bind" --- S1
    end
    C["Contêiner servidor-1"] -- "vídeo por RTMP, com a chave de stream" --> S1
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

> 📌 **As imagens e os textos em uso estão no repositório** desde 2026-12-27, na pasta [`branding`](../../branding/README.md): a foto, o banner, a descrição e os links do canal. Quando um deles mudar no YouTube, mude lá também.

### 4. A verificação por telefone, no canal certo

O YouTube só libera transmissões ao vivo para canais **verificados por telefone**. A armadilha encontrada: a verificação vale para o **canal que está ativo no navegador** naquele momento.

Uma conta Google com conta de marca tem dois canais no seletor de contas: o pessoal e o da marca. Se o navegador estiver no canal pessoal, é ele que você verifica, e o canal da comunidade continua sem a liberação.

**Como fazer certo.** Antes de verificar, clique na foto no canto da página, troque de conta e escolha o **canal da comunidade**. Só então abra a verificação.

**Como conferir.** No YouTube Studio do canal da comunidade, a página de recursos do canal mostra os recursos que dependem da verificação como disponíveis.

📚 [YouTube: verificar a sua conta](https://support.google.com/youtube/answer/171664)

### 5. O pedido de transmissões ao vivo e as 24 horas

Com o canal verificado, falta pedir o recurso: ao abrir a opção de transmitir ao vivo pela primeira vez, o YouTube registra o pedido e avisa que a liberação leva **até 24 horas**. O pedido foi feito em 2026-12-23, às 22:00. Na revisão de 2026-12-24, o YouTube Studio do canal mostrava a data do pedido e uma **contagem regressiva** que terminava às 22:00 de 2026-12-24 (não às 20:00, como se chegou a pensar). **A liberação veio nessa hora.**

Enquanto a liberação não sai, nenhuma transmissão pode ser criada, nem pela tela nem pela API. Se o programa tentar antes da hora, a criação é recusada e ele tenta de novo de minuto em minuto, com o jogo dentro do servidor ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#uma-criação-recusada-espera-um-minuto)). **Foi o que aconteceu na noite de 2026-12-24**, entre 20:16 e 20:49, com uma partida de verdade no servidor: 31 tentativas, uma por minuto, e a resposta do YouTube em todas foi `403 livePermissionBlocked`, com o texto `The user is blocked from live streaming`. Depois da primeira liberação, não há mais espera.

**Como conferir.** No canal da comunidade, a opção de transmitir ao vivo abre o painel de transmissão em vez do aviso de espera.

📚 [YouTube: começar a transmitir ao vivo](https://support.google.com/youtube/answer/2474026)

### 5b. Os recursos avançados, para o vídeo tocar no site

O site mostra o vídeo da transmissão na página ao vivo do servidor, com o player do YouTube dentro da página. Isso se chama **incorporação**, e a ajuda do YouTube lista a incorporação de transmissões ao vivo entre os **recursos avançados** de um canal.

O que fazer:

1. Ative os recursos avançados do canal: YouTube Studio > Configurações > Canal > Qualificação para recursos.
2. Não é preciso marcar nada em cada transmissão: o programa pede a incorporação sozinho, quando a transmissão entra no ar, e repete o pedido a cada anúncio até o YouTube aceitar, no máximo cinco vezes ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#allowonothersitesasync-três-requisições)). Depois que a repetição entrou (pull request #15), o pedido foi conferido em produção em mais duas transmissões da noite de 2026-12-25: nas duas o YouTube aceitou de primeira (a consulta oEmbed do vídeo respondeu `200`, sem aviso no log). A repetição depois de uma recusa, por isso, continua só com testes unitários.
3. Se uma transmissão mostrar no site só a imagem e o caminho para o YouTube, marque **Permitir incorporação** nela, no YouTube Studio. Feito à mão numa transmissão já no ar, na noite de 2026-12-25, o vídeo passou a tocar na página na hora.

O que se viu nessa noite, em produção, na ordem:

| O pedido de incorporação | O que o YouTube fez |
|---|---|
| Nenhum: a transmissão foi criada sem dizer nada | A transmissão nasceu com "permitir incorporação" desligado: o player da página respondeu erro 150, e o site mostrou a imagem da transmissão e o caminho para o YouTube |
| Na criação da transmissão (`contentDetails.enableEmbed`) | Recusou a transmissão **inteira**: `400 invalidEmbedSetting`. Nenhuma transmissão começou |
| No vídeo, logo depois de criar a transmissão e ligar a chave (`videos.update`, `status.embeddable`) | Respondeu 200 e **ignorou**: a caixa continuou desmarcada |
| No vídeo, quando a transmissão entra no ar (o momento em que o código de hoje pede) | Funcionou: a transmissão seguinte tocou dentro do site, sem ninguém abrir o YouTube Studio |

> ⚠️ **Atenção: o teste não separa duas causas.** Mais cedo em 2026-12-25 o YouTube Studio mostrava os recursos avançados do canal como qualificados, mas **não** ativados. Mais tarde nessa noite, depois das duas falhas e antes do acerto, mostrava como **ativados**. Ninguém registrou o momento da mudança. Entre as falhas e o acerto mudaram, então, duas coisas: a hora em que o programa pede, e talvez a ativação dos recursos. Não se sabe qual das duas decidiu, nem se as duas são necessárias. **Não testado:** o pedido na criação (`enableEmbed`) num canal com os recursos já ativados; uma transmissão privada ou não listada com o pedido ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25) · [item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)).

---

## Parte 2 — A API (feito em 2026-12-24)

O programa não usa a tela do YouTube: ele chama a API, em nome do canal. Para isso existem três valores:

| Valor | De onde vem | O que é |
|---|---|---|
| *Client ID* | Do cliente OAuth criado no Google Cloud | A identidade do **aplicativo** diante do Google |
| *Client secret* | Do mesmo cliente | A senha do aplicativo |
| *Refresh token* | Do consentimento dado pelo dono do canal | A prova de que o **canal** autorizou aquele aplicativo |

Os três são criados **uma vez**, digitados **no site** ([passo 11](#11-onde-cada-valor-vai-no-site)) e servem a todos os servidores de jogo transmitidos para o canal. O programa não fica com nenhum deles: o site os usa para pedir ao Google um token de acesso, e é só esse token que viaja até a máquina.

```mermaid
flowchart TD
    A["6. Projeto no Google Cloud<br/>sem organização, sem faturamento"] --> B["7. Ativar a YouTube Data API v3"]
    B --> C["8. Google Auth Platform:<br/>começar, branding, escopo"]
    C --> C2["8. Publicar o app<br/>(Em produção)"]
    C2 --> D["9. Cliente OAuth (App para computador)<br/>client ID + client secret, no JSON"]
    D --> E["10. Consentimento no navegador,<br/>escolhendo o canal da comunidade"]
    E --> F["Código de autorização"]
    F --> G["Troca do código<br/>por um refresh token"]
    G --> G2["Conferir pela API<br/>que o canal é o certo"]
    G2 --> H["11. Os três valores no site<br/>(Configurações > Transmissões)"]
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

Quase toda requisição do programa custa 1 unidade, pela tabela de custos lida em 2026-12-31; a exceção é a mudança do vídeo no pedido de incorporação (`videos.update`), que custa 50. A conta de uma partida está em [RTMP, YouTube e OAuth](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api).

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

A **cota diária** é do projeto (10.000 unidades, por padrão). O programa faz poucas chamadas por partida (veja [o que o programa faz](#12-o-que-o-programa-faz-com-esses-valores)), e quase todas custam 1 unidade pela tabela oficial (o pedido de incorporação custa 51 por tentativa). Desta revisão, com a transmissão no ar o programa pergunta o estado dela ao YouTube uma vez por minuto, 1 unidade de cada vez: a conta de uma partida de três horas dá cerca de 270 unidades ([Cotas da API](../02-fundamentos/06-rtmp-youtube-e-oauth.md#cotas-da-api)). Uma falha repetida gasta cota a cada tentativa. O consumo real **não foi medido**: as únicas chamadas que o programa fez até agora foram as da noite de 2026-12-24, todas recusadas.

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

> ⚠️ **Pendência, no dia.** O link da política de privacidade aponta para a branch `main`, e quando ele foi salvo o arquivo `PRIVACY.md` estava só na branch de trabalho: **até o merge na `main`, esse endereço não abria.** O console aceitou o link mesmo assim. O merge veio no fim de 2026-12-24 (pull request #1); ninguém conferiu depois se o link abre.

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

Daí em diante o console passa a mostrar **"Seu aplicativo precisa ser verificado"** (na revisão do mesmo dia, o aviso lido foi "Sua marca precisa ser verificada antes de ser mostrada aos usuários"). É o esperado, e não é um erro:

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

- o **ID do cliente** (*client ID*), que não é segredo sozinho;
- o **segredo do cliente** (*client secret*), que é.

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
    Note over D: é o canal da comunidade? Então o refresh_token vai para o site (passo 11)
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

O valor de `refresh_token` é o que vai para o site, no passo 11. O `access_token` vale por uma hora e serve para o passo E.

**Passo E: conferir o canal.** Antes de guardar o token, pergunte à API **de quem ele é**:

```powershell
curl.exe -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true"
```

A resposta traz o **título do canal** autorizado. Se não for o da comunidade, volte ao passo A.

**Como foi feito neste projeto.** Os passos A a E não foram digitados à mão, um a um. Foram feitos com um pequeno ajudante pessoal em PowerShell, que **escuta na porta de *loopback*** (por isso, com ele, a página do passo C abre em vez de dar erro) e grava os três valores **direto no `.env` da máquina, por SSH, sem mostrá-los na tela**. Esse era o destino no desenho daquele momento; no de hoje, os valores são digitados no site (passo 11), e o que foi gravado no `.env` fica para ser apagado. Esse ajudante **não está no repositório**. Os comandos `curl` acima, que são os do README, fazem a mesma coisa, com a diferença de que os valores passam pelo seu terminal.

**Outra conferência possível.** O pedido que o **site** faz ao Google cada vez que o programa lhe pede acesso é a troca do *refresh token* por um *access token* novo. Dá para fazer a mesma troca à mão:

```powershell
curl.exe -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d refresh_token=<refresh-token> -d grant_type=refresh_token
```

E a primeira chamada que o programa faz com esse token lista os fluxos do canal, sem mudar nada:

```powershell
curl.exe -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/liveStreams?part=id,snippet,cdn,contentDetails&mine=true&maxResults=50"
```

Um JSON com `"items"` (vazio, num canal novo) diz que o token vale, que a API está ativada no projeto e que o canal responde. Estas duas chamadas **não foram registradas** como executadas em 2026-12-24; ficam como roteiro.

> ⚠️ **Atenção.** O *refresh token* com esse escopo equivale à senha do canal para tudo o que a API permite: criar, alterar e apagar vídeos e transmissões. Trate-o como senha. No desenho de hoje ele mora **só no site**, criptografado no banco de dados, e nunca é escrito de volta na página. A cópia gravada no `.env` da máquina em 2026-12-24 valeu como senha do canal até ser apagada, na noite do mesmo dia (o arquivo tinha permissão `600` e ficava fora do git: o `.gitignore` do repositório já ignora `deploy/*.env`). Não cole o valor em conversas, capturas de tela ou documentos.

**Quando um *refresh token* deixa de valer**, segundo a documentação do Google: a tela de consentimento está em teste (7 dias); o dono do canal removeu o acesso nas configurações da conta; o token ficou seis meses sem uso. Em qualquer desses casos, o conserto é repetir este passo 10.

📚 [Google: OAuth 2.0 para aplicativos de computador](https://developers.google.com/identity/protocols/oauth2/native-app) · [Google: validade dos refresh tokens](https://developers.google.com/identity/protocols/oauth2#expiration)

### 11. Onde cada valor vai: no site

No site (o L4D2 PlayStats Hub), abra **Administração > Configurações > Transmissões** e digite os três valores:

| Campo | Valor | O que acontece com ele |
|---|---|---|
| **Client ID** | O ID do cliente OAuth (passo 9) | É salvo como está. Um campo vazio mantém o valor salvo |
| **Client secret** | O segredo do cliente (passo 9) | É salvo **criptografado**. Nunca é escrito de volta na página: um campo vazio mantém o valor salvo |
| **Refresh token** | O *refresh token* (passo 10) | Idem: criptografado, nunca escrito de volta |
| **Remover as chaves do YouTube salvas** | — | Apaga os três valores |
| **Endereço do canal** (desde a v0.10.96 do site) | O endereço do canal no YouTube, começando com `https://` | Não é uma das chaves, e o programa não o lê. Com ele, `/youtube` e `/yt` no site levam o visitante ao canal; vazio, os dois respondem que a página não foi encontrada. Remover as chaves o mantém (lido do manual do site; não conferido no navegador para esta página). Um endereço de canal com acento fazia os dois responderem erro 500 a todo visitante, embora as configurações o tivessem aceitado sem aviso: o endereço ia como foi digitado no cabeçalho da resposta, e o servidor web recusa um cabeçalho com caractere fora do ASCII. Corrigido no site em 2026-12-25: o endereço agora vai codificado (teste unitário no site; o erro tinha sido confirmado num servidor web de verdade) |

É uma configuração **do site inteiro**, feita uma vez: um canal serve a todos os servidores de jogo. Nenhum dos três vai em arquivo da máquina que transmite.

| Pergunta | Resposta |
|---|---|
| Com o que o site criptografa? | Com a **chave de segredos** dele, um arquivo guardado fora da pasta de dados, a mesma que protege a chave da API da Steam. O manual do site explica onde ela fica e avisa: ela não vai no backup, guarde uma cópia à parte |
| O *client ID* também é criptografado? | Não, e não precisa: sozinho ele não é segredo. No código do site, só o *client secret* e o *refresh token* levam a marca de segredo |
| O que chega ao programa? | Só o **token de acesso**, que vale cerca de uma hora (passo 12) |
| E no `.env` do contêiner? | Nada do YouTube. Só `Stream__Broadcast__Kind=YouTube`, que diz "crie a transmissão pela API", e a chave de transmissão, com que o programa pede o token ao site ([Primeira configuração](02-primeira-configuracao.md)) |

> 💡 **Por que no site, e não no `.env`?** Até 2026-12-24 os três valores iam no `.env` de cada contêiner. Mudou por duas razões. A primeira: o dono do projeto prefere configurar pela interface do site, com os valores no banco de dados, como todo o resto da comunidade. A segunda: o *refresh token* é a senha do canal, e a máquina que transmite roda a Steam e o jogo, programas de terceiros, num contêiner com o isolamento afrouxado. Agora ele fica em **um lugar só**, criptografado, e a máquina guarda apenas uma chave que serve para **pedir** um acesso de cerca de uma hora.
>
> O preço, dito sem enfeite: o site virou dependência também para o acesso ao YouTube (site fora do ar, nenhuma transmissão é criada, renomeada ou encerrada pelo programa), e quem tiver a **chave de transmissão** de um servidor consegue pedir ao site um acesso ao canal. Ela passou a ser o segredo a proteger na máquina.

**Estado no fim de 2026-12-24.** Este passo, na forma nova, está **feito**. Os três valores foram gravados no `.env` da máquina mais cedo, no mesmo dia, quando esse era o destino. Os cinco itens foram feitos, dois no fim do dia e três à noite:

1. ~~publicar no site de produção a versão que tem a tela **Transmissões**~~ ✅ feito: versão v0.10.92 (a que está em produção hoje é a v0.10.96);
2. ~~digitar ali os três valores~~ ✅ feito em 2026-12-24, pelo dono do projeto: o site entrega um token (o pedido respondeu `200`);
3. ~~apagar o `.env` antigo da máquina, com as três linhas `Stream__Broadcast__YouTube__*` (ele ficou lá de propósito até o item 2)~~ ✅ feito em 2026-12-24;
4. ~~gerar a chave de transmissão do servidor e pôr em `Stream__Hub__Key` ([Primeira configuração](02-primeira-configuracao.md))~~ ✅ feito em 2026-12-24, pelo dono do projeto;
5. ~~atualizar a imagem do contêiner~~ ✅ feito em 2026-12-24: o pipeline de deploy que este repositório tinha na época levou a imagem publicada à máquina. Esse pipeline foi apagado em 2026-12-25; hoje é a própria máquina que busca a imagem ([Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)).

A lista única, com a ordem e com o que veio depois (a primeira transmissão, feita na manhã de 2026-12-25, e as correções que ela pediu, publicadas no mesmo dia), está em [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão).

Para tirar o acesso um dia: remova o app em [Apps e serviços de terceiros](https://myaccount.google.com/connections), com o canal escolhido, e use **Remover as chaves do YouTube salvas** no site.

### 12. O que o programa faz com esses valores

O programa **não toca** nos três valores. Ele pede ao site um token de acesso e, com ele, chama o YouTube. O pedido ao site está em [`HubClient.cs`](../../src/L4D2MatchStream/Hub/HubClient.cs) (`YouTubeTokenAsync`); o resto, em [`YouTubeBroadcastService.cs`](../../src/L4D2MatchStream/Broadcasts/YouTubeBroadcastService.cs), com os endereços em [`AppConsts.YouTube.cs`](../../src/L4D2MatchStream/AppConsts.YouTube.cs).

```mermaid
sequenceDiagram
    participant P as Programa (contêiner)
    participant S as Site (hub)
    participant T as oauth2.googleapis.com/token
    participant Y as YouTube Data API v3
    participant I as Endereço de envio (RTMP)
    Note over P,S: ao iniciar e uma vez por minuto
    P->>S: GET api/broadcast/settings (chave de transmissão)
    S-->>P: o plano (ligada ou não, título, privacidade, jogadores, tempos, atraso)
    Note over P: a partida começou e o jogo conectou
    P->>S: POST api/broadcast/youtube-token (chave de transmissão)
    S->>T: POST refresh_token + client_id + client_secret
    T-->>S: access_token (cerca de uma hora)
    S-->>P: accessToken
    P->>Y: GET liveStreams (os fluxos do canal)
    Y-->>P: lista de fluxos
    alt nenhum fluxo tem como título o identificador do servidor
        P->>Y: POST liveStreams (título = identificador do servidor, rtmp, reutilizável)
        Y-->>P: fluxo novo, com endereço e chave de stream
    end
    P->>Y: POST liveBroadcasts (título, descrição, privacidade, início e fim automáticos)
    Y-->>P: identificador da transmissão
    P->>Y: POST liveBroadcasts/bind (transmissão + fluxo)
    Note over P: a captura começa. Cada segmento espera o atraso
    P->>I: vídeo, a partir de um minuto depois
    loop quando o título ou a descrição mudam (no máximo a cada 30 s)
        P->>S: POST api/broadcast/youtube-token (um token novo)
        P->>Y: PUT liveBroadcasts (título e descrição novos)
    end
    Note over P: a partida acabou e a fila esvaziou
    P->>S: POST api/broadcast/youtube-token (um token novo)
    P->>Y: POST liveBroadcasts/transition (complete)
```

**O pedido do token, de perto.** O programa manda um `POST` sem corpo, com a chave de transmissão no cabeçalho `Authorization`. O site confere a chave, lê os três valores, faz a troca no Google (ou, desde a v0.10.94, entrega o acesso que ainda guarda em memória) e responde:

| Resposta do site | Quando | O que o programa faz |
|---|---|---|
| `200`, com `accessToken` e `expiresInSeconds` | O Google aceitou, ou o site ainda tinha um acesso válido guardado | Usa o token nas chamadas seguintes |
| `401`, com `{"error":"Unauthorized"}` | A chave de transmissão está vazia, é de um servidor que não existe, não confere (ou foi trocada por uma nova, ou removida), ou o servidor está desativado no site. Desde a v0.10.94 do site, a resposta **não diz qual** desses foi o motivo; até a v0.10.93 o campo `error` dizia (`MissingToken`, `UnknownServer`, `InvalidKey`...) | Registra `The site answered Unauthorized for ...` e a etapa falha |
| `429` | Desde a v0.10.94: mais de 60 pedidos por minuto, vindos do mesmo endereço, nas duas rotas de transmissão. O programa faz, no máximo, cerca de 6 por minuto | Registra `The site answered TooManyRequests for ...` e a etapa falha (lido do código; não observado) |
| `409`, com `error: NotConfigured` | Falta algum dos três valores no site | Registra `The site answered Conflict for ...` e a etapa falha |
| `502`, com `error: Refused` | O Google recusou os valores, respondeu algo que não é um token, ou não respondeu em 15 s | Registra `The site answered BadGateway for ...` e a etapa falha |

"A etapa falha" quer dizer: o serviço do YouTube lança `The site gave no access to YouTube.`, e o laço principal registra `The broadcast step failed and will be tried again.` O motivo que o **Google** deu (um `invalid_grant`, por exemplo) não chega ao programa: fica no log **do site**, na linha `Google refused the YouTube keys saved in the settings: <código> <erro>`.

O programa pede um token **a cada operação** (criar, renomear, encerrar; desde a noite de 2026-12-25, também a cada pergunta "a transmissão já está no ar?" e a cada tentativa do pedido de incorporação; desta revisão, a pergunta continua uma vez por minuto enquanto a transmissão está no ar, e o apagar de uma transmissão também pede o seu) e não o guarda. Uma partida pode durar mais do que a uma hora de validade, e pedir de novo custa uma chamada ao site. Até a v0.10.93 o site fazia, por sua vez, uma chamada ao Google a cada pedido; desde a v0.10.94 (em produção desde a noite de 2026-12-24) ele guarda o acesso em memória até 5 minutos antes de vencer, responde com `Cache-Control: no-store` e registra no log cada acesso que entrega. Essa troca não gasta cota da YouTube Data API.

O que o código pede em cada criação:

| Recurso | Campo | Valor | Efeito |
|---|---|---|---|
| Fluxo | `snippet.title` | O identificador público do servidor de jogo, que veio no plano | É por esse nome que o programa acha o fluxo na partida seguinte (passo 13) |
| Fluxo | `cdn.ingestionType` | `rtmp` | O vídeo entra por RTMP |
| Fluxo | `cdn.frameRate` e `cdn.resolution` | `variable` | O YouTube aceita a resolução e a taxa de quadros que chegarem |
| Fluxo | `contentDetails.isReusable` | `true` | A mesma chave de stream serve para todas as partidas |
| Transmissão | `snippet.title` | O título montado com o molde de **Título da transmissão**, do plano (`{campaign}`, `{score}`, `{server}`, `{date}`), com no máximo 100 caracteres e sem `<` nem `>` | O que o público lê |
| Transmissão | `snippet.description` | O texto com o servidor, o endereço dele no site e as partidas da noite, com no máximo 5000 caracteres | O que aparece embaixo do vídeo |
| Transmissão | `snippet.scheduledStartTime` | A hora atual | A transmissão é "agendada para agora" |
| Transmissão | `status.privacyStatus` | `public`, `unlisted` ou `private` | Vem de **Quem pode assistir à transmissão**, do plano |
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

> ⚠️ **Atenção.** A mudança de título e descrição foi vista funcionar em 2026-12-24 contra um site de mentira e um servidor RTMP local (onde "mudar o título" só aparece no log). **Contra a API real do YouTube ela rodou pela primeira vez em 2026-12-25**: o título ganhou o nome da campanha alguns minutos depois de a transmissão começar. O placar no título, depois de um mapa terminar, e o conteúdo da descrição não foram relatados. O pedido do token ao site foi visto com o Google de verdade na noite de 2026-12-24 (respondeu `200`) e na transmissão de 2026-12-25; fora isso, do lado do site há testes unitários com um Google de mentira.

Quatro consequências desse desenho:

- **A transmissão é criada cerca de um minuto antes de ter vídeo.** O programa cria a transmissão, começa a capturar e só envia o primeiro segmento quando ele completa o atraso. É o `enableAutoStart` que faz a transmissão entrar no ar sozinha quando o vídeo chega.
- **O atraso de um minuto é o piso.** A latência do próprio YouTube soma por cima dele.
- **O endereço de envio leva a chave de stream.** O programa monta `endereço + "/" + chave` (prefere o endereço seguro, `rtmpsIngestionAddress`) e entrega ao `ffmpeg`. A chave nunca é escrita no log pelo programa.
- **Uma transmissão no ar não muda de regra.** O atraso, o molde do título e a privacidade são os do plano **no momento em que ela começou**. Mudar um deles no site vale para a próxima.

### 13. Uma chave de stream por servidor de jogo

Aqui "chave" é a do **YouTube**: a chave de stream, o segredo do fluxo por onde o vídeo entra. Não confunda com a chave de transmissão, que é do site.

O programa não guarda chave de stream nenhuma. A cada partida ele pergunta à API pelos fluxos do canal e procura um cujo **título** seja igual ao **identificador público do servidor de jogo** (o campo `server` do plano). Achou, usa. Não achou, cria um com esse título, e nas próximas partidas ele já existe.

```mermaid
flowchart TD
    A["Partida começou"] --> B["GET liveStreams?mine=true<br/>(até 50 fluxos)"]
    B --> C{"Existe um fluxo com título =<br/>identificador do servidor?"}
    C -- "sim" --> D["Usa o endereço e a chave de stream dele"]
    C -- "não" --> E["POST liveStreams<br/>com esse título"]
    E --> D
```

Como cada servidor de jogo tem o seu identificador, cada um ganha o seu fluxo, sem ninguém configurar nada:

| Situação | Resultado |
|---|---|
| Dois contêineres, cada um com a chave de transmissão de **um servidor diferente** | Dois fluxos, duas chaves de stream. Cada partida vai para a sua transmissão |
| Dois contêineres com a chave de transmissão do **mesmo** servidor (um engano) | Os dois achariam o mesmo fluxo e enviariam vídeo com a **mesma chave de stream** |

> **Até 2026-12-24** o nome do fluxo era uma configuração do `.env`, `Stream__Broadcast__YouTube__StreamTitle`, e era preciso lembrar de dar um nome diferente a cada contêiner. Essa configuração não existe mais. Um fluxo criado com o nome antigo continua no canal, sem uso; pode ser apagado pelo YouTube Studio.

Os limites que o README registra: um canal aceita várias transmissões ao mesmo tempo, **10 no máximo**, e 3 por chave de stream. Na prática, o que se viu foram duas transmissões simultâneas num canal, em 2026-12-26; mais do que duas nunca foi exercitado.

Um detalhe do código: a busca lê só a primeira página da lista, de até 50 fluxos. Um canal usado só por este programa tem um fluxo por servidor de jogo e fica muito longe disso.

### 14. Privacidade

A privacidade é um campo do site: **Quem pode assistir à transmissão**, na aba Transmissão do servidor de jogo.

| No site | No plano (`privacy`) | Quem vê | Quando usar |
|---|---|---|---|
| Pública | `Public` | Qualquer pessoa; aparece no canal e na busca | A operação normal |
| Não listada | `Unlisted` | Só quem tem o link | Mostrar a alguém antes de abrir ao público |
| Privada | `Private` | Só o dono do canal. No site, desde a v0.10.98, uma transmissão privada **não aparece** na página ao vivo do servidor (conferido num navegador em 2026-12-25) | Um teste que não precise do vídeo na página do servidor |

O que um servidor novo usa é **Pública**, e a [revisão dos parâmetros](02-primeira-configuracao.md#revisão-dos-parâmetros-2026-12-24) de 2026-12-24 manteve assim: é o que o dono do projeto quer. Quem preferir cautela num servidor novo, ou depois de uma mudança grande, pode fazer uma transmissão sair como **Privada**; é opcional. A escolha vale para as transmissões criadas depois dela: a que já está no ar não muda. Uma transmissão privada ou não listada **de ponta a ponta** (criada, no ar, com o pedido de incorporação e encerrada) não foi testada: as transmissões de verdade de 2026-12-25 foram públicas. E uma transmissão pública de teste fica no canal como um vídeo público até alguém apagá-la ([passo 16](#16-apagar-as-transmissões-de-teste)).

### 15. Roteiro do primeiro teste real (sugerido, ainda não executado)

> ✅ **A primeira transmissão de verdade aconteceu na manhã de 2026-12-25.** O título desta seção ficou como era, porque outras páginas apontam para ele. O que essa transmissão mostrou, pelo relato dela: a partida detectada, o jogo aberto, a transmissão criada e no ar (itens 4 e 5), o título mudado (item 6, com o nome da campanha; o placar e a descrição não foram relatados) e o encerramento (item 7), com a gravação de 56 minutos no canal. O relato não diz com que privacidade ela saiu, nem se os itens 3, 8 e 9 foram seguidos: o roteiro, **como está escrito**, não foi registrado como executado. Ele continua valendo para o primeiro teste de um servidor novo. O registro está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25).

Este roteiro é o passo 6 da lista [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão): os passos 1 a 5 dela (publicar o site, os plugins, salvar as chaves, gerar a chave de transmissão, atualizar a máquina) vêm antes. Os itens 3, 8 e 9 abaixo tratam a privacidade com cautela (primeiro **Privada**, depois **Pública**); o padrão do site e a decisão do dono do projeto é **Pública** desde a primeira, então eles são opcionais.

1. ~~Espere a liberação das transmissões ao vivo (passo 5).~~ ✅ O YouTube liberou as lives do canal às 22:00 de 2026-12-24: não há mais o que esperar.
2. ~~Conclua o passo 11 na forma nova: os três valores salvos no site, o `.env` da máquina só com as linhas de hoje e a chave de transmissão do servidor em `Stream__Hub__Key`, com `Stream__Broadcast__Kind=YouTube`. Aplique com `docker compose up -d servidor-1`.~~ ✅ Feito na noite de 2026-12-24.
3. No site, na aba Transmissão do servidor: **Quem pode assistir à transmissão** em **Privada**, e ligue **Transmitir as partidas deste servidor**. O programa relê o plano em até um minuto; não é preciso recriar o contêiner.
4. Acompanhe `docker compose logs -f servidor-1`. Numa partida com jogadores suficientes, as linhas esperadas são, em ordem: `The game was started to join ...`, `A match started on ...`, `The broadcast "..." started. It reaches the viewers 00:01:00 late.` (quando o jogo termina de carregar o mapa), `The capture was started.` e, cerca de um minuto depois, `The stream was opened.` (Com a qualidade do vídeo configurável, a primeira e a quarta linhas dizem também o vídeo: `The game was started at 1920x1080 to join ...` e `The capture was started at 1920x1080, 60 frames per second and 12000 kbps.`)
5. No YouTube Studio, a transmissão aparece assim que é criada e entra no ar quando o vídeo chega.
6. Quando o site publicar o resultado do primeiro mapa, espere a linha `The title of the broadcast became "..."` (depois do atraso) e confira no YouTube Studio se o título e a descrição mudaram mesmo. Uma linha `The title and the description of the broadcast could not be changed: ...` diz que a mudança falhou: anote a mensagem.
7. No fim da partida: `The match ended. ...` e, quando a fila esvazia, `The broadcast ended.`
8. Confira o canal: a transmissão está no canal **da comunidade**, com o título e a descrição certos e privada.
9. Só então troque para **Pública**, no site.

Se em vez da linha `The broadcast "..." started.` vier `The broadcast step failed and will be tried again.`, a linha logo acima diz o que o site respondeu ao pedido do token: a tabela do passo 12 e o "E se...?" abaixo dizem o que fazer.

Anote o resultado em [O que foi testado](../05-testes/01-o-que-foi-testado.md). O da primeira transmissão, de 2026-12-25, está lá.

> 📌 **Onde o roteiro estava, no fim de 2026-12-24.** Ele ainda não tinha sido executado: o dono do projeto marcou a primeira transmissão para **2026-12-25**, e ela aconteceu nesse dia (nota no começo desta seção). Uma parte do item 4 já foi vista sem querer, na noite do dia 24, quando uma partida de verdade aconteceu antes de o YouTube liberar as lives: o programa detectou a partida, abriu o jogo e entrou no servidor, e no lugar de `The broadcast "..." started.` veio `The broadcast step failed and will be tried again.`, uma vez por minuto, com a recusa do YouTube (`403 livePermissionBlocked`). Dali para a frente (itens 5 a 9) nada foi visto nessa noite ([O que a produção mostrou](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)).

### 16. Apagar as transmissões de teste

Toda transmissão que o programa cria vira, quando termina, **um vídeo no canal**: a gravação dela. O programa cria a transmissão, muda o título e a descrição e a encerra; ele **não apaga nenhuma que tenha ido ao ar**. (Desta revisão, ele apaga só a que não pôde ser ligada à chave de stream e a que chegou ao fim sem nunca entrar no ar, que não têm gravação; a segunda foi vista no YouTube de verdade em 2027-01-01, a primeira não: [item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã).) Uma transmissão de teste feita como **Pública** fica, então, no canal como um vídeo público, com o título de uma partida que não foi uma partida. Os testes em produção de 2026-12-25 deixaram doze assim, apagadas na mesma noite pelos passos abaixo.

Apagar é um passo **manual**, feito por quem administra o canal:

1. Abra o YouTube Studio **no canal da comunidade** (confira o canal ativo no canto da tela: é o mesmo cuidado do [passo 4](#4-a-verificação-por-telefone-no-canal-certo)).
2. Vá a **Conteúdo** e abra a aba **Ao vivo**.
3. Ache as transmissões de teste pela data e pelo título e marque a caixa de cada uma (a caixa do cabeçalho marca todas as da lista).
4. Na barra que aparece, abra **Mais ações** e escolha **Excluir para sempre**.
5. O YouTube mostra quantos vídeos serão excluídos e pede para marcar que você entende que a exclusão é permanente: a exclusão **não tem volta**. Confirme em **Excluir para sempre**.

Uma transmissão ainda **no ar** aparece na mesma lista: espere o programa encerrá-la antes de apagar.

Estes passos foram seguidos em 2026-12-25, com o YouTube Studio em português. Um cuidado visto nesse dia: o YouTube Studio pode abrir no canal pessoal de quem está logado, e não no da comunidade; troque de canal antes, pelo menu da conta, e confira o nome do canal na tela. Os nomes dos menus mudam com o tempo.

| Em vez de apagar | O que acontece | Quando serve |
|---|---|---|
| Mudar a visibilidade do vídeo para **Privada** ou **Não listada**, no YouTube Studio | O vídeo sai da página pública do canal e continua existindo | Quando a gravação pode servir de prova de um teste |
| Fazer o teste já como **Privada** ([passo 14](#14-privacidade)) | A gravação nasce privada, e não há o que apagar com pressa. Uma transmissão privada de ponta a ponta **não foi testada** | Num teste que não precisa do vídeo na página do servidor: o site não mostra uma transmissão privada |

Daria para automatizar? O programa não tem um pedido de exclusão, e nada no site apaga vídeos. Hoje é um passo de quem testa, e está na lista do Runbook ([O que ainda é feito à mão](04-runbook.md#o-que-ainda-é-feito-à-mão)) e na receita do [teste em produção](../05-testes/02-teste-ponta-a-ponta.md#o-teste-em-produção-com-um-jogador).

## Revisão do app do Google e do canal (2026-12-24)

Depois de tudo configurado, o app e o canal foram revistos no navegador, tela por tela, com uma pergunta: **está bem apresentado para quem chegar?** O que segue é o que as telas mostravam nesse dia.

### Google Auth Platform > Branding

| Campo | O que estava lá | Veredito |
|---|---|---|
| Nome do app | `L4D2 Match Stream` (era `l4d2-match-stream`, o nome do repositório, até esta revisão) | Achado (b), abaixo, já tratado |
| E-mail de suporte ao usuário | Preenchido, com o do dono do projeto | Certo |
| Dados de contato do desenvolvedor | Preenchido, com o do dono do projeto | Certo |
| Logotipo | Enviado: o quadrado verde com o nome do canal | Certo |
| Página inicial | O site da comunidade | Certo |
| Link da política de privacidade | O `PRIVACY.md` da branch `main` deste repositório | Achado (a), abaixo |
| Link dos termos de serviço | Vazio | Certo: é opcional |
| Domínios autorizados | O domínio do site e `github.com` | Certo: um para cada link |

### Google Auth Platform > Público-alvo

| Item | O que estava lá |
|---|---|
| Status de publicação | **Em produção** |
| Tipo de usuário | Externo |
| Usuários | **2 de 100** usados: as duas autorizações dadas em 2026-12-24, uma por engano com a conta pessoal e uma com o canal (passo 10) |

### A verificação da marca

O console mostra o aviso **"Sua marca precisa ser verificada antes de ser mostrada aos usuários"**. Aqui ela **não é necessária**:

| Pergunta | Resposta |
|---|---|
| Quem vê a tela de consentimento? | Só o dono do canal, uma vez, ao autorizar. Nenhum espectador e nenhum jogador passa por ela |
| O que muda sem a verificação? | A tela mostra o aviso "O Google não verificou este app", **não mostra o logotipo**, e o app fica limitado a 100 usuários |
| O que a verificação pediria? | Um domínio verificado e uma política de privacidade publicada nele |
| Então o logotipo foi enviado à toa? | Ele não aparece no consentimento enquanto a marca não for verificada. Mas foi junto com ele que o botão **Publicar app** destravou (achado do passo 8.2) |

### Os três achados

| # | Achado | Gravidade | O que fazer |
|---|---|---|---|
| a | O link da política de privacidade responde **404** | Baixa: só o dono do canal vê a tela onde ele aparece | Nada à mão. O 404 era porque o arquivo só existia na branch de trabalho. `feature/game-in-container` chegou à `main` no fim de 2026-12-24 (pull request #1), e o arquivo foi junto; ninguém conferiu depois do merge se o link abre |
| b | O nome do app era o nome do repositório, `l4d2-match-stream`, e não um nome de gente | Cosmética | **Corrigido** em 2026-12-24: o nome passou a ser "L4D2 Match Stream", salvo na página Branding. Mudar o nome não afeta a autorização já dada nem o refresh token |
| c | A autorização dada por engano com a conta pessoal continua contando como um dos 2 usuários | Baixa | Opcional: removê-la na página de apps e serviços de terceiros da conta Google pessoal. A ficha não diz se foi removida |

### O canal

| Item | Estado |
|---|---|
| Banner, foto, descrição (em português) | No lugar, e com boa aparência |
| Links | O site e mais quatro |
| Vídeos | Nenhum, no dia da revisão. Desde 2026-12-25 o canal tem a gravação da primeira transmissão, de 56 minutos |
| Transmissões ao vivo | Pedidas em 2026-12-23 às 22:00; na hora da revisão, a contagem regressiva do YouTube Studio terminava às 22:00 de 2026-12-24. Foram liberadas nessa hora |

> 📌 **O que esta revisão não fez.** Ela olhou telas; não criou transmissão nenhuma. O primeiro pedido do programa ao YouTube veio na noite do mesmo dia, antes da liberação, e foi recusado; a primeira transmissão **criada** pelo programa veio na manhã seguinte, 2026-12-25. E a página não escreve o nome do canal, os e-mails nem o identificador do cliente OAuth: o repositório é público.

## E se...?

As três primeiras linhas são da configuração do Google e **foram observadas** em 2026-12-24. As outras combinam o que o **código** faz diante de um erro com os erros que a **documentação do Google** descreve. Dessas, **uma só foi observada**: a do canal ainda sem liberação (`livePermissionBlocked`), na noite de 2026-12-24. As demais não foram: na transmissão de 2026-12-25 o site e o YouTube aceitaram todos os pedidos.

| O que aparece na configuração | Causa | Como confirmar | O que fazer |
|---|---|---|---|
| O botão **Publicar app** está desligado: "Para publicar o app, conclua a configuração na página de branding" | O Branding estava incompleto. Só a página inicial e o domínio dela estavam salvos | A página de Branding | Preencher o Branding inteiro. O botão ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos juntos; não se sabe qual deles, sozinho, o destrava ([passo 8](#8-a-tela-de-consentimento-no-google-auth-platform)) |
| O console diz "Seu aplicativo precisa ser verificado" | O app pede um escopo confidencial e tem logotipo | A página de Público-alvo | Nada. Para o canal do próprio dono a verificação não é necessária |
| O *refresh token* é do canal **pessoal** | Na escolha de conta, foi escolhida a conta pessoal em vez do canal (conta de marca) | `channels?part=snippet&mine=true` devolve o título do canal errado ([passo E](#10-obter-o-refresh-token)) | Refazer o passo 10 escolhendo o canal. Remover o acesso dado por engano em Apps e serviços de terceiros, na conta Google |

O que é certo, pelo código: há dois lugares onde a criação pode falhar. **No pedido do token ao site**, o programa registra `The site answered <estado> for .../api/broadcast/youtube-token.` e a exceção `The site gave no access to YouTube.` **Na API do YouTube**, qualquer resposta de erro vira uma exceção com o texto `YouTube answered <código>: <corpo>`. Nos dois casos o laço principal registra `The broadcast step failed and will be tried again.`, e, enquanto a partida durar e o jogo estiver conectado, o programa tenta criar a transmissão de novo **uma vez por minuto** (`AppConsts.BroadcastRetryInterval`). Até 2026-12-24 eram 15 segundos; a pausa existe porque cada tentativa gasta pedidos da cota diária ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#uma-criação-recusada-espera-um-minuto)). O jogo fica no servidor enquanto isso.

| Sintoma no log | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| `The site answered Unauthorized for .../api/broadcast/youtube-token.` | A chave de transmissão do `.env` não vale: vazia, de outro servidor, trocada por uma nova no site, ou o servidor foi desativado. O mesmo erro aparece antes, na leitura do plano | O comando do plano, no [Runbook](04-runbook.md), responde `401` também. Desde a v0.10.94 do site o corpo é sempre `{"error":"Unauthorized"}` e não diz o motivo; a aba **Chave de transmissão** do servidor, no site, mostra o último pedido do programa | Gerar outra chave na aba **Chave de transmissão**, pôr em `Stream__Hub__Key` e rodar `up -d servidor-1` |
| `The site answered Conflict for .../api/broadcast/youtube-token.` | O site respondeu `409 NotConfigured`: falta algum dos três valores em Configurações > Transmissões | A tela Transmissões, na administração do site | Passo 11 |
| `The site answered BadGateway for .../api/broadcast/youtube-token.` | O site respondeu `502 Refused`: o Google recusou os valores salvos, ou não respondeu a tempo | O log **do site**: `Google refused the YouTube keys saved in the settings: <código> <erro>`, ou `Google could not be asked for the access to the YouTube channel: ...` | Depende do erro do Google: as duas linhas seguintes |
| No log do site, `400 invalid_grant` | O *refresh token* não vale mais (tela de consentimento em teste, acesso revogado, seis meses sem uso) | O `curl.exe` de conferência do passo 10 dá o mesmo erro | Publicar a tela de consentimento, refazer o passo 10 e salvar o token novo no site |
| No log do site, `401 invalid_client` | *Client ID* ou *client secret* errados | Comparar com o cliente OAuth no Google Cloud | Corrigir em Configurações > Transmissões. Não há contêiner a recriar |
| `The site could not be reached: ...` ou `The site took too long to answer.` na hora de criar a transmissão | O site está fora do ar ou lento | Abrir o site no navegador | Esperar: o programa tenta de novo a cada minuto. Sem o site não há token, e sem token não há transmissão |
| `YouTube answered 403` dizendo que a API não foi usada ou está desativada no projeto | A YouTube Data API v3 não foi ativada | A biblioteca de APIs do projeto | Passo 7 |
| `YouTube answered 403` com `livePermissionBlocked` (`The user is blocked from live streaming`) | **Observado em 2026-12-24:** o canal ainda estava dentro das 24 horas do pedido de transmissões ao vivo. Foram 31 recusas, uma por minuto, até a partida acabar | Abrir a opção de transmitir ao vivo no canal da comunidade: ela mostra a contagem regressiva | Esperar a liberação (a deste canal veio às 22:00 de 2026-12-24). Se aparecer de novo depois dela, olhar o YouTube Studio: a causa já não é a espera |
| `YouTube answered 403` com `liveStreamingNotEnabled` | O canal autorizado não tem transmissões ao vivo habilitadas, ou o consentimento foi dado com o canal errado. Não observado: dentro das 24 horas, o que veio foi o `livePermissionBlocked` da linha acima | Abrir a opção de transmitir ao vivo no canal da comunidade | Pedir a liberação; refazer o passo 10 com o canal certo |
| `YouTube answered 403` com `quotaExceeded` | A cota diária do projeto acabou | O painel de cotas da API no Google Cloud | Esperar a virada da cota e descobrir o que estava repetindo chamadas |
| As transmissões aparecem no canal pessoal | O consentimento foi dado com o canal errado, e o passo E não foi feito | O YouTube Studio do canal pessoal | Refazer o passo 10, escolhendo o canal da comunidade, e salvar o token novo no site |
| A transmissão saiu pública e eu queria privada (ou o contrário) | **Quem pode assistir à transmissão** estava em outro valor quando ela começou | A aba Transmissão do servidor, no site | Mudar no site vale para a próxima. A que está no ar se muda à mão, no YouTube Studio |
| `The title and the description of the broadcast could not be changed: ...` | A chamada que muda o título e a descrição falhou, ou demorou demais. Com `The site gave no access to YouTube.` no fim, quem falhou foi o pedido do token | A linha traz a resposta do Google, ou a do site | Nada urgente: a transmissão continua com o título anterior, e o programa tenta de novo na próxima leitura (no mínimo 30 s depois). Se repetir sempre, anotar a mensagem: esta chamada foi aceita pela API real em 2026-12-25, e uma recusa dela nunca foi vista |
| Uma transmissão de teste ficou no canal, pública | O programa cria e encerra transmissões, mas não apaga nenhuma que tenha ido ao ar: toda transmissão que foi ao ar vira um vídeo do canal | A aba das transmissões ao vivo, em Conteúdo, no YouTube Studio | Apagar à mão, ou mudar a visibilidade do vídeo ([passo 16](#16-apagar-as-transmissões-de-teste)) |
| `The broadcast could not be ended: ...` no fim da partida | A chamada de encerramento falhou | A linha traz a resposta do Google | Nada urgente: o `enableAutoStop` encerra a transmissão quando o vídeo para. Conferir no YouTube Studio |
| O canal ficou com duas ou três lives da mesma partida, e a primeira acaba no meio dela | Desta revisão: o YouTube encerrou a primeira (o envio ficou tempo demais sem chegar, ou alguém a encerrou no YouTube Studio), e o programa abriu outra para a partida seguir. Desde 2027-01-01 são no máximo três por partida: se o YouTube encerrar a terceira, o programa não abre outra, e o resto da partida não é transmitido. **Observado em 2027-01-01**, numa live de teste ([o registro](../05-testes/01-o-que-foi-testado.md#a-live-de-teste-de-2027-01-01)) | A linha de erro `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.` no log do programa; depois da terceira, a linha termina em `The rest of the match is not broadcast.` | Nada: é o esperado. Depois da terceira, veja por que o envio caiu tantas vezes ([Runbook](04-runbook.md#sintomas-e-causas)). Para encerrar uma live de propósito, desligar a transmissão do servidor no site, e não no YouTube Studio ([item 52](../06-pontos-de-atencao.md#52-encerrar-a-live-à-mão-no-youtube-studio-traz-outra-cerca-de-um-minuto-depois)) |

## ✅ Autoavaliação

1. O que já está pronto no YouTube e o que falta?
   <details><summary>Resposta</summary>Pronto: o canal (conta de marca sob um Gmail), a verificação por telefone, o pedido de transmissões ao vivo e, desde 2026-12-24, o lado da API: o projeto no Google Cloud com a YouTube Data API v3, a tela de consentimento publicada, o cliente OAuth e o <em>refresh token</em> do canal, obtido e conferido. Também prontos, desde a noite de 2026-12-24: as transmissões ao vivo liberadas pelo YouTube (às 22:00), os três valores salvos no site (o destino deles desde a mudança desse dia; antes tinham sido gravados no <code>.env</code> da máquina, que foi apagado) e a chave de transmissão do servidor no <code>.env</code>. O site e a imagem do contêiner foram publicados no fim desse dia, e o merge na <code>main</code> levou o arquivo da política de privacidade (ninguém conferiu depois se o link abre). E, desde a manhã de 2026-12-25, a primeira transmissão real criada pelo programa (ele tinha tentado antes da liberação, e o YouTube recusou): criada, no ar, com o título mudado e encerrada, com a gravação de 56 minutos no canal. Falta, e não foi testado: o YouTube recusando no meio de uma transmissão. Duas transmissões ao mesmo tempo foram vistas em 2026-12-26.</details>

2. Por que a tela de consentimento OAuth precisa estar "em produção"?
   <details><summary>Resposta</summary>Porque em modo de teste o <em>refresh token</em> expira em 7 dias. O programa funcionaria uma semana e depois toda transmissão falharia: o Google responderia <code>invalid_grant</code> ao site, e o site responderia <code>502 Refused</code> ao programa, até alguém refazer o consentimento e salvar o token novo no site.</details>

3. Qual é a diferença entre o *access token* e o *refresh token*, e onde fica cada um?
   <details><summary>Resposta</summary>O <em>access token</em> é o crachá de curta duração que acompanha cada chamada à API. O <em>refresh token</em> dura muito mais e serve só para pedir <em>access tokens</em> novos. O <em>refresh token</em> fica <strong>no site</strong>, criptografado, junto com o <em>client secret</em>; nunca chega à máquina que transmite. O <em>access token</em> é o que o site entrega ao programa, a cada pedido (<code>POST api/broadcast/youtube-token</code>): o programa pede um antes de criar, renomear e encerrar cada transmissão, e não o guarda.</details>

4. Dois contêineres usam o mesmo canal. O que precisa ser diferente entre os dois, e o que é comum?
   <details><summary>Resposta</summary>Diferente: a <strong>chave de transmissão</strong> em <code>Stream__Hub__Key</code>, uma por servidor de jogo. É ela que diz ao site qual servidor cada contêiner transmite, e o identificador desse servidor vira o nome do fluxo no canal: servidores diferentes, fluxos e chaves de stream diferentes. Com a mesma chave de transmissão nos dois, os dois achariam o mesmo fluxo e enviariam vídeo com a mesma chave de stream. Comum: o <em>client ID</em>, o <em>client secret</em> e o <em>refresh token</em>, que nem ficam nos contêineres: são salvos uma vez no site e valem para todos os servidores.</details>

5. Em que momento a mesma armadilha do "canal ativo" aparece duas vezes, e o que a pegou na segunda vez?
   <details><summary>Resposta</summary>Na verificação por telefone (vale para o canal ativo no navegador) e no consentimento OAuth (o <em>refresh token</em> fica preso à conta escolhida na tela). Uma conta Google com conta de marca aparece como dois itens, a conta pessoal e o canal. Em 2026-12-24 a primeira autorização escolheu a conta pessoal e gerou um token do canal pessoal. Quem pegou o erro foi a leitura do canal pela API (<code>channels?part=snippet&amp;mine=true</code>), antes de qualquer transmissão. Por isso o endereço leva <code>prompt=select_account</code> e o passo E existe.</details>

6. O programa cria a transmissão e só envia vídeo um minuto depois. Como a transmissão entra no ar?
   <details><summary>Resposta</summary>Pelo <code>enableAutoStart</code>: a transmissão é criada "agendada para agora" e ligada ao fluxo, e o YouTube a põe no ar quando o vídeo começa a chegar. O <code>enableAutoStop</code> faz o inverso no fim, e o programa ainda pede o encerramento explicitamente.</details>

7. Por que a primeira transmissão de um servidor novo pode valer a pena ser privada?
   <details><summary>Resposta</summary>Porque o que nunca rodou pode falhar à vista de todos. Era o caso do projeto inteiro até 2026-12-24: da API real o programa só tinha recebido recusas. A primeira transmissão de verdade, em 2026-12-25, mostrou que criar, ligar, renomear e encerrar funcionam, e mostrou também cinco defeitos na imagem (o engasgo, a conta como sobrevivente no começo, a câmera olhando para o chão, o painel do <i>ready-up</i>, partes do mapa faltando). Com <strong>Privada</strong> em "Quem pode assistir à transmissão", na aba Transmissão do servidor, um título errado, uma imagem ruim ou uma transmissão criada no canal errado não chegam ao público. É opcional: o padrão, e a decisão do dono do projeto, é Pública.</details>

8. Quanto custa usar a YouTube Data API neste projeto, e o que acontece se a cota acabar?
   <details><summary>Resposta</summary>Nada. O projeto não tem conta de faturamento vinculada, então não há o que cobrar; a API não tem plano pago e dá 10.000 unidades de cota por dia, com quase toda requisição do programa custando 1 (o pedido de incorporação custa 51 por tentativa). Sem cota, a API recusa as requisições até a virada do dia. Mais cota só por um formulário com auditoria.</details>

9. O botão "Publicar app" está desligado. O que foi observado, e o que <strong>não</strong> se pode concluir?
   <details><summary>Resposta</summary>Observado: com só a página inicial e o domínio dela salvos, o botão ficou desligado, pedindo para concluir o Branding; ele ligou depois que o link da política de privacidade, o domínio dele e o logotipo foram salvos juntos. Não se pode concluir qual desses campos, sozinho, é o que destrava: os três entraram de uma vez.</details>

10. Por que baixar o JSON do cliente OAuth no momento da criação?
    <details><summary>Resposta</summary>Porque o Google só mostra o segredo do cliente nesse momento. O arquivo traz <code>client_id</code> e <code>client_secret</code> e deve ficar fora de qualquer repositório.</details>

11. O log do programa mostra `The site answered BadGateway for .../api/broadcast/youtube-token.` Onde está o motivo, e por que ele não aparece no log do programa?
    <details><summary>Resposta</summary>No log <strong>do site</strong>, na linha <code>Google refused the YouTube keys saved in the settings: &lt;código&gt; &lt;erro&gt;</code>. Quem fala com o Google sobre o <em>refresh token</em> é o site; ao programa ele só responde <code>502</code> com <code>Refused</code>, sem repassar o que o Google disse. Para o programa, o resultado é um só: <code>The site gave no access to YouTube.</code>, e a etapa é tentada de novo.</details>

12. O que alguém consegue fazer com a chave de transmissão de um servidor, e como se cancela uma chave que vazou?
    <details><summary>Resposta</summary>Ler como aquele servidor é transmitido e pedir ao site tokens de acesso ao canal do YouTube, de cerca de uma hora cada. Não consegue ler o <em>refresh token</em> nem o <em>client secret</em>, que nunca saem do site. Cancela-se gerando outra chave na aba Chave de transmissão do servidor: a antiga deixa de valer na hora, e o programa fica parado até o <code>.env</code> ter a nova.</details>
