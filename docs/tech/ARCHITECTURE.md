# The Pale Stitch — Architettura del software

| | |
|---|---|
| Versione del documento | 1.3 |
| Versione del software descritta | 0.0.1 + M0 + M1 fino a M1.2 (branch `feature/iterazione-3`) |
| Data | 28 novembre 2026 |
| Documenti collegati | [Technical Guide](TECHNICAL_GUIDE.md) · [Backlog](../BACKLOG.md) · [Changelog](../../CHANGELOG.md) · [Design: prologo, video, schermate](../design/01-prologo-video-schermate.md) |

Questo documento descrive **com'è fatto** il software oggi: moduli, dipendenze, flussi a runtime, dati e decisioni. Il **perché funziona così**, cioè i concetti di Godot e gli algoritmi spiegati passo passo, è nella Technical Guide. Se non hai mai lavorato con un motore di gioco, leggi prima la Parte I della guida (capitoli 1–12): qui i termini *nodo*, *scena*, *segnale*, *autoload* e *layer di collisione* sono dati per noti.

---

## 1. Ambito e stato

The Pale Stitch è un gioco stealth in 3D con camera isometrica e passaggi in prima persona. La versione 0.0.1 è una **graybox**: geometria a blocchi, nessun audio, ritratti disegnati dal codice. Contiene però già tutte le schermate e i tre sistemi centrali del gameplay:

| Area | Stato |
|---|---|
| Flusso schermate (avvio, video, menu, creazione personaggio, livello, pausa) | Completo |
| Sistema luce/ombra (esposizione del personaggio) | Prima versione funzionante |
| Sistema suono (propagazione del rumore) | Prima versione funzionante, solo in linea retta |
| IA della guardia | Seconda versione: percezione per parti del corpo, periferia, presenza, sguardi con preavviso, perlustrazione dei nascondigli (CR-023, CR-024, CR-026 prima parte) |
| Prologo | Giocabile fino alla serratura del mercante |
| Salvataggio, audio, modelli definitivi, abilità Lama/Veleno/Nerbo | Assenti |

---

## 2. Stack tecnologico

| Elemento | Scelta | Note |
|---|---|---|
| Motore | Godot 4.7.2, edizione .NET | `X:/Installations/Godot_v4.7.2-stable_mono_win64` |
| Linguaggio | C# 14 | Nessuno script GDScript nel gioco; è il linguaggio predefinito di `net10.0`, nessun `LangVersion` esplicito |
| Piattaforme | **Target Windows desktop, `net10.0`; Linux solo per la verifica cloud; tolta la riga Android `net9.0`** | Decisione del committente del 13 dicembre 2026 (anche un secondo PC Windows con Godot 4.7.2 .NET e .NET 10). Linux serve solo alla verifica cloud del PM, non è un target |
| Framework .NET compilato | `net10.0` (gioco e test) | Da M2.6 (13 dicembre 2026): .NET 8 è fuori supporto dal 10 novembre 2026. Godot avvia il runtime .NET con la propria configurazione (`GodotPlugins.runtimeconfig.json`, `rollForward: LatestMajor`) e vi carica la DLL del gioco: serve il runtime .NET 10, che l'SDK 10 installa. Nessuna variante per Android |
| SDK necessario per compilare | .NET SDK 10 | Lo richiede l'editor di Godot 4.7.2 (vedi Technical Guide §9.6); `global.json` lo impone a tutta la soluzione |
| Test | Progetto `tests/ThePaleStitch.Tests` (unitari) + banco di scenari in Godot | Technical Guide §29 |
| Fisica | Jolt Physics | Impostazione `physics/3d/physics_engine` |
| Rendering | Forward+, Direct3D 12 su Windows | `rendering_device/driver.windows="d3d12"` |
| Risoluzione di riferimento | 1920×1080, finestra iniziale 1600×900 | Stretch `canvas_items`, aspect `expand` |
| Localizzazione | CSV → file `.translation` | Inglese e italiano |
| Font | IM Fell English (OFL) | 3 varianti in `shared/ui/fonts` |
| Versionamento | git, branch `main` e `develop` | Remote `github.com/ValerioPace/thepalestitch` |

---

## 3. Vista d'insieme

Dal 28 novembre 2026 (M1.2, CR-032) il codice è diviso in **quattro moduli**, cartelle alla radice del progetto Godot, e ogni cartella è un namespace. Le regole di dipendenza tra moduli sono verificate a ogni `verify` dal test d'architettura (CR-029, §13.10).

| Modulo | Cartella | Namespace | Che cosa contiene |
|---|---|---|---|
| **Condiviso** | `shared/` | `Core`, `Rules`, `Character`, `Senses`, `Player`, `Actors`, `LevelKit`, `UI` | Tutto ciò che serve a più scene. Non nomina alcuna schermata, livello o strumento di sviluppo |
| **Front end** | `frontend/` | `Frontend` | Le schermate del guscio: avvio, video iniziale, menu, creazione del personaggio; `Routes` con i percorsi di schermate e livelli |
| **Livelli** | `levels/<livello>/` | `Levels.<Livello>` | Una cartella per livello (oggi `levels/prologue`): scena e orchestrazione specifica |
| **Sviluppo** | `dev/` | `Dev` | Pannello F3, banco di scenari, partite di riferimento, mappa di raggiungibilità |

```mermaid
flowchart TB
    subgraph Frontend["frontend/"]
        FE["Frontend<br/>Boot, IntroCinematic, IntroShot, MainMenu,<br/>CharacterCreation, PortraitCard, Routes"]
    end
    subgraph Levels["levels/"]
        Prologue["Levels.Prologue<br/>PrologueLevel + scena del prologo"]
    end
    subgraph Shared["shared/"]
        UI["UI<br/>Hud, PauseMenu, LightGem, PipBar,<br/>StitchLine, tema, font, shader"]
        Actors["Actors<br/>Watchman"]
        LevelKit["LevelKit<br/>SurfaceZone, Interactable, TorchFlicker"]
        Player["Player<br/>PlayerController, CameraRig, Mannequin"]
        Senses["Senses<br/>LightSensor, NoiseBus, NoiseRingSpawner"]
        Character["Character<br/>CharacterCatalog, CharacterProfile"]
        Core["Core (autoload)<br/>GameState, SceneRouter, InputActions,<br/>PhysicsLayers, RunSeed"]
        Rules["Rules (puro, senza Godot)<br/>StealthRules, CharacterRules, PerceptionRules"]
    end
    Dev["dev/ · Dev (solo sviluppo)<br/>DebugOverlay, ScenarioRunner, Scenarios,<br/>PerceptionScenarios, PlayabilityBench, GoldenRuns"]

    FE --> UI & Player & Character & Core
    Prologue --> UI & Actors & LevelKit & Player & Senses & Core
    UI --> Actors & LevelKit & Player & Senses & Core
    Actors --> Player & Senses & Core & Rules
    LevelKit --> Player & Core
    Player --> LevelKit & Senses & Character & Core & Rules
    Senses --> Core & Rules
    Character --> Rules
    Core --> Character
    Dev -.-> FE & Prologue & Shared
```

### Regole di dipendenza tra moduli

Verificate da `tests/ThePaleStitch.Tests/Tests/ArchitectureTests.cs`:

| Regola | Perché |
|---|---|
| Ogni script sta in `shared/`, `frontend/`, `levels/` o `dev/` e dichiara il namespace della sua cartella | La cartella dice a che cosa serve un file; il namespace lo conferma nel codice |
| `shared/rules` non usa Godot | Le formule si provano con test unitari senza motore (§12) |
| `shared/` non nomina `Frontend`, `Levels`, `Dev` né percorsi `res://frontend/`, `res://levels/`, `res://dev/` | Il condiviso si riusa in ogni scena (G5) |
| Scene e risorse di `shared/` puntano solo a file di `shared/` | Una scena condivisa (guardia, giocatore, HUD) si istanzia ovunque |
| Un livello usa il condiviso, mai il front end, gli strumenti di sviluppo o un altro livello | I livelli sono indipendenti tra loro |
| Il front end non dipende dagli strumenti di sviluppo | Il gioco esportato non porta con sé il banco |

**Come il condiviso esce da un livello senza conoscere il menu.** `SceneRouter` ha `HomeScene`, impostata dal front end all'avvio (`Boot` → `Routes.MainMenu`), e i metodi `GoHome()` e `Restart()`. La pausa e la fine del prologo usano questi, non un percorso. Un livello lanciato da solo (F6) torna alla scena principale del progetto.

### Dipendenze effettive tra namespace

Ricavate dalle direttive `using` (28 novembre 2026, dopo M1.5). Nessun ciclo tra namespace: le frecce del grafo vanno tutte in una direzione.

| Namespace | Dipende da |
|---|---|
| `Rules` | — (solo .NET) |
| `Character` | `Rules` |
| `Core` | `Character` |
| `Senses` | `Core`, `Rules` |
| `Player` | `Core`, `Character`, `Senses`, `LevelKit`, `Rules` |
| `LevelKit` | `Core` |
| `Actors` | `Core`, `Senses`, `Rules` |
| `UI` | `Core` |
| `Frontend` | `Core`, `Character`, `Player`, `UI` |
| `Levels.Prologue` | `Core`, `Player`, `Senses`, `LevelKit`, `UI` |
| `Dev` | tutti |

**Punti di forza.** `Senses` e `Character` dipendono solo da `Core` e `Rules`. Le formule del gameplay stanno in `Rules`, che non dipende nemmeno da Godot: i test unitari ne compilano i sorgenti direttamente, senza caricare il motore. `Core` è piccolo e stabile; `PhysicsLayers` (in `Core`) è anch'esso puro.

**Punti deboli** (dettagli e proposte nel [Backlog](../BACKLOG.md)):

1. ~~Ciclo `Player` ↔ `LevelKit`~~ — risolto in M1.5 (CR-010): `SurfaceZone` parla all'interfaccia `ISurfaceWalker`, implementata dal giocatore.
2. ~~L'HUD interroga tutti~~ — risolto in M1.5 (CR-010): l'HUD ascolta `GameEvents` e non conosce né il giocatore né le guardie; le guardie percepiscono `IPerceivable`, non `PlayerController`.
3. **`PrologueLevel` è un orchestratore specifico.** Contiene la logica di tutorial, campana, serratura, allarme e fine livello. Ogni nuovo livello oggi richiederebbe una nuova classe simile. → CR-014.

---

## 4. Struttura del repository

```
thepalestitch/                         radice del repository git
├── README.md                          avvio rapido
├── CLAUDE.md                          istruzioni del Team Leader (Claude Code)
├── .claude/
│   ├── settings.json                  permessi del Team Leader e dei subagenti
│   └── agents/                        gameplay-ia, kit-di-livello, qualita
├── CHANGELOG.md                       storia delle versioni
├── global.json                        impone il .NET SDK 10
├── tools/verify.ps1, verify.sh        verifica completa (build, test, scenari)
│   └── setup-cloud.sh                 installa .NET e Godot in una sessione cloud di Claude
├── tests/ThePaleStitch.Tests/         test unitari del codice puro
├── docs/
│   ├── PLAN.md                        piano dei task e registro delle decisioni
│   ├── BACKLOG.md                     fix, change request, nice to have
│   ├── tasks/                         ordini di lavoro e rapporti (M<n>.<k>/), modelli
│   ├── design/01-prologo-video-schermate.md
│   └── tech/
│       ├── ARCHITECTURE.md            questo documento
│       └── TECHNICAL_GUIDE.md
└── thepalestitch_project/             il progetto Godot (res://)
    ├── project.godot                  configurazione del motore
    ├── default_bus_layout.tres        bus audio (Master, Effects, Ambience, Voice, Music), M2.10
    ├── The Pale Stitch.csproj / .sln  progetto C#
    ├── icon.svg
    ├── shared/                        condiviso tra le scene (§3)
    │   ├── actors/                    Watchman.cs, Watchman.tscn
    │   ├── audio/                     suono di sola presentazione: SoundSynth (synth/, C# puro),
    │   │                              SoundBank, sound_bank.tres (M2.10)
    │   ├── character/                 catalogo e profilo del personaggio
    │   ├── core/                      autoload e infrastruttura
    │   ├── level_kit/                 SurfaceZone, Interactable, TorchFlicker
    │   ├── player/                    PlayerController, CameraRig, Mannequin + scene
    │   ├── rules/                     formule pure, senza Godot, coperte da test
    │   ├── senses/                    LightSensor, NoiseBus, NoiseRingSpawner
    │   └── ui/                        Hud.tscn, pausa, controlli disegnati,
    │       ├── fonts/                 IM Fell English + licenza OFL
    │       ├── shaders/               fog_backdrop, first_person_vignette
    │       └── theme/pale_theme.tres  stile di tutta l'interfaccia
    ├── frontend/                      schermate del guscio + Routes.cs
    │   ├── boot/  intro/  menu/  character/
    ├── levels/
    │   └── prologue/                  levels/prologue/thepalestitch_prologue.tscn, PrologueLevel.cs
    ├── dev/                           ScenarioRunner.tscn, pannello F3, scenari,
    │   └── golden/<piattaforma>/      partite di riferimento
    ├── localization/strings.csv       tutti i testi (+ .translation generati)
    └── .godot/                        cache dell'editor e build C# (NON versionata)
```

### Convenzioni

