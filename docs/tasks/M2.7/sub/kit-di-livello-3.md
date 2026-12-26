# Briefing M2.7 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.7/kit-di-livello-3` · scena e script in `78c17ed`; Guida e briefing nel commit successivo |
| Base | `origin/task/m2.7-fuga-dai-tetti` a `328cb30` (passo 1 unito) |
| Passo dell'ordine | 3 · La scena dei tetti (§4.3), con le revisioni 1 e 2 (**S-10 e S-11 lette e applicate**) |
| Build e test | 0 avvisi · 662 test verdi (nel worktree) |
| Verifica di `qualita` | da fare. Controllo rapido mio: `tools\verify.ps1 -Quick` → QUICK: GREEN, 16 scenari, codice 0, partite di riferimento identiche, 1 min 42 s |

## Che cosa ho fatto

Nuova scena dei tetti di Woolgate in graybox, G0–G5, senza guardie, con la città della strada sotto (stessi nomi, posizioni e misure del prologo) e la sua scena visiva separata. `RooftopsLevel` collega soltanto: sezione `roofs` all'avvio, caduta → `Fail()`, asse del gatto, assi rotte nella resa, arrivo su G5. Nessun file esistente toccato salvo la Guida (§26.20): strada, casa e trappola non cambiano.

| File | Modifica |
|---|---|
| `levels/prologue/rooftops.tscn` (nuovo, `uid://cr4f7xq2wbm5d`) | Scena di gioco |
| `levels/prologue/rooftops_visual.tscn` (nuovo, `uid://bq7m2ktd5rx3h`) | Scena visiva (ADR-021) |
| `levels/prologue/RooftopsLevel.cs` (+ `.uid`, nuovo) | Collegamento del livello |
| `docs/tech/TECHNICAL_GUIDE.md` | Nuova ricetta §26.20 «Un tetto nella scena dei tetti» |

### Struttura della scena di gioco

```
Rooftops (RooftopsLevel)
├── Attempt         LevelAttempt, primo figlio: SectionsPath ../Sections, RestartSeconds 0,5, RestartFade 0,25, NavRegionPath ../World (Node3D: niente cottura)
├── Moon            come nella strada
├── World           la città della strada (vedi sotto), Node3D
├── Roofs
│   ├── BaleShed, TitheBarn, Chandlery   G0, G4, G5 (blocchi dal suolo alla quota)
│   ├── MarketGround                     suolo a ovest del prologo (X −45…−31), sotto G5
│   ├── Cover/      Hoist, Chimney1–3, FallenRidge, Dovecote
│   ├── Cornice/    North, Middle, South (cornicione di G2)
│   ├── Planks/     CatPlank, SoundPlank, RottenPlank, YieldingPlank (BreakablePlank + Shape + Sensor/Shape)
│   └── Edges/      25 SlipEdge (G0North … G5EastSouth)
├── FallZone        FallZone, X −50…45 · Z −35…25 · Y −10…4,2
├── Finish          Area3D su G5 (layer 4, maschera 2, non monitorabile)
├── Torches/        TorchAlley, TorchStreet, TorchGate (come nella strada)
├── Player          istanza di Player.tscn sul marcatore
├── CameraRig/IsoCamera, NoiseRings, Hud   come nel prologo
├── Sections/Roofs  LevelSection Id "roofs" (16,2; 4,4; −15), all'uscita dell'abbaino
└── Visual          istanza di rooftops_visual.tscn
```

