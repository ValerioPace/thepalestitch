# Briefing M1.8 · passo 9 · qualita

| | |
|---|---|
| Branch | `sub/m1.8/qualita-9` · ultimo commit: vedi rapporto del Team Leader |
| Base | `sub/m1.8/kit-di-livello-8` · `bd24c50` (nata dal task `1101d00`, passi 1–7 uniti e verificati) |
| Passo dell'ordine | 9 · Misure del «dopo», partite Windows se cambiate; verifica indipendente del passo 8 e verifica finale del task |
| Build e test | in corso |
| Verifica di `qualita` | in corso |

## Che cosa ho fatto

Revisione indipendente del passo 8 (FIX-007), A7 e A8, `verify` completo, banco a 50 semi sui quattro percorsi, partite Windows. Non ho scritto in `turni/` né in `PC.md` (turno aperto dal Team Leader alle 14:20).

| File | Modifica |
|---|---|
| `docs/tasks/M1.8/sub/qualita-9.md` | Questo briefing |

## Fase 1 · Revisione del passo 8 (diff `1101d00..bd24c50`)

| Controllo | Esito | Prova |
|---|---|---|
| Perimetro §5 | **verificato** | 10 file: `shared/level_kit/LockInteraction.cs`, `AmbientNoiseSource.cs`, `levels/prologue/PrologueLevel.cs`, `thepalestitch_prologue.tscn` (2 righe), `dev/scenes/KitSmoke.tscn` (2 righe), `dev/LevelKitScenarios.cs`, `dev/Scenarios.cs` (solo il blocco `// M1.8`: una riga tolta, due aggiunte), Guida, Architettura, briefing. Nessun file in `shared/senses/`, `shared/actors/`, `shared/core/`, `shared/rules/`, `dev/PlayabilityBench.cs`, `dev/golden/` (grep sui nomi del diff: vuoto) |
| `NoiseBus` invariato | **verificato** | nessun file di `shared/senses/` nel diff |
| Serratura e campana in `_PhysicsProcess` | **verificato** | `_Process` → `_PhysicsProcess` in entrambi; nessun `_Process` né `SetProcess(` rimasto in `shared/level_kit/` (salvo il disegno di `PointSetNode`, solo editor, del passo 2) né in `levels/`; `PrologueLevel.EndMatch` usa `SetPhysicsProcess(false)`; nessun `SetProcess(` sui due componenti in `dev/*.cs` |
| Priorità fisiche −2/−1 nelle scene | **verificato** | prologo: `Bell` `process_physics_priority = -2`, `MerchantDoor` `-1`; `KitSmoke`: `Bell` −2, `Lock` −1; nessun `process_priority` rimasto nelle scene di `levels/` e `dev/scenes/`. Scenario `prologue_is_wired_with_the_kit` controlla anche campana < serratura < giocatore e guardia |
| `IsActionJustPressed` nel passo fisico | **plausibile** | In Godot 4 `Input` registra per ogni azione sia il frame disegnato sia il passo fisico della pressione e `is_action_just_pressed` confronta con il contatore fisico quando `Engine.IsInPhysicsFrame()` è vero: una pressione tra due passi vale per il passo successivo, una volta. Il limite residuo dichiarato (pressione più corta di un passo fisico, < 16,7 ms) è reale ma non raggiungibile con una tastiera; gli scenari che annullano con `Tap(move_back)` (`sneak_is_a_toggle`, `prologue_is_wired_with_the_kit`) sono la prova automatica |
| G8 (allocazioni per tick, casualità) | **verificato** | i due `_PhysicsProcess` sono gli stessi corpi di prima, senza allocazioni nuove; nessuna casualità introdotta |
| Scenari nuovi possono fallire | **verificato** (lettura) | `noises_are_emitted_in_physics` richiede `outside == 0` e `Tool` dentro > 0 (sulla base `1101d00` darebbe 9 fuori); `lock_time_is_fps_independent` richiede tick == passi attesi e tutti nel passo fisico (con `_Process` a 144 Hz sarebbero 216 tick fuori) |
