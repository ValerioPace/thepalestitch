# Ordine di lavoro M2.11 · Interni visibili in graybox

| | |
|---|---|
| Stato | **Approvato il 16 dicembre 2026** dal committente («dobbiamo rendere il gioco giocabile»), **S1 approvata** lo stesso giorno |
| Milestone | M2 · Il prologo completo |
| Corsia · Team Leader | Resa · C |
| Branch | `task/m2.11-interni-visibili`, creato dal PM da `milestone/m2-prologo-completo` |
| Tipo | **Solo resa: partite identiche** seme per seme (strada, cortile, interno) |
| Modalità | Sequenziale |
| Stima | ½ giornata |
| Voci | CR-001 (interni), D-01; anticipa il passo 5 di M2.3 (sagoma) e la parte «tetti e piani» del passo 4 di M2.3 sui blocchi grigi |

## 1. Perché

Nel playtest del 16 dicembre il committente, entrato nella casa del mercante (M2.4), non vede nulla: l'involucro grigio resta pieno e copre stanze e personaggio. `RoofReveal` e la sagoma esistono già (M2.1, `shared/render/`) ma sono collegati solo alla scena di prova `LookdevAlley`; nel prologo li avrebbe portati M2.3, che parte dopo l'approvazione dello stile. Senza questo task il prologo completo di M2.5 non si può giocare. Errore di pianificazione del PM: lo correggiamo subito, sui blocchi grigi così come sono.

## 2. Che cosa si fa

**Passo 1 · `RoofReveal` anche sui materiali grigi** (`resa-grafica`, branch `sub/m2.11/resa-grafica-1`).
- Oggi `RoofReveal` sfuma solo i materiali con il parametro d'istanza `fade` di `hatch.gdshader`; i blocchi del prologo usano `StandardMaterial3D`. Aggiungere che ogni `GeometryInstance3D` raccolto riceva anche `Transparency = Fade` (proprietà del nodo, vale per ogni materiale), mantenendo il parametro `fade` per i materiali del tratteggio. Le copie solo ombra restano: luna e luci non entrano in casa (R1).
- Test in `tests/` (regola pura o scenario) che un blocco con `StandardMaterial3D` arriva a `Transparency` 1 dentro la scatola e torna a 0 fuori.

**Passo 2 · Casa del prologo: piani che si scoperchiano e sagoma** (`resa-grafica`, `sub/m2.11/resa-grafica-2`, dal passo 1).
- In `levels/prologue/prologue_visual.tscn`, sotto `World/MerchantHouse`, due nodi `RoofReveal`:
  - `RevealGround`: scatola del piano terra (pianta della casa, quota 0–3 m), `Lifted` = `First`, `Attic`, `Roof`;
  - `RevealFirst`: scatola del primo piano (quota 3–6 m), `Lifted` = `Attic`, `Roof`.
  Le misure si leggono dalle `InteriorZone` della scena di gioco (sola lettura): la scatola copre le stanze del piano e **non** il marciapiede davanti alla porta, così in strada la casa resta intera.
- Sagoma del personaggio: nodo `SilhouetteApplier` (`shared/render/SilhouetteApplier.cs`, nuovo) nella scena visiva del prologo, che trova il personaggio con il gruppo `player` e assegna `silhouette.tres` come `material_overlay` alle sue mesh (come fa `EngravingLook` nella scena di prova, senza la finitura a schermo). È il passo 5 di M2.3 anticipato: M2.3 lo riusa e non lo riscrive.
- Scenario `prologue_house_reveal` (blocco `// M2.11` in `dev/Scenarios.cs`): il giocatore portato nel fondaco, sulla scala, nel corridoio e nella camera; controlla quali gruppi sono sfumati in ciascun punto e che in strada nulla lo sia; con `--negative` fallisce.

**Passo 3 · Facciate vicine alla camera (solo con S1 approvata)** (`resa-grafica`, `sub/m2.11/resa-grafica-3`).
- Con il tetto tolto, dalla camera isometrica i muri sud ed est alti 3 m coprono ancora una parte del pavimento della stanza. Se il committente approva S1: le facciate del piano in cui si trova il giocatore rivolte alla camera si **tagliano a 1 m** finché è dentro (stessa tecnica: copia solo ombra più `Transparency` sulla parte alta, oppure una mesh bassa al loro posto), collider intatti.
- Senza S1 il passo non si fa; il rapporto misura quanta parte del pavimento di ogni stanza resta coperta dalla camera (stima geometrica nello scenario).