| Convenzione | Regola |
|---|---|
| Namespace | `ThePaleStitch.<Cartella>`, con la cartella in PascalCase (`shared/level_kit` → `ThePaleStitch.LevelKit`; `levels/prologue` → `ThePaleStitch.Levels.Prologue`); tutto `frontend/` è `ThePaleStitch.Frontend`. Verificato dal test d'architettura |
| Scena e script insieme | La scena (`.tscn`) sta nella stessa cartella del suo script |
| Una classe per file | Il file si chiama come la classe principale (`Watchman.cs` → `Watchman`) |
| Classi Godot | Sempre `partial` (richiesto dai generatori di codice di Godot) |
| File `.uid` | Generati da Godot accanto a ogni script e shader: identificano la risorsa anche se viene spostata. **Vanno versionati** |
| Cartella `.godot/` | Cache ricostruibile: **non** va versionata (già in `.gitignore`) |
| File `.translation` | Generati dal CSV all'importazione; versionati perché `project.godot` li referenzia |
| Testi | Mai scritti nel codice o nelle scene: solo chiavi (`MENU_NEW`) risolte da `strings.csv` |
| Nodi cercati dal codice | Marcati come *unique name* nella scena e letti con `GetNode("%Nome")` |
| Commenti nel codice | Inglese, in formato XML doc (`/// <summary>`) |
| Documentazione | Italiano, Markdown in `docs/` |

---

## 5. Ciclo di vita dell'applicazione

### 5.1 Avvio

All'avvio Godot legge `project.godot` e, prima di qualsiasi scena, crea i tre **autoload** sotto la radice dell'albero (`/root`). Poi carica la scena principale `frontend/boot/Boot.tscn`.

```
/root
├── GameState      (Node, autoload)        stato persistente tra le scene
├── SceneRouter    (CanvasLayer, autoload) dissolvenze e cambi scena
├── DebugOverlay   (Node, autoload)        pannello F3; si elimina da solo nelle build di release
└── Boot           (scena corrente; viene sostituita a ogni cambio)
```

Gli autoload sopravvivono a ogni cambio di scena: è l'unico modo, in questo progetto, per far passare dati da una schermata all'altra.

### 5.2 Flusso delle schermate

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> Intro: primo avvio (IntroSeen = false)
    Boot --> MainMenu: avvii successivi
    Intro --> MainMenu: fine film o Spazio
    MainMenu --> CharacterCreation: Nuovo incarico
    MainMenu --> Intro: Rivedi l'apertura
    MainMenu --> [*]: Esci
    CharacterCreation --> MainMenu: Rinuncia
    CharacterCreation --> Prologue: Nella notte (CommitProfile)
    Prologue --> Prologue: allarme (dopo 4 s)
    Prologue --> MainMenu: serratura aperta (dopo 7 s)
    Prologue --> MainMenu: Pausa → Abbandona la notte
```

Ogni freccia passa da `SceneRouter.GoTo(path)`. I percorsi sono costanti in `Frontend.Routes` (`Boot`, `Intro`, `MainMenu`, `CharacterCreation`, `Prologue`); il codice condiviso usa `SceneRouter.GoHome()` e `Restart()` (§3).

### 5.3 Sequenza di un cambio scena

```mermaid
sequenceDiagram
    participant Chiamante as Scena corrente
    participant SR as SceneRouter (autoload)
    participant Tree as SceneTree
    participant Nuova as Nuova scena

    Chiamante->>SR: GoTo("res://...tscn", 0.7)
    alt _busy == true
        SR-->>Chiamante: richiesta ignorata
    end
    SR->>SR: _busy = true, blocca il mouse
    SR->>SR: Tween: nero da 0 a 1 (0,7 s)
    SR->>Tree: Paused = false, mouse visibile
    SR->>Tree: ChangeSceneToFile(path)
    Tree-->>Chiamante: libera la vecchia scena (_ExitTree)
    Tree->>Nuova: istanzia, _EnterTree, _Ready
    SR->>SR: attende 2 frame
    SR->>SR: Tween: nero da 1 a 0 (0,7 s)
    SR->>SR: _busy = false
```

Il cambio è asincrono (`async void` con `await ToSignal(...)`): chi chiama `GoTo` non aspetta il risultato. Una seconda richiesta durante una transizione viene scartata in silenzio (→ FIX-008).

---

## 6. Componenti

Per ogni componente: responsabilità, interfaccia verso gli altri, dati che possiede. Gli algoritmi sono spiegati nella Technical Guide, al capitolo indicato.

### 6.1 Core — infrastruttura

| Classe | Tipo Godot | Responsabilità | Interfaccia pubblica |
|---|---|---|---|
| `GameState` | `Node`, autoload | Personaggio scelto, lingua, "video già visto". Legge e scrive `user://settings.cfg` | `Instance`, `Profile`, `IntroSeen`, `Locale`, `CommitProfile()`, `SetLocale()`, `MarkIntroSeen()` |
| `SceneRouter` | `CanvasLayer` (layer 100), autoload | Cambi scena con dissolvenza; una richiesta in arrivo durante una transizione viene eseguita dopo; costanti dei percorsi. `ChangeScene`, l'unica porta (ADR-022), avvisa `Checkpoints` prima di ogni cambio | `Instance`, `GoTo(path, fadeSeconds)`, `Restart()`, `GoHome()`, `ChangeScene(tree, path)`, `Busy` |
| `InputActions` | classe statica | Nomi delle azioni della Input Map come `StringName` | campi statici `MoveLeft`, `Interact`, … |
| `PhysicsLayers` | classe statica pura | Layer fisici e maschere come costanti nominate (CR-008) | `World`, `Player`, `Guards`, `PlayerMask`, `OccluderMask`, … |
| `Mouse` | classe statica | Cambia la modalità del mouse solo se c'è un display (niente errori senza finestra) | `SetMode()` |
| `RunSeed` | classe statica | Seme della partita (D-10): nuovo a ogni tentativo, stampato e mostrato in F3; forzabile per riprodurre una partita | `Begin()`, `Current`, `Forced`, `For(attore)` |
| `Checkpoints` | classe statica pura (compilata anche dai test) | Memoria dei punti di controllo della partita corrente (D-12, D-41, ADR-024): un solo `SectionStart(ScenePath, SectionId, Order)` o nessuno; registra solo in avanti nella stessa scena; si svuota cambiando scena (lo chiama `SceneRouter.ChangeScene`), resta alla ripartenza della stessa scena. Solo stringhe e interi, nessun file | `Reach(scena, id, ordine)`, `For(scena)`, `SceneChanging(percorso)`, `Clear()`, `Current` |

Persistenza (`user://settings.cfg`, formato INI di Godot):

```ini
[game]
locale="it"
intro_seen=true
```

Su Windows `user://` corrisponde a `%APPDATA%\Godot\app_userdata\The Pale Stitch\`. Il personaggio scelto **non** viene salvato: si perde alla chiusura del gioco (il salvataggio è CR-006). → Guida §13–14.

### 6.2 Character — dominio

Dati puri, senza nodi né scene. È il "catalogo prodotti" della creazione personaggio.

```mermaid
classDiagram
    class Skill {
        <<enum>>
        Tread
        Shadow
        Fingers
        Blade
        Venom
        Sinew
    }
    class TradeDef {
        <<record>>
        +string Id
        +int[] Skills
        +Skill(skill) int
        +NameKey, DescKey, PerkNameKey, PerkDescKey
    }
    class CostumeDef {
        <<record>>
        +string Id
        +float Visibility
        +float Noise
        +int BeltSlots
        +DyeDef[] Dyes
    }
    class DyeDef {
        <<record>>
        +string Id
        +Color Cloth
        +Color Trim
    }
    class VisageDef {
        <<record>>
        +string Id
    }
    class CharacterCatalog {
        <<static>>
        +TradeDef[] Trades
        +CostumeDef[] Costumes
        +VisageDef[] Visages
        +string[] Aliases
        +Trade(id) Costume(id) Visage(id) Dye(costume,id)
    }
    class CharacterProfile {
        +string TradeId, CostumeId, DyeId, VisageId, Alias
        +NoiseMultiplier float
        +VisibilityMultiplier float
        +LockpickSeconds float
        +Default()$ CharacterProfile
        +Clone() CharacterProfile
    }
    CostumeDef "1" *-- "3" DyeDef
    CharacterCatalog o-- TradeDef
    CharacterCatalog o-- CostumeDef
    CharacterCatalog o-- VisageDef
    CharacterProfile ..> CharacterCatalog : risolve gli Id
    TradeDef ..> Skill
