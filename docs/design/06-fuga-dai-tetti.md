# The Pale Stitch — Fuga dai tetti (momento G del prologo)

Documento di design n. 6 del 26 dicembre 2026. **Approvato** dal committente il 26 dicembre 2026 (D-47…D-52 nel [Piano §4](../PLAN.md)). Trasforma in progetto giocabile la traccia del committente del 26 dicembre 2026. Le voci **[proposta]** sono nate dal PM e ora sono decisioni; il §9 ne raccoglie l'esito. Sostituisce il momento G del [Design n. 4 §3](04-prologo-interni.md) e i criteri di CR-050.

> Traccia del committente: fuga molto rapida, percorso non lineare; assi tra le case con sezioni cedevoli, alcune non attraversabili; chi precipita viene ucciso dalle guardie che corrono lungo i perimetri; nascondigli obbligatori contro frecce a traiettoria parabolica; attendere il tiro, poi correre a zig-zag, svoltare a destra e poi a sinistra; trovare in fretta una grondaia, dopo aver recuperato del grasso vischioso nelle vicinanze, e calarsi con lentezza «furtivo × 1,5»; fermarsi, attendere una sola freccia mancata, fuggire sul lato ovest per un percorso non retto; arrivare al punto di controllo del tombino e forzarlo. Al cardiopalmo, poi «falsamente tranquilla» nelle fogne. Elementi nuovi: il salto e le tegole ai lati che fanno scivolare; troppo al bordo si cade e si ricomincia. Grafica, rendering e algoritmi non troppo complessi.

## 1. Che cosa cambia rispetto a ciò che era approvato

| Era | Diventa | Perché va deciso apertamente |
|---|---|---|
| «Niente cadute mortali», salti solo da punti segnati (Design n. 4 §3 G, CR-050) | Cadute mortali e salto vero | Il prologo resta il tutorial, senza frustrazione: servono pericoli leggibili e ripartenza quasi immediata (§6) |
| Farsi vedere è il rischio; busto in luce = allarme e game over (D-05) | Nei tetti sei già scoperto: si perde per caduta, frecce o cattura | Con D-05 attiva la sequenza finirebbe al primo sguardo. L'eccezione vale solo per G |
| Verso le case a nord, titolo all'ultimo comignolo | Verso ovest, fino al tombino; titolo dopo le fogne | Nasce un momento H (fogne) che M2 non prevedeva |
| M2.7 stimato 3 giornate di piano | Quattro task, 11½ giornate di piano (§8) | Frecce, inseguitori, salute, fatica, grondaia, vicoli e fogne sono lavoro nuovo |
| Nessuna salute, corsa senza limiti | Barra della salute e fatica (§4 bis) | Sono sistemi di tutto il gioco, non solo dei tetti |

> **Superato il 27 dicembre 2026 (D-60)** per il finale: niente taverna, si finisce in cella. Vedi [Design n. 9](09-fogne-e-fiume.md).

**Continuità con il capitolo 1.** La fuga riesce, l'arresto avviene tre notti dopo in taverna: nessuna contraddizione. Il finale del capitolo 1 è però già una fuga per le fogne. **[proposta]** Farne un richiamo: nel prologo un tratto breve e quasi vuoto del condotto di scolo dell'abbazia; nel capitolo 1 lo stesso condotto, con i cani, fino alla foce. In un borgo del 1352 il «tombino» è un chiusino di pietra con l'anello di ferro.

**Perché salta solo adesso.** Il protagonista ha sempre saputo saltare, correre a perdifiato e incassare un colpo: in strada non gli serviva ([Design n. 1 §1.1](01-prologo-video-schermate.md)). Ogni capacità si presenta nel momento in cui le circostanze la chiedono, con una riga di suggerimento e un primo uso facile, mai con uno «sblocco».

| Capacità | Quando si rivela | Perché non prima |
|---|---|---|
| Salto | G0, un metro di vuoto | In strada è rumore inutile |
| Fatica | Prima corsa lunga, su G1 | Finora bastavano tratti brevi |
| Salute | Prima freccia a segno | Finora essere visti era già la fine |
| Discesa con il grasso | G5–G6 | — |

