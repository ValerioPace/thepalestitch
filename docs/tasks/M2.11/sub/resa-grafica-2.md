# Briefing M2.11 · passo 2 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.11/resa-grafica-2` · ultimo commit: questo briefing |
| Base | `task/m2.11-interni-visibili` a `ed42622` (passo 1 unito) |
| Passo dell'ordine | 2 · Casa del prologo: piani che si scoperchiano e sagoma |
| Build e test | 0 avvisi · 576 test verdi (nel worktree) |
| Verifica di `qualita` | vedi rapporto del Team Leader (controllo rapido in worktree separato) |

Eseguito dal Team Leader C in persona (sessione cloud senza strumento Agent), nel worktree `/home/claude/wt/m2.11-resa-grafica-2`.

## Che cosa ho fatto

Due `RoofReveal` sotto `World/MerchantHouse` della scena visiva del prologo (piano terra e primo piano) e un `SilhouetteApplier` nuovo che mette la sagoma sulle mesh del giocatore. Il gioco non cambia: tutto nella scena visiva, in `_Process`.

| File | Modifica |
|---|---|
| `shared/render/SilhouetteApplier.cs` (nuovo, con `.uid`) | `silhouette.tres` come `material_overlay` sulle mesh del gruppo `player`; rifatto quando il giocatore cambia |
| `levels/prologue/prologue_visual.tscn` | due `ext_resource` (script), nodi `World/MerchantHouse/RevealGround` e `RevealFirst`, nodo `SilhouetteApplier` in fondo |
| `dev/RevealScenarios.cs`, `dev/Scenarios.cs` | scenario `prologue_house_reveal` nel blocco `// M2.11` |
| `docs/tech/TECHNICAL_GUIDE.md` | §26.16 ricetta «interni visibili», §30.6 aggiornato, righe dei due scenari in §30.7 |
| `docs/tech/ARCHITECTURE.md` | §7.3: righe di `RevealGround`/`RevealFirst` e `SilhouetteApplier` nell'albero della scena visiva (l'Architettura non aveva una riga di `RoofReveal`) |

## Numeri introdotti o cambiati

Solo misure geometriche della resa, copiate una volta dalle `InteriorZone` (nessun numero di gioco):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `RevealGround` | posizione locale, `Size` | (0, 1,35, 0), (9, 3,1, 7) → mondo x 17,5–26,5, z −15,5…−8,5, y −0,2…2,9 | zone `kitchen`, `storeroom`, `stairs` (facce interne dei muri; il marciapiede a z > −8 resta fuori) |
| `RevealFirst` | posizione locale, `Size` | (0, 4,45, 0), (9, 3,1, 7) → y 2,9…6,0 | zone `corridor`, `study`, `chamber` (pavimento a 3 m) |
| entrambi | `Seconds` | 0,25 (default di `RoofReveal`) | Design n. 3 §3 |

Le due scatole non si toccano in altezza (2,9 m): sul pavimento del primo piano è attiva solo `RevealFirst`; sulla scala, sotto 2,9 m, `RevealGround`.

## Test e scenari

- `prologue_house_reveal` (A2, A3, A4), 14 controlli verdi: strada nulla sfumato; fondaco a metà dissolvenza dopo 0,125 s (0,50) e tutto sfumato a 0,3 s (primo piano, sottotetto, tetto a trasparenza 1, piano terra a 0); scala (y 1,61) come il piano terra; corridoio e camera con sottotetto e tetto a 1 e primo piano a 0; ritorno in strada con la casa intera; 142 corpi della casa al loro posto; 125/125 mesh sfumate con la copia solo ombra; sensore identico (scarto massimo 0,000) con il tetto e senza in fondaco, corridoio e camera; 5/5 mesh del giocatore con la sagoma, nessuna sulle guardie. Con `--negative` (reveal e applicatore disattivati) 7 controlli falliscono.

Costo: `RoofReveal` non fa nulla a dissolvenza ferma (ritorna prima del ciclo); durante 0,25 s aggiorna 126 + 60 geometrie per fotogramma. Sul PC si misura con il profilatore (*Debugger › Monitor › Process time*) entrando e uscendo dalla porta.

## Righe proposte per il Changelog

### Aggiunto
- Interni visibili nel prologo in graybox: entrando nella casa del mercante spariscono in 0,25 s i piani sopra quello del giocatore (primo piano, sottotetto, tetto), collider e ombre restano; in strada la casa è intera (M2.11, CR-001, D-01).
- Sagoma del personaggio dietro i muri anche nel prologo, con `SilhouetteApplier` (M2.11, D-01; passo 5 di M2.3 anticipato).

## Dubbi, scelte lasciate aperte, rischi

- In `Lifted` di `RevealGround` c'è anche la fiamma `House/Lights/Candle` (5 cm, sul tavolo dello studio a 3,85 m): senza, dal piano terra resterebbe sospesa nel vuoto. È un oggetto del primo piano fuori dall'albero di `MerchantHouse`; il nodo della fiamma non è modificato (solo il percorso nel `RoofReveal`). Se il PM preferisce, si toglie.
- I materiali trasparenti non scrivono la profondità: la sagoma non si disegna dietro i blocchi già sfumati, com'è giusto.
- Al primo `--import` di un worktree nuovo compaiono errori di caricamento dei font IM Fell (ordine d'importazione); non si ripetono nelle esecuzioni successive e non dipendono da questo passo.
