# Briefing M2.1 · passo 2 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.1/resa-grafica-2` |
| Base | `task/m2.1-lookdev-procedurale` dopo il passo 1 (`9dac88b`) |
| Passo dell'ordine | 2 · Shader di tratteggio guidato dalla luce, finitura a schermo, contorno del personaggio (con la prova tecnica della revisione 3) |
| Build e test | 0 avvisi · 503 test verdi (nel worktree) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.1-qualita` (esito nel rapporto) |

Eseguito dal Team Leader nel ruolo `resa-grafica` (nella sessione cloud non c'è lo strumento Agent): produzione in `/home/claude/wt/m2.1-resa-grafica-2`, verifica in un worktree separato.

## Che cosa ho fatto

**Prova tecnica (revisione 3, punto 1) → ADR-025, candidato (b).** Il candidato (a), soglie dentro `light()` con le luci tarate sulla curva del sensore, vede una luce alla volta: dove due penombre si sommano il sensore dice «luce» e lo schermo «penombra» (test `Candidate_a_disagrees_with_the_sensor_where_two_penumbras_overlap`, con due torce del prologo a 8 m). Il (b) concorda per costruzione: i materiali scrivono nel buffer la luce del sensore (curva `(1 − d/r)²`, pesi, pavimento d'ambiente; l'ombra dal motore) e un passaggio a schermo la traduce in tratto con le soglie di `PerceptionRules`, il personaggio escluso dal tratto fitto. Precisazione di D-23 ammessa da D-42.

| File | Modifica |
|---|---|
| `shared/render/rules/HatchRules.cs` | Nuovo, puro: fasce (`Level`), soglie lette da `PerceptionRules`, somma del sensore, candidato (a) per il confronto, curva delle lampade, codice di palette nel canale blu |
| `shared/render/rules/EngravingPalette.cs` | Nuovo, puro: palette della bibbia v0 (16 voci) e voce più vicina a un colore graybox |
| `shared/render/hatch.gdshader`, `hatch_world.tres`, `hatch_character.tres` | Materiale del mondo e del personaggio: scrive luce sommata, parte calda, codice; dissolvenza a punti di cucitura per il tetto (usata dal passo 4) |
| `shared/render/hatch_screen.gdshader` | Passaggio a schermo: tono, tratti stabili sul mondo larghi 1 px, dissolvenza ai bordi delle fasce, contorno osso del personaggio, nebbia di zona, vista di controllo (`Bands`, `Light`) |
| `shared/render/finish.gdshader` | Finitura `canvas_item`: grana fissa, vignettatura, viraggio |
| `shared/render/EngravingLook.cs` | Nodo che applica la resa a una scena e passa ogni frame le luci di gioco ai materiali, con i numeri letti dal `LightSensor` |
| `dev/scenes/LookdevAlley.tscn` | Nodo `EngravingLook` con una zona di nebbia sulla metà ovest del vicolo |
| `tests/.../HatchRulesTests.cs` | Nuovo (12 test) |
| `tests/.../ArchitectureTests.cs`, `ThePaleStitch.Tests.csproj` | Modulo `shared/render` → `ThePaleStitch.Render`; R5: `Actors`, `Senses`, `Rules`, `Player`, `LevelKit` non usano `Render`; regole pure di `shared/render/rules` compilate nei test |
| `docs/tech/TECHNICAL_GUIDE.md` §30, `docs/tech/ARCHITECTURE.md` ADR-025 | Nuova sezione «Resa» e ADR |

## Numeri introdotti o cambiati

Nessun numero di gioco. Numeri di resa (nel materiale dello schermo, regolabili): `EdgeBlend` 0,02 (dissolvenza ai bordi delle fasce e tolleranza di A2), `stroke_spacing` 0,18 m, `stroke_width_px` 1, `character_sparsity` 2, `outline_strength` 0,85, `dark_gain` 0,6, `lit_gain` 1,6, `tint_gain` 3,2, nebbia `fog_density` 0,35; finitura `grain` 0,035, `vignette` 0,22.

## Test e scenari

`HatchRulesTests`: soglie uguali a quelle delle guardie, fasce, monotonia, curva delle lampade uguale al sensore, (a) in disaccordo e (b) in accordo con il sensore, codice che sopravvive a un buffer a 8 bit, palette, `EngravingLook` che legge i numeri dal codice di gioco, regole pure. Prova di resa nel cloud con Compatibility su llvmpipe (`xvfb-run`): shader compilati senza errori, vista `Bands` coerente con le zone attese (luna, ombra dei muri, torcia).

## Righe proposte per il Changelog

### Aggiunto
- Tratteggio guidato dalla luce di gioco (M2.1, D-23, D-42, ADR-025): i materiali scrivono la luce che misura il `LightSensor`, un passaggio a schermo la traduce in tre fasce di tratto con le soglie delle guardie; personaggio a tratto rado con contorno osso; nebbia di zona; finitura con grana, vignettatura e viraggio (`shared/render/`).

## Dubbi, scelte lasciate aperte, rischi

- **Contorno del personaggio sempre acceso.** La bibbia v0 (§3) propone un contorno che «si spegne solo in luce piena»; l'ordine (R3) dice che il contorno non porta informazione di luce. Ho seguito l'ordine: contorno costante. Da confermare con lo stile.
- **Soglia del buio 0,08, non 0,10.** La bibbia scrive 0,10; il codice di gioco ha `MinSalience` = 0,08 e l'ordine vuole le soglie lette, non copiate: vale 0,08.
- **Gli attori non proiettano ombre** nella scena con la resa: il sensore non si ferma sui corpi degli attori, quindi un'ombra della guardia sul giocatore mentirebbe (R1).
- La taratura dei toni è fatta su llvmpipe: sul PC (Forward+) va guardata e, se serve, ritoccata nei parametri dello schermo.