## 2. Il percorso

**[proposta]** Le case a ovest del mercante sono quelle della strada iniziale: il giocatore scappa **sopra la via che ha appena attraversato in silenzio**, e salta il vicolo dove si era nascosto. Nomi e storia di ogni edificio nel [Design n. 7](07-harrowmere.md). Coordinate del prologo attuale, in metri; ovest = X che diminuisce, nord = Z che diminuisce. Le misure definitive le fissa il kit.

| Tratto | Pianta (X · Z) | Quota | Che cosa succede | Insegna |
|---|---|---|---|---|
| **G0 Tettoia** | 12…17 · −17…−12 | 4,4 | Uscita dall'abbaino; nessuna freccia per 3 s. Salto di 1 m verso G1. Un gatto fa crollare un'asse marcia davanti a te | Salto; le assi marce si riconoscono |
| **G1 Drappiere** | 5…15 · −11…−3 | 5 | Prima scarica: l'argano per le stoffe come riparo obbligatorio. Poi due assi verso G2 (varco di 2 m): a sud, più vicina, marcia; a nord solida | Riparo, attesa, corsa |
| **G2 Locanda degli Avventori** | −7…3 · −11…−3 | 6, con un cornicione di 0,6 m a est, aperto solo alle assi | Comignoli sfalsati: corsa **a zig-zag** tra due scariche. **Salto del vicolo**, 3 m, atterrando 1 m più in basso | La linea dritta uccide |
| **G3 Rigattiere** | −19…−10 · −11…−3 | 5 | Secondo riparo; tegole su tre lati. **Svolta a destra** (nord): salto di 4 m, solo di corsa | Bordo e rincorsa |
| **G4 Granaio della Decima** | −19…−14 · −22…−15 | 5 | Terzo riparo. **Svolta a sinistra** (ovest): asse cedevole lunga 7 m, regge solo di corsa e senza esitare | Non esitare |
| **G5 Bottega del Candelaio** | −35…−26 · −23…−15 | 5 | Vaso di grasso e pece a (−28; −21,5), grondaia a (−35; −17): circa 8 m tra i due | Cercare sotto pressione |
| **G6 Grondaia** | X = −35 | 5 → 0 | Discesa lenta di 4,7 s, scoperti | Il tempo che non passa |
| **G7 Banchi delle Erbe** | da (−35; −17) a (−55; −13) | 0 | Fermarsi all'angolo (−41; −17), **una** freccia si pianta davanti; poi sud, ovest, nord, ovest: circa 34 m | Leggere un tiro |
| **G8 Chiusino** | (−55; −13) | 0 | Punto di controllo, poi 3 s di azione tenuta per forzarlo | Ultimo nervo |

Durata prevista senza errori: 45–60 s. Le vie alternative sono quelle in tabella e nessun'altra. **Controllo delle scorciatoie** (26 dicembre): per ogni coppia di tetti la distanza è stata confrontata con la portata massima del salto di corsa, più gli aiuti e il raggio del personaggio. In avanti si passa solo dai varchi previsti. La prima stesura ne aveva di troppo: per questo il salto è sceso da 4,6 a 4,2 m/s, la locanda ha il cornicione e la bottega è più a ovest.

## 3. Movimento

I numeri sono stati provati il 26 dicembre con una simulazione che usa velocità, accelerazione (14 m/s²) e gravità del giocatore attuale. Sono valori di partenza: li conferma il banco.

**Salto: tasto dedicato (Spazio, approvato), fisico e non automatico.** Spinta 4,2 m/s, altezza 0,9 m.

| Andatura | In piano | 1 m più in basso |
|---|---|---|
| Furtivo | 1,4 m | 1,7 m |
| Al passo | 2,7 m | 3,4 m |
| Di corsa | 4,8 m | 5,9 m |

