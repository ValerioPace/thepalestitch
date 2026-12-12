# Briefing M1.8 · passo 8 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-8` · codice `c0c5159`, scenari `3e96e6d`, documentazione e briefing nel commit successivo |
| Base | `1101d00` (punta di `task/m1.8-kit-di-livello`: passi 1–7 uniti e verificati, milestone con M1.6 chiuso) |
| Passo dell'ordine | 8 · FIX-007: serratura e campana nel passo fisico (§4.7, S4) — **cambio dei tempi dichiarato** |
| Build e test | 0 avvisi · 325 test verdi (nel worktree) |
| Verifica di `qualita` | da fare (passo 9: `verify`, banco a 50 semi, partite Windows rigenerate). Io ho lanciato solo scenari singoli |

## Che cosa ho fatto

`LockInteraction` e `AmbientNoiseSource` avanzano in `_PhysicsProcess` invece che in `_Process`: progresso, raschi e annullamento della serratura e inviluppo della campana vanno a 60 passi al secondo, qualunque sia la frequenza del monitor, e nessun rumore viene più emesso fuori dal passo fisico. `NoiseBus` non è toccato. L'ordine campana → serratura → resto della scena passa da `process_priority` a `process_physics_priority`.

| File | Modifica |
|---|---|
| `shared/level_kit/LockInteraction.cs` | `_Process` → `_PhysicsProcess`; commenti XML aggiornati (input nel passo fisico, priorità della sorgente d'ambiente) |
| `shared/level_kit/AmbientNoiseSource.cs` | `_Process` → `_PhysicsProcess`; commento (si ferma con `SetPhysicsProcess(false)`, priorità più bassa degli emettitori) |
| `levels/prologue/PrologueLevel.cs` | `EndMatch`: `_bell.SetPhysicsProcess(false)`; commento della classe |
| `levels/prologue/thepalestitch_prologue.tscn` | Due righe: `Bell` `process_priority = -2` → `process_physics_priority = -2`, `MerchantDoor` `-1` idem |
| `dev/scenes/KitSmoke.tscn` | Le stesse due righe su `Bell` e `Lock` |
| `dev/LevelKitScenarios.cs` | `noises_outside_physics_before` **trasformato** in `noises_are_emitted_in_physics` (stesse tre partite, ora con controlli che possono fallire); nuovo `lock_time_is_fps_independent`; in `prologue_is_wired_with_the_kit` il controllo delle priorità legge `ProcessPhysicsPriority` e confronta anche giocatore e guardia |
| `dev/Scenarios.cs` | Blocco `// M1.8`: riga della misura sostituita dai due scenari nuovi |
| `docs/tech/TECHNICAL_GUIDE.md` | §21.4 (una frase), nuova §21.7 «Il tempo fisico dei rumori»; §23.1 (priorità nella tabella), §23.3 riscritta come «ordine nel passo fisico», §23.4 (`SetPhysicsProcess`), §26.10 punto 5 |
| `docs/tech/ARCHITECTURE.md` | §7.3 (albero e paragrafo sulle priorità), §13.8 (regola dell'ordine) |

### Input: `IsActionJustPressed` dentro il passo fisico

Ho lasciato `Input.IsActionJustPressed(InputActions.MoveBack)`, ora chiamato in `_PhysicsProcess`. In Godot 4 lo stato «appena premuto» registra sia il numero del frame disegnato sia quello del passo fisico in cui arriva la pressione; la funzione, chiamata mentre `Engine.IsInPhysicsFrame()` è vero, confronta con il contatore dei passi fisici. Una pressione arrivata tra due passi (a 144 Hz può cadere in un frame senza passo) vale quindi per il passo successivo, **una volta sola** anche se tra un passo e l'altro passano più frame disegnati; è la forma del modello `CharacterBody3D` di Godot (salto in `_physics_process`). Alternative scartate: un *latch* in `_UnhandledInput` non vedrebbe `Input.ActionPress` usato da scenari e banco; il confronto manuale «premuto ora / non premuto prima» aggiunge stato senza vantaggi. Verificato a 144 Hz: `sneak_is_a_toggle` («leaving the lock restores creeping») e `prologue_is_wired_with_the_kit` («lines resume after giving up») annullano lo scasso con `Tap(move_back)` e sono verdi. Limite residuo, nel dubbi.

### Priorità nel passo fisico

`Bell` −2, `MerchantDoor` −1, il resto 0 (nessun autoload ha `_PhysicsProcess`: `GameState`, `SceneRouter`, `DebugOverlay`). In ogni passo: campana (maschera) → serratura (raschi, ascoltati subito con la maschera del passo) → a priorità 0 in ordine d'albero il giocatore (passi, stessa maschera), poi la guardia (`Actor._PhysicsProcess` → `Brain.Tick`, giudica i rumori del passo), poi `TutorialTrigger` (in fondo alla scena). È deterministico (priorità fissa + ordine d'albero) e riproduce la causalità di prima: allora campana e serratura giravano nel frame disegnato che precede il passo, quindi la guardia reagiva al raschio nel passo successivo e i passi vedevano la maschera già aggiornata. Non tocca `shared/actors/`: la guardia non cambia. `process_priority` tolto dai due nodi (non hanno più `_Process`; `Interactable` non ne ha).

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `Bell` (prologo, `KitSmoke`) | `process_physics_priority` | −2 (era `process_priority` −2) | Ordine del passo 6 trasferito al passo fisico |
| `MerchantDoor` (prologo), `Lock` (`KitSmoke`) | `process_physics_priority` | −1 (era `process_priority` −1) | idem |
| Serratura e campana | passo del tempo | 1/60 s (prima: un frame disegnato, 1/144 s a `--fixed-fps 144`) | FIX-007 |

Nessun numero di gioco (secondi, raggi, intervalli) cambiato.

**Misure:**

| Misura | Prima | Dopo |
|---|---|---|
| Rumori fuori dal passo fisico, 3 partite del percorso di riferimento (semi 1000, 8919, 16838) | **9** (tutti `Tool`), 133 dentro (`qualita-1`) | **0**, 142 dentro (di cui 9 `Tool`) |
| Esito e durata delle tre partite | riuscite, 51,8 / 56,1 / 58,1 s | riuscite, 51,8 / 56,1 / 58,1 s |
| Serratura di `KitSmoke` (`LockpickSeconds` 1,5 s) a `--fixed-fps 60` | — | 90 passi fisici, 90 tick di progresso, 90 frame disegnati |
| idem a `--fixed-fps 144` | (il vecchio `_Process` avrebbe fatto un tick per frame: 216) | 90 passi fisici, 90 tick di progresso, 216 frame disegnati |

## Test e scenari

- `noises_are_emitted_in_physics` (A7): tre partite del percorso di riferimento con un ascoltatore di `NoiseBus.Emitted`; controlli: le partite girano, la serratura ha rasciato dentro il passo fisico (`Tool` > 0, altrimenti lo zero non proverebbe nulla), **0** emissioni con `Engine.IsInPhysicsFrame()` falso. Sostituisce `noises_outside_physics_before` (dichiarato): sulla base `1101d00` darebbe 9 e fallirebbe. Dura circa 3 minuti.
- `lock_time_is_fps_independent` (A8): in `KitSmoke`, `interact` tenuto dall'inizio; conta i passi fisici da `Interact` a `Opened` e i tick di `Progress`. Entrambi devono valere i passi che `LockRules` richiede alla sola frequenza fisica (90 con 1,5 s) e ogni tick deve cadere nel passo fisico. Uno scenario non può cambiare FPS da dentro: **si lancia due volte**, `--fixed-fps 60` e `--fixed-fps 144`, e si confronta la nota (passi, tick, frame disegnati). Fatto da me: 90/90 a entrambe, frame disegnati 90 e 216. Il controllo che discrimina il codice vecchio è quello sui tick (a 144 sarebbero stati 216, tutti fuori dal passo): la durata in secondi era già scalata con `dt`, cambiavano la granularità e i raschi.
- `prologue_is_wired_with_the_kit`: controllo delle priorità ora su `ProcessPhysicsPriority`, campana < serratura < giocatore e guardia.
- Lanciati singolarmente a `--fixed-fps 144`, tutti verdi e senza righe `ERROR`/`WARNING`: `noises_are_emitted_in_physics` (3), `lock_time_is_fps_independent` (3, anche a 60), `prologue_is_wired_with_the_kit` (9), `kit_works_without_a_level_script` (5), `lock_hint_survives_bell` (3), `sneak_is_a_toggle` (7), `caught_then_quit_stays_in_menu` (1). Non lanciati (passo 9 di `qualita`): `verify` completo, `playability`, banco, golden.

## Righe proposte per il Changelog

### Aggiunto
- Scenari `noises_are_emitted_in_physics` (nessun rumore fuori dal passo fisico in tre partite del percorso di riferimento) e `lock_time_is_fps_independent` (la serratura dura gli stessi passi fisici a 60 e 144 Hz); sostituiscono la misura `noises_outside_physics_before` (FIX-007, M1.8).

### Modificato
- L'ordine campana → serratura nel prologo e in `KitSmoke` è dato dalla priorità del passo fisico (`process_physics_priority` −2 e −1) (FIX-007, M1.8).

### Corretto
- Serratura e campana avanzano nel passo fisico invece che a ogni frame disegnato: la durata dello scasso, i raschi e il mascheramento della campana non dipendono più dalla frequenza del monitor e nessun rumore viene emesso fuori dal passo fisico (prima 9 in tre partite di riferimento, ora 0). Partite di riferimento e banco a 50 semi invariati (riferimento 46/50, negligenti 0/50) (FIX-007, M1.8).

## Dubbi, scelte lasciate aperte, rischi

- **Partite di riferimento.** Le tre partite di misura hanno stessi esiti e stesse durate al decimo e lo stesso numero totale di rumori (142 = 133 + 9): è possibile che le partite cambino poco o per nulla. Lo stabilisce `qualita` nel passo 9; non ho lanciato `playability` né `--update-golden`.
- **Pressione più breve di un passo fisico.** Un `move_back` premuto e rilasciato tra due passi fisici (meno di 16,7 ms, un frame a 144 Hz) non annulla più lo scasso; prima bastava un frame disegnato. Con una tastiera reale non succede; vale lo stesso per tutto l'input del giocatore già letto nel passo fisico.
- **Albero nell'Architettura §7.3**: i commenti delle righe `MerchantDoor` e `Bell` sono più lunghi e non più incolonnati con gli altri; cosmetico.
- L'importazione iniziale del worktree ha dato i soliti errori di prima importazione (font e tema non ancora importati); gli scenari successivi sono puliti.