```

Scelte di progetto:

- Il profilo conserva solo **identificativi** (stringhe), non riferimenti agli oggetti: è già pronto per essere salvato su file.
- Le chiavi di traduzione sono **derivate dall'Id** (`TRADE_CUTPURSE_NAME`). Aggiungere un mestiere significa aggiungere una riga nel catalogo e quattro righe nel CSV.
- Tutto il bilanciamento che dipende dal personaggio passa da tre proprietà di `CharacterProfile`, che delegano a `Rules/CharacterRules`. → Guida §17.
- La tinta di un costume si chiama `DyeDef` (prima `VariantDef`, rinominata con FIX-012 perché `Variant` è anche un tipo del motore).

### 6.3 Senses — sistemi di furtività (`shared/senses`, ex `Stealth`)

| Classe | Tipo | Responsabilità |
|---|---|---|
| `LightSensor` | `Node3D`, figlio del giocatore | Misura la luce da 0 a 1 su ogni punto del corpo (sette, dall'interfaccia `IBodyPoints`) con raycast verso ogni luce del gruppo `stealth_light`; `Exposure` è la media; a richiesta conserva i raggi testati per il pannello F3 |
| `IBodyPoints` | interfaccia | Un corpo i cui punti vanno misurati uno per uno (implementata da `PlayerController`) |
| `NoiseBus` | classe statica | Canale globale dei rumori: `Emit()` pubblica un `NoiseEvent` e restituisce il raggio emesso, `Masked()` applica il mascheramento, `AudibleRadius()` calcola l'attenuazione dei muri, `AmbientMask` riduce tutti i rumori (campana). Le formule sono in `Rules/StealthRules` |
| `NoiseEvent` | `record struct` | Origine, raggio, tipo (`NoiseKind`), sorgente |
| `NoiseRingSpawner` | `Node3D` | Si iscrive a `NoiseBus.Emitted` e disegna un anello a terra per ogni rumore |

`NoiseBus` è un **publish/subscribe statico**: chi produce un rumore non sa chi ascolta. L'evento è statico, quindi sopravvive alle scene: ogni iscritto deve disiscriversi in `_ExitTree` (oggi lo fanno `Watchman` e `NoiseRingSpawner`). → Guida §20–21.

### 6.4 Player — il protagonista

| Classe | Tipo | Responsabilità |
|---|---|---|
| `PlayerController` | `CharacterBody3D`, `IBodyPoints`, `IRoofWalker` | Movimento relativo alla camera, andature, passi rumorosi, visibilità media (HUD) e salienza per parte del corpo (guardie), oggetto interattivo a portata; dal M2.7 salto (`JumpEnabled`, spento per difetto), ombra d'atterraggio, fiato (`GameEvents.StaminaChanged`) e deriva delle tegole |
| `JumpDef`, `StaminaDef`, `TradeTraitsDef` | `Resource` residenti (ADR-022) | Numeri del salto (`jump.tres`), del fiato (`stamina.tres`) e del mestiere sui tetti (`trade_traits.tres`, chiave l'Id del mestiere, D-54), referenziati da `Player.tscn`; regole pure in `JumpRules` e `StaminaRules` (M2.7) |
| `CameraRig` | `Node3D` | Camera isometrica ortografica che segue il giocatore e ruota a scatti di 90°; passaggio in prima persona |
| `Mannequin` | `Node3D` | Corpo segnaposto che si colora secondo la tinta scelta |

Stato esposto da `PlayerController` e letto da altri: `Visibility`, `NoiseLevel`, `LastNoiseRadius`, `CurrentStance` (furtivo, al passo, di corsa, immobile), `SneakToggled`, `CurrentSurface`, `Focus`, `InputLocked`, `Profile`, `Sensor`, `Head`, `FirstPersonCamera`, `Visual`; dal M2.7 `JumpEnabled` (scritto dal livello), `JumpCount`, `Airborne`, `StaminaValue`, `StaminaMax`, `Exhausted`, `SecondWindUsed`, `PlankHoldFactor`. `InputLocked` è scritto da `CameraRig` e `PrologueLevel` per congelare il personaggio. → Guida §18–19.

### 6.5 Actors — le guardie (`shared/actors`, ex `AI`)

Dal 28 novembre 2026 (M1.3, CR-030) la guardia è l'**attore a componenti** del §13.3, non più una classe unica.

| Classe | Tipo | Responsabilità |
|---|---|---|
| `Actor` | `CharacterBody3D`, astratta | Trova i componenti figli (`IActorComponent`), li collega in `_Ready` (il cervello per ultimo) e li scandisce **in ordine fisso** a ogni passo fisico: `Brain.Tick` → `Locomotion.Apply` → presentatori (`IActorPresenter`). Possiede il generatore del seme (`Random`) |
| `Watchman` | `Actor`, `IWatchPost` | Facciata: dati dell'istanza (`PatrolPath`, `SearchPath`, `Sentry`, `PostAt`) e vista in sola lettura dello stato per HUD, livello e banco; l'evento `RaisedAlarm` |
| `PerceptionComponent` | `Node` | Sensi: produce `Percepts` (verdetto per parti, periferia, presenza, contatto); ascolta il `NoiseBus` ed emette `Heard`. È l'unico componente che conosce il giocatore (test d'architettura) |
| `AwarenessComponent` | `Node` | Sospetto, picco dell'indagine, ultimo verdetto; metodi che applicano le formule di `Rules` |
| `GazeComponent` | `Node` | `LookPhase` (preavviso → scatto → fissa), sguardi spontanei |
| `LocomotionComponent` | `Node` | Navigazione (meta riassegnata solo se cambia, FIX-013), rotazione, gravità, `MoveAndSlide` |
| `LightCarrierComponent` | `Node`, presentatore | Lanterna alzata durante lo sguardo |
| `MarkComponent` | `Label3D`, presentatore | Segno sopra la testa |
| `Brain` | `Node`, astratta | Metodo modello `Tick`: `Perceive` → `Appraise` → `Decide` → `Idle` → `Act`; `Appraise` di base è quella della guardia umana (D-05) |
| `SleeperBrain` | `Brain` | Il sonno della serva (M2.8): dorme, si siede, va a vedere, torna, grida (`SleeperStates.cs`) |
| `WatchBrain` | `Brain` | Stati e transizioni della ronda: `Investigate`, `BeginSearch`, `BackToPatrol`, allarme; udito |
| `PatrolState`, `InvestigateState`, `SearchState`, `AlarmState` | `State` (classi C#, non nodi) | Un comportamento ciascuno, con i propri dati |

`StateKind` (Patrol, Investigate, Search, Alert) e `LookPhase` sono i nomi pubblici dello stato, usati da HUD, pannello F3 e scenari. → Guida §22.

### 6.6 LevelKit e Levels.Prologue — il livello e i suoi oggetti (ex `World`)

| Classe | Tipo | Responsabilità |
|---|---|---|
| `PrologueLevel` | `Node3D`, radice del livello | Collegamento (M1.8, CR-014): gira gli eventi dei componenti all'HUD e alla camera; alla cattura blocca e mostra il banner; serratura aperta → menu. Nessun `_Process` |
| `LevelAttempt` | `Node`, primo figlio della radice | Ciclo del tentativo (M2.4, ADR-023): `RunSeed.Begin` e iscrizione all'allarme in `_EnterTree`, `NoiseBus.Reset` e cottura della navigazione al `ready` della radice, evento `Caught` e `SceneRouter.Restart` dopo `RestartSeconds`; sezioni dichiarate (`Section`, `EnterSection`, `SectionStarted`, `RequestedSection`, `FindSection`); `End()`. Da M2.6 (ADR-024): senza `RequestedSection` parte dalla sezione di `Core.Checkpoints.For(scena)`, ed `EnterSection` la registra lì. Da M2.7: `Fail()` (fine senza attore, `Caught(null)` e stessa ripartenza), `RestartFade` (dissolvenza della ripartenza, per difetto 0,7 s), `LeaveTo(scena, sezione, dissolvenza)` (altra scena della stessa partita, senza cancellare il salvataggio); `RequestedScene` (revisione 1.2): la sezione chiesta da `LeaveTo` vale solo per la sua scena, regola pura `SectionRules.StartSection`. Lo usano il prologo, i tetti (`RooftopsLevel`) e il cortile `GroupYard` |
| `LevelSection` | `Marker3D` | Stato di inizio di una sezione (G-3): `Id`; ordine di gioco = ordine tra i figli di `Sections` |
| `InteriorZone` | `Area3D` | Volume di una stanza: `Building`, `Floor`, `Room` (`InteriorPlace`); eventi `Entered`, `Exited`; gruppo `InteriorZone.Group` |
| `InteriorOpening` | `Marker3D` | Varco tra due stanze o verso l'esterno: `Building`, `RoomA`, `RoomB`, `DoorPath` (una porta `IDoor`), `IsOpen`. Solo dati (CR-002) |
| `DoorLeaf` | `StaticBody3D`, `IDoor` | Anta che chiude un varco: `Open()` spegne i collider (differito, sicuro nel passo fisico) e nasconde il nodo visivo `VisualPath`; `IsOpen`, evento `Opened`. Nessun rumore (M2.10) |
| `PeepHole` | `Interactable` | Buco della serratura: con E passa a una `Camera3D` della scena di gioco (`ViewPath`), con V o S torna alla camera di prima; eventi `Started`, `Ended`. Solo uno sguardo; non tocca `CameraRig` |
| `LevelExit` | `Interactable` | Uscita del livello: evento `Used`; che cosa succede lo decide il livello |
| `SurfaceZone` | `Area3D` | Zona di pavimento con rumorosità propria; avvisa il giocatore quando entra ed esce |
| `Interactable` | `Area3D` | Oggetto usabile; emette il segnale `Interacted` |
| `LockInteraction` | `Interactable` | Serratura: progresso, rumore `Tool` a battito, annullamento; eventi C# `Started`, `Progress`, `Cancelled`, `Opened`; chi scassina è un `ILockpicker` |
| `PatrolRoute`, `SearchPointSet` | `Node3D` (base `PointSetNode`) | Ronda e nascondigli: i `Marker3D` figli in ordine d'albero; disegno nell'editor; la guardia li legge come `Node3D` qualsiasi |
| `AmbientNoiseSource` | `Node` | Suono d'ambiente periodico (la campana): scrive `NoiseBus.AmbientMask`, evento `RingingChanged` |
| `TutorialTrigger` | `Area3D` | Un suggerimento, una volta, col giocatore nell'area; evento `Triggered`; sospendibile |
| `ObjectiveTracker` | `Node` | Chiave dell'obiettivo corrente, evento `Changed` |
| `TorchFlicker` | `OmniLight3D` | Fa tremolare l'energia della luce con rumore di Perlin |
| `ModuleDef` e moduli | `Resource` + scene di soli collider in `shared/level_kit/modules/` | Il kit modulare sulla griglia di D-24 (M2.4): muro, angolo, muro con porta, muro con finestra, solaio, rampa, falda; regole pure in `ModuleRules`. Le mesh dei moduli sono della Resa (`shared/render/modules/`) |
| `IRoofWalker` | interfaccia | Ciò che i tetti vedono del giocatore (M2.7, CR-050): `SetSlip(Vector3)`, velocità esterna sommata dal giocatore nel suo passo fisico (× il fattore del mestiere); `PlankHoldFactor`, fattore della tenuta delle assi cedevoli (D-54) |
| `SlipEdge` | `Area3D` | Tegole al bordo (M2.7): deriva verso `Outward` fino a `MaxSpeed`, con una spinta che cresce da `InnerAcceleration` a `OuterAcceleration` avvicinandosi al bordo (`RoofRules.SlipAcceleration`, `SlipSpeed`), data a ogni passo fisico all'`IRoofWalker` dentro; zero all'uscita |
| `BreakablePlank` | `StaticBody3D` | Asse tra due tetti (M2.7): `HoldSeconds` dal primo contatto (negativo solida, 0 marcia; se positiva × `PlankHoldFactor` di chi la tocca per primo, `Hold`); il contatto lo vede un'`Area3D` figlia; cedendo toglie layer e maschera nel passo fisico ed emette `Broke` |
| `FallZone` | `Area3D` | Caduta dai tetti (M2.7): evento `Fallen`, una volta; il livello chiama `LevelAttempt.Fail()`. `Spared` è chi scende senza cadere (M2.15) |
| `PickupItem` | `Interactable` | Oggetto da prendere tenendo l'azione (M2.15); eventi `Started`, `Progress`, `Cancelled`, `Taken`; regole in `HoldRules` |
| `SlideDescent` | `Interactable` | Discesa lenta da un muro (M2.15); eventi `Refused`, `Started`, `Landed`; regole in `DescentRules` |
| `Checkpoint` | `Node3D`, senza corpo fisico | Zona d'innesco di una sezione che non comincia con un fatto scritto (M2.6, ADR-024): quando il corpo del giocatore (`PlayerPath`) entra nella scatola `Size`, chiama una volta `LevelAttempt.EnterSection(SectionId)` (non dopo una cattura, non se il tentativo è già in quella sezione); non sposta il giocatore e non applica stato |

I componenti non conoscono HUD, camera né giocatore concreto (`ArchitectureTests`: `LevelKit` non usa `Player` né `Actors`): espongono eventi C#, e lo script del livello li collega. Le regole pure (`BellRules`, `LockRules`, `TutorialRules`, `PointSetRules`, `ArrivalRules`, `RoofRules`) stanno in `shared/level_kit/rules/`, compilate anche dai test.

→ Guida §23.

### 6.8 Audio — il suono che si sente (`shared/audio`, M2.10)

| Classe | Base | Responsabilità |
|---|---|---|
| `SoundSynth` | C# puro (`synth/`) | Genera i campioni PCM dei suoni da codice, deterministici (seme costante), senza file né programmi (G11) |
| `SoundBank`, `SoundDef` | `Resource` residenti (ADR-022) | Le chiavi dei suoni con generatore, numeri, bus e volume (`sound_bank.tres`); `ReferenceRadius` dei passi |
| `SoundBoard` | `Node`, nodo `Audio` in fondo alla scena di gioco | Ascolta `NoiseBus.Emitted`, `GameEvents.PlayerChanged`/`AlarmRaised` e gli eventi di `AmbientNoiseSource`, `LockInteraction`, `DoorLeaf`; suona con un numero fisso di player creati una volta; solo `_Process`; non emette rumori né eventi |

Il suono è **di sola presentazione**: nessun file fuori da `shared/audio/`, `levels/` e `dev/` usa `ThePaleStitch.Audio`, e `shared/audio/` non usa `Actors`, `Player`, `UI` (test d'architettura). Bus in `default_bus_layout.tres`. → Guida §21.8.

### 6.7 UI e Frontend — presentazione (`shared/ui`, `frontend/`)

| Classe | Scena | Responsabilità |
|---|---|---|
| `Boot` | `frontend/boot/Boot.tscn` | Avvertimento iniziale, poi video o menu |
| `IntroCinematic`, `IntroShot` | `frontend/intro/IntroCinematic.tscn` | Film iniziale: inquadrature, sottotitoli, titolo |
| `MainMenu` | `frontend/menu/MainMenu.tscn` | Menu principale, cambio lingua |
| `CharacterCreation` | `frontend/character/CharacterCreation.tscn` | Creazione personaggio in tre passi, costruita dinamicamente dal catalogo |
| `Hud` | `shared/ui/Hud.tscn` | Schermata di gioco: occhio, rumore, obiettivo, suggerimenti, allerta, prompt, banner |
| `PauseMenu` | dentro `Hud.tscn` | Pausa del gioco |
| `LightGem`, `PipBar`, `StitchLine`, `PortraitCard` | — | Controlli disegnati via codice con `_Draw()` |

→ Guida §13, §16–17, §24–25.

---

## 7. Composizione delle scene

Gli alberi seguenti mostrano solo i nodi rilevanti per il codice. Tra parentesi il tipo Godot e, se presente, lo script.

### 7.1 `Player.tscn`

```
Player (CharacterBody3D, PlayerController)   layer 2 "player", mask 5 "world" + "guards"
├── Collision (CollisionShape3D)             capsula r 0,35 × h 1,7
├── Visual (istanza di Mannequin.tscn)       ruota verso la direzione di marcia
├── Presence (OmniLight3D)                   luce di leggibilità, NON conta per la furtività
├── Head (Marker3D, y = 1,6)
│   └── FirstPersonCamera (Camera3D, fov 70)
├── LightSensor (Node3D, LightSensor)
└── InteractProbe (Area3D)                   mask 8 "interactables"
    └── Shape (sfera r 1,6)
```

### 7.2 `Watchman.tscn`

```
Watchman (CharacterBody3D, Watchman : Actor)  layer 3 "guards", mask 3 "world" + "player"
├── Collision, Body, Helm, Nasal             corpo segnaposto
├── Lantern (OmniLight3D, TorchFlicker)      gruppo "stealth_light": illumina il giocatore
├── Eyes (Marker3D, y = 1,62)                origine della vista e dell'udito
├── NavAgent (NavigationAgent3D)
├── Mark (Label3D, MarkComponent)            "?" o "!" sopra la testa
├── Perception (Node, PerceptionComponent)   numeri dei sensi nell'Inspector
├── Awareness (Node, AwarenessComponent)
├── Gaze (Node, GazeComponent)
├── Locomotion (Node, LocomotionComponent)
├── LightCarrier (Node, LightCarrierComponent)
└── Brain (Node, WatchBrain)                 velocità, soste, perlustrazione
```

### 7.3 `levels/prologue/thepalestitch_prologue.tscn`

```
Prologue (Node3D, PrologueLevel)
├── Attempt (Node, LevelAttempt)             primo figlio: seme, navigazione, cattura, sezioni (M2.4)
├── Moon (DirectionalLight3D)                gruppo "stealth_light"
├── World (NavigationRegion3D)               tutto ciò che è solido; sorgente del navmesh
│   └── Ground, case, muri, ripari, porta,   StaticBody3D su layer 1, solo Shape (CollisionShape3D)
│       chiusure del perimetro (CR-021)
│   ├── MerchantHouse (Node3D, M2.4)         la casa in moduli di shared/level_kit/modules/
│   │   ├── Ground, First                    muri e solai istanziati; stanze (Kitchen, Storeroom,
│   │   │                                    Study, Chamber) con gli arredi come StaticBody3D
│   │   └── Attic, Roof                      solai pieni fino a 7 m (sottotetto non calpestabile)
│   └── Door (StaticBody3D, DoorLeaf)        l'anta d'ingresso, si apre con la serratura
├── Surfaces (Node3D)
│   └── Straw, GravelStreet, GravelYard,     SurfaceZone su layer 5, mask 2, solo Shape
│       YardPlanks (priority 1), AlleyMud
├── Torches (Node3D)
│   └── TorchAlley, TorchStreet, TorchGate   OmniLight3D + TorchFlicker, gruppo "stealth_light"
├── Player (istanza)
├── CameraRig (Node3D, CameraRig)
│   └── IsoCamera (Camera3D ortografica)
├── PatrolRound (PatrolRoute) → Point1..Point4   tappe della ronda
├── SearchPoints (SearchPointSet) → 11 Marker3D  nascondigli (D-08)
├── Watchman (istanza)                       PatrolPath, SearchPath
├── MerchantDoor (Area3D, LockInteraction)   layer 4, process_physics_priority −1
│   ├── Shape
│   └── Lock (Marker3D)                      dove guarda la prima persona
├── NoiseRings (Node3D, NoiseRingSpawner)
├── Hud (istanza)
├── Bell (Node, AmbientNoiseSource)          campana, process_physics_priority −2
├── Tutorial (Node3D)
│   └── HintMove … HintDoor                  TutorialTrigger su layer 4, mask 2
├── ObjectiveTracker (ObjectiveTracker)
├── House (Node3D, M2.4)
│   ├── Rooms → InteriorZone                 cucina, fondaco, scala (piano 0); corridoio, studio, camera (1)
│   ├── Openings → InteriorOpening           ingresso, varchi, porta dello studio, abbaino
│   ├── Surfaces → SurfaceZone               paglia del fondaco, assi, gradini consumati, lato del muro
│   ├── Lights → Candle, Embers              OmniLight3D, gruppo "stealth_light"
│   ├── Keyhole (PeepHole) → KeyholeView     Camera3D dietro la serratura dello studio
│   ├── Ledger (Interactable)                il registro
│   ├── Merchant → Chair, Ledger, Head       marcatori del momento E
│   └── Dormer (LevelExit)                   l'abbaino
├── Sections → House, Trap (LevelSection)    "house", "trap"
└── Visual (istanza di prologue_visual.tscn) la resa, senza gioco (ADR-021)

