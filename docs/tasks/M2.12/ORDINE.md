# Ordine di lavoro M2.12 · Punti di controllo salvati su disco e «Riprendi»

| | |
|---|---|
| Stato | **Approvato il 16 dicembre 2026** dal committente (salvataggio su disco anticipato da M6, decisione D-46); le scelte S1–S3 del §9 valgono come proposte dal PM salvo diversa indicazione del committente prima del passo 3 |
| Milestone | M2 · Il prologo completo |
| Corsia · Team Leader | Piattaforma · **Team Leader D**, Claude Code **sul PC del committente** (Windows, postazione `PC-1` o `PC-2`, D-45) |
| Branch | `task/m2.12-salvataggio-su-disco`, creato dal PM da `milestone/m2-prologo-completo` |
| Tipo | **Partite identiche** seme per seme: il banco e le partite di riferimento non leggono né scrivono salvataggi |
| Modalità | Sequenziale (il passo 1 prima di tutto) |
| Stima | 1½ giornate |
| Voci | CR-006 seconda parte (anticipata da M6), D-12, D-41, D-46 |

## 1. Perché

Il committente: «se sono riuscito a scassinare la serratura non devo ricominciare per forza daccapo», anche dopo aver chiuso il gioco. Oggi (M2.6, D-41) il punto di controllo raggiunto vale solo finché il gioco è aperto; uscendo al menu o chiudendo si riparte dal vicolo. Questo task scrive l'ultimo punto di controllo su disco e accende «Riprendi» nel menu. Resta D-12: **nessun salvataggio libero**, si salva solo raggiungendo un punto di controllo.

**Decisione D-46 (committente, 16 dicembre 2026):** il salvataggio su disco dei punti di controllo e «Riprendi» passano da M6 a M2, a cominciare dal prologo. Il PM la registra nel Piano §4 con il merge.

## 2. Che cosa c'è già (da leggere prima)

- `shared/core/Checkpoints.cs`: memoria pura (`SectionStart(ScenePath, SectionId, Order)`, `Reach`, `For`, `SceneChanging`, `Clear`), ADR-024.
- `shared/level_kit/LevelAttempt.cs`: all'avvio la sezione è `RequestedSection` oppure `Checkpoints.For(scena)`; `EnterSection` chiama `Checkpoints.Reach`. Nel prologo le sezioni `house` (serratura aperta) e `trap` (fine del momento E) sono i due punti di D-12.
- `shared/core/GameState.cs` (autoload): profilo del personaggio (`CharacterProfile`: mestiere, costume, tintura, volto, soprannome), difficoltà (`DifficultyDef`), progressione, lingua (`user://settings.cfg`).
- `frontend/menu/MainMenu.cs`: il pulsante «Riprendi» (`MENU_CONTINUE`) esiste ed è spento.
- `shared/core/SceneRouter.cs`: unica porta dei cambi di scena (ADR-022).

## 3. Passi

**Passo 1 · Prova della postazione** (`qualita`, branch `sub/m2.12/qualita-1`; nessun file del gioco).
- Primo lavoro sul PC dopo il passaggio a `net10.0` (M2.6): `tools\verify.ps1 -Quick`, `-Quick -Scenarios a,b`, `-Runs 30` e `-Scenarios` senza `-Quick` (deve uscire con codice 2); poi `verify.ps1` completo sulla punta della milestone. È il criterio A1/A2 di M2.6 rimasto da provare su Windows.
- Se sul PC ci sono partite Windows da registrare per percorsi nuovi già nella milestone (`interior_playability_reference` di M2.4), le registra **solo** se `STATO.md` lo chiede con un ordine di sincronizzazione; altrimenti lo annota.
- Registro dei turni `docs/tasks/turni/m2.12.md` con la postazione (`PC-1`/`PC-2`).
- Se il verify su Windows è rosso, ci si ferma: il problema è di M2.6 o della milestone, non di questo task.

