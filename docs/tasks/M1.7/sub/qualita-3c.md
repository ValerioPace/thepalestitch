# Briefing M1.7 · passo 3c · qualita

| | |
|---|---|
| Branch | `sub/m1.7/qualita-3c` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `99512b0` |
| Passo dell'ordine | 3c: regressione del GC sul cambio di scena, porta unica del router (ADR-022), determinismo di `load_twelve_actors`, `DebugOverlay._shouts` |
| Build e test | 0 avvisi · 373 test verdi (nel worktree, Linux) |
| Verifica di `qualita` | controllo rapido del passo: vedi «Esito delle prove» |

## Che cosa ho fatto

Scenario di regressione `scene_reload_survives_gc`, test d'architettura che vieta `ChangeSceneToFile`/`ChangeSceneToPacked` fuori dal router, correzione in `dev/` del controllo di determinismo di `load_twelve_actors`, e `DebugOverlay` che non trattiene più guardie di scene liberate. Nessun numero di gioco cambia; `shared/`, `levels/`, `dev/golden/` e `project.godot` non toccati.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/GcScenarios.cs` (nuovo) | `SceneReloadSurvivesGc`: sonda del GC (oggetto `FinalizerBlocker` creato in un metodo a parte) sempre attiva |
| `thepalestitch_project/dev/Scenarios.cs` | riga `scene_reload_survives_gc` nel blocco `// M1.7` |
| `tests/ThePaleStitch.Tests/Tests/ArchitectureTests.cs` | test `Scene_changes_go_through_the_router_only` |
| `thepalestitch_project/dev/LoadScenario.cs` | azzeramento esplicito dello stato globale, rodaggio (warm-up) del cortile, note diagnostiche |
| `thepalestitch_project/dev/DebugOverlay.cs` | `_shouts` ripulito quando una guardia esce dall'albero |

## a) Scenario `scene_reload_survives_gc`

Carica il prologo, blocca per 1,5 s il thread dei finalizzatori, scarica la scena, 3 fotogrammi fisici, `GC.Collect()`, riallinea al ciclo di 12 fotogrammi, ricarica la stessa scena con `Core.SceneRouter.ChangeScene`, aspetta 4 passi. Controlli: la guardia ha l'archetipo prima e dopo la ricarica, la scena gira, la guardia è valida dopo 12 passi; il `verify` ne controlla il log (nessun `ERROR`).

