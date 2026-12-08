# Ordine di lavoro M1.6 · Allerta a livelli e ronda estesa, parametriche su difficoltà e avanzamento

| | |
|---|---|
| Stato | **Approvato**: revisione 2 il 5 dicembre 2026, **revisione 3 l'8 dicembre 2026** (§11, sblocca il rapporto del Team Leader: si esegue solo il passo 9) |
| Milestone | M1 · Fondamenta modulari — [Piano §3, M1.6](../../PLAN.md) |
| Voci del backlog | CR-025, CR-026 (resto: ronda estesa per livello di allerta), FIX-013 (seconda parte: soglia di 0,5 m); NTH-003 per la sola parte dei dati, senza menu — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | D-05, D-06, D-07, D-07b, D-08, D-09, D-10, D-21; **D-22**, nuova, del committente (5 dicembre 2026; §1). I numeri sono **proposte del PM** che diventano vincolanti con l'approvazione di quest'ordine |
| Branch del task | `task/m1.6-allerta-e-ronda-estesa`, creato dal PM da `milestone/m1-fondamenta-modulari` a `976df62`; ci scrive solo il PM (ordine e merge) |
| Branch dei passi | `sub/m1.6/<agente>-<passo>`, uno per passo (§4), più `sub/m1.6/team-leader` per il rapporto |
| Tipo | **Cambio di gameplay**: partite di riferimento rigenerate (Windows al passo 6, Linux dal PM al merge) |
| Modalità | **Sequenziale**: ogni passo parte dal branch del passo precedente |
| Stima | 4 giornate (erano 3: si aggiunge il profilo di difficoltà) |

## 1. Obiettivo

Il tempo diventa un avversario, ma **in modo graduale**. Ogni guardia ha un livello di allerta a quattro gradini (*calmo*, *inquieto*, *sospettoso*, *in caccia*, D-07). Il livello sale con il tempo e con ciò che la guardia ha percepito, e governa sguardi, cono, vista e ronda. Da *sospettoso* la ronda si allunga verso i nascondigli; *in caccia* la guardia li perlustra a ciclo e percorre il vicolo fino in fondo.

**D-22 (committente, 5 dicembre 2026).** Il comportamento delle guardie dipende dal **grado di difficoltà impostato** e dall'**avanzamento nel gioco**. A difficoltà normale il prologo è più morbido della prima bozza: un principiante fa fatica e deve già adottare accorgimenti, ma la difficoltà cresce per gradi. La taratura agisce:
1. **soprattutto sui tempi di reazione agli stimoli**: il preavviso prima di voltarsi, la velocità con cui cresce il sospetto e quella con cui si dimentica;
2. **sui pattern di ricognizione, sempre più pericolosi**: tappe aggiuntive, nascondigli perlustrati, sguardi mirati ai nascondigli, durata delle spazzate con la lanterna;
3. **sull'inquietudine**: grazia iniziale, ritmo del tempo, peso degli eventi, gradino massimo raggiungibile con il solo tempo.

Restano uguali a ogni difficoltà: la regola D-05 (busto in luce nel cono = allarme istantaneo), il dimezzamento degli sguardi per livello (D-06), i quattro gradini (D-07) e l'assenza dell'allerta dall'HUD (D-07b).

Perché adesso: le fondamenta (M1.3–M1.5) sono chiuse e `AwarenessComponent` è predisposto per l'allerta. Il profilo di difficoltà nasce insieme all'allerta, così i numeri nuovi non andranno resi parametrici in un secondo momento.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Il prologo a difficoltà normale: la guardia reagisce un po' più lentamente di oggi (preavviso di 0,78 s invece di 0,6 s), si insospettisce meno in fretta e dimentica prima. Il percorso di riferimento resta fattibile e quelli negligenti falliscono ancora | Playtest; banco a 50 semi |
| Indugiare costa ancora, ma più lentamente: la guardia diventa *inquieta* dopo circa 3 minuti e *sospettosa* dopo 4 minuti e mezzo. A difficoltà normale, nel prologo, il solo tempo non porta mai alla caccia | Playtest: 4–5 minuti fermi nel buio a ovest; scenario `playability_dawdling` |
| Dopo uno spavento serio la guardia resta nervosa e allunga il giro verso i nascondigli; *in caccia* entra nel vicolo fino in fondo | Playtest; scenari del §4.6 |
| Lo stesso prologo a difficoltà *principiante* e *difficile*, e come se fosse a fine gioco, per sentire la gradualità | F3, solo nelle build di debug: cambio di difficoltà e di avanzamento |
| I numeri nell'Inspector: i valori base negli archetipi (`watch_*.tres`), i moltiplicatori in `difficulty_novice.tres`, `difficulty_normal.tres` e `difficulty_hard.tres` | Inspector |

**Non deve cambiare:** il livello del prologo (nessun marcatore, muro o luce), l'HUD (D-07b), il segno `?`/`!` sopra la testa, D-05, l'udito, i comandi, i menu. La scelta della difficoltà da menu è NTH-003, non questo task: finché il menu non c'è, il gioco gira a *normale*.

## 3. Prima di cominciare (passo 1)

`qualita` misura sulla punta del task, su Windows, e annota tutto nel briefing del passo 1 (è il «prima» del rapporto):

