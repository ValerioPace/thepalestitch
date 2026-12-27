# Briefing M2.18 · passo 1 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.18/gameplay-ia-1` |
| Base | `task/m2.18-topo-di-tetto` a `26f4d1e` |
| Passo dell'ordine | 1 · Tratti nuovi del Topo di Tetto, regole pure, `roofs_trades` |
| Build e test | 0 avvisi · 779 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN — 779 test, 99 controlli, 2 min 08 s; partite di riferimento identiche. Stessa sessione, non un verificatore indipendente |

## Che cosa ho fatto

Sui tetti il Topo di Tetto salta con metà della fatica, riprende fiato prima da fermo e in furtivo, e scivola meno. In strada, in casa e nella trappola il recupero resta quello di `stamina.tres`, uguale per tutti.

| File | Modifica |
|---|---|
| `StaminaRules.cs` | `JumpCost`, `RestGain` |
| `TradeTraitsDef.cs`, `trade_traits.tres` | Tabelle `JumpCostScale` e `RoofRestScale` |
| `PlayerController.cs` | Le applica; «sui tetti» è `JumpEnabled` |
| `RoofScenarios.cs` | `roofs_trades` con i tratti nuovi |
| Guida §18.6, §18.7, §29.2 | Aggiornate |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `trade_traits.tres` | `SlipScale`, Topo di Tetto | 0,75 → 0,6 | Ordine §2 |
| `trade_traits.tres` | `JumpCostScale`, Topo di Tetto | 0,5 (8 → 4 punti) | Ordine §2 |
| `trade_traits.tres` | `RoofRestScale`, Topo di Tetto | 1,285714 (14 → 18 al secondo) | Ordine §2 |

Gli altri tre mestieri hanno 1,0 nelle due tabelle nuove.

## Test e scenari

- `StaminaRulesTests`: costo del salto; recupero scalato solo sui tetti, in strada il numero identico.
- `PlayerDataTests`: i valori dell'ordine per i quattro mestieri; ora controlla anche `StaggerScale` tra le tabelle complete.
- `roofs_trades`: le prove di prima restano. In più il costo del salto, il recupero da fermo, in furtivo e con il salto spento, e le tegole a **0,45 m** dal bordo: con × 0,6 il Topo di Tetto si salva, con × 0,75 cadeva (misurato). Con `--negative` falliscono 13 controlli su 35.

## Righe proposte per il Changelog

### Modificato
- Il Topo di Tetto sui tetti salta con metà della fatica (4 invece di 8), riprende fiato prima da fermo e in furtivo (18 al secondo invece di 14) e scivola meno sulle tegole (× 0,6 invece di × 0,75) (M2.18, D-59, CR-067).

## Dubbi, scelte lasciate aperte, rischi

- Le gambe bloccate da un'azione (*Immobile*) contano come riposo, com'era già: sui tetti anche lì il Topo di Tetto riprende 18 al secondo. Conta per il chiusino di M2.15 solo se quella scena tiene acceso il salto.
