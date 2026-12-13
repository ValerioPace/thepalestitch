# Briefing M2.4 · passo 4 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-4` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `fd21018` (passi 1–2 e sincronizzazione S-2) |
| Passo dell'ordine | 4 · Componenti della casa: `DoorLeaf`, `PeepHole`, `LevelExit`, superfici dei gradini (gruppo A) |
| Build e test | 0 avvisi · 426 test verdi (413 + 13 di `LevelKitHouseComponentTests`) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita` (rapporto finale) |

Eseguito dal Team Leader B nel ruolo di `kit-di-livello` (Agent non disponibile), nel worktree `/home/claude/wt/m2.4-kit-4`, separato da quello del passo 3 (stesso gruppo, file disgiunti).

## Che cosa ho fatto

Tre componenti nuovi del kit e due superfici in coda a `SurfaceType` (S4). Nessuna scena li usa ancora: il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/level_kit/DoorLeaf.cs` (nuovo) | `StaticBody3D`, `IDoor`: `Open()` spegne i `CollisionShape3D` figli con `SetDeferred` (sicuro dentro un callback fisico: la serratura apre nel passo fisico) e nasconde il nodo `VisualPath`; `IsOpen`, evento `Opened`; nessun rumore |
| `shared/level_kit/PeepHole.cs` (nuovo) | `Interactable`: `ViewPath` verso una `Camera3D`; `Begin` (con E) rende corrente quella camera e ricorda la precedente; `End` la restituisce; V (`toggle_view`) o S (`move_back`) chiudono, letti nel passo fisico come la serratura; eventi `Started`, `Ended`; nessun riferimento a `CameraRig` |
| `shared/level_kit/LevelExit.cs` (nuovo) | `Interactable`: evento `Used(chi)` |
| `shared/level_kit/SurfaceZone.cs` | S4: `CreakingWood` ×1,60 e `WallWood` ×0,70 **in coda** all'enumerazione; i valori esistenti non cambiano |
| `tests/…/LevelKitHouseComponentTests.cs` (nuovo) | Contratti leggibili dai sorgenti |
| Guida §21.2, Architettura §6.6 e §13.8 | Superfici nuove e componenti |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `SurfaceZone.Loudness` | `CreakingWood` | ×1,60 | S4, Design n. 4 §2 |
| `SurfaceZone.Loudness` | `WallWood` | ×0,70 | S4, Design n. 4 §2 |

## Test e scenari

`LevelKitHouseComponentTests` (13): ordine dell'enumerazione con i due valori in coda (le scene salvano l'indice); rumorosità di ogni superficie; basi dei componenti (`DoorLeaf : StaticBody3D, IDoor`, `PeepHole` e `LevelExit` : `Interactable`); `PeepHole` non usa `CameraRig`; `DoorLeaf` non usa `NoiseBus`. Il comportamento in gioco lo provano gli scenari del passo 7 (`keyhole_is_only_a_look`, `worn_steps_creak`, `dormer_ends_the_prologue`).

## Righe proposte per il Changelog

### Aggiunto
- Componenti del kit `DoorLeaf` (anta che si apre), `PeepHole` (buco della serratura, solo uno sguardo) e `LevelExit` (uscita del livello) (M2.4, CR-014).
- Due superfici per le scale: assi che scricchiolano (×1,6) e assi lungo il muro (×0,7) (M2.4, S4).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Le chiavi del nome sull'HUD delle superfici nuove sono `SURFACE_CREAKINGWOOD` e `SURFACE_WALLWOOD` (derivate dal nome del valore, come le altre): le aggiunge il passo 6 in `strings.csv`. Fino ad allora, sulla scala l'HUD mostrerebbe la chiave; nessuna scena le usa prima del passo 5.
- `DoorLeaf.Open()` spegne i collider in differita: la porta smette di bloccare dalla fine del frame in cui si apre, non nello stesso passo fisico.
