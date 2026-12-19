# Rapporto M2.5 · La trappola (momento F) e il banco per sezioni

| | |
|---|---|
| Stato | **Bloccato** dopo la revisione 3: la varietà tra i semi c'è (50 storie distinte su 50), ma il negligente che corre e forza subito riesce ancora 50/50 e il riferimento crolla a 1/50 (B-4) |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 (S1–S4 come proposte), con la [revisione 1](REVISIONI.md) (passo 0, FIX-020) dalla milestone |
| Branch del rapporto | `sub/m2.5/team-leader` |
| Base | `task/m2.5-la-trappola` a `dd3ecae`; S-4 `d71a64c`, S-5 `4c075cf` |
| Postazione | `cloud` (D-38), Team Leader A, **senza lo strumento Agent**: ogni passo l'ha prodotto il Team Leader nel ruolo dell'agente, in un worktree per passo; ogni controllo l'ha fatto il Team Leader nel ruolo di `qualita`, in worktree separati (`m2.5-qualita`, `m2.5-qualita-4`, `m2.5-qualita-5`) |
| Inizio · fine | 13 dicembre 2026, 18:35 · 21:06 UTC (primo blocco B-1 alle 19:15, ripresa alle 19:19); il 16 dicembre riprova del banco di F, revisione 2 (passi 6 e 7) e revisione 3 (passi 8 e 9); fine della revisione 2 alle 12:15 UTC; prima ripresa del 16 dicembre fino alle 12:00 UTC |
| Esito del verify | **VERIFY GREEN** su `54a7a37` (passi 0–4): 600 test, 542 controlli, 0 avvisi; un avviso Jolt tollerato; 9 min 51 s |

## 1. In breve

**Aggiornamento del 16 dicembre, revisione 3 (B-4).** Ho unito nel task, nell'ordine, i passi 5, 6, 7 (`ced7cde`, `e9edaf3`, `e036a56`), 8 (`61da649`) e 9 (`1d8e6b4`); punta del task `bd6ef1c`.
- **Passo 8:** guardie al piede della scala; tolto il nascondiglio del piede della scala, così la prima meta è lo studio, al primo piano.
- **Passo 9:** ritardo d'ingresso 0–3 s per guardia, dal seme; parità della caccia entro 1,5 m sciolte dal generatore della guardia, solo con l'archetipo nuovo `trap_watchman.tres`. La ronda della strada è identica.
- **Varietà raggiunta:** 50 storie distinte su 50 semi.
- **D-09 di F non rientra:** il negligente che corre e forza subito riesce **50/50**; il riferimento «nascosto nello studio» scende a **1/50**. Mi fermo, come vuole la revisione 3. Dettagli in §7 B-4.


**Aggiornamento del 16 dicembre (revisione 2, B-3).** Ho eseguito il passo 6: l'imposta dell'abbaino si forza con un'azione tenuta e rumorosa (5 s a *normale*), nei dati. Ho riallineato il passo 5 (passo 7). D-09 di F **non rientra**: il negligente che all'ingresso delle guardie corre all'abbaino e forza subito esce a 26,7 s in 50 semi su 50; le guardie sono ancora al piano terra. La **varietà tra i semi manca**: riferimento e negligente che corre danno lo stesso tempo al decimo in tutti i 50 semi. La revisione 2 dice di fermarsi in entrambi i casi: mi fermo. Dettagli e opzioni in §7 B-3. I passi 5, 6 e 7 sono pushati e **non uniti**.

Quanto segue, fino a B-2 compreso, è il rapporto del 13 dicembre.


I passi 0–4 sono fatti, verificati e uniti nel task: la casa ora è percorribile dalle guardie (FIX-020), una guardia può entrare in scena già in caccia, la campana va a martello, `TimedArrival` fa arrivare le due guardie dopo 20 s (30 s a *principiante*) con il sottotitolo 5 s prima, e i sette scenari della trappola sono verdi e falliscono con `--negative`. Strada e cortile sono rimasti identici seme per seme dopo ogni passo.

