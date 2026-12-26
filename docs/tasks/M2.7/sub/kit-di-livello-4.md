# Briefing M2.7 · passo 4 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.7/kit-di-livello-4` · codice in `72973f6` (revisione 1.2) e `eadb355` (collegamento e testi); Guida, Architettura e briefing nel commit successivo |
| Base | `origin/task/m2.7-fuga-dai-tetti` a `0f10d9e` (passi 1, 2, 3 e 3b uniti) |
| Passo dell'ordine | 4 · Collegamento, salvataggio, testi (§4.4), con la revisione 1.2 di `REVISIONI.md`. **S-10 revisione 1.2 applicata** |
| Build e test | 0 avvisi · 721 test verdi (nel worktree) |
| Verifica di `qualita` | da fare. Controllo rapido mio: `tools\verify.ps1 -Quick -Scenarios checkpoint,save_,dormer,house` → QUICK: RED **solo per i due scenari attesi** del vecchio finale (sotto), 185 passati e 3 controlli rossi, partite di riferimento identiche, 1 min 53 s |

## Che cosa ho fatto

L'abbaino non chiude più il prologo: passa ai tetti con `LevelAttempt.LeaveTo` (sezione `roofs`), senza banner e senza menu, e il salvataggio non si cancella. Nei tetti il salto è acceso, l'HUD dà obiettivo e suggerimenti, l'arrivo su G5 chiude il tentativo (`End()`, salvataggio cancellato), mostra il banner di fine del graybox e dopo 7 s torna al menu. Revisione 1.2: la sezione chiesta da `LeaveTo` vale solo per la sua scena.

| File | Modifica |
|---|---|
| `shared/level_kit/LevelAttempt.cs` | `RequestedScene` (lettura pubblica, scrittura solo di `LeaveTo`); il setter di `RequestedSection` azzera `RequestedScene`; `_EnterTree` chiede la regola pura e azzera comunque la richiesta |
| `shared/level_kit/rules/SectionRules.cs` (+ `.uid`, nuovo) | `StartSection(sezione chiesta, scena chiesta, scena, punto tenuto)` |
| `levels/prologue/PrologueLevel.cs` | `OnDormerUsed` → `LeaveTo(RooftopsLevel.ScenePath, RooftopsLevel.SectionRoofs, RoofsFade)`; `[Export] RoofsFade`; tolto `After` (non serviva più a nulla) |
| `levels/prologue/RooftopsLevel.cs` | Costanti pubbliche `ScenePath` e `SectionRoofs`; `JumpEnabled = true`; obiettivo; `HINT_JUMP` all'avvio della sezione; `HINT_BREATH` al primo esaurimento del tentativo (`GameEvents.StaminaChanged`); fine provvisoria su G5 (`End`, banner, `GoHome`); `After` come nel prologo; `[Export] HintSeconds`, `EndSeconds`, `EndFade` |
| `localization/strings.csv`, `strings.en.translation`, `strings.it.translation` | Blocco dei tetti in fondo al file (sei chiavi); tolte `PROLOGUE_END_TITLE`/`_BODY`, non più usate; traduzioni rigenerate con l'importazione di Godot |
| `tests/.../LevelAttemptContractTests.cs` | `RooftopsLevel.cs` e `rooftops.tscn` nelle liste del contratto; cinque test della revisione 1.2 |
| `docs/tech/TECHNICAL_GUIDE.md` | §23 (nuovo finale), §23.2 (`RequestedScene`, `SectionRules`), §23.4 (abbaino, timer), §26.17 punti 4 e 5, §26.20 (collegamento dei tetti, ricetta «collegare un tetto o una scena nuova») |
| `docs/tech/ARCHITECTURE.md` | §6.6 riga di `LevelAttempt`, nota ad ADR-023 |

### Scelte

