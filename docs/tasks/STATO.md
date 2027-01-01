# Stato della milestone e ordini di sincronizzazione · M2

Questo file vive **solo sulla milestone aperta** e lo scrivono solo il Project Manager e il committente. È il punto unico da cui ogni Team Leader, in ogni worktree, preleva lo stato della milestone, gli ordini di sincronizzazione e gli ordini di chiusura.

Si legge sempre dalla milestone remota, mai dalla copia del proprio task:

```bash
git fetch origin
git show origin/milestone/m2-prologo-completo:docs/tasks/STATO.md
```

## 1. Milestone M2 · Il prologo completo

**Aperta il 13 dicembre 2026** dalla punta di `milestone/m1-fondamenta-modulari` (`e74b9c4`), con M1 **mergiabile** e in chiusura ([ciclo di vita](../MILESTONES.md) §3). M1 resta aperta solo per la chiusura (playtest, partite Linux dei cortili, prospetto, tag) e per le correzioni che emergono dal playtest: il PM le porta qui con un ordine di sincronizzazione. [Piano dei task](M2/PIANO.md) approvato il 12 dicembre 2026: fase 1 con A e B (casa e trappola), fase 2 con C (resa).

**Task avviati il 13 dicembre 2026** (ordini approvati dal committente lo stesso giorno): **M2.4** (Team Leader B) e **M2.6** (Team Leader A), in parallelo dalla stessa punta. Per decisione del committente i due Team Leader lavorano in **sessioni cloud** su Linux (D-38), con i subagenti di `.claude/agents/`; le regole di `CLAUDE.md` valgono identiche, salvo che il `verify` si esegue con `tools/verify.sh` e le partite Windows non si rigenerano nel cloud (le misure Windows si rifanno sul PC alla verifica del PM o al playtest). Gli altri task di M2 non si eseguono finché non compaiono qui come *In esecuzione*.

**Team Leader D sul PC (dal 16 dicembre 2026).** Claude Code sul PC del committente, postazione `PC-1` o `PC-2` (D-45), esegue M2.12: `git fetch origin && git switch task/m2.12-salvataggio-su-disco`, poi `docs/tasks/M2.12/ORDINE.md` dal passo 1 (prova di `verify.ps1` su Windows). Lavora con i subagenti di `.claude/agents/` nei worktree; il cloud (A su M2.5, C su M2.11) è un'altra macchina e non condivide i turni.

**Ordine di avvio.** B: `git fetch origin && git switch task/m2.4-casa-del-mercante`, poi l'ordine `docs/tasks/M2.4/ORDINE.md` dal passo 1. A: `git switch task/m2.6-punti-di-controllo`, ordine `docs/tasks/M2.6/ORDINE.md` dal passo 1; prima del passo 3 attende l'ordine di sincronizzazione S-1 qui sotto (contratto `LevelAttempt` di M2.4 nella milestone). Arbitrato del PM tra i due ordini: un solo contratto di sezione, quello di M2.4 (M2.4 §4.1, M2.6 §4.3).

