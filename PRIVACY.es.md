# Política de privacidad

🌐 [English](PRIVACY.md) | [Português](PRIVACY.pt.md) | **Español**

L4D2 Match Stream es un programa que cada comunidad ejecuta en su propia máquina, para transmitir las partidas de sus servidores de Left 4 Dead 2 a su propio canal de YouTube. No tiene un servicio propio: los autores del programa no reciben ningún dato de quien lo usa.

## Qué accede el programa

Con el acceso que le da el dueño de un canal de YouTube (el permiso `https://www.googleapis.com/auth/youtube` de la YouTube Data API v3), el programa:

- crea una transmisión en vivo en el canal cuando empieza una partida, y la cierra cuando la partida termina;
- escribe el título y la descripción de esa transmisión;
- encuentra la clave de stream del canal con el nombre del servidor de juego, o la crea.

No lee ningún video, comentario, suscriptor ni otro dato del canal o de la cuenta de Google.

## Qué guarda el programa

El client ID, el client secret y el refresh token del canal quedan en el sitio de la comunidad ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)), que la propia comunidad ejecuta: un administrador los escribe allí, y el client secret y el refresh token se guardan cifrados. El sitio los envía solo a Google, para pedir un acceso que dura cerca de una hora, y le entrega al programa solo ese acceso. El programa no guarda ninguno de ellos, no tiene base de datos y no guarda datos de los espectadores.

## Qué publica el programa

El video y el sonido de la partida, como los ve y oye un espectador del servidor de juego, y, en el título y la descripción de la transmisión, el nombre de la campaña, el marcador y los nombres de los jugadores, como son públicos en el sitio de la comunidad ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)).

## Cómo quitar el acceso

Elimina la app en [Apps y servicios de terceros](https://myaccount.google.com/connections) de la cuenta de Google, con el canal elegido, y quita los tres valores en la administración del sitio de la comunidad (Configuración, pestaña Transmisiones).

## YouTube

El programa usa los Servicios de API de YouTube. Quien lo usa acepta las [Condiciones del Servicio de YouTube](https://www.youtube.com/t/terms), y los datos que YouTube trata siguen la [Política de Privacidad de Google](https://policies.google.com/privacy).

## Contacto

Abre una issue en el [repositorio](https://github.com/altair-sossai/l4d2-match-stream/issues).
