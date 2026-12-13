# Briefing M2.6 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m2.6/qualita-1` · commit di codice `8a51037` (controllo rapido), `6c160de` (`net10.0`); questo briefing in coda |
| Base | `task/m2.6-punti-di-controllo` a `67ffc70` (punta `19764d2` più il registro dei turni) |
| Passo dell'ordine | 1 · `verify -Quick`, `-Runs`, elenco di scenari; `net10.0` |
| Build e test | 0 avvisi · 406 test verdi (nel worktree, `net10.0`) |
| Verifica di `qualita` | Seconda istanza, controllo rapido: vedi rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `qualita`, in sessione cloud Linux (D-38), senza lo strumento Agent: produzione e verifica in worktree separati (`/home/claude/wt/m2.6-qualita-1` e `/home/claude/wt/m2.6-qualita-v`).

## Che cosa ho fatto

Il controllo rapido di `CLAUDE.md` §5.1 è un comando: `tools\verify.ps1 -Quick [-Scenarios a,b] [-Runs N]` e `tools/verify.sh --quick [--scenarios=a,b] [--runs=N]`; il runner accetta un elenco separato da virgole in `--scenario=`. Poi gioco e test passano a `net10.0` (C# 14), senza la riga Android `net9.0`, e `setup-cloud.sh` non installa più i pacchetti 8.0. Partite di riferimento identiche seme per seme.

| File | Modifica |
|---|---|
| `tools/verify.sh` | `--quick`, `--scenarios=a,b` (solo con `--quick`), `--runs=N`; elenco unico `GOLDEN_SCENARIOS`; `QUICK: GREEN/RED` o `VERIFY: …`; durata stampata; opzioni sconosciute o `--runs` non intero → codice 2 |
| `tools/verify.ps1` | Stesso comportamento: `-Quick`, `-Scenarios`, `-Runs`, `$GoldenScenarios` identico; `-Scenarios a,b` funziona sia come array (da PowerShell) sia come stringa unica (da `powershell -File`). **Non eseguito**: nel cloud non c'è PowerShell; controllato per lettura riga per riga contro `verify.sh`. La prova su Windows si fa sul PC |
| `dev/ScenarioRunner.cs` | `--scenario=` diviso per virgole (`RemoveEmptyEntries`, `TrimEntries`); ogni elemento è un «contiene»; uno scenario gira una volta sola; filtro vuoto = tutti, come prima. Nessun'altra modifica |
| `The Pale Stitch.csproj` | `net10.0`; tolta la riga condizionale Android `net9.0` |
| `ThePaleStitch.Tests.csproj` | `net10.0` |
| `tools/setup-cloud.sh` | Via `dotnet-targeting-pack-8.0`, `aspnetcore-targeting-pack-8.0`, `dotnet-runtime-8.0`, `aspnetcore-runtime-8.0` e il controllo su `Microsoft.AspNetCore.App.Ref/8.0.*`; il controllo «già installato» guarda SDK 10 e `unzip` |
| Guida §9.6, §29, §29.2 | `net10.0`/C# 14 e perché; controllo rapido, `-Runs`, banco in due tempi con i comandi; elenco in `--scenario` |
| Architettura §2, §10.2 | C# 14, `net10.0` |

## Numeri introdotti o cambiati

Nessun numero di gioco. Elenco delle partite di riferimento del controllo rapido: `playability_reference,playability_careless,group_playability` (sette scenari, 10 semi per percorso).

## Test e scenari

| Misura | `net8.0` «prima» (`67ffc70`, script vecchio) | `net10.0` «dopo» (`6c160de`) |
|---|---|---|
| `verify.sh` completo | **GREEN** · 406 test · 257 controlli · 8 min 49 s (scenari 8 min 28 s) · 1 avviso di Jolt tollerato | **GREEN** · 406 test · 257 controlli · 7 min 43 s (scenari 7 min 25 s) · 1 avviso di Jolt tollerato |
| Partite di riferimento Linux (prologo, 4 percorsi) | 10/10 identiche seme per seme | 10/10 identiche seme per seme |
| Partite del cortile (solo Windows registrate) | percentuale come il riferimento (90 %, 0 %, 0 %) | uguale |
| Righe `PASS/FAIL` del log, tempi esclusi | — | identiche riga per riga a quelle «prima» (`diff` vuoto) |
| `verify.sh --quick --scenarios=scene_reload_survives_gc` (su `8a51037`) | — | **QUICK: GREEN** · 406 test · 18 controlli · **1 min 23 s** |

La DLL del gioco esce con `runtimeconfig` `tfm: net10.0`. Nella macchina cloud è ancora presente il runtime 8.0 installato prima: il gioco carica il 10.0.16 (il `runtimeconfig` lo chiede).

## Righe proposte per il Changelog

### Aggiunto
- Controllo rapido come comando (D-37, M2.6): `tools\verify.ps1 -Quick [-Scenarios a,b] [-Runs N]` e `tools/verify.sh --quick [--scenarios=a,b] [--runs=N]` eseguono build, test unitari, importazione, partite di riferimento a 10 semi e solo gli scenari nominati; esito `QUICK: GREEN/RED` e durata. `-Runs`/`--runs` passa i semi al banco anche nel `verify` completo (banco in due tempi).
- `--scenario=` del runner accetta un elenco separato da virgole.

### Modificato
- Gioco e test compilano per `net10.0` (C# 14): .NET 8 è fuori supporto dal 10 novembre 2026 (verifica del 12 dicembre, §2). Tolta la variante Android `net9.0`; `tools/setup-cloud.sh` non installa più i pacchetti 8.0. Partite di riferimento identiche.

## Dubbi, scelte lasciate aperte, rischi

- `verify.ps1` non è stato eseguito: va provato sul PC (`-Quick`, `-Quick -Scenarios a,b`, `-Runs 30`, `-Scenarios` senza `-Quick` → codice 2).
- Entrambi i modi stampano `Duration: …`: nel `verify` completo è l'unica riga in più.
- `CLAUDE.md` §5.1 e §5.2 citano ancora i comandi a mano: proposta per il PM (sono documenti di governo).
