# Rapporto M1.8 · Kit di livello, tempo fisico e scena visiva separata

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato l'8 dicembre 2026; [REVISIONI.md](REVISIONI.md) (revisione 2) |
| Branch del rapporto | `sub/m1.8/team-leader` (nato dalla punta del task `41d0e3c`) |
| Base | `task/m1.8-kit-di-livello` a `bfea953` (ordine) → `41d0e3c` (tutti i passi uniti) |
| Inizio · fine | 8 dicembre 2026, 15:18 · 12 dicembre 2026, 15:10 circa (sessione interrotta dall'8 sera al 12 mattina) |
| Esito del verify | **VERIFY: GREEN** su `bd24c50` (codice identico al task integrato `41d0e3c`): 325 test (24 d'architettura), 182 controlli negli scenari, solo l'avviso Jolt tollerato |
| Ordini di sincronizzazione | **S-1** eseguito l'8 dicembre, merge `402b91d`; **S-3** eseguito (verifica del 6, passi 7, 8, 9); **S-6** eseguito il 12 dicembre, merge **`3ee6cbb`** |

## 1. In breve

Il prologo è ora composto con componenti riusabili del kit (`PatrolRoute`, `SearchPointSet`, `AmbientNoiseSource`, `TutorialTrigger`, `ObjectiveTracker`, `LockInteraction`): `PrologueLevel` collega soltanto, senza `_Process`. La scena del prologo è divisa in scena di gioco e scena visiva (`prologue_visual.tscn`), con un test che fa rispettare la divisione a ogni livello futuro. Serratura e campana avanzano nel passo fisico (FIX-007): nessun rumore fuori passo, serratura uguale a 60 e 144 Hz.

**Il gioco non cambia:** partite di riferimento identiche seme per seme dopo ogni passo, anche dopo FIX-007; banco a 50 semi identico (riferimento 46/50, negligenti 0/50). Al committente restano alcune scelte non urgenti (§7) e il playtest (§9).

## 2. Branch uniti, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` | Merge nel task |
|---|---|---|---|---|---|
| 1 | `sub/m1.8/qualita-1` | `6123f6f` | [sub/qualita-1.md](sub/qualita-1.md) | misura (VERIFY GREEN) | `fbb7453` |
| 1b | `sub/m1.8/qualita-1b` | `2e88fc7` | [sub/qualita-1b.md](sub/qualita-1b.md) | build e test | `8a9fe97` |
| 2 | `sub/m1.8/kit-di-livello-2` | `5881aa7` | [sub/kit-di-livello-2.md](sub/kit-di-livello-2.md) | build e test, revisione TL | `8f51616` |
| 3 | `sub/m1.8/kit-di-livello-3` | `4a7ea34` | [sub/kit-di-livello-3.md](sub/kit-di-livello-3.md) | build e test, revisione TL | `27bcbd8` |
| 4 | `sub/m1.8/kit-di-livello-4` | `c603701` | [sub/kit-di-livello-4.md](sub/kit-di-livello-4.md) | build e test, revisione TL | `bc74620` |
| 5 | `sub/m1.8/kit-di-livello-5` | `0af3ed5` | [sub/kit-di-livello-5.md](sub/kit-di-livello-5.md) | build e test, revisione TL | `ee5cef4` |
| 6 | `sub/m1.8/kit-di-livello-6` | `ca0a362` | [sub/kit-di-livello-6.md](sub/kit-di-livello-6.md) | `qualita-6v`: GREEN | `0f5e4c1` |
| — | milestone (S-1) | `377974e` | — | — | `402b91d` |
| 6v | `sub/m1.8/qualita-6v` | `87bf583` | [sub/qualita-6v.md](sub/qualita-6v.md) | — | `3da2eaf` |
| 7 | `sub/m1.8/kit-di-livello-7` | `ec3a868` | [sub/kit-di-livello-7.md](sub/kit-di-livello-7.md) | `qualita-7v`: GREEN | `3e11bb9` |
| 7v | `sub/m1.8/qualita-7v` | `4a74599` | [sub/qualita-7v.md](sub/qualita-7v.md) | — | `1101d00` |
| — | milestone (S-6, D-37) | `09784e6` | — | — | `3ee6cbb` |
| 8 | `sub/m1.8/kit-di-livello-8` | `7239639` | [sub/kit-di-livello-8.md](sub/kit-di-livello-8.md) | `qualita-9`: GREEN | `8631cdd` |
| 9 | `sub/m1.8/qualita-9` | `433e4a7` | [sub/qualita-9.md](sub/qualita-9.md) | verifica finale indipendente (Opus) | `41d0e3c` |

Punta del task dopo tutti i merge: **`41d0e3c`**. I passi 2–5 sono partiti insieme dalla stessa punta (`8a9fe97`) e sono stati uniti nell'ordine 2, 3, 4, 5 senza conflitti.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde | Verificato | `qualita-9`, `bd24c50`, 14:21–14:29 del 12 dicembre: 325 test, 182 controlli, 0 avvisi, solo Jolt. Nessun file di codice, test o strumenti cambia tra `bd24c50` e `41d0e3c` |
| A2 | Partite identiche dopo i passi 6 e 7 | Verificato | `qualita-6v` (`2bbf52a`) e `qualita-7v` (`ec3a868`): «10 games identical» per i quattro percorsi |
| A3 | Area raggiungibile 385 m² (revisione 2), stessa forma | Verificato (area e punti) | `prologue_reachability` 385 m², vicolo, cortile e sette punti irraggiungibili come al passo 1, dopo i passi 6, 7 e 8. La forma non è confrontata da un controllo automatico (§7) |
| A4 | `PrologueLevel` senza logica di gioco, contratto `dev/` invariato | Verificato | `qualita-6v`: nessun `_Process`; `DoorOpened`, `BellRinging`, `SecondsToBell`, `OnAlarm(Node)`, `After` e i percorsi di nodo invariati; `dev/` cambiato solo nel §5 |
| A5 | Kit senza script di livello | Verificato | `kit_works_without_a_level_script` (5 controlli), radice di `KitSmoke.tscn` senza script |
| A6 | Separazione delle scene, collaudo | Verificato | `SceneSeparationTests` (4 test); collaudo fatto da `kit-di-livello-7` e ripetuto da `qualita-7v`: mesh nella scena di gioco e corpo nella visiva fanno fallire il test, poi ripristino |
| A7 | Nessun rumore fuori dal passo fisico | Verificato | `noises_are_emitted_in_physics`: 0 fuori, 142 dentro (prima: 9 fuori, 133 dentro); con `_Process` rimesso apposta lo scenario fallisce |
| A8 | Serratura indipendente dagli FPS | Verificato | `lock_time_is_fps_independent` a `--fixed-fps 60` e `144`: 90 passi fisici in entrambi; con il vecchio codice a 144 Hz: 217 avanzamenti fuori passo |
| A9 | Banco entro ±5 punti e dentro D-09; partite Windows rigenerate | Verificato | Banco a 50 semi identico al «prima» (scarto 0); partite **non cambiate**, quindi **nessuna rigenerazione** in `dev/golden/windows/` |
| A10 | Regole d'architettura | Verificato | `ArchitectureTests` 24/24; `level_kit` non usa `Player` né `Actors` |

## 4. Numeri prima e dopo

| Misura | Prima (`bfea953`) | Dopo (`bd24c50` = `41d0e3c` per il codice) |
|---|---|---|
| Banco, percorso di riferimento (50 semi, *normale*) | 46/50 (92 %), media 55,8 s | 46/50 (92 %), media 55,8 s |
| Negligenti (50 semi ciascuno) | fermo 0/50 · dritto 0/50 · torcia 0/50 | 0/50 · 0/50 · 0/50 |
| Partite di riferimento | — | **identiche** a ogni passo, anche dopo FIX-007 |
| Rumori fuori dal passo fisico (3 partite) | 9 (`Tool`), 133 dentro | 0, 142 dentro |
| Serratura a 60 / 144 Hz | avanzamenti legati ai frame (216 a 144 Hz) | 90 / 90 passi fisici |
| Area raggiungibile | 385 m² | 385 m² |
| Test unitari · controlli scenari | 291 · 162 | 325 · 182 |

Numeri nuovi introdotti (nessuno di gioco):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `Bell` (prologo, `KitSmoke`) | `process_physics_priority` | −2 | Ordine di prima: la campana aggiorna la maschera prima del rumore della serratura |
| `MerchantDoor` (prologo, `KitSmoke`) | `process_physics_priority` | −1 | idem |
| `Tutorial/Hint*` | bordo ovest X | −100, −16, −13, −8, −2, 15 | Soglie della vecchia tabella `Hints` |
| `Tutorial/Hint*` | estensione | X fino a 29, Z da −11 a 3,5, Y 0–2 | Muri della scena (§6, punto 6) |
| `KitSmoke` campana | `Every`, `Seconds`, `FirstAt` | 4 s, 2 s, 0,25 | Solo prova |

Valori di campana (32 s, 7 s, 0,5, salita 4, discesa 3) e serratura (2,2 m, 0,6 s) sono i default esportati dei componenti, uguali a quelli di prima.

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `dev/LevelKitScenarios.cs` | Misure del «prima», contratto di `PrologueLevel` usato da `dev/` |
| 1b | `tests/…/ThePaleStitch.Tests.csproj` | Regole pure del kit (`shared/level_kit/rules/`) compilate nei test |
| 2 | `PatrolRoute.cs`, `SearchPointSet.cs`, `PointSetNode.cs`, `rules/PointSetRules.cs` | Ronda e nascondigli come `Node3D` con figli `Marker3D` (contratto con la guardia invariato), disegno di debug nell'editor |
| 3 | `AmbientNoiseSource.cs`, `rules/BellRules.cs` | Campana riusabile con inviluppo come regola pura |
| 4 | `TutorialTrigger.cs`, `ObjectiveTracker.cs`, `rules/TutorialRules.cs` | Suggerimenti ad aree, obiettivo con evento C#; `GameEvents` invariato |
| 5 | `LockInteraction.cs`, `ILockpicker.cs`, `rules/LockRules.cs`, `PlayerController.cs` (dichiarazione e tre righe) | Serratura riusabile; il giocatore implementa `ILockpicker` |
| 6 | `PrologueLevel.cs`, `thepalestitch_prologue.tscn`, `dev/scenes/KitSmoke.tscn`, Guida §23, §26.10, Architettura §6.6, §7.3, §13.8 | Prologo cablato con il kit; scena di prova senza script di livello |
| 7 | `prologue_visual.tscn`, `SceneSeparationTests.cs`, Guida §23.5, §26.11, Architettura §7.3, ADR-021 | 28 nodi visivi spostati nella scena visiva; test della separazione |
| 8 | `LockInteraction.cs`, `AmbientNoiseSource.cs`, `PrologueLevel.cs`, scene, Guida §21.7, §23.3 | Serratura e campana nel passo fisico (FIX-007) |
| 9 | briefing | Verifica finale e misure del «dopo» |

## 6. Deviazioni dall'ordine

1. **Passo 1b in più** (Team Leader). Il progetto dei test non compilava `shared/level_kit/`: per non far toccare a quattro branch paralleli lo stesso `.csproj`, `qualita` ha aggiunto una sola riga prima dei passi 2–5. **Ratificato** dalla revisione 2; d'ora in poi un passo in più si propone prima.
2. **Test in file separati.** Invece di un solo `LevelKitTests.cs`, ogni passo ha scritto `LevelKit<X>Tests.cs` e le sue regole pure in `shared/level_kit/rules/<X>Rules.cs`: file disgiunti per la modalità parallela. I controlli che richiedono Godot sono passati allo scenario `prologue_is_wired_with_the_kit` del passo 6.
3. **`PointSetNode.cs`** (passo 2): base astratta comune a `PatrolRoute` e `SearchPointSet`, per non duplicare disegno e controllo.
4. **`noises_outside_physics_before` trasformato** in `noises_are_emitted_in_physics` (passo 8), come dichiarato nel briefing.
5. **`lock_time_is_fps_independent`** si lancia due volte (60 e 144 Hz) e si confronta la nota: uno scenario non può cambiare gli FPS dall'interno. Il `verify` lo esegue solo a 144 Hz; il controllo sugli avanzamenti dentro il passo scarta comunque il vecchio codice.
6. **Aree dei suggerimenti più ampie** del «da muro a parapetto»: arrivano a Z −11 (fondo del vicolo) per riprodurre la soglia sulla sola X anche nel vicolo e nel cortile. Cambia solo ciò che si vede.
7. **Ritocchi fuori dai paragrafi indicati:** `AmbientNoiseSource._ExitTree` azzera la maschera se la sorgente esce mentre suona (passo 6, serve senza script di livello); una frase corretta in Guida §18.4, §21.4, §26.7 che attribuivano ancora porta e campana a `PrologueLevel`.
8. **Cadenza delle verifiche.** Fino al 12 dicembre pomeriggio valevano le regole precedenti: i passi 6 e 7 hanno avuto ciascuno un `verify` completo (con D-37 per il 7 bastava il controllo rapido). Dopo S-6, il passo 8 non ha avuto un controllo rapido separato con banco a 30 semi: la sua verifica è confluita nella verifica finale (`qualita-9`, Opus), con `verify` completo e banco a 50 semi come chiede S-6. Il `verify` è su `bd24c50` e non sul task integrato, ma il codice è identico (§3, A1).
9. **Turni del PC.** L'8 dicembre si è usato `docs/tasks/PC.md` (committato su indicazione del committente, `dd4e466`, `93b6973`); dal 12 dicembre `docs/tasks/turni/m1.8.md` (revisione 2). L'8 dicembre il primo `verify` di misura si è sovrapposto a un `verify` di M1.6, avviato senza riga (i numeri non ne risentono: il gioco è deterministico).
10. **Correzione documentale dopo la verifica.** Il passo 8 aveva scritto che le partite andavano rigenerate (Guida §23.3 e Changelog del briefing); `qualita-9` ha mostrato che sono identiche: corretto in `7239639` prima del merge.

## 7. Domande e blocchi

Nessun blocco. Scelte lasciate aperte, per committente o PM:

1. **`KitSmoke` senza mesh di navigazione.** Senza script di livello nessuno cuoce la mesh: la guardia va dritta al punto (ripiego della locomozione). Opzioni: lasciarlo così (basta per la prova), oppure un componente del kit che cuoce la mesh da solo (p. es. `NavigationBaker`), utile per M2.
2. **Stato `Busy` alla serratura senza livello.** Oggi lo imposta la camera (prima persona), non la serratura: in `KitSmoke` il giocatore scassina senza `Busy`. Opzioni: lasciarlo al livello, oppure dare al kit un membro di `ILockpicker` per bloccare le gambe.
3. **Forma dell'area raggiungibile (A3).** Lo scenario controlla area e punti irraggiungibili, non la forma. Opzione: un controllo che confronti la mappa con una di riferimento.
4. **Portata di `SceneSeparationTests`.** Non vede mesh create a runtime, `GridMap`, `SoftBody3D`, né le scene di `dev/` (`KitSmoke` mescola mesh e collider). Da decidere con M3 (corsia Resa).
5. **Suggerimenti indipendenti.** Ogni `TutorialTrigger` scatta una volta per conto suo: se due scattano nello stesso passo, l'HUD mostra l'ultimo (prima ne usciva uno per frame). Con le aree di oggi non succede nel percorso normale.

## 8. Proposte per i documenti del Project Manager

- **Changelog:** righe nei briefing dei passi 6, 7, 8 e la riga consolidata di FIX-007 in `qualita-9.md` («Partite di riferimento e banco a 50 semi invariati»).
- **Backlog:** **FIX-007** *In verifica* (criteri A7, A8 verificati; chiusura dopo il playtest a 60/144 Hz); **CR-014 parte 1** *In verifica*. Voci nuove proposte: (a) *NavigationBaker nel kit* (CR, bassa, prima di M2); (b) *controllo della forma dell'area raggiungibile* (CR di qualità, bassa); (c) *portata di `SceneSeparationTests`* per M3 (CR, bassa).
- **Piano / STATO:** M1.8 *In verifica*; registro del banco di `STATO.md` §5 con le due misure del §10. `docs/tasks/PC.md` si può togliere alla chiusura (STATO §4).
- **Merge nella milestone:** nessun conflitto atteso; `PC.md` sul task contiene righe dell'8 dicembre (la milestone lo ha senza righe): tenere la versione del task o togliere il file, come previsto da STATO §4.
- **Ordine:** le revisioni di `REVISIONI.md` vanno riportate nella tabella «Revisioni» dell'ordine.

## 9. Checklist di playtest proposta

1. Partita completa a **60 Hz e a 144 Hz**, serratura cronometrata — stessa durata.
2. Campana — suona ogni 32 s, la prima a metà; durante il suono i passi si sentono meno.
3. Suggerimenti — compaiono nell'ordine di sempre, mai durante lo scasso; entrando nel vicolo o nel cortile compaiono quelli non ancora visti.
4. Annullare lo scasso con *indietro* — esce dalla prima persona; un tocco brevissimo (sotto 16 ms) non annulla più (limite dichiarato del passo fisico).
5. Il prologo **si vede come prima** (scena visiva istanziata come `Visual`): muri, casse, fiamme, riquadri delle superfici, ambiente.
6. `dev/scenes/KitSmoke.tscn` con F6 — la campana suona, la serratura si apre, la guardia gira.
7. Nell'editor: spostare una cassa (scena di gioco) e la sua mesh (scena visiva); con *Debug › Collisioni visibili* si vedono i collider della scena di gioco.

## 10. Tempi e costi

| Agente | Passi | Tipo | Modello | Durata | Token |
|---|---|---|---|---|---|
| Team Leader | — | — | Opus | — | dal comando `/cost` (lo legge il committente) |
| `kit-di-livello` | 2 | produzione | Sonnet | 1 min 33 s | 53k |
| `kit-di-livello` | 3 | produzione | Sonnet | 1 min 34 s | 49k |
| `kit-di-livello` | 4 | produzione | Sonnet | 1 min 49 s | 50k |
| `kit-di-livello` | 5 | produzione | Opus | 4 min 8 s | 95k |
| `kit-di-livello` | 6 | produzione | Opus | 17 min 51 s | 223k |
| `kit-di-livello` | 7 | produzione | Opus | 7 min 33 s | 138k |
| `kit-di-livello` | 8 (+ correzione) | produzione | Opus | 7 min 49 s + 2 min 38 s | 122k |
| `qualita` | 1 | qualità | Sonnet | 13 min 30 s | 94k |
| `qualita` | 1b | qualità | Sonnet | 53 s | 35k |
| `qualita` | 6v | qualità | Sonnet | 11 min 14 s | 59k |
| `qualita` | 7v | qualità | Sonnet | 10 min 29 s | 62k |
| `qualita` | 9 | qualità | Opus | 36 min 16 s | 108k |
| **Totale produzione** | | | | **44 min 55 s** | **729k** |
| **Totale qualità** | | | | **72 min 22 s** | **357k** |
| **Quota qualità** | | | | **62 % del tempo · 33 % dei token** | obiettivo < 35 % |

Le durate di `qualita` escludono il tempo dei push rimasti appesi sul Git Credential Manager (6v e 9).

**Perché la qualità supera il 35 % del tempo.** Quasi tutto il tempo di `qualita` è attesa di Godot, non lavoro del modello (i token sono al 33 %): cinque worktree nuovi, ciascuno con la reimportazione (2–3 minuti), e tre `verify` completi da 8 minuti nei passi 1, 6v, 7v, eseguiti con le regole precedenti a D-37. Con D-37 dall'inizio: controllo rapido per 6 e 7 (circa 3 minuti ciascuno) e un solo `verify` finale, quindi circa 50 minuti di qualità invece di 72 (quota vicina al 50 %); per scendere sotto il 35 % servirebbe anche riusare il worktree di `qualita` tra un passo e l'altro (niente reimportazione).

**Banchi completi eseguiti** (per il registro di `STATO.md` §5):

| Commit | Semi | Grado | Riferimento | Negligenti |
|---|---|---|---|---|
| `bfea953` (prima) | 50 | *normale*, prologo | 46/50 (92 %) | 0/50 · 0/50 · 0/50 |
| `bd24c50` (dopo FIX-007) | 50 | *normale*, prologo | 46/50 (92 %) | 0/50 · 0/50 · 0/50 |

**Note sul lavoro dei subagenti.**
- **Attese del PC:** il 12 dicembre il `verify` del passo 7 ha atteso il turno del Team Leader A dalle 13:14 alle 14:00 (46 minuti). Turni di M1.8: 12:45–12:54, 14:00–14:10, 14:20–14:51.
- **Cartella condivisa:** l'8 dicembre l'altra sessione ha spostato la cartella principale su `milestone/…`; da lì il Team Leader B ha lavorato in un proprio worktree (`.claude/worktrees/tl-b-m1.8`) e ogni subagente ha portato il proprio worktree sulla punta giusta con `git switch --detach` come primo comando. Conviene scriverlo nei modelli di brief e in `CLAUDE.md` §4.
- **Push bloccati** due volte sul Git Credential Manager (finestra di accesso in attesa): ripartiti dopo l'accesso a GitHub.
- **Parallelismo dei passi 2–5:** nessun conflitto, circa 4 minuti di orologio per quattro componenti. Il vincolo dell'ordine nel frame (campana prima della serratura) è emerso dai briefing paralleli ed è stato passato al passo 6 come requisito: utile chiedere sempre nei brief paralleli i vincoli di integrazione.
- **`.uid` scritti a mano** dai subagenti per non reimportare: accettati da Godot.
