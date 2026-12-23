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

## Onde mexer

- `Assets/_Eco/EcoConfig.asset`: todos os números de design.
- `PlayerProfile.cs`: o que é aprendido sobre o jogador.
- `EchoBrain.cs`: como o Eco imita e antecipa.
- `Station.cs`: geração das salas.
- Menu **ECO > Reconstruir cena**: refaz cena, materiais e luz (sobrescreve ajustes manuais neles).