# L4D2 Match Stream

🌐 [English](README.md) | [Português](README.pt.md) | **Español**

[![Build and publish](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml)
[![Plugins](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml)

> [!WARNING]
> **Experimental.** Este proyecto todavía se está construyendo. Transmite las partidas de una comunidad desde el 2026-12-25, pero partes de él nunca se probaron (consulta [Qué se verificó](#qué-se-verificó)), y los ajustes, los nombres de los archivos y la forma de instalarlo todavía pueden cambiar. Todavía no cuentes con él.

Transmite las partidas de un servidor de Left 4 Dead 2 a YouTube desde dentro del juego, sin ninguna persona que lo opere. Un programa vigila el servidor, abre el juego cuando empieza una partida, entra como espectador, captura la pantalla y la envía a YouTube **con al menos un minuto de retraso**, para que la transmisión no se pueda usar para ver dónde está el otro equipo.

## Contenido

- [Cómo funciona](#cómo-funciona)
- [Qué hay en este repositorio](#qué-hay-en-este-repositorio)
- [Qué necesitas](#qué-necesitas)
- [La imagen del contenedor](#la-imagen-del-contenedor)
- [Instalación](#instalación)
- [Actualización](#actualización)
- [Ajustes](#ajustes)
- [El plugin](#el-plugin)
- [Desarrollo](#desarrollo)
- [Qué se verificó](#qué-se-verificó)
- [Créditos](#créditos)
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

1. El programa le pregunta al [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub), con la clave de transmisión de un servidor de juego, cómo se transmite ese servidor (`GET /api/broadcast/settings`), y luego le pide el estado en vivo del servidor (`GET /api/v1/servers/{publicId}`).
2. Cuando la transmisión está encendida y el servidor tiene un modo de partida cargado y suficientes jugadores humanos durante suficiente tiempo, el programa inicia el juego con una cuenta de Steam usada solo para transmitir y se conecta al servidor.
3. En el servidor de juego, el plugin `l4d2_stream_camera` mueve esa cuenta a los espectadores y cambia su cámara entre los jugadores: un superviviente en primera o tercera persona, un infectado siempre en tercera persona (en tercera persona mantiene la cámara detrás del jugador, girando con él). Nadie en el servidor elige a quién muestra. Cuando está cargado un modo de partida con el sistema de casters (ZoneMod y los demás), el plugin también registra la cuenta como caster, como hace `!cast`, y la reconecta una vez, para que los addons de la transmisión (un HUD, por ejemplo) se carguen y `!kickspecs` la deje en el servidor. Desde la versión 1.5.2, el plugin solo hace ese registro 10 segundos después de que el juego de la cuenta esté activo en el servidor, y el programa solo inicia la transmisión cuando el juego ya dibuja la partida (la cuenta activa en la lista de jugadores y la posición de la cámara cambiando).
4. `ffmpeg` captura la pantalla y el sonido en fragmentos cortos en el disco.
5. Cada fragmento espera el retraso definido en el hub (un minuto como mínimo) y luego se envía a YouTube. La transmisión en YouTube se crea cuando empieza la partida y se cierra cuando se envía el último fragmento. Mientras YouTube emite la transmisión, el programa le dice al hub qué video está al aire (`PUT /api/broadcast/on-air`, con la clave de transmisión, repetido mientras dura la transmisión) y, al final, que salió del aire (`DELETE /api/broadcast/on-air`), para que el hub muestre el video en la página en vivo del servidor. Cuando YouTube dice por primera vez que la transmisión está al aire, el programa también le pide que el video pueda reproducirse en otros sitios (inserción), de nuevo en cada aviso hasta que YouTube acepte, cinco veces como máximo: una transmisión creada por la API nació con la inserción apagada, y entonces el hub muestra una imagen de la transmisión con el camino a YouTube, en lugar del video.
6. Cuando la partida termina, el juego se cierra.

Un contenedor transmite un servidor de juego. Dos servidores necesitan dos contenedores y dos cuentas de Steam. Pueden compartir un canal de YouTube: YouTube permite varias transmisiones al mismo tiempo en un canal (10 como máximo, y 3 por cada clave de stream), así que cada contenedor crea su propia transmisión y usa su propia clave de stream, que tiene como nombre el identificador público de su servidor de juego. Dos transmisiones al mismo tiempo en un canal se probaron el 2026-12-26, con un jugador en cada servidor; dos partidas llenas al mismo tiempo, durante horas, todavía no se vieron.

## Qué hay en este repositorio

| Carpeta | Qué tiene |
| --- | --- |
| `src/L4D2MatchStream` | El programa (worker de .NET 11). |
| `tests/L4D2MatchStream.Tests` | Pruebas unitarias. |
| `tests/container` | Prueba manual de la imagen del contenedor con un sustituto en lugar del juego. |
| `plugins` | Los plugins de SourceMod `l4d2_stream_camera` y `l4d2_stream_hud`, y ajustes de ejemplo. |
| `deploy` | Punto de entrada del contenedor, ajustes de la imagen, el archivo de Docker Compose y ejemplos de los dos archivos de ajustes de un servidor. También `azure-pipelines.yml`, que el deploy de los servidores de juego de esta comunidad escucha (consulta [Pipelines](#pipelines)). |
| `.github/workflows` | Los pipelines: compilación y pruebas, la imagen del contenedor y la comprobación del plugin compilado. |
| `branding` | Las imágenes y los textos en uso en el canal de YouTube y en el perfil de Steam de las cuentas de transmisión. |
| `wiki` | Documentación en profundidad, en portugués: cómo funciona cada parte, las tecnologías que hay detrás, cómo operarlo y qué se probó. Empieza por [`wiki/README.md`](wiki/README.md). |

## Qué necesitas

| Qué | Por qué |
| --- | --- |
| Una cuenta de Steam por cada servidor de juego que se transmite, usada solo para esto | Es el espectador que ve el público. Cada una debe tener Left 4 Dead 2, que es un juego de pago. |
| Un canal de YouTube con la transmisión en vivo activada | Un canal alcanza para todos los servidores. |
| Un proyecto de Google Cloud con **YouTube Data API v3** y un cliente de OAuth | El programa crea y cierra las transmisiones a través de ella. |
| Una máquina Linux con una tarjeta de video NVIDIA que queda encendida mientras hay partidas | Ejecuta un contenedor por cada servidor de juego. |
| [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub) con el módulo Servidor en vivo, y SourceMod en los servidores de juego | El programa se entera por el hub de cómo se transmite cada servidor y de cuándo hay una partida, y recibe de él el acceso a YouTube. Los plugins se ejecutan en el servidor de juego. |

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
- Los dispositivos de la tarjeta de video nombrados en el archivo de Compose (`devices:`), como en [`deploy/docker-compose.yml`](deploy/docker-compose.yml). Sin ellos el contenedor pierde la tarjeta de video cuando systemd recarga las unidades en la máquina (`Failed to initialize NVML: Unknown Error`), y el juego se congela hasta que el contenedor se crea de nuevo.
- `mode = "legacy"` en `/etc/nvidia-container-runtime/config.toml`. En el modo por defecto el contenedor recibe solo las bibliotecas de 64 bits del controlador, y el juego no sería dibujado por la tarjeta de video. Por el mismo motivo el archivo de Compose usa `runtime: nvidia`, y no `gpus`.
- Ubuntu 24.04 no deja que un programa dentro de un contenedor cree user namespaces, que Steam necesita. El archivo de Compose apaga los perfiles de seccomp y de AppArmor de Docker para el contenedor y libera sus rutas de sistema (`security_opt`), y Steam pasa a ejecutarse bajo el perfil de AppArmor `steam` que Ubuntu ya tiene. No hay que cambiar nada en la máquina.
- Nada tiene que llegar a la máquina desde internet: el juego se conecta hacia afuera al servidor de juego y el video sale hacia YouTube, así que no se redirige ningún puerto en el router. Como el contenedor ejecuta un juego antiguo con esos perfiles apagados, mantenlo lejos del resto de tu red: una regla de firewall en la máquina que descarta lo que las redes de Docker envían a direcciones privadas (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`) le deja al contenedor internet y nada más. Un servidor de juego en la misma red necesita entonces tener su dirección y su puerto permitidos.

### 2. El plugin, en cada servidor de juego

1. Copia el contenido de `plugins/left4dead2` sobre la carpeta `left4dead2` del servidor de juego.
2. Agrega `exec stream_camera.cfg` al final de `cfg/server.cfg`.
3. En L4D2 PlayStats Hub, abre el servidor de juego en la administración y, en la pestaña **Transmisión**, completa **Cuenta de transmisión** con el SteamID64 de la cuenta que transmite. El servidor de juego necesita el plugin `l4d2_broadcast_accounts` del hub, que lee esa cuenta.
4. Los modos de partida descargan todos los plugins que no están en su lista. Agrega `sm plugins load optional/l4d2_broadcast_accounts.smx`, `sm plugins load l4d2_stream_camera.smx` y `sm plugins load l4d2_stream_hud.smx` a la lista de plugins de cada modo de partida que se transmite (`cfg/cfgogl/<mode>/shared_plugins.cfg` o `confogl_plugins.cfg`), o la cámara se detiene y la HUD del video muestra solo su texto cuando se carga el modo de partida.
5. Después de instalar o actualizar un plugin, comprueba la versión que cargó el servidor: `sm plugins list` en su consola, con un modo de partida cargado. Una partida en curso sigue con el plugin anterior hasta que el modo de partida se carga de nuevo. Los plugins no vienen en la imagen del contenedor: actualizar la imagen no los actualiza, y llevar una versión nueva a cada servidor de juego es un paso aparte. En los servidores de juego de esta comunidad lo hace un pipeline (consulta [Pipelines](#pipelines)).

### 3. YouTube

El programa crea y cierra las transmisiones por la YouTube Data API v3, en nombre del canal. Para eso necesita tres valores: el **client ID** y el **client secret** de un cliente de OAuth de un proyecto de Google Cloud, y un **refresh token** del canal. Se crean una vez, se escriben en el hub (paso 3.6) y sirven a todos los servidores de juego que se transmiten al canal.

**No cuesta nada.** El proyecto no necesita cuenta de facturación (no vincules una), la YouTube Data API v3 no tiene plan de pago, y las pantallas de OAuth son gratuitas. Cada proyecto tiene 10.000 unidades de cuota por día y cada solicitud del programa cuesta 1, menos la que deja reproducir el video en otros sitios, que cuesta 50; cuando la cuota de un día se acaba, la API rechaza las solicitudes hasta la medianoche de la zona horaria del Pacífico, y no se cobra nada. Una transmisión que YouTube o el sitio se niega a iniciar se intenta de nuevo un minuto después, y no en cada verificación, para que un rechazo que dura no gaste la cuota del día.

**3.1 El canal.** Necesita tener la transmisión en vivo activada, lo que pide un número de teléfono verificado, y YouTube tarda hasta 24 horas en permitir la primera transmisión. Para que el video se reproduzca en la página en vivo del hub, el canal también necesita tener las funciones avanzadas activadas (YouTube Studio > Configuración > Canal > Elegibilidad para funciones): YouTube lista la inserción de transmisiones en vivo entre ellas. El programa pide la inserción por sí solo cuando la transmisión sale al aire; si una transmisión todavía muestra solo la imagen en el hub, marque "Permitir inserción" en ella, en YouTube Studio.

**3.2 El proyecto.** En la [consola de Google Cloud](https://console.cloud.google.com), con la cuenta de Google dueña del canal, crea un proyecto:

| Campo | Valor |
| --- | --- |
| Nombre del proyecto | Cualquiera, como `l4d2-match-stream`. El ID del proyecto queda fijo cuando se crea el proyecto. |
| Organización | Ninguna. |
| Cuenta de facturación | Ninguna. |

Después abre **APIs y servicios > Biblioteca**, busca **YouTube Data API v3** y pulsa **Habilitar**.

**3.3 La pantalla de consentimiento.** Abre **Google Auth Platform** y pulsa **Comenzar**:

| Campo | Valor |
| --- | --- |
| Nombre de la app | Cualquiera, como `L4D2 Match Stream`. Es lo que muestra la pantalla de consentimiento. |
| Correo de asistencia del usuario | Tu correo. |
| Público | **Externo**. Interno solo existe en Google Workspace. |
| Información de contacto | Tu correo. Google escribe a él sobre el proyecto. |
| Política de datos del usuario de los servicios de API de Google | Acéptala. |

En **Branding**, completa el resto. El 2026-12-24 el botón **Publicar app** del paso siguiente quedó apagado, con el mensaje de completar la configuración en la página de Branding, mientras solo estaban guardados la página principal y su dominio, y se encendió después de guardar juntos el enlace de la política de privacidad, su dominio y el logotipo:

| Campo | Valor |
| --- | --- |
| Logotipo de la app | Opcional. Una imagen cuadrada, 120 x 120, de hasta 1 MB. |
| Página principal de la aplicación | El sitio de la comunidad, como `https://example.com`. |
| Enlace de la Política de Privacidad de la aplicación | Una página pública. El [`PRIVACY.es.md`](PRIVACY.es.md) de este repositorio dice qué hace el programa con el acceso: `https://github.com/altair-sossai/l4d2-match-stream/blob/main/PRIVACY.md`. |
| Enlace de las Condiciones del Servicio de la aplicación | Opcional. Puede quedar vacío. |
| Dominios autorizados | El dominio de cada enlace de arriba: `example.com` y `github.com`. |

En **Acceso a los datos**, pulsa **Agregar o quitar permisos**, pega `https://www.googleapis.com/auth/youtube` en la caja del final de la lista, pulsa **Agregar a la tabla**, **Actualizar** y **Save**. Es el permiso "Administrar tu cuenta de YouTube", que Google llama sensible.

En **Público**, pulsa **Publicar app** y confirma, para que el estado pase a **En producción**. En **Prueba** la autorización vence 7 días después de darla, y el refresh token con ella. De aquí en adelante la consola dice que la app necesita verificación, por el permiso sensible y el logotipo: para el canal del dueño del proyecto no hace falta. Una app sin verificar sirve hasta 100 cuentas y muestra la pantalla "Google no ha verificado esta aplicación" una vez, en el paso 3.5.

**3.4 El cliente de OAuth.** En **Clientes**, pulsa **Crear cliente**:

| Campo | Valor |
| --- | --- |
| Tipo de aplicación | **App de escritorio**. Es el tipo que acepta la dirección `http://127.0.0.1` del paso 3.5. |
| Nombre | Cualquiera, como `l4d2-match-stream`. Solo lo muestra la consola. |

Pulsa **Crear** y enseguida **Descargar JSON**, en el momento: Google muestra el client secret solo en ese momento. El archivo tiene `client_id` y `client_secret`. Guárdalo en un lugar seguro y nunca le hagas commit.

**3.5 El refresh token.** Una vez, en un equipo con navegador:

1. Abre esta dirección en el navegador, con el client ID en lugar de `<client-id>`:

   ```
   https://accounts.google.com/o/oauth2/v2/auth?client_id=<client-id>&redirect_uri=http://127.0.0.1:53682&response_type=code&scope=https://www.googleapis.com/auth/youtube&access_type=offline&prompt=select_account%20consent
   ```

2. Elige la cuenta de Google y después **el canal**. Cuando el canal es una cuenta de marca, Google lista la cuenta personal y el canal: elegir la cuenta personal da un refresh token del canal personal, y las transmisiones se crearían allí. En "Google no ha verificado esta aplicación", pulsa **Configuración avanzada** e **Ir a** la app, y permite el acceso.
3. El navegador va a `http://127.0.0.1:53682/?code=<codigo>&scope=...` y muestra que la página no se puede abrir, porque nada responde en esa dirección. Es lo esperado. Copia el valor de `code` de la barra de direcciones.
4. Cambia el código por el refresh token. El código vale unos minutos y una sola vez:

   ```bash
   curl -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d code=<codigo> -d grant_type=authorization_code -d redirect_uri=http://127.0.0.1:53682
   ```

   La respuesta trae `refresh_token`, que no vence mientras la app está en producción y el acceso no se quita, y `access_token`, que vale una hora.
5. Comprueba que es el canal correcto. La respuesta trae el título del canal:

   ```bash
   curl -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true"
   ```

**3.6 Dónde va cada valor.** En L4D2 PlayStats Hub, en **Administración > Configuración > Transmisiones**, escribe los tres valores: `client_id`, `client_secret` y `refresh_token`. Ninguno va en un archivo de la máquina que transmite.

El hub guarda el client secret y el refresh token cifrados, no los vuelve a mostrar, y le entrega al programa solo un token de acceso, que vale por poco tiempo. El refresh token nunca llega a la máquina que transmite. Para quitar el acceso, elimina la app en [Apps y servicios de terceros](https://myaccount.google.com/connections) de la cuenta de Google, con el canal elegido.

### 4. El contenedor

En L4D2 PlayStats Hub, abre el servidor de juego en la administración:

1. En la pestaña **Transmisión**, enciende la transmisión y elige cómo se transmite el servidor (mira [Ajustes](#ajustes)).
2. En la pestaña **Clave de transmisión**, genera la **clave de transmisión** del servidor. Tiene la forma `<server public id>:<secret>` y es lo que le dice al hub qué servidor de juego transmite el contenedor.

Después, en la máquina:

```bash
cd deploy
cp server.env.example servidor-1.env
# completa servidor-1.env
cp server.settings.env.example servidor-1.settings.env
docker compose up -d servidor-1
```

El archivo `.env` de un contenedor tiene solo esto:

| Variable | Valor |
| --- | --- |
| `TZ` | Zona horaria de la máquina, como `America/Sao_Paulo`. |
| `VNC_PASSWORD` | Solo mientras Steam necesita a una persona, como se describe abajo. |
| `Stream__Hub__Url` | Dirección del hub, como `https://example.com`. |
| `Stream__Hub__Key` | La clave de transmisión del servidor de juego, `<server public id>:<secret>`. Guárdala en secreto: con ella, cualquiera puede pedirle al hub el acceso al canal. |
| `Stream__Broadcast__Kind` | `YouTube`. |

Un segundo archivo, `servidor-1.settings.env`, guarda lo que no es secreto: los addons y las fuentes que el programa instala y comandos de consola para el juego (mira [Addons y fuentes](#addons-y-fuentes)). El contenedor lee los dos, y el segundo puede no existir. Como no tiene secretos, puede quedar bajo control de versiones, cosa que `servidor-1.env` no puede.

La primera vez, Steam necesita a una persona: define `VNC_PASSWORD` (hasta 8 caracteres) en el archivo `.env`, abre un túnel SSH al puerto 6081 de la máquina y abre `http://localhost:6081/vnc.html`. Acepta el instalador de Steam, espera la descarga, inicia sesión en Steam con la cuenta de transmisión y deja marcado "Remember me". Steam se inicia oculto: `docker compose exec servidor-1 steam steam://open/main` muestra su ventana y `docker compose exec servidor-1 steam steam://install/550` abre la instalación de Left 4 Dead 2. Steam instala el Steam Linux Runtime 1.0 junto con el juego, y el contenedor necesita los dos. El inicio de sesión y el juego quedan en el volumen del contenedor. Después, quita `VNC_PASSWORD`.

El programa no le pide a Steam que abra el juego: ejecuta `stream-game`, un script de la imagen que inicia el juego desde el volumen con las bibliotecas del Steam Linux Runtime 1.0 y, cuando `STREAM_GPU` es `1`, a través de VirtualGL. Steam solo tiene que estar abierto y con la sesión iniciada. Abierto por Steam, el juego queda esperando detrás de una ventana sobre shaders y dibuja sin la tarjeta de video. La salida del juego va a `game.log` en `/tmp/runtime-stream`.

### 5. Apagar los avisos de Steam

La captura toma la pantalla entera del contenedor y todo lo que suena en él, y Steam dibuja sus ventanas y sus avisos en esa misma pantalla. Una solicitud de amistad enviada a la cuenta de transmisión, que cualquiera puede enviar, saldría al aire con el nombre y la foto de quien la envió, y con su sonido. Apaga los avisos una vez, antes de la primera transmisión. El ajuste queda en el volumen.

Sin transmisión al aire y con la pantalla remota encendida, como en el primer inicio de sesión:

1. `docker compose exec servidor-1 steam steam://open/settings` abre los ajustes de Steam.
2. En **Notifications**, pon **Show Notification Toasts...** en **Never**. El sonido de los avisos se apaga con él.
3. Cierra la ventana. Una ventana de Steam que queda abierta sigue en la pantalla que sale al aire, y la primera página de los ajustes muestra el correo de la cuenta.

## Actualización

`Build and publish` publica una imagen nueva con cada cambio en `main`. Este repositorio no actualiza ninguna máquina: quien ejecuta los contenedores trae la imagen nueva, a mano o con una automatización propia.

```bash
cd ~/l4d2-match-stream
docker compose pull
docker compose up -d servidor-1
```

`docker compose up -d` recrea el contenedor, lo que termina una transmisión que está en el aire. Sin transmisión en el aire, `docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"` no imprime nada. `deploy/docker-compose.yml` cambia junto con la imagen: cuando cambie aquí, copia el cambio a mano al archivo de la máquina. No dejes que una automatización tome el archivo del commit que la imagen indica (su etiqueta `org.opencontainers.image.revision`): el archivo decide lo que el contenedor alcanza de la máquina.

Detener e iniciar no es recrear. `docker compose stop` seguido de `up -d`, `docker compose restart` y encender la máquina de nuevo inician el **mismo** contenedor, que conserva los archivos de la ejecución anterior. Con una imagen anterior a la noche del 2026-12-25, un contenedor detenido e iniciado de nuevo (`stop` y `up -d`, el caso que se vio) se reiniciaba sin parar, con `E: [pulseaudio] main.c: Daemon startup failed.` en el registro; la salida es `docker compose up -d --force-recreate servidor-1`. El script de inicio de hoy borra esos archivos.

Una automatización que lo haga sola no corresponde aquí. Este repositorio es público, y un runner de GitHub Actions de un repositorio público, instalado en la máquina, puede ser llevado a ejecutar el código de un pull request de otra persona. Déjala en un repositorio privado o en la propia máquina.

## Ajustes

### En el hub

Cómo se transmite un servidor de juego se define en L4D2 PlayStats Hub, en la pestaña **Transmisión** del servidor de juego, en la administración. El programa lo lee con la clave de transmisión cuando inicia y una vez por minuto, así que un cambio no pide reinicio. Una transmisión que ya está en el aire se queda con el retraso, el título, la privacidad y el video con que empezó.

| Ajuste | Qué es |
| --- | --- |
| Transmisión encendida o apagada | Apagada, no se transmite ninguna partida del servidor. Apagada durante una transmisión, esta termina como cuando los jugadores se van. |
| Título | Título de la transmisión. `{campaign}`, `{score}` (del juego en el aire, cuando termina su primer mapa), `{server}` y `{date}` se reemplazan. El título acompaña el juego durante la transmisión, con el mismo retraso del video. |
| Privacidad | `Public`, `Unlisted` o `Private`. |
| Mínimo de jugadores | Jugadores humanos, supervivientes más infectados, para que una partida cuente. Los bots y los espectadores no cuentan, y tampoco un servidor sin modo de partida cargado (el sitio no muestra configuración para él), porque en él el juego le daría un superviviente a la cuenta de transmisión. El sitio usa 4 cuando el campo está vacío, para que la transmisión empiece mientras el servidor todavía se está llenando. |
| Segundos para empezar | Tiempo con suficientes jugadores antes de que empiece la transmisión. |
| Segundos para parar | Tiempo sin suficientes jugadores antes de que termine la transmisión. |
| Retraso | Con cuánto retraso ve el público la partida. El programa siempre lo mantiene entre 1 y 15 minutos. |
| Calidad del video | `720p` (1280x720) o `1080p` (1920x1080). El sitio usa 1080p cuando no se elige nada. |
| Fotogramas por segundo | `30` o `60`. El sitio usa 60 cuando no se elige nada. |
| Tasa de bits del video | En kbps. Vacía, el sitio usa 4000 para 720p a 30, 6000 para 720p a 60, 8000 para 1080p a 30 y 12000 para 1080p a 60. |
| Cuenta de transmisión | SteamID64 de la cuenta que transmite, que leen los plugins del servidor de juego. |

El acceso a YouTube se define en **Administración > Configuración > Transmisiones** (paso 3.6 de [Instalación](#instalación)), y la clave de transmisión de cada servidor de juego se genera en su pestaña **Clave de transmisión** y va en `Stream__Hub__Key`.

### En la máquina

Cada ajuste de abajo se puede dar como variable de entorno, con `__` entre los niveles (`Stream__Hub__Url`), o en el archivo JSON que se pasa con `--SettingsFile`. La imagen ya trae los del juego y los de la captura.

| Ajuste | Por defecto | Qué es |
| --- | --- | --- |
| `Stream:Hub:Url` | | Dirección del hub. |
| `Stream:Hub:Key` | | Clave de transmisión del servidor de juego, generada en el hub. Le dice al hub qué servidor se transmite y solo se envía para leer los ajustes de la transmisión, para pedir el acceso a YouTube y para decirle al hub qué video está al aire. |
| `Stream:Hub:AllowHttp` | `false` | El programa solo inicia con una dirección `https` del hub, o una de esta misma máquina, porque la clave de transmisión va hacia él. `true` acepta otra dirección, para pruebas. |
| `Stream:Hub:PollInterval` | `00:00:10` | Tiempo entre dos preguntas al hub sobre el estado en vivo del servidor. |
| `Stream:Hub:SettingsInterval` | `00:01:00` | Tiempo entre dos lecturas de los ajustes de la transmisión en el hub. |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Tiempo entre dos lecturas de las partidas del servidor, de donde salen el título y la descripción de la transmisión. |
| `Stream:Hub:Timeout` | `00:00:10` | Tiempo que el programa espera una respuesta del hub. |
| `Stream:Game:Executable`, `Arguments` | | Cómo se inicia el juego. `{address}`, `{consolePort}`, `{clientPort}`, `{width}` y `{height}` se reemplazan. |
| `Stream:Game:WorkingDirectory` | | Carpeta en la que se inicia el juego. Vacía, es la carpeta en la que corre el programa. |
| `Stream:Game:ProcessName` | | Nombre del proceso del juego, para saber que está abierto y para cerrarlo. |
| `Stream:Game:ConsolePort` | `27999` | Puerto de la consola del juego (`-netconport`). |
| `Stream:Game:ClientPort` | `27005` | Puerto desde el que el juego habla con el servidor de juego (`{clientPort}`, en `+clientport`). El archivo de Compose le da uno a cada contenedor, `27667` y `27668`: dos juegos detrás del mismo router que hablan con la misma dirección desde el mismo puerto pueden no lograr conectarse. |
| `Stream:Game:StartCommands` | | Comandos de consola que se envían una vez después de cada inicio del juego, cuando llega al servidor por primera vez. Van antes de `ConnectedCommands`, y `{width}` y `{height}` se reemplazan. |
| `Stream:Game:ConnectedCommands` | | Comandos de consola que se envían una vez que el juego está en el servidor y de nuevo en cada verificación mientras está allí, porque el servidor puede abrir su ventana de bienvenida después. |
| `Stream:Game:StartTimeout` | `00:03:00` | Tiempo que tiene el juego para entrar al servidor la primera vez. |
| `Stream:Game:CheckInterval` | `00:00:15` | Tiempo entre dos comprobaciones del juego y de la captura. |
| `Stream:Game:JoinTimeout` | `00:01:30` | Tiempo entre dos intentos de entrar de nuevo durante una transmisión. |
| `Stream:Capture:FfmpegPath` | `ffmpeg` | El programa `ffmpeg` que captura y envía el video. |
| `Stream:Capture:InputArguments` | | Argumentos de `ffmpeg` de las entradas de pantalla y de sonido. |
| `Stream:Capture:VideoArguments` | | Argumentos de `ffmpeg` de los filtros de la imagen, usados cuando la transmisión va sin la HUD. |
| `Stream:Capture:HudInputArguments`, `HudVideoArguments` | | Argumentos de `ffmpeg` de una transmisión con la HUD: su imagen como una entrada más, y los filtros que la ponen sobre el juego en lugar de `VideoArguments`. `{hudImage}`, `{hudHeight}` y `{hudTopHeight}`, la altura de la franja de arriba, se reemplazan. |
| `Stream:Capture:EncoderArguments` | | Argumentos de `ffmpeg` de los codificadores. El intervalo entre fotogramas clave debe ser `SegmentSeconds`. En las dos listas, `{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}` (kbps) y `{videoBuffer}` (dos segundos de la tasa de bits, en kbps) se reemplazan por lo que eligió el sitio. |
| `Stream:Capture:Video:Width`, `Height`, `FramesPerSecond`, `BitrateInKbps` | `1280`, `720`, `60`, `6000` | El video que se usa cuando el sitio no lo elige, como un hub anterior a estas configuraciones. |
| `Stream:Capture:SegmentSeconds` | `2` | Duración de cada fragmento. |
| `Stream:Capture:Directory` | | Carpeta de los fragmentos que esperan el retraso. |
| `Stream:Hud:Enabled` | `false` | Dibuja la HUD sobre el video (mira [Una HUD para quien mira](#una-hud-para-quien-mira)). La imagen la enciende. |
| `Stream:Hud:GameLog` | | Archivo donde el juego escribe su consola (`-condebug`), de donde el programa lee el estado de la partida. La imagen lo define. |
| `Stream:Hud:Image` | | Archivo donde el programa dibuja la HUD y de donde `ffmpeg` la lee. La imagen lo define, en la memoria de la máquina. |
| `Stream:Hud:Brand` | | Texto al lado de "L4D2" abajo a la izquierda del video, como la dirección de un sitio. Vacío, no se escribe nada ahí. |
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` crea la transmisión a través de la API, con la clave de stream del canal que tiene como nombre el identificador público del servidor de juego, que el programa encuentra o crea. `Rtmp` envía a `RtmpUrl`. |
| `Stream:Broadcast:RtmpUrl` | | Adónde se envía el video cuando `Kind` es `Rtmp`. |
| `Stream:Addons:Directory` | | Carpeta de addons del juego. La imagen la define. Vacía, no se instala ni se quita ningún addon. |
| `Stream:Addons:Workshop` | | Números de los ítems de la Workshop de Steam que el programa instala en esa carpeta (mira [Addons y fuentes](#addons-y-fuentes)). |
| `Stream:Addons:FontsDirectory` | | Carpeta de las fuentes del juego. La imagen la define. |
| `Stream:Addons:Fonts` | | Direcciones `https` de archivos de fuente (`.ttf`, `.otf`) o de archivos `.zip` con fuentes, que el programa instala en esa carpeta. |
| `Stream:Addons:ChatFontPercent` | `100` | Tamaño de la fuente del chat del juego, en porcentaje del tamaño que el juego le da. `100` deja el chat como es (ver [Un chat más grande](#un-chat-más-grande)). |

El contenedor también lee `VNC_PASSWORD` (enciende la pantalla remota), `STREAM_GPU` (`0` hace que el juego dibuje sin la tarjeta de video; Steam en sí nunca la usa), `STREAM_STEAM` (`0` no inicia Steam), `SCREEN_WIDTH` y `SCREEN_HEIGHT` (la pantalla del contenedor, `1920` y `1080`: la ventana del juego se dibuja en su esquina superior izquierda, así que debe ser al menos del tamaño de la mayor calidad de video) y `GAME_VIDEO_SETTINGS` (valores escritos en el archivo de video del juego antes de que inicie, como `nombre=valor` separados por espacios; la imagen define `mat_antialias=4 mat_forceaniso=16`). El grano de película del juego se apaga en `Stream:Game:Arguments` (`+mat_grain_scale_override 0`), porque más que duplica la tasa de bits que pide una imagen quieta. Los mismos argumentos hacen que el juego dibuje en un solo hilo (`+mat_queue_mode 0`): con su propia elección el juego dibujaba cerca de 17 imágenes por segundo dentro del contenedor, en lugar de 60, y en una prueba no tomó ese valor de su archivo de video. También encienden la mira (`+crosshair 1`): el juego de producción tenía `crosshair 0` guardado en su configuración, así que la vista en primera persona de la transmisión salía sin mira, y un argumento vale más que el valor guardado. También ajustan el sonido: `+volume 0.7` deja los sonidos del juego por debajo de la voz de los jugadores, y `+voice_scale 1` deja esa voz como viene, porque por encima de `1` se corta. Y `+clientport` le da al juego el puerto de `Stream:Game:ClientPort`.

### Addons y fuentes

La cuenta de transmisión es caster en el servidor de juego, así que un modo de partida deja cargar sus addons. El programa instala solo los addons y las fuentes del juego, a partir de dos listas en los ajustes, de modo que una máquina reinstalada los recupera sin ningún paso manual.

- `Stream:Addons:Workshop` tiene los números de los ítems de la Workshop de Steam, el número al final de la dirección de cada ítem. El programa le pregunta a Steam dónde está el archivo de cada uno y lo descarga como `workshop_<número>.vpk` en la carpeta de addons del juego. Descarga un ítem de nuevo cuando su autor publica una versión nueva y quita los que salieron de la lista. Un `.vpk` puesto en la carpeta a mano no se toca.
- `Stream:Addons:Fonts` tiene direcciones `https` de un archivo de fuente o de un archivo `.zip` con fuentes. Cada dirección se descarga una vez, y de un `.zip` solo se toman los archivos de fuente.

El programa revisa las listas al iniciar y cada seis horas, nunca con el juego abierto, y vuelve a intentarlo diez minutos después de un fallo. Una descarga solo ocupa el lugar de un addon cuando llegó entera, y mientras Steam no responde lo que está instalado se queda. El juego enciende solo todo addon que encuentra en la carpeta. Steam entrega el archivo de un ítem a cualquiera, sin cuenta, y eso es lo que usa el programa: un ítem que necesita el cliente de Steam para descargarse se rechaza, y la salida del contenedor lo dice.

Las listas no son secretas, así que van en `servidor-1.settings.env` (`deploy/server.settings.env.example` tiene las de abajo):

```ini
Stream__Addons__Workshop__0=312294075
```

Un addon es trabajo de su autor, y ninguno forma parte de este repositorio ni de la imagen. Antes de usarse aquí, se lista en [Créditos](#créditos), con sus autores y su dirección.

### Una HUD para quien mira

El programa dibuja una HUD propia sobre el video, en una franja arriba: el marcador, los puntos de distancia, el bono, hasta dónde llegaron los supervivientes, dónde vienen el Tank y la Witch, quién recibe el Tank, y los jugadores de cada equipo, uno debajo del otro, con la salud, las armas de los supervivientes, y la clase y el daño de los infectados. El jugador que muestra la cámara tiene un panel abajo, con la foto, el nombre, todos los objetos, la salud y la conexión. El dibujo sigue a [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), usada antes en las transmisiones, y agrega lo que solo mostraba el panel de espectador de ZoneMod; el medio, entre los dos equipos, es nuestro, en tres bloques: la distancia sobre el camino con el Tank y la Witch, el marcador, y el bono sobre el próximo Tank. No es un addon: no se instala nada en el juego, y quien juega no la ve ni descarga nada. La fila de infectados que el propio juego muestra a un espectador, abajo, queda apagada en la cuenta de transmisión (`hud_zombieteam 0`, en `Stream:Game:ConnectedCommands`). Sus textos están en inglés.

![La HUD, con nombres y números inventados, sobre una imagen del juego real](wiki/imagens/hud/00-game.jpg)

| El Tank está vivo | Un superviviente en la última vida |
| --- | --- |
| ![Tank](wiki/imagens/hud/04-tank.png) | ![Última vida](wiki/imagens/hud/05-last-life.png) |

El plugin `l4d2_stream_hud`, en el servidor de juego, escribe el estado de la partida dos veces por segundo en la consola de la cuenta de transmisión, y de nadie más. Cada 5 segundos escribe todo, y entre una vez y otra solo las líneas que cambiaron. El juego escribe su consola en un archivo, el programa lo lee de ahí y dibuja, y `ffmpeg` pone el dibujo sobre la imagen. Las imágenes son siempre las de los personajes y de las clases, nunca la foto de un jugador.

La imagen del contenedor ya la trae encendida. Solo el texto al lado de "L4D2", abajo a la izquierda, es una elección de cada servidor, en `servidor-1.settings.env`:

```ini
Stream__Hud__Brand=example.com
```

Un servidor sin el plugin solo muestra ese texto. Si la HUD no se puede dibujar, la transmisión sigue sin ella. `Stream__Hud__Enabled=false` la apaga. Más ejemplos, y cómo funciona, están en la [wiki](wiki/03-codigo/14-hud-da-transmissao.md), en portugués.

### Un chat más grande

El chat del juego es pequeño para quien mira una transmisión, sobre todo en el teléfono. `Stream:Addons:ChatFontPercent` agranda su fuente: `160` lleva el 22 de una imagen de 1920x1080 a 35.

```ini
Stream__Addons__ChatFontPercent=160
Stream__Game__StartCommands__0=mat_setvideomode {width} {height} 0
Stream__Game__StartCommands__1=mat_setvideomode {width} {height} 1
```

El juego solo toma la fuente del chat de un archivo propio, así que el programa arma un addon pequeño, `stream_chat_font.vpk`, en la carpeta de addons: el esquema del chat del juego instalado (`resource/chatscheme.res`, leído del paquete del juego) con todos los tamaños de la fuente `ChatFont` multiplicados. Ningún archivo del juego queda en este repositorio ni en la imagen, y una actualización del juego se sigue en la verificación siguiente. `100`, el valor por defecto, quita el addon. Los valores van de `50` a `300`.

El juego lee las fuentes antes de cargar los addons, así que el tamaño nuevo solo se ve después de definir de nuevo el modo de video, lo que hacen los dos comandos de inicio, una vez cada vez que se abre el juego. La caja del chat mantiene su tamaño: con la fuente más grande, caben menos líneas en ella.

Probado con el juego real en el contenedor, en 1920x1080: con el archivo que el programa arma y los dos comandos de modo de video enviados en el menú, la fuente del chat pasó de 22 a 35, vista en un mapa local. Esa misma noche, la primera transmisión real con él mostró el chat en el tamaño nuevo. El tamaño vale para un caster en un modo de partida, como todo addon: en un servidor donde la cuenta no es caster, definir de nuevo el modo de video le devuelve al chat el tamaño del juego, lo que se vio en el servidor de producción vacío.

## El plugin

`l4d2_stream_camera` solo actúa sobre la cuenta de transmisión elegida para el servidor de juego en L4D2 PlayStats Hub, que conoce por el plugin `l4d2_broadcast_accounts` del hub, y solo después de que Steam confirma la cuenta. Los plugins del hub dejan esa cuenta fuera de la cola, de la página del servidor en vivo y de los espectadores que esperan una plaza.

| ConVar | Por defecto | Qué es |
| --- | --- | --- |
| `stream_camera_enabled` | `1` | `0` apaga el plugin. |
| `stream_camera_min_seconds` / `stream_camera_max_seconds` | `15` / `30` | Tiempo que la cámara se queda en un jugador mientras no pasa nada. |
| `stream_camera_third_person_chance` | `50` | Probabilidad, de 0 a 100, de mostrar a un superviviente en tercera persona. Era `30` hasta la versión 1.5.2. Un infectado siempre se muestra en tercera persona (desde la versión 1.6.0). |
| `stream_camera_infected_chance` | `30` | Probabilidad, de 0 a 100, de mostrar a un jugador infectado. |
| `stream_camera_tank_seconds` | `20` | Tiempo que la cámara se queda en el Tank, en tercera persona, cuando aparece o cambia de jugador, en segundos. `0` deja al Tank al azar. |
| `stream_camera_tank_chance` | `50` | Probabilidad, de 0 a 100, de mostrar al Tank, en tercera persona, cada vez que la cámara se turna mientras está vivo. Con el director activado, un Tank jugado por una persona es la acción mientras esté vivo. |
| `stream_camera_director` | `1` | Lleva la cámara a la acción, como se describe abajo. `0` solo se turna entre los jugadores. |
| `stream_camera_action_seconds` | `6` | Menor tiempo que la cámara se queda en un jugador antes de que la acción en otro lugar se la lleve, en segundos. Era `4` hasta la versión 1.5.2. |
| `stream_camera_caster` | `1` | Registra las cuentas de transmisión como casters cuando el modo de partida tiene el sistema de casters, y las reconecta una vez para que sus addons se carguen. Desde la versión 1.5.2, el registro llega 10 segundos después de que el juego de la cuenta esté activo en el servidor. |
| `stream_camera_third_person_pitch` | `10` | Cuánto mira la cámara hacia abajo en tercera persona, en grados. La cámara se queda detrás del jugador y gira con él; `0` mira recto hacia adelante. |
| `stream_camera_hide_ready_panel` | `1` | Oculta a las cuentas de transmisión el panel del ready-up, que cubre la izquierda de la imagen mientras los jugadores se preparan. |

Mientras no pasa nada, la cámara se turna entre los jugadores. Cuando pasa algo, el director la lleva allí: el servidor de juego avisa al plugin de lo que hace cada jugador, y cada uno de esos momentos le da al jugador un interés que cae a la mitad cada 5 segundos. El jugador con más interés es la acción, y la cámara va a él cuando el plano en pantalla termina o cuando su interés es una vez y media el de quien está en pantalla, nunca antes de `stream_camera_action_seconds`. Mientras la acción está en el jugador en pantalla la cámara se queda, y cuando termina la cámara vuelve a turnarse.

| Qué pasa | Adónde va la cámara |
| --- | --- |
| Un jugador infectado toma un cuerpo, o usa el ataque de su clase | A ese infectado, en tercera persona: la cámara detrás de él muestra al infectado y a quién ataca. |
| Un superviviente es atrapado: salto del Hunter, lengua del Smoker, Jockey o Charger | Al superviviente o al infectado que lo sujeta, en tercera persona, mientras esté atrapado. La cámara no corta de uno al otro: los dos muestran la misma escena (desde la versión 1.6.0). |
| Un superviviente cae o queda colgado de un borde | Al superviviente, en tercera persona. |
| El Tank está vivo | Al Tank, en tercera persona: después del foco de `stream_camera_tank_seconds`, cuenta como acción mientras esté vivo, así que la cámara siempre vuelve a él. Durante un plano la cámara solo lo deja por algo más fuerte, como un superviviente que cayó; cuando un plano termina, puede ir a la acción de otro jugador. |
| Un superviviente enfrenta una horda, hiere a un infectado especial, despierta o mata a la Witch, o levanta a un compañero | A ese superviviente, en primera persona. |

Un bot cuenta la mitad de una persona. La cámara sigue siendo siempre la de un jugador: no hay cámara libre.

`l4d2_stream_hud` escribe el estado de la partida en la consola de la misma cuenta, para la [HUD del video](#una-hud-para-quien-mira). `stream_hud_enabled` (`1`) en `0` lo detiene. Les pregunta a los plugins del modo de partida el bono y el lugar del Tank y de la Witch, y deja afuera lo que el modo no tiene. La lista de espectadores sigue el orden de la cola con `l4d2_shared_queue` 1.4.0 o más nuevo, y sale sin números sin él. Actualiza el programa antes que este plugin: la 1.4.0 necesita el programa del 2027-01-02 o más nuevo.

Los addons de la transmisión van en la carpeta `left4dead2/addons` del juego, dentro del volumen del contenedor. El servidor solo deja que se carguen para los casters, y solo mientras hay un modo de partida cargado.

Compilación: `plugins/build.sh` (Linux, o WSL en Windows) o `plugins/build.ps1` (Windows), con `SPCOMP` apuntando al compilador de SourceMod 1.12.0.7260. El `.smx` del repositorio tiene que ser el que genera el `spcomp64` de Linux de esa versión: el workflow Plugins compila con él (`build.sh --check`) y falla con cualquier byte distinto. Compila con `build.sh` antes de un commit; `build.ps1` sirve para compilar durante el desarrollo. La carpeta `include` tiene los contratos de dos plugins de otros autores, copiados tal como son para que los plugins compilen: `caster_system.inc` (de CanadaRox y Forgetest) y `readyup.inc` (de CanadaRox y Target), ambos de [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins) y distribuidos con [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), bajo la GPL-3.0. También tiene dos contratos nuestros: `l4d2_broadcast_accounts.inc`, del plugin del hub, y `l4d2_match_natives.inc`, con lo que los plugins les piden a los plugins de los modos de partida.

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

Las pruebas de la HUD escriben una imagen de cada situación en `artifacts/hud`. Comprueban que la imagen se generó, no cómo quedó: eso lo compara una persona.

```bash
dotnet test --filter "FullyQualifiedName~Tests.Hud"
```

### Pipelines

| Workflow | Cuándo | Qué hace |
| --- | --- | --- |
| **Build and publish** (`build.yml`) | Pull requests, commits en `main` y tags `v*`, salvo los cambios solo en la documentación, en los archivos de `branding`, en los ejemplos de `deploy` o en los plugins | Compila el programa y ejecuta las pruebas unitarias, luego construye la imagen del contenedor. En `main` y en los tags también publica la imagen. |
| **Plugins** (`plugins.yml`) | Cambios en `plugins` | Compila los plugins con SourceMod 1.12.0.7260 y falla cuando un `.smx` que está en el repositorio no es el resultado de la fuente que está en el repositorio. |
| `deploy/azure-pipelines.yml`, en Azure Pipelines | Cambios en un `.smx` del repositorio en `main` | Ejecuta la misma verificación que **Plugins**, con el mismo compilador (`plugins/sourcemod.sh` y después `build.sh --check`). El deploy de los servidores de juego de esta comunidad lo escucha: solo empieza cuando una ejecución pasa y toma los plugins del commit de esa ejecución, así que una versión nueva de un plugin les llega sin ningún paso manual, y un `.smx` que no es el resultado de la fuente no les llega. La verificación se ejecutó a mano en un disco Linux (el repositorio tal como está pasa; un `.smx` cambiado y un `.smx` sin fuente fallan); en Azure todavía no se ejecutó. |

La imagen siempre va al GitHub Container Registry, con el token del workflow. También va a Docker Hub, como `<user>/l4d2-match-stream`, cuando el repositorio tiene la variable `DOCKERHUB_USERNAME` y el secreto `DOCKERHUB_TOKEN` (un token de acceso de esa cuenta con permiso de escritura).

## Qué se verificó

| Parte | Estado |
| --- | --- |
| Detección de partidas, estados de la sesión, cola del retraso, solicitudes a YouTube | Pruebas unitarias. |
| Ajustes de la transmisión y acceso a YouTube leídos del hub con la clave de transmisión | Pruebas unitarias. Los ajustes se leyeron de un hub real con una clave de transmisión generada, y en el contenedor de un sitio sustituto, donde apagar la transmisión la terminó y encenderla empezó otra. El acceso a YouTube por el hub se pidió en producción el 2026-12-24, y el hub respondió `200`. |
| Plugin: espectador, cambio de cámara | Probado en un servidor de juego local con bots. |
| Plugin: registro como caster y reconexión en ZoneMod | Probado en un servidor de juego local en ZoneMod, con una cuenta de transmisión real que entró desde el contenedor. La carga de los addons de la cuenta después de eso se vio en un servidor de producción (la fila de abajo). |
| Addons y fuentes instalados por el programa | Pruebas unitarias. El 2026-12-25 el programa nuevo corrió en el contenedor real, al lado del publicado: descargó la HUD del Workshop (byte por byte el archivo que se había copiado a mano), no tocó dos addons que estaban al día, quitó uno que salió de la lista y lo descargó de nuevo cuando volvió, rechazó un número que no es un ítem e instaló la fuente. El juego encendió solo los archivos nuevos. Con la HUD, las texturas HD y los cielos instalados así, la cuenta entró en un servidor de producción en ZoneMod, los addons cargaron, y el juego dibujó de 53 a 57 cuadros por segundo en 1920x1080, con unos 120 MiB más de memoria de video. Publicado la noche del 2026-12-25: los addons instalados por la imagen publicada (la HUD, las texturas HD y el cielo) fueron cargados por el juego, conectado al servidor real con el modo de partida, como caster. **No probado:** una partida entera de 8 jugadores con los addons. |
| La HUD sobre el video | Pruebas unitarias, que también escriben una imagen de cada situación. El 2026-12-30, con el juego real en el contenedor y un servidor de prueba en ZoneMod con bots: los números siguieron la partida en los dos tiempos de un mapa, con un Tank, un superviviente caído, uno en la última vida y uno muerto; el video mantuvo 60 fotogramas por segundo en 1920x1080, y ni el codificador ni el servidor de juego usaron más procesador de forma medible. El mismo día, en producción, una transmisión no listada en YouTube con un jugador y tres bots: la HUD salió bien en el ready-up y en la ronda en vivo. El dibujo que se usa hoy, del mismo día, se vio en otra transmisión no listada, con el juego real y 23 situaciones de datos inventados; después de ella la franja de arriba quedó un 15% más pequeña y se agregó el panel del jugador que muestra la cámara: los dos se vieron después en una partida con jugadores reales en los dos equipos, en la que el panel tapaba la fila de infectados del juego, ahora apagada. **No probado:** el paso del Tank de un jugador a otro. |
| Fuente más grande en el chat | Pruebas unitarias. El 2026-12-27, en el contenedor real, el archivo armado por el programa a partir del paquete del juego real llevó la fuente del chat de 22 a 35, con el modo de video definido de nuevo en el menú. Esa misma noche se vio en una transmisión real, con 12 jugadores: las líneas del chat estaban en el tamaño nuevo. |
| Video al aire informado al hub | Pruebas unitarias, y visto en producción la noche del 2026-12-25, con una partida real, transmisiones públicas reales y el hub real: el programa preguntó a YouTube, YouTube respondió `live`, el programa avisó al hub, y la página en vivo del servidor mostró el video; la página de un servidor sin transmisión no mostró nada. Cuando la transmisión terminó, el video salió de la página por sí solo. |
| El video reproduciéndose dentro del hub (inserción) | Visto en producción la noche del 2026-12-25, en el tercer intento del programa de pedirla. Una transmisión creada sin decir nada sobre la inserción nació con ella apagada: el reproductor respondió error 150, el hub mostró la imagen de la transmisión con el camino a YouTube, y marcar "Permitir inserción" a mano en YouTube Studio, en la transmisión ya al aire, hizo que el video se reprodujera al instante. Pedida al crear la transmisión (`contentDetails.enableEmbed`), YouTube rechazó la transmisión entera (`400 invalidEmbedSetting`). Pedida en el video justo después de crear la transmisión (`videos.update`, `status.embeddable`), YouTube respondió 200 y la ignoró. Pedida cuando la transmisión sale al aire, funcionó: la transmisión siguiente se reprodujo dentro del hub por sí sola. Esa misma noche las funciones avanzadas del canal pasaron de elegibles a activadas, y nadie registró cuándo; por eso la prueba no dice cuál de los dos cambios fue el decisivo, ni si hacen falta los dos. Más tarde esa noche, con la solicitud repetida hasta cinco veces, YouTube la aceptó en dos transmisiones más de producción; la repetición después de un rechazo solo tiene pruebas unitarias. El hub, comprobado en un navegador: el video se reproduce en la página, ocultarlo y mostrarlo se recuerda, y una transmisión privada no aparece. **No probado:** una transmisión privada u oculta de punta a punta, y la solicitud al crear en un canal con las funciones avanzadas ya activadas. |
| Mira en la vista en primera persona | Vista la noche del 2026-12-25 después de `crosshair 1`; la imagen publicada ya abre el juego con ella. |
| Transmisión negra en una partida nueva | **Corregido la noche del 2026-12-25.** En una partida nueva, con el juego abierto desde cero, el juego mostraba el mundo completamente negro (su consola seguía dibujada, y la tarjeta de video y el codificador funcionaban) y la transmisión salía negra entera; enviar `retry` a la consola del juego devolvía la imagen. La causa está probada: en una partida nueva el sistema de casters manda la cuenta a entrar de nuevo al servidor; en esa segunda entrada el servidor ya la lista como activa unos 15 segundos antes de que el juego dibuje la partida, y los dos comandos de modo de video enviados en esos segundos a un juego recién abierto dejaban la imagen negra. La corrección tiene dos mitades: el plugin 1.5.2 solo registra la cuenta como caster 10 segundos después de que su juego esté activo, y el programa solo da el juego por listo cuando la posición de la cámara cambia (o después de un minuto). Visto en producción en dos partidas nuevas seguidas, con un jugador: la transmisión empezó 1 min 51 s y 1 min 36 s después de abrir el juego, con imagen. **No probado:** una partida entera de 8 jugadores, un cambio de mapa durante una transmisión con la regla nueva, y una partida sin nadie a quien mirar (el límite de un minuto solo tiene pruebas unitarias). Si una transmisión sale negra de todos modos, envía `retry` a la consola del juego y comprueba la versión del plugin en el servidor de juego. |
| Contenedor detenido e iniciado de nuevo | La noche del 2026-12-25, un contenedor detenido e iniciado de nuevo (el mismo contenedor, no uno recreado) se reiniciaba sin parar: el servidor de sonido no arrancaba con los archivos de la ejecución anterior. El script de inicio ahora los borra, y con él el mismo contenedor volvió dos veces en producción. Apagar y encender la máquina con el script corregido se probó esa misma noche, a las 23:29: el contenedor volvió solo, sin los reinicios. |
| Juego controlado por el puerto de la consola | Probado en Windows. |
| Captura, retraso de un minuto, fin de la partida, juego o captura que se detiene | Probado en Windows contra un servidor RTMP local. |
| Imagen del contenedor: pantalla, sonido, captura, retraso | Probado con un sustituto en lugar del juego. |
| Dos transmisiones al mismo tiempo en un canal de YouTube | Vistas en producción el 2026-12-26, durante unos 25 minutos, con un jugador en cada servidor de juego: las dos se abrieron y terminaron solas, y la tarjeta de video quedó en cerca de la mitad de su uso, con dos sesiones de NVENC. **No visto:** dos partidas llenas al mismo tiempo, durante horas. |
| Cliente de Steam dentro del contenedor | Probado en Ubuntu Server 24.04: se instala, inicia sesión, guarda la sesión en el volumen y descarga el juego. Steam en sí dibuja sin la tarjeta de video. |
| El juego dentro del contenedor | Probado en la misma máquina contra un servidor de juego local en ZoneMod: el programa abrió el juego, la cuenta entró y se quedó en los espectadores, la cámara siguió a un jugador, y el video llegó a un servidor RTMP local en 1280x720 con sonido, un minuto atrasado. Cuando la partida terminó, la transmisión siguió hasta que la cola se vació y el juego se cerró. |
| NVENC dentro del contenedor | Probado en Ubuntu Server 24.04 con una GTX 1060 y el controlador 580. |
| Dibujo por la tarjeta de video dentro del contenedor (VirtualGL) | Probado con el juego, en la misma máquina. |
| Proyecto en Google Cloud, pantalla de consentimiento, cliente de OAuth y refresh token del canal | Hecho de verdad el 2026-12-24, como describe el paso 3 de [Instalación](#instalación). El refresh token se comprobó leyendo el canal por la API. |
| API de YouTube contra el servicio real | Visto en producción el 2026-12-25, con partidas reales y transmisiones públicas reales: crear la transmisión, vincularla a la clave de stream, salir al aire, cambiar el título y cerrarla funcionaron. El 2026-12-24, con las transmisiones en vivo todavía bloqueadas en el canal, YouTube había rechazado crear la transmisión (`403 livePermissionBlocked`) y el programa lo intentó de nuevo una vez por minuto hasta que la partida terminó. Desde entonces el programa también elimina la transmisión que no pudo vincularse a la clave de stream o que nunca salió al aire, y sigue en una transmisión nueva cuando YouTube cierra una en medio de la partida, hasta las transmisiones por partida que dice el sitio (tres cuando no lo dice): después de la última, el resto de la partida no se transmite. **Visto** contra YouTube el 2027-01-01, en una transmisión de prueba, menos la transmisión eliminada porque no pudo vincularse a la clave de stream, que solo tiene pruebas unitarias. |

## Créditos

Este proyecto usa el trabajo de otras personas. Nada de eso es mío: cada elemento pertenece a su autor, y está citado aquí para que nadie lo tome por parte de este proyecto.

| Qué | Autores | De dónde viene | ¿Está en este repositorio? |
| --- | --- | --- | --- |
| Las imágenes de los supervivientes, de los infectados y de las armas en la HUD | Valve, de Left 4 Dead 2 | El juego | Sí, en `src/L4D2MatchStream/Hud/Assets` |
| Roboto Condensed, la fuente de la HUD | The Roboto Project Authors | [github.com/googlefonts/roboto-classic](https://github.com/googlefonts/roboto-classic), SIL Open Font License 1.1 | Sí, en `src/L4D2MatchStream/Hud/Assets/fonts`, con su licencia |
| Noto, la fuente de los nombres para los que Roboto Condensed no tiene letras | Google y Adobe | Los paquetes `fonts-noto-core` y `fonts-noto-cjk` de Ubuntu, SIL Open Font License 1.1 | No. Está en la imagen del contenedor |
| Left 4 Dead 2 HD REMASTERED 2.0, las texturas y los modelos de los mapas en mayor definición | Publicado en el Workshop de Steam por ClipoDEL | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=312294075) | No. El programa lo descarga a la máquina que transmite |
| Informal Skyboxes v2 [Quality4Dead] w/o Color Correction, los cielos de los mapas | Publicado en el Workshop de Steam por Szalik | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=1992392095) | No. El programa lo descarga a la máquina que transmite |
| Bill The Insane Rat, el superviviente Bill como una rata | Publicado en el Workshop de Steam por Dastan | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=2988139377) | No. El programa lo descarga a la máquina que transmite |
| Ellis The Insane Rat, el superviviente Ellis como una rata | Publicado en el Workshop de Steam por Dastan | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3000749287) | No. El programa lo descarga a la máquina que transmite |
| HD Smoother Loading Icon, el icono de carga del juego en mayor definición | Publicado en el Workshop de Steam por ozni; texturas de Royami-kun | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=2888955831) | No. El programa lo descarga a la máquina que transmite |
| HD RNG Stuffed Animals, otros peluches en Dark Carnival | Publicado en el Workshop de Steam por Eileen; modelos de StarMarine614 (Roblox), llevados a Garry's Mod por Pinkolol16 | [Workshop de Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=793890031) | No. El programa lo descarga a la máquina que transmite |
| `caster_system.inc` | CanadaRox, Forgetest | [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins), distribuido con [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), GPL-3.0 | Sí, en `plugins/left4dead2/addons/sourcemod/scripting/include`, copiado tal cual, solo para que el plugin de la cámara compile |
| `readyup.inc` | CanadaRox, Target | Lo mismo | Sí, en la misma carpeta, copiado tal cual, por el mismo motivo |

Un archivo de otro autor que está en este repositorio solo se mantiene aquí bajo control de versiones: sigue siendo propiedad de su autor. Si eres autor de uno de ellos y quieres que se quite, o que se acredite de otra forma, abre una [issue](https://github.com/altair-sossai/l4d2-match-stream/issues) y se hace. Lo mismo vale para cualquier addon que se añada después: entra en esta lista, con sus autores y su dirección en el Workshop, antes de usarse.

## Licencia

El programa está bajo la [licencia MIT](LICENSE). Los plugins están bajo la [GPL-3.0](plugins/LICENSE), como exige SourceMod.
