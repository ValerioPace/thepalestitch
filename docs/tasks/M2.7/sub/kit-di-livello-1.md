# Briefing M2.7 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.7/kit-di-livello-1` · codice in `19e5e17` (contratti) e `56e533a` (`LevelAttempt`); documentazione e briefing nel commit successivo |
| Base | `origin/task/m2.7-fuga-dai-tetti` a `6a03228` |
| Passo dell'ordine | 1 · Contratti (§4.1) |
| Build e test | 0 avvisi · 662 test verdi (nel worktree) |
| Verifica di `qualita` | da fare. Controllo rapido mio: `tools\verify.ps1 -Quick -Scenarios checkpoint,save_,dormer` → QUICK: GREEN, 115 scenari, codice 0, partite di riferimento identiche, 1 min 41 s |

## Che cosa ho fatto

Quattro contratti nuovi del kit per i tetti (`IRoofWalker`, `SlipEdge`, `BreakablePlank`, `FallZone`) con le loro regole pure (`RoofRules`), e tre aggiunte a `LevelAttempt` (`Fail`, `RestartFade`, `LeaveTo`) che non cambiano i livelli esistenti. Nessuna scena toccata: il gioco non cambia (partite identiche).

| File | Modifica |
|---|---|
| `shared/level_kit/IRoofWalker.cs` (+ `.uid`) | Nuovo: `void SetSlip(Vector3 velocity)` |
| `shared/level_kit/SlipEdge.cs` (+ `.uid`) | Nuovo `Area3D` `[GlobalClass]`: deriva verso fuori |
| `shared/level_kit/BreakablePlank.cs` (+ `.uid`) | Nuovo `StaticBody3D` `[GlobalClass]`: asse che cede |
| `shared/level_kit/FallZone.cs` (+ `.uid`) | Nuovo `Area3D` `[GlobalClass]`: evento `Fallen` |
| `shared/level_kit/rules/RoofRules.cs` (+ `.uid`) | Nuovo: `SlipSpeed`, `CanBreak`, `Breaks` |
| `shared/level_kit/LevelAttempt.cs` | `Fail()`, `[Export] RestartFade`, `LeaveTo(...)`; allarme e `Fail` passano da un solo `Lose(actor)` |
| `tests/.../LevelKitRoofTests.cs` | Nuovo: regole della deriva e della tenuta |
| `tests/.../LevelAttemptContractTests.cs` | Tre test di contratto: `Fail`, `RestartFade`, `LeaveTo` |
| `tests/.../CheckpointsTests.cs` | Un test: il passaggio a un'altra scena fa scrivere il salvataggio |
| `docs/tech/TECHNICAL_GUIDE.md` | §23.2 (ciclo con `Fail`/`RestartFade`/`LeaveTo`), §26.17 punto 5, nuova ricetta §26.19 (tegole, assi, cadute) |
| `docs/tech/ARCHITECTURE.md` | §6.6 (righe nuove e `LevelAttempt`), §13.8, nota ad ADR-023 |

### API

```csharp
public interface IRoofWalker { void SetSlip(Vector3 velocity); }      // m/s, assi del mondo; Zero = nessuna

[GlobalClass] public partial class SlipEdge : Area3D
{
    [Export] public Vector3 Outward;      // verso fuori, assi del mondo; conta la parte orizzontale, normalizzata
    [Export] public float MaxSpeed;       // m/s
    [Export] public float RampSeconds;    // 0 = MaxSpeed subito
    public Vector3 Direction { get; }     // Outward orizzontale normalizzato
    public int WalkersInside { get; }
}

[GlobalClass] public partial class BreakablePlank : StaticBody3D
{
    [Export] public float HoldSeconds = -1f;   // < 0 solida, 0 marcia, > 0 cedevole
    [Export] public NodePath SensorPath;        // vuoto = prima Area3D figlia
    public event Action<BreakablePlank> Broke;
    public bool Touched { get; } public bool Broken { get; } public double SinceContact { get; }
    public bool BreakRequested { get; }
    public void Break();                        // crollo senza contatto al passo fisico successivo, idempotente
}

[GlobalClass] public partial class FallZone : Area3D
{
    public event Action<Node3D> Fallen;   // una volta
    public bool Fired { get; }
}

// LevelAttempt
[Export] public float RestartFade = 0.7f;
public void Fail();
public bool LeaveTo(string scenePath, string sectionId, float fadeSeconds);

// RoofRules (pure, compilate nei test)
public static float SlipSpeed(double seconds, float maxSpeed, float rampSeconds);
public static bool CanBreak(float holdSeconds);
public static bool Breaks(float holdSeconds, bool touched, double sinceContact);
```

