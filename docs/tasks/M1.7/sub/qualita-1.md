# Briefing M1.7 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m1.7/qualita-1` · fase A: commit `9e6783a` (cortile), più questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `05fb239` |
| Passo dell'ordine | 1 · Misure del «prima»; cortile di prova (ORDINE §3, §4.1) |
| Build e test | 0 avvisi · 292 test verdi (nel worktree) |
| Verifica di `qualita` | fase A: `group_yard_loads` 20/20 controlli, nessuna riga `ERROR`/`WARNING`. Fase B (punta del task `59f1798`): VERIFY GREEN, 292 test, 162 controlli; banco a 50 semi identico alla chiusura di M1.6 |

## Fase A · Cortile di prova

Il cortile `dev/scenes/GroupYard.tscn`, lo script minimo `dev/GroupYard.cs` e lo scenario di fumo `group_yard_loads`. Il prologo e il kit di livello non cambiano.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/scenes/GroupYard.tscn` | Nuovo: cortile graybox chiuso da muri, due ronde, cancello e sentinella, due nascondigli, due torce, luna, paglia e ghiaia |
| `thepalestitch_project/dev/GroupYard.cs` (+ `.uid`) | Nuovo: seme per tentativo (`RunSeed.Begin` in `_EnterTree`), `NoiseBus.Reset`, mesh di navigazione cotta al caricamento, allarme che chiude il tentativo (proprietà `Over`, input bloccato, banner `CAUGHT_*`, riavvio dopo 4 s con un timer figlio come nel prologo). Usa solo `shared/` |
| `thepalestitch_project/dev/GroupScenarios.cs` (+ `.uid`) | Nuovo: `partial` di `Scenarios` con `GroupYardScene` e lo scenario `group_yard_loads` |
| `thepalestitch_project/dev/Scenarios.cs` | Solo la registrazione, nel blocco `// M1.7` |

### Misure della scena

Coordinate in metri; interno dei muri x ∈ [−15, 15], z ∈ [−10, 10] (30 × 20 m), muri alti 3,5 m e spessi 0,5 m; terreno 40 × 30 m perché la mappa di raggiungibilità possa provare che fuori non si arriva.

| Elemento | Dove | Note |
|---|---|---|
| Ronda ovest-est (`RoundWestEast`, guardia `GuardWestEast`) | (−10, −2,5) → (10, −2,5) → (10, 2,5) → (−10, 2,5) | Quattro `Marker3D`; la guardia parte dal primo punto |
| Ronda nord-sud (`RoundNorthSouth`, guardia `GuardNorthSouth`) | (−2,5, −7) → (−2,5, 7) → (2,5, 7) → (2,5, −7) | Incrocia l'altra in quattro punti attorno al centro, entro ±2,5 m |
| Cancello (`World/Gate`) | muro est, x = 15,2, z ∈ [−1,5, 1,5], alto 3 m | Chiuso: è un corpo statico, il perimetro resta chiuso |
| Posto della sentinella (`SentryPost`, guardia `Sentry`) | (13,3, 0), rivolta a ovest | Per ora `Watchman` con il flag d'istanza `Sentry = true` e nessuna ronda (vedi Dubbi) |
| Nascondiglio 1 · casse (`World/Crates`) | (−9, 6,5), 2,6 × 1,4 × 1,4 m | Lato sud-ovest nell'ombra della luna; paglia a nord, sulla via d'accesso |
| Nascondiglio 2 · vicolo cieco | x ∈ [−15, −12,75], z ∈ [−10, −3,25]; muro `World/AlleyWall` a x = −12,5 | Largo 2,25 m, chiuso a nord dal muro di cinta; il giocatore parte in fondo, a (−13,75, −8,5) |
| Torcia del cancello (`TorchGate`) | (14,7, 2,4, −2,2), raggio 6, energia 1,8 | Illumina cancello e sentinella (negligente «in piedi nella luce del cancello» al passo 4) |
| Torcia nord (`TorchNorth`) | (0, 2,7, −9,7), raggio 7, energia 2,2 | Illumina l'estremo nord della ronda nord-sud |
| Luna | stessa trasformazione ed energia del prologo | Ombre verso sud-ovest: fascia d'ombra lungo il muro nord, vicolo buio |
| Paglia (`Surfaces/Straw`) | centro (−9, 4,4), 5 × 2,6 m | Davanti alle casse |
| Ghiaia (`Surfaces/GravelGate`, `GravelCentre`) | (13,5, 0) 3 × 6 m; (0, 0) 4 × 4 m | Davanti al cancello e all'incrocio delle ronde |
| Nascondigli noti alle guardie (`SearchPoints`) | `CratesWest` (−10,8, 6,5), `CratesEast` (−7,2, 6,5), `AlleyMouth` (−13,75, −3,6), `AlleyDeep` (−13,75, −9), `Gate` (12,5, 1,5) | Condivisi dalle tre guardie |

