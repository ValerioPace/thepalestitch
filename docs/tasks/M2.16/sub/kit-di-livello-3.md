# Briefing M2.16 · passi 3 e 5 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-3` |
| Base | `task/m2.16-il-canale` a `4ce34a6`, poi con S-15 (`7d75f63`) e S-17 |
| Passi dell'ordine | 3 · Inseguitori (la diga era già nel passo 1) e 5 · Ratti e bastone, insieme: si tarano sullo stesso banco |
| Build e test | 0 avvisi · 947 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 204 controlli, 3 min 56 s; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Il Canale è completo: due della ronda scendono dal chiusino, otto ratti, un bastone nella nicchia. C'è anche il giocatore automatico che lo misura.

| File | Modifica |
|---|---|
| `canal.tscn`, `pursuit_canal.tres` | Inseguitori con il loro percorso, tane, bastone |
| `CanalLevel.cs` | Fili e grida anticipano la ronda; il secondo filo sveglia la vasca; la piena scaccia i ratti |
| `RoofPursuit` | `Hasten` e `LeavesPathWithin`; sui tetti e al mercato non cambia nulla |
| `DifficultyDef`, tre `.tres` | Fattore `DescentDelayScale`: 1,5 · 1 · 0,75 |
| `canal_visual.tscn`, `StretchReveal` | La piena si vede solo nel tratto in cui si è; dei ratti lontani restano gli occhi |
| `CanalBench.cs`, `CanalDangerScenarios.cs` | Banco e due scenari |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `pursuit_canal.tres` | Ritardo · velocità · presa | 60 s · 4 m/s · 1,2 m | Ordine §3; velocità e presa come sui tetti |
| `canal.tscn` | Anticipo per un filo o un grido | 20 s | Ordine §3 per la grata, PM per il filo |
| `canal.tscn` | Vantaggio ripartendo da `basin` e `sluice` | 25 s | Ordine §3, a ogni grado di difficoltà |
| `canal.tscn` | Lasciano il percorso entro | 4 m | Mia |
| `canal.tscn` | Dal grido alla diga alla fine del tentativo | 3 s | Mia |
| `canal.tscn` | Ampiezza della vista | 12,5 m invece di 17 | Mia: a 17 m filo, anelli e ratti erano minuscoli |
| `canal.tscn` | Tane di H1 | 1,05–1,3 m dalla mezzeria, ai due lati | S-15: circa 1 m, varco di 2,6 m |

**Nessun numero del §3 dell'ordine è stato ritoccato**: danni 25 e 30, come in partenza.

## Test e scenari

- `canal_watch`: 90, 60 e 45 s ai tre gradi; 20 s in meno per filo e grido; 25 s dalle sezioni.
- `canal_rats`: i ratti dormono, si svegliano, inseguono; la piena li scaccia; in mezzo a loro si muore.
- `canal_reference` e `canal_careless`: misure nel briefing di `qualita-4`.

![Filo teso e ratti alle spalle, fotogramma intero](../immagini/filo-e-ratti.jpg)

![Assi marce, anelli e vasca, fotogramma intero](../immagini/assi-e-vasca.jpg)

## Righe proposte per il Changelog

### Aggiunto
- Canale: due della ronda scendono dal chiusino; tre ratti al bivio della Cucina, cinque nella vasca, il bastone nella nicchia (M2.16, CR-065, CR-070).

## Dubbi, scelte lasciate aperte, rischi

- **La vista è più vicina** che sui tetti e in strada: 12,5 m invece di 17. È un cambio che si nota passando dal mercato al Canale.
- **La piena scaccia i ratti** non è nell'ordine: è una scelta mia, da confermare. Senza, chi si aggrappava all'anello con i ratti addosso perdeva fino a 45 punti facendo la cosa giusta. Apre anche una mossa furba: far suonare il filo apposta. Costa 20 s di vantaggio e qualche morso.
- **Chi si nasconde perde**: se la ronda arriva alla diga senza averlo trovato, grida e il tentativo finisce. Altrimenti restava una partita senza uscita.
- I segnaposti si chiamano `Rats/NestH1/H1_1…3` e `Rats/NestH3/H3_1…5`: `RatNest` li vuole come figli.
- Il danno dei morsi non segue il grado di difficoltà.
