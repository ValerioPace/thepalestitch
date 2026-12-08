# Briefing M1.8 · passo 6 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-6` · codice in `d1e0025`, briefing nel commit successivo |
| Base | `ee5cef4` (punta del task con i passi 1, 1b, 2, 3, 4, 5 uniti) |
| Passo dell'ordine | 6 · Cablaggio nel prologo, `PrologueLevel` ridotto (§4.5) |
| Build e test | 0 avvisi · 320 test verdi (nel worktree) |
| Verifica | `verify` completo nel worktree su `d1e0025`: **VERIFY GREEN** — 320 test, 177 controlli degli scenari, 0 falliti, avviso Jolt tollerato 1; partite di riferimento **identiche** (10/10 per i quattro percorsi). La verifica indipendente di `qualita` resta da fare |

## Che cosa ho fatto

Il prologo è cablato con i componenti del kit dei passi 2–5; `PrologueLevel` non ha più `_Process` né logica di campana, serratura o suggerimenti: collega gli eventi C# dei componenti all'HUD e alla camera e decide la fine. Il gioco non cambia: partite identiche seme per seme, stessi rumori dentro e fuori dal passo fisico (133 / 9 sulle tre partite di misura, come al passo 1).

| File | Modifica |
|---|---|
| `levels/prologue/PrologueLevel.cs` | Riscritto come collegamento: `NodePath` nuovi `BellPath`, `TutorialPath`, `ObjectivePath`; tolti `BellEvery`, `BellSeconds`, `LockNoiseRadius`, `LockNoiseEvery` (ora sui componenti, `dev/` non li usava); `DoorPath` letto come `LockInteraction`. Invariati per `dev/`: `DoorOpened`, `BellRinging` e `SecondsToBell` (delegati alla campana), `OnAlarm(Node)` privato, `After`. Nessun `_Process` |
| `levels/prologue/thepalestitch_prologue.tscn` | Modifiche puntuali: 5 `ext_resource` nuovi e quello di `Interactable.cs` sostituito da `LockInteraction.cs`; script su `PatrolRound` e `SearchPoints` (nomi, trasformazioni e figli invariati); `MerchantDoor` con `LockInteraction` e `process_priority = -1`; tre `NodePath` sulla radice; in fondo alla scena i nodi nuovi `Bell` (`process_priority = -2`), `Tutorial` con sei `TutorialTrigger` e le loro forme (6 `BoxShape3D` nuovi), `ObjectiveTracker` |
| `shared/level_kit/AmbientNoiseSource.cs` | Ritocco: `_ExitTree` azzera `NoiseBus.AmbientMask` se la sorgente esce dall'albero mentre suona (serve senza script di livello, p. es. `KitSmoke`; nel prologo il livello fa comunque `NoiseBus.Reset()` subito dopo) |
| `shared/level_kit/PatrolRoute.cs.uid`, `PointSetNode.cs.uid`, `SearchPointSet.cs.uid`, `rules/PointSetRules.cs.uid` | Nuovi, generati dall'importazione headless. Gli `.uid` scritti a mano nei passi 3–5 sono stati accettati così come sono (nessuna modifica dopo l'importazione) |
| `dev/scenes/KitSmoke.tscn` | Nuova: pavimento, due muri, `PatrolRoute` con una guardia, `SearchPointSet`, `AmbientNoiseSource` (32/7 s accorciati a 4/2 s, `FirstAt` 0,25), `LockInteraction`, il giocatore, una luce e una camera di sola lettura (fuori dal gruppo `stealth_light`). **Nessuno script di livello** |
| `dev/LevelKitScenarios.cs` | Due scenari nuovi (sotto) |
| `dev/Scenarios.cs` | Solo due righe di registrazione nel blocco `// M1.8` |
| `docs/tech/TECHNICAL_GUIDE.md` | §23 riscritto (componenti, avvio, ordine nel frame, uscite, contratto con `dev/`, `KitSmoke`); §26.10 nuova ricetta «Un livello nuovo con il kit»; una frase corretta in §18.4 e in §21.4 che attribuivano porta e campana a `PrologueLevel` |
| `docs/tech/ARCHITECTURE.md` | §6.6 (tabella dei componenti), §7.3 (albero della scena), §13.8 (prima/dopo e regole del collegamento) |

### Ordine nel frame (vincolo 1) e perché vale

