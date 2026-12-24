# O projeto

[← Início](../README.md) · Próximo: [Arquitetura →](02-arquitetura.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** um programa abre o Left 4 Dead 2 como espectador quando uma partida começa, grava a tela, segura o vídeo por um minuto numa fila em disco e só então o envia ao YouTube — tudo sem ninguém operando.

## O problema

A comunidade tem servidores de Left 4 Dead 2 (L4D2) onde se jogam partidas competitivas no modo **versus** (4 sobreviventes contra 4 infectados) com a configuração **ZoneMod**. Muita gente quer assistir. Hoje, para uma partida ir ao ar, alguém precisa estar no computador: abrir o jogo, entrar como espectador, abrir o programa de transmissão, criar a live, escolher quem mostrar e encerrar no fim. Se essa pessoa não está, a partida não é transmitida.

O projeto resolve dois problemas ao mesmo tempo.

### 1. Transmitir sem operador

Tudo o que a pessoa fazia vira trabalho de um programa:

| O que a pessoa fazia | Quem faz agora |
|---|---|
| Ficar de olho no servidor para saber se há jogo | O programa pergunta ao site, a cada 10 s, quem está no servidor |
| Abrir o jogo e entrar no servidor | O programa abre o jogo já com `+connect <endereço>` |
| Ir para os espectadores e trocar de jogador | Um plugin no servidor de jogo faz isso com a conta |
| Criar a live no YouTube | O programa chama a API do YouTube |
| Capturar e enviar | Dois processos `ffmpeg` controlados pelo programa |
| Encerrar tudo quando acaba | O programa fecha o jogo, espera o vídeo acabar de sair e encerra a live |

### 2. O atraso anti-ghosting

**Ghosting** é usar a transmissão para espiar o adversário. No versus, os infectados escolhem onde nascer e armam emboscadas; os sobreviventes não sabem onde eles estão. Se a live mostra o jogo em tempo real, basta um sobrevivente abrir o YouTube no celular para ver, pela câmera do espectador, onde os infectados estão escondidos. A partida deixa de ser justa.

A defesa clássica é o **atraso**: o público vê o que aconteceu há algum tempo, quando a informação já não serve. Aqui o requisito é duro:

> A transmissão chega ao público com **pelo menos 1 minuto** de atraso.

"Pelo menos" importa. Um atraso de 55 s por causa de um detalhe de implementação é uma falha; um de 63 s não é. Por isso o atraso não é um efeito colateral de buffers: é uma **regra explícita no código**, com testes. A regra inteira cabe em uma linha de [`SegmentQueue.cs`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs):

```csharp
public bool HasDue(DateTimeOffset now)
{
    return segments.TryPeek(out var segment) && segment.CompletedAt + delay <= now;
}
```

- `segments.TryPeek(...)` olha o pedaço de vídeo mais antigo da fila, sem tirá-lo.
- `segment.CompletedAt` é a hora em que o programa viu aquele pedaço **terminar de ser gravado**.
- `+ delay <= now` só é verdadeiro quando já se passou o atraso inteiro desde então.

Enquanto essa conta não fecha, o pedaço fica parado no disco e nada dele sai da máquina. Como o conteúdo de um pedaço é sempre **mais velho** que o momento em que ele ficou pronto, o que o público vê tem, no mínimo, `delay` de idade. No teste ponta a ponta de 2026-12-23 a imagem chegou **63 s** depois ([Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md)).

> 💡 **Analogia.** É o "ao vivo com atraso" das emissoras de TV, que seguram o sinal alguns segundos para poder cortar um palavrão. A fita roda, entra numa fila e sai do outro lado depois de um tempo fixo. **Onde a analogia deixa de valer:** na TV o atraso serve para alguém intervir no conteúdo; aqui ninguém mexe no vídeo. O atraso existe só para a informação envelhecer.

## A ideia em uma imagem

```mermaid
flowchart LR
    SITE["Site<br/>(L4D2 PlayStats Hub)"]
    PROG["Programa<br/>(worker .NET)"]
    JOGO["Left 4 Dead 2<br/>conta de transmissão,<br/>como espectador"]
    SRV["Servidor de jogo<br/>+ plugins"]
    FILA[("Fila de segmentos<br/>em disco, 1 min")]
    YT["YouTube"]
    PUB["Público"]

    PROG -- "(1) há partida?" --> SITE
    PROG -- "(2) abre e controla" --> JOGO
    JOGO -- "(3) entra no servidor" --> SRV
    SRV -- "(4) espectador +<br/>qual jogador mostrar" --> JOGO
    JOGO -- "(5) tela e som" --> FILA
    FILA -- "(6) só depois do atraso" --> YT
    YT --> PUB
```

Seis passos, e cada um deles é uma parte da wiki. O passo a passo com horários está em [A jornada de uma transmissão](03-jornada-de-uma-transmissao.md).

## As decisões e os porquês

| # | Decisão | Em vez de | Por quê, em uma linha |
|---|---|---|---|
| 1 | Um **cliente real do jogo** como espectador | SourceTV | A visão do espectador real é a que a comunidade conhece; o SourceTV do L4D2 é limitado |
| 2 | **Uma conta Steam por servidor** transmitido | Uma conta para todos | Uma conta não abre o jogo em dois lugares ao mesmo tempo |
| 3 | **Um canal** do YouTube, uma **chave de transmissão por contêiner** | Um canal por servidor | Um canal aguenta várias lives ao mesmo tempo |
| 4 | **Linux em contêiner**, um por servidor | Um computador (ou uma sessão de desktop) por servidor | Cada transmissão precisa de tela, som, conta e disco só dela |
| 5 | Atraso como **fila de segmentos em disco** | Um atraso "embutido" em algum buffer | O atraso vira uma regra visível, exata, testável e sem recodificar |
| 6 | Abrir o jogo **direto**, sem pedir à Steam | Pedir ao cliente da Steam para abrir o jogo | Pela Steam o jogo parava numa janela e desenhava sem a placa de vídeo |
| 7 | Saber da partida **pelo site**, não pelo servidor de jogo | Um plugin avisando o programa | O site já sabe quem está em cada servidor; o programa só precisa perguntar |
| 8 | A conta de transmissão tratada **"como se não existisse"** pelos plugins | Tratar como um espectador comum | Um espectador comum entra em fila, conta como "esperando vaga" e pode ser expulso |

### 1. Cliente real × SourceTV

O **SourceTV** é o recurso do motor Source em que o próprio servidor de jogo gera uma "câmera de TV" para espectadores. Parece o caminho óbvio: não gasta uma conta nem uma cópia do jogo. Ele foi descartado por dois motivos:

- O SourceTV do L4D2 é limitado.
- O que a comunidade está acostumada a ver é a **visão do espectador real**: o HUD (*heads-up display*, as informações desenhadas sobre a imagem) de espectador do ZoneMod e a câmera em primeira e terceira pessoa acompanhando um jogador.

Então a transmissão é, literalmente, **alguém assistindo**: uma instância do jogo, com uma conta Steam de verdade, conectada ao servidor como qualquer espectador. A diferença é que ninguém está na frente dela.

> ⚠️ **Atenção.** Essa decisão tem um preço que aparece no resto da wiki inteira. Um cliente real precisa de uma conta Steam com o jogo comprado, do cliente da Steam aberto, de uma tela para desenhar, de uma placa de vídeo e de som. Quase todas as páginas de [Fundamentos](../README.md#2-fundamentos) existem por causa desta linha.

### 2. Uma conta por servidor

Uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Dois servidores transmitidos ao mesmo tempo precisam de **duas contas**, cada uma com o Left 4 Dead 2 (que é pago). A conta é usada **só para transmitir**.

Essa conta tem um nome nesta wiki: **conta de transmissão**. No site, cada servidor de jogo tem um campo "Conta de transmissão" (o SteamID64 dela). É esse número que amarra as peças: o programa entra no servidor com a conta, e os plugins do servidor reconhecem a conta pelo número. Detalhes em [Conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md).

### 3. Um canal, várias lives

Um canal do YouTube aguenta várias transmissões ao mesmo tempo (até 10 fluxos ativos). Então **um canal basta** para todos os servidores.

O que não pode ser compartilhado é a **chave de transmissão** (o "endereço secreto" para onde o vídeo é enviado). Cada contêiner usa a sua, e o nome dela vem de `Stream:Broadcast:YouTube:StreamTitle`. Se dois contêineres usassem o mesmo nome, os dois mandariam vídeo para a mesma chave.

```ini
# deploy/server.env.example (um arquivo destes por servidor de jogo)
Stream__Broadcast__YouTube__StreamTitle=servidor-1
```

> ⚠️ **Atenção.** Duas lives ao mesmo tempo no mesmo canal: **não testado**. E o programa falando com a API real do YouTube: **não testado**. O código que fala com o YouTube tem testes unitários das requisições, mas nunca falou com o serviço de verdade. O que foi feito de verdade, em 2026-12-24, é a configuração no Google e o *refresh token* do canal ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)). Veja [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md).

