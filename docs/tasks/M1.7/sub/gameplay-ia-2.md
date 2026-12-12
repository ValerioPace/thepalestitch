# Briefing M1.7 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.7/gameplay-ia-2` · ultimo commit: quello di questo briefing (la punta del branch) |
| Base | `task/m1.7-due-guardie-e-sentinella` @ `577f7f3` (passo 1 unito) |
| Passo dell'ordine | 2 · Sentinella solo-dati (§4.2, scelta S1) |
| Build e test | 0 avvisi · 325 test unitari verdi (nel worktree) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

La sentinella è un archetipo, non una classe: `ArchetypeDef` riceve il modo di presidiare (`Duty`: `Patrol` o `Post`) e il flag della lanterna (`CarriesLantern`); `WatchBrain` decide «resta al posto» da `KeepsPost` (archetipo `Post` oppure flag dell'istanza `Watchman.Sentry`, che vince se è vero). Nuovi `sentry.tres`, `sentry_senses.tres`, `sentry_gaze.tres`; l'allerta riusa `watch_awareness.tres`. La guardia del prologo dichiara `Patrol` e porta la lanterna: comportamento identico.

| File | Modifica |
|---|---|
| `shared/actors/archetypes/ArchetypeDef.cs` | Campi `Duty` (enum `GuardDuty`: `Unset` = 0, `Patrol` = 1, `Post` = 2) e `CarriesLantern`; validazione: `Duty` deve essere `Patrol` o `Post`, senza lanterna `LanternRaise` deve essere 0 |
| `shared/actors/brain/WatchBrain.cs` | `KeepsPost` (pubblico) al posto di `Post.Sentry`; `Hunts` lo usa |
| `shared/actors/brain/WatchStates.cs` | `PatrolState.Tick` legge `Brain.KeepsPost` |
| `shared/actors/Watchman.cs` | Doc del flag `Sentry` (forzatura); vista in sola lettura `KeepsPost` per scenari e overlay |
| `shared/actors/components/LightCarrierComponent.cs` | Con `CarriesLantern = false` nasconde la lanterna all'`Attach` (il `LightSensor` salta le luci non visibili) |
| `shared/actors/archetypes/watchman.tres` | `Duty = 1`, `CarriesLantern = true` |
| `shared/actors/archetypes/sentry.tres`, `sentry_senses.tres`, `sentry_gaze.tres` | Nuovi |
| `tests/.../ArchetypeTests.cs` | Tabella della sentinella, modo e lanterna della guardia, «nessuna classe Sentry» |
| `dev/PerceptionScenarios.cs` | Solo `ArchetypesAreValid`: un controllo in più, `sentry.tres` è un archetipo `Post` (lo scenario valida già ogni `.tres` della cartella) |
| `docs/tech/ARCHITECTURE.md` | §13.4 (niente `SentryBrain`: `KeepsPost`), §13.5 (`Duty`, `CarriesLantern`) |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.0 (riga della sentinella nella tabella, variante come archetipo), §22.1 |

Nessuna classe nuova che estende `Brain` o `Actor`; `Decide` non cambia. Nessun cambiamento all'ordine di `Brain.Tick`, nessuna estrazione casuale, nessun raycast, nessuna allocazione per tick.

## Numeri introdotti o cambiati

Tabella della sentinella. Dove manca «approvato» il valore è copiato dalla guardia (`watch_*.tres`, `watchman.tres`), perché l'ordine non lo fissa.

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `sentry.tres` | `Duty` | 2 (`Post`) | Approvato (S1) |
| `sentry_senses.tres` | `ViewRange` | 24 m | Approvato: cono focale 24 m |
| `sentry_senses.tres` | `ViewHalfAngleDegrees` | 30° | Approvato: cono di 60° in tutto (il campo è la semiapertura; la guardia ha 38°, cioè 76°: «più stretto») |
| `sentry_senses.tres` | `PeripheralRange` | 5 m | Approvato |
| `sentry_senses.tres` | `PeripheralHalfAngleDegrees` | 70° | Approvato: ±70° |
| `sentry_senses.tres` | `RecognizeRange`, `MovementCatchesEye`, `BumpDistance` | 10 m, 0,6 m/s, 1,3 m | Come la guardia |
| `sentry_gaze.tres` | `GlanceMean` | 7 s | Approvato: sguardi in media ogni 7 s da calma |
| `sentry_gaze.tres` | `HidingGlanceShare` | 0,7 | Approvato: 70 % verso i nascondigli |
| `sentry_gaze.tres` | `ReactionTime`, `SnapTurnSpeed`, `LookHold`, `HearingHoldScale`, `GlanceHold` | 0,6 s, 9 rad/s, 1,5 s, 0,5, 1,2 s | Come la guardia (D-06 invariato) |
| `sentry.tres` | `SearchRadius` | 8 m | Approvato: «perlustrazione entro 8 m dal posto» (vedi dubbi) |
| `sentry.tres` | `CarriesLantern` | false | Approvato: nessuna lanterna (campo nuovo) |
| `sentry.tres` | `LanternRaise` | 0 | Conseguenza: senza lanterna non c'è nulla da alzare (validato) |
| `sentry.tres` | velocità, soste, `LookAroundTime`, `SearchAt`, `SearchPointsMax`, `SearchSweep`, `SearchForgetRate`, `ExtraStopRadius`, `TurnSmoothing`, `RetargetDistance`, `LanternSmoothing` | come `watchman.tres` | Come la guardia; `ExtraStopRadius` e `WaitAtPoint` non hanno effetto al posto |
| `sentry.tres` | `Awareness` | `watch_awareness.tres` | Ordine: l'allerta può riusarla |
| `watchman.tres` | `Duty` | 1 (`Patrol`) | Ordine: la guardia dichiara `Patrol` |
| `watchman.tres` | `CarriesLantern` | true | Comportamento di oggi |

## Test e scenari

- `ArchetypeTests`: `Sentry_senses_are_the_documented_ones`, `Sentry_gaze_is_the_documented_one`, `Sentry_conduct_is_the_documented_one`, `The_sentry_carries_no_lantern`, `The_sentry_gathers_its_profiles_and_the_watch_awareness`, `The_sentry_has_no_class_of_its_own` (nessuna `class …Sentry…` in `shared/actors/`), `The_watchman_walks_his_round`, `The_watchman_carries_his_lantern`. 293 → 325 test, tutti verdi.
- Build `-warnaserror`: 0 avvisi, 0 errori.
- Scenari brevi nel worktree (dopo la prima importazione):
  - `archetypes_are_valid`: 10/10 (`sentry.tres` e `watchman.tres` validi, `sentry.tres` è `Post`);
  - `group_yard_loads`: 20/20;
  - `playability_reference --runs=5`: 5/5, **5 partite identiche** alle partite di riferimento;
  - `playability_careless_walking --runs=5`: 0/5, **5 partite identiche**.
- `verify` completo e banchi a 50 semi non lanciati (PC condiviso): li fa `qualita`.

## Righe proposte per il Changelog

### Aggiunto
- Sentinella solo con dati (CR-036, M1.7 S1): `sentry.tres` con `sentry_senses.tres` e `sentry_gaze.tres` (cono focale 24 m e 60°, periferia 5 m e ±70°, sguardi ogni 7 s con il 70 % verso i nascondigli, perlustrazione entro 8 m, nessuna lanterna); stesso `WatchBrain` e stessa scena della guardia.
- `ArchetypeDef.Duty` (`Patrol` / `Post`) e `ArchetypeDef.CarriesLantern`, validati all'avvio e nello scenario `archetypes_are_valid` (CR-036).

### Modificato
- `WatchBrain` sceglie fra ronda e posto con il modo dell'archetipo (`KeepsPost`); il flag `Watchman.Sentry` resta come forzatura degli scenari e vince se è vero. Nessun `SentryBrain` (Architettura §13.4).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **«Perlustrazione entro 8 m dal posto» → `SearchRadius = 8`.** Il campo esistente più vicino. Semantica effettiva: la perlustrazione sceglie i nascondigli entro 8 m **dal punto dell'indagine**, non dal posto; anche gli sguardi verso i nascondigli usano `SearchRadius` attorno a dove sta la sentinella, cioè attorno al posto. L'indagine invece va al punto d'interesse ovunque sia (come oggi con `Sentry = true`): la sentinella **può lasciare il posto per indagare** e poi ci torna. Un vincolo «mai oltre 8 m dal posto» richiederebbe un campo e un ramo nuovi negli stati (un guinzaglio): è una scelta di design, non l'ho fatta. Da decidere con il playtest del cortile.
2. **«Nessuna lanterna» → campo nuovo `CarriesLantern`.** `LanternRaise = 0` da solo avrebbe lasciato la luce accesa (la lanterna è un nodo di `Watchman.tscn`). Il componente nasconde il nodo: lo spegne per il `LightSensor` e per la vista. Modificato `LightCarrierComponent` (in `shared/actors/components/`, nel perimetro dell'agente ma non elencato fra i file del passo 2 nell'ordine). È un `bool`: l'editor, salvando `sentry.tres`, può togliere la riga `CarriesLantern = false` perché uguale al default; il valore effettivo resta falso e il test lo accetta. Per `Duty` invece ho evitato il problema con `Unset = 0`, che la validazione rifiuta.
3. **Lo scenario in `dev/`.** `archetypes_are_valid` valida già ogni `.tres` della cartella, quindi non c'era una lista da estendere: ho aggiunto un solo controllo (`sentry.tres` è un archetipo `Post`) in `dev/PerceptionScenarios.cs`.
4. **`.uid` dei nuovi `.tres`.** Come gli altri archetipi, i file non hanno `uid` nell'intestazione; l'importazione headless non l'ha aggiunto. Se l'editor lo aggiunge all'apertura, è un cambio da committare a parte.
5. La sentinella del cortile (`GroupYard.tscn`) usa ancora `watchman.tres` con `Sentry = true`: il collegamento a `sentry.tres` spetta a `qualita` al passo 4.
