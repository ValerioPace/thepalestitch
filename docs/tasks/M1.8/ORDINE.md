# Ordine di lavoro M1.8 · Kit di livello, tempo fisico e scena visiva separata

| | |
|---|---|
| Stato | **Approvato** l'8 dicembre 2026 dal committente, con tutte le scelte del §10 |
| Milestone | M1 · Fondamenta modulari — [Piano §3, M1.8](../../PLAN.md) |
| Voci del backlog | CR-014 (prima parte), FIX-007 — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-08, D-09, D-10, D-18, D-21, D-29, **D-30** (regole 1–7); scelte S1–S5 del §10, proposte dal PM, vincolanti con l'approvazione |
| Branch del task | `task/m1.8-kit-di-livello`, creato dal PM da `milestone/m1-fondamenta-modulari` (punta `21e7014` o successiva al momento della creazione); il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Livelli e contenuti** ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) · Team Leader B, in parallelo con M1.7 (corsia Gameplay, Team Leader A) |
| Branch dei passi | `sub/m1.8/<agente>-<passo>`, più `sub/m1.8/team-leader` per il rapporto |
| Tipo | Passi 1–7: **rifacimento puro** (partite identiche). Passo 8: **cambio dei tempi dichiarato** (FIX-007), partite che possono cambiare entro la tolleranza di D-21 |
| Modalità | **Parallela** nel gruppo A (componenti in file nuovi), poi **sequenziale** (cablaggio, separazione, tempo fisico) |
| Stima | 2½ giornate (2 del Piano più ½ per la separazione della scena visiva) |

## 1. Obiettivo

`PrologueLevel` smette di essere un orchestratore specifico: ronda, nascondigli, campana, suggerimenti, obiettivo e serratura diventano **componenti riusabili** del kit, configurati nella scena. La scena del prologo si divide in **scena di gioco** (collider, luci di gioco, marcatori, componenti) e **scena visiva** (mesh, materiali, ambiente). Infine serratura e campana passano nel **passo fisico** (FIX-007): il gioco non dipende più dagli FPS.

Perché adesso: è il ponte verso M2 (interni del mercante, [Design n. 4](../../design/04-prologo-interni.md)) e il pilota della modalità parallela (D-30). La separazione delle scene si fa ora, mentre il prologo è fatto di scatole e la verifica costa poco, prima che in M2 e M3 la corsia Livelli e la corsia Resa lavorino sullo stesso livello.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Il prologo si gioca **esattamente come oggi** | Playtest veloce; partite di riferimento identiche fino al passo 7 |
| Nella scena del prologo, nodi `PatrolRound`, `SearchPoints`, `Bell`, `Tutorial/*`, `MerchantDoor` con le proprietà nell'Inspector (intervallo della campana, chiave del suggerimento, rumore della serratura…) | Editor, Inspector |
| Un nodo `Visual` (istanza di `prologue_visual.tscn`) che contiene tutto ciò che si vede e niente che conta per il gioco | Editor; con *Debug › Collisioni visibili* si vedono i collider della scena di gioco |
| `PrologueLevel.cs` ridotto a collegare i componenti | Lo apri: nessuna logica di campana, serratura o suggerimenti |
| Una scena `dev/scenes/KitSmoke.tscn` costruita **solo** con il kit, senza script di livello | F6 sulla scena |
| Con il monitor a 60 Hz o a 144 Hz la serratura dura lo stesso tempo | Playtest con il cronometro; scenario del passo 8 |

**Non cambia:** muri, casse, torce, marcatori, percorso della guardia, area raggiungibile (382 m²), testi, comandi, guardia.

## 3. Prima di cominciare