Prima, il `_Process` della radice del livello faceva suggerimenti → campana → serratura, e girava **prima di ogni altro nodo della scena** (priorità 0, la radice è il primo nodo in ordine d'albero). Ora: `Bell.process_priority = -2`, `MerchantDoor.process_priority = -1`, tutti gli altri 0. Godot ordina i `_Process` per priorità crescente e, a parità, in ordine d'albero; quindi in ogni frame la campana aggiorna `AmbientMask`, poi la serratura emette, poi tutto il resto (rig, HUD, manichino…) — esattamente la sequenza di prima rispetto ai nodi della scena. La priorità non dipende dalla posizione nell'albero, per questo ho potuto mettere `Bell` in fondo alla scena. Unica differenza: con priorità negative i due componenti girano anche prima degli autoload, mentre prima il livello girava dopo; nessun autoload ha un `_Process` che tocchi il gioco (`_Process` esistono solo in `CameraRig`, `Mannequin`, `Hud`, `LightGem`, `DebugOverlay`, `IntroCinematic`, `PointSetNode` disattivato in gioco). Gli ingressi del banco e degli scenari arrivano dai segnali `physics_frame`/`process_frame` o da `_UnhandledInput`, che precedono i `_Process` in ogni caso. Lo scenario `prologue_is_wired_with_the_kit` controlla le priorità.

### Altre scelte di cablaggio

- **Fine partita (vincolo 2).** `EndMatch()` in `Opened` e in `OnAlarm`: `_over = true`, `_bell.SetProcess(false)` (la campana si ferma dov'è, come quando il vecchio `_Process` del livello si fermava), suggerimenti sospesi. La maschera la azzera il livello come prima. `OnAlarm` chiama `_lock.Stop()` (nessun evento) al posto di `_picking = false`. `OnLockOpened` non ha la guardia `_over`, come il vecchio `Finish`.
- **Suggerimenti (vincolo 3).** Ogni area va da Z −11 (fondo del vicolo, il muro più a nord raggiungibile) a Z 3,5 (parapetto), alta 2 m, e dal suo bordo ovest fino a X 29 (muro est della strada): «essere dentro» equivale a «X ≥ soglia» come prima, anche nel vicolo e nel cortile. `HintMove` parte da −100 come chiesto (contiene la partenza a −18,5). Layer 4, maschera 2, `monitorable` spento scritti anche nella scena. Non toccano il gioco: non sono corpi statici (la mesh di navigazione legge solo i collider statici, `geometry_parsed_geometry_type = 1`); nessuna query di raycast del progetto ha `CollideWithAreas` (cercato); la sonda del giocatore filtra `Interactable` e comunque non vede aree non `monitorable`. I nodi nuovi stanno **in fondo** alla scena, così i corpi fisici di prima vengono creati nello stesso ordine (prudenza per Jolt).
- **Obiettivo (vincolo 4).** Il tracker è dopo l'HUD e prima del `_Ready` del livello: il livello si iscrive a `Changed` e poi chiama `_hud.SetObjective(_objective.Current)`.
- **Serratura (vincolo 5).** Il livello non si iscrive più a `Interacted` (lo fa il componente). `Started`: pausa dei suggerimenti, `EnterFirstPerson(LookTarget, scripted: true)`, obiettivo «scassina», `HINT_LOCKPICK`, barra a `Fraction` (stesso ordine di prima). `Cancelled`: esce dalla prima persona, barra e suggerimento via, obiettivo «raggiungi», suggerimenti ripresi. `Opened`: ciò che faceva `Finish`.
- **Eventi dei componenti**: iscrizione in `_Ready` (servono i nodi), disiscrizione in `_ExitTree`; `GameEvents.AlarmRaised` resta in `_EnterTree`/`_ExitTree`.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `Bell` (prologo) | `process_priority` | −2 | Ordine nel frame di prima (campana prima della serratura, entrambe prima del resto) |
| `MerchantDoor` (prologo) | `process_priority` | −1 | idem |
| `Tutorial/Hint*` (prologo) | bordo ovest X | −100, −16, −13, −8, −2, 15 | Soglie della tabella `Hints` di prima |
| `Tutorial/Hint*` (prologo) | estensione | X fino a 29, Z da −11 a 3,5, Y da 0 a 2 | Muri della scena (muro est della strada, fondo del vicolo, parapetto) |
| `Bell` (prologo) | `Every`, `Seconds`, `FirstAt`, `Rise`, `Fall` | default 32, 7, 0,5, 4, 3 (non scritti nella scena) | Valori di prima (passo 3) |
| `MerchantDoor` | `NoiseRadius`, `NoiseEvery` | default 2,2 m, 0,6 s (non scritti nella scena) | Valori di prima (passo 5) |
| `KitSmoke` | campana | `Every` 4 s, `Seconds` 2 s, `FirstAt` 0,25 | Solo prova: suona dopo 1 s |

Nessun numero di gioco cambiato.

## Test e scenari

- `kit_works_without_a_level_script` (A5): la radice di `KitSmoke` non ha script; la campana suona, maschera (picco 1,0) e tace; la serratura, avviata con due `Interact` di fila, emette `Started` una volta e `Opened` una volta, nessun `Cancelled`, `IsOpen` e porta disabilitata, 3 rumori `Tool`; la guardia arriva al secondo punto della ronda (in 6,4 s). 5 controlli.
- `prologue_is_wired_with_the_kit`: `PatrolRound` è una `PatrolRoute` di 4 punti, `SearchPoints` un `SearchPointSet` di 11 (proposte del passo 2); priorità campana < serratura < 0; sei trigger con chiavi e bordi ovest di prima; nessun suggerimento prima di 1 s; con la guardia ferma e il giocatore spostato verso est i suggerimenti escono nell'ordine di sempre; nessun suggerimento durante lo scasso, ripresi dopo l'annullamento; obiettivo REACH → PICK → REACH (proposte dei passi 4 e 5). 9 controlli.
- Restano verdi gli scenari che dipendono dal cablaggio: `lock_hint_survives_bell`, `sneak_is_a_toggle` (`Busy` alla serratura, ritorno a `Sneak`), `caught_then_quit_stays_in_menu` (`OnAlarm` per riflessione), `hud_follows_game_events`, `scenes_load`, `prologue_reachability` (385 m², come al passo 1), `noises_outside_physics_before` (9 fuori, 133 dentro: identico al «prima»).
- Nessun `PushError` negli scenari; log del motore pulito salvo l'avviso Jolt tollerato.

**Verify completo** (worktree, `d1e0025`, 15:51–15:56): build OK con avvisi come errori; 320 test; importazione; 177 controlli; **VERIFY: GREEN**; «10 games identical» per `reference`, `careless_standing`, `careless_walking`, `careless_torch`.

**Alternanza del PC.** `X:/Projects/thepalestitch/docs/tasks/PC.md` **non esiste** nella cartella principale (c'è solo nella copia del worktree, con la tabella vuota) e il mio worktree non può scrivere fuori di sé, quindi non ho potuto aggiungere la riga. Prima di lanciare ho controllato che non girassero processi Godot né `dotnet` (15:50): nessuno; nessuna attesa. Riga da riportare a mano: `| TL B (M1.8) | kit-di-livello-6: verify completo | 2026-12-08 15:51 | 2026-12-08 15:56 |`.

## Righe proposte per il Changelog

### Aggiunto
- Scena `dev/scenes/KitSmoke.tscn`, fatta solo di componenti del kit e senza script di livello, e scenari `kit_works_without_a_level_script` e `prologue_is_wired_with_the_kit` (CR-014, M1.8).

### Modificato
- Il prologo è composto con il kit di livello: ronda (`PatrolRoute`), nascondigli (`SearchPointSet`), campana (`Bell`, `AmbientNoiseSource`), sei suggerimenti (`TutorialTrigger`), obiettivo (`ObjectiveTracker`) e serratura (`LockInteraction` sulla porta del mercante), configurabili nell'Inspector; `PrologueLevel` si limita a collegarli e non ha più `_Process`. Il gioco non cambia: partite di riferimento identiche (CR-014, M1.8).
- La campana, uscendo dalla scena mentre suona, azzera il mascheramento dei passi (CR-014, M1.8).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **`PC.md` della cartella principale assente** (sopra): il protocollo d'alternanza non è stato seguito alla lettera; il Team Leader valuti dove tenere il file.
- **`KitSmoke` senza mesh di navigazione.** Senza script nessuno la cuoce; una `NavigationMesh` scritta a mano nella scena (un quadrilatero) bloccava la guardia sul posto, quindi l'ho tolta: `World` è un `Node3D` e la guardia va dritta (ripiego di `LocomotionComponent`). Basta per la prova. Se si vuole un kit che cuoce da sé, serve un componente (p. es. `NavigationBaker`) da decidere: non l'ho aggiunto.
- **Area dei suggerimenti oltre il «da muro a parapetto»**: ho esteso le aree a nord fino al fondo del vicolo (Z −11), non solo fino alle case (Z −3), per riprodurre la soglia sulla sola X anche nel vicolo e nel cortile. Con aree solo sulla strada un suggerimento non comparirebbe entrando nel vicolo prima di averlo visto in strada. Cambia solo ciò che si vede.
- **Più suggerimenti nello stesso passo fisico** (p. es. dopo un annullamento alla porta, sei aree insieme): l'HUD mostra l'ultimo notificato (`HINT_DOOR`); prima ne usciva uno per frame, con lo stesso risultato finale (già segnalato nel passo 4).
- **Priorità negative e autoload**: campana e serratura girano ora anche prima degli autoload; oggi nessun autoload ha un `_Process` di gioco (vedi sopra). Con FIX-007 (passo 8) la regola si trasferisce alla priorità del passo fisico: va ricordato al passo 8 (`process_physics_priority` sui due nodi, oppure ordine verificato con le partite).
- §18.4 e §21.4 della Guida: ho corretto una frase ciascuno perché attribuivano porta e campana a `PrologueLevel`; fuori dai paragrafi indicati, ma sarebbero rimaste false.
- `Interactable.cs` non è più usato da nessuna scena (resta la base di `LockInteraction`).
