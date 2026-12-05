# Briefing M1.6 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.6/gameplay-ia-2` |
| Base | `76dd125` (punta di `sub/m1.6/qualita-1`) |
| Passo dell'ordine | 4.2 · FIX-013, seconda parte |
| Build e test | 0 avvisi · 127 test verdi (nel worktree) |
| Verifica di `qualita` | da eseguire; l'effetto isolato sul banco a 50 semi lo misura `qualita` |

## Che cosa ho fatto

`RetargetDistance` del guardiano passa da 0 a 0,5 m: la locomozione ricalcola il percorso solo se il bersaglio si è spostato di oltre mezzo metro. Nient'altro è cambiato.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/actors/archetypes/watchman.tres` | `RetargetDistance = 0.0` → `0.5` (una riga) |
| `tests/ThePaleStitch.Tests/Tests/ArchetypeTests.cs` | atteso 0,5 invece di 0,0 |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `watchman.tres` | `RetargetDistance` | 0,5 (era 0,0) | Ordine §4.2, FIX-013; il campo ammette 0–5 m |

## Test e scenari

`ArchetypeTests` aggiornato a 0,5. Il banco e le partite di riferimento non sono stati lanciati: l'effetto isolato di FIX-013 lo misura `qualita`. Atteso (ordine): pochi semi cambiano storia, nessuna differenza statistica.

## Effetto isolato (misurato da qualita)

Misura di `qualita` sul banco a 50 semi (ordine §4.2, criterio A12), verify verde: 127 test, 89 controlli, 0 ERROR/WARNING.

| Scenario | Esito |
|---|---|
| Riferimento | 46/50 (92 %), 55,4 s; identico seme per seme al passo 1 (tutti i 50) |
| Negligenti fermo in strada | 0/50, identico seme per seme |
| Negligenti dritto alla porta | 0/50, identico seme per seme |
| Sotto la torcia | 0/50; 6 semi su 50 (56433, 214813, 238570, 270246, 309841, 325679) cambiano solo la posizione della guardia alla cattura di circa 0,1 m (Z 0,8 → 0,9 ecc.); esito, tempo e causa invariati |

Nessuna differenza statistica, come atteso.

## Righe proposte per il Changelog

### Aggiunto
-

### Modificato
-

### Corretto
- FIX-013: il guardiano ricalcola il percorso solo se il bersaglio si sposta di oltre 0,5 m (`RetargetDistance` 0 → 0,5), evitando ricalcoli a ogni tick.

## Dubbi, scelte lasciate aperte, rischi

Nessuno. Le partite di riferimento potrebbero cambiare per pochi semi (atteso).
