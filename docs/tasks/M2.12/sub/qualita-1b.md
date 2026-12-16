# Briefing M2.12 · passo 1b · qualita

| | |
|---|---|
| Branch | `sub/m2.12/qualita-1b` · ultimo commit: vedi `git log` del branch |
| Base | `origin/task/m2.12-salvataggio-su-disco` (`a2142fe`) |
| Passo dell'ordine | 1b (approvato dal committente il 16 dicembre 2026): correzione di `section_start_is_deterministic` su Windows in italiano |
| Build e test | 0 avvisi · 576 test verdi |
| Verifica di `qualita` | **PARZIALE**: il difetto di lingua è corretto; `-Quick -Scenarios section_start_is_deterministic` resta **rosso** (codice 1) per un secondo difetto, indipendente, vedi sotto |

## Che cosa ho fatto

La traccia dello scenario (posizioni di giocatore e guardie) è ora formattata in cultura invariante, così il controllo «loaded at the Middle marker» non dipende più dalla lingua del sistema. Nessun'altra logica cambiata.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/CheckpointScenarios.cs` | `SectionTrace`: `FormattableString.Invariant(...)` per la parte del giocatore e per ogni guardia; `using System;` |

Ricerca di altri casi in `dev/` (confronti di stringhe di numeri formattati con letterali): **nessun altro**. `Scenarios.cs:330` formatta già con `InvariantCulture`. Gli altri `{x:0.00}` sono solo messaggi di dettaglio, non confrontati (non toccati). Le tracce di `HouseScenarios.cs` (righe 316 e 465) sono confrontate solo tra loro, nella stessa cultura.

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

| Comando | Esito | Durata |
|---|---|---|
| `section_start_is_deterministic` da solo (Godot diretto) | codice 0, 2 controlli verdi (incluso «loaded at the Middle marker») | 3 s |
| stesso con `--negative` | codice 1, «same traces for 20 s» fallisce («40 of 40 samples differ») come previsto | 2 s |
| `verify.ps1 -Quick -Scenarios section_start_is_deterministic` | **codice 1** (RED): build ok, 576 test, partite di riferimento ok, 17 controlli verdi, 1 rosso | 2 m 15 s |

### Secondo difetto trovato (non corretto: fuori dalla correzione minima)

Nel controllo rapido lo scenario gira **subito dopo** `playability_reference` nello stesso processo. In quel caso il primo caricamento a Middle differisce dal secondo di un soffio: `GuardWestEast (-9.952, -2.489)` contro `(-9.950, -2.500)` (circa un tick fisico), e poi tutti i 40 campioni differiscono, quindi «same seed and section, same traces for 20 s» fallisce.
- Riprodotto con `--scenario=playability_reference,section_start_is_deterministic --runs=10`: rosso. Con `group_playability,section_start_is_deterministic`: verde. Da solo: verde.
- Nel `verify` completo (qualita-1) questo controllo era verde: il difetto compare solo con questa sequenza, quindi era mascherato dal primo (la lingua) e dipende dall'ordine.
- Ipotesi, non verificata: dopo `playability_reference` resta uno stato (statico o di scena) che sposta di un tick il primo caricamento; il secondo caricamento lo ritrova pulito. È proprio la categoria di CR-028 (caricare sempre allo stesso punto del ciclo). Indagine e correzione sono una decisione del Team Leader: lo scenario non è stato toccato oltre la formattazione.

## Righe proposte per il Changelog

### Aggiunto
-

### Modificato
-

### Corretto
- Scenario `section_start_is_deterministic` (M2.6): le tracce sono formattate in cultura invariante, il controllo «loaded at the Middle marker» non fallisce più su Windows con lingua italiana (M2.12).

## Dubbi, scelte lasciate aperte, rischi

- **Secondo difetto** sopra: il controllo rapido con questo scenario non diventa verde finché non si risolve la dipendenza dall'ordine (da `playability_reference`). Il `verify` completo non è stato rifatto (spetta al Team Leader): potrebbe risultare verde come in qualita-1.
- **Proposta (non applicata)**: impostare `CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture` (e `CurrentCulture`) all'avvio di `ScenarioRunner`, così nessuno scenario dipende dalla lingua del PC; in alternativa un test d'architettura che vieti `StartsWith`/`==` su stringhe formattate con `:0.`. Va decisa dal committente.
