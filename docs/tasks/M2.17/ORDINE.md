# Ordine di lavoro M2.17 · Tetti che si leggono

| | |
|---|---|
| Stato | **Pronto**, 26 dicembre 2026. Richiesto dal committente dopo il playtest dei tetti (D-57); parte quando il committente avvia il Team Leader C |
| Milestone | M2 · Il prologo completo |
| Voci | CR-068 |
| Decisioni | D-57; D-53 (la grafica non peggiora il gameplay), D-56 (percorso intatto), D-55; ADR-021 |
| Branch | `task/m2.17-tetti-che-si-leggono` |
| Corsia | **Resa** · Team Leader C, in parallelo con M2.14 |
| Tipo | **Solo resa**: nessun collider, nessun numero, nessuna partita cambia |
| Stima | 1½ giornate |

> **Revisione 1, 26 dicembre 2026 (D-58), prevale sul resto dell'ordine.** I tetti devono avere senso per l'architettura medievale di base. Forma scelta dal PM su delega del committente:
> - **case e bottega (G1, G2, G3, G5):** sommità quasi piana in lastre di piombo con giunti rilevati e colmo appena accennato (≤ 4 cm); fascia di 0,8 m in tegole con **pendenza crescente**, circa 15° e poi circa 40° (discesa ≈ 0,44 m); cantonali continui; gronda in legno; pietra al piano terra, graticcio sopra, trave di banchina;
> - **tettoia e fienile (G0, G4):** tutto legno, assito o scandole;
> - **assi:** legno, tavole accostate con traversi; dove appoggiano, una piccola passatoia di legno;
> - collider e percorso invariati; i piedi seguono il profilo a due pendenze.

## 1. Obiettivo

Il committente: «gli spioventi dei tetti non si vedono geometricamente, li ho distinti soltanto dal colore». Oggi la fascia che fa scivolare è una striscia piatta di 3 cm. Deve sembrare quello che fa: **una falda di tegole in discesa verso il vuoto**. È un intervento semplice, che non anticipa il prologo definitivo (CR-066).

Riferimento: [riferimento.jpg](riferimento.jpg), sopra il gioco di oggi, sotto una prova del PM **nel gioco vero**. La prova è in [prova.py](prova.py): indica l'effetto, non il codice da consegnare.

## 2. Contenuto

| Elemento | Oggi | Dopo |
|---|---|---|
| Fascia delle tegole | Striscia piatta | Corsi di tegole inclinate, 0,38 m di discesa su 0,8 m, spigoli a 45° agli angoli |
| Parte calpestabile | Un piano unico | Lastre scure e tranquille, piane: il contrasto con le tegole deve restare netto |
| Bordo e muri | Scatola | Gronda in legno e graticcio semplice sulle quattro facciate |
| Comignoli, colombaia, argano, colmo | Scatole | Corsi di pietra; il colmo in tegole. **Stesso ingombro del collider**, cimasa al massimo +5 cm per lato |
| Assi | Tavole piatte in tinta unita | Tre o quattro tavole accostate; **le tre tinte restano distinguibili**: sana, marcia, cedevole |

Colori di partenza: quelli della prova. Nessuna luce nuova. Nessuna texture scaricata.

## 3. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Generatore | `resa-grafica` | In `dev/kitgen/`, sul modello di quello dei moduli: legge tetti e `Edges` da `rooftops_visual.tscn` e scrive le mesh, con seme fisso. **Solo file nuovi**, quindi può partire subito |
| 2 | Scena | `resa-grafica` | Mesh in una scena propria, `rooftops_dressing.tscn`, istanziata da `rooftops_visual.tscn`. **Dopo S-12** (§4) |
| 3 | Piedi sulla falda | `resa-grafica` | §5 |
| 4 | Verifica | `qualita` | §6 |

## 4. Convivenza con M2.14

- `rooftops.tscn`, `RooftopsLevel.cs`, `PlayerController.cs` e HUD sono di **M2.14**: qui non si toccano.
- M2.14 passo 1 sposta la colombaia anche in `rooftops_visual.tscn`. Il passo 2 di questo ordine aspetta che quel passo sia nella milestone: lo dirà l'ordine di sincronizzazione **S-12**. Poi il file è di M2.17.
- Il generatore legge le posizioni dalla scena: se la colombaia si sposta, basta rigenerare.

## 5. Piedi sulla falda

Il terreno di gioco resta piatto, perché renderlo inclinato cambierebbe salto e scivolata. Senza rimedio il personaggio galleggerebbe fino a 0,38 m sopra le tegole.

- Un componente **solo visivo** abbassa il corpo disegnato e l'ombra d'atterraggio fino all'altezza della falda, in proporzione alla distanza dal bordo, quando il personaggio è a terra. In aria l'abbassamento sfuma, senza scatti.
- Non tocca collider, velocità, sensori né punto di mira delle frecce.
- Se servisse modificare un file di M2.14, fermarsi e scriverlo nel rapporto.

## 6. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; partite, `roofs_*` e tempi identici a prima del task |
| A2 | Immagini del gioco vero prima e dopo, stessi istanti, nelle **quattro rotazioni** della camera: falda, bordo e assi si distinguono |
| A3 | Provata in scala di grigi, la falda si riconosce ancora: non basta il colore |
| A4 | Nessun ingombro visivo che inganni: ripari larghi quanto il loro collider, tetto calpestabile mai coperto |
| A5 | I piedi non galleggiano e non affondano oltre 5 cm, da fermo e camminando sulla falda |
| A6 | Tempo di fotogramma sul PC: aumento massimo 0,5 ms |
| A7 | Ripartenza ancora sotto 2 s |

Per le immagini: `--write-movie` di Godot con una finestra, sullo scenario `roofs_reference`.

**Difetti della prova da non ripetere:** gradini scuri dove appoggiano le assi, sfarfallio delle lastre in lontananza, buchi agli spigoli delle falde.

## 7. Quando fermarsi

Una partita che cambia; un riparo che non può restare nel suo ingombro; un file di M2.14 da toccare.

## 8. Consegna

Al PM (D-55), con le immagini di A2 nel rapporto.
