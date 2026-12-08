# Briefing M1.6 · passo 3 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.6/gameplay-ia-3` · ultimo commit di codice `62c01f1` |
| Base | `a3a4550` (punta di `sub/m1.6/gameplay-ia-2`) |
| Passo dell'ordine | 3 · Profilo di difficoltà e avanzamento; tempi di reazione (§4.3, §4.3.1) |
| Build e test | 0 avvisi · 192 test verdi (nel worktree) |
| Verifica di `qualita` | da fare |

## Che cosa ho fatto

Nasce il profilo di difficoltà (D-22): `DifficultyDef` in `Core` con i 14 fattori d'inizio e di fine, tre profili `.tres`, `DifficultyRules` puro che interpola per avanzamento, `GameState.Difficulty`/`Progression`. L'attore risolve i fattori una volta per tentativo in `Actor.Pace`. Si applica subito solo il gruppo *Reazione*: a *normale* nel prologo il preavviso è 0,78 s, il sospetto cresce a ×0,85, l'oblio è ×1,25.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/rules/DifficultyRules.cs` (+ `.uid`) | Nuovo. `DifficultyFactors` (record struct immutabile, 14 campi) e `DifficultyRules`: `Progression` (clamp), `Lerp`, `LerpInt` (`floor(lerp + 0,5)`), `Resolve` |
| `thepalestitch_project/shared/core/difficulty/DifficultyDef.cs` (+ `.uid`) | Nuovo. `[GlobalClass] Resource`, `…Start`/`…End` per i 14 fattori in tre gruppi, nessun default; `Start`, `End`, `Resolve(float)`, `Check(List<string>)`, `Validate()`; costante `NormalPath` |
| `thepalestitch_project/shared/core/difficulty/difficulty_{novice,normal,hard}.tres` | Nuovi, con i valori esatti del §4.3.1 |
| `thepalestitch_project/shared/core/GameState.cs` | Solo `Difficulty`, `Progression`, `SetDifficulty(DifficultyDef)`, `SetProgression(float)`; in `_EnterTree` carica `difficulty_normal.tres` e mette l'avanzamento a 0 |
| `thepalestitch_project/shared/actors/Actor.cs` | `Pace` (`DifficultyFactors`, sola lettura) e `ResolvePace()` interno |
| `thepalestitch_project/shared/actors/brain/Brain.cs` | `Attach` chiama `actor.ResolvePace()` subito prima di `Setup()` |
| `thepalestitch_project/shared/actors/components/GazeComponent.cs` | `ReactionTime` effettivo (base × `ReactionTimeScale`), usato dal preavviso |
| `thepalestitch_project/shared/actors/components/AwarenessComponent.cs` | `VisionGain`, `PresenceGain` (× `SuspicionGainScale`) e `Forget` (× `ForgetScale`) effettivi, usati da `See`, `FeelPresence`, `Bump`, `Fade` |
| `tests/ThePaleStitch.Tests/Tests/DifficultyRulesTests.cs` | Nuovo |
| `tests/ThePaleStitch.Tests/Tests/DifficultyTests.cs` | Nuovo |
| `tests/ThePaleStitch.Tests/Tests/ArchitectureTests.cs` | Regola nuova: `shared/core/` non usa `ThePaleStitch.Actors` |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.8 nuova «Difficoltà e avanzamento»; una frase in §22.0 e in §22.4 (preavviso base e del prologo) |
| `docs/tech/ARCHITECTURE.md` | §13.5: archetipi più profilo di difficoltà, risoluzione per tentativo |

## Numeri introdotti o cambiati

Tutti dall'ordine M1.6 §4.3.1, approvato il 5 dicembre 2026; nessuna base degli archetipi cambiata.

| Risorsa | Campo (Start → End) | *Principiante* | *Normale* | *Difficile* | Origine |
|---|---|---|---|---|---|
| `difficulty_*.tres` | `ReactionTimeScale` | 1,6 → 1,2 | 1,3 → 1,0 | 1,0 → 0,8 | §4.3.1, D-22 (applicato) |
| `difficulty_*.tres` | `SuspicionGainScale` | 0,7 → 0,9 | 0,85 → 1,0 | 1,0 → 1,15 | §4.3.1, D-22 (applicato) |
| `difficulty_*.tres` | `ForgetScale` | 1,5 → 1,15 | 1,25 → 1,0 | 1,0 → 0,85 | §4.3.1, D-22 (applicato) |
| `difficulty_*.tres` | `AlertGraceScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `AlertTimeRateScale` | 0,5 → 0,8 | 0,67 → 1,0 | 1,0 → 1,33 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `EventUnrestScale` | 0,6 → 0,85 | 0,8 → 1,0 | 1,0 → 1,2 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `EventFadeScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `TimeUnrestCap` | 1,0 → 2,0 | 2,0 → 3,0 | 3,0 → 3,0 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `LevelEffectScale` | 0,4 → 0,8 | 0,6 → 1,0 | 1,0 → 1,2 | §4.3.1 (passo 4) |
| `difficulty_*.tres` | `ExtraStopsPerPoint` | 0 → 1 | 1 → 1 | 1 → 2 | §4.3.1 (passo 5) |
| `difficulty_*.tres` | `ExtraStopRadiusScale` | 0,75 → 1,0 | 1,0 → 1,0 | 1,0 → 1,5 | §4.3.1 (passo 5) |
| `difficulty_*.tres` | `SearchPointsScale` | 0,67 → 1,0 | 1,0 → 1,33 | 1,33 → 1,67 | §4.3.1 (passo 5) |
| `difficulty_*.tres` | `HidingGlanceScale` | 0,6 → 0,9 | 0,8 → 1,0 | 1,0 → 1,4 | §4.3.1 (passo 5) |
| `difficulty_*.tres` | `SweepScale` | 0,8 → 1,0 | 0,9 → 1,0 | 1,0 → 1,25 | §4.3.1 (passo 5) |

