# Briefing M1.6 · passo 5 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.6/gameplay-ia-5` · ultimo commit di codice `cd55af5` |
| Base | `2581d76` (punta di `sub/m1.6/gameplay-ia-4`) |
| Passo dell'ordine | 5 · Ricognizione: ronda estesa, caccia, sguardi ai nascondigli, CR-026 resto (§4.5) |
| Build e test | 0 avvisi · 291 test verdi (nel worktree) |
| Verifica di `qualita` | nessuna in questo passo (la copre il passo 6) |

## Che cosa ho fatto

Il livello d'allerta governa il giro della guardia: *calmo* e *inquieto* fanno la ronda di prima; *sospettoso* aggiunge dopo ogni sosta le tappe ai nascondigli vicini al punto, a rotazione; *in caccia* uno stato nuovo, `HuntState`, controlla tutti i nascondigli a ciclo, vicolo compreso. I numeri della ricognizione che erano nel codice o non scalati seguono la difficoltà (quota di sguardi ai nascondigli, spazzata, nascondigli per perlustrazione, raggio e numero delle tappe).

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/rules/ReconRules.cs` (+ `.uid`) | Nuovo, puro (`System.Numerics.Vector2` sul piano X-Z, nessun Godot, nessuna allocazione): `ScaleCount` (`floor(n × s + 0,5)`, mai sotto 0), `NearestWithin` (nascondigli entro un raggio, inclusivo, dal più vicino, pari distanza = ordine della scena), `Nearest`, `ExtraStops` (`min(per punto, candidati)`), `RotatedStop`/`NextStart` (rotazione), `HuntCycle` (ciclo della caccia: il più vicino, poi sempre il più vicino non ancora nel ciclo) |
| `thepalestitch_project/shared/actors/archetypes/ArchetypeDef.cs` | `ExtraStopRadius` (gruppo *Search*), `Validate` [0,5, 30] |
| `thepalestitch_project/shared/actors/archetypes/watchman.tres` | `ExtraStopRadius = 6.0` |
| `thepalestitch_project/shared/actors/archetypes/GazeProfile.cs` | `HidingGlanceShare`, `Check` [0, 1] |
| `thepalestitch_project/shared/actors/archetypes/watch_gaze.tres` | `HidingGlanceShare = 0.5` |
| `thepalestitch_project/shared/actors/components/GazeComponent.cs` | `HidingGlanceShare` effettivo (base × `HidingGlanceScale`) al posto della costante 0,5 nell'estrazione dello sguardo; stessa estrazione, stesso ordine |
| `thepalestitch_project/shared/actors/brain/Brain.cs` | `StateKind.Hunt` (in coda all'enum: i valori esistenti non cambiano) |
| `thepalestitch_project/shared/actors/brain/WatchBrain.cs` | Valori effettivi (`SearchSweep`, `SearchPointsMax`, `ExtraStopRadius`, `ExtraStopsPerPoint`); al `Setup` i candidati delle tappe per ogni punto di ronda e i buffer della caccia; `Hunts`, `ExtendsRound`, `FollowLevel`, `EnterRound` (ronda o caccia), `BackToPatrol` che torna al giro giusto; indagine dalla caccia come dalla ronda; `Settle` e sguardi anche in caccia; contatori e letture per gli scenari |
| `thepalestitch_project/shared/actors/brain/WatchStates.cs` | `WatchState.SweepAt` (cammina fino a 0,8 m e spazza: la logica di prima di `SearchState`, ora condivisa); `PatrolState` con le tappe extra; `SearchState` con spazzata effettiva e `Target`; nuovo `HuntState` |
| `thepalestitch_project/shared/actors/Watchman.cs` | `Watch` (il cervello) da privato a pubblico, in sola lettura; `AlertLevel` |
| `tests/ThePaleStitch.Tests/Tests/ReconRulesTests.cs` | Nuovo |
| `tests/ThePaleStitch.Tests/Tests/ArchetypeTests.cs` | `ExtraStopRadius` 6,0 e `HidingGlanceShare` 0,5 |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.1 (diagramma e caccia, passo fisico), §22.6 (perlustrazione scalata, giro per livello, ronda estesa, caccia, garanzia), §22.8 (colonna *Applicato* e letture); fuori dalle sezioni indicate dal Team Leader, solo frasi diventate false: la riga di `watch_gaze.tres` e `watchman.tres` nella tabella del §22.0, la quota «metà delle volte» del §22.4, due frasi del §22.7 («la ronda non cambia ancora») |
| `docs/tech/ARCHITECTURE.md` | §13.4: `HuntState`, il livello che sceglie il giro in `WatchBrain`, `ReconRules` |

### Struttura

```
Brain.Tick(dt)                                  ordine invariato
    Perception.Acquire → Awareness.PassTime → Gaze.Prime
    se non in allarme:
        Perceive → Appraise → Decide            Decide: indagine anche da Hunt
        Idle (solo in Patrol o Hunt):
            FollowLevel()                       NUOVO: Hunts ≠ (stato = Hunt) → EnterRound()
            Settle (se non percepisce e non è inquieto)
            Gaze.Glance(…)                      quota ai nascondigli = HidingGlanceShare effettiva
    Act → Gaze.Update oppure Current.Tick
