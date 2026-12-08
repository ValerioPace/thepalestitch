# Briefing M1.6 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m1.6/qualita-1` · ultimo commit: vedi `git log` del branch |
| Base | `task/m1.6-allerta-e-ronda-estesa` a `0971c45` |
| Passo dell'ordine | 1 · Misure del «prima» e scenario dell'indugio (§3, §4.1) |
| Build e test | 0 avvisi · 127 test verdi (nel worktree) |
| Verifica di `qualita` | VERIFY GREEN prima (punta del task) e dopo (con lo scenario nuovo): 127 test, 89 controlli in entrambi i casi |

## Che cosa ho fatto

Misurato il «prima» su Windows e aggiunto lo scenario `playability_dawdling`: il percorso di riferimento, identico, preceduto da 0, 90, 180 o 270 s fermi e acquattati in `Den`. Solo note: nessun `Check`, nessuna chiamata a `GoldenRuns.Verify`. Il gioco non è toccato.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/PlayabilityBench.cs` | `ReferenceRoute(c, seed, delay)`: il corpo di prima, più un ritardo opzionale (limite di tempo = 180 s + ritardo; con ritardo 0 nessun passo in più e storia identica). `ReferenceRoute(c, seed)` resta come scorciatoia. Nuovo `PlayabilityDawdling` |
| `thepalestitch_project/dev/Scenarios.cs` | Riga `playability_dawdling` (`CR-025, D-09, D-22`) in `All` |

## Numeri introdotti o cambiati

Nessuno nel gioco. Nello scenario: ritardi 0/90/180/270 s (ordine §4.1), semi `1000 + i × 7919`.

## Misure del «prima» (punta del task `0971c45`, Windows)

**Verify**: GREEN. 127 test, 89 controlli superati, 0 falliti, nessuna riga ERROR/WARNING. Dopo lo scenario nuovo: identico (127 test, 89 controlli; lo scenario non ha controlli).

**Banco a 50 semi** (`--scenario=playability --runs=50`, `--headless --fixed-fps 144`):

| Percorso | Riusciti | Tempo medio di riuscita | Cause di cattura |
|---|---|---|---|
| Riferimento | 46/50 (92 %) | 55,4 s | 4: `Shape` in «to the crates» (1), `Shape` in «letting him pass the crates» (1), `LitTorsoFar` in «to the crates» (1), `Recognised` in «to the lock» (1) |
| Negligente: fermo in strada | 0/50 (0 %) | n/d | 50 × `Shape` in «standing» |
| Negligente: dritto alla porta | 0/50 (0 %) | n/d | 50 × `LitTorsoFar` in «walking down the street» |
| Negligente: sotto la torcia | 0/50 (0 %) | n/d | 50 × `Recognised` in «creeping to the torch» |

Soglie D-09 rispettate (≥ 80 %, ≤ 10 %). Il confronto statistico con le partite Linux è passato (90 % di riferimento vs 92 % ora).

**Indugio** (`--scenario=playability_dawdling --runs=50`; il tempo medio comprende il ritardo):

| Ritardo | Riusciti | Tempo medio | Cause di cattura |
|---|---|---|---|
| 0 s | 46/50 (92 %) | 55,4 s | 4: `Shape` 2, `LitTorsoFar` 1, `Recognised` 1 |
| 90 s | 47/50 (94 %) | 136,7 s | 3: `Shape` 2, `LitTorsoFar` 1 |
| 180 s | 45/50 (90 %) | 225,8 s | 5: `Shape` 3, `Recognised` 2 |
| 270 s | 46/50 (92 %) | 327,3 s | 4: `Recognised` 2, `Shape` 1, `LitLimb` 1 |

Con ritardo 0 i 50 esiti coincidono con il riferimento (46/50, 55,4 s): lo scenario non altera il percorso. La riuscita **non dipende dal ritardo** (90–94 %, differenze entro il rumore di 50 semi), come atteso prima di CR-025. Con `--runs=10` (verify): 9/10, 9/10, 10/10, 10/10.

## Test e scenari

`playability_dawdling`: misura, non controlla (i controlli di CR-025 si accendono al passo 6, ordine §4.6.4). Non ha partite di riferimento proprie. Lanciato da solo il runner stampa «0 passed, 0 failed»: è normale, non ha `Check`.

## Righe proposte per il Changelog

### Aggiunto
- Scenario di misura `playability_dawdling`: il percorso di riferimento preceduto da 0, 90, 180 o 270 s di attesa nel buio, per misurare quanto costa indugiare (CR-025, D-09, D-22).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Avviso Jolt a 50 semi.** Nella misura a 50 semi dell'indugio (circa 10 minuti di tempo reale, 200 tentativi in un'unica sessione di Godot) è comparsa una volta la riga `WARNING: Jolt Physics job system exceeded the maximum number of jobs. This should not happen…` (`jolt_job_system.cpp:123`), verso il tentativo 190. Non è comparsa nel `verify` (10 semi) né nel banco dei quattro percorsi a 50 semi. Probabile effetto cumulativo di una sessione molto lunga, non del gioco; ma `verify` fallirebbe su quella riga. Al passo 6 conviene tenere `--runs` basso nel `verify` e misurare a 50 a parte, eventualmente un ritardo per volta.
- Nel tempo medio dell'indugio il ritardo è compreso; la riuscita è l'indicatore.
- `dev/golden/windows/` non esiste ancora: il confronto del `verify` è quello statistico con Linux.
