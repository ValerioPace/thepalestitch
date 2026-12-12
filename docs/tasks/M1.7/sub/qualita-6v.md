# Briefing M1.7 · passo 6v · qualita (verifica indipendente finale)

| | |
|---|---|
| Branch | `sub/m1.7/qualita-6v` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `fe44df4` (passi 1–5 uniti, merge S-5 `3a4b725`) |
| Passo dell'ordine | Verifica indipendente finale contro A1–A11 (ORDINE §6; CLAUDE.md §5.2, §5.4) |
| Build e test | 0 avvisi · 372 test verdi |
| Verifica di `qualita` | **VERIFY RED** due volte su due: crash fatale di Godot .NET nello scenario `motion_is_smooth_at_144hz`, introdotto da `a918a8d` (passo 3). Banchi, carico e secondo `verify` non fatti, per ordine del Team Leader |

## Che cosa ho fatto

Verifica indipendente del task integrato: due `verify` completi, analisi del rosso, poi (sezioni seguenti) banchi a 50 semi, scenario di carico e revisione dei criteri. Nessun file di codice o di partite modificato.

| File | Modifica |
|---|---|
| `docs/tasks/M1.7/sub/qualita-6v.md` | Questo briefing |

## `verify` completo (A1, A9)

| Giro | Orario | Build | Test | Importazione | Scenari | Jolt | Esito |
|---|---|---|---|---|---|---|---|
| 1 | 18:08:44 → 18:08:55 (11 s) | OK, 0 avvisi | 372 / 0 | OK (prima importazione del worktree) | **crash** al 11° scenario, `motion_is_smooth_at_144hz`; 10 scenari prima tutti verdi | 0 | **RED** |
| 2 (rilancio) | 18:09:33 → 18:09:43 (10 s) | OK, 0 avvisi | 372 / 0 | OK | **crash** allo stesso punto | 0 | **RED** |

Righe del log, giro 1:

```
--- scenario motion_is_smooth_at_144hz
ERROR: FATAL: Condition "gchandle.is_released()" is true.
   at: mono_object_disposed_baseref (modules/mono/csharp_script.cpp:1788)
   [0] void Godot.GodotObject.Dispose(bool)  [1] Godot.GodotObject.Finalize()  [2] System.GC.RunFinalizers()
Fatal error. 0xC000001D
```

Giro 2: stesse righe, più `ERROR: System.InvalidOperationException: Watchman: an actor needs an Archetype.` da `Actor._Ready()` (`Actor.cs:63`), cioè una guardia del prologo ricaricato che entra nell'albero con `Archetype` nullo. Il processo termina con «Illegal instruction»: gli scenari dopo l'11° non girano, quindi il `verify` **non** arriva alle partite di riferimento del prologo né del cortile.

### Analisi del rosso (riproduzione)

- **Stabile**: 5 crash su 5 sulla punta del task (`verify` × 2, più tre giri del solo runner senza filtro, `ScenarioRunner.tscn` senza `--scenario`, interrotto dopo 45–60 s): sempre in `motion_is_smooth_at_144hz`, dopo `scene_requests_are_not_lost`.
- **Lo scenario da solo è verde** (`--scenario=motion_is_smooth_at_144hz`: 1/1). Con un filtro più stretto che prende anche `scene_requests_are_not_lost` subito prima (`--scenario=t_`) non si riproduce. Dipende dalla sequenza completa, cioè dal momento in cui il GC esegue i finalizzatori.
- **Commit che lo introduce: `a918a8d`** «feat(M1.7): grida e rete d'allarme (CR-034)», passo 3 (`gameplay-ia-3`). Giro del solo runner (build, importazione, 45 s) sui commit del task:

  | Commit | Esito |
  |---|---|
  | `59f1798` (base del passo 1, `verify` verde di `qualita-1`) | nessun crash, arriva a `playability_dawdling` |
  | `ca79315` (passo 2 unito) | nessun crash, arriva a `playability_dawdling` |
  | `2ee9ef9` (passo 3, primo commit: fazione, grido, `GroupRules`) | nessun crash, arriva a `playability_dawdling` |
  | `a918a8d` (passo 3: `AlertNetwork`, `AlliesComponent`, nodo `Allies` in `Watchman.tscn`) | **crash** in `motion_is_smooth_at_144hz` |
  | `38059ac` (passo 3 unito) | **crash**, stesso punto |
  | `fe44df4` (punta) | **crash**, stesso punto |

  Le righe `ERROR: BUG: Unreferenced static string…` nei giri senza crash vengono dall'interruzione forzata a 45 s, non dal gioco.