```

- **`EnterRound`**: se `Hunts` (livello *in caccia*, non sentinella, almeno un nascondiglio) → `HuntState`; altrimenti `PatrolState`, e se il giro precedente era la caccia la ronda riprende dal punto più vicino (`ReconRules.Nearest`) senza tappe pendenti; `Patrolling.Resume()` imposta la sosta del gradino (o la spazzata, se c'è una tappa pendente).
- **`PatrolState`**, punto `i`: cammina fino a 0,4 m, sosta `PatrolWait`; a fine sosta `PlanExtraStops(i)` = `ExtendsRound ? min(ExtraStopsPerPoint, candidati di i) : 0`. Con 0 passa al punto dopo come prima (stessa sequenza di istruzioni per *calmo* e *inquieto*). Altrimenti per ogni tappa: va al primo candidato della rotazione (`_extraStart[i]`) al passo di ronda, spazza `SearchSweep`, `ExtraStopSwept(i)` fa avanzare la rotazione di 1; finite le tappe passa al punto dopo. Se il livello scende sotto *sospettoso* lascia le tappe rimaste. Una tappa interrotta da un'indagine resta pendente e al ritorno riprende da lì; quindi «visitata» vuol dire spazzata fino in fondo.
- **`HuntState`**: in `Enter` calcola il ciclo da dove si trova (`HuntCycle`, buffer `int[]`/`bool[]` allocati nel costruttore, al `Setup`); `Tick`: va al nascondiglio corrente a `PatrolSpeed` (× `SpeedScale` del gradino: 1,8 m/s), spazza `SearchSweep`, passa al successivo; finito il ciclo ricomincia (`Laps++`). Rientrando in caccia (dopo un'indagine) il ciclo si ricalcola dalla posizione.
- **Indagine dalla caccia**: `Decide` e `Investigate` trattano `Hunt` come `Patrol` (picco, `OnInvestigationStarted`); a fine indagine `BackToPatrol` → `EnterRound` → di nuovo caccia se il livello è ancora *in caccia*. L'allarme non cambia.

### Garanzia del criterio di CR-026 (verificata nel codice)

Da *calmo* e *inquieto* una guardia arriva a un nascondiglio solo in tre modi, e nessuno vale a quei livelli:
1. **tappe della ronda estesa**: `PlanExtraStops` restituisce 0 se `Level < Suspicious` (`ExtendsRound`), e le tappe pendenti si lasciano appena il livello scende;
2. **caccia**: `Hunts` richiede `Level == Hunting`; `FollowLevel` ne esce al primo passo in cui il livello scende;
3. **perlustrazione** (`SearchState`): ci si entra solo da `InvestigateState`, che chiama prima `EndInvestigation()` → `AwarenessRules.AfterInvestigation` e poi `BeginSearch()` solo se `Peak ≥ SearchAt`; con `Peak ≥ SearchAt` la parte degli eventi sale in cima al gradino 2, quindi il livello è almeno *sospettoso* prima del primo passo di perlustrazione.

Gli sguardi ai nascondigli (solo occhiate, senza muoversi) e le indagini verso un rumore o un'ombra (un punto, non un nascondiglio) restano come prima. Fa eccezione solo il livello **forzato** a mano (`ForceLevel`, sviluppo): forzato a *calmo*, una perlustrazione causata da uno stimolo resta possibile, perché il livello forzato non segue lo spavento. Lo scenario `calm_guard_never_enters_alley` è senza stimoli, quindi non è toccato.

### Letture per gli scenari del §4.6.2 (`Watchman.Watch`, tutte in sola lettura)

| Proprietà | Che cosa |
|---|---|
| `ExtraStopRadius`, `ExtraStopsPerPoint`, `SearchSweep`, `SearchPointsMax` | Valori effettivi del tentativo |
| `RoundPoint`, `RoundLaps` | Punto di ronda corrente; giri completati |
| `ExtraStops`, `ExtraStopsThisLap`, `ExtraStopsLastLap`, `ExtraStopsAtPoint` | Tappe extra spazzate: in tutto, nel giro in corso, nell'ultimo giro completo, dopo l'ultima sosta |
| `LastExtraStopFrom` | Il punto di ronda a cui apparteneva l'ultima tappa (per il controllo «entro il raggio») |
| `HidingPlacesSwept`, `LastHidingPlace` | Nascondigli spazzati in tutto (perlustrazione, tappe, caccia) e l'ultimo |
| `NextHidingPlace` | Il nascondiglio verso cui va o che sta spazzando (`Vector3?`) |
| `HuntLaps` | Cicli di caccia completati |

Inoltre `Watchman.AlertLevel`, `Watchman.Current` (`StateKind.Hunt`), `Gaze.HidingGlanceShare`. `ForceLevel` pilota tutto: ronda estesa, caccia e uscita dalla caccia leggono `Awareness.Level`, che è quello forzato.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `watchman.tres` | `ExtraStopRadius` | 6,0 m | Ordine §4.5 (base) |
| `watch_gaze.tres` | `HidingGlanceShare` | 0,5 | Ordine §4.5: era la costante 0,5 di `GazeComponent` |
| `ArchetypeDef.Validate` | `ExtraStopRadius` | [0,5, 30] m | Intervallo del `Check`, scelto da me, largo |
| `GazeProfile.Check` | `HidingGlanceShare` | [0, 1] | È una probabilità |

Applicati da `Actor.Pace` (§4.3.1): `ExtraStopsPerPoint`, `ExtraStopRadiusScale`, `SearchPointsScale`, `HidingGlanceScale`, `SweepScale`. Valori effettivi misurati (sonda, vedi sotto): *normale* nel prologo raggio 6 m, 1 tappa per punto, spazzata 1,8 s, perlustrazione 3, quota 0,4; *principiante* nel prologo 4,5 m, 0 tappe, 1,6 s, 2, 0,3; *difficile* nel prologo 6 m, 1, 2,0 s, 4, 0,5; *difficile* a fine gioco 9 m, 2, 2,5 s, 5, 0,7.

Nessun numero nuovo nel C#: la soglia d'arrivo di 0,8 m è quella che `SearchState` usava già, ora in una costante condivisa (`WatchState.HidingPlaceReach`) anche per tappe e caccia; 0,4 m (punto di ronda) è invariato.

## Test e scenari

- `ReconRulesTests` (nuovo, 25 casi): arrotondamento di `SearchPointsMax` (2, 3, 4, 5 per i quattro fattori della tabella; 1,5 → 2; mai sotto 0); tappe limitate dai candidati e 0 con 0 per punto; candidati dei quattro punti di ronda del prologo a 6 m (Point1: carro est, casse ovest; Point2 e Point3: barili est, ovest; Point4: casse ovest, imbocco del vicolo), a 4,5 m e a 9 m (entra il fondo del vicolo); raggio inclusivo e parità stabile; rotazione con 1 tappa su 2 e 2 su 3; per 1–8 candidati e 1–3 tappe ogni visita comincia da un nascondiglio lasciato fuori dalla precedente; visita interrotta; ciclo della caccia da ognuno dei quattro punti: tutti i nascondigli una volta, comincia dal più vicino, contiene `AlleyMouth` e `AlleyDeep`; ciclo esatto da Point2.
- `ArchetypeTests`: i due campi nuovi.
- Totale: 291 test verdi (264 del passo 4 + 25 di `ReconRulesTests` + 2 di `ArchetypeTests`).
- **Sonda a mano** (scenario temporaneo, mai committato, giocatore disattivato e fuori portata, seme 20261128):
  - *calmo* forzato per 300 s a *normale*: 7 giri, mai nel rettangolo del vicolo, 0 nascondigli spazzati;
  - *sospettoso* forzato 300 s: *normale* prologo 4 tappe a giro (3 giri), distanza massima tappa–punto 5,59 m ≤ 6; *principiante* prologo 0 tappe (5 giri); *difficile* prologo 4 a giro; *difficile* fine gioco 8 a giro, fino a 2 per punto, distanza massima 8,99 m ≤ 9. Rotazione visibile: a Point4 casse ovest e imbocco del vicolo a giri alterni;
  - *in caccia* forzato a *principiante* prologo (il caso più morbido): `Hunt` al primo passo; ciclo barili → cortile → casse → imbocco → **fondo del vicolo** (0,78 m da `AlleyDeep` a 65,6 s) → carri → di nuovo barili; 2 cicli in 240 s;
  - discesa forzata da *in caccia* a *sospettoso*: `Patrol` al primo passo, ripresa da Point3, il punto di ronda più vicino alla posizione (20,8, −3,8);
  - **prestazioni**: passo fisico, stessa scena, 1200 passi ciascuno: caccia mediana 0,459 ms (p95 0,479), ronda mediana 0,459 ms (p95 0,459). Nessun raycast nuovo; il costo in caccia non supera quello in ronda.
- **Prove a mano** (Windows, non sono il `verify`; nessuna riga `ERROR`/`WARNING` nei log):
  - `archetypes_are_valid`: 3/3 verdi;
  - `playability_reference --runs=20`: **19/20 (95 %)**, tempo medio 56,0 s (passo 4: 20/20, 55,5 s); il seme 127704 è preso alla serratura;
  - `playability_careless --runs=20`: in piedi 0/20, dritto alla porta 0/20, sotto la torcia 0/20;
  - `playability_dawdling --runs=20` (solo note): 0 s 19/20 (95 %), 90 s 20/20 (100 %), 180 s 13/20 (65 %), 270 s 10/20 (50 %); cause: soprattutto «Recognised» alla serratura, qualche «Shape» intorno alle casse e «LitTorsoFar» verso le casse. Al passo 4 erano 20/20, 19/20, 18/20, 14/20. A 270 s la guardia è *sospettosa* (269 s a *normale*) e fa la ronda estesa. A 180 s invece è solo *inquieta* fino alla fine del tentativo (circa 230 s), quindi né tappe né caccia: il calo da 18/20 a 13/20 viene dagli altri due cambi del passo, la quota degli sguardi ai nascondigli (0,4 invece di 0,5: più sguardi alle spalle e di lato) e la spazzata di 1,8 s, oltre alla variabilità di 20 semi. Non l'ho approfondito: i controlli del §4.6.4 si misurano al passo 6, a 50 semi.

Atteso: le partite di riferimento cambiano (quota degli sguardi 0,4 e spazzata 1,8 s nel prologo a *normale*; cambio voluto, si rigenerano al passo 6). `dev/golden/` non toccata.

## Righe proposte per il Changelog

### Aggiunto
- Ronda estesa e caccia (CR-026): il livello d'allerta cambia il giro della guardia. Da *sospettosa*, dopo ogni sosta, visita i nascondigli più vicini al punto di ronda (`ExtraStopsPerPoint` entro `ExtraStopRadius`, base 6 m in `watchman.tres`), cominciando ogni volta da quelli che non ha controllato la volta prima; *in caccia* lascia la ronda (nuovo stato `Hunt`) e controlla tutti i nascondigli a ciclo, dal più vicino, vicolo compreso fino in fondo, a ogni difficoltà. Scendendo dalla caccia riprende la ronda dal punto più vicino. Da *calma* e *inquieta* entra in un nascondiglio solo durante una perlustrazione, che la porta già a *sospettosa*. Nessun marcatore nuovo (D-08); regole in `ReconRules`.

### Modificato
- La ricognizione segue la difficoltà (D-22): la quota degli sguardi spontanei rivolti ai nascondigli (`GazeProfile.HidingGlanceShare`, base 0,5, prima fissa nel codice), la durata delle spazzate con la lanterna e il numero di nascondigli di una perlustrazione (arrotondato) sono moltiplicati dal profilo di difficoltà. Nel prologo a *normale*: quota 0,4, spazzata 1,8 s, 3 nascondigli.

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **Ordine del ciclo di caccia.** L'ordine dice «tutti i nascondigli a ciclo, partendo dal più vicino», senza dire l'ordine dopo il primo. Ho scelto il più vicino non ancora visitato (ciclo calcolato all'ingresso in caccia e poi ripetuto uguale), invece dell'ordine dei nodi nella scena, che farebbe zigzagare la guardia tra est e ovest. Nel prologo un ciclo è lungo (da `CartWest` torna al cortile, circa 32 m): circa 65–70 s a *principiante*.
2. **Sentinella.** Una guardia `Sentry` non va a caccia e non fa ronda estesa (non ha punti di ronda): resta al suo posto. Non previsto dall'ordine; nel prologo non ci sono sentinelle, ma gli scenari di `PerceptionScenarios` usano `PostAt` e uno di essi (`far_glimpse_lengthens_the_round`) attende `Patrol` dopo la perlustrazione: con una sentinella in caccia non tornerebbe mai.
3. **Tappa «visitata».** Conta come visitata solo una tappa spazzata fino in fondo; se un'indagine la interrompe, al ritorno la guardia riprende da quella (e rifà la sosta solo se le tappe erano già finite). Scendendo dalla caccia le tappe pendenti si annullano.
4. **Tappe mentre il livello scende.** Se durante le tappe il livello scende sotto *sospettoso*, le tappe rimaste si lasciano subito (anche a metà spazzata): serve alla garanzia di CR-026.
5. **Passo nelle tappe extra**: quello di ronda del gradino (`PatrolSpeed × SpeedScale`, 1,5 m/s a *sospettoso*), non quello d'indagine (2,4 m/s) della perlustrazione: le tappe fanno parte della ronda.
6. **`playability_dawdling` a *difficile*** (solo nota al passo 6): nel prologo a *difficile* il solo tempo porta alla caccia a 240 s; il percorso aspetta in `Den` che la guardia sia `Patrol` e vada verso est, quindi dopo 270 s di attesa potrebbe aspettare fino al limite del tentativo. Non è un difetto della guardia; il passo 6 ne terrà conto.
7. **Bordo di 0,8 m.** La guardia si ferma a un nascondiglio appena è entro 0,8 m (come la perlustrazione di prima); lo scenario `hunting_guard_walks_alley_to_the_end` chiede «meno di 0,8 m»: la sonda misura 0,78 m. Vero per costruzione (si ferma tra circa 0,77 e 0,8 m), ma il margine è piccolo.
8. `ExtraStopsAtPoint` vale fino alla fine della sosta successiva (non si azzera lasciando il punto), così uno scenario che campiona ogni 0,05 s vede il conteggio completo.
9. Ordine di `Brain.Tick` invariato; nessuna casualità nuova (la quota cambia solo la soglia dell'estrazione già esistente); nessuna allocazione per passo (candidati e buffer al `Setup`); nessun `_PhysicsProcess` nei componenti. `SearchState.Plan` alloca come prima solo all'inizio di una perlustrazione (codice invariato).
