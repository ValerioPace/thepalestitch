# Ordine di lavoro M2.10 · Suono minimo

| | |
|---|---|
| Stato | **Approvato il 13 dicembre 2026** dal committente, con le scelte S1–S4 del §10 come proposte dal PM |
| Milestone | M2 · Il prologo completo — [piano dei task](../M2/PIANO.md) §1, riga M2.10 |
| Voci del backlog | CR-007 prima parte (bus audio, passi per superficie, campana; voce narrante e musica restano fuori); rilievo **P-2** e modifica **M-05** della [verifica del 12 dicembre](../../VERIFICA-2026-12-12.md); CR-002 **resta a M4** — [Backlog](../../BACKLOG.md) |
| Decisioni applicate | **D-40** (S-B), D-21, D-29, D-30, D-36 (il posto per la voce del cartello non è di questo task), D-37; **G11** (nessuno strumento, servizio o download), G4, G5, G8; ADR-021, ADR-022 |
| Branch del task | `task/m2.10-suono-minimo`, creato dal PM da `milestone/m2-prologo-completo` quando l'ordine è approvato e **M2.4 è unito**; il PM scrive l'ordine, il Team Leader ci unisce i passi (D-29) |
| Corsia | **Livelli e contenuti** · Team Leader B, dopo M2.4 e prima di M2.7; in parallelo con M2.5 (Gameplay, A) e M2.1 (Resa, C) |
| Branch dei passi | `sub/m2.10/<agente>-<passo>`, più `sub/m2.10/team-leader` per il rapporto |
| Tipo | **Partite identiche** (il suono è solo presentazione: non entra nella simulazione) |
| Modalità | **Sequenziale** |
| Stima | **2 giornate** |

## 1. Obiettivo

Il prologo è muto. Si sentono i passi del personaggio, diversi per superficie e forti quanto il rumore di gioco; la campana che cresce e si spegne con la sua copertura; il raschio e lo scatto della serratura; la porta che cede; le grida delle guardie; un accordo all'allarme. Tutto **generato da codice** e agganciato a eventi che esistono già: il gioco non sa che il suono c'è. Adesso perché la casa (M2.4) dà le superfici dei gradini e la trappola (M2.5) si gioca a orecchio.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Passi su ciottoli, legno, paglia, fango, ghiaia e sui due tipi di assi della scala (M2.4 S4), più forti di corsa e più deboli furtivi; sotto la campana si attenuano come gli anelli | Playtest con gli anelli del rumore |
| La campana dell'abbazia sale e si spegne con l'icona dell'HUD; in F suona a martello senza pause (M2.5, se unito) | Playtest |
| Raschio a ogni rumore della serratura, scatto all'apertura; la porta del mercante e quella dello studio cigolano all'apertura | Playtest |
| Grida delle guardie posizionate da dove vengono; un accordo cupo all'allarme | Playtest nel prologo e nel cortile |
| Volumi per bus (Master, Effetti, Ambiente, Voce, Musica) nel pannello Audio dell'editor | Editor, `default_bus_layout.tres` |

**Non cambia:** nulla del gioco. Guardie, rumore di gioco (`NoiseBus`), partite di prologo, cortile e interno, banco. Nessuna opzione di volume nel menu (M6).

## 3. Prima di cominciare

Nessuna misura del banco: il «prima» è il registro di `STATO.md` §5 e le partite identiche sono la prova (D-21). Il passo 1 annota il tempo di caricamento del prologo (dal `ChangeScene` al primo passo fisico) sulla punta del task: diventa il «prima» del costo della sintesi. Ogni passo con il controllo rapido (`verify -Quick`) più gli scenari indicati; `verify` completo sul task integrato, nel turno del PC (`docs/tasks/turni/m2.10.md`).

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Sintesi, banca dei suoni, bus | `kit-di-livello` | — | task | `sub/m2.10/kit-di-livello-1` | `shared/audio/synth/SoundSynth.cs` (nuovo, senza Godot), `shared/audio/SoundBank.cs`, `shared/audio/sound_bank.tres`, `default_bus_layout.tres` (nuovi, nella radice del progetto), `tests/…/ThePaleStitch.Tests.csproj` (una riga), `tests/…/Tests/SoundSynthTests.cs` (nuovo) |
| 2 | `SoundBoard` e aggancio al prologo e al cortile | `kit-di-livello` | — | `…-1` | `sub/m2.10/kit-di-livello-2` | `shared/audio/SoundBoard.cs` (nuovo), `levels/prologue/thepalestitch_prologue.tscn` (un nodo `Audio`), `dev/scenes/GroupYard.tscn` (un nodo `Audio`) |
| 3 | Scenari e regole d'architettura del suono | `qualita` | — | `…-2` | `sub/m2.10/qualita-3` | `dev/SoundScenarios.cs` (nuovo), `dev/scenes/SoundSmoke.tscn` (nuova), blocco `// M2.10` di `dev/Scenarios.cs`, `tests/…/Tests/ArchitectureTests.cs` (cartella `shared/audio` e due regole) |

