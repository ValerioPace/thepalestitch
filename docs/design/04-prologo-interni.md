# The Pale Stitch — Interni del prologo: storia, arredi, dinamiche (momenti D–G)

Documento di design n. 4 dell'8 dicembre 2026. È lo **storyboard di D-11** («sceneggiatura degli interni del mercante»), **approvato per intero dal committente l'8 dicembre 2026**, comprese le otto risposte del §5 e la decisione D-12 sui punti di salvataggio. Le voci marcate **[proposta]** sono nate come idee del PM e ora sono decisioni; la milestone M2 dettaglia i suoi task dalle fette P1–P4 del §4.

> «Un mix tra thriller e film dell'orrore con suspense» — il committente, sul tono degli interni

Documenti collegati: [Design n. 1 §5](01-prologo-video-schermate.md) (sequenza A–G) · [Design n. 2](02-resa-grafica-animazione-regia.md) (R1–R8, `ScriptedBeat`) · [Backlog](../BACKLOG.md) CR-001, CR-002, CR-003, CR-006, CR-046 · [Piano §4](../PLAN.md) D-01, D-11, D-12.

---

## 1. Valutazione della storia

### 1.1 Che cosa funziona

- **Doppia sorpresa** (il mercante è già morto; l'incarico era una trappola): rovescia il tutorial nel momento in cui il giocatore si sente padrone dei meccanismi, e lo fa con i meccanismi stessi (luce, suono, campana).
- **Il gancio personale** (il punto sotto il colletto) è già nel video iniziale: gli interni sono il posto giusto per farlo pesare per la prima volta in gioco.
- **Nessuna uccisione obbligatoria** nel prologo: il mercante è morto prima che arrivi il giocatore. Il prologo resta giocabile senza Lama, veleni e trasporto dei corpi (CR-005, CR-018), che sono lavoro di M4.

### 1.2 Che cosa va rinforzato

| # | Punto debole | Rischio | Proposta |
|---|---|---|---|
| 1 | **Perché la trappola?** Il design dice «qualcuno ti ha mandato lì per farti trovare», ma non perché | La seconda sorpresa sembra un colpo di teatro | **[proposta]** Harrowmere ha bisogno di un colpevole per i morti cuciti. Un assassino a pagamento trovato accanto a un cadavere cucito è il colpevole perfetto. L'intendente non voleva il registro: voleva **un capro espiatorio**. È anche il motore del capitolo 1: il protagonista è ricercato e deve scoprire chi l'ha venduto |
| 2 | **Che cosa c'è nel registro?** Oggi è un oggetto senza contenuto | L'obiettivo del prologo non porta nulla al capitolo 1 | **[proposta]** Le ultime pagine sono strappate. Sull'ultima rimasta, tra le consegne di lana, un acquisto di «filo di lino imbiancato» per l'abbazia e, come ultima voce, **il soprannome scelto dal giocatore**, con la data di quella notte. Il mercante sapeva che sarebbe arrivato. Testo con segnaposto `{nickname}`, in inglese e in italiano |
| 3 | **La testa che si gira** rischia di essere solo uno spavento | Effetto a vuoto, oppure rivelazione troppo esplicita del Negromante | **[proposta]** La testa si gira **verso il colletto del protagonista**, non verso il suo volto: il morto riconosce il punto. Nessuna parola, nessun movimento oltre la testa. Il soprannaturale resta ambiguo fino al capitolo 1 |
| 4 | **Chi spegne la candela?** | Domanda che il giocatore si pone subito | **[proposta]** Nessuno: si spegne nell'istante in cui la testa finisce di girarsi. È l'unico segno soprannaturale «attivo» del prologo |
| 5 | **Il prologo comincia in strada senza incarico**: l'intendente è solo nel testo del design | Il giocatore non sa che cosa sta rubando né per chi | **[proposta]** Per M2 basta un cartello con la voce narrante all'avvio del prologo (due righe: l'intendente, l'argento, il registro). La scena vera con l'intendente in penombra è regia del fronte D (CR-046), più avanti |
| 6 | **«Fare in modo che non possa parlarne»** | Chiede un'uccisione che il prologo non insegna | Resta nella frase dell'incarico: è proprio ciò che rende credibile la trappola (il mandante sapeva che il mercante sarebbe stato già morto) |

### 1.3 Arco emotivo degli interni

Silenzio e controllo (D) → curiosità e spavento (E) → panico guidato (F) → fuga e vertigine (G) → titolo del capitolo 1. In tutto **6–8 minuti** di gioco per chi ci arriva la prima volta.

---

## 2. La casa del mercante: pianta e arredi

Il graybox attuale ha la casa come un blocco di 10 × 8 m alto 7 m, con la porta a sud sul cortile. **[proposta]** Due piani da 3 m più il sottotetto, sulla griglia di D-24 (2 m in pianta, 3 m per piano).

```
PIANO TERRA                                 PRIMO PIANO
+-----------+----------+-----------+        +-----------+-------------+---------+
| CUCINA    | SCALA    | FONDACO   |        | CAMERA    | CORRIDOIO   | STUDIO  |
| focolare  | 12       | balle di  |        | letto     | (vuoto      | scritto-|
| a brace,  | gradini  | lana,     |        | vuoto,    |  sul vano   | io,     |
| serva che | (3 che   | bilancia, |        | cassa-    |  scala)     | sedia   |
| dorme     | scric-   | casse     |        | panca,    |             | col     |
|           | chiolano)|           |        | ABBAINO → |  porta con  | morto,  |
+-----------+----------+--+  +-----+        | tetto     |  buco della | candela,|
                          PORTA (sud, dal cortile)       | serratura → | finestra|
                                                         +-------------+ sbarrata
```

| Stanza | Arredi | Ruolo nel gioco |
|---|---|---|
| **Fondaco** (ingresso) | Balle di lana, bilancia a stadera, casse di mercanzia, un lume spento | Primo riparo dopo la porta. Le balle sono **ripari bassi** e il pavimento coperto di lana è una superficie silenziosa (×0,45, come la paglia: `SurfaceZone` esistente). Insegna che dentro le regole sono le stesse di fuori |
| **Cucina** | Focolare con la brace, tavolo, panca, giaciglio della serva | La brace è una **luce di gioco debole** (`stealth_light`, raggio corto). La serva che dorme insegna il rumore senza la vista (§3, momento D) |
| **Scala** | Dodici gradini di legno; tre più chiari, consumati | Superfici nella scala: centro dei gradini consumati ×1,6 (scricchiolano), lato del muro ×0,7. **Ogni minaccia si legge**: i gradini che scricchiolano si vedono |
| **Corridoio** | Vuoto, affacciato sul vano della scala; una sola porta chiusa con il buco della serratura | Il buco della serratura è la prima persona *d'osservazione* (V) usata per un'azione: guardare prima di entrare |
| **Studio** | Scrittoio con il registro, sedia con il mercante morto di spalle, candela accesa, scaffale di libri contabili, finestra con le inferriate | Momento E. La candela è l'unica luce forte della casa. La finestra sbarrata dice al giocatore che da lì non si esce |
| **Camera** | Letto vuoto e rifatto, cassapanca, abbaino | La via di fuga del momento F, unica (principio «nessuna scorciatoia»). L'abbaino si vede dal corridoio già in D: il giocatore lo ha notato prima di averne bisogno |

Perimetro: tutto ciò che non è in pianta **non si costruisce**. La mappa di raggiungibilità del livello completo si confronta con quella progettata, come per la strada (Design n. 1 §5.1).

---

## 3. Dinamiche, momento per momento

### D · Dentro: la casa che ascolta

| | |
|---|---|
| Insegna | Rumore senza vista; superfici leggibili; prima persona per osservare |
| Che cosa succede | La porta si apre sul fondaco buio. La serva dorme in cucina, a pochi metri dalla scala. Salire camminando al centro dei gradini la sveglia; salire in furtivo lungo il muro no. Al piano di sopra, la porta dello studio è chiusa: dal buco della serratura (V) si vede la candela e la sagoma del mercante seduto di spalle, **che sembra vivo** |
| La serva **[proposta]** | Un archetipo solo-dati «dormiente»: senza vista finché dorme, udito a soglia; svegliata accende una candela (luce di gioco che porta con sé), va a vedere da dove veniva il rumore, poi torna a dormire. **Grida solo se vede il busto in luce** (D-05): svegliarla non è una sconfitta, è una lezione |
| Senza frustrazione | Due rumori prima del risveglio (il primo la fa girare nel sonno, con un preavviso sonoro e il segno `?`); con *principiante* tre |
| Dipende da | Kit di livello (M1.8), archetipi come dati (M1.7), suono attraverso le porte se si vuole che la porta della cucina conti (CR-002, opzionale per la prima versione) |

### E · Lo studio: il mercante

| | |
|---|---|
| Insegna | Interazione in prima persona con un oggetto; il primo spavento |
| Che cosa succede | Il giocatore entra; la camera passa alla prima persona d'azione avvicinandosi alla sedia (R7: durata dichiarata). Il mercante è morto, la bocca cucita di filo pallido. Il registro è sullo scrittoio: prenderlo (E) mostra la pagina con il soprannome (§1.2, n. 2). Quando il giocatore si rialza, **la testa del cadavere si gira verso il suo colletto**; la candela si spegne |
| Regia | Un solo `ScriptedBeat` (CR-046): la sequenza si regola nell'editor, non nel codice. La testa che gira è un'animazione del cadavere (scheletro di M3); in graybox basta la rotazione del blocco della testa |
| Tempo di gioco | Durante il momento scritto il tempo delle guardie non scorre (R7) |

### F · La trappola

| | |
|---|---|
| Insegna | Usare tutto ciò che si è imparato sotto pressione; la campana come copertura |
| Che cosa succede | Buio totale nello studio. La campana dell'abbazia suona **a martello**, senza pause: copre i passi del giocatore, ma anche quelli delle guardie. Due guardie della ronda battono alla porta gridando all'assassino («Murder! The merchant!» / «All'assassino! Il mercante!»), poi la sfondano e salgono con le lanterne, gridando tra loro (`AlertNetwork`, M1.7). La serva, se sveglia, urla dalla cucina |
| La via | Dallo studio al corridoio, dal corridoio alla camera, dall'abbaino al tetto. Le lanterne che salgono dal vano della scala illuminano il corridoio a ondate: si passa quando la luce si abbassa. È la lezione della strada, rovesciata: ora le guardie vengono verso di te |
| Senza frustrazione | **Punto di salvataggio all'inizio di F** (CR-006, D-12): chi viene preso riparte dallo studio buio, non dalla strada. Le guardie entrano dopo un tempo scritto e generoso (proposta 20 s dall'inizio della campana, 30 s a *principiante*) e partono *in caccia* ma senza conoscere la posizione del giocatore: cercano |
| Dipende da | Due guardie e grida (M1.7), punto di salvataggio (CR-006), interni visibili (CR-001: tetto e piano superiore che si scoperchiano, D-01), campana come `AmbientNoiseSource` con inviluppo continuo (M1.8) |

### G · I tetti

> **Superato** il 26 dicembre 2026 dal [Design n. 6](06-fuga-dai-tetti.md) (D-47): fuga verso ovest, salto con tasto dedicato, cadute mortali, frecce, grondaia, chiusino. Il testo qui sotto resta come storia.

| | |
|---|---|
| Insegna | Arrampicata e salti a punti segnati; la luna come nemica |
| Che cosa succede | Dall'abbaino al tetto del mercante, poi due salti verso le case a nord. I tetti sono al chiaro di luna: ci si nasconde all'ombra dei comignoli e del colmo. In strada una guardia alza la lanterna verso i tetti a intervalli; un salto rumoroso (ghiaia di coppi rotti) la fa voltare. All'ultimo comignolo la camera si alza sulla città nella nebbia: **titolo del capitolo 1** |
| Arrampicata **[proposta]** | Contestuale, uguale per tutti i mestieri (il prologo deve funzionare per tutti): punti di presa segnati nel kit (`ClimbPoint`) e azione «interagisci». Il Topo di Tetto la fa più in fretta e in silenzio (la sua dote, finalmente usata). Voce **CR-050 · Arrampicata e salti contestuali** nel Backlog |
| Senza frustrazione | Niente cadute mortali: un salto sbagliato non si può nemmeno tentare (si salta solo dai punti segnati). Il rischio è farsi vedere, come sempre |

---

## 4. Ritmo, difficoltà e lavoro

**Punti di salvataggio [proposta, da formalizzare in D-12]:** all'ingresso nella casa (dopo la serratura) e all'inizio di F. Nessun salvataggio libero.

**Difficoltà (D-22).** Nel prologo l'avanzamento è 0 e il tetto del solo tempo resta (CR-038): dentro la casa nessun nascondiglio diventa una trappola per il solo attendere, tranne in F, dove il tempo è scritto e dichiarato.

**Banco di giocabilità.** Il criterio di uscita di M2 chiede un percorso di riferimento per sezione: strada (esiste), interno D–E, trappola F, tetti G. Ogni sezione con almeno un percorso negligente (salire al centro dei gradini; restare nello studio in F; correre sul colmo al chiaro di luna).

**Fette di lavoro per M2 [proposta].** Il committente vuole chiudere in fretta il gameplay del prologo e tornarci per iterazioni:

| Fetta | Contenuto | Corsie |
|---|---|---|
| P1 | Pianta in graybox con il kit, gradini, buco della serratura, studio, registro, testa che gira (blocco), trappola con due guardie, uscita dall'abbaino → fine | Livelli (principale), Gameplay (guardie di F) |
| P2 | Tetti e arrampicata (CR-050) | Livelli, Gameplay (azione del giocatore) |
| P3 | La serva (archetipo dormiente) | Gameplay |
| P4 | Cartello dell'incarico con voce, regia del momento E, transizioni (CR-046) | Resa (regia) |

Prerequisiti già nel piano: D-01 (interni visibili), D-24 (griglia), D-27 (regia), CR-006 (punti di salvataggio).

---

## 5. Decisioni del committente (D-11, approvate l'8 dicembre 2026)

| # | Domanda | Esito |
|---|---|---|
| 1 | Motivo della trappola: capro espiatorio per i morti cuciti | Sì |
| 2 | Il registro porta il soprannome del giocatore | Sì |
| 3 | La testa si gira verso il colletto, la candela si spegne da sola | Sì |
| 4 | La serva che dorme in cucina | Sì, ma nella fetta P3: P1 si chiude senza |
| 5 | Pianta a due piani con abbaino come unica uscita | Sì |
| 6 | Arrampicata contestuale per tutti i mestieri, nuova CR-050 | Sì |
| 7 | Incarico con un cartello e la voce narrante in M2, scena vera più avanti | Sì |
| 8 | Due punti di salvataggio: ingresso nella casa e inizio di F | Sì (porta a decidere D-12) |
