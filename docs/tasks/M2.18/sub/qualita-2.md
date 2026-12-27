# Briefing M2.18 · passo 2 · qualita

| | |
|---|---|
| Branch | `sub/m2.18/qualita-2` |
| Base | `task/m2.18-topo-di-tetto` a `9e5ea4c` (passo 1 unito) |
| Passo dell'ordine | 2 · Banco: riposo in punti, giocatore impreciso, misure prima e dopo |
| Build e test | 0 avvisi · 779 test verdi (cloud, Linux) |
| Verifica | QUICK GREEN — 779 test, 93 controlli, 3 min 16 s; partite di riferimento identiche. **A3 non riesce** a 100 semi (sotto) |

## Che cosa ho fatto

Ogni riposo del banco aspetta gli stessi punti di fiato per tutti. Scenario nuovo `roofs_flight_imprecise`: la stessa fuga con mani meno precise. Il Topo di Tetto è primo, ma con **31 punti** di vantaggio: l'ordine ne vuole da 3 a 10.

## Il giocatore impreciso

| Voce | Riferimento | Impreciso |
|---|---|---|
| Ritardo · errore | 0,25 s · 0,3 m | 0,5 s · 0,5 m |
| Prima dei due salti lunghi (vicolo, varco di 4 m) | parte dalla rincorsa | va a guardare il vuoto: mira a fermarsi dove cominciano le tegole, sbaglia dell'errore, se ne accorge dopo il ritardo, torna indietro di corsa |
| Con le lanterne a meno di 6 m | al suo passo | corre e non si ferma a guardare |

**Quando e come sono stati fissati ritardo ed errore.** Il 27 dicembre 2026, nel commit `7c83a82`, prima di misurare i mestieri uno per uno. Con i tratti **vecchi**, su semi diversi da quelli del banco (`--from=1000`), leggendo solo la media dei quattro. Scelto 0,5 s e 0,5 m, il più vicino a metà dell'intervallo.

| Ritardo · errore (15 semi per mestiere) | Media |
|---|---|
| 0,35 s · 0,4 m | 40 % |
| 0,5 s · 0,4 m | 78 % |
| **0,5 s · 0,5 m** | **72 %**, 69 % a 40 semi per mestiere |

Prima di questa griglia ho cambiato più volte **il modo** in cui guarda il vuoto, perché la media era quasi zero: frenata, ritorno di corsa, niente sosta con le lanterne addosso, due salti invece di tre. Anche questo guardando solo la media e le singole partite di uno Strangolatore. Con 0,35 s va peggio che con 0,5 s: conta anche l'incastro con il ritmo delle frecce, non solo la prontezza.

## Misure, *normale*, stessi semi prima e dopo

«Prima» = tratti di M2.14 con il banco nuovo.

| Partita | Tratti | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|---|
| Riferimento, 50 semi, banco di M2.14 (quota) | vecchi | 96 % | 98 % | 98 % | 98 % |
| Riferimento, 50 semi, riposo in punti | vecchi | 100 % | 98 % | 100 % | 98 % |
| Riferimento, 50 semi, riposo in punti | **nuovi** | **100 %** (23,0 s) | 98 % (25,9 s) | 100 % (25,8 s) | 98 % (25,9 s) |
| Impreciso, 100 semi | vecchi | 84 % | 68 % | 68 % | 68 % |
| Impreciso, 100 semi | **nuovi** | **99 %** | 68 % | 68 % | 68 % |
| Negligenti (tre), 50 semi | **nuovi** | 0/50 · 0/50 · 0/50 | 0 · 0 · 0 | 0 · 0 · 0 | 0 · 0 · 0 |

I tratti degli altri tre non cambiano: i loro numeri «prima» con il riposo in punti sono quelli di «dopo», non rimisurati (a 30 semi, misurati due volte, erano identici).

- **A2 riesce**: 100 % contro 98 · 100 · 98, alla pari con lo Strangolatore.
- **A4 riesce**: 0 su 150 anche per il Topo di Tetto.
- **A3 non riesce**: media 75,8 % (dentro 60–85) e Topo di Tetto primo, ma +31 punti. **Era già +16 con i tratti vecchi.**

## Una variazione alla volta (§4), impreciso, 100 semi, solo Topo di Tetto

Gli altri tre stanno a 68 %.

| Salto | Recupero | Tegole | Topo di Tetto | Sopra gli altri |
|---|---|---|---|---|
| **4** | **18** | **0,6** | 99 % | **+31** |
| 5 | 18 | 0,6 | 99 % | +31 |
| 4 | 16 | 0,6 | 99 % | +31 |
| 4 | 20 | 0,6 | 99 % | +31 |
| 4 | 18 | 0,5 | 100 % | +32 |
| 4 | 18 | 0,7 | 88 % | +20 |

**Nessuna variazione dell'ordine rientra nei 10 punti.** Per capire da dove viene il vantaggio ho misurato anche valori fuori tabella, solo come diagnosi e senza adottarli:

| Tegole (salto 4, recupero 18) | Topo di Tetto | Sopra gli altri |
|---|---|---|
| 0,75 (com'era) | 83 % | +15 |
| 0,8 | 77 % | +9 |
| 0,9 | 69 % | +1 |
| 1,0 (come tutti) | 65 % | −3 |

Il vantaggio viene **tutto dalle tegole**. Il fiato non fa riuscire di più: fa arrivare prima (23,0 s contro 25,6 s del Topo con i tratti vecchi) e tiene le lanterne più lontane (10,3 m contro 1,8 m nel caso peggiore).

## Limiti

- Quanto pesano le tegole dipende da quante volte il banco ci fa finire il giocatore: due occasioni per partita, scelta mia nel perimetro dell'ordine. Con meno occasioni il divario sarebbe minore; non l'ho cambiato dopo aver visto i mestieri.
- Con 100 semi un tasso del 68 % ha un'incertezza di circa ±9 punti: +31 è netto, +9 contro +10 no.
- Tagliaborse, Strangolatore e Avvelenatore escono pari: qui il loro mestiere non si nota.
- Banco e misure scritti dalla stessa sessione che ha scritto il codice.

## Test e scenari

- `roofs_flight_imprecise`: giudica da 100 semi; con meno, come nel `verify`, annota i tassi e controlla solo che ogni freccia sia annunciata. **Oggi a 100 semi è rosso su A3; il verde del `verify` non dice nulla su A3.** Con `--negative` tutti giocano da Topo di Tetto e il vantaggio va a zero (provato a 5 semi, dove non giudica).
- `roofs_flight_reference`: da 50 semi controlla che il Topo di Tetto non sia sotto gli altri.
- `--from=` salta semi. La cattura al limite dei 1,2 m non è più contata come caduta (solo etichetta).

## Righe proposte per il Changelog

### Modificato
- Banco dei tetti: riposo in punti di fiato, uguale per tutti; seconda misura con un giocatore impreciso (M2.18, D-59).

## Dubbi, scelte lasciate aperte, rischi

A3: decide il PM (domanda nel rapporto).
