# Briefing M1.7 · passo 6 · qualita (verifica indipendente finale)

| | |
|---|---|
| Branch | `sub/m1.7/qualita-6` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `f9e9466` (passi 1–5, 3b, 3d, 3c, milestone con M1.8 e S-7) |
| Passo dell'ordine | Verifica indipendente finale contro i criteri A1–A11 (§6), sessione cloud **Linux**, Godot 4.7.2 .NET headless, 2 core, macchina non condivisa |
| Build e test | 0 avvisi · 406 test verdi |
| Verifica di `qualita` | **VERIFY GREEN due volte** — 406 test, 257 controlli; criteri A1–A11: **tutti verificati** |

## Che cosa ho fatto

Nessuna modifica al codice: due `verify` completi consecutivi, banco a 50 semi (riferimento e negligenti, prologo e cortile), scenari dei criteri anche da soli, revisione del diff e del perimetro. Solo questo briefing.

## Criteri di accettazione

| # | Criterio | Esito | Prova e numeri |
|---|---|---|---|
| A1 | `verify` verde | **Verificato** | Due `verify` consecutivi `VERIFY: GREEN`: build 0 avvisi 0 errori; 406/406 test; 257/257 controlli; nell'intero log degli scenari una sola riga `WARNING`, quella di Jolt #110724 (eccezione dichiarata), 0 `ERROR`, 0 «leaked», 0 `FATAL`/`Aborted` |
| A2 | Partite del prologo identiche | **Verificato** | In entrambi i `verify`: `reference`, `careless_standing`, `careless_walking`, `careless_torch` «10 games identical» rispetto a `dev/golden/linux`; anche nei due banchi a 50 semi |
| A3 | Banco del prologo invariato | **Verificato** | 50 semi, *normale*: riferimento **46/50 (92 %)**, tempo medio di riuscita 55,8 s; negligenti **0/50 · 0/50 · 0/50**. Coincide con il registro di `STATO.md` §5 (92 %, 46/50, 55,8 s; 0/0/0) |
| A4 | Allarme solo attraverso i sensi | **Verificato** | `shout_brings_the_ally` 8/8 (un grido, sentito, punto sentito = punto del grido a 0,000 m, alleato sul punto in 4,5 s, *sospettoso*, il punto è a 94 m dal giocatore); `shout_behind_walls_is_not_heard` 4/4 (16 m oltre il raggio di 14 m e 9 m dietro tre muri: 0 sentiti, controllo senza muri: sentito); `GroupArchitectureTests.The_alert_network_knows_no_player` verde |
| A5 | Nessuna indagine sui passi dei compagni | **Verificato** | `ally_footsteps_are_ignored` 2/2 (passi di un compagno a 4 m: nessuna indagine; gli stessi del giocatore: indagine); `GroupRulesTests.A_companions_footstep_is_ignored` / `A_strangers_footstep_is_heard` / `A_companions_shout_is_heard` verdi |
| A6 | Contagio a vista di un gradino, tetto *sospettoso* | **Verificato** | `seeing_ally_search_raises_alert` 7/7 (visto una volta, Calm → Restless; stesso episodio non conta due volte; già *sospettoso* non sale); `GroupRulesTests` (`The_sight_never_goes_past_suspicious`, `Seeing_companions_again_and_again_stops_at_suspicious`) verdi |
| A7 | Sentinella solo con dati | **Verificato** | `sentry_is_data_only` 9/9 (classe `Watchman`, cervello `WatchBrain`, archetipo `sentry.tres` con `Duty = Post`, flag d'istanza spento); `sentry_holds_post_and_glances` 3/3. Diff: nessuna classe che estende `Brain`/`Actor`/`WatchBrain` (`grep` su `shared/` e `dev/`); i tipi nuovi sono generici (`GuardDuty`, `Faction`, `AlertNetwork`, `AlliesComponent`, `GroupRules`, `ResidentResources`). Le differenze della sentinella stanno in `sentry.tres`, `sentry_senses.tres`, `sentry_gaze.tres`; nel C# solo i campi generici `Duty` e `CarriesLantern` previsti da §4.2 |
| A8 | G3 nel cortile, 50 semi | **Verificato** | *Normale*, avanzamento 0: riferimento **49/50 (98 %)**, tempo medio 92,1 s (1 preso nella via nord); negligenti: in piedi nella luce del cancello **0/50**, attraverso il centro mentre le ronde si incrociano **0/50**. Rispetto al riferimento Windows (10 semi): 90 % / 0 % / 0 %, uguale; «1 partita diversa nel dettaglio», attesa tra piattaforme |
| A9 | Determinismo del gruppo | **Verificato** | `group_is_deterministic` 2/2 in entrambi (60 campioni identici, storia non vuota: grido dato e sentito). I log degli scenari dei due `verify` sono **identici riga per riga**, tolte le 21 righe di tempi (ms, fps) e la posizione della riga di Jolt: le partite del cortile coincidono seme per seme tra i due `verify` |
| A10 | Budget in raycast con 12 attori | **Verificato** | `load_twelve_actors` 6/6 nei due `verify` e da solo: media **0,850 raycast per attore per passo** (budget 1,3), picco **48** per passo (budget 72), p95 22 per passo (1,833 per attore); determinismo interno «0 of 3600 steps differ», impronte `acb9438c4ef3fac4` / `acb9438c4ef3fac4`, uguali tra i due `verify` e la corsa da sola. Tempi (Linux cloud, riportati, non bloccanti): attori + sensi 0,412 ms per passo di media, p95 0,624, massimo 2,752 nel `verify`; da solo 0,436 / 0,721 / 4,443 ms. Budget di tempo 2,0 ms rispettato in media e al p95 |
| A11 | Regole d'architettura, `AlertNetwork` e `GroupRules` senza `Player` | **Verificato** | `ArchitectureTests` verdi; file nuovo `GroupArchitectureTests`: `The_alert_network_knows_no_player` e `The_alert_network_draws_no_random_number` su `AlertNetwork.cs`, `AlliesComponent.cs`, `GroupRules.cs` (6/6 verdi). `grep Player` sui tre file: nessuna occorrenza |

### Regressione dell'incidente (ADR-022)

| Controllo | Esito |
|---|---|
| `scene_reload_survives_gc` (nei due `verify` e da solo) | 4/4, nessun `ERROR`/`FATAL`, 3 s |
| `ArchitectureTests.Scene_changes_go_through_the_router_only` (nella suite e filtrato da solo) | verde |
| `ChangeSceneToFile`/`ChangeSceneToPacked` nel C# | solo `shared/core/SceneRouter.cs:52`; l'unica altra chiamata è per nome stringa (`change_scene_to_file`) in `dev/GcScenarios.cs:62`, solo con `--negative`, voluta |

## Durate

| Comando | Durata (tempo reale) |
|---|---|
| Importazione del worktree | 7 s |
| `verify` 1 (`GODOT=godot bash tools/verify.sh`) | 14 min 06 s |
| `verify` 2 | 13 min 30 s |
| Banco `playability_reference --runs=50` | 4 min 27 s |
| Banco `playability_careless --runs=50` | 3 min 29 s |
| `load_twelve_actors` da solo | 10 s |
| `scene_reload_survives_gc` da solo / con `--negative` | 3 s / 3 s |
| Test del router filtrato | ~20 s (con la build) |

## Banchi

| Commit | Piattaforma | Semi | Grado | Percorso | Esito |
|---|---|---|---|---|---|
| `f9e9466` | Linux cloud | 50 | *normale*, avanzamento 0 | Prologo, riferimento | 46/50 (92 %), media 55,8 s |
| `f9e9466` | Linux cloud | 50 | *normale* | Prologo, negligenti (in piedi · camminando · sotto la torcia) | 0/50 · 0/50 · 0/50 |
| `f9e9466` | Linux cloud | 50 | *normale*, avanzamento 0 | Cortile, riferimento | 49/50 (98 %), media 92,1 s |
| `f9e9466` | Linux cloud | 50 | *normale* | Cortile, negligenti (luce del cancello · centro) | 0/50 · 0/50 |

Nessuna riga `ERROR`/`WARNING` nei log dei due banchi. `dev/golden/` non toccato, `--update-golden` non usato.

## Perimetro (`git diff origin/milestone/m1-fondamenta-modulari...HEAD --stat`, 65 file)

Fuori dall'elenco del §5 dell'ordine:

| File | Stato |
|---|---|
| `shared/core/SceneRouter.cs` | Eccezione dichiarata (3b, approvata dal committente) |
| `shared/core/ResidentResources.cs` (+ `.uid`), `shared/core/difficulty/DifficultyDef.cs` | Eccezione dichiarata (3d, approvata dal committente) |
| `dev/LoadYard.cs` (+ `.uid`) | Eccezione dichiarata |
| `dev/ScenarioContext.cs` (1 riga: `Load` passa da `SceneRouter.ChangeScene`) | **Non nell'elenco del brief**, ma approvata dal committente con la correzione del 3b (briefing `gameplay-ia-3b`) |
| `tests/.../ArchitectureTests.cs` (test `Scene_changes_go_through_the_router_only`) | **Non nell'elenco del brief**; il §5 permette «test nuovi o di attori», qui è un test nuovo in un file esistente, previsto dal passo 3c approvato |
| `dev/PerceptionScenarios.cs` (3 righe in `archetypes_are_valid`) | **Non nell'elenco del brief**; implicito nel §4.2 («scenario `archetypes_are_valid` esteso») |
| `dev/GroupBench.cs` (+ `.uid`), `dev/StepMeter.cs` (+ `.uid`), `dev/GcScenarios.cs` | **Non nell'elenco del brief**: file nuovi di `dev/` (giocatore automatico del cortile, misuratore del passo, scenario di regressione), nel perimetro di `qualita`, non nominati nel §5 |
| `docs/HANDOFF.md` (+2 righe: punto 4c e principio di memoria) | **Documento di governo** (CLAUDE.md §2): scritto dal Team Leader nel commit `9e9946e` e nel merge `de90f72`. Non ho prova dell'indicazione del committente: va confermata dal PM |
| `docs/tech/ARCHITECTURE.md`, `docs/tech/TECHNICAL_GUIDE.md`, briefing, `docs/tasks/turni/m1.7.md` | Documenti previsti |

Nessun file in `shared/senses/`, `shared/level_kit/`, `levels/`, `shared/player/`, `shared/ui/`, `frontend/`, `project.godot`, `localization/`, `dev/PlayabilityBench.cs`, partite del prologo o `dev/golden/linux/`. In `dev/Scenarios.cs` solo righe di registrazione nel blocco `// M1.7`. Nessun `_PhysicsProcess` nuovo nei componenti, nessuna casualità nuova fuori da `RunSeed` (test e `grep`), nessuna allocazione per tick evidente nei file nuovi (`Bearing` è un `record struct`).

## Difetti trovati

Nessuno fa fallire un criterio. In ordine di peso:

1. **Documentazione non allineata al codice (3d).** `ResidentResources` non compare né nell'Architettura né nella Guida. Architettura §13.11 («Correzione alla radice proposta: un registro dei dati globali in un autoload…») e la riga di ADR-022 nella tabella delle decisioni («registro delle risorse globali proposto al PM») lo descrivono ancora come proposta, mentre è attuato come classe statica di `Core` che non rilascia alla chiusura. Riproduzione: `grep -n ResidentResources docs/tech/*.md` → nessun risultato. Da correggere prima o al merge (Team Leader o PM).
2. **`dev/GcScenarios.cs.uid` non versionato.** Dopo l'importazione `git status` mostra `?? thepalestitch_project/dev/GcScenarios.cs.uid`; ogni altro `.cs` di `dev/` ha il suo `.uid` nel repository (convenzione «conserva i file `.uid`»). Da aggiungere in un commit del task.
3. **Lo scenario di regressione non può più fallire su questa punta.** `--scenario=scene_reload_survives_gc --negative` (ricarica con `change_scene_to_file` diretto, senza il router) dà 4/4, codice 0, nessun `FATAL`: la residenza dei dati globali (3d) chiude la finestra per gli archetipi. Il commento XML dello scenario dice invece che con `--negative` «the engine aborts»: è falso dal 3d. `qualita-3c` lo aveva già segnalato. Lo scenario resta utile come regressione del comportamento complessivo, ma non prova più la porta del router; proposta: una variante che apra la finestra su una risorsa C# non residente, o correggere il commento.
4. **Rischio residuo di determinismo (G8), non spiegato.** `load_twelve_actors` è verde grazie a un rodaggio del cortile (3c): la prima partita del cortile di carico subito dopo i `group_playability_*` divergeva (una guardia, un raggio in più al passo 1026) per una ragione del motore non individuata. Nei due `verify` e nei banchi non ricompare e le partite di riferimento sono identiche, ma il meccanismo resta ignoto: va registrato come rischio (proposta: indagine di `gameplay-ia` sul percorso di navigazione di `Guard01`).
5. **§13.11 regola 5 non ancora rispettata in `shared/senses/`** (fuori perimetro di M1.7): `NoiseBus.AudibleRadius` e `LightSensor` creano a ogni raggio una query, un `Array<Rid>` e un dizionario (briefing `gameplay-ia-3b`). Voce da proporre per il Backlog.
6. Il briefing `qualita-6v.md`, citato come fonte della prima verifica finale sospesa, non è sul task (`docs/tasks/M1.7/sub/` non lo contiene).

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessuno aggiunto o cambiato.

## Righe proposte per il Changelog

Nessuna per questo passo: è una verifica. Se si corregge il difetto 1, la riga del 3d («I dati globali … restano caricati per tutto il gioco in un registro di `Core`, `ResidentResources`») resta valida.

## Giudizio

**ACCETTABILE** per il merge nella milestone: A1–A11 tutti verificati con prova, due `verify` verdi e identici, banchi a 50 semi conformi a D-09 e al registro del banco. Condizioni consigliate prima del merge, nessuna bloccante per i criteri: difetti 1 e 2 (documentazione di `ResidentResources`, `.uid` mancante); conferma del PM sulla modifica a `docs/HANDOFF.md`.

## Dubbi, scelte lasciate aperte, rischi

- Il confronto delle partite del cortile con il riferimento resta per tasso finché il PM non genera `dev/golden/linux/group_*.json`.
- Tempi misurati su una macchina cloud a 2 core, headless: non sostituiscono la misura sul PC del committente (S4).
