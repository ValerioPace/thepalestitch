# Briefing M1.7 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m1.7/qualita-4` · fase A, salvataggio 1 e 2: vedi il commit in cima al branch |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `3a4b725` |
| Passo dell'ordine | 4 · Scenari del gruppo, banco del cortile, partite del cortile, F3 (ORDINE §4.4) |
| Build e test | 0 avvisi (`dotnet build -warnaserror`) · test unitari non rilanciati in fase A (nessun file di `tests/` toccato) |
| Verifica di `qualita` | fase A: solo i singoli scenari nuovi, in positivo e in negativo; `verify` e banchi in fase B |

## Che cosa ho fatto

Fase A, salvataggi 1 e 2: la sentinella del cortile usa `sentry.tres` e sette scenari del gruppo, ciascuno con la sua variante `--negative`. Banco del cortile e F3 seguono (salvataggio 3).

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/scenes/GroupYard.tscn` | L'istanza `Sentry` usa `sentry.tres` (nuova `ext_resource`, riga `Archetype`), tolta la riga `Sentry = true`: il flag torna falso |
| `thepalestitch_project/dev/GroupScenarios.cs` | `group_yard_loads` riconosce la sentinella da `KeepsPost` (prima dal flag); sette scenari nuovi e i loro aiuti (`QuietYard`, `Freeze`, `PlaceAt`) |
| `thepalestitch_project/dev/Scenarios.cs` | Sette righe nel blocco `// M1.7` |

## Numeri introdotti o cambiati

