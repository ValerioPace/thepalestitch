# Briefing M2.20 · passo 2b · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.20/gameplay-ia-2b` |
| Base | `task/m2.20-bastone-ratti-spada` a `41ce6d7` |
| Passo | 2b · Il balzo anticipa (richiesta del PM, 27 dicembre 2026) |
| Verifica di `qualita` | controllo rapido su una copia pulita del commit: esito nel rapporto |

## Che cosa ho fatto

Il ratto balza dove il giocatore sarà, non dove è. La direzione si fissa **quando si raccoglie**, all'inizio del preavviso: se si fissasse allo stacco, chi cambia direzione al preavviso verrebbe seguito.

## Numeri

| Risorsa | Campo | Passo 3 | Ora | |
|---|---|---|---|---|
| `rat.tres` | `LeadSeconds` · `LeadSpread` | — | 0,6 · 0,15 s | nuovi |
| `rat.tres` | `BiteDamage` · `PauseSeconds` | 15 · 0,8 | **12 · 1,0** | tornano all'ordine |
| `trade_traits` | Avvelenatore, morso | ×0,6 | ×0,7 | a ×0,6 vinceva 56 volte su 100 cliccando a caso |

Ora i ratti hanno **tutti** i numeri del §2 dell'ordine, tranne il morso dell'Avvelenatore.

## Misure

| Prova | Esito |
|---|---|
| Tre ratti ai due lati, corridoio 2,6 m, passa dritto di corsa (200 semi) | 0,74 morsi in media; 76 zero, 100 uno, 24 due; nessun morto |
| Lo stesso, cambia direzione 0,3 s dopo il preavviso (200 semi) | 0,08 in media; una volta due morsi |
| A2, chi fugge con i ratti dietro (50 semi per mestiere) | 0 morsi, 200 su 200 |
| A3, attento (100 semi) | 100 % per Tagliaborse, Strangolatore, Avvelenatore |
| A3, a caso, salute ≥ 40 (100 semi) | 24 · 30 · 48 %; vivo comunque: 60 · 56 · 75 % |

## Righe proposte per il Changelog

### Modificato
- I ratti balzano dove si sta correndo (CR-070): passare di corsa in mezzo a loro costa spesso un morso.

## Dubbi, scelte lasciate aperte, rischi

- L'anticipo è tarato sulla corsa a 5,6 m/s in un passaggio di 2,6 m con le tane a 0,85–1,05 m dalla mezzeria. In H1, se il bivio è più largo, i morsi calano: `rats_bite_the_runner` non lo vede, va guardato nel Canale.
- Il giocatore che cambia direzione sceglie bene tra otto vie. Una persona sbaglierà di più.
