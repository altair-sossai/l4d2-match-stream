# Steam profile of a broadcast account

As it is on the two broadcast accounts since 2026-12-26. Filled in at Steam, in **Edit Profile**, signed in with the broadcast account. The step by step is in the wiki, in Portuguese: [the Steam profile of a broadcast account](../wiki/04-operacao/02-primeira-configuracao.md#12-preencher-o-perfil-da-conta-na-steam).

## General

| Field | Value |
|---|---|
| Profile name | `l4d2.com.br/yt` (without `https://`) |
| Real name | `L4D2 Competitive` |
| Custom URL | Empty |
| Country | `Brazil`; **State/Province** stays at `(Do not display)` |
| Summary | The text below |

## Avatar

[`avatar.png`](avatar.png), with the crop Steam proposes, which takes the whole picture.

## Summary

The text of the account of server 1. On the account of server 2, only the line `Esta conta transmite o [b]servidor 1[/b].` changes, to `servidor 2`.

The two `connect` lines carry the address of each game server, as the page of the server on the site shows it. They are left out of this file: put them back where `<address of server 1>` and `<address of server 2>` are.

```text
[h1]Conta de transmissão do L4D2 Competitive[/h1]
Esta conta não é uma pessoa. É um programa que entra nas partidas como espectador e transmite o jogo ao vivo no YouTube, com um pequeno atraso para ninguém usar a transmissão a seu favor.

Esta conta transmite o [b]servidor 1[/b].

- Não joga, não fala e não escreve no chat.
- Não lê mensagens nem aceita pedidos de amizade.
- Entra quando a partida começa e sai quando ela termina.

[b]Assista ao vivo:[/b] https://www.youtube.com/@l4d2combr
[b]Servidor 1:[/b] connect <address of server 1>
[b]Servidor 2:[/b] connect <address of server 2>
[b]Dúvidas e problemas:[/b] https://steamcommunity.com/id/altairsossai

[h1]English[/h1]
This is the broadcast account of the L4D2 Competitive servers. It is not a person: a program joins the matches as a spectator and streams them live on YouTube, a little behind the game. It does not play, talk, chat, read messages or accept friend requests.

[b]Watch live:[/b] https://www.youtube.com/@l4d2combr
[b]Contact:[/b] https://steamcommunity.com/id/altairsossai
```

## When the account stops being limited

A new account is limited until it has spent US$ 5 in the Steam store, and Steam removes the address of the site from the summary of a limited account. That is why the text above does not have it. Once the account is no longer limited, add after the line `Assista ao vivo`:

```text
[b]Site, ranking e partidas:[/b] https://l4d2.com.br
```

and after the line `Watch live`:

```text
[b]Website:[/b] https://l4d2.com.br
```
