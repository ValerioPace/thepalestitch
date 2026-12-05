# Ordine di lavoro M1.6 · Allerta a livelli e ronda estesa

| | |
|---|---|
| Stato | **Bozza** del 5 dicembre 2026 — da approvare dal committente (in particolare i punti del §10) |
| Milestone | M1 · Fondamenta modulari — [Piano §3, M1.6](../../PLAN.md) |
| Voci del backlog | CR-025, CR-026 (resto: ronda estesa per livello di allerta), FIX-013 (seconda parte: soglia di 0,5 m) — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-06 (sguardi), D-07 (quattro livelli), D-07b (niente HUD), D-08 (marcatori a mano), D-09 (soglie), D-10 (seme), D-21 (partite) — tutte prese; i numeri nuovi sono **proposte del PM** che diventano vincolanti con l'approvazione di quest'ordine |
| Branch del task | `task/m1.6-allerta-e-ronda-estesa`, creato dal PM da `milestone/m1-fondamenta-modulari` a `976df62`; ci scrive solo il PM (ordine e merge) |
| Branch dei passi | `sub/m1.6/<agente>-<passo>`, uno per passo (§4), più `sub/m1.6/team-leader` per il rapporto |
| Tipo | **Cambio di gameplay**: partite di riferimento rigenerate (Windows al passo 5, Linux dal PM al merge) |
| Modalità | **Sequenziale**: ogni passo parte dal branch del passo precedente |
| Stima | 3 giornate |

## 1. Obiettivo

Il tempo diventa un avversario. Ogni guardia ha un **livello di allerta** a quattro gradini (*calmo*, *inquieto*, *sospettoso*, *in caccia*, D-07) che sale con il tempo passato nel livello e con ciò che la guardia ha percepito, e scende molto lentamente. Il livello governa sguardi, cono, guadagno della vista e ronda: da *sospettoso* la ronda si allunga con tappe ai nascondigli, *in caccia* la guardia perlustra i nascondigli a ciclo e percorre il vicolo fino in fondo. Chi indugia viene punito; chi gioca bene, come oggi, passa.

Perché adesso: le fondamenta (M1.3–M1.5) sono chiuse, e `AwarenessComponent` e `AwarenessProfile` sono già predisposti per ospitare l'allerta.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Se gioca come nel percorso di riferimento, il prologo resta difficile ma fattibile come oggi | Playtest; banco a 50 semi ≥ 80 % |
| Se resta fermo nel nascondiglio troppo a lungo, la guardia si volta più spesso, sosta di più, poi allunga il giro verso i nascondigli | Playtest: aspettare 2–3 minuti nel buio a ovest prima di muoversi |
| Dopo uno spavento serio (indagine con sospetto alto), la guardia resta nervosa anche quando torna alla ronda | Playtest: farsi intravedere, poi nascondersi |
| *In caccia*, la guardia entra nel vicolo e lo illumina fino al fondo; da *calma* non ci entra mai | Playtest; scenari `calm_guard_never_enters_alley`, `hunting_guard_walks_alley_to_the_end` |
| Con F3, il livello di allerta e la sua «inquietudine» in numeri sopra la guardia | F3 |
| Nell'Inspector, i numeri dell'allerta in `watch_awareness.tres` e i tre livelli in `watch_alert_*.tres` | Inspector |

**Non deve cambiare:** il livello del prologo (nessun marcatore nuovo, nessun muro, nessuna luce), l'HUD (D-07b: l'allerta non vi compare), il segno `?`/`!` sopra la testa, la regola D-05, l'udito, i comandi. Da *calma* e senza stimoli la guardia si comporta come oggi.

## 3. Prima di cominciare (passo 1)

`qualita` misura sulla punta del task, su Windows, e annota tutto nel briefing del passo 1 (è il «prima» del rapporto):

1. `verify` completo (sulla punta di partenza deve essere verde; su Windows il confronto con le partite di riferimento è statistico, perché `dev/golden/windows/` non esiste ancora).
2. Banco a 50 semi dei quattro percorsi (`--scenario=playability --runs=50`): riusciti, tempo medio, cause di cattura.
3. Il nuovo scenario di misura `playability_dawdling` (passo 1, §4) a 50 semi: oggi la riuscita **non** deve dipendere dal ritardo. È la dimostrazione del problema.

## 4. Passi

