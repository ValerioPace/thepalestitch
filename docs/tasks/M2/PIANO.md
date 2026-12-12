# M2 · Il prologo completo — piano dei task

| | |
|---|---|
| Stato | **Bozza del PM**, 12 dicembre 2026, da approvare con le scelte del §6. M2 è *Pianificata* ([ciclo di vita](../../MILESTONES.md)): nessun branch finché M1 non è chiusa o mergiabile |
| Criterio di uscita (Roadmap §4) | Banco di giocabilità con un percorso di riferimento **per ogni sezione** (strada, interno D–E, trappola F, tetti G), ciascuna con almeno un percorso negligente; sorprese della sceneggiatura funzionanti |
| Fonti | [Design n. 2](../../design/02-resa-grafica-animazione-regia.md) §10.2 · [Design n. 3](../../design/03-bibbia-visiva.md) · [Design n. 4](../../design/04-prologo-interni.md) §4 (fette P1–P4) · [Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30) |
| Team Leader | Tre, come in D-30: **A** Gameplay (e Piattaforma), **B** Livelli e contenuti, **C** Resa |

All'apertura di M2 questo piano passa nel Piano §3 e gli ordini approvati diventano *In esecuzione*. Gli ordini si scrivono e si approvano adesso (pre-produzione, ciclo di vita §5); il PM li rivede prima di creare ogni task se un risultato di M1 è cambiato.

## 1. I task

| Task | Titolo | Corsia | TL | Voci | Tipo | Stima | Dipende da | Ordine |
|---|---|---|---|---|---|---|---|---|
| **M2.1** | Lookdev procedurale | Resa | C | CR-039, CR-042 (generatore), CR-001 (prova) | Partite identiche | 3 g | M1 chiusa | **Approvato**, revisione 2 proposta |
| **M2.2** | Regia di base: transizioni, prima persona in tre tempi, sequenze, cartello dell'incarico | Resa | C | CR-046 prima parte (fetta P4, sistemi) | Partite identiche | 3 g | M2.1 | **Bozza** completa |
| **M2.3** | Prologo vestito e interni visibili | Resa | C | CR-001, CR-042 prima parte, CR-040 prima parte, CR-049 | Partite identiche | 4 g | M2.1, M2.4 nella milestone | **Bozza** completa |
| **M2.4** | La casa del mercante in graybox (fetta P1, senza la trappola) | Livelli | B | Design n. 4 §2–§3 (D, E), CR-014 seconda parte | Livello nuovo con le sue partite | 4 g | M1 chiusa | Scheda (§2) |
| **M2.5** | La trappola (momento F) e il banco per sezioni | Gameplay | A | Design n. 4 §3 F, CR-034 (resto), banco per sezione | **Cambio di gameplay** (sezione nuova; strada identica) | 3 g | M2.4 nella milestone, M2.6 | Scheda (§2) |
| **M2.6** | Punti di controllo (D-12) | Piattaforma | A | CR-006 prima parte | Partite identiche | 2 g | M1 chiusa | Scheda (§2) |
| **M2.7** | Tetti e arrampicata (fetta P2) | Livelli (+ contratto Gameplay) | B | CR-050 | Livello esteso con le sue partite | 3 g | M2.4 | Scheda (§2) |
| **M2.8** | La serva che dorme (fetta P3) | Gameplay | A | Design n. 4 §3 D | **Cambio di gameplay** (interno D) | 2 g | M2.5 chiuso | Scheda (§2) |

Totale circa 24 giornate di lavoro, in tre corsie: **circa 9–10 giornate di calendario** se le corsie restano piene.

## 2. Schede dei task di Livelli, Gameplay e Piattaforma

Si scrivono per intero dopo l'approvazione di questo piano. Qui il contenuto e i contratti, perché le corsie non si pestino.

