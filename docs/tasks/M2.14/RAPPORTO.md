# Rapporto M2.14 · Fuga dai tetti: frecce, salute, inseguitori

| | |
|---|---|
| Stato | **In verifica**; A6 sul PC da fare |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 26 dicembre 2026, con la correzione del §4 e le decisioni del PM dello stesso giorno (passi 1b e 1c, postazioni, leve del tiro, deviazione degli inseguitori) |
| Branch del rapporto | `sub/m2.14/team-leader` |
| Base | `task/m2.14-frecce-e-inseguitori` a `ef07612` |
| Inizio · fine | 2026-12-26 18:45 · 21:15 (cloud, Linux) |
| Esito del verify | **VERIFY: GREEN** su Linux, `6217ce5` (stesso codice di `c9b4cf5`): 776 test, 1.087 controlli, 17 min 08 s; un avviso noto di Jolt tollerato. `verify.ps1` su Windows non eseguito |

## 1. In breve

Quattro arcieri, uno per tetto, tirano dove il giocatore sarà, con la corda tesa mezzo secondo prima e un segno a terra; la seconda freccia uccide. Due inseguitori con la lanterna escono dall'abbaino dopo 12 s. Chi corre dritto, sta fermo o non riprende fiato non arriva mai; chi usa ripari e fiato arriva almeno 96 volte su 100. Tutto questo è misurato con un giocatore automatico: la difficoltà per una persona la dirà il playtest. **Resta da fare la misura di A6 sul PC di riferimento.**

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing | Verifica | Merge nel task |
|---|---|---|---|---|
| 1 | `sub/m2.14/kit-di-livello-1` | [kit-di-livello-1](sub/kit-di-livello-1.md) | QUICK GREEN, 728 test, 190 controlli | `d44664b` |
| 1b, 1c | `sub/m2.14/kit-di-livello-1c` (contiene 1b) | [kit-di-livello-1c](sub/kit-di-livello-1c.md) | QUICK GREEN, 730 test, 202 controlli | `35b4932` |
| 2 | `sub/m2.14/gameplay-ia-2` | [gameplay-ia-2](sub/gameplay-ia-2.md) | 751 test unitari (nessun effetto sul gioco) | `e851aeb` |
| 3–5 | `sub/m2.14/gameplay-ia-3` | [gameplay-ia-3](sub/gameplay-ia-3.md) | QUICK GREEN, 776 test, 451 controlli | `c9b4cf5` |
| 6 | `sub/m2.14/team-leader` | questo rapporto | verify completo | con il rapporto |

Ordini di sincronizzazione: nessuno rivolto a M2.14. La milestone è stata unita su richiesta del PM prima dei passi 3–5 (`9488c91`). **Verifica indipendente:** nel cloud una sola sessione ha tenuto tutti i ruoli, quindi scenari e banco li ha scritti chi ha scritto il codice. Il PM ha rifatto per conto suo il controllo rapido sulla milestone (`fc1e746`, verde).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici | **Verificato** su Linux | verify completo |
| A2 | Riferimento ≥ 80 % su 50 semi per mestiere, scarto ≤ 10 punti | **Verificato** in cloud | 96 · 98 · 98 · 98 %, scarto 2 punti |
| A3 | Negligenti ≤ 10 % | **Verificato** in cloud | 0/50 per tre negligenze e quattro mestieri |
| A4 | Ogni riparo obbligatorio protegge almeno 4 m² | **Verificato**, un riparo per tetto | `roofs_cover`: 8,2 · 4,3 · 6,0 · 5,4 m². I comignoli 1 e 2 non arrivano a 1,5 m² |
| A5 | Corda e segno visibili prima di ogni freccia a segno | **Verificato** come stato del gioco | corda 0,5 s e segno per tutto il volo in ogni partita del banco; che l'arciere sia sempre inquadrato non è misurato |
| A6 | Riuso certificato, misura sul PC di riferimento | **Verificato in cloud, PC da fare** | `roofs_arrow_reuse`: 0 byte per passo, freccia riusata identica, insieme esaurito senza errori |
| A7 | Ripartenza sotto 2 s | **Verificato** dopo una caduta: 0,97 s da G0, 1,40 s da G2; morte da freccia e cattura usano la stessa ripartenza, non cronometrate a parte | `roofs_restart_time`, tempo simulato |
| A8 | I ripari servono; sosta dietro ognuno senza essere raggiunti | **Verificato** | 195/200 con i ripari contro 0/200 della corsa dritta sugli stessi semi; la partita di riferimento sosta dietro tutti e quattro |

## 4. Numeri

Il banco a 50 semi è stato ripetuto sul codice finale, con gli stessi risultati. Il dettaglio per partita, la tabella delle postazioni e quella delle leve sono nel [briefing dei passi 3–5](sub/gameplay-ia-3.md).

