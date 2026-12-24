# Privacy policy

🌐 **English** | [Português](PRIVACY.pt.md) | [Español](PRIVACY.es.md)

L4D2 Match Stream is a program that each community runs on its own machine, to broadcast the matches of its Left 4 Dead 2 servers to its own YouTube channel. It has no service of its own: the authors of the program receive no data from who uses it.

## What the program accesses

With the access the owner of a YouTube channel gives it (the scope `https://www.googleapis.com/auth/youtube` of the YouTube Data API v3), the program:

- creates a live broadcast on the channel when a match starts, and closes it when the match ends;
- writes the title and the description of that broadcast;
- finds the stream key of the channel named after the game server, or creates it.

It reads no video, comment, subscriber or other data of the channel or of the Google account.

## What the program keeps

The client ID, the client secret and the refresh token of the channel stay on the site of the community ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)), which the community itself runs: an administrator types them there, and the client secret and the refresh token are saved encrypted. The site sends them only to Google, to ask for an access that lasts about one hour, and gives the program only that access. The program keeps none of them, has no database and keeps no data of the viewers.

## What the program publishes

The video and the sound of the match, as a spectator of the game server sees and hears them, and, in the title and the description of the broadcast, the name of the campaign, the score and the names of the players, as they are public on the site of the community ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)).

## How to take the access away

Remove the app in [Third-party apps and services](https://myaccount.google.com/connections) of the Google account, with the channel chosen, and remove the three values in the administration of the site of the community (Settings, Broadcasts tab).

## YouTube

The program uses the YouTube API Services. Who uses it accepts the [YouTube Terms of Service](https://www.youtube.com/t/terms), and the data YouTube handles follows the [Google Privacy Policy](https://policies.google.com/privacy).

## Contact

Open an issue in the [repository](https://github.com/altair-sossai/l4d2-match-stream/issues).
