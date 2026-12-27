# Ordine di lavoro M2.8 · La serva che dorme

| | |
|---|---|
| Stato | **Bozza del PM**, 27 dicembre 2026. **Non si esegue prima dell'approvazione** |
| Milestone | M2 · Il prologo completo |
| Voci | CR-003 (momento D), CR-036 |
| Decisioni | D-05, D-11, D-22, D-52, D-55; [Design n. 4](../../design/04-prologo-interni.md) §2, §3 D |
| Corsia | Gameplay · Team Leader A |
| Tipo | Cambio di gameplay **solo nella casa**, momento D; strada, cortile, trappola e tetti identici |
| Stima | 2 giornate |

## 1. Obiettivo

Oggi la casa è vuota: si sale le scale come si vuole. La serva dà un senso ai gradini che scricchiolano. **Insegna il rumore senza la vista**: svegliarla non è una sconfitta, è una lezione. Farsi vedere sì.

Il ladro non la uccide: nessuno deve vederlo (D-52).

## 2. Dove dorme: conta il muro

Calcolo del PM con le regole del rumore di oggi, da rifare nel motore come primo passo:

| Passo | Raggio | Dietro il muro della cucina |
|---|---|---|
| Cammino sui gradini consumati | 7,2 m | 3,2 m |
| Cammino sul resto della scala | 5,6 m | 2,5 m |
| Cammino sul lato del muro | 3,2 m | 1,4 m |
| Furtivo sui gradini consumati | 2,4 m | 1,1 m |

La scala è a circa 6 m dalla cucina. **Dietro un muro la serva non sentirebbe nulla**, e la lezione non esisterebbe. Il giaciglio va in linea con la porta aperta della cucina: punto di partenza (19,3; −11,2), a circa 6,3 m dai gradini consumati, senza muri in mezzo. Così sente chi cammina al centro, non chi cammina lungo il muro, non chi va in furtivo.

## 3. Come si comporta

| Stato | Che cosa fa | Che cosa la cambia |
|---|---|---|
| **Dorme** | Nessuna vista. Respiro lento, visibile | Primo rumore sentito |
| **Si agita** | Si gira, segno `?`; torna a dormire dopo 20 s di silenzio | Secondo rumore (terzo a *principiante*) |
| **Si sveglia** | 2 s seduta, accende una candela: **luce di gioco che porta con sé** | — |
| **Va a vedere** | Cammina a 1,6 m/s fino al punto del rumore, guarda 4 s | Vede il busto in luce: grida |
| **Torna** | Si rimette a letto, spegne; da lì basta **un** rumore | — |

- **Grida solo se vede il busto in luce** (D-05). Una spalla o un'ombra la fanno voltare, non gridare.
- Il grido è una sconfitta: si riparte dall'ingresso della casa (`house`).
- Toccarla o passarle a meno di 0,8 m la sveglia.
- La campana copre i passi anche per lei: è la lezione della strada che ritorna.
- Nella trappola (F) è sveglia e urla dalla cucina: **solo testo**, nessun effetto sulle guardie.

## 4. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Misura e giaciglio | `kit-di-livello` | Raggi del §2 nel motore, scelta del punto, giaciglio nelle due scene. **Se nessun punto funziona, fermarsi** |
| 2 | Regole e archetipo | `gameplay-ia` | Stati del §3 con regole pure e test; `sleeper.tres`; numeri per difficoltà |
| 3 | Attore e candela | `gameplay-ia` | Corpo in grigio, candela, percorso, segno, grido; testi IT/EN |
| 4 | Banco e verifica | `qualita` | §5 |

## 5. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; strada, cortile, trappola e tetti identici; `interior_reference` rigenerata solo se cambia, con prima e dopo |
| A2 | Riferimento (furtivo, lato del muro): ≥ 80 % su 50 semi, senza mai svegliarla |
| A3 | Chi cammina al centro dei gradini la sveglia sempre; chi poi resta in luce viene visto almeno 9 volte su 10 |
| A4 | Chi la sveglia ma si nasconde nel fondaco **riesce ancora**, almeno 7 volte su 10: è una lezione, non una condanna |
| A5 | Ogni risveglio è preceduto dal segno `?` visibile |
| A6 | Immagini del gioco: giaciglio, segno e candela si leggono con il piano terra scoperchiato |

## 6. Quando fermarsi

Il rumore non arriva da nessun punto sensato; serve cambiare le regole del rumore o i gradini; una partita fuori dalla casa che cambia.

## 7. Consegna

Al PM (D-55).