levels/prologue/prologue_visual.tscn
PrologueVisual (Node3D)
├── Environment (WorldEnvironment)           notte, nebbia, glow
├── World (Node3D)
│   ├── Ground … Door (MeshInstance3D)       una mesh per corpo di World, stessa posizione globale
│   └── MerchantHouse/<piano>/<modulo|stanza/arredo>  blocchi grigi con gli stessi nomi (M2.4),
│                                            compresa First/Study/MerchantHead (la testa a blocco);
│                                            RevealGround, RevealFirst (RoofReveal, M2.11): scatola delle
│                                            stanze di un piano; dentro, i piani sopra svaniscono (trasparenza
│                                            del nodo sui blocchi grigi, `fade` sul tratteggio), collider e ombre restano;
│                                            i muri perimetrali del piano rivolti alla camera tagliati a 1 m (S1)
├── Surfaces (Node3D)
│   └── Straw … AlleyMud (CSGBox3D)          l'aspetto delle superfici, senza collisione
├── Torches (Node3D)
│   └── TorchAlley … TorchGate (CSGBox3D)    le fiamme, senza ombra
├── House (Node3D)                           M2.4: Surfaces (paglia, assi), Lights (fiamme di Candle, Embers)
└── SilhouetteApplier (Node)                 M2.11: silhouette.tres come material_overlay sulle mesh del gruppo "player"
```

I nodi aggiunti in M1.8 (`Bell`, `Tutorial`, `ObjectiveTracker`, `Visual`) stanno in fondo: i corpi fisici di prima vengono creati nello stesso ordine. Le priorità del passo fisico (`process_physics_priority`) di `Bell` e `MerchantDoor` riproducono l'ordine del vecchio `_Process` del livello (campana, poi serratura, prima di ogni altro nodo), ora che i due componenti avanzano nel passo fisico (FIX-007): Guida §23.3.

**Scena di gioco e scena visiva (ADR-021).** Tutto ciò che il gioco legge (collider, luci del gruppo `stealth_light`, aree, marcatori, componenti) sta nella scena del prologo; ciò che si vede soltanto sta in `prologue_visual.tscn`. Le mesh della scena visiva hanno le trasformazioni globali dei corpi di prima (i corpi sono figli diretti di `World`, che è nell'origine); le superfici e le fiamme hanno la posizione dell'area o della torcia più lo scostamento del vecchio figlio. I nomi dei nodi visivi ripetono quelli dei corpi a cui corrispondono. `SceneSeparationTests` impedisce mesh, CSG, `WorldEnvironment`, particelle e decal nella scena di gioco di ogni livello e corpi, collider, marcatori, luci di gioco e CSG con collisione nella scena visiva.

### 7.4 `Hud.tscn`

```
Hud (CanvasLayer, Hud)
└── Root (Control a tutto schermo, ignora il mouse)
    ├── FirstPersonOverlay (ColorRect + shader vignette)
    ├── Objective, Bell, Alert, Hint, Prompt (Label)
    ├── ActionProgress (ProgressBar)
    ├── Bottom (HBoxContainer)
    │   ├── LightBox → LightGem, didascalia
    │   └── NoiseBox → Stance, Surface, Noise (ProgressBar), didascalia
    ├── Banner (ColorRect) → BannerTitle, BannerBody
    └── PauseMenu (ColorRect, PauseMenu, process_mode = Always)
        └── Resume, ToMenu (Button)
```

---

## 8. Fisica: layer e maschere

Ogni corpo fisico dichiara **su quale layer sta** (`collision_layer`) e **quali layer vede** (`collision_mask`). I nomi sono definiti in `project.godot` → `[layer_names]`.

| Layer | Bit | Valore | Nome | Chi ci sta |
|---|---|---|---|---|
| 1 | 0 | 1 | world | Tutti gli `StaticBody3D` del livello |
| 2 | 1 | 2 | player | `Player` |
| 3 | 2 | 4 | guards | `Watchman` |
| 4 | 3 | 8 | interactables | `MerchantDoor` |
| 5 | 4 | 16 | surfaces | Le cinque `SurfaceZone` |

| Oggetto | Layer | Mask | Effetto |
|---|---|---|---|
| Player | 2 | 5 (`PlayerMask`) | Si scontra con il mondo e con le guardie |
| Watchman | 4 | 3 (`GuardMask`) | Si scontra con il mondo e con il giocatore |
| InteractProbe (Area3D del giocatore) | 0 | 8 | Rileva gli oggetti interattivi |
| SurfaceZone | 16 | 2 | Rileva il giocatore |
| MerchantDoor | 8 | 0 | Viene rilevata, non rileva nulla |
| Raycast di luce, vista e suono | — | 1 (`OccluderMask`) | Solo i muri bloccano luce, vista e suono |

Fino alla versione 0.0.1 né il giocatore né la guardia avevano l'altro nella propria maschera, e **si attraversavano** (FIX-001, corretto).

**Unica fonte di verità** (CR-008): nel codice i layer si usano solo tramite le costanti di `Core/PhysicsLayers`. Le scene li contengono ancora come numeri, perché è il formato di Godot, ma i test unitari (`ProjectConfigTests`) controllano che i nomi in `project.godot` e i valori scritti nelle scene principali coincidano con le costanti.

---

## 9. Comunicazione tra componenti

Nel progetto convivono cinque meccanismi. Sapere quale si usa dove è la chiave per seguire il flusso del codice.

| Meccanismo | Dove si usa | Caratteristiche |
|---|---|---|
| **Riferimento diretto** (`GetNode`, `NodePath` esportato) | `PrologueLevel` → Player, Rig, Hud, porta; `Watchman` → ronda; `CameraRig` → Player | Esplicito e veloce, ma lega la scena alla struttura dell'albero |
| **Segnali Godot** (`[Signal]`) | `Interactable.Interacted`, `CameraRig.ViewChanged`, `Button.Pressed`, `Area3D.BodyEntered/Exited`, `Tween.Finished` | Disaccoppiati, visibili e collegabili dall'editor |
| **Eventi C#** (`event Action<T>`) | `NoiseBus.Emitted` (statico); `GameEvents` (statico, M1.5): `PlayerChanged`, `SuspicionChanged`, `AlarmRaised`, `ActorLeft`; `PerceptionComponent.Heard` | Tipizzati, non visibili nell'editor; quelli statici vanno sottoscritti in `_EnterTree` e disiscritti in `_ExitTree` |
| **Gruppi** | `"player"`, `"guards"`, `"stealth_light"` | Ricerca per categoria (`GetNodesInGroup`), senza conoscere la posizione nell'albero |
| **Singleton** (`static Instance`) | `GameState`, `SceneRouter` (autoload), `CameraRig.Current` (scena) | Accesso globale; `CameraRig.Current` vale solo finché il livello è caricato |
| **Polling** (lettura ogni frame) | `PerceptionComponent` legge i punti del corpo e la loro salienza tramite `IPerceivable`; `PlayerController` legge `CameraRig.Current.Yaw` | Semplice; resta solo dove serve una misura a ogni passo |

**Ascoltatori di presentazione (M2.10).** `SoundBoard` è un ascoltatore in più di `NoiseBus.Emitted`, `GameEvents.PlayerChanged` e `AlarmRaised` (statici, `_EnterTree`/`_ExitTree`) e degli eventi C# di `AmbientNoiseSource.RingingChanged`, `LockInteraction.Opened` e `DoorLeaf.Opened` (risolti in `_Ready` dai `NodePath` del nodo `Audio`); legge `NoiseBus.AmbientMask` in `_Process`. Non risponde con niente: nessun evento, nessun rumore, nessuna scrittura su stato del gioco. Un ascoltatore che lancia un'eccezione dentro `NoiseBus.Emitted` interromperebbe gli altri: i gestori del suono controllano tutto e non lanciano.

### 9.1 Un frame di gioco nel prologo

Godot esegue la fisica a 60 Hz (`_PhysicsProcess`) e il disegno a ogni frame dello schermo (`_Process`). L'ordine tra nodi dello stesso tipo segue l'albero della scena (dall'alto verso il basso).

```mermaid
sequenceDiagram
    autonumber
    participant P as PlayerController
    participant LS as LightSensor
    participant NB as NoiseBus
    participant W as Watchman
    participant NR as NoiseRingSpawner
    participant H as Hud
    participant L as PrologueLevel

    Note over P,W: _PhysicsProcess, 60 volte al secondo
    P->>P: input → velocità → MoveAndSlide
    P->>NB: Emit(posizione, raggio) se è il momento di un passo
    NB->>W: Emitted(evento) — chiamata sincrona
    W->>W: CanHear? raycast attraverso i muri
    W->>W: se sì: sospetto ↑, stato = Indagine
    NB->>NR: Emitted(evento) → crea un anello
    P->>LS: legge Exposure (calcolata dal sensore)
    LS->>LS: ogni 3 tick: raycast verso ogni luce
    W->>P: legge i 7 punti del corpo e la loro salienza, un raycast per punto
    W->>W: sospetto ↑ o ↓, eventuale RaisedAlarm
    W-->>L: RaisedAlarm (evento .NET)

    Note over H,L: _Process, a ogni frame dello schermo
    L->>L: tutorial, campana (AmbientMask), serratura
    H->>P: legge Visibility, NoiseLevel, Stance, Focus
    H->>W: legge Suspicion e stato
```

L'ordine reale tra `Player` e `Watchman` dipende dalla loro posizione nell'albero (oggi `Player` viene prima): la guardia vede quindi la visibilità aggiornata nello stesso tick.

### 9.2 Sequenza della serratura

```mermaid
sequenceDiagram
    participant U as Giocatore
    participant P as PlayerController
    participant D as MerchantDoor (Interactable)
    participant L as PrologueLevel
    participant R as CameraRig
    participant H as Hud

    U->>P: preme E vicino alla porta
    P->>D: Interact(player)
    D-->>L: segnale Interacted
    L->>R: EnterFirstPerson(punto serratura, scripted)
    R->>P: InputLocked = true, corpo nascosto
    R-->>L: ViewChanged(true) → Hud: vignettatura
    loop finché E è tenuto premuto (_Process)
        L->>L: progresso += dt / LockpickSeconds
        L->>H: SetProgress
        L->>L: ogni 0,6 s NoiseBus.Emit(Tool, 2,2 m × rumore personaggio)
    end
    alt progresso ≥ 1
        L->>H: banner di fine, dopo 7 s → MainMenu
    else S premuto
        L->>R: ExitFirstPerson (il progresso resta)
    end
```

---

## 10. Configurazione e build

### 10.1 `project.godot` — impostazioni rilevanti

| Sezione | Chiave | Valore | Perché |
|---|---|---|---|
| application | `run/main_scene` | `res://frontend/boot/Boot.tscn` | Prima scena |
| application | `config/version` | `0.0.1` | Mostrata nel menu |
| autoload | `GameState`, `SceneRouter`, `DebugOverlay` | script C# con `*` | `*` = crea il nodo e lo rende globale |
| display | viewport 1920×1080, finestra 1600×900 | | Risoluzione di progetto e finestra di sviluppo |
| display | `stretch/mode = canvas_items` | | L'interfaccia si scala con la finestra |
| gui | `theme/custom` | `pale_theme.tres` | Stile di default di tutti i controlli |
| input | 13 azioni (con `debug_overlay`, F3) | | Vedi Technical Guide §8.5 |
| internationalization | `locale/translations` | due file `.translation` | Lingua di riserva implicita: inglese |
| layer_names | 5 layer 3D | | Vedi §8 |
| physics | `3d/physics_engine` | Jolt Physics | |
| physics | `common/physics_interpolation` | `true` | Movimento fluido sui monitor oltre 60 Hz (FIX-002, Guida §5.5) |
| physics | `common/physics_jitter_fix` | `0.0` | Va spento quando si usa l'interpolazione |
| rendering | driver Windows | d3d12 | |

L'editor riscrive `project.godot` quando salva: cambiano formattazione e ordine, e i valori uguali al default possono sparire (è successo con `locale/fallback="en"`). È normale: modificare questo file preferibilmente dall'editor (Progetto → Impostazioni progetto).

### 10.2 Build C#

