# The Pale Stitch — Capitolo 1: «Il debito» (trattamento v0)

Documento di design n. 5 del 12 dicembre 2026, trattamento v0 del PM sull'impronta data dal committente il 12 dicembre 2026, **approvato lo stesso giorno** con le decisioni D-31…D-34 del §8; i nomi dei personaggi restano provvisori. Le parti del committente sono riportate come decisioni; le parti marcate **[proposta]** completano l'idea e sono approvate come base, da raffinare con gli ordini di M4; il §6 raccoglie le **alternative** valutate e il §8 le decisioni prese.

> Impronta del committente: struttura a città notturna con incarichi; il protagonista subisce subito le conseguenze del tradimento: per uscire in fretta di galera paga uno strozzino, che diventa il suo creditore e gli assegna incarichi «per coprire parte del debito». Deve trovare altre strade per pagarlo prima di essere braccato. Trama complessa, profondamente inquietante, pericolo percepibile anche nelle aree comuni secondo la sua condizione economica; conversazioni e acquisti oculati. Finale: indagini all'abbazia sulle transazioni e sulle malversazioni del mandante, assalto fallito alla villa dell'intendente, fuga dalle guardie per le fogne fino alla foce del fiume, braccato da cani e guardie, primi passi da assassino. Gameplay diverso a seconda delle fasi, non solo furtività.

Documenti collegati: [Design n. 1 §1](01-prologo-video-schermate.md) (premessa) · [Design n. 4](04-prologo-interni.md) (prologo: trappola, registro con il soprannome) · [Design n. 2](02-resa-grafica-animazione-regia.md) e [n. 3](03-bibbia-visiva.md) (resa) · [Backlog](../BACKLOG.md) CR-005, CR-006, CR-018, CR-038, CR-046, CR-050.

---

## 1. Il ponte dal prologo [proposta]

> **Cambiato dal committente il 27 dicembre 2026 (D-60).** Il prologo finisce con la resa sul fiume e il risveglio **in cella**: il capitolo si apre lì. L'arresto in taverna, qui sotto, si conserva per un'altra fuga più avanti. Dettagli nel [Design n. 9](09-fogne-e-fiume.md), da approvare.

Il prologo finisce nelle fogne, dopo la fuga dai tetti, con il titolo del capitolo 1 (D-47, [Design n. 6](06-fuga-dai-tetti.md)). Luoghi e quartieri nel [Design n. 7](07-harrowmere.md). Il capitolo si apre **tre notti dopo**: la città ha già un colpevole. Il registro con il soprannome del giocatore è finito nelle mani della ronda; un ricettatore lo riconosce e lo vende per una taglia. Arresto in una taverna (sequenza scritta, non giocata come sconfitta). In cella, la condanna è certa: la forca per i morti cuciti.

**Lo strozzino** compra il suo rilascio corrompendo il carceriere. Ora il protagonista gli deve una cifra impossibile, e la città lo crede libero per errore: la ronda lo cerca ancora, a bassa intensità. È la prima conseguenza del tradimento, ed è anche la leva di gioco del capitolo.

**Chi è lo strozzino [proposta].** *Mastro Corvid* (nome provvisorio), usuraio che presta ai mercanti di lana rovinati dalla pestilenza. Gentile nei modi, mai una minaccia diretta: manda il suo esattore, e poi il silenzio. Non sa chi ha venduto il protagonista, ma sa quanto vale chi è creduto morto o impiccato.

## 2. Struttura del capitolo

Città notturna come base piccola (un quartiere di Harrowmere), incarichi in sequenza, trama lineare come da premessa; dentro gli incarichi, **più strade** per raggiungere l'obiettivo e per pagare il debito.

