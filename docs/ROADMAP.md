# The Pale Stitch — Roadmap e guardrail di progetto

| | |
|---|---|
| Versione del documento | 1.0 |
| Data | 28 novembre 2026 |
| Stato del software | 0.0.1 + M0 (accettata nel playtest) + M1 in corso |
| Documenti collegati | [Registro degli strumenti](tech/TOOLCHAIN.md) · [Piano dei task](PLAN.md) · [Backlog](BACKLOG.md) · [Architettura §13](tech/ARCHITECTURE.md#13-architettura-obiettivo) · [Technical Guide](tech/TECHNICAL_GUIDE.md) · [Design](design/01-prologo-video-schermate.md) |

Questo documento dice **dove va il progetto** e **con quali regole ci arriva**. Il [Piano](PLAN.md) traduce i primi passi in task eseguibili; il [Backlog](BACKLOG.md) tiene l'elenco delle voci; l'[Architettura §13](tech/ARCHITECTURE.md#13-architettura-obiettivo) descrive la struttura software verso cui convergiamo.

---

## 1. Il principio guida

> **Il gameplay conta mille volte più dei dettagli.** La furtività è il gameplay primario; ogni altro lavoro (grafica, suono, architettura) esiste per servirla e non può peggiorarla.
> — committente, 28 novembre 2026

Ne derivano due conseguenze operative.

1. **Il gameplay è un contratto misurato.** Gli scenari automatici e il banco di giocabilità (D-09) sono la definizione eseguibile di "come si gioca". Un miglioramento grafico, un rifacimento architetturale o un nuovo nemico si accettano solo se il contratto resta rispettato, oppure se cambia per una scelta esplicita del committente.
2. **Ogni miglioramento deve esaltare quelli precedenti.** Un modello 3D vero non serve a "fare più bello": serve a dare alla guardia una spalla e un braccio veri da colpire con la luce. Un'architettura a componenti non serve a "fare ordine": serve a far nascere il mercenario, il berserk e lo zombie con la stessa intelligenza della guardia, senza riscriverla.

---

## 2. I guardrail

Regole che valgono per ogni task, in ogni traccia. Una modifica che ne viola una non si consegna.

| # | Guardrail | Come si verifica |
|---|---|---|
| **G1** | **Il contratto di gioco non regredisce.** Gli scenari passano, il banco rispetta D-09 (riferimento ≥ 80 %, negligenti ≤ 10 %) | `tools/verify` verde; banco completo a 50 semi a fine task |
| **G2** | **I rifacimenti non cambiano il comportamento.** Un refactoring puro deve riprodurre *esattamente* le stesse partite: stesso seme, stessa storia, stesso esito | **Partite di riferimento** (*golden runs*, CR-028): l'esito seme per seme del banco è salvato nel repository e confrontato |
| **G3** | **Nessuna stupidità, per nessun attore.** Ogni nuovo tipo di nemico nasce con i suoi scenari "negligenti" (devono fallire) e un percorso di riferimento (deve riuscire) | Il task di un nuovo archetipo non è chiuso senza i suoi scenari |
| **G4** | **I numeri stanno in un posto solo.** Regole pure in `Rules/` con test; parametri per tipo di attore in risorse dell'editor (`.tres`); mai costanti sparse nei nodi | Revisione; test d'architettura sui namespace |
| **G5** | **Condiviso e specifico sono separati.** Ciò che serve a più scene (attori, componenti, archetipi, regole) non conosce nessuna scena; ciò che è di una scena (il prologo, i suoi marcatori, la sua campana) usa il condiviso e non viceversa | **Test d'architettura** (CR-029): le dipendenze tra cartelle e namespace sono verificate a ogni `verify` |
| **G6** | **Composizione per le capacità, ereditarietà solo per lo scheletro.** Vedere, sentire, camminare, portare una lanterna, combattere sono *componenti* che si montano; il "modo di pensare" di una famiglia di nemici è una classe con metodo modello (*template method*) e stati polimorfici | Revisione; Architettura §13 |
| **G7** | **La grafica alimenta il gameplay attraverso un contratto.** La percezione legge i punti del corpo da un'interfaccia (`IPerceivable`), non dai modelli. Quando arrivano scheletro e modelli, i punti si agganciano alle ossa; il resto del codice non se ne accorge | Le partite di riferimento restano identiche finché i punti non cambiano posizione; se cambiano, si rimisura il banco e si accetta il nuovo numero esplicitamente |
| **G8** | **Tutto è riproducibile.** Ogni casualità passa dal seme della partita (`RunSeed`, D-10) | Revisione; scenario di riproducibilità |
| **G9** | **Budget di prestazioni.** Ogni sistema che cresce con il numero di attori ha un budget misurato (per esempio raycast per attore per passo, millisecondi per 12 guardie) | Scenario di carico con profilatura (CR-035) |
| **G10** | **Nulla senza documentazione.** Guida, Architettura (con ADR), Backlog e Changelog si aggiornano nello stesso task | Definizione di "fatto" del Piano §1.3 |
| **G11** | **Prima Godot, poi il resto.** Ciò che si fa con Godot si fa solo con Godot; uno strumento esterno entra solo se indispensabile per un task, preferibilmente open source, con una scheda di adozione approvata dal committente | [Registro degli strumenti](tech/TOOLCHAIN.md) |

---

## 3. Le tracce parallele

Il lavoro procede su sei tracce che avanzano in parallelo. Ogni milestone prende un pezzo da ciascuna; dove le tracce si toccano c'è un **punto di contatto** esplicito, con un responsabile e un controllo.

| Traccia | Che cosa comprende | Voci principali |
|---|---|---|
| **A · Architettura e piattaforma** | Struttura del codice, componenti riusabili, dati degli archetipi, separazione condiviso/scena, eventi, salvataggio | CR-028…CR-032, CR-009, CR-010, CR-014, CR-006 |
| **B · Comportamento** | Intelligenza degli attori: percezione, allerta, ronda, ricerca, comunicazione tra guardie, archetipi nuovi | CR-025, CR-026, CR-015, CR-034, CR-036, CR-005 |
| **C · Simulazione sensoriale** | Luce e ombra, propagazione del suono, superfici, tempo fisico | CR-002, CR-017, FIX-007, FIX-013 |
| **D · Resa grafica** | Poligoni, forme, scheletri, animazioni, materiali, texture, ritratti, leggibilità della vista isometrica | CR-019, CR-033, CR-001 |
| **E · Contenuti e livelli** | Prologo completo, capitoli, interni, sceneggiatura | CR-003, CR-004, CR-014, CR-007 |
| **F · Qualità e strumenti** | Test, banco, CI, profilatura, strumenti per il designer; partite automatiche su larga scala con controlli di collisione, incastri e stati bloccati | CR-011 (parte 2), CR-027, CR-035, CR-037 |

### Punti di contatto principali

| Contatto | Che cosa passa | Contratto |
|---|---|---|
| D → B | Le ossa del modello diventano i punti percepibili (spalla, braccio, gamba…) | `IPerceivable.PerceptionPoints`; ogni punto ha un nome di parte del corpo e una classe *busto/arto* (D-05) |
| D → B | Le animazioni mostrano gli stati della guardia (preavviso, scatto, perlustrazione) | Il comportamento emette eventi (`LookStarted`, `Warning`…); l'animazione li ascolta, non li comanda |
| D → C | Le superfici dei materiali determinano il rumore dei passi | Ogni materiale del livello ha un `SurfaceType`; nessuna zona di superficie disegnata a mano dove c'è un materiale |
| C → B | Luce e suono arrivano ai sensi | `LightSensor` per punto, `NoiseBus` con eventi; l'IA non fa calcoli di luce o suono da sé |
| E → B | I livelli forniscono ronde, nascondigli, eventi | Componenti di livello (`PatrolRoute`, `SearchPointSet`, trigger); nessuna logica di livello dentro gli attori |
| A → tutte | Struttura, dati, test d'architettura | Guardrail G4–G6 |

---

## 4. Milestone

Le milestone sono **obiettivi verificabili**, non date. Le stime sono di sviluppo con il supporto di Claude, esclusa la produzione di asset artistici e audio.

**In sequenza, una alla volta (12 dicembre 2026).** Una milestone di codice si apre solo quando la precedente è chiusa o mergiabile; il lavoro in parallelo sta nei task, dentro la milestone aperta (D-30). Stati, cancelli, riaperture e propagazione delle modifiche fondamentali: [ciclo di vita delle milestone](MILESTONES.md).

```mermaid
flowchart LR
    M0["M0 · Furtività credibile<br/>(ex iterazioni 1–2)"] --> M1["M1 · Fondamenta modulari"]
    M1 --> M2["M2 · Il prologo completo"]
    M2 --> M3["M3 · Corpi veri"]
    M3 --> M4["M4 · Capitolo 1"]
    M4 --> M5["M5 · Il bestiario"]
    M5 --> M6["M6 · Prodotto"]
```

### M0 · Furtività credibile — *in corso, quasi chiusa*

| | |
|---|---|
| Obiettivo | La guardia non è mai stupida; il prologo è difficile ma non impossibile, misurato |
| Fatto | Iterazioni 1 e 2 (task T-1.x, T-2.x); CR-023, CR-024, perlustrazione, banco con D-09 rispettata (94 %) |
| Resta | CR-025 allerta a livelli, resto di CR-026, FIX-013, FIX-007: si realizzano **sopra** le fondamenta di M1, non prima (vedi §5) |

### M1 · Fondamenta modulari — *in corso*

| | |
|---|---|
| Obiettivo | Il codice di gioco è fatto di attori a componenti e di archetipi in dati; condiviso e prologo sono separati; ogni rifacimento è protetto dalle partite di riferimento |
| Tracce | **A** (principale), **B** (CR-025 sopra la nuova struttura), **F** (partite di riferimento, test d'architettura, budget) |
| Criterio di uscita | Partite di riferimento identiche prima e dopo il rifacimento; due guardie nello stesso livello che si passano l'allarme; una seconda variante di guardia ottenuta **solo con dati**; test d'architettura verdi |
| Stima | 3–4 settimane |

### M2 · Il prologo completo — *dopo M1*

| | |
|---|---|
| Obiettivo | Il prologo dal vicolo alla fuga sui tetti, in graybox, con la sua sceneggiatura |
| Tracce | **E** (principale), **C** (suono che gira gli angoli e passa dalle porte), **B** (comportamenti degli interni), **D** (vista degli interni, CR-001) |
| Criterio di uscita | Banco di giocabilità con un percorso di riferimento per ogni sezione; sorprese della sceneggiatura funzionanti |
| Stima | 4–6 settimane |

### M3 · Corpi veri — *dopo M2*

| | |
|---|---|
| Obiettivo | Protagonista e guardia con modello, scheletro e animazioni; la percezione si aggancia alle ossa; stile visivo definito |
| Tracce | **D** (principale), **B** (punti percepibili dalle ossa), **F** (budget di prestazioni con modelli veri) |
| Criterio di uscita | Il banco, rimisurato con i corpi veri, resta entro D-09; l'occhio dell'HUD e le guardie "vedono" la stessa spalla che vede il giocatore; nessun pezzo da scacchiera nelle scene di gioco |
| Stima | dipende dalla produzione degli asset: prima il procedurale aperto (D-20, [Design n. 3](design/03-bibbia-visiva.md)) |

### M4 · Capitolo 1 «Il debito» — *dopo M3*

| | |
|---|---|
| Obiettivo | Il capitolo 1 del [Design n. 5](design/05-capitolo-1.md): quartiere notturno, debito con lo strozzino, abbazia, villa fallita, fuga nelle fogne con i cani, prime uccisioni |
| Voci | CR-051…CR-055, CR-005, CR-018, CR-050 (resto), CR-002 (fogne) |
| Criterio di uscita | Ogni fase con un percorso di riferimento e almeno uno negligente nel banco; il debito governa il quartiere come da D-32 |
| Stima | da dettagliare a fine M3 |

### M5 · Il bestiario — *dopo M4*

| | |
|---|---|
| Obiettivo | Più tipi di nemico costruiti sugli stessi componenti: mercenario, berserk, zombie, e un primo prototipo del Negromante. Dinamiche di gruppo |
| Tracce | **B** (principale), **A** (nuovi componenti: combattimento, evocazione), **D** (modelli e animazioni), **E** (una scena di prova per archetipo) |
| Criterio di uscita | Ogni archetipo ha scenari negligenti e di riferimento (G3); almeno uno nasce da un archetipo esistente con il solo cambio di dati e di qualche stato |
| Stima | da dettagliare a fine M4 |

### M6 · Prodotto — *in coda*

Salvataggio, opzioni, gamepad, rimappatura, CI su GitHub, esportazione. Voci CR-006, CR-011 (parte 2), CR-013, CR-016, NTH-001, NTH-002.

---

## 5. Obiettivi a breve termine

M1 cambia ordine rispetto al Piano precedente: **prima le fondamenta, poi l'allerta**. Il motivo è pratico: CR-025 (allerta a livelli) e il resto di CR-026 (ronda estesa) sono proprio il codice che il rifacimento sposta nei componenti. Scriverli oggi dentro `Watchman.cs` (già 570 righe, con percezione, reazioni, stati, movimento e lanterna nella stessa classe) significherebbe scriverli due volte.

| Ordine | Obiettivo | Perché adesso |
|---|---|---|
| 1 | **Partite di riferimento** (CR-028) | Senza, un rifacimento non è verificabile (G2). È piccolo e protegge tutto il resto |
| 2 | **Test d'architettura** e **nuova struttura delle cartelle** (CR-029, CR-032) | Fissano le regole G5 prima di spostare il codice |
| 3 | **Attore a componenti** (CR-030): `Watchman` diventa una composizione di sensi, consapevolezza, sguardo, movimento, lanterna e cervello | È il cuore del riuso |
| 4 | **Archetipi come dati** (CR-031): profili dei sensi e archetipi in risorse dell'editor | Le varianti si fanno nell'Inspector |
| 5 | **CR-025 e resto di CR-026** sopra la nuova struttura | Torna il gameplay, nel posto giusto |
| 6 | **Due guardie e allarme condiviso** (CR-034, prima parte) e **una variante solo-dati** | Prova che riuso e polimorfismo funzionano davvero |

Le schede dei task (M1.1…M1.8) e il quadro di avanzamento sono nel [Piano](PLAN.md#21-quadro-di-avanzamento). Dal 28 novembre 2026 il lavoro si pianifica per **milestone e task**: le iterazioni 1 e 2 sono la storia di M0.

---

## 6. Organizzazione per specialità

Per ridurre il tempo di arrivo sul mercato, il lavoro si può distribuire tra **agenti specializzati**, coordinati da Claude come agente principale. Ogni specialità ha un perimetro, i documenti che "possiede" e i guardrail che deve far rispettare.

| Specialità | Perimetro | Possiede | Tracce |
|---|---|---|---|
| **Architettura** | Struttura del codice, componenti, contratti, test d'architettura, ADR | Architettura, G4–G6 | A |
| **Gameplay e IA** | Stati e cervelli, percezione, allerta, archetipi, banco di giocabilità | Guida §18–§23, regole in `Rules/` | B |
| **Teoria degli algoritmi di IA** | Modelli di percezione e decisione (macchine a stati, behavior tree, utility AI, apprendimento per rinforzo), confronto con la letteratura, proposte motivate | Note di ricerca, schede di adozione | B, F |
| **Simulazione sensoriale** | Luce, ombra, suono, superfici, tempo fisico | Guida §20–§21 | C |
| **Rendering e direzione artistica** | Modelli, scheletri, animazioni, materiali, stile (D-19), leggibilità isometrica | Pipeline degli asset, Registro degli strumenti | D |
| **Storia e sceneggiatura** | Trama, capitoli, dialoghi, testi localizzati, regola del volto | Documenti di design | E |
| **Regia delle scene** | Video in-engine, inquadrature, sequenze scriptate, prima persona | Guida §16 | E, D |
| **Qualità e beta-test** | Scenari, partite di riferimento, CR-037, prestazioni, futuro agente beta-tester | Guida §29, G1–G2, G9 | F |

**Come si realizza.** Come agenti di Claude Code definiti nel repository (`.claude/agents/`, uno per specialità, con il loro perimetro e i guardrail), più alcune **skill** con le procedure ricorrenti (per esempio "nuovo archetipo con i suoi scenari", "rifacimento con partite di riferimento", "consegna per il playtest"). Ogni agente lavora sul suo branch e consegna con `verify` verde; Claude principale integra, controlla i punti di contatto (§3) e risponde al committente.

**Quando.** Un agente in più costa contesto e coordinamento: conviene quando ci sono task davvero indipendenti da fare insieme. Il committente ha deciso (28 novembre 2026) di creare gli agenti e di coordinare i task in subagenti paralleli **dopo la chiusura di M1**. Si parte da quelli che servono subito (Architettura, Gameplay e IA, Qualità); gli altri all'avvio delle milestone M2 e M3. Dentro M1 i task restano in sequenza, salvo M1.8 (kit di livello), che non tocca gli attori.

### 6.1 Corsie e Team Leader in parallelo (D-30)

Decisione del committente dell'8 dicembre 2026. Più Team Leader lavorano insieme, **al massimo due o tre**, ciascuno in un clone separato e in una **corsia** con proprietà esclusiva di cartelle e contratti. Lo scopo: nessuna miglioria di una corsia pregiudica le altre; ciascuna le rafforza.

| Corsia | Possiede | Partite di riferimento | Subagenti |
|---|---|---|---|
| **Gameplay** (tracce B, C) | `shared/actors/`, `shared/rules/`, `shared/senses/`, archetipi `.tres` | **L'unica che può cambiarle**, un task alla volta | `gameplay-ia`, `qualita` |
| **Livelli e contenuti** (E) | `shared/level_kit/`, `levels/`, momenti scritti | Identiche sui livelli esistenti; i livelli nuovi nascono con le loro | `kit-di-livello`, `qualita` |
| **Resa** (D, regia) | `shared/render/`, `art/`, animazione, filmati, scene di vestizione | Sempre identiche (regole R1–R8 del [Design n. 2](design/02-resa-grafica-animazione-regia.md)) | `resa-grafica`, `asset-3d`, `animazione`, `regia`, `qualita` |
| **Piattaforma** (A, F) | salvataggio, opzioni, input, `project.godot`, strumenti, prestazioni | Identiche | da definire con il primo task |

**Regole.**
1. **Le partite di riferimento sono l'arbitro della non-interferenza.** Tre corsie su quattro le lasciano identiche: il `verify` lo dimostra da solo.
2. **Prima il contratto.** Dove due corsie si toccano, un piccolo task di contratto (evento, interfaccia, componente) si unisce nella milestone prima delle implementazioni.
3. **Scena di gioco e scena visiva separate.** I livelli e gli attori hanno una scena di gioco (muri, collider, luci di gioco, marcatori; corsia Livelli o Gameplay) e una sotto-scena visiva istanziata dentro (mesh, materiali, nebbia; corsia Resa). Nessuna corsia apre un file che un'altra modifica.
4. **File condivisi divisi per modulo.** Testi in un CSV per modulo; `project.godot` solo dalla corsia Piattaforma o dal PM; Backlog, Piano e Changelog solo dal PM (le corsie scrivono briefing).
5. **Ogni ordine dichiara proprietà e dividendo**: che cosa usa senza modificarlo e che cosa regala alle altre corsie (modello d'ordine §5).
6. **Sincronizzazione e arbitrato: PM e committente**, con la visione globale del progetto che i Team Leader non hanno e non devono avere. Quando la corsia Gameplay cambia le partite, il PM porta la milestone nei task aperti delle altre corsie, che riverificano. I conflitti tra corsie si decidono qui, mai tra Team Leader.
7. **Un solo PC:** banchi a 50 semi e `verify` completi si alternano tra i Team Leader; il PM misura tempi e costi della prima coppia parallela (M1.7 con M1.8).

---

## 7. Rischi strategici

| Rischio | Effetto | Mitigazione |
|---|---|---|
| Il rifacimento cambia di nascosto il comportamento | Si perde la guardia che il committente ha approvato | G2: partite di riferimento identiche, seme per seme |
| Troppa astrazione prima di avere il secondo nemico | Struttura complicata e sbagliata | Si estrae solo ciò che la guardia usa già; la seconda variante (solo dati) fa da collaudo; nuove astrazioni solo con il secondo caso concreto in mano |
| I modelli veri cambiano la difficoltà | Il prologo diventa troppo facile o impossibile | G7: i punti percepibili sono un contratto; si rimisura il banco quando cambiano |
| Produzione degli asset lenta o incoerente | M3 si blocca | Decisioni D-19 e D-20 prese presto; stile e pipeline fissati prima del primo modello |
| Prestazioni con molti attori | Scatti nelle scene di gruppo | G9: budget e scenario di carico dalla M1 |
