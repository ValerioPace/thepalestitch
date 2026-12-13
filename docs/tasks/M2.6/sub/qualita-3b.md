# Briefing M2.6 · passo 3b · qualita

| | |
|---|---|
| Branch | `sub/m2.6/qualita-3b` · commit `fe87424`; questo briefing in coda |
| Base | `sub/m2.6/kit-di-livello-3a` (`08d96f8`) |
| Passo dell'ordine | 3b · Prova sul cortile, scenari, F3, regola d'architettura |
| Build e test | 0 avvisi · 430 test verdi (+2 casi di `ArchitectureTests`) |
| Verifica di `qualita` | Seconda istanza, controllo rapido di 3a+3b: vedi rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `qualita` (sessione cloud, senza lo strumento Agent).

## Che cosa ho fatto

Il cortile ha due sezioni lungo il percorso di riferimento: `middle` al riposo a est del corridoio della ronda nord-sud (4,5; −9) ed `east` sul muro est prima del cancello (14,6; −4). Ognuna ha la sua zona `Checkpoint` di 2 × 2 × 2 m. Ci sono cinque scenari nuovi, tutti con `--negative`. `ScenarioContext.Load` svuota la memoria; c'è il nuovo `LoadAtSection`. F3 mostra la sezione.

| File | Modifica |
|---|---|
| `dev/scenes/GroupYard.tscn` | Nodo `Sections` in fondo alla scena (dopo `Hud`), con `Middle` ed `East` (`LevelSection`) e `MiddleZone` ed `EastZone` (`Checkpoint`). **Fuori dalla lettera dell'ordine:** M2.4 non aveva creato `Sections` nel cortile. Per questo ci sono due `ext_resource` nuove (gli script `LevelSection` e `Checkpoint`) e `SectionsPath = NodePath("../Sections")` sul nodo `Attempt`. Nessun altro nodo cambia |
| `dev/ScenarioContext.cs` | `Load` chiama `Checkpoints.Clear()`; `LoadAtSection(percorso, sezione, ordine, seme)` registra la sezione, imposta `RequestedSection` e carica; caricamento comune in `LoadScene` |
| `dev/CheckpointScenarios.cs` (+ `.uid`) | Nuovo: i cinque scenari dell'ordine |
| `dev/Scenarios.cs` | Blocco `// M2.6` con le cinque righe |
| `dev/DebugOverlay.cs` | Una riga: `· sezione <id>` (oppure `inizio`) accanto al seme |
| `ArchitectureTests` | `shared/core/` non usa `ThePaleStitch.LevelKit` né `ThePaleStitch.Player` (due `InlineData`) |
| Guida §29.2, §29.4, §9.6; Architettura §2 | Scenari nuovi; `LoadAtSection`; **target Windows desktop, `net10.0`; Linux solo per la verifica cloud; tolta la riga Android `net9.0`** (decisione del committente del 13 dicembre 2026, corretta dal PM) |

## Numeri introdotti o cambiati

Posizioni dei marcatori e delle zone (dati di scena del cortile di prova, presi dai punti del percorso di riferimento di `GroupBench`). Tolleranze degli scenari: 0,1 m per il marcatore (dall'ordine), 0,3 m per le guardie, 0,5 m per la camera.

## Test e scenari

`--scenario=checkpoint_,section_start`: **23/23 verdi**. Con `--negative`: **14 controlli falliscono come devono** (7 passano: quelli che non dipendono dal comportamento, per esempio «il cortile ripartito»). Nessuna riga `ERROR`/`WARNING`.

## Righe proposte per il Changelog

### Aggiunto
- Scenari dei punti di controllo nel cortile (`checkpoint_restart_from_reached_point`, `checkpoint_unreached_restarts_from_start`, `checkpoint_does_not_regress`, `checkpoint_cleared_when_leaving_level`, `section_start_is_deterministic`) e `ScenarioContext.LoadAtSection`, l'inizio del banco per sezioni (M2.5). F3 mostra la sezione accanto al seme.

## Dubbi, scelte lasciate aperte, rischi

- `Sections` e `SectionsPath` nel cortile sono un'aggiunta necessaria, perché il nodo non esisteva. È puramente additiva: il nodo sta in coda all'albero, quindi non cambia l'ordine di elaborazione degli altri nodi.
- La riga sulle piattaforme nell'Architettura §2 viene dalla decisione del committente riferita dal PM.
