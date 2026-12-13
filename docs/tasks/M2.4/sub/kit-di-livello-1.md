# Briefing M2.4 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-1` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `19764d2` |
| Passo dell'ordine | 1 · Contratto: `LevelAttempt`, sezioni, `InteriorZone`, varchi (M-02) |
| Build e test | 0 avvisi · 406 test verdi (nel worktree) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita` (vedi briefing `qualita-2`) |

Eseguito dal Team Leader B in persona nel ruolo di `kit-di-livello` (nella sessione cloud lo strumento Agent non è disponibile), in un worktree proprio (`/home/claude/wt/m2.4-kit-1`), separato da quello di verifica.

## Che cosa ho fatto

Il ciclo del tentativo esce da `PrologueLevel` e `GroupYard` ed entra nel componente `LevelAttempt` (nodo `Attempt`, primo figlio della radice); nascono `LevelSection`, `InteriorZone` (con `InteriorPlace`) e `InteriorOpening` (con l'interfaccia `IDoor`), e la scena di prova `InteriorSmoke`. Il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/level_kit/LevelAttempt.cs` (nuovo) | Seme e iscrizione all'allarme in `_EnterTree`; `NoiseBus.Reset`, cottura e sezione richiesta al segnale `ready` della radice (one-shot); `Caught` una volta, `Restart` dopo `RestartSeconds` con `Timer` figlio; `Section`, `Over`, `SectionStarted`, `EnterSection`, `End`, `FindSection`, `RequestedSection` statica (stringa) |
| `shared/level_kit/LevelSection.cs` (nuovo) | `Marker3D` con `Id` |
| `shared/level_kit/InteriorZone.cs` (nuovo) | `Area3D`, gruppo `interior_zone`, `Building`/`Floor`/`Room`, `Place`, eventi `Entered`/`Exited`; layer interagibili, maschera giocatore, non monitorabile (come `TutorialTrigger`) |
| `shared/level_kit/InteriorOpening.cs` (nuovo) | `Marker3D` di soli dati; `IsOpen` = nessuna porta o porta `IDoor` aperta; `ToOutside`. L'interfaccia `IDoor` sta nello stesso file: `DoorLeaf` (passo 4) la implementerà |
| `levels/prologue/PrologueLevel.cs` | Via `RunSeed.Begin`, `NoiseBus.Reset`, cottura, iscrizione a `AlarmRaised`, `Restart`; `NavRegionPath` → `AttemptPath`; `OnAlarm` → `OnCaught` (su `Attempt.Caught`); `Attempt.End()` alla serratura aperta |
| `levels/prologue/thepalestitch_prologue.tscn` | Nodo `Attempt` (primo figlio), nodo `Sections` vuoto prima di `Visual`, `AttemptPath` sulla radice |
| `dev/GroupYard.cs`, `dev/scenes/GroupYard.tscn` | Stesso contratto; `Over` delegato a `Attempt.Over` (lo legge `GroupBench`) |
| `dev/scenes/InteriorSmoke.tscn` (nuovo) | Due `InteriorZone` sovrapposte in pianta su due piani (`hall` piano 0, `chamber` piano 1, edificio `smoke_house`), solaio a 3 m, varco `Stairwell`, giocatore |
| Guida §23.1, §23.2, §23.4, §26.10 · Architettura §6.6, §13.8, ADR-023 | Documentazione del contratto |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `LevelAttempt` | `RestartSeconds` | 4,0 s | ordine §4.1 (il valore di oggi) |

## Test e scenari

Nessun test nuovo in questo passo: gli scenari del contratto sono del passo 2 (`qualita`). **Attenzione:** `caught_then_quit_stays_in_menu` chiamava per riflessione `PrologueLevel.OnAlarm`, che non esiste più: fallisce fino al passo 2, che lo riscrive con `GameEvents.Alarm` (ordine §4.2).

## Righe proposte per il Changelog

### Aggiunto
- Componente `LevelAttempt` del kit di livello: un tentativo con seme, navigazione cotta al caricamento, cattura e ripartenza, sezioni dichiarate (`LevelSection`, `RequestedSection`) per i punti di controllo (M2.4, CR-014, CR-056, C-1, G-3, ADR-023).
- Componenti `InteriorZone` (edificio, piano, stanza) e `InteriorOpening` (varchi tra stanze) e la scena di prova `InteriorSmoke` (M2.4, CR-014).

### Modificato
- `PrologueLevel` e il cortile `GroupYard` usano `LevelAttempt`: nessun seme, reset, cottura o ripartenza nei loro script; partite di riferimento invariate (M2.4, C-1).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- `IDoor` è un'interfaccia piccola nel file di `InteriorOpening` (l'ordine non la nomina): serve perché `IsOpen` sappia leggere una porta senza conoscere `DoorLeaf`, che nasce nel passo 4. Alternativa: `IsOpen` come campo esportato.
- Il segnale `ready` della radice si collega in `_EnterTree` con `ConnectFlags.OneShot`: presuppone che `Attempt` sia figlio diretto della radice (lo dice l'ordine).
- I file `.cs.uid` dei quattro script nuovi sono generati dall'importazione di Godot e committati a parte.
