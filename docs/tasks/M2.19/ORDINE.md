# Ordine di lavoro M2.19 · La paratoia e il rebus

| | |
|---|---|
| Stato | **Pronto**: parte quando M2.16 è chiuso |
| Milestone | M2 · Il prologo completo |
| Voci | CR-065 |
| Decisioni | D-60, D-61; D-09, D-54, D-56, D-59 |
| Branch | `task/m2.19-la-paratoia` |
| Corsia | Livelli · Team Leader B |
| Stima | 1½ giornate |

Riferimento: [Design n. 9](../../design/09-fogne-e-fiume.md) §5.

## 1. Obiettivo

Sostituire la serratura provvisoria della paratoia con quattro toppe. La soluzione si impara **guardando l'acqua** lungo la strada, mai da un suggerimento.

## 2. Contenuto

- **Quattro toppe**, da sinistra: pesce, campana, benda, candela. Ordine giusto: **candela, pesce, benda**. La campana è falsa.
- Incisione sopra: «L'acqua ricorda chi ha servito.» / “Water remembers whom it served.”
- Prima persona, come le altre serrature. Sinistra e destra scelgono la toppa; l'azione tenuta lavora; indietro si esce. Il lavoro dura quanto la serratura del personaggio **diviso tre** per ciascuna toppa.
- Componente nuovo del kit, `WardedLock`: ordine, segni e toppa falsa sono **dati**. Regole pure con test. `LockInteraction` resta com'è.

| Mossa | Effetto |
|---|---|
| Giusta, al momento giusto | Scatto sordo; resta aperta, anche uscendo |
| Giusta, fuori ordine | Si richiude tutto; rumore di 6 m |
| Campana | Rintocco di 12 m e un'ondata |

- Il momento dello sbaglio è alla **fine** del lavoro su quella toppa: provare a caso costa tempo.
- Aperta la terza toppa, il cancello si alza e parte ciò che viene dopo: finale provvisorio, poi M2.21.
- Dalla paratoia si può sempre tornare indietro a guardare i segni.

## 3. Passi

1. `kit-di-livello`: regole, componente, test. 2. `kit-di-livello`: paratoia nel Canale, testi, immagini del gioco vero. 3. `qualita`: banco e verifica.

## 4. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; partite esistenti identiche; quelle del Canale cambiano solo dalla paratoia in poi |
| A2 | Chi conosce l'ordine apre prima che arrivino gli inseguitori, ≥ 95 %, per ogni mestiere |
| A3 | Chi prova a caso riesce ≤ 25 % prima di essere raggiunto |
| A4 | I quattro segni si distinguono nelle immagini a 1280 × 720, anche in scala di grigi |
| A5 | Canale intero: riferimento ≥ 80 %, chi corre dritto ≤ 10 % |

Delega sui numeri ±30 %, con prima e dopo nel rapporto.
