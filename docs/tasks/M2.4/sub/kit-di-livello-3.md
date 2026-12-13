# Briefing M2.4 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.4/kit-di-livello-3` · ultimo commit: vedi `git log` del branch |
| Base | `task/m2.4-casa-del-mercante` a `fd21018` (passi 1–2 e sincronizzazione S-2) |
| Passo dell'ordine | 3 · Moduli: definizioni e collider sulla griglia (gruppo A) |
| Build e test | 0 avvisi · 448 test verdi (413 + 35 di `LevelKitModuleTests`) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.4-qualita` (rapporto finale) |

Eseguito dal Team Leader B nel ruolo di `kit-di-livello` (Agent non disponibile), nel worktree `/home/claude/wt/m2.4-kit-3`. Il passo 4, dello stesso gruppo, è stato prodotto in un worktree separato dalla stessa punta: file disgiunti (per non entrare in conflitto, la riga dell'Architettura §6.6 di questo passo è in fondo alla tabella).

## Che cosa ho fatto

Il kit modulare sulla griglia di D-24: sette definizioni (`ModuleDef`, risorsa) e sette scene di soli collider in `shared/level_kit/modules/`, più le regole pure in `shared/level_kit/rules/ModuleRules.cs` (già compilata nei test: nessun `.csproj` toccato). Il gioco non cambia: nessuna scena esistente usa ancora i moduli.

| File | Modifica |
|---|---|
| `shared/level_kit/rules/ModuleRules.cs` (nuovo) | Griglia (2 m, 3 m, 0,5 m), misure del §4.3, `ModuleKind`, `OnGrid`, `RightAngle`, `OpeningFits`, `Inside`, `MaxHeightUnderLight` (piano d'ombra della luna, §4.5), `RampRise`, `RampDegrees` |
| `shared/level_kit/modules/ModuleDef.cs` (nuovo) | Risorsa `[GlobalClass]`: `Kind`, `Size`, `Opening`, `OpeningSill` |
| `shared/level_kit/modules/{wall,corner,wall_door,wall_window,floor,stair_ramp,roof_pitch}.tres/.tscn` (nuovi) | Definizioni e scene di collider (`StaticBody3D` sul layer 1) |
| `tests/…/LevelKitModuleTests.cs` (nuovo) | Regole e coerenza scena ↔ definizione ↔ §4.3 |
| Guida §26.12 (nuova), Architettura §6.6 | Il kit modulare |

Le scene **non** richiamano la loro definizione (si legano per nome): un livello non carica una risorsa C# per ogni modulo istanziato (ADR-022). Origini: muri sulla linea di griglia della faccia posteriore, al centro dello spigolo in basso (lo spessore va verso +Z: un muro perimetrale ha la faccia esterna sul bordo dell'involucro e l'origine sulla sotto-griglia); angolo in uno spigolo; solaio al centro della faccia superiore (il piano di calpestio sta alla quota d'origine); rampa sul piano di sotto, sotto il centro del bordo alto, scende verso +Z; falda alla base, sotto il colmo, scende verso +Z.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `wall`, `wall_door`, `wall_window` | `Size` | 2 × 3 × 0,5 m | §4.3, D-24 |
| `corner` | `Size` | 0,5 × 3 × 0,5 m | §4.3 («angolo»: pilastro dello spessore del muro) |
| `wall_door` | `Opening` | 1,0 × 2,0 m, da terra | §4.3 |
| `wall_window` | `Opening`, `OpeningSill` | 1,0 × 1,0 m, a 1,0 m | §4.3 |
| `floor` | `Size` | 2 × 0,5 × 2 m | §4.3 |
| `stair_ramp` | `Size` | 2 × 3 × 3,6 m (12 alzate da 0,25, ≈ 39,8°) | §4.3, R6 |
| `roof_pitch` | `Size` | 2 × 1 × 2 m (falda alta 1 m su 2 m) | **scelta mia**: il §4.3 nomina la falda senza misure; 1 m è l'altezza tra il solaio del sottotetto (6 m) e la cima dell'involucro (7 m) |
| `ModuleRules.MaxWalkableDegrees` | — | 45° | default di Godot di `floor_max_angle` (il giocatore non lo cambia) |

## Test e scenari

`LevelKitModuleTests` (31): la rampa sale un piano sotto i 45°; muri e solai sulla griglia; porta e finestra entrano nel muro; origini sulla sotto-griglia e rotazioni a 90°; dentro/fuori dall'involucro; altezza ammessa sotto la luna (0 sugli spigoli sud e ovest, +2,22 m a 2 m dallo spigolo ovest); per ogni modulo definizione e scena esistono, i limiti dei collider sono le misure della definizione e quelle del §4.3; l'apertura è libera dove dice la definizione; il solaio ha la cima all'origine; la rampa va da 0 a 3 m su 3,6 m. Prova che possono fallire: con la finestra della definizione alta 1,5 m il test dell'apertura è rosso.

## Righe proposte per il Changelog

### Aggiunto
- Kit modulare in `shared/level_kit/modules/`: muro, angolo, muro con porta, muro con finestra, solaio, rampa della scala, falda, come definizioni (`ModuleDef`) e scene di soli collider sulla griglia di D-24, con le regole in `ModuleRules` (M2.4, D-24).

### Modificato
-

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- Misure della falda (1 m su 2 m) scelte da me: il PM le confermi o le cambi.
- `ModuleKind` sta in `ModuleRules.cs` (non nel file della risorsa) perché i test lo compilano senza Godot.
- Le scene dei moduli si caricano per la prima volta nel passo 5 (istanziate nella casa): il controllo rapido di questo passo le carica con uno script temporaneo fuori dal repository.
