# Briefing M2.15 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.15/kit-di-livello-3` |
| Base | `task/m2.15-grondaia-e-chiusino` a `9e91d7a` |
| Passo dell'ordine | 3 · Cablaggio |
| Build e test | 0 avvisi · 792 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 122 controlli, 2 min; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

La fuga si gioca fino al chiusino, ancora senza nemici a terra: grasso, grondaia, mercato, tre secondi di lavoro, fine.

| File | Modifica |
|---|---|
| `RooftopsLevel.cs` | Grasso → grondaia → `gutter` → `drain` → fine; salto spento a terra; obiettivi e suggerimenti |
| `rooftops.tscn` | `Market/Grease`, `Gutter`, `Drain`, `DrainZone`; sezioni `gutter` e `drain` |
| `CameraRig.TurnTo` | La vista gira da sola, con la curva della rotazione manuale (decisione del PM) |
| `strings.csv` | 14 chiavi nuove IT/EN; tolte le due del vecchio finale |
| `MarketScenarios`, `SaveScenarios`, `RoofScenarios` | Tre scenari nuovi; il salvataggio si cancella al chiusino |

- **`Reached`** resta «è arrivato sulla bottega», così il banco di M2.14 non cambia; la fine è `Escaped`, con `Finished` una volta sola.
- **Vista**: da sud-ovest (−45°). Ripartendo da `gutter` e `drain` è già così.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rooftops.tscn` | Grasso · grondaia · chiusino | 0,5 s · 1,07 m/s · 3 s | Ordine §2 |
| `rooftops.tscn` | Scavalcare il bordo | 0,4 s | Mia: si aggiunge ai 4,7 s |
| `rooftops.tscn` | Zona di `drain` | ultimi 5 m, da X = −52 | Mia |
| `RooftopsLevel` | Vista del mercato | −45° | PM: 90° |

## Test e scenari

- `market_descent`: senza grasso rifiuta; 0,5 s per prenderlo; giù in 4,65 s senza essere un caduto; a terra Spazio non fa niente.
- `market_drain`: tre secondi in tutto; lasciato a metà, il lavoro resta.
- `market_resume`: «Riprendi» da `gutter` e da `drain`; ripartenza in 0,77 s simulati dalla sconfitta (contati dal gioco, senza i tempi di caricamento reali).
- Con `--negative` falliscono tutti e tre.

## Righe proposte per il Changelog

### Aggiunto
- Tetti: vaso di grasso, discesa dalla grondaia, chiusino da forzare, punti di controllo `gutter` e `drain`; la fuga finisce al chiusino (M2.15, CR-050).

## Dubbi, scelte lasciate aperte, rischi

- La durata del chiusino non segue il grado di difficoltà: l'ordine dice 3 s e basta (l'imposta dell'abbaino invece lo segue).