Nessun numero di gameplay. Soglie e tempi degli scenari, scelti larghi (non sono nell'ordine):

| Scenario | Costante | Valore | Perché |
|---|---|---|---|
| `shout_brings_the_ally` | arrivo al punto del grido | entro 2 m, in 20 s | misurato: 4,5 s (9 m a 2,4 m/s) |
| `shout_behind_walls_is_not_heard` | grido da 16 m (raggio 14); da 9 m dietro tre muri | 3 s di attesa; controllo senza muri | 14 × 0,45³ = 1,3 m |
| `ally_footsteps_are_ignored` | passi di raggio 8 m a 4 m dalla sentinella | 1 s di attesa | in aria libera si sentono |
| `seeing_ally_search_raises_alert` | compagno 7 m davanti alla sentinella | 6 s, poi altri 8 s | un gradino, una volta, a *irrequieto*; tetto: sentinella già *sospettosa* non sale |
| `sentry_holds_post_and_glances` | osservazione 40 s | ≥ 2 sguardi, ≤ 0,5 m dal posto | media 7 s: misurati 5 |
| `group_is_deterministic` | storia di 30 s, un campione ogni 0,5 s | identica | posizioni al centimetro, stati, livelli, contatori della rete |

## Test e scenari

Positivo / negativo (controlli passati su totale; nel negativo devono fallire quelli che verificano il comportamento):

| Scenario | Positivo | Negativo (variante) |
|---|---|---|
| `shout_brings_the_ally` | 8/8 | 1/7: il chiamante non va in caccia |
| `shout_behind_walls_is_not_heard` | 4/4 | 0/4: nessun muro, grido da 10 m |
| `ally_footsteps_are_ignored` | 2/2 | 1/2: il primo rumore viene dal giocatore |
| `seeing_ally_search_raises_alert` | 7/7 | 2/7: il compagno non indaga; sentinella solo *irrequieta* |
| `sentry_holds_post_and_glances` | 3/3 | 2/3: sentinella ferma (zero sguardi) |
| `sentry_is_data_only` | 9/9 | 3/9: si esamina una guardia di ronda |
| `group_is_deterministic` | 2/2 | 1/2: il secondo giro con un altro seme |
| `group_yard_loads` | 20/20 | (invariato) |

Nessuna riga `ERROR` o `WARNING` in nessuna esecuzione.

## Righe proposte per il Changelog

### Aggiunto
- Scenari del gruppo (CR-034, CR-036, CR-015): `shout_brings_the_ally`, `shout_behind_walls_is_not_heard`, `ally_footsteps_are_ignored`, `seeing_ally_search_raises_alert`, `sentry_holds_post_and_glances`, `sentry_is_data_only`, `group_is_deterministic`, ciascuno con la variante `--negative`.

### Modificato
- La sentinella del cortile di prova usa `sentry.tres` (solo dati) invece di `watchman.tres` con il flag `Sentry` (CR-036).

### Corretto
-

## Salvataggio 3 · banco del cortile (solo codice) e F3

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/GroupBench.cs` (+ `.uid`) | Nuovo: banco del cortile. Un giocatore automatico (`YardBot`) dal fondo del vicolo al cancello, tre percorsi, `--runs`, semi del banco, soglie D-09 a *normale*, 0, con `Measure` e `GoldenRuns` esistenti (nessuna modifica a `PlayabilityBench.cs`). Opzione `--yard-debug`: racconta ogni secondo posizioni e stati |
| `thepalestitch_project/dev/Scenarios.cs` | Tre righe di registrazione nel blocco `// M1.7`: `group_playability_reference`, `group_playability_careless_gate`, `group_playability_careless_crossing` |
| `thepalestitch_project/dev/DebugOverlay.cs` | F3: gradino di allerta sopra ogni guardia (`gradino 2/3 Suspicious · 3,00`); linea magenta dal punto del grido a chi l'ha sentito (4 s), con una croce sul punto; riga «rete» per guardia (grida date e udite, compagni visti) |

Percorsi (successo di un attimo per tutti: mai preso; per il riferimento e il secondo negligente, arrivare al cancello `(14,6; −1,3)`, 1,9 m dalla sentinella, fuori dal metro di presenza di chi è acquattato):

| Chiave (file in `golden/windows/`) | Percorso | Si aspetta |
|---|---|---|
| `group_reference` | acquattato, per il nord: angolo del vicolo, lato ovest, muro nord, muro est, dietro la sentinella; si ferma solo agli *stop* e parte quando tutto il tratto fino al prossimo stop è libero (previsione delle ronde sul loro giro, cono + margine di 17°, periferia, vista entro il raggio di riconoscimento + 1,5 m) | ≥ 80 % |
| `group_careless_gate` | come il riferimento fino al muro est, poi in piedi nella luce del cancello (10,5; −1,8) per 60 s | ≤ 10 % |
| `group_careless_crossing` | camminando in piedi dal vicolo, dritto per il centro, al cancello | ≤ 10 % |

### Misure con `--runs=3` (semi 1000, 8919, 16838; ultima versione del giocatore)

| Percorso | Riusciti | Note |
|---|---|---|
| riferimento | **2/3** (94,6 s, 126,3 s; il terzo preso dalla sentinella a 43 s) | **non basta per dire 80 %**: con tre semi non si può misurare; vedi i dubbi |
| negligente: luce del cancello | 0/3 | presi mentre entrano nella luce o già al muro nord |
| negligente: centro | 0/3 | presi in 3,5 s dalla ronda ovest-est, all'angolo del vicolo |

Nessuna partita del cortile è stata registrata (`--update-golden` è della fase B); finché mancano i file `group_*.json` i tre scenari del banco falliscono con «reference games exist».

## Fase B · controllo rapido (D-37 §5.1), punta `0ee7222`, 12 dicembre, 16:31–16:41

| Voce | Esito |
|---|---|
| Build `-warnaserror` | 0 avvisi, 0 errori |
| Test unitari | 372 passati, 0 falliti (16:31:32–16:31:37) |
| Partite del prologo, `--runs=10` (`playability_reference`, `careless_standing`, `careless_walking`, `careless_torch`) | **identiche seme per seme** (D-21): «10 games identical» per tutte e quattro; riferimento 10/10, negligenti 0/10 |
| Gli scenari dei passi 2–4, uno per uno | tutti verdi: `archetypes_are_valid` 10/10, `group_yard_loads` 20/20, i sette scenari del gruppo (8, 4, 2, 7, 3, 9, 2 controlli), `alert_rises_with_time` 17/17, `hunting_guard_walks_alley_to_the_end` 12/12 |
| Righe `ERROR`/`WARNING` | 0 in ogni esecuzione |

Nota di metodo: `--scenario=playability` è un prefisso e prende **anche** `playability_dawdling` e `playability_by_difficulty` (437 s in tutto, 16:31:44–16:39:02, con `--runs=10`: tutti i loro controlli verdi) e i tre scenari del cortile, che a 10 partite danno riferimento **5/10** e negligenti 0/10 e 0/10 (più i tre «reference games exist» mancanti: attesi). Le uniche voci rosse di quel giro sono queste quattro.

## Fase B · banco del cortile a 30 semi (D-37 §5.3)

Semi del banco (1000 + i × 7919), `--runs=30`, normale, avanzamento 0; una sessione di Godot alla volta. Orari (12 dicembre): riferimento 16:40:58–16:43:16 (insieme al lancio di prova dei negligenti, letto a metà), negligenti rilanciati 16:43:22–16:44:33. **Godot chiuso alle 16:44:33.**

| Percorso | Riusciti su 30 | Soglia D-09 | Esito |
|---|---|---|---|
| `group_playability_reference` | **11/30 (37 %)** | ≥ 80 % | **NON rispettata**; non è zona grigia |
| `group_playability_careless_gate` | 0/30 | ≤ 10 % | rispettata |
| `group_playability_careless_crossing` | 0/30 | ≤ 10 % | rispettata |

Il controllo «reference games exist» dei tre scenari è fallito come previsto (le partite non esistono). **Decisione §5.3 applicata: non ho esteso a 50 semi (37 % non è zona grigia), non ho generato le partite del cortile, non ho toccato il cortile.**

### Dove e da chi viene preso il riferimento (19 prese su 30)

- **10 «dietro la sentinella»**, sempre al punto (14,6; −4,3), l'ultimo stop prima del cancello, 4,3 m dalla sentinella: lei è in allarme a (14,2; −3,1) o a (13,3; 0). In 8 casi su 10 è la sentinella (cono 24 m, 30°; periferia 5 m, ±70°) che ha girato lo sguardo verso l'angolo nord-est mentre il bot aspettava; in 2 è una ronda (ovest-est a (12,4; −3,9)).
- **9 «lungo il nord»**: 5 volte a (5,6; −9,0) (ronda ovest-est o sentinella, che a quel punto è a (5,7; −7,7), cioè già venuta a vedere), le altre fra x = −1 e 3,5 nel corridoio della ronda nord-sud (la ronda nord-sud in allarme, o la sentinella che arriva da (9,3; −3,1)). In totale la **sentinella è all'origine di circa 15 prese su 19**.
- Negligenti: il centro finisce sempre in 3,3–4,6 s alle porte del vicolo, presi dalla ronda ovest-est e da quella nord-sud; la luce del cancello: 9 presi lungo il nord, 16 mentre entrano nella luce, 5 fermi nella luce. Nessun successo.
- Il bot arriva in 11 casi su 30 a 53–126 s (media 89 s).

### Proposta di ritocco, una sola (la decisione è del Team Leader; non verificata)

Il punto debole è la sentinella: la sua vista copre l'angolo nord-est dove il percorso deve fermarsi prima del cancello. Un riparo che le toglie quell'angolo, senza toccare i suoi numeri:

- **Un muro di sbarramento** (un `StaticBody3D` come gli altri muri di `World`, materiale `wall`), **0,5 m × 2,5 m (alto) × 2,4 m**, lungo l'asse z, con centro in **(13,9; 1,25; −2,2)**: occupa x ∈ [13,65; 14,15], z ∈ [−3,4; −1,0].
- Taglia la linea sentinella (13,3; 0) → (14,6; −4,0) a x = 13,9 (z ≈ −1,9, dentro il muro) e quindi nasconde alla sentinella il tratto nord-est del muro est fino al cancello; il punto di arrivo (14,6; −1,3) resta a 1,9 m da lei, dietro l'angolo del muro.
- Costa un ritocco della mappa di raggiungibilità (`group_yard_loads`: area attesa 594 m² − circa 1,2 m² del muro, e il punto di arrivo va riverificato) e la rimisura a 30–50 semi.
- Non risolve da solo le 9 prese nel corridoio nord: se dopo il riparo il riferimento resta sotto l'80 %, la leva successiva sarebbe la torcia nord (0; 2,7; −9,7), ma l'ordine consente un solo ritocco.

## Fase B · ritocco del cortile (unico, ORDINE §8; scelta del committente)

| Elemento | Prima | Dopo | Motivo |
|---|---|---|---|
| Muro di sbarramento `World/Barrier` | assente | `StaticBody3D`, materiale `wall`, 0,5 × 2,5 × 2,4 m, centro (13,9; 1,25; −2,2) | toglie alla sentinella la vista dell'angolo nord-est, dove 10 prese su 19 del riferimento (14,6; −4,3) |
| Torcia nord `Torches/TorchNorth` | posizione (0; 2,7; −9,7), energia 2,2, raggio 7 m | posizione **(10,5; 2,7; −9,7)**, energia **1,8**, raggio **5 m** | illuminava il muro nord per x ∈ [−7, 7], cioè tutto il corridoio della ronda nord-sud (x ±2,5), visibile da sud a 16–20 m: ora la luce cade su x ≈ [6,4; 14,6] e il corridoio è al buio |

Nessun altro cambio: archetipi, ronde, nascondigli, torcia del cancello e posto della sentinella intatti. Nessun riparo in più (vedi la messa a punto).

`group_yard_loads`: area attesa 593 m² (misurata 593,3, prima 594,3 con il muro assente, tolleranza invariata ±15); due controlli nuovi di raggiungibilità (la tasca nord-est dietro il muro (14,6; −4) e il punto d'arrivo (14,6; −1,3)). Positivo 22/22, `--negative` 15/22 (fallisce).

### Messa a punto del giocatore automatico (solo `dev/`, `GroupBench.cs`)

- Nuova opzione `--seed-base=N`: gioca i semi N + i × 7919 invece di 1000 + i × 7919. Senza l'opzione i semi del banco non cambiano. Sonda: 17:45:46–17:48:17.
- Prima, sui semi 50000 (10 partite): **6/10**. Le 4 prese erano tutte allo stop (14,6; −4,3): la ronda ovest-est, che arriva alla sua estremità est (10; −2,5), vedeva il bot fermo a 5 m.
- Cambio: la ronda nord e l'attesa prima del cancello partono ora dalla parete est lontana, (14,5; −8,0), 7 m dall'estremità della ronda, e il tratto fino al cancello è un solo tratto controllato; lo stop ovest del corridoio nord-sud sta a (4,5; −9) e non più a (6; −9), fuori dalla luce della torcia spostata. Nessun altro cambio al modello di rischio.
- Dopo: semi 50000, 10/10; semi 90000, 19/20. Mi sono fermato lì, **senza guardare i semi della misura** durante la messa a punto.

### Misura appaiata: banco del cortile a 30 semi (semi del banco 1000 + i × 7919, normale, avanzamento 0)

| Percorso | Prima del ritocco (`56f5e8f`) | Dopo (cortile ritoccato e bot a punto) | Soglia |
|---|---|---|---|
| riferimento | 11/30 (37 %), media 89 s | **29/30 (97 %)**, media 92 s, 1 presa «lungo il nord» | ≥ 80 % rispettata |
| negligente: luce del cancello | 0/30 | **0/30** (23 presi fermi nella luce, 6 mentre entrano, 1 lungo il nord) | ≤ 10 % rispettata |
| negligente: attraversare il centro | 0/30 | **0/30** (30 presi nel centro) | ≤ 10 % rispettata |

Orari: riferimento 17:48:49–17:50:18, luce del cancello 17:50:18–17:51:45, centro 17:51:45–17:51:51. Nessuna zona grigia (97 %; nessun successo dei negligenti): niente 50 semi. Il confronto è appaiato sui semi, ma non è «solo il cortile»: cambiano insieme il cortile e il bot (così ha voluto l'ordine); il numero dice che la coppia regge, non quale delle due cose pesa di più.

### Partite del cortile (D-21)

`--scenario=group_playability --update-golden` (10 partite per percorso, 17:52:02–17:52:55): creati `dev/golden/windows/group_reference.json` (9/10 riuscite), `group_careless_gate.json` (0/10), `group_careless_crossing.json` (0/10). Uscite in CRLF, riportate a LF (nessun `\r`). Rilancio con `--runs=10` (17:53:03–17:53:57): «same games as the reference, seed by seed (D-21): 10 games identical» per tutti e tre. Gli scenari del gruppo, rilanciati uno per uno dopo il ritocco: `group_yard_loads` 22/22, `shout_brings_the_ally` 8/8, `shout_behind_walls_is_not_heard` 4/4, `ally_footsteps_are_ignored` 2/2, `seeing_ally_search_raises_alert` 7/7, `sentry_holds_post_and_glances` 3/3, `sentry_is_data_only` 9/9, `group_is_deterministic` 2/2; nessuna riga `ERROR`/`WARNING`. Godot chiuso alle 17:53:57.

## Dubbi, scelte lasciate aperte, rischi

0. **D-09 rispettata dopo il ritocco** (29/30, 0/30, 0/30). La prima misura (11/30) resta nella sezione «banco del cortile a 30 semi» come «prima».
1. **Il riferimento del cortile non è dimostrato all'80 %.** Con tre semi è 2/3 e il giocatore automatico è stato messo a punto su quei tre. Il cortile è aperto, con due ronde che si incrociano al centro e una sentinella dal cono lungo (24 m, 30°): senza ripari quasi ogni punto del cortile è nel cono di qualcuno entro i 20 m. La sentinella gira lo sguardo a caso (70 % verso il segnaposto «Gate» a sud-ovest di lei, il resto a caso) e **resta rivolta dove ha guardato**: il lato sud del cortile è spazzato dal suo sguardo verso il cancello, quindi il giocatore automatico va per il nord, dove però la torcia nord (0; −9,7) illumina il muro per ±7 m, proprio nel corridoio della ronda nord-sud (x ±2,5), che da sud lo vede a 16 m. Un giocatore umano attento vede il cono: il bot lo ricostruisce a stime. Con modelli di rischio più prudenti il bot non è mai preso ma non arriva (tempo scaduto in 240 s); con quelli meno prudenti arriva a 2/3. Se la misura a 50 semi non regge, **la leva è la disposizione del cortile** (ripari: una cassa o un muretto davanti al corridoio della ronda nord-sud, spostare la torcia nord), una sola volta (ORDINE §8), decisione del Team Leader.
2. **La sentinella lascia il posto per indagare** (già nei dubbi di `gameplay-ia-2`): nei fallimenti la si vede a metà cortile, in allarme. Non è un difetto: è il comportamento dichiarato.
3. **`--yard-debug`** serve a capire perché il giocatore automatico aspetta o è preso; non cambia le partite.
4. **I tre scenari del banco sono nell'elenco `All`**: il `verify` li esegue con 10 partite ciascuno (come i banchi del prologo) e, finché non esistono i file `group_*.json`, fallisce. Va fatto prima della consegna: fase B.
5. **F3 non è verificabile in modo automatico**: gli scenari provano che il pannello gira senza errori in presenza di un grido (nessuna riga `ERROR`/`WARNING`) e leggono i testi sopra le guardie; la linea e la croce si vedono solo con l'editor. Va nella checklist di playtest.
6. **Giocatore parcheggiato a (60; 0,05; 60)** negli scenari del gruppo: fuori dai muri e da ogni senso (il prologo usa un punto dietro la casa del mercante).