Il **passo 5 si è fermato sul banco**. Dalla sezione `trap`, il negligente che all'ingresso delle guardie corre dritto all'abbaino riesce **50 semi su 50**: le guardie sono ancora al piano terra. Per la stessa ragione anche il riferimento «tardo» (50/50) non incontra mai una lanterna. La sezione F, così com'è, non mette alla prova chi esce subito. Serve una decisione del PM o del committente sulle leve del §8 (§7 B-2). Le partite di F e di `interior_reference` non le ho registrate e il passo 5 non è unito.

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Ultimo commit | Merge nel task | Briefing | Controllo rapido |
|---|---|---|---|---|---|
| — | milestone (S-4: revisione 1) | `af873c3` | `d71a64c` | — | — |
| 0 | `sub/m2.5/kit-di-livello-0` | `2599b3a` | `35d76f6` | [sub/kit-di-livello-0.md](sub/kit-di-livello-0.md) | GREEN (104 controlli; vedi §6 punto 3) |
| — | milestone (S-5: M2.1 e M2.10) | `5778972` | `4c075cf` | — | GREEN, salvo `section_start_is_deterministic` instabile anche sulla milestone (§6 punto 3) |
| 1 | `sub/m2.5/gameplay-ia-1` | `9e641e5` | `4041100` | [sub/gameplay-ia-1.md](sub/gameplay-ia-1.md) | GREEN (521 test, 65 controlli) |
| 2 | `sub/m2.5/kit-di-livello-2` | `92218ce` | `38db585` | [sub/kit-di-livello-2.md](sub/kit-di-livello-2.md) | GREEN (521 test, 41 controlli) |
| 3 | `sub/m2.5/kit-di-livello-3` | `3a40f64` | `e26f823` | [sub/kit-di-livello-3.md](sub/kit-di-livello-3.md) | GREEN (600 test, 87 controlli, con `sound_*`) |
| 4 | `sub/m2.5/qualita-4` | `a79a734` | `54a7a37` | [sub/qualita-4.md](sub/qualita-4.md) | GREEN (600 test, 46 controlli); i sette `trap_*`: 34/34 verdi, 12 rossi con `--negative` |
| 5 | `sub/m2.5/qualita-5` | `588a926` | **non unito** (fermo) | [sub/qualita-5.md](sub/qualita-5.md) sul branch | build verde; banco di F sotto |

Punta del task prima di questo rapporto: `1544271` (passi 0–4 e i registri dei turni).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde | **Verificato** (passi 0–4; il passo 5 non è unito) | `verify.sh` completo su `54a7a37` (passi 0–4) |
| A2 | Strada e cortile identici seme per seme dopo ogni passo | **Verificato** (passi 0–4) | i controlli rapidi di ogni passo (`playability_reference`, `playability_careless`, `group_playability`, 10 semi); `trap_street_is_untouched` verde |
| A3 | D-09 di F su 50 semi | **Non verificato: mancato** | `trap_reference` 50/50; `trap_careless_runs` **50/50**; `trap_careless_stays` 0/50 (§4). *Principiante* non misurato |
| A4 | Campana a martello dalla sezione `trap`, periodica prima | **Verificato** | `trap_bell_hammers`, `trap_street_is_untouched`, `LevelKitBellTests` (3 nuovi) |
| A5 | Guardie dopo il tempo scritto per difficoltà, con l'avviso; numeri nella scena e nella difficoltà | **Verificato** | `trap_guards_arrive_on_time` (15/20 s, 25/30 s), `DifficultyTests`, `LevelKitArrivalTests`; `Seconds` e `WarnBefore` nella scena, `ScriptedGraceScale` nei `.tres` |
| A6 | Caccia senza conoscere la posizione; grida; lanterne che salgono | **Verificato** | `trap_guards_hunt_without_knowing`, `trap_guards_shout_to_each_other`, `trap_lanterns_climb_the_stairs` (lanterna oltre 2,5 m a 38,0 s) |
| A7 | Stato di inizio di `trap` uguale dal vivo e dal punto di controllo | **Verificato** | `trap_section_start_is_complete` (9 confronti uguali), `house_section_starts_declared` verde |
| A8 | Banco per sezioni da `LoadAtSection`; partite solo per D–E e F | **Parziale** | `SectionBench.cs` sul passo 5 (non unito); partite **non** registrate per il blocco |
| A9 | `ArchitectureTests`, `SceneSeparationTests` verdi; nessun file fuori dal §5 | **Verificato** per i passi 0–4, con le eccezioni dichiarate (§6) | test unitari verdi (600) |

## 4. Numeri prima e dopo

| Misura | Prima | Dopo |
|---|---|---|
| Strada, riferimento e negligenti | `STATO.md` §5: 92 %, 0 % (50 semi, M1.8) | non rimisurata: partite identiche a ogni passo (ordine §3) |
| Interno D–E | `interior_reference` 30/30 (M2.4) | non rimisurato (passo 5 fermo) |
| **F, `trap_reference`** | — | **50/50 (100 %)**, 27,5 s in ogni seme · Linux cloud · *normale*, prologo · `af56f29` |
| **F, `trap_careless_stays`** | — | **0/50 (0 %)**, presi a 46,8–47,3 s · idem |
| **F, `trap_careless_runs`** | — | **50/50 (100 %)**, 21,7 s in ogni seme · idem; **confermato il 16 dicembre** sugli stessi semi e commit |
| Partite di riferimento | — | strada e cortile identiche a ogni passo; F e `interior_reference` non registrate |

