# Briefing M2.12 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.12/kit-di-livello-3` · ultimo commit: quello di questo briefing |
| Base | `task/m2.12-salvataggio-su-disco` (`4226161`) |
| Passo dell'ordine | 3 · Scrittura su disco e «Riprendi» |
| Build e test | 0 avvisi · 602 test verdi (nel worktree) |
| Verifica di `qualita` | da fare. Mio controllo rapido `verify.ps1 -Quick -Scenarios checkpoint,menu`: **QUICK GREEN**, 38 controlli, partite di riferimento identiche, nessuna riga ERROR/WARNING |

## Che cosa ho fatto

Un punto di controllo **nuovo** solleva `Checkpoints.Reached`; `SaveStore` (statico, agganciato da `GameState`, nessun autoload) scrive lo slot `user://saves/slot1.json` in modo atomico. Il menu accende «Riprendi» con un salvataggio valido, mostra il luogo sotto il pulsante e riporta il giocatore nella sezione salvata; la fine del livello cancella lo slot. `ScenarioRunner` isola i salvataggi degli scenari e spegne la scrittura.

| File | Modifica |
|---|---|
| `shared/core/Checkpoints.cs` | evento statico `Reached(SectionStart)`; `Reach` e `Restore` passano da `Hold` (privato), solo `Reach` solleva l'evento e solo se il punto tenuto cambia |
| `shared/core/save/SaveStore.cs` (+ `.uid`) | nuovo: slot, scrittura atomica, lettura tollerante, `IsKnown`, `LevelFinished`, `Delete`, interruttore e cartella |
| `shared/core/save/SaveGame.cs.uid`, `SaveRules.cs.uid` | generati da Godot |
| `shared/core/GameState.cs` | `SaveStore.Attach()` in `_EnterTree`, `_ExitTree` con `SaveStore.Detach()`, metodo nuovo `ApplySave(SaveGame)` (profilo, difficoltà, progressione) |
| `shared/level_kit/LevelAttempt.cs` | **una riga** (eccezione dichiarata): `End()` diventa `{ Over = true; SaveStore.LevelFinished(GetParent()?.SceneFilePath); }` |
| `frontend/menu/MainMenu.cs` | «Riprendi» acceso solo con `TryLoad`, focus su «Riprendi» se acceso, `Resume`, `PlaceKey` |
| `frontend/menu/MainMenu.tscn` | Edit puntuale: `Label` `ContinuePlace` (unique, `FaintLabel`, nascosta) subito sotto `Continue` nel `VBoxContainer` `Menu` |
| `localization/strings.csv` | blocco dopo `MENU_QUIT`: `SAVE_PLACE_HOUSE`, `SAVE_PLACE_TRAP` (en/it); `strings.en/it.translation` rigenerati dall'importazione |
| `dev/ScenarioRunner.cs` | `SaveFolder = "user://saves-scenarios/"`, `IsolateSaves()` all'avvio, cartella e interruttore spento prima di ogni scenario |
| `tests/.../CheckpointsTests.cs` | 5 test dell'evento |
| `docs/tech/TECHNICAL_GUIDE.md` | §26.12 punto 4 aggiornato, §26.16 ricetta del salvataggio, §29.7 scenari isolati |

### API per gli scenari (passo 4)

