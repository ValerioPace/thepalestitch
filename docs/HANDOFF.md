# The Pale Stitch — Nota di ripresa

Ultimo aggiornamento: 28 novembre 2026. Da leggere **per primo** all'inizio di ogni sessione di lavoro di Claude, poi aggiornare a fine sessione.

## Dove siamo

| | |
|---|---|
| Repository | `X:\Projects\thepalestitch` (sul device dell'utente; remote `github.com/ValerioPace/thepalestitch`) |
| Integrazione | Il committente ha integrato l'iterazione 1 in `feature/prologue` (fast-forward). Lì sta anche il commit delle decisioni D-06…D-10 |
| Branch di lavoro | `feature/iterazione-2`, creato da `feature/prologue` il 28 novembre 2026; **non pushato** |
| Iterazione 1 | Integrata. Le voci restano *In verifica* nel Backlog finché il committente non conferma di chiuderle |
| Iterazione 2 | **Prima parte consegnata per il playtest** (28 novembre 2026): CR-023 e CR-024 *In verifica*, perlustrazione (CR-026, prima parte), banco di giocabilità (CR-027) attivo, FIX-015 corretto, lanterna ridotta |
| Verifica | `tools\verify.ps1` / `tools/verify.sh`: VERIFY GREEN, 75 test, 77 controlli in 23 scenari, circa 30 s |
| Aperto | Percorso di riferimento al **58 %** su 50 semi contro l'80 % di D-09 → decisione **D-15** (raccomandata: ritoccare il livello, non la guardia) |

## Prossima azione

1. Chiedere al committente l'esito del playtest dell'iterazione 2 (guardia "sveglia", preavviso, F3) e la risposta a D-15.
2. Se l'iterazione 1 è accettata, passare le sue voci da *In verifica* a *Chiuse*.
3. Proseguire l'iterazione 2 secondo [PLAN.md](PLAN.md): CR-025 allerta a quattro livelli (D-07, nessun indicatore nell'HUD per D-07b) che governa sguardi e ronda estesa; resto di CR-026; FIX-013; T-2.5 (FIX-007 e taratura secondo D-15), finché il banco rispetta D-09. Lanciare sempre il banco completo: `--scenario=playability_reference --runs=50`.
4. Il prossimo playtest del committente decide se le soglie di percezione (in `Rules/PerceptionRules` e nell'Inspector della guardia) vanno ritoccate.

## Regole di lavoro concordate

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
