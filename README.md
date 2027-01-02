# L4D2 Match Stream

🌐 **English** | [Português](README.pt.md) | [Español](README.es.md)

[![Build and publish](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/build.yml)
[![Plugins](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml/badge.svg)](https://github.com/altair-sossai/l4d2-match-stream/actions/workflows/plugins.yml)

> [!WARNING]
> **Experimental.** This project is still being built. It has been broadcasting the matches of one community since 2026-12-25, but parts of it were never tested (see [What was verified](#what-was-verified)), and settings, file names and the way it is installed can still change. Do not rely on it yet.

Broadcasts the matches of a Left 4 Dead 2 server to YouTube from inside the game, with no person operating it. A program watches the server, opens the game when a match starts, joins as a spectator, captures the screen and sends it to YouTube **at least one minute late**, so the broadcast cannot be used to see where the other team is.

## Contents

- [How it works](#how-it-works)
- [What is in this repository](#what-is-in-this-repository)
- [What you need](#what-you-need)
- [The container image](#the-container-image)
- [Installing](#installing)
- [Updating](#updating)
- [Settings](#settings)
- [The plugin](#the-plugin)
- [Development](#development)
- [What was verified](#what-was-verified)
- [Credits](#credits)
- [License](#license)

## How it works

```
L4D2 PlayStats Hub ──(is a match on?)──► L4D2 Match Stream ──(delayed video)──► YouTube
                                              │
                                              ▼
                                     Left 4 Dead 2 (spectator)
                                              ▲
                                              │ which player to watch
                              game server + l4d2_stream_camera plugin
```

1. The program asks the [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub), with the broadcast key of one game server, how that server is broadcast (`GET /api/broadcast/settings`), and then for the live state of the server (`GET /api/v1/servers/{publicId}`).
2. When the broadcast is turned on and the server has a match mode loaded and enough human players for long enough, it starts the game with a Steam account used only for broadcasting and connects to the server.
3. On the game server, the `l4d2_stream_camera` plugin moves that account to the spectators and switches its camera between the players: a survivor in first or third person, an infected player always in third person (in third person it keeps the camera behind the player, turning with them). It goes to the Tank when it spawns. Nobody on the server chooses who it shows. When a match mode with the caster system is loaded (ZoneMod and the others), the plugin also registers the account as a caster, as `!cast` does, and reconnects it once, so that the addons of the broadcast (a HUD, for example) load and `!kickspecs` leaves it on the server. Since version 1.5.2 the plugin only registers the account 10 seconds after its game is active on the server, and the program only starts the broadcast when the game already draws the match (the account active on the list of players and the position of the camera changing).
4. `ffmpeg` captures the screen and the sound into short pieces on disk.
5. Each piece waits for the delay set on the hub (one minute at least) and is then sent to YouTube. The broadcast on YouTube is created when the match starts and closed when the last piece is sent. While YouTube plays the broadcast, the program tells the hub which video is on the air (`PUT /api/broadcast/on-air`, with the broadcast key, repeated while the broadcast lasts) and, at the end, that it left the air (`DELETE /api/broadcast/on-air`), so that the hub can show the video on the live page of the server. When YouTube first says the broadcast is on the air, the program also asks it to allow the video on other sites (embedding), again at each report until YouTube accepts, five times at most: a broadcast created through the API was born with embedding off, and the hub then shows a picture of the broadcast with the way to YouTube instead of the video.
6. When the match ends, the game is closed.

One container broadcasts one game server. Two servers need two containers and two Steam accounts. They can share one YouTube channel: YouTube allows several broadcasts at the same time on a channel (10 at most, and 3 for each stream key), so each container creates its own broadcast and uses its own stream key, named after the public identifier of its game server. Two broadcasts at the same time on one channel were tested on 2026-12-26, with one player on each server; two full matches at the same time, for hours, were not seen yet.

## What is in this repository

| Folder | What it has |
| --- | --- |
| `src/L4D2MatchStream` | The program (.NET 11 worker). |
| `tests/L4D2MatchStream.Tests` | Unit tests. |
| `tests/container` | Manual test of the container image with a stand-in in place of the game. |
| `plugins` | The SourceMod plugins `l4d2_stream_camera` and `l4d2_stream_hud`, and sample settings. |
| `deploy` | Container entry point, settings of the image, the Docker Compose file and examples of the two settings files of a server. Also `azure-pipelines.yml`, which the deploy of the game servers of this community listens to (see [Pipelines](#pipelines)). |
| `.github/workflows` | The pipelines: build and tests, the container image, and the check of the compiled plugin. |
| `branding` | The images and texts in use on the YouTube channel and on the Steam profile of the broadcast accounts. |
| `wiki` | In-depth documentation, in Portuguese: how each part works, the technologies behind it, how to operate it and what was tested. Start at [`wiki/README.md`](wiki/README.md). |

## What you need

| What | Why |
| --- | --- |
| A Steam account for each game server that is broadcast, used only for this | It is the spectator that the viewers watch. Each one must own Left 4 Dead 2, which is a paid game. |
| A YouTube channel with live streaming turned on | One channel is enough for all the servers. |
| A Google Cloud project with **YouTube Data API v3** and an OAuth client | The program creates and closes the broadcasts through it. |
| A Linux machine with an NVIDIA video card that stays on while there are matches | It runs one container for each game server. |
| [L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub) with the live server module, and SourceMod on the game servers | The program learns from the hub how each server is broadcast and when a match is on, and receives from it the access to YouTube. The plugins run on the game server. |

## The container image

The image is built by GitHub Actions and published on the GitHub Container Registry:

```bash
docker pull ghcr.io/altair-sossai/l4d2-match-stream:latest
```

| Tag | What it is |
| --- | --- |
| `latest` | The last commit of `main` that passed the tests. |
| `sha-<commit>` | One commit of `main`. |
| `<version>` | A released version, from a `v<version>` tag. |

The image has the program, `ffmpeg`, a virtual screen, the sound server and the Steam installer of Ubuntu. It has **no game and no Steam account**: Steam downloads itself and Left 4 Dead 2 into the volume of the container the first time, with the account you sign in. The image answers the license question of the Steam installer, so by using it you accept the [Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/).

## Installing

### 1. The machine

- A computer with an NVIDIA video card (the encoder used is NVENC).
- Ubuntu Server 24.04, the NVIDIA driver, Docker and the [NVIDIA Container Toolkit](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/install-guide.html).
- The 32-bit libraries of the NVIDIA driver (`libnvidia-gl-<version>:i386`): the game is a 32-bit program.
- The devices of the video card named in the compose file (`devices:`), as in [`deploy/docker-compose.yml`](deploy/docker-compose.yml). Without them the container loses the video card when systemd reloads its units on the machine (`Failed to initialize NVML: Unknown Error`), and the game freezes until the container is created again.
- `mode = "legacy"` in `/etc/nvidia-container-runtime/config.toml`. In the default mode the container receives only the 64-bit libraries of the driver, and the game would not be drawn by the video card. For the same reason the Compose file uses `runtime: nvidia`, not `gpus`.
- Ubuntu 24.04 does not let a program inside a container create user namespaces, which Steam needs. The Compose file turns off the seccomp and AppArmor profiles of Docker for the container and unmasks its system paths (`security_opt`), and Steam then runs under the `steam` AppArmor profile that Ubuntu already has. Nothing has to change on the machine.
- Nothing has to reach the machine from the internet: the game connects out to the game server and the video goes out to YouTube, so no port is forwarded on the router. Because the container runs an old game with those profiles off, keep it away from the rest of your network: a firewall rule on the machine that drops what the Docker networks send to private addresses (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`) leaves the container the internet and nothing else. A game server on the same network then needs its address and port allowed.

### 2. The plugin, on each game server

1. Copy the content of `plugins/left4dead2` over the `left4dead2` folder of the game server.
2. Add `exec stream_camera.cfg` at the end of `cfg/server.cfg`.
3. On L4D2 PlayStats Hub, open the game server in the administration and, on the **Broadcast** tab, fill **Broadcast account** with the SteamID64 of the account that broadcasts. The game server needs the `l4d2_broadcast_accounts` plugin of the hub, which reads it.
4. Match modes unload every plugin that is not in their list. Add `sm plugins load optional/l4d2_broadcast_accounts.smx`, `sm plugins load l4d2_stream_camera.smx` and `sm plugins load l4d2_stream_hud.smx` to the plugin list of each match mode that is broadcast (`cfg/cfgogl/<mode>/shared_plugins.cfg` or `confogl_plugins.cfg`), or the camera stops and the HUD of the video shows only its text when the match mode loads.
5. After installing or updating a plugin, check the version the server loaded: `sm plugins list` on its console, with a match mode loaded. A match that is running keeps the old plugin until the match mode is loaded again. The plugins are not in the image of the container: updating the image does not update them, and taking a new version to each game server is a step of its own. For the game servers of this community a pipeline does it (see [Pipelines](#pipelines)).

### 3. YouTube

The program creates and closes the broadcasts through the YouTube Data API v3, in the name of the channel. For that it needs three values: the **client ID** and the **client secret** of an OAuth client of a Google Cloud project, and a **refresh token** of the channel. They are created once, typed on the hub (step 3.6) and serve every game server that is broadcast to the channel.

**It costs nothing.** The project needs no billing account (do not link one), the YouTube Data API v3 has no paid plan, and the OAuth screens are free. Each project has 10,000 quota units a day and each request of the program costs 1, except the one that lets the video play on other sites, which costs 50; when the quota of a day ends, the API refuses the requests until midnight in the Pacific time zone, and nothing is charged. A broadcast that YouTube or the site refuses to start is tried again one minute later, not at every check, so a refusal that lasts does not spend the quota of the day.

**3.1 The channel.** It needs live streaming turned on, which asks for a verified phone number, and YouTube takes up to 24 hours to allow the first broadcast. For the video to play on the live page of the hub, the channel also needs its advanced features activated (YouTube Studio > Settings > Channel > Feature eligibility): YouTube lists embedding live streams among them. The program asks for embedding by itself when the broadcast goes on the air; if a broadcast still shows only its picture on the hub, tick "Allow embedding" on it in YouTube Studio.

**3.2 The project.** In the [Google Cloud console](https://console.cloud.google.com), signed in with the Google account that owns the channel, create a project:

| Field | Value |
| --- | --- |
| Project name | Any, such as `l4d2-match-stream`. The project ID is fixed when the project is created. |
| Organization | None. |
| Billing account | None. |

Then open **APIs & Services > Library**, find **YouTube Data API v3** and press **Enable**.

**3.3 The consent screen.** Open **Google Auth Platform** and press **Get started**:

| Field | Value |
| --- | --- |
| App name | Any, such as `L4D2 Match Stream`. It is what the consent screen shows. |
| User support email | Your email. |
| Audience | **External**. Internal only exists in Google Workspace. |
| Contact information | Your email. Google writes to it about the project. |
| Google API Services: User Data Policy | Accept it. |

On **Branding**, fill the rest. On 2026-12-24 the **Publish app** button of the next step stayed off, with the message "complete the configuration on the Branding page", while only the home page and its domain were saved, and turned on after the privacy policy link, its domain and the logo were saved together:

| Field | Value |
| --- | --- |
| App logo | Optional. A square image, 120 x 120, up to 1 MB. |
| Application home page | The site of the community, such as `https://example.com`. |
| Application privacy policy link | A public page. [`PRIVACY.md`](PRIVACY.md) of this repository says what the program does with the access: `https://github.com/altair-sossai/l4d2-match-stream/blob/main/PRIVACY.md`. |
| Application terms of service link | Optional. It can stay empty. |
| Authorized domains | The domain of each link above: `example.com` and `github.com`. |

On **Data access**, press **Add or remove scopes**, paste `https://www.googleapis.com/auth/youtube` in the box at the end of the list, press **Add to table**, **Update** and **Save**. It is the scope "Manage your YouTube account", which Google calls sensitive.

On **Audience**, press **Publish app** and confirm, so the status becomes **In production**. In **Testing** the authorization expires 7 days after it is given, and the refresh token with it. From here on the console says that the app needs verification, because of the sensitive scope and the logo: for the channel of the owner of the project it is not needed. An app that is not verified serves up to 100 accounts and shows the screen "Google hasn't verified this app" once, in step 3.5.

**3.4 The OAuth client.** On **Clients**, press **Create client**:

| Field | Value |
| --- | --- |
| Application type | **Desktop app**. It is the type that accepts the address `http://127.0.0.1` of step 3.5. |
| Name | Any, such as `l4d2-match-stream`. Only the console shows it. |

Press **Create** and then **Download JSON** at once: Google shows the client secret only at this moment. The file has `client_id` and `client_secret`. Keep it somewhere safe and never commit it.

**3.5 The refresh token.** Once, on a computer with a browser:

1. Open this address in the browser, with the client ID in place of `<client-id>`:

   ```
   https://accounts.google.com/o/oauth2/v2/auth?client_id=<client-id>&redirect_uri=http://127.0.0.1:53682&response_type=code&scope=https://www.googleapis.com/auth/youtube&access_type=offline&prompt=select_account%20consent
   ```

2. Choose the Google account and then **the channel**. When the channel is a brand account, Google lists the personal account and the channel: the choice of the personal account gives a refresh token of the personal channel, and the broadcasts would be created there. On "Google hasn't verified this app", press **Advanced** and **Go to** the app, and allow the access.
3. The browser goes to `http://127.0.0.1:53682/?code=<code>&scope=...` and shows that the page cannot be opened, because nothing answers at that address. It is expected. Copy the value of `code` from the address bar.
4. Trade the code for the refresh token. The code is valid for a few minutes and only once:

   ```bash
   curl -s https://oauth2.googleapis.com/token -d client_id=<client-id> -d client_secret=<client-secret> -d code=<code> -d grant_type=authorization_code -d redirect_uri=http://127.0.0.1:53682
   ```

   The answer has `refresh_token`, which does not expire while the app is in production and the access is not removed, and `access_token`, which is valid for one hour.
5. Check that it is the right channel. The answer has the title of the channel:

   ```bash
   curl -s -H "Authorization: Bearer <access-token>" "https://www.googleapis.com/youtube/v3/channels?part=snippet&mine=true"
   ```

**3.6 Where each value goes.** On L4D2 PlayStats Hub, in **Administration > Settings > Broadcasts**, type the three values: `client_id`, `client_secret` and `refresh_token`. None of them goes in a file of the machine that broadcasts.

The hub stores the client secret and the refresh token encrypted, never shows them again, and gives the program only an access token, which is valid for a short time. The refresh token never reaches the machine that broadcasts. To take the access away, remove the app in [Third-party apps and services](https://myaccount.google.com/connections) of the Google account, with the channel chosen.

### 4. The container

On L4D2 PlayStats Hub, open the game server in the administration:

1. On the **Broadcast** tab, turn the broadcast on and choose how the server is broadcast (see [Settings](#settings)).
2. On the **Broadcast key** tab, generate the **broadcast key** of the server. It looks like `<server public id>:<secret>` and is what tells the hub which game server the container broadcasts.

Then, on the machine:

```bash
cd deploy
cp server.env.example servidor-1.env
# fill servidor-1.env
cp server.settings.env.example servidor-1.settings.env
docker compose up -d servidor-1
```

The `.env` file of a container has only this:

| Variable | Value |
| --- | --- |
| `TZ` | Time zone of the machine, such as `America/Sao_Paulo`. |
| `VNC_PASSWORD` | Only while Steam needs a person, as described below. |
| `Stream__Hub__Url` | Address of the hub, such as `https://example.com`. |
| `Stream__Hub__Key` | The broadcast key of the game server, `<server public id>:<secret>`. Keep it secret: with it, anyone can ask the hub for the access to the channel. |
| `Stream__Broadcast__Kind` | `YouTube`. |

A second file, `servidor-1.settings.env`, holds what is not a secret: the addons and the fonts the program installs, and console commands for the game (see [Addons and fonts](#addons-and-fonts)). The container reads both, and the second one may not exist. Having no secret, it can be kept under version control, which `servidor-1.env` cannot.

The first time, Steam needs a person: set `VNC_PASSWORD` (up to 8 characters) in the `.env` file, open an SSH tunnel to port 6081 of the machine and open `http://localhost:6081/vnc.html`. Accept the Steam installer, wait for the download, sign in to Steam with the broadcast account and keep "Remember me" marked. Steam starts hidden: `docker compose exec servidor-1 steam steam://open/main` shows its window and `docker compose exec servidor-1 steam steam://install/550` opens the installation of Left 4 Dead 2. Steam installs the Steam Linux Runtime 1.0 together with the game, and the container needs both. The sign-in and the game stay in the volume of the container. Afterwards, remove `VNC_PASSWORD`.

The program does not ask Steam to open the game: it runs `stream-game`, a script of the image that starts the game from the volume with the libraries of the Steam Linux Runtime 1.0 and, when `STREAM_GPU` is `1`, through VirtualGL. Steam only has to be open and signed in. Opened by Steam, the game waits behind a window about shaders and draws without the video card. The output of the game goes to `game.log` in `/tmp/runtime-stream`.

### 5. Turn off the Steam notifications

The capture takes the whole screen of the container and everything it plays, and Steam draws its windows and its notifications on that same screen. A friend request sent to the broadcast account, which anyone can send, would go on air with the name and the picture of who sent it, and with its sound. Turn the notifications off once, before the first broadcast. The setting stays in the volume.

With no broadcast on air and the remote screen on, as for the first sign-in:

1. `docker compose exec servidor-1 steam steam://open/settings` opens the settings of Steam.
2. In **Notifications**, set **Show Notification Toasts...** to **Never**. The sound of the notifications goes off with it.
3. Close the window. A Steam window left open stays on the screen that goes on air, and the first page of the settings shows the e-mail address of the account.

## Updating

`Build and publish` publishes a new image on every change of `main`. This repository updates no machine: whoever runs the containers brings the new image, by hand or with an automation of their own.

```bash
cd ~/l4d2-match-stream
docker compose pull
docker compose up -d servidor-1
```

`docker compose up -d` recreates the container, which ends a broadcast that is on air. With no broadcast on air, `docker compose exec -T servidor-1 sh -c "pgrep -x hl2_linux || pgrep -x ffmpeg"` prints nothing. `deploy/docker-compose.yml` changes together with the image: when it changes here, copy the change into the file of the machine by hand. Do not let an automation take the file from the commit an image names (its label `org.opencontainers.image.revision`): the file decides what the container reaches of the machine.

Stopping and starting is not recreating. `docker compose stop` followed by `up -d`, `docker compose restart` and turning the machine on again start the **same** container, which keeps the files of the run before. With an image from before the night of 2026-12-25, a container stopped and started again (`stop` and `up -d`, the case that was seen) restarted in a loop, with `E: [pulseaudio] main.c: Daemon startup failed.` in the log; the way out is `docker compose up -d --force-recreate servidor-1`. The start script of today removes those files.

An automation that does this by itself does not belong here. This repository is public, and a GitHub Actions runner of a public repository, installed on the machine, can be made to run the code of a pull request of someone else. Keep it in a private repository or on the machine itself.

## Settings

### On the hub

How a game server is broadcast is set on L4D2 PlayStats Hub, on the **Broadcast** tab of the game server in the administration. The program reads it with the broadcast key when it starts and once a minute, so a change needs no restart. A broadcast that is already on air keeps the delay, the title, the privacy and the video it started with.

| Setting | What it is |
| --- | --- |
| Broadcast on or off | Off, no match of the server is broadcast. Turned off during a broadcast, it ends as when the players leave. |
| Title | Title of the broadcast. `{campaign}`, `{score}` (of the game on air, once its first map has ended), `{server}` and `{date}` are replaced. The title follows the game during the broadcast, as late as the video. |
| Privacy | `Public`, `Unlisted` or `Private`. |
| Minimum players | Human players, survivors plus infected, for a match to count. Bots and spectators do not count, and neither does a server with no match mode loaded (the site shows no configuration for it), where the game would give the broadcast account a survivor. The site uses 4 when the field is empty, so the broadcast starts while the server is still filling. |
| Seconds to start | Time with enough players before the broadcast starts. |
| Seconds to stop | Time without enough players before the broadcast ends. |
| Delay | How late the viewers see the match. The program always keeps it between 1 and 15 minutes. |
| Video quality | `720p` (1280x720) or `1080p` (1920x1080). The site uses 1080p when nothing is chosen. |
| Frames per second | `30` or `60`. The site uses 60 when nothing is chosen. |
| Video bitrate | In kbps. Empty, the site uses 4000 for 720p at 30, 6000 for 720p at 60, 8000 for 1080p at 30 and 12000 for 1080p at 60. |
| Broadcast account | SteamID64 of the account that broadcasts, which the plugins on the game server read. |

The access to YouTube is set in **Administration > Settings > Broadcasts** (step 3.6 of [Installing](#installing)), and the broadcast key of each game server is generated on its **Broadcast key** tab and goes in `Stream__Hub__Key`.

### On the machine

Every setting below can be given as an environment variable, with `__` between the levels (`Stream__Hub__Url`), or in the JSON file passed with `--SettingsFile`. The image already has the ones of the game and of the capture.

| Setting | Default | What it is |
| --- | --- | --- |
| `Stream:Hub:Url` | | Address of the hub. |
| `Stream:Hub:Key` | | Broadcast key of the game server, generated on the hub. It tells the hub which server is broadcast and is sent only to read the broadcast settings, to ask for the access to YouTube and to tell the hub which video is on the air. |
| `Stream:Hub:AllowHttp` | `false` | The program only starts with an `https` address of the hub, or one of this machine itself, because the broadcast key goes to it. `true` accepts another address, for tests. |
| `Stream:Hub:PollInterval` | `00:00:10` | Time between two questions to the hub about the live state of the server. |
| `Stream:Hub:SettingsInterval` | `00:01:00` | Time between two readings of the broadcast settings on the hub. |
| `Stream:Hub:MatchesInterval` | `00:01:00` | Time between two readings of the matches of the server, which the title and the description of the broadcast are written from. |
| `Stream:Hub:Timeout` | `00:00:10` | Time the program waits for an answer of the hub. |
| `Stream:Game:Executable`, `Arguments` | | How the game is started. `{address}`, `{consolePort}`, `{clientPort}`, `{width}` and `{height}` are replaced. |
| `Stream:Game:WorkingDirectory` | | Folder the game is started in. Empty, it is the folder the program runs in. |
| `Stream:Game:ProcessName` | | Name of the process of the game, to know that it is open and to close it. |
| `Stream:Game:ConsolePort` | `27999` | Port of the console of the game (`-netconport`). |
| `Stream:Game:ClientPort` | `27005` | Port the game talks to the game server from (`{clientPort}`, in `+clientport`). The Compose file gives one to each container, `27667` and `27668`: two games behind the same router that talk to the same address from the same port can fail to connect. |
| `Stream:Game:StartCommands` | | Console commands sent once after each start of the game, when it first arrives on the server. They go before `ConnectedCommands`, and `{width}` and `{height}` are replaced. |
| `Stream:Game:ConnectedCommands` | | Console commands sent once the game is on the server and again at every check while it is there, because the server can open its welcome window later. |
| `Stream:Game:StartTimeout` | `00:03:00` | Time the game has to join the server the first time. |
| `Stream:Game:CheckInterval` | `00:00:15` | Time between two checks of the game and of the capture. |
| `Stream:Game:JoinTimeout` | `00:01:30` | Time between two tries to join again during a broadcast. |
| `Stream:Capture:FfmpegPath` | `ffmpeg` | The `ffmpeg` program that captures and sends the video. |
| `Stream:Capture:InputArguments` | | `ffmpeg` arguments of the screen and sound inputs. |
| `Stream:Capture:VideoArguments` | | `ffmpeg` arguments of the filters of the picture, used when the broadcast goes without the HUD. |
| `Stream:Capture:HudInputArguments`, `HudVideoArguments` | | `ffmpeg` arguments of a broadcast with the HUD: its image as one more input, and the filters that put it over the game in the place of `VideoArguments`. `{hudImage}`, `{hudHeight}` and `{hudTopHeight}`, the height of the band at the top, are replaced. |
| `Stream:Capture:EncoderArguments` | | `ffmpeg` arguments of the encoders. The interval between key frames must be `SegmentSeconds`. In both lists `{width}`, `{height}`, `{framesPerSecond}`, `{videoBitrate}` (kbps) and `{videoBuffer}` (two seconds of the bitrate, in kbps) are replaced by what the site chose. |
| `Stream:Capture:Video:Width`, `Height`, `FramesPerSecond`, `BitrateInKbps` | `1280`, `720`, `60`, `6000` | The video used when the site does not choose it, as a hub older than these settings. |
| `Stream:Capture:SegmentSeconds` | `2` | Length of each piece. |
| `Stream:Capture:Directory` | | Folder of the pieces that wait for the delay. |
| `Stream:Hud:Enabled` | `false` | Draws the HUD over the video (see [A HUD for the viewers](#a-hud-for-the-viewers)). The image turns it on. |
| `Stream:Hud:GameLog` | | File the game writes its console to (`-condebug`), where the program reads the state of the match. The image sets it. |
| `Stream:Hud:Image` | | File the program draws the HUD on and `ffmpeg` reads it from. The image sets it, in the memory of the machine. |
| `Stream:Hud:Brand` | | Text beside "L4D2" at the bottom left of the video, such as the address of a site. Empty, nothing is written there. |
| `Stream:Broadcast:Kind` | `Rtmp` | `YouTube` creates the broadcast through the API, with the stream key of the channel that has the public identifier of the game server as its name, which the program finds or creates. `Rtmp` sends to `RtmpUrl`. |
| `Stream:Broadcast:RtmpUrl` | | Where the video is sent when `Kind` is `Rtmp`. |
| `Stream:Addons:Directory` | | Addons folder of the game. The image sets it. Empty, no addon is installed or removed. |
| `Stream:Addons:Workshop` | | Numbers of the items of the Steam Workshop the program installs in that folder (see [Addons and fonts](#addons-and-fonts)). |
| `Stream:Addons:FontsDirectory` | | Folder of the fonts of the game. The image sets it. |
| `Stream:Addons:Fonts` | | `https` addresses of font files (`.ttf`, `.otf`) or of `.zip` archives with fonts, which the program installs in that folder. |
| `Stream:Addons:ChatFontPercent` | `100` | Size of the font of the chat of the game, as a percentage of the size the game gives it. `100` leaves the chat as it is (see [A bigger chat](#a-bigger-chat)). |

The container also reads `VNC_PASSWORD` (turns on the remote screen), `STREAM_GPU` (`0` makes the game draw without the video card; Steam itself never uses it), `STREAM_STEAM` (`0` does not start Steam), `SCREEN_WIDTH` and `SCREEN_HEIGHT` (the screen of the container, `1920` and `1080`: the game window is drawn in its top left corner, so it has to be at least as large as the largest video quality) and `GAME_VIDEO_SETTINGS` (values written in the video file of the game before it starts, as `name=value` separated by spaces; the image sets `mat_antialias=4 mat_forceaniso=16`). The film grain of the game is turned off in `Stream:Game:Arguments` (`+mat_grain_scale_override 0`), because it more than doubles the bitrate a still picture needs. The same arguments make the game draw in a single thread (`+mat_queue_mode 0`): with its own choice the game drew about 17 pictures per second inside the container instead of 60, and in a test it did not take this value from its video file. They also turn the crosshair on (`+crosshair 1`): the game in production had `crosshair 0` saved in its settings, so the first person view of the broadcast had no crosshair, and an argument wins over the saved value. They set the sound too: `+volume 0.7` leaves the sounds of the game below the voice of the players, and `+voice_scale 1` leaves that voice as it comes, because above `1` it is cut. And `+clientport` gives the game the port of `Stream:Game:ClientPort`.

### Addons and fonts

The broadcast account is a caster on the game server, so a match mode lets its addons load. The program installs by itself the addons and the fonts of the game, from two lists in the settings, so a machine that is installed again gets them back with no step by hand.

- `Stream:Addons:Workshop` has the numbers of the items of the Steam Workshop, the number at the end of the address of each item. The program asks Steam where the file of each one is and downloads it as `workshop_<number>.vpk` into the addons folder of the game. It downloads an item again when its author publishes a new version, and removes the ones that left the list. A `.vpk` put in the folder by hand is left alone.
- `Stream:Addons:Fonts` has `https` addresses of a font file or of a `.zip` archive with fonts. Each address is downloaded once, and only the font files of an archive are taken.

The program checks the lists when it starts and every six hours, never while the game is open, and tries again ten minutes after a failure. A download only takes the place of an addon when it came whole, and while Steam does not answer what is installed stays. The game turns on by itself every addon it finds in its folder. Steam gives the file of an item to anyone without an account, which is what this uses: an item that needs the Steam client to be downloaded is refused and said so in the output of the container.

The lists are not a secret, so they go in `servidor-1.settings.env` (`deploy/server.settings.env.example` has the ones below):

```ini
Stream__Addons__Workshop__0=312294075
```

An addon is the work of its author, and none of them is part of this repository or of the image. Before one is used here it is listed in [Credits](#credits), with its authors and its address.

### A HUD for the viewers

The program draws a HUD of its own over the video, in one band at the top: the score, the points of the way, the bonus, how far the survivors are, where the Tank and the Witch come, who gets the Tank, and the players of each team one below the other, with the health, the weapons of the survivors, and the class and the damage of the infected. The player on the camera has a panel at the bottom, with the picture, the name, every item, the health and the connection. The drawing follows [The Neutral Casting HUD](https://steamcommunity.com/sharedfiles/filedetails/?id=545743473), which the broadcasts used before, and adds what only the spectator panel of ZoneMod showed; the middle, between the two teams, is our own, in three blocks: the distance over the way with the Tank and the Witch, the score, and the bonus over the next Tank. It is not an addon: nothing is installed in the game, and nobody who plays sees it or downloads anything. The list of the infected the game itself shows to a spectator, at the bottom, is turned off for the broadcast account (`hud_zombieteam 0`, in `Stream:Game:ConnectedCommands`).

![The HUD, with made-up names and numbers, over a picture of the real game](wiki/imagens/hud/00-game.jpg)

| The Tank is alive | A survivor on the last life |
| --- | --- |
| ![Tank](wiki/imagens/hud/04-tank.png) | ![Last life](wiki/imagens/hud/05-last-life.png) |

The plugin `l4d2_stream_hud`, on the game server, writes the state of the match twice a second on the console of the broadcast account, and of nobody else. Every 5 seconds it writes everything, and in between only the lines that changed. The game writes its console to a file, the program reads it from there and draws, and `ffmpeg` puts the drawing over the picture. The pictures are always the ones of the characters and of the classes, never the photo of a player.

The image has it turned on. Only the text beside "L4D2", at the bottom left, is a choice of each server, in `servidor-1.settings.env`:

```ini
Stream__Hud__Brand=example.com
```

A server without the plugin only shows that text. If the HUD cannot be drawn, the broadcast goes on without it. `Stream__Hud__Enabled=false` turns it off. More examples, and how it works, are in the [wiki](wiki/03-codigo/14-hud-da-transmissao.md), in Portuguese.

### A bigger chat

The chat of the game is small for who watches a broadcast, above all on a phone. `Stream:Addons:ChatFontPercent` makes its font bigger: `160` turns the 22 of a 1920x1080 picture into 35.

```ini
Stream__Addons__ChatFontPercent=160
Stream__Game__StartCommands__0=mat_setvideomode {width} {height} 0
Stream__Game__StartCommands__1=mat_setvideomode {width} {height} 1
```

The game only takes the font of its chat from a file of its own, so the program builds a small addon, `stream_chat_font.vpk`, in the addons folder: the chat scheme of the installed game (`resource/chatscheme.res`, read from the package of the game) with every size of the font `ChatFont` multiplied. No file of the game is kept in this repository or in the image, and an update of the game is followed at the next check. `100`, the default, removes the addon. The values go from `50` to `300`.

The game reads its fonts before it loads the addons, so the new size only shows after the video mode is set again, which the two start commands do, once for each time the game is opened. The box of the chat keeps its size: with a bigger font, fewer lines fit in it.

Tested with the real game in the container, in 1920x1080: with the file the program builds and the two video mode commands sent at the menu, the font of the chat went from 22 to 35, seen on a local map. That same evening the first real broadcast with it showed the chat at the new size. The size is for a caster in a match mode, as every addon: on a server where the account is not a caster, setting the video mode again gives the chat the size of the game back, which was seen on the empty production server.

## The plugin

`l4d2_stream_camera` only acts on the broadcast account chosen for the game server on L4D2 PlayStats Hub, which it learns from the `l4d2_broadcast_accounts` plugin of the hub, and only after Steam confirms the account. The hub plugins leave that account out of the queue, of the live server page and of the spectators that wait for a place.

| ConVar | Default | What it is |
| --- | --- | --- |
| `stream_camera_enabled` | `1` | `0` turns the plugin off. |
| `stream_camera_min_seconds` / `stream_camera_max_seconds` | `15` / `30` | Time the camera stays on one player while nothing happens. |
| `stream_camera_third_person_chance` | `50` | Chance, from 0 to 100, of showing a survivor in third person. It was `30` until version 1.5.2. An infected player is always shown in third person (since version 1.6.0). |
| `stream_camera_infected_chance` | `30` | Chance, from 0 to 100, of showing an infected player. |
| `stream_camera_tank_seconds` | `20` | Time the camera stays on the Tank, in third person, when it spawns or changes hands, in seconds. `0` leaves the Tank to chance. |
| `stream_camera_tank_chance` | `50` | Chance, from 0 to 100, of showing the Tank, in third person, each time the camera takes turns while it is alive. With the director on, a Tank played by a person is the action for as long as it lives. |
| `stream_camera_director` | `1` | Takes the camera to the action, as described below. `0` only takes turns between the players. |
| `stream_camera_action_seconds` | `6` | Shortest time the camera stays on one player before the action somewhere else takes it, in seconds. It was `4` until version 1.5.2. |
| `stream_camera_caster` | `1` | Registers the broadcast accounts as casters when the match mode has the caster system, and reconnects them once so that their addons load. Since version 1.5.2 the registration comes 10 seconds after the game of the account is active on the server. |
| `stream_camera_third_person_pitch` | `10` | How far down the camera looks in third person, in degrees. The camera stays behind the player and turns with them; `0` looks straight ahead. |
| `stream_camera_hide_ready_panel` | `1` | Hides the panel of the ready-up from the broadcast accounts, which covers the left of the picture while the players get ready. |

With nothing happening, the camera takes turns between the players. When something happens, the director takes it there: the game server tells the plugin what each player does, and each of those moments gives the player an interest that falls by half every 5 seconds. The player with the most interest is the action, and the camera goes to them when the shot on screen is over or when their interest is one and a half times the one on screen, never before `stream_camera_action_seconds`. While the action is on the player on screen the camera stays, and when it is over the camera goes back to taking turns.

| What happens | Where the camera goes |
| --- | --- |
| An infected player takes a body, or uses the attack of its class | To that infected, in third person: the camera behind it shows the infected and whom it attacks. |
| A survivor is pounced, pulled, ridden or charged | To the survivor or to the infected that has them, in third person, for as long as the hold lasts. The camera does not cut from one to the other: both show the same scene (since version 1.6.0). |
| A survivor goes down or hangs from a ledge | To the survivor, in third person. |
| The Tank is alive | To the Tank, in third person: after the focus of `stream_camera_tank_seconds`, it counts as action for as long as it lives, so the camera keeps coming back to it. During a shot the camera leaves it only for something stronger, such as a survivor who went down; when a shot ends, it can go to the action of another player. |
| A survivor fights a horde, hurts a special infected, wakes or kills the Witch, or helps a teammate up | To that survivor, in first person. |

A bot counts half of a person. The camera of a player is still the only one: there is no free camera.

`l4d2_stream_hud` writes the state of the match on the console of the same account, for the [HUD of the video](#a-hud-for-the-viewers). `stream_hud_enabled` (`1`) set to `0` stops it. It asks the plugins of the match mode for the bonus and for the place of the Tank and of the Witch, and leaves out what the mode does not have. The list of spectators follows the order of the queue with `l4d2_shared_queue` 1.4.0 or newer, and has no numbers without it. Update the program before this plugin: 1.4.0 needs the program of 2027-01-02 or newer.

The addons of the broadcast go in the `left4dead2/addons` folder of the game, inside the volume of the container. The server only lets them load for casters, and only while a match mode is loaded.

Building: `plugins/build.sh` (Linux, or WSL on Windows) or `plugins/build.ps1` (Windows), with `SPCOMP` pointing to the compiler of SourceMod 1.12.0.7260. The `.smx` in the repository has to be the one the Linux `spcomp64` of that version produces: the Plugins workflow compiles with it (`build.sh --check`) and fails on any different byte. Build with `build.sh` before a commit; `build.ps1` is for building while developing. The `include` folder has the contracts of two plugins of other authors, copied as they are so that the plugins compile: `caster_system.inc` (by CanadaRox and Forgetest) and `readyup.inc` (by CanadaRox and Target), both from [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins) and distributed with [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), under the GPL-3.0. It also has two contracts of our own: `l4d2_broadcast_accounts.inc`, of the plugin of the hub, and `l4d2_match_natives.inc`, with what the plugins ask to the plugins of the match modes.

## Development

```bash
dotnet build
dotnet test
```

To test the image without the game, with a stand-in window, a file in place of the hub and a local RTMP server in place of YouTube:

```bash
cd tests/container
docker compose up --build
# watch it: ffplay rtmp://localhost:1936/live/servidor-test
# end the match: cp fixtures/empty.json hub/api/v1/servers/servidor-test
```

The picture has the time it was captured written on it, to compare with the clock.

The tests of the HUD write a picture of each situation in `artifacts/hud`. They check that the picture was made, not how it looks: that is for a person to compare.

```bash
dotnet test --filter "FullyQualifiedName~Tests.Hud"
```

### Pipelines

| Workflow | When | What it does |
| --- | --- | --- |
| **Build and publish** (`build.yml`) | Pull requests, commits on `main` and `v*` tags, except changes only to the documentation, the files of `branding`, the examples of `deploy` or the plugins | Builds the program and runs the unit tests, then builds the container image. On `main` and on tags it also publishes the image. |
| **Plugins** (`plugins.yml`) | Changes in `plugins` | Compiles the plugins with SourceMod 1.12.0.7260 and fails when a committed `.smx` is not the result of the committed source. |
| `deploy/azure-pipelines.yml`, on Azure Pipelines | Changes to a committed `.smx` on `main` | Runs the same check as **Plugins**, with the same compiler (`plugins/sourcemod.sh`, then `build.sh --check`). The deploy of the game servers of this community listens to it: it starts only when a run passes and takes the plugins from the commit of that run, so a new version of a plugin reaches them with no step by hand, and a `.smx` that is not the result of its source does not reach them. The check was run by hand on a Linux disk (the repository as it is passes; a changed `.smx` and a `.smx` without source fail); on Azure it has not run yet. |

The image always goes to the GitHub Container Registry, with the token of the workflow. It also goes to Docker Hub, as `<user>/l4d2-match-stream`, when the repository has the variable `DOCKERHUB_USERNAME` and the secret `DOCKERHUB_TOKEN` (an access token of that account with permission to write).

## What was verified

| Part | State |
| --- | --- |
| Match detection, session states, delay queue, YouTube requests | Unit tests. |
| Broadcast settings and access to YouTube read from the hub with the broadcast key | Unit tests. The settings were read from a real hub with a generated broadcast key, and in the container from a stand-in site, where turning the broadcast off ended it and turning it on started another. The access to YouTube through the hub was asked for in production on 2026-12-24, and the hub answered `200`. |
| Plugin: spectator, camera switching | Tested on a local game server with bots. |
| Plugin: caster registration and reconnect in ZoneMod | Tested on a local game server in ZoneMod, with a real broadcast account that joined from the container. The addons of the account loading afterwards was seen on a production server (the row below). |
| Addons and fonts installed by the program | Unit tests. On 2026-12-25 the new program ran in the real container, beside the published one: it downloaded the HUD from the Workshop (byte for byte the file that had been copied by hand), left alone two addons that were up to date, removed one that left the list and downloaded it again when it came back, refused a number that is no item, and installed the font. The game turned the new files on by itself. With the HUD, the HD textures and the skies installed this way, the account joined a production server in ZoneMod, the addons loaded, and the game drew 53 to 57 pictures per second in 1920x1080, with about 120 MiB more of video memory. Published on the night of 2026-12-25: the addons installed by the published image (the HUD, the HD textures and the sky) were loaded by the game connected to the real server with the match mode, as caster. **Not tested:** a whole match of 8 players with the addons. |
| The HUD over the video | Unit tests, which also write a picture of each situation. On 2026-12-30, with the real game in the container and a test server in ZoneMod with bots: the numbers followed the match through both halves of a map, with a Tank, a survivor down, one on the last life and one dead; the video kept 60 pictures per second in 1920x1080, and neither the encoder nor the game server used measurably more processor. On the same day, in production, an unlisted broadcast on YouTube with one player and three bots: the HUD was right in the ready-up and in the live round. The drawing used now, of the same day, was seen in another unlisted broadcast, with the real game and 23 situations of made-up data; its band at the top was made 15% smaller after it, and the panel of the player on the camera was added: both were then seen in a match with real players on both teams, where the panel covered the list of the infected of the game, now turned off. **Not tested:** the Tank passing from one player to another. |
| A bigger font in the chat | Unit tests. On 2026-12-27, in the real container, the file built by the program from the package of the real game made the font of the chat go from 22 to 35, with the video mode set again at the menu. That same evening it was seen on a real broadcast, with 12 players: the chat lines had the new size. |
| Video on the air told to the hub | Unit tests, and seen in production on the night of 2026-12-25, with a real match, real public broadcasts and the real hub: the program asked YouTube, YouTube said `live`, the program told the hub, and the live page of the server showed the video; the page of a server without a broadcast showed none. When the broadcast ended, the video left the page by itself. |
| The video playing inside the hub (embedding) | Seen in production on the night of 2026-12-25, at the third attempt of the program to ask for it. A broadcast created without a word about embedding was born with it off: the player answered error 150, the hub showed the picture of the broadcast with the way to YouTube, and ticking "Allow embedding" by hand in YouTube Studio, on the broadcast already on the air, made it play at once. Asked for when the broadcast is created (`contentDetails.enableEmbed`), YouTube refused the whole broadcast (`400 invalidEmbedSetting`). Asked for on the video right after the broadcast was created (`videos.update`, `status.embeddable`), YouTube answered 200 and ignored it. Asked for when the broadcast first goes on the air, it worked: the next broadcast played inside the hub by itself. During the same night the advanced features of the channel went from eligible to activated, and nobody recorded when, so the test does not tell which of the two changes was decisive, or whether both are needed. Later that night, with the request repeated up to five times, YouTube accepted it on two more production broadcasts; the repetition after a refusal has unit tests only. The hub, checked in a browser: the video plays on the page, hiding and showing it is remembered, and a private broadcast is not shown. **Not tested:** a private or unlisted broadcast from end to end, and asking at creation on a channel whose advanced features are already activated. |
| Crosshair in the first person view | Seen on the night of 2026-12-25 after `crosshair 1`; the published image starts the game with it. |
| Black broadcast on a new match | **Fixed on the night of 2026-12-25.** On a new match, with the game opened from scratch, the game showed a completely black world (its console was still drawn, and the video card and the encoder were working) and the whole broadcast went out black; sending `retry` to the console of the game brought the picture back. The cause is proven: on a new match the caster system sends the account back into the server; on that second entry the server already lists it as active about 15 seconds before the game draws the match, and the two video mode commands sent in those seconds to a game that had just been opened left the picture black. The fix has two halves: plugin 1.5.2 only registers the account as a caster 10 seconds after its game is active, and the program only takes the game as ready when the position of the camera changes (or after one minute). Seen in production on two new matches in a row, with one player: the broadcast started 1 min 51 s and 1 min 36 s after the game was opened, with picture. **Not tested:** a full match of 8 players, a map change during a broadcast with the new rule, and a match with nobody to watch (the one-minute limit has unit tests only). If a broadcast still goes out black, send `retry` to the console of the game and check the version of the plugin on the game server. |
| Container stopped and started again | On the night of 2026-12-25, a container stopped and started again (the same container, not a recreated one) restarted in a loop: the sound server did not start with the files of the run before. The start script now removes them, and with it the same container came back twice in production. Turning the machine off and on with the fixed script was tested on the same night, at 23:29: the container came back by itself, without the restarts. |
| Game controlled through the console port | Tested on Windows. |
| Capture, delay of one minute, end of the match, game or capture that stops | Tested on Windows against a local RTMP server. |
| Container image: screen, sound, capture, delay | Tested with a stand-in in place of the game. |
| Two broadcasts at the same time on one YouTube channel | Seen in production on 2026-12-26, for about 25 minutes, with one player on each game server: both opened and ended by themselves, and the video card stayed at about half of its use, with two NVENC sessions. **Not seen:** two full matches at the same time, for hours. |
| Steam client inside the container | Tested on Ubuntu Server 24.04: it installs, signs in, keeps the sign-in in the volume and downloads the game. Steam itself draws without the video card. |
| The game inside the container | Tested on the same machine against a local game server in ZoneMod: the program opened the game, the account joined and stayed in the spectators, the camera followed a player, and the video reached a local RTMP server in 1280x720 with sound, one minute late. When the match ended, the broadcast went on until the queue was empty and the game was closed. |
| NVENC inside the container | Tested on Ubuntu Server 24.04 with a GTX 1060 and the driver 580. |
| Drawing by the video card inside the container (VirtualGL) | Tested with the game, on the same machine. |
| Google Cloud project, consent screen, OAuth client and refresh token of the channel | Done for real on 2026-12-24, as step 3 of [Installing](#installing) describes. The refresh token was checked by reading the channel through the API. |
| YouTube API against the real service | Seen in production on 2026-12-25, with real matches and real public broadcasts: creating the broadcast, binding it to the stream key, going on the air, changing the title and ending it worked. On 2026-12-24, with live streaming still blocked on the channel, YouTube had refused to create the broadcast (`403 livePermissionBlocked`) and the program tried again once a minute until the match ended. Since then the program also removes a broadcast that could not be bound to its stream key or that never went on the air, and goes on in a new broadcast when YouTube ends one in the middle of a match, up to the broadcasts per match the site says (three when it says nothing): after the last one, the rest of the match is not broadcast. **Seen** against YouTube on 2027-01-01, in a test broadcast, except the broadcast removed because it could not be bound to its stream key, which has unit tests only. |

## Credits

This project uses the work of other people. None of it is mine: each item belongs to its author, and is named here so that nobody takes it for part of this project.

| What | Authors | Where it comes from | Is it in this repository? |
| --- | --- | --- | --- |
| Pictures of the survivors, of the infected and of the weapons in the HUD | Valve, from Left 4 Dead 2 | The game | Yes, in `src/L4D2MatchStream/Hud/Assets` |
| Roboto Condensed, the font of the HUD | The Roboto Project Authors | [github.com/googlefonts/roboto-classic](https://github.com/googlefonts/roboto-classic), SIL Open Font License 1.1 | Yes, in `src/L4D2MatchStream/Hud/Assets/fonts`, with its license |
| Noto, the font of the names Roboto Condensed has no letters for | Google and Adobe | The packages `fonts-noto-core` and `fonts-noto-cjk` of Ubuntu, SIL Open Font License 1.1 | No. It is in the container image |
| Left 4 Dead 2 HD REMASTERED 2.0, the textures and models of the maps in higher definition | Published on the Steam Workshop by ClipoDEL | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=312294075) | No. The program downloads it onto the machine that broadcasts |
| Informal Skyboxes v2 [Quality4Dead] w/o Color Correction, the skies of the maps | Published on the Steam Workshop by Szalik | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=1992392095) | No. The program downloads it onto the machine that broadcasts |
| Bill The Insane Rat, the survivor Bill as a rat | Published on the Steam Workshop by Dastan | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2988139377) | No. The program downloads it onto the machine that broadcasts |
| Ellis The Insane Rat, the survivor Ellis as a rat | Published on the Steam Workshop by Dastan | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3000749287) | No. The program downloads it onto the machine that broadcasts |
| HD Smoother Loading Icon, the loading icon of the game in higher definition | Published on the Steam Workshop by ozni; textures by Royami-kun | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2888955831) | No. The program downloads it onto the machine that broadcasts |
| HD RNG Stuffed Animals, other stuffed animals in Dark Carnival | Published on the Steam Workshop by Eileen; models by StarMarine614 (Roblox), brought to Garry's Mod by Pinkolol16 | [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=793890031) | No. The program downloads it onto the machine that broadcasts |
| `caster_system.inc` | CanadaRox, Forgetest | [MoYu_Server_Stupid_Plugins](https://github.com/Target5150/MoYu_Server_Stupid_Plugins), distributed with [L4D2-Competitive-Rework](https://github.com/SirPlease/L4D2-Competitive-Rework), GPL-3.0 | Yes, in `plugins/left4dead2/addons/sourcemod/scripting/include`, copied as it is, only so that the camera plugin compiles |
| `readyup.inc` | CanadaRox, Target | The same | Yes, in the same folder, copied as it is, for the same reason |

A file of another author that is in this repository is only kept here under version control: it stays the property of its author. If you are the author of one of these and want it removed, or credited in another way, open an [issue](https://github.com/altair-sossai/l4d2-match-stream/issues) and it is done. The same goes for any addon added later: it is listed here with its authors and its Workshop address before it is used.

## License

The program is under the [MIT license](LICENSE). The plugins are under the [GPL-3.0](plugins/LICENSE), as SourceMod requires.
