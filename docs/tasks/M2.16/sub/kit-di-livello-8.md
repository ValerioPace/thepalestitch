# Briefing M2.16 · revisione 4, consegna 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-8` |
| Base | `task/m2.16-il-canale` (`2e36ef2`, consegna 2) |
| Passo dell'ordine | Revisione 4 (D-66), §4 e §1: l'acqua e la tana |
| Build e test | 0 avvisi · 964 test verdi (tolti quelli di trasporto, pozzo e lanterna, che non esistono più) |
| Verifica di `qualita` | QUICK: GREEN (7 min), partite di riferimento identiche, con gli scenari `canal`, `save`, `rats`, `staff`, `melee`, `drain` |

## Che cosa ho fatto

L'acqua uccide: dopo campanella, silenzio e rombo un fronte corre a valle e chi non si tiene annega. All'anello si resiste a fiato. I ratti attirati nell'acqua muoiono; quando uno di loro tira il filo gli altri scappano.

| File | Modifica |
|---|---|
| `shared/level_kit/FloodWave.cs`, `rules/CanalRules.cs` | Il fronte che corre; niente più trasporto |
| `shared/render/flood.gdshader` | Il corpo dell'acqua, con la schiuma sul fronte |
| `shared/level_kit/HoldRing.cs`, `shared/player/PlayerController.cs` | La mano che si apre; il fiato sott'acqua |
| `shared/level_kit/rats/` | La fuga dall'acqua; chi dorme ha solo orecchie e baffi |
| `levels/prologue/CanalLevel.cs`, `canal.tscn` | Annegamento, tana lungo il lato sud, punti di fuga |
| `MudPit.cs`, `GratePatrol.cs`, `dev/CanalBench.cs` | Tolti: la pianta nuova non li usa. Il banco si riscrive nella consegna 4 |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `canal.tscn` | `SilentSeconds` · `SurgeSeconds` | 1 · 3 s | Revisione 4 §4 |
| `canal.tscn` | `RumbleSeconds` | 3 s (branco), **2,4 s** (tana) | Revisione 4 §4, tana −20 % dentro la delega |
| `canal.tscn` | `FrontSpeed` | 14 m/s | Mia scelta |
| `CanalLevel` | `BreathPerSecond` | 20 | Revisione 4 §4 |

## Test e scenari

- Nuovi sulla pianta nuova: `canal_threads`, `canal_flood`, `canal_ring_in_time`, `canal_watch`, `canal_den`.
- Da ogni filo c'è un anello in tempo camminando, da entrambi i lati. Il più lontano, F, si raggiunge in **3,2 s**, non nei 3 dell'ordine; l'acqua lì arriva dopo.
- `canal_den`, 30 semi, giocatore automatico: tana in furtivo 30 su 30 (R4 ≥ 75 %, raggiunto); tana affogata al filo 30 su 30 con 61 di salute in media (R4 ≥ 65 %, raggiunto); branco affogato 30 su 30 (**R8 chiede 45–70 %: non raggiunto, troppo facile**).

## Righe proposte per il Changelog

### Modificato
- **L'ondata del Canale** (M2.16, D-66) annega chi non si tiene, e all'anello si resiste solo finché c'è fiato. I ratti si possono attirare nell'acqua.

## Dubbi, scelte lasciate aperte, rischi

- **R8 è troppo facile** e la trappola della tana lascia molta salute: si tarano nella consegna 4.
- La formula dell'altezza dell'acqua sta in due posti, `CanalRules.Height` e lo shader: chi cambia l'una cambi l'altra.
