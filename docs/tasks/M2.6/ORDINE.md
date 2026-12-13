# Ordine di lavoro M2.6 · Punti di controllo (D-12)

| | |
|---|---|
| Stato | **Approvato il 13 dicembre 2026** dal committente, con le scelte S1–S4 del §10 come proposte dal PM · *In esecuzione* (Team Leader in sessione cloud, D-38) |
| Milestone | M2 · Prologo completo — [piano dei task](../M2/PIANO.md) §2, scheda M2.6 |
| Voci del backlog | CR-006 prima parte (punti di controllo; file JSON e «Riprendi» restano a M6) — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-12, **D-41** (S-C: stato di inizio sezione in memoria, nessun file), D-37, D-44 (Godot 4.7.2), D-10, D-21, D-29, D-30; rilievi §2 (`net10.0`), G-3, M-03 della [verifica del 12 dicembre](../../VERIFICA-2026-12-12.md); ADR-021, ADR-022. Nessuna decisione aperta |
| Branch del task | `task/m2.6-punti-di-controllo`, creato dal PM da `milestone/m2-prologo-completo` (punta `0876cb3` o successiva); il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Piattaforma** · Team Leader A, in parallelo con M2.4 (Livelli, Team Leader B) dalla stessa punta ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) |
| Branch dei passi | `sub/m2.6/<agente>-<passo>`, più `sub/m2.6/team-leader` per il rapporto |
| Tipo | **Partite identiche** (rifacimento: framework e componente nuovo che il banco della strada non attraversa) |
| Modalità | Sequenziale, con un **punto di attesa** prima del passo 3 (§4.3) |
| Stima | **1½ giornate di lavoro**, 2 di calendario (§4.4) |

**Nota.** La scheda del piano parla ancora di «salvataggio JSON versionato in `user://saves/`»: prevale **D-41** (13 dicembre 2026). In questo task nessun file viene scritto; il formato su disco arriva con «Riprendi» in M6 e leggerà lo stesso valore di sezione.

## 1. Obiettivo

