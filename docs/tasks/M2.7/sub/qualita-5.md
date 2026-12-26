# Briefing M2.7 · passo 5 · qualita

| | |
|---|---|
| Branch | `sub/m2.7/qualita-5` · scenari in `bffa6d0`, test della mappa e Guida in `cff8ce3`, briefing nel commit successivo |
| Base | `origin/sub/m2.7/kit-di-livello-4` a `de4f7ff` (passi 1–4) |
| Passo dell'ordine | 5 · Scenari, test della mappa, verifica (§4.5, §6, §8), con la **revisione 2** (quattro mestieri, `roofs_trades`); revisione indipendente del passo 4 |
| Build e test | 0 avvisi · 727 test verdi (721 + 6 di `HarrowmereMapTests`) |
| Verifica di `qualita` | `tools\verify.ps1 -Quick -Scenarios roofs_,jump_,dormer,save_,checkpoint,house` → **QUICK: GREEN**, codice 0, 727 test, 388 controlli, partite di riferimento identiche seme per seme (10 semi per percorso), nessuna riga `ERROR`/`WARNING`, 3 min 14 s. Ogni scenario nuovo o riallineato con `--negative` fallisce come previsto. Il `verify` completo è del Team Leader |

## Che cosa ho fatto

Sette scenari dei tetti in `dev/RoofScenarios.cs` con un giocatore automatico che usa gli input veri; `dormer_ends_the_prologue` e `save_cleared_at_end` riallineati al nuovo finale (l'abbaino porta ai tetti, G5 cancella); `HarrowmereMapTests` confronta città, torce e luna delle due scene. Nessun file del gioco, nessuna scena, nessuna partita di riferimento toccati.

| File | Modifica |
|---|---|
| `dev/RoofScenarios.cs` (+ `.uid`, nuovo) | `RoofBot` (movimento, Shift, Spazio un passo fisico alla volta), `LoadRoofs` con il mestiere, `SettleRouter`; scenari `roofs_reference`, `roofs_careless`, `roofs_trades`, `roofs_no_shortcut`, `roofs_restart_time`, `roofs_resume`, `jump_is_off_in_the_street` |
| `dev/Scenarios.cs` | Blocco `// M2.7` con le sette righe |
| `dev/HouseScenarios.cs` | `dormer_ends_the_prologue`: dalla `trap` l'abbaino chiude il tentativo, nessun cartello, una cattura dopo non conta, si arriva ai **tetti** (sezione `roofs`, salto acceso), non al menu |
| `dev/SaveScenarios.cs` | `save_cleared_at_end`: G5 dei tetti cancella il loro salvataggio e non quello di un'altra scena, cartello finale, menu con «Riprendi» spento; `SaveDormerToMenu` (8,5 s) → `SaveEndToMenu` (9,5 s: 7 s di cartello, 1,2 s di dissolvenza, margine) |
| `tests/.../HarrowmereMapTests.cs` (nuovo) | Sei test (sotto) |
| `docs/tech/TECHNICAL_GUIDE.md` | §29.1 riga del test; §29.2 riga di `dormer_ends_the_prologue`, paragrafo e tabella degli scenari dei tetti; §29.7 `save_cleared_at_end` |

## Revisione indipendente del passo 4 (`de4f7ff`)

`git diff origin/task/m2.7-fuga-dai-tetti...HEAD`: 12 file, tutti nel perimetro del passo (`PrologueLevel.cs`, `RooftopsLevel.cs`, `LevelAttempt.cs`, `SectionRules.cs` nuovo, testi, `LevelAttemptContractTests`, Guida, Architettura, briefing). Nessun `_PhysicsProcess` nei componenti degli attori (quello di `RooftopsLevel` è del livello, acceso solo per il gatto e l'arrivo), nessuna casualità, nessuna allocazione per tick (il timer di `After` si crea una volta all'arrivo).

| Punto | Esito | Prova |
|---|---|---|
| `LeaveTo` dall'abbaino senza cancellare il salvataggio | **verificato** | `roofs_resume`: a ogni passo fisico del passaggio (84) lo slot c'è ed è leggibile, prima `thepalestitch_prologue.tscn·trap` poi `rooftops.tscn·roofs`, una scrittura sola |
| Revisione 1.2 (`RequestedScene`, `SectionRules.StartSection`) | **verificato** (codice e test) | La regola pura è corretta; il setter di `RequestedSection` azzera la scena, `LeaveTo` imposta prima la sezione e poi la scena; 5 test in `LevelAttemptContractTests` verdi; `house_section_starts_declared`, `checkpoint_*`, `save_resume_*` verdi |
| Salto acceso solo nei tetti | **verificato** | `jump_is_off_in_the_street` (A8) |
| G5 → `End()` + cartello + `GoHome` | **verificato** | `save_cleared_at_end`: `Reached`, tentativo chiuso, slot cancellato, nessun file temporaneo, cartello `PROLOGUE_ROOFS_END_TITLE`, gambe bloccate, menu dopo 9,5 s, «Riprendi» spento |
| Testi in inglese e italiano | **verificato** | Sei chiavi nel CSV con le due lingue; `LocalizationTests` verdi; `roofs_resume` legge «I tetti di Woolgate» / «The roofs of Woolgate» dalle traduzioni |
| G5 (`levels/` non vede `frontend/`) | **verificato** | `RooftopsLevel` usa `Core`, `LevelKit`, `Player`, `UI`; percorso della scena in `RooftopsLevel.ScenePath`; `ArchitectureTests` verdi |
| G4: `RoofsFade` 0,7, `HintSeconds` 8, `EndSeconds` 7, `EndFade` 1,2 come `[Export]` con difetto nel C# | **presentazione, non numeri di gioco** | Durate di dissolvenze, suggerimenti e cartello: non toccano salto, fiato, tegole, assi né la ripartenza. Seguono l'uso già esistente (`LevelAttempt.RestartSeconds`, `TutorialTrigger.Seconds`). Non sono nelle scene perché il passo non le tocca: se il committente le vuole nell'Inspector, si impostano nelle scene in un passo successivo |

Osservazione (non bloccante): in `RooftopsLevel.EndTheGraybox` il `return` su `_hud == null` sta **prima** di `After(EndSeconds, GoHome)`: una scena dei tetti senza HUD finirebbe su G5 senza tornare al menu. La scena ha l'HUD, quindi oggi non succede.

## L'`ObjectDisposedException` di `save_cleared_at_end`

**Causa precisa.** Traccia presa con una stampa temporanea in `ScenarioRunner` (non committata): `Godot.Node.GetNode` → `Scenarios.SaveClearedAtEnd`, `SaveScenarios.cs:437` della versione vecchia, cioè `level.GetNode<LevelExit>("House/Dormer")` sul **secondo** `PrologueLevel` dello scenario. La sequenza: il primo uso dell'abbaino chiama `LeaveTo` → `SceneRouter.GoTo(rooftops, 0,7)`, che inizia la dissolvenza; lo scenario ricarica subito il prologo con `ScenarioContext.Load`, che chiama `SceneRouter.ChangeScene` **direttamente**, fuori dalla coda del router (`_busy`); 0,7 s dopo il router finisce la dissolvenza e cambia scena verso i tetti, liberando il secondo prologo che lo scenario stava ancora usando (forzatura dell'imposta, 1–2 s). Non è un timer, né un evento statico non disiscritto, né una callback rimasta: è lo scenario che tiene un nodo liberato.

