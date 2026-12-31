# Changelog

Tutte le modifiche rilevanti al progetto sono registrate in questo file.

Il formato segue [Keep a Changelog 1.1.0](https://keepachangelog.com/it-IT/1.1.0/) e il progetto adotta il [Versionamento Semantico](https://semver.org/lang/it/). Finché la versione principale è 0 il gioco è in sviluppo e ogni versione minore può cambiare qualsiasi cosa.

Ogni voce cita, quando c'è, l'Id del [Backlog](docs/BACKLOG.md).

Categorie: **Aggiunto** per nuove funzioni, **Modificato** per cambiamenti a funzioni esistenti, **Deprecato** per funzioni che verranno rimosse, **Rimosso**, **Corretto** per i difetti, **Sicurezza**.

## [Unreleased]

### Aggiunto

- **La riva, la resa, la cella** (M2.21, CR-065, CR-070): tre silenziosi che lo vogliono morto, cinque della ronda che lo vogliono vivo, la resa nella luce delle lanterne, il risveglio e il titolo del capitolo primo. La diga porta alla riva invece che al menu; il salvataggio si cancella nella cella.
- **La serva si nota** (M2.22, CR-003): figura di donna su un fianco, respiro che si sente e che si ferma se la si disturba, luce del focolare, una scritta sola.

- La serva che dorme in cucina: i gradini che scricchiolano la svegliano, viene a vedere con la candela e grida solo se vede il busto in luce. In più il suo giaciglio, l'archetipo `sleeper.tres`, le regole del sonno e il banco per ogni mestiere e veste (M2.8, CR-003, CR-036).
- **Il Canale dell'Abbazia** (M2.16, CR-065): dal chiusino alla diga, con fili tesi, ondate e anelli, assi marce, ronda alle grate, due inseguitori, otto ratti e il bastone.
- **Corpo a corpo** nel cortile di prova (M2.20, CR-070): bastone, scansata, ratti che anticipano la corsa, uomo con la spada con fendente rapido e caricato. Tre bastonate abbattono una guardia, due ben assestate con lo Strangolatore (D-63).
- **Fuga dai tetti, il percorso** (M2.7, CR-050, D-47): dall'abbaino si passa ai tetti di Woolgate, da G0 alla bottega del candelaio, senza nemici; assi solide, marce e cedevoli, tegole che scivolano, cadute con ripartenza rapida; sezione `roofs` salvata su disco. Nel kit: `SlipEdge`, `BreakablePlank`, `FallZone`, `IRoofWalker`, `LevelAttempt.Fail()` e `LeaveTo()`.
- **Salto su Spazio** (M2.7, CR-050), acceso solo sui tetti, con ombra che segna l'atterraggio.
- **Fiato** (M2.7, CR-063, D-48) in tutto il gioco, con il filo nell'HUD che compare solo quando non è pieno.
- **Il mestiere si sente sui tetti** (M2.7, D-54): scivolo, tenuta delle assi, atterraggio, secondo fiato.
- Scenari dei tetti (`roofs_*`, `jump_is_off_in_the_street`) e `HarrowmereMapTests`, che tiene uguali strada e tetti (M2.7, D-50).
- **I tetti si leggono** (M2.17, CR-068, D-57, D-58): sommità in piombo o in assito, falda di tegole più ripida verso il bordo, pietra e graticcio, assi a tavole; generati da codice (`tools/kitgen/roofs`), collider invariati. Piedi e ombra seguono la falda (`SlopeFooting`).
- Superficie «Tegole» sui tetti, con il rumore del selciato (M2.14).
- **Frecce sui tetti** (M2.14, CR-064, D-49, D-51): quattro arcieri tirano d'anticipo, con corda, scia e segno a terra; i ripari fermano le frecce, che si piantano. Insieme fisso di 24 frecce riusate.
- **Salute** (M2.14, CR-063, D-48): la prima freccia ferisce e fa barcollare, la seconda uccide; il filo della salute compare solo da feriti.
- **La fuga fino al chiusino** (M2.15, CR-050, D-47): il grasso sulla bottega, la discesa lenta dalla grondaia, la freccia di sbarramento all'angolo, i Banchi delle Erbe con arcieri e due guardie, il chiusino da forzare; punti di controllo `gutter` e `drain`. Vantaggi di Tagliaborse, Avvelenatore e Strangolatore (D-54). Nel kit: `PickupItem`, `SlideDescent`, `BarrageArcher`, `LaneArcher`.
- **Inseguitori** (M2.14, CR-064): due guardie con la lanterna escono dall'abbaino, rallentano se ti perdono di vista, deviano se ti vedono sullo stesso tetto.
- **Casa del mercante in graybox** (P1, M2.4, CR-003, CR-014 parte 2): tre piani, sottotetto e tetto; contratto di sezione `LevelSection` e `LevelAttempt` (ADR-023).
- **Punti di controllo** (M2.6, CR-006, D-12, ADR-024): ogni sezione dichiarata è un punto di ripartenza in memoria; dopo una cattura si riparte dall'ultimo raggiunto.
- **Salvataggio su disco e «Riprendi»** (M2.12, CR-006, D-46): il punto di controllo e il personaggio si scrivono su disco in modo atomico; «Riprendi» nel menu riparte da lì; un salvataggio non valido si ignora; la fine del prologo lo cancella.
- **Sensi su più piani** (M2.9): il rumore attraversa i solai attenuato (`NoiseBus.Damped`), la vista resta sul piano della guardia; sotto-scene visive degli attori.
- **Suono minimo** (M2.10, CR-007 prima parte): passi, porte, serratura, campana e grida sintetizzati da `SoundBoard`, posizionati nello spazio.
- **Lookdev procedurale** (M2.1, CR-039, ADR-025): tratteggio guidato dalla luce sommata, moduli visivi generati in `shared/render/modules/`, scena `LookdevAlley`.
- **Interni visibili in graybox** (M2.11, CR-001): il piano in cui entri si scoperchia, le facciate rivolte alla camera scendono a 1 m, sagoma del personaggio dietro i muri.
- **La trappola (momento F)** (M2.5, CR-034, Design n. 4 §3 F): spenta la candela la campana suona a martello; due guardie entrano dal piede della scala con un ritardo loro (0–3 s) e cercano stanza per stanza senza sapere dove sei, scegliendo a caso tra i nascondigli quasi equidistanti; l'imposta dell'abbaino va forzata con un'azione tenuta e rumorosa (5 s a *normale*, 6 a *principiante*, 4 a *difficile*); ripartenza dal punto di controllo `trap`. Per ora è una scena di tensione: la prova vera è CR-060.
- Kit di livello: `TimedArrival` (arrivi a tempo con avviso), guardie che entrano già in caccia (`StartsHunting`), fattore di difficoltà `ScriptedGraceScale` (M2.5).
- **Banco per sezioni** (M2.5, criterio d'uscita di M2): strada, interno D–E e trappola F, ciascuna dal suo punto di controllo; trappola a 50 semi: riferimento 50/50, negligenti 0/50 e 0/50 (D-09).
- Partite di riferimento Linux di F e `interior_reference` fino alla fine del momento E (CR-028, D-21).

### Modificato
- Il Topo di Tetto sui tetti salta spendendo meno fiato (5 invece di 8) e riprende fiato prima da fermo e in furtivo (18 al secondo invece di 14) (M2.18, D-59, CR-067). Il banco dei tetti riposa in punti di fiato e ha una seconda misura con un giocatore impreciso.
- **Si scivola di più verso il bordo** (M2.14, CR-050, D-58): le tegole perdonano di più all'inizio, meno sul ciglio.
- Le assi tra i tetti suonano di legno; quelle che cedono scricchiolano (M2.14, D-58).
- La colombaia del granaio è spostata sul lato del vicolo, per riparare dal suo arciere (M2.14, CR-064).
- Il prologo non finisce più all'abbaino, ma sulla bottega del candelaio (M2.7).
- **Muri a zoccolo negli interni** (M2.13, CR-001, D-01): entrando in un piano tutti i muri rivolti alla camera, perimetrali e interni, scendono a 0,3 m; porte, inferriate e scuri seguono il loro muro. Pavimento nascosto medio dal 94 % al 28,5 %.
- Controllo rapido del Team Leader con un solo comando (`verify.ps1 -Quick`, `verify.sh --quick`, D-37).

### Corretto

- **I difetti del video del 31 dicembre 2026** (M2.23, FIX-022): segni visibili tra un piano e l'altro, assi al primo piano della casa, frecce conficcate, scritte sovrapposte ai fili, studio buio, suggerimenti ripetuti, puntatore durante il gioco.
- Il segno a terra di una freccia non finisce più sotto il suolo quando il tiro mira a terra (M2.15).
- Una richiesta di sezione rimasta appesa non fa più partire il livello successivo da una sezione che non ha (M2.7).
- I banchi della trappola non cadono più dopo un'uscita dall'abbaino (M2.7).
- Le guardie attraversano porte e varchi della casa e salgono al primo piano senza incastrarsi (FIX-020, M2.5).
- La copia solo ombra di una mesh che svanisce è sua figlia: una porta aperta non lascia più la sua ombra (M2.13).
- Scenari del salvataggio indipendenti dalla lingua del sistema (M2.12; regola generale in CR-061).

### Aggiunto (M1)
- **Due guardie e allarme condiviso** (CR-034 parte 1, M1.7): grida sul `NoiseBus` all'ingresso in caccia e all'allarme, l'alleato che le sente va al punto del grido; contagio a vista di un gradino fino a *sospettoso*; passi dei compagni ignorati. `AlertNetwork` e `GroupRules` non conoscono il giocatore.
- **Sentinella solo dati** (CR-036, M1.7): `sentry.tres` accanto a `watchman.tres`, senza classi nuove; tiene il posto, si volta e perlustra vicino.
- Cortile di prova `dev/scenes/GroupYard.tscn` con banco del gruppo (riferimento 49/50, negligenti 0/50) e scenario di carico `load_twelve_actors` con budget di raggi nel `verify` (CR-035, M1.7).
- Scenario `scene_reload_survives_gc` e test `Scene_changes_go_through_the_router_only` (FIX-018, ADR-022).
- **Kit di livello** (CR-014 parte 1, M1.8): `PatrolRoute`, `SearchPointSet`, `AmbientNoiseSource`, `TutorialTrigger`, `ObjectiveTracker`, `LockInteraction` (con `ILockpicker`), configurabili nell'Inspector, con regole pure in `shared/level_kit/rules/`; scena `dev/scenes/KitSmoke.tscn` fatta solo di componenti e senza script di livello; scenari `kit_works_without_a_level_script` e `prologue_is_wired_with_the_kit`.
- **Scena visiva separata** (CR-014, D-30, ADR-021, M1.8): `levels/prologue/prologue_visual.tscn`, istanziata come `Visual`, con mesh, aspetto delle superfici, fiamme e ambiente; la scena di gioco tiene collider, luci di gioco, aree, marcatori e componenti. `SceneSeparationTests` lo fa rispettare a ogni livello; Guida §23.5 e §26.11.
- Scenari `noises_are_emitted_in_physics` e `lock_time_is_fps_independent` (FIX-007, M1.8).
- **Allerta a quattro livelli** (CR-025, D-07, M1.6): *calmo*, *inquieto*, *sospettoso*, *in caccia*. Sale con il tempo passato nel livello (dopo una grazia, fino a un tetto) e con indagini, scatti di testa e spaventi seri; scende lentamente nella ronda tranquilla. Governa sguardi (media dimezzata a ogni gradino, D-06), cono focale, guadagno della vista, soste e passo di ronda. A *normale* nel prologo, restando fermi, la guardia è inquieta dopo 3 minuti e sospettosa dopo 4 minuti e mezzo; il solo tempo non porta alla caccia. Uno spavento serio tiene il gradino per 80 s, poi scende di uno alla volta. Numeri in `watch_awareness.tres` e `watch_alert_*.tres`, regole in `AwarenessRules`.
- **Ronda estesa e caccia** (CR-026, M1.6): da *sospettosa*, dopo ogni sosta, la guardia visita a rotazione i nascondigli vicini al punto di ronda; *in caccia* lascia la ronda (stato `Hunt`) e controlla tutti i nascondigli a ciclo, vicolo compreso fino in fondo; scendendo riprende la ronda dal punto più vicino. Regole in `ReconRules`.
- **Difficoltà e avanzamento** (D-22, NTH-003 per i soli dati, M1.6): `DifficultyDef` con i profili *principiante*, *normale*, *difficile*, interpolati sull'avanzamento (0 nel prologo, 1 a fine gioco); `Actor.Pace` risolve i fattori una volta per tentativo. Il gioco gira a *normale* con avanzamento 0 finché non c'è il menu.
- `GameEvents.AlertLevelChanged` al cambio di gradino; l'HUD non lo ascolta (D-07b, nuova regola d'architettura).
- Pannello F3: livello d'allerta e inquietudine sopra ogni guardia, difficoltà e avanzamento; F4 cicla la difficoltà e F5 l'avanzamento, dal tentativo successivo (M1.6).
- Scenari `alert_rises_with_time`, `alert_fades_after_a_scare`, `reaction_time_follows_difficulty`, `calm_guard_never_enters_alley`, `hunting_guard_walks_alley_to_the_end`, `suspicious_round_has_extra_stops`, con prova negativa; banco per difficoltà (`--difficulty`, `--progression`, `playability_by_difficulty`) e misura dell'indugio (`playability_dawdling`, con i controlli di gradualità a 180 s) (CR-025, CR-026, D-09, D-22).
- Partite di riferimento Windows (`dev/golden/windows/`, 50 semi) accanto a quelle Linux (D-21).
- **Lavoro per corsie** (D-29, D-30, 8 dicembre 2026): il Team Leader unisce i passi nel task e ne fa il push; fino a tre Team Leader in parallelo, ciascuno nella sua corsia; ordini di sincronizzazione e di chiusura sulla milestone in `docs/tasks/STATO.md`, turni del PC in `docs/tasks/turni/`.
- **Subagenti nei worktree** (28 novembre 2026): ogni passo di un ordine di lavoro è eseguito da un subagente nel suo worktree git e consegnato su un branch `sub/m<n>.<k>/<agente>-<passo>` con il suo briefing (modello `docs/tasks/_modelli/BRIEFING.md`, righe del Changelog comprese); il Project Manager rivede e unisce i passi nel task e i task nella milestone; feature pubblicate e `develop` restano al committente (Guida §28.1). Permessi: worktree dalla punta corrente, push consentito solo sui `sub/*`.
- `tools/setup-cloud.sh`: un comando installa .NET SDK 10 e Godot 4.7.2 .NET in una sessione cloud di Claude, per le verifiche del Project Manager (modalità di verifica divisa, 28 novembre 2026); con `--verify` lancia anche la verifica completa.
- **Impianto del Team Leader** (organizzazione agentica del 28 novembre 2026): `CLAUDE.md` con ruolo e regole di Claude Code sul PC; subagenti `gameplay-ia`, `kit-di-livello` e `qualita` in `.claude/agents/`; permessi in `.claude/settings.json` (niente merge, push protetti, niente nuovi strumenti, documenti di governo in sola lettura); canale degli ordini di lavoro e dei rapporti in `docs/tasks/` con i due modelli.
- **Test d'architettura** (CR-029, M1.2): sette regole sulle dipendenze tra moduli, verificate a ogni `verify` (82 test unitari).
- **Partite di riferimento** (CR-028, D-21): il banco salva esito e storia di ogni seme in `dev/golden/<piattaforma>/`; il `verify` le confronta seme per seme sulla stessa piattaforma, per percentuale tra piattaforme diverse; `--update-golden` per registrarle.
- **Percezione per parti del corpo** (CR-023, D-05): sette punti che seguono la postura, luce misurata punto per punto. Busto illuminato nel cono entro 10 m: allarme immediato. Spalla, braccio o gamba illuminati: forte sospetto (almeno 0,6, mai oltre 0,9), la guardia si ferma e fissa il punto.
- **Periferia, presenza e sguardi** (CR-024, D-06): periferia di ±90° e 6 m che fa voltare la guardia; presenza percepita da ogni lato entro 2,5 m in piedi e 1 m in furtivo; sguardi spontanei imprevedibili (media 10 s, metà verso i nascondigli). Ogni reazione ha un preavviso di 0,6 s: la guardia si ferma, alza la lanterna, compare un `?` ocra, poi si volta di scatto.
- **Perlustrazione** (CR-026, prima parte): dopo un'indagine con sospetto alto la guardia controlla fino a tre nascondigli vicini, entrando nei vicoli. Undici nascondigli marcati nel prologo (`SearchPoints`, D-08).
- **Seme della partita** (D-10): nuovo a ogni tentativo, stampato nell'Output e mostrato in F3; forzabile per riprodurre una partita.
- **Banco di giocabilità** (CR-027, D-09): un giocatore automatico gioca il prologo con molti semi. Il percorso di riferimento è la sequenza trovata dal committente nel playtest (94 % su 50 semi); i tre percorsi negligenti falliscono sempre.
- Guardia "di piantone" (`Sentry`, `PostAt`) per livelli e scenari.
- Pannello F3: cono focale, periferia, cerchio della presenza, nascondigli, punti del corpo colorati, sguardo in corso, seme.
- **Verifica automatica** (CR-011 parte 1, CR-012): `tools/verify.ps1` e `tools/verify.sh` eseguono compilazione con avvisi trattati come errori, test unitari, importazione e scenari di gioco; esito VERIFY GREEN o RED con rapporto in `verify-report/`. `global.json` impone il .NET SDK 10.
- **Test unitari** (`tests/ThePaleStitch.Tests`, 44 casi): formule di furtività e personaggio, coerenza di layer, azioni di input, scene, interpolazione e testi localizzati.
- **Banco di scenari** (`dev/ScenarioRunner.tscn`, 11 scenari, 37 controlli): il gioco gira senza finestra a 144 fps simulati e verifica collisioni, udito della guardia, suggerimenti, furtivo, uscita al menu, cambi scena, fluidità e perimetro del prologo con la **mappa di raggiungibilità**.
- **Pannello di debug della furtività** (CR-020), tasto F3 nelle build di debug: coni e sospetto delle guardie, linea di vista, raggi di luce, valori numerici.
- Classi pure `Rules/StealthRules` e `Rules/CharacterRules` con le formule del gameplay; `Core/PhysicsLayers` con i layer fisici (CR-008).
- Andatura *Immobile* durante le azioni (testo "Immobile" nell'HUD).
- Documento di architettura del software (`docs/tech/ARCHITECTURE.md`): moduli, dipendenze, flussi a runtime, layer fisici, configurazione, decisioni architetturali.
- Technical Guide (`docs/tech/TECHNICAL_GUIDE.md`): fondamenti di sviluppo con Godot 4 .NET per chi non ha esperienza di videogiochi, spiegazione passo passo di tutti i sistemi del progetto, ricette operative, diagnosi, flusso di lavoro con git.
- Backlog (`docs/BACKLOG.md`) con 13 difetti, 20 change request e 9 integrazioni nice to have emersi dall'analisi della versione 0.0.1.
- Questo changelog.

### Modificato (M1)
- Un'unica porta per i cambi di scena, `SceneRouter.ChangeScene`; i dati globali (archetipi, profili, `DifficultyDef`) restano caricati per tutto il gioco in `Core.ResidentResources` (ADR-022, Architettura §13.11, Guida §29.6).
- La percezione prende lo spazio fisico una volta sola e rilascia subito il risultato dei raggi (§13.11, regola 5).
- Il prologo è composto con il kit di livello e diviso in scena di gioco e scena visiva; `PrologueLevel` collega soltanto e non ha più `_Process`. Il gioco non cambia: partite di riferimento identiche su Windows e Linux, banco a 50 semi 46/50 (CR-014, M1.8).
- **Regole di verifica** (D-37, 12 dicembre 2026): controllo rapido a ogni passo, `verify` completo una volta per task, banco in due tempi (30 semi appaiati, 50 nella zona grigia e nelle accettazioni), registro del banco in `docs/tasks/STATO.md` §5, tempi divisi tra produzione e qualità ([CLAUDE.md §5](CLAUDE.md)).
- I tempi di reazione e la ricognizione della guardia seguono la difficoltà (D-22, M1.6): a *normale* nel prologo il preavviso passa da 0,6 a 0,78 s, il sospetto da vista e presenza cresce a ×0,85, l'oblio è ×1,25; quota degli sguardi verso i nascondigli 0,4 (`GazeProfile.HidingGlanceShare`, prima fissa nel codice), spazzata 1,8 s, 3 nascondigli per perlustrazione. L'allarme istantaneo del busto in luce (D-05) e il contatto (~0,63 s, guadagno base) non cambiano con il grado.
- Gli sguardi spontanei usano l'esponente del livello d'allerta; da *calmo* restano identici (D-06).
- `archetypes_are_valid` valida anche i profili di difficoltà; gli scenari sul preavviso usano il preavviso effettivo (M1.6).
- **Percezione per contratto ed eventi di gioco** (CR-010, M1.5): le guardie percepiscono un `IPerceivable` invece del giocatore; l'HUD mostra ciò che arriva da `GameEvents` invece di interrogare giocatore e guardie; il livello riceve l'allarme dagli eventi. Spezzato il ciclo tra giocatore e kit di livello. Nessun cambiamento di gioco: partite di riferimento identiche.
- **I numeri della guardia sono un archetipo** (CR-031, M1.4, D-17): `shared/actors/archetypes/watchman.tres` con tre profili riusabili (sensi, consapevolezza, sguardo). Si modificano nell'Inspector aprendo il file; una variante è una copia. Validazione all'avvio. Nessun cambiamento di gioco: partite di riferimento identiche.
- Branch per milestone e task (`milestone/m<n>-<nome>`, `task/m<n>.<k>-<nome>`, Guida §28.1); `feature/iterazione-3` diventa `milestone/m1-fondamenta-modulari`.
- Stile dei sorgenti: `.editorconfig` alla radice (4 spazi, LF) e verifica che fallisce sui rientri a tabulazione (Guida §28.4).
- **La guardia è un attore a componenti** (CR-030, M1.3, D-16): sensi, consapevolezza, sguardo, movimento, lanterna e segno sono nodi figli di `Watchman.tscn`, ciascuno con i suoi numeri nell'Inspector; il modo di pensare è un cervello (`WatchBrain`) con metodo modello e stati come classi. Nessun cambiamento di gioco: partite di riferimento identiche, banco al 92 % come prima.
- Il percorso della guardia si ricalcola solo quando cambia la meta, non più 60 volte al secondo durante la ronda (FIX-013, prima parte).
- **Struttura del progetto per moduli** (CR-032, M1.2, D-18): il codice è diviso in `shared/` (condiviso), `frontend/` (schermate), `levels/prologue/` e `dev/`, una cartella per namespace (`Actors`, `Senses`, `LevelKit`, `Levels.Prologue`, `Frontend`…). I percorsi delle schermate stanno in `Frontend.Routes`; il condiviso torna al menu con `SceneRouter.GoHome()`. Nessun cambiamento di gioco: partite di riferimento identiche.
- **Pianificazione per milestone e task** al posto delle iterazioni (Piano §2, con quadro di avanzamento); i task di M1 si chiamano M1.1…M1.8.
- Iterazione 1 chiusa dopo il playtest del 28 novembre 2026.
- Il cono visivo della guardia arriva a 20 m (prima 14): da lontano un corpo illuminato fa salire il sospetto, non scatta subito l'allarme.
- Una figura scura si nota tanto più quanto stacca dal buio e il doppio se si muove; ferma nell'ombra profonda quasi non si vede.
- La guardia si volta di scatto anche verso i rumori che sente.
- Lanterna della guardia più realistica, a candela: raggio 4,5 m ed energia 1,3 (prima 6,5 m e 1,6).
- **Furtivo a interruttore** (CR-022): C o Ctrl attivano il furtivo, una seconda pressione lo disattiva. Shift tenuto premuto corre; al rilascio si torna all'andatura scelta (D-04).
- I suggerimenti del tutorial nominano i tasti tramite segnaposto riempiti con i tasti reali della Input Map (FIX-009); i testi nominano C prima di Ctrl.
- Rinominati `VariantDef`, `Variant()`, `VariantId` in `DyeDef`, `Dye()`, `DyeId` (FIX-012).
- **Prologo, perimetro del livello** (CR-021): chiusi i quattro varchi che permettevano di aggirare la ronda passando dietro le case o ai lati del cortile. Nuovi corpi `WestOutbuilding`, `AlleyEnd`, `LeanTo`; muri del cortile `YardWallWest` e `YardWallEast` alti 3,5 m. L'area raggiungibile passa da 2.713 a 382 m²; il vicolo resta come nascondiglio cieco.
- Documento di design: premessa narrativa confermata; nuovi principi di level design (§5.1).
- Piano dei task agentici (`docs/PLAN.md`) con iterazioni e registro delle decisioni.
- Backlog: nuove voci CR-022…CR-027 dal playtest del 21 novembre 2026 (furtivo a interruttore, percezione per parti del corpo, sguardi e visione periferica, allerta nel tempo, ronda adattiva, test di giocabilità automatici); CR-015 diventa un'epica.
- Documento di design: principio della furtività e scarti misurati rispetto al comportamento attuale.
- Backlog: CR-021 chiusa, aggiunta NTH-010 (saltare il prologo), CR-003 non più in attesa della premessa.
- README: prerequisiti (.NET SDK 10) e indice dei documenti.
### Corretto (M1)
- Crash fatale di Godot .NET ricaricando una scena (`gchandle.is_released()`, guardia senza archetipo), dovuto a una corsa tra il GC e la cache delle risorse (FIX-018, M1.7).
- `DebugOverlay` non trattiene più le guardie uscite dalla scena (M1.7).
- Serratura e campana avanzano nel passo fisico invece che a ogni frame disegnato: durata dello scasso, raschi e mascheramento della campana non dipendono più dalla frequenza del monitor, e nessun rumore viene emesso fuori dal passo fisico (prima 9 in tre partite, ora 0). Partite di riferimento e banco invariati (FIX-007, M1.8).
- La campana, uscendo dalla scena mentre suona, azzera il mascheramento dei passi (CR-014, M1.8).
- La guardia ricalcola il percorso solo se la meta si sposta di oltre 0,5 m (FIX-013, seconda parte).
- Lo stesso seme ora ripete sempre la stessa partita: tremolio di torce e lanterna legato al seme e al passo fisico; scenari indipendenti dall'ordine di esecuzione (FIX-016).
- La guardia non resta più incastrata contro gli spigoli quando va a indagare (FIX-015).
- Giocatore e guardia non si attraversano più (FIX-001).
- Movimento fluido sui monitor oltre 60 Hz grazie all'interpolazione fisica (FIX-002).
- Un rumore non abbassa più il sospetto della guardia; la distanza si misura dalle orecchie (FIX-003).
- La campana non cancella più le istruzioni della serratura: notifiche e istruzioni sono due canali distinti (FIX-004).
- Durante la serratura la visibilità è neutra invece che ridotta come in furtivo (FIX-005, D-03).
- Formula del mascheramento sonoro in un solo punto; la barra del rumore mostra il raggio realmente emesso (FIX-006).
- I cambi scena richiesti durante una dissolvenza non vanno persi; gli errori vengono registrati (FIX-008).
- Animazioni dei suggerimenti non più sovrapposte (FIX-010).
- Dopo la cattura, uscire al menu prima della ripartenza non ricarica più il livello sopra il menu (FIX-014, trovato dal banco di scenari).

### Rimosso (M1)
- Codice inutilizzato: `GameState.HasProfile`, `SceneRouter.Boot` (FIX-011).

### Documentazione (M1)
- Registro degli strumenti (`docs/tech/TOOLCHAIN.md`) con la regola G11 (prima Godot; strumenti esterni solo se indispensabili, preferibilmente open source, con scheda di adozione) e le valutazioni anticipate; CR-037 partite automatiche su larga scala.
- Roadmap (`docs/ROADMAP.md`): principio guida, guardrail G1–G10, sei tracce parallele, milestone M0–M5, obiettivi a breve termine. Architettura §13: architettura obiettivo a componenti, cervello a stati, archetipi come risorse, separazione `shared/` e `levels/`. Piano: iterazione 3 «Fondamenta modulari» e decisioni D-16…D-21. Backlog: CR-028…CR-036.
- Technical Guide: interpolazione fisica (§5.5), andature e furtivo a interruttore, canali dei suggerimenti, nuovo capitolo §29 sulla verifica automatica. Architettura 1.1: namespace `Rules` e `Dev`, layer corretti, ADR-010…014.

- `project.godot` riformattato dall'editor di Godot all'apertura del progetto: stessa configurazione, formattazione diversa delle azioni di input; la riga `locale/fallback="en"` è stata rimossa perché uguale al valore predefinito.

## [0.0.1] — 2026-11-14

Prima bozza giocabile (graybox). Commit `b5b2eec` *feat: prima stesura bozza prologo*.

### Aggiunto
- **Progetto**: Godot 4.7.2 .NET, C#, rendering Forward+, fisica Jolt; soluzione `The Pale Stitch.sln` e progetto `The Pale Stitch.csproj` (namespace radice `ThePaleStitch`).
- **Infrastruttura**: autoload `GameState` (personaggio, lingua, video visto, impostazioni in `user://settings.cfg`) e `SceneRouter` (cambi scena con dissolvenza al nero); azioni di input centralizzate in `InputActions`.
- **Schermate**: avvio con avvertimento; video iniziale in-engine di 5 inquadrature con narrazione a sottotitoli e titolo cucito (74 s, saltabile, mostrato solo al primo avvio); menu principale con cambio lingua; creazione del personaggio in tre passi (mestiere, veste con tinta, volto e soprannome); HUD; menu di pausa.
- **Personaggio**: 4 mestieri su 6 abilità, 4 costumi con 3 tinte ciascuno, 6 volti, 6 soprannomi; effetti su rumore, visibilità e tempo di scasso.
- **Furtività**: sensore di luce con raycast verso le luci del gruppo `stealth_light`; bus dei rumori con attenuazione dei muri e mascheramento ambientale; 5 superfici con rumorosità diverse; anelli di rumore disegnati a terra.
- **Camera**: vista isometrica ortografica con rotazione a scatti di 90°; prima persona libera e d'azione.
- **IA**: guardia con lanterna, ronda, indagine sui rumori e su ciò che vede, allarme; navigazione su mesh calcolata all'avvio del livello.
- **Prologo**: strada notturna con torce, ronda, campana dell'abbazia, serratura della casa del mercante; tutorial contestuale; fine del graybox alla serratura aperta, ricomincio in caso di allarme.
- **Interfaccia**: tema unico `pale_theme.tres`, font IM Fell English (licenza OFL), shader di nebbia per i menu e di vignettatura per la prima persona, controlli disegnati (occhio della luce, punti abilità, cucitura, ritratto).
- **Localizzazione**: 128 chiavi in inglese e italiano.
- **Documentazione**: documento di design del prologo, del video e delle schermate (`docs/design/01-prologo-video-schermate.md`).

### Problemi noti
- Vedi [Backlog](docs/BACKLOG.md), sezione FIX.

[Unreleased]: https://github.com/ValerioPace/thepalestitch/compare/b5b2eec...develop
[0.0.1]: https://github.com/ValerioPace/thepalestitch/commit/b5b2eec
