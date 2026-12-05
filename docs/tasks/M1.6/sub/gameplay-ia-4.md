# Briefing M1.6 · passo 4 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.6/gameplay-ia-4` · ultimo commit di codice `251bc7b` |
| Base | `d881702` (punta di `sub/m1.6/gameplay-ia-3`) |
| Passo dell'ordine | 4 · Allerta a quattro livelli, CR-025 (§4.4) |
| Build e test | 0 avvisi · 257 test verdi (nel worktree) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Ogni guardia ha l'inquietudine (parte del tempo con tetto + parte degli eventi) e un livello a quattro gradini (D-07) che governa cono, vista, sguardi, soste e passo di ronda. Gli eventi nascono dai punti del cervello che esistevano già; il livello si annuncia con `GameEvents.AlertLevelChanged`, che l'HUD non ascolta (D-07b, regola A10). La ronda come percorso non cambia.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/rules/AwarenessRules.cs` (+ `.uid`) | Nuovo, puro. `AlertLevel { Calm, Restless, Suspicious, Hunting }`; `MaxUnrest` = 3 (strutturale, D-07); `TimeUnrest`, `Unrest`, `Level` (= `floor`), `AddEvent`, `AtLeast`, `AfterInvestigation`, `FadeEvents`, `GlanceExponent`, `ViewHalfAngleBonus`, `VisionGainFactor` |
| `thepalestitch_project/shared/rules/PerceptionRules.cs` | `NextGlanceDelay(u, calmMean, int halvings)`: media `calmMean × 0,5^n` (dimezzamenti in `float`, identici bit per bit a prima per n = 0 e 1) |
| `thepalestitch_project/shared/actors/archetypes/AlertLevelProfile.cs` (+ `.uid`) | Nuovo `[GlobalClass]`: `WaitScale`, `SpeedScale`, `ViewHalfAngleBonusDegrees`, `VisionGainScale`, con `Check` |
| `thepalestitch_project/shared/actors/archetypes/watch_alert_{restless,suspicious,hunting}.tres` | Nuovi, valori del §4.4 |
| `thepalestitch_project/shared/actors/archetypes/AwarenessProfile.cs` | Gruppi *Suspicion*, *Alert*, *Alert levels*; campi `AlertGrace`, `AlertTimeRate`, `InvestigateUnrest`, `GlimpseUnrest`, `HuntAt`, `EventFade`, `Restless`, `Suspicious`, `Hunting`; `Effects(AlertLevel)`; `Check` esteso (anche alle tre risorse) |
| `thepalestitch_project/shared/actors/archetypes/watch_awareness.tres` | Valori base del §4.4 e riferimenti ai tre gradini |
| `thepalestitch_project/shared/actors/archetypes/ArchetypeDef.cs` | `Validate`: `Awareness.HuntAt` tra `SearchAt` e 1 |
| `thepalestitch_project/shared/actors/components/AwarenessComponent.cs` | Allerta: stato, valori effettivi (× `Actor.Pace`), effetti del livello, metodi degli eventi, `PassTime`, metodi di sviluppo `ForceLevel`/`FreezeTime`; `See` usa `FocalGain` = `VisionGain` × fattore del livello |
| `thepalestitch_project/shared/actors/components/GazeComponent.cs` | `Prime(int)`, `Glance(dt, int, …)`; `React` restituisce `true` quando comincia uno sguardo causato da un percetto (o ne prende uno spontaneo); gli sguardi spontanei passano da un `Begin` privato |
| `thepalestitch_project/shared/actors/components/PerceptionComponent.cs` | `ViewHalfAngleDegrees` effettivo (base + bonus del livello), usato da `Sense` |
| `thepalestitch_project/shared/actors/brain/Brain.cs` | `Tick`: `Awareness.PassTime(dt)` dopo `Acquire`, `Prime(GlanceExponent)`; `PerceivedNow`; `LookAt` → `OnGlimpse` |
| `thepalestitch_project/shared/actors/brain/WatchBrain.cs` | `Investigate` → `OnInvestigationStarted` (solo dalla ronda); `EndInvestigation`; `Idle` → `Settle` e `Glance` con l'esponente; `PatrolWait`, `PatrolSpeed` |
| `thepalestitch_project/shared/actors/brain/WatchStates.cs` | Ronda con `PatrolWait`/`PatrolSpeed`; `InvestigateState` chiama `EndInvestigation` a fine indagine |
| `thepalestitch_project/shared/actors/Actor.cs` | Emette `GameEvents.AlertLevel` al cambio di gradino, dopo il passo (come il sospetto) |
| `thepalestitch_project/shared/core/GameEvents.cs` | Solo l'evento nuovo `AlertLevelChanged` e `AlertLevel(Node, AlertLevel)` (autorizzazione del §5) |
| `tests/ThePaleStitch.Tests/Tests/AwarenessRulesTests.cs` | Nuovo |
| `tests/ThePaleStitch.Tests/Tests/PerceptionRulesTests.cs` | Sguardi con l'esponente; A9 |
| `tests/ThePaleStitch.Tests/Tests/ArchetypeTests.cs` | Campi nuovi di `watch_awareness.tres`, i tre gradini, i riferimenti |
| `tests/ThePaleStitch.Tests/Tests/ArchitectureTests.cs` | Regola A10 su `shared/ui/` |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.0, §22.4, nuova §22.7, §22.8 (eccezione di `SearchPointsScale`, colonna *Applicato*, valori effettivi) |
| `docs/tech/ARCHITECTURE.md` | §13.3 (allerta nel componente, `Brain.Tick`, eventi), riga di `AwarenessProfile` nel §13.5 |

`shared/senses/` non è stato toccato: `PerceptionComponent` sta in `shared/actors/`.

### Dove si aggiornano tempo ed eventi nel passo

```
Brain.Tick(dt)
    Perception.Acquire()
    Awareness.PassTime(dt)                 NUOVO: t += dt (se non congelato), parte del tempo
    Gaze.Prime(Awareness.GlanceExponent)   era Prime(Uneasy)
    se non in allarme:
        p = Perceive();  PerceivedNow = p.Valid && p.Perceived
        Appraise  → LookAt → Gaze.React true → Awareness.OnGlimpse()
        Decide    → WatchBrain.Investigate (dalla ronda) → Awareness.OnInvestigationStarted()
        Idle      → in ronda: se !PerceivedNow && !Uneasy → Awareness.Settle(dt); poi Gaze.Glance(dt, GlanceExponent, …)
    Act       → InvestigateState, fine indagine → WatchBrain.EndInvestigation() → Awareness.OnInvestigationEnded(SearchAt)
