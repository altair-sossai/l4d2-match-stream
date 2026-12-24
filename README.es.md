# L4D2 Match Stream

🌐 [English](README.md) | [Português](README.pt.md) | **Español**

[![Build and publish](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml)
[![Plugins](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml)

> [!WARNING]
> **Experimental.** Este proyecto todavía se está construyendo. Aún no transmitió una partida real, partes de él nunca se probaron (consulta [Qué se verificó](#qué-se-verificó)), y los ajustes, los nombres de los archivos y la forma de instalarlo van a cambiar en los próximos días. Todavía no cuentes con él.

Transmite las partidas de un servidor de Left 4 Dead 2 a YouTube desde dentro del juego, sin ninguna persona que lo opere. Un programa vigila el servidor, abre el juego cuando empieza una partida, entra como espectador, captura la pantalla y la envía a YouTube **con al menos un minuto de retraso**, para que la transmisión no se pueda usar para ver dónde está el otro equipo.

## Contenido

- [Cómo funciona](#cómo-funciona)
- [Qué hay en este repositorio](#qué-hay-en-este-repositorio)
- [Qué necesitas](#qué-necesitas)
- [La imagen del contenedor](#la-imagen-del-contenedor)
- [Instalación](#instalación)
- [Actualización por pipeline](#actualización-por-pipeline)
- [Ajustes](#ajustes)
- [El plugin](#el-plugin)
- [Desarrollo](#desarrollo)
- [Qué se verificó](#qué-se-verificó)
- [Licencia](#licencia)

## Cómo funciona

```
L4D2 PlayStats Hub ──(¿hay una partida?)──► L4D2 Match Stream ──(video con retraso)──► YouTube
                                                 │
                                                 ▼
                                        Left 4 Dead 2 (espectador)
                                                 ▲
                                                 │ a qué jugador mirar
                              servidor de juego + plugin l4d2_stream_camera
```

1. El programa le pide al [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub) el estado en vivo de un servidor de juego (`GET /api/v1/servers/{publicId}`).
2. Cuando el servidor tiene suficientes jugadores humanos durante suficiente tiempo, el programa inicia el juego con una cuenta de Steam usada solo para transmitir y se conecta al servidor.
3. En el servidor de juego, el plugin `l4d2_stream_camera` mueve esa cuenta a los espectadores y cambia su cámara entre los jugadores, en primera y tercera persona. Los jugadores pueden pedir un jugador con `!cam`. Cuando está cargado un modo de partida con el sistema de casters (ZoneMod y los demás), el plugin también registra la cuenta como caster, como hace `!cast`, y la reconecta una vez, para que los addons de la transmisión (un HUD, por ejemplo) se carguen y `!kickspecs` la deje en el servidor.
4. `ffmpeg` captura la pantalla y el sonido en fragmentos cortos en el disco.
5. Cada fragmento espera el retraso (un minuto por defecto) y luego se envía a YouTube. La transmisión en YouTube se crea cuando empieza la partida y se cierra cuando se envía el último fragmento.
6. Cuando la partida termina, el juego se cierra.

Un contenedor transmite un servidor de juego. Dos servidores necesitan dos contenedores y dos cuentas de Steam. Pueden compartir un canal de YouTube: YouTube permite varias transmisiones al mismo tiempo en un canal (10 como máximo, y 3 por cada clave de transmisión), así que cada contenedor crea su propia transmisión y usa su propia clave de transmisión, cuyo nombre da `Stream:Broadcast:YouTube:StreamTitle`. Dale a cada contenedor un valor distinto, o los dos enviarían su video con la misma clave. Dos transmisiones al mismo tiempo en un canal todavía no se probaron.

## Qué hay en este repositorio

| Carpeta | Qué tiene |
| --- | --- |
| `src/L4D2MatchStream` | El programa (worker de .NET 11). |
| `tests/L4D2MatchStream.Tests` | Pruebas unitarias. |
| `tests/container` | Prueba manual de la imagen del contenedor con un sustituto en lugar del juego. |
| `plugins` | El plugin de SourceMod `l4d2_stream_camera`, sus traducciones y ajustes de ejemplo. |
| `deploy` | Punto de entrada del contenedor, ajustes de la imagen y el archivo de Docker Compose. |
| `.github/workflows` | Los pipelines: compilación y pruebas, la imagen del contenedor y la comprobación del plugin compilado. |
| `wiki` | Documentación en profundidad, en portugués: cómo funciona cada parte, las tecnologías que hay detrás, cómo operarlo y qué se probó. Empieza por [`wiki/README.md`](wiki/README.md). |

## Qué necesitas

| Qué | Por qué |
| --- | --- |
| Una cuenta de Steam por cada servidor de juego que se transmite, usada solo para esto | Es el espectador que ve el público. Cada una debe tener Left 4 Dead 2, que es un juego de pago. |
| Un canal de YouTube con la transmisión en vivo activada | Un canal alcanza para todos los servidores. |
| Un proyecto de Google Cloud con **YouTube Data API v3** y un cliente de OAuth | El programa crea y cierra las transmisiones a través de ella. |
| Una máquina Linux con una tarjeta de video NVIDIA que queda encendida mientras hay partidas | Ejecuta un contenedor por cada servidor de juego. |
| [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub) con el módulo Servidor en vivo, y SourceMod en los servidores de juego | El programa se entera por el hub de cuándo hay una partida, y los plugins se ejecutan en el servidor de juego. |

## La imagen del contenedor

La imagen la construye GitHub Actions y se publica en el GitHub Container Registry:

```bash
docker pull ghcr.io/altair-sossai/l4d2-match-stream:latest
```

| Tag | Qué es |
| --- | --- |
| `latest` | El último commit de `main` que pasó las pruebas. |
| `sha-<commit>` | Un commit de `main`. |
| `<version>` | Una versión publicada, a partir de un tag `v<version>`. |

La imagen tiene el programa, `ffmpeg`, una pantalla virtual, el servidor de sonido y el instalador de Steam de Ubuntu. **No tiene el juego ni ninguna cuenta de Steam**: Steam se descarga a sí mismo y descarga Left 4 Dead 2 en el volumen del contenedor la primera vez, con la cuenta con la que inicias sesión. La imagen responde la pregunta de licencia del instalador de Steam, así que al usarla aceptas el [Acuerdo de Suscriptor a Steam](https://store.steampowered.com/subscriber_agreement/).

## Instalación

### 1. La máquina

- Una computadora con una tarjeta de video NVIDIA (el codificador que se usa es NVENC).
- Ubuntu Server 24.04, el controlador de NVIDIA, Docker y el [NVIDIA Container Toolkit](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/install-guide.html).
- Las bibliotecas de 32 bits del controlador de NVIDIA (`libnvidia-gl-<version>:i386`): el juego es un programa de 32 bits.
- `mode = "legacy"` en `/etc/nvidia-container-runtime/config.toml`. En el modo por defecto el contenedor recibe solo las bibliotecas de 64 bits del controlador, y el juego no sería dibujado por la tarjeta de video. Por el mismo motivo el archivo de Compose usa `runtime: nvidia`, y no `gpus`.
- Ubuntu 24.04 no deja que un programa dentro de un contenedor cree user namespaces, que Steam necesita. El archivo de Compose apaga los perfiles de seccomp y de AppArmor de Docker para el contenedor y libera sus rutas de sistema (`security_opt`), y Steam pasa a ejecutarse bajo el perfil de AppArmor `steam` que Ubuntu ya tiene. No hay que cambiar nada en la máquina.

### 2. El plugin, en cada servidor de juego

1. Copia el contenido de `plugins/left4dead2` sobre la carpeta `left4dead2` del servidor de juego.
2. Agrega `exec stream_camera.cfg` al final de `cfg/server.cfg`.
3. En L4D2 PlayStats Hub, abre el servidor de juego en la administración y completa **Cuenta de transmisión** con el SteamID64 de la cuenta que transmite. El servidor de juego necesita el plugin `l4d2_broadcast_accounts` del hub, que lee esa cuenta.
4. Los modos de partida descargan todos los plugins que no están en su lista. Agrega `sm plugins load optional/l4d2_broadcast_accounts.smx` y `sm plugins load l4d2_stream_camera.smx` a la lista de plugins de cada modo de partida que se transmite (`cfg/cfgogl/<mode>/shared_plugins.cfg` o `confogl_plugins.cfg`), o la cámara se detiene cuando se carga el modo de partida.

### 3. YouTube

1. El canal necesita tener la transmisión en vivo activada (YouTube tarda hasta 24 horas en permitir la primera).
2. En la consola de Google Cloud, crea un proyecto y habilita **YouTube Data API v3**.
3. Configura la pantalla de consentimiento de OAuth y publícala (**En producción**). En modo de prueba el acceso vence después de 7 días.
4. Crea un cliente de OAuth y obtén un refresh token para el canal con el alcance `https://www.googleapis.com/auth/youtube`.

### 4. El contenedor

```bash
cd deploy
cp server.env.example servidor-1.env
# completa servidor-1.env
docker compose up -d servidor-1
```

La primera vez, Steam necesita a una persona: define `VNC_PASSWORD` (hasta 8 caracteres) en el archivo `.env`, abre un túnel SSH al puerto 6081 de la máquina y abre `http://localhost:6081/vnc.html`. Acepta el instalador de Steam, espera la descarga, inicia sesión en Steam con la cuenta de transmisión y deja marcado "Remember me". Steam se inicia oculto: `docker compose exec servidor-1 steam steam://open/main` muestra su ventana y `docker compose exec servidor-1 steam steam://install/550` abre la instalación de Left 4 Dead 2. Steam instala el Steam Linux Runtime 1.0 junto con el juego, y el contenedor necesita los dos. El inicio de sesión y el juego quedan en el volumen del contenedor. Después, quita `VNC_PASSWORD`.

El programa no le pide a Steam que abra el juego: ejecuta `stream-game`, un script de la imagen que inicia el juego desde el volumen con las bibliotecas del Steam Linux Runtime 1.0 y, cuando `STREAM_GPU` es `1`, a través de VirtualGL. Steam solo tiene que estar abierto y con la sesión iniciada. Abierto por Steam, el juego queda esperando detrás de una ventana sobre shaders y dibuja sin la tarjeta de video. La salida del juego va a `game.log` en `/tmp/runtime-stream`.

## Actualización por pipeline

El workflow `Deploy to the homelab` (`.github/workflows/deploy.yml`) actualiza la máquina que ejecuta los contenedores. Se ejecuta cuando `Build and publish` termina en `main`, o a mano, en un runner de GitHub Actions instalado en esa máquina con la etiqueta `homelab`, en el entorno `homelab` del repositorio, que solo acepta `main`. Nadie tiene que aprobarlo.

Ejecuta `deploy/update.sh`, que copia `deploy/docker-compose.yml` a la carpeta de la instalación (`~/l4d2-match-stream`, o la de `STREAM_DIRECTORY`), descarga la imagen y recrea los servidores que están en ejecución. Un servidor que está en el aire solo se recrea cuando termina su transmisión. Los archivos `.env`, con los secretos, se quedan en la máquina: el workflow no lee ni cambia ninguno.

El runner pertenece al usuario que ejecuta los contenedores y no necesita derechos de administrador, salvo en el último comando, que lo mantiene en ejecución cuando nadie tiene una sesión abierta:

```bash
mkdir ~/actions-runner && cd ~/actions-runner
# descarga y descomprime el runner como GitHub muestra en Settings > Actions > Runners > New self-hosted runner
./config.sh --url https://github.com/<owner>/l4d2-match-stream --token <token> --name homelab --labels homelab

mkdir -p ~/.config/systemd/user
cp <repository>/deploy/github-runner.service ~/.config/systemd/user/
systemctl --user enable --now github-runner
sudo loginctl enable-linger $USER
```

Este repositorio es público, así que el runner nunca debe ejecutar el código de un pull request de otra persona: mantén `Require approval for all external contributors` en Settings > Actions > General y aprueba solo lo que hayas leído.

## Ajustes

Cada ajuste se puede dar como variable de entorno, con `__` entre los niveles (`Stream__Hub__Url`), o en el archivo JSON que se pasa con `--SettingsFile`.

| Ajuste | Por defecto | Qué es |
| --- | --- | --- |
| `Stream:Hub:Url` | | Dirección del hub. |
| `Stream:Hub:ServerPublicId` | | Identificador público del servidor de juego en el hub. |
| `Stream:Hub:PollInterval` | `00:00:10` | Tiempo entre dos preguntas al hub. |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Tiempo entre dos lecturas de las partidas del servidor, de donde salen el título y la descripción de la transmisión. |
| `Stream:Match:MinimumPlayers` | `6` | Jugadores humanos, supervivientes más infectados, para que una partida cuente. |
| `Stream:Match:StartAfter` | `00:00:30` | Tiempo con suficientes jugadores antes de que empiece la transmisión. |
| `Stream:Match:StopAfter` | `00:05:00` | Tiempo sin suficientes jugadores antes de que termine la transmisión. |
| `Stream:Game:Executable`, `Arguments` | | Cómo se inicia el juego. `{address}` y `{consolePort}` se reemplazan. |
| `Stream:Game:ProcessName` | | Nombre del proceso del juego, para saber que está abierto y para cerrarlo. |
| `Stream:Game:ConsolePort` | `27999` | Puerto de la consola del juego (`-netconport`). |
| `Stream:Game:ConnectedCommands` | | Comandos de consola que se envían una vez que el juego está en el servidor. |
| `Stream:Game:StartTimeout` | `00:03:00` | Tiempo que tiene el juego para entrar al servidor la primera vez. |
| `Stream:Game:CheckInterval` | `00:00:15` | Tiempo entre dos comprobaciones del juego y de la captura. |
| `Stream:Game:JoinTimeout` | `00:01:30` | Tiempo entre dos intentos de entrar de nuevo durante una transmisión. |
| `Stream:Capture:InputArguments` | | Argumentos de `ffmpeg` de las entradas de pantalla y de sonido. |
| `Stream:Capture:EncoderArguments` | | Argumentos de `ffmpeg` de los codificadores. El intervalo entre fotogramas clave debe ser `SegmentSeconds`. |
| `Stream:Capture:SegmentSeconds` | `2` | Duración de cada fragmento. |
| `Stream:Capture:Directory` | | Carpeta de los fragmentos que esperan el retraso. |
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` crea la transmisión a través de la API. `Rtmp` envía a `RtmpUrl`. |
| `Stream:Broadcast:Delay` | `00:01:00` | Con cuánto retraso ve el público la partida. El retraso definido para el servidor en el hub, cuando existe, se usa en su lugar. Queda siempre entre 1 y 15 minutos. |
| `Stream:Broadcast:Title` | `{campaign} {score} \| {server}` | Título de la transmisión. `{campaign}`, `{score}` (del juego en el aire, cuando termina su primer mapa), `{server}` y `{date}` se reemplazan. El título acompaña el juego durante la transmisión, con el mismo retraso del video. |
| `Stream:Broadcast:YouTube:ClientId`, `ClientSecret`, `RefreshToken` | | Acceso al canal. |
| `Stream:Broadcast:YouTube:StreamTitle` | `l4d2-match-stream` | Nombre de la clave de transmisión de este contenedor en el canal. El programa encuentra la clave con este nombre o la crea. Cada contenedor que comparte un canal necesita la suya. |
| `Stream:Broadcast:YouTube:Privacy` | `Public` | `Public`, `Unlisted` o `Private`. |
| `Stream:Broadcast:RtmpUrl` | | Adónde se envía el video cuando `Kind` es `Rtmp`. |

El contenedor también lee `VNC_PASSWORD` (enciende la pantalla remota), `STREAM_GPU` (`0` hace que el juego dibuje sin la tarjeta de video; Steam en sí nunca la usa) y `STREAM_STEAM` (`0` no inicia Steam).

## El plugin

`l4d2_stream_camera` solo actúa sobre la cuenta de transmisión elegida para el servidor de juego en L4D2 PlayStats Hub, que conoce por el plugin `l4d2_broadcast_accounts` del hub, y solo después de que Steam confirma la cuenta. Los plugins del hub dejan esa cuenta fuera de la cola, de la página del servidor en vivo y de los espectadores que esperan una plaza.

| ConVar | Por defecto | Qué es |
| --- | --- | --- |
| `stream_camera_enabled` | `1` | `0` apaga el plugin. |
| `stream_camera_min_seconds` / `stream_camera_max_seconds` | `15` / `30` | Tiempo que la cámara se queda en un jugador. |
| `stream_camera_third_person_chance` | `30` | Probabilidad, de 0 a 100, de tercera persona. |
| `stream_camera_infected_chance` | `30` | Probabilidad, de 0 a 100, de mostrar a un jugador infectado. |
| `stream_camera_requests` | `1` | Permite que los jugadores usen `!cam`. |
| `stream_camera_request_seconds` | `60` | Tiempo que la cámara se queda en el jugador pedido. |
| `stream_camera_request_cooldown` | `30` | Tiempo que un jugador espera para pedir de nuevo. |
| `stream_camera_caster` | `1` | Registra las cuentas de transmisión como casters cuando el modo de partida tiene el sistema de casters, y las reconecta una vez para que sus addons se carguen. |

Los jugadores escriben `!cam rochelle`, `!cam <parte de un nombre>` o `!cam auto` en el chat.

Los addons de la transmisión van en la carpeta `left4dead2/addons` del juego, dentro del volumen del contenedor. El servidor solo deja que se carguen para los casters, y solo mientras hay un modo de partida cargado.

Compilación: `plugins/build.ps1` (Windows) o `plugins/build.sh` (Linux), con `SPCOMP` apuntando al compilador de SourceMod 1.12.

## Desarrollo

```bash
dotnet build
dotnet test
```

Para probar la imagen sin el juego, con una ventana sustituta, un archivo en lugar del hub y un servidor RTMP local en lugar de YouTube:

```bash
cd tests/container
docker compose up --build
# míralo: ffplay rtmp://localhost:1936/live/servidor-test
# termina la partida: cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

El video lleva escrita la hora en que se capturó, para compararla con el reloj.

### Pipelines

| Workflow | Cuándo | Qué hace |
| --- | --- | --- |
| **Build and publish** (`build.yml`) | Pull requests, commits en `main` y tags `v*`, salvo los cambios solo en la documentación o en el plugin | Compila el programa y ejecuta las pruebas unitarias, luego construye la imagen del contenedor. En `main` y en los tags también publica la imagen. |
| **Plugins** (`plugins.yml`) | Cambios en `plugins` | Compila el plugin con SourceMod 1.12.0.7260 y falla cuando el `.smx` que está en el repositorio no es el resultado de la fuente que está en el repositorio. |

La imagen siempre va al GitHub Container Registry, con el token del workflow. También va a Docker Hub, como `<user>/l4d2-match-stream`, cuando el repositorio tiene la variable `DOCKERHUB_USERNAME` y el secreto `DOCKERHUB_TOKEN` (un token de acceso de esa cuenta con permiso de escritura).

## Qué se verificó

| Parte | Estado |
| --- | --- |
| Detección de partidas, estados de la sesión, cola del retraso, solicitudes a YouTube | Pruebas unitarias. |
| Plugin: espectador, cambio de cámara, `!cam` | Probado en un servidor de juego local con bots. |
| Plugin: registro como caster y reconexión en ZoneMod | Probado en un servidor de juego local en ZoneMod, con una cuenta de transmisión real que entró desde el contenedor. La carga de los addons después de eso **no se probó**. |
| Juego controlado por el puerto de la consola | Probado en Windows. |
| Captura, retraso de un minuto, fin de la partida, juego o captura que se detiene | Probado en Windows contra un servidor RTMP local. |
| Imagen del contenedor: pantalla, sonido, captura, retraso | Probado con un sustituto en lugar del juego. |
| Dos transmisiones al mismo tiempo en un canal de YouTube | **No se probó.** |
| Cliente de Steam dentro del contenedor | Probado en Ubuntu Server 24.04: se instala, inicia sesión, guarda la sesión en el volumen y descarga el juego. Steam en sí dibuja sin la tarjeta de video. |
| El juego dentro del contenedor | Probado en la misma máquina contra un servidor de juego local en ZoneMod: el programa abrió el juego, la cuenta entró y se quedó en los espectadores, la cámara siguió a un jugador, y el video llegó a un servidor RTMP local en 1280x720 con sonido, un minuto atrasado. Cuando la partida terminó, la transmisión siguió hasta que la cola se vació y el juego se cerró. |
| NVENC dentro del contenedor | Probado en Ubuntu Server 24.04 con una GTX 1060 y el controlador 580. |
| Dibujo por la tarjeta de video dentro del contenedor (VirtualGL) | Probado con el juego, en la misma máquina. |
| API de YouTube contra el servicio real | **No se probó.** |

## Licencia

El programa está bajo la [licencia MIT](LICENSE). El plugin está bajo la [GPL-3.0](plugins/LICENSE), como exige SourceMod.
