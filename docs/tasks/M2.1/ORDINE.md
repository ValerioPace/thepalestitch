# Ordine di lavoro M2.1 · Lookdev procedurale: tratteggio guidato dalla luce e primi moduli generati

| | |
|---|---|
| Stato | **Approvato** il 12 dicembre 2026 (S1–S3), revisioni 2, 3 e 4 approvate il 13 dicembre 2026 · **In esecuzione** dal 13 dicembre 2026 (D-39: M2.4 è nella milestone) |
| Milestone | M2 · Prologo completo, corsia **Resa** ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) |
| Voci del backlog | CR-039 (bibbia e lookdev, anticipata da M3), CR-042 (prima parte: generatore dei moduli), CR-001 (prima parte: sagoma e tetti, solo nella scena di prova) |
| Decisioni applicate | D-01, D-19, D-20, D-23, D-24, D-27, D-28, D-30; [Design n. 3](../../design/03-bibbia-visiva.md) |
| Branch del task | `task/m2.1-lookdev-procedurale`, creato dal PM da `milestone/m2-prologo-completo` (nuova, nata dalla punta di `milestone/m1-fondamenta-modulari`) |
| Corsia e Team Leader | Resa · **Team Leader C**, in parallelo con M1.7 (A) e M1.8 (B): è il terzo e ultimo Team Leader ammesso da D-30 |
| Tipo | **Nessun cambio di gioco**: solo file nuovi; prologo, partite e banco intatti |
| Modalità | Parallela nel gruppo A, poi sequenziale |
| Stima | 3 giornate |

## 1. Obiettivo

Vedere lo stile prima di costruirlo ovunque: una **scena di lookdev** in `dev/` dove il tratteggio nei materiali segue la luce di gioco (D-23), il personaggio resta leggibile, la sagoma attraverso i muri e il tetto che si scoperchia funzionano (D-01), e i primi **moduli del kit generati da codice** sulla griglia di D-24 sostituiscono le scatole grigie (D-20). Il committente approva o corregge lo stile girando la scena.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Un vicolo notturno con torcia, luna, nebbia di zona e una guardia con la lanterna, fatto di moduli sfaccettati generati | F6 su `dev/scenes/LookdevAlley.tscn` |
| Il tratteggio che si infittisce nel buio e sparisce nelle pozze di luce; il personaggio in tre andature con contorno sottile | Camminando nella scena; pannello F3 con il valore del sensore accanto |
| La sagoma del personaggio dietro un muro; una casa il cui tetto svanisce entrando | Nella scena |
| Un comando che rigenera i moduli con un altro seme | Nel rapporto: comando e immagini |
| Tempi di resa sul suo PC (RTX 3060) | Nel rapporto |

## 3. Passi

| # | Passo | Agente | Gruppo | Branch | File |
|---|---|---|---|---|---|
| 1 | Subagente `resa-grafica` e scena vuota di lookdev | Team Leader | — | `sub/m2.1/team-leader-1` | `.claude/agents/resa-grafica.md` (dalla bozza del PM, §7), `dev/scenes/LookdevAlley.tscn` |
| 2 | Shader di tratteggio guidato dalla luce, finitura a schermo, contorno del personaggio | `resa-grafica` | A | `sub/m2.1/resa-grafica-2` | `shared/render/` (nuova), test della funzione soglie |
| 3 | Generatore procedurale dei moduli sulla griglia di D-24 | `kit-di-livello` | A | `sub/m2.1/kit-di-livello-3` | `tools/kitgen/` o `dev/kitgen/` (nuovi), `shared/level_kit/modules/` (risorse generate) |
| 4 | Sagoma attraverso i muri e tetto che si scoperchia, solo nella scena di prova | `resa-grafica` | B | `sub/m2.1/resa-grafica-4` | `shared/render/`, `dev/scenes/LookdevAlley*.tscn` |
| 5 | Misure: coerenza tratteggio/sensore, tempi di resa, nessun impatto sul prologo | `qualita` | B | `sub/m2.1/qualita-5` | `dev/LookdevScenarios.cs`, registrazione in `dev/Scenarios.cs` (blocco `// M2.1`) |

## 4. Regole

- **R1**: la densità del tratto si calcola dalle stesse soglie del `LightSensor` (lette, non copiate: una sola fonte dei numeri). Scenario: in 20 punti della scena, livello del tratto e salienza del sensore concordano.
- **R3**: il personaggio è riconoscibile in ogni punto; il contorno non porta informazione di luce.
- **R6**: i moduli generati hanno collider semplici propri; la mesh visiva va nella scena `*_visual.tscn`.
- **D-20**: nessun programma esterno, nessun download, nessun asset non CC0; tutto generato da codice in Godot.
- Nessuna modifica a `levels/`, `shared/actors/`, `shared/senses/`, `shared/player/`, `project.godot`: il prologo resta identico (partite di riferimento identiche, verificate nel passo 5).

## 5. Perimetro

| Si possono modificare | Non si toccano |
|---|---|
| `shared/render/**` (nuova), `shared/level_kit/modules/**` (nuova), generatore in `tools/kitgen/` o `dev/kitgen/`, `dev/scenes/Lookdev*.tscn`, `dev/LookdevScenarios.cs`, blocco `// M2.1` di `dev/Scenarios.cs`, test nuovi, `.claude/agents/resa-grafica.md`, Guida (nuova sezione «Resa») | `levels/`, `shared/actors/`, `shared/senses/`, `shared/player/`, `shared/ui/`, `frontend/`, `project.godot`, `dev/golden/`, `dev/PlayabilityBench.cs`, i file del kit di M1.8 (`shared/level_kit/*.cs`) |

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde; partite del prologo identiche | `tools\verify.ps1` |
| A2 | Tratteggio e sensore concordano in tutti i punti di misura | `LookdevScenarios` |
| A3 | Moduli generati sulla griglia 2 m / 3 m, sotto-griglia 0,5 m, ≤ 600 triangoli, collider propri; stesso seme stessa mesh | test del generatore |
| A4 | Sagoma e tetto che si scoperchia funzionano nella scena | scenario e playtest |
| A5 | Tempi di resa della scena sul PC del committente riportati (obiettivo 144 fps nella scena leggera) | rapporto |
| A6 | Nessun programma o asset esterno | revisione del diff |

