# The Pale Stitch — Piano dei task agentici

| | |
|---|---|
| Versione del documento | 1.7 |
| Data | 8 dicembre 2026 |
| Stato del software | 0.0.1 + M0 (iterazioni 1 e 2, integrate in `feature/prologue`) + M1 in corso (branch `milestone/m1-fondamenta-modulari`) |
| Documenti collegati | [Roadmap](ROADMAP.md) · [Backlog](BACKLOG.md) · [Architettura](tech/ARCHITECTURE.md) · [Technical Guide](tech/TECHNICAL_GUIDE.md) · [Design](design/01-prologo-video-schermate.md) · [Changelog](../CHANGELOG.md) |

Il [Backlog](BACKLOG.md) dice **che cosa** c'è da fare. Questo piano dice **in che ordine**, **come** viene eseguito ogni task da Claude in modo agentico, e **quali decisioni** servono dal committente prima di ciascun blocco di lavoro.

---

## 1. Modello operativo

### 1.1 Ruoli

| Ruolo | Chi | Responsabilità |
|---|---|---|
| Committente e Architetto primario | Valerio | Decisioni di design, di prodotto e di stack, playtest, accettazione; **merge delle milestone nelle feature pubblicate e in `develop`**, rilasci su `main`. Tutti gli rendono conto |
| Project Manager | Claude su claude.ai (Project) | Ordini di lavoro; revisione e **merge dei passi (`sub/…`) nel task e dei task completi nella milestone**; verify del task integrato con le partite di riferimento Linux; Changelog consolidato dai briefing; Piano, Backlog, nota di ripresa, briefing al committente; revisione su richiesta delle partite automatiche, con osservazioni critiche ai Team Leader. Stack e software aggiuntivo si decidono solo tra committente e PM |
| Team Leader | Claude Code sul PC del committente, con i subagenti di `.claude/agents/` (`gameplay-ia`, `kit-di-livello`, `qualita`), ciascuno nel suo worktree | Fa eseguire i passi dell'ordine: ogni subagente consegna un branch `sub/…` pushato con il suo briefing, `qualita` verifica ogni passo; consegna il rapporto. Non decide, non introduce strumenti, non unisce branch: se serve una scelta si ferma e la scrive nel rapporto. Regole in [`CLAUDE.md`](../CLAUDE.md) |

Dal 28 novembre 2026 (M1.6 in poi) il **canale** tra Project Manager e Team Leader è il repository: ordine in `docs/tasks/M<n>.<k>/ORDINE.md` sul branch del task, un branch `sub/…` con il suo briefing per ogni passo, rapporto sul branch `sub/m<n>.<k>/team-leader` ([come funziona](tasks/README.md), branch nella Guida §28.1). I permessi del Team Leader e dei subagenti sono in `.claude/settings.json`. Un task è completo quando tutti i suoi passi sono uniti e verificabili; una milestone quando lo sono tutti i suoi task.

### 1.2 Ciclo di un task

Ogni task del piano segue lo stesso ciclo:

```mermaid
flowchart LR
    A["Cancello decisioni<br/>(se il task ne ha)"] --> B["Analisi<br/>misure sullo stato attuale"]
    B --> C["Implementazione<br/>su branch dedicato"]
    C --> D["Verifica automatica<br/>build, test, scenari"]
    D -->|fallisce| C
    D --> E["Documentazione<br/>Guida, Architettura,<br/>Backlog, Changelog"]
    E --> F["Consegna<br/>rapporto + checklist<br/>di playtest"]
    F --> G{"Playtest del<br/>committente"}
    G -->|accettato| H["Merge e chiusura<br/>della voce di backlog"]
    G -->|osservazioni| C
```

