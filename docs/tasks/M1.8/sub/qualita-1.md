# Briefing M1.8 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m1.8/qualita-1` · ultimo commit `<hash>` (vedi rapporto del Team Leader) |
| Base | `task/m1.8-kit-di-livello` · `bfea953` |
| Passo dell'ordine | 1 · Misure del «prima» |
| Build e test | 0 avvisi · 291 test verdi (nel worktree) · 163 controlli degli scenari |
| Verifica di `qualita` | VERIFY GREEN prima e dopo l'aggiunta dello scenario di misura (vedi sotto); criteri del passo: tutti verificati |

## Che cosa ho fatto

Misure del «prima» per M1.8 sulla punta `bfea953` e uno scenario di sola misura che conta i rumori emessi fuori dal passo fisico. Nessun cambio al gioco, nessuna partita rigenerata.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/LevelKitScenarios.cs` | Nuovo. `NoisesOutsidePhysicsBefore`: gioca 3 partite del percorso di riferimento (semi 1000, 8919, 16838), si iscrive a `NoiseBus.Emitted`, conta le emissioni con `Engine.IsInPhysicsFrame()` falso e vero. Il controllo passa se le partite sono state giocate: è una misura |
| `thepalestitch_project/dev/Scenarios.cs` | Solo la registrazione, in un blocco `// M1.8` |

## Numeri introdotti o cambiati

Nessuno.

## Misure del «prima» (punta `bfea953`, difficoltà normale, progressione 0, prologo, `--fixed-fps 144`)

### Verify completo (prima dell'aggiunta)

