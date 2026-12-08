# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 8 dicembre 2026, sera (terza sessione). Da leggere **per primo** all'inizio di ogni sessione di lavoro del Project Manager, insieme al [Briefing](BRIEFING.md) (stato, pregi, difetti, miglioramenti), poi aggiornare a fine sessione. Il Team Leader (Claude Code) legge invece [`CLAUDE.md`](../CLAUDE.md) e l'ordine di lavoro.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`, **pubblico**: il PM lo legge sempre in sola lettura dal cloud, anche quando il push è negato) |
| Pianificazione | **Per milestone e task** (scelta del committente, 28 novembre 2026). Quadro di avanzamento nel [Piano §2.1](PLAN.md#21-quadro-di-avanzamento) |
| Branch | `milestone/m1-fondamenta-modulari` (M1.1–M1.5, impianto, M1.6 passi 1–6, commit di governo dell'8 dicembre sera: documenti approvati, D-29 in `CLAUDE.md`, Guida §28.1 e `docs/tasks/README.md`, `docs/tasks/PC.md`). Task aperti: `task/m1.6-allerta-e-ronda-estesa` (passo 9 su `sub/m1.6/gameplay-ia-9`) e **`task/m1.8-kit-di-livello`** (creato l'8 dicembre sera dalla punta della milestone, con `docs/tasks/M1.8/ORDINE.md`). Schema: task `task/m1.<k>-<nome>` e passi `sub/m1.<k>/<agente>-<p>` (Guida §28.1) |
| **Catena di comando dei merge (D-29, 8 dicembre 2026, decisione del committente dichiarata irrevocabile)** | **Team Leader:** pull `--ff-only`, merge `--no-ff` dei `sub/…` nel task, fast-forward, push del `task/…`. **PM e committente:** `milestone/…` (il PM unisce i task completi e verificati). **Solo il committente:** `develop`, feature, `main`. Permessi in `.claude/settings.json` (`eb2fd81`, virgola corretta dal PM in `cf223a9`). Restano due divieti in PowerShell (`git merge *`, `HEAD:task/*`): il Team Leader lavora da Bash. D-29 nel Piano §4; dall'8 dicembre sera anche in `CLAUDE.md`, Guida §28.1 e `docs/tasks/README.md` sulla milestone (la modifica di `CLAUDE.md` è la stessa del task M1.6, `9ffc65e`, ripresa con `cherry-pick -x`: il merge di M1.6 non darà conflitti) |
| `develop`, `feature/prologue` | Allineati al merge dell'impianto `9d6448d` per scelta del committente (28 novembre 2026): punto di partenza «t0». Non è un'anomalia |
| M0 · Furtività credibile | Accettata nel playtest del 28 novembre 2026; le voci dell'iterazione 2 restano *In verifica* fino alla chiusura di M1 |
| M1 · Fondamenta modulari | **In corso.** M1.1–M1.5 chiusi; **M1.6**: passi 1–6 nella milestone; passo 9 in corso (Team Leader A); poi revisione del PM, `verify` Linux, playtest, task nella milestone. **M1.8: branch creato, pronto per il Team Leader B.** **M1.7:** ordine approvato, branch dopo il merge di M1.6. Ancora da concordare: supervisione basata su un file di changelog |
| Indirizzo del committente (8 dicembre 2026) | Chiudere in fretta il gameplay del prologo e tornarci per iterazioni; ossatura del gioco su molti fronti in parallelo (architettura modulare, scene componibili, storia e capitolo 1, grafica, rendering, suono, filmati di transizione) |
| **Ordini M1.7 e M1.8 (approvati l'8 dicembre 2026, con tutte le scelte S)** | Nel Project in `claude/tasks/M1.7/ORDINE.md` e `claude/tasks/M1.8/ORDINE.md`; M1.8 anche nel repository sul suo task. **M1.8** (corsia Livelli, Team Leader B): parte **subito** dalla punta della milestone; kit di livello in modalità parallela interna, cablaggio, **scena visiva separata** (`prologue_visual.tscn` + `SceneSeparationTests`), FIX-007 per ultimo dopo la chiusura di M1.6. **M1.7** (corsia Gameplay, Team Leader A): parte **dopo il merge di M1.6** nella milestone; sentinella solo-dati, `AlertNetwork` (grida, contagio a vista, filtro dei passi alleati), cortile di prova in `dev/`, carico con 12 attori. Scelte S registrate nel Piano §4 |
| **Arbitrati del PM tra le due corsie (8 dicembre 2026)** | (1) Il contratto `PatrolPath`/`SearchPath` (`Node3D` con figli `Marker3D`) resta invariato: nessun task di contratto, nessun file condiviso negli attori. (2) **`NoiseBus` e `GameEvents` non li tocca nessuno dei due** (`shared/senses/` è della corsia Gameplay secondo la Roadmap §6.1). FIX-007 si fa in M1.8 togliendo l'unico emettitore fuori dal passo fisico (la serratura), senza mettere in coda il bus. (3) Le partite del prologo restano identiche in entrambi i task, salvo il passo 8 di M1.8 (FIX-007, ±5 punti, dopo la chiusura di M1.6): un solo cambio di partite alla volta. (4) `shared/player/PlayerController.cs`: solo M1.8, una riga (`ILockpicker`). (5) In `dev/Scenarios.cs` ciascuno aggiunge solo le righe di registrazione nel proprio blocco: conflitto banale, lo risolve il PM al merge nella milestone. (6) Alternanza del PC: file `docs/tasks/PC.md`, una riga per banco, `verify` o carico (chi, cosa, inizio, fine) |
| **Interni del prologo (D-11 e D-12 prese l'8 dicembre 2026)** | Storyboard **approvato** nel [Design n. 4](design/04-prologo-interni.md); tono voluto dal committente: thriller e orrore con suspense. Contenuto: trappola come capro espiatorio per i morti cuciti, registro con il soprannome del giocatore, testa che si gira verso il colletto, pianta a due piani con abbaino come unica uscita, serva che dorme (fetta P3), arrampicata contestuale (**CR-050** nel Backlog), punti di salvataggio all'ingresso e all'inizio di F (D-12) |
| **Fronte D · grafica, rendering, animazione, regia** | Pianificato l'8 dicembre 2026 nel [Design n. 2](design/02-resa-grafica-animazione-regia.md): regole R1–R8, direzione «incisione notturna», pipeline Blender → glTF, quattro nuovi subagenti, CR-039…CR-049, D-23…D-28 proposte. Decisioni da prendere: **D-20, D-23, D-24, D-28** in pre-produzione; D-25, D-26, D-27 all'avvio di M2/M3 |
| Impianto del Team Leader | Unito alla milestone il 28 novembre 2026 (`9d6448d`, `85c3dd0`): `CLAUDE.md`, `.claude/agents/`, `.claude/settings.json`, `docs/tasks/` con i modelli |
| **Lavoro parallelo (D-30, 8 dicembre 2026)** | Corsie con proprietà esclusiva (gameplay, livelli e contenuti, resa, piattaforma), al massimo 2–3 Team Leader, partite di riferimento come arbitro, scena di gioco separata dalla scena visiva, «dividendo» in ogni ordine; sincronizzazione e arbitrato di PM e committente ([Roadmap §6.1](ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30), modello d'ordine §5). Prima coppia parallela: M1.7 e M1.8 |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: ultimo `verify` Linux verde l'8 dicembre (291 test, 162 controlli) |
| D-09 | Rispettata: percorso di riferimento al **92 %** su 50 semi (prima di M1.6; il banco per difficoltà arriva con il passo 9) |

**Prospetto per committente e investitori** (da aggiornare e mandare **a ogni iterazione**): pagina «The Pale Stitch · Stato del progetto», https://claude.ai/artifact/NagiyjFjECZ2LNfRNKzV6g. Sei file CSV (cronologia per il Gantt, task di M1, indicatori, fronti di lavoro, decisioni aperte, Backlog), copiati anche nel repository in `docs/prospetto/`: a ogni iterazione si aggiornano lì, si caricano nella pagina e si aggiornano i dataset. Al prossimo aggiornamento: fronte D pianificato, decisioni D-11, D-12, D-20, D-23…D-30, ordini M1.7 e M1.8 approvati, branch di M1.8, Design n. 4.

**Milestone:** M1 resta aperta fino a M1.6, M1.8 e M1.7 chiusi, poi rilascio `0.3.0`. I fronti di progettazione (storia, grafica, suono, filmati) non richiedono una milestone di codice finché non partono M2 e M3: la pre-produzione del fronte D (Design n. 2 §10.1) e lo storyboard degli interni (Design n. 4) si fanno ora, senza branch di codice.

## Sincronizzazione con il repository

**8 dicembre, terza sessione: fatta dal cloud** con il repository autorizzato nella sessione. Sulla milestone, commit di governo: `docs/design/04-prologo-interni.md`, `docs/PLAN.md` (v1.7), `docs/BACKLOG.md` (CR-050, CR-003, CR-006), questa nota, `docs/tasks/PC.md`, D-29 in `CLAUDE.md` (cherry-pick di `9ffc65e`), nella Guida §28.1 e in `docs/tasks/README.md`. Creato `task/m1.8-kit-di-livello` dalla nuova punta della milestone, con `docs/tasks/M1.8/ORDINE.md`.

Resta da fare:

| Dal Project | Nel repository | Quando |
|---|---|---|
| `claude/tasks/M1.7/ORDINE.md` | `docs/tasks/M1.7/ORDINE.md` su `task/m1.7-due-guardie-e-sentinella` | Alla creazione del branch, **dopo** il merge di M1.6 nella milestone |
| — | Backlog: CR-014 e FIX-007 *In corso* | Al primo rapporto del Team Leader B (avvio effettivo di M1.8) |
| — | Backlog: CR-034, CR-035 *In corso* | All'avvio di M1.7 |

## Prossima azione

1. **Committente:** avviare il **Team Leader B** in un clone separato su `task/m1.8-kit-di-livello` («esegui `docs/tasks/M1.8/ORDINE.md`»). **Team Leader A:** chiude il passo 9 di M1.6; dopo il merge di M1.6 nella milestone, il PM crea il task di M1.7 e il Team Leader A lo esegue.
2. **PM, a ogni merge nella milestone durante la coppia parallela:** porta la milestone nel task aperto dell'altra corsia (Roadmap §6.1, regola 6); prima del passo 8 di M1.8 verifica che M1.6 sia nella milestone; misura tempi, token e attese della coppia parallela (regola 7).
3. **Committente:** decidere D-20, D-23, D-24, D-28 (Design n. 2 §11) e indicare scheda video, risoluzione e frequenza del monitor del PC.
4. **PM, pre-produzione del fronte D:** tavola di riferimento visiva per D-23 e bibbia visiva v0 (`design/03-bibbia-visiva.md`).
5. **Verifica dei branch: modalità 2** (28 novembre 2026). GitHub Actions scartato: nessuna possibilità di addebito. Team Leader: `verify` completo sul PC a ogni consegna, partite Windows. PM: diff e rapporto a ogni consegna; `bash tools/setup-cloud.sh --verify` nel clone **solo quando serve** (cambi di gameplay e chiusura di milestone).
6. Chiusura di M1 e rilascio `0.3.0` con i criteri di uscita della [Roadmap §4](ROADMAP.md). Poi M2 dettagliata con le fette P1–P4 del Design n. 4 e le decisioni D-01, D-11, D-12, D-24, D-27.

## Organizzazione agentica

| Ruolo | Chi | Responsabilità |
|---|---|---|
| Committente e Architetto primario | Valerio | Decisioni di alto livello, approvazioni, playtest; merge delle milestone nelle feature pubblicate e in `develop`, rilasci. Tutti gli rendono conto |
| Project Manager | Ogni sessione di Claude su claude.ai (Project) | Ordini di lavoro, revisione dei task consegnati e **merge dei task nella milestone**, verifica del task integrato, Piano, Backlog, Changelog, nota di ripresa, briefing periodici al committente; arbitrato tra le corsie. Stack e software aggiuntivo si decidono solo tra committente e PM |
| Team Leader | Claude Code locale, attivato dal committente, con i subagenti `gameplay-ia`, `kit-di-livello`, `qualita` (dal fronte D anche `resa-grafica`, `asset-3d`, `animazione`, `regia`, all'avvio di M2/M3), ciascuno nel suo worktree. Dalla coppia M1.7/M1.8: **A** nella corsia Gameplay, **B** nella corsia Livelli, ciascuno nel proprio clone | Fa eseguire i passi dell'ordine; ogni subagente pusha un branch `sub/m<n>.<k>/<agente>-<p>` con il suo briefing; `qualita` verifica ogni passo. **Dal 8 dicembre 2026 (D-29) unisce lui i `sub/…` nel task e ne fa il push**; il rapporto va su `sub/m<n>.<k>/team-leader`. Niente nuovi strumenti, niente decisioni |

**Merge (D-29, 8 dicembre 2026, sostituisce lo schema del 28 novembre).** Il Team Leader unisce i `sub/…` nel task (`merge --no-ff`, nell'ordine del rapporto), aggiorna il task con pull `--ff-only` e ne fa il push. Il PM rivede il task, rilancia il `verify` quando serve (punto 5), consolida il Changelog dai briefing e unisce il task alla milestone quando tutti i passi sono uniti e verificabili. Merge e push del PM dal cloud: repository da autorizzare nella sessione all'avvio (l'8 dicembre negato due volte dal classificatore di sicurezza, poi riuscito nella terza sessione). Le milestone nelle feature pubblicate e in `develop`: **solo il committente**. Gameplay primario: lo sviluppano i Team Leader; il PM rivede su richiesta le partite automatiche e manda osservazioni critiche (urgenti subito, come nuovo passo; le altre in un backlog da concordare). Push dei subagenti sempre con `HEAD:refs/heads/sub/…`.

Canale: il repository ([`docs/tasks/`](tasks/README.md)); il Claude Code locale non vede il Project. Partite di riferimento su due piattaforme: il Team Leader rigenera `dev/golden/windows`, il PM `dev/golden/linux`.

**Verifica del PM.** Ogni sessione cloud riparte da un ambiente vuoto. Quando servono, .NET SDK 10 e Godot 4.7.2 .NET si installano con `bash tools/setup-cloud.sh` (.NET da Ubuntu, Godot da GitHub, pacchetti NuGet di Godot dallo zip; i test usano `MiniTest`, ADR-011). Se non è possibile, la verifica si limita alla revisione del diff e al rapporto del Team Leader, e lo si dice al committente.

## Regole di lavoro concordate

- **Strumenti (G11):** prima Godot; uno strumento esterno solo se indispensabile per un task, preferibilmente open source, con la scheda del [Registro degli strumenti](tech/TOOLCHAIN.md). **Nessuno strumento o servizio con anche solo una possibilità di addebito** (per questo esclusi GitHub Actions, Git LFS, Cascadeur, gli eseguibili di ArmorPaint). Il committente vuole essere coinvolto e può fornire i software necessari.
- **Gameplay primario: la furtività.** L'andatura è una risorsa: il furtivo è lento, quindi il giocatore deve scegliere quando camminare o correre. Ogni modifica all'IA va rimisurata con il banco (D-09) e non deve togliere questa tensione.
- **Grafica al servizio del gameplay:** regole R1–R8 del [Design n. 2](design/02-resa-grafica-animazione-regia.md) §2.
- **Gameplay:** «difficile, non impossibile, nessuna stupidità degli avversari». D-05: busto in luce nel cono → allarme istantaneo; spalla, braccio, gamba in luce → forte sospetto, tempo di reazione, brusche girate di testa. Nessuna scorciatoia di level design: perimetri chiusi da muri, verificati con la mappa di raggiungibilità. Prologo senza frustrazione; dal capitolo 1 tempo non indefinito (CR-038, D-22).
- **Comandi:** furtivo a interruttore con C/Ctrl; corsa con Shift tenuto, al rilascio torna l'andatura scelta (D-04); visibilità neutra durante le azioni (D-03).
- **Eventi:** `GameEvents` è statico: ogni ascoltatore si iscrive in `_EnterTree` e si disiscrive in `_ExitTree`. L'HUD usa solo `Core`; le guardie vedono `IPerceivable`.
- **Numeri degli attori:** solo nei `.tres` di `shared/actors/archetypes/`; cambiarli è un cambio di gameplay: aggiornare `ArchetypeTests` e rigenerare le partite di riferimento.
- **Determinismo degli attori:** i componenti non hanno `_PhysicsProcess` propri; l'ordine di `Brain.Tick` è il contratto delle partite di riferimento. Ogni casualità da `Actor.Random`.
- **Scene di gioco e visive (D-30, regola 3):** dalla M1.8 ogni livello ha la scena di gioco e una `*_visual.tscn` istanziata come `Visual`; `SceneSeparationTests` lo controlla. La mesh di navigazione legge solo i collider statici.
- **Stile:** rientri a 4 spazi (Guida §28.4).
- **Processo:** ciclo e definizione di «fatto» del Piano §1. Verify verde prima di ogni consegna; documentazione aggiornata nello stesso task e copiata anche nel Project claude.ai (`claude/*`, `tech/*`, `design/*`).
- **Scene:** modifiche puntuali ai `.tscn`, mai rigenerati per intero.
- **Commit:** su branch dedicati, sempre compilabili, Id del backlog nel messaggio, identità dell'ultimo autore del repository (`git -c user.name=… -c user.email=…`). Subagenti: solo `sub/…`; Team Leader: `sub/…` e `task/…` (D-29); PM: `task/…` (creazione) e `milestone/…`; feature, `develop` e `main` solo il committente. Permesso di cancellazione nella cartella del repository da richiedere a inizio sessione se si lavora sul device.
- **Lingua:** documentazione in italiano; commenti nel codice in inglese (XML doc).

## Note tecniche per l'ambiente del PM

- Lavorare su una copia nel container (clone da GitHub), verificare, poi fare il push del branch; sul device toccare i file solo se serve, controllando prima `git status` e gli md5.
- Il repository è pubblico: per leggerlo basta `add_repo` con accesso in lettura e `git clone --depth 1 --no-single-branch`; il push richiede `add_repo` con accesso `push`, che il classificatore può negare. Push con `-c push.negotiate=true`.
- Godot nel container: `godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=<dir>`; il verify fallisce anche su ogni riga `ERROR`/`WARNING` del log (eccezione dichiarata per l'avviso di Jolt, Godot #110724).
- Sul device il committente può avere `project.godot` modificato dall'editor (solo riordino di righe): non sovrascriverlo se non serve.
- Sul PC dell'utente: Windows, .NET SDK 10 (10.0.404), Godot in `X:\Installations\Godot_v4.7.2-stable_mono_win64\`. Godot va chiuso prima di cambiare branch, poi martello.
- File di testo con fine riga CRLF sul PC: il `.gitattributes` li normalizza a LF. Prima di ogni commit `git status` e `git add` solo sui file previsti, mai `git add -A`.
- Se l'accesso al repository in scrittura viene negato dal classificatore, si lavora sui documenti del Project e si annota qui che cosa va sincronizzato; non si aggira il blocco passando dal device.
