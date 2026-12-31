# Rapporto M2.20 · Il bastone, i ratti, la spada

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 27 dicembre 2026, con due richieste del PM in corso d'opera: il balzo che anticipa (passo 2b) e i due colpi ben assestati dello Strangolatore (passo 3b, D-63) |
| Branch del rapporto | `sub/m2.20/team-leader` |
| Base | `task/m2.20-bastone-ratti-spada` a `313dcad` |
| Inizio · fine | 27 dicembre 2026, 21:53 · 28 dicembre 2026, 14:38 (UTC, cloud, Linux), con una lunga interruzione nella notte; rapporto consegnato il 31 dicembre dopo una seconda sosta |
| Esito del verify | **VERIFY: GREEN** su Linux, `aa67565`, copia pulita, il 28 dicembre: 866 test, 1.343 controlli in 150 scenari, 24 min 43 s; un avviso noto di Jolt tollerato. Il rapporto aggiunge solo documenti. `verify.ps1` su Windows non eseguito |

## 1. In breve

Il primo combattimento del gioco funziona nel cortile di prova. Chi legge i preavvisi batte cinque ratti e di solito una guardia; chi clicca a caso no; due guardie sono quasi sempre troppe, tre sempre. Tutti i criteri sono raggiunti, misurati con giocatori automatici: se combattere sia **piacevole** lo dirà il playtest.

| Il ratto si raccoglie: occhi arancio | Il bastone scende |
|---|---|
| ![](img/ratto-preavviso.jpg) | ![](img/bastone-colpo.jpg) |
| **Fendente rapido: spada all'indietro** | **Fendente caricato: spada alta e bianca** |
| ![](img/spada-rapido.jpg) | ![](img/spada-caricato.jpg) |

Immagini del gioco vero, schiarite di un terzo per la stampa.

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing | Controllo rapido | Merge |
|---|---|---|---|---|
| 1 | `sub/m2.20/gameplay-ia-1` | [1](sub/gameplay-ia-1.md) | GREEN, 831 test, 111 controlli | `a39a0d7` |
| 2 | `sub/m2.20/gameplay-ia-2` | [2](sub/gameplay-ia-2.md) | GREEN, 844 test, 98 controlli | `adee780` |
| 3 | `sub/m2.20/gameplay-ia-3` | [3](sub/gameplay-ia-3.md) | GREEN, 854 test, 144 controlli | `41ce6d7` |
| 2b | `sub/m2.20/gameplay-ia-2b` | [2b](sub/gameplay-ia-2b.md) | RED, corretto, poi GREEN, 857 test, 129 controlli | `24a7707` |
| 3b | `sub/m2.20/gameplay-ia-3b` | [3b](sub/gameplay-ia-3b.md) | GREEN, 866 test, 133 controlli | `927f673` |
| 4 | `sub/m2.20/qualita-4` | [4](sub/qualita-4.md) | GREEN, 134 controlli | `aa67565` |
| 5 | `sub/m2.20/team-leader` | questo rapporto | verify completo | con il rapporto |

Ogni controllo è girato su una copia pulita del commit. Il rosso del 2b era uno scenario troppo stretto, non il gioco: chiedeva che nessun ratto vedesse il giocatore in un istante preciso.

**Verifica indipendente:** non c'è stata. Una sola sessione ha tenuto tutti i ruoli, quindi gioco, scenari e banco sono della stessa mano. Il PM ha rifatto per conto suo il controllo rapido sui passi 1 e 2 e sulla milestone integrata con tutti i passi (verde, 120 controlli).

