# Briefing M2.14 · passi 1b e 1c · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.14/kit-di-livello-1b` (`3d68b58`), `sub/m2.14/kit-di-livello-1c` (contiene 1b) |
| Base | `task/m2.14-frecce-e-inseguitori` a `d44664b` |
| Passo dell'ordine | 1b (assi di legno, committente) e 1c (tegole più ripide verso il bordo, committente) |
| Build e test | 0 avvisi · 730 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN — 730 test, 202 controlli, 2 min 40 s; partite di riferimento identiche |

## Che cosa ho fatto

Le assi hanno la loro zona di legno, che sparisce con l'asse rotta. Le tegole tirano di più vicino al bordo. Tempi, salti e tenuta delle assi invariati.

| File | Modifica |
|---|---|
| `rooftops.tscn` | Zona `Surface` su ogni asse, priorità 1: `Wood` per `CatPlank` e `SoundPlank`, `CreakingWood` per `YieldingPlank` e `RottenPlank`; `RampSeconds` delle 25 fasce sostituito dalle due accelerazioni |
| `BreakablePlank.cs` | Rompendosi spegne la sua `SurfaceZone` |
| `RoofRules.cs`, `SlipEdge.cs` | `SlipAcceleration` e `SlipSpeed`; profondità letta dalla scatola dell'area lungo `Outward`, stato = velocità accumulata, nessuna allocazione per passo |
| `RoofScenarios.cs`, `Scenarios.cs`, test, Guida §23 e §26.19, Architettura §6.6 | Scenario `roofs_planks_are_wood`, test delle due regole e dei tre tempi attesi |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rooftops.tscn` | Superficie delle assi | 1,25 · 1,60 | Ordine §5 bis, passo 1b |
| `rooftops.tscn` | `InnerAcceleration` · `OuterAcceleration` | 1,5 · 5,5 m/s² (prima 3 costanti) | PM, passo 1c |

## Misure

- Da fermo fino al vuoto: 0,883 s dal limite interno, 0,583 s da 0,55 m, 0,383 s da 0,30 m (attesi 0,88 · 0,59 · 0,38).
- `roofs_reference` 10/10 per ogni mestiere; ogni negligente cade; con 0,70 s di ritardo il Topo di Tetto si salva e lo Strangolatore cade.
- Fermo sulle tegole a 0,4 m: il Topo di Tetto cade a 1,05 s, gli altri a 0,97 s.
- La prima esecuzione era rossa: tutti i controlli verdi, ma quattro righe `ERROR` del motore nate da una domanda sbagliata del nuovo scenario (corpi dentro una zona spenta). Corretto lo scenario.

## Righe proposte per il Changelog

### Modificato
- Le assi tra i tetti suonano di legno; quelle che cedono scricchiolano (M2.14).
- Le tegole sono più ripide verso il bordo: perdonano di più all'inizio, meno sul ciglio (M2.14, CR-050).

## Dubbi, scelte lasciate aperte, rischi

La distanza dal bordo si misura in pianta: con falde inclinate la regola resta valida, ma la forma dei tetti è ancora da scegliere.