**Eccezioni assegnate dal PM.** A `kit-di-livello`: la cartella nuova `shared/audio/` (corsia Livelli per D-40), `default_bus_layout.tres` e la riga di collegamento nel `.csproj` dei test (come `PhysicsLayers.cs` in M2.6); il nodo `Audio` in `dev/scenes/GroupYard.tscn`. A `qualita`: `dev/scenes/SoundSmoke.tscn`. **Nessuna riga** in `PrologueLevel.cs`, nella scena visiva, in `shared/level_kit/*.cs`, in `shared/player/`, `shared/actors/`, `shared/senses/`.

### 4.1 Passo 1 · Sintesi, banca, bus (¾ g)

- **`SoundSynth`** (namespace `ThePaleStitch.Audio`, C# puro, compilato nei test): funzioni che restituiscono campioni PCM a 16 bit mono a 22 050 Hz, ciascuna con i suoi parametri: *passo* (rumore filtrato a impulso, colore e durata per superficie, 4 varianti), *assi che scricchiolano* (passo più un cigolio a frequenza che scivola), *campana* (parziali non armoniche con decadimento lungo, in anello), *raschio* (rumore in banda stretta con tremolio), *scatto* (transiente breve), *cigolio della porta*, *grido* (dente di sega con formanti e glissando, non verbale: nessuna lingua), *accordo d'allarme* (bordone grave). Il rumore viene da un `System.Random` **con seme costante** dentro il sintetizzatore: i suoni sono gli stessi a ogni avvio, nessun numero casuale a partita (G8). Nessun file audio, nessun programma esterno (G11).
- **`SoundBank`** (`Resource`, `[GlobalClass]`) e `shared/audio/sound_bank.tres`: per chiave (S3) il generatore, i parametri, il bus, il volume in dB e, per i suoni posizionati, `UnitSize` e `MaxDistance`; `ReferenceRadius` dei passi (**9 m**, la corsa sui ciottoli = 0 dB). Numeri solo nel `.tres` (G4), con `Check` come gli archetipi; residente (`ResidentResources.Keep`, ADR-022).
- **`default_bus_layout.tres`** nella radice del progetto (Godot lo carica senza toccare `project.godot`): `Master`, `Effects`, `Ambience`, `Voice`, `Music`, tutti verso `Master`. Volumi in S2.
- Test: stessi byte a due chiamate; picco ≤ −1 dBFS; durata dichiarata; ogni chiave della banca ha un bus esistente nel layout e un volume ≤ 0 dB.

### 4.2 Passo 2 · `SoundBoard` (¾ g)

`SoundBoard` (`Node`, `[GlobalClass]`, `[Export] SoundBank Bank`, `[Export] NodePath BellPath`, `LockPath`, `Godot.Collections.Array<NodePath> DoorPaths`): al `_Ready` genera i flussi (`AudioStreamWAV`, posseduti dal nodo, **nessuna cache statica**: regola 3 di §13.11) e crea **una volta** un numero fisso di player (quattro per i passi a rotazione, uno per suono posizionato, uno per la campana): nessun nodo creato per suono, nessun pool (§13.11, regola 6). Ascolta soltanto:

| Evento (esistente) | Suono |
|---|---|
| `GameEvents.PlayerChanged` → `SurfaceKey` | ricorda la superficie corrente (nessun suono) |
| `NoiseBus.Emitted`, `Kind == Footstep` | passo della superficie ricordata, volume `20·log10(raggio / ReferenceRadius)`: il raggio è già mascherato dalla campana, quindi un passo più forte si sente più forte (CR-007) |
| `NoiseBus.Emitted`, `Kind == Tool` | raschio, posizionato all'origine |
| `NoiseBus.Emitted`, `Kind == Voice` | grido, posizionato all'origine |
| `AmbientNoiseSource.RingingChanged` e `NoiseBus.AmbientMask` (letta in `_Process`) | campana in anello, volume dalla maschera: si sente quanto copre (periodica e a martello) |
| `LockInteraction.Opened` | scatto |
| `DoorLeaf.Opened` (M2.4) | cigolio della porta |
| `GameEvents.AlarmRaised` | accordo d'allarme, una volta per tentativo |

- Iscrizione in `_EnterTree`, disiscrizione in `_ExitTree`; **solo `_Process`**, nessun `_PhysicsProcess`, nessun corpo fisico, nessun gruppo; non emette rumori né eventi. Ascoltatore: la camera attiva (nessun `AudioListener3D` nuovo); suoni posizionati con `AudioStreamPlayer3D`, gli altri con `AudioStreamPlayer`.
- Per gli scenari: `Played` (contatore per chiave, sola lettura) e `LastVolumeDb`.
- **Aggancio:** nodo `Audio` (`SoundBoard`) **in fondo** alla scena di gioco del prologo, dopo `Visual`, con i percorsi della campana, della serratura e delle due porte di M2.4; nodo `Audio` in fondo a `GroupYard.tscn` (grida e passi nel cortile). Nessun nodo esistente si sposta.
- Il tempo di sintesi al caricamento si misura nel briefing (budget **≤ 50 ms** sul PC, S2).

### 4.3 Passo 3 · Scenari e regole (½ g)

- `dev/scenes/SoundSmoke.tscn`: `SoundBoard`, una `AmbientNoiseSource`, superfici, una `LockInteraction` e una `DoorLeaf`.
- Scenari in `SoundScenarios.cs`: `sound_steps_follow_surface` (un passo per superficie, chiave giusta; volume crescente da furtivo a corsa; più basso sotto la campana); `sound_bell_follows_mask` (volume che segue `AmbientMask` in salita, tenuta e discesa); `sound_lock_and_door` (raschio per ogni rumore `Tool`, scatto all'apertura, cigolio della porta); `sound_shout_and_alarm` (un grido per ogni rumore `Voice`, un accordo per allarme); `sound_survives_scene_reload` (menu → prologo → cattura → menu due volte: nessun «leaked at exit»). Con `--negative` `SoundSmoke` è senza `SoundBoard`: i controlli devono fallire.
- `ArchitectureTests`: cartella `shared/audio` ↔ `ThePaleStitch.Audio`; **nessun file fuori da `shared/audio/`, `levels/` e `dev/` usa `ThePaleStitch.Audio`** (il gioco non dipende dal suono); `shared/audio/` non usa `Actors`, `Player`, `UI`, `levels/`, `frontend/`, non chiama `NoiseBus.Emit` né i metodi che alzano gli eventi di `GameEvents`, non ha `_PhysicsProcess`.
- Partite di riferimento di prologo, cortile e `interior_reference` identiche con il suono attivo; poi `verify` completo.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| I file della tabella del §4, nelle parti indicate; test nuovi; briefing in `docs/tasks/M2.10/sub/`; registro `docs/tasks/turni/m2.10.md`; Guida §21 (nuova §21.8 «Il suono che si sente»), §26 (ricetta «agganciare un suono a un evento»), §29.2; Architettura §4, §6, §9, §13.9 | `PrologueLevel.cs`, `prologue_visual.tscn` (della Resa), `shared/level_kit/*.cs` (compresi `AmbientNoiseSource`, `LockInteraction`, `DoorLeaf`: si ascoltano), `shared/senses/`, `shared/core/`, `shared/actors/`, `shared/player/`, `shared/ui/`, `shared/render/`, `frontend/`, `project.godot`, il `.csproj` del gioco, `tools/`, `dev/golden/`, `localization/strings.csv` |

**Proprietà.** La corsia Livelli possiede `shared/audio/`, la banca, il layout dei bus. Usa senza modificarli: `NoiseBus.Emitted` e `AmbientMask`, `GameEvents.PlayerChanged` e `AlarmRaised`, gli eventi di `AmbientNoiseSource`, `LockInteraction`, `DoorLeaf`. **Il rumore di gioco resta il `NoiseBus`**: nessun suono decide nulla. **Convivenza con M2.5** (A, in parallelo): M2.5 cambia `AmbientNoiseSource` (modo a martello, stesso evento `RingingChanged`) e aggiunge il nodo `Trap` in fondo alla scena di gioco; M2.10 non tocca quel file e aggiunge `Audio` in fondo: righe adiacenti in conflitto si tengono entrambe (il PM). **Con M2.6:** `GroupYard.tscn` riceve solo il nodo `Audio`, sotto la radice e non sotto `Sections`.

**Dividendo.** `SoundBoard` e la banca per ogni livello (capitolo 1); i bus per le opzioni di M6 e per la voce del cartello (D-36, M2.2); il posto per sostituire un generatore con un file (S1) senza toccare il gioco; per CR-002 (M4) il suono reale è già separato dal modello di propagazione.

**Partite di riferimento.** Identiche seme per seme dopo ogni passo, su prologo, cortile e interno D–E (e trappola, se M2.5 è già nella milestone).

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` (avviso Jolt come da eccezione) | `verify` sul task integrato |
| A2 | Partite identiche seme per seme dopo ogni passo | controllo rapido, `verify` |
| A3 | Il gioco non dipende dal suono; il suono non emette rumori né eventi e non avanza nel passo fisico | `ArchitectureTests` |
| A4 | Passi per superficie (sette superfici), con volume dal raggio mascherato | `sound_steps_follow_surface` |
| A5 | Campana che segue la maschera, periodica e a martello | `sound_bell_follows_mask` |
| A6 | Serratura, porte, grida, allarme agganciati agli eventi esistenti | `sound_lock_and_door`, `sound_shout_and_alarm` |
| A7 | Suoni generati da codice, deterministici; nessun file audio né strumento nuovo; numeri solo nella banca | `SoundSynthTests`, revisione del diff (G11) |
| A8 | Nessun «leaked at exit», nessuna cache statica; sintesi ≤ 50 ms al caricamento | `sound_survives_scene_reload`, briefing del passo 2 |
| A9 | Nessun file fuori dal §5; `PrologueLevel.cs` invariato | `git diff --stat` |

## 7. Documentazione

Passo 1: Guida §21.8 (sintesi, banca, bus, come si cambia un volume nell'Inspector), Architettura §4 (cartella `shared/audio/`) e §13.9. Passo 2: Guida §21.8 (tabella eventi → suoni), §26 (ricetta), Architettura §6 (componente `SoundBoard`) e §9 (ascoltatori degli eventi). Passo 3: Guida §29.2. Righe del Changelog nei briefing; nel rapporto: CR-007 divisa (prima parte chiusa; voce narrante, musica, opzioni a M6), proposta di ADR «suono di sola presentazione» (numero dal PM al merge), riga del Registro degli strumenti: Audacity non serve in M2.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- **una partita cambia**: il suono non deve toccare la simulazione; cause probabili un `_PhysicsProcess`, un nodo in un gruppo, un ascoltatore che lancia un'eccezione nel mezzo di `NoiseBus.Emitted`; nulla si rigenera;
- serve una riga in `PrologueLevel.cs`, in un componente del kit o in `shared/player/` (per esempio un evento del passo che manca): ci si ferma, arbitra il PM;
- `--headless` dà avvisi del server audio (driver fittizio): si riportano con il log; nessun `NoWarn` né filtro nuovo nel `verify`;
- un suono non si ottiene in modo accettabile dalla sintesi (tipicamente il grido): si consegna il generatore com'è e si propone S1 nel rapporto; **nessun file scaricato**;
- la sintesi supera i 50 ms: si riporta la misura; generazione pigra o in un altro momento si decide nel rapporto.

## 9. Consegna

Branch `sub/m2.10/kit-di-livello-1`, `kit-di-livello-2`, `qualita-3` pushati con i briefing in `docs/tasks/M2.10/sub/`; rapporto in `docs/tasks/M2.10/RAPPORTO.md` su `sub/m2.10/team-leader`, con il tempo di sintesi, i tempi divisi tra produzione e qualità e i turni del PC con A e C.

Checklist di playtest proposta, **in cuffia**: vicolo e strada a passo, furtivo e di corsa su ogni superficie; la campana che arriva e se ne va; serratura (raschio e scatto); porta del mercante; scala al centro e lungo il muro; porta dello studio; farsi prendere (accordo); nel cortile, un grido tra guardie; abbassare il bus `Effects` dal pannello Audio e risentire.

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Origine dei suoni | **Tutti generati da codice** in M2.10 (G11, nessun download). Se il committente fornisce file **CC0** (licenza verificata da lui), entrano in `shared/audio/cc0/` con una riga nel Registro degli strumenti, al posto del generatore della stessa chiave, senza altro codice | File CC0 subito per grido e campana: forniti dal committente prima dell'avvio |
| S2 | Volumi e costi | Bus: `Master` 0 dB, `Effects` −6, `Ambience` −8, `Voice` −4, `Music` −10; passi 0 dB a 9 m di raggio; sintesi ≤ 50 ms | Valori indicati dal committente al playtest (si cambiano nel `.tres` e nel layout, senza codice) |
| S3 | Chiavi della banca | `step_<superficie>` (sette, con i due valori di M2.4 S4), `bell_toll`, `lock_scrape`, `lock_open`, `door_open`, `guard_shout`, `alarm_sting` | Un nome per file, se arrivano i CC0 |
| S4 | Dove si aggancia | **Nodo `Audio` nella scena di gioco** del livello (ascolta, non decide) | In `prologue_visual.tscn`, ora della Resa: tocca un file di un'altra corsia |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | Prima stesura | — |
