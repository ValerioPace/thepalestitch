# Ordine di lavoro M1.7 · Due guardie, allarme condiviso, una sentinella solo-dati

| | |
|---|---|
| Stato | **Approvato** l'8 dicembre 2026 dal committente, con tutte le scelte del §10 |
| Milestone | M1 · Fondamenta modulari — [Piano §3, M1.7](../../PLAN.md) |
| Voci del backlog | CR-034 (prima parte), CR-035; dalla CR-015 il filtro dei passi degli alleati; la sentinella di CR-036 come prova di M1 — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-05, D-06, D-07, D-07b, D-08, D-09, D-10, D-16, D-17, D-21, D-22, D-29, **D-30**; scelte S1–S6 del §10, proposte dal PM, vincolanti con l'approvazione |
| Branch del task | `task/m1.7-due-guardie-e-sentinella`, creato dal PM da `milestone/m1-fondamenta-modulari` **dopo il merge di M1.6 nella milestone** (la corsia Gameplay cambia le partite un task alla volta); il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Gameplay** ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) · Team Leader A, in parallelo con M1.8 (corsia Livelli, Team Leader B) |
| Branch dei passi | `sub/m1.7/<agente>-<passo>`, più `sub/m1.7/team-leader` per il rapporto |
| Tipo | **Prologo: rifacimento puro** (partite identiche). **Cortile di prova: gameplay nuovo**, con partite di riferimento proprie (file nuovi) |
| Modalità | **Sequenziale** |
| Stima | 2½ giornate |

## 1. Obiettivo

La prova vera del riuso, criterio di uscita di M1: **due guardie che si passano l'allarme** attraverso i sensi, **una sentinella ottenuta solo con dati** e un **budget di prestazioni** misurato con dodici guardie. Il prologo non cambia: tutto si prova in un cortile di prova in `dev/`.

Perché adesso: M1.6 ha dato l'allerta a gradini su cui si appoggia il contagio; gli interni del prologo (momento F, [Design n. 4](../../design/04-prologo-interni.md)) e il capitolo 1 hanno bisogno di più guardie che collaborano senza barare.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Un cortile di prova con due guardie su ronde che si incrociano e una sentinella al cancello | F6 su `dev/scenes/GroupYard.tscn` |
| Una guardia che entra *in caccia* grida; l'altra, se la sente, arriva a controllare **il punto del grido**, non il punto in cui sei | Playtest con F3: linee del grido e di chi l'ha sentito |
| Le guardie non indagano più sui passi dei compagni | Playtest; scenario |
| Una guardia che vede un compagno perlustrare con la lanterna alzata diventa più inquieta | F3 (gradino di allerta) |
| La sentinella non lascia il posto ma si volta e perlustra vicino; nell'Inspector `sentry.tres` accanto a `watchman.tres`, con valori diversi | Editor |
| Nel rapporto: millisecondi e raycast per passo fisico con 12 guardie | Rapporto del Team Leader |

**Non cambia:** il prologo, le sue partite di riferimento, il suo banco.

## 3. Prima di cominciare

Passo 1, `qualita`, sulla punta del task: `verify` completo; banco del prologo a 50 semi (deve coincidere con la chiusura di M1.6); **costo per passo fisico di una guardia** nel prologo (raycast per passo, millisecondi di percezione, sensore di luce, navigazione, cervello), misurato sul PC: è la base di CR-035.

## 4. Passi

| # | Passo | Agente | Parte da | Branch | File |
|---|---|---|---|---|---|
| 1 | Misure del «prima»; cortile di prova | `qualita` | task | `sub/m1.7/qualita-1` | `dev/scenes/GroupYard.tscn`, `dev/GroupYard.cs` (nuovi), `dev/GroupScenarios.cs` (nuovo), registrazione in `dev/Scenarios.cs` |
| 2 | Sentinella solo-dati | `gameplay-ia` | `…-1` | `sub/m1.7/gameplay-ia-2` | `shared/actors/archetypes/**`, `shared/actors/brain/**`, `ArchetypeTests` |
| 3 | `AlertNetwork`: grida, contagio a vista, filtro dei passi alleati | `gameplay-ia` | `…-2` | `sub/m1.7/gameplay-ia-3` | `shared/actors/**`, `shared/rules/**`, test nuovi |
| 4 | Scenari del gruppo, banco del cortile, partite del cortile, F3 | `qualita` | `…-3` | `sub/m1.7/qualita-4` | `dev/GroupScenarios.cs`, `dev/DebugOverlay.cs`, `dev/golden/windows/group_*.json` |
| 5 | Scenario di carico e budget (CR-035) | `qualita` | `…-4` | `sub/m1.7/qualita-5` | `dev/scenes/LoadYard.tscn`, `dev/LoadScenario.cs` (nuovi), Guida |

