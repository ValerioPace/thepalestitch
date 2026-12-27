# Rapporto M2.18 · Il Topo di Tetto è di casa sui tetti

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 27 dicembre 2026, con due correzioni del PM dello stesso giorno (§6) |
| Branch del rapporto | `sub/m2.18/team-leader` |
| Base | `task/m2.18-topo-di-tetto` a `26f4d1e` |
| Inizio · fine | 2026-12-27 07:58 · 10:25 UTC (cloud, Linux), con un'interruzione della sessione |
| Esito del verify | **VERIFY: GREEN** su Linux, `24baa5a`: 779 test, 1.108 controlli, 17 min 02 s. `verify.ps1` su Windows non eseguito |

## 1. In breve

Sui tetti il Topo di Tetto salta spendendo 5 di fiato invece di 8 e riprende fiato a 18 al secondo invece di 14. Le tegole restano com'erano. Non è più ultimo: riesce 50 volte su 50 e arriva 2,6 s prima di quanto facesse con i tratti vecchi. Chi corre dritto senza ripari muore ancora, anche con lui.

**Da sapere:** M2.18 non lo fa riuscire più spesso quando il giocatore sbaglia (84 % prima, 83 % dopo). Quel vantaggio sugli altri c'era già e viene dalle tegole; prima il banco non lo mostrava.

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing | Verifica | Merge nel task |
|---|---|---|---|---|
| 1 | `sub/m2.18/gameplay-ia-1` | [gameplay-ia-1](sub/gameplay-ia-1.md) | QUICK GREEN, 779 test, 99 controlli | `9e5ea4c` |
| 2 | `sub/m2.18/qualita-2` | [qualita-2](sub/qualita-2.md) | QUICK GREEN, 93 controlli; A3 rosso a 100 semi | `4b232be` |
| 2b | `sub/m2.18/gameplay-ia-3` | [gameplay-ia-3](sub/gameplay-ia-3.md) | QUICK GREEN, 100 controlli; A3 e A4 riescono | `1590dd6` |
| 3 | `sub/m2.18/team-leader` | questo rapporto | verify completo | con il rapporto |

Nessun ordine di sincronizzazione rivolto a M2.18. **Nessuna verifica indipendente:** una sola sessione ha scritto codice, banco e misure.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici | **Verificato** su Linux | verify completo |
| A2 | Riferimento, 50 semi: ogni mestiere ≥ 80 %, Topo di Tetto non sotto gli altri | **Verificato** | 100 · 98 · 100 · 98 %, alla pari con lo Strangolatore |
| A3 | Impreciso, 100 semi: Topo di Tetto primo, da 3 a **20** punti sopra gli altri | **Verificato con il tetto cambiato** dal PM; con i 10 punti dell'ordine **non riusciva** | 83 % contro 68 %: +15; media 71,8 % |
| A4 | Negligenti ≤ 10 %, anche per il Topo di Tetto | **Verificato** | Topo 0/200 per tre negligenze, altri 0/50 |
| A5 | `roofs_trades` aggiornato, non indebolito | **Verificato** | 35 controlli; con `--negative` ne falliscono 12 (misurato con il salto a 4) |

## 4. Numeri prima e dopo

*Normale*, stessi semi. «Prima» = tratti di M2.14 (`26f4d1e`) sul banco nuovo. I tratti degli altri tre non cambiano, quindi per loro vale la misura di «dopo».

| Partita | | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|---|
| Riferimento, banco di M2.14 (riposo in quota), 50 semi | | 96 % | 98 % | 98 % | 98 % |
| Riferimento, riposo in punti, 50 semi | prima | 100 %, 25,6 s | 98 % | 100 % | 98 % |
| | dopo | 100 %, **23,0 s** | 98 %, 25,9 s | 100 %, 25,8 s | 98 %, 25,9 s |
| Lanterna più vicina, nel caso peggiore | prima · dopo | 1,8 · **10,3 m** | 1,2 m | 1,3 m | 1,2 m |
| Impreciso, 100 semi | prima | 84 % | 68 % | 68 % | 68 % |
| | dopo | 83 % | 68 % | 68 % | 68 % |
| Negligenti (tre) | prima | 0/200 | — | — | — |
| | dopo | 0/200 | 0/50 | 0/50 | 0/50 |

Il passaggio dal 96 al 100 % viene dal riposo in punti, non dai tratti: era il banco a svantaggiarlo.

### Una variazione alla volta, Topo di Tetto

