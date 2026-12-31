# Briefing M2.25 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.25/kit-di-livello-2` |
| Base | `task/m2.25-tetti-e-mercato` a `88fddfa` |
| Passo dell'ordine | Parte 2 · Conseguenze (D-65) |
| Build e test | 0 avvisi · 976 test verdi |
| Verifica | @VERIFICA@ |

**Non va nella milestone finché il committente non conferma le voci qui sotto** (PM, 31 dicembre 2026).

## Da confermare dal committente

| # | Che cosa | Perché | Dove si cambia |
|---|---|---|---|
| 1 | L'arciere sente i rumori da **6 m** in su fatti sul tetto che copre. Corsa e salto sì, passo no | Con l'udito delle guardie non sentirebbe mai niente: dai ripari alla strada ci sono 10–20 m, una corsa arriva a 9 | `arrow.tres`, `HeardRadius` |
| 2 | Nel mercato chi **striscia oltre 8 m** non viene notato | Banchi bassi e luna ovunque: lo vedevano sempre, sparire era impossibile | `pursuit_market.tres`, `CreepingSight` |
| 3 | Topo di Tetto: scivolo **× 0,62** invece di 0,75 | Con le tegole più veloci, a 0,75 perdeva il suo vantaggio | `trade_traits.tres`, `SlipScale` |
| 4 | **Sui tetti non c'è ombra** | Vedi sotto | luci di `rooftops.tscn`, non toccate |

**La 4 è la più importante.** Luce sul petto, un punto ogni 0,7 m sui tetti G1, G2, G3 e G5: in piedi 294 punti, nessuno al buio; accucciati uno solo, su G2. Per G4 la misura cadeva in parte in strada e non vale; altre due prove lì non hanno trovato ombra sul tetto. I ripari fermano le frecce, non nascondono. La regola 1 quindi c'è, ma giocando quasi non si sente. Consiglio di dare ombra ai tetti: rende vera la scelta fra correre e strisciare.

## Che cosa cambia nel gioco

- **Mercato.** Gli uomini corrono all'ultimo punto in cui l'hanno visto o sentito, si fermano 3 s, poi frugano il percorso a 2 m/s, avanti e indietro. Vale solo per `MarketWatch`: tetti, Canale, strada, casa e cortile non lo usano.
- **Tegole.** Fino a 4,2 m/s (3 prima), tiro al bordo 5,8 (5,5 prima).
- **Arcieri.** Mira a orecchio con errore fino a 0,8 m; a vista 0,15.

## Misure

**Quanto vale il silenzio nel mercato** (tempo fino alla cattura, dallo stesso punto):

| Dove | Con rumore | In silenzio | Guadagno | Guadagno senza la scelta 2 |
|---|---|---|---|---|
| Prima corsia | 6,0 s | 9,7 s | 3,7 s | 0 |
| Seconda | 7,2 s | 12,4 s | 5,3 s | 0 |
| Terza | 8,7 s | 13,4 s | 4,7 s | 0 |
| Ultima | 10,3 s | 17,9 s | 7,6 s | 0 |

**Banco del mercato, 50 semi, con e senza la scelta 2:** identico riga per riga. Nessun giocatore del banco striscia, quindi il banco non la prova: la prova è la tabella qui sopra.

**Tegole**, sei punti di partenza per mestiere, fra 5 e 30 cm dentro la fascia:

| | Torna al passo, dalla metà esterna | Corre entro 0,4 s | Salta entro 0,4 s |
|---|---|---|---|
| Tagliaborse, Strangolatore, Avvelenatore | cade 6 su 6 | salvo 6 su 6 | salvo 6 su 6 |
| Topo di Tetto | salvo 6 su 6 | salvo 6 su 6 | salvo 6 su 6 |

Chi parte già oltre i 30 cm e torna subito al passo può salvarsi: la pendenza non ha ancora preso velocità.

## Banchi

@BANCHI@

## Righe proposte per il Changelog

### Modificato
- CR-072 (parte 2, D-65): il rumore dà la direzione agli arcieri; nel mercato chi sparisce in silenzio si può seminare; le tegole scivolano più forte.

## Dubbi e rischi

- **Frugano le corsie** vuol dire avanti e indietro lungo il percorso scritto: non girano dietro i banchi.
- Gli arcieri del mercato usano la stessa regola del rumore, ma lì quasi tutto è in luce.