Il varco di 4 m chiede quindi la corsa; quello del vicolo perdona. Due aiuti invisibili: il salto vale fino a 0,12 s dopo il bordo e se premuto 0,12 s prima di toccare terra. Nella vista isometrica le distanze ingannano, perciò servono **un'ombra a terra sotto il personaggio** e un bordo d'arrivo ben marcato. Il salto è attivo **solo nella scena dei tetti**: nella strada aprirebbe scorciatoie e cambierebbe le partite di riferimento.

**Tegole ai bordi.** Fascia di 0,8 m, più chiara e sconnessa. Chi ci entra scivola verso fuori, da 0 a 3 m/s in un secondo. Correndo o camminando verso l'interno ci si salva se si reagisce entro circa 0,6 s; in furtivo entro 0,2 s, cioè quasi mai. Una tegola che cade avvisa subito.

**Assi.**

| Tipo | Come si riconosce | Che cosa fa |
|---|---|---|
| Solida | Larga, chiodata, piatta | Regge |
| Cedevole | Incurvata, polvere che cade | Regge 1,5 s dal primo passo, poi crolla: di corsa si passa in 1,25 s, al passo no |
| Marcia | Spezzata, scura, chiodi mancanti | Cede al primo passo |

Disposizione **fissa**, mai casuale: si muore per un errore, non per un dado (principio 4).

**Grondaia e grasso.** «Furtivo × 1,5» letto come 1,6 ÷ 1,5 = **1,07 m/s**, cioè 4,7 s per 5 m. Senza grasso l'azione è rifiutata («Il piombo è bagnato: scivoleresti»): si perde tempo, non la vita. Il grasso si raccoglie con un tocco e si consuma nella discesa. Durante la discesa il tiro è scritto: frecce che si piantano accanto, nessuna colpisce chi non si ferma.

## 3 bis. Il mestiere si sente (D-54)

Tutti riescono a fuggire dai tetti. Il Topo di Tetto è un po' avvantaggiato, non al sicuro; gli altri ci arrivano con più fatica e ingegno (committente, 26 dicembre 2026). **Ogni mestiere ha il suo momento**, non solo il Topo:

| Mestiere | Il suo modo | Che cosa cambia | Dove si nota |
|---|---|---|---|
| **Topo di Tetto** | Legge le tegole con i piedi | Scivola meno, atterra più piano, salta con meno fatica (5 invece di 8) e sui tetti riprende fiato prima (18/s invece di 14) (D-59, M2.18) | G0–G5 |
| **Tagliaborse** | Passo leggero, dita svelte | L'asse cedevole regge 1,8 s invece di 1,5: può esitare un attimo. Raccoglie il grasso al volo | G4–G5 |
| **Strangolatore** | Stringe i denti, usa le braccia | La freccia lo fa barcollare la metà. Forza prima il chiusino | G7–G8 |
| **Avvelenatore** | Conosce il corpo e gli intrugli | La prima volta che resta senza fiato ne trova dell'altro (40 su 95). Usa meno grasso: scende un poco più svelto | G2–G6 |

**Che cosa non cambia mai:** lunghezza del salto, velocità, percorso. Un vantaggio lì aprirebbe scorciatoie.

**Misura di «un pochino».** Ogni mestiere rispetta D-09 (riferimento ≥ 80 %). Il Topo di Tetto riesce più spesso degli altri, ma con uno scarto massimo di 10 punti sul mestiere peggiore. Si misura in M2.14, con le frecce. I primi numeri sono provati in simulazione; quelli di freccia, grondaia e chiusino si fissano negli ordini M2.14 e M2.15.

## 4. Le frecce

> **Come è fatto davvero (M2.14, 26 dicembre 2026).** Quattro arcieri, uno per tetto da G1 a G4, anche dietro le case; mai due insieme. Prima freccia da 2 s, ricarica 2,5 s (3,5 a *principiante*), la corda parte quando il giocatore prende la via del tetto e la freccia non parte mentre è in volo. Gli inseguitori deviano verso chi vedono sullo stesso tetto. **Da rivedere:** il vantaggio del Topo di Tetto (D-54) non si misura ancora: 96 % contro 98 % degli altri.