1. `verify` completo. Deve essere verde; su Windows il confronto con le partite di riferimento è statistico, perché `dev/golden/windows/` non esiste ancora.
2. Banco a 50 semi dei quattro percorsi (`--scenario=playability --runs=50`): riusciti, tempo medio, cause di cattura.
3. Il nuovo scenario di misura `playability_dawdling` (§4.1) a 50 semi: oggi la riuscita non deve dipendere dal ritardo.

## 4. Passi

| # | Passo | Agente | Parte da | Branch |
|---|---|---|---|---|
| 1 | Misure del «prima» e scenario dell'indugio | `qualita` | task | `sub/m1.6/qualita-1` |
| 2 | FIX-013, seconda parte: soglia di 0,5 m | `gameplay-ia` | `sub/m1.6/qualita-1` | `sub/m1.6/gameplay-ia-2` |
| 3 | Profilo di difficoltà e avanzamento; tempi di reazione | `gameplay-ia` | `sub/m1.6/gameplay-ia-2` | `sub/m1.6/gameplay-ia-3` |
| 4 | Allerta a quattro livelli (CR-025) | `gameplay-ia` | `sub/m1.6/gameplay-ia-3` | `sub/m1.6/gameplay-ia-4` |
| 5 | Ricognizione: ronda estesa, caccia, sguardi ai nascondigli (CR-026, resto) | `gameplay-ia` | `sub/m1.6/gameplay-ia-4` | `sub/m1.6/gameplay-ia-5` |
| 6 | Scenari, F3, banco per difficoltà, partite Windows | `qualita` | `sub/m1.6/gameplay-ia-5` | `sub/m1.6/qualita-6` |
| ~~7~~ | ~~Taratura~~: **annullato** dalla revisione 3 (§11) | — | — | — |
| ~~8~~ | ~~Nuova misura~~: **annullato** dalla revisione 3 (§11) | — | — | — |
| 9 | Chiusura: contatto, Guida (passo 9a); A4 sull'indugio, soglia del vicolo, verifica indipendente, partite Windows (passo 9b) | `gameplay-ia`, poi `qualita` | task (`0971c45` + la revisione 3) con i branch 1–6 | `sub/m1.6/gameplay-ia-9`, `sub/m1.6/qualita-9` |

Ogni passo dal 2 in poi è verificato da `qualita` nel suo worktree (CLAUDE.md §5) prima che parta il successivo. Il passo 6 è verificato in un worktree diverso da quello in cui è stato scritto. Il PM unisce i branch nel task nell'ordine dei numeri. I percorsi sono relativi a `thepalestitch_project/`, salvo dove indicato.

### 4.1 Passo 1 · Misure del «prima» e scenario dell'indugio (`qualita`)

- Nuovo scenario `playability_dawdling` (voci `CR-025, D-09, D-22`) in `dev/PlayabilityBench.cs`: il percorso di riferimento, identico, preceduto da un **ritardo** di 0, 90, 180 o 270 s passato fermi e acquattati in `Den`. Un insieme di tentativi per ogni ritardo, con i semi del banco (`1000 + i × 7919`) e `--runs` come gli altri percorsi (10 nel `verify`, 50 per la misura).
- In questo passo lo scenario scrive **solo note** (riusciti per ritardo, tempo medio, cause), nessun `Check`, e non chiama `GoldenRuns.Verify`. I controlli si accendono al passo 6.
- Il briefing riporta le misure del §3.

### 4.2 Passo 2 · FIX-013, seconda parte (`gameplay-ia`)

- `watchman.tres`: `RetargetDistance` da 0 a **0,5**; `ArchetypeTests` aggiornato. Nient'altro.
- `qualita` misura il banco a 50 semi su questo passo da solo, e il briefing riporta l'effetto **isolato** di FIX-013. Atteso: pochi semi cambiano storia, nessuna differenza statistica.

### 4.3 Passo 3 · Profilo di difficoltà e avanzamento; tempi di reazione (`gameplay-ia`)

**Principio.** Gli archetipi (`watch_*.tres`) contengono i **valori base**, cioè quelli di una guardia a difficoltà *normale* a **fine gioco**. Un **profilo di difficoltà** li moltiplica con due serie di fattori, una per l'inizio del gioco e una per la fine. L'**avanzamento**, da 0 a 1, interpola linearmente tra le due serie. Il prologo è avanzamento 0.

**Dati.**
- `shared/core/difficulty/DifficultyDef.cs` (`[GlobalClass]`, `Resource`): un campo `…Start` e uno `…End` per ogni fattore della tabella del §4.3.1, con un `Check` che li valida (fattori > 0, tetti tra 0 e 3, tappe intere ≥ 0). I fattori stanno in `Core` perché sono numeri della partita, non di un attore. `Core` non conosce `Actors`, e lo controlla `ArchitectureTests`.
- Tre risorse in `shared/core/difficulty/`, con i valori del §4.3.1: `difficulty_novice.tres`, `difficulty_normal.tres`, `difficulty_hard.tres`.
- `GameState` ha due proprietà nuove:
  - `Difficulty`: la risorsa attiva, caricata all'avvio da `difficulty_normal.tres` (il percorso è un riferimento, non un numero);
  - `Progression`: 0 all'inizio di una partita (un sistema di campagna non c'è ancora).

  I metodi `SetDifficulty(DifficultyDef)` e `SetProgression(float)` servono al pannello F3 e agli scenari; NTH-003 li userà dal menu.