## 3. Perimetro

Si modificano: `shared/render/RoofReveal.cs`, `shared/render/SilhouetteApplier.cs` (nuovo), `levels/prologue/prologue_visual.tscn` (solo nodi sotto `World/MerchantHouse` e il nodo `SilhouetteApplier`), `dev/Scenarios.cs` (blocco proprio), uno scenario in `dev/`, test, Guida §26 (ricetta «interni visibili»), Architettura (riga di `RoofReveal`).

Non si toccano: la scena di gioco `thepalestitch_prologue.tscn` (è in uso da M2.5, Team Leader A), `shared/level_kit/`, `shared/actors/`, `shared/player/`, `shared/senses/`, `dev/golden/`, `project.godot`. Nessun numero di gioco. R5: il gioco non dipende da `ThePaleStitch.Render` (`ArchitectureTests`).

Coordinamento: M2.5 può aggiungere un blocco grigio del pianerottolo in `prologue_visual.tscn` (revisione 1, passo 0, già unito nel suo task): righe diverse, conflitto risolto dal PM al merge. Se il pianerottolo arriva nella milestone prima, va sotto `World/MerchantHouse/First` e sparisce con il resto.

## 4. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | Partite di strada, cortile e interno identiche seme per seme | controllo rapido e verify |
| A2 | Entrando al piano terra spariscono primo piano, sottotetto e tetto in 0,25 s; salendo al primo piano spariscono sottotetto e tetto; uscendo in strada la casa torna intera | `prologue_house_reveal` |
| A3 | Ombre invariate: la luna non entra in casa quando il tetto sparisce | scenario (sensore di luce in tre punti della casa prima e dopo) |
| A4 | La sagoma del personaggio si vede dietro i muri della strada e della casa | scenario + checklist sul PC |
| A5 | `RoofReveal` funziona sia con il tratteggio (scena di prova invariata) sia con i materiali grigi | test e `lookdev_roof_lifts_inside` verde |
| A6 | Passo 3 solo con S1: pavimento della stanza visibile dalla camera | scenario o stima del rapporto |

## 5. Verifica

Controllo rapido per ogni passo (`tools/verify.sh --quick --scenarios=prologue_house_reveal,lookdev_roof_lifts_inside,house_`), verify completo una volta sul task integrato, partite non rigenerate. In cloud niente finestra: l'aspetto si guarda sul PC con la checklist.

## 6. Quando fermarsi

Partite cambiate; un file fuori perimetro (in particolare la scena di gioco); `RoofReveal` che per funzionare dovrebbe leggere il gioco (`InteriorZone` a runtime): si usa solo la scatola, le misure si copiano una volta; S1 non confermata al passo 3.

## 7. Consegna e checklist di playtest

Rapporto `docs/tasks/M2.11/RAPPORTO.md` su `sub/m2.11/team-leader`. Checklist sul PC: entrare dalla porta del mercante e vedere il fondaco; salire la scala e vedere il primo piano scoperto; guardare dal buco della serratura (prima persona invariata); uscire in strada e ritrovare la casa intera; la sagoma dietro i muri della strada e della casa; *Debug › Collisioni visibili*: i collider della parte sfumata restano.

## 8. Scelte

| # | Scelta | Proposta del PM |
|---|---|---|
| S1 | Tagliare a 1 m le facciate della stanza rivolte alla camera mentre il giocatore è dentro | **Sì**: senza, una parte di ogni stanza resta nascosta dalla camera isometrica; è la soluzione più comune nei giochi isometrici e non tocca il gioco |

## Revisioni

| Data | Revisione | Approvata |
|---|---|---|
| 16 dicembre 2026 | S1 approvata: il passo 3 si esegue (facciate della stanza rivolte alla camera tagliate a 1 m mentre il giocatore è dentro, collider intatti) | Committente, 16 dicembre 2026 |
