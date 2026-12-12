# Briefing M1.7 · passo 3b · gameplay-ia (difetto bloccante della verifica finale)

| | |
|---|---|
| Branch | `sub/m1.7/gameplay-ia-3b` · ultimo commit: quello di questo briefing |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `fe44df4` |
| Passo dell'ordine | 3b: causa e correzione del crash `gchandle.is_released()` in `motion_is_smooth_at_144hz` (briefing `qualita-6v`) |
| Build e test | nessun file di codice committato: la correzione è **fuori dal mio perimetro** (vedi sotto) |
| Verifica di `qualita` | — |
| Stato | **Bloccato sul perimetro**: diagnosi completa e correzione provata in locale; decide il Team Leader |

## Diagnosi

**Il difetto è latente, non introdotto da `a918a8d`.** È una corsa nel motore (Godot .NET) tra il finalizzatore del GC e la cache delle risorse, che colpisce **qualunque risorsa con script C#** (qui `watchman.tres`, `ArchetypeDef`) quando una scena la ricarica dopo che la scena precedente che la teneva è stata liberata. `a918a8d` ha solo spostato i tempi del GC nella sequenza completa degli scenari.

### Meccanismo

1. Una risorsa C# (`RefCounted` con istanza di script) ha sempre un riferimento tenuto dal lato gestito. Quando l'ultima scena che la usa viene liberata, il conteggio nativo scende a 1 e il motore declassa il `GCHandle` dell'istanza a **debole**: ora il GC può raccogliere l'oggetto gestito.
2. Il GC lo raccoglie (il riferimento debole diventa nullo) e lo mette in coda per il finalizzatore. Finché il finalizzatore non gira, l'oggetto nativo **esiste ancora ed è ancora nella `ResourceCache`** con il suo percorso.
3. In quella finestra la scena successiva (qui il prologo ricaricato) trova `watchman.tres` nella cache e lo riusa: il conteggio sale a 2, `CSharpInstance::refcount_incremented` prova a riportare il handle a forte, ma il bersaglio gestito è già morto: il handle resta **rilasciato** e la risorsa resta senza istanza C#. Effetto 1: `Actor.Archetype` letto come `ArchetypeDef` è `null` → `Watchman: an actor needs an Archetype.` (`Actor.cs:63`).
4. Poi il finalizzatore gira: `GodotObject.Finalize → Dispose → godotsharp_internal_refcounted_disposed → mono_object_disposed_baseref`, che trova il handle già rilasciato → `FATAL: Condition "gchandle.is_released()" is true` → `0xC000001D`.

Combacia con i log di `qualita-6v`: nessun avviso prima, backtrace solo nel finalizzatore, `Archetype == null` subito dopo il caricamento del prologo.

### Prova: crash deterministico con una sonda (temporanea, non committata)

Sonda in `dev/ScenarioContext.Load`, attiva con la variabile d'ambiente `GCPROBE=reload`: carica la scena, **blocca il thread dei finalizzatori** con un oggetto il cui finalizzatore dorme 1,5 s, scarica la scena, `GC.Collect()` (le risorse appena declassate vengono raccolte e restano in coda dietro il blocco), poi ricarica la stessa scena. Riproduce la finestra al punto 2 in modo forzato.

Con il solo scenario `--scenario=motion_is_smooth` (che da solo non si rompeva mai):

| Commit | Esito con la sonda |
|---|---|
| `fe44df4` (punta del task) | `needs an Archetype` + `FATAL gchandle.is_released()` + `0xC000001D` |
| `2ee9ef9` (prima di `a918a8d`) | stesso crash |
| `59f1798` (base di M1.7, `verify` verde di `qualita-1`) | stesso crash |

