# Ordine di lavoro M2.13 · Muri a zoccolo negli interni

| | |
|---|---|
| Stato | **Approvato il 16 dicembre 2026** dal committente (scelta D-1 del rapporto M2.11: zoccolo a 0,3 m) |
| Milestone | M2 · Il prologo completo |
| Corsia · Team Leader | Resa · C |
| Branch | `task/m2.13-muri-a-zoccolo`, creato dal PM da `milestone/m2-prologo-completo` |
| Tipo | **Solo resa: partite identiche** seme per seme |
| Modalità | Sequenziale |
| Stima | ¼ di giornata |
| Voci | CR-001 (interni), D-01; segue M2.11 |

## 1. Perché

Con M2.11 (`7610e13`) entrando nella casa spariscono i piani superiori e le facciate rivolte alla camera scendono a 1 m, ma le stanze sono larghe 3–3,5 m e i muri **interni** alti 3 m coprono ancora cucina, studio e camera: pavimento nascosto alla camera in media 83 % (rapporto M2.11 §4). Il committente ha scelto: **tutti i muri del piano rivolti alla camera, esterni e interni, scendono a uno zoccolo di 0,3 m; quelli sul fondo restano alti e incorniciano la stanza.**

## 2. Che cosa si fa

**Passo 1** (`resa-grafica`, `sub/m2.13/resa-grafica-1`):
- `RoofReveal.Cut`: altezza del taglio da 1 m a **0,3 m** (`CutHeight` nei dati della scena), e i muri interni del piano (`KitchenWall*`, `StudyWall*`, `ChamberWall*`, `StairWall*` e gli altri muri interni del piano nella scena visiva) entrano nel taglio con lo stesso criterio «rivolto alla camera» già usato per le facciate; il taglio segue la rotazione della camera come oggi.
- I muri non rivolti alla camera restano alti; porte e stipiti nel tratto tagliato seguono il muro (la porta d'ingresso chiusa con il giocatore dentro: voce di M2.11 §8, risolverla qui se rientra nello stesso criterio).
- Collider, ombre (copie solo ombra) e sensore invariati (R1).

**Passo 2** (`qualita`, `sub/m2.13/qualita-2`):
- `prologue_facades_cut` aggiornato: pavimento nascosto per stanza prima (M2.11) e dopo; obiettivo indicativo sotto il 20 % in ogni stanza, riportato nel rapporto (non è un criterio di blocco se una stanza resta sopra per un arredo alto).
- Ombre invariate (sensore in tre punti, come A3 di M2.11), partite identiche, `--negative` rosso.

## 3. Perimetro

Si modificano: `shared/render/RoofReveal.cs`, `levels/prologue/prologue_visual.tscn` (solo nodi `RevealGround`/`RevealFirst` e dati del taglio), lo scenario e la Guida §26.16. Non si toccano: scena di gioco, `shared/level_kit/`, `shared/actors/`, `shared/player/`, `dev/golden/`, `project.godot`. In parallelo: M2.5 (A) sulla scena di gioco, M2.12 (D) sul PC su `shared/core/save/` e menu: file disgiunti.

## 4. Criteri

| # | Criterio | Prova |
|---|---|---|
| A1 | Partite identiche | controllo rapido e verify |
| A2 | Dentro un piano, ogni muro rivolto alla camera (esterno o interno) è a 0,3 m; gli altri restano alti; in strada la casa è intera | scenario |
| A3 | Pavimento nascosto per stanza riportato prima e dopo | scenario |
| A4 | Ombre e sensore invariati | scenario |

## 5. Consegna

Rapporto `docs/tasks/M2.13/RAPPORTO.md` su `sub/m2.13/team-leader`. Checklist sul PC: entrare, girare la camera di un quarto, salire la scala: si vede sempre la stanza in cui si è, la pianta si legge dagli zoccoli.

## Revisioni

| Data | Revisione | Approvata |
|---|---|---|
