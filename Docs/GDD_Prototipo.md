# GDD de Protótipo — OutRun Mobile Racer

> Documento enxuto focado em **prototipação**. Objetivo desta fase: validar **gamefeel**,
> **balanceamento** e **performance/visual no Android**. Economia, currency e upgrades ficam
> para depois (ver §8). Complementa `GameDesign_Plan.md` e `GameFeel_OutRun_Plan.md`.

---

## 1. Objetivo da fase de protótipo

Provar, em playtest no device Android, que:
1. A **sensação de velocidade** e a **dinâmica de marchas/curvas/drift** são divertidas.
2. O **balanceamento** entre os 5 carros é justo e legível.
3. O jogo roda com **performance e visual aceitáveis** no Android-alvo.

Tudo o que não serve a esses 3 objetivos é cortado ou stubbado nesta fase.

---

## 2. Controles (travado)

- **Aceleração automática** (auto-acelera, sempre a fundo).
- Botões na tela: **◄ ►** (esterçar), **Drift**, **Freio**.
- Troca de marcha é **automática** (ver §4); o jogador não troca marcha manualmente.

---

## 3. Carros

- **5 carros**, dirigibilidade arcade, 3 status: **aceleração / controle / velocidade final**.
- Balanceados, com margem para upgrade futuro (níveis 0–10 já existem no projeto; upgrade desligado nesta fase — todos começam em 0).
- **Velocidade final**: carro base = **240 km/h**; 5º carro = **350 km/h** (os 3 intermediários interpolados).

---

## 4. Motor, marchas e aceleração (núcleo do feel)

As marchas são **arcade** (afetam feel, som e a curva de aceleração), não uma simulação de torque real.

| Parâmetro | Valor inicial | Configurável | Notas |
|---|---|---|---|
| Nº de marchas | **5** | sim | todas as marchas |
| RPM de troca (upshift) | **8500 rpm** | sim | troca automática ao atingir |
| RPM mínimo (idle/pós-troca) | 3000 rpm | sim | onde a marcha "cai" após upshift |
| 0→100 km/h (carro mais lento) | **3,0 s** | sim | âncora de balanceamento |
| Curva de aceleração | **logarítmica** | sim | ganho forte em baixa, achatando perto da v. final |
| Dip de torque na troca | ~0,15 s | sim | micro-perda no upshift para "sentir" a marcha |

**Diretriz de balanceamento:** "aceleração balanceada" = o carro mais rápido na ponta (350 km/h)
deve ser o mais lento a sair; o mais lento na ponta (240 km/h) faz 0→100 em 3,0 s. Os demais
distribuídos entre esses extremos. Ajustar por playtest mantendo legibilidade do trade-off.

---

## 5. Curvas, drift e câmera (parâmetros tunáveis)

Valores **iniciais** — todos expostos no Inspector/`GameConfig` para iteração rápida.

### Curvas / esterçamento
| Parâmetro | Valor inicial | Notas |
|---|---|---|
| Agressividade de curva (steer rate) | 1,0 (normalizado) | quão rápido o nariz responde ao ◄► |
| Raio mínimo de curva efetivo | escala com velocidade | mais rápido = curva mais aberta |
| Redução de esterço por velocidade | 0,4 | a 350 km/h o steer efetivo cai p/ não rodar |

### Drift
| Parâmetro | Valor inicial | Notas |
|---|---|---|
| Sensibilidade do drift | 0,7 | quão fácil entra em derrapagem |
| Giro extra no drift (rotação) | +60% | quanto o nariz gira além do normal |
| Perda de aderência no drift (grip loss) | −50% | quanto o movimento "escorrega" lateralmente |
| Recuperação de grip ao soltar | 0,5 s | volta à aderência normal |

> O drift usa o modelo de **slip** já existente (`ArcadeCarController` separa nariz × direção de
> movimento; `DriftModule : IVehicleModifier`). Os valores acima alimentam esse módulo.