## 7. Bozza del subagente `resa-grafica`

Perimetro: `shared/render/`, scene `*_visual.tscn` e `dev/scenes/Lookdev*`. Regole: R1–R8 del Design n. 2, Design n. 3; mai luci decorative che illuminano il buio; mai cambiare numeri di gioco; ogni effetto con il suo costo misurato. Stesse regole di worktree, briefing e push degli altri subagenti (`CLAUDE.md` §4).

## 8. Scelte approvate

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Terzo Team Leader (Resa) | **Sì**, all'apertura di M2 | 13 dicembre 2026 (committente, come raccomandato) |
| S2 | Milestone M2 aperta ora | Approvata e poi **revocata** lo stesso giorno dal ciclo di vita delle milestone: M2 si apre a M1 chiusa o mergiabile | — |
| S3 | Dove sta il generatore | `tools/kitgen/` eseguito con Godot senza finestra | `dev/kitgen/` dentro il progetto |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 12 dic 2026 | **Revisione 2 (proposta del PM, da approvare con il [piano di M2](../M2/PIANO.md)).** (1) Base del task: la punta di `milestone/m2-prologo-completo` aperta da **M1 chiusa o mergiabile**, quindi con il kit di M1.8, la scena visiva separata (`prologue_visual.tscn`, `SceneSeparationTests`, ADR-021) e il cortile `GroupYard` di M1.7; il task parte nella **fase 2** del piano, quando M2.4 e M2.5 sono nella milestone, in parallelo con M2.7 (B) e M2.8 (A). (2) **Moduli (piano S3, approvata in parte):** il generatore scrive le mesh visive, i materiali e le varianti dei moduli in **`shared/render/modules/`** (Resa); collider e definizioni dei moduli (dimensioni sulla griglia, porte, parti tagliabili) in **`shared/level_kit/modules/`** (Livelli), che in M2.1 nasce dal passo 3 di `kit-di-livello` per arbitrato del PM; nello stesso periodo M2.7 non tocca quella cartella. Passo 3 e perimetro si leggono con questi due percorsi; i file del kit di M1.8 (`shared/level_kit/*.cs`) restano fuori perimetro. (3) Passo 4: la sagoma e il tetto che si scoperchia restano nella scena di prova; nel prologo arrivano con M2.3. (4) A3: i moduli rispettano anche la convenzione della scena visiva di M1.8 (un nodo visivo per corpo, con lo stesso nome, Guida §23.5). (5) Il rapporto dichiara lo stile proposto per la **bibbia v1** (palette e soglie del tratteggio viste nella scena): l'approvazione dello stile è il cancello di M2.3 | — |
| 13 dicembre 2026 | **Revisione 3** (verifica del 12 dicembre, M-06): (1) mezza giornata di **prova tecnica** del tratteggio all'inizio del passo 2, con due candidati giudicati da A2: soglie per luce con luci di gioco tarate sulla curva del sensore, oppure passaggio a schermo sulla luminanza sommata (D-42), scelta in un ADR; (2) **A2 con finestra** sul PC del committente (lettura dei pixel in 20 punti, tolleranza dichiarata ai bordi delle fasce); nel `verify` resta il test della funzione delle soglie; (3) luce `Presence` del giocatore spenta nella scena di prova; (4) ombra della luna e nebbia controllate con la camera ortografica, ripiego dichiarato: nebbia di zona non volumetrica; (5) stabilità del tratto con il tremolio delle torce e spessore uguale in isometrica e in prima persona; (6) grana, vignettatura e viraggio con shader `canvas_item`; (7) avvio con la fase 2 anticipata di D-39: il task parte appena M2.4 è nella milestone | 13 dicembre 2026 (committente, come raccomandato) |
| 13 dicembre 2026 | **Revisione 4** (dopo il merge di M2.4, `5e559b8`). (1) `shared/level_kit/modules/` **esiste già** (M2.4: `ModuleDef.cs` e sette moduli `corner`, `floor`, `roof_pitch`, `stair_ramp`, `wall`, `wall_door`, `wall_window`, ciascuno con `.tres` e scena di soli collider): è della corsia Livelli e in M2.1 è **in sola lettura**. Il passo 3 non crea più quella cartella: il generatore legge i `ModuleDef` e scrive **solo** in `shared/render/modules/` (mesh visive, materiali, varianti), con un test che controlla che ogni mesh visiva abbia le misure del suo `ModuleDef` (D-24). Il passo 3 lo esegue un subagente della corsia Resa nel ruolo di generatore; `kit-di-livello` non è coinvolto. (2) Nomi dei gruppi visivi della casa: `World/MerchantHouse/{Ground,First,Attic,Roof}` (ADR-021, nomi speculari), da usare nella scena di prova. (3) Casa con il tetto piatto a 7 m (M2.4, ombra della luna invariata): il tetto che svanisce si prova su `roof_pitch` solo nella scena di prova. (4) Controllo rapido con `tools/verify.sh --quick` / `verify.ps1 -Quick` (M2.6); piattaforma `net10.0` su Windows (D-45). (5) Il task parte ora, dalla punta della milestone, in parallelo con M2.9 (A); nessun file in comune con M2.9 né con M2.10 | Committente, 13 dicembre 2026 |
