# Direção de arte

- Pixel art em grade de 2 px, gerada por código (Core/Art/ArtBook.cs), a mesma da versão web.
- Paleta ocre, ferrugem e azul-noite (Core/Pal.cs).
- Luz é o que muda na Unity:
  - Luz global azulada e fraca (noite) e um luar alto à esquerda, com sombras longas das colunas.
  - Fogão de chão: apagado, só brasas; aceso, luz quente que tremula, raio de 11 unidades, sombras.
  - Lampião do andarilho: luz quente curta, com sombras, que revela o relevo dos blocos (normal maps).
  - Almas penadas: brilho ciano próprio, que fica avermelhado quando elas vão atacar.
  - Boitatá: luz forte na cabeça, com sombras que se mexem pela arena; mais clara na fase 2.
- Névoa em três camadas com parallax e deslocamento próprio; capim balançando.
- Pós-processamento: Bloom (fogo e brasas brilham) e Vignette.
