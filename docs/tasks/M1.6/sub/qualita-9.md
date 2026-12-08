# Briefing M1.6 · passo 9b · qualita

| | |
|---|---|
| Branch | `sub/m1.6/qualita-9` · commit `3a76433` (scenari e Guida), più questo briefing |
| Base | `204d091` (punta di `sub/m1.6/gameplay-ia-9`), worktree nuovo |
| Passo dell'ordine | 9b · A4 sull'indugio, soglia del vicolo, Guida §29 (Jolt), misura a 50 semi, partite Windows, verifica indipendente dei passi 6 e 9a (ORDINE §11) |
| Build e test | 0 avvisi · 292 test verdi |
| Verifica di `qualita` | 2 `verify` sulla punta `3a76433`: **GREEN** e **GREEN** — 292 test, 162 controlli, 0 falliti; avviso di Jolt tollerato 1 e 1 volte. A3 e A4 verificati a 50 semi |

## Che cosa ho fatto

A4 si controlla ora sull'indugio (revisione 3): `playability_dawdling`, a *normale* nel prologo, dopo i controlli del §4.6.4 gira il solo ritardo di 180 s a *principiante*, *difficile* e *difficile* a fine gioco e controlla la gradualità. Soglia del fondo del vicolo a 0,85 m. Guida §29 con l'eccezione di Jolt. Nessun file del gioco toccato.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/PlayabilityBench.cs` | `playability_dawdling`: tre controlli di A4 a 180 s (*principiante* ≥ *normale* ≥ *difficile* nel prologo, ± 5 punti; *difficile*, 1 almeno 20 punti sotto *normale*, 0), ciascuna configurazione dentro `At(…)`, che riporta sempre a *normale* e 0; nuovo `Dawdle(…)` (un ritardo a una configurazione, con le note). `playability_by_difficulty`: i tre controlli di gradualità sul percorso di riferimento diventano **una nota** (il criterio della revisione 2 è stato ritirato); restano i controlli dei negligenti a *principiante* |
| `thepalestitch_project/dev/AlertScenarios.cs` | `AlleyDeepReach` 0,8 → **0,85** (e i commenti) |
| `docs/tech/TECHNICAL_GUIDE.md` | §29: eccezione per l'avviso di Jolt (che cosa tollera, come si vede, perché, quando si toglie); §29.2 soglia di 0,85 m; §29.3 tabella dei controlli con A4 sull'indugio, perché non sul riferimento, `playability_dawdling` descritto per configurazione |

**`--difficulty` e `--progression` in `playability_dawdling`.** C'erano già dal passo 6 (`AskedConfig` e `At`, con il ritorno a *normale* e 0 in un `finally`): con una configurazione esplicita lo scenario gira i quattro ritardi lì e scrive solo note, come prima. Ho aggiunto i controlli comparativi, che hanno bisogno di più configurazioni nella stessa sessione: per questo stanno nella corsa senza parametri, che è quella del `verify` e della misura a 50 semi (una sola sessione basta per A4).

## Numeri introdotti o cambiati

Nessun numero di gioco. Soglie degli scenari, tutte dall'ordine: 180 s, 5 punti, 20 punti (§6, A4); 0,85 m (§11, punto 4).

## Misura a 50 semi (Windows, una sessione di Godot alla volta)

Prima = passo 6 (rapporto §4 e briefing di `qualita-6`, punta `9b3523a`). Dopo = questa punta (`3a76433`, che contiene il contatto del 9a).

| Misura | Prima (passo 6) | Dopo (9b) | Durata della sessione |
|---|---|---|---|
| Riferimento, *normale*, 0 | 46/50 (92 %), 55,8 s | **46/50 (92 %), 55,8 s** | 63 s |
| Fermo in strada · dritto alla porta · sotto la torcia, *normale*, 0 | 0 · 0 · 0 /50 | **0 · 0 · 0 /50** | 22 s |
| Stessi negligenti, *principiante*, 0 | 0 · 0 · 0 /50 | **0 · 0 · 0 /50** | 22 s |
| Indugio 0 / 90 / 180 / 270 s, *normale*, 0 | 92 / 96 / 82 / 54 % | **92 / 96 / 82 / 54 %** | 1685 s, con i tre sotto |
| Indugio 180 s, *principiante*, 0 | — | **49/50 (98 %)**, 229,0 s | |
| Indugio 180 s, *difficile*, 0 | 0/50 | **0/50** (tutti catturati) | |
| Indugio 180 s, *difficile*, 1 | — | **0/50** (tutti per tempo scaduto) | |

Tempi medi con il ritardo compreso. Cause di cattura:
- riferimento a *normale*: `LitTorsoFar` «to the crates» 1, `Recognised` «to the lock» 2, `Shape` «letting him pass the crates» 1 (come al passo 6);
- indugio a *normale*: 90 s `Shape` «round the crates» 2; 180 s `Recognised` «to the lock» 7, `LitLimb` 1, `Shape` 1; 270 s `Recognised` «to the lock» 12, `Shape` «round the crates» 7, `LitTorsoFar` 3, `Shape` «to the crates» 1;
- indugio 180 s a *principiante*: `Shape` «to the crates» 1;
- indugio 180 s a *difficile*, 0: `Shape` «letting him pass the crates» 33, `LitLimb` 5, `Shape` altrove 7, `Nothing` (sospetto pieno senza verdetto della vista, cioè presenza o contatto) 3, `LitTorsoFar` 1, `Recognised` 1;
- indugio 180 s a *difficile*, 1: **50 × tempo scaduto in «waiting in the den»**;
- negligenti: fermo `Shape`; dritto `LitTorsoFar` (a *principiante* `Recognised`); torcia `Recognised`, 50/50 ovunque.

**A3: verificato.** Riferimento 92 % ≥ 80 %; negligenti 0 % ≤ 10 % a *normale* e a *principiante*.

**A4: verificato, con una riserva da leggere.** A 180 s: *principiante* 98 % ≥ *normale* 82 % ≥ *difficile* 0 % (tolleranza 5 punti); *difficile* a fine gioco 0 %, cioè 82 punti sotto *normale* nel prologo (ne servono 20). I tre controlli sono verdi nella sessione a 50 semi. **Riserva:** a *difficile* con avanzamento 1 il percorso **stalla** (rapporto §7.3): la caccia comincia a 180,35 s (`alert_rises_with_time`), cioè subito dopo l'attesa, e il percorso aspetta in `Den` una ronda diretta a est che in caccia non arriva; tutti i 50 tentativi finiscono per tempo scaduto (limite 360 s), nessuno catturato. Il numero dice «il giocatore automatico non riesce», non «la guardia lo trova». A *difficile* nel prologo invece (caccia a 240 s) il percorso parte e viene catturato in 50 casi su 50. Non ho cambiato percorsi, semi né soglie.

**Determinismo e contatto del 9a.** Le partite a *normale* nel prologo sono identiche seme per seme a quelle Windows del passo 6: «50 games identical» per i quattro percorsi (sessioni `ref50` e `careless50`, prima della rigenerazione), e l'indugio dà esattamente gli stessi numeri del passo 6. Il contatto al guadagno base **non cambia nessuna partita** dei quattro percorsi: in nessun seme la guardia arriva al contatto prima di un altro verdetto.

## Partite di riferimento Windows

Rigenerate con `--update-golden --runs=50`, solo a *normale* nel prologo (`playability_reference`, poi `playability_careless`). I file scritti sono **identici** a quelli del passo 6, a parte il fine riga CRLF che `GoldenRuns` scrive su Windows e che git normalizza a LF: nessun seme cambiato, quindi nessun file da committare. `dev/golden/linux/` non toccata.

## Esito dei `verify` (sulla punta `3a76433`, nessun altro Godot attivo)

| Giro | Esito | Test | Controlli | Durata | Avviso di Jolt tollerato |
|---|---|---|---|---|---|
| 1 | **GREEN** | 292 passati, 0 falliti | 162 passati, 0 falliti | 483 s | 1 |
| 2 | **GREEN** | 292 passati, 0 falliti | 162 passati, 0 falliti | 481 s | 1 |

**Sovrapposizione.** Il secondo `verify` (15:21–15:29) si è sovrapposto al banco a 50 semi del Team Leader di M1.8 (`qualita-1`, avviato alle 15:18) sullo stesso PC: due Godot insieme, contro la regola delle sessioni in sequenza (`docs/tasks/PC.md`; l'alternanza non era ancora nota a questa sessione). Esito comunque verde, partite identiche, conteggio dell'eccezione di Jolt **1**, come nel primo giro (da solo). Il primo `verify` e tutte le misure a 50 semi sono stati fatti senza altri Godot attivi.

I controlli restano 162 come al passo 6: tolti i tre di gradualità sul riferimento, aggiunti i tre di A4 sull'indugio. Nel `verify` (10 semi) A4 vale: *principiante* 100 %, *normale* 60 %, *difficile* 0 %, *difficile*, 1 0 %; la nota del riferimento: 100 / 100 / 90 / 80 %. Il `verify` dura circa 110 s più del passo 6 (i tre ritardi di 180 s, 30 tentativi). Le partite di riferimento: «10 games identical» per i quattro percorsi.

## Revisione indipendente (passi 6 e 9a)

- `git diff --stat origin/task/m1.6-allerta-e-ronda-estesa...origin/sub/m1.6/gameplay-ia-9`: 5 file (`AwarenessComponent.cs`, `AwarenessRules.cs`, `AwarenessRulesTests.cs`, Guida, briefing), tutti nel perimetro del 9a.
- Contatto: `Bump` usa `Profile.VisionGain` (1,6, `watch_awareness.tres`) tramite la regola pura `AwarenessRules.BumpSuspicion`; nessun numero nuovo nel C# del gioco (1,6 compare solo nel test); nessun `_PhysicsProcess`, nessuna casualità, nessuna allocazione. Il contatto non prende più nemmeno il fattore del gradino (`SightGainFactor`), che vale per `FocalGain`, non per `Bump`: coerente con «guadagno base». La Guida §22.2 («sale di 1,6 al secondo qualunque sia la luce») e §22.8 sono coerenti.
- Il test `Bump_reaches_full_suspicion_at_the_base_gain` prova la regola, non il collegamento in `AwarenessComponent` (che è codice Godot): quello l'ho verificato leggendo il codice. Nessuno scenario misura il contatto ai tre gradi; le partite non lo esercitano (sopra).
- Le quattro correzioni della Guida (§22.1, §22.6, §27.2, §29) sono fatte e corrispondono al codice.
- Passo 6, rifatto in un worktree diverso: i sei scenari dell'allerta danno gli stessi numeri del briefing di `qualita-6` (fondo del vicolo 0,782 m a 73–75 s, luce 0,503–0,525; nel `verify`), il banco e l'indugio a *normale* coincidono seme per seme.

## Criteri di accettazione (§6)

| # | Esito | Prova |
|---|---|---|
| A1 | **Verificato** | Due `verify` GREEN (483 s e 481 s); 0 avvisi di build, 292 test, 162 controlli; l'unica riga tollerata è l'avviso esatto di Jolt, contata e stampata (1 e 1) |
| A2 | **Verificato** per Windows | Rigenerate a *normale*/0, 50 semi: identiche alle precedenti; Linux: confronto del PM al merge |
| A3 | **Verificato** | 46/50 (92 %); negligenti 0/50 × 3 a *normale* e a *principiante* |
| A4 | **Verificato**, con la riserva dello stallo a *difficile*, 1 | Indugio 180 s: 98 ≥ 82 ≥ 0 %; *difficile*, 1 0 % (≤ 62 %); 50 tentativi su 50 a *difficile*, 1 per tempo scaduto |
| A5 | **Verificato** | `reaction_time_follows_difficulty` verde nei due `verify`; `DifficultyRulesTests` |
| A6 | **Verificato** | Indugio a *normale*: 92 / 96 / 82 / 54 %, tre controlli verdi a 50 e a 10 semi |
| A7 | **Verificato** | `alert_rises_with_time`, `alert_fades_after_a_scare` verdi; `AwarenessRulesTests` |
| A8 | **Verificato** | `hunting_guard_walks_alley_to_the_end` ai tre gradi: 0,782 m < 0,85 (margine 0,068 m), luce fino a 0,525; `calm_guard_never_enters_alley`; `suspicious_round_has_extra_stops` |
| A9 | **Verificato** | `PerceptionRulesTests` (dimezzamento, identità bit per bit da calmo) |
| A10 | **Verificato** | `ArchitectureTests.The_hud_knows_no_alert_level_difficulty_or_progression` |
| A11 | **Verificato** | `ArchitectureTests`, `ArchetypeTests`, `DifficultyTests`, `archetypes_are_valid` verdi |
| A12 | **Verificato** | `RetargetDistance = 0.5` in `watchman.tres`; effetto isolato nel briefing del passo 2; Guida §22.6 ora corretta |
| A13 | **Verificato** per quanto vedo, da confermare dal PM | Le quattro imprecisioni del rapporto §8 corrette dal 9a; §29 aggiornata qui (Jolt, A4, 0,85 m). Architettura: nessuna modifica in questo passo, nessuna incoerenza trovata con il contatto |

**Non verificabile automaticamente (playtest):** come si sente la gradualità a F4/F5; il contatto «immediato» a *principiante* (0,63 s anziché 0,89 s).

## Righe proposte per il Changelog

### Aggiunto
- Controlli di gradualità sull'indugio in `playability_dawdling`: a 180 s *principiante* ≥ *normale* ≥ *difficile* nel prologo e *difficile* a fine gioco almeno 20 punti sotto *normale* (CR-025, D-22).
- Guida §29: l'eccezione del `verify` per l'avviso di Jolt (Godot #110724), che cosa tollera e quando si toglie.

### Modificato
- `playability_by_difficulty` misura il percorso di riferimento ai quattro gradi solo come nota: la gradualità si misura sull'indugio (D-22).
- `hunting_guard_walks_alley_to_the_end`: soglia del fondo del vicolo a 0,85 m (CR-026).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **Stallo a *difficile*, 1** (sopra): A4 passa, ma per tempo scaduto, non per cattura. Se il PM vuole che il controllo misuri la cattura, il percorso dell'indugio va adattato alla caccia (non l'ho fatto: percorsi invariati per ordine).
2. **Controlli di gradualità sul riferimento tolti** da `playability_by_difficulty` (ora nota): li ho tolti perché la revisione 3 ritira quel criterio e il controllo di fine gioco era rosso a 50 semi e verde a 10 per caso. Se il PM li vuole come prima, sono tre righe.
3. **`verify` più lungo** di circa 110 s (483 s contro 368–378 s del passo 6) per i tre ritardi di 180 s.
4. **A4 nel `verify` a 10 semi** è un controllo rapido: oggi i margini sono ampi (100 / 60 / 0 / 0 %), ma *principiante* ≥ *normale* resta comparativo e a 10 semi conta il caso. La prova è la misura a 50 semi.
5. **Partite Windows:** `--update-golden` le riscrive con CRLF; il contenuto è identico, quindi non c'è commit delle partite. Nessun altro file toccato fuori da quelli elencati; `project.godot` non modificato.
