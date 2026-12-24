# Primeira configuração

[← Preparar a máquina](01-preparar-a-maquina.md) · [Início](../README.md) · Próximo: [Canal do YouTube →](03-canal-do-youtube.md)

> Conferida contra o código em 2026-12-24.

> **Em uma frase:** para cada servidor de jogo transmitido, você cria uma conta Steam só para isso, registra a conta no site, sobe o contêiner com um freio de mão (`MinimumPlayers=99`), entra na Steam uma única vez pela tela remota, instala o jogo, e só então tira a senha da tela remota e solta o freio.

Referências no repositório: [`README.md`](../../README.md) (seções *Installing* e *Settings*), [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml), [`deploy/server.env.example`](../../deploy/server.env.example), [`deploy/docker/entrypoint.sh`](../../deploy/docker/entrypoint.sh) e [`deploy/docker/game.sh`](../../deploy/docker/game.sh).

⚠️ Os comandos `docker ...` rodam **na máquina**, por SSH, dentro da pasta do Compose. Os de `ssh -L` e `scp` rodam **no seu computador**. Os de `sm ...` rodam no console do **servidor de jogo**. A senha da conta Steam e o código do Steam Guard são digitados **por uma pessoa**, na tela remota; eles nunca vão para um arquivo.

### Os conceitos, do zero

| Termo | O que é | Aqui |
|---|---|---|
| **Conta de transmissão** | Uma conta Steam usada só para assistir e transmitir | O espectador que o público vê. Uma por servidor de jogo |
| **SteamID64** | O número de 17 dígitos que identifica uma conta Steam | O que se cadastra no site |
| **Steam Guard** | A segunda etapa do login da Steam: um código enviado por e-mail ou gerado no celular | Pedido no primeiro login dentro do contêiner |
| **Volume** | Uma pasta que o Docker guarda fora do contêiner e que sobrevive quando o contêiner é recriado | `servidor-1-home`, montado em `/home/stream`: guarda o login da Steam e o jogo |
| **`env_file`** | Um arquivo de texto com `NOME=valor` que o Compose transforma em variáveis de ambiente | `servidor-1.env`: toda a configuração de um contêiner |
| **VNC / noVNC** | VNC é um protocolo para ver e controlar uma tela a distância; noVNC é um cliente VNC que roda no navegador | A "tela remota": como você enxerga a tela virtual do contêiner |
| **Túnel SSH** | Uma porta do seu computador ligada, por dentro da conexão SSH, a uma porta da máquina | Como a tela remota chega ao seu navegador sem ficar exposta na rede |
| **URL `steam://`** | Um endereço que a Steam entende como comando | `steam://open/main` e `steam://install/550` |
| **Steam Linux Runtime 1.0** | Um pacote da Steam com as bibliotecas antigas de 32 bits de que os jogos antigos precisam | Instalado junto com o jogo; o contêiner precisa dos dois |

## O roteiro em um desenho

```mermaid
flowchart TD
    A["1. Criar a conta Steam<br/>de transmissão"] --> B["2. Registrar a conta no site<br/>(Conta de transmissão)"]
    B --> C["3. Plugins no servidor de jogo"]
    C --> D["4. Pasta com o Compose e o .env<br/>MinimumPlayers=99 e VNC_PASSWORD"]
    D --> E["5. Subir o contêiner"]
    E --> F["6. Abrir a tela remota<br/>(túnel SSH + noVNC)"]
    F --> G["7. Login na Steam<br/>(a pessoa digita)"]
    G --> H["8. Abrir a janela da Steam<br/>e instalar o jogo"]
    H --> I{"9. Jogo e Steam Linux<br/>Runtime 1.0 instalados?"}
    I -- "não" --> H
    I -- "sim" --> J["10. Tirar a senha do VNC"]
    J --> K["11. Baixar o MinimumPlayers"]
```

E quem fala com quem, na ordem do tempo:

