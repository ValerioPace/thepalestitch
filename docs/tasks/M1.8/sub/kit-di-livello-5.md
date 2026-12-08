# Briefing M1.8 · passo 5 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-5` · ultimo commit: vedi rapporto del Team Leader |
| Base | `task/m1.8-kit-di-livello` · `8a9fe97` |
| Passo dell'ordine | 5 · `LockInteraction` e `ILockpicker` (§4.4) |
| Build e test | 0 avvisi · 302 test verdi (nel worktree; 291 + 11 nuovi) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

La serratura del prologo diventa un componente del kit, `LockInteraction`, che parla con chi scassina attraverso `ILockpicker`. L'aritmetica (progresso, battito del rumore) è una regola pura testata. Il componente non è ancora cablato: il prologo non cambia finché il passo 6 non lo usa.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/level_kit/ILockpicker.cs` (+ `.uid`) | Nuovo. Interfaccia: `LockpickSeconds`, `NoiseMultiplier`, `GlobalPosition`, `NoiseSource` (il nodo passato a `NoiseBus.Emit`) |
| `thepalestitch_project/shared/level_kit/LockInteraction.cs` (+ `.uid`) | Nuovo. `[GlobalClass]`, **estende** `Interactable`; `[Export] NoiseRadius = 2.2`, `[Export] NoiseEvery = 0.6`; eventi C# `Started`, `Progress(float)`, `Cancelled`, `Opened`; metodi `Begin(ILockpicker)`, `Stop()`; proprietà `Picking`, `IsOpen`, `Fraction`. Avanza in `_Process` |
| `thepalestitch_project/shared/level_kit/rules/LockRules.cs` (+ `.uid`) | Nuovo, senza Godot: `Advance`, `IsOpen`, `ScrapeDue`, `ScrapeRadius`, `FirstScrapeTimer = 0` |
| `tests/ThePaleStitch.Tests/Tests/LevelKitLockTests.cs` | Nuovo, 7 test (11 casi) |
| `thepalestitch_project/shared/player/PlayerController.cs` | Eccezione fuori corsia assegnata dal PM (§5), righe sotto |

### Righe toccate in `PlayerController.cs` (l'unica eccezione fuori corsia)

```diff
-public partial class PlayerController : CharacterBody3D, IPerceivable, ISurfaceWalker
+public partial class PlayerController : CharacterBody3D, IPerceivable, ISurfaceWalker, ILockpicker
```
```diff
     public CharacterProfile Profile { get; private set; }
+
+    // ILockpicker (CR-014): the lock reads the profile of the character, as the prologue did.
+    float ILockpicker.LockpickSeconds => Profile.LockpickSeconds;
+    float ILockpicker.NoiseMultiplier => Profile.NoiseMultiplier;
+    Node3D ILockpicker.NoiseSource => this;
+
```

Perché tre implementazioni esplicite: `LockpickSeconds` e `NoiseMultiplier` oggi stanno in `Profile`, non sul giocatore; `NoiseSource` è il giocatore stesso. `GlobalPosition` coincide con quella di `Node3D` e non serve una riga. Sono esplicite (non pubbliche) per non aggiungere membri visibili al giocatore. Nessuna riga che cambi il comportamento.

### Stato `Busy` e input bloccato

Verificato nel codice: **la serratura non imposta `Busy`**. `Stance.Busy` deriva da `InputLocked`, e `InputLocked` lo imposta `CameraRig.EnterFirstPerson` (e lo toglie `ExitFirstPerson`); il livello lo forza a `true` solo all'allarme. Quindi `ILockpicker` non ha membri per l'input: il blocco resta della camera, comandata dal livello (S5). Conseguenza per `KitSmoke` (passo 6, senza script di livello): senza camera in prima persona il giocatore **non** è in `Busy` mentre scassina. Per lo scenario `kit_works_without_a_level_script` non serve; se servisse, è una scelta da fare (vedi dubbi).

### Estende, non compone

`LockInteraction : Interactable` perché:
- il nodo `MerchantDoor` resta un `Interactable`: `dev/` fa `GetNode<Interactable>("MerchantDoor").Interact(player)` e il `PlayerController` trova la porta con `area is Interactable { Enabled: true }`; con un sottotipo entrambi continuano a funzionare senza modifiche;
- nel passo 6 basta cambiare lo script del nodo `MerchantDoor` (stesse proprietà `PromptKey`, `LookTargetPath`, `Enabled`, stesso layer), senza nodi nuovi né collegamenti;
- `LookTarget` (dove guarda la prima persona) è già lì e il livello lo legge come oggi.

Il componente si iscrive al proprio segnale `Interacted` in `_EnterTree` (disiscrizione in `_ExitTree`) e chiama `Begin(who as ILockpicker)`: una scena senza script di livello si apre da sola.

## Sequenza di oggi e del componente, affiancate

