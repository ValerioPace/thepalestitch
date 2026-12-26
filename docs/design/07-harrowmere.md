# The Pale Stitch — Harrowmere: topologia e luoghi

Documento di design n. 7 del 26 dicembre 2026. **Approvato** dal committente il 26 dicembre 2026 (D-50). È la carta unica della città: ogni livello prende da qui posizione, nome e vicini di ogni edificio. Le voci sono nate come proposta del PM, salvo ciò che cita un documento approvato o un'idea del committente. Ricostruzione verosimile di un borgo della lana inglese, non di un luogo storico: le licenze sono nel §6.

> Il committente, 26 dicembre 2026: quartieri medievali credibili per dare senso alle aree, case localizzate con uniformità, continuità di esperienza tra una scena e l'altra.

## 1. Le regole che tengono insieme la città

1. **L'acqua scende.** L'abbazia è in alto, a nord-est; la palude e il fiume in basso, a sud-ovest. Strade, scoli e cattivi odori seguono la pendenza.
2. **Chi puzza sta a valle.** Macellai, candelai e conciatori lontano dall'abbazia e vicino all'acqua.
3. **I mestieri si cercano.** Il candelaio compra il sego dal macellaio, il drappiere la lana dal mercante: sono vicini perché si servono a vicenda.
4. **Un solo sistema di coordinate**, quello del prologo (metri; X verso est, Z verso sud). Una casa ha una sola posizione in tutto il gioco.
5. **Si costruisce solo ciò che si gioca.** Il resto esiste sulla carta e come sagoma all'orizzonte.

## 2. La città in breve

Harrowmere sorge dove il fiume **Harrow** si allarga in una palude, il *mere*. Vive di lana. Prima della peste contava circa duemila anime; nel 1352 una casa su tre è chiusa. Una strada in cresta, **Woolgate**, scende da est a ovest fino al mercato. A nord sale verso l'abbazia e la collina della forca; a sud cade verso il fosso e i poveri.

## 3. I quartieri

| Quartiere (EN · IT) | Dove | Chi ci vive | Nel gioco |
|---|---|---|---|
| **Woolgate · Via della Lana** | Centro-est, in cresta | Mercanti, drappieri, la locanda | Prologo: strada, casa, tetti |
| **Market Cross · Croce del Mercato** | Centro, subito a ovest di Woolgate | Banchi di giorno, nessuno di notte | Prologo: ultimi vicoli e chiusino; capitolo 1 |
| **Tallow Row · Vicolo del Sego** | A nord del mercato | Macellai, candelai | Prologo: bottega del candelaio |
| **Abbey Close · Recinto dell'Abbazia** | Nord-est, in alto, murato | Monaci e conversi | Campana del prologo; atto III |
| **Ditchside · Borgofosso** | A sud, sotto il parapetto di Woolgate | Poveri, usurai, taverne | Base del capitolo 1, atti I–II |
| **Eelwharf · Molo delle Anguille** | Sud-ovest, sul fiume | Barcaioli, magazzini | Incarico del libro dei pegni; sbocco delle fogne |
| **Gallows Hill · Colle della Forca** | Nord, fuori dal fosso | Nessuno | Video iniziale; sagoma dai tetti |
| **Plague Field · Campo dei Morti** | Nord-est, dietro l'abbazia | Le fosse, la cripta | Video iniziale; capitoli successivi |
| **The Steward's Manor · Villa dell'Intendente** | Sud-est, fuori dal fosso, tra i pascoli | L'intendente | Atto IV |

*Gate* nei borghi inglesi del nord indica spesso una strada, non una porta: da qui Woolgate.

**Dal prologo si vedono sempre** l'abbazia (est-nord-est, alle spalle di chi fugge) e la forca (nord): servono da bussola.

## 4. Woolgate, casa per casa

Le case della strada **esistono già** nel prologo. Qui ricevono un nome, e i tetti usano le stesse.