| Task | Titolo | Corsia | TL | Fase | Ordine | Stato |
|---|---|---|---|---|---|---|
| M2.4 | Casa del mercante in graybox (P1) | Livelli | B | 1 | **Approvato** il 13 dicembre 2026 (S1–S5), `task/m2.4-casa-del-mercante` | **Chiuso** il 13 dicembre 2026 (`5e559b8`); playtest, partite Windows di `interior_playability_reference` e `verify.ps1` sul PC da fare |
| M2.6 | Punti di controllo | Piattaforma | A | 1 | **Approvato** il 13 dicembre 2026 (S1–S4), `task/m2.6-punti-di-controllo` | **Chiuso** il 13 dicembre 2026 (`4a4e7d0`); playtest e `verify.ps1` sul PC da fare |
| M2.5 | La trappola (F) e banco per sezioni | Gameplay | A | 1 | **Approvato** il 13 dicembre 2026 (S1–S4), `task/m2.5-la-trappola`; revisioni 1–4 | **Chiuso** il 19 dicembre 2026 (`71b4fdc`); F come scena di tensione (CR-060 per la prova vera); partite Windows di F e di `interior_reference` sul PC da fare |
| M2.1 | Lookdev procedurale | Resa | C | 2 (D-39) | **Approvato** con le revisioni 2, 3 e 4, `task/m2.1-lookdev-procedurale` | **Chiuso** il 13 dicembre 2026 (`113d452`); **stile da approvare** sul PC (scena `LookdevAlley`, A2 con finestra, A5) prima di M2.3 |
| M2.2 | Regia di base | Resa | C | 2 | **Approvato** con la revisione 1 (cartello come intermezzo, `GamePause`); il PM riscrive §4.3 e §4.5 prima di creare il task | Pianificato |
| M2.3 | Prologo vestito e interni visibili | Resa | C | 2 | **Approvato** con la revisione 1 (copie solo ombra, luci di `shared/`, sagoma dal gruppo `player`); il PM riscrive §4.2–§4.4 prima di creare il task | Pianificato |
| M2.7 | Fuga dai tetti: il percorso, senza nemici | Livelli | B | 2 | **Approvato** il 26 dicembre 2026, revisioni 1 e 2 | **Unito** il 26 dicembre 2026 (`50c8955`); giocato dal committente il 26 dicembre 2026: «non male», difficile (parecchie cadute), un po' ingenuo senza nemici, resa grafica lontana; video in arrivo |
| M2.8 | La serva (P3) | Gameplay | A | 2 | **Approvato** il 27 dicembre 2026, `task/m2.8-la-serva` | **Chiuso** il 28 dicembre 2026, unito nella milestone |
| M2.14 | Frecce, salute, arcieri, inseguitori | Gameplay | A | 2 | **Approvato** il 26 dicembre 2026, `task/m2.14-frecce-e-inseguitori` | **Chiuso** il 26 dicembre 2026 (`cd72bfb`); playtest, `verify.ps1` e misura del riuso (A6) sul PC da fare |
| M2.17 | Tetti che si leggono (solo resa) | Resa | C | 2 | Pronto, 26 dicembre 2026 (D-57), `task/m2.17-tetti-che-si-leggono` | **Chiuso** il 26 dicembre 2026 (`3c859f8`); A6 (tempo di fotogramma) da misurare sul PC |
| M2.15 | Grasso, grondaia, Banchi delle Erbe, chiusino | Livelli | B | 2 | **Approvato** il 27 dicembre 2026, `task/m2.15-grondaia-e-chiusino` | **Chiuso** il 27 dicembre 2026 (`d9ad525`); playtest e `verify.ps1` sul PC da fare |
| M2.18 | Il Topo di Tetto è di casa sui tetti | Gameplay | A | 2 | **Approvato** il 27 dicembre 2026 (D-59), `task/m2.18-topo-di-tetto` | **Chiuso** il 27 dicembre 2026 (`151245a`); playtest da fare |
| M2.16 | Il Canale: pianta, acqua, trappole (H) | Livelli | B | 3 | **Approvato** il 27 dicembre 2026, `task/m2.16-il-canale` | **In rifacimento** (revisione 4, D-66): consegne 1 e 2 nel task (`2e36ef2`), consegna 3 (acqua) in chiusura, consegna 4 (taratura R3, R4, R8) da fare |
| M2.20 | Bastone, ratti, spada | Gameplay | C | 3 | **Approvato** il 27 dicembre 2026, `task/m2.20-bastone-ratti-spada` | **Chiuso** il 31 dicembre 2026; si gioca davvero quando arriva il Canale |
| M2.19 | La diga: scasso degli scarichi e disinnesco (D-62) | Livelli | C | 3 | **Approvato**, `task/m2.19-la-diga` | **In esecuzione** nel cloud dal 31 dicembre 2026: passo 1 subito, in una scena di prova; il passo 2 quando M2.16 è chiuso |
| M2.21 | La riva, la resa, la cella | Gameplay | A o C | 3 | **Approvato**, `task/m2.21-la-riva` | **Chiuso** il 1° gennaio 2027 (`2e23c57`), unito nella milestone; verify completo sull'insieme verde su `a49c6bc` (1.769 controlli) |
| M2.22 | La serva si deve notare (dal playtest) | Gameplay | A | 3 | **Approvato** il 31 dicembre 2026, `task/m2.22-la-serva-si-nota` | **Chiuso** il 31 dicembre 2026, unito nella milestone (verify completo con M2.21) |
| M2.23 | I difetti visti nel video | Livelli | C | 3 | **Approvato** il 31 dicembre 2026, `task/m2.23-difetti-dal-video` | **Chiuso** il 31 dicembre 2026 (`412682a`, verify completo verde sul task, 1.693 controlli), unito nella milestone. «Chi corre in casa ≤ 10 %» non misurato: passa a M2.24 |
| M2.24 | La trappola si chiude davvero (CR-060) | Gameplay | A | 3 | **Approvato** il 31 dicembre 2026, `task/m2.24-la-trappola` | Dopo M2.22 e il difetto 2 di M2.23 |
| M2.25 | Tetti e mercato: suono, corpo, conseguenze | Livelli | C | 3 | **Approvato** il 31 dicembre 2026, `task/m2.25-tetti-e-mercato` | Parte 1 **nella milestone** dal 1° gennaio 2027. Parte 2 in corso con la **revisione 1** (D-67): udito leggero al mercato, ombra sui tetti (C) |
| M2.9 | Sensi su più piani, `NoiseBus`, sotto-scene visive degli attori | Gameplay | A | 1, dopo M2.6 | **Approvato** il 13 dicembre 2026 (S1–S4), `task/m2.9-sensi-su-piu-piani` | **Chiuso** il 13 dicembre 2026 (`0f239fc`); playtest da fare |
| M2.10 | Suono minimo | Livelli | B | 1–2, dopo M2.4 | **Approvato** il 13 dicembre 2026 (S1–S4), `task/m2.10-suono-minimo` | **Chiuso** il 13 dicembre 2026 (`3c459ea`); ascolto in cuffia sul PC da fare |
| M2.11 | Interni visibili in graybox (piani che si scoperchiano, sagoma) | Resa | C | 1 | **Approvato** il 16 dicembre 2026 (S1 approvata), `task/m2.11-interni-visibili` | **Chiuso** il 16 dicembre 2026 (`7610e13`); muri interni da decidere (D-1 del rapporto); aspetto da guardare sul PC |
| M2.12 | Punti di controllo su disco e «Riprendi» (D-46) | Piattaforma | **D (PC)** | 1 | **Approvato** il 16 dicembre 2026, `task/m2.12-salvataggio-su-disco` | **Chiuso** il 16 dicembre 2026 (`37b71ec`); scenari allineati all'imposta di M2.5 (`1733652`); A3 completo con le guardie da rifare; playtest da fare |
| M2.13 | Muri a zoccolo negli interni (0,3 m) | Resa | C | 1 | **Approvato** il 16 dicembre 2026, `task/m2.13-muri-a-zoccolo` | **Chiuso** il 19 dicembre 2026 (`ed8cd49`); pavimento nascosto medio 28,5 %; aspetto da guardare sul PC |

