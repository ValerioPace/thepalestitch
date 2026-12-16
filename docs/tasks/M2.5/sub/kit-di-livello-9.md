# Briefing M2.5 · passo 9 (ingresso) · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-9` · ultimo commit: vedi il branch |
| Base | `sub/m2.5/gameplay-ia-9` a `946920e` |
| Passo dell'ordine | Revisione 3, passo 9 · ritardo d'ingresso per guardia dal seme; guardie della trappola sull'archetipo `trap_watchman.tres` |
| Build e test | 0 avvisi · 617 test verdi |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile).

## Che cosa ho fatto

| File | Modifica |
|---|---|
| `shared/level_kit/TimedArrival.cs` | `[Export] StaggerMax`: ogni figlio della scena degli arrivi entra 0–`StaggerMax` s dopo l'arrivo, con il ritardo da `RunSeed.For(nome + ".Entry")`, un generatore suo, così la sequenza di `Actor.Random` della guardia non cambia; evento `Entered(nodo)`; i figli in attesa senza `Owner` (niente avvisi) e liberati con il nodo se l'attesa finisce prima |
| `shared/level_kit/rules/ArrivalRules.cs` | `Stagger(unit, max)` |
| `levels/prologue/thepalestitch_prologue.tscn` | `Trap/Arrival.StaggerMax = 3.0` |
| `levels/prologue/trap_guards.tscn` | archetipo `trap_watchman.tres` (parità della caccia dal caso, passo 9 cervello) |
| `dev/TrapScenarios.cs`, `dev/Scenarios.cs` | scenario `trap_varies_with_the_seed`; attese degli scenari adeguate all'ingresso scaglionato (`Entered` per il negativo delle grida) |
| `LevelKitArrivalTests` | `Stagger` (5 casi) |
| Guida §26.16 | ingressi scaglionati |

## Numeri

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `Trap/Arrival` | `StaggerMax` | 3 s | revisione 3 |

## Varietà (prova della revisione 3)

`trap_varies_with_the_seed --runs=50` (Linux, *normale*): **50 storie distinte su 50 semi**, contando gli ingressi di ciascuna guardia, il momento in cui una lanterna sale oltre 2,5 m e i primi tre nascondigli di ciascuna. La lanterna sale da 2,0 a 13,5 s dopo l'arrivo (distribuzione nel rapporto). Con `--negative` (ingressi e parità spenti) restano 2 storie distinte su 10, dovute agli sguardi casuali che esistevano già: rosso, come deve.

## Righe proposte per il Changelog

### Aggiunto
- Nella trappola ogni guardia entra con un ritardo suo (0–3 s) e sceglie a caso tra i nascondigli quasi equidistanti: ogni tentativo è diverso (M2.5, revisione 3).
