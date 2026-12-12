# Briefing M1.8 · passo 9 · qualita

| | |
|---|---|
| Branch | `sub/m1.8/qualita-9` · ultimo commit: vedi rapporto del Team Leader |
| Base | `sub/m1.8/kit-di-livello-8` · `bd24c50` (nata dal task `1101d00`, passi 1–7 uniti e verificati) |
| Passo dell'ordine | 9 · Misure del «dopo», partite Windows se cambiate; verifica indipendente del passo 8 e verifica finale del task |
| Build e test | 0 avvisi · 325 test verdi (24 `ArchitectureTests`) · 182 controlli degli scenari, 0 falliti |
| Verifica di `qualita` | **VERIFY GREEN** sulla punta `bd24c50`, 12 dic 2026 14:21:38–14:29:34 (con reimportazione del worktree nuovo); criteri A1, A7, A8, A9, A10: verificati |

## Che cosa ho fatto

Revisione indipendente del passo 8 (FIX-007), A7 e A8 (anche a 60 Hz e con la prova che falliscono sul codice vecchio), `verify` completo, banco a 50 semi sui quattro percorsi. **Le partite di riferimento non sono cambiate**: nessun file di `dev/golden/` rigenerato. Nessuna modifica al codice. Non ho scritto in `turni/` né in `PC.md` (turno aperto dal Team Leader alle 14:20).

| File | Modifica |
|---|---|
| `docs/tasks/M1.8/sub/qualita-9.md` | Questo briefing |

## Esito per criterio

| Criterio | Esito | Prova |
|---|---|---|
| A1 `verify` verde | **verificato** | 14:21:38–14:29:34: build OK con avvisi come errori; 325 test, 0 falliti; 182 controlli, 0 falliti; un solo `WARNING` nel log, l'avviso Jolt #110724 tollerato dall'eccezione dichiarata; nessun'altra riga `ERROR`/`WARNING` in `scenarios.log`. Gli `ERROR` di `import.log` sono i font non ancora importati alla prima apertura del worktree (come in `qualita-6v` e `7v`), non contati dal verify. Nessun rilancio finale: dopo questo verify non è cambiato né il codice né `dev/golden/` (`git status` pulito) |
| A7 nessun rumore fuori dal passo fisico | **verificato** | `noises_are_emitted_in_physics` (nel verify, 144 Hz): **0 fuori**, 142 dentro (9 `Tool`) nelle tre partite (semi 1000, 8919, 16838, riuscite in 51,8 / 56,1 / 58,1 s, come prima). Prima (`qualita-1`): 9 fuori, 133 dentro. **Collaudo:** con il solo `LockInteraction._PhysicsProcess` riportato a `_Process` (modifica locale, tolta con `git checkout`) lo scenario FALLISCE: «9 outside, 133 inside», «0 Tool noises inside» |
| A8 serratura indipendente dagli FPS | **verificato** | `lock_time_is_fps_independent`: a `--fixed-fps 60` 90 passi fisici, 90 tick, 90 frame disegnati; a `--fixed-fps 144` 90 passi fisici, 90 tick, 216 frame disegnati; 3/3 verdi a entrambe, anche nel verify. **Collaudo:** con `_Process` a 144 Hz FALLISCE: 217 tick tutti fuori dal passo, 91 passi (atteso 90) |
| A9 banco entro ±5 punti e D-09; partite Windows | **verificato** | Tabella sotto: tutti e quattro i percorsi **identici** al «prima» (0 punti di scarto), dentro D-09. Partite di riferimento: «50 games identical» su ciascuno dei quattro percorsi nel banco (e «10 games identical» nel verify): **non cambiate, quindi non rigenerate** (la parte «partite Windows rigenerate» di A9 non si applica) |
| A10 regole d'architettura | **verificato** | `ArchitectureTests` 24/24 verdi, tra cui `shared/level_kit/` non usa `ThePaleStitch.Player` né `ThePaleStitch.Actors` |

## Banco a 50 semi (normale, prologo, `--fixed-fps 144`, semi 1000 + i × 7919) · 14:49:43–14:51:07

| Percorso | Prima (`qualita-1`, `bfea953`) | Dopo (`bd24c50`) | Scarto | D-09 | Partite | Cause dei fallimenti (dopo) |
|---|---|---|---|---|---|---|
| Riferimento | 46/50 (92 %), 55,8 s | **46/50 (92 %)**, tempo medio 55,8 s | 0 | ≥ 80 %: sì | 50 identiche | 2 × `Recognised` alla serratura (semi 127704, 333598), 1 × `LitTorsoFar` verso le casse (270246), 1 × `Shape` mentre lascia passare la guardia (262327) |
| Fermo in strada | 0/50 | **0/50** | 0 | ≤ 10 %: sì | 50 identiche | 50 × `Shape` |
| Dritto alla porta | 0/50 | **0/50** | 0 | ≤ 10 %: sì | 50 identiche | 50 × `LitTorsoFar` |
| Accucciato sotto la torcia | 0/50 | **0/50** | 0 | ≤ 10 %: sì | 50 identiche | 50 × `Recognised` |

