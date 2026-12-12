# Briefing M1.7 · passo 6v · qualita (verifica indipendente finale)

| | |
|---|---|
| Branch | `sub/m1.7/qualita-6v` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `fe44df4` (passi 1–5 uniti, merge S-5 `3a4b725`) |
| Passo dell'ordine | Verifica indipendente finale contro A1–A11 (ORDINE §6; CLAUDE.md §5.2, §5.4) |
| Build e test | 0 avvisi · 372 test verdi |
| Verifica di `qualita` | **VERIFY RED** due volte su due: crash fatale di Godot .NET nello scenario `motion_is_smooth_at_144hz` (salvataggio intermedio: banchi, carico e tabella dei criteri seguono) |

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