Area calpestabile misurata dalla mappa di raggiungibilità: **594,3 m²** (attesa nello scenario 594 ± 15, come la tolleranza del prologo).

### Scenario `group_yard_loads` (CR-034, CR-021)

Seme `ScenarioContext.DefaultSeed`. Controlla: la scena si carica ed è un `GroupYard`; due guardie in ronda e una al posto; ronde di quattro punti e nascondigli noti; dopo 3 s le due guardie sono in `Patrol` e hanno camminato almeno 1 m (3,7 e 4,5 m); la sentinella è al posto (0,00 m); nessun allarme con il giocatore nel vicolo; area calpestabile come da progetto; fondo del vicolo, retro delle casse, fronte del cancello e centro raggiungibili; ogni punto di ronda e nascondiglio sul terreno; nessuna via a nord, sud, ovest e oltre il cancello. La mappa si salva in `verify-report/group_yard_reachability.png`.

Esito: **20 controlli su 20**, nessuna riga `ERROR` o `WARNING` nel log. Con `--negative` (guardie congelate, cancello rimosso prima della mappa) fallisce come deve: **7 controlli rossi** (le due partenze in ronda, l'area, 1145,8 m², e le quattro «nessuna via»).

Test unitari e d'architettura: 292 verdi; `ArchitectureTests` verde (lo script sta in `dev/`, namespace `ThePaleStitch.Dev`, nessun riferimento a `levels/`). Build con `-warnaserror`: 0 avvisi. `verify` completo non lanciato in questa fase (PC occupato dall'altro Team Leader).

## Fase B · Misure del «prima» (ORDINE §3)

