# Ordine di lavoro M2.2 · Regia di base: transizioni, prima persona in tre tempi, sequenze, cartello dell'incarico

| | |
|---|---|
| Stato | **Approvato** il 13 dicembre 2026 con tutte le scelte del §10 e la revisione 1 (in fondo): **il PM riscrive i §4.3 e §4.5 secondo la revisione prima di creare il task**. Poi *Approvato, in attesa dell'apertura di M2* ([ciclo di vita](../../MILESTONES.md)) |
| Milestone | M2 · Prologo completo — [piano dei task](../M2/PIANO.md) |
| Voci del backlog | CR-046 prima parte (fetta P4 del [Design n. 4](../../design/04-prologo-interni.md), parte dei sistemi) |
| Decisioni applicate | D-27 (regia in C# nostro), D-11 (cartello con voce, scena vera più avanti), R7 del [Design n. 2](../../design/02-resa-grafica-animazione-regia.md); **D-35** e **D-36** (prese il 12 dicembre 2026) |
| Branch del task | `task/m2.2-regia-di-base`, creato dal PM da `milestone/m2-prologo-completo` dopo il merge di M2.1 (fase 2 del piano: casa e trappola sono già nella milestone) |
| Corsia | **Resa** · Team Leader C ([Roadmap §6.1](../../ROADMAP.md#61-corsie-e-team-leader-in-parallelo-d-30)) |
| Branch dei passi | `sub/m2.2/<agente>-<passo>`, più `sub/m2.2/team-leader` per il rapporto |
| Tipo | **Partite identiche**: la regia non muove il tempo di gioco (R7, D-35) |
| Modalità | Parallela nel gruppo A, poi sequenziale |
| Stima | 3 giornate |

## 1. Obiettivo

Dare al gioco una grammatica di regia propria, in C# nostro (D-27): una **libreria di transizioni** per i cambi di scena, il **passaggio alla prima persona in tre tempi** (solo visivo), le **sequenze come dati** con il componente **`ScriptedBeat`** che la corsia Livelli userà per i momenti scritti (testa del mercante, titolo del capitolo 1), e il **cartello dell'incarico** all'avvio del prologo. Adesso perché M2.4 e M2.7 montano i momenti scritti su questo sistema, e perché l'identità visiva (Design n. 3) si legge anche nei passaggi, non solo nei materiali.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| I cambi di scena (menu → creazione → prologo → fine) con la **cucitura**: lo schermo si chiude con punti pallidi color osso. L'**inchiostro** e il **sudario** disponibili per i momenti scritti | Partita dal menu |
| La serratura e il buco della serratura con **avvicinamento della camera e vignettatura**, poi la prima persona; all'uscita il contrario. La serratura comincia nello stesso istante di oggi | Playtest; scenario con i tempi |
| All'avvio del prologo il **cartello dell'incarico**: due righe sull'intendente, l'argento e il registro, in sottotitolo inglese o italiano, con la grana e la vignettatura del lookdev | Nuova partita |
| Una **sequenza dimostrativa** nella scena di lookdev: un trigger fa girare un blocco, abbassa una luce **decorativa**, mostra un sottotitolo | F6 su `dev/scenes/LookdevAlley.tscn`, oppure `dev/scenes/RegiaDemo.tscn` |
| Durate e costi di ogni transizione | Rapporto |

**Non cambia:** comandi, tempi di gioco, serratura (durata, rumori, visibilità neutra di D-03), guardia, partite di riferimento, banco.

## 3. Prima di cominciare

Passo 1, `qualita`, sulla punta del task: `verify` completo; tempi attuali misurati con uno scenario nuovo `firstperson_timing` (frame tra l'interazione e l'inizio dello scasso; frame tra la fine dello scasso e il ritorno al controllo isometrico), su 10 semi. Sono il «prima» di A3.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Misure del «prima»; subagente `regia` dalla bozza del §9 | `qualita`; Team Leader | — | task | `sub/m2.2/qualita-1`, `sub/m2.2/team-leader-1` | `dev/RegiaScenarios.cs`, blocco `// M2.2` di `dev/Scenarios.cs`; `.claude/agents/regia.md` |
| 2 | Libreria di transizioni e `SceneRouter.GoTo` con il tipo | `regia` | A | task (con 1) | `sub/m2.2/regia-2` | `shared/cinematics/transitions/**` (nuova), `shared/core/SceneRouter.cs` (solo l'overload, §4.2), `frontend/Routes.cs` (solo le chiamate) |
| 3 | Sequenze come dati e `ScriptedBeat` | `regia` | A | task (con 1) | `sub/m2.2/regia-3` | `shared/cinematics/sequences/**` (nuova), test delle regole pure |
| 4 | Prima persona in tre tempi, solo visiva | `regia` | B | `sub/m2.2/regia-2` | `sub/m2.2/regia-4` | `shared/cinematics/firstperson/**`, aggancio in `shared/player/CameraRig.cs` (§4.4) |
| 5 | Cartello dell'incarico e `IntroShot` come sequenza | `regia` | B | `sub/m2.2/regia-3` | `sub/m2.2/regia-5` | `shared/cinematics/**`, `frontend/intro/**`, righe nuove in coda a `localization/strings.csv` (§4.5), aggancio nella scena del prologo (§4.5) |
| 6 | Scene dimostrative, misure, verifica finale | `qualita` | — | task con 2–5 uniti | `sub/m2.2/qualita-6` | `dev/scenes/RegiaDemo.tscn`, `dev/RegiaScenarios.cs`, test nuovi |

I passi 2 e 3 toccano file disgiunti e partono insieme; 4 e 5 partono dai loro predecessori. Il Team Leader unisce nel task nell'ordine dei numeri (D-29).

### 4.1 Passo 1 · Misure e subagente

- `qualita`: `verify`, scenario `firstperson_timing` (§3), con il registro dei turni `docs/tasks/turni/m2.2.md`.
- Team Leader: `.claude/agents/regia.md` dalla bozza del §9, nel suo branch.

### 4.2 Passo 2 · Transizioni

- Modulo nuovo `shared/cinematics/`, namespace `ThePaleStitch.Cinematics`; regola d'architettura nuova in `ArchitectureTests`: `Cinematics` non è usato da `Actors`, `Senses`, `Rules`; `Cinematics` può usare `Core` e `Render`.
- Tre shader `canvas_item` con un parametro di avanzamento 0→1: **cucitura** (punti color osso `#d9d2c0` che chiudono lo schermo lungo una linea a zig-zag, motivo della cucitura del titolo), **inchiostro** (macchia `#0d0f12` che si allarga da un punto dato), **sudario** (telo chiaro che scende). Palette della bibbia v0 (Design n. 3 §2).
- `SceneRouter.GoTo(string scenePath, TransitionKind kind = TransitionKind.Fade, float seconds = 0.7f)`: il nero di oggi resta il predefinito; l'accodamento di FIX-008 resta com'è. Nessun'altra modifica a `shared/core/`.
- `frontend/Routes.cs`: cucitura tra menu, creazione del personaggio, prologo e schermata di fine. Durate: 0,7 s (uguali a oggi).
- Le transizioni usano solo il tempo reale dell'interfaccia (`Tween` di `CanvasLayer`), mai il passo fisico: non toccano la simulazione.

### 4.3 Passo 3 · Sequenze e `ScriptedBeat`

- Una **sequenza** è una risorsa (`SequenceResource`) che punta a un `AnimationPlayer` con tracce di: marcatori di inquadratura, rotazioni e posizioni di nodi **visivi**, luci **decorative** (fuori dal gruppo `stealth_light`), sottotitoli (chiave di localizzazione e durata), transizioni, eventi con nome.
- **`ScriptedBeat`** (`Node3D`): riferimento a un `Area3D` di innesco, avvio da codice con `Play()` o al `_Ready` con `AutoplayOnReady`; proprietà nell'Inspector: sequenza, una volta sola, **`FreezesGameTime`** (per il momento E: il tempo delle guardie non scorre, R7 e Design n. 4 §3 E); eventi C# `Started`, `Event(string name)`, `Finished`. Il componente sta in `shared/cinematics/`, non nel kit: la corsia Livelli lo **istanzia** nei livelli senza modificarlo.
- **Tempo di gioco fermo** (`FreezesGameTime = true`): si sospende l'albero di gioco con `SceneTree.Paused` e la sequenza gira in `ProcessMode.Always`; nessun nodo di gioco avanza, quindi nessun passo fisico consumato. Nel prologo attuale nessuna sequenza lo usa: le partite non cambiano.
- **R5:** la sequenza può muovere solo nodi visivi e la camera di regia; un'animazione che punti a un nodo con collider o a un nodo di gioco fa fallire il test `Sequences_touch_only_visual_nodes` (scansione delle tracce delle sequenze in `shared/` e `dev/`).
- Regole pure (ordine degli eventi a parità di tempo, durata totale, fusione dei sottotitoli) in `shared/cinematics/sequences/SequenceRules.cs` senza Godot, con test.

### 4.4 Passo 4 · Prima persona in tre tempi (D-35)

- La logica resta **istantanea come oggi**: `CameraRig.EnterFirstPerson` / `ExitFirstPerson` cambiano stato, input e visibilità neutra nello stesso frame di oggi.
- Ciò che cambia è solo ciò che si vede, sopra il segnale `ViewChanged` già esistente: (1) la camera ortografica stringe l'inquadratura sul punto d'interesse in 0,15 s, (2) una vignettatura con grana si chiude in 0,10 s, (3) la camera in prima persona appare dentro la vignettatura che si riapre in 0,10 s. Uscita simmetrica. Durata totale dichiarata **0,35 s**, nel `.tres` di regia (`shared/cinematics/firstperson/default_firstperson.tres`), non nel codice.
- **Aggancio in `CameraRig.cs`**: al più un campo esportato `FirstPersonTransition` (riferimento al nodo di regia) e la chiamata al suo `Play(entering)` dove oggi si chiama `MakeCurrent()`. Il PM arbitra: nessun altro task tocca `CameraRig.cs` mentre M2.2 è aperto. Se servisse cambiare il momento in cui la logica passa alla prima persona, ci si ferma (è il cambio di gameplay dell'alternativa a S1).
- Le partite di riferimento lo dimostrano: il giocatore automatico vede lo stesso stato negli stessi frame.

### 4.5 Passo 5 · Cartello dell'incarico (D-36)

- All'avvio del prologo, prima del controllo del giocatore, una sequenza mostra su fondo notte due righe di testo (chiavi `CARD_COMMISSION_1`, `CARD_COMMISSION_2` aggiunte **in coda** a `localization/strings.csv`, inglese e italiano: un CSV nuovo richiederebbe di registrarlo in `project.godot`, che questo task non tocca; testi in §8 da confermare dal committente), con grana e vignettatura; il giocatore la salta con *interagisci*.
- **Posto per la voce:** traccia audio vuota nella sequenza (`AudioStreamPlayer` senza stream), pronta per la registrazione futura (D-36).
- **Tempo di gioco fermo durante il cartello** (`FreezesGameTime`), quindi la partita comincia, per la simulazione, nello stesso stato di oggi. Negli scenari senza finestra il cartello è saltato dal giocatore automatico al primo frame, come un giocatore che preme *interagisci*, e la differenza deve essere nulla: lo prova A2.
- Aggancio nel prologo: un'istanza di `ScriptedBeat` nella scena visiva del prologo (`prologue_visual.tscn`, della corsia Resa da questo task in poi per le sole istanze di regia) con la proprietà `AutoplayOnReady` del `ScriptedBeat` (il prologo non ha oggi un segnale di avvio, e non se ne aggiunge uno); **nessuna modifica a `PrologueLevel.cs`** né alla scena di gioco. Se non si riesce senza toccarle, ci si ferma.
- `IntroShot` in `frontend/intro/` diventa una sequenza con gli stessi quattro marcatori e lo stesso andamento (SmoothStep): il video iniziale non cambia per chi lo guarda.

### 4.6 Passo 6 · Dimostrazione e verifica

- `dev/scenes/RegiaDemo.tscn`: un cortile minimo con un `ScriptedBeat` dimostrativo (blocco che gira, luce decorativa che si abbassa, sottotitolo, transizione inchiostro).
- Scenari: `transitions_complete` (ogni transizione arriva a 1 e torna a 0 entro la durata, nessun nodo di gioco toccato); `scripted_beat_freezes_time` (con `FreezesGameTime` il tempo di gioco, la posizione della guardia e il numero di passi fisici del livello non avanzano durante la sequenza); `firstperson_timing` dopo (A3); `prologue_commission_card` (il cartello compare, si salta, la partita comincia identica).
- Costi: millisecondi GPU di ogni transizione e della vignettatura sul PC del committente (R8), riportati nel rapporto.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `shared/cinematics/**` (nuovo), `frontend/intro/**`, `frontend/Routes.cs` (solo le chiamate a `GoTo`), `shared/core/SceneRouter.cs` (solo l'overload), `shared/player/CameraRig.cs` (solo l'aggancio del §4.4), `levels/prologue/prologue_visual.tscn` (solo l'istanza del cartello), `localization/strings.csv` (solo righe nuove in coda, chiavi `CARD_*` e `SUB_*`), `dev/RegiaScenarios.cs`, `dev/scenes/RegiaDemo.tscn`, blocco `// M2.2` di `dev/Scenarios.cs`, test nuovi, `ArchitectureTests` (solo la regola di `Cinematics`), `.claude/agents/regia.md`, Guida (nuova sezione «Regia»), Architettura (modulo `Cinematics`, ADR) | `shared/actors/`, `shared/rules/`, `shared/senses/`, `shared/level_kit/`, `shared/render/` (si usa), `shared/ui/`, `levels/prologue/PrologueLevel.cs` e la scena di gioco del prologo, `project.godot`, `dev/golden/`, `dev/PlayabilityBench.cs`, le righe esistenti di `localization/strings.csv` |

**Proprietà.** La corsia Resa possiede `shared/cinematics/`. Usa senza modificarli: `Core` (`SceneRouter` salvo l'overload), `Render` di M2.1 (grana, vignettatura), il segnale `ViewChanged` di `CameraRig`.

**Dividendo.** `ScriptedBeat` e le sequenze per la corsia Livelli (momento E in M2.4, titolo del capitolo 1 in M2.7); `TransitionKind` per ogni cambio di scena futuro; il tempo di gioco fermo come meccanismo dichiarato per i momenti scritti (R7); `regia` come subagente pronto per i filmati tra i capitoli (M3–M5).

**Partite di riferimento.** Identiche seme per seme su tutti i livelli.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` | `tools\verify.ps1` |
| A2 | Partite di riferimento identiche seme per seme, con il cartello e la prima persona in tre tempi attivi | `verify` |
| A3 | Prima persona: la logica cambia stato negli stessi frame di prima su 10 semi; la parte visiva dura 0,35 s ± 1 frame | `firstperson_timing` prima e dopo |
| A4 | Con `FreezesGameTime` nessun nodo di gioco avanza durante la sequenza | `scripted_beat_freezes_time` |
| A5 | Le sequenze muovono solo nodi visivi; `Cinematics` non è usato da `Actors`, `Senses`, `Rules` | `Sequences_touch_only_visual_nodes`, `ArchitectureTests` |
| A6 | Testi solo in `localization/strings.csv`, inglese e italiano, nessuna riga esistente cambiata | `LocalizationTests` |
| A7 | Costo di ogni transizione misurato sul PC del committente (obiettivo ≤ 0,5 ms GPU) | rapporto |
| A8 | Nessun programma, componente aggiuntivo o asset esterno (G11, D-27) | revisione del diff |

## 7. Documentazione

Guida: nuova sezione «Regia» (transizioni, sequenze, `ScriptedBeat`, tempo di gioco fermo, ricetta «aggiungere un momento scritto a un livello») nei passi 3 e 5; §23 (cartello del prologo) nel passo 5. Architettura: modulo `Cinematics` e sue dipendenze, ADR nuovo «Regia come dati, tempo di gioco fermo dichiarato» nel passo 3. Righe del Changelog nei briefing; proposte per il Backlog (CR-046 prima parte) nel rapporto.

## 8. Testi proposti per il cartello (da confermare)

| Chiave | English | Italiano |
|---|---|---|
| `CARD_COMMISSION_1` | The steward pays in silver for a ledger, kept in the wool merchant's study. | L'intendente paga in argento un registro, custodito nello studio del mercante di lana. |
| `CARD_COMMISSION_2` | And for the merchant's silence. However you buy it. | E il silenzio del mercante. Comunque tu lo compri. |

## 9. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- una partita cambia: la regia sta toccando la simulazione; si cerca la causa, nulla si rigenera;
- il cartello o la prima persona richiedono di toccare `PrologueLevel.cs`, la scena di gioco del prologo o lo stato logico di `CameraRig`: ci si ferma e lo si scrive nel rapporto (arbitra il PM);
- `SceneTree.Paused` ferma anche nodi che non devono fermarsi (HUD, menu di pausa) o li fa ripartire in uno stato diverso: ci si ferma;
- uno shader di transizione costa più di 1 ms GPU sul PC del committente: si consegna con la misura, nessuna semplificazione arbitraria.

### Bozza del subagente `regia`

Perimetro: `shared/cinematics/`, `frontend/intro/`, le istanze di regia nelle scene `*_visual.tscn`, `dev/scenes/RegiaDemo*`. Regole: R5 e R7 del Design n. 2; la regia muove solo nodi visivi e camere di regia; il tempo di gioco si ferma solo con `FreezesGameTime` dichiarato; testi solo in `localization/strings.csv`; nessun componente aggiuntivo (D-27). Stesse regole di worktree, briefing e push degli altri subagenti (`CLAUDE.md` §4).

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | **D-35** · Prima persona in tre tempi | Solo visiva, 0,35 s; partite identiche | **Approvata** il 12 dicembre 2026 |
| S2 | **D-36** · Voce del cartello | Sottotitoli in M2 con il posto per l'audio | **Approvata** il 12 dicembre 2026 |
| S3 | `ScriptedBeat` in `shared/cinematics/` e non nel kit | **Sì**: lo possiede Resa, Livelli lo istanzia | Nel kit di livello (toccherebbe la corsia Livelli) |
| S4 | Testi del cartello | Quelli del §8 | Testi del committente |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | **Revisione 1** (verifica del 12 dicembre, P-3): il cartello dell'incarico diventa un **intermezzo del cambio di scena** tra la creazione del personaggio e il prologo (una volta per partita, nessun contatto con la simulazione), non più un `ScriptedBeat` con `AutoplayOnReady` nella scena del livello, che tornerebbe a ogni ripartenza dopo una cattura; contratto piccolo **`GamePause`** in `Core` (pausa per motivo) usato da `ScriptedBeat` e dal menu di pausa, al posto di `SceneTree.Paused` diretto. S3 e S4 approvate | 13 dicembre 2026 (committente, come raccomandato) |