### Câmera / percepção de velocidade
| Parâmetro | Valor inicial | Notas |
|---|---|---|
| FOV base | 60° | parado / baixa velocidade |
| FOV em velocidade final | 85° | aumento progressivo com a velocidade |
| Curva de aumento de FOV | linear c/ velocidade | configurável |
| Intensidade de motion blur | 0,5 (0–1) | escala com velocidade |
| Screen shake (amplitude) | 0,15 | sobe em alta velocidade / impacto |

---

## 6. Estrutura de corrida (travado)

- Corrida dividida por **estágios**; cada estágio = **linha de partida → checkpoints → linha de chegada**.
- **Timer estilo OutRun**: há limite de tempo entre checkpoints. **Timer zerou = game over.** Cada checkpoint adiciona tempo.
- Cada estágio: **1 bioma** + **1 rival**. A cada **3 estágios**, troca bioma e rival.
- **Avançar** exige: terminar os 3 estágios **e** chegar **à frente do rival em pelo menos 2**.
- **"À frente do rival"** = **cruzar a linha de chegada em 1º, dentro do tempo** entre checkpoints.
- **Geração da pista**: ao entrar num estágio, a pista é gerada **fora da tela**. Em **replay**, a pista **persiste** (mesmo traçado).

### Colisões (feel-first)
| Evento | Resultado |
|---|---|
| Bater no **tráfego** | **perde velocidade** (sem destruir o carro) |
| Bater num **poste/prop lateral** | o prop é **arrancado** (efeito de impacto), bom feel |
| **Sair da pista** (além do limite) | **reset para a pista, velocidade zerada**, sem punição adicional de tempo/posição |

---

## 7. IA — Rival e Tráfego

### Rival
- **Rubber-band**: ajusta a velocidade em relação ao jogador (não foge nem fica trivial).
- **Escala por estágio**: a cada estágio fica **mais rápido E erra menos** (menos erros de curva/colisão).

### Tráfego (MVP do protótipo)
- 3 tipos: **compacto, médio, grande** (já com modelos reais via `TrafficCar.ConfigureSize`).
- Comportamento mínimo viável: **mantêm a lane** + **frenagem por proximidade** (reduzem para evitar colisão entre si).
- **Ultrapassagem entre IAs de tráfego = fase posterior** (fora do escopo do protótipo).

---

### Densidade de props (gerador de pista)
A densidade dos elementos laterais deve ser **facilmente configurável** (requisito travado):
- `densityMultiplier` global + `densityCurve` ao longo da pista.
- **`densityScale` por banda** (postes, árvores, lixeiras…) para dosar cada tipo isoladamente.
- `mobileDensityScale` reduz tudo automaticamente no Android.

## 8. Fora de escopo nesta fase (adiado)

- **Upgrades e economia/currency**: validar gamefeel/balanceamento/performance primeiro.
- Ultrapassagem entre veículos de tráfego.
- Edificações/biomas finais polidos (placeholder serve para medir performance).

---

## 9. Plataforma

- **Android**. Prioridade: **otimização visual** (medir FPS/frametime no device-alvo desde a Etapa 1).

---

## 10. Validação por etapas

| Etapa | Valida | Critério de sucesso |
|---|---|---|
| 1. Vertical slice de feel | Carro + marchas + câmera + 1 trecho reta/curva | Playtest: "sensação de velocidade e marchas boa?" + FPS estável no device |
| 2. Drift + curvas | Drift, esterço, slip | Curva/drift previsíveis e divertidos |
| 3. Corrida completa | Checkpoints, timer OutRun, linha de chegada, 1 rival | Dá para ganhar/perder; timer zera = game over funciona |
| 4. Tráfego | 3 tipos + frenagem por proximidade + colisão (perde vel.) | Tecer no trânsito sem travar; impacto em poste arranca prop |
| 5. Pista procedural | Geração fora de tela + persistência no replay | Variedade sem quebrar; replay mantém traçado |
| 6. Loop de estágios | 3 estágios, rubber-band escalando, troca de bioma | Sessão completa jogável; rival sobe de dificuldade |

> Em **todas** as etapas: medir **performance/visual no Android** como critério paralelo.
