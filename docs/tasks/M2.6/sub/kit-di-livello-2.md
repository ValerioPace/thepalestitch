# Briefing M2.6 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.6/kit-di-livello-2` · commit di codice `10b6b8f`, uid `f967e8f`; questo briefing in coda |
| Base | `sub/m2.6/qualita-1` a `6c160de` (commit `net10.0`; il briefing del passo 1 arriva col merge) |
| Passo dell'ordine | 2 · Memoria dei punti di controllo (`Core`) |
| Build e test | 0 avvisi · 421 test verdi (406 + 15 di `CheckpointsTests`) |
| Verifica di `qualita` | Seconda istanza, controllo rapido: vedi rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello`, in sessione cloud (D-38), senza lo strumento Agent; `Core` assegnato per nome dall'ordine (§4, S4).

## Che cosa ho fatto

`ThePaleStitch.Core.Checkpoints`, classe statica pura, tiene un solo `SectionStart(ScenePath, SectionId, Order)` o nessuno; `SceneRouter.ChangeScene` la avvisa prima di ogni cambio, così la ripartenza della stessa scena conserva il punto e ogni altra uscita lo cancella. Nessun uso nel gioco ancora: l'aggancio a `LevelAttempt` è il passo 3.

| File | Modifica |
|---|---|
| `shared/core/Checkpoints.cs` (+ `.uid`) | Nuovo. `record struct SectionStart`; `Current`, `Reach(scena, id, ordine)` (solo in avanti nella stessa scena; un'altra scena sostituisce; scena o id vuoti ignorati), `For(scena)`, `SceneChanging(percorso)`, `Clear()`. Senza Godot |
| `shared/core/SceneRouter.cs` | Una riga in `ChangeScene`: `Checkpoints.SceneChanging(scenePath)` dopo lo svuotamento dei finalizzatori, prima di `ChangeSceneToFile` |
| `tests/…/Tests/CheckpointsTests.cs` | Nuovo, 15 casi |
| `tests/…/ThePaleStitch.Tests.csproj` | Riga di collegamento di `Checkpoints.cs`, come `PhysicsLayers.cs` |
| Guida §26.12 | Ricetta «mettere un punto di controllo in un livello» (ogni sezione dichiarata è un punto; zona `Checkpoint` per le sezioni senza un fatto scritto, segnata come in arrivo col passo 3) |
| Guida §29.1 | Una frase: anche `shared/level_kit/rules/` e `Checkpoints.cs` sono compilati nei test (fuori dalla lista del passo, solo per esattezza) |
| Architettura §6.1, §6.6, §13.8, §11 | `Checkpoints` e `SceneRouter.ChangeScene`; riga `Checkpoint` (passo 3); **ADR-024** |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

`CheckpointsTests` (A5): vuota all'inizio; registra; nulla per un'altra scena; avanza; **non regredisce**; stessa sezione due volte non cambia nulla; un'altra scena sostituisce; **sopravvive alla ripartenza della stessa scena**; **si svuota cambiando scena**; cambio di scena senza punto innocuo; `Clear`; scena o id vuoti ignorati (4 casi). Il costruttore della classe svuota la memoria: l'esecutore crea un'istanza per caso.

## Righe proposte per il Changelog

### Aggiunto
- Memoria dei punti di controllo (CR-006 prima parte, D-12, D-41, ADR-024): `Core.Checkpoints` tiene in memoria la sezione raggiunta della partita corrente; la ripartenza dopo una cattura la conserva, ogni altro cambio di scena la dimentica (`SceneRouter.ChangeScene`). Nessun file.

## Dubbi, scelte lasciate aperte, rischi

- `SceneChanging` è chiamata anche dagli scenari (`ScenarioContext.Load` passa dal router): con la memoria vuota non cambia nulla; il passo 3 aggiunge `Checkpoints.Clear()` in `Load` come da ordine.
- Conflitti attesi alla sincronizzazione S-1 solo nei documenti (Architettura §6.6, §13.8, §11 dopo ADR-022, dove M2.4 aggiunge ADR-023): si risolvono tenendo entrambe le righe, ADR-023 prima di ADR-024.
