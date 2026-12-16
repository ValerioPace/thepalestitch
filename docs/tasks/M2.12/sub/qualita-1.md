# Briefing M2.12 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m2.12/qualita-1` |
| Base | `origin/task/m2.12-salvataggio-su-disco` = `980170e` (milestone `e493bba` + registro dei turni) |
| Passo dell'ordine | 1 · Prova della postazione (PC-1, Windows, net10.0) |
| Build e test | 0 avvisi · 576 test verdi |
| Verifica di `qualita` | **VERIFY RED** sul completo: 497 controlli verdi, 1 rosso (`section_start_is_deterministic`); `-Quick` verde in tutte le varianti. Criterio A1: **non verificato** |

## Che cosa ho fatto

Nessun file del gioco modificato: solo i comandi di `verify.ps1` sulla punta del task, in un worktree nuovo (Godot ha reimportato il progetto). Il verify completo è rosso per un solo controllo, che è un difetto dello scenario con la lingua del PC, non del gioco. Come da ordine mi fermo senza correggere.

## Comandi

| # | Comando | Atteso | Ottenuto | Durata |
|---|---|---|---|---|
| 1 | `verify.ps1 -Quick` | 0 | 0 (576 test, 16 controlli di scenario) | 1 min 44 s |
| 2 | `-Quick -Scenarios scene_reload_survives_gc,group_yard_loads` | 0, i due scenari nel log | 0; elenco del passo 4 mostra i due nomi; 42 controlli | 1 min 40 s |
| 3 | `-Quick -Runs 30` | 0 | 0 (16 controlli) | 4 min 32 s |
| 4 | `-Scenarios a,b` senza `-Quick` | 2 subito | 2 («-Scenarios needs -Quick (the full verify runs every scenario)») | 0,2 s |
| 5 | `verify.ps1` completo | 0 | **1 (RED)**: 576 test verdi; 497 controlli verdi, 1 rosso | 12 min 40 s |

Nessuna riga `ERROR`/`WARNING` nei log del motore nel completo (build 0 errori; ricerca su `scenarios.log`); le parole «warning» che compaiono sono nomi di controlli di gioco, non avvisi del motore.

## Banco a 30 semi (comando 3, Windows, difficoltà predefinita dello scenario)

| Percorso | Esito | Limite |
|---|---|---|
| playability_reference | 29/30 (96,7 %) | ≥ 80 % |
| careless_standing | 0/30 | ≤ 10 % |
| careless_walking | 0/30 | ≤ 10 % |
| careless_torch | 0/30 | ≤ 10 % |
| group reference (cortile) | 29/30 (96,7 %) | ≥ 80 % |
| group careless_gate / crossing | 0/30 e 0/30 | ≤ 10 % |

Partite identiche seme per seme a `dev/golden/windows/` in tutti i percorsi (30 partite per il vicolo, 10 per il cortile). Il report non riporta il grado di difficoltà; i percorsi usano quello predefinito del banco (non lo ho cambiato).

## Il controllo rosso

`section_start_is_deterministic` (`dev/CheckpointScenarios.cs`, riga 214, introdotto in M2.6, commit `fe87424`), controllo «loaded at the Middle marker»:

```
FAIL  loaded at the Middle marker  player (4,50, -9,00) · GuardWestEast (-9,950, -2,500) · ...
```

Il gioco è corretto: il giocatore sta davvero a (4,5; -9,0). Il controllo confronta con `StartsWith("player (4.50, -9.00)")`, ma la stringa è formattata con `$"{p.X:0.00}"` che usa la cultura corrente; sul PC (Windows in italiano) dà la virgola decimale: `4,50`. Su Linux (cultura invariante) passa. L'altro controllo dello stesso scenario («same traces for 20 s», 40 campioni identici) passa perché confronta due stringhe formattate allo stesso modo.

Correzione suggerita (non applicata, è di M2.6/`qualita` in un altro passo): formattare con `CultureInfo.InvariantCulture` nella traccia, oppure confrontare i numeri e non la stringa. Poiché l'ordine dice che un verify rosso al passo 1 ferma il lavoro, non l'ho toccato. Riproduzione: `-Quick -Scenarios section_start_is_deterministic` su un PC Windows con lingua italiana.

Il resto del repository usa la cultura invariante solo in `DevDifficulty.cs`, `PlayabilityBench.cs`, `Scenarios.cs`: da verificare se altre stringhe confrontate esistono (non trovati altri rossi nel completo).

## Partite di riferimento Windows mancanti (solo annotazione)

- `dev/golden/windows/` contiene: reference, careless_standing/walking/torch, group_reference, group_careless_gate/crossing.
- **Manca `interior_reference.json`** (percorso `interior_playability_reference` di M2.4): esiste solo in `dev/golden/linux/`.
- Comportamento del verify su Windows per quel percorso: il controllo c'è ed è verde, in forma ridotta: «interior_reference: success rate as the reference (D-21, recorded on linux) — 100 % now, 100 % in the reference, tolerance 10 %». Quindi si confronta la percentuale con quella di Linux, non seme per seme.
- Non registrata (STATO.md non lo chiede). Su Linux mancano invece le partite `group_*`.

## Esito A1

**Non verificato**: `-Quick` verde (anche con scenari extra e con `-Runs 30`), l'esclusione di `-Scenarios` senza `-Quick` funziona (codice 2), ma il `verify.ps1` completo è rosso per `section_start_is_deterministic`. A2 di M2.6 (completo verde su Windows) quindi non è dimostrato. Serve la correzione dello scenario prima di poter chiudere A1.

## Test e scenari

Nessuno aggiunto.

## Righe proposte per il Changelog

### Corretto
- Da fare nel passo di correzione: scenario `section_start_is_deterministic` indipendente dalla lingua del sistema (M2.6).

## Dubbi, scelte lasciate aperte, rischi

- Il Team Leader decide chi corregge lo scenario (file di `dev/`, perimetro di `qualita`) e in quale passo: non è nel perimetro del passo 1.
- Altri controlli con stringhe numeriche confrontate potrebbero fallire su altri PC con altra lingua; qui non ne risultano.
