# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 28 novembre 2026. Da leggere **per primo** all'inizio di ogni sessione di lavoro di Claude, poi aggiornare a fine sessione.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`) |
| Integrazione | Il committente ha integrato l'iterazione 1 in `feature/prologue` (fast-forward). Lì sta anche il commit delle decisioni D-06…D-10 |
| Branch di lavoro | `feature/iterazione-2`, creato da `feature/prologue` il 28 novembre 2026; **non pushato** |
| Iterazione 1 | Integrata e **chiusa** il 28 novembre 2026 |
| Iterazione 2 | **Prima parte accettata nel playtest** del 28 novembre 2026 (CR-023, CR-024, perlustrazione, banco CR-027, FIX-015, lanterna); le voci restano *In verifica* fino a fine iterazione |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: VERIFY GREEN, 75 test, 77 controlli in 23 scenari, circa 30 s |
| D-09 | Rispettata: percorso di riferimento (sequenza del committente) al **94 %** su 50 semi; D-15 chiusa senza ritocchi |

## Prossima azione

1. Leggere la [Roadmap](ROADMAP.md): principio guida, guardrail G1–G11, milestone, organizzazione per specialità. Decisioni D-16…D-19 e D-21 prese; **D-20 aperta** (chi produce gli asset). Chiedere se creare gli agenti specializzati (Roadmap §6).
2. Iterazione 3 «Fondamenta modulari» secondo [PLAN.md](PLAN.md), **nell'ordine**: T-3.1 partite di riferimento (**fatto**, in verifica) → T-3.2 test d'architettura e cartelle → T-3.3…T-3.5 rifacimenti puri (partite identiche seme per seme) → T-3.6 allerta CR-025 e ronda estesa (cambio di gameplay: banco a 50 semi e playtest) → T-3.7 due guardie e variante solo-dati → T-3.8 kit di livello e FIX-007. Lanciare sempre il banco completo: `--scenario=playability_reference --runs=50`.
3. Il prossimo playtest del committente decide se le soglie di percezione (in `Rules/PerceptionRules` e nell'Inspector della guardia) vanno ritoccate.

## Regole di lavoro concordate

- **Strumenti (G11):** prima Godot; uno strumento esterno solo se indispensabile per un task, preferibilmente open source, proposto al committente con la scheda del [Registro degli strumenti](tech/TOOLCHAIN.md). Il committente vuole essere coinvolto e può fornire i software necessari.

- **Gameplay primario: la furtività.** L'andatura è una risorsa: il furtivo è lento, quindi il giocatore deve scegliere quando camminare o correre (rischio calcolato). Ogni modifica all'IA va rimisurata con il banco (D-09) e non deve togliere questa tensione.

- **Gameplay:** "difficile, non impossibile, nessuna stupidità degli avversari". D-05: busto in luce nel cono → allarme istantaneo (game over); spalla, braccio, gamba in luce → forte sospetto, tempo di reazione, brusche girate di testa verso vicoli e nascondigli. Nessuna scorciatoia di level design: perimetri chiusi da muri, verificati con la mappa di raggiungibilità.
- **Comandi:** furtivo a interruttore con C/Ctrl; corsa con Shift tenuto, al rilascio torna l'andatura scelta (D-04); visibilità neutra durante le azioni (D-03).
- **Processo:** ciclo e definizione di "fatto" del Piano §1. Verify verde prima di ogni consegna; documentazione (Technical Guide, Architettura, Backlog, Changelog, README, Piano) aggiornata nello stesso task e copiata anche nel Project claude.ai (`claude/PLAN.md`, `claude/BACKLOG.md`, `claude/CHANGELOG.md`, `claude/HANDOFF.md`, `tech/*`, `design/*`).
- **Scene:** modifiche puntuali ai `.tscn`, mai rigenerati per intero.
- **Commit:** su branch dedicati, sempre compilabili, Id del backlog nel messaggio, identità dell'ultimo autore del repository (`git -c user.name=… -c user.email=…`), mai push. Permesso di cancellazione nella cartella del repository da richiedere a inizio sessione (git crea e rimuove file di blocco).
- **Lingua:** documentazione in italiano; commenti nel codice in inglese (XML doc).

## Note tecniche per l'ambiente di Claude

- Lavorare su una copia nel container, verificare, poi copiare sul device i soli file cambiati controllando prima `git status` e gli md5 del device (l'utente può aver modificato scene nell'editor).
- Nel container nuget.org è bloccato: i test usano il runner `tests/ThePaleStitch.Tests/Framework/MiniTest.cs` in stile xUnit (ADR-011).
- Godot nel container: `godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --report=<dir>`; il verify fallisce anche su ogni riga `ERROR`/`WARNING` del log (anche gli oggetti "leaked at exit": niente allocazioni per tick, query di raycast riusate).
- Sul device il committente può avere `project.godot` modificato dall'editor (solo riordino di righe): non sovrascriverlo se non serve.
- Sul PC dell'utente: .NET SDK 10 (10.0.404), Godot in `X:\Installations\Godot_v4.7.2-stable_mono_win64\`.

- Sul PC dell'utente i file di testo possono comparire con fine riga CRLF: il `.gitattributes` alla radice li normalizza a LF. Prima di ogni commit controllare `git status` e usare `git add` solo sui file previsti, mai `git add -A` alla cieca.