- `shared/rules/DifficultyRules.cs`, puro e senza Godot: dati i fattori d'inizio e di fine e l'avanzamento, restituisce i fattori effettivi con `lerp`. I campi interi si arrotondano con `floor(lerp + 0,5)`. Test in `tests/…/DifficultyRulesTests.cs`.
- **Una risoluzione per tentativo.** L'attore calcola i fattori effettivi al `Setup` del cervello e li tiene in un valore immutabile (`Actor.Pace`, una struttura senza Godot); tutti i componenti li leggono da lì. Un cambio di difficoltà o di avanzamento vale dal tentativo successivo, e il determinismo non cambia.

**Tempi di reazione.** In questo passo si applicano subito i fattori del gruppo *Reazione*:
- `GazeProfile.ReactionTime` × `ReactionTimeScale`: è il preavviso, il cui valore base è 0,6 s (D-06);
- `AwarenessProfile.VisionGain` e `PresenceGain` × `SuspicionGainScale`: non tocca l'allarme istantaneo di D-05;
- `AwarenessProfile.Forget` × `ForgetScale`.

#### 4.3.1 I fattori proposti

Ogni cella dà il valore a *inizio → fine* del gioco. A *normale* la fine vale 1 ovunque: sono i valori base degli archetipi.

| Gruppo | Fattore | *Principiante* | *Normale* | *Difficile* | Effetto |
|---|---|---|---|---|---|
| Reazione | `ReactionTimeScale` | 1,6 → 1,2 | 1,3 → 1,0 | 1,0 → 0,8 | Preavviso: a *normale* 0,78 s nel prologo, 0,6 s a fine gioco |
| Reazione | `SuspicionGainScale` | 0,7 → 0,9 | 0,85 → 1,0 | 1,0 → 1,15 | Velocità del sospetto da vista e presenza |
| Reazione | `ForgetScale` | 1,5 → 1,15 | 1,25 → 1,0 | 1,0 → 0,85 | Più alto = dimentica prima |
| Inquietudine | `AlertGraceScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | Grazia: a *normale* 90 s nel prologo, 60 s a fine gioco |
| Inquietudine | `AlertTimeRateScale` | 0,5 → 0,8 | 0,67 → 1,0 | 1,0 → 1,33 | Ritmo del tempo dopo la grazia |
| Inquietudine | `EventUnrestScale` | 0,6 → 0,85 | 0,8 → 1,0 | 1,0 → 1,2 | Peso di indagini e scatti di testa |
| Inquietudine | `EventFadeScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | Più alto = si calma prima |
| Inquietudine | `TimeUnrestCap` (valore, non fattore) | 1,0 → 2,0 | 2,0 → 3,0 | 3,0 → 3,0 | Gradino massimo raggiungibile con il **solo** tempo |
| Inquietudine | `LevelEffectScale` | 0,4 → 0,8 | 0,6 → 1,0 | 1,0 → 1,2 | Intensità degli effetti dei gradini su cono e vista (§4.4) |
| Ricognizione | `ExtraStopsPerPoint` (intero) | 0 → 1 | 1 → 1 | 1 → 2 | Tappe aggiuntive per punto di ronda, da *sospettoso* |
| Ricognizione | `ExtraStopRadiusScale` | 0,75 → 1,0 | 1,0 → 1,0 | 1,0 → 1,5 | Raggio delle tappe (base 6 m) |
| Ricognizione | `SearchPointsScale` | 0,67 → 1,0 | 1,0 → 1,33 | 1,33 → 1,67 | Nascondigli per perlustrazione (base 3: 2→3, 3→4, 4→5) |
| Ricognizione | `HidingGlanceScale` | 0,6 → 0,9 | 0,8 → 1,0 | 1,0 → 1,4 | Quota degli sguardi rivolti ai nascondigli (base 0,5: 0,3→0,45, 0,4→0,5, 0,5→0,7) |
| Ricognizione | `SweepScale` | 0,8 → 1,0 | 0,9 → 1,0 | 1,0 → 1,25 | Durata delle spazzate con la lanterna |

Nota: *difficile* nel prologo coincide con la prima bozza di quest'ordine; *normale* nel prologo è la versione più morbida chiesta dal committente.

### 4.4 Passo 4 · Allerta a quattro livelli, CR-025 (`gameplay-ia`)

**Modello.** Dietro i quattro gradini c'è un numero nascosto, l'**inquietudine** (`Unrest`, da 0 a 3), fatto di due parti:
- la **parte del tempo**, che non scende mai: `min(TettoTempo, max(0, t − Grazia) × RitmoDelTempo)`, dove `t` sono i secondi di gioco dall'ingresso dell'attore nel livello, contati con il `dt` di `Brain.Tick`;
- la **parte degli eventi**, che sale a ogni evento e scende lentamente.

`Unrest = min(3, tempo + eventi)` e il livello è `floor(Unrest)`. Il comportamento dipende **solo dal livello** (D-07). Grazia, ritmo del tempo, peso degli eventi, ritorno alla calma e tetto del tempo sono moltiplicati dai fattori del §4.3.1.

**Eventi**, tutti già presenti nel cervello: nessun senso nuovo.

| Evento | Effetto sulla parte degli eventi |
|---|---|
| Inizia un'indagine dalla ronda o dalla caccia (`WatchBrain.Investigate`) | `+ InvestigateUnrest` |
| Scatto di testa causato da ciò che la guardia ha percepito (`GazeComponent.React` non spontaneo) | `+ GlimpseUnrest` |
| Fine di un'indagine con picco ≥ `SearchAt` | porta il totale almeno a 2 (*sospettoso*) |
| Fine di un'indagine con picco ≥ `HuntAt` | porta il totale almeno a 3 (*in caccia*) |
| Ronda o caccia senza percepire nulla, con sospetto sotto `UneasyAt` | `− EventFade × dt`, mai sotto 0 |