Numeri nuovi introdotti:

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `difficulty_*.tres` | `ScriptedGraceScaleStart` / `End` | 1,5 (*principiante*), 1,0, 1,0 | S2 |
| `Trap/Arrival` | `Seconds`, `WarnBefore`, priorità | 20 s, 5 s, 1 | S2; priorità mia |
| `Prologue` | `ShoutSeconds` | 4 s | mia (durata del sottotitolo) |
| `trap_guards.tscn` | posizioni | (21,25; 0; −6,3) e (22,75; 0; −6,3) | §4.3 |
| `Trap/HuntPoints` | 8 nascondigli | Guida §23 | §4.3, posizioni mie sulla mesh |
| `World/MerchantHouse/NavLinks` | 5 link, 1 ostacolo solo per la mesh | briefing del passo 0 | revisione 1 |

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 0 | scena del prologo (`World/MerchantHouse/NavLinks`, `LinkPath` delle due porte), `DoorLeaf.cs`, `HouseGuardScenarios.cs`, Guida §26.14 | La casa è percorribile dalle guardie: un link per varco (quelli delle porte si accendono con `Open()`) e un ostacolo solo per la mesh accanto alla cima della rampa; scenario `house_guard_reachability` |
| 1 | `AwarenessRules`, `AwarenessComponent`, `Watchman`, `DifficultyRules`, `DifficultyDef`, tre `.tres`, test, Guida §22.7–§22.9 | `Rouse`, `StartsHunting`, `ScriptedGraceScale` |
| 2 | `AmbientNoiseSource`, `BellRules`, `TimedArrival`, `ArrivalRules`, test, Guida §21.4 e §26.16, Architettura §13.8 | Campana a martello; arrivo a tempo |
| 3 | `PrologueLevel.cs`, scena del prologo (nodo `Trap`), `trap_guards.tscn`, `strings.csv`, Guida §23 e §26.3 | La trappola cablata sulla sezione `trap`, dal vivo e alla ripartenza |
| 4 | `TrapScenarios.cs`, blocco `// M2.5` di `Scenarios.cs` | Sette scenari |
| 5 (non unito) | `SectionBench.cs`, `PlayabilityBench.cs`, Guida §29.3 | Banco per sezioni; `interior_reference` finisce alla fine di E |

## 6. Deviazioni dall'ordine

1. **Passo 0, punto 3 della revisione.** Al posto del pianerottolo o di un link ho messo un `NavigationObstacle3D` che agisce **solo sulla mesh** (nessun collider). La rampa sbuca già su un solaio di 2 m, quindi il pianerottolo c'è. L'incastro era sul fianco della cima, contro il tratto di solaio a ovest (x 23…25, z −14…−13,5), e un link non impedisce che il percorso tagli quell'angolo. Da approvare.
2. **Passo 0, `LinkPath` di `World/Door`**: è una riga fuori da `World/MerchantHouse`, ma la stessa revisione chiede il `LinkPath` sul `DoorLeaf` della porta d'ingresso.
3. **`section_start_is_deterministic` (M2.6) è instabile su questa macchina**, già sulla milestone `5778972` senza il mio lavoro: con le partite e `sound_` prima di lui fallisce una volta su due («40 of 40 samples differ»), da solo passa. La prima traccia ha la guardia spostata di pochi millimetri: sembra dipendere dal tempo reale (probabilmente la sincronizzazione della mappa di navigazione con la macchina carica). Non l'ho toccato, è fuori perimetro. Lo segnalo perché può far fallire un `verify`.
4. **Passo 1, `AwarenessRules.Rouse(eventUnrest, timeUnrest, level)`** invece di `Rouse(eventUnrest, threshold)`: porta la parte degli eventi alla cima del livello (`ToTopOf`), come uno spavento serio. Effetto identico a quello dell'ordine; motivo nel briefing.
5. **Passo 3, `SearchPath` `../../../HuntPoints`**: tre livelli, non i due scritti nell'ordine, perché le guardie sono figlie della radice `TrapGuards`.
6. **Passo 5, nome dello scenario dell'interno**: resta `interior_playability_reference`, così continua a entrare nel filtro delle partite del controllo rapido; la chiave delle partite resta `interior_reference`.
7. **Identità git**: il merge `b48b850` (primo rapporto) porta l'identità predefinita; il PM ha detto di lasciarlo così. Tutti gli altri commit e merge hanno l'identità indicata.