Intervalli del `Check` (§4.3): fattori > 0; `TimeUnrestCap` in [0, 3]; `ExtraStopsPerPoint` intero ≥ 0.

Valori effettivi nel prologo a *normale*: preavviso 0,6 × 1,3 = **0,78 s**; `VisionGain` 1,6 × 0,85 = 1,36/s; `PresenceGain` 0,8 × 0,85 = 0,68/s; `Forget` 0,22 × 1,25 = 0,275/s.

## Test e scenari

- `DifficultyRulesTests` (nuovo, 17 casi): serie esatta agli estremi 0 e 1 (uguaglianza della struttura intera), metà = media di ognuno dei 14 campi, preavviso 0,78 s a *normale* nel prologo, arrotondamento degli interi (`ExtraStopsPerPoint` di *difficile*: 1 a 0 e 0,24, 2 da 0,5), `LerpInt` = `floor(lerp + 0,5)` anche in discesa, clamp dell'avanzamento (< 0, > 1, NaN).
- `DifficultyTests` (nuovo, A11): tabella ufficiale dei tre profili (42 casi, Start e End), la fine di *normale* vale 1 per i fattori che moltiplicano una base, `DifficultyDef` ha esattamente `Start`/`End` per i 14 fattori, ogni profilo scrive tutti i campi (un intero a 0 può mancare: l'editor lo toglie salvando), nessun default nel C#, `GameState` parte da `difficulty_normal.tres`.
- `ArchitectureTests`: `shared/core/` non usa `ThePaleStitch.Actors`.
- `ArchetypeTests` invariato: nessuna base cambiata.
- Controllo a mano (non è il `verify`): `glances_are_warned_and_seeded` misura ora «shortest 0,77 s» (0,78 s al passo fisico di 1/144), `lit_torso_in_cone_is_instant_alarm` resta allarme dopo 0,05 s (D-05 intatto), `lit_shoulder_is_strong_suspicion` verde.

Atteso: le partite di riferimento cambiano (cambio di gameplay voluto, si rigenerano al passo 6). `dev/golden/` non toccata.

## Righe proposte per il Changelog

### Aggiunto
- Profilo di difficoltà e avanzamento (D-22, NTH-003 per la sola parte dei dati): `DifficultyDef` in `shared/core/difficulty/` con i fattori d'inizio e di fine gioco, i profili *principiante*, *normale* e *difficile*, `DifficultyRules` (interpolazione lineare per avanzamento) e `GameState.Difficulty`/`Progression`. Il gioco gira a *normale* con avanzamento 0 finché non c'è il menu.
- `Actor.Pace`: i fattori effettivi, risolti una volta per tentativo; un cambio di difficoltà o avanzamento vale dal tentativo successivo.

### Modificato
- I tempi di reazione della guardia seguono la difficoltà (D-22): a *normale* nel prologo il preavviso passa da 0,6 a 0,78 s, il sospetto da vista e presenza cresce a ×0,85, l'oblio è ×1,25. L'allarme istantaneo del busto in luce (D-05) non cambia.

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

1. **Contatto (`Bump`).** Usa da sempre `VisionGain`; ho applicato il valore effettivo anche lì (lettura letterale di «`VisionGain` × `SuspicionGainScale`»). A *normale* nel prologo il contatto porta all'allarme in circa 0,74 s invece di 0,63. Se il PM vuole il contatto escluso dalla taratura, basta far tornare `Bump` a `Profile.VisionGain`.
2. **Clamp dell'avanzamento**, introdotto (l'ordine lo lascia facoltativo): `DifficultyRules.Progression` riporta in [0, 1] e trasforma NaN in 0; lo usano `Resolve` e `GameState.SetProgression`.
3. **Fallback assente.** Se `GameState.Instance` o `Difficulty` mancano, `Actor.ResolvePace` lancia un'eccezione, come per l'archetipo mancante: un default «tutti i fattori a 1» sarebbe un numero nel C#. Tutte le scene girano con l'autoload, quindi non dovrebbe accadere.
4. **`SetDifficulty(null)`** scrive un errore e lascia il profilo attivo; un profilo non valido viene accettato ma ogni errore va nel pannello Output (come per gli archetipi).
5. Gli scenari in `dev/PerceptionScenarios.cs` confrontano il preavviso con `Gaze.Profile.ReactionTime` (base) con `≥`: restano veri; al passo 6 `qualita` potrà usare `Gaze.ReactionTime` (effettivo).
6. Lo scenario `archetypes_are_valid` cerca solo in `shared/actors/archetypes/`: i profili di difficoltà sono validati all'avvio da `GameState` e dai test unitari, non da quello scenario (è in `dev/`, fuori dal mio perimetro).
7. Ordine di `Brain.Tick` invariato; nessuna casualità nuova; nessuna allocazione per passo (`Pace` è una struttura letta per valore).
