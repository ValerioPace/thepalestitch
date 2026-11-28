# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 28 novembre 2026. Da leggere **per primo** all'inizio di ogni sessione di lavoro di Claude, poi aggiornare a fine sessione.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`) |
| Pianificazione | **Per milestone e task**, non più per iterazioni (scelta del committente, 28 novembre 2026). Quadro di avanzamento nel [Piano §2.1](PLAN.md#21-quadro-di-avanzamento): aggiornarlo nello stesso commit di ogni task |
| Integrazione | Il committente ha integrato M0 (iterazioni 1 e 2) in `feature/prologue` |
| Branch | `milestone/m1-fondamenta-modulari` (M1.1–M1.4, ex `feature/iterazione-3`, cancellato) e un branch per task, `task/m1.<k>-<nome>`, nato dalla milestone (Guida §28.1). Il committente unisce il task alla milestone dopo il playtest. Commit e push dal clone nel container (il push dal device dà 403) |
| M0 · Furtività credibile | Accettata nel playtest del 28 novembre 2026; le voci dell'iterazione 2 restano *In verifica* fino alla chiusura di M1 |
| M1 · Fondamenta modulari | **In corso**: M1.1 e M1.2 chiusi (playtest del 28 novembre 2026), M1.1–M1.5 **chiusi** (playtest del 28 novembre 2026); **prossimo M1.6**. Sessione chiusa in pausa con il [Briefing](BRIEFING.md) |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: VERIFY GREEN, 127 test (18 d'architettura), 89 controlli negli scenari, partite di riferimento identiche |
| D-09 | Rispettata: percorso di riferimento (sequenza del committente) al **92 %** su 50 semi; D-15 chiusa senza ritocchi |

## Prossima azione

0. Leggere il [Briefing](BRIEFING.md) (stato, pregi, difetti, miglioramenti). Il committente deve cancellare `feature/iterazione-3` dal remoto (da qui il 403 lo impedisce). Su Windows: chiudere Godot prima di cambiare branch, poi martello.

1. Leggere la [Roadmap](ROADMAP.md): principio guida, guardrail G1–G11, milestone, organizzazione per specialità. Decisioni D-16…D-19 e D-21 prese; **D-20 aperta** (chi produce gli asset). Gli agenti specializzati e i subagenti paralleli si creano **dopo la chiusura di M1** (Roadmap §6).
2. M1 «Fondamenta modulari» secondo [PLAN.md](PLAN.md), **nell'ordine**: M1.1 partite di riferimento (chiuso) → M1.2 test d'architettura e cartelle (chiuso) → M1.3 attore a componenti (chiuso) → M1.4 archetipi come `.tres` (chiuso) → M1.5 `IPerceivable` e `GameEvents` (chiuso, branch `task/m1.5-percezione-per-contratto`, da unire alla milestone se il committente non l'ha già fatto) → **M1.6** allerta e ronda estesa, primo cambio di gameplay di M1 (branch `task/m1.6-allerta-e-ronda-estesa`) → M1.5 contratti ed eventi (M1.3…M1.5 rifacimenti puri: partite identiche seme per seme; dopo M1.5 consegna per playtest) → M1.6 allerta CR-025 e ronda estesa (cambio di gameplay: `--update-golden`, banco a 50 semi, playtest) → M1.7 due guardie e variante solo-dati → M1.8 kit di livello e FIX-007. Banco completo: `--scenario=playability_reference --runs=50`.
3. Il prossimo playtest del committente decide se le soglie di percezione (in `Rules/PerceptionRules` e nell'Inspector della guardia) vanno ritoccate.

## Organizzazione agentica (decisa il 28 novembre 2026)

| Ruolo | Chi | Responsabilità |
|---|---|---|
| Committente e Architetto primario | Valerio | Decisioni di alto livello, approvazioni, playtest, merge. Tutti gli rendono conto |
| Project Manager | Ogni sessione di Claude su claude.ai (Project) | Ordini di lavoro (`docs/tasks/M<n>.<k>.md`), verifica indipendente dei branch consegnati, Piano, Backlog, Changelog, nota di ripresa, briefing periodici al committente. Stack e software aggiuntivo si decidono solo tra committente e PM |
| Team Leader | Claude Code locale, attivato dal committente, con subagent specializzati | Esegue l'ordine di lavoro sul branch `task/…`, `verify` verde, aggiorna Guida e Architettura per il codice che cambia, consegna `docs/tasks/M<n>.<k>-report.md`. Mero esecutore: niente nuovi strumenti, niente decisioni, niente merge; se serve una scelta si ferma e la scrive nel rapporto |

Canale: il repository (il Claude Code locale non vede il Project). Partite di riferimento su due piattaforme: il Team Leader rigenera `dev/golden/windows`, il PM `dev/golden/linux`.

**Prossima sessione (PM):** preparare l'impianto da far approvare al committente (`CLAUDE.md`, modelli di ordine di lavoro e rapporto, agenti Gameplay e IA, Kit di livello, Qualità in `.claude/agents/`, permessi in `.claude/settings.json`), poi gli ordini di lavoro di M1.6 (Team Leader da solo: cambio di gameplay) e M1.8 (subagent in parallelo: pilota per misurare tempi e costi).

## Regole di lavoro concordate

- **Strumenti (G11):** prima Godot; uno strumento esterno solo se indispensabile per un task, preferibilmente open source, proposto al committente con la scheda del [Registro degli strumenti](tech/TOOLCHAIN.md). Il committente vuole essere coinvolto e può fornire i software necessari.

- **Gameplay primario: la furtività.** L'andatura è una risorsa: il furtivo è lento, quindi il giocatore deve scegliere quando camminare o correre (rischio calcolato). Ogni modifica all'IA va rimisurata con il banco (D-09) e non deve togliere questa tensione.

- **Gameplay:** "difficile, non impossibile, nessuna stupidità degli avversari". D-05: busto in luce nel cono → allarme istantaneo (game over); spalla, braccio, gamba in luce → forte sospetto, tempo di reazione, brusche girate di testa verso vicoli e nascondigli. Nessuna scorciatoia di level design: perimetri chiusi da muri, verificati con la mappa di raggiungibilità.
- **Comandi:** furtivo a interruttore con C/Ctrl; corsa con Shift tenuto, al rilascio torna l'andatura scelta (D-04); visibilità neutra durante le azioni (D-03).
- **Eventi:** `GameEvents` è statico: ogni ascoltatore si iscrive in `_EnterTree` e si disiscrive in `_ExitTree`. L'HUD usa solo `Core`; le guardie vedono `IPerceivable`.
- **Numeri degli attori:** solo nei `.tres` di `shared/actors/archetypes/` (nessun default nel C#); cambiarli è un cambio di gameplay: aggiornare `ArchetypeTests` e rigenerare le partite di riferimento.
- **Stile:** rientri a 4 spazi (Guida §28.4); il committente ha impostato Godot su spazi e IDE esterno.
- **Determinismo degli attori:** i componenti non hanno `_PhysicsProcess` propri; l'ordine di `Brain.Tick` è il contratto delle partite di riferimento. Ogni casualità da `Actor.Random`.
- **Processo:** ciclo e definizione di "fatto" del Piano §1. Verify verde prima di ogni consegna; documentazione (Technical Guide, Architettura, Backlog, Changelog, README, Piano) aggiornata nello stesso task e copiata anche nel Project claude.ai (`claude/PLAN.md`, `claude/BACKLOG.md`, `claude/CHANGELOG.md`, `claude/HANDOFF.md`, `tech/*`, `design/*`).
- **Scene:** modifiche puntuali ai `.tscn`, mai rigenerati per intero.
- **Commit:** su branch dedicati, sempre compilabili, Id del backlog nel messaggio, identità dell'ultimo autore del repository (`git -c user.name=… -c user.email=…`). Push solo dei branch `milestone/…` e `task/…`; mai merge (li fa il committente). Permesso di cancellazione nella cartella del repository da richiedere a inizio sessione (git crea e rimuove file di blocco).
- **Lingua:** documentazione in italiano; commenti nel codice in inglese (XML doc).

## Note tecniche per l'ambiente di Claude

- Lavorare su una copia nel container, verificare, poi copiare sul device i soli file cambiati controllando prima `git status` e gli md5 del device (l'utente può aver modificato scene nell'editor).
- Nel container nuget.org è bloccato: i test usano il runner `tests/ThePaleStitch.Tests/Framework/MiniTest.cs` in stile xUnit (ADR-011).
- Godot nel container: `godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=<dir>`; il verify fallisce anche su ogni riga `ERROR`/`WARNING` del log (anche gli oggetti "leaked at exit": niente allocazioni per tick, query di raycast riusate).
- Sul device il committente può avere `project.godot` modificato dall'editor (solo riordino di righe): non sovrascriverlo se non serve.
- Sul PC dell'utente: .NET SDK 10 (10.0.404), Godot in `X:\Installations\Godot_v4.7.2-stable_mono_win64\`.

- Sul PC dell'utente i file di testo possono comparire con fine riga CRLF: il `.gitattributes` alla radice li normalizza a LF. Prima di ogni commit controllare `git status` e usare `git add` solo sui file previsti, mai `git add -A` alla cieca.
