# Briefing M2.11 · passo 3 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.11/resa-grafica-3` · ultimo commit: questo briefing |
| Base | `task/m2.11-interni-visibili` a `e7959cc` (passi 1 e 2 uniti) |
| Passo dell'ordine | 3 · Facciate vicine alla camera (S1 approvata dal committente il 16 dicembre 2026, milestone `321d88f`) |
| Build e test | 0 avvisi · 576 test verdi (nel worktree) |
| Verifica di `qualita` | vedi rapporto del Team Leader (controllo rapido in worktree separato) |

Eseguito dal Team Leader C in persona (sessione cloud senza strumento Agent), nel worktree `/home/claude/wt/m2.11-resa-grafica-3`.

## Che cosa ho fatto

`RoofReveal` ha la lista `Cut` dei muri perimetrali del suo piano: mentre il giocatore è dentro, quelli rivolti alla camera si tagliano a 1 m (parte alta sfumata con la copia solo ombra, copia bassa senza ombra al posto della parte sotto), collider intatti. Il taglio segue i quarti di giro della camera. In prima persona e dal buco della serratura (camera non ortografica) la casa torna intera subito. Due reveal che sfumano la stessa mesh: vale la sfumatura più alta.

| File | Modifica |
|---|---|
| `shared/render/RoofReveal.cs` | `Cut`, `CutHeight` (1 m), copie basse, muri rivolti alla camera letti a ogni fotogramma, sfumatura massima fra reveal, casa intera fuori dalla vista isometrica, copia solo ombra una sola volta per mesh; proprietà per gli scenari |
| `levels/prologue/prologue_visual.tscn` | `Cut` di `RevealGround` (18 muri `Ground/Wall{South,North,West,East}*`) e di `RevealFirst` (18 muri `First/…`) |
| `dev/RevealScenarios.cs`, `dev/Scenarios.cs` | scenario `prologue_facades_cut`; `prologue_house_reveal` esclude le parti alte tagliate dai suoi controlli «piano intero» |
| `docs/tech/TECHNICAL_GUIDE.md`, `docs/tech/ARCHITECTURE.md` | ricetta §26.16 (facciate basse, prima persona), §30.6, riga dello scenario in §30.7; riga della scena visiva |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `RoofReveal` | `CutHeight` | 1 m (sopra l'origine del muro, cioè il pavimento) | S1 |
| `RoofReveal` | soglia «rivolto alla camera» | prodotto scalare normale esterna · direzione orizzontale della camera > 0,2 | costante della resa (a 45° vale 0,71) |

## Misura del pavimento nascosto alla camera (A6)

Stima geometrica dello scenario: punti a 25 cm sul pavimento della stanza (rettangoli delle `InteriorZone`), raggio verso la camera ortografica (imbardata 45°, beccheggio −35°) contro le mesh visive disegnate e non sfumate (prima la scatola, poi i triangoli della mesh: la rampa non è la sua scatola). Giocatore al centro della stanza.

| Stanza | Prima del taglio (passo 2) | Dopo il taglio (passo 3) | Ipotesi: anche i muri interni del piano a 1 m |
|---|---|---|---|
| cucina | 97 % | 92 % | 61 % |
| fondaco | 79 % | 63 % | 60 % |
| camera | 100 % | 96 % | 51 % |
| studio | 96 % | 93 % | 63 % |
| corridoio | 99 % | 70 % | 37 % |
| media | 94 % | 83 % | — |

Lettura: il taglio delle sole facciate libera bene il corridoio e il fondaco, che stanno contro i muri sud ed est; cucina, camera e studio restano quasi interamente nascosti dai **muri interni** alti 3 m dal lato della camera (`KitchenWall*`, `ChamberWall*`, `StudyWall*`, `StairWall*`): a 35° un muro di 3 m nasconde circa 4,3 m di pavimento dietro di sé, più della larghezza di quelle stanze. L'ordine taglia solo le facciate: tagliare anche i muri interni del piano è una scelta del committente (colonna «ipotesi», non implementata). Anche un muro di 1 m nasconde circa 1,4 m dietro di sé.

## Test e scenari

- `prologue_facades_cut` (S1, A6), 17 controlli verdi: 18 muri per piano; in strada nulla tagliato; in cucina, fondaco, camera, studio e corridoio 9 muri tagliati (parte alta a trasparenza 1, copie basse visibili) e 9 interi; meno pavimento nascosto in ogni stanza e in media; dopo un quarto di giro della camera 9 muri tagliati, 4 in comune con prima; in prima persona la casa è intera subito e si riapre tornando alla vista isometrica; 142 corpi al loro posto; 39 copie basse, nessuna con ombra. Con `--negative` 7 controlli falliscono.
- `prologue_house_reveal`, `roof_reveal_fades_grey_blocks`, `lookdev_roof_lifts_inside`, `keyhole_is_only_a_look` verdi.

Costo: a dissolvenza ferma un prodotto scalare per 18 muri per fotogramma; durante 0,25 s l'aggiornamento delle mesh come al passo 2 più le parti alte (al più 2 reveal da confrontare per mesh). Sul PC si misura come al passo 2, entrando e girando la camera (Q/E).

## Righe proposte per il Changelog

### Aggiunto
- Facciate basse nel prologo: dentro la casa i muri perimetrali del piano rivolti alla camera si abbassano a 1 m e seguono i quarti di giro della camera; collider e ombre invariati (M2.11, CR-001, D-01, S1).

### Modificato
- In prima persona e dal buco della serratura la casa resta intera: i piani tolti e le facciate basse valgono solo nella vista isometrica (M2.11).

## Dubbi, scelte lasciate aperte, rischi

- **Muri interni** (vedi misura): con le sole facciate cucina, camera e studio restano coperti al 92–96 %. Proposta per il PM: estendere `Cut` ai muri interni del piano (stessa tecnica, solo dati nella scena), da decidere.
- **Casa intera fuori dalla vista isometrica:** non scritto nell'ordine come regola, ma necessario per la voce della checklist «guardare dal buco della serratura (prima persona invariata)»: dal corridoio, senza, il soffitto del primo piano (sottotetto) mancherebbe anche nella vista dalla serratura. Vale anche per la scena di prova (che però non ha prima persona nei suoi scenari).
- La porta d'ingresso (`World/Door`, fuori da `MerchantHouse`) resta alta nel muro sud tagliato; dentro casa di solito è aperta e quindi nascosta da `DoorLeaf`.
- La copia bassa è una scatola della sagoma del pezzo tagliato: va bene per i blocchi grigi; con le mesh dei moduli generati (M2.3) andrà rivista.
