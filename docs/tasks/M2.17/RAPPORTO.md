# Rapporto M2.17 · Tetti che si leggono

| | |
|---|---|
| Stato | In verifica. Passi 1–3 già nella milestone (`e8f05b5`); **da unire** la casa del mercante (`ab4d45b`) e i documenti · A6 da misurare sul PC |
| Ordine | [ORDINE.md](ORDINE.md), revisione 1 e decisione sulla forma dei tetti (D-58) |
| Branch del rapporto | `task/m2.17-tetti-che-si-leggono` |
| Base | `ef07612`; milestone unita in `3b7071e` (S-12) e in `528b98a` (`b120ac0`, passi 1b e 1c di M2.14) e in `f0371df` |
| Inizio · fine | 26 dicembre 2026, 18:45 · 20:15 |
| Esito del verify | Verify completo **VERDE** su `f0371df` (Linux, cloud): 0 avvisi, 746 test, 119 scenari, 1.000 controlli, nessuna riga `ERROR` o `WARNING`. Eseguito a blocchi: §6 |

## 1. In breve

I tetti hanno una forma credibile: sommità in piombo sulle case e in assito su tettoia e fienile, falda di tegole che si fa più ripida verso il bordo, pietra sotto e graticcio sopra. Collider, numeri e partite non cambiano. I piedi del personaggio seguono la falda disegnata. La casa del mercante, vista dai tetti, ha la stessa veste. Resta da misurare sul PC il tempo di fotogramma (A6).

![Prima e dopo, G1–G3](immagini/insieme.jpg)

## 2. Branch uniti, nell'ordine

| # | Branch | Ultimo commit | Briefing | Merge nel task |
|---|---|---|---|---|
| 1 | `sub/m2.17/resa-grafica-1` | `d51d7d0` | [sub/resa-grafica-1.md](sub/resa-grafica-1.md) | `63b9bb7` |
| 2 | `sub/m2.17/resa-grafica-2` | `3b96b47` | [sub/resa-grafica-2.md](sub/resa-grafica-2.md) | `3e488c5` |
| 3 | `sub/m2.17/qualita-4` | `591bb91` | [sub/qualita-4.md](sub/qualita-4.md) | `ec8be4e` |
| 4 | `sub/m2.17/resa-grafica-5` | `ab4d45b` | [sub/resa-grafica-5.md](sub/resa-grafica-5.md) | `1380701` |

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; partite, `roofs_*` e tempi identici | **Verificato** | Verify completo verde. Partite, `roofs_*` e tempi confrontati con la milestone senza la veste (`35b4c82`): 355 righe di log su 355 uguali, stessi scenari nello stesso ordine |
| A2 | Prima e dopo nelle quattro rotazioni: falda, bordo e assi si distinguono | **Verificato** | [rotazioni.jpg](immagini/rotazioni.jpg), [dettagli.jpg](immagini/dettagli.jpg). Limite del lato lontano: §6 |
| A3 | La falda si riconosce in scala di grigi | **Verificato** | [rotazioni-grigio.jpg](immagini/rotazioni-grigio.jpg): riga di colmo chiara, metà dolce chiara, metà ripida scura |
| A4 | Nessun ingombro che inganni | **Verificato** | `roofs_dressing_matches_scenes`: piante e altezze dei collider, sporgenze di 5 cm al massimo, ogni `SlipEdge` disegnata come falda |
| A5 | I piedi non galleggiano né affondano oltre 5 cm | **Verificato** al centro del corpo | `roofs_feet_follow_the_tiles`: scarto massimo 4,6 cm su uno spigolo, 1,9 cm altrove. Con `--negative` fallisce (37–40 cm). Base del manichino: §6 |
| A6 | Al massimo +0,5 ms per fotogramma sul PC | **Non verificato** | Serve il PC: §9 |
| A7 | Ripartenza sotto 2 s | **Verificato** in tempo simulato | `roofs_restart_time`: 0,95 s da G0 e 1,38 s da G2, come prima. Il caricamento reale si vede solo sul PC |

![Quattro rotazioni, prima a sinistra e dopo a destra](immagini/rotazioni.jpg)

![In scala di grigi](immagini/rotazioni-grigio.jpg)

![Da vicino: piedi sulla falda, G0, G4 e G5](immagini/dettagli.jpg)

## 4. Numeri prima e dopo