Passo 1, `qualita`, sulla punta del task:
- `verify` completo; banco a 50 semi (*normale*, prologo) con l'esito per percorso;
- mappa di raggiungibilità (attesi 382 m²);
- elenco dei **percorsi di nodo e dei membri pubblici** di `PrologueLevel` usati da `dev/` (oggi: `World`, `World/AlleyEnd/Shape`, `SearchPoints/AlleyDeep`, `MerchantDoor`, `Hud`; `DoorOpened`, `BellRinging`, `SecondsToBell`; il metodo privato `OnAlarm`, chiamato per riflessione in `Scenarios.cs`). È il contratto che i passi successivi non rompono;
- conteggio dei rumori emessi **fuori** dal passo fisico in una partita del percorso di riferimento (atteso > 0: la serratura in `_Process`). È il «prima» di FIX-007.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Misure del «prima» | `qualita` | — | task | `sub/m1.8/qualita-1` | `dev/LevelKitScenarios.cs` (nuovo), registrazione in `dev/Scenarios.cs` |
| 2 | `PatrolRoute`, `SearchPointSet` | `kit-di-livello` | A | task dopo il passo 1 | `sub/m1.8/kit-di-livello-2` | `shared/level_kit/PatrolRoute.cs`, `SearchPointSet.cs`, test nuovi |
| 3 | `AmbientNoiseSource` | `kit-di-livello` | A | idem | `sub/m1.8/kit-di-livello-3` | `shared/level_kit/AmbientNoiseSource.cs`, test nuovi |
| 4 | `TutorialTrigger`, `ObjectiveTracker` | `kit-di-livello` | A | idem | `sub/m1.8/kit-di-livello-4` | `shared/level_kit/TutorialTrigger.cs`, `ObjectiveTracker.cs`, test nuovi |
| 5 | `LockInteraction` e `ILockpicker` | `kit-di-livello` | A | idem | `sub/m1.8/kit-di-livello-5` | `shared/level_kit/LockInteraction.cs`, `ILockpicker.cs`; in `shared/player/PlayerController.cs` solo la dichiarazione dell'interfaccia |
| 6 | Cablaggio nel prologo, `PrologueLevel` ridotto | `kit-di-livello` | B | task con 2–5 uniti | `sub/m1.8/kit-di-livello-6` | `levels/prologue/*`, `dev/scenes/KitSmoke.tscn` (nuova) |
| 7 | Scena visiva separata e test di separazione | `kit-di-livello` | B | `…-6` | `sub/m1.8/kit-di-livello-7` | `levels/prologue/prologue_visual.tscn` (nuova), `thepalestitch_prologue.tscn`, `tests/…/SceneSeparationTests.cs` (nuovo) |
| 8 | FIX-007: serratura e campana nel passo fisico | `kit-di-livello` | C | task **dopo** che il PM vi ha portato la milestone con M1.6 chiuso | `sub/m1.8/kit-di-livello-8` | `shared/level_kit/LockInteraction.cs`, `AmbientNoiseSource.cs` |
| 9 | Misure del «dopo», partite Windows se cambiate | `qualita` | C | `…-8` | `sub/m1.8/qualita-9` | `dev/golden/windows/` (solo se il passo 8 le cambia) |

`qualita` verifica ogni branch `sub/…` nel proprio worktree. I passi 2–5 partono insieme dalla stessa punta e scrivono solo file nuovi (più la riga di `PlayerController` del passo 5): sono la prova della modalità parallela dentro un task. Il Team Leader li unisce nel task nell'ordine 2, 3, 4, 5 prima di avviare il passo 6.

### 4.1 Passo 2 · `PatrolRoute` e `SearchPointSet`

- Due `Node3D` con `[GlobalClass]`: i punti sono i figli `Marker3D`, nell'ordine dell'albero. Proprietà in sola lettura `Points` (posizioni globali). `PatrolRoute` ha `[Export] bool Loop = true`.
- **Contratto con la corsia Gameplay (non si cambia):** `Watchman.PatrolPath` e `Watchman.SearchPath` puntano a un `Node3D` i cui figli `Marker3D` sono i punti. I nuovi componenti **sono** quel `Node3D`: la guardia continua a leggerli senza sapere che tipo hanno. `shared/actors/` non si tocca e non deve conoscere `LevelKit` (S2).
- Nell'editor, un disegno di debug (linea della ronda, croci dei nascondigli) solo con `Engine.IsEditorHint()`.
- Test: ordine dei punti, ronda vuota segnalata con `GD.PushError`.

### 4.2 Passo 3 · `AmbientNoiseSource` (la campana)

- Parametri esportati: `Every` (32 s), `Seconds` (7 s), `FirstAt` (frazione di `Every`, oggi 0,5), forma dell'inviluppo (salita ×4, discesa ×3: oggi scritta nel codice del livello, diventa proprietà con questi valori).
- Imposta `NoiseBus.AmbientMask` esattamente come `PrologueLevel.UpdateBell` oggi; espone `Ringing`, `SecondsToNext`; evento C# `RingingChanged(bool)` per il livello (che lo gira all'HUD).
- In questo passo **avanza in `_Process`**, come oggi: il passaggio al passo fisico è del passo 8, isolato.
- Test della forma dell'inviluppo come funzione pura (in `shared/level_kit/` o nella regola esistente di `StealthRules`, se c'è già: si legge, non si duplica).

### 4.3 Passo 4 · `TutorialTrigger` e `ObjectiveTracker`