## 7. Domande e blocchi

**B-1 (chiuso).** Casa non percorribile dalle guardie: arbitrato del PM nella revisione 1, eseguito nel passo 0. Il primo rapporto è in `3b4b3ec`.

**B-2 (aperto, per il PM e il committente). D-09 di F mancato: `trap_careless_runs` riesce 50/50.**

**Misura confermata** il 16 dicembre 2026: stesso commit `af56f29`, stessi 50 semi (1000 + i × 7919), Linux cloud, *normale*, prologo. Di nuovo **50/50, 21,7 s in ogni seme**, identico alla misura del 13 dicembre. Non è un errore del banco.

**Perché riesce** (diagnosi a un seme, 1000, posizioni delle guardie nel passo in cui il giocatore usa l'abbaino):

| Percorso | Esce a | Dove sono le guardie | Stato |
|---|---|---|---|
| negligente che corre | 21,7 s | `TrapGuardA` (21,7; 0; −6,3), `TrapGuardB` (22,3; 0; −6,3): **ancora in strada**, davanti alla porta | `Hunt`, sospetto 0, dirette l'una verso il punto del grido dell'altra |
| riferimento «tardo» | 27,5 s | (22,2; 0; −9,3) e (22,3; 0; −9,3): appena dentro il fondaco, al piano terra | `Hunt`, sospetto 0, dirette al fondaco dietro la porta (22,5; 0; −10) |

- Il negligente parte **all'ingresso** (`Arrived`), che oggi vuol dire «le guardie compaiono in strada». Da lì le guardie impiegano circa 18 s per arrivare al primo piano (lanterna oltre 2,5 m a 38,0 s, 18 s dopo l'ingresso a 20 s). Lui attraversa studio, corridoio e camera in circa 1,7 s. La via d'uscita è libera, e lo resta qualunque sia il tempo d'ingresso, perché il negligente è definito **rispetto all'ingresso**.
- È il caso che S3 descrive come voluto: «chi esce subito, dopo E, passa sempre: è il tempo generoso del design, non la prova». Il negligente del §4.5 («all'ingresso corre dritto nel corridoio») cade proprio in quella finestra: **l'ordine contraddice se stesso**. Anche il riferimento «tardo» esce prima che le guardie salgano: non incontra mai una lanterna.
- Chi resta nello studio è preso a circa 47 s (0/50): la caccia funziona e lo raggiunge.

**Opzioni** (nessuna scelta da me, nessuna applicata). Gli effetti sul banco sono stime dai tempi misurati sopra, non misure:

| # | Opzione | Che cosa cambia nel gioco | Effetto atteso sul banco | Costo e rischi |
|---|---|---|---|---|
| 1 | **Abbaino chiuso fino a un evento**: l'imposta si sblocca solo dopo un'azione o un tempo (per esempio forzarla per N s, con rumore, o dopo che le guardie sono salite) | La fuga immediata non esiste più: dopo E bisogna nascondersi e aspettare il momento | `trap_careless_runs` arriva all'abbaino chiuso mentre le guardie salgono: atteso **preso** (≤ 10 %). Il riferimento deve aspettare nello studio buio e passare tra le lanterne, come S3 voleva: da rimisurare, rischio di scendere sotto l'80 % | Un `LevelExit` con condizione o un'interazione nuova (kit, livello); numero dell'evento nella scena; scenario nuovo. Cambia il ritmo voluto da S3 («chi esce subito passa») |
| 2 | **Guardie che compaiono più vicine o prima al primo piano**: nascita dentro la casa (per esempio al piede della scala), oppure prima meta della caccia in cima alla scala o nel corridoio (ordine dei nascondigli) | Il corridoio diventa pericoloso da subito; la caccia comincia al piano dello studio | Con la nascita al piede della scala le guardie sarebbero al primo piano in circa 5–8 s invece di 18: il negligente che corre all'ingresso le incrocia in cima alla scala, atteso **preso** in gran parte. Il riferimento «tardo» (ingresso + 3 s, vano libero) avrebbe una finestra stretta: da rimisurare | Solo dati di scena (posizioni in `trap_guards.tscn`, ordine e posizione di `HuntPoints`). Meno coerente con il design «entrano dalla porta del mercante» |
| 3 | **Ridefinire S3 e i negligenti di F**: si accetta che «uscire subito» passi (il tempo generoso del design) e il negligente diventa uno che sbaglia **dopo** che le guardie sono salite (per esempio corre in piedi nel corridoio mentre una lanterna è nel vano) | Il gioco non cambia | D-09 di F probabilmente rispettata: il negligente nuovo incrocia le lanterne. Il riferimento resta 100 %, perché esce prima delle guardie: **la sezione continua a non mettere alla prova nulla** (§8, terzo caso, nello spirito) | Solo `dev/SectionBench.cs`. Va deciso se F debba essere una prova o no |

La «porta d'ingresso che si richiude» proposta dal PM, da sola, non cambia l'esito: quando il negligente corre è già al primo piano e le guardie sono fuori. Avrebbe effetto solo insieme all'opzione 1 o 2, per esempio per tenere chiuse le guardie fuori fino a un evento, cioè come variante dell'opzione 2.

**Un'osservazione per qualunque opzione:** tutti i semi danno la stessa partita al decimo di secondo. Il banco a 50 semi di F misura in pratica una partita sola. Un po' di variabilità dal seme (ordine della caccia, ritardo d'ingresso di ciascuna guardia) renderebbe D-09 una misura vera. È una scelta di design.

**B-3 (aperto, 16 dicembre; per il PM e il committente). Revisione 2 eseguita: D-09 di F ancora mancato, e i semi di F non hanno varietà.**

Passi pushati e non uniti, in ordine di merge:
- `sub/m2.5/qualita-5` (`588a926`, banco per sezioni);
- `sub/m2.5/kit-di-livello-6` (`3cf0512`, imposta da forzare);
- `sub/m2.5/qualita-7` (`a10ca19`, percorsi di F con l'imposta).

Il controllo rapido del passo 6 è verde, salvo `interior_reference`, che cambia come previsto da S3 (finisce alla fine di E): mancano le partite Linux rigenerate, che non ho registrato per il blocco. Strada e cortile restano identici.

Il passo 6 non segue alla lettera la revisione su due punti:
- **riuso dichiarato:** l'imposta è un `LockInteraction` con `WorkSeconds` fisso × il fattore nuovo `HeldWorkScale` della difficoltà (1,2 · 1,0 · 0,8, cioè 6 · 5 · 4 s); la serratura della strada resta identica bit per bit;
- **raggio del rumore 20 m invece di «fino alla scala dal piano terra».** Per arrivare al piede della scala dall'abbaino attraverso tre muri e il solaio, con la campana a martello, servirebbero circa 251 m (101 m senza campana), un raggio che si sentirebbe in strada. Con 20 m il rumore arriva alla cima della scala e al corridoio.

Banco di F con l'imposta (Linux cloud, *normale*, prologo, 50 semi, `a10ca19`):

| Percorso | Riusciti | Tempi |
|---|---|---|
| `trap_reference` (forza solo a piano tranquillo, si nasconde se una guardia sale) | 50/50 | 32,5 s in ogni seme |
| `trap_careless_stays` | 0/50 | presi tra 46,8 e 47,3 s |
| `trap_careless_runs` (corre e forza subito all'ingresso) | **50/50** | 26,7 s in ogni seme |

**Perché non rientra.** Il negligente arriva all'imposta circa 1,7 s dopo l'ingresso e la forza in 5 s. Le guardie, se nessuno le chiama, salgono al primo piano circa 18 s dopo l'ingresso; anche quando sentono, la strada dalla porta alla camera, rampa compresa, richiede più di 12 s. Prove esplorative a tre semi, scena modificata nel worktree e ripristinata, **non committate**:

| Raggio | Durata | Negligente che corre |
|---|---|---|
| 300 m | 5 s | esce a 26,7 s |
| 300 m | 10 s | esce a 31,7 s (le guardie sentono e arrivano dopo) |
| 300 m | 12 s | esce a 33,7 s (le guardie in perlustrazione all'abbaino verso 37 s) |
| 20 m | 15 s | esce a 36,7 s (le guardie non sentono) |

Con i numeri della revisione D-09 non può rientrare. Servirebbero numeri non previsti: l'ordine di grandezza è una forzatura oltre i 14 s con un raggio enorme, oppure guardie che partono più vicine.

**Varietà tra i semi: manca.** Fonti cercate:
- gli sguardi spontanei (`GazeComponent`, `Actor.Random`) esistono, ma in caccia non cambiano il percorso;
- il giro della caccia è deterministico: dal più vicino, in pianta (`ReconRules.HuntCycle`, nessuna estrazione);
- il tempo d'ingresso è fisso nella scena (20 s × il fattore della difficoltà);
- l'unica differenza misurata sono 0,5 s nel momento della cattura di chi resta (46,8–47,3 s), che non cambia nessun esito.

Non l'ho inventata (revisione 2).

**Opzioni** (nessuna scelta da me, nessuna applicata). Gli effetti sono stime dalle misure sopra:

| # | Opzione | Effetto atteso sul banco | Costo e rischi |
|---|---|---|---|
| 1 | **Forzatura più lunga e più forte**: per esempio 15–20 s a *normale* con un raggio grande (oltre 100 m, la campana lo riduce al 40 %) | Il negligente che corre verrebbe trovato all'imposta dalle guardie che salgono (il raggiungimento verso 37 s a 300 m è misurato). Il riferimento deve forzare a più riprese e nascondersi: oggi, con il criterio «tranquillo» del bot, a 10 s e più non riparte più. Va riscritto e rimisurato, rischio sotto l'80 % | Numeri nuovi (scena e difficoltà); un'imposta da 15–20 s diventa lunga anche per chi gioca bene |
| 2 | **Guardie che partono più vicine o salgono prima**: nascita al piede della scala o nel fondaco, prima meta in cima alla scala o nel corridoio | Con le guardie al primo piano in circa 5–8 s, il negligente che forza 5 s all'ingresso le avrebbe in cima alla scala e a portata di rumore (20 m arriva alla cima): atteso preso. Il riferimento aspetta che scendano o si allontanino: da misurare | Solo dati di scena (`trap_guards.tscn`, `HuntPoints`); meno fedele a «entrano dalla porta del mercante» |
| 3 | **Varietà dal seme** (insieme alla 1 o alla 2): ritardo d'ingresso di ciascuna guardia (per esempio 0–6 s, dai dati, con `RunSeed`), ordine della caccia con le parità sciolte da `Actor.Random`, o due ordini di nascondigli scelti dal seme | Il banco a 50 semi misurerebbe davvero una distribuzione; oggi misura una partita | Un numero nuovo (ampiezza del ritardo) e una regola pura con test; nessun cambio della strada |

**B-4 (aperto, 16 dicembre; per il PM e il committente). Revisione 3 eseguita: varietà sì, D-09 di F no.**

| Branch unito | Commit | Merge | Controllo rapido |
|---|---|---|---|
| `sub/m2.5/qualita-5` | `588a926` | `ced7cde` | — |
| `sub/m2.5/kit-di-livello-6` | `3cf0512` | `e9edaf3` | verde, salvo `interior_reference` (S3) |
| `sub/m2.5/qualita-7` | `a10ca19` | `e036a56` | — |
| `sub/m2.5/kit-di-livello-8` | `122ddc6` | `61da649` | verde, salvo `interior_reference` |
| `sub/m2.5/gameplay-ia-9` | `946920e` | `1d8e6b4`¹ | (con il 9 del kit) |
| `sub/m2.5/kit-di-livello-9` | `d60e300` | `1d8e6b4` | verde (617 test), salvo `interior_reference` |

¹ I due merge del passo 9 sono consecutivi; `1d8e6b4` è quello del kit.

In ogni controllo rapido l'unico rosso è `interior_reference`, che cambia come voluto da S3 (finisce alla fine di E). Le sue partite Linux non le ho registrate, come quelle di F, perché il banco è fermo. Strada e cortile identici.

**Varietà** (`trap_varies_with_the_seed --runs=50`, Linux, *normale*): **50 storie distinte su 50**, contando l'ingresso di ciascuna guardia, il momento in cui una lanterna sale oltre 2,5 m e i primi tre nascondigli di ciascuna. Lanterna di sopra tra 2,0 e 13,5 s dopo l'arrivo:

| s dopo l'arrivo | 2,0 | 2,5 | 3,0 | 4,0 | 4,5 | 5,0 | 6,0 | 6,5 | 7,0 | 7,5 | 8,5 | 9,5 | 10,0 | 10,5 | 11,0 | 11,5 | 12,0 | 12,5 | 13,0 | 13,5 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| semi | 1 | 2 | 3 | 4 | 5 | 5 | 1 | 2 | 1 | 2 | 2 | 3 | 1 | 1 | 3 | 3 | 2 | 3 | 5 | 1 |

Con `--negative` (ingressi e parità spenti) restano 2 storie su 10, dovute agli sguardi casuali che esistevano già: lo scenario fallisce, come deve.

**Banco di F** (Linux cloud, *normale*, prologo, 50 semi, `1d8e6b4`):

| Percorso | Riusciti | Cause |
|---|---|---|
| `trap_reference` (forza a piano tranquillo, si nasconde se una guardia sale) | **1/50** (106 s) | 26 × tempo scaduto nascosto in camera; 6 × tempo scaduto in attesa del piano tranquillo; 17 × preso nello studio (le guardie ci vanno per prime) |
| `trap_careless_stays` | 0/50 | preso nello studio |
| `trap_careless_runs` | **50/50** | esce a 26,7 s in ogni seme |

**Perché.**
- Le guardie salgono presto (2–13,5 s), ma la loro prima meta è lo **studio**: è il nascondiglio del primo piano più vicino in pianta al piede della scala, perché sta proprio sopra il fondaco, e il giro della caccia va in pianta. Il negligente forza in camera dall'arrivo + 1,7 s per 5 s. Il rumore, 20 m mascherato al 40 %, arriva al corridoio e alla cima della scala ma non dentro lo studio (servirebbero circa 91 m). Nessuna guardia va verso la camera in tempo.
- Il riferimento che si nasconde nello studio viene trovato, perché la caccia comincia lì. Quello che si nasconde in camera aspetta il «piano tranquillo» e non riparte: quando la caccia si spegne, a fine allerta, le guardie restano ferme nel vano o al primo piano, perché la loro ronda è vuota.
- **Prova esplorativa** a 10 semi, guardie che nascono sul pianerottolo in cima alla scala (scena modificata e ripristinata, non committata): il negligente esce lo stesso 10/10 a 26,7 s; nessuna guardia è andata al rumore in tempo.

La revisione indicava come prima meta «corridoio o pianerottolo». Con il giro della caccia in pianta e la nascita al piede della scala, il più vicino al primo piano è sempre lo studio. Per avere corridoio o pianerottolo come prima meta serve qualcosa che i soli dati di scena non danno.

**Opzioni** (nessuna scelta da me, nessuna applicata):

| # | Opzione | Effetto atteso | Costo |
|---|---|---|---|
| 1 | **Prima meta scelta dalla scena**: un nascondiglio marcato «primo» (per esempio la cima della scala o il corridoio davanti alla camera) da cui parte il giro della caccia | Le guardie sono sul pianerottolo o nel corridoio quando il negligente forza, a portata del rumore (12–19 m bastano): atteso preso. Il riferimento va riscritto: nascosto nello studio finché le guardie passano oltre, poi forza | Una regola pura e un dato dell'archetipo o della scena (solo `trap_watchman`), come la tolleranza delle parità; la strada non cambia |
| 2 | **Il rumore della forzatura chiama le guardie anche lontane**: per esempio ogni colpo è un'«indicazione» che arriva a tutta la casa (come le grida tra compagni), invece di un rumore smorzato dai muri | Le guardie vanno all'imposta da dovunque: atteso negligente preso. Il riferimento forza solo quando le guardie sono lontane, a colpi brevi | Comportamento nuovo (rete d'allarme o una regola dell'imposta); va deciso se è credibile |
| 3 | **Forzatura più lunga** (per esempio 10–12 s a *normale*), con le guardie già di sopra | Con le guardie al primo piano entro 13,5 s, chi forza a lungo viene sentito dal corridoio: probabile preso. Il riferimento deve forzare a riprese | Numeri nuovi nella scena e nella difficoltà |

In ogni caso il riferimento va riscritto. In più, a fine caccia le guardie della trappola restano dove sono, perché non hanno ronda: serve sapere che cosa devono fare dopo, ronda dei nascondigli o caccia che non si spegne.

**Non fatti per il blocco:** negligenti di F a *principiante* (30 semi); `playability_sections` a 30 semi; `interior_reference` sulla punta (30 semi); partite Linux di F e di `interior_reference` (commit separato previsto sul passo 5).

## 8. Proposte per i documenti del Project Manager

- **Backlog**: FIX-020 *In verifica* (passo 0). CR-034 (resto) ridotta: grida tra compagni dentro la casa e caccia senza posizione fatte e provate (A6). Voce nuova: «D-09 di F: la caccia arriva al primo piano dopo chi esce subito» (B-2). Voce nuova, di tipo difetto: «`section_start_is_deterministic` instabile con la macchina carica» (§6 punto 3).
- **`tools/verify.sh` / `verify.ps1`**: aggiungere `trap_reference,trap_careless` alla lista delle partite del controllo rapido quando esisteranno le partite di F (`tools/` è fuori dal mio perimetro).
- **Guida §29.2**: le righe dei sette scenari della trappola e di `house_guard_reachability` (il perimetro ammetteva §29.3).
- **`STATO.md` §5**: le righe di F sopra (non sono ancora una punta di gameplay della milestone).
- **Changelog**: le righe sono nei briefing.

## 9. Checklist di playtest proposta

Già giocabile sul task (passi 0–4):
1. Dal vicolo all'abbaino a *normale*: la strada è come prima; dopo il momento E la campana suona senza pause (HUD acceso) e gli anelli dei passi restano stretti.
2. Momento E, poi aspettare nello studio: a 15 s il sottotitolo «Murder! The merchant!» / «All'assassino! Il mercante!» (in due lingue), a 20 s due guardie alla porta, che gridano.
3. Restare nello studio: le lanterne salgono la scala verso 38 s e la caccia trova il giocatore verso 47 s; si riparte dallo studio buio, campana a martello, guardie di nuovo fuori.
4. A *principiante*: sottotitolo a 25 s, ingresso a 30 s.
5. Uscire subito dopo E, o all'ingresso delle guardie: si passa senza incontrarle (è B-2: da giudicare al playtest).
6. Con F3: livello «caccia» e mete delle due guardie (nascondigli, mai il giocatore); le guardie passano dalle porte e salgono la rampa senza fermarsi sullo spigolo in cima (FIX-020).
7. Ginocchia sul bordo del vano (M2.9 §7): dal ballatoio, guardare se una guardia sotto ha un sospetto.

## 10. Tempi e costi

Lo strumento Agent non c'era: le durate sono quelle del Team Leader nel ruolo di ciascun agente, stimate dai registri e dagli orari dei commit.

| Agente (ruolo) | Passi | Tipo | Durata |
|---|---|---|---|
| Team Leader | lettura, primo blocco, merge, rapporti | coordinamento | circa 45 min |
| `kit-di-livello` | 0, 2, 3 | produzione | circa 65 min (0: 20, 2: 25, 3: 20) |
| `gameplay-ia` | 1 | produzione | circa 15 min |
| `qualita` | 4, 5 (scenari e banco) | produzione | circa 45 min |
| `qualita` | controlli rapidi, prove dei negativi, banco di F, controllo preliminare B-1, `verify` | qualità | circa 70 min |
| **Totale produzione** | | | circa 125 min |
| **Totale qualità** | | | circa 70 min |
| **Quota qualità** | | | circa 36 % del tempo |

La quota supera di poco il 35 %. I motivi:
- il primo controllo preliminare (B-1);
- due riprove dell'instabilità di `section_start_is_deterministic` (§6 punto 3);
- un processo Godot dimenticato da me, uno scenario temporaneo del controllo B-1 lanciato con una build rotta, che ha girato per 35 minuti togliendo CPU a tutte le corsie. L'ho trovato e fermato verso le 19:50. Me ne scuso con le corsie B e C.

Token: dal comando `/cost` a fine sessione.

Banchi completi eseguiti, per il registro di `STATO.md` §5: F su `af56f29`, Linux cloud, *normale*, prologo, 50 semi; `trap_reference` 100 % (27,5 s), `trap_careless_stays` 0 %, `trap_careless_runs` 100 %. Riprova del 16 dicembre, stesso commit e stessi semi: `trap_careless_runs` 50/50 (21,7 s), identica. Con l'imposta (revisione 2), `a10ca19`, 50 semi, *normale*: `trap_reference` 100 % (32,5 s), `trap_careless_stays` 0 %, `trap_careless_runs` 100 % (26,7 s).

Turni del PC: registro `docs/tasks/turni/m2.5.md` (postazione `cloud`). Prima di ogni lavoro pesante ho letto i registri di M2.1 e M2.10 (il 16 dicembre anche quello di M2.11, che non esisteva ancora): erano chiusi.

Note sul lavoro: senza Agent, «nessuno verifica il proprio lavoro» vale solo come separazione di worktree e di ruoli, non di persona. I controlli del PM sul task restano la verifica indipendente.

## Appendice · Primo blocco B-1 (prima del passo 1)

Rapporto originale in `3b4b3ec`. In sintesi: la mesh di navigazione (`agent_radius` 0,5, cotta a porte chiuse) chiudeva ogni varco da 1 m della casa, e in cima alla rampa una guardia diretta a ovest si incastrava contro lo spigolo del solaio. Il PM l'ha risolto con la revisione 1 (passo 0, FIX-020).
