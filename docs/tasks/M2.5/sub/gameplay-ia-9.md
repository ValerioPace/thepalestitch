# Briefing M2.5 · passo 9 (cervello) · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.5/gameplay-ia-9` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `61da649` (passo 8 unito) |
| Passo dell'ordine | Revisione 3, passo 9 · parità tra nascondigli sciolte dal generatore della guardia |
| Build e test | 0 avvisi · 612 test verdi |

Eseguito dal Team Leader A nel ruolo di `gameplay-ia` (strumento Agent non disponibile).

## Che cosa ho fatto

- `ReconRules.HuntCycle(places, from, order, used, tie, random)`: a ogni passo del giro, i nascondigli non visitati entro `tie` metri dal più vicino sono candidati e il generatore ne sceglie uno; un'estrazione per passo, senza allocazioni.
- `ArchetypeDef.HuntTieMetres` (0 = giro fisso, il comportamento di sempre). Gli archetipi esistenti non lo scrivono: il valore 0 si omette, come `LanternRaise` della sentinella, quindi **nessun `.tres` esistente cambia**.
- Archetipo nuovo `trap_watchman.tres`: copia di `watchman.tres` con `HuntTieMetres = 1.5`. Lo usano solo le guardie della trappola (passo 9, parte del kit).
- `WatchBrain.PlanHunt` usa la variante con il caso solo quando l'archetipo la chiede, con `Body.Random`.

Prima avevo messo la tolleranza come export d'istanza del `Watchman`, ma `ArchitectureTests` vieta i numeri fuori dagli archetipi (G4). Per questo vive nell'archetipo, come la revisione ammette («un'opzione dell'archetipo … accesa solo nella trappola»).

## Numeri

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `trap_watchman.tres` | `HuntTieMetres` | 1,5 m | **mio**: la revisione dice «a parità»; con parità esatte (distanze uguali al float) non c'è varietà, quindi serve una tolleranza |

## Test

`ReconRulesTests`, 4 nuovi:
- ogni nascondiglio una volta;
- stesso seme, stesso giro; giri diversi tra semi diversi (almeno 3 su 30);
- mai oltre la tolleranza;
- con tolleranza 0 il giro fisso.

## Righe proposte per il Changelog

### Aggiunto
- Le guardie della trappola scelgono a caso tra i nascondigli quasi alla stessa distanza: ogni tentativo è diverso (M2.5, revisione 3).

## Dubbi

1. La tolleranza di 1,5 m è un numero da approvare.