Uno spavento serio porta a *sospettoso* o *in caccia* **a ogni difficoltà**: il tetto vale solo per la parte del tempo.

**Valori base** in `watch_awareness.tres`, cioè *normale* a fine gioco:

| Campo (`AwarenessProfile`) | Base | Nel prologo a *normale* |
|---|---|---|
| `AlertGrace` | 60 s | 90 s |
| `AlertTimeRate` | 1/60 al s | 1/90 al s: *inquieto* a 3 min, *sospettoso* a 4 min 30 s, poi fermo (tetto 2) |
| `InvestigateUnrest` | 0,35 | 0,28 |
| `GlimpseUnrest` | 0,10 | 0,08 |
| `HuntAt` | 0,8 | 0,8 |
| `EventFade` | 1/120 al s | 1/80 al s |

**Effetti dei gradini.** Il *calmo* usa i valori base, già moltiplicati dal gruppo *Reazione*. Gli altri tre gradini hanno ciascuno una risorsa `AlertLevelProfile` (`[GlobalClass]`, in `shared/actors/archetypes/`). `AwarenessProfile` le referenzia con i campi `Restless`, `Suspicious` e `Hunting`, e sono salvate in `watch_alert_restless.tres`, `watch_alert_suspicious.tres` e `watch_alert_hunting.tres`.

| Campo (`AlertLevelProfile`) | *inquieto* | *sospettoso* | *in caccia* | Uso |
|---|---|---|---|---|
| `WaitScale` | 1,5 | 1,5 | 1,0 | Sosta ai punti di ronda (`WaitAtPoint ×`) |
| `SpeedScale` | 1,0 | 1,0 | 1,2 | Passo di ronda e di caccia |
| `ViewHalfAngleBonusDegrees` | 0 | 4 | 8 | Gradi in più per lato del cono focale, oltre ai 38° base |
| `VisionGainScale` | 1,0 | 1,15 | 1,3 | Guadagno della vista focale |

`LevelEffectScale` regola l'intensità degli effetti su cono e vista: il bonus d'angolo si moltiplica per il fattore, il guadagno diventa `1 + (VisionGainScale − 1) × fattore`. Ad esempio, *in caccia* nel prologo a *normale* (fattore 0,6) dà +4,8° e ×1,18; a fine gioco a *difficile* (fattore 1,2) dà +9,6° e ×1,36. Soste e passo non sono scalati.

**Sguardi (D-06).** La media vale `GlanceMean × 0,5^n`, con `n = max(livello, 1 se Uneasy altrimenti 0)`; da *calmo* il comportamento attuale resta identico. Il limite `MinGlanceGap` di 2,5 s resta. `PerceptionRules.NextGlanceDelay` prende `n` al posto del booleano.

**Codice.**
- `shared/rules/AwarenessRules.cs`, puro: enum `AlertLevel { Calm, Restless, Suspicious, Hunting }`; parte del tempo con tetto, aggiornamento della parte degli eventi, livello, esponente degli sguardi, intensità degli effetti. Test in `tests/…/AwarenessRulesTests.cs`.
- `AwarenessComponent`: `Unrest`, `Level` e i metodi degli eventi; aggiorna il tempo dentro il passo del cervello. `PerceptionComponent` legge l'angolo dal livello, `AwarenessComponent.See` applica il guadagno, `GazeComponent` e `PerceptionRules` gestiscono gli sguardi.
- Due metodi pubblici di sviluppo su `AwarenessComponent`, documentati come tali e usati solo da `dev/`: `ForceLevel(AlertLevel?)` fissa il livello (`null` lo libera), `FreezeTime(bool)` blocca la parte del tempo.
- `GameEvents.AlertLevel(Node actor, AlertLevel level)` (evento `AlertLevelChanged`), emesso solo al cambio di gradino. **L'HUD non lo ascolta** (D-07b).
- I `Check` di `AwarenessProfile` e `AlertLevelProfile` validano i nuovi campi; `ArchetypeTests` aggiornato.
- In questo passo la ronda non cambia.

### 4.5 Passo 5 · Ricognizione: ronda estesa, caccia, sguardi ai nascondigli, CR-026 resto (`gameplay-ia`)

Nessun marcatore nuovo: le tappe sono i `SearchPoints` già disposti a mano (D-08).

