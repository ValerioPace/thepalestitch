# Rapporto M2.6 · Punti di controllo

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 (S1–S4 come proposte) |
| Branch del rapporto | `sub/m2.6/team-leader` (questo commit), unito nel task |
| Base | `task/m2.6-punti-di-controllo` a `006c3c5` |
| Inizio · fine | 13 dicembre 2026 09:37 · 15:45 (ora italiana; pausa per il limite d'uso tra il passo 3a e il 3b) |
| Esito del verify | **VERIFY: GREEN** su `9090b28` (task integrato), Linux cloud: 430 test, 303 controlli, 6 min 04 s, 1 avviso di Jolt tollerato |

## 1. In breve

Chi viene catturato dopo un punto di controllo riparte da lì, con le guardie al loro inizio. Prima di ogni punto, o dopo essere passato dal menu, si riparte dall'inizio. Ogni sezione dichiarata di M2.4 è un punto di controllo; la memoria è `Core.Checkpoints`, solo in memoria (D-41). Il meccanismo è provato nel cortile `GroupYard`; il prologo non cambia finché M2.4 non chiama `EnterSection("house"/"trap")`. Il controllo rapido ora è un comando (`verify -Quick`/`--quick`, circa 1 min 20 s), e gioco e test compilano per `net10.0`.

**Piattaforma** (decisione del committente del 13 dicembre 2026, riferita dal PM): target Windows desktop, `net10.0`; Linux solo per la verifica cloud; tolta la riga Android `net9.0`. È scritto nell'Architettura §2 e nella Guida §9.6.

Sessione cloud Linux (D-38). **Lo strumento Agent non era disponibile:** il Team Leader ha eseguito i passi uno alla volta nei ruoli dell'ordine. Produzione e verifica sono rimaste separate, in worktree diversi: la verifica è sempre stata fatta in `/home/claude/wt/m2.6-qualita-v`.

## 2. Branch uniti, nell'ordine

| # | Branch | Ultimo commit | Briefing | Controllo rapido (seconda istanza) |
|---|---|---|---|---|
| 1 | `sub/m2.6/qualita-1` | `d5b3da7` | [sub/qualita-1.md](sub/qualita-1.md) | QUICK GREEN · 406 test · 23 controlli · 1 min 19 s |
| 2 | `sub/m2.6/kit-di-livello-2` | `887817f` | [sub/kit-di-livello-2.md](sub/kit-di-livello-2.md) | QUICK GREEN · 421 test · 26 controlli · 1 min 16 s |
| — | **Sincronizzazione S-1** (`origin/milestone/m2-prologo-completo`, contratto di M2.4 `3eec9c3`) | **`2e0efdd`** | conflitto solo nell'Architettura §11: ADR-023 prima di ADR-024 | build 0 avvisi, 428 test |
| 3 | `sub/m2.6/kit-di-livello-3a` | `08d96f8` | [sub/kit-di-livello-3a.md](sub/kit-di-livello-3a.md) | verificato insieme al 3b, che ne parte |
| 4 | `sub/m2.6/qualita-3b` | `e8d91ac` | [sub/qualita-3b.md](sub/qualita-3b.md) | QUICK GREEN · 430 test · 94 controlli · 1 min 00 s |

Merge nel task: `e96a3e9`, `4593a04`, `2e0efdd` (S-1), `e2cc552`, `b2d3995`. Il registro dei turni (`docs/tasks/turni/m2.6.md`) è sul task; punta prima del rapporto: `006c3c5`.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, 0 avvisi, nessuna riga `ERROR`/`WARNING` | **Verificato su Linux** · Windows da fare sul PC | `verify.sh` su `9090b28`: GREEN, 430 test, 303 controlli, build 0 avvisi, 1 avviso di Jolt tollerato. `verify.ps1` non è eseguibile nel cloud |
| A2 | Partite identiche dopo `net10.0` e a fine task | **Verificato su Linux** (prologo seme per seme; cortile: le storie dei 30 tentativi uguali a quelle di prima, riga per riga, salvo la riga di Jolt) · Windows sul PC, Linux dal PM | `verify` prima/dopo `net10.0`; controllo rapido di 3b confrontato con il `verify` «prima» |
| A3 | `-Quick` esegue solo i cinque elementi di §5.1, stesso elenco nei due script, durata riportata | **Verificato** (`verify.sh`); `verify.ps1` solo per lettura | Elenco identico in `GOLDEN_SCENARIOS` e `$GoldenScenarios`; `scenarios.log` dei controlli rapidi: soltanto i 7 scenari delle partite di riferimento più quelli nominati. Durata: quick ≈ 1 min 00 s–1 min 23 s, completo 6 min 04 s–8 min 49 s |
| A4 | Nessun `net8.0` né pacchetto 8.0; build con 0 avvisi | **Verificato** | `git grep net8.0` su `.csproj` e `tools/`: vuoto; restano solo citazioni storiche nella documentazione |
| A5 | Regole della memoria | **Verificato** | `CheckpointsTests`, 15 casi |
| A6 | Cattura dopo un punto: si riparte da lì; prima del punto o dopo il menu: dall'inizio | **Verificato** | 4 scenari `checkpoint_*` verdi; con `--negative` falliscono come devono |
| A7 | Inizio di sezione riproducibile da (seme, sezione) | **Verificato** | `section_start_is_deterministic`: 40 campioni identici in 20 s; `--negative`: 40 su 40 diversi |
| A8 | Nessun file scritto, nessun globale con nodi o risorse; `scene_reload_survives_gc` verde | **Verificato** | `Checkpoints` contiene solo `string`/`int`, nessun accesso a file; scenario verde nel `verify` |
| A9 | `Core` non usa `LevelKit` né `Player`; il kit non usa `Player` | **Verificato** | `ArchitectureTests.Shared_modules_keep_their_boundaries`, 2 casi nuovi più quello esistente |
| A10 | `project.godot` invariato; nessun pacchetto o programma | **Verificato** | `git diff` sulla milestone: `project.godot`, `global.json`, `dev/golden/`, `levels/`, `shared/player/` e i due banchi invariati |

## 4. Numeri prima e dopo

| Misura | Prima (`67ffc70`, `net8.0`) | Dopo `net10.0` (`6c160de`) | Task integrato (`9090b28`) |
|---|---|---|---|
| `verify` completo | GREEN · 406 test · 257 controlli · 8 min 49 s | GREEN · 406 · 257 · 7 min 43 s | GREEN · 430 · 303 · 6 min 04 s |
| Controllo rapido | — | 1 min 23 s | 1 min 00 s (con 7 scenari in più) |
| Partite di riferimento del prologo (10 semi) | 4 × 10 identiche | identiche | identiche |
| Cortile (10 semi) | 9/10 · 0/10 · 0/10 | uguale | uguale, stesse storie seme per seme |

Il banco non è stato rimisurato: vale la riga M1.8 di `STATO.md` §5, perché le partite non sono cambiate. Nessun numero di gioco nuovo; i dati di scena nuovi sono solo i marcatori e le zone del cortile di prova (briefing 3b).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `tools/verify.sh`, `tools/verify.ps1`, `dev/ScenarioRunner.cs`, i due `.csproj`, `tools/setup-cloud.sh` | Controllo rapido, `-Runs`, elenco in `--scenario`; `net10.0` |
| 2 | `shared/core/Checkpoints.cs`, `SceneRouter.ChangeScene` (1 riga), `CheckpointsTests` | Memoria dei punti di controllo |
| 3a | `LevelAttempt.cs` (**2 righe**), `shared/level_kit/Checkpoint.cs`, `dev/GroupYard.cs` | Lettura e registrazione del punto; zona d'innesco; ripartenza sul marcatore |
| 3b | `GroupYard.tscn`, `CheckpointScenarios.cs`, `ScenarioContext.cs`, `Scenarios.cs`, `DebugOverlay.cs`, `ArchitectureTests` | Due sezioni e due zone nel cortile; 5 scenari; `LoadAtSection`; F3 |

## 6. Deviazioni dall'ordine

1. **Esecuzione senza subagenti** (Agent non disponibile): passi eseguiti in sequenza dal Team Leader, con worktree separati per produzione e verifica.
2. **`Sections` nel cortile non esisteva** (M2.4 ha messo `Sections` solo nel prologo). Il passo 3b l'ha creato in coda alla scena e ha aggiunto `SectionsPath` al nodo `Attempt` e due `ext_resource`. È un'aggiunta pura: il cortile gioca le stesse partite.
3. **Su `SectionStarted` il cortile sposta il giocatore solo al caricamento.** Un flag vale fino alla fine del fotogramma del caricamento. Quando la sezione si raggiunge giocando, il giocatore non salta sul marcatore: altrimenti le partite del cortile sarebbero cambiate. Il prologo, quando M2.4 cablerà `house`/`trap`, dovrà fare la stessa distinzione.
4. **Una frase in più nella Guida §29.1** (passo 2), per esattezza sui file compilati nei test.
5. **`verify.ps1` non eseguito** (niente PowerShell nel cloud): controllato solo per lettura.

## 7. Domande e blocchi

Nessun blocco. Per il PM: il flag del punto 3 del §6 è la lettura che il Team Leader ha dato di «su `SectionStarted` il giocatore va sul marcatore». Se il PM la conferma, la stessa regola vale per M2.4 nel prologo.

## 8. Proposte per i documenti del Project Manager

- **`CLAUDE.md` §5.1 e §5.2:** citare `tools\verify.ps1 -Quick -Scenarios a,b` (e `verify.sh --quick --scenarios=a,b` nel cloud) al posto dei comandi a mano. In §5.1 punto 3 l'elenco giusto delle partite è `playability_reference,playability_careless,group_playability`, non `playability`, che prende anche gli scenari lunghi.
- **Nota di ripresa:** SDK 10.0.405 sul PC, 10.0.116 nel cloud; progetto `net10.0`; target Windows desktop, Linux solo per la verifica cloud.
- **Backlog:** CR-006 divisa in prima parte (punti di controllo in memoria) **In verifica** e seconda parte (file JSON e «Riprendi») a M6, che salverà `SectionStart`.
- **Changelog:** le righe sono nei quattro briefing.
- **M2.4:** quando cabla `EnterSection("house"/"trap")` nel prologo, lo spostamento del giocatore va fatto solo alla ripartenza (§6, punto 3).

## 9. Checklist di playtest proposta

1. F6 su `dev/scenes/GroupYard.tscn`, F3 acceso: il pannello mostra `seme … · sezione inizio`.
2. Farsi prendere prima del primo punto: si riparte dall'inizio.
3. Raggiungere il riposo a est del corridoio nord-sud (zona `middle`, circa 4,5; −9) e farsi prendere: si riparte lì, la camera è già sul giocatore, F3 mostra `sezione middle`, le guardie sono al loro inizio.
4. Raggiungere il muro est prima del cancello (zona `east`) e farsi prendere: si riparte da lì.
5. Tornare indietro nella zona `middle` e farsi prendere: si riparte da `east`.
6. Menu di pausa → menu → cortile: si riparte dall'inizio.
7. Una partita del prologo dal menu: nulla è cambiato.
8. Sul PC: `tools\verify.ps1 -Quick`, `-Quick -Scenarios checkpoint_,section_start`, `-Runs 30`; `-Scenarios` senza `-Quick` deve uscire con codice 2; poi il `verify` completo (A1, A2 su Windows).

## 10. Tempi e costi

Durate stimate dall'orologio della sessione. I token per ruolo non sono misurabili senza l'Agent: il totale della sessione lo legge il committente.

| Ruolo | Passi | Tipo | Durata |
|---|---|---|---|
| `qualita` (produzione) | 1 | produzione | ≈ 12 min |
| `kit-di-livello` | 2, 3a | produzione | ≈ 15 + 25 min |
| `qualita` (produzione) | 3b | produzione | ≈ 35 min |
| `qualita` | `verify` prima e dopo `net10.0` | qualità | 10 + 9 min |
| `qualita` (seconda istanza) | controlli rapidi 1, 2, 3a+3b | qualità | ≈ 3 + 3 + 4 min |
| `qualita` | `verify` finale | qualità | 7 min |
| **Totale produzione** | | | ≈ 87 min |
| **Totale qualità** | | | ≈ 36 min |
| **Quota qualità** | | | **≈ 29 %** del tempo (obiettivo < 35 %) |

Attesa del PC per il turno di M2.4: 09:56–10:19 (23 min). Pausa per il limite d'uso tra il passo 3a e il 3b.
