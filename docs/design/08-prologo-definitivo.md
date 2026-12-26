# The Pale Stitch — Il prologo definitivo: corpi, luce, interni, testi

Documento di design n. 8 del 26 dicembre 2026. **In Backlog** (CR-066) per scelta del committente, 26 dicembre 2026: la direzione è condivisa, il lavoro parte solo a bozza giocabile finita. Nasce dal confronto del committente con il fratello, designer di videogiochi. Le voci **[proposta]** sono del PM; le scelte aperte sono nel §8.

> Indicazioni ricevute: finire la bozza del prologo per il gameplay, poi rifarlo completamente; scheletro e animazioni per tutti i personaggi; movimento credibile degli arti; sempre low-poly, con Blender; luce della lampada sulle parti del corpo; interni isometrici molto più definiti; transizioni animate (in furtivo ci si accovaccia contro il muro, in prima persona ci si sporge e si vedono mano e braccio del ladro); testi dei menu e del video perfezionati, senza perdere l'inquietudine. L'impronta furtiva è giudicata molto originale.

## 0. Il metodo (committente, 26 dicembre 2026, D-53)

- **Gameplay e grafica sono due direzioni che non devono entrare in conflitto.** Il gameplay è fondamentale; la grafica può solo migliorarlo, mai peggiorarlo.
- **Prima si abbozza, poi si perfeziona la stessa cosa.** Le dinamiche si vedono subito in grigio; le stesse dinamiche si rivedono e si ottimizzano con modelli, scheletri e animazioni.
- **Il prologo finale è la base di tutto il gioco**, per grafica, design e gameplay. Le scene successive possono spingersi oltre senza costringere a ridefinirlo.

Ne segue l'ordine: bozza completa, prologo definitivo, capitolo 1.

**Come si verifica «mai peggiorarlo».** Ogni dinamica accettata in grigio ha già il suo scenario e la sua misura. Dopo la veste si rigioca e si rimisura: se è meno leggibile, meno pronta ai comandi o fuori da D-09, si corregge la veste, non la dinamica.

## 1. Valutazione del PM

**L'ordine è giusto.** Prima il gioco si finisce in grigio, poi si veste. Rifare adesso vorrebbe dire animare meccaniche che possono ancora cambiare.

**«Rifare completamente» riguarda ciò che si vede e come ci si muove, non le fondamenta.**

| Si rifà | Resta |
|---|---|
| Personaggi, scheletri, animazioni | Cervelli delle guardie, sensi, allerta, regole |
| Case, arredi, oggetti, materiali, luci | Percorsi, sezioni, punti di controllo, salvataggio |
| Prima persona, transizioni, video iniziale | Kit di livello, banco, partite di riferimento (da rigenerare) |
| Testi | Storia, Harrowmere, tono |

**Realismo, ma dove conta.** In low-poly il realismo viene da peso, contatto, tempi e luce, non dal numero di poligoni.

**Fisica degli arti: animazione guidata, non simulazione.** Mani e piedi si adattano al mondo (la mano trova il muro, il piede il gradino) correggendo l'animazione. Una simulazione libera degli arti renderebbe imprevedibile ciò che la guardia vede, e le partite non sarebbero più ripetibili. La simulazione vera serve a mantelli e corpi senza vita, dove è solo aspetto.

## 2. La prova del 26 dicembre

Blender 5.3.1 comandato da script nel cloud: un ladro di circa 1.900 triangoli con 39 ossa, due pose, un muro a graticcio, una lampada. Esportato in glTF e importato in Godot 4.7.2: scheletro e animazioni arrivano, e la fusione tra in piedi e accovacciato funziona.

**Che cosa dimostra:** la catena Blender → Godot funziona; muri, arredi e corpi low-poly si possono generare con script a un buon livello.

**Che cosa non dimostra:** le immagini sono rese da Blender, non dal gioco. Mani e volto sono sommari. Non c'è ancora un movimento, solo due pose.

## 3. Il corpo vero cambia i numeri

Il fratello ha ragione: suono e luce ne risentono. Due misure.

**Altezze quando si è accovacciati al muro**