- `SaveStore.Folder` (default `SaveStore.DefaultFolder` = `user://saves/`); negli scenari vale `ScenarioRunner.SaveFolder` = `user://saves-scenarios/`, svuotata all'avvio del runner.
- `SaveStore.SlotFile` = `slot1.json`; `SaveStore.SlotPath` = percorso `user://` dello slot (globalizzarlo con `ProjectSettings.GlobalizePath`); `SaveStore.TempSuffix` = `.tmp`.
- `SaveStore.WritingEnabled`: **spento prima di ogni scenario** dal runner. Spento = né scrittura né cancellazione (la lettura funziona). Uno scenario del salvataggio lo accende da sé.
- `SaveStore.Writes`: scritture riuscite dall'avvio del programma (per «una ripartenza non riscrive»).
- `SaveStore.TryLoad(out SaveGame)`, `SaveStore.IsKnown(SaveGame)`, `SaveStore.Write(SaveGame)`, `SaveStore.Build(SectionStart, GameState)`, `SaveStore.Delete()`, `SaveStore.LevelFinished(scena)`.
- Menu: pulsante `%Continue`, riga `%ContinuePlace`; `MainMenu.PlaceKey(sectionId)`.
- `GameState.ApplySave(SaveGame)`; `Checkpoints.Reached`.
- Attenzione per gli scenari: `SceneRouter.GoTo(menu)` quando si è già nel menu lascia per qualche fotogramma la vecchia istanza in `c.Scene`; per rileggere il menu va atteso il cambio di `GetInstanceId()` (`AwaitScene` da solo non basta).

### Verifiche dei percorsi (lette nel codice)

- `SceneRouter.ChangeScene` → `Checkpoints.SceneChanging(scena)`: con la scena del salvataggio il punto restituito da `Restore` resta; `LevelAttempt._EnterTree` legge `Checkpoints.For(scena)` e `OnLevelReady` chiama `EnterSection`, che rifà `Reach` con lo stesso ordine: niente evento, niente scrittura.
- Chiamanti di `LevelAttempt.End()`: `PrologueLevel.OnDormerUsed` (abbaino, unico nel gioco) e `dev/HouseScenarios.cs` in `--negative` (scrittura spenta negli scenari: non cancella nulla). Nessun altro: la cancellazione è giusta.
- Sezioni reali del prologo (letto, non modificato): `Sections/House` `Id = "house"` (ordine 0), `Sections/Trap` `Id = "trap"` (ordine 1) → chiavi `SAVE_PLACE_HOUSE`, `SAVE_PLACE_TRAP`.

## Numeri introdotti o cambiati

Nessun numero di gioco. Costanti di formato/percorso: slot `slot1.json`, cartella `user://saves/`, cartella degli scenari `user://saves-scenarios/`.

## Test e scenari

- `CheckpointsTests` (+5): evento una volta per ogni punto nuovo; mai per stesso ordine (anche dopo `SceneChanging` della stessa scena) né per ordine precedente; sì per un'altra scena; mai per `Restore` (e la `Reach` di caricamento sullo stesso ordine dopo `Restore` non lo solleva); mai per scena o sezione vuota.
- **Prova a mano** con uno scenario temporaneo nel cortile (non committato; `Scenarios.cs` è di `qualita`), 18/18 verdi e nessuna riga ERROR/WARNING: cartella degli scenari vuota all'inizio; nessuna scrittura al caricamento; zona `MiddleZone` → una scrittura e file presente (JSON con `GameVersion`, sezione, profilo, difficoltà, senza seme); cattura e ripartenza → nessuna riscrittura; menu → punto dimenticato, «Riprendi» acceso e con il focus, riga nascosta per `middle` (nessuna chiave); «Riprendi» → cortile, sezione `middle`, giocatore sul marcatore, nessuna riscrittura; `End()` → file cancellato; file `{ broken` → «Riprendi» spento; salvataggio `house` del prologo scritto a mano → acceso con «Casa del mercante · ingresso»; tintura di un altro costume → spento.
- Controllo rapido: `verify.ps1 -Quick -Scenarios checkpoint,menu` verde (partite di riferimento identiche, `checkpoint_*`, `section_start_is_deterministic`, `caught_then_quit_stays_in_menu`).

## Righe proposte per il Changelog

### Aggiunto
- Il punto di controllo raggiunto si salva su disco (`user://saves/slot1.json`, scrittura atomica, un solo slot) e «Riprendi» nel menu riporta alla sezione salvata con lo stesso personaggio, la stessa difficoltà e la stessa progressione; sotto il pulsante una riga con il luogo (CR-006, D-12, D-46, S1, S3).
- Evento `Checkpoints.Reached` sollevato solo per un punto nuovo; `SaveStore` in `Core` (nessun autoload) e `GameState.ApplySave` (CR-006, D-46).

