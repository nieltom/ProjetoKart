# Projeto Kart 3D (Unity)

Jogo de corrida de kart em 3D desenvolvido em Unity (URP).

## Estrutura e Dimensoes do Circuito
- **Pecas da pista:** 30 pecas encadeadas (`PistaReta` e `PistaCurva`) formando um circuito fechado anti-horario.
- **Comprimento da volta:** ~684 unidades (683,3 unidades ao longo dos 60 waypoints).
- **Area total (bounds):** ~178 x 247 unidades (178,4 x 246,8).

## Mecanicas Implementadas
- **Controles:** `W/A/S/D` ou setas para dirigir, `Shift` / `Espaco` para drift com mini-turbo e `E` / `F` para usar itens.
- **IA com NavMesh:** `NavMeshSurface` assado sobre o piso da pista (`Assets/Scenes/SampleScene/NavMesh-Pista.asset`) e karts adversarios (`Kart2` e `Kart3`) usando `NavMeshAgent` para seguir o trajeto e perseguir o jogador quando proximo, mantendo reducao de velocidade nas curvas.
- **Normal Maps:** Mapas de normais configurados nos materiais do asfalto (`Pista_Asfalto`), muretas/barreiras (`Pista_Concreto`, `Pista_Vermelho`, `Pista_Branco`) e terreno (`Grama`), com tiling ajustado.
- **Power-Ups e Corrida:** Caixas de item na pista, 8 tipos de itens, contagem regressiva, voltas por checkpoints e placar final.
