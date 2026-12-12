# Briefing M1.8 · passo 4 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-4` |
| Base | `8a9fe97` (punta del task) |
| Passo dell'ordine | 4 · `TutorialTrigger` e `ObjectiveTracker` |
| Build e test | 0 avvisi · 298 test verdi (nel worktree, `ArchitectureTests` inclusi) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Due componenti nuovi nel kit, non ancora usati dal livello (lo fa il passo 6), più le regole pure e i loro test. Nessun cambio di gioco.

| File | Modifica |
|---|---|
| `shared/level_kit/TutorialTrigger.cs` (+`.uid`) | `Area3D` `[GlobalClass]`: layer `Interactables`, maschera `Player` (da `PhysicsLayers`, impostati in `_EnterTree`). Conta i corpi dentro con `BodyEntered/Exited` (nessuna allocazione) e in `_PhysicsProcess` chiede a `TutorialRules` se mostrare. Evento `Triggered(string key, float seconds)`; `Paused`, `Shown`; statico `SetPaused(Node container, bool)` per sospendere i figli di un nodo. |
| `shared/level_kit/ObjectiveTracker.cs` (+`.uid`) | `Node` `[GlobalClass]`: `InitialKey`, `Current`, `Set(string)`, evento `Changed(string)` (solo se la chiave cambia). `_Ready` applica `InitialKey`. |
| `shared/level_kit/rules/TutorialRules.cs` (+`.uid`) | Pura: `ShouldShow(shown, paused, occupied, clock, notBefore)`, `SafeSeconds`, `Leave`. |
| `tests/.../LevelKitTutorialTests.cs` | 7 test sulle regole pure. |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `TutorialTrigger` | `Seconds` | 8 | `_hud.Notify(key, 8f)` di oggi |
| `TutorialTrigger` | `NotBefore` | 1 | `_clock < 1.0f` di oggi |

## Come il passo 6 deve configurarli

- Nodo `Tutorial` con sei `TutorialTrigger` figli diretti, ciascuno con `CollisionShape3D` a scatola che attraversa la strada da muro a parapetto, con il bordo ovest alla X della soglia. Poiché oggi la condizione è `X >= soglia` (resta vera andando a est), l'area deve **estendersi a est** fino alla soglia successiva (o oltre): così il trigger scatta anche se il giocatore era già dentro allo scadere di `NotBefore` o se salta un'area. Il trigger interroga la presenza ogni passo fisico, non solo all'ingresso.
- Soglie di oggi (X, chiave), in ordine:

| X | Chiave |
|---|---|
| -100 | `HINT_MOVE` |
| -16 | `HINT_LIGHT` |
| -13 | `HINT_SURFACE` |
| -8 | `HINT_WATCH` |
| -2 | `HINT_LOOK` |
| 15 | `HINT_DOOR` |

  `HINT_MOVE` (-100) è l'area dello spawn: deve contenere il punto di partenza del giocatore, così compare a 1 s come oggi.
- Il livello collega ogni `Triggered` a `_hud.Notify(key, seconds)`.
- Sospensione durante lo scasso: il livello chiama `TutorialTrigger.SetPaused(tutorialNode, true)` all'inizio dello scasso e `false` alla fine/annullamento (oggi `_picking` blocca `UpdateHints`).
- Obiettivo: `ObjectiveTracker` con `InitialKey = "PROLOGUE_OBJ_REACH"`; il livello collega `Changed` a `_hud.SetObjective`; `Set("PROLOGUE_OBJ_PICK")` all'inizio dello scasso, `Set("PROLOGUE_OBJ_REACH")` all'annullamento. Attenzione: in `_Ready` del tracker `Changed` scatta prima che il livello si sia iscritto se il tracker è antecedente nell'albero; il livello deve quindi iscriversi e poi chiamare `_hud.SetObjective(tracker.Current)` una volta.

## Differenza voluta rispetto a oggi

La sequenza stretta `_hintIndex` (il suggerimento N+1 solo dopo il N) non è riprodotta: ogni trigger è indipendente e scatta una volta. Il risultato è lo stesso se le aree sono disposte come sopra (si attraversano in ordine da ovest a est); se due aree si sovrappongono e scattano nello stesso passo, l'HUD mostra l'ultima notificata, mentre oggi ne usciva una per fotogramma. Non succede con le soglie di oggi, distanti almeno 3 m, tranne al via, dove solo la prima contiene lo spawn. Inoltre il tempo di `NotBefore` ora corre in `_PhysicsProcess` (G8) e non in `_Process`: l'istante del primo suggerimento può spostarsi di un fotogramma.

## Test e scenari

- Unit test: ritardo, una sola volta, presenza, pausa, secondi negativi, conteggio corpi.
- Da verificare con Godot (scenario del passo 6): che il layer/maschera vengano applicati e che il giocatore (CharacterBody3D su layer Player) faccia scattare `BodyEntered`; che i sei suggerimenti compaiano nell'ordine e agli stessi X di oggi; che durante lo scasso non compaiano; che l'obiettivo passi REACH -> PICK -> REACH.

## Righe proposte per il Changelog

### Aggiunto
- Componenti di livello `TutorialTrigger` e `ObjectiveTracker`, con regole pure testate (CR-014).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Gli `.uid` li ho scritti a mano con identificatori casuali: Godot può rigenerarli alla prima importazione (da ricommittare se cambiano).
- `TutorialTrigger` imposta layer e maschera nel codice (`_EnterTree`), non nella scena; i test di scena su layer e maschere non li vedono finché il passo 6 non ha i nodi: valutare se scriverli anche nel `.tscn`.