**Passo 2 · Archivio dei salvataggi, puro** (`kit-di-livello` con i file di `Core` assegnati per nome, branch `sub/m2.12/kit-di-livello-2`).
- `shared/core/save/SaveGame.cs`: record del salvataggio, solo valori (ADR-022): `Version` (intero, 1), `GameVersion` (stringa), `SavedAt` (UTC), `ScenePath`, `SectionId`, `Order`, i cinque id e il soprannome del profilo, il percorso della `DifficultyDef`, `Progression`. **Nessun seme**: ogni tentativo prende un seme nuovo (D-10).
- `shared/core/save/SaveRules.cs`: serializzazione JSON con `System.Text.Json` (già usato in `dev/GoldenRuns.cs`, nessun pacchetto nuovo), lettura tollerante: file assente, illeggibile, di versione diversa o con id di profilo sconosciuti → «nessun salvataggio», mai un'eccezione che arriva al gioco.
- `Checkpoints.Restore(SectionStart)`: rimette in memoria un punto letto da disco (stessa regola di `Reach` sullo stesso ordine).
- Test unitari: andata e ritorno, versione diversa, file troncato, id sconosciuti, nessun seme nel file.

**Passo 3 · Scrittura su disco e «Riprendi»** (`kit-di-livello`, `sub/m2.12/kit-di-livello-3`, dal passo 2).
- `shared/core/save/SaveStore.cs` (Godot): un solo slot, `user://saves/slot1.json`; scrittura **atomica** (file temporaneo poi rinomina) quando `Checkpoints` registra un punto **nuovo** (un evento C# `Checkpoints.Reached`, o un controllo dopo `Reach` in `LevelAttempt.EnterSection`: una riga, eccezione dichiarata su `LevelAttempt.cs`). Nessuna scrittura per tick, nessuna scrittura alla ripartenza dallo stesso punto.
- Fine del prologo (abbaino, `LevelExit`): il salvataggio del prologo si **cancella** (S2).
- `MainMenu`: «Riprendi» acceso solo con un salvataggio valido; premuto, rimette profilo, difficoltà e progressione in `GameState`, chiama `Checkpoints.Restore` e va alla scena con il `SceneRouter`; `LevelAttempt` riparte dalla sezione come dopo una cattura. «Nuovo incarico» non cancella subito il file: lo sostituisce il primo punto raggiunto (S1).
- **Scenari e banco non toccano mai il salvataggio del giocatore:** `ScenarioRunner` imposta all'avvio una cartella separata (`user://saves-scenarios/`, svuotata a ogni avvio) o spegne la scrittura; il `verify` lo controlla.
- Testi nuovi solo in `localization/strings.csv` (inglese e italiano), in un blocco proprio dopo le chiavi del menu, se servono (per esempio la riga sotto «Riprendi» con il nome della sezione: S3).

**Passo 4 · Scenari e verify** (`qualita`, `sub/m2.12/qualita-4`).
- Scenari (blocco `// M2.12` in `dev/Scenarios.cs`), ciascuno con `--negative`:
  - `save_written_at_checkpoint`: aperta la serratura, il file esiste e nomina `house`; una ripartenza non lo riscrive;
  - `save_resume_from_menu`: dal menu, «Riprendi» porta dentro la porta del mercante, sezione `house`, con il profilo salvato;
  - `save_resume_trap`: con un salvataggio su `trap`, si riparte all'inizio della trappola (con M2.5 nella milestone; prima, sezione `trap` senza guardie);
  - `save_ignored_when_invalid`: file corrotto o di versione diversa → «Riprendi» spento, nessun errore nel log;
  - `save_cleared_at_end`: all'abbaino il file sparisce;
  - `scenarios_never_touch_player_save`: il file del giocatore resta identico byte per byte dopo una serie di scenari.
- Verify completo su Windows sul task integrato.

## 4. Perimetro

Si modificano: `shared/core/save/` (nuova), `shared/core/Checkpoints.cs` (`Restore`, evento), `shared/level_kit/LevelAttempt.cs` (al massimo una riga, solo se serve l'aggancio), `frontend/menu/MainMenu.cs` e `MainMenu.tscn` (solo il pulsante e la sua riga), `dev/ScenarioRunner*` (cartella dei salvataggi degli scenari), `dev/Scenarios.cs` (blocco proprio), scenari e test, `localization/strings.csv` (blocco proprio), Guida §26 (ricetta «salvataggio») e §29, Architettura (ADR nuovo «Salvataggio dei punti di controllo su disco», numero dal PM al merge).

Non si toccano: `levels/` (in uso da M2.5 e M2.11), `shared/render/`, `shared/actors/`, `shared/senses/`, `shared/player/`, `dev/golden/`, `project.godot` (nessun autoload nuovo: `SaveStore` è usato da `GameState`/`MainMenu`; se servisse, fermarsi).

## 5. Partite e coordinamento

Partite identiche su Windows a ogni passo: nessun percorso del banco legge o scrive salvataggi. In parallelo lavorano nel cloud A (M2.5, `levels/prologue/`, kit) e C (M2.11, `shared/render/`, scena visiva): file disgiunti; `dev/Scenarios.cs` e `strings.csv` solo nel proprio blocco, il PM risolve i conflitti al merge. **Postazione:** il PC è usato in modo alternato (D-45): prima di chiudere una sessione sul PC, push di tutto il lavoro in corso sul suo `sub/…` e riga di fine nel registro dei turni. I turni del cloud (`turni/m2.5.md`, `turni/m2.11.md`) non riguardano il PC: macchine diverse.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify.ps1 -Quick` e completo verdi su Windows (anche per M2.6) | passo 1 |
| A2 | Aperta la serratura e chiuso il gioco, «Riprendi» riporta dentro la porta del mercante con lo stesso personaggio e la stessa difficoltà | scenario + playtest |
| A3 | Raggiunta la trappola, «Riprendi» riparte dall'inizio di F | scenario (con M2.5) |
| A4 | Nessun salvataggio libero: si scrive solo raggiungendo un punto nuovo; nessuna scrittura per tick | test e scenario |
| A5 | File assente, corrotto o vecchio: «Riprendi» spento, nessuna eccezione, nessuna riga `ERROR`/`WARNING` | scenario |
| A6 | Finito il prologo il salvataggio sparisce | scenario |
| A7 | Scenari e banco non toccano il salvataggio del giocatore; partite identiche | scenario e verify |
| A8 | Nessun pacchetto nuovo; dati del salvataggio solo valori (ADR-022) | revisione e `ArchitectureTests` |

## 7. Quando fermarsi

Verify su Windows rosso al passo 1; partite cambiate; serve un autoload o un file fuori perimetro (in particolare `levels/`); serve salvare più di quanto elencato al passo 2 (è una scelta); il ripristino del profilo richiede di cambiare `CharacterProfile` o la creazione del personaggio.

## 8. Consegna e checklist di playtest

Rapporto `docs/tasks/M2.12/RAPPORTO.md` su `sub/m2.12/team-leader`, con i tempi divisi tra produzione e qualità (D-37). Checklist: nuovo incarico, apri la serratura, esci al menu: «Riprendi» acceso; chiudi il gioco e riaprilo: «Riprendi» porta dentro la porta; fatti prendere: ripartenza dallo stesso punto; arriva all'abbaino: al menu «Riprendi» è spento; rinomina o corrompi il file in `%APPDATA%\Godot\app_userdata\<progetto>\saves\`: il gioco parte senza errori.

## 9. Scelte (proposte del PM, valide salvo diversa indicazione prima del passo 3)

| # | Scelta | Proposta del PM |
|---|---|---|
| S1 | «Nuovo incarico» con un salvataggio esistente | Nessuna conferma: il file vecchio resta finché il nuovo incarico non raggiunge il primo punto |
| S2 | Fine del prologo | Il salvataggio del prologo si cancella; il salvataggio tra capitoli arriva con il capitolo 1 (M4) |
| S3 | Sotto «Riprendi» | Una riga con il luogo («Casa del mercante · ingresso», «Casa del mercante · la trappola»), chiavi in `strings.csv` |

## Revisioni

| Data | Revisione | Approvata |
|---|---|---|
