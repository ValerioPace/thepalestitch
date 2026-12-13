# Briefing M2.4 · passo 7 · qualita

| | |
|---|---|
| Branch | `sub/m2.4/qualita-7` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `0d5b643` (passi 1–6) |
| Passo dell'ordine | 7 · Scenari della casa, percorso di riferimento D–E, misure finali |
| Build e test | 0 avvisi · 465 test verdi (461 + 4 di `MerchantHouseGridTests`) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita`; `verify` completo sul task integrato (rapporto) |

Eseguito dal Team Leader B nel ruolo di `qualita` (Agent non disponibile), nel worktree `/home/claude/wt/m2.4-qualita-7`.

## Che cosa ho fatto

Sette scenari della casa e il percorso di riferimento D–E, con le sue partite di riferimento (Linux, commit separato: vedi sotto).

| File | Modifica |
|---|---|
| `dev/HouseScenarios.cs` | `house_reachability`, `worn_steps_creak`, `keyhole_is_only_a_look`, `ledger_names_the_alias`, `merchant_turns_his_head`, `dormer_ends_the_prologue`, `house_section_starts_declared`; tutti con `--negative` |
| `dev/PlayabilityBench.cs` | Solo il percorso nuovo: `interior_playability_reference` e `InteriorReferenceRoute` |
| `dev/Scenarios.cs` | Righe nel blocco `// M2.4` |
| `dev/ReachabilityMap.cs` | `AreaOf(piano, rettangolo, dentro)`: l'area della strada si misura fuori dal rettangolo della casa |
| `dev/golden/linux/interior_reference.json` (nuovo, **commit separato**) | Partite di riferimento del percorso D–E su Linux (autorizzazione del PM per la sessione cloud): le Windows non si possono generare qui |
| `tests/…/MerchantHouseGridTests.cs` (nuovo, commit successivo) | A7: nella scena di gioco la casa è fatta di moduli nei gruppi `Ground`, `First`, `Attic`, `Roof`; ogni modulo con l'origine sulla sotto-griglia e ruotato di 90°; collider dei moduli e arredi dentro il blocco di prima (x 17…27, y 0…7, z −16…−8). Spostando un muro di 0,25 m due test diventano rossi |
| Guida §29.2 | Gli scenari nuovi |

**Nome del percorso.** Lo scenario si chiama `interior_playability_reference`: contiene `playability_reference`, quindi entra da solo nel filtro dei controlli rapidi delle partite. Il file delle partite è `interior_reference.json`, come dice l'ordine.

## Numeri introdotti o cambiati

Nessuno nel gioco.

## Test e scenari

Su Linux, seme `20261128` dove non detto:

| Scenario | Esito | `--negative` |
|---|---|---|
| `house_reachability` | 39/39. Porta chiusa: piano terra 385 m² (strada 385, casa 0), primo piano 0. Ingresso aperto: piano terra 429,3 (strada **385**, casa 44,3), primo piano 30,8. Studio aperto: primo piano 44,0. Sottotetto sempre 0 | 5 rossi |
| `worn_steps_creak` | 5/5 | 1 rosso |
| `keyhole_is_only_a_look` | 7/7 | 1 rosso |
| `ledger_names_the_alias` | 4/4 (Needle/Ago, Crow/Corvo) | 4 rossi |
| `merchant_turns_his_head` | 13/13 | 1 rosso |
| `dormer_ends_the_prologue` | 4/4 | 3 rossi |
| `house_section_starts_declared` | 14/14 | 2 rossi |
| `interior_playability_reference` | 10/10 (e 30/30 a `--runs=30`): 27,3 s, stessa storia a ogni seme (nella casa non ci sono guardie né serva, S2) | — |

## Righe proposte per il Changelog

### Aggiunto
- Scenari della casa del mercante: raggiungibilità per piani, gradini che scricchiolano, buco della serratura, registro con il soprannome, momento E, abbaino, avvio dalle sezioni; percorso di riferimento D–E con le sue partite (M2.4, A5–A14).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Partite Windows di `interior_reference` mancanti.** Su Windows `GoldenRuns` trova il file Linux e confronta solo la percentuale (100 %, tolleranza 10 %): verde. Da registrare con `--update-golden` sul PC.
- Il percorso D–E dà la stessa storia a ogni seme: nella casa nulla dipende dal seme (la guardia in strada non entra in gioco). È atteso con S2; diventerà significativo con la serva (M2.8) e la trappola (M2.5).
