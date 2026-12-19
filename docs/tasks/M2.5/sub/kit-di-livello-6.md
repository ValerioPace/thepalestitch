# Briefing M2.5 · passo 6 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-6` · ultimo commit: vedi il branch |
| Base | `sub/m2.5/qualita-5` a `588a926` (passo 5: `interior_reference` finisce alla fine di E, così l'imposta non tocca le partite della casa) |
| Passo dell'ordine | Revisione 2, passo 6 · Imposta da forzare |
| Build e test | 0 avvisi · 608 test verdi |
| Verifica | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-kit-di-livello-6`.

## Che cosa ho fatto

Dopo il momento E l'abbaino è chiuso dall'imposta: si forza tenendo premuto l'interazione, con un rumore `Tool` ogni secondo, per 5 s a *normale* (6 a *principiante*, 4 a *difficile*). Lasciando, il lavoro resta. Quando cede, l'imposta si apre e l'abbaino diventa l'uscita.

**Riuso, non duplicazione (scelta dichiarata, punto 1 della revisione):** l'imposta è un `LockInteraction`, lo stesso componente della serratura. Ha un `[Export] WorkSeconds` facoltativo e un `WorkScale` impostato dal livello; con `WorkSeconds` 0, cioè la serratura della strada, il conto è quello di prima bit per bit (`LockRules.WorkSeconds` restituisce `LockpickSeconds`; test `A_lock_without_fixed_seconds_advances_exactly_as_before`). Il componente tiene già tutto il lavoro fatto quando si lascia: soddisfa «non azzera oltre il 50 %».

| File | Modifica |
|---|---|
| `shared/level_kit/rules/LockRules.cs` | `WorkSeconds(work, scale, lockpick)` |
| `shared/level_kit/LockInteraction.cs` | `[Export] WorkSeconds`, `WorkScale`; `Advance` con `LockRules.WorkSeconds` |
| `shared/rules/DifficultyRules.cs`, `shared/core/difficulty/DifficultyDef.cs`, tre `.tres` | fattore `HeldWorkScale` (1,2 · 1,0 · 0,8) |
| `levels/prologue/PrologueLevel.cs` | `ShutterForcePath`, `ShutterPath`; `ArmTheShutter()` alla fine di E e alla ripartenza da `trap` (al posto di `_dormer.Enabled = true`); giocatore fermo durante la forzatura, barra e suggerimento nell'HUD; all'apertura imposta aperta e abbaino attivo; `EndMatch` la ferma |
| `levels/prologue/thepalestitch_prologue.tscn` | nodo `House/DormerForce` (`LockInteraction`, priorità −1, `WorkSeconds` 5, `NoiseEvery` 1, `NoiseRadius` 20) e i due percorsi sul nodo radice |
| `localization/strings.csv` e `.translation` | `PROMPT_FORCE_SHUTTER`, `HINT_FORCE_SHUTTER` nel blocco di M2.5 |
| `dev/TrapScenarios.cs`, `dev/HouseScenarios.cs`, `dev/Scenarios.cs` | scenario nuovo `trap_shutter_is_forced`; `merchant_turns_his_head`, `dormer_ends_the_prologue` e `trap_section_start_is_complete` adeguati all'imposta |
| test | `LevelKitLockTests` (2), `DifficultyTests`, `DifficultyRulesTests` |
| Guida §23 | l'imposta |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `House/DormerForce` | `WorkSeconds` | 5 s | revisione 2 |
| `difficulty_*.tres` | `HeldWorkScale` | 1,2 · 1,0 · 0,8 (6 · 5 · 4 s) | revisione 2 |
| `House/DormerForce` | `NoiseEvery` | 1 s | revisione 2 |
| `House/DormerForce` | `NoiseRadius` | **20 m** | mio (vedi sotto) |

**Il raggio.** La revisione propone un raggio «che arriva alla scala dal piano terra». Ho misurato lo smorzamento dal punto dell'abbaino con `NoiseBus.AudibleRadius` (tre muri: × 0,091): per farsi sentire al piede della scala (25,5; 0; −10) con la campana a martello servono **circa 251 m**, 101 m senza campana; per la porta in strada 268 m. Un raggio così si sentirebbe in tutta la casa e in strada. Ho scelto 20 m: con la campana il rumore arriva alla cima della scala (serve 18,9 m), al corridoio (12,1 m) e alla cucina (39,6 m: no). Il numero è da confermare dal PM.

## Test e scenari

- `trap_shutter_is_forced`: chiuso all'inizio di `trap`; lasciato al 60 % resta al 60 %; cede a 5,03 s a *normale* e a 6,03 s a *principiante*; 5 e 7 rumori `Tool`; poi imposta aperta e abbaino attivo. Con `--negative` (*principiante* giudicato a *normale*) rosso.
- `dormer_ends_the_prologue`: da `trap` l'abbaino chiuso non fa nulla; si forza l'imposta, poi l'abbaino chiude il prologo.
- `merchant_turns_his_head`: dopo E l'imposta si può forzare e l'abbaino è chiuso.

## Righe proposte per il Changelog

### Aggiunto
- L'imposta dell'abbaino va forzata: un'azione tenuta e rumorosa (5 s a *normale*, 6 a *principiante*, 4 a *difficile*) che le guardie in casa possono sentire (M2.5, revisione 2).

## Dubbi, scelte lasciate aperte, rischi

1. Il raggio di 20 m (sopra): il criterio della revisione non è raggiungibile con un raggio ragionevole.
2. Con l'imposta l'uscita dura almeno 5 s in più: il banco di F (passo 7) dirà se basta per D-09. Stima dai tempi del passo 5: le guardie impiegano circa 18 s dall'ingresso per arrivare al primo piano. Il negligente che forza all'ingresso finirebbe in circa 7 s, e le guardie lo sentirebbero solo arrivate in cima alla scala.
3. Il suono della forzatura (M2.10) non è cablato: `SoundBoard` ascolta la sola serratura della strada.
