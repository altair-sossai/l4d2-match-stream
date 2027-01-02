# Wiki — L4D2 Match Stream

Bem-vindo à wiki do **L4D2 Match Stream**, o projeto que transmite no YouTube, sozinho e de dentro do jogo, as partidas competitivas dos servidores de Left 4 Dead 2 da comunidade — com **pelo menos um minuto de atraso**, para a live não servir de espião para o outro time.

Ela foi escrita para quem programa bem (em especial em **C#/.NET**), mas não conhece Linux, Docker, vídeo, Steam no Linux nem SourceMod. O programa em si é pequeno (102 arquivos `.cs`, cerca de 5.500 linhas, medidos em 2026-12-31 no código desta revisão; eram 99 e cerca de 5.300 na `main`); o que dá trabalho é tudo o que fica em volta dele: uma tela que não existe, um som que ninguém ouve, uma placa de vídeo dentro de um contêiner, um cliente da Steam que não foi feito para rodar ali e um jogo de 2009. Esta wiki explica cada uma dessas peças separadamente, o que foi feito, por que foi feito assim e como tudo se encaixa.

> Conferida contra o código em 2026-12-25.

> ⚠️ **Atenção.** O projeto é **experimental**. A **primeira transmissão de verdade** no YouTube aconteceu na manhã de 2026-12-25, em produção, com um jogador real, e funcionou do começo ao fim: a transmissão foi criada, entrou no ar com o atraso, ganhou o nome da campanha no título, continuou no ar numa troca de mapa e foi encerrada sozinha; a gravação, de 56 min, ficou no canal. Na noite anterior, 2026-12-24, o programa tinha rodado pela primeira vez contra uma partida de verdade, e o YouTube recusou a criação da transmissão, porque as lives do canal só foram liberadas mais tarde. Essa primeira live também mostrou defeitos: a imagem aos trancos, a conta de transmissão aparecendo como sobrevivente no começo, a câmera em terceira pessoa olhando para o chão, o painel do ready-up cobrindo a esquerda da imagem e partes do mapa faltando em terceira pessoa. As correções dos quatro primeiros, e a do jogo reaberto sem necessidade na noite de 2026-12-24, estão no código desde 2026-12-25 (as do programa com teste unitário, as do plugin com teste em servidor local, a da imagem medida com o valor posto à mão no console do jogo); e **foram publicadas no mesmo dia**: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`), e o plugin da câmera `1.4.0` chegou aos servidores de jogo à tarde, seguido da `1.5.0` (pull request #9), que o servidor de produção carregou (visto em `sm plugins list`). Num teste em produção, das 13:19 às 13:31, com um jogador de verdade: com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do ready-up ficou escondido; a transmissão encerrou sozinha ([o relato](05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)). Num segundo teste em produção, das 15:22 às 15:36, com a imagem que a própria máquina buscou (revisão `651a247`): sem modo de partida o programa não abriu nada; a HUD de casting estava na imagem; a câmera em terceira pessoa ficou atrás do jogador e foi para o jogador que atirava; a página do YouTube mostrou a live em 1920x1080; a transmissão encerrou sozinha ([o relato](05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). No fim da tarde, duas revisões de código acharam defeitos, corrigidos no mesmo dia (o plugin da câmera `1.5.1`, uma regra no programa e duas correções no site), **ainda não vistos em produção** ([as revisões](05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)). No fim do mesmo dia o programa ganhou um **instalador de addons e de fontes**, e a transmissão passou a usar três addons de outros autores (a HUD de casting, texturas em definição maior e céus novos), todos nos Créditos dos READMEs naquele dia; a HUD de casting saiu de uso em 2026-12-30, quando o programa passou a desenhar a HUD dele ([A HUD da transmissão](03-codigo/14-hud-da-transmissao.md)). **O instalador foi publicado na noite de 2026-12-25 (pull request #11).** Antes disso foi visto nos testes unitários, numa execução do programa novo dentro do contêiner de verdade e, com os addons que ele deixou na pasta, num terceiro teste em produção, das 17:00 a cerca de 17:10, com um jogador, em que a conta não foi recusada nem expulsa; à noite, os addons instalados pela imagem publicada foram carregados pelo jogo, em produção ([Addons e fontes](03-codigo/13-addons-e-fontes.md) · [o relato](05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)). **Foram um jogador e alguns minutos de cada vez, não uma partida inteira:** o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade. Esse último defeito não se repetiu no teste local com a câmera nova, e a causa dele é uma hipótese. O que foi testado e o que **não foi testado** está dito em cada página e reunido em [O que foi testado](05-testes/01-o-que-foi-testado.md) e em [Pontos de atenção](06-pontos-de-atencao.md). Na noite de 2026-12-25 o programa passou a **dizer ao site qual vídeo do YouTube está no ar**, para o site mostrá-lo na página ao vivo do servidor. **Foi publicado e visto em produção na mesma noite** (pull request #11, e o lado do site), com transmissões públicas de verdade: o painel do vídeo apareceu na página do servidor e saiu sozinho no fim. O vídeo só passou a tocar dentro da página, sem ninguém mexer no YouTube Studio, depois de três correções (pull requests #12, #13 e #14): o programa pede a incorporação ao YouTube quando a transmissão entra no ar. Uma revisão desse pedido (pull request #15, na `main` na mesma noite) o repete até o YouTube aceitar, no máximo cinco vezes; ela tem testes unitários, e o teste de produção é anterior a ela. Na mesma noite o jogo passou a abrir com a mira ligada (`+crosshair 1`). **Um defeito apareceu nessa noite e foi corrigido no fim dela:** a primeira transmissão depois de o contêiner ser recriado saiu com o mundo todo preto por cerca de 12 minutos, até um `retry` no console do jogo; a causa foi provada, e a correção de raiz está no plugin da câmera `1.5.2` ([Runbook, Caso 20](04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) · [o teste de produção da noite](05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25) · [Transmissões: YouTube e RTMP](03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar) · [pontos de atenção 44 a 47](06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)). Os passos que levaram à primeira transmissão, e o que falta agora (ver as correções numa partida inteira), estão numa lista só, em ordem e com quem faz cada um: **[O que falta para a primeira transmissão](06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão)**.

> 📌 **Desde 2026-12-25 este repositório não atualiza nenhuma máquina.** O workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados: o repositório público não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina. Quem busca a imagem é a própria máquina, a cada meia hora: por um job agendado de um repositório privado do dono do projeto até 2026-12-31, e desde então por um temporizador dela, com um Compose que também é dela (o `deploy/docker-compose.yml` daqui ficou como exemplo para outra máquina). O conjunto rodou de ponta a ponta nesse mesmo dia: a máquina buscou a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar, e o runner que este repositório tinha na máquina foi removido. Na noite desse dia, com uma transmissão no ar, a atualização **não trocou** o contêiner e deixou para uma execução seguinte ([o que foi testado](04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). O porquê e o passo a passo estão em [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório).

---

## Por onde começar

1. [O projeto](01-visao-geral/01-o-projeto.md): o problema, as decisões e os porquês.
2. [Arquitetura](01-visao-geral/02-arquitetura.md): as peças, onde cada uma roda e quem fala com quem.
3. [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md): uma partida do começo ao fim, com os horários do teste real.
4. [Contêineres e Docker](02-fundamentos/01-conteineres-e-docker.md), se você nunca usou Docker.
5. [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md), o coração do projeto: a fila de segmentos que segura o vídeo por um minuto.

Para estudar a fundo, siga o **[Plano de estudo](07-plano-de-estudo.md)** (8 etapas). Para tirar uma dúvida de vocabulário, use o **[Glossário](01-visao-geral/04-glossario.md)**.

### Trilhas por objetivo

| Se você quer... | Leia nesta ordem |
|---|---|
| **Entender o sistema** em 30 minutos | [O projeto](01-visao-geral/01-o-projeto.md) → [Arquitetura](01-visao-geral/02-arquitetura.md) → [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md) |
| **Aprender as tecnologias** que você não conhece | As oito páginas de [Fundamentos](#2-fundamentos), na ordem; cada uma é independente |
| **Mexer no programa .NET** | [Um worker em .NET](02-fundamentos/08-dotnet-worker.md) → [O código, parte por parte](03-codigo/README.md) → [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) → as páginas 01 a 06 de [O código](#3-o-código-parte-por-parte) |
| **Entender o atraso** de um minuto | [ffmpeg, captura e segmentos](02-fundamentos/05-ffmpeg-captura-e-segmentos.md) → [Captura](03-codigo/04-captura.md) → [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| **Mexer nos plugins** do servidor de jogo | [SourceMod e SourcePawn](02-fundamentos/07-sourcemod-e-sourcepawn.md) → [Plugin da câmera](03-codigo/09-plugin-stream-camera.md) → [Conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) → [Plugins que ignoram a conta](03-codigo/11-plugins-que-ignoram-a-conta.md) |
| **Pôr ou tirar um addon** da transmissão (HUD, texturas, céus, fonte) | [Addons e fontes](03-codigo/13-addons-e-fontes.md) → [Runbook: acrescentar ou tirar um addon](04-operacao/04-runbook.md#acrescentar-ou-tirar-um-addon-da-transmissão) → [Pontos de atenção](06-pontos-de-atencao.md), itens 29 e 40 a 43 |
| **Entender o título e a descrição** da live | [Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md) → [Transmissões: YouTube e RTMP](03-codigo/06-transmissoes-youtube-e-rtmp.md) → [Canal do YouTube](04-operacao/03-canal-do-youtube.md) |
| **Montar a máquina** do zero | [Preparar a máquina](04-operacao/01-preparar-a-maquina.md) → [Primeira configuração](04-operacao/02-primeira-configuracao.md) → [Canal do YouTube](04-operacao/03-canal-do-youtube.md) |
| **Publicar uma versão** e saber como ela chega à máquina | [Pipelines](04-operacao/05-pipelines.md) → [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md) |
| **Operar** ou descobrir por que a live não entrou | [Runbook](04-operacao/04-runbook.md) → [Pontos de atenção](06-pontos-de-atencao.md) → [A jornada, seções "E se...?"](01-visao-geral/03-jornada-de-uma-transmissao.md#e-se) |
| **Saber até onde dá para confiar** | [O que foi testado](05-testes/01-o-que-foi-testado.md) → [Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md) → [Pontos de atenção](06-pontos-de-atencao.md) |

---

## Como as seções se ligam

```mermaid
flowchart TB
    VG["1 · Visão geral<br/>o quê e por quê"]
    FU["2 · Fundamentos<br/>as tecnologias, uma por página"]
    CO["3 · O código<br/>cada parte do programa, da imagem e dos plugins"]
    OP["4 · Operação<br/>montar, configurar, manter"]
    TE["5 · Testes<br/>o que foi provado e como"]
    PA["6 · Pontos de atenção<br/>riscos e limites"]
    PE["7 · Plano de estudo<br/>a ordem para aprender tudo"]

    VG --> FU
    VG --> CO
    FU --> CO
    CO --> OP
    CO --> TE
    OP --> PA
    TE --> PA
    PE -. "organiza a leitura de" .-> VG
    PE -.-> FU
    PE -.-> CO
    PE -.-> OP
    PE -.-> TE
    PE -.-> PA
```

A **visão geral** diz o que existe. Os **fundamentos** ensinam a tecnologia sem falar do projeto mais que o necessário. **O código** mostra como o projeto usa cada tecnologia, com os trechos reais. **Operação** e **testes** são o lado prático. **Pontos de atenção** junta o que pode dar errado. O **plano de estudo** costura tudo numa ordem.

---

## Mapa da wiki

### 1. Visão geral

| Página | Conteúdo |
|---|---|
| [O projeto](01-visao-geral/01-o-projeto.md) | O problema (transmitir sem operador, o atraso anti-ghosting), as decisões e os porquês, o que o projeto faz e não faz, o estado atual |
| [Arquitetura](01-visao-geral/02-arquitetura.md) | As peças e as fronteiras: repositórios, o que roda onde, os processos dentro do contêiner, protocolos, portas e arquivos |
| [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md) | Uma partida acompanhada passo a passo, com os horários do teste real, os estados da sessão e as seções "E se...?" |
| [Glossário](01-visao-geral/04-glossario.md) | Os termos de Linux, Docker, vídeo, Steam, SourceMod e do projeto, cada um apontando para a página que o explica |

### 2. Fundamentos

| Página | Assunto |
|---|---|
| [Contêineres e Docker](02-fundamentos/01-conteineres-e-docker.md) | Imagem, contêiner, volume, Compose; seccomp, AppArmor e user namespaces, que a Steam obrigou a entender |
| [Tela virtual, som e tela remota](02-fundamentos/02-tela-virtual-som-e-tela-remota.md) | Xvfb (uma tela sem monitor), PulseAudio (um som sem caixa) e VNC/noVNC (ver a tela pelo navegador) |
| [Placa de vídeo no contêiner](02-fundamentos/03-placa-de-video-no-conteiner.md) | Driver NVIDIA, NVIDIA Container Toolkit e o modo `legacy`, VirtualGL e NVENC |
| [Steam e o jogo no Linux](02-fundamentos/04-steam-e-o-jogo-no-linux.md) | O cliente da Steam, pressure-vessel, o Steam Linux Runtime 1.0 e por que um jogo de 32 bits dá trabalho |
| [ffmpeg, captura e segmentos](02-fundamentos/05-ffmpeg-captura-e-segmentos.md) | Entradas, codificadores, H.264, AAC, quadro-chave, MPEG-TS e o corte em segmentos |
| [RTMP, YouTube e OAuth](02-fundamentos/06-rtmp-youtube-e-oauth.md) | Como um vídeo chega ao YouTube, chave de stream × transmissão, a YouTube Data API v3, o refresh token (que mora no site) e o token de acesso |
| [SourceMod e SourcePawn](02-fundamentos/07-sourcemod-e-sourcepawn.md) | Plugins do servidor de jogo: forwards, timers, ConVars, natives, admins e imunidade |
| [Um worker em .NET](02-fundamentos/08-dotnet-worker.md) | Host genérico, `BackgroundService`, configuração por JSON e variáveis de ambiente, `TimeProvider`, processos filhos |

### 3. O código, parte por parte

| Página | Trecho |
|---|---|
| [Índice do código](03-codigo/README.md) | Mapa das pastas e das classes, e a ordem de leitura |
| [Inicialização e configuração](03-codigo/01-inicializacao-e-configuracao.md) | `Program.cs`, as classes de `Settings`, de onde vem cada valor |
| [Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md) | `HubClient` e `MatchDetector`: ler o plano de transmissão com a chave de transmissão, perguntar ao site quem está jogando e decidir, com histerese, se há uma partida; o endereço `host:porta`; o pedido do token de acesso |
| [Cliente do jogo](03-codigo/03-cliente-do-jogo.md) | `GameClient`: abrir o jogo, falar com ele pela porta de console, saber se o mapa já carregou (`GameState`), fechá-lo |
| [Captura](03-codigo/04-captura.md) | `CaptureEncoder` e `SegmentDirectory`: o `ffmpeg` que grava tela e som em segmentos |
| [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) | `SegmentQueue` e `DelayedPublisher`: a fila que segura cada segmento e o `ffmpeg` que envia |
| [Transmissões: YouTube e RTMP](03-codigo/06-transmissoes-youtube-e-rtmp.md) | `IBroadcastService`, `YouTubeBroadcastService` e `RtmpBroadcastService`: criar, mudar o título e a descrição, encerrar; e, desde a noite de 2026-12-25, `BroadcastAnnouncer`: perguntar ao YouTube se a transmissão já está no ar, pedir que ela possa tocar em outros sites e dizer ao site qual vídeo é |
| [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) | `StreamWorker` e `StreamDirector`: a máquina de estados que rege tudo |
| [Imagem e scripts](03-codigo/08-imagem-e-scripts.md) | `Dockerfile`, `entrypoint.sh`, `game.sh` (`stream-game`) e o Compose |
| [Plugin da câmera](03-codigo/09-plugin-stream-camera.md) | `l4d2_stream_camera`: espectador, escolha do jogador, foco no Tank, registro como caster e, desde a 1.4.0, a câmera atrás do jogador em terceira pessoa e o painel do ready-up escondido |
| [Conta de transmissão e imunidade](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) | `l4d2_broadcast_accounts`: ler a conta do site, a native, a imunidade 101, o bloqueio do `callvote Kick` e, desde a 1.2.0, a conta sempre nos espectadores e desconectada quando fica sozinha |
| [Plugins que ignoram a conta](03-codigo/11-plugins-que-ignoram-a-conta.md) | Fila, redirecionamento, AFK, confogl, troca de times e spechud: a conta "como se não existisse" |
| [Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md) | `BroadcastWriter` e `BroadcastJournal`: o título com a campanha e o placar, a descrição com as partidas da noite e o MVP, os limites do YouTube |
| [Addons e fontes](03-codigo/13-addons-e-fontes.md) | `WorkshopInstaller`, `FontInstaller`, `ChatFontInstaller` e `AddonWorker`: os addons da Workshop e as fontes que o programa instala sozinho, o addon que ele monta para aumentar a fonte do chat (2026-12-27), e o segundo arquivo de configurações de cada servidor (2026-12-25) |
| [A HUD da transmissão](03-codigo/14-hud-da-transmissao.md) | O placar e os jogadores desenhados em C# sobre o vídeo, com exemplos de cada situação (2026-12-30) |

### 4. Operação

| Página | Assunto |
|---|---|
| [Preparar a máquina](04-operacao/01-preparar-a-maquina.md) | Ubuntu Server, driver NVIDIA, Docker, NVIDIA Container Toolkit, acesso por SSH |
| [Primeira configuração](04-operacao/02-primeira-configuracao.md) | O `.env` de cada servidor, a chave de transmissão e as configurações no site, a tela remota, o login na Steam e a instalação do jogo |
| [Canal do YouTube](04-operacao/03-canal-do-youtube.md) | Ativar as lives e, feito de verdade em 2026-12-24, o projeto no Google Cloud, a tela de consentimento, o cliente OAuth e o refresh token; onde os três valores vão (no site); quanto custa (nada) |
| [Runbook](04-operacao/04-runbook.md) | Problemas conhecidos, como diagnosticar e o que fazer |
| [Pipelines](04-operacao/05-pipelines.md) | GitHub Actions: build e testes, a imagem no GHCR e a conferência do `.smx` |
| [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md) | Como a imagem nova chega à máquina desde 2026-12-25: a própria máquina a busca, a cada meia hora (desde 2026-12-31 por um temporizador dela, com um Compose próprio); por que o deploy saiu deste repositório, o que ainda depende dele, como atualizar à mão e, como história, o runner que este repositório teve |

### 5. Testes

| Página | Assunto |
|---|---|
| [O que foi testado](05-testes/01-o-que-foi-testado.md) | Os 370 testes unitários, os testes manuais, o que foi testado da ida das configurações para o site, o que a produção mostrou em 2026-12-24 e na primeira live de verdade, em 2026-12-25, o teste de produção com as correções (13:19 a 13:31 desse dia), o segundo teste de produção da tarde (15:22 a 15:36), as revisões de código desse dia, os addons e as fontes instalados pelo programa (a comparação dos addons visuais e o terceiro teste de produção, das 17:00 às 17:10), o vídeo da transmissão na página do servidor, o teste de produção da noite de 2026-12-25 (o vídeo na página, a incorporação, a mira e a tela preta) e a lista do que não foi testado |
| [Teste ponta a ponta](05-testes/02-teste-ponta-a-ponta.md) | O teste de 2026-12-23 na máquina real (montagem, medidas e resultado) e a segunda rodada, de 2026-12-24; como montar o mesmo teste hoje, com o plano de transmissão |

### 6. [Pontos de atenção](06-pontos-de-atencao.md)

Começa pela lista [O que falta para a primeira transmissão](06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão) (os passos, em ordem; os já feitos estão riscados; a primeira transmissão aconteceu em 2026-12-25). Depois, os riscos e limites ditos sem enfeite: o isolamento afrouxado do contêiner, a conta Steam e os segredos, a chave de transmissão que abre o canal, a ida das configurações para o site (publicada em 2026-12-24, com as chaves digitadas pelo dono na noite desse dia), o que ainda consegue tirar a conta do servidor, dependências frágeis, o runner próprio no repositório público (resolvido em 2026-12-25, quando o deploy saiu deste repositório) e o Compose que a máquina roda, que vinha da `main` daqui (até 2026-12-31), o que foi corrigido em 2026-12-24, os defeitos que a primeira live mostrou em 2026-12-25 (corrigidos e publicados no mesmo dia; vistos num teste de produção de um jogador, não numa partida inteira), o que continua aberto e o que observar em produção.

### 7. [Plano de estudo](07-plano-de-estudo.md)

Oito etapas, cada uma com objetivo, leitura, prática e teste de compreensão.

---

## Convenções desta wiki

- **Público:** quem programa bem em C#/.NET e está vendo o resto pela primeira vez. Tratamos você por "você", com frases curtas.
- **Topo de cada página:** título, linha de navegação (anterior · início · próximo), a marca `> Conferida contra o código em <data>.` e um resumo `> **Em uma frase:** ...`.
- **Código:** os trechos são **cópias do repositório**, com link relativo para o arquivo. Quando um trecho foi encurtado, aparece `// ...`.
- **Valores fictícios** (endereços, nomes de servidor, identificadores) são marcados com "(fictício)". Segredos, IPs, nomes de usuário, logins e senhas **nunca** aparecem: no lugar deles há `<...>`.
- **"Não testado"** quer dizer exatamente isso: o código existe, mas ninguém viu funcionar contra a coisa real. A wiki não promete o que não foi visto.
- **Siglas** vêm com o significado na primeira vez em cada página. Termos-chave ficam em **negrito**.
- **Diagramas** são Mermaid; rótulos com caracteres especiais vão entre aspas, para o GitHub renderizar.

Blocos usados nas páginas:

| Bloco | Para quê |
|---|---|
| 💡 **Analogia.** | Liga um conceito novo a algo conhecido, e diz onde a comparação deixa de valer |
| ⚠️ **Atenção.** | Uma armadilha, um limite ou algo fácil de entender errado |
| 🧪 **Experimente.** | Um comando que roda de verdade, para ver o comportamento com os próprios olhos |
| 📚 | Links para a documentação oficial |
| **E se...?** | O que acontece quando algo sai do caminho feliz |
| **Confusões comuns** | Pares de termos parecidos, com a diferença numa linha |
| ✅ **Autoavaliação** | Perguntas no fim da página, com a resposta escondida num `<details>` |

---

## Comandos essenciais

No computador de desenvolvimento, na raiz do repositório:

```bash
dotnet build                 # compila o programa e os testes
dotnet test                  # roda os 370 testes unitários
bash plugins/build.sh --check   # confere que o .smx versionado é o resultado do .sp (precisa do spcomp 1.12.0.7260)
```

Para ver o programa trabalhar sem o jogo, sem o site e sem o YouTube (um substituto no lugar de cada um):

```bash
cd tests/container
docker compose up --build
```

O jogo de mentira dessa montagem responde ao `status` e ao `getpos`, as duas perguntas que o programa fazia antes de ir ao ar (desde a noite de 2026-12-25 ele pergunta também `name` e espera a posição mudar, ou 1 minuto; com a posição fixa do jogo de mentira, a transmissão do teste só começaria depois desse minuto, e a montagem não foi rodada com a regra nova). Em 2026-12-24 ela foi rodada até `The capture was started.`; depois disso os jogadores, os tempos e o atraso dela foram para um plano de transmissão de mentira (`hub/api/broadcast/settings`), e assim ela ainda não foi rodada. Veja [O que foi testado](05-testes/01-o-que-foi-testado.md#nível-2-contêiner-com-substitutos).

Na máquina de transmissão, na pasta da instalação (`~/l4d2-match-stream`):

```bash
docker compose up -d servidor-1          # sobe (ou recria) o contêiner de um servidor de jogo
docker compose ps                        # quais contêineres estão de pé
docker compose logs -f servidor-1        # o log do programa, ao vivo
docker compose exec servidor-1 tail -n 50 /tmp/runtime-stream/game.log   # a saída do jogo
docker compose stop servidor-1           # para o contêiner (o login da Steam e o jogo ficam no volume)
```

> ⚠️ **Atenção.** `docker compose down -v` apaga os **volumes**, e com eles o login da Steam e os gigabytes do jogo. Para parar, use `stop` ou `down` sem `-v`.

Para trazer uma imagem nova à mão: `docker compose pull` e depois `docker compose up -d servidor-1`. O `up -d` recria o contêiner, o que encerra uma transmissão que está no ar. Veja [Atualizar à mão](04-operacao/06-deploy-por-pipeline.md#atualizar-à-mão).

O que cada linha do log quer dizer está em [A jornada de uma transmissão](01-visao-geral/03-jornada-de-uma-transmissao.md#o-que-aparece-no-log) e no [Runbook](04-operacao/04-runbook.md).

---

## Como manter esta wiki em dia

A wiki só vale enquanto bate com o código. A regra é simples: **mudou o código, muda a página no mesmo commit**, e a marca "Conferida contra o código em" do topo da página recebe a data nova.

| Se você mudar... | Reveja |
|---|---|
| `Sessions/StreamDirector.cs` ou `SessionState.cs` | [Diretor da sessão](03-codigo/07-diretor-da-sessao.md) e [A jornada](01-visao-geral/03-jornada-de-uma-transmissao.md) (passos, diagrama de estados, "E se...?") |
| `Matches/MatchDetector.cs`, `Hub/*` | [Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md) |
| `Game/GameClient.cs`, os argumentos do jogo em `deploy/docker/appsettings.json` | [Cliente do jogo](03-codigo/03-cliente-do-jogo.md) |
| `Capture/*`, `Publishing/*`, os argumentos do `ffmpeg` | [Captura](03-codigo/04-captura.md), [Atraso e publicação](03-codigo/05-atraso-e-publicacao.md) |
| `Broadcasts/YouTubeBroadcastService.cs`, `RtmpBroadcastService.cs`, `IBroadcastService.cs` | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md), [Canal do YouTube](04-operacao/03-canal-do-youtube.md) |
| `Broadcasts/BroadcastAnnouncer.cs`, `OnAirAsync` e `OffAirAsync` no `HubClient`, `Hub/Models/OnAirReport.cs` | [Transmissões](03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar), [Hub e detecção de partida](03-codigo/02-hub-e-deteccao-de-partida.md#as-duas-chamadas-do-vídeo-no-ar-onairasync-e-offairasync), [Diretor da sessão](03-codigo/07-diretor-da-sessao.md), a tabela de chamadas da [Arquitetura](01-visao-geral/02-arquitetura.md#quem-fala-com-quem), as linhas do log do [Runbook](04-operacao/04-runbook.md#as-linhas-do-log) e os itens 44 e 45 de [Pontos de atenção](06-pontos-de-atencao.md) |
| `Broadcasts/BroadcastWriter.cs`, `BroadcastJournal.cs`, os modelos de partida em `Hub/Models` | [Título e descrição da transmissão](03-codigo/12-titulo-e-descricao-da-transmissao.md), [Canal do YouTube](04-operacao/03-canal-do-youtube.md) |
| `Addons/*`, `Settings/AddonSettings.cs`, `AppConsts.Addons.cs`, `deploy/server.settings.env.example` | [Addons e fontes](03-codigo/13-addons-e-fontes.md), os itens 29 e 40 a 43 de [Pontos de atenção](06-pontos-de-atencao.md) e o [Runbook](04-operacao/04-runbook.md#acrescentar-ou-tirar-um-addon-da-transmissão). Um addon novo entra antes nos **Créditos** dos três READMEs |
| `Dockerfile`, `deploy/**` | [Imagem e scripts](03-codigo/08-imagem-e-scripts.md), [Arquitetura](01-visao-geral/02-arquitetura.md) (processos, portas, arquivos), [Primeira configuração](04-operacao/02-primeira-configuracao.md) |
| Um padrão em `Settings/*.cs` | [Inicialização e configuração](03-codigo/01-inicializacao-e-configuracao.md), os "Números que aparecem na wiki" do [Glossário](01-visao-geral/04-glossario.md#números-que-aparecem-na-wiki) e os [Dados rápidos](#dados-rápidos-do-projeto) |
| Um plugin (`.sp`) | A página dele em [O código](#3-o-código-parte-por-parte) e a versão nos [Dados rápidos](#dados-rápidos-do-projeto) |
| `.github/workflows/build.yml`, `plugins.yml` | [Pipelines](04-operacao/05-pipelines.md) |
| `deploy/docker-compose.yml` (o exemplo para outra máquina: desde 2026-12-31 a do projeto usa um Compose próprio, e uma mudança aqui tem de ser copiada à mão para lá) ou a seção "Atualização" dos `README` da raiz | [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md). O workflow de deploy, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados em 2026-12-25 |
| `tests/container/*` | [O que foi testado](05-testes/01-o-que-foi-testado.md) (nível 2) e as práticas do [Plano de estudo](07-plano-de-estudo.md) |
| Um teste unitário a mais ou a menos | A contagem em [O que foi testado](05-testes/01-o-que-foi-testado.md), no [Índice do código](03-codigo/README.md) e nos [Dados rápidos](#dados-rápidos-do-projeto) |
| Algo passou a ser testado (YouTube real, duas lives...) | [O que foi testado](05-testes/01-o-que-foi-testado.md), [Pontos de atenção](06-pontos-de-atencao.md) e o "Estado atual" de [O projeto](01-visao-geral/01-o-projeto.md#estado-atual) |

Outras regras:

- Um termo novo entra no [Glossário](01-visao-geral/04-glossario.md), em ordem alfabética, apontando para a página que o explica.
- Um problema novo encontrado em operação vira uma linha do [Runbook](04-operacao/04-runbook.md); se for um risco permanente, vira um item de [Pontos de atenção](06-pontos-de-atencao.md).
- Os arquivos são UTF-8 com fim de linha LF, e os nomes não têm acento.
- Mudança só na documentação não dispara a pipeline da imagem (`paths-ignore: ['**.md', 'plugins/**', 'wiki/**', 'branding/**', 'deploy/*.example']` em [`build.yml`](../.github/workflows/build.yml)).

---

## Dados rápidos do projeto

| Item | Valor |
|---|---|
| Objetivo | Transmitir no YouTube, sem operador, as partidas competitivas (versus, ZoneMod) de servidores de Left 4 Dead 2 |
| Requisito duro | A imagem chega ao público com **pelo menos 1 minuto** de atraso. O atraso se define no site, por servidor (60 a 900 s; vazio vale 60). O programa nunca aceita menos de 1 min nem mais de 15 |
| Programa | Worker em C# / **.NET 11** ([`src/L4D2MatchStream`](../src/L4D2MatchStream)), 102 arquivos `.cs`, cerca de 5.500 linhas (medidos em 2026-12-31 no código desta revisão, com a HUD da transmissão, que tem 32 arquivos e cerca de 1.900 linhas; eram 99 e cerca de 5.300 na `main` desse dia; 62 e cerca de 2.800 na noite de 2026-12-25; 62 e cerca de 2.750 antes das correções da incorporação; 60 e cerca de 2.600 antes do aviso do vídeo no ar; 52 e cerca de 2.200 antes do instalador de addons e de fontes) |
| Testes | **370** testes unitários (MSTest; 305 métodos, que o executor conta como 370 casos, em 27 classes) em [`tests/L4D2MatchStream.Tests`](../tests/L4D2MatchStream.Tests), medidos em 2027-01-02, com `dotnet test --configuration Release` (`Passed: 370`). Eram 359 (296 métodos) em 2027-01-01, 350 (292 métodos) em 2026-12-31, no código desta revisão, 296 na `main` desse dia, e 204 com o código da `main` no fim da noite de 2026-12-25. Eram 196 (`Passed: 196`) antes dos 8 da regra que espera o jogo desenhar a partida (pull requests #16 a #18), 191 antes dos 5 da revisão do pedido de incorporação (pull request #15), e 186 antes dos 5 das correções da incorporação, dessa noite (pull requests #12 a #14). Eram 143 antes dos 43 do pull request #11, publicado nessa noite: 23 do instalador de addons e de fontes, 1 do ajuste da regra de reentrada e 19 do aviso do vídeo no ar. Eram 128 antes da revisão de organização, que trouxe 11 e foi publicada na noite de 2026-12-24 (pull request #6, vindo da branch `feature/organization-review`); mais um veio da segunda revisão, no mesmo dia (140), mais dois vieram das correções de 2026-12-25, publicadas nesse mesmo dia (pull request #8; 142), e o mais novo veio da revisão de código da tarde desse dia |
| Imagem | `ghcr.io/altair-sossai/l4d2-match-stream` (Ubuntu 24.04; tags `latest`, `sha-<commit>`, `<versão>`). **Não tem o jogo nem conta** |
| Como roda | Um contêiner por servidor de jogo, cada um com a sua conta Steam, o seu volume, a sua **chave de transmissão** (a do site, no `.env`) e a sua **chave de stream** (a do YouTube, com o nome do servidor) |
| Configurações | Desde 2026-12-24 moram **no site**: ligar ou desligar, título, privacidade, jogadores, tempos e atraso na aba **Transmissão** de cada servidor de jogo; as três chaves do YouTube em **Administração > Configurações > Transmissões**. O `.env` ficou com a chave de transmissão, o endereço do site e o tipo de destino. O programa lê o plano de transmissão ao iniciar e a cada 1 min, e pede ao site um token de acesso (≈ 1 h) a cada vez que fala com o YouTube |
| Vídeo | Escolhido no site, por servidor de jogo, desde 2026-12-24: 720p ou 1080p, 30 ou 60 quadros por segundo, taxa de bits de 2000 a 20000 kbit/s ou automática. O padrão é **1080p a 60 quadros por segundo, 12000 kbit/s** (era 1280x720 a 6000 kbit/s, fixo na imagem). H.264 pela placa (`h264_nvenc`, `preset` `p6`) + AAC 48 kHz (160 kbit/s). A mudança foi publicada em 2026-12-24 (site v0.10.93, pull request #3). As medições estão em [Como a qualidade foi escolhida](02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24) |
| Atraso | Fila de segmentos MPEG-TS de 2 s em disco; publicados por um segundo `ffmpeg` sem recodificar (`-c copy`) |
| Detecção de partida | `GET /api/v1/servers/{publicId}` no site a cada 10 s; com os padrões do site, 4 jogadores humanos por 30 s liga (eram 6 até 2026-12-24), 5 min abaixo disso desliga. Desde 2026-12-27 os dois servidores de produção pedem 6, no campo do site. Com a transmissão desligada no site, nada começa. Desde 2026-12-25, um servidor que ainda não carregou o modo de partida (o campo `configuration` do estado ao vivo vazio) não conta como partida (publicado nesse dia e visto num teste de produção: com o servidor no jogo comum, o programa não abriu o jogo) |
| Título e descrição | Título `{campaign} {score} \| {server}` (até 100 caracteres), reescrito quando o site publica um resultado, com o mesmo atraso do vídeo; descrição com as partidas da noite, o placar, os times e o MVP (até 5000 caracteres). As partidas são lidas do site uma vez por minuto |
| Ritmo do programa | Um passo (*tick*) por segundo; jogo e captura conferidos a cada 15 s |
| Jogo | Aberto direto pelo script `stream-game` (Steam Linux Runtime 1.0 + VirtualGL), controlado pela porta de console `27999`. A transmissão só começa quando o mapa termina de carregar e o jogo desenha a partida (`status` + `getpos` + `name`: a conta ativa na lista de jogadores e a posição da câmera mudando; desde a noite de 2026-12-25) |
| Plugins deste repositório | `l4d2_stream_camera` 1.6.0 (616 linhas, doze ConVars) e, desde 2026-12-30, `l4d2_stream_hud` 1.3.1 (526 linhas, uma ConVar), que escreve o estado da partida no console da conta para a [HUD da transmissão](03-codigo/14-hud-da-transmissao.md); os dois compilados com o `spcomp64` 1.12.0.7260 do Linux. A 1.6.0 da câmera, de 2026-12-27, mostra um infectado sempre em terceira pessoa e muda três pontos do diretor; foi testada num servidor local com bots, sem a imagem. A 1.4.0 e a 1.5.0 são de 2026-12-25 e chegaram aos servidores de jogo na tarde desse dia (a 1.5.0 pelo pull request #9); o servidor de produção carregou a 1.5.0 (visto em `sm plugins list`). A 1.5.1, do mesmo dia, corrige três pontos achados numa revisão de código, e essas correções só foram testadas num servidor local. A 1.5.2, da noite desse dia (pull request #19), só registra a conta como caster 10 s depois de o jogo dela estar ativo: é a correção de raiz da transmissão preta de uma partida nova, e foi vista em produção em duas partidas novas seguidas. **Levar uma versão nova de um plugin aos servidores de jogo deixou de ser um passo manual em 2026-12-26**: o `deploy/azure-pipelines.yml` roda quando um `.smx` versionado muda na `main` e confere que cada `.smx` é o resultado do fonte, e o pipeline dos servidores de jogo, que o escuta, só começa quando a conferência passa e tira os plugins do commit conferido (com a conferência, o pipeline ainda não rodou). Conferir a versão no servidor continua com uma pessoa ([O que ainda é feito à mão](04-operacao/04-runbook.md#o-que-ainda-é-feito-à-mão)) |
| Addons e fontes | Desde 2026-12-25 (publicado à noite, pull request #11): o programa instala sozinho os addons da Workshop da Steam e as fontes de duas listas (`Stream:Addons:Workshop` e `Stream:Addons:Fonts`), ao iniciar e a cada 6 h, nunca com o jogo aberto. Em uso: o Left 4 Dead 2 HD REMASTERED 2.0, o Informal Skyboxes v2 [Quality4Dead] w/o Color Correction, o Bill The Insane Rat, o HD Smoother Loading Icon e o HD RNG Stuffed Animals (os três desde 2026-12-28) e o Ellis The Insane Rat (desde 2026-12-29), todos de outros autores e todos nos Créditos dos READMEs; nenhum está no repositório nem na imagem. A The Neutral Casting HUD e a fonte Highway Gothic saíram de uso em 2026-12-30, quando o programa passou a desenhar a HUD dele ([A HUD da transmissão](03-codigo/14-hud-da-transmissao.md)). Desde 2026-12-27 o programa também monta um addon próprio, a partir do jogo instalado, que aumenta a fonte do chat (`Stream:Addons:ChatFontPercent`, em `160` nos dois servidores de produção, visto numa transmissão de verdade na mesma noite). As listas ficam num segundo arquivo de cada servidor, o `servidor-N.settings.env`, que não tem segredo ([Addons e fontes](03-codigo/13-addons-e-fontes.md)) |
| Vídeo na página do servidor | Desde a noite de 2026-12-25 (pull requests #11 a #14, e o lado do site, publicados nessa noite; o #15, uma revisão do pedido de incorporação, entrou na `main` em seguida): enquanto a transmissão está no ar no YouTube, o programa diz ao site qual é o vídeo (`PUT /api/broadcast/on-air`, com a chave de transmissão, a cada 30 s na partida e a cada 20 s enquanto a fila esvazia) e, no fim, que ela acabou (`DELETE`). A partir da primeira resposta de que a transmissão está no ar, o programa pede ao YouTube que o vídeo possa tocar em outros sites (a cada anúncio, no máximo cinco vezes, até ele aceitar). O site mostra o vídeo na página ao vivo do servidor. **Visto em produção** nessa noite, com transmissões públicas de verdade: o painel apareceu e saiu sozinho, e a última transmissão tocou dentro da página sem ninguém mexer no YouTube Studio ([o registro](05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)). Mais tarde nessa noite, o pedido do #15 foi aceito pelo YouTube em mais duas transmissões, e o site v0.10.98 foi conferido num navegador: o vídeo toca, esconder e mostrar é lembrado, e uma transmissão privada não aparece na página |
| Transmissão preta de uma partida nova | **Corrigida na noite de 2026-12-25.** Numa partida nova, com o jogo aberto do zero, a transmissão saía inteira preta: a conta é mandada entrar de novo pelo sistema de casters, o jogo consta como ativo cerca de 15 s antes de desenhar, e os comandos de modo de vídeo enviados nesses segundos deixavam a imagem preta. A correção tem duas metades: o plugin `1.5.2` (pull request #19) e a regra do programa que espera a posição da câmera mudar (pull requests #16 a #18). Vista em produção em duas partidas novas seguidas, com um jogador ([Runbook, Caso 20](04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)) |
| Contêiner parado e iniciado de novo | **Corrigido na noite de 2026-12-25** (pull request #17): o mesmo contêiner, iniciado de novo, reiniciava sem parar, porque o servidor de som não subia com os arquivos da execução anterior. Com o script corrigido, voltou duas vezes em produção. Desligar e ligar a máquina com ele foi testado na mesma noite, às 23:29: o contêiner voltou sozinho ([Runbook, Caso 21](04-operacao/04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)) |
| Plugins vizinhos | `l4d2_broadcast_accounts` 1.2.1, `l4d2_shared_queue` 1.4.0, `l4d2_server_redirect` 1.3.0 (site); `l4d2_afk_to_spec` 1.3.1 e ajustes em `confoglcompmod`, `l4d2_fix_team_shuffle` e `spechud` (servidor). As versões são as de 2026-12-31, menos a do `l4d2_shared_queue`, de 2027-01-02 |
| Máquina usada | Notebook com placa NVIDIA GTX 1060 (6 GB), Ubuntu Server 24.04, driver NVIDIA 580, NVIDIA Container Toolkit 1.20 em modo `legacy` |
| Pipelines | GitHub Actions, dois workflows: **Build and publish** (testes + imagem) e **Plugins** (confere o `.smx`). Fora do GitHub, desde 2026-12-26, o `deploy/azure-pipelines.yml`: um pipeline do Azure que roda quando um `.smx` versionado muda na `main`, repete a conferência do **Plugins** e é escutado pelo deploy dos servidores de jogo, que só começa quando ela passa. O terceiro workflow, **Deploy to the homelab**, que levava a imagem à máquina num runner próprio (rodou pela primeira vez em 2026-12-24, com sucesso), foi apagado em 2026-12-25 |
| Atualização da máquina | Desde 2026-12-25 este repositório não atualiza nenhuma máquina: não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina. A própria máquina busca a imagem, a cada meia hora, e recria cada servidor que não está no ar. Até 2026-12-31 quem começava era um job agendado de um repositório privado do dono do projeto, e o script baixava também o `deploy/docker-compose.yml` do commit gravado no rótulo da imagem; desde então quem começa é um temporizador da máquina, e o Compose é o que a configuração dela escreve (testado num contêiner descartável, não visto na máquina). Em 2026-12-25 **o conjunto rodou de ponta a ponta**: depois do merge do pull request #10, a máquina baixou a imagem nova, trocou o Compose pelo do commit dela e recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`; mais tarde, uma execução agendada achou tudo em dia. O runner que este repositório tinha na máquina foi removido nesse dia. Na noite desse dia, com uma transmissão no ar, a atualização não trocou o contêiner e deixou para uma execução seguinte. Não visto: a máquina desligada na hora ([Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)) |
| Licenças | Programa: MIT. Plugins: GPL-3.0 |
| Testado de ponta a ponta | Em 2026-12-23, contra um servidor de jogo de teste e um servidor RTMP local: imagem chegou 63 s atrasada. Em 2026-12-24, segunda rodada: ≈ 64 s com 1 min de atraso, 93 s com os 90 s vindos de um site de mentira, o título com o placar (no log), os segredos fora do jogo, a chave de stream fora do log. As duas rodadas são de antes de as configurações irem para o site. Em 2026-12-25, **em produção e no YouTube de verdade**, com um jogador real: o caminho inteiro, da detecção ao encerramento ([O que foi testado](05-testes/01-o-que-foi-testado.md)) |
| YouTube | Em 2026-12-24: projeto no Google Cloud sem conta de faturamento (custo zero), app "Em produção", cliente OAuth e *refresh token* do canal criados e conferidos. No mesmo dia o destino dos três valores passou a ser o site, e não mais o `.env`; a mudança foi **publicada** nesse dia (site v0.10.92, imagem na máquina; a v0.10.96 do site trouxe depois os endereços `/youtube` e `/yt`, que levam ao canal salvo nas configurações), e à noite o dono do projeto digitou as três chaves no site e a chave de transmissão no `.env` da máquina: o site entrega um token (o pedido respondeu `200`). A **primeira transmissão de verdade** aconteceu na manhã de 2026-12-25: criar a transmissão, ligá-la à chave de stream, entrar no ar, mudar o título e encerrar funcionaram pela primeira vez contra o YouTube real, e a gravação (56 min) ficou no canal. Os passos até ela estão em [O que falta para a primeira transmissão](06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão). O app do Google e o canal foram revistos no navegador nesse dia ([a revisão](04-operacao/03-canal-do-youtube.md#revisão-do-app-do-google-e-do-canal-2026-12-24)); as lives do canal foram liberadas às 22:00 de 2026-12-24. Antes disso, entre 20:16 e 20:49, o programa rodou contra uma partida de verdade em produção e o YouTube recusou a criação 31 vezes (`403 livePermissionBlocked`): **nenhuma transmissão foi criada** ([O que a produção mostrou](05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). O arquivo da política de privacidade chegou à `main` no merge, e ninguém conferiu depois se o link abre |
| Reinício da máquina | Testado em 2026-12-25: a máquina foi desligada e ligada pelo dono, e tudo voltou sozinho (o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, os dois runners que a máquina tinha nesse momento ativos; o deste repositório foi removido depois, no mesmo dia). Às 23:29 desse dia ela foi reiniciada de novo, já com o script de início corrigido, e o contêiner voltou sozinho |
| Corrigido e publicado em 2026-12-25; visto em dois testes de produção de um jogador, não numa partida inteira | O que a primeira live mostrou: a imagem aos trancos (`+mat_queue_mode 0` nos argumentos de abertura do jogo), a conta de transmissão como sobrevivente no começo (o detector agora espera o modo de partida), a câmera em terceira pessoa olhando para o chão e o painel do ready-up por cima da imagem (plugin 1.4.0); e o jogo reaberto enquanto o YouTube recusava a transmissão, visto na noite de 2026-12-24 (o prazo de entrada é renovado). Tudo isso foi publicado em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`), e o plugin `1.4.0` chegou aos servidores de jogo à tarde, seguido da `1.5.0`. No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C. Num teste em produção, das 13:19 às 13:31, com um jogador de verdade: sem modo de partida o programa **não** abriu o jogo; com o ZoneMod carregado a transmissão abriu em cerca de 50 s; 53 a 60 imagens por segundo; a câmera em primeira e em terceira pessoa; o painel do ready-up escondido; fim sozinho. No segundo teste, das 15:22 às 15:36: de novo nada aberto sem modo de partida; 53,0 e 55,5 imagens novas por segundo no ready-up e 49,5 com a rodada em andamento; a câmera atrás do jogador em terceira pessoa; o painel escondido; a live em 1920x1080 na página do YouTube; fim sozinho ([o relato](05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). **Foram um jogador e alguns minutos de cada vez, não uma partida inteira:** o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver, e a correção do jogo reaberto foi vista só no teste unitário. Os detalhes estão em [O teste de produção com as correções](05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331) e em [Pontos de atenção](06-pontos-de-atencao.md) |
| Não testado | Uma partida inteira com 8 jogadores e os addons, e os addons em outros modos de partida; uma troca de mapa durante uma transmissão com a regra que espera o jogo desenhar a partida, e uma partida sem ninguém para assistir (o limite de 1 minuto só tem testes unitários); uma transmissão privada ou não listada de ponta a ponta, e o pedido feito na criação num canal com os recursos avançados já ativados; duas partidas cheias ao mesmo tempo, por horas (duas lives ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor), dois jogos e duas capturas em 1080p a 60 ao mesmo tempo; o YouTube recusando ou deixando de responder no meio de uma live; o placar no título depois do fim de um mapa e o conteúdo da descrição, no YouTube real (a live de 2026-12-25 mostrou o nome da campanha chegando ao título; do resto não há relato); uma queda de conexão durante uma live de verdade; 1080p no YouTube por uma partida inteira (no segundo teste em produção da tarde de 2026-12-25 a página do YouTube mostrou a live tocando em 1920x1080, por alguns minutos; os quadros por segundo e a taxa com que o vídeo saiu não foram conferidos); uma partida inteira com as correções de 2026-12-25 (o enquadramento do Tank com a câmera nova, as partes do mapa em terceira pessoa, a imagem dos cortes do diretor da câmera, fora um caso visto no segundo teste da tarde); as três correções do plugin da câmera 1.5.1 e a regra do jogo que só volta a um servidor com modo de partida, em produção; na atualização da máquina, a máquina desligada na hora; Wake on LAN, addons depois do registro como caster, uso por muitas horas |

## Os repositórios envolvidos

| Repositório | Papel | Onde entra nesta wiki |
|---|---|---|
| `l4d2-match-stream` (este) | O programa, a imagem do contêiner, o Compose, o plugin da câmera e as pipelines (que constroem e publicam; nenhuma toca numa máquina) | Todas as páginas |
| `l4d2-playstats-hub` | O site: guarda a **conta de transmissão** e as **configurações da transmissão** de cada servidor de jogo, as **chaves do YouTube** do canal, entrega ao programa o plano de transmissão e o token de acesso, responde o estado ao vivo e as partidas (de onde saem o placar e a descrição); traz também os plugins `l4d2_broadcast_accounts`, `l4d2_shared_queue` e `l4d2_server_redirect` | [Hub e detecção](03-codigo/02-hub-e-deteccao-de-partida.md), [Conta de transmissão](03-codigo/10-plugin-broadcast-accounts-e-imunidade.md), [Plugins que ignoram a conta](03-codigo/11-plugins-que-ignoram-a-conta.md) |
| `l4d2-zone-server` | A configuração dos servidores de jogo (ZoneMod): carrega os plugins nas listas dos modos de partida e traz os plugins ajustados para ignorar a conta | [Plugins que ignoram a conta](03-codigo/11-plugins-que-ignoram-a-conta.md) |
| Um repositório privado do dono do projeto | Desde 2026-12-25, é dele a automação que busca a imagem nova para a máquina; desde 2026-12-31, também o Compose que ela usa. Não faz parte deste projeto, e a wiki não o descreve além disso | [Deploy por pipeline](04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem) |

Como essas peças se encaixam está em [Arquitetura](01-visao-geral/02-arquitetura.md).

📚 [Docker](https://docs.docker.com/) · [ffmpeg](https://ffmpeg.org/documentation.html) · [SourceMod](https://wiki.alliedmods.net/Category:SourceMod_Documentation) · [.NET: Worker Services](https://learn.microsoft.com/pt-br/dotnet/core/extensions/workers) · [YouTube Live Streaming API](https://developers.google.com/youtube/v3/live/getting-started) · [Mermaid](https://mermaid.js.org/intro/)
