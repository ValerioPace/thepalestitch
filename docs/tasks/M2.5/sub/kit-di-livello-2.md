# Briefing M2.5 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-2` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `35d76f6` (passo 0 unito; gruppo A, in parallelo con il passo 1) |
| Passo dell'ordine | 2 · Campana a martello; arrivo a tempo |
| Build e test | 0 avvisi · 521 test verdi (nel worktree) |
| Verifica di `qualita` | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-kit-di-livello-2`.

## Che cosa ho fatto

La campana ha un modo a martello (`Hammer`/`StopHammer`): sale come un rintocco e resta a copertura piena. Il kit ha un componente nuovo, `TimedArrival`, che dopo un tempo scritto × un fattore istanzia una scena di attori come proprio figlio, con un avviso prima. Nessuno dei due è usato nella scena in questo passo: il gioco non cambia.

| File | Modifica |
|---|---|
| `shared/level_kit/rules/BellRules.cs` | `HammerEnvelope(from, elapsed, seconds, rise)` |
| `shared/level_kit/AmbientNoiseSource.cs` | `Hammer()`, `StopHammer()`, `Hammering`; `Ringing` e `SecondsToNext` tengono conto del martello; `RingingChanged` invariato nel contratto |
| `shared/level_kit/rules/ArrivalRules.cs` (nuovo) | `ArriveAt`, `WarnAt`, `Due` |
| `shared/level_kit/TimedArrival.cs` (nuovo) | `[GlobalClass] Node3D`: `Arrivals`, `Seconds`, `WarnBefore`; `Arrive(scale)`; eventi `Warned`, `Arrived(Node)`; stato leggibile per gli scenari (`Called`, `HasWarned`, `HasArrived`, `Elapsed`, `WarnAt`, `ArriveAt`, `Instance`). Nessun numero di default |
| `LevelKitBellTests` (3 nuovi), `LevelKitArrivalTests` (nuovo, 9 casi) | |
| Guida §21.4, §26.16 (nuova ricetta; §26.15 è di M2.10), Architettura §13.8 | |

## Numeri introdotti o cambiati

Nessuno nel C#: `Seconds` e `WarnBefore` si scrivono nella scena (passo 3). La copertura piena è 1 (S2), la stessa del culmine di un rintocco.

## Test e scenari

- `Hammer_swells_at_the_rate_of_a_toll_then_holds_full`: piena a 1,75 s con rintocco di 7 s e `Rise` 4, poi 1 anche dopo un'ora.
- `Hammer_starts_from_the_cover_of_a_toll_under_way_and_never_drops`: parte dal valore del rintocco in corso e non scende mai.
- `Hammer_full_cover_is_the_toll_peak`.
- `LevelKitArrivalTests`: 20 s × 1 = 20, × 1,5 = 30; avviso a 15 e 25 s; avviso mai prima della chiamata; l'arrivo cade nel primo passo fisico a 20 s o dopo.
- Il comportamento nella scena lo provano gli scenari del passo 4 (`trap_bell_hammers`, `trap_guards_arrive_on_time`).

## Righe proposte per il Changelog

### Aggiunto
- Campana a martello: dopo il momento E la campana dell'abbazia suona senza pause e copre i passi per tutto il tempo (M2.5, S2).
- Componente del kit `TimedArrival`: attori che arrivano dopo un tempo scritto, con un avviso prima; riusabile per rinforzi e allarmi (M2.5, S1).

## Dubbi, scelte lasciate aperte, rischi

1. `TimedArrival` aggiunge gli attori **dentro** il suo `_PhysicsProcess`: i loro `_Ready` girano subito, il primo passo fisico è quello dopo. Deterministico a parità di priorità dichiarata; da guardare nelle partite di F (passo 5).
2. M2.10 ascolta `RingingChanged`: con il martello l'evento arriva una volta (true) all'inizio, se la campana non suonava già; se `Hammer()` cade durante un rintocco, nessun nuovo `true` (sta già suonando) e nessun `false` alla fine del rintocco.