| Punto | Tabella di oggi | Scheletro della prova |
|---|---|---|
| Testa (base) | 1,31 m | 1,18 m |
| Petto | 0,98 m | 0,87 m |
| Spalla | 1,15 m | 1,04 m |
| Anca | 0,74 m | 0,56 m |
| Ginocchio piegato | 0,37 m | 0,64 m |

Barili e carro della strada sono alti 1,2 m: oggi la testa sporge, con il corpo vero sarebbe al filo. Lo stesso nascondiglio diventa più sicuro. Il ginocchio invece sale, e può tradire.

**Lunghezza del passo**

| Andatura | Velocità | Un passo ogni | Falcata che ne risulta |
|---|---|---|---|
| Furtivo | 1,6 m/s | 0,62 s | 1,0 m |
| Al passo | 3,2 m/s | 0,45 s | 1,4 m |
| Di corsa | 5,6 m/s | 0,30 s | 1,7 m |

Con il manichino senza gambe non si nota; con due gambe, un «passo» da 1,4 m fa pattinare i piedi. In più 3,2 m/s è l'andatura di una corsetta. Serviranno passi più frequenti (più rumori, più brevi) oppure velocità più basse. **È una modifica di gameplay**: si misura con il banco e si decide giocando.

## 4. Che cosa cambia nel gioco

| Momento | Oggi | Prologo definitivo |
|---|---|---|
| Furtivo | Il manichino si schiaccia all'82 % | Si abbassa, spalle curve, mani avanti |
| Furtivo accanto a un muro | Nulla | **Si appiattisce contro il muro**, una mano lo segue |
| Prima persona all'angolo | Camera ferma | **Ci si sporge**: il corpo si inclina, mano e braccio sullo spigolo |
| Serratura, imposta, chiusino | Barra che avanza | Mani, attrezzi, tensione |
| Salto, tegole, grondaia | Capsula | Rincorsa, atterraggio, perdita d'equilibrio |
| Freccia a segno | — | Barcollamento animato |
| Guardia | Ruota su se stessa | Testa, poi spalle, poi lanterna, entro gli 0,6 s di preavviso |
| Mercante morto | Blocco che gira | Collo, filo, tendini |

**Appiattirsi e sporgersi sono regole nuove, non solo animazioni.** Chi si sporge espone testa e spalla: la guardia deve poterle vedere. Altrimenti il gioco mentirebbe.

## 5. Interni, luce, materiali

- **Interni**: ogni stanza racconta un mestiere. Nel fondaco balle legate, stadera, segni di gesso; in cucina il giaciglio ancora caldo; nello studio cera colata, registri, la sedia girata.
- **Lampada**: una fiamma, ombre proiettate, luce che scolpisce il corpo a facce. La luce che si vede resta la luce che conta.
- **Leggibilità**: in isometrica l'arredo decorativo non deve sembrare un nascondiglio. Ciò che copre ha una sagoma riconoscibile.
- **Tratteggio a incisione** (M2.1): non è ancora approvato. **[proposta]** Si giudica nella fetta verticale, accanto a una resa pulita come quella della prova.

## 6. Testi

Giudizio: il tono è già giusto e molte righe non si toccano («Harrowmere seppellisce i suoi morti due volte»; «La corda era vecchia. Il segno no»). Tre difetti: alcune righe spiegano troppo; qualche italiano ricalca l'inglese; istruzioni e note tecniche rompono l'atmosfera.

**Video iniziale [proposta]**

| # | Italiano | Inglese |
|---|---|---|
| 1 | Tre inverni dalla pestilenza. Le fosse sono colme. Chi è rimasto ha imparato a contare i vivi sottovoce. | Three winters since the pestilence. The pits are full. Those who are left have learned to count the living under their breath. |
| 2 | *Invariata* | *Unchanged* |
| 3 | Pagano in argento, e pagano puntuali. Una regola sola: che nessuno mi veda. Non ho mai chiesto perché. | They pay in silver, and they pay on time. One rule only: no one must see me. I never asked why. |
| 4 | Poi hanno trovato il primo morto con la bocca cucita. Punti piccoli, regolari. Chi li ha fatti non aveva fretta. | Then they found the first dead man with his mouth sewn shut. Small stitches, even. Whoever made them was in no hurry. |
| 5 | Conosco quel filo pallido. Ne porto un palmo sotto il colletto, e nessun ricordo della notte in cui me l'hanno messo. | I know that pale thread. I carry a hand's length of it under my collar, and no memory of the night it was put there. |

