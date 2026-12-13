# Briefing M2.9 · passo 2 · qualita

| | |
|---|---|
| Branch | `sub/m2.9/qualita-2` · ultimo commit: quello di questo briefing (codice in `678eae0`) |
| Base | `task/m2.9-sensi-su-piu-piani` a `b9870ae` (senza il passo 1, come da ordine) |
| Passo dell'ordine | 2 · Scena a due livelli, scenari della fascia, misura C-2 «prima» |
| Build e test | 0 avvisi · 482 test verdi (nessun test unitario nuovo) |
| Verifica | Controllo rapido sulla punta del passo (`--scenarios=interior_playability_reference,floor_,load_twelve_actors`): partite identiche, `load_twelve_actors` verde, nessuna riga `ERROR`/`WARNING`; **8 controlli `floor_*` rossi come atteso** (manca il passo 1). Con i file del passo uniti alla punta del passo 1: 18/18 verdi; con `--negative`: tutti e 7 gli scenari rossi |

Passo eseguito dal Team Leader in persona (sessione cloud senza strumento Agent), in un worktree separato da quello del passo 1.

## Che cosa ho fatto

Una scena di prova a due livelli con ballatoio, vano e rampa; sette scenari della fascia e delle tappe per piano; il misuratore del passo riporta byte allocati e raccolte del GC.

| File | Modifica |
|---|---|
| `dev/scenes/FloorsSmoke.tscn` (nuova) | Pavimento 20 × 12 m; ballatoio sulla metà nord (solaio 0,5 m, calpestio a 3,0 m) con vano 4 × 2 m (x −2…2, z −4…−2); rampa 2 × 3,6 m a cuneo come il modulo di M2.4 (corpi propri, gradini solo disegnati) tra due cordoli alti 1 m; luci `stealth_light` con ombre sopra il ballatoio e sopra la rampa; `LevelAttempt` con la `NavigationRegion3D` e `RestartSeconds` 600 (nessuna ripartenza durante gli scenari); `Player.tscn`, `Watchman.tscn` di piantone sotto il vano, `CameraRig` per F6 |
| `dev/FloorScenarios.cs` (nuovo) | I sette scenari `floor_*`; `RaiseGaze`/`LowerGaze`/`StoreyTolerance` per riflessione, così il file compila sulla punta senza il passo 1 (il passo 5 passa alle chiamate dirette) |
| `dev/Scenarios.cs` | Blocco `// M2.9` con i sette scenari |
| `dev/StepMeter.cs` | Byte allocati per passo (`GC.GetAllocatedBytesForCurrentThread`): attori, sensore, replica dell'udito, resto del thread principale; esclusi i byte del misuratore |
| `dev/LoadScenario.cs` | Solo il resoconto: byte per passo e raccolte per generazione nel tempo misurato; nessun controllo nuovo |

## Scenari (sulla punta del passo 1)

