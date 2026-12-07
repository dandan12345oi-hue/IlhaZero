# Ilha Zero • Unity 0.2 — Operação Realista

Projeto-fonte privado, evolução da migração 0.1. O APK original não foi alterado.
A entrega inclui código cliente Unity, mapa e modelos documentados e servidor LAN Node.js.
**Não inclui APK compilado.** Nenhum código ou asset do Free Fire antigo foi integrado.

## Executar o cliente
1. Instale Unity Hub e Unity 6 (6000.0.32f1 ou revisão compatível 6000.0), com
   Android Build Support, Android SDK/NDK Tools e OpenJDK.
2. Extraia o ZIP e abra a pasta que contém `Assets`, `Packages` e `ProjectSettings`.
   Aguarde a importação de glTFast 6.9.1.
3. Confira Project Settings > Player > Active Input Handling: Input Manager (Old) ou Both.
   Confira se `Assets/Resources/Models/operador.glb` foi importado como prefab com clipes
   Generic/Animator. Se não, configure o importador; cápsulas são fallback.
4. Menu **Ilha Zero > 1 - Preparar cena** e pressione Play.
5. Menu **Ilha Zero > 2 - Compilar APK Android**. Saída esperada:
   `Builds/IlhaZero-0.2-arm64.apk`, identificador `com.ilhazero.prototype`, versão 0.2.0.
   O editor não está neste ambiente; o passo precisa ser executado em computador com Unity.
   Não foi possível verificar o build C#/Android nem a importação dos GLB.

## Modos e controles
- Lobby: apelido, quatro variações de uniforme, FPS 30/60/90/120, quantidade de bots 4–24,
  opção de paraquedas, treinamento, offline e endereço/porta LAN.
- PC: WASD, mouse direito olha/mira, esquerdo atira; Shift corre, Espaço pula, C agacha,
  R recarrega, H cura, G granada, Q troca arma, E veículo, Tab mochila, Esc menu.
- Android: joystick à esquerda, arraste à direita; botões de ação, mochila e menu.
- Treinamento: seis alvos, retorno dos alvos eliminados e sem encerramento pela zona.
- Offline: bots simples com linha de visão, zona, loot, combate, paraquedas e quatro veículos.
- Online: servidor independente 2–24 jogadores humanos; regras próprias, sem bots online.
- Inventário: quatro armas, carregadores separados, munição, cura, granada, colete,
  coleta de loot com limites; largar munição no offline. Não é inventário por grade de peso.
- Mapa autoral de 150 × 150 m, 131 blocos, quatro áreas (Porto, Hangar, Vila e Posto),
  estradas, vegetação simplificada, coberturas e minimapa. É um mapa protótipo, não Bermuda.
- Clima cíclico com chuva, neblina e dia/noite; efeitos sonoros sintetizados e recuo de câmera.
- Skins: quatro tonalidades do mesmo operador e identificação visual; não são quatro rigs novos.
- Armas: quatro modelos visuais recuperados do APK Ilha Zero e adaptados, com encaixe aproximado.
  Animações e alinhamento precisam de revisão visual no Unity.
- Veículos: direção arcade, sem física de rodas realista. Paraquedas: descida e controle simples.

## Servidor LAN
`cd Server` e `npm test` / `npm start` (Node.js 18+). Nenhum pacote npm externo.
No lobby do cliente, informe o IP do servidor e porta 7777. Se estiver no mesmo aparelho,
use 127.0.0.1. Em aparelhos diferentes, use IP local do servidor na mesma Wi-Fi.
Depois que dois jogadores entram, há cinco segundos para outras entradas; no máximo 24.
Para reiniciar a sala, todos devem desconectar.
Servidor controla dano, munição, loot, zona, posições, veículos, salto, paraquedas e resultado.
A simulação online usa colisões 2D aproximadas; não replica toda física do Unity. Sincronização
por snapshots TCP a 20 Hz, sem interpolação preditiva, sem TLS, autenticação ou matchmaking global.
Não abrir a porta para a Internet. Leia `Server/README.md`.

## Verificações realizadas
- Node.js: 9 testes automatizados aprovados, incluindo conexão real de dois clientes TCP.
- Testes abrangem lobby, movimento, colisão, munição, recarga, dano, colete, veículos,
  paraquedas, desconexão, loot, zona, granadas, limites e entradas inválidas.
- Relatório em `Reference/TESTES-SERVIDOR.txt`.
- Não foi possível compilar C#, executar o cliente Unity, medir FPS, testar o APK no S24 Ultra
  ou jogar online usando clientes Unity reais. Não confundir testes de servidor com esses testes.
- REA não executada: o APK antigo permanece truncado, sem biblioteca nativa necessária.
  A análise anterior foi preservada em `Reference/`. Nenhum servidor Garena é usado.
- Créditos preservados em `Reference/Original/models/CREDITOS.txt` e `weapons.json`.
  Os modelos integrados têm licenças declaradas nos arquivos recuperados do projeto anterior;
  não houve confirmação jurídica externa. Use o ZIP em desenvolvimento privado e confirme
  as licenças antes da publicação ou redistribuição de assets.
- O mapa definitivo de produção, refinamento visual, testes de desempenho e build final
  continuam necessários. Multiplayer atual é protótipo LAN, não serviço público.