La riga 3 prepara il tradimento senza rivelarlo (D-52): riascoltata dopo il prologo, cambia significato.

**Menu e schermate [proposta]**

| Dove | Oggi | Proposta (IT · EN) |
|---|---|---|
| Avvio | …Non è gentile. | Una storia di omicidi, di peste e di cose peggiori. Non è stata scritta per confortarti. · A tale of murder, pestilence and worse things. It was not written to comfort you. |
| Menu | Rivedi l'apertura | Come cominciò · How It Began |
| Cattura | La ronda ha visto la tua faccia. La notte ricomincia. | Ti hanno visto in faccia. Chi ti ha pagato non può permetterselo. · They have seen your face. The man who paid you cannot afford that. |
| Movimento | …entrare o uscire dalla modalità furtiva… | {sneak} per abbassarti nell'ombra, ancora {sneak} per rialzarti. · {sneak} to sink into the shadows, {sneak} again to rise. |
| Fine prologo | Qui finisce il graybox… | Da riscrivere con le fogne (M2.16): nessun termine tecnico a schermo |

Mestieri, vesti e volti si rileggono riga per riga nel rifacimento, con le immagini davanti.

## 7. Piano

**M2 diventa «la bozza completa».** Finisce quando il prologo si gioca dalla strada alle fogne, in grigio.

| Task di M2 | Proposta |
|---|---|
| M2.7 tetti (in esecuzione), M2.8 serva, M2.14 frecce, M2.15 grondaia, M2.16 fogne | **Si fanno**: 13½ giornate di piano |
| M2.2 regia, M2.3 prologo vestito | **Si fermano**: 7 giornate su una veste che verrebbe rifatta. Le idee buone passano in M3 |

**M3 cambia da «Corpi veri» a «Il prologo definitivo».** Prima di rifare tutto, una **fetta verticale**: un minuto di gioco a qualità finale.

| Fase | Contenuto | Si passa oltre se |
|---|---|---|
| **A · Catena** | Adozione di Blender, esportazione, controlli automatici | Un modello arriva in gioco senza passi a mano |
| **B · Fetta verticale** | Vicolo, casse, una guardia con lampada, un angolo da cui sporgersi. Ladro e guardia con scheletro; andature, muro, mano in prima persona | Il committente **e il fratello** la giocano e la approvano |
| **C · Nuovi numeri** | Punti del corpo dalle ossa, passi, velocità; banco rimisurato | Difficile, non impossibile (D-09) |
| **D · Il resto** | Strada, casa e arredi, tetti, fogne, momento E, video, testi | Una sezione alla volta, sempre giocabile |

Le giornate di C e D si stimano dopo B, con i tempi veri. Prima sarebbero inventate. M4 (capitolo 1) segue e parte con personaggi e catena già pronti.

**Chi fa che cosa.** Script e agenti: architettura, arredi, scheletri, movimenti di base, luci. Mano d'autore: volto e mani del ladro, volto della guardia, mercante, animazioni chiave. È qui che la prova mostra il suo limite.

**Costi.** Blender è gratuito e i file prodotti restano del progetto. Per le animazioni di base, solo librerie CC0. Nessun servizio a pagamento.

## 8. Scelte da prendere quando la voce esce dal Backlog

Fino ad allora M2.2 e M2.3 restano in attesa come sono, e Blender non è adottato.

| # | Scelta | Proposta |
|---|---|---|
| V1 | Prima la bozza completa, poi il rifacimento | **Decisa** (D-53) |
| V2 | Fermare M2.2 e M2.3 | Sì |
| V3 | M3 = «Il prologo definitivo», con la fetta verticale come cancello | Sì |
| V4 | Adottare Blender ora (modifica D-20) | Sì, con la scheda nel Registro degli strumenti: versione unica fissata per PC e cloud |
| V5 | Arti: animazione con correzioni, niente simulazione | Sì |
| V6 | Appiattirsi al muro e sporgersi come regole di gioco | Sì |
| V7 | Testi del §6 | Da leggere con il fratello |
| V8 | Chi fa i pezzi d'autore | Aperta |
