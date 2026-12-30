FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY src/L4D2MatchStream/L4D2MatchStream.csproj src/L4D2MatchStream/
RUN dotnet restore src/L4D2MatchStream/L4D2MatchStream.csproj --runtime linux-x64
COPY src/ src/
RUN dotnet publish src/L4D2MatchStream --configuration Release --no-restore --runtime linux-x64 --no-self-contained --output /app -p:UseAppHost=false

FROM ubuntu:24.04
ARG VIRTUALGL_VERSION=3.1.5
ARG VIRTUALGL_SHA256=df3f7788ce41b182a47c0d298e5cd6d2d63579522cb41825970b7726e825485e
ARG VIRTUALGL32_SHA256=7dc63ecb47d7ab9cb486bb21a9a968dee853380da760cc7f36f616d09ec62b9e
ENV DEBIAN_FRONTEND=noninteractive
RUN dpkg --add-architecture i386 \
    && apt-get update \
    && echo steam steam/question select "I AGREE" | debconf-set-selections \
    && echo steam steam/license note "" | debconf-set-selections \
    && apt-get install --yes --no-install-recommends \
        ca-certificates curl dbus-x11 ffmpeg fonts-dejavu-core fonts-noto-cjk fonts-noto-core libfontconfig1 libicu74 locales mesa-utils novnc pulseaudio \
        steam-installer tini tzdata websockify x11-xserver-utils x11vnc xvfb xz-utils zenity \
        libegl1 libegl1:i386 libgl1 libgl1:i386 libgl1-mesa-dri libgl1-mesa-dri:i386 libglx-mesa0 libglx-mesa0:i386 \
        libglu1-mesa libglu1-mesa:i386 libxtst6 libxtst6:i386 libxv1 libxv1:i386 \
    && curl --fail --silent --show-error --location --output /tmp/virtualgl.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl_${VIRTUALGL_VERSION}_amd64.deb" \
    && curl --fail --silent --show-error --location --output /tmp/virtualgl32.deb \
        "https://github.com/VirtualGL/virtualgl/releases/download/${VIRTUALGL_VERSION}/virtualgl32_${VIRTUALGL_VERSION}_amd64.deb" \
    && echo "${VIRTUALGL_SHA256}  /tmp/virtualgl.deb" | sha256sum --check \
    && echo "${VIRTUALGL32_SHA256}  /tmp/virtualgl32.deb" | sha256sum --check \
    && apt-get install --yes --no-install-recommends /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --force /tmp/virtualgl.deb /tmp/virtualgl32.deb \
    && rm --recursive --force /var/lib/apt/lists/* \
    && locale-gen en_US.UTF-8 \
    && usermod --login stream --home /home/stream --move-home ubuntu \
    && groupmod --new-name stream ubuntu \
    && mkdir --parents /tmp/.X11-unix /var/lib/match-stream/buffer \
    && chmod 1777 /tmp/.X11-unix \
    && chown --recursive stream:stream /var/lib/match-stream
COPY --from=mcr.microsoft.com/dotnet/runtime:11.0 /usr/share/dotnet /usr/share/dotnet
RUN ln --symbolic /usr/share/dotnet/dotnet /usr/bin/dotnet
WORKDIR /app
COPY --from=build /app .
COPY deploy/docker/appsettings.json /etc/match-stream/appsettings.json
COPY --chmod=755 deploy/docker/entrypoint.sh /usr/local/bin/stream-entrypoint
COPY --chmod=755 deploy/docker/game.sh /usr/local/bin/stream-game
ENV DISPLAY=:0 \
    LANG=en_US.UTF-8 \
    PATH=/usr/games:$PATH \
    SCREEN_WIDTH=1920 \
    SCREEN_HEIGHT=1080 \
    GAME_VIDEO_SETTINGS="mat_antialias=4 mat_forceaniso=16" \
    STREAM_GPU=1 \
    STREAM_STEAM=1 \
    VGL_DISPLAY=egl \
    NVIDIA_VISIBLE_DEVICES=all \
    NVIDIA_DRIVER_CAPABILITIES=all
USER stream
VOLUME ["/home/stream"]
EXPOSE 6080
ENTRYPOINT ["tini", "--", "stream-entrypoint"]
