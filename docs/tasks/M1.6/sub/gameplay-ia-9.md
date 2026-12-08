# Briefing M1.6 · passo 9a · gameplay-ia

| | |
|---|---|
| Branch | `sub/m1.6/gameplay-ia-9` |
| Base | `origin/task/m1.6-allerta-e-ronda-estesa` (d03b140) |
| Passo dell'ordine | 9a · contatto al guadagno base e correzioni della Guida (ORDINE §11, decisione 3) |
| Build e test | 0 avvisi · 292 test verdi (nel worktree) |
| Verifica di `qualita` | da fare (passo 9b) |

## Che cosa ho fatto

`AwarenessComponent.Bump` usa ora il guadagno base `Profile.VisionGain` (1,6), senza `SuspicionGainScale`, tramite la nuova regola pura `AwarenessRules.BumpSuspicion`: urtare una guardia porta il sospetto a 1 in ~0,63 s a ogni difficoltà e avanzamento (prima 0,74 s a *normale* nel prologo). Quattro correzioni alla Guida.

| File | Modifica |
|---|---|
| `thepalestitch_project/shared/actors/components/AwarenessComponent.cs` | `Bump` al guadagno base; commento XML aggiornato |
| `thepalestitch_project/shared/rules/AwarenessRules.cs` | Nuova `BumpSuspicion(current, baseGain, dt)` |
| `tests/ThePaleStitch.Tests/Tests/AwarenessRulesTests.cs` | Test `Bump_reaches_full_suspicion_at_the_base_gain` |
| `docs/tech/TECHNICAL_GUIDE.md` | §22.6 `RetargetDistance` 0,5; §22.1 preavviso base/effettivo; §27.2 novità F3 (F4/F5); §29 292 casi; riga della tabella §22.8: il contatto non è più scalato |

## Numeri introdotti o cambiati

Nessuno nei `.tres`. Test unitari: 292 (`dotnet run --project tests/ThePaleStitch.Tests`, conta i casi delle `Theory`).

## Test e scenari

Il test simula il contatto a 60 Hz con guadagno 1,6: sospetto 1 entro 0,62–0,65 s; verifica anche la formula `min(1, s + g·dt)`. Nessuno scenario toccato.

## Righe proposte per il Changelog

### Modificato
- Il contatto con una guardia usa il guadagno base dell'archetipo, non scalato da difficoltà e avanzamento: resta immediato (~0,63 s) (CR-025, D-22).

## Dubbi, scelte lasciate aperte, rischi

- Le partite di riferimento (Linux e Windows) che contengono un urto possono cambiare: da rigenerare e confrontare al passo 9b (non rigenerate qui).