### Scelte

- **Contatto dell'asse: un'`Area3D` figlia (il sensore).** Il kit riconosce un `IRoofWalker` dal `body` che entra, senza conoscere il giocatore (G5) e senza un `PlayerPath` nella scena; i layer di `PhysicsLayers` da soli non bastano a uno `StaticBody3D`, che non riceve rapporti di contatto. Il codice imposta il sensore come `TutorialTrigger` (`interactables`, maschera `player`, non monitorabile); se `HoldSeconds` è negativo il sensore non monitora affatto.
- **Comportamento con 0.** Il conto parte al primo contatto (segnale dell'area, che Godot consegna prima dei `_PhysicsProcess` del frame); nel passo fisico si somma il tempo del passo e poi si chiede la regola (`SinceContact >= HoldSeconds`). Con 0 l'asse cede quindi **nel primo passo fisico dopo il contatto**, lo stesso frame del contatto: il giocatore che la tocca cade dal passo di simulazione successivo. Con 1,5 s a 144 Hz cede al passo 216–217. Il conto non si ferma se il giocatore scende dall'asse («dal primo contatto»).
- **`Break()`** (aggiunto su richiesta del Team Leader per l'asse del gatto in G0) non crolla subito: segna la richiesta e accende il passo fisico, così il crollo avviene nel passo fisico anche se la chiamata arriva da un `Timer` (che scatta nel frame di resa). Non serve una regola pura in più: è un'unica condizione nel componente.
- **Il crollo** toglie `CollisionLayer` e `CollisionMask` del corpo (niente più collisione per giocatore, guardie, raggi di vista e suono) e spegne il sensore, nel passo fisico, poi `Broke`. Non tocco i `CollisionShape3D` figli: cambiare il layer nel passo fisico è sicuro e non dipende da quanti collider ha l'asse. L'aspetto rotto è della scena visiva (ADR-021).
- **Ordine nel passo fisico.** Gli attori non hanno `_PhysicsProcess` propri; i componenti di livello sì (`LockInteraction`, `TutorialTrigger`, `TimedArrival`, `Checkpoint`) e ho seguito lo stesso schema. `SlipEdge` gira solo con qualcuno dentro, `BreakablePlank` solo tra il contatto e il crollo, `FallZone` solo il passo dopo l'ingresso. Nessuna allocazione per passo (lista di strutture preallocata in `SlipEdge`, cresce solo all'ingresso). `SlipEdge` deve avere una `process_physics_priority` più bassa del giocatore (−1 proposto), così il giocatore legge la deriva del passo corrente.
- **`FallZone`** annota l'ingresso nel segnale e solleva `Fallen` nel suo `_PhysicsProcess` dello stesso frame (come `TutorialTrigger`): `Fail()` crea il suo `Timer` nel passo fisico, non durante il recapito dei segnali della fisica.
- **Default neutri (G4).** `Outward` zero (errore nel log se resta zero), `MaxSpeed` 0, `RampSeconds` 0, `HoldSeconds` −1: senza i numeri della scena non succede nulla. `RestartFade` 0,7 come ordinato: è il default di `SceneRouter.Restart` (un test confronta i due valori).
- **`LeaveTo`** non fa nulla e restituisce `false` se il tentativo è già finito (una cattura in corso non diventa un passaggio di scena) o la scena è vuota; `sectionId` null diventa "".

### Il salvataggio durante `LeaveTo` (per il passo 4)

Catena verificata nel codice (e nel nuovo `CheckpointsTests.Leaving_for_another_scene_makes_its_first_section_a_new_start`):

1. `LeaveTo` imposta `Over` e `RequestedSection = "roofs"`, chiama `SceneRouter.GoTo(rooftops, fade)`. Il file sul disco **non** si tocca: tiene l'ultimo punto del prologo (per esempio `trap`).
2. Sotto il nero `SceneRouter.ChangeScene` chiama `Checkpoints.SceneChanging(rooftops)`: il punto del prologo (in memoria) si dimentica, `Current = null`. Il file resta.
3. `LevelAttempt._EnterTree` dei tetti legge e azzera `RequestedSection`; al `ready` della radice `EnterSection("roofs")` → `Checkpoints.Reach(rooftops, "roofs", indice)`: con la memoria vuota è un inizio nuovo anche all'ordine 0 → `Checkpoints.Reached` → `SaveStore.OnReached` sovrascrive lo slot.
4. Una caduta: `Fail` → `Restart` → `SceneChanging(rooftops)` tiene il punto, `Reach` con lo stesso ordine non scrive. «Riprendi» con lo slot dei tetti: `Restore` + `GoTo`, nessuna riscrittura.

Nessun buco nel percorso normale: tra 1 e 3 chi chiude il gioco riprende dall'ultimo punto del prologo. Condizioni perché valga: la scena dei tetti deve avere `SectionsPath` impostato e un `LevelSection` con `Id = "roofs"` (altrimenti `PushError` e nessuna scrittura, il file resta del prologo); `GameState` presente (scrive solo se `GameState.Instance` c'è). Vedi i dubbi per un caso limite.