### 4. Linux em contêiner

Somando as decisões 1 e 2, cada servidor transmitido precisa de um "computador" só dele: uma tela, uma saída de som, uma conta Steam logada, uma instalação do jogo, uma pasta de vídeo em espera. Um **contêiner** entrega exatamente isso, várias vezes, na mesma máquina:

| O que cada transmissão precisa | Como o contêiner entrega |
|---|---|
| Uma tela 1280x720 só dela | Um `Xvfb` (tela virtual) por contêiner |
| Um som só dela | Um PulseAudio com um dispositivo falso por contêiner |
| Uma conta Steam e o jogo | Um **volume** por contêiner (`/home/stream`), onde ficam o login e o jogo |
| Configuração própria | Um arquivo `.env` por contêiner |
| A placa de vídeo | Compartilhada entre os contêineres (`runtime: nvidia`) |

A imagem é a mesma para todos, é construída pela pipeline e **não tem o jogo nem conta**: a Steam se baixa e baixa o jogo no volume, com a conta em que uma pessoa entra **uma vez**.

O preço dessa escolha é que nem a Steam nem o jogo foram feitos para rodar assim. A lista de problemas encontrados é longa (a Steam exige *user namespaces*, a tela fica preta com VirtualGL, o jogo precisa de bibliotecas de 32 bits de 2012...) e cada um virou uma parte de [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) e de [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md). O preço mais sério é o **isolamento afrouxado** do contêiner, discutido em [Pontos de atenção](../06-pontos-de-atencao.md#1-o-isolamento-do-contêiner-foi-afrouxado).

> 💡 **Analogia.** Cada contêiner é uma cabine de transmissão num estádio: cada cabine tem o seu monitor, o seu fone e o seu narrador, mas todas usam a mesma rede elétrica (a placa de vídeo) e o mesmo prédio (a máquina). **Onde a analogia deixa de valer:** as cabines de um estádio têm paredes de verdade. As deste projeto tiveram três travas de segurança removidas para a Steam funcionar.

### 5. O atraso como fila de segmentos em disco

O vídeo não é gravado como um arquivo só. O `ffmpeg` da captura corta a gravação em **segmentos** de 2 s, cada um um arquivo `.ts` numa pasta. O programa olha a pasta, anota quando cada arquivo ficou pronto e só entrega o arquivo ao `ffmpeg` do envio quando a idade dele passa do atraso. Depois de enviado, o arquivo é apagado.

O que essa forma entrega:

| Propriedade | Como |
|---|---|
| **Atraso exato e configurável** | É um número comparado com um relógio. Desde 2026-12-24 ele se define **no site**, por servidor (de 60 a 900 s, na aba de transmissão do servidor); sem valor no site, vale `Stream:Broadcast:Delay`. Em qualquer caso o programa **não aceita menos de 1 minuto** nem mais de 15 |
| **Sem recodificar** | O envio usa `-c copy`: o vídeo já comprimido só é reempacotado. O atraso não custa CPU nem placa de vídeo |
| **Visível** | A fila é uma pasta. Dá para listar os arquivos e ver o atraso acumulado |
| **Testável** | A regra é a classe [`SegmentQueue`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs), lógica pura, com 6 testes unitários e relógio falso |
| **Tolerante a queda do envio** | O arquivo só é apagado depois de escrito; se o envio cai, o mesmo segmento é tentado de novo |
| **Fim limpo** | Quando a partida acaba, a captura para, mas a live continua até o último segmento sair |

Quanto disco isso ocupa? Com os valores padrão (vídeo a 6000 kbit/s e áudio a 160 kbit/s), um minuto de fila são cerca de 60 × 6160 kbit ≈ **46 MB**.

A explicação completa, linha a linha, está em [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

### 6. Abrir o jogo direto, sem pedir à Steam

O caminho "normal" seria pedir ao cliente da Steam para abrir o jogo. Dentro do contêiner isso deu três problemas seguidos: o jogo abortava ao abrir, depois ficava esperando um clique numa janela "Processing Vulkan shaders" a cada abertura, e desenhava **por software** (processador a cerca de 270%, placa de vídeo a 0%).

A solução foi o script [`stream-game`](../../deploy/docker/game.sh): ele entra na pasta do jogo e roda o executável direto, dentro do conjunto de bibliotecas antigas que o jogo espera (o **Steam Linux Runtime 1.0**) e por baixo do **VirtualGL**, que leva o desenho para a placa. A Steam só precisa estar aberta e logada. Medido depois da mudança: placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo.

### 7. Saber da partida pelo site

O programa não fala com o servidor de jogo para saber se há partida. Ele pergunta ao **site** (o L4D2 PlayStats Hub), que já recebe de cada servidor a lista de quem está jogando: `GET /api/v1/servers/{publicId}`.

Uma partida "existe" quando o servidor está online e a soma de jogadores humanos nos dois times chega a um mínimo **por um tempo**; e só "acaba" depois de ficar abaixo do mínimo **por outro tempo**. Os padrões estão em [`MatchSettings.cs`](../../src/L4D2MatchStream/Settings/MatchSettings.cs):

```csharp
public class MatchSettings
{
    public int MinimumPlayers { get; init; } = 6;

    public TimeSpan StartAfter { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan StopAfter { get; init; } = TimeSpan.FromMinutes(5);
}
```

- `MinimumPlayers = 6`: seis humanos, somando sobreviventes e infectados. Bots e espectadores não contam.
- `StartAfter = 30 s`: é preciso ficar acima do mínimo por 30 s antes de a transmissão começar.
- `StopAfter = 5 min`: é preciso ficar abaixo do mínimo por 5 minutos antes de ela terminar.

Essa diferença entre o tempo de ligar e o de desligar chama-se **histerese**. Ela evita que a live abra e feche a cada troca de mapa, a cada jogador que cai e volta, ou a cada falha passageira do site. Veja [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md).

### 8. A conta "como se não existisse"

Um espectador comum mexe com o servidor: entra na fila de quem quer jogar, conta como "alguém esperando vaga", pode ser puxado para um time, pode ser expulso por um admin ou por uma verificação automática. A conta de transmissão não pode sofrer nada disso, e também não pode atrapalhar os jogadores.

A saída foi um plugin pequeno, o `l4d2_broadcast_accounts`, que responde a uma única pergunta para os outros plugins: **"este cliente é a conta de transmissão?"**. Cada plugin que conta, move ou expulsa jogadores passou a fazer essa pergunta e a pular a conta. Sem o plugin instalado, tudo funciona como antes. Desde a versão 1.2.0 (2026-12-24) ele também age sobre a conta: se alguma coisa a põe num time, ela volta para os espectadores; e, se ela ficar sozinha no servidor por tempo demais, ele a desconecta, para o servidor esvaziar ([Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md)). Veja [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md).

## O que o projeto faz

- Acompanha **um servidor de jogo por contêiner** e decide sozinho quando há partida.
- Abre o jogo com a conta de transmissão, entra no servidor e confere que entrou **e que o mapa já carregou**, para a live nunca começar numa tela de carregamento.
- Mantém a conta nos espectadores e **escolhe o jogador mostrado**: troca a cada 15 a 30 s, com chance de terceira pessoa e de mostrar um infectado (fase 1, câmera automática).
- Aceita **pedidos dos jogadores** pelo chat: `!cam <jogador>` e `!cam auto` (fase 2, já no plugin).
- Captura tela e som, codifica na placa de vídeo e corta em segmentos.
- Segura cada segmento pelo atraso e o envia por RTMP (*Real-Time Messaging Protocol*, o protocolo de envio de vídeo ao vivo).
- Cria a live no YouTube quando a partida começa e a encerra quando o último segmento sai.
- Mantém o **título** e a **descrição** da live em dia com o jogo: o título mostra a campanha, o placar e o servidor (`Dark Carnival 812 x 640 | Competitive 1`), e a descrição lista cada jogo da transmissão com o placar, quem jogou em cada time, o MVP e o endereço das estatísticas no site. O placar muda quando um mapa termina e chega ao título tão atrasado quanto o vídeo. Veja [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).
- Recupera-se sozinho de alguns tropeços: o jogo fecha, o jogo cai do servidor, a captura trava, o envio cai. Veja as seções ["E se...?"](03-jornada-de-uma-transmissao.md#e-se).
- Protege a conta de `sm_kick`, `sm_ban`, votações de expulsão do SourceMod e do `sm_kickspecs`, por uma imunidade de admin.
- Atualiza-se sozinho: quando uma imagem nova é publicada, uma pipeline na própria máquina a baixa e recria cada servidor, **esperando a transmissão terminar** se houver uma no ar. Veja [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md).

## O que o projeto não faz

- **Não usa SourceTV.** É um cliente real.
- **Não sabe o que é "partida competitiva".** Ele conta jogadores humanos nos times de um servidor online. Não confere se o ZoneMod está carregado nem se é um jogo de campeonato. Seis humanos brincando no servidor configurado disparam uma live.
- **Não escolhe "o melhor lance".** A câmera automática é aleatória; a inteligência possível hoje é a dos jogadores pedindo com `!cam`.
- **Não mostra o placar ao vivo.** O placar do título vem das estatísticas do site: muda quando um mapa termina, não durante a rodada.
- **Não narra e não monta uma tela própria.** O que vai ao ar é o que o espectador vê no jogo.
- **Não guarda a gravação.** Cada segmento é apagado da máquina depois de enviado.
- **Não transmite dois servidores com um contêiner**, nem com uma conta.
- **Não faz o login na Steam nem instala o jogo.** Uma pessoa faz isso uma vez por contêiner, pela tela remota, digitando a senha e o código do Steam Guard.
- **Não liga nem desliga a máquina.** Ligar só quando houver jogo (Wake on LAN) é uma ideia; **não testado**.
- **Não torna a conta invulnerável.** Um admin root e o console do servidor ainda conseguem expulsá-la, por desenho do SourceMod. Veja [Pontos de atenção](../06-pontos-de-atencao.md#4-o-que-ainda-tira-a-conta-do-servidor).
- **Não avisa ninguém quando falha.** Há logs; não há alerta.

## Estado atual

O projeto é **experimental**. O que se sabe em 2026-12-24:

| Parte | Situação |
|---|---|
| Detecção de partida, estados da sessão, fila do atraso, requisições ao YouTube, leitura do site, estado do jogo, título e descrição | **90 testes unitários** (eram 42 em 2026-12-23) |
| Imagem do contêiner: tela, som, captura, atraso | Testada com um substituto no lugar do jogo ([`tests/container`](../../tests/container)) |
| Cliente da Steam dentro do contêiner | Testado na máquina real: instala, faz login, guarda o login no volume, baixa o jogo |
| Jogo dentro do contêiner, desenhando pela placa de vídeo | Testado: 60 quadros por segundo, placa entre 13% e 34% |
| Codificação pela placa (NVENC) dentro do contêiner | Testada (GTX 1060, driver 580) |
| **Ponta a ponta** com servidor de jogo de teste e servidor RTMP local | Testado em 2026-12-23: jogo aberto, conta em espectador, câmera no jogador, vídeo 1280x720 com som chegando **63 s** atrasado, fim limpo. Repetido em 2026-12-24 com o código novo: primeiro quadro já dentro do jogo, atraso medido de cerca de **64 s**, troca de mapa sem reconexão, parada em 3,7 s |
| Título e descrição a partir do jogo no ar | Testado em 2026-12-24 com um site de mentira e destino RTMP: o título mudou no **log**, um atraso depois de as partidas serem lidas. Contra o YouTube: **não testado** |
| Atraso definido no site | Testado em 2026-12-24 com um site de mentira: 90 s pedidos, `reaches the viewers 00:01:30 late` no log, envio aberto 93 s depois da captura |
| Segredos fora do alcance da Steam e do jogo; chave de transmissão fora do log | Testado em 2026-12-24 dentro do contêiner |
| Plugin da câmera: espectador, troca de câmera, `!cam` | Testado em servidor local (a versão 1.1.0, em 2026-12-24) |
| Imunidade da conta contra `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` e `sm_kickspecs` | Testada em servidor local com a conta real |
| Votação de kick do jogo (`callvote Kick`) contra a conta | Em 2026-12-24 a votação **não começou** |
| Atualização da máquina por pipeline | O runner está registrado e o script de atualização foi rodado à mão. O **workflow em si ainda não rodou** |
| **API do YouTube contra o serviço real** (criar, mudar título e descrição, encerrar) | **Não testado** |
| **Duas lives ao mesmo tempo** no mesmo canal | **Não testado** |
| **Wake on LAN** | **Não testado** |
| **Addons da transmissão** carregando depois do registro como caster | **Não testado** |
| **Uso por muitas horas** | **Não testado** |

A lista completa, com o que cada teste provou, está em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

> 🧪 **Experimente.** A parte que não depende de nada externo roda em um comando, na raiz do repositório:
>
> ```bash
> dotnet test
> ```
>
> São 90 testes (a saída registrada em 2026-12-23, com o código daquele dia, foi `Passed!  - Failed: 0, Passed: 42, Skipped: 0, Total: 42`). Para ver só os testes da regra do atraso: `dotnet test --filter "FullyQualifiedName~SegmentQueueTests"` (6 testes).

## Confusões comuns

| Par | A diferença |
|---|---|
| **Ghosting** × **cheat** | Ghosting não altera o jogo: é só olhar a live. Por isso a defesa não é um anti-cheat, é o atraso |
| **Atraso do projeto** × **latência do YouTube** | O atraso do projeto é a fila de 1 minuto, antes de o vídeo sair da máquina. O YouTube soma a latência dele por cima. O requisito é cumprido só com a primeira parte |
| **Conta de transmissão** × **caster** | A conta de transmissão é a conta Steam do espectador automático. *Caster* é um papel do servidor (o do comando `!cast`) que o plugin dá a essa conta para ela não ser tirada dos espectadores e poder carregar addons |
| **Canal** × **chave de transmissão** × **live** | O canal é um só. Cada contêiner tem a sua chave (o endereço de envio, reaproveitado). Cada partida ganha uma live nova (o evento que o público abre) |
| **Programa** × **contêiner** × **imagem** | O programa é o worker .NET. A imagem é o pacote com o programa e tudo de que ele precisa. O contêiner é uma imagem rodando, um por servidor de jogo |
| **Site (hub)** × **servidor de jogo** | O site é a aplicação web que sabe quem está jogando. O servidor de jogo é o processo do L4D2 onde a partida acontece. O programa pergunta ao primeiro e entra no segundo |

## ✅ Autoavaliação

1. Por que o requisito diz "pelo menos" 1 minuto, e onde no código ele é garantido?
   <details><summary>Resposta</summary>Porque um atraso menor que o combinado é uma falha de justiça da partida, e um maior não é. A garantia está em <code>SegmentQueue.HasDue</code>: um segmento só sai quando <code>CompletedAt + delay &lt;= now</code>. Como <code>CompletedAt</code> é a hora em que o segmento ficou pronto, o conteúdo dele é ainda mais velho.</details>
2. Por que não usar o SourceTV, que não gasta uma conta Steam?
   <details><summary>Resposta</summary>Porque o SourceTV do L4D2 é limitado e porque a comunidade já conhece a visão do espectador real: o HUD de espectador do ZoneMod e a câmera em primeira e terceira pessoa.</details>
3. Dois servidores de jogo transmitidos ao mesmo tempo precisam de quantas contas Steam, quantos canais do YouTube e quantas chaves de transmissão?
   <details><summary>Resposta</summary>Duas contas (uma conta não abre o jogo em dois lugares), um canal (ele aguenta várias lives) e duas chaves (uma por contêiner, com nomes diferentes em <code>StreamTitle</code>). Duas lives simultâneas ainda não foram testadas.</details>
4. O servidor está com 6 humanos. Um cai e volta em 40 s. A live é interrompida?
   <details><summary>Resposta</summary>Não. Para a partida "acabar" é preciso ficar abaixo do mínimo por <code>StopAfter</code> (5 minutos por padrão). É a histerese: ligar exige 30 s, desligar exige 5 min.</details>
5. O que o atraso custa em processamento? E em disco?
   <details><summary>Resposta</summary>Em processamento, quase nada: o envio usa <code>-c copy</code>, sem recodificar. Em disco, cerca de 46 MB por minuto de fila com os valores padrão (6000 + 160 kbit/s).</details>
6. Cite três coisas que o projeto <b>não</b> faz.
   <details><summary>Resposta</summary>Exemplos: não usa SourceTV; não distingue uma partida competitiva de seis pessoas brincando; não guarda a gravação; não faz o login na Steam sozinho; não torna a conta imune a root e ao console; não avisa quando falha.</details>

📚 [SourceTV (Valve Developer Community)](https://developer.valvesoftware.com/wiki/SourceTV) · [Transmissões ao vivo no YouTube: visão geral da API](https://developers.google.com/youtube/v3/live/getting-started) · [O que é um contêiner (Docker)](https://docs.docker.com/get-started/docker-concepts/the-basics/what-is-a-container/)