**Con `--negative`** la ricarica passa dal metodo del motore chiamato per nome (`Tree.Call("change_scene_to_file", …)`: il test d'architettura vieta il nome C#, e lo scenario deve poter aggirare il router).

| Prova locale (non committata) | Esito |
|---|---|
| Con la correzione (router), punta del task `99512b0` | 4 / 0, nessun `ERROR`, 2,9 s |
| Senza correzione (`--negative`) | `ERROR: Watchman: an actor needs an Archetype.`, poi `FATAL: Condition "gchandle.is_released()" is true.`, il processo termina con `Aborted` (codice 134) |
| Con la correzione, sopra `origin/sub/m1.7/gameplay-ia-3d` (`0515cbe`, residenza degli archetipi) | 4 / 0 |
| Senza correzione (`--negative`), sopra `gameplay-ia-3d` | **non crasha** (codice 0, nessun `FATAL`): la residenza degli archetipi da sola chiude la finestra per gli archetipi. Lo scenario quindi, sopra 3d, passa in entrambe le modalità: non è più un test della sola correzione del router, ma del comportamento complessivo (la guardia ricaricata ha l'archetipo e il motore non si ferma). Va bene per la regressione; la prova «deve fallire» vale sulla punta `99512b0`. |

## b) Test d'architettura

`Scene_changes_go_through_the_router_only`: nessun `.cs` fuori da `shared/core/SceneRouter.cs` contiene `ChangeSceneToFile` o `ChangeSceneToPacked` fuori dai commenti di riga. Collaudo: un file `dev/Tmp.cs` con `t.ChangeSceneToFile("a")` lo fa fallire (`dev/Tmp.cs:1`), tolto torna verde. Limite noto: non vede la chiamata per nome stringa (`Call("change_scene_to_file")`), che solo lo scenario con `--negative` usa di proposito.

## c) Determinismo di `load_twelve_actors` nella sequenza completa

**Riprodotto su Linux**, ma intermittente fra le prove: nelle prime tre sequenze/sottoinsiemi con il codice originale non è comparso (sequenza completa 237 / 0, due sottoinsiemi verdi), poi è comparso in due sequenze complete di fila e in ogni prova mirata successiva. Stesso difetto che su Windows: impronte `e52e9528247db4d0` / `acb9438c4ef3fac4`, 27 passi su 3600, **identiche** a quelle della segnalazione.

Prove mirate (tutte con `--fixed-fps 144`, tempi su macchina libera):

| Prova | Esito |
|---|---|
| `load_twelve_actors` da solo | deterministico (0 di 3600) |
| Tutti gli scenari senza i `*playability*`, poi `load_twelve_actors` (80 s) | deterministico |
| `group_playability_reference` + `load_twelve_actors` (40 s) | **diverge**, e anche con `_careless_gate` e `_careless_crossing` ciascuno da solo |
| Idem con l'azzeramento dello stato globale (difficoltà, maschera ambientale, tempo, pausa) | diverge ancora |

Che cosa è identico nelle due corse (note dello scenario): difficoltà `normal/0`, maschera ambientale 0, alleati nella rete 12, `TimeScale` 1, fase del ciclo di fotogrammi (`processo mod 12 = 2` in entrambe), seme, roster degli attori, **percorso del giocatore** (campione per campione). Differisce una sola guardia, **`Guard01`**, al passo 1026 (17 s): vede una volta in più (1 raggio di percezione contro 0). Il resto del divergere è la conseguenza a cascata.

**Causa:** non è uno stato globale che il gioco possiede; dipende dalla storia del motore. Subito dopo uno scenario che ha giocato i cortili (qui i `group_playability_*`), il **primo** caricamento del cortile di carico produce una partita diversa da tutte le seguenti (e da quello da solo). La seconda corsa dà sempre l'impronta di riferimento. Un rodaggio, cioè un caricamento scartato dello stesso cortile prima delle misure, elimina la divergenza (prova: stessa coppia di scenari, 0 di 3600). Il meccanismo preciso (cache di navigazione o di fisica nel motore, per esempio l'ordine in cui il server di navigazione tratta i poligoni dopo altri RID creati) **non l'ho potuto stabilire**: nessuna prova mia lo distingue. Non è in `shared/` per quanto ho visto: nessun codice di gioco usa tempo assoluto o casualità fuori da `RunSeed`; il percorso del giocatore (fisica del corpo) è identico, diverge solo la guardia. Se si vuole andare a fondo è un lavoro per `gameplay-ia` (confrontare il percorso di navigazione di `Guard01` nelle due corse).

**Correzione (in `dev/LoadScenario.cs`):** (1) rodaggio del cortile prima della prima misura, con il commento che dice perché; (2) `ResetGlobalState` esplicito prima di ogni misura (difficoltà, maschera ambientale, `TimeScale`, pausa): innocuo, previene la dipendenza dallo stato noto; (3) note diagnostiche nel log (stato globale, fase, prima differenza e guardia che differisce) per capire subito se ricompare. Il controllo di determinismo resta quello di prima (stessa impronta in due corse). Il rodaggio **non nasconde** un difetto del gioco che le partite di riferimento non vedano (le partite di riferimento sono identiche seme per seme), ma ammette che la prima partita dopo certi scenari può divergere per ragioni del motore: da riferire al PM come rischio residuo.

## d) `DebugOverlay._shouts`

Il dizionario ora si svuota dalle guardie liberate o uscite dall'albero (segnale `TreeChanged`, connesso in `_Ready`; non fa nulla quando il dizionario è vuoto, cioè sempre quando F3 è spento). Ciò che si vede in F3 non cambia.

## Esito delle prove (Linux, 2 core condivisi, Godot 4.7.2 .NET)

| Controllo | Esito | Durata |
|---|---|---|
| `dotnet build -warnaserror` | 0 avvisi, 0 errori | ~20 s |
| Test unitari | 373 / 0 (372 + il nuovo) | ~20 s |
| `--scenario=playability --runs=10` | 23 / 0; riferimento e tre negligenti del prologo e del cortile «10 games identical» seme per seme | ~17 min (con un altro agente sulla macchina) |
| `scene_reload_survives_gc` | 4 / 0 | 3 s |
| `load_twelve_actors` da solo | 6 / 6 | 13 s |
| Sequenza completa, codice finale | 237 / 0, nessun `ERROR`, nessun «leaked»; solo l'avviso di Jolt (eccezione dichiarata); `load_twelve_actors` verde nella sequenza (0 di 3600) | ~20 min |

Ordine di grandezza: la sequenza completa dura circa 20 minuti su questa macchina condivisa.

## Righe proposte per il Changelog

### Aggiunto
- TEST: scenario `scene_reload_survives_gc`, regressione del crash del GC sul cambio di scena (ADR-022); test d'architettura che vieta `ChangeSceneToFile`/`ChangeSceneToPacked` fuori da `SceneRouter`.

### Corretto
- FIX: `load_twelve_actors` non diverge più nella sequenza completa (rodaggio del cortile e azzeramento dello stato globale); `DebugOverlay` non trattiene più le guardie delle scene liberate.

## Dubbi, scelte lasciate aperte, rischi

- **Causa di (c) non del tutto spiegata** (vedi sopra): la divergenza dopo i `group_playability_*` è riprodotta in 40 s con `--scenario=group_playability_reference,load_twelve_actors`, ma il filtro a più nomi non esiste nel runner committato (l'ho usato con una modifica locale di `ScenarioRunner.cs`, non committata): se serve, è una riga di `dev/`.
- Lo scenario di (a) sopra `gameplay-ia-3d` passa anche con `--negative` (vedi tabella): il suo valore «deve poter fallire» vale sul task senza residenza.
- Il test d'architettura non vede la chiamata per nome stringa.