1. **Percorso della scena dei tetti:** `RooftopsLevel.ScenePath` (`const`), con `SectionRoofs` reso pubblico. `frontend/Routes` non è visibile da `levels/` (G5) e la scena del prologo non si tocca (quindi niente `[Export]` di percorso impostato nella scena): il posto naturale è lo script della scena d'arrivo, come `Routes` lo è per il front end. Il percorso è `res://` perché `RequestedScene` si confronta con `SceneFilePath`.
2. **Dissolvenza abbaino → tetti:** `[Export] RoofsFade = 0.7f` su `PrologueLevel` (la dissolvenza di sempre del router; nessun numero nuovo di gioco). Non è nella scena, che non si tocca: vale il difetto.
3. **Abbaino:** resta tutto ciò che fermava la partita (`EndMatch`: campana, arrivo delle guardie, forzatura, suggerimenti; maschera azzerata; gambe bloccate, suggerimento di contesto vuoto); al posto di `End()` + banner + `After(7 s, GoHome)` c'è `LeaveTo`. `LeaveTo` imposta `Over`: un allarme durante la dissolvenza non conta.
4. **Fine su G5:** stesso meccanismo del vecchio finale del prologo: `Attempt.End()` (cancella lo slot, che a quel punto è dei tetti: S2 di M2.12), gambe bloccate, `SetContextHint("")`, `ShowBanner(PROLOGUE_ROOFS_END_TITLE, PROLOGUE_ROOFS_END_BODY)`, `After(EndSeconds = 7, GoHome(EndFade = 1,2))` con il timer figlio del livello (FIX-014). Avviene nel passo fisico, subito dopo `Finished`. Se il tentativo è già finito (caduta) non fa nulla.
5. **Caduta:** verificato, `OnFallen` → `Fail()` e `OnCaught` blocca solo le gambe: nessun banner «visto».
6. **Suggerimenti da `RooftopsLevel`, non `TutorialTrigger`** (la scena non si tocca): `HINT_JUMP` a ogni avvio della sezione `roofs`, cioè all'arrivo e dopo ogni caduta (come i `TutorialTrigger` del prologo, che si rivedono a ogni ripartenza); `HINT_BREATH` la prima volta nel tentativo che `PlayerController.Exhausted` è vero, letto all'evento `GameEvents.StaminaChanged` (iscrizione in `_EnterTree`, disiscrizione in `_ExitTree`); `Exhausted` è già aggiornato quando l'evento parte. Durata `HintSeconds` 8 s, il difetto di `TutorialTrigger.Seconds`. All'Avvelenatore il primo esaurimento lo ferma il secondo fiato: vedrà il suggerimento al secondo, se ci arriva.
7. **Obiettivo:** `Hud.SetObjective("PROLOGUE_OBJ_ROOFS")` in `_Ready`: un solo obiettivo, niente `ObjectiveTracker` nella scena.
8. **Chiavi:** prefissi già controllati da `LocalizationTests` (`PROLOGUE_`, `HINT_`), così il test vede le chiavi scritte nel codice; `HINT_JUMP` usa il segnaposto `{jump}` (azione vera, FIX-009). `SAVE_PLACE_ROOFS` sta nel blocco dei tetti, non accanto a `SAVE_PLACE_HOUSE`, come chiede l'ordine («blocco proprio»). `PROLOGUE_END_TITLE`/`_BODY` tolte: nessun file del progetto le usava più.
9. **Revisione 1.2:** il setter di `RequestedSection` azzera `RequestedScene`, così chi imposta solo la sezione (scenari, banchi, `ScenarioContext.LoadAtSection`) ha sempre il significato di prima anche se un `LeaveTo` precedente aveva lasciato una scena; `LeaveTo` imposta la sezione e poi la scena (un test lo controlla). La regola pura: richiesta non vuota e scena chiesta vuota o uguale → la richiesta; altrimenti il punto tenuto per questa scena (`Checkpoints.For`, senza effetti collaterali), o l'inizio. `SceneRouter` e `Core` non toccati.

### Testi

