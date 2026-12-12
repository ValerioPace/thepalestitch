# Briefing M1.8 · passo 7 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m1.8/kit-di-livello-7` · scena `2800bda`, test `af6e5e8`, documentazione e briefing nel commit successivo |
| Base | `3da2eaf` (punta di `task/m1.8-kit-di-livello`: passi 1–6 uniti e verificati in `qualita-6v`) |
| Passo dell'ordine | 7 · Scena di gioco e scena visiva separate (§4.6, scelta S1) |
| Build e test | 0 avvisi · 325 test verdi (nel worktree; 321 + 4 di `SceneSeparationTests`) |
| Verifica di `qualita` | da fare: `verify` completo con partite identiche (A2) nel turno del PC del Team Leader |

## Che cosa ho fatto

Tutto ciò che si vede soltanto nel prologo è passato in `levels/prologue/prologue_visual.tscn`, istanziata **in fondo** alla scena del prologo come nodo `Visual`; nella scena di gioco restano corpi con la sola `Shape`, luci di gioco, aree, marcatori, componenti e istanze. Nessun corpo spostato o riordinato, nessun codice cambiato. Un test nuovo fa rispettare la separazione a ogni livello di `levels/`.

| File | Modifica |
|---|---|
| `levels/prologue/prologue_visual.tscn` | **Nuova** (`uid://c8ld86rclzqbb`). Radice `PrologueVisual` (`Node3D`) con `Environment`, `World/<corpo>` (19 mesh), `Surfaces/<zona>` (5 CSG), `Torches/<torcia>` (3 CSG). Materiali, `BoxMesh` ed `Environment` copiati con gli stessi id e valori |
| `levels/prologue/thepalestitch_prologue.tscn` | Modifica puntuale: tolti i 28 blocchi dei nodi spostati e i 31 `sub_resource` rimasti orfani (1 `Environment`, 11 `StandardMaterial3D`, 19 `BoxMesh`); aggiunti un `ext_resource` (`id="visual"`, solo `path`, come gli altri della scena) e l'ultima riga `[node name="Visual" parent="." instance=ExtResource("visual")]`. Nessuna riga di altri nodi modificata; `uid` della scena invariato |
| `tests/ThePaleStitch.Tests/Tests/SceneSeparationTests.cs` | **Nuovo**, 4 test (sotto) |
| `docs/tech/TECHNICAL_GUIDE.md` | §23 (riga delle scene, nuova §23.5 «Scena di gioco e scena visiva»); §26.1 e §26.2 (fiamma e riquadro si duplicano nella scena visiva); §26.7 (riga della campana e della serratura); §26.10 passo 1 (la scena visiva di un livello nuovo); nuova §26.11 «Spostare o aggiungere un muro» |
| `docs/tech/ARCHITECTURE.md` | §7.3 (albero delle due scene e paragrafo sulla separazione); §11 nuovo **ADR-021** «Scena di gioco e scena visiva separate» (gli ADR sono numerati in sequenza nella tabella del §11; l'ultimo era ADR-020) |

### Nodi spostati, per tipo

| Tipo | Numero | Da (scena di gioco) | A (scena visiva) | Posizione globale |
|---|---|---|---|---|
| `MeshInstance3D` | 19 | `World/<corpo>/Mesh` | `World/<corpo>` | = trasformazione del corpo (mesh con trasformazione locale identità; `World` nell'origine) |
| `CSGBox3D` `Look` | 5 | `Surfaces/<zona>/Look` | `Surfaces/<zona>` | = posizione dell'area + scostamento del `Look` (Y 0,02; 0,03 per `YardPlanks`) |
| `CSGBox3D` `Flame` | 3 | `Torches/<torcia>/Flame` | `Torches/<torcia>` | = posizione della torcia (la fiamma aveva trasformazione identità; `TorchFlicker` cambia solo l'energia, non sposta la luce) |
| `WorldEnvironment` | 1 | `Environment` | `Environment` | — |
| **Totale** | **28** | | | |

Le trasformazioni sono generate da uno script che ha prima controllato, per ogni corpo, che la riga `transform` e la coppia mesh/materiale della scena originale fossero quelle attese. Nessun CSG aveva `use_collision` (nessun sostituto necessario). Tutte le rotazioni erano identità.

**Restano nella scena di gioco:** 19 `StaticBody3D` con la loro `CollisionShape3D`, `NavigationRegion3D` `World` con la `NavigationMesh`, `Moon`, le tre `OmniLight3D` con `TorchFlicker` (gruppo `stealth_light`), le cinque `Area3D` `SurfaceZone` con la `Shape`, marcatori, componenti, `CameraRig`/`IsoCamera`, `NoiseRings`, istanze di giocatore, guardia e HUD.

**Nodi di ruolo ambiguo:** nessuno nella scena del prologo. Note: la `Camera3D` `IsoCamera` resta nella scena di gioco (fa parte del rig, che il gioco usa per la prima persona); `NoiseRings` (`NoiseRingSpawner`, crea mesh a runtime) resta nella scena di gioco perché è un nodo con script e non un nodo visivo dichiarato; il test guarda i tipi dichiarati, non ciò che gli script creano.

**Perché è sicuro per il determinismo.** I corpi non sono stati toccati né riordinati; `Visual` è l'ultimo figlio della radice. Le mesh non partecipano alla fisica (navmesh solo da collider statici, raycast su collider). L'unica differenza d'albero prima dei corpi è la sparizione di `Environment` dal primo posto dei figli della radice (non ha processi né fisica). I percorsi dei nodi di gioco (e quindi i semi di `RunSeed.For(GetPath())` delle torce) sono invariati. La conferma definitiva sono le partite di riferimento nel `verify` di `qualita`.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| — | — | — | Nessun numero di gioco cambiato; colori, dimensioni e posizioni copiati identici |

## Test e scenari

`SceneSeparationTests` (legge ogni `.tscn` sotto `levels/`; considera solo i nodi con `type` dichiarato, quindi le istanze di giocatore, guardia e HUD e i loro sottonodi non contano):

- `Levels_have_both_kinds_of_scene`: esiste almeno una scena di gioco e almeno una `*_visual.tscn` (evita che il test passi a vuoto).
- `Game_scenes_draw_nothing`: nessun `MeshInstance3D`, `CSG*`, `WorldEnvironment`, `GPUParticles3D`, `Decal` nelle scene di gioco.
- `Visual_scenes_have_no_gameplay`: nelle `*_visual.tscn` nessun `CollisionObject3D` e sottotipi (`StaticBody3D`, `AnimatableBody3D`, `RigidBody3D`, `CharacterBody3D`, `VehicleBody3D`, `PhysicalBone3D`, `PhysicsBody3D`, `Area3D`), `CollisionShape3D`, `CollisionPolygon3D`, `Marker3D`; nessun nodo nel gruppo `stealth_light`; nessun CSG con `use_collision = true`.
- `Prologue_instances_its_visual_scene_as_Visual`: il prologo referenzia `prologue_visual.tscn` e la istanzia come `Visual`.

**Collaudo A6** (modifiche di prova, poi tolte con `git checkout` dei due file; `git status` pulito dopo): aggiunta una `MeshInstance3D` `Probe` sotto `World/Cart` nella scena di gioco e, nella scena visiva, uno `StaticBody3D`, un `CSGBox3D` con `use_collision = true` e una `OmniLight3D` nel gruppo `stealth_light`. Esito di `dotnet run --project tests/ThePaleStitch.Tests -- SceneSeparation`: **2 falliti** — `Game_scenes_draw_nothing` con «World/Cart/Probe (MeshInstance3D) belongs in the visual scene»; `Visual_scenes_have_no_gameplay` con i tre nodi di prova. Tolte le modifiche: 325 verdi.

**Scenari leggeri lanciati** (worktree, `--headless --fixed-fps 144`, dopo `--import`):

- `scenes_load`: 5/5, compreso il prologo con `Visual`.
- `prologue_reachability`: **385 m²** (atteso 382,5 ± 15), vicolo e cortile raggiungibili, sette punti irraggiungibili come prima.
- `prologue_is_wired_with_the_kit`: 9/9.

Nessuna riga `ERROR`/`WARNING` nei loro log. L'importazione del worktree nuovo ha dato solo gli errori noti dei font non ancora importati (come in `qualita-6v`). **Non** lanciati `verify` completo, `playability` né banchi (li fa `qualita`).

## Righe proposte per il Changelog

### Aggiunto
- Scena visiva del prologo (`levels/prologue/prologue_visual.tscn`), istanziata come `Visual`: mesh dei muri e delle case, aspetto delle superfici, fiamme delle torce e ambiente notturno stanno separati dalla scena di gioco, che tiene solo collider, luci di gioco, aree, marcatori e componenti (CR-014, M1.8).
- Test `SceneSeparationTests`: in ogni livello nessuna mesh o CSG nella scena di gioco e nessun collider, marcatore o luce di gioco nella scena visiva (CR-014, M1.8).
- Guida §26.11, ricetta «Spostare o aggiungere un muro» con le due scene; Architettura ADR-021 (M1.8).

### Modificato
- Il prologo è diviso in scena di gioco e scena visiva; il gioco non cambia (CR-014, M1.8).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **Partite di riferimento** non ancora confermate: le controlla il `verify` di `qualita`. Se cambiassero, la causa più probabile sarebbe l'ordine dei nodi della radice (sparito `Environment` dal primo posto) o il numero di oggetti creati; i corpi non sono stati toccati.
- **`ext_resource` di `Visual` senza `uid`**, come gli altri `ext_resource` della scena del prologo: evita l'avviso «invalid UID» se la cache degli uid non è ancora aggiornata. L'`uid` sta nell'intestazione di `prologue_visual.tscn` (scritto a mano, nessun `.uid` separato per le scene). Se il committente salva la scena nell'editor, Godot aggiungerà l'`uid` all'`ext_resource`: è normale.
- **Nomi nella scena visiva**: ho dato a ogni nodo visivo il nome del corpo, della zona o della torcia corrispondente, e cartelle `World`, `Surfaces`, `Torches` come nella scena di gioco (le fiamme si chiamano quindi `Torches/TorchAlley` ecc., sono `CSGBox3D`). Convenzione mia, non scritta nell'ordine; descritta in Guida §23.5.
- **Il test considera solo i tipi dichiarati**: un nodo con script che crea mesh a runtime (`NoiseRingSpawner`, `PointSetNode` nell'editor) non viene segnalato; una `GridMap` o un `SoftBody3D` non sono nella lista (non sono `CollisionObject3D`; da decidere con M3 se servono).
- **KitSmoke** (`dev/scenes/`) non è sotto `levels/` e quindi non è controllata; contiene mesh e collider insieme. Non toccata (fuori perimetro del passo).
- **Guida §26.7**: corretta anche la riga «Campana, rumore della serratura», che dal passo 6 indicava ancora il nodo `Prologue` (ora `Bell` e `MerchantDoor`).
