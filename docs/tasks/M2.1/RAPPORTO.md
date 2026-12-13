# Rapporto M2.1 · Lookdev procedurale: tratteggio guidato dalla luce e primi moduli generati

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 12 dicembre 2026, revisioni 2, 3 e 4 approvate il 13 dicembre 2026 |
| Branch del rapporto | `sub/m2.1/team-leader` |
| Base | `task/m2.1-lookdev-procedurale` a `b9870ae` |
| Inizio · fine | 13 dicembre 2026, 18:05 · 19:35 UTC (Team Leader C, sessione cloud Linux, D-38) |
| Esito del verify | **VERIFY: GREEN** su `91158b8` (task integrato, passi 1–5) — 529 test unitari, 461 controlli negli scenari, 0 falliti; un solo avviso tollerato (Jolt, Godot #110724); durata 12 min 59 s su macchina condivisa |

## 1. In breve

C'è la scena di lookdev `dev/scenes/LookdevAlley.tscn`: un vicolo notturno con la luna, una torcia, una guardia con la lanterna, nebbia di zona, una casa fatta dei moduli generati con una candela dentro. Il tratteggio segue la **luce sommata che misura il `LightSensor`** (prova tecnica della revisione 3 → candidato (b), ADR-025). In più ci sono la sagoma del personaggio dietro i muri, il tetto che si scoperchia entrando e un generatore dei moduli visivi da seme. **Il gioco non cambia**: niente in `levels/`, `shared/actors|senses|player|level_kit`, `project.godot`, `dev/golden/`; le partite di riferimento sono identiche. Il committente deve **guardare lo stile sul PC** (§9) e decidere tre punti (§7).

## 2. Branch da unire, nell'ordine

Già uniti nel task dal Team Leader (D-29); punta del task dopo l'ultimo merge di codice: `91158b8`, poi il registro dei turni (`55902c2`, `f37b2be`).

| # | Branch | Ultimo commit | Briefing | Verifica (controllo rapido) |
|---|---|---|---|---|
| 1 | `sub/m2.1/team-leader-1` | `ee0a564` | [sub/team-leader-1.md](sub/team-leader-1.md) | GREEN (21 controlli, 1 min 22 s) |
| 2 | `sub/m2.1/resa-grafica-2` | `f98f7e5` | [sub/resa-grafica-2.md](sub/resa-grafica-2.md) | GREEN (21 controlli, 1 min 37 s) |
| 3 | `sub/m2.1/resa-grafica-3` | `8090726` | [sub/resa-grafica-3.md](sub/resa-grafica-3.md) | GREEN (21 controlli, 1 min 31 s) |
| 4 | `sub/m2.1/resa-grafica-4` | `4383c1a` | [sub/resa-grafica-4.md](sub/resa-grafica-4.md) | GREEN su `62c8743` (1 min 55 s); `4383c1a` (correzione delle viste di controllo) verificato insieme al passo 5 |
| 5 | `sub/m2.1/qualita-5` | `f5a738b` | [sub/qualita-5.md](sub/qualita-5.md) | GREEN con `--scenarios=lookdev,kitgen` (86 controlli, 1 min 34 s) |
| 6 | `sub/m2.1/team-leader` | questo rapporto | — | — |

Merge nel task: `9dac88b` (1), `d9f6165` (2), `7a7ed4a` (3), `1a05ba7` (4), `91158b8` (5). Nessun ordine di sincronizzazione per M2.1 in `STATO.md` (controllato all'inizio di ogni passo e prima di ogni merge).

**Nessuno strumento Agent nella sessione cloud.** I passi li ho eseguiti io, uno alla volta, nel ruolo indicato dall'ordine, ciascuno in un worktree suo (`/home/claude/wt/m2.1-<ruolo>-<passo>`), con la verifica in un worktree separato (`m2.1-qualita`). Il passo 3 è partito dopo il 2 e il 5 dopo il 4, non in parallelo: il 3 usa il materiale del 2 e lo stesso collegamento dei test, il 5 prova la scena del 4 (§6).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; partite del prologo identiche | **Verificato** (Linux) | `tools/verify.sh` su `91158b8`: GREEN, 529 test, 461 controlli; partite di riferimento del prologo, dei cortili e degli interni identiche seme per seme; anche ognuno dei 5 controlli rapidi. `verify.ps1` sul PC da fare |
| A2 | Tratteggio e sensore concordano in tutti i punti di misura | **Verificato senza finestra · Da verificare con la finestra sul PC** | `lookdev_hatch_follows_sensor`: in 20 punti, 140 punti del corpo, la luce che lo shader calcola dalle uniform coincide con il sensore (0 disaccordi, scarto massimo 0,043, 6 punti entro ±0,02 da un bordo); le tre fasce ci sono (luce 10, penombra 5, buio 5); con `--negative` 84 disaccordi. Test della funzione delle soglie: `HatchRulesTests`. **Lettura dei pixel** (revisione 3): `lookdev_hatch_pixels`, da lanciare con la finestra (§9) |
| A3 | Moduli sulla griglia 2 m / 3 m, sotto-griglia 0,5 m, ≤ 600 triangoli, collider propri; stesso seme stessa mesh | **Verificato** | `ModuleMeshTests` (26): scatola della mesh = `ModuleDef` = scena di collider per 50 semi; budget su 500 semi (peggiore ≤ 600; seme 1: 60–468); stesso seme stessa mesh; nodo visivo con il nome del corpo (Guida §23.5). Scenario `kitgen_meshes_match_definitions` (50 controlli): le mesh salvate sono quelle rigenerate. I collider sono quelli di M2.4, non toccati |
| A4 | Sagoma e tetto che si scoperchia funzionano nella scena | **Verificato (scenari) · Da playtest** | `lookdev_roof_lifts_inside` (6): il tetto svanisce in ≤ 0,4 s entrando e torna uscendo, i 4 collider restano, 4 copie «solo ombra», la luna non entra; `lookdev_silhouette_on_player` (4). Resa vista nel cloud su llvmpipe (immagini §9) |
| A5 | Tempi di resa della scena sul PC (obiettivo 144 fps nella scena leggera) | **Non verificato** (nel cloud non c'è GPU) | Scenario pronto: `lookdev_frame_time` (§9). Il numero lo porta il committente |
| A6 | Nessun programma o asset esterno | **Verificato** | Diff del task: solo C#, shader Godot, scene e risorse generate da codice; nessun pacchetto, nessuna immagine o modello importato. Le prove nel cloud usano `xvfb-run` e Mesa llvmpipe già installati nella macchina (nessun download) |

## 4. Numeri prima e dopo

| Misura | Prima (`b9870ae`) | Dopo (`91158b8`) |
|---|---|---|
| Banco, percorso di riferimento | 92 % (50 semi, registro di `STATO.md` §5, M1.8) | non rimisurato: nessun cambio di gioco |
| Partite di riferimento (10 semi per percorso) | — | **identiche** in ogni controllo rapido e nel verify completo |
| Test unitari | 482 | 529 (+47: `HatchRulesTests`, `ModuleMeshTests`, 5 casi R5 in `ArchitectureTests`) |
| Controlli negli scenari (verify completo) | — | 461 (+ 7 scenari M2.1, circa 70 controlli) |

Numeri nuovi: **nessun numero di gioco**. Numeri di resa e di generazione nei briefing dei passi 2–4 (tutti nei materiali o nel generatore, regolabili).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `.claude/agents/resa-grafica.md`, `dev/scenes/LookdevAlley.tscn` | Subagente della Resa dalla bozza §7; scena di lookdev in graybox, `Presence` spenta |
| 2 | `shared/render/` (`hatch.gdshader`, `hatch_screen.gdshader`, `finish.gdshader`, `EngravingLook.cs`, `rules/HatchRules.cs`, `rules/EngravingPalette.cs`), ADR-025, Guida §30 | Tratteggio dalla luce sommata: i materiali scrivono la luce del sensore, un passaggio a schermo la traduce in tre fasce con le soglie delle guardie; personaggio a tratto rado con contorno osso; nebbia di zona; finitura `canvas_item` |
| 3 | `shared/render/rules/ModuleMesher.cs`, `ModuleMeshes.cs`, `dev/kitgen/`, `tools/kitgen/`, `shared/render/modules/` | Generatore dei moduli visivi da seme; 14 mesh e 7 scene visive |
| 4 | `silhouette.gdshader`, `RoofReveal.cs`, casa nella scena | Sagoma dietro i muri; tetto che si scoperchia con collider e ombra conservati; contorni incisi |
| 5 | `dev/LookdevScenarios.cs`, blocco `// M2.1` di `dev/Scenarios.cs`, Guida §30.7 | 7 scenari |

## 6. Deviazioni dall'ordine

1. **Esecuzione senza subagenti** (nessuno strumento Agent nel cloud): passi eseguiti dal Team Leader nei ruoli dell'ordine, produzione e verifica in worktree separati. Nessuna durata o token per agente (§10).
2. **Gruppi A e B in sequenza**, non in parallelo: 3 dopo 2 (materiale e collegamento dei test in comune, si evitano due branch sugli stessi file), 5 dopo 4 (gli scenari provano la scena del 4).
3. **Scena del passo 1 già in graybox** invece che vuota; il passo 2 vi aggiunge il nodo `EngravingLook` e il passo 4 la casa (file del perimetro dei due passi).
4. **Generatore (scelta S3).** Il comando sta in `tools/kitgen/` (`kitgen.sh`, `kitgen.ps1`); il codice C# deve stare nel progetto Godot per usare `ArrayMesh` e `ResourceSaver`, quindi in `dev/kitgen/` (l'alternativa dell'ordine). Le mesh pure in `shared/render/rules/`.
5. **Fuori dall'elenco del perimetro, ma necessari:** `docs/tech/ARCHITECTURE.md` (riga ADR-025, chiesta dalla revisione 3), `tests/.../ArchitectureTests.cs` (modulo `shared/render` e regola R5: `Actors`, `Senses`, `Rules`, `Player`, `LevelKit` non usano `Render`), `tests/.../ThePaleStitch.Tests.csproj` (regole pure di `shared/render/rules` nei test), `docs/tasks/turni/m2.1.md`.
6. **Numero dell'ADR**: ho usato **ADR-025**; se M2.9 o M2.10 ne hanno preso lo stesso numero, il PM rinumera al merge.
7. **A2 con finestra nel cloud**: tentato con Mesa llvmpipe sotto `xvfb-run`, interrotto dopo 13 minuti di CPU per non occupare la macchina condivisa con gli altri Team Leader (registro dei turni). Resta da fare sul PC.

## 7. Domande e blocchi

Nessun blocco. Tre scelte di stile per il committente, da guardare nella scena:

| # | Domanda | Che cosa ho fatto | Alternative |
|---|---|---|---|
| Q1 | Il contorno del personaggio si spegne in luce piena (bibbia v0 §3) o resta sempre (ordine, R3: il contorno non porta informazione di luce)? | **Sempre acceso**, perché l'ordine prevale sulla proposta della bibbia | Spegnerlo sopra `LitAt`: darebbe al giocatore un indizio di luce sul personaggio |
| Q2 | Ombreggiatura di forma: oggi il tono dipende **solo** dalla luce del sensore, che non ha il termine N·L, quindi le facce di un muro hanno tutte lo stesso tono; le forme si leggono da ombre, contorni incisi e tratteggio | Nessuna ombreggiatura di forma | Aggiungere un leggero chiaroscuro per orientamento della faccia che non tocca le fasce (decisione di stile, poi un ritocco del passaggio a schermo) |
| Q3 | Soglia del buio: la bibbia scrive 0,10, il gioco ha `PerceptionRules.MinSalience` = **0,08** | Vale 0,08: l'ordine vuole le soglie lette dal gioco | Cambiare `MinSalience` sarebbe un cambio di gioco (fuori da questo task) |

Altre scelte prese nel perimetro e da confermare con lo stile: gli attori non proiettano ombre nella resa (il sensore non si ferma sui corpi); la palette proposta (16 voci, §30.3 della Guida); i toni regolati su llvmpipe.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nei briefing dei passi 1–5.
- **Backlog**: CR-039 (scena di lookdev) e CR-042 prima parte (generatore) *In verifica*; CR-001 prima parte (sagoma e tetti, nella sola scena di prova) *In verifica*, la parte nel prologo resta a M2.3. Voce nuova proposta: «Lettura dei pixel e tempi di resa della scena di lookdev sul PC» (verifica, alta, prima dell'approvazione dello stile).
- **Piano**: le scelte Q1–Q3 per la bibbia v1; per M2.3 il prologo può usare `EngravingLook` e `RoofReveal` così come sono (le «copie solo ombra» della revisione 1 di M2.3 sono già in `RoofReveal`).
- **Bibbia v1, proposta dello stile visto nella scena** (revisione 2, punto 5): palette di `EngravingPalette` (pietre `5a5650`→`2d2c29`, legni `5c4a36`→`2c231a`, osso `d9d2c0`, sangue `6e1414`, ottone `8a7444`, verde malato `6f8f4a`, luna `7f8ea3`, notte `1b1f26`/`0d0f12`, fiamma `e0a050`/`b8642a`); fasce del tratto: fitto sotto 0,08, medio sotto 0,30, nessuno da 0,30, con dissolvenza ±0,02; tratti stabili sul mondo ogni 0,18 m, larghi 1 px, doppi nel buio, radi del doppio sul personaggio; contorno osso 1 px; sagoma osso tratteggiata al 40 %; dissolvenza a punti di cucitura in 0,25 s; contorni incisi oltre 0,12 m di salto; nebbia di zona non volumetrica, mai più chiara della notte; grana fissa, vignettatura 0,22, viraggio freddo.
- **Toolchain**: nessuno strumento nuovo. Nota: nel cloud `xvfb-run` + Mesa llvmpipe (già nella macchina) permettono di aprire Godot con il renderer Compatibility per vedere la resa a titolo indicativo.

## 9. Checklist di playtest proposta (sul PC, Forward+)

1. **Aprire la scena**: `dev/scenes/LookdevAlley.tscn`, F6. Camminare (WASD, C per accovacciarsi, Shift per correre) nelle tre andature; F3 per il pannello con l'esposizione del sensore accanto.
2. **Fasce**: nel nodo `EngravingLook`, `Debug View` = `Bands` (anche dall'albero remoto mentre gira): bianco nessun tratto, grigio scuro medio, nero fitto. Il personaggio deve stare nel bianco quando il pannello F3 dice esposizione ≥ 0,30, nel nero sotto 0,08. Poi `Light` per la luce sommata.
3. **Stile da approvare**: il tratteggio che si infittisce nel buio e sparisce nella pozza della torcia e sotto la luna; il tono della notte (abbastanza buio? abbastanza leggibile?); i colori della palette; il contorno osso del personaggio (Q1); le facce dei muri tutte dello stesso tono (Q2); la nebbia nella metà ovest; la finitura (grana, vignettatura). I parametri si ritoccano nel materiale dello schermo (`dark_gain`, `lit_gain`, `tint_gain`, `stroke_spacing`, `stroke_width_px`, …).
4. **Tremolio**: fermarsi al bordo della pozza della torcia: le strisce devono «respirare», non accendersi e spegnersi.
5. **Sagoma**: passare a nord del muro `Cover` (al centro del vicolo): sul bordo del muro compare il contorno tratteggiato del personaggio. Giudicare se il 40 % basta.
6. **Tetto**: entrare dalla porta della casa a est: piano superiore e tetto svaniscono in un quarto di secondo; dentro è buio salvo la candela; uscendo tornano.
7. **Prima persona**: il tasto della visuale libera della `CameraRig`: lo spessore dei tratti e del contorno deve restare di 1 px.
8. **A2 con finestra** (revisione 3), dalla radice: `& $env:GODOT --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=lookdev_hatch_pixels --report=verify-report` → deve uscire PASS (pixel letti, disaccordi 0).
9. **A5**: `& $env:GODOT --disable-vsync --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=lookdev_frame_time --report=verify-report` → la nota con ms e fps va nel registro (obiettivo 144 fps).
10. **Moduli con un altro seme**: `powershell -ExecutionPolicy Bypass -File tools\kitgen\kitgen.ps1 -Seed 7` rigenera `shared/render/modules/` (poi `git checkout -- thepalestitch_project/shared/render/modules` per tornare al seme 1).
11. `powershell -ExecutionPolicy Bypass -File tools\verify.ps1` sul task.

Immagini dal cloud (Compatibility su llvmpipe, solo indicative: i toni su Forward+ saranno diversi):

| | |
|---|---|
| ![Vicolo](img/vicolo-look.jpg) Il vicolo: luna, torcia, tratto nel buio | ![Fasce](img/vicolo-fasce.jpg) La vista `Bands` (grigio medio della versione precedente alla correzione `4383c1a`) |
| ![Casa](img/casa-scoperchiata.jpg) Dentro la casa: tetto e piano superiore svaniti, la candela | ![Sagoma](img/sagoma-dietro-il-muro.jpg) Dietro il muro `Cover`: la sagoma sul bordo |
| ![Seme 1](img/moduli-seme-1.jpg) I sette moduli, seme 1 (versionati) | ![Seme 7](img/moduli-seme-7.jpg) Gli stessi con `kitgen --seed=7` |

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader (ruoli dell'ordine) | lettura, coordinamento, rapporto | — | ~25 min | dal comando `/cost` a fine sessione |
| ruolo `team-leader` | 1 | produzione | ~7 min | — (nessun Agent) |
| ruolo `resa-grafica` | 2, 3, 4 | produzione | ~40 min | — |
| ruolo `qualita` | 5 (scenari) | qualità | ~10 min + 13 min di prova llvmpipe interrotta | — |
| controlli rapidi | 1–5 | qualità | 8 min | — |
| verify completo | task integrato | qualità | 13 min | — |
| **Totale produzione** | | | ~47 min | |
| **Totale qualità** | | | ~44 min (~31 min senza la prova interrotta) | |
| **Quota qualità** | | | ~48 % (~40 % senza la prova interrotta) | obiettivo < 35 % |

La quota supera l'obiettivo per due motivi: il passo 5 è per intero un passo di qualità voluto dall'ordine (sette scenari) e la prova dei pixel con llvmpipe, interrotta, è costata 13 minuti; il verify completo è durato 13 minuti perché la macchina a 2 CPU era condivisa con altri due Team Leader.

Banchi completi eseguiti: nessuno (nessun cambio di gioco; il «prima» è la riga M1.8 del registro, `b800039`, 92 %).

Note: senza lo strumento Agent la separazione tra produzione e verifica è solo di worktree, non di persona; la revisione indipendente vera la fa il PM al merge. Per i prossimi ordini della Resa nel cloud conviene dire subito che la lettura dei pixel si fa solo sul PC.
