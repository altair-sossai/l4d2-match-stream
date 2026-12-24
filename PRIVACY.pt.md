# Política de privacidade

🌐 [English](PRIVACY.md) | **Português** | [Español](PRIVACY.es.md)

O L4D2 Match Stream é um programa que cada comunidade roda na própria máquina, para transmitir as partidas dos seus servidores de Left 4 Dead 2 para o próprio canal do YouTube. Ele não tem um serviço próprio: os autores do programa não recebem nenhum dado de quem o usa.

## O que o programa acessa

Com o acesso que o dono de um canal do YouTube dá a ele (o escopo `https://www.googleapis.com/auth/youtube` da YouTube Data API v3), o programa:

- cria uma transmissão ao vivo no canal quando uma partida começa, e a encerra quando a partida termina;
- escreve o título e a descrição dessa transmissão;
- encontra a chave de stream do canal com o nome do servidor de jogo, ou a cria.

Ele não lê vídeo, comentário, inscrito nem outro dado do canal ou da conta Google.

## O que o programa guarda

O client ID, o client secret e o refresh token do canal ficam no site da comunidade ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)), que a própria comunidade roda: um administrador os digita lá, e o client secret e o refresh token são salvos criptografados. O site os envia só ao Google, para pedir um acesso que dura cerca de uma hora, e entrega ao programa só esse acesso. O programa não guarda nenhum deles, não tem banco de dados e não guarda dado dos espectadores.

## O que o programa publica

O vídeo e o som da partida, como um espectador do servidor de jogo os vê e ouve, e, no título e na descrição da transmissão, o nome da campanha, o placar e os nomes dos jogadores, como são públicos no site da comunidade ([L4D2 PlayStats Hub](https://github.com/altair-sossai/l4d2-playstats-hub)).

## Como tirar o acesso

Remova o app em [Apps e serviços de terceiros](https://myaccount.google.com/connections) da conta Google, com o canal escolhido, e remova os três valores na administração do site da comunidade (Configurações, aba Transmissões).

## YouTube

O programa usa os Serviços de API do YouTube. Quem o usa aceita os [Termos de Serviço do YouTube](https://www.youtube.com/t/terms), e os dados que o YouTube trata seguem a [Política de Privacidade do Google](https://policies.google.com/privacy).

## Contato

Abra uma issue no [repositório](https://github.com/altair-sossai/l4d2-match-stream/issues).
