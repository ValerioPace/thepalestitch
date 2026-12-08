# Briefing M1.6 · passo 6 · qualita

| | |
|---|---|
| Branch | `sub/m1.6/qualita-6` · commit `ae07fab` (scenari, F3, banco, Guida), `5c0c6d6` (partite Windows) |
| Base | `1b45b08` (punta di `sub/m1.6/gameplay-ia-5`) |
| Passo dell'ordine | 6 · Scenari, F3, banco per difficoltà, partite Windows (§4.6); punto di controllo finale del passo 5 |
| Build e test | 0 avvisi · 291 test verdi (nessun test unitario cambiato) |
| Verifica di `qualita` | 3 `verify` sulla punta: 2 GREEN, 1 RED per l'avviso Jolt (sotto); 291 test, **162 controlli** superati, 0 falliti in tutti e tre. Banco a 50 semi: **la gradualità nel gioco non è rispettata** (A4) |

## Che cosa ho fatto

Pannello F3 con allerta, difficoltà e avanzamento; sei scenari nuovi dell'allerta e della ricognizione, ognuno con una prova negativa (`--negative`); banco di giocabilità parametrico su difficoltà e avanzamento, con i controlli di D-09, di gradualità e dell'indugio; profili di difficoltà in `archetypes_are_valid`; partite di riferimento Windows. Il gioco non è toccato (`shared/`, `levels/`, `frontend/` invariati).

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/DevDifficulty.cs` (+ `.uid`) | Nuovo: accesso di sviluppo ai tre profili (`Set`, `Reset`, `Active`, `Describe`), solo per F3 e scenari |
| `thepalestitch_project/dev/AlertScenarios.cs` (+ `.uid`) | Nuovo: i sei scenari del §4.6.2, `HidePlayer`, sonda di luce in `AlleyDeep` |
| `thepalestitch_project/dev/PlayabilityBench.cs` | `--difficulty`, `--progression` (default normale/0, valore non valido = controllo fallito); `At(config, …)` con `try/finally` che riporta a normale/0; D-09 del riferimento e `GoldenRuns.Verify` solo a normale/0; negligenti ≤ 10 % a ogni configurazione; nuovo `playability_by_difficulty`; controlli di `playability_dawdling` a normale/0, note altrove (con «tempo scaduto») |
| `thepalestitch_project/dev/DebugOverlay.cs` | Sopra ogni guardia `Label3D` con livello e `Unrest`; riga di allerta (tempo + eventi, forzata o no, cono effettivo, preavviso effettivo); angolo in alto a destra con difficoltà e avanzamento; **F4** cicla la difficoltà, **F5** l'avanzamento (0 · 0,5 · 1), solo a pannello acceso, dal tentativo successivo; cono disegnato con `Perception.ViewHalfAngleDegrees` (effettivo); colore per `Hunt`. F4/F5 non sono azioni di input (nessuna modifica a `project.godot`): nessuna collisione con la mappa (W/A/S/D, frecce, C, Ctrl, Shift, E, Q, R, V, Esc, Spazio, Invio, F3) |
| `thepalestitch_project/dev/Scenarios.cs` | Sette righe in `All`; `debug_overlay_toggles` prova F4/F5 (ciclo, tentativo in corso invariato, tentativo dopo con il nuovo grado, F4 inerte a pannello spento); `PressKey` |
| `thepalestitch_project/dev/PerceptionScenarios.cs` | `archetypes_are_valid` valida i tre profili di `shared/core/difficulty/`, uno per grado, e che il gioco parta a normale/0 (A11); i due scenari sul preavviso usano `Gaze.ReactionTime` (effettivo) |
| `thepalestitch_project/dev/ScenarioContext.cs` | `Negative` (`--negative`), `Step` (secondi di un passo fisico) |
| `thepalestitch_project/dev/golden/windows/*.json` | Nuove: quattro percorsi, normale/0, **50 semi** |
| `docs/tech/TECHNICAL_GUIDE.md` | §29.2 (scenari nuovi, difficoltà negli scenari, metodi di sviluppo, `--negative`, filtro «contiene»), §29.3 (banco per difficoltà, indugio), §29.4 (partite solo a normale/0, Windows a 50 semi, stato all'8 dicembre) |

## Numeri introdotti o cambiati

Nessun numero di gioco. Soglie degli scenari, tutte dall'ordine §4.6: D-09 80 % / 10 %; gradualità 5 punti per gradino e 20 punti a fine gioco; indugio 80 %, −20 punti a 270 s, +10 punti al massimo tra ritardi; luce > 0,08 e distanza < 0,8 m in fondo al vicolo; tolleranza di un passo fisico per i tempi dell'allerta e del preavviso. Scelta mia: tolleranza **0,5 s** sui tempi di ritorno alla calma (`alert_fades_after_a_scare`), come `AwarenessRulesTests`, perché la parte degli eventi scende per somme in virgola mobile su migliaia di passi.

## I sei scenari (tutti verdi; tutti rossi con `--negative`)

| Scenario | Esito e misure | Prova negativa (`--negative`) |
|---|---|---|
| `alert_rises_with_time` | 5 configurazioni. Primo passo a ogni gradino, atteso → misurato: *principiante* 0: inquieto 240,000 → 240,002 s, fermo; *principiante* 1: 150,000 → 150,007, 225,000 → 225,006; *normale* 0: 179,552 → 179,567, 269,104 → 269,112, fermo a sospettoso fino a 363,6 s; *difficile* 0: 120 → 120,011, 180 → 180,000, 240 → 240,002 e `Hunt` nello stesso passo; *difficile* 1: 90,113 → 90,121, 135,225 → 135,228, 180,338 → 180,350, `Hunt` nello stesso passo. Tutti entro un passo (16,7 ms); parte degli eventi sempre 0 | Tempo bloccato: «never» a ogni gradino, 7 controlli rossi |
| `alert_fades_after_a_scare` | *principiante* 0: picco 0,55 → sospettoso, inquieto dopo 60,02 s di ronda tranquilla (1/EventFade = 60,0), calmo dopo 120,02; *normale* 0: picco 0,57 → sospettoso, inquieto dopo 79,98 s (80,0), calmo dopo 159,97. Parte del tempo ferma (0,000) | Nessun intravisto: picco 0, resta calmo, rosso |
| `reaction_time_follows_difficulty` | Preavviso dopo un rumore alle spalle, atteso → misurato: *principiante* 0,960 → 0,967 / 0,720 → 0,733; *normale* 0,780 → 0,783 / 0,600 → 0,600; *difficile* 0,600 → 0,600 / 0,480 → 0,483 (avanzamento 0 / 1) | Difficoltà scelta dopo il caricamento: 0,783 a ogni grado, 5 rossi su 6 (verde solo *normale* 0, com'è giusto) |
| `calm_guard_never_enters_alley` | 300 s, 7 giri, 0 nascondigli spazzati; distanza minima dal rettangolo del vicolo (x −9,5…−7,5, z −10,5…−3,0) **4,22 m** | Forzata a caccia: dentro dopo 63 s, rosso |
| `hunting_guard_walks_alley_to_the_end` | *principiante*, *normale*, *difficile* nel prologo: `Hunt` al primo passo; distanza minima da `AlleyDeep` **0,782 m** a 73–75 s (**margine 0,018 m**, identico ai tre gradi); luce in fondo al vicolo 0,038 senza la guardia, fino a 0,503–0,525 con la lanterna | Forzata a calma: mai sotto 9 m, luce 0,040, rosso |
| `suspicious_round_has_extra_stops` | *normale* 0: 4 + 4 tappe in due giri, 1 per punto, la più lontana a 5,59 m (raggio 6); *principiante* 0: nessuna tappa in due giri; *difficile* 1: 8 + 8 tappe, 2 per punto, la più lontana a 8,99 m (raggio 9) | Forzata a inquieta: 0 tappe, rossi i controlli di *normale* e *difficile* (*principiante* resta verde, giustamente) |

**Margine di 0,8 m.** La guardia smette di camminare appena è entro 0,8 m (`HidingPlaceReach`, condizione `≤ 0,8`), con passi di circa 0,03 m per passo fisico a 1,8 m/s: si ferma per costruzione tra circa 0,77 e 0,80 m. Lo scenario chiede `< 0,8`: oggi 0,782, stabile e identico ai tre gradi e ripetibile seme per seme. Rischio reale ma piccolo: un cambio di percorso o di angolo d'arrivo può portare l'arresto più vicino a 0,8, e il caso «esattamente 0,8» passerebbe dalla guardia e fallirebbe lo scenario. Non cambio la soglia (è dell'ordine).

## Banco a 50 semi (Windows, una configurazione per sessione, nessun altro Godot)

Prima = passo 1 (`qualita-1`, punta del task, prima di M1.6). Dopo = ora.

| Percorso | Prima (normale) | *Normale*, 0 | *Principiante*, 0 | *Difficile*, 0 | *Difficile*, 1 |
|---|---|---|---|---|---|
| Riferimento | 46/50 (92 %), 55,4 s | **46/50 (92 %), 55,8 s** | 47/50 (94 %), 56,6 s | 46/50 (92 %), 55,4 s | **46/50 (92 %), 53,0 s** |
| Fermo in strada | 0/50 | 0/50 | 0/50 | 0/50 | — |
| Dritto alla porta | 0/50 | 0/50 | 0/50 | 0/50 | — |
| Sotto la torcia | 0/50 | 0/50 | 0/50 | 0/50 | — |

Cause di cattura del riferimento:
- *normale* 0: `LitTorsoFar` «to the crates» 1, `Recognised` «to the lock» 2, `Shape` «letting him pass the crates» 1;
- *principiante* 0: `LitTorsoFar` «to the crates» 1, `Recognised` «to the lock» 1, `Shape` «letting him pass» 1;
- *difficile* 0: `LitTorsoFar` «to the crates» 1, `Recognised` «to the lock» 1, `Shape` «letting him pass» 1, `Shape` «to the crates» 1;
- *difficile* 1: `Recognised` «to the lock» 1, `Shape` «letting him pass» 1, `Shape` «round the crates» 2.

Negligenti, ovunque 50/50 catturati: fermo `Shape`; dritto alla porta `LitTorsoFar` (a *principiante* `Recognised`); torcia `Recognised`.

**Indugio** (`playability_dawdling`, tempo medio con il ritardo compreso):

| Ritardo | Prima (passo 1) | *Normale*, 0 | Cause a *normale* | *Difficile*, 0 (nota) |
|---|---|---|---|---|
| 0 s | 46/50 (92 %) | 46/50 (92 %), 55,8 s | `LitTorsoFar` 1, `Recognised` 2, `Shape` 1 | 46/50 (92 %) |
| 90 s | 47/50 (94 %) | 48/50 (96 %), 138,7 s | `LitLimb` 1, `Shape` 1 | 45/50 (90 %) |
| 180 s | 45/50 (90 %) | 41/50 (82 %), 230,5 s | `Recognised` «to the lock» 7, `LitLimb` 1, `Shape` 1 | **0/50**: catturato (in maggioranza `Shape` «letting him pass the crates», 33) |
| 270 s | 46/50 (92 %) | 27/50 (54 %), 376,0 s | `Recognised` «to the lock» 12, `Shape` «round the crates» 7, `LitTorsoFar` 3, `Shape` 1 | **0/50**: tutti «tempo scaduto in waiting in the den» |

A *difficile* nel prologo il rischio previsto si è avverato: a 270 s la guardia è già in caccia (240 s) e non torna mai in `Patrol` diretta a est, quindi il percorso aspetta in `Den` fino al limite (50/50 «tempo scaduto»). Anche a 180 s: il percorso parte, ma la caccia arriva a 240 s mentre il giocatore è alle casse e lo trova (0/50). È solo una nota (ordine §4.6.4).

**Determinismo.** Le partite a normale/0 sono identiche seme per seme in tre sessioni separate (misura, registrazione delle partite Windows, `playability_by_difficulty --runs=50`): 50/50. Il `verify` confronta i primi 10 con le partite Windows: «10 games identical» per i quattro percorsi, in tutti e tre i giri. Il ritardo 0 di `playability_dawdling` riproduce il riferimento (46/50, 55,8 s).

## Esito dei controlli §4.6.3–4

| Controllo | A 50 semi | Nel `verify` (10 semi) |
|---|---|---|
| D-09 a normale/0: riferimento ≥ 80 % | **verde** 92 % | verde 10/10 |
| D-09 a normale/0: negligenti ≤ 10 % | **verde** 0 %, 0 %, 0 % | verde |
| Negligenti ≤ 10 % a principiante/0 | **verde** 0 %, 0 %, 0 % | verde |
| Gradualità nel prologo: principiante ≥ normale ≥ difficile (± 5) | **verde** 94 ≥ 92 ≥ 92 | verde 100, 100, 90 |
| Gradualità nel gioco: difficile/1 ≤ normale/0 − 20 | **ROSSO**: 92 % contro 92 % (servirebbe ≤ 72 %) | **verde per caso**: 80 % contro 100 % |
| Indugio: 0 s ≥ 80 % | **verde** 92 % | verde 100 % |
| Indugio: 270 s ≤ 0 s − 20 | **verde** 54 % contro 92 % (−38) | verde 50 % contro 100 % |
| Indugio: nessun ritardo > precedente + 10 | **verde** 92 → 96 → 82 → 54 (+4 al massimo) | verde 100, 100, 60, 50 |

**Il controllo di gradualità nel gioco fallisce a 50 semi** (`playability_by_difficulty --runs=50`: «hard, 1: 92%; normal, 0: 92%»). Con i 10 semi del `verify` passa, per caso del campione (8/10 a *difficile* 1): il `verify` verde **non** dimostra A4. A *difficile* a fine gioco il percorso di riferimento riesce come a *normale* nel prologo; il tempo medio cala (53,0 s contro 55,8 s), le cause si spostano verso «round the crates», ma il numero di catture non cambia. Non è una gradualità invertita (nessun grado è più facile del precedente oltre la tolleranza), è una gradualità **assente** tra le configurazioni del prologo e la fine del gioco per questo percorso: il giocatore automatico conosce sempre lo stato della guardia e aspetta i momenti sicuri, quindi preavvisi più corti e sospetto più rapido incidono poco. Secondo l'ordine §8 tocca al Team Leader decidere sul passo 7; i margini del §4.7 per *difficile* (`ReactionTimeScaleEnd` 0,7–0,9, `SuspicionGainScaleEnd` 1,0–1,25) partono da valori già vicini (0,8 e 1,15) e il mio parere è che difficilmente bastino a togliere 20 punti: va misurato.

## Avviso Jolt

`WARNING: Jolt Physics job system exceeded the maximum number of jobs. This should not happen. Please report this. Waiting for jobs to become available...` (`jolt_job_system.cpp:123`). Nessun altro processo Godot attivo prima di ogni sessione (controllato). Comparse in questo passo:

| Sessione | Durata | Avviso | Scenario in corso |
|---|---|---|---|
| `verify` sulla punta del passo 5 (prima del mio lavoro) | 197 s | 1 | `playability_dawdling` |
| `verify` finale, giro 1 | 378 s | 0 | — |
| `verify` finale, giro 2 | 368 s | 0 | — |
| `verify` finale, giro 3 | 374 s | **1** → VERIFY RED | `alert_rises_with_time` |
| `hunting_guard_walks_alley_to_the_end --negative` (sessione corta, ~1 min) | — | 1 | quello |
| 50 semi `playability_dawdling --difficulty=hard` | 1064 s | 1 | quello |
| Altre 10 sessioni a 50 semi, 2 di registrazione, 1 da 50 semi del confronto, una ventina di sessioni brevi di scenari | — | 0 | — |

Frequenza nel `verify`: **2 su 4** (1 su 3 su questa punta). Compare anche in sessioni corte, quindi non è solo un effetto delle sessioni lunghe; non è legato a uno scenario preciso. Gli esiti del gioco non cambiano (le partite restano identiche seme per seme). Non l'ho filtrato e `verify.ps1` è invariato: finché c'è, il `verify` è verde o rosso a caso. Decisione del committente o del PM.

## Revisione del passo 5 (punto di controllo finale)

- `git diff --stat origin/sub/m1.6/gameplay-ia-4...origin/sub/m1.6/gameplay-ia-5`: 16 file, tutti nel perimetro del §5 (`shared/rules/ReconRules.cs`, `shared/actors/…`, archetipi, `tests/`, Guida, Architettura, briefing).
- Nessun numero nuovo nel C#: `ExtraStopRadius` 6,0 e `HidingGlanceShare` 0,5 nei `.tres`; 0,8 m (`HidingPlaceReach`) c'era già in `SearchState`; i soli letterali nuovi sono gli estremi dei `Check` (0,5–30 m, 0–1) e l'arrotondamento `+ 0,5`.
- Nessuna allocazione per passo: candidati, buffer della caccia e array al `Setup`/costruttore. Nessun `_PhysicsProcess` nei componenti. Nessuna casualità nuova (la quota cambia solo la soglia di un'estrazione esistente). Ordine di `Brain.Tick` invariato (`FollowLevel` dentro `Idle`).
- Comportamento verificato dagli scenari: caccia al primo passo, ciclo con il fondo del vicolo, tappe e raggio per grado, nessun ingresso nel vicolo da calmo. `far_glimpse_lengthens_the_round` (sentinella) resta verde.
- **Difetti di documentazione** (fuori dal mio perimetro, non corretti):
  1. Guida §22.6, voce FIX-013: dice ancora «`RetargetDistance` = 0 … Una soglia di 0,5 m … si valuta in M1.6». Dal passo 2 vale 0,5 (`watchman.tres`).
  2. Guida §22.1, tabella dello sguardo: «Preavviso 0,6 s» è il valore base; nel prologo a *normale* è 0,78 s (§22.4 e §22.8 lo dicono).
  3. Guida §27.2 (pannello F3): non descrive ancora allerta sopra la guardia, angolo della difficoltà, F4/F5, colore della caccia (il Team Leader mi ha autorizzato solo §29.2–§29.4). Testo proposto: «Sopra ogni guardia livello d'allerta e inquietudine; nella riga della guardia tempo + eventi, livello forzato, cono e preavviso effettivi; colore viola in caccia. In alto a destra difficoltà e avanzamento: a pannello acceso F4 cicla la difficoltà (*principiante*, *normale*, *difficile*) e F5 l'avanzamento (0, 0,5, 1), dal tentativo successivo.»
  4. Guida §29, tabella dei passi: «circa 40 casi» di test unitari (sono 291); fuori dalle sezioni autorizzate.

## Criteri di accettazione (§6)

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, nessun `ERROR`/`WARNING` | **Non verificato** | 162/162 controlli e 291 test verdi in 3 giri su 3, ma 1 giro su 3 rosso per l'avviso Jolt; inoltre il `verify` verde non dimostra A4 (sopra) |
| A2 | Partite Windows rigenerate; Linux ±5 al merge | **Verificato** per Windows (50 semi, normale/0, identiche in tre sessioni); Linux: del PM al merge | `5c0c6d6`; il confronto statistico con Linux al passo di misura: 92 % contro 90 % |
| A3 | D-09 a normale/0; negligenti ≤ 10 % anche a principiante | **Verificato** | 46/50; 0/50 × 3 a normale e a principiante |
| A4 | Gradualità nel prologo; difficile a fine gioco −20 punti | **Non verificato**: prologo sì (94 ≥ 92 ≥ 92), fine gioco **no** (92 contro 92) | `playability_by_difficulty --runs=50` e sessioni separate |
| A5 | Il preavviso segue difficoltà e avanzamento | **Verificato** | `reaction_time_follows_difficulty`, 6 configurazioni entro un passo; `DifficultyRulesTests` |
| A6 | Scoperti con più probabilità al crescere del ritardo | **Verificato** a normale/0 | 92 → 96 → 82 → 54 % |
| A7 | Gradini con tempo ed eventi, tetto del tempo, discesa lenta | **Verificato** | `alert_rises_with_time` (5 configurazioni), `alert_fades_after_a_scare` (2), `AwarenessRulesTests` |
| A8 | Caccia fino in fondo al vicolo a ogni grado; mai da calma; tappe per grado | **Verificato** (margine 0,018 m sulla distanza) | `hunting_guard_walks_alley_to_the_end` (3 gradi), `calm_guard_never_enters_alley`, `suspicious_round_has_extra_stops` |
| A9 | Sguardi dimezzati per livello, invariati da calmo | **Verificato** (test unitari) | `PerceptionRulesTests` verdi |
| A10 | L'HUD non mostra né ascolta allerta, difficoltà, avanzamento | **Verificato** (regola d'architettura) | `ArchitectureTests` verde; il pannello F3 sta in `dev/`, non nell'HUD |
| A11 | `Core` non dipende da `Actors`; numeri nei `.tres`, validati | **Verificato** | `ArchitectureTests`, `ArchetypeTests`, `DifficultyTests`, `archetypes_are_valid` (ora con i tre profili) |
| A12 | FIX-013 a 0,5, effetto isolato misurato | **Verificato** (briefing del passo 2) | Guida §22.6 non aggiornata (difetto 1) |
| A13 | Guida e Architettura aggiornate | **Non verificato**: §29 aggiornata; restano i difetti 1–4 | Revisione del PM |

**Non verificabile automaticamente (checklist di playtest):** quanto si *sente* la gradualità (F4/F5 a *principiante*, *difficile* e avanzamento 1); il pannello F3 a schermo (leggibilità delle etichette sopra la guardia, angolo in alto a destra, cono che si allarga con il livello); la guardia visibilmente più nervosa dopo 4–5 minuti a *normale*; dopo un'indagine seria, la lanterna che arriva in fondo al vicolo.

## Righe proposte per il Changelog

### Aggiunto
- Pannello F3 (solo build di debug): livello d'allerta e inquietudine sopra ogni guardia, cono del livello, difficoltà e avanzamento in un angolo; F4 cicla la difficoltà e F5 l'avanzamento (0, 0,5, 1), dal tentativo successivo (CR-025, D-22).
- Scenari `alert_rises_with_time`, `alert_fades_after_a_scare`, `reaction_time_follows_difficulty`, `calm_guard_never_enters_alley`, `hunting_guard_walks_alley_to_the_end`, `suspicious_round_has_extra_stops` (CR-025, CR-026, D-22), con una prova negativa (`--negative`) che dimostra che possono fallire.
- Banco di giocabilità per difficoltà: `--difficulty` e `--progression`, scenario `playability_by_difficulty` con i controlli di gradualità; controlli dell'indugio in `playability_dawdling` (CR-025, D-09, D-22).
- Partite di riferimento Windows (`dev/golden/windows/`, normale nel prologo, 50 semi) (D-21).

### Modificato
- `archetypes_are_valid` valida anche i tre profili di difficoltà (A11); gli scenari sul preavviso usano il preavviso effettivo.

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **A4 rosso a 50 semi, verde nel `verify` a 10.** Il controllo resta come l'ordine lo chiede; la decisione sul passo 7 è del Team Leader. Se il PM vuole che il `verify` lo dimostri davvero, servirebbe un campione più grande in quel solo scenario (decisione sua: allunga il `verify` di circa 4 minuti a 50 semi).
2. **Avviso Jolt**: 1 `verify` su 3 rosso senza difetti del gioco. Va deciso se e come trattarlo (non l'ho filtrato).
3. **`playability_by_difficulty` nel `verify`**: gira le quattro configurazioni del riferimento e i tre negligenti a principiante (70 tentativi a 10 semi). Il `verify` passa da circa 200 s a circa 375 s. Ho scelto uno scenario dedicato perché i controlli comparativi hanno bisogno dei numeri di più configurazioni nella stessa sessione; le misure a 50 semi le ho fatte comunque per sessioni separate, e coincidono seme per seme con quelle dello scenario dedicato.
4. **Partite Windows a 50 semi** invece di 10 (le Linux sono a 10): il `verify` confronta i primi 10, una misura a 50 li confronta tutti. `GoldenRuns` le scrive con fine riga CRLF su Windows; git le normalizza a LF (avviso innocuo al primo `git add`).
5. **F4/F5 sono tasti fisici letti dal pannello**, non azioni di `project.godot` (non posso toccarlo) e attivi solo a pannello acceso.
6. **Giocatore fuori gioco negli scenari dell'allerta**: portato dietro la casa del mercante e fermato (`ProcessMode.Disabled`); le guardie lo hanno comunque come bersaglio ma non lo percepiscono mai (parte degli eventi sempre 0, controllato).
7. `debug_overlay_toggles` ora ricarica il prologo una volta (per provare «dal tentativo successivo») e riporta sempre a normale/0.
