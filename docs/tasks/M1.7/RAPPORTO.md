# Rapporto M1.7 · Due guardie, allarme condiviso, sentinella solo-dati

| | |
|---|---|
| Stato | **In verifica**: verifica indipendente finale **ACCETTABILE** (`qualita-6`, Opus, 12 dicembre 2026) |
| Team Leader | A (passi 1–5 e 3b, sul PC del committente); ripresa in **sessione cloud autonoma** su Linux dalle 19:35 del 12 dicembre, per decisione del committente (controlli di 3b e 3d, passi 3d e 3c, S-7, verifica finale, questo rapporto) |
| Branch | `task/m1.7-due-guardie-e-sentinella` |
| Voci | CR-034 (prima parte), CR-035, CR-036 (prova della sentinella); fuori ordine: ADR-022 (incidente del GC) |

## 1. In breve

Due guardie si passano l'allarme solo attraverso i sensi (grida sul `NoiseBus`, contagio a vista di un gradino fino a *sospettoso*, passi dei compagni ignorati); la sentinella è una variante **solo dati** (`sentry.tres`); lo scenario di carico con 12 attori sta nel budget di raggi. Il prologo non cambia: partite identiche e banco a 92 %.

La verifica finale ha trovato un **crash di Godot .NET** latente almeno dalla base di M1.7 (corsa tra il GC e la cache delle risorse su risorse C# ricaricate). Il committente ha approvato due protezioni, entrambe nel task: il router che svuota i finalizzatori prima di ogni cambio di scena (3b) e la residenza dei dati globali (3d), più scenario di regressione e test d'architettura (3c). Principio registrato come **ADR-022** (numerato 021 nel task, rinumerato al merge con M1.8, che usa 021 per la scena visiva separata).

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Punta del task dopo il merge | Note |
|---|---|---|---|
| 1 | `sub/m1.7/qualita-1` | — | Misure del «prima», cortile `GroupYard` |
| 2 | `sub/m1.7/gameplay-ia-2` | — | `AlertNetwork`, grida |
| 3 | `sub/m1.7/gameplay-ia-3` | — | Sentinella, `AlliesComponent` |
| 4 | `sub/m1.7/qualita-4` | — | Banco del cortile, ritocco del cortile e messa a punto del bot |
| 5 | `sub/m1.7/qualita-5` | `7db2d10` | Scenario di carico (`LoadYard`) |
| — | S-5, milestone con D-37 | `3a4b725` | Regole di verifica |
| — | `sub/m1.7/team-leader-principio` | `a38b8a6` | ADR del ciclo di vita, Architettura §13.11, nota di ripresa |
| 6 | `sub/m1.7/gameplay-ia-3b` | `99512b0` | Router che svuota i finalizzatori (approvato fuori perimetro) |
| 7 | `sub/m1.7/gameplay-ia-3d` | `fad7274` | Dati globali residenti, esteso a `DifficultyDef` (approvato) |
| — | **S-7**, milestone con M1.8 | `de90f72` | Conflitti in `dev/Scenarios.cs` e Architettura; ADR-021 → **ADR-022** per il ciclo di vita |
| 8 | `sub/m1.7/qualita-3c` | `f9e9466` | Regressione del GC, porta unica del router, determinismo di `load_twelve_actors`, `_shouts` |
| 9 | `sub/m1.7/qualita-6v` | `4ef69a8` | Verifica sospesa del 12 dicembre (diagnosi del crash) |
| 10 | `sub/m1.7/qualita-6` | `f16f346` | Verifica indipendente finale |
| 11 | `sub/m1.7/team-leader` | (questo rapporto) | Correzioni documentali della verifica finale, `.uid` mancante, rapporto |

## 3. Criteri di accettazione (verifica finale su `f9e9466`, Linux, Godot 4.7.2 .NET)

| # | Esito | Prova |
|---|---|---|
| A1 | ✅ | Due `verify` consecutivi verdi: 0 avvisi, 406/406 test, 257/257 controlli; solo la riga Jolt #110724 |
| A2 | ✅ | Prologo identico a `dev/golden/linux` seme per seme in entrambi i `verify` e nei banchi |
| A3 | ✅ | Prologo a 50 semi: 46/50 (92 %), negligenti 0/50 · 0/50 · 0/50 |
| A4 | ✅ | `shout_brings_the_ally` 8/8 (l'alleato va al punto del grido, a 94 m dal giocatore), `shout_behind_walls_is_not_heard` 4/4 |
| A5 | ✅ | `ally_footsteps_are_ignored` 2/2, `GroupRulesTests` |
| A6 | ✅ | `seeing_ally_search_raises_alert` 7/7, tetto *sospettoso* |
| A7 | ✅ | `sentry_is_data_only` 9/9; nessuna classe nuova per la sentinella |
| A8 | ✅ | Cortile a 50 semi: 49/50 (98 %), negligenti 0/50 · 0/50 |
| A9 | ✅ | `group_is_deterministic` 2/2; log dei due `verify` identici tolti i tempi |
| A10 | ✅ | 12 attori: 0,850 raggi medi per attore per passo (budget 1,3), picco 48 (budget 72); determinismo interno 0/3600 |
| A11 | ✅ | `ArchitectureTests` e `GroupArchitectureTests` 6/6 |

Regressione dell'incidente: `scene_reload_survives_gc` 4/4; `Scene_changes_go_through_the_router_only` verde.

## 4. Numeri prima e dopo

| Misura | Prima | Dopo |
|---|---|---|
| Banco del prologo (50 semi, *normale*) | 92 % · 0 % (M1.6 chiuso) | 92 % · 0 % |
| Banco del cortile | — | 98 % · 0 % · 0 % (50 semi; 29/30 a 30 semi al passo 4) |
| Raggi per attore per passo, 12 attori | — | media 0,850 · p95 1,833 |
| Picco di raggi per passo | — | 48 (p95 22) |
| Attori + sensi, ms per passo (macchina cloud, non bloccante) | — | 0,412 medi · p95 0,624 |
| Test unitari / controlli negli scenari | 325 / 182 (milestone con M1.8) | 406 / 257 |

## 5. Che cosa è cambiato

- `AlertNetwork` e `GroupRules`: grida in caccia e all'allarme, contagio a vista, filtro dei passi alleati.
- Sentinella come `sentry.tres` con campi generici (`Duty`, `CarriesLantern`).
- Cortile di prova `dev/scenes/GroupYard.tscn`, banco del gruppo, scenario di carico `dev/LoadYard.cs` con `StepMeter`.
- `SceneRouter.ChangeScene` come unica porta per i cambi di scena; `Core.ResidentResources` per i dati globali; `PerceptionComponent` prende lo spazio fisico una volta in `Attach`.
- Scenario `scene_reload_survives_gc`, test d'architettura sui cambi di scena, rodaggio in `load_twelve_actors`, `DebugOverlay` che non trattiene guardie uscite dall'albero.
- Documentazione: Architettura §13.11 e ADR-022, Guida §29.6.

## 6. Deviazioni dall'ordine

1. `SearchRadius` misurato attorno al **punto d'indagine** invece che attorno alla guardia.
2. L'anello del grido si vede anche nel prologo (F3), non solo nel cortile.
3. Raggi contati **dall'esterno** dei componenti (`StepMeter`) invece che con contatori interni.
4. Ritocco del cortile e messa a punto del giocatore automatico nel passo 4, per portare il banco del gruppo dentro D-09 senza toccare le guardie.
5. `dev/LoadYard.cs`, `dev/GroupBench.cs`, `dev/StepMeter.cs`, `dev/GcScenarios.cs`: file nuovi di `dev/` non elencati nel §5.
6. **Fuori perimetro, approvati dal committente:** `shared/core/SceneRouter.cs` (3b), `shared/core/ResidentResources.cs` e `shared/core/difficulty/DifficultyDef.cs` (3d), `dev/ScenarioContext.cs` (una riga, 3b).
7. `docs/HANDOFF.md` scritto dal Team Leader (principio del committente sulla memoria) e al merge S-7.
8. In questo rapporto il Team Leader ha corretto direttamente tre difetti piccoli della verifica finale: Architettura §13.11 e ADR-022 (la residenza era ancora «proposta»), Guida §29.6 nuova, commento di `GcScenarios.cs` e il suo `.uid`.

## 7. Domande e blocchi

Nessun blocco. Rischi residui (da registrare nel Backlog):
- **Determinismo di `load_twelve_actors` dopo `group_playability_reference`:** riprodotta la divergenza (una guardia al passo 1026), eliminata con un caricamento di rodaggio in `dev/`; il meccanismo nel motore non è spiegato. Non è ricomparsa nelle corse finali.
- **Lo scenario di regressione in negativo non fallisce più** da quando c'è la residenza: protegge le due difese insieme.
- **Allocazioni per raggio** in `NoiseBus` e `LightSensor` (`shared/senses/`), contro la regola 5 di §13.11.

## 8. Proposte per il Project Manager

1. **Sequenza completa degli scenari nel controllo rapido** di D-37: l'incidente non si vedeva scenario per scenario. Su Linux la sequenza dura 15–20 minuti (non 20 secondi): proposta da valutare come controllo del solo passo finale, o con un sottoinsieme che ricarica più scene.
2. **Residenza o registro dei dati globali:** fatto nel passo 3d (classe statica di `Core`); un autoload che li rilasci alla chiusura resta facoltativo (nessun «leaked at exit» oggi).
3. **G9, pressione sul GC:** `using` sul dizionario di `IntersectRay` (fatto nella percezione), spazio fisico preso una volta (fatto), query e array di `NoiseBus` riusati e `GetNodesInGroup` di `LightSensor` tolto dalle misure (da fare, corsia Gameplay).
4. **Caricamenti fuori dal router ancora esposti:** `dev/DevDifficulty.cs:33`, `dev/PerceptionScenarios.cs:226`, `:234`, `:242` (oggi coperti dalla residenza).

## 9. Checklist di playtest proposta

- F3 nel cortile (`dev/scenes/GroupYard.tscn`): la linea del grido e chi l'ha sentito.
- Farsi sentire da una guardia: l'altra arriva al punto del grido, non al giocatore.
- Sentinella al cancello in ombra e in luce: non lascia il posto, si volta e perlustra vicino.
- Due ronde che si incrociano: nessuna indagine sui passi del compagno.
- Aprire `sentry.tres` accanto a `watchman.tres` nell'Inspector.
- Prologo: menu → prologo → cattura → menu → prologo più volte (scenario dell'incidente), nessun crash.

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| `qualita` | 1 | qualità | 50 min | — |
| `gameplay-ia` | 2 | produzione | 6 min | — |
| `gameplay-ia` | 3 | produzione | 17 min | — |
| `qualita` | 4 (tre fasi) | qualità | 47 min | — |
| `qualita` | 5 | qualità | 10 min | — |
| `qualita` | 6v (sospesa) | qualità | 12 min | — |
| `gameplay-ia` | 3b | produzione | 75 min | — |
| `qualita` | controllo rapido di 3b (cloud) | qualità | 31 min | 30 k |
| `gameplay-ia` | 3d (cloud) | produzione | 80 min | 76 k |
| `qualita` | controllo rapido di 3d (cloud) | qualità | 3 min | 33 k |
| `qualita` | 3c (cloud) | qualità | 131 min | 110 k |
| `qualita` (Opus) | 6, verifica finale (cloud) | qualità | 50 min | 115 k |
| **Totale produzione** | | | **178 min** | 76 k (solo cloud) |
| **Totale qualità** | | | **334 min** | 288 k (solo cloud) |
| **Quota qualità** | | | **65 % del tempo** · 79 % dei token della sessione cloud | obiettivo < 35 % |

**Perché sopra l'obiettivo.** L'incidente del GC ha richiesto diagnosi, regressione e due verifiche complete; `qualita-3c` da solo vale 131 minuti, per metà sulla riproduzione di una divergenza intermittente. Nella sessione cloud la macchina a due core era condivisa da due subagenti alla volta, e le sequenze complete sono durate 15–20 minuti invece di 7. Senza l'incidente la quota dei passi 1–5 sarebbe stata del 61 % (con le regole precedenti a D-37 nei passi 1 e 4). I token dei passi 1–5 e 3b sul PC non sono disponibili qui: li legge il committente con `/cost`.