| Momento | Oggi (`PrologueLevel`) | Componente (`LockInteraction`) |
|---|---|---|
| Uso della porta | `OnDoorUsed(who)`: `if (_picking \|\| _over) return; _picking = true; _pickNoise = 0f;` poi camera, HUD (`SetProgress(_pickProgress)`). Usa sempre `_player`, ignora `who` | `OnInteracted(who)` → `Begin(picker)`: `if (Picking \|\| IsOpen \|\| _stopped \|\| picker == null) return; _picker = picker; Picking = true; _scrapeTimer = FirstScrapeTimer (0); Started?.Invoke();`. `who` è il giocatore in tutti i chiamanti (giocatore, `dev/`) |
| Progresso a ogni tentativo | `_pickProgress` **non** si azzera: riprendere continua il lavoro | `Fraction` non si azzera, idem |
| Ogni frame, in `_Process` | `if (_over) return;` → suggerimenti → **campana** → `if (_picking) UpdateLock(dt)` | `if (!Picking) return;` (la campana è un altro nodo: vedi cablaggio) |
| 1. Annullamento | `if (JustPressed(move_back)) { _picking = false; camera esce; HUD; return; }` | `if (JustPressed(MoveBack)) { Picking = false; Cancelled?.Invoke(); return; }` |
| 2. Tasto non tenuto | `if (!Pressed(interact)) return;` | identico |
| 3. Progresso | `_pickProgress += dt / _player.Profile.LockpickSeconds; _hud.SetProgress(_pickProgress);` | `Fraction = LockRules.Advance(Fraction, dt, _picker.LockpickSeconds)` (stessa espressione `progress + dt / seconds`); `Progress?.Invoke(Fraction)` |
| 4. Rumore | `_pickNoise -= dt; if (_pickNoise <= 0f) { _pickNoise = LockNoiseEvery; NoiseBus.Emit(_player.GlobalPosition, LockNoiseRadius * _player.Profile.NoiseMultiplier, NoiseKind.Tool, _player); }` | `if (LockRules.ScrapeDue(ref _scrapeTimer, dt, NoiseEvery)) NoiseBus.Emit(_picker.GlobalPosition, LockRules.ScrapeRadius(NoiseRadius, _picker.NoiseMultiplier), NoiseKind.Tool, _picker.NoiseSource);` (stesse operazioni, stesso ordine) |
| Primo rumore | al primo frame con il tasto tenuto (timer da 0) | identico (`FirstScrapeTimer = 0`) |
| 5. Apertura | `if (_pickProgress >= 1f) Finish();` → `DoorOpened = true; _over = true; _picking = false; _door.Enabled = false; NoiseBus.AmbientMask = 0f;` HUD, banner, `After(7)` | `if (LockRules.IsOpen(Fraction)) Open();` → `IsOpen = true; Picking = false; Enabled = false; Opened?.Invoke();` (il resto lo fa il livello nell'handler, nello stesso frame) |
| Allarme | `OnAlarm`: `_over = true; _picking = false;` camera esce, `InputLocked = true`, maschera 0, HUD | il livello chiama `Stop()`: `Picking = false`, nuovi `Begin` rifiutati, **nessun evento** (niente `Cancelled`, che riporterebbe l'obiettivo a «raggiungi») |

I test `Progress_is_bitwise_the_old_expression` e `Scrapes_follow_the_old_beat` confrontano bit per bit, per 1000 e 2000 frame a 144 Hz, il vecchio codice copiato nel test con la regola.

## Istruzioni per il cablaggio (passo 6)

1. **Script del nodo.** `MerchantDoor` passa da `Interactable.cs` a `LockInteraction.cs`; restano `PromptKey`, `LookTargetPath`, `Enabled`, layer, forma. `NoiseRadius` 2,2 e `NoiseEvery` 0,6 sono i default: nella scena non serve scriverli (o si scrivono uguali). Le proprietà `LockNoiseRadius`/`LockNoiseEvery` del livello si tolgono (`dev/` non le usa, briefing `qualita-1`).
2. **Chi chiama `Begin`.** Nessuno nel livello: lo chiama il componente dal proprio `Interacted` (giocatore con il tasto, `dev/` con `Interact(player)`). Il livello **smette** di iscriversi a `_door.Interacted` (altrimenti la logica della serratura girerebbe due volte: nel livello e nel componente).
3. **`Started` → livello:** `_rig.EnterFirstPerson(_door.LookTarget, scripted: true)` (è questo che blocca l'input e mette il giocatore in `Busy`), `SetObjective("PROLOGUE_OBJ_PICK")`, `SetContextHint("HINT_LOCKPICK")`, `SetProgress(_lock.Fraction)`. Stesso ordine di oggi.
4. **`Progress(f)` → `_hud.SetProgress(f)`.**
5. **`Cancelled` → livello:** `_rig.ExitFirstPerson()`, `SetProgress(-1)`, `SetContextHint("")`, `SetObjective("PROLOGUE_OBJ_REACH")`.
6. **`Opened` → livello:** quello che oggi fa `Finish` tranne `_picking` e `Enabled`: `DoorOpened = true` (o `DoorOpened => _lock.IsOpen`), `_over = true`, ferma la campana e `NoiseBus.AmbientMask = 0f`, HUD, banner, `After(7, GoHome)`.
7. **Allarme (`OnAlarm`, stesso nome e firma):** `_lock.Stop()` al posto di `_picking = false`; il resto invariato.
8. **Ordine nel frame — essenziale per le partite identiche.** Oggi, in uno stesso `_Process`, la **campana aggiorna `NoiseBus.AmbientMask` prima** che la serratura emetta il rumore. Con due componenti, l'ordine è quello dell'albero (a pari `process_priority`): il nodo `Bell` deve stare **prima** di `MerchantDoor` nell'albero, oppure avere `process_priority` minore. Altrimenti il rumore della serratura usa la maschera del frame precedente e una partita in cui scassina mentre la campana suona cambia.
9. **Suggerimenti sospesi durante la serratura.** Oggi `UpdateHints` non avanza mentre `_picking`: se i `TutorialTrigger` del passo 4 non hanno un modo per tacere, il livello può filtrare con `_lock.Picking`. Non tocca le partite (i suggerimenti non toccano il gioco, §4.3), ma cambia ciò che si vede.
10. **Campana dopo la fine.** Oggi `_over` ferma anche la campana (nessun `UpdateBell` dopo apertura o allarme). Il componente del passo 3 va fermato dal livello in `Opened` e in `OnAlarm`, oppure la sua ripresa va giudicata irrilevante (dopo la fine il gioco non conta più rumori utili, ma `AmbientMask` tornerebbe > 0 durante il banner).

### Controlli che richiedono Godot (per lo scenario del passo 6)

- `Interact(player)` sulla porta emette `Started` una volta; un secondo `Interact` durante il tentativo non lo riemette.
- Con `interact` tenuto: un rumore `Tool` subito, poi uno ogni 0,6 s (87 frame a 144 Hz), di raggio 2,2 × `NoiseMultiplier` (mascherato dalla campana), sorgente il giocatore, posizione del giocatore.
- `move_back` premuto: `Cancelled`, nessun rumore in quel frame, `Fraction` conservata; un nuovo `Interact` riprende da lì.
- A `Fraction ≥ 1`: `Opened` una volta, `Enabled` falso, nessun altro evento.
- Dopo `Stop()`: `Interact` non fa nulla, nessun evento.
- `sneak_is_a_toggle` (Busy alla serratura, ritorno a `Sneak`) e `lock_hint_survives_bell` restano verdi: dipendono dal cablaggio del punto 3 e 5.
- Partite di riferimento identiche (A2): dipendono soprattutto dal punto 8.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `LockInteraction` | `NoiseRadius` | 2,2 m | `PrologueLevel.LockNoiseRadius` di oggi |
| `LockInteraction` | `NoiseEvery` | 0,6 s | `PrologueLevel.LockNoiseEvery` di oggi |
| `LockRules` | `FirstScrapeTimer` | 0 | `_pickNoise = 0f` di oggi (primo rumore immediato) |

Nessun numero di gioco cambiato.

## Test e scenari

`LevelKitLockTests` (7 test, 11 casi): progresso come `dt / LockpickSeconds`; identità bit per bit con l'espressione di oggi su 1000 frame; apertura a 1; primo rumore immediato; battito identico al ciclo di oggi su 2000 frame a 144 Hz (23 rumori); nessun rumore prima dello scadere; raggio × fattore. `ArchitectureTests` verdi (`LevelKit` non usa `Player` né `Actors`). Nessuno scenario nuovo (il componente non è ancora in scena).

Build: `dotnet build "thepalestitch_project/The Pale Stitch.csproj" -warnaserror` 0 avvisi, 0 errori. Test: 302 passati, 0 falliti.

## Righe proposte per il Changelog

### Aggiunto
- Componente di livello `LockInteraction`: serratura riusabile con progresso, rumore degli attrezzi ogni 0,6 s e annullamento, configurabile nell'Inspector; chi scassina è visto attraverso `ILockpicker` (CR-014, M1.8).

### Modificato
- Il giocatore dichiara `ILockpicker`, senza cambiare comportamento (CR-014, M1.8).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Ordine del frame campana → serratura** (punto 8 del cablaggio): è l'unico rischio concreto per le partite identiche; va sistemato nel passo 6 con l'ordine dei nodi o `process_priority`.
- **`Busy` senza camera.** In `KitSmoke` (nessuno script di livello, nessuna prima persona) il giocatore non va in `Busy` scassinando. Se l'ordine vuole che il kit lo faccia da sé, serve un membro di input in `ILockpicker` (es. `InputLocked`) e una decisione su chi lo possiede tra camera e serratura: non l'ho aggiunto perché oggi non lo fa la serratura.
- **`Stop()` definitivo.** Dopo `Stop()` la serratura rifiuta nuovi tentativi (come `_over` oggi). Per livelli futuri con più tentativi servirebbe un modo per riattivarla: non serve ora.
- **I `.uid`** dei tre file nuovi li ho scritti a mano nel formato di Godot (`uid://` + 13 caratteri) per non lanciare un'importazione sul PC condiviso; la prima importazione li adotta così come sono.
- Il componente legge `LockpickSeconds` e `NoiseMultiplier` a ogni frame, come oggi (sono proprietà calcolate del profilo); nessuna allocazione per tick (eventi `Action` e chiamate d'interfaccia).
