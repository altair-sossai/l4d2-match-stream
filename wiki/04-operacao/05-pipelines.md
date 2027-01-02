# Pipelines

[← Runbook](04-runbook.md) · [Início](../README.md) · Próximo: [Deploy por pipeline →](06-deploy-por-pipeline.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** dois workflows do GitHub Actions cuidam do repositório: um compila o programa, roda os testes e publica a imagem do contêiner; o outro recompila o plugin e reprova o commit se o `.smx` versionado não for, byte a byte, o resultado do fonte. Fora do GitHub, um pipeline do Azure (`deploy/azure-pipelines.yml`) repete essa conferência quando um `.smx` muda na `main`, e o deploy dos servidores de jogo só começa depois que ela passa. Nenhum dos três toca numa máquina: levar a imagem publicada até a máquina de transmissão é assunto de [Deploy por pipeline](06-deploy-por-pipeline.md).

> 📌 **O que mudou em 2026-12-25.** Havia um terceiro workflow, o `Deploy to the homelab` (`deploy.yml`), que rodava num runner deste repositório instalado na máquina. Ele foi apagado, com o script e o serviço que usava: este repositório é público, e um runner de um repositório público, numa máquina sua, pode ser levado a rodar o código de um pull request de outra pessoa. Hoje é a máquina que busca a imagem, por uma automação que fica fora deste repositório ([o motivo](06-deploy-por-pipeline.md#por-que-o-deploy-saiu-deste-repositório)).

Referências no repositório: [`.github/workflows/build.yml`](../../.github/workflows/build.yml), [`.github/workflows/plugins.yml`](../../.github/workflows/plugins.yml), [`plugins/build.sh`](../../plugins/build.sh), [`plugins/build.ps1`](../../plugins/build.ps1), [`plugins/sourcemod.sh`](../../plugins/sourcemod.sh), [`deploy/azure-pipelines.yml`](../../deploy/azure-pipelines.yml), [`Dockerfile`](../../Dockerfile), [`.dockerignore`](../../.dockerignore) e [`tests/container`](../../tests/container).

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **GitHub Actions** | O serviço do GitHub que roda tarefas automáticas quando algo acontece no repositório | Onde os dois workflows rodam |
| **Workflow** | Um arquivo YAML em `.github/workflows` que descreve quando rodar e o que fazer | `build.yml` e `plugins.yml` |
| **Gatilho** (`on`) | O acontecimento que dispara o workflow | Um push, um pull request, uma tag, um clique |
| **Job** | Um grupo de passos que roda numa máquina limpa | `test`, `image` e `check` |
| **Runner** | A máquina que roda um job. Normalmente é uma máquina virtual que o GitHub empresta | `ubuntu-latest`, descartada no fim. Os dois workflows só usam runners assim. Até 2026-12-25 o workflow de deploy era a exceção: rodava num runner instalado na própria máquina de transmissão |
| **Action** | Um passo pronto, feito por terceiros, usado com `uses:` | `actions/checkout`, `docker/build-push-action` |
| **Registry** | Um servidor que guarda imagens de contêiner | O GHCR (GitHub Container Registry), e opcionalmente o Docker Hub |
| **Tag de imagem** | O rótulo depois dos dois pontos no nome de uma imagem | `latest`, `sha-<commit>`, `<versão>` |
| **`GITHUB_TOKEN`** | Uma credencial temporária que o GitHub cria para cada execução | Com ela o workflow publica no GHCR, sem senha guardada |
| **Variável e segredo** | Valores guardados nas configurações do repositório. A variável é legível; o segredo nunca é mostrado | `DOCKERHUB_USERNAME` (variável) e `DOCKERHUB_TOKEN` (segredo) |
| **Artefato** | Um arquivo que um workflow deixa para download | A pasta do plugin compilado |
| **Build reproduzível** | Uma compilação que, com os mesmos fontes e o mesmo compilador, dá sempre os mesmos bytes | O que permite conferir o `.smx` byte a byte |

## Visão geral

```mermaid
flowchart LR
    subgraph Dev["Seu computador"]
        C["git push"]
    end
    subgraph GH["GitHub Actions"]
        direction TB
        B1["Build and publish<br/>job test: compila e testa"]
        B2["job image: constrói a imagem"]
        P["Plugins<br/>job check: recompila e compara o .smx"]
        B1 --> B2
    end
    subgraph Reg["Registry"]
        G["GHCR<br/>ghcr.io/altair-sossai/l4d2-match-stream"]
        H["Docker Hub<br/>(opcional)"]
    end
    subgraph M["A máquina"]
        D["Automação da própria máquina<br/>(fora deste repositório)<br/>a cada meia hora"]
    end
    C -- "programa, Dockerfile, deploy" --> B1
    C -- "pasta plugins" --> P
    B2 -- "só na main e em tags v*" --> G
    B2 -. "se configurado" .-> H
    G -- "a máquina busca a imagem" --> D
```

| Workflow | Arquivo | Dispara com | O que faz |
|---|---|---|---|
| **Build and publish** | `build.yml` | Pull requests, commits na `main`, tags `v*` e execução manual; ignora mudanças só em `.md` ou em `plugins/` | Compila o programa, roda os testes e constrói a imagem. Na `main` e em tags, publica a imagem |
| **Plugins** | `plugins.yml` | Mudanças em `plugins/` (ou no próprio workflow), em qualquer branch e em pull requests | Compila o plugin com o SourceMod 1.12.0.7260 e falha se o `.smx` versionado não bater com o fonte |
| **Pipeline do Azure** (fora do GitHub Actions) | `deploy/azure-pipelines.yml` | Um `.smx` versionado que muda na `main`; nunca num pull request | Repete a conferência do Plugins, com o mesmo compilador. Não entrega nada: o pipeline dos servidores de jogo, de outro repositório, o escuta e só começa quando ele passa ([a mesma conferência no Azure](#a-mesma-conferência-no-azure-deployazure-pipelinesyml)) |

> 💡 **Analogia.** Os workflows são a inspeção na saída da fábrica: nada vai para a prateleira (o registry) sem passar pelos testes, e a peça que veio na caixa (o `.smx`) é conferida contra o projeto (o `.sp`). A analogia deixa de valer num ponto importante: a fábrica **não entrega** na sua casa. A imagem fica na prateleira até a máquina ir buscar. Quem vai buscar é um funcionário **da casa**, que passa na prateleira a cada meia hora. Ele não trabalha para a fábrica: a automação que atualiza a máquina fica fora deste repositório.

## Build and publish (`build.yml`)

### O que dispara

```yaml
on:
  push:
    branches: [main]
    tags: ['v*']
    paths-ignore: ['**.md', 'plugins/**', 'wiki/**', 'branding/**', 'deploy/*.example']
  pull_request:
    paths-ignore: ['**.md', 'plugins/**', 'wiki/**', 'branding/**', 'deploy/*.example']
  workflow_dispatch:
```

| Acontecimento | Roda? | Publica a imagem? |
|---|---|---|
| Pull request que mexe no programa, no `Dockerfile` ou em `deploy/` | Sim | Não. Constrói só para provar que a imagem ainda se constrói |
| Commit na `main` | Sim | Sim |
| Tag `v*` (por exemplo `v1.2.0`) | Sim | Sim |
| Commit que só muda arquivos `.md` (esta wiki, o README), as imagens de `wiki/`, a pasta `branding/` ou os modelos `deploy/*.example` | Não | — |
| Commit que só muda `plugins/` | Não (é assunto do outro workflow) | — |
| Commit em outro branch, sem pull request | Não | — |
| Execução manual (**Run workflow**, na aba Actions) | Sim | Sim |

O `paths-ignore` só pula a execução quando **todos** os arquivos do commit caem nos padrões ignorados. Um commit que muda o README e o programa roda normalmente.

### Permissões e concorrência

```yaml
permissions:
  contents: read

concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  # Every commit of main keeps its sha image, the one to go back to: only a newer push to a pull request cancels a run.
  cancel-in-progress: ${{ github.event_name == 'pull_request' }}
```

- **`permissions`.** O `GITHUB_TOKEN` nasce só com leitura do código. O job `image` pede, só para si, `packages: write`, que é o que deixa publicar no GHCR. É o menor privilégio possível.
- **`concurrency`.** Duas execuções do mesmo workflow no mesmo branch não rodam juntas. Num pull request, a mais nova cancela a mais velha. Na `main`, numa tag e numa execução manual, não: a que está rodando vai até o fim e a seguinte espera, para que um commit da `main` não fique sem a imagem `sha-` dele, que é a imagem para onde se volta. Dois pushes seguidos na `main` resultam em duas imagens, uma depois da outra. O limite é uma regra do GitHub, não deste arquivo: só uma execução espera a vez em cada grupo, então um terceiro push, com a primeira ainda rodando, toma o lugar da segunda, que é cancelada sem ter começado.

### Job `test`

| Passo | O que faz | Se falhar |
|---|---|---|
| `actions/checkout@v4` | Baixa o código do commit para o runner | — |
| `actions/setup-dotnet@v4`, com `11.0.x` | Instala o SDK do .NET 11 | — |
| `dotnet restore` | Baixa os pacotes NuGet | Pacote indisponível |
| `dotnet build --no-restore --configuration Release` | Compila o programa e os testes | Erro de compilação |
| `dotnet test --no-build --configuration Release` | Roda os testes unitários (370, medidos em 2027-01-02; 359 em 2027-01-01; 350 em 2026-12-31, no código desta revisão; 204 no fim da noite de 2026-12-25, no código da `main`; eram 196 antes das correções da transmissão preta: detector, diretor com substitutos, fila, publicador, requisições do YouTube, cliente do site, estado do jogo, título e descrição, addons e fontes, aviso do vídeo no ar; eram 143 antes do pull request #11, dessa noite) | Um teste vermelho |

O que esses testes cobrem, e o que não cobrem, está em [O que foi testado](../05-testes/01-o-que-foi-testado.md). Eles não abrem o jogo, não capturam tela e não falam com o YouTube.

### Job `image`

`needs: test` faz o job esperar o `test` e **não rodar** se ele falhar. Uma imagem nunca é publicada com teste vermelho.

| Passo | Condição | O que faz |
|---|---|---|
| `actions/checkout@v4` | Sempre | Baixa o código |
| `docker/setup-buildx-action@v3` | Sempre | Prepara o Buildx, o construtor de imagens do Docker que aceita cache externo |
| `docker/login-action@v3` no `ghcr.io` | Fora de pull request | Entra no GHCR como quem disparou a execução, com o `GITHUB_TOKEN` |
| `docker/login-action@v3` no Docker Hub | Fora de pull request **e** com a variável `DOCKERHUB_USERNAME` preenchida | Entra no Docker Hub com o segredo `DOCKERHUB_TOKEN` |
| `docker/metadata-action@v5` | Sempre | Calcula os nomes e as tags da imagem (abaixo) e os rótulos, entre eles o commit de origem |
| `docker/build-push-action@v6` | Sempre constrói; só **envia** fora de pull request | Constrói a imagem a partir do `Dockerfile` da raiz e a envia com as tags calculadas. Usa o cache do GitHub Actions (`type=gha`) para não refazer as camadas que não mudaram |

O que o `Dockerfile` faz, camada por camada, está em [Imagem e scripts](../03-codigo/08-imagem-e-scripts.md). Em resumo: uma etapa compila o programa com o SDK do .NET, e a imagem final é um Ubuntu 24.04 com o runtime do .NET, o `ffmpeg`, a tela virtual, o som, o instalador da Steam e o VirtualGL. O jogo e a conta **não** estão na imagem.

### As tags

```yaml
tags: |
  type=raw,value=latest,enable={{is_default_branch}}
  type=semver,pattern={{version}}
  type=sha,format=short
```

| Regra | Tag gerada | Quando |
|---|---|---|
| `type=raw,value=latest,enable={{is_default_branch}}` | `latest` | Em commits no branch padrão (`main`) |
| `type=semver,pattern={{version}}` | `1.2.0`, a partir da tag `v1.2.0` | Só em pushes de tag |
| `type=sha,format=short` | `sha-<7 primeiros caracteres do commit>`, como `sha-0a1b2c3` (fictício) | Sempre |

O que isso dá, na prática:

| Você faz | Tags publicadas no GHCR |
|---|---|
| Commit na `main` | `latest` e `sha-<commit>` |
| Tag `v1.2.0` | `1.2.0` e `sha-<commit>` |
| Execução manual num branch que não é a `main` | Só `sha-<commit>` |

Para que serve cada uma:

- **`latest`** é o que o [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) pede. "A última da `main` que passou nos testes."
- **`sha-<commit>`** é imutável: aponta sempre para o mesmo código. É a tag para **voltar atrás** (fixe-a no `image:` do Compose) e para saber exatamente o que está rodando.
- **`<versão>`** marca uma versão publicada.

> ⚠️ **Atenção.** Nenhuma tag `v*` foi publicada neste repositório até 2026-12-23, então o caminho das versões **não foi exercitado**. Um detalhe a conferir no primeiro uso: pela configuração padrão da `docker/metadata-action` (`flavor: latest=auto`), uma tag de versão também pode receber o rótulo `latest`. Depois de publicar a primeira `v*`, veja no GHCR para onde a `latest` aponta, sobretudo se a tag foi criada num commit que não é o último da `main`.

> 🧪 **Experimente.** A terceira linha da tabela é um jeito de testar um branch na máquina sem tocar na `latest`: rode o workflow à mão nesse branch, espere a imagem `sha-<commit>` aparecer no GHCR e aponte o `image:` de uma cópia do Compose para ela. Isso decorre do arquivo do workflow; ainda não foi usado neste projeto.

### Docker Hub, opcional

A imagem **sempre** vai para o GHCR. Ela vai também para o Docker Hub, como `<usuario-do-docker-hub>/l4d2-match-stream`, quando o repositório tem as duas configurações:

| Configuração | Tipo | Valor |
|---|---|---|
| `DOCKERHUB_USERNAME` | Variável do repositório | O usuário do Docker Hub |
| `DOCKERHUB_TOKEN` | Segredo do repositório | Um token de acesso dessa conta, com permissão de escrita |

Sem a variável, o passo de login no Docker Hub é pulado e a segunda imagem nem entra na lista (`enable=${{ vars.DOCKERHUB_USERNAME != '' }}`). Não há nada a desligar.

## Plugins (`plugins.yml`)

### Por que conferir o `.smx`

O servidor de jogo não lê o fonte (`.sp`); ele carrega o plugin **compilado** (`.smx`). O repositório versiona os dois. Isso cria um risco clássico: alguém muda o `.sp`, esquece de recompilar, e o `.smx` do commit continua com o comportamento antigo. O servidor rodaria um código que não corresponde ao que está escrito, sem nenhum aviso.

O workflow fecha essa porta: recompila o fonte e exige que o resultado seja **idêntico, byte a byte**, ao `.smx` versionado.

### O que dispara

```yaml
on:
  push:
    paths: ['plugins/**', '.github/workflows/plugins.yml']
  pull_request:
    paths: ['plugins/**', '.github/workflows/plugins.yml']
```

Qualquer push, em qualquer branch, e qualquer pull request que mexa na pasta `plugins/` ou no próprio workflow.

### Os passos do job `check`

| Passo | O que faz |
|---|---|
| `actions/checkout@v4` | Baixa o código |
| **Download SourceMod** | Roda `bash plugins/sourcemod.sh`. O script baixa o pacote `sourcemod-1.12.0-git7260-linux.tar.gz` das versões oficiais do SourceMod no GitHub, confere o **SHA-256** do arquivo contra o valor fixado nele, extrai só a pasta `addons/sourcemod/scripting` (o compilador e os *includes*) para `plugins/.sourcemod`, apaga o pacote e marca o `spcomp64` como executável. É nessa pasta que o `build.sh` procura o compilador quando não o acha na variável `SPCOMP` nem no `PATH`. Esses comandos estavam escritos no próprio workflow; viraram um script para o pipeline do Azure compilar com o mesmo programa |
| **Check that the committed plugin matches its source** | Roda `bash plugins/build.sh --check` |
| `actions/upload-artifact@v4` | Guarda a pasta `plugins/left4dead2` como o artefato `l4d2-match-stream-plugin`, para download na página da execução |

A conferência do SHA-256 garante que o compilador é exatamente o esperado: um arquivo trocado ou corrompido no caminho para o runner faz o passo falhar antes de compilar qualquer coisa.

### O que o `build.sh --check` faz

```mermaid
flowchart TD
    A["Acha o spcomp<br/>(SPCOMP, PATH ou plugins/.sourcemod)"] --> B{"A versão é<br/>1.12.0.7260?"}
    B -- "não" --> X1["Falha: o .smx sairia diferente"]
    B -- "sim" --> C["Copia os .sp, os includes do projeto<br/>e os do SourceMod para uma pasta temporária"]
    C --> D["Passada 1: --syntax-only -E<br/>qualquer aviso vira erro"]
    D -- "erro ou aviso" --> X2["FAILED"]
    D -- "ok" --> E["Passada 2: compila para out/<br/>-z0, data e hora fixas"]
    E --> F{"cmp: o .smx novo é igual<br/>ao versionado?"}
    F -- "não" --> X3["OUTDATED"]
    F -- "sim" --> G{"Todo .smx versionado<br/>tem fonte e está na pasta certa?"}
    G -- "não" --> X4["ORPHAN ou MISPLACED"]
    G -- "sim" --> OK["All 2 committed plugins<br/>match their sources."]
```

As mensagens de reprovação:

| Mensagem | O que quer dizer | O que fazer |
|---|---|---|
| `spcomp is version '...', but the committed plugins are built with 1.12.0.7260.` | O compilador não é o esperado | Usar o SourceMod 1.12.0.7260 |
| `FAILED: <plugin> has errors or warnings` | O fonte não compila limpo | Corrigir o `.sp`. Avisos também reprovam |
| `MISSING: ... is not committed.` | Há um `.sp` sem o `.smx` correspondente | Compilar e versionar o `.smx` |
| `OUTDATED: ... is not the result of compiling the committed source.` | O `.smx` versionado não bate com o fonte | Recompilar com o compilador certo e versionar |
| `ORPHAN: ... has no source in scripting/.` | Há um `.smx` sem fonte | Apagar o `.smx`, ou versionar o `.sp` |
| `MISPLACED: ... belongs in ...` | O `.smx` está na pasta errada (`plugins/` ou `plugins/optional/`) | Mover o arquivo |

### Como a compilação fica reproduzível

Comparar bytes só funciona se compilar duas vezes der o mesmo arquivo. Por padrão não dá: o compilador grava a data e a hora dentro do `.smx`. O script tira cada fonte de variação:

| Fonte de variação | O que o script faz |
|---|---|
| A versão do compilador | Exige a **1.12.0.7260**, lida da primeira linha que o `spcomp` imprime |
| A data e a hora embutidas | Define `__DATE__="reproducible"` e `__TIME__="build"` na linha de comando, no lugar da data e da hora reais |
| A compressão do arquivo | `-z0` grava sem compressão, para o resultado não depender da biblioteca de compressão de cada sistema |
| Os caminhos dos arquivos | Compila numa pasta temporária, com os *includes* em caminhos relativos (`include/` e `sourcemod/`) |

A compilação tem **duas passadas**. A primeira (`--syntax-only -E`) não gera arquivo: só verifica, tratando qualquer aviso como erro. A segunda gera o `.smx`, com `-w201`, que desliga o aviso 201 (redefinição de constante): é o aviso que as definições fixas de `__DATE__` e `__TIME__` provocam, e sem desligá-lo a segunda passada sujaria a saída.

### Por que o compilador **Linux** 1.12.0.7260

O workflow roda num runner Linux, então o `.smx` de referência é sempre o que o `spcomp64` **do pacote Linux** gera. O compilador do Windows, da mesma versão, costuma gerar os mesmos bytes, mas nem sempre: no repositório do site, que usa esta mesma conferência, alguns plugins saíram com 1 ou 2 bytes de diferença quando compilados no Windows. Um byte basta para o `OUTDATED`.

A regra que ficou: **o `.smx` que vai para o commit é o compilado pelo `spcomp64` do Linux**, na versão 1.12.0.7260. Num computador com Windows, isso se faz pelo WSL. O número da versão não é arbitrário: é a versão do SourceMod fixada no [`plugins/sourcemod.sh`](../../plugins/sourcemod.sh), com o SHA-256 do pacote.

Para compilar e conferir no seu computador, com o caminho do compilador na variável `SPCOMP`:

```bash
SPCOMP=<pasta-do-sourcemod>/addons/sourcemod/scripting/spcomp64 bash plugins/build.sh
SPCOMP=<pasta-do-sourcemod>/addons/sourcemod/scripting/spcomp64 bash plugins/build.sh --check
```

O primeiro compila e grava o `.smx` em `plugins/left4dead2/addons/sourcemod/plugins`. O segundo é exatamente o que o workflow roda: a resposta esperada é `All 2 committed plugins match their sources.` Sem `SPCOMP`, o script procura o compilador no `PATH` e em `plugins/.sourcemod`, uma pasta ignorada pelo git onde você pode descompactar o SourceMod, ou deixar que o `bash plugins/sourcemod.sh` o baixe e confira (no Linux ou no WSL). No Windows existe o equivalente [`plugins/build.ps1`](../../plugins/build.ps1) (com `-Check`), útil para compilar durante o desenvolvimento; para o commit, vale a regra acima.

Os fundamentos do SourceMod e do `spcomp` estão em [SourceMod e SourcePawn](../02-fundamentos/07-sourcemod-e-sourcepawn.md).

### A mesma conferência no Azure (`deploy/azure-pipelines.yml`)

O workflow Plugins **avisa**: um commit com um `.smx` que não bate com o fonte fica vermelho no GitHub, mas continua na `main`. Quem leva os plugins aos servidores de jogo é o pipeline de outro repositório, o `l4d2-zone-server`, e ele escuta um pipeline do Azure que mora aqui, em [`deploy/azure-pipelines.yml`](../../deploy/azure-pipelines.yml). Esse pipeline roda a mesma conferência, com o mesmo compilador:

```yaml
# The game servers take the plugins of this repository, and their own deploy listens to this pipeline: it starts when a
# run here passes and takes the commit of that run. A plugin has the whole game server and a .smx cannot be read in a
# review, so a run only passes when every committed .smx is what the committed source compiles to.
trigger:
  branches:
    include:
      - main
  paths:
    include:
      - plugins/left4dead2/addons/sourcemod/plugins

pr: none

pool:
  vmImage: "ubuntu-latest"

steps:
  - checkout: self
    fetchDepth: 1

  - script: bash plugins/sourcemod.sh
    displayName: "📥 Download SourceMod"

  - script: bash plugins/build.sh --check
    displayName: "🎥 Check that the committed plugins match their sources before the game servers take them"
```

| Trecho | O que faz |
|---|---|
| `trigger` | Roda quando um `.smx` versionado muda na `main`. Uma mudança só no fonte, no `.cfg` ou nos scripts de compilação não o dispara |
| `pr: none` | Nunca roda num pull request |
| `checkout: self`, `fetchDepth: 1` | Baixa o commit, sem o histórico |
| `bash plugins/sourcemod.sh` | Baixa e confere o compilador, como no workflow Plugins |
| `bash plugins/build.sh --check` | Recompila e compara. Com qualquer diferença, a execução falha |

O pipeline do `l4d2-zone-server` começa quando uma execução daqui **passa**, e tira os plugins **do commit da última execução daqui que passou**, não do que a `main` tiver na hora. Uma execução que falha não dispara nada, e os servidores de jogo ficam com os plugins do último commit conferido. O motivo está no comentário do arquivo: um plugin tem o servidor de jogo inteiro nas mãos, e um `.smx` não se lê numa revisão de código. A conferência prova que o que vai para o servidor é o que o fonte revisado compila.

Antes, este pipeline não tinha nada para construir (só existia para o outro escutá-lo) e o `l4d2-zone-server` baixava a ponta da `main`: um `.smx` diferente do fonte chegaria aos servidores, mesmo com o workflow Plugins vermelho.

> 🧪 **O que foi visto.** A conferência foi rodada à mão, num disco Linux, com os dois scripts: passa com o repositório como está, e falha com um `.smx` alterado e com um `.smx` sem fonte. O pipeline do Azure, com estes passos, **ainda não rodou**, e a entrega a partir do commit da execução também não foi vista.

## Como uma mudança chega à máquina

Há dois caminhos, e os dois continuam valendo. Nenhum deles é um workflow deste repositório:

| Caminho | Quem faz | Quando usar |
|---|---|---|
| **Sozinha** | A própria máquina. Um temporizador dela roda, a cada meia hora, um script que busca a imagem e recria cada servidor que não está no ar. Até 2026-12-31 quem começava era um job agendado de um repositório privado do dono do projeto, e o script buscava também o Compose do mesmo commit; desde então a máquina usa um Compose próprio | O dia a dia. Explicado em [Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem) |
| **À mão, por SSH** | Você, com `docker compose pull` e `up -d` | Numa máquina sem essa automação, numa emergência, para não esperar a meia hora, ou para instalar uma imagem que não é a `latest` |

Até 2026-12-25 o primeiro caminho era um workflow deste repositório, o `Deploy to the homelab`. Ele rodou pela primeira vez em 2026-12-24, quando `feature/game-in-container` chegou à `main` (pull request #1), e foi apagado em 2026-12-25 ([a história](06-deploy-por-pipeline.md#como-era-até-2026-12-25-o-runner-neste-repositório)). O arranjo de hoje rodou de ponta a ponta em 2026-12-25: depois do merge do pull request #10, a máquina buscou a imagem da revisão `651a247` e recriou o servidor, que estava fora do ar. Na noite desse dia, com uma transmissão no ar, a atualização não trocou o contêiner e deixou para uma execução seguinte ([o que foi testado](06-deploy-por-pipeline.md#o-que-foi-e-o-que-não-foi-testado)). O resto desta seção descreve o caminho manual, que é também o que a automação faz.

```mermaid
sequenceDiagram
    actor D as Você
    participant R as Repositório (main)
    participant A as GitHub Actions
    participant G as GHCR
    participant M as A máquina
    D->>R: git push (ou merge do pull request)
    R->>A: dispara Build and publish
    A->>A: job test
    A->>A: job image
    A->>G: envia as tags latest e sha do commit
    Note over G,M: a máquina continua com a imagem antiga
    D->>M: docker compose pull servidor-1
    M->>G: baixa a latest nova
    D->>M: docker compose up -d servidor-1
    Note over M: o contêiner é recriado com a imagem nova.<br/>O login da Steam e o jogo ficam no volume
```

O caminho depende do que mudou:

| O que mudou | Workflow | Como chega ao destino |
|---|---|---|
| O programa (`src/`), o `Dockerfile` ou os arquivos de `deploy/docker/` (entrada do contêiner, `stream-game`, `appsettings.json` da imagem) | Build and publish | Imagem nova no GHCR; na máquina, `docker compose pull` e `docker compose up -d` |
| `deploy/docker-compose.yml` | Build and publish roda, mas o arquivo **não está na imagem** | Desde 2026-12-31 não chega sozinho: a máquina do projeto usa um Compose próprio, e a mudança tem de ser copiada à mão para o repositório privado que o escreve (até esse dia, a automação baixava o arquivo do commit de que a imagem foi construída). Em outra máquina: copiar o arquivo e rodar `up -d` |
| `deploy/server.env.example` | Nenhum: `deploy/*.example` está no `paths-ignore` do Build and publish | É só um modelo. Os arquivos `.env` de verdade ficam na máquina e **nenhum workflow mexe neles**: uma variável nova precisa ser acrescentada à mão em cada `.env`. Foi o caso em 2026-12-24: `Stream__Hub__Key` entrou e as variáveis da partida, do título, do atraso e do YouTube saíram, porque passaram para o site |
| `deploy/server.settings.env.example` (2026-12-25) | Nenhum, pelo mesmo motivo | Também é só um modelo: o do segundo arquivo de cada servidor, sem segredo, com os addons, o texto da HUD do vídeo, o tamanho da fonte do chat e os comandos de início que ele pede. Nenhum workflow daqui mexe no arquivo de verdade ([Addons e fontes](../03-codigo/13-addons-e-fontes.md#o-segundo-arquivo-de-configurações)) |
| Os plugins (`plugins/`) | Plugins, no GitHub, e o pipeline do Azure, quando um `.smx` muda na `main` (os dois só conferem os `.smx`; nenhum constrói imagem nem faz deploy) | Desde 2026-12-24, o pipeline do repositório `l4d2-zone-server` tem um passo que instala os `.smx` deste repositório (o `l4d2_stream_camera` e, desde 2026-12-30, o `l4d2_stream_hud`). Ele os tirava da ponta da `main`; agora os tira do commit da última execução do pipeline do Azure daqui que passou na conferência ([a mesma conferência no Azure](#a-mesma-conferência-no-azure-deployazure-pipelinesyml)). Uma mudança num plugin só chega aos servidores de jogo quando **aquele** pipeline roda de novo: num push na branch padrão dele, numa *release* do site ou numa execução manual. À mão: copiar `plugins/left4dead2` (o artefato do workflow traz a mesma pasta). **Esse passo era manual até 2026-12-25** (o plugin `1.5.2` só chegou aos servidores porque o pipeline foi começado à mão logo depois do merge) **e deixou de ser em 2026-12-26**: o `deploy/azure-pipelines.yml` deste repositório roda quando um `.smx` versionado muda na `main` (o gatilho é a pasta `plugins/left4dead2/addons/sourcemod/plugins`: uma mudança só no fonte, no `.cfg` ou nos scripts de compilação não o dispara), e aquele pipeline o escuta. Só uma execução que passou o dispara: um `.smx` que não é o resultado do fonte não chega aos servidores. Uma partida em andamento fica com o plugin antigo até o modo de partida ser carregado de novo, e a versão que o servidor carregou se confere com `sm plugins list`, no console dele. O disparo foi visto com uma execução manual do pipeline novo, quando ele ainda não conferia nada; por um commit de verdade em `plugins/`, ainda não, e com a conferência o pipeline ainda não rodou ([o passo a passo](../03-codigo/09-plugin-stream-camera.md#compilar-e-instalar)) |
| Só documentação (`.md`, `wiki/`) ou `branding/` | Nenhum | — |

**Na máquina**, fora de partidas:

```bash
docker compose pull servidor-1
docker compose up -d servidor-1
docker image inspect ghcr.io/altair-sossai/l4d2-match-stream:latest --format '{{index .Config.Labels "org.opencontainers.image.revision"}}'
```

O terceiro comando imprime o commit de que a imagem foi construída. Compare com o commit da `main`: é a prova de que a máquina está com o código que você pensa.

**Para voltar atrás**, troque `:latest` por `:sha-<commit-anterior>` no `image:` do Compose da máquina e rode `up -d`.

> ⚠️ **Atenção.** A `latest` só tem o que já chegou à `main` e passou no workflow. Código que existe só no seu computador não está em imagem nenhuma. Foi por isso que o teste ponta a ponta de 2026-12-23 usou uma imagem construída localmente, do código daquele momento.

Se o `pull` responder `denied` ou `unauthorized`, o pacote da imagem no GHCR não está público para aquela máquina. Há dois caminhos: tornar o pacote público nas configurações dele, no GitHub, ou entrar no registry a partir da máquina (`docker login ghcr.io`) com um token que tenha permissão de leitura de pacotes. A imagem deste projeto é pública: a máquina a baixa sem chave.

## Construir a imagem localmente, antes de publicar

### O programa

```bash
dotnet build
dotnet test
```

São os mesmos passos do job `test`. Se passam aqui, passam lá.

### A imagem

Na raiz do repositório:

```bash
docker build -t l4d2-match-stream:dev .
```

`-t` dá um nome local à imagem; o `.` é o contexto, a pasta enviada ao construtor. O [`.dockerignore`](../../.dockerignore) tira do contexto o que a imagem não usa (`bin`, `obj`, `.git`, `.github`, `wiki`, `branding`, `plugins`, `tests`, os `.md`), o que deixa a construção mais rápida e evita refazer camadas à toa.

### Testar a imagem sem o jogo

A pasta [`tests/container`](../../tests/container) sobe a imagem com três substitutos, para testar tela, som, captura e atraso num computador sem placa NVIDIA e sem conta Steam:

| No lugar de... | Entra... |
|---|---|
| O jogo | Uma janela de teste (`glxgears`) aberta por um script que também imita a porta de console |
| O site | Um servidor de arquivos (`busybox`) que entrega um JSON fixo no caminho da API |
| O YouTube | Um servidor RTMP local (`mediamtx`) |

```bash
cd tests/container
docker compose up --build
```

Em outro terminal, assista ao que chega ao servidor RTMP, e depois "encerre a partida" trocando o JSON:

```bash
ffplay rtmp://localhost:1936/live/servidor-test
cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

A imagem traz escrito o horário em que foi capturada: compare com o relógio para ver o minuto de atraso. Esse ambiente usa `STREAM_STEAM=0` e `STREAM_GPU=0`, e o codificador por software (`libx264`) no lugar do NVENC.

O arquivo `hub/api/v1/servers/servidor-test` não está no git (desde 2026-12-24): o "site" o cria ao iniciar, copiando `fixtures/playing.json`. Por isso o `cp` acima não deixa o repositório alterado, e a próxima subida começa de novo com uma partida. O "site" desse teste é `http`, em outro contêiner; o `appsettings.json` do teste traz `"AllowHttp": true`, sem o qual o programa não iniciaria ([a regra do https](../03-codigo/01-inicializacao-e-configuracao.md#o-endereço-do-site-tem-de-ser-https)).

### Testar a imagem na máquina de verdade

Para testar com o jogo, a placa e um servidor de jogo, a imagem local precisa estar na máquina. Construa lá (com o repositório clonado na máquina) ou leve a imagem pronta:

```bash
docker save -o match-stream-dev.tar l4d2-match-stream:dev
scp match-stream-dev.tar <usuario>@<ip-da-maquina>:
ssh <usuario>@<ip-da-maquina> "docker load -i match-stream-dev.tar && rm match-stream-dev.tar"
```

`docker save` grava a imagem num arquivo, o `scp` o leva para a máquina e o `docker load` o transforma em imagem de novo. Depois, numa **cópia** do Compose da máquina, troque a linha `image:` por `l4d2-match-stream:dev` e suba o serviço. Terminado o teste, volte para a `latest`.

O roteiro completo de um teste assim, com o site de mentira e o servidor RTMP local ao lado do jogo real, está em [Teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md).

## E se...?

| Sintoma | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| Fiz um commit e nenhum workflow rodou | O commit só tem `.md`, ou é num branch sem pull request | A aba Actions não mostra execução para o commit | Nada: é o esperado |
| O job `image` aparece como pulado | O job `test` falhou | O `test` está vermelho na mesma execução | Corrigir o teste. A imagem antiga continua valendo |
| A execução foi cancelada sozinha | Num pull request, outro push chegou antes de ela terminar. Na `main`, a que está rodando não é cancelada: só a que ainda esperava a vez, quando chega um terceiro push | A execução seguinte está rodando ou esperando | Num pull request, nada: vale a mais nova. Na `main`, o commit da execução cancelada fica sem a imagem `sha-` dele |
| Plugins vermelho com `OUTDATED` | O `.smx` versionado não é o resultado do `.sp`, ou foi compilado no Windows | Rodar `plugins/build.sh --check` com o `spcomp64` do Linux | Recompilar no Linux (WSL) e versionar o `.smx` |
| Plugins vermelho no passo de download | O pacote do SourceMod mudou ou não baixou (SHA-256 diferente) | A mensagem do `sha256sum --check` no log | Rodar de novo; se persistir, conferir o pacote na página de versões do SourceMod |
| O pipeline do Azure falhou, e a versão nova do plugin não chegou aos servidores de jogo | Um `.smx` versionado não é o resultado do fonte, ou o pacote do SourceMod não baixou. É o desenho; ainda não foi visto | O log da execução no Azure: `OUTDATED`, `MISSING`, `ORPHAN`, `MISPLACED` ou a mensagem do `sha256sum --check` | Recompilar no Linux (WSL), versionar o `.smx` e fazer o merge: a execução seguinte que passar dispara a entrega. Até lá os servidores ficam com os plugins do último commit conferido |
| A `main` está verde e a máquina continua com o comportamento antigo | Ainda não passou a meia hora; ou o servidor estava no ar e foi pulado; ou a máquina não tem a automação e ninguém fez o `pull` | O commit do rótulo `org.opencontainers.image.revision` na máquina, comparado com o da `main` | Esperar a execução seguinte; ou `docker compose pull` e `docker compose up -d`, fora de partida ([Deploy por pipeline](06-deploy-por-pipeline.md#e-se)) |
| Mudei o `docker-compose.yml` no repositório e nada mudou na máquina | O arquivo não faz parte da imagem; ele chega quando a máquina busca a imagem construída desse commit | Comparar o arquivo da máquina com o do repositório | Esperar a execução seguinte da automação; ou copiar o arquivo e rodar `up -d` |
| `docker compose pull` responde `denied` | O pacote não é público, ou a máquina não está logada no GHCR | A página do pacote no GitHub | Tornar o pacote público, ou `docker login ghcr.io` |
| A imagem nova quebrou a transmissão | Uma mudança com defeito chegou à `latest` | O log do contêiner | Fixar `:sha-<commit-anterior>` no Compose e rodar `up -d` |

## ✅ Autoavaliação

1. Você corrigiu um erro de digitação nesta wiki e fez push na `main`. Quais workflows rodam?
   <details><summary>Resposta</summary>Nenhum. O <code>build.yml</code> ignora commits que só mudam <code>**.md</code>, e o <code>plugins.yml</code> só dispara com mudanças em <code>plugins/</code>. A imagem <code>latest</code> continua sendo a do último commit de código.</details>

2. Um pull request mexe no `Dockerfile`. A imagem é construída? É publicada?
   <details><summary>Resposta</summary>É construída, para provar que o <code>Dockerfile</code> ainda funciona, mas não é publicada: os passos de login e o envio têm a condição <code>github.event_name != 'pull_request'</code>.</details>

3. Por que o job `image` declara `needs: test`?
   <details><summary>Resposta</summary>Para que a imagem só seja construída e publicada depois que os testes passam. Com o <code>test</code> vermelho, o <code>image</code> é pulado e a <code>latest</code> antiga continua no registry.</details>

4. Qual é a diferença de uso entre `latest` e `sha-<commit>`?
   <details><summary>Resposta</summary><code>latest</code> se move a cada commit na <code>main</code>: é o que o Compose pede no dia a dia. <code>sha-&lt;commit&gt;</code> nunca muda: serve para saber exatamente o que está rodando e para voltar atrás, fixando-a no <code>image:</code> do Compose.</details>

5. Por que comparar o `.smx` byte a byte, em vez de só conferir que o `.sp` compila?
   <details><summary>Resposta</summary>Porque o servidor de jogo roda o <code>.smx</code>, não o <code>.sp</code>. Um fonte que compila não garante que o binário versionado é o dele: alguém pode ter mudado o <code>.sp</code> e esquecido de recompilar. Só a comparação de bytes prova que os dois andam juntos.</details>

6. O que o script faz para que duas compilações do mesmo fonte deem o mesmo arquivo?
   <details><summary>Resposta</summary>Exige a versão 1.12.0.7260 do compilador, fixa a data e a hora embutidas (<code>__DATE__</code> e <code>__TIME__</code>), grava sem compressão (<code>-z0</code>) e compila numa pasta temporária com caminhos relativos.</details>

7. Você compilou o plugin no Windows, com a versão certa, e o workflow respondeu `OUTDATED`. Por quê?
   <details><summary>Resposta</summary>Porque a referência é o que o <code>spcomp64</code> do Linux gera, e o compilador do Windows às vezes difere em 1 ou 2 bytes. O <code>.smx</code> do commit deve ser o compilado pelo compilador Linux 1.12.0.7260 (no Windows, pelo WSL).</details>

8. A `main` está verde há uma hora e a máquina ainda roda o código antigo. Algo quebrou?
   <details><summary>Resposta</summary>Provavelmente não, mas vale olhar. Nenhum workflow deste repositório atualiza a máquina: é ela que busca a imagem, a cada meia hora, e pula o servidor que está no ar, porque recriar o contêiner corta a transmissão. Uma hora depois, o mais provável é uma transmissão em andamento. Compare a revisão da imagem na máquina (o rótulo <code>org.opencontainers.image.revision</code>) com o commit da <code>main</code>. Numa máquina sem essa automação, a imagem fica no GHCR até alguém rodar <code>docker compose pull servidor-1</code> e <code>docker compose up -d servidor-1</code>.</details>
