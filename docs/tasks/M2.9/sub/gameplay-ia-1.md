# Briefing M2.9 · passo 1 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.9/gameplay-ia-1` · ultimo commit: quello di questo briefing (codice in `01a4755`) |
| Base | `task/m2.9-sensi-su-piu-piani` a `b9870ae` |
| Passo dell'ordine | 1 · Fascia verticale; contratto dello sguardo alzato; (S2) tappe per piano |
| Build e test | 0 avvisi · 505 test verdi (482 sulla base: +23) |
| Verifica di `qualita` | QUICK GREEN (`verify.sh --quick --scenarios=interior_playability_reference,archetypes_are_valid`, 26 controlli): partite di strada e interno identiche seme per seme (golden Linux); cortile identico seme per seme al confronto con la base (storie dei 30 semi uguali) |

Passo eseguito dal Team Leader in persona (sessione cloud senza strumento Agent), in un worktree separato da quello di verifica.

## Che cosa ho fatto

Vista, presenza e urto della guardia si limitano a una fascia di ±2 m attorno agli occhi (D-43), controllata prima del raggio; lo sguardo alzato è un contratto del componente che nessuno stato usa ancora. Arrivi e raggio della perlustrazione richiedono anche lo stesso piano (S2, 1,5 m). Sul piano nulla cambia.

| File | Modifica |
|---|---|
| `shared/actors/archetypes/SenseProfile.cs` | `VerticalBand` (gruppo «Vertical band»), nessun valore nel C#; `Check`: positivo |
| `watch_senses.tres`, `sentry_senses.tres` | `VerticalBand = 2.0` |
| `shared/actors/archetypes/ArchetypeDef.cs` | `StoreyTolerance` (gruppo «Search»), `Check`: positivo |
| `watchman.tres`, `sentry.tres` | `StoreyTolerance = 1.5` |
| `shared/rules/PerceptionRules.cs` | `InBand(dy, below, above)` |
| `shared/rules/ReconRules.cs` | `SameStorey(dy, tolerance)` |
| `shared/actors/components/PerceptionComponent.cs` | Fascia in `Sense` (punti del corpo prima del raggio; presenza con la testa, urto con il petto) e in `SeesInFocus`; `RaiseGaze(above)`, `LowerGaze()`, `GazeRaised`, `BandAbove`, `BandBelow`, `InBand(point)` |
| `shared/actors/brain/WatchStates.cs` | `OnMyStorey` in `SweepAt`, posto della sentinella, punto della ronda, indagine; `SearchState.Plan` prende solo i nascondigli sul piano del punto |
| `PerceptionRulesTests`, `ReconRulesTests`, `ArchetypeTests` | Bordi delle due regole; sul piano ogni punto del corpo è in fascia; valori nei `.tres`; `Check` pretende i due campi |
| Guida §22.0, §22.2, §22.6; Architettura §13.3, §13.6 | La fascia con l'esempio numerico, lo sguardo alzato, le tappe per piano |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `watch_senses.tres`, `sentry_senses.tres` | `VerticalBand` | 2,0 m | D-43, ordine §4.1, S4 |
| `watchman.tres`, `sentry.tres` | `StoreyTolerance` | 1,5 m | S2, S4: metà del piano di 3 m (D-24) |

## Test e scenari

+23 casi: `The_band_holds_its_edges` (8), `A_raised_gaze_widens_only_the_upper_edge`, `On_one_floor_every_body_point_is_in_the_band` (la prova per costruzione delle partite identiche), `Same_storey_within_the_tolerance` (7), `VerticalBand`/`StoreyTolerance` nelle tabelle di `ArchetypeTests` (4), `The_validation_requires_the_storey_numbers` (2). Gli scenari `floor_*` sono del passo 2.

## Righe proposte per il Changelog

### Aggiunto
- Fascia verticale dei sensi (M2.9, D-43, G-1): vista, presenza e urto della guardia arrivano solo entro `VerticalBand` (±2 m) attorno agli occhi; chi sta sul ballatoio sopra una guardia non è visto né «sentito». L'udito resta in 3D.
- Contratto dello sguardo alzato (M2.9, D-43): `PerceptionComponent.RaiseGaze`/`LowerGaze`, per la lanterna alzata verso i tetti di M2.7; nessuno stato lo usa ancora.

### Modificato
- Tappe per piano (M2.9, S2): la guardia arriva a un punto di ronda, a un nascondiglio o al punto d'interesse solo se è anche sul suo piano (`StoreyTolerance` 1,5 m); la perlustrazione prende solo i nascondigli sul piano dell'indizio.

## Dubbi, scelte lasciate aperte, rischi

- **Ginocchia sul bordo del vano.** Con calpestio a 3 m le ginocchia di chi sta sul ballatoio sono a +1,83 m dagli occhi di una guardia sotto: dentro la fascia di 2 m. Si vedono solo se la linea passa dal vano (giocatore sul bordo): un arto, mai il busto. È D-43 così come scritta; lo segnalo al PM per il playtest.
- **Meta irraggiungibile su un altro piano.** Con S2 una guardia che indaga un rumore su un piano senza percorso (un tetto senza scala, M2.7) non «arriva» più stando sotto: cammina fino alla fine del percorso e resta lì finché il sospetto non cambia stato. Oggi non succede (nessun livello ha piani senza navigazione); da considerare in M2.7.
- **Tappe della ronda estesa.** La scelta dei nascondigli vicini a un punto di ronda (`WatchBrain.PlanReconnaissance`, calcolata una volta) resta in pianta: `WatchBrain.cs` non è fra i file del passo. Arrivare alla tappa richiede comunque lo stesso piano (`SweepAt`).