```mermaid
flowchart LR
    A["shared, frontend, levels, dev<br/>**/*.cs"] --> B["dotnet build<br/>(The Pale Stitch.csproj)"]
    S["Godot.NET.Sdk 4.7.2<br/>da NuGet"] --> B
    G["Godot.SourceGenerators"] --> B
    B --> C[".godot/mono/temp/bin/Debug/<br/>The Pale Stitch.dll"]
    C --> E["Editor e gioco<br/>caricano la DLL"]
```

- L'SDK `Godot.NET.Sdk/4.7.2` viene scaricato da NuGet alla prima compilazione, insieme alle librerie `GodotSharp`.
- I **generatori di codice** di Godot scrivono, per ogni classe `partial`, il codice che collega proprietà `[Export]`, segnali e metodi al motore.
- Il risultato va in `.godot/mono/temp/`, non in `bin/` e `obj/` come in un progetto .NET normale.
- Gioco e test compilano per `net10.0` (C# 14). `global.json` alla radice del repository richiede l'SDK 10 (10.0.100 o successivo nella stessa versione) per il gioco e per i test.
- I test (`tests/ThePaleStitch.Tests`) sono un progetto .NET separato, fuori dalla cartella del progetto Godot: Godot compila tutto il C# che trova sotto `thepalestitch_project/`, e i test non devono finire nel gioco.
- Godot compila da solo quando si avvia il gioco (F5) e quando si preme il martello. Se la compilazione fallisce, le scene si aprono ma gli script non vengono collegati: è quello che succedeva prima di installare l'SDK 10.

### 10.3 Pipeline della localizzazione

```mermaid
flowchart LR
    CSV["localization/strings.csv<br/>keys,en,it"] -->|import automatico| T1["strings.en.translation"]
    CSV --> T2["strings.it.translation"]
    T1 & T2 --> PG["project.godot<br/>locale/translations"]
    PG --> TS["TranslationServer"]
    TS -->|"auto-translate dei Label/Button"| UI["Interfaccia"]
    TS -->|"Tr(chiave) nel codice"| UI
```

---

## 11. Decisioni architetturali

Registro sintetico delle decisioni prese finora (formato ADR: contesto, decisione, conseguenze).

| ID | Decisione | Motivo | Conseguenze |
|---|---|---|---|
| ADR-001 | C# invece di GDScript | Richiesta del progetto (Godot .NET); tipizzazione forte, strumenti .NET | Serve l'SDK .NET; build obbligatoria prima di eseguire; nessuna esportazione Web |
| ADR-002 | Mondo 3D con camera isometrica ortografica | La prima persona usa la stessa scena; luci e ombre reali | Gli edifici possono coprire il personaggio (CR-001); più costo di rendering di un 2D |
| ADR-003 | Video iniziale in-engine | Modificabile, localizzabile, leggero | Qualità visiva legata agli asset 3D |
| ADR-004 | Luce di gioco calcolata con raycast, separata dal rendering | Deterministica, economica, regolabile | Può non coincidere con ciò che si vede: va tarata a mano |
| ADR-005 | Bus dei rumori statico (pub/sub) | Chi fa rumore non conosce chi ascolta | Gli iscritti devono disiscriversi; nessun ordine garantito tra ascoltatori |
| ADR-006 | Testi solo come chiavi, tradotti da CSV | Due lingue dal primo giorno | Ogni testo nuovo richiede una riga nel CSV |
| ADR-007 | Catalogo del personaggio come codice C# | Semplice e tipizzato in fase di bozza | Un game designer non può modificarlo dall'editor (CR-009) |
| ADR-008 | Navmesh calcolato all'avvio del livello | Muri spostati nell'editor vengono rispettati senza passaggi manuali | Costo all'avvio che cresce con il livello (CR-016) |
| ADR-009 | Geometria graybox con `StaticBody3D` + `BoxMesh` | Collisioni affidabili per raycast e navmesh | Da sostituire con modelli veri |
| ADR-010 | Formule del gameplay in classi pure (`Rules`), senza tipi di Godot | Testabili senza avviare il motore; una sola fonte per i numeri che la documentazione cita | Le classi di gioco delegano; serve disciplina per non reintrodurre formule sparse |
| ADR-011 | Test unitari con un esecutore minimo in stile xUnit, senza pacchetti | L'ambiente di sviluppo di Claude non raggiunge NuGet | Si passa a xUnit vero con la CI (CR-011) cancellando `Framework/` |
| ADR-012 | Banco di scenari in C# dentro il progetto Godot, eseguito senza finestra a `--fixed-fps 144` | Prova il comportamento reale delle scene, in tempo simulato e in modo deterministico | Il codice `Dev` è compilato nel gioco: si attiva solo in debug, va escluso dalle esportazioni |
| ADR-013 | Interpolazione fisica attiva; i nodi mossi a ogni frame la disattivano | Movimento fluido a qualsiasi frequenza dello schermo | Ogni nuovo nodo mosso in `_Process` deve impostare `PhysicsInterpolationMode = Off` |
| ADR-014 | Timer legati alla scena (`Timer` figlio) invece di `SceneTree.CreateTimer` per le azioni di un livello | Un timer dell'albero sopravvive al livello e può agire su una scena sbagliata (FIX-014) | Usare il metodo `After` o un `Timer` figlio |
| ADR-015 | Percezione per parti del corpo, con soglie e verdetti in `Rules/PerceptionRules` | La regola D-05 distingue busto e arti; i numeri vanno testati e documentati in un solo punto | Fino a nove raycast per guardia per tick: query riusata, nessuna allocazione; da misurare con più guardie (CR-017) |
| ADR-016 | Casualità delle guardie da un seme per tentativo (`RunSeed`), un generatore per attore | Sguardi imprevedibili per il giocatore ma ripetibili per i test e per riprodurre un caso segnalato (D-10) | Ogni nuova fonte di casualità di gioco deve passare da `RunSeed.For`, mai da `GD.Randf` |
| ADR-017 | Banco di giocabilità con un giocatore automatico che usa l'input vero | La difficoltà si misura (D-09) invece di giudicarla a sensazione | Il percorso di riferimento è una strategia scritta: va aggiornato quando cambia il livello |
| ADR-018 | Attori a componenti, cervello con metodo modello e stati polimorfici (§13.3–13.4); archetipi come risorse senza valori nel codice (§13.5, M1.4) | Varianti e nuovi nemici senza copiare l'intelligenza; numeri nell'editor | Fatto in M1.3: partite di riferimento identiche, banco 92 % come prima. I componenti non hanno callback propri: l'attore li scandisce in ordine fisso (determinismo). Decisioni D-16, D-17 |
| ADR-019 | Separazione `shared/`, `frontend/`, `levels/`, `dev/` verificata da test | Riuso tra scene; il prologo non contamina il condiviso | Fatta in M1.2 (CR-029, CR-032); decisione D-18 |
| ADR-020 | Percezione per contratto (`IPerceivable`) e bus di eventi tipizzati (`GameEvents`) per HUD e livello | Le guardie potranno vedere cadaveri, porte, alleati; l'HUD non cresce con il numero di attori; nessun ciclo tra namespace | Eventi statici: ascoltatori in `_EnterTree`/`_ExitTree`; gli eventi portano valori, mai decisioni di gioco (G2). Fatto in M1.5 (CR-010) |
| ADR-021 | Scena di gioco e scena visiva separate per ogni livello: la scena di gioco (corpi, collider, luci di gioco, aree, marcatori, componenti) istanzia in fondo una `<livello>_visual.tscn` come nodo `Visual` (mesh, CSG di resa, `WorldEnvironment`, particelle, decal) | Navmesh, sensore di luce e rumori leggono solo i collider (ADR-004, ADR-008): la resa può cambiare senza cambiare il gioco; le corsie Livelli e Resa lavorano su file diversi (M1.8, scelta S1) | Fatto in M1.8 per il prologo, a partite di riferimento invariate (A2). `SceneSeparationTests` lo controlla per ogni `.tscn` di `levels/`; spostare un muro vuol dire spostarlo in due scene (Guida §26.11). I nodi delle scene istanziate (giocatore, guardia) restano fuori fino a M3 (CR-043) |
| ADR-022 | Due cicli di vita: **dati globali dell'applicazione** (archetipi, profili, modelli, difficoltà: caricati una volta, vivi per tutto il gioco, mai liberati né ricaricati) e **oggetti di scena** (attori, componenti, geometria: nascono e muoiono con la scena); **un'unica porta** per i cambi di scena, `SceneRouter`, che prima di caricare svuota la coda dei finalizzatori (§13.11) | Incidente del 12 dicembre 2026 in M1.7: crash fatale di Godot .NET (`gchandle.is_released()`, guardia senza archetipo) per una corsa tra il GC e la cache delle risorse su una risorsa C# ricaricata. Principio del committente, stesso giorno | Nessun `Dispose`/`using`/`Free` su ciò che non si possiede; nessun riferimento da un globale a un oggetto di scena; cambio di scena solo da `SceneRouter` (test d'architettura); scenario di regressione che apre la finestra del GC. Correzione nel router in M1.7 (passo 3b); residenza dei dati globali in `Core.ResidentResources` in M1.7 (passo 3d), approvata dal committente |
| ADR-023 | **Tentativo del livello e sezioni dichiarate**: il ciclo di un tentativo (seme, maschera del suono, cottura della navigazione, allarme, ripartenza) è il componente `LevelAttempt`, primo figlio della radice di ogni livello; una sezione è uno stato di inizio dichiarato (`LevelSection` con `Id`), da cui un tentativo può partire con `RequestedSection` (una stringa, ADR-022) | Il ciclo era copiato in `PrologueLevel` e `GroupYard` (rilievo C-1 della verifica del 12 dicembre); i punti di controllo (M2.6) e il banco per sezioni (M2.5) servono uno stato di inizio dichiarato e deterministico (G-3) | Fatto in M2.4 (passo 1) a partite di riferimento invariate: `_EnterTree` del tentativo prima di ogni attore, reset e cottura al `ready` della radice. Lo script del livello non chiama più `RunSeed.Begin`, `NoiseBus.Reset`, `BakeNavigationMesh`, `Restart`. `dev/LoadYard.cs` resta com'è (l'allarme non finisce il tentativo). **Nota (M2.7, CR-050):** `Fail()` chiude il tentativo come l'allarme ma senza attore (`Caught(null)`), `RestartFade` rende configurabile la dissolvenza della ripartenza (0,7 s per difetto, la stessa di prima), `LeaveTo(scena, sezione, dissolvenza)` passa a un'altra scena della stessa partita con `RequestedSection` e `SceneRouter.GoTo` **senza** cancellare il salvataggio (che `End()` cancella): la sezione della scena d'arrivo è un punto di controllo nuovo e sovrascrive lo slot. I livelli esistenti non cambiano. `LeaveTo` ricorda anche la scena (`RequestedScene`): un livello di un'altra scena ignora la richiesta, che si azzera comunque; chi imposta solo `RequestedSection` (scenari, banchi) resta come prima |
| ADR-024 | Punti di controllo come **stato di sezione in memoria**: ogni `LevelSection` dichiarata del tentativo del livello (ADR-023) è un punto di controllo; `Core.Checkpoints` tiene la sezione raggiunta (scena, id, ordine) per la partita corrente; la ripartenza dopo una cattura riparte da lì, ogni altro cambio di scena la dimentica | D-12 (nessun salvataggio libero), D-41 (stato di inizio sezione in memoria, nessun file), G-3 (stato di inizio dichiarato, non un'istantanea), ADR-022 (nessun globale che tiene oggetti di scena); arbitrato del PM del 13 dicembre 2026 con M2.4: un solo contratto di sezione | La scena si ricarica intera e il giocatore parte dal marcatore: le guardie ripartono dal loro inizio; il seme resta nuovo per tentativo, la coppia (seme, sezione) riproduce il tentativo ed è l'inizio del banco per sezioni (M2.5). Il file di «Riprendi» (M6) salverà lo stesso `SectionStart`. Fatto in M2.6 |
| ADR-025 | **Tratteggio dalla luce sommata con un passaggio a schermo** (D-42): i materiali del mondo e del personaggio (`shared/render/hatch.gdshader`) non disegnano colori ma scrivono nel buffer opaco la luce che misurerebbe il `LightSensor` (pavimento d'ambiente più la somma delle luci del gruppo `stealth_light`, con la curva `(1 − d/r)²` e i pesi del sensore, l'ombra dal motore), la parte calda e il codice di palette; un passaggio a schermo (`hatch_screen.gdshader`) traduce la luce **sommata** in tono e tratto con le soglie di `PerceptionRules` (`HatchRules`), con il personaggio a tratto rado e contorno costante | Prova tecnica della revisione 3 di M2.1 (rilievo R-1 della verifica del 12 dicembre): il candidato (a), soglie dentro `light()`, vede una luce alla volta e dà «penombra» dove due penombre sommate sono «luce» per il sensore (`HatchRulesTests`); il (b) concorda con il sensore per costruzione | Le luci che non sono di gioco non illuminano nulla (R1); gli attori non proiettano ombre (il sensore si ferma solo sul layer del mondo); nebbia di zona nel passaggio a schermo, non volumetrica. Confronto a pixel (A2 con finestra) sul PC del committente; nel cloud la prova gira con il renderer Compatibility su llvmpipe come indicazione. Fatto in M2.1 (passo 2) |

---

## 12. Qualità e rischi

| Attributo | Stato | Riferimenti |
|---|---|---|
| Correttezza | M0, iterazione 1: 12 difetti corretti, compreso FIX-014 trovato dal banco di scenari. Iterazione 2: FIX-015 (navigazione) trovato e corretto; restano FIX-007 e FIX-013 | [Backlog](../BACKLOG.md) |
| Testabilità | 127 test unitari (18 d'architettura, 37 sui valori degli archetipi); 89 controlli negli scenari, compreso il banco di giocabilità con le partite di riferimento; un comando di verifica unico | CR-011, CR-027, Guida §29 |
| Manutenibilità | Codice documentato; formule e layer centralizzati; resta il ciclo Player↔LevelKit | CR-010 |
| Prestazioni | Nessun problema con un livello piccolo. Punti da sorvegliare: 7 punti × luci nel sensore, fino a 9 raycast per guardia per tick, percorso della guardia ricalcolato a ogni tick, navmesh all'avvio | FIX-013, CR-016, CR-017 |
| Fluidità visiva | Interpolazione fisica attiva, misurata dallo scenario `motion_is_smooth_at_144hz` | FIX-002 |
| Portabilità | Windows verificato; Linux verificato in fase di sviluppo; Web non supportato da Godot .NET | — |
| Accessibilità | Nessun supporto gamepad, nessuna rimappatura tasti, nessuna opzione di testo | CR-013, NTH-001, NTH-002 |

---

## 13. Architettura obiettivo

Questa sezione descrive la struttura verso cui il codice converge con la milestone M1 ([Roadmap](../ROADMAP.md)). Le sezioni 1–12 descrivono il codice com'è oggi; questa descrive com'è *destinato* a diventare, e i guardrail G4–G7 che ogni modifica deve rispettare.

### 13.1 Il problema di partenza

**Stato (28 novembre 2026).** I §13.3 e §13.4 sono realizzati (M1.3), il §13.5 per la guardia (M1.4); il §13.6 (M1.5: `IPerceivable`, `GameEvents`); restano le dinamiche di gruppo (§13.7, M1.7) e il kit di livello (§13.8, M1.8).

Fino a M1.2 `Watchman.cs` (circa 570 righe) conteneva, in una sola classe: i sensi (vista per parti, periferia, presenza, udito), il sospetto, lo sguardo con preavviso, gli sguardi spontanei, la macchina a stati, il movimento con la navigazione, la lanterna e il segno sopra la testa. Funziona ed è testato, ma:

- per fare un mercenario che vede come la guardia ma combatte, bisognerebbe copiarla o riempirla di `if`;
- uno zombie che sente meglio e vede peggio cambierebbe numeri sparsi nell'Inspector di ogni istanza;
- la guardia conosce direttamente `PlayerController`: non può accorgersi di un cadavere, di una porta aperta o di un'altra guardia in allarme;
- `PrologueLevel` mescola regole generiche (campana, serratura, tutorial) e fatti del prologo.

### 13.2 Livelli dell'architettura

```mermaid
flowchart TB
    subgraph Scene["Scene specifiche (levels/)"]
        Prologue["levels/prologue<br/>scena, script del livello,<br/>marcatori, sceneggiatura"]
        Chapter["levels/capitolo-1 …"]
    end
    subgraph Shared["Condiviso (shared/)"]
        LevelKit["LevelKit<br/>PatrolRoute, SearchPointSet,<br/>AmbientNoiseSource, Trigger,<br/>ObjectiveTracker, LevelExit"]
        Actors["Actors<br/>Actor + componenti,<br/>Brain e stati, archetipi"]
        Senses["Senses<br/>LightSensor, NoiseBus,<br/>IPerceivable, StimulusBus"]
        Events["GameEvents<br/>eventi tipizzati per HUD e livello"]
    end
    subgraph Pure["Puro (nessun tipo Godot)"]
        Rules["Rules<br/>StealthRules, PerceptionRules,<br/>AwarenessRules, CharacterRules"]
    end
    Prologue --> LevelKit & Actors & Events
    Chapter --> LevelKit & Actors & Events
    LevelKit --> Actors & Senses & Events
    Actors --> Senses & Rules & Events
    Senses --> Rules
```

**Regola delle dipendenze** (verificata dal test d'architettura, CR-029): una freccia può andare solo verso il basso. `Rules` non usa Godot. Nessun file sotto `shared/` nomina una scena, un livello o un nodo del prologo. Una scena può usare tutto il condiviso.

### 13.3 L'attore a componenti

Un **attore** è un `CharacterBody3D` che ospita dei **componenti**: nodi figli, ognuno con una sola responsabilità, che si trovano a vicenda per interfaccia. Le capacità si montano e smontano nella scena, senza ereditarietà (G6).

```mermaid
classDiagram
    class Actor {
        <<CharacterBody3D>>
        +ArchetypeDef Archetype
        +Get~T~() T
    }
    class PerceptionComponent {
        +SenseProfile Profile
        +Sense(dt) Percepts
    }
    class AwarenessComponent {
        +float Suspicion
        +float Unrest
        +AlertLevel Level
        +See(Percepts, dt)
        +PassTime(dt)
        +OnInvestigationStarted()
        +OnGlimpse()
        +OnInvestigationEnded(searchAt)
        +Settle(dt)
    }
    class GazeComponent {
        +LookPhase Phase
        +React(point, hold) bool
        +Glance(dt, n, places, radius)
    }
    class LocomotionComponent {
        +MoveTo(point, speed)
        +Stop()
    }
    class LightCarrierComponent {
        +Raise()
        +Lower()
    }
    class Brain {
        <<abstract>>
        +Tick(dt)
        #Perceive()
        #Appraise()
        #Decide() State
        #Act()
    }
    class State {
        <<abstract>>
        +Enter() Tick() Exit()
    }
    Actor *-- PerceptionComponent
    Actor *-- AwarenessComponent
    Actor *-- GazeComponent
    Actor *-- LocomotionComponent
    Actor *-- "0..1" LightCarrierComponent
    Actor *-- Brain
    Brain o-- State
    Brain <|-- WatchBrain
    WatchBrain <|-- SentryBrain
    Brain <|-- UndeadBrain
    State <|-- PatrolState
    State <|-- InvestigateState
    State <|-- SearchState
    State <|-- AlarmState
```

| Componente | Responsabilità | Oggi in |
|---|---|---|
| `PerceptionComponent` | Vista per parti (focale, periferia), presenza, udito; produce dei **percetti** (`Percept`: chi, dove, quale parte, salienza, quale senso). Vista, presenza e contatto dentro la fascia verticale del profilo (M2.9, D-43), con `RaiseGaze`/`LowerGaze` per lo sguardo alzato | `Watchman.Sense`, `OnNoise` |
| `AwarenessComponent` | Sospetto e **livello di allerta** (CR-025, D-07: calmo, inquieto, sospettoso, in caccia); regole in `Rules/AwarenessRules` | `Watchman.Suspicion` |
| `GazeComponent` | Preavviso, scatto, sguardi spontanei con il seme; frequenza governata dall'allerta | `Watchman.React`, `Glance` |
| `LocomotionComponent` | Navigazione, velocità, rotazione; percorso aggiornato solo quando la meta cambia (FIX-013) | `Watchman.StepTowards`, `Face` |
| `LightCarrierComponent` | Lanterna: alzarla durante il preavviso, abbassarla, spegnerla | `Watchman.UpdateLantern` |
| `Brain` | Il "modo di pensare": sceglie lo stato in base ai percetti e all'allerta | `Watchman._PhysicsProcess` e lo `switch` |
| `MarkComponent` (presentazione) | `?` e `!` sopra la testa, ascoltando gli eventi | `Watchman.UpdateMark` |
| `AlliesComponent` (M1.7) | Il posto dell'attore nella rete d'allarme della sua fazione: grida, grida dei compagni in attesa del passo successivo, compagni visti perlustrare (§13.7) | nuovo |

**L'allerta a livelli (5 dicembre 2026, M1.6, CR-025, D-07).** L'allerta vive in `AwarenessComponent`, con le regole pure in `Rules/AwarenessRules` (`AlertLevel`, parte del tempo, parte degli eventi, livello, esponente degli sguardi, intensità degli effetti). Il componente non ha un `_PhysicsProcess`: il cervello lo fa avanzare dentro il suo passo.

```
Brain.Tick(dt)
    Perception.Acquire()
    Awareness.PassTime(dt)               ← nuovo: parte del tempo (nessuna casualità)
    Gaze.Prime(Awareness.GlanceExponent) ← l'esponente sostituisce il booleano «inquieto»
    Perceive · Appraise · Decide · Idle  ← gli eventi nascono qui (vedi sotto)
    Act
Actor._PhysicsProcess: dopo il passo, GameEvents.AlertLevel(attore, livello) se il gradino è cambiato
```

Dal M1.7 (§13.7) la rete d'allarme aggiunge due chiamate fuori da `Brain.Tick`, il cui ordine non cambia: `WatchBrain.Perceive` legge prima le notizie dei compagni (`AlliesComponent.TakeShout`, `SpotSearchingCompanions`) e poi i sensi; `Actor._PhysicsProcess`, dopo i presentatori, chiama `Allies.AfterStep()` (stato visibile del passo e grido).

| Evento | Chiamata | Da dove |
|---|---|---|
| Inizio di un'indagine dalla ronda | `Awareness.OnInvestigationStarted()` | `WatchBrain.Investigate` |
| Scatto di testa per qualcosa di percepito | `Awareness.OnGlimpse()` quando `Gaze.React` restituisce `true` | `Brain.LookAt` |
| Fine dell'indagine (picco ≥ `SearchAt` o ≥ `HuntAt`) | `Awareness.OnInvestigationEnded(SearchAt)` | `InvestigateState` → `WatchBrain.EndInvestigation` |
| Ronda tranquilla | `Awareness.Settle(dt)` | `WatchBrain.Idle` |

Gli effetti si leggono dal livello, sempre attraverso il componente: `PerceptionComponent.ViewHalfAngleDegrees` (cono), `AwarenessComponent.FocalGain` (vista), `WatchBrain.PatrolWait` e `PatrolSpeed` (ronda), `GlanceExponent` (sguardi). I numeri sono in `AwarenessProfile` e nelle tre `AlertLevelProfile` (§13.5); i moltiplicatori della difficoltà in `Actor.Pace`. L'evento `GameEvents.AlertLevelChanged` è per il livello e gli strumenti: l'HUD non lo ascolta (D-07b, regola A10 in `ArchitectureTests`). Due metodi di sviluppo, `ForceLevel(AlertLevel?)` e `FreezeTime(bool)`, servono solo a `dev/`. Dettagli e numeri: [Guida §22.7](TECHNICAL_GUIDE.md#227-lallerta-a-livelli-m16-cr-025-d-07).

### 13.4 Il cervello: metodo modello e stati polimorfici

`Brain` fissa lo **scheletro** del ragionamento, uguale per ogni attore non stupido (G3):

```csharp
public abstract partial class Brain : Node
{
    public void Tick(float dt)              // template method: non si sovrascrive
    {
        Percepts p = Perceive(dt);          // i sensi dicono cosa c'è
        Appraise(p, dt);                    // la consapevolezza decide quanto preoccuparsi
        State next = Decide(p);             // l'archetipo sceglie che cosa fare
        if (next != Current) Switch(next);
        Current.Tick(dt);                   // lo stato agisce
    }

    protected virtual Percepts Perceive(float dt) => Perception.Sense(dt);
    protected virtual void Appraise(Percepts p, float dt) => Awareness.Apply(p, dt);
    protected abstract State Decide(Percepts p);   // il punto di variazione principale
}
```

- **Gli stati sono classi** (`PatrolState`, `InvestigateState`, `SearchState`, `HuntState`, `AlarmState`…) riusabili tra archetipi e testabili da soli. Quelli che spazzano un nascondiglio con la lanterna (perlustrazione, tappe della ronda estesa, caccia) condividono `WatchState.SweepAt`.
- **Un attore può non avere allerta (M2.8).** `SleeperBrain` usa lo stesso `Brain.Tick`, ma `Awareness` è nullo: l'archetipo ha un `SleepProfile` al suo posto e i due campi si escludono. `Brain.Doubtful` accende il `?` senza passare dal sospetto; `Actor.Attentive` dice se i rumori gli arrivano. Per la ronda valgono i valori di sempre.
- **Il livello d'allerta sceglie il giro (M1.6, CR-026).** «Il giro» non è uno stato solo: da *calmo* a *sospettoso* è `PatrolState` (da *sospettoso* con le tappe extra ai nascondigli vicini a ogni punto), *in caccia* è `HuntState`. La scelta sta in `WatchBrain`, non negli stati: `Idle` (nel passo di ronda o di caccia) chiama `FollowLevel`, che passa all'altro stato **al primo passo** in cui il livello lo chiede; il ritorno dal giro dopo indagine o perlustrazione (`BackToPatrol`) sceglie allo stesso modo. Scendendo dalla caccia la ronda riprende dal punto più vicino. Così l'ordine di `Brain.Tick` non cambia e il livello forzato (`AwarenessComponent.ForceLevel`, solo sviluppo) pilota anche ronda estesa e caccia.
- **Geometria della ricognizione** in `shared/rules/ReconRules.cs`, pura e con test: nascondigli entro un raggio in ordine di distanza, rotazione delle tappe, ciclo della caccia (il più vicino non ancora visitato), arrotondamento dei conteggi scalati. `WatchBrain` calcola al `Setup` i candidati di ogni punto di ronda (il raggio effettivo è fisso per il tentativo) e prealloca i buffer del ciclo: nessuna allocazione per passo.
- **`WatchBrain`** è il cervello della ronda umana di oggi. **La sentinella non ha un cervello suo** (M1.7, scelta S1): è un `WatchBrain` il cui archetipo dichiara `Duty = Post`. `WatchBrain.KeepsPost` (vero se l'archetipo dice `Post` o se l'istanza forza `Watchman.Sentry`, che vince quando è vero) fa restare `PatrolState` al posto e spegne la caccia (`Hunts`); `Decide` è lo stesso della ronda. Un `SentryBrain` servirà solo se una sentinella dovrà decidere in modo diverso, non solo restare al posto.
- Un archetipo nuovo aggiunge stati suoi (`ChargeState` per il berserk, `SummonState` per il Negromante, `SwarmState` per lo zombie) e riusa gli altri.

### 13.5 Archetipi come dati

I numeri di un tipo di attore stanno in **risorse dell'editor** (`[GlobalClass]`, file `.tres`), non nell'Inspector di ogni istanza (G4).

**Stato (28 novembre 2026, M1.4).** Fatto per la guardia: `shared/actors/archetypes/` contiene le classi (`SenseProfile`, `AwarenessProfile`, `GazeProfile`, `ArchetypeDef`) e i file `watch_senses.tres`, `watch_awareness.tres`, `watch_gaze.tres`, `watchman.tres`. `Actor.Archetype` è esportato; i componenti leggono dal vivo dal profilo (`Perception.Profile`, `Gaze.Profile`…). Le classi non hanno valori predefiniti: i numeri esistono solo nei `.tres`. `ArchetypeDef.Validate` controlla presenza e intervalli all'avvio e nello scenario `archetypes_are_valid`; un test d'architettura vieta `[Export]` numerici nei componenti e nei cervelli. Per ora la scena del corpo e la classe del cervello restano nella scena `Watchman.tscn`, non nell'archetipo: si aggiungeranno quando ci sarà un secondo corpo (M3, M4).

**Il modo di presidiare e la lanterna (12 dicembre 2026, M1.7, S1).** `ArchetypeDef.Duty` (`GuardDuty`: `Patrol` = 1, `Post` = 2) dice se l'attore fa la ronda dell'istanza o resta al posto in cui è stato messo; `Unset` (0) è il valore di un file senza il campo e la validazione lo rifiuta, così il modo viene sempre dal `.tres`. `ArchetypeDef.CarriesLantern` dice se l'attore porta la lanterna della scena del corpo: se è falso, `LightCarrierComponent` la nasconde all'avvio (il sensore di luce ignora le luci nascoste) e `LanternRaise` deve essere 0. Con questi due campi la sentinella è **solo dati**: `sentry.tres` (con `sentry_senses.tres`, `sentry_gaze.tres` e `watch_awareness.tres`) accanto a `watchman.tres`, stessa scena `Watchman.tscn`, stesso `WatchBrain`. La fazione (`Faction`) arriva con la rete d'allarme (§13.7).

**Fazione e grido (12 dicembre 2026, M1.7, S2).** `ArchetypeDef.Faction` (`Faction`: `Watch` = 1) dice chi sono i compagni dell'attore: si sentono le grida, si vedono perlustrare, si ignorano i passi. Come per `Duty`, `Unset` (0) è il valore di un file senza il campo e la validazione lo rifiuta. `ArchetypeDef.ShoutRadius` è il raggio in aria libera del grido, in metri (validato fra 1 e 60). Oggi `watchman.tres` e `sentry.tres` sono entrambi `Watch`, con grido a 14 m.

| Risorsa | Contenuto | Esempio |
|---|---|---|
| `SenseProfile` | Coni focale e periferico, raggio di riconoscimento, presenza, guadagni, udito | `watch_senses.tres`, `undead_senses.tres` (vede poco, sente molto, nessuna presenza) |
| `AwarenessProfile` | Soglie dei livelli di allerta, velocità di salita e discesa; referenzia gli effetti di ogni livello (`AlertLevelProfile`, M1.6) | `watch_awareness.tres`, `watch_alert_restless.tres`, `watch_alert_suspicious.tres`, `watch_alert_hunting.tres` |
| `GazeProfile` | Preavviso, velocità dello scatto, media degli sguardi | `watch_gaze.tres` |
| `ArchetypeDef` | Riunisce i profili, la scena del corpo, il cervello da usare, le velocità | `watchman.tres`, `sentry.tres`, `mercenary.tres` |

Un'istanza nella scena dice solo **quale archetipo** è e **dove** fa la ronda. Due guardie identiche condividono la stessa risorsa; una variante è una copia della risorsa con qualche numero diverso.

**Archetipi più profilo di difficoltà (5 dicembre 2026, M1.6, D-22).** I numeri di un archetipo sono **valori base**: quelli di *normale* a fine gioco. Sopra di loro c'è un **profilo di difficoltà**, `DifficultyDef` in `shared/core/difficulty/` (`difficulty_novice.tres`, `difficulty_normal.tres`, `difficulty_hard.tres`), con due serie di fattori, d'inizio e di fine gioco. Il profilo sta in `Core` perché è un numero della partita, non di un attore; `Core` non conosce `Actors` (regola in `ArchitectureTests`), e sono gli attori a leggere `Core`.

```
GameState.Difficulty  ─┐
GameState.Progression ─┴─► DifficultyRules.Resolve (Rules, puro) ─► Actor.Pace (DifficultyFactors, immutabile)
                                                                          │
                     valore base (archetipo) × fattore (Actor.Pace) ◄─────┘  nei componenti
```

**Risoluzione per tentativo.** `Brain.Attach` fa risolvere all'attore i fattori effettivi (`Actor.ResolvePace`) prima di `Setup`: una volta sola, all'ingresso dell'attore nella scena. I componenti leggono i moltiplicatori da `Actor.Pace` e i valori base dal profilo dell'archetipo; non rileggono mai `GameState`. Così un cambio di difficoltà o di avanzamento vale dal tentativo successivo, i numeri non cambiano dentro un tentativo e il determinismo (G8) resta intatto. Tabella dei fattori e come se ne aggiunge uno: [Guida §22.8](TECHNICAL_GUIDE.md#228-difficoltà-e-avanzamento-m16-d-22).

### 13.6 Il contratto della percezione

**Stato (28 novembre 2026, M1.5).** Fatto: `shared/senses/IPerceivable.cs` (estende `IBodyPoints` del sensore di luce; gruppo `perceivable`), implementata da `PlayerController`. `PerceptionComponent.Target` è un `IPerceivable`. I test d'architettura vietano `ThePaleStitch.Player` in `shared/actors`, `shared/senses`, `shared/level_kit` e `shared/ui`. Per ora i sensi seguono un solo bersaglio, il primo del gruppo: più bersagli arriveranno con il primo oggetto percepibile che non è il giocatore (CR-005).

La guardia oggi conosce `PlayerController`. Nell'architettura obiettivo conosce solo **cose percepibili**:

```csharp
public interface IPerceivable
{
    PerceivableKind Kind { get; }                   // Intruder, Corpse, OpenDoor, Ally, Light…
    IReadOnlyList<PerceptionPoint> Points { get; }  // punti con parte del corpo, busto/arto, posizione
    float Salience(int point);                      // 0..1, luce × costume × andatura
    bool Moving { get; }
}
```

- Il giocatore la implementa con i sette punti di oggi; con lo scheletro (M3) i punti si legano alle ossa (G7).
- Un cadavere (CR-005) la implementa senza movimento; una guardia alleata in allarme la implementa con `Kind = Ally` e uno stato visibile.
- Lo stesso vale per l'udito: i rumori restano sul `NoiseBus`, a cui si aggiungono richiami e grida delle guardie (CR-034).

**La fascia verticale (13 dicembre 2026, M2.9, D-43).** Il contratto fra sensi e percepibili è in 3D per l'altezza: vista, presenza e contatto considerano un punto solo se `PerceptionRules.InBand(dy, sotto, sopra)`, con `dy` misurato dagli occhi e i bordi da `SenseProfile.VerticalBand` (±2 m); il controllo viene prima del raggio. Le distanze e i coni restano in pianta. L'udito no: resta in 3D, attenuato dai muri. Lo **sguardo alzato** è un contratto del componente, `RaiseGaze(sopra)`/`LowerGaze()`: lo usa uno stato (M2.7, la lanterna alzata verso i tetti) con il numero della propria risorsa; il componente non sa perché. Le **tappe per piano** (S2) sono il gemello nel cervello: `ReconRules.SameStorey(dy, StoreyTolerance)` accompagna ogni arrivo e ogni raggio di perlustrazione. Dettagli: [Guida §22.2](TECHNICAL_GUIDE.md#222-il-campo-visivo-cono-focale-e-periferia) e §22.6.

### 13.7 Dinamiche di gruppo

Un servizio di scena, `AlertNetwork`, collega gli attori di una fazione:

- chi entra in allarme **grida** (un rumore di tipo `Voice` sul `NoiseBus`); chi lo sente passa a *in caccia* e va verso il punto;
- una guardia che **vede** un'altra guardia indagare o perlustrare alza la propria allerta (contagio dell'inquietudine);
- coordinamento minimo per la perlustrazione: due guardie non controllano lo stesso nascondiglio.

Nessuna guardia "sa" per telepatia: tutto passa da sensi e rumori, quindi resta leggibile e sfruttabile dal giocatore.

**Stato (12 dicembre 2026, M1.7, CR-034; scelte S2, S3, S6).** Fatti i primi due punti, con le regole approvate: chi sente il grido sale **almeno a *sospettoso*** (non a *in caccia*), il contagio a vista vale **un gradino fino a *sospettoso***. Il coordinamento della perlustrazione resta da fare.

```
AlertNetwork (statico, shared/actors)        registro per fazione: Of(faction), AreCompanions(actor, source)
    ▲ Join in _EnterTree / Leave in _ExitTree
AlliesComponent (nodo "Allies" di Watchman.tscn)
    AfterStep()               chiamato da Actor._PhysicsProcess dopo cervello, movimento e presentatori:
                              pubblica lo stato visibile del passo; grida se GroupRules.Shouts(...)
    Receive(noise)            dal PerceptionComponent: grido di un compagno, tenuto per il passo successivo
    TakeShout(out noise)      da WatchBrain.Perceive: il grido più vicino arrivato prima di questo passo e udibile da qui
    SpotSearchingCompanions() da WatchBrain.Perceive: compagni visti perlustrare, uno per episodio
GroupRules (shared/rules, puro)               Shouts, LevelAfterShout/Sight, EventsAfterShout/Sight, Ignores
```

| Meccanismo | Come funziona | Dove |
|---|---|---|
| **Grido** (S2) | All'ingresso *in caccia* (dal basso) o all'allarme, una volta per passo: `NoiseBus.Emit(posizione, ShoutRadius, Voice, attore)`. È un rumore come gli altri: maschera ambientale, muri che lo smorzano, anello sul terreno | `AlliesComponent.AfterStep`, `GroupRules.Shouts` |
| **Ascolto del grido** | Il `PerceptionComponent` non passa al cervello la `Voice` di un compagno (`AlertNetwork.AreCompanions`: un altro `Actor` della stessa `Faction`): la consegna ad `AlliesComponent`, che la tiene col numero del passo fisico. La propria voce si ignora come ogni proprio rumore (`noise.Source == attore`). Al passo successivo `WatchBrain.Perceive` chiede il grido più vicino udibile **dalla posizione di allora** (`NoiseBus.CanHear`), poi: indagine sul **punto del grido** (o, in caccia, il punto diventa il prossimo nascondiglio da controllare, `HuntState.Call`), scatto della testa con il preavviso (D-06), livello almeno *sospettoso* (`GroupRules.EventsAfterShout`, per ultimo). Il sospetto non cambia: la guardia non ha percepito l'intruso | `PerceptionComponent.OnNoise`, `AlliesComponent.TakeShout`, `WatchBrain.AnswerShout` |
| **Contagio a vista** (S3) | Ogni attore pubblica alla fine del passo dove ha gli occhi e se è in indagine, perlustrazione o caccia (con un numero d'episodio); tiene anche lo stato del passo prima. Chi guarda legge **sempre lo stato del passo precedente** del compagno. Se il compagno perlustra, è nel cono focale (angolo e portata del livello attuale) e un raggio dagli occhi agli occhi non trova muri, il livello sale di un gradino fino a *sospettoso* (`GroupRules.EventsAfterSight`); una volta per compagno e per episodio. Da *sospettoso* in su non si cerca nemmeno (nessun raggio) | `AlliesComponent.SpotSearchingCompanions`, `PerceptionComponent.SeesInFocus` |
| **Passi dei compagni** (CR-015) | Un `Footstep` la cui sorgente è un compagno si ignora (`GroupRules.Ignores`); le grida no | `PerceptionComponent.OnNoise` |

**Determinismo (G8).** Ciò che viene da un compagno si usa nel `Perceive` del passo **successivo**, per tutti: il grido arrivato nel passo *n* si consuma solo in un passo > *n* (numero di `Engine.GetPhysicsFrames()`), l'udibilità si calcola al consumo dalla posizione d'inizio passo, e chi guarda un compagno legge il suo stato del passo prima, qualunque sia l'ordine dei `Tick`. Nessuna estrazione casuale, nessun `_PhysicsProcess` nel componente; l'ordine di `Brain.Tick` è invariato.

**Con una guardia sola non cambia nulla** (prologo, partite identiche). Il grido viene emesso lo stesso (il registro è vuoto di compagni): lo scarta il suo stesso `PerceptionComponent`, nessun altro lo ascolta tranne l'anello dei rumori (`NoiseRingSpawner`, solo grafica) e gli strumenti di `dev/`. Il contagio non lancia raggi senza compagni.

**Prestazioni (G9).** Nessuna allocazione per passo: la lista delle grida in arrivo e il dizionario degli episodi contati crescono solo alla prima occorrenza. Raggi nuovi: uno per compagno in perlustrazione, nel cono e non ancora contato (con la query riusabile dei sensi), più quelli di `NoiseBus.CanHear` (al più 3) per ogni grido udito, cioè di rado.

**Contratti (S6, A11).** `NoiseBus` e `GameEvents` non sono cambiati: il grido usa `Emit`/`Emitted`, la sorgente è `NoiseEvent.Source`. `AlertNetwork`, `AlliesComponent` e `GroupRules` non conoscono il giocatore né il bersaglio dei sensi e non estraggono numeri casuali: lo controlla `GroupArchitectureTests`. Dettagli e numeri: [Guida §22.9](TECHNICAL_GUIDE.md#229-la-rete-dallarme-grida-contagio-passi-dei-compagni-m17-cr-034).

### 13.8 Il livello come composizione

`PrologueLevel` si riduce a collegare componenti di livello riusabili (CR-014, prima parte fatta in M1.8):

| Componente | Prima di M1.8 | Da M1.8 |
|---|---|---|
| `PatrolRoute` | Nodo `PatrolRound` (`Node3D`) letto dalla guardia | Script sul nodo `PatrolRound`; contratto con la guardia invariato (`Node3D` con figli `Marker3D`) |
| `SearchPointSet` | Nodo `SearchPoints` | Script sul nodo `SearchPoints` |
| `AmbientNoiseSource` | La campana dentro `PrologueLevel` | Nodo `Bell` |
| `TutorialTrigger` | Le soglie sulla coordinata X in `PrologueLevel` | Sei aree sotto `Tutorial`, bordo ovest alla soglia di prima |
| `ObjectiveTracker` | Obiettivi in `PrologueLevel` | Nodo `ObjectiveTracker` |
| `LockInteraction` | La serratura in `PrologueLevel` | Script del nodo `MerchantDoor` |
| `LevelAttempt` | Seme, allarme, ripartenza, navigazione in `PrologueLevel` e `GroupYard` | Nodo `Attempt`, primo figlio della radice (M2.4, ADR-023); sezioni dichiarate per i punti di controllo (M2.6) |
| `InteriorZone`, `InteriorOpening` | — | Stanze e varchi degli edifici (M2.4): per i tetti che si scoperchiano (M2.3) e il suono che gira gli angoli (CR-002) |
| `LevelExit` | Fine livello in `PrologueLevel` | Componente del kit (M2.4): l'abbaino del mercante; il livello ascolta `Used` |
| `Checkpoint` | — | Da M2.6: zona d'innesco di una sezione dichiarata (ogni sezione è un punto di controllo, ADR-024); la memoria è `Core.Checkpoints` |
| `SlipEdge`, `BreakablePlank`, `FallZone` | — | Da M2.7: tegole, assi e caduta dei tetti; vedono del giocatore solo `IRoofWalker` |
| `ArrowPool`, `ArcherPost`, `RoofPursuit`, `RouteRunner` | — | Da M2.14: frecce, arcieri e inseguitori dei tetti; vedono del giocatore solo `IArrowTarget`, non sono attori e non hanno sensi (Guida §26.21). Da M2.15 `LaneArcher` e `BarrageArcher`, per le corsie del mercato (§26.22) |

Restano nel prologo solo i fatti del prologo: quale porta, quale sequenza di suggerimenti, quale sceneggiatura, quando finisce. Le regole del collegamento:

- **Eventi C# dei componenti, non `GameEvents`** (scelta S3 di M1.8): i componenti non conoscono HUD né giocatore; lo script del livello gira i loro eventi all'HUD e alla camera. `GameEvents` resta per ciò che attraversa i moduli (allarme, stato del giocatore).
- **Ordine nel passo fisico dichiarato nella scena**: ciò che influisce sul gioco avanza in `_PhysicsProcess` (FIX-007, Guida §21.7); dove due componenti dipendono l'uno dall'altro nello stesso passo (la campana deve aggiornare la maschera prima che la serratura emetta) lo fissa la `process_physics_priority` dei nodi, non la loro posizione o uno script (Guida §23.3).
- **Il kit funziona senza script di livello**: `dev/scenes/KitSmoke.tscn` e lo scenario `kit_works_without_a_level_script` lo provano.
- **Il tentativo è un componente** (M2.4, ADR-023): `LevelAttempt` è l'unico che chiama `RunSeed.Begin`, `NoiseBus.Reset`, `BakeNavigationMesh` e `SceneRouter.Restart` in un livello; lo script del livello ascolta `Caught` e `SectionStarted`. Una sezione è uno stato di inizio dichiarato (`LevelSection`), non un salvataggio: i punti di controllo di M2.6 sono sezioni richieste con `RequestedSection`. Da M2.7 un livello in più scene passa da una all'altra con `LeaveTo`, che usa `SceneRouter.GoTo` e `RequestedSection` e lascia il salvataggio al punto della scena d'arrivo; `Fail()` perde il tentativo senza un attore (una caduta).

- **Attori che arrivano a tempo** (M2.5): `TimedArrival` istanzia una scena di attori dopo un tempo scritto × il fattore di difficoltà `ScriptedGraceScale`, come proprio figlio; prima la scena di gioco non li contiene. Il kit non conosce `Actors` (`ArchitectureTests`): istanzia una `PackedScene` e solleva `Warned` e `Arrived`; il resto (sottotitolo, caccia) è del livello e degli attori. Lo stesso vale per il modo a martello della campana (`AmbientNoiseSource.Hammer`): un modo del componente, chiamato dal livello.

### 13.9 Struttura delle cartelle obiettivo

```
thepalestitch_project/
├── shared/                      tutto ciò che serve a più scene
│   ├── actors/                  Actor, componenti, Brain e stati
│   │   ├── archetypes/          watchman.tres, sentry.tres, …
│   │   └── bodies/              sotto-scene visive degli attori (watchman_visual.tscn; modelli in M3)
│   ├── senses/                  LightSensor, NoiseBus, IPerceivable
│   ├── audio/                   suono che si sente: sintesi, banca, SoundBoard (M2.10)
│   ├── level_kit/               PatrolRoute, SearchPointSet, trigger, …
│   ├── player/                  PlayerController, CameraRig
│   ├── rules/                   regole pure (compilate anche dai test)
│   ├── ui/                      HUD, pausa, temi, shader
│   └── core/                    GameState, SceneRouter, RunSeed, GameEvents
├── levels/
│   └── prologue/                scena, PrologueLevel, marcatori, sceneggiatura
├── frontend/                    schermate del guscio, Routes
├── dev/                         banco, scenari, pannello F3
└── localization/
```

**Stato (28 novembre 2026, M1.2).** Le cartelle `shared/`, `frontend/`, `levels/prologue/` e `dev/` esistono e sono verificate. Mancano `shared/actors/archetypes/` (M1.4) e `shared/actors/bodies/` (M3); `GameEvents` arriva con M1.5. Lo spostamento è stato fatto con `git mv`, conservando i file `.uid`, così le scene non si sono rotte.

**Stato (13 dicembre 2026, M2.9, ADR-021 per gli attori).** `shared/actors/bodies/` esiste: `watchman_visual.tscn` è la **sotto-scena visiva** della guardia (radice `Node3D` senza script; `Body`, `Helm`, `Nasal`), istanziata in `Watchman.tscn` come nodo `Visual`. La scena di gioco tiene solo ciò che il gioco legge: `Collision`, `Lantern` (luce di gioco, con il suo `Glass`, eccezione dichiarata finché M3 non aggancia la lanterna alla mano), `Eyes`, `NavAgent`, `Mark` (lettura del gioco, D-07b) e i componenti. **Contratto `Visual`:** un `Node3D` figlio diretto del corpo, all'origine, di cui il gioco non legge i figli; la corsia Resa lo veste (M2.3, M3) senza toccare cervelli e sensi. Il giocatore ha già il suo `Visual` (`Player.tscn` istanzia `shared/player/Mannequin.tscn`, che resta lì ed è assegnato alla corsia Resa per nome, S1). `SceneSeparationTests` controlla la separazione.

**Stato (13 dicembre 2026, M2.10).** `shared/audio/` (namespace `ThePaleStitch.Audio`, corsia Livelli per D-40) tiene il suono **di sola presentazione**: `synth/SoundSynth.cs` (C# puro, compilato anche dai test), `SoundBank` e `SoundDef` (risorse residenti, ADR-022) con `sound_bank.tres`; il layout dei bus è `default_bus_layout.tres` nella radice del progetto. Il gioco non usa `ThePaleStitch.Audio`; `shared/audio/` ascolta gli eventi e non ne alza (Guida §21.8).

### 13.10 Come si verifica

| Livello | Strumento |
|---|---|
| Regole pure | Test unitari (`tests/`), compresi `AwarenessRules` e i profili predefiniti |
| Dipendenze | Test d'architettura (`ArchitectureTests`, 7 regole, §3): scansione dei namespace, delle direttive `using` e dei percorsi `res://` per cartella (CR-029) |
| Comportamento | Scenari esistenti, invariati, più scenari per stato (`SearchState` da solo) |
| Gameplay | Banco di giocabilità (D-09) e **partite di riferimento** seme per seme (CR-028) |
| Prestazioni | Scenario di carico con N attori e budget (CR-035) |

### 13.11 Ciclo di vita degli oggetti e della memoria

Principio del committente (12 dicembre 2026, ADR-022), dopo il crash della verifica finale di M1.7. In Godot .NET ogni oggetto del motore esiste due volte: la parte nativa, che possiede la memoria, e un piccolo wrapper C#. Chi libera la parte nativa dipende dalla famiglia dell'oggetto, e il codice deve rispettarlo.

| Famiglia | Chi la libera | Esempi |
|---|---|---|
| `Node` | L'albero della scena (`QueueFree`/`Free` solo dei propri nodi) | `Actor`, componenti, `Brain`, muri, luci |
| `RefCounted` e `Resource` | Il contatore dei riferimenti; il wrapper C# conta come un riferimento | `.tres` degli archetipi, `DifficultyDef`, `World3D`, query fisiche, `Godot.Collections.Array` |
| C# puro | Solo il GC, senza costo per il motore | stati della guardia, `shared/rules/`, `NoiseEvent` |

**Due cicli di vita.**

- **Dati globali dell'applicazione**: archetipi, profili, modelli, difficoltà. Sono uguali per tutte le scene: si caricano una volta e restano vivi finché gira il gioco. Nessuno li libera, nessuno li ricarica, si leggono e basta.
- **Oggetti di scena**: attori, componenti, geometria, luci. Nascono con la scena e muoiono con lei. Cambiare lo stato di un attore non ricarica niente: cambia un oggetto C# puro.

**Regole.**

1. **Nessun rilascio di ciò che non si possiede.** Mai `Dispose()`, `using` o `Free()` su risorse da `[Export]` o da `GD.Load`/`ResourceLoader`, su autoload o su oggetti ricevuti da altri componenti (per esempio `using var a = actor.Archetype;` è vietato). Le risorse sono in cache, un'istanza per file: staccarne il wrapper lascia l'istanza senza script per tutti.
2. **`Dispose` solo dei temporanei creati e posseduti**: una query fisica creata al volo, l'`Array` restituito da `GetChildren()`.
3. **Un globale non tiene oggetti di scena.** Autoload (`GameState`, `SceneRouter`, `DebugOverlay`) e classi statiche (`GameEvents`, `NoiseBus`, `AlertNetwork`): ci si iscrive e si entra in `_EnterTree`, si esce in `_ExitTree`; liste di nodi tenute da un autoload si svuotano al cambio di scena.
4. **Un'unica porta per i cambi di scena: `SceneRouter`.** Prima di caricare svuota la coda dei finalizzatori (`GC.Collect`, `GC.WaitForPendingFinalizers`), durante la dissolvenza al nero. Nessun `ChangeSceneToFile`/`ChangeSceneToPacked` fuori dal router: lo controlla un test d'architettura.
5. **Niente wrapper nuovi a ogni passo.** `GetWorld3D()`, query, array creati per tick riempiono la coda dei finalizzatori: si riusano, come le query di raycast (G8). Esempio (M2.9): la `HearingProbe` di ogni ascoltatore tiene la query dell'udito e l'elenco dei muri esclusi, creati una volta in `PerceptionComponent.Attach`; i temporanei che il motore restituisce (dizionario di `IntersectRay`, array di `GetNodesInGroup` nel sensore di luce) si rilasciano subito con `using`.
6. **Niente object pooling**: gli attori sono pochi e fissi e il riciclo metterebbe a rischio il determinismo.
7. **`GC.Collect` altrove solo come sonda di diagnosi**, mai come rimedio.

**L'incidente (M1.7, 12 dicembre 2026).** Una scena liberata lasciava `watchman.tres` al solo wrapper C#, con riferimento debole; il GC lo raccoglieva ma, prima che girasse il finalizzatore, il prologo ricaricato lo riprendeva dalla cache senza più l'istanza C#: guardia senza archetipo, poi crash del finalizzatore. Il difetto era latente almeno dalla base di M1.7; il passo 3 aveva solo spostato i tempi del GC, e il controllo rapido per singolo scenario non poteva vederlo. Protezioni, tutte attive da M1.7: correzione nel router (passo 3b); **residenza dei dati globali** (passo 3d, approvata dal committente): `Core.ResidentResources.Keep` è chiamato dal costruttore di `ArchetypeDef`, `SenseProfile`, `AwarenessProfile`, `GazeProfile`, `AlertLevelProfile` e `DifficultyDef`, e li tiene vivi in un registro statico fino alla fine del programma, così il GC non li raccoglie mai e la cache non può restituirli senza istanza di script (una classe statica e non un autoload: non li rilascia alla chiusura, e all'uscita non compare nessun «leaked at exit»); scenario di regressione `scene_reload_survives_gc` e test d'architettura `Scene_changes_go_through_the_router_only` (passo 3c). Router e residenza restano entrambi: la residenza da sola copre i dati globali, il router anche gli altri oggetti di scena (briefing del passo 3d). Una risorsa globale nuova con script C# chiama `ResidentResources.Keep(this)` nel costruttore.