- **Numeri che erano scritti nel codice.** La quota di sguardi rivolti ai nascondigli, oggi fissa a 0,5 in `GazeComponent`, diventa `GazeProfile.HidingGlanceShare` = 0,5 (valore base) × `HidingGlanceScale`. Inoltre `SearchSweep` × `SweepScale`, e `SearchPointsMax` × `SearchPointsScale`, arrotondato come al §4.3.
- ***Calmo*, *inquieto*:** la ronda di oggi, con soste e passo del gradino.
- ***Sospettoso*, ronda estesa:** dopo la sosta a un punto di ronda, la guardia visita gli `ExtraStopsPerPoint` nascondigli più vicini a quel punto entro `ExtraStopRadius` e spazza la lanterna a ciascuno. `ExtraStopRadius` è un campo nuovo di `ArchetypeDef`, gruppo *Search*, con base **6 m** e fattore `ExtraStopRadiusScale`. A ogni giro, da quel punto, la guardia comincia dai nascondigli che non ha visitato la volta prima. Con `ExtraStopsPerPoint` = 0 (*principiante* nel prologo) non ci sono tappe: si vedono solo soste più lunghe e sguardi più frequenti.
- ***In caccia*:** un nuovo stato `HuntState` (nuovo `StateKind.Hunt`) prende il posto della ronda. La guardia visita **tutti** i nascondigli a ciclo, partendo dal più vicino, spazzando a ciascuno al passo del gradino, poi ricomincia. Il ciclo comprende `AlleyMouth` e `AlleyDeep` a ogni difficoltà. Gli sguardi spontanei valgono anche in caccia.
- **Transizioni:**
  - «torna al giro» porta in `HuntState` a *in caccia*, altrimenti in `PatrolState`;
  - un salto a *in caccia* durante la ronda entra in `HuntState` al primo passo;
  - una discesa da *in caccia* torna in `PatrolState`, dal punto di ronda più vicino;
  - da `HuntState` si passa all'indagine come dalla ronda; l'allarme resta com'è.
- **Garanzia del criterio di CR-026:** da *calmo* e *inquieto* la guardia visita un nascondiglio solo dentro una perlustrazione, e la perlustrazione porta già a *sospettoso*.
- Ordine di `Brain.Tick` invariato; nessuna casualità nuova oltre a quella degli sguardi, che esiste già; nessuna allocazione per passo.
- `ArchetypeTests` con `ExtraStopRadius` e `HidingGlanceShare`.

### 4.6 Passo 6 · Scenari, F3, banco per difficoltà, partite Windows (`qualita`)

1. **Pannello F3** (`dev/DebugOverlay.cs`): sopra la guardia, livello e `Unrest`; in un angolo, difficoltà e avanzamento attivi, con due tasti per ciclare la difficoltà e l'avanzamento (0 · 0,5 · 1), effettivi dal tentativo successivo. Il pannello esiste solo nelle build di debug e i suoi testi stanno solo in `dev/`: nessuna chiave di localizzazione nuova.
2. **Scenari nuovi**, registrati in `Scenarios.All` con le voci. Salvo dove detto, girano a *normale* con avanzamento 0, e **ogni scenario che cambia difficoltà o avanzamento li riporta a *normale* e 0** quando finisce.
   - `alert_rises_with_time` (CR-025, D-22): con il giocatore fuori portata, la guardia resta *calma* fino alla grazia effettiva, poi sale di un gradino a ogni intervallo effettivo, mai oltre il tetto. Ripetuto a *principiante* e *difficile*, con avanzamento 0 e 1: i tempi seguono il §4.3.1, con tolleranza di un passo fisico.
   - `alert_fades_after_a_scare` (CR-025): un'indagine con picco ≥ `SearchAt` porta a *sospettoso*, anche a *principiante*. Con la parte del tempo bloccata, dopo `1/EventFade` effettivo la guardia torna *inquieta*.
   - `reaction_time_follows_difficulty` (D-22): il preavviso misurato di uno scatto di testa vale 0,6 s × `ReactionTimeScale` effettivo, per i tre gradi, con avanzamento 0 e 1.
   - `calm_guard_never_enters_alley` (CR-026): 300 s con il livello forzato a *calmo* e nessuno stimolo. La guardia non entra mai nel rettangolo del vicolo, ricavato da `World/AlleyEnd` e `Surfaces/AlleyMud`.
   - `hunting_guard_walks_alley_to_the_end` (CR-026): livello forzato a *in caccia*, a *principiante* con avanzamento 0 (il caso più morbido). Entro un giro la guardia arriva a meno di 0,85 m da `AlleyDeep` (revisione 3; prima 0,8 m) e la lanterna illumina il fondo del vicolo (luce misurata lì > 0,08).
   - `suspicious_round_has_extra_stops` (CR-026, D-22): livello forzato a *sospettoso*. A *normale* almeno una tappa per giro, sempre entro il raggio; a *principiante* con avanzamento 0 nessuna; a *difficile* con avanzamento 1 fino a due per punto.
3. **Banco per difficoltà.** Lo scenario di playability accetta `--difficulty=novice|normal|hard` e `--progression=<0..1>`; senza, gira a *normale* con avanzamento 0. Controlli:
   - **D-09 a *normale* nel prologo:** riferimento ≥ 80 %, ciascun negligente ≤ 10 %. Queste sono le partite di riferimento;
   - **nessuna stupidità a ogni grado:** i negligenti ≤ 10 % anche a *principiante* nel prologo;
   - **gradualità nel prologo:** la riuscita del riferimento a *principiante* ≥ *normale* ≥ *difficile*, con tolleranza di 5 punti per gradino;
   - **gradualità nel gioco:** a *difficile* con avanzamento 1 il riferimento riesce almeno 20 punti meno che a *normale* nel prologo. È un percorso da tutorial: a fine gioco non deve bastare.
4. **Controlli di `playability_dawdling`** (CR-025), a *normale* nel prologo: riuscita a 0 s ≥ 80 %; a 270 s almeno 20 punti sotto quella a 0 s; nessun ritardo con una riuscita superiore a quella del ritardo precedente di oltre 10 punti. Lo stesso scenario a *difficile* nel prologo solo come nota.
5. **Misura completa** a 50 semi: i quattro percorsi a *normale*, *principiante* e *difficile* nel prologo; il riferimento a *difficile* con avanzamento 1; `playability_dawdling`. Le partite Windows si generano con `--update-golden` solo a *normale* nel prologo; è la prima volta, quindi nasce `dev/golden/windows/`. Non toccare `dev/golden/linux/`.
6. Guida §29.2, §29.3 e §29.4.

