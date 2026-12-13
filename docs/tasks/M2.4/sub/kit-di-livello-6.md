# Briefing M2.4 · passo 6 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-6` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `de13739` (passi 1–5) |
| Passo dell'ordine | 6 · Cablaggio: porta, serratura, registro, momento E, abbaino; testi |
| Build e test | 0 avvisi · 461 test verdi (nel worktree) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita` e scenari del passo 7 |

Eseguito dal Team Leader B nel ruolo di `kit-di-livello` (Agent non disponibile), nel worktree `/home/claude/wt/m2.4-kit-6`.

## Che cosa ho fatto

La serratura non chiude più il prologo: apre la casa. Buco della serratura, registro con il soprannome, momento E con tempo fermo, abbaino che chiude il prologo, avvio dalle sezioni `house` e `trap`.

| File | Modifica |
|---|---|
| `levels/prologue/PrologueLevel.cs` | Percorsi nuovi (`EntrancePath`, `StudyDoorPath`, `KeyholePath`, `LedgerPath`, `DormerPath`, `CandlePath`, `MerchantPath`, `HeadPath`, `FlamePath`), `PageSeconds`, `HeadTurnSeconds`; serratura → casa (`EnterHouse`, sezione `house`); buco della serratura; momento E (`Tween` nel passo fisico, `Freeze` con `ProcessMode`); abbaino → fine; `OnSectionStarted` (giocatore sul marcatore e stato della sezione, solo all'avvio); proprietà pubbliche `MomentPlaying`, `CandleOut`, metodo `LedgerPage()` per gli scenari |
| `levels/prologue/thepalestitch_prologue.tscn` | Percorsi e durate sulla radice; `PromptKey` di buco, registro, abbaino |
| `localization/strings.csv` | `PROLOGUE_END_TITLE` e `PROLOGUE_END_BODY` riscritte per la fine all'abbaino; subito dopo, il blocco nuovo: `PROLOGUE_OBJ_STUDY`, `PROLOGUE_OBJ_LEDGER`, `PROLOGUE_OBJ_DORMER`, `PROMPT_KEYHOLE`, `PROMPT_LEDGER`, `PROMPT_DORMER`, `HINT_KEYHOLE`, `LEDGER_PAGE` (con `{nickname}`), `SURFACE_CREAKINGWOOD`, `SURFACE_WALLWOOD` |
| `tests/…/LocalizationTests.cs` | **Una riga, fuori dal mio perimetro (deviazione dichiarata):** `{nickname}` ammesso tra i segnaposto, che il test voleva tutti nomi di azioni; senza, la pagina del registro chiesta dall'ordine rende rosso il test |
| Guida §23.4 | Le uscite e i momenti della casa |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `Prologue` (radice) | `PageSeconds` | 6 s | S3 |
| `Prologue` (radice) | `HeadTurnSeconds` | 1,5 s | S3 |

## Test e scenari

Da chi produce: 7 percorsi × 10 semi identici seme per seme (la serratura aperta chiude ancora la partita del banco: `DoorOpened`); verdi `prologue_is_wired_with_the_kit`, `lock_hint_survives_bell`, `hint_keys_are_bound_keys`, `level_attempt_cycle`, `noises_are_emitted_in_physics`. Gli scenari della casa sono del passo 7.

## Righe proposte per il Changelog

### Aggiunto
- Nella casa del mercante: buco della serratura dello studio, registro con il soprannome scelto (inglese e italiano), la testa del mercante che si gira e la candela che si spegne con le guardie e la campana ferme, l'abbaino della camera che chiude il prologo; avvio dalle sezioni `house` e `trap` (M2.4, CR-014, Design n. 4 §3 D–E).

### Modificato
- La serratura del mercante non chiude più il prologo: apre la porta e la casa (M2.4).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Come si entra nello studio: scelta mia, da confermare.** L'ordine dice solo che dal buco della serratura si guarda (§4.4, §4.6) e che nello studio c'è il registro. Ho scelto la soluzione più piccola: finito lo sguardo (V o S), la porta dello studio si apre e il buco si spegne («guardare prima di entrare», Design n. 4 §2). Alternative: la porta si apre con un'interazione sua (due prompt sulla stessa porta), oppure è già aperta e il buco serve solo a guardare.
- **L'abbaino** è attivo solo dopo il momento E: prima non c'è via d'uscita (nessuna scorciatoia oltre lo studio).
- **I suggerimenti della strada** si sospendono quando si entra in casa: l'area di `HintDoor` arriva fino a z −11 e si sovrapporrebbe al fondaco.
- Il momento E gira la **testa visiva** (`Visual/…/MerchantHead`), che il livello raggiunge con un `NodePath` nella scena visiva, come `DoorLeaf.VisualPath`. M2.2 porterà la sequenza su `ScriptedBeat`.