Traiettoria parabolica calcolata dal tempo di volo, senza motore fisico: v₀ = (bersaglio − arco − ½·g·T²) ÷ T, con g vettore di gravità. Con T = 1,0 s, da 14 m di distanza e 5,5 m più in basso, la freccia parte a 17 m/s con un angolo di 37°.

| Tiro | Dove mira | Come si evita |
|---|---|---|
| **D'anticipo** | Dove sarai tra T secondi se non cambi strada | Cambiando direzione |
| **Di scarica** | Una zona fissa, a tempo | Dietro il riparo; poi 3 s per correre |
| **Di sbarramento** (una volta, in G7) | L'uscita dell'angolo | Fermandosi prima; poi 3,5 s |

Prova del tiro d'anticipo, 4.000 tiri simulati per caso, raggio di colpo 0,45 m, imprecisione 0,15 m:

| Come ti muovi | Colpito |
|---|---|
| Dritto, di corsa o al passo | 99 % |
| Fermo allo scoperto | 99 % |
| Zig-zag, cambio ogni 0,5 s | 11–12 % |
| Zig-zag, cambio ogni 0,7–0,9 s | 4–8 % |

La regola del committente nasce quindi dalla formula, senza trucchi. La simulazione riguarda un tiro alla volta e un terreno vuoto; il livello vero lo misura il banco.

**Conta cambiare direzione, non correre.** Stessa prova, zig-zag a 45°, percentuale di colpi a segno:

| Andatura | Guardia lontana (volo 1,0 s) | Guardia vicina, ai lati della strada (volo 0,6 s) |
|---|---|---|
| Di corsa | 5–11 % | 8–14 % |
| Al passo | 6–12 % | 12–28 % |
| Furtivo | 7–11 % | 21–51 % |

I valori peggiori sono di chi cambia direzione troppo di rado. Il passo svelto e regolare protegge quasi quanto la corsa **e fa riprendere fiato**: è la scelta che il committente voleva. Il prezzo è che gli inseguitori (4 m/s) guadagnano terreno su chi cammina (3,2 m/s).

**Schemi di tiro.** Ogni tratto ha il suo spartito in un file di dati: chi tira, quando, con quale tempo di volo, su quale zona. Gli stessi schemi si ripetono, con piccole variazioni dal seme e il volo più breve quando le guardie sono vicine. Il giocatore impara il ritmo.

**Leggibilità.** Corda che si tende 0,5 s prima, segno a terra nel punto d'arrivo, scia chiara. La prima freccia ferisce e fa barcollare per mezzo secondo, che vicino al bordo può bastare a cadere; la seconda uccide (committente). **[proposta]** A *principiante* uccide la terza.

**La furtività resta [proposta].** Nell'ombra di un riparo gli arcieri tirano all'ultimo punto in cui ti hanno visto. Luce e ombra continuano a contare anche in corsa.

**Riuso delle frecce (object pooling), misurato.** Prova in Godot 4.7.2 senza finestra, nel cloud, 3.600 passi per caso, due ripetizioni; frecce vive per 7 s:

| Frecce al secondo | Crea e distruggi: media · picco | Riuso di nodi: media · picco | Memoria creata per passo |
|---|---|---|---|
| 10 | 0,017 ms · 0,11 ms | 0,014 ms · 0,06 ms | 83 byte contro 0 |
| 40 | 0,038 ms · 3,5 ms | 0,032 ms · 2,2 ms | 327 byte contro 0 |
| 300 | 0,42 ms · 6,2 ms | 0,24 ms · 1,1 ms | 2.207 byte contro 0 |