La scena visiva ripete `World/*`, `Surfaces/*` (paglia, ghiaia, fango del vicolo), `Torches/*` (fiamme) con gli stessi nomi e posizioni globali del prologo, più `World/Door` (la porta del mercante sulla facciata) e `World/Dormer` (l'abbaino da cui si esce), `Roofs/*` con gli stessi nomi della scena di gioco, `Roofs/Marks/Mark1–3` (tacche dei ladri), `Environment` identico alla strada e `SilhouetteApplier`. Materiali: tetti `roof`, tegole `tiles` (più chiare, rossastre), assi `plank_sound` (chiara), `plank_rotten` (quasi nera), `plank_yielding` (giallastra), tacche `mark` (quasi bianche, leggera emissione). Nessuno shader nuovo.

### Tetti e varchi effettivi

| Tetto | Nodo | Pianta (X · Z) | Quota | Contenuto |
|---|---|---|---|---|
| G0 Tettoia delle balle | `Roofs/BaleShed` | 12…17 · −17…−12 | 4,4 | Sezione `roofs`; `CatPlank` verso G1 |
| G1 Drappiere | `World/HouseEast` | 5…15 · −11…−3 | 5 | `Hoist` 1,2 × 1,8 × 1,2 in (9; −5) |
| G2 Locanda | `World/HouseMid` | −7…3 · −11…−3 | 6 | Cornicione X 2,6…3, alto 0,6, aperto a Z −10,2…−9,0 e −4,8…−3,8; comignoli 0,9 × 1,6 × 0,9 in (0,5; −7,5), (−2,5; −5), (−5; −8) |
| G3 Rigattiere | `World/HouseWest` | −19…−10 · −11…−3 | 5 | `FallenRidge` 3 × 1,5 × 0,8 in (−12,5; −7), fuori dalla corsia di rincorsa X −19…−14 |
| G4 Granaio | `Roofs/TitheBarn` | −19…−14 · −22…−15 | 5 | `Dovecote` 1,4 × 2 × 1,4 in (−15,5; −20,5) |
| G5 Candelaio | `Roofs/Chandlery` | −35…−26 · −23…−15 | 5 | `Finish` su X −35…−26,8 (oltre la fascia est), Y 5…7 |

| Varco | Distanza, dislivello | Come si passa | Asse |
|---|---|---|---|
| G0 → G1 | 1 m, +0,6 | Salto; accanto, l'asse del gatto | `CatPlank`: X 12…12,8 (0,8 m), in salita da (Z −12,3; 4,22) sotto il piano di G0 al bordo di G1 (Z −11; 5); `HoldSeconds` 0 e `Break()` 1 s dopo l'avvio |
| G1 → G2 | 2 m, +1 | Solo dalle assi (il cornicione chiude il resto: +1,6) | `SoundPlank` Z −10,2…−9,0 (1,2 m, centro −9,6), `HoldSeconds` −1; `RottenPlank` Z −4,8…−3,8 (1,0 m, centro −4,3), `HoldSeconds` 0. Entrambe in salita da bordo a bordo, (X 5; 5) → (X 3; 6), pendenza 26,6° |
| G2 → G3 | 3 m, −1 | Salto del vicolo | — |
| G3 → G4 | 4 m, pari | Salto di corsa verso nord | — |
| G4 → G5 | 7 m, pari | Asse cedevole | `YieldingPlank` X −26…−19, Z −19…−18 (1,0 m), piana a quota 5, `HoldSeconds` 1,5 |

Le assi solida e marcia sono a Z −9,6 e −4,3 invece di −10 e −4: così non poggiano sulle fasce nord e sud di G1 (fascia 0,8 m da Z −11 e da Z −3). Il `Sensor` di ogni asse è una scatola alta 0,2 m appoggiata sull'asse e lunga quanto lei: il conto parte quando la capsula tocca l'asse, non quando passa accanto sul tetto.

**Tegole.** 25 `SlipEdge` (fascia 0,8 m, scatola da 0,3 m sotto il piano a 1 m sopra, `Outward` verso fuori, `MaxSpeed` 3, `RampSeconds` 1, `process_physics_priority` −1). Fasce nord e sud su tutta la larghezza, ovest ed est tra le due: nessuna sovrapposizione agli angoli (revisione 1.3). Interrotte dove poggiano le assi: G0 sud parte da X 12,8; G1 nord in due pezzi attorno a X 12…12,8; G1 ovest solo tra Z −9,0 e −4,8; G4 ovest e G5 est in due pezzi attorno a Z −19…−18. **Nessuna fascia** dove il bordo è un muro o un cornicione: G0 est (muro della casa del mercante, Z −16…−12; il metro aperto Z −17…−16 sta nella fascia nord) e G2 est (cornicione e assi).

**Tacche dei ladri.** Tre segni chiari (0,08 × 0,6 m) sul piano di G1 ai piedi dell'asse solida, a X 5,95, 6,15, 6,35 e Z −9,85: solo nella scena visiva.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rooftops.tscn` `Attempt` | `RestartSeconds` · `RestartFade` | 0,5 s · **0,25 s** | Ordine §4.3; la dissolvenza la sceglie il kit (vedi conto A5) |
| `rooftops.tscn` `Roofs/Edges/*` | `MaxSpeed` · `RampSeconds` · fascia | 3 m/s · 1 s · 0,8 m | Ordine §4.1, Design n. 6 §3 |
| `rooftops.tscn` `Roofs/Planks/*` | `HoldSeconds` | −1 solida, 0 marcia e gatto, 1,5 cedevole | Ordine §4.3 (con la revisione 2 il fattore del mestiere lo applica `BreakablePlank`, passo 2) |
| `rooftops.tscn` radice | `CatSeconds` | 1 s | Revisione 1.1 |
| `rooftops.tscn` | larghezze delle assi | solida 1,2 · marcia 1,0 · gatto 0,8 · cedevole 1,0 m; spessore 0,1 | Kit (Design n. 6 §2: «le misure definitive le fissa il kit»; «larga» la solida) |
| `rooftops.tscn` | cornicione | 0,4 × 0,6 m | Ordine §4.3 (0,6 m); spessore del kit |
| `rooftops.tscn` | ripari | vedi tabella; altezze 1,5–2 m | Kit: più alti del salto (0,9 m), nessuno ci sale |
| `rooftops.tscn` `FallZone` | cima | 4,2 m | Ordine §4.3 |

**Conto della ripartenza (A5, sotto 2 s).** Dalla caduta: la capsula entra nella zona quando i piedi scendono sotto 4,2 m, cioè dopo 0,2 m da G0 (0,20 s), 0,8 m da G1, G3, G4, G5 (0,40 s), 1,8 m da G2 (0,61 s). Poi `Fallen` nel passo fisico, `Fail()`, 0,5 s, dissolvenza in uscita 0,25 s, cambio di scena e due fotogrammi, dissolvenza in entrata 0,25 s; il giocatore ha i comandi già durante la dissolvenza in entrata. Dall'evento `Fallen` al controllo: 0,5 + 0,25 + caricamento (scena piccola, nessuna cottura di navigazione) ≈ 0,8–0,9 s; a schermo pieno ≈ 1,1 s. Anche contando la caduta da G2, sotto 1,8 s. Lo misura `roofs_restart_time` (passo 5).

## Portata del salto e scorciatoie

Numeri: spinta 4,2 m/s (§4.2, uguale per tutti i mestieri, revisione 2), gravità 9,8 m/s² (`physics/3d/default_gravity` per difetto, `PlayerController`), corsa 5,6 m/s, passo 3,2, furtivo 1,6 (`PlayerController`), capsula di raggio 0,35. Altezza del salto v²/2g = **0,90 m**. Tempo di volo fino a un dislivello h: t = (v + √(v² − 2gh)) / g. Portata massima di corsa con gli aiuti: 5,6 × (t + 0,12 s di tolleranza dopo il bordo) + 2 × 0,35 (capsula oltre il bordo di partenza e d'arrivo, stima larga).

| Andatura | In piano | 1 m più in basso | 0,6 m più in alto |
|---|---|---|---|
| Corsa, senza aiuti | 4,80 m | 5,89 m | 3,79 m |
| Corsa, con gli aiuti | 6,17 m | 7,26 m | 5,16 m |
| Passo, con gli aiuti | 3,83 m | — | — |

Coppie non collegate in avanti (distanza minima tra i bordi, anche in diagonale):

| Coppia | Distanza | Dislivello | Portata massima | Esito |
|---|---|---|---|---|
| G0 → G2 | 9,06 m | +1,6 | nessuna (oltre 0,9 m) | chiusa |
| G1 → G2 fuori dalle assi | 2 m | +1,6 (cornicione) | nessuna | chiusa |
| G1 → G3 | 15 m | 0 | 6,17 | chiusa |
| G2 → G4 | 8,06 m | −1 | 7,26 | chiusa, margine 0,80 m |
| G3 → G5 | 8,06 m | 0 | 6,17 | chiusa, margine 1,89 m |
| G4 → G5 senza asse | 7 m | 0 | 6,17 | chiusa, margine 0,83 m |
| G0, G1 → tetto del mercante | 0 / 2 m | +2,6 / +2 | nessuna | chiusa |
| ripari, cornicione | — | +1,5…+2 sopra il loro tetto | nessuna | nessuno ci sale (il cornicione, 0,6, sì: ma da lì si torna solo verso G1) |

Il varco di 4 m al passo resta sotto: 3,83 m con gli aiuti larghi (margine 0,17 m, da misurare in `roofs_careless`). **Una scorciatoia c'è: vedi il dubbio 1.**

## Come confrontare case e torce con il prologo (per `HarrowmereMapTests`, passo 5)

- **Case e città.** Per ogni nodo `World/<nome>` di `thepalestitch_prologue.tscn` di tipo `StaticBody3D` con figlio `Shape` (`Ground`, `HouseWest`, `HouseMid`, `HouseEast`, `WestOutbuilding`, `AlleyEnd`, `LeanTo`, `YardWallWest`, `YardWallEast`, `YardWallSouthWest`, `YardWallSouthEast`, `Parapet`, `StreetEndWest`, `StreetEndEast`, `Cart`, `CrateStack`, `Barrels`), `rooftops.tscn` ha `World/<nome>` con la **stessa riga `transform`** e una `BoxShape3D` della **stessa `size`**. Restano fuori `World/Door` (un `DoorLeaf` della casa) e la casa del mercante, che nel prologo è un `Node3D` di moduli.
- **Casa del mercante.** Nei tetti `World/MerchantHouse` è uno `StaticBody3D` con la **stessa `transform` del `Node3D` del prologo** (22; 0; −12) e una `Shape` con `transform` alzata di (0; 3,5; 0) e `size` (10; 7; 8): ingombro X 17…27, Z −16…−8, Y 0…7, cioè l'involucro dei moduli del prologo (muri a ±5 e ±4 dal centro, solaio del tetto con la cima a 7). Il test può ricavare l'ingombro del prologo dai moduli o confrontare con questi numeri.
- **Torce.** `Torches/TorchAlley`, `TorchStreet`, `TorchGate`: stessa `transform`, `light_energy`, `omni_range`, `light_color`, gruppo `stealth_light`, script `TorchFlicker` con `Depth`.
- **Luna.** `Moon` con la stessa `transform` e gli stessi numeri; `Environment` della scena visiva identico.
- Le scene visive ripetono gli stessi nomi sotto `World/` e `Torches/`: si possono confrontare allo stesso modo.
- Un modo semplice: leggere i blocchi `[node]` con la stessa funzione di `SceneSeparationTests.TypedNodes`, indicizzare per percorso, confrontare `transform` e la `size` della sotto-risorsa puntata da `shape`.

## Punto d'aggancio per il passo 4

- `RooftopsLevel.Finished` (evento C# `Action`), sollevato una volta nel passo fisico dopo l'ingresso del giocatore in `Finish`, se il tentativo non è finito; `RooftopsLevel.Reached` resta vero. Il passo 4 lo collega al cartello di fine graybox e al ritorno al menu (ed eventualmente a `Attempt.End()`).
- `HudPath` è già esportato e impostato (`Hud`); lo script non usa ancora l'HUD (nessun testo in questo passo).
- La caduta: `RooftopsLevel.OnCaught` blocca solo le gambe (niente cartello «preso», §4.4). Per il salto: `_Ready` di `RooftopsLevel` è il posto dove accendere `PlayerController.JumpEnabled`.
- Per gli scenari: `RooftopsLevel.CatPlank`, `Attempt` (`LevelAttempt`), `FallZone`, `Finish`, `Roofs/Planks/*`, `Roofs/Edges/*`, `Sections/Roofs` non si rinominano.

## Chiavi di testo proposte (le aggiunge il passo 4)

| Chiave | Inglese | Italiano |
|---|---|---|
| `ROOFS_OBJ_CHANDLER` | Reach the chandler's shop across the roofs | Raggiungi la bottega del candelaio sui tetti |
| `HINT_JUMP` | [Space] Jump. Running, you jump further. The shadow shows where you land. | [Spazio] Salta. Di corsa salti più lontano. L'ombra mostra dove atterri. |
| `HINT_STAMINA` | Running wears your breath. Walk, or keep still, to catch it. | La corsa consuma il fiato. Cammina o fermati per riprenderlo. |
| `HINT_PLANKS` | Dark, broken planks give at once. Look for the thieves' three marks. | Le assi scure e spezzate cedono subito. Cerca le tre tacche dei ladri. |
| `SAVE_PLACE_ROOFS` | The roofs of Woolgate | I tetti di Woolgate |
| `ROOFS_END_TITLE` · `ROOFS_END_BODY` | End of the graybox · The escape goes on in the next build. | Fine del graybox · La fuga continua nella prossima versione. |

(Proposte: i prefissi `HINT_`, `PROLOGUE_` sono già controllati da `LocalizationTests`; per `ROOFS_` il passo 4 valuti se aggiungerlo ai prefissi del test o usare `PROLOGUE_ROOFS_…`.)

## Test e scenari

Nessun test nuovo (gli scenari dei tetti sono del passo 5). Prova temporanea **non committata** (`dev/TmpRoofProbe.cs`, rimossa, `Scenarios.cs` ripristinato), con `ScenarioRunner` (salvataggi nella cartella degli scenari): la scena si carica senza righe `ERROR`/`WARNING`; è nella sezione `roofs`; il giocatore è sul marcatore (16,2; 4,40; −15); l'asse del gatto è intera a 0,5 s e rotta a 1,5 s, con la mesh nascosta; le 25 fasce hanno direzione e priorità −1; sul G5 `Reached` diventa vero; il giocatore sta sull'asse cedevole, sull'asse solida (in pendenza) e su G2. La caduta e le tegole non si possono provare finché il giocatore non implementa `IRoofWalker` (passo 2). Importazione: solo gli errori noti dei font `IMFellEnglish` alla prima esecuzione nel worktree. Controllo rapido verde, partite identiche.

## Righe proposte per il Changelog

### Aggiunto
- Scena dei tetti di Woolgate in graybox, `levels/prologue/rooftops.tscn` con la scena visiva `rooftops_visual.tscn` (M2.7, CR-050, D-50, D-52): tetti G0–G5 sulle case della strada, cornicione della locanda, ripari (argano, comignoli, colmo crollato, colombaia), assi solida, marcia e cedevole, asse d'esempio che un gatto fa crollare dopo 1 s, tegole ai bordi, caduta sotto 4,2 m con ripartenza in 0,5 s e dissolvenza di 0,25 s, tre tacche dei ladri accanto all'asse buona; case, vicolo e torce con gli stessi nomi, posizioni e misure del prologo.
- `RooftopsLevel`: sezione `roofs` all'avvio, caduta → `LevelAttempt.Fail()`, assi rotte nella resa, evento `Finished` all'arrivo su G5 (M2.7, CR-050).
- Guida §26.20: ricetta di un tetto (M2.7).

### Modificato
- Nessuno.

### Corretto
- Nessuno.

## Dubbi, scelte lasciate aperte, rischi

1. **Scorciatoia del vicolo (da decidere, mi fermo qui).** `World/AlleyEnd` del prologo (X −10…−7, Z −11…−10,5, cima a **4,5 m**) chiude il fondo del vicolo tra G2 e G3 e sta sopra la cima della zona di caduta (4,2): dall'angolo nord-ovest di G2 ci si lascia cadere sul muretto (−1,5 m, non è una caduta) e da lì si sale su G3 con un salto di 0,5 m. Il **salto del vicolo (3 m) si può evitare**. Non ho cambiato nulla: il muro è della strada (deve restare uguale, A7) e 4,2 è il numero dell'ordine. Possibili rimedi, da scegliere: (a) una seconda forma della `FallZone` sopra la cima di `AlleyEnd` (Y 4,5…4,7), cioè «il muretto conta come caduta»; (b) una `SlipEdge` sulla cima del muretto che spinge nel vicolo; (c) alzare la zona di caduta a 4,6 m solo in quel tratto; (d) accettarla come variante facile. (a) è il più semplice e non tocca i numeri dei tetti.

   **Risolto con la scelta (a) del committente, passo 3b (26 dicembre 2026).** Seconda forma della `FallZone`, nodo `FallZone/AlleyEndTop`: scatola 3 × 0,4 × 0,5 m centrata in (−8,5; 4,7; −10,75), cioè Y 4,5…4,9 su tutta la pianta del muretto (in locale (−6; 7,6; −5,75), perché la zona sta in (−2,5; −2,9; −5)). Il muretto e la quota 4,2 non sono cambiati. Altre sporgenze sopra 4,2 nel `World` copiato: solo `HouseWest` (cima 5), `HouseMid` (6), `HouseEast` (5), `MerchantHouse` (7), che sono i tetti stessi; `WestOutbuilding` e `LeanTo` arrivano a 4,0, i muri del cortile a 3,5, nessun'altra cima.
2. **G1 → G2 dal varco dell'asse marcia, dopo che è crollata.** Il varco nel cornicione resta aperto (1 m) e il dislivello è +1,0 m contro un salto di 0,90: per 0,1 m. La capsula (raggio 0,35) arriva al bordo con i piedi circa 0,12 m sotto la quota di G2; l'angolo di contatto stimato (circa 50°) supera i 45° del pavimento, quindi non dovrebbe salire, ma è il caso del §8 («la capsula può scavalcare uno spigolo»): va misurato in `roofs_no_shortcut` quando il salto c'è. Se sale, si riporta (non si ritocca la spinta).
3. **G3 «tegole su tre lati» (Design n. 6 §2)** contro «`SlipEdge` su ogni bordo» (ordine §4.3): ho seguito l'ordine, tegole su tutti e quattro i lati di G3.
4. **Fasce dove poggiano le assi.** Interrotte come chiede l'ordine: dove poggiava l'asse del gatto, dopo il crollo, resta un tratto di 0,8 m del bordo sud di G0 senza tegole, accanto al punto di salto naturale. Effetto piccolo, da vedere al playtest.
5. **Margini da misurare.** Asse cedevole: di corsa piena il giocatore la tiene circa 1,36 s dal primo contatto (capsula che entra a 0,35 m prima del bordo fino a 0,25 m oltre il bordo di G5), sotto 1,5 s (1,8 s per il Tagliaborse, revisione 2) con 0,14 s di margine; chi arriva senza piena velocità cade. Salto di 4 m al passo: 3,83 m di portata con aiuti larghi, margine 0,17 m. Li conferma il passo 5.
6. **Strade e cose basse senza collisione con la zona.** `LeanTo`, `WestOutbuilding` (cima 4) e i muri del cortile (3,5) stanno sotto 4,2: chi ci cade è preso, come vuole l'ordine.
7. **`NavRegionPath`** punta a `World`, che è un `Node3D`: `LevelAttempt` non trova una `NavigationRegion3D` e non cuoce nulla. Lasciato impostato perché un `NodePath` vuoto nell'editor tornerebbe `null` e `LevelAttempt` lo legge senza controllo.
8. **`RooftopsLevel` ha un `_PhysicsProcess`** (il contatore dell'asse del gatto chiesto dalla revisione 1.1 e l'arrivo su G5), acceso solo mentre serve. I componenti degli attori non sono coinvolti.
9. **Ordine al `ready`.** `RooftopsLevel` si collega al `ready` della radice in `_Ready`, dopo `LevelAttempt` (che si collega in `_EnterTree`), quindi entra in `roofs` solo se il tentativo non ha già avviato una sezione richiesta; se l'ordine fosse diverso, la doppia entrata è innocua (stessa sezione, nessuna riscrittura, asse del gatto armata una volta).
10. `RooftopsLevel.cs` non è ancora nella lista `Users` di `LevelAttemptContractTests` né la scena in `Scenes`: le regole le rispetta (attempt primo figlio, nessuna chiamata vietata); aggiungerli è del passo 5.