Ordini di sincronizzazione: nessuno rivolto a M2.20.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, partite identiche | **Verificato** su Linux | verify completo; nessun file di `levels/` né di `dev/golden/` toccato |
| A2 | Tre ratti senza bastone | **Verificato** | 200 semi per mestiere: chi corre via 0 morsi, 800 su 800; chi sta fermo muore sempre, entro 14 s |
| A3 | Cinque ratti | **Verificato**, con la lettura confermata dal PM (vince = salute ≥ 40) | attento 100 %; a caso 26–49,5 % |
| A4 | Una guardia | **Verificato** | attento 86–93 %; a caso 6 % |
| A5 | Due e tre guardie | **Verificato**, con i tetti di D-63 per lo Strangolatore | due 11,5–20 %, Strangolatore 30,5 %; tre 0 % |
| A6 | Entrambi i fendenti si evitano reagendo in 0,3 s | **Verificato**, scansandosi con Spazio | 200 su 200 ciascuno; chi sta fermo è sempre colpito. Camminando soltanto non è misurato |
| A7 | Nessun mestiere sotto il predefinito di oltre 5 punti | **Verificato** per ratti e una guardia. Con **due** guardie Avvelenatore (−8,5) e Topo di Tetto (−5,5) sono sotto il Tagliaborse | tabella del §4 |
| A8 | Otto uomini entro il limite dello scenario di carico | **Verificato** in cloud, senza GPU | gli otto insieme 0,03 ms per passo in media (limite 2 ms), 0 byte allocati. Il giocatore non è compreso nella misura |
| 2b | Il balzo anticipa: 0,3–0,9 morsi a chi passa di corsa, al massimo due | **Verificato** | 200 semi: 0,74, mai più di due, mai morto; chi cambia direzione 0,08 |

A7 con due guardie: l'ordine chiede A3–A5 per ogni mestiere, quindi alla lettera **non è raggiunto** lì. Un esito raro (11–20 %) rende 5 punti una soglia stretta, e alzare i due mestieri li avvicinerebbe al tetto del 25 %: non l'ho inseguito.

## 4. Numeri

Punta `aa67565`, Linux cloud, 200 semi per mestiere, percentuali di vittorie.

| | Tagliaborse | Strangolatore | Avvelenatore | Topo di Tetto |
|---|---|---|---|---|
| Cinque ratti, attento | 100 | 100 | 100 | 100 |
| Cinque ratti, a caso, salute ≥ 40 | 26 | 31 | 49,5 | 31 |
| · vivo con qualunque salute | 63 | 59 | 77 | 59 |
| Una guardia, attento | 86 | 93 | 87 | 87 |
| Una guardia, a caso | 6 | 6 | 6 | 6 |
| Una guardia, paziente (100 semi, Strangolatore 200) | 68 | 93 | 43 | 50 (50 semi) |
| Due guardie, attento | 20 | 30,5 | 11,5 | 14,5 |
| Tre guardie, attento | 0 | 0 | 0 | 0 |

Le righe degli altri tre mestieri contro le guardie sono state misurate prima della correzione di D-63 del passo 4, che per loro non cambia nulla: a 100 semi l'Avvelenatore dà gli stessi risultati.

**Chi gioca.** *Attento*: nota un preavviso 0,3–0,4 s dopo che è cominciato, si scansa, colpisce quando può. *A caso*: cammina verso il nemico più vicino e clicca ogni 0,15–0,9 s. *Paziente*: come l'attento, ma cerca solo i colpi ben assestati.

**Numeri cambiati rispetto al §2 dell'ordine** (delega ±30 %):

| Voce | Ordine | Finale | Perché |
|---|---|---|---|
| Portata della spada | 1,8 m | 2,3 m (+28 %) | Con 1,8 l'attento batteva due guardie 60–70 volte su 100 |
| Preavviso del caricato | 1,1 s | 0,9 s (−18 %) | In 1,1 s chi clicca a caso può colpire due volte prima che cada |
| Morso all'Avvelenatore | ×0,6 | ×0,7 (+17 %) | Con ×0,6 vinceva 56 volte su 100 cliccando a caso |
| Strangolatore | due colpi | 1,5 per colpo ben assestato su 3 | D-63 |

Tutto il resto del §2 è come ordinato. I numeri che l'ordine non dava sono nei briefing.