| Atto | Fase | Gameplay prevalente | Che cosa si scopre |
|---|---|---|---|
| I · La cella | Arresto, cella, patto con lo strozzino; il quartiere come base | Sequenza scritta; prima conversazione con scelte | Il debito, la taglia, chi ti ha riconosciuto |
| II · Il debito | Tre incarichi dello strozzino (§3) e le strade alternative per pagare | Furtività classica; conversazioni e acquisti; il quartiere che cambia con il debito | Il filo di lino imbiancato porta all'abbazia; l'intendente compra in silenzio |
| III · L'abbazia | Indagine notturna su registri, decime e lasciti: le malversazioni del mandante | Furtività in interni sacri con monaci, archivio da leggere, deduzione | L'intendente finanzia l'abbazia con i beni dei morti di peste; nomi e date |
| IV · La villa | Assalto alla villa dell'intendente: **fallisce** | Infiltrazione che si rovescia in fuga (come il prologo, a una scala più grande) | L'intendente sapeva che saresti venuto: un secondo tradimento, più vicino |
| V · Le fogne | Fuga per le fogne fino alla foce, braccato da cani e guardie | Inseguimento: rumore, odore, acqua; primi passi da assassino | Alla foce, il primo morto cucito che si muove davvero |

**Durata [proposta]:** 3–5 ore alla prima partita. Punti di salvataggio all'inizio di ogni fase e dentro le fasi lunghe (D-12).

## 3. Il debito come sistema [proposta]

**Il debito è il tempo del capitolo** (CR-038: il tempo non è indefinito). Ogni notte che passa senza pagare, gli interessi crescono e il quartiere cambia.

| Livello di debito | Il quartiere |
|---|---|
| In regola | Si può parlare con mercanti e osti; prezzi normali; la ronda cerca il soprannome, non il volto |
| In ritardo | Un esattore ti segue nelle vie comuni; i commercianti alzano i prezzi o rifiutano; voci in taverna |
| Insolvente | Gli uomini dello strozzino ti cercano anche nelle aree comuni: **pericolo percepibile** fuori dalle missioni; un informatore vende la tua posizione alla ronda |
| Braccato | La base non è più sicura: fino al pagamento o a una soluzione alternativa, ogni zona è ostile |

**Come si paga.** (a) Gli incarichi dello strozzino (coprono solo una parte, per scelta sua); (b) furti di opportunità nelle case del quartiere, con il rischio della ricettazione; (c) ricatti con ciò che si scopre all'abbazia; (d) vendere informazioni sull'intendente a un suo rivale; (e) rifiutarsi di pagare e preparare la fuga dalla città (scenario alternativo, più duro). Le strade si escludono in parte: chi ricatta l'abbazia si chiude l'aiuto dei monaci.

**Gli incarichi dello strozzino [proposta].**
1. *La cera* — rubare il sigillo di un mercante di lana per falsificare una lettera di credito. Furtività in una casa di mercanti; insegna la ricettazione.
2. *Il libro dei pegni* — recuperare un libro di pegni da un prestatore rivale, in un magazzino sul fiume. Insegna l'acqua e il rumore dei moli; il libro nomina l'intendente tra i debitori.
3. *Il messaggio* — consegnare un avvertimento a un debitore che non paga. Il debitore è morto, cucito, prima che tu arrivi: lo strozzino non c'entra. È la svolta verso l'abbazia.

**Conversazioni e acquisti.** Poche persone, molte conseguenze: oste, ricettatore, speziale (veleni e sonniferi, CR-018), fabbro (attrezzi da scasso), un monaco converso (informatore all'abbazia). Ogni conversazione ha 2–4 scelte, alcune pagate (corruzione) o rischiose (minacce). Gli acquisti sono pochi e cari: attrezzi migliori, sonniferi, abiti da monaco per l'abbazia.

## 4. Fasi di gioco diverse, non solo furtività

| Fase | Che cosa cambia | Sistemi nuovi [proposta] |
|---|---|---|
| Quartiere | Pericolo diffuso e sociale | Debito e notorietà; NPC civili che riconoscono e parlano; negozi |
| Abbazia | Leggere e dedurre | Documenti da esaminare in prima persona; un tabellone delle prove che si riempie |
| Villa | Il piano che si rompe | Momento scritto che rovescia l'infiltrazione in fuga (`ScriptedBeat`, CR-046) |
| Fogne | Inseguimento | **Cani**: seguono l'odore lungo il percorso del giocatore, che l'acqua corrente cancella; guardie con torce a ondate; nessun nascondiglio sicuro per più di pochi secondi |
| Primi passi da assassino | Uccidere ha un prezzo | Uccisione silenziosa alle spalle (CR-005) con corpo da nascondere; i corpi sono indizi per le guardie e per i cani |

## 5. Il filo inquietante [proposta]

- Il punto sotto il colletto del protagonista **prude** quando un morto cucito è vicino: un suono basso e un tratteggio verde malato ai bordi dello schermo. È un'informazione di gioco (c'è un cucito nella zona) e un segno di ciò che lui è.
- All'abbazia, i registri dei lasciti dei morti di peste hanno lo stesso tratto di penna dell'ultima voce del registro del mercante.
- Alla foce, un cadavere cucito trascinato dalla corrente si rialza e guarda il colletto del protagonista, come la testa del mercante. Fine del capitolo.

