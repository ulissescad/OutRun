# Sistema de geração de pista — OutRun

Referência do **sistema** que gera as pistas do jogo. Determinístico, parametrizável por
asset e à prova de rebuild. Última atualização: 2026-06-14.

## Visão geral

A pista nasce de um **eixo (centerline)** gerado proceduralmente e vira malha em camadas:

```
TrackLayoutConfig.asset   (parâmetros do sistema — tunáveis no Inspector)
        │
        ▼
TrackLayout.Generate(stage, cfg)   → List<Vector3> waypoints + List<DriftZone>
        │                             (eixo: retas + curvas por integração de heading)
        ▼
RacePath (waypoints como filhos OU TrackData.waypoints)
        │   Catmull-Rom + reamostragem por arco (fineStep) → polilinha FINA
        │   lookups O(log n): PointAtDistance / DirectionAtDistance
        ▼
RoadRibbon  → malha (asfalto / acostamento / grama) com banking suavizado
PropScatter → props e edificações ao longo do eixo
CreateGates → checkpoints + chegada por arc-length
```

## Por que integração de heading (e não senóides)

A versão antiga somava senóides (`50·sin(0.45i) + 28·sin(1.0i)`): imprevisível, cheia de
ondulação de alta frequência e **sem garantia de curvas driftáveis**.

O sistema atual descreve a pista como um **programa de segmentos** (`Seg`: reta ou curva
com ângulo/comprimento definidos) e **integra o heading passo a passo**:

```
heading += turnDeg / steps          // por passo
pos     += (sin(heading), 0, cos(heading)) · stepLen
```

Vantagens:
- **Controle exato** de onde estão as curvas e quão fechadas são → drift garantido.
- **Transições suaves** (heading é contínuo; sem saltos de curvatura).
- **Determinístico**: mesmo `seed(seedBase + stage·stride)` → mesma pista.

## Estrutura de um estágio (programa padrão)

1. Reta de largada (`startStraight`, ~300 m) — tempo de acelerar até o cruzeiro.
2. `cornerCount` curvas (padrão 5), ângulo em `turnDegRange`, comprimento em
   `cornerLengthRange`, **sinal alternando** a cada curva (esquerda/direita).
3. Uma das curvas (`sCornerIndex`) vira **sequência em S**: duas curvas opostas coladas
   → drift encadeado (chaining).
4. Retas entre curvas (`straightBetweenRange`).
5. Reta final (`finishStraight`) até a chegada.

Cada curva é marcada como **DriftZone** (trecho arc-length). Garante ≥ 3 zonas por estágio.

## Parâmetros — `TrackLayoutConfig.asset`

Em `Assets/_Game/Config/TrackLayoutConfig.asset` (criado pelo PrefabFactory, referenciado
em `GamePrefabs.trackLayoutConfig`). Editar no Inspector, sem rebuild de código.

| Campo | Efeito |
|---|---|
| `ctrlSpacing` | Espaçamento dos pontos de controle (m). Menor = curva mais resolvida. |
| `elevAmp` / `elevFreq` | Amplitude e frequência das ladeiras (elevação senoidal do eixo). |
| `seedBase` / `seedStageStride` | Determinismo: pista = f(seedBase + stage·stride). |
| `startStraight` / `finishStraight` | Retas de largada e chegada (m). |
| `cornerCount` | Nº de curvas driftáveis (mín. recomendado 3). |
| `turnDegRange` | Faixa de ângulo das curvas (graus). |
| `cornerLengthRange` | Faixa de comprimento das curvas (m). |
| `straightBetweenRange` | Faixa das retas entre curvas (m). |
| `sCornerIndex` | Qual curva vira S (−1 = nenhuma). |
| `sLengthScale` / `sTurnScale` | Escala de comprimento/ângulo de cada metade da S. |

> Sem config atribuído, `TrackLayout` usa defaults idênticos aos valores originais
> (sobrecarga `Generate(stage, out zones)`).

## Congelar uma pista — `TrackData`

Para preservar um traçado **específico** (imune a mudanças futuras nos parâmetros):

1. Com a `Scene_Race` aberta: menu **OutRun → Track → Salvar pista atual como asset**.
2. Salva um `TrackData.asset` com waypoints + zonas de drift + comprimento.
3. Arraste o asset ao campo **Source Track** do `RacePath` para a cena usá-lo no lugar
   da geração procedural.

`TrackLayoutConfig` salva a **receita** (o sistema); `TrackData` salva o **prato pronto**
(um traçado). Os dois coexistem.

## Extensão — Etapa 6 (loop de estágios)

`stage` já é parâmetro de `Generate`. Para variar por estágio/bioma:
- **Mesma personalidade, traçado diferente**: mude só o `stage` (seed diferente).
- **Personalidade diferente**: um `TrackLayoutConfig` por bioma (ex.: cidade = curvas
  curtas e fechadas; litoral = curvas longas e abertas) e troque o asset por estágio.
- **Pistas autorais fixas**: um `TrackData` por estágio.

## Arquivos

| Arquivo | Papel |
|---|---|
| `Scripts/GameLoop/TrackLayout.cs` | Gerador do eixo (heading integration). |
| `Scripts/Config/TrackLayoutConfig.cs` | Parâmetros do sistema (asset). |
| `Scripts/Config/TrackData.cs` | Traçado congelado (asset). |
| `Scripts/GameLoop/RacePath.cs` | Suavização + lookups arc-length O(log n). |
| `Scripts/Track/RoadRibbon.cs` | Malha da pista + banking. |
| `Editor/TrackBaker.cs` | Menu de bake (cena → TrackData). |
