# Briefing M2.16 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-2` |
| Base | `task/m2.16-il-canale` a `974b1fa` |
| Passo dell'ordine | 2 · Rischi, con le indicazioni del PM del 27 dicembre (chi è preso dall'ondata torna al nodo precedente) |
| Build e test | 0 avvisi · 833 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 176 controlli, 2 min 40 s; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Il Canale ora si difende: due fili, l'ondata, gli anelli, un pozzo sotto assi marce, due grate con la ronda.

| File | Modifica |
|---|---|
| `TripWire`, `HoldRing`, `FloodWave`, `MudPit`, `GratePatrol` | Componenti nuovi del kit |
| `rules/CanalRules.cs` | Regole pure, con test |
| `LockInteraction.TearAway` | Chi lavora a una serratura può esserne strappato; il lavoro resta |
| `SoundSynth`, `SoundBoard.Cue`, `canal_sounds.tres` | Rombo dell'acqua, campanella, passi nell'acqua |
| `CanalLevel.cs`, le due scene, `strings.csv` | Cablaggio, resa, tre testi |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `canal.tscn` | Ondata: rombo · piena · spinta · danno | 3 s · 2 s · 5 m/s · 25 | Ordine §3 |
| `canal.tscn` | Ondata: ritorno minimo · distanza dal percorso · barcollamento | 4 m · 3,1 m · 1 s | Miei |
| `canal.tscn` | Pozzo: danno · durata, di cui risalita | 30 · 3 s, 0,6 s | Ordine §3; la risalita è mia |
| `canal.tscn` | Grata con la ronda | 14 s · 3 s · avviso 1 s · raggio 1,5 m | Ordine §3; avviso e raggio miei |
| `canal.tscn` | Anelli | 10, a 4–8 m l'uno dall'altro | Ordine §3 |
| `canal.tscn` | Fili · pozzo · ronda, metri dal chiusino | 20,6 e 46 · 33,6 · 7,1 e 46,4 | Dentro i tratti dell'ordine |

## Test e scenari

Cinque scenari nuovi (`canal_threads`, `canal_flood`, `canal_ring_in_time`, `canal_pit`, `canal_patrols`); con `--negative` falliscono tutti.

- **A6**: 718 punti del canale; dal peggiore un anello si raggiunge in 1,66 s, mezzo secondo per capire compreso, camminando. La piena arriva a 3,0 s.
- Nessun rischio da solo uccide chi è sano: 30 il pozzo, 50 le due ondate insieme.

## Righe proposte per il Changelog

### Aggiunto
- Canale: fili tesi, ondata con anelli a cui aggrapparsi, pozzo sotto assi marce, grate con la ronda (M2.16, CR-065).
- Suoni del Canale: acqua che monta, campanella, passi nell'acqua.

## Dubbi, scelte lasciate aperte, rischi

- **Marciapiede spostato.** Tra H2 e H3 la «sinistra» della tastiera portava dal marciapiede sulle assi. Ho invertito l'alternanza dei lati in tutto il canale: ora spinge verso il muro.
- **A6 ha un'eccezione**: chi fa suonare il filo e poi cade nel pozzo resta bloccato 3 s e l'ondata lo ferisce lì, senza un anello a portata.
- Le assi e i fili non scattano mentre l'acqua trascina: una sola colpa, una sola pena.
- Un ramo o un cunicolo salva dall'ondata quanto un anello. Nessun testo lo dice.
- I suoni sono generati e non ascoltati: nel cloud l'audio è fittizio.
- Il grido dalla grata per ora è solo un testo e un suono: toglierà tempo agli inseguitori dal passo 3.
