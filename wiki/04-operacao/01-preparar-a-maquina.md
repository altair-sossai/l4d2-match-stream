# Preparar a máquina

[← A HUD da transmissão](../03-codigo/14-hud-da-transmissao.md) · [Início](../README.md) · Próximo: [Primeira configuração →](02-primeira-configuracao.md)

> Conferida contra o código em 2026-12-25.

> **Em uma frase:** um computador com placa NVIDIA recebe o Ubuntu Server 24.04, o driver da placa (com as bibliotecas de 32 bits), o Docker e o NVIDIA Container Toolkit em modo `legacy`, e a preparação só termina quando um contêiner de teste consegue rodar `nvidia-smi`.

Referências no repositório: [`README.md`](../../README.md) (seção *Installing → 1. The machine*), [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) (`runtime: nvidia`, `devices:` e `security_opt`) e [`Dockerfile`](../../Dockerfile) (as variáveis `NVIDIA_VISIBLE_DEVICES` e `NVIDIA_DRIVER_CAPABILITIES`).

⚠️ Esta página conta o que foi feito na máquina do projeto, um notebook com uma GTX 1060 de 6 GB. O que ficou registrado é o **resultado** de cada etapa (driver 580, toolkit 1.20, `mode = "legacy"`), não a transcrição de cada tecla. Por isso, para instalar programas de terceiros (driver, Docker, toolkit), a página explica o que é e por quê, mostra só os comandos que são os oficiais e aponta a documentação oficial com 📚. No dia em que você repetir, a documentação oficial é a fonte certa: os passos de instalação mudam com o tempo.

Os comandos marcados **no seu computador** rodam no Windows (PowerShell). Todos os outros rodam **na máquina**, por SSH.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Homelab** | Um computador seu, em casa, usado como servidor | O notebook que roda os contêineres da transmissão |
| **Ubuntu Server** | O Ubuntu sem área de trabalho: só o terminal | O sistema da máquina. A "tela" que o jogo usa é virtual e vive dentro do contêiner |
| **BIOS / UEFI** | O programa da placa-mãe que roda antes do sistema operacional | Onde você escolhe iniciar pelo pendrive e desliga o Secure Boot |
| **Secure Boot** | Uma trava do UEFI: o kernel só carrega módulos assinados por uma chave conhecida | Desligado, para o módulo do driver NVIDIA carregar sem etapa extra |
| **SSH** | O protocolo para abrir um terminal em outra máquina, pela rede, com tudo criptografado | Como você administra a máquina sem monitor nem teclado |
| **Driver** | O programa que ensina o sistema a usar um hardware | O driver proprietário da NVIDIA, série 580 |
| **Multiarch** | O recurso do Ubuntu de instalar, lado a lado, pacotes de 64 bits (`amd64`) e de 32 bits (`i386`) | O jogo é um programa de 32 bits, então o driver também precisa existir em 32 bits |
| **Docker** | O programa que cria e roda contêineres | Cada servidor de jogo transmitido é um contêiner |
| **NVIDIA Container Toolkit** | A ponte entre o Docker e o driver: na criação do contêiner, entrega a ele os dispositivos e as bibliotecas da placa | O `runtime: nvidia` do Compose |
| **`sudo`** | "Rode este comando como administrador (root)" | Usado na instalação; o resto do dia a dia não precisa dele |

As bases de cada assunto estão em [Contêineres e Docker](../02-fundamentos/01-conteineres-e-docker.md) e em [A placa de vídeo no contêiner](../02-fundamentos/03-placa-de-video-no-conteiner.md). Esta página é o roteiro.

## O caminho inteiro

```mermaid
flowchart TD
    A["1. Escolher a máquina<br/>(placa NVIDIA)"] --> B["2. Pendrive e BIOS<br/>(boot USB, Secure Boot desligado)"]
    B --> C["3. Ubuntu Server 24.04<br/>com OpenSSH"]
    C --> D["4. Acesso por chave SSH"]
    D --> E["5. IP reservado no roteador<br/>(opcional)"]
    E --> F["6. sudo sem senha<br/>(só durante a instalação)"]
    F --> G["7. Driver NVIDIA<br/>+ bibliotecas de 32 bits"]
    G --> H["8. Docker<br/>+ grupo docker"]
    H --> I["9. NVIDIA Container Toolkit<br/>+ mode = legacy"]
    I --> J{"10. Um contêiner de teste<br/>roda nvidia-smi?"}
    J -- "sim" --> K["11. Remover o sudo sem senha"]
    J -- "não" --> L["Tabela 'E se...?'<br/>no fim da página"]
    K --> M["Pronta para a<br/>primeira configuração"]
```

Cada etapa tem uma conferência. **Não avance sem ela**: um erro na etapa 7 só aparece na etapa 10, e aí você não sabe mais de quem é a culpa.

### O que fica em cima do quê

```mermaid
flowchart TB
    subgraph Host["A máquina (Ubuntu Server 24.04)"]
        HW["Placa de vídeo NVIDIA"]
        K["Kernel Linux + módulo do driver NVIDIA"]
        L["Bibliotecas do driver<br/>(64 bits e 32 bits)"]
        D["Docker"]
        T["NVIDIA Container Toolkit<br/>(runtime nvidia, mode = legacy)"]
        subgraph C["Contêiner (um por servidor de jogo)"]
            G["O jogo, 32 bits<br/>desenha pela placa"]
            F["ffmpeg<br/>codifica pela placa (NVENC)"]
        end
    end
    HW --- K
    K --- L
    D --> T
    T -- "na criação do contêiner, monta<br/>os dispositivos e as bibliotecas" --> C
    L -. "as mesmas bibliotecas,<br/>vistas de dentro" .-> C
```

