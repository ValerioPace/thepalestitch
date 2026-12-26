# M2 · Il prologo completo — piano dei task

| | |
|---|---|
| Stato | **Approvato** dal committente il 12 dicembre 2026 con le scelte del §6 (S1 nell'alternativa: prima casa e trappola, poi la resa; S3 in parte). M2 è **aperta** dal 13 dicembre 2026 (`milestone/m2-prologo-completo`, da M1 mergiabile); i task partono con il loro ordine approvato (`docs/tasks/STATO.md` di M2) |
| Criterio di uscita (Roadmap §4) | Banco di giocabilità con un percorso di riferimento **per ogni sezione** (strada, interno D–E, trappola F, tetti G), ciascuna con almeno un percorso negligente; sorprese della sceneggiatura funzionanti |
| Fonti | [Design n. 2](../../design/02-resa-grafica-animazione-regia.md) §10.2 · [Design n. 3](../../design/03-bibbia-visiva.md) · [Design n. 4](../../design/04-prologo-interni.md) §4 (fette P1–P4) · [Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30) |
| Team Leader | Tre, come in D-30: **A** Gameplay (e Piattaforma), **B** Livelli e contenuti, **C** Resa |

All'apertura di M2 questo piano passa nel Piano §3 e gli ordini approvati diventano *In esecuzione*. Gli ordini si scrivono e si approvano adesso (pre-produzione, ciclo di vita §5); il PM li rivede prima di creare ogni task se un risultato di M1 è cambiato.

## 1. I task

| Task | Titolo | Corsia | TL | Voci | Tipo | Stima | Dipende da | Ordine |
|---|---|---|---|---|---|---|---|---|
| **M2.1** | Lookdev procedurale | Resa | C | CR-039, CR-042 (generatore), CR-001 (prova) | Partite identiche | 3½ g | M2.4 nella milestone (D-39) | **Approvato** con le revisioni 2 e 3 |
| **M2.2** | Regia di base: transizioni, prima persona in tre tempi, sequenze, cartello dell'incarico | Resa | C | CR-046 prima parte (fetta P4, sistemi) | Partite identiche | 3 g | M2.1 | **Bozza** completa |
| **M2.3** | Prologo vestito e interni visibili | Resa | C | CR-001, CR-042 prima parte, CR-040 prima parte, CR-049 | Partite identiche | 4 g | M2.2 (quindi M2.1 e M2.4) nella milestone | **Bozza** completa |
| **M2.4** | La casa del mercante in graybox (fetta P1, senza la trappola) | Livelli | B | Design n. 4 §2–§3 (D, E), CR-014 seconda parte | Livello nuovo con le sue partite | 4½ g | M1 mergiabile | **Approvato** il 13 dicembre 2026, *in esecuzione* |
| **M2.5** | La trappola (momento F) e il banco per sezioni | Gameplay | A | Design n. 4 §3 F, CR-034 (resto), banco per sezione | **Cambio di gameplay** (sezione nuova; strada identica) | 3 g | M2.4 nella milestone, M2.6 | Scheda (§2) |
| **M2.6** | Punti di controllo (D-12) | Piattaforma | A | CR-006 prima parte | Partite identiche | 1½ g | M1 mergiabile | **Approvato** il 13 dicembre 2026, *in esecuzione* |
| **M2.7** | Tetti e arrampicata (fetta P2) | Livelli (+ contratto Gameplay) | B | CR-050 | Livello esteso con le sue partite | 3 g | M2.4, M2.5 | Scheda (§2) |
| **M2.8** | La serva che dorme (fetta P3) | Gameplay | A | Design n. 4 §3 D | **Cambio di gameplay** (interno D) | 2 g | M2.5 chiuso | Scheda (§2) |
| **M2.9** | Sensi su più piani, `NoiseBus` senza raggi inutili, sotto-scene visive degli attori | Gameplay | A | D-43; rilievi G-1, G-2, C-3; CR-059 punti 1–2 | Partite identiche sulla strada; casa con la fascia verticale | 2 g | M2.6; prima di M2.5 | Da scrivere |
| **M2.10** | Suono minimo | Livelli | B | D-40; CR-007 prima parte | Partite identiche | 2 g | M2.4 | Da scrivere |

Totale circa 29 giornate di lavoro. Con D-39 (la resa parte appena la casa è nella milestone) **circa 14–15 giornate di calendario**: M2.9 e M2.10 stanno nei giorni in cui A e B sarebbero fermi, e il gameplay del prologo completo si gioca dopo circa 7 giornate. CR-002 (suono che gira gli angoli) passa a M4 (D-40).

> **Aggiornamento del 26 dicembre 2026 (D-47).** M2.7 è ridefinito: fuga dai tetti senza nemici, 4 g. Nuovi M2.14 (frecce, salute, arcieri, inseguitori, 3½ g), M2.15 (grondaia, Banchi delle Erbe, chiusino, 2 g), M2.16 (fogne, 2 g). Ordine: M2.7 con M2.8 in parallelo; dopo il playtest di M2.7, M2.14 e M2.15; poi M2.16. La scheda di M2.7 qui sotto è superata dal suo [ordine](../M2.7/ORDINE.md) e dal [Design n. 6 §8](../../design/06-fuga-dai-tetti.md).

## 2. Schede dei task di Livelli, Gameplay e Piattaforma

Si scrivono per intero dopo l'approvazione di questo piano. Qui il contenuto e i contratti, perché le corsie non si pestino.

**M2.4 · Casa del mercante (B).** Pianta a due piani più sottotetto sulla griglia di D-24, nel prologo esistente: fondaco, cucina (senza serva), scala con i tre gradini consumati (`SurfaceZone` ×1,6 al centro, ×0,7 lungo il muro), corridoio, porta dello studio con il **buco della serratura** (prima persona d'osservazione), studio con scrittoio, registro (`{nickname}` in `strings.csv`, inglese e italiano), mercante seduto con la testa a blocco, camera con l'abbaino che chiude il prologo. Mappa di raggiungibilità del livello completo con le aree attese. **Dividendo:** il componente **`InteriorZone`** del kit (`Area3D` nella scena di gioco, eventi C# `Entered`/`Exited` con l'id dell'edificio e del piano), che M2.3 ascolta per scoperchiare tetti e piani; i marcatori del momento E (`Marker3D` della sedia, del registro, della testa). Il momento E si monta in graybox con la sola rotazione del blocco della testa e la candela che si spegne (Design n. 4 §3 E), con il tempo delle guardie fermo; dopo M2.2 un piccolo passo della corsia Livelli lo porta sul `ScriptedBeat` (ordine di sincronizzazione). Nella scena visiva del prologo B mette **solo blocchi grigi** (§6, S2). Poiché la resa arriva dopo (S1), muri, solai e tetti della casa si dispongono **sulla griglia di D-24 con le misure dei moduli** (spessori, aperture di porte e finestre, piani da 3 m): in M2.3 si sostituisce solo la mesh visiva, senza toccare un collider.

**M2.5 · La trappola (A).** Campana a martello (`AmbientNoiseSource` con inviluppo continuo, già nel kit); due guardie che entrano dopo un tempo scritto (proposta 20 s, 30 s a *principiante*, numeri negli archetipi o nella difficoltà, G4), partono *in caccia* senza conoscere la posizione e si gridano tra loro con `AlertNetwork` (M1.7); lanterne che salgono dal vano della scala. Banco per sezioni: percorsi di riferimento e negligenti per interno D–E e trappola F. Cambia le partite **solo** delle sezioni nuove: la strada resta identica seme per seme.

**M2.6 · Punti di controllo (A, corsia Piattaforma).** **Passo 1 (D-37):** opzione `-Quick` di `tools/verify.ps1` e `tools/verify.sh` che esegue il controllo rapido di `CLAUDE.md` §5.1 (build, test, partite di riferimento, scenari passati per nome) ed esclude gli scenari lunghi d'attesa; opzione `--runs` documentata per il banco in due tempi. Poi: Salvataggio JSON versionato in `user://saves/` limitato al prologo: due punti (ingresso nella casa, inizio di F), ripartenza dal punto in caso di cattura, nessun salvataggio libero (D-12). Il menu «Riprendi» resta di M6. Componente `Checkpoint` nel kit come dividendo per B; `project.godot` solo se serve un autoload, dichiarato nell'ordine.

**M2.7 · Tetti e arrampicata (B, contratto con A).** `ClimbPoint` nel kit (destinazione, durata, rumore `Impact`); azione «interagisci» del giocatore in `shared/player/` (una sola interfaccia, come `ILockpicker` in M1.8, arbitrata dal PM: nessun altro task tocca `PlayerController` nello stesso periodo); tetti con comignoli e colmo, guardia in strada che alza la lanterna, titolo del capitolo 1 all'ultimo comignolo (con una transizione di M2.2). Il Topo di Tetto più rapido e silenzioso: numeri nel profilo del mestiere, dichiarati.

**M2.8 · La serva (A).** Archetipo solo-dati «dormiente»: senza vista finché dorme, udito a soglia, due rumori prima del risveglio (tre a *principiante*), candela portata come luce di gioco, grido solo con il busto in luce (D-05). Cambio di gameplay dell'interno D: partite rigenerate solo lì.

## 3. Calendario delle corsie

Due fasi (scelta S1 del committente): **prima il gameplay del prologo completo**, poi la resa. Il gameplay non aspetta mai la grafica.

```mermaid
gantt
    dateFormat  X
    axisFormat  g%s
    section Livelli (B)
    M2.4 Casa del mercante          :l1, 0, 4
    M2.10 Suono minimo              :l3, after l1, 2
    M2.7 Tetti e arrampicata        :l2, after l3, 3
    section Gameplay e Piattaforma (A)
    M2.6 Punti di controllo         :g1, 0, 2
    M2.9 Sensi su più piani         :g4, after g1, 2
    M2.5 La trappola                :g2, after l1, 3
    M2.8 La serva                   :g3, after g2, 2
    section Resa (C)
    M2.1 Lookdev                    :r1, after l1, 3.5
    M2.2 Regia di base              :r2, after r1, 3
    M2.3 Prologo vestito            :r3, after r2, 4
```

Regole per questa milestone, oltre a quelle di D-30:

1. **Fase 1 con due Team Leader (A e B), fino al merge di M2.4.** Il Team Leader C parte con M2.1 appena la casa è nella milestone (D-39, 13 dicembre 2026), mentre A fa la trappola; da lì i Team Leader sono tre, e il banco lo usa solo A.
2. **Un cambio di partite alla volta.** Solo M2.5 e M2.8 le cambiano, in quest'ordine; mentre uno dei due è aperto il PM porta la milestone negli altri task dopo ogni merge.
3. **Prima il contratto.** `InteriorZone` (M2.4) è già nella milestone quando parte la resa; il momento E passa al `ScriptedBeat` dopo M2.2.
4. **Scena visiva del prologo:** fino al merge di M2.4 la scrive B con soli blocchi grigi; poi è della corsia Resa (S2). M2.7 aggiunge i blocchi grigi dei tetti in un file proprio, `levels/prologue/roofs_graybox_visual.tscn`, istanziato nella scena visiva: Resa lo assorbe in M2.3.
5. **Moduli (S3, in parte):** la resa degli oggetti riutilizzati in più scene (mesh visive, materiali, varianti dei moduli) sta in **`shared/render/modules/`**, della corsia Resa; collider e definizioni dei moduli (dimensioni sulla griglia, porte, parti tagliabili) stanno in **`shared/level_kit/modules/`**, della corsia Livelli. Un modulo si cambia nella resa senza toccare il level design, e viceversa.
6. **Un solo PC:** i turni in `docs/tasks/turni/m2.<k>.md`, come in M1.

## 4. Il fronte grafico in M2: che cosa vedrà il committente

| Quando | Che cosa |
|---|---|
| Fine fase 1 (M2.4, M2.6, M2.5) | Il prologo giocabile dal vicolo all'abbaino in graybox: casa, momento E con la testa a blocco, trappola con le due guardie, punti di controllo. **Primo playtest del prologo completo** |
| Fine M2.1 | La scena di lookdev: tratteggio che segue la luce di gioco, personaggio leggibile, sagoma attraverso i muri, tetto che svanisce, moduli generati. **Qui si approva lo stile** e la bibbia passa alla v1 |
| Fine M2.2 | Cambi di scena con la cucitura e l'inchiostro; serratura con l'avvicinamento della camera e la vignettatura; il cartello dell'incarico all'avvio del prologo; una sequenza dimostrativa nella scena di lookdev |
| Fine M2.3 | Il prologo intero, strada e casa, nello stile approvato: moduli al posto dei blocchi, tetti e piani che si scoperchiano entrando, luci coerenti con il sensore (controllo nel `verify`), immagini di riferimento per la regressione visiva |

Che cosa **non** arriva in M2: modelli veri dei personaggi, scheletri e animazioni (M3), luce indiretta precalcolata (D-26, inizio M3), nebbia ed effetti oltre al lookdev (CR-047, M3).

## 5. Rischi

| Rischio | Effetto | Mitigazione |
|---|---|---|
| Lo stile della scena di lookdev non convince | M2.3 vestirebbe il prologo con uno stile da rifare | M2.3 parte solo dopo l'approvazione dello stile in M2.1; M2.2 nel frattempo non dipende dallo stile |
| La casa (M2.4) arriva tardi | Tutta M2 slitta (fase 1 sul percorso critico) | M2.6 in parallelo nella fase 1; M2.4 senza dipendenze dalla resa; il PM rivede M2.4 a ogni passo |
| La resa parte tardi | Il prologo resta in graybox più a lungo | Scelta voluta (S1); la bibbia v1 e la tavola di riferimento si preparano intanto, senza codice |
| Tetti che svaniscono e collider | Il giocatore vede vie che non esistono o perde quelle vere | R6: i collider restano; scenario di raggiungibilità identico prima e dopo M2.3 |
| Tratteggio e sensore divergono nel prologo vestito | Il giocatore si sente tradito | CR-040 prima parte: controllo statico nel `verify` e sonde in M2.3 |
| Prestazioni nel prologo vestito | Scatti sul PC di riferimento | Budget di D-28 misurato in M2.3 (R8) |

## 6. Scelte da approvare

| # | Scelta | Proposta del PM | Esito (committente, 12 dicembre 2026) |
|---|---|---|---|
| S1 | Ripartizione e ordine dei task (§1, §3) | Otto task in tre corsie, tutte subito | **Alternativa**: prima tutta la casa e la trappola, poi la resa; i risultati devono essere percepibili subito nel gameplay, che non si blocca per settimane in attesa della grafica. **Precisata il 13 dicembre (D-39):** la resa parte appena la casa è unita, mentre A fa la trappola |
| S2 | Proprietà della scena visiva del prologo | B con blocchi grigi fino al merge di M2.4, poi Resa | **Approvata** |
| S3 | Moduli generati in `shared/level_kit/modules/`, di Resa fino a M2.3 | | **Approvata in parte**: la resa degli oggetti riutilizzati in più scene in `shared/render/modules/` (Resa), per ridurre il rework sui componenti condivisi; collider e definizioni in `shared/level_kit/modules/` (Livelli) (§3, regola 5) |
| S4 | Punti di controllo nella corsia Piattaforma eseguiti da A | Sì, niente quarto Team Leader (D-30) | **Approvata** |
| S5 | Transizione alla prima persona (D-35) | Solo visiva: la logica resta istantanea, partite identiche | **Approvata** (D-35) |
| S6 | Voce narrante del cartello (D-36) | Sottotitoli in M2 con il posto per l'audio; voce più avanti | **Approvata** (D-36) |
