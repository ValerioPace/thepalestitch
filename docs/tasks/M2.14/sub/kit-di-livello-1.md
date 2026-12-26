# Briefing M2.14 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.14/kit-di-livello-1` |
| Base | `task/m2.14-frecce-e-inseguitori` a `ef07612` |
| Passo dell'ordine | 1 · Ripari e terreno |
| Build e test | 0 avvisi · 728 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN — 728 test, 190 controlli, 2 min 35 s; partite di riferimento identiche; `roofs_reference` 10/10 per ogni mestiere |

## Che cosa ho fatto

Colombaia spostata e ridimensionata, terreno del vicolo a nord, superficie «Tegole» sui tetti. Percorso, tegole, assi e salti non toccati.

| File | Modifica |
|---|---|
| `levels/prologue/rooftops.tscn` | `Roofs/Cover/Dovecote` a (−17,6; 6; −20,4), 0,8 × 2 × 2 m; `Roofs/NorthGround` (X −45…39, Z −28…−24); zona `Tiles` sopra 4,2 m |
| `levels/prologue/rooftops_visual.tscn` | Le stesse colombaia e terreno, stessi nomi dei nodi |
| `SurfaceZone.cs`, `strings.csv` (+ `.translation`) | `SurfaceType.Tiles` in coda (indice 7), rumore 1,00, `SURFACE_TILES` |
| `sound_bank.tres` | `step_tiles`, identico a `step_cobble`: il banco dei suoni pretende un passo per ogni superficie |
| Test, `RoofScenarios.cs`, Guida | Superficie in coda, rumore 1,00, chiave del suono; `roofs_reference` controlla che sotto i piedi ci siano tegole |

`NorthGround` è sotto `Roofs` e non dentro `World/Ground`: quel terreno è della strada e un test ne pretende le misure identiche.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rooftops.tscn` | Colombaia | centro (−17,6; −20,4), 0,8 × 2 × 2 m | Ordine §4 |
| `rooftops.tscn` | `NorthGround` | 4 m verso nord | Ordine §4 («almeno 2 m») |
| `SurfaceZone` | `Tiles` | 1,00 | Ordine §5 bis |

## Righe proposte per il Changelog

### Aggiunto
- Superficie «Tegole» sui tetti, con il rumore del selciato (M2.14).

### Modificato
- La colombaia del granaio ripara dall'arciere del vicolo (M2.14, CR-064).

## Dubbi, scelte lasciate aperte, rischi

Anche sulle assi dei tetti l'HUD scrive «Tegole»: dare loro il legno le renderebbe più rumorose (1,25), e l'ordine cambia solo la scritta.
