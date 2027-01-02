# O que foi testado

[← Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md) · [Início](../README.md) · Próximo: [Teste ponta a ponta →](02-teste-ponta-a-ponta.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** o projeto foi testado em quatro níveis, do mais barato ao mais real (testes unitários, contêiner com substitutos, servidor de jogo local, máquina real), e esta página diz o que cada nível prova, o resultado de cada parte, o que a produção mostrou (a primeira transmissão de verdade foi em 2026-12-25, e as correções que ela motivou passaram por dois testes em produção na tarde do mesmo dia, cada um com um jogador e por alguns minutos; um terceiro, no fim da tarde, viu os addons da transmissão; e um teste de produção à noite, com transmissões públicas, viu o vídeo na página do servidor; em 2027-01-01, uma live de teste viu o YouTube encerrar uma transmissão sem vídeo e o programa seguir em outra) e, com a mesma clareza, o que **ainda não foi testado**.

Um projeto como este não cabe num `dotnet test`. O programa depende de um jogo, de uma placa de vídeo, da Steam, de um site e do YouTube. A saída foi testar em camadas: em cada nível, uma parte a mais deixa de ser de mentira.

```mermaid
flowchart TB
    N1["1. Testes unitários<br/>370 testes, cerca de 15 segundos, em qualquer máquina<br/>tudo em volta do programa é falso"]
    N2["2. Contêiner com substitutos<br/>a imagem de verdade; jogo, site e YouTube de mentira<br/>qualquer máquina com Docker"]
    N3["3. Servidor de jogo local<br/>os plugins de verdade, com bots e com a conta real"]
    N4["4. Máquina real<br/>Steam, jogo, placa, captura e atraso de verdade<br/>só o site e o YouTube são substitutos"]
    N1 --> N2 --> N3 --> N4
    N4 -.-> P["Fora dos níveis: produção<br/>2026-12-25: a primeira live de verdade no YouTube,<br/>com um jogador, 56 minutos<br/>à tarde, dois testes com as correções:<br/>um jogador, alguns minutos cada<br/>2026-12-26: duas lives ao mesmo tempo,<br/>um jogador em cada servidor"]
    P -.-> X["Ainda não testado:<br/>muitas horas, times cheios no ar do começo ao fim,<br/>uma partida inteira com as correções,<br/>o deploy novo com um servidor no ar"]
```

O que é de verdade em cada nível:

| Peça | 1. Unitários | 2. Contêiner com substitutos | 3. Servidor de jogo local | 4. Máquina real |
|---|---|---|---|---|
| Regras do programa (.NET) | De verdade, classe a classe | De verdade, inteiro | — | De verdade, inteiro |
| Site | Objeto falso | Arquivos JSON servidos por HTTP | — | Arquivo JSON servido por HTTP |
| Jogo | Objeto falso | Uma janela de engrenagens | Jogo de verdade | Jogo de verdade |
| Tela, som, `ffmpeg` | Objeto falso | De verdade (codificando no processador) | — | De verdade (codificando na placa) |
| Destino do vídeo | Objeto falso | Servidor RTMP local | — | Servidor RTMP local |
| Steam e placa de vídeo | — | Desligadas | — | De verdade |
| Plugins SourceMod | — | — | De verdade | De verdade |
| YouTube | Só as requisições, conferidas | — | — | — |

A última linha é o resumo da lacuna: **em nenhum nível o programa falou com o YouTube de verdade**. Fora desses níveis, em 2026-12-24, a configuração do Google foi feita à mão e o *refresh token* do canal foi conferido lendo o canal pela API ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)); isso prova as credenciais, não o programa. E, na noite do mesmo dia, **em produção**, o programa chamou o YouTube pela primeira vez, com uma partida de verdade no servidor: o YouTube recusou a criação da transmissão, porque as lives do canal ainda estavam bloqueadas, e nenhuma transmissão foi criada ([O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)). **O caminho que dá certo foi visto na manhã de 2026-12-25**, também em produção: a primeira transmissão de verdade foi criada, ligada à chave de stream, entrou no ar, teve o título mudado e foi encerrada pelo programa ([O que a produção mostrou em 2026-12-25](#o-que-a-produção-mostrou-em-2026-12-25)). Foi **uma** live, com **um** jogador; ela também mostrou cinco defeitos. As correções foram publicadas no mesmo dia (o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina, revisão `61830e7`) e passaram por um teste em produção, das 13:19 às 13:31, com um jogador ([O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331)). Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade. Um segundo teste, das 15:22 às 15:36, também com um jogador, rodou com a imagem que a própria máquina buscou (revisão `651a247`) e mostrou a live a 1920x1080 no YouTube ([O segundo teste de produção da tarde](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)).

**As execuções registradas dos níveis 2 e 4 são de antes de as configurações irem para o site.** Em 2026-12-23 e na manhã de 2026-12-24 os jogadores, os tempos e o atraso eram configurações do programa. Com o **plano de transmissão** lido do site e o **token de acesso** pedido ao site, o que foi testado e o que não foi está em [A mudança das configurações para o site](#a-mudança-das-configurações-para-o-site-2026-12-24).

> 💡 **Analogia.** É como testar um carro: primeiro cada peça na bancada, depois o motor num cavalete, depois o carro numa pista fechada. A analogia deixa de valer no fim: na "estrada de verdade" o carro só deu a primeira volta. Uma live pública no YouTube aconteceu em 2026-12-25, com um jogador e 56 minutos; uma noite inteira de jogos, com os times cheios, ainda não foi percorrida.

---

## Nível 1: testes unitários

Projeto: [`tests/L4D2MatchStream.Tests`](../../tests/L4D2MatchStream.Tests/), com **370 testes** em 27 classes, medidos em 2027-01-02 (são 305 métodos de teste, que o executor conta como 370 casos; eram 359, em 296 métodos, em 2027-01-01; eram 350, em 292 métodos, em 2026-12-31, no código desta revisão; eram 296 na `main` desse dia; eram 204 em 16 classes no fim da noite de 2026-12-25; eram 196 antes das três correções da regra que diz se o jogo já está dentro do mapa, dos pull requests #16, #17 e #18, da noite de 2026-12-25, que trouxeram 3, 3 e 2, todos em `GameClientTests`; eram 191 antes da revisão do pedido de incorporação, do pull request #15, que trouxe 5; eram 186 antes das correções da incorporação, dos pull requests #12 a #14, que trouxeram 5; eram 167 em 15 classes antes do aviso do vídeo no ar, da noite de 2026-12-25, que trouxe 19 e uma classe nova; eram 143 em 13 classes antes do instalador de addons e de fontes, de 2026-12-25, que trouxe 23 em duas classes novas, e do ajuste da regra de reentrada, que trouxe 1; esses 43 foram publicados na noite de 2026-12-25, pelo pull request #11; eram 42 em 5 classes em 2026-12-23, 90 antes de as configurações irem para o site, 114 antes da pausa depois de uma criação recusada, 115 antes da qualidade do vídeo configurável, 125 com ela e 128 com os comandos de início; 11 vieram com a revisão de organização e 1 com a segunda revisão, que veio logo depois dela; as duas estão publicadas desde a noite de 2026-12-24, pelo pull request #6, e levaram o total a 140; 2 são de 2026-12-25, das correções que a primeira live motivou, e foram publicados no mesmo dia, pelo pull request #8; o mais novo, do mesmo dia, veio da [revisão de código da tarde](#as-revisões-de-código-da-tarde-e-as-correções)). O framework é o MSTest (`[TestClass]`, `[TestMethod]`).

> 📌 **De onde vem o 370.** Em 2027-01-02, com os testes dos espectadores e do envio menor da HUD, `dotnet test --configuration Release` terminou em `Passed!  - Failed: 0, Passed: 370, Skipped: 0, Total: 370`, num computador com Windows (16 s). Em 2027-01-01, com os testes do limite de transmissões por partida, que o site passou a dizer, o mesmo comando tinha terminado em `Passed!  - Failed: 0, Passed: 359, Skipped: 0, Total: 359`, num computador com Windows (10 s). Em 2026-12-31, com o código desta revisão, o mesmo comando tinha terminado em `Passed!  - Failed: 0, Passed: 350, Skipped: 0, Total: 350`, em duas execuções (12 s e 14 s). A contagem **no código dos testes** (cada `[TestMethod]`, e cada `[DataRow]` como um caso) dá o mesmo número, classe por classe. No Linux da pipeline esse código ainda não rodou. O histórico: a última execução copiada inteira para esta página é de 2026-12-24, com o código da qualidade do vídeo, e terminou em `Passed!  - Failed: 0, Passed: 125, Skipped: 0, Total: 125`. Antes da publicação, `dotnet test -c Release` mostrou `Passed: 167` em 2026-12-25; na noite desse dia, com o aviso do vídeo no ar, `dotnet test` mostrou `Passed: 186`; com o código da `main` depois do pull request #15, `Passed: 196`; e, depois dos pull requests #16, #17 e #18, os números registrados foram 199, 202 e 204 (tinha mostrado `Passed: 140` em 2026-12-24, e `Passed: 142` em 2026-12-25, antes do teste da revisão da tarde, que fez 143). O resto dessas saídas não foi copiado para cá.

| Classe | Testes | O que cobre |
|---|---|---|
| `MatchDetectorTests` | 13 | Quando uma partida começa e quando acaba: jogadores suficientes pelo tempo de espera, bots não contam, servidor offline, jogadores que saem e voltam a tempo, site que para de responder. Novos com o plano: transmissão desligada no site não é partida; desligada com uma partida no ar, a partida acaba depois da espera; sem plano não há partida; os jogadores necessários e as esperas são os do plano. O décimo terceiro é de 2026-12-25: um servidor que ainda não carregou o modo de partida não tem partida, mesmo com 8 humanos (`AServerThatHasNotLoadedItsMatchModeHasNoMatch`) |
| `StreamDirectorTests` | 71 | A máquina de estados da sessão inteira, do "nada começa sem partida" ao "uma partida nova ganha uma transmissão nova". São 61 métodos e 71 casos em 2027-01-01 (eram 58 e 68 em 2026-12-31, e 49 e 59 até esta revisão). Os dois de 2027-01-01 são do limite de três transmissões por partida: `AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast` e `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain`. Os nove desta revisão: seis da transmissão que o YouTube encerra no meio da partida, seguida de outra (`ABroadcastYouTubeEndedInTheMiddleOfTheMatchIsFollowedByANewOne` e os cinco que cercam o caso), e três da parada que falha ([a lista](../03-codigo/07-diretor-da-sessao.md#testes-do-módulo)). Quatro são de 2026-12-25. O da noite: o site é avisado do vídeo no ar até tudo o que foi capturado ser enviado (`TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent`). O da revisão da tarde: um jogo que saiu de um servidor sem modo de partida só é mandado entrar de novo quando o modo volta (`AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack`). O do ajuste dessa regra: um jogo que saiu do servidor entra de novo enquanto o site não responde (`AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`). O das correções da primeira live: um jogo que já entrou no servidor não é aberto de novo enquanto a transmissão é recusada, nem quando um mapa carrega no meio das recusas (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`); três de 2026-12-24 são do vídeo: o jogo e a captura usam o vídeo do plano, um plano sem vídeo usa o das configurações, e um vídeo mudado no site espera a próxima transmissão; outro do mesmo dia prova que uma transmissão que falha ao ser criada só é tentada de novo depois de uma pausa de 1 minuto; dois deles rodam com vários valores (`[DataRow]`): 8 endereços que não são `host:porta` (o oitavo, de 2026-12-24, começa por hífen) e 4 atrasos do plano (60 e 300 ficam como estão, 5 vira 60, 100000 vira 900). Novos em 2026-12-24: esperar o mapa carregar, os comandos antes da captura e de novo a cada mapa, não mandar reconectar um jogo que só está carregando, uma transmissão só mesmo quando a captura falha ao iniciar, o YouTube que recusa encerrar (até 2026-12-24 havia também "o YouTube que demora a encerrar"; saiu quando a demora passou a chegar ao diretor como uma recusa, e o caso foi para `YouTubeBroadcastServiceTests`). Três são dos comandos de início (`StartCommands`): vão antes dos comandos de conexão, com o vídeo da transmissão; uma vez só enquanto o mesmo jogo está aberto; e de novo para um jogo que foi aberto de novo. Novos com o plano: nada começa enquanto o site não entrega um plano, um plano que chega depois inicia a partida que já está acontecendo, o plano só é pedido de novo depois do intervalo, o servidor perguntado é o do plano, um plano que não pôde ser lido mantém o anterior, a transmissão desligada no site encerra a que está no ar, o título segue o molde do plano, a live é criada com a privacidade e o servidor do plano |
| `SegmentQueueTests` | 6 | A regra do atraso: o arquivo mais novo ainda está sendo escrito, um segmento é segurado pelo atraso inteiro, o atraso conta de quando o segmento ficou completo, um arquivo só é aceito uma vez |
| `DelayedPublisherTests` | 5 | Um segmento que não pode ser enviado é deixado de fora e o publicador segue (com um `ffmpeg` que não existe); quando a primeira imagem foi capturada; e a posição depois de uma queda, contada pelo vídeo enviado. Dois são desta revisão, com um script no lugar do `ffmpeg`: a chave de stream escondida no que o programa de envio diz (`TheKeyOfTheStreamIsHiddenInWhatTheSenderSays`) e a parada de que se desiste (`AStopThatIsGivenUpClosesTheStreamAndTheNextOneStillEnds`) ([Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md#testes-do-módulo)) |
| `HubClientTests` | 21 | Ler o estado ao vivo do site, a lista de partidas do servidor e uma partida com os times, o placar e os prêmios; site que não conhece o servidor, que não responde ou que responde outra coisa viram "sem servidor" ou "sem partidas". Novos com o plano: o plano é pedido **com a chave** e lido inteiro; chave recusada, plano sem todos os campos e site fora do ar viram "sem plano"; o acesso ao YouTube é pedido com a chave; o que qualquer um pode ler é pedido **sem** a chave; um site que recusa não dá acesso ao YouTube (um método, três respostas: 401, 409 e 502). Novos com o vídeo: o vídeo do plano é lido, e o plano de um site que não escolhe o vídeo vem sem ele. Eram 16 métodos. A revisão de organização não mudou nenhum: só trocou as constantes da classe por `Plans.Server` e `Plans.Site`. Na noite de 2026-12-25, vieram três, do aviso do vídeo no ar, e são 19 métodos: o vídeo no ar é dito com a chave (`TheVideoOnTheAirIsToldWithTheKey`), o fim da transmissão é dito com a chave (`TheEndOfTheBroadcastIsToldWithTheKey`), e um site que não pode ser alcançado não interrompe o aviso (`ASiteThatCannotBeReachedDoesNotStopTheReportOfTheBroadcast`) |
| `BroadcastPlanTests` | 9 | Quantas transmissões uma partida pode ter (o número do site fica entre 1 e 10, e é três quando o site não diz; um método com seis casos, de 2027-01-01) e de onde sai o vídeo de uma transmissão: o do plano vem antes do das configurações; um plano sem vídeo usa o das configurações; um vídeo fora dos limites é trazido de volta para eles (`APictureOutsideTheLimitsIsBroughtBackToThem`, de 2026-12-24). Classe nova de 2026-12-24 |
| `VideoFormatTests` | 3 | A troca dos marcadores nos argumentos: o tamanho, os quadros por segundo e a taxa de bits entram nos seus lugares; a folga (`{videoBuffer}`) é dois segundos da taxa; um argumento sem marcador fica como está. Classe nova de 2026-12-24 |
| `GameClientTests` | 17 | Os três estados do jogo, contra um console de mentira (um socket TCP local) que, desde a noite de 2026-12-25, responde uma história de várias verificações: sem console e fora de um servidor é `Offline`; no servidor e sem posição é `Loading`; um jogo mandado entrar de novo é `Loading` enquanto responde a posição antiga; só a linha da própria conta na lista de jogadores conta; sem essa linha, vale a posição; a primeira verificação que vê o jogo ativo só guarda a posição; `Playing` vem quando a posição muda, ou depois de 1 minuto; e um jogo que carrega de novo, que volta com outro número na lista ou que saiu do servidor espera a posição mudar de novo. Eram 4 até a tarde de 2026-12-25 e 12 nessa noite; dos 17 de 2026-12-31, quatro são desta revisão: três de uma linha de chat que imita uma resposta do console e um do jogo iniciado sem as configurações deste programa ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#testes-do-módulo)) |
| `BroadcastWriterTests` | 8 | O **texto** do título e da descrição: o título segue o molde do plano, campanha e servidor enquanto nenhum mapa terminou, o placar do jogo que está no ar, o placar do jogo anterior fora do título, quem jogou, o MVP e o endereço das estatísticas, o jogo sem prêmios, as partidas mais antigas virando uma linha, e o que o YouTube recusa (`<` e `>`) |
| `BroadcastJournalTests` | 8 | **Quando** o título muda: as partidas lidas são as do servidor do plano, o placar chega tão atrasado quanto o vídeo, nada é lido nem enviado de novo sem mudança, um jogo que acabou antes da transmissão fica de fora, uma mudança recusada é enviada de novo, o site fora do ar não apaga o que já foi lido, e o fim envia o que se sabe sem esperar |
| `YouTubeBroadcastServiceTests` | 36 | As **requisições** ao YouTube: usar a chave de stream do canal que tem o nome do servidor, criar uma com esse nome quando não há, a privacidade do plano, o token de acesso **do site** em cada chamada, não pedir nada ao YouTube quando o site não dá o acesso, criar a transmissão com título e descrição, mudar os dois na transmissão que está no ar, não mudar uma transmissão que não é do YouTube, encerrar, dizer o que o YouTube respondeu num erro. Os dois mais novos (2026-12-24): uma resposta que demora demais e uma resposta que não dá para ler falham **como uma recusa** (`HttpRequestException`). O décimo terceiro, da segunda revisão do mesmo dia, prova o outro lado: um pedido cancelado pelo próprio programa continua sendo um cancelamento (`ARequestCancelledByTheProgramStaysACancellation`). Na noite de 2026-12-25, vieram três métodos e seis casos, da pergunta "a transmissão já está no ar?": só `live` conta como no ar (`ABroadcastIsLiveOnlyWhenYouTubePlaysIt`, um método, quatro respostas: `live`, `liveStarting`, `ready` e `complete`), uma transmissão que o YouTube não conhece não está no ar, e uma que não é do YouTube não é perguntada. Na mesma noite, mais cinco, do pedido para o vídeo tocar em outros sites: o vídeo é liberado com o que o canal escolheu para ele (a privacidade, a licença e as estatísticas públicas voltam como foram lidas), uma resposta que deixa o vídeo fora dos outros sites é uma recusa, um vídeo sem a privacidade não é mudado, um vídeo que o YouTube não conhece não é mudado, e a transmissão é criada sem pedir a incorporação (`TheBroadcastIsCreatedWithoutAskingForEmbedding`). Eram 21 métodos e 24 casos nessa noite. Em 2026-12-31 são 27 métodos e 36 casos: um método é de 2026-12-29 (quando o vídeo começou) e cinco são desta revisão. A pergunta do estado passou a ter oito respostas num método só (`YouTubeSaysHowFarTheBroadcastWent`, no lugar do `ABroadcastIsLiveOnlyWhenYouTubePlaysIt`); o fim apaga a transmissão que nunca entrou no ar, deixa como está a que o YouTube já encerrou e nunca apaga uma que pode estar no ar; e a transmissão que não pôde ser ligada à chave de stream é apagada, com a falha da ligação chegando a quem chamou mesmo quando o apagar também falha ([a lista](../03-codigo/06-transmissoes-youtube-e-rtmp.md#youtubebroadcastservicetests--27-testes-36-casos)) |
| `StreamWorkerTests` | 2 | Uma transmissão que o YouTube recusa criar é tentada de novo, em vez de derrubar o programa (`ABroadcastThatYouTubeRefusesToCreateIsTriedAgain`; até 2026-12-24 o teste era o da demora, `...TakesTooLongToCreate...`). O segundo é desta revisão: parar o serviço fecha o que está aberto e encerra a transmissão no ar (`StoppingTheServiceClosesWhatIsOpenAndEndsTheBroadcastOnAir`) |
| `HubSettingsTests` | 8 | A chave só vai para um endereço que a esconde: um método, oito endereços. `https` passa; `http` só passa nesta máquina (`localhost`, `127.0.0.1`); `ftp://localhost`, vazio e texto que não é endereço não passam. O teste não tem `AllowHttp`: desde a segunda revisão de 2026-12-24 a regra só olha o endereço, e a liberação para testes é lida pelo `Program.cs`, que não tem teste unitário. Classe nova de 2026-12-24 |

| `WorkshopInstallerTests` | 16 | Os addons da Workshop, contra um servidor HTTP de mentira e uma pasta temporária de verdade: o pedido à Steam e o download; o addon em dia que não é baixado de novo; o atualizado que é; o que saiu da lista é removido e o copiado à mão fica; a lista vazia; o download com outro tamanho ou que falha deixa o addon instalado; sem resposta da Steam nada muda; o item que a Steam não entrega (um método, quatro respostas); o item que não é número; a pasta do jogo que ainda não existe. São 13 métodos: o décimo terceiro, desta revisão, é o do download que passa do tamanho que a Steam informou e é interrompido (`ADownloadThatGoesPastTheSizeSteamGaveIsStoppedAndTheInstalledAddonStays`). Classe nova de 2026-12-25 ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#testes-do-módulo)) |
| `FontInstallerTests` | 9 | As fontes: de um `.zip` só saem os arquivos de fonte, sem as pastas dele; um endereço de arquivo de fonte é salvo com o nome; um endereço já instalado não é baixado de novo; um que falhou é tentado de novo; um endereço que não é `https` nunca é pedido (um método, dois endereços); um endereço sem fonte não instala nada; sem lista, nada é pedido nem criado. São 8 métodos: o oitavo, desta revisão, é o do `.zip` cujas fontes ocupam mais espaço do que o limite (`AnArchiveWhoseFontsTakeMoreRoomThanTheyAreGivenIsNotInstalled`). Classe nova de 2026-12-25 |
| `BroadcastAnnouncerTests` | 22 | O aviso do vídeo no ar, com o site, o YouTube e o relógio falsos: o site não é avisado enquanto o YouTube não toca a transmissão; é avisado do vídeo quando toca, e de novo a cada anúncio enquanto ela dura; uma transmissão no ar continua no ar quando o YouTube para de responder; uma de que o YouTube não diz nada não está no ar; uma sem vídeo do YouTube não é avisada; fechar avisa o site de que a transmissão saiu do ar; fechar uma que nunca foi ao ar não avisa nada; a transmissão seguinte é perguntada de novo. Cinco são do pedido de incorporação: o YouTube é pedido uma vez quando a transmissão entra no ar; o site é avisado do vídeo mesmo quando o YouTube recusa; depois de uma recusa o pedido volta no anúncio seguinte, até o YouTube aceitar; ele não é repetido para sempre (cinco tentativas); e a transmissão seguinte ganha o aviso e o pedido dela. Eram 14 nessa noite; vieram três em 2026-12-29 (em que segundo do vídeo está cada momento da partida) e cinco nesta revisão: uma transmissão no ar é perguntada de novo uma vez por minuto, a que o YouTube encerrou sozinho acabou (`ABroadcastYouTubeEndedByItselfIsOver`), a que está no ar não acabou só porque o YouTube parou de responder, a seguinte não acabou porque a anterior acabou, e o começo do vídeo é guardado quando o YouTube para de dizê-lo. Classe nova da noite de 2026-12-25 ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncertests--22-testes)) |

As onze classes que vieram depois da noite de 2026-12-25:

| Classe | Testes | O que cobre |
|---|---|---|
| `ChatFontInstallerTests` | 17 | A fonte maior do chat: o addon montado a partir do arquivo do próprio jogo, refeito quando o percentual muda e removido no tamanho do jogo, e os casos em que nada é montado. São 13 métodos; o décimo terceiro, desta revisão, tem três linhas de dados (`ASchemeWithASizeNoSchemeHasBuildsNothing`). Classe nova de 2026-12-27 ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#testes-do-módulo)) |
| `AddonWorkerTests` | 1 | Nada é baixado enquanto o jogo está aberto (`NothingIsDownloadedWhileTheGameIsOpen`). Classe nova desta revisão |
| `CaptureEncoderTests` | 6 | O `CaptureEncoder` de verdade, com um script no lugar do `ffmpeg` e uma pasta temporária: a captura que não grava nada, a que fechou e a que foi parada não estão capturando; a que é iniciada de novo grava outra leva de segmentos; e a HUD sai da captura seguinte quando a anterior não gravou nada com ela. Classe nova desta revisão ([Captura](../03-codigo/04-captura.md#testes-do-módulo)) |
| `ProcessExtensionsTests` | 3 | Esperar um programa fechar: o que fecha a tempo é deixado fechar, o que demora é fechado à força, e também quando quem esperava desiste. Classe nova desta revisão |
| `HudReaderTests` | 41 | A leitura das linhas que o plugin da HUD escreve no `console.log`: um conjunto inteiro, as linhas de um plugin mais antigo, o que os jogadores escrevem no chat fica de fora, um conjunto cortado no meio recomeça, o Tank de um bot além de um time cheio. Oito são de 2027-01-02: os espectadores na ordem da fila, só as linhas que mudaram, os tempos que continuam contando, e o que acontece quando um conjunto ou uma linha se perde. São 24 métodos; dois são desta revisão: a linha que começa pelo nome de um jogador é ignorada e só um dos infectados é dito como o próximo Tank (três linhas de dados cada). Classe nova de 2026-12-30 ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)) |
| `HudImageTests` | 25 | O desenho da HUD em cada situação (primeiro tempo, Tank, sobreviventes caídos ou na última vida, o final, o *ready-up*). As imagens ficam em `artifacts/hud`, para uma pessoa olhar: o teste só diz que todas as linhas da cena foram lidas e que a imagem foi desenhada. Classe nova de 2026-12-30 |
| `BroadcastHudTests` | 9 | A HUD ligada ao arquivo do jogo: deixa uma imagem do tamanho certo antes de a captura começar, não faz nada quando está desligada, espera o fim de uma linha que ainda está sendo escrita, só desenha quando algo mudou e segue o arquivo novo de um jogo aberto de novo. Classe nova de 2026-12-30 |
| `HudClockTests` | 5 | Os tempos entre duas leituras: cada segundo aparece por um segundo inteiro, a contagem desce sem leitura nova e para numa pausa. Classe nova de 2026-12-30 |
| `HudHealthBarTests` | 5 | A cor da barra de vida vem da vida que não some: um método, cinco linhas de dados. Classe nova de 2026-12-30 |
| `HudFrameTests` | 3 | As duas faixas da HUD, em cima e embaixo, e onde a captura as põe (dois métodos; um com dois tamanhos de tela). Classe nova de 2026-12-30 |
| `HudPainterTests` | 1 | As fontes só são carregadas para o primeiro desenho. Classe nova desta revisão |

A conta: 13 + 71 + 6 + 5 + 21 + 9 + 3 + 17 + 8 + 8 + 36 + 2 + 8 + 16 + 9 + 22 = 254 nas 16 classes das duas primeiras tabelas, e 17 + 1 + 6 + 3 + 41 + 25 + 9 + 5 + 5 + 3 + 1 = 116 nas 11 da terceira: **370**. Na noite de 2026-12-25, a conta das 16 era 13 + 59 + 6 + 1 + 21 + 3 + 3 + 12 + 8 + 8 + 24 + 1 + 8 + 15 + 8 + 14 = 204.

> 📌 **2026-12-29, publicado na revisão `d017291`.** Cinco testes novos dizem em que segundo do vídeo está cada momento da partida ([a conta](../03-codigo/06-transmissoes-youtube-e-rtmp.md#onde-o-vídeo-está-num-momento-da-partida)): três em `BroadcastAnnouncerTests` (`TheSiteIsToldWhereTheVideoIsAtAMomentOfTheMatch`, `WithoutTheStartOfTheVideoTheSiteIsStillToldAndYouTubeIsAskedAgain`, `TheStartOfTheVideoIsAskedAgainForTheNextBroadcast`), um em `YouTubeBroadcastServiceTests` (`YouTubeSaysWhenTheVideoStarted`) e um em `DelayedPublisherTests` (`ThePublisherSaysWhenWhatItSendsWasCaptured`). O projeto inteiro, com os que entraram depois da conta acima, mostrou `Passed: 224`. **Não testado:** uma live de verdade.

> 📌 **2026-12-29, publicado na revisão `f380979`: o tempo de uma queda do envio sai da conta.** Um teste novo (`AStreamOpenedAgainGoesOnFromWhatWasSentAndNotFromTheClock`), e o projeto inteiro mostrou `Passed: 225`. Também foi provado com o `ffmpeg` de verdade e um destino RTMP local, com a captura parada por 8 s e com o destino fora por 8 s: a conta ficou a menos de 0,2 s do que o destino recebeu ([os números](../03-codigo/05-atraso-e-publicacao.md#quanto-vídeo-foi-enviado)). O `ffmpeg` 6.1.1 do contêiner responde ao `-progress` do mesmo jeito. **Não testado:** uma queda numa live de verdade.

Os dois testes de 2026-12-25, de perto:

| Teste | Classe | O que monta | O que afirma |
|---|---|---|---|
| `AServerThatHasNotLoadedItsMatchModeHasNoMatch` | `MatchDetectorTests` | Um servidor online com 8 humanos e **sem** modo de partida (`Servers.LiveWithoutMatchMode(8)`), observado duas vezes, com um minuto entre uma e outra | O detector continua sem partida. É a regra que impede o programa de entrar num servidor que ainda é o jogo puro ([o defeito](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live)) |
| `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` | `StreamDirectorTests` | O jogo entra no servidor e o serviço de transmissão falso recusa a criação quatro vezes, uma a cada pausa de `BroadcastRetryInterval` (mais de 3 minutos ao todo); depois o jogo passa a "carregando um mapa" | O jogo não foi fechado (`Stops` = 0), foi aberto uma vez só e o diretor continua em `Starting`. É o defeito visto em produção na noite de 2026-12-24 ([adiante](#o-que-a-produção-mostrou-em-2026-12-24)) |

Para o primeiro existir, o servidor falso dos testes ganhou um modo de partida: `Servers.Live(...)` agora preenche `Configuration` com `"ZoneMod"`, e `Servers.LiveWithoutMatchMode(humans)` devolve o mesmo servidor sem ele.

Os nomes dos testes são frases. Alguns, de `StreamDirectorTests`:

```text
NothingStartsWithoutAMatch
TheBroadcastWaitsForTheGameToJoinTheServer
TheBroadcastWaitsForTheGameToFinishLoadingTheMap
TheConnectedCommandsAreSentBeforeTheCaptureStarts
AGameThatLoadsAnotherMapIsNotToldToJoinAgain
ACaptureThatFailsToStartDoesNotCreateAnotherBroadcast
TheBroadcastGoesOnAfterTheMatchUntilEverythingCapturedWasSent
ABroadcastThatYouTubeRefusesToEndDoesNotHoldTheNextOne
NothingStartsWhileTheSiteGivesNoPlan
APlanThatCannotBeReadKeepsTheLastOne
ABroadcastTurnedOffOnTheSiteEndsTheOneOnAir
```

### Como um teste do diretor funciona

O diretor conversa com cinco coisas de fora: o site, o jogo, a captura, o publicador e o serviço de transmissão. Cada uma é uma interface, e os testes entregam **objetos falsos** que só anotam o que foi pedido (pasta `Fakes`). O relógio também é falso: o `FakeTimeProvider` só anda quando o teste manda.

```csharp
[TestMethod]
public async Task TheBroadcastWaitsForTheGameToJoinTheServer()
{
    var scenario = new DirectorScenario();

    scenario.MatchStarts();

    await scenario.RunAsync(TimeSpan.FromMinutes(1));

    Assert.AreEqual(SessionState.Starting, scenario.Director.State);
    Assert.IsEmpty(scenario.Broadcasts.Titles);
    Assert.AreEqual(0, scenario.Encoder.Starts);
}
```

| Linha | O que faz |
|---|---|
| `new DirectorScenario()` | Monta um diretor com os cinco objetos falsos e o relógio falso. O site falso já nasce com um plano de transmissão: ligada, 6 jogadores, esperas de 0 s, atraso de 1 min |
| `scenario.MatchStarts()` | O site falso passa a dizer que há 8 jogadores humanos, num servidor com o modo de partida carregado (`Servers.Live(8, 0, ServerState.Online)`) |
| `scenario.RunAsync(TimeSpan.FromMinutes(1))` | Chama o diretor 60 vezes, avançando o relógio 1 s a cada vez. **Um minuto de transmissão roda em milissegundos** |
| Os três `Assert` | O jogo falso nunca "entrou no servidor", então o diretor continua esperando: nenhuma transmissão criada, nenhuma captura iniciada |

**Os planos falsos.** O arquivo [`Fakes/Plans.cs`](../../tests/L4D2MatchStream.Tests/Fakes/Plans.cs) fabrica os planos dos testes:

| Fábrica | Para quê | O que fixa |
|---|---|---|
| `Plans.Of(title, privacy, delayInSeconds)` | Testes do diretor, do texto e do YouTube | Transmissão ligada, 6 jogadores, esperas de 0 s. O teste escolhe o molde do título, a privacidade e o atraso |
| `Plans.Filming(width, height, framesPerSecond, bitrateInKbps)` | Testes do vídeo (2026-12-24) | Transmissão ligada, 6 jogadores, esperas de 0 s, molde padrão, pública, atraso de 60 s. O teste escolhe o tamanho, os quadros por segundo e a taxa de bits. É a única fábrica que traz vídeo: nas outras, o diretor usa o das configurações do cenário (1280x720, 60, 6000) |
| `Plans.Detecting(enabled, minimumPlayers, startAfterSeconds, stopAfterSeconds)` | Testes do detector | Molde padrão, pública, atraso de 60 s. O teste escolhe se está ligada, os jogadores e as esperas |

O servidor de todos eles é `competitive-1` (`Plans.Server`). O [`FakeHubClient`](../../tests/L4D2MatchStream.Tests/Fakes/FakeHubClient.cs) entrega o plano e o token que o teste puser nele, conta quantas vezes cada um foi pedido (`PlanReads`, `TokenReads`) e anota **sobre qual servidor** cada pergunta foi feita (`LiveAsked`, `MatchesAsked`). É assim que um teste afirma "o servidor perguntado é o do plano".

### Como rodar

```bash
dotnet test
```

Só uma classe:

```bash
dotnet test --filter "FullyQualifiedName~StreamDirectorTests"
```

Como a pipeline roda:

```bash
dotnet restore
dotnet build --no-restore --configuration Release
dotnet test --no-build --configuration Release
```

### O que eles **não** provam

| Não provam | Por quê |
|---|---|
| Que o `ffmpeg` captura e envia | `CaptureEncoder` e `DelayedPublisher` iniciam processos de verdade; nos testes do diretor são trocados por objetos falsos. Os testes próprios dos dois põem no lugar do `ffmpeg` um script, outro programa ou um caminho que não existe: nenhum roda o `ffmpeg` de verdade |
| Que o jogo de verdade responde como o teste supõe | Nos testes do diretor, `GameClient` é trocado por um objeto falso. Os `GameClientTests` usam um console de mentira, com respostas escritas no próprio teste. Que o jogo real responde assim foi visto na máquina real ([segunda rodada](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)) |
| Que o YouTube aceita as requisições | O teste confere o que foi **enviado** a um manipulador HTTP falso, com respostas escritas no próprio teste. Vale também para a mudança de título e descrição. Que o YouTube de verdade as aceita foi visto fora dos testes, em produção, em 2026-12-25 ([O que a produção mostrou em 2026-12-25](#o-que-a-produção-mostrou-em-2026-12-25)) |
| Que o site responde as partidas no formato esperado | Os `HubClientTests` leem JSON escrito no próprio teste. O site de verdade não participou |
| Que o site entrega o plano e o token de acesso | Nos testes do programa, as respostas também são do próprio teste. O lado do site tem testes no repositório dele (`BroadcastProgramTests`), e a leitura do plano foi vista com o programa de verdade contra um site local. O pedido do token com as chaves de verdade só foi visto fora dos testes: em produção, na noite de 2026-12-24, respondeu `200` ([adiante](#a-mudança-das-configurações-para-o-site-2026-12-24) e [O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)) |
| O limite de tamanho da resposta do site (1 MB) | Não há teste para ele; é configuração do cliente HTTP |
| Que o jogo abre no tamanho pedido e que o `ffmpeg` aceita a linha montada | Os testes do vídeo conferem **qual** `VideoFormat` chega ao jogo e à captura falsos, e o texto dos argumentos. As linhas de comando foram rodadas à mão no contêiner de teste ([as medições](#a-qualidade-do-vídeo-2026-12-24)). O caminho inteiro pelo programa, com uma partida real, rodou em produção em 2026-12-25, na primeira live; com que tamanho e com que taxa o vídeo saiu **não foi relatado**. No segundo teste em produção da tarde desse dia, a página de exibição do YouTube mostrou a live tocando em 1920x1080, por alguns minutos ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)); a taxa não foi registrada |
| Que o site informa o modo de partida do servidor | O teste novo do detector usa um servidor falso com ou sem `Configuration`, e os `HubClientTests` leem um JSON com `"configuration": "ZoneMod v2.9.2b"` escrito no próprio teste. Que o site de verdade informa o modo foi visto fora dos testes, em produção, em 2026-12-25: com o servidor ainda no jogo comum o programa não abriu o jogo, e com o ZoneMod carregado a transmissão abriu ([O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| Que o YouTube responde `live` quando a transmissão vai ao ar, e que o site aceita o aviso do vídeo | Nos testes do anunciador o YouTube e o site são objetos falsos; nos do serviço do YouTube e do `HubClient`, as respostas são do próprio teste. Nem a pergunta nem o aviso foram feitos a um serviço de verdade ([O vídeo da transmissão na página do servidor](#o-vídeo-da-transmissão-na-página-do-servidor-2026-12-25-noite)) |
| Que o YouTube apaga uma transmissão que nunca entrou no ar, e que responde `complete` quando encerra uma sozinho | Os testes desta revisão conferem o que foi **enviado** e leem respostas escritas no próprio teste. Os dois só foram vistos no YouTube de verdade depois, na [live de teste de 2027-01-01](#a-live-de-teste-de-2027-01-01) |
| Os scripts, a imagem e os plugins | Não são código .NET |

---

## Nível 2: contêiner com substitutos

Pasta: [`tests/container`](../../tests/container/). É um teste **manual**: a pipeline constrói a imagem, mas não roda este teste.

A ideia: rodar **a imagem de verdade**, com o entrypoint, a tela virtual, o som e o `ffmpeg` de verdade, trocando só o que exige conta, placa ou internet.

**Rodado de novo em 2026-12-24, com o programa de hoje.** Desde essa data o programa só vai ao ar quando o `getpos` dá uma posição ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#por-que-hostname-não-basta)), e o jogo de mentira passou a responder também a essa pergunta. Na execução, o "jogo" foi iniciado e, 15 s depois, o log trouxe `The broadcast "Dark Carnival | Container test" started. It reaches the viewers 00:01:00 late.`, seguido de `The capture was started.` A execução foi parada aí: o fluxo RTMP **não foi conferido** nessa data. O envio com atraso e o fim da partida, neste nível, são resultados de 2026-12-23.

> ⚠️ **Atenção: a montagem mudou depois dessa execução.** Em 2026-12-24, mais tarde, os jogadores, as esperas e o atraso saíram do `appsettings.json` do teste e foram para um **plano de transmissão de mentira**, que o site de mentira passou a servir. As seções abaixo descrevem os arquivos **como estão hoje**; com eles, este nível **ainda não foi rodado**.

> ⚠️ **Atenção.** O site de mentira só tem o plano e o arquivo de `api/v1/servers/...`: ele **não serve as partidas**. Neste nível o título nunca ganha placar (fica `Dark Carnival | Container test`), e a descrição nunca ganha os jogos. Essa parte foi vista na máquina real, com outro site de mentira ([Teste ponta a ponta](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24)).

| De verdade na produção | Substituto no teste |
|---|---|
| O site (L4D2 PlayStats Hub) | Um servidor HTTP mínimo que entrega dois arquivos JSON: o plano de transmissão e o estado ao vivo |
| O Left 4 Dead 2 | Uma janela de engrenagens girando, mais um script que finge a porta de console |
| O YouTube | Um servidor RTMP local |
| A placa (NVENC, VirtualGL) | Codificação no processador (`libx264`) |

### Os três serviços do Compose

```yaml
services:
  rtmp:
    image: bluenviron/mediamtx:latest
    ports:
      - "127.0.0.1:1936:1935"

  hub:
    image: busybox:latest
    # The test changes the live state of the server by copying a fixture over it, so each start begins from the one with a match.
    command: ["sh", "-c", "mkdir -p /www/api/v1/servers && cp /fixtures/playing.json /www/api/v1/servers/servidor-test && chmod 666 /www/api/v1/servers/servidor-test && exec httpd -f -p 8080 -h /www"]
    volumes:
      - ./hub:/www
      - ./fixtures:/fixtures:ro

  stream:
    build: ../..
    image: l4d2-match-stream:test
    depends_on:
      - rtmp
      - hub
    environment:
      STREAM_STEAM: "0"
      STREAM_GPU: "0"
      TZ: ${TZ:-UTC}
    volumes:
      - ./appsettings.json:/etc/match-stream/appsettings.json:ro
      - ./stand-in-game.py:/opt/stand-in/game.py:ro
```

| Serviço | O que é | Detalhes |
|---|---|---|
| `rtmp` | O MediaMTX, um servidor de mídia que aceita RTMP | Faz o papel do YouTube. A porta 1935 do contêiner sai na **1936** da máquina, para você assistir de fora do contêiner. Desde 2026-12-24 ela é publicada só em `127.0.0.1`: esse servidor não pede senha, e antes ficava aberto em todas as interfaces de rede da máquina do teste |
| `hub` | O `httpd` do BusyBox, um servidor HTTP de poucas linhas | Serve a pasta `./hub`. Antes de servir, o `command` cria a pasta `api/v1/servers` e copia `fixtures/playing.json` para o arquivo `api/v1/servers/servidor-test` (com permissão de escrita para todos, porque quem o cria é o root do contêiner e o teste o sobrescreve de fora), **sem extensão**: o caminho do arquivo é igual ao caminho da API de verdade, então o programa não percebe a diferença. O `exec` troca o shell pelo `httpd`, que passa a ser o processo do contêiner. A pasta `./hub` é montada **com escrita** (o contêiner cria o arquivo nela) e a `./fixtures`, só para leitura (`:ro`). Até 2026-12-24 o arquivo vinha pronto no repositório e a pasta era montada só para leitura |
| `stream` | A imagem deste repositório, construída na hora (`build: ../..`) | `STREAM_STEAM=0` não inicia a Steam; `STREAM_GPU=0` não usa o VirtualGL. Dois arquivos são montados **por cima** dos da imagem: as configurações e o jogo de mentira |

Dentro da rede do Compose cada serviço é alcançado pelo nome: por isso as configurações do teste apontam para `http://hub:8080` e `rtmp://rtmp:1935/...`. O endereço do site é `http` e não é desta máquina (`hub` é outro contêiner): o programa só o aceita porque o `appsettings.json` do teste traz `"AllowHttp": true` ([a regra do https](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)).

### O site de mentira

O site de mentira responde às duas perguntas do programa, cada uma com um arquivo.

**A primeira, o plano de transmissão**, é o arquivo [`hub/api/broadcast/settings`](../../tests/container/hub/api/broadcast/settings):

```json
{ "server": "servidor-test", "enabled": true, "title": "{campaign} {score} | {server}", "privacy": "Public", "minimumPlayers": 4, "startAfterSeconds": 5, "stopAfterSeconds": 20, "delayInSeconds": 60 }
```

O servidor de arquivos **não confere chave nenhuma**: a chave de transmissão do teste (`servidor-test:container-test`, no `appsettings.json`) é um texto qualquer no formato certo. Também não existe o caminho `api/broadcast/youtube-token`: com `Kind = Rtmp`, o programa nunca pede o token.

**A segunda, quem está jogando.** Dois arquivos em `fixtures/` dizem "há partida" e "não há partida". O `playing.json`:

```json
{
  "server": { "publicId": "servidor-test", "name": "Container test", "address": "127.0.0.1:27015", "state": "Online", "map": "c2m1_highway", "campaign": "Dark Carnival", "configuration": "ZoneMod v2.9.2b", "maxPlayers": 30, "players": 4 },
  "survivors": [
    { "name": "One", "isBot": false, "isAdmin": false },
    { "name": "Two", "isBot": false, "isAdmin": false },
    { "name": "Three", "isBot": false, "isAdmin": false },
    { "name": "Four", "isBot": false, "isAdmin": false }
  ],
  "infected": [],
  "spectators": []
}
```

O campo `"configuration"` entrou em 2026-12-25. É o modo de partida que o servidor carregou, e desde essa data o detector só conta uma partida quando ele vem preenchido ([Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md)). Sem ele, o "há partida" deste arquivo deixaria de ser partida para o programa. O `empty.json` não tem o campo, e não precisa: ele já diz que não há jogadores. Com o arquivo assim, este nível **não foi rodado**.

O arquivo que o `hub` serve, `hub/api/v1/servers/servidor-test`, **não está no git** (desde 2026-12-24; o `.gitignore` o deixa de fora): o serviço `hub` o cria a cada início, como uma cópia do `playing.json`. "Encerrar a partida" é copiar o `empty.json` por cima dele: o programa lê o arquivo de novo a cada 5 s. Na próxima subida o teste começa outra vez com uma partida, e o repositório não fica com um arquivo alterado, que era o que acontecia quando o arquivo era versionado.

### O jogo de mentira

[`stand-in-game.py`](../../tests/container/stand-in-game.py), inteiro:

```python
import socket
import subprocess
import sys

port = int(sys.argv[1])
gears = subprocess.Popen(["glxgears", "-geometry", "1280x720"])

server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
server.bind(("127.0.0.1", port))
server.listen()

while True:
    connection, _ = server.accept()

    with connection:
        commands = connection.recv(4096).decode()

        if "quit" in commands:
            break

        if "status" in commands:
            connection.sendall(b"hostname: stand-in\n")

        if "getpos" in commands:
            connection.sendall(b"setpos 100.000000 200.000000 300.000000;setang 0.000000 90.000000 0.000000\n")

gears.terminate()
```

| Trecho | O que imita |
|---|---|
| `glxgears -geometry 1280x720` | A **imagem** do jogo: uma janela de 1280x720, com algo se mexendo para a captura ter o que gravar. Era o tamanho da tela inteira até 2026-12-24; hoje a tela da imagem tem 1920x1080 e a captura do teste lê só esse retângulo |
| O socket em `127.0.0.1:<porta>` | A **porta de console** do jogo (`-netconport`) |
| Responder `hostname: stand-in` ao `status` | É o que o programa procura para concluir "o jogo está num servidor": a palavra `hostname:`. Até 2026-12-23 isso bastava para ir ao ar |
| Responder `setpos 100.000000 200.000000 300.000000;setang ...` ao `getpos` | A outra metade, desde 2026-12-24: uma linha `setpos` com uma posição **diferente de zero** é o que diz "o mapa terminou de carregar". Sem ela o programa ficaria em "carregando" e nunca iria ao ar. Os números são fixos e não significam nada; só não podem ser zero |
| Sair no `quit` e fechar as engrenagens | O jogo fechando |

As configurações do teste ligam os pontos: `Executable` é `python3`, os argumentos são o script e `{consolePort}`, e `ProcessName` é `glxgears`, o processo que o programa procura para saber se "o jogo" está aberto.

### O que as configurações do teste mudam

| O quê | Em produção | No teste | Por quê |
|---|---|---|---|
| Codificador | `h264_nvenc` (placa) | `libx264 -preset veryfast` (processador) | Roda em qualquer máquina |
| Tamanho do vídeo | O do site: `{width}x{height}` (1920x1080 no padrão) | 1280x720, fixo no arquivo | O teste não usa os marcadores de vídeo. **Não foi rodado** desde que a tela da imagem passou a 1920x1080 |
| Quadros por segundo | Os do site (60 no padrão), `-g 120` | 30, `-g 60 -keyint_min 60 -sc_threshold 0` | Mais leve; o quadro-chave continua a cada 2 s |
| Filtro de vídeo | — | `drawtext` com `captured %{localtime...}` | **Escreve no vídeo a hora em que cada quadro foi capturado.** Comparar com o relógio da parede mostra o atraso |
| Chave de transmissão | A gerada no site, no `.env` | `servidor-test:container-test`, no `appsettings.json` | Ninguém a confere |
| Jogadores mínimos | 4 (no site; eram 6 até 2026-12-24) | 4 (no plano de mentira) | O `playing.json` tem 4 |
| Esperas | 30 s para começar, 5 min para acabar (no site) | 5 s e 20 s (no plano de mentira) | Para o teste não demorar |
| Destino | YouTube | `Rtmp`, `rtmp://rtmp:1935/live/servidor-test` | — |
| Atraso | 60 s (no site) | 60 s (no plano de mentira) | Igual: é o que se quer medir |

As três primeiras linhas, a chave e o destino ficam no `appsettings.json` do teste. Os jogadores, as esperas e o atraso **não são mais configuração do programa**: para mudá-los, edite o arquivo do plano (o programa o lê de novo a cada minuto).

> 📌 **Nota.** Neste arquivo a entrada de **som** vem antes da de **vídeo**, as duas com `-thread_queue_size 1024`, como nas configurações da imagem ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md)). Foi com o jogo de verdade e o som dele que a ordem inversa se mostrou um problema. As engrenagens não fazem som.

### Como rodar

```bash
cd tests/container
docker compose up --build
```

Em outro terminal, assista (precisa do `ffplay`, que vem com o `ffmpeg`):

```bash
ffplay rtmp://localhost:1936/live/servidor-test
```

A imagem só aparece cerca de um minuto depois de a captura começar: é o atraso funcionando. Para encerrar a "partida" e ver a transmissão continuar até a fila esvaziar:

```bash
cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

Ao terminar, derrube tudo. O arquivo trocado não precisa ser devolvido: ele não está no git, e a próxima subida o recria com uma partida (até 2026-12-24 era preciso copiar o `playing.json` de volta, para o repositório não ficar com um arquivo alterado). Para a partida "voltar" sem derrubar nada, o `cp` do `playing.json` continua valendo:

```bash
cp fixtures/playing.json hub/api/v1/servers/servidor-test
docker compose down
```

### O que este nível prova, e o que não prova

| Prova | Não prova |
|---|---|
| A imagem constrói e inicia: tela virtual, servidor de som | A Steam e o login |
| O programa lê o site por HTTP e detecta a partida | O jogo de verdade abrindo e entrando num servidor |
| — | A chave de transmissão sendo conferida e o token de acesso: o site de mentira aceita qualquer chave e não tem o caminho do token |
| O programa abre "o jogo" e fala com ele pela porta de console | A placa: NVENC e VirtualGL |
| O `ffmpeg` captura tela e som dentro do contêiner e corta em segmentos | Os plugins |
| O atraso de um minuto e o envio por RTMP | O YouTube |
| O fim da partida: a transmissão segue até a fila esvaziar | — |

Tudo o que a coluna "Prova" lista foi visto com o programa de 2026-12-23. Com o de hoje, a execução de 2026-12-24 foi até o começo da captura: a imagem, a leitura do site, a detecção da partida, "o jogo" aberto e respondendo às duas perguntas, a transmissão criada e a captura iniciada. O envio com atraso e o fim da partida não foram repetidos neste nível nessa data; com o programa de hoje, foram vistos na máquina real (nível 4).

Uma coisa este nível não prova nem de um jeito nem de outro: o jogo de mentira responde uma posição desde a primeira pergunta, então a **espera pelo carregamento do mapa** não é exercitada aqui. Ela tem testes unitários e foi vista com o jogo de verdade.

---

## Nível 3: servidor de jogo local

Plugin de SourceMod não tem teste unitário neste projeto. O que a pipeline garante é só que o `.smx` do repositório é o resultado de compilar o `.sp` do repositório ([Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)). O comportamento foi conferido **em jogo**, num servidor de Left 4 Dead 2 local.

| O que | Como | Resultado |
|---|---|---|
| Câmera: manter nos espectadores, trocar de jogador | Servidor local com bots | Funcionou |
| Câmera 1.2.0: foco no Tank | Servidor local em ZoneMod, em 2026-12-24, um jogador real como conta de transmissão, sobreviventes de bot e um Tank de bot | Antes do Tank a câmera estava num sobrevivente. Entre 3 e 5,7 s depois de pedir o Tank ela estava nele, em terceira pessoa, e ficou até 24 s; aos 27 s estava de novo num sobrevivente. Nos 90 s seguintes, com o Tank vivo, voltou a ele três vezes, sempre em terceira pessoa, intercalando com um sobrevivente. 2 s depois de o Tank morrer estava num sobrevivente. Uma imagem tirada do jogo mostra o Tank por trás, com o painel de espectador |
| Câmera 1.3.0: sem o comando `!cam` | Servidor local, em 2026-12-24, um jogador real como conta de transmissão, sobreviventes de bot e um Tank de bot; primeiro sem modo de partida, depois em ZoneMod | `sm_cam` no console do servidor e `!cam coach` no chat de um jogador responderam "Unknown command" e a câmera seguiu no sorteio; `stream_camera_requests` não existe mais. A conta, colocada nos sobreviventes, voltou aos espectadores ao carregar os plugins. A câmera trocou de sobrevivente sozinha a cada 20 a 27 s, em primeira e terceira pessoa. Em ZoneMod a conta foi registrada como caster e reconectada uma vez; a câmera foi para o Tank, em terceira pessoa, 4,6 s depois de ele ser pedido, ficou até 24 s e voltou a um sobrevivente. Sem modo de partida a câmera não foi para o Tank (continuou num sobrevivente), o que não foi investigado; o teste da 1.2.0 também foi em ZoneMod. Nenhum erro do plugin no registro do SourceMod |
| Câmera 1.4.0: a câmera fica atrás do jogador em terceira pessoa | Servidor local com bots, em 2026-12-25, um jogador real como conta de transmissão; primeiro no jogo puro, depois em ZoneMod | A câmera ficou atrás do jogador observado, na inclinação configurada (`stream_camera_third_person_pitch`, 10 graus por padrão). Fora deste nível: a 1.4.0 chegou aos servidores de jogo na tarde de 2026-12-25, e no teste em produção desse dia, com um jogador, a câmera foi vista em primeira e em terceira pessoa ([o teste](#o-teste-de-produção-com-as-correções-1319-a-1331)). O enquadramento do Tank continua por ver numa partida de verdade |
| Câmera 1.4.0: o painel do *ready-up* escondido da conta | O mesmo servidor, em ZoneMod, durante o *ready-up* | Com `stream_camera_hide_ready_panel 0` o painel apareceu na tela da conta; com `1` (o padrão), sumiu. Fora deste nível: no teste em produção de 2026-12-25 o painel ficou escondido ([o teste](#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| Câmera 1.4.0: partes do mapa que faltariam em terceira pessoa | O mesmo servidor, em 2026-12-25: bots atravessando o primeiro mapa de Dark Carnival, o motel incluído, com a câmera em terceira pessoa atrás do jogador. 50 pares de capturas de tela com o jogo pausado: em cada par, uma com o jogo escondendo as áreas como sempre e outra com todas as áreas desenhadas (`r_portalsopenall 1`) | Nenhuma diferença em nenhum dos 50 pares. O defeito visto na live **não foi reproduzido** com a câmera nova ([item 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) |
| Câmera 1.5.0: o diretor, que leva a câmera para a ação | Segundo servidor local, em 2026-12-25, só com bots e sem o jogo aberto: uma cópia de teste do plugin registrou cada decisão da câmera. As regras, onze cenários de jogo e duas sessões longas | Todas as regras passaram. A câmera foi para o agarrado ou o caído em terceira pessoa, para o infectado que ataca em primeira, ficou no Tank e voltou ao revezamento quando a ação acabou; nas sessões longas, 7,7 e 8,1 cortes por minuto. Nenhum erro no SourceMod. A imagem não foi vista. Detalhes em [O diretor da câmera](#o-diretor-da-câmera-2026-12-25). Fora deste nível: a 1.5.0 chegou aos servidores de jogo em 2026-12-25 (pull request #9) e o servidor de produção a carregou (visto em `sm plugins list`); o diretor com jogadores de verdade **não foi conferido** |
| Câmera 1.6.0: um infectado sempre em terceira pessoa | Servidor local, em 2026-12-27, só com bots e sem o jogo aberto: uma cópia de teste da `1.6.0` e outra da `1.5.2`, com as mesmas mudanças de teste, registraram cada decisão da câmera nos mesmos cenários | Na `1.6.0`, todo plano num infectado saiu em terceira pessoa, no revezamento e nos cortes para a ação; na `1.5.2`, em primeira, fora o Tank. Os sobreviventes seguiram a chance configurada nas duas. Nenhum erro no SourceMod. A imagem não foi vista. Detalhes em [Os infectados em terceira pessoa](#os-infectados-em-terceira-pessoa-2026-12-27) |
| Câmera: registro como caster e reconexão | Servidor local em ZoneMod, com a conta de transmissão real entrando a partir do contêiner | Funcionou. O carregamento dos addons depois da reconexão **não foi testado** neste nível; foi visto em produção em 2026-12-25 ([o terceiro teste da tarde](#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)) |
| Imunidade: a entrada de admin | `sm_who` com a conta real conectada | Mostra `Broadcast account`, acesso `none` |
| Imunidade: `sm_kick` e `sm_ban` | Admin com as flags de kick e ban e imunidade 50 | "You cannot target this player" |
| Imunidade: `sm_votekick` e `sm_voteban` | Em 2026-12-24, admin com os direitos de kick, ban e votação e imunidade 50 | "You cannot target this player" |
| Imunidade: `sm_kickspecs` | Rodado por um admin | A conta continuou no servidor |
| Imunidade: `callvote Kick` | Em 2026-12-24, com o plugin carregado | A votação de kick do jogo **não começou**. O registro não diz se quem a segurou foi o bloqueio do plugin ou o `sv_vote_issue_kick_allowed 0` desses servidores |
| Conta conectada numa virada de rodada e numa troca de mapa | Em 2026-12-24: `sm_forcestart` e `changelevel` | A conta continuou conectada como espectadora, sem reconectar, com a câmera nos jogadores |

Os detalhes de cada caso de imunidade estão em [Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#o-que-acontece-em-cada-caso).

**Em 2026-12-24, o `l4d2_broadcast_accounts` 1.2.0.** Com a conta de transmissão real entrando a partir do contêiner e um segundo cliente real como jogador:

| O que se queria ver | Como | Resultado |
|---|---|---|
| Sempre espectadora: movida por um plugin | Um plugin moveu a conta para os infectados | Voltou para os espectadores no mesmo instante (time 3 → 1) |
| Sempre espectadora: movida por um admin | O `sm_swapto` do ZoneMod a moveu para os sobreviventes | Voltou 20 ms depois |
| Sempre espectadora: a própria conta pede um time | O jogo dela mandou `jointeam 3` e `jointeam 2` | Ficou nos espectadores, e o servidor não registrou troca nenhuma: o plugin não precisou agir. **Qual camada recusou não foi determinado** |
| Sozinha no servidor: com um jogador presente | `l4d2_broadcast_alone_timeout 20`, um jogador no servidor, 50 s | A conta ficou |
| Sozinha no servidor: o jogador sai | O mesmo limite | Desconectada 19 s depois, com `The server has no players`; a linha foi para o log; o servidor hibernou |
| Sozinha no servidor: limite em `0` | ZoneMod carregado, 150 s sozinha | A conta ficou |
| Sozinha no servidor: baixar o limite depois | Em seguida, o limite foi para 20 | Desconectada na hora: já estava sozinha havia mais tempo |

O porquê de cada resultado está em [Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md#parte-3-sempre-espectadora-e-nunca-sozinha-versão-120).

> ⚠️ **Observação sobre o método (não é uma conclusão).** Nesses testes o jogo foi aberto **à mão** dentro do contêiner, sem o programa. Em **3 de 3** execuções em que os comandos que o programa manda depois de conectar (`hidepanel info` e `gameui_hide`) **não** foram enviados, o jogo parou de responder de 65 a 95 s depois de entrar e o servidor o derrubou por tempo esgotado (*timed out*); o `game.log` terminava com `malloc(): unaligned tcache chunk detected`. Nas **2** execuções em que os dois comandos foram enviados pela porta do console logo depois de entrar, o jogo ficou (150 s ou mais). O programa sempre os envia ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md)), e o teste ponta a ponta feito pelo programa não mostrou esse problema. **A causa não foi investigada**, e cinco execuções são pouco para afirmar que os comandos são a causa.
>
> **Correção, no mesmo dia: a causa era outra.** O `.env` da máquina tinha `STREAM_GPU=0`, sobra da fase de preparação. Com isso o **jogo** era desenhado sem a placa de vídeo (`hl2_linux` a cerca de 245% de processador) e ficava lento demais para responder ao próprio console. Na rodada da tarde, com o programa, o sintoma foi a linha `The game is not on the server. Joining ... again.` a cada 47 s, mais ou menos. Com `STREAM_GPU=1`, o padrão da imagem, a mesma execução ficou estável: jogo a cerca de 120% de processador, placa em uso, nenhum aviso em mais de 3 minutos. Os dois comandos não eram a causa. Por que as duas execuções da manhã com os comandos ficaram de pé, e de onde veio a mensagem do `malloc`, o registro não explica.

## Nível 4: a máquina real

O notebook de transmissão (Ubuntu Server 24.04, GTX 1060, driver 580), com o contêiner de verdade:

| O que | Resultado |
|---|---|
| Cliente da Steam dentro do contêiner | Instala, faz login, guarda o login no volume e baixa o jogo. A Steam em si desenha sem a placa |
| NVENC dentro do contêiner | Funcionou |
| Jogo desenhado pela placa (VirtualGL) | Placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo. Antes da correção (jogo aberto pela Steam): processador a ~270%, placa a 0%. ⚠️ Como esses "60 quadros por segundo" foram medidos não está registrado nesta página. Em 2026-12-25, contando os quadros **novos** que chegavam à tela, o jogo desenhava cerca de 17 por segundo com a captura a 60 ([a medição](#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)) |
| Quantos quadros novos o jogo desenha por segundo | Medido em 2026-12-25: cerca de 17 com `mat_queue_mode -1` (a escolha do próprio jogo); de 53 a 59 com `mat_queue_mode 0`, posto pelo console do jogo. Com o argumento `+mat_queue_mode 0` na abertura, num jogo aberto à mão no contêiner, num mapa local: 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([a medição](#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). No teste em produção do mesmo dia: de 53 a 60 ([o teste](#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| Desligar e ligar a máquina | Em 2026-12-25 o dono da máquina a desligou e ligou. Tudo voltou sozinho: o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, os dois *runners* que a máquina tinha naquele momento ativos ([o registro](#o-reinício-da-máquina)) |
| A sessão inteira, da detecção ao fim | O [teste ponta a ponta](02-teste-ponta-a-ponta.md) de 2026-12-23 |
| O que mudou em 2026-12-24: esperar o mapa, o atraso do site, título e descrição, segredos fora do jogo, a chave fora do log, a parada do contêiner, a queda do destino | A [segunda rodada](02-teste-ponta-a-ponta.md#segunda-rodada-2026-12-24), em 2026-12-24 |
| O runner do deploy e o script `deploy/update.sh`: **o arranjo antigo, que não existe mais** | Em 2026-12-24: runner 2.339.1 registrado e online; o script, rodado à mão, esperou duas vezes por uma transmissão (simulada) e depois recriou o servidor com a imagem publicada. No fim desse dia **o workflow rodou pela primeira vez**, depois do merge na `main`, com sucesso: a máquina baixou a imagem e recriou o contêiner sozinha. Um deploy esperando uma transmissão **no ar** nunca foi visto. Em 2026-12-25 o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados ([Como era até 2026-12-25](../04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório)) |
| O deploy de hoje: a própria máquina busca a imagem | Um job agendado (a cada meia hora, e à mão) de um repositório privado do dono do projeto, num runner desse repositório instalado na máquina, roda um script que a configuração da própria máquina instalou. Em 2026-12-25 as partes só de leitura foram experimentadas na máquina: o arquivo de Compose do commit da imagem foi baixado e validado, e era idêntico ao que estava em uso; a comparação "está atualizado?" respondeu "atualizado"; "não está no ar" respondeu certo. Os testes do próprio repositório privado passam. Depois, no mesmo dia, **o conjunto rodou de ponta a ponta**: baixou a imagem nova, trocou o Compose pelo do commit dela e recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`; mais tarde, uma execução agendada achou tudo em dia ([o registro](#o-deploy-saiu-deste-repositório)). Na noite desse dia, com uma transmissão no ar, a atualização não trocou o contêiner e deixou para uma execução seguinte ([O que foi e o que não foi testado](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). Desde 2026-12-31 quem começa é um temporizador da máquina, e o Compose é o dela, não mais o baixado: esse arranjo foi testado num contêiner descartável, pelos testes do repositório privado, e não foi visto na máquina |
| A qualidade do vídeo: 720p e 1080p, `preset`, taxa de bits, gráficos do jogo | Medições de 2026-12-24, com o jogo de verdade num contêiner de teste: [A qualidade do vídeo](#a-qualidade-do-vídeo-2026-12-24) |

O caminho até esses resultados passou por vários problemas (user namespaces, tela preta, bibliotecas de 32 bits...). Cada um está contado em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) e em [Placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md).

Antes da máquina existir, duas partes foram conferidas no Windows, segundo o README do repositório: o jogo controlado pela porta de console, e a captura com o atraso de um minuto contra um servidor RTMP local.

---

## A mudança das configurações para o site (2026-12-24)

No fim de 2026-12-24 as configurações da transmissão e as chaves do YouTube saíram do `.env` do programa e foram para o site ([O projeto](../01-visao-geral/01-o-projeto.md#9-as-configurações-e-as-chaves-moram-no-site)). É uma mudança que atravessa os dois repositórios, e ela foi testada **por partes**, não de ponta a ponta:

```mermaid
flowchart LR
    A["Telas do site<br/>(navegador, site local)"] --> B["Site entrega o plano<br/>(testes do site + programa no Windows)"]
    B --> C["Programa usa o plano<br/>(testes unitários)"]
    B --> D["Site troca o refresh token<br/>(testes do site, Google falso)"]
    D --> E["YouTube de verdade<br/>(não testado nesse dia,<br/>visto em produção em 2026-12-25)"]
    C --> F["Contêiner na máquina, site substituto, RTMP local<br/>(rodada de 2026-12-24)"]
```

| Parte | Como foi vista | O que ficou de fora |
|---|---|---|
| As telas: aba **Transmissão**, aba **Chave de transmissão**, **Configurações > Transmissões** | No navegador, num site local, em tela de computador e a 390 px | — |
| O site entrega o plano e o token | Testes do repositório do site (`BroadcastProgramTests`, 12 métodos): os padrões de um servidor que não definiu nada, o que o administrador salvou, valores fora dos limites recusados, só a chave de transmissão de um servidor habilitado lê o plano (a chave do servidor de jogo não serve), o site pede o acesso ao Google com as chaves salvas e entrega **só** o token, sem chaves o site nem pergunta ao Google, Google que recusa ou não responde | O Google é um manipulador HTTP falso |
| O programa lê o plano | Testes unitários (`HubClientTests`); o programa de verdade, no Windows, contra um site local com uma chave gerada na tela (resposta `200`, lido de novo a cada intervalo, estado ao vivo pedido com o identificador que veio no plano); e, no contêiner da máquina, de um site substituto (abaixo) | O site de produção. No contêiner o site era um substituto, que não confere a chave |
| O programa usa o plano | Testes unitários (`MatchDetectorTests`, `StreamDirectorTests`, `BroadcastWriterTests`, `BroadcastJournalTests`, `YouTubeBroadcastServiceTests`) e a rodada de contêiner abaixo, com o jogo de verdade | O YouTube: a rodada enviou para um servidor RTMP local |
| O programa pede o token | Testes unitários: pedido com a chave; `401`, `409` e `502` viram "sem acesso"; sem acesso, nada é pedido ao YouTube | Nestes testes, o site de verdade e o Google. Fora deles, em produção, o pedido de token respondeu `200` na noite de 2026-12-24, com as chaves digitadas pelo dono do projeto ([O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)) |

Tudo o que a tabela diz que foi rodado vem do registro da mudança; nada foi rodado de novo para esta página. Os testes do repositório do site, rodados inteiros depois da mudança: **1910 passaram, 0 falharam, 2 foram pulados**.

### A rodada de contêiner com o plano (2026-12-24)

Ainda em 2026-12-24 a mudança foi vista **no contêiner da máquina**, construído a partir do código de trabalho (não da imagem publicada):

| Peça | O que era |
|---|---|
| O jogo | De verdade, com uma conta de transmissão |
| O servidor de jogo | Local, de teste, em ZoneMod |
| O site | Um **substituto**: um arquivo fixo em `api/broadcast/settings` e arquivos de estado ao vivo trocados à mão |
| O destino | RTMP, para um MediaMTX local |
| O plano | 1 jogador no mínimo, 5 s para começar, 20 s para terminar, 60 s de atraso |

| O que se queria ver | Resultado |
|---|---|
| O programa lê o plano e detecta a partida | Partida detectada cerca de 6 s depois de o arquivo de estado mudar |
| O jogo entra | Aberto e no servidor em cerca de 47 s |
| A transmissão começa | `Dark Carnival \| Local test` |
| O atraso | O fluxo abriu de 62 a 63 s depois de a captura começar |
| O título segue o placar | Virou `Dark Carnival 812 x 640 \| Local test` um minuto depois de o placar aparecer |
| O vídeo | 1280x720, H.264 e AAC, conferido com `ffprobe` e com um quadro extraído |
| **Desligar a transmissão no site** (`enabled: false` no plano) | O plano foi relido dentro do intervalo de 10 s usado no teste; a captura parou cerca de 25 s depois; o jogo fechou; a transmissão terminou cerca de 65 s mais tarde (a fila do atraso esvaziando) |
| **Ligar de novo** | Uma transmissão nova começou cerca de 56 s depois |
| Encerrar a partida pelo arquivo de estado | O mesmo fim |

Três limites dessa rodada, para ler os números do jeito certo:

- **A conta não ficou nos espectadores.** O servidor de jogo local dessa rodada não tinha o `l4d2_broadcast_accounts`, então a conta de transmissão pegou um lugar de sobrevivente. O plugin foi testado na manhã do mesmo dia, em outra montagem ([acima](#nível-3-servidor-de-jogo-local)).
- **O site era um substituto.** Ele serve arquivos: não confere a chave de transmissão e não entrega token. A chave de verdade só foi vista no Windows, contra um site local.
- **Nada foi para o YouTube.** Nessa rodada, o acesso ao canal pelo site não foi testado contra o Google. Ele só foi visto mais tarde, em produção ([O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)).

Depois da rodada, a máquina voltou ao modo de espera, com a imagem de antes. Naquele momento nada tinha sido publicado nem mesclado; a publicação veio mais tarde, no mesmo dia (veja o aviso no fim desta seção).

**Dois achados da rodada.** O primeiro é a correção da causa da queda do jogo, na [observação acima](#nível-3-servidor-de-jogo-local): era `STREAM_GPU=0` no `.env` da máquina. O segundo virou correção no programa:

| | |
|---|---|
| O que apareceu | Numa execução (a primeira abertura do jogo num contêiner novo), o painel de boas-vindas do servidor (MOTD) estava aberto **por cima do jogo** cerca de 100 s depois de a transmissão começar, embora o programa tivesse mandado `hidepanel info` ao ir ao ar. Em outra execução ele nunca apareceu |
| O que mudou | O programa passou a mandar os `Stream:Game:ConnectedCommands` **a cada verificação** (`CheckInterval`) enquanto o jogo está no servidor, e não só na chegada ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)) |
| O teste | `TheConnectedCommandsAreSentAgainAtEveryCheckWhileTheGameIsOnTheServer` tomou o lugar do teste que dizia "uma vez só". O total continuou 114 nessa troca (depois vieram o teste da pausa, 115, e os dez do vídeo, 125) |
| Depois da correção | Uma execução em contêiner novo, com a tela amostrada a cada 5 s por 150 s, nunca mostrou o painel |
| O limite, dito com honestidade | O painel nunca foi pego **abrindo e sendo fechado**. A correção se apoia em uma execução ruim antes e uma limpa depois, não numa reprodução |

> ⚠️ **Atenção.** A mudança foi **publicada no fim de 2026-12-24**, depois das rodadas acima: o site foi para produção com a versão v0.10.92 (`GET /api/broadcast/settings` responde `401` sem chave; na noite desse dia a versão no ar era a v0.10.94, e em 2026-12-25 é a v0.10.96, que ganhou `/youtube` e `/yt`, dois endereços que redirecionam para o canal salvo nas configurações), os plugins foram publicados nos servidores de jogo, e a máquina passou a rodar a imagem publicada, levada pelo workflow de deploy que este repositório tinha então ([apagado em 2026-12-25](../04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório)). Publicar não é testar. Na noite do mesmo dia o dono do projeto digitou as chaves do YouTube no site e a chave de transmissão na máquina, e o programa rodou contra uma partida de verdade ([O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)); mesmo assim, nessa noite **nenhuma transmissão passou pelo caminho inteiro**: o YouTube recusou a criação. A primeira passou na manhã de 2026-12-25 ([O que a produção mostrou em 2026-12-25](#o-que-a-produção-mostrou-em-2026-12-25)). O que ficou pendente depois dela está em [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão).

---

## A qualidade do vídeo (2026-12-24)

Até 2026-12-24 o vídeo era fixo na imagem: 1280x720, 60 quadros por segundo, 6000 kbit/s, NVENC `p4`. Nesse dia ele passou a ser escolhido no site (720p ou 1080p, 30 ou 60, taxa de bits), com 1080p a 60 e 12000 kbit/s de padrão e `preset` `p6`. A escolha saiu de medições. As tabelas completas estão em [Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24); aqui fica o que foi e o que não foi testado.

**A montagem.** GTX 1060 de 6 GB, 8 threads de processador. O jogo de verdade num contêiner de teste, num mapa local com bots, horda e a câmera girando. O `ffmpeg` com os argumentos de produção, gravando num arquivo local, 30 s por rodada.

| Rodada | Quadros capturados / codificados | Placa: média / pico | Processador |
|---|---|---|---|
| 720p a 60, 6000 kbit/s, `p4` (como era) | 1800 / 1768 | 13% / 18% | 266% |
| 1080p a 60, 12000 kbit/s, `p4` | 1800 / 1754 e 1800 / 1788 | 26% / 31% e 24% / 28% | 294% e 308% |
| 1080p a 60, 12000 kbit/s, `p6` | 1800 / 1792 | 25% / 28% | 305% |
| 1080p a 60, 12000 kbit/s, `p7` | 1799 / 1790 | 22% / 27% | 302% |
| Configuração final: 1080p a 60, 12000 kbit/s, `p6` | 1800 / 1786 | 26% / 30% | 298% |
| Configuração final a 30 quadros: 1080p a 30, 8000 kbit/s, `p6` | 600 / 600 | 26% / 27% | 161% |

| O que mais foi medido | Resultado |
|---|---|
| O chip codificador da placa (pico) | 26% com `p6`, 27% com `p4`, 42% com `p7` |
| `STREAM_GPU=0` em 1080p | Cerca de 760% de processador e 0% de placa. Com `STREAM_GPU=1`, cerca de 130% com o jogo parado |
| Qualidade (SSIM), cena rápida, `p4` | 1080p a 12000 kbit/s: 0,9296. 720p a 6000 kbit/s: 0,9197. Na mesma taxa, 720p fica igual ou melhor; 1080p compensa a partir de cerca de 9000 kbit/s |
| `preset`, a 12000 kbit/s | `p4` 0,9296, `p5` 0,9300, `p6` 0,9317, `p7` 0,9321 |
| Granulado de filme | A mesma imagem pediu 6804 kbit/s com ele e 2797 kbit/s sem: 2,4 vezes mais |
| Janela de 1280x720 numa tela de 1920x1080 | Fica no canto superior esquerdo e é capturada certa |
| Antisserrilhado e filtro anisotrópico | Pela linha de comando e pelo console, o jogo responde `Unknown command`. O caminho que ficou é o `video.txt`, escrito pelo `stream-game`; a configuração final foi medida assim (4x e 16x) |
| Granulado desligado pelo `video.txt` | **Não** valeu: a variável continuou em 1. Pelo argumento `+mat_grain_scale_override 0`, valeu |

> 📌 **Nota.** A linha de 30 quadros por segundo foi gravada por 20 s, e não 30: por isso os 600 quadros.

> ⚠️ **Atenção (2026-12-25).** O segundo número de cada par é o que a página de fundamentos chama de "quadros distintos": imagens diferentes da anterior, contadas **no arquivo já codificado**. Ali, uma imagem repetida da tela ainda sai um pouco diferente, e quase todas parecem distintas. Por isso esses números **não provam** que o jogo desenhava 60 imagens por segundo. Na primeira live de verdade a contagem foi feita na tela, sem codificar, e deu cerca de 17 ([a medição](#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). Não se sabe se em 2026-12-24 o jogo já desenhava assim: aquela medição não tinha como ver.

Do lado do programa, a mudança tem dez testes unitários novos (`VideoFormatTests`, `BroadcastPlanTests`, dois em `HubClientTests`, três em `StreamDirectorTests`). O que **não** foi testado está na [tabela do fim](#o-que-não-foi-testado): dois jogos e duas capturas em 1080p a 60 ao mesmo tempo e 1080p no YouTube de verdade. O caminho novo do programa dentro do contêiner rodou com uma partida real em 2026-12-25, na primeira live, sem que o tamanho do vídeo fosse conferido; no segundo teste em produção da tarde desse dia, a página de exibição do YouTube mostrou 1920x1080 ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)).

> ⚠️ **Atenção.** Essa mudança foi **publicada em 2026-12-24**, depois das medições: o site v0.10.93 foi para produção, e o pull request #3 deste repositório foi mesclado e levado à máquina pelo deploy de então. Desde então a imagem da máquina lê o vídeo do plano. Uma transmissão chegou ao YouTube em 2026-12-25, com essa imagem; com que qualidade ela saiu não foi relatado. No segundo teste em produção da tarde desse dia, a página de exibição do YouTube mostrou a live tocando em 1920x1080, por alguns minutos ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)): 1080p no YouTube por uma partida inteira, e a taxa com que o vídeo sai, continuam **sem conferência**.

> ⚠️ **O que estas medições não contaram.** As tabelas acima contam os quadros que o `ffmpeg` **capturou e codificou**: 60 por segundo. Elas não dizem quantos desses quadros eram imagens novas do jogo. Em 2026-12-25 isso foi medido, e o jogo desenhava cerca de 17 quadros novos por segundo: a captura repetia o mesmo quadro ([a medição](#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). Se já era assim nas rodadas de 2026-12-24, esta página não tem como dizer.

---

## O que a produção mostrou em 2026-12-24

Na noite de 2026-12-24, entre **20:16 e 20:49** (hora local), o programa rodou pela primeira vez contra uma **partida de verdade, com jogadores de verdade**. Não foi um teste montado. O dono do projeto tinha digitado as chaves do YouTube no site e a chave de transmissão na máquina (os passos 3a, 3b, 3c e 5 de [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão)), e uma partida aconteceu. O que está aqui é uma **observação datada**: o que o log do programa e a tela do contêiner mostraram nesse intervalo, uma única vez.

| Peça | O que era |
|---|---|
| O site | O de produção |
| O servidor de jogo | O servidor 1, de produção, numa partida 2 contra 2 em ZoneMod |
| O jogo, a conta e o contêiner | Os de verdade, na máquina de transmissão |
| O YouTube | O de verdade, com as lives do canal **ainda bloqueadas**: a liberação veio às 22:00 do mesmo dia |

| O que se viu | Resultado |
|---|---|
| O programa detecta a partida | A partida chegou a 4 jogadores; o programa a detectou, abriu o jogo e entrou no servidor |
| A conta fica entre os espectadores | Ficou |
| A HUD de casting com jogadores de verdade | Um quadro capturado da tela do contêiner mostrou a HUD desenhada certa: o placar dos times, os pontos de distância, a vida dos sobreviventes com os avatares, os infectados com o estado de cada um e a porcentagem do Tank. Até então ela só tinha sido vista com bots sobreviventes ([item 29](../06-pontos-de-atencao.md#29-a-hud-de-casting-depende-de-arquivos-de-terceiros-no-volume-e-até-2026-12-24-só-tinha-sido-testada-com-bots)) |
| O que mais estava na imagem | O chat de texto dos jogadores: tudo o que aparece na tela vai ao ar ([item 10](../06-pontos-de-atencao.md#10-tudo-o-que-aparece-na-tela-vai-ao-ar)). Durante o *ready-up*, o painel de *ready-up* do modo de partida cobre a esquerda da imagem ([item 33](../06-pontos-de-atencao.md#33-o-painel-do-ready-up-cobria-a-esquerda-da-imagem): o plugin da câmera 1.4.0, de 2026-12-25, o esconde; ele chegou aos servidores de jogo na tarde desse dia, e no [teste em produção](#o-teste-de-produção-com-as-correções-1319-a-1331) o painel ficou escondido) |
| O acesso ao YouTube pedido ao site | O site entregou um token: o pedido respondeu `200` |
| A criação da transmissão no YouTube | **Recusada 31 vezes**, uma por minuto, com `403 livePermissionBlocked` (`The user is blocked from live streaming`). Era o esperado antes das 22:00. **Nenhuma transmissão foi criada** |
| A pausa de um minuto entre duas tentativas | Vista funcionando (`AppConsts.BroadcastRetryInterval`): uma tentativa por minuto, e não quatro |
| O fim da partida | A partida acabou às 20:49; o programa fechou o jogo e voltou a esperar |

**Um defeito visto nesse caminho de falha** (naquela noite, não corrigido; a correção veio no código em 2026-12-25 e foi publicada no mesmo dia). Às 20:35 o log mostrou `The game did not join the server in time and will be started again.`, e o jogo foi fechado e aberto de novo, embora já tivesse entrado no servidor. A explicação está no `StreamDirector`: enquanto o YouTube recusa a criação, o diretor continua no estado `Starting`, e o prazo de `Stream:Game:StartTimeout` (3 minutos), marcado quando o jogo foi aberto, não é renovado. Depois desse prazo, `StartingAsync` reinicia o jogo em qualquer verificação que não o encontre em `Playing`; uma troca de mapa, em que o jogo fica carregando, basta. Foi visto **uma vez**, e só neste caminho: com o YouTube aceitando a criação o estado sai de `Starting`, e isso não acontece. Está registrado em [Pontos de atenção](../06-pontos-de-atencao.md#um-defeito-visto-em-produção-em-2026-12-24-corrigido-em-2026-12-25).

**A correção, em 2026-12-25.** Em `StartingAsync`, um jogo que está em `Playing` passou a renovar o prazo (`deadline = now + gameSettings.StartTimeout;`, antes de chamar `GoLiveAsync`). Uma transmissão recusada, ou um mapa que carrega no meio das recusas, deixou de contar como "o jogo nunca entrou". Tem teste unitário (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`). **Publicada em 2026-12-25**: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O caso em si, o YouTube recusando a criação por mais de 3 minutos, não se repetiu: a correção **não foi vista agindo em produção**. O teste em produção desse dia não a exercitou, pelo que ficou registrado ([o que esse teste não mostrou](#o-teste-de-produção-com-as-correções-1319-a-1331)).

**O que essa noite não mostrou** (a coluna da direita diz o que veio depois):

| O quê | Por quê |
|---|---|
| O caminho do YouTube que dá certo: criar a transmissão, ligar a chave de stream, entrar no ar, encerrar | O YouTube recusou todas as criações. Visto na manhã seguinte, em 2026-12-25 |
| O plugin da câmera 1.3.0 numa partida de verdade | Ele foi entregue aos servidores de jogo no mesmo dia, e um servidor o carrega na troca de mapa seguinte à entrega. Não foi visto nessa partida. Visto em 2026-12-25, com um jogador |
| O foco no Tank com jogadores de verdade | Não foi visto nessa noite. Em 2026-12-25 o Tank ganhou o foco em terceira pessoa numa live de verdade |
| O chat de voz no ar | Não foi visto (nem ouvido): nada foi ao ar. Continua sem ter sido ouvido: o relato de 2026-12-25 não fala dele |

A primeira transmissão de verdade ficou para **2026-12-25**, por decisão do dono do projeto, e aconteceu nesse dia: é a seção seguinte.

---

## O que a produção mostrou em 2026-12-25

Na manhã de 2026-12-25 aconteceu a **primeira transmissão de verdade no YouTube**. Foi a primeira vez em que criar a transmissão, ligá-la à chave de stream e entrar no ar deram certo contra o serviço real. Como o registro da noite anterior, isto é uma **observação datada**: o que o log do programa e a live mostraram, uma única vez. À tarde, com as correções que essa live motivou já publicadas, houve um segundo teste em produção, de alguns minutos: [O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331).

| Peça | O que era |
|---|---|
| O site | O de produção |
| O servidor de jogo | Um servidor de produção, com **um jogador de verdade** |
| O plano | No site, "Mínimo de jogadores" foi posto em **1** só para esta live e devolvido a vazio (4, o padrão) depois dela |
| O jogo, a conta e o contêiner | Os de verdade, na máquina de transmissão, com a imagem publicada em 2026-12-24 |
| O plugin da câmera | O 1.3.0, o que estava nos servidores de jogo |
| O YouTube | O de verdade, com as lives do canal liberadas desde as 22:00 de 2026-12-24 |

| O que se viu | Resultado |
|---|---|
| O programa detecta a partida | Cerca de 30 s depois de o jogador entrar, o log registrou que uma partida começou, e o programa abriu o jogo. Bate com os 30 s de "Começa após (s)" |
| **A transmissão é criada no YouTube** | Cerca de 1 min depois. **Criar, ligar à chave de stream (`bind`) e entrar no ar funcionaram pela primeira vez contra o YouTube de verdade** |
| O atraso | O envio abriu cerca de 1 min depois da criação: o atraso de 60 s |
| O título muda no YouTube | Alguns minutos depois o título ganhou o nome da campanha. É a primeira mudança de título que chegou ao YouTube de verdade |
| Uma troca de mapa | A live continuou no ar |
| A câmera com um jogador de verdade | No segundo tempo, a câmera acompanhou o jogador para o lado dos infectados |
| O foco no Tank | O Tank ganhou o foco em terceira pessoa. É o plugin da câmera 1.3.0 visto pela primeira vez numa partida de verdade |
| O fim da partida | O último jogador saiu às **10:48:06**. Às **10:53:00** o log registrou que a partida acabou, e o programa parou a captura e fechou o jogo: os 300 s sem jogadores |
| O fim da transmissão | Às **10:54:07** o log registrou que a transmissão terminou: os 60 s de atraso sendo enviados. **Encerrar a transmissão (`complete`) funcionou contra o YouTube de verdade** |
| Avisos no log | Só dois, do `ffmpeg`, ao fechar o envio: `Failed to update header with correct duration/filesize`. É o esperado para uma saída FLV ao vivo, que não tem como voltar ao começo do arquivo para corrigir o cabeçalho |
| O vídeo no canal | A gravação, de 56 min, ficou no canal |

Os horários batem com os padrões do site: de 10:48:06 a 10:53:00 são 4 min 54 s, perto dos 300 s de espera; de 10:53:00 a 10:54:07 são 67 s, o atraso de 60 s sendo enviado.

### Os defeitos que a live mostrou

Cinco. A causa, a correção e o estado de cada um estão em [Pontos de atenção](../06-pontos-de-atencao.md), itens 30 a 34; aqui fica o que se viu.

| O que se viu na live | Item | Estado em 2026-12-25 |
|---|---|---|
| A imagem engasgava: poucos quadros novos por segundo, com a captura a 60 | [30](../06-pontos-de-atencao.md#30-a-imagem-da-live-engasgava) | Causa medida; correção nos argumentos de abertura do jogo, publicada. No contêiner da máquina, 55 imagens novas por segundo; no teste em produção, de 53 a 60 |
| A conta de transmissão apareceu como **sobrevivente**, com o placar aberto, por cerca de um minuto e meio no começo | [31](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live) | Corrigido no código, com teste unitário, e publicado. No teste em produção, com o servidor ainda no jogo comum, o programa **não** abriu o jogo; só depois de o ZoneMod carregar |
| A câmera em terceira pessoa olhava para o chão e não acompanhava o jogador | [32](../06-pontos-de-atencao.md#32-a-câmera-em-terceira-pessoa-olhava-para-o-chão) | Corrigido no plugin 1.4.0, testado em servidor local; nos servidores de jogo desde a tarde. No teste em produção a câmera foi vista em primeira e em terceira pessoa. O enquadramento do Tank continua por ver |
| O painel do *ready-up* do modo de partida cobria a esquerda da imagem | [33](../06-pontos-de-atencao.md#33-o-painel-do-ready-up-cobria-a-esquerda-da-imagem) | Corrigido no plugin 1.4.0; no teste em produção o painel ficou escondido |
| Partes do mapa faltavam em terceira pessoa | [34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa) | **Não reproduzido.** A causa é uma hipótese; continua por ver numa partida de verdade |

As correções têm teste unitário ou teste em servidor local, e foram publicadas em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde do mesmo dia, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). O que a produção mostrou delas está em [O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331). Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade.

### O que essa live não mostrou

| O quê | Situação |
|---|---|
| Duas lives ao mesmo tempo | Testado em 2026-12-26, com um jogador em cada servidor ([O que 2026-12-26 acrescentou](#o-que-2026-12-26-acrescentou)) |
| O YouTube recusando ou não respondendo **no meio** de uma live | Não visto: nessa live ele aceitou tudo |
| Uma transmissão com 4 ou mais jogadores de verdade | Não vista: havia um jogador |
| O placar no título, depois de um mapa terminar | Não relatado |
| O conteúdo da descrição da live | Não relatado |
| Uma queda de conexão durante uma live de verdade | Não vista |
| O carregamento dos addons depois da reconexão como *caster* | Não conferido nessa live. Visto mais tarde no mesmo dia, no [terceiro teste da tarde](#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons) |
| A qualidade do vídeo no YouTube (1080p) | Não relatada: esta página não afirma com que qualidade a live saiu |
| O chat de voz no ar | Não relatado |

O teste em produção da tarde ([adiante](#o-teste-de-produção-com-as-correções-1319-a-1331)) não tirou nenhuma linha desta tabela: foi um jogador e alguns minutos, e o relato dele não fala de nenhuma delas.

### A imagem que engasgava: quantos quadros novos por segundo

Medido em 2026-12-25, com o jogo de verdade no contêiner.

**O método.** Um pedaço pequeno da tela foi capturado sem compressão, e contaram-se os quadros **diferentes do anterior**. Um quadro igual ao anterior é a captura lendo de novo a mesma imagem: a captura pode estar a 60 quadros por segundo e o jogo estar entregando muito menos.

| Medição | Resultado |
|---|---|
| Quadros novos por segundo, com `mat_queue_mode -1` (a escolha do próprio jogo) | Cerca de **17**, com a captura a 60 |
| Uso da placa de vídeo nesse estado | 13 % |
| Limite de processador no contêiner | Não há |
| O VirtualGL sozinho: um programa de teste em 3D, em 1080p | **285** quadros por segundo |
| Quadros novos por segundo, com `mat_queue_mode 0`, posto pelo console do jogo com ele aberto | De **53 a 59**, e ficou aí |
| A placa com `mat_queue_mode 0` | O uso foi de cerca de 18 % para 34 %; temperatura de 60 a 61 °C |

**A conclusão.** A causa é a fila de desenho em várias *threads* do jogo (`mat_queue_mode -1`) por baixo do VirtualGL, no contêiner. Não é a placa (13 % de uso), não é um limite de processador e não é o VirtualGL em si (285 quadros por segundo no programa de teste).

**O que mudou no código.** `+mat_queue_mode 0` entrou em `Stream:Game:Arguments`, no [`appsettings.json`](../../deploy/docker/appsettings.json) da imagem, logo depois do argumento do granulado: o jogo já abre com o valor ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md)).

**A primeira tentativa, e o teste que a derrubou.** Antes do argumento, o valor foi escrito como um par de `GAME_VIDEO_SETTINGS` (`mat_queue_mode=0`), para o `stream-game` gravá-lo no `video.txt`. O par saiu do `Dockerfile` antes de qualquer publicação:

| Conferência (2026-12-25) | Resultado |
|---|---|
| O `video.txt` do volume da máquina real, só lido | Tem a linha `"setting.mat_queue_mode"`, com `-1` |
| Cópia do jogo no Windows, com `"setting.mat_queue_mode" "0"` no `video.txt` | O console respondeu `"mat_queue_mode" = "-1"`: o valor do arquivo **não** foi obedecido. Com o jogo fechado, o arquivo ainda tinha `0` |
| A mesma cópia, com `-1` no arquivo e `+mat_queue_mode 0` nos argumentos | O console respondeu `"mat_queue_mode" = "0" ( def. "-1" )` |

É o mesmo que o granulado de filme já tinha mostrado: nem todo valor do `video.txt` é obedecido.

**A conferência no contêiner Linux.** A cópia do jogo no Windows só provava o argumento fora do contêiner. As correções foram publicadas ainda em 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). No contêiner da máquina, um jogo foi aberto à mão, num mapa local, com os argumentos de produção, entre eles `+mat_queue_mode 0`:

| Conferência (2026-12-25, no contêiner) | Resultado |
|---|---|
| `mat_queue_mode`, perguntado ao console do jogo | `"mat_queue_mode" = "0" ( def. "-1" )`: o argumento vale no contêiner Linux |
| Uma captura da tela sem compressão, com a visão girando, por 10 s | **552 imagens distintas de 600**: 55 por segundo |
| A placa de vídeo | 24 % de uso, 56 °C |

**O que foi conferido, e o que não foi.** A imagem nova foi construída, chegou à máquina e rodou. O argumento, antes conferido só na cópia do jogo no Windows, foi conferido no contêiner Linux (a tabela acima). E a medição deixou de depender do valor posto pelo console com o jogo aberto, como na live: as 55 imagens por segundo são de um jogo que **abriu** com o argumento. No teste em produção do mesmo dia, das 13:19 às 13:31, a imagem ficou entre 53 e 60 imagens por segundo ([o teste](#o-teste-de-produção-com-as-correções-1319-a-1331)). O que **não** foi conferido: uma partida inteira, com os times cheios. A medição do contêiner é de um mapa local, com o jogo aberto à mão, por 10 s; o teste em produção foi com um jogador e alguns minutos.

### As correções no programa e no plugin, fora da produção

Esta tabela é o registro dos testes feitos **fora da produção**, em 2026-12-25, antes de as correções serem publicadas. Elas foram publicadas no mesmo dia, e o que a produção mostrou delas está na seção seguinte, [O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331). A coluna da direita resume o que veio depois e o que ainda falta.

| Correção | Como foi testada fora da produção, em 2026-12-25 | O que a produção mostrou depois, e o que falta |
|---|---|---|
| Só há partida com um modo de partida carregado (`MatchDetector`, `ServerSummary.Configuration`) | Teste unitário `AServerThatHasNotLoadedItsMatchModeHasNoMatch` | Vista em produção: com o servidor ainda no jogo comum o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu |
| O prazo de início renovado quando o jogo já entrou (`StreamDirector.StartingAsync`) | Teste unitário `AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused` | Publicada. **Não vista agindo em produção**: o caso precisa do YouTube recusando a criação |
| Plugin da câmera 1.4.0: a câmera atrás do jogador em terceira pessoa | Servidor local com bots, um jogador real como conta de transmissão, no jogo puro e em ZoneMod: a câmera ficou atrás do jogador, na inclinação configurada | Em produção, com um jogador, a câmera foi vista em primeira e em terceira pessoa. Falta o enquadramento do Tank, numa partida de verdade |
| Plugin da câmera 1.4.0: o painel do *ready-up* escondido | O mesmo servidor, em ZoneMod: painel visível com a ConVar em `0`, escondido com `1` | Em produção, o painel ficou escondido |
| Partes do mapa em terceira pessoa | 50 pares de capturas de tela no primeiro mapa de Dark Carnival, com o jogo pausado, com e sem `r_portalsopenall 1`: nenhuma diferença | Continua por ver numa partida de verdade: o defeito não foi reproduzido |

Os testes unitários somaram 142 com esses dois, e `dotnet test -c Release` mostrou `Passed: 142` em 2026-12-25 (depois vieram o da [revisão da tarde](#as-revisões-de-código-da-tarde-e-as-correções), que fez 143, e os 24 do fim do dia, que fazem 167, os 19 da noite, que fazem 186, e os 10 do pedido de incorporação, que fazem 196). O plugin 1.4.0 foi compilado com o `spcomp64` 1.12.0.7260 do Linux ([Plugin da câmera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)).

### O teste de produção com as correções (13:19 a 13:31)

Na tarde de 2026-12-25, com as correções publicadas, houve um teste **em produção**, das **13:19 às 13:31** (hora local), com **um jogador de verdade**. Como os registros da noite anterior e da manhã, isto é uma **observação datada**: o que se viu nesse intervalo, uma única vez.

**O que tinha sido publicado**, tudo em 2026-12-25:

| O quê | Como chegou |
|---|---|
| As correções do programa e da imagem: a regra do modo de partida, o prazo de início renovado e `+mat_queue_mode 0` nos argumentos do jogo | O pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`) |
| O argumento, conferido no contêiner Linux | No contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([a medição](#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)) |
| O plugin da câmera | A `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`). **Qual versão estava carregada durante o teste não ficou registrado** |

**O que se viu:**

| O que foi conferido | Resultado |
|---|---|
| O servidor ainda no jogo comum, sem modo de partida carregado | O programa **não** abriu o jogo. É a regra do modo de partida agindo em produção ([item 31](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live)) |
| O ZoneMod carregado | A transmissão abriu em cerca de 50 s |
| A imagem | De 53 a 60 imagens por segundo. Na primeira live eram cerca de 17 ([item 30](../06-pontos-de-atencao.md#30-a-imagem-da-live-engasgava)). Como foram contadas neste teste, esta página não registra |
| A câmera | Vista em primeira pessoa e em terceira pessoa |
| O painel do *ready-up* | Ficou escondido ([item 33](../06-pontos-de-atencao.md#33-o-painel-do-ready-up-cobria-a-esquerda-da-imagem)) |
| O fim | A transmissão encerrou sozinha |
| Depois do teste | No site, "Mínimo de jogadores" do servidor foi devolvido a vazio |

**O que esse teste não mostrou.** Foi um jogador e alguns minutos, não uma partida inteira.

| O quê | Situação |
|---|---|
| Uma partida inteira com as correções | Não vista: o teste durou alguns minutos |
| Os dois times cheios, ou 4 ou mais jogadores de verdade | Não vistos: havia um jogador |
| O enquadramento do Tank com a câmera nova | Continua por ver numa partida de verdade |
| Partes do mapa faltando em terceira pessoa ([item 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) | A hipótese continua por ver numa partida de verdade. O relato deste teste não fala dela |
| O diretor da câmera, da `1.5.0` | Pelo que ficou registrado, este teste **não** o exercitou, e a versão do plugin carregada durante o teste não é conhecida aqui. Até ali, o diretor estava testado só num servidor local com bots, pelo registro das decisões dele ([O diretor da câmera](#o-diretor-da-câmera-2026-12-25)); no segundo teste da tarde, um caso foi visto na imagem ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) |
| O prazo de início renovado | Não visto especificamente: o caso precisa do YouTube recusando a criação por mais de 3 minutos, e o relato não fala disso |

### O reinício da máquina

Em 2026-12-25 o dono da máquina a desligou e ligou. Era o teste que faltava desde que o Compose passou a nomear os dispositivos da placa de vídeo ([item 28](../06-pontos-de-atencao.md#28-o-contêiner-perde-a-placa-de-vídeo-quando-o-systemd-recarrega-as-unidades-na-máquina)).

| O que se conferiu depois de ligar | Resultado |
|---|---|
| O contêiner | De pé, sem ninguém subi-lo |
| A placa de vídeo dentro do contêiner | Visível |
| A Steam | Rodando |
| O firewall e o Docker | Ativos |
| Os dois *runners* do GitHub Actions que a máquina tinha naquele momento | Ativos |

Tudo voltou sozinho. O que esse teste não cobre: ligar a máquina pela rede (Wake on LAN), que continua **não testado**.

Na noite do mesmo dia, às 23:29, a máquina foi reiniciada de novo, agora com o script de início corrigido ([Caso 21](../04-operacao/04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)): segundos depois o contêiner estava de pé, sem reiniciar em laço, com a placa de vídeo visível dentro dele, a Steam aberta, o firewall e o Docker ativos e o programa iniciado sem erros. Era o teste que faltava para essa correção.

> 📌 **Nota.** A linha dos *runners* é história: desde 2026-12-25 o repositório público não tem mais runner (a seção seguinte).

### O deploy saiu deste repositório

Até 2026-12-25 quem levava a imagem à máquina era este repositório: o workflow `Deploy to the homelab`, num runner instalado na máquina, chamava o `deploy/update.sh`. O que foi testado desse arranjo é história, e está nas tabelas desta página, marcado como o arranjo antigo: o runner registrado e online, o script rodado à mão esperando duas vezes por uma transmissão simulada, e o workflow rodando depois dos merges de 2026-12-24. Um deploy esperando uma transmissão **no ar** nunca foi visto.

Desde 2026-12-25 este repositório não atualiza nenhuma máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados. O repositório público não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina ([Por que o deploy saiu deste repositório](../04-operacao/06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório)).

Quem busca a imagem é a própria máquina: um job agendado (a cada meia hora, e à mão) de um repositório privado do dono do projeto, num runner desse repositório instalado na máquina, roda um script que a configuração da própria máquina instalou ([Como é hoje](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)). Desde 2026-12-31 quem começa é um temporizador da máquina, e o Compose é o dela, não mais o baixado: a tabela conta o arranjo como era em 2026-12-25; o de 2026-12-31 foi testado num contêiner descartável, pelos testes do repositório privado, e não foi visto na máquina.

| Parte do arranjo novo | Estado em 2026-12-25 |
|---|---|
| Baixar o arquivo de Compose do commit da imagem | Experimentado na máquina: o arquivo foi baixado e validado, e era idêntico ao que estava em uso |
| A comparação "o servidor está atualizado?" | Experimentada na máquina: respondeu "atualizado" |
| A pergunta "o servidor está no ar?" | Experimentada na máquina: "não está no ar" respondeu certo |
| Os testes do próprio repositório privado | Passam |
| Uma execução começada à mão, sem imagem nova | **Vista**, antes do merge do pull request #10: achou a imagem igual à que estava em uso e não mexeu no servidor |
| **Uma execução que encontra uma imagem nova e recria o servidor** | **Vista**, depois do merge (commit `651a247`), com a imagem nova publicada: baixou a imagem, trocou o arquivo de Compose pelo do commit dela, recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`, e apagou a imagem antiga |
| **Uma execução agendada**, que ninguém começou | **Vista**, mais tarde no mesmo dia: rodou sozinha e achou tudo em dia |
| Uma execução que encontra um servidor no ar e o pula | Não vista nesse dia, de tarde. **Vista** na noite de 2026-12-25: com uma transmissão no ar, a atualização da máquina não trocou o contêiner; avisou que o servidor estava no ar e deixou para uma execução seguinte ([o teste de produção da noite](#o-teste-de-produção-da-noite-2026-12-25)) |
| A máquina desligada na hora da atualização | **Não visto** |

O conjunto rodou, então, **de ponta a ponta** em 2026-12-25. No mesmo dia o runner que este repositório tinha na máquina foi removido (o serviço, a pasta e o registro dele no GitHub), e o ambiente `homelab` do repositório foi apagado. Uma transmissão de verdade foi feita com a imagem trazida assim: é a seção seguinte.

O registro completo está em [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado).

### O segundo teste de produção da tarde (15:22 a 15:36)

Mais tarde em 2026-12-25 houve um segundo teste **em produção**, com **um jogador de verdade**, sozinho no servidor 1. No site, "Mínimo de jogadores" ficou em 1 só para o teste e voltou a vazio (que vale 4) logo depois. Os horários são os do relógio da máquina de transmissão, que estava cerca de 40 s atrasado. Como os outros registros de produção, isto é uma **observação datada**.

**Com o que rodou:**

| O quê | Qual |
|---|---|
| A imagem | A da revisão `651a247`, trazida pela automação que busca a imagem para a máquina ([O deploy saiu deste repositório](#o-deploy-saiu-deste-repositório)). Foi a primeira transmissão com uma imagem trazida assim |
| O plugin da câmera no servidor de jogo | A `1.5.0`. A `1.5.1`, das correções da revisão ([a seção seguinte](#as-revisões-de-código-da-tarde-e-as-correções)), só tinha sido testada no servidor local |

**A linha do tempo:**

| Hora | O que aconteceu |
|---|---|
| Antes das 15:22 | Mais de 100 s com esse jogador no jogo comum, sem modo de partida: o programa **não abriu nada**. É a regra do modo de partida ([item 31](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live)) |
| Cerca de 15:22 | O modo de partida (ZoneMod) foi carregado |
| 15:23:24 | `A match started` no log |
| 15:24:01 | A transmissão `<campanha> \| <servidor>` foi criada, e a captura começou |
| 15:25:04 | O envio abriu, com os 60 s de atraso |
| Cerca de 15:29:20 | O jogador saiu |
| 15:34:48 | A captura parou |
| 15:34:51 | O jogo fechou (`The match ended`) |
| 15:35:56 | `The broadcast ended.` |

**O que se mediu:**

| Medida | Resultado |
|---|---|
| Imagens novas por segundo na tela do jogo, no contêiner, contadas em capturas sem compressão, com a visão em movimento | 53,0 e 55,5 durante o *ready-up*; 49,5 com a rodada em andamento, o jogador andando e atirando |
| Placa de vídeo | De 27 a 32 % de uso; cerca de 1,13 GiB de memória de vídeo |
| Memória do jogo | Pico de 2274 MiB |
| Avisos no log, na execução inteira | Três, todos do `ffmpeg` e já conhecidos: um `Increasing reorder buffer` e, no fim, dois `Failed to update header` |

**O que se viu:**

| O que foi conferido | Resultado |
|---|---|
| A HUD de casting | Ligada, na imagem ([item 29](../06-pontos-de-atencao.md#29-a-hud-de-casting-depende-de-arquivos-de-terceiros-no-volume-e-até-2026-12-24-só-tinha-sido-testada-com-bots)) |
| O painel do *ready-up* | Escondido |
| A câmera em terceira pessoa | Atrás do jogador, olhando para a frente, 10° para baixo |
| A câmera com a rodada em andamento | Planos em primeira e em terceira pessoa, revezando entre os sobreviventes |
| O diretor da câmera | Quando o único humano assumiu um sobrevivente e ficou atirando, a câmera foi para ele, em primeira pessoa, e ficou nele (duas capturas, com 9 s entre uma e outra) |
| A página de exibição do YouTube | A live tocando em 1920x1080, com o título certo |
| Depois do fim | O contêiner voltou a esperar, sem jogo aberto |

**O que esse teste não mostrou.** De novo, um jogador e alguns minutos.

| O quê | Situação |
|---|---|
| O interesse do infectado que acabou de tomar um corpo, ou que ataca | **Não visto em produção.** O fantasma de infectado do jogador não tomou corpo com comandos de console |
| O foco no Tank e o enquadramento dele com a câmera nova | Não vistos |
| Partes do mapa faltando em terceira pessoa ([item 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) | A hipótese continua por ver numa partida de verdade |
| Uma partida inteira, com oito jogadores | Não vista |
| O plugin `1.5.1` e a correção do programa ([a seção seguinte](#as-revisões-de-código-da-tarde-e-as-correções)) | Não estavam neste teste: o servidor de jogo tinha a `1.5.0`, e a imagem da revisão `651a247` é anterior à correção do programa |

### As revisões de código da tarde e as correções

Em 2026-12-25 houve **duas revisões de código** independentes: uma do plugin da câmera `1.5.0`, outra das mudanças do dia no programa e no site. As correções deste repositório são os commits que vêm depois do `651a247`.

| Onde | O que a revisão achou | A correção | Como foi testada |
|---|---|---|---|
| Plugin da câmera `1.5.1` | O ângulo que o plugin guarda para a câmera em terceira pessoa somava cada volta que o jogador mostrado dava, e nunca voltava. Nada de errado se via na imagem, mas dois laços rodavam uma vez a mais por volta acumulada, a cada frame | O ângulo guardado fica dentro de meia volta (de −180 a 180) | Servidor local com bots: o bot mostrado foi girado 24 vezes, 100° de cada vez (mais de seis voltas inteiras). Depois de cada giro, o ângulo guardado estava dentro de ±180 e era igual ao ângulo de visão do bot, com a inclinação de 10° para baixo |
| Plugin da câmera `1.5.1` | O interesse de quem "acabou de tomar um corpo" (60 pontos) ia também para um fantasma movido para os sobreviventes, numa troca de lados ou por um admin: a câmera cortava para um sobrevivente parado na sala segura | Só ganha esse interesse quem está no time dos infectados | Servidor local, forçando a marca de "era fantasma": num bot sobrevivente, o interesse ficou em 0; num bot infectado, foi 60, e 52,2 um segundo depois |
| Plugin da câmera `1.5.1` | Um plugin de *ready-up* mais antigo registra o mesmo nome de biblioteca **sem** a função que esconde o painel. Com ele, a chamada falhava a cada segundo durante o *ready-up*, o que também impedia a câmera de trocar de jogador | A chamada só é feita quando o plugin de *ready-up* tem mesmo essa função (`GetFeatureStatus` na native `ToggleReadyPanel`) | Servidor local em ZoneMod: a função foi encontrada; o painel ficou escondido com `stream_camera_hide_ready_panel 1` e apareceu com `0`; nenhum erro do plugin no log de erros do SourceMod |
| Programa | Durante uma live, um jogo que saiu do servidor era mandado entrar de novo, fosse qual fosse o jogo no servidor. Num servidor de jogo que reiniciasse no meio da live e voltasse como o jogo comum, a conta de transmissão entraria de novo e tomaria o lugar de um jogador, no ar, enquanto o tempo de terminar corria | O jogo só é mandado entrar de novo **enquanto o servidor tem um modo de partida** (`StreamDirector.WatchGameAsync`) | Teste unitário `AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack`. Com ele os testes unitários são 143, todos passando |
| Site | O nome do modo de partida ficava só na memória do site, e o jogo só o mandava quando uma rodada começava. Um site que reiniciasse no meio de uma rodada respondia "jogadores, mas sem modo de partida" até a rodada seguinte. Passado o tempo de terminar (300 s por padrão), o programa encerrava a transmissão que estava no ar e abria outra na rodada seguinte | A resposta sobre um servidor (`GET /api/v1/servers/{id}` e o estado ao vivo dele) tira o nome do modo do que o próprio servidor de jogo informa ao site a cada 30 s, enquanto o jogo não o manda | Testes unitários do site (1971, todos passando) |
| Site | `/youtube` e `/yt`, com um endereço de canal digitado com acento, respondiam erro 500: o servidor web recusa um cabeçalho de resposta com um caractere fora do ASCII (confirmado num servidor web de verdade) | O endereço vai codificado | Os mesmos testes unitários do site |
| READMEs | A frase sobre o Tank vivo dizia que a câmera só o deixava por algo mais forte. Isso vale **durante** um plano; quando um plano termina, a câmera pode ir para a ação de outro jogador, e volta | Corrigida nos três idiomas | — |

O `.smx` do repositório foi compilado de novo com o compilador do Linux (SourceMod 1.12.0.7260), como antes. O fonte do plugin passou de 566 para 574 linhas.

**O que não foi visto.** A `1.5.1` foi testada só no servidor local: o segundo teste de produção rodou com a `1.5.0` no servidor de jogo. A correção do programa tem teste unitário e não foi vista em produção: a imagem que estava na máquina quando esta página foi escrita, a da revisão `651a247`, é anterior a ela. As duas do site têm teste unitário.

**O que as revisões deixaram aberto, de propósito:**

| O quê | Onde está |
|---|---|
| Depois do foco no Tank, o primeiro corte não aplica a regra do "1,5 vez mais interessante" | [Item 36](../06-pontos-de-atencao.md#36-depois-do-foco-no-tank-qualquer-ação-leva-a-câmera-por-alguns-segundos) |
| A cada frame do servidor, o plugin pergunta a outro plugin, para cada cliente, se ele é uma conta de transmissão | [Item 37](../06-pontos-de-atencao.md#37-a-cada-frame-o-plugin-pergunta-a-outro-plugin-quem-é-a-conta-de-transmissão) |
| O nome do modo de partida antigo pode sobrar por alguns segundos depois de o modo ser descarregado | [Item 38](../06-pontos-de-atencao.md#38-o-nome-do-modo-de-partida-pode-sobrar-depois-de-o-modo-ser-descarregado) |
| Enquanto o YouTube recusa a transmissão, um jogo que fecha espera até 3 minutos para ser reaberto | [Item 39](../06-pontos-de-atencao.md#39-enquanto-o-youtube-recusa-a-transmissão-um-jogo-que-fecha-espera-até-3-minutos-para-ser-reaberto) |
| Uma ligação com a chave de stream que falha deixa uma transmissão órfã a cada tentativa | [Item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã) (já existia; não foi corrigido) |
| O que a produção ainda não mostrou com jogadores de verdade | [Item 5](../06-pontos-de-atencao.md#5-o-que-não-foi-testado) e [O que não foi testado](#o-que-não-foi-testado) |

**O ajuste do mesmo dia.** A primeira forma dessa correção lia um site que não respondeu como um servidor sem modo de partida: um jogo que saísse do servidor durante uma falha curta do site ficava de fora até o site voltar. A regra foi ajustada no mesmo dia: só o site **respondendo** "sem modo de partida" segura o jogo; sem resposta, ele entra de novo como sempre entrou. Teste unitário `AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`. Em 2026-12-25 o ajuste estava na publicado na noite de 2026-12-25, pelo pull request #11 ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#a-manutenção-blocos-3-a-8)).

### Os addons e as fontes instalados pelo programa (2026-12-25)

No fim da tarde de 2026-12-25 o programa ganhou um instalador de addons e de fontes ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)). **Quando os testes desta seção foram feitos, isso ainda não estava publicado:** a imagem de então não tinha o instalador. Ele foi publicado na noite desse dia (pull request #11), e o jogo carregou os addons instalados pela imagem publicada ([o teste de produção da noite](#o-teste-de-produção-da-noite-2026-12-25)). Três coisas foram testadas antes disso, todas no contêiner de verdade: a comparação dos addons visuais, o programa novo rodando uma vez, e um teste em produção com os addons na pasta.

**O programa novo no contêiner de verdade.** O programa, ainda não publicado, rodou **uma vez** dentro do contêiner da máquina, ao lado do publicado, e apontado para longe do site.

| Passo | O que se viu |
|---|---|
| A HUD de casting na lista | Baixada da Workshop. O arquivo é **byte a byte** o mesmo que tinha sido copiado à mão em 2026-12-24 (conferido com `cmp`) |
| Dois addons que já estavam em dia | Não foram tocados |
| A fonte na lista | 5 arquivos de fonte instalados, tirados do `.zip` do dafont. O da Highway Gothic Narrow tem o mesmo md5 do arquivo copiado à mão |
| Uma lista mais curta, sem o addon dos céus | O addon dos céus foi removido |
| A lista inteira de novo | O addon dos céus foi baixado de novo (47 MB) |
| O número `1` na lista | Recusado, com um aviso no log |
| O jogo | Ligou sozinho os arquivos novos: o `addonlist.txt` dele ganhou os nomes com `"1"` |

Depois disso, o arquivo da HUD copiado à mão foi apagado do volume: a HUD que o jogo carrega passou a ser a que o programa baixou.

**O que não foi testado:** o instalador dentro da **imagem publicada** (só existe depois do merge), o Compose com os dois arquivos de configurações na máquina (chega com a imagem nova), e um volume novo recebendo tudo do zero.

#### A comparação dos addons visuais

Antes de escolher, quatro conjuntos foram comparados no contêiner de verdade, com o jogo de verdade:

| Conjunto | Addons |
|---|---|
| 1 | Nenhum |
| 2 | Left 4 Dead 2 HD REMASTERED 2.0 (texturas e modelos) |
| 3 | O mesmo, mais o Informal Skyboxes v2 [Quality4Dead] w/o Color Correction |
| 4 | O mesmo do 2, mais o Informal Skyboxes v4 [Quality4Dead] |

**O método.** Quatro mapas locais (`c2m1`, `c5m1`, `c3m1`, `c8m1`). O jogo foi **reaberto para cada mapa**. A câmera foi pendurada num ponto conferido, com `noclip`, sem bots, e apontada em 4 direções. São 4 mapas × 4 direções × 4 conjuntos: **64 imagens**.

| O que se mediu | Resultado |
|---|---|
| Memória de vídeo da placa inteira, com o jogo num mapa local, sem addons | De 854 a 937 MiB |
| O mesmo, com as texturas HD | De 997 a 1076 MiB (cerca de 130 a 150 MiB a mais) |
| O mesmo, com os céus | Nada que se possa medir a mais |

| O que se viu | |
|---|---|
| As texturas HD | Mudam **pouco** à vista |
| Os dois addons de céu | Mudam **muito** o céu |
| O céu v4 | Além do céu, puxa as cores do mapa inteiro para o azul |

A escolha foi o conjunto 3: as texturas HD e o céu v2, que não mexe nas cores. O v4 ficou de fora.

> ⚠️ **Uma primeira comparação foi jogada fora.** Ela trocava de mapa **sem reabrir o jogo**, e as cores do mapa anterior vazavam para o seguinte. E os pontos não eram os mesmos: `getpos` e `setpos` diferem pela altura dos olhos (62 unidades). É por isso que o método acima reabre o jogo a cada mapa e confere o ponto.

Mais cedo no mesmo dia, oito addons visuais tinham sido experimentados e nenhum instalado ([item 29](../06-pontos-de-atencao.md#29-a-hud-de-casting-depende-de-arquivos-de-terceiros-no-volume-e-até-2026-12-24-só-tinha-sido-testada-com-bots)). A escolha desta seção veio depois, com a comparação.

### O terceiro teste de produção da tarde (17:00 a 17:10), com os addons

Das 17:00 a cerca de 17:10 de 2026-12-25, um terceiro teste **em produção**, com **um jogador de verdade** num servidor em ZoneMod. Como os outros registros de produção, isto é uma **observação datada**.

**Com o que rodou:**

| O quê | Qual |
|---|---|
| A imagem do contêiner | A publicada, de um commit anterior ao instalador: **sem** ele, e sem o ajuste da regra de reentrada |
| Os addons | Já estavam na pasta do jogo, deixados pelo programa novo na execução descrita acima: a HUD de casting (agora o arquivo da Workshop), as texturas HD e o céu v2 |
| O plugin da câmera no servidor de jogo | `1.5.0` |

**A linha do tempo:**

| Hora | O que aconteceu |
|---|---|
| 17:00:13 | `A match started` |
| 17:01:04 | A transmissão foi criada, e a captura começou |
| 17:02:07 | O envio foi aberto |
| Cerca de 17:10 | Fim do teste |

**O que se mediu:**

| Medida | Valor |
|---|---|
| Imagens novas por segundo, no *ready-up* | 55,8 e 53,2 |
| Imagens novas por segundo, com a rodada em andamento | 56,8 e 57,0 |
| Uso da placa | De 29 a 34 % |
| Memória de vídeo | De 1259 a 1261 MiB: cerca de 120 MiB a mais que os 1131 a 1137 MiB do [segundo teste da tarde](#o-segundo-teste-de-produção-da-tarde-1522-a-1536), sem os addons visuais |
| Memória do jogo | Pico de 2364 MiB |
| Avisos no log | Um, já conhecido, do `ffmpeg`: `Increasing reorder buffer` |

**O que se viu:**

| O quê | Resultado |
|---|---|
| A conta de transmissão com os addons | Entrou como *caster*. **Não foi recusada nem expulsa** pelo servidor |
| A HUD de casting | Na imagem, agora vinda do arquivo da Workshop |
| As texturas HD e o céu novo | Na imagem |

**O que este teste não mostrou:** o instalador dentro da imagem publicada (visto à noite, no [teste de produção da noite](#o-teste-de-produção-da-noite-2026-12-25)); uma partida inteira com 8 jogadores e os addons; outros modos de partida, além do ZoneMod.

### O vídeo da transmissão na página do servidor (2026-12-25, noite)

Na noite de 2026-12-25 o programa ganhou o **anunciador** (`BroadcastAnnouncer`): enquanto a transmissão está no ar no YouTube, ele diz ao site qual é o vídeo, e o site, numa mudança do repositório dele, mostra o vídeo na página ao vivo do servidor ([o código](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)). Esta seção registra o que foi testado **antes** da publicação, quando os dois lados ainda não tinham sido publicados. Os dois foram publicados na mesma noite, e o teste com os serviços de verdade está na [seção seguinte](#o-teste-de-produção-da-noite-2026-12-25).

O que foi testado:

| Parte | Como | Resultado |
|---|---|---|
| O anunciador: quando pergunta ao YouTube, quando avisa o site e quando avisa o fim | 9 testes unitários (`BroadcastAnnouncerTests`), com o site, o YouTube e o relógio falsos | Passam |
| As duas chamadas ao site (`PUT` e `DELETE api/broadcast/on-air`, com a chave de transmissão) | 3 testes unitários (`HubClientTests`), contra um manipulador HTTP falso | Passam |
| A pergunta ao YouTube ("a transmissão já está no ar?") | 3 métodos, 6 casos (`YouTubeBroadcastServiceTests`), contra um manipulador HTTP falso | Passam. Provam o que o programa **envia** e como lê uma resposta escrita no teste |
| O diretor chamando o anunciador até a fila esvaziar | 1 teste unitário (`TheSiteIsToldTheBroadcastIsOnTheAirUntilEverythingCapturedWasSent`) | Passa |
| O projeto inteiro | `dotnet test`, na noite de 2026-12-25, com o código de antes da publicação (sem `-c Release`, ao contrário das outras contagens desta página) | `Passed: 186`, nenhum falhando |
| O lado do site | Testes unitários do repositório do site e um teste local do site com um vídeo de exemplo | Pelo registro da mudança; não foram rodados para esta página |

O que **não** tinha sido testado até aí, e o que a seção seguinte mudou:

- **O programa e o site juntos.** Visto em produção, na mesma noite.
- **A pergunta ao YouTube de verdade.** Vista: o YouTube respondeu `live`. Quantas perguntas uma transmissão faz antes disso continua não medido.
- **Uma live de verdade tocando dentro da página.** Vista, depois de três correções. A primeira transmissão só apareceu pela saída do site (uma imagem e um botão para o YouTube). O papel dos recursos avançados do canal continua um **ponto aberto** ([item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)).
- **O vídeo saindo da página sozinho.** Visto no fim de uma transmissão de verdade. Depois de um programa que morre sem avisar (o site esquece o vídeo 90 s depois do último aviso): **não testado**.
- **Um site mais antigo que o programa**, que responde `404` ao aviso: **não testado** ([item 45](../06-pontos-de-atencao.md#45-o-anúncio-do-vídeo-só-serve-com-o-site-novo-no-ar)).

### O teste de produção da noite (2026-12-25)

Na noite de 2026-12-25 o que as seções acima descrevem foi publicado: o pull request #11 levou à `main` o instalador de addons e de fontes, o ajuste da regra de reentrada e o aviso do vídeo no ar; a imagem foi publicada; e o lado do site foi para produção. Três pull requests de correção vieram na mesma noite (#12, #13 e #14), todos na `main` e publicados.

O teste foi em produção, com tudo de verdade: uma partida, o servidor de jogo com modo de partida, transmissões **públicas** no YouTube e o site.

**O que se viu:**

| Parte | Resultado |
|---|---|
| A cadeia do vídeo no ar | Inteira: o programa perguntou ao YouTube, o YouTube respondeu `live`, o programa avisou o site, e a página ao vivo do servidor mostrou o painel do vídeo, abaixo dos botões dos servidores e acima do conteúdo que já existia |
| A página do outro servidor, sem transmissão | Sem painel |
| O log | `The broadcast is on the air. The site is told while it lasts.`, sem nenhum aviso sobre o site depois dela |
| O fim da transmissão | Depois de `The broadcast ended.`, o vídeo saiu da página sozinho |
| O contêiner trocado no meio de uma transmissão | O vídeo saiu da página na hora |
| A atualização da máquina com uma transmissão no ar | Não trocou o contêiner: disse que o servidor estava no ar e deixou para uma rodada seguinte. É o comportamento esperado |
| Os addons instalados pela imagem publicada (o HUD, as texturas em alta definição e o céu) | Carregados pelo jogo, conectado como narrador ao servidor de verdade, com modo de partida |
| A mira | Não aparecia na visão em primeira pessoa: o jogo de produção tinha `crosshair 0` salvo (o `cl_crosshair_alpha` já era 255, e não era a causa). Com `crosshair 1`, apareceu. A imagem publicada passou a abrir o jogo com `+crosshair 1`: um argumento vence o valor salvo |

**A incorporação: o que cada forma de pedir deu.** Para o vídeo tocar dentro da página do site, o YouTube precisa permitir a incorporação dele.

| O pedido | O que o YouTube fez |
|---|---|
| Nenhum: a transmissão criada sem dizer nada sobre incorporação (pull request #11) | A transmissão nasceu com "permitir incorporação" **desligado**. O player respondeu erro 150, e o site mostrou a saída dele: uma imagem da transmissão e um botão para o YouTube. Marcar "permitir incorporação" à mão no YouTube Studio, na transmissão já no ar, fez o vídeo tocar na hora |
| Na criação: `contentDetails.enableEmbed = true` (pull request #12) | Recusou a transmissão **inteira**: `400 invalidEmbedSetting` ("Embed setting was invalid"). Nenhuma transmissão começou |
| No vídeo (`videos.update`, `status.embeddable`), logo depois de criar a transmissão e ligar a chave (pull request #13) | Respondeu 200 e **ignorou** |
| No vídeo, quando a transmissão entra no ar (pull request #14) | **Funcionou.** A transmissão seguinte tocou dentro do site sozinha: o oEmbed do YouTube respondeu 200, e o player tocou |

> ⚠️ **Atenção: o teste não separa duas causas.** Mais cedo nesse dia o YouTube Studio mostrava os recursos avançados do canal como qualificados, mas **não** ativados. Mais tarde nessa noite, depois das duas falhas e antes do acerto, mostrava como **ativados**. Ninguém registrou a hora da mudança. Entre as falhas e o acerto mudaram, então, duas coisas: o momento em que o programa pede e, talvez, a ativação dos recursos. O teste não diz qual das duas decidiu, nem se as duas são necessárias. O que se pode dizer: a ajuda do YouTube lista a incorporação de transmissões ao vivo entre os recursos avançados de um canal; a marcação à mão, com a transmissão já no ar, funcionou; e outro projeto relata a mesma ordem, com a incorporação ligada só depois de a transmissão estar no ar ([item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)).

**A primeira transmissão saiu preta.** Na hora foi registrada como um defeito aberto; a causa foi provada, e o defeito corrigido, mais tarde na mesma noite ([a investigação](#a-investigação-da-transmissão-preta-noite-de-2026-12-25)). A primeira transmissão da noite, logo depois de o contêiner ser recriado com a imagem nova, mostrou o mundo do jogo **todo preto** por cerca de 12 minutos.

| O que se olhou | O que se viu |
|---|---|
| O console do jogo | Continuava desenhado |
| `cl_drawhud`, `r_drawvgui` e `r_drawworld` | Com os valores normais |
| A placa de vídeo e o codificador | Trabalhando |
| `retry` enviado ao console do jogo | A imagem voltou |
| Quatro inícios do jogo depois disso, na mesma noite (três depois de recriar o contêiner, um depois de fechar o jogo) | Todos com imagem: o defeito não se repetiu. É o que foi anotado na hora; a investigação mostrou depois que o que decidia era a partida ser nova, e não o contêiner ser recriado |
| Os comandos de início enviados de novo; `gameui_activate` e `gameui_hide` | Não trouxeram a tela preta de volta |

Quando esta tabela foi escrita, a causa não estava provada, e nada tinha sido corrigido. Não é mais assim ([item 46](../06-pontos-de-atencao.md#46-a-transmissão-de-uma-partida-nova-saía-preta) · [o Caso 20 do Runbook](../04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta)).

**O `getpos` durante o `retry`.** Nos cerca de 35 s em que o jogo recarregou, o `getpos` continuou respondendo a posição **anterior**, e não `0 0 0`. A regra do programa ("jogando" é o `getpos` responder uma posição diferente de `0 0 0`) só separa, então, o carregamento do jogo na **primeira** entrada de um processo do jogo. Numa reconexão ou numa troca de mapa, o programa tomava um jogo carregando por um jogo jogando e enviava os comandos durante o carregamento. Na hora, isso era uma pista sem prova; a investigação a confirmou, com outros comandos, e a regra mudou ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#numa-reconexão-o-getpos-não-zera) · [item 47](../06-pontos-de-atencao.md#47-o-jogo-aparece-como-ativo-no-servidor-antes-de-desenhar-a-partida)).

**O que veio depois do teste.** Uma revisão do pedido de incorporação (pull request #15) entrou na `main` na mesma noite: o pedido é repetido a cada anúncio, no máximo cinco vezes, até o YouTube aceitar; a resposta do YouTube é lida, e uma que deixa o vídeo fora dos outros sites vale como recusa; e a licença e as estatísticas públicas do vídeo voltam como foram lidas. Tem testes unitários (`dotnet test` mostrou `Passed: 196`). Em produção, o pedido foi conferido em mais duas transmissões da mesma noite ([abaixo](#o-site-e-o-pedido-de-incorporação-conferidos-de-novo-noite-de-2026-12-25)).

O que **não** foi testado:

- **Uma partida inteira, com 8 jogadores, com os addons.**
- **Duas transmissões ao mesmo tempo.** (Testado depois, em 2026-12-26.)
- **Uma transmissão privada ou não listada, de ponta a ponta**, com o pedido de incorporação. (Do lado do site, desde a v0.10.98, uma transmissão privada não aparece na página.)
- **O pedido na criação (`enableEmbed`) num canal com os recursos avançados já ativados.**
- **O pedido de incorporação recusado e repetido**, com o YouTube de verdade.

### A investigação da transmissão preta (noite de 2026-12-25)

A transmissão preta voltou nessa noite, e a investigação que veio depois achou a causa, passou por três correções que não seguraram e terminou numa que segurou. Os horários são aproximados. O relato de operação está no [Caso 20](../04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) do Runbook; aqui fica o que foi testado, e com que resultado.

**O que decidia: a partida nova.**

| Rodadas | A partida | A conta | A imagem |
|---|---|---|---|
| 19:12, 20:44 e 21:03 | **Nova**: o modo de partida tinha acabado de ser carregado, com a lista de casters vazia, e o jogo foi aberto do zero | Registrada como caster e mandada entrar de novo | **Preta**, nas três |
| 19:32, 19:52 e 20:06 | Já em andamento | Já era caster, e não foi mandada entrar de novo | Normal, nas três |

**O que foi medido.** Depois de ser mandada entrar de novo, a conta aparece como `active` na lista de jogadores do servidor cerca de 15 s antes de o jogo desenhar a partida: quatro medidas, de 14 a 16 s. Nesses segundos o quadro é preto, e o `getpos` responde uma posição fixa (o ponto em que o servidor pôs o jogador). Quando a imagem chega, a posição muda.

**A causa, por contraste.** Os comandos de abertura do programa, definidos na máquina, têm dois `mat_setvideomode`, para as fontes da HUD de casting.

| Experimento | Resultado |
|---|---|
| Os dois comandos enviados nos segundos pretos de um jogo aberto do zero (as três rodadas pretas acima) | A imagem ficou preta pelo resto da transmissão; só um `retry` a trouxe de volta |
| Uma partida nova **sem** os dois comandos (21:45) | A imagem veio depois dos 16 s |
| Os mesmos comandos enviados à mão, dois minutos depois | Nenhum efeito ruim |
| Os mesmos comandos enviados nos segundos pretos de um jogo que já estava na partida havia minutos (três experimentos, das 21:07 às 21:13) | Nenhum efeito ruim |

**As quatro correções.**

| Correção | O que mudou | Testes unitários | Em produção |
|---|---|---|---|
| Pull request #16 | O programa pergunta também o `name` e lê a linha da conta no `status`: sem `active`, o jogo está carregando | 199 | Partida nova às 21:03: **preta de novo**. O jogo fica `active` na lista antes de desenhar |
| Pull request #17, primeiro commit | Esperar a posição mudar em relação à vista durante o carregamento, por 1 minuto no máximo | 202 | Às 22:00: **preta de novo**. O programa confere a cada 15 s e muitas vezes não vê a posição do carregamento; a verificação anterior tinha visto a posição zero, e a posição "tinha mudado" |
| Pull request #18 | A primeira verificação que vê o jogo ativo só guarda a posição; `Playing` vem quando a posição muda, ou depois de 1 minuto. É a regra de hoje ([Cliente do jogo](../03-codigo/03-cliente-do-jogo.md#o-jogo-ativo-que-ainda-não-desenha)) | 204 | Às 22:11: **sem tela preta**, e outra cara do mesmo problema: o jogo ficou 3 minutos na tela de carregamento, com o servidor o listando como `active` e a posição zero; o programa desistiu (`The game did not join the server in time and will be started again.`) e abriu o jogo de novo; a segunda abertura, com a conta já caster, entrou com imagem, e a transmissão só começou depois de a posição mudar (22:16) |
| Pull request #19: o plugin da câmera `1.5.2` | O plugin só registra a conta como caster 10 s depois de o jogo dela dizer que está ativo (o evento `player_activate`). O `.smx` é o do compilador Linux 1.12.0.7260, e a conferência do workflow Plugins passou. Chegou aos servidores de jogo pelo pipeline do repositório do servidor de jogo, começado à mão logo depois do merge ([Plugin stream camera](../03-codigo/09-plugin-stream-camera.md#a-espera-antes-do-registro-152)) | Não tem: é um plugin do servidor de jogo | A rodada abaixo |

As expressões regulares da regra nova foram rodadas também contra uma resposta de verdade do console do jogo.

**As duas rodadas que provaram.** As duas com partida nova, plugin novo, jogo aberto do zero e os dois comandos de modo de vídeo no lugar. A primeira, das 22:29 às 22:33:

| Hora | O que aconteceu |
|---|---|
| 22:30:05 | A primeira entrada fica `active`, **com imagem** |
| 22:30:14 | Cerca de 10 s depois, o plugin registra a conta como caster, e ela é mandada entrar de novo |
| 22:30:30 | `active` de novo; a imagem fica preta por 14 s |
| 22:30:44 | A imagem chega |
| 22:31:11 | A câmera já está num jogador |
| 22:31:24 | O programa começa a transmissão, 1 min 51 s depois de abrir o jogo, e envia os comandos de abertura. A imagem continua: os quadros foram conferidos até as 22:33:10 |
| 22:33 | A transmissão entra no ar |

A segunda, das 22:34 às 22:38:

| Hora | O que aconteceu |
|---|---|
| 22:34:24 | O programa abre o jogo |
| 22:34:56 | A primeira entrada fica `active`, **com imagem** |
| 22:35:05 | O plugin registra a conta como caster, e ela é mandada entrar de novo |
| 22:35:21 | `active` de novo; a imagem ainda está preta |
| 22:35:37 | A imagem chega, 16 s depois |
| 22:36:00 | O programa começa a transmissão, 1 min 36 s depois de abrir o jogo |
| 22:37:38 | A transmissão entra no ar. A imagem continuou até o fim da observação, às 22:38:02 |

Foram **duas de duas**, com um jogador.

**O número da conta na lista de jogadores.** A reentrada que vem com o registro como caster (`ReconnectClient`) **mantém** o número: nas duas rodadas, o número foi o mesmo antes e depois. A conferência do número, no programa, só denuncia um jogo que saiu de verdade e entrou de novo.

**O fim da noite.** A última transmissão terminou sozinha: a partida acabou às 22:46:11; o programa fechou o jogo, parou a captura, enviou o minuto do atraso e encerrou a transmissão às 22:47:18; e o site tirou o vídeo da página.

O que **não** foi testado:

- **Uma partida inteira, com 8 jogadores.**
- **Uma troca de mapa durante uma transmissão**, com a regra nova.
- **Uma partida sem ninguém para assistir**: o limite de 1 minuto só tem testes unitários.
- **Duas transmissões ao mesmo tempo.** (Testado depois, em 2026-12-26.)
- **Uma transmissão privada ou não listada, de ponta a ponta.**
- **O teste do contêiner com o jogo substituto**, com a regra nova. O substituto responde sempre a mesma posição; pela leitura do código, a transmissão do teste só começaria depois do limite de 1 minuto.

### O contêiner parado e iniciado de novo (noite de 2026-12-25)

| O que foi feito | Resultado |
|---|---|
| `docker compose stop` e `docker compose up -d` no **mesmo** contêiner, sem recriá-lo (por volta das 21:42), com a imagem de então | O contêiner ficou reiniciando sem parar, com o log repetindo `E: [pulseaudio] main.c: Daemon startup failed.`. O servidor de som achou o arquivo de processo da execução anterior e não subiu |
| `docker compose up -d --force-recreate`, na hora | O contêiner voltou |
| O mesmo `stop` e `up -d`, com o script de início corrigido (pull request #17, segundo commit), às 22:24 e às 22:28 | O mesmo contêiner voltou e funcionou, nas duas vezes |

**Desligar e ligar a máquina com a correção** foi testado mais tarde nessa noite, às 23:29, e o contêiner voltou sozinho ([O reinício da máquina](#o-reinício-da-máquina)). O reinício da manhã desse dia tinha voltado sozinho com o script antigo, e por que ele não caiu no defeito não foi investigado ([Caso 21](../04-operacao/04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar) · [item 48](../06-pontos-de-atencao.md#48-um-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)).

### O site e o pedido de incorporação, conferidos de novo (noite de 2026-12-25)

| O quê | Como | Resultado |
|---|---|---|
| O pedido de incorporação do pull request #15 | Em produção, em mais duas transmissões dessa noite | Nas duas, a consulta oEmbed do vídeo respondeu `200`, e o log não trouxe o aviso `YouTube did not let the broadcast be played on other sites`. Como o YouTube aceitou, a **repetição depois de uma recusa** não foi exercitada: continua só com testes unitários |
| O site v0.10.98, com as correções de uma revisão, em produção | Num navegador, contra uma transmissão de verdade, por volta das 21:50 | O vídeo toca dentro da página. Esconder e mostrar o vídeo funciona, e a escolha é lembrada depois de recarregar. Com o script do player do YouTube preso, sem resposta, o caminho para o YouTube aparece depois do tempo limite do pedido da página. Uma transmissão privada não aparece na página |
| O nome do modo de partida depois de o modo ser descarregado | Visto por volta das 21:25, num teste | O site continuou mostrando o nome do modo por um tempo, o programa entrou no jogo comum, e a conta ficou no lugar de um sobrevivente ([item 38](../06-pontos-de-atencao.md#38-o-nome-do-modo-de-partida-pode-sobrar-depois-de-o-modo-ser-descarregado)) |

---

## O diretor da câmera (2026-12-25)

A versão `1.5.0` do plugin da câmera leva a câmera para a ação ([A ação: o interesse de cada jogador](../03-codigo/09-plugin-stream-camera.md#a-ação-o-interesse-de-cada-jogador)). Ela foi testada num dia em que o jogo de teste desta máquina estava ocupado com outro trabalho, então o teste foi montado **sem o jogo aberto**:

| Peça | Como foi no teste |
|---|---|
| Servidor de jogo | Um segundo servidor local, só para este teste, em modo de rede local, sem modo de partida, com quatro sobreviventes de bot no primeiro mapa de uma campanha |
| Conta de transmissão | Um cliente falso criado pelo próprio plugin, posto nos espectadores. Não havia jogo aberto: **nenhuma imagem foi vista** |
| Plugin | Uma cópia de teste, gerada a partir do fonte do repositório, que só muda três coisas: quem é a conta de transmissão, um registro de cada decisão da câmera num arquivo, e comandos de console para dar interesse a um jogador e pedir infectados. A cópia não está no repositório |
| Infectados | Bots, pedidos pelo console ou criados pelo próprio jogo. Nos cenários de uma classe só, um bot valeu o mesmo que uma pessoa, para o infectado de bot fazer o papel de um jogador; onde diz "bot valendo a metade", valeu o que vale em produção |
| O que foi conferido | O registro: para quem a câmera foi, em que modo, com que interesse e quando |

**As regras**, uma a uma, dando interesse a um jogador pelo console. Todas passaram na versão final:

| Regra | O que se viu |
|---|---|
| Sem ação, a câmera reveza | Com o tempo de cada plano entre 5 e 7 s: 5 planos em 40 s, de 7 s cada, nos quatro jogadores, nunca o mesmo duas vezes seguidas, em primeira e em terceira pessoa |
| Uma ação espera o plano completar 4 s | Interesse dado com o plano em 0,3 s: a câmera foi 3,7 s depois, em primeira pessoa |
| Sem a folga de 1,5 vez, a câmera não troca | Na tela um jogador com 57, outro com 40: a câmera ficou. Quando o da tela esfriou, foi para o outro |
| O interesse tem limite e cai pela metade a cada 5 s | 900 pontos pedidos viraram 200; 200 viraram 99,6 em 5,1 s |
| A câmera fica enquanto a ação está em quem está na tela | Plano de 5 s num jogador com 200: a câmera saiu aos 13,8 s, quando o interesse caiu abaixo de 30 |
| Um bot vale a metade | Bot com 50 pontos conta 25: nenhum corte |
| Com `stream_camera_director 0` a ação é ignorada | Interesse de 200 num jogador: nenhum corte; o revezamento seguiu (3 planos em 20 s) |
| Uma ação que acabou devolve a câmera | Ação de 60 pontos: a câmera foi em 0,7 s e saiu aos 5,5 s; um plano comum teria 25 s |
| No fim do plano a câmera vai para a outra ação | Dois jogadores com interesse alto, o da tela com mais: no fim do plano de 8 s a câmera foi para o outro |
| Uma rodada nova zera o interesse | Dois jogadores com 130: os dois em 0 depois de reiniciar a rodada |
| O jogador da tela sai do servidor, ou morre | A câmera estava em outro jogador no segundo seguinte, nas duas vezes |

**Os cenários de jogo**, com os sobreviventes parados, salvo onde diz o contrário:

| Cenário | O que a câmera fez |
|---|---|
| Hunter | Estava num sobrevivente havia 4,4 s. O pulo pegou outra sobrevivente (interesse 124): a câmera cortou para ela, em terceira pessoa, e ficou enquanto ela esteve presa e caída, cerca de 23 s. Quando ela morreu, foi para o Hunter, em primeira pessoa |
| Hunter, com bot valendo a metade | A câmera cortou para o agarrado, em terceira pessoa, com interesse 61 |
| Smoker | A câmera já estava na vítima, em primeira pessoa: passou para terceira quando ela foi puxada (interesse 120), e ficou |
| Jockey | Montou num sobrevivente logo depois de um corte: 4 s depois a câmera cortou para o montado, em terceira pessoa (interesse 107) |
| Charger | A câmera foi para o Charger, em primeira pessoa, na investida; 5 s depois, para o sobrevivente carregado, em terceira pessoa (interesse 126), e ficou até ele cair |
| Boomer | A câmera foi para o Boomer, em primeira pessoa, no vômito, e voltou ao revezamento 10 s depois, quando o interesse dele caiu abaixo de 30 |
| Um infectado toma um corpo e não ataca | A câmera foi para ele, em primeira pessoa, em 1 s, e voltou ao revezamento 5 s depois |
| Tank, sobreviventes lutando | A câmera estava no Tank, em terceira pessoa, 2,7 s depois de ele ser pedido, e ficou os 20 s do foco. Depois alternou: um sobrevivente caído, em terceira pessoa (5 s), o Tank (6 s), outro caído (6 s). Com o Tank morto, voltou ao revezamento |
| Witch, sobreviventes lutando | A câmera foi para quem a acordou, em primeira pessoa; 1 s depois ele caiu e ela passou para terceira (interesse 120). Ficou 13 s e voltou ao revezamento |
| Hunter contra sobreviventes que reagem | Os bots mataram o Hunter antes do pulo: o maior interesse foi 20 e a câmera não cortou |
| Horda, sobreviventes lutando | O interesse de um sobrevivente ficou entre 10 e 32. Bots atiram pouco: a horda quase não moveu a câmera |

Os cenários de Hunter, Smoker, Jockey e Charger sozinhos rodaram na primeira versão do dia. Depois deles vieram três ajustes (a ação que acabou devolve a câmera; o Tank vivo conta como ação; o infectado que toma um corpo vale 60 em vez de 35, e o tiro e o infectado comum morto valem um pouco mais). As regras, o Hunter com bot valendo a metade e as duas sessões abaixo rodaram na versão final.

**Duas sessões longas**, na versão final: os quatro bots jogando o mapa, o jogo criando infectados especiais e hordas, sem ninguém intervir.

| Medida | Bot valendo o mesmo que uma pessoa | Bot valendo a metade (como em produção) |
|---|---|---|
| Tempo medido | 271 s | 178 s |
| Cortes | 35 (7,7 por minuto) | 24 (8,1 por minuto) |
| Duração de um plano | Mediana 6,5 s, o mais longo 22 s | Mediana 6 s, o mais longo 20 s |
| Cortes para a ação / para o revezamento | 26 / 9 | 14 / 10 |
| Planos em infectados / em sobreviventes | 9 / 26 | 2 / 22 |
| Planos com menos de 4 s | 2, em infectados de bot (1 s e 3 s) | 1, num Hunter de bot (1 s) |
| Segundos com ação em que a câmera estava num jogador na ação | não medido | 92 de 105 (88%) |
| Segundos com alguém agarrado ou caído em que a câmera estava num agarrado ou caído | não medido | 46 de 53 (87%) |

Os planos com menos de 4 s não são cortes do diretor: são do jogador da tela que deixou de poder ser mostrado, e nos três o jogador era um infectado de bot. O registro não diz se ele morreu; a regra do jogador que morre, na tabela das regras, foi conferida à parte.

Em nenhum momento o SourceMod registrou erro do plugin. O `.smx` do repositório, compilado no Linux, foi carregado no mesmo servidor: versão `1.5.0`, rodando, com as duas ConVars novas; como ali não havia conta de transmissão de verdade, ele não dirigiu ninguém. Tudo isto foi feito com o diretor escrito sobre a `1.3.0`, antes de ele ser juntado à `1.4.0`: o `.smx` carregado era o daquele código, e esta rodada não passou pelo plugin com as duas coisas juntas (a câmera atrás do jogador e o painel do *ready-up* escondido, da `1.4.0`, mais o diretor).

> ⚠️ **O que este teste não mostra.** A **imagem**. Tudo acima é "a câmera foi para o jogador certo", lido de um registro; se os cortes ficam bons de assistir só se sabe olhando. Uma sessão com ataques o tempo todo teve um corte a cada 6 s, em mediana: pode ser rápido demais para quem assiste, e o ajuste é `stream_camera_action_seconds`. Os números do interesse foram escolhidos com bots, que atiram pouco e atacam sem pensar; com pessoas nos dois times eles podem pedir outros valores.

> 📌 **Em produção.** A `1.5.0` chegou aos servidores de jogo em 2026-12-25 (pull request #9), depois da `1.4.0`, e o servidor de produção a carregou (visto em `sm plugins list`). Isso prova que o plugin carrega lá, não que o diretor corta bem. O [teste de produção](#o-teste-de-produção-com-as-correções-1319-a-1331) das 13:19, pelo que ficou registrado, não exercitou o diretor. No [segundo teste da tarde](#o-segundo-teste-de-produção-da-tarde-1522-a-1536), com a `1.5.0` no servidor de jogo, um caso foi visto na imagem: quando o único humano assumiu um sobrevivente e ficou atirando, a câmera foi para ele, em primeira pessoa, e ficou. O infectado que toma um corpo ou ataca, o sobrevivente agarrado ou caído e o foco no Tank continuam testados só aqui, num servidor local com bots, pelo registro das decisões. A `1.5.1`, do mesmo dia, corrige três pontos achados numa revisão de código ([As revisões de código da tarde](#as-revisões-de-código-da-tarde-e-as-correções)).

---

## O que 2026-12-26 acrescentou

| O que | Como foi visto | Resultado |
|---|---|---|
| A porta de cliente por servidor (`+clientport`) | Um teste unitário (`TheGameIsStartedWithTheClientPortAndTheAddressInItsArguments`, 205 no total) e o jogo aberto à mão nos dois contêineres | O console respondeu `"clientport" = "27667"` no primeiro e `"27668"` no segundo, com a porta UDP aberta. O jogo aberto **pelo programa** com ela, numa partida: visto na tarde do mesmo dia, nas duas lives ao mesmo tempo (`+clientport 27667` e `+clientport 27668` nos argumentos dos dois jogos) |
| O segundo servidor | Montado de ponta a ponta na máquina do projeto | [Primeira configuração](../04-operacao/02-primeira-configuracao.md#um-segundo-servidor-de-jogo). Uma transmissão dele até o YouTube: vista na tarde do mesmo dia (linha de baixo) |
| A máquina dormir e acordar sozinha | À mão, uma vez: suspender pelo systemd com o alarme do relógio marcado | Dormiu e acordou três minutos depois; o contêiner não reiniciou, a placa de vídeo continuou desenhando nele e a Steam reconectou em meio minuto ([Preparar a máquina](../04-operacao/01-preparar-a-maquina.md#dormir-e-acordar-sozinha)). Uma noite inteira de ciclos: não testado |
| **Duas lives ao mesmo tempo**, uma por servidor de jogo, no mesmo canal | Em produção, das 14:43 às 15:10, com um jogador de verdade em cada servidor e **Mínimo de jogadores** baixado para 1 nos dois só para o teste (devolvido a vazio, o padrão de 4, no fim) | As duas abriram sozinhas, com um minuto de diferença, e entraram no ar cerca de três minutos depois de o jogo abrir (14:46:55 e 14:47:55). Encerraram sozinhas quando o mínimo voltou a 4. Avisos no log: só `Increasing reorder buffer to 2` no começo e os dois `Failed to update header` do fim. Com as duas no ar: cada jogo usou cerca de um núcleo inteiro e cada captura quase outro (88 %); a placa de vídeo ficou em 52 a 53 % de uso, 2,8 GB de memória, duas sessões de NVENC e 65 °C; a carga média da máquina ficou entre 5,7 e 7,9, em 8 núcleos lógicos. |
| A primeira live com **4 ou mais jogadores de verdade** | Em produção, às 15:25 do mesmo dia: uma partida de verdade começou no primeiro servidor, com 5 jogadores, e chegou a 7 | Abriu sozinha e entrou no ar em três minutos (15:28:19). O fim dela não foi acompanhado |
| O som, medido de novo depois de um relato de cortes e estalos | Gravações do som bruto, dos segmentos codificados e do que o YouTube entrega, nas três lives da tarde | Nenhum defeito reproduzido ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)). A causa foi achada no dia seguinte, no envio: essas medidas procuravam silêncios e quedas de nível, que o defeito não cria ([O que 2026-12-27 acrescentou](#o-que-2026-12-27-acrescentou)) |
| A imagem mais clara (`-vf eq=gamma=1.45`) | Numa transmissão de verdade, às 16:33: o filtro foi posto na captura em andamento, que o programa reiniciou sozinho | A mesma transmissão continuou, com um corte de cerca de 14 s, e a imagem de um mapa noturno ficou clara o bastante. Com o filtro, a captura ocupa cerca de 90% de um núcleo do processador (sem medida de antes para comparar). O brilho do próprio jogo (`mat_monitorgamma`) não mudou a imagem capturada |
| O som do jogo abaixo da voz (`+volume 0.7`) e a voz sem corte (`+voice_scale 1`) | Em transmissões de verdade, à tarde e à noite, com os valores postos pelo console do jogo em andamento e o som bruto gravado | `volume 0.5` abaixou o som do jogo em cerca de 7 dB; ficou `0.7`. Com `voice_scale 5`, 75 s gravados tiveram três falas de um jogador presas no teto mais da metade do tempo; com `1`, 90 s gravados logo depois não tiveram nenhuma ([ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão)). Como argumento do jogo: visto na mesma noite, com o jogo aberto à mão no primeiro contêiner, já recriado na imagem nova; o console respondeu `"volume" = "0.7"` e `"voice_scale" = "1"` |

## O que 2026-12-27 acrescentou

O dia achou a causa do som áspero das lives e provou a correção. A história inteira, com as medidas e o jeito de repetir o teste, está no [ponto de atenção 49](../06-pontos-de-atencao.md#49-a-voz-dos-jogadores-sai-picotada-na-transmissão). O dia também trouxe a versão `1.6.0` do plugin da câmera um addon novo e a fonte do chat maior, que só funcionou na segunda tentativa, nas últimas linhas da tabela.

| O que | Como foi visto | Resultado |
|---|---|---|
| **Onde o som estraga** | Em produção, das 08:53 às 09:37, no segundo servidor, com um jogador de verdade e **Mínimo de jogadores** baixado para 1 só para o teste (devolvido a vazio no fim). Tiros e uma fala do personagem, com o som bruto gravado no contêiner, os segmentos copiados e o som da mesma live tocado no YouTube | O enviado bate com o bruto (de 17 a 28 dB entre o som e o ruído somado, sem deslize no tempo). O que o YouTube toca **não bate** (de -3 a 0 dB), com os mesmos níveis em cada faixa de frequência. O mesmo trecho tocado duas vezes dá gravações iguais (52 dB): a diferença está no que o YouTube entrega |
| **Um tom de teste na live** | Na mesma live: 1 kHz, depois cinco tons juntos, depois 3 kHz, tocados no servidor de som do contêiner, e medidos no bruto, no enviado e no arquivo de som que o YouTube entrega (decodificado fora do navegador) | Bruto e enviado: 1000 Hz exatos. YouTube: a linha mais forte em **922 Hz**, com linhas a mais ao lado; o tom de 3 kHz saiu em 2766 Hz. O som estava sendo lido a 44,1 kHz em vez de 48 kHz |
| **O começo do que é enviado** | O FLV remontado no contêiner a partir dos segmentos, com os argumentos do envio, e lido byte a byte | Dois cabeçalhos de som: o primeiro, no instante zero, **vazio**; o segundo, 9 ms depois, com `11 90` (AAC-LC, 48 kHz, estéreo). Com `-flvflags aac_seq_header_detect`, o primeiro já sai com `11 90` |
| **A correção numa live de verdade** | Em produção, das 09:42 às 09:50, no primeiro servidor, com o mesmo jogador, o argumento posto à mão no contêiner só para o teste (tirado no fim) e o mesmo tom, mais alguns tiros | No arquivo que o YouTube entrega: 1000 Hz exatos, sem linhas a mais; os cinco tons nas frequências e no nível tocados; os sons do jogo a 13 dB do bruto (o normal de uma segunda compressão), sem deslize no tempo. No log, `AAC sequence header: 11 90.` na abertura do envio |
| O que sobrou no tom | A mesma medida, no trecho de 1 kHz da live corrigida | Sete ajustes de 0,33 ms no tempo em 11 s, e nenhum nos 25 s seguintes. Não existem no som bruto. Não investigado |
| Os testes unitários | `dotnet test`, com o argumento novo | 205 passando. Nenhum deles olha os argumentos do envio: a prova desta correção é a live |
| **A correção publicada, numa live** | Em produção, a partir das 10:49, no primeiro servidor: a primeira live aberta pela imagem publicada, com o dono do projeto jogando sozinho e **Mínimo de jogadores** baixado para 1 só para o teste | A linha `AAC sequence header: 11 90.` no log, na abertura do envio, e o argumento no `ffmpeg` em execução. Quem relatou o chiado ouviu a live e achou o som mais limpo, aparentemente resolvido |
| O plugin da câmera `1.6.0` | Servidor local só com bots, sem o jogo aberto, pelas decisões da câmera escritas num registro, ao lado da `1.5.2` | Um infectado sempre em terceira pessoa, nenhum corte entre quem agarra e quem é agarrado (visto com um Jockey), e os dois padrões novos lidos do console. A imagem e jogadores de verdade: não vistos. O registro inteiro está em [Os infectados em terceira pessoa](#os-infectados-em-terceira-pessoa-2026-12-27), logo abaixo |
| O addon Manlet Nick | No contêiner do segundo servidor, com o arquivo copiado à mão para a pasta de addons e o jogo aberto à mão num mapa local (`c2m1_highway`), com bots; a tela retratada com o `ffmpeg -f x11grab`, olhando o Nick pelos olhos de outro sobrevivente | O jogo ligou o addon sozinho, e o Nick aparece bem menor que os outros sobreviventes, de perto e de longe. Numa transmissão de verdade, com a câmera do plugin: não visto |
| O addon Manlet Nick, instalado pelo programa | Em produção, às 12:01, nos dois contêineres, depois de o número entrar na lista da máquina e de os contêineres serem recriados | A linha `The addon Manlet Nick (Workshop item 2687750861) was installed.` no log dos dois, e o `workshop_2687750861.vpk` na pasta de addons, igual byte a byte ao arquivo do teste. A cópia feita à mão foi apagada em seguida |
| Uma fonte de chat maior, para quem assiste | No contêiner do segundo servidor, com o jogo aberto à mão num mapa local, com bots, e linhas escritas no chat. O `resource/chatscheme.res` do jogo foi copiado com as fontes `ChatFont` e `Default` maiores (de 22 para 30) e tentado de quatro jeitos: num `.vpk` próprio na pasta de addons, solto em `left4dead2/resource`, solto em `update/resource` (a primeira pasta em que o jogo procura) e ali de novo com o nome exato que o jogo pede. O tamanho foi conferido na tela e no comando `vgui_spew_fonts` | **Não funcionou.** Em todas as tentativas o `vgui_spew_fonts` seguiu mostrando a `ChatFont` do `ChatScheme` com 22, e uma fonte de marca posta no arquivo nunca apareceu na lista: o jogo só leu esse arquivo do pacote dele. O `show_addon_metadata` mostrava o `.vpk` de teste carregado. O `hud_reloadscheme` e o `ui_reloadscheme` não releram o arquivo. Trocar a resolução com `mat_setvideomode`, para forçar a releitura, **travou o jogo** na tela de carregamento, sem responder ao console: ele foi encerrado à força e depois abriu e fechou normalmente. Nada ficou instalado. Não testado: ampliar só a área do chat na captura |
| A fonte de chat maior, de novo, e o `ChatFontInstaller` | No mesmo contêiner, à tarde. A página de um addon da Workshop que aumenta fontes explica a falha da manhã: o jogo lê as fontes antes de carregar os addons, e só as relê quando o modo de vídeo é definido de novo. Com o `.vpk` de teste na pasta de addons e o jogo aberto à mão, os dois comandos que a produção já manda (`mat_setvideomode 1920 1080 0` e `mat_setvideomode 1920 1080 1`) foram enviados **no menu**, e depois um mapa local foi carregado. O mesmo foi repetido com o arquivo montado pelo `ChatFontInstaller` a partir do pacote do jogo de verdade, com `160` | **Funcionou.** O `vgui_spew_fonts` passou a mostrar a `ChatFont` com 35 em vez de 22, e o chat ficou maior na tela, com o arquivo de teste e com o do programa (os dois têm o mesmo esquema, byte a byte). Os mesmos comandos como argumentos de abertura do jogo (`+mat_setvideomode`) **não** valem: a fonte ficou em 22. Enviados **dentro de um mapa local**, eles travaram o jogo de novo, duas vezes. A caixa do chat não cresce: cabem menos linhas. Os 219 testes unitários do programa passam, 14 deles do `ChatFontInstaller`. Não visto: a fonte maior depois de entrar num servidor de verdade, que é quando a produção manda os comandos, nem uma transmissão com ela |
| A fonte de chat maior em produção | Depois da publicação (pull request #39 e a configuração `160` nos dois servidores), no começo da noite. **1.** Os dois contêineres, recriados com a imagem nova, montaram o `stream_chat_font.vpk`, igual byte a byte ao arquivo testado à tarde. **2.** No contêiner do segundo servidor, com o jogo aberto à mão e o servidor de produção vazio e sem transmissão (a conta entra como um jogador comum, não como caster): os dois comandos depois de entrar, como numa transmissão; e, numa segunda vez, os dois comandos no menu, antes de entrar. **3.** Num servidor local em ZoneMod, com o cliente de teste em 1280x720, a mesma sequência, e depois com a conta registrada como caster por `sm_caster`. **4.** A primeira transmissão de verdade, às 19:00, no servidor 1, com 12 jogadores: doze imagens da tela do jogo tiradas no contêiner, sem tocar no jogo | **Funcionou na transmissão.** 1: a linha `The addon of the chat font was built` nos dois logs. 2: sem ser caster, os comandos enviados dentro do servidor deixaram a fonte em 22; enviados no menu, levaram a 35, e os 35 ficaram ao entrar e ao entrar de novo, até os comandos serem repetidos lá dentro, quando voltou a 22. O jogo não travou em nenhuma das vezes. 3: igual no servidor local (14 no menu, 22 depois dos comandos, 14 depois de repeti-los dentro do servidor); como caster a fonte **não** cresceu ali, e o motivo não foi achado. 4: na transmissão, com a conta caster pelo plugin da câmera, as linhas do chat tinham 38 pixels de uma à outra, o mesmo do teste com 35. Não medido: o `vgui_spew_fonts` durante a transmissão, para não mexer no console do jogo no ar |

## O que 2026-12-28 acrescentou

Quatro addons da Workshop foram experimentados no contêiner do segundo servidor, copiados à mão para a pasta de addons, com o jogo aberto à mão em mapas locais, com bots, e a tela retratada com o `ffmpeg -f x11grab`. O jogo ligou os quatro sozinho, e nenhum arquivo deles repete o de um addon já em uso. No fim, tudo o que o teste pôs na máquina foi apagado. Nada disto foi visto numa transmissão de verdade.

| O addon | Como foi visto | Resultado |
|---|---|---|
| Bill The Insane Rat (`2988139377`) | No `c8m1_apartment`, pelos olhos do Bill e de fora | O Bill é um rato em terceira pessoa, e em primeira pessoa aparecem as patas dele com a pistola e com a escopeta |
| HD Smoother Loading Icon (`2888955831`) | A tela de carregamento de um mapa, com e sem o addon | O ícone é outro e mais nítido. A animação não foi vista: só imagens paradas |
| HD RNG Stuffed Animals (`793890031`) | No `c2m2_fairgrounds`, nas prateleiras das pelúcias, com e sem o addon | Funciona, com uma condição: o addon só sorteia a estampa quando a pelúcia é vista de longe (cerca de 600 unidades). Chegando de longe, apareceram tigres e polvos no lugar dos elefantes e jacarés. Com a câmera posta direto ao lado delas, ficaram **invisíveis** |
| Alien Shooter HD crosshair (`3005536744`) | Em primeira pessoa, com `cl_crosshair_alpha` em 255 e em 0, como o autor pede | **Não funcionou, e ficou de fora.** Com 255 aparece só a mira do jogo; com 0, nenhuma. A página dele avisa que precisa de uma HUD com suporte a mira própria, e a The Neutral Casting HUD não tem |
| Os três primeiros, instalados pelo programa | Em produção, às 09:02, nos dois contêineres, depois de os números entrarem na lista da máquina e de os contêineres serem recriados | As linhas `was installed.` dos três e `The addon workshop_2687750861.vpk left the list and was removed.` (o Manlet Nick) no log dos dois, e os três arquivos iguais byte a byte aos do teste |

## O que 2026-12-29 acrescentou aos addons

O addon Ellis The Insane Rat (`3000749287`), do mesmo autor do Bill The Insane Rat, foi experimentado do mesmo jeito que os de 2026-12-28: no contêiner do segundo servidor, copiado à mão, com o jogo aberto à mão no `c2m1_highway`, com bots, ao lado dos addons já em uso. O jogo o ligou sozinho, e nenhum arquivo dele repete o de outro addon em uso. O Ellis é um rato preto de boné em terceira pessoa, e em primeira pessoa aparecem as patas dele com a arma. Não foi visto numa transmissão de verdade.

## A HUD da transmissão (2026-12-30)

O jogo de verdade no contêiner, em 1920x1080 a 60 quadros por segundo, num servidor de teste em ZoneMod com bots, um site e um destino RTMP de mentira ([A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md)).

| O que | Resultado |
|---|---|
| Os dados chegam pelo `console.log` | Um conjunto a cada 0,5 s, inteiro |
| A HUD no vídeo já codificado | Certa nos dois tempos do mapa, com um Tank, um sobrevivente caído, um na última vida e um morto |
| Um Tank de bot com o time dos infectados cheio | **Defeito achado e corrigido:** ele era o quinto do time e ficava sem o cartão. Tem teste unitário |
| Fim da partida | A captura parou, o jogo fechou e a fila foi enviada até o fim |
| Quadros | 1200 em 20 s de vídeo, 1169 deles diferentes do anterior |
| Processador | Sem diferença mensurável no `ffmpeg` e no servidor de jogo; o programa usa de 5% a 9% de um núcleo ([a tabela](../03-codigo/14-hud-da-transmissao.md#o-que-custa)) |

**No mesmo dia, em produção:** uma transmissão não listada no YouTube, pelo caminho inteiro (o site, o servidor da comunidade em ZoneMod, a máquina e o canal), com uma conta jogando ao lado de 3 bots.

| O que | Resultado |
|---|---|
| Começo | O programa viu a partida sozinho às 09:57:04 e pôs a transmissão no ar às 09:58:41 |
| A HUD no YouTube | Certa em 1920x1080, no ready-up (sem os cartões) e com a rodada ao vivo |
| Quadros | 1200 em 20 s de vídeo; com a câmera girando, o jogo desenhou 60 imagens novas por segundo |
| O servidor de jogo, 10 s por medida | 21% e 26% de um núcleo com o plugin; 26% e 23% sem ele. A diferença é ruído |
| Fim | O jogo fechou às 10:08:20, depois dos 5 minutos sem jogadores, e a transmissão terminou às 10:09:25, com a fila vazia |

**O desenho de hoje, ainda no mesmo dia** (o da The Neutral Casting HUD, com o plugin `1.1.0`):

| O que | Como | Resultado |
|---|---|---|
| O dano dos infectados | Servidor de teste em ZoneMod, com o jogo de verdade | Igual à vida perdida em cada golpe (10, 7, 15, 4, 25 e 24). O golpe que derruba não entra |
| A conexão | O mesmo | 12 a 16 ms, contra 14 a 15 no `status` do servidor |
| Os pontos de distância | O mesmo | **Defeito achado e corrigido:** com o Tank vivo o ZoneMod zera o máximo do mapa; o plugin guarda o último. Também guarda a distância depois do fim da rodada |
| O controle do Tank | O mesmo | Um Tank que nasceu sozinho e foi para um jogador contou o primeiro controle. O segundo só foi visto com dados inventados |
| O painel do `spechud` | O mesmo | Não aparece para a conta de transmissão |
| O servidor de jogo, com e sem o plugin | Três pares de medidas | 37,8% e 40,8%; 29,8% e 31%; 22,2% e 25,5% de um núcleo. A diferença é ruído |
| 23 situações no vídeo | Transmissão não listada no YouTube, com o jogo num mapa local com bots e um arquivo de dados inventados no lugar do `console.log` | Todas certas |
| Quadros e processador | Na mesma transmissão | 480 em 8 s; `ffmpeg` com 116% de um núcleo, o programa com 1,2% |
| A faixa do alto 15% menor | Depois da transmissão: testes unitários e um quadro montado pelo filtro do `ffmpeg` da imagem | Certa. Não foi vista numa transmissão |
| O painel do jogador que a câmera mostra | O mesmo, com o painel de baixo: 25 cenas e quadros montados pelo filtro do `ffmpeg` sobre telas do jogo. O filtro com a faixa de baixo de 152 px, e não 70, levou o mesmo tempo em 300 quadros (5,6 s contra 5,5 s, num computador comum) | Certo |

**Numa partida de verdade, na mesma tarde,** com jogadores nos dois times, em quadros da tela do contêiner com a HUD por cima:

| O que | Resultado |
|---|---|
| As listas, o placar, o bônus, o progresso, as armas e a conexão | Certos |
| O painel do jogador que a câmera mostra | **Defeito achado e corrigido:** o painel e a marca ficavam por cima da fila de infectados do próprio jogo. Os testes com bots não a mostraram, porque ela só lista jogadores |
| `hidepanel specgui` | No jogo de verdade, num mapa local, com a conta de espectador: as faixas cinzas somem e continuam fora ao trocar de jogador e de câmera; num mapa novo elas voltam, e o comando as tira de novo |
| `hud_zombieteam 0` | No jogo de verdade, num mapa local, com a conta no time infectado: a fila some, continua fora depois de trocar de time e volta com `1` |

**A recarga da habilidade em barra** (no mesmo dia): testes unitários e as imagens deles.

**Os tempos contados no programa** (plugin `1.3.0`, no mesmo dia): testes unitários, e o programa lendo por 25 s um arquivo escrito como o do jogo, com cada segundo medido na imagem.

**O meio da faixa do alto em três blocos, a barra do caminho que não recua e o painel de baixo mais fino** (no mesmo dia): testes unitários e as imagens deles, uma delas sobre uma tela do jogo.

**Não testado:** a passagem do Tank de um jogador para outro, e a barra da recarga, os tempos do programa, o meio em três blocos, a barra que não recua e o painel de baixo mais fino no jogo de verdade.

## Os infectados em terceira pessoa (2026-12-27)

A versão `1.6.0` do plugin da câmera mostra um infectado sempre em terceira pessoa ([`Direct` e `Show`](../03-codigo/09-plugin-stream-camera.md#direct-e-show-linhas-386-a-437)). O pedido veio de quem assistiu às lives: a investida de um Charger vista pelos olhos dele mostrava pouco mais que o braço. O teste foi montado como o do [diretor da câmera](#o-diretor-da-câmera-2026-12-25), **sem o jogo aberto**:

| Peça | Como foi no teste |
|---|---|
| Servidor de jogo | O servidor local, em modo de rede local, sem modo de partida, só com o plugin de teste carregado, com quatro sobreviventes de bot no primeiro mapa de uma campanha. Uma rodada no modo cooperativo e outra no modo versus, que é o dos servidores de verdade |
| Conta de transmissão | Um cliente falso criado pelo próprio plugin, posto nos espectadores: **nenhuma imagem foi vista** |
| Plugin | Duas cópias de teste, uma gerada do fonte da `1.5.2` e outra do fonte da `1.6.0`, com as mesmas mudanças: quem é a conta de transmissão, um registro de cada troca da câmera, um bot valendo o mesmo que uma pessoa e um comando de console para pedir um infectado. As cópias não estão no repositório |
| Planos | 3 a 4 s cada (`stream_camera_min_seconds` e `stream_camera_max_seconds`), para caberem muitos em pouco tempo |

O que o registro mostrou, no modo versus salvo onde diz o contrário:

| Cenário | `1.5.2` | `1.6.0` |
|---|---|---|
| Revezamento só entre sobreviventes, chance de terceira pessoa em 0 | 2 planos, os dois em primeira pessoa | 4 planos, todos em primeira pessoa |
| O mesmo, com a chance em 100 | 5 planos, todos em terceira pessoa | 5 planos, todos em terceira pessoa |
| Revezamento só entre infectados parados (um Hunter e um Charger), chance em 0 | 6 planos, todos em **primeira** pessoa | 6 planos, todos em **terceira** pessoa. No modo cooperativo, com um Smoker, um Charger e um Boomer: 6 planos, todos em terceira |
| Um Charger investe | 3 cortes para o Charger, em **primeira** pessoa; o sobrevivente atingido, em terceira | No modo cooperativo: o Charger em **terceira** pessoa; o sobrevivente atingido, em terceira |
| Um Smoker puxa | Não atacou no tempo do cenário | No modo cooperativo: o Smoker em **terceira** pessoa; o puxado, em terceira |
| Um Jockey monta | O montado em terceira pessoa; o Jockey em **primeira** | O montado em terceira pessoa; o Jockey em **terceira**, nos dois modos |
| O Tank nasce | Tank em terceira pessoa | Tank em terceira pessoa |

Em nenhuma das rodadas o SourceMod registrou erro do plugin. No fim, o `.smx` do repositório, compilado no Linux, foi carregado no mesmo servidor: versão `1.6.0`, rodando. Os 205 testes unitários do programa passaram; eles não tocam o plugin.

### O agarrão como uma cena só

A `1.6.0` também deixa de cortar entre quem agarra e quem é agarrado ([`IsHolding` e `IsHoldingASurvivor`](../03-codigo/09-plugin-stream-camera.md#quem-segura-quem-isholding-e-isholdingasurvivor-linhas-592-a-616)). O cenário, no modo versus: o infectado nasce parado, a câmera vai para ele num plano de 25 s, e só então ele é solto para atacar; os sobreviventes ficam parados por mais 14 s, para o agarrão durar. As duas cópias de teste, a de antes e a de depois da regra, registram também quando um sobrevivente fica preso e quando é solto.

| Cenário | Antes da regra | Com a regra |
|---|---|---|
| A câmera no Jockey, e ele monta um sobrevivente | 12 s depois de solto, a câmera **cortou** para o montado, em terceira pessoa | Duas rodadas: o sobrevivente ficou preso 14 s numa e 9 s na outra, e a câmera **ficou** no Jockey o tempo todo; só saiu quando o agarrão acabou |
| A câmera no Smoker, e ele puxa um sobrevivente | 10 s depois de solto, a câmera **cortou** para o puxado; 10 s depois, voltou ao Smoker | Não visto: nas duas tentativas o Smoker não nasceu |
| A câmera no Charger ou no Hunter | O bot não agarrou ninguém no tempo do cenário | O Charger não agarrou ninguém no tempo do cenário |
| A câmera em outro jogador, e um Jockey monta um sobrevivente | A câmera foi para o montado e ficou 24 s; depois de ele ser solto, foi ao Jockey e voltou ao sobrevivente | O mesmo: a regra só vale enquanto o agarrão dura |

A última linha mostra o que a regra **não** muda: depois que o agarrão acaba, o infectado e o sobrevivente voltam a ser dois jogadores com interesse alto, e a câmera ainda pode ir de um ao outro.

Uma vez, numa troca de mapa entre dois cenários, o servidor de teste fechou sem registrar erro, nem no SourceMod nem no Windows; aberto de novo, rodou os cinco cenários seguintes sem repetir. A causa não foi achada. Até ali o mesmo servidor tinha feito umas vinte trocas de mapa seguidas com um cliente falso nos espectadores, o que um servidor de verdade não faz.

### Os dois padrões novos

A `1.6.0` também muda dois valores de partida: `stream_camera_action_seconds` vai de 4 para **6** e `stream_camera_third_person_chance` de 30 para **50**. Num servidor aberto do zero, só com o `.smx` do repositório, o console respondeu `6` e `50`, com o plugin na versão `1.6.0`, rodando. São gostos de quem assiste, e não regras: o efeito deles só se julga numa live, e os dois mudam com `sm_cvar`, sem compilar de novo. Um servidor que já definiu um deles num arquivo de configuração fica com o valor que definiu.

O que ficou de fora, sem enfeite:

- **A imagem.** Tudo acima é "a câmera foi para o jogador certo, no modo certo", lido de um registro. Como o infectado fica enquadrado por trás, classe por classe, só se sabe olhando uma live.
- **Jogadores de verdade.** Os infectados eram bots. O Hunter, o Boomer e a Spitter de bot não atacaram no tempo dos cenários de ataque; o Charger e o Smoker da `1.6.0` só atacaram na rodada do modo cooperativo. O revezamento, que não depende do ataque, cobriu o Hunter, o Charger, o Smoker e o Boomer.
- **Uma diferença entre os modos, só do teste.** No modo cooperativo, o jogo tirava a câmera do cliente falso de cima de um infectado a cada segundo, e o plugin a punha de volta; no modo versus isso não aconteceu. As lives de verdade são no modo versus, com uma conta de verdade, e nelas a câmera já ficava nos infectados.


## A live de teste de 2027-01-01

Foi a primeira vez em que três coisas da revisão de dezembro rodaram contra o YouTube de verdade: a transmissão **apagada** porque nunca entrou no ar, a transmissão **nova** depois de o YouTube encerrar uma no meio da partida, e o **limite** de transmissões por partida, que nesse dia passou a vir do site. Foi em produção, no segundo servidor, com a imagem do commit `44fb126` e o site v0.10.119.

**A montagem.** Um jogador só, o dono do projeto, entrou no servidor. Só durante o teste, a transmissão do segundo servidor ficou assim no site: **Mínimo de jogadores** em 1, **Não listada** e **Máx. por partida** em 2. O primeiro servidor não foi tocado. As horas são as do log do programa.

| Hora | O que foi feito | O que o programa registrou |
|---|---|---|
| 13:55:44 | O jogador entrou no servidor | `A match started on ...` |
| 13:57:21 | | `The broadcast "..." started. It reaches the viewers 00:01:00 late.` |
| 13:57:37 | `docker compose stop servidor-2`, 16 s depois de a transmissão ser criada, antes de qualquer vídeo ser enviado | `The capture was stopped.` e, às 13:57:40, `The game was closed.` |
| 13:57:43 | | `The broadcast never went on the air and was removed from YouTube.` O contêiner saiu com código 0, 6 s depois do pedido de parada |
| 13:58:31 | `docker compose start servidor-2` | A partida vista de novo às 13:59:02; outra transmissão criada às 13:59:53; `The stream was opened.` às 14:00:56; `The broadcast is on the air.` às 14:01:32 |
| 14:02:28 | O `ffmpeg` do envio foi congelado (`kill -STOP`): a conexão com o YouTube continua aberta e nada mais é enviado | Nada |
| 14:04:39 | | O erro `YouTube ended the broadcast in the middle of the match. The match goes on in a new one.`, 2 min 11 s depois do congelamento |
| 14:04:55 | | Transmissão nova criada; `The stream was opened.` às 14:05:58; `The broadcast is on the air.` às 14:06:34 |
| 14:07:03 | O `ffmpeg` do envio da transmissão nova foi congelado | Nada |
| 14:08:38 | | O erro `YouTube ended the broadcast in the middle of the match, which already had 2 broadcasts. The rest of the match is not broadcast.`, 1 min 35 s depois do congelamento; `The capture was stopped.`; às 14:08:41, `The game was closed.` |
| até 14:12:00 | O jogador continuou no servidor | Nada: nenhum jogo aberto e nenhuma transmissão criada em 3 min 22 s |
| 14:12:50, mais ou menos | No site, o limite voltou a vazio (3), com a partida ainda dentro do tempo de terminar: o jogador tinha saído cerca de meio minuto antes | Às 14:12:53, `A match started on ...`: o jogo aberto de novo, para uma terceira transmissão |
| 14:13:49 | `docker compose stop servidor-2`, antes de a transmissão ser criada, e `start` em seguida | `The game was closed.` Nenhuma transmissão criada |

### O que a live mostrou

- **O YouTube aceita apagar uma transmissão que nunca entrou no ar.** Ela tinha sido criada e ligada à chave de stream 16 s antes, e não tinha recebido vídeo. O programa só escreve `...was removed from YouTube.` depois de o YouTube aceitar o pedido. O log não diz qual estado o YouTube respondeu (`created` ou `ready`), nem o código da resposta. A parada inteira levou 6 s, dentro dos 45 s que o Compose dá.
- **O YouTube encerra sozinho a transmissão que fica sem vídeo, e responde `complete`.** O programa soube 2 min 11 s e 1 min 35 s depois de o vídeo parar. Como ele pergunta uma vez por minuto, o YouTube esperou entre 1 e 2 minutos. Na página do YouTube as duas transmissões ficaram como "Este evento ao vivo foi encerrado", com 86 s e 64 s de vídeo: a gravação acaba onde o vídeo parou de chegar.
- **A transmissão nova entra no ar em cerca de dois minutos.** Foi criada 16 s depois do erro, o envio abriu um atraso depois (63 s), e o YouTube a deu como no ar 1 min 55 s depois do erro. Da parada do vídeo até a transmissão nova no ar passaram 4 min 06 s. A página do servidor, no site, trocou o vídeo pelo da transmissão nova.
- **O limite vem do site.** Com 2 no campo (o programa usa 3 quando o site não diz), a segunda transmissão encerrada fechou tudo, e nada foi aberto enquanto a partida continuou.
- **O limite é lido de novo com a partida em andamento.** Segundos depois de o campo voltar a vazio, o programa abriu o jogo para mais uma transmissão da mesma partida. **Subir o limite no meio de uma partida que já gastou as suas transmissões abre outra na hora.** No teste ela sairia pública, com o servidor vazio, porque os outros campos tinham voltado ao normal no mesmo salvamento; o contêiner foi parado antes de ela ser criada.
- **Um envio que trava sem fechar não é percebido pelo programa.** Entre o congelamento e o erro o log não tem nenhuma linha, nem `The stream stopped taking data`. Quem trouxe a transmissão de volta foi a pergunta ao YouTube, não o publicador ([ponto 51](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)). O `ffmpeg` congelado foi fechado quando a transmissão nova começou.
- **O que ficou na pasta do atraso.** Depois do segundo encerramento sobraram 80 partes de vídeo, 231 MB: o que foi capturado e não enviado. Elas ficam lá até a transmissão seguinte começar, que é quando a pasta é esvaziada.

### O que a live não mostrou

- A transmissão apagada porque **não pôde ser ligada** à chave de stream: precisa de uma ligação que falhe ([ponto 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã)).
- A lista de transmissões do canal, no YouTube Studio, depois do apagar: a prova é a linha do log.
- Alguém encerrando a live à mão no YouTube Studio ([ponto 52](../06-pontos-de-atencao.md#52-encerrar-a-live-à-mão-no-youtube-studio-traz-outra-cerca-de-um-minuto-depois)).
- Uma queda de rede de verdade: o envio foi congelado de propósito, com a conexão aberta.
- O consumo da cota.

### Como repetir

1. No site, na transmissão do servidor: **Mínimo de jogadores** em 1, **Não listada** e, em **Máx. por partida**, o limite que se quer ver.
2. Entrar no servidor com um jogador e esperar `The broadcast "..." started.` no log.
3. Para ver o apagar: `docker compose stop <serviço>` antes de o atraso passar, e `docker compose start <serviço>`.
4. Para ver o encerramento: com `The broadcast is on the air.` no log, congelar o `ffmpeg` do envio com `docker exec -u root <contêiner> kill -STOP <pid>`. Dos dois `ffmpeg` do contêiner, o do envio é o que tem `flv` nos argumentos; o da captura tem `x11grab`. **Não imprima os argumentos do `ffmpeg` do envio: a chave de stream está neles.**
5. No fim, tirar o jogador, **esperar a partida acabar** (o tempo de terminar, 5 minutos por padrão) e só então devolver os campos do site. Devolver o limite antes disso abre outra transmissão.

As duas gravações do teste, não listadas, ficaram no canal do segundo servidor.


## Os espectadores e o envio menor (2027-01-02)

Um servidor local, separado, com os plugins `l4d2_stream_hud` `1.4.0` e `l4d2_shared_queue` `1.4.0` numa cópia de teste: bots no lugar dos jogadores, um site de mentira para a fila, e as linhas gravadas num arquivo em vez de irem para o console de uma conta. Ao lado, a cópia gravou todas as linhas em todos os conjuntos, para comparar.

| O que | Resultado |
|---|---|
| A ordem | A do `!fila`, sem os titulares. Quem saiu do servidor saiu da lista, e um nome trocado, com `\|name=` dentro, apareceu certo |
| Campeonato, e a fila descarregada no meio | A lista seguiu, sem números e sem erro no SourceMod |
| O que o programa remonta com o envio menor | Igual ao conjunto inteiro nos 80 conjuntos de cada uma das duas rodadas, com dano, queda, mortes, um jogador que entra num time e uma recarga. A maior diferença num tempo foi de 1 ms |
| O volume | 536 bytes por conjunto, contra 1403, numa cena com algo acontecendo a cada 2 s |
| Testes unitários | Um conjunto perdido, uma linha perdida, o começo no meio da partida, uma linha fora de um conjunto e o plugin antigo |

> ⚠️ **O que este teste não mostra.** As linhas passando pelo console do jogo de verdade, e a lista num vídeo: isso se vê na primeira transmissão.

## A tabela completa

| Parte | Como foi testada | Resultado |
|---|---|---|
| Detecção de partida | 13 testes unitários; o décimo terceiro, de 2026-12-25, é o do servidor sem modo de partida | Passam, pelo registro da mudança (veja a nota do [nível 1](#nível-1-testes-unitários)); vale para todas as linhas de testes unitários do programa. `Passed: 142` em 2026-12-25; 143 passando, no mesmo dia, com o teste da revisão da tarde; `Passed: 167` com o código do fim desse dia; `Passed: 186` à noite, com o aviso do vídeo no ar; `Passed: 196` com o pedido de incorporação |
| Estados da sessão (diretor) | 71 testes unitários em 2027-01-01 (68 em 2026-12-31; 59 na noite de 2026-12-25; 58 antes do teste do aviso do vídeo no ar, da noite de 2026-12-25), com objetos falsos e relógio falso; os três mais novos, de 2026-12-25, são o do jogo que não é aberto de novo enquanto a transmissão é recusada, o do jogo que só volta a um servidor com modo de partida e o do jogo que entra de novo enquanto o site não responde | Os 52 que existiam passaram na execução de 2026-12-24 copiada para esta página, os três do vídeo incluídos. A saída de uma execução com os 58 não foi copiada para cá; o total, `Passed: 167` com o código do fim da tarde de 2026-12-25, foi |
| Fila do atraso | 6 testes unitários | Passam |
| Publicador que sobrevive a um segmento com erro | 1 teste unitário (um dos 5 de `DelayedPublisherTests` em 2026-12-31) | Passa |
| Leitura do site: plano de transmissão, token de acesso, servidor, partidas, e o vídeo do plano | 18 testes unitários (21 desde a noite de 2026-12-25, com os três do aviso do vídeo no ar, que têm linha própria mais abaixo) | Os 16 de antes do vídeo passam; os dois do vídeo, como na linha do diretor |
| O vídeo da transmissão: de onde vem, os limites dele e como entra nos argumentos | 6 testes unitários (`BroadcastPlanTests`, `VideoFormatTests`), de 2026-12-24 | Os 5 que existiam passaram na execução de 2026-12-24; o sexto, dos limites, veio depois |
| Estado do jogo (fora, carregando, jogando) | 17 testes unitários em 2026-12-31 (eram 4 até a tarde de 2026-12-25), contra um console de mentira | Passam |
| Texto do título e da descrição | 8 testes unitários | Passam |
| Quando o título e a descrição mudam | 8 testes unitários | Passam |
| Requisições ao YouTube | 36 testes unitários em 2026-12-31, contra um manipulador HTTP falso (eram 13; 19 desde a noite de 2026-12-25, com os seis casos da pergunta "a transmissão já está no ar?") | Passam, pelo registro da mudança. Provam o que o programa **envia**, não o que o YouTube responde. Dois dos mais novos provam que uma resposta que demora e uma que não dá para ler chegam a quem chama como uma recusa; o mais novo, que um pedido cancelado pelo próprio programa continua sendo um cancelamento |
| O programa não para quando o YouTube recusa criar a transmissão | 1 teste unitário (`StreamWorkerTests`) | Passa, pelo registro da mudança. Até 2026-12-24 o teste era o do YouTube que **demora**; a demora passou a ser coberta nos testes das requisições, onde ela vira uma recusa |
| A chave só vai para um endereço `https` (ou `http` desta máquina) | 8 testes unitários (`HubSettingsTests`), de 2026-12-24; a segunda revisão do mesmo dia trocou uma linha de dados por `ftp://localhost` e tirou `AllowHttp` do teste | Passam, pelo registro da mudança. O programa de verdade recusando-se a iniciar com um endereço `http` **não foi visto**, e a linha do `Program.cs` que lê `AllowHttp` não tem teste unitário |
| Jogo controlado pela porta de console | No Windows | Funcionou |
| Captura, atraso de um minuto, fim da partida, jogo ou captura que para | No Windows, contra um servidor RTMP local | Funcionou |
| Imagem do contêiner: tela, som, captura, atraso | Contêiner com substitutos (`tests/container`) | Funcionou com o programa de 2026-12-23. Em 2026-12-24, com o programa de hoje, foi até o começo da captura: `The broadcast "Dark Carnival \| Container test" started.` e `The capture was started.` 15 s depois de o jogo de mentira ser aberto. O fluxo RTMP não foi conferido nessa execução |
| Cliente da Steam no contêiner | Máquina real | Instala, faz login, guarda o login, baixa o jogo |
| NVENC no contêiner | Máquina real, GTX 1060, driver 580 | Funcionou |
| Desenho pela placa (VirtualGL) | Máquina real, com o jogo | Placa a 13–34%, ~880 MiB, 60 quadros por segundo (como esse número foi medido não está registrado; veja a linha seguinte) |
| Quadros **novos** que o jogo desenha por segundo | Contêiner, jogo de verdade, 2026-12-25: um pedaço pequeno da tela capturado sem compressão, contando os quadros diferentes do anterior | Cerca de 17 com `mat_queue_mode -1` (a escolha do jogo), com a captura a 60; de 53 a 59 com `mat_queue_mode 0`, posto pelo console. Placa de cerca de 18 % para 34 %, 60–61 °C. O VirtualGL sozinho, num programa de teste em 3D a 1080p: 285 quadros por segundo. A imagem que abre o jogo com `+mat_queue_mode 0` foi publicada no mesmo dia, e o argumento foi conferido no contêiner (duas linhas abaixo) |
| `mat_queue_mode` pelo `video.txt` e pelo argumento de abertura | Cópia do jogo no Windows, 2026-12-25 | Com `0` no `video.txt`, o console respondeu `-1`: o arquivo não foi obedecido. Com `+mat_queue_mode 0` nos argumentos, respondeu `0`. No contêiner Linux, conferido depois (linha seguinte) |
| O argumento `+mat_queue_mode 0` no contêiner Linux, e os quadros novos com ele | Contêiner da máquina, 2026-12-25: um jogo aberto à mão num mapa local, com os argumentos de produção | O console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`. Uma captura da tela sem compressão, com a visão girando: 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C. É um mapa local, por 10 s, não uma partida |
| Jogo e captura em 720p e em 1080p, a 60 quadros por segundo | Contêiner de teste, jogo de verdade, mapa local com bots, 2026-12-24; `ffmpeg` com os argumentos de produção gravando num arquivo, 30 s por rodada | 720p, 6000 kbit/s, `p4`: 1800 quadros capturados e 1768 codificados, placa a 13% (pico 18%), processador a 266%. 1080p, 12000 kbit/s, `p6`: 1800 e 1786, placa a 26% (pico 30%), processador a 298%. Os "codificados" foram contados no arquivo já codificado e **não provam** que o jogo desenhava 60 imagens por segundo. As outras rodadas estão em [A qualidade do vídeo](#a-qualidade-do-vídeo-2026-12-24) |
| 1080p a 30 quadros por segundo | A mesma montagem, 8000 kbit/s, `p6` | 600 quadros capturados e 600 codificados, placa a 26% (pico 27%), processador a 161% |
| `preset` do NVENC: `p4`, `p6`, `p7` | A mesma montagem, 1080p a 60, 12000 kbit/s | Pico do chip codificador: 27%, 26% e 42%. SSIM a 12000 kbit/s: 0,9296, 0,9317 e 0,9321. Ficou o `p6` |
| Qualidade por taxa de bits (SSIM) | A mesma montagem, cena rápida e cena calma | 1080p a 12000 kbit/s: 0,9296 (rápida, `p4`) e 0,9595 (calma, `p6`). 720p a 6000 kbit/s: 0,9197 e 0,9488. Na mesma taxa, 720p fica igual ou melhor; 1080p compensa a partir de cerca de 9000 kbit/s |
| Granulado de filme do jogo | A mesma montagem, a mesma imagem parada | 6804 kbit/s com granulado, 2797 kbit/s sem (2,4 vezes). Desligado por `+mat_grain_scale_override 0`; no `video.txt` não foi obedecido |
| Janela do jogo menor que a tela | Janela de 1280x720 na tela de 1920x1080, 2026-12-24 | Fica no canto superior esquerdo e é capturada certa |
| `STREAM_GPU=0` em 1080p | A mesma montagem | Cerca de 760% de processador e 0% de placa; com `STREAM_GPU=1`, cerca de 130% com o jogo parado |
| O jogo no contêiner, ponta a ponta | Máquina real + site de mentira + RTMP local + servidor de jogo de teste em ZoneMod com um jogador humano | Vídeo 63 s atrasado, H.264 1280x720 + AAC 48 kHz com o som do jogo, câmera no jogador; no fim, captura parada em 25 s, cerca de 64 s de transmissão até a fila esvaziar, pasta de segmentos vazia |
| Esperar o mapa carregar antes de ir ao ar | Máquina real, 2026-12-24 | O primeiro quadro capturado já era do jogo. `hostname:` aos 14 s; posição de verdade aos 33 s |
| Segunda rodada: vídeo, som, atraso e placa | Máquina real, 2026-12-24, RTMP local | H.264 1280x720 a 60 quadros por segundo + AAC 48 kHz; volume médio −37,0 dB, máximo −24,8 dB; atraso ≈ 64 s com atraso pedido de 1 min; placa a 9 %, codificador a 9 %, 885 MiB |
| Segredos fora da Steam e do jogo | Máquina real, 2026-12-24 | A Steam e o `hl2_linux` com 0 variáveis `Stream__*` e sem `VNC_PASSWORD`; o programa com as 9 dele. O que essa medição **não** olhou: o primeiro processo do contêiner (`tini`), que guarda o ambiente original inteiro ([Pontos de atenção, item 3](../06-pontos-de-atencao.md)) |
| A chave fora do log | Máquina real, 2026-12-24, endereço RTMP inalcançável e chave de mentira | A chave apareceu 0 vezes no log do contêiner; `<hidden>`, 42 vezes |
| Destino que cai no meio da transmissão | Máquina real, 2026-12-24: o servidor RTMP reiniciado | O envio reabriu 2 s depois, sem segmento deixado de fora (depois da correção que este teste motivou) |
| Parada do contêiner no meio da transmissão | Máquina real, 2026-12-24: `docker compose stop` | 3,7 s; captura parada, jogo fechado, código de saída 0 |
| Fim da partida | Máquina real, 2026-12-24, tempo de terminar de 20 s (então a configuração `StopAfter` do programa) | Captura parada 24 s depois de o servidor esvaziar; transmissão encerrada 64 s depois |
| Atraso vindo do site | Máquina real, 2026-12-24, site de mentira respondendo 90 s **na API pública**, como era então (`broadcast.delayInSeconds`). Hoje o atraso vem no plano de transmissão; esse caminho não foi rodado na máquina | Log: "reaches the viewers 00:01:30 late"; envio aberto 93 s depois da captura |
| Título com o placar | Máquina real, 2026-12-24, site de mentira e RTMP local | O título virou "Dark Carnival 812 x 640 \| Local test" 2 min 34 s depois de ir ao ar (1 min até ler as partidas + 90 s de atraso). Com RTMP, a mudança só aparece no log |
| Virada de rodada e troca de mapa | Máquina real, 2026-12-24: `sm_forcestart` e `changelevel` | A conta continuou conectada como espectadora, sem reconectar, com a câmera nos jogadores |
| Plugin da câmera: espectador, troca | Servidor de jogo local com bots | Funcionou |
| Plugin da câmera 1.2.0: foco no Tank | Em jogo, 2026-12-24, servidor local em ZoneMod, Tank de bot | A câmera foi para o Tank em terceira pessoa em até 5,7 s, ficou 20 s, voltou a ele três vezes em 90 s e saiu 2 s depois de ele morrer |
| Plugin da câmera 1.4.0: a câmera atrás do jogador em terceira pessoa | Em jogo, 2026-12-25, servidor local com bots, um jogador real como conta de transmissão, jogo puro e ZoneMod | A câmera ficou atrás do jogador, na inclinação configurada. Nos servidores de jogo desde a tarde de 2026-12-25; em produção, veja a linha do teste das 13:19 às 13:31 |
| Plugin da câmera 1.4.0: o painel do *ready-up* | O mesmo servidor, em ZoneMod | Visível com `stream_camera_hide_ready_panel 0`, escondido com `1`. Em produção, veja a linha do teste das 13:19 às 13:31 |
| Partes do mapa em terceira pessoa, com a câmera 1.4.0 | O mesmo servidor: bots no primeiro mapa de Dark Carnival, o motel incluído; 50 pares de capturas de tela com o jogo pausado, com e sem `r_portalsopenall 1` | Nenhuma diferença em nenhum par: o defeito da live não foi reproduzido |
| Plugin da câmera: caster e reconexão | Servidor local em ZoneMod, conta real vinda do contêiner | Funcionou |
| Imunidade: `sm_who`, `sm_kick`, `sm_ban`, `sm_kickspecs` por admin | Servidor local, conta real | Entrada `Broadcast account` / `none`; "You cannot target this player"; a conta continuou |
| Imunidade: `sm_votekick`, `sm_voteban` e a votação de kick do jogo | Em jogo, 2026-12-24, admin com imunidade 50 e os direitos de kick, ban e votação | "You cannot target this player" nos dois comandos; a votação de kick do jogo não começou |
| A conta volta para os espectadores (`l4d2_broadcast_accounts` 1.2.0) | Servidor local, conta real, 2026-12-24: movida por um plugin e pelo `sm_swapto` | Voltou no mesmo instante e em 20 ms. O `jointeam` do próprio jogo dela não chegou a trocar o time |
| A conta sozinha é desconectada (`l4d2_broadcast_alone_timeout`) | Servidor local, conta real e um segundo cliente, 2026-12-24 | Com jogador: ficou. Sem jogador, limite 20: saiu em 19 s, com `The server has no players`. Limite `0`: ficou 150 s |
| `spechud` 3.10.0: a conta não roda `sm_spectate` quando a rodada começa | Servidor local com ZoneMod, 2026-12-24, um jogador real registrado como conta de transmissão num site de teste, olhando as trocas de time no log do servidor. Com controle: o mesmo passo com a versão 3.9.2 | Versão nova: a rodada começou e a conta não trocou de time. Versão antiga: a conta foi para os infectados e voltou no mesmo segundo |
| `l4d2_fix_team_shuffle` 1.1.0: a conta não roda `sm_spectate` ao entrar depois da troca de mapa | Mesmo servidor, 2026-12-24, três trocas de mapa com a conta conectada. Com controle: uma troca com a versão 1.0.1 | Versão nova (duas trocas): a conta entrou direto nos espectadores e não foi movida. Versão antiga: um segundo depois de entrar, foi para os infectados e voltou |
| `confoglcompmod` 2.7.0: a conta não é expulsa pelas configurações do cliente | Mesmo servidor, 2026-12-24, com `cl_lagcompensation 0` no cliente (o servidor exige 1). Com controle: o mesmo cliente sem estar registrado como conta | Como conta: ficou 60 s no servidor com o valor proibido. Como espectador comum: expulso em 2 s, com `Illegal Client Value for cl_lagcompensation` |
| Site: campo da conta, API, página ao vivo, acesso em campeonato | Testes automatizados do repositório do site (`BroadcastAccountTests`, 8 métodos, e um teste em `ChampionshipServerRulesTests`) | Existem no repositório do site; não foram rodados para esta página |
| Site: aba **Transmissão**, chave de transmissão, plano entregue ao programa, token de acesso, chaves do YouTube guardadas | Testes automatizados do repositório do site (`BroadcastProgramTests`, 12 métodos), com o Google trocado por um manipulador HTTP falso | Passam, pelo registro da mudança; não foram rodados para esta página |
| As três telas do site (aba **Transmissão**, aba **Chave de transmissão**, **Configurações > Transmissões**) | Navegador, num site local, em tela de computador e a 390 px de largura, 2026-12-24 | Conferidas, pelo registro da mudança |
| O programa lendo o plano de um site de verdade | Programa no Windows contra um site local, com uma chave gerada na tela, 2026-12-24 | Resposta `200`, plano lido de novo a cada intervalo, estado ao vivo pedido com o identificador que veio no plano |
| `.smx` igual ao fonte | Pipeline **Plugins** (`build.sh --check`), no GitHub, e a mesma conferência no pipeline do Azure que libera a entrega aos servidores de jogo | O Plugins roda a cada mudança em `plugins/`. O do Azure, com a conferência, ainda não rodou: os dois scripts (`plugins/sourcemod.sh` e `build.sh --check`) foram rodados à mão, num disco Linux, e o repositório como está passa, um `.smx` alterado falha e um `.smx` sem fonte falha |
| Build, testes unitários e construção da imagem | Pipeline **Build and publish** | Roda em pull requests, na `main` e em tags |
| Deploy, **o arranjo antigo** (apagado em 2026-12-25): runner e script | Máquina real, 2026-12-24 | Runner 2.339.1 registrado e online; `deploy/update.sh`, à mão, esperou duas vezes por uma transmissão (simulada) e recriou o servidor com a imagem publicada |
| Deploy, **o arranjo antigo** (apagado em 2026-12-25): o workflow `Deploy to the homelab` | A primeira execução, no fim de 2026-12-24, depois do merge de `feature/game-in-container` na `main` (pull request #1) | Rodou com sucesso: o **Build and publish** publicou a imagem, e a máquina a baixou e recriou o contêiner sozinha. Não havia transmissão no ar. Voltou a rodar depois dos merges seguintes; um deploy esperando uma transmissão no ar nunca foi visto |
| Deploy, **o arranjo de hoje**: a própria máquina busca a imagem, por um job agendado de um repositório privado do dono do projeto | Máquina real, 2026-12-25: primeiro as partes de leitura, depois o conjunto, de ponta a ponta | O arquivo de Compose do commit da imagem foi baixado e validado, e era idêntico ao que estava em uso; a comparação "está atualizado?" respondeu "atualizado"; "não está no ar" respondeu certo. Os testes do próprio repositório privado passam. **O conjunto rodou:** começado à mão antes do merge do pull request #10, achou a imagem igual e não mexeu no servidor; depois do merge, baixou a imagem nova, trocou o Compose pelo do commit dela, recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`, e apagou a imagem antiga; mais tarde, uma execução agendada rodou sozinha e achou tudo em dia. Não visto: um servidor no ar sendo pulado, e a máquina desligada na hora ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). Desde 2026-12-31 quem começa é um temporizador da máquina, e o Compose é o dela: testado num contêiner descartável, não visto na máquina |
| O site publicado | Produção, 2026-12-24, versão v0.10.92 | `GET /api/broadcast/settings` responde `401` sem chave: a rota existe. O workflow **Databases** do site (a suíte de testes contra PostgreSQL, SQL Server e MySQL) passou na branch; ele não aplica migrações: a produção usa SQLite e migra sozinha ao iniciar. Depois vieram a v0.10.93 (a qualidade do vídeo) e, na noite do mesmo dia, a v0.10.94. Em 2026-12-25 a que está em produção é a v0.10.96, que ganhou `/youtube` e `/yt`, dois endereços que redirecionam para o canal salvo nas configurações. No mesmo dia uma revisão de código achou dois defeitos no site, corrigidos com teste unitário: os dois endereços respondiam erro 500 a um endereço de canal com acento, e o nome do modo de partida se perdia quando o site reiniciava no meio de uma rodada ([As revisões de código da tarde](#as-revisões-de-código-da-tarde-e-as-correções)) |
| Os plugins nos servidores de jogo | Produção, 2026-12-24: o pull request do `l4d2-zone-server` mesclado | O pipeline dele rodou com sucesso, com um passo novo que instala o `l4d2_stream_camera` e as traduções a partir da `main` deste repositório. No mesmo dia esse pipeline entregou aos servidores a versão 1.3.0 do plugin da câmera (sem `!cam`). Foi com ela que a primeira partida foi transmitida em produção, em 2026-12-25. A versão 1.4.0 chegou aos servidores de jogo na tarde desse dia, e depois a 1.5.0 (pull request #9); o servidor de produção carregou a 1.5.0 (visto em `sm plugins list`) |
| **O programa em produção, com uma partida de verdade** | Produção, noite de 2026-12-24, das 20:16 às 20:49: o site de produção, o servidor 1 numa partida 2 contra 2 em ZoneMod, o contêiner da máquina | A partida foi detectada com 4 jogadores; o jogo abriu e entrou; a conta ficou entre os espectadores; a partida acabou e o programa fechou o jogo e voltou a esperar. **Nenhuma transmissão foi criada** ([O que a produção mostrou](#o-que-a-produção-mostrou-em-2026-12-24)) |
| A HUD de casting com jogadores de verdade | A mesma partida: um quadro capturado da tela do contêiner | Desenhada certa: placar dos times, pontos de distância, vida dos sobreviventes com avatares, infectados com o estado, porcentagem do Tank. O chat de texto dos jogadores aparece na imagem, e o painel de *ready-up* cobre a esquerda dela durante o *ready-up* |
| O token de acesso entregue pelo site de produção | Produção, noite de 2026-12-24, com as chaves digitadas pelo dono do projeto | O pedido respondeu `200` |
| A criação de uma transmissão recusada pelo YouTube de verdade | A mesma partida, com as lives do canal ainda bloqueadas | 31 recusas, uma por minuto, com `403 livePermissionBlocked`; a pausa de um minuto entre tentativas funcionou. Numa troca de mapa durante essas tentativas o programa reiniciou o jogo uma vez, sem necessidade: um defeito corrigido no código em 2026-12-25, com teste unitário, e publicado no mesmo dia (pull request #8). A correção não foi vista agindo em produção: o caso não se repetiu |
| **A primeira transmissão de verdade no YouTube** | Produção, manhã de 2026-12-25: o site de produção, um servidor de jogo com um jogador de verdade ("Mínimo de jogadores" em 1 só para esta live), o contêiner da máquina com a imagem de 2026-12-24, o plugin da câmera 1.3.0 | Partida detectada cerca de 30 s depois de o jogador entrar; transmissão criada cerca de 1 min depois; envio aberto cerca de 1 min depois disso. **Criar, ligar e entrar no ar funcionaram pela primeira vez.** A gravação, de 56 min, ficou no canal ([O que a produção mostrou em 2026-12-25](#o-que-a-produção-mostrou-em-2026-12-25)) |
| A mudança de título no YouTube de verdade | A mesma live | O título ganhou o nome da campanha alguns minutos depois. O placar no título e o conteúdo da descrição não foram relatados |
| Uma troca de mapa com a live no ar | A mesma live | A live continuou |
| A câmera 1.3.0 e o foco no Tank numa partida de verdade | A mesma live, com um jogador | A câmera acompanhou o jogador para o lado dos infectados no segundo tempo, e o Tank ganhou o foco em terceira pessoa. Em terceira pessoa a câmera olhava para o chão: corrigido na 1.4.0, que chegou aos servidores de jogo na tarde do mesmo dia |
| O fim da partida e o encerramento da transmissão no YouTube de verdade | A mesma live | Último jogador fora às 10:48:06; partida dada como acabada, captura parada e jogo fechado às 10:53:00; transmissão encerrada às 10:54:07. Os únicos avisos foram dois do `ffmpeg` ao fechar o envio (`Failed to update header with correct duration/filesize`), esperados numa saída FLV ao vivo |
| Desligar e ligar a máquina | Máquina real, 2026-12-25, pelo dono dela | Tudo voltou sozinho: contêiner de pé, placa visível dentro dele, Steam rodando, firewall e Docker ativos, os dois *runners* que a máquina tinha naquele momento ativos |
| As correções da primeira live, publicadas | 2026-12-25: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera 1.4.0 chegou aos servidores de jogo na tarde, e depois a 1.5.0 (pull request #9) | Publicar não é testar: o que a produção mostrou está na linha seguinte |
| **O teste de produção com as correções** | Produção, 2026-12-25, das 13:19 às 13:31, com um jogador de verdade | Com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do *ready-up* ficou escondido; a transmissão encerrou sozinha. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade ([o registro](#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| **O segundo teste de produção da tarde** | Produção, 2026-12-25, das 15:22 às 15:36 (relógio da máquina, cerca de 40 s atrasado), com um jogador de verdade, a imagem da revisão `651a247`, trazida pela própria máquina, e o plugin da câmera 1.5.0 | Mais de 100 s no jogo comum sem o programa abrir nada; com o ZoneMod carregado, partida detectada às 15:23:24, transmissão criada às 15:24:01, envio aberto às 15:25:04; 53,0 e 55,5 imagens novas por segundo no *ready-up* e 49,5 com a rodada em andamento; placa entre 27 e 32 %; HUD de casting na imagem; painel do *ready-up* escondido; a câmera em terceira pessoa atrás do jogador; a câmera indo para o jogador que atirava; a live a 1920x1080 na página do YouTube; fim sozinho às 15:35:56 ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) |
| Plugin da câmera 1.5.1: o ângulo guardado da câmera em terceira pessoa fica dentro de meia volta | Servidor local com bots, 2026-12-25: o bot mostrado girado 24 vezes, 100° de cada vez | Depois de cada giro o ângulo guardado estava dentro de ±180 e era igual ao ângulo de visão do bot, com 10° para baixo. Só no servidor local |
| Plugin da câmera 1.5.1: o interesse de quem acabou de tomar um corpo só vai para um infectado | Servidor local, 2026-12-25, forçando a marca de "era fantasma" | Num bot sobrevivente o interesse ficou em 0; num bot infectado foi 60, e 52,2 um segundo depois. Só no servidor local |
| Plugin da câmera 1.5.1: o painel do *ready-up* só é escondido quando o plugin de *ready-up* tem a função | Servidor local em ZoneMod, 2026-12-25 | A função foi encontrada; painel escondido com `stream_camera_hide_ready_panel 1` e visível com `0`; nenhum erro do plugin no log de erros do SourceMod. Um servidor com o plugin de *ready-up* antigo não foi testado |
| O jogo só volta a um servidor que tem modo de partida | 1 teste unitário, de 2026-12-25 (`AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack`) | Passa. Não visto em produção |
| O jogo entra de novo enquanto o site não responde (o ajuste da regra acima) | 1 teste unitário, de 2026-12-25 (`AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`) | Passa. Publicado na noite de 2026-12-25 (pull request #11) |
| Site: o nome do modo de partida depois de o site reiniciar, e `/youtube` e `/yt` com um endereço com acento | Testes unitários do repositório do site, 2026-12-25 (1971, todos passando); o erro 500 foi confirmado antes num servidor web de verdade | Passam, pelo registro da mudança; não foram rodados para esta página |
| Addons e fontes instalados pelo programa | 23 testes unitários, de 2026-12-25 (`WorkshopInstallerTests`, 15; `FontInstallerTests`, 8). O `AddonWorker` não tinha teste unitário; em 2026-12-31 tem um, e os dois instaladores têm 16 e 9 | Passam. Publicado na noite de 2026-12-25 (pull request #11) ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)) |
| O programa novo, com o instalador, no contêiner de verdade | Máquina real, 2026-12-25: uma execução ao lado do programa publicado, apontada para longe do site | Baixou a HUD da Workshop (byte a byte o arquivo copiado à mão em 2026-12-24), não tocou em dois addons em dia, instalou 5 arquivos de fonte, removeu um addon que saiu da lista e o baixou de novo (47 MB) quando voltou, recusou o número `1`. O jogo ligou sozinho os arquivos novos ([o registro](#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)). O instalador dentro da imagem publicada: **não testado** |
| A comparação dos addons visuais | Contêiner de verdade, 2026-12-25: 4 mapas locais, 4 direções, 4 conjuntos de addons, 64 imagens, o jogo reaberto a cada mapa | As texturas HD mudam pouco à vista e pedem cerca de 130 a 150 MiB a mais de memória de vídeo; os céus mudam muito e não pedem nada mensurável; o céu v4 também puxa as cores para o azul, e ficou de fora ([o registro](#a-comparação-dos-addons-visuais)) |
| **O terceiro teste de produção da tarde, com os addons** | Produção, 2026-12-25, das 17:00 a cerca de 17:10, com um jogador de verdade, em ZoneMod, a imagem publicada (anterior ao instalador), o plugin da câmera 1.5.0 e os addons já na pasta | A conta entrou como *caster* e não foi recusada nem expulsa; a HUD (o arquivo da Workshop), as texturas HD e o céu novo na imagem; 55,8 e 53,2 imagens novas por segundo no *ready-up*, 56,8 e 57,0 com a rodada em andamento; placa de 29 a 34 %, 1259 a 1261 MiB; um aviso conhecido do `ffmpeg` ([o registro](#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)) |
| O aviso do vídeo no ar, do programa para o site | 19 testes unitários, da noite de 2026-12-25: `BroadcastAnnouncerTests` (9 dos 22 de 2026-12-31), três dos `HubClientTests`, seis casos dos `YouTubeBroadcastServiceTests` e um dos `StreamDirectorTests` | Passam: `dotnet test` mostrou `Passed: 186` para o projeto inteiro, antes da publicação. Publicado nessa noite, pelo pull request #11 ([o registro](#o-vídeo-da-transmissão-na-página-do-servidor-2026-12-25-noite)) |
| Site: o vídeo da transmissão na página ao vivo do servidor | Testes unitários do repositório do site e um teste local do site com um vídeo de exemplo, na noite de 2026-12-25 | Pelo registro da mudança; não foram rodados para esta página. Em produção desde essa noite. A versão v0.10.98, com as correções de uma revisão, foi conferida num navegador contra uma transmissão de verdade, por volta das 21:50: o vídeo toca na página; esconder e mostrar funciona, e é lembrado depois de recarregar; com o script do player do YouTube sem resposta, o caminho para o YouTube aparece depois do tempo limite; uma transmissão privada não aparece na página |
| O pedido para o vídeo tocar em outros sites (a incorporação) | 10 testes unitários, da noite de 2026-12-25: cinco dos `BroadcastAnnouncerTests` e cinco dos `YouTubeBroadcastServiceTests` | Passam: `dotnet test` mostrou `Passed: 196` para o projeto inteiro, com o código da `main` depois do pull request #15 |
| **O teste de produção da noite: o vídeo na página do servidor** | Produção, noite de 2026-12-25: uma partida de verdade, o servidor de jogo com modo de partida, transmissões públicas no YouTube e o site | A cadeia inteira: o YouTube respondeu `live`, o site foi avisado, a página ao vivo do servidor mostrou o painel do vídeo, e a do outro servidor não; no fim, o vídeo saiu da página sozinho; com o contêiner trocado no meio de uma transmissão, saiu na hora ([o registro](#o-teste-de-produção-da-noite-2026-12-25)) |
| A incorporação, com o YouTube de verdade | No mesmo teste, quatro formas de pedir | Sem pedido: a transmissão nasceu com a incorporação desligada (erro 150 no player), e a marcação à mão no YouTube Studio a fez tocar. Na criação (`enableEmbed`): `400 invalidEmbedSetting`, nenhuma transmissão. Logo depois da criação: 200, ignorado. Com a transmissão no ar: funcionou. O papel dos recursos avançados do canal ficou em aberto |
| A mira na visão em primeira pessoa | No mesmo teste | Não aparecia: `crosshair 0` salvo no jogo de produção. Com `crosshair 1`, apareceu; a imagem publicada abre o jogo com `+crosshair 1` |
| Os addons instalados pela imagem publicada | No mesmo teste | O HUD, as texturas em alta definição e o céu carregados pelo jogo, conectado como narrador |
| A atualização da máquina com uma transmissão no ar | No mesmo teste | Não trocou o contêiner: avisou e deixou para uma execução seguinte |
| **A primeira transmissão depois de recriar o contêiner** | No mesmo teste | O mundo do jogo todo preto por cerca de 12 minutos; `retry` no console do jogo trouxe a imagem de volta. Registrada na hora como defeito aberto, de causa não provada; fechada mais tarde na mesma noite (as três linhas de baixo) |
| O `getpos` durante um recarregamento | No mesmo teste, durante o `retry` | Respondeu a posição anterior pelos cerca de 35 s do carregamento, e não `0 0 0` |
| **A transmissão preta de uma partida nova: a causa** | Produção, noite de 2026-12-25: seis rodadas, quatro medidas do tempo entre `active` e a imagem, e os experimentos com e sem os dois `mat_setvideomode` | Preta nas três partidas novas com o jogo aberto do zero, normal nas três com a partida em andamento. O jogo aparece como `active` de 14 a 16 s antes de desenhar. Os dois comandos, enviados nesses segundos a um jogo aberto do zero, deixavam a imagem preta; sem eles, ou enviados depois, não ([a investigação](#a-investigação-da-transmissão-preta-noite-de-2026-12-25)) |
| A regra que espera o jogo desenhar a partida (pull requests #16, #17 e #18) | 8 testes unitários novos em `GameClientTests` (199, 202 e 204 no total), e três rodadas de produção, uma depois de cada pull request | As duas primeiras regras deixaram a transmissão preta de novo (21:03 e 22:00). Com a terceira, às 22:11, não houve tela preta: o jogo ficou 3 minutos na tela de carregamento, o programa o abriu de novo, e a transmissão começou às 22:16 |
| **O plugin da câmera `1.5.2`** (pull request #19), com a regra do pull request #18 | Produção, **duas rodadas** seguidas (22:29 a 22:33 e 22:34 a 22:38): partida nova, jogo aberto do zero, os comandos de modo de vídeo no lugar | Nas duas, a conta foi registrada como caster cerca de 10 s depois de ficar ativa; na segunda entrada a imagem veio 14 e 16 s depois de `active`; o programa começou a transmissão 1 min 51 s e 1 min 36 s depois de abrir o jogo, enviou os comandos, e a imagem continuou. 2 de 2 |
| Plugin da câmera 1.6.0: um infectado sempre em terceira pessoa | Servidor local só com bots, 2026-12-27, sem o jogo aberto, ao lado da `1.5.2` nos mesmos cenários | Infectado em terceira pessoa em todos os planos da `1.6.0` (em primeira na `1.5.2`, fora o Tank); sobreviventes pela chance configurada; nenhum erro no SourceMod. Só no servidor local, pelo registro das decisões ([o registro](#os-infectados-em-terceira-pessoa-2026-12-27)) |
| O fim da última transmissão da noite | Produção, 22:46 a 22:47 | A partida acabou às 22:46:11; o programa fechou o jogo, parou a captura, enviou o minuto do atraso e encerrou a transmissão sozinho às 22:47:18. O site tirou o vídeo da página |
| **O contêiner parado e iniciado de novo** | Produção, noite de 2026-12-25 | Com a imagem de então (21:42): reiniciou sem parar, com `E: [pulseaudio] main.c: Daemon startup failed.`; recriar resolveu. Com o script corrigido (22:24 e 22:28): o mesmo contêiner voltou e funcionou ([o registro](#o-contêiner-parado-e-iniciado-de-novo-noite-de-2026-12-25)) |
| O pedido de incorporação do pull request #15, em produção | Mais duas transmissões da noite de 2026-12-25 | Nas duas, o oEmbed do vídeo respondeu `200`, sem aviso no log. A repetição depois de uma recusa não foi exercitada |
| O caminho do YouTube desta revisão: a transmissão apagada quando não pôde ser ligada à chave de stream ou nunca entrou no ar, o fim que pergunta o estado antes de agir, e a transmissão nova quando o YouTube encerra uma no meio da partida | Testes unitários: seis métodos de `YouTubeBroadcastServiceTests` (15 casos), cinco de `BroadcastAnnouncerTests` e seis de `StreamDirectorTests` | Passam: `dotnet test --configuration Release` mostrou `Passed: 350` para o projeto inteiro em 2026-12-31, num computador com Windows. **Visto no YouTube de verdade em 2027-01-01**, com o código já publicado, menos a transmissão apagada porque não pôde ser ligada à chave ([o registro](#a-live-de-teste-de-2027-01-01); [item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã) e [item 51](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |
| O limite de três transmissões por partida (2027-01-01): quando o YouTube encerra a terceira, o resto da partida não é transmitido, e a partida seguinte é transmitida de novo | Testes unitários: dois métodos de `StreamDirectorTests` (`AMatchIsNotBroadcastAnyLongerAfterYouTubeEndedItsLastBroadcast` e `TheMatchAfterOneThatUsedAllItsBroadcastsIsBroadcastAgain`) | Passam: `dotnet test --configuration Release` mostrou `Passed: 359` para o projeto inteiro em 2027-01-01, num computador com Windows. **Visto no YouTube de verdade no mesmo dia**, com o limite em 2 no site ([o registro](#a-live-de-teste-de-2027-01-01); [o limite](../03-codigo/07-diretor-da-sessao.md#no-máximo-três-transmissões-por-partida)) |
| A live de teste de 2027-01-01, no segundo servidor, contra o YouTube de verdade | Um jogador; o contêiner parado 16 s depois de a transmissão ser criada; o `ffmpeg` do envio congelado duas vezes com a transmissão no ar; limite de 2 no site | A transmissão que nunca entrou no ar foi apagada; o YouTube encerrou as duas transmissões sem vídeo entre 1 e 2 minutos depois, e o programa abriu outra depois da primeira; depois da segunda, o resto da partida não foi transmitido ([o registro](#a-live-de-teste-de-2027-01-01)) |

## O que não foi testado

Dito sem rodeios, para ninguém descobrir numa noite de campeonato.

> 📌 **O que saiu desta lista em 2026-12-25.** A primeira live de verdade provou o caminho do YouTube que dá certo (criar, ligar, entrar no ar, mudar o título, encerrar), o contêiner da máquina com as configurações no site até o fim, o plugin da câmera 1.3.0 e o foco no Tank numa partida de verdade; e a máquina foi desligada e ligada, e voltou sozinha. Essas linhas saíram ou encolheram para o que **ainda** falta.

> 📌 **O que saiu desta lista na tarde de 2026-12-25.** O que tinha entrado com as correções desse dia, quando elas ainda não estavam publicadas:
>
> - **A imagem nova.** Saiu: o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O argumento `+mat_queue_mode 0` foi conferido no contêiner Linux no mesmo dia (o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e a tela deu 55 imagens novas por segundo), e a imagem ficou entre 53 e 60 imagens por segundo no teste em produção das 13:19 às 13:31.
> - **A regra do modo de partida contra o site de verdade.** Saiu: no mesmo teste, com o servidor ainda no jogo comum o programa não abriu o jogo, e com o ZoneMod carregado a transmissão abriu em cerca de 50 s.
> - **O plugin da câmera 1.4.0 nos servidores de jogo.** Saiu: chegou a eles na tarde de 2026-12-25, e depois a `1.5.0`. No mesmo teste a câmera foi vista em primeira e em terceira pessoa, e o painel do *ready-up* ficou escondido.
>
> O registro está em [O teste de produção com as correções](#o-teste-de-produção-com-as-correções-1319-a-1331). Foi um jogador e alguns minutos: o que esse teste **não** mostrou continua na tabela, nas primeiras linhas.
>
> Uma quarta linha saiu sem ter sido vista: **um deploy do workflow com uma transmissão no ar**. O workflow `Deploy to the homelab` foi apagado em 2026-12-25, e o caso não pode mais acontecer por ele. No lugar entraram as duas linhas do deploy novo.

> 📌 **O que saiu desta lista no fim da tarde de 2026-12-25.**
>
> - **O deploy novo, de ponta a ponta.** Saiu: a automação rodou à mão e pelo agendamento, trouxe a imagem da revisão `651a247` e recriou o servidor ([O deploy saiu deste repositório](#o-deploy-saiu-deste-repositório)). Ficaram as duas linhas do que não foi exercitado.
> - **1080p no YouTube de verdade.** Saiu em parte: no segundo teste de produção da tarde, a página de exibição do YouTube mostrou a live tocando em 1920x1080 ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)).
>
> E entraram linhas novas: as correções da revisão de código da tarde, que só foram testadas fora da produção ([As revisões de código da tarde](#as-revisões-de-código-da-tarde-e-as-correções)).

| Parte | Situação | O risco |
|---|---|---|
| **Uma partida inteira com as correções de 2026-12-25** | Não vista. As correções estão publicadas e passaram por dois testes em produção, cada um com um jogador e por alguns minutos: das 13:19 às 13:31 ([o registro](#o-teste-de-produção-com-as-correções-1319-a-1331)) e das 15:22 às 15:36 ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) | O que alguns minutos com um jogador não mostram: a imagem entre 53 e 60 imagens por segundo durante uma campanha inteira, com os dois times cheios; e a regra do modo de partida, que depende de o site informar `configuration`: se o campo vier vazio com o modo carregado, nenhuma partida é transmitida |
| **O enquadramento do Tank com a câmera nova** (plugin 1.4.0 em diante) | Não visto numa partida de verdade. No teste em produção a câmera foi vista em primeira e em terceira pessoa, com um jogador; o relato não fala do Tank. No segundo teste da tarde, o foco no Tank também não foi visto. Em servidor local, a câmera ficou atrás do jogador, na inclinação configurada | O plugin mexe nos ângulos da conta a cada quadro do servidor. A câmera atrás de um Tank, com jogadores de verdade nos dois times, pode pedir outra inclinação (`stream_camera_third_person_pitch`) |
| **Partes do mapa faltando em terceira pessoa** | Visto na live da manhã de 2026-12-25 e **não reproduzido** depois: 50 pares de capturas de tela com a câmera nova não mostraram diferença. A causa é uma hipótese. Os dois testes em produção da tarde não a tiram desta lista: cada um foi um jogador e alguns minutos | Se a hipótese estiver errada, o defeito volta numa partida de verdade, mesmo com a câmera nova ([item 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) |
| **O YouTube recusando ou não respondendo no meio de uma live** | Não visto. Do serviço real o programa recebeu duas coisas: as 31 recusas da noite de 2026-12-24 (`403 livePermissionBlocked`, antes de a live existir) e, em 2026-12-25, uma live inteira em que o YouTube aceitou tudo | Uma mudança de título recusada, uma ligação com a chave que falha (item 15 dos pontos de atenção), um encerramento que não responde: só existem nos testes unitários |
| **Uma transmissão com 4 ou mais jogadores de verdade** | Vista começar em 2026-12-26: uma partida de verdade, com 5 a 7 jogadores, abriu a live sozinha e entrou no ar ([O que 2026-12-26 acrescentou](#o-que-2026-12-26-acrescentou)); o fim dela e uma campanha inteira não foram acompanhados. Até então: não vista. A live de 2026-12-25 teve um jogador, com o mínimo baixado para 1; a partida de 2026-12-24, com 4 jogadores, não foi ao ar | A câmera com dois times cheios, o chat de voz, as pausas, uma campanha inteira |
| **Uma queda de conexão durante uma live de verdade** | Não acompanhada. As gravações de 26 e 27 de dezembro mostram uma parada do envio cada uma (12 a 19 s a menos no vídeo), vista só depois, em 2026-12-29. A queda do destino só foi provocada com um servidor RTMP local | O envio reabrir contra o YouTube como reabriu contra o MediaMTX |
| **O token de acesso pedido ao site, com o Google de verdade** | Visto em produção: na noite de 2026-12-24 o pedido respondeu `200`, e a live de 2026-12-25 dependeu dele para criar, renomear e encerrar. O que não foi visto: o Google recusando a troca (o `502` do site), e o comportamento ao longo de dias | O *refresh token* pode deixar de valer (revogado, ou o app voltando ao modo de teste), e isso só aparece numa transmissão que não começa |
| **O contêiner com substitutos, com o plano de mentira** | Não rodado desde que o plano foi para `hub/api/broadcast/settings`, nem desde que a tela da imagem passou a 1920x1080 (o teste continua capturando 1280x720 fixos), nem desde que o `playing.json` ganhou `"configuration"` (2026-12-25) | Um erro no arquivo do plano ou no `appsettings.json` do teste só aparece ao rodar. E a janela de engrenagens precisa estar no canto que a captura lê |
| **O placar no título e o conteúdo da descrição, no YouTube** | A mudança de título chegou ao YouTube de verdade em 2026-12-25: o título ganhou o nome da campanha. O placar depois de um mapa terminar e o texto da descrição **não foram relatados**. O texto e o momento de cada um só foram vistos com um site de mentira e RTMP local, onde a mudança aparece no log | O YouTube pode recusar uma atualização (um campo obrigatório, um caractere, a cota), e a live ficaria com o título anterior |
| **As partidas lidas do site de verdade** | Não testado. O teste usou um site de mentira | O formato real das partidas pode diferir do que o teste escreveu |
| **O deploy novo com a máquina desligada na hora da atualização** | Não visto. O conjunto rodou de ponta a ponta em 2026-12-25, à mão e pelo agendamento, com a máquina ligada ([Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)) | Uma imagem nova não chegar à máquina sem ninguém notar. À mão continua valendo ([Atualizar à mão](../04-operacao/06-deploy-por-pipeline.md#atualizar-à-mão)) |
| **A troca do contêiner na execução seguinte à que pulou um servidor no ar** | Não registrada. O pulo foi visto na noite de 2026-12-25: com uma transmissão no ar, a atualização não trocou o contêiner e deixou para uma execução seguinte. Nas execuções da tarde desse dia o servidor estava fora do ar: a pergunta "está no ar?" só tinha respondido, certo, "não está no ar". No arranjo antigo, a espera só tinha sido vista com o `deploy/update.sh` rodado à mão e a transmissão simulada; um deploy do workflow com uma transmissão no ar nunca foi visto, e o workflow foi apagado em 2026-12-25 | O deploy recriar o contêiner no meio de uma partida, se a pergunta responder errado com o jogo ou o codificador rodando ([Como o script sabe que um servidor está no ar](../04-operacao/06-deploy-por-pipeline.md#como-o-script-sabe-que-um-servidor-está-no-ar)) |
| **Dois jogos e duas capturas em 1080p a 60 ao mesmo tempo** | Não testado. As medições de 2026-12-24 foram com **um** jogo: placa a cerca de 26%, processador a cerca de 300% de 800% | Com dois servidores no ar, faltar processador ou placa: quadros perdidos nas duas transmissões. A saída é baixar a qualidade de um servidor no site (720p ou 30 quadros por segundo) |
| **1080p no YouTube de verdade, numa partida inteira** | Visto uma vez, por alguns minutos: no segundo teste de produção da tarde de 2026-12-25, a página de exibição do YouTube mostrou a live tocando em 1920x1080 ([o registro](#o-segundo-teste-de-produção-da-tarde-1522-a-1536)). A taxa de bits com que ela saiu não foi registrada. Da live da manhã, a qualidade **não foi relatada** | O upload de cerca de 12 Mbit/s por horas, e o que o YouTube faz com esse vídeo |
| **O caminho novo do vídeo no programa, dentro do contêiner, com uma partida real** | Rodou em produção em 2026-12-25: o programa abriu o jogo e a captura numa partida de verdade, e o vídeo chegou ao YouTube. O tamanho foi visto no segundo teste da tarde, na página do YouTube: 1920x1080. O que **não** foi conferido: os quadros por segundo e a taxa com que saiu (as linhas `The game was started at ...` e `The capture was started at ...` do log dizem, e não foram copiadas para cá) | Um tamanho diferente do escolhido no site passaria sem ninguém notar |
| **O contêiner com substitutos, com o programa de hoje, do envio em diante** | Em 2026-12-24 rodou até `The capture was started.`; o fluxo RTMP não foi conferido nessa execução | O envio e o fim da partida com o programa de hoje só foram vistos na máquina real. E o site de mentira deste nível não serve as partidas: o título com placar não é exercitado aqui |
| **Duas transmissões ao mesmo tempo num canal** | Vistas em 2026-12-26, em produção, por cerca de 25 minutos, com um jogador em cada servidor ([O que 2026-12-26 acrescentou](#o-que-2026-12-26-acrescentou)) | Duas partidas cheias ao mesmo tempo, por horas, ainda não foram vistas |
| **Uso por muitas horas** | Não testado. Os testes registrados duraram minutos, e a live de 2026-12-25, 56 minutos | Vazamento de memória, disco, Steam pedindo login, o jogo travando |
| **A revisão de organização (2026-12-24) fora dos testes unitários** | Publicada na noite de 2026-12-24: o pull request #6 foi mesclado na `main`, o **Build and publish** reconstruiu a imagem e o **Deploy to the homelab** (o workflow de deploy de então, apagado em 2026-12-25) a levou à máquina. Antes disso estava só na branch `feature/organization-review`. Esse deploy foi a primeira vez em que o `game.sh` novo (a linha de comando montada uma vez só, com `set --`) e uma rede por servidor foram usados na máquina. **A partida de 20:16 a 20:49 rodou com a imagem anterior. Depois do deploy (21:58), o jogo de verdade foi iniciado à mão pelo script novo, num mapa local e sem servidor: o `hl2_linux` nasceu por baixo do VirtualGL, com os mesmos argumentos, desenhou em 1920x1080 com a placa (24 % de uso) e foi fechado. Conferido na máquina depois do deploy: o contêiner está na rede `l4d2-match-stream_servidor-1`, a rede antiga `l4d2-match-stream_default` foi removida, a rede da casa não responde de dentro dele (o roteador e outro computador deram tempo esgotado) e a internet responde. A primeira partida de verdade transmitida com o script novo e com as redes novas foi a live de 2026-12-25: a máquina rodava a imagem desse deploy.** O programa recusando um endereço `http` não foi visto; o contêiner com substitutos não rodou com esse código | Um erro no `game.sh` só aparece quando o jogo não abre. Que um contêiner deixou de alcançar o outro não foi conferido. O resto é reorganização do código, coberta pelos testes unitários |
| **O reinício do jogo enquanto o YouTube recusa a criação: a correção em produção** | O defeito foi visto uma vez, em produção, na noite de 2026-12-24: às 20:35, numa troca de mapa, o programa reiniciou o jogo com `The game did not join the server in time and will be started again.`, embora ele já tivesse entrado. Corrigido no código em 2026-12-25, com teste unitário (`AGameThatJoinedIsNotStartedAgainWhileTheBroadcastIsRefused`), e **publicado no mesmo dia** (pull request #8; a imagem chegou à máquina, revisão `61830e7`). A correção **não foi vista agindo em produção**: o caso não se repetiu, e o teste em produção da tarde não o exercitou, pelo que ficou registrado | Se a correção não valer na máquina como vale no teste unitário, o jogo é reiniciado sem necessidade no meio das recusas. Só acontece enquanto a criação da transmissão falha por mais de 3 minutos (`Stream:Game:StartTimeout`). Com o YouTube aceitando, não acontece ([Pontos de atenção](../06-pontos-de-atencao.md#um-defeito-visto-em-produção-em-2026-12-24-corrigido-em-2026-12-25)) |
| **O ambiente do `tini` lido de dentro do jogo** | Não testado. Que o primeiro processo guarda `VNC_PASSWORD` e as `Stream__*` vem de como o Linux funciona, não de uma medição | Um jogo explorado poderia ler a chave de transmissão em `/proc/1/environ` |
| **Uma partida cheia ouvida com a correção do som** | Vista em parte. A correção de 2026-12-27 foi provada com um tom de teste e alguns tiros, com um jogador, por alguns minutos, e no mesmo dia quem relatou o chiado ouviu uma live de teste, jogando sozinho, e achou o som mais limpo ([O que 2026-12-27 acrescentou](#o-que-2026-12-27-acrescentou)). Uma partida com várias pessoas falando ainda não foi ouvida | Com várias pessoas falando e muita ação, o som pode mostrar o que o tom não mostra: os ajustes de 0,33 ms vistos no tom, ou as falhas da voz medidas dentro do contêiner em 2026-12-26, que ninguém confirmou de ouvido |
| **Wake on LAN** (ligar a máquina só quando houver jogo) | Não testado; é só uma ideia | — |
| **Addons da conta depois do registro como caster** | Visto com três addons, em ZoneMod, com um jogador: no terceiro teste de produção da tarde de 2026-12-25, a HUD, as texturas HD e o céu novo carregaram, e a conta não foi recusada nem expulsa ([o registro](#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)). Antes disso: a HUD de casting desenhada num servidor de teste em ZoneMod (item 29 dos pontos de atenção) e, na noite de 2026-12-24, numa partida de verdade em produção | Uma partida inteira com 8 jogadores e os addons, e outros modos de partida: **não testados** |
| **O instalador de addons e de fontes dentro da imagem publicada, fora do que a noite de 2026-12-25 mostrou** | Nessa noite, o jogo carregou os addons instalados pela imagem publicada. Não vistos: acrescentar ou tirar um item da lista com ela, e um volume novo recebendo tudo do zero | Um addon que não chega, ou que fica depois de sair da lista |
| **Bloqueio do `callvote Kick`**, isolado | Em 2026-12-24 a votação não começou, mas o registro não separa o bloqueio do plugin do `sv_vote_issue_kick_allowed 0` | Só importa num servidor com a votação de kick do jogo ligada |
| A votação do `!kickspecs` | Não observada em jogo; a conclusão vem da leitura do código | — |
| **`l4d2_broadcast_accounts` 1.2.0 em produção** | Visto em parte: na noite de 2026-12-24, numa partida de verdade, a conta entrou e ficou entre os espectadores. Na live de 2026-12-25 ela apareceu como sobrevivente por cerca de um minuto e meio, no começo, porque o servidor ainda era o jogo puro e os plugins do modo de partida não estavam carregados ([item 31](../06-pontos-de-atencao.md#31-a-conta-de-transmissão-apareceu-como-sobrevivente-com-o-placar-aberto-no-começo-da-live)); no teste em produção da tarde, com a regra do modo de partida publicada, o programa só abriu o jogo depois de o ZoneMod carregar. O resto (a volta aos espectadores depois de ser movida, o limite de tempo sozinha, a imunidade) só foi testado num servidor local | A conta desconectada no meio de uma noite de jogos, ou a ConVar abaixo dos 5 minutos do programa (a conta sai e volta) |
| **O painel de boas-vindas por cima do jogo** | Visto uma vez, cerca de 100 s depois de ir ao ar, num contêiner novo. Desde então o programa manda os comandos a cada verificação; uma execução depois disso ficou limpa | Não foi reproduzido: ninguém viu o painel abrir e ser fechado |
| **O acesso ao YouTube pelo site, contra o Google, ao longo de dias** | Visto na noite de 2026-12-24 (com as chaves de verdade no site de produção, o pedido de token respondeu `200`) e na live de 2026-12-25, criada com esse acesso. Antes disso o site só tinha sido testado com um Google de mentira, e o contêiner com um site substituto e RTMP local | O que acontece quando o Google recusa, e quando o *refresh token* deixa de valer, continua sem ter sido visto |
| `sm_immunity_mode` 2 e 3 | Não testados; pela regra do SourceMod também protegem | — |
| Plugins que ignoram a conta: a fila (`l4d2_shared_queue`) e o aviso de outro servidor (`l4d2_server_redirect`) | A ficha do projeto não registra um teste em jogo para estas duas mudanças. As outras quatro (AFK, Confogl, troca de times, `spechud`) estão na tabela acima | As mudanças são pequenas e seguem o mesmo padrão, mas "pequena" não é "testada" |
| Câmera 1.2.0: o Tank de um jogador de verdade e o Tank que passa de um jogador para outro | Não testado: o teste local foi com um Tank de bot. Na live de 2026-12-25 o Tank ganhou o foco, mas o relato não diz se era de um jogador, e o Tank que troca de mãos não foi visto. O código trata os dois casos (o `userid` novo recomeça o prazo) | A câmera pode demorar a achar o Tank de um jogador ou ficar tempo demais nele; os dois valores mudam por ConVar, sem compilar de novo |
| **A câmera com os dois times cheios de jogadores de verdade** | A 1.3.0 foi vista numa partida de verdade em 2026-12-25, com **um** jogador: a câmera o acompanhou para o lado dos infectados, e o Tank ganhou o foco em terceira pessoa. Com jogadores nos dois times, não. A 1.4.0, que conserta a câmera em terceira pessoa, chegou aos servidores de jogo na tarde de 2026-12-25 e foi seguida pela 1.5.0; no teste em produção desse dia havia, de novo, **um** jogador | A câmera ou o registro como caster se comportarem diferente com jogadores nos dois times |
| **Câmera 1.5.0**: a imagem dos cortes do diretor, e o diretor com jogadores de verdade | Não testado: o teste de 2026-12-25 leu as decisões da câmera num registro, com bots, sem o jogo aberto, e foi feito com o diretor escrito sobre a `1.3.0`, antes de ele ser juntado à `1.4.0`. O `.smx` daquele teste foi só carregado; com uma conta de transmissão de verdade ele não rodou ali. Depois, a `1.5.0` chegou aos servidores de jogo (pull request #9) e o servidor de produção a carregou (visto em `sm plugins list`); o teste em produção das 13:19 às 13:31, pelo que ficou registrado, não exercitou o diretor. No segundo teste da tarde, com a `1.5.0`, um caso foi visto na imagem (a câmera indo para o jogador que atirava, em primeira pessoa); o infectado que toma um corpo ou ataca e o foco no Tank, não | Cortes rápidos demais ou no jogador errado numa partida de pessoas. `stream_camera_action_seconds` aumenta o tempo mínimo de um plano, e `stream_camera_director 0` volta à câmera da `1.4.0`, os dois sem compilar de novo; os pontos de cada situação só mudam compilando |
| **Câmera 1.5.1 em produção** | Não vista. As três correções foram testadas num servidor local em 2026-12-25; o segundo teste de produção desse dia rodou com a `1.5.0` no servidor de jogo. Um servidor com o plugin de *ready-up* antigo, o caso que a terceira correção cobre, não foi testado ([As revisões de código da tarde](#as-revisões-de-código-da-tarde-e-as-correções)) | Um defeito que só aparece com jogadores de verdade: a troca de lados no meio de uma partida, por exemplo |
| **Câmera 1.6.0**: a imagem de um infectado em terceira pessoa, e com jogadores de verdade | Não visto: o teste de 2026-12-27 leu as decisões da câmera num registro, com bots, sem o jogo aberto ([o registro](#os-infectados-em-terceira-pessoa-2026-12-27)). O Tank já era mostrado assim, e foi visto em lives | Um enquadramento ruim de uma classe: a câmera atrás de um infectado encostado numa parede, por exemplo. A inclinação se ajusta com `stream_camera_third_person_pitch`, sem compilar de novo. A regra de não cortar entre quem agarra e quem é agarrado só foi vista com um Jockey de bot |
| **O jogo que só volta a um servidor com modo de partida, em produção** | Não visto. Tem teste unitário, de 2026-12-25. O caso precisa de um servidor de jogo que reinicie no meio de uma live e volte como o jogo comum | Se a regra não valer na máquina como vale no teste, a conta de transmissão toma o lugar de um jogador, no ar, enquanto o tempo de terminar corre |
| `l4d2_fix_team_shuffle` 1.1.0: a conta que herda o lugar de um jogador que saiu | Não testado: precisa de um segundo jogador real que saia antes da troca de mapa. Só o caminho de quem entra foi visto em jogo | A conta ser mandada para o time desse jogador; o `l4d2_broadcast_accounts` 1.2.0 a devolveria aos espectadores no quadro seguinte |
| A conta posta nos sobreviventes pelo próprio jogo na troca de mapa | Visto uma vez em 2026-12-24, na troca de mapa seguinte a uma rodada em que o `spechud` antigo tinha movido a conta: ela entrou nos sobreviventes e voltou aos espectadores no mesmo segundo. Não se repetiu nas trocas com os plugins novos | Com uma vaga livre nos sobreviventes, a conta ocupar o lugar por um instante |
| **O vídeo da transmissão na página do servidor, fora do caminho que a noite de 2026-12-25 mostrou** | O caminho sem falhas foi visto em produção, com transmissões públicas ([o registro](#o-teste-de-produção-da-noite-2026-12-25)). O pedido do pull request #15 foi aceito pelo YouTube em mais duas transmissões dessa noite, e o site v0.10.98 foi conferido num navegador ([o registro](#o-site-e-o-pedido-de-incorporação-conferidos-de-novo-noite-de-2026-12-25)). Não vistos: uma transmissão privada ou não listada de ponta a ponta (o site não mostra uma privada); o pedido na criação (`enableEmbed`) num canal com os recursos avançados já ativados; o pedido recusado e repetido, como o pull request #15 faz (só testes unitários); um programa que morre sem avisar o fim | O YouTube não deixar a live tocar dentro da página (o papel dos recursos avançados do canal é um ponto aberto, [item 44](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)); o vídeo ficar na página por até 90 s depois de um programa que morreu; um aviso por anúncio no log se o site for mais antigo que o programa ([item 45](../06-pontos-de-atencao.md#45-o-anúncio-do-vídeo-só-serve-com-o-site-novo-no-ar)) |
| **A correção da transmissão preta, fora das duas rodadas que a provaram** | A causa foi provada e a correção vista em produção na noite de 2026-12-25, em duas partidas novas seguidas, com um jogador ([a investigação](#a-investigação-da-transmissão-preta-noite-de-2026-12-25)). Não vistos: **uma partida inteira com 8 jogadores**; outros modos de partida | A tela preta voltar num caso que as rodadas não cobriram. O programa não a percebe: só a imagem diz ([item 46](../06-pontos-de-atencao.md#46-a-transmissão-de-uma-partida-nova-saía-preta)) |
| **A regra que espera o jogo desenhar, numa troca de mapa e numa partida sem ninguém para assistir** | Não testados. **Uma troca de mapa durante uma transmissão** não foi vista com a regra nova; o limite de 1 minuto, para **a partida sem ninguém para assistir**, só tem testes unitários. O teste do contêiner com o jogo substituto também não foi rodado com ela | A transmissão demorar a voltar depois de uma troca de mapa, ou os comandos chegarem cedo demais ([item 47](../06-pontos-de-atencao.md#47-o-jogo-aparece-como-ativo-no-servidor-antes-de-desenhar-a-partida)) |
| **Desligar e ligar a máquina com o script de início corrigido** | Feito em 2026-12-25, às 23:29: segundos depois o contêiner estava de pé, sem reiniciar em laço ([O reinício da máquina](#o-reinício-da-máquina)). Antes disso a correção tinha sido vista duas vezes com `stop` e `up -d` do mesmo contêiner | Era o contêiner ficar reiniciando depois de a máquina ligar ([item 48](../06-pontos-de-atencao.md#48-um-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)) |
| **O que sobrou do caminho do YouTube desta revisão, contra o YouTube de verdade** | Visto em parte na [live de teste de 2027-01-01](#a-live-de-teste-de-2027-01-01): o apagar de uma transmissão que nunca entrou no ar, o encerramento automático com a resposta `complete`, a transmissão nova e o limite por partida. Continuam não vistos: a transmissão apagada porque não pôde ser ligada à chave de stream; alguém encerrando a live à mão no YouTube Studio; uma queda de rede de verdade no meio de uma live; e a transmissão criada cuja resposta se perdeu, que o programa continua sem conhecer | Uma transmissão sobrando no canal à espera de um vídeo, ou um trecho da partida fora do ar ([item 15](../06-pontos-de-atencao.md#15-uma-falha-na-ligação-com-a-chave-deixa-uma-live-órfã) e [itens 51 a 55](../06-pontos-de-atencao.md#51-o-youtube-encerra-a-transmissão-no-meio-da-partida-e-o-programa-abre-outra)) |

## ✅ Autoavaliação

1. Os testes unitários do YouTube passam. O que isso garante, e o que não garante?
   <details><summary>Resposta</summary>Garante que o programa monta e envia as requisições esperadas (procurar ou criar a chave de stream, criar a transmissão, ligar as duas, encerrar, mandar o token de acesso que o site entregou). Não garante que o YouTube de verdade as aceita: as respostas do teste foram escritas por quem escreveu o teste. Isso só se soube em produção. Na noite de 2026-12-24 o programa pediu a criação de uma transmissão 31 vezes e o YouTube negou todas (<code>403 livePermissionBlocked</code>), porque as lives do canal ainda estavam bloqueadas. Na manhã de 2026-12-25, com as lives liberadas, a primeira transmissão foi criada, ligada, posta no ar, renomeada e encerrada. Foi uma live, em que o YouTube aceitou tudo: uma recusa no meio de uma live continua só nos testes.</details>

2. Como um teste do diretor "espera" um minuto sem demorar um minuto?
   <details><summary>Resposta</summary>O diretor recebe um <code>TimeProvider</code>. Nos testes ele é um <code>FakeTimeProvider</code>, que só anda quando o teste chama <code>Advance</code>. O cenário chama o diretor uma vez por "segundo" e avança o relógio falso; 60 voltas do laço são um minuto para o diretor e milissegundos para você.</details>

3. No teste de contêiner, como o programa conclui que "o jogo entrou no servidor"?
   <details><summary>Resposta</summary>Ele manda <code>status</code> pela porta de console e procura <code>hostname:</code> na resposta. O jogo de mentira responde <code>hostname: stand-in</code>. E sabe que "o jogo" está aberto porque existe um processo chamado <code>glxgears</code>, o <code>ProcessName</code> das configurações do teste. Mas desde 2026-12-24 "entrou no servidor" não basta: o programa também manda <code>getpos</code> e espera uma posição diferente de zero. O jogo de mentira responde <code>setpos 100.000000 200.000000 300.000000;setang ...</code>, e o programa conclui que o mapa carregou. Na execução de 2026-12-24, a transmissão e a captura começaram 15 s depois de o jogo de mentira ser aberto. Desde a noite de 2026-12-25 o programa espera também a posição <strong>mudar</strong>, ou 1 minuto; o jogo de mentira responde sempre a mesma posição, então, pela leitura do código, a transmissão do teste só começaria depois desse minuto. O teste não foi rodado de novo com a regra nova.</details>

4. Por que o arquivo do site de mentira não tem extensão `.json`?
   <details><summary>Resposta</summary>Porque o programa pede <code>api/v1/servers/servidor-test</code>, sem extensão, como na API de verdade. O servidor HTTP entrega o arquivo que tem exatamente esse caminho. O programa lê o corpo como JSON de qualquer jeito.</details>

5. O teste de contêiner passa numa máquina sem placa de vídeo. Isso prova que a transmissão funciona?
   <details><summary>Resposta</summary>Prova a imagem, a tela, o som, a captura, o atraso e o envio. Não prova a Steam, o jogo, o NVENC nem o VirtualGL, que no teste estão desligados ou trocados (<code>STREAM_STEAM=0</code>, <code>STREAM_GPU=0</code>, <code>libx264</code>). Essas partes só foram provadas na máquina real.</details>

6. Cite três coisas que ainda não foram testadas.
   <details><summary>Resposta</summary>Entre outras: uma partida inteira com as correções de 2026-12-25 (o teste em produção desse dia foi com um jogador e alguns minutos); o enquadramento do Tank com a câmera nova; a hipótese das partes do mapa faltando em terceira pessoa; o diretor da câmera 1.5.0 com jogadores de verdade; o prazo de início renovado agindo em produção; o YouTube recusando ou não respondendo no meio de uma live; uma transmissão com 4 ou mais jogadores de verdade, do começo ao fim; dois jogos e duas capturas em 1080p a 60 ao mesmo tempo; a máquina desligada na hora da atualização; o plugin da câmera 1.5.1 em produção; o uso por muitas horas; Wake on LAN; os addons numa partida inteira com 8 jogadores ou em outro modo de partida (o carregamento de três addons depois do registro como caster foi visto no terceiro teste da tarde de 2026-12-25, em ZoneMod, com um jogador); uma transmissão privada ou não listada de ponta a ponta; uma partida inteira e uma troca de mapa com a regra que espera o jogo desenhar a partida; e uma partida sem ninguém para assistir. Saíram desta lista na noite de 2026-12-25 a causa da tela preta, que foi provada e corrigida, e, às 23:29, desligar e ligar a máquina com o script de início corrigido. Saíram em 2026-12-26 as duas transmissões simultâneas no mesmo canal, vistas com um jogador em cada servidor, e o começo de uma transmissão com 4 ou mais jogadores de verdade. Saíram desta lista em 2026-12-25: de manhã, o caminho do YouTube que dá certo e o reinício da máquina; à tarde, a imagem nova (o argumento <code>+mat_queue_mode 0</code> conferido no contêiner Linux), a regra do modo de partida contra o site de verdade e o plugin da câmera 1.4.0 nos servidores de jogo; no fim da tarde, o deploy novo de ponta a ponta e a live a 1920x1080 na página do YouTube; à noite, o vídeo da transmissão na página do servidor, o instalador de addons dentro da imagem publicada e a atualização que pula um servidor no ar.</details>

7. Os testes unitários passaram de 42 para 90 (e depois para 114, 115, 125, 128, 139, 140, 142, 143 e, em 2026-12-25, 167 no fim da tarde, 186 à noite, 196 depois das correções da incorporação e 204 depois das correções da transmissão preta). Cite duas classes novas em relação às cinco do começo e o que cada uma prova.
   <details><summary>Resposta</summary>Por exemplo: <code>GameClientTests</code> (os três estados do jogo, contra um console de mentira), <code>BroadcastWriterTests</code> (o texto do título e da descrição), <code>BroadcastJournalTests</code> (quando o título muda, com o atraso), <code>DelayedPublisherTests</code> (um segmento com erro não para o envio), <code>StreamWorkerTests</code> (o YouTube que recusa não derruba o programa) e, as mais novas, <code>VideoFormatTests</code> (os marcadores de vídeo trocados nos argumentos) e <code>BroadcastPlanTests</code> (o vídeo do plano vem antes do das configurações).</details>

8. A leitura do plano de transmissão foi testada de três jeitos. Quais, e o que nenhum deles cobre?
   <details><summary>Resposta</summary>Nos testes unitários do programa (<code>HubClientTests</code>, com JSON escrito no teste), nos testes do site (<code>BroadcastProgramTests</code>, do lado de quem responde) e com o programa de verdade, no Windows, lendo um site local com uma chave gerada na tela. Nenhum dos três cobre o contêiner na máquina, o site de produção, nem o outro pedido feito com a mesma chave: o token de acesso, que depende do Google de verdade. Isso só foi visto fora dos testes, em produção, na noite de 2026-12-24: o plano lido com a chave de verdade, uma partida detectada e o pedido de token respondendo <code>200</code>.</details>

9. As correções da primeira live foram publicadas e passaram por um teste em produção em 2026-12-25, das 13:19 às 13:31. Por que a página não as dá como testadas de vez?
   <details><summary>Resposta</summary>Porque o teste foi com um jogador e durou alguns minutos, não uma partida inteira. Ele mostrou o que mostrou: o programa não abriu o jogo com o servidor ainda no jogo comum, a transmissão abriu em cerca de 50 s com o ZoneMod carregado, a imagem ficou entre 53 e 60 imagens por segundo, a câmera foi vista em primeira e em terceira pessoa, o painel do <em>ready-up</em> ficou escondido e a transmissão encerrou sozinha. Ficaram de fora o enquadramento do Tank, a hipótese das partes do mapa faltando em terceira pessoa, os dois times cheios, o diretor da câmera 1.5.0 (naquele momento, testado só num servidor local com bots, pelo registro das decisões; no segundo teste da tarde, um caso foi visto) e o prazo de início renovado, que precisa do YouTube recusando a criação.</details>

10. O deploy saiu deste repositório em 2026-12-25. O que foi testado do arranjo novo, e o que não foi?
   <details><summary>Resposta</summary>Primeiro foram experimentadas na máquina as partes de leitura: o arquivo de Compose do commit da imagem foi baixado e validado, e era idêntico ao que estava em uso; a comparação "está atualizado?" respondeu "atualizado"; "não está no ar" respondeu certo. Os testes do próprio repositório privado passam. Depois, no mesmo dia, o conjunto rodou de ponta a ponta: à mão, antes do merge do pull request #10, achou a imagem igual e não mexeu no servidor; depois do merge, baixou a imagem nova, trocou o Compose, recriou o <code>servidor-1</code> na revisão <code>651a247</code> e apagou a imagem antiga; e uma execução agendada, que ninguém começou, achou tudo em dia. Na noite desse dia, uma execução encontrou um servidor no ar e o pulou. Não foi testado: a máquina desligada na hora da atualização. O que se sabia do arranjo antigo (o runner, o <code>deploy/update.sh</code> rodado à mão, o workflow depois dos merges) é história: os três arquivos foram apagados.</details>