### `Caught(null)`: i chiamanti

Controllati senza modificarli: `PrologueLevel.OnCaught`, `dev/GroupYard.OnCaught` e `dev/HouseScenarios` (`attempt.Caught += _ => caught++`) non usano l'attore; i banchi (`PlayabilityBench`, `GroupBench`, `SectionBench`) hanno un proprio `Caught` (stato della guardia), non l'evento. Nessuno si rompe con `null`. Attenzione: `Fail()` **non** solleva `GameEvents.AlarmRaised` (non c'è allarme): chi conta le catture da `AlarmRaised` (`dev/LoadYard`) non vedrà le cadute; gli scenari dei tetti (passo 5) devono ascoltare `LevelAttempt.Caught` o `FallZone.Fallen`.

### Per il passo 2 (`gameplay-ia`): implementare `IRoofWalker`

Sul `CharacterBody3D` del giocatore (il corpo che entra nelle aree, layer `player`): `SetSlip` salva la velocità in un campo; nel `_PhysicsProcess` del giocatore la si somma alla velocità orizzontale prima di `MoveAndSlide` (non va integrata nella velocità che accelera e frena, altrimenti la deriva si accumulerebbe). L'ultimo valore resta finché non ne arriva un altro; uscendo dalla fascia arriva `Zero`. Nessuna allocazione. Se il giocatore cambia scena o riparte, il campo nasce a zero.

### Per il passo 3 (scena dei tetti)

- `SlipEdge`: un'`Area3D` per bordo con un `CollisionShape3D` a scatola larga 0,8 m verso l'interno del tetto, alta quanto basta a contenere la capsula; `Outward` (per esempio `(1, 0, 0)` per un bordo est), `MaxSpeed = 3`, `RampSeconds = 1`, `process_physics_priority = -1`; interrotta dove poggiano le assi; non sovrapporre due fasce agli angoli.
- L'asse del gatto in G0: `HoldSeconds = 0` (marcia) e `RooftopsLevel` chiama `Break()` 1 s dopo l'arrivo.
- `BreakablePlank`: `StaticBody3D` con il suo `CollisionShape3D` (layer `world`, impostato nella scena come ogni corpo statico) e un'`Area3D` figlia con una scatola sottile sopra il piano dell'asse (il sensore; layer e maschera li mette il codice). `HoldSeconds`: solida −1, marcia 0, cedevole 1,5. Per l'asse della tettoia G0 vedi sopra (`Break()`).
- `FallZone`: un volume a quota 4,2 che copre tutta la pianta sotto i tetti; il livello collega `Fallen` a `Attempt.Fail()`.
- `LevelAttempt` dei tetti: `RestartSeconds = 0.5`, `RestartFade` breve (valore dell'ordine: «dissolvenza breve»), `SectionsPath` con il `LevelSection` `roofs`.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `LevelAttempt` (C#) | `RestartFade` | 0,7 s per difetto | Ordine §4.1: la dissolvenza di oggi (`SceneRouter.Restart`) |
| `SlipEdge`, `BreakablePlank` (C#) | `Outward`, `MaxSpeed`, `RampSeconds`, `HoldSeconds` | zero, 0, 0, −1 (neutri) | G4: i valori (3 m/s, 1 s, 0,8 m, 0/1,5 s) vanno nella scena al passo 3 |

## Test e scenari

- `LevelKitRoofTests` (nuovo, 15 casi): la deriva cresce in linea retta da 0 a `MaxSpeed` in `RampSeconds` e poi resta; rampa ≤ 0 = subito il massimo; massimo negativo = nessuna deriva; sommata a 144 Hz è piena dopo un secondo; asse negativa mai rotta; marcia rotta al primo passo dopo il contatto; mai rotta senza contatto; cedevole a 1,5 s (passo 216–217 a 144 Hz).
- `LevelAttemptContractTests` (+3): `Fail` e l'allarme passano dallo stesso `Lose` (una volta, `Caught`, `Restart(RestartFade)`); `RestartFade` ha lo stesso default di `SceneRouter.Restart`; `LeaveTo` non nomina `SaveStore`, imposta `Over` e `RequestedSection` e chiama `GoTo`, mentre `End` chiama `LevelFinished`.
- `CheckpointsTests` (+1): il passaggio prologo → tetti fa sollevare `Reached` per la sezione d'arrivo all'ordine 0, e la ripartenza dei tetti no.
- Controllo rapido: `checkpoint`, `save_*`, `dormer_*` verdi, partite identiche.

## Righe proposte per il Changelog

### Aggiunto
- Contratti dei tetti nel kit di livello (M2.7, CR-050): `IRoofWalker` (velocità esterna sommata dal giocatore), `SlipEdge` (tegole al bordo, deriva da 0 a `MaxSpeed` in `RampSeconds`), `BreakablePlank` (asse solida, marcia o cedevole dopo `HoldSeconds` dal primo contatto; evento `Broke`), `FallZone` (evento `Fallen`, una volta); regole pure in `RoofRules`, con test.
- `LevelAttempt.Fail()`: fine del tentativo senza attore, con `Caught(null)` e la stessa ripartenza dell'allarme (M2.7, CR-050).
- `LevelAttempt.LeaveTo(scena, sezione, dissolvenza)`: passaggio a un'altra scena della stessa partita senza cancellare il salvataggio; la sezione della scena d'arrivo lo sovrascrive (M2.7, CR-050).
- `BreakablePlank.Break()`: crollo a tempo senza contatto, nel passo fisico, una volta (M2.7, CR-050).
- `LevelAttempt.RestartFade`: dissolvenza della ripartenza configurabile nella scena, per difetto 0,7 s come prima (M2.7).

### Modificato
- Guida §23.2, §26.17 e nuova ricetta §26.19; Architettura §6.6, §13.8 e nota ad ADR-023 (M2.7).

### Corretto
- Nessuno.

## Dubbi, scelte lasciate aperte, rischi

1. **L'asse di G0 «crolla da sola dopo 1 s»** (ordine §4.3, Design n. 6: «un gatto fa crollare un'asse marcia davanti a te»): risolto con il Team Leader. Aggiunto `BreakablePlank.Break()`: crollo senza contatto, nel passo fisico successivo alla chiamata, stesso `Broke` una sola volta, idempotente, qualunque `HoldSeconds`. Il passo 3 lo chiama da `RooftopsLevel` 1 s dopo l'arrivo con un timer figlio del livello (come `LevelAttempt.After`).
2. **`RequestedSection` che resta appesa (caso limite).** Se durante la dissolvenza di `LeaveTo` arriva un'altra richiesta al router (per esempio «torna al menu» dalla pausa), il router esegue l'ultima e `RequestedSection` resta impostata: il prossimo livello caricato con un `LevelAttempt` la leggerebbe (con un `PushError` se la sezione non c'è). Durante la dissolvenza il router blocca il mouse, ma non la tastiera. Rimedio possibile fuori dal mio perimetro: azzerare `RequestedSection` nel menu, o farla valere solo per la scena chiesta (servirebbe toccare `Core`/router). Da valutare al passo 4.
3. **Fasce sovrapposte agli angoli**: vince l'ultima `SlipEdge` che gira nel passo. Con le fasce non sovrapposte (come propongo al passo 3) non succede.
4. **`Fail()` non solleva `GameEvents.AlarmRaised`**: l'HUD che mostra «!» all'allarme non lo mostra per una caduta (voluto: «senza il cartello preso», §4.4).