1. **Cancello decisioni.** Se il task dipende da una decisione aperta (§4), Claude non parte finché non c'è la risposta. Le decisioni di una milestone vengono chieste tutte insieme, all'inizio della milestone.
2. **Analisi.** Prima di cambiare il comportamento, Claude lo misura (scenari automatici, mappe di raggiungibilità, valori dal vivo). Il rapporto di consegna riporta il prima e il dopo.
3. **Implementazione** sul branch del task, `task/m<n>.<k>-<nome>`, nato dalla milestone `milestone/m<n>-<nome>` (Guida §28.1), toccando solo ciò che il task richiede.
4. **Verifica automatica.** Compilazione senza errori né avvisi, test unitari, scenari di gioco senza finestra, test di giocabilità (dall'iterazione 2). Un task non si consegna con una verifica rossa.
5. **Documentazione nello stesso task:** Technical Guide e Architettura se cambia un algoritmo o la struttura (Team Leader), stato della voce nel Backlog, riga nel Changelog, quadro di avanzamento (Project Manager, dalle proposte del rapporto). La documentazione non resta indietro rispetto al codice.
6. **Consegna:** riepilogo breve, numeri misurati, istruzioni di playtest (che cosa provare, che cosa aspettarsi).
7. **Playtest e accettazione** del committente. Le osservazioni diventano correzioni nello stesso task o nuove voci di backlog.

### 1.3 Definizione di "fatto"

Un task è chiuso quando:

- [ ] i criteri di accettazione della voce di backlog sono verificati;
- [ ] la compilazione dà 0 errori e 0 avvisi;
- [ ] i test automatici esistenti passano e quelli nuovi coprono la modifica (dall'iterazione 1);
- [ ] i test di giocabilità rispettano le soglie (dall'iterazione 2);
- [ ] documentazione, Backlog e Changelog sono aggiornati;
- [ ] il committente ha accettato il playtest.

### 1.4 Regole

- **Una voce di backlog, un commit** (o una piccola serie), con messaggio `tipo(ID): descrizione`.
- **Le scene si modificano in modo mirato.** Da ora in poi le scene `.tscn` sono la fonte di verità: Claude applica modifiche puntuali e non rigenera interi file. Così le modifiche fatte dal committente nell'editor non vanno perse.
- **Nessuna modifica nascosta.** Ogni cambiamento di comportamento percepibile in gioco compare nel rapporto di consegna e nel Changelog.
- **Numeri misurati, non stimati.** Bilanciamento e difficoltà si giudicano con i test di giocabilità (CR-027), poi con il playtest.

---

## 2. Milestone e task

**Dal 28 novembre 2026 il lavoro si pianifica per milestone e task, non più per iterazioni** (scelta del committente: dà un controllo più fine sullo stato di avanzamento). Una **milestone** è un obiettivo verificabile della [Roadmap](ROADMAP.md) §4, con un criterio di uscita; un **task** è un'unità di lavoro consegnabile da sola, con stato, stima e verifica. Gli identificativi dei task sono `M<milestone>.<numero>` (es. M1.2). Le iterazioni 1 e 2, già chiuse, restano nel registro con i loro task T-1.x e T-2.x e formano la milestone M0.

| Milestone | Obiettivo | Voci | Stima | Decisioni ancora aperte | Stato |
|---|---|---|---|---|---|
| **M0** | Furtività credibile (ex iterazioni 0, 1, 2) | CR-021 · FIX-001…012 · CR-022, CR-012, CR-008, CR-011, CR-020 · CR-023, 024, 027, CR-026 (perlustrazione) · FIX-015 | — | — | Accettata nel playtest del 28 novembre 2026; le voci dell'iterazione 2 si chiudono con M1 |
| **M1** | **Fondamenta modulari** | CR-028…CR-032, CR-010, CR-025, CR-026 (resto), CR-034 (prima parte), CR-035, CR-014 (parte), FIX-007, FIX-013 | 3–4 settimane | nessuna (D-16…D-19, D-21 prese il 28 novembre 2026) | **Mergiabile** il 13 dicembre 2026: otto task su otto nella milestone, criteri d'uscita misurati (partite identiche, due guardie che si passano l'allarme, sentinella solo dati, test d'architettura verdi); chiusura dopo il playtest, le partite Linux dei cortili e il prospetto |
| **M2** | Prologo completo | CR-001, CR-014 (resto), CR-003, CR-004, CR-002, CR-007 (prima parte) | 4–6 settimane | D-01 (D-11 presa l'8 dicembre 2026: [Design n. 4](design/04-prologo-interni.md), fette P1–P4; aggiungere CR-050 e i punti di salvataggio di CR-006); D-35, D-36 | **Aperta** il 13 dicembre 2026 (`milestone/m2-prologo-completo`); [piano dei task](tasks/M2/PIANO.md) approvato; ordini da completare (STATO di M2) |
| **M3** | Corpi veri, dopo M2 (una milestone di codice alla volta, [ciclo di vita](MILESTONES.md)) | CR-019, CR-033 | dipende dagli asset | D-25, D-26 | Da dettagliare a fine M2 |
| **M4** | Capitolo 1 «Il debito» ([Design n. 5](design/05-capitolo-1.md)) | CR-051…CR-055, CR-005, CR-018, CR-050 (resto), CR-002 (fogne) | da dettagliare | D-31…D-34 prese il 12 dicembre 2026; nomi dei personaggi | Pre-produzione in corso (trattamento v0) |
| **M5** | Il bestiario | CR-036, CR-015 (resto), CR-034 (resto) | da dettagliare | da definire a fine M4 | — |
| **M6** | Prodotto | CR-006, CR-009, CR-011 (parte 2), CR-013, CR-016, CR-017, NTH-001, NTH-002, NTH-010 | da stimare | D-12, D-13, D-14 | — |

Le milestone seguono le tracce parallele della Roadmap, con i guardrail G1–G11. Le stime sono giornate di lavoro di sviluppo, esclusi asset artistici e audio. I task di una milestone si dettagliano alla fine della precedente.

```mermaid
flowchart LR
    M0["M0 · furtività<br/>credibile"] --> M1["M1 · fondamenta<br/>modulari"]
    M1 --> M2["M2 · prologo<br/>completo"]
    M1 --> M3["M3 · corpi veri"]
    M2 --> M4["M4 · bestiario"]
    M3 --> M4
    M4 --> M5["M5 · prodotto"]
```

### 2.1 Quadro di avanzamento

Ogni task ha il suo branch `task/m<n>.<k>-<nome>`; dopo il playtest il committente lo unisce a `milestone/m<n>-<nome>` (Guida §28.1).

Stati di un task: **Da fare** → **In corso** → **In verifica** (consegnato, verify verde, attende il playtest) → **Chiuso** (accettato dal committente). Un task *Bloccato* indica in nota la decisione o il task che lo blocca. Il quadro si aggiorna nello stesso commit del task.

**M1 · Fondamenta modulari** — aggiornato al 28 novembre 2026

| Task | Titolo | Stato | Stima | Consegna | Note |
|---|---|---|---|---|---|
| M1.1 | Partite di riferimento | Chiuso | ½ g | 28 nov 2026 · `33e1d35` | Ha fatto emergere FIX-016, corretto. Banco: 92 % su 50 semi. Accettato nel playtest del 28 novembre 2026 |
| M1.2 | Test d'architettura e cartelle | Chiuso | 1½ g | 28 nov 2026 · `0994039` | 7 regole d'architettura nel verify; partite di riferimento identiche. Accettato nel playtest del 28 novembre 2026 |
| M1.3 | Attore a componenti | Chiuso | 4 g | 28 nov 2026 · `aef5c36` | Partite identiche, banco 92 %; FIX-013 prima parte (meta riassegnata solo se cambia). Accettato nel playtest del 28 novembre 2026 |
| M1.4 | Archetipi come dati | Chiuso | 1½ g | 28 nov 2026 · `56c2bd6` | `watchman.tres` e tre profili; validazione; partite identiche, banco 92 %. Con `.editorconfig` e controllo dei rientri. Accettato nel playtest del 28 novembre 2026 |
| M1.5 | Percezione per contratto ed eventi | Chiuso | 2 g | 28 nov 2026 · `164dbb0` | `IPerceivable`, `GameEvents`, ciclo Player↔LevelKit rotto; partite identiche, banco 92 %. Accettato nel playtest di controllo del 28 novembre 2026: nulla è cambiato |
| M1.6 | Allerta a livelli e ronda estesa, parametriche su difficoltà e avanzamento | Chiuso | 4 g | 8 dic 2026 · `7c12100` | Ordine approvato il 5 dicembre 2026 (D-22), revisione 3 l'8 dicembre. Passi 1–6 uniti dal PM, passo 9 dal Team Leader (D-29). `verify` Linux verde (292 test, 162 controlli, partite identiche); banco 92 % a *normale*, negligenti 0 %. A4 a *difficile* con avanzamento 1 accettato come stallo (nota in CR-037). Playtest accettato l'8 dicembre 2026. Subagenti ~5 h 34 min, ~1,28 M token
| M1.7 | Due guardie, allarme condiviso, sentinella solo-dati | **Unito nella milestone** il 12 dic 2026 (`c96c238`); verifica finale ACCETTABILE; playtest alla chiusura di M1 | 2½ g | — | **Ordine approvato l'8 dicembre 2026** (corsia Gameplay, Team Leader A; scelte S1–S6). M1.6 è nella milestone: parte ora. Prologo identico; cortile di prova in `dev/`. Poi **consegna per playtest** (gameplay nuovo) |
| M1.8 | Kit di livello, tempo fisico e scena visiva separata | **Unito nella milestone** il 12 dic 2026 (`b800039`); verify Linux verde, partite identiche; playtest alla chiusura di M1 | 2½ g | — | **Ordine approvato l'8 dicembre 2026** (corsia Livelli, Team Leader B; scelte S1–S5). Parte subito dalla milestone. Prima coppia parallela con M1.7 (D-30): tempi e costi misurati |

Avanzamento: **6 di 8 task chiusi**, circa 13½ giornate su 18½ stimate (M1.6 passa da 3 a 4 giornate, D-22; M1.8 da 2 a 2½ per la scena visiva separata). Pausa prima di M1.6: vedi il [Briefing](BRIEFING.md). Prima di M1.6, impianto del Team Leader (`task/m1-impianto-team-leader`), unito alla milestone il 28 novembre 2026.


**M2 · Il prologo completo** — aggiornato al 26 dicembre 2026 (piano in [`tasks/M2/PIANO.md`](tasks/M2/PIANO.md), stato in `docs/tasks/STATO.md` della milestone)

| Task | Titolo | Stato | Stima | Consegna | Note |
|---|---|---|---|---|---|
| M2.4 | Casa del mercante in graybox | **Unito nella milestone** il 13 dic 2026 (`5e559b8`); playtest da fare | 4½ g | 13 dic 2026 | Team Leader B in cloud: contratto `LevelAttempt`/`LevelSection`/`InteriorZone` (ADR-023), kit modulare (7 moduli), casa a due piani (128 moduli), momento E, abbaino; 478 test, 391 controlli; strada e cortile identici; qualità ≈ 24 % |
| M2.6 | Punti di controllo | **Unito nella milestone** il 13 dic 2026 (`4a4e7d0`); playtest e `verify.ps1` sul PC da fare | 1½ g | 13 dic 2026 | Team Leader A in cloud: `verify --quick`, `net10.0` (D-45), memoria in `Core.Checkpoints` (ADR-024, D-41), ogni sezione è un punto di controllo; 430 test, 303 controlli; partite identiche; qualità ≈ 29 % |
| M2.9 | Sensi su più piani, `NoiseBus`, sotto-scene visive | **Unito** il 13 dic 2026 (`0f239fc`); playtest da fare | 2 g | 13 dic 2026 | Team Leader A in cloud; partite identiche |
| M2.1 | Lookdev procedurale | **Unito** il 13 dic 2026 (`113d452`); **stile da approvare** sul PC (domande Q1–Q3) | 3½ g | 13 dic 2026 | Team Leader C in cloud; ADR-025 |
| M2.10 | Suono minimo | **Unito** il 13 dic 2026 (`3c459ea`); ascolto in cuffia da fare | 2 g | 13 dic 2026 | Team Leader B in cloud; CR-062 per i suoni residenti |
| M2.11 | Interni visibili in graybox | **Unito** il 16 dic 2026 (`7610e13`) | 1 g | 16 dic 2026 | Non previsto dal piano: senza, la casa non si giocava |
| M2.12 | Salvataggio su disco e «Riprendi» (D-46) | **Unito** il 16 dic 2026 (`37b71ec`); A3 con le guardie da rifare | 1 g | 16 dic 2026 | Team Leader D sul PC-1 |
| M2.13 | Muri a zoccolo negli interni | **Unito** il 19 dic 2026 (`ed8cd49`) | ½ g | 16 dic 2026 | Pavimento nascosto 94 % → 28,5 % |
| M2.5 | Trappola (F) e banco per sezioni | **Unito** il 19 dic 2026 (`71b4fdc`); partite Windows da registrare | 3 g → 5 g | 16 dic 2026 | Quattro revisioni (FIX-020, imposta forzata, guardie vicine, scena di tensione); la prova vera è CR-060 |
| M2.2 · M2.3 | Regia · Prologo vestito | Ordini approvati, §4 da riscrivere dal PM; partono dopo l'approvazione dello stile M2.1 | 3 · 4 g | — | Team Leader C |
| M2.7 | Fuga dai tetti: il percorso, senza nemici (G0–G5) | **Unito** il 26 dic 2026 (`50c8955`); playtest sulla milestone da fare | 4 g | 26 dic 2026 | Team Leader B sul PC-1; qualità 68 % del tempo (difetto dei banchi) |
| M2.8 | La serva che dorme | **Chiuso** il 28 dic 2026 ([rapporto](tasks/M2.8/RAPPORTO.md)) | 2 g | — | Gameplay (A), in cloud |
| M2.14 | Frecce, salute, arcieri, inseguitori, banco di G | **Unito** il 26 dic 2026 (`fc1e746`); playtest e misura sul PC da fare | 3½ g | 26 dic 2026 | Gameplay (A), in cloud |
| M2.15 | Grasso, grondaia, Banchi delle Erbe, chiusino (G6–G8) | **Unito** il 27 dic 2026 (`d9ad525`); playtest da fare | 2 g | 27 dic 2026 | Livelli (B), in cloud |
| M2.16 | Il Canale: pianta, acqua, trappole (H) | **In rifacimento** (revisione 4, D-66), 4 g. [Design n. 9](design/09-fogne-e-fiume.md); con M2.19 (diga), M2.20 (bastone e ratti), M2.21 (riva, resa, cella): 12½ g in tutto | 3 g | — | Livelli (B) |
| M2.17 | Tetti che si leggono (D-57, D-58) | **Unito** il 26 dic 2026 (`3c859f8`); A6 sul PC | 1½ g | 26 dic 2026 | Resa (C), in cloud |
| M2.18 | Il Topo di Tetto è di casa sui tetti (D-59) | **Unito** il 27 dic 2026 (`151245a`) | ½ g | 27 dic 2026 | Gameplay (A), in cloud |
| M2.20 | Bastone, ratti, spada | **Chiuso** il 31 dic 2026 ([rapporto](tasks/M2.20/RAPPORTO.md)) | 3 g | — | Gameplay (C), in cloud |
| M2.22 | La serva si deve notare (playtest del 31 dic) | **Chiuso** il 31 dic 2026 ([rapporto](tasks/M2.22/RAPPORTO.md)) | ½ g | — | Gameplay (A), in cloud |
| M2.23 | I difetti visti nel video | **Chiuso** | 1 g | — | Livelli (C), in cloud |
| M2.24 | La trappola si chiude davvero | Pronto | 2 g | — | Gameplay (A) |
| M2.25 | Tetti e mercato: suono, corpo, conseguenze | **In corso**, parte 1 | 3 g | — | Livelli (C) |

Avanzamento: **19 task chiusi su 25** (con M2.19–M2.21 aggiunti il 27 dicembre 2026, D-60). In corso M2.16, M2.19, M2.24 e M2.25; M2.2 e M2.3 in attesa.

---

## 3. Schede dei task

### Iterazione 1 — Correttezza, comandi e strumenti di verifica

**Perché per prima.** L'iterazione 2 riscrive la percezione delle guardie e va tarata con precisione. Per farlo servono un'IA senza difetti noti, un pannello che mostri coni, raggi e valori, e test automatici che dicano se una modifica ha peggiorato qualcosa.

#### T-1.1 · Correzioni rapide

| | |
|---|---|
| Voci | FIX-001, FIX-003, FIX-004, FIX-006, FIX-010, FIX-011, FIX-012 |
| Dipende da | — |
| Stima | 1 giornata |

**Passi.** Maschere di collisione giocatore/guardia; calcolo del sospetto all'udito; due canali nell'HUD (istruzioni di contesto e notifiche); un solo punto per la formula del mascheramento; tween dei suggerimenti con `Kill()`; rimozione del codice inutilizzato; rinomina `Variant` → `Dye`.

**Verifica automatica.** Scenario: il giocatore cammina contro la guardia ferma e non la attraversa. Scenario: campana durante la serratura, al termine le istruzioni sono di nuovo visibili. Test unitario del sospetto (FIX-003).

**Playtest.** Prova a passare attraverso la guardia; scassina mentre suona la campana.

#### T-1.2 · Furtivo a interruttore

| | |
|---|---|
| Voci | CR-022 (chiude anche FIX-005), FIX-009 |
| Dipende da | D-03, D-04 |
| Stima | ½ giornata |

**Passi.** Andatura scelta dal giocatore come stato persistente; C e Ctrl alternano il furtivo; Shift secondo D-04; stato "in azione" separato dall'andatura con il fattore di visibilità deciso in D-03. Nei testi del tutorial i nomi dei tasti diventano segnaposto riempiti con i tasti reali (FIX-009), così il cambio dei comandi non li rende falsi. Aggiornamento della tabella comandi in README, Design e Guida §8.5 e §18.

**Verifica automatica.** Test di input simulato: pressione e rilascio di C → furtivo attivo; seconda pressione → disattivo; serratura iniziata e annullata → andatura ripristinata.

**Playtest.** Attraversa la strada in furtivo senza tenere premuto nulla; prova la corsa partendo dal furtivo.

#### T-1.3 · Fondamenta di verifica

| | |
|---|---|
| Voci | CR-012, CR-011 (prima parte) |
| Dipende da | D-02 |
| Stima | 2 giornate |

**Passi.**
1. `global.json` per l'SDK 10.
2. Progetto di test xUnit per la logica pura: formule del personaggio, mascheramento, sospetto (estratto in funzioni pure dove serve).
3. **Banco di scenari**: un runner che avvia il gioco senza finestra, esegue uno script di input e controlla dei risultati. È la formalizzazione degli scenari già usati nelle analisi del 21 novembre 2026 (inseguimento della guardia, mappa di raggiungibilità).
4. La **mappa di raggiungibilità** diventa uno strumento del repository: si lancia su un livello e produce l'immagine dell'area calpestabile e un numero di m² da confrontare con quello atteso.
5. Uno script unico `verify` che esegue compilazione, test e scenari e produce un rapporto.

**Fuori da questo task:** la CI su GitHub Actions (seconda parte di CR-011), rimandata all'iterazione 5 a meno che D-02 non la anticipi.

#### T-1.4 · Pannello di debug e costanti dei layer

| | |
|---|---|
| Voci | CR-020, CR-008 |
| Dipende da | — |
| Stima | 1½ giornate |

**Passi.** Tasto F3 nelle build di debug: coni visivi e sospetto delle guardie, raggi di rumore, raycast di luce e vista disegnati nel mondo, valori numerici dell'esposizione. Classe `PhysicsLayers` con test che la confronta con `project.godot`.

**Playtest.** Gioca il prologo con F3 attivo e verifica che ciò che vedi coincida con ciò che succede.

#### T-1.5 · Fluidità visiva

| | |
|---|---|
| Voci | FIX-002, FIX-008 |
| Dipende da | — |
| Stima | ½ giornata |

**Passi.** Interpolazione fisica attivata; reset dell'interpolazione al ricomincio del livello; `SceneRouter` con coda dell'ultima richiesta e `try/finally`.

**Playtest.** Su un monitor oltre i 60 Hz, cammina in linea retta osservando lo sfondo.

**Fine iterazione 1:** rilascio `0.1.0`.

#### Avanzamento dell'iterazione 1

| Task | Stato | Note |
|---|---|---|
| T-1.1 | In verifica | |
| T-1.2 | In verifica | Andatura *Immobile* durante le azioni |
| T-1.3 | In verifica | Test con un esecutore in stile xUnit senza pacchetti (l'ambiente di Claude non raggiunge NuGet, ADR-011); scenari a `--fixed-fps 144` per riprodurre un monitor veloce |
| T-1.4 | In verifica | |
| T-1.5 | In verifica | Il banco ha trovato un difetto nuovo, FIX-014, corretto nello stesso task |

**Osservazione del primo playtest (21 novembre 2026).** Personaggio fermo, in piedi e in luce a circa 2 m di fianco alla guardia, durante la campana: non viene scoperto. È lo scarto già misurato prima dell'iterazione (fuori dal cono di 76°, oltre 1,3 m, fermo e quindi silenzioso, passi comunque coperti dalla campana). Non è una regressione: lo correggono CR-023…CR-026 nell'iterazione 2, ed è il primo percorso negligente che il banco di giocabilità (T-2.1) deve far fallire.

Esito della verifica: **VERIFY GREEN**, compilazione senza avvisi, 44 test unitari, 37 controlli in 11 scenari, nessun errore o avviso del motore nel log. Le modifiche dei cinque task toccano in parte gli stessi file (`Hud`, `PlayerController`, `PrologueLevel`): spezzarli per task avrebbe prodotto commit intermedi che non compilano. Sul branch dell'iterazione ci sono quindi tre commit, ciascuno compilabile: il codice di gioco (T-1.1, T-1.2, T-1.4, T-1.5), la verifica automatica (T-1.3) e la documentazione, con gli Id di tutte le voci nei messaggi. Il rilascio `0.1.0` segue il playtest e il merge del committente.

### Iterazione 2 — "Nessuna stupidità": guardie credibili

**Obiettivo misurabile.** Il percorso di riferimento del prologo riesce nella percentuale fissata da D-09; i percorsi negligenti, compreso "fermo in piedi dietro la guardia", falliscono.

#### T-2.1 · Banco di giocabilità

| | |
|---|---|
| Voci | CR-027 |
| Dipende da | T-1.3, D-09, D-10 |
| Stima | 1½ giornate |

**Passi.** Percorsi scritti come sequenze di marcatori e comandi nel livello (un percorso di riferimento, almeno tre negligenti); esecuzione ripetuta con semi casuali diversi; rapporto con percentuale di successo, tempo medio, punto in cui si viene scoperti. **Viene fatto per primo** e lanciato anche sull'IA attuale, così ogni task successivo mostra di quanto ha spostato i numeri.

#### T-2.2 · Percezione per parti del corpo

| | |
|---|---|
| Voci | CR-023 |
| Dipende da | T-2.1 |
| Stima | 2 giornate |

**Passi.** Sette punti del corpo che seguono la postura; esposizione alla luce per punto; raycast di vista per punto; regola di D-05: busto in luce nel cono → allarme istantaneo; arti in luce → forte sospetto, con tempo di reazione e brusche girate di testa verso vicoli e nascondigli. Aggiornamento della Guida §20 e §22 con algoritmo ed esempi numerici nuovi.

#### T-2.3 · Visione periferica, sguardi e allerta

| | |
|---|---|
| Voci | CR-024, CR-025 |
| Dipende da | T-2.2, D-06, D-07 |
| Stima | 2½ giornate |

**Passi.** Cono periferico; sguardi spontanei con frequenza governata dall'allerta e dal tempo; preavviso visibile prima di ogni rotazione; livello di allerta per guardia secondo D-07. Il generatore casuale è unico per livello e il suo seme viene registrato (D-10).

#### T-2.4 · Ronda adattiva

| | |
|---|---|
| Voci | CR-026, FIX-013 |
| Dipende da | T-2.3, D-08 |
| Stima | 1½ giornate |

**Passi.** Comportamenti per livello di allerta; ronda estesa e punti di perlustrazione (marcatori nel livello o calcolati, secondo D-08); ingresso nei vicoli con la lanterna; meta di navigazione aggiornata solo quando cambia.

#### T-2.5 · Correttezza del tempo fisico e taratura finale

| | |
|---|---|
| Voci | FIX-007 |
| Dipende da | T-2.4 |
| Stima | 1 giornata |

**Passi.** Logica della serratura nel passo fisico; rumori consegnati all'inizio del passo fisico. Poi taratura dei parametri finché il banco di giocabilità rispetta le soglie; rapporto finale con i numeri prima e dopo l'iterazione.

**Playtest dell'iterazione.** Due sessioni: una "da principiante" (il prologo è il tutorial) e una "provocatoria", in cui cerchi di stare fermo vicino alla guardia, di indugiare, di nasconderti sempre nello stesso vicolo.

**Fine iterazione 2:** rilascio `0.2.0`.

#### Avanzamento dell'iterazione 2 (28 novembre 2026)

Il committente ha chiesto di partire da CR-023 e CR-024, aggiungendo dal playtest: cono più lungo, ronda che si allunga quando la guardia è insospettita, e il caso "in piedi a pochi centimetri dietro la cassa".

| Task | Stato | Note |
|---|---|---|
| T-2.1 Banco di giocabilità | In verifica | Quattro percorsi. Fatto dopo T-2.2 e T-2.3 invece che prima: la strategia di riferimento dipende dalla percezione nuova. Il riferimento è la sequenza del committente: 94 % su 50 semi |
| T-2.2 Percezione per parti del corpo | In verifica | Regola D-05 completa |
| T-2.3 Periferia, sguardi e allerta | In verifica, senza l'allerta | Periferia, presenza, sguardi con preavviso e seme. Il livello di allerta (CR-025, D-07) passa a M1.6, sopra la nuova struttura |
| T-2.4 Ronda adattiva | In parte | Perlustrazione dei nascondigli dopo un'indagine. Ronda estesa → M1.6, FIX-013 → M1.3 |
| T-2.5 Tempo fisico e taratura | Spostato | La taratura per D-09 non serve più (D-15); FIX-007 passa a M1.8, la ritaratura a M1.6 |

Fuori piano: FIX-015 (navigazione) trovato e corretto; lanterna della guardia ridotta a una lanterna a candela (raggio 4,5 m, energia 1,3), perché a 6,5 m illuminava chiunque le stesse attorno a 4–5 m.

**Numeri.** Prima: un personaggio fermo accanto alla guardia o dietro la cassa non veniva mai scoperto. Dopo: allarme in 0,65 s e 0,95 s, sempre preceduto dal preavviso di 0,6 s. Banco di giocabilità: percorsi negligenti 0 su 10 ciascuno; percorso di riferimento **94 % su 50 semi** con la sequenza del committente (la prima strategia di Claude, con i barili, si fermava al 58 %).

**Playtest del 28 novembre.** Accettata la guardia nuova («più volte sono stato beccato con atteggiamenti stupidi»). Iterazione 1 chiusa. La sequenza vincente trovata dal committente è diventata il percorso di riferimento del banco.

---

### M1 — Fondamenta modulari

#### Dichiarazione di avvio (28 novembre 2026)

**Obiettivi.**
1. Il comportamento della guardia diventa una **composizione di componenti riusabili** con un cervello a stati (D-16), e i suoi numeri diventano **dati** (D-17).
2. Il codice condiviso è **separato** dal prologo e la separazione è **verificata** a ogni `verify` (D-18).
3. Ogni rifacimento è **dimostrabilmente innocuo**: le partite di riferimento restano identiche (D-21).
4. Sopra le fondamenta tornano il gameplay (allerta a livelli, ronda estesa) e la prima prova di riuso (due guardie, una sentinella solo-dati).

**Aspettative (che cosa vedrai alla fine).**

| Per te | Come lo verifichi |
|---|---|
| Il prologo si gioca **esattamente come oggi** fino a M1.5 | Partite di riferimento identiche; un playtest veloce |
| Una guardia più "nervosa" quando ha avuto motivo di esserlo (M1.6) | Playtest; banco a 50 semi ancora ≥ 80 % |
| Una scena di prova con due guardie che si passano l'allarme e una sentinella (M1.7) | F3 nella scena di prova |
| Nell'Inspector, un file `watchman.tres` con tutti i numeri della guardia | Lo apri e cambi un valore |
| Cartelle `shared/` e `levels/prologue/` | FileSystem dell'editor |

Cosa **non** vedrai: nessun cambio grafico, nessun cambio al livello del prologo, nessun nuovo nemico giocabile.

**Macro-attività e parallelismo.**

```mermaid
flowchart LR
    A1["M1.1 Partite di riferimento"] --> A2["M1.2 Test d'architettura<br/>e cartelle"]
    A2 --> A3["M1.3 Attore a componenti"]
    A2 --> A8["M1.8 Kit di livello<br/>e FIX-007"]
    A3 --> A4["M1.4 Archetipi come dati"]
    A3 --> A5["M1.5 IPerceivable ed eventi"]
    A4 --> A6["M1.6 Allerta e ronda estesa"]
    A5 --> A7["M1.7 Due guardie e sentinella"]
    A6 --> A7
```

| Corsia | Task | Può andare in parallelo con |
|---|---|---|
| Fondamenta | M1.1 → M1.2 | — (blocca il resto: sono le protezioni) |
| Attori | M1.3 → M1.4 | M1.8 (tocca il livello, non gli attori) |
| Contratti | M1.5 | M1.4 (file diversi, stessa base M1.3) |
| Livello | M1.8 | M1.3…M1.5 |
| Gameplay | M1.6 → M1.7 | — (cambiano le partite: si fanno da sole, dopo i rifacimenti) |
| Documentazione | Guida §22, §26, Architettura §6–§13 | ogni task, nello stesso commit |

Consegne intermedie per il playtest: dopo M1.5 (verifica che nulla sia cambiato) e dopo M1.7 (gameplay nuovo).

**Avanzamento.** Nel [quadro di avanzamento](#21-quadro-di-avanzamento).

**Perché adesso.** CR-025 (allerta) e il resto di CR-026 (ronda estesa) sono esattamente il codice che il rifacimento sposta nei componenti: scriverli prima dentro `Watchman.cs` vorrebbe dire scriverli due volte (Roadmap §5). L'ordine dei task è vincolante: **prima le protezioni (M1.1, M1.2), poi i rifacimenti (M1.3…M1.5), poi il gameplay nuovo (M1.6, M1.7)**.

**Regola della milestone.** I task M1.2…M1.5 sono rifacimenti puri: le partite di riferimento devono restare **identiche, seme per seme** (G2). Se un task cambia anche una sola partita, o il cambiamento è un difetto, o diventa un task di gameplay a parte, consegnato e spiegato.

#### M1.1 · Partite di riferimento

| | |
|---|---|
| Voci | CR-028 |
| Dipende da | D-21 |
| Stima | ½ giornata |

**Passi.** Il banco salva, per ogni percorso e seme, l'esito e la "storia" del tentativo (fasi, tempi arrotondati, causa) in `dev/golden/*.json` nel repository; il `verify` li confronta. Un comando rigenera i file quando un cambiamento di gameplay è voluto e accettato.

#### M1.2 · Test d'architettura e struttura delle cartelle

| | |
|---|---|
| Voci | CR-029, CR-032 |
| Dipende da | D-18, M1.1 |
| Stima | 1½ giornate |

**Passi.** Test che scandisce sorgenti e scene: `Rules` senza Godot; `shared/` senza riferimenti a `levels/`; nessun `res://levels/` usato da `shared/`. Spostamento dei file nella struttura dell'Architettura §13.9, conservando i `.uid`. Aggiornamento della Guida (§26 ricette, percorsi).

#### M1.3 · L'attore a componenti

| | |
|---|---|
| Voci | CR-030, FIX-013 |
| Dipende da | D-16, M1.2 |
| Stima | 4 giornate |

**Passi.** `Actor` e i componenti dell'Architettura §13.3; `Brain` con metodo modello; stati `Patrol`, `Investigate`, `Search`, `Alarm` come classi; `WatchBrain`. `Watchman.tscn` diventa una composizione. La meta di navigazione si aggiorna solo quando cambia (FIX-013, che non cambia le partite se fatto con la soglia giusta: altrimenti va separato). Guida §22 riscritta per componenti.

#### M1.4 · Archetipi come dati

| | |
|---|---|
| Voci | CR-031 (e prima parte di CR-009 per lo schema delle risorse) |
| Dipende da | D-17, M1.3 |
| Stima | 1½ giornate |

**Passi.** `SenseProfile`, `GazeProfile`, `ArchetypeDef` come `[GlobalClass]`; `watchman.tres` con i valori di oggi; validazione all'avvio; test che confronta i valori della risorsa con quelli documentati.

#### M1.5 · Percezione per contratto ed eventi

| | |
|---|---|
| Voci | CR-010 |
| Dipende da | M1.3 |
| Stima | 2 giornate |

**Passi.** `IPerceivable` al posto del riferimento diretto a `PlayerController`; `GameEvents` tipizzati (sospetto cambiato, sguardo iniziato, allarme, obiettivo); l'HUD ascolta gli eventi invece di interrogare; si rompe il ciclo `Player` ↔ `World`.

#### M1.6 · Allerta a livelli e ronda estesa

| | |
|---|---|
| Voci | CR-025, CR-026 (resto), FIX-013 (seconda parte), NTH-003 (solo i dati) |
| Dipende da | M1.3, M1.4, D-22 |
| Stima | 4 giornate |

**Passi.** `AwarenessComponent` con i quattro livelli di D-07 e le regole in `Rules/AwarenessRules` (test); l'allerta governa frequenza degli sguardi, coni, tappe aggiuntive della ronda, ingresso nei vicoli. Profilo di difficoltà e avanzamento (D-22): tempi di reazione, ricognizione e inquietudine parametrici sul grado scelto e sull'avanzamento nel gioco. **È un cambiamento di gameplay**: partite di riferimento rigenerate, banco rimisurato a 50 semi per difficoltà, playtest del committente. Dettaglio nell'ordine `docs/tasks/M1.6/ORDINE.md`.

#### M1.7 · Due guardie, allarme condiviso, una variante solo-dati

| | |
|---|---|
| Voci | CR-034 (prima parte), CR-035 |
| Dipende da | M1.5, M1.6 |
| Stima | 2½ giornate |

**Passi.** `AlertNetwork` (grida sul `NoiseBus` all'ingresso in caccia e all'allarme, contagio a vista di un gradino fino a *sospettoso*, filtro dei passi alleati); `sentry.tres` come prova di variante **solo con dati**, senza `SentryBrain` (S1 dell'ordine); scena di prova `dev/` con due guardie e una sentinella (il prologo non cambia senza una decisione di level design); scenario di carico con 12 guardie e budget di prestazioni.

#### M1.8 · Kit di livello e tempo fisico

| | |
|---|---|
| Voci | CR-014 (prima parte), FIX-007 |
| Dipende da | M1.2 |
| Stima | 2 giornate |

**Passi.** `PatrolRoute`, `SearchPointSet`, `AmbientNoiseSource` (la campana), `TutorialTrigger`, `ObjectiveTracker`, `LockInteraction`; `PrologueLevel` ridotto a collegarli. Scena di gioco e scena visiva separate (`prologue_visual.tscn`, `SceneSeparationTests`). Serratura e campana nel passo fisico (FIX-007), senza modificare `NoiseBus`, per ultimo e dopo la chiusura di M1.6. Dettaglio nell'ordine `docs/tasks/M1.8/ORDINE.md`.

**Chiusura di M1:** rilascio `0.3.0` quando valgono i criteri di uscita della Roadmap §4 e tutti i task sono *Chiusi*.

---

## 4. Registro delle decisioni

Ogni decisione ha una raccomandazione motivata. Le decisioni dell'iterazione imminente vengono chieste in chat; le risposte vengono registrate qui con data.

### Decisioni per l'iterazione 1

Le decisioni D-02, D-03 e D-04 sono state prese il 21 novembre 2026 (vedi "Decisioni prese").

| Id | Decisione | Opzioni | Raccomandazione | Voci |
|---|---|---|---|---|
| **D-02** | Chi esegue i commit git | (a) Claude prepara le modifiche, il committente committa (come ora); (b) Claude committa su branch `feature/<id>`, il committente fa il merge dopo il playtest | **(b)**: storia pulita, una voce per commit, nessun lavoro perso tra un task e l'altro. Richiede di concedere a Claude il permesso di cancellare file nella cartella del progetto, perché git crea e rimuove file di blocco | tutte |
| **D-03** | Visibilità durante un'azione in prima persona (serratura) | (a) neutra, ×1,0; (b) più visibile, ×1,15; (c) meno visibile, ×0,75 (comportamento attuale, involontario) | **(a) neutra**: il rischio dell'azione viene già dal rumore degli attrezzi e dal tempo che passa | CR-022, FIX-005 |
| **D-04** | Furtivo e corsa | (a) tenendo Shift si corre, al rilascio si torna furtivi; (b) Shift annulla il furtivo, al rilascio si cammina | **(a)**: la corsa è un'eccezione consapevole, il furtivo è lo stato scelto | CR-022 |

### Decisioni per l'iterazione 2

Prese il 21 novembre 2026 con le raccomandazioni indicate (vedi "Decisioni prese"). La tabella resta come motivazione.

| Id | Decisione | Opzioni | Raccomandazione | Voci |
|---|---|---|---|---|
| **D-06** | Sguardi spontanei | Preavviso: 0,4 / 0,6 / 0,8 s. Frequenza media da calma: uno ogni 15 / 10 / 6 s, che si dimezza a ogni livello di allerta | **Preavviso 0,6 s, uno ogni 10 s da calma** come punto di partenza, poi taratura con il banco di giocabilità | CR-024 |
| **D-07** | Modello dell'allerta | (a) continuo, da 0 a 1; (b) quattro livelli: *calmo*, *inquieto*, *sospettoso*, *in caccia* | **(b)**: ogni livello ha un comportamento riconoscibile dal giocatore ed è facile da testare | CR-025, CR-026 |
| **D-07b** | L'allerta si vede nell'HUD? | (a) solo dal comportamento della guardia e dal segno sopra la testa; (b) anche un indicatore nell'HUD | **(a)**: coerente con l'HUD minimale e più inquietante | CR-025 |
| **D-08** | Ronda estesa e punti di perlustrazione | (a) marcatori disposti a mano nel livello; (b) calcolati dalla mappa della luce (le zone più buie vicino al percorso) | **(a) per il prologo**: controllo totale del level design; (b) valutabile in seguito per livelli grandi | CR-026 |
| **D-09** | Soglie di "difficile, non impossibile" | Percorso di riferimento riuscito in almeno: 70 / 80 / 90 % dei tentativi; percorsi negligenti riusciti al massimo nel 10 % | **80 % e 10 %**, su 50 tentativi con semi diversi | CR-027 |
| **D-10** | Casualità delle guardie | (a) seme nuovo a ogni tentativo; (b) seme fisso per livello: ogni tentativo identico | **(a)**, con il seme registrato in modo che ogni partita sia riproducibile nei test | CR-024, CR-027 |

### Decisione per la taratura (T-2.5)

| Id | Decisione | Opzioni | Raccomandazione | Voci |
|---|---|---|---|---|
| **D-15** | Come portare il percorso di riferimento dal 58 % all'80 % (D-09) | (a) ammorbidire la guardia; (b) ritoccare il livello; (c) abbassare la soglia; (d) prima misurare la sequenza trovata dal committente | **Chiusa il 28 novembre 2026 con (d):** la sequenza del committente riesce nel 94 %; nessun ritocco | CR-027, T-2.5 |

### Decisioni per M1 e per la roadmap

D-16, D-17, D-18, D-19 e D-21 sono state prese il 28 novembre 2026 con le raccomandazioni (vedi "Decisioni prese"). **D-20 resta aperta.**

| Id | Decisione | Opzioni | Raccomandazione | Voci |
|---|---|---|---|---|
| **D-16** | Modello del comportamento | (a) macchina a stati gerarchica con stati come classi C#; (b) behavior tree (scritto da noi o con un'estensione come LimboAI); (c) utility AI (punteggi per azione) | **(a)**: è l'evoluzione diretta di ciò che funziona oggi, testabile, senza dipendenze. Si rivaluta (b) o (c) con il Negromante, se servirà un comportamento a obiettivi multipli | CR-030 |
| **D-17** | Dove stanno i numeri degli archetipi | (a) risorse Godot `.tres` modificabili nell'editor; (b) codice C#; (c) file JSON | **(a)**: il designer li cambia nell'Inspector, Godot ne gestisce riferimenti e copie, i test li leggono | CR-031, CR-009 |
| **D-18** | Come si fa rispettare la separazione dei moduli | (a) un solo progetto C# con cartelle e namespace, verificati da test d'architettura; (b) più progetti C# (librerie separate) | **(a)**: Godot compila un solo progetto per gioco; i test d'architettura danno lo stesso controllo senza complicare la build. `Rules` è già una libreria di fatto (compilata dai test) | CR-029, CR-032 |
| **D-19** | Stile e pipeline grafica | Stile: (a) low-poly stilizzato, colori smorzati, look da incisione; (b) realistico. Strumenti: Blender → glTF, scheletro umanoide standard di Godot per riusare le animazioni tra corpi | **(a) con Blender, glTF e scheletro umanoide standard**: coerente con la vista isometrica, sostenibile per una produzione piccola, leggibile per il gameplay | CR-019, CR-033 |
| **D-20** (presa il 12 dicembre 2026) | Chi produce modelli, animazioni e suoni | (a) il committente; (b) artista esterno; (c) asset acquistati e adattati; (d) misto | **Misto senza acquisti** (8 dicembre 2026): subagenti per geometria, kit, shader e animazioni riadattate; CC0 per i riempitivi; committente o artista per protagonista, guardia, Negromante e ritratti ([Design n. 2](design/02-resa-grafica-animazione-regia.md) §8) | CR-019, CR-041…CR-045 |
| **D-21** | Quanto devono essere identiche le partite di riferimento | (a) identiche seme per seme nei rifacimenti, tolleranza statistica (±5 punti sul banco) nei cambi di gameplay voluti; (b) solo statistiche | **(a)**: è l'unico modo di dimostrare che un rifacimento non ha cambiato la guardia che hai approvato | CR-028 |

### Decisioni per le milestone successive

| Id | Decisione | Opzioni | Raccomandazione | Quando |
|---|---|---|---|---|
| **D-01** (presa il 12 dicembre 2026) | Edifici che coprono il personaggio | Sagoma attraverso i muri; muri trasparenti attorno al giocatore; tetti e facciate che si scoperchiano negli interni; combinazione | **Sagoma + tetti che si scoperchiano negli interni** | Inizio M2 |
| **D-11** | Sceneggiatura degli interni del mercante (momenti D–G) | Approvazione di uno storyboard che Claude prepara prima di M2 | — | Inizio M2 |
| **D-12** | Salvataggio | Libero; solo a punti di controllo | **Punti di controllo**: in un gioco di furtività il salvataggio libero annulla il rischio | M5 |
| **D-13** | Il volto cambia le reazioni dei personaggi? | Solo estetico; reazioni diverse | Da discutere quando esisteranno personaggi non ostili | M5 |
| **D-14** | Il giocatore esperto può saltare il prologo? | Sì, dal menu; sì, dopo averlo completato una volta; no | **Sì, dopo averlo completato una volta** | A prologo completo |
| **D-23** (presa il 12 dicembre 2026) | Linguaggio visivo dell'incisione | Tratteggio a schermo intero; tratteggio nei materiali guidato dalla luce più finitura leggera; solo low-poly e nebbia | **Tratteggio nei materiali guidato dalla luce** ([Design n. 2](design/02-resa-grafica-animazione-regia.md) §11) | Pre-produzione |
| **D-24** (presa il 12 dicembre 2026) | Griglia del kit modulare | 1 m; 2 m in pianta e 3 m per piano; libera | **2 m e 3 m con sotto-griglia di 0,5 m** | Inizio M2 |
| **D-25** | Fonte delle animazioni | A mano; librerie CC0; Mixamo; motion capture | **CC0 per le comuni, a mano per quelle d'autore** | Inizio M3 |
| **D-26** | Luce indiretta | Solo dinamica; `LightmapGI` con tetto; GI dinamica | **`LightmapGI` con tetto** | Inizio M3 |
| **D-27** (presa il 12 dicembre 2026) | Regia e camera | Codice C# nostro; componente esterno | **Codice nostro** (G11) | Inizio M2 |
| **D-28** (presa il 12 dicembre 2026) | Hardware e qualità di riferimento | — | **PC del committente, 1080p, 60 fps minimi**, da confermare con i dati | Pre-produzione |

### Decisioni prese

| Id | Decisione | Esito | Data |
|---|---|---|---|
| — | Premessa narrativa | Confermata | 21 novembre 2026 |
| — | Nessuna scorciatoia che aggiri la sfida; perimetro chiuso con muri | Adottato come principio di level design (CR-021) | 21 novembre 2026 |
| — | Furtivo a interruttore, corsa tenuta premuta | Requisito (CR-022) | 21 novembre 2026 |
| — | "Difficile, non impossibile, nessuna stupidità degli avversari" | Principio della furtività (Design §6) | 21 novembre 2026 |
| D-02 | Commit git | Claude committa su branch dedicati: dal 28 novembre 2026 `milestone/m<n>-<nome>` e `task/m<n>.<k>-<nome>` (Guida §28.1); prima uno per iterazione, con commit sempre compilabili: vedi l'avanzamento dell'iterazione 1); il committente fa il merge dopo il playtest. Serve il permesso di cancellazione nella cartella del progetto, da chiedere all'avvio dell'iterazione 1 | 21 novembre 2026 |
| D-03 | Visibilità durante un'azione in prima persona | Neutra (×1,0): il rischio viene dal rumore degli attrezzi e dal tempo | 21 novembre 2026 |
| D-04 | Furtivo e corsa | Tenendo Shift si corre; al rilascio si torna nel furtivo scelto | 21 novembre 2026 |
| D-05 | Che cosa succede quando la guardia coglie il personaggio in luce | **Busto in luce nel cono: allarme istantaneo** (con il volto riconosciuto, è game over). **Spalla, braccio o gamba in luce: forte sospetto, non certezza.** La guardia ha un tempo di reazione reale, perché non sa se ha visto un ladro o un bagliore; ma è in tensione, perché deve sorvegliare e non c'è nulla che la distragga. Il sospetto cambia i suoi schemi di ronda, con brusche girate di testa verso vicoli e nascondigli | 21 novembre 2026 |
| D-06 | Sguardi spontanei | Preavviso 0,6 s; in media uno sguardo ogni 10 s da calma, frequenza dimezzata a ogni livello di allerta; poi taratura con il banco di giocabilità | 21 novembre 2026 |
| D-07 | Modello dell'allerta | Quattro livelli: *calmo*, *inquieto*, *sospettoso*, *in caccia* | 21 novembre 2026 |
| D-07b | Allerta nell'HUD | No: si legge solo dal comportamento della guardia e dal segno sopra la testa | 21 novembre 2026 |
| D-08 | Ronda estesa e punti di perlustrazione | Marcatori disposti a mano nel livello (per il prologo) | 21 novembre 2026 |
| D-09 | Soglie di "difficile, non impossibile" | Percorso di riferimento riuscito in almeno l'80 % dei tentativi, percorsi negligenti al massimo nel 10 %, su 50 tentativi | 21 novembre 2026 |
| D-10 | Casualità delle guardie | Seme nuovo a ogni tentativo, registrato per riprodurre la partita | 21 novembre 2026 |
| — | Iterazione 1 | Accettata nel playtest, voci chiuse | 28 novembre 2026 |
| D-15 | Taratura per D-09 | Nessun ritocco: il percorso di riferimento è la sequenza del committente, 94 % su 50 semi | 28 novembre 2026 |
| — | Principio guida | Il gameplay conta più dei dettagli; ogni miglioramento deve esaltare i precedenti. Roadmap con milestone, tracce parallele e guardrail G1–G10 | 28 novembre 2026 |
| — | Strumenti (G11) | Prima Godot; strumenti esterni solo se indispensabili, preferibilmente open source, con scheda di adozione. Agente beta-tester tipo A2A registrato come idea non prioritaria | 28 novembre 2026 |
| D-16 | Modello del comportamento | Macchina a stati gerarchica con stati come classi C#; behavior tree o utility AI da rivalutare con il Negromante | 28 novembre 2026 |
| D-17 | Numeri degli archetipi | Risorse Godot `.tres` modificabili nell'editor | 28 novembre 2026 |
| D-18 | Separazione dei moduli | Un solo progetto C# con cartelle e namespace, verificati da test d'architettura | 28 novembre 2026 |
| D-19 | Stile e pipeline grafica | Low-poly stilizzato, colori smorzati, look da incisione; Blender → glTF; scheletro umanoide standard di Godot. Blender va adottato con la sua scheda all'avvio di M3 | 28 novembre 2026 |
| D-21 | Partite di riferimento | Identiche seme per seme nei rifacimenti; ±5 punti sul banco nei cambi di gameplay voluti | 28 novembre 2026 |
| D-22 | Difficoltà e avanzamento | Il comportamento delle guardie dipende dal grado di difficoltà impostato (*principiante*, *normale*, *difficile*; *normale* finché non c'è il menu, NTH-003) e dall'avanzamento nel gioco (0 nel prologo, 1 a fine gioco). I valori base degli archetipi sono quelli di *normale* a fine gioco; i profili di difficoltà li moltiplicano. Prologo più morbido, difficoltà graduale; taratura soprattutto sui tempi di reazione agli stimoli, poi su pattern di ricognizione sempre più pericolosi, poi sull'inquietudine. D-05, D-06, D-07 e D-07b valgono a ogni grado; i percorsi negligenti falliscono almeno nel 90 % dei casi anche a *principiante*. Numeri nell'ordine M1.6 | 5 dicembre 2026 |
| — | Nota a D-22: lo spavento tiene il gradino | Dopo un'indagine seria la guardia resta nel gradino raggiunto per `1/EventFade` effettivo, poi scende di uno alla volta (deciso dal committente con il Team Leader, confermato nella revisione 3 dell'ordine M1.6) | 8 dicembre 2026 |
| D-29 | Catena di comando dei merge | Il Team Leader aggiorna il task (`pull --ff-only`), ci unisce i `sub/…` verificati (`merge --no-ff`) e ne fa il push; PM e committente la milestone; solo il committente `develop`, feature e `main`. Permessi in `.claude/settings.json`. Decisione dichiarata irrevocabile dal committente | 8 dicembre 2026 |
| D-30 | Lavoro parallelo per corsie | Al massimo 2–3 Team Leader in parallelo, ciascuno in una corsia con proprietà esclusiva (gameplay, livelli e contenuti, resa, piattaforma); partite di riferimento come arbitro della non-interferenza; scena di gioco separata dalla scena visiva; sincronizzazione e arbitrato di PM e committente ([Roadmap §6.1](ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) | 8 dicembre 2026 |
| D-11 | Sceneggiatura degli interni del mercante (momenti D–G) | Approvato lo storyboard del [Design n. 4](design/04-prologo-interni.md): trappola come capro espiatorio per i morti cuciti; registro con il soprannome del giocatore; testa del morto che si gira verso il colletto, candela che si spegne da sola; pianta a due piani con l'abbaino come unica uscita; serva che dorme (fetta P3); arrampicata contestuale per tutti i mestieri (CR-050); incarico con cartello e voce narrante in M2. Lavoro di M2 in quattro fette, P1–P4 | 8 dicembre 2026 |
| D-12 | Salvataggio | Solo a punti di controllo, nessun salvataggio libero. Nel prologo: all'ingresso nella casa del mercante e all'inizio della trappola (momento F). Sistema in CR-006 | 8 dicembre 2026 |
| — | Ordini M1.7 e M1.8 | Approvati con tutte le scelte proposte: M1.8 S1 (scena visiva separata ora), S2 (contratto ronda/nascondigli invariato), S3 (eventi dei componenti, `GameEvents` invariato), S4 (FIX-007 nel kit, `NoiseBus` invariato, ultimo passo), S5 (prima persona istantanea); M1.7 S1 (sentinella solo-dati), S2 (grida in caccia e all'allarme), S3 (contagio a vista fino a *sospettoso*), S4 (budget in raycast nel `verify`, millisecondi solo sul PC), S5 (prologo con una guardia), S6 (`NoiseBus` e `GameEvents` invariati) | 8 dicembre 2026 |
| — | A4 di M1.6 a *difficile* con avanzamento 1 | Accettato come risultato: fermarsi tre minuti a *difficile* porta alla caccia, come vuole D-22, anche se il giocatore automatico finisce per tempo scaduto e non per cattura. Un percorso dell'indugio che misuri la cattura va in CR-037 | 8 dicembre 2026 |
| — | Sincronizzazione delle corsie | Ogni Team Leader pusha il proprio task; ordini di sincronizzazione e di chiusura si prelevano sempre dalla milestone (`docs/tasks/STATO.md`), in ogni worktree. Ognuno si occupa della sua corsia, conosce l'esistenza degli altri e lo stato della milestone (committente) | 8 dicembre 2026 |
| D-01 | Edifici che coprono il personaggio | Sagoma del personaggio attraverso i muri in strada; tetto e piano superiore che si scoperchiano negli interni (CR-001) | 12 dicembre 2026 |
| D-20 | Chi produce modelli, animazioni e suoni | **Prima il codice aperto e procedurale**: geometrie low-poly generate in Godot, shader e filtri di resa migliorativi, asset CC0; se la resa è accettabile per i primi passi si prosegue così. Blender o altri programmi si adottano più tardi, con la loro scheda, solo per obiettivi chiari che il codice aperto e procedurale non può raggiungere ([Design n. 3](design/03-bibbia-visiva.md)) | 12 dicembre 2026 |
| D-23 | Linguaggio visivo dell'incisione | Tratteggio nei materiali, guidato dalla luce di gioco (più tratteggio, più nascosto), con una finitura leggera a schermo; personaggio sempre leggibile | 12 dicembre 2026 |
| D-24 | Griglia del kit modulare | 2 m in pianta e 3 m per piano, con sotto-griglia di 0,5 m | 12 dicembre 2026 |
| D-27 | Regia e camera | Codice C# nostro su `AnimationPlayer`; più avanti prove di confronto (PoC) con Phantom Camera su alcuni passaggi, da adottare solo con la sua scheda | 12 dicembre 2026 |
| D-28 | Hardware di riferimento | PC del committente: RTX 3060, monitor a 144 Hz, risoluzione 1920×1080 (confermata dal committente il 12 dicembre 2026). Obiettivo minimo 60 fps alla risoluzione nativa, 144 fps come meta nelle scene leggere | 12 dicembre 2026 |
| D-31 | Ordine degli atti del capitolo 1 | Abbazia → villa (assalto fallito) → fogne; alla fine si scopre che lo strozzino era legato all'intendente ([Design n. 5](design/05-capitolo-1.md) §6, A con C) | 12 dicembre 2026 |
| D-32 | Tempo del debito | Gli interessi crescono per notti di gioco, con un tetto per non punire chi esplora | 12 dicembre 2026 |
| D-33 | Fallimento della villa | Scritto, sempre; due modi di fuggire secondo come il giocatore era entrato | 12 dicembre 2026 |
| D-34 | Capitolo 1 nella roadmap | Nuova M4 · Capitolo 1; il bestiario passa in M5, il prodotto in M6 | 12 dicembre 2026 |
| — | Ordine M2.1 | Approvato con S1 (terzo Team Leader nella corsia Resa), S2 (`milestone/m2-prologo-completo` aperta ora dalla punta di M1), S3 (generatore in `tools/kitgen/`) | 12 dicembre 2026 |
| — | Piano dei task di M2 ([piano](tasks/M2/PIANO.md)) | S1 con l'**alternativa**: prima tutta la casa e la trappola (M2.4, M2.6, M2.5), poi la resa (M2.1 → M2.2 → M2.3), perché i risultati devono essere percepibili subito nel gameplay, che non si blocca in attesa della grafica; S2 scena visiva del prologo a B con blocchi grigi fino al merge di M2.4, poi a Resa; S3 **in parte**: la resa degli oggetti riutilizzati in più scene (mesh visive e materiali dei moduli) sta in `shared/render/modules/` (Resa), i collider e le definizioni dei moduli in `shared/level_kit/modules/` (Livelli); S4 niente quarto Team Leader, i punti di controllo li fa A | 12 dicembre 2026 |
| D-35 | Passaggio alla prima persona | **Solo visivo**, 0,35 s in tre tempi; la logica resta istantanea come oggi, nessun tempo tolto al giocatore, partite identiche ([ordine M2.2](tasks/M2.2/ORDINE.md) §4.4) | 12 dicembre 2026 |
| D-36 | Voce del cartello dell'incarico | **Sottotitoli in M2** con il posto per la traccia audio; la voce più avanti | 12 dicembre 2026 |
| D-38 | Incidente del GC (M1.7) | Due cicli di vita della memoria (ADR-022): router che svuota i finalizzatori prima di ogni cambio di scena e dati globali residenti per tutto il gioco (`Core.ResidentResources`, esteso a `DifficultyDef`), con scenario di regressione e test d'architettura. Ripresa di M1.7 in sessione cloud autonoma, con il PM nel ruolo di Team Leader e verifiche indipendenti dei subagenti | 12 dicembre 2026 |
| D-39 | Avvio della corsia Resa in M2 (S-A) | M2.1 parte **appena M2.4 (la casa) è nella milestone**, mentre A fa la trappola; il gameplay non aspetta mai la grafica e casa e trappola restano le prime cose giocabili. Modifica la scelta S1 del piano del 12 dicembre. Calendario di M2 circa 14–15 giornate | 13 dicembre 2026 |
| D-40 | Suono in M2 (S-B) | Nuovo task **M2.10 «Suono minimo»** (corsia Livelli, B): passi per superficie, campana, serratura e grida agganciati agli eventi del `NoiseBus`, suoni generati da codice o CC0. CR-002 (suono che gira gli angoli) passa a M4 | 13 dicembre 2026 |
| D-41 | Punti di controllo (S-C) | **Stato di inizio sezione in memoria**, lo stesso da cui parte il banco per sezioni; file JSON insieme a «Riprendi» in M6 | 13 dicembre 2026 |
| D-42 | Precisazione di D-23 (S-D) | Ammesso un passaggio a schermo che traduce la luminanza sommata in tratto, con il personaggio escluso, **solo se** la prova tecnica di M2.1 dimostra che è l'unico modo di rispettare R1 con luci sovrapposte; scelta registrata in un ADR | 13 dicembre 2026 |
| D-43 | Vista verso l'alto (S-E) | Vista, presenza e urto delle guardie limitati a una **fascia verticale** attorno agli occhi (proposta ±2 m, nel `SenseProfile`), salvo uno stato scritto che guarda in alto (lanterna alzata verso i tetti, momento G). Nuovo task **M2.9** (corsia Gameplay, A), con `NoiseBus` senza raggi inutili, sotto-scene visive degli attori e i punti 1–2 di CR-059 | 13 dicembre 2026 |
| D-44 | Versione di Godot (S-F) | **4.7.2 per tutto M2**; la 4.8.x si valuta all'apertura di M3, dalla 4.8.1, come modifica fondamentale (partite da rigenerare) | 13 dicembre 2026 |
| D-45 | Piattaforma e postazioni di lavoro | **.NET 10 (`net10.0`, C# 14) sulla piattaforma target: Windows desktop.** Tolta la destinazione Android `net9.0`. Linux serve solo alla verifica del PM nel cloud, non è un target. Il committente potrà usare un **secondo PC Windows** identico (Godot 4.7.2 .NET, .NET SDK 10.0.405), in **uso alternato** con il primo perché in luoghi diversi, ciascuno con Claude Code: lo stato vive solo nel repository (lavoro in corso sempre pushato sul suo `sub/…` prima di lasciare un PC), il registro dei turni indica il PC, e le partite Windows si confrontano una volta tra i due PC prima di usare il secondo | 13 dicembre 2026 |
| D-46 | Salvataggio su disco dei punti di controllo | **Anticipato da M6 a M2, a cominciare dal prologo** (committente: «se sono riuscito a scassinare la serratura non devo ricominciare per forza daccapo»): l'ultimo punto di controllo raggiunto si scrive su disco e «Riprendi» nel menu riparte da lì; resta D-12, nessun salvataggio libero. Supera la parte «file JSON in M6» di D-41. Ordine M2.12, Team Leader D sul PC del committente | 16 dicembre 2026 |
| D-47 | Fuga dai tetti (momento G) e fogne (H) | [Design n. 6](design/06-fuga-dai-tetti.md): verso ovest, salto con **Spazio** attivo solo sui tetti, cadute mortali, tegole che scivolano, assi, grondaia con il grasso, chiusino; punti di controllo `roofs`, `gutter`, `drain`; fogne subito dopo, in M2. Supera il momento G di D-11 e i salti contestuali | 26 dicembre 2026 |
| D-48 | Salute e fatica | Due sistemi di tutto il gioco, visibili solo quando non sono pieni. Prima freccia: ferisce e fa barcollare; seconda: uccide. Nerbo aumenta la fatica. Se le partite della strada cambiano, ci si ferma e si decide | 26 dicembre 2026 |
| D-49 | Eccezione a D-05 | Sui tetti essere visti in luce non è game over: si perde per caduta, frecce o cattura. Vale solo nel momento G | 26 dicembre 2026 |
| D-50 | Topologia di Harrowmere | [Design n. 7](design/07-harrowmere.md): quartieri, case con un nome, un solo sistema di coordinate; gilda dei ladri nascosta dietro il rigattiere, con le tacche incise come guida sui tetti | 26 dicembre 2026 |
| D-51 | Riuso delle frecce (object pooling) | Adottato: insieme fisso di frecce, parabola calcolata da formula, schemi di tiro come dati. Misurato nel cloud; certificazione di CR-059 sul PC in M2.14 | 26 dicembre 2026 |
| D-52 | Capacità che si rivelano | Le capacità non si acquistano: emergono quando le circostanze le chiedono. Nel prologo non si uccide per non essere riconosciuti ([Design n. 1 §1.1](design/01-prologo-video-schermate.md)) | 26 dicembre 2026 |
| D-53 | Gameplay e grafica | Due direzioni senza conflitto: il gameplay è fondamentale, la grafica può solo migliorarlo. Prima la dinamica in grigio, poi la stessa dinamica perfezionata con modelli e animazioni. Il prologo definitivo è la base di tutto il gioco e viene prima del capitolo 1. Le capacità dipendono anche dal mestiere, e se mancano il motivo è nella storia. Il rifacimento ([Design n. 8](design/08-prologo-definitivo.md)) è in Backlog come CR-066 | 26 dicembre 2026 |
| D-54 | Il mestiere nella fuga dai tetti | Si sente già nel prologo: Topo di Tetto un poco avvantaggiato, senza che la fuga sia banale; gli altri riescono con più fatica e ingegno, ciascuno con un suo momento. In altre situazioni il Topo sarà lui a doversi adeguare. Stesso percorso e stesso salto per tutti; scarto massimo proposto dal PM: 10 punti sul banco ([Design n. 6 §3 bis](design/06-fuga-dai-tetti.md)) | 26 dicembre 2026 |
| D-55 | Dove gioca il committente | Solo sulla milestone, quando è mergiabile. I task non si provano dal committente: il PM li verifica, li unisce e poi lo invita a giocare | 26 dicembre 2026 |
| D-56 | Difficoltà dei tetti | Il percorso di M2.7 resta com'è: cadere per una rincorsa o un tempo di salto sbagliati è giusto, le tegole anche. La fuga non è una passeggiata nemmeno nel prologo, e non è un gioco di piattaforme: conta capire quando riprendere fiato e come nascondersi. Le tarature successive toccano frecce e inseguitori, non i salti | 26 dicembre 2026 |
| D-57 | Resa dei tetti prima del rifacimento | Piccoli miglioramenti grafici si fanno anche prima del prologo definitivo, se sono semplici e aiutano a leggere il gioco. Primo: gli spioventi con una vera pendenza (M2.17, solo resa, terreno di gioco invariato) | 26 dicembre 2026 |
| D-58 | Forma e fisica dei tetti | I tetti hanno senso per l'architettura medievale di base; le assi sono di legno e suonano come legno. La pendenza cresce verso il bordo e con lei lo scivolamento. Forma scelta dal PM su delega: sommità quasi piana in piombo, fascia di tegole a 15° e poi 40°, pietra e graticcio; tettoia e fienile in legno. Precisa D-56: percorso, salti e assi restano dove sono | 26 dicembre 2026 |
| D-59 | Il mestiere non svantaggia mai chi lo pratica | Il Topo di Tetto non può essere sotto gli altri sui tetti. Un tratto dichiarato come vantaggio deve esserlo nelle misure: si verifica anche con un giocatore impreciso, non solo con quello di riferimento (M2.18). Precisa D-54 | 27 dicembre 2026 |
| D-60 | Fine del prologo | Dal chiusino al fiume: scasso degli scarichi (D-62), trappole, al massimo 8 ratti, un bastone trovato a metà strada, poi il cerchio delle guardie. Ci si arrende in un punto preciso, con un'azione deliberata; ci si sveglia tramortiti **in cella**. L'arresto in taverna si conserva per un'altra fuga. Resta il dubbio su chi abbia tradito. Bastone: tre colpi per una guardia; spada: uno o due per il ladro. Studio nel [Design n. 9](design/09-fogne-e-fiume.md); con il via allo sviluppo il PM applica le scelte F1–F6 raccomandate, che il committente può ancora correggere | 27 dicembre 2026 |
| D-61 | Dopo la bozza: il restyling | Finita la bozza di M2, **rifacimento completo del prologo** (CR-066) prima del capitolo 1, con l'obiettivo di convincere gli investitori. Riferimenti da studiare: *Out of This World* (*Another World*) e *Thief*; il gioco è l'incontro dei due stili | 27 dicembre 2026 |
| D-62 | La diga al posto del rebus | Niente enigma: gioco di abilità di scassinamento per far defluire l'acqua sui canali di scarico e disinnescare la trappola sulla diga improvvisata dai malviventi | 27 dicembre 2026 |
| D-63 | Lo Strangolatore | A lui bastano **due colpi ben assestati** per una guardia, contro i tre degli altri. Ben assestato: dato quando la guardia è scoperta; a caso ne servono tre (lettura del PM) | 28 dicembre 2026 |
| D-64 | Dal video del 31 dicembre 2026 | La guardia della strada resta com'è: la cattura era giusta. La trappola invece deve diventare una prova vera (CR-060): la campana tace quando le guardie entrano in casa, e l'imposta le richiama. L'uscita si deve vedere | 31 dicembre 2026 |
| D-65 | Tetti e mercato | Il rumore ha conseguenze: chi corre dà la direzione agli arcieri anche nell'ombra. Nel mercato le guardie si seminano in silenzio. Vicino al bordo delle tegole camminare non basta | 31 dicembre 2026 |
| D-66 | Il Canale come labirinto | I rami ciechi devono ingannare. Strada giusta tortuosa, svolte improvvise. Una parte furtiva (aspettare che i ratti svoltino), una corsa, **poi** il bastone. L'ondata annega chi non si aggrappa. Una bastonata, un ratto | 31 dicembre 2026 |
| D-67 | Tetti, mercato e chiusura | Al mercato gli arcieri sentono solo la corsa continuata, e poco: la difficoltà e i tempi sono già giusti. Sui tetti c'è ombra vera. Poi si chiude il prologo fino alla cella, milestone finale, e si passa al restyling globale | 1 gennaio 2027 |
| — | Ordini della corsia Resa | Approvate come raccomandate: M2.1 revisioni 2 e 3; M2.2 S3 (`ScriptedBeat` in `shared/cinematics/`), S4 (testi del cartello del §8) e revisione (cartello come intermezzo del cambio di scena, contratto `GamePause`); M2.3 S2 (soglia decorativa 1,0), S3 (tolleranza 2 %/10 %), S4 (niente sagome delle guardie ai piani coperti) e revisione (copie «solo ombra», `LightCoherenceTests` anche su `shared/`, ombre obbligatorie per le luci di gioco, sagoma dal gruppo `player`) | 13 dicembre 2026 |
| D-37 | Costo della qualità | Verifica a due livelli (controllo rapido a ogni passo, `verify` completo una volta per task); banco in due tempi (30 semi appaiati, 50 nella zona grigia, nell'accettazione dei cambi di gameplay, alla chiusura delle milestone e tra piattaforme); «prima» del banco riusato dal registro di `STATO.md` §5; Opus solo per la verifica indipendente finale; tempi divisi tra produzione e qualità, obiettivo qualità < 35 % del tempo dei subagenti. Motivo: in M1.6 la qualità ha preso il 56 % del tempo e il 48 % dei token dei subagenti. Regole in `CLAUDE.md` §5; in vigore per M1.7 e M1.8 con S-5 e S-6 | 12 dicembre 2026 |

---

## 5. Rischi

| Rischio | Effetto | Mitigazione |
|---|---|---|
| L'IA più severa rende il prologo frustrante per un principiante | Abbandono al tutorial | Soglie di D-09 misurate a ogni modifica; preavvisi leggibili; playtest "da principiante" |
| La casualità rende i fallimenti percepiti come ingiusti | Il giocatore incolpa il gioco | Preavviso prima di ogni sguardo; seme registrato per riprodurre ogni caso segnalato |
| Più raycast per guardia (sette punti, due coni) | Costo che cresce con il numero di guardie | Calcolo dei punti a frequenza ridotta e solo entro il cono periferico; misura nel profiler a fine iterazione 2 |
| Modifiche alle scene sia nell'editor sia da Claude | Lavoro perso | Modifiche puntuali alle scene (§1.4); commit per task (D-02) |
| Documentazione che resta indietro | La guida smette di essere affidabile | Aggiornamento obbligatorio nella definizione di "fatto" |
