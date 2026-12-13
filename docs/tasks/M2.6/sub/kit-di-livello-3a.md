# Briefing M2.6 · passo 3a · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.6/kit-di-livello-3a` · commit di codice `0e6c9fa`; questo briefing in coda |
| Base | `task/m2.6-punti-di-controllo` a `2e0efdd` (passi 1–2 uniti, sincronizzazione S-1 eseguita) |
| Passo dell'ordine | 3a · Aggancio a `LevelAttempt`, `Checkpoint`, `SectionStarted` nel cortile |
| Build e test | 0 avvisi · 428 test verdi |
| Verifica di `qualita` | Insieme al passo 3b, che parte da qui (ordine §4): vedi rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (sessione cloud, senza lo strumento Agent).

## Che cosa ho fatto

`LevelAttempt` legge il punto di controllo all'avvio e lo registra in `EnterSection` (**2 righe**: 1 cambiata, 1 aggiunta, entro le 3 dell'eccezione §4.3). Nuova zona `Checkpoint` nel kit. Il cortile, su `SectionStarted` al caricamento, mette giocatore e camera sul marcatore e stampa `[run] section <id> seed <n>`.

| File | Modifica |
|---|---|
| `shared/level_kit/LevelAttempt.cs` | (a) in `_EnterTree`: con `RequestedSection` vuota, `_startSection = Checkpoints.For(GetParent()?.SceneFilePath) ?? ""`; (b) in `EnterSection`: `Checkpoints.Reach(scena, id, indice del LevelSection tra i figli di Sections)` se la sezione esiste |
| `shared/level_kit/Checkpoint.cs` (+ `.uid`) | Nuovo. `Node3D` `[GlobalClass]`: `SectionId`, `Size` (scatola centrata, assi locali), `PlayerPath`, `AttemptPath`; in `_PhysicsProcess` chiama una volta `EnterSection` quando il corpo è nella scatola; non dopo una cattura (`Over`), non se il tentativo è già in quella sezione; `Fired`, `Contains(punto)`. Nessun corpo fisico, nessun riferimento a `Player` |
| `dev/GroupYard.cs` | Iscrizione e disiscrizione a `SectionStarted`; `OnSectionStarted`: al caricamento giocatore sul marcatore (`ResetPhysicsInterpolation()`) e camera con lui; stampa `[run] section`. Un flag `_loading` vale fino alla fine del fotogramma del caricamento (`CallDeferred`) |
| Guida §26.12, Architettura §6.6, §13.8 | Il componente com'è; `LevelAttempt` legge e registra il punto |

## Numeri introdotti o cambiati

`Checkpoint.Size` predefinito 2 × 2 × 2 m (valore di scena; le zone del cortile lo impostano nel 3b). Nessun numero di gioco.

## Test e scenari

Build e test unitari verdi; gli scenari sono del passo 3b.

## Righe proposte per il Changelog

### Aggiunto
- Punti di controllo (CR-006 prima parte, D-12, ADR-024): ogni sezione dichiarata del tentativo del livello è un punto di controllo; catturati dopo averlo raggiunto si riparte dal suo marcatore, con le guardie al loro inizio. Componente `Checkpoint` del kit, zona d'innesco senza corpo fisico per le sezioni che cominciano in un luogo.

## Dubbi, scelte lasciate aperte, rischi

- **Il flag `_loading` del cortile.** `SectionStarted` scatta sia alla ripartenza sia quando si entra in una zona giocando. Spostare il giocatore anche nel secondo caso lo farebbe saltare sul marcatore a metà percorso e cambierebbe le partite del cortile. L'ordine dice «su `SectionStarted` il giocatore va sul marcatore»: io l'ho letto come «al caricamento». Il prologo di M2.4 dovrà fare la stessa distinzione quando cablerà `house` e `trap`.
- **Righe di `GroupYard.cs`.** Sono più di quelle della sola stampa (flag e camera): tutte riguardano `SectionStarted`.
