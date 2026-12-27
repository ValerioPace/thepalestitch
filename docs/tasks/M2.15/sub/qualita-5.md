# Briefing M2.15 · passo 5 · qualita

| | |
|---|---|
| Branch | `sub/m2.15/qualita-5` |
| Base | `task/m2.15-grondaia-e-chiusino` a `96267e4` |
| Passo dell'ordine | 5 · Misure, con l'avviso dell'angolo corretto dal PM (D-56) |
| Build e test | 0 avvisi · 801 test verdi (cloud, Linux) |
| Verifica di `qualita` | Verify completo **verde** su `f42ff90`, a blocchi. Stessa sessione che ha scritto il codice |

## Che cosa ho fatto

L'avviso dell'angolo dice «Un arciere aspetta oltre l'angolo.»: 4 s, una volta per tentativo, via appena parte la freccia. Poi le misure finali; i numeri sono nel [rapporto](../RAPPORTO.md).

## Test e scenari

- `market_descent`: l'avviso compare a terra e dopo 4 s non c'è più.
- `market_archers`: 32 soste all'angolo, l'avviso è sparito ogni volta che la freccia era partita.
- Memoria, prova a mano non versionata: arcieri di corsia e guardie del mercato, 0 byte in 3.600 passi; media 3 e 6 µs, picco 30 µs (cloud, senza finestra).

## Righe proposte per il Changelog

Nessuna oltre a quelle dei passi 1–4.

## Dubbi, scelte lasciate aperte, rischi

- Un negligente vicino al 10 % non si giudica su 10 semi: con lo Strangolatore i primi 10 davano 20 %, i 200 danno 5,5 %. `market_careless` ne gioca almeno 50.