```mermaid
sequenceDiagram
    actor P as Você
    participant S as Site (hub)
    participant G as Servidor de jogo
    participant C as Contêiner
    participant ST as Steam
    P->>ST: cria a conta e compra o jogo
    P->>S: cadastra o SteamID64 em Conta de transmissão
    G->>S: GET /api/broadcast-accounts (a cada 5 min)
    S-->>G: a lista com o SteamID64 da conta
    P->>C: docker compose up -d servidor-1 (MinimumPlayers=99)
    C->>ST: baixa o cliente da Steam para o volume
    P->>C: túnel SSH + tela remota
    P->>ST: senha e Steam Guard, digitados na tela remota
    P->>C: steam://install/550
    ST-->>C: jogo + Steam Linux Runtime 1.0 no volume
    P->>C: tira VNC_PASSWORD e baixa MinimumPlayers
    Note over C,S: daqui em diante o contêiner pergunta ao site,<br/>a cada 10 s, se há partida
```

> 💡 **Analogia.** É a instalação de um caixa eletrônico. O técnico (você) abre o equipamento uma vez, com a chave (a senha do VNC), configura, tranca e leva a chave embora. Depois disso a máquina trabalha sozinha. A analogia deixa de valer num ponto: aqui a "chave" não fica guardada com ninguém, ela deixa de existir. Sem `VNC_PASSWORD`, o serviço de tela remota nem é iniciado.

## 1. Criar a conta Steam de transmissão

Crie uma conta Steam nova para **cada** servidor de jogo que será transmitido.

| Regra | Por quê |
|---|---|
| **Uma conta por servidor** | Uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Dois servidores transmitidos ao mesmo tempo pedem duas contas |
| **Com o jogo comprado** | O espectador é um cliente real do jogo, e o Left 4 Dead 2 é pago |
| **Só para isso** | A sessão dessa conta fica gravada no volume de uma máquina que roda sozinha, num contêiner com o isolamento afrouxado (veja [Pontos de atenção](../06-pontos-de-atencao.md)). Uma conta sem amigos, sem inventário e sem outros jogos não tem o que perder |

Três cuidados práticos:

- **Guarde o acesso ao e-mail da conta.** No primeiro login dentro do contêiner a Steam pede o código do Steam Guard, que numa conta nova chega por e-mail.
- **Anote o SteamID64.** É o número de 17 dígitos da conta; ele aparece no endereço do perfil (`https://steamcommunity.com/profiles/<SteamID64>`).
- **Conta nova é "limitada", e isso não atrapalha.** A Steam restringe recursos de comunidade (como enviar pedidos de amizade) em contas que ainda não gastaram um valor mínimo na loja. Nada disso é usado aqui: a conta só precisa ter o jogo, entrar num servidor e assistir.

