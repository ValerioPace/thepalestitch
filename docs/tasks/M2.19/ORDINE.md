# Ordine di lavoro M2.19 · La diga

| | |
|---|---|
| Stato | **Pronto**, riscritto il 27 dicembre 2026 (D-62): **in esecuzione** dal 31 dicembre 2026: il passo 1 subito, in una scena di prova di `dev/`; il passo 2 quando M2.16 è chiuso |
| Milestone | M2 · Il prologo completo |
| Voci | CR-065 |
| Decisioni | **D-62** (abilità, non enigma), D-60, D-61; D-09, D-54, D-56, D-59 |
| Branch | `task/m2.19-la-diga` |
| Corsia | Livelli · Team Leader C |
| Stima | 2½ giornate |

Riferimento: [Design n. 9](../../design/09-fogne-e-fiume.md) §5.

## 1. Obiettivo

I malviventi hanno sbarrato il Canale con una **diga improvvisata**, tavole e sacchi, e l'hanno resa una trappola: l'acqua si ferma lì, **dalla parte del ladro**, e una corda tesa tiene tutto. *(Corretto il 31 dicembre 2026: con la corrente non può stare oltre le tavole.)* La sala è due gradini più bassa e allagata fino alla vita. Il ladro deve **farla defluire** scassinando le saracinesche degli scarichi, poi **disinnescare** la corda. Conta la mano, non l'indovinello. E gli inseguitori arrivano.

## 2. La scelta

| Scarichi aperti | Se si allenta la corda | Se si taglia, o si sbaglia |
|---|---|---|
| Nessuno | — | L'acqua uccide |
| Uno | Ondata: danno 50, a meno di aggrapparsi (25) | Danno 80 |
| Due | **Passa pulito** | Danno 25 |

Il giocatore decide quando ha fatto abbastanza. Aprire tutto è sicuro ma lento; rischiare con uno scarico solo salva tempo. **Il livello nella sala si vede scendere**, sul muro e sul corpo: 1,0 → 0,6 → 0,2 m. È l'unica spiegazione. Con l'acqua alta si cammina più piano (×0,6 e ×0,8). Se la diga cede, la piena trascina il ladro giù con sé.

## 3. Lo scasso (componente nuovo, `GrooveLock`)

Prima persona. Ogni saracinesca ha **tre incanalature** da trovare, una dopo l'altra.

1. **Cercare.** Sinistra e destra ruotano il grimaldello su 180°. Vicino all'incanalatura il raschio cambia: prima ruvido, poi pieno. La mano trema meno.
2. **Spingere.** Azione tenuta. Nel punto giusto il ferro entra: 1,2 s e scatta.
3. **Mollare in tempo.** Ogni 4–6 s, dal seme, l'acqua dà un **colpo di pressione**, annunciato per 0,6 s da un gemito delle tavole. Chi sta spingendo in quel momento perde l'incanalatura e fa rumore (6 m).

| Numeri di partenza | |
|---|---|
| Ampiezza dell'incanalatura | 18° esatta, 50° di avviso |
| Spinta fuori posto | Dopo 0,4 s scivola: rumore 4 m, 0,6 s persi |
| Posizioni | Dal seme, mai due uguali di seguito |
| Mestieri | Tagliaborse 24°; Avvelenatore, spinta ×0,85; Topo di Tetto, avviso della pressione 0,8 s; Strangolatore, scivolando perde metà tempo |

Il lavoro fatto resta. Niente barra: si vede la mano e il ferro. Suono e immagine dicono **la stessa cosa**, così si gioca anche senza audio.

## 4. Il disinnesco (componente nuovo, `TensionLine`)

La corda va allentata, non tagliata: azione tenuta, e la si lascia scorrere **un poco alla volta**. Tre strappi di 1 s; tra l'uno e l'altro si molla finché le tavole smettono di gemere. Tenendo troppo a lungo (oltre 1,4 s) la corda sfugge: vale come tagliata.

## 5. Passi

1. `kit-di-livello`: regole pure, `GrooveLock`, `TensionLine`, test. 2. `kit-di-livello`: diga, due scarichi, acqua che scende, testi, immagini del gioco vero. 3. `qualita`: banco e verifica.

Il numero e le posizioni degli scarichi sono dati della scena. `LockInteraction` e le altre serrature non cambiano.

## 6. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; partite esistenti identiche; quelle del Canale cambiano solo dalla diga in poi |
| A2 | Giocatore attento, reazione 0,3 s: due scarichi e corda in 35–55 s, prima degli inseguitori ≥ 90 %, per ogni mestiere |
| A3 | Giocatore impreciso (reazione 0,6 s, cerca a passi larghi): 55–80 % |
| A4 | Chi tiene premuto e basta: ≤ 5 % |
| A5 | Rischiare con uno scarico solo riesce a chi ha più di 50 di salute, o si aggrappa |
| A6 | Le tre posizioni (fuori, vicino, dentro) si distinguono nelle immagini, senza suono |
| A7 | Canale intero: riferimento ≥ 80 %, chi corre dritto ≤ 10 % |

Delega sui numeri ±30 %, con prima e dopo nel rapporto.
