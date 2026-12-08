# Briefing M1.8 · passo 1b · qualita

| | |
|---|---|
| Branch | `sub/m1.8/qualita-1b` |
| Base | `task/m1.8-kit-di-livello` (fbb7453) |
| Passo dell'ordine | 1b (preparazione, deciso dal Team Leader): regole pure del kit nel progetto dei test |
| Build e test | 0 avvisi · 291 test verdi (nel worktree) |
| Verifica di `qualita` | non richiesta (solo build e test unitari) |

## Che cosa ho fatto

Il progetto dei test ora compila per link anche `shared/level_kit/rules/**/*.cs`, così i passi 2-5 possono aggiungere regole pure e un file di test ciascuno senza toccare lo stesso file. Nessun cambio di gioco.

| File | Modifica |
|---|---|
| `tests/ThePaleStitch.Tests/ThePaleStitch.Tests.csproj` | una riga `Compile Include` per `shared/level_kit/rules/` con commento |
| `docs/tasks/M1.8/sub/qualita-1b.md` | questo briefing |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

Nessun test nuovo. La cartella `shared/level_kit/rules/` non esiste ancora: la glob vuota non rompe la build (`dotnet build -warnaserror` pulito, 291 test verdi).

Vincoli per i passi 2-5:
- I file in `shared/level_kit/rules/` devono avere namespace `ThePaleStitch.LevelKit` (mappa in `ArchitectureTests.cs` riga 36, `shared/level_kit`).
- `Rules_are_pure_dotnet` controlla solo `shared/rules/`, non `shared/level_kit/rules/`: l'assenza di Godot lì non è verificata da quel test, ma il progetto dei test non compila se i file usano Godot. Nessuna modifica fatta ai test.

## Righe proposte per il Changelog

Nessuna (strumenti di test interni).

## Dubbi, scelte lasciate aperte, rischi

Nessuno.
