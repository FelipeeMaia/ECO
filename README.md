# ECO

Roguelite de ação com visão de cima. A estação grava como você luta e cria um Eco com os seus hábitos.

**Unity 6000.6.9f1, URP.** Abra `Assets/_Eco/Eco.unity` e aperte Play.

| Ação | Teclado e mouse | Gamepad |
|---|---|---|
| Mover | WASD | Analógico esquerdo |
| Mirar e atirar | Mouse, botão esquerdo | Analógico direito, RT |
| Esquivar | Espaço ou botão direito | LT ou A |
| Pausar | Esc | Select |
| Ver o que a estação aprendeu | Tab | |

## Como o Eco funciona

O jogo registra oito hábitos: lado e momento da esquiva, recuo ao levar dano, uso de cobertura, sentido do giro, distância de luta (longe ou perto) e insistência no gatilho. O Eco usa até três dos mais fortes, cada um com um ataque próprio.

- **Quebrar um hábito:** resistir duas vezes ao mesmo ataque atordoa o Eco, que passa a sofrer o dobro de dano.
- **Previsão:** ele acompanha a sequência das esquivas, então apenas trocar de lado não basta.
- **Reaprendizado:** com metade da vida, troca o que sabia pelo que viu naquela luta.

## Onde mexer

- `Assets/_Eco/EcoConfig.asset`: todos os números de design.
- `PlayerProfile.cs`: o que é aprendido sobre o jogador.
- `EchoBrain.cs`: como o Eco imita e antecipa.
- `Habit.cs` e `DodgePredictor.cs`: quais hábitos existem e como a esquiva é prevista.
- `Station.cs`: geração das salas.
- Menu **ECO > Reconstruir cena**: refaz cena, materiais e luz (sobrescreve ajustes manuais neles).

**Estado:** protótipo em desenvolvimento, com arte e áudio provisórios gerados por código.
