# Servidor Ilha Zero — LAN
Requer Node.js 18+ (sem dependências npm). Execute `npm test` e `npm start` nesta pasta.
No Termux: `pkg install nodejs`, entre nesta pasta, `npm start`.
Por padrão usa TCP 7777 em todas as interfaces. Para teste no mesmo aparelho: `127.0.0.1`.
Em outro aparelho na mesma rede Wi-Fi, informe o IP local do aparelho que hospeda.
O Android pode pedir permissão de rede; mantenha o Termux ativo. Não exponha à Internet:
protocolo TCP sem TLS, sem contas/autenticação, sem proteção contra ataques distribuídos.
2–24 jogadores por sala, cinco segundos de espera após o segundo entrar. Não aceita entradas
com partida em andamento. Para outra partida, todos devem sair, e a sala é reiniciada.
O servidor controla movimentação, colisões 2D, munição, dano, loot, veículos, paraquedas,
granadas, zona e resultado. Não confie no cliente para valores de dano. Não existe matchmaking
global, ranking persistente, login, reconexão, criptografia ou anti-cheat completo.
