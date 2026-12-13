# Briefing M2.4 · passo 5 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-5` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `bd81009` (passi 1–4) |
| Passo dell'ordine | 5 · La casa in graybox: involucro, piani, stanze, superfici, zone, luci, marcatori |
| Build e test | 0 avvisi · 461 test verdi (nel worktree) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita` (rapporto finale) |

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

## Che cosa ho fatto

Eseguito dal Team Leader B nel ruolo di `kit-di-livello` (Agent non disponibile), nel worktree `/home/claude/wt/m2.4-kit-5`. Le due scene sono generate da uno script del Team Leader fuori dal repository e inserite **puntualmente** al posto del blocco `World/MerchantHouse` (nella scena di gioco e in quella visiva), più le righe nuove in fondo (`House`, figli di `Sections`) e lo script `DoorLeaf` sul nodo esistente `World/Door`. Nessun nodo esistente è spostato o rinominato.

| Commit | Contenuto |
|---|---|
| `534d03f` | Lo schizzo quotato qui sopra, prima di costruire |
| `48c10c0` | **Primo controllo** (§4.5): il blocco sostituito dall'involucro vuoto in moduli (muri perimetrali dei due piani, porta d'ingresso in `wall_door` dietro l'anta di oggi, sottotetto e copertura pieni), porta chiusa |
| successivo | La casa completa: partizioni, rampa, solaio del primo piano, arredi, stanze, varchi, superfici, luci, buco della serratura, registro, marcatori, abbaino, sezioni |

| File | Modifica |
|---|---|
| `levels/prologue/thepalestitch_prologue.tscn` | `World/MerchantHouse` (Node3D) con `Ground`, `First`, `Attic`, `Roof`: 128 moduli istanziati e 14 arredi o chiusure come `StaticBody3D`; `World/Door` con `DoorLeaf` (`VisualPath` = `Visual/World/Door`); nodo `House` (`Rooms`: 6 `InteriorZone`; `Openings`: 7 `InteriorOpening`; `Surfaces`: 4 `SurfaceZone`; `Lights`: `Candle`, `Embers`; `Keyhole` `PeepHole` con `KeyholeView`; `Ledger` `Interactable`; `Merchant/Chair`, `Merchant/Ledger`, `Merchant/Head`; `Dormer` `LevelExit`); `Sections/House` (`house`) e `Sections/Trap` (`trap`), in quest'ordine |
| `levels/prologue/prologue_visual.tscn` | Lo stesso albero di `World/MerchantHouse` in blocchi grigi (materiali grigi di oggi: `merchant`, `timber`, `straw`, `lowwall`, `door`), la rampa come `PrismMesh`, la testa a blocco `World/MerchantHouse/First/Study/MerchantHead`; `House/Surfaces` (paglia, assi) e `House/Lights` (fiamme). Nessuna luce |
| Guida §23.5, §26.13 (nuova) · Architettura §7.3 | La casa nelle due scene, ricetta della stanza |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `House/Lights/Candle` | energia, raggio, ombre | 1,0 · 4 m · sì | S3 |
| `House/Lights/Embers` | energia, raggio, ombre | 0,4 · 2,5 m · sì | S3 |
| `House/Surfaces/Straw` | `Surface` | paglia ×0,45 | §4.5 |
| `House/Surfaces/StairBoards` | `Surface`, priorità | assi ×1,25 · 1 | §4.5 |
| `House/Surfaces/WornSteps` | `Surface`, priorità, dove | `CreakingWood` ×1,6 · 2 · gradini 4–6 (z −11,3…−12,2), x 25…26,2 | §4.5, S4; quali tre gradini e la larghezza delle strisce sono **scelte mie** |
| `House/Surfaces/StairWallSide` | `Surface`, priorità, dove | `WallWood` ×0,7 · 3 · striscia di 0,3 m lungo il muro est, tutta la rampa | §4.5, S4; larghezza mia: chi rasenta il muro (centro a 0,35 m) ci sta, chi sale al centro no |
| Arredi | misure e posizioni | vedi scena (balle alte 1 m, ripari bassi) | scelte mie, nel perimetro della pianta |

## Test e scenari

Controlli fatti da chi produce (la verifica è di `qualita`):

- **Primo controllo, involucro vuoto (`48c10c0`):** `playability_reference` e `playability_careless` (7 percorsi × 10 semi, prologo e cortile) **identici seme per seme**; `prologue_reachability` 385 m² come prima, piani a 3 m e 6 m a 0 m².
- **Casa completa:** di nuovo 7 × 10 identici, 385 m², `scenes_load` e `prologue_is_wired_with_the_kit` verdi; 461 test verdi.
- **Scala** (script temporaneo fuori dal repository, porta aperta): dal piede (25,75; 0; −9,2) camminando verso nord il giocatore sale a y 3,00 e arriva nel corridoio (z −15,1); tornando verso sud scende fino a terra senza mai staccarsi dal suolo.
- **Raggiungibilità a porta aperta** (mesh di prova come quella di `ReachabilityMap`): cucina, fondaco, piede della scala, corridoio e camera raggiungibili dalla partenza; studio **solo** con la porta dello studio aperta; sottotetto, tetto, retro della casa e il ripiano sopra il piede della rampa no.

## Righe proposte per il Changelog

### Aggiunto
- La casa del mercante in graybox, costruita con il kit modulare: fondaco con le balle di lana, cucina con la brace, scala con tre gradini consumati, corridoio sul vano, studio con il mercante, il registro e la candela, camera con l'abbaino; stanze, varchi, sezioni `house` e `trap` (M2.4, CR-014, Design n. 4 §2).

### Modificato
- `World/MerchantHouse` da blocco pieno a involucro in moduli, con le stesse facce esterne: partite di riferimento invariate (M2.4).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Nessuna falda.** Il §4.5 chiede «solaio e falde»; con la cima a 7 m piatta come oggi (e niente oltre: il piano d'ombra della luna lo permetterebbe solo in una fascia a nord-est) le falde non entrano senza abbassare la cima, cosa che cambierebbe l'ombra sul cortile. Il sottotetto è pieno (solaio a 6 m e due strati di copertura fino a 7 m). Il modulo `roof_pitch` resta disponibile per M2.3/M2.7.
- **L'abbaino** è una finestra alta (davanzale a 1 m dal pavimento) nella parete ovest della camera, chiusa da un'imposta `DoorLeaf` (`DormerShutter`): un abbaino vero sul tetto non c'è, perché il tetto è piatto. Si vede dal corridoio attraverso la porta della camera, sulla stessa linea.
- **La finestra sbarrata** dello studio ha le sbarre come un collider pieno: la luce della candela non esce e da fuori non si vede dentro, come con il blocco di prima.
- **Le chiavi dei prompt** (`PROMPT_KEYHOLE`, `PROMPT_LEDGER`, `PROMPT_DORMER`) le scrive il passo 6 con il CSV: qui i tre interagibili hanno il prompt predefinito, perché `LocalizationTests` non ammette chiavi mancanti nel CSV.
- **Pavimenti del primo piano** senza `SurfaceZone` (contano come selciato ×1,0): la pianta non dice di che cosa sono.
- **Come si entra nello studio** non è nell'ordine (§4.4 e §4.6 parlano solo di buco della serratura e registro): la porta dello studio è un `DoorLeaf` chiuso; il passo 6 deve decidere quando si apre.
