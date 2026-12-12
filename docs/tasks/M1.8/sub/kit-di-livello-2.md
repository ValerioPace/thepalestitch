# Briefing M1.8 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-2` · ultimo commit vedi rapporto di consegna |
| Base | `8a9fe97` (punta del task) |
| Passo dell'ordine | 2 · `PatrolRoute` e `SearchPointSet` (§4.1) |
| Build e test | 0 avvisi · 296 test verdi (5 nuovi) nel worktree |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Due componenti `Node3D` `[GlobalClass]` (`PatrolRoute`, `SearchPointSet`) che sono il nodo con figli `Marker3D` letto da `Watchman.PatrolPath`/`SearchPath`, con disegno di debug solo nell'editor e `GD.PushError` se non hanno punti. Le regole pure stanno in `rules/PointSetRules.cs`. Nessuna scena li usa ancora (cablaggio al passo 6): il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/level_kit/PointSetNode.cs` | Nuovo. Base astratta `[Tool]`: `Points` (posizioni globali dei `Marker3D` figli, in ordine d'albero), disegno di debug con `ImmediateMesh` solo con `Engine.IsEditorHint()`, `PushError` in `_Ready` fuori dall'editor se vuoto. `SetProcess(false)` in gioco. |
| `shared/level_kit/PatrolRoute.cs` | Nuovo. `[Export] bool Loop = true`; linea gialla, chiusa se `Loop`. |
| `shared/level_kit/SearchPointSet.cs` | Nuovo. Croci azzurre sui punti. |
| `shared/level_kit/rules/PointSetRules.cs` | Nuovo, senza Godot: `Validate`, `SegmentCount`, `NextIndex`, `MarkerIndices`. |
| `tests/ThePaleStitch.Tests/Tests/LevelKitPointSetTests.cs` | Nuovo, 5 test. |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `PatrolRoute` | `Loop` | `true` | Ordine §4.1 |
| `PointSetNode` | semilunghezza delle croci di debug | 0,4 m | Solo disegno editor, costante locale; nessun effetto sul gioco |

## Test e scenari

`LevelKitPointSetTests`: insieme vuoto segnalato; marcatori in ordine d'albero con figli non marcatori saltati; capacità limitata; ronda chiusa/aperta (4 punti come nel prologo); casi degeneri (0, 1, 2 punti, indici fuori intervallo). Il `csproj` dei test già includeva `shared/level_kit/rules/**`, non toccato. `ArchitectureTests` verdi (il kit non usa `Player` né `Actors`).

Non coperto da test unitari (richiede Godot): `GD.PushError` reale e il disegno nell'editor.

Controlli proposti per lo scenario del passo 6: (a) dopo il cablaggio, `PatrolRound` e `SearchPoints` del prologo hanno `Points.Length` 4 e 11, con le posizioni di `ReconRulesTests` (X, Z); (b) un `PatrolRoute` senza figli in una scena di prova produce un errore nel log (da usare solo in uno scenario che lo attende, perché `verify` fallisce con ogni riga `ERROR`).

## Righe proposte per il Changelog

### Aggiunto
- Kit di livello: `PatrolRoute` (ronda, con `Loop`) e `SearchPointSet` (nascondigli), nodi con figli `Marker3D` letti dalla guardia senza cambiarla; disegno di debug nell'editor, errore se vuoti; regole pure testate (CR-014).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Ho aggiunto un file oltre i due indicati: `PointSetNode.cs`, base comune dei due componenti (evita di duplicare disegno e controllo). Se il PM lo preferisce senza base, si duplicano ~60 righe.
- Non ho potuto lanciare Godot (PC condiviso): i `.uid` dei nuovi `.cs` non sono stati generati, li creerà Godot alla prima apertura/importazione (e vanno committati dal passo che li vede). Il comportamento in editor (`[Tool]`, `ImmediateMesh` con `TopLevel`) è compilato ma non provato a vista.
- `Points` alloca un array a ogni lettura: pensato per l'impostazione del livello, non per il tick (documentato nel commento).
- Con i punti vuoti `PushError` fa fallire `verify`: voluto, ma lo scenario del passo 6 non deve mai caricare ronde vuote se non per prova esplicita.
