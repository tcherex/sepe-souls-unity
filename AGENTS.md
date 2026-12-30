# AGENTS.md — sepe-souls na Unity (Tcherex)

## Contexto
- Piloto da Unity para o estúdio: o mesmo "Brasa e Ruína" da versão web (tcherex/sepe-souls, Phaser),
  refeito na Unity 6.3 LTS para testar luz e sombra 2D. Escopo: uma área, 3 almas penadas, fogão de chão
  (checkpoint) e o Boitatá.
- Ideia e mecânicas em docs/gdd.md; direção de arte em docs/arte.md; o que avaliar no teste em docs/piloto-unity.md.
- Código sob PolyForm Noncommercial 1.0.0; arte, som e textos sob CC BY-NC-ND 4.0 (iguais à versão web).

## Stack fixa
- Unity 6.3 LTS, C#, URP com 2D Renderer (template "Universal 2D"), Input System. Sem 3D.
- O Mac de desenvolvimento é Intel: não atualize para Unity 6.6+ ou 7 (Intel aparece como obsoleto lá).
- Não atualize a versão da Unity nem pacotes sem pedir.

## Onde fica cada coisa
- Assets/_Game/Scripts/Core: regras, balanceamento e arte procedural em C# puro (asmdef Tcherex.SepeSouls.Core,
  sem UnityEngine). Tudo que der para testar sem a Unity mora aqui.
- Assets/_Game/Scripts/Gameplay: MonoBehaviours (jogador, almas, Boitatá, fogão, diretor, HUD, som).
- Assets/_Game/Editor: ferramentas do menu Tcherex (montar cena, gerar arte, build).
- Assets/_Game/Art/Generated: PNGs gerados pelo menu Tcherex. Não edite à mão; mude o ArtBook.cs e gere de novo.
- Assets/Tests/EditMode: testes NUnit das regras e da arte.

## Cenas e prefabs
- Nunca edite arquivos .unity, .prefab, .asset ou .meta à mão.
- A cena Ruinas.unity é montada por código em Assets/_Game/Editor/SceneBuilder.cs (menu
  Tcherex > Montar cena Ruínas de Santa Cinza). Para mudar a cena, mude o SceneBuilder e peça para rodar o menu.
- Nunca apague nem renomeie arquivos .meta.

## Regras de código
- Balanceamento só em Core/Balance.cs, com a conversão da versão web explícita (U.Px, U.Ms, U.WebY).
- Cores só da paleta Core/Pal.cs.
- Rigidbody2D: use os helpers de Compat.cs (velocity mudou de nome na Unity 6).
- Não use FindObjectOfType nem APIs marcadas como obsoletas na Unity 6.

## Visual
- Light 2D (Global, Point), Shadow Caster 2D, normal maps como textura secundária _NormalMap (gerados pelo
  NormalMapper), Particle System com material Sprite-Unlit, Volume com Bloom e Vignette.
- Personagens e cenário próximo: material Sprite-Lit. Fundo, fogo, almas e Boitatá: Sprite-Unlit (brilham sozinhos).

## Assets
- Só arte, som e fontes próprios ou com licença CC0/CC-BY. Toda origem e licença vai no README, na seção Créditos.

## Verificação (rode antes de dizer que terminou)
1. Console sem erros de compilação.
2. Testes EditMode pela linha de comando:
   "$UNITY" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Builds/test-results.xml
3. Se mexeu na cena: "$UNITY" -batchmode -quit -projectPath . -executeMethod Tcherex.SepeSouls.EditorTools.SceneBuilder.BuildFromCommandLine
4. Diga o que precisa de ajuste visual no editor.

## Não faça
- Não crie repositórios, não publique builds, não instale nada fora do projeto.
- Não adicione serviços online, analytics ou contas.
