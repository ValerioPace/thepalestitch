# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 28 novembre 2026. Da leggere **per primo** all'inizio di ogni sessione di lavoro del Project Manager, insieme al [Briefing](BRIEFING.md) (stato, pregi, difetti, miglioramenti), poi aggiornare a fine sessione. Il Team Leader (Claude Code) legge invece [`CLAUDE.md`](../CLAUDE.md) e l'ordine di lavoro.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`) |
| Pianificazione | **Per milestone e task** (scelta del committente, 28 novembre 2026). Quadro di avanzamento nel [Piano §2.1](PLAN.md#21-quadro-di-avanzamento) |
| Branch | `milestone/m1-fondamenta-modulari` (M1.1–M1.5, punta `164dbb0`) con i task `task/m1.<k>-<nome>` e i passi `sub/m1.<k>/<agente>-<p>` (Guida §28.1). Il PM unisce i passi nel task e i task completi nella milestone; il committente la milestone nelle feature e in `develop`. Il PM committa e fa il push dal clone nel container (il push dal device dà 403) |
| `develop`, `feature/prologue` | Allineati al merge dell'impianto `9d6448d` per scelta del committente (28 novembre 2026): punto di partenza «t0» prima del lavoro del Team Leader. Non è un'anomalia |
| M0 · Furtività credibile | Accettata nel playtest del 28 novembre 2026; le voci dell'iterazione 2 restano *In verifica* fino alla chiusura di M1 |
| M1 · Fondamenta modulari | **In corso**: M1.1–M1.5 **chiusi** (playtest del 28 novembre 2026); **prossimo M1.6**, il primo eseguito dal Team Leader. Fotografia alla pausa nel [Briefing](BRIEFING.md) |
| Impianto del Team Leader | **Unito alla milestone** il 28 novembre 2026 (`9d6448d`): `CLAUDE.md`, `.claude/agents/`, `.claude/settings.json`, `docs/tasks/` con i modelli |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: VERIFY GREEN, 127 test (18 d'architettura), 89 controlli negli scenari, partite di riferimento identiche |
| D-09 | Rispettata: percorso di riferimento (sequenza del committente) al **92 %** su 50 semi |

## Prossima azione

1. **Committente:** impianto unito. Alla prima apertura di Claude Code nella radice del repository, accettare la fiducia nella cartella: le regole `allow` del `settings.json` valgono solo dopo.
2. **PM:** scrivere gli ordini di lavoro dai modelli di `docs/tasks/_modelli/`, ciascuno sul branch del suo task nato dalla milestone:
   - **M1.6** allerta a livelli e ronda estesa (CR-025, resto di CR-026, D-07, soglia di FIX-013): Team Leader in modalità **sequenziale**, perché è un cambio di gameplay (`--update-golden` su Windows, banco a 50 semi, playtest);
   - **M1.8** kit di livello e tempo fisico (CR-014 parte 1, FIX-007): modalità **parallela** con `kit-di-livello` e `qualita`, come pilota per misurare tempi e costi dei subagenti.
3. **Verifica dei branch: modalità 2 (decisione del committente, 28 novembre 2026).** GitHub Actions **scartato**: anche con quota gratuita e limite di spesa a 0, sui repository privati resta una possibilità di addebito, e il committente non ne accetta nessuna. CR-011 parte 2 (CI) resta ferma finché non c'è un'opzione senza alcun addebito possibile. La verifica si divide:
   - **Team Leader:** `verify` completo sul PC a ogni consegna, con le partite di riferimento Windows: è la verifica ufficiale del branch;
   - **PM:** controlla diff e rapporto a ogni consegna; installa .NET SDK 10 e Godot 4.7.2 con `tools/setup-cloud.sh` (un comando, versioni esatte, senza finestra) e rilancia il `verify` con le partite Linux **solo quando serve davvero**: cambi di gameplay (M1.6, M1.7) e chiusura di milestone;
   - `tools/setup-cloud.sh` è pronto e collaudato (28 novembre 2026: da zero in 23 s, `verify` verde in 32 s con partite Linux identiche). Uso: `bash tools/setup-cloud.sh --verify` nel clone. Prossima sessione PM: l'ordine di lavoro di M1.6. Il repository va autorizzato nella sessione PM per clone e push (il 28 novembre il push era negato).
4. Dopo M1.6: M1.7 due guardie e variante solo-dati. Chiusura di M1 e rilascio `0.3.0` quando valgono i criteri di uscita della [Roadmap §4](ROADMAP.md).
5. **D-20 aperta** (chi produce gli asset), da preparare per M3; D-01 e D-11 per M2.

## Organizzazione agentica (decisa il 28 novembre 2026)

| Ruolo | Chi | Responsabilità |
|---|---|---|
| Committente e Architetto primario | Valerio | Decisioni di alto livello, approvazioni, playtest; merge delle milestone nelle feature pubblicate e in `develop`, rilasci. Tutti gli rendono conto |
| Project Manager | Ogni sessione di Claude su claude.ai (Project) | Ordini di lavoro, revisione e merge dei `sub/…` nel task e dei task nella milestone, verifica del task integrato, Piano, Backlog, Changelog, nota di ripresa, briefing periodici al committente. Stack e software aggiuntivo si decidono solo tra committente e PM |
| Team Leader | Claude Code locale, attivato dal committente, con i subagenti `gameplay-ia`, `kit-di-livello`, `qualita`, ciascuno nel suo worktree | Fa eseguire i passi dell'ordine: ogni subagente pusha un branch `sub/m<n>.<k>/<agente>-<p>` con il suo briefing (righe del Changelog comprese), `qualita` verifica ogni passo; il rapporto va su `sub/m<n>.<k>/team-leader`. Mero esecutore: niente nuovi strumenti, niente decisioni, niente merge |

**Merge (decisione del committente, 28 novembre 2026):** il PM rivede e unisce i `sub/…` nel task (`merge --no-ff`, nell'ordine del rapporto), rilancia il `verify` sul task integrato, consolida il Changelog dai briefing, e unisce il task alla milestone quando tutti i passi sono uniti e verificabili. Merge e push dal cloud: il repository va autorizzato nella sessione PM all'avvio. Le milestone nelle feature pubblicate e in `develop`: **solo il committente**. Gameplay primario: lo sviluppano i Team Leader; il PM rivede su richiesta le partite automatiche e manda osservazioni critiche (urgenti subito, come nuovo passo; le altre in un backlog da concordare). Schema completo in `docs/tasks/README.md` e Guida §28.1.

Canale: il repository ([`docs/tasks/`](tasks/README.md)); il Claude Code locale non vede il Project. Partite di riferimento su due piattaforme: il Team Leader rigenera `dev/golden/windows`, il PM `dev/golden/linux`.

**Verifica del PM.** Ogni sessione cloud riparte da un ambiente vuoto: .NET SDK 10 e Godot 4.7.2 .NET non ci sono (non c'erano neanche il 28 novembre). Quando servono (punto 3) si installano con `bash tools/setup-cloud.sh` (.NET da Ubuntu, Godot da GitHub, pacchetti NuGet di Godot dallo zip: nuget.org e i server Microsoft sono bloccati; i test usano `MiniTest`, ADR-011). Se non è possibile, la verifica si limita alla revisione del diff e al rapporto del Team Leader, e lo si dice al committente.

## Regole di lavoro concordate

- **Strumenti (G11):** prima Godot; uno strumento esterno solo se indispensabile per un task, preferibilmente open source, proposto al committente con la scheda del [Registro degli strumenti](tech/TOOLCHAIN.md). Il committente vuole essere coinvolto e può fornire i software necessari.
- **Gameplay primario: la furtività.** L'andatura è una risorsa: il furtivo è lento, quindi il giocatore deve scegliere quando camminare o correre (rischio calcolato). Ogni modifica all'IA va rimisurata con il banco (D-09) e non deve togliere questa tensione.
- **Gameplay:** "difficile, non impossibile, nessuna stupidità degli avversari". D-05: busto in luce nel cono → allarme istantaneo (game over); spalla, braccio, gamba in luce → forte sospetto, tempo di reazione, brusche girate di testa verso vicoli e nascondigli. Nessuna scorciatoia di level design: perimetri chiusi da muri, verificati con la mappa di raggiungibilità.
- **Comandi:** furtivo a interruttore con C/Ctrl; corsa con Shift tenuto, al rilascio torna l'andatura scelta (D-04); visibilità neutra durante le azioni (D-03).
- **Eventi:** `GameEvents` è statico: ogni ascoltatore si iscrive in `_EnterTree` e si disiscrive in `_ExitTree`. L'HUD usa solo `Core`; le guardie vedono `IPerceivable`.
- **Numeri degli attori:** solo nei `.tres` di `shared/actors/archetypes/` (nessun default nel C#); cambiarli è un cambio di gameplay: aggiornare `ArchetypeTests` e rigenerare le partite di riferimento.
- **Determinismo degli attori:** i componenti non hanno `_PhysicsProcess` propri; l'ordine di `Brain.Tick` è il contratto delle partite di riferimento. Ogni casualità da `Actor.Random`.
- **Stile:** rientri a 4 spazi (Guida §28.4); il committente ha impostato Godot su spazi e IDE esterno.
- **Processo:** ciclo e definizione di "fatto" del Piano §1. Verify verde prima di ogni consegna; documentazione aggiornata nello stesso task e copiata anche nel Project claude.ai (`claude/PLAN.md`, `claude/BACKLOG.md`, `claude/CHANGELOG.md`, `claude/HANDOFF.md`, `tech/*`, `design/*`).
- **Scene:** modifiche puntuali ai `.tscn`, mai rigenerati per intero.
- **Commit:** su branch dedicati, sempre compilabili, Id del backlog nel messaggio, identità dell'ultimo autore del repository (`git -c user.name=… -c user.email=…`). Il PM crea i `task/…`, unisce i `sub/…` e i task e fa il push di `task/…` e `milestone/…`; subagenti e Team Leader pushano solo i `sub/…`; feature, `develop` e `main` solo il committente. Permesso di cancellazione nella cartella del repository da richiedere a inizio sessione (git crea e rimuove file di blocco).
- **Lingua:** documentazione in italiano; commenti nel codice in inglese (XML doc).

## Note tecniche per l'ambiente del PM

- Lavorare su una copia nel container (clone da GitHub), verificare, poi fare il push del branch; sul device toccare i file solo se serve, controllando prima `git status` e gli md5 (l'utente può aver modificato scene nell'editor).
- Godot nel container: `godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=<dir>`; il verify fallisce anche su ogni riga `ERROR`/`WARNING` del log (anche gli oggetti "leaked at exit").
- Sul device il committente può avere `project.godot` modificato dall'editor (solo riordino di righe): non sovrascriverlo se non serve.
- Sul PC dell'utente: Windows, .NET SDK 10 (10.0.404), Godot in `X:\Installations\Godot_v4.7.2-stable_mono_win64\`. Godot va chiuso prima di cambiare branch, poi martello.
- Sul PC dell'utente i file di testo possono comparire con fine riga CRLF: il `.gitattributes` alla radice li normalizza a LF. Prima di ogni commit controllare `git status` e usare `git add` solo sui file previsti, mai `git add -A`.