📚 [Steam: contas de usuário limitadas](https://help.steampowered.com/pt-br/faqs/view/71D3-35C2-AD96-AA3A)

## 2. Registrar a conta no site

No site (o L4D2 PlayStats Hub), abra a **Administração**, entre na página do servidor de jogo e vá à aba **Transmissão** (*Broadcast*, em inglês). Preencha **Conta de transmissão (opcional)** com o SteamID64 ou com o link do perfil, e salve.

O que esse campo muda:

- o servidor de jogo passa a saber qual jogador é a conta de transmissão (pelo plugin `l4d2_broadcast_accounts`, que pergunta ao site);
- a conta não aparece entre os espectadores da página ao vivo do servidor nem na resposta da API pública;
- num jogo de campeonato com "só os participantes entram", a conta é liberada junto com a equipe do campeonato.

Na mesma aba, logo abaixo, fica o campo **Atraso da transmissão, em segundos (opcional)**, salvo pelo mesmo botão. Aceita um número inteiro de **60 a 900**, ou vazio:

| Campo | O que acontece |
|---|---|
| Vazio | O atraso é o do `.env` (`Stream__Broadcast__Delay`, padrão 1 minuto) |
| Com um número | Esse número vale para as transmissões **deste** servidor e vence o `.env`. O programa lê o valor quando a transmissão começa: mudar o campo no meio de uma partida só vale para a próxima |

Como o programa chega a esse número está em [Diretor da sessão](../03-codigo/07-diretor-da-sessao.md#de-onde-vem-o-atraso). No teste de 2026-12-24, com um site de mentira respondendo 90 segundos, o log disse `It reaches the viewers 00:01:30 late.` e o vídeo começou a sair 93 s depois da captura. O campo do site de verdade não foi usado nesse teste.

O **identificador público** do servidor (o texto que aparece na aba de detalhes e que nunca muda) é o valor que vai em `Stream__Hub__ServerPublicId`, na etapa 4. Anote-o.

## 3. Os plugins no servidor de jogo

Dois plugins fazem o servidor de jogo cooperar com a transmissão:

| Plugin | De onde vem | O que faz | Detalhes |
|---|---|---|---|
| `l4d2_broadcast_accounts` | Pasta `plugins/` do L4D2 PlayStats Hub, em `plugins/optional` | Lê do site qual é a conta de transmissão e responde aos outros plugins "este jogador é a conta?" | [Plugin broadcast accounts e imunidade](../03-codigo/10-plugin-broadcast-accounts-e-imunidade.md) |
| `l4d2_stream_camera` | Pasta [`plugins/`](../../plugins) deste repositório | Mantém a conta nos espectadores e escolhe o jogador que a câmera mostra | [Plugin stream camera](../03-codigo/09-plugin-stream-camera.md) |

O passo a passo do README:

1. Copie o conteúdo de `plugins/left4dead2` deste repositório por cima da pasta `left4dead2` do servidor de jogo.
2. Acrescente `exec stream_camera.cfg` ao fim de `cfg/server.cfg`.
3. Os modos de partida (ZoneMod e os outros) **descarregam todo plugin que não está na lista deles**. Acrescente estas duas linhas à lista de plugins de cada modo transmitido (`cfg/cfgogl/<modo>/shared_plugins.cfg` ou `confogl_plugins.cfg`), com a do `l4d2_broadcast_accounts` antes da fila:

   ```text
   sm plugins load optional/l4d2_broadcast_accounts.smx
   sm plugins load l4d2_stream_camera.smx
   ```

Nos servidores da comunidade, o repositório `l4d2-zone-server` já traz essas linhas nas listas dos modos.

**Como conferir**, no console do servidor de jogo, com um modo de partida carregado:

```text
sm plugins list
```

Os dois plugins devem aparecer na lista. O `l4d2_broadcast_accounts` guarda a resposta do site em `addons/sourcemod/data/l4d2_broadcast_accounts_<porta>.txt`: se o SteamID64 estiver nesse arquivo, o caminho site → servidor de jogo está funcionando.

> ⚠️ **Atenção.** Se a câmera funciona antes do `!forcematch` e para depois, as duas linhas faltam na lista de plugins do modo. É o tropeço mais comum desta etapa.

## 4. A pasta com o Compose e o `.env`

### Os arquivos

Na máquina, crie uma pasta e leve para ela dois arquivos da pasta [`deploy/`](../../deploy) do repositório. **No seu computador**, a partir da raiz do repositório:

```powershell
ssh <usuario>@<ip-da-maquina> "mkdir -p ~/l4d2-match-stream"
scp deploy/docker-compose.yml deploy/server.env.example <usuario>@<ip-da-maquina>:l4d2-match-stream/
```

**Na máquina:**

```bash
cd ~/l4d2-match-stream
cp server.env.example servidor-1.env
chmod 600 servidor-1.env
```

O `chmod 600` deixa o arquivo legível só para o seu usuário: ele vai guardar a senha da tela remota e, mais tarde, o token do YouTube.

> ⚠️ **Atenção.** O nome da pasta vira o nome do **projeto** do Compose, e o projeto dá nome aos volumes (`l4d2-match-stream_servidor-1-home`). Se você renomear a pasta, o Compose cria volumes novos e vazios: o login da Steam e o jogo "somem" (continuam no volume antigo). Escolha o nome uma vez.
>
> `~/l4d2-match-stream` é também a pasta em que o [deploy por pipeline](06-deploy-por-pipeline.md) procura a instalação. Para usar outra pasta, existe a variável `STREAM_DIRECTORY`.

### O que o Compose descreve

O [`deploy/docker-compose.yml`](../../deploy/docker-compose.yml) tem um bloco comum (`x-stream`) e um serviço por servidor de jogo:

| Linha | O que faz | Por quê |
|---|---|---|
| `image: ghcr.io/altair-sossai/l4d2-match-stream:latest` | A imagem publicada pelo GitHub Actions | Veja [Pipelines](05-pipelines.md) |
| `restart: unless-stopped` | O Docker sobe o contêiner de novo se ele cair e no boot da máquina, a menos que você o tenha parado | A transmissão não depende de alguém ligar nada |
| `shm_size: 1gb` | Memória compartilhada (`/dev/shm`) de 1 GB, no lugar dos 64 MB padrão do Docker | A interface da Steam é feita com um motor de navegador, e navegadores usam bastante memória compartilhada |
| `runtime: nvidia` | Cria o contêiner pelo NVIDIA Container Toolkit | A placa de vídeo dentro do contêiner ([Preparar a máquina](01-preparar-a-maquina.md)) |
| `security_opt` (três linhas) | Desliga os perfis seccomp e AppArmor do Docker e libera os caminhos de sistema | A Steam precisa criar *user namespaces* (caso 1 em [E se...?](#e-se)) |
| `env_file: servidor-1.env` | As variáveis deste contêiner | Uma configuração por servidor |
| `ports: "127.0.0.1:6081:6080"` | A porta 6080 do contêiner aparece na 6081 da máquina, **só no loopback** | A tela remota não fica visível na rede |
| `volumes: servidor-1-home:/home/stream` | O volume com a Steam, o login e o jogo | Sobrevive a recriações e a imagens novas |

### Cada variável do `.env`

Toda configuração do programa pode vir como variável de ambiente. A regra é a do .NET: `Stream:Hub:Url` vira `Stream__Hub__Url`, com dois sublinhados no lugar de cada `:`. As durações usam o formato `hh:mm:ss`. O que está no `.env` **vence** o `appsettings.json` da imagem.

| Variável | Exemplo | O que é |
|---|---|---|
| `TZ` | `America/Sao_Paulo` | O fuso horário do contêiner. Vale para o horário dos logs e para a `{date}` do título da transmissão |
| `VNC_PASSWORD` | (vazio) | Com valor, liga a tela remota com essa senha (até 8 caracteres; o protocolo VNC ignora o resto). Vazio, a tela remota **não é iniciada**. O script de entrada apaga a variável do ambiente depois de usá-la: o programa, a Steam e o jogo não a enxergam |
| `Stream__Hub__Url` | `https://l4d2.com.br` | O endereço do site |
| `Stream__Hub__ServerPublicId` | `<identificador-do-servidor>` | O identificador público do servidor de jogo no site (etapa 2) |
| `Stream__Broadcast__Kind` | `YouTube` | `YouTube` cria a transmissão pela API. `Rtmp` envia para um endereço fixo (`Stream__Broadcast__RtmpUrl`), usado nos testes |
| `Stream__Broadcast__Delay` | `00:01:00` | O atraso com que o público vê a partida, **quando o site não define outro**. O administrador pode definir o atraso de cada servidor no site (aba **Transmissão** do servidor, de 60 a 900 segundos), e esse valor vence o do `.env`. De um jeito ou de outro, o programa não aceita menos de 1 minuto nem mais de 15. Um minuto é o mínimo combinado contra *ghosting* |
| `Stream__Broadcast__Title` | `{campaign} {score} \| {server}` | O molde do título da transmissão. `{campaign}` é a campanha em jogo, `{score}` o placar que o site já publicou (vazio enquanto não há), `{server}` o nome do servidor no site e `{date}` a data e a hora locais do começo. O título é reescrito durante a transmissão: veja [Título e descrição da transmissão](../03-codigo/12-titulo-e-descricao-da-transmissao.md) |
| `Stream__Broadcast__YouTube__ClientId` | (vazio) | O cliente OAuth ([Canal do YouTube](03-canal-do-youtube.md)) |
| `Stream__Broadcast__YouTube__ClientSecret` | (vazio) | O segredo do cliente OAuth |
| `Stream__Broadcast__YouTube__RefreshToken` | (vazio) | O token que dá ao programa acesso ao canal |
| `Stream__Broadcast__YouTube__StreamTitle` | `servidor-1` | O nome da chave de transmissão **deste** contêiner no canal. Cada contêiner precisa de um nome diferente |
| `Stream__Broadcast__YouTube__Privacy` | `Public` | `Public`, `Unlisted` ou `Private` |

Três variáveis não estão no exemplo, mas você vai usar:

| Variável | Padrão | O que é |
|---|---|---|
| `Stream__Match__MinimumPlayers` | `6` | Quantos jogadores humanos (sobreviventes mais infectados) fazem uma partida contar |
| `Stream__Match__StartAfter` | `00:00:30` | Quanto tempo com jogadores suficientes antes de começar |
| `Stream__Match__StopAfter` | `00:05:00` | Quanto tempo sem jogadores suficientes antes de encerrar |

A tabela completa, com as configurações do jogo e da captura, está no [`README.md`](../../README.md) (seção *Settings*) e em [Inicialização e configuração](../03-codigo/01-inicializacao-e-configuracao.md).

### A fase de preparação: `MinimumPlayers=99`

Antes de subir o contêiner pela primeira vez, acrescente esta linha ao `servidor-1.env` e preencha a senha da tela remota:

```ini
VNC_PASSWORD=<senha-de-ate-8-caracteres>
Stream__Match__MinimumPlayers=99
```

Um servidor de versus tem no máximo 8 jogadores humanos nos times. Com o mínimo em 99, o detector de partida **nunca** considera que há partida, e o programa nunca abre o jogo. É o freio de mão.

Por que isso importa:

- o jogo ainda não está instalado, e cada tentativa de abri-lo encheria o log de erros;
- você vai estar com a janela da Steam aberta, e o jogo não pode aparecer por cima no meio do login;
- com as credenciais do YouTube preenchidas, uma partida qualquer criaria uma transmissão pública antes de você ter visto a imagem.

Durante a preparação os campos do YouTube podem ficar vazios: o programa só fala com o YouTube quando uma partida começa, e com o freio puxado nenhuma começa.

## 5. Subir o contêiner

```bash
docker compose up -d servidor-1
docker compose ps
docker compose logs servidor-1
```

| Comando | O que faz | O que esperar |
|---|---|---|
| `up -d servidor-1` | Baixa a imagem (na primeira vez), cria o volume e o contêiner e o inicia em segundo plano (`-d`) | Linhas `Pulled`, `Created`, `Started` |
| `ps` | Lista os contêineres do projeto | `servidor-1` com estado `running` e a porta `127.0.0.1:6081->6080/tcp` |
| `logs servidor-1` | Mostra o que o contêiner escreveu | A linha `Application started` do programa e mais nada: com o freio puxado, ele só observa |

> ⚠️ **Atenção.** Diga sempre o nome do serviço no `up`. O arquivo descreve também o `servidor-2`, que aponta para um `servidor-2.env` que você ainda não criou. `docker compose up -d` sem nome tenta subir os dois e para com `env file ... servidor-2.env not found`. Com o nome, o Compose só lê o `.env` do serviço pedido. (Conferido em simulação, com `--dry-run`, no Compose v5.8.1.)

Se o `up` responder `denied` ou `unauthorized` ao baixar a imagem, veja [Pipelines](05-pipelines.md).

## 6. Abrir a tela remota

A tela do contêiner é virtual: não há monitor. Para vê-la, a imagem traz um servidor VNC e o noVNC, que só são iniciados quando `VNC_PASSWORD` tem valor.

```mermaid
flowchart LR
    B["Navegador<br/>http://localhost:6081/vnc.html"] -- "porta 6081 local" --> T["Túnel SSH<br/>(ssh -L)"]
    T -- "conexão SSH criptografada" --> H["Máquina<br/>127.0.0.1:6081"]
    H -- "porta publicada pelo Docker" --> W["websockify + noVNC<br/>porta 6080 do contêiner"]
    W --> V["x11vnc<br/>localhost:5900, com senha"]
    V --> X["Xvfb<br/>tela virtual :0, 1280x720"]
```

São três trancas, uma dentro da outra:

1. A porta só existe em `127.0.0.1` da máquina: ninguém na rede chega nela.
2. Para alcançar o `127.0.0.1` da máquina você precisa do SSH, isto é, da sua chave.
3. O VNC ainda pede a senha.

**No seu computador**, abra o túnel e deixe a janela aberta:

```powershell
ssh -L 6081:127.0.0.1:6081 <usuario>@<ip-da-maquina>
```

`-L 6081:127.0.0.1:6081` quer dizer: "a porta 6081 **do meu computador** leva à porta 6081 de `127.0.0.1` **visto pela máquina**". Depois abra no navegador:

```text
http://localhost:6081/vnc.html
```

Clique em **Connect** e digite a senha do `VNC_PASSWORD`.

**Como conferir.** Você vê uma tela preta de 1280x720 e, em seguida, as janelas do instalador da Steam. Se a página não abrir, o túnel não está de pé ou o `VNC_PASSWORD` está vazio.

Os fundamentos (Xvfb, VNC, noVNC) estão em [Tela virtual, som e tela remota](../02-fundamentos/02-tela-virtual-som-e-tela-remota.md).

## 7. Login na Steam

Na primeira vez, o instalador da Steam do Ubuntu se apresenta, baixa o cliente de verdade para o volume e abre a janela de login. Pela tela remota:

1. Aceite o instalador da Steam e espere o download terminar.
2. Na janela de login, digite o usuário e a senha da **conta de transmissão**.
3. Digite o código do **Steam Guard** quando ele for pedido.
4. Deixe **Remember me** marcado. É isso que grava a sessão no volume, para a Steam entrar sozinha nas próximas vezes.

> ⚠️ **Atenção.** Quem digita a senha e o código é **você**, na tela remota. Eles não vão para o `.env`, para um script nem para uma conversa. O que fica gravado no volume é a sessão que a própria Steam guarda, e não a senha.

A imagem responde sozinha à pergunta de licença do instalador da Steam do Ubuntu. Ao usá-la, você aceita o [Acordo de Assinatura do Steam](https://store.steampowered.com/subscriber_agreement/).

## 8. Abrir a janela da Steam e instalar o jogo

Depois do login, a tela pode ficar vazia. É o esperado: o contêiner inicia a Steam com `-silent`, que a deixa escondida, e na tela virtual não existe bandeja do sistema para clicar no ícone. As janelas são abertas por **URLs `steam://`**, pedidas de outra sessão SSH:

```bash
docker compose exec servidor-1 steam steam://open/main
docker compose exec servidor-1 steam steam://install/550
```

`docker compose exec servidor-1 <comando>` roda um comando dentro do contêiner que já está de pé. Chamar `steam` com uma URL não abre uma segunda Steam: entrega a URL à que já está rodando. A primeira mostra a janela principal. A segunda abre a instalação do aplicativo **550**, que é o identificador do Left 4 Dead 2 na Steam. Confirme a instalação na tela remota e acompanhe o download na janela da Steam.

A Steam instala o **Steam Linux Runtime 1.0** junto com o jogo. O contêiner precisa dos dois: o jogo é antigo e depende de bibliotecas de 32 bits que o Ubuntu 24.04 não tem mais, e é esse runtime que as traz (a explicação está em [Steam e o jogo no Linux](../02-fundamentos/04-steam-e-o-jogo-no-linux.md)).

## 9. Conferir: o jogo e o Steam Linux Runtime 1.0

Espere o download chegar a 100% na janela da Steam. Depois confira as duas pastas:

```bash
docker compose exec servidor-1 sh -c 'ls "$HOME/.steam/debian-installation/steamapps/common"'
```

A lista deve ter `Left 4 Dead 2` e `SteamLinuxRuntime`. O teste abaixo repete exatamente o que o script que abre o jogo ([`deploy/docker/game.sh`](../../deploy/docker/game.sh)) exige antes de começar:

```bash
docker compose exec servidor-1 sh -c 'cd "$HOME/.steam/debian-installation/steamapps/common" && test -x "Left 4 Dead 2/hl2.sh" && test -x "SteamLinuxRuntime/steam-runtime/run.sh" && echo "jogo e runtime instalados"'
```

A resposta esperada é `jogo e runtime instalados`. Sem resposta, um dos dois arquivos falta: volte à etapa 8.

> 🧪 **Experimente.** Antes de tirar a senha da tela remota, prove que o login sobrevive. Reinicie o contêiner (`docker compose restart servidor-1`), reconecte a tela remota e peça `steam steam://open/main` de novo. A janela principal deve aparecer **sem** pedir login. Se pedir, o **Remember me** não estava marcado.

## 10. Tirar a senha do VNC

A tela remota só era necessária para o login. No `servidor-1.env`, deixe a linha vazia:

```ini
VNC_PASSWORD=
```

E recrie o contêiner:

```bash
docker compose up -d servidor-1
```

O `up` percebe que a configuração mudou e **recria** o contêiner. O login e o jogo continuam lá, porque moram no volume.

> ⚠️ **Atenção.** `docker compose restart` **não** relê o `.env`: ele reinicia o mesmo contêiner, com as variáveis antigas. Para uma mudança no `.env` valer, o comando é `docker compose up -d servidor-1`.

**Como conferir**, na máquina:

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:6081/vnc.html
```

Com a tela remota ligada, a resposta é `200`. Depois de tirar a senha, é `000`: a porta continua publicada pelo Docker, mas não há mais nada escutando dentro do contêiner. Feche também o túnel SSH no seu computador.

## 11. Baixar o `MinimumPlayers`

Só agora solte o freio. No `servidor-1.env`, apague a linha `Stream__Match__MinimumPlayers=99` (o padrão volta a ser `6`) ou ponha o valor que quiser, e aplique:

```bash
docker compose up -d servidor-1
docker compose logs -f servidor-1
```

O `-f` acompanha o log ao vivo (`Ctrl+C` sai do acompanhamento, sem parar o contêiner). Na próxima partida com jogadores suficientes, as linhas `A match started on ...` e `The game was started to join ...` aparecem. O que cada linha significa está no [Runbook](04-runbook.md).

> ⚠️ **Atenção.** Com `Stream__Broadcast__Kind=YouTube`, soltar o freio só faz sentido depois de [Canal do YouTube](03-canal-do-youtube.md): sem as credenciais, o jogo abre e conecta, mas a criação da transmissão falha a cada tentativa. Para ensaiar antes disso, o caminho é o do [teste ponta a ponta](../05-testes/02-teste-ponta-a-ponta.md): `Kind=Rtmp` apontando para um servidor RTMP local.

## Um segundo servidor de jogo

Repita a página inteira com tudo em dobro: outra conta Steam, outro cadastro no site, `servidor-2.env` com outro `ServerPublicId` e outro `StreamTitle`, e o serviço `servidor-2`, que já está no Compose com a tela remota na porta **6082** e o volume `servidor-2-home`. Os dois contêineres podem usar o mesmo canal do YouTube. Duas transmissões ao mesmo tempo: **não testado**.

## E se...?

Os três primeiros casos aconteceram de verdade durante a montagem. A investigação de cada um está contada no [Runbook](04-runbook.md).

| Sintoma | Causa | Como confirmar | O que fazer |
|---|---|---|---|
| **Caso 1.** A Steam mostra `Steam now requires user namespaces to be enabled` e não abre | A Steam atual roda dentro de um contêiner próprio e precisa criar *user namespaces*. O Ubuntu 24.04 restringe isso, e o perfil padrão do Docker bloqueia `mount` | `docker inspect --format '{{.HostConfig.SecurityOpt}}' <nome-do-conteiner>` não mostra as três opções | Usar o `docker-compose.yml` atual: `seccomp:unconfined`, `apparmor:unconfined` e `systempaths=unconfined`. Nada muda no host |
| **Caso 2.** Depois do login, a janela da Steam fica **preta** | O cliente novo da Steam (64 bits) morre quando é iniciado por baixo do VirtualGL | `docker compose exec servidor-1 grep -c vglrun /usr/local/bin/stream-entrypoint` responde um número maior que `0` (imagem antiga) | Atualizar a imagem. Na atual, a Steam roda sempre sem VirtualGL; só o jogo usa a placa |
| **Caso 3.** O login deu certo e a tela ficou vazia, sem janela nenhuma | Não é defeito: a Steam inicia escondida (`-silent`) e a tela virtual não tem bandeja | A tela remota mostra só o fundo preto | `docker compose exec servidor-1 steam steam://open/main` |
| `env file ... servidor-2.env not found` | `docker compose up -d` sem o nome do serviço | A mensagem cita o arquivo | `docker compose up -d servidor-1`, ou criar o `servidor-2.env` |
| A página `vnc.html` não abre | Túnel SSH fechado, ou `VNC_PASSWORD` vazio | Na máquina, o `curl` da etapa 10 responde `000` | Reabrir o túnel; preencher a senha e rodar `up -d servidor-1` |
| O VNC recusa a senha | A senha tem mais de 8 caracteres e o que vale são os 8 primeiros | Tente só os 8 primeiros | Usar uma senha de até 8 caracteres |
| Mudei o `.env` e nada mudou | Foi usado `restart`, que não relê o arquivo | `docker compose exec servidor-1 env \| grep Stream__` mostra os valores antigos | `docker compose up -d servidor-1` |
| O log repete `The site answered NotFound for api/v1/servers/<identificador>.` | `Stream__Hub__ServerPublicId` errado | `curl -s -o /dev/null -w '%{http_code}\n' <Url>/api/v1/servers/<identificador>` responde `404` | Corrigir o identificador (etapa 2) |
| A Steam pede login de novo depois de recriar o contêiner | **Remember me** desmarcado, ou a pasta do Compose mudou de nome (volume novo) | `docker volume ls` mostra dois volumes `..._servidor-1-home` | Refazer as etapas 6 e 7; manter o nome da pasta |

## Checklist final

- [ ] A conta de transmissão existe, tem o jogo e é usada só para isso.
- [ ] O SteamID64 está em **Conta de transmissão** na página do servidor, no site.
- [ ] `sm plugins list` mostra `l4d2_broadcast_accounts` e `l4d2_stream_camera` com um modo de partida carregado.
- [ ] `servidor-1.env` tem permissão `600` e o `ServerPublicId` certo.
- [ ] O teste da etapa 9 responde `jogo e runtime instalados`.
- [ ] A Steam entra sozinha depois de um `restart`.
- [ ] `VNC_PASSWORD` está vazio, e o `curl` da etapa 10 responde `000`.
- [ ] O `MinimumPlayers=99` só saiu depois de tudo acima.

## ✅ Autoavaliação

1. Por que uma conta Steam por servidor de jogo, e não uma para todos?
   <details><summary>Resposta</summary>Porque uma conta Steam não abre o jogo em dois lugares ao mesmo tempo. Cada contêiner é um cliente real do jogo, com a sua conta. Duas partidas simultâneas pedem duas contas (e dois contêineres).</details>

2. O que o `Stream__Match__MinimumPlayers=99` garante durante a preparação?
   <details><summary>Resposta</summary>Que o detector de partida nunca fica ativo: um servidor de versus não chega a 99 jogadores humanos nos times. Sem partida, o programa não abre o jogo nem fala com o YouTube, e você pode instalar e testar sem que uma transmissão comece no meio.</details>

3. Você mudou o `VNC_PASSWORD` no `.env` e rodou `docker compose restart servidor-1`. A tela remota continuou igual. Por quê?
   <details><summary>Resposta</summary>O <code>restart</code> reinicia o mesmo contêiner, que já foi criado com as variáveis antigas. Quem relê o <code>.env</code> e recria o contêiner é <code>docker compose up -d servidor-1</code>.</details>

4. A tela remota está na porta 6081 da máquina. Por que ninguém na rede da sua casa consegue abri-la?
   <details><summary>Resposta</summary>Porque o Compose publica a porta só em <code>127.0.0.1</code>. Ela só existe para quem já está dentro da máquina, e por isso você chega nela pelo túnel SSH (que exige a sua chave). Além disso, o VNC pede senha, e sem <code>VNC_PASSWORD</code> o serviço nem é iniciado.</details>

5. Depois do login na Steam, a tela ficou vazia. O que aconteceu e como você abre a janela?
   <details><summary>Resposta</summary>Nada de errado: a Steam é iniciada com <code>-silent</code> e a tela virtual não tem bandeja. As janelas se abrem por URL: <code>docker compose exec servidor-1 steam steam://open/main</code>, e <code>steam://install/550</code> para a instalação do jogo.</details>

6. Por que o contêiner precisa do Steam Linux Runtime 1.0, se o jogo já está instalado?
   <details><summary>Resposta</summary>Porque o programa abre o jogo direto, sem pedir à Steam, e o jogo é um programa antigo de 32 bits que depende de bibliotecas que o Ubuntu 24.04 não tem mais. O <code>stream-game</code> roda o jogo dentro do <code>run.sh</code> desse runtime, e se recusa a começar se a pasta não existir.</details>

7. A senha da conta Steam fica guardada em algum arquivo?
   <details><summary>Resposta</summary>Não. Ela e o código do Steam Guard são digitados por uma pessoa, na tela remota, uma vez. O que fica no volume é a sessão que a própria Steam grava com o <strong>Remember me</strong>.</details>