Se i metodi di sviluppo del passo 4 mancano o non bastano agli scenari, fermarsi e chiederlo nel rapporto: `qualita` non tocca `shared/`.

### 4.7 Passo 7 · Taratura (solo se il passo 6 non rispetta i controlli del §4.6)

Il Team Leader può far ritoccare a `gameplay-ia` **solo** questi valori e **solo entro** questi margini, dopo aver scritto nel rapporto il motivo e le misure. Si tarano i fattori dei profili di difficoltà; le basi degli archetipi non si toccano.

| Profilo | Campo | Margine | Scopo |
|---|---|---|---|
| *normale* | `ReactionTimeScaleStart` | 1,1–1,5 | D-09 |
| *normale* | `SuspicionGainScaleStart` | 0,75–1,0 | D-09 |
| *normale* | `ForgetScaleStart` | 1,0–1,5 | D-09 |
| *normale* | `AlertGraceScaleStart` | 1,25–2,0 | D-09, indugio |
| *principiante* | `ReactionTimeScaleStart` · `SuspicionGainScaleStart` | 1,3–1,8 · 0,6–0,85 | negligenti ≤ 10 % |
| *difficile* | `ReactionTimeScaleEnd` · `SuspicionGainScaleEnd` | 0,7–0,9 · 1,0–1,25 | gradualità |

Tutto il resto non si tocca: soglie di D-09, percorsi del banco e controlli di gradualità compresi. Se dopo il passo 8 i controlli non valgono ancora: stato **Bloccato**, con le misure.

## 5. Perimetro

| Si possono modificare | Non si toccano |
|---|---|
| `shared/rules/`: nuovi `AwarenessRules.cs` e `DifficultyRules.cs`; `PerceptionRules.cs` per gli sguardi | `levels/` (scena del prologo e `PrologueLevel.cs`) |
| `shared/actors/`: componenti, cervello, stati, archetipi `.tres` e le loro classi | `shared/ui/`: HUD e `MarkComponent` restano come sono; `frontend/`: nessun menu |
| `shared/core/difficulty/` (nuova); `shared/core/GameState.cs`, solo `Difficulty`, `Progression` e i loro metodi; `shared/core/GameEvents.cs`, solo l'evento nuovo | `shared/player/`; `shared/senses/`, salvo quanto serve a leggere l'angolo del livello |
| `tests/` | `dev/golden/linux/` |
| `thepalestitch_project/dev/` (passi 1, 6 e 8) | `project.godot` (nessun autoload nuovo), `localization/` |
| `dev/golden/windows/` (passi 6 e 8) | Documenti di governo (CLAUDE.md §2) |
| Guida §22, §29 e una sezione nuova sulla difficoltà; Architettura §13.3–§13.5 | |

**Eccezione dichiarata** alla regola «numeri degli attori solo negli archetipi» (CLAUDE.md §7, G4): i **moltiplicatori** di difficoltà stanno in `shared/core/difficulty/*.tres`, perché sono numeri della partita; i valori base restano negli archetipi. In nessuno dei due casi ci sono default nel C#.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` salvo l'avviso noto di Jolt (Godot #110724), tollerato solo nel testo esatto e sempre contato nel rapporto (revisione 3) | `tools\verify.ps1` a ogni passo |
| A2 | Partite di riferimento rigenerate in `dev/golden/windows/` (*normale*, prologo); Linux entro ±5 punti (D-21) al merge | `--update-golden`; `verify` del PM |
| A3 | D-09 a *normale* nel prologo: riferimento ≥ 80 %, ciascun negligente ≤ 10 %, su 50 semi. Negligenti ≤ 10 % anche a *principiante* | Banco |
| A4 | D-22, gradualità, **misurata sull'indugio** (revisione 3): a 180 s di attesa, *principiante* ≥ *normale* ≥ *difficile* nel prologo (tolleranza 5 punti); *difficile* con avanzamento 1 almeno 20 punti sotto *normale* nel prologo. Il percorso di riferimento serve solo a D-09 (A3) | `playability_dawdling` per difficoltà, 50 semi |
| A5 | D-22, reazione: il preavviso segue difficoltà e avanzamento | `reaction_time_follows_difficulty`, `DifficultyRulesTests` |
| A6 | CR-025: la probabilità di essere scoperti cresce con il ritardo (soglie del §4.6.4) | `playability_dawdling` |
| A7 | I gradini salgono con il tempo e con gli eventi, con un tetto per il solo tempo, e scendono lentamente | `alert_rises_with_time`, `alert_fades_after_a_scare`, `AwarenessRulesTests` |
| A8 | CR-026: *in caccia* la guardia percorre il vicolo fino al fondo a ogni difficoltà; da *calma* non ci entra mai; le tappe da *sospettoso* seguono la difficoltà | Scenari del §4.6.2 |
| A9 | D-06: sguardi dimezzati a ogni livello, invariati da *calmo* | `PerceptionRulesTests` |
| A10 | D-07b: l'HUD non mostra né ascolta allerta, difficoltà o avanzamento | `ArchitectureTests` (nuova regola su `shared/ui/`) |
| A11 | `Core` non dipende da `Actors`; i numeri stanno solo nei `.tres`, validati e coperti da test | `ArchitectureTests`, `ArchetypeTests`, `DifficultyTests`, `archetypes_are_valid` |
| A12 | FIX-013: `RetargetDistance` 0,5, con l'effetto isolato misurato | Briefing del passo 2 |
| A13 | Guida e Architettura aggiornate | Revisione del PM |

