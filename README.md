# Cake Bash: Local Co-op 10 + 6 New Modes

Unofficial fan mod for **Cake Bash** (PC, Steam). It turns the 4-player couch game into a **local party for up to 10 players**, with **team battles**, 6 new modes and 3 new cakes.

![Ten cakes ready to bash, including the new Brigadeiro, Flan and Swiss Roll](images/ten-players.jpg)

*[Português abaixo](#português)*

> **You need an original Steam copy of Cake Bash.** This is not the game: it is a Windows installer (`.exe`) that adds the mod to the Steam game already on your PC.
>
> Free, and it must stay free. Not affiliated with or endorsed by High Tea Frog or Coatsink.

## Install

1. Install Cake Bash from Steam and close the game.
2. Download `CakeBash10-Installer.exe` from **Releases** and run it.
3. Check the game folder and click **Install**.

The installer patches the game files **already on your PC** and keeps a backup. It does not contain the game's code. To go back, run it again and click **Uninstall**.

Windows may show a blue "unknown publisher" warning because the file is not signed: *More info > Run anyway*. The source code is in this repository.

## What's in it

### 10-player local support

1. **Up to 10 players on the same PC**, with controllers or keyboard. Bots can fill any slot.
2. Character select, plates, colours, scoreboards, tournament and final all work with 10.
3. With 6 or more players, cakes and items shrink together so stages feel roomier. Up to 5 players keep the original size.
4. The original games are adjusted for bigger groups: two sprinkle drops, more fruit, two caterpillars and more ice cream scoops.

### Team battles

![Strawberry vs Blueberry, 5 vs 5](images/team-battle.jpg)

- Two teams, **Strawberry vs Blueberry**, up to 5 vs 5. The draw puts people first, so bots fill both sides evenly.
- **No friendly fire:** teammates can't hurt each other, and the team scores together. Scoring is balanced when teams have different sizes.
- Every cake gets a ring in its team colour, and the whole winning team celebrates on the plate.
- Works in the pink modes, original and new. Each tournament draws at least one team round, and in single matches you can switch teams on in the recipe screen.

### 6 new modes

| | |
|:---:|:---:|
| **Paint It All** | **Hot Potato** |
| ![Paint It All](images/paint-it-all.jpg) | ![Hot Potato](images/hot-potato.jpg) |
| **Wasp Queen** | **Pigeon Boss** |
| ![Wasp Queen](images/wasp-queen.jpg) | ![Pigeon Boss](images/pigeon-boss.jpg) |
| **Chef Chase** | **Kitchen Beat** |
| ![Chef Chase](images/chef-chase.jpg) | ![Kitchen Beat](images/kitchen-beat.jpg) |

5. **Paint It All** (pink, any map). Hold attack to fill your piping bag, then release to shoot icing over the floor. Hit the others to stun them. Whoever covers the most floor wins.
6. **Hot Potato** (pink, any map). Hot coals covered in gum stick to anyone who gets close. Throw yours at somebody else, because the time adds up: ten seconds and you're toast. Last cake standing wins.
7. **Wasp Queen** (pink, any map). Bash the wasps crossing the stage as the swarm keeps growing. The queen takes three hits and is worth far more. It replaces the original purple wasp game, which you can bring back in the options.
8. **Pigeon Boss** (purple, co-op). Everyone against one giant pigeon. Throw food to make him dizzy, hit him together, and split into two groups to fire the slingshots when he takes off.
9. **Chef Chase** (purple). A hungry chef pulls the tablecloth towards his mouth, faster and faster. Run, dodge the food and watch out for the fork. Last cake standing wins.
10. **Kitchen Beat** (purple). Food drops one step per beat. Press attack at the right moment to chop it into the pot. Good timing scores more, and it has its own song.

### New cakes and extras

11. **3 new cakes with 7 skins each**, 21 in total. They sit still on the plate and come to life when picked, like the originals.
    - **Brigadeiro:** Brigadeiro, Sprinkles, Coconut Kiss, Pink Brigadeiro, Royal Brigadeiro, Ladybug, Batgadeiro
    - **Flan:** Flan, Chocolate, Coconut & Açaí, Strawberry, Sundae Flan, Meow Flan, Frankenflan
    - **Swiss Roll:** Swiss Roll, Chocolate, Matcha, Red Velvet, Yule Roll, Snail Roll, Pumpkin Roll
12. **Tournament:** an extra boss round before the final, a bigger shop, and a final that introduces every player.
13. **Every language of the game:** English, French, Italian, German, Spanish, Brazilian Portuguese, Japanese, Korean, Russian, Simplified and Traditional Chinese. The mod follows the language set in the game. The translations were made with the help of AI and not reviewed by native speakers, so corrections are very welcome: [open an issue](../../issues/new) or see [the texts](source/languages/translations.txt).

## Options

Edit `CakeBash10.txt` in the game folder (players, teams, sizes, music sync, language).

## Good to know

- Made for local play. Online play is not supported with the mod.
- A Steam update or *Verify integrity* removes it. Run the installer again.
- When it opens, the installer checks this page for a newer version and updates itself. It sends nothing about your PC.
- If something breaks, open an issue and attach `CakeBash10_registro.txt` from the game folder.

## Contributing

The code is open and changes are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Credits and rights

Cake Bash, its characters and art belong to High Tea Frog. Some of the mod's models, textures and icons are built from the game's own assets. If the rights holders want anything changed or removed, open an issue and it will be done. The installer uses [Mono.Cecil](https://github.com/jbevain/cecil) (MIT).

---

# Português

Mod de fã, não oficial, para o **Cake Bash** (PC, Steam): **até 10 jogadores no mesmo PC**, **batalha em equipes**, 6 modos novos e 3 doces novos. É gratuito e deve continuar assim.

> **É preciso ter uma cópia original do Cake Bash na Steam.** Isto não é o jogo: é um executável do Windows (`.exe`) que instala o mod no jogo da Steam que já está no seu PC.

## Instalar

1. Instale o Cake Bash pela Steam e feche o jogo.
2. Baixe `CakeBash10-Installer.exe` em **Releases** e abra.
3. Confira a pasta do jogo e clique em **Instalar**.

Para tirar, abra de novo e clique em **Remover o mod**. Se o Windows avisar que o editor é desconhecido: *Mais informações > Executar assim mesmo*.

## O que muda

### Suporte para 10 jogadores local

1. **Até 10 jogadores no mesmo PC**, com controles ou teclado. Bots completam as vagas.
2. Escolha de doces, pratos, cores, placares, torneio e final funcionam com 10.
3. Com 6 ou mais, doces e objetos encolhem juntos e a fase fica mais folgada. Até 5, o tamanho é o original.
4. Modos originais ajustados para muita gente.

### Batalha em equipes

- Dois times, **Morango contra Mirtilo**, até 5 contra 5. O sorteio divide as pessoas primeiro e os bots completam os dois lados.
- **Sem fogo amigo:** colegas não se machucam e o time pontua junto. Com times de tamanhos diferentes, a conta é equilibrada.
- Cada doce ganha um anel na cor do time, e o time vencedor inteiro comemora no prato.
- Vale nos modos rosa, originais e novos. Todo torneio sorteia pelo menos uma rodada em equipes, e nas partidas avulsas dá para ligar as equipes na tela de receita.

### 6 modos novos

5. **Pinta Tudo** (rosa). Segure o ataque para encher o saco de confeiteiro e solte para disparar glacê. Vence quem pintar mais chão.
6. **Batata Quente** (rosa). Carvões com chiclete grudam em quem passa perto. Jogue o seu nos outros: somou dez segundos, tostou.
7. **Rainha das Vespas** (rosa). O enxame só cresce. A rainha aguenta três golpes e vale muito mais.
8. **Pombo Chefão** (roxo, todos juntos). Joguem comida até ele ficar tonto, batam juntos e dividam-se nos dois estilingues.
9. **Fuga do Comilão** (roxo). O chefe puxa a toalha até a boca, cada vez mais rápido. Desvie das comidas e do garfo.
10. **Cozinha no Ritmo** (roxo). As comidas descem na batida da música. Corte na hora certa para pontuar mais.

### Doces e extras

11. **Três doces novos com 7 visuais cada**, 21 no total:
    - **Brigadeiro:** Brigadeiro, Granulado, Beijinho, Bicho-de-pé, Brigadeiro Real, Joaninha, Morcegueiro
    - **Pudim:** Pudim, Chocolate, Coco e Açaí, Morango, Pudim de Domingo, Pudim Miau, Frankpudim
    - **Rocambole:** Rocambole, Chocolate, Matcha, Red Velvet, Rocanatal, Caracambole, Rocabóbora
12. Torneio com fase extra do chefão, loja maior e final que apresenta todos.
13. **Todos os 11 idiomas do jogo:** português, inglês, francês, italiano, alemão, espanhol, japonês, coreano, russo e os dois chineses. O mod segue o idioma do jogo. As traduções foram feitas com ajuda de IA, sem revisão de falantes nativos.

As opções ficam em `CakeBash10.txt`, na pasta do jogo.

## Quer ajudar?

O código é aberto. Veja como em [CONTRIBUTING.md](CONTRIBUTING.md). Pode escrever em português.
