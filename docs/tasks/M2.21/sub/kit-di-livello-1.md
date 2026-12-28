# Briefing M2.21 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.21/kit-di-livello-1` |
| Base | `task/m2.21-la-riva` a `5e077f1` |
| Passo dell'ordine | 1 · Riva e cella, con immagini. In più, su richiesta del PM, la resa e il collegamento riva → cella → menu |
| Build e test | 0 avvisi · 913 test verdi |
| Controllo rapido | **QUICK GREEN**, 37 controlli, 2 min 23 s; strada, cortile e casa identiche |

Stessa sessione per codice e verifica, nessuna revisione indipendente.

## Che cosa ho fatto

La riva e la cella si giocano da sole, senza nemici: si cammina fino alla pietra, arriva il grido, ci si arrende, ci si sveglia in cella, titolo, menu. **Il Canale non porta ancora qui** e i due gruppi mancano: passi 2 e 3.

| File | Modifica |
|---|---|
| `riverside.tscn`, `riverside_visual.tscn` | Riva di 288 m²: bocca, muro di sponda con due rimesse per barche, porta del molo, cordolo sull'acqua, pali e reti, pietra d'ormeggio |
| `cell.tscn`, `cell_visual.tscn` | Cella di 3,2 × 3 m: paglia, porta, grata con la luna, goccia |
| `RiversideLevel.cs` | Chi arriva e quando (eventi), grido, lanterne, resa, colpo |
| `CellLevel.cs` | 2 s di nero, 6 s steso, tre passi, carceriere, titolo, salvataggio cancellato, menu |
| `RiverRules.cs` | Regole pure con test |
| `river.gdshader` | L'acqua di notte, con la strada della luna |
| `stone_courses.gdshader` | **Copia identica** di quella di M2.16 (`4ce34a6`): arriverà anche da lì |

La pietra è chiara, su un disco di pietra chiara, con un cavo che va a una barca: si riconosce prima delle lanterne.

![La riva, prima e dopo il grido](../img/riva.jpg)

![La cella](../img/cella.jpg)

## Numeri introdotti

Nella scena, salvo dove detto. Dall'ordine: 6 m, 14 m, 12 s, raggio 1,5 m, resa 1,5 s, due morti, 6 s steso, 2 s di nero.

| Campo | Valore | Perché |
|---|---|---|
| `BlowAfter` | 2,4 s | **Mio**: dal ginocchio al colpo |
| `CellFade` | 0,25 s | Lo stesso stacco di una morte |
| Lanterne | energia 2,2, 17°, a 3,7 m dalla pietra | **Mio**: insieme fanno il cerchio di 1,5 m |
| `GaolerAfter` · `GaolerSeconds` · `TitleSeconds` | 4 · 5 · 6 s | **Miei** |

I 12 s si contano dall'ingresso sulla riva. Se la ronda arriva per il tempo, i tre escono nello stesso momento.

## Scenari

| Scenario | Dimostra | Con `--negative` |
|---|---|---|
| `riverside_is_closed` | Una via sola; 56 spinte contro i bordi, nessuna esce | 2 falliti |
| `riverside_yield` | L'azione solo nel cerchio e dopo il grido (36 punti fuori), 1,5 s, lasciare restituisce tutto, a chi ha colpito la ronda è negata | 1 fallito |
| `cell_ends_the_prologue` | Tempi, stanza chiusa, carceriere, titolo, salvataggio cancellato, menu | 1 fallito |
| `riverside_pictures` | Per le immagini, quattro rotazioni | — |

## Righe proposte per il Changelog

### Aggiunto
- La riva del fiume e la cella: la pietra d'ormeggio, la resa nella luce, il risveglio e il titolo del capitolo primo (M2.21, CR-065, CR-070)

## Dubbi

- Nella cella la goccia si vede ma non si sente: i suoni sono CR-069.
- Il cartello del bastone può uscire all'inizio della riva, se nel Canale non è mai uscito.
