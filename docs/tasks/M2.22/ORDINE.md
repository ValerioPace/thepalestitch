# Ordine di lavoro M2.22 · La serva si deve notare

| | |
|---|---|
| Stato | **In esecuzione** dal 31 dicembre 2026, dal playtest del committente |
| Milestone | M2 · Il prologo completo |
| Voci | CR-003 |
| Decisioni | D-53, D-55, D-56; Design n. 10 (il suono dice dove sono e che cosa fanno) |
| Branch | `task/m2.22-la-serva-si-nota` |
| Corsia | Gameplay · Team Leader A, **prima** di riprendere M2.21 |
| Stima | ½ giornata |

## 1. Il problema

Il committente ha attraversato la casa **senza accorgersi della serva**. Il PM ha filmato la salita dalla camera vera: accanto al fuoco c'è un blocco rosa con un cubetto chiaro, fermo. Non sembra una persona. Chi sale furtivo non sa di aver evitato un pericolo, quindi la prova non esiste. Il criterio A6 di M2.8 era stato giudicato su un'immagine ingrandita.

## 2. Contenuto

| Che cosa | Come |
|---|---|
| **Si sente** | Respiro lento e pesante dal letto, udibile dalla porta di casa e più forte verso la scala. Si ferma quando si agita: il silenzio è l'allarme. Suoni generati, come gli altri; anche agitazione, candela e grido |
| **Si vede** | Sagoma di donna su un fianco: testa con cuffia, spalla, fianco, un braccio che pende. La coperta sale e scende con il respiro, 4 s a ciclo |
| **È illuminata** | La luce del camino le cade addosso di taglio: è la cosa più chiara della cucina. **Luce solo visiva**, il sensore del giocatore non cambia |
| **Si capisce** | Una volta sola per partita, entrando: «Dalla cucina, un respiro. Qualcuno dorme.» / “From the kitchen, breathing. Someone is asleep.” Non dice che cosa fare |

Regole, numeri, posizione del letto e udito della serva **non cambiano**. Il respiro è solo per il giocatore: nessuna guardia lo sente.

## 3. Criteri

| # | Criterio |
|---|---|
| A1 | Controllo rapido verde; partite e scenari `sleeper_*` identici |
| A2 | In un fotogramma **intero a 1280 × 720, non ritagliato**, dalla porta e dal primo gradino, nelle quattro rotazioni, si riconosce una persona che dorme. Se un muro la copre in una rotazione, lo si scrive |
| A3 | Tra due fotogrammi a 2 s di distanza il movimento della coperta si nota |
| A4 | Il testo compare una volta, anche ripartendo da `house` |

Verify completo: con quello di M2.21.