## 6. Alternative

| # | Alternativa | Che cosa cambia | Pro | Contro |
|---|---|---|---|---|
| A | **Come da impronta** (§2): abbazia, villa fallita, fogne | — | Crescendo forte, gameplay vario | Molti sistemi nuovi in un solo capitolo |
| B | **Villa prima, abbazia dopo** | L'assalto fallito è a metà capitolo; la fuga dalle fogne porta all'abbazia come rifugio, e l'indagine è il finale | Il rifugio sacro diventa trappola: inquietudine crescente; finale di deduzione | Finale meno d'azione |
| C | **Lo strozzino è il legame** | Lo strozzino presta all'intendente e ti ha comprato apposta per usarti contro di lui | Trama più stretta, il debito ha un senso nascosto | Toglie un po' di caos al quartiere |
| D | **Debito scalato a ore di gioco reali** | Gli interessi crescono con le missioni completate invece che con le notti | Più semplice da bilanciare | Meno pressione nel quartiere |

Consiglio del PM: **A con l'idea di C come rivelazione finale** (lo strozzino sapeva dell'intendente), perché tiene il crescendo del committente e dà al debito un secondo fondo.

## 7. Impatto sul lavoro

Il capitolo richiede sistemi che oggi non esistono. Voci nuove da aprire nel Backlog quando il trattamento è approvato [proposta]:

| Voce | Sistema | Dipende da |
|---|---|---|
| CR-051 | Economia e debito (monete, interessi per notte, livelli del quartiere) | CR-006 (salvataggi) |
| CR-052 | Dialoghi con scelte e conseguenze, localizzati IT/EN | NTH-004 (il volto conta?) |
| CR-053 | Notorietà e civili che riconoscono il protagonista | CR-034 (rete d'allarme) |
| CR-054 | Cani e olfatto: traccia d'odore, acqua che la cancella, inseguimento | CR-036 (bestiario) |
| CR-055 | Documenti da esaminare e tabellone delle prove | CR-046 (prima persona) |
| — | Uccisione silenziosa e corpi (CR-005), veleni e sonniferi (CR-018), arrampicata (CR-050), fogne e acqua (suono, CR-002) | già nel Backlog |

**Collocazione [proposta].** Il capitolo 1 non entra in M2 (prologo completo). Si propone una milestone **M4 · Capitolo 1** dopo M2 e M3, con il bestiario spostato in M5 (cani compresi in M4); la pre-produzione (questo trattamento, la mappa del quartiere, i dialoghi principali) si fa ora, senza codice.

## 8. Decisioni (prese il 12 dicembre 2026 con le proposte del PM)

| Id | Domanda | Esito |
|---|---|---|
| D-31 | Ordine degli atti: A (abbazia → villa → fogne) o B (villa → fogne → abbazia)? | A, con la rivelazione di C |
| D-32 | Il debito scorre per notti di gioco o per missioni? | Per notti, con un tetto per non punire chi esplora |
| D-33 | Il fallimento della villa è scritto (sempre) o dipende dal giocatore? | Scritto, ma con due modi di fuggire secondo come si era entrati |
| D-34 | Dove va il capitolo 1 nella roadmap? | Nuova M4 · Capitolo 1, bestiario in M5 |
| — | Nome dello strozzino e dell'intendente | Da scegliere con il committente |
