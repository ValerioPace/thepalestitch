# Briefing M1.8 · passo 7v · qualita (verifica indipendente del passo 7)

| | |
|---|---|
| Branch | `sub/m1.8/qualita-7v` |
| Base | `sub/m1.8/kit-di-livello-7` · `ec3a868` (nata dal task `3da2eaf`) |
| Passo dell'ordine | 7 · verifica indipendente (S1, CR-014) |
| Build e test | 0 avvisi · 325 test verdi · 177 controlli degli scenari, 0 falliti |
| Verifica | **VERIFY: GREEN**, 12 dic 2026 **14:01:09–14:09:15** (8 min 6 s, con reimportazione del worktree nuovo) |

## Che cosa ho fatto

Nessuna modifica al codice. `verify` completo sulla punta `ec3a868`, revisione del diff `3da2eaf..ec3a868`, collaudo indipendente di `SceneSeparationTests`. Non ho scritto in `turni/` né in `PC.md`. Alla fine `git status` pulito (modifiche di prova tolte con `git checkout`).

## Esito per criterio

| Criterio | Esito | Prova |
|---|---|---|
| A1/A2 verify verde, partite identiche | **verificato** | VERIFY GREEN. «10 games identical» per `reference`, `careless_standing`, `careless_walking`, `careless_torch`. Nessuna riga `ERROR`/`WARNING` del motore in `scenarios.log` (le sole occorrenze della parola sono testi di controlli sul «warning» prima della svolta); nemmeno l'avviso Jolt è comparso. Gli `ERROR` di `import.log` sono i font non ancora importati alla prima apertura del worktree (come in `qualita-6v`), non contati dal verify |
| A3 raggiungibilità | **verificato** | `prologue_reachability`: **385 m²** (atteso 382,5 ± 15), vicolo e cortile raggiungibili, i sette «no way» (dietro le case, estremo ovest, spazio tra le case, lato ovest e est del cortile, dietro la casa del mercante, sud del parapetto) verdi, come al passo 1. La forma non è confrontata pixel per pixel (lo scenario controlla area e punti) |
| Diff dei `.tscn`: righe tolte | **verificato** | Dalla scena di gioco sono tolti esattamente 28 nodi (1 `WorldEnvironment`, 19 `MeshInstance3D` `Mesh`, 5 `Look` CSG, 3 `Flame` CSG) e 31 `sub_resource` orfani (1 `Environment`, 11 `StandardMaterial3D`, 19 `BoxMesh`). Righe aggiunte: solo l'`ext_resource` `visual` e il nodo `Visual`. Nessun corpo, `CollisionShape3D`, `Moon`, `OmniLight3D`/`TorchFlicker` o marcatore tolto o modificato. `Visual` è l'ultima riga del file. Nessun `.uid` toccato (la scena ha `uid` solo nell'intestazione, invariato). Scena visiva: 27 nodi mesh/CSG + `Environment` = 28 |
| Posizioni globali (campione 6 nodi) | **verificato** | `HouseWest` (−14,5; 2,5; −7) e `Cart` (−11; 0,6; 2,4): trasformazione del corpo originale identica nel nodo visivo (`World` originale è `NavigationRegion3D` senza trasformazione, `World` visivo `Node3D` idem). `Straw` Look: area (−12,5; 0; 1,6) + (0; 0,02; 0) = (−12,5; 0,02; 1,6), uguale; stessa `size` e materiale. `TorchAlley` e `TorchGate` `Flame`: posizione della torcia (−6,4; 2,7; −2,6) e (20,3; 2,3; −2,7) con la `Flame` originale a identità; `size`, `cast_shadow`, materiale uguali. `Environment`: stessa risorsa `night`, radice senza trasformazione |
| A6 `SceneSeparationTests` | **verificato** | Riletto: legge i `.tscn` sotto `levels/`, considera i nodi con `type` dichiarato, ha un test anti-vuoto. Collaudo mio: (a) `MeshInstance3D` `Probe` sotto `World/Cart` nella scena di gioco → `Game_scenes_draw_nothing` FALLISCE («World/Cart/Probe (MeshInstance3D) belongs in the visual scene»); (b) `StaticBody3D` `Probe` nella scena visiva → `Visual_scenes_have_no_gameplay` FALLISCE («World/Probe (StaticBody3D) belongs in the game scene»). Ripristinato con `git checkout`: 325 verdi |
| A10 architettura | **verificato** | `ArchitectureTests`: 24 passati, 0 falliti (compresi nei 325) |
| §5 perimetro | **verificato** | File cambiati: `prologue_visual.tscn` (nuovo), scena del prologo, `SceneSeparationTests.cs` (nuovo, in `tests/`: previsto dal passo), Guida §23/§26, Architettura §7.3/ADR-021, briefing. Nessun `.cs` di gioco, nulla in `dev/golden/`, `docs/design/`, governo |
| Documentazione | **verificato** (lettura del briefing e delle righe del diff, non riletta riga per riga) | Guida e Architettura aggiornate con le due scene; briefing del passo 7 completo, con righe del Changelog |

## Numeri

Test 325 (321 + 4 di `SceneSeparationTests`). Controlli degli scenari 177 (come in `qualita-6v`). Nessun numero di gioco cambiato.

## Note (nessun difetto)

- **Da playtest (non automatizzabile):** che il prologo si veda uguale (muri, superfici, fiamme, notte) con la scena visiva istanziata; gli scenari headless non disegnano.
- Il banco a 50 semi non è stato rilanciato (non richiesto): partite di riferimento identiche seme per seme su 10 semi per percorso.
- Limiti del test già dichiarati dal passo 7 (nodi con script che creano mesh a runtime, `GridMap`/`SoftBody3D` non elencati, `KitSmoke` fuori da `levels/`): condivisi, non sono difetti del passo.

## Righe proposte per il Changelog

### Aggiunto
-

### Modificato
-

### Corretto
-
