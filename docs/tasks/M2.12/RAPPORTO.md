# Rapporto M2.12 · Punti di controllo salvati su disco e «Riprendi»

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 16 dicembre 2026 (S1–S3 come proposte dal PM) |
| Branch del rapporto | `sub/m2.12/team-leader` |
| Base | `task/m2.12-salvataggio-su-disco` a `e493bba` (punta della milestone) |
| Inizio · fine | 2026-12-16 13:11 · 2026-12-16 17:25 (PC-1) |
| Esito del verify | **VERIFY: GREEN** su Windows, task integrato `bd85c0b` (stesso codice della punta del rapporto) — 602 test unitari, 575 controlli negli scenari, 14 min 20 s; partite di riferimento identiche seme per seme |

## 1. In breve

Il punto di controllo raggiunto (serratura aperta → `house`; trappola → `trap`) si scrive su disco in un solo slot, `user://saves/slot1.json`, e «Riprendi» nel menu riporta alla sezione salvata con lo stesso personaggio, difficoltà e progressione; sotto il pulsante una riga dice il luogo. Alla fine del prologo il salvataggio sparisce. Partite identiche: banco e scenari usano una cartella propria con la scrittura spenta. Al passo 1 il verify su Windows era rosso per uno scenario di M2.6 dipendente dalla lingua del sistema: il committente ha approvato la correzione nel task (passo 1b). Nessuna decisione aperta; tre osservazioni per il PM al §7.

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` | Merge nel task |
|---|---|---|---|---|---|
| 1 | `sub/m2.12/qualita-1` | `09faaa5` | [sub/qualita-1.md](sub/qualita-1.md) | RED (scenario dipendente dalla lingua, vedi 1b) | `d2e4ffc` |
| 2 | `sub/m2.12/team-leader` (rapporto «Bloccato» del passo 1, sostituito da questo) | `4cafaf8` | — | — | `a2142fe` |
| 3 | `sub/m2.12/qualita-1b` | `340d66b` | [sub/qualita-1b.md](sub/qualita-1b.md) | scenario verde da solo e `--negative` rosso come previsto | `fb5793c` |
| 4 | `sub/m2.12/kit-di-livello-2` | `4c8753b` | [sub/kit-di-livello-2.md](sub/kit-di-livello-2.md) | GREEN (qualita-2) | `a404305` |
| 5 | `sub/m2.12/qualita-2` | `272b97e` | [sub/qualita-2.md](sub/qualita-2.md) | controllo rapido del passo 2 | `4226161` |
| 6 | `sub/m2.12/kit-di-livello-3` | `70abcd4` | [sub/kit-di-livello-3.md](sub/kit-di-livello-3.md) | GREEN, revisione indipendente in qualita-4 | `6c81c4f` |
| 7 | `sub/m2.12/qualita-4` | `f89a6a9` | [sub/qualita-4.md](sub/qualita-4.md) | GREEN (controllo rapido, 115 controlli) | `bd85c0b` |

Poi due commit diretti sul task (registro dei turni) e il merge di questo rapporto. Nessun ordine di sincronizzazione per M2.12 in `STATO.md` durante il lavoro.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify.ps1 -Quick` e completo verdi su Windows (anche per M2.6) | **Verificato** | passo 1: `-Quick`, `-Quick -Scenarios`, `-Quick -Runs 30` a codice 0, `-Scenarios` senza `-Quick` a codice 2; completo verde sul task integrato dopo 1b |
| A2 | Aperta la serratura e chiuso il gioco, «Riprendi» riporta dentro la porta con stesso personaggio e difficoltà | **Verificato** con gli scenari; chiusura reale del gioco **da playtest** | `save_written_at_checkpoint` (13/13), `save_resume_from_menu` (15/15, profilo e difficoltà non predefiniti, marcatore a 0,000 m) |
| A3 | Raggiunta la trappola, «Riprendi» riparte dall'inizio di F | **Verificato in parte**: sezione `trap` e marcatore, senza le guardie di M2.5 (non ancora nella milestone) | `save_resume_trap` (15/15); da rifare dopo il merge di M2.5 |
| A4 | Nessun salvataggio libero, nessuna scrittura per tick | **Verificato** | scritture 0 al caricamento, 1 alla serratura, 0 in gioco, 0 alla ripartenza, 0 alla ripresa; 5 test di `Checkpoints.Reached` |
| A5 | File assente, corrotto o vecchio: «Riprendi» spento, nessuna eccezione né riga `ERROR`/`WARNING` | **Verificato**; file reale in `%APPDATA%` **da playtest** | `save_ignored_when_invalid` (18/18, otto file non validi) |
| A6 | Finito il prologo il salvataggio sparisce | **Verificato** | `save_cleared_at_end` (9/9: l'abbaino cancella il salvataggio del prologo, non quello di un'altra scena) |
| A7 | Scenari e banco non toccano il salvataggio del giocatore; partite identiche | **Verificato** | `scenarios_never_touch_player_save` (7/7), isolamento in `ScenarioRunner`, verify completo con partite identiche |
| A8 | Nessun pacchetto nuovo; dati del salvataggio solo valori | **Verificato** | revisione di qualita-4; solo `System.Text.Json` del framework; `ArchitectureTests` verdi |