Misurate sulla punta del task `origin/task/m1.7-due-guardie-e-sentinella`, commit `59f1798` (05fb239 più il turno del PC), nel worktree di `qualita`, con il PC libero (turno registrato alle 13:09; l'altro Team Leader aveva chiuso alle 12:54). Una sola sessione di Godot alla volta.

### `verify` completo

| Passo | Esito |
|---|---|
| 1 · Build con avvisi come errori | OK, 0 avvisi |
| 2 · Test unitari e d'architettura | 292 verdi, 0 rossi |
| 3 · Importazione | OK |
| 4 · Scenari | 162 controlli verdi, 0 rossi; partite di riferimento identiche (4 × 10 partite) |
| Righe `ERROR`/`WARNING` | 0; avviso noto di Jolt (Godot #110724): **0** occorrenze |
| Esito | **VERIFY GREEN** |
| Durata | 7 min 29 s (13:09:32 → 13:17:01) |

### Banco del prologo a 50 semi

`--scenario=playability --runs=50`, 13:17:16 → 13:50:08 (32 min 52 s). 17 controlli verdi, 0 rossi; una sola riga di log, l'avviso noto di Jolt (1 occorrenza, tollerato come nel `verify`). Partite di riferimento identiche seme per seme su 50 semi (riferimento e tre negligenti).

| Percorso | Esito | Chiusura di M1.6 |
|---|---|---|
| Riferimento (normale, 0) | **46/50 (92 %)**, tempo medio di riuscita **55,8 s** | 46/50, 55,8 s · coincide |
| Negligente in piedi | 0/50 | 0/50 · coincide |
| Negligente che cammina | 0/50 | 0/50 · coincide |
| Negligente sotto la torcia | 0/50 | 0/50 · coincide |
| Indugio 0 / 90 / 180 / 270 s | 92 % / 96 % / 82 % / 54 % | |
| Indugio 180 s: principiante, 0 / difficile, 0 / difficile, 1 | 98 % / 0 % / 0 % (difficile, 1: 50 tempi scaduti) | |
| Riferimento: principiante 0 / difficile 0 / difficile 1 | 94 % (56,6 s) / 92 % (55,4 s) / 92 % (53,0 s) | |
| Negligenti a principiante, 0 | 0/50, 0/50, 0/50 | |

I quattro fallimenti del riferimento: semi 127704 e 333598 (riconosciuto verso la serratura), 262327 (sagoma, lasciandolo passare dalle casse), 270246 (torso illuminato da lontano, verso le casse).

## Numeri introdotti o cambiati

Nessun numero di gameplay: gli archetipi non cambiano. I numeri nuovi sono la disposizione del cortile (tabella sopra, nella scena) e le costanti dello scenario in `GroupScenarios.cs` (area attesa 594 m² ± 15, misurata; 3 s di attesa, 1 m di cammino minimo, 0,5 m di scarto dal posto). Il ritardo di 4 s prima del riavvio dopo l'allarme è copiato dal prologo.

## Righe proposte per il Changelog

### Aggiunto
- Cortile di prova `dev/scenes/GroupYard.tscn` (30 × 20 m, chiuso da muri): due ronde che si incrociano al centro, cancello con il posto della sentinella, casse e vicolo cieco, due torce e la luna, paglia e ghiaia; lo script `dev/GroupYard.cs` gli dà seme, mesh di navigazione e fine del tentativo all'allarme (CR-034).
- Scenario `group_yard_loads`: il cortile si carica, le guardie partono in ronda, la sentinella resta al posto e il perimetro è chiuso secondo la mappa di raggiungibilità (CR-034, CR-021).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Sentinella provvisoria.** Al posto c'è un `Watchman` con il flag d'istanza `Sentry = true` (nessun `PatrolPath`). Al passo 2 `gameplay-ia` lo passerà a `sentry.tres`: andrà cambiato l'`Archetype` dell'istanza `Sentry` nella scena (oggi eredita `watchman.tres` da `Watchman.tscn`) e, se il campo `Post` dell'archetipo basta, tolto il flag. La scena è nel perimetro di `qualita`: il passo 2 dovrà toccarla o lasciarlo al passo 4.
- **Incroci delle ronde.** Le ronde si incrociano davvero: due guardie possono trovarsi a urtarsi all'incrocio (corpi da 0,35 m). In 3 s non succede; il comportamento su una ronda intera si vedrà con gli scenari e il banco del passo 4, che possono ritoccare la disposizione una volta (ORDINE §8).
- **Luce del cortile non misurata.** Le zone d'ombra (vicolo, lato sud-ovest delle casse) sono dedotte dalla direzione della luna e dai raggi delle torce, non misurate col sensore di luce: le verificherà il banco del passo 4.
- **Il giocatore parte nel vicolo**, che è anche un nascondiglio perlustrato: va bene per il fumo; il percorso di riferimento del passo 4 può spostarlo.
- **`verify-report/` dentro `thepalestitch_project/`.** Lanciando lo scenario con `--path thepalestitch_project` e `--report=verify-report`, il rapporto finisce in `thepalestitch_project/verify-report/`; è ignorato da git, nessun effetto.
