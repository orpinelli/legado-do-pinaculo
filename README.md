# Legado do Pináculo

Mod para **Slay the Spire 2** que transforma o jogo de cartas em um RPG com progressão permanente. Tudo acontece em uma vila, que é a tela inicial do jogo.

Versão atual: **0.22.0**. Testado no jogo 0.111.1 (mínimo: 0.107.1).

## O que o mod faz

- **Cofre de ouro:** parte do ouro de cada partida fica guardada para compras permanentes.
- **Loja, coleção e decks:** compre cartas já descobertas e monte até 3 decks por personagem.
- **Campo de Treino:** níveis e árvores de habilidades para cada herói.
- **Expedições:** contrate aventureiros com nível e características sorteados, treine-os e acompanhe as viagens ao vivo.
- **Vila:** Ferreiro, Cozinha, Horta, Casa de Alquimia, Mercador, Visitante e decoração, com dia, noite e clima.
- **Durante as partidas:** missões, rivais, elite marcado, ladrão de ouro e aprimoramento de cartas até +3.

## Instalar

1. Compile o mod (veja abaixo).
2. Copie `SpireLegacy.dll` e `SpireLegacy.json` para `Slay the Spire 2/mods/SpireLegacy/`.
3. Abra o jogo.

O progresso fica em `SpireLegacy/legacy.json`, na pasta de dados do jogo, separado do salvamento original.

## Compilar

Requer o .NET SDK e uma cópia do jogo. As DLLs do jogo são usadas só como referência e não fazem parte deste repositório.

```bash
GAME="/caminho/para/Slay the Spire 2" ./build.sh
```

## Organização

| Local | Conteúdo |
| --- | --- |
| `Core.cs` | Entrada do mod, regras, dados salvos |
| `Pages.cs`, `Places.cs`, `Ui.cs` | Janelas e componentes da interface |
| `Camp.cs`, `Ambience.cs`, `Vila.cs` | Cena da vila, clima, sons e heróis |
| `Party.cs`, `Training.cs`, `Voyage.cs` | Aventureiros, treino e viagens |
| `Skills.cs`, `Classes.cs`, `Bonus.cs` | Árvores de habilidades e seus efeitos |
| `Run.cs`, `Reward.cs`, `Rivals.cs`, `Hunt.cs` | O que muda durante e ao fim da partida |
| `Farm.cs`, `Forge.cs`, `Works.cs` | Horta, alquimia, ferreiro e níveis dos lugares |
| `art/` | Imagens e sons, com os scripts que os geram (`art/vila/` usa Blender) |

## Contribuições

O repositório é público para leitura. Sugestões podem ser enviadas por *pull request*, a
partir de um *fork*; só entram no projeto depois de aprovadas pelo dono do repositório.

## Licença

O código e as artes deste repositório estão sob a [licença MIT](LICENSE). Ela não se aplica
ao Slay the Spire 2 nem a qualquer conteúdo do jogo.

## Aviso

Projeto de fã, sem vínculo com a Mega Crit. Slay the Spire 2 pertence aos seus autores.