Actor._PhysicsProcess: dopo Brain.Tick, Locomotion e presentatori → GameEvents.AlertLevel se il livello è cambiato
```

Ordine di `Brain.Tick` invariato: una chiamata in più all'inizio (`PassTime`, nessuna casualità, nessuna allocazione), motivata dal fatto che tutto il passo deve vedere la stessa parte del tempo. Anche `Hear` (fuori dal ciclo, evento del `NoiseBus`) passa da `Investigate` e `LookAt`, quindi produce gli stessi eventi.

### Metodi di sviluppo e letture (`AwarenessComponent`)

```csharp
public void ForceLevel(AlertLevel? level);   // null libera; il livello forzato governa effetti ed evento
public void FreezeTime(bool frozen);         // ferma/riavvia Elapsed e TimeUnrest
```

In lettura: `Elapsed`, `TimeUnrest`, `EventUnrest`, `Unrest`, `NaturalLevel` (senza forzatura), `Level`, `ForcedLevel`, `TimeFrozen`, `GlanceExponent`; effettivi `AlertGrace`, `AlertTimeRate`, `TimeUnrestCap`, `InvestigateUnrest`, `GlimpseUnrest`, `EventFade`, `LevelEffectScale`; effetti `LevelEffects`, `WaitScale`, `SpeedScale`, `ViewHalfAngleBonus`, `SightGainFactor`, `FocalGain`. Inoltre `PerceptionComponent.ViewHalfAngleDegrees` (cono effettivo) e `GameEvents.AlertLevelChanged`. Per gli scenari del §4.6.2: grazia e intervallo effettivi sono `AlertGrace` e `1 / AlertTimeRate`; il ritorno alla calma è `1 / EventFade`.

## Numeri introdotti o cambiati

Tutti dall'ordine M1.6 §4.4, approvato il 5 dicembre 2026.

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `watch_awareness.tres` | `AlertGrace` | 60 s | §4.4 (prologo a *normale* 90 s) |
| `watch_awareness.tres` | `AlertTimeRate` | 0,0166667 /s (1/60) | §4.4 |
| `watch_awareness.tres` | `InvestigateUnrest` | 0,35 | §4.4 |
| `watch_awareness.tres` | `GlimpseUnrest` | 0,10 | §4.4 |
| `watch_awareness.tres` | `HuntAt` | 0,8 | §4.4 (campo nuovo: non esisteva con altro nome) |
| `watch_awareness.tres` | `EventFade` | 0,0083333 /s (1/120) | §4.4 |
| `watch_alert_restless.tres` | `WaitScale` / `SpeedScale` / `ViewHalfAngleBonusDegrees` / `VisionGainScale` | 1,5 / 1,0 / 0 / 1,0 | §4.4 |
| `watch_alert_suspicious.tres` | idem | 1,5 / 1,0 / 4 / 1,15 | §4.4 |
| `watch_alert_hunting.tres` | idem | 1,0 / 1,2 / 8 / 1,3 | §4.4 |

Riusati: `SearchAt` (0,5, in `ArchetypeDef`, non in `AwarenessProfile`) e `UneasyAt` (0,25). Applicati da `Actor.Pace` (§4.3.1): `AlertGraceScale`, `AlertTimeRateScale`, `EventUnrestScale` (su `InvestigateUnrest` e `GlimpseUnrest`), `EventFadeScale`, `TimeUnrestCap`, `LevelEffectScale`.

Intervalli dei `Check` (scelti da me, larghi, come quelli esistenti): `AlertGrace` [0, 3600]; `AlertTimeRate`, `EventFade` > 0; `InvestigateUnrest`, `GlimpseUnrest` [0, 3]; `HuntAt` [`InvestigateAt`, 1] e, in `ArchetypeDef.Validate`, [`SearchAt`, 1]; `WaitScale` [0,1, 10]; `SpeedScale` [0,1, 3]; `ViewHalfAngleBonusDegrees` [0, 30]; `VisionGainScale` [0,1, 3]; i tre gradini obbligatori.

Tempi effettivi restando fermi (Guida §22.7): *normale* nel prologo inquieto a 179,6 s, sospettoso a 269,1 s, poi fermo (tetto 2); *principiante* nel prologo inquieto a 240 s e fermo; *difficile* nel prologo inquieto 120 s, sospettoso 180 s, caccia 240 s.

## Test e scenari

- `AwarenessRulesTests` (nuovo): livello = `floor` (anche NaN e oltre 3), tetto 3, grazia, tetto del tempo (0, 1, 2), il tempo non scende mai, **prologo a normale** (calmo a 179 s, inquieto a 180 s, inquieto a 269 s, sospettoso a 270 s, fermo a 3600 s), principiante fermo a inquieto e difficile in caccia a 240 s, somma ed estinzione degli eventi (mai sotto 0, mai sopra 3), un gradino in `1/EventFade` a 144 Hz, spavento da perlustrazione → sospettoso con qualunque parte del tempo < 2, spavento da caccia → caccia anche oltre il tetto, nessun abbassamento, esponente degli sguardi (8 casi), **esempi dell'ordine** (+4,8° e ×1,18 a 0,6; +9,6° e ×1,36 a 1,2; più 1,0 e 0,4).
- `PerceptionRulesTests`: A9, da *calmo* il ritardo è identico bit per bit alla regola di prima (5000 estrazioni, inquieto e no); dimezzamento per livello (10, 5, 2,5, 1,25 s) col minimo di 2,5 s; in caccia tra 2,5 e 3,125 s.
- `ArchetypeTests`: i sei campi nuovi, i tre gradini (un 0 può mancare, l'editor lo toglie), i riferimenti `Restless`/`Suspicious`/`Hunting` a `ext_resource` giusti.
- `ArchitectureTests`, A10: `shared/ui/` non contiene `AlertLevel`, `AlertLevelChanged`, `DifficultyDef`, `DifficultyFactors`, `Difficulty`, `Progression` (sorgenti e scene).
- Controllo a mano (non è il `verify`): importazione del worktree, `archetypes_are_valid` verde (il `Check` esteso passa), `glances_are_warned_and_seeded` verde (preavviso minimo 0,77 s), `lit_torso_in_cone_is_instant_alarm` allarme in 0,05 s (D-05 intatto). Banco indicativo a **20 semi** (non è la misura del passo 6), Windows, `--scenario=playability --runs=20`: riferimento 20/20 (100 %, tempo medio 55,5 s), i tre negligenti 0/20; `playability_dawdling` 0 s 20/20, 90 s 19/20, 180 s 18/20, 270 s 14/20 (70 %). Nessuna riga `ERROR`/`WARNING` nel log.

Atteso: le partite di riferimento cambiano (cambio di gameplay voluto, si rigenerano al passo 6). `dev/golden/` non toccata.

## Righe proposte per il Changelog

### Aggiunto
- Allerta a quattro livelli della guardia (CR-025, D-07): *calmo*, *inquieto*, *sospettoso*, *in caccia*. Il livello sale con il tempo passato nel livello (dopo una grazia, fino a un tetto) e con indagini, scatti di testa e spaventi seri, e scende lentamente nella ronda tranquilla. Governa sguardi (media dimezzata a ogni gradino, D-06), ampiezza del cono focale, guadagno della vista, soste e passo di ronda. Numeri in `watch_awareness.tres` e nei nuovi `watch_alert_*.tres` (`AlertLevelProfile`), regole in `AwarenessRules`; grazia, ritmo, peso degli eventi, ritorno alla calma, tetto del tempo e intensità degli effetti seguono la difficoltà (D-22). A *normale* nel prologo, restando fermi, la guardia è inquieta dopo 3 minuti e sospettosa dopo 4 minuti e mezzo; il solo tempo non porta alla caccia.
- `GameEvents.AlertLevelChanged`, emesso al cambio di gradino; l'HUD non lo ascolta (D-07b, nuova regola d'architettura su `shared/ui/`).

### Modificato
- Gli sguardi spontanei usano l'esponente del livello d'allerta al posto del solo «inquieto»; da *calmo* restano identici (D-06).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **Discesa dopo uno spavento: incoerenza tra formula e scenario del §4.6.2 (da decidere).** Con `livello = floor(Unrest)` e «porta il totale almeno a 2», dopo un'indagine con picco ≥ `SearchAt` il totale vale esattamente 2: appena la guardia torna alla ronda tranquilla (sospetto < 0,25) la parte degli eventi comincia a scendere e il livello passa **subito** a *inquieto*; torna *calmo* dopo `1/EventFade` (con il tempo a 0). Lo scenario `alert_fades_after_a_scare` («dopo `1/EventFade` torna inquieta») così non è vero; e la ronda estesa da *sospettoso* del passo 5, dopo uno spavento, durerebbe solo per la perlustrazione e i pochi secondi in cui il sospetto resta sopra 0,25. Ho implementato la formula com'è scritta. Se il PM vuole che lo spavento tenga il gradino per `1/EventFade`, basta che «almeno a N» diventi «almeno a N + 1 − ε» (un solo punto: `AwarenessRules.AfterInvestigation`, più due test); oppure si corregge il testo dello scenario («inquieta subito, calma dopo `1/EventFade`»). È una scelta del committente.
2. **Parte degli eventi limitata a 3** (`AddEvent`, `AtLeast`): non prevista dall'ordine; oltre 3 non cambierebbe nessun livello e allungherebbe solo il ritorno alla calma.
3. **Che cosa conta come scatto di testa (`GlimpseUnrest`).** `Appraise` chiama `LookAt` a ogni passo finché percepisce qualcosa: conto solo quando `React` **comincia** uno sguardo, o quando un percetto prende il posto di uno sguardo spontaneo in corso; i ritocchi non contano. Contano tutti i sensi, udito compreso (`Hear` → `LookAt`).
4. **Inizio d'indagine** conta solo dalla ronda (la caccia arriva al passo 5): un rumore durante l'indagine o la perlustrazione riorienta senza evento, come dice «dalla ronda o dalla caccia».
5. **Ritorno alla calma** solo in ronda, con `PerceivedNow` falso (niente percetti, o nessun bersaglio) e sospetto sotto `UneasyAt`; non durante indagine, perlustrazione o allarme. `PerceivedNow` è una proprietà nuova, protetta, di `Brain`.
6. **Sosta di ronda**: il timer si imposta lasciando il punto precedente, come prima; vale il livello di quel momento. Anche il ritorno della sentinella al suo posto usa il passo del livello.
7. **Il guadagno del livello** agisce solo in `See` (vista focale), non su `Bump` né sulla presenza, come dice il §4.4.
8. **`ForceLevel`** forza anche l'evento `AlertLevelChanged` e tutti gli effetti; inquietudine, tempo ed eventi continuano sotto e restano leggibili (`NaturalLevel`). `FreezeTime` ferma `Elapsed` e quindi la parte del tempo; la riavvia da dov'era.
9. Per il passo 6: `dev/DebugOverlay.cs` disegna il cono con `Perception.Profile.ViewHalfAngleDegrees` (base); per vedere quello del livello va usato `Perception.ViewHalfAngleDegrees`. Gli scenari che confrontano il preavviso con `Gaze.Profile.ReactionTime` restano veri (vedi briefing del passo 3).
10. Nessuna casualità nuova (l'allerta cambia solo la media degli sguardi, stesso generatore, stesso ordine di estrazione); nessuna allocazione per passo; nessun `_PhysicsProcess` nei componenti. Il segno sopra la testa (`MarkComponent`) non è cambiato.
