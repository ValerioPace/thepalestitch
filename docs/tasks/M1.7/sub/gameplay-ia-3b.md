# Briefing M1.7 · passo 3b · gameplay-ia (difetto bloccante della verifica finale)

| | |
|---|---|
| Branch | `sub/m1.7/gameplay-ia-3b` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `fe44df4` |
| Passo dell'ordine | 3b: causa e correzione del crash `gchandle.is_released()` in `motion_is_smooth_at_144hz` (briefing `qualita-6v`) |
| Build e test | 0 avvisi · 372 test verdi (nel worktree) |
| Verifica di `qualita` | — (da fare: controllo rapido; la sonda diventa scenario di regressione nel passo successivo) |

**Correzione approvata dal committente fuori perimetro** (`shared/core/SceneRouter.cs`, `dev/ScenarioContext.cs`), comunicata dal Team Leader: «approvo questa correzione sul comportamento del router di scena che svuota la coda dei finalizzatori».

## Che cosa ho fatto

Trovata la causa del crash: una corsa nel modulo .NET di Godot tra il finalizzatore del GC e la cache delle risorse, latente almeno da `59f1798`. Ogni cambio di scena ora passa da `SceneRouter.ChangeScene`, che prima di caricare svuota la coda dei finalizzatori. Gioco e partite invariati.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/core/SceneRouter.cs` | Nuovo `public static Error ChangeScene(SceneTree, string)`: `GC.Collect()`, `GC.WaitForPendingFinalizers()`, poi `ChangeSceneToFile`; `GoTo` lo usa |
| `thepalestitch_project/dev/ScenarioContext.cs` | `Load` usa `Core.SceneRouter.ChangeScene` al posto di `Tree.ChangeSceneToFile` |
| `docs/tasks/M1.7/sub/gameplay-ia-3b.md` | Questo briefing |

## Diagnosi

**Il difetto è latente, non introdotto da `a918a8d`.** È una corsa nel motore tra il finalizzatore del GC e la `ResourceCache`. Colpisce **qualunque risorsa con script C#** (qui `watchman.tres`, `ArchetypeDef`) quando una scena la ricarica dopo che è stata liberata la scena che la teneva. `a918a8d` ha solo spostato i tempi del GC nella sequenza completa.

### Meccanismo

1. Su una risorsa C# (`RefCounted` con istanza di script) il lato gestito tiene sempre un riferimento. Quando si libera l'ultima scena che la usa (qui il prologo di `scene_requests_are_not_lost`), il conteggio nativo scende a 1 e il motore rende **debole** il `GCHandle` dell'istanza. Da quel momento il GC può raccogliere l'oggetto gestito.
2. Il GC lo raccoglie: il riferimento debole diventa nullo e l'oggetto va in coda per il finalizzatore. Finché il finalizzatore non gira, l'oggetto nativo **esiste ancora ed è ancora nella `ResourceCache`** con il suo percorso.
3. In quella finestra la scena successiva (il prologo di `motion_is_smooth_at_144hz`) trova `watchman.tres` nella cache e lo riusa. Il conteggio sale a 2 e `CSharpInstance::refcount_incremented` prova a rendere di nuovo forte il handle, ma l'oggetto gestito è già morto: il handle resta **rilasciato** e la risorsa resta senza istanza C#. Effetto: `Actor.Archetype` letto come `ArchetypeDef` vale `null`, da cui `Watchman: an actor needs an Archetype.` (`Actor.cs:63`).
4. Poi gira il finalizzatore: `GodotObject.Finalize → Dispose → godotsharp_internal_refcounted_disposed → mono_object_disposed_baseref`. Trova il handle già rilasciato: `FATAL: Condition "gchandle.is_released()" is true`, poi `0xC000001D`.

Combacia con i log di `qualita-6v`: nessun avviso prima del crash, backtrace solo nel finalizzatore, `Archetype == null` subito dopo il caricamento del prologo.

### Prove

La sonda descritta sotto («Sonda per lo scenario di regressione») blocca il thread dei finalizzatori e ricarica la stessa scena, così apre di proposito la finestra del punto 2. L'ho lanciata con il solo `--scenario=motion_is_smooth`, che da solo non si era mai rotto, caricando con `Tree.ChangeSceneToFile` diretto, cioè senza correzione:

| Commit | Esito con la sonda, senza correzione |
|---|---|
| `fe44df4` (punta del task) | `needs an Archetype` + `FATAL gchandle.is_released()` + `0xC000001D` |
| `2ee9ef9` (prima di `a918a8d`) | stesso crash |
| `59f1798` (base di M1.7, `verify` verde di `qualita-1`) | stesso crash |

Il difetto c'è quindi **almeno da `59f1798`**, e probabilmente da quando esistono archetipi `.tres` con script C# e ricaricamenti di scena (M1.2–M1.3). Nel gioco lo stesso rischio c'era per *menu → prologo → menu → prologo* (`SceneRouter.GoTo`).

Piste escluse: il crash compare anche su commit senza nodo `Allies` e senza `AlertNetwork`. Non dipende quindi da riferimenti statici a componenti o nodi, né da `NoiseEvent` trattenuti, né da `Dispose` sbagliati: nessun codice, `dev/` compreso, chiama `Dispose` su archetipi o profili.

## Correzione

```csharp
public static Error ChangeScene(SceneTree tree, string scenePath)
{
    GC.Collect();
    GC.WaitForPendingFinalizers();
    return tree.ChangeSceneToFile(scenePath);
}
```

Prima di caricare, ogni risorsa C# rimasta in mano solo al suo involucro gestito viene raccolta e finalizzata, cioè liberata e tolta dalla cache: la nuova scena la carica da capo. Le risorse che la scena vecchia condivide con la nuova restano tenute dalla scena vecchia durante il caricamento (`ChangeSceneToFile` carica prima di liberare), quindi restano forti e non entrano nella finestra. Costo: una raccolta completa per cambio di scena, durante la dissolvenza al nero. `ArchitectureTests` resta verde: `shared/core` non conosce `dev/`, è `dev/` che usa `Core`.

### Rischio residuo

- **La finestra minima.** Dopo lo svuotamento, durante `ChangeSceneToFile` può partire un altro GC. Raccoglierebbe però solo involucri già deboli, e dopo lo svuotamento non ne restano: la scena vecchia è ancora viva e tiene le sue risorse. La finestra resta aperta solo se una risorsa C# perde il suo ultimo detentore nativo proprio tra lo svuotamento e il caricamento, cosa che oggi nessun codice fa.
- **I caricamenti che non passano dal router.** `ResourceLoader.Load` / `GD.Load` di risorse C# fatti dal codice ricaricano dalla cache senza svuotare: `dev/DevDifficulty.cs:33` (`DifficultyDef`), `dev/PerceptionScenarios.cs:226`, `:234` (`ArchetypeDef`) e `:242` (`DifficultyDef`), `shared/core/GameState.cs:39` (all'avvio, senza rischio). Se una di queste risorse è stata liberata da poco e il suo involucro aspetta il finalizzatore, la stessa corsa è possibile. Oggi non la vedo in nessuna prova; resta da coprire, vedi «Dubbi».
- **Chiamate dirette di cambio scena fuori dal router** (per il test d'architettura che le vieterà): dopo questa correzione **nessuna**. `ChangeSceneToFile` compare solo in `shared/core/SceneRouter.cs:52`; `ChangeSceneToPacked` non compare da nessuna parte. Restano due `UnloadCurrentScene`, che non caricano: `dev/ScenarioRunner.cs:77` (a fine giro, prima di uscire) e, nella sola sonda non committata, `dev/ScenarioContext.cs:68`.

## Sonda per lo scenario di regressione

La scriverà `qualita` come scenario fisso nel passo successivo: io non l'ho committata.

**Dove si aggancia.** In `ScenarioContext.Load`, subito dopo il caricamento normale (`ChangeScene` + `await Frames(4)`), attiva con la variabile d'ambiente `GCPROBE=reload`. Per lo scenario fisso basta farla girare sempre, su una scena con guardie (il prologo).

**Codice** (nella versione provata; `Blocker` deve essere un oggetto *finalizzabile* allocato in un metodo a parte, così non resta vivo sullo stack):

```csharp
// in ScenarioContext.Load, dopo il caricamento normale
if (GcProbe.Reload)
{
    GcProbe.BlockFinalizer();              // finalizer thread asleep for 1.5 s
    Tree.UnloadCurrentScene();             // the scene that holds the archetypes goes away
    await Frames(3);                       // ...and is really freed (queue_free)
    System.GC.Collect();                   // its C# resources, now weak, are collected and wait behind the blocker
    GD.Print("[gcprobe] reload with the finalizer thread blocked: " + path);
    while (Engine.GetProcessFrames() % 12 != 0)
        await _host.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    Core.SceneRouter.ChangeScene(Tree, path);   // the same scene again: the window is open
    await Frames(4);
}