Lettura onesta: alle quantità della fuga (10–40 al secondo) la media è trascurabile in entrambi i casi, e nessuna prova ha fatto partire il GC. I picchi isolati si vedono in entrambe le tecniche: a 40 al secondo la differenza non è conclusiva. Il riuso conviene comunque, perché non crea memoria, regge meglio lo stress e il numero massimo è noto. È stata provata anche la terza via, frecce come dati con un solo nodo grafico, scritta in modo semplice: più lenta qui.

**Proposta:** un insieme fisso di frecce, creato con la scena e preso in ordine. La parabola resta una formula: ricopiare traiettorie già calcolate non farebbe risparmiare nulla di misurabile. La certificazione di CR-059 si completa sul PC di riferimento in M2.14: la prova nel cloud non comprende disegno né collisioni.

## 4 bis. Salute e fatica

**Salute.** 100 punti; una freccia ne toglie 60 (40 a *principiante*). Non si rigenera durante la fuga. A ogni ripartenza da un punto di controllo è piena. In strada resta com'è oggi: essere riconosciuti è già la fine. Nel capitolo 1 lo stesso sistema servirà a lame e cani.

**Fatica.** 100 punti.

| Azione | Effetto |
|---|---|
| Corsa | −14 al secondo: circa 7 s di fila |
| Salto | −8 |
| Passo | +5 al secondo |
| Furtivo, fermo, dietro un riparo | +14 al secondo |
| A zero | Senza fiato: niente corsa fino a 30, salto corto, respiro che si sente |

Provata sul percorso del §2: **chi corre sempre resta senza fiato dopo 6 s, proprio al salto del vicolo**, e di nuovo alla bottega. Chi usa i tre ripari arriva alla fine senza mai cedere, ma quasi a zero alla grondaia; qualche tratto al passo dà respiro. Un respiro affannoso avvisa sotto 30.

**Nerbo conta, finalmente.** Oggi l'abilità non ha effetto. **[proposta]** Fatica massima = 85 + 5 × Nerbo: 95 per il Tagliaborse, 105 per il Topo di Tetto.

**Valida in tutto il gioco [proposta].** Il protagonista è lo stesso uomo dall'inizio, quindi la regola esiste sempre e si mostra quando pesa. Ha effetto solo a zero: in strada chi corre a tratti non se ne accorge. Se le partite di riferimento della strada cambiano, ci si ferma e si decide.

**A schermo.** Due fili cuciti, non due barre da gioco d'azione: la salute è una cucitura che si strappa, la fatica un filo che si assottiglia. Compaiono solo quando non sono pieni.

## 5. Chi insegue

- **Due guardie con lanterna sui tetti**: partono dall'abbaino 12 s dopo di te (16 s a *principiante*), seguono un percorso scritto a 4 m/s. Se ti raggiungono, sei preso. Niente navigazione né nuovi stati dell'IA.
- **Guardie in strada**: corrono lungo i perimetri su percorsi scritti; sono loro a raggiungere chi cade.
- **Tre arcieri** in posizioni fisse; ognuno copre un tratto, mai più di due attivi insieme.
- **[proposta] Suono**: campana a martello, grida che si avvicinano. Appena il chiusino si richiude, tutto si spegne di colpo: resta l'acqua.

## 6. Morte e ripartenza

| Punto | Quando |
|---|---|
| `roofs` | Uscita dall'abbaino |
| `gutter` | Ai piedi della grondaia |
| `drain` | Al chiusino (richiesto dal committente), con gli inseguitori a 8 s |

- La caduta si vede per meno di un secondo; il colpo delle guardie avviene **fuori campo**.
- Oggi la ripartenza aspetta 4 s oltre al caricamento. In una sequenza che si impara riprovando è troppo: obiettivo **meno di 2 s** dalla morte al controllo.
- Chi arriva a `drain` riparte sempre con il tempo di forzare: mai un punto di controllo senza uscita.

## 7. Scelte tecniche