## 7. Documentazione

- **Passo 3** (`gameplay-ia`): una sezione nuova della Guida, **«Difficoltà e avanzamento»** (§22.8 o la prima libera), con valori base, fattori, interpolazione, la tabella del §4.3.1 e come si aggiunge un fattore. Architettura §13.5: archetipi più profilo di difficoltà, risoluzione per tentativo.
- **Passo 4** (`gameplay-ia`): Guida §22.0 e nuova **§22.7 «L'allerta a livelli»**, con un esempio per difficoltà (a che minuto si arriva a ogni gradino restando fermi, nel prologo e a fine gioco); §22.4 per gli sguardi. Architettura §13.3.
- **Passo 5** (`gameplay-ia`): Guida §22.1 (stato `Hunt`) e §22.6 (ronda estesa, caccia); Architettura §13.4.
- **Passo 6** (`qualita`): Guida §29.2, §29.3 (banco per difficoltà) e §29.4.
- Le righe del Changelog vanno nei briefing. Nel rapporto, le proposte per il Backlog (stati di CR-025, CR-026 e FIX-013; NTH-003 ridotta al solo menu) e per il Piano (D-22 nel registro).

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):

- **Banco o gradualità fuori soglia** dopo il passo 6: il passo 7 si fa una volta sola, entro i margini del §4.7; poi stato Bloccato. Mai ritoccare percorsi, semi o soglie.
- **Gradualità invertita**, ad esempio *difficile* più facile di *normale* in qualche percorso oltre la tolleranza: è un difetto del modello, non della taratura. Fermarsi e descriverlo.
- **Serve un marcatore nuovo** nel prologo: è level design. Fermarsi.
- **Lo stato `Hunt`, la difficoltà o l'avanzamento richiedono di cambiare `PrologueLevel`, l'HUD, i menu o `project.godot`:** fermarsi.
- **Una partita cambia al passo 1:** il passo 1 non tocca il gioco, quindi è un difetto dello scenario.
- **Prestazioni:** se il passo fisico in caccia supera il doppio di quello in ronda, segnalarlo nel rapporto; non è un blocco.

## 9. Consegna

- I branch `sub/m1.6/qualita-1`, `gameplay-ia-2`, `gameplay-ia-3`, `gameplay-ia-4`, `gameplay-ia-5` e `qualita-6` (più `gameplay-ia-7` e `qualita-8` se servono), ciascuno con il suo briefing in `docs/tasks/M1.6/sub/`.
- Il rapporto in `docs/tasks/M1.6/RAPPORTO.md`, sul branch `sub/m1.6/team-leader`, con:
  - i numeri prima e dopo: banco per difficoltà, indugio per ritardo, effetto di FIX-013;
  - durata e token per subagente;
  - una checklist di playtest che comprenda almeno:
    1. il percorso di riferimento a *normale*: dev'essere un po' più accomodante di oggi, non banale;
    2. 4–5 minuti fermi nel buio a ovest a *normale*, poi il percorso: la guardia è visibilmente più nervosa e fa tappe ai nascondigli;
    3. farsi intravedere e poi nascondersi nel vicolo: dopo un'indagine seria la guardia allunga il giro, e prima o poi la lanterna arriva in fondo;
    4. le stesse prove a *principiante* e a *difficile* (F3), e a *normale* con avanzamento 1: la differenza si deve sentire soprattutto nei tempi di reazione.

## 10. Scelte approvate

Approvate dal committente il 5 dicembre 2026 con l'ordine: il Team Leader le applica così come sono.

1. **Tre gradi di difficoltà**: *principiante*, *normale* e *difficile*. Finché non c'è il menu (NTH-003) il gioco gira a *normale*; i nomi visibili al giocatore si decidono con il menu.
2. **I valori base sono quelli di *normale* a fine gioco.** Il prologo è avanzamento 0 e l'interpolazione fino a 1 è lineare. L'avanzamento lo fisserà la campagna, per capitoli, da M2; per ora vale 0 e si cambia solo con F3.
3. **I pesi della taratura seguono D-22**: prima di tutto la reazione (preavviso, crescita e oblio del sospetto), poi la ricognizione, poi l'inquietudine. A *normale* nel prologo: preavviso 0,78 s, sospetto ×0,85, oblio ×1,25.
4. **Nel prologo a *normale* il solo tempo si ferma a *sospettoso***, dopo 4 minuti e 30 secondi; la caccia arriva solo da uno spavento serio. A *principiante* il tempo si ferma a *inquieto*; a *difficile* arriva alla caccia in 4 minuti.
5. **Nessuna stupidità a ogni grado:** anche a *principiante* i percorsi negligenti falliscono almeno nel 90 % dei casi.
6. **Uno spavento serio**, cioè un'indagine con sospetto alto, porta a *sospettoso* o *in caccia* a ogni difficoltà.
7. **Ronda estesa sui nascondigli esistenti**, senza marcatori nuovi, e **segno sopra la testa invariato**.
8. **I numeri dei §4.3.1, §4.4 e §4.5** sono il punto di partenza; il Team Leader può tararli solo come dice il §4.7.


