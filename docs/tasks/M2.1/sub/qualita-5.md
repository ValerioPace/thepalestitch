# Briefing M2.1 · passo 5 · qualita

| | |
|---|---|
| Branch | `sub/m2.1/qualita-5` |
| Base | `sub/m2.1/resa-grafica-4` (`4383c1a`): gli scenari provano la scena del passo 4 |
| Passo dell'ordine | 5 · Misure: coerenza tratteggio/sensore, tempi di resa, nessun impatto sul prologo |
| Build e test | 0 avvisi · 529 test verdi |
| Verifica | controllo rapido con gli scenari `lookdev` e `kitgen` (esito nel rapporto) |

Eseguito dal Team Leader nel ruolo `qualita`, in un worktree separato da quelli di produzione.

## Che cosa ho fatto

Sette scenari nuovi in `dev/LookdevScenarios.cs`, registrati nel blocco `// M2.1` di `dev/Scenarios.cs`, e la sezione §30.7 della Guida (scenari e comandi per il PC).

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/LookdevScenarios.cs` | Nuovo: 7 scenari |
| `thepalestitch_project/dev/Scenarios.cs` | Blocco `// M2.1` (7 righe) |
| `docs/tech/TECHNICAL_GUIDE.md` §30.7 | Scenari e prove sul PC |

## Numeri introdotti o cambiati

Nessun numero di gioco. Misura: 20 punti (`LookdevPoints`), media su 60 passi, scarto ammesso 0,05 tra sensore e modello dello shader (il sensore misura ogni 3 passi e liscia: insegue la lanterna in movimento di qualche centesimo), tolleranza ai bordi delle fasce ±0,02 (`HatchRules.EdgeBlend`).

## Test e scenari

| Scenario | Esito nel cloud (headless) |
|---|---|
| `lookdev_alley_loads` | 8/8: 24 mesh convertite, 3 lampade su 3, numeri del sensore (0,04; 0,5; 0,5) letti, soglie 0,08/0,30 lette, `Presence` spenta, attori senza ombra |
| `lookdev_hatch_follows_sensor` | 2/2: 0 disaccordi su 140 punti del corpo (6 entro ±0,02 da un bordo), scarto massimo 0,043; fasce nei 20 punti: luce 10, penombra 5, buio 5. Con `--negative` (modello senza ombre) 84 disaccordi: il controllo sa fallire |
| `lookdev_roof_lifts_inside` | 6/6 |
| `lookdev_silhouette_on_player` | 4/4 |
| `kitgen_meshes_match_definitions` | 50/50 |
| `lookdev_hatch_pixels` | Solo nota senza finestra: va lanciato sul PC (A2 con finestra). Un tentativo nel cloud con llvmpipe a 1600 × 900 durava oltre 13 minuti di CPU sulla macchina condivisa con gli altri Team Leader: interrotto |
| `lookdev_frame_time` | Solo nota senza finestra: va lanciato sul PC (A5) |

## Righe proposte per il Changelog

### Aggiunto
- Scenari della scena di lookdev e dei moduli generati (M2.1): coerenza tra tratteggio e sensore in 20 punti, tetto che si scoperchia, sagoma, mesh generate uguali alla rigenerazione; lettura dei pixel e tempo di resa da lanciare con la finestra sul PC.

## Dubbi, scelte lasciate aperte, rischi

- Il controllo A2 senza finestra prova che gli shader ricevono le luci e i numeri giusti e che la loro formula dà la luce del sensore; non prova che il motore disegni le ombre come i raggi del sensore. Quello lo dice solo `lookdev_hatch_pixels` sul PC.
- I due scenari «con finestra» stanno nella lista `All`: senza finestra passano con una nota e nessun controllo.
