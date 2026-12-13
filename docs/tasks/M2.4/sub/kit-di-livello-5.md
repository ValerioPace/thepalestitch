# Briefing M2.4 · passo 5 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-5` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `bd81009` (passi 1–4) |
| Passo dell'ordine | 5 · La casa in graybox: involucro, piani, stanze, superfici, zone, luci, marcatori |
| Build e test | (in corso) |
| Verifica di `qualita` | (in corso) |

## Schizzo quotato della pianta (prima di costruire)

Coordinate del mondo, in metri. Involucro di oggi: `World/MerchantHouse` 10 × 8 × 7 m, centro (22; 3,5; −12) → x 17…27, z −16…−8, y 0…7. La porta d'ingresso (`World/Door`, x 22, z −7,95) e `MerchantDoor`, `HintDoor` non si spostano. La griglia di D-24 cade sulle coordinate pari (22 e −12 sono pari): le linee di 2 m sono x 17, 19, … 27 e z −16, −14, … −8, la sotto-griglia è di 0,5 m. Nord in alto (z più negativo).

Muri perimetrali spessi 0,5 m **dentro** l'involucro, con la faccia esterna sul bordo di oggi: l'interno utile è x 17,5…26,5, z −15,5…−8,5. Piani: terreno 0…3 (solaio 2,5–3,0), primo 3…6 (solaio 5,5–6,0), sottotetto 6…7 **pieno** (solaio a 6,0 e due strati di copertura 6,0–6,5 e 6,5–7,0): non calpestabile, e la cima resta piatta a 7 m come oggi, così l'ombra della luna sul cortile non cambia.

```
PIANO TERRA (y 0)                                       x→
z     17  17,5        20,5 21       25   26,5 27
−16   +----------------------------------------+
      |  CUCINA        |  FONDACO (deposito)    |      vano a terra dietro la rampa:
−15,5 |  focolare      |  · · · · · · · · ·  ▓▓|      parte del fondaco
      |  con la brace  |                    ▓▓▓|  ▓ = RAMPA 2 × 3,6 m, x 25…27
−14   |  (x 18, z −12) |                ┌──╱╱╱╱|      bordo alto z −14 (y 3),
      |  tavolo        |                │SCALA  |      piede z −10,4 (y 0):
      |                |  balle di lana │ ╱╱╱╱ M|      sale verso nord, lungo il
−12   |                |  (ripari bassi)│ ╱╱╱╱ U|      muro est (M = assi lungo il
      |                 varco 1,0 m     │ ╱╱╱╱ R|      muro ×0,7, x 26,2…26,5);
−11   |                ⟩ (z −11)        │ ╱╱╱╱ O|      gradini 4–6 consumati
      |                |  paglia ×0,45  │piede  |      (z −11,3…−12,2): centro
−10,4 |                |                └───────|      ×1,6, x 25…26,2
      |                |                        |
−8,5  +----------------+--------[ PORTA ]-------+     porta: apertura 1,0 × 2,0
−8          partizione x 20,5…21     x 21,5…22,5       dietro l'anta di oggi (1,4 × 2,4)

PRIMO PIANO (y 3)
z     17  17,5        20,5 21       24,5 25  26,5 27
−16   +----------------------------------------+
      |  CAMERA        ⟩ CORRIDOIO (z −15,5…−13,5) |
−15   |◇ABBAINO        | porta camera (z −15,5…−14,5)  arrivo della rampa
      | (parete ovest, +------[porta]-----+----+ ← z −13,5…−13 (muro)
−13,5 |  y 4…5)        | STUDIO           |VANO|      porta studio x 21,5…22,5
      |                | candela          |sul |      con buco della serratura
      |  letto         | mercante seduto  |la  |      (dal corridoio)
      |  cassapanca    |  di spalle       |scala
      |                | scrittoio+registro|(vuoto
−8,5  |                |  ▦ finestra sbarrata  x 25…27, z −14…−10)
      +----------------+--------------------+----+
                        finestra a sud x 23,5…24,5, y 4…5 (sbarre piene)
```

| Elemento | Dove (mondo) | Note |
|---|---|---|
| Muri perimetrali (moduli `wall`, `wall_door`, `wall_window`) | sud z −8, nord z −16, ovest x 17, est x 27; piani y 0 e 3 | facce esterne = quelle di oggi; la sola apertura sul piano terra è la porta (coperta dall'anta di oggi); al primo piano la finestra sbarrata dello studio (sud, x 24) e l'abbaino (ovest, z −15), entrambe chiuse da un collider (sbarre, imposta dell'abbaino): da fuori il blocco resta pieno |
| Partizione cucina–fondaco | x 21 (20,5…21), y 0 | varco `wall_door` a z −11 |
| Rampa (`stair_ramp`) | x 25…27 (cammino 25…26,5), bordo alto z −14 a y 3, piede z −10,4 | 39,8°; testa libera: sopra la rampa il solaio manca (x 25…27, z −14…−10) |
| Solaio del primo piano (`floor`, y 3) | tutte le celle 2 × 2 tranne le due del vano | |
| Corridoio–studio | z −13,5 (−13,5…−13), x 21…25, y 3 | porta dello studio (`wall_door`) a x 22 con `DoorLeaf`, `PeepHole`, `KeyholeView` |
| Camera–corridoio/studio | x 21 (20,5…21), y 3 | porta della camera (varco) a z −15 |
| Studio–vano | x 25 (24,5…25), y 3 | più un `corner` a z −9…−8,5 |
| Sottotetto e copertura | `floor` a y 6 (gruppo `Attic`), `floor` a y 6,5 e 7 (gruppo `Roof`) | pieni: niente falde (le falde abbasserebbero la cima e cambierebbero l'ombra sul cortile) |
| Stanze (`InteriorZone`, `merchant_house`) | cucina, fondaco, scala (piano 0); corridoio, studio, camera (piano 1) | |
| Varchi (`InteriorOpening`) | ingresso (porta `World/Door`), cucina–fondaco, fondaco–scala, scala–corridoio, corridoio–studio (porta dello studio), corridoio–camera, abbaino (verso l'esterno, chiuso) | |
| Sezioni (`LevelSection`) | `house` (22; 0; −9,5), dentro la porta; `trap` (22,5; 3; −11,5), nello studio | in quest'ordine sotto `Sections` |
| Luci di gioco | candela dello studio (energia 1,0, raggio 4 m), brace della cucina (0,4, 2,5 m), con ombre (S3) | |

La pianta entra nell'involucro senza spostare la porta e senza alzare la casa.