1. **File separato, stessa città.** `levels/prologue/rooftops.tscn` si raggiunge dall'abbaino con `SceneRouter` e ha le stesse case e le stesse torce della strada, negli stessi punti, garantite da un test ([Design n. 7 §7](07-harrowmere.md)). Assi e tetti nuovi nella scena attuale getterebbero ombra lunare sulla strada e cambierebbero mesh di navigazione, luce di gioco e partite. Separata, la strada resta identica e i tetti si sviluppano in parallelo.
2. **Contratti nuovi del kit**: `JumpAbility` del giocatore (spenta per difetto), `SlipEdge`, `BreakablePlank`, `FallZone`, `SlideDescent`, `PickupItem`. Riusabili nel capitolo 1.
3. **Frecce come dati**, con la formula pura in `shared/rules/` e i suoi test; insieme fisso di frecce riusate (§4), avanzate nel passo fisico, casualità solo dal seme (G8).
4. **Il chiusino** riusa `LockInteraction` a tempo fisso, come l'imposta.
5. **Salvataggio**: alla fine di una scena il suo salvataggio si cancella. La scena dei tetti deve dichiarare `roofs` appena caricata, altrimenti «Riprendi» resterebbe vuoto.
6. **Grafica**: blocchi grigi, colore diverso per tegole e assi. Niente shader nuovi.

## 8. Pianificazione

Giornate nella stessa unità del [piano di M2](../tasks/M2/PIANO.md).

| Ordine | Task | Corsia | Stima | Dipende da | Alla fine si gioca |
|---|---|---|---|---|---|
| 1 | **M2.7** Tetti: scena, salto, tegole, assi, caduta, fatica, ripartenza rapida (G0–G5) | Livelli (B) | 4 g | — | Il percorso, senza nemici |
| 1 | **M2.8** La serva | Gameplay (A) | 2 g | — | Interno D completo |
| 2 | **M2.14** Frecce, salute, arcieri, inseguitori, banco di G | Gameplay (A) | 3½ g | M2.7 | La fuga al cardiopalmo |
| 2 | **M2.15** Grasso, grondaia, Banchi delle Erbe, chiusino (G6–G8) | Livelli (B) | 2 g | M2.7 | La fuga intera |
| 3 | **M2.16** Fogne, momento H breve, dopo i tetti | Livelli (B) | 2 g | M2.15 e un suo storyboard | Il prologo fino al titolo |
| — | M2.2 Regia, M2.3 Prologo vestito | Resa (C) | 3 + 4 g | Stile di M2.1 approvato | Lo stile del gioco |

Restano 20½ giornate di piano (erano 12 prima della traccia). Il percorso di gameplay più lungo è M2.7 → M2.15 → M2.16, 8 giornate. M2.7 va giocato **prima** di avviare M2.14: se il salto non è piacevole, le frecce non lo salvano.

**Criteri di misura.** Riferimento ≥ 80 %, negligenti ≤ 10 % su 50 semi (D-09). Negligenti: corsa dritta senza ripari; fermo allo scoperto; asse marcia; corsa senza mai riprendere fiato; uscita dall'angolo senza attendere la freccia. Strada, casa e trappola identiche seme per seme.

## 9. Scelte

| # | Scelta | Esito |
|---|---|---|
| T1 | «Borrowmire» | **Chiusa** (26 dicembre 2026): era una svista, la città è Harrowmere. Quartieri nel Design n. 7 |
| T2 | Salto | **Approvata**: Spazio |
| T3 | Freccia a segno | **Approvata**: la prima ferisce e fa barcollare, la seconda uccide |
| T4 | Punto di controllo ai piedi della grondaia | **Approvata** |
| T5 | Fogne | **Approvata** la sequenza: subito dopo i tetti. Storyboard a parte |
| T6 | Allarme istantaneo (D-05) sospeso nei tetti | **Approvata**, solo in G |
| T7 | File separato, stessa città | **Approvata**; la garanzia è un test, non una scena in comune (Design n. 7 §7) |
| T8 | Fatica in tutto il gioco, Nerbo che la aumenta | **Approvata**; se cambia le partite della strada ci si ferma e si decide |
| T9 | Riuso delle frecce | **Approvata**, con certificazione sul PC |
