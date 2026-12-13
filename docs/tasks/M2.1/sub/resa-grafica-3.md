# Briefing M2.1 · passo 3 · resa-grafica (generatore)

| | |
|---|---|
| Branch | `sub/m2.1/resa-grafica-3` |
| Base | `sub/m2.1/resa-grafica-2` (`f98f7e5`): eseguito dopo il passo 2 e non in parallelo, per usare il materiale del mondo e il collegamento dei test di `shared/render/rules` senza toccare due volte gli stessi file |
| Passo dell'ordine | 3 · Generatore procedurale dei moduli sulla griglia di D-24 (revisione 4: ruolo Resa, scrive solo in `shared/render/modules/`) |
| Build e test | 0 avvisi · 529 test verdi (nel worktree) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.1-qualita` (esito nel rapporto) |

Eseguito dal Team Leader nel ruolo `resa-grafica`, come generatore (revisione 4, punto 1).

## Che cosa ho fatto

Un generatore in C# che legge i sette `ModuleDef` di M2.4 (`shared/level_kit/modules/`, solo lettura) e scrive in `shared/render/modules/` le mesh sfaccettate (due varianti da seme per modulo) e la scena visiva di ogni modulo, con lo stesso nome del corpo della scena di collider. Nessun file della corsia Livelli è cambiato.

| File | Modifica |
|---|---|
| `shared/render/rules/ModuleMesher.cs` | Nuovo, puro: mesh di muro, angolo, porta, finestra, pavimento, scala, tetto dentro la scatola del modulo, ≤ 600 triangoli, seme deterministico (SplitMix64) |
| `shared/render/ModuleMeshes.cs` | Nuovo: da triangoli ad `ArrayMesh`, percorsi dei file, voce di palette per tipo |
| `dev/kitgen/KitGen.cs`, `KitGen.tscn` | Nuovo: il generatore (Godot senza finestra; `--seed`, `--variants`) |
| `tools/kitgen/kitgen.sh`, `kitgen.ps1` | Nuovi: il comando (scelta S3: il comando sta in `tools/kitgen/`; il codice C# deve stare nel progetto Godot, quindi in `dev/kitgen/`) |
| `shared/render/modules/*_v0.tres`, `*_v1.tres`, `*_visual.tscn` | Generati con seme 1, 2 varianti |
| `tests/.../ModuleMeshTests.cs` | Nuovo (26 test) |
| `docs/tech/TECHNICAL_GUIDE.md` §30.5 | I moduli generati |

## Numeri introdotti o cambiati

Nessun numero di gioco. Generazione: `MaxTriangles` 600 (budget del Design n. 2 §3.2), `Relief` 0,03 m, `Joint` 0,012 m, 5 corsi per muro, conci larghi 0,55–0,9 m, 5 tavole, 5 file di tegole; i 12 gradini letti da `ModuleRules.RampRisers`.

Triangoli (seme 1): angolo 60, pavimento 60, tetto 88, scala 120, muro 322, porta 406, finestra 468; il peggiore su 500 semi resta ≤ 600 (test).

## Test e scenari

`ModuleMeshTests`: la scatola della mesh è quella del `ModuleDef` e della scena di collider per 50 semi (A3, D-24); budget su 500 semi; stesso seme stessa mesh, seme diverso mesh diversa; facce in senso orario (fronte di Godot) e normali unitarie; per ogni modulo due varianti e una scena visiva con un solo nodo, chiamato come il corpo, senza nodi di gioco (ADR-021); il generatore scrive solo in `shared/render/modules/`. Prova di resa nel cloud (llvmpipe): facce orientate correttamente.

## Righe proposte per il Changelog

### Aggiunto
- Generatore dei moduli visivi del kit (M2.1, CR-042 prima parte, D-20, D-24): mesh sfaccettate da seme, ≤ 600 triangoli, nella scatola di ogni `ModuleDef`, con la loro scena visiva in `shared/render/modules/`; comando `tools/kitgen/kitgen.sh` / `kitgen.ps1`.

## Dubbi, scelte lasciate aperte, rischi

- **Il tono non dipende dall'orientamento delle facce** (ADR-025: la luce che si vede è quella del sensore, che non ha il termine N·L): le sfaccettature si leggono solo dalle ombre e dai bordi. Nel passo 4 aggiungo un contorno a inchiostro sulle discontinuità di profondità; se il committente vuole anche un'ombreggiatura di forma, va decisa (non deve toccare le fasce).
- Le mesh `.tres` testuali pesano 5–48 KB l'una (circa 330 KB in tutto).
