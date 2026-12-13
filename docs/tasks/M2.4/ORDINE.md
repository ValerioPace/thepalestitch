# Ordine di lavoro M2.4 · La casa del mercante in graybox (fetta P1, senza la trappola)

| | |
|---|---|
| Stato | **Approvato il 13 dicembre 2026** dal committente, con le scelte S1–S5 del §10 come proposte dal PM · *In esecuzione* (Team Leader in sessione cloud, D-38) |
| Milestone | M2 · Il prologo completo — [piano dei task](../M2/PIANO.md) §2, scheda M2.4 |
| Voci del backlog | CR-014 seconda parte (`LevelAttempt`, `InteriorZone`, uscita del livello), CR-056 (mesh di navigazione cotta dal kit); [Design n. 4](../../design/04-prologo-interni.md) §2, §3 D ed E, fetta P1; rilievi C-1, G-3 e modifica M-02 della [verifica del 12 dicembre](../../VERIFICA-2026-12-12.md) — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-01 (solo il contratto), D-11, D-12 e D-41 (solo l'aggancio), D-21, D-24, D-29, D-30, D-35, D-37, D-39, D-43 (niente guardie nella casa); ADR-021, ADR-022; regole 3, 4, 5 del piano §3 |
| Branch del task | `task/m2.4-casa-del-mercante`, creato dal PM da `milestone/m2-prologo-completo` al commit di governo che contiene questo ordine; il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Livelli e contenuti** · Team Leader B, in parallelo con M2.6 (Piattaforma, Team Leader A) dalla stessa punta |
| Branch dei passi | `sub/m2.4/<agente>-<passo>`, più `sub/m2.4/team-leader` per il rapporto |
| Tipo | **Livello nuovo con le sue partite; strada identica seme per seme** |
| Modalità | **Sequenziale**, con il gruppo A in parallelo (passi 3 e 4, file disgiunti) |
| Stima | **4½ giornate**: 4 della scheda più ½ del passo di contratto (M-02) |

## 1. Obiettivo

Dietro la porta del mercante c'è la casa: due piani e sottotetto sulla griglia di D-24, scala con i gradini che scricchiolano, buco della serratura, studio con il registro e il morto che gira la testa, camera con l'abbaino che chiude il prologo. Prima, il **contratto**: il ciclo del tentativo diventa il componente `LevelAttempt` (C-1) e gli interni hanno `InteriorZone` con edificio, piano, stanza e varchi. Adesso perché la casa è sul percorso critico di M2: la resa (D-39), la trappola e i punti di controllo partono da qui.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Aperta la serratura, la porta si apre e si entra nel fondaco; il prologo non finisce più lì | Playtest |
| Fondaco con le balle di lana (riparo basso, pavimento silenzioso), cucina con la brace, scala con tre gradini consumati: al centro scricchiolano, lungo il muro no | Playtest con gli anelli del rumore; HUD (superficie) |
| Al primo piano il corridoio sul vano della scala, l'abbaino visibile, la porta dello studio: con E si guarda dal buco della serratura (candela, mercante di spalle) | Playtest |
| Nello studio il registro con il **soprannome scelto** (inglese e italiano); rialzandosi, la testa a blocco del mercante si gira verso il personaggio e la candela si spegne; la guardia in strada resta ferma per tutto il momento | Playtest in due lingue |
| Dall'abbaino della camera il prologo finisce (cartello, ritorno al menu) | Playtest |
| `PrologueLevel` e il cortile `GroupYard` usano lo stesso `LevelAttempt` | Lettura del codice, scenari |
| Mappa di raggiungibilità per piano, con le aree attese | Rapporto (immagini) |

**Non cambia:** strada, cortile, guardia, campana, serratura, suggerimenti; partite di riferimento del prologo e del cortile; banco della strada.

## 3. Prima di cominciare

Il «prima» del banco **si riusa** dal registro di `STATO.md` §5: prologo 92 % (46/50), negligenti 0 %, punta di M1.7/M1.8; cortile 98 %. Nessun banco nuovo per la strada: le partite identiche seme per seme sono la prova (D-21). Il passo 2 registra, sulla punta del task, area e punti della mappa di raggiungibilità del prologo (oggi 382,5 m² nel codice, ±15) prima di estenderla ai piani. Ogni passo si verifica con il **controllo rapido** (`CLAUDE.md` §5.1) più gli scenari indicati nel suo dettaglio; il `verify` completo una volta sola, sul task integrato (§5.2), con il turno in `docs/tasks/turni/m2.4.md`.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Contratto: `LevelAttempt`, sezioni, `InteriorZone`, varchi | `kit-di-livello` | — | task | `sub/m2.4/kit-di-livello-1` | `shared/level_kit/LevelAttempt.cs`, `LevelSection.cs`, `InteriorZone.cs`, `InteriorOpening.cs` (nuovi); `levels/prologue/PrologueLevel.cs` e scena di gioco (nodi `Attempt`, `Sections`); `dev/GroupYard.cs`, `dev/scenes/GroupYard.tscn`, `dev/scenes/InteriorSmoke.tscn` (nuova), eccezione assegnata dal PM |
| 2 | Scenari del contratto, mappa di raggiungibilità a piani | `qualita` | — | `…-1` | `sub/m2.4/qualita-2` | `dev/HouseScenarios.cs` (nuovo), `dev/ReachabilityMap.cs`, blocco `// M2.4` di `dev/Scenarios.cs` e lo scenario `caught_then_quit_stays_in_menu` |
| 3 | Moduli: definizioni e collider sulla griglia | `kit-di-livello` | A | task con 1–2 | `sub/m2.4/kit-di-livello-3` | `shared/level_kit/modules/**` (nuova), `shared/level_kit/rules/ModuleRules.cs`, test nuovi |
| 4 | Componenti della casa: `DoorLeaf`, `PeepHole`, `LevelExit`, superfici dei gradini | `kit-di-livello` | A | task con 1–2 | `sub/m2.4/kit-di-livello-4` | `shared/level_kit/DoorLeaf.cs`, `PeepHole.cs`, `LevelExit.cs` (nuovi); `SurfaceZone.cs` (solo S4); test nuovi |
| 5 | La casa in graybox: involucro, piani, stanze, superfici, zone, luci, marcatori | `kit-di-livello` | B | task con 3–4 | `sub/m2.4/kit-di-livello-5` | `levels/prologue/thepalestitch_prologue.tscn`, `prologue_visual.tscn` (solo blocchi grigi della casa) |
| 6 | Cablaggio: porta, serratura, registro, momento E, abbaino; testi | `kit-di-livello` | B | `…-5` | `sub/m2.4/kit-di-livello-6` | `levels/prologue/PrologueLevel.cs`, scena di gioco, `localization/strings.csv` (§4.6) |
| 7 | Scenari della casa, percorso di riferimento D–E, misure finali | `qualita` | C | task con 1–6 | `sub/m2.4/qualita-7` | `dev/HouseScenarios.cs`, `dev/PlayabilityBench.cs` (solo il percorso nuovo), blocco `// M2.4`, `dev/golden/windows/interior_reference.json` (nuovo) |

`qualita` fa il controllo rapido di ogni branch `sub/…` nel proprio worktree. Il Team Leader unisce nell'ordine dei numeri; i passi 3 e 4 partono insieme dalla punta del task con 1 e 2 uniti. Con S1 il PM unisce i passi 1–2 nella milestone appena verificati: il Team Leader esegue poi l'ordine di sincronizzazione di `STATO.md` prima del passo 3.

### 4.1 Passo 1 · Contratto (½ g, M-02)

`LevelAttempt` (`Node`, `[GlobalClass]`), estratto da `PrologueLevel` e `GroupYard`, senza conoscere giocatore, HUD e attori (`ArchitectureTests`):

```csharp
[Export] public NodePath NavRegionPath;        // cotta al caricamento (CR-056)
[Export] public NodePath SectionsPath;         // Node3D con figli LevelSection; vuoto = nessuna sezione
[Export] public double RestartSeconds = 4.0;   // oggi 4 s nel prologo e nel cortile
public static string RequestedSection { get; set; }  // solo un valore (ADR-022): letto e azzerato all'avvio
public string Section { get; }                 // "" = inizio del livello
public bool Over { get; }
public event Action<Node> Caught;              // allarme da GameEvents, una volta per tentativo
public event Action<string> SectionStarted;    // anche all'avvio da RequestedSection
public void EnterSection(string id);           // il livello dichiara l'inizio di una sezione
public void End();                             // fine senza ripartenza: le catture non contano più
public LevelSection FindSection(string id);
```

- **Ordine identico a oggi:** `RunSeed.Begin()` e l'iscrizione a `GameEvents.AlarmRaised` in `_EnterTree`, prima di ogni attore (nodo `Attempt` primo figlio della radice); `NoiseBus.Reset()` e cottura della mesh dopo il `_Ready` di tutti i nodi (al segnale `ready` della radice); `NoiseBus.Reset()` in `_ExitTree`. Arbitro: le partite.
- Cattura: `Caught` e poi `SceneRouter.Instance.Restart()` dopo `RestartSeconds` con un `Timer` figlio (FIX-014). Il livello, su `Caught`, fa il resto di oggi (prima persona chiusa, comandi bloccati, banner). Nessun cambio di scena fuori dal router (ADR-022).
- `LevelSection` (`Marker3D`, `[Export] string Id`): lo **stato di inizio sezione dichiarato** (G-3). Con `RequestedSection` impostato, `LevelAttempt` emette `SectionStarted(id)` dopo il `_Ready`; il livello mette il giocatore sul marcatore e applica lo stato della sezione (porta aperta, obiettivo). **Aggancio per M2.6** (D-41): sezioni `house` (dentro la porta, dopo la serratura) e `trap` (studio, a candela spenta); M2.6 decide quando impostare `RequestedSection` e la ripartenza dal punto. Qui nessun punto di controllo. **Arbitrato del PM (13 dicembre 2026):** ogni sezione dichiarata è un punto di controllo; M2.6, dopo la sincronizzazione, aggiunge al massimo tre righe in `LevelAttempt.cs` (sezione richiesta dalla memoria `Core.Checkpoints`, registrazione in `EnterSection`) e le righe di `SectionStarted` in `dev/GroupYard.cs`. Dopo il merge dei passi 1–2 nella milestone la corsia B non modifica più questi due file senza un ordine del PM. L'indice di un `LevelSection` tra i figli di `Sections` è il suo ordine lungo il livello: si dispongono nell'ordine di gioco.
- `PrologueLevel` e `GroupYard` lo usano; `GroupYard.Over` resta (delegato: lo legge `GroupBench`); `DoorOpened`, `BellRinging`, `SecondsToBell` restano. `dev/LoadYard.cs` non si tocca (l'allarme lì non finisce il tentativo).
- `InteriorZone` (`Area3D`, `[GlobalClass]`, gruppo `InteriorZone.Group`): `[Export] string Building`, `int Floor` (0 terreno, 1 primo, 2 sottotetto), `string Room`; `InteriorPlace Place` (record struct con i tre valori); eventi C# `Entered(InteriorZone, Node3D)` ed `Exited(InteriorZone, Node3D)`; maschera sul layer del giocatore come `TutorialTrigger`, nessun layer nuovo. Le zone di una stanza non si sovrappongono; chi ascolta (M2.3) tiene il conto.
- `InteriorOpening` (`Marker3D`): `Building`, `RoomA`, `RoomB` (vuoto = esterno), `NodePath DoorPath` (vuoto = varco sempre aperto), `bool IsOpen`. Solo dati: il grafo stanze-varchi servirà al suono che gira gli angoli (CR-002, M4).
- `dev/scenes/InteriorSmoke.tscn`: due zone sovrapposte su due piani e un varco, per gli scenari del passo 2.
- Guida §23 e §26.10, Architettura §6.6 e §13.8, **ADR-023** «Tentativo del livello e sezioni dichiarate».

### 4.2 Passo 2 · Scenari del contratto (½ g)

- `level_attempt_cycle` (prologo e cortile): allarme → banner → una sola ripartenza dopo 4 s; seme nuovo per tentativo. `caught_then_quit_stays_in_menu` provoca l'allarme con `GameEvents.Alarm(c.Guard)` invece della riflessione su `PrologueLevel.OnAlarm`, che smette di essere un contratto.
- `interior_zones_report_the_place`: entrare e uscire in `InteriorSmoke` dà edificio, piano e stanza giusti, nell'ordine; deve poter fallire (zona senza `Room`).
- `ReachabilityMap` a piani: quote dichiarate (0, 3, 6 m) e un'immagine per piano; al piano terra area e punti **identici** a quelli registrati prima della modifica.

### 4.3 Passo 3 · Moduli (½ g, piano §3 regola 5)

Definizioni (`ModuleDef`, risorsa: tipo, misure, apertura) e scene di soli collider in `shared/level_kit/modules/`; regole pure di allineamento in `shared/level_kit/rules/ModuleRules.cs` (già compilata nei test: **nessun `.csproj` toccato**). Misure (D-24, S3): muro 2 × 3 m spesso 0,5; angolo; muro con porta (apertura 1,0 × 2,0; la porta d'ingresso resta quella di oggi); muro con finestra 1,0 × 1,0 a 1,0 m; solaio 2 × 2 spesso 0,5 (piano di calpestio a 3,0 m); rampa della scala 2 × 3,6 m per 12 alzate da 0,25 (≈ 40°, collider a rampa, gradini solo visivi, R6); falda del tetto. Le mesh visive non stanno qui: sono di Resa in `shared/render/modules/` (M2.1, M2.3).

### 4.4 Passo 4 · Componenti della casa (½ g)

- `DoorLeaf` (`StaticBody3D`): `Open()` disabilita il collider nel passo fisico; `IsOpen`, evento `Opened`; `[Export] NodePath VisualPath` verso il nodo omonimo della scena visiva, nascosto all'apertura (M2.3 lo sostituirà). Nessun rumore (il suono è di M2.10).
- `PeepHole` (`Interactable`): `[Export] NodePath ViewPath` verso una `Camera3D` della scena di gioco dietro la serratura; eventi `Started`, `Ended`; si chiude con `toggle_view` o `move_back`. Logica istantanea (D-35); la transizione è di M2.2. Il livello blocca i comandi e accende la vignetta con `Hud.SetFirstPerson`: **nessuna modifica a `CameraRig`**.
- `LevelExit` (`Interactable`): evento `Used`; è l'uscita del livello di CR-014.
- S4: in coda a `SurfaceType` due valori, scricchiolio ×1,6 e lungo il muro ×0,7, con le loro chiavi `SURFACE_*` (passo 6); i valori esistenti non cambiano.

### 4.5 Passo 5 · La casa in graybox (1¼ g)

- **Involucro invariato.** Il blocco `World/MerchantHouse` (10 × 8 × 7 m, centro 22; 3,5; −12) diventa un nodo con i gruppi `Ground`, `First`, `Attic`, `Roof` di moduli istanziati; le facce esterne restano quelle di oggi. Nessun collider fuori dal blocco; sopra i 7 m solo dove il piano d'ombra della luna lo permette: la luna (`Moon`) illumina da nord-est con pendenza ≈ 1,11 m per metro in pianta, quindi un punto può salire oltre 7 m di 1,11 m per ogni metro che lo separa, lungo quella direzione, dagli spigoli superiori sud e ovest. Così l'ombra della casa sul cortile non cambia. `World/Door`, `MerchantDoor` e `HintDoor` non si spostano.
- **Primo controllo:** sostituito il blocco con l'involucro vuoto e la porta chiusa, controllo rapido con le partite. Se cambiano, §8.
- **Pianta** del Design n. 4 §2 adattata al blocco, con la porta esistente (x 22) che dà sul fondaco: schizzo quotato nel briefing **prima** di costruire. Fondaco con balle di lana (`SurfaceZone` paglia, ×0,45), cucina con focolare (senza serva), scala, corridoio sul vano, studio con scrittoio, sedia, finestra sbarrata, camera con letto, cassapanca e abbaino visibile dal corridoio. Sottotetto: solaio e falde, **non calpestabile** in M2.4. Perimetro chiuso: ciò che non è in pianta non si costruisce.
- Scala: assi ×1,25 (`Wood`); sui tre gradini consumati il centro ×1,6, lungo il muro ×0,7 per tutta la rampa (priorità sopra le assi).
- Luci di gioco (`stealth_light`, con ombre, S3): candela dello studio e brace della cucina. Nessuna luce nella scena visiva.
- `InteriorZone` per ogni stanza e il vano della scala (`merchant_house`, piano, stanza); `InteriorOpening` per porta d'ingresso, porta dello studio, abbaino e varchi aperti; `LevelSection` `house` e `trap`.
- Studio: `DoorLeaf` con `PeepHole` e `KeyholeView` (`Camera3D`); `Ledger` (`Interactable`); corpo del mercante come collider; marcatori del momento E: `Merchant/Chair`, `Merchant/Ledger`, `Merchant/Head` (`Marker3D`). Camera: `Dormer` (`LevelExit`).
- Scena visiva: **solo blocchi grigi** con i materiali grigi di oggi, nodi con gli stessi nomi dei corpi (ADR-021), compresa la testa a blocco `World/MerchantHouse/First/Study/MerchantHead`.

### 4.6 Passo 6 · Cablaggio (¾ g)

- Serratura aperta: niente più fine del prologo; prima persona chiusa, `DoorLeaf.Open()`, `EnterSection("house")`, obiettivo «sali allo studio». `DoorOpened` resta vero da quel momento (lo legge il banco). La campana continua.
- Buco della serratura e registro come al §4.4; la pagina del registro con `{nickname}` sostituito dal soprannome tradotto (`CharacterCatalog.AliasKey` del profilo in `GameState`), mostrata con `Hud.Notify`.
- **Momento E in graybox:** presa del registro → prima persona verso `Merchant/Ledger` (`CameraRig.EnterFirstPerson`, scritta), pagina, poi rotazione del blocco della testa verso il personaggio e candela spenta (`Visible = false`) quando la rotazione finisce; durate in S3. Per tutto il momento il **tempo delle guardie è fermo** (S5) e i comandi sono bloccati. Poi `EnterSection("trap")` e obiettivo «esci dall'abbaino». Dopo M2.2 un ordine di sincronizzazione porta il momento sul `ScriptedBeat`.
- Abbaino: `LevelAttempt.End()`, cartello di fine e ritorno al menu dopo 7 s come oggi.
- `strings.csv`: chiavi nuove (obiettivi, `PROMPT_*` di serratura, registro, abbaino; pagina del registro; due `SURFACE_*`) in un blocco **subito dopo `PROLOGUE_END_BODY`**, inglese e italiano; si riscrivono `PROLOGUE_END_TITLE` e `PROLOGUE_END_BODY` per la fine all'abbaino. Nessun'altra riga esistente.

### 4.7 Passo 7 · Scenari della casa e percorso D–E (½ g)

Scenari in `HouseScenarios.cs`: `house_reachability` (porta chiusa: casa irraggiungibile; aperta: ogni stanza dei due piani raggiungibile, sottotetto e dietro la casa no, strada identica), `worn_steps_creak`, `keyhole_is_only_a_look` (nessun attore cambia stato), `ledger_names_the_alias` (inglese e italiano, nessun `{` rimasto), `merchant_turns_his_head` (guardia identica prima e dopo, candela fuori dal sensore, sezione `trap`), `dormer_ends_the_prologue`, `house_section_starts_declared` (stesso seme, stessa storia). Percorso **`interior_reference`** (S2): dalla sezione `house` all'abbaino, lungo il muro della scala; partite Windows nuove, 30 semi riportati. Poi `verify` completo sul task integrato.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `shared/level_kit/**` (file nuovi; `SurfaceZone.cs` solo S4), `shared/level_kit/modules/**`, `levels/prologue/**`; `dev/GroupYard.cs`, `dev/scenes/GroupYard.tscn`, `dev/scenes/InteriorSmoke.tscn` (passo 1); `dev/HouseScenarios.cs`, `dev/ReachabilityMap.cs`, `dev/PlayabilityBench.cs` (solo il percorso nuovo), blocco `// M2.4` di `dev/Scenarios.cs` e lo scenario del §4.2; `localization/strings.csv` come al §4.6; test nuovi; `dev/golden/windows/interior_reference.json` (solo passo 7); Guida §23, §26, §29; Architettura §6.6, §7.3, §13.8, ADR-023 | `shared/senses/` (`NoiseBus`, `LightSensor`), `shared/core/` (`GameEvents`, `SceneRouter`, `RunSeed`, `PhysicsLayers`), `shared/actors/`, `shared/player/` (`CameraRig` compreso), `shared/ui/`, `shared/rules/`, `shared/render/`, `frontend/`, `project.godot`, ogni `.csproj`, `global.json`, `tools/`, `dev/LoadYard.cs`, `dev/scenes/KitSmoke.tscn`, le partite esistenti in `dev/golden/windows/`, `dev/golden/linux/` (del PM) |

**Proprietà.** La corsia Livelli possiede `shared/level_kit/` (compresi `modules/`) e `levels/`; la scena visiva del prologo fino al merge di M2.4, poi Resa (S2 del piano). Usa senza modificarli: `NoiseBus`, `GameEvents.AlarmRaised`, `SceneRouter.Restart` e `GoHome`, `RunSeed`, l'API di `Hud` e di `CameraRig`, `Watchman.Group`. **Convivenza con M2.6:** M2.4 non tocca `.csproj`, `tools/`, `project.godot`; il blocco `// M2.4` di `Scenarios.cs` e le chiavi di `strings.csv` stanno in blocchi propri (righe adiacenti in conflitto: il PM tiene entrambi i blocchi); il componente `Checkpoint` di M2.6 è un file nuovo del kit, che M2.4 non crea.

**Dividendo.** `LevelAttempt` e le sezioni per **M2.6** (punti di controllo come stato di inizio sezione, con un ordine di sincronizzazione dopo il merge del passo 1), M2.5 (banco per sezioni, sezione `trap`) e ogni livello futuro; `InteriorZone` per **M2.3** (tetti e piani che si scoperchiano) e, con i varchi, per CR-002; definizioni dei moduli per M2.1 e M2.3; marcatori del momento E per il `ScriptedBeat` (M2.2); `DoorLeaf`, `PeepHole`, `LevelExit` per i capitoli.

**Partite di riferimento.** Prologo (riferimento e tre negligenti) e cortile identiche seme per seme dopo **ogni** passo. Nuove solo quelle della sezione D–E (`interior_reference`, Windows, passo 7): non cambiano le partite esistenti, quindi non contano come cambio di gameplay (piano §3, regola 2).

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso Jolt come da eccezione) | `tools\verify.ps1` sul task integrato |
| A2 | Partite della strada (prologo e cortile) identiche seme per seme dopo ogni passo | controllo rapido di ogni passo, `verify` |
| A3 | Il ciclo del tentativo vive solo in `LevelAttempt`: nessun `RunSeed.Begin`, `NoiseBus.Reset`, `BakeNavigationMesh` o `Restart` in `PrologueLevel` e `GroupYard` | revisione, `level_attempt_cycle`, `caught_then_quit_stays_in_menu` |
| A4 | `InteriorZone` riporta edificio, piano e stanza, in ordine; ogni varco nomina stanze esistenti dello stesso edificio | `interior_zones_report_the_place`, test dei varchi |
| A5 | Avvio da sezione dichiarato e deterministico (`house`, `trap`) | `house_section_starts_declared` |
| A6 | Strada: area e punti invariati; casa raggiungibile per piano solo a porta aperta; sottotetto e retro irraggiungibili; perimetro chiuso | `prologue_reachability`, `house_reachability`, immagini per piano |
| A7 | Casa sulla griglia di D-24 e dentro l'involucro del §4.5; moduli con le misure del §4.3 | test `ModuleRules` sui collider della scena |
| A8 | Gradini consumati: ×1,6 al centro, ×0,7 lungo il muro | `worn_steps_creak` |
| A9 | Buco della serratura solo visivo: nessun tempo tolto, nessun attore cambia stato | `keyhole_is_only_a_look` |
| A10 | Registro con il soprannome in inglese e italiano | `ledger_names_the_alias`, `LocalizationTests` |
| A11 | Momento E: testa che si gira, candela spenta e fuori dal sensore, guardie ferme, poi sezione `trap` | `merchant_turns_his_head` |
| A12 | L'abbaino chiude il prologo | `dormer_ends_the_prologue` |
| A13 | Scena visiva della casa di soli blocchi grigi; separazione rispettata | `SceneSeparationTests`, revisione del diff |
| A14 | Percorso `interior_reference` riuscito, partite Windows nuove; 30 semi nel rapporto (D-09 non si giudica, S2) | banco, `--update-golden` solo per il file nuovo |
| A15 | `ArchitectureTests` verdi; nessun file fuori dal §5 | `ArchitectureTests`, `git diff --stat` |

## 7. Documentazione

Passo 1: Guida §23 (avvio e cattura con `LevelAttempt`, sezioni), §26.10 (livello nuovo con `LevelAttempt`); Architettura §6.6, §13.8 e ADR-023. Passi 3–5: Guida §23.5 (gruppi dei piani nelle due scene), ricetta nuova in §26 («aggiungere una stanza con `InteriorZone` e i varchi»); Architettura §7.3. Passi 2 e 7: Guida §29 (scenari nuovi, mappa a piani). Righe del Changelog nei briefing; proposte per il Backlog (CR-014 parte 2, CR-056 chiusa da `LevelAttempt`, `LoadYard` sul componente) nel rapporto.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- **`LevelAttempt` cambia una partita** del prologo o del cortile: è l'ordine di `_EnterTree`/`_Ready` (seme, reset, cottura); non si rigenera nulla; se la causa non si trova, ci si ferma con il seme e le due storie;
- **l'involucro vuoto cambia una partita** (passo 5): cause probabili la mesh di navigazione della strada rifatta con le isole interne, l'ombra della luna, i muri contati dal `NoiseBus`; ci si ferma con il seme: il PM valuta una regione di navigazione propria per la casa;
- la pianta non entra nel blocco senza spostare la porta o uscire dall'involucro: ci si ferma con lo schizzo;
- **scala e piani**: il giocatore non sale la rampa, scivola o si stacca in discesa, oppure mappa e mesh non collegano i piani: niente ritocchi a numeri del giocatore o di `NavigationMesh` del livello senza dirlo; ci si ferma;
- **sensi in pianta (G-1)**: la guardia in strada percepisce il personaggio dentro la casa attraverso muri o solai (presenza, urto): non si corregge nei sensi, che risolve M2.9; seme e scenario nel rapporto. Niente guardie dentro la casa in M2.4;
- serve toccare `shared/senses/`, `shared/core/`, `shared/actors/`, `shared/player/` o `shared/ui/` (per esempio un'API nuova dell'HUD per la pagina o di `CameraRig` per la serratura): ci si ferma;
- il committente ha modificato la scena del prologo nell'editor (`git diff` prima di toccarla) sui nodi del passo.

## 9. Consegna

Branch `sub/…` pushati con i briefing in `docs/tasks/M2.4/sub/`; rapporto in `docs/tasks/M2.4/RAPPORTO.md` su `sub/m2.4/team-leader`, con tempi e token per passo, produzione e qualità separate (obiettivo < 35 %), attese del PC con il Team Leader A (turni in `docs/tasks/turni/m2.4.md`, STATO §4).

Checklist di playtest proposta: partita completa dal vicolo all'abbaino; scala al centro e lungo il muro con gli anelli; buco della serratura e uscita con V e con S; registro in inglese e in italiano con due soprannomi; momento E guardando la guardia in strada; cattura in strada e ripartenza; *Debug › Collisioni visibili* nella casa.

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Merge anticipato del contratto | **Sì**: il PM unisce i passi 1–2 nella milestone appena verificati; M2.6 riceve `LevelAttempt` con un ordine di sincronizzazione e M2.3 vede `InteriorZone` presto | Un solo merge a fine task: M2.6 aspetta M2.4 per i punti di controllo |
| S2 | Banco della sezione D–E in M2.4 | **Solo il percorso di riferimento** (partite nuove, 30 semi riportati, D-09 non giudicato): senza serva né guardie nella casa un negligente non può fallire. Negligente «al centro dei gradini» con la serva (M2.8); banco per sezioni completo in M2.5 | Negligente subito, con la sola guardia in strada come ascoltatore |
| S3 | Numeri | Moduli del §4.3; candela energia 1,0 e raggio 4 m, brace 0,4 e 2,5 m, con ombre; testa che gira in 1,5 s, pagina del registro 6 s | Valori diversi indicati dal committente |
| S4 | Superfici dei gradini | **Due valori nuovi in coda a `SurfaceType`** (×1,6 «assi che scricchiolano», ×0,7 «assi lungo il muro»): l'HUD dice il nome giusto, la strada non cambia | Riusare ghiaia (×1,6) e fango (×0,7): nessun codice, ma l'HUD direbbe «ghiaia» sulla scala |
| S5 | Tempo fermo nel momento E | Il livello sospende gli attori del gruppo `Watchman.Group` e la campana (`ProcessMode`), **senza `SceneTree.Paused`** (P-3); M2.2 lo porta su `GamePause` e `ScriptedBeat` | Aspettare M2.2 e montare E senza tempo fermo |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | Prima stesura; arbitrato del PM con M2.6 sul contratto di sezione (§4.1) e pianta adattata all'involucro (porta e altezza ferme, sottotetto non calpestabile) | Committente, 13 dicembre 2026 |