| Scenario | Allestimento | Verde | `--negative` |
|---|---|---|---|
| `floor_below_does_not_feel_above` | Guardia sotto il vano girata a nord; giocatore in piedi sul ballatoio a 1,8 m in pianta, linea alla testa libera dal vano (precondizione verificata con un raggio) | Mai `Felt` in 5 s, sospetto 0 | `RaiseGaze(100)`: sentito, sospetto 1 |
| `floor_below_does_not_see_above` | Guardia sotto il vano rivolta al giocatore illuminato sul ballatoio a 2,8 m; ginocchia (+1,83 m, in fascia) dietro al bordo del solaio | Verdetto `Nothing`, niente periferia, sospetto 0 | `RaiseGaze(100)`: `Recognised`, allarme |
| `floor_same_storey_sees` | Guardia e giocatore sul ballatoio, 4 m, illuminato | Allarme dopo 0,05 s | Fascia chiusa (`RaiseGaze(−3)`): nessun allarme |
| `floor_stairs_within_band_sees` | Giocatore a metà rampa (testa +1,56 m), guardia ai piedi | Allarme dopo 0,10 s | Fascia chiusa: nessun allarme |
| `floor_bump_same_storey_only` | Giocatore sul ballatoio a 0,85 m in pianta, linea al petto libera; poi a terra accanto | Sopra: nessun urto; a terra: urto | `RaiseGaze(100)`: urto anche sopra |
| `floor_raised_gaze_sees_above` | Come sopra, `RaiseGaze(8)` poi `LowerGaze()` poi di nuovo `RaiseGaze(8)` | `Recognised`, poi `Nothing`, poi allarme | Senza `RaiseGaze`: nulla |
| `floor_guard_climbs_to_a_noise` (S2) | Rumore (20 m, oltre il solaio) sul ballatoio proprio sopra la strada della guardia verso la rampa (0,8 m in pianta) | Primo sguardo attorno dopo 11,7 s a quota 3,00 m | `StoreyTolerance` 100 (copia dell'archetipo): si ferma sotto, quota 0 |

**Prova che possono fallire** (sulla punta del task, senza il passo 1): rossi `floor_below_does_not_feel_above` (sentito, sospetto 1), `floor_below_does_not_see_above` (`Recognised`, allarme), `floor_bump_same_storey_only` (urto sopra), `floor_raised_gaze_sees_above` (contratto assente; abbassato resta `Recognised`), `floor_guard_climbs_to_a_noise` (sguardo attorno a quota 0, 1,2 m sotto il punto). Verdi anche prima, come devono: `floor_same_storey_sees`, `floor_stairs_within_band_sees`.

## Misura C-2 «prima» (`load_twelve_actors`, punta `b9870ae` + misuratore, Linux cloud, 60 s, 3600 passi)

| Voce | Media | p95 | Max |
|---|---|---|---|
| Raggi per passo, tutti | 10,2 | 22 | 48 |
| · percezione | 7,00 | 14 | 22 |
| · udito | 0,33 | 0 | 15 |
| · sensore di luce | 2,88 | 14 | 21 |
| Raggi per attore per passo | 0,850 | 1,833 | 4 |
| Byte per passo, attori | 1868 | 3808 | 5760 |
| · sensore di luce | 461 | 1896 | 3424 |
| · udito (replica del misuratore, stesse chiamate) | 258 | 0 | 186 496 (primo rumore: compilazione JIT) |
| · resto del thread principale | 753 | 632 | 90 976 |
| Raccolte nei 60 s | gen0 0 · gen1 0 · gen2 0 | | |
| ms attori + sensi | 0,412 | 0,652 | 2,476 |

Budget dei raggi verde (0,85 ≤ 1,3; 48 ≤ 72), determinismo verde.

## Righe proposte per il Changelog

### Aggiunto
- Scena di prova a due livelli `dev/scenes/FloorsSmoke.tscn` e scenari `floor_*` della fascia verticale e delle tappe per piano (M2.9, D-43, S2), ciascuno rosso con `--negative`.
- Byte allocati per passo e raccolte del GC nel resoconto di `load_twelve_actors` (M2.9, C-2, CR-059): riportati, non controllati.

## Dubbi, scelte lasciate aperte, rischi

- **Negativi degli scenari «vede».** L'ordine dice che ogni `--negative` chiama `RaiseGaze(100)`; per gli scenari che devono vedere (stesso piano, metà rampa) alzare lo sguardo non cambia nulla. Il loro negativo **chiude la fascia** (`RaiseGaze(−3)`); quello dello sguardo alzato non lo alza; quello di S2 porta la tolleranza di piano a 100 m. Deviazione dichiarata.
- **Raccolte «nei 30 s».** Il carico misura 60 s (`LoadSeconds`): le raccolte sono riportate sui 60 s misurati.
- **Rampa con cordoli.** Senza cordoli la guardia tentava di salire la rampa dal fianco, dove il cuneo è alto meno di 0,3 m, e restava contro lo spigolo: la mesh di navigazione lo considera calpestabile, il `CharacterBody3D` non sale il gradino. Nella scena di prova i cordoli lo impediscono; nella casa di M2.4 la rampa va controllata allo stesso modo (segnalato per M2.5, nessun file del livello toccato).