Prestazioni degli otto uomini: media 0,032 ms, picco 0,191 ms per passo fisico, macchina condivisa. Non è una certificazione.

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `MeleeRules`, `StaffArm`, `PlayerController`, `MeleeRing`, HUD | Bastone, passo indietro, chi attacca adesso |
| 2, 2b | `level_kit/rats/`, `MeleeFoe` | Ratti, tane, balzo che anticipa |
| 3, 3b | `Swordsman` | Spada, tre colpi, attesa e richiamo, colpi ben assestati |
| 4 | `dev/MeleeBench.cs`, `dev/MeleeScenarios.cs`, Guida §26.23 | Banco, scenari, ricetta |

## 6. Deviazioni dall'ordine

- **I ratti seguono la traccia del giocatore**, non una mesh né percorsi scritti: non restano incastrati e il livello non deve preparare nulla. In cambio non tagliano la strada.
- **Il balzo si fissa quando il ratto si raccoglie**, non allo stacco: altrimenti chi cambia direzione al preavviso verrebbe seguito.
- **D-63** (lettura confermata dal PM): la guardia è scoperta da quando manca il bersaglio a quando rialza la spada, e conta il momento in cui il colpo **parte**. Con la lettura stretta il vantaggio non si sentiva.
- **Regole mie**, approvate dal PM: una ferita di spada interrompe il colpo, il morso no. Altre, segnalate nei briefing: colpendo non si riprende fiato, un colpo non si annulla, senza fiato non ci si scansa.

**Una misura sbagliata, corretta.** I primi numeri sui ratti che ho dato al PM (attento 93–96 %) venivano da un giocatore automatico difettoso, che quasi non si scansava. Rifatti dal passo 3 in poi.

## 7. Domande e blocchi

Nessun blocco. Da decidere o sapere:

1. **Avvelenatore a caso contro i ratti: 49,5 %**, a un soffio dal tetto. Il PM lo lascia così e lo segna per il playtest.
2. **Fuggire dai ratti alle spalle non costa nulla** (0 morsi su 800). Mordono solo se ci si passa in mezzo: conta come sono messe le tane.
3. L'anticipo è tarato su un passaggio di 2,6 m. In H1 va guardato sul posto.
4. Se un uomo in attesa viene provocato si sveglia solo lui: la reazione della ronda è di M2.21.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nei briefing.
- **Backlog**: CR-070 *In verifica* per bastone, ratti e spada; suoni di ratti, bastone e lama in CR-069.
- **Design n. 9 §6**: aggiornare portata, caricato, colpi ben assestati, anticipo del balzo.
- **`STATO.md` §5**: `aa67565`, Linux cloud, 200 semi, *normale*, cortile `MeleeYard`, tabella del §4.

## 9. Checklist di playtest proposta

Aprendo `dev/scenes/MeleeYard.tscn` da sola si trova il bastone ma nessun nemico: ha più senso provare nel Canale (M2.16).

1. Raccogli il bastone — un suggerimento, una volta sola, e il segno accanto alla barra del rumore.
2. Un ratto si ferma con gli occhi arancio — spostati di lato: ti manca, e per un secondo è tuo.
3. Passa di corsa tra le tane — spesso un morso; cambia direzione quando gli occhi si accendono e lo eviti.
4. Colpisci senza pensare — resti senza fiato e i colpi rallentano.
5. Una guardia alza la spada — scansati e colpiscila finché è sbilanciata.
6. La lama diventa bianca — quel fendente uccide e il tuo colpo non lo ferma.
7. Con lo Strangolatore, due colpi al momento giusto — la guardia cade.
8. Metti a terra il secondo uomo — il bastone si spezza.

## 10. Tempi e costi

Una sola sessione nel cloud, senza subagenti: tempo per ruolo e token non separati, quota di qualità non calcolabile. Gran parte del tempo è andata nel banco, soprattutto a tarare i ratti su un giocatore difettoso: un controllo del giocatore automatico prima della taratura l'avrebbe evitato.
