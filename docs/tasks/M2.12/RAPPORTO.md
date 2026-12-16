# Rapporto M2.12 · Punti di controllo salvati su disco e «Riprendi»

| | |
|---|---|
| Stato | **Bloccato** al passo 1 (ORDINE §7: verify su Windows rosso) |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 16 dicembre 2026 |
| Branch del rapporto | `sub/m2.12/team-leader` |
| Base | `task/m2.12-salvataggio-su-disco` a `e493bba` (punta della milestone) |
| Inizio · fine | 2026-12-16 13:11 · 2026-12-16 13:45 (PC-1) |
| Esito del verify | VERIFY: **RED** — 576 test, 497/498 controlli negli scenari; build 0 avvisi; nessuna riga `ERROR`/`WARNING` nel log del motore |

## 1. In breve

Il passo 1 (prova di `verify.ps1` su Windows dopo `net10.0`) ha dato quattro prove su cinque come atteso (`-Quick`, `-Quick -Scenarios`, `-Quick -Runs 30` a codice 0; `-Scenarios` senza `-Quick` a codice 2). Il verify completo è **rosso per un solo controllo**, `section_start_is_deterministic` · «loaded at the Middle marker» (M2.6): è un difetto dello **scenario**, che dipende dalla lingua del sistema, non del gioco. Per ORDINE §7 mi fermo prima del passo 2: serve sapere chi corregge lo scenario e dove.

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Ultimo commit | Briefing | Esito |
|---|---|---|---|---|
| 1 | `sub/m2.12/qualita-1` | `09faaa5` | [sub/qualita-1.md](sub/qualita-1.md) | RED (A1 non verificato) |

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify.ps1 -Quick` e completo verdi su Windows | **Non verificato**: `-Quick` verde, completo rosso (1 controllo) | briefing qualita-1 |
| A2–A8 | — | Non iniziati | — |

## 4. Numeri

| Misura | Valore (`980170e`, codice = milestone `e493bba`) |
|---|---|
| `-Quick` | codice 0, 576 test, 1 min 44 s |
| `-Quick -Runs 30`, `playability_reference` | 29/30 (96,7 %), grado predefinito del banco |
| `-Quick -Runs 30`, `group_reference` | 29/30 (96,7 %) |
| Negligenti a 30 semi (vicolo e cortile, 5 percorsi) | 0/30 ciascuno |
| Partite di riferimento | identiche seme per seme a `dev/golden/windows/` |
| Verify completo | codice 1, 12 min 40 s, 497/498 controlli |

Partite Windows mancanti (annotate, non registrate: STATO.md non lo chiede): `dev/golden/windows/interior_reference.json` (`interior_playability_reference`, M2.4). Su Windows il percorso è controllato solo sul tasso di successo contro quello Linux (100 % contro 100 %), non seme per seme.

## 5. Il difetto

`thepalestitch_project/dev/CheckpointScenarios.cs`: la traccia (riga 232) è formattata con `{p.X:0.00}` nella **cultura corrente**; il controllo (riga 214) confronta con `StartsWith("player (4.50, -9.00)")`. Su questo PC (Windows in italiano) la traccia esce `player (4,50, -9,00)` e il controllo fallisce, benché il giocatore sia davvero a (4,5; −9,0). Su Linux (cultura invariante) passa; l'altro controllo dello scenario (40 campioni identici) passa anche su Windows. Il `-Quick` non lo vede, perché lo scenario gira solo nel verify completo.

Riproduzione: `tools\verify.ps1 -Quick -Scenarios section_start_is_deterministic` su Windows in italiano.

## 6. Deviazioni dall'ordine

Nessuna. Il Team Leader lavora nel worktree `.claude/worktrees/tl-d-m2.12`: la cartella principale del repository è stata riportata su `milestone/…` da un altro processo durante la sessione.

## 7. Domande e blocchi

**B-1 · Chi corregge `section_start_is_deterministic`?** Opzioni viste:
1. **(proposta)** Correzione in questo task, passo 1b di `qualita`: formattare la traccia con `CultureInfo.InvariantCulture` (una riga, fuori dal perimetro §4 dell'ordine ma in `dev/`, perimetro di `qualita`), poi rilancio del verify completo. Non cambia partite né gioco.
2. Correzione con un ordine a parte (FIX) sulla milestone; M2.12 riprende quando è unito.
3. Proseguire con i passi 2–3 tenendo A1 aperto e chiudere il difetto prima del verify finale del task.

## 8. Proposte per i documenti del Project Manager

- **Backlog**: voce FIX nuova, «Scenari dipendenti dalla lingua del sistema» — le tracce degli scenari confrontate come stringhe vanno formattate in cultura invariante; proposta anche una regola automatica (avvio di `ScenarioRunner` con `CultureInfo.DefaultThreadCurrentCulture = InvariantCulture`, oppure una prova del verify con cultura italiana su Linux).
- **STATO.md §4/§5**: verify completo su Windows misurato a 12 min 40 s (non 6–7 come in M1.6).

## 9. Checklist di playtest proposta

Non ancora: nessun codice del gioco cambiato.

## 10. Tempi e costi

| Agente | Passi | Tipo | Modello | Durata | Token |
|---|---|---|---|---|---|
| Team Leader | — | — | Opus | | dal comando `/cost` a fine sessione |
| `qualita` | 1 | qualità | Sonnet | 26 min 41 s | 54 139 |
| **Totale produzione** | | | | 0 | 0 |
| **Totale qualità** | | | | 26 min 41 s | 54 139 |
| **Quota qualità** | | | | 100 % | il task si è fermato al passo di sola misura |