| Salto | Recupero | Tegole | Impreciso, 100 semi | Corsa dritta |
|---|---|---|---|---|
| 4 | 18 | 0,6 (ordine) | 99 % (+31) | 0/50 |
| 5 | 18 | 0,6 | 99 % (+31) | — |
| 4 | 16 | 0,6 | 99 % (+31) | — |
| 4 | 20 | 0,6 | 99 % (+31) | — |
| 4 | 18 | 0,5 | 100 % (+32) | — |
| 4 | 18 | 0,7 | 88 % (+20) | — |
| 4 | 18 | 0,75 | 83 % (+15) | **28/200 (14 %)** |
| **5** | **18** | **0,75 (finale)** | **83 % (+15)** | **0/200** |
| 4 | 16 | 0,75 | 83 % (+15) | 6/200 (3 %) |
| 4 | 20 | 0,75 | — | 28/200 (14 %) |

Numeri cambiati, tutti in `trade_traits.tres` per il Topo di Tetto: `JumpCostScale` 0,625 (nuova tabella), `RoofRestScale` 1,285714 (nuova tabella), `SlipScale` 0,75 (invariato alla fine).

Per il registro di `STATO.md` §5: `24baa5a`, Linux cloud, *normale*, fuga dai tetti G0–G5.

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1, 2b | `StaminaRules`, `TradeTraitsDef`, `trade_traits.tres`, `PlayerController` | Costo del salto e recupero per mestiere; il secondo solo dove il salto è acceso |
| 1, 2b | `RoofScenarios`, test | `roofs_trades` con salto, recupero e tegole a 0,45 m, dove cade anche il Topo |
| 2 | `RoofFlightBench`, `Scenarios` | Riposo in punti, `roofs_flight_imprecise` |
| 1–2b | Guida §18.6, §18.7, §29.2 | Aggiornate |

**Giocatore impreciso:** ritardo 0,5 s ed errore 0,5 m, fissati una volta sola nel commit `7c83a82`, prima di misurare i mestieri separati. Con i tratti vecchi, su altri semi, guardando solo la media (72 %; 69 % con più semi). Dopo non sono stati toccati. Il modo in cui guarda il vuoto prima dei due salti lunghi è una scelta mia nel perimetro dell'ordine: è cambiato più volte prima di quel commit, perché la media era quasi zero.

## 6. Deviazioni dall'ordine

- **Tetto di A3 da 10 a 20 punti nella prova imprecisa.** Lo ha cambiato il PM **dopo** aver visto le misure. Motivo: i 10 punti erano una sua proposta per il riferimento, dove restano; nella prova imprecisa nessuna variazione dell'ordine ci rientrava e già i tratti vecchi davano +16. Ritoccare il banco dopo averne visto l'esito sarebbe stato peggio.
- **Tegole a 0,75 invece di 0,6** (PM): a 0,6 riusciva il 99 % anche sbagliando.
- **Salto a 5 invece di 4** (PM, su mia proposta): con 4 e tegole 0,75 la corsa dritta arrivava 28 volte su 200. A 50 semi erano 5, il 10 % esatto, e il controllo passava.
- **Valori fuori tabella** (tegole 0,75 · 0,8 · 0,9 · 1,0; un vantaggio sul fiato alla volta) misurati solo per capire le cause.

## 7. Domande e blocchi

Nessun blocco. Limiti:
1. Con 100 semi un 68 % ha circa ±9 punti di incertezza: che il Topo sia avanti è solido, quanto di preciso no.
2. Tagliaborse, Strangolatore e Avvelenatore riescono alla pari in entrambe le prove: qui i loro tratti non si vedono.
3. Nel `verify` la prova imprecisa gira a 10 semi e non giudica A3: serve `--runs=100`.
4. La corsa dritta è molto sensibile al fiato e al ritmo delle frecce. **M2.15 la rimisuri a 200 semi** se cambia percorso o arcieri.
5. È un giocatore automatico: se il vantaggio si sente lo dirà il playtest sulla milestone.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: la riga del briefing [gameplay-ia-3](sub/gameplay-ia-3.md) sostituisce quella del passo 1; quella del banco è in [qualita-2](sub/qualita-2.md).
- **Backlog**: CR-067, primo caso, *In verifica*. Voce da valutare: far sentire sui tetti anche gli altri tre mestieri.
- **Design n. 6 §3 bis**: salto a 5, non «metà della fatica» (il PM ha detto che lo corregge).

## 9. Checklist di playtest proposta

Sulla milestone, con il Topo di Tetto e poi con un altro mestiere:
1. Salta due volte di fila — il filo del fiato cala meno.
2. Fermati dietro un riparo — il fiato torna prima.
3. Metti un piede sulle tegole e torna indietro — il Topo ha un attimo in più, ma vicino al bordo cade anche lui.
4. Corri dritto senza ripari — le frecce ti fermano con entrambi.

## 10. Tempi e costi

Una sola sessione nel cloud, senza subagenti: tempo per ruolo e token non sono separati, quindi la quota di qualità non è calcolabile. È certamente sopra il 35 %: il codice di gioco sono poche righe, quasi tutto il tempo è andato in banchi. Un primo verify completo è stato interrotto quando il PM ha cambiato i numeri.
