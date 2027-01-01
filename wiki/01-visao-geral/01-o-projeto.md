# O projeto

[← Início](../README.md) · Próximo: [Arquitetura →](02-arquitetura.md)

> Conferida contra o código em 2026-12-25.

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
| 3 | **Um canal** do YouTube, uma **chave de stream por servidor de jogo** | Um canal por servidor | Um canal aguenta várias lives ao mesmo tempo |
| 4 | **Linux em contêiner**, um por servidor | Um computador (ou uma sessão de desktop) por servidor | Cada transmissão precisa de tela, som, conta e disco só dela |
| 5 | Atraso como **fila de segmentos em disco** | Um atraso "embutido" em algum buffer | O atraso vira uma regra visível, exata, testável e sem recodificar |
| 6 | Abrir o jogo **direto**, sem pedir à Steam | Pedir ao cliente da Steam para abrir o jogo | Pela Steam o jogo parava numa janela e desenhava sem a placa de vídeo |
| 7 | Saber da partida **pelo site**, não pelo servidor de jogo | Um plugin avisando o programa | O site já sabe quem está em cada servidor; o programa só precisa perguntar |
| 8 | A conta de transmissão tratada **"como se não existisse"** pelos plugins | Tratar como um espectador comum | Um espectador comum entra em fila, conta como "esperando vaga" e pode ser expulso |
| 9 | As configurações da transmissão e as chaves do YouTube **moram no site**; o site entrega ao programa só um **token de acesso** (2026-12-24) | Tudo no `.env` de cada contêiner | O dono configura pela tela do site, como o resto; e o *refresh token* fica num lugar só |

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

O que não pode ser compartilhado é a **chave de stream** (o "endereço secreto" do YouTube para onde o vídeo é enviado). Cada servidor de jogo usa a sua, e o nome dela no canal é o **identificador público do servidor de jogo** no site. O programa procura no canal uma chave com esse nome e, se não acha, cria. Como cada contêiner transmite um servidor diferente, dois contêineres nunca mandam vídeo para a mesma chave.

> ⚠️ **Atenção: dois nomes parecidos.** Nesta wiki, **chave de stream** é a do YouTube (o endereço de envio do vídeo). **Chave de transmissão** é outra coisa: a chave com que o programa se apresenta ao **site** (`Stream__Hub__Key`), explicada na [decisão 9](#9-as-configurações-e-as-chaves-moram-no-site). Até 2026-12-24 a wiki chamava a do YouTube de "chave de transmissão", e o nome dela vinha de uma configuração do contêiner (`StreamTitle`), que deixou de existir.

> ⚠️ **Atenção.** Duas lives ao mesmo tempo no mesmo canal: vistas em 2026-12-26, com um jogador em cada servidor ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)); duas partidas cheias ao mesmo tempo, por horas, não. O programa falando com a API real do YouTube foi visto pela primeira vez em 2026-12-25, na primeira live de verdade, com **uma** transmissão: criar, ligar à chave de stream, entrar no ar, mudar o título e encerrar funcionaram ([O que foi testado](../05-testes/01-o-que-foi-testado.md)). Antes disso, o código que fala com o YouTube só tinha testes unitários das requisições, e em 2026-12-24 foi feita a configuração no Google e o *refresh token* do canal ([Canal do YouTube](../04-operacao/03-canal-do-youtube.md)). Veja [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md).

### 4. Linux em contêiner

Somando as decisões 1 e 2, cada servidor transmitido precisa de um "computador" só dele: uma tela, uma saída de som, uma conta Steam logada, uma instalação do jogo, uma pasta de vídeo em espera. Um **contêiner** entrega exatamente isso, várias vezes, na mesma máquina:

| O que cada transmissão precisa | Como o contêiner entrega |
|---|---|
| Uma tela só dela (1920x1080) | Um `Xvfb` (tela virtual) por contêiner |
| Um som só dela | Um PulseAudio com um dispositivo falso por contêiner |
| Uma conta Steam e o jogo | Um **volume** por contêiner (`/home/stream`), onde ficam o login e o jogo |
| Configuração própria | Um arquivo `.env` por contêiner, hoje com cinco linhas: o endereço do site e a chave de transmissão do servidor de jogo, mais o fuso, a senha da tela remota e o tipo de destino. O resto mora no site (decisão 9) |
| A placa de vídeo | Compartilhada entre os contêineres (`runtime: nvidia`) |

A imagem é a mesma para todos, é construída pela pipeline e **não tem o jogo nem conta**: a Steam se baixa e baixa o jogo no volume, com a conta em que uma pessoa entra **uma vez**.