Nessuna riga `ERROR`/`WARNING` nei quattro log del banco.

**Perché le partite non cambiano** (lettura, non dimostrazione): le partite di riferimento registrano esito, durata al decimo di secondo e una storia a secondi interi. Prima del passo 8 campana e serratura avanzavano nel frame disegnato che precede ogni passo fisico, con la somma dei `dt` uguale; la maschera e i raschi venivano ascoltati nel passo fisico seguente. Con le priorità −2/−1 l'ordine causale è lo stesso; la granularità più grossa (1/60 invece di 1/144 s) non sposta nessun evento visibile a quella risoluzione nei 200 semi.

## Ore dei carichi

| Carico | Inizio | Fine |
|---|---|---|
| `verify` completo (`bd24c50`) | 14:21:38 | 14:29:34 |
| A8 a 60 e 144 Hz | 14:29:59 | 14:30:05 |
| Collaudo A7/A8 sul codice vecchio (modifica locale, poi tolta) | 14:30:22 | 14:30:27 |
| Banco a 50 semi, quattro percorsi | 14:49:43 | 14:51:07 (ultimo carico) |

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
| Documentazione del passo 8 | **verificato con un difetto** | Guida §21.4, §21.7, §23.1, §23.3, §23.4, §26.10 e Architettura §7.3, §13.8 descrivono il codice com'è; ma §23.3 dice che le partite «sono state rigenerate con M1.8», che non è vero (vedi Difetti). Briefing del passo 8 completo, con le righe del Changelog (una da correggere) |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessuno aggiunto o cambiato. Collaudati `noises_are_emitted_in_physics` e `lock_time_is_fps_independent` del passo 8: falliscono con la serratura in `_Process` e passano con il codice del passo (G3).

## Righe proposte per il Changelog

Le righe del passo 8 valgono, con una correzione alla riga del «Corretto»: le partite di riferimento **non** vanno rigenerate. Proposta consolidata per la chiusura di FIX-007:

### Aggiunto
- Scenari `noises_are_emitted_in_physics` (nessun rumore fuori dal passo fisico in tre partite del percorso di riferimento) e `lock_time_is_fps_independent` (la serratura dura 90 passi fisici sia a 60 sia a 144 Hz); sostituiscono la misura `noises_outside_physics_before` (FIX-007, M1.8).

### Modificato
- L'ordine campana → serratura nel prologo e in `KitSmoke` è dato dalla priorità del passo fisico (`process_physics_priority` −2 e −1) (FIX-007, M1.8).

### Corretto
- Serratura e campana avanzano nel passo fisico invece che a ogni frame disegnato: la durata dello scasso, i raschi e il mascheramento della campana non dipendono più dalla frequenza del monitor e nessun rumore viene emesso fuori dal passo fisico (prima 9 in tre partite di riferimento, ora 0). Partite di riferimento e banco a 50 semi invariati (riferimento 46/50, negligenti 0/50) (FIX-007, M1.8).

## Difetti

1. **Guida §23.3, documentazione inesatta** (`docs/tech/TECHNICAL_GUIDE.md`, riga 1507 sulla punta `bd24c50`): «…quindi le partite di riferimento sono state rigenerate con M1.8». Non lo sono state, perché non sono cambiate. Riproduzione: `verify` o `--scenario=playability_reference --runs=50` sulla punta `bd24c50` danno «games identical». Correzione proposta (perimetro di `kit-di-livello`): «…ma le partite di riferimento non cambiano (verificato nel passo 9: 50 semi identici per percorso)».
2. **Briefing del passo 8, riga del Changelog «Corretto»**: «Le partite di riferimento vanno rigenerate» è falso per lo stesso motivo; la riga corretta è sopra.

Nessun difetto di codice.

## Dubbi, scelte lasciate aperte, rischi

- Il limite dichiarato dal passo 8 (un `move_back` più breve di un passo fisico, < 16,7 ms, non annulla lo scasso) non è verificabile automaticamente: va nella checklist di playtest insieme alla serratura cronometrata a 60 e 144 Hz.
- Le partite identiche dicono che il cambio dei tempi è invisibile alla risoluzione delle partite di riferimento (decimo di secondo, storia a secondi), non che ogni passo fisico sia identico a prima.
- Ho eseguito A7/A8 dentro il `verify` prima del lancio separato a 60 Hz (il worktree nuovo andava importato): l'ordine delle fasi è cambiato, non i contenuti.