| Chiave | Inglese | Italiano |
|---|---|---|
| `PROLOGUE_OBJ_ROOFS` | Cross the roofs to the chandler's shop. | Attraversa i tetti fino alla bottega del candelaio. |
| `HINT_JUMP` | {jump} to jump. Running, you carry further. The shadow below marks where you land. | {jump} per saltare. Di corsa arrivi più lontano. L'ombra sotto di te segna dove atterri. |
| `HINT_BREATH` | Out of breath: no running now. Walk, or keep still, and it comes back. | Senza fiato non si corre. Cammina, o fermati, e tornerà. |
| `SAVE_PLACE_ROOFS` | The roofs of Woolgate | I tetti di Woolgate |
| `PROLOGUE_ROOFS_END_TITLE` | The Chandler's Shop | La bottega del candelaio |
| `PROLOGUE_ROOFS_END_BODY` | Here the graybox ends. Below, the city wakes to the bell, and it is looking for you. | Qui finisce il graybox. Sotto, la città si sveglia alla campana, e ti cerca. |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `PrologueLevel` (C#, difetto; non nella scena) | `RoofsFade` | 0,7 s per metà | Dissolvenza di sempre di `SceneRouter.GoTo` |
| `RooftopsLevel` (C#, difetto; non nella scena) | `HintSeconds` | 8 s | Difetto di `TutorialTrigger.Seconds` |
| `RooftopsLevel` (C#, difetto; non nella scena) | `EndSeconds` · `EndFade` | 7 s · 1,2 s | Quelli del vecchio finale dell'abbaino (`After(7.0, GoHome(1.2f))`) |

Nessun numero di gioco (salto, fatica, tegole, assi) cambiato.

## Test e scenari

- `LevelAttemptContractTests` (+5): richiesta per la scena che si carica = sua sezione (anche contro un punto tenuto); richiesta senza scena = vale per qualsiasi scena (come prima); senza richiesta, punto tenuto o inizio; **`LeaveTo` verso i tetti, poi menu, poi il prologo o il cortile partono dall'inizio**; `_EnterTree` usa la regola e azzera, il setter di `RequestedSection` azzera la scena, `LeaveTo` imposta la scena dopo la sezione. Le liste del contratto comprendono `RooftopsLevel.cs` e `rooftops.tscn` (`Attempt` primo figlio, nessuna chiamata vietata): erano il dubbio 10 del passo 3.
- `LocalizationTests` verdi (chiavi nel codice presenti, segnaposto uguali, `{jump}` azione vera).
- **Controllo rapido** (`checkpoint,save_,dormer,house` + partite di riferimento): **partite di riferimento identiche**; rossi soltanto, come atteso:
  - `dormer_ends_the_prologue` · «back to the menu after the end»: dopo l'abbaino la scena è `rooftops.tscn`, non il menu (è il nuovo finale);
  - `save_cleared_at_end` · «the shutter gives again» e «runs without exceptions» (`ObjectDisposedException` su `PrologueLevel`): il primo uso dell'abbaino ora avvia il passaggio ai tetti; lo scenario ricarica il prologo durante la dissolvenza, il router completa poi il passaggio e il secondo `PrologueLevel` che lo scenario usa viene liberato. Il resto dello scenario aspetta il vecchio finale (salvataggio cancellato dall'abbaino, menu dopo 8,5 s).
  - Nessun altro controllo rosso: `save_resume_trap` è verde; `checkpoint*`, gli altri `save_*`, `house*` verdi.
  Entrambi li riallinea `qualita` al passo 5.
- **Prova temporanea della catena** (`dev/TmpRoofProbe.cs` e una riga in `Scenarios.cs`, non committati e rimossi), 25 controlli verdi, nessuna riga `ERROR`/`WARNING` nel log: dalla `trap` con il salvataggio del prologo, imposta forzata, abbaino → tentativo chiuso, **durante la dissolvenza il file è ancora del prologo**, richiesta `roofs` legata a `rooftops.tscn`; dopo 2,5 s scena dei tetti, sezione `roofs`, richiesta azzerata, **salvataggio su disco = `rooftops.tscn`/`roofs`**, salto acceso, suggerimento `HINT_JUMP` visibile; caduta (giocatore sotto 4,2 m) → tentativo chiuso, **ripartenza dai tetti** nella sezione `roofs`, nessuna scrittura, salto acceso; G5 → `Reached`, tentativo chiuso, **salvataggio cancellato**, menu dopo 9,5 s. Revisione 1.2: router occupato (`GoHome`), abbaino (il `LeaveTo` va in coda), un altro `GoHome` lo sostituisce → menu con la richiesta `roofs` rimasta appesa; poi il prologo si carica **dall'inizio**, richiesta azzerata, nessun errore. Non provato con la prova: il suggerimento del fiato (servirebbero circa 7 s di corsa continua sui tetti); lo copre la lettura del codice, si vede al playtest o in uno scenario del passo 5.

## Righe proposte per il Changelog

### Aggiunto
- Dall'abbaino ai tetti (M2.7, CR-050): l'abbaino della camera porta sui tetti di Woolgate (`LevelAttempt.LeaveTo`, sezione `roofs`) senza banner né menu; il salvataggio non si cancella e l'ingresso nei tetti lo sovrascrive, quindi «Riprendi» riparte dai tetti.
- Fine provvisoria del graybox sulla bottega del candelaio (G5): banner «La bottega del candelaio», salvataggio cancellato, ritorno al menu dopo 7 s (M2.7, CR-050).
- Nei tetti il salto è acceso; obiettivo «Attraversa i tetti fino alla bottega del candelaio», suggerimento del salto a ogni avvio e del fiato al primo esaurimento (M2.7, CR-050, CR-063).
- Testi in inglese e italiano: `PROLOGUE_OBJ_ROOFS`, `HINT_JUMP`, `HINT_BREATH`, `SAVE_PLACE_ROOFS` («I tetti di Woolgate» sotto «Riprendi»), `PROLOGUE_ROOFS_END_TITLE`, `PROLOGUE_ROOFS_END_BODY` (M2.7).

### Modificato
- `LevelAttempt.RequestedSection` vale solo per la scena chiesta da `LeaveTo` (`RequestedScene`, regola pura `SectionRules.StartSection`); chi imposta solo la sezione resta come prima (M2.7, revisione 1.2).
- Il prologo non finisce più all'abbaino; tolte le chiavi `PROLOGUE_END_TITLE`/`PROLOGUE_END_BODY` (M2.7).
- Guida §23, §23.2, §23.4, §26.17, §26.20; Architettura §6.6 e nota ad ADR-023 (M2.7).

### Corretto
- Una richiesta di sezione rimasta appesa (passaggio di scena sostituito da un'altra richiesta durante la dissolvenza) non fa più partire il livello successivo da una sezione che non ha, con un errore nel log (M2.7, revisione 1.2; dubbio 2 del passo 1).

## Dubbi, scelte lasciate aperte, rischi

1. **Testi** scritti da me nel tono del gioco: da rivedere dal committente, in particolare il corpo del banner finale («la città si sveglia alla campana, e ti cerca»), che anticipa la caccia di M2.14–M2.15.
2. **`HINT_JUMP` a ogni caduta**: dopo dieci cadute lo si rilegge dieci volte. È il comportamento dei suggerimenti del prologo a ogni ripartenza; se disturba, si mostra solo al primo arrivo (servirebbe ricordarlo fuori dalla scena, quindi una scelta).
3. **`HINT_BREATH` all'esaurimento**, non al primo calo del filo: spiega perché non si corre nel momento in cui succede. All'Avvelenatore (secondo fiato) arriva al secondo esaurimento, se c'è.
4. **Scenari da riallineare al passo 5** (`qualita`): `dormer_ends_the_prologue` (ora l'abbaino porta ai tetti), `save_cleared_at_end` (lo cancella G5, non l'abbaino; il secondo uso dell'abbaino non va fatto mentre il primo passaggio è in corso), e la tabella della Guida §29 per queste due righe. `SaveScenarios.SaveDormerToMenu` (8,5 s) non vale più per l'abbaino.
5. `RoofsFade`, `HintSeconds`, `EndSeconds`, `EndFade` sono difetti del C# (le scene non si toccano in questo passo): se il committente li vuole nell'Inspector basta impostarli nelle scene in un passo successivo.