O preço dessa escolha é que nem a Steam nem o jogo foram feitos para rodar assim. A lista de problemas encontrados é longa (a Steam exige *user namespaces*, a tela fica preta com VirtualGL, o jogo precisa de bibliotecas de 32 bits de 2012...) e cada um virou uma parte de [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md) e de [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md). O preço mais sério é o **isolamento afrouxado** do contêiner, discutido em [Pontos de atenção](../06-pontos-de-atencao.md#1-o-isolamento-do-contêiner-foi-afrouxado).

> 💡 **Analogia.** Cada contêiner é uma cabine de transmissão num estádio: cada cabine tem o seu monitor, o seu fone e o seu narrador, mas todas usam a mesma rede elétrica (a placa de vídeo) e o mesmo prédio (a máquina). **Onde a analogia deixa de valer:** as cabines de um estádio têm paredes de verdade. As deste projeto tiveram três travas de segurança removidas para a Steam funcionar.

### 5. O atraso como fila de segmentos em disco

O vídeo não é gravado como um arquivo só. O `ffmpeg` da captura corta a gravação em **segmentos** de 2 s, cada um um arquivo `.ts` numa pasta. O programa olha a pasta, anota quando cada arquivo ficou pronto e só entrega o arquivo ao `ffmpeg` do envio quando a idade dele passa do atraso. Depois de enviado, o arquivo é apagado.

O que essa forma entrega:

| Propriedade | Como |
|---|---|
| **Atraso exato e configurável** | É um número comparado com um relógio. Desde 2026-12-24 ele se define **no site**, por servidor (de 60 a 900 s, na aba **Transmissão** do servidor de jogo; vazio vale 60), e chega ao programa dentro do plano de transmissão (decisão 9). O programa **não aceita menos de 1 minuto** nem mais de 15, venha o que vier |
| **Sem recodificar** | O envio usa `-c copy`: o vídeo já comprimido só é reempacotado. O atraso não custa CPU nem placa de vídeo |
| **Visível** | A fila é uma pasta. Dá para listar os arquivos e ver o atraso acumulado |
| **Testável** | A regra é a classe [`SegmentQueue`](../../src/L4D2MatchStream/Publishing/SegmentQueue.cs), lógica pura, com 6 testes unitários e relógio falso |
| **Tolerante a queda do envio** | O arquivo só é apagado depois de escrito; se o envio cai, o mesmo segmento é tentado de novo |
| **Fim limpo** | Quando a partida acaba, a captura para, mas a live continua até o último segmento sair |

Quanto disco isso ocupa? Depende da taxa de bits do vídeo, que desde 2026-12-24 se escolhe no site. Com vídeo a 6000 kbit/s e áudio a 160 kbit/s (720p a 60), um minuto de fila são cerca de 60 × 6160 kbit ≈ **46 MB**. Com o padrão do site (1080p a 60, 12000 kbit/s), cerca de **91 MB**.

A explicação completa, linha a linha, está em [Atraso e publicação](../03-codigo/05-atraso-e-publicacao.md).

### 6. Abrir o jogo direto, sem pedir à Steam

O caminho "normal" seria pedir ao cliente da Steam para abrir o jogo. Dentro do contêiner isso deu três problemas seguidos: o jogo abortava ao abrir, depois ficava esperando um clique numa janela "Processing Vulkan shaders" a cada abertura, e desenhava **por software** (processador a cerca de 270%, placa de vídeo a 0%).

A solução foi o script [`stream-game`](../../deploy/docker/game.sh): ele entra na pasta do jogo e roda o executável direto, dentro do conjunto de bibliotecas antigas que o jogo espera (o **Steam Linux Runtime 1.0**) e por baixo do **VirtualGL**, que leva o desenho para a placa. A Steam só precisa estar aberta e logada. Medido depois da mudança: placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo, jogo a 60 quadros por segundo.

> ⚠️ **Atenção.** A primeira live de verdade, em 2026-12-25, mostrou outra coisa: o jogo desenhava cerca de 17 imagens **novas** por segundo, e a imagem ia ao ar aos trancos. A causa não era a placa nem o VirtualGL, e sim a fila de desenho em várias threads do jogo (`mat_queue_mode`). A correção (o argumento `+mat_queue_mode 0` na abertura do jogo) foi publicada no mesmo dia e medida no contêiner da máquina: 552 imagens distintas de 600 em 10 s (55 por segundo). Veja [Estado atual](#estado-atual).

### 7. Saber da partida pelo site

O programa não fala com o servidor de jogo para saber se há partida. Ele pergunta ao **site** (o L4D2 PlayStats Hub), que já recebe de cada servidor a lista de quem está jogando: `GET /api/v1/servers/{publicId}`.

Uma partida "existe" quando a transmissão do servidor está **ligada no site**, o servidor está online, **já carregou um modo de partida** (o campo `configuration` do estado ao vivo, por exemplo "ZoneMod ...") e a soma de jogadores humanos nos dois times chega a um mínimo **por um tempo**; e só "acaba" depois de ficar abaixo do mínimo **por outro tempo**. A condição do modo de partida entrou no código em 2026-12-25 ([por quê](#estado-atual)). Os três números também vêm do site, no **plano de transmissão** (decisão 9). O programa os recebe neste formato ([`BroadcastPlan.cs`](../../src/L4D2MatchStream/Hub/Models/BroadcastPlan.cs), só os campos da detecção):

```csharp
public class BroadcastPlan
{
    public required bool Enabled { get; init; }

    public required int MinimumPlayers { get; init; }

    public required int StartAfterSeconds { get; init; }

    public required int StopAfterSeconds { get; init; }
}
```

| Campo do plano | No site (aba **Transmissão** do servidor de jogo) | Vazio vale | O que é |
|---|---|---|---|
| `Enabled` | Transmitir as partidas deste servidor | Desligado | Desligado, nenhuma partida desse servidor é transmitida |
| `MinimumPlayers` | Jogadores necessários para transmitir | 4 | Humanos, somando sobreviventes e infectados. Bots e espectadores não contam. Um servidor sem modo de partida carregado não conta, tenha quantos jogadores tiver (desde 2026-12-25) |
| `StartAfterSeconds` | Segundos antes de a transmissão começar | 30 | É preciso ficar com o mínimo por esse tempo antes de a transmissão começar |
| `StopAfterSeconds` | Segundos antes de a transmissão terminar | 300 | É preciso ficar abaixo do mínimo por esse tempo (5 minutos) antes de ela terminar |

Até 2026-12-24 esses números eram configurações do programa (`Stream:Match:*`), com os mesmos padrões, menos um: os jogadores eram **6**. O dono do projeto baixou para **4** no mesmo dia: com quatro jogadores nos times a transmissão já começa, e quem está esperando vê no YouTube que tem gente entrando. O preço é ter mais vídeos, e mais curtos, no canal. Em 2026-12-27 ele pôs **6** nos dois servidores de produção, no campo do site; o padrão continua 4. A revisão dos padrões, um por um, está em [Primeira configuração](../04-operacao/02-primeira-configuracao.md#revisão-dos-parâmetros-2026-12-24).

Essa diferença entre o tempo de ligar e o de desligar chama-se **histerese**. Ela evita que a live abra e feche a cada troca de mapa, a cada jogador que cai e volta, ou a cada falha passageira do site. Veja [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md).

### 8. A conta "como se não existisse"

Um espectador comum mexe com o servidor: entra na fila de quem quer jogar, conta como "alguém esperando vaga", pode ser puxado para um time, pode ser expulso por um admin ou por uma verificação automática. A conta de transmissão não pode sofrer nada disso, e também não pode atrapalhar os jogadores.

A saída foi um plugin pequeno, o `l4d2_broadcast_accounts`, que responde a uma única pergunta para os outros plugins: **"este cliente é a conta de transmissão?"**. Cada plugin que conta, move ou expulsa jogadores passou a fazer essa pergunta e a pular a conta. Sem o plugin instalado, tudo funciona como antes. Desde a versão 1.2.0 (2026-12-24) ele também age sobre a conta: se alguma coisa a põe num time, ela volta para os espectadores; e, se ela ficar sozinha no servidor por tempo demais, ele a desconecta, para o servidor esvaziar ([Plugin da conta de transmissão e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md)). Veja [Plugins que ignoram a conta](../03-codigo/11-plugins-que-ignoram-a-conta.md).

### 9. As configurações e as chaves moram no site

Até 2026-12-24, tudo o que dizia **como** um servidor é transmitido ficava no `.env` do contêiner, na máquina: quantos jogadores, quanto tempo esperar, o atraso, o título, a privacidade e os três valores que dão acesso ao canal do YouTube (*client ID*, *client secret* e *refresh token*). Mudar o título pedia entrar na máquina por SSH, editar um arquivo e recriar o contêiner.

Nessa data a decisão foi invertida: **o site é o dono dessas configurações**.

| O quê | Onde fica agora | Quem mexe |
|---|---|---|
| Ligar e desligar a transmissão, título, quem pode assistir, jogadores, segundos para começar e para terminar, atraso, conta de transmissão | Aba **Transmissão** do servidor de jogo, na administração do site | Um administrador, pelo navegador |
| A **qualidade do vídeo**: 720p ou 1080p, 30 ou 60 quadros por segundo, e a taxa de bits (ou automática) | A mesma aba, salvos pelo mesmo botão. Os padrões são 1080p, 60 e taxa automática (12000 kbit/s) | Um administrador, pelo navegador |
| O que depende da máquina: os argumentos do codificador, o tamanho da tela virtual e os gráficos do jogo | Na imagem (`appsettings.json` e variáveis do `Dockerfile`) | Quem mantém o projeto |
| *Client ID*, *client secret* e *refresh token* do canal | **Administração > Configurações > Transmissões**, no site. O *client secret* e o *refresh token* são salvos criptografados | Um administrador, uma vez |
| A **chave de transmissão** do servidor de jogo | Gerada na aba **Chave de transmissão** do servidor, mostrada uma única vez. Vai no `.env`, em `Stream__Hub__Key` | Um administrador gera; quem cuida da máquina cola |
| O que sobrou no `.env` | `TZ`, `VNC_PASSWORD`, `Stream__Hub__Url` (que tem de ser `https`), `Stream__Hub__Key`, `Stream__Broadcast__Kind` | Quem cuida da máquina |

O programa conversa com o site em dois pedidos novos, os dois com a chave de transmissão:

```mermaid
sequenceDiagram
    participant P as Programa (na máquina)
    participant S as Site
    participant G as Google
    participant Y as YouTube
    P->>S: GET api/broadcast/settings (chave de transmissão)
    S-->>P: o plano de transmissão (ligada?, título, jogadores, tempos, atraso...)
    Note over P: repete a cada minuto
    P->>S: POST api/broadcast/youtube-token (chave de transmissão)
    S->>G: troca o refresh token (com o client secret)
    G-->>S: token de acesso, cerca de 1 hora
    S-->>P: só o token de acesso
    P->>Y: cria, renomeia ou encerra a transmissão (token de acesso)
```

Na noite de 2026-12-25 a chave ganhou um terceiro uso: o programa **diz ao site qual vídeo do YouTube está no ar** (`PUT api/broadcast/on-air`, repetido enquanto a transmissão durar) e, no fim, que ela acabou (`DELETE api/broadcast/on-air`). Com isso o site mostra o vídeo na página ao vivo do servidor ([Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md#broadcastannouncer-dizer-ao-site-qual-vídeo-está-no-ar)). Foi publicado e visto em produção na mesma noite ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)).

**Por quê.** Dois motivos, nesta ordem:

1. **O dono prefere a tela do site e o banco de dados a arquivos `.env`.** Tudo o mais na comunidade já se configura pelo site. Agora o título ou o atraso de um servidor mudam num formulário, e o programa lê a mudança em até um minuto, sem reiniciar nada.
2. **O *refresh token* fica num lugar só.** Ele equivale à senha do canal para tudo o que a API permite. Antes, morava em cada `.env`, numa máquina que roda a Steam e um jogo de terceiros. Agora fica criptografado no site, e a máquina guarda só uma chave que serve para duas coisas: ler o plano e pedir um token que vence em cerca de uma hora. (Desde a noite de 2026-12-25, para uma terceira: dizer ao site qual vídeo está no ar.)

> 💡 **Analogia.** O *refresh token* é a chave-mestra do prédio. Antes, cada porteiro tinha uma cópia. Agora ela fica no cofre da administração, e o porteiro recebe um crachá de visitante que vence em uma hora. A analogia deixa de valer num ponto importante: o porteiro pode pedir **outro** crachá quando quiser. Quem tem a chave de transmissão consegue tokens enquanto a chave valer.

**O preço, dito sem enfeite:**

| Custo | O que significa |
|---|---|
| A chave de transmissão virou o segredo da máquina | Quem a tiver pode pedir ao site um token de acesso ao canal. Ela vale menos que o *refresh token* (não serve fora do site, e se troca num clique na aba **Chave de transmissão**), mas não é inofensiva |
| O site passou a ser necessário também para o YouTube | Antes, com o site fora do ar, o programa ainda conseguia falar com o YouTube. Agora, sem o site, não há token: não dá para criar, renomear nem encerrar uma transmissão |
| Uma transmissão no ar não muda de atraso, de título-molde, de privacidade nem de vídeo | Ela fica com o que valia quando começou. A mudança vale para a próxima |

> ⚠️ **Estado em 2026-12-24.** No fim do dia a mudança foi **publicada**: o site foi para produção com a versão v0.10.92 (na noite desse dia estava na v0.10.95; em 2026-12-25 está na v0.10.96, que trouxe os endereços `/youtube` e `/yt`, que levam ao canal salvo nas configurações) e este repositório chegou à `main`, com a imagem levada à máquina pelo pipeline de deploy que ele tinha na época ([como era](../04-operacao/06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório)). Antes de publicar, foi testada com testes unitários dos dois lados, com as três telas conferidas no navegador num site local, com o programa de verdade, no Windows, lendo o plano de um site local com uma chave gerada, e com uma rodada no contêiner da máquina (imagem construída do código de trabalho, jogo de verdade, um site substituto e RTMP local), em que desligar a transmissão no plano a encerrou e ligar começou outra. A qualidade do vídeo no site veio depois, no mesmo dia, e também foi publicada (site v0.10.93; [Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)). **Na noite de 2026-12-24** o dono do projeto digitou os três valores do YouTube no site de produção e a chave de transmissão na máquina; o pedido de token ao site respondeu `200`, e o arquivo antigo da máquina com os três valores foi apagado. Entre 20:16 e 20:49 o programa leu o plano do site de produção, detectou uma partida de verdade, abriu o jogo e entrou no servidor; o YouTube recusou a criação da transmissão (`403 livePermissionBlocked`: as lives do canal só foram liberadas às 22:00), e **nenhuma transmissão foi criada** ([O que a produção mostrou](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-24)). A primeira transmissão de verdade aconteceu na manhã de **2026-12-25** e funcionou do começo ao fim, com as configurações e as chaves vindas do site ([Estado atual](#estado-atual)). Os passos até ela, em ordem e com quem fez cada um, estão em [O que falta para a primeira transmissão](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão).

O código está em [Hub e detecção de partida](../03-codigo/02-hub-e-deteccao-de-partida.md) e [Transmissões: YouTube e RTMP](../03-codigo/06-transmissoes-youtube-e-rtmp.md); o passo a passo nas telas, em [Primeira configuração](../04-operacao/02-primeira-configuracao.md) e [Canal do YouTube](../04-operacao/03-canal-do-youtube.md).

## O que o projeto faz

- Acompanha **um servidor de jogo por contêiner** e decide sozinho quando há partida.
- Abre o jogo com a conta de transmissão, entra no servidor e confere que entrou **e que o mapa já carregou**, para a live nunca começar numa tela de carregamento.
- Mantém a conta nos espectadores e **escolhe o jogador mostrado** (câmera automática): enquanto nada acontece, troca a cada 15 a 30 s, com chance de terceira pessoa e de mostrar um infectado. Desde a versão 1.4.0 do plugin (2026-12-25), em terceira pessoa a câmera fica atrás do jogador e gira com ele, e o painel do ready-up é escondido da conta. Desde a 1.5.0 (do mesmo dia), o plugin leva a câmera para a ação (um infectado que ataca, um sobrevivente agarrado ou caído, o Tank). As duas chegaram aos servidores de jogo na tarde de 2026-12-25, e o servidor de produção carregou a 1.5.0 (visto em `sm plugins list`). A 1.5.1, do mesmo dia, corrige três pontos achados numa revisão de código, e essas correções só foram testadas num servidor local. A 1.5.2, da noite desse dia, só registra a conta como caster 10 s depois de o jogo dela estar ativo; foi vista em produção em duas partidas novas seguidas. A 1.6.0, de 2026-12-27, mostra um infectado sempre em terceira pessoa (a chance de terceira pessoa passou a valer só para os sobreviventes); foi testada num servidor local com bots, sem a imagem.
- Captura tela e som, codifica na placa de vídeo e corta em segmentos, com o tamanho, os quadros por segundo e a taxa de bits escolhidos no site (1080p a 60 no padrão).
- Segura cada segmento pelo atraso e o envia por RTMP (*Real-Time Messaging Protocol*, o protocolo de envio de vídeo ao vivo).
- Cria a live no YouTube quando a partida começa e a encerra quando o último segmento sai.
- Mantém o **título** e a **descrição** da live em dia com o jogo: o título mostra a campanha, o placar e o servidor (`Dark Carnival 812 x 640 | Competitive 1`), e a descrição lista cada jogo da transmissão com o placar, quem jogou em cada time, o MVP e o endereço das estatísticas no site. O placar muda quando um mapa termina e chega ao título tão atrasado quanto o vídeo. Veja [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md).
- Recupera-se sozinho de alguns tropeços: o jogo fecha, o jogo cai do servidor, a captura trava, o envio cai. Veja as seções ["E se...?"](03-jornada-de-uma-transmissao.md#e-se).
- Protege a conta de `sm_kick`, `sm_ban`, votações de expulsão do SourceMod e do `sm_kickspecs`, por uma imunidade de admin.
- Publica uma imagem nova a cada mudança na `main` (o workflow `Build and publish`). Levar essa imagem à máquina não é mais trabalho deste repositório: veja o último item da lista seguinte.

## O que o projeto não faz

- **Não usa SourceTV.** É um cliente real.
- **Não sabe o que é "partida competitiva".** Ele conta jogadores humanos nos times de um servidor online. Desde 2026-12-25 exige que o servidor tenha **algum** modo de partida carregado (o campo `configuration` do estado ao vivo não pode estar vazio), mas não confere qual é nem se é um jogo de campeonato. Quatro humanos (o padrão do site; eram seis até 2026-12-24) brincando no servidor configurado, com um modo de partida carregado, disparam uma live. Um servidor que nunca carrega um modo de partida nunca é transmitido.
- **Não escolhe "o melhor lance" olhando a imagem.** Desde a versão 1.5.0 do plugin, a câmera automática vai para a ação (um infectado que ataca, um sobrevivente agarrado ou caído, o Tank) e reveza entre os jogadores quando nada acontece. Ela soma pontos pelos avisos do servidor de jogo: não vê a imagem, não sabe onde cada jogador está e só escolhe de quem é a câmera, nunca um enquadramento.
- **Não deixa ninguém escolher a câmera.** Os jogadores do servidor de jogo não conduzem a câmera da transmissão: o comando de chat `!cam`, que fazia isso, foi removido do plugin na versão 1.3.0 (2026-12-24). Quem **assiste** poder escolher, pelo site, a câmera de um jogador é uma ideia; não foi construída e não está sendo feita por enquanto. Veja [Plugin da câmera](../03-codigo/09-plugin-stream-camera.md).
- **Não mostra o placar ao vivo.** O placar do título vem das estatísticas do site: muda quando um mapa termina, não durante a rodada.
- **Não narra e não monta uma tela própria.** O que vai ao ar é o que o espectador vê no jogo.
- **Não guarda a gravação.** Cada segmento é apagado da máquina depois de enviado.
- **Não transmite dois servidores com um contêiner**, nem com uma conta.
- **Não faz o login na Steam nem instala o jogo.** Uma pessoa faz isso uma vez por contêiner, pela tela remota, digitando a senha e o código do Steam Guard.
- **Não liga, não desliga nem suspende a máquina.** Desde 2026-12-26 a máquina do projeto dorme sozinha quando nada está em uso e acorda pelo relógio, e desde 2026-12-27 desliga a partir da 00:00, por uma automação dela, fora deste repositório ([Preparar a máquina](../04-operacao/01-preparar-a-maquina.md#dormir-e-acordar-sozinha)).
- **Não torna a conta invulnerável.** Um admin root e o console do servidor ainda conseguem expulsá-la, por desenho do SourceMod. Veja [Pontos de atenção](../06-pontos-de-atencao.md#4-o-que-ainda-tira-a-conta-do-servidor).
- **Não avisa ninguém quando falha.** Há logs; não há alerta.
- **Não atualiza nenhuma máquina.** Desde 2026-12-25 este repositório não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina: o workflow `Deploy to the homelab`, o `deploy/update.sh` e o `deploy/github-runner.service` foram apagados. O repositório é público, e um runner do GitHub Actions de um repositório público, instalado na máquina, pode ser levado a rodar o código de um pull request de outra pessoa. Quem busca a imagem é a própria máquina: a cada meia hora (por um job agendado de um repositório privado do dono do projeto até 2026-12-31; desde então, por um temporizador dela, com um Compose que também é dela), ela a baixa e recria cada servidor que **não está no ar**; o que está no ar fica para uma rodada seguinte. Essa automação rodou de ponta a ponta em 2026-12-25 e trouxe a imagem da revisão `651a247`. Veja [Deploy por pipeline](../04-operacao/06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem).

## Estado atual

O projeto é **experimental**. O que se sabe em 2026-12-25:

**A primeira live de verdade aconteceu na manhã de 2026-12-25**, em produção, com um jogador real (no site, "Jogadores necessários para transmitir" ficou em 1 só para essa live e depois voltou a vazio, que vale 4). Funcionou do começo ao fim: cerca de 30 s depois de o jogador entrar, o programa abriu o jogo; cerca de 1 min depois, a transmissão foi criada no YouTube; cerca de 1 min depois disso (o atraso), o vídeo começou a sair. O título ganhou o nome da campanha, uma troca de mapa não derrubou a live, a câmera acompanhou o jogador para o lado dos infectados na segunda metade e o Tank ganhou o foco em terceira pessoa. No fim, a transmissão foi encerrada sozinha, e a gravação (56 min) ficou no canal. O relato completo está em [O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-a-produção-mostrou-em-2026-12-25).

A mesma live mostrou defeitos. As correções são de 2026-12-25: as do programa com teste unitário, as do plugin com teste em servidor local. **Foram publicadas no mesmo dia:** o pull request #8 entrou na `main`, a imagem foi construída e chegou à máquina (revisão `61830e7`). O plugin da câmera `1.4.0` chegou aos servidores de jogo na tarde de 2026-12-25, e depois a `1.5.0` (pull request #9); o servidor de produção carregou a `1.5.0` (visto em `sm plugins list`).

**Num teste em produção, das 13:19 às 13:31, com um jogador de verdade:** com o servidor ainda no jogo comum (sem modo de partida), o programa **não** abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s; a imagem ficou entre 53 e 60 imagens por segundo; a câmera foi vista em primeira e em terceira pessoa; o painel do ready-up ficou escondido; a transmissão encerrou sozinha. Depois do teste, "Jogadores necessários para transmitir" voltou a vazio no site. **Foi um jogador e alguns minutos, não uma partida inteira:** o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver numa partida de verdade. O relato está em [O teste de produção com as correções](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331). A lista central é [Pontos de atenção](../06-pontos-de-atencao.md).

**Num segundo teste em produção, das 15:22 às 15:36,** com um jogador e a imagem da revisão `651a247`, que a própria máquina buscou: mais de 100 s no jogo comum sem o programa abrir nada; com o ZoneMod carregado, a partida foi detectada às 15:23:24 e a transmissão criada às 15:24:01; a tela do jogo deu 53,0 e 55,5 imagens novas por segundo no ready-up e 49,5 com a rodada em andamento; a HUD de casting estava na imagem; o painel do ready-up ficou escondido; a câmera em terceira pessoa ficou atrás do jogador e, quando o jogador ficou atirando, foi para ele em primeira pessoa; a página do YouTube mostrou a live tocando em 1920x1080, com o título certo; a transmissão encerrou sozinha. Continua sendo um jogador e alguns minutos. O relato está em [O segundo teste de produção da tarde](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536).

**No fim da tarde, duas revisões de código** (uma do plugin da câmera 1.5.0, outra das mudanças do dia no programa e no site) acharam defeitos, corrigidos no mesmo dia: o plugin da câmera `1.5.1`, testado num servidor local; no programa, um jogo que saiu do servidor só é mandado entrar de novo enquanto o servidor tem um modo de partida, com teste unitário (com ele, os testes foram a 143); e, no site, o nome do modo de partida depois de o site reiniciar e os endereços `/youtube` e `/yt` com um endereço de canal com acento, com teste unitário. **Nenhuma dessas correções foi vista em produção:** o segundo teste rodou com o plugin 1.5.0 e com a imagem anterior à correção do programa. O que as revisões deixaram aberto de propósito são os itens 36 a 39 dos [Pontos de atenção](../06-pontos-de-atencao.md). O registro está em [As revisões de código da tarde](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções).

**No fim do dia** vieram duas coisas, publicadas à noite (pull request #11). A regra de entrar de novo foi ajustada: um site que não responde não diz nada sobre o servidor, e o jogo entra de novo como sempre entrou (mais um teste unitário). E o programa ganhou um **instalador de addons e de fontes**: duas listas nas configurações, e ele baixa da Workshop da Steam a HUD de casting, as texturas em definição maior e os céus novos, e a fonte da HUD, sem ninguém copiar arquivo para o volume ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)). Os testes unitários passaram a 167. O programa novo rodou uma vez dentro do contêiner de verdade, ao lado do publicado. Com os addons que ele deixou na pasta, **um terceiro teste em produção, das 17:00 a cerca de 17:10,** com um jogador, em ZoneMod: a conta entrou como caster e não foi recusada nem expulsa; a HUD, as texturas e o céu novo estavam na imagem; 53 a 57 imagens novas por segundo; cerca de 120 MiB a mais de memória de vídeo. **Não testado nesse teste:** o instalador dentro da imagem publicada (visto à noite, abaixo), uma partida inteira com 8 jogadores e os addons, e outros modos de partida ([o registro](../05-testes/01-o-que-foi-testado.md#os-addons-e-as-fontes-instalados-pelo-programa-2026-12-25)).

**À noite** o programa passou a **contar ao site qual vídeo está no ar**. A cada 20 segundos ele pergunta ao YouTube se a transmissão já está tocando (o vídeo só chega lá um atraso depois da criação) e, da primeira resposta "sim" em diante, diz ao site o identificador do vídeo, de novo a cada anúncio, até a fila esvaziar; no fim, diz que a transmissão acabou. Do lado do site, a página ao vivo do servidor ganhou um painel com o vídeo. Os testes unitários passaram a 186 ([o registro](../05-testes/01-o-que-foi-testado.md#o-vídeo-da-transmissão-na-página-do-servidor-2026-12-25-noite)).

**Ainda nessa noite, tudo foi publicado e visto em produção.** O pull request #11 levou à `main` o instalador, o ajuste da regra de entrar de novo e o aviso do vídeo no ar; a imagem foi publicada, e o lado do site foi para produção. Com uma partida de verdade, transmissões públicas de verdade e o site de verdade, a cadeia inteira funcionou: o YouTube respondeu `live`, o programa avisou o site, a página ao vivo do servidor mostrou o painel do vídeo e, no fim, o vídeo saiu da página sozinho. Os addons instalados pela imagem publicada (a HUD, as texturas HD e o céu) foram carregados pelo jogo.

O que não saiu de primeira foi o vídeo **tocar dentro da página**. A primeira transmissão nasceu com a incorporação desligada: o player do YouTube respondeu erro 150, e o site mostrou a imagem da transmissão e o caminho para o YouTube. Vieram três correções na mesma noite (pull requests #12, #13 e #14). Pedir a incorporação na criação fez o YouTube recusar a transmissão inteira (`400 invalidEmbedSetting`). Pedir no vídeo, logo depois de criar, foi respondido com 200 e ignorado. Pedir quando a transmissão entra no ar funcionou: a transmissão seguinte tocou dentro do site sem ninguém mexer no YouTube Studio. Entre as falhas e o acerto, os recursos avançados do canal também passaram de aptos a ativados, e ninguém registrou quando: o teste não diz qual das duas mudanças decidiu, nem se as duas são necessárias.

Na mesma noite o jogo passou a abrir com `+crosshair 1` (a mira não aparecia na visão em primeira pessoa da transmissão), e os testes unitários passaram a 191. Uma revisão do pedido de incorporação veio em seguida (pull request #15, na `main` na mesma noite): o pedido é repetido a cada anúncio, no máximo cinco vezes, até o YouTube aceitar; a resposta dele é lida, porque ele responde 200 também a um pedido que não atende; e a licença e as estatísticas públicas do vídeo voltam como foram lidas. Com ela os testes unitários passaram a 196; o teste de produção desta noite é anterior a ela. **Um defeito ficou aberto nesse teste, e foi fechado mais tarde na mesma noite:** a primeira transmissão depois de o contêiner ser recriado saiu com o mundo todo preto por cerca de 12 minutos, até um `retry` no console do jogo ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25) · [pontos de atenção 44 a 48](../06-pontos-de-atencao.md#44-o-vídeo-na-página-do-servidor-depende-de-um-recurso-avançado-do-canal)).

**A transmissão preta de uma partida nova foi explicada e corrigida, no fim da noite de 2026-12-25.** O defeito não era do contêiner recriado: aparecia numa **partida nova**, com o jogo aberto do zero. O sistema de casters manda a conta entrar de novo no servidor; nessa reentrada o jogo já aparece como ativo cerca de 15 s antes de desenhar a partida, e os dois comandos de modo de vídeo da abertura, enviados nesses segundos, deixavam a imagem preta pela transmissão inteira. Três correções no programa não seguraram sozinhas (pull requests #16 a #18; a terceira é a regra de hoje, que espera a posição da câmera mudar). A correção de raiz está no plugin da câmera `1.5.2` (pull request #19), que só registra a conta como caster 10 s depois de o jogo dela estar ativo. Visto em produção em **duas** partidas novas seguidas, com um jogador. Na mesma noite foi corrigido o contêiner que, parado e iniciado de novo, reiniciava sem parar (pull request #17). Os testes unitários eram 204 nessa noite (são 359 em 2027-01-01). **Não testado:** uma partida inteira com 8 jogadores, uma troca de mapa durante uma transmissão com a regra nova e uma partida sem ninguém para assistir. Desligar e ligar a máquina com o script corrigido foi feito às 23:29 dessa noite, e duas transmissões ao mesmo tempo foram vistas em 2026-12-26, com um jogador em cada servidor ([Runbook, Caso 20](../04-operacao/04-runbook.md#caso-20-a-transmissão-de-uma-partida-nova-saía-preta) · [a investigação](../05-testes/01-o-que-foi-testado.md#a-investigação-da-transmissão-preta-noite-de-2026-12-25)).

| O que a live mostrou | A causa | A correção, e até onde ela foi vista |
|---|---|---|
| A imagem aos trancos | O jogo desenhava cerca de 17 imagens novas por segundo, com a captura a 60. A causa é a fila de desenho em várias threads do jogo (`mat_queue_mode -1`, a escolha do próprio jogo) por baixo do VirtualGL, no contêiner. Com `mat_queue_mode 0`, posto à mão no console do jogo, foi para 53 a 59 e ficou | `+mat_queue_mode 0` entrou nos argumentos de abertura do jogo (`Stream:Game:Arguments`), ao lado do argumento do granulado. A primeira tentativa, um par em `GAME_VIDEO_SETTINGS`, saiu antes de qualquer publicação: um teste mostrou que o jogo ignora o valor escrito no `video.txt`. Antes de publicar, o argumento tinha sido conferido numa cópia do jogo no Windows. Depois, no contêiner da máquina, com um jogo aberto à mão num mapa local e os argumentos de produção, o console respondeu `"mat_queue_mode" = "0" ( def. "-1" )`, e uma captura da tela sem compressão, com a visão girando, deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C ([a medição](../05-testes/01-o-que-foi-testado.md#a-imagem-que-engasgava-quantos-quadros-novos-por-segundo)). No teste de produção, a imagem ficou entre 53 e 60 imagens por segundo |
| A conta de transmissão apareceu como sobrevivente, com o placar aberto, por cerca de um minuto e meio no começo | O programa entrou quando o servidor ainda era o jogo puro, sem modo de partida: o plugin da câmera ainda não estava carregado, e o jogo deu um sobrevivente à conta | O detector só conta uma partida quando o estado ao vivo do servidor traz o modo de partida (`configuration`). Teste unitário novo. No teste de produção, com o servidor ainda no jogo comum, o programa não abriu o jogo; com o ZoneMod carregado, a transmissão abriu em cerca de 50 s |
| Em terceira pessoa, a câmera olhava para o chão e não acompanhava o jogador | Em terceira pessoa o jogo desenha a câmera para onde o próprio espectador olha, e ninguém mexe o mouse da conta de transmissão | Plugin 1.4.0: a câmera fica atrás do jogador, gira com ele e olha 10° para baixo (`stream_camera_third_person_pitch`). Testado em servidor local. No teste de produção, a câmera foi vista em primeira e em terceira pessoa; o enquadramento do Tank continua por ver |
| O painel do ready-up do modo de partida cobria a esquerda da imagem | O painel do modo de partida aparece também na tela da conta de transmissão, enquanto os jogadores se preparam | Plugin 1.4.0: o painel é escondido da conta (`stream_camera_hide_ready_panel`). Testado em servidor local. No teste de produção, o painel ficou escondido |
| Partes do mapa faltando em terceira pessoa | **Hipótese, não provada:** o ângulo solto da câmera antiga via áreas que o jogador assistido não vê | Sem correção própria. Com a câmera nova não se repetiu num teste local (50 pares de capturas de tela, sem diferença em nenhum). O teste de produção, de um jogador e alguns minutos, não decide a hipótese: continua por ver numa partida de verdade ([ponto de atenção 34](../06-pontos-de-atencao.md#34-partes-do-mapa-faltando-em-terceira-pessoa)) |

Também foi corrigido no código, em 2026-12-25, o defeito visto na noite de 2026-12-24: o jogo era reaberto enquanto o YouTube recusava a transmissão. Agora um jogo que já entrou no servidor renova o prazo de entrada. Tem teste unitário novo e foi publicado com as outras correções (pull request #8). O teste de produção das 13:19 não passou por esse caso (o YouTube aceitou a transmissão): essa correção foi vista só no teste unitário.

| Parte | Situação |
|---|---|
| Detecção de partida, estados da sessão, fila do atraso, requisições ao YouTube, leitura do site (incluído o plano de transmissão), estado do jogo, título e descrição, vídeo do plano, addons e fontes, aviso do vídeo no ar, HUD da transmissão | **359 testes unitários**, medidos em 2027-01-01 (350 em 2026-12-31, no código desta revisão; 296 na `main` desse dia; 204 com o código da `main` no fim da noite de 2026-12-25; 196 antes dos 8 da regra que espera o jogo desenhar a partida, dos pull requests #16 a #18; 191 antes da revisão do pedido de incorporação, do pull request #15; 186 antes das correções da incorporação, dessa noite; 167 antes do aviso do vídeo no ar; 143 antes do instalador de addons e de fontes e do ajuste da regra de reentrada; eram 42 em 2026-12-23, 90 antes de as configurações irem para o site, 115 antes de a qualidade do vídeo ir para o site, 128 antes da revisão de organização, 139 antes da segunda revisão, 140 antes das correções de 2026-12-25 e 142 antes da revisão de código da tarde desse dia; as duas revisões estão publicadas desde a noite de 2026-12-24, pelo pull request #6; as correções de 2026-12-25, desde esse mesmo dia, pelo pull request #8; o resto, desde a noite de 2026-12-25, pelos pull requests #11 a #15) |
| Configurações da transmissão lidas do site com a chave de transmissão | Testado em 2026-12-24 no Windows, com o programa de verdade e um site local: o plano foi lido com uma chave gerada e relido a cada intervalo, e o estado ao vivo foi pedido com o identificador que veio no plano. No mesmo dia, no contêiner da máquina, o plano foi lido de um site substituto: a partida virou transmissão (RTMP local), e desligar a transmissão no plano a encerrou. **Em produção**, na noite de 2026-12-24: com a chave de transmissão de verdade, o programa leu o plano do site, detectou uma partida de 4 jogadores, abriu o jogo e entrou no servidor. Em 2026-12-25, com esse plano, uma partida foi ao ar do começo ao fim |
| Acesso ao YouTube pedido ao site (`POST api/broadcast/youtube-token`) | Testes unitários dos dois lados. Com as chaves de verdade no site de produção, o pedido respondeu `200` na noite de 2026-12-24. Em 2026-12-25, com esse acesso, o programa criou, pôs no ar, renomeou e encerrou uma transmissão de verdade |
| O vídeo no ar dito ao site (`PUT` e `DELETE api/broadcast/on-air`), para aparecer na página ao vivo do servidor | Publicado na noite de 2026-12-25 (pull request #11; o lado do site, na mesma noite). Testes unitários dos dois lados. **Visto em produção** nessa noite, com transmissões públicas de verdade: o painel do vídeo apareceu na página ao vivo do servidor e saiu sozinho no fim. O vídeo só tocou dentro da página, sem ninguém mexer no YouTube Studio, com o pedido de incorporação feito quando a transmissão entra no ar (pull request #14). Duas transmissões ao mesmo tempo foram ao ar em 2026-12-26; o registro desse teste não fala do vídeo na página de cada servidor. **Não testado:** uma transmissão privada ou não listada com o pedido de incorporação ([o registro](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-da-noite-2026-12-25)) |
| Imagem do contêiner: tela, som, captura, atraso | Testada com um substituto no lugar do jogo ([`tests/container`](../../tests/container)) |
| Cliente da Steam dentro do contêiner | Testado na máquina real: instala, faz login, guarda o login no volume, baixa o jogo |
| Jogo dentro do contêiner, desenhando pela placa de vídeo | Testado: 60 quadros por segundo, placa entre 13% e 34%. **Em 2026-12-25, na primeira live, não foi isso que se viu:** o jogo desenhava cerca de 17 imagens novas por segundo (placa a 13%). Com `mat_queue_mode 0` posto à mão no console, foi para 53 a 59 (placa de cerca de 18% para 34%, 60 a 61 °C). A correção está nos argumentos de abertura do jogo (`+mat_queue_mode 0`) e foi publicada no mesmo dia. Com ela, no contêiner da máquina, um jogo aberto à mão num mapa local deu 552 imagens distintas de 600 em 10 s (55 por segundo), com a placa a 24 % e 56 °C; no teste de produção das 13:19 às 13:31, com um jogador, a imagem ficou entre 53 e 60 imagens por segundo. No segundo teste da tarde, contadas em capturas da tela sem compressão: 53,0 e 55,5 no ready-up e 49,5 com a rodada em andamento, com a placa entre 27 e 32 % e cerca de 1,13 GiB de memória de vídeo. Uma partida inteira com a correção: **não vista**. Como os "60 quadros por segundo" de antes foram medidos não mostra quantas imagens novas o jogo desenhava ([a nota das medições](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)) |
| Codificação pela placa (NVENC) dentro do contêiner | Testada (GTX 1060, driver 580) |
| **Ponta a ponta** com servidor de jogo de teste e servidor RTMP local | Testado em 2026-12-23: jogo aberto, conta em espectador, câmera no jogador, vídeo 1280x720 com som chegando **63 s** atrasado, fim limpo. Repetido em 2026-12-24 com o código novo: primeiro quadro já dentro do jogo, atraso medido de cerca de **64 s**, troca de mapa sem reconexão, parada em 3,7 s |
| Título e descrição a partir do jogo no ar | Testado em 2026-12-24 com um site de mentira e destino RTMP: o título mudou no **log**, um atraso depois de as partidas serem lidas. Contra o YouTube real, em 2026-12-25: o título ganhou o nome da campanha alguns minutos depois do começo da live. O placar no título depois do fim de um mapa e o conteúdo da descrição, no YouTube real: sem relato, **não testado** |
| Atraso definido no site | Testado em 2026-12-24 com um site de mentira: 90 s pedidos, `reaches the viewers 00:01:30 late` no log, envio aberto 93 s depois da captura. Foi antes de o atraso passar a vir no plano de transmissão; pelo plano, só testes unitários e a leitura no Windows |
| Segredos fora do alcance da Steam e do jogo; chave de stream fora do log | Testado em 2026-12-24 dentro do contêiner, com as configurações antigas. A regra não mudou: toda variável `Stream__*` é tirada da Steam e do jogo |
| Plugin da câmera: espectador, troca de câmera | A versão 1.3.0, que removeu o comando `!cam` (2026-12-24), foi testada em servidor local com bots e **vista numa partida de verdade em 2026-12-25**, com um jogador: a câmera foi com ele para o lado dos infectados na segunda metade, e o Tank ganhou o foco em terceira pessoa. A versão 1.4.0 (câmera atrás do jogador em terceira pessoa, painel do ready-up escondido) foi testada em 2026-12-25 em servidor local com bots e um jogador de verdade no papel da conta de transmissão, no jogo puro e no ZoneMod; chegou à `main` no mesmo dia (pull request #8) e aos servidores de jogo na tarde desse dia. No teste de produção das 13:19 às 13:31, com um jogador, a câmera foi vista em primeira e em terceira pessoa, e o painel do ready-up ficou escondido; no segundo teste da tarde, de novo. O enquadramento do Tank com a câmera nova: **não testado**. Uma partida com 4 ou mais jogadores de verdade foi ao ar em 2026-12-26, mas a câmera com os dois times cheios não foi conferida nela |
| Plugin da câmera 1.5.0: o diretor, que leva a câmera para a ação | Testado em 2026-12-25 num servidor local só com bots, pelas decisões registradas, sem o jogo aberto. Chegou aos servidores de jogo no mesmo dia (pull request #9), e o servidor de produção a carregou (visto em `sm plugins list`). No segundo teste em produção da tarde, com um jogador, um caso foi visto na imagem: a câmera foi para o jogador que atirava, em primeira pessoa, e ficou. O infectado que toma um corpo ou ataca, o foco no Tank e uma partida com os dois times de verdade: **não vistos** |
| Plugin da câmera 1.5.1: três correções de uma revisão de código | Testado em 2026-12-25 num servidor local: o ângulo guardado da câmera em terceira pessoa fica dentro de meia volta; o interesse de quem acabou de tomar um corpo só vai para um infectado; o painel do ready-up só é escondido quando o plugin de ready-up tem a função. Em produção: **não visto** (o servidor de jogo tinha a 1.5.0 no segundo teste da tarde) ([as revisões](../05-testes/01-o-que-foi-testado.md#as-revisões-de-código-da-tarde-e-as-correções)) |
| Plugin da câmera 1.6.0: um infectado sempre em terceira pessoa | Testado em 2026-12-27 num servidor local só com bots, pelas decisões registradas, sem o jogo aberto, ao lado da 1.5.2 nos mesmos cenários: na 1.6.0 todo plano num infectado saiu em terceira pessoa. A imagem e uma partida com jogadores de verdade: **não vistas** ([o registro](../05-testes/01-o-que-foi-testado.md#os-infectados-em-terceira-pessoa-2026-12-27)) |
| **As correções da primeira live, em produção** | Um teste em 2026-12-25, das 13:19 às 13:31, com **um** jogador de verdade: sem modo de partida o programa não abriu o jogo; com o ZoneMod carregado a transmissão abriu em cerca de 50 s; 53 a 60 imagens por segundo; câmera em primeira e em terceira pessoa; painel do ready-up escondido; fim sozinho. Foi um jogador e alguns minutos, não uma partida inteira: o enquadramento do Tank e a hipótese das partes do mapa faltando em terceira pessoa continuam por ver ([o relato](../05-testes/01-o-que-foi-testado.md#o-teste-de-produção-com-as-correções-1319-a-1331)) |
| **O segundo teste de produção da tarde** | Em 2026-12-25, das 15:22 às 15:36, com **um** jogador de verdade, a imagem da revisão `651a247`, que a máquina buscou sozinha, e o plugin da câmera 1.5.0: sem modo de partida o programa não abriu nada; 53,0 e 55,5 imagens novas por segundo no ready-up e 49,5 com a rodada em andamento; HUD de casting na imagem; painel do ready-up escondido; a câmera atrás do jogador em terceira pessoa e indo para o jogador que atirava; a live a 1920x1080 na página do YouTube; fim sozinho. O interesse do infectado que toma um corpo não foi visto ([o relato](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) |
| O jogo só volta a um servidor que tem modo de partida (revisão de código de 2026-12-25) | Teste unitário (`AGameThatLeftAServerWithoutAMatchModeJoinsItAgainOnlyWhenTheModeIsBack`). Ajustado no mesmo dia (publicado à noite, pull request #11): sem resposta do site, o jogo entra de novo (`AGameThatLeftTheServerJoinsItAgainWhileTheSiteDoesNotAnswer`). Em produção: **não visto** |
| Addons e fontes instalados pelo programa (2026-12-25) | 23 testes unitários. O programa novo rodou uma vez no contêiner de verdade, ao lado do publicado: baixou a HUD da Workshop (byte a byte o arquivo copiado à mão em 2026-12-24), não tocou em dois addons em dia, removeu um que saiu da lista e o baixou de novo, recusou um número que não é item, instalou a fonte. Publicado na noite de 2026-12-25 (pull request #11): os addons instalados pela imagem publicada (a HUD, as texturas HD e o céu) foram carregados pelo jogo, ligado ao servidor de verdade com o modo de partida, como caster. **Não testado:** uma partida inteira com 8 jogadores e os addons ([Addons e fontes](../03-codigo/13-addons-e-fontes.md)) |
| **O terceiro teste de produção da tarde, com os addons** | Em 2026-12-25, das 17:00 a cerca de 17:10, com **um** jogador de verdade, em ZoneMod, a imagem publicada e os addons já na pasta: a conta entrou como caster e não foi recusada nem expulsa; a HUD, as texturas HD e o céu novo na imagem; 55,8 e 53,2 imagens novas por segundo no ready-up, 56,8 e 57,0 com a rodada em andamento; placa de 29 a 34 % ([o registro](../05-testes/01-o-que-foi-testado.md#o-terceiro-teste-de-produção-da-tarde-1700-a-1710-com-os-addons)) |
| Imunidade da conta contra `sm_kick`, `sm_ban`, `sm_votekick`, `sm_voteban` e `sm_kickspecs` | Testada em servidor local com a conta real |
| Votação de kick do jogo (`callvote Kick`) contra a conta | Em 2026-12-24 a votação **não começou** |
| Qualidade do vídeo escolhida no site (720p ou 1080p, 30 ou 60, taxa de bits) | Medida em 2026-12-24 na máquina, com o jogo de verdade num contêiner de teste: 1080p a 60 e 12000 kbit/s sem quadros perdidos, com a placa em cerca de 25%. Testes unitários do plano e dos marcadores. **Não testado**: o caminho novo do programa numa partida real, 1080p no YouTube por uma partida inteira (no segundo teste em produção da tarde de 2026-12-25, a página do YouTube mostrou a live tocando em 1920x1080, por alguns minutos; a qualidade com que a live da manhã chegou não foi relatada) e dois jogos em 1080p na mesma placa ([Como a qualidade foi escolhida](../02-fundamentos/05-ffmpeg-captura-e-segmentos.md#como-a-qualidade-foi-escolhida-2026-12-24)) |
| Atualização da máquina | **Até 2026-12-25**, por um workflow deste repositório, num runner instalado na máquina: rodou pela primeira vez em 2026-12-24, depois do merge na `main`, e funcionou (a máquina baixou a imagem e recriou o contêiner sozinha); a espera pelo fim de uma transmissão foi vista só no script rodado à mão, com uma transmissão simulada. **Desde 2026-12-25** este repositório não atualiza nenhuma máquina: quem busca a imagem é a própria máquina, por um job agendado (a cada meia hora, e à mão) de um repositório privado do dono do projeto. Desse arranjo, as partes que só leem foram tentadas na máquina nesse dia: o Compose do commit da imagem foi baixado e validado, e era idêntico ao que estava em uso; a comparação "está em dia" respondeu "em dia"; "não está no ar" respondeu certo. Depois, no mesmo dia, **o conjunto rodou de ponta a ponta**: começado à mão antes do merge do pull request #10, achou a imagem igual e não mexeu no servidor; depois do merge, baixou a imagem nova, trocou o Compose pelo do commit dela, recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`, e apagou a imagem antiga; mais tarde, uma execução agendada, que ninguém começou, achou tudo em dia. O runner que este repositório tinha na máquina foi removido nesse dia, e o ambiente `homelab` foi apagado. Na noite de 2026-12-25, com uma transmissão no ar, a atualização não trocou o contêiner: avisou e deixou para uma execução seguinte, como deve ser. **Não visto:** a máquina desligada na hora ([o que foi e o que não foi testado](../04-operacao/06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). **Desde 2026-12-31** quem começa a busca é um temporizador da máquina, e o Compose é o dela, não mais o baixado: testado num contêiner descartável, não visto na máquina |
| **API do YouTube contra o serviço real** (criar, mudar título e descrição, encerrar) | **Visto em 2026-12-25**, na primeira live de verdade: a transmissão foi criada, ligada à chave de stream e posta no ar; o título mudou; no fim, ela foi encerrada (o último jogador saiu às 10:48:06, o programa registrou o fim da partida às 10:53:00 e o fim da transmissão às 10:54:07). Na noite de 2026-12-24 o programa tinha pedido a criação 31 vezes, uma por minuto, e o YouTube recusou todas com `403 livePermissionBlocked`, porque as lives do canal só foram liberadas às 22:00. **Não testado:** o YouTube recusando ou deixando de responder no meio de uma live, e uma queda de conexão durante uma live de verdade |
| Reinício da máquina | Testado em 2026-12-25: a máquina foi desligada e ligada pelo dono, e tudo voltou sozinho (o contêiner de pé, a placa de vídeo visível dentro dele, a Steam rodando, o firewall e o Docker ativos, os dois runners que a máquina tinha nesse momento ativos; o deste repositório foi removido depois, no mesmo dia) |
| **Duas lives ao mesmo tempo** no mesmo canal | **Testado em 2026-12-26**, com um jogador em cada servidor, por cerca de 25 minutos ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)). O segundo servidor foi configurado no mesmo dia ([Primeira configuração](../04-operacao/02-primeira-configuracao.md#um-segundo-servidor-de-jogo)). Duas partidas cheias ao mesmo tempo: não visto |
| **Uma transmissão com 4 ou mais jogadores de verdade** | **Vista começar em 2026-12-26**, às 15:25: uma partida de verdade, com 5 a 7 jogadores, abriu a live sozinha e entrou no ar em três minutos ([O que foi testado](../05-testes/01-o-que-foi-testado.md#o-que-2026-12-26-acrescentou)). O fim dela e uma campanha inteira não foram acompanhados. A live de 2026-12-25 teve um jogador, e os três testes de produção da tarde também |
| **Ligar a máquina sozinha** | **Testado em 2026-12-26, e não dá:** a placa de rede não tem Wake on LAN e o alarme do relógio não a liga desligada. Dormir e acordar pelo alarme funcionou, e é o que a máquina faz desde então; desde 2026-12-27, a partir da 00:00, ela desliga em vez de dormir, e só o botão a liga. Uma noite inteira dormindo e acordando sozinha: **não testado** |
| **Addons da transmissão** carregando depois do registro como caster | **Visto em 2026-12-25**, no terceiro teste de produção da tarde: três addons, em ZoneMod, com um jogador. Uma partida inteira com 8 jogadores e os addons, e outros modos de partida: **não testado** |
| **Uso por muitas horas** | **Não testado** |

A lista completa, com o que cada teste provou, está em [O que foi testado](../05-testes/01-o-que-foi-testado.md).

> 🧪 **Experimente.** A parte que não depende de nada externo roda em um comando, na raiz do repositório:
>
> ```bash
> dotnet test
> ```
>
> São 359 testes, medidos em 2027-01-01: `dotnet test --configuration Release` mostrou `Passed: 359`. Eram 350 em 2026-12-31, no código desta revisão, e 204 com o código da `main` no fim da noite de 2026-12-25 (8 vieram com a regra que espera o jogo desenhar a partida, dos pull requests #16 a #18; antes deles, `dotnet test` mostrou `Passed: 196`; eram 191 antes da revisão do pedido de incorporação, do pull request #15; antes das correções da incorporação, dessa noite, `dotnet test` tinha mostrado `Passed: 186`; antes do aviso do vídeo no ar, `dotnet test -c Release` tinha mostrado `Passed: 167`; eram 143 antes do instalador de addons e de fontes, e `Passed: 142` antes do teste da revisão da tarde). A última saída copiada inteira para esta página é de 2026-12-24, antes dos mais recentes: `Passed!  - Failed: 0, Passed: 125, Skipped: 0, Total: 125` (em 2026-12-23, com o código daquele dia, foi `Passed!  - Failed: 0, Passed: 42, Skipped: 0, Total: 42`). Para ver só os testes da regra do atraso: `dotnet test --filter "FullyQualifiedName~SegmentQueueTests"` (6 testes).

## Confusões comuns

| Par | A diferença |
|---|---|
| **Ghosting** × **cheat** | Ghosting não altera o jogo: é só olhar a live. Por isso a defesa não é um anti-cheat, é o atraso |
| **Atraso do projeto** × **latência do YouTube** | O atraso do projeto é a fila de 1 minuto, antes de o vídeo sair da máquina. O YouTube soma a latência dele por cima. O requisito é cumprido só com a primeira parte |
| **Conta de transmissão** × **caster** | A conta de transmissão é a conta Steam do espectador automático. *Caster* é um papel do servidor (o do comando `!cast`) que o plugin dá a essa conta para ela não ser tirada dos espectadores e poder carregar addons |
| **Canal** × **chave de stream** × **live** | O canal é um só. Cada servidor de jogo tem a sua chave de stream (o endereço de envio, reaproveitado). Cada partida ganha uma live nova (o evento que o público abre) |
| **Chave de transmissão** × **chave de stream** | A de transmissão é do **site**: identifica o programa de um servidor de jogo e vai no `.env`. A de stream é do **YouTube**: é para onde o vídeo é enviado, e o programa a recebe da API |
| ***Refresh token*** × **token de acesso** | O *refresh token* é de longa duração e fica só no site. O token de acesso dura cerca de uma hora e é a única coisa do YouTube que chega à máquina |
| **Programa** × **contêiner** × **imagem** | O programa é o worker .NET. A imagem é o pacote com o programa e tudo de que ele precisa. O contêiner é uma imagem rodando, um por servidor de jogo |
| **Site (hub)** × **servidor de jogo** | O site é a aplicação web que sabe quem está jogando. O servidor de jogo é o processo do L4D2 onde a partida acontece. O programa pergunta ao primeiro e entra no segundo |

## ✅ Autoavaliação

1. Por que o requisito diz "pelo menos" 1 minuto, e onde no código ele é garantido?
   <details><summary>Resposta</summary>Porque um atraso menor que o combinado é uma falha de justiça da partida, e um maior não é. A garantia está em <code>SegmentQueue.HasDue</code>: um segmento só sai quando <code>CompletedAt + delay &lt;= now</code>. Como <code>CompletedAt</code> é a hora em que o segmento ficou pronto, o conteúdo dele é ainda mais velho.</details>
2. Por que não usar o SourceTV, que não gasta uma conta Steam?
   <details><summary>Resposta</summary>Porque o SourceTV do L4D2 é limitado e porque a comunidade já conhece a visão do espectador real: o HUD de espectador do ZoneMod e a câmera em primeira e terceira pessoa.</details>
3. Dois servidores de jogo transmitidos ao mesmo tempo precisam de quantas contas Steam, quantos canais do YouTube, quantas chaves de stream e quantas chaves de transmissão?
   <details><summary>Resposta</summary>Duas contas (uma conta não abre o jogo em dois lugares), um canal (ele aguenta várias lives), duas chaves de stream (uma por servidor de jogo, com o identificador público dele como nome; o programa a encontra ou cria) e duas chaves de transmissão (uma por servidor, gerada no site e colada no <code>.env</code> do contêiner dele). Duas lives simultâneas foram vistas em 2026-12-26, com um jogador em cada servidor.</details>
4. O servidor está com 4 humanos, o mínimo padrão. Um cai e volta em 40 s. A live é interrompida?
   <details><summary>Resposta</summary>Não. Para a partida "acabar" é preciso ficar abaixo do mínimo pelos "Segundos antes de a transmissão terminar" do site (<code>StopAfterSeconds</code> no plano; 300 por padrão, 5 minutos). É a histerese: ligar exige 30 s, desligar exige 5 min.</details>

5. O que o atraso custa em processamento? E em disco?
   <details><summary>Resposta</summary>Em processamento, quase nada: o envio usa <code>-c copy</code>, sem recodificar. Em disco, cerca de 46 MB por minuto de fila a 6000 + 160 kbit/s, ou cerca de 91 MB com o padrão do site (12000 + 160 kbit/s).</details>
6. Cite três coisas que o projeto <b>não</b> faz.
   <details><summary>Resposta</summary>Exemplos: não usa SourceTV; não distingue uma partida competitiva de quatro pessoas brincando num servidor com um modo de partida carregado; não guarda a gravação; não faz o login na Steam sozinho; não torna a conta imune a root e ao console; não avisa quando falha.</details>
7. Onde fica o <em>refresh token</em> do canal desde 2026-12-24, e o que chega à máquina que transmite?
   <details><summary>Resposta</summary>Fica no site, criptografado, em Administração &gt; Configurações &gt; Transmissões. A máquina guarda só a chave de transmissão do servidor de jogo. Com ela o programa pede ao site um token de acesso, que o site obtém do Google e que dura cerca de uma hora. O <em>refresh token</em> e o <em>client secret</em> nunca saem do site.</details>
8. Qual é o preço dessa decisão?
   <details><summary>Resposta</summary>Quem tiver a chave de transmissão pode pedir ao site o acesso ao canal (por isso ela é segredo, e se troca na aba Chave de transmissão). E o site passou a ser necessário também para falar com o YouTube: sem ele não há token.</details>

📚 [SourceTV (Valve Developer Community)](https://developer.valvesoftware.com/wiki/SourceTV) · [Transmissões ao vivo no YouTube: visão geral da API](https://developers.google.com/youtube/v3/live/getting-started) · [O que é um contêiner (Docker)](https://docs.docker.com/get-started/docker-concepts/the-basics/what-is-a-container/)
