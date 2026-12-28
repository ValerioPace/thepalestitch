# Ordine di lavoro M2.21 · La riva, la resa, la cella

| | |
|---|---|
| Stato | **In esecuzione** dal 28 dicembre 2026: il passo 1 subito; i passi 2–4 dopo **S-15**, quando M2.20 è nella milestone |
| Milestone | M2 · Il prologo completo |
| Voci | CR-070, CR-065 |
| Decisioni | D-60, D-61; D-52, D-53, D-56, D-59 |
| Branch | `task/m2.21-la-riva` |
| Corsia | Gameplay · Team Leader A |
| Stima | 3 giornate |

Riferimento: [Design n. 9](../../design/09-fogne-e-fiume.md) §7 e §8.

## 1. Obiettivo

L'ultima scena del prologo. Il giocatore deve arrivare **da solo** a capire che vincere non si può, che un gruppo lo vuole morto e l'altro vivo, e che per una volta la salvezza è nella luce.

## 2. La riva

Scena nuova `levels/prologue/riverside.tscn`, con la sua visiva e `RiversideLevel.cs`. Dalla bocca (−103; 31) alla pietra (−109; 48). A ovest l'acqua fonda, a est un muro di sponda, a nord pali e reti.

| Tempo | Che cosa succede |
|---|---|
| 0 s | Fuori dall'arco: luna, fiume, silenzio. Sezione `riverside` |
| dopo 6 m | **I tre silenziosi**: uno dalla bocca, due dalla sponda. Nessuna parola, nessun distintivo, nessuna lanterna |
| dopo 14 m, o 12 s | **I cinque della ronda** a semicerchio davanti, con le lanterne. «Vivo! Lo voglio vivo!» |
| poi | I tre stringono. La ronda **non avanza e non colpisce** finché non è colpita |

- Bastone già in mano, come trovato nel Canale; ripartendo da qui lo si ha comunque. Salute piena a ogni ripartenza.
- Le cinque lanterne si incrociano sulla **pietra d'ormeggio**: cerchio di luce di raggio 1,5 m.

## 3. La resa

- Solo dentro il cerchio, e solo dopo il grido, compare l'azione: *tieni premuto: lascia il bastone*. 1,5 s; rilasciando si torna indietro.
- Durante la resa i tre, se arrivano nella luce, **si fermano**: ci sono testimoni. Un fendente già partito finisce il suo corso.
- Completata: il bastone cade, il ladro si inginocchia, i tre arretrano nel buio, il sergente si avvicina. Colpo, nero.
- Fuori dal cerchio non compare nulla. Colpire uno della ronda la fa attaccare: la resa non è più possibile in quel tentativo.
- Nessun suggerimento. **Dopo due morti nella riva**, il sergente aggiunge: «Alla luce! In ginocchio!»

## 4. La cella

Scena breve `levels/prologue/cell.tscn`. Buio, goccia, una grata alta con la luna. Il ladro è steso; si alza dopo 6 s; tre passi possibili. Il carceriere, da fuori: «Registro? Non avevi nessun registro.» Poi nero e *Capitolo primo*. Il prologo finisce qui: tentativo concluso, salvataggio cancellato, ritorno al menu.

Il filo al polso (F5) **non** si mette: aspetta il committente.

Il colpo alla nuca deve sembrare **un'altra morte**: stesso stacco, nero, 2 s di silenzio. Poi la goccia, e la cella (Design n. 10).

**D'accordo con gli altri task.** File tuoi: `riverside*`, `cell*`, `RiversideLevel.cs`. La diga e `CanalLevel.cs` sono di M2.16 e poi M2.19: il collegamento dal Canale alla riva è una riga (`LeaveTo`) che si mette al passo 3, dopo che M2.16 è nella milestone.

## 5. Passi

1. `kit-di-livello`: riva e cella, con immagini. 2. `gameplay-ia`: i due gruppi, cerchio che si chiude, attacchi in due. 3. `kit-di-livello`: resa, cella, collegamenti, testi. 4. `qualita`: banco e verifica.

## 6. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; partite esistenti identiche |
| A2 | Combattere fino in fondo: vittorie **0 su 200** |
| A3 | Chi va alla pietra appena sente il grido riesce ≥ 85 %, per ogni mestiere |
| A4 | Chi aspetta 8 s dal grido prima di muoversi riesce ≤ 40 %; chi non si arrende mai 0 % |
| A5 | I tre raggiungono chi resta fermo tra i due gruppi in 5–8 s |
| A6 | Nelle immagini si distinguono a colpo d'occhio: silenziosi, ronda, cerchio |
| A7 | L'azione di resa non compare mai fuori dal cerchio o prima del grido |
| A8 | Dal chiusino alla cella in una partita sola, senza passare dal menu |

Delega sui numeri ±30 %, esclusi quelli del committente (tre colpi, uno o due, cinque davanti).
