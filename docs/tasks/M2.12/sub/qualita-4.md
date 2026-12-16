# Briefing M2.12 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m2.12/qualita-4` · ultimo commit: quello di questo briefing |
| Base | `origin/sub/m2.12/kit-di-livello-3` (`70abcd4`, passi 1–3) |
| Passo dell'ordine | 4 · Scenari e verify (il verify completo lo fa il Team Leader sul task integrato) · con la revisione indipendente del passo 3 |
| Build e test | 0 avvisi · 602 test verdi (nel worktree) |
| Verifica di `qualita` | QUICK GREEN — `verify.ps1 -Quick -Scenarios save_,scenarios_never_touch,checkpoint,menu`: 602 test, 115 controlli, partite di riferimento identiche seme per seme, nessuna riga `ERROR`/`WARNING`; i sei scenari nuovi falliscono con `--negative` |

## Che cosa ho fatto

Sei scenari del salvataggio su disco in `dev/SaveScenarios.cs` (registrati nel blocco `// M2.12` di `Scenarios.cs`), ciascuno con un `--negative` che lo fa fallire, e la revisione indipendente del passo 3 (nessun difetto bloccante). Nessun file di gioco toccato.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/SaveScenarios.cs` (+ `.uid` generato da Godot all'importazione) | nuovo: i sei scenari e i loro aiuti |
| `thepalestitch_project/dev/Scenarios.cs` | blocco `// M2.12` … `// end M2.12` con le sei righe |
| `docs/tech/TECHNICAL_GUIDE.md` | §29.7: paragrafo sugli scenari del salvataggio e sulla scelta per il file del giocatore |

## Revisione indipendente del passo 3 (`git diff 4226161 70abcd4`)