## 11. Revisione 3 (8 dicembre 2026): chiusura del task

Origine: [rapporto del Team Leader](RAPPORTO.md) con stato *Bloccato* su A4 e sull'avviso di Jolt. Decisioni del committente con il PM, 8 dicembre 2026. Il committente chiede di **chiudere in fretta il gameplay del prologo**: questo è l'ultimo giro del task.

**Decisioni.**
1. **A4 si misura sull'indugio, non sul percorso di riferimento.** Il percorso di riferimento è da esperto: non si fa mai vedere e finisce prima di qualunque gradino, quindi non sente D-22 (§7.1 del rapporto). Il criterio della revisione 2 era sbagliato (errore del PM). I passi 7 e 8 sono **annullati**: nessuna taratura.
2. **Avviso di Jolt** (Godot #110724, difetto noto del motore sotto `--headless --fixed-fps`, partite non toccate): il PM ha aggiunto a `tools/verify.ps1` e `tools/verify.sh` un'eccezione per il solo testo esatto, contata e stampata a ogni `verify`. Si toglie quando Godot lo corregge.
3. **Contatto (`Bump`) al guadagno base**, senza `SuspicionGainScale`: urtare una guardia non è uno stimolo lontano da interpretare e resta immediato a ogni grado (era 0,74 s a *normale* nel prologo, torna 0,63 s).
4. **Soglia del fondo del vicolo 0,85 m** (§7.4 del rapporto).
5. **`playability_by_difficulty` nel `verify` resta a 10 semi** (controllo rapido); la prova di A3 e A4 è la misura a 50 semi del passo 9b.
6. **Lo spavento che tiene il gradino** (deviazione §6.1 del rapporto, decisa dal committente il 5 dicembre) è confermato; il PM lo registra come nota a D-22.
7. **Le scelte dei subagenti** elencate nel §6.4 del rapporto sono confermate, salvo il contatto (punto 3). Vale la tabella del §4.3.1 anche per `SearchPointsScale` di *normale* (1,0 → 1,33): la frase «a *normale* la fine vale 1 ovunque» era imprecisa.
8. **`.claude/settings.json`**: il PM ha chiuso i varchi segnalati (push verso `refs/heads/task|milestone|feature|main|develop` in entrambe le shell; in PowerShell `HEAD:…`, `-f`, `--delete`, `git add --all`, `git add -u`).

**Passo 9 (sequenziale).** Base: la punta del task con la revisione 3, più i branch 1–6 già pubblicati. Il Team Leader porta la sua cartella su `origin/sub/m1.6/qualita-6` e da lì fa partire il passo 9a: i branch sono in linea, la revisione 3 la trova sul task (`git show origin/task/m1.6-allerta-e-ronda-estesa:docs/tasks/M1.6/ORDINE.md`); `verify.ps1` e `settings.json` aggiornati arrivano con il merge del PM, quindi nel worktree il subagente usa il `verify.ps1` del task (`git checkout origin/task/m1.6-allerta-e-ronda-estesa -- tools/verify.ps1`, **senza committarlo**).

- **9a · `gameplay-ia`** → `sub/m1.6/gameplay-ia-9`:
  - contatto al guadagno base (punto 3), con il test che lo copre;
  - le quattro correzioni della Guida del §8 del rapporto (§22.6 `RetargetDistance` 0,5; §22.1 preavviso effettivo; §27.2 F4/F5 dal briefing di `qualita-6`; §29 numero dei test).
- **9b · `qualita`**, da `sub/m1.6/gameplay-ia-9`, in un **worktree nuovo** (vale come verifica indipendente del passo 6) → `sub/m1.6/qualita-9`:
  - `playability_dawdling` accetta `--difficulty` e `--progression`; controlli di A4 come nella tabella del §6 (solo a 180 s per la gradualità; quelli del §4.6.4 restano a *normale*);
  - soglia di 0,85 m;
  - Guida §29: l'eccezione di Jolt (che cosa, perché, quando toglierla);
  - misura a 50 semi: quattro percorsi a *normale* nel prologo (D-09), negligenti a *principiante*, indugio a 180 s ai tre gradi nel prologo e a *difficile* con avanzamento 1;
  - partite Windows rigenerate (il contatto può cambiarle);
  - `verify` completo due volte.
- **Rapporto** aggiornato su `sub/m1.6/team-leader`.

**Quando fermarsi.** Solo se A3 o A4 non passano con i numeri attuali: stato *Bloccato* con le misure, **nessuna taratura**. Decide il committente con il PM.

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 5 dicembre 2026 | Prima stesura (bozza del PM) | — |
| 5 dicembre 2026 | Revisione 2, su indicazione del committente (D-22): profilo di difficoltà parametrico su grado e avanzamento; prologo più morbido; taratura soprattutto sui tempi di reazione, poi sulla ricognizione via via più pericolosa, poi sull'inquietudine. Passi da 7 a 8, stima da 3 a 4 giornate | Sì, 5 dicembre 2026 |
| 8 dicembre 2026 | Revisione 3 (§11): A4 sull'indugio; passi 7 e 8 annullati; passo 9 di chiusura; eccezione per l'avviso di Jolt nel `verify`; contatto al guadagno base; soglia del vicolo 0,85 m; `settings.json` corretto | Sì, 8 dicembre 2026 |
