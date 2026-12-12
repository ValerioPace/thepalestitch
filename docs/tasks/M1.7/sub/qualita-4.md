# Briefing M1.7 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m1.7/qualita-4` · fase A, salvataggio 1 e 2: vedi il commit in cima al branch |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `3a4b725` |
| Passo dell'ordine | 4 · Scenari del gruppo, banco del cortile, partite del cortile, F3 (ORDINE §4.4) |
| Build e test | 0 avvisi (`dotnet build -warnaserror`) · test unitari non rilanciati in fase A (nessun file di `tests/` toccato) |
| Verifica di `qualita` | fase A: solo i singoli scenari nuovi, in positivo e in negativo; `verify` e banchi in fase B |

## Che cosa ho fatto

Fase A, salvataggi 1 e 2: la sentinella del cortile usa `sentry.tres` e sette scenari del gruppo, ciascuno con la sua variante `--negative`. Banco del cortile e F3 seguono (salvataggio 3).

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/scenes/GroupYard.tscn` | L'istanza `Sentry` usa `sentry.tres` (nuova `ext_resource`, riga `Archetype`), tolta la riga `Sentry = true`: il flag torna falso |
| `thepalestitch_project/dev/GroupScenarios.cs` | `group_yard_loads` riconosce la sentinella da `KeepsPost` (prima dal flag); sette scenari nuovi e i loro aiuti (`QuietYard`, `Freeze`, `PlaceAt`) |
| `thepalestitch_project/dev/Scenarios.cs` | Sette righe nel blocco `// M1.7` |

## Numeri introdotti o cambiati

Nessun numero di gameplay. Soglie e tempi degli scenari, scelti larghi (non sono nell'ordine):

| Scenario | Costante | Valore | Perché |
|---|---|---|---|
| `shout_brings_the_ally` | arrivo al punto del grido | entro 2 m, in 20 s | misurato: 4,5 s (9 m a 2,4 m/s) |
| `shout_behind_walls_is_not_heard` | grido da 16 m (raggio 14); da 9 m dietro tre muri | 3 s di attesa; controllo senza muri | 14 × 0,45³ = 1,3 m |
| `ally_footsteps_are_ignored` | passi di raggio 8 m a 4 m dalla sentinella | 1 s di attesa | in aria libera si sentono |
| `seeing_ally_search_raises_alert` | compagno 7 m davanti alla sentinella | 6 s, poi altri 8 s | un gradino, una volta, a *irrequieto*; tetto: sentinella già *sospettosa* non sale |
| `sentry_holds_post_and_glances` | osservazione 40 s | ≥ 2 sguardi, ≤ 0,5 m dal posto | media 7 s: misurati 5 |
| `group_is_deterministic` | storia di 30 s, un campione ogni 0,5 s | identica | posizioni al centimetro, stati, livelli, contatori della rete |

## Test e scenari

Positivo / negativo (controlli passati su totale; nel negativo devono fallire quelli che verificano il comportamento):

| Scenario | Positivo | Negativo (variante) |
|---|---|---|
| `shout_brings_the_ally` | 8/8 | 1/7: il chiamante non va in caccia |
| `shout_behind_walls_is_not_heard` | 4/4 | 0/4: nessun muro, grido da 10 m |
| `ally_footsteps_are_ignored` | 2/2 | 1/2: il primo rumore viene dal giocatore |
| `seeing_ally_search_raises_alert` | 7/7 | 2/7: il compagno non indaga; sentinella solo *irrequieta* |
| `sentry_holds_post_and_glances` | 3/3 | 2/3: sentinella ferma (zero sguardi) |
| `sentry_is_data_only` | 9/9 | 3/9: si esamina una guardia di ronda |
| `group_is_deterministic` | 2/2 | 1/2: il secondo giro con un altro seme |
| `group_yard_loads` | 20/20 | (invariato) |

Nessuna riga `ERROR` o `WARNING` in nessuna esecuzione.

## Righe proposte per il Changelog

### Aggiunto
- Scenari del gruppo (CR-034, CR-036, CR-015): `shout_brings_the_ally`, `shout_behind_walls_is_not_heard`, `ally_footsteps_are_ignored`, `seeing_ally_search_raises_alert`, `sentry_holds_post_and_glances`, `sentry_is_data_only`, `group_is_deterministic`, ciascuno con la variante `--negative`.

### Modificato
- La sentinella del cortile di prova usa `sentry.tres` (solo dati) invece di `watchman.tres` con il flag `Sentry` (CR-036).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Nessuno finora (le sezioni del banco e di F3 si aggiungono al salvataggio 3).