public static class GcProbe
{
    private static readonly string Mode = System.Environment.GetEnvironmentVariable("GCPROBE") ?? "";
    public static bool Reload => Mode == "reload";

    private sealed class Blocker
    {
        public static readonly System.Threading.ManualResetEventSlim Started = new();
        ~Blocker() { Started.Set(); System.Threading.Thread.Sleep(1500); }
    }

    private static void MakeBlocker() { _ = new Blocker(); }

    /// <summary>Puts the finalizer thread to sleep for 1.5 s and returns once it sleeps.</summary>
    public static void BlockFinalizer()
    {
        Blocker.Started.Reset();
        MakeBlocker();
        System.GC.Collect();
        Blocker.Started.Wait(2000);
    }
}
```

**Tempi.** Il finalizzatore del `Blocker` tiene fermo il thread dei finalizzatori per **1,5 s**. Lo scaricamento (3 passi fisici), la raccolta e il riallineamento al ciclo di 12 fotogrammi (CR-028) durano meno di 0,1 s di tempo reale, quindi il ricaricamento cade sempre dentro il blocco. `Wait(2000)` è solo un limite di sicurezza.

**Perché apre la finestra.** Il thread dei finalizzatori viene bloccato **prima** che la scena sia liberata. Così la seconda `GC.Collect()` raccoglie gli involucri delle risorse C# appena diventate deboli (gli archetipi del prologo), ma i loro finalizzatori restano in coda dietro il `Blocker`: gli oggetti nativi restano nella `ResourceCache` senza involucro vivo. È il punto 2 del meccanismo, reso certo invece che dipendente dai tempi. Il ricaricamento della stessa scena li riprende dalla cache.
- **Senza correzione** (`Tree.ChangeSceneToFile` diretto): crash deterministico (tabella sopra), anche con uno scenario solo.
- **Con la correzione**: `ChangeScene` aspetta i finalizzatori in coda, `Blocker` compreso (circa 1,5 s di tempo reale), poi carica. Nessun `ERROR`.

Attenzione per lo scenario fisso: la sonda deve passare da `SceneRouter.ChangeScene`, non da `ChangeSceneToFile`, altrimenti verifica il motore invece della correzione. Un controllo utile è che `Actor.Archetype` della guardia ricaricata non sia nullo.

## Esito delle prove

Tutte sulla punta del passo con la correzione, nel mio worktree, Godot 4.7.2 .NET, `--fixed-fps 144`.

| Prova | Esito |
|---|---|
| `dotnet build -warnaserror` | 0 avvisi, 0 errori |
| Test unitari (`ArchitectureTests` compreso) | 372 / 0 |
| Sonda attiva, `--scenario=motion_is_smooth` | 1/1, nessun `ERROR` né `FATAL` (senza correzione: crash su `fe44df4`, `2ee9ef9`, `59f1798`) |
| Sequenza completa senza filtro, giro 1 (18:55 → 19:04) | **arriva in fondo**, 45 scenari, nessun crash; 232 controlli superati, 1 fallito (`load_twelve_actors`, determinismo, vedi «Dubbi»); solo l'avviso di Jolt (eccezione dichiarata) |
| Sequenza completa senza filtro, giro 2 (19:04 → 19:12) | **arriva in fondo**, 45 scenari, nessun crash; stesso esito: 232 / 1 (`load_twelve_actors`) |
| `--scenario=playability --runs=10` (partite di riferimento) | 23 / 0: prologo (riferimento e tre negligenti) e cortile (riferimento e due negligenti) **identici seme per seme** («10 games identical» su ogni percorso) |
| `--scenario=careless` (negligenti del prologo e del cortile) | 10 / 0 |
| `--scenario=scene_requests_are_not_lost` | 2 / 0 |
| Scenari del gruppo (`group_`, `shout_`, `ally_`, `seeing_ally`, `sentry_`) | 30 / 0, 12 / 0, 9 / 0, 7 / 0, 12 / 0 |
| Sonda attiva sulla sequenza completa (ogni `Load` ricarica la scena con il finalizzatore bloccato) | **interrotta per tempo** (ordine del TL) al 28° scenario, `reaction_time_follows_difficulty`: fino a lì 213 ricaricamenti con la finestra aperta, **0 righe `ERROR` o `FATAL`**; non arrivata in fondo |
| `--scenario=load_twelve_actors` da solo | non eseguito |

## Numeri introdotti o cambiati

Nessuno.

## Righe proposte per il Changelog

### Corretto
- FIX: crash fatale di Godot .NET (`gchandle.is_released()`) e guardia senza archetipo quando una scena ricaricava una risorsa C# già raccolta dal GC ma non ancora finalizzata. Ogni cambio di scena passa ora da `SceneRouter.ChangeScene`, che svuota la coda dei finalizzatori prima di caricare. Il difetto era latente almeno da M1.6 ed è emerso nella verifica finale di M1.7.

## Dubbi, scelte lasciate aperte, rischi

- **Indicazione del committente da riconciliare.** Il committente, in un messaggio diretto durante il passo, aveva chiesto di usare «le best practice di Godot per la gestione del rilascio delle risorse e della memoria, non interferendo con il finalizzatore GC di .NET». La correzione approvata, che ho applicato, chiama `GC.Collect` e `GC.WaitForPendingFinalizers`. Ho provato anche un'**alternativa nel mio perimetro, senza nessuna chiamata al GC**, e funziona: le cinque classi di risorse degli archetipi (`ArchetypeDef`, `SenseProfile`, `AwarenessProfile`, `GazeProfile`, `AlertLevelProfile`) si registrano nel costruttore in una lista statica (`Archetypes.KeepResident`) e restano caricate per tutta la partita, come risorse precaricate. Così non vengono mai lasciate al GC e la finestra non si apre. Prove dell'alternativa: con la sonda nessun crash, nessuna riga `ERROR`, nessun «leaked at exit» all'uscita; sequenza completa due volte fino in fondo senza crash; 372 test verdi. Copre anche i `ResourceLoader.Load` di archetipi fatti da `dev/`, ma non `DifficultyDef` (in `shared/core`, fuori perimetro). Non l'ho committata (indicazione del TL); la patch è in `C:\Users\gianm\AppData\Local\Temp\claude\s\853497458513\scratchpad\residency.patch`. Si possono anche tenere tutte e due: il router per ogni cambio di scena, la residenza per i caricamenti fatti dal codice.
- **Pressione sul GC (pista del TL), non corretta.** Ogni `IntersectRay` restituisce un `Godot.Collections.Dictionary` nuovo che finisce al finalizzatore: in `PerceptionComponent.Blocked`, `LightSensor.Blocked`, `NoiseBus.AudibleRadius` (che crea anche una `PhysicsRayQueryParameters3D` e un `Array<Rid>` a ogni chiamata), più `GetNodesInGroup` a ogni misura in `LightSensor.Measure`. Il rimedio legittimo è un `using` sul dizionario restituito (è nostro) e lo spazio fisico preso una volta in `Attach`. L'ho provato nei componenti degli attori e non cambia le partite, ma non è necessario alla correzione: l'ho tolto come chiesto. Lo propongo come lavoro a parte (G9); `shared/senses/` è fuori dal mio perimetro.
- **`load_twelve_actors`, controllo di determinismo rosso nella sequenza completa** (difetto diverso e indipendente dalla correzione). Nella sequenza intera fallisce «the same seed counts the same rays, step by step»: 27 passi su 3600 diversi, impronte `e52e9528247db4d0` / `acb9438c4ef3fac4`. Il primo giro dello scenario differisce, il secondo dà l'impronta di `qualita-5`. È identico con la correzione del router, con l'alternativa della residenza e in tutte e quattro le sequenze complete. Prima nessuno ci arrivava, perché il crash fermava la sequenza all'11° scenario. Ipotesi: uno stato lasciato dagli scenari precedenti (difficoltà o progressione di `GameState`, maschera ambientale di `NoiseBus`, `RunSeed`) entra nel primo giro. Da indagare per `qualita` (`dev/`); il `verify` completo sarà rosso finché non si risolve. Risposte al TL: (1) differisce dall'impronta di riferimento `acb9438c4ef3fac4` la **prima** delle due corse dello scenario (`e52e9528247db4d0`), mentre la seconda coincide; (2) lo scenario da solo sulla mia punta non l'ho eseguito; (3) senza nessuna correzione non si sa, perché il crash ferma la sequenza prima; con l'alternativa della residenza, che non tocca il router, il fallimento è identico, quindi non dipende dallo svuotamento dei finalizzatori. Se ne occupa `qualita` nel passo 3c.
- **`DebugOverlay._shouts`** (segnalazione del TL, `dev/`): il dizionario tiene i `Watchman` come chiavi finché non si spegne F3, quindi trattiene involucri di nodi liberati oltre il cambio di scena. Non è la causa (il crash c'è anche prima del passo 4), ma conviene svuotarlo al cambio di scena, o scartare le guardie con `GodotObject.IsInstanceValid`. Fuori dal mio perimetro: solo proposta.
