# Rapporto M2.15 · Grasso, grondaia, mercato, chiusino

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 27 dicembre 2026, con le decisioni del PM dello stesso giorno (§6) |
| Branch del rapporto | `sub/m2.15/team-leader` |
| Base | `task/m2.15-grondaia-e-chiusino` a `26f4d1e` |
| Inizio · fine | 2026-12-27 07:59 · circa 12:30 UTC (cloud, Linux), con tre interruzioni della sessione; l'ultima, per il limite d'uso, a rapporto scritto: lo ha pubblicato il PM |
| Esito del verify | Verify completo **verde** su `f42ff90`: 801 test, 137 scenari, 0 controlli falliti. Eseguito a blocchi (§6). `verify.ps1` su Windows non eseguito |

## 1. In breve

La fuga arriva fino in fondo: grasso sulla bottega, discesa lenta tra due frecce, sosta all'angolo, corsa tra i banchi, tre secondi sul chiusino. Chi si ferma e guarda i segni si salva; chi corre dritto o resta allo scoperto muore quasi sempre. Tutto è misurato con un giocatore automatico: la difficoltà per una persona la dirà il playtest.

![Bottega e grondaia](immagini/bottega-e-grondaia.jpg)

![Banchi delle Erbe](immagini/mercato.jpg)

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing | Verifica | Merge nel task |
|---|---|---|---|---|
| 1 | `sub/m2.15/kit-di-livello-1` | [kit-di-livello-1](sub/kit-di-livello-1.md) | QUICK GREEN, 776 test, 266 controlli | `77863e6` |
| 2 | `sub/m2.15/kit-di-livello-2` | [kit-di-livello-2](sub/kit-di-livello-2.md) | QUICK GREEN, 792 test | `9e91d7a` |
| 3 | `sub/m2.15/kit-di-livello-3` | [kit-di-livello-3](sub/kit-di-livello-3.md) | QUICK GREEN, 122 controlli | `02f471b` |
| 4 | `sub/m2.15/gameplay-ia-4` | [gameplay-ia-4](sub/gameplay-ia-4.md) | QUICK GREEN, 801 test, 302 controlli | `96267e4` |
| 5 | `sub/m2.15/qualita-5` | [qualita-5](sub/qualita-5.md) | verify completo | `be3c444` |
| 6 | `sub/m2.15/team-leader` | questo rapporto | solo documenti | con il rapporto |

Ordine di sincronizzazione **S-13** eseguito: `701ef02`. **Nessuna verifica indipendente:** una sola sessione ha scritto codice, banco e misure.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici | **Verificato** su Linux | verify completo a blocchi |
| A2 | Da `gutter` alla fine, 50 semi: ≥ 80 % per mestiere, scarto ≤ 10 punti | **Verificato** | 50/50 per tutti e quattro |
| A3 | Negligenti ≤ 10 % | **Verificato**, con poco margine per chi corre dritto | al massimo 9,5 % su 200 semi |
| A4 | Chi si ferma all'angolo non è mai colpito da quella freccia | **Verificato** | 0 su 200 partite e 0 su 32 soste in otto punti |
| A5 | Chi cade dalla bottega muore, chi si cala no; nessun'altra via al chiusino | **Verificato** | `market_falls_kill`, `market_descent`, `market_is_closed` |
| A6 | «Riprendi» da `gutter` e `drain`; da `drain` si forza sempre in tempo | **Verificato** | `market_resume`; `market_watch`: si riesce anche perdendo i primi 2 s |
| A7 | Ripartenza sotto 2 s | **Verificato** in tempo simulato | 0,77 s dalla sconfitta ai comandi; il caricamento reale si vede solo sul PC |

## 4. Numeri

*Normale*, da `gutter` al chiusino. Prima di questo task il tratto non esisteva.

| Partita | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|
| Riferimento, 50 semi | 100 %, 12,1 s | 100 %, 12,1 s | 100 %, 11,2 s | 100 %, 12,1 s |
| Non si ferma all'angolo, 200 semi | 4,5 % | 4,5 % | 5,5 % | 4,5 % |
| Corre dritto, 200 semi | 8,5 % | 8,5 % | 6 % | 8,5 % |
| Fermo allo scoperto, 200 semi | 0 % | 0 % | 0 % | 0 % |
| Dall'abbaino ai piedi della grondaia, 50 semi | 100 % | 98 % | 100 % | 98 % |

**Semi mai usati per tarare** (200, dal 1000 in poi):

| Partita | Topo di Tetto | Tagliaborse | Strangolatore |
|---|---|---|---|
| Non si ferma all'angolo | 3 % | 3 % | 4,5 % |
| Corre dritto | **9,5 %** | **9,5 %** | 6,5 % |
| Fermo allo scoperto | 0 % | 0 % | 0 % |
| Riferimento che reagisce in 0,5 s, 100 semi | 98 % | 98 % | 89 % |