### Modificato
- La fine del prologo (abbaino) cancella il salvataggio del prologo (S2).
- Gli scenari usano una cartella di salvataggi propria, svuotata all'avvio, con la scrittura spenta: banco e partite di riferimento non toccano il salvataggio del giocatore (D-46).

### Corretto
-

## Testo proposto per l'ADR «Salvataggio dei punti di controllo su disco» (numero dal PM)

> **Contesto.** D-41 teneva il punto di controllo solo in memoria; D-46 chiede che sopravviva alla chiusura del gioco, senza salvataggi liberi (D-12).
>
> **Decisione.** Un solo slot, `user://saves/slot1.json`, con un record di soli valori (`SaveGame`: versione del formato, versione del gioco, ora UTC, scena, sezione, ordine, i cinque campi del profilo, percorso della `DifficultyDef`, progressione; nessun seme, D-10), serializzato con `System.Text.Json` (`SaveRules`, puro e testato). La scrittura avviene solo all'evento `Checkpoints.Reached`, sollevato quando il punto tenuto cambia: mai per tick, mai alla ripartenza dalla stessa sezione, mai al ripristino (`Restore`). `SaveStore` è una classe statica di `Core` agganciata da `GameState` (nessun autoload nuovo) e scrive in modo atomico (file temporaneo e rinomina). La lettura è tollerante: file assente, corrotto, di altra versione o con id, difficoltà o scena sconosciuti valgono «nessun salvataggio», senza eccezioni né righe di errore. «Riprendi» rimette profilo, difficoltà e progressione, ripristina il punto in `Checkpoints` e carica la scena dal `SceneRouter`: `LevelAttempt` riparte dalla sezione come dopo una cattura. La fine del livello (`LevelAttempt.End`) cancella lo slot della sua scena. Gli scenari usano `user://saves-scenarios/` con la scrittura spenta.
>
> **Conseguenze.** Il salvataggio non cambia le partite (nessun seme, nessuno stato degli attori: la scena si ricarica intera). Aggiungere un campo è una decisione del committente e alza `SaveGame.CurrentVersion` (i file vecchi si ignorano). Il salvataggio tra capitoli arriva con il capitolo 1 (M4).

## Dubbi, scelte lasciate aperte, rischi

- **Scelte mie (motivate):** `WritingEnabled` spento blocca anche la cancellazione (così uno scenario non tocca mai il disco senza accenderlo); `Resume` fa `Checkpoints.Clear()` prima di `Restore` (nel menu il punto è già vuoto, ma così un punto residuo di un'altra partita non lo blocca); `IsKnown` accetta solo difficoltà `.tres` nella cartella di `DifficultyDef.NormalPath` e scene `.tscn` esistenti (evita di caricare risorse arbitrarie e un `PushError` del router); `Resume` spegne il pulsante dopo la pressione (niente doppio caricamento).
- `GameState.ApplySave` è un metodo nuovo (consentito dall'ordine, dichiarato). `GameState._ExitTree` è nuovo (solo `Detach`).
- Non ho esteso `LocalizationTests.Keys_written_in_code_and_scenes_exist` al prefisso `SAVE`: la costante `"SAVE_PLACE_"` del menu verrebbe presa per una chiave. Non ho aggiunto un test «ogni sezione del prologo ha la sua chiave»: bloccherebbe M2.5 se aggiungesse sezioni; senza chiave la riga resta semplicemente nascosta. Il PM decida se volerlo.
- I file `.translation` sono rigenerati dall'importazione (come in M2.4) e committati con il CSV: al merge con M2.5/M2.11 vanno rigenerati se anche loro toccano `strings.csv`.
- `SavedAt` usa l'ora reale: è informativo, non entra nel gioco né nelle partite.