**Non raggiungibile giocando.** Fuori da `dev/` l'unico chiamante di `ChangeScene` è `SceneRouter.GoTo`, che serializza le richieste (una richiesta durante un passaggio va in coda, FIX-008). Esc → «Menu» durante la dissolvenza dell'abbaino: `GoHome` va in coda, i tetti si caricano, entrano nella loro sezione e scrivono lo slot, poi il menu, e «Riprendi» riporta ai tetti; la pausa non ferma il tween del router (`ProcessMode.Always`) e `ChangeScene` la toglie. Una cattura durante la dissolvenza non conta: `LeaveTo` imposta `Over`. `PrologueLevel` non si iscrive a eventi statici e i suoi timer sono suoi figli. **Artefatto dello scenario**: riallineato (lo scenario non usa più l'abbaino due volte; tutti gli scenari dei tetti aspettano il router con `SettleRouter` prima di caricare).

## Numeri misurati

| Misura | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|
| `roofs_reference`, 10 semi | **10/10** | **10/10** | **10/10** | **10/10** |
| Durata del percorso (simulata), salti | 22,0 s, 3 | 22,0 s, 3 | 22,0 s, 3 | 22,0 s, 3 |
| Fiato all'arrivo / massimo | 74 / 105 | 64 / 95 | 69 / 100 | 64 / 95 |
| Asse cedevole G4 → G5 di corsa: sull'asse / tenuta / **margine** | 1,350 / 1,50 / **0,150 s** | 1,350 / 1,80 / **0,450 s** | 1,350 / 1,50 / **0,150 s** | 1,350 / 1,50 / **0,150 s** |
| Tegole, fermo a 0,55 m dal bordo, reazione dopo 0,70 s | resta (centro +0,108 m oltre il bordo) | cade (+0,374) | cade (+0,374) | cade (+0,374) |
| Asse cedevole al passo | cede, cade a 3,12 s | cede (tenuta 1,8 s), cade a 3,42 s | cede, 3,12 s | cede, 3,12 s |
| Corsa continua fino al primo zero | 7,93 s, poi al passo | 7,22 s, poi al passo | 7,57 s, poi al passo | 7,22 s, **continua a correre** (secondo fiato a 40; 32,8 dopo 0,5 s) |

- Il percorso di riferimento non ha casualità (niente guardie): i 10 semi danno la stessa storia, il controllo lo dice.
- Il margine dell'asse è quello stimato dal passo 3 (1,36 s contro 1,5 s): **0,15 s** per chi ha tenuta × 1, con la rincorsa di 3,7 m che il bot prende da G4 (piena velocità prima dell'asse). Chi parte da fermo sull'asse o ci arriva non al massimo della corsa cade.
- **Finestra delle tegole** (nota dello scenario, `--scenario=roofs_trades`): con la stessa reazione di 0,70 s, fermi a 0,35 m dal bordo cadono tutti e due; a 0,45, 0,55, 0,65 e 0,75 m il Topo resta e lo Strangolatore cade. La distinzione vale quindi in una fascia di circa 0,4 m su 0,8 della striscia di tegole: lo scenario usa il centro, 0,55 m.
- **Ripartenza** (`roofs_restart_time`, tempo simulato): da G0 bordo → zona di caduta 0,200 s, zona → tetti nuovi pronti 0,750 s (0,5 s di ritardo + 0,25 s di dissolvenza in uscita + due fotogrammi), comandi liberi subito, **totale 0,950 s**; da G2 0,633 + 0,750 = **1,383 s**. Schermo del tutto chiaro dopo altri 0,25 s (1,200 e 1,633 s). Il caricamento della scena headless non costa tempo simulato: a schermo, sulla macchina del committente, va aggiunto il tempo reale di caricamento dei tetti (scena piccola, senza cottura di navigazione).
- **Portate** (`roofs_no_shortcut`, stima larga, uguale per i quattro mestieri: corsa 5,6, spinta 4,2, tolleranza 0,12 s, capsula 0,35, gravità 9,8): 6,17 m in piano, 7,26 m un metro più in basso, 5,16 m 0,6 m più in alto; apice 0,90 m. Coppie: G0→G2 +1,6 m (troppo alto), G0→G3 22,02 m, G0→G4 26,00, G0→G5 38,00, G1→G3 15,00, G1→G4 19,42, G1→G5 31,26, G2→G4 8,06 m contro 7,26 (margine 0,80), G2→G5 19,42, G3→G5 8,06 contro 6,17 (margine 1,89), G1→G2 sopra il cornicione +1,6 m (troppo alto), G4→G5 senza asse 7,00 contro 6,17 (margine 0,83), tetto del mercante +1,0…+2,6 m da tutti (troppo alto). Tutte chiuse.

