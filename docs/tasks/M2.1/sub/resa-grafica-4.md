# Briefing M2.1 · passo 4 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.1/resa-grafica-4` |
| Base | `task/m2.1-lookdev-procedurale` dopo i passi 2 e 3 (`7a7ed4a`) |
| Passo dell'ordine | 4 · Sagoma attraverso i muri e tetto che si scoperchia, solo nella scena di prova |
| Build e test | 0 avvisi · 529 test verdi (nel worktree); la scena si apre senza finestra senza righe `ERROR`/`WARNING` |
| Verifica di `qualita` | controllo rapido nel worktree `m2.1-qualita` (esito nel rapporto) |

Eseguito dal Team Leader nel ruolo `resa-grafica`.

## Che cosa ho fatto

Sagoma del personaggio dietro i muri (overlay tratteggiato osso al 40 %), tetto e piano superiore che svaniscono entrando in casa (0,25 s, collider e ombra conservati) e contorni a inchiostro sui salti di profondità. Nella scena di prova una casa 5 × 5 m fatta dei moduli generati (collider di `shared/level_kit/modules/` istanziati, mesh visive di `shared/render/modules/` sotto `Visual/World/MerchantHouse/{Ground,First,Attic,Roof}`), con una candela dentro.

| File | Modifica |
|---|---|
| `shared/render/silhouette.gdshader`, `silhouette.tres` | Nuovi: la sagoma |
| `shared/render/RoofReveal.cs` | Nuovo: scoperchia i gruppi visivi quando il giocatore entra; copie «solo ombra» |
| `shared/render/EngravingLook.cs` | La sagoma come `material_overlay` delle mesh del giocatore |
| `shared/render/hatch_screen.gdshader` | Contorni sui salti di profondità |
| `dev/scenes/LookdevAlley.tscn` | La casa (collider e visivi con nomi speculari), la candela `Torches/Candle`, il nodo `RoofReveal` |
| `docs/tech/TECHNICAL_GUIDE.md` §30.6 | Sagoma, tetti, contorni |

## Numeri introdotti o cambiati

Nessun numero di gioco. Resa: sagoma `opacity` 0,4, `rim` 0,55, `dash_px` 6; `RoofReveal.Seconds` 0,25 (bibbia §3), `Size` 4 × 3 × 4 m nella scena; contorni `contour_depth` 0,12 m, `contour_strength` 0,6. Candela della scena: energia 0,9, raggio 3 m (solo nella scena di prova).

## Test e scenari

Nessun test nuovo in questo passo: gli scenari della scena (sagoma, tetto, coerenza con il sensore) li scrive `qualita` al passo 5. Prova di resa nel cloud (llvmpipe): la casa scoperchiata mostra l'interno al buio con la pozza della candela; dietro il muro `Cover` la sagoma compare sul bordo del muro.

## Righe proposte per il Changelog

### Aggiunto
- Sagoma del personaggio attraverso i muri e tetti che si scoperchiano entrando, con collider e ombra conservati (M2.1, CR-001 prima parte, D-01), per ora nella sola scena di prova; contorni incisi sui salti di profondità.

## Dubbi, scelte lasciate aperte, rischi

- La sagoma al 40 % con bordo sottile è poco visibile su llvmpipe: sul PC va giudicata (parametri `opacity`, `rim` del materiale).
- In prima persona la sagoma non serve (si vede dagli occhi): resta attiva ma non compare, perché il corpo non è coperto dalla camera.