| Tratto | Blocco attuale | Che cos'è | Insegna | Che cosa offre al gioco |
|---|---|---|---|---|
| G0 | (nuovo, addossato alla casa) | **Tettoia delle balle** del mercante | — | Partenza protetta |
| — | `MerchantHouse` | **Casa del mercante di lana** | La Balla | Momenti D–F |
| G1 | `HouseEast` | **Bottega del drappiere e cappucciaio**: stoffe, veli, cuffie, cappucci | Il Cappuccio Azzurro | Riparo: l'argano per le stoffe |
| — | `LeanTo` | **Legnaia della locanda** | — | Il varco con le assi |
| G2 | `HouseMid`, la più alta | **Locanda degli Avventori** | Il Cervo Cieco | Comignoli di pietra sfalsati: zig-zag. Voci e luce da sotto |
| — | Vicolo | **Vicolo dello Stalliere** | — | Nascondiglio in strada, salto dall'alto |
| G3 | `HouseWest` | **Rigattiere**; nel retro, la gilda dei ladri | Il Guanto Appeso | Riparo: il colmo crollato |
| G4 | (nuovo) | **Granaio della Decima**, dell'abbazia | Una chiave dipinta | Riparo: la colombaia |
| G5 | (nuovo) | **Bottega del Candelaio** | Tre Candele | Grasso, grondaia |
| G7 | (nuovo) | **Banchi delle Erbe**: frutta e verdura, chiusi per la notte | La croce di pietra del mercato | Tavoli, ceste e tende: percorso spezzato |
| G8 | (nuovo) | **Chiusino del Canale dell'Abbazia** | — | Ingresso alle fogne |

**La gilda dei ladri non ha un'insegna.** Un'insegna pubblica porterebbe la ronda alla porta. Ha un segno: tre tacche sotto il guanto del rigattiere. **Le stesse tacche sono incise sui tetti**, dove i ladri le hanno lasciate per i compagni: indicano l'asse buona e il lato giusto. È la guida del giocatore, e appartiene al mondo invece che all'interfaccia.

**Il candelaio sa qualcosa.** Accanto al vaso di grasso pendono matasse di filo di lino imbiancato, da stoppino. Il registro del mercante parla di «filo di lino imbiancato» per l'abbazia. Nessuno lo commenta: chi è attento se ne ricorderà nel capitolo 1.

**Merci credibili nel 1352:** porri, cipolle, cavoli, rape, mele, pere, fave secche. Mai patate, pomodori, mais o zucche americane.

## 5. Sotto la città

Il **Canale dell'Abbazia** è un condotto di pietra che porta via le acque dei monaci. Scende da nord-est, passa sotto Woolgate e il mercato, sbuca al Molo delle Anguille.

- **Prologo (H):** dal chiusino del mercato verso valle, tratto breve e quieto. La corrente indica la direzione giusta.
- **Capitolo 1 (atto V):** dalla villa ci si immette più a sud in un ramo dello stesso canale e si arriva fino alla foce, con i cani. Chi ha giocato il prologo riconosce la pietra e il chiusino visto dal basso.

## 6. Licenze dichiarate

- Condotti percorribili a piedi sotto un intero borgo: esagerati. Grandi canali di scolo abbaziali sono esistiti; una rete cittadina no.
- Grondaia di piombo su una bottega: lusso raro. È avanzata dal cantiere dell'abbazia, e il candelaio non spiega come.
- Comignoli di pietra: solo alla locanda. Sulle altre case i ripari sono diversi, e così ogni tetto si riconosce.

## 7. Continuità tra le scene

Strada e tetti sono due file con **le stesse case negli stessi punti**: dai tetti si vede la via appena percorsa, con le torce dove erano. Un test (`HarrowmereMapTests`) legge entrambe le scene e confronta posizioni e misure: due case diverse nello stesso posto fanno fallire il `verify`.

**Perché non una scena in comune**, come diceva la bozza: ogni torcia ricava il suo tremolio dal proprio percorso nella scena, e la rete di navigazione si calcola dai corpi del livello. Spostare quei nodi rischierebbe di cambiare le partite della strada già accettate. Il test dà la stessa garanzia senza toccarla. La scena in comune si riprende quando nascono i livelli del capitolo 1.

## 8. Scelte approvate (26 dicembre 2026)

| # | Scelta | Esito |
|---|---|---|
| H1 | Quartieri e nomi del §3 | Come in tabella |
| H2 | Case e insegne del §4 | Come in tabella |
| H3 | Gilda dei ladri nascosta, con le tacche come guida | Sì |
| H4 | Filo da stoppino del candelaio come indizio | Sì |
