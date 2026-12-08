# Rapporto M1.6 · Allerta a livelli e ronda estesa, parametriche su difficoltà e avanzamento

| | |
|---|---|
| Stato | **Bloccato** — passo 7 sospeso: il committente chiede il parere del PM prima della taratura (A4) |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 5 dicembre 2026 (revisione 2) |
| Branch del rapporto | `sub/m1.6/team-leader` |
| Base | `task/m1.6-allerta-e-ronda-estesa` a `0971c45` |
| Inizio · fine | 5 dicembre 2026, 14:40 · 8 dicembre 2026, 13:55 (pausa dal 5 alle 17:20 all'8 alle 12:25) |
| Esito del verify | Sulla punta di `qualita-6` (`9b3523a`): **GREEN 2 giri su 3, RED 1 su 3** solo per l'avviso Jolt (§7.2) — 291 test, 162 controlli negli scenari, tutti verdi in ogni giro |

## 1. In breve

Fatti i passi 1–6: profilo di difficoltà e avanzamento (D-22), allerta a quattro gradini con tempo, eventi e tetto (CR-025), ronda estesa da *sospettoso* e stato di caccia che perlustra il vicolo fino in fondo (CR-026), FIX-013, sei scenari nuovi, pannello F3, banco per difficoltà, partite di riferimento Windows. Nel gioco: a *normale* il prologo è un po' più morbido (preavviso 0,78 s), e indugiare ora costa (riuscita dal 92 % al 54 % dopo 270 s fermi).

**Da decidere:** il criterio **A4 (gradualità nel gioco)** non passa: a *difficile* con avanzamento 1 il percorso di riferimento riesce quanto a *normale* nel prologo (92 % e 92 %, servirebbe ≤ 72 %). Il passo 7 è previsto dall'ordine, ma il committente ha chiesto di sentire il PM prima di spendere un'ora e mezza di taratura e misura che, secondo l'analisi del §7.1, difficilmente basterà. Inoltre l'**avviso Jolt** rende il `verify` rosso a caso (§7.2).

## 2. Branch da unire, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` |
|---|---|---|---|---|
| 1 | `sub/m1.6/qualita-1` | `76dd125` | [sub/qualita-1.md](sub/qualita-1.md) | GREEN (misura del «prima») |
| 2 | `sub/m1.6/gameplay-ia-2` | `a3a4550` | [sub/gameplay-ia-2.md](sub/gameplay-ia-2.md) | GREEN |
| 3 | `sub/m1.6/gameplay-ia-3` | `d881702` | [sub/gameplay-ia-3.md](sub/gameplay-ia-3.md) | GREEN |
| 4 | `sub/m1.6/gameplay-ia-4` | `2581d76` | [sub/gameplay-ia-4.md](sub/gameplay-ia-4.md) | GREEN 2 su 3 (Jolt) su `ba82fe1`; la correzione `2581d76` è coperta dai test unitari e dal passo 6 |
| 5 | `sub/m1.6/gameplay-ia-5` | `1b45b08` | [sub/gameplay-ia-5.md](sub/gameplay-ia-5.md) | Coperta dal passo 6 (§6, cadenza ridotta) |
| 6 | `sub/m1.6/qualita-6` | `9b3523a` | [sub/qualita-6.md](sub/qualita-6.md) | **Non ancora**: la verifica indipendente in un altro worktree è rimandata a dopo la decisione su A4 (§6) |
| 7 | `sub/m1.6/team-leader` | questo rapporto | — | — |

Ogni branch parte dalla punta del precedente (modalità sequenziale), quindi le unioni sono avanzamenti in linea.

Nota: la milestone è avanzata a `5a78f2e` (CR-038 nel Backlog) dopo la creazione del task; nessun conflitto con i file di M1.6.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde | **Non verificato** | 291 test e 162 controlli verdi in tutti i giri, ma 1 giro su 3 RED per una riga `WARNING` di Jolt (§7.2) |
| A2 | Partite rigenerate in `windows/` | Verificato (Windows) | `dev/golden/windows/*.json`, *normale*/prologo, 50 semi; Linux al merge, del PM |
| A3 | D-09 a *normale* nel prologo; negligenti ≤ 10 % anche a *principiante* | Verificato | Riferimento 92 %; negligenti 0 % a *normale* e *principiante* (50 semi) |
| A4 | Gradualità: prologo *principiante* ≥ *normale* ≥ *difficile*; *difficile* a fine gioco ≥ 20 punti sotto *normale* nel prologo | **Non verificato** | Prologo 94 ≥ 92 ≥ 92 (passa); fine gioco 92 contro 92 (fallisce) |
| A5 | Il preavviso segue difficoltà e avanzamento | Verificato | `reaction_time_follows_difficulty`: 0,967 / 0,733 / 0,783 / 0,600 / 0,600 / 0,483 s entro un passo fisico; `DifficultyRulesTests` |
| A6 | CR-025, l'indugio costa | Verificato | `playability_dawdling` a *normale*: 92 / 96 / 82 / 54 % a 0 / 90 / 180 / 270 s |
| A7 | Gradini con tempo ed eventi, tetto del tempo, discesa lenta | Verificato | `alert_rises_with_time` (5 configurazioni), `alert_fades_after_a_scare` (80 s per gradino a *normale*), `AwarenessRulesTests` |
| A8 | CR-026: caccia fino al fondo, calma mai nel vicolo, tappe per difficoltà | Verificato | Tre scenari del §4.6.2; margine sul fondo del vicolo 0,018 m (§7.4) |
| A9 | D-06, sguardi dimezzati per livello, invariati da calmo | Verificato | `PerceptionRulesTests` (identici bit per bit da calmo) |
| A10 | L'HUD non ascolta allerta, difficoltà, avanzamento | Verificato | Regola nuova in `ArchitectureTests` |
| A11 | `Core` non dipende da `Actors`; numeri solo nei `.tres`, validati | Verificato | `ArchitectureTests`, `ArchetypeTests`, `DifficultyTests`, `archetypes_are_valid` esteso ai tre profili |
| A12 | FIX-013 con effetto isolato misurato | Verificato | Briefing del passo 2: nessun esito cambia su 200 partite; 6 catture con la guardia spostata di ~0,1 m |
| A13 | Guida e Architettura aggiornate | **Non verificato** | Quattro imprecisioni nella Guida (§8) |

## 4. Numeri prima e dopo

50 semi per configurazione, una sessione di Godot per configurazione, nessun altro Godot attivo.

| Misura | Prima (`0971c45`, passo 1) | Dopo (`9b3523a`, passo 6) |
|---|---|---|
| Riferimento, *normale* nel prologo | 46/50 (92 %), 55,4 s | 46/50 (92 %), 55,8 s |
| Riferimento, *principiante* nel prologo | — | 47/50 (94 %), 56,6 s |
| Riferimento, *difficile* nel prologo | — | 46/50 (92 %), 55,4 s |
| Riferimento, *difficile* a fine gioco | — | 46/50 (92 %), 53,0 s |
| Negligenti (fermo · dritto · torcia), *normale*, *principiante*, *difficile* | 0 · 0 · 0 /50 | 0 · 0 · 0 /50 a ogni grado |
| Indugio 0 / 90 / 180 / 270 s, *normale* | 92 / 94 / 90 / 92 % | 92 / 96 / 82 / 54 % |
| Indugio, *difficile* nel prologo (nota) | — | 92 / 90 / 0 / 0 % (a 270 s tutti per tempo scaduto: §7.3) |
| Effetto isolato di FIX-013 (passo 2) | — | Nessun esito cambiato su 200 partite |
| Partite di riferimento | Linux a 10 semi | Nate `dev/golden/windows/`, 50 semi, *normale*/prologo |
| Determinismo | — | *normale*/0 identico seme per seme in tre sessioni |

Andamento intermedio del riferimento a *normale*: 92 % (passi 1–2), 96 % (passi 3–4), 95 % su 20 semi (passo 5), 92 % (passo 6).

Numeri nuovi introdotti (tutti dall'ordine, nessuno deciso dal Team Leader):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `watchman.tres` | `RetargetDistance` | 0,5 | §4.2 (FIX-013) |
| `difficulty_{novice,normal,hard}.tres` | 14 fattori `…Start`/`…End` | tabella del §4.3.1 | §4.3.1 |
| `watch_awareness.tres` | `AlertGrace` · `AlertTimeRate` · `InvestigateUnrest` · `GlimpseUnrest` · `HuntAt` · `EventFade` | 60 · 1/60 · 0,35 · 0,10 · 0,8 · 1/120 | §4.4 |
| `watch_alert_{restless,suspicious,hunting}.tres` | `WaitScale` · `SpeedScale` · `ViewHalfAngleBonusDegrees` · `VisionGainScale` | 1,5/1,0/0/1,0 · 1,5/1,0/4/1,15 · 1,0/1,2/8/1,3 | §4.4 |
| `watch_gaze.tres` | `HidingGlanceShare` | 0,5 | §4.5 (prima costante nel C#) |
| `watchman.tres` | `ExtraStopRadius` | 6 | §4.5 |

Gli estremi dei `Check` dei campi nuovi li hanno scelti i subagenti, larghi; sono elencati nei briefing 4 e 5.

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `dev/PlayabilityBench.cs`, `dev/Scenarios.cs` | Scenario `playability_dawdling` (solo note) e misure del «prima» |
| 2 | `watchman.tres`, `ArchetypeTests` | FIX-013 |
| 3 | `shared/core/difficulty/` (nuova), `GameState.cs`, `shared/rules/DifficultyRules.cs`, `Actor.cs`, `Brain.cs`, componenti di sguardo e consapevolezza | Profilo di difficoltà e avanzamento, `Actor.Pace` risolto una volta per tentativo, gruppo *Reazione* applicato; Guida §22.8, Architettura §13.5 |
| 4 | `shared/rules/AwarenessRules.cs`, `AlertLevelProfile` e tre `.tres`, `AwarenessComponent`, `PerceptionComponent`, `GameEvents.cs`, cervello e stati | Allerta a quattro gradini, effetti dei gradini, sguardi D-06, evento `AlertLevelChanged`, `ForceLevel`/`FreezeTime`; Guida §22.0/§22.4/§22.7, Architettura §13.3 |
| 5 | `shared/rules/ReconRules.cs`, `WatchBrain.cs`, `WatchStates.cs` (`HuntState`), `GazeComponent`, archetipi | Ronda estesa, caccia a ciclo, numeri della ricognizione nei dati; Guida §22.1/§22.6, Architettura §13.4 |
| 6 | `dev/AlertScenarios.cs`, `dev/DevDifficulty.cs`, `PlayabilityBench.cs`, `DebugOverlay.cs`, `dev/golden/windows/` | Sei scenari, banco per difficoltà (`--difficulty`, `--progression`), F3 con F4/F5, partite Windows; Guida §29.2–§29.4 |

## 6. Deviazioni dall'ordine

1. **Lo spavento tiene il gradino (§4.4)**, deciso dal **committente** il 5 dicembre 2026. Con la formula scritta (livello = parte intera, spavento «almeno a 2/3»), il gradino scendeva al primo passo fisico di quiete: *sospettoso* e *in caccia* dopo uno spavento duravano un istante, contro il §2 e contro `alert_fades_after_a_scare`. Ora lo spavento porta l'inquietudine appena sotto N + 1 (`MathF.BitDecrement`, nessuna costante), l'inquietudine interna arriva appena sotto 4 e il livello resta tra 0 e 3: la guardia resta nel gradino per `1/EventFade` effettivo (80 s a *normale* nel prologo), poi scende di uno ogni `1/EventFade`. Dettaglio nel briefing del passo 4.
2. **Cadenza delle verifiche ridotta**, su indicazione del **committente**: `qualita` ha verificato i passi 2, 3 e 4, poi un punto di controllo finale al passo 6; il passo 5 è coperto dal passo 6, che ne ha rivisto il diff. Il Team Leader ha rivisto il diff di ogni passo.
3. **Verifica indipendente del passo 6 non ancora fatta** (§4 dell'ordine: «in un worktree diverso»): rimandata a dopo la decisione su A4, per non ripeterla se il passo 6 cambia.
4. **Scelte dei subagenti dove l'ordine taceva**, da confermare:
   - il contatto (`Bump`) usa il guadagno effettivo della vista, quindi anche `SuspicionGainScale`: a *normale* nel prologo l'allarme da contatto arriva in ~0,74 s invece di 0,63 (tornare alla base è una riga);
   - l'avanzamento è limitato a [0, 1] (NaN → 0);
   - lo scatto di testa conta solo all'inizio di uno sguardo causato da un percetto (anche dall'udito), non a ogni passo;
   - l'inizio d'indagine conta dalla ronda e dalla caccia, non durante indagine e perlustrazione;
   - la caccia visita «il più vicino non ancora visitato» (l'ordine dice solo «a ciclo, partendo dal più vicino»);
   - la sentinella (`Sentry`) non fa caccia né ronda estesa;
   - le tappe extra si fanno al passo di ronda e si lasciano appena il livello scende.
5. **Incoerenza nell'ordine:** il §4.3.1 dice «a *normale* la fine vale 1 ovunque», ma la tabella dà `SearchPointsScale` di *normale* 1,0 → 1,33. Il `.tres` segue la tabella; la Guida §22.8 dichiara l'eccezione.

## 7. Domande e blocchi

### 7.1 A4, gradualità nel gioco — **decisione richiesta prima del passo 7**

*Difficile* a fine gioco 92 % contro *normale* nel prologo 92 %; serve ≤ 72 %. Non è una gradualità invertita: la gradualità manca. In più, nel prologo i tre gradi sono quasi uguali (94 / 92 / 92).

Analisi del Team Leader: il percorso di riferimento è un percorso «a tempo». Si muove quando la guardia è voltata e lontana e finisce in ~55 s, prima di qualunque gradino di allerta (la grazia è di 60–90 s). Così i fattori di D-22 lo toccano poco:
- il preavviso più corto e il sospetto più rapido contano solo se la guardia lo intravede, cosa che il percorso evita per costruzione;
- inquietudine e ricognizione non entrano mai in gioco in 55 s.

Il passo 7 per *difficile* può muovere solo `ReactionTimeScaleEnd` (0,7–0,9, oggi 0,8) e `SuspicionGainScaleEnd` (1,0–1,25, oggi 1,15). Sono variazioni piccole su fattori che il percorso già sente poco: probabilmente non bastano a togliere 20 punti.

Opzioni:
1. **Passo 7 ai limiti dei margini** (0,7 e 1,25), poi rimisura (passo 8). Costa circa 1 h 30 min. Se fallisce: *Bloccato* con la misura.
2. **Rivedere il criterio** A4 per la fine del gioco: ad esempio misurarla su un percorso che sente la difficoltà (con un indugio, come `playability_dawdling`, dove *difficile* già crolla: 0 % a 180 s), oppure dichiarare che il percorso da tutorial non è lo strumento giusto per la gradualità a fine gioco.
3. **Rivedere il modello**: dare all'avanzamento un effetto anche nei primi 55 s (grazia più corta a fine gioco, sguardi spontanei più frequenti da *calmo*), o ampliare i margini del §4.7. Sono scelte di design, quindi del committente.

Il committente ha chiesto di procedere con il passo 7 solo dopo il parere del PM.

### 7.2 Avviso Jolt: `verify` rosso a caso

`WARNING: Jolt Physics job system exceeded the maximum number of jobs` (`jolt_job_system.cpp:123`):
- **nel `verify`:** 2 volte su 4 tra i passi 5 e 6, e 1 su 3 al passo 4;
- **fuori dal `verify`:** anche in sessioni brevi (circa un minuto), senza altri Godot attivi, in scenari diversi.

Le partite non cambiano. Il Team Leader non può filtrarlo né cambiare `verify.ps1` o le impostazioni di Jolt in `project.godot` (CLAUDE.md §3: non si aggira un blocco disattivando un controllo). Serve una decisione del PM e del committente:
- **un'impostazione del motore**, ad esempio il limite dei job di Jolt nelle impostazioni del progetto, da valutare con la documentazione di Godot 4.7;
- **un'eccezione documentata in `verify.ps1`** per quella sola riga;
- **un'indagine** con un ordine apposito.

Finché resta, A1 non si dimostra.

### 7.3 `playability_dawdling` a *difficile*

A 240 s la guardia entra in caccia e il percorso aspetta che sia in ronda diretta a est. A 270 s scadono tutti i tentativi in `Den`. Oggi è solo una nota; se il PM vuole controlli a *difficile*, il percorso va adattato alla caccia.

### 7.4 Margine sul fondo del vicolo

`hunting_guard_walks_alley_to_the_end` chiede meno di 0,8 m da `AlleyDeep`. La guardia si ferma per costruzione appena entra entro 0,8 m, con passi di ~0,03 m: la minima misurata è 0,782 m a ogni grado. Il controllo è stabile ma ha un margine di 0,018 m; un arresto esattamente a 0,8 m lo farebbe fallire. Proposta: soglia ≤ 0,8 m, oppure 0,85 m.

### 7.5 `playability_by_difficulty` nel `verify`

Nel `verify` gira a 10 semi: A4 vi passa solo per caso del campione (8/10 contro 10/10). Metterlo a 50 semi lo renderebbe probatorio e allungherebbe il `verify` di circa 4 minuti (oggi 368–378 s, prima del task ~197 s).

## 8. Proposte per i documenti del Project Manager

- **Changelog:** le righe sono nei sei briefing.
- **Backlog:**
  - CR-025: *In verifica* dopo la decisione su A4 e A1;
  - CR-026 (resto): *In verifica*;
  - FIX-013: chiudibile, A12 verificato;
  - NTH-003: ridotta al solo menu (i dati e i metodi `SetDifficulty`/`SetProgression` esistono);
  - voce nuova proposta, FIX P2: «avviso Jolt `maximum number of jobs` che rende il verify instabile» (§7.2).
- **Piano:** D-22 nel registro (già fatto dal PM); la deviazione del §6.1 come nota a D-07 o D-22. La nota del committente su CR-038 (il prologo conserva il tetto del solo tempo) è coerente con quanto fatto.
- **Guida**, quattro imprecisioni da correggere (le può fare `gameplay-ia` o `qualita` in un passo successivo):
  1. §22.6: `RetargetDistance` è ancora indicato a 0 e «da valutare in M1.6», invece vale 0,5;
  2. §22.1: «preavviso 0,6 s» è il valore base, va detto che l'effettivo dipende dalla difficoltà (0,78 s a *normale* nel prologo);
  3. §27.2: non descrive le novità del pannello F3 (F4 difficoltà, F5 avanzamento); il testo è nel briefing di `qualita-6`;
  4. §29: «circa 40 casi» di test unitari, ma sono 291.
- **`.claude/settings.json`** (governo, da proporre al committente):
  - per PowerShell mancano i divieti che Bash ha già: push su `HEAD:task/…`, `HEAD:milestone/…`, `HEAD:main`, `HEAD:develop`, `-f`, `git add --all`, `git add -u`;
  - un push su `HEAD:refs/heads/task/…` non è bloccato in nessuna delle due shell;
  - il push da PowerShell fallisce per le credenziali (non può chiederle), quindi i subagenti pushano da Bash.
- **Agenti:** `qualita` ha `model: sonnet` nella definizione; per scenari complessi il Team Leader passa Opus esplicitamente.

## 9. Checklist di playtest proposta

1. Il percorso di riferimento a *normale*: dev'essere un po' più accomodante di prima (preavviso 0,78 s) senza diventare banale.
2. Fermi 4–5 minuti nel buio a ovest a *normale*, poi il percorso:
   - attorno ai 3 minuti la guardia è più nervosa (soste più lunghe, sguardi più frequenti);
   - dopo 4 minuti e 30 secondi fa tappe ai nascondigli vicini ai punti di ronda.
3. Farsi intravedere e poi nascondersi nel vicolo:
   - dopo un'indagine seria la guardia resta sospettosa per circa 80 s e allunga il giro;
   - dopo uno spavento più forte va in caccia e la lanterna arriva in fondo al vicolo.
4. Le stesse prove a *principiante* e *difficile* (F3, poi F4), e a *normale* con avanzamento 1 (F5): la differenza si deve sentire soprattutto nei tempi di reazione. Dire se, a sensazione, *difficile* a fine gioco è abbastanza più duro (è il punto aperto di A4).
5. Leggibilità del pannello F3: livello e inquietudine sopra la guardia, difficoltà e avanzamento nell'angolo, cono effettivo.
6. Una guardia calma non entra mai nel vicolo; il segno `?`/`!` sopra la testa e l'HUD sono invariati.

## 10. Tempi e costi

| Agente | Passi | Durata | Token |
|---|---|---|---|
| Team Leader | coordinamento, revisione dei diff, rapporto | — | dal comando `/cost` (lo legge il committente) |
| `gameplay-ia` (Sonnet) | 2 | 2 min | 34 k |
| `gameplay-ia` (Opus) | 3 | 7 min | 131 k |
| `gameplay-ia` (Opus) | 4, con la correzione dello spavento | 17 min | 227 k |
| `gameplay-ia` (Opus) | 5 | 78 min (di cui ~60 di prove a mano con Godot) | 225 k |
| `qualita` (Sonnet) | 1 e verifiche dei passi 2, 3, 4 (stesso agente e worktree) | 18 + 5 + 5 + 25 min | 157 k in tutto |
| `qualita` (Opus) | 6 | 81 min | 298 k |
| `kit-di-livello` | — | — | — |
| **Totale subagenti** | | ~3 h 58 min | ~1,07 M |

Note sul lavoro dei subagenti:
- **Riuso del worktree:** le verifiche di `qualita` sono state fatte riprendendo lo stesso agente nel suo worktree, così Godot non ha reimportato il progetto a ogni passo.
- **Avviso Jolt:** è il principale ostacolo ai numeri affidabili; ha costretto a ripetere i `verify`.
- **Misure a 50 semi:** sono la voce di tempo più grande (circa un'ora al passo 6). Un banco più rapido, o sessioni parallele se l'avviso Jolt viene chiarito, accorcerebbe molto i passi di misura.
- **Prove a mano del passo 5:** `gameplay-ia` ha usato una sonda temporanea in `dev/`, non committata, per misurare tappe e caccia.
