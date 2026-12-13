# Ordine di lavoro M2.9 · Sensi su più piani, `NoiseBus` senza raggi inutili, sotto-scene visive degli attori

| | |
|---|---|
| Stato | **Approvato il 13 dicembre 2026** dal committente, con le scelte S1–S4, compresa S2 (tappe per piano) del §10 come proposte dal PM |
| Milestone | M2 · Il prologo completo — [piano dei task](../M2/PIANO.md) §1, riga M2.9 |
| Voci del backlog | CR-059 punti 1–2 (misura e riuso di un'istanza nei sensi); rilievi **G-1**, **G-2**, **C-2**, **C-3** e modifica **M-04** della [verifica del 12 dicembre](../../VERIFICA-2026-12-12.md) — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | **D-43** (fascia verticale ±2 m nel profilo dei sensi; stato scritto che guarda in alto solo come contratto), D-21, D-29, D-30, D-37, D-38; G4, G8, G9; ADR-021, ADR-022 (Architettura §13.11, regole 2, 3 e 5). Nessuna decisione aperta |
| Branch del task | `task/m2.9-sensi-su-piu-piani`, creato dal PM da `milestone/m2-prologo-completo` quando l'ordine è approvato, con M2.6 unito; il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Gameplay** · Team Leader A, dopo M2.6 e prima di M2.5 ([piano](../M2/PIANO.md) §3); in parallelo con M2.4 (Livelli, Team Leader B) se ancora aperto |
| Branch dei passi | `sub/m2.9/<agente>-<passo>`, più `sub/m2.9/team-leader` per il rapporto |
| Tipo | **Rifacimento: partite identiche** su strada e cortile, per costruzione (sul piano la fascia non taglia mai nulla) |
| Modalità | **Parallela a gruppi** (A: 1–2; B: 3–4; C: 5) |
| Stima | **2 giornate** (2¼ con la scelta S2) |

## 1. Obiettivo

La casa ha due piani: oggi una guardia ai piedi della scala «sente la presenza» di chi sta 3 m più su e, in strada, vedrebbe chi è sui tetti senza alzare lo sguardo (G-1). Vista, presenza e urto si limitano a una **fascia verticale attorno agli occhi** (D-43). Nello stesso passaggio l'udito smette di lanciare raggi verso chi è fuori portata (G-2), si misurano allocazioni e GC dei sensi (C-2, CR-059) e i corpi degli attori diventano **sotto-scene visive** che la corsia Resa può vestire senza toccare cervelli e sensi (C-3). Adesso perché M2.5 mette due guardie in caccia su due piani.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Nella scena di prova a due livelli, la guardia sotto il ballatoio non vede né «sente» chi sta sopra; chi è sulla stessa quota o a metà rampa resta visto | F6 su `dev/scenes/FloorsSmoke.tscn`; F3 (zone dei punti del corpo) |
| (S2) La guardia che indaga un rumore al piano sale la rampa e non si ferma sotto il punto | Stessa scena |
| `watch_senses.tres` e `sentry_senses.tres` hanno il campo «Vertical band» (2 m) nell'Inspector | Inspector |
| `Watchman.tscn` ha un nodo `Visual` che istanzia `shared/actors/bodies/watchman_visual.tscn`; il giocatore ha già `Visual` (`Mannequin.tscn`) | Editor |
| Raggi dell'udito risparmiati e byte allocati per passo, prima e dopo, con dodici attori | Rapporto |

**Non cambia:** prologo, cortile e carico (`load_twelve_actors`) seme per seme; numeri delle guardie; ciò che le guardie sentono (l'udito resta in 3D: la fascia non lo riguarda).

## 3. Prima di cominciare

Il «prima» del banco **si riusa** da `STATO.md` §5 (prologo 92 %, cortile 98 %, negligenti 0 %): nessun banco in questo task, le partite identiche sono la prova (D-21). Il passo 2 misura sulla punta del task, nel turno del PC (`docs/tasks/turni/m2.9.md`): `load_twelve_actors` con raggi per attore e per passo, **byte allocati per passo** (`GC.GetAllocatedBytesForCurrentThread`) e **raccolte** per generazione (`GC.CollectionCount(0..2)`) nei 30 s. Ogni passo si chiude con il controllo rapido (`verify -Quick` di M2.6) più gli scenari indicati; il `verify` completo una volta sola, sul task integrato. In sessione cloud (D-38) le misure sono Linux; il PM le ripete sul PC alla verifica (CR-059, certificazione punto 1).

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Fascia verticale; contratto dello sguardo alzato; (S2) tappe per piano | `gameplay-ia` | A | task | `sub/m2.9/gameplay-ia-1` | `shared/actors/archetypes/SenseProfile.cs`, `watch_senses.tres`, `sentry_senses.tres`, `shared/rules/PerceptionRules.cs`, `shared/actors/components/PerceptionComponent.cs`; con S2 `shared/rules/ReconRules.cs`, `shared/actors/brain/WatchStates.cs`, `ArchetypeDef.cs`, `watchman.tres`, `sentry.tres`; `PerceptionRulesTests`, `ReconRulesTests`, `ArchetypeTests` |
| 2 | Scena a due livelli, scenari della fascia, misura C-2 «prima» | `qualita` | A | task | `sub/m2.9/qualita-2` | `dev/scenes/FloorsSmoke.tscn` (nuova), `dev/FloorScenarios.cs` (nuovo), blocco `// M2.9` di `dev/Scenarios.cs`, `dev/StepMeter.cs`, `dev/LoadScenario.cs` (solo il resoconto) |
| 3 | Udito con uscita anticipata e sonda riusata; `using` nei sensi | `gameplay-ia` | B | task con 1–2 | `sub/m2.9/gameplay-ia-3` | `shared/senses/NoiseBus.cs`, `shared/senses/HearingProbe.cs` (nuovo), `shared/senses/LightSensor.cs` (due righe), `shared/actors/components/PerceptionComponent.cs` (`OnNoise`), `AlliesComponent.cs` (`TakeShout`) |
| 4 | Sotto-scena visiva della guardia; contratto `Visual` del giocatore | `gameplay-ia` | B | task con 1–2 | `sub/m2.9/gameplay-ia-4` | `shared/actors/bodies/watchman_visual.tscn` (nuova), `shared/actors/Watchman.tscn` |
| 5 | Equivalenza dell'udito, `StepMeter` allineato, separazione degli attori, misure «dopo» | `qualita` | C | task con 1–4 | `sub/m2.9/qualita-5` | `dev/HearingReference.cs` (nuovo), `dev/FloorScenarios.cs`, `dev/StepMeter.cs`, `dev/LoadScenario.cs`, `tests/…/Tests/SceneSeparationTests.cs`; Guida §29.5 |

`qualita` fa il controllo rapido di ogni `sub/…` nel proprio worktree. I passi dello stesso gruppo toccano file disgiunti (3 e 4: `PerceptionComponent.cs` solo nel 3). **Eccezioni assegnate dal PM:** a `gameplay-ia` i tre file di `shared/senses/` del passo 3 (oggi in sola lettura); a `qualita` `dev/scenes/FloorsSmoke.tscn`, `dev/LoadScenario.cs`, `dev/StepMeter.cs` e `dev/HearingReference.cs`. `kit-di-livello` non lavora in questo task.

### 4.1 Passo 1 · Fascia verticale (¾ g; ½ g senza S2)

- **`SenseProfile.VerticalBand`** (`[Export] float`, gruppo «Vertical band», metri sopra e sotto gli occhi), **nessun valore nel C#**; `Check`: positivo. Valore **2,0** in `watch_senses.tres` e `sentry_senses.tres` (D-43). `ArchetypeTests` aggiornato.
- **Regola pura** in `PerceptionRules`: `InBand(float dy, float below, float above)`, vero se `−below ≤ dy ≤ above`; test con i bordi.
- **`PerceptionComponent.Sense`**: un punto del corpo fuori fascia (`point.y − eyes.y`) è `ViewZone.Outside` **prima** del raggio (nessun raggio in più, uno in meno); la presenza richiede la testa in fascia, l'urto il petto in fascia, entrambi prima del raggio. Stessa regola in `SeesInFocus` (un compagno su un altro piano non si vede cercare). `FlatDistance` e le formule restano.
- **Sul piano non scatta mai:** occhi a 1,62 m, punti del corpo tra circa 0,1 e 1,7 m (×0,82 accucciati), scarto massimo 1,52 m < 2 m. Le partite identiche ne sono la prova.
- **Contratto dello sguardo alzato (D-43, uso in M2.7):** `PerceptionComponent.RaiseGaze(float above)` e `LowerGaze()`; con lo sguardo alzato il limite superiore della fascia è `above`, quello inferiore resta `VerticalBand`. Il numero lo passa lo stato che alza la lanterna, dal suo `.tres` (M2.7): **nessuno stato lo chiama in M2.9**, solo lo scenario del passo 2.
- **(S2) Tappe per piano.** Oggi arrivi e vicinanze delle tappe sono in pianta (`WatchState.SweepAt`, punto della ronda, interesse dell'indagine, `SearchState.Plan`): una guardia al piano terra «arriva» a un nascondiglio del primo piano stando sotto di lui. Regola pura `ReconRules.SameStorey(float dy, float tolerance)`; ogni confronto «arrivato» o «entro il raggio» richiede anche `|dy| ≤ ArchetypeDef.StoreyTolerance` (**1,5 m**, metà del piano di D-24, in `watchman.tres` e `sentry.tres`). Sul piano `dy` è nullo: partite identiche. L'ordine del ciclo di caccia resta in pianta (`ReconRules.HuntCycle`, nessun cambio).
- Guida §22.2, §22.6, §22.0 (tabella dei componenti); Architettura §13.3 e §13.6 (la fascia nel contratto della percezione).

### 4.2 Passo 2 · Scena a due livelli e scenari (½ g)

- **`dev/scenes/FloorsSmoke.tscn`**: pavimento 20 × 12 m a quota 0; ballatoio su metà pianta con solaio spesso 0,5 m e calpestio a 3,0 m, **vano aperto** 2 × 4 m sopra la zona della guardia; rampa 2 × 3,6 m in 12 alzate (misure del modulo di M2.4 §4.3, ma **corpi propri**: i moduli di M2.4 non si usano finché non sono nella milestone); una luce `stealth_light` con ombre sopra il ballatoio; `LevelAttempt` di M2.4 con la sua `NavigationRegion3D`; `Player.tscn` e una `Watchman.tscn` messa di posto dagli scenari con `PostAt`. Nessun file di `levels/`: il prologo è della corsia B fino al merge di M2.4.
- Scenari in `FloorScenarios.cs` (seme fisso), ciascuno con `--negative` che chiama `RaiseGaze(100)` e quindi deve fallire: `floor_below_does_not_feel_above` (giocatore in piedi sul ballatoio, entro 2,5 m in pianta, linea libera dal vano: nessun sospetto da presenza in 5 s); `floor_below_does_not_see_above` (giocatore illuminato nel cono, linea libera: verdetto nullo); `floor_same_storey_sees` (guardia e giocatore entrambi sul ballatoio: allarme come a terra, la fascia segue gli occhi); `floor_stairs_within_band_sees` (giocatore a metà rampa, 1,5 m sopra: visto); `floor_bump_same_storey_only`; `floor_raised_gaze_sees_above` (con `RaiseGaze(8)` dello scenario: visto); con S2 `floor_guard_climbs_to_a_noise` (rumore sul ballatoio: la guardia indaga **dopo** aver salito la rampa, quota ≥ 2,5 m al primo sguardo attorno).
- Sulla punta del task, prima del passo 1, gli scenari della fascia **falliscono**: il briefing lo riporta (prova che possono fallire). Restano fuori dal `verify` del task finché il passo 1 non è unito: il Team Leader unisce 1 prima di 2.
- **C-2 «prima»:** `StepMeter` registra per passo i byte allocati e, sui 30 s, le raccolte per generazione; `LoadScenario` li **riporta, non li controlla** (non bloccante, verifica §5 M-01).

### 4.3 Passo 3 · Udito senza raggi inutili (¼ g)

- **Uscita anticipata (G-2):** `CanHear` restituisce falso se `distanza > noise.Radius` **prima** di ogni raggio. Risultato identico per costruzione: i muri possono solo ridurre il raggio (`WallDamping` 0,45), e senza muri `AudibleRadius` restituisce esattamente `noise.Radius` (confronto stretto: a distanza uguale si lancia il raggio come oggi).
- **Sonda riusata:** `HearingProbe` (classe C# in `shared/senses/`, **una per ascoltatore**, creata da `PerceptionComponent.Attach` e usata anche da `AlliesComponent.TakeShout`) tiene la query e l'array di esclusione; a ogni chiamata l'array si svuota e la proprietà `Exclude` si riassegna dopo ogni `Add` (in C# il getter restituisce una copia). Il dizionario del risultato con `using`. **Nessun oggetto di Godot statico nel `NoiseBus`** (ADR-022, regola 3: sopravviverebbe alla scena e darebbe «leaked at exit»). Le firme di oggi restano, con la sonda come parametro facoltativo: `dev/StepMeter.cs` continua a compilare.
- `LightSensor`: `using` sul dizionario di `IntersectRay` e sull'array di `GetNodesInGroup` (temporanei posseduti, regola 2). Il gruppo **si rilegge a ogni misura come oggi**: in M2.5 le lanterne della trappola entrano a metà livello; la cache del gruppo resta a CR-017 (C-4).

### 4.4 Passo 4 · Sotto-scene visive (¼ g)

- **`shared/actors/bodies/watchman_visual.tscn`** (cartella prevista in Architettura §13.9): radice `Node3D` senza script con `Body`, `Helm`, `Nasal` alle trasformazioni di oggi. In `Watchman.tscn` i tre `MeshInstance3D` lasciano il posto a un nodo `Visual` (istanza) **nella stessa posizione dell'elenco**; restano `Collision`, `Lantern` (luce di gioco), `Eyes`, `NavAgent`, `Mark` (il segno dell'allerta è lettura del gioco, D-07b) e i componenti. `Glass` resta figlio di `Lantern` (S3).
- **Contratto `Visual`** (per M2.3, e per M3 con modelli e scheletri): nodo `Node3D` figlio diretto del corpo, all'origine; il gioco non legge i suoi figli. Giocatore: `Visual` esiste già (`Player.tscn` istanzia `shared/player/Mannequin.tscn`); il contratto è `Visual` ruotato e scalato da `PlayerController`, nascosto da `CameraRig` in prima persona, `Mannequin.Apply(DyeDef)` per le tinte; si trova con il gruppo `player` (`PlayerController.Group`). Con S1 `Mannequin.tscn` e `Mannequin.cs` passano alla corsia Resa **senza spostarli**.
- Guida §22.0; Architettura §13.9 (stato di `bodies/`), proposta di nota ad ADR-021 nel rapporto.

### 4.5 Passo 5 · Equivalenza e misure finali (½ g)

- `dev/HearingReference.cs`: copia letterale dell'algoritmo di oggi (con la sua allocazione). Scenario `hearing_is_unchanged` nel cortile `GroupYard`: almeno 1000 coppie (origini su una griglia, ascoltatori, raggi 1,5–14 m, attraverso cancello e muri): **zero differenze** fra vecchio e nuovo; riporta i raggi risparmiati. `--negative`: il riferimento con il confronto non stretto, deve trovare differenze.
- `StepMeter` allineato al codice: niente raggi dell'udito oltre il raggio, niente raggi della vista fuori fascia; `load_twelve_actors` «dopo» con raggi, byte e raccolte accanto al «prima». Il budget di raggi del `verify` (1,3 medi, picco 72) non si tocca: può solo migliorare.
- `SceneSeparationTests` estesi agli attori: in `Watchman.tscn` nessun `MeshInstance3D` tipizzato salvo i figli di una luce `stealth_light` (S3); in `shared/actors/bodies/*_visual.tscn` e `Mannequin.tscn` nessun corpo, collider, marcatore né luce di gioco; `Visual` presente in `Watchman.tscn` e `Player.tscn`.
- Poi `verify` completo sul task integrato.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| I file della tabella del §4, nelle parti indicate; test nuovi; briefing in `docs/tasks/M2.9/sub/`; registro `docs/tasks/turni/m2.9.md`; Guida §21.1, §21.6, §22.0, §22.2, §22.5, §22.6, §29.5; Architettura §13.3, §13.6, §13.9, §13.11 | `shared/level_kit/` (compresi `LevelAttempt`, `InteriorZone`, `Checkpoint`: si usano), `levels/`, `shared/core/` (anche `Checkpoints`), `shared/player/` (nessuna riga: il contratto si documenta), `shared/ui/`, `shared/render/`, `frontend/`, `dev/GroupYard.cs`, `dev/ScenarioContext.cs`, `dev/PlayabilityBench.cs`, `dev/GroupBench.cs`, `dev/golden/`, `project.godot`, `.csproj`, `tools/`, `docs/tasks/M2.4/`, `docs/tasks/M2.6/` |

**Proprietà.** Gameplay possiede `shared/actors/`, le regole di percezione e ricognizione e, per questo task, `NoiseBus`, `HearingProbe` e le due righe di `LightSensor`. Usa senza modificarli `LevelAttempt` (M2.4) e `verify -Quick` (M2.6). **Rispetto a M2.4** (B, forse ancora aperto): nessun file in comune; la casa non è nel task e la fascia si prova nella scena di `dev/`. **Rispetto a M2.6**: è già nella milestone; nulla dei punti di controllo cambia.

**Dividendo.** Per M2.5: guardie che cacciano su due piani senza percepire attraverso i solai né «arrivare» da sotto (S2). Per M2.7: `RaiseGaze`, il contratto della lanterna alzata verso i tetti. Per la corsia Resa (M2.3, M3): `watchman_visual.tscn` e `Mannequin.tscn` da vestire, nodo `Visual` come contratto, gruppo `player`. Per tutti: `HearingProbe` e le misure di byte e GC (CR-059 certificazione, punti 1–2; base per CR-017).

**Partite di riferimento.** Prologo (riferimento e tre negligenti) e cortile identiche seme per seme dopo ogni passo. **Interno D–E:** se `interior_reference` di M2.4 è già nella milestone al momento della sincronizzazione e cambia, è l'effetto atteso di G-1 (la guardia in strada non percepisce più attraverso i solai): ci si ferma, decide il PM (§8).

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso Jolt come da eccezione) | `tools/verify.sh` o `tools\verify.ps1` sul task integrato |
| A2 | Partite di prologo e cortile identiche seme per seme dopo ogni passo | controllo rapido di ogni passo, `verify` |
| A3 | Vista, presenza e urto limitati alla fascia; sulla stessa quota e a metà rampa nulla cambia | scenari `floor_*` del §4.2, ciascuno rosso con `--negative` |
| A4 | `VerticalBand` (e con S2 `StoreyTolerance`) solo nei `.tres`, nessun valore nel C#; `Check` lo pretende | `ArchetypeTests`, revisione |
| A5 | `RaiseGaze`/`LowerGaze` funzionano e nessuno stato li chiama | `floor_raised_gaze_sees_above`, `grep` |
| A6 | (S2) Indagine e caccia raggiungono il piano del punto, non la sua proiezione | `floor_guard_climbs_to_a_noise`, `ReconRulesTests` |
| A7 | Udito identico: zero differenze su ≥ 1000 coppie; nessun raggio oltre il raggio del rumore | `hearing_is_unchanged` |
| A8 | Nessun oggetto di Godot statico nei sensi; nessun «leaked at exit»; `scene_reload_survives_gc` verde | revisione del diff, `verify` |
| A9 | Raggi, byte per passo e raccolte di `load_twelve_actors`, prima e dopo, nel rapporto (non bloccante) | `load_twelve_actors` |
| A10 | Guardia senza mesh nella scena di gioco (salvo S3), sotto-scene visive senza gioco, `Visual` presente | `SceneSeparationTests` |
| A11 | `ArchitectureTests` verdi; nessun file fuori dal §5 | `ArchitectureTests`, `git diff --stat` |

## 7. Documentazione

Passo 1: Guida §22.2 (la fascia, con un esempio numerico: occhi a 1,62 m, ballatoio a 3 m), §22.6 (tappe per piano, S2), §22.0; Architettura §13.3, §13.6. Passo 3: Guida §21.1 e §21.6 (uscita anticipata, udito sempre in 3D), Architettura §13.11 (la sonda come esempio della regola 5). Passo 4: Guida §22.0 (`Visual`), Architettura §13.9. Passo 5: Guida §29.5 (byte e raccolte nel resoconto del carico). Righe del Changelog nei briefing; nel rapporto: nota ad ADR-021 per gli attori, CR-059 punti 1–2 chiusi, C-4 rimasta a CR-017.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- **una partita cambia** dopo il passo 1 o 4: sul piano la fascia non deve tagliare nulla e le mesh non sono lette dal gioco; si cerca il punto con lo scarto e il seme; nulla si rigenera;
- `hearing_is_unchanged` trova una differenza: si torna al confronto di oggi e ci si ferma con la coppia;
- la sonda non si può riusare senza allocare (marshalling di `Exclude`): si consegna l'uscita anticipata da sola e si riporta la misura;
- `interior_reference` cambia dopo la sincronizzazione con M2.4: rapporto con seme e storia prima e dopo; il PM decide se rigenerare in un passo dichiarato;
- (S2) la guardia non sale la rampa nella scena di prova: navigazione o misure della rampa; niente ritocchi a `NavigationMesh` o ai numeri di locomozione senza dirlo;
- serve toccare `shared/player/`, `shared/level_kit/`, `levels/` o `LevelAttempt`: ci si ferma, arbitra il PM.

## 9. Consegna

Branch `sub/m2.9/gameplay-ia-1`, `qualita-2`, `gameplay-ia-3`, `gameplay-ia-4`, `qualita-5` pushati con i briefing in `docs/tasks/M2.9/sub/`; rapporto in `docs/tasks/M2.9/RAPPORTO.md` su `sub/m2.9/team-leader`, con le misure di C-2, i tempi divisi tra produzione e qualità (obiettivo < 35 %) e i turni del PC con B.

Checklist di playtest proposta: F6 su `FloorsSmoke.tscn`: in piedi sul ballatoio sopra la guardia (niente), poi sulla rampa davanti a lei (visto), poi accanto a lei sul ballatoio; (S2) un passo di corsa sul ballatoio e la guardia che sale; una partita del prologo e una del cortile (nulla è cambiato); in prima persona il manichino resta nascosto e le tinte del costume sono quelle scelte.

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Sotto-scena del giocatore | **Resta `shared/player/Mannequin.tscn` (con `Mannequin.cs`)**, assegnata alla corsia Resa per nome: nessun file spostato, `frontend/` non si tocca | Spostarla in `shared/actors/bodies/player_visual.tscn`: una sola regola per cartella, ma tocca `Player.tscn` e la creazione del personaggio |
| S2 | Tappe per piano | **Sì, in M2.9** (+¼ g): senza, in M2.5 una guardia al fondaco «arriva» allo studio stando sotto e cerca nel posto sbagliato (stupidità degli avversari) | Rinviare a M2.5, che diventerebbe anche un rifacimento del cervello |
| S3 | Vetro della lanterna | **Resta figlio di `Lantern`** nella scena di gioco (si muove con la luce); eccezione dichiarata nel test, la risolve M3 con l'aggancio alla mano | Spostarlo in `watchman_visual.tscn` con un `RemoteTransform3D` che segue la luce |
| S4 | Numeri | Fascia **±2,0 m** (D-43); tolleranza di piano **1,5 m** (S2) | Valori indicati dal committente |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | Prima stesura | — |