Decisioni prese il 13 dicembre 2026: S-A…S-F della [verifica complessiva](../VERIFICA-2026-12-12.md) tutte come raccomandate (**D-39…D-44** nel Piano §4), con le revisioni degli ordini della Resa. Nessuna decisione aperta blocca la scrittura degli ordini. Approvati tutti gli ordini scritti (13 dicembre 2026, sera): in esecuzione M2.9 (A) e M2.1 (C), pronto M2.10 (B), M2.5 dopo M2.9; da scrivere M2.7 e M2.8; prima di M2.2 e M2.3 il PM riscrive i loro §4; gli ordini della Resa si riallineano alle revisioni prima del merge di M2.4.

**26 dicembre 2026.** Approvati i Design n. 6 e n. 7 (D-47…D-52). Avvio di M2.7: `git fetch origin && git switch task/m2.7-fuga-dai-tetti`, poi `docs/tasks/M2.7/ORDINE.md` dal passo 1. Avviato dal committente su Claude Code lo stesso giorno; passo 1 rivisto dal PM.

**26 dicembre 2026, sera.** Avvio in parallelo di M2.14 (A) e M2.17 (C). A: `git fetch origin && git switch task/m2.14-frecce-e-inseguitori`. C: `git fetch origin && git switch task/m2.17-tetti-che-si-leggono`. File separati: `rooftops_visual.tscn` è di A fino a S-12, poi di C; `rooftops.tscn`, `RooftopsLevel.cs`, `PlayerController.cs` e HUD sempre di A. **Avviati dal PM nel cloud** su richiesta del committente: non lanciarli anche sul PC.

Regole che valgono per ogni ordine di M2: controllo rapido e banco in due tempi (D-37, `CLAUDE.md` §5); **ADR-022** (cambi di scena solo dal router; dati globali residenti con `ResidentResources.Keep`; nessun globale che tiene oggetti di scena); ADR-021 (scena di gioco e scena visiva separate); un cambio di partite alla volta (piano §3).