| Punto | Esito | Prova |
|---|---|---|
| ADR-022: dati solo valori | Conforme | `SaveGame` è un record di stringhe, interi, `DateTime`, `float`; `Checkpoints` tiene un `SectionStart?`; l'evento passa un valore. `ApplySave` carica la difficoltà con `GD.Load` (residente, come all'avvio di `GameState`) |
| D-10: nessun seme | Conforme | nessun campo seme in `SaveGame`; scenario `save_written_at_checkpoint`: il JSON scritto dal gioco non contiene «seed» |
| D-12: si scrive solo a un punto nuovo | Conforme | `Checkpoints.Hold` restituisce vero solo se il punto cambia; solo `Reach` solleva `Reached`, mai `Restore`; `SaveStore` scrive solo in `OnReached`. Scenari: 0 scritture al caricamento, 1 alla serratura, 0 in un secondo di gioco, 0 alla ripartenza dopo la cattura (stessi byte e stessa data), 0 alla ripresa dal menu. 5 test nuovi in `CheckpointsTests` |
| Scrittura atomica | Conforme | `File.WriteAllText(slot1.json.tmp)` poi `File.Move(..., overwrite: true)` nella stessa cartella (su NTFS è `MoveFileEx` con sostituzione); scenario: nessun `.tmp` rimasto |
| Lettura tollerante, senza `ERROR`/`WARNING` | Conforme | `TryLoad` inghiotte le eccezioni di I/O, `SaveRules.TryRead` non lancia, `IsKnown` controlla `ResourceLoader.Exists` prima di `Load` (nessun `PushError` del router); scenario con otto file non validi: nessuna eccezione e nessuna riga `ERROR`/`WARNING` nel log |
| Una sola riga in `LevelAttempt.cs` | Conforme | il diff cambia la sola riga di `End()` |
| Perimetro §4 | Conforme | nessun file in `levels/`, `project.godot`, `dev/golden/`, `shared/render|actors|senses|player`. Nota: `shared/core/GameState.cs` non è nell'elenco del §4, ma l'ordine prevede «`SaveStore` è usato da `GameState`»; il briefing del passo 3 lo dichiara (metodo `ApplySave`, `_ExitTree`). I `.translation` rigenerati accompagnano il CSV come in M2.4 |
| Determinismo e regole tecniche | Conforme | nessun `_PhysicsProcess`, nessuna casualità, nessuna allocazione per tick (si scrive solo all'evento); `SavedAt` usa l'ora reale ma non entra nel gioco |
| Isolamento degli scenari | Conforme | `ScenarioRunner` punta la cartella degli scenari e spegne la scrittura all'avvio e prima di ogni scenario; con la scrittura spenta lo store non scrive né cancella |
| Documentazione | Conforme | Guida §26.16 e §29.7 descrivono il codice com'è; il testo dell'ADR è proposto nel briefing del passo 3 |

Osservazioni non bloccanti (nessuna correzione fatta):
- Il valore iniziale di `SaveStore.WritingEnabled` è `true`: l'isolamento dipende dal fatto che ogni esecuzione senza finestra passi da `ScenarioRunner` (oggi è così: banco, partite di riferimento e `--update-golden` passano tutti dal runner).
- Un `.tmp` lasciato da un arresto a metà scrittura si toglie solo con `Delete()`; non dà fastidio (la lettura guarda solo `slot1.json`).

## Scenari e che cosa dimostrano

Ogni scenario che accende la scrittura controlla prima che `SaveStore.Folder` sia `user://saves-scenarios/` (altrimenti non tocca il disco), e in chiusura (`finally`) svuota lo slot, rispegne la scrittura, dimentica il punto e rimette profilo, difficoltà e progressione di prima. Dopo tutte le esecuzioni (anche le negative) la cartella degli scenari è vuota.

| Scenario | Criterio | Controlli | Esito | `--negative` |
|---|---|---|---|---|
| `save_written_at_checkpoint` | A4 | 13: nessuna scrittura al caricamento; serratura scassinata davvero (interagire e tenere il tasto, guardie ferme) → sezione `house`; una scrittura; file presente, nessun `.tmp`; nomina prologo/`house`/ordine 0; nessun seme; profilo e difficoltà in gioco; un secondo di gioco non scrive; cattura (`GameEvents.Alarm`) e ripartenza reale da `house` senza riscrittura (stesso testo, stessa data, stesso contatore) | 13/13 | serratura non toccata: 9 controlli rossi (exit 1) |
| `save_resume_from_menu` | A2 | 15: salvataggio `house` scritto con `SaveStore.Write` con valori diversi dai predefiniti (roofrat, friar, friar_wine, hollow, wick, difficoltà *hard*, progressione 0,25); menu: «Riprendi» acceso e con il focus, riga `SAVE_PLACE_HOUSE` visibile, tradotta in it/en, in italiano «Casa del mercante · ingresso»; premuto → prologo, sezione `house`, punto tenuto `house`, giocatore sul marcatore (0,000 m), profilo, difficoltà e progressione rimessi, nessuna scrittura | 15/15 | nessun salvataggio: 4 rossi (exit 1) |
| `save_resume_trap` | A3 | 15: come sopra con `trap` (ordine 1): riga `SAVE_PLACE_TRAP`, sezione `trap`, giocatore sul marcatore al primo piano, abbaino aperto. Senza guardie della trappola (M2.5 non è nella milestone) | 15/15 | salvataggio su `house`: 5 rossi (exit 1) |
| `save_ignored_when_invalid` | A5 | 18: controllo con un file valido («Riprendi» acceso), poi otto file: rotto, troncato, vuoto, altra versione, mestiere sconosciuto, tintura di un altro costume, scena inesistente, difficoltà fuori dalla sua cartella → `TryLoad` falso senza eccezioni, «Riprendi» spento e riga nascosta | 18/18 | file valido ogni volta: 16 rossi (exit 1) |
| `save_cleared_at_end` | A6 (S2) | 9: dalla sezione `trap`, con un salvataggio del cortile nello slot l'abbaino lo lascia intatto; con un salvataggio del prologo l'abbaino lo cancella (nessun `.tmp`); dopo il cartello si torna al menu con «Riprendi» spento | 9/9 | abbaino con la scrittura spenta: 2 rossi (exit 1) |
| `scenarios_never_touch_player_save` | A7 | 7: cartella degli scenari e non del giocatore; scrittura spenta all'inizio dello scenario; giocato il prologo fino a `house` (punto raggiunto) e una cattura: nessuna scrittura, nessun file nella cartella degli scenari, cartella del giocatore uguale alla fotografia presa prima del primo scenario del processo | 7/7 | scrittura accesa (nella cartella degli scenari): 2 rossi (exit 1) |

**Scelta per il file del giocatore.** Lo scenario non crea, non scrive e non cancella mai nulla in `user://saves/`: la cartella reale del giocatore sul PC si **legge soltanto**. La fotografia (nomi, dimensioni, date di modifica, SHA-256 di ogni file, oppure «absent») si prende nell'inizializzatore statico di `Scenarios`, che gira al primo uso di `Scenarios.All`, cioè prima di qualunque scenario del processo; alla fine dello scenario si rifà e si confronta. Così copre tutti gli scenari eseguiti prima nello stesso processo (nel `verify` completo, l'intera lista). Limite dichiarato: sul PC-1 oggi la cartella è assente, quindi il confronto prova «resta assente»; e il `--negative` prova che falliscono i controlli delle scritture, non quello sulla cartella del giocatore, che per scelta non si prova a far fallire scrivendoci.

