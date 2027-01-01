# Deploy por pipeline

[← Pipelines](05-pipelines.md) · [Início](../README.md) · Próximo: [O que foi testado →](../05-testes/01-o-que-foi-testado.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** este repositório publica a imagem e para aí; quem a leva para a máquina de transmissão é **a própria máquina**, que a cada meia hora pergunta se há imagem nova e recria cada servidor que **não está no ar**; os arquivos `.env`, com os segredos, nunca saem da máquina, e desde 2026-12-31 o `docker-compose.yml` que ela usa também é dela, e não o deste repositório.

Referências no repositório: [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml), [`.github/workflows/build.yml`](../../.github/workflows/build.yml) e a seção *Atualização* do [`README.pt.md`](../../README.pt.md#atualização).

> 📌 **O que mudou em 2026-12-25.** Até esse dia este repositório tinha um terceiro workflow, o `Deploy to the homelab`, que rodava num runner **deste repositório** instalado na máquina de transmissão. O workflow (`.github/workflows/deploy.yml`), o script `deploy/update.sh` e o serviço `deploy/github-runner.service` foram **apagados** (pull request #10, que entrou na `main` nesse dia; commit de merge `651a247`). No mesmo dia o runner que este repositório tinha na máquina foi removido (o serviço, a pasta e o registro dele no GitHub), e o ambiente `homelab` do repositório foi apagado. O repositório público não tem mais runner, nem ambiente `homelab`, nem workflow que toque numa máquina. O `Build and publish` continua publicando a imagem. O motivo está em [Por que o deploy saiu deste repositório](#por-que-o-deploy-saiu-deste-repositório); o arranjo antigo, e o que ele ensinou, em [Como era até 2026-12-25](#como-era-até-2026-12-25-o-runner-neste-repositório).
>
> A automação de hoje mora num **repositório privado** do dono do projeto. Esta página a descreve pelo que ela faz, sem os arquivos: eles não são deste repositório e não aparecem aqui.

> 📌 **O que mudou em 2026-12-31.** Três coisas, todas no repositório privado. **O Compose:** a máquina deixou de baixar o `deploy/docker-compose.yml` daqui (do commit gravado no rótulo da imagem); a configuração dela escreve o arquivo que ela usa. O deste repositório passou a ser o exemplo para outra máquina, e uma mudança nele tem de ser **copiada à mão** para lá. **Quem começa:** um temporizador da própria máquina, nos minutos 07 e 37 de cada hora, e não mais um job agendado num runner; o workflow do repositório privado ficou só para começar uma execução à mão. **O servidor que reinicia sem parar:** passou a ser atualizado, sem a pergunta "está no ar?". O arranjo foi testado num contêiner descartável, pelos testes do repositório privado; na máquina, **não foi visto**.

> ⚠️ **O que foi e o que não foi testado.** Em 2026-12-25 o arranjo novo rodou **de ponta a ponta**: trouxe a imagem da revisão `651a247`, recriou o `servidor-1`, que estava fora do ar, e mais tarde uma execução agendada, que ninguém começou, achou tudo em dia. Uma transmissão de verdade foi feita com a imagem trazida assim. Na noite de 2026-12-25, com uma transmissão no ar, a atualização não trocou o contêiner: avisou e deixou para uma execução seguinte. **Não visto:** a máquina desligada na hora da atualização. O detalhe está em [O que foi e o que não foi testado](#o-que-foi-e-o-que-não-foi-testado).

## O problema

Publicar uma versão termina no registry. A imagem nova fica no GHCR (*GitHub Container Registry*) esperando, e levar a mudança para a máquina, à mão, é entrar por SSH e rodar:

```bash
docker compose pull
docker compose up -d servidor-1
```

Três coisas incomodam nesse caminho:

| Incômodo | Por quê |
|---|---|
| Alguém precisa lembrar | A `main` fica verde e a máquina continua com o código antigo, sem ninguém notar |
| Recriar o contêiner **corta a transmissão** | É preciso olhar, à mão, se há partida no ar antes de rodar o `up -d` |
| O `docker-compose.yml` não está na imagem | Uma mudança nele exige copiar o arquivo para a máquina, outro passo fácil de esquecer |

O que se quer: a mudança chega sozinha e **nunca no meio de uma transmissão**.

## As opções pesadas

A dificuldade de fundo é de rede. A máquina de transmissão fica numa rede doméstica: ela **alcança** a internet, mas a internet **não a alcança**. O GitHub não tem como "entrar" nela. Os caminhos considerados:

| Opção | Como funcionaria | A favor | Contra |
|---|---|---|---|
| **Runner do GitHub Actions deste repositório, na máquina** (*self-hosted runner*) — a primeira escolha, **abandonada em 2026-12-25** | Um programa do GitHub roda na máquina, liga **para fora** e fica perguntando "há trabalho?". Quando há, executa os passos ali mesmo | Nenhuma porta aberta para a internet. O deploy fica no mesmo lugar que o build (a aba Actions), com log e histórico | O repositório é **público**: um runner dele, numa máquina sua, pode ser levado a rodar o código de um pull request de outra pessoa ([seção própria](#por-que-o-deploy-saiu-deste-repositório)) |
| **Agente do Azure DevOps** na máquina | A mesma ideia, com a ferramenta de outra plataforma | Também liga para fora | O código e o build estão no GitHub. Seria uma segunda plataforma só para o último passo |
| **SSH a partir do GitHub**: um runner do próprio GitHub entra na máquina por SSH e roda os comandos | Um passo `ssh` no workflow | O runner é descartável, do GitHub | Exige a máquina **alcançável da internet** (porta aberta ou túnel) e uma **chave SSH da máquina guardada no GitHub**. É a opção que mais expõe a máquina |
| **A máquina puxa** (*pull-based*): algo na máquina confere o registry de tempos em tempos e recria o contêiner quando a imagem muda — **a escolhida desde 2026-12-25**: primeiro com um job agendado de um repositório **privado**, e desde 2026-12-31 com um temporizador da própria máquina | Um agendamento roda um script na máquina | Nada do repositório público roda na máquina. Nenhuma porta aberta. Quem não tem acesso ao repositório privado não tem como propor o que a máquina executa | A máquina não é avisada: pode levar até meia hora para notar uma imagem nova. O deploy deixa de aparecer na aba Actions deste repositório |

Na primeira escolha, a "máquina que puxa" tinha sido descartada por três motivos: não tinha registro central do que foi feito, recriava o contêiner na hora em que notava a imagem (sem esperar a transmissão) e não levava o `docker-compose.yml`. O arranjo de 2026-12-25 respondia aos três: o job agendado tinha log e histórico (no repositório privado), o script pulava o servidor que está no ar, e o Compose era baixado junto, do commit de que a imagem foi construída. Desde 2026-12-31 o primeiro e o terceiro mudaram: o registro de cada execução fica no log da própria máquina (na aba Actions do repositório privado só aparecem as execuções começadas à mão), e o Compose deixou de ser levado, porque a máquina tem o dela.

> 💡 **Analogia.** Pense numa farmácia de bairro que recebe remédios de uma distribuidora. Na opção do SSH, a distribuidora teria a chave da porta dos fundos. Nas duas opções com runner, é o **funcionário da farmácia** que liga para fora de tempos em tempos ("tem entrega para mim?") e busca a caixa. A analogia deixa de valer num ponto: o funcionário executa **qualquer** instrução que venha escrita no pedido. Por isso importa tanto quem pode escrever pedidos. No runner do repositório público, qualquer pessoa da internet podia tentar escrever um. No do repositório privado, só quem tem acesso a ele.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Runner auto-hospedado** (*self-hosted runner*) | O programa do GitHub Actions instalado numa máquina sua, em vez de numa máquina virtual do GitHub. Ele liga para fora e pergunta se há trabalho | O da máquina de transmissão pertence a um repositório **privado**. Este repositório não tem nenhum. Desde 2026-12-31 ele não faz mais a atualização de rotina: só a começa quando alguém pede, e roda com um usuário próprio, que não usa o Docker |
| **Temporizador** (*timer* do `systemd`) | Uma unidade do `systemd` que começa um serviço pelo relógio | Nos minutos 07 e 37 de cada hora. Um horário que passou com a máquina desligada é compensado quando ela liga. Até 2026-12-31 quem fazia esse papel era um job agendado do GitHub Actions |
| **Rótulo da imagem** (*label*) | Um par nome e valor gravado na imagem quando ela é construída | `org.opencontainers.image.revision` guarda o commit de que a imagem foi construída. Quem o grava é o `Build and publish` ([Pipelines](05-pipelines.md)) |
| **Revisão** | O commit, pelo seu identificador | Diz que versão está na máquina. Desde 2026-12-31 o script só a escreve no log: nada é decidido pelo que a imagem diz de si mesma |

## Como é hoje: a máquina busca a imagem

```mermaid
sequenceDiagram
    actor D as Você
    participant R as Este repositório (main)
    participant A as GitHub Actions (público)
    participant G as GHCR
    participant P as Temporizador (na máquina)
    participant M as Script (na máquina)
    participant C as Contêineres

    D->>R: git push (ou merge)
    R->>A: Build and publish
    A->>G: imagem latest nova, com o rótulo da revisão
    Note over R,G: o trabalho deste repositório termina aqui
    P->>M: a cada meia hora (minutos 07 e 37)
    M->>G: baixa a imagem
    loop para cada servidor rodando ou reiniciando
        M->>C: já roda essa imagem, com o Compose da máquina?
        Note over M,C: se sim, não faz nada
        M->>C: está no ar? (jogo ou codificador)
        Note over M,C: se está, pula: fica para a próxima execução
        M->>C: recria o servidor
    end
    M->>M: apaga as imagens antigas
```

Quem começa tudo é um **temporizador da própria máquina** (do `systemd`), nos minutos 07 e 37 de cada hora. Ele executa, com o usuário dono da pasta da instalação, um script que a configuração da máquina instalou; essa configuração mora num repositório privado do dono do projeto. Até 2026-12-31 quem começava era um job agendado desse repositório, num runner dele instalado na máquina; o workflow continua existindo, só para começar uma execução à mão. O script faz quatro coisas:

| # | O que faz | Detalhe que importa |
|---|---|---|
| 1 | Baixa a imagem | A imagem é **pública**: não é preciso chave nenhuma para baixá-la. Baixar não mexe em nenhum contêiner que está rodando. Se a rede ainda não voltou (a máquina acabou de acordar), ele tenta de novo por cerca de um minuto antes de desistir |
| 2 | Lê, no rótulo `org.opencontainers.image.revision` da imagem, o commit de que ela foi construída | Só para escrever no log que versão chegou: é a mesma informação que diz "que versão está na máquina" ([Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina)). Nada é decidido por ela |
| 3 | Para cada servidor que **está rodando ou reiniciando**: não faz nada, pula ou recria | As saídas estão na tabela abaixo |
| 4 | Apaga as imagens antigas | Para o disco não encher com uma imagem por versão |

O `docker-compose.yml` não é mais um dos passos. Até 2026-12-31 o script baixava o `deploy/docker-compose.yml` deste repositório, do commit gravado no rótulo da imagem. Hoje o arquivo já está na pasta da instalação, escrito pela configuração da máquina: um Compose decide o que o contêiner alcança da máquina, e por isso ele passou a morar onde mora a configuração dela, e não no repositório que publica a imagem. O deste repositório é o exemplo para outra máquina. Uma mudança nele só chega à máquina do projeto quando alguém a copia para lá.

O passo 3, servidor por servidor:

| O servidor... | O script... | Por quê |
|---|---|---|
| Já roda essa imagem, com a configuração do Compose da máquina | Não faz nada | A maior parte das execuções é assim: de meia em meia hora, quase nunca há imagem nova |
| Está **no ar** (o jogo ou o codificador rodando) | **Pula**: fica para uma execução seguinte | Recriar o contêiner corta a transmissão |
| Não respondeu à pergunta "está no ar?" | **Pula**: fica para uma execução seguinte | Um servidor que não pôde ser perguntado pode estar no ar |
| Está rodando, desatualizado e fora do ar | Recria | É o deploy |
| Está **reiniciando sem parar** e desatualizado (desde 2026-12-31) | Recria, sem perguntar se está no ar | Um servidor que sobe e cai em laço não tem nada no ar e não consegue responder. Sem isso, a imagem que o conserta nunca chegaria a ele |
| Está **parado** | Não é visto | O script só olha os servidores que estão rodando ou reiniciando. Um servidor que você parou de propósito **não é ligado** pelo deploy |

### Como o script sabe que um servidor está no ar

O script não pergunta ao programa em que estado ele está. Ele olha se, dentro do contêiner, há um **jogo** ou um **codificador** rodando. É a mesma pergunta que o [`README.pt.md`](../../README.pt.md#atualização) ensina a fazer à mão:

```bash
docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"
```

`pgrep -x` procura um processo com exatamente aquele nome. Sem transmissão no ar, o comando não imprime nada. Cruzando com os estados da sessão ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)):

| Estado do programa | `hl2_linux` (o jogo) | `ffmpeg` (o codificador) | O servidor... |
|---|---|---|---|
| `Idle` (sem partida) | Não | Não | Pode ser recriado |
| `Starting` (o jogo abrindo ou carregando) | Sim | Não | Está no ar: é pulado |
| `Live` (transmitindo) | Sim | Sim (captura e, depois de 1 min, envio) | Está no ar: é pulado |
| `Draining` (a partida acabou, a fila ainda sai) | Não | Sim (o envio) | **Está no ar: é pulado**. O último minuto ainda está indo ao público |

A linha do `Draining` é a razão de olhar também o codificador: só pelo jogo, o contêiner seria recriado no instante em que a partida acaba, e o público perderia o fim dela.

| Pergunta | Resposta |
|---|---|
| Por quanto tempo o script espera uma transmissão acabar? | Ele **não espera**. Pula o servidor, termina, e a execução seguinte tenta de novo |
| Quanto tempo depois de a transmissão acabar o servidor é atualizado? | Na execução seguinte: até meia hora depois |
| E se uma partida começar **entre** a pergunta e a recriação? | A janela é de instantes, mas existe. O contêiner seria recriado com o jogo abrindo; o programa novo detectaria a partida de novo e recomeçaria (leitura do código do programa, não testado) |

### O que mudou em relação ao arranjo anterior

| | Até 2026-12-25 (`update.sh`, no runner deste repositório) | Hoje (script e temporizador da máquina) |
|---|---|---|
| Quando começa | Logo depois de o `Build and publish` terminar na `main` | Pelo relógio, a cada meia hora (ou à mão) |
| Quanto demora para notar uma imagem nova | Nada: era avisado pelo build | **Até meia hora** |
| Um servidor no ar | O job **esperava dentro dele**, perguntando a cada 60 s, por até 12 horas | O script **nunca espera**: pula o servidor e a execução seguinte tenta de novo |
| De onde vem o `docker-compose.yml` | Do checkout do repositório, no commit do deploy | Da configuração da própria máquina, no repositório privado. De 2026-12-25 a 2026-12-31 era baixado deste repositório, no commit gravado no rótulo da imagem |
| Chave para baixar a imagem | O `GITHUB_TOKEN` da execução, com um `docker login` | Nenhuma: a imagem é pública |
| O que este repositório tem na máquina | Um runner, com a etiqueta e o ambiente `homelab` | **Nada** |
| Quem pode propor o que o runner executa | Qualquer pessoa, por pull request (segurado por duas travas) | Só quem tem acesso ao repositório privado |

O que se perdeu: o deploy imediato e o registro dele na aba Actions deste repositório. O que se ganhou: nenhum código deste repositório público é executado na máquina por um runner.

### O que foi e o que não foi testado

| O quê | Estado em 2026-12-25 |
|---|---|
| Baixar o `docker-compose.yml` do commit da imagem e validá-lo | Experimentado na máquina: o arquivo foi baixado e validado, e era **idêntico** ao que estava em uso |
| A comparação "este servidor já está atualizado?" | Experimentada na máquina: respondeu "atualizado" |
| A pergunta "este servidor está no ar?" | Experimentada na máquina: respondeu "fora do ar", e era o caso |
| Os testes do próprio repositório privado | Passam |
| Uma execução começada à mão, sem imagem nova | **Vista**, antes do merge do pull request #10: achou a imagem igual à que estava em uso e não mexeu no servidor |
| **Uma execução que encontra uma imagem nova e recria um servidor** | **Vista**, depois do merge, com a imagem nova publicada: baixou a imagem, trocou o arquivo do Compose pelo do commit dela, recriou o `servidor-1`, que estava fora do ar, na revisão `651a247`, e apagou a imagem antiga |
| **Uma execução agendada**, que ninguém começou | **Vista**, mais tarde no mesmo dia: rodou sozinha e achou tudo em dia |
| Uma transmissão com a imagem trazida assim | Feita no mesmo dia, em produção, com um jogador ([o segundo teste de produção da tarde](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)) |
| Uma execução que encontra um servidor no ar e o pula | **Vista**, na noite de 2026-12-25, em produção: com uma transmissão no ar, a atualização não trocou o contêiner; avisou e deixou para uma execução seguinte. É o comportamento esperado |
| A máquina desligada na hora da atualização | **Não visto** |

O conjunto rodou **de ponta a ponta** em 2026-12-25, e um contêiner foi recriado por esse caminho. O que falta ver é o caso da última linha.

A tabela conta o arranjo como era nesse dia, com o Compose baixado do commit da imagem. O de 2026-12-31 (o Compose escrito pela configuração da máquina, o temporizador e o servidor que reinicia sem parar) foi testado num contêiner descartável, pelos testes do repositório privado, e **não foi visto** na máquina.

## Por que o deploy saiu deste repositório

Um runner auto-hospedado **executa o que o workflow mandar**, na sua máquina, com o seu usuário. Num repositório **público**, qualquer pessoa da internet pode abrir um *pull request* a partir de uma cópia (*fork*). E um pull request pode **mudar os arquivos de workflow**: nada impede alguém de escrever um workflow que peça o seu runner e um passo que rode o que ele quiser.

```mermaid
flowchart TD
    X["Alguém de fora<br/>abre um pull request de um fork"] --> W["O PR traz um workflow que<br/>pede o runner da máquina"]
    W --> Q{"O GitHub roda<br/>workflows de forks<br/>sem aprovação?"}
    Q -- "sim" --> BAD["O código dele roda na sua máquina:<br/>lê os .env, usa o Docker, alcança a rede de casa"]
    Q -- "não: espera você aprovar" --> H{"Você leu o PR<br/>antes de aprovar?"}
    H -- "não" --> BAD
    H -- "sim, e recusou" --> OK["Nada roda"]
```

O que estaria ao alcance de um código assim: os arquivos `.env` (a chave de transmissão, com que se pede ao site o acesso ao canal do YouTube), o Docker (e, por ele, a máquina inteira), o volume com o login da Steam e a **rede de casa** em que a máquina está.

Enquanto o runner foi deste repositório, duas travas seguravam esse caminho:

| Trava | O que ela segurava | O que ela **não** segurava |
|---|---|---|
| **Aprovação para todo colaborador externo** (`Require approval for all external contributors`, em Settings > Actions > General) | Nenhum workflow de pull request de fork rodava sem o dono clicar em aprovar | Um clique dado sem ler |
| **Ambiente `homelab`, que só aceitava a `main`** | O job de **deploy** não rodava a partir de outra branch | Um workflow **diferente**, que não usasse o ambiente: o ambiente protege o job que o declara, não o runner |

As duas reduziam o risco. Nenhuma o tirava: o runner continuava sendo de um repositório público, e a proteção de verdade era uma pessoa ler cada pull request antes de aprovar a execução. Um clique errado bastava.

A saída foi a que esta página já recomendava em 2026-12-24 como "a alternativa mais segura": tirar o runner do repositório público. Em 2026-12-25 o workflow, o script e o serviço foram apagados daqui (pull request #10), e a automação passou para um repositório privado. No mesmo dia o runner deste repositório foi removido da máquina (o serviço, a pasta e o registro dele no GitHub), e o ambiente `homelab` foi apagado. O [`README.pt.md`](../../README.pt.md#atualização) diz o mesmo a quem for instalar o projeto: uma automação que atualize a máquina sozinha **não cabe** neste repositório; ela fica num repositório privado ou na própria máquina.

As travas nunca foram postas à prova por um pull request de fora: o que esta seção diz delas vem da leitura das regras. O registro está no [ponto de atenção 22](../06-pontos-de-atencao.md#22-o-runner-próprio-no-repositório-público-resolvido-em-2026-12-25).

## O que ainda depende deste repositório

Tirar o runner não corta a ligação entre este repositório e a máquina. Ela ficou menor, e é esta:

| O que a máquina busca aqui | De onde | O que isso quer dizer |
|---|---|---|
| A imagem `latest` | Do GHCR, publicada pelo `Build and publish` a cada mudança da `main` | O programa que roda na máquina é o que está na `main` |

Até 2026-12-31 a tabela tinha uma segunda linha: o `deploy/docker-compose.yml`, que a máquina baixava daqui, no commit de que a imagem foi construída. Um Compose decide o que o contêiner enxerga da máquina (pastas montadas, portas, dispositivos), e por isso o que entrava na `main` decidia também isso. Desde então a máquina usa o Compose que a configuração dela escreve, e o arquivo daqui não chega mais a ela sozinho.

Ou seja: **o que entra na `main` ainda decide o programa que roda na máquina**, em até meia hora e sem ninguém aprovar. O merge **é** o "pode ir".

O que mudou é quem consegue chegar lá. Antes, um pull request de fora podia tentar rodar código na máquina **sem** entrar na `main`. Hoje, só o que foi aceito na `main` chega à máquina, e só dentro da imagem. Por isso a proteção da branch `main` importa: quem pode escrever nela, e ler todo pull request que toca em `deploy/`, no `Dockerfile` ou em `.github/workflows/` antes de aceitar. O registro está no [ponto de atenção 35](../06-pontos-de-atencao.md#35-o-compose-que-a-máquina-roda-vem-da-main-deste-repositório).

## O que fica na máquina

| O quê | Onde | A atualização mexe? |
|---|---|---|
| Os arquivos `.env` de cada servidor (o endereço do site e a chave de transmissão do servidor) | Na pasta da instalação | **Não.** Nenhum dos passos os altera |
| O `docker-compose.yml` em uso | Na pasta da instalação | Não. Quem o escreve é a configuração da máquina, e não a atualização. Até 2026-12-31 a atualização o trocava pelo do commit da imagem |
| Os volumes (login da Steam, o jogo) | No Docker da máquina | Não |
| A imagem | No Docker da máquina | Sim: a nova é baixada e as antigas são apagadas |

A chave de transmissão **não é** um segredo do GitHub. Ela existe em um lugar só, o arquivo `.env` na máquina, com permissão de leitura só para o dono (o site guarda apenas o hash dela). As chaves do canal do YouTube nem estão na máquina: desde 2026-12-24 elas ficam no site, criptografadas, e o programa recebe dele só um token de acesso de cerca de uma hora ([Canal do YouTube](03-canal-do-youtube.md)). Para buscar a imagem não é preciso chave nenhuma: ela é pública.

> ⚠️ **Atenção: não renomeie a pasta da instalação.** O Docker Compose dá nome aos volumes a partir do **nome da pasta** (`~/l4d2-match-stream`, a que a [Primeira configuração](02-primeira-configuracao.md) cria). Com a pasta renomeada, o Compose procuraria volumes com outro nome, criaria volumes vazios, e o contêiner subiria **sem o login da Steam e sem o jogo** (os volumes antigos continuariam existindo, sem uso).

> ⚠️ **Atenção: o `.env` não acompanha a imagem.** A atualização troca a imagem, mas o `.env` continua como estava. Quando uma versão muda o que o programa espera do `.env`, alguém precisa acertar o arquivo à mão. Foi o que aconteceu em 2026-12-24, com a ida das configurações da transmissão para o site: a imagem nova esperava `Stream__Hub__Key` no `.env`; ela chegou, o contêiner subiu, e o site respondeu `Unauthorized` até a chave ser colada ([Primeira configuração](02-primeira-configuracao.md)). Vale o mesmo para o segundo arquivo de cada servidor, o `servidor-N.settings.env`, que o Compose da branch de 2026-12-25 passa a ler se existir: na época, a atualização trazia o Compose novo, não o arquivo. Sem ele, e sem as listas no `.env`, o servidor sobe sem addons: com a imagem que tem o instalador, uma lista vazia faz o programa **remover** os arquivos `workshop_*` da pasta do jogo (na época, a HUD de casting entre eles; leitura do código) ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#o-segundo-arquivo-de-configurações)). Essa passagem **não foi vista** na máquina: em 2026-12-25 a mudança ainda não estava publicada.

## Atualizar à mão

O caminho manual continua existindo e é o que o [`README.pt.md`](../../README.pt.md#atualização) mostra. Na máquina, por SSH:

```bash
cd ~/l4d2-match-stream
docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"
docker compose pull
docker compose up -d servidor-1
```

| Comando | O que faz |
|---|---|
| `docker compose exec -T servidor-1 sh -c "pgrep ..."` | Pergunta se há transmissão no ar. Sem transmissão, **não imprime nada**. Se imprimir um número, espere |
| `docker compose pull` | Baixa a imagem nova. Não mexe em contêiner nenhum |
| `docker compose up -d servidor-1` | Recria o contêiner, **o que encerra uma transmissão que está no ar**. Se nada mudou, o Compose não faz nada com um contêiner que está rodando, e só **inicia** um que estava parado, sem recriá-lo. Iniciar o mesmo contêiner de novo é diferente de recriar: com uma imagem anterior à noite de 2026-12-25, ele podia ficar reiniciando sem parar ([Runbook, Caso 21](04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)); para recriar mesmo sem mudança, `docker compose up -d --force-recreate servidor-1` |

Se o `deploy/docker-compose.yml` mudou no repositório, a mudança tem de ser copiada à mão para o arquivo da máquina: a imagem e o Compose mudam juntos, e desde 2026-12-31 a automação não traz mais o arquivo. Na máquina do projeto, a cópia é feita no repositório privado, que é quem escreve o arquivo dela.

Estes comandos são os de sempre. O que **não** foi feito é um ensaio deles lado a lado com a atualização automática.

## Operar no dia a dia

| Quero... | Como |
|---|---|
| Publicar uma mudança do programa | Merge na `main`. O `Build and publish` publica a imagem. A máquina a busca na execução seguinte do temporizador: em até meia hora, se o servidor não estiver no ar |
| Aplicar só uma mudança de `docker-compose.yml` | Desde 2026-12-31 não é por aqui: a máquina não busca mais o arquivo deste repositório. A mudança é copiada à mão para o Compose do repositório privado; depois que a configuração da máquina escreve o arquivo, a execução seguinte do temporizador recria cada servidor que não está no ar. Um commit que muda só o `deploy/docker-compose.yml` ainda dispara o build, e sai uma imagem nova com o mesmo programa |
| Não esperar a meia hora | Começar à mão o workflow do repositório privado, ou [atualizar à mão](#atualizar-à-mão) |
| Trocar o contêiner que foi pulado por estar no ar | Nada, se puder esperar: a execução seguinte o troca, desde que não haja outra transmissão. Ele **não** é trocado no instante em que a transmissão acaba. Para não esperar, depois de `The broadcast ended.` no log: começar à mão o workflow do repositório privado, ou [atualizar à mão](#atualizar-à-mão) |
| Publicar uma mudança do plugin da câmera | Não é por aqui: um commit só de `plugins/` não constrói imagem. O plugin chega aos servidores de jogo pelo pipeline do repositório do servidor de jogo, que desde 2026-12-26 roda sozinho quando um `.smx` versionado muda na `main` daqui e a conferência dele contra o fonte passa (e também numa *release* do site ou à mão), e a versão se confere com `sm plugins list` no servidor ([Plugin stream camera](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)) |
| Saber que versão está na máquina | `docker image inspect <imagem>:latest --format '{{index .Config.Labels "org.opencontainers.image.revision"}}'`, como em [Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina) |
| Saber se a máquina já buscou a imagem nova | Comparar essa revisão com o commit da `main` que o `Build and publish` construiu |
| Voltar atrás | Reverter o commit na `main`: sai uma imagem nova com o código antigo, e a máquina a busca. Fixar outra tag à mão no Compose **da máquina** não foi testado: desde 2026-12-31 o arquivo é escrito pela configuração da máquina, que o devolveria ao que era na aplicação seguinte |
| Atualizar um servidor parado | `docker compose up -d servidor-N`, à mão: a automação só olha os que estão rodando ou reiniciando |

## Como era até 2026-12-25: o runner neste repositório

Até 2026-12-25 o deploy foi um terceiro workflow deste repositório. Os três arquivos foram apagados; fica aqui o que eles faziam e o que ensinaram.

| Peça (apagada) | O que fazia |
|---|---|
| `.github/workflows/deploy.yml`, o workflow `Deploy to the homelab` | Começava quando o `Build and publish` terminava na `main` (gatilho `workflow_run`), ou à mão. Rodava num runner deste repositório, instalado na máquina, com a etiqueta `homelab`, no ambiente `homelab`. Entrava no GHCR com o `GITHUB_TOKEN` da execução e chamava o script |
| `deploy/update.sh` | Copiava o `docker-compose.yml` do repositório para a pasta da instalação (`~/l4d2-match-stream`, ou a da variável `STREAM_DIRECTORY`), baixava a imagem e, para cada servidor rodando, **esperava** enquanto houvesse `hl2_linux` ou `ffmpeg` no contêiner, perguntando a cada 60 s. Depois recriava o servidor e apagava as imagens antigas do projeto |
| `deploy/github-runner.service` | Um serviço de usuário do `systemd` (`systemctl --user`) que mantinha o runner de pé, sem `root`. Com o *linger* ligado (`loginctl enable-linger`), ele iniciava com a máquina, sem ninguém logado |

O coração do script era este laço, como estava no arquivo:

```bash
for service in $(docker compose ps --status running --services); do
    while docker compose exec -T "$service" sh -c "pgrep -x hl2_linux > /dev/null || pgrep -x ffmpeg > /dev/null"; do
        echo "$service is on air. Waiting for the broadcast to end."
        sleep "$wait_seconds"
    done

    docker compose up -d "$service"
done
```

O job tinha `timeout-minutes: 720`: podia esperar uma transmissão por até 12 horas. Os servidores eram tratados um de cada vez; um servidor no ar segurava o seguinte, mesmo livre. O arranjo de hoje trocou o `while` por "pula e tenta na próxima".

O que esse arranjo ensinou, e continua valendo para qualquer workflow:

| Lição | De onde veio |
|---|---|
| O gatilho `workflow_run` só vale para o arquivo que está na branch padrão | O workflow só começou a disparar depois de chegar à `main` |
| `workflow_run` dispara também quando o outro workflow falha, e quando ele rodou por um pull request | O job tinha um `if` que exigia `conclusion == 'success'` e `event == 'push'` |
| Um segredo vai ao comando por **variável de ambiente**, e não escrito no texto do comando | O GitHub troca `${{ ... }}` **antes** de entregar o script ao shell: o token ia parar no arquivo de script gravado em disco. Corrigido em 2026-12-24 |
| `persist-credentials: false` no checkout | Sem isso, o `GITHUB_TOKEN` fica gravado na configuração do git da pasta de trabalho até o fim do job. Numa máquina de casa, a pasta fica entre uma execução e outra |
| `cancel-in-progress: false` num deploy | Cancelar um deploy no meio de recriar um contêiner deixaria a máquina pela metade |
| Um ambiente protege **o job que o declara**, não o runner | A regra "só a `main`" do ambiente `homelab` não segurava um workflow diferente |
| "Sem `root`" não quer dizer "sem poder" | Um usuário que usa o Docker consegue, na prática, o que o `root` consegue. O runner tinha o mesmo alcance |

**Aprovação a cada deploy.** A primeira versão tinha um revisor obrigatório no ambiente `homelab`: o job ficava parado até uma pessoa aprovar. Em 2026-12-24 o dono do repositório escolheu o deploy automático, e o revisor foi tirado. Desde então o merge na `main` é o "pode ir", e isso não mudou com o arranjo novo.

**O que foi visto funcionar, naquele arranjo.** O runner (versão 2.339.1) registrado e online. O `update.sh`, rodado à mão em 2026-12-24, esperando duas vezes por uma transmissão simulada e depois recriando o servidor com a imagem publicada. O workflow rodando sozinho no fim de 2026-12-24, depois do merge do pull request #1, e de novo com as imagens dos pull requests #3 e #6. **O que nunca foi visto:** um deploy do workflow que encontrasse uma transmissão no ar e esperasse por ela.

## E se...?

| Sintoma | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| O build ficou verde e a máquina continua com a imagem antiga | Ainda não passou a meia hora; ou o servidor estava no ar e foi pulado | A revisão da imagem na máquina (o rótulo `org.opencontainers.image.revision`) e o commit que o build construiu | Esperar a execução seguinte; ou começar à mão o workflow do repositório privado; ou [atualizar à mão](#atualizar-à-mão) |
| A imagem nova não chega, execução após execução | Há mesmo uma transmissão; ou sobrou um `ffmpeg` ou um jogo preso no contêiner | `docker compose exec servidor-1 pgrep -a ffmpeg` e os logs do contêiner | Esperar; ou investigar pelo [Runbook](04-runbook.md#a-imagem-nova-não-chegou) |
| Um servidor continuou com a imagem antiga, e os outros não | O servidor estava **parado**: a automação só olha os que estão rodando | `docker compose ps -a` | `docker compose up -d servidor-N` à mão |
| Depois de um `stop` e `up -d`, ou de ligar a máquina, o contêiner fica em `Restarting` | O mesmo contêiner foi iniciado de novo com uma imagem anterior à noite de 2026-12-25: o servidor de som não sobe com os arquivos da execução anterior. Visto nessa noite; com a imagem nova, o `stop` e `up -d` voltou duas vezes, e um reinício da máquina também, às 23:29 dessa noite | `docker compose logs --tail 20 servidor-N` mostra `E: [pulseaudio] main.c: Daemon startup failed.` | `docker compose up -d --force-recreate servidor-N` ([Runbook, Caso 21](04-runbook.md#caso-21-o-contêiner-parado-e-iniciado-de-novo-reiniciava-sem-parar)). Desde 2026-12-31 a atualização automática também troca a imagem de um servidor nesse estado, quando há uma nova |
| O build nem rodou | O commit só mudou documentação (`.md`) ou `plugins/`: o `Build and publish` ignora esses caminhos | A aba Actions | Nada: não há imagem nova para buscar |
| Depois de uma atualização a Steam pede login | A pasta da instalação mudou de nome (volumes novos) | `docker volume ls` mostra dois conjuntos de volumes | Voltar a usar a pasta antiga |
| Depois de uma atualização o site responde `Unauthorized` | A imagem nova espera algo do `.env` que o arquivo da máquina não tem | Os logs do contêiner | Acertar o `.env` à mão ([Primeira configuração](02-primeira-configuracao.md)) |
| Um pull request de um desconhecido mexe em `deploy/docker-compose.yml` | Pode ser uma melhoria; pode ser uma tentativa de montar uma pasta ou abrir uma porta na máquina | Ler o arquivo inteiro do PR | **Ler antes de aceitar**, e de novo antes de copiar a mudança para o Compose de uma máquina. Desde 2026-12-31 o arquivo daqui não chega sozinho à máquina do projeto; o que entra na imagem continua chegando, em até meia hora |

## ✅ Autoavaliação

1. Por que a máquina **busca** a imagem, em vez de o GitHub entrar nela por SSH?
   <details><summary>Resposta</summary>Porque a máquina fica numa rede doméstica e não deve aceitar conexões de fora. Quem liga é ela: nenhuma porta é aberta e nenhuma chave SSH da máquina fica guardada no GitHub.</details>

2. A partida acabou há 20 segundos e a fila ainda está saindo. O servidor é recriado?
   <details><summary>Resposta</summary>Não. O jogo já fechou, mas o <code>ffmpeg</code> do envio ainda está rodando, e o servidor conta como "no ar" enquanto houver um <code>hl2_linux</code> <strong>ou</strong> um <code>ffmpeg</code> no contêiner. Ele é pulado, e uma execução seguinte tenta de novo. Recriar ali cortaria o fim da partida para o público.</details>

3. Onde ficam os segredos da transmissão, e o que a atualização faz com eles?
   <details><summary>Resposta</summary>A chave de transmissão de cada servidor fica nos arquivos <code>.env</code>, na pasta da instalação, na máquina. As chaves do canal do YouTube ficam no site, não na máquina. A atualização não altera os <code>.env</code>: troca a imagem e recria os contêineres. Para buscar a imagem não é preciso chave: ela é pública.</details>

4. Por que o runner deste repositório foi tirado da máquina, se havia duas travas?
   <details><summary>Resposta</summary>Porque o repositório é público: qualquer pessoa pode abrir um pull request com um workflow que peça o runner. A aprovação para colaboradores externos só garantia que a decisão chegasse ao dono (um clique sem ler bastava), e o ambiente <code>homelab</code> só protegia o job que o declarava, não o runner. As travas reduziam o risco, mas o runner continuava sendo de um repositório público.</details>

5. Cite duas diferenças entre o <code>update.sh</code> antigo e o arranjo de hoje diante de um servidor no ar e de uma imagem nova.
   <details><summary>Resposta</summary>Diante de um servidor no ar, o antigo esperava dentro do job, perguntando a cada 60 s por até 12 horas; o de hoje nunca espera: pula o servidor e a execução seguinte tenta de novo. Diante de uma imagem nova, o antigo começava logo depois do build; o de hoje pode levar até meia hora para notar.</details>

6. De onde vem o <code>docker-compose.yml</code> que a máquina usa, e por que isso foi um ponto de atenção?
   <details><summary>Resposta</summary>Desde 2026-12-31, da configuração da própria máquina, que mora num repositório privado: o arquivo deste repositório é o exemplo para outra máquina, e uma mudança nele tem de ser copiada à mão. Até esse dia ele era baixado daqui, do commit de que a imagem foi construída (gravado no rótulo <code>org.opencontainers.image.revision</code>). Um Compose decide o que o contêiner enxerga da máquina, e assim o que entrava na <code>main</code> decidia também isso. O que a <code>main</code> ainda decide é o programa: a imagem <code>latest</code> é construída dela. A proteção da branch <code>main</code> e a leitura de cada pull request que toca em <code>deploy/</code> ou no <code>Dockerfile</code> são o que segura isso.</details>

7. Por que renomear a pasta da instalação é perigoso?
   <details><summary>Resposta</summary>O Compose usa o nome da pasta para dar nome aos volumes. Com outro nome, ele cria volumes novos e vazios: o contêiner sobe sem o login da Steam e sem o jogo.</details>

8. O que do arranjo de hoje foi visto funcionar, e o que não foi?
   <details><summary>Resposta</summary>Em 2026-12-25 o conjunto rodou de ponta a ponta. Começado à mão antes do merge do pull request #10, achou a imagem igual e não mexeu no servidor. Depois do merge, baixou a imagem nova, trocou o Compose pelo do commit dela, recriou o <code>servidor-1</code>, que estava fora do ar, na revisão <code>651a247</code>, e apagou a imagem antiga. Mais tarde, uma execução agendada rodou sozinha e achou tudo em dia. Uma transmissão de verdade foi feita com essa imagem. Na noite desse dia, com uma transmissão no ar, a automação não trocou o contêiner e deixou para uma execução seguinte. Não visto: a máquina desligada na hora da atualização. O arranjo de 2026-12-31 (o Compose escrito pela configuração da máquina, o temporizador e o servidor que reinicia sem parar) foi testado num contêiner descartável e não foi visto na máquina.</details>

📚 [Runners auto-hospedados (GitHub)](https://docs.github.com/pt/actions/hosting-your-own-runners) · [Aprovação de workflows de forks (GitHub)](https://docs.github.com/pt/actions/managing-workflow-runs/approving-workflow-runs-from-public-forks) · [Rótulos de imagem OCI](https://github.com/opencontainers/image-spec/blob/main/annotations.md)