| # | Passo | Agente | Parte da | Branch | File |
|---|---|---|---|---|---|
| 1 | Misure del «prima» e scenario dell'indugio | `qualita` | task | `sub/m1.6/qualita-1` | `thepalestitch_project/dev/PlayabilityBench.cs`, `dev/Scenarios.cs`; briefing |
| 2 | FIX-013, seconda parte: soglia di 0,5 m | `gameplay-ia` | `sub/m1.6/qualita-1` | `sub/m1.6/gameplay-ia-2` | `shared/actors/archetypes/watchman.tres`, `tests/…/ArchetypeTests.cs`; briefing |
| 3 | Allerta a quattro livelli (CR-025) | `gameplay-ia` | `sub/m1.6/gameplay-ia-2` | `sub/m1.6/gameplay-ia-3` | vedi §4.3 |
| 4 | Ronda estesa e caccia (CR-026, resto) | `gameplay-ia` | `sub/m1.6/gameplay-ia-3` | `sub/m1.6/gameplay-ia-4` | vedi §4.4 |
| 5 | Scenari, F3, banco, partite Windows | `qualita` | `sub/m1.6/gameplay-ia-4` | `sub/m1.6/qualita-5` | vedi §4.5 |
| 6 | *(solo se serve)* Taratura entro i margini del §4.6 | `gameplay-ia` | `sub/m1.6/qualita-5` | `sub/m1.6/gameplay-ia-6` | solo i `.tres` del §4.6 e `ArchetypeTests.cs` |
| 7 | *(solo se c'è il 6)* Nuova misura e partite Windows | `qualita` | `sub/m1.6/gameplay-ia-6` | `sub/m1.6/qualita-7` | `dev/golden/windows/`; briefing |

Ogni passo da 2 in poi è verificato da `qualita` nel suo worktree (CLAUDE.md §5) prima che parta il successivo; il passo 5 è verificato da `qualita` in un worktree nuovo, diverso da quello in cui l'ha scritto. Il PM unisce i branch nel task nell'ordine dei numeri. Percorsi relativi a `thepalestitch_project/` salvo dove indicato.

### 4.1 Passo 1 · Misure del «prima» e scenario dell'indugio (`qualita`)

- Nuovo scenario `playability_dawdling` (voce `CR-025, D-09`) in `PlayabilityBench.cs`: il percorso di riferimento, identico, con un **ritardo** di 0, 60, 120 e 180 s passato fermi e acquattati nel buio a ovest (`Den`) prima di cominciare ad aspettare che la ronda si allontani. Un insieme di tentativi per ritardo, con gli stessi semi del banco (`1000 + i × 7919`), `--runs` come gli altri (10 nel `verify`, 50 per la misura).
- **In questo passo lo scenario scrive solo note** (riusciti per ritardo, tempo medio, cause), nessun `Check`, e **non** chiama `GoldenRuns.Verify`: è una misura, non una partita di riferimento. I controlli si accendono al passo 5.
- Il briefing riporta le misure del §3.

### 4.2 Passo 2 · FIX-013, seconda parte (`gameplay-ia`)

- `watchman.tres`: `RetargetDistance` da 0 a **0,5** (Backlog, FIX-013). `ArchetypeTests` aggiornato.
- Nessun altro cambio. `qualita` misura il banco a 50 semi su questo passo da solo: il briefing di `gameplay-ia` riporta l'effetto **isolato** di FIX-013 (atteso: uno o pochi semi cambiano storia, nessuna differenza statistica; al passo M1.3 cambiava un seme su dieci di `careless_torch`).

### 4.3 Passo 3 · Allerta a quattro livelli, CR-025 (`gameplay-ia`)

**Modello.** I livelli (D-07) sono quattro gradini; dietro c'è un numero nascosto, l'**inquietudine** (`Unrest`, da 0 a 3), fatto di due parti:

- **parte del tempo**, che non scende mai: `max(0, t − Grazia) × RitmoDelTempo`, con `t` i secondi di gioco dall'ingresso dell'attore nel livello, contati con il `dt` di `Brain.Tick` (niente orologi di sistema);
- **parte degli eventi**, che sale a ogni evento e scende lentamente.

`Unrest = min(3, tempo + eventi)`; livello = `floor(Unrest)`: 0 *calmo*, 1 *inquieto*, 2 *sospettoso*, 3 *in caccia*. Il comportamento dipende **solo dal livello** (D-07: ogni gradino è riconoscibile e si testa da solo); `Unrest` serve al calcolo e al pannello F3.

**Eventi** (tutti già presenti nel cervello, nessun senso nuovo):

| Evento | Effetto sulla parte degli eventi |
|---|---|
| Inizia un'indagine dalla ronda (rumore, riflesso, presenza: `WatchBrain.Investigate` da `Patrol` o dalla caccia) | `+ InvestigateUnrest` |
| Uno scatto di testa causato da ciò che ha percepito (`GazeComponent.React` non spontaneo) | `+ GlimpseUnrest` |
| Fine di un'indagine con picco ≥ `SearchAt` (oggi fa partire la perlustrazione) | porta il totale almeno a 2 (*sospettoso*) |
| Fine di un'indagine con picco ≥ `HuntAt` | porta il totale almeno a 3 (*in caccia*) |
| Ronda o caccia, nulla percepito e sospetto sotto `UneasyAt` | `− EventFade × dt` (mai sotto 0) |

**Numeri proposti** (origine: proposta del PM, §10; vanno in `watch_awareness.tres`, nessun default nel C#):

| Campo (`AwarenessProfile`) | Valore | Significato |
|---|---|---|
| `AlertGrace` | 60 s | Periodo di grazia: il riferimento dura in media 55 s, al più 82 s |
| `AlertTimeRate` | 1/60 al s (0,016667) | Un gradino al minuto dopo la grazia: *in caccia* per solo tempo a 4 minuti |
| `InvestigateUnrest` | 0,35 | Tre indagini ravvicinate fanno *inquieto* |
| `GlimpseUnrest` | 0,10 | |
| `HuntAt` | 0,8 | Picco d'indagine oltre cui parte la caccia |
| `EventFade` | 1/120 al s (0,008333) | Un gradino ogni due minuti di quiete |

**Che cosa governa ogni livello.** Il *calmo* usa i valori di oggi. Gli altri tre hanno ciascuno una risorsa `AlertLevelProfile` (`[GlobalClass]`, in `shared/actors/archetypes/`), referenziata da `AwarenessProfile` con tre campi `Restless`, `Suspicious`, `Hunting`, e salvata in `watch_alert_restless.tres`, `watch_alert_suspicious.tres`, `watch_alert_hunting.tres`:

| Campo (`AlertLevelProfile`) | *inquieto* | *sospettoso* | *in caccia* | Uso |
|---|---|---|---|---|
| `WaitScale` | 1,5 | 1,5 | 1,0 | Sosta ai punti di ronda (`WaitAtPoint ×`) |
| `SpeedScale` | 1,0 | 1,0 | 1,2 | Passo di ronda e di caccia (`PatrolSpeed ×`) |
| `ViewHalfAngleBonusDegrees` | 0 | 4 | 8 | Cono focale: 38° → 42° → 46° per lato |
| `VisionGainScale` | 1,0 | 1,15 | 1,3 | Guadagno della vista focale (`VisionGain ×`) |

Periferia, presenza, udito, distanze e D-05 non cambiano.

**Sguardi (D-06).** La media si dimezza a ogni livello: `GlanceMean × 0,5^n`, con `n = max(livello, 1 se Uneasy altrimenti 0)`; così da *calmo* il comportamento attuale resta identico (oggi `Uneasy` dimezza una volta). Il limite `MinGlanceGap` di 2,5 s resta: *in caccia* gli sguardi arrivano ogni 2,5–3,1 s. `PerceptionRules.NextGlanceDelay` prende `n` al posto del booleano.

**Codice.**
- `shared/rules/AwarenessRules.cs` (nuovo, puro, senza Godot): enum `AlertLevel { Calm, Restless, Suspicious, Hunting }`; funzioni pure per la parte del tempo, l'aggiornamento della parte degli eventi, il livello, l'esponente degli sguardi. Test in `tests/…/AwarenessRulesTests.cs`.
- `AwarenessComponent`: `Unrest`, `Level`, i metodi degli eventi; aggiorna il tempo dentro il passo del cervello. `PerceptionComponent` legge l'angolo dal livello; `AwarenessComponent.See` applica `VisionGainScale`. `GazeComponent` e `PerceptionRules` per gli sguardi.
- `GameEvents.AlertLevel(Node actor, AlertLevel level)` (evento `AlertLevelChanged`), emesso solo al cambio di gradino. **L'HUD non lo ascolta** (D-07b); serve agli scenari, al pannello F3 e, in M1.7, alla rete d'allarme.
- `AwarenessProfile.Check` e `AlertLevelProfile.Check` validano i nuovi campi (`Archetypes.Positive` / `Between`); `ArchetypeTests` aggiornato con tutti i valori.
- Due metodi pubblici di sviluppo su `AwarenessComponent`, documentati come tali e usati solo da `dev/`: `ForceLevel(AlertLevel?)` (fissa il livello; `null` lo libera) e `FreezeTime(bool)` (blocca la parte del tempo). Servono agli scenari del passo 5.
- In questo passo la ronda **non** cambia (passo 4). Le partite cambiano: è atteso.

### 4.4 Passo 4 · Ronda estesa e caccia, CR-026 resto (`gameplay-ia`)

Nessun marcatore nuovo nel livello: le tappe sono i `SearchPoints` già disposti a mano (D-08).

- ***Calmo*, *inquieto*:** ronda di oggi, con le soste e il passo del livello.
- ***Sospettoso* — ronda estesa:** dopo la sosta a un punto di ronda, la guardia visita il nascondiglio più vicino a quel punto entro `ExtraStopRadius` (proposta: **6 m**, nuovo campo di `ArchetypeDef`, gruppo *Search*), spazzando con la lanterna per `SearchSweep` come nella perlustrazione; se il più vicino è quello visitato al giro precedente da quel punto, prende il secondo. Poi riprende la ronda. Se entro il raggio non c'è nulla, nessuna tappa.
- ***In caccia*:** nuovo stato `HuntState` (nuovo `StateKind.Hunt`) al posto della ronda: visita **tutti** i nascondigli a ciclo, dal più vicino in poi (vicino più vicino tra i rimanenti), spazzando a ciascuno, al passo del livello; poi ricomincia. Comprende `AlleyMouth` e `AlleyDeep`: la guardia percorre il vicolo fino al fondo con la lanterna. Gli sguardi spontanei valgono anche in caccia (`Idle`).
- **Transizioni:** `BackToPatrol` diventa «torna al giro»: a *in caccia* va in `HuntState`, altrimenti in `PatrolState`. Un salto di livello in ronda verso *in caccia* entra in `HuntState` al primo passo; una discesa da *in caccia* torna in `PatrolState` dal punto di ronda più vicino. Da `HuntState` si va in indagine come dalla ronda (`Decide`), e l'allarme resta com'è.
- **Garanzia del criterio CR-026:** da *calmo* e *inquieto* la guardia non visita alcun nascondiglio se non dentro una perlustrazione, che per costruzione (§4.3) porta già a *sospettoso*.
- Ordine di `Brain.Tick` invariato; nessuna casualità nuova (le scelte sono deterministiche); nessuna allocazione per passo (code e liste riusate, come `SearchState`).
- `ArchetypeTests` con `ExtraStopRadius`.

### 4.5 Passo 5 · Scenari, F3, banco, partite Windows (`qualita`)

1. **Pannello F3** (`dev/DebugOverlay.cs`): sopra la guardia, livello e `Unrest` con due decimali.
2. **Scenari nuovi** in `dev/` (registrati in `Scenarios.All` con le voci):
   - `alert_rises_with_time` (CR-025): guardia sola, giocatore fuori portata: *calmo* fino a `AlertGrace`, poi un gradino a ogni `1/AlertTimeRate` s (tolleranza un passo fisico);
   - `alert_fades_after_a_scare` (CR-025): un'indagine con picco ≥ `SearchAt` porta a *sospettoso*; senza altri stimoli e con la parte del tempo bloccata, dopo `1/EventFade` s torna *inquieto*;
   - `calm_guard_never_enters_alley` (CR-026): 300 s con il livello forzato a *calmo* e nessuno stimolo: la guardia non entra mai nel rettangolo del vicolo (ricavato dai nodi `World/AlleyEnd` e `Surfaces/AlleyMud`);
   - `hunting_guard_walks_alley_to_the_end` (CR-026): livello forzato a *in caccia*: entro un giro di caccia la guardia arriva a meno di 0,8 m da `AlleyDeep` e la lanterna illumina il fondo del vicolo (luce misurata dal `LightSensor` di un punto lì > soglia di vista 0,08);
   - `suspicious_round_has_extra_stops` (CR-026): livello forzato a *sospettoso*: in un giro completo la guardia visita almeno una tappa aggiuntiva, sempre entro 6 m da un punto di ronda.
   Per forzare il livello e bloccare la parte del tempo gli scenari usano i due metodi di sviluppo di `AwarenessComponent` del passo 3 (`qualita` non tocca `shared/`): **se al passo 5 mancano o non bastano, fermarsi** e chiederlo nel rapporto.
3. **Controlli di `playability_dawdling`** (criterio di CR-025): riuscita a 0 s ≥ 80 %; riuscita a 180 s **almeno 25 punti sotto** quella a 0 s; nessun ritardo più riuscito del precedente di oltre 10 punti.
4. **Banco** a 50 semi dei quattro percorsi e di `playability_dawdling`; partite Windows con `--update-golden` (prima volta: nasce `dev/golden/windows/`). **Non** toccare `dev/golden/linux/`.
5. Guida §29.2 e §29.3: scenari nuovi e `playability_dawdling`.

### 4.6 Passo 6 · Taratura (solo se il passo 5 non rispetta D-09 o il criterio dell'indugio)

Il Team Leader può far ritoccare a `gameplay-ia` **solo** questi numeri, **solo entro** questi margini, e solo dopo aver scritto nel rapporto il motivo e le misure:

| Campo | Margine |
|---|---|
| `AlertGrace` | 45–90 s |
| `AlertTimeRate` | da 1/90 a 1/45 al s |
| `GlimpseUnrest` | 0,05–0,15 |
| `VisionGainScale` di *sospettoso* e *in caccia* | 1,0–1,3 |

Tutto il resto, comprese le soglie di D-09 e i percorsi del banco, non si tocca. Se dopo il passo 7 i criteri non valgono ancora: stato **Bloccato** con le misure.

## 5. Perimetro

| Si possono modificare | Non si toccano |
|---|---|
| `shared/rules/` (nuovo `AwarenessRules.cs`, `PerceptionRules.cs` per gli sguardi) | `levels/` (prologo: scena e `PrologueLevel.cs`) |
| `shared/actors/` (componenti, cervello, stati, archetipi `.tres` e loro classi) | `shared/ui/` (HUD, segno sopra la testa compreso: `MarkComponent` resta com'è), `frontend/` |
| `shared/core/GameEvents.cs` (solo l'evento nuovo) | `shared/player/`, `shared/senses/` salvo quanto serve a leggere l'angolo del livello |
| `tests/` | `dev/golden/linux/` |
| `thepalestitch_project/dev/` (passi 1, 5, 7) | `project.godot`, `localization/` (nessun testo nuovo) |
| `dev/golden/windows/` (passi 5 e 7) | documenti di governo (CLAUDE.md §2) |
| Guida §22, §29; Architettura §13.3–§13.5 | |

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` | `tools\verify.ps1` a ogni passo |
| A2 | Partite di riferimento rigenerate in `dev/golden/windows/` sull'ultimo passo di gameplay; Linux allineate entro ±5 punti (D-21) al merge | `--update-golden`; `verify` del PM |
| A3 | D-09: riferimento ≥ 80 %, ciascun negligente ≤ 10 %, su 50 semi | banco |
| A4 | CR-025: con un percorso fisso, la probabilità di essere scoperti cresce con il ritardo (soglie del §4.5.3) | `playability_dawdling`, 50 semi |
| A5 | I gradini salgono col tempo e con gli eventi, scendono lentamente, secondo i numeri del §4.3 | `alert_rises_with_time`, `alert_fades_after_a_scare`, `AwarenessRulesTests` |
| A6 | CR-026: *in caccia* percorre il vicolo fino al fondo; da *calmo* non ci entra mai; *sospettoso* fa tappe aggiuntive | i tre scenari del §4.5 |
| A7 | D-06: media degli sguardi dimezzata a ogni livello, da *calmo* invariata | `PerceptionRulesTests` |
| A8 | D-07b: l'HUD non mostra né ascolta l'allerta | `ArchitectureTests` (nuova regola: `shared/ui/` non usa `AlertLevel` né `AlertLevelChanged`) |
| A9 | Numeri solo nei `.tres`, validati; `ArchetypeTests` con ogni campo nuovo | `ArchetypeTests`, `archetypes_are_valid` |
| A10 | FIX-013: `RetargetDistance` 0,5, effetto isolato misurato | briefing del passo 2 |
| A11 | Guida e Architettura aggiornate | revisione del PM |

## 7. Documentazione

- **Passo 3** (`gameplay-ia`): Guida §22.0 (componenti) e nuova **§22.7 «L'allerta a livelli»** con modello, eventi, tabella dei livelli ed esempio numerico (a che minuto, giocando fermi, si arriva a ogni gradino); §22.4 per gli sguardi. Architettura §13.3 (`AwarenessComponent`) e §13.5 (`AlertLevelProfile`).
- **Passo 4** (`gameplay-ia`): Guida §22.1 (stato `Hunt`, transizioni) e §22.6 (ronda estesa, tappe, caccia); Architettura §13.4.
- **Passo 5** (`qualita`): Guida §29.2, §29.3, §29.4 (nasce `dev/golden/windows/`).
- Righe del Changelog nei briefing; proposte per Backlog e Piano (stati di CR-025, CR-026, FIX-013) nel rapporto.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):

- **Banco sotto D-09** dopo il passo 5: passo 6 una volta sola, entro i margini del §4.6; poi Bloccato. Mai ritoccare percorsi, semi o soglie del banco.
- **Il riferimento cala per colpa del tempo** (catture oltre i 60 s di gioco nelle storie del banco): è il segnale che la grazia è corta; si tratta solo con il passo 6.
- **Serve un marcatore nuovo** nel prologo per la ronda estesa o per il vicolo: è level design, fermarsi (D-08 vale per marcatori a mano del committente).
- **Lo stato `Hunt` richiede di cambiare `PrologueLevel`** o l'HUD per reagire a `StateKind.Hunt`: fermarsi.
- **Una partita cambia al passo 1**: il passo 1 non tocca il gioco; se succede è un difetto dello scenario.
- **Prestazioni:** se il passo fisico con la caccia supera il doppio di quello in ronda (misura di `qualita` con il profiler dello scenario), segnalarlo nel rapporto; non è un blocco.

## 9. Consegna

Branch `sub/m1.6/qualita-1`, `gameplay-ia-2`, `gameplay-ia-3`, `gameplay-ia-4`, `qualita-5` (ed eventualmente `gameplay-ia-6`, `qualita-7`), ciascuno con il suo briefing in `docs/tasks/M1.6/sub/`; rapporto in `docs/tasks/M1.6/RAPPORTO.md` sul branch `sub/m1.6/team-leader`, con numeri prima e dopo (banco, indugio per ritardo, effetto di FIX-013), durata e token per subagente, e una checklist di playtest che comprenda almeno:

1. il percorso di riferimento giocato come al solito (deve sembrare uguale);
2. 3 minuti fermi nel buio a ovest, poi il percorso: guardia visibilmente più nervosa, con tappe ai nascondigli;
3. farsi intravedere al limite del cono e nascondersi nel vicolo: la guardia torna, e se l'indagine è stata seria allunga il giro; nel vicolo, prima o poi, arriva la lanterna;
4. F3 per leggere livello e inquietudine durante le prove.

## 10. Da confermare all'approvazione

Sono scelte del committente: il PM le propone, il Team Leader le applica così come sono.

1. **Livelli con un numero nascosto dietro.** I quattro gradini di D-07 sono calcolati da un'inquietudine continua (tempo + eventi), ma il comportamento cambia solo a gradini. Proposta: sì.
2. **Il tempo da solo porta alla caccia** dopo circa 4 minuti (grazia di 1 minuto, poi un gradino al minuto) e non scende mai. Per il prologo-tutorial è severo per un principiante. Proposta: sì per M1.6, da rivalutare con il «banco da principiante» (Briefing §4.4).
3. **Ronda estesa sui nascondigli esistenti**, senza marcatori nuovi nel prologo. Proposta: sì; tappe dedicate solo se il playtest le chiede.
4. **Segno sopra la testa invariato** (`?` quando inquieta per sospetto, `!` in allarme): il livello si legge dal comportamento. Proposta: sì, coerente con D-07b.
5. **Numeri del §4.3 e del §4.4** come partenza, con la taratura del §4.6 consentita al Team Leader entro i margini.

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 5 dicembre 2026 | Prima stesura (bozza del PM) | — |