Durata 5 min 17 s (15:18:28–15:23:45, con reimportazione). Build OK, 0 avvisi; **291 test** passati, 0 falliti; **162 controlli** degli scenari passati, 0 falliti; avviso Jolt (#110724) tollerato: 1; **VERIFY: GREEN**. Partite di riferimento: «10 games identical» per ciascuno dei quattro percorsi.

### Banco a 50 semi (`--runs=50`, semi 1000 + i × 7919)

| Percorso | Riusciti | Soglia D-09 | Partite di riferimento | Cause dei fallimenti |
|---|---|---|---|---|
| Riferimento | **46/50 (92 %)**, tempo medio 55,8 s | ≥ 80 % | 50 identiche | 2 × `Recognised` alla serratura, 1 × `LitTorsoFar` verso le casse, 1 × `Shape` mentre lascia passare la guardia |
| Negligente: fermo in strada | **0/50 (0 %)** | ≤ 10 % | 50 identiche | 50 × `Shape` |
| Negligente: dritto alla porta | **0/50 (0 %)** | ≤ 10 % | 50 identiche | 50 × `LitTorsoFar` |
| Negligente: accucciato sotto la torcia | **0/50 (0 %)** | ≤ 10 % | 50 identiche | 50 × `Recognised` |

Durata del banco (quattro percorsi × 50 semi): circa 1 min 30 s (15:24:10–15:25:40). Questi sono i numeri di riferimento per A9 (±5 punti: riferimento 87–97 % cioè 44–48 riusciti su 50; negligenti sempre ≤ 10 %).

### Mappa di raggiungibilità (`prologue_reachability`)

**385 m²** misurati (l'ordine cita 382; il controllo accetta 382,5 ± 15). Tutti i controlli verdi: vicolo e cortile raggiungibili, sette punti irraggiungibili. Immagine prodotta dallo scenario in `verify-report/prologue_reachability.png` (non versionata). Il valore di partenza per A3 è dunque 385 m² con questa mappa, non 382: il passo 6/7 deve restare uguale a 385 (stessa forma).

### Rumori fuori dal passo fisico (FIX-007, il «prima»)

Scenario `noises_outside_physics_before`, 3 partite del percorso di riferimento, tutte riuscite:

| Seme | Esito | Rumori nel passo fisico | Rumori **fuori** dal passo fisico |
|---|---|---|---|
| 1000 | riuscito, 51,8 s | 43 | 3 |
| 8919 | riuscito, 56,1 s | 44 | 3 |
| 16838 | riuscito, 58,1 s | 46 | 3 |
| **Totale** | | 133 | **9** (tutti `Tool`: la serratura) |

Atteso > 0: confermato. Il passo 8 deve portarlo a 0. Nota: `NoiseBus.Emitted` scatta solo se il raggio mascherato supera 0,05 m; se la campana copre del tutto la serratura l'emissione non viene contata (fuori dalla misura, non cambia il verdetto).

### Verify dopo l'aggiunta dello scenario

Vedi la sezione «Verify con lo scenario di misura» in fondo.

## Contratto di `PrologueLevel` usato da `dev/`

Cercato con grep su tutto `dev/*.cs` (`GetNode`, `GetNodeOrNull`, `FindChild`, stringhe di percorso, `typeof(PrologueLevel)`, riflessione). Nessun `FindChild`; una sola riflessione.

### Percorsi di nodo (relativi alla radice della scena del prologo, `c.Scene`)

| Percorso | Tipo atteso | Dove | Per che cosa |
|---|---|---|---|
| `World` | `Node3D` | `Scenarios.cs:84` (`prologue_reachability`), `PerceptionScenarios.cs:207` (`search_points_are_reachable`) | radice dei collider statici per la mappa di raggiungibilità (`ReachabilityMap.Build`) |
| `World/AlleyEnd/Shape` | `CollisionShape3D` con `BoxShape3D` | `AlertScenarios.cs:267` | fondo del vicolo (faccia del muro di fondo) |
| `Surfaces/AlleyMud/Shape` | `CollisionShape3D` con `BoxShape3D` | `AlertScenarios.cs:266` | rettangolo del fango nel vicolo (**non citato dall'ordine**) |
| `SearchPoints/AlleyDeep` | `Node3D` (Marker3D) | `AlertScenarios.cs:330` | punto più profondo del vicolo, per la sonda di luce e la distanza della guardia |
| `MerchantDoor` | `Interactable` | `Scenarios.cs:161`, `Scenarios.cs:205` | `Interact(player)` per avviare la serratura; il suo `Interacted` è collegato dal livello |
| `Hud` | `Hud` | `ScenarioContext.cs:35` (`c.Hud`) | `VisibleHintKey`, `SetBell(bool)`, `EyeValue`, `StanceText`, `AlertText`, `PromptText` |

Aggiunta di nodi dall'esterno: `AlertScenarios.cs:334` aggiunge `AlleyDeepProbe` (un `Node3D` con `LightSensor`) come figlio della radice della scena.

### Membri di `PrologueLevel` (tipo `PrologueLevel`, cast di `c.Scene`)

| Membro | Visibilità | Dove | Per che cosa |
|---|---|---|---|
| `DoorOpened` (bool) | pubblico | `PlayabilityBench.cs:321` (`Bot.Done`) | fine del percorso di riferimento: criterio di successo di ogni partita del banco |
| `BellRinging` (bool) | pubblico | nessun uso in `dev/` oggi | citato dall'ordine; da conservare |
| `SecondsToBell` (float) | pubblico | nessun uso in `dev/` oggi | citato dall'ordine; da conservare |
| `OnAlarm(Node)` | **privato**, d'istanza, per riflessione | `Scenarios.cs:225` (`caught_then_quit_stays_in_menu`): `typeof(PrologueLevel).GetMethod("OnAlarm", NonPublic|Instance).Invoke(level, new object[]{ guard })` | simula la cattura come fa il livello; nome, visibilità e firma `(Node)` sono il contratto |
| `After(double, Action)` | privato | nessun uso in `dev/` (nessuna riflessione) | citato dall'ordine; la sua funzione (il timer figlio del livello che muore con esso, FIX-014) è osservata da `caught_then_quit_stays_in_menu`: 6 s dopo l'uscita al menu non deve ripartire il livello |
| `PrologueLevel` come tipo | pubblico | `PlayabilityBench.cs:307,317`, `Scenarios.cs:225` (`using ThePaleStitch.Levels.Prologue`) | namespace `ThePaleStitch.Levels.Prologue` e nome classe |

### Altro che `dev/` legge dalla scena del prologo, senza passare dal livello

| Che cosa | Dove | Contratto |
|---|---|---|
| Gruppi `PlayerController.Group` e `Watchman.Group` | `ScenarioContext.cs:33-34`, `DebugOverlay.cs:129-187` | giocatore e guardia sono nei loro gruppi, istanziati nella scena |
| `Routes.Prologue` | tutti gli scenari (`c.Load`) | `res://levels/prologue/thepalestitch_prologue.tscn` come scena corrente (`Tree.CurrentScene`) |
| Effetti del livello osservati: `PrologueLevel` imposta `NoiseBus.AmbientMask`, il suggerimento `HINT_LOCKPICK` all'HUD, `HINT_BELL` dal `Hud.SetBell`, l'allarme (`GameEvents.AlarmRaised`) e il riavvio dopo 4 s | `lock_hint_survives_bell`, `hud_follows_game_events`, `sneak_is_a_toggle`, `caught_then_quit_stays_in_menu` | il suggerimento della serratura compare 0,5 s dopo `Interact`; il banner di cattura e il riavvio |
| `Guard.SearchPoints`, `PatrolPath` | `PerceptionScenarios.cs:143,208-209` (`SearchPoints` della guardia: almeno 8, tutti raggiungibili) | il contratto `PatrolPath`/`SearchPath` della guardia verso la scena (ordine §4.1) |
| Stato `Busy` del giocatore alla serratura | `sneak_is_a_toggle` (`Stance.Busy`, `BusyVisibility` = 1; `move_back` annulla) | il livello mette il giocatore in `Busy` e lo restituisce a `Sneak` all'annullamento |

Il `ReachabilityMap` e `QuietPrologue`/`HidePlayer` non usano altri percorsi. `dev/` non usa `PlayerPath`, `RigPath`, `HudPath`, `DoorPath`, `NavRegionPath` né `BellEvery`, `BellSeconds`, `LockNoiseRadius`, `LockNoiseEvery` (proprietà `[Export]` del livello): il passo 6 le può spostare sui componenti senza rompere `dev/`.

## Test e scenari

Aggiunto `noises_outside_physics_before` (FIX-007, misura): nessun controllo che possa fallire oltre «le partite sono state giocate». Il passo 8 lo sostituisce con `noises_are_emitted_in_physics`, che richiede 0 (e che dovrà poter fallire: oggi darebbe 9 su 3 partite, quindi fallirebbe).

## Righe proposte per il Changelog

### Aggiunto
- Scenario di misura `noises_outside_physics_before`: conta i rumori emessi fuori dal passo fisico (il «prima» di FIX-007) (FIX-007, M1.8).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- L'area raggiungibile misurata è **385 m²**, non 382 come scrive l'ordine; il codice di `dev/` accetta 382,5 ± 15. Lo scenario non confronta la forma, solo l'area e i sette punti irraggiungibili: per «stessa forma» (A3) i passi successivi possono confrontare l'immagine prodotta dallo scenario, oppure il PM può chiedere un controllo in più a `qualita`.
- Nessuna riga è stata aggiunta a `docs/tasks/PC.md`: la tabella era vuota e le misure sono già concluse; il file è dei documenti di governo.
- Il numero di rumori fuori passo (9 su 3 partite) è esattamente 3 per partita: i tre rumori `Tool` della serratura emessi dal `_Process` del livello.

## Verify con lo scenario di misura

Seconda esecuzione (circa 5 min): 291 test, **163 controlli** passati (162 più il controllo di misura), 0 falliti, avviso Jolt tollerato: 1, **VERIFY: GREEN**. Le partite di riferimento restano «10 games identical» per i quattro percorsi: nessuna partita cambiata.