## 4. Numeri

| Misura | Valore |
|---|---|
| Banco, `-Quick -Runs 30` sulla punta della milestone (passo 1, `980170e`) | vicolo `playability_reference` 29/30 (96,7 %), cortile `group_reference` 29/30 (96,7 %); negligenti 0/30 in tutti e cinque i percorsi; grado predefinito del banco |
| Partite di riferimento | identiche seme per seme a `dev/golden/windows/` a ogni passo e nel verify completo; nessuna rigenerata |
| Test unitari | 576 → 602 (+21 `SaveRulesTests`, +5 `CheckpointsTests`) |
| Controlli negli scenari (verify completo) | 498 → 575 (sei scenari nuovi `save_*`) |
| Verify completo su Windows (PC-1) | 12 min 40 s (passo 1) · 14 min 20 s (task integrato, worktree con prima importazione) |

Il banco non è stato rimisurato a 50 semi: il task è a partite identiche e non cambia il gameplay (registro di `STATO.md` §5 invariato). Nessun numero di gioco introdotto.

Partite Windows mancanti (annotate, non registrate: `STATO.md` non lo chiede): `dev/golden/windows/interior_reference.json` (`interior_playability_reference`, M2.4). Su Windows quel percorso è controllato solo sul tasso di successo contro Linux (100 % contro 100 %).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | — | Prova di `verify.ps1` su Windows dopo `net10.0` |
| 1b | `dev/CheckpointScenarios.cs` | Tracce di `section_start_is_deterministic` in cultura invariante (fuori dal §4, approvato dal committente) |
| 2 | `shared/core/save/SaveGame.cs`, `SaveRules.cs`, `Checkpoints.cs` | Record di soli valori senza seme, JSON tollerante, `Checkpoints.Restore` |
| 3 | `shared/core/save/SaveStore.cs`, `Checkpoints.cs`, `GameState.cs`, `LevelAttempt.cs` (una riga in `End()`), `MainMenu.cs/.tscn`, `strings.csv` (+ `.translation`), `ScenarioRunner.cs`, Guida §26.16 e §29.7 | Evento `Checkpoints.Reached` solo per un punto nuovo; scrittura atomica; «Riprendi» con la riga del luogo (`SAVE_PLACE_HOUSE`, `SAVE_PLACE_TRAP`); cancellazione a fine livello; scenari isolati |
| 4 | `dev/SaveScenarios.cs`, `dev/Scenarios.cs` (blocco `// M2.12`), Guida §29.7 | Sei scenari con `--negative` |

## 6. Deviazioni dall'ordine

