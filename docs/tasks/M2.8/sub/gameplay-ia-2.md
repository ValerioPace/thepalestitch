# Briefing M2.8 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.8/gameplay-ia-2` |
| Base | `task/m2.8-la-serva` a `03f6fb1` |
| Passo dell'ordine | 2 · Regole e archetipo |
| Build e test | 0 avvisi · 854 test verdi (53 nuovi) |
| Controllo rapido | **QUICK GREEN**, 33 controlli, 1 min 54 s: strada, cortile, casa e riferimento della trappola identici |

## Che cosa ho fatto

Le regole del sonno, l'archetipo `sleeper.tres` e il fattore di difficoltà. Nel gioco non cambia ancora nulla: l'attore arriva al passo 3.

| File | Modifica |
|---|---|
| `shared/rules/SleepRules.cs` | Rumori per svegliarla, silenzio, preavviso, distanza dal corpo sdraiato, grido |
| `SleepProfile.cs`, `sleeper*.tres` | Profilo del sonno; sensi e sguardo suoi, non condivisi con la ronda |
| `ArchetypeDef.cs` | `Sleep` facoltativo: chi dorme non ha allerta, ronda, ricerca né lanterna, e la validazione non li chiede |
| `SenseProfile.cs`, `PerceptionComponent.cs` | `HearingScale`, × il raggio del rumore per quelle orecchie. Vale 1 per la ronda. Le regole del rumore non cambiano |
| `DifficultyRules`, `DifficultyDef`, tre profili | `SleeperExtraNoises` |

## Numeri introdotti

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `sleeper_senses.tres` | `HearingScale` | 1,2 | Ordine §2 |
| | gli altri | come `watch_senses` | PM, 27 dicembre |
| `watch_senses`, `sentry_senses` | `HearingScale` | 1,0 | nessun cambio |
| `sleeper_sleep.tres` | `NoisesToWake` · `SettleSeconds` · `SitUpSeconds` · `TouchRadius` · `EyesLying` | 2 · 20 s · 2 s · 0,8 m · 0,5 m | Ordine §2 e §3 |
| | `BodyLength` · `EyesSitting` · `EyesStanding` | 1,6 · 0,9 · 1,5 m | **Miei**, misure del corpo |
| | `ArriveWithin` | 1,2 m | Come la guardia quando indaga |
| `sleeper.tres` | `InvestigateSpeed` · `LookAroundTime` | 1,6 m/s · 4 s | Ordine §3 |
| | `StoreyTolerance` · `TurnSmoothing` · `RetargetDistance` | 1,5 · 6 · 0,5 | Come la ronda |
| `sleeper_gaze.tres` | tutti | come `watch_gaze` | Preavviso di 0,6 s, D-06 |
| `difficulty_*.tres` | `SleeperExtraNoises` | 1 a *principiante*, 0 altrove | Ordine §3 |

## Righe proposte per il Changelog

### Aggiunto
- Archetipo di chi dorme: `sleeper.tres` con il profilo del sonno, regole pure in `SleepRules`, un rumore in più a *principiante* (M2.8, CR-003)

## Dubbi

Nessuno.
