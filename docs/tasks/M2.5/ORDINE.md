# Ordine di lavoro M2.5 · La trappola (momento F) e il banco per sezioni

| | |
|---|---|
| Stato | **Approvato il 13 dicembre 2026** dal committente, con le scelte S1–S4 del §10 come proposte dal PM |
| Milestone | M2 · Il prologo completo — [piano dei task](../M2/PIANO.md) §2, scheda M2.5 |
| Voci del backlog | CR-034 resto (grida tra compagni dentro un interno, caccia senza conoscere la posizione); banco per sezioni (criterio d'uscita di M2, Roadmap §4); [Design n. 4](../../design/04-prologo-interni.md) §3 F e §4 — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-05, D-06, D-09, D-10, D-11 (punti 1, 5, 8), D-12, D-21, D-22, D-29, D-30, D-37, **D-41**, **D-43**; G3, G4, G8; ADR-021, ADR-022; arbitrato del PM del 13 dicembre 2026 («ogni sezione dichiarata è un punto di controllo», M2.4 §4.1, M2.6 §4.3); regole 1 e 2 del piano §3 |
| Branch del task | `task/m2.5-la-trappola`, creato dal PM da `milestone/m2-prologo-completo` quando l'ordine è approvato e **M2.4, M2.6 e M2.9 sono uniti** nella milestone; il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Gameplay** · Team Leader A; in parallelo con M2.10 (Livelli, B) e M2.1 (Resa, C) |
| Branch dei passi | `sub/m2.5/<agente>-<passo>`, più `sub/m2.5/team-leader` per il rapporto |
| Tipo | **Cambio di gameplay delle sole sezioni nuove** (interno D–E e trappola F): partite rigenerate solo lì; **strada identica seme per seme** |
| Modalità | **Parallela a gruppi** (A: 1–2; B: 3; C: 4–5) |
| Stima | **3 giornate** |

## 1. Obiettivo

Spenta la candela, la campana dell'abbazia suona **a martello** e copre i passi; dopo un tempo scritto due guardie della ronda gridano alla porta, entrano e salgono con le lanterne, **in caccia senza sapere dove sia il giocatore**, gridandosi tra loro. La via è una sola: corridoio, camera, abbaino. Con il **banco per sezioni** (strada, interno D–E, trappola F) ogni sezione ha il suo percorso di riferimento e la trappola i suoi negligenti: è il criterio d'uscita di M2. Dipende da M2.4 (casa, sezioni), M2.6 (punti di controllo, `LoadAtSection`) e M2.9 (sensi e tappe per piano).

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Finito il momento E, la campana suona senza pause (HUD della campana acceso); gli anelli dei passi si restringono e restano stretti | Playtest con gli anelli del rumore |
| 5 s prima dell'ingresso, il sottotitolo delle grida alla porta («Murder! The merchant!» / «All'assassino! Il mercante!»); a 20 s (30 s a *principiante*) due guardie entrano dalla porta del mercante, in caccia | Playtest in due lingue e a due gradi |
| Le guardie cercano stanza per stanza; le lanterne salgono dal vano della scala e illuminano il corridoio a ondate; tra loro si gridano (`AlertNetwork`) | Playtest, F3 (stato e livello d'allerta) |
| Catturato in F si riparte dallo studio buio, campana a martello, guardie di nuovo fuori dalla porta | Playtest (punto di controllo `trap`) |
| Il banco stampa una tabella per sezione: riferimento e negligenti, con D-09 per F | Rapporto |

**Non cambia:** la strada (guardia, campana periodica, serratura, suggerimenti) e le sue partite; il cortile; i numeri degli archetipi esistenti; il momento E.

## 3. Prima di cominciare

- **Strada:** il «prima» si riusa da `STATO.md` §5 (prologo 92 %, negligenti 0 %); nessuna rimisura: le partite identiche sono la prova.
- **Interno D–E:** il «prima» è la riga di `interior_reference` nel rapporto di M2.4 (30 semi); il passo 4 la ripete sulla punta del task con gli **stessi semi** solo se il registro non ha la punta del task.
- **Trappola F:** nessun «prima» (sezione nuova).
- Ogni passo con il controllo rapido (`verify -Quick`) più gli scenari indicati; il passo 5 con il banco (turno del PC, `docs/tasks/turni/m2.5.md`): 30 semi per ogni percorso, 50 per F e nella zona grigia (`CLAUDE.md` §5.3); `verify` completo sul task integrato.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Guardia che entra in caccia; tempo dei momenti scritti per difficoltà | `gameplay-ia` | A | task | `sub/m2.5/gameplay-ia-1` | `shared/actors/Watchman.cs`, `shared/actors/components/AwarenessComponent.cs`, `shared/rules/AwarenessRules.cs`, `shared/rules/DifficultyRules.cs`, `shared/core/difficulty/DifficultyDef.cs` e i tre `difficulty_*.tres` (eccezione), `AwarenessRulesTests`, `DifficultyRulesTests`, `DifficultyTests` |
| 2 | Campana a martello; arrivo a tempo | `kit-di-livello` | A | task | `sub/m2.5/kit-di-livello-2` | `shared/level_kit/AmbientNoiseSource.cs`, `shared/level_kit/rules/BellRules.cs`, `shared/level_kit/TimedArrival.cs` e `shared/level_kit/rules/ArrivalRules.cs` (nuovi), `LevelKitBellTests`, `LevelKitArrivalTests` (nuovo) |
| 3 | La trappola nel prologo: stato di inizio della sezione `trap` | `kit-di-livello` | B | task con 1–2 | `sub/m2.5/kit-di-livello-3` | `levels/prologue/PrologueLevel.cs`, `levels/prologue/thepalestitch_prologue.tscn` (nodo `Trap`), `levels/prologue/trap_guards.tscn` (nuova), `localization/strings.csv` (§4.3) |
| 4 | Scenari della trappola | `qualita` | C | task con 1–3 | `sub/m2.5/qualita-4` | `dev/TrapScenarios.cs` (nuovo), blocco `// M2.5` di `dev/Scenarios.cs` |
| 5 | Banco per sezioni e partite delle sezioni nuove | `qualita` | C | `…-4` | `sub/m2.5/qualita-5` | `dev/SectionBench.cs` (nuovo), `dev/PlayabilityBench.cs` (solo spostare `interior_reference` sul banco per sezioni), `dev/golden/windows/trap_*.json` (nuovi), `dev/golden/windows/interior_reference.json` (rigenerato); Guida §29.3 |

**Eccezioni assegnate dal PM.** A `gameplay-ia`: `shared/core/difficulty/` (un fattore nuovo). Alla corsia A, tramite `kit-di-livello`: `AmbientNoiseSource.cs` e `BellRules.cs` (file della corsia B) e, dopo il merge di M2.4, `PrologueLevel.cs` e la scena di gioco del prologo per il solo nodo `Trap` e le righe del §4.3. M2.10 (B, in parallelo) **non modifica** questi file: ascolta `RingingChanged`, che resta com'è.

### 4.1 Passo 1 · Guardia che entra in caccia (½ g)

- **`Watchman.StartsHunting`** (`[Export] bool`, dato d'istanza come `Sentry`): al `_Ready` la guardia chiama `Awareness.Rouse(AlertLevel.Hunting)`. **`AwarenessComponent.Rouse(AlertLevel)`** è un metodo **di gioco** (non lo sviluppo-solo `ForceLevel`): porta la parte d'evento dell'inquietudine alla soglia del livello (`HuntAt` per la caccia) con una regola pura `AwarenessRules.Rouse(eventUnrest, threshold)`. Il livello poi evolve come ogni spavento: resta per `1/EventFade` effettivo (oggi 120 s a *normale*) e scende di un gradino alla volta (nota a D-22). Nessuna posizione del giocatore: la caccia gira sui nascondigli del suo `SearchPath`, dal più vicino (CR-026); l'ingresso in caccia fa già gridare la guardia (`AlliesComponent`, CR-034).
- **Tempo dei momenti scritti per difficoltà (G4):** in `DifficultyDef` la coppia `ScriptedGraceScaleStart`/`End` e in `DifficultyFactors` il campo `ScriptedGraceScale` (`DifficultyRules`). Valori (S2): *principiante* 1,5; *normale* 1,0; *difficile* 1,0; `Start` = `End` (nel prologo l'avanzamento è 0). Moltiplica i tempi scritti dei livelli; oggi lo usa solo la trappola.
- Test: `Rouse` porta al livello giusto e non lo abbassa mai; i tre `.tres` hanno il campo.

### 4.2 Passo 2 · Campana a martello e arrivo a tempo (½ g)

- **`AmbientNoiseSource.Hammer()`**: da quel passo fisico l'inviluppo sale con `Rise` e **resta al massimo** senza pause (`BellRules.HammerEnvelope`, regola pura), finché `StopHammer()`; `RingingChanged(true)` all'inizio, `(false)` all'arresto; `Ringing` vero, `SecondsToNext` 0. Il comportamento periodico di oggi non cambia (la strada resta identica). Maschera piena 1 (S2): i passi perdono il 60 % del raggio (`StealthRules.MaxMaskCut`). **Le guardie non emettono passi:** «copre anche i passi delle guardie» vale solo per il suono (M2.10); nel gioco le guardie non si sentono comunque.
- **`TimedArrival`** (`Node3D`, `[GlobalClass]`, kit; **non conosce `Actors`**, `ArchitectureTests`): `[Export] PackedScene Arrivals`, `[Export] float Seconds`, `[Export] float WarnBefore`; `Arrive(float scale)` fa partire il conto nel passo fisico (`process_physics_priority` dichiarata nella scena); a `Seconds × scale − WarnBefore` emette `Warned`, a `Seconds × scale` istanzia `Arrivals` come proprio figlio ed emette `Arrived` (tempi in una regola pura `ArrivalRules`, già compilata nei test). Una volta per tentativo. Gli attori nascono **solo allora**: prima la scena non li contiene, quindi la strada non può cambiare. Nomi dei nodi fissi nella scena istanziata: i generatori `RunSeed.For(Name)` sono stabili (G8). Nessun pool (Architettura §13.11, regola 6): due guardie, una volta.

### 4.3 Passo 3 · La trappola nel prologo (1 g)

- **`levels/prologue/trap_guards.tscn`**: due `Watchman.tscn` (`TrapGuardA`, `TrapGuardB`, archetipo `watchman.tres`, `StartsHunting`, `PatrolPath` vuoto, `SearchPath` → `../../HuntPoints`), sui marcatori fuori dalla porta del mercante (x 22), a 1,5 m l'una dall'altra.
- **Nodo `Trap`** nella scena di gioco, in fondo prima di `Visual` (nessun nodo esistente si sposta): `Arrival` (`TimedArrival`, `Seconds` 20, `WarnBefore` 5, S2), `HuntPoints` (`Marker3D` dei nascondigli della casa sulla pianta di M2.4: fondaco tra le balle, cucina, piede e cima della scala, corridoio, studio sotto lo scrittoio, camera tra letto e cassapanca; 7–9 punti, schizzo nel briefing). Le lanterne delle guardie sono luci di gioco con ombre (R-5: con la candela spenta si resta a 8).
- **Stato di inizio della sezione `trap` (G-3, D-41)**, applicato da `PrologueLevel` su `SectionStarted("trap")`, **sia** alla fine del momento E **sia** alla ripartenza dal punto di controllo: candela spenta, testa girata, porta aperta, obiettivo «esci dall'abbaino» (già di M2.4); **campana `Hammer()`**; `Arrival.Arrive(Pace.ScriptedGraceScale)`; guardia della strada al suo inizio di scena (ripartenza) o dov'è (dal vivo). Su `Warned` il sottotitolo `TRAP_SHOUT_DOOR` (`Hud.Notify`); su `Arrived` nient'altro: le grida sono quelle di `AlliesComponent`. La coppia (seme, sezione) riproduce il tentativo.
- **Nessun'altra modifica** al momento E, alla strada, alla serratura. La guardia della strada resta della stessa fazione: se sente le grida può accorrere, passando dai sensi.
- `strings.csv`: `TRAP_SHOUT_DOOR` e `OBJECTIVE_TRAP_HINT` (se serve) in un blocco **subito dopo il blocco di M2.4**, inglese e italiano; nessun'altra riga.

### 4.4 Passo 4 · Scenari della trappola (½ g)

In `TrapScenarios.cs`, tutti avviati da `LoadAtSection(Routes.Prologue, "trap", 1, seme)` salvo dove detto: `trap_bell_hammers` (maschera a 1 dopo la salita e per 60 s; `--negative`: campana periodica); `trap_guards_arrive_on_time` (avviso a 15 s, ingresso a 20 s a *normale*, 25 e 30 s a *principiante*); `trap_guards_hunt_without_knowing` (prima meta di ciascuna è un nascondiglio, mai la posizione del giocatore; nessuna conoscenza in `AlertNetwork`); `trap_guards_shout_to_each_other` (almeno una grida sentita da un compagno); `trap_lanterns_climb_the_stairs` (una lanterna oltre 2,5 m di quota entro 60 s); `trap_section_start_is_complete` (dal vivo, alla fine di E, e da `LoadAtSection`: stesso stato a parità di tempo dalla sezione); `trap_street_is_untouched` (dal caricamento normale: nessun `TrapGuard*` e campana periodica fino a E). Ognuno deve poter fallire.

### 4.5 Passo 5 · Banco per sezioni (½ g)

- **`dev/SectionBench.cs`**: un percorso è (sezione, funzione del bot). Strada: `Load` (sezione vuota, i percorsi di oggi, **non si toccano**); D–E: `LoadAtSection("house", 0)`; F: `LoadAtSection("trap", 1)`. Scenario `playability_sections`: tabella per sezione con riuscite, tempo medio e cause; scenari per percorso `trap_reference`, `trap_careless_stays`, `trap_careless_runs`, e `interior_reference` spostato qui da `PlayabilityBench.cs`.
- **Fine delle sezioni (S3):** `interior_reference` finisce all'inizio della sezione `trap` (fine di E), non più all'abbaino; F va da `trap` all'abbaino. Le sezioni non si sovrappongono.
- **Percorsi di F (S3).** Riferimento: accucciato nello studio buio finché le due guardie sono entrate (`Arrived` + 3 s); poi lungo il muro del corridoio quando nessuna lanterna è nel vano della scala, camera, abbaino. Negligenti: `trap_careless_stays` (resta accucciato nello studio: la caccia lo raggiunge; limite 150 s) e `trap_careless_runs` (all'ingresso corre dritto nel corridoio). D–E: nessun negligente in M2.5 (senza serva non può fallire, M2.4 S2): arriva con M2.8.
- **Misure:** 30 semi per ogni percorso, poi **50 per F** (D-09: riferimento ≥ 80 %, ogni negligente ≤ 10 %) e nella zona grigia; negligenti di F anche a *principiante* su 30 semi (D-22: falliscono almeno nel 90 %). Partite Windows **nuove** `trap_reference`, `trap_careless_stays`, `trap_careless_runs`; **rigenerata** `interior_reference`; nessun altro file di `dev/golden/windows/`. In sessione cloud (D-38) si consegnano le misure Linux e le Windows si registrano sul PC nel turno indicato dal PM.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| I file della tabella del §4, nelle parti indicate; test nuovi; briefing in `docs/tasks/M2.5/sub/`; registro `docs/tasks/turni/m2.5.md`; Guida §21.4, §22.7, §22.8, §22.9, §23, §26.3, §29.3; Architettura §13.7, §13.8 | `shared/senses/`, `shared/player/`, `shared/ui/`, `shared/render/`, `shared/cinematics/`, `shared/core/` salvo `difficulty/`, `shared/level_kit/` salvo i file del §4 (in particolare `LevelAttempt`, `LevelSection`, `Checkpoint`, `InteriorZone`: si usano), `levels/prologue/prologue_visual.tscn` (della Resa), `shared/actors/Watchman.tscn` e `bodies/`, gli archetipi `.tres` esistenti, `frontend/`, `project.godot`, `.csproj`, `tools/`, `dev/ScenarioContext.cs`, `dev/GroupYard.cs`, le partite della strada e del cortile, `dev/golden/linux/` |

**Proprietà.** Gameplay possiede in questo task `Rouse`, `StartsHunting`, il fattore `ScriptedGraceScale`, `TimedArrival`, il modo a martello e il cablaggio della sezione `trap`. Usa senza modificarli: `LevelAttempt`, `SectionStarted`, i marcatori di M2.4; `Checkpoints` e `LoadAtSection` di M2.6; la fascia e le tappe per piano di M2.9; `AlertNetwork`; `Hud.Notify`. **Convivenza con M2.10:** M2.10 aggiunge un nodo `Audio` in fondo alla stessa scena e ascolta campana, serratura e rumori: righe adiacenti in conflitto si tengono entrambe (il PM). Con M2.1 nessun file in comune.

**Dividendo.** Per B: `TimedArrival` e il modo a martello, riusabili nei capitoli (rinforzi, allarmi); per M2.7: la sezione F chiusa all'abbaino, da cui partono i tetti; per M2.8: il banco per sezioni, in cui entra il negligente di D–E; per tutti: `Rouse` come modo di gioco per far entrare una guardia già in caccia.

**Partite di riferimento.** Strada (riferimento e tre negligenti) e cortile **identiche seme per seme dopo ogni passo**. Cambia solo `interior_reference` (fine anticipata, S3) e nascono le tre di F, nel passo 5. È il cambio di partite di M2 prima di M2.8 (piano §3, regola 2): mentre è aperto, il PM porta la milestone negli altri task dopo ogni merge.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso Jolt come da eccezione) | `verify` sul task integrato |
| A2 | Strada e cortile identici seme per seme dopo ogni passo | controllo rapido, `verify`, `trap_street_is_untouched` |
| A3 | D-09 per F su 50 semi: riferimento ≥ 80 %, ogni negligente ≤ 10 %; negligenti di F ≤ 10 % anche a *principiante* (30 semi) | `trap_reference`, `trap_careless_*` con `--runs` |
| A4 | Campana a martello continua dalla sezione `trap`; periodica prima | `trap_bell_hammers`, `LevelKitBellTests` |
| A5 | Guardie dopo il tempo scritto per difficoltà, con l'avviso; numeri nella scena e nella difficoltà, nessuno nel C# | `trap_guards_arrive_on_time`, `DifficultyTests`, revisione |
| A6 | Caccia senza conoscere la posizione; grida tra compagni; lanterne che salgono | `trap_guards_hunt_without_knowing`, `trap_guards_shout_to_each_other`, `trap_lanterns_climb_the_stairs` |
| A7 | Stato di inizio di `trap` completo e deterministico, uguale dal vivo e dal punto di controllo | `trap_section_start_is_complete`, `section_start_is_deterministic` di M2.6 |
| A8 | Banco per sezioni da `LoadAtSection`, tabella per sezione; partite nuove o rigenerate solo per D–E e F | `playability_sections`, `git diff --stat dev/golden` |
| A9 | `ArchitectureTests` verdi (il kit non usa `Actors`); `SceneSeparationTests` verdi; nessun file fuori dal §5 | test, `git diff --stat` |

## 7. Documentazione

Passo 1: Guida §22.7 (`Rouse`), §22.8 (`ScriptedGraceScale`), §22.9 (grida dentro la casa). Passo 2: Guida §21.4 (campana a martello), §26 ricetta «far arrivare attori dopo un tempo» (`TimedArrival`); Architettura §13.8. Passo 3: Guida §23 (la trappola, stato della sezione `trap`), §26.3. Passo 5: Guida §29.3 (banco per sezioni, comandi). Righe del Changelog nei briefing; nel rapporto: CR-034 (resto) chiusa o ridotta, misure per `STATO.md` §5 (riga per sezione).

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- **la strada cambia** (una partita del prologo o del cortile): niente si rigenera; la trappola non deve esistere prima di E;
- **D-09 di F mancato** (riferimento < 80 % o un negligente > 10 % su 50 semi): nessun ritocco a numeri, tempi, punti di caccia o strategia del bot oltre quelli dell'ordine; rapporto con cause e semi; le leve per il PM sono tempo d'arrivo, ordine e numero dei nascondigli, `WarnBefore`;
- il riferimento riesce **prima** dell'arrivo in più del 20 % dei semi (il bot non incontra mai le guardie): la sezione non mette alla prova nulla; si riporta, decide il committente (S3);
- una guardia percepisce attraverso i solai o «arriva» da sotto: è un difetto di M2.9, si riporta con il seme;
- serve toccare `LevelAttempt`, `Checkpoint`, `ScenarioContext`, `Watchman.tscn`, `shared/senses/` o la scena visiva: ci si ferma;
- la guardia della strada entra nella casa in più del 10 % dei semi di F: si riporta (gameplay non previsto dal design).

## 9. Consegna

Branch `sub/m2.5/gameplay-ia-1`, `kit-di-livello-2`, `kit-di-livello-3`, `qualita-4`, `qualita-5` pushati con i briefing in `docs/tasks/M2.5/sub/`; rapporto in `docs/tasks/M2.5/RAPPORTO.md` su `sub/m2.5/team-leader`, con la tabella del banco per sezione (commit, semi, grado), i tempi divisi tra produzione e qualità e i turni del PC con B e C.

Checklist di playtest proposta (primo **playtest del prologo completo**): dal vicolo all'abbaino a *normale*; momento E, poi uscire subito (si passa prima delle guardie); di nuovo, aspettando nello studio il loro ingresso e passando quando la lanterna scende; farsi prendere in F (ripartenza dallo studio buio, guardie fuori dalla porta); a *principiante* contare il tempo dell'ingresso; sottotitolo in inglese e in italiano.

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Come entrano le guardie | **Istanziate a tempo da `TimedArrival`** (scena `trap_guards.tscn`): prima di E non esistono, la strada resta identica per costruzione | Già nella scena e sospese: più semplice da vedere nell'editor, ma gruppi, rete d'allarme e ascolto dei rumori le toccherebbero fin dall'inizio |
| S2 | Numeri | Ingresso **20 s** (×1,5 a *principiante* = 30 s; *difficile* come *normale*, il prologo è il tutorial); avviso **5 s** prima; campana a martello a **maschera piena 1** (passi −60 %) | *Difficile* ×0,75 (15 s); maschera tenuta più bassa (per esempio 0,8) |
| S3 | Che cosa giudica D-09 in F | **Il riferimento «tardo»** (aspetta l'ingresso delle guardie e passa tra le lanterne); chi esce subito, dopo E, passa sempre: è il tempo generoso del design, non la prova. `interior_reference` finisce a E | Riferimento «presto» (esce subito): D-09 sempre soddisfatto, la sezione non misura nulla |
| S4 | Sottotitolo delle grida | **Sì**, uno solo alla porta (`TRAP_SHOUT_DOOR`); le grida tra le guardie sono suono (M2.10) | Nessun testo: solo suono |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | Prima stesura | — |