## Numeri, codici e durate

| Comando | Esito | Durata |
|---|---|---|
| `verify.ps1 -Quick -Scenarios save_,scenarios_never_touch` (prima prova, worktree nuovo) | 0 · QUICK GREEN · 602 test, 93 controlli | 1 min 43 s |
| `verify.ps1 -Quick -Scenarios save_,scenarios_never_touch,checkpoint,menu` | 0 · QUICK GREEN · 602 test, 115 controlli, 8 percorsi del banco a 10 semi «10 games identical», nessuna riga `ERROR`/`WARNING` | 2 min 08 s |
| sei scenari con `--negative` (Godot diretto) | 1 per tutti e sei, controlli rossi come previsti, nessuna riga `ERROR`/`WARNING` nei log | pochi secondi ciascuno |

Nessun numero di gioco introdotto: le costanti dello scenario sono attese e tolleranze (30 s per la serratura, 8 s per la ripartenza, 8,5 s abbaino→menu come `dormer_ends_the_prologue`, 0,1 m sul marcatore come gli scenari dei punti di controllo).

## Criteri di accettazione

| # | Criterio | Prova | Esito |
|---|---|---|---|
| A2 | Aperta la serratura e chiuso il gioco, «Riprendi» riporta dentro la porta con lo stesso personaggio e la stessa difficoltà | `save_written_at_checkpoint` (il gioco scrive `house` alla serratura) + `save_resume_from_menu` (dal menu, lettura da disco, sezione, marcatore, profilo, difficoltà, progressione) | Verificato (scenario); la chiusura reale del gioco e la riapertura: **da playtest** |
| A3 | Raggiunta la trappola, «Riprendi» riparte dall'inizio di F | `save_resume_trap`: sezione `trap` e marcatore | Verificato per la sezione `trap` senza guardie della trappola; con M2.5 nella milestone va ripreso con le guardie (**da rifare dopo M2.5**) |
| A4 | Solo a un punto nuovo; nessuna scrittura per tick | `save_written_at_checkpoint` (0 al caricamento, 1 alla serratura, 0 in un secondo, 0 alla ripartenza), `save_resume_*` (0 alla ripresa), `CheckpointsTests` (+5) | Verificato |
| A5 | File assente, corrotto o vecchio: «Riprendi» spento, nessuna eccezione, nessuna riga `ERROR`/`WARNING` | `save_ignored_when_invalid` (otto casi), log senza righe; file assente: `scenarios_never_touch_player_save` e gli scenari del menu (`caught_then_quit_stays_in_menu`) partono senza slot | Verificato; rinominare/corrompere il file reale in `%APPDATA%`: **da playtest** |
| A6 | Finito il prologo il salvataggio sparisce | `save_cleared_at_end` (abbaino reale, poi menu con «Riprendi» spento; il salvataggio di un'altra scena resta) | Verificato |
| A7 | Scenari e banco non toccano il salvataggio del giocatore; partite identiche | `scenarios_never_touch_player_save`; partite di riferimento identiche nel controllo rapido; isolamento nel codice di `ScenarioRunner` | Verificato nel controllo rapido; la prova sull'intera lista arriva con il verify completo del Team Leader (lo scenario confronta con la fotografia presa prima del primo scenario) |
| A8 | Nessun pacchetto nuovo; dati solo valori | revisione (solo `System.Text.Json` del framework, nessun `PackageReference` nuovo) e `ArchitectureTests` verdi | Verificato |

## Righe proposte per il Changelog

### Aggiunto
- Scenari del salvataggio su disco, ciascuno con `--negative`: `save_written_at_checkpoint`, `save_resume_from_menu`, `save_resume_trap`, `save_ignored_when_invalid`, `save_cleared_at_end`, `scenarios_never_touch_player_save` (CR-006, D-12, D-46).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- `save_resume_trap` verifica solo sezione, marcatore e abbaino: quando M2.5 entra nella milestone serve un controllo sulle guardie della trappola (l'ordine lo prevede «con M2.5»).
- Il filtro `checkpoint` del controllo rapido non prende `section_start_is_deterministic`: non l'ho rilanciato a parte (il passo 3 non tocca le sezioni); lo copre il verify completo.
- I dettagli numerici del rapporto degli scenari escono con la virgola sul PC in italiano (solo testo informativo, nessun confronto dipende da loro).
- Non ho registrato un turno in `turni/m2.12.md`: i controlli sono durati meno di 5 minuti e il registro sta sul task, che è del Team Leader.