### 4.1 Passo 1 · Cortile di prova

Una scena graybox chiusa da muri (principio CR-021), circa 30 × 20 m: due ronde di quattro punti che si incrociano al centro; un cancello con il posto della sentinella; due nascondigli bui (casse, un vicolo cieco); due torce e la luna; superfici paglia e ghiaia. Ronde e nascondigli con il **contratto attuale** (`Node3D` con figli `Marker3D` per `PatrolPath` e `SearchPath`): non si usano i componenti del kit, che M1.8 sta scrivendo. Uno script minimo `GroupYard.cs` in `dev/` fa ciò che fa il prologo per gli scenari (seme, mesh di navigazione, allarme → fine tentativo); non dipende da `levels/`.

### 4.2 Passo 2 · Sentinella solo-dati (S1)

- `ArchetypeDef` riceve un campo di dati per il modo di presidiare (`Patrol` o `Post`); `WatchBrain` lo legge dove oggi legge `Watchman.Sentry`. Il flag dell'istanza resta come forzatura per gli scenari esistenti, e vince se è vero.
- `sentry.tres` con i suoi profili (`sentry_senses.tres`, `sentry_gaze.tres`; l'allerta può riusare `watch_awareness.tres`). Valori proposti dal PM, vincolanti con l'approvazione: cono focale 24 m e 60° (più lungo e più stretto della guardia), periferia ±70° e 5 m, nessuna lanterna (le torce del posto bastano), sguardi in media ogni 7 s da calmo con il 70 % verso i nascondigli, perlustrazione entro 8 m dal posto.
- **Nessuna classe nuova** che estende `Brain` o `Actor`: è il senso di «solo con dati» del criterio di uscita di M1. Se `Decide` richiede davvero un ramo diverso oltre a «resta al posto», ci si ferma (§8).
- `ArchetypeTests`: tabella ufficiale dei valori della sentinella; validazione all'avvio; scenario `archetypes_are_valid` esteso.

### 4.3 Passo 3 · `AlertNetwork` (S2, S3, S6)

Tutto passa dai sensi: nessuna guardia conosce la posizione del giocatore se non l'ha percepita (Architettura §13.7).

1. **Grida.** Una guardia che entra *in caccia* (S2) o in allarme emette un rumore `NoiseKind.Voice` con `NoiseBus.Emit`, dalla propria posizione, con raggio dal suo archetipo (`ShoutRadius`, proposta 14 m, attenuato dai muri come ogni rumore). Una guardia della **stessa fazione** che lo sente sale almeno a *sospettoso* e va a indagare sul **punto del grido**; se era già in caccia, aggiunge quel punto ai nascondigli da perlustrare.
2. **Contagio a vista (S3).** Una guardia che vede nel proprio cono focale, con linea di vista libera, un compagno in indagine, perlustrazione o caccia (cioè con la lanterna alzata e il segno sopra la testa) sale di **un gradino**, al massimo fino a *sospettoso*. Una volta per compagno e per episodio.
3. **Filtro dei passi alleati.** I rumori `Footstep` la cui sorgente è un attore della stessa fazione si ignorano; le grida no.
4. **Fazione** come dato dell'archetipo (`Faction`, oggi `Watch` per entrambi). `AlertNetwork` è un registro per fazione, popolato in `_EnterTree`/`_ExitTree`, senza casualità e senza riferimenti al giocatore.
5. **Determinismo (G8).** Ciò che arriva da un compagno (grido o vista) si usa nel `Perceive` del passo **successivo**, per tutti, così l'ordine dei `Tick` non conta. Nessuna estrazione casuale nuova fuori da `Actor.Random`.
6. Regole pure in `shared/rules/` (`GroupRules`: gradino dopo un grido, gradino dopo la vista, tetto), con test.
7. `NoiseBus` e `GameEvents` **non si modificano** (S6): si usano `Emit`, `Emitted`, `AlarmRaised`, `AlertLevelChanged` come sono.

### 4.4 Passo 4 · Scenari, banco del cortile, partite, F3

Scenari nuovi in `dev/GroupScenarios.cs`: `shout_brings_the_ally` (l'alleato arriva al punto del grido entro un tempo), `shout_behind_walls_is_not_heard` (oltre il raggio o tre muri: l'alleato resta com'era), `ally_footsteps_are_ignored`, `seeing_ally_search_raises_alert`, `sentry_holds_post_and_glances`, `sentry_is_data_only` (la sentinella usa `WatchBrain`), `group_is_deterministic` (stesso seme due volte, stessa storia). Banco del cortile (G3): un percorso di riferimento e due negligenti (in piedi nella luce del cancello; attraversare il centro mentre le ronde si incrociano), 50 semi, soglie di D-09 a *normale* con avanzamento 0. Partite del cortile in `dev/golden/windows/group_*.json` (le Linux le genera il PM). F3: linea dal grido a chi l'ha sentito, gradino di allerta sopra ogni guardia.

### 4.5 Passo 5 · Carico e budget (CR-035, S4)

Scena `LoadYard` con 12 attori (9 guardie, 3 sentinelle) e il giocatore che segue un percorso scritto per 60 s. Si misurano per passo fisico: raycast di percezione e del sensore di luce, millisecondi di percezione, sensore, navigazione e cervello.

- **Budget in raycast** (deterministico, controllato dal `verify` ovunque): proposta del PM, media ≤ 12 raycast per attore per passo e picco ≤ 200 per passo con 12 attori; il valore definitivo è la misura × 1,5, scritto nella Guida.
- **Budget in tempo** (solo sul PC del committente, riportato e non bloccante): attori + sensi ≤ 2,0 ms per passo fisico con 12 attori.
- Nessuna ottimizzazione in questo task: se un budget è superato, si riporta dove va il tempo e si propone la voce (CR-017, frequenze ridotte).

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `shared/actors/**` (archetipi `.tres` nuovi compresi), `shared/rules/**`; `dev/scenes/GroupYard.tscn`, `dev/scenes/LoadYard.tscn`, `dev/GroupYard.cs`, `dev/GroupScenarios.cs`, `dev/LoadScenario.cs` (nuovi); in `dev/Scenarios.cs` **solo** le righe di registrazione, in un blocco `// M1.7`; `dev/DebugOverlay.cs`; `dev/golden/windows/group_*.json` (nuovi); test nuovi o di attori (`ArchetypeTests`, `GroupRulesTests`) | `shared/senses/` (compreso `NoiseBus`; `PerceptionComponent` invece sta in `shared/actors/components/` e si può modificare), `shared/core/` (`GameEvents`), `shared/level_kit/`, `levels/`, `shared/player/`, `shared/ui/`, `frontend/`, `project.godot`, `localization/`, `dev/PlayabilityBench.cs`, le partite del prologo (`dev/golden/*/reference.json`, `careless_*.json`), `dev/golden/linux/` |

**Proprietà.** La corsia Gameplay possiede attori, regole e archetipi. Usa senza modificarli `NoiseBus` (`Emit`, `Emitted`) e `GameEvents`. Il contratto `PatrolPath`/`SearchPath` resta quello di oggi: M1.8 vi aggancia `PatrolRoute` e `SearchPointSet` senza cambiarlo.

**Dividendo.**
- **Per la corsia Livelli (M2):** più guardie che collaborano in qualunque livello, configurate con i soli dati; la trappola del momento F (due guardie che entrano gridando) e la sentinella per il capitolo 1.
- **Per la corsia Resa (M3):** il budget di raycast e di millisecondi da cui partono i budget di rendering (CR-048); l'evento del grido a cui agganciare l'animazione (Design n. 2 §6.2).
- **Per il level design:** quante guardie regge una scena.

**Partite di riferimento.** Quelle del prologo **identiche** (con una sola guardia, la rete non deve cambiare nulla); quelle del cortile nascono con questo task.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (eccezione Jolt dichiarata) | `tools\verify.ps1` |
| A2 | Partite del prologo **identiche** seme per seme | `verify` |
| A3 | Banco del prologo invariato (stessi numeri della chiusura di M1.6) | banco a 50 semi |
| A4 | Due guardie si passano l'allarme solo attraverso i sensi | `shout_brings_the_ally`, `shout_behind_walls_is_not_heard` |
| A5 | Nessuna indagine sui passi dei compagni | `ally_footsteps_are_ignored` |
| A6 | Contagio a vista di un gradino, tetto *sospettoso* | `seeing_ally_search_raises_alert`, `GroupRulesTests` |
| A7 | Sentinella **solo con dati**: nessuna classe nuova, differenze solo in `.tres` | `sentry_is_data_only`, revisione del diff |
| A8 | G3 per la sentinella e per il gruppo: riferimento ≥ 80 %, negligenti ≤ 10 % su 50 semi nel cortile | banco del cortile |
| A9 | Determinismo del gruppo: due `verify` consecutivi, partite del cortile identiche | `group_is_deterministic`, `verify` |
| A10 | Budget in raycast con 12 attori rispettato e controllato dal `verify`; tempi riportati | `LoadScenario`, rapporto |
| A11 | Regole d'architettura verdi; nuova regola: `AlertNetwork` e `GroupRules` non conoscono `Player` | `ArchitectureTests` (regola in un file di test nuovo) |

## 7. Documentazione

Architettura §13.7 (rete d'allarme) e §13.4 (archetipi, campo `Post` e `Faction`) nei passi 2 e 3; Guida §22 (attori: grida, contagio, filtro dei passi, sentinella) nel passo 3; Guida, nuova sezione «Budget di prestazioni» nel passo 5. Righe del Changelog nei briefing; proposte per il Backlog (CR-034 parte 1, CR-035, la parte di CR-015 sui filtri) nel rapporto.

## 8. Quando fermarsi

Oltre ai casi di `CLAUDE.md` §3:
- una partita del prologo cambia: la rete o il filtro hanno effetti anche con una guardia sola (un'estrazione casuale in più, un ascolto della propria voce): è un difetto, si cerca e non si rigenera;
- serve una modifica a `NoiseBus`, a `GameEvents`, al giocatore o al kit di livello: ci si ferma e si scrive nel rapporto (arbitra il PM; il kit è di M1.8, in corso);
- la sentinella richiede una classe nuova: ci si ferma con l'analisi;
- il banco del cortile non rispetta D-09: si può ritoccare **la disposizione del cortile** (è una scena di prova) al massimo una volta, mai i numeri degli archetipi della guardia; poi ci si ferma;
- un budget è superato di oltre due volte: si consegna con la misura, senza ottimizzare.

## 9. Consegna

Branch `sub/…` pushati con i briefing in `docs/tasks/M1.7/sub/`; rapporto in `docs/tasks/M1.7/RAPPORTO.md` su `sub/m1.7/team-leader`, con **tempi e token per passo** e le attese per il PC occupato dall'altro Team Leader. Banchi a 50 semi, `verify` completi e scenario di carico **si alternano** con M1.8: il Team Leader A li annuncia in `docs/tasks/PC.md` e li avvia solo se l'ultima riga dell'altro è chiusa. Lo scenario di carico non gira insieme a nient'altro: misurerebbe il PC occupato.

Checklist di playtest proposta (gameplay nuovo, consegna per il committente): nel cortile, farsi sentire da una guardia lontana dall'altra e guardare il grido con F3; passare vicino alla sentinella in ombra e in luce; restare fermi mentre le due ronde si incrociano; aprire `sentry.tres` e cambiare un valore.

## 10. Scelte approvate

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Sentinella | **Solo dati** (`Post` nell'archetipo), nessun `SentryBrain` | `SentryBrain` che ridefinisce `Decide` (come nel Piano): una classe in più, criterio di M1 rispettato solo a metà |
| S2 | Quando si grida | **All'ingresso in caccia e all'allarme** | Solo all'allarme (che oggi chiude la partita: il contagio non si vedrebbe mai) |
| S3 | Contagio a vista | **Un gradino, fino a *sospettoso***: la vista di un compagno non manda mai in caccia | Fino a *in caccia* |
| S4 | Budget | Raycast nel `verify` (deterministico), millisecondi solo sul PC e non bloccanti; numeri al §4.5 | Millisecondi bloccanti anche nel `verify` (instabili in un PC condiviso con l'altro Team Leader) |
| S5 | Il prologo resta con una guardia | **Sì** in M1.7; la seconda guardia arriva nel momento F degli interni (M2, [Design n. 4](../../design/04-prologo-interni.md)) | Seconda guardia già nella strada (cambierebbe il level design e le partite) |
| S6 | `NoiseBus` e `GameEvents` | **Invariati** in M1.7 | Estenderli (contratto da concordare prima con M1.8) |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 8 dicembre 2026 | Prima stesura | Committente, 8 dicembre 2026 |
| 8 dicembre 2026, sera | **Revisione 2 · sincronizzazione dalla milestone.** Al posto di `docs/tasks/PC.md` (§9) valgono `docs/tasks/STATO.md` sulla milestone e il file dei turni della corsia, `docs/tasks/turni/m1.7.md` su questo task ([CLAUDE.md §3](../../../CLAUDE.md)). Prima di ogni banco, `verify` o carico il Team Leader A legge i turni degli altri task aperti elencati in `STATO.md` e parte solo se le loro ultime righe sono chiuse; lo scenario di carico richiede che tutte le righe degli altri siano chiuse per tutta la sua durata | Committente, 8 dicembre 2026 (principio di sincronizzazione) |
