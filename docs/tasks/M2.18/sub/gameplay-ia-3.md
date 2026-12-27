# Briefing M2.18 · passo 2b · gameplay-ia (con le misure di `qualita`)

| | |
|---|---|
| Branch | `sub/m2.18/gameplay-ia-3` |
| Base | `task/m2.18-topo-di-tetto` a `c6e8270` |
| Passo dell'ordine | Correzione dei numeri del §2, decisa dal PM il 27 dicembre 2026 dopo le misure del [passo 2](qualita-2.md) |
| Build e test | 0 avvisi · 779 test verdi (cloud, Linux) |
| Verifica | QUICK GREEN — 779 test, 100 controlli, 2 min 39 s; partite di riferimento identiche |

Sostituisce i numeri dei briefing [1](gameplay-ia-1.md) e [2](qualita-2.md).

## Numeri finali

| Tratto del Topo di Tetto | M2.14 | Ordine §2 | **Finale** | Perché |
|---|---|---|---|---|
| Tegole (`SlipScale`) | 0,75 | 0,6 | **0,75** | A 0,6 riusciva il 99 % anche sbagliando: avvantaggiato, non al sicuro |
| Fiato di un salto (`JumpCostScale`) | 8 | 4 | **5** (0,625) | Con 4 la corsa dritta senza ripari arrivava 28 volte su 200 |
| Recupero sui tetti (`RoofRestScale`) | 14/s | 18/s | **18/s** (1,285714) | Come l'ordine |

Il tetto di A3 nella prova imprecisa è passato da 10 a **20 punti**: lo ha deciso il PM **dopo** aver visto le misure. Nel riferimento resta 10.

## Misure sulla combinazione finale, *normale*

| Partita | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|
| Riferimento, 50 semi | 100 % | 98 % | 100 % | 98 % |
| Impreciso, 100 semi (media 71,8 %) | 83 % (+15) | 68 % | 68 % | 68 % |
| Corsa dritta senza ripari | 0/200 | 0/50 | 0/50 | 0/50 |
| Fermo allo scoperto | 0/200 | 0/50 | 0/50 | 0/50 |
| Senza riprendere fiato | 0/200 | 0/50 | 0/50 | 0/50 |

I negligenti degli altri tre sono del passo 2: i loro tratti e il banco non sono cambiati.

## Come è emerso il problema del salto a 4

Tegole 0,75, Topo di Tetto, una variazione alla volta:

| Salto | Recupero | Corsa dritta | Impreciso, 100 semi |
|---|---|---|---|
| 4 | 18 | 5/50, poi **28/200 (14 %)** | 83 % |
| **5** | **18** | **0/200** | 83 % |
| 4 | 16 | 6/200 (3 %) | 83 % |
| 4 | 20 | 28/200 (14 %) | non misurato |
| 8 (come tutti) | 18 | 0/100 | non misurato |
| 4 | 14 (come tutti) | 0/100 | non misurato |
| 8 | 14 (tratti vecchi) | 0/200 | 84 % |

A 50 semi il 10 % esatto passava il controllo per un soffio. Nessuno dei due vantaggi basta da solo a produrre il difetto. L'ipotesi, non verificata partita per partita, è che ripartendo prima dallo scoperto finisca fuori tempo con le frecce.

## Test e scenari

`roofs_trades`: salto a 5, tegole a 0,75. La prova a 0,45 m dal bordo è rovesciata: lì cade **anche** il Topo di Tetto, quindi uno scivolo più debole, come lo 0,6, la fa fallire. Le prove di prima restano tutte.

## Righe proposte per il Changelog

Sostituiscono quelle del passo 1.

### Modificato
- Il Topo di Tetto sui tetti salta spendendo meno fiato (5 invece di 8) e riprende fiato prima da fermo e in furtivo (18 al secondo invece di 14) (M2.18, D-59, CR-067).

## Dubbi, scelte lasciate aperte, rischi

- **Nella prova imprecisa M2.18 non aumenta le riuscite del Topo di Tetto**: 84 % prima, 83 % dopo. Quel vantaggio c'era già e viene dalle tegole. I tratti nuovi lo fanno arrivare prima (23,0 s contro 25,6) e più lontano dalle lanterne.
- La corsa dritta è sensibile a piccole variazioni del fiato, perché cambia il ritmo con le frecce: chi tocca arcieri, fiato o percorso (M2.15) la rimisuri a 200 semi, non a 50.
