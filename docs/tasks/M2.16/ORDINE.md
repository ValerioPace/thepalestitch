# Ordine di lavoro M2.16 · Il Canale

| | |
|---|---|
| Stato | **Approvato**: via allo sviluppo del committente, 27 dicembre 2026, 22:50 |
| Milestone | M2 · Il prologo completo |
| Voci | CR-065 |
| Decisioni | D-60, D-61; D-09, D-47 (a terra non si salta), D-53, D-54, D-55, D-56, D-59; ADR-021, ADR-022, ADR-023 |
| Branch | `task/m2.16-il-canale` |
| Corsia | Livelli · Team Leader B, in parallelo con M2.8 (A) e M2.20 (C) |
| Tipo | Livello nuovo; strada, casa, trappola, tetti e mercato restano identici |
| Stima | 3 giornate |

Riferimento: [Design n. 9](../../design/09-fogne-e-fiume.md), §2–§4 e la pianta. In caso di contrasto prevale quest'ordine.

## 1. Obiettivo

Dal chiusino si scende nel canale dell'abbazia e si arriva alla paratoia. Un luogo stretto, bagnato, leggibile, dove l'acqua dice la strada e qualcuno ha teso dei fili.

## 2. La pianta

Scena nuova `levels/prologue/canal.tscn`, con `canal_visual.tscn` e `CanalLevel.cs`, sul modello dei tetti. Coordinate di Harrowmere, pavimento a y −4.

| Nodo | X · Z | Contenuto |
|---|---|---|
| H0 | −55 · −13 | Pozzo, grata, sezione `canal` |
| H1 | −66 · −4 | Bivio della Cucina: ramo da (−62; −20), **lische** |
| H2 | −74 · 8 | Bivio dell'Infermeria: ramo da (−46; 2) per (−58; 2), **bende**; nicchia del bastone; sezione `basin` |
| H3 | −84 · 14 | La vasca, 6 × 6 m |
| H4 | −94 · 22 | La paratoia, sezione `sluice` |

- Ramo della chiesa da (−46; −19) a H0, **cera**. Cunicoli dei tubi: H1 → (−80; −6) → (−86; 4) → H3; (−80; −6) → (−90; −10) cieco; H2 → (−62; 12) → (−60; 22) cieco.
- Canale largo 2,6 m: acqua 1,6 m, marciapiede 1 m, alternato di lato tra un nodo e l'altro. Cunicoli 1,2 m. Muri di gioco alti 2,2 m, chiusi ovunque; nella scena visiva zoccolo di 0,3 m, come nella casa.
- Ai tre bivi il segno inciso: **candela** a H0, **pesce** a H1, **benda** a H2. Servono al rebus di M2.19: leggibili, mai spiegati.
- Superfici: acqua ×1,5 (nuova voce, con chiave per l'HUD), marciapiede in pietra ×1.
- Luce: solo luna dalle grate, una ogni 8–10 m, e un fondo appena sufficiente a non perdere il personaggio.

## 3. I rischi

| Componente nuovo del kit | Comportamento | Numeri di partenza |
|---|---|---|
| **Filo teso** | Sul polpaccio di traverso al passaggio. In furtivo si scavalca; camminando o correndo suona. Evento `Rang` | 2: tra H1 e H2, tra H3 e H4 |
| **Ondata** | 3 s di rombo e acqua che sale, poi 2 s di spinta indietro. Chi è aggrappato a un anello (azione tenuta) non si muove e non si ferisce | Danno 25, spinta 5 m/s, un anello ogni 8 m circa |
| **Pozzo di fango** | Assi marce sull'acqua, marciapiede libero dall'altro lato. Dentro si resta fermi e si risale | Danno 30, 3 s; uno, tra H2 e H3 |
| **Grata con la ronda** | A tempi regolari passa una lanterna: chi è nel cono viene gridato | Ogni 14 s per 3 s; ritardo degli inseguitori −20 s, una volta per grata |

- Il primo filo libera un'ondata; il secondo un'ondata e, dopo S-14, il richiamo dei ratti.
- La spinta usa la deriva che il giocatore già accetta (`SetSlip`). **Non si tocca `PlayerController.cs`**, che è di M2.20.
- **Inseguitori:** due della ronda scendono dal chiusino dopo 60 s (90 a *principiante*, 45 a *difficile*), con il componente esistente. Se lo raggiungono, tentativo perso. Ripartendo da `basin` e `sluice` sono a 25 s.
- Nessuna trappola uccide da sola chi è sano.

## 4. Il filo della storia

Aprire il chiusino non chiude più il gioco: porta al Canale (`LeaveTo`), e il salvataggio resta. La **paratoia** per ora è una serratura normale del kit: aperta, mostra il finale provvisorio e torna al menu, come faceva il chiusino. M2.19 la sostituirà.

Testi in inglese e italiano, sobri: obiettivi («Segui l'acqua», «Apri la paratoia»), un solo suggerimento per l'anello alla prima ondata. Mai dire dove sono i fili.

## 5. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Pianta | `kit-di-livello` | Scena, sezioni, collegamento dal chiusino, mappa di raggiungibilità. **Immagini del gioco vero in ogni nodo e nelle quattro rotazioni**: è il rischio maggiore, si guarda per primo |
| 2 | Rischi | `kit-di-livello` | §3, regole pure con test |
| 3 | Inseguitori e paratoia | `kit-di-livello` | §3, §4 |
| 4 | Banco | `qualita` | §6 |
| 5 | Ratti e bastone | `kit-di-livello` | **Dopo S-14** (M2.20 nella milestone): 3 ratti a H1, bastone a H2, 5 ratti a H3. Fino ad allora solo i marcatori, con questi nomi: `Rats/H1_1…3`, `Rats/H3_1…5`, `StickNiche` |

## 6. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; partite esistenti identiche |
| A2 | Il giocatore si vede sempre, in tutti i nodi e le rotazioni |
| A3 | Il banco di riferimento (attento: scavalca, si aggrappa, evita le assi) riesce ≥ 80 % a 50 semi, per ogni mestiere |
| A4 | Chi corre dritto riesce ≤ 10 % a 200 semi; chi sta fermo 0 % |
| A5 | Nessun punto senza uscita; nessuna scorciatoia che eviti la vasca |
| A6 | Un'ondata si sente almeno 3 s prima e c'è sempre un anello raggiungibile in quel tempo |
| A7 | Ripartenza sotto 2 s; si riprende da ogni sezione dopo aver chiuso il gioco |

## 7. Delega e fermate

Per raggiungere A3 e A4 puoi cambiare i numeri del §3 fino al **±30 %** e spostare fili, anelli, assi e grate di **2 m**: ogni cambio nel rapporto, con prima e dopo. Fermati se non basta, o se serve toccare un file di M2.20 (§8).

## 8. File

Tuoi: `canal*`, `RooftopsLevel.cs` (solo il finale del chiusino), componenti nuovi in `shared/level_kit/`. Di M2.20: `PlayerController.cs`, `project.godot`, `shared/level_kit/melee/`, `shared/level_kit/rats/`, HUD. Condivisi, solo aggiunte in fondo al proprio blocco: `Scenarios.cs`, `strings.csv`, Guida, `trade_traits`.
