# Briefing M1.7 · passo 3d · gameplay-ia (residenza dei dati globali, ADR-021)

| | |
|---|---|
| Branch | `sub/m1.7/gameplay-ia-3d` · codice nel commit `d245b62`, poi questo briefing |
| Base | `origin/sub/m1.7/gameplay-ia-3b`, commit `75e435b` (correzione del router inclusa e mantenuta) |
| Passo dell'ordine | 3d: attuazione di ADR-021, registro dei dati globali (approvato dal committente il 12 dicembre 2026), esteso a `DifficultyDef` |
| Build e test | 0 avvisi · 372 test verdi, `ArchitectureTests` comprese (Linux, sessione cloud) |
| Verifica di `qualita` | — (da fare: controllo rapido) |

## Che cosa ho fatto

Archetipi, profili e profili di difficoltà si registrano nel costruttore in un registro statico di `Core`, `ResidentResources`, e restano caricati fino alla fine del programma: il GC non li raccoglie mai, quindi la cache delle risorse non può restituirli senza istanza di script. La percezione prende lo spazio fisico una volta sola in `Attach`. Gioco e partite invariati.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/core/ResidentResources.cs` (+ `.uid`) | Nuovo: `public static class ResidentResources { public static void Keep(Resource) }`, lista + lock, XML doc sul perché (ADR-021, §13.11) |
| `thepalestitch_project/shared/core/difficulty/DifficultyDef.cs` | Costruttore che chiama `ResidentResources.Keep(this)` |
| `thepalestitch_project/shared/actors/archetypes/{ArchetypeDef,SenseProfile,AwarenessProfile,GazeProfile,AlertLevelProfile}.cs` | Costruttore che chiama `ResidentResources.Keep(this)` (dalla patch dei materiali; il registro `Archetypes.KeepResident` della patch è stato spostato in `Core` e tolto da `Archetypes`) |
| `thepalestitch_project/shared/actors/components/PerceptionComponent.cs` | Spazio fisico preso una volta in `Attach` (`Space`, interno); il dizionario restituito da `IntersectRay`, temporaneo posseduto, si rilascia subito con `using` (regola 2 di §13.11) |
| `thepalestitch_project/shared/actors/components/AlliesComponent.cs` | Usa `Perception.Space` invece di `GetWorld3D().DirectSpaceState` a ogni messaggio |

In `shared/core/difficulty` non ci sono altre classi `Resource` con script C#: le sei classi del progetto sono le cinque degli archetipi e `DifficultyDef`, tutte coperte.

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessun test nuovo: la residenza si prova solo nel motore (la sonda sotto, che il passo `qualita-3c` trasforma nello scenario `scene_reload_survives_gc`).

| Controllo (Linux, Godot 4.7.2 .NET headless) | Esito | Durata |
|---|---|---|
| `dotnet build -warnaserror` | 0 avvisi, 0 errori | 11 s |
| Test unitari | 372 verdi, 0 rossi (`ArchitectureTests` comprese) | 3 s |
| Importazione | nessun `ERROR`/`WARNING` | 8 s |
| `--scenario=playability` | 23/23; `reference`, `careless_standing`, `careless_walking`, `careless_torch`: **10 partite identiche** a `dev/golden/linux`. I tre `group_*` hanno solo il riferimento Windows: confronto per tasso (90/0/0 % come il riferimento), «partite diverse nel dettaglio (atteso tra piattaforme diverse)» | 770 s |
| `archetypes_are_valid` · `scenes_load` · `motion_is_smooth_at_144hz` · `scene_requests_are_not_lost` · `reaction_time_follows_difficulty` | 10/10 · 5/5 · 1/1 · 2/2 · 6/6, nessun `ERROR`/`WARNING` | 1–2 s ciascuno |
| Sequenza completa (senza filtro), una volta | 232/233; unico rosso **`load_twelve_actors`** «the same seed counts the same rays» (54 passi su 3600 diversi): è il difetto noto della prima esecuzione nella sequenza, di `qualita-3c`, non di questo passo. Nessun «leaked at exit»; una sola riga `WARNING`, quella di Jolt (#110724) | 875 s |

`dev/golden/` non toccato, nulla rigenerato.

### Sonda del GC (`GCPROBE=reload`, non committata)

`dev/ScenarioContext.cs` sostituito in locale con `ScenarioContext.probe.cs.txt` dei materiali: a ogni `Load` scarica la scena con il thread dei finalizzatori bloccato per 1,5 s e la ricarica. Su cinque scenari (`motion_is_smooth_at_144hz`, `scenes_load`, `scene_requests_are_not_lost`, `reaction_time_follows_difficulty`, `archetypes_are_valid`, 14 ricaricamenti):

| Configurazione | Esito |
|---|---|
| A. Residenza + router (questo branch) | tutti verdi, nessun `ERROR`/`FATAL` |
| B. Residenza da sola (in locale, `GC.Collect`/`WaitForPendingFinalizers` del router commentati) | tutti verdi, nessun `ERROR`/`FATAL` |
| C. Controllo: né residenza né router | **crash in tutti e cinque** (`FATAL: gchandle.is_released()`, «Watchman: an actor needs an Archetype», in `reaction_time_follows_difficulty` anche «GameState: no difficulty profile»): la sonda riproduce il difetto anche su Linux, e conferma che `DifficultyDef` era esposta come gli archetipi |

Sequenza completa con la sonda:

| Configurazione | Esito | Durata |
|---|---|---|
| B. Residenza da sola | 233/233, 270 ricaricamenti, nessun crash né `FATAL`, nessun «leaked at exit»; **due righe `ERROR: System.InvalidOperationException: Handle is not initialized`** (`ScriptManagerBridge.SetGodotObjectPtr` dentro `SceneTree.UnloadCurrentScene`, chiamato dalla sonda) nello scenario `hunting_guard_walks_alley_to_the_end` | 1054 s |
| A. Residenza + router | **233/233**, 270 ricaricamenti, nessun crash, nessuna riga `ERROR`, nessun «leaked at exit»; solo la riga `WARNING` di Jolt (#110724). Nella stessa sequenza anche `load_twelve_actors` è verde | 1319 s |

## Righe proposte per il Changelog

### Corretto
- I dati globali (archetipi, profili, profili di difficoltà) restano caricati per tutto il gioco in un registro di `Core`, `ResidentResources`: una scena ricaricata non trova più una guardia senza archetipo né il crash `gchandle.is_released()` del finalizzatore (ADR-021, M1.7 passo 3d). La correzione del router del passo 3b resta.

### Modificato
- La percezione prende lo spazio fisico una volta sola all'aggancio e rilascia subito il risultato dei raggi: meno wrapper per il finalizzatore a ogni passo (§13.11, regola 5).

## Dubbi, scelte lasciate aperte, rischi

- **Residenza da sola non basta del tutto sotto la sonda.** Senza il router, con la finestra del GC aperta di proposito, restano due `ERROR` «Handle is not initialized» su un oggetto diverso dai dati globali (scaricato dalla sonda con `UnloadCurrentScene`, che non passa dal router). Con router e residenza insieme la sequenza completa con la sonda è pulita (riga A). Tenere tutte e due, come prevede ADR-021, è la scelta sicura; il router non va tolto.
- **Rilascio alla chiusura.** §13.11 parla di un registro «in un autoload, che li rilascia alla chiusura»; ho fatto, come chiesto dall'ordine, una classe statica di `Core` che non rilascia: all'uscita non compare nessun «leaked at exit» (sequenza completa e sonda). Se il PM vuole l'autoload, è un passo a parte.
- **`Archetypes.KeepResident` tolto** invece di lasciarlo come delega: nessun altro lo usava.
- Il rosso di `load_twelve_actors` nella sequenza completa è il difetto noto, trattato da `qualita-3c`.