| Misura | Prima | Dopo |
|---|---|---|
| Partite di riferimento | — | identiche |
| Veste dei tetti | scatole | 26.070 triangoli, 20 mesh, 213 kB, un materiale più i tre delle assi |
| Test unitari | 730 | 746 |

I numeri introdotti, tutti di sola resa, sono nel [briefing del passo 1](sub/resa-grafica-1.md).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `RoofMesher`, `RoofSlope`, `RoofKitGen`, `tools/kitgen/roofs` | Generatore: misura le scene, scrive mesh e scena |
| 2 | `rooftops_visual.tscn`, `rooftops_dressing_visual.tscn` | La veste montata; scatole grigie nascoste |
| 3 | `SlopeFooting` | Corpo disegnato e ombra d'atterraggio sulle tegole |
| A parte | `RoofKitGen`, `rooftops_visual.tscn` | La casa del mercante vestita, stesso ingombro ([immagini](immagini/casa-del-mercante.jpg)) |
| 4 | `RoofDressingScenarios`, `RoofDressingTests`; Guida §30.8 | Tre scenari, 16 casi di test, documentazione |

## 6. Deviazioni dall'ordine e limiti

- **Forma dei tetti**: quella decisa dal PM (D-58), non le lastre e i 0,38 m dell'ordine. Discesa 0,44 m.
- **Nome della scena**: `rooftops_dressing_visual.tscn`, concordato con il PM, perché `SceneSeparationTests` resti com'è.
- **Lato lontano dalla camera**: la metà ripida (40°) è nascosta dalla metà dolce, perché la camera guarda a 35°. Lì si vedono la riga di colmo e la metà dolce. Accettato dal PM.
- **`SlopeFooting` nel passo fisico**, non in `_Process`: corpo e ombra sono interpolati dalla fisica e il giocatore riscrive l'ombra a ogni passo; in `_Process` l'ombra salterebbe tra due quote. Lo scenario prova che il gioco non se ne accorge.
- **Base del manichino**: è un disco di 76 cm. Sulla falda il centro è a quota, ma il lato a monte entra nelle tegole e quello a valle resta sollevato, oltre i 5 cm.
- **Immagini**: scattate nella scena vera, con il giocatore nello stesso punto e allo stesso fotogramma prima e dopo, invece che con `--write-movie` su `roofs_reference`: così le quattro rotazioni mostrano lo stesso posto.
- **Ruoli**: nel cloud ha scritto e verificato la stessa sessione. Manca la revisione indipendente di `CLAUDE.md` §5.1.
- **Verify completo a blocchi**: per non tenere il PC condiviso oltre 10 minuti ho eseguito `tools/verify.sh` nei suoi passi, con gli scenari in 20 gruppi, tutti e 119, invece che in un solo processo. Un difetto che nasce solo dalla sequenza intera non si vedrebbe. Due scenari sono girati due volte, quindi i controlli distinti sono un po' meno di 1.000.
- **Ombra della luna**: la veste proietta la sua. Al bordo è più bassa di 0,44 m della scatola, quindi l'ombra sul suolo si accorcia un poco; i sensori leggono i collider e non cambiano.

## 7. Domande e blocchi

Nessuna aperta. `SlopeFooting` vale solo per il giocatore: un inseguitore di M2.14 sulle tegole sembrerebbe sospeso fino a 0,44 m. Il PM ha deciso di non estenderlo per ora, perché il loro percorso starà sulle sommità piane; si rivede dopo il passo 5 di M2.14.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nel briefing del passo 1.
- **Backlog**: CR-068 *In verifica* fino alla misura di A6.

## 9. Checklist sul PC

1. **A6, tempo di fotogramma.** Dalla radice, a 1920×1080:

   ```powershell
   & $env:GODOT --disable-vsync --resolution 1920x1080 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=roofs_frame_time --report=verify-report
   ```

   Misura nello stesso posto le scatole grigie e la veste, tre volte alternate. Il controllo passa se la differenza è al massimo 0,5 ms; i due tempi sono nella nota del rapporto.
2. Camminare e scivolare sulle tegole: i piedi restano sulla falda, l'ombra anche.
3. Saltare da un tetto all'altro: nessuno scatto in quota allo stacco e all'atterraggio.
4. Girare la camera: il bordo si riconosce da ogni lato; nessuno sfarfallio in movimento.

## 10. Tempi e costi

Una sola sessione cloud ha fatto tutti i ruoli: durata e token per agente non sono disponibili.
