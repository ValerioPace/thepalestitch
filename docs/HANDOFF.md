# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 8 dicembre 2026, sera. Da leggere **per primo** all'inizio di ogni sessione di lavoro del Project Manager, insieme al [Briefing](BRIEFING.md) (stato, pregi, difetti, miglioramenti), poi aggiornare a fine sessione. Il Team Leader (Claude Code) legge invece [`CLAUDE.md`](../CLAUDE.md) e l'ordine di lavoro.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`) |
| Pianificazione | **Per milestone e task** (scelta del committente, 28 novembre 2026). Quadro di avanzamento nel [Piano §2.1](PLAN.md#21-quadro-di-avanzamento) |
| Branch | `milestone/m1-fondamenta-modulari` (M1.1–M1.5, impianto e M1.6 passi 1–6); task aperto `task/m1.6-allerta-e-ronda-estesa` (passo 9 in corso). Schema: task `task/m1.<k>-<nome>` e passi `sub/m1.<k>/<agente>-<p>` (Guida §28.1) |
| **Catena di comando dei merge (D-29, 8 dicembre 2026, decisione del committente dichiarata irrevocabile)** | **Team Leader:** pull `--ff-only`, merge `--no-ff` dei `sub/…` nel task, fast-forward, push del `task/…`. **PM e committente:** `milestone/…` (il PM unisce i task completi e verificati). **Solo il committente:** `develop`, feature, `main`. Niente blocchi inutili nei permessi del Team Leader. Permessi applicati dal committente in `.claude/settings.json` (`eb2fd81`); il PM ha corretto una virgola mancante che rendeva il file non valido (task `cf223a9`, milestone nel commit di governo dell'8 dicembre). Restano due divieti in PowerShell (`git merge *`, `HEAD:task/*`): il Team Leader lavora da Bash. `CLAUDE.md` §1–§3 aggiornato dal Team Leader (`9ffc65e`). D-29 nel Piano §4 |
| `develop`, `feature/prologue` | Allineati al merge dell'impianto `9d6448d` per scelta del committente (28 novembre 2026): punto di partenza «t0». Non è un'anomalia |
| M0 · Furtività credibile | Accettata nel playtest del 28 novembre 2026; le voci dell'iterazione 2 restano *In verifica* fino alla chiusura di M1 |
| M1 · Fondamenta modulari | **In corso.** M1.1–M1.5 chiusi; **M1.6**: passi 1–6 uniti nel task e nella milestone l'8 dicembre (dopo il `verify` Linux verde: 291 test, 162 controlli, partite Linux rigenerate a 10 semi); revisione 3 dell'ordine (`ae54548`); **passo 9 (9b) in corso**: con D-29 il Team Leader unisce lui `gameplay-ia-9` e `qualita-9` nel task, fa il push e consegna il rapporto; poi il PM rivede, `verify` Linux, playtest del committente, task nella milestone. **M1.7 e M1.8** attendono ordine e branch dal PM. Ancora da concordare: supervisione basata su un file di changelog |
| Indirizzo del committente (8 dicembre 2026) | Chiudere in fretta il gameplay del prologo e tornarci per iterazioni; ossatura del gioco su molti fronti in parallelo (architettura modulare, scene componibili, storia e capitolo 1, grafica, rendering, suono, filmati di transizione) |
| **Fronte D · grafica, rendering, animazione, regia** | **Pianificato l'8 dicembre 2026** nel [Design n. 2](design/02-resa-grafica-animazione-regia.md): regole R1–R8 di contratto con il gameplay, direzione «incisione notturna», rendering in Godot 4.7.2, pipeline Blender → glTF, animazione a eventi, transizioni e sequenze, quattro nuovi subagenti (`resa-grafica`, `asset-3d`, `animazione`, `regia`), software ipotizzato, distribuzione su M2–M5. Voci CR-039…CR-049 nel [Backlog](BACKLOG.md), CR-019 diventa un'epica; candidati nel Registro degli strumenti §3; D-23…D-28 proposte nel Piano §4. Decisioni da prendere: **D-20, D-23, D-24, D-28** in pre-produzione; D-25, D-26, D-27 all'avvio di M2/M3 |
| Impianto del Team Leader | Unito alla milestone il 28 novembre 2026 (`9d6448d`, `85c3dd0`): `CLAUDE.md`, `.claude/agents/`, `.claude/settings.json`, `docs/tasks/` con i modelli |
| **Lavoro parallelo (D-30, 8 dicembre 2026)** | Corsie con proprietà esclusiva (gameplay, livelli e contenuti, resa, piattaforma), al massimo 2–3 Team Leader, partite di riferimento come arbitro, scena di gioco separata dalla scena visiva, «dividendo» in ogni ordine; sincronizzazione e arbitrato di PM e committente ([Roadmap §6.1](ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30), modello d'ordine §5). Prima coppia parallela: M1.7 (corsia Gameplay, scena `dev/`) e M1.8 (corsia Livelli); `NoiseBus` è di M1.8 (FIX-007), M1.7 lo usa con `Emit` senza modificarlo |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: ultimo `verify` Linux verde l'8 dicembre (291 test, 162 controlli) |
| D-09 | Rispettata: percorso di riferimento al **92 %** su 50 semi (prima di M1.6; il banco per difficoltà arriva con il passo 9) |

**Prospetto per committente e investitori** (da aggiornare e mandare **a ogni iterazione**): pagina «The Pale Stitch · Stato del progetto», https://claude.ai/artifact/NagiyjFjECZ2LNfRNKzV6g. Sei file CSV (cronologia per il Gantt, task di M1, indicatori, fronti di lavoro, decisioni aperte, Backlog), copiati anche nel repository in `docs/prospetto/`: a ogni iterazione si aggiornano lì, si caricano nella pagina e si aggiornano i dataset. Al prossimo aggiornamento: fronte D pianificato, decisioni D-20, D-23…D-29.

**Milestone:** M1 resta aperta fino a M1.6, M1.8 e M1.7 chiusi, poi rilascio `0.3.0`. I fronti di progettazione (storia, grafica, suono, filmati) non richiedono una milestone di codice finché non partono M2 e M3: la pre-produzione del fronte D (Design n. 2 §10.1) si fa ora, senza branch di codice.

## Prossima azione

1. **Committente:** applicare in `.claude/settings.json` i permessi di D-29 (elenco nel messaggio dell'8 dicembre) e fare il commit sul branch del task in corso; decidere D-20, D-23, D-24, D-28 (Design n. 2 §11) e indicare scheda video, risoluzione e frequenza del monitor del PC.
2. **Documenti sincronizzati l'8 dicembre** nel repository (commit di governo sulla milestone): Design n. 2, Backlog con CR-039…CR-049, Registro degli strumenti, Roadmap §6.1, Piano §4 (D-20 aggiornata, D-23…D-28 proposte, D-29 e D-30 prese), modello d'ordine con corsia, proprietà, dividendo e partite di riferimento.
3. **PM, prossima sessione:** ordini di lavoro di **M1.7** (corsia Gameplay) e **M1.8** (corsia Livelli) dal nuovo modello, con i branch `task/…` nati dalla milestone, per due Team Leader in parallelo; in M1.8 valutare la separazione tra scena di gioco e scena visiva del prologo (D-30, regola 3). Aggiornare `docs/tasks/README.md` e Guida §28.1 con D-29 se il Team Leader non l'ha già fatto.
4. **PM, pre-produzione del fronte D:** tavola di riferimento visiva per D-23 e bibbia visiva v0 (`design/03-bibbia-visiva.md`).
5. **Verifica dei branch: modalità 2** (28 novembre 2026). GitHub Actions scartato: nessuna possibilità di addebito. Team Leader: `verify` completo sul PC a ogni consegna, partite Windows. PM: diff e rapporto a ogni consegna; `bash tools/setup-cloud.sh --verify` nel clone **solo quando serve** (cambi di gameplay e chiusura di milestone).
6. Dopo M1.6: M1.7 due guardie e variante solo-dati; M1.8 kit di livello (pilota della modalità parallela). Chiusura di M1 e rilascio `0.3.0` con i criteri di uscita della [Roadmap §4](ROADMAP.md).
7. **D-20** (chi produce gli asset) ora con raccomandazione (Design n. 2 §11: misto senza acquisti); D-01 e D-11 per M2.

## Organizzazione agentica

| Ruolo | Chi | Responsabilità |
|---|---|---|
| Committente e Architetto primario | Valerio | Decisioni di alto livello, approvazioni, playtest; merge delle milestone nelle feature pubblicate e in `develop`, rilasci. Tutti gli rendono conto |
| Project Manager | Ogni sessione di Claude su claude.ai (Project) | Ordini di lavoro, revisione dei task consegnati e **merge dei task nella milestone**, verifica del task integrato, Piano, Backlog, Changelog, nota di ripresa, briefing periodici al committente. Stack e software aggiuntivo si decidono solo tra committente e PM |
| Team Leader | Claude Code locale, attivato dal committente, con i subagenti `gameplay-ia`, `kit-di-livello`, `qualita` (dal fronte D anche `resa-grafica`, `asset-3d`, `animazione`, `regia`, all'avvio di M2/M3), ciascuno nel suo worktree | Fa eseguire i passi dell'ordine; ogni subagente pusha un branch `sub/m<n>.<k>/<agente>-<p>` con il suo briefing; `qualita` verifica ogni passo. **Dal 8 dicembre 2026 (D-29) unisce lui i `sub/…` nel task e ne fa il push**; il rapporto va su `sub/m<n>.<k>/team-leader`. Niente nuovi strumenti, niente decisioni |

**Merge (D-29, 8 dicembre 2026, sostituisce lo schema del 28 novembre).** Il Team Leader unisce i `sub/…` nel task (`merge --no-ff`, nell'ordine del rapporto), aggiorna il task con pull `--ff-only` e ne fa il push. Il PM rivede il task, rilancia il `verify` quando serve (punto 5), consolida il Changelog dai briefing e unisce il task alla milestone quando tutti i passi sono uniti e verificabili. Merge e push del PM dal cloud: repository da autorizzare nella sessione all'avvio (l'8 dicembre negato dal classificatore di sicurezza). Le milestone nelle feature pubblicate e in `develop`: **solo il committente**. Gameplay primario: lo sviluppano i Team Leader; il PM rivede su richiesta le partite automatiche e manda osservazioni critiche (urgenti subito, come nuovo passo; le altre in un backlog da concordare). Push dei subagenti sempre con `HEAD:refs/heads/sub/…`.

Canale: il repository ([`docs/tasks/`](tasks/README.md)); il Claude Code locale non vede il Project. Partite di riferimento su due piattaforme: il Team Leader rigenera `dev/golden/windows`, il PM `dev/golden/linux`.

**Verifica del PM.** Ogni sessione cloud riparte da un ambiente vuoto. Quando servono, .NET SDK 10 e Godot 4.7.2 .NET si installano con `bash tools/setup-cloud.sh` (.NET da Ubuntu, Godot da GitHub, pacchetti NuGet di Godot dallo zip; i test usano `MiniTest`, ADR-011). Se non è possibile, la verifica si limita alla revisione del diff e al rapporto del Team Leader, e lo si dice al committente.

## Regole di lavoro concordate

- **Strumenti (G11):** prima Godot; uno strumento esterno solo se indispensabile per un task, preferibilmente open source, con la scheda del [Registro degli strumenti](tech/TOOLCHAIN.md). **Nessuno strumento o servizio con anche solo una possibilità di addebito** (per questo esclusi GitHub Actions, Git LFS, Cascadeur, gli eseguibili di ArmorPaint). Il committente vuole essere coinvolto e può fornire i software necessari.
- **Gameplay primario: la furtività.** L'andatura è una risorsa: il furtivo è lento, quindi il giocatore deve scegliere quando camminare o correre. Ogni modifica all'IA va rimisurata con il banco (D-09) e non deve togliere questa tensione.
- **Grafica al servizio del gameplay:** regole R1–R8 del [Design n. 2](design/02-resa-grafica-animazione-regia.md) §2 (la luce che si vede è quella che conta, il buio resta buio, animazione senza root motion e nel passo fisico, eventi e non comandi, collisioni separate, transizioni che non spostano il tempo, budget prima della bellezza).
- **Gameplay:** «difficile, non impossibile, nessuna stupidità degli avversari». D-05: busto in luce nel cono → allarme istantaneo; spalla, braccio, gamba in luce → forte sospetto, tempo di reazione, brusche girate di testa. Nessuna scorciatoia di level design: perimetri chiusi da muri, verificati con la mappa di raggiungibilità. Prologo senza frustrazione; dal capitolo 1 tempo non indefinito (CR-038, D-22).
- **Comandi:** furtivo a interruttore con C/Ctrl; corsa con Shift tenuto, al rilascio torna l'andatura scelta (D-04); visibilità neutra durante le azioni (D-03).
- **Eventi:** `GameEvents` è statico: ogni ascoltatore si iscrive in `_EnterTree` e si disiscrive in `_ExitTree`. L'HUD usa solo `Core`; le guardie vedono `IPerceivable`.
- **Numeri degli attori:** solo nei `.tres` di `shared/actors/archetypes/`; cambiarli è un cambio di gameplay: aggiornare `ArchetypeTests` e rigenerare le partite di riferimento.
- **Determinismo degli attori:** i componenti non hanno `_PhysicsProcess` propri; l'ordine di `Brain.Tick` è il contratto delle partite di riferimento. Ogni casualità da `Actor.Random`.
- **Stile:** rientri a 4 spazi (Guida §28.4).
- **Processo:** ciclo e definizione di «fatto» del Piano §1. Verify verde prima di ogni consegna; documentazione aggiornata nello stesso task e copiata anche nel Project claude.ai (`claude/*`, `tech/*`, `design/*`).
- **Scene:** modifiche puntuali ai `.tscn`, mai rigenerati per intero.
- **Commit:** su branch dedicati, sempre compilabili, Id del backlog nel messaggio, identità dell'ultimo autore del repository (`git -c user.name=… -c user.email=…`). Subagenti: solo `sub/…`; Team Leader: `sub/…` e `task/…` (D-29); PM: `task/…` (creazione) e `milestone/…`; feature, `develop` e `main` solo il committente. Permesso di cancellazione nella cartella del repository da richiedere a inizio sessione se si lavora sul device.
- **Lingua:** documentazione in italiano; commenti nel codice in inglese (XML doc).

## Note tecniche per l'ambiente del PM

- Lavorare su una copia nel container (clone da GitHub), verificare, poi fare il push del branch; sul device toccare i file solo se serve, controllando prima `git status` e gli md5.
- Godot nel container: `godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=<dir>`; il verify fallisce anche su ogni riga `ERROR`/`WARNING` del log (eccezione dichiarata per l'avviso di Jolt, Godot #110724).
- Sul device il committente può avere `project.godot` modificato dall'editor (solo riordino di righe): non sovrascriverlo se non serve.
- Sul PC dell'utente: Windows, .NET SDK 10 (10.0.404), Godot in `X:\Installations\Godot_v4.7.2-stable_mono_win64\`. Godot va chiuso prima di cambiare branch, poi martello.
- File di testo con fine riga CRLF sul PC: il `.gitattributes` li normalizza a LF. Prima di ogni commit `git status` e `git add` solo sui file previsti, mai `git add -A`.
- Se l'accesso al repository viene negato dal classificatore (8 dicembre 2026), si lavora sui documenti del Project e si annota qui che cosa va sincronizzato; non si aggira il blocco passando dal device.
