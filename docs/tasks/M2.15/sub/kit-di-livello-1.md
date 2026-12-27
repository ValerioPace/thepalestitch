# Briefing M2.15 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.15/kit-di-livello-1` |
| Base | `task/m2.15-grondaia-e-chiusino` a `26f4d1e` |
| Passo dell'ordine | 1 · Mercato e zona di caduta |
| Build e test | 0 avvisi · 776 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 776 test, 266 controlli, 2 min 21 s; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Banchi delle Erbe, croce, chiusino, grondaia e vaso di grasso in grigio, nelle due scene. Cadere dalla bottega uccide da ogni lato; stare nel mercato no.

| File | Modifica |
|---|---|
| `rooftops.tscn` | Nodo `Market` (31 file di banchi, muri, carretto, croce); `MarketGround` fino a X = −59; `FallZone` in due pezzi |
| `rooftops_visual.tscn` | Nodo `Market`: merci, tende, croce, chiusino con anello, grondaia, vaso, matasse di lino |
| `dev/MarketScenarios.cs` | `market_is_closed`, `market_falls_kill` |
| `dev/ReachabilityMap.cs` | `Holds`: se un punto sta sul terreno raggiunto |

**La strada** (mezzeria, corsie larghe 2,4 m): (−35; −17) → (−41; −17) → (−41; −8) → (−48; −8) → (−48; −13) → (−55; −13), 34 m. I banchi la chiudono da ogni lato e sono fitti: tra due banchi restano 0,2 m.

**La caduta.** A est di X = −34,9 tutto ciò che sta sotto 4,2 m, come prima. A ovest solo uno strato d'aria tra 2,4 e 4,2 m: chi cade lo attraversa, chi sta a terra (1,7 m) no. Chi si cala dalla grondaia va escluso dal passo 2.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rooftops.tscn` | Strato di caduta sul mercato | 2,4–4,2 m | Mia: sopra la testa, sotto la gronda |
| `rooftops.tscn` | Altezze: banchi, casse, tende, muretto, carretto | 0,95 · 1,1 · 2,2 · 1,4 · 1,3 m | Mia: a terra non si salta |

## Test e scenari

- `market_is_closed`: chiusino raggiunto, nessuna via verso l'esterno o le isole tra i banchi, 79 m² percorribili; 14 spinte contro i banchi non escono. Con `--negative` (carretto e un banco tolti) fallisce.
- `market_falls_kill`: sette cadute dalla bottega, quattro sul mercato, tutte mortali prima del suolo. Con `--negative` fallisce.

## Righe proposte per il Changelog

### Aggiunto
- Tetti: Banchi delle Erbe, croce del mercato, chiusino e grondaia in graybox; il vuoto uccide solo chi cade (M2.15, CR-050).

## Dubbi, scelte lasciate aperte, rischi

- Dalla vista iniziale (sud-est) la bottega nasconde la grondaia e i primi 2 m a terra: si vede solo la sagoma.
