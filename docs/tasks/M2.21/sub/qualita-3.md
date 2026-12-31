# Briefing M2.21 · correzione dopo i passi 2 e 3 · qualita

| | |
|---|---|
| Branch | `sub/m2.21/qualita-3` |
| Base | `task/m2.21-la-riva` a `a76d546` |
| Verifica | QUICK: GREEN, 164 controlli; `save_,drain_to,cell_,riverside_s,riverside_m` 95 controlli |

## Che cosa ho fatto

`save_cleared_at_end` apriva la diga e si aspettava la fine del prologo. La fine ora è nella cella, e lo scenario la prova lì con tutte le garanzie di prima. In più prova che la diga non cancella il salvataggio e che questo passa alla riva. Con `--negative` falliscono ancora le due verifiche sul salvataggio.

Nessun file di gioco cambia. Il rosso era sfuggito perché il controllo rapido dei passi 2 e 3 non comprendeva gli scenari `save_`.

## Righe proposte per il Changelog

Nessuna: è una prova.

## Dubbi, scelte lasciate aperte, rischi

Nessuno.
