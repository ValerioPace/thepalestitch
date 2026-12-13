# Rapporto M2.9 · Sensi su più piani, `NoiseBus` senza raggi inutili, sotto-scene visive degli attori

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 con S1–S4 come proposte (compresa S2) |
| Branch del rapporto | `sub/m2.9/team-leader` · il commit di questo rapporto |
| Base | `task/m2.9-sensi-su-piu-piani` a `b9870ae` |
| Inizio · fine | 13 dicembre 2026, 18:17 · 19:00 UTC (orologio della sessione cloud, D-38) |
| Esito del verify | **VERIFY: GREEN** su `c17589c` (task integrato, passi 1–5) — 509 test (27 d'architettura), 412 controlli negli scenari, 0 avvisi, nessuna riga `ERROR`/`WARNING` salvo l'avviso Jolt tollerato; durata 10 min 36 s |

Sessione cloud Linux (D-38). **Lo strumento Agent non era disponibile:** il Team Leader ha eseguito i cinque passi uno alla volta, ciascuno nel proprio worktree (`/home/claude/wt/m2.9-<agente>-<passo>`), e le verifiche in un worktree separato (`m2.9-qualita`), sempre su commit diversi da quello in lavorazione. Nessuna sincronizzazione richiesta da `STATO.md` per M2.9; la milestone è rimasta a `b9870ae` per tutto il task.

## 1. In breve

Vista, presenza e urto della guardia si limitano a una fascia di ±2 m attorno agli occhi (D-43): chi sta sul ballatoio sopra una guardia non è visto né «sentito», sulla stessa quota e a metà rampa nulla cambia; la guardia che indaga un rumore al piano sale la scala invece di fermarsi sotto (S2). L'udito non lancia più raggi verso chi è oltre il raggio del rumore (−77 % di raggi nel cortile, esito identico su 5385 coppie) e riusa una sonda per ascoltatore; la guardia ha la sua sotto-scena visiva `Visual`. **Partite di strada, interno e cortile identiche seme per seme** dopo ogni passo. Due osservazioni per il PM in §7, nessun blocco.

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Ultimo commit | Briefing | Controllo rapido |
|---|---|---|---|---|
| 1 | `sub/m2.9/gameplay-ia-1` | `10c74ee` | [sub/gameplay-ia-1.md](sub/gameplay-ia-1.md) | GREEN (26 controlli) |
| 2 | `sub/m2.9/qualita-2` | `55f9289` | [sub/qualita-2.md](sub/qualita-2.md) | Sulla propria punta: partite identiche, 8 controlli `floor_*` rossi **come atteso** senza il passo 1; con il passo 1 unito (`d523bfb`) GREEN |
| 3 | `sub/m2.9/gameplay-ia-3` | `78b2cb0` | [sub/gameplay-ia-3.md](sub/gameplay-ia-3.md) | GREEN (57 controlli) |
| 4 | `sub/m2.9/gameplay-ia-4` | `fa38f20` | [sub/gameplay-ia-4.md](sub/gameplay-ia-4.md) | GREEN |
| 5 | `sub/m2.9/qualita-5` | `716557d` | [sub/qualita-5.md](sub/qualita-5.md) | GREEN (47 controlli) |

Merge nel task: 1 → `261b55c`, 2 → `d523bfb` (1 prima di 2, come chiede l'ordine §4.2), 3 → `f06edfc`, 4 → `dddd7a3`, 5 → `2a49531`; registro dei turni chiuso in `5f59aba`. Poi questo rapporto (`sub/m2.9/team-leader`).

Ogni controllo rapido: `tools/verify.sh --quick --scenarios=…` con le partite di riferimento, `interior_playability_reference` e gli scenari del passo. Per il cortile su Linux (partite registrate su Windows, confronto solo sul tasso) le 30 storie seme per seme sono state confrontate con quelle della base: identiche a ogni passo e nel `verify` completo (tutte le 80 storie di strada, interno e cortile).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde | Verificato | `GODOT=godot bash tools/verify.sh` su `c17589c`: 509 test, 412 controlli, VERIFY GREEN |
| A2 | Partite di prologo e cortile identiche dopo ogni passo | Verificato | Controllo rapido di ogni passo e `verify`: `reference` e tre negligenti «10 games identical», `interior_reference` identico; cortile: storie dei 30 semi uguali alla base |
| A3 | Vista, presenza e urto nella fascia; stessa quota e metà rampa invariate | Verificato | `floor_below_does_not_feel_above`, `floor_below_does_not_see_above`, `floor_same_storey_sees`, `floor_stairs_within_band_sees`, `floor_bump_same_storey_only`: verdi; con `--negative` tutti rossi |
| A4 | `VerticalBand`, `StoreyTolerance` solo nei `.tres`; `Check` li pretende | Verificato | `ArchetypeTests` (valori, nessun default nel C#, `The_validation_requires_the_storey_numbers`), `archetypes_are_valid` |
| A5 | `RaiseGaze`/`LowerGaze` funzionano e nessuno stato li chiama | Verificato | `floor_raised_gaze_sees_above` (alzato: `Recognised`; abbassato: nulla; rialzato: allarme); `grep` in `shared/`: nessuna chiamata fuori da `PerceptionComponent` |
| A6 | (S2) Indagine e caccia raggiungono il piano del punto | Verificato | `floor_guard_climbs_to_a_noise`: primo sguardo attorno a quota 3,00 m dopo 11,7 s (sulla base: a quota 0, sotto il punto); `ReconRulesTests.Same_storey_within_the_tolerance` |
| A7 | Udito identico su ≥ 1000 coppie; nessun raggio oltre il raggio | Verificato | `hearing_is_unchanged`: 5385 coppie, 0 differenze (esito e raggio dopo i muri), 7064 → 1611 raggi; `--negative` rosso alla coppia di bordo |
| A8 | Nessun oggetto di Godot statico nei sensi; nessun «leaked at exit»; `scene_reload_survives_gc` verde | Verificato | `HearingProbe` è un campo della percezione, creato in `Attach`; `NoiseBus` resta senza oggetti statici; `verify` senza righe `ERROR`/`WARNING`; `scene_reload_survives_gc` verde |
| A9 | Raggi, byte, raccolte di `load_twelve_actors`, prima e dopo | Verificato (riportato) | §4 |
| A10 | Guardia senza mesh salvo S3, sotto-scene senza gioco, `Visual` presente | Verificato | `SceneSeparationTests` (+4 casi) |
| A11 | `ArchitectureTests` verdi; nessun file fuori dal §5 | Verificato, con una riga dichiarata | 27 `ArchitectureTests` verdi; `git diff --stat b9870ae..` solo file del §4/§5, più la registrazione di `hearing_is_unchanged` in `dev/Scenarios.cs` al passo 5 (§6) |

## 4. Numeri prima e dopo

`load_twelve_actors`, Linux cloud, seme `DefaultSeed`, 60 s (3600 passi). Banco: **non rimisurato**, come chiede l'ordine §3: il «prima» è il registro di `STATO.md` §5 (prologo 92 %, cortile 98 %, negligenti 0 %), e le partite identiche sono la prova (D-21).

| Misura | Prima (`b9870ae`) | Dopo (`37bc9c8`, stesso codice di gioco del task integrato) |
|---|---|---|
| Raggi per attore per passo, media · max | 0,850 · 4 | 0,823 · 3 |
| Raggi per passo, media · p95 · picco | 10,2 · 22 · 48 | 9,9 · 21 · 36 |
| · percezione, media | 7,00 | 7,00 |
| · udito, media · max | 0,33 · 15 | 0 · 0 |
| · sensore di luce, media | 2,88 | 2,88 |
| Byte per passo, attori (media · p95 · max) | 1868 · 3808 · 5760 | 1868 · 3808 · 5760 |
| Byte per passo, sensore di luce (media) | 461 | 461 |
| Byte per passo, replica dell'udito (media · max) | 258 · 186 496 | 0 · 0 |
| Byte per passo, resto del thread principale (media · max) | 753 · 90 976 | 523 · 2848 |
| Raccolte nei 60 s, gen0 · gen1 · gen2 | 0 · 0 · 0 | 0 · 0 · 0 |
| ms attori + sensi, media · p95 (non bloccante) | 0,412 · 0,652 | 0,359 · 0,557 |
| Partite di riferimento | — | identiche (nessuna rigenerazione) |

Numeri nuovi introdotti:

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `watch_senses.tres`, `sentry_senses.tres` | `VerticalBand` | 2,0 m | D-43, S4 |
| `watchman.tres`, `sentry.tres` | `StoreyTolerance` | 1,5 m | S2, S4 (metà del piano di D-24) |

Le misure sono Linux: il PM le ripete sul PC alla verifica (CR-059, certificazione punto 1).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `SenseProfile.cs`, `ArchetypeDef.cs`, 4 `.tres`, `PerceptionRules.cs`, `ReconRules.cs`, `PerceptionComponent.cs`, `WatchStates.cs` | Fascia verticale prima del raggio in `Sense` e `SeesInFocus`; `RaiseGaze`/`LowerGaze`; arrivi e perlustrazione con lo stesso piano (S2) |
| 2 | `dev/scenes/FloorsSmoke.tscn`, `dev/FloorScenarios.cs`, `StepMeter.cs`, `LoadScenario.cs` | Scena a due livelli, sette scenari `floor_*`, byte e raccolte nel carico |
| 3 | `HearingProbe.cs`, `NoiseBus.cs`, `LightSensor.cs`, `PerceptionComponent.cs`, `AlliesComponent.cs` | Uscita anticipata dell'udito, sonda per ascoltatore, `using` sui temporanei del motore |
| 4 | `shared/actors/bodies/watchman_visual.tscn`, `Watchman.tscn` | Sotto-scena visiva della guardia come nodo `Visual` |
| 5 | `dev/HearingReference.cs`, `FloorScenarios.cs`, `StepMeter.cs`, `LoadScenario.cs`, `SceneSeparationTests.cs` | Equivalenza dell'udito, misuratore allineato, separazione degli attori |

Documentazione: Guida §21.1, §21.6, §22.0, §22.2, §22.6, §29.5; Architettura §13.3, §13.6, §13.9, §13.11.

## 6. Deviazioni dall'ordine

1. **Esecuzione senza subagenti.** Nessuno strumento Agent nella sessione: produzione e verifica fatte dal Team Leader, in worktree separati e su commit distinti. Per CLAUDE.md §5.1 nessuno dovrebbe verificare il proprio lavoro: la verifica indipendente resta quella del PM.
2. **Negativi degli scenari «vede».** L'ordine §4.2 vuole `--negative` con `RaiseGaze(100)` per tutti; per `floor_same_storey_sees` e `floor_stairs_within_band_sees` alzare lo sguardo non cambia nulla, quindi il negativo **chiude la fascia** (`RaiseGaze(−3)`); `floor_raised_gaze_sees_above` nel negativo non alza lo sguardo; `floor_guard_climbs_to_a_noise` porta la tolleranza di piano a 100 m su una copia dell'archetipo. Tutti e sette rossi con `--negative`.
3. **Riflessione al passo 2.** Per compilare sulla punta senza il passo 1 (e mostrare che gli scenari falliscono), `FloorScenarios.cs` chiamava `RaiseGaze`/`StoreyTolerance` per riflessione; il passo 5 è passato alle chiamate dirette.
4. **Cordoli della rampa** nella scena di prova (§7, punto 2).
5. **Raccolte «nei 30 s».** Il carico misura 60 s: raccolte riportate sui 60 s.
6. **`dev/Scenarios.cs` al passo 5**: una riga per registrare `hearing_is_unchanged` (il file è del passo 2).
7. **Turni del PC**: i due controlli rapidi con `load_twelve_actors` dei passi 3 e 5 (meno di 2 minuti ciascuno) sono registrati a posteriori; nessun altro registro aperto (`turni/m2.1.md` vuoto).

## 7. Domande e osservazioni

Nessun blocco. Due osservazioni per il PM:

1. **Ginocchia sul bordo del vano (D-43).** Con calpestio a 3 m, le ginocchia di chi sta sul ballatoio sono a +1,83 m dagli occhi di una guardia al piano sotto: dentro la fascia di 2 m. Se la linea passa dal vano (giocatore sul bordo) può vedere un arto (sospetto forte, mai il riconoscimento). È D-43 come scritta; da guardare al playtest della casa (M2.5). Opzioni: lasciare così (realistico), oppure una fascia superiore più stretta (numero del committente).
2. **Rampa presa di fianco.** Nella scena di prova, senza cordoli, la guardia cercava di salire la rampa dal fianco vicino al piede (cuneo alto meno di 0,3 m: calpestabile per la mesh di navigazione, non per il `CharacterBody3D`) e restava contro lo spigolo. Nella casa di M2.4 va controllato che la rampa sia accessibile solo dal piede (muri o parapetti): con S2 le guardie di M2.5 la useranno. Nessun file di `levels/` toccato.
3. (Rischio, S2) Una meta su un piano **senza percorso** (un tetto in M2.7) non è più «raggiunta» da sotto: la guardia arriva in fondo al percorso e resta lì finché il sospetto non cambia stato. Da prevedere in M2.7.

## 8. Proposte per i documenti del Project Manager

- **Backlog:** CR-059 punti 1–2 **chiusi** (misura di byte e GC, riuso di un'istanza nei sensi: `HearingProbe`); G-1, G-2, C-2, C-3, M-04 *In verifica*; **C-4 resta a CR-017** (cache del gruppo delle luci: il gruppo si rilegge a ogni misura). Voce nuova proposta: *«M2.5: rampa della casa accessibile solo dal piede»* (correzione di livello, priorità alta prima di M2.5).
- **Nota ad ADR-021 per gli attori:** «Ogni attore ha un nodo `Visual` (`Node3D`, figlio diretto del corpo, all'origine) che istanzia la sua sotto-scena visiva (`shared/actors/bodies/*_visual.tscn`; il giocatore `shared/player/Mannequin.tscn`, S1). Il gioco non ne legge i figli; del giocatore legge la rotazione, che orienta i punti laterali del corpo. La luce di gioco e il suo vetro restano nella scena di gioco fino a M3 (S3). `SceneSeparationTests` lo controlla.»
- **STATO.md §5:** nessuna riga nuova del banco (nessun banco eseguito; partite identiche).

## 9. Checklist di playtest proposta

1. F6 su `dev/scenes/FloorsSmoke.tscn`, in piedi sul ballatoio sopra la guardia, anche vicino al vano — nessun sospetto (se sul bordo del vano le ginocchia la insospettiscono, annotarlo: §7.1).
2. Scendere sulla rampa davanti a lei — visto.
3. Salire sul ballatoio e avvicinarsi a una guardia messa lassù — come a terra.
4. (S2) Un passo di corsa sul ballatoio — la guardia sale la rampa e guarda attorno lassù, non sotto.
5. Una partita del prologo e una del cortile — nulla è cambiato.
6. In prima persona il manichino resta nascosto e le tinte del costume sono quelle scelte; la guardia si vede come prima (tunica, elmo, nasale, lanterna).

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader | coordinamento, merge, rapporto | — | ≈ 10 min | dal comando `/cost` a fine sessione |
| Team Leader come `gameplay-ia` | 1, 3, 4 | produzione | ≈ 14 min | — (nessun Agent) |
| Team Leader come `qualita` (scrittura) | 2, 5 | produzione | ≈ 12 min | — |
| Team Leader come `qualita` (controlli) | 7 controlli rapidi, prove di scenario, `verify` completo | qualità | ≈ 26 min di macchina (≈ 15 min in parallelo alla produzione) | — |
| **Totale produzione** | | | ≈ 26 min | |
| **Totale qualità** | | | ≈ 26 min di macchina | |
| **Quota qualità** | | | ≈ 50 % del tempo di macchina; ≈ 25 % del tempo di sessione | obiettivo < 35 % |

Orari dall'orologio della sessione cloud; le durate sono approssimate (nessun risultato di Agent da cui leggerle). La quota di macchina supera l'obiettivo perché il `verify` completo su 2 CPU dura 10 min 36 s, da solo quanto metà della produzione; i controlli rapidi sono girati in background mentre si scriveva il passo successivo.

Banchi completi eseguiti: nessuno.

Note: senza subagenti il lavoro è stato più rapido ma senza revisione indipendente; conviene che il PM rilegga in particolare `NoiseBus.Damped` (riassegnazione di `Exclude`) e `WatchStates.OnMyStorey`.