- `TutorialTrigger`: `Area3D` sul layer delle interazioni che mostra **una volta** una chiave di testo per un tempo; maschera sul giocatore. Sostituisce la tabella `Hints` (soglie sulla X): ogni soglia diventa un'area che attraversa la strada da muro a parapetto, alla stessa X. Il ritardo iniziale di 1 s di oggi diventa proprietà (`NotBefore`).
- `ObjectiveTracker`: tiene la chiave dell'obiettivo corrente, evento C# `Changed(string)`.
- **I componenti non conoscono HUD né giocatore** (regole d'architettura esistenti): espongono eventi C#; è il livello a girarli all'HUD. `GameEvents` **non si estende** in questo task (S3).
- I suggerimenti non toccano il gameplay: le partite restano identiche anche se un suggerimento compare un passo prima o dopo.

### 4.4 Passo 5 · `LockInteraction` e `ILockpicker`

- `ILockpicker` in `shared/level_kit/` (`LockpickSeconds`, `NoiseMultiplier`, `GlobalPosition`, nodo sorgente del rumore); `PlayerController` la implementa con le proprietà che ha già (stesso schema di `ISurfaceWalker`). È l'unica riga fuori corsia del task, assegnata dal PM (§5).
- `LockInteraction` estende o compone `Interactable`: progresso, rumore `Tool` di 2,2 m ogni 0,6 s (proprietà, valori di oggi), annullamento con `move_back`, eventi C# `Started`, `Progress(float)`, `Cancelled`, `Opened`. Nessun riferimento a camera e HUD: la prima persona la comanda il livello.
- Avanza in `_Process` come oggi (il passo fisico è del passo 8).

### 4.5 Passo 6 · Cablaggio nel prologo

- Nella scena, **modifiche puntuali**: script dei componenti sui nodi esistenti `PatrolRound` e `SearchPoints` (stessi nomi, stesse trasformazioni, stessi figli); nuovo nodo `Bell` (`AmbientNoiseSource`); nodo `Tutorial` con i sei `TutorialTrigger`; `LockInteraction` su `MerchantDoor`; `ObjectiveTracker`.
- `PrologueLevel` diventa un collegamento: `RunSeed.Begin()`, cottura della mesh di navigazione, eventi dei componenti → HUD e camera, allarme → ripartenza, fine → menu. **Restano identici i membri usati da `dev/`** (`DoorOpened`, `BellRinging`, `SecondsToBell` delegati ai componenti; `OnAlarm(Node)` privato con lo stesso nome; `After`). Obiettivo: nessun `_Process` con logica di gioco nel livello.
- `dev/scenes/KitSmoke.tscn`: pavimento, due muri, un `PatrolRoute` con una guardia, un `AmbientNoiseSource`, un `LockInteraction`, il giocatore; **nessuno script di livello**. Scenario `kit_works_without_a_level_script`: la campana suona, la serratura si apre, la guardia gira. È la prova del riuso.

### 4.6 Passo 7 · Scena di gioco e scena visiva (S1)

- Nuova `levels/prologue/prologue_visual.tscn`, istanziata nella scena del prologo come nodo `Visual`. Vi si spostano: tutte le `MeshInstance3D` figlie dei corpi di `World` (con i loro materiali, nella stessa posizione globale), i `CSGBox3D` `Look` delle superfici e `Flame` delle torce, il `WorldEnvironment`.
- Restano nella scena di gioco: corpi e `CollisionShape3D`, `Moon` e le `OmniLight3D` delle torce con `TorchFlicker` (sono luci di gioco), aree delle superfici, marcatori, componenti, giocatore, guardia, HUD.
- **Perché è sicuro:** la mesh di navigazione legge solo i collider statici (`geometry_parsed_geometry_type = 1`), il `LightSensor` e il `NoiseBus` usano raycast sui collider. Le partite identiche lo dimostrano.
- `SceneSeparationTests` (test nuovo, scandisce i `.tscn` di `levels/`): nella scena di gioco di un livello nessun nodo dichiarato di tipo `MeshInstance3D`, `CSG*`, `WorldEnvironment`, `GPUParticles3D`, `Decal`; nella scena `*_visual.tscn` nessun `CollisionObject3D`, `CollisionShape3D`, `Marker3D`, nessuna luce nel gruppo `stealth_light`, nessun CSG con `use_collision`. I nodi di scene istanziate (giocatore, guardia) non contano: le loro scene visive arrivano con M3 (CR-043).
- Guida §26: ricetta «spostare o aggiungere un muro» (collider nella scena di gioco, mesh nella visiva).

### 4.7 Passo 8 · FIX-007, tempo fisico (S4)

Parte solo quando il PM ha portato nel task la milestone con **M1.6 chiuso**: due cambi di partite non si sovrappongono mai (D-30, regola 1).

- `LockInteraction` e `AmbientNoiseSource` avanzano in `_PhysicsProcess`. I rumori della serratura vengono emessi dentro il passo fisico: gli ascoltatori fanno i loro raycast lì.
- **`NoiseBus` non si modifica** (è della corsia Gameplay): il criterio di FIX-007 si ottiene togliendo l'unico emettitore fuori passo, non mettendo in coda il bus.
- Scenario `noises_are_emitted_in_physics`: un ascoltatore di `NoiseBus.Emitted` in `dev/` conta le emissioni con `Engine.IsInPhysicsFrame()` falso in una partita completa del percorso di riferimento: **0**.
- Scenario `lock_time_is_fps_independent`: la stessa serratura a `--fixed-fps 60` e `144` dura lo stesso numero di passi fisici.
- Le partite possono cambiare (campana e serratura campionate a 60 Hz invece che a 144): `qualita` le rigenera nel passo 9; il banco a 50 semi deve restare entro **±5 punti** dal «prima» per ogni percorso (D-21) e dentro D-09.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `shared/level_kit/**`, `levels/**`; in `shared/player/PlayerController.cs` **solo** la dichiarazione di `ILockpicker`; `dev/LevelKitScenarios.cs` e `dev/scenes/KitSmoke.tscn` (nuovi); in `dev/Scenarios.cs` **solo** le righe di registrazione, in un blocco `// M1.8`; test nuovi (`LevelKitTests.cs`, `SceneSeparationTests.cs`); `dev/golden/windows/` solo nel passo 9 | `shared/actors/`, `shared/rules/`, `shared/senses/` (compreso `NoiseBus`), `shared/core/` (compreso `GameEvents`), `shared/ui/`, `frontend/`, `project.godot`, `localization/strings.csv` (si usano le chiavi esistenti), `dev/PlayabilityBench.cs`, `dev/DebugOverlay.cs`, `dev/golden/linux/` (del PM) |

**Proprietà.** La corsia Livelli possiede in questo task `shared/level_kit/` e `levels/`. Usa senza modificarli: `NoiseBus.Emit` e `NoiseBus.AmbientMask`, l'API pubblica di `Hud` e di `CameraRig`, il contratto `PatrolPath`/`SearchPath` di `Watchman`. La riga in `PlayerController` è un'assegnazione del PM: M1.7 non tocca `shared/player/`.

**Dividendo.**
- **Per M2 (interni, [Design n. 4](../../design/04-prologo-interni.md)):** il kit con cui si costruiscono le stanze; il prologo come esempio di livello senza logica propria.
- **Per la corsia Resa (M3):** la convenzione scena di gioco / scena visiva e il test che la fa rispettare a ogni livello futuro.
- **Per la corsia Gameplay:** `PatrolRoute` e `SearchPointSet` usabili nella scena di prova di M1.7 senza cambiare la guardia; partite indipendenti dagli FPS.
- **Per tutti:** la misura dei tempi e dei costi della prima coppia parallela (§9).

**Partite di riferimento.** Identiche dopo i passi 1–7. Il passo 8 può cambiarle, una sola volta, entro ±5 punti: eccezione assegnata dal PM alla corsia Livelli perché FIX-007 vive nel kit; nessun'altra corsia cambia le partite del prologo nello stesso momento.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso Jolt come da eccezione dichiarata) | `tools\verify.ps1` |
| A2 | Partite di riferimento **identiche** seme per seme dopo i passi 6 e 7 | `verify` sulla punta di `…-7` |
| A3 | Area raggiungibile 382 m², stessa forma | scenario `prologue_reachability` |
| A4 | `PrologueLevel` senza logica di campana, serratura, suggerimenti: nessun `_Process` con logica di gioco; membri usati da `dev/` invariati, `dev/` compila senza modifiche oltre il §5 | revisione, compilazione |
| A5 | Il kit funziona senza script di livello | scenario `kit_works_without_a_level_script` |
| A6 | Separazione delle scene rispettata nel prologo; una mesh aggiunta apposta alla scena di gioco fa fallire il test | `SceneSeparationTests` (collaudo con la modifica di prova, poi tolta) |
| A7 | Nessun rumore emesso fuori dal passo fisico | scenario `noises_are_emitted_in_physics`: 0 (prima: > 0) |
| A8 | Serratura indipendente dagli FPS | scenario `lock_time_is_fps_independent` |
| A9 | Dopo il passo 8: banco a 50 semi entro ±5 punti dal «prima» per ogni percorso e dentro D-09; partite Windows rigenerate | banco, `--update-golden` |
| A10 | Regole d'architettura esistenti verdi (`LevelKit` non usa `Player` né `Actors`) | `ArchitectureTests` |

## 7. Documentazione

Guida §23 (componenti del livello) e §26 (ricette: nuovo livello con il kit, spostare un muro con due scene) nei passi 6 e 7; Architettura §6.6, §7.3, §13.8 nel passo 6; un ADR nuovo «scena di gioco e scena visiva separate» nel passo 7; Guida §21 (tempo fisico dei rumori) nel passo 8. Righe del Changelog nei briefing; proposte per il Backlog (chiusura di FIX-007, CR-014 parte 1) nel rapporto.

## 8. Quando fermarsi

Oltre ai casi di `CLAUDE.md` §3:
- una partita cambia nei passi 1–7: è un difetto del cablaggio, non si rigenera nulla; si cerca la causa (ordine degli `_EnterTree`, fase della campana, area di un suggerimento che blocca qualcosa) e, se non si trova, ci si ferma;
- serve un evento nuovo in `GameEvents`, una modifica a `NoiseBus`, alla guardia o all'HUD: ci si ferma e lo si scrive nel rapporto (arbitra il PM);
- il committente ha modificato la scena del prologo nell'editor (`git diff` prima di toccarla): ci si ferma se le modifiche toccano i nodi del passo;
- il passo 8 sposta il banco oltre ±5 punti: nessuna taratura, si consegna il passo con le misure e si attende la decisione;
- la verifica del passo 7 mostra un nodo il cui ruolo è ambiguo (visivo o di gioco): resta nella scena di gioco e va nel rapporto.

## 9. Consegna

Branch `sub/…` pushati con i briefing in `docs/tasks/M1.8/sub/`; rapporto in `docs/tasks/M1.8/RAPPORTO.md` su `sub/m1.8/team-leader`, con in più **tempi e token per passo** e le occasioni in cui il Team Leader ha dovuto aspettare il PC occupato dall'altro Team Leader (D-30, regola 7). Banchi a 50 semi e `verify` completi **si alternano** con M1.7: il Team Leader B li annuncia nel file `docs/tasks/PC.md` (prima riga libera: chi, cosa, inizio) e li avvia solo se l'ultima riga dell'altro è chiusa.

Checklist di playtest proposta: partita completa a 60 Hz e a 144 Hz (serratura cronometrata); campana; suggerimenti nell'ordine di sempre; apertura di `KitSmoke` con F6; nell'editor, spostare una cassa e una mesh per vedere le due scene.

## 10. Scelte approvate

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Separare ora scena di gioco e scena visiva del prologo | **Sì, nel passo 7**, con il test che vale per ogni livello futuro. Costa mezza giornata adesso; rimandarla vorrebbe dire farla in M2, quando le corsie Livelli e Resa toccherebbero insieme la stessa scena | Solo la convenzione scritta, separazione in M2 sui moduli del kit (CR-042) |
| S2 | Contratto ronda/nascondigli | **Invariato** (`Node3D` con figli `Marker3D`): niente task di contratto, nessun file condiviso tra M1.7 e M1.8 | Interfaccia nuova letta dalla guardia (richiederebbe un passo della corsia Gameplay) |
| S3 | Eventi di obiettivo e suggerimenti | **Eventi C# dei componenti**, girati all'HUD dal livello; `GameEvents` invariato | Eventi in `GameEvents` (toccherebbe `shared/core/`, senza una corsia Piattaforma attiva) |
| S4 | FIX-007 | **Nel kit, senza toccare `NoiseBus`**, ultimo passo, dopo la chiusura di M1.6, con le partite che possono cambiare entro ±5 punti | Coda nel `NoiseBus` (della corsia Gameplay: andrebbe in M1.7 o dopo) |
| S5 | Prima persona della serratura | Resta istantanea come oggi; la transizione in tre tempi è di CR-046 (R7) | — |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 8 dicembre 2026 | Prima stesura | Committente, 8 dicembre 2026 |
| 8 dicembre 2026, sera | **Revisione 2** (da `REVISIONI.md`): area raggiungibile di riferimento 385 m² invece di 382; passo 1b ratificato (riga `Compile Include` per `shared/level_kit/rules/` nei test); sincronizzazione dalla milestone con `STATO.md` e `turni/m1.8.md` al posto di `PC.md`; passo 8 sbloccato dalla chiusura di M1.6 | Committente, 8 dicembre 2026 |
| 12 dicembre 2026 | Ordini di sincronizzazione S-3 (ripresa) e S-6 (regole di verifica D-37: controllo rapido per il passo 7, banco a 50 semi nella verifica finale) | Committente, 12 dicembre 2026 |