Chi viene catturato riparte dall'ultimo punto di controllo raggiunto, non dall'inizio del livello; nessun salvataggio libero (D-12). Il punto è uno **stato di inizio sezione dichiarato** (G-3), tenuto in memoria per la partita corrente (D-41): lo stesso da cui partirà il banco per sezioni di M2.5. Prima, nel passo 1, il controllo rapido di D-37 diventa un comando (`verify -Quick`) e il progetto passa a `net10.0`, perché .NET 8 è fuori supporto dal 10 novembre 2026.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Nel cortile di prova, catturato dopo un punto di controllo, si riparte da lì con le guardie al loro inizio; prima di ogni punto, dall'inizio | F6 su `dev/scenes/GroupYard.tscn`; F3 mostra `sezione <id>` accanto al seme |
| Tornato al menu e rientrato, il livello riparte dall'inizio | Stessa scena, dal menu di pausa |
| `tools\verify.ps1 -Quick -Scenarios <nomi>` esegue il controllo rapido di `CLAUDE.md` §5.1, con la durata misurata | Rapporto |
| Il progetto compila per `net10.0` (C# 14) | Rapporto, `.csproj` |

**Non cambia:** il prologo (nessun punto di controllo nella strada, la casa non c'è ancora), comandi, guardie, partite di riferimento di prologo e cortile, banco, `project.godot` (nessun autoload nuovo: la memoria è una classe statica di soli valori, §4.2).

## 3. Prima di cominciare

Passo 1, `qualita`, sulla punta del task, con il turno del PC nel registro `docs/tasks/turni/m2.6.md`: `verify` completo (`net8.0`) con numero di test, numero di controlli, durata totale e durata del passo degli scenari; esito delle partite di riferimento. È il «prima» di A2 e A3. Il banco **non** si rimisura: vale la riga di M1.8 in `STATO.md` §5 (nessun cambio di partite). Per il passo 1 serve il `verify` completo due volte (prima e dopo `net10.0`); per gli altri passi basta il controllo rapido.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | `verify -Quick`, `-Runs`, elenco di scenari; `net10.0` | `qualita` | A | task | `sub/m2.6/qualita-1` | `tools/verify.ps1`, `tools/verify.sh`, `tools/setup-cloud.sh`, `dev/ScenarioRunner.cs`, `thepalestitch_project/The Pale Stitch.csproj`, `tests/ThePaleStitch.Tests/ThePaleStitch.Tests.csproj`; Guida §9.6, §29; Architettura §2, §10.2 |
| 2 | Memoria dei punti di controllo (`Core`) | `kit-di-livello` | B | `sub/m2.6/qualita-1` | `sub/m2.6/kit-di-livello-2` | `shared/core/Checkpoints.cs` (nuovo), `shared/core/SceneRouter.cs` (solo `ChangeScene`), `tests/…/Tests/CheckpointsTests.cs` (nuovo), riga di collegamento nel `.csproj` dei test; Guida §26; Architettura §6.1, §6.6, §13.8, §11 |
| — | **Punto di attesa:** ordine di sincronizzazione del PM con il passo 1 di M2.4 (`LevelAttempt`) nella milestone | Team Leader | — | — | — | — |
| 3 | Aggancio a `LevelAttempt` (3a), prova sul cortile, scenari, F3 (3b) | `kit-di-livello` · `qualita` | C | task con 1–2 uniti e la sincronizzazione eseguita; 3b da 3a | `sub/m2.6/kit-di-livello-3a`, `sub/m2.6/qualita-3b` | `shared/level_kit/LevelAttempt.cs` (≤ 3 righe, §4.3), `shared/level_kit/Checkpoint.cs` (nuovo: usa `LevelAttempt`, quindi dopo la sincronizzazione), `dev/GroupYard.cs` (solo `SectionStarted`), `dev/scenes/GroupYard.tscn` (solo nodi sotto `Sections`), `dev/CheckpointScenarios.cs` (nuovo), blocco `// M2.6` di `dev/Scenarios.cs`, `dev/ScenarioContext.cs`, `dev/DebugOverlay.cs` (una riga), `ArchitectureTests` (una regola); Guida §29 |

**Agenti.** Il passo 3 ha due metà: **3a** `kit-di-livello` (le tre righe di `LevelAttempt.cs`, `Checkpoint.cs`, le righe di `GroupYard.cs`, branch `sub/m2.6/kit-di-livello-3a`) e **3b** `qualita` (scena del cortile, scenari, F3, regola d'architettura, branch `sub/m2.6/qualita-3b`, che parte da 3a e lo verifica). Non esiste un subagente di piattaforma e per tre passi non se ne crea uno (§10, S4). L'ordine **assegna esplicitamente** a `kit-di-livello` i due file di `shared/core/` del passo 2 (oggi li legge soltanto) e a `qualita` script, `.csproj` e `ScenarioRunner.cs` del passo 1 e `DebugOverlay.cs` del passo 3. `gameplay-ia` non lavora in questo task.

### 4.1 Passo 1 · Controllo rapido e `net10.0`

Due commit nello stesso branch, in quest'ordine.
- **Controllo rapido (D-37).** `tools/verify.ps1 -Quick [-Scenarios a,b] [-Runs N]` e `tools/verify.sh --quick [--scenarios=a,b] [--runs=N]` eseguono esattamente `CLAUDE.md` §5.1: build `-warnaserror`, test unitari, importazione (serve a un worktree nuovo), partite di riferimento (`playability_reference`, `playability_careless`, `group_playability`, 10 semi), gli scenari passati per nome, controllo delle righe `ERROR`/`WARNING` con l'eccezione di Jolt già dichiarata. Nessun altro scenario: restano fuori per costruzione quelli lunghi d'attesa (`playability_dawdling`, `playability_by_difficulty`, `alert_*`, `load_twelve_actors`…). Esito finale `QUICK: GREEN` / `QUICK: RED` e durata stampata. Senza `-Quick` il `verify` resta com'è; `-Runs N` passa `--runs=N` al runner in entrambi i modi (banco in due tempi: 30, poi 50). L'elenco delle partite di riferimento sta in un solo punto per script, identico nei due.
- `dev/ScenarioRunner.cs`: `--scenario=` accetta un elenco separato da virgole; ogni elemento resta un «contiene» come oggi (Guida §29.2) e uno scenario che corrisponde a più elementi gira una volta sola. Nessun'altra modifica al runner.
- **`net10.0`.** `TargetFramework` `net10.0` nei due `.csproj`; si toglie la riga condizionale Android (`net9.0`, che con `net10.0` sarebbe un passo indietro; nessuna esportazione Android è prevista). `global.json` resta 10.0.100 con `latestFeature`; nessun `LangVersion` esplicito (C# 14 è il predefinito). `tools/setup-cloud.sh`: via i pacchetti 8.0 (`dotnet-targeting-pack-8.0`, `aspnetcore-targeting-pack-8.0`, `dotnet-runtime-8.0`, `aspnetcore-runtime-8.0`) e il controllo che li cerca; resta `dotnet-sdk-10.0`. Godot resta 4.7.2 (D-44).
- Prova: `verify` completo dopo il cambio, partite identiche seme per seme su Windows; il PM ripete su Linux con `tools/setup-cloud.sh --verify` (partite in `dev/golden/linux/`, che il Team Leader non tocca).

### 4.2 Passo 2 · Memoria (e, al passo 3, il componente)

- **`ThePaleStitch.Core.Checkpoints`** (`shared/core/Checkpoints.cs`), classe statica **senza Godot**, collegata nel progetto dei test come `PhysicsLayers.cs`. Tiene un solo valore, `SectionStart(string ScenePath, string SectionId, int Order)`, oppure nessuno. Regole: `Reach(scene, id, order)` registra solo se `order` supera quello tenuto per la stessa scena (tornare indietro non fa regredire); `For(scene)` dà l'id tenuto per quella scena o `null`; `SceneChanging(path)` svuota se `path` è diverso dalla scena tenuta; `Clear()`. Solo stringhe e interi: nessun nodo, nessuna risorsa (ADR-022). Test in `CheckpointsTests`.
- **`SceneRouter.ChangeScene`**: una riga, `Checkpoints.SceneChanging(scenePath)` prima del cambio. Così la ripartenza dopo una cattura (`Restart`, stessa scena) conserva il punto, e ogni altra uscita (menu, fine del livello, livello successivo) lo cancella. Nessun'altra modifica a `shared/core/`.
- **`ThePaleStitch.LevelKit.Checkpoint`** (`shared/level_kit/Checkpoint.cs`, `Node3D`): l'**unico file nuovo del kit** che la corsia A crea, concordato dal PM con la corsia B. È solo una **zona d'innesco** per le sezioni che non cominciano con un fatto scritto: nella **scena di gioco** (ADR-021), proprietà `SectionId` (l'id di un `LevelSection` di M2.4), `Size` (box attorno al nodo), `PlayerPath` (`NodePath` del corpo del giocatore: il kit non usa `ThePaleStitch.Player`), `AttemptPath` (il `LevelAttempt` del livello). In `_PhysicsProcess`, quando il corpo entra nella zona, chiama una volta `LevelAttempt.EnterSection(SectionId)`. **Nessun corpo fisico** (niente `Area3D`): la simulazione di Jolt non vede il nodo. Dopo una cattura non scatta più. **Non** sposta il giocatore e non applica stato: lo fa il livello su `SectionStarted`, con il `LevelSection` di M2.4 (arbitrato del PM, §4.3).
- **Determinismo (G-3).** Nessuna istantanea: la scena si ricarica intera e il giocatore parte dal marcatore; seme nuovo a ogni tentativo come oggi (D-10, `RunSeed.Begin` nel ciclo del tentativo), generatori per attore da `RunSeed.For` invariati. La coppia **(seme, sezione)** riproduce il tentativo: con `RunSeed.Forced` è esattamente ciò che userà il banco per sezioni.

### 4.3 Punto di attesa e passo 3 · Prova sul cortile

**Attesa.** Il passo 3 parte solo dopo l'ordine di sincronizzazione del PM in `STATO.md` §2 che porta nel task la milestone con il passo 1 di M2.4 unito (`LevelAttempt` nel kit, usato dal cortile e dal prologo). Se all'arrivo al passo 3 l'ordine non c'è, il Team Leader si ferma lì: rapporto **parziale** con i passi 1–2 uniti e verificati, stato *In attesa di sincronizzazione*. Non si scrive un ciclo del tentativo proprio e non si duplica `LevelAttempt`.

**Arbitrato del PM con M2.4 (13 dicembre 2026): un solo contratto di sezione.** Lo stato di inizio sezione è il `LevelSection` di M2.4 (`LevelAttempt.SectionsPath`, `EnterSection`, `SectionStarted`, `RequestedSection`); M2.6 non ne crea un secondo. **Ogni sezione dichiarata è un punto di controllo:** nel prologo `EnterSection("house")` (serratura aperta) e `EnterSection("trap")` (fine del momento E), scritte da M2.4, diventano i due punti di D-12 senza altri nodi. Per questo il passo 3 ha un'**eccezione dichiarata** su `shared/level_kit/LevelAttempt.cs`, al massimo tre righe: (a) all'avvio, se `RequestedSection` è vuota, la sezione richiesta è `Checkpoints.For(scena)`; (b) in `EnterSection(id)`, `Checkpoints.Reach(scena, id, ordine)`, dove l'ordine è l'indice del `LevelSection` tra i figli di `Sections`. Dopo il merge dei passi 1–2 di M2.4 nella milestone, la corsia B non modifica `LevelAttempt.cs` senza un ordine del PM. `LoadAtSection` imposta `RequestedSection` (il banco non passa dalla memoria).

- `dev/scenes/GroupYard.tscn`: sotto il nodo `Sections` creato da M2.4 due `LevelSection` lungo il percorso di riferimento del cortile, a metà e prima dell'uscita, e due `Checkpoint` che li innescano. Nessun altro nodo cambia.
- `dev/GroupYard.cs`: su `SectionStarted` il giocatore va sul marcatore della sezione (`ResetPhysicsInterpolation()`) e si stampa `[run] section <id> seed <n>`; eccezione assegnata dal PM, solo queste righe (M2.4 non tocca più il file dopo il passo 1).
- `dev/ScenarioContext.cs`: `Load` chiama `Checkpoints.Clear()` (ogni partita del banco parte dall'inizio, anche se la precedente ha raggiunto un punto); `LoadAtSection(path, sectionId, order, seed)` registra la sezione e carica: è il **dividendo per il banco per sezioni di M2.5**.
- Scenari nuovi in `dev/CheckpointScenarios.cs`: `checkpoint_restart_from_reached_point` (punto 1 raggiunto, allarme vero, ripartenza tramite `LevelAttempt`: giocatore entro 0,1 m dal marcatore, guardie nelle posizioni d'inizio della scena, una riga `[run] section`); `checkpoint_unreached_restarts_from_start`; `checkpoint_does_not_regress` (punto 2 poi di nuovo la zona del punto 1: si riparte dal 2); `checkpoint_cleared_when_leaving_level` (menu, poi cortile: dall'inizio); `section_start_is_deterministic` (due caricamenti da `LoadAtSection` con lo stesso seme: tracce di giocatore fermo e guardie identiche per 20 s simulati). Ognuno con il suo `--negative` dove ha senso (Guida §29.2).
- `dev/DebugOverlay.cs`: `sezione <id>` accanto al seme nel pannello F3.
- `ArchitectureTests`: `shared/core/` non usa `ThePaleStitch.LevelKit` né `ThePaleStitch.Player`.
- Se il cablaggio richiede in `LevelAttempt` più delle tre righe dichiarate (un evento, un ordine diverso fra seme e `_Ready`), ci si ferma: la fa la corsia B su richiesta del PM.

**Punti di D-12 nel prologo.** Con l'arbitrato sopra non servono nodi nuovi: le sezioni `house` e `trap` di M2.4 sono i due punti appena l'aggancio di M2.6 è nella milestone. M2.5 completa lo stato di inizio della trappola (guardie, campana) e lo usa nel banco. M2.6 non tocca `levels/`.

### 4.4 Stima

La scheda contava 2 giornate con il file JSON; la verifica (M-03) toglie mezza giornata con D-41 e vi comprende già `verify -Quick` e `net10.0`. Passo 1 ½ g (due `verify` completi), passo 2 ½ g, passo 3 e verifica finale ½ g: **1½ giornate di lavoro**. Il calendario sale a 2 per l'attesa del passo 1 di M2.4 (circa mezza giornata dal suo avvio), coperta dai passi 1–2.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| I file della tabella del §4, nelle parti indicate; briefing in `docs/tasks/M2.6/sub/`; registro `docs/tasks/turni/m2.6.md` | tutto il resto; in particolare `shared/senses/`, `shared/actors/`, `shared/rules/`, `shared/player/` (compresi `CameraRig` e `PlayerController`), `shared/ui/`, `levels/`, `shared/level_kit/` salvo `Checkpoint.cs` e le tre righe di `LevelAttempt.cs` (il file è di M2.4, come `LevelSection.cs` e `InteriorZone.cs`), `dev/PlayabilityBench.cs`, `dev/GroupBench.cs`, `dev/golden/` (le Windows non si rigenerano, le Linux sono del PM), `project.godot`, `global.json`, `docs/tasks/M2.4/` |

**Proprietà.** La corsia Piattaforma possiede in questo task gli script di `tools/`, i due `.csproj`, `Checkpoints` in `Core` e `Checkpoint` nel kit. Usa senza modificarli: `LevelAttempt` (M2.4), `RunSeed`, `GameEvents.AlarmRaised`, `SceneRouter.Restart`. Il PM arbitra `SceneRouter.cs` con M2.2, che più avanti vi aggiunge l'overload di `GoTo`: righe diverse, nessun task insieme.

**Dividendo.** Per B: il componente `Checkpoint` e la ricetta della Guida per mettere un punto in un livello (casa in M2.4, tetti in M2.7). Per A: `LoadAtSection` e lo stato di sezione come inizio del banco per sezioni (M2.5, M2.8). Per tutti: `verify -Quick` a ogni passo (D-37) e `net10.0`. Per M6: il valore `SectionStart` che il file di «Riprendi» salverà.

**Partite di riferimento.** Identiche seme per seme su prologo e cortile, con `net10.0` e con i punti nel cortile (nessun corpo fisico; `Load` svuota la memoria).

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso di Jolt come da eccezione) | `tools\verify.ps1` sul task integrato |
| A2 | Partite di riferimento identiche seme per seme dopo `net10.0` e a fine task, su Windows e su Linux | `verify` (Team Leader); `setup-cloud.sh --verify` (PM) |
| A3 | `-Quick`/`--quick` esegue solo i cinque elementi di §5.1, stesso elenco di scenari nei due script, nessuno scenario lungo; durata riportata accanto a quella del `verify` completo | `scenarios.md` dei due modi, rapporto |
| A4 | Nessun `net8.0` né pacchetto 8.0 nel repository; build con 0 avvisi | `grep`, build |
| A5 | Regole della memoria: registra, non regredisce, sopravvive alla ripartenza della stessa scena, si svuota cambiando scena | `CheckpointsTests` |
| A6 | Cattura dopo un punto → si riparte da lì; prima di ogni punto o dopo il menu → dall'inizio | `checkpoint_restart_from_reached_point`, `checkpoint_unreached_restarts_from_start`, `checkpoint_does_not_regress`, `checkpoint_cleared_when_leaving_level` |
| A7 | Inizio di sezione riproducibile dalla coppia (seme, sezione) | `section_start_is_deterministic` |
| A8 | Nessun file scritto, nessun globale che tiene nodi o risorse; `scene_reload_survives_gc` verde | revisione del diff, scenario |
| A9 | `Core` non usa `LevelKit` né `Player`; il kit non usa `Player` | `ArchitectureTests` |
| A10 | `project.godot` invariato; nessun pacchetto, programma o componente aggiuntivo (G11) | revisione del diff |

## 7. Documentazione

Passo 1: Guida §9.6 (`net10.0`, C# 14, motivo) e §29 (`-Quick`/`--quick`, `-Runs`, elenco in `--scenario`, banco in due tempi con i comandi); Architettura §2 (C# 14, `net10.0`) e §10.2. Passo 2: Guida §26, ricetta «mettere un punto di controllo in un livello» (ogni sezione dichiarata è un punto; zona `Checkpoint` per le sezioni senza un fatto scritto); Architettura §6.1 (`Checkpoints`), §6.6 e §13.8 (riga `Checkpoint` nella tabella), §11 **ADR-024** «Punti di controllo come stato di sezione in memoria» (D-41, G-3; ADR-023 è il tentativo del livello di M2.4). Passo 3: Guida §29.2 e §29.4 (scenari nuovi, `LoadAtSection`). Righe del Changelog nei briefing. Proposte nel rapporto: `CLAUDE.md` §5.1 e §5.2 con il comando `-Quick`; nota di ripresa (SDK 10.0.405); CR-006 divisa in prima parte chiusa e seconda (file e «Riprendi») a M6.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- con `net10.0` una partita cambia, o `Godot.NET.Sdk/4.7.2` dà un avviso o un errore che non si risolve nel perimetro: si consegna il commit del controllo rapido, si torna a `net8.0` nel branch e ci si ferma con il log (decide il PM; nessun `NoWarn`);
- il passo 3 arriva prima dell'ordine di sincronizzazione con `LevelAttempt`: rapporto parziale (§4.3);
- il cablaggio richiede di toccare `LevelAttempt`, `CameraRig`, `PlayerController` o `levels/`: ci si ferma, arbitra il PM;
- le partite del cortile cambiano dopo l'aggiunta dei punti: nulla si rigenera; si cerca la causa (ordine di `_Ready`, memoria non svuotata);
- lo stato di inizio sezione richiede di salvare qualcosa oltre (scena, sezione, ordine): è una scelta, non si improvvisa;
- il contratto di sezione di M2.4 arrivato nella milestone differisce da quello citato qui (nomi, ordine di `SectionStarted`): ci si ferma, il PM riallinea l'ordine.

## 9. Consegna

Branch `sub/m2.6/qualita-1`, `sub/m2.6/kit-di-livello-2`, `sub/m2.6/kit-di-livello-3a`, `sub/m2.6/qualita-3b` pushati con i briefing in `docs/tasks/M2.6/sub/`; rapporto in `docs/tasks/M2.6/RAPPORTO.md` su `sub/m2.6/team-leader`, con l'hash della sincronizzazione eseguita, la durata del controllo rapido e del `verify` completo, i tempi divisi tra produzione e qualità (D-37) e le attese del PC per i turni con M2.4.

Checklist di playtest proposta: F6 sul cortile; farsi prendere prima del primo punto (si riparte dall'inizio), dopo il primo e dopo il secondo (si riparte da lì, F3 mostra la sezione, la camera è già sul giocatore); tornare indietro nella zona del primo e farsi prendere (si riparte dal secondo); menu di pausa → menu → cortile (dall'inizio); una partita del prologo dal menu (nulla è cambiato).

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Dove si prova il meccanismo | **Cortile `GroupYard`** (scena di `dev/`, già con `LevelAttempt`, nessun conflitto con la casa) | Strada del prologo (toccherebbe `levels/`, della corsia B, mentre M2.4 la cambia) |
| S2 | Avviso a schermo al raggiungimento | **Nessuno in M2.6** (solo F3 e log); si decide nel primo playtest del prologo completo | Una riga discreta nell'HUD con chiave in `strings.csv` |
| S3 | Chi cabla i due punti di D-12 | **Nessuno a parte**: ogni sezione dichiarata di M2.4 è un punto di controllo (arbitrato del PM, §4.3); M2.5 completa lo stato di F | Marcatori `Checkpoint` separati dalle sezioni |
| S4 | Subagente di piattaforma | **Non ora**: i file di `Core` e degli strumenti assegnati per nome a `kit-di-livello` e `qualita` | Nuovo `.claude/agents/piattaforma.md` (utile da M6: salvataggi, menu, esportazione) |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | Prima stesura; arbitrato del PM con M2.4: un solo contratto di sezione (`LevelSection` di M2.4), ogni sezione dichiarata è un punto di controllo; `Checkpoint` solo zona d'innesco, passo 3 in 3a e 3b | Committente, 13 dicembre 2026 |
