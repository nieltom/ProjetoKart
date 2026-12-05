# Prompt — Jogo de Kart (Unity 6, URP)

Crie um jogo de corrida de Kart completo e jogável neste projeto Unity.

**Execute na ordem das fases abaixo.** Cada fase tem um portão de validação: só avance para a próxima
depois de confirmar que o portão passou. Se algo falhar, conserte antes de seguir — não acumule
problemas para o final. Ao concluir cada fase, me diga em uma linha o que ficou pronto.

---

## Contexto do projeto (já verificado — respeite)
- Unity **6000.6.2f1**, render pipeline **URP 17.6**.
- **Input System novo em modo exclusivo** (`activeInputHandler: 1`). NÃO use `Input.GetAxis`/`Input.GetKey` —
  use `UnityEngine.InputSystem` (ex.: `Keyboard.current.wKey.isPressed`). Já existe
  `Assets/InputSystem_Actions.inputactions`.
- Cena única existente: `Assets/Scenes/SampleScene.unity`. Trabalhe nela (ou crie
  `Assets/Scenes/Corrida.unity` e deixe-a como cena ativa no Build Settings).
- Prefabs em `Assets/Prefabs/`: `PistaReta`, `PistaCurva`, `Kart1`, `kart2`, `kart3`
  (repare no k minúsculo de kart2/kart3).
- Esses prefabs são **variants de FBX** (`Assets/Models/`) e contêm **apenas malha** — sem Rigidbody e
  sem Collider. Você precisa adicionar a física.
- `PistaReta` vem com escala ~106 no transform interno.

---

## FASE 0 — Medir antes de montar
- Meça o **bounds real** (`Renderer.bounds` / `MeshFilter.sharedMesh.bounds` × escala) de `PistaReta` e
  `PistaCurva`. Não chute valores.
- Determine: comprimento útil da reta, largura da pista, raio e ângulo da curva, e onde ficam os
  **pontos de encaixe** (entrada e saída) de cada peça.

**Portão 0:** me informe as medidas encontradas e o passo de grid que você vai usar para encaixar as
peças. Só monte a pista depois disso.

---

## FASE 1 — Montar o circuito
- Monte um circuito **fechado** (o fim liga no começo) usando apenas `PistaReta` e `PistaCurva`.
- Layout: oval/retangular com 4 curvas de 90°, retas de comprimentos diferentes para ficar interessante.
- Encaixe pelas medidas da Fase 0, alinhando borda com borda.
- Organize tudo sob um GameObject pai `Pista`.

**Portão 1:** o loop fecha exatamente (a última peça encosta na primeira, sem buraco e sem sobreposição).
Verifique a posição final versus a inicial numericamente, não no olho.

---

## FASE 2 — Física da pista
- **MeshCollider** (ou box colliders) nas peças, para os karts andarem em cima.
- **Paredes invisíveis** (box colliders sem renderer) nas duas bordas da pista, para os karts não caírem.
- **Linha de largada/chegada** visível, com um trigger na faixa toda.
- **Waypoints**: empties ordenados ao longo de todo o circuito (um a cada curva e ao longo das retas),
  sob um pai `Waypoints`, nomeados/numerados em ordem de percurso.

**Portão 2:** solte um cubo com Rigidbody na pista em Play — ele deve pousar na superfície e não
atravessar. Os waypoints formam um caminho contínuo que percorre o circuito inteiro e volta ao início.

---

## FASE 3 — Kart do jogador + câmera
- `Kart1` = jogador. Adicione `Rigidbody` (massa ~150, drag/angular drag ajustados, **centro de massa
  baixo** para não capotar) e `BoxCollider`.
- `KartController` com teclado:
  - `W` = acelera | `S` = ré/freio | `A` = esquerda | `D` = direita
  - Direção só responde com o kart em movimento (steering proporcional à velocidade) e **inverte
    corretamente na ré**.
  - Velocidade máxima, aceleração e força de curva como `[SerializeField]` para eu ajustar.
- Física em `FixedUpdate`, leitura de input em `Update`.
- `CameraFollow`: terceira pessoa atrás do `Kart1`, suave (`SmoothDamp`/`Lerp`), olhando à frente do kart.

**Portão 3:** entre em Play e confirme que dá para dirigir o Kart1 pelo circuito inteiro com WASD, sem
capotar, sem atravessar parede e com a câmera acompanhando. **Este portão é obrigatório** — se dirigir
está ruim, ajuste os valores antes de seguir.

---

## FASE 4 — Karts de IA
- `kart2` e `kart3` com a mesma física do jogador (Rigidbody + BoxCollider).
- `KartAI`: segue a sequência de waypoints, virando suavemente em direção ao próximo e **reduzindo a
  velocidade nas curvas**.
- Velocidades máximas levemente diferentes entre os dois, para a corrida não ser previsível.
- Nada de `transform.position` teleportando — use a mesma física dos karts.

**Portão 4:** em Play, os dois karts de IA dão uma volta completa sozinhos sem travar em parede, sem
cortar caminho e sem ficar rodando em círculo.

---

## FASE 5 — Regras da corrida
- Posicione os 3 karts no **grid de largada**, atrás da linha, em posições escalonadas.
- `RaceManager`:
  - **Largada com contagem regressiva** 3 → 2 → 1 → GO!, com os karts travados até o "GO!".
  - **2 voltas**; quem completar primeiro vence.
  - Contagem de volta **à prova de trapaça**: só conta a volta se o kart passou por **todos** os
    waypoints na ordem antes de cruzar o trigger da chegada.
  - **Posição (1º/2º/3º) em tempo real**: ordene por voltas completadas → waypoint atual → distância
    até o próximo waypoint.
  - Tempo total de cada kart.

**Portão 5:** rode uma corrida inteira. As 2 voltas contam certo para os 3 karts, a corrida termina
quando o primeiro completa, e dar ré por cima da linha de chegada **não** conta volta.

---

## FASE 6 — UI
- Canvas uGUI (`com.unity.ugui` já está no projeto) em **Scale With Screen Size**.
- **Canto superior direito, durante a corrida**: posição atual do jogador (ex.: `2º / 3`) e contador de
  voltas (ex.: `Volta 1/2`).
- **Centro da tela**: a contagem regressiva da largada.
- **Tela final**: painel de **placar final** com a classificação dos 3 karts (posição, nome, tempo
  total / voltas), destacando se o jogador venceu ou não, e um botão **Reiniciar** que recomeça a corrida.

**Portão 6:** a posição no canto superior direito muda de verdade quando o jogador ultrapassa ou é
ultrapassado; o placar final aparece ao terminar; o botão Reiniciar recomeça a corrida do zero
(voltas, tempos e posições resetados).

---

## Padrões de código
- Scripts em `Assets/Scripts/`, um arquivo por classe: `KartController`, `KartAI`, `RaceManager`,
  `LapTrigger`, `Checkpoint`, `RaceUI`, `CameraFollow`.
- Física em `FixedUpdate`, input em `Update`.
- Comentários em português explicando as partes não óbvias.
- Nada de referências quebradas: deixe a cena salva com tudo já ligado no Inspector, pronta para eu
  apertar Play.

## Entrega final
Ao terminar todas as fases, me diga: o que foi criado, quais valores ajustar no Inspector se eu quiser
deixar mais rápido/mais difícil, e como testar.
