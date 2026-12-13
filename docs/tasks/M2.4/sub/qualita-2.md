# Briefing M2.4 · passo 2 · qualita

| | |
|---|---|
| Branch | `sub/m2.4/qualita-2` · ultimo commit: vedi `git log` del branch |
| Base | `sub/m2.4/kit-di-livello-1` a `62f9410` |
| Passo dell'ordine | 2 · Scenari del contratto, mappa di raggiungibilità a piani |
| Build e test | 0 avvisi · 413 test verdi (406 + 7 di `LevelAttemptContractTests`) |
| Verifica di `qualita` | controllo rapido nel worktree di verifica `m2.4-qualita` (rapporto intermedio del Team Leader) |

Eseguito dal Team Leader B nel ruolo di `qualita` (lo strumento Agent non è disponibile nella sessione cloud), nel worktree `/home/claude/wt/m2.4-qualita-2`, diverso sia da quello di produzione del passo 1 sia da quello del controllo rapido.

## Che cosa ho fatto

Scenari `level_attempt_cycle` e `interior_zones_report_the_place`; `caught_then_quit_stays_in_menu` provoca l'allarme con `GameEvents.Alarm` invece della riflessione; `ReachabilityMap` a piani (quote 0, 3, 6 m) con un'immagine per piano; test di sorgente per A3.

| File | Modifica |
|---|---|
| `dev/HouseScenarios.cs` (nuovo) | I due scenari del contratto, con `--negative` |
| `dev/Scenarios.cs` | Blocco `// M2.4` nella lista; `prologue_reachability` con tre piani e un'immagine per piano; `caught_then_quit_stays_in_menu` con `GameEvents.Alarm(c.Guard)` |
| `dev/ReachabilityMap.cs` | `Build(…, params float[] floors)`, `Floors`, `Areas`, `Pictures`, `SavePictures`, `FloorOf`; `AreaSquareMetres` e `Picture` = piano terra (compatibili) |
| `tests/ThePaleStitch.Tests/Tests/LevelAttemptContractTests.cs` (nuovo) | A3 sui sorgenti e sulle scene |
| Guida §29.1, §29.2 | Test e scenari nuovi, mappa a piani |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `Scenarios.PrologueFloors` | quote dei piani | 0, 3, 6 m | ordine §4.2, griglia D-24 |
| `ReachabilityMap` | tolleranza di piano | ±0,8 m (piano terra: sotto 0,8 m, come prima) | regola esistente del piano terra estesa ai piani |

## Test e scenari

Misure su Linux (cloud), seme `20261128`:

| Scenario | Esito | Con `--negative` |
|---|---|---|
| `level_attempt_cycle` | 18/18: prologo e cortile, una cattura per due allarmi, giocatore bloccato, **una** ripartenza a 4,68 s (4 s + dissolvenza), seme nuovo | 10 controlli rossi (nessuna cattura, nessuna ripartenza) |
| `interior_zones_report_the_place` | 5/5: `in smoke_house/0/hall; out …/0/hall; in smoke_house/1/chamber; out …/1/chamber` | 2 rossi (stanza vuota; varco che nomina una stanza inesistente) |
| `caught_then_quit_stays_in_menu` | verde (sul passo 1 da solo era rosso: la riflessione su `OnAlarm` non trovava più il metodo) | — |
| `prologue_reachability` | piano terra **385 m²** prima (`19764d2`) e dopo, tutti i punti invariati; piano 3 m: 0 m², piano 6 m: 0 m² (la casa non c'è ancora) | — |

Il valore 385 m² è la misura su Linux; il codice dice 382,5 ± 15 (misura Windows): dentro la tolleranza in entrambi i casi.

## Righe proposte per il Changelog

### Aggiunto
- Scenari `level_attempt_cycle` e `interior_zones_report_the_place`, test `LevelAttemptContractTests` (M2.4, CR-014, A3, A4).
- Mappa di raggiungibilità a piani: quote dichiarate, un'area e un'immagine per piano; il piano terra si giudica come prima (M2.4).

### Modificato
- `caught_then_quit_stays_in_menu` provoca la cattura con `GameEvents.Alarm`, come una guardia, invece di chiamare per riflessione un metodo privato del livello (M2.4).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- `level_attempt_cycle` libera il seme forzato (`RunSeed.Forced = null`) fino alla ricarica per vedere un seme nuovo, poi lo rimette: lo scenario successivo lo reimposta comunque in `c.Load`.
- La prova che il seme è «nuovo» è statistica (seme casuale ≠ seme forzato): la probabilità di un falso rosso è 1 su 2³¹.