- **Non dipende dalla presenza del nodo `Allies`**: togliendo (solo in locale, non committato, poi ripristinato) le tre righe del nodo da `Watchman.tscn` sulla punta, il crash resta identico. Il nesso con `a918a8d` è quindi nel codice del commit (C# di `Actor`, `PerceptionComponent`, `WatchBrain`, `WatchStates`, `AlertNetwork`) o solo nello spostamento dei tempi del GC; non ho cercato oltre (non correggo il codice che verifico).
- Dal passo 3 in poi nessuno aveva lanciato un `verify` completo né la sequenza intera degli scenari (D-37: solo controlli rapidi per scenario), per questo il difetto emerge solo ora.

**Come riprodurlo:** sulla punta `fe44df4`, `dotnet build`, importazione, poi
`Godot_console --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=verify-report`
(senza `--scenario`): crash in circa 2 s di gioco, all'11° scenario.

**Dettagli per la diagnosi.**
- In nessuno dei sei log con il crash c'è una riga `WARNING` o `ERROR` **prima** del crash: i 10 scenari precedenti sono puliti; il primo `ERROR` è sempre il `FATAL` del finalizzatore, subito dopo `[run] seed 20261128` di `motion_is_smooth_at_144hz`, cioè al caricamento del prologo.
- Il backtrace del finalizzatore non nomina un tipo del gioco: `GodotObject.Finalize → Dispose(bool) → godotsharp_internal_refcounted_disposed`, quindi è il wrapper C# di un **`RefCounted`** (una risorsa, per esempio), il cui handle era già rilasciato.
- Subito dopo, in 5 log su 6, il `Watchman` del prologo ricaricato ha `Archetype == null` in `Actor._Ready` (`Actor.cs:63`): la risorsa esportata dell'archetipo (un `RefCounted` C#) letta come nulla. Nel giro senza il nodo `Allies` seguono anche due `NullReferenceException` in `Actor._PhysicsProcess` (`Actor.cs:95`, `Brain.Tick`), conseguenza del `_Ready` interrotto.
- Il giro 1 (prima importazione del worktree) mostra solo il `FATAL`, senza la riga dell'archetipo: il processo è morto prima.

### Scenari uno per uno (diagnostica, sulla punta `fe44df4`)

Per sapere se il resto è verde ho lanciato ogni scenario della lista `All` da solo (`--scenario=<nome>`), dalle 18:15:52. **Interrotto alle 18:19:11 su richiesta del Team Leader** (PC libero per l'indagine), durante `playability_dawdling`. Fino a lì:

| Scenari | Esito |
|---|---|
| I 21 scenari da `scenes_load` a `hud_follows_game_events`, compreso `motion_is_smooth_at_144hz` (1/1) | tutti verdi, nessuna riga `ERROR`/`WARNING`, Jolt 0 |
| `playability_reference` (10 semi; il filtro prende anche `group_playability_reference`) | 4/4 controlli, **partite identiche** seme per seme per il prologo e per il cortile («identical» su entrambe), 36 s |
| `playability_careless_standing`, `_walking`, `_torch` (10 semi) | 2/2 ciascuno, **partite identiche**, nessuna riga `ERROR`/`WARNING` |

Non arrivati: `playability_dawdling`, `playability_by_difficulty`, scenari dell'allerta e del cortile, banchi dei negligenti del cortile, `load_twelve_actors`.

## Misure non fatte

Per ordine del Team Leader (18:19) non ho avviato: banco del prologo e del cortile a 50 semi (A3, A8), scenario di carico (A10), secondo `verify` verde (A9). Si rifanno sulla punta corretta.

## Revisione del codice (senza Godot)

- **Perimetro**: `git diff --stat 05fb239 fe44df4` sui percorsi vietati (`shared/senses/`, `shared/core/`, `shared/level_kit/`, `levels/`, `shared/player/`, `shared/ui/`, `frontend/`, `project.godot`, `localization/`, `dev/PlayabilityBench.cs`, `dev/golden/linux/`, partite del prologo): **vuoto**. In `dev/golden/` solo i tre `windows/group_*.json` nuovi. I documenti di governo cambiati (`CLAUDE.md`, `.claude/agents/qualita.md`, Piano, Roadmap, …) vengono tutti dal merge S-5 `3a4b725`. `dev/Scenarios.cs`: solo le 12 righe del blocco `// M1.7`.
- **A7**: nessuna classe nuova che estende `Brain` o `Actor` (le sole sottoclassi restano `WatchBrain : Brain` e `Watchman : Actor`); classi nuove in `shared/actors/`: `AlertNetwork` (statica) e `AlliesComponent : Node`; la sentinella differisce solo in `sentry.tres`, `sentry_senses.tres`, `sentry_gaze.tres`; `ArchetypeTests.The_sentry_has_no_class_of_its_own` verde.
- **A11**: `GroupArchitectureTests` (nessun `Player…`, `IPerceivable`, `Perceivables`, `Target`; nessun `Random`/`RunSeed`/`GD.Rand…` in `AlertNetwork`, `AlliesComponent`, `GroupRules`) e `ArchitectureTests` verdi nei 372 test.
- **G4/G8**: nessun `_PhysicsProcess` nei componenti (l'unico resta `Actor`); nessuna casualità nei file cambiati di `shared/`; letterali numerici nuovi solo valori di enum, limiti di validazione (`ShoutRadius` fra 1 e 60) e contatori.
- **Minore**: `DebugOverlay._shouts` (dizionario per `Watchman`) si svuota solo quando si spegne F3; con F3 acceso tra un caricamento di scena e l'altro tiene i riferimenti alle guardie della scena liberata. Solo strumento di `dev/`, nessun effetto sulle partite; da notare per la diagnosi del crash, anche se `debug_overlay_toggles` spegne il pannello prima di finire.
- **Documentazione**: Architettura §13.3, §13.4, §13.5, §13.7 e Guida §22.0, §22.9, §29.5 descrivono il codice com'è.

## Righe proposte per il Changelog

Nessuna: è una verifica.

## Dubbi, scelte lasciate aperte, rischi

- Non so dire se il difetto sia del codice di `a918a8d` o un difetto del motore (finalizzatori di Godot .NET) che il commit si limita a far emergere spostando i tempi del GC: il commit non introduce `RefCounted` evidenti nel percorso del prologo con una guardia sola, e il crash resta anche senza il nodo `Allies`. Va indagato da chi corregge.
- Il passo 3 e quelli seguenti sono stati accettati con i soli controlli rapidi (D-37 §5.1), che lanciano gli scenari uno per uno: un difetto che si vede solo nella sequenza completa sfugge al controllo rapido. Proposta per il PM: nel controllo rapido, almeno una volta per task, il runner senza filtro fino al primo scenario del banco (circa 20 s).
- Per fermare il giro ho usato `taskkill /IM` sul nome dell'eseguibile di Godot: ha terminato un solo processo (PID 10984), quello del mio giro. Se in quel momento ci fosse stato un altro Godot, l'avrei chiuso anch'esso: segnalo l'uso, che non va ripetuto.