> 💡 **Analogia.** O contêiner é um inquilino num apartamento mobiliado: ele traz as próprias roupas (o programa, o `ffmpeg`, a Steam), mas o fogão é do prédio (a placa e o driver). O NVIDIA Container Toolkit é o zelador que, no dia da mudança, liga o gás do apartamento. A analogia deixa de valer num ponto: o inquilino não recebe um fogão *parecido*, e sim **o mesmo** driver do host. Por isso a versão das bibliotecas dentro do contêiner é sempre a do host, e nada de driver é instalado na imagem.

## 1. Escolher a máquina

O requisito que não se negocia é uma **placa de vídeo NVIDIA**. Ela faz dois trabalhos:

| Trabalho | Quem pede | O que acontece sem a placa |
|---|---|---|
| **Codificar o vídeo** (H.264) | O `ffmpeg` da captura, com o codificador `h264_nvenc` (NVENC é o codificador de vídeo embutido nas placas NVIDIA) | O `ffmpeg` não abre o codificador e a captura não começa |
| **Desenhar o jogo** (OpenGL) | O jogo, por meio do VirtualGL | O jogo desenha por software, na CPU. Foi medido: CPU perto de 270% e placa em 0% |

Com a placa nos dois trabalhos, a medição na máquina do projeto (uma GTX 1060 de 6 GB, um contêiner) foi: placa entre 13% e 34% de uso, cerca de 880 MiB de memória de vídeo e o jogo a 60 quadros por segundo.

O que mais importa na escolha:

- **Fica ligada enquanto há partidas.** O programa pergunta ao site a cada 10 segundos se há partida; máquina desligada não transmite.
- **Internet de saída.** Cada transmissão envia a taxa de vídeo escolhida no site mais 160 kbit/s de som. Com o padrão do site desde 2026-12-24 (1080p a 60 quadros por segundo, 12000 kbit/s), são cerca de 12 Mbit/s por transmissão; até essa data eram cerca de 6 Mbit/s (6000 kbit/s, fixos na imagem). O site aceita de 2000 a 20000 kbit/s. Uma transmissão de verdade chegou ao YouTube em 2026-12-25, mas com que qualidade ela saiu não foi relatado. No segundo teste em produção da tarde desse dia, a página de exibição do YouTube mostrou a live tocando em 1920x1080, por alguns minutos ([o registro](../05-testes/01-o-que-foi-testado.md#o-segundo-teste-de-produção-da-tarde-1522-a-1536)); o envio em 1080p por uma partida inteira, e a taxa com que o vídeo sai, continuam **sem conferência**.
- **Nada precisa entrar.** A máquina só faz conexões de saída (para o site, para o servidor de jogo, para o YouTube). Não se abre porta no roteador.
- **Um contêiner por servidor de jogo.** Dois contêineres ao mesmo tempo na mesma placa: vistos em 2026-12-26, com duas lives no ar e um jogador em cada servidor (a placa ficou em 52 a 53 % de uso); duas partidas cheias, por horas, não.

## 2. Pendrive e BIOS

O Ubuntu Server é instalado a partir de um pendrive.

1. **No seu computador**, baixe a imagem (um arquivo `.iso`) do Ubuntu Server 24.04 LTS e grave-a num pendrive com um gravador de imagens. Copiar o arquivo para o pendrive não basta: o gravador escreve a imagem setor por setor, para o pendrive virar um disco de inicialização.
2. Na máquina, entre na **BIOS** (a tecla aparece na tela ao ligar; costuma ser `F2`, `F12` ou `Del`).
3. Ligue a **inicialização por USB** e ponha o pendrive em primeiro na ordem de boot (ou use o menu de boot de uma vez só).
4. Desligue o **Secure Boot**.

**Por que desligar o Secure Boot?** O driver da NVIDIA tem uma parte que roda dentro do kernel (um *módulo*). Com o Secure Boot ligado, o kernel recusa módulos que não foram assinados por uma chave que o UEFI conhece. Dá para cadastrar uma chave sua (o Ubuntu oferece isso durante a instalação do driver), mas é uma etapa a mais, feita na tela da máquina, a cada troca de chave. Numa máquina de casa, dedicada a isto, desligar é o caminho curto. Foi o que se fez.

> ⚠️ **Atenção.** A instalação **apaga o disco inteiro** da máquina. Confira duas vezes que não há nada nela que você queira guardar.

📚 [Baixar o Ubuntu Server](https://ubuntu.com/download/server) · [Criar um pendrive de instalação no Windows](https://ubuntu.com/tutorials/create-a-usb-stick-on-windows) · [Instalar o Ubuntu Server](https://ubuntu.com/tutorials/install-ubuntu-server)

## 3. Instalar o Ubuntu Server 24.04 com OpenSSH

O instalador é um assistente em modo texto. Três telas pedem atenção:

| Tela | O que escolher | Por quê |
|---|---|---|
| Disco | Usar o disco inteiro | A máquina é só para isto |
| Perfil | Um nome para a máquina, um usuário (`<usuario>`) e uma senha forte | É o usuário com que você entra por SSH. A senha ainda serve para o `sudo` |
| SSH | Marcar **Install OpenSSH server** | Sem isso a máquina não aceita SSH, e você teria de voltar com monitor e teclado |

Por que a versão **Server**, sem área de trabalho? Porque nada aqui usa a tela da máquina. O jogo desenha numa **tela virtual** dentro do contêiner (veja [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md)). Uma área de trabalho só gastaria memória e disputaria a placa.

**Como conferir.** Depois de reiniciar sem o pendrive, entre com o usuário na própria máquina (monitor e teclado, só desta vez) e rode:

```bash
ip -brief address
ss -ltn | grep ":22 "
```

O primeiro mostra as interfaces de rede e o endereço de cada uma: anote o IP da interface que está `UP` (é o seu `<ip-da-maquina>`). O segundo lista as portas TCP em escuta e filtra a 22, a do SSH: deve aparecer uma linha com `LISTEN`.

## 4. Acesso por chave SSH

### O que é uma chave

Uma **chave SSH** é um par de arquivos gerados juntos:

- a **chave privada** fica só no seu computador e nunca sai dele;
- a **chave pública** pode ser copiada para qualquer máquina em que você queira entrar.

Quando você conecta, a máquina propõe um desafio que só quem tem a chave privada consegue responder. A chave privada não trafega pela rede; trafega a prova de que você a tem.

```mermaid
sequenceDiagram
    participant PC as Seu computador (chave privada)
    participant M as A máquina (chave pública em authorized_keys)
    PC->>M: quero entrar como o usuário, com esta chave pública
    M-->>PC: conheço essa chave. Assine este desafio
    PC->>PC: assina o desafio com a chave privada
    PC->>M: assinatura
    M->>M: confere a assinatura com a chave pública
    M-->>PC: entrou, sem pedir a senha da conta
```

> 💡 **Analogia.** A chave pública é um **cadeado** que você distribui: pode pôr em quantas portas quiser, e ver o cadeado não ajuda ninguém a abri-lo. A chave privada é a única chave que abre esses cadeados. A analogia deixa de valer num detalhe: no SSH a chave nunca é "entregue" à porta. O que chega à máquina é uma assinatura que vale só para aquela conexão, então quem escuta a rede não leva nada reaproveitável.

### Por que sem senha

- **Ninguém adivinha uma chave.** Senhas são testadas aos milhares por robôs; uma chave não se testa por tentativa.
- **Automação.** Um comando remoto (`ssh <usuario>@<ip-da-maquina> "docker compose ps"`) roda sem parar para perguntar nada. O túnel da tela remota, na [próxima página](02-primeira-configuracao.md), usa a mesma chave.
- **A senha da conta deixa de trafegar.** Ela continua existindo (o `sudo` pede), mas não é mais o que abre a porta.

### Como fazer

**No seu computador** (o Windows 11 já traz o cliente OpenSSH):

```powershell
ssh-keygen -t ed25519
```

O comando cria dois arquivos em `C:\Users\<voce>\.ssh\`: `id_ed25519` (a privada) e `id_ed25519.pub` (a pública). `ed25519` é o algoritmo: moderno, chaves curtas. A frase-senha que ele oferece protege o arquivo da chave privada no seu disco; é opcional.

Agora copie a chave **pública** para a máquina. Este comando pede a senha da conta pela última vez:

```powershell
type $env:USERPROFILE\.ssh\id_ed25519.pub | ssh <usuario>@<ip-da-maquina> "mkdir -p ~/.ssh && chmod 700 ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"
```

Ele lê o arquivo `.pub` e o acrescenta ao fim de `~/.ssh/authorized_keys` na máquina, que é a lista de chaves públicas aceitas para aquele usuário. Os `chmod` importam: o servidor SSH ignora o arquivo se outras pessoas puderem escrever nele.

> 💡 O instalador do Ubuntu Server também oferece importar a chave pública de uma conta do GitHub, na mesma tela em que se marca o OpenSSH. O efeito é o mesmo: uma linha em `authorized_keys`.

**Como conferir.** Abra um terminal novo e conecte:

```powershell
ssh <usuario>@<ip-da-maquina>
```

Deve entrar **sem pedir a senha da conta**. (Se você pôs uma frase-senha na chave, é ela que o seu computador pede, localmente.)

### Opcional: desligar o login por senha

Com a chave funcionando, dá para fechar a outra porta. Crie um arquivo em `/etc/ssh/sshd_config.d/` com a linha `PasswordAuthentication no` e recarregue o serviço. Como o servidor SSH usa o **primeiro** valor que encontra entre os arquivos dessa pasta, confira o valor efetivo em vez de confiar no arquivo:

```bash
sudo sshd -t
sudo systemctl restart ssh
sudo sshd -T | grep -i passwordauthentication
```

`sshd -t` valida a configuração antes de recarregar (um erro de digitação aqui tranca você do lado de fora). `sshd -T` imprime a configuração efetiva: a resposta esperada é `passwordauthentication no`.

> ⚠️ **Atenção.** Faça isso com uma sessão SSH já aberta e teste a entrada numa **segunda** janela antes de fechar a primeira. Se algo der errado, a sessão aberta é o seu caminho de volta.

📚 [OpenSSH no Windows: gerenciamento de chaves](https://learn.microsoft.com/windows-server/administration/openssh/openssh_keymanagement) · [Ubuntu Server: OpenSSH](https://documentation.ubuntu.com/server/how-to/security/openssh-server/)

## 5. IP reservado no roteador

O roteador da sua casa entrega os endereços por **DHCP**: cada aparelho pede um IP ao ligar e recebe um que estiver livre. Por isso o IP da máquina pode mudar depois de uma queda de energia, e o seu `ssh <usuario>@<ip-da-maquina>` deixa de achar a máquina.

A **reserva de IP** (o nome varia: "reserva DHCP", "IP fixo por MAC", "vincular endereço") diz ao roteador: "para a placa de rede com este endereço MAC, entregue sempre este IP". O MAC é o identificador de fábrica da placa de rede; ele aparece na coluna da direita de `ip -brief link`.

**Por que não é obrigatório.** O IP da máquina só serve para **você** chegar nela. O programa não depende dele: quem inicia todas as conexões é a máquina (para o site, para o servidor de jogo, para o YouTube), e ninguém de fora precisa encontrá-la. Sem a reserva, tudo funciona; você só terá de descobrir o IP novo na lista de aparelhos do roteador de vez em quando.

**Como conferir.** Reinicie a máquina e veja que `ip -brief address` mostra o mesmo IP de antes.

## 6. sudo sem senha, só durante a instalação

As etapas 7 a 9 são uma sequência longa de comandos com `sudo`. Cada um pede a senha, e um comando enviado por SSH de forma não interativa nem tem onde pedi-la. Para a instalação andar, o usuário recebeu, **temporariamente**, o direito de usar `sudo` sem senha.

O jeito padrão no Ubuntu é um arquivo em `/etc/sudoers.d/`. O nome do arquivo é livre; o conteúdo é uma linha:

```bash
sudo visudo -f /etc/sudoers.d/90-instalacao
```

```text
<usuario> ALL=(ALL) NOPASSWD:ALL
```

O `visudo` abre o editor e **valida a sintaxe ao salvar**. Editar esses arquivos por outro caminho é arriscado: um erro de sintaxe desliga o `sudo` inteiro.

**Como conferir.**

```bash
sudo -k
sudo -n true && echo "sudo sem senha"
```

`sudo -k` esquece a senha que o `sudo` tinha guardado nos últimos minutos; `sudo -n` falha na hora, em vez de perguntar, quando a senha seria necessária.

> ⚠️ **Atenção.** Enquanto esse arquivo existe, qualquer programa que rode como o seu usuário vira administrador sem perguntar. Ele é um andaime: sai na [etapa 11](#11-remover-o-sudo-sem-senha), assim que a instalação termina. Na máquina do projeto ele foi removido.

## 7. Driver NVIDIA e as bibliotecas de 32 bits

### O driver

O Ubuntu instala, por padrão, um driver livre que não serve aqui: o NVENC e o desenho acelerado pedem o **driver proprietário** da NVIDIA. O Ubuntu traz uma ferramenta que descobre a placa e instala o driver indicado:

```bash
sudo ubuntu-drivers list
sudo ubuntu-drivers install
sudo reboot
```

O primeiro lista os drivers que servem para a placa; o segundo instala o recomendado; o `reboot` é necessário porque o módulo do driver entra no kernel na inicialização. Se o comando `ubuntu-drivers` não existir, ele vem no pacote `ubuntu-drivers-common`. Na máquina do projeto ficou o driver da **série 580**.

📚 [Ubuntu Server: instalar os drivers NVIDIA](https://documentation.ubuntu.com/server/how-to/graphics/install-nvidia-drivers/)

**Como conferir.**

```bash
nvidia-smi
```

`nvidia-smi` é o "gerenciador de tarefas" da placa. Uma resposta saudável tem este formato (os números são ilustrativos):

```text
+-----------------------------------------------------------------------------------------+
| NVIDIA-SMI 580.xx.xx              Driver Version: 580.xx.xx      CUDA Version: xx.x     |
|-----------------------------------------+------------------------+----------------------+
| GPU  Name                 Persistence-M | Bus-Id          Disp.A | Volatile Uncorr. ECC |
| Fan  Temp   Perf          Pwr:Usage/Cap |           Memory-Usage | GPU-Util  Compute M. |
|=========================================+========================+======================|
|   0  NVIDIA GeForce GTX 1060 ...    Off |   00000000:01:00.0 Off |                  N/A |
| N/A   45C    P8              5W /  78W  |       2MiB /   6144MiB |      0%      Default |
+-----------------------------------------+------------------------+----------------------+
```

| Campo | O que diz | Para que você vai usar |
|---|---|---|
| `Driver Version` | A versão do driver carregado | Tem de ser a mesma das bibliotecas de 32 bits |
| `Name` | O modelo da placa | Prova de que o driver achou a placa |
| `Memory-Usage` | Memória de vídeo em uso | Com o jogo aberto, sobe para perto de 880 MiB |
| `GPU-Util` | Quanto a placa está trabalhando | Com o jogo aberto, fica entre 13% e 34%; `0%` com o jogo aberto é o sinal de desenho por software |

Se a resposta for `NVIDIA-SMI has failed because it couldn't communicate with the NVIDIA driver`, o módulo não carregou: veja a tabela [E se...?](#e-se).

### As bibliotecas de 32 bits

O Left 4 Dead 2 para Linux é um programa de **32 bits** (o processo se chama `hl2_linux`). Um programa de 32 bits só consegue carregar bibliotecas de 32 bits. O driver instalado acima traz as de 64 bits; as de 32 bits vêm num pacote à parte, `libnvidia-gl-<versao>:i386`, em que `<versao>` é a série do driver (580 na máquina do projeto) e `:i386` é a arquitetura de 32 bits.

Primeiro confira se o sistema aceita pacotes `i386`:

```bash
dpkg --print-foreign-architectures
```

Se `i386` não aparecer, ligue a arquitetura e atualize a lista de pacotes:

```bash
sudo dpkg --add-architecture i386
sudo apt update
```

Depois instale o pacote da **mesma série** do driver:

```bash
sudo apt install libnvidia-gl-<versao>:i386
```

**Como conferir.**

```bash
dpkg -l 'libnvidia-gl-*'
```

A lista deve ter **duas** linhas começando com `ii` (instalado) para a mesma versão: uma `amd64` e uma `i386`.

> ⚠️ **Atenção.** As duas arquiteturas precisam ser da mesma versão do driver. Quando o Ubuntu atualiza o driver, confira que a de 32 bits acompanhou. Com versões diferentes, a de 32 bits não conversa com o módulo do kernel, e o jogo volta a desenhar por software.

## 8. Docker e o grupo `docker`

O **Docker** é o programa que cria e roda os contêineres. A instalação oficial no Ubuntu cadastra o repositório da Docker e instala o motor junto com o plugin **Compose** (o `docker compose`, que sobe contêineres descritos num arquivo). Siga a página oficial: os passos do repositório são longos e mudam entre versões.

📚 [Instalar o Docker Engine no Ubuntu](https://docs.docker.com/engine/install/ubuntu/) · [Passos depois da instalação no Linux](https://docs.docker.com/engine/install/linux-postinstall/)

Depois de instalado, o `docker` só aceita comandos do root e dos membros do grupo `docker`. Ponha o seu usuário no grupo:

```bash
sudo usermod -aG docker <usuario>
```

`-aG` significa "acrescente (`a`) aos grupos (`G`)". Sem o `a`, o comando **substituiria** os grupos do usuário. A mudança só vale em sessões novas: saia do SSH e entre de novo.

**Como conferir.**

```bash
id -nG
docker run --rm hello-world
docker compose version
```

`id -nG` lista os grupos da sessão atual, e `docker` deve estar entre eles. O `hello-world` baixa uma imagem minúscula, roda e imprime `Hello from Docker!`, tudo **sem** `sudo`; o `--rm` apaga o contêiner ao terminar. O terceiro confirma que o Compose veio junto.

> ⚠️ **Atenção.** Estar no grupo `docker` equivale a ser root: quem manda no Docker consegue montar o disco inteiro da máquina dentro de um contêiner. Isso é aceitável aqui porque a máquina é dedicada e só você entra nela. Não ponha outros usuários nesse grupo.

## 9. NVIDIA Container Toolkit e o `mode = "legacy"`

### O que o toolkit faz

Um contêiner, por padrão, não enxerga a placa de vídeo. O **NVIDIA Container Toolkit** acrescenta ao Docker um *runtime* chamado `nvidia`. Quando um contêiner é criado com ele, o toolkit monta dentro do contêiner os **dispositivos** da placa (`/dev/nvidia*`) e as **bibliotecas** do driver que estão no host.

Instale o pacote `nvidia-container-toolkit` seguindo a página oficial (ela cadastra o repositório da NVIDIA). Depois, estes dois comandos, que são os da documentação, registram o runtime no Docker:

```bash
sudo nvidia-ctk runtime configure --runtime=docker
sudo systemctl restart docker
```

O primeiro escreve o runtime `nvidia` em `/etc/docker/daemon.json`; o segundo faz o Docker reler o arquivo.

📚 [NVIDIA Container Toolkit: guia de instalação](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/install-guide.html)

**Como conferir.**

```bash
docker info | grep -i runtimes
```

A linha deve listar `nvidia` entre os runtimes.

### O `mode = "legacy"`

O toolkit tem mais de um jeito de decidir **o que** entregar ao contêiner. O jeito é o `mode`, na seção `[nvidia-container-runtime]` do arquivo `/etc/nvidia-container-runtime/config.toml`:

| Modo | Como decide o que montar | O que aconteceu aqui (toolkit 1.20) |
|---|---|---|
| Padrão (`auto`, que cai no mecanismo CDI) | Por uma especificação CDI (*Container Device Interface*), uma lista de dispositivos e arquivos gerada para a placa | O contêiner **não recebeu as bibliotecas de 32 bits** do driver |
| `legacy` | Por um gancho que roda na criação do contêiner e procura as bibliotecas do driver instaladas no host | O contêiner recebe as de 64 **e** as de 32 bits |

**O sintoma sem o `legacy`.** Tudo parece certo: `nvidia-smi` funciona dentro do contêiner, o `ffmpeg` codifica pela placa. Só que o jogo, que é de 32 bits, não acha as bibliotecas de 32 bits da NVIDIA e desenha por software: CPU alta, `GPU-Util` em 0% e imagem aos trancos. É um erro silencioso, sem mensagem.

**A correção.** Edite o arquivo e deixe a linha assim, dentro da seção `[nvidia-container-runtime]`:

```bash
sudoedit /etc/nvidia-container-runtime/config.toml
```

```toml
[nvidia-container-runtime]
mode = "legacy"
```

**Como conferir.**

```bash
grep -n '^mode' /etc/nvidia-container-runtime/config.toml
```

A resposta esperada é uma linha só, `mode = "legacy"`. A configuração vale para os contêineres **criados depois** da mudança: um contêiner que já existia precisa ser recriado.

Pelo mesmo motivo o [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) pede a placa com `runtime: nvidia`, e não com a opção `gpus`: é o runtime `nvidia` que lê esse `mode`. As duas variáveis que dizem ao runtime o que entregar já vêm na imagem ([`Dockerfile`](../../Dockerfile)): `NVIDIA_VISIBLE_DEVICES=all` (todas as placas) e `NVIDIA_DRIVER_CAPABILITIES=all` (todas as capacidades: vídeo, gráficos, utilitários). Desde 2026-12-24 o Compose também nomeia os arquivos de dispositivo da placa (`devices:`), ao lado do `runtime: nvidia`: sem eles o contêiner perde a placa quando o systemd recarrega as unidades na máquina ([ponto de atenção 28](../06-pontos-de-atencao.md#28-o-contêiner-perde-a-placa-de-vídeo-quando-o-systemd-recarrega-as-unidades-na-máquina)).

## 10. Conferir: um contêiner de teste roda `nvidia-smi`

Este é o teste que fecha a preparação. Ele sobe um contêiner descartável, do mesmo jeito que o Compose vai subir o de verdade, e roda `nvidia-smi` lá dentro:

```bash
docker run --rm --runtime=nvidia -e NVIDIA_VISIBLE_DEVICES=all -e NVIDIA_DRIVER_CAPABILITIES=all ubuntu:24.04 nvidia-smi
```

| Parte | O que faz |
|---|---|
| `--rm` | Apaga o contêiner quando o comando termina |
| `--runtime=nvidia` | Usa o runtime do toolkit (o `runtime: nvidia` do Compose) |
| `-e NVIDIA_VISIBLE_DEVICES=all` | Diz ao runtime para entregar todas as placas |
| `-e NVIDIA_DRIVER_CAPABILITIES=all` | Diz ao runtime para entregar todas as partes do driver (gráficos, vídeo, utilitários). São as duas variáveis que a imagem do projeto já define |
| `ubuntu:24.04` | Uma imagem limpa, que **não tem** `nvidia-smi` |
| `nvidia-smi` | O comando rodado dentro do contêiner |

A resposta esperada é a mesma tabela da etapa 7. O detalhe que prova tudo: a imagem `ubuntu:24.04` não tem `nvidia-smi`. Se o comando rodou, foi o toolkit que o montou lá dentro, a partir do host.

> 🧪 **Experimente.** Confira que as bibliotecas de 32 bits também chegam ao contêiner. É o teste que separa o modo `legacy` do modo padrão:
>
> ```bash
> docker run --rm --runtime=nvidia -e NVIDIA_VISIBLE_DEVICES=all -e NVIDIA_DRIVER_CAPABILITIES=all ubuntu:24.04 find /usr -name 'libGLX_nvidia.so*'
> ```
>
> O esperado são dois caminhos: um com `x86_64-linux-gnu` (64 bits) e um com `i386-linux-gnu` (32 bits). Só o primeiro significa que o jogo desenharia por software: volte às etapas 7 (pacote `:i386`) e 9 (`mode`). O nome exato do arquivo pode mudar com a versão do driver; o que importa é existir biblioteca da NVIDIA na pasta de 32 bits. Para ver a diferença com os próprios olhos, troque o `mode` de volta para o padrão, repita o comando e depois restaure o `legacy`.

A prova final, com o jogo de verdade, fica para o [Runbook](04-runbook.md): com uma partida no ar, o `nvidia-smi` do host mostra o processo do jogo usando a placa.

## 11. Remover o sudo sem senha

A instalação acabou; o andaime sai.

```bash
sudo rm /etc/sudoers.d/90-instalacao
```

**Como conferir.**

```bash
sudo -k
sudo -n true
```

A resposta esperada agora é o erro `sudo: a password is required`. O dia a dia não sente falta: `docker` e `docker compose` funcionam pelo grupo `docker`, sem `sudo`.

## O que você não precisa mexer na máquina

Existe um ajuste que **parece** necessário e não é. A Steam atual roda dentro de um contêiner próprio e precisa criar *user namespaces*; o Ubuntu 24.04 restringe isso (`kernel.apparmor_restrict_unprivileged_userns=1`), e o perfil padrão do Docker bloqueia `mount`. A tentação é afrouxar o kernel do host.

Não é preciso. O [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) resolve dentro do contêiner, com três opções em `security_opt`, e a Steam passa a rodar sob o perfil AppArmor `steam` que o próprio Ubuntu traz. A história completa está no [Runbook](04-runbook.md), e o preço dessas opções está em [Pontos de atenção](../06-pontos-de-atencao.md).

## Isolar o contêiner da rede de casa

Nada precisa **entrar** na máquina vindo da internet: o jogo conecta para fora no servidor de jogo, o vídeo sai para o YouTube e a imagem nova é a própria máquina que busca. Não crie redirecionamento de porta no roteador para ela.

> 📌 **Desde 2026-12-25 a máquina não precisa de um runner deste repositório.** O workflow `Deploy to the homelab` e o runner que ele usava não existem mais; no lugar, a própria máquina busca a imagem, por uma automação de um repositório privado do dono do projeto (desde 2026-12-31, um temporizador da máquina) ([Deploy por pipeline](06-deploy-por-pipeline.md#como-é-hoje-a-máquina-busca-a-imagem)).

O risco está no sentido contrário. O contêiner roda um jogo de 2009, com os perfis de seccomp e AppArmor do Docker desligados (a Steam exige), e conversa com um servidor de jogo. Sem nenhuma regra, um contêiner alcança **toda a rede em que a máquina está**: o roteador, os computadores, os celulares. Se o jogo for explorado, essa rede é o próximo passo.

A proteção é uma regra de firewall **na máquina**, na passagem (*forward*) do tráfego dos contêineres:

| Tráfego | Regra |
|---|---|
| Contêiner → internet | Passa |
| Contêiner → endereço privado (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, link-local) | Descartado |
| Contêiner → qualquer endereço **IPv6** | Descartado, na máquina do projeto, desde a noite de 2026-12-24: as faixas da linha acima são IPv4, e um contêiner com IPv6 teria outro caminho para a rede de casa |
| Contêiner ↔ contêiner na mesma rede do Docker | Não é afetado. Por isso o Compose passou a dar **uma rede a cada servidor** (2026-12-24; publicado na noite desse dia, pelo pull request #6, e usado na máquina pela primeira vez pelo deploy que veio com ele): em redes diferentes, quem separa os dois contêineres é o próprio Docker ([Imagem e scripts](../03-codigo/08-imagem-e-scripts.md#uma-rede-por-servidor)) |
| Rede → contêiner (conexão nova) | Descartado: a tela remota fica em `127.0.0.1` e é vista por túnel SSH |

Em nftables, a ideia cabe em duas linhas de uma cadeia `forward` (as interfaces `docker0` e `br-*` são as redes do Docker):

```
iifname { "docker0", "br-*" } oifname != { "docker0", "br-*" } ip daddr { 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16 } drop
iifname != { "docker0", "br-*" } oifname { "docker0", "br-*" } ct state new drop
```

Duas consequências para saber antes de ligar:

- **Servidor de jogo na mesma rede** (o de testes, por exemplo): o jogo dentro do contêiner deixa de alcançá-lo. Libere o endereço e a porta dele antes da regra que descarta.
- **DNS no roteador:** um contêiner numa rede criada pelo Compose consulta o DNS da rede de dentro dele. Se o servidor DNS da rede for o roteador, libere a porta 53 dele, ou os contêineres deixam de resolver nomes.

> ✅ **Conferido.** Na máquina do projeto esta proteção foi aplicada em 2026-12-24. Antes, foi testada entre redes de teste (o que passa e o que não passa). Depois de aplicada, um contêiner de teste na rede do Compose deixou de alcançar o roteador, outro computador da rede e o SSH da própria máquina, e continuou alcançando a internet e resolvendo nomes. O contêiner do programa voltou sozinho e ficou em espera. A primeira transmissão de verdade, na manhã de 2026-12-25, aconteceu nessa máquina, com a proteção aplicada desde a véspera: o contêiner chegou ao site, ao servidor de jogo e ao YouTube. No mesmo dia a máquina foi desligada e ligada, e o firewall voltou ativo sozinho.

## Dormir e acordar sozinha

Uma máquina ligada o dia inteiro para transmitir algumas horas gasta energia à toa. A ideia de origem era o **Wake on LAN**, um recurso das placas de rede: com o computador desligado, a placa continua escutando e liga a máquina quando recebe um "pacote mágico" endereçado ao seu MAC.

Na máquina do projeto isso não existe, e em 2026-12-26 foi testado o que ela consegue fazer:

| O que foi tentado | Resultado |
|---|---|
| Ligar pela rede (Wake on LAN) | Não dá: o driver da placa de rede dela não tem o recurso, e a BIOS não tem a opção |
| Desligar e ligar sozinha pelo alarme do relógio da placa-mãe (`rtcwake -m off`) | **Não ligou**, em duas tentativas (1 e 5 minutos). A BIOS não tem opção de ligar em horário marcado nem de voltar depois de uma falta de luz |
| Dormir (suspender para a memória) e acordar pelo mesmo alarme | **Funcionou.** Dormiu e acordou sozinha três minutos depois |
| O que voltou depois de acordar | O contêiner não reiniciou, a placa de vídeo continuou desenhando dentro dele, a Steam reconectou em meio minuto e a rede voltou em cerca de dez segundos |

Por isso a máquina do projeto **dorme em vez de desligar** enquanto pode haver partida. Desde 2026-12-26, uma automação da própria máquina, que não está neste repositório, a suspende depois de meia hora sem nada em uso e marca o alarme do relógio para acordá-la de meia em meia hora, numa janela da noite. Ao acordar ela olha se há jogadores nos servidores de jogo; se não houver, volta a dormir em cinco minutos. "Em uso" quer dizer: jogadores num servidor de jogo transmitido, o jogo ou uma transmissão rodando num contêiner, alguém conectado por SSH, ou uma manutenção em andamento.

O que isso muda para as transmissões:

- Uma partida que começa com a máquina dormindo só é transmitida depois do próximo despertar: até meia hora de espera dentro da janela.
- Fora da janela: desde 2026-12-27, a máquina que chega à 00:00 sem nada em uso **desliga**, em vez de dormir, e só o botão a liga no dia seguinte. Uma partida que passa da meia-noite vai até o fim. Ligada pelo botão depois desse horário, ela volta a dormir e a acordar na janela seguinte.
- Desligada de verdade (pelo comando, pelo botão ou por falta de luz) ela **não volta sozinha**: só pelo botão ([Runbook](04-runbook.md#desligar-e-ligar-a-máquina)).

> ⚠️ **Atenção: com placa NVIDIA, suspenda pelo systemd.** `systemctl suspend` funciona. Pedir a suspensão direto ao kernel (`rtcwake -m mem`) foi **recusado** pelo driver, porque pula os serviços `nvidia-suspend` e `nvidia-resume`, que guardam e devolvem a memória de vídeo. O alarme se marca à parte (`rtcwake -m no -s <segundos>`), antes de suspender.

> 📝 **O programa não sabe disso.** Nada no código liga, desliga ou suspende a máquina. Para ele, uma máquina que dormiu é só um tempo sem rodar: ao acordar, o laço continua, lê o plano no site e segue.

## Checklist final

- [ ] `nvidia-smi` no host mostra a placa e a versão do driver.
- [ ] `dpkg -l 'libnvidia-gl-*'` mostra a mesma versão em `amd64` e em `i386`.
- [ ] `ssh <usuario>@<ip-da-maquina>` entra sem pedir a senha da conta.
- [ ] `id -nG` mostra o grupo `docker`, e `docker run --rm hello-world` funciona sem `sudo`.
- [ ] `docker compose version` responde.
- [ ] `docker info | grep -i runtimes` lista `nvidia`.
- [ ] `grep -n '^mode' /etc/nvidia-container-runtime/config.toml` mostra `mode = "legacy"`.
- [ ] O contêiner de teste roda `nvidia-smi`.
- [ ] O contêiner de teste encontra bibliotecas da NVIDIA em `i386-linux-gnu`.
- [ ] `sudo -k; sudo -n true` responde `a password is required` (o sudo sem senha saiu).
- [ ] (Opcional) O IP está reservado no roteador.

## E se...?

| Sintoma | Causa provável | Como confirmar | O que fazer |
|---|---|---|---|
| `nvidia-smi: command not found` | O driver não foi instalado | `dpkg -l 'nvidia-driver-*'` não lista nada | Refazer a etapa 7 |
| `NVIDIA-SMI has failed because it couldn't communicate with the NVIDIA driver` | O módulo do kernel não carregou: faltou reiniciar, ou o Secure Boot está ligado | `lsmod \| grep nvidia` vazio; `mokutil --sb-state` diz `SecureBoot enabled` | Reiniciar; desligar o Secure Boot na BIOS |
| `permission denied while trying to connect to the Docker daemon socket` | O usuário não está no grupo `docker`, ou a sessão é anterior à mudança | `id -nG` não mostra `docker` | `usermod -aG docker <usuario>`, sair e entrar de novo |
| `unknown or invalid runtime name: nvidia` | O toolkit não foi registrado no Docker | `docker info \| grep -i runtimes` sem `nvidia` | `nvidia-ctk runtime configure --runtime=docker` e reiniciar o Docker |
| O contêiner de teste roda `nvidia-smi`, mas não acha a biblioteca em `i386-linux-gnu` | Falta o pacote `:i386` no host, ou o `mode` não é `legacy` | `dpkg -l 'libnvidia-gl-*'`; `grep -n '^mode' ...` | Etapas 7 e 9 |
| O SSH parou de achar a máquina depois de uma queda de energia | O IP mudou (sem reserva) | A lista de aparelhos do roteador mostra o IP novo | Reservar o IP (etapa 5) |
| O `sudo` responde erro de sintaxe e não roda mais nada | Arquivo em `/etc/sudoers.d/` editado sem o `visudo` | A mensagem cita o arquivo e a linha | Corrigir pela tela da máquina, em modo de recuperação. É por isso que se usa `visudo` |

## ✅ Autoavaliação

1. Por que a máquina precisa de uma placa NVIDIA, e não de "qualquer placa de vídeo"?
   <details><summary>Resposta</summary>Porque as duas pontas dependem dela: o <code>ffmpeg</code> da captura codifica com <code>h264_nvenc</code> (o codificador das placas NVIDIA), e o contêiner recebe a placa pelo NVIDIA Container Toolkit (<code>runtime: nvidia</code>). O jogo também desenha por ela, via VirtualGL.</details>

2. O `nvidia-smi` funciona dentro do contêiner e o `ffmpeg` codifica pela placa, mas o jogo roda aos trancos, com a CPU alta e `GPU-Util` em 0%. Onde você olha primeiro?
   <details><summary>Resposta</summary>Nas bibliotecas de 32 bits. O jogo é de 32 bits; se o contêiner não as recebe, ele desenha por software, sem nenhuma mensagem. Confira o pacote <code>libnvidia-gl-&lt;versao&gt;:i386</code> no host e o <code>mode = "legacy"</code> em <code>/etc/nvidia-container-runtime/config.toml</code>, e recrie o contêiner.</details>

3. Por que o contêiner de teste usa a imagem `ubuntu:24.04`, que não tem `nvidia-smi`?
   <details><summary>Resposta</summary>Justamente por isso. Se o comando roda numa imagem que não o tem, quem o colocou lá foi o toolkit, montando os arquivos do driver do host. O teste prova a ponte, e não o conteúdo da imagem.</details>

4. O que muda se você esquecer de remover o sudo sem senha?
   <details><summary>Resposta</summary>Nada deixa de funcionar, e esse é o perigo: qualquer programa que rode como o seu usuário passa a poder virar root sem perguntar. Ele só existiu para a instalação andar sem parar a cada comando. Confira com <code>sudo -k; sudo -n true</code>, que deve responder <code>a password is required</code>.</details>

5. O IP reservado no roteador é opcional. Por quê?
   <details><summary>Resposta</summary>Porque nada de fora precisa encontrar a máquina: é ela que inicia as conexões com o site, com o servidor de jogo e com o YouTube. O IP fixo só facilita a <strong>sua</strong> entrada por SSH.</details>

6. Dá para ligar a máquina sozinha quando uma partida começa?
   <details><summary>Resposta</summary>Ligar, não: a máquina do projeto não tem Wake on LAN e não liga sozinha pelo relógio (testado em 2026-12-26). O que ela faz desde esse dia é <strong>dormir</strong> quando nada está em uso e acordar pelo relógio de meia em meia hora, numa janela da noite, para olhar se há partida. Uma partida que começa com ela dormindo espera o próximo despertar. Desde 2026-12-27, a partir da 00:00, ela desliga em vez de dormir, e só o botão a liga de novo.</details>