**Avvelenatore, misurato dal PM** la sera del 27 dicembre sugli stessi 200 semi nuovi: non si ferma 3 %, corre dritto **9,5 %** (19 su 200), fermo allo scoperto 0 %. Il riferimento a 0,5 s non è stato rimisurato per lui.

Le prove del Topo di Tetto e la prima tabella dei negligenti precedono l'avviso dell'angolo; quella dello Strangolatore e dell'Avvelenatore anche l'ultimo ritocco ai banchi, che al Topo di Tetto non ha cambiato un solo esito.

Partite di riferimento di strada, casa, trappola e cortile: identiche. Arcieri e guardie del mercato: 0 byte di memoria per passo.

Per il registro di `STATO.md` §5: `f42ff90`, Linux cloud, *normale*, mercato (G6–G8).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `rooftops.tscn`, `rooftops_visual.tscn` | Banchi, croce, chiusino, grondaia; caduta in due pezzi |
| 2 | `PickupItem`, `SlideDescent`, `FallZone` | Contratti nuovi con regole pure |
| 3 | `RooftopsLevel`, `CameraRig`, testi | Sezioni `gutter` e `drain`, vista da sud-ovest, fine al chiusino |
| 4 | `LaneArcher`, `BarrageArcher`, `RoofPursuit`, `trade_traits.tres` | Tiri, guardie, asse degli inseguitori, mestieri |
| 1–5 | `MarketScenarios`, `MarketBench` | Undici scenari |

I numeri introdotti, con la loro origine, sono nei briefing.

## 6. Deviazioni dall'ordine e decisioni del PM

- **Asse degli inseguitori** (PM): si fermano 1 s e ne posano una loro, solo visiva.
- **Vista** (PM): gira di 90° all'inizio della discesa e resta così anche ripartendo da `gutter` e `drain`.
- **Avviso dell'angolo** (PM, D-56): dice chi aspetta, non che cosa fare.
- **Presa delle guardie a terra** a 1,3 m invece di 1,2, confermata dal PM.
- **Il respiro di 3,5 s è di chi si ferma**: chi viene colpito all'angolo ha subito addosso gli altri arcieri. L'ho deciso io leggendo l'ordine; il PM ha visto e unito il passo.
- **Verify completo a blocchi**, 14 gruppi di scenari, per non tenere la macchina oltre 10 minuti. Un difetto che nasce solo dalla sequenza intera non si vedrebbe.

## 7. Limiti e domande

Nessun blocco. Da sapere:

1. **«Corre dritto» è vicino alla soglia**: 9,5 % su semi nuovi. Un piccolo ritocco ai banchi o agli arcieri può farlo passare il 10 %.
2. **Il giocatore automatico guarda sempre i segni a terra.** Il 100 % del riferimento non dice che sia facile: dice che chi li legge si salva.
3. **Nessuno tira a chi forza il chiusino**, anche se un arciere è a circa 5 m. L'ordine vuole che da lì si riesca sempre, ma si può notare.
4. **Chi arriva dai tetti porta le ferite con sé**: in media una, e con 40 punti la prossima uccide. Ripartendo da `gutter` la salute è piena.
5. **Il chiusino dura 3 s a ogni grado di difficoltà**; l'imposta dell'abbaino invece cambia.
6. **Nessun suono**: corda, grida, chiusino che si chiude. Il silenzio di colpo oggi è solo scritto.
7. Il mercato è scuro: i segni rossi si leggono, ma va guardato sullo schermo del PC.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nei briefing dei passi 1–4.
- **Backlog**: CR-050 *In verifica*. Voce nuova: suoni della discesa, del mercato e del chiusino.
- **Design n. 6**: §3 (la discesa dura 4,65 s, più 0,4 per scavalcare il bordo) e §4 (nel mercato frecce da 1 s, quattro arcieri).

## 9. Checklist di playtest proposta

1. Prova la grondaia senza grasso — rifiuta e dice perché; poi trova il vaso.
2. Calati — la vista gira, due frecce si piantano accanto, le lanterne arrivano sul bordo e gridano.
3. A terra, vai avanti senza sapere che cosa fare — si capisce da soli che conviene fermarsi all'angolo?
4. Corri tra i banchi guardando i segni rossi — il tempo per reagire basta?
5. Resta fermo in mezzo ai banchi — la seconda freccia uccide.
6. Lascia il chiusino a metà e riprendi — il lavoro resta.
7. Fatti prendere — riparti in un attimo dal posto giusto, con la stessa vista.
8. Con ogni mestiere — grasso al volo, discesa più svelta, chiusino più rapido: si notano?
9. Accanto al vaso di grasso — si notano le matasse di filo, senza che nessuno le indichi?

## 10. Tempi e costi

Una sola sessione nel cloud ha fatto tutti i ruoli: durata e token per ruolo non sono separati, quindi la quota di qualità non è calcolabile. Gran parte del passo 4 è servita a tarare gli arcieri sul banco.