**M2.4 · Casa del mercante (B).** Pianta a due piani più sottotetto sulla griglia di D-24, nel prologo esistente: fondaco, cucina (senza serva), scala con i tre gradini consumati (`SurfaceZone` ×1,6 al centro, ×0,7 lungo il muro), corridoio, porta dello studio con il **buco della serratura** (prima persona d'osservazione), studio con scrittoio, registro (`{nickname}` in `strings.csv`, inglese e italiano), mercante seduto con la testa a blocco, camera con l'abbaino che chiude il prologo. Mappa di raggiungibilità del livello completo con le aree attese. **Dividendo:** il componente **`InteriorZone`** del kit (`Area3D` nella scena di gioco, eventi C# `Entered`/`Exited` con l'id dell'edificio e del piano), che M2.3 ascolta per scoperchiare tetti e piani; i marcatori del momento E (`Marker3D` della sedia, del registro, della testa). Il momento E si monta con il `ScriptedBeat` di M2.2 se è già nella milestone; altrimenti in graybox con la sola rotazione del blocco, e un ordine di sincronizzazione lo passa al `ScriptedBeat` dopo. Nella scena visiva del prologo B mette **solo blocchi grigi** (§6, S2).

**M2.5 · La trappola (A).** Campana a martello (`AmbientNoiseSource` con inviluppo continuo, già nel kit); due guardie che entrano dopo un tempo scritto (proposta 20 s, 30 s a *principiante*, numeri negli archetipi o nella difficoltà, G4), partono *in caccia* senza conoscere la posizione e si gridano tra loro con `AlertNetwork` (M1.7); lanterne che salgono dal vano della scala. Banco per sezioni: percorsi di riferimento e negligenti per interno D–E e trappola F. Cambia le partite **solo** delle sezioni nuove: la strada resta identica seme per seme.

**M2.6 · Punti di controllo (A, corsia Piattaforma).** Salvataggio JSON versionato in `user://saves/` limitato al prologo: due punti (ingresso nella casa, inizio di F), ripartenza dal punto in caso di cattura, nessun salvataggio libero (D-12). Il menu «Riprendi» resta di M6. Componente `Checkpoint` nel kit come dividendo per B; `project.godot` solo se serve un autoload, dichiarato nell'ordine.

**M2.7 · Tetti e arrampicata (B, contratto con A).** `ClimbPoint` nel kit (destinazione, durata, rumore `Impact`); azione «interagisci» del giocatore in `shared/player/` (una sola interfaccia, come `ILockpicker` in M1.8, arbitrata dal PM: nessun altro task tocca `PlayerController` nello stesso periodo); tetti con comignoli e colmo, guardia in strada che alza la lanterna, titolo del capitolo 1 all'ultimo comignolo (con una transizione di M2.2). Il Topo di Tetto più rapido e silenzioso: numeri nel profilo del mestiere, dichiarati.

**M2.8 · La serva (A).** Archetipo solo-dati «dormiente»: senza vista finché dorme, udito a soglia, due rumori prima del risveglio (tre a *principiante*), candela portata come luce di gioco, grido solo con il busto in luce (D-05). Cambio di gameplay dell'interno D: partite rigenerate solo lì.

## 3. Calendario delle corsie

```mermaid
gantt
    dateFormat  X
    axisFormat  g%s
    section Resa (C)
    M2.1 Lookdev               :r1, 0, 3
    M2.2 Regia di base         :r2, after r1, 3
    M2.3 Prologo vestito       :r3, after r2, 4
    section Livelli (B)
    M2.4 Casa del mercante     :l1, 0, 4
    M2.7 Tetti e arrampicata   :l2, after l1, 3
    section Gameplay e Piattaforma (A)
    M2.6 Punti di controllo    :g1, 0, 2
    M2.5 La trappola           :g2, after l1, 3
    M2.8 La serva              :g3, after g2, 2
```

Regole per questa milestone, oltre a quelle di D-30:

1. **Un cambio di partite alla volta.** Solo M2.5 e M2.8 le cambiano, in quest'ordine; mentre uno dei due è aperto il PM porta la milestone negli altri task dopo ogni merge.
2. **Prima il contratto.** `InteriorZone` (M2.4) entra nella milestone **prima** che M2.3 cominci il passo dei tetti; `ScriptedBeat` (M2.2) entra prima che M2.4 monti il momento E, oppure si usa il ripiego scritto sopra.
3. **Scena visiva del prologo:** fino al merge di M2.4 la scrive B con soli blocchi grigi; da M2.3 in poi è della corsia Resa (§6, S2).
4. **Moduli generati:** `shared/level_kit/modules/` nasce in M2.1 (Resa) e resta di Resa fino alla chiusura di M2.3; B li usa senza modificarli (§6, S3).
5. **Un solo PC:** i turni in `docs/tasks/turni/m2.<k>.md`, come in M1.

## 4. Il fronte grafico in M2: che cosa vedrà il committente

| Quando | Che cosa |
|---|---|
| Fine M2.1 | La scena di lookdev: tratteggio che segue la luce di gioco, personaggio leggibile, sagoma attraverso i muri, tetto che svanisce, moduli generati. **Qui si approva lo stile** e la bibbia passa alla v1 |
| Fine M2.2 | Cambi di scena con la cucitura e l'inchiostro; serratura con l'avvicinamento della camera e la vignettatura; il cartello dell'incarico all'avvio del prologo; una sequenza dimostrativa nella scena di lookdev |
| Fine M2.3 | Il prologo intero, strada e casa, nello stile approvato: moduli al posto dei blocchi, tetti e piani che si scoperchiano entrando, luci coerenti con il sensore (controllo nel `verify`), immagini di riferimento per la regressione visiva |

Che cosa **non** arriva in M2: modelli veri dei personaggi, scheletri e animazioni (M3), luce indiretta precalcolata (D-26, inizio M3), nebbia ed effetti oltre al lookdev (CR-047, M3).

## 5. Rischi

| Rischio | Effetto | Mitigazione |
|---|---|---|
| Lo stile della scena di lookdev non convince | M2.3 vestirebbe il prologo con uno stile da rifare | M2.3 parte solo dopo l'approvazione dello stile in M2.1; M2.2 nel frattempo non dipende dallo stile |
| La casa (M2.4) arriva tardi | M2.3 e M2.5 aspettano | M2.3 veste prima la strada (passi indipendenti dalla casa), poi gli interni |
| Tetti che svaniscono e collider | Il giocatore vede vie che non esistono o perde quelle vere | R6: i collider restano; scenario di raggiungibilità identico prima e dopo M2.3 |
| Tratteggio e sensore divergono nel prologo vestito | Il giocatore si sente tradito | CR-040 prima parte: controllo statico nel `verify` e sonde in M2.3 |
| Prestazioni nel prologo vestito | Scatti sul PC di riferimento | Budget di D-28 misurato in M2.3 (R8) |

## 6. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Ripartizione e ordine dei task (§1, §3) | **Sì**, otto task in tre corsie | Prima tutta la casa e la trappola, poi la resa |
| S2 | Proprietà della scena visiva del prologo | **B con blocchi grigi fino al merge di M2.4, poi Resa** | Resa da subito: B lavorerebbe senza vedere la casa |
| S3 | Moduli generati in `shared/level_kit/modules/` | **Di Resa fino alla chiusura di M2.3**, poi tornano a Livelli | Spostarli in `shared/render/modules/` (ma i collider dei moduli sono level design, R6) |
| S4 | Punti di controllo nella corsia Piattaforma eseguiti da A | **Sì**: niente quarto Team Leader (D-30) | Darli a B dopo M2.7 |
| S5 | Transizione alla prima persona (D-35, nell'ordine M2.2) | **Solo visiva**: la logica resta istantanea, partite identiche | Tempo di gioco fermo; oppure cambio di gameplay dichiarato in corsia A |
| S6 | Voce narrante del cartello (D-36, nell'ordine M2.2) | **Sottotitoli in M2** con il posto per l'audio; voce più avanti | Registrazione del committente già in M2 |