- **Passo 1b** (non previsto): correzione di `dev/CheckpointScenarios.cs`, fuori dal perimetro §4, approvata dal committente il 16 dicembre 2026 dopo il rapporto «Bloccato» (`a2142fe`).
- **`shared/core/GameState.cs`** non è nell'elenco del §4, ma l'ordine dice che `SaveStore` è usato da `GameState`: aggiunti `SaveStore.Attach()` in `_EnterTree`, `_ExitTree` con `Detach`, e `ApplySave(SaveGame)` per «Riprendi». Nessun autoload nuovo.
- **ADR**: il testo proposto è nel briefing di kit-di-livello-3 (§ «Testo proposto per l'ADR»); `ARCHITECTURE.md` non è stato toccato, il numero lo dà il PM.
- Il Team Leader lavora nel worktree `.claude/worktrees/tl-d-m2.12`: la cartella principale del repository è stata riportata su `milestone/…` da un altro processo durante la sessione.

## 7. Domande e osservazioni per il PM

Nessuna decisione aperta. Osservazioni:

1. **B-2 · Stato che resta tra scenari** (milestone, non di M2.12): eseguito subito dopo `playability_reference` nello stesso processo, `section_start_is_deterministic` vede il primo caricamento a Middle spostato di circa un tick (`GuardWestEast (-9.952, -2.489)` contro `(-9.950, -2.500)`) e fallisce; da solo, dopo `group_playability` e nel verify completo è verde. Riproduzione: `--scenario=playability_reference,section_start_is_deterministic --runs=10`. Proposta: voce FIX nel Backlog (stato statico o di scena non azzerato tra tentativi, G8).
2. **Scenari dipendenti dalla lingua**: proposta di una regola automatica, `CultureInfo.DefaultThreadCurrentCulture = InvariantCulture` all'avvio di `ScenarioRunner` (oggi i numeri dei rapporti escono con la virgola su un PC italiano), o una prova del verify con cultura italiana su Linux.
3. **Localizzazione**: `LocalizationTests` non conosce il prefisso `SAVE_` (la costante `"SAVE_PLACE_"` del menu sembrerebbe una chiave mancante); nessun test obbliga ogni sezione ad avere la sua chiave di luogo, per non bloccare M2.5 se aggiunge sezioni: senza chiave la riga resta nascosta. I file `strings.*.translation` sono committati: al merge con M2.5/M2.11 vanno rigenerati se anche loro cambiano `strings.csv`.
4. **Note minori della revisione**: `SaveStore.WritingEnabled` vale `true` di default (l'isolamento regge perché ogni esecuzione senza finestra passa da `ScenarioRunner`); un `.tmp` rimasto da un arresto a metà scrittura si toglie solo con `Delete()` (innocuo: la lettura guarda solo `slot1.json`).
5. **Prima importazione in un worktree nuovo**: `import.log` riporta righe `ERROR` sui font `IMFellEnglish*.ttf` non ancora importati; il verify resta verde (gli scenari sono puliti), ma un controllo rapido alla prima esecuzione in un worktree nuovo può uscire rosso per questo e va rilanciato. Proposta: far ripetere l'importazione a `verify.ps1` quando manca `.godot/imported`.
6. **Push dal PC**: Git Credential Manager ha più account GitHub e, senza indicazione, apre una finestra di scelta invisibile alla sessione; i push si fanno con `git -c credential.username=ValerioPace push …`.

## 8. Proposte per i documenti del Project Manager

- **Changelog** `[Unreleased]`: le righe sono nei briefing (kit-di-livello-2, kit-di-livello-3, qualita-1b, qualita-4).
- **Backlog**: CR-006 seconda parte *In verifica* (A3 completo dopo M2.5); voce FIX nuova per B-2 (§7.1); voce nuova per la cultura invariante negli scenari (§7.2).
- **Piano §4**: registrare **D-46** (salvataggio dei punti di controllo su disco e «Riprendi» anticipati da M6 a M2).
- **Architettura**: ADR «Salvataggio dei punti di controllo su disco» dal testo nel briefing di kit-di-livello-3; aggiornare la nota di ADR-024 (`Checkpoints` non più «solo in memoria»).
- **STATO.md §4**: verify completo su Windows misurato a 12–14 min (non 6–7 come in M1.6).

## 9. Checklist di playtest proposta

1. Nuovo incarico con un personaggio non predefinito, apri la serratura, esci al menu: «Riprendi» acceso, con sotto «Casa del mercante · ingresso».
2. Chiudi il gioco e riaprilo: «Riprendi» ha il focus e porta dentro la porta del mercante, con lo stesso personaggio e la stessa difficoltà.
3. Fatti prendere dopo la serratura: ripartenza dallo stesso punto.
4. Arriva all'abbaino: tornato al menu, «Riprendi» è spento.
5. Con un salvataggio presente, rinomina o corrompi `slot1.json` in `%APPDATA%\Godot\app_userdata\<progetto>\saves\`: il gioco parte senza errori e «Riprendi» è spento.
6. Con un salvataggio presente, «Nuovo incarico» e poi esci al menu senza aprire la serratura: «Riprendi» riporta ancora al salvataggio vecchio (S1).

## 10. Tempi e costi

| Agente | Passi | Tipo | Modello | Durata | Token |
|---|---|---|---|---|---|
| Team Leader | coordinamento, revisioni, verify completo | — | Opus | | dal comando `/cost` a fine sessione |
| `kit-di-livello` | 2 | produzione | Sonnet | 1 min 25 s | 45 395 |
| `kit-di-livello` | 3 | produzione | Opus | 8 min 20 s | 122 864 |
| `qualita` | 1 | qualità | Sonnet | 26 min 41 s | 54 139 |
| `qualita` | 1b | qualità | Sonnet | 25 min 51 s | 53 914 |
| `qualita` | 2 (controllo rapido) | qualità | Sonnet | 9 min 35 s | 43 428 |
| `qualita` | 4 (scenari e revisione del passo 3) | qualità | Opus | 9 min 45 s | 140 054 |
| — | verify completo del task integrato (lanciato dal TL) | qualità | — | 14 min 20 s | — |
| **Totale produzione** | | | | 9 min 45 s | 168 259 |
| **Totale qualità** | | | | 86 min 12 s | 291 535 |
| **Quota qualità** | | | | **90 %** del tempo · **63 %** dei token | obiettivo < 35 % |

Perché la quota supera il 35 %: il passo 1 è per ordine una prova di piattaforma di sola qualità (verify completo e banco a 30 semi, 27 min); il passo 1b, non previsto, ha richiesto un rilancio del controllo rapido e l'indagine del secondo difetto (26 min per una riga); ogni worktree nuovo paga la prima importazione di Godot. Il passo 4 è per metà produzione (sei scenari nuovi). Al netto dei passi 1 e 1b la quota è circa 70 % del tempo, ancora alta perché il codice di produzione è stato scritto in meno di 10 minuti.
