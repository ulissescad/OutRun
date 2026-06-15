# Roadmap de Protótipo — OutRun Mobile Racer (recomeço limpo)

> Projeto reiniciado em `D:\Personal\OutRun`. Trazido **apenas o núcleo do feel** do
> protótipo anterior (carro arcade, marchas, drift, câmera, input, GameConfig). Arte,
> corrida, tráfego e pista serão construídos **do zero** seguindo [`GDD_Prototipo.md`](GDD_Prototipo.md).
> **Sem packs de arte** (carros/cidade) — placeholders primitivos (cubos) na fase de protótipo.
>
> Cada etapa tem *Definition of Done (DoD)* e um **gate de validação no Android**. Não avança sem o gate.
> Tuning central: `GameConfig.asset`. Legenda: ✅ feito · 🟡 parcial · ⬜ a fazer
>
> _Última atualização: 2026-06-13_

---

## O que já veio (núcleo do feel)  🟡 *(código presente, ainda não montado em cena)*
`Assets/_Game/Scripts/`:
- **Core/** `GameConfig` (todos os números do feel, inclui FOV ramp / blur / shake).
- **Vehicle/** `ArcadeCarController` (modelo tank + marchas), `DriftModule` (`IVehicleModifier`), `DriftVisuals`, `VehicleBodyAnimator`.
- **Camera/** `OutRunCamera` (ramp de FOV ligado à velocidade), `SpeedFeedback`, `SpeedLinesOverlay`.
- **Input/** `IVehicleInput`, `CombinedVehicleInput` (teclado+toque), `KeyboardInputProvider`, `TouchInputProvider`.
- **UI/** `ButtonInputView` (botões ◄►/Drift/Freio).

**Falta para o núcleo virar cena jogável:** criar `GameConfig.asset`, montar prefab do carro
(cubo + body), câmera, canvas com os botões, e um chão/plano de teste.

---

## Visão geral das etapas

| # | Etapa | Status | Resumo |
|---|---|---|---|
| 1 | Cena de feel jogável (carro + câmera + input + chão) | ⬜ | montar o núcleo numa cena, dirigir |
| 2 | Drift + curvas afinados | ⬜ | validar feel no device |
| 3 | Corrida (checkpoints + timer OutRun + **rival**) | ⬜ | reescrever do zero |
| 4 | Tráfego (3 tipos, frenagem por proximidade, colisão) | ⬜ | reescrever do zero |
| 5 | Pista procedural (4 lanes, props c/ densidade configurável, off-screen + persistência) | ⬜ | reescrever; **densidade de props fácil de configurar** (requisito) |
| 6 | Loop de estágios (3 estágios, rubber-band, biomas) | ⬜ | reescrever do zero |
| T | Câmera-feel (FOV ✅ no código; motion blur / screen shake) | 🟡 | wire blur+shake e medir custo |
| 0 | Baseline de performance Android | ⬜ | medir desde a Etapa 1 |

---

## Etapa 1 — Cena de feel jogável  🟡  *(builder pronto; validação pendente)*
**Escopo:** primeira cena dirigível só com o núcleo migrado.
**Builder:** `Assets/_Game/Editor/Etapa1SceneBuilder.cs` → menu **OutRun → Etapa 1 - Build Cena de Feel**
(idempotente). Cria `GameConfig.asset`, monta Scene_Feel e registra no Build Settings.
**DoD:**
- [x] `GameConfig.asset` criado (em `Assets/_Game/Config`, maxSpeed=66.6 ≈ 240 km/h).
- [x] Carro: Rigidbody (kinematic) + BoxCollider + "Body" (cubo) + nariz + `ArcadeCarController` + `DriftModule` + input teclado/toque.
- [x] `OutRunCamera` seguindo o carro; ramp de FOV via `GameConfig`.
- [x] Canvas com botões ◄ ► / Drift / Freio (`ButtonInputView` → `TouchInputProvider`); teclado no Editor.
- [x] Chão 600 m (com MeshCollider) + postes-cubo de referência de velocidade.
- [ ] **Validar no Editor (Play):** dirige, FOV abre, drift responde. ← próximo
**Gate Android:** build roda, dá pra dirigir com os botões, sensação de velocidade perceptível.

## Etapa 2 — Drift + curvas  ⬜
Afinar `GameConfig` (Drift/Esterçamento/Aderência) no device. Bater âncora **0→100 km/h = 3,0s** no carro mais lento.

## Etapa 3 — Corrida  🟡  *(builder pronto; validação pendente)*
**Builder:** `Assets/_Game/Editor/Etapa3SceneBuilder.cs` → menu **OutRun → Etapa 3 - Build Cena de Corrida**.
Monta Scene_Race: percurso em S por waypoints (`RacePath`), 3 checkpoints + chegada (`Checkpoint`),
timer regressivo 15s + 8s por checkpoint (`LapTimer`, zera = game over), **rival rubber-band**
(`RivalController`, on-rails no trajeto), ranking de posição e telas de fim (`RaceManager` + `RaceHUD`).
- [x] Checkpoints + timer OutRun (zera = game over).
- [x] Rival rubber-band (acelera se o jogador abre vantagem; params prontos p/ escalar na Etapa 6).
- [x] Condição de vitória: cruzar a chegada à frente do rival, dentro do tempo.
- [x] HUD: tempo, posição (1º/2º), checkpoints, VITÓRIA/DERROTA/TEMPO ESGOTADO + R reinicia.
- [ ] **Validar no Editor (Play):** vence/perde/game over funcionam; rival gruda no ritmo. ← próximo
**Gate Android:** uma corrida completa, dá pra ganhar e perder; timer zera = game over.

## Etapa 4 — Tráfego  🟡  *(builder pronto; validação pendente)*
Integrado ao mesmo builder da corrida (**OutRun → Etapa 3 - Build Cena de Corrida**).
- [x] 3 tipos (compacto/médio/grande, primitivas) on-rails no `RacePath` (`TrafficCar`/`TrafficSpawner`).
- [x] **4 faixas: 2 mão (+1) + 2 contramão (-1)**; trajeto tratado como LOOP → tráfego nunca para nem bloqueia a chegada.
- [x] **Frenagem por proximidade** na mesma faixa (sem ultrapassagem de IA).
- [x] Colisão com tráfego = **perde velocidade** (`ArcadeCarController.ApplyTrafficHit`).
- [x] Postes quebráveis nas beiras (`BreakableProp`) — arrancados ao bater.
- [x] Reciclagem mantém densidade ao redor do jogador (`carCount`/`spawnSpacing` configuráveis).
- [ ] **Validar no Editor (Play):** desviar/bater perde velocidade; postes voam; tráfego freia em fila. ← próximo
**Gate Android:** tecer no trânsito em alta sem travar.

## Etapa 5 — Pista procedural  🟡  *(Pass A feito; Pass B pendente)*
**Pass A (malha da pista) — feito:** `RacePath` agora suaviza os waypoints com
**Catmull-Rom** (curvas macias + **elevação** interpolada). `RoadRibbon` gera a malha:
4 lanes (±8m) + acostamentos + **grama lateral que acompanha o relevo** + marcações
+ **banking** (inclina para dentro da curva) + MeshCollider. O carro alinha à normal →
inclina no banking e sobe/desce nas elevações. Determinístico (persistência no replay),
gerado no Awake (fora da tela).
- [x] 4 lanes + acostamentos + grama + marcações + colisão.
- [x] Curvas suaves (Catmull-Rom), elevações/descidas, banking nas curvas.
- [x] Saída da pista freia (`OffTrackSlowdown` via `SurfaceDrag`); tráfego/rival alinham à pista (banking/relevo via raycast).
- [x] **Pass B:** `PropScatter` — postes/árvores/lixeiras/ponto de ônibus (quebráveis) + **edificações em camadas sem colisão**, assentados na superfície. **Densidade facilmente configurável:** `densityMultiplier` global + **`densityScale` por banda** + `mobileDensityScale`. Determinístico (seed) + cache de materiais.
- [ ] **Validar no Editor (Play)** e medir custo (muitos objetos → candidato a culling/batching na Etapa 0/Android).
**Gate Android:** variabilidade entre execuções sem hitch; replay reproduz o mesmo traçado.

## Etapa 6 — Loop de estágios  ⬜
3 estágios → troca bioma + rival; rival **rubber-band** que escala (mais rápido + erra menos); avanço = vencer rival em ≥2 de 3.

## Transversal T — Câmera-feel  🟡
- [x] FOV ramp por velocidade (`OutRunCamera` + `GameConfig.fovBase/fovTop/fovLerpSpeed`).
- [ ] Motion blur via Volume URP (param `motionBlurIntensity` já existe) — medir custo no Android.
- [ ] Screen shake (param `screenShakeAmount` já existe).

## Etapa 0 — Baseline Android  ⬜
Medir FPS/frametime no device-alvo já na Etapa 1 e a cada etapa. Alvo 60fps / piso 30fps.
- [x] **Fix de input no Android:** botões de toque não funcionavam (EventSystem com
  `StandaloneInputModule`). Trocado para **`InputSystemUIInputModule`** + `AssignDefaultActions()`
  + `UIInputBootstrap` (runtime). Reaplicar = re-rodar o builder e rebuildar o APK.
- [ ] Adicionar culling/batching dos props (`PropScatter`) — maior custo previsto no device.

---

## Critério de "pronto para sair do protótipo"
Loop de 3 estágios com rival rubber-band · 5 carros distintos e balanceados · performance dentro da meta no device.