Quindi il difetto è presente **almeno da `59f1798`** (e con ogni probabilità da quando esistono archetipi `.tres` con script C# e ricaricamenti di scena, M1.2–M1.3). Nel gioco vero lo stesso rischio c'è per *menu → prologo → menu → prologo* (`SceneRouter.GoTo`), con tempi di GC sfavorevoli.

Le altre piste del metodo sono escluse dalla prova: il crash compare anche senza alcun nodo `Allies` e senza `AlertNetwork` (commit precedenti), quindi non dipende da riferimenti statici a componenti o nodi, né da `NoiseEvent` trattenuti. La sonda che svuota soltanto la coda (`GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect()` prima di ogni caricamento) al contrario **nasconde** il crash: chiude la finestra.

## Correzione proposta (fuori perimetro: `shared/core/` e `dev/`)

Il punto in cui il difetto si genera è il **cambio di scena**, non il codice degli attori: dal mio perimetro (`shared/actors/`, `shared/rules/`) non si può chiudere la finestra, perché il danno avviene dentro il caricatore della scena, prima che qualunque codice dell'attore giri. L'unica alternativa nel perimetro (un registro statico che tiene vivi per sempre gli `ArchetypeDef`) proteggerebbe solo gli archetipi, non le altre risorse C# (`DifficultyDef`, risorse del kit di livello), e lascerebbe oggetti vivi all'uscita (avvisi «leaked at exit» che fanno fallire il `verify`): la scarto.

Proposta: un solo punto per cambiare scena, in `shared/core/SceneRouter.cs`, che **prima di caricare** svuota la coda dei finalizzatori; lo usano sia `SceneRouter.GoTo` sia `ScenarioContext.Load`:

```csharp
/// <summary>
/// Changes scene after the finalizers of the managed wrappers already collected
/// have run. A C# resource left only to its managed wrapper by the previous
/// scene can otherwise be collected but not yet finalized when the new scene
/// takes it from the resource cache: the engine then loses its script instance
/// and the finalizer crashes (gchandle.is_released). Draining first frees such
/// resources, so the new scene loads them fresh.
/// </summary>
public static Error ChangeScene(SceneTree tree, string scenePath)
{
    GC.Collect();
    GC.WaitForPendingFinalizers();
    return tree.ChangeSceneToFile(scenePath);
}
```

- `SceneRouter.GoTo`: `var error = ChangeScene(GetTree(), scenePath);` al posto di `GetTree().ChangeSceneToFile(scenePath)`.
- `dev/ScenarioContext.Load`: `Core.SceneRouter.ChangeScene(Tree, path);` al posto di `Tree.ChangeSceneToFile(path)`.

Non è il «GC forzato lasciato nel runner come rimedio»: è la correzione nel percorso di gioco (il cambio di scena del gioco è esposto allo stesso crash), che il runner riusa per caricare le scene come il gioco. Costo: una raccolta completa per cambio di scena, durante la dissolvenza al nero (pochi millisecondi). Durante `ChangeSceneToFile` la scena vecchia è ancora viva, quindi le risorse che condivide con la nuova restano forti e non entrano nella finestra.

**Prova in locale (non committata):** con la proposta applicata e la sonda `GCPROBE=reload` attiva, `--scenario=motion_is_smooth` passa senza alcuna riga `ERROR` (prima: crash su tre commit su tre). Le prove complete seguono.

## Numeri introdotti o cambiati

Nessuno.

## Righe proposte per il Changelog

### Corretto
- FIX: crash fatale di Godot .NET (`gchandle.is_released()`) e guardia senza archetipo quando una scena ricaricava una risorsa C# già raccolta dal GC ma non ancora finalizzata; il cambio di scena svuota la coda dei finalizzatori prima di caricare (difetto latente da M1.6 o prima, emerso nella verifica finale di M1.7).

## Dubbi, scelte lasciate aperte, rischi

- **Perimetro:** la correzione tocca `shared/core/SceneRouter.cs` e `dev/ScenarioContext.cs`; decide il Team Leader chi la applica.
- Segnalazione del TL su `DebugOverlay._shouts` (`dev/`): il dizionario tiene i `Watchman` come chiavi finché non si spegne F3, quindi trattiene wrapper di nodi liberati oltre il cambio di scena. Non è la causa (il crash c'è anche prima del passo 4), ma conviene svuotarlo quando la scena cambia o togliere le guardie non più valide (`GodotObject.IsInstanceValid`). Fuori dal mio perimetro: solo proposta.
