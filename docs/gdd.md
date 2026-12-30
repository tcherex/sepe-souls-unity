# Brasa e Ruína (sepe-souls) — GDD do piloto na Unity

Soulslike 2D em visão lateral. Um andarilho de poncho atravessa as ruínas de uma redução jesuítica
num pampa decadente, sob névoa, enfrenta almas penadas e, no fim da área, o Boitatá.

## Loop
Explorar → lutar com as almas penadas → acender o fogão de chão (checkpoint) → entrar na arena →
derrotar o Boitatá. Morrer volta ao último fogão aceso com tudo recuperado; as almas renascem.

## Jogador
- Andar, pular (segurar pula mais alto), esquiva com invencibilidade, combo de 3 golpes de facão.
- Vida 100, fôlego 100 (atacar gasta 14, esquivar 24), 3 frascos que curam 45.

## Inimigos
- Alma penada (3): patrulha, persegue, avisa com olhos vermelhos e investe. 36 de vida.
- Boitatá: serpente de fogo de 14 segmentos, 420 de vida, duas fases (a segunda abaixo de 50%).
  Ataques no piloto: investida rasteira (linha vermelha no chão avisa) e cuspe de fogo em arco.
  Depois de cada ataque fica baixo e lento: é a janela para bater. O mergulho/erupção da versão web
  fica para a próxima rodada.

## Área
Ruínas de Santa Cinza, 3840 px de largura (120 unidades), com plataformas de pedra, colunas e arcos.
O fogão de chão fica antes da porta da arena; a barreira de fogo fecha a arena quando o chefe acorda.