| Misura | Prima (`ef07612`) | Dopo (`c9b4cf5`) |
|---|---|---|
| Riferimento dei tetti, 50 semi | nessuno: 10/10 senza nemici | 48 · 49 · 49 · 49 su 50 |
| Negligenti, 50 semi | — | 0/50 ovunque |
| Durata della partita di riferimento | 22,0 s | 25,9 s, 0,96 ferite |
| Frecce, passo fisico in cloud | — | media 15 µs a 10 al secondo, 23 µs con 24 in volo; picco 106 µs |
| Inseguitori, passo fisico in cloud | — | media 8 µs, picco 34 µs |
| Partite di riferimento di strada, casa, trappola, cortile | — | identiche |

I tempi sono senza finestra e senza GPU, su una macchina condivisa: non valgono come certificazione. Le partite dei tetti non sono registrate tra quelle di riferimento.

Per il registro di `STATO.md` §5: `c9b4cf5`, Linux cloud, 50 semi, *normale*, tetti (G).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `rooftops.tscn`, `rooftops_visual.tscn`, `SurfaceZone` | Colombaia, vicolo a nord, «Tegole» |
| 1b, 1c | `BreakablePlank`, `SlipEdge`, `RoofRules` | Assi di legno; tegole più ripide al bordo |
| 2 | `ArrowRules`, `HealthRules`, `PursuitRules` | Regole pure e test |
| 3–5 | `level_kit/arrows`, `level_kit/pursuit`, `PlayerController`, `Hud`, difficoltà | Frecce, salute, inseguitori |
| 6 | `ThreatScenarios`, `RoofFlightBench` | Scenari e banco |

## 6. Deviazioni dall'ordine

- **Postazioni e voli del §4** (decisione del PM): la simulazione dell'ordine non contava i muri delle case.
- **Prima freccia a 2 s e ricarica a 2,5 s** invece di 3 e 3 (decisione del PM): con i numeri dell'ordine la corsa dritta arrivava quasi sempre.
- **Passi 3, 4 e 5 in un solo branch**, e banco scritto insieme: dipendono l'uno dall'altro.
- **Colpo a segno a 0,45 m**: misurato dall'asse del corpo, in ogni punto del volo, non solo all'arrivo.
- **Inseguitori fino all'asse di G4**, non alla bottega (59 m, non 73): oggi G5 chiude il livello. Confermato dal PM.

## 7. Domande e blocchi

Nessun blocco. Da sapere:
1. Il giocatore automatico conosce il tempo di volo e il percorso. A una persona serviranno più tentativi.
2. Il riferimento prende circa una freccia a partita e devia per un segno 0,1 volte: si salva con i ripari e il ritmo, più che schivando.
3. G1 ha **una sola** postazione valida su 207 e il comignolo 3 protegge appena più del minimo (4,3 m²): spostare case o ripari li rompe, e `roofs_cover` lo segnala.
4. Una freccia può partire un attimo prima che il giocatore salti. Con i numeri scelti non è successo in 800 partite, ma nulla lo vieta.
5. Il mestiere si nota poco: 2 punti di scarto, e il Topo di Tetto è il più basso, non il più alto come vorrebbe D-54. Con 50 semi una differenza di una partita non dice nulla.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nei briefing.
- **Backlog**: CR-064 e CR-063 (salute) *In verifica*; CR-059 aperta fino alla misura sul PC. Voce nuova: suono di corda, freccia e grida sui tetti (già annotata dal PM).
- **Design n. 6 §4–§5**: aggiornare postazioni, prima freccia, ricarica e numero degli arcieri (quattro, non tre).

## 9. Checklist di playtest proposta

1. Fermati in mezzo a un tetto — vedi la corda tesa e il segno rosso; la prima freccia ferisce, la seconda uccide.
2. Guarda il segno e cambia strada — la freccia ti manca.
3. Aspetta dietro argano, terzo comignolo, colmo crollato e colombaia — la freccia si pianta nel riparo.
4. Fatti colpire vicino al bordo — barcolli e non corri per mezzo secondo.
5. Aspetta 12 s — escono due lanterne; nasconditi e rallentano, fatti vedere e ti vengono incontro.
6. Guarda la cucitura rossa sopra il fiato: si capisce che è la salute?
7. Cammina sulle assi e vicino al bordo — il legno si sente, le tegole tirano sempre di più.
8. Sul PC: la fuga resta fluida con le frecce in aria? (A6)

## 10. Tempi e costi

Una sola sessione nel cloud, senza subagenti: il tempo per ruolo e i token non sono separati, quindi la quota di qualità non è calcolabile. Circa un quarto d'ora è andato perso perché il server del compilatore, nato dal mio primo verify, teneva il blocco della macchina: con `flock -o` non succede più.