**Playtest (committente, 26 dicembre 2026, D-55).** Il committente gioca e valuta **solo la milestone**, quando è mergiabile. Nessun Team Leader gli chiede di provare un branch di task o `sub/…`: consegna al PM, che unisce e poi lo invita a giocare. Una domanda di gusto («è piacevole?») si fa solo dopo.

## 2. Ordini di sincronizzazione

Ogni ordine ha un numero, un destinatario e un modo di confermarlo. Il Team Leader li esegue **all'inizio di ogni passo** (e comunque prima di unire passi nel task), nell'ordine, e conferma nel rapporto, con l'hash del merge.

| # | Data | Per | Che cosa fare | Conferma |
|---|---|---|---|---|
| S-14 | 28 dic 2026 | M2.16 | Passi 1–2 di M2.20 nella milestone: `git merge --no-ff origin/milestone/m2-prologo-completo` nel task prima del passo successivo a quello in corso, poi il passo 5 (bastone, 3 + 5 ratti; ricetta nella Guida §26.23). Le tane di H1 stanno **davanti** a chi arriva, ai due lati del bivio: ci si passa in mezzo | Hash nel rapporto |
| S-15 | 28 dic 2026 | M2.21, M2.16 | Passi 2b e 3 di M2.20 nella milestone (`7abbcce`): spada e ratti ritarati. `git merge --no-ff origin/milestone/m2-prologo-completo` nel task prima del passo successivo a quello in corso. **M2.21** può fare il passo 2; i due colpi dello Strangolatore (D-63) arrivano con S-16. **M2.16** prende i numeri definitivi dei ratti; tane di H1 a circa 1 m dalla mezzeria, varco di 2,6 m | Hash nel rapporto |
| S-16 | 28 dic 2026 | M2.21 | Passo 3b di M2.20 nella milestone (`26ad1b2`): due colpi ben assestati dello Strangolatore (D-63). Un solo merge con S-15. Se un uomo in attesa è provocato si sveglia solo lui: la reazione della ronda intera è del livello | Hash nel rapporto |
| S-17 | 31 dic 2026 | M2.21, M2.16 | Passo 4 di M2.20 nella milestone (`aa67565`): un colpo è «ben assestato» da quando parte. `git merge --no-ff origin/milestone/m2-prologo-completo` prima di tarare i banchi | Hash nel rapporto |
| S-13 | 27 dic 2026 | M2.15 | M2.18 nella milestone (`151245a`): `git merge --no-ff origin/milestone/m2-prologo-completo` nel task, poi i vantaggi di mestiere del §4. Riposi del banco in **punti** di fiato, uguali per tutti; la corsa dritta si giudica a **200 semi** | Hash nel rapporto |
| S-12 | 26 dic 2026 | M2.17 | Passo 1 di M2.14 nella milestone (`082626c`): `git merge --no-ff origin/milestone/m2-prologo-completo` nel task, poi passo 2. Da ora `rooftops_visual.tscn` è di M2.17 | Hash nel rapporto |
| S-11 | 26 dic 2026 | M2.7 | Leggere la **revisione 2** di `docs/tasks/M2.7/REVISIONI.md` (il mestiere si sente sui tetti, D-54) **prima di consegnare il passo 2**; se è già consegnato, passo 2b | Nel rapporto |
| S-10 | 26 dic 2026 | M2.7 | Leggere la **revisione 1** di `docs/tasks/M2.7/REVISIONI.md` (asse d'esempio che crolla da sola, `RequestedSection` legata alla scena) prima dei passi 3 e 4. Nessun merge della milestone necessario: si legge con `git show origin/milestone/m2-prologo-completo:docs/tasks/M2.7/REVISIONI.md` | Nel rapporto |
| S-1 | 13 dic 2026 | M2.6 | Passi 1–2 di M2.4 nella milestone (`3eec9c3`, contratto `LevelAttempt`/`LevelSection`): `git merge --no-ff origin/milestone/m2-prologo-completo` nel task dopo i passi 1–2 di M2.6, poi passo 3 | Hash nel rapporto |
| S-5 | 13 dic 2026 | M2.5 | Prima di unire il passo 0 nel task: `git merge --no-ff origin/milestone/m2-prologo-completo` (M2.1 e M2.10 uniti: il nodo `Audio` è già in fondo a `thepalestitch_prologue.tscn`, tieni entrambe le aggiunte; `DoorLeaf.Opened` è ascoltato da `SoundBoard`, non cambiarne il contratto) | Hash nel rapporto |
| S-9 | 16 dic 2026 | M2.5 e M2.13 | Prima di unire nel task il prossimo passo: `git merge --no-ff origin/milestone/m2-prologo-completo` (M2.11 e M2.12 uniti: `RoofReveal` con il taglio, salvataggio su disco, una riga in `LevelAttempt.End()`, `strings.csv` e `.translation` rigenerati, ricette §26.16 e §26.17 della Guida); nei conflitti di `Scenarios.cs` e della Guida tenere entrambe le parti | Hash nel rapporto |
| S-8 | 16 dic 2026 | M2.5 | Leggere la **revisione 4** di `docs/tasks/M2.5/REVISIONI.md` (F come scena di tensione, banco ridefinito) ed eseguire il passo 10 | Hash nel rapporto |
| S-7 | 16 dic 2026 | M2.5 | Leggere la **revisione 3** di `docs/tasks/M2.5/REVISIONI.md` (guardie vicine e varietà dal seme, scelta del committente sul blocco B-3) ed eseguire i passi 8 e 9, poi il banco | Hash nel rapporto |
| S-6 | 16 dic 2026 | M2.5 | Leggere la **revisione 2** di `docs/tasks/M2.5/REVISIONI.md` (imposta dell'abbaino da forzare, scelta del committente sul blocco B-2) ed eseguire il passo 6, poi riallineare il passo 5 | Hash nel rapporto |
| S-4 | 13 dic 2026 | M2.5 | Leggere `docs/tasks/M2.5/REVISIONI.md` (revisione 1, FIX-020: casa percorribile dalle guardie) dalla milestone ed eseguire il passo 0 prima del passo 1 | Hash nel rapporto |
| S-3 | 13 dic 2026 | M2.4 | Prima del passo successivo a quello in corso: `git merge --no-ff origin/milestone/m2-prologo-completo` (M2.6 unito: `net10.0`, `verify.sh --quick`/`verify.ps1 -Quick`, `Checkpoint`, sezioni del cortile). Nel cablaggio di `house` e `trap` il giocatore va sul marcatore **solo alla ripartenza** da un punto di controllo, non quando la sezione si raggiunge giocando (come nel cortile) | Hash nel rapporto |
| S-2 | 13 dic 2026 | M2.4 | Prima del passo 3: `git merge --no-ff origin/milestone/m2-prologo-completo` nel task (porta lo stato e le bozze degli ordini; nessun codice nuovo) | Hash nel rapporto |

Il comando `git merge --no-ff origin/milestone/…` in Bash non è nella lista dei permessi di `.claude/settings.json`: Claude Code chiede conferma al committente. In PowerShell `git merge` è negato: si usa Bash.

## 3. Ordini di chiusura

Un task si chiude quando il PM lo unisce nella milestone; da quel momento il suo branch non riceve più commit.

| Task | Chiuso il | Merge nella milestone |
|---|---|---|
| M2.15 | 27 dicembre 2026 | `0deeb26` e `d9ad525` (verify completo Linux verde del Team Leader B su `f42ff90`, stesso codice, a blocchi: 801 test, 137 scenari; **verify completo del PM in un solo processo sulla milestone, verde: 801 test, 1.229 controlli, 19 min 57 s**; controllo rapido del PM verde: 222 controlli) |
| M2.18 | 27 dicembre 2026 | `151245a` (verify completo Linux verde del Team Leader A su `24baa5a`, codice identico: 779 test, 1.108 controlli) |
| M2.14 | 26 dicembre 2026 | `fc1e746` e `cd72bfb` (verify completo Linux verde del Team Leader A: 776 test, 1.087 controlli; controllo rapido del PM verde: 776 test, 358 controlli; strada, casa, trappola e cortile identici) |
| M2.17 | 26 dicembre 2026 | `3c859f8` (verify completo Linux verde del Team Leader C su `f0371df`, che conteneva la milestone; controllo rapido del PM verde su `e8f05b5`: 746 test, 224 controlli; solo resa, partite identiche; resta A6 sul PC, scenario `roofs_frame_time`) |
| M2.7 | 26 dicembre 2026 | `50c8955` (verify completo Windows verde del Team Leader B: 727 test, 881 controlli; controllo rapido Linux del PM verde sul merge, con gli scenari dei tetti, dell'abbaino e del salvataggio: 727 test, 290 controlli; codice identico a quello del task) |
| M2.5 | 19 dicembre 2026 | `71b4fdc` (passi 0–10 e revisioni 1–4; controllo rapido di `qualita` verde su `0b65ac9`; verify completo del PM sulla milestone integrata con M2.13: rosso per 6 controlli di `save_resume_trap` e `save_cleared_at_end`, che davano per aperto l'abbaino senza forzare l'imposta; corretti dal PM in `1733652`, controllo rapido verde, verify completo Linux verde: 643 test, 685 controlli; partite Linux nuove di F e `interior_reference` rigenerata in `0b65ac9`) |
| M2.13 | 19 dicembre 2026 | `ed8cd49` (passi 1–2 e S-9; controllo rapido di `qualita` verde; nessun file di gioco né partita toccati) |
| M2.12 | 16 dicembre 2026 | merge «M2.12» (verify Windows verde del Team Leader D su PC-1: 602 test, 575 controlli; controllo rapido del PM su Linux verde sulla milestone integrata con `save_*` e gli scenari di M2.11; conflitti solo nei blocchi di `Scenarios.cs` e nella Guida, ricetta del salvataggio rinumerata §26.17; `section_start_is_deterministic` instabile dopo `playability_reference` nello stesso processo: difetto noto della milestone, verde da solo) |
| M2.11 | 16 dicembre 2026 | `7610e13` (verify Linux verde del Team Leader: 576 test, 535 controlli; controllo rapido del PM verde su `d9092f4`; scena di gioco e partite non toccate) |
| M2.10 | 13 dicembre 2026 | `3c459ea` (verify Linux verde del Team Leader su `b05d7f9`: 529 test, 428 controlli; controllo rapido del PM verde sulla milestone integrata con `sound_*`, `lookdev_alley`, `floor_*`; conflitti solo nei blocchi di registrazione, tenute entrambe le parti; da valutare: risintesi a ogni caricamento di scena (22–32 ms) e attesa fino a 200 ms all'uscita, candidati a dati residenti ADR-022) |
| M2.1 | 13 dicembre 2026 | `113d452` (verify Linux verde del Team Leader su `91158b8`: 529 test, 461 controlli; controllo rapido del PM verde su `d922bb1` con gli scenari `lookdev_*`; nessun file di gioco toccato; partite identiche) |
| M2.9 | 13 dicembre 2026 | `0f239fc` (verify Linux verde del Team Leader su `c17589c`: 509 test, 412 controlli; controllo rapido del PM verde su `189fe68` con `floor_*` e `hearing_is_unchanged`; partite identiche; revisione del PM di `NoiseBus.Damped` e `WatchStates.OnMyStorey`) |
| M2.4 | 13 dicembre 2026 | `5e559b8` (verify Linux verde del Team Leader su `76023b0`: 478 test, 391 controlli; controllo rapido del PM sulla punta `c022bb0` verde; partite di strada e cortile identiche; `dev/golden/linux/interior_reference.json` esaminato dal PM) |
| M2.6 | 13 dicembre 2026 | `4a4e7d0` (verify Linux verde sul task integrato: 430 test, 303 controlli, partite identiche) |

## 4. Turni del PC

Banchi (30 o 50 semi), `verify` completi, scenari di carico e controlli rapidi oltre i 5 minuti non girano mai insieme ([CLAUDE.md §5](../../CLAUDE.md)). Ogni corsia tiene il suo registro **sul proprio task**, in `docs/tasks/turni/m2.<k>.md`, e ne fa il push. Prima di avviare un lavoro pesante il Team Leader:

1. `git fetch origin` e legge questo file dalla milestone per sapere quali task sono aperti;
2. legge l'ultima riga di ogni altro registro dal **task remoto** dell'altro;
3. se l'ultima riga dell'altro ha la fine vuota, aspetta e riprova; altrimenti aggiunge la propria riga (chi, cosa, inizio), la committa direttamente sul proprio task e ne fa il push;
4. a lavoro finito compila la fine, committa e fa il push.

**Due PC Windows in uso alternato (D-45, 13 dicembre 2026).** I PC del committente (PC-1, PC-2) sono in luoghi diversi e non sono accesi insieme; c'è poi la sessione cloud (D-38). Ogni riga del registro dei turni dice **dove** si lavora (`PC-1`, `PC-2`, `cloud`) e, alla fine, l'ultimo branch pushato. **Prima di lasciare una postazione** il Team Leader pusha tutto il lavoro in corso sul suo `sub/…` (commit dichiarato «in corso», compilabile o con il motivo nel messaggio): le cartelle di lavoro locali non contano, sull'altra postazione si ricreano dal remoto. Il Claude Code di ogni PC riprende leggendo questo file dalla milestone, l'ultima riga di ogni registro e i branch `sub/…` del proprio task. Le partite `dev/golden/windows/` valgono per entrambi i PC solo dopo la **prova di equivalenza** al primo turno sul PC-2 (verify completo e partite identiche seme per seme con quelle registrate sul PC-1); fino ad allora il PC-2 non rigenera partite.

## 5. Registro del banco

L'ultima misura completa del banco valida per la punta di gameplay della milestone. Un task il cui «prima» coincide con questa punta (nessun cambio di partite da allora) **non** rimisura: cita la riga. Lo aggiorna il PM a ogni merge che cambia le partite, dai rapporti.

| Punta di gameplay | Misurato su | Semi | Grado | Riferimento | Negligenti | Fonte |
|---|---|---|---|---|---|---|
| M1.8 unito (`b800039`; misura su `bd24c50`, stesso codice) | PC del committente (TL B) | 50 | *normale*, prologo | 92 % (46/50, media 55,8 s) | 0/50 · 0/50 · 0/50 | Rapporto M1.8 §10 |
| M1.7 unito (`c96c238`; misura su `f9e9466`) | Linux cloud (verifica finale) | 50 | *normale*, prologo | 92 % (46/50, media 55,8 s) | 0/50 · 0/50 · 0/50 | Rapporto M1.7 §3 |
| M1.7 unito (`c96c238`; misura su `f9e9466`) | Linux cloud (verifica finale) | 50 | *normale*, cortile `GroupYard` | 98 % (49/50, media 92,1 s) | 0/50 · 0/50 | Rapporto M1.7 §3 |
| M2.5 unito (`71b4fdc`; misura su `9d6102b` + banco) | Linux cloud (TL A, ruolo `qualita`) | 50 | *normale*, trappola F | 100 % (50/50, 26,7 s) | `trap_careless_stays` 0/50 · `trap_careless_in_sight` 0/50 | Briefing M2.5 `qualita-10` |
| M2.14 passi 2–5 (`fc1e746`; misura su `c9b4cf5`) | Linux cloud (TL A) | 50 per mestiere | *normale*, fuga dai tetti G0–G5 | Topo 96 % · Tagliaborse 98 % · Strangolatore 98 % · Avvelenatore 98 % (25,9 s, 0,96 ferite) | corsa dritta, fermo allo scoperto, senza riprendere fiato: 0/50 ciascuno | Briefing M2.14 `gameplay-ia-3` |
| M2.18 (`151245a`; misura su `24baa5a`) | Linux cloud (TL A) | 50; impreciso 100 | *normale*, fuga dai tetti G0–G5 | Topo 100 % · Tagliaborse 98 % · Strangolatore 100 % · Avvelenatore 98 %; **impreciso** 83 · 68 · 68 · 68 % | Topo 0/200 per ogni negligenza; altri 0/50 | Rapporto M2.18 |
| M2.15 (`d9ad525`; misura su `f42ff90` e poco prima) | Linux cloud (TL B) | 50; negligenti 200 | *normale*, mercato G6–G8 | 100 % per ogni mestiere (11–12 s) | non si ferma 4,5–5,5 % · corre dritto 6–8,5 % (**9,5 % su semi nuovi**, al limite) · fermo 0 % | Rapporto M2.15 |

Né FIX-007 né M1.7 hanno cambiato le partite del prologo: la punta di gameplay del prologo è la stessa di M1.6 chiuso (`7c12100`, 92 %, 0 %), ora confermata su Windows e su Linux. Il cortile ha il suo primo riferimento a 50 semi. La trappola F (M2.5) ha il suo primo banco a 50 semi; strada, cortile e `interior_reference` della strada identici seme per seme. Prossimo cambio atteso: M2.7 (tetti) o M2.8 (la serva).
