# Briefing M2.17 · passo 2 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.17/resa-grafica-2` · ultimo commit `3b96b47` |
| Base | `sub/m2.17/resa-grafica-1` |
| Passo dell'ordine | 2 · Scena |
| Build e test | 0 avvisi · 744 test verdi |
| Verifica | Controllo rapido sul task integrato `ec8be4e`: verde |

## Che cosa ho fatto

La veste è istanziata nella scena visiva. Le scatole grigie di case, ripari, cornicione e strisce restano nella scena, nascoste: sono le misure del generatore e il confronto con la strada.

| File | Modifica |
|---|---|
| `levels/prologue/rooftops_visual.tscn` | Nodo `Dressing`; scatole nascoste; mesh delle quattro assi; i tre materiali delle assi leggono il tono dei vertici |
| `shared/render/rules/RoofMesher.cs`, mesh | Cantonali entro 5 cm dal muro; via un filo scuro di 1 cm che tremolava sulla riga di colmo |
| `docs/tech/TECHNICAL_GUIDE.md` | §30.8 nuovo; una riga in §26.20 |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessuno nuovo in questo passo (vedi `qualita-4`).

## Righe proposte per il Changelog

Quelle del passo 1.

## Dubbi, scelte lasciate aperte, rischi

- Chi sposta una casa, una fascia, un riparo o un'asse deve rilanciare `tools/kitgen/roofs`; se lo dimentica, `roofs_dressing_matches_scenes` fallisce.
