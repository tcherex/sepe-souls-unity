# Brasa e Ruína (`sepe-souls`) — piloto na Unity

Versão Unity do protótipo da Tchê-Rex Games (a original, em Phaser, está em `tcherex/sepe-souls`).
Mesmo jogo, mesma arte e mesmo balanceamento, agora com **luz e sombra 2D do URP**: luar com sombras
longas das colunas, fogão de chão que ilumina as ruínas, lampião do andarilho, almas penadas que brilham
e um Boitatá que carrega a luz pela arena.

Feito para **Unity 6.3 LTS** com o template **Universal 2D** (URP + 2D Renderer), testado para rodar
num Mac Intel (i7, 16 GB, placa de 4 GB).

## Como abrir no Mac

1. Instale o Unity Hub (`brew install --cask unity-hub`) e, nele, a **Unity 6.3 LTS** (6000.3.x) com o
   módulo **Mac Build Support (Mono)**.
2. No Hub: **New project** → Unity 6.3 LTS → template **Universal 2D** → nome `sepe-souls-unity` → **Create project**.
   Espere a primeira importação terminar e **feche a Unity**.
3. Copie esta pasta por cima do projeto novo, juntando as pastas (o `Assets` daqui entra no `Assets` de lá):
   ```bash
   ditto ~/Downloads/sepe-souls-unity ~/caminho/do/projeto/sepe-souls-unity
   ```
4. Abra o projeto pelo Hub e espere compilar. Se aparecer um aviso perguntando se quer ativar o novo
   Input System, responda **Yes** (a Unity reinicia).
5. Menu **Tcherex → Montar cena Ruínas de Santa Cinza**. Ele gera a arte, monta a cena
   `Assets/_Game/Scenes/Ruinas.unity` e a abre.
6. Na aba **Game**, escolha a proporção **16:9** e aperte **Play**.

Testes: **Window → General → Test Runner → EditMode → Run All** (15 testes das regras e da arte).
Build: **Tcherex → Gerar build para macOS** (sai em `Builds/macOS/BrasaERuina.app`).

## Controles

| Teclado | Controle | Ação |
|---|---|---|
| ← → / A D | analógico ou direcional | mover |
| ↑ / W | A | pular (segure para ir mais alto) |
| Z / Espaço | X | ataque (combo de 3) · acender/descansar no fogão |
| X / Shift | B | esquiva com invencibilidade |
| C | Y | frasco de cura (3 cargas) |
| Esc | Start | pausa (T liga "Reduzir tremor/flash") |
| R | Select | reiniciar |

No editor: F1 vence, F2 morre, F3 leva até a porta do chefe, F4 mostra o fps.

## Como foi feito

- **Sem editar cena à mão.** A cena inteira é montada por `Assets/_Game/Editor/SceneBuilder.cs`.
  Rodar o menu de novo refaz tudo, então dá para os agentes mudarem a cena só por código.
- **Arte gerada por código.** `Core/Art/ArtBook.cs` é o porte do gerador de pixel art da versão web.
  Cada sprite sai com um normal map feito a partir da própria arte, para a luz 2D pegar o relevo.
- **Regras em C# puro.** Balanceamento, fôlego, vida, frascos, combo e renascimento ficam em
  `Assets/_Game/Scripts/Core` (sem dependência da Unity), com testes NUnit.
- **Som sintetizado** na hora, como na versão web. Nenhum arquivo de áudio.
- **HUD em IMGUI**, para não depender do TextMeshPro.

```
Assets/_Game/
  Scripts/Core/       Balance, Pal, Rules e Art (ArtBook, PixelCanvas, NormalMapper)
  Scripts/Gameplay/   PlayerController, GhostEnemy, BoitataBoss, FogaoCheckpoint, GameDirector, Hud, Sfx...
  Editor/             SceneBuilder, ArtImporter, ProjectSetup, BuildScript
  Art/Generated/      PNGs gerados pelo menu (não edite à mão)
Assets/Tests/EditMode/
docs/                 gdd.md, arte.md, piloto-unity.md (o que observar no teste)
```

## Diferenças em relação à versão web

- O Boitatá tem a investida rasteira e o cuspe de fogo; o mergulho/erupção fica para a próxima rodada.
- A esquiva não gira o sprite (igual à web); a câmera arredonda a posição para a grade de 2 px.
- Entrou suporte a controle (gamepad) pelo Input System.

## Se algo der errado

- **Aviso "Este projeto não está usando o URP"**: o projeto não foi criado com o template Universal 2D.
- **Erro de compilação no Console**: copie a mensagem e mande para mim; esta versão foi checada fora da Unity.
- **Lento no Mac**: veja as dicas em `docs/piloto-unity.md`.

## Créditos

- Código, arte (gerada por código) e sons (sintetizados): Alysson Borges ([Tchê-Rex Games](https://github.com/tcherex)).
- O Boitatá é uma lenda do folclore brasileiro, de domínio público.
- Nenhum asset externo foi usado.

## Licença

Igual à versão web: **código** sob [PolyForm Noncommercial 1.0.0](LICENSE.md); **arte, som, personagens e textos**
sob [CC BY-NC-ND 4.0](LICENSE-ASSETS.txt); **nome e logo Tchê-Rex**: todos os direitos reservados.
