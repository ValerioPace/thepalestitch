# Briefing M2.16 · passo 2b · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-2b` |
| Base | `task/m2.16-il-canale` a `a61734b` (con S-14) |
| Passo dell'ordine | Revisione 2 · solo resa |
| Build e test | 0 avvisi · 876 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 192 controlli, 2 min 37 s; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Il Canale non sembra più una mappa: muri di pietra alti sul lato lontano, si vede solo il tratto in cui si è con i suoi capi, l'acqua scorre verso la diga.

| File | Modifica |
|---|---|
| `shared/render/StretchReveal.cs` | Mostra solo il tratto in cui si è; toglie una faccia che coprirebbe il ladro |
| `stone_courses.gdshader`, `running_water.gdshader` | Corsi di pietra; strisce d'acqua nel verso della discesa |
| `canal_visual.tscn` | Riordinata per tratti: il file è riscritto quasi per intero, ma nessuno lo aveva ancora aperto nell'editor |
| `CanalLevel.cs`, scenari | Cercano fili e assi nel loro tratto |

`canal.tscn` non cambia: collider, luci di gioco e numeri sono quelli del passo 2.

![Bivio dell'Infermeria, quattro rotazioni](../immagini/bivio-infermeria.jpg)

![La diga, quattro rotazioni](../immagini/la-diga.jpg)

## Test e scenari

- `canal_man_is_seen` ora percorre tutto il Canale: 1.648 sguardi, mai coperto. La prima stesura dei muri lo copriva ai piedi vicino alla vasca; da lì la regola della faccia che sfuma.
- `canal_shows_only_here`: dal bivio dell'Infermeria si vedono i cinque passaggi che vi si aprono e nient'altro.
- Con `--negative` falliscono entrambi.

## Righe proposte per il Changelog

### Aggiunto
- Canale: muri di pietra, buio oltre il tratto in cui si è, acqua che scorre (M2.16, CR-065).

## Dubbi, scelte lasciate aperte, rischi

- A un bivio ogni tratto si vede per intero, fino a 14 m: dove porta non si capisce, quanto è lungo sì.
- Gli anelli sono piccoli anelli color ruggine sullo zoccolo: si leggono da vicino, poco da lontano.
- Il costo in tempo di fotogramma non è misurato: va fatto sul PC.
