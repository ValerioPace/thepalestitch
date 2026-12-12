# Briefing M1.8 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-3` · ultimo commit vedi `git log` del branch |
| Base | task M1.8 a `8a9fe97` |
| Passo dell'ordine | 3 · `AmbientNoiseSource` (la campana), §4.2 |
| Build e test | 0 avvisi · 297 test verdi (nel worktree) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Estratto la campana dell'abbazia da `PrologueLevel.UpdateBell` in un componente riusabile, senza HUD e senza ancora collegarlo al livello (lo fa il passo 6). L'inviluppo è una funzione pura testata. Il livello non è toccato: il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/level_kit/AmbientNoiseSource.cs` (+ `.uid`) | Nuovo nodo `[GlobalClass]`: `Every`, `Seconds`, `FirstAt`, `Rise`, `Fall`; `Ringing`, `SecondsToNext`, evento `RingingChanged(bool)`; avanza in `_Process` |
| `shared/level_kit/rules/BellRules.cs` (+ `.uid`) | Nuovo: `Envelope(t, rise, fall)`, senza Godot (in `StealthRules` non esisteva un inviluppo, solo `MaskedRadius`) |
| `tests/ThePaleStitch.Tests/Tests/LevelKitBellTests.cs` | Nuovo: 6 test |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `AmbientNoiseSource` | `Every` / `Seconds` / `FirstAt` / `Rise` / `Fall` | 32 / 7 / 0,5 / 4 / 3 | Valori di oggi di `PrologueLevel` (`BellEvery`, `BellSeconds`, `0.5f`, `4f`, `3f`): nessun cambio |

## Test e scenari

`LevelKitBellTests`: valore a t=0 e t=1 (0), picco a t=0,5 (1), clamp fuori da [0,1], tratti lineari (t=0,1 → 0,4; t=0,9 → 0,3), uguaglianza esatta con la formula di oggi su una griglia t da -0,10 a 1,10 passo 0,01. Nessuno scenario lanciato (non richiesto).

## Righe proposte per il Changelog

### Aggiunto
- Componente di livello `AmbientNoiseSource` (la campana come sorgente di rumore d'ambiente riusabile) e regola pura `BellRules.Envelope`, con test (CR-014).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **`NoiseBus.Reset()`**: resta al livello (`_Ready` e `_ExitTree`), come oggi. La sorgente non lo chiama. Il livello deve chiamarlo in `_Ready` **prima** che la sorgente parta, o comunque non dopo il primo tocco: con `FirstAt` 0,5 non c'è conflitto, e la sorgente non scrive la maschera prima del primo suono.
- **Fase iniziale**: `_timer = Every * FirstAt` e `_left = 0` in `_Ready` della sorgente (equivale a `_bellTimer = BellEvery * 0.5f`).
- **Vincoli d'ordine per il passo 6** (partite identiche):
  1. Oggi `UpdateBell` gira nel `_Process` del livello **dopo** `UpdateHints` e **prima** di `UpdateLock`, e solo se `!_over` (dopo `_over` la campana si ferma, anche la maschera resta congelata). La sorgente è un nodo figlio con `_Process` proprio: gira dopo il `_Process` del genitore (ordine di albero, figli dopo il padre se la priorità è uguale), quindi dopo `UpdateLock`. Il rumore del grimaldello emesso in `UpdateLock` leggerebbe la maschera del frame precedente invece di quella aggiornata nello stesso frame: differenza di un frame. Se il passo 6 vuole identità esatta, il livello deve pilotare la sorgente a mano (togliere il `_Process` automatico con `SetProcess(false)` e un metodo `Tick(dt)`) oppure il nodo deve stare prima del livello nell'ordine di processo (`ProcessPriority` più bassa). Decisione al TL/passo 6; non l'ho scelta per non cambiare l'API oltre l'ordine.
  2. Il blocco `_over` non si replica da solo: la sorgente va fermata (`SetProcess(false)`) quando il livello finisce.
  3. `Hud.SetBell` oggi è chiamato nello stesso punto della transizione; con l'evento arriva nello stesso `_Process` della sorgente, quindi con lo stesso ordine relativo a `UpdateLock` descritto sopra. `HINT_BELL` copre l'avviso di serratura: un frame di scarto è invisibile ma non identico.
  4. `PlayabilityBench` e scenari leggono `BellRinging`/`SecondsToBell` dal livello: il livello deve inoltrare `Ringing`/`SecondsToNext`.
- Il `.uid` è stato generato con un `--headless --import` di Godot (nessun verify né banco).
