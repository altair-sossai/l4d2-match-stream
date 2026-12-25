# Deploy por pipeline

[← Pipelines](05-pipelines.md) · [Início](../README.md) · Próximo: [O que foi testado →](../05-testes/01-o-que-foi-testado.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** quando uma imagem nova é publicada a partir da `main`, um terceiro workflow, que roda **dentro da própria máquina de transmissão**, começa sozinho, baixa a imagem e recria cada servidor, um por um, **esperando a transmissão terminar** quando há uma no ar; os arquivos `.env`, com os segredos, nunca saem da máquina.

Referências no repositório: [`.github/workflows/deploy.yml`](../../.github/workflows/deploy.yml), [`deploy/update.sh`](../../deploy/update.sh), [`deploy/github-runner.service`](../../deploy/github-runner.service) e [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml).

> ⚠️ **O que foi e o que não foi testado (2026-12-24).** O runner (versão 2.339.1) foi registrado na máquina e apareceu online no GitHub. O script `deploy/update.sh` foi rodado **à mão** na máquina: esperou duas vezes por uma transmissão (simulada) e depois recriou o servidor com a imagem publicada. **O workflow rodou pela primeira vez no fim desse dia, com sucesso**: depois do merge de `feature/game-in-container` na `main` (pull request #1), o **Build and publish** publicou a imagem e o **Deploy to the homelab** começou sozinho; a máquina baixou a imagem e recriou o contêiner. **O que ainda não foi visto:** um deploy que encontra uma transmissão no ar e espera por ela (isso só foi visto com o script à mão, e com a transmissão simulada). O que esta página diz sobre os outros caminhos do workflow vem da leitura do arquivo.
>
> **Deploy automático, desde 2026-12-24.** A primeira versão pedia a aprovação de uma pessoa a cada deploy. Nesse dia o dono do repositório escolheu o deploy automático, e o revisor obrigatório foi tirado do ambiente `homelab`. O arquivo do workflow não mudou. O que isso troca na segurança está em [Sem aprovação a cada deploy](#sem-aprovação-a-cada-deploy-a-escolha-de-2026-12-24).

## O problema

Até 2026-12-23, publicar uma versão terminava no registry. A imagem nova ficava no GHCR (*GitHub Container Registry*) esperando, e levar a mudança para a máquina era trabalho manual, por SSH:

```bash
docker compose pull servidor-1
docker compose up -d servidor-1
```

Três coisas incomodavam nesse caminho:

| Incômodo | Por quê |
|---|---|
| Alguém precisa lembrar | A `main` fica verde e a máquina continua com o código antigo, sem ninguém notar |
| Recriar o contêiner **corta a transmissão** | Era preciso olhar, à mão, se havia partida no ar antes de rodar o `up -d` |
| O `docker-compose.yml` não está na imagem | Uma mudança nele exigia copiar o arquivo para a máquina, outro passo fácil de esquecer |

O que se quer: a mudança chega sozinha e **nunca no meio de uma transmissão**. Ninguém precisa dar o "pode ir" a cada vez, mas tem de ser possível voltar a exigir isso.

## As opções pesadas

A dificuldade de fundo é de rede. A máquina de transmissão fica numa rede doméstica: ela **alcança** a internet, mas a internet **não a alcança**. O GitHub não tem como "entrar" nela. Quatro caminhos foram considerados:

| Opção | Como funcionaria | A favor | Contra |
|---|---|---|---|
| **Runner do GitHub Actions na própria máquina** (*self-hosted runner*) — **a escolhida** | Um programa do GitHub roda na máquina, liga **para fora** e fica perguntando "há trabalho?". Quando há, executa os passos ali mesmo | Nenhuma porta aberta para a internet. O deploy fica no mesmo lugar que o build (a aba Actions), com log e histórico, e com a opção de exigir uma aprovação. Os segredos não saem da máquina | Um runner numa máquina sua, ligado a um **repositório público**, é um risco que precisa de cuidado ([seção própria](#o-risco-um-runner-seu-num-repositório-público)) |
| **Agente do Azure DevOps** na máquina | A mesma ideia, com a ferramenta de outra plataforma | Também liga para fora | O código e o build estão no GitHub. Seria uma segunda plataforma só para o último passo, com outro login, outro lugar para olhar e uma ponte entre as duas |
| **Atualizador que puxa** (*pull-based*): algo na máquina que confere o registry de tempos em tempos e recria o contêiner quando a imagem muda | Um serviço ou um agendamento na máquina | Nada do GitHub roda na máquina | Sem registro central do que foi feito e sem a opção de exigir uma aprovação. Recria o contêiner na hora em que nota a imagem, e ensinar a ele "espere a transmissão acabar" é reescrever este script de outro jeito. E não leva o `docker-compose.yml` |
| **SSH a partir do GitHub**: um runner do próprio GitHub entra na máquina por SSH e roda os comandos | Um passo `ssh` no workflow | O runner é descartável, do GitHub | Exige a máquina **alcançável da internet** (porta aberta ou túnel) e uma **chave SSH da máquina guardada no GitHub**. É a opção que mais expõe a máquina |

O raciocínio, em uma frase: a máquina não deve aceitar conexões de fora, e o deploy deve ficar à vista, no mesmo lugar que o build, com a possibilidade de pôr uma pessoa no meio; o runner próprio é a única das quatro que atende as duas coisas sem acrescentar outra plataforma. O preço é o risco tratado mais abaixo.

> 💡 **Analogia.** Pense numa farmácia de bairro que recebe remédios de uma distribuidora. Na opção do SSH, a distribuidora teria a chave da porta dos fundos. Na opção escolhida, é o **funcionário da farmácia** que liga para a distribuidora de tempos em tempos ("tem entrega para mim?"), busca a caixa e guarda no estoque, depois de o gerente assinar o pedido. A analogia deixa de valer num ponto: o funcionário, aqui, executa **qualquer** instrução que venha escrita no pedido. Por isso importa tanto quem pode escrever pedidos.

### Os conceitos novos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Runner auto-hospedado** (*self-hosted runner*) | O programa do GitHub Actions instalado numa máquina sua, em vez de numa máquina virtual do GitHub | Instalado na máquina de transmissão, em `~/actions-runner` |
| **Etiqueta** (*label*) | Um nome que o runner recebe ao ser registrado. Um job escolhe o runner pelas etiquetas | `homelab`. O job pede `runs-on: [self-hosted, homelab]` |
| **Ambiente** (*environment*) | Um conjunto de regras de proteção do repositório, com nome. Um job que usa um ambiente só começa quando as regras são atendidas | `homelab`: só aceita a branch `main`. Não exige aprovação (o revisor obrigatório foi tirado em 2026-12-24) |
| **`workflow_run`** | Gatilho que dispara um workflow quando **outro** workflow termina | O deploy dispara quando o `Build and publish` termina |
| **Serviço de usuário** (`systemctl --user`) | Um serviço do `systemd` que pertence a um usuário comum e roda com as permissões dele, sem `root` | É como o runner fica de pé |
| **Linger** | Opção que mantém os serviços de um usuário rodando sem ele estar logado, e os inicia com a máquina | Sem ela o runner pararia quando a sessão SSH fechasse |

## Como funciona

```mermaid
sequenceDiagram
    actor D as Você
    participant R as Repositório (main)
    participant A as GitHub Actions
    participant G as GHCR
    participant U as Runner (na máquina)
    participant C as Contêineres

    D->>R: git push (ou merge)
    R->>A: Build and publish
    A->>G: imagem latest nova
    A->>A: "Deploy to the homelab" entra na fila
    Note over A: ambiente homelab, que só aceita a main<br/>ninguém precisa aprovar
    U->>A: há trabalho? (a conexão sai da máquina)
    A-->>U: o job deploy
    U->>U: checkout, login no GHCR
    U->>U: deploy/update.sh
    U->>G: docker compose pull
    loop para cada servidor rodando
        U->>C: está no ar? (hl2_linux ou ffmpeg)
        Note over U,C: se está, espera 60 s e pergunta de novo
        U->>C: docker compose up -d servidor-N
    end
    U->>U: apaga as imagens antigas, logout
```

### O workflow: `deploy.yml`

```yaml
name: Deploy to the homelab

on:
  workflow_run:
    workflows: [Build and publish]
    types: [completed]
    branches: [main]
  workflow_dispatch:

permissions:
  contents: read
  packages: read

concurrency:
  group: deploy-homelab
  cancel-in-progress: false

jobs:
  deploy:
    if: github.event_name == 'workflow_dispatch' || (github.event.workflow_run.conclusion == 'success' && github.event.workflow_run.event == 'push')
    runs-on: [self-hosted, homelab]
    environment: homelab
    timeout-minutes: 720
    steps:
      - uses: actions/checkout@v4
        with:
          persist-credentials: false
      - run: echo "DOCKER_CONFIG=$RUNNER_TEMP/docker" >> "$GITHUB_ENV"
      - run: echo "$REGISTRY_TOKEN" | docker login ghcr.io --username "$REGISTRY_USER" --password-stdin
        env:
          REGISTRY_TOKEN: ${{ secrets.GITHUB_TOKEN }}
          REGISTRY_USER: ${{ github.actor }}
      - run: deploy/update.sh
      - if: always()
        run: docker logout ghcr.io
```

| Trecho | O que faz | Por quê |
|---|---|---|
| `workflow_run` ... `[Build and publish]`, `completed`, `branches: [main]` | Dispara quando o `Build and publish` **termina** numa execução da `main` | O deploy só faz sentido depois de a imagem existir |
| `workflow_dispatch` | Permite rodar à mão, pelo botão **Run workflow** da aba Actions | Para refazer um deploy, ou para aplicar uma mudança só de `docker-compose.yml` sem esperar outro build |
| `permissions: contents: read, packages: read` | O `GITHUB_TOKEN` desta execução só **lê** o código e os pacotes | O deploy não precisa escrever nada no GitHub. É o menor privilégio possível |
| `concurrency: deploy-homelab`, `cancel-in-progress: false` | Só um deploy por vez; o segundo **espera** o primeiro, em vez de cancelá-lo | Um deploy pode estar no meio de recriar um contêiner. Cancelar ali deixaria a máquina pela metade |
| `if: ... conclusion == 'success' && ... event == 'push'` | O job só roda se o build **passou** e foi disparado por um **push** | `workflow_run` dispara também quando o build falha e quando ele rodou por causa de um pull request. Nos dois casos não há imagem nova para instalar |
| `runs-on: [self-hosted, homelab]` | Só um runner próprio **com a etiqueta `homelab`** pega o job | É o que leva o job para a máquina certa |
| `environment: homelab` | O job roda **no ambiente** `homelab`: o GitHub confere as regras do ambiente antes de começar | O ambiente só aceita a `main`. Desde 2026-12-24 ele não tem revisor: o job começa sozinho. Com um revisor, o job ficaria esperando a aprovação |
| `timeout-minutes: 720` | O job pode durar até **12 horas** | Ele pode ficar esperando uma transmissão acabar. O padrão do GitHub (6 horas) cortaria uma noite longa de jogos |
| `actions/checkout@v4` | Baixa o repositório para a pasta de trabalho do runner | É de onde saem o `update.sh` e o `docker-compose.yml` |
| `persist-credentials: false` | O checkout **não deixa** o `GITHUB_TOKEN` gravado na configuração do git da pasta de trabalho | Por padrão ele fica lá até o fim do job, para os passos seguintes poderem dar `git push`. Este job não usa o git depois do checkout, e a pasta fica numa máquina de casa, entre uma execução e outra. De 2026-12-24 |
| `DOCKER_CONFIG=$RUNNER_TEMP/docker` | Faz o Docker guardar o login numa pasta **temporária desta execução** | O login no GHCR não fica gravado na pasta do usuário, nem se mistura com um login que já exista lá |
| `docker login ghcr.io ... --password-stdin` | Entra no GHCR com o `GITHUB_TOKEN` | Para o `pull` funcionar mesmo que o pacote da imagem não seja público. A senha vai pela entrada padrão, e não na linha de comando |
| `env:` com `REGISTRY_TOKEN` e `REGISTRY_USER` | Entrega o token e o usuário ao passo como **variáveis de ambiente**; o comando os lê com `$REGISTRY_TOKEN` e `$REGISTRY_USER` | Até 2026-12-24 o comando trazia `${{ secrets.GITHUB_TOKEN }}` e `${{ github.actor }}` dentro do próprio texto. O GitHub troca essas expressões **antes** de entregar o script ao shell: o token ia escrito no arquivo de script que o runner grava em disco, e um valor com aspas ou `$` seria lido pelo shell como código. Pela variável, o texto do script é sempre o mesmo e o shell só expande o valor |
| `deploy/update.sh` | Faz o deploy | Próxima seção |
| `if: always()` + `docker logout ghcr.io` | Sai do GHCR **mesmo que o passo anterior tenha falhado** | A credencial não fica para trás |

Quando o job **não** roda, de propósito:

| Situação | O deploy roda? |
|---|---|
| Push na `main` que muda o programa; build verde | Sim, sozinho |
| Push na `main`; build **vermelho** | Não (`conclusion` não é `success`) |
| Pull request (o build roda para testar) | Não (`event` não é `push`) |
| Push só de documentação (`.md`) ou só de `plugins/` | Não: o `Build and publish` nem roda para esses commits |
| Push de uma tag `v*` | Não: o filtro `branches: [main]` do gatilho não casa com uma tag (leitura do arquivo) |
| **Run workflow**, à mão | Sim, também sem aprovação |

> ⚠️ **Atenção.** O gatilho `workflow_run` só vale para o arquivo que está na branch padrão do repositório. Enquanto o `deploy.yml` existir só em outra branch, ele não dispara, por mais que o build rode. Por isso o workflow **só começou a funcionar depois de chegar à `main`**: a primeira execução foi a do merge de 2026-12-24.

### O script: `update.sh`

```bash
#!/bin/bash
# Brings the servers that are running on this machine to the image that was just published.
# A server that is on air is left alone until its broadcast ends.
set -euo pipefail

source="$(cd "$(dirname "$0")" && pwd)"                                              # (1)
directory="${STREAM_DIRECTORY:-$HOME/l4d2-match-stream}"                             # (2)
image_source="org.opencontainers.image.source=https://github.com/<owner>/l4d2-match-stream"
wait_seconds=60

if [ ! -d "$directory" ]; then                                                      # (3)
    echo "The folder $directory does not exist on this machine."
    exit 1
fi

cp "$source/docker-compose.yml" "$directory/docker-compose.yml"                      # (4)

cd "$directory"

docker compose pull                                                                  # (5)

for service in $(docker compose ps --status running --services); do                 # (6)
    while docker compose exec -T "$service" sh -c "pgrep -x hl2_linux > /dev/null || pgrep -x ffmpeg > /dev/null"; do   # (7)
        echo "$service is on air. Waiting for the broadcast to end."
        sleep "$wait_seconds"
    done

    docker compose up -d "$service"                                                  # (8)
done

docker image prune --force --filter "label=$image_source"                            # (9)
```

(No arquivo real, `<owner>` é o dono do repositório.)

| # | Trecho | O que faz | Detalhe que importa |
|---|---|---|---|
| — | `set -euo pipefail` | O script para no primeiro erro (`-e`), trata variável inexistente como erro (`-u`) e considera a falha de qualquer comando de um encadeamento (`pipefail`) | Um `pull` que falha interrompe tudo **antes** de qualquer contêiner ser tocado |
| 1 | `source=...` | A pasta onde o próprio script está | No workflow, é a pasta `deploy/` do repositório recém-baixado pelo runner |
| 2 | `directory=...` | A **pasta da instalação** na máquina: a de `STREAM_DIRECTORY`, ou `~/l4d2-match-stream` | É onde ficam o `docker-compose.yml` em uso e os arquivos `.env` |
| 3 | `if [ ! -d ... ]` | Sem a pasta, sai com erro e uma frase clara | O script **não cria** a instalação; só atualiza uma que existe |
| 4 | `cp .../docker-compose.yml` | Copia o Compose do repositório por cima do da máquina | Uma mudança no Compose (como o `stop_grace_period`) passa a chegar junto com a imagem |
| 5 | `docker compose pull` | Baixa a imagem nova de todos os serviços | Baixar não mexe em nenhum contêiner que está rodando |
| 6 | `docker compose ps --status running --services` | A lista dos serviços que **estão rodando** | Um servidor que você parou de propósito **não é ligado** pelo deploy |
| 7 | O `while` | Enquanto houver, dentro do contêiner, um processo chamado `hl2_linux` **ou** `ffmpeg`, avisa e espera 60 s | Veja [como o script sabe que está no ar](#como-o-script-sabe-que-um-servidor-está-no-ar) |
| 8 | `docker compose up -d "$service"` | Recria **aquele** serviço, se a imagem ou a configuração dele mudou | Se nada mudou, o Compose não faz nada. O volume (login da Steam e jogo) não é tocado |
| 9 | `docker image prune --force --filter "label=..."` | Apaga as imagens antigas **deste projeto** que ficaram sem uso | O filtro pelo rótulo `org.opencontainers.image.source` impede que imagens de outros projetos da máquina sejam apagadas |

Os servidores são tratados **um de cada vez, em ordem**. Se o `servidor-1` está no ar, o script fica esperando por ele, e o `servidor-2` só é atualizado depois, mesmo que esteja livre.

### Como o script sabe que um servidor está no ar

O script não pergunta ao programa em que estado ele está. Ele olha os **processos** do contêiner:

```bash
pgrep -x hl2_linux > /dev/null || pgrep -x ffmpeg > /dev/null
```

`pgrep -x` procura um processo com exatamente aquele nome e responde "achei" ou "não achei" pelo código de saída. Cruzando com os estados da sessão ([Diretor da sessão](../03-codigo/07-diretor-da-sessao.md)):

| Estado do programa | `hl2_linux` | `ffmpeg` | O script... |
|---|---|---|---|
| `Idle` (sem partida) | Não | Não | Recria o contêiner |
| `Starting` (o jogo abrindo ou carregando) | Sim | Não | Espera |
| `Live` (transmitindo) | Sim | Sim (captura e, depois de 1 min, envio) | Espera |
| `Draining` (a partida acabou, a fila ainda sai) | Não | Sim (o envio) | **Espera**: o último minuto ainda está indo ao ar |

A linha do `Draining` é a razão de procurar também o `ffmpeg`: só pelo jogo, o script recriaria o contêiner no instante em que a partida acaba, e o público perderia o fim dela.

| Pergunta | Resposta |
|---|---|
| De quanto em quanto tempo ele pergunta? | A cada 60 s (`wait_seconds`) |
| Por quanto tempo espera? | Enquanto o job existir: até 12 horas (`timeout-minutes: 720`). Depois o GitHub encerra o job; o que já foi atualizado fica atualizado |
| E se o contêiner estiver travado e o `exec` falhar? | O comando falha, o `while` entende como "não está no ar" e o contêiner é recriado |
| E se uma partida começar **entre** a pergunta e o `up -d`? | A janela é de instantes, mas existe. O contêiner seria recriado com o jogo abrindo; o programa novo detectaria a partida de novo e recomeçaria (leitura do código, não testado) |

No teste de 2026-12-24, com o script rodado à mão, a saída mostrou duas vezes a linha `... is on air. Waiting for the broadcast to end.` e, quando a transmissão simulada terminou, o servidor foi recriado com a imagem publicada.

### O serviço: `github-runner.service`

```ini
[Unit]
Description=GitHub Actions runner that updates l4d2-match-stream
After=network-online.target

[Service]
WorkingDirectory=%h/actions-runner
ExecStart=%h/actions-runner/run.sh
Restart=always
RestartSec=15
KillMode=process
KillSignal=SIGTERM
TimeoutStopSec=5min

[Install]
WantedBy=default.target
```

| Linha | O que faz |
|---|---|
| `After=network-online.target` | Só inicia depois de a rede estar de pé |
| `%h` | A pasta pessoal do usuário dono do serviço. O arquivo não tem o nome de nenhum usuário escrito |
| `ExecStart=%h/actions-runner/run.sh` | O comando: o `run.sh` que vem com o runner do GitHub |
| `Restart=always` + `RestartSec=15` | Se o runner cair, o `systemd` o inicia de novo depois de 15 s |
| `KillMode=process` | Ao parar o serviço, o sinal vai **só para o processo principal**, e não para todos os filhos. O runner é quem avisa o job em andamento |
| `KillSignal=SIGTERM` + `TimeoutStopSec=5min` | Pede para parar com educação e espera até 5 minutos antes de forçar |
| `WantedBy=default.target` | Num serviço de usuário, é o que o faz iniciar junto com a sessão do usuário (e, com o *linger*, junto com a máquina) |

É um serviço **de usuário**: fica em `~/.config/systemd/user/` e roda com as permissões do usuário, sem `root`.

## O que fica na máquina

| O quê | Onde | O workflow mexe? |
|---|---|---|
| Os arquivos `.env` de cada servidor (o endereço do site e a chave de transmissão do servidor) | Na pasta da instalação | **Não.** Nem lê, nem altera, nem copia |
| O `docker-compose.yml` em uso | Na pasta da instalação | Sim: é substituído pelo do repositório a cada deploy |
| Os volumes (login da Steam, o jogo) | No Docker da máquina | Não |
| O runner e o registro dele | `~/actions-runner` | Não |
| O login no GHCR desta execução | Numa pasta temporária do runner | Criado e apagado na mesma execução |
| A cópia do repositório que o checkout baixa | Na pasta de trabalho do runner | Sim, a cada execução. Desde 2026-12-24 ela fica **sem credencial** (`persist-credentials: false`): o `GITHUB_TOKEN` não é mais gravado na configuração do git dessa pasta |

A chave de transmissão **não é** um segredo do GitHub. Ela existe em um lugar só, o arquivo `.env` na máquina, com permissão de leitura só para o dono (o site guarda apenas o hash dela). As chaves do canal do YouTube nem estão na máquina: desde 2026-12-24 elas ficam no site, criptografadas, e o programa recebe dele só um token de acesso de cerca de uma hora ([Canal do YouTube](03-canal-do-youtube.md)). O único segredo que o workflow usa é o `GITHUB_TOKEN`, que o GitHub cria para cada execução, só com leitura, e que deixa de valer quando ela termina.

> ⚠️ **Atenção: a pasta da instalação.** O script procura a instalação em `~/l4d2-match-stream`, a pasta que a [Primeira configuração](02-primeira-configuracao.md) cria. Se a sua instalação está em outra pasta, **não a renomeie**: diga a pasta ao runner com a variável `STREAM_DIRECTORY`, no ambiente do serviço dele (por exemplo, uma linha `Environment=STREAM_DIRECTORY=%h/<sua-pasta>` na seção `[Service]` da cópia do `github-runner.service` em `~/.config/systemd/user/`), e reinicie o serviço. Isso decorre de como o script lê a variável; **não foi testado**.
>
> Por que não renomear: o Docker Compose dá nome aos volumes a partir do **nome da pasta**. Com a pasta renomeada, o Compose procuraria volumes com outro nome, criaria volumes vazios, e o contêiner subiria **sem o login da Steam e sem o jogo** (os volumes antigos continuariam existindo, sem uso).

> ⚠️ **Atenção: o `.env` não acompanha a imagem.** O deploy troca a imagem, mas o `.env` continua como estava. A imagem com a mudança de 2026-12-24 (as configurações da transmissão no site) espera `Stream__Hub__Key` no `.env` e não lê mais `Stream__Hub__ServerPublicId`, `Stream__Match__*`, `Stream__Broadcast__Delay`, `Stream__Broadcast__Title` nem `Stream__Broadcast__YouTube__*`. Um `.env` antigo com a imagem nova não quebra o contêiner, mas o programa fica **sem chave**: o site recusa a leitura do plano de transmissão e nenhuma partida é transmitida. Antes desse deploy (ou logo depois), gere a chave de transmissão no site e acerte o `.env` à mão ([Primeira configuração](02-primeira-configuracao.md)). Foi o que aconteceu no primeiro deploy, em 2026-12-24: a imagem nova chegou, o contêiner subiu, e o site respondeu `Unauthorized` até a chave ser colada. Essa troca na máquina foi feita pelo dono do projeto na noite do mesmo dia ([O que falta](../06-pontos-de-atencao.md#o-que-falta-para-a-primeira-transmissão)).

## Instalar o runner, passo a passo

Tudo é feito **na máquina de transmissão**, por SSH, com o **usuário que roda os contêineres**. Não é preciso `sudo`, a não ser no último comando.

### 0. Antes de instalar: as duas travas no GitHub

Faça isto **antes** de registrar o runner. São as proteções da [seção de risco](#o-risco-um-runner-seu-num-repositório-público).

| Onde, no repositório | O que deixar |
|---|---|
| **Settings > Actions > General**, em aprovação de workflows de pull requests de forks | `Require approval for all external contributors` |
| **Settings > Environments > New environment** | Um ambiente chamado `homelab` e, em **Deployment branches**, só a `main`. **Required reviewers** fica vazio: é o deploy automático. Para exigir uma aprovação a cada deploy, marque essa opção e escolha você |

**Como conferir.** Em Settings > Environments, o ambiente `homelab` aparece com a regra de branches (só a `main`) e sem revisores.

### 1. Baixar e registrar o runner

```bash
mkdir ~/actions-runner && cd ~/actions-runner
# baixe e descompacte o runner como o GitHub mostra em
# Settings > Actions > Runners > New self-hosted runner (Linux, x64)
./config.sh --url https://github.com/<owner>/l4d2-match-stream --token <token> --name homelab --labels homelab
```

| Parte | O que é |
|---|---|
| A página **New self-hosted runner** | Mostra os comandos de download com a versão atual e o resumo do arquivo para conferir. Copie de lá: a versão muda. Não pule a conferência do resumo: na máquina do projeto, desde a noite de 2026-12-24, o arquivo baixado do runner é conferido contra o resumo que o GitHub publica |
| `--url` | O repositório ao qual o runner pertence. `<owner>` é o dono |
| `--token <token>` | Um token de **registro**, que a mesma página mostra. Vale por pouco tempo e serve só para registrar; não é um segredo de longa duração. Não o cole em documentação |
| `--name homelab` | O nome com que o runner aparece na lista |
| `--labels homelab` | A etiqueta que o workflow pede em `runs-on` |

**Como conferir.** Em Settings > Actions > Runners, o runner `homelab` aparece na lista (ainda *Offline*: ele não está rodando).

### 2. Instalar o serviço de usuário

```bash
mkdir -p ~/.config/systemd/user
cp <repository>/deploy/github-runner.service ~/.config/systemd/user/
systemctl --user enable --now github-runner
```

`<repository>` é a pasta onde o repositório está clonado na máquina (ou copie só esse arquivo com `scp`, como na [Primeira configuração](02-primeira-configuracao.md)). `enable --now` faz as duas coisas: liga o serviço agora e o marca para iniciar sozinho.

**Como conferir.**

```bash
systemctl --user status github-runner
```

Esperado: `active (running)`. E na lista de runners do GitHub, o `homelab` passa a *Idle* (online, sem trabalho). No teste de 2026-12-24 o runner 2.339.1 ficou registrado e online assim.

### 3. Manter o runner de pé sem ninguém logado

```bash
sudo loginctl enable-linger $USER
```

É o **único** comando que pede direitos de administrador, uma vez. Sem ele, os serviços de usuário param quando a última sessão do usuário termina (ao fechar o SSH) e não iniciam quando a máquina liga.

**Como conferir.**

```bash
loginctl show-user $USER --property=Linger
```

Esperado: `Linger=yes`.

### 4. A pasta da instalação

Confira que a pasta que o script vai usar existe e é a que tem os seus `.env` (veja o aviso em [O que fica na máquina](#o-que-fica-na-máquina)):

```bash
ls ~/l4d2-match-stream
```

Esperado: `docker-compose.yml` e os arquivos `servidor-N.env`.

### 5. Um ensaio, à mão

O script pode ser rodado direto, sem o GitHub, a partir de um clone do repositório na máquina:

```bash
<repository>/deploy/update.sh
```

É exatamente o que foi feito no teste de 2026-12-24. Se a imagem do GHCR não for pública, faça antes um `docker login ghcr.io` com um token que leia pacotes.

### Por que o runner não precisa de `root`

| O que o deploy faz | Do que precisa |
|---|---|
| Rodar como serviço | Um serviço **de usuário** (`systemctl --user`) |
| Usar o Docker | O usuário já estar no grupo `docker` (ele já roda os contêineres) |
| Escrever na pasta da instalação | A pasta é do próprio usuário |
| Sobreviver ao logout e ao reinício | *Linger*, ligado uma vez com `sudo` |

> ⚠️ **Atenção.** "Sem `root`" não quer dizer "sem poder". Um usuário que usa o Docker consegue, na prática, o que o `root` consegue na máquina (basta montar o disco num contêiner). O runner tem o mesmo alcance que esse usuário. É mais um motivo para a seção seguinte.

## O risco: um runner seu num repositório público

Esta é a parte que não dá para pular.

Um runner auto-hospedado **executa o que o workflow mandar**, na sua máquina, com o seu usuário. Num repositório **público**, qualquer pessoa da internet pode abrir um *pull request* a partir de uma cópia (*fork*). E um pull request pode **mudar os arquivos de workflow**: nada impede alguém de escrever um workflow com `runs-on: [self-hosted, homelab]` e um passo que roda o que ele quiser.

```mermaid
flowchart TD
    X["Alguém de fora<br/>abre um pull request de um fork"] --> W["O PR traz um workflow com<br/>runs-on: self-hosted, homelab"]
    W --> Q{"O GitHub roda<br/>workflows de forks<br/>sem aprovação?"}
    Q -- "sim" --> BAD["O código dele roda na sua máquina:<br/>lê os .env, usa o Docker, alcança a rede de casa"]
    Q -- "não: espera você aprovar" --> H{"Você leu o PR<br/>antes de aprovar?"}
    H -- "não" --> BAD
    H -- "sim, e recusou" --> OK["Nada roda"]
```

O que estaria ao alcance de um código assim: os arquivos `.env` (a chave de transmissão, com que se pede ao site o acesso ao canal do YouTube), o Docker (e, por ele, a máquina inteira), o volume com o login da Steam e a **rede de casa** em que a máquina está.

As proteções, da mais importante para a menos:

| Proteção | Onde | O que ela segura | O que ela **não** segura |
|---|---|---|---|
| **Aprovação para todo colaborador externo** | Settings > Actions > General: `Require approval for all external contributors` | Nenhum workflow de pull request de fork roda sem você clicar em aprovar | Um clique dado sem ler |
| **Nunca aprovar um PR que você não leu** | Você | Tudo o que a regra acima deixa na sua mão | — É a proteção de verdade. A regra só garante que a decisão chega até você |
| **Só o dono escreve na `main`** | As permissões do repositório | O deploy só instala o que chegou à `main`, e só o dono põe coisas lá | Um merge feito sem ler; a conta do dono comprometida |
| **Ambiente `homelab`, que só aceita a `main`** | Settings > Environments | O job de **deploy** não roda a partir de outra branch | Não pede aprovação: o revisor foi tirado em 2026-12-24 ([abaixo](#sem-aprovação-a-cada-deploy-a-escolha-de-2026-12-24)). E não segura um workflow **diferente**, que não use o ambiente: o ambiente protege o job que o declara, não o runner |
| **`if` do job** (`success` + `push`) | `deploy.yml` | Um build disparado por pull request não leva a deploy | — |
| **Permissões mínimas** (`contents: read`, `packages: read`) | `deploy.yml` | O token da execução não escreve no repositório nem publica pacote | O que o código faz **na máquina** |
| **O checkout não guarda o token** (`persist-credentials: false`, de 2026-12-24) | `deploy.yml` | O `GITHUB_TOKEN` não fica gravado na configuração do git da pasta de trabalho, ao alcance de quem lê essa pasta durante o job | O token continua existindo durante a execução (o passo do `docker login` o recebe); e o risco de um workflow de fora rodar no runner **é o mesmo** |
| **Serviço de usuário, sem `root`** | `github-runner.service` | O runner não é administrador do sistema | O usuário usa o Docker, o que na prática equivale |

> ⚠️ **Atenção.** Ao revisar um pull request de fora, olhe **primeiro** se ele toca em `.github/workflows/`, em `deploy/update.sh` ou em qualquer script que um workflow execute. Uma mudança ali é código que vai rodar na sua máquina. Na dúvida, não aprove a execução: dá para ler e discutir o PR sem rodar nada.

### Sem aprovação a cada deploy: a escolha de 2026-12-24

A primeira versão do deploy tinha um **revisor obrigatório** no ambiente `homelab`: o job ficava parado até uma pessoa abrir a execução e aprovar. Em 2026-12-24 o dono do repositório escolheu o deploy **automático**, e o revisor foi tirado do ambiente. Foi uma escolha consciente, e ela tem um preço.

| | Com revisor (como era) | Automático (como está) |
|---|---|---|
| Quando o deploy começa | Quando alguém aprova | Quando o `Build and publish` da `main` fica verde, ou no **Run workflow** |
| Um segundo olhar antes de a máquina mudar | Sim, a cada deploy | Não: **o que chega à `main` chega à máquina** |
| Esperar o fim da transmissão | Sim | Sim, igual: é o `update.sh` que espera, não a aprovação |
| O que precisa de alguém | Um clique por deploy | Nada |

O que continua protegendo a máquina, sem o revisor:

1. **Quem pode escrever na `main`.** Só o dono do repositório. Como o deploy só instala o que está na `main`, é aí que a decisão passou a morar: o merge **é** o "pode ir".
2. **A regra dos pull requests de forks** (`Require approval for all external contributors`). Ela não mudou e continua sendo a proteção de verdade do runner: nenhum workflow de fora roda sem um clique seu.
3. **A regra de branches do ambiente.** O job de deploy não roda a partir de outra branch.

O que se perdeu: a chance de segurar um deploy depois do merge. Um merge feito por engano vai para a máquina assim que o build passa (respeitando a transmissão no ar). Para parar um deploy que já começou, use **Cancel workflow**.

**Como voltar atrás:** Settings > Environments > `homelab` > **Required reviewers**, marcar e escolher você. O arquivo do workflow não precisa mudar: com um revisor, o job volta a esperar a aprovação.

O workflow rodou pela primeira vez em 2026-12-24, disparado pelo merge do pull request #1, e voltou a rodar no mesmo dia com as imagens seguintes: a da qualidade do vídeo (pull request #3) e, à noite, a da revisão de organização (pull request #6). As proteções desta seção contra um pull request de fora **não foram postas à prova**: vêm da leitura do arquivo.

### A alternativa mais segura

Se o risco parecer alto demais, há um desenho que o tira da mesa: **um repositório privado só para o deploy**.

| | Runner no repositório público (como está) | Runner num repositório privado de deploy |
|---|---|---|
| Quem consegue propor um workflow para o runner | Qualquer pessoa, por pull request (segurado pela aprovação de workflows de forks) | Só quem tem acesso ao repositório privado |
| Onde fica o `deploy.yml` | Junto do código | No repositório privado, disparado por agendamento, à mão ou por um aviso do repositório público |
| Custo | Nenhum a mais | Um segundo repositório para manter, e uma ligação entre os dois |

Essa alternativa **não foi implementada**. A decisão do dono do projeto, em 2026-12-24: o deploy **fica no runner deste repositório público, por enquanto**. O repositório privado continua sendo a recomendação, e não foi feito ([ponto de atenção 22](../06-pontos-de-atencao.md#22-um-runner-próprio-num-repositório-público-com-deploy-automático)).

## Operar no dia a dia

| Quero... | Como |
|---|---|
| Publicar uma mudança do programa | Merge na `main`. Quando o `Build and publish` ficar verde, o `Deploy to the homelab` começa sozinho. Acompanhe pela aba Actions |
| Aplicar só uma mudança de `docker-compose.yml` | Um commit que muda só arquivos de `deploy/` também dispara o build (e o deploy). Ou **Run workflow** no `Deploy to the homelab` |
| Ver se o deploy está esperando uma transmissão | O log do passo `deploy/update.sh` repete `<servidor> is on air. Waiting for the broadcast to end.` a cada minuto |
| Desistir de um deploy que está esperando | **Cancel workflow** na execução. Nada foi recriado ainda para aquele servidor |
| Saber que versão está na máquina | `docker image inspect <imagem>:latest --format '{{index .Config.Labels "org.opencontainers.image.revision"}}'`, como em [Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina) |
| Voltar atrás | O deploy sempre instala a `latest`. Para voltar, reverta o commit na `main` (o deploy instala a versão revertida) ou, numa emergência, fixe `:sha-<commit-anterior>` no Compose **da máquina**, à mão. Lembre que o próximo deploy copia o Compose do repositório por cima |
| Parar o runner | `systemctl --user stop github-runner` |
| Ver o log do runner | `journalctl --user -u github-runner -f` |
| Tirar o runner de vez | `systemctl --user disable --now github-runner`, depois `./config.sh remove --token <token>` em `~/actions-runner`, com um token de remoção da página de runners |

O deploy manual por SSH continua funcionando como sempre ([Pipelines](05-pipelines.md#como-uma-mudança-chega-à-máquina)). O workflow é um atalho, não uma obrigação.

## E se...?

| Sintoma | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| O build ficou verde e o deploy não apareceu | O build rodou por um pull request ou uma tag (ou, num repositório novo, o `deploy.yml` ainda não está na `main`) | A aba Actions não lista `Deploy to the homelab` | Levar o workflow à `main`; para tags, rodar à mão |
| O deploy aparece como *Waiting* e pede **Review deployments** | O ambiente `homelab` voltou a ter um revisor obrigatório | Settings > Environments > `homelab` | Aprovar; ou tirar o revisor, se a ideia é o deploy automático |
| O job fica em *Queued* | O runner está offline | Settings > Actions > Runners mostra *Offline*; `systemctl --user status github-runner` | `systemctl --user start github-runner`; conferir o *linger* |
| `The folder ... does not exist on this machine.` | A instalação está em outra pasta | `ls ~/l4d2-match-stream` | Definir `STREAM_DIRECTORY` (veja o aviso em [O que fica na máquina](#o-que-fica-na-máquina)) |
| O `pull` responde `denied` | O token da execução não lê o pacote da imagem | O log do passo `deploy/update.sh` | Nas configurações do pacote no GitHub, dar acesso de leitura ao repositório, ou tornar o pacote público |
| O log repete `is on air` por horas | Há mesmo uma transmissão; ou sobrou um `ffmpeg` ou um jogo preso no contêiner | `docker compose exec servidor-1 pgrep -a ffmpeg` e os logs do contêiner | Esperar; ou cancelar o deploy e investigar pelo [Runbook](04-runbook.md) |
| Depois do deploy a Steam pede login | A pasta da instalação mudou de nome (volumes novos) | `docker volume ls` mostra dois conjuntos de volumes | Voltar a usar a pasta antiga, apontando `STREAM_DIRECTORY` para ela |
| O deploy rodou e um servidor continuou com a imagem antiga | O servidor estava **parado**: o script só recria os que estão rodando | `docker compose ps -a` | `docker compose up -d servidor-N` à mão |
| A máquina reiniciou e o runner não voltou | *Linger* desligado | `loginctl show-user $USER --property=Linger` | `sudo loginctl enable-linger $USER` |
| Um pull request de um desconhecido pede aprovação para rodar workflows | É o GitHub fazendo o que a trava manda | A página do PR mostra o pedido | **Ler o PR inteiro antes.** Se ele mexe em workflows ou scripts de deploy sem motivo, não aprovar |

## ✅ Autoavaliação

1. Por que o deploy é feito por um runner **dentro** da máquina, e não por SSH a partir do GitHub?
   <details><summary>Resposta</summary>Porque a máquina fica numa rede doméstica e não deve aceitar conexões de fora. O runner liga para fora e busca o trabalho; nenhuma porta é aberta e nenhuma chave SSH da máquina fica guardada no GitHub.</details>

2. A partida acabou há 20 segundos e a fila ainda está saindo. O script recria o contêiner?
   <details><summary>Resposta</summary>Não. O jogo já fechou, mas o <code>ffmpeg</code> do envio ainda está rodando, e o script espera enquanto houver um <code>hl2_linux</code> <strong>ou</strong> um <code>ffmpeg</code> no contêiner. Recriar ali cortaria o fim da partida para o público.</details>

3. Onde ficam os segredos da transmissão, e o que o workflow faz com eles?
   <details><summary>Resposta</summary>A chave de transmissão de cada servidor fica nos arquivos <code>.env</code>, na pasta da instalação, na máquina. As chaves do canal do YouTube ficam no site, não na máquina. O workflow não lê os <code>.env</code>, não os altera e não os copia: só substitui o <code>docker-compose.yml</code>, baixa a imagem e recria os contêineres.</details>

4. Um desconhecido abre um pull request que acrescenta um workflow com <code>runs-on: [self-hosted, homelab]</code>. O que impede o código dele de rodar na sua máquina?
   <details><summary>Resposta</summary>A regra <code>Require approval for all external contributors</code>: o workflow de um fork não roda até você aprovar. E a proteção de verdade vem depois: ler o pull request e não aprovar o que mexe em workflows ou em scripts de deploy sem motivo. O ambiente <code>homelab</code> não ajuda aqui, porque só protege o job que o declara.</details>

5. O build de um pull request ficou verde. Por que isso não dispara um deploy?
   <details><summary>Resposta</summary>Porque o <code>if</code> do job exige que a execução do build tenha sido disparada por um <code>push</code>, e a de um pull request foi disparada por <code>pull_request</code>. Além disso, um build de pull request não publica imagem.</details>

6. Por que renomear a pasta da instalação é perigoso?
   <details><summary>Resposta</summary>O Compose usa o nome da pasta para dar nome aos volumes. Com outro nome, ele cria volumes novos e vazios: o contêiner sobe sem o login da Steam e sem o jogo.</details>

7. O que desta página foi visto funcionar, e o que não foi?
   <details><summary>Resposta</summary>Visto: o runner 2.339.1 registrado e online; o <code>update.sh</code>, rodado à mão, esperando duas vezes por uma transmissão simulada e depois recriando o servidor com a imagem publicada. No fim de 2026-12-24, visto também: o workflow rodando no GitHub pela primeira vez, depois do merge na <code>main</code>, com a máquina baixando a imagem e recriando o contêiner sozinha. Não visto: um deploy do workflow que espera uma transmissão no ar.</details>

8. O deploy não pede mais a aprovação de uma pessoa. O que passou a decidir o que chega à máquina, e como voltar a exigir a aprovação?
   <details><summary>Resposta</summary>O merge na <code>main</code>: o que chega lá chega à máquina, assim que o build passa e a transmissão no ar termina. O que protege é quem pode escrever na <code>main</code> (só o dono), a aprovação de workflows de pull requests de forks e a regra de branches do ambiente. Para voltar: Settings &gt; Environments &gt; <code>homelab</code> &gt; Required reviewers. O arquivo do workflow não muda.</details>

📚 [Runners auto-hospedados (GitHub)](https://docs.github.com/pt/actions/hosting-your-own-runners) · [Ambientes e aprovações (GitHub)](https://docs.github.com/pt/actions/deployment/targeting-different-environments/using-environments-for-deployment) · [Aprovação de workflows de forks (GitHub)](https://docs.github.com/pt/actions/managing-workflow-runs/approving-workflow-runs-from-public-forks) · [`loginctl enable-linger`](https://www.freedesktop.org/software/systemd/man/latest/loginctl.html)