### Codici e durate

| Comando | Esito | Durata |
|---|---|---|
| `verify.ps1 -Quick -Scenarios roofs_,jump_,dormer,save_,checkpoint,house` | codice 0, QUICK GREEN, 727 test, 388 controlli | 3 min 14 s |
| `roofs_reference --negative` | codice 1, 4 controlli rossi (0/10 per mestiere: l'asse cedevole al passo) | 20 s |
| `roofs_careless --negative` | codice 1, 16 rossi (nessuno cade facendo la cosa giusta) | 2 s |
| `roofs_trades --negative` | codice 1, 6 rossi (Strangolatore, asse di corsa, Avvelenatore senza secondo fiato) | 2 s |
| `roofs_no_shortcut --negative` | codice 1, 12 rossi (portata doppia, asse solida, prova dello spigolo dall'asse solida) | 9 s |
| `roofs_restart_time --negative` | codice 1, 2 rossi (3,450 e 3,883 s) | < 1 s |
| `roofs_resume --negative` | codice 1, 6 rossi (nessun salvataggio, «Riprendi» spento) | 1 s |
| `jump_is_off_in_the_street --negative` | codice 1, 3 rossi (salto acceso: 2 salti, 0,8–0,9 m) | 1 s |
| `dormer_ends_the_prologue --negative` | codice 1, 5 rossi | 2 s |
| `save_cleared_at_end --negative` | codice 1, 2 rossi (il file resta) | < 1 s |
| `dotnet run --project tests/ThePaleStitch.Tests` | 727 verdi | compreso nel controllo rapido |

Le durate dei singoli scenari sono tempo reale del processo Godot (tempo simulato a `--fixed-fps 144`). Turno del PC: il controllo rapido è durato meno di 5 minuti.

## Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, nessuna riga `ERROR`/`WARNING` | **non verificato da me** | Il `verify` completo è del Team Leader sul task integrato. Controllo rapido verde e senza righe `ERROR`/`WARNING` |
| A2 | Strada, casa, trappola e cortile identici seme per seme | **verificato nel controllo rapido** (10 semi) | `playability_reference`, `playability_careless_*`, `group_playability_*`: «10 games identical»; casa e trappola: `house*`, `checkpoint*`, `save_*` verdi. Conferma completa nel `verify` |
| A3 | Percorso riuscito 10 su 10; ogni negligente cade | **verificato** | `roofs_reference` 10/10 per ognuno dei quattro mestieri; `roofs_careless` 16/16 cadute (4 casi × 4 mestieri) |
| A4 | Nessuna scorciatoia | **verificato** | `roofs_no_shortcut`: tutte le coppie chiuse per i quattro mestieri; 15 prove G1 → G2 fuori dalle assi per mestiere, mai su G2 (la capsula si ferma contro il muro a X 3,35 e cade); muretto del vicolo = caduta; varco dell'asse marcia crollata: 5 prove per mestiere, mai su G2 |
| A5 | Ripartenza sotto 2 s | **verificato** (tempo simulato) | `roofs_restart_time`: 0,950 s da G0, 1,383 s da G2. Il tempo reale di caricamento a schermo va guardato al playtest |
| A6 | «Riprendi» riparte dai tetti, mai senza salvataggio | **verificato** | `roofs_resume`: 0 passi su 84 senza slot; «Riprendi» acceso con «I tetti di Woolgate», tetti dalla sezione `roofs` sul marcatore, salto acceso, mestiere salvato, nessuna scrittura |
| A7 | Stesse case e torce nelle due scene | **verificato** | `HarrowmereMapTests` (6 test verdi), compresi i due che falliscono il confronto con una casa spostata, ridimensionata o mancante e una torcia spostata |
| A8 | Spazio inerte fuori dai tetti | **verificato** | `jump_is_off_in_the_street`: strada, casa e trappola nessun salto, piedi a terra; sui tetti lo stesso tasto salta 0,94 m |
| Rev. 2 | Il mestiere si sente: tegole, asse, fiato | **verificato** | `roofs_trades` (sopra) |
| §8 | Spigolo scavalcato | **nessun caso** | Né il cornicione di G2 né il varco di +1,0 m dell'asse marcia crollata si scavalcano |

**Non verificabile automaticamente** (checklist di playtest): se il salto è piacevole; leggibilità di tegole e assi a vista; filo del fiato; tempo reale della ripartenza a schermo; testi del cartello e dei suggerimenti.

## Test e scenari

- `roofs_reference` · `roofs_careless` · `roofs_trades` · `roofs_no_shortcut` · `roofs_restart_time` · `roofs_resume` · `jump_is_off_in_the_street`: tabella in Guida §29.2. Ognuno ha il suo `--negative` che lo fa fallire.
- `dormer_ends_the_prologue`, `save_cleared_at_end` riallineati (sopra). Gli altri scenari che il briefing del passo 4 indicava (`save_resume_trap`, `checkpoint*`, `house*`) erano già verdi e restano verdi; la costante `SaveDormerToMenu` era usata solo da `save_cleared_at_end`.
- `HarrowmereMapTests`: ogni `StaticBody3D` di `World/` del prologo (tranne `Door`, foglia della casa) ha il gemello nei tetti con la stessa riga `transform`, `Shape` con stessa `transform` e stessa `size` della scatola; torce (`transform`, colore, energia, portata, ombra, script, `Depth`, gruppo) e luna uguali; nelle scene visive, ogni mesh di `World/` (tranne la casa del mercante e la porta) e ogni fiamma di `Torches/` con la stessa trasformazione e misura; la casa del mercante dei tetti è uno `StaticBody3D` con la trasformazione del `Node3D` del prologo e l'ingombro 17…27 · 0…7 · −16…−8 (quello che `MerchantHouseGridTests` impone ai moduli). Due test modificano il testo in memoria (HouseMid spostata di 0,5 m; HouseEast più alta; il carro rinominato; TorchGate spostata) e controllano che il confronto lo dica.

## Righe proposte per il Changelog

### Aggiunto
- Scenari dei tetti (M2.7, CR-050, D-54): `roofs_reference` (G0–G5, 10 semi per ciascuno dei quattro mestieri, misura del margine dell'asse cedevole), `roofs_careless`, `roofs_trades` (revisione 2: tegole, asse cedevole e secondo fiato per mestiere), `roofs_no_shortcut` (portate per mestiere, G1 → G2 fuori dalle assi, muretto del vicolo, varco dell'asse marcia crollata), `roofs_restart_time`, `roofs_resume`, `jump_is_off_in_the_street`, ognuno con `--negative`; giocatore automatico dei tetti con gli input veri (`dev/RoofScenarios.cs`).
- `HarrowmereMapTests` (M2.7, A7): case, muri, arredi, torce e luna uguali nella strada e nei tetti, anche nelle scene visive; la casa del mercante dei tetti con l'ingombro dei moduli.

### Modificato
- `dormer_ends_the_prologue` e `save_cleared_at_end` al nuovo finale (M2.7): l'abbaino porta ai tetti senza cartello; il salvataggio lo cancella G5, con il cartello finale e il ritorno al menu.
- Guida §29.1, §29.2, §29.7 (M2.7).

### Corretto
- `save_cleared_at_end` non usa più un prologo che il router libera durante il passaggio ai tetti (`ObjectDisposedException` dello scenario, non del gioco) (M2.7).

## Dubbi, scelte lasciate aperte, rischi

1. **Margine dell'asse cedevole: 0,15 s** per tre mestieri su quattro, con la rincorsa piena. È stretto: un giocatore che arriva all'asse non alla massima velocità (o che corregge la direzione sull'asse) cade. Il numero non si cambia (ordine §8); è una domanda di playtest («l'asse cedevole è leggibile e giusta?»). Il Tagliaborse ha 0,45 s.
2. **Le tegole distinguono i mestieri solo in una fascia** (circa 0,4–0,75 m dal bordo, con 0,70 s di reazione): più vicino al bordo cadono tutti, più lontano (oltre la fascia provata) resterebbero probabilmente tutti. La scelta di 0,55 m nello scenario è mia, al centro della fascia; la revisione 2 non diceva dove si sta.
3. **Il percorso di riferimento riposa** fino al fiato pieno prima delle due rincorse lunghe (G3 → G4, G4 → G5), come farebbe un giocatore prudente (all'arrivo restano 64–74 di fiato). Un percorso senza riposo non l'ho misurato: se il committente lo vuole come riferimento, è un secondo percorso del banco.
4. **Tempo di ripartenza in tempo simulato**: headless il caricamento non costa tempo simulato. Sul PC il caricamento reale dei tetti si aggiunge: da guardare al playtest (margine 0,6 s sul caso peggiore, G2).
5. `RooftopsLevel.EndTheGraybox`: senza HUD non torna al menu (osservazione della revisione, sopra). Non succede con la scena attuale.
6. Gli scenari dei tetti caricano le scene fuori dalla coda del router, come tutti gli scenari; per questo aspettano il router (`SettleRouter`) prima di ogni caricamento. Chi scrive uno scenario nuovo che attraversa un `LeaveTo` deve fare lo stesso (scritto in Guida §29.2).
