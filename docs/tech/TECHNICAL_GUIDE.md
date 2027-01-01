# The Pale Stitch — Technical Guide

| | |
|---|---|
| Versione del documento | 1.0 |
| Versione del software descritta | 0.0.1 + M0 + M1 fino a M1.2 (branch `feature/iterazione-3`) |
| Data | 21 novembre 2026 |
| Destinatario | Ingegnere del software senza esperienza di sviluppo di videogiochi |
| Documenti collegati | [Architettura](ARCHITECTURE.md) · [Backlog](../BACKLOG.md) · [Changelog](../../CHANGELOG.md) |

## Come leggere questa guida

La guida ha tre parti, da leggere in ordine la prima volta.

- **Parte I — Fondamenti.** Che cos'è un videogioco visto dal software, come ragiona un motore di gioco, e come Godot 4 con C# traduce queste idee in nodi, scene, segnali e fisica. Non presuppone nulla oltre alla programmazione a oggetti. Ogni concetto è agganciato a un punto del nostro codice, così la teoria si verifica subito.
- **Parte II — Il progetto passo passo.** Ogni sistema di The Pale Stitch spiegato dall'interno: algoritmo, formule, esempi numerici, file e righe dove guardare.
- **Parte III — Operare sul progetto.** Ricette per le modifiche più comuni, diagnosi dei problemi, flusso di lavoro con git.

In fondo c'è un glossario. I riquadri **«Nel progetto»** indicano dove il concetto appena spiegato compare nel codice.

---

# Parte I — Fondamenti

## 1. Un videogioco visto da un ingegnere del software

### 1.1 Dal modello a eventi al ciclo continuo

Un'applicazione gestionale o un servizio web **aspetta**: arriva una richiesta o un clic, il codice reagisce, poi torna fermo. Il tempo che passa tra un evento e l'altro non conta.

Un videogioco invece **non si ferma mai**. Anche se il giocatore non tocca nulla, la guardia cammina, la torcia tremola, la nebbia scorre. Per questo il cuore di ogni gioco è un **ciclo** (game loop) che si ripete decine di volte al secondo:

```
finché il gioco è aperto:
    1. leggi l'input (tastiera, mouse, gamepad)
    2. aggiorna il mondo di un piccolo passo di tempo
    3. disegna il mondo così com'è adesso
```

Ogni giro del ciclo è un **frame**. Il numero di frame al secondo (FPS) è la frequenza del ciclo: 60 FPS significa che i tre passi vengono eseguiti 60 volte al secondo, cioè ogni 16,7 millisecondi circa.

Il tuo codice non scrive questo ciclo: lo scrive il motore. Tu fornisci delle funzioni che il motore chiama a ogni giro. È un'inversione del controllo simile a quella di un framework web: non chiami tu il server, è il server che chiama i tuoi controller.

### 1.2 Il tempo come variabile di prima classe

Il computer non garantisce che ogni frame duri esattamente lo stesso tempo. Se un frame dura 16 ms e il successivo 25 ms, un personaggio che avanza "di 5 centimetri a frame" si muoverebbe a velocità irregolare, e su un PC più veloce correrebbe di più.

La soluzione è che ogni aggiornamento riceva il **delta** (in Godot `delta`), cioè i secondi trascorsi dal frame precedente, e calcoli tutto **per unità di tempo**:

```csharp
posizione += velocità * delta;   // metri = (metri al secondo) × secondi
```

Così il movimento è lo stesso a 30, 60 o 144 FPS. Lo vedrai ovunque nel progetto: ogni metodo che aggiorna qualcosa nel tempo moltiplica per `delta` (spesso convertito in `float dt`).

### 1.3 Simulazione e rappresentazione

Conviene tenere separate due cose:

- la **simulazione**: posizioni, velocità, stati, regole (la guardia vede? il passo si sente?);
- la **rappresentazione**: ciò che compare a schermo (modelli, luci, interfaccia).

Lo schermo è solo una fotografia della simulazione in un istante. In The Pale Stitch la distinzione è esplicita: la luce che la guardia "vede" sul personaggio è un numero calcolato dalla simulazione (`LightSensor`), non il colore dei pixel. Questo rende il gioco deterministico e regolabile, ma impone di tenere allineate le due cose a mano (vedi §20).

---

## 2. Che cosa fa un motore di gioco

Un motore di gioco è un insieme di sottosistemi già pronti, coordinati dal ciclo principale. Godot 4 fornisce:

| Sottosistema | Che cosa fa | Dove lo usiamo |
|---|---|---|
| **Rendering** | Disegna il mondo 3D e l'interfaccia 2D, con luci, ombre, nebbia, materiali | Tutte le scene |
| **Fisica** | Corpi solidi, collisioni, gravità, interrogazioni geometriche (raggi) | Movimento, luce, vista, suono |
| **Input** | Tastiera, mouse, gamepad, tradotti in "azioni" con un nome | `InputActions`, Input Map |
| **Audio** | Riproduzione e mixaggio dei suoni | Non ancora usato |
| **Navigazione** | Calcolo di percorsi su una mappa camminabile | La ronda della guardia |
| **Animazione** | Interpolazioni nel tempo (tween), animazioni di scheletri | Dissolvenze, anelli di rumore |
| **Gestione scene** | Caricamento e sostituzione dei "livelli" | `SceneRouter` |
| **Risorse** | Caricamento di file (modelli, texture, font, traduzioni) con cache | Ovunque, percorsi `res://` |
| **Editor** | Ambiente visuale per costruire scene e regolare parametri | Dove passerai la maggior parte del tempo |

Il nostro lavoro consiste nel **comporre** questi sottosistemi e scrivere la logica specifica del gioco.

---

## 3. Il modello di Godot: nodi, alberi, scene

### 3.1 Il nodo

In Godot tutto ciò che esiste in gioco è un **nodo** (`Node`). Un nodo ha un nome, un tipo, delle proprietà, e può avere **figli**. I nodi formano un albero, l'**albero della scena** (SceneTree), simile al DOM di una pagina web.

I tipi di nodo sono organizzati in una gerarchia di ereditarietà. Quelli che incontrerai più spesso:

```
Node                          nodo base: logica, nessuna posizione
├── Node3D                    ha una posizione/rotazione/scala nello spazio 3D
│   ├── Camera3D              un punto di vista
│   ├── Light3D               OmniLight3D (lampadina), SpotLight3D (faretto), DirectionalLight3D (sole/luna)
│   ├── MeshInstance3D        mostra una geometria (mesh)
│   ├── Marker3D              solo un punto di riferimento, invisibile in gioco
│   ├── CollisionObject3D
│   │   ├── StaticBody3D      solido immobile (muri, pavimento)
│   │   ├── CharacterBody3D   solido mosso dal codice (giocatore, guardia)
│   │   └── Area3D            zona che rileva chi entra ed esce, non blocca
│   └── NavigationRegion3D    definisce dove si può camminare
├── CanvasItem                tutto ciò che è 2D
│   └── Control               interfaccia: Label, Button, ProgressBar, contenitori…
└── CanvasLayer               un "foglio" 2D sovrapposto alla vista 3D (l'HUD)
```

Un nodo da solo fa poco. La potenza viene dalla **composizione**: un personaggio non è una classe enorme, ma un albero di nodi specializzati (corpo fisico + forma di collisione + modello + camera + sensore).

> **Nel progetto.** Apri `shared/player/Player.tscn`: il giocatore è un `CharacterBody3D` con figli `CollisionShape3D` (la capsula che urta), `Visual` (il modello), `Head/FirstPersonCamera` (gli occhi), `LightSensor` e `InteractProbe` (un'`Area3D` che rileva gli oggetti vicini). L'albero completo è nell'[Architettura §7](ARCHITECTURE.md#7-composizione-delle-scene).

### 3.2 La scena

Una **scena** è un albero di nodi salvato su file (`.tscn`). Una scena si può **istanziare** dentro un'altra scena, anche molte volte: è l'equivalente di una classe con i suoi oggetti, o di un componente riutilizzabile.

In Godot non c'è distinzione tra "livello", "prefabbricato" e "componente": sono tutte scene. Il prologo è una scena che contiene un'istanza della scena del giocatore, una della guardia e una dell'HUD.

Il file `.tscn` è testo leggibile. Un estratto di `Player.tscn`:

```ini
[node name="Player" type="CharacterBody3D"]
collision_layer = 2
script = ExtResource("1_player")

[node name="Head" type="Marker3D" parent="."]
transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 1.6, 0)
```

Si può leggere e confrontare con git, ma va modificato dall'editor: gli identificativi interni sono facili da rompere a mano.

### 3.3 Lo script

Un nodo ottiene un comportamento proprio quando gli si **attacca uno script**: una classe C# che **eredita dal tipo del nodo**. `PlayerController` eredita da `CharacterBody3D`, quindi *è* un corpo fisico, con in più la nostra logica.

```csharp
public partial class PlayerController : CharacterBody3D
{
    // proprietà, metodi del ciclo di vita, logica
}
```

Ogni nodo può avere al massimo uno script. Per aggiungere comportamenti si aggiungono nodi figli con il loro script (è così che `LightSensor` è un nodo a parte, figlio del giocatore).

### 3.4 Risorse e percorsi

Una **risorsa** (`Resource`) è un dato condiviso, non un oggetto vivo nell'albero: una mesh, un materiale, una texture, un font, un tema, un file di traduzione. Le risorse si salvano in `.tres` (testo) o nei formati originali (`.ttf`, `.png`) con un file `.import` accanto.

Godot usa due radici di percorso:

| Prefisso | Che cosa indica | Esempio |
|---|---|---|
| `res://` | La cartella del progetto (sola lettura nel gioco esportato) | `res://shared/player/Player.tscn` |
| `user://` | Una cartella scrivibile dell'utente, per salvataggi e impostazioni | `user://settings.cfg` → su Windows `%APPDATA%\Godot\app_userdata\The Pale Stitch\` |

---

## 4. Il ciclo di vita di un nodo

Godot chiama metodi precisi del tuo script in momenti precisi. Si riconoscono dal trattino basso iniziale e si implementano con `override`.

| Metodo | Quando viene chiamato | Uso tipico |
|---|---|---|
| `_EnterTree()` | Il nodo è appena entrato nell'albero (dall'alto verso il basso: prima il padre, poi i figli) | Registrarsi in un singleton o a un evento |
| `_Ready()` | Il nodo **e tutti i suoi figli** sono nell'albero (dal basso verso l'alto: prima i figli) | Cercare i nodi figli, inizializzare |
| `_Process(double delta)` | A ogni frame disegnato | Interfaccia, effetti visivi, logica non fisica |
| `_PhysicsProcess(double delta)` | A ogni passo della fisica, a frequenza fissa (60 al secondo) | Movimento, collisioni, raycast, IA |
| `_UnhandledInput(InputEvent e)` | Un evento di input non è stato consumato dall'interfaccia | Comandi di gioco |
| `_ExitTree()` | Il nodo sta uscendo dall'albero | Disiscriversi dagli eventi |
| `_Draw()` | Un `Control` o `CanvasItem` va ridisegnato (dopo `QueueRedraw()`) | Disegno 2D personalizzato |

Il motivo dell'ordine di `_Ready` è pratico: quando il padre è pronto, può contare sul fatto che i figli siano già pronti.

Per distruggere un nodo si chiama `QueueFree()`: il nodo viene rimosso alla fine del frame, non subito, così il codice in esecuzione non si trova un oggetto sparito a metà.

> **Nel progetto.** `Watchman` si iscrive ai rumori in `_EnterTree` e si disiscrive in `_ExitTree` (`shared/actors/Watchman.cs`, righe 62–63). `PlayerController._Ready` cerca i propri figli (`GetNode<Node3D>("Head")`, righe 72–83). Il movimento sta in `_PhysicsProcess`, l'aggiornamento dell'HUD in `_Process`.

---

## 5. Il tempo nel codice

### 5.1 Due orologi

Godot ha due orologi distinti:

| | `_Process` | `_PhysicsProcess` |
|---|---|---|
| Frequenza | Variabile, segue il monitor (60, 144…) | Fissa, 60 Hz di default |
| `delta` | Varia da frame a frame | Sempre circa 1/60 s |
| Per cosa | Ciò che si vede | Ciò che si simula |

La fisica a passo fisso rende la simulazione stabile e riproducibile: una collisione si comporta allo stesso modo su ogni PC.

### 5.2 Muovere verso un obiettivo: MoveToward

```csharp
velocity.X = Mathf.MoveToward(velocity.X, wanted.X, Acceleration * dt);
```

`MoveToward(da, a, passo)` avvicina `da` ad `a` di al massimo `passo`, senza superarlo. Con `Acceleration = 14` m/s² il personaggio passa da fermo a 3,2 m/s in circa 0,23 secondi: l'accelerazione è lineare e indipendente dagli FPS.

### 5.3 Lo smorzamento esponenziale: `1 - exp(-k·dt)`

Questa espressione compare in tutto il progetto e conviene capirla una volta per tutte:

```csharp
GlobalPosition = GlobalPosition.Lerp(target, 1f - Mathf.Exp(-FollowSpeed * dt));
```

`Lerp(a, b, t)` restituisce il punto che sta alla frazione `t` del segmento da `a` a `b` (`t = 0` → `a`, `t = 1` → `b`). Se usassimo un `t` fisso, ad esempio 0,1, la camera si avvicinerebbe del 10 % a ogni frame: a 144 FPS raggiungerebbe il bersaglio molto prima che a 30 FPS.

Con `t = 1 − e^(−k·dt)` la frazione dipende dal tempo trascorso. Dopo un tempo totale `T`, qualunque sia il numero di frame, la distanza residua è sempre `e^(−k·T)` volte quella iniziale. Il parametro `k` si legge così: **dopo 1/k secondi resta il 37 % della distanza, dopo 3/k secondi il 5 %**.

| Dove | `k` | Significato pratico |
|---|---|---|
| `CameraRig`, inseguimento | 6 | Raggiunge il giocatore in circa mezzo secondo |
| `CameraRig`, rotazione | 8 | Una rotazione di 90° si assesta in circa 0,4 s |
| `PlayerController`, orientamento del corpo | 12 | Il corpo si gira verso la direzione di marcia in circa 0,25 s |
| `LightSensor`, esposizione | 6 | L'occhio dell'HUD non sfarfalla quando una torcia tremola |
| `Watchman`, rotazione | 6 | La guardia si volta con naturalezza |

### 5.4 Interpolazioni programmate: i Tween

Per animare una proprietà da un valore a un altro in un tempo dato, Godot offre i **Tween**:

```csharp
CreateTween().TweenProperty(notice, "modulate:a", 1f, 1.2f);
```

Significa: porta la proprietà `modulate:a` (l'opacità) del nodo `notice` a 1 in 1,2 secondi. Il tween si aggiorna da solo a ogni frame e si distrugge alla fine. Si possono concatenare (`Chain()`), eseguire in parallelo (`SetParallel()`), scegliere la curva (`SetTrans`, `SetEase`) e attendere la fine (`await ToSignal(tween, Tween.SignalName.Finished)`).

> **Nel progetto.** Dissolvenze di `SceneRouter`, comparsa della scritta in `Boot`, anelli di rumore in `NoiseRingSpawner`, cucitura animata in `StitchLine`.

### 5.5 L'interpolazione fisica: fluidità sui monitor veloci

I due orologi del §5.1 creano un problema visibile. Su un monitor a 144 Hz lo schermo viene disegnato 144 volte al secondo, ma i corpi fisici si muovono solo 60 volte. Senza correzioni, in circa due frame su tre il personaggio appare fermo e nel terzo salta di un passo intero: il movimento è a scatti.

L'**interpolazione fisica** (Progetto → Impostazioni → Fisica → Common → *Physics Interpolation*, attiva nel progetto) risolve: il motore disegna ogni corpo in una posizione intermedia tra gli ultimi due passi fisici, in proporzione al tempo trascorso. Il movimento a schermo diventa uniforme, al prezzo di un ritardo di al massimo un passo fisico (16 ms).

Due regole che il codice rispetta:

| Regola | Perché | Nel progetto |
|---|---|---|
| Un nodo mosso in `_Process` va escluso: `PhysicsInterpolationMode = Off` | Altrimenti verrebbe interpolato una seconda volta e resterebbe indietro | `CameraRig`, la camera del video, gli anelli di rumore, il manichino che ruota, la testa in prima persona |
| Chi segue un corpo in `_Process` legge la posizione **disegnata**: `GetGlobalTransformInterpolated()` | `GlobalPosition` restituisce l'ultimo passo fisico, non ciò che si vede | `CameraRig._Process` |

Dopo un teletrasporto (spostare un corpo di colpo) si chiama `ResetPhysicsInterpolation()`, altrimenti per un frame il corpo appare a metà strada.

Lo scenario `motion_is_smooth_at_144hz` (§29) misura la regolarità del movimento a schermo: variazione da un frame all'altro **0,00** con l'interpolazione, **1,18** senza.

---

## 6. Lo spazio 3D

### 6.1 Assi e unità

| Asse | Direzione in Godot |
|---|---|
| +X | destra |
| +Y | **alto** |
| −Z | **avanti** (la direzione in cui guarda una camera o un personaggio) |

L'unità di misura è il **metro**. Il giocatore è alto 1,7 m, i suoi occhi sono a 1,6 m, le case del prologo sono alte 5–7 m.

### 6.2 Trasformazioni locali e globali

Ogni `Node3D` ha una **trasformazione** (`Transform3D`): posizione (`Origin`) più una matrice 3×3 (`Basis`) che codifica rotazione e scala. La trasformazione è **relativa al padre**:

- `Position`, `Rotation`: rispetto al nodo padre;
- `GlobalPosition`, `GlobalBasis`: rispetto al mondo.

Se muovi il padre, i figli lo seguono. È per questo che la camera in prima persona, figlia di `Head`, segue la testa, che è figlia del giocatore.

Le colonne della `Basis` sono gli assi locali del nodo espressi nel mondo. In particolare `-GlobalBasis.Z` è la direzione "avanti" del nodo.

> **Nel progetto.** `Watchman.Sight` usa `Vector3 forward = -GlobalBasis.Z;` per sapere dove guarda la guardia.

### 6.3 Le operazioni sui vettori che userai

| Operazione | Significato | Esempio nel progetto |
|---|---|---|
| `b - a` | Vettore che va da `a` a `b` | `Vector3 to = target - eyes;` |
| `v.Length()` | Lunghezza (distanza) | `float distance = to.Length();` |
| `v.Normalized()` | Stessa direzione, lunghezza 1 | direzione di marcia della guardia |
| `a.DistanceTo(b)` | Distanza tra due punti | falloff della luce |
| `a.AngleTo(b)` | Angolo tra due direzioni, in radianti | cono visivo della guardia |
| `a.Lerp(b, t)` | Interpolazione lineare | camera, posizioni del video |
| `v.Rotated(asse, angolo)` | Ruota il vettore | input reso relativo alla camera |
| `Mathf.Atan2(y, x)` | Angolo di un vettore 2D | orientare un personaggio verso la direzione di marcia |

### 6.4 Rotazioni: yaw e pitch

Per i personaggi bastano due angoli:

- **yaw**: rotazione attorno all'asse Y (girarsi a destra e a sinistra);
- **pitch**: rotazione attorno all'asse X (guardare in alto e in basso).

Per far guardare un nodo nella direzione di un vettore orizzontale `(x, z)` si calcola lo yaw così:

```csharp
float yaw = Mathf.Atan2(-direction.X, -direction.Z);
```

I segni meno derivano dal fatto che "avanti" è −Z: con yaw = 0 il nodo guarda verso −Z, e la formula trova l'angolo che porta −Z a coincidere con la direzione voluta.

---

## 7. Fisica

### 7.1 I tre tipi di corpo che usiamo

| Tipo | Si muove? | Blocca? | Uso nel progetto |
|---|---|---|---|
| `StaticBody3D` | No | Sì | Terreno, case, muri, carro, casse |
| `CharacterBody3D` | Sì, solo da codice | Sì | Giocatore, guardia |
| `Area3D` | Può | No, **rileva** | Zone di superficie, sonda di interazione, porta |

Ogni corpo ha bisogno di una o più **forme di collisione** figlie (`CollisionShape3D` con una capsula, un box, una sfera). La forma è invisibile: è la geometria che il motore usa per i calcoli, quasi sempre più semplice del modello visibile.

Un `CharacterBody3D` si muove impostando `Velocity` e chiamando `MoveAndSlide()`: il motore sposta il corpo, lo fa scivolare lungo i muri invece di fermarlo, e aggiorna `IsOnFloor()`.

### 7.2 Layer e maschere: un filtro a bit

Non tutti gli oggetti devono interagire con tutti. Godot usa due campi di 32 bit:

- `collision_layer`: **su quali layer sto io**;
- `collision_mask`: **quali layer guardo io**.

A rileva B se il layer di B ha almeno un bit in comune con la maschera di A. I layer si numerano da 1, ma nel file il valore è una **somma di potenze di 2**: layer 1 = 1, layer 2 = 2, layer 3 = 4, layer 4 = 8, layer 5 = 16. Una maschera che vede i layer 1 e 3 vale 1 + 4 = 5.

> **Nel progetto.** La tabella completa è nell'[Architettura §8](ARCHITECTURE.md#8-fisica-layer-e-maschere). Esempio: le `SurfaceZone` stanno sul layer 5 (valore 16) e guardano il layer 2 (valore 2): rilevano solo il giocatore. Il giocatore ha maschera 1 e la guardia è sul layer 3: per questo oggi il giocatore la attraversa (FIX-001).

### 7.3 Il raycast: la domanda più usata del gioco

Un **raycast** chiede al motore fisico: «il segmento da A a B tocca qualcosa?». La risposta dice cosa ha colpito, dove e con quale normale.

```csharp
var query = PhysicsRayQueryParameters3D.Create(from, to, mask, exclude);
var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
bool bloccato = hit.Count > 0;
```

- `mask`: quali layer considerare (noi usiamo solo il layer 1, i muri);
- `exclude`: corpi da ignorare (ad esempio il corpo stesso di chi guarda).

Tutta la furtività del progetto si basa su questa domanda:

| Domanda di gioco | Raycast |
|---|---|
| La luce di quella torcia arriva al personaggio? | Dal personaggio alla torcia |
| La guardia vede il personaggio? | Dagli occhi della guardia al petto del personaggio |
| Il rumore attraversa dei muri? | Dalla sorgente del rumore alla guardia, contando i muri |

I raycast vanno fatti preferibilmente dentro `_PhysicsProcess`: è il momento in cui il mondo fisico è coerente (vedi FIX-007).

---

## 8. Comunicazione tra nodi e input

### 8.1 Trovare un nodo

| Metodo | Esempio | Quando usarlo |
|---|---|---|
| Percorso relativo | `GetNode<Camera3D>("Head/FirstPersonCamera")` | Figli noti di una scena che possiedi |
| Nome unico `%` | `GetNode<Label>("%Hint")` | Nodi profondi di una scena di interfaccia; il nome è unico nella scena e il percorso può cambiare senza rompere il codice |
| `NodePath` esportato | `[Export] public NodePath PlayerPath;` | Collegamenti tra scene diverse, impostati nell'Inspector |
| Gruppo | `GetTree().GetFirstNodeInGroup("player")` | Trovare "il giocatore" o "tutte le guardie" senza sapere dove sono |

Il segno `%` funziona solo per i nodi marcati come *Access as Unique Name* nell'editor (nel file: `unique_name_in_owner = true`).

### 8.2 Segnali

Un **segnale** è un evento dichiarato da un nodo, a cui altri si collegano. È il pattern Observer del motore.

```csharp
// dichiarazione, in Interactable.cs
[Signal] public delegate void InteractedEventHandler(Node3D who);

// emissione
EmitSignal(SignalName.Interacted, who);

// iscrizione, in PrologueLevel.cs
_door.Interacted += OnDoorUsed;
```

Il nome del delegato deve finire con `EventHandler`: Godot genera l'evento C# `Interacted` togliendo il suffisso. I segnali si possono collegare anche dall'editor (pannello Nodo → Segnali). Molti nodi hanno segnali predefiniti: `Button.Pressed`, `Area3D.BodyEntered`, `Tween.Finished`.

### 8.3 Gruppi

Un nodo può appartenere a uno o più gruppi, che sono semplici etichette:

```csharp
AddToGroup("guards");
foreach (Node n in GetTree().GetNodesInGroup("guards")) { ... }
```

I gruppi si assegnano anche nell'editor (pannello Nodo → Gruppi): le torce del prologo stanno nel gruppo `stealth_light` impostato direttamente nella scena.

### 8.4 Autoload (singleton)

Un **autoload** è una scena o uno script che Godot crea all'avvio e mette sotto la radice, prima di qualsiasi altra scena. Non viene mai distrutto dai cambi di scena. Si configura in Progetto → Impostazioni progetto → Globali → Autoload.

Il nostro progetto ne ha due, `GameState` e `SceneRouter`, ed espone l'istanza con una proprietà statica:

```csharp
public static GameState Instance { get; private set; }
public override void _EnterTree() => Instance = this;
```

### 8.5 Input: azioni invece di tasti

Il codice non controlla mai un tasto specifico. Chiede lo stato di un'**azione** con un nome, e la **Input Map** (Progetto → Impostazioni progetto → Mappa input) associa a ogni azione uno o più tasti. Così si possono cambiare i comandi senza toccare il codice, e aggiungere un gamepad in seguito.

| Azione | Tasti | Usata da |
|---|---|---|
| `move_forward`, `move_back`, `move_left`, `move_right` | WASD, frecce | `PlayerController`; `move_back` esce anche dalla serratura |
| `sneak` | C, Ctrl — **una pressione attiva, una disattiva** | `PlayerController` |
| `run` | Shift — senza fiato si va al passo (§18.6) | `PlayerController` |
| `jump` | Spazio — **solo dove il livello accende il salto** (i tetti, M2.7); altrove non fa nulla | `PlayerController` (§18.5) |
| `interact` | E | `PlayerController`, `PrologueLevel` |
| `camera_rotate_left`, `camera_rotate_right` | Q, R | `CameraRig` |
| `toggle_view` | V | `CameraRig` |
| `pause` | Esc | `PauseMenu` |
| `skip` | Spazio, Invio, Esc | `Boot`, `IntroCinematic` (nessun livello lo legge: Spazio non entra in conflitto con `jump`) |
| `debug_overlay` | F3 (solo build di debug) | `DebugOverlay` (§27.2) |

Le domande più comuni all'input:

```csharp
Input.IsActionPressed("run")            // è tenuto premuto adesso?
Input.IsActionJustPressed("move_back")  // è stato premuto in questo frame?
Input.GetVector(left, right, up, down)  // vettore 2D di movimento, lunghezza massima 1
@event.IsActionPressed("interact")      // dentro _UnhandledInput: questo evento è la pressione di interact?
```

Il primo e il terzo **interrogano lo stato**; il quarto **reagisce a un evento**. Si usa lo stato per azioni continue (camminare, correre tenendo Shift, tenere premuto per scassinare), l'evento per azioni puntuali e per gli interruttori (aprire la pausa, ruotare la camera, attivare il furtivo).

> **Nel progetto.** I nomi delle azioni sono raccolti in `shared/core/InputActions.cs` come `StringName` statici: un errore di battitura diventa un errore di compilazione invece di un tasto che non risponde.

---

## 9. Godot con C# e .NET

### 9.1 Classi `partial` e generatori di codice

Ogni classe che eredita da un tipo Godot deve essere `partial`. Al momento della compilazione i **generatori di codice** di Godot (`Godot.SourceGenerators`) scrivono l'altra metà della classe: il codice che fa vedere al motore le proprietà esportate, i segnali e i metodi. Senza `partial` la compilazione fallisce.

### 9.2 `[Export]`: parametri regolabili dall'editor

```csharp
[Export] public float WalkSpeed = 3.2f;
```

Una proprietà o un campo con `[Export]` compare nell'**Inspector** quando selezioni il nodo, e il valore impostato lì viene salvato nella scena. Il valore nel codice è solo il default. È il modo con cui un game designer bilancia il gioco senza programmare.

`[ExportGroup("…")]` raggruppa le voci nell'Inspector; `[Export(PropertyHint.Range, "0,1")]` mostra un cursore.

> Attenzione: se un valore è stato cambiato nell'Inspector, modificare il default nel codice **non** cambia quella scena. Il valore salvato nella scena vince.

### 9.3 Tipi del motore e tipi .NET

| Godot | .NET | Note |
|---|---|---|
| `StringName` | `string` | Stringa "internata", confronti velocissimi; usata per nomi di azioni, segnali, gruppi |
| `NodePath` | `string` | Percorso verso un nodo |
| `Variant` | `object` | Valore generico del motore (dizionari, impostazioni). Si converte con `.AsString()`, `.AsBool()`, `.AsRid()` |
| `Godot.Collections.Array<T>`, `Dictionary` | `List<T>`, `Dictionary<K,V>` | Le collezioni Godot servono quando si passano dati al motore; per la logica interna si usano quelle .NET |
| `Vector3`, `Color`, `Transform3D` | — | `struct` di valore: si copiano, non si condividono |

Conseguenza pratica dell'ultima riga: `Velocity.X = 5;` non compila, perché `Velocity` restituisce una copia. Si scrive:

```csharp
Vector3 velocity = Velocity;
velocity.X = 5f;
Velocity = velocity;
```

### 9.4 Durata degli oggetti

Un nodo Godot ha due vite: quella dell'oggetto C# e quella dell'oggetto nativo del motore. Dopo `QueueFree()` l'oggetto nativo sparisce, ma il riferimento C# può restare in giro; usarlo genera `ObjectDisposedException`. Regole:

- disiscriversi dagli eventi C# in `_ExitTree`;
- per sapere se un riferimento è ancora buono: `GodotObject.IsInstanceValid(obj)`;
- non conservare riferimenti a nodi di una scena in oggetti statici o negli autoload.

### 9.5 `async` e `await` con i segnali

`ToSignal(oggetto, segnale)` restituisce un oggetto attendibile con `await`. Permette di scrivere sequenze nel tempo in modo lineare:

```csharp
var fadeOut = CreateTween();
fadeOut.TweenProperty(_fade, "modulate:a", 1.0f, fadeSeconds);
await ToSignal(fadeOut, Tween.SignalName.Finished);   // riprende quando il tween finisce
GetTree().ChangeSceneToFile(scenePath);
```

Il codice dopo `await` riprende sul thread principale del motore, quindi può toccare i nodi in sicurezza.

### 9.6 Compilazione e versioni del .NET SDK

Prima di eseguire il gioco, Godot compila tutto il C# del progetto in una DLL. La catena:

1. `The Pale Stitch.csproj` dichiara l'SDK `Godot.NET.Sdk/4.7.2` e il framework `net10.0` (C# 14).
2. `dotnet build` scarica da NuGet i pacchetti di Godot, esegue i generatori, compila.
3. La DLL finisce in `.godot/mono/temp/bin/Debug/The Pale Stitch.dll`.
4. L'editor e il gioco caricano quella DLL.

Due versioni diverse entrano in gioco, ed è facile confonderle:

| Che cosa | Versione | Perché |
|---|---|---|
| **.NET SDK** installato sul PC | **10** | L'editor di Godot 4.7.2 rifiuta di compilare senza un SDK 10 (errore *.NET Sdk not found. The required version is '10.0.x'*) |
| **Framework di destinazione** nel `.csproj` (gioco e test) | `net10.0` | **Target Windows desktop, `net10.0`; Linux solo per la verifica cloud; tolta la riga Android `net9.0`** (decisione del committente del 13 dicembre 2026). .NET 10 è la versione con supporto lungo; .NET 8 è fuori supporto dal 10 novembre 2026 (verifica del 12 dicembre 2026, §2). Con `net10.0` il linguaggio predefinito è **C# 14**: nessun `LangVersion` esplicito |

**Il passaggio da `net8.0` a `net10.0` (M2.6, 13 dicembre 2026).** Fino a M2 il progetto compilava per `net8.0`, il minimo delle librerie di Godot, e girava sul runtime più recente installato. Con .NET 8 fuori supporto il progetto è passato a `net10.0` nel gioco e nei test, con le partite di riferimento identiche seme per seme come prova. È sparita anche la riga condizionale per Android (`net9.0`), che con `net10.0` sarebbe stata un passo indietro: nessuna esportazione Android è prevista. Nel cloud `tools/setup-cloud.sh` non installa più i pacchetti 8.0. Godot resta 4.7.2 (D-44).

Il file `global.json` alla radice del repository richiede l'SDK 10 (accetta qualsiasi 10.0.x a partire da 10.0.100): chi clona il progetto con un SDK più vecchio riceve subito un errore chiaro da `dotnet`, invece di un editor che non compila.

Se la compilazione fallisce, l'editor mostra comunque le scene, ma gli script non sono collegati: gli autoload non partono (*Failed to create an autoload, script … is not compiling*) e nulla si muove.

---

## 10. L'editor di Godot

### 10.1 I pannelli che userai

| Pannello | Posizione di default | A che cosa serve |
|---|---|---|
| **Scena** | in alto a sinistra | L'albero dei nodi della scena aperta |
| **FileSystem** | in basso a sinistra | I file del progetto (`res://`) |
| **Viewport** | al centro | La vista 2D o 3D della scena; schede 2D / 3D / Script in alto |
| **Inspector** | a destra | Le proprietà del nodo selezionato, comprese quelle `[Export]` |
| **Nodo** | a destra, accanto all'Inspector | Segnali e gruppi del nodo selezionato |
| **Output** | in basso | Messaggi, avvisi ed errori del motore e di `GD.Print` |
| **Debugger** | in basso | Errori a runtime con stack, profiler, monitor, variabili |
| **MSBuild** | in basso | Esito della compilazione C# |

### 10.2 Eseguire

| Tasto | Che cosa esegue |
|---|---|
| **F5** | Il gioco dalla scena principale (`Boot.tscn`) |
| **F6** | Solo la scena aperta nell'editor (per provare il prologo saltando menu e video) |
| **F8** | Ferma il gioco |
| Martello in alto a destra | Compila il C# senza eseguire |

### 10.3 Ispezionare il gioco mentre gira

Con il gioco avviato dall'editor, nel pannello Scena compare la scheda **Remoto**: è l'albero dei nodi **del gioco in esecuzione**. Selezionando un nodo, l'Inspector mostra i valori in tempo reale e permette di modificarli al volo. Per esempio, seleziona `Watchman` e osserva `Suspicion` mentre ti fai vedere. È lo strumento più utile per capire cosa succede.

---

## 11. Rendering essenziale

### 11.1 Camere: prospettiva e ortografica

| Proiezione | Come appare | Parametro di zoom | Uso nel progetto |
|---|---|---|---|
| Prospettica | Gli oggetti lontani sono più piccoli, come l'occhio umano | `Fov` (campo visivo, gradi) | Prima persona, video iniziale |
| Ortografica | Le dimensioni non dipendono dalla distanza; linee parallele restano parallele | `Size` (altezza inquadrata, metri) | Vista isometrica di gioco |

La vista "isometrica" del gioco è una camera ortografica inclinata di 35° verso il basso e ruotata di 45°: la tipica vista a volo d'uccello dei giochi tattici.

Può esserci una sola camera attiva per finestra: si attiva con `MakeCurrent()`. Passare dalla vista isometrica alla prima persona significa attivare l'altra camera.

### 11.2 Luci

| Tipo | Come una… | Parametri chiave |
|---|---|---|
| `OmniLight3D` | lampadina, torcia, candela | `LightEnergy` (intensità), `OmniRange` (raggio in metri), colore |
| `SpotLight3D` | faretto, lanterna schermata | in più `SpotAngle` (semi-apertura del cono, gradi) |
| `DirectionalLight3D` | sole o luna | solo direzione ed energia; illumina tutto con raggi paralleli |

`shadow_enabled` attiva le ombre di quella luce: costano, quindi si attivano solo dove servono.

### 11.3 Ambiente, materiali, mesh

- **WorldEnvironment** definisce colore di sfondo, luce ambiente, nebbia, glow (bagliore attorno alle luci forti) e tonemapping (come i valori di luce diventano colori a schermo).
- Una **mesh** è la geometria (triangoli). Le mesh primitive (`BoxMesh`, `CapsuleMesh`, `CylinderMesh`) bastano per la graybox.
- Un **materiale** dice come la superficie riflette la luce: colore (`AlbedoColor`), ruvidità (`Roughness`), metallicità, emissione (luce propria).

### 11.4 Shader

Uno **shader** è un piccolo programma eseguito dalla scheda video per ogni pixel (fragment) o vertice. In Godot si scrive in un linguaggio simile al GLSL, in file `.gdshader`. Il progetto ne usa due, entrambi per l'interfaccia 2D (`shader_type canvas_item`). Sono spiegati al §25.

---

## 12. Interfaccia utente e localizzazione

### 12.1 I Control e il layout

I nodi dell'interfaccia derivano da `Control`. Due modi di posizionarli:

- **Ancore e offset**: ogni lato del controllo è agganciato a una frazione del padre (0 = sinistra/alto, 1 = destra/basso) più uno scostamento in pixel. `anchor_left = 0.5` con `offset_left = -230` significa: 230 pixel a sinistra del centro.
- **Contenitori**: `VBoxContainer` impila i figli in verticale, `HBoxContainer` in orizzontale, `MarginContainer` aggiunge margini, `PanelContainer` disegna uno sfondo. I figli di un contenitore si dispongono da soli.

Un `CanvasLayer` è un livello 2D disegnato sopra la vista 3D, indipendente dalla camera: l'HUD e la dissolvenza di `SceneRouter` vivono in `CanvasLayer`.

### 12.2 Il tema

Un **Theme** (`.tres`) definisce colori, font, dimensioni e sfondi di tutti i controlli. Impostato in `project.godot` come tema di progetto, si applica ovunque senza toccare le singole scene. Le **variazioni di tipo** (`theme_type_variation`) sono stili alternativi con un nome: `TitleLabel`, `HintLabel`, `PerkLabel`, `FaintLabel` nel nostro tema.

### 12.3 La localizzazione

I testi non si scrivono mai nell'interfaccia: si scrive una **chiave**.

1. In `localization/strings.csv` ogni riga è `CHIAVE,testo inglese,testo italiano`.
2. Godot importa il CSV e genera un file `.translation` per lingua.
3. `project.godot` registra i due file.
4. Ogni `Label` e `Button` con testo uguale a una chiave mostra **automaticamente** la traduzione della lingua attiva (*auto-translate*).
5. Nel codice, `Tr("CHIAVE")` restituisce il testo tradotto.
6. `TranslationServer.SetLocale("it")` cambia lingua: tutta l'interfaccia si aggiorna da sola.

Quando un testo è composto nel codice (ad esempio *"Visibilità: −20%"*) va tradotto con `Tr()` e il controllo va escluso dall'auto-traduzione (`AutoTranslateMode = Disabled`), altrimenti Godot proverebbe a cercare la frase intera come chiave.

---

# Parte II — Il progetto passo passo

Ogni capitolo segue lo stesso schema: **a che cosa serve**, **dove sta il codice**, **l'algoritmo passo per passo**, **un esempio con i numeri**, **cosa regolare**. I riferimenti al codice sono per file e metodo.

## 13. Avvio e cambi di scena

**Codice:** `frontend/boot/Boot.cs`, `shared/core/SceneRouter.cs`. **Scena:** `frontend/boot/Boot.tscn`.

### 13.1 Che cosa succede quando premi F5

1. Godot legge `project.godot`.
2. Crea gli autoload `GameState` e `SceneRouter`. `GameState._EnterTree` legge le impostazioni e imposta la lingua (§14).
3. Carica `Boot.tscn` e chiama `Boot._Ready`:
   - porta a 0 l'opacità della scritta e avvia un tween che la fa comparire in 1,2 s;
   - crea un timer di 3,5 s (`Seconds`) che chiamerà `Leave()`.
4. Se il giocatore preme Spazio, Invio o Esc prima della fine, `_UnhandledInput` chiama `Leave()` subito.
5. `Leave()` sceglie la destinazione: video iniziale se `GameState.IntroSeen` è falso, altrimenti menu.

`Leave()` può essere chiamato due volte (timer e tasto). Il campo `_leaving` fa sì che abbia effetto una volta sola. Il controllo su `_leaving` viene **prima** di qualsiasi chiamata al motore: quando il timer scatta dopo che la scena è già stata distrutta, il metodo esce senza toccare un nodo non più valido.

### 13.2 `SceneRouter.GoTo`: la dissolvenza

`SceneRouter` è un `CanvasLayer` con `Layer = 100`, quindi disegnato sopra tutto, e `ProcessMode = Always`, quindi funziona anche a gioco in pausa. In `_Ready` crea da codice un `ColorRect` nero a tutto schermo, trasparente.

`GoTo(scenePath, fadeSeconds = 0.7f)`, passo per passo:

| Passo | Codice | Effetto |
|---|---|---|
| 1 | se `_busy`: memorizza la richiesta ed esci | Una transizione alla volta; l'ultima richiesta arrivata nel frattempo viene eseguita dopo (FIX-008) |
| 2 | `_fade.MouseFilter = Stop` | Durante la dissolvenza i clic non arrivano alla scena sotto |
| 3 | tween di `modulate:a` da 0 a 1, poi `await` | Lo schermo diventa nero |
| 4 | `GetTree().Paused = false`, mouse visibile | Ripulisce lo stato lasciato dalla scena precedente (pausa, mouse catturato in prima persona) |
| 5 | `ChangeSceneToFile(scenePath)` | Godot libera la scena vecchia e carica la nuova (alla fine del frame) |
| 6 | due `await` di `ProcessFrame` | Lascia alla nuova scena il tempo di eseguire `_Ready` e posizionarsi |
| 7 | tween da 1 a 0, poi `await` | Lo schermo torna visibile |
| 8 | `finally`: `_busy = false` | Pronto per la prossima transizione, anche se qualcosa è andato storto |
| 9 | se c'è una richiesta memorizzata, `GoTo` di quella | Nessun cambio scena perso |

Il metodo è `async void`: chi lo chiama prosegue subito, e un'eccezione al suo interno non arriverebbe a nessuno. Per questo i passi 3–7 sono in un `try/catch` che registra l'errore con `GD.PushError` e rende di nuovo visibile lo schermo.

---

## 14. Stato globale e impostazioni

**Codice:** `shared/core/GameState.cs`.

`GameState` tiene tre informazioni:

| Proprietà | Persistita? | Scritta da |
|---|---|---|
| `Profile` (personaggio) | No, solo in memoria | `CharacterCreation.GoNext` tramite `CommitProfile` |
| `Locale` (lingua) | Sì | `MainMenu` tramite `SetLocale` |
| `IntroSeen` | Sì | `IntroCinematic.Leave` tramite `MarkIntroSeen` |

Le impostazioni usano `ConfigFile`, il formato INI di Godot:

```csharp
var cfg = new ConfigFile();
if (cfg.Load("user://settings.cfg") == Error.Ok)
    Locale = cfg.GetValue("game", "locale", DefaultLocale()).AsString();
```

Al primo avvio il file non esiste: la lingua viene presa dal sistema operativo (`OS.GetLocaleLanguage()`), italiano se il sistema è in italiano, altrimenti inglese.

Per rivedere il video iniziale al prossimo avvio, cancella `%APPDATA%\Godot\app_userdata\The Pale Stitch\settings.cfg`, oppure usa "Rivedi l'apertura" dal menu.

`Profile` parte con un personaggio di default (`CharacterProfile.Default()`). È per questo che con F6 sul prologo si gioca comunque, con il primo mestiere, il primo costume e il primo volto.

---

## 15. I testi nel progetto

**File:** `localization/strings.csv` (128 chiavi, colonne `keys,en,it`).

Le chiavi seguono prefissi per area:

| Prefisso | Area | Esempio |
|---|---|---|
| `GAME_`, `BOOT_`, `MENU_` | Titolo, avvio, menu | `MENU_NEW` |
| `INTRO_` | Video iniziale (cartelli `CARD`, narrazione `VO`) | `INTRO_VO_3` |
| `CC_`, `MOD_` | Creazione personaggio, modificatori | `CC_BEGIN`, `MOD_SEEN` |
| `SKILL_` | Abilità e loro spiegazione (`_HINT`) | `SKILL_TREAD_HINT` |
| `TRADE_`, `COSTUME_`, `VARIANT_`, `VISAGE_`, `ALIAS_` | Catalogo del personaggio, derivate dall'Id | `TRADE_POISONER_PERK` |
| `STANCE_`, `SURFACE_`, `HUD_`, `PROMPT_` | Schermata di gioco | `SURFACE_GRAVEL` |
| `PROLOGUE_`, `HINT_`, `CAUGHT_` | Prologo e tutorial | `HINT_BELL` |
| `PAUSE_` | Menu di pausa | `PAUSE_RESUME` |

Le chiavi del catalogo non sono scritte nel codice ma **calcolate**: `TradeDef.NameKey` restituisce `$"TRADE_{Id.ToUpperInvariant()}_NAME"`. Se aggiungi un mestiere con Id `fence`, servono le chiavi `TRADE_FENCE_NAME`, `TRADE_FENCE_DESC`, `TRADE_FENCE_PERK`, `TRADE_FENCE_PERK_DESC`. Una chiave mancante compare a schermo così com'è (`TRADE_FENCE_NAME`), il che rende l'errore facile da vedere.

Il CSV va salvato in UTF-8. I testi che contengono virgole vanno tra virgolette doppie.

---

## 16. Il video iniziale

**Codice:** `frontend/intro/IntroCinematic.cs`, `frontend/intro/IntroShot.cs`. **Scena:** `frontend/intro/IntroCinematic.tscn`.

### 16.1 Struttura

La scena contiene:

- un **set** di blocchi (città, forca, tavolo con la candela, cadavere, cripta), illuminato e immerso nella nebbia volumetrica;
- un'unica `Camera3D`;
- un nodo `Shots` con cinque figli `IntroShot`, in ordine di esecuzione;
- un `CanvasLayer` `Overlay` con nero, bande del formato cinema, cartello, sottotitolo, cucitura e titolo.

Ogni `IntroShot` ha quattro `Marker3D` figli: `CamFrom`, `CamTo` (dove si trova la camera all'inizio e alla fine), `LookFrom`, `LookTo` (dove guarda all'inizio e alla fine). Le proprietà `Duration`, `Fov`, `SubtitleKey`, `CardKey` si regolano nell'Inspector.

### 16.2 L'algoritmo, a ogni frame

```
t      = tempo_nell_inquadratura / durata          (da 0 a 1)
eased  = SmoothStep(0, 1, t) = 3t² − 2t³           (parte e arriva dolcemente)
camera.posizione = Lerp(CamFrom, CamTo, eased)
camera.guarda    = Lerp(LookFrom, LookTo, eased)
```

`SmoothStep` evita che la camera parta e si fermi di colpo: la velocità è nulla agli estremi e massima a metà.

Le dissolvenze usano una funzione a **trapezio**:

```csharp
Window(daInizio, allaFine, rampa) = clamp(min(daInizio, allaFine) / rampa, 0, 1)
```

Vale 0 agli estremi, sale linearmente in `rampa` secondi, resta a 1 nel mezzo. Applicata a tre elementi:

| Elemento | Chiamata | Effetto |
|---|---|---|
| Nero | `1 − Window(t, durata − t, 1,2)` | Ogni inquadratura entra ed esce dal nero in 1,2 s |
| Sottotitolo | `Window(t − 1,5, durata − t − 1,2, 0,8)` | Compare 1,5 s dopo l'inizio, sparisce prima del nero |
| Cartello | `Window(t − 0,8, 5 − t, 0,8)` | Visibile tra 0,8 e 5 s (solo la prima inquadratura ne ha uno) |

Esaurite le inquadrature parte la **fase del titolo** (8 s): la cucitura si chiude tra 0,5 e 3,5 s (`StitchLine.Progress`), il titolo compare tra 2,5 e 4,5 s. Poi `Leave()` segna il video come visto e va al menu.

| Inquadratura | Durata | Fov |
|---|---|---|
| 1 — Ago e candela | 13 s | 38° |
| 2 — Tetti | 13 s | 45° |
| 3 — Forca | 13 s | 50° |
| 4 — Bocca cucita | 14 s | 40° |
| 5 — Porta della cripta | 13 s | 55° |
| Titolo | 8 s | — |
| **Totale** | **74 s** | |

### 16.3 Modificare il film

- **Riquadrare:** seleziona i marcatori di un'inquadratura e spostali nella vista 3D. Per vedere cosa inquadra la camera, seleziona `Camera` e attiva l'anteprima della camera nella vista 3D.
- **Riordinare:** trascina gli `IntroShot` sotto `Shots`; l'ordine dei figli è l'ordine di esecuzione.
- **Aggiungere:** duplica un `IntroShot` (Ctrl+D), sposta i marcatori, imposta una nuova chiave `INTRO_VO_n` nel CSV.

---

## 17. La creazione del personaggio

**Codice:** `shared/character/CharacterCatalog.cs`, `CharacterProfile.cs`, `frontend/character/CharacterCreation.cs`, `PortraitCard.cs`, `PipBar.cs`. **Scena:** `frontend/character/CharacterCreation.tscn`.

### 17.1 Il modello dei dati

Il **catalogo** (`CharacterCatalog`) è un insieme di array statici di `record` C# immutabili: 4 mestieri, 4 costumi con 3 tinte ciascuno, 6 volti, 6 soprannomi. Il **profilo** (`CharacterProfile`) contiene solo gli Id scelti e risolve gli oggetti del catalogo su richiesta:

```csharp
public TradeDef Trade => CharacterCatalog.Trade(TradeId);
```

Se un Id non esiste, il catalogo restituisce il primo elemento invece di un errore. È comodo, ma un Id sbagliato passa inosservato (CR-009 propone una validazione).

### 17.2 Le formule del bilanciamento

Tutti gli effetti di gioco del personaggio passano da tre proprietà di `CharacterProfile`, che delegano le formule alla classe pura `Rules/CharacterRules` (senza tipi di Godot, coperta dai test unitari che riproducono le tabelle di questo paragrafo):

```
NoiseMultiplier      = Costume.Noise      × (1,25 − 0,08 × Passo)
VisibilityMultiplier = Costume.Visibility × (1,20 − 0,07 × Ombra)
LockpickSeconds      = max(1, 4,5 − 0,6 × Dita)
```

Valori per mestiere (prima di applicare il costume):

| Mestiere | Passo | Fattore rumore | Ombra | Fattore visibilità | Dita | Secondi per serratura |
|---|---|---|---|---|---|---|
| Tagliaborse | 4 | 0,93 | 3 | 0,99 | 5 | 1,5 |
| Strangolatore | 3 | 1,01 | 3 | 0,99 | 1 | 3,9 |
| Avvelenatore | 2 | 1,09 | 3 | 0,99 | 3 | 2,7 |
| Topo di Tetto | 3 | 1,01 | 4 | 0,92 | 2 | 3,3 |

Due combinazioni a confronto:

| Combinazione | Rumore | Visibilità |
|---|---|---|
| Tagliaborse + Stracci del Becchino | 0,80 × 0,93 = **0,74** | 1,15 × 0,99 = **1,14** |
| Topo di Tetto + Mantello del Boia | 1,10 × 1,01 = **1,11** | 0,80 × 0,92 = **0,74** |

Il primo è silenzioso ma si vede; il secondo si nasconde bene ma si sente. È la tensione che le scelte devono creare.

### 17.3 Come è costruita la schermata

La scena contiene solo l'impalcatura: intestazione, tre pannelli, piè di pagina. Il contenuto viene **generato da codice** a partire dal catalogo:

- `ShowStep(step)` svuota la colonna sinistra e crea un `Button` per ogni voce del passo corrente. Tutti condividono un `ButtonGroup`, quindi uno solo può essere selezionato.
- Ogni pulsante, quando premuto, modifica la bozza (`_draft`) e chiama `Refresh()`.
- `Refresh()` ricostruisce il pannello centrale (descrizione, abilità con `PipBar`, modificatori in percentuale, tinte con un quadratino di colore generato al volo), aggiorna ritratto e manichino e la riga di riepilogo.
- `_Notification(NotificationTranslationChanged)` richiama `Refresh()` quando cambia la lingua, perché i testi composti con `Tr()` non si aggiornano da soli.

La bozza è una **copia** del profilo (`Clone()`): uscire con "Rinuncia" non modifica nulla. Solo "Nella notte" la consegna a `GameState.CommitProfile`.

L'anteprima 3D del manichino è un `SubViewport` con un proprio mondo (`own_world_3d = true`): una piccola scena 3D indipendente, con le sue luci, disegnata dentro un riquadro dell'interfaccia.

### 17.4 Il ritratto disegnato

`PortraitCard` disegna il volto con poligoni in `_Draw()`. Tutte le coordinate sono **frazioni** del riquadro (da 0 a 1) convertite in pixel da `P(x, y)`: il ritratto si adatta a qualsiasi dimensione. Ogni volto aggiunge i propri segni (butteri casuali con seme fisso, cicatrice del cappio, occhio bianco, marchio a forma di T, labbro spaccato, guance scavate). Serve a fissare la direzione artistica finché non ci saranno illustrazioni vere.

---

## 18. Il giocatore

**Codice:** `shared/player/PlayerController.cs`. **Scena:** `shared/player/Player.tscn`.

### 18.1 Il ciclo di un passo fisico

`_PhysicsProcess` esegue, 60 volte al secondo:

**1. Leggere l'input.**

```csharp
Vector2 input = Input.GetVector(MoveLeft, MoveRight, MoveForward, MoveBack);
```

Restituisce un vettore 2D con lunghezza al massimo 1: X positivo a destra, Y positivo **indietro** (W dà Y = −1). Se l'input è bloccato vale zero.

**2. Renderlo relativo alla camera.** Premere W deve far andare il personaggio "verso l'alto dello schermo", qualunque sia la rotazione della camera:

```csharp
Vector3 direction = new Vector3(input.X, 0f, input.Y).Rotated(Vector3.Up, yaw);
```

Il vettore 2D diventa un vettore 3D orizzontale (Y del 2D → Z del 3D, perché avanti è −Z), poi viene ruotato attorno all'asse verticale dello yaw della camera (45° all'avvio).

**3. Scegliere l'andatura**, in ordine di priorità: input bloccato da un'azione → *Immobile* (`Busy`); Shift tenuto premuto → *Di corsa* (*Al passo* se senza fiato, §18.6); furtivo attivato → *Furtivo*; altrimenti *Al passo*.

Il furtivo è un **interruttore** (CR-022): `_UnhandledInput` inverte `SneakToggled` a ogni pressione di C o Ctrl. Non dipende dal tasto tenuto premuto, quindi resta attivo finché il giocatore non preme di nuovo. La corsa, invece, si tiene: è un'azione consapevole e rischiosa, e al rilascio di Shift torna l'andatura scelta (decisione D-04). Durante un'azione l'andatura diventa *Immobile*, ma `SneakToggled` non cambia: finita l'azione il personaggio torna com'era.

**4. Accelerare verso la velocità voluta.**

| Andatura | Velocità |
|---|---|
| Furtivo | 1,6 m/s |
| Al passo | 3,2 m/s |
| Di corsa | 5,6 m/s |

Le componenti orizzontali della velocità si avvicinano a quella voluta con `MoveToward` a 14 m/s² (§5.2). Quella verticale è zero a terra, altrimenti aumenta con la gravità del progetto (9,8 m/s²).

**4 bis. Saltare** (solo con `JumpEnabled`, §18.5): se il salto parte, la velocità verticale diventa la spinta.

**5. Muovere.** `MoveAndSlide()` sposta il corpo e lo fa scivolare lungo i muri. Sulle tegole al bordo la deriva ricevuta da `SetSlip` (§26.19) si somma alla velocità orizzontale solo per questo movimento e poi si toglie: non entra nella velocità che accelera e frena. Senza deriva il passo è identico a prima di M2.7. Dopo il movimento, l'atterraggio di un salto (§18.5).

**6. Orientare il corpo.** Se la velocità orizzontale supera 0,3 m/s, il nodo `Visual` (non il corpo fisico) ruota verso la direzione di marcia con lo yaw calcolato da `Atan2(-vx, -vz)` (§6.4) e smorzamento k = 12. In furtivo il modello si abbassa all'82 % dell'altezza.

**7. Passi, fiato, visibilità, interazione, ombra d'atterraggio** (paragrafi seguenti).

### 18.2 I passi e il rumore

Un timer scandisce i passi: ogni 0,62 s in furtivo, 0,45 s al passo, 0,30 s di corsa. Da fermi il timer si azzera, quindi il primo passo dopo una sosta si sente subito.

A ogni passo:

```
raggio = RumoreAndatura × RumoreSuperficie × NoiseMultiplier del personaggio
NoiseBus.Emit(posizione, raggio, Footstep, giocatore)
```

| Andatura | Raggio base |
|---|---|
| Furtivo | 1,5 m |
| Al passo | 4,5 m |
| Di corsa | 9,0 m |

La superficie è quella della `SurfaceZone` con priorità più alta tra quelle in cui il giocatore si trova; fuori da ogni zona vale il selciato (×1,0). Il calcolo del rumore continua nel `NoiseBus` (§21).

`NoiseBus.Emit` restituisce il raggio effettivamente emesso, dopo il mascheramento: la barra del rumore dell'HUD (`NoiseLevel`) sale a quel valore diviso 12 m e scende di 1,2 unità al secondo. Così la barra mostra esattamente il numero che ricevono le guardie. È un indicatore, non entra nella simulazione.

### 18.3 La visibilità

```
Visibility = clamp(Exposure × VisibilityMultiplier × fattoreAndatura, 0, 1)
```

`Exposure` viene dal `LightSensor` (§20). Il fattore d'andatura vale 0,75 in furtivo, 1,0 al passo, 1,15 di corsa e 1,0 da *Immobile*, cioè durante un'azione come la serratura (neutro per decisione D-03). I quattro valori si regolano nell'Inspector del nodo `Player`, gruppo "Visibility by stance". `Visibility` è il numero che l'occhio dell'HUD mostra: una media del corpo. Le guardie, dall'iterazione 2, leggono invece la salienza di ogni parte del corpo (`PointSalience`, §22.2), con lo stesso fattore d'andatura.

### 18.4 L'interazione

`InteractProbe` è un'`Area3D` sferica di 1,6 m attorno al giocatore che guarda solo il layer 4 (oggetti interattivi). A ogni passo fisico `UpdateFocus` sceglie, tra le aree sovrapposte di tipo `Interactable` abilitate, la più vicina. Quando arriva la pressione di `interact` (in `_UnhandledInput`), il giocatore chiama `Focus.Interact(this)`, che emette il segnale `Interacted`. Chi deve reagire è collegato a quel segnale: per la porta del prologo è la porta stessa (`LockInteraction`, §23.3), che avvia lo scasso.

### 18.5 Il salto (M2.7, CR-050)

Spazio salta **solo dove il livello accende** `PlayerController.JumpEnabled` (spento per difetto; lo accende `RooftopsLevel`): in strada aprirebbe scorciatoie e cambierebbe le partite di riferimento. Spento, il tasto non viene neppure letto e l'ombra resta nascosta. I numeri sono in `shared/player/jump.tres` (`JumpDef`, residente, ADR-022), la logica in `JumpRules`.

| Voce | Valore |
|---|---|
| Spinta (`Push`) | 4,2 m/s, cioè 0,9 m d'altezza con la gravità di 9,8 m/s² |
| Tolleranza dopo il bordo (`CoyoteSeconds`) | 0,12 s |
| Tolleranza prima di toccare terra (`BufferSeconds`) | 0,12 s |
| Rumore d'atterraggio (`LandingNoise`) | 6 m, `NoiseKind.Impact`, × il fattore del mestiere (§18.7) |

Due timer, avanzati nel passo fisico: da quanto i piedi hanno lasciato terra (zero a terra) e da quanto è stato premuto Spazio (zero nel passo della pressione, `IsActionJustPressed`). Il salto parte se entrambi sono entro la loro tolleranza e l'input non è bloccato; poi tutti e due tornano a «mai», così una pressione dà un salto e non c'è un secondo salto nel tempo di tolleranza. Il controllo in aria è quello di terra (accelerazione di 14 m/s²). Un salto costa 8 di fiato. L'atterraggio di un salto (il corpo ha lasciato terra e la ritocca) emette il rumore d'impatto; le cadute senza salto non lo emettono. Portate: furtivo 1,4 m, al passo 2,7 m, di corsa 4,8 m in piano (Design n. 6 §3).

**Ombra d'atterraggio.** Con il salto acceso un disco scuro (`LandingShadow.tscn`, solo presentazione, `top_level`) sta sul primo corpo del layer `world` sotto i piedi. Lo trova il nodo `GroundRay` (`RayCast3D` spento), aggiornato dal giocatore con `ForceRaycastUpdate()` dopo il movimento: nessuna query costruita, nessuna allocazione. Un'asse crollata perde il layer e l'ombra passa sotto.

### 18.6 Il fiato (M2.7, CR-063, D-48)

Il fiato vale **ovunque**, anche in strada, e pesa solo a zero. Numeri in `shared/player/stamina.tres` (`StaminaDef`, residente), regola in `StaminaRules`, avanzata dal giocatore nel suo passo fisico dopo i passi.

| Voce | Valore |
|---|---|
| Massimo | 85 + 5 × Nerbo (`CharacterProfile.Sinew`): 95 Tagliaborse e Avvelenatore, 100 Strangolatore, 105 Topo di Tetto |
| Di corsa e in movimento (> 0,3 m/s) | −14 al secondo |
| Salto | −8 (−5 al Topo di Tetto, §18.7) |
| Al passo in movimento | +5 al secondo |
| Furtivo, fermo, *Immobile* | +14 al secondo (+18 al Topo di Tetto, solo sui tetti, §18.7) |
| A zero | Senza fiato (`Exhausted`): Shift tenuto va al passo finché il fiato non torna a 30 |

Da pieno si corre circa 6,8 s (Tagliaborse). Nelle partite di riferimento la corsa continua più lunga è 3,7 s (misura del passo 0 di M2.7): il fiato non arriva mai a zero e le partite restano identiche. Il giocatore pubblica `GameEvents.StaminaChanged(valore, massimo)` solo quando uno dei due cambia; l'HUD mostra il filo (§24.1). Stato esposto: `StaminaValue`, `StaminaMax`, `Exhausted`, `SecondWindUsed`.

### 18.7 Il mestiere sui tetti (M2.7, D-54)

Una sola risorsa, `shared/player/trade_traits.tres` (`TradeTraitsDef`, residente), con una tabella per numero e l'Id del mestiere come chiave; un Id mancante è un errore nel log. Spinta, portata del salto e velocità sono uguali per tutti.

| Mestiere | Scivolo delle tegole (`SlipScale`) | Tenuta delle assi cedevoli (`PlankHoldScale`) | Rumore d'atterraggio (`LandingNoiseScale`) | Secondo fiato (`SecondWind`) | Fiato di un salto (`JumpCostScale`) | Recupero da fermo e in furtivo sui tetti (`RoofRestScale`) |
|---|---|---|---|---|---|---|
| Topo di Tetto (`roofrat`) | ×0,75 | ×1 | ×0,6 | — | ×0,625 (5 punti) | ×1,285714 (18 al secondo) |
| Tagliaborse (`cutpurse`) | ×1 | ×1,2 | ×0,85 | — | ×1 | ×1 |
| Strangolatore (`garrotter`) | ×1 | ×1 | ×1 | — | ×1 | ×1 |
| Avvelenatore (`poisoner`) | ×1 | ×1 | ×1 | 40, una volta per tentativo | ×1 | ×1 |

I due vantaggi sul fiato sono di M2.18 (D-59): `StaminaRules.JumpCost` e `StaminaRules.RestGain`. Il secondo vale solo dove il livello accende il salto (`JumpEnabled`): in strada, in casa e nella trappola il numero di `stamina.tres` passa intatto.

Il giocatore moltiplica la deriva ricevuta da `SetSlip` e il rumore d'atterraggio; espone `IRoofWalker.PlankHoldFactor`, che `BreakablePlank` usa per l'asse cedevole toccata per prima (§26.19). Il secondo fiato (`StaminaRules.TakesSecondWind`): la prima volta che il fiato arriva a zero torna subito a 40, senza restare senza fiato; il tentativo successivo nasce con una scena nuova, quindi lo riavrà.

**L'ultimo tratto (M2.15).** Tre tabelle dello stesso file, lette da `RooftopsLevel`: `GreaseHoldScale` (Tagliaborse 0: prende il grasso al tocco, senza fermarsi), `DescentTimeScale` (Avvelenatore 0,9: giù in 4,2 s invece di 4,7), `DrainWorkScale` (Strangolatore ⅔: chiusino in 2 s invece di 3). Il Topo di Tetto non ne ha: il suo momento sono i tetti.

### 18.8 Salute e barcollamento (M2.14, CR-063, D-48, D-51)

`shared/player/health.tres` (`HealthDef`): 100 punti, pieni a ogni tentativo; nulla li ridà. `PlayerController.Wound(danno, secondi)` li toglie, solleva `GameEvents.HealthChanged` e fa barcollare: finché `StaggerLeft` è sopra zero Maiusc va solo al passo, mentre passo, furtivo e salto restano. Il barcollamento è × `StaggerScale` del mestiere (`trade_traits.tres`: Strangolatore 0,5). A zero il livello chiama `LevelAttempt.Fail()`. L'HUD mostra una seconda cucitura (`%Health`), che si strappa a ogni ferita e compare solo da feriti. Le regole pure sono in `HealthRules`. In strada non ferisce ancora nessuno.

---

## 19. La camera

**Codice:** `shared/player/CameraRig.cs`.

### 19.1 La vista isometrica

Il **rig** è un `Node3D` che segue il giocatore e ruota attorno all'asse verticale. La camera ortografica (`IsoCamera`) è sua figlia, posizionata una volta per tutte in `_Ready`:

```
pitch = 35°, distanza = 40 m
IsoCamera.Position = (0, sin(35°) × 40, cos(35°) × 40) = (0; 22,9; 32,8)
IsoCamera.Rotation = (−35°, 0, 0)       inclinata verso il basso
IsoCamera.Size     = 17 m               altezza dell'area inquadrata
```

Ruotando il rig, la camera gli gira attorno mantenendo sempre il giocatore al centro.

A ogni frame (`_Process`):

- la posizione del rig insegue quella del giocatore (smorzamento k = 6);
- lo yaw del rig insegue lo yaw obiettivo (k = 8).

Q e R sottraggono o aggiungono 90° allo yaw obiettivo: le quattro viste possibili sono 45°, 135°, 225°, 315°. Anche il livello può girare la vista, con la stessa curva: `TurnTo(gradi)`, o `TurnTo(gradi, atOnce: true)` alla partenza di una sezione (M2.15, la grondaia).

Lo yaw del rig è anche quello che `PlayerController` usa per rendere l'input relativo alla camera (§18.1). Il collegamento passa da `CameraRig.Current`, un riferimento statico impostato in `_EnterTree`.

### 19.2 La prima persona

`EnterFirstPerson(lookAt, scripted)`:

1. blocca l'input del giocatore (`InputLocked = true`) e nasconde il suo modello;
2. se c'è un punto da guardare, calcola lo yaw del corpo verso quel punto e il pitch della testa (limitato a ±0,7 rad, circa ±40°);
3. ruota il nodo `Head` e rende attiva la `FirstPersonCamera`;
4. cattura il mouse ed emette il segnale `ViewChanged(true)` (l'HUD accende la vignettatura).

Il mouse ruota la testa: 0,0025 radianti per pixel (400 pixel ≈ 57°), con limiti di ±1,2 rad (circa ±69°) in orizzontale e ±0,7 rad in verticale rispetto alla posa iniziale.

| Modalità | Come si entra | Come si esce |
|---|---|---|
| Libera (`scripted = false`) | V, se il giocatore non è bloccato | V |
| D'azione (`scripted = true`) | Dal codice, ad esempio la serratura | Solo dal codice (`ExitFirstPerson`) |

---

## 20. Luce e ombra

**Codice:** `shared/senses/LightSensor.cs`, `shared/level_kit/TorchFlicker.cs`, `shared/ui/LightGem.cs`.

### 20.1 L'idea

Il motore sa disegnare luci e ombre, ma non sa dire alla logica di gioco "quanto è illuminato quel personaggio". Leggere i pixel sarebbe lento e dipenderebbe dalla camera. Il `LightSensor` **ricalcola l'illuminazione in modo semplificato**, con raycast e una formula di attenuazione. È un modello: va tarato finché "sembra giusto" rispetto a ciò che si vede.

### 20.2 L'algoritmo

Ogni 3 passi fisici (20 volte al secondo), la luce si misura su **sette punti del corpo** (CR-023): testa, petto, spalla sinistra e destra, anca, ginocchio sinistro e destro. I punti seguono la postura: in furtivo le altezze scendono all'82 %, come il modello; le spalle e le ginocchia stanno ai lati del corpo secondo la direzione in cui il personaggio è girato. La tabella dei punti è in `Rules/PerceptionRules.Body`; il giocatore li fornisce al sensore tramite l'interfaccia `IBodyPoints`.

| Punto | Altezza in piedi | Di lato | Parte del busto? |
|---|---|---|---|
| Testa | 1,60 m | — | sì |
| Petto | 1,20 m | — | sì |
| Spalla sinistra / destra | 1,40 m | ∓ 0,24 m | no |
| Anca | 0,90 m | — | no |
| Ginocchio sinistro / destro | 0,45 m | ∓ 0,12 m | no |

```
per ciascun punto del corpo:
    somma = 0,04                                          luce ambiente minima
    per ogni luce del gruppo "stealth_light" visibile:
        somma += contributo(luce, punto)
    luce_del_punto = min(somma, 1)                        poi smorzata nel tempo
esposizione = media dei sette punti                       (l'occhio dell'HUD)
```

Il contributo dipende dal tipo di luce:

| Tipo | Contributo | Condizione |
|---|---|---|
| `OmniLight3D` | `energia × (1 − d/raggio)² × 0,5` | `d < raggio` e nessun muro tra punto e luce |
| `SpotLight3D` | come la omni | in più il punto è dentro il cono (`SpotAngle`) |
| `DirectionalLight3D` (luna) | `energia × 0,5` | il raggio dal punto verso il cielo (80 m nella direzione opposta alla luce) non tocca nulla |

`d` è la distanza dal punto alla luce; `(1 − d/raggio)²` è un'attenuazione quadratica che vale 1 sopra la luce e 0 al bordo del suo raggio. Il raycast usa solo il layer 1, quindi solo i muri fanno ombra: il corpo del giocatore e le guardie no.

La luce di ogni punto insegue il valore misurato con smorzamento k = 6. L'HUD mostra la media (`Exposure`); le guardie invece leggono **ogni punto da solo** (§22): una spalla che sporge nella luce conta anche se il resto del corpo è al buio.

### 20.3 Un esempio con i numeri

Giocatore a 2 m dalla torcia della strada, al chiaro di luna.

- Torcia: energia di base 2,2, raggio 7 m. `TorchFlicker` la fa oscillare attorno all'87,5 % della base, quindi circa 1,93.
- Attenuazione a 2 m: (1 − 2/7)² = 0,51.
- Contributo della torcia: 1,93 × 0,51 × 0,5 ≈ **0,49**.
- Luna: energia 0,6 → **0,30**.
- Somma: 0,04 + 0,49 + 0,30 = **0,83** (sotto il tetto di 1).

Con il Tagliaborse e il Mantello del Boia (fattore 0,8 × 0,99 = 0,79):

| Andatura | Visibilità |
|---|---|
| Al passo | 0,83 × 0,79 × 1,0 ≈ **0,66** |
| Furtivo | 0,83 × 0,79 × 0,75 ≈ **0,49** |

Nel vicolo buio, lontano dalle torce e coperto dalla luna, resta solo la luce minima: 0,04 × 0,79 ≈ **0,03**. È sotto la soglia di 0,08 sotto cui la guardia non vede nulla (§22).

### 20.4 Che cosa conta come luce

- Solo le luci nel gruppo `stealth_light`: le tre torce, la luna, la lanterna della guardia.
- La luce `Presence` del giocatore serve solo a far vedere il personaggio al giocatore: **non** è nel gruppo, quindi non lo tradisce.
- Il tremolio delle torce cambia `LightEnergy` e quindi influisce anche sulla furtività, in misura piccola. È una scelta voluta: la luce viva è meno affidabile.

### 20.5 L'occhio dell'HUD

`LightGem` disegna un occhio con due palpebre: l'apertura va da circa un terzo a quasi tutta l'altezza del controllo (metà apertura dal 16 % al 46 %), e il colore dal nero all'osso, in proporzione alla visibilità. Viene ridisegnato solo quando il valore mostrato cambia.

---

## 21. Il suono

**Codice:** `shared/senses/NoiseBus.cs`, `NoiseRingSpawner.cs`, `shared/level_kit/SurfaceZone.cs`.

### 21.1 Il modello

Un rumore è una **sfera**: un centro e un raggio in metri, la distanza alla quale si sente all'aperto. Il modello ha tre fasi.

**1. Emissione con mascheramento.**

```
raggio_emesso = raggio × (1 − 0,6 × AmbientMask)
se raggio_emesso ≤ 0,05 m: il rumore non viene nemmeno pubblicato
```

`AmbientMask` va da 0 (silenzio) a 1 (campana a pieno volume): un rumore forte attorno copre fino al 60 % dei passi. La formula e le costanti (0,6 di mascheramento massimo, 0,45 per muro) stanno in un solo punto, la classe pura `Rules/StealthRules`, usata dal bus e coperta dai test unitari.

**2. Pubblicazione.** `NoiseBus.Emitted` notifica in modo sincrono tutti gli iscritti (le guardie e il disegnatore di anelli).

**3. Ascolto con attenuazione dei muri.** Ogni ascoltatore chiama `CanHear`, che a sua volta usa `AudibleRadius`:

```
raggio = raggio_emesso
da = origine del rumore + 1 m in alto
a  = orecchie dell'ascoltatore
ripeti al massimo 3 volte:
    raycast da → a sul layer 1
    se non tocca nulla: esci
    raggio = raggio × 0,45                 ogni muro lascia passare il 45 %
    escludi il muro colpito e riprova
sente = raggio ≥ distanza(origine, ascoltatore)
```

Escludere il corpo colpito e ripetere serve a contare **corpi** diversi: un muro spesso conta una volta sola, due case in fila contano due volte.

**Uscita anticipata e sonda riusata** (M2.9, G-2, C-2). I muri possono solo ridurre il raggio (0,45 < 1): se l'ascoltatore sta oltre il raggio emesso, `CanHear` risponde «no» **prima di ogni raggio**. A distanza uguale al raggio il raggio si lancia come prima (confronto stretto), e senza muri `AudibleRadius` restituisce proprio il raggio emesso: il risultato è identico per costruzione, e lo scenario `hearing_is_unchanged` lo prova su oltre mille coppie. Ogni ascoltatore ha la sua **sonda** (`HearingProbe`, in `shared/senses/`): la query del raggio e l'elenco dei muri esclusi, creati una volta da `PerceptionComponent.Attach` e riusati per ogni rumore e per le grida dei compagni (`AlliesComponent.TakeShout`). L'elenco si svuota a ogni rumore e si riassegna alla query dopo ogni muro (in C# la proprietà `Exclude` restituisce una copia); il dizionario del risultato si rilascia subito (`using`). Senza sonda (`dev/`) `AudibleRadius` crea una query per muro, come prima. Nessun oggetto di Godot statico nel bus (ADR-022, regola 3).

### 21.2 Le superfici

| Superficie | Moltiplicatore | Nel prologo |
|---|---|---|
| Paglia | ×0,45 | accanto al carro |
| Fango | ×0,70 | nel vicolo |
| Selciato | ×1,00 | ovunque non ci sia altro |
| Assi | ×1,25 | passerella fino alla porta (priorità 1) |
| Ghiaia | ×1,60 | metà strada e cortile |
| Assi che scricchiolano (`CreakingWood`) | ×1,60 | centro dei tre gradini consumati della scala del mercante (M2.4, S4) |
| Assi lungo il muro (`WallWood`) | ×0,70 | lato del muro della scala del mercante (M2.4, S4) |
| Tegole (`Tiles`) | ×1,00 | tutto ciò che sta sopra 4,2 m nella scena dei tetti (M2.14): il rumore è quello del selciato, cambia solo la scritta. Le assi hanno una zona loro, a priorità più alta: `Wood` quella solida e quella del gatto, `CreakingWood` la marcia e la cedevole; la zona sparisce con l'asse che si rompe |
| Acqua (`Water`) | ×1,50 | l'acqua del Canale (M2.16); il marciapiede e i cunicoli dei tubi restano pietra (`Cobble`) |

I valori di M2.4, `Tiles` di M2.14 e `Water` di M2.16 stanno **in coda** a `SurfaceType`: le scene salvano la superficie come numero, e i valori esistenti non si spostano. Le chiavi del nome sull'HUD sono `SURFACE_CREAKINGWOOD`, `SURFACE_WALLWOOD` e `SURFACE_TILES`.

Ogni `SurfaceZone` è un'`Area3D` sul layer 5 che guarda solo il giocatore. Quando il giocatore entra o esce, la zona lo avvisa (`EnterSurface`/`ExitSurface`); il giocatore tiene la lista delle zone in cui si trova. Se le zone si sovrappongono vince quella con la **priorità** più alta (proprietà `Priority` di `Area3D` nell'Inspector): così la passerella di assi copre la ghiaia del cortile.

### 21.3 Un esempio con i numeri

Tagliaborse (Passo 4 → 0,93) con il Mantello del Boia (rumore 1,10), al passo, sulla ghiaia:

- raggio: 4,5 × 1,60 × 1,10 × 0,93 ≈ **7,4 m**;
- una guardia a 6 m in campo aperto **lo sente** (7,4 ≥ 6);
- la stessa guardia a 6 m dietro un muro: 7,4 × 0,45 ≈ 3,3 m → **non lo sente**;
- durante il picco della campana: 7,4 × 0,4 ≈ 3,0 m → **non lo sente** nemmeno in campo aperto.

Lo stesso personaggio in furtivo sulla paglia: 1,5 × 0,45 × 1,10 × 0,93 ≈ **0,7 m**. Praticamente inudibile, e sotto la soglia di 0,8 m per cui non viene nemmeno disegnato l'anello.

### 21.4 La campana dell'abbazia

Il nodo `Bell` del prologo (componente `AmbientNoiseSource`, §23.1) suona la campana ogni 32 s per 7 s (la prima volta dopo 16 s). Durante il suono `AmbientMask` segue un inviluppo a trapezio:

```
t = tempo trascorso / 7            (da 0 a 1)
AmbientMask = clamp(min(4t, 3(1 − t)), 0, 1)
```

| Momento | `AmbientMask` | Raggio dei passi |
|---|---|---|
| 0 s | 0 | 100 % |
| 1,75 s | 1 (picco raggiunto) | 40 % |
| da 1,75 a 4,67 s | 1 | 40 % |
| 7 s | 0 | 100 % |

La campana avanza nel passo fisico (60 volte al secondo, §21.7): la maschera cambia solo tra un passo e l'altro, e nello stesso passo tutti i rumori la vedono uguale.

**A martello (M2.5, la trappola).** `AmbientNoiseSource.Hammer()` fa suonare la campana senza pause: dal passo fisico successivo la copertura sale dal valore che ha (0 se la campana tace, quello del rintocco in corso altrimenti) con la pendenza di un rintocco (`Rise` per `Seconds`: piena dopo 7/4 = 1,75 s) e **resta a 1** finché `StopHammer()` (`BellRules.HammerEnvelope`, regola pura). `RingingChanged(true)` all'inizio (se non suonava già), `(false)` all'arresto; `Ringing` è vero e `SecondsToNext` 0 per tutto il tempo; `Hammering` dice il modo. Dopo `StopHammer` torna il ciclo periodico da un `Every` intero. Maschera piena 1 (S2): i passi perdono il 60 % del raggio (`StealthRules.MaxMaskCut`), come al culmine di un rintocco. Fino alla chiamata il comportamento periodico è quello di sempre: la strada non cambia. Le guardie non emettono passi: «copre i passi delle guardie» vale solo per il suono (M2.10).

### 21.5 Gli anelli a terra

`NoiseRingSpawner` è iscritto al bus. Per ogni rumore di almeno 0,8 m crea un toro piatto (una "ciambella" di mesh) al livello del suolo, lo allarga da 0,2 al raggio del rumore in 0,7 s mentre lo rende trasparente, poi lo distrugge. Il raggio disegnato è quello **emesso**, prima dei muri: mostra fin dove arriverebbe all'aperto.

### 21.6 Limiti del modello

- Il suono viaggia in linea retta: non gira gli angoli e non passa meglio da una porta aperta che da un muro (CR-002).
- La quota conta poco: il raggio parte da 1 m sopra l'origine. L'udito resta **in 3D**: la fascia verticale della vista (§22.2, D-43) non lo riguarda; un solaio fra i piani attenua come un muro.
- Tutti i corpi del layer 1 attenuano allo stesso modo, che sia un muro di pietra o una cassa di legno.

### 21.7 Il tempo fisico dei rumori (FIX-007)

Ogni rumore nasce **dentro il passo fisico** (`_PhysicsProcess`): i passi del giocatore e la serratura. `NoiseBus.Emitted` notifica gli ascoltatori in modo sincrono e ognuno fa i suoi raycast in quel momento (§21.1), quindi un rumore emesso nel passo fisico viene ascoltato con il mondo fisico coerente e con la frequenza fissa di 60 passi al secondo, qualunque sia la frequenza del monitor.

Fino a M1.8 la serratura e la campana avanzavano in `_Process`, cioè a ogni frame disegnato: a 144 Hz la serratura faceva 144 passi di lavoro al secondo, a 60 Hz 60, e i suoi raschi venivano emessi fuori dal passo fisico (9 in tre partite del percorso di riferimento). Da M1.8 `LockInteraction` e `AmbientNoiseSource` usano `_PhysicsProcess`; il `NoiseBus` non è cambiato: è bastato togliere l'unico emettitore che stava fuori.

| Regola | Perché | Controllo |
|---|---|---|
| Un componente che emette rumori o cambia `AmbientMask` avanza in `_PhysicsProcess` | Gli ascoltatori fanno raycast nell'emissione; la durata non deve dipendere dagli FPS | scenario `noises_are_emitted_in_physics` (0 rumori fuori dal passo fisico in tre partite) |
| Chi cambia `AmbientMask` ha una `process_physics_priority` più bassa di chi emette | Nello stesso passo l'emettitore vede la maschera aggiornata (§23.3) | scenario `prologue_is_wired_with_the_kit` |
| Le azioni «appena premute» lette nel passo fisico usano `Input.IsActionJustPressed` lì dentro | Chiamata nel passo fisico, Godot la confronta con il contatore dei passi fisici: una pressione arrivata tra due passi vale per il passo successivo, una volta sola | scenari `sneak_is_a_toggle`, `prologue_is_wired_with_the_kit` (S annulla lo scasso) |

La serratura dura quindi lo stesso numero di passi fisici a ogni frequenza del monitor: con `LockpickSeconds` 1,5 s, 90 passi sia a `--fixed-fps 60` sia a `144` (scenario `lock_time_is_fps_independent`, da lanciare alle due frequenze).

### 21.8 Il suono che si sente (M2.10)

Fin qui «suono» voleva dire il **rumore di gioco**: il `NoiseBus` e i suoi raggi, che le guardie ascoltano. Da M2.10 c'è anche il suono che sente il committente in cuffia, ed è **solo presentazione**: ascolta gli eventi che esistono già e non decide nulla. Il gioco non sa che c'è (test d'architettura); le partite di riferimento restano identiche seme per seme.

**Sintesi (S1).** Ogni suono è generato da codice da `ThePaleStitch.Audio.SoundSynth` (`shared/audio/synth/`, C# puro senza Godot, compilato anche dai test): PCM a 16 bit mono a 22 050 Hz, picco a −1,4 dBFS. Nessun file audio, nessun programma esterno (G11). Il rumore viene da un `System.Random` con **seme costante** derivato dal generatore e dalla variante: gli stessi byte a ogni avvio, nessun numero casuale della partita (G8).

| Generatore | Che cosa fa | Chiavi |
|---|---|---|
| `Footstep` | rumore filtrato a impulso (tacco e suola), colpo grave (`Body`), grana (`Grain`) | `step_cobble`, `step_straw`, `step_gravel`, `step_wood`, `step_mud`, `step_wallwood`, `step_tiles` (uguale a `step_cobble`) |
| `CreakingStep` | passo sordo più un cigolio a frequenza che scivola (`Pitch` → `PitchEnd`) | `step_creakingwood` |
| `Bell` | parziali non armoniche con decadimento lungo; un rintocco per giro, **in anello** | `bell_toll` |
| `Scrape` | rumore in banda stretta (`Pitch`) con tremolio (`Grain`) | `lock_scrape` |
| `Click` | due transienti: il chiavistello che scorre e lo scatto | `lock_open` |
| `DoorCreak` | treno di impulsi «stick-slip» che accelera, colpo dell'anta in fondo | `door_open` |
| `Shout` | dente di sega con glissando e vibrato attraverso due formanti di vocale aperta: nessuna parola | `guard_shout` |
| `AlarmChord` | bordone di dente di sega desintonizzati, accordo minore con l'ottava sotto | `alarm_sting` |

**Banca (S3).** `shared/audio/sound_bank.tres` (`SoundBank`, risorsa residente come gli archetipi, ADR-022) tiene un `SoundDef` per chiave: generatore e parametri (`Seconds`, `Pitch`, `PitchEnd`, `Tone`, `Grain`, `Body`, `Variants`), `Bus`, `VolumeDb` (≤ 0 dB) e, per i suoni posizionati, `UnitSize` e `MaxDistance`. `ReferenceRadius` = **9 m**: un passo di raggio *r* suona a `20·log10(r / 9)` dB oltre al suo volume, quindi la corsa sui ciottoli è a 0 dB, il furtivo sulla paglia molto sotto, e sotto la campana il passo si attenua come il suo anello (il raggio è già mascherato). Nessun numero nel codice (G4); `SoundBank.Validate` controlla la banca come `ArchetypeDef.Validate` gli archetipi.

**Bus (S2).** `default_bus_layout.tres`, nella radice del progetto: Godot lo carica da solo, senza righe in `project.godot`.

| Bus | Volume | Che cosa ci passa |
|---|---|---|
| `Master` | 0 dB | tutto |
| `Effects` | −6 dB | passi, serratura, porte |
| `Ambience` | −8 dB | campana |
| `Voice` | −4 dB | grida delle guardie (e, da M2.2, la voce del cartello) |
| `Music` | −10 dB | accordo d'allarme (e la musica, più avanti) |

**Come si cambia un volume.** Un bus: pannello *Audio* in basso nell'editor, si trascina il cursore del bus e si salva il layout (`default_bus_layout.tres`). Un suono: si apre `shared/audio/sound_bank.tres` nell'Inspector, si espande `Sounds`, si sceglie la voce e si cambia `VolumeDb` (mai sopra 0). Nessun codice da toccare; `SoundSynthTests` controlla che ogni chiave abbia un bus del layout e un volume ≤ 0 dB, e le partite non cambiano.

**Chi suona: `SoundBoard`.** Un nodo `Audio` (`ThePaleStitch.Audio.SoundBoard`) **in fondo** alla scena di gioco del livello (S4), con la banca, il percorso della campana, della serratura e delle porte. Al `_Ready` sintetizza i flussi (`AudioStreamWav` posseduti dal nodo, nessuna cache statica, rilasciati in `_ExitTree`) e crea **una volta** i suoi player: quattro per i passi, usati a turno, e uno per ogni altra chiave; nessun nodo nuovo per suono, nessun pool (Architettura §13.11). Ha solo `_Process` (la campana); nessun `_PhysicsProcess`, corpo, gruppo; non emette rumori né eventi. L'ascoltatore è la camera attiva. I suoni posizionati (`Positional` nella banca: raschio e grido) prendono il volume dalla distanza fra camera e origine, calcolata alla partenza: mai `AudioStreamPlayer3D` (§26.26).

| Evento (esistente) | Suono |
|---|---|
| `GameEvents.PlayerChanged` → `SurfaceKey` | ricorda la superficie (`SURFACE_GRAVEL` → `step_gravel`); nessun suono |
| `NoiseBus.Emitted`, `Footstep` | passo della superficie ricordata, una delle 4 varianti a turno, a `VolumeDb + 20·log10(raggio / 9 m)`: furtivo più piano, corsa più forte, sotto la campana attenuato come l'anello |
| `NoiseBus.Emitted`, `Tool` | `lock_scrape`, all'origine del rumore |
| `NoiseBus.Emitted`, `Voice` | `guard_shout`, all'origine del rumore |
| `AmbientNoiseSource.RingingChanged` + `NoiseBus.AmbientMask` (letta in `_Process`) | `bell_toll` in anello dal primo rintocco, a `VolumeDb + 20·log10(maschera)`: sale, tiene e si spegne con la copertura; finché la maschera è sopra zero suona (anche a martello) |
| `LockInteraction.Opened` | `lock_open` |
| `DoorLeaf.Opened` (porta del mercante, porta dello studio) | `door_open` |
| `GameEvents.AlarmRaised` | `alarm_sting`, una volta per tentativo (la ripartenza ricarica la scena) |

Per gli scenari: `Played` (quante volte per chiave), `LastVolumeDb` (ultimo volume per chiave), `StepKey`, `SynthesisMs` (tempo della sintesi al caricamento, budget 50 ms per S2).

**Headless.** Nel cloud e nel `verify` Godot usa il driver audio fittizio: si prova il cablaggio (eventi → suoni, bus, volumi) e la sintesi come dati; l'ascolto si fa sul PC, in cuffia.

---

## 22. La guardia

**Codice:** `shared/actors/` (attore, componenti in `components/`, cervello e stati in `brain/`). **Scena:** `shared/actors/Watchman.tscn`.

Dall'iterazione 2 di M0 (CR-023, CR-024) la guardia non guarda più "il giocatore" come un punto solo, ma le sue parti del corpo; vede anche di lato, sente una presenza vicina, si volta di scatto e si guarda attorno da sola. Le regole numeriche stanno in `Rules/PerceptionRules`, pure e coperte dai test.

### 22.0 Com'è fatta: un attore a componenti (M1.3)

Dal 28 novembre 2026 (CR-030, D-16) la guardia non è più una classe sola. È un **attore** (`Actor`) con dei **componenti**, nodi figli che si vedono nell'albero della scena `Watchman.tscn`, ognuno con un compito:

| Nodo figlio | Classe | Che cosa fa | Paragrafo |
|---|---|---|---|
| `Perception` | `PerceptionComponent` | Vista per parti del corpo, periferia, presenza, contatto, dentro la **fascia verticale** attorno agli occhi (M2.9, D-43); ascolta il `NoiseBus`. Produce i **percetti** (`Percepts`): solo fatti, nessuna decisione. Espone `RaiseGaze`/`LowerGaze`, il contratto dello sguardo alzato | §22.2, §22.5 |
| `Awareness` | `AwarenessComponent` | Il sospetto (0–1) e il picco dell'indagine; ogni senso lo alimenta con una formula di `Rules`. L'**allerta a quattro livelli** (inquietudine e livello) | §22.3, §22.7 |
| `Gaze` | `GazeComponent` | Preavviso, scatto, fissa; sguardi spontanei con il generatore del seme | §22.1, §22.4 |
| `Locomotion` | `LocomotionComponent` | Navigazione, rotazione, gravità | §22.6 |
| `LightCarrier` | `LightCarrierComponent` | Alza la lanterna durante preavviso e sguardo | §22.6 |
| `Mark` | `MarkComponent` | Il segno `?` / `!` sopra la testa | §22.1 |
| `Brain` | `WatchBrain` | Il **modo di pensare**: stati della ronda e decisioni | §22.1 |
| `Allies` | `AlliesComponent` | La **rete d'allarme** (M1.7): grida, ascolta le grida dei compagni, vede i compagni perlustrare | §22.9 |

**I numeri stanno nell'archetipo** (M1.4, CR-031, D-17). Nessun componente ha numeri propri nell'Inspector: tutti leggono dalla risorsa `Archetype` del nodo `Watchman`, che punta a `shared/actors/archetypes/watchman.tres`. L'archetipo raccoglie tre profili, file separati che altri archetipi possono riusare, più i numeri della condotta:

| File | Classe | Contenuto |
|---|---|---|
| `watch_senses.tres` | `SenseProfile` | Cono focale (20 m, 38°), riconoscimento (10 m), periferia (6 m, 90°), occhio per il movimento (0,6 m/s), contatto (1,3 m), fascia verticale ±2 m (`VerticalBand`, M2.9, D-43) |
| `watch_awareness.tres` | `AwarenessProfile` | Guadagni della vista (1,6) e della presenza (0,8), sospetto dalla periferia (0,3), oblio (0,22/s), inquietudine (0,25), soglia d'indagine (0,4); allerta (§22.7): grazia (60 s), ritmo del tempo (1/60 al s), peso di indagini (0,35) e scatti di testa (0,10), soglia della caccia (0,8), ritorno alla calma (1/120 al s), i tre gradini sopra il calmo |
| `watch_alert_restless.tres`, `watch_alert_suspicious.tres`, `watch_alert_hunting.tres` | `AlertLevelProfile` | Effetti dei gradini *inquieto*, *sospettoso*, *in caccia*: soste, passo, cono, vista (§22.7) |
| `watch_gaze.tres` | `GazeProfile` | Preavviso (0,6 s), scatto (9 rad/s), fissa (1,5 s; metà per i rumori), sguardi (media 10 s, fissa 1,2 s, quota verso i nascondigli 0,5) |
| `watchman.tres` | `ArchetypeDef` | I tre profili; modo di presidiare `Patrol` (M1.7); velocità (1,5 e 2,4 m/s), soste (1,5 s), sguardo attorno (3,5 s), perlustrazione (soglia 0,5, 12 m, 3 nascondigli, 2 s, oblio ×0,3), raggio delle tappe della ronda estesa (6 m), tolleranza di piano 1,5 m (`StoreyTolerance`, M2.9, S2), rotazione (k = 6), ricalcolo del percorso (FIX-013), lanterna portata (`CarriesLantern`), +0,35 m, k = 14; fazione `Watch` e grido a 14 m (M1.7, §22.9) |
| `sentry_senses.tres`, `sentry_gaze.tres`, `sentry.tres` | `SenseProfile`, `GazeProfile`, `ArchetypeDef` | **La sentinella, solo dati** (M1.7, S1): modo `Post`; cono focale 24 m e 60° (semiapertura 30°), periferia 5 m e ±70°; fascia ±2 m e tolleranza di piano 1,5 m come la guardia; sguardi in media ogni 7 s da calma, il 70 % verso i nascondigli; perlustrazione entro 8 m (`SearchRadius`); nessuna lanterna (`CarriesLantern = false`, `LanternRaise` 0). Riusa `watch_awareness.tres`; gli altri numeri sono quelli della guardia, compresi fazione `Watch` e grido a 14 m |

Le classi delle risorse non hanno valori predefiniti nel codice: i numeri esistono solo nei `.tres` (G4). Una risorsa nuova parte vuota; all'avvio l'attore la valida (`ArchetypeDef.Validate`) e scrive nel pannello Output un errore per ogni valore mancante o fuori intervallo. Lo stesso controllo lo fa lo scenario `archetypes_are_valid`. I test unitari `ArchetypeTests` sono la tabella ufficiale dei valori della guardia: cambiare un numero è un cambio di gameplay, da accompagnare con nuove partite di riferimento (§29.4). I componenti leggono i valori dal vivo: con il gioco avviato dall'editor puoi cambiarli nell'albero remoto (§10.3) e vederne subito l'effetto.

**I valori dell'archetipo sono valori base** (M1.6, D-22): quelli di una guardia a difficoltà *normale* a fine gioco. Alcuni li moltiplica il **profilo di difficoltà**, con fattori che dipendono dal grado scelto e dall'avanzamento nel gioco; l'attore li risolve una volta per tentativo in `Actor.Pace` (§22.8).

**Che cosa percepisce** (M1.5, CR-010): i sensi non conoscono la classe del giocatore, ma un contratto, `IPerceivable` (in `shared/senses`). Chiedono punti del corpo, quali sono busto, quanto spicca ciascuno, velocità e postura. Il giocatore lo implementa; in futuro lo implementeranno un cadavere, una porta aperta, un alleato in allarme. Quando una guardia dà l'allarme, l'attore lo annuncia con `GameEvents.AlarmRaised`: il livello e l'HUD lo ricevono da lì.

Il **cervello** (`Brain`) ragiona sempre con lo stesso schema, un *metodo modello* (`Tick`, non modificabile dalle sottoclassi):

```
Tick(dt):
    Awareness.PassTime(dt)           il tempo nel livello avanza (allerta, §22.7; dal M1.6)
    se non è in allarme:
        percetti = Perceive()        i sensi dicono che cosa c'è
        Appraise(percetti)           quanto preoccuparsi; dove guardare
        Decide(percetti)             che cosa fare: il punto in cui gli archetipi differiscono
        Idle()                       ciò che fa da sé quando è tranquillo (gli sguardi)
    Act()                            lo sguardo in corso, oppure lo stato corrente
```

Gli **stati** sono classi (`PatrolState`, `InvestigateState`, `SearchState`, `AlarmState`, in `brain/WatchStates.cs`), ciascuno con i propri dati (il timer della sosta, la coda dei nascondigli). `WatchBrain` li crea e decide le transizioni. La **sentinella** (M1.7) non è una sottoclasse: è un archetipo, `sentry.tres`, con `Duty = Post`; lo stesso `WatchBrain` la tiene al posto, senza caccia, e lei si volta, indaga e perlustra vicino. Una sottoclasse di `WatchBrain` serve solo a un modo di decidere davvero diverso.

**Il corpo che si vede** (M2.9, ADR-021). L'aspetto della guardia non sta in `Watchman.tscn`: il nodo `Visual` istanzia `shared/actors/bodies/watchman_visual.tscn` (tunica, elmo, nasale). Il contratto, per la corsia Resa (M2.3) e per i modelli con scheletro (M3): `Visual` è un `Node3D` figlio diretto del corpo, all'origine, e **il gioco non legge i suoi figli**; si può vestire, sostituire o animare senza toccare sensi e cervello. Restano nella scena di gioco `Collision`, `Lantern` (luce di gioco, con il vetro `Glass` come figlio finché M3 non aggancia la lanterna alla mano, S3), `Eyes`, `NavAgent`, `Mark` e i componenti. Il **giocatore** ha già il suo `Visual`: `Player.tscn` istanzia `shared/player/Mannequin.tscn`; `PlayerController` lo ruota e lo scala (andatura) e ne legge la rotazione per i punti del corpo (mai i figli), `CameraRig` lo nasconde in prima persona, `Mannequin.Apply(DyeDef)` applica le tinte del costume; il giocatore si trova con il gruppo `player` (`PlayerController.Group`). `Mannequin.tscn` e `Mannequin.cs` restano dove sono e passano alla corsia Resa (S1).

Due regole tengono le partite identiche (G2, G8). I componenti non hanno un `_PhysicsProcess` proprio: è l'attore che, a ogni passo fisico, chiama nell'ordine il cervello, il movimento e infine la lanterna e il segno. E ogni casualità passa da `Actor.Random`, il generatore del seme. La classe `Watchman` resta come **facciata**: tiene i dati dell'istanza (ronda, nascondigli, posto di guardia) ed espone in sola lettura lo stato (`Suspicion`, `Current`, `Look`…) che usano HUD, livello e banco.


### 22.1 La macchina a stati

```mermaid
stateDiagram-v2
    [*] --> Ronda
    Ronda --> Indagine: sospetto ≥ 0,4 per ciò che vede o sente
    Ronda --> Indagine: sente un rumore
    Indagine --> Indagine: nuovo indizio (nuova meta)
    Indagine --> Perlustrazione: guardato attorno 3,5 s, ma il sospetto era salito oltre 0,5
    Indagine --> Ronda: guardato attorno 3,5 s, sospetto basso
    Perlustrazione --> Indagine: nuovo indizio
    Perlustrazione --> Ronda: controllati fino a 3 nascondigli
    Perlustrazione --> Caccia: controllati i nascondigli, livello in caccia
    Indagine --> Caccia: guardato attorno, livello in caccia
    Ronda --> Caccia: il livello sale a in caccia (al primo passo)
    Caccia --> Ronda: il livello scende (dal punto di ronda più vicino)
    Caccia --> Indagine: sospetto ≥ 0,4 per ciò che vede o sente
    Ronda --> Allarme: sospetto = 1
    Indagine --> Allarme: sospetto = 1
    Perlustrazione --> Allarme: sospetto = 1
    Caccia --> Allarme: sospetto = 1
    Allarme --> [*]: il livello ricomincia
```

**La caccia (`Hunt`, M1.6, CR-026)** prende il posto della ronda quando il livello d'allerta è *in caccia* (§22.7): la guardia lascia il giro e controlla **tutti** i nascondigli, a ciclo (§22.6). Dalla caccia si passa all'indagine come dalla ronda, con lo stesso evento d'inquietudine; la caccia tranquilla calma la guardia come la ronda tranquilla. «Torna al giro», dopo un'indagine o una perlustrazione, vuol dire caccia se il livello è *in caccia*, ronda altrimenti. Una sentinella (archetipo con `Duty = Post`, o istanza con `Sentry` forzato) non va a caccia: resta al suo posto. Da *sospettoso* lo stato resta `Patrol`, con le tappe extra della ronda estesa (§22.6).

Sopra gli stati c'è lo **sguardo** (`LookPhase`), che può interrompere qualsiasi stato tranne l'allarme:

| Fase | Durata | Che cosa fa la guardia | Che cosa vede il giocatore |
|---|---|---|---|
| Preavviso (`Warning`) | 0,6 s base (D-06, `ReactionTime`); l'effettivo dipende da difficoltà e avanzamento (0,78 s a *normale* nel prologo, §22.8) | Si ferma e alza la lanterna | Il segno `?` ocra sopra la testa, la luce che sale |
| Scatto (`Turning`) | finché è girata verso il punto | Ruota a 9 rad/s (circa 500°/s) | La guardia si volta di colpo |
| Fissa | 1,5 s (1,2 s per gli sguardi spontanei) | Resta girata e guarda; ogni nuovo indizio prolunga | — |

A ogni passo fisico la guardia:

1. se non è in allarme, i sensi riferiscono (`Perceive`), il cervello valuta e decide (`Appraise`, `Decide`) e, in ronda o in caccia, passa all'una o all'altra secondo il livello d'allerta, si calma se non percepisce nulla e scorre il timer degli sguardi spontanei (`Idle`);
2. se uno sguardo è in corso lo esegue, altrimenti esegue lo stato corrente (`Act`);
3. si muove con `MoveAndSlide` (`LocomotionComponent.Apply`);
4. aggiorna lanterna e segno sopra la testa: niente, `?` sopra 0,25 di sospetto o durante il preavviso, `!` rosso in allarme.

L'udito non è nel ciclo: il `PerceptionComponent` riceve l'evento dal `NoiseBus` e lo passa al cervello (`Hear`). Fanno eccezione le grida dei compagni, che aspettano il passo successivo, e i loro passi, che si ignorano (§22.9).

### 22.2 Il campo visivo: cono focale e periferia

| Zona | Ampiezza | Profondità | Che cosa produce |
|---|---|---|---|
| **Focale** | 38° per lato (76° in tutto) | 20 m (prima 14) | Il giudizio vero e proprio, parte per parte (§22.3) |
| **Periferia** | fino a 90° per lato | 6 m | Una parte illuminata, o un'ombra **che si muove**, lo fa voltare (sguardo); il sospetto sale almeno a 0,3. Mai l'allarme |
| **Presenza** | tutto attorno | 2,5 m in piedi, 1,0 m in furtivo | Chi gli sta così vicino viene "sentito" (respiro, stoffa, un'ombra): sospetto che cresce e scatto verso di lui, a meno che un muro li separi |
| **Contatto** | tutto attorno | 1,3 m | Come prima: ci sbatte contro, il sospetto sale di 1,6 al secondo qualunque sia la luce |

La periferia si ferma a 90° perché la guardia porta un elmo con il nasale. Per ogni punto del corpo il calcolo è:

```
angolo = angolo orizzontale tra lo sguardo e il punto
zona = Focale se angolo ≤ 38° e distanza ≤ 20 m
       Periferia se angolo ≤ 90° e distanza ≤ 6 m
       altrimenti Fuori
se il punto è fuori dalla fascia verticale: Fuori     (prima del raggio, M2.9)
se un muro sta tra gli occhi e il punto: Fuori
salienza = luce del punto × fattore del personaggio × fattore dell'andatura     (0..1)
```

**La fascia verticale** (M2.9, D-43). Vista, presenza e contatto arrivano solo entro `VerticalBand` (**2 m**, in `watch_senses.tres` e `sentry_senses.tres`) sopra e sotto gli occhi: `PerceptionRules.InBand(dy, sotto, sopra)`, con `dy = quota del punto − quota degli occhi`, bordi compresi. Un punto del corpo fuori fascia è `Fuori` **prima** del raggio (un raggio in meno, mai uno in più); la presenza vuole la testa in fascia, il contatto il petto; anche `SeesInFocus` (il compagno visto perlustrare, §22.9) la rispetta. Le distanze restano in pianta (`FlatDistance`) e le formule non cambiano. L'udito non c'entra: resta in 3D (§22.5).

| Esempio (occhi a 1,62 m dal piano della guardia) | `dy` | Esito |
|---|---|---|
| Stesso piano: testa a 1,60 m, ginocchio accucciato a 0,37 m | da −1,25 a −0,02 | dentro: sul piano la fascia non taglia mai (scarto massimo 1,52 m) |
| A metà rampa, piedi a 1,5 m: testa a 3,10 m | +1,48 | dentro: visto |
| Sul ballatoio, calpestio a 3,0 m: testa a 4,60 m, ginocchio a 3,45 m | da +1,83 a +2,98 | testa, spalle, petto e anca fuori; presenza (testa) fuori. Le **ginocchia** (+1,83) restano in fascia: si vedono solo se la linea passa dal vano, cioè con il giocatore sul bordo |
| Guardia sul ballatoio, giocatore al piano terra sotto il vano | da −4,6 a −3,2 | fuori |

**Lo sguardo alzato** (D-43, contratto per M2.7). `PerceptionComponent.RaiseGaze(sopra)` porta il bordo superiore della fascia a `sopra` metri; quello inferiore resta `VerticalBand`; `LowerGaze()` torna al profilo. Il numero lo passa lo stato che alza la lanterna verso i tetti, dalla sua risorsa: in M2.9 **nessuno stato lo chiama**, solo lo scenario `floor_raised_gaze_sees_above`.

La **salienza** è "quanto spicca" quella parte: la luce che la colpisce (§20), il costume e l'Ombra del personaggio (§17.2), l'andatura (0,75 in furtivo, 1 al passo, 1,15 di corsa, 1 durante un'azione).

### 22.3 Il giudizio della vista focale (regola D-05)

Tra le parti visibili nel cono focale si prendono la salienza più alta del **busto** (testa e petto) e quella più alta degli **arti** (spalle, anca, ginocchia):

| Verdetto | Quando | Effetto sul sospetto |
|---|---|---|
| **Riconosciuto** | busto con salienza ≥ 0,30 entro 10 m | **Allarme immediato**: ha visto la faccia |
| Busto in luce lontano | busto ≥ 0,30 oltre 10 m | Sale di salienza × vicinanza × 1,6 al secondo; l'allarme arriva se resta in vista |
| **Arto in luce** | solo arti ≥ 0,30 | Sale **subito ad almeno 0,6** (forte sospetto) e poi cresce, ma **mai oltre 0,9**: senza il busto niente allarme. La guardia si ferma e fissa quel punto (tempo di reazione: è un ladro o un bagliore?) |
| Ombra | tutto sotto 0,30 ma qualcosa sopra 0,08 | Sale lentamente, tanto più quanto la figura "stacca" dal buio e **il doppio se si muove** |
| Niente | tutto sotto 0,08 | Il sospetto cala di 0,22 al secondo (0,066 durante la perlustrazione) |

La vicinanza è la stessa di prima: `0,25 + 0,75 × (1 − d / 20)`, da 1 a contatto a 0,25 in fondo al cono.

Il "distacco dal buio" di un'ombra (`ShapeContrast`) vale 0 a salienza 0,08 e 1 a salienza 0,30. Così una figura immobile nell'ombra profonda (salienza 0,11) praticamente non si nota, mentre una figura al chiaro di luna (0,25) sì:

| Figura nel cono, a 5 m (vicinanza 0,81) | Salienza | Distacco | Sospetto al secondo |
|---|---|---|---|
| Accovacciata nell'ombra di una casa, ferma | 0,11 | 0,14 | 0,11 × 0,14 × 0,81 × 1,6 ≈ **0,02** |
| In furtivo al chiaro di luna, ferma | 0,25 | 0,77 | 0,25 × 0,77 × 0,81 × 1,6 ≈ **0,25** |
| Come sopra, ma in movimento | 0,25 | 0,77 | **0,50** |

Tempi misurati dagli scenari automatici:

| Situazione | Esito |
|---|---|
| In piedi, fermo, a 2 m di fianco alla guardia nella luce della sua lanterna (playtest del 21 novembre) | Allarme dopo **0,65 s**: presenza → preavviso di 0,6 s → scatto → busto riconosciuto |
| In piedi dietro la pila di casse, la guardia dall'altra parte (playtest del 28 novembre) | Allarme dopo **0,95 s**: presenza, scatto, la testa sporge sopra le casse ed è illuminata |
| Accovacciato nello stesso punto | Nessun allarme in 30 s, anche con gli sguardi: in furtivo il corpo resta sotto il bordo delle casse e la presenza si sente solo entro 1 m |
| Busto illuminato dalla torcia a 7 m, nel cono | Allarme in **0,05 s** |
| Solo la spalla sinistra illuminata che sporge dall'imbocco del vicolo, a 8,5 m | Sospetto **0,85** dopo 0,6 s, nessun allarme, la guardia fissa il punto |
| In piena luce a 16 m | Nessun allarme immediato; il sospetto supera 0,5 in circa 1,6 s, poi indagine e perlustrazione dei nascondigli |

### 22.4 Sguardi spontanei (CR-024, D-06, D-10)

Durante la ronda la guardia si guarda attorno da sola. L'attesa fino al prossimo sguardo è casuale con distribuzione **esponenziale**: non ha memoria, quindi non si può "contare" il ritmo della guardia.

```
n = max(livello d'allerta, 1 se il sospetto è ≥ 0,25 altrimenti 0)     calmo 0, inquieto 1, sospettoso 2, in caccia 3
media = 10 s × 0,5^n                 10 s, 5 s, 2,5 s, 1,25 s
attesa = −media × ln(1 − u)          u casuale in [0, 1)
attesa limitata tra 2,5 s e 2,5 × media
```

Dal M1.6 (CR-025, D-06) la media si **dimezza a ogni gradino** dell'allerta (§22.7); da *calmo* il comportamento è identico a prima (media 10 s, 5 s se il sospetto è ≥ 0,25). Il minimo di 2,5 s resta: *in caccia* gli sguardi arrivano ogni 2,5–3,1 s. L'esponente è `AwarenessRules.GlanceExponent`, l'attesa `PerceptionRules.NextGlanceDelay(u, media, n)`. Il dimezzamento non dipende dalla difficoltà (D-22).

Lo sguardo va, con probabilità `HidingGlanceShare` (base 0,5 in `watch_gaze.tres`, × `HidingGlanceScale`: 0,4 nel prologo a *normale*, §22.8), verso uno dei **nascondigli** entro 12 m che la guardia non sta già guardando (vicoli, dietro il carro, i lati delle casse e dei barili: i marcatori sotto `SearchPoints`, D-08); altrimenti alle spalle o di lato (180° o ±90°, con ±20° di variazione). Ogni sguardo ha il preavviso di 0,6 s (valore base; nel prologo a *normale* 0,78 s, §22.8): è ciò che rende la difficoltà leggibile.

Il generatore casuale è uno per guardia, derivato dal **seme della partita** (`Core/RunSeed`): un seme nuovo a ogni tentativo, stampato nel pannello Output (`[run] seed …`) e mostrato dal pannello F3. Con lo stesso seme la partita si ripete identica: per riprodurre un caso segnalato si imposta `RunSeed.Forced`.

### 22.5 L'udito

```
OnNoise(rumore):
    ignora se il rumore è suo, se è in allarme, o se non lo sente (§21.1)
    vicinanza = 1 − distanza(rumore, orecchie) / raggio del rumore
    sospetto = max(sospetto, min(0,9; 0,4 + 0,3 × vicinanza))
    vai a indagare nel punto del rumore
    scatto della testa verso il rumore (preavviso compreso)
```

Un rumore porta il sospetto almeno a 0,4 (indagine), fino a 0,7 se è molto vicino. Da solo non fa mai scattare l'allarme: il contributo dell'udito si ferma a 0,9. E non **abbassa** mai un sospetto già più alto (FIX-003). La formula è `StealthRules.SuspicionAfterHearing`, con test unitari. Dall'iterazione 2 la guardia, oltre ad andare a vedere, si volta subito verso il rumore: chi si avvicina camminando alle sue spalle viene sentito, guardato e, se è in luce, riconosciuto.

### 22.6 Movimento, perlustrazione e navigazione

- **Ronda:** le tappe sono i figli del nodo indicato da `PatrolPath` (in ordine). Arrivata entro 0,4 m da una tappa, aspetta 1,5 s e passa alla successiva, ciclicamente. Velocità 1,5 m/s. Con `Sentry` attivo la guardia resta di piantone dov'è (si guarda comunque attorno).
- **Indagine:** va al punto d'interesse a 2,4 m/s. Arrivata entro 1,2 m, ruota di 70°/s cambiando verso periodicamente, come se spazzasse con la lanterna, per 3,5 s.
- **Perlustrazione** (prima parte di CR-026): se durante l'indagine il sospetto aveva superato 0,5, la guardia non torna subito alla ronda. Prende fino a `SearchPointsMax` nascondigli (base **3**, × `SearchPointsScale` arrotondato a `floor(x + 0,5)`: 3 nel prologo a *normale*, 2 a *principiante*, 4 a *difficile*) entro 12 m dal punto dell'indizio, in ordine di distanza, ci va e ci spazza la lanterna per `SearchSweep` ciascuno (base **2 s**, × `SweepScale`: 1,8 s nel prologo a *normale*), entrando nei vicoli. Poi torna al giro. La perlustrazione porta sempre almeno a *sospettoso* (§22.7).
- **Il giro secondo il livello d'allerta** (M1.6, CR-026; nessun marcatore nuovo: le tappe sono i `SearchPoints`, D-08):
  - *calmo*, *inquieto*: la ronda come sopra, con le soste e il passo del gradino (§22.7). **Garanzia:** da *calmo* e *inquieto* la guardia entra in un nascondiglio solo dentro una perlustrazione, e la perlustrazione la porta già a *sospettoso*; ronda estesa e caccia esistono solo da *sospettoso* in su.
  - *sospettoso*, **ronda estesa**: dopo la sosta a un punto di ronda la guardia visita gli `ExtraStopsPerPoint` nascondigli più vicini a quel punto entro `ExtraStopRadius` (base **6 m** in `watchman.tres`, × `ExtraStopRadiusScale`), al passo di ronda, e spazza la lanterna a ciascuno per `SearchSweep`; poi va al punto successivo. A ogni giro, da quel punto, comincia dai nascondigli che non ha spazzato la volta prima (rotazione, memoria per punto); una tappa interrotta da un'indagine non conta come fatta. Se il livello scende sotto *sospettoso* lascia le tappe rimaste. Con `ExtraStopsPerPoint` = 0 (*principiante* nel prologo) non ci sono tappe. Nel prologo, a 6 m: Point1 → carro est o casse ovest; Point2 e Point3 → barili est o ovest; Point4 → casse ovest o **imbocco del vicolo**: 4 tappe a giro a *normale*. A *difficile* a fine gioco (9 m, 2 tappe per punto) entrano anche il fondo del vicolo e il cortile: 8 tappe a giro.
  - *in caccia*, **stato `Hunt`**: al posto della ronda la guardia visita **tutti** i nascondigli a ciclo, al passo del gradino (`PatrolSpeed × SpeedScale`, 1,8 m/s), spazzando a ciascuno per `SearchSweep`. Il ciclo comincia dal nascondiglio più vicino e prosegue ogni volta verso il più vicino non ancora visitato; finito il ciclo, ricomincia nello stesso ordine. Comprende sempre `AlleyMouth` e `AlleyDeep`, a ogni difficoltà: *in caccia* la lanterna arriva in fondo al vicolo. Gli sguardi spontanei continuano (§22.4).
  - Il livello si segue **al primo passo**: salendo a *in caccia* durante la ronda la guardia passa subito alla caccia; scendendo riprende la ronda dal punto di ronda più vicino. Una guardia arriva a un nascondiglio quando è entro 0,8 m (come nella perlustrazione).
- **Parità nella caccia scelte dal caso** (M2.5, revisione 3). Con `HuntTieMetres` > 0 nell'archetipo (oggi solo `trap_watchman.tres`, 1,5 m; 0 e omesso in tutti gli altri) il giro della caccia non è più fisso: a ogni passo ogni nascondiglio non ancora visitato entro `HuntTieMetres` dal più vicino è un candidato, e il generatore della guardia (`Actor.Random`) ne sceglie uno (`ReconRules.HuntCycle` con `tie` e `random`, un'estrazione per passo, al calcolo del giro). Con 0 il giro è quello di sempre: la ronda della strada non cambia.
- **Tappe per piano** (M2.9, S2). Le distanze di arrivo (0,4 m al punto di ronda e al posto, 1,2 m al punto d'interesse, 0,8 m al nascondiglio) e il raggio della perlustrazione sono misurati in pianta; ognuno vale solo se la meta è anche **sul piano della guardia**: `ReconRules.SameStorey(dy, StoreyTolerance)`, `|dy| ≤ 1,5 m` (metà del piano di D-24, in `watchman.tres` e `sentry.tres`). Così una guardia al piano terra non «arriva» a un nascondiglio del ballatoio stando sotto di lui: continua a camminare lungo il percorso, che passa dalla scala. La perlustrazione prende solo i nascondigli sul piano del punto dell'indizio. Sul piano `dy` è nullo e nulla cambia. Restano in pianta l'ordine del ciclo di caccia (`ReconRules.HuntCycle`) e la scelta delle tappe della ronda estesa (`WatchBrain`, calcolata una volta).
- **Percorso ricalcolato solo quando serve** (FIX-013): l'agente di Godot ricalcola il percorso a ogni assegnazione della meta, anche se è la stessa. `LocomotionComponent` la riassegna solo quando cambia (`RetargetDistance` = 0,5 m, deciso in M1.6 insieme agli altri cambi di gameplay): durante ronda e perlustrazione il percorso si calcola una volta per tratto invece che 60 volte al secondo.
- **Percorso:** il nodo `World` del livello è una `NavigationRegion3D`. All'avvio `PrologueLevel` calcola (*bake*) la **mesh di navigazione**. Il `NavigationAgent3D` della guardia, data una meta, restituisce il prossimo punto del percorso (`GetNextPathPosition()`), che aggira gli ostacoli. Il percorso calcolato sta circa 0,5 m sopra il pavimento: l'agente ha `path_height_offset = 0,5`, altrimenti misura le distanze dagli angoli in diagonale e non li considera mai raggiunti (FIX-015: la guardia restava incastrata contro la pila di casse).
- **Orientamento:** si gira verso la direzione di marcia con smorzamento k = 6; negli sguardi ruota invece a velocità fissa, di scatto. In allarme si volta verso il giocatore.
- **La lanterna** è una luce come le altre (gruppo `stealth_light`): chi le sta vicino viene illuminato. Dall'iterazione 2 è una lanterna a candela, raggio 4,5 m ed energia 1,3 (prima 6,5 m e 1,6): illumina bene entro circa 2–3 m.

### 22.7 L'allerta a livelli (M1.6, CR-025, D-07)

**Codice:** `shared/rules/AwarenessRules.cs` (regole pure), `AwarenessComponent` (stato), `shared/actors/archetypes/AlertLevelProfile.cs` e `watch_alert_*.tres` (effetti). **Test:** `AwarenessRulesTests`, `PerceptionRulesTests` (sguardi), `ArchetypeTests`, `ArchitectureTests` (A10).

Il tempo è un avversario, ma graduale. Ogni guardia ha un **livello di allerta** a quattro gradini (D-07): *calmo*, *inquieto*, *sospettoso*, *in caccia*. Il giocatore lo legge dal comportamento (soste, passo, sguardi, il giro: ronda estesa da *sospettoso*, caccia da *in caccia*, §22.6) e dal segno sopra la testa, **mai dall'HUD** (D-07b): l'HUD non conosce né il livello né la difficoltà, e lo controlla `ArchitectureTests`.

**Il modello.** Dietro i gradini c'è un numero nascosto, l'**inquietudine** (`Unrest`, da 0 a poco meno di 4), fatto di due parti:

```
parte del tempo   = min(TettoTempo, max(0, t − Grazia) × RitmoDelTempo)      non scende mai
parte degli eventi: sale a ogni evento (al massimo appena sotto 4), scende di RitornoAllaCalma al secondo nella ronda tranquilla
Unrest  = min(appena sotto 4, tempo + eventi)        «appena sotto 4» = il float che precede 4 (MathF.BitDecrement)
livello = min(3, floor(Unrest))    0 calmo, 1 inquieto, 2 sospettoso, 3 in caccia
```

`t` sono i secondi di gioco dall'ingresso della guardia nel livello, sommati con il `dt` del passo del cervello (`AwarenessComponent.PassTime`, primo passo di `Brain.Tick`). Il comportamento dipende **solo dal livello**, non dal numero.

**Gli eventi** sono tutti già nel cervello: nessun senso nuovo.

| Evento | Dove nasce | Effetto sulla parte degli eventi |
|---|---|---|
| Inizia un'indagine dalla ronda | `WatchBrain.Investigate`, solo se lo stato era la ronda | `+ InvestigateUnrest` (0,35) |
| Scatto di testa per qualcosa di percepito (vista, periferia, presenza, contatto, rumore) | `Brain.LookAt`, quando `GazeComponent.React` **comincia** uno sguardo (o ne prende uno spontaneo); i ritocchi dello sguardo in corso non contano | `+ GlimpseUnrest` (0,10) |
| Fine di un'indagine con picco ≥ `SearchAt` (0,5) | `InvestigateState`, prima di scegliere tra perlustrazione e ronda | il totale sale almeno appena sotto 3: *sospettoso* per un intero `1/EventFade` |
| Fine di un'indagine con picco ≥ `HuntAt` (0,8) | idem | il totale sale almeno appena sotto 4: *in caccia* per un intero `1/EventFade` |
| Ronda senza percepire nulla, con sospetto sotto `UneasyAt` (0,25) | `WatchBrain.Idle` | `− EventFade × dt` (1/120 al s), mai sotto 0 |

Il **tetto** vale solo per la parte del tempo: uno spavento serio porta a *sospettoso* o *in caccia* a ogni difficoltà. **Lo spavento tiene il gradino** (decisione del committente del 5 dicembre 2026, deviazione dall'ordine M1.6 §4.4, che diceva «almeno a 2» e «almeno a 3» con l'inquietudine da 0 a 3). La parte degli eventi sale quanto basta perché tempo + eventi arrivi **in cima** al gradino N (2 per `SearchAt`, 3 per `HuntAt`), cioè al float che precede N + 1 (`AwarenessRules.TopOf`, `ToTopOf`); se il totale era già più alto non cambia. Così, quando la guardia torna alla ronda tranquilla e la parte degli eventi comincia a scendere, il gradino dello spavento dura un intero `1/EventFade`, poi il livello scende di un gradino ogni `1/EventFade`. Il livello non supera mai *in caccia*: l'inquietudine interna si ferma appena sotto 4. Con «almeno a 2» la guardia sarebbe tornata *inquieta* al primo passo di calma, e la ronda estesa da *sospettoso* dopo uno spavento non si sarebbe quasi vista.

Esempio, nel prologo a *normale* (`EventFade` effettivo 1/80 al s), con la parte del tempo a 0: un'indagine con picco 0,6 lascia la guardia *sospettosa*; tornata alla ronda tranquilla resta *sospettosa* per 80 s, poi *inquieta* per altri 80 s, poi *calma*. Con picco 0,85: *in caccia* 80 s, *sospettosa* 80 s, *inquieta* 80 s, poi *calma*. Se nel frattempo la parte del tempo è salita, la discesa si ferma al gradino del tempo.

**Valori base e difficoltà.** I valori di `watch_awareness.tres` sono quelli di *normale* a fine gioco; il profilo di difficoltà (§22.8) li moltiplica.

| Campo | Base | Fattore | Nel prologo a *normale* |
|---|---|---|---|
| `AlertGrace` | 60 s | `AlertGraceScale` | 90 s |
| `AlertTimeRate` | 1/60 al s (un gradino al minuto) | `AlertTimeRateScale` | 1/90 al s circa (un gradino ogni 89,6 s) |
| `InvestigateUnrest` | 0,35 | `EventUnrestScale` | 0,28 |
| `GlimpseUnrest` | 0,10 | `EventUnrestScale` | 0,08 |
| `HuntAt` | 0,8 | — | 0,8 |
| `EventFade` | 1/120 al s | `EventFadeScale` | 1/80 al s |
| tetto del tempo | — | `TimeUnrestCap` (valore) | 2 |

**Un esempio per difficoltà**: a che minuto si arriva a ogni gradino restando fermi, senza alcun evento (grazia + k / ritmo, fino al tetto; calcolati dalla tabella dell'ordine M1.6 §4.3.1).

| Difficoltà | Momento | Grazia | Un gradino ogni | *Inquieto* | *Sospettoso* | *In caccia* |
|---|---|---|---|---|---|---|
| *Principiante* | prologo | 120 s | 120 s | 4:00 | — (tetto 1) | — |
| *Principiante* | fine gioco | 75 s | 75 s | 2:30 | 3:45 | — (tetto 2) |
| *Normale* | prologo | 90 s | 89,6 s | 3:00 | 4:29 | — (tetto 2) |
| *Normale* | fine gioco | 60 s | 60 s | 2:00 | 3:00 | 4:00 |
| *Difficile* | prologo | 60 s | 60 s | 2:00 | 3:00 | 4:00 |
| *Difficile* | fine gioco | 45 s | 45,1 s | 1:30 | 2:15 | 3:00 |

Il ritorno alla calma (un gradino di eventi) dura `1/EventFade`: 60 s a *principiante* nel prologo, 80 s a *normale* nel prologo, 120 s a *normale* a fine gioco e a *difficile* nel prologo, 160 s a *difficile* a fine gioco.

**Gli effetti dei gradini.** Il *calmo* usa i valori base (già moltiplicati dal gruppo *Reazione*, §22.8). Gli altri tre gradini hanno ciascuno una risorsa `AlertLevelProfile`, referenziata da `AwarenessProfile` nei campi `Restless`, `Suspicious`, `Hunting`:

| Campo | *Inquieto* | *Sospettoso* | *In caccia* | Dove agisce |
|---|---|---|---|---|
| `WaitScale` | 1,5 | 1,5 | 1,0 | Sosta ai punti di ronda (`WaitAtPoint ×`), `WatchBrain.PatrolWait` |
| `SpeedScale` | 1,0 | 1,0 | 1,2 | Passo di ronda (`PatrolSpeed ×`), `WatchBrain.PatrolSpeed` |
| `ViewHalfAngleBonusDegrees` | 0 | 4 | 8 | Gradi in più per lato del cono focale, oltre ai 38° base: `PerceptionComponent.ViewHalfAngleDegrees` |
| `VisionGainScale` | 1,0 | 1,15 | 1,3 | Guadagno della vista focale, in `AwarenessComponent.See` (sopra al `SuspicionGainScale`) |

Su cono e vista agisce l'intensità `LevelEffectScale` della difficoltà: il bonus d'angolo si moltiplica per il fattore e il guadagno diventa `1 + (VisionGainScale − 1) × fattore` (`AwarenessRules.ViewHalfAngleBonus`, `VisionGainFactor`). *In caccia* nel prologo a *normale* (fattore 0,6): +4,8° e ×1,18; a fine gioco a *difficile* (1,2): +9,6° e ×1,36. Soste e passo non sono scalati. Gli sguardi si dimezzano a ogni gradino (§22.4). Il livello cambia anche il giro: ronda estesa da *sospettoso*, caccia da *in caccia* (§22.1, §22.6).

**L'evento.** A ogni cambio di gradino l'attore emette `GameEvents.AlertLevelChanged` (`GameEvents.AlertLevel(attore, livello)`), dopo il passo del cervello, come per il sospetto. È per il livello, gli strumenti e i futuri alleati: l'HUD non lo ascolta (D-07b).

**Per gli strumenti di sviluppo.** `AwarenessComponent` espone in lettura `Elapsed`, `TimeUnrest`, `EventUnrest`, `Unrest`, `NaturalLevel`, `Level`, i valori effettivi (`AlertGrace`, `AlertTimeRate`, `TimeUnrestCap`, `InvestigateUnrest`, `GlimpseUnrest`, `EventFade`, `LevelEffectScale`) e gli effetti (`WaitScale`, `SpeedScale`, `ViewHalfAngleBonus`, `SightGainFactor`). Due metodi servono **solo** a `dev/` (pannello F3 e scenari) e il gioco non li chiama mai:

- `ForceLevel(AlertLevel?)`: fissa il livello (`null` lo libera). Tempo ed eventi continuano a evolvere sotto e restano leggibili; il livello forzato governa tutti gli effetti e l'evento;
- `FreezeTime(bool)`: ferma (`true`) o fa ripartire l'orologio del livello; la parte del tempo resta com'è e si muove solo quella degli eventi.

**Determinismo.** Nessuna casualità nuova: l'allerta cambia solo la media degli sguardi, che usano il generatore della guardia come prima. Nessuna allocazione per passo; ordine di `Brain.Tick` invariato, con una chiamata in più all'inizio (`PassTime`, senza casualità).

**Una guardia che entra già in caccia (M2.5).** `AwarenessComponent.Rouse(AlertLevel)` è un metodo **di gioco**, non dello sviluppo come `ForceLevel`: porta la parte degli eventi alla cima del livello chiesto (`AwarenessRules.Rouse` = `ToTopOf`, come dopo uno spavento serio) e non la abbassa mai. Il livello poi evolve come ogni spavento: resta per un intero `1/EventFade` effettivo (a *normale* nel prologo 1/(0,00833 × 1,5) = 80 s; 60 s a *principiante*) e scende di un gradino alla volta. Lo usa `Watchman.StartsHunting` (`[Export] bool`, dato d'istanza come `Sentry`): al `_Ready`, dopo l'aggancio dei componenti, la guardia chiama `Awareness.Rouse(AlertLevel.Hunting)`; al primo passo il cervello entra nella caccia sui nascondigli del suo `SearchPath`, dal più vicino (§22.6), e la rete d'allarme la fa gridare (§22.9). Nessuna posizione del giocatore entra in gioco.

### 22.8 Difficoltà e avanzamento (M1.6, D-22)

**Codice:** `shared/core/difficulty/DifficultyDef.cs` e i tre profili `.tres` accanto; `shared/rules/DifficultyRules.cs`; `GameState.Difficulty` e `GameState.Progression`; `Actor.Pace`. **Test:** `DifficultyRulesTests`, `DifficultyTests`, `ArchitectureTests`.

Il comportamento delle guardie dipende dal **grado di difficoltà** e dall'**avanzamento nel gioco** (D-22). La taratura agisce soprattutto sui tempi di reazione, poi sui pattern di ricognizione, poi sull'inquietudine. Restano uguali a ogni grado: l'allarme istantaneo del busto in luce (D-05), il dimezzamento degli sguardi per livello (D-06), i quattro gradini dell'allerta (D-07) e l'assenza dell'allerta dall'HUD (D-07b).

**Valori base e fattori.** I numeri degli archetipi (`watch_*.tres`, §22.0) sono i **valori base**: quelli di una guardia a *normale* a **fine gioco**. Un **profilo di difficoltà** (`DifficultyDef`) li moltiplica con due serie di fattori: una per l'inizio del gioco (campi `…Start`) e una per la fine (`…End`). A *normale* la fine vale 1 per i fattori che moltiplicano un valore base già esistente, con **un'eccezione**: `SearchPointsScale`, che a *normale* va da 1,0 a 1,33 (la perlustrazione passa da 3 a 4 nascondigli a fine gioco), come vuole la tabella dell'ordine M1.6 §4.3.1. Tre campi non sono fattori ma valori: `TimeUnrestCap`, il gradino massimo raggiungibile con il solo tempo (da 0 a 3), e gli interi `ExtraStopsPerPoint` e `SleeperExtraNoises`.

I fattori stanno in `Core`, non negli archetipi, perché sono numeri della **partita**, non di un attore (eccezione dichiarata a G4 nell'ordine M1.6 §5). `Core` non conosce `Actors`: lo controlla `ArchitectureTests`. Anche qui nessun valore predefinito nel C#: i numeri esistono solo nei `.tres`.

**Interpolazione.** L'avanzamento `a` va da 0 (il prologo) a 1 (la fine del gioco). `DifficultyRules.Resolve` calcola i fattori effettivi:

```
fattore effettivo = inizio × (1 − a) + fine × a        a limitato a [0, 1]
campo intero      = floor(inizio × (1 − a) + fine × a + 0,5)
valore effettivo  = valore base × fattore effettivo
```

La formula è esatta ai due estremi: con `a` = 0 vale la serie d'inizio, con `a` = 1 quella di fine. Un avanzamento fuori da [0, 1] (o non numerico) viene riportato nell'intervallo: è un errore di chi lo imposta, non una partita più difficile.

**Una risoluzione per tentativo.** Quando il cervello si prepara (`Brain.Attach`, subito prima di `Setup`), l'attore legge `GameState.Difficulty` e `GameState.Progression` e salva i fattori effettivi in `Actor.Pace`, una struttura immutabile senza Godot (`DifficultyFactors`). Tutti i componenti leggono i moltiplicatori da lì. Un cambio di difficoltà o di avanzamento vale quindi **dal tentativo successivo**: dentro un tentativo i numeri non cambiano mai, e la partita resta una funzione del suo seme (G8).

**Stato della partita.** All'avvio `GameState` carica `difficulty_normal.tres` (`DifficultyDef.NormalPath`) e mette l'avanzamento a 0. `SetDifficulty(DifficultyDef)` e `SetProgression(float)` servono al pannello F3 e agli scenari; il menu (NTH-003) e la campagna (da M2) li useranno. `SetDifficulty` valida il profilo (`DifficultyDef.Check`: fattori > 0, `TimeUnrestCap` tra 0 e 3, `ExtraStopsPerPoint` intero ≥ 0) e scrive nel pannello Output un errore per ogni valore sbagliato.

**I fattori** (ordine M1.6 §4.3.1). Ogni cella dà il valore a *inizio → fine* del gioco.

| Gruppo | Fattore | *Principiante* | *Normale* | *Difficile* | Effetto | Applicato |
|---|---|---|---|---|---|---|
| Reazione | `ReactionTimeScale` | 1,6 → 1,2 | 1,3 → 1,0 | 1,0 → 0,8 | Preavviso (`GazeProfile.ReactionTime`, base 0,6 s): a *normale* 0,78 s nel prologo, 0,6 s a fine gioco | M1.6 |
| Reazione | `SuspicionGainScale` | 0,7 → 0,9 | 0,85 → 1,0 | 1,0 → 1,15 | Velocità del sospetto da vista e presenza (`VisionGain`, `PresenceGain`); il contatto usa sempre il guadagno base (~0,63 s per il sospetto pieno, `AwarenessRules.BumpSuspicion`); l'allarme istantaneo di D-05 non cambia | M1.6 |
| Reazione | `ForgetScale` | 1,5 → 1,15 | 1,25 → 1,0 | 1,0 → 0,85 | Oblio (`Forget`): più alto = dimentica prima | M1.6 |
| Inquietudine | `AlertGraceScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | Grazia: a *normale* 90 s nel prologo, 60 s a fine gioco | M1.6, §22.7 |
| Inquietudine | `AlertTimeRateScale` | 0,5 → 0,8 | 0,67 → 1,0 | 1,0 → 1,33 | Ritmo del tempo dopo la grazia | M1.6, §22.7 |
| Inquietudine | `EventUnrestScale` | 0,6 → 0,85 | 0,8 → 1,0 | 1,0 → 1,2 | Peso di indagini e scatti di testa | M1.6, §22.7 |
| Inquietudine | `EventFadeScale` | 2,0 → 1,25 | 1,5 → 1,0 | 1,0 → 0,75 | Più alto = si calma prima | M1.6, §22.7 |
| Inquietudine | `TimeUnrestCap` (valore) | 1,0 → 2,0 | 2,0 → 3,0 | 3,0 → 3,0 | Gradino massimo raggiungibile con il **solo** tempo | M1.6, §22.7 |
| Inquietudine | `LevelEffectScale` | 0,4 → 0,8 | 0,6 → 1,0 | 1,0 → 1,2 | Intensità degli effetti dei gradini su cono e vista | M1.6, §22.7 |
| Ricognizione | `ExtraStopsPerPoint` (intero) | 0 → 1 | 1 → 1 | 1 → 2 | Tappe aggiuntive per punto di ronda, da *sospettoso* | M1.6, §22.6 |
| Ricognizione | `ExtraStopRadiusScale` | 0,75 → 1,0 | 1,0 → 1,0 | 1,0 → 1,5 | Raggio delle tappe (base 6 m) | M1.6, §22.6 |
| Ricognizione | `SearchPointsScale` | 0,67 → 1,0 | 1,0 → 1,33 | 1,33 → 1,67 | Nascondigli per perlustrazione (base 3) | M1.6, §22.6 |
| Ricognizione | `HidingGlanceScale` | 0,6 → 0,9 | 0,8 → 1,0 | 1,0 → 1,4 | Quota degli sguardi rivolti ai nascondigli (base 0,5) | M1.6, §22.4 |
| Tetti | `ArrowReloadScale` | 1,4 → 1,4 | 1,0 → 1,0 | 1,0 → 1,0 | × la ricarica degli arcieri (2,5 s; 3,5 a *principiante*) | M2.14, §26.21 |
| Tetti | `ArrowDamageScale` | 0,667 → 0,667 | 1,0 → 1,0 | 1,0 → 1,0 | × il danno di una freccia (60; 40 a *principiante*: uccide la terza) | M2.14, §18.8 |
| Canale | `DescentDelayScale` | 1,5 → 1,5 | 1,0 → 1,0 | 0,75 → 0,75 | × l'attesa della ronda che scende dal pozzo dopo lo schianto della grata (75 s) | M2.16, §26.25 |
| Tetti | `PursuitDelayScale` | 1,333 → 1,333 | 1,0 → 1,0 | 1,0 → 1,0 | × l'attesa degli inseguitori (12 s; 16 a *principiante*) | M2.14, §26.21 |
| Casa | `SleeperExtraNoises` (intero) | 1 → 1 | 0 → 0 | 0 → 0 | Rumori in più prima che chi dorme si svegli la prima volta (base 2, `sleeper_sleep.tres`) | M2.8, §26.23 |
| Ricognizione | `SweepScale` | 0,8 → 1,0 | 0,9 → 1,0 | 1,0 → 1,25 | Durata delle spazzate con la lanterna | M1.6, §22.6 |
| Momenti scritti | `ScriptedGraceScale` | 1,5 → 1,5 | 1,0 → 1,0 | 1,0 → 1,0 | × i tempi scritti dei momenti di un livello: oggi solo l'arrivo delle guardie nella trappola (20 s a *normale* e *difficile*, 30 s a *principiante*). Lo legge il livello da `Actor.Pace` o dal profilo risolto, non un attore | M2.5 (S2), §23 |

Nella colonna *Applicato*, «M1.6» vuol dire che il fattore agisce: tutti, dai tempi di reazione all'allerta a livelli (§22.7) fino alla ricognizione (§22.4, §22.6). *Difficile* nel prologo coincide con la prima bozza dell'ordine M1.6; *normale* nel prologo è la versione più morbida chiesta dal committente.

**Dove si leggono i valori effettivi.** `GazeComponent.ReactionTime` (preavviso), `AwarenessComponent.VisionGain`, `PresenceGain` e `Forget`; per l'allerta `AwarenessComponent.AlertGrace`, `AlertTimeRate`, `TimeUnrestCap`, `InvestigateUnrest`, `GlimpseUnrest`, `EventFade` e `LevelEffectScale` (§22.7). Per la ricognizione `GazeComponent.HidingGlanceShare` e, in `WatchBrain` (`Watchman.Watch`), `SearchSweep`, `SearchPointsMax`, `ExtraStopRadius` ed `ExtraStopsPerPoint` (§22.6). I profili (`Gaze.Profile`, `Awareness.Profile`) restano i valori base.

**Come si aggiunge un fattore.**

1. Un campo in `DifficultyFactors` (`shared/rules/DifficultyRules.cs`) e la sua riga in `DifficultyRules.Resolve` (`Lerp`, o `LerpInt` per un intero).
2. Due campi esportati in `DifficultyDef`, `<Nome>Start` e `<Nome>End`, senza valore predefinito, nel gruppo giusto; aggiornare `Start`, `End` e `CheckSet` (intervallo ammesso).
3. Il valore nei tre profili `.tres`, per inizio e fine. A *normale* la fine vale 1, se il fattore moltiplica un valore base, salvo un'eccezione decisa nell'ordine (oggi solo `SearchPointsScale`, 1,33).
4. Il punto d'applicazione: una proprietà del componente che moltiplica il valore base per `_actor.Pace.<Nome>`. Mai rileggere `GameState` da un componente: la risoluzione è una per tentativo.
5. I test: la tabella di `DifficultyTests`, l'elenco dei fattori nello stesso file, i casi di `DifficultyRulesTests`. È un cambio di gameplay: partite di riferimento nuove (§29.4).

---

### 22.9 La rete d'allarme: grida, contagio, passi dei compagni (M1.7, CR-034)

**Codice:** `shared/actors/AlertNetwork.cs` (registro per fazione), `shared/actors/components/AlliesComponent.cs` (nodo `Allies` di `Watchman.tscn`), `shared/rules/GroupRules.cs` (regole pure); `PerceptionComponent.OnNoise` e `SeesInFocus`, `WatchBrain.Perceive` e `AnswerShout`, `HuntState.Call`. **Test:** `GroupRulesTests`, `GroupArchitectureTests` (A11), `ArchetypeTests`. Architettura: [§13.7](ARCHITECTURE.md#137-dinamiche-di-gruppo).

Due guardie si passano l'allarme **solo attraverso i sensi**: nessuna sa dov'è il giocatore se non l'ha percepito lei.

| Numero | Valore | Dove | Perché |
|---|---|---|---|
| `Faction` | `Watch` (1) | `watchman.tres`, `sentry.tres` | Guardie e sentinelle sono compagni; 0 (`Unset`) è rifiutato dalla validazione |
| `ShoutRadius` | 14 m | `watchman.tres`, `sentry.tres` | Raggio del grido in aria libera, approvato (ORDINE M1.7 §4.3); smorzato dai muri come ogni rumore (§21.1: × 0,45 a muro, al più 3 muri) |
| Livello dopo un grido | almeno *sospettoso*, in cima al gradino | `GroupRules` | S2; «in cima» come dopo uno spavento serio (§22.7): il gradino tiene per `1/EventFade` (120 s con i valori base) |
| Livello dopo la vista di un compagno | un gradino, al più *sospettoso*, in cima al gradino | `GroupRules` | S3: vedere un compagno non manda mai in caccia |

**Il grido.** Una guardia grida quando **entra *in caccia*** (dal basso) o quando **dà l'allarme**: un rumore `Voice` di 14 m dalla sua posizione, visibile come ogni rumore con l'anello sul terreno. La sua voce non la sente lei. Un compagno che lo sente, **al passo fisico successivo**:

1. si volta verso il punto del grido, con il preavviso di sempre (0,6 s base, D-06; fissa dimezzata come per i rumori);
2. va a indagare sul **punto del grido**, non dove sta il giocatore; se è già in caccia, quel punto diventa il prossimo «nascondiglio» da controllare, poi riprende il ciclo (un grido nuovo sostituisce quello ancora in sospeso);
3. sale **almeno a *sospettoso***. Il sospetto (la barra 0–1 verso l'allarme) non cambia: un grido non fa scattare l'allarme e non rivela il giocatore.

Fra più grida arrivate nello stesso passo conta la più vicina udibile.

**Il contagio a vista.** Una guardia che vede nel proprio cono focale, con linea di vista libera, un compagno in **indagine, perlustrazione o caccia** (lanterna alzata, segno sopra la testa) sale di **un gradino**, al massimo fino a *sospettoso*; una volta per compagno e per episodio (l'episodio finisce quando il compagno torna alla ronda). Da *sospettoso* in su la vista dei compagni non conta più.

**I passi dei compagni.** I rumori `Footstep` di un compagno si ignorano; le grida no. Oggi le guardie non emettono passi: il filtro è pronto per quando li avranno.

**Esempio (cortile di prova).** La guardia della ronda ovest-est entra in caccia a (−9,9; −2,5) e grida. La guardia nord-sud, a 8,6 m senza muri in mezzo, la sente: al passo dopo si volta, sale da *calma* a *sospettosa* e va a (−9,9; −2,5) a 2,4 m/s; il giocatore nascosto altrove non viene rivelato. La sentinella al cancello, a 23 m, non sente il grido (oltre i 14 m), ma vede la guardia nord-sud che parte a indagare, a 17 m dentro il suo cono focale: sale di un gradino, a *inquieta*, e non oltre. Dietro un muro il grido arriva a 6,3 m, dietro due a 2,8 m.

**Determinismo.** Ciò che viene da un compagno si usa nel `Perceive` del passo **successivo**, per tutti: così l'ordine in cui le guardie fanno il loro passo non cambia la partita (G8). Nessuna estrazione casuale nuova. Con **una guardia sola** (il prologo) la rete non cambia nulla: la guardia grida, ma nessuno la ascolta.

**Dentro la casa (M2.5).** Le due guardie della trappola entrano in caccia insieme (`StartsHunting`) e gridano al primo passo; ciascuna sente il grido dell'altra e ne controlla il punto prima di proseguire il giro dei nascondigli. Le grida dentro la casa passano dai muri come ogni rumore (smorzate da `WallDamping`); quelle che arrivano in strada possono far accorrere la guardia della ronda, che è della stessa fazione, sempre passando dai sensi.

**Che cosa leggono scenari e overlay** (`Actor.Allies`): `ShoutsGiven`, `LastShout`; `ShoutsHeard`, `LastShoutHeard`, `LastShoutFrom` (la linea dal grido a chi l'ha sentito); `CompanionsSeen`, `LastCompanionSeen`; `Searching`. `AlertNetwork.Count(faction)` dice quanti compagni ci sono nella scena.

## 23. Il livello del prologo

**Codice:** `levels/prologue/PrologueLevel.cs`, componenti in `shared/level_kit/`. **Scene:** `levels/prologue/thepalestitch_prologue.tscn` (il gioco) e `levels/prologue/prologue_visual.tscn` (la resa, istanziata come `Visual`: §23.5).

Da M1.8 (CR-014) il prologo è una **composizione** di componenti del kit di livello (Architettura §13.8): ronda, nascondigli, campana, suggerimenti, obiettivo e serratura sono nodi della scena con le loro proprietà nell'Inspector. `PrologueLevel` è solo il **collegamento**: gira gli eventi C# dei componenti all'HUD e alla camera, e decide quando il livello finisce. Da M2.7 il prologo non finisce più all'abbaino: l'abbaino porta ai **tetti** (`rooftops.tscn`, §26.20) con `LevelAttempt.LeaveTo`, e la fine provvisoria del graybox è l'arrivo sulla bottega del candelaio (G5). Non ha `_Process`. Da M2.4 il **ciclo del tentativo** (seme, azzeramento della maschera, cottura della navigazione, allarme e ripartenza, sezioni) è il componente `LevelAttempt` (nodo `Attempt`, §23.2, ADR-023), lo stesso del cortile `GroupYard`.

**La trappola (momento F, M2.5).** Alla fine del momento E (dal vivo) e alla ripartenza dal punto di controllo `trap`, `PrologueLevel` applica lo stesso stato di inizio della sezione: candela spenta, testa girata, porta dello studio aperta, abbaino attivo e obiettivo «esci dall'abbaino» (M2.4); in più `SpringTheTrap()` mette la campana **a martello** (`Bell.Hammer()`, §21.4) e chiama `Trap/Arrival.Arrive(ScriptedGraceScale)` con il fattore della difficoltà risolto (§22.8). `Trap/Arrival` è un `TimedArrival` (§26.18) con `Seconds` 20 e `WarnBefore` 5 (S2), `process_physics_priority` 1: a 15 s (25 s a *principiante*) solleva `Warned` e il livello mostra il sottotitolo `TRAP_SHOUT_DOOR` per `ShoutSeconds` (4 s); a 20 s (30 s) istanzia `levels/prologue/trap_guards.tscn`, cioè `TrapGuardA` (23,6; 0; −10,6) e `TrapGuardB` (25,75; 0; −9,4) (archetipo `watchman.tres`, `StartsHunting`, ronda vuota) **al piede della scala**, nel fondaco (revisione 3: la prima meta della caccia, il nascondiglio più vicino in pianta, è lo studio al primo piano; il nascondiglio del piede della scala è tolto), che entrano in caccia sui nascondigli di `Trap/HuntPoints` e si gridano (§22.9). Prima della sezione la scena non contiene le guardie della trappola: la strada non può cambiare. **L'imposta dell'abbaino (revisione 2).** Dopo il momento E l'abbaino è chiuso dall'imposta (`World/MerchantHouse/First/Chamber/DormerShutter`, un `DoorLeaf`): va **forzata** con `House/DormerForce`, un `LockInteraction` con `WorkSeconds` 5 (× `HeldWorkScale` della difficoltà: 6 s a *principiante*, 5 a *normale*, 4 a *difficile*), `NoiseEvery` 1 s e `NoiseRadius` 20 m (rumore `Tool` nel passo fisico, mascherato dalla campana come ogni rumore). Mentre si forza il giocatore è fermo, l'HUD mostra la barra e `HINT_FORCE_SHUTTER`; `move_back` lascia e il lavoro fatto resta. Quando cede, l'imposta si apre e `House/Dormer` diventa l'uscita. Le guardie della trappola, se sentono, vanno a guardare con il comportamento di sempre (indagine). Con 20 m e la campana a martello il rumore arriva alla cima della scala, al corridoio e alla cucina; al piano terra lontano dalla scala no (servirebbero circa 250 m attraverso tre muri e il solaio). Alla cattura o all'uscita dall'abbaino `EndMatch` ferma anche l'arrivo e la forzatura. La guardia della strada resta dov'è (dal vivo) o al suo inizio (ripartenza).

| `Trap/HuntPoints` | Dove (mondo) |
|---|---|
| `StoreroomBales` | fondaco, tra le balle e la rampa (24,4; 0; −13,8) |
| `StoreroomDoor` | fondaco, dietro la porta (22,5; 0; −10) |
| `Kitchen` | cucina (19; 0; −13) |
| `StairHead` | cima della scala (25,75; 3; −14,75) |
| `Corridor` | corridoio (23; 3; −14,6) |
| `StudyDesk` | studio, davanti allo scrittoio (23,6; 3; −10) |
| `Chamber` | camera, verso il letto (19,5; 3; −11,6) |

### 23.1 I componenti nella scena

| Nodo | Componente | Proprietà (valori del prologo) | Che cosa fa |
|---|---|---|---|
| `PatrolRound` | `PatrolRoute` | `Loop` = sì; figli `Point1..Point4` | La ronda: i `Marker3D` figli, in ordine d'albero. La guardia la legge da `PatrolPath` come un `Node3D` qualsiasi |
| `SearchPoints` | `SearchPointSet` | 11 figli `Marker3D` | I nascondigli (D-08), letti da `SearchPath` |
| `Bell` | `AmbientNoiseSource` | `Every` 32 s, `Seconds` 7 s, `FirstAt` 0,5, `Rise` 4, `Fall` 3; `process_physics_priority` −2 | La campana dell'abbazia (§21.4): scrive `NoiseBus.AmbientMask`, evento `RingingChanged` |
| `Tutorial/Hint*` | `TutorialTrigger` (sei) | `Key`, `Seconds` 8, `NotBefore` 1 s | Un suggerimento, una volta, quando il giocatore è nell'area |
| `ObjectiveTracker` | `ObjectiveTracker` | `InitialKey` = `PROLOGUE_OBJ_REACH` | L'obiettivo corrente, evento `Changed` |
| `Attempt` (primo figlio della radice) | `LevelAttempt` | `NavRegionPath` = `../World`, `SectionsPath` = `../Sections`, `RestartSeconds` 4 | Il ciclo del tentativo: seme, navigazione, allarme → `Caught` e ripartenza, sezioni (§23.2) |
| `Sections` | `Node3D` con figli `LevelSection` | vuoto fino al passo 5 di M2.4 (`house`, `trap`) | Le sezioni dichiarate, in ordine di gioco |
| `MerchantDoor` | `LockInteraction` (è un `Interactable`) | `PromptKey`, `LookTargetPath` = `Lock`, `NoiseRadius` 2,2 m, `NoiseEvery` 0,6 s; `process_physics_priority` −1 | La serratura: eventi `Started`, `Progress`, `Cancelled`, `Opened` |

Nell'editor `PatrolRoute` disegna la linea della ronda (gialla) e `SearchPointSet` una croce su ogni nascondiglio (azzurra); in gioco segnalano con un errore un insieme senza punti.

**I suggerimenti.** Ogni `TutorialTrigger` è un'`Area3D` (layer 4, maschera 2, `monitorable` spento: la sonda del giocatore non la vede) che attraversa la scena dal fondo del vicolo (Z −11) al parapetto (Z 3,5) e va dal suo bordo ovest fino al muro est della strada (X 29). Il bordo ovest è la soglia X di prima di M1.8, così «essere nell'area» equivale ad «aver superato la soglia»:

| Nodo | Bordo ovest (X) | Chiave | Che cosa insegna |
|---|---|---|---|
| `HintMove` | −100 (contiene la partenza: compare dopo 1 s) | `HINT_MOVE` | Comandi di base |
| `HintLight` | −16 | `HINT_LIGHT` | L'occhio e la luce |
| `HintSurface` | −13 | `HINT_SURFACE` | Rumore e superfici |
| `HintWatch` | −8 | `HINT_WATCH` | La lanterna della guardia |
| `HintLook` | −2 | `HINT_LOOK` | La prima persona libera |
| `HintDoor` | 15 | `HINT_DOOR` | La ghiaia del cortile |

Il trigger controlla la presenza a ogni passo fisico (non solo all'ingresso) e il ritardo `NotBefore` corre nel passo fisico. Le aree non toccano il gioco: non sono corpi statici (la mesh di navigazione legge solo i collider statici), i raycast di luce, vista e suono non guardano le aree, la sonda d'interazione non le vede. Stanno in fondo alla scena, dopo i nodi di prima, così i corpi fisici esistenti vengono creati nello stesso ordine di prima.

### 23.2 Avvio e tentativo (`LevelAttempt`)

Il ciclo di un tentativo vive nel componente `LevelAttempt` (`shared/level_kit/`, M2.4, rilievo C-1, ADR-023), nodo `Attempt`, **primo figlio della radice**: così il suo `_EnterTree` viene prima di quello di ogni attore, come quello del livello prima di M2.4. Non conosce giocatore, HUD né attori.

| Momento | `LevelAttempt` | Il livello (`PrologueLevel`) |
|---|---|---|
| `_EnterTree` | `RunSeed.Begin()` (un seme per tentativo, D-10); iscrizione a `GameEvents.AlarmRaised`; legge e azzera `RequestedSection` | — |
| `_Ready` della radice | — | recupera i nodi dai `NodePath`, si iscrive agli eventi dei componenti, a `ViewChanged` del rig e a `Attempt.Caught`; mostra l'obiettivo (l'`ObjectiveTracker` l'ha impostato nel proprio `_Ready`, che viene prima) |
| segnale `ready` della radice (dopo ogni `_Ready`) | `NoiseBus.Reset()` (la maschera statica non resta dalla partita prima); cottura della mesh di navigazione (§22.6, CR-056); se c'era una sezione richiesta, `SectionStarted(id)` | su `SectionStarted`: mette il giocatore sul marcatore e applica lo stato della sezione (dal passo 6 di M2.4) |
| allarme, o `Fail()` (M2.7) | `Over`, evento `Caught(attore)` una volta per tentativo (`null` dopo `Fail()`), poi `SceneRouter.Restart(RestartFade)` dopo `RestartSeconds` (4 s) con un `Timer` figlio (FIX-014); `RestartFade` per difetto 0,7 s, la dissolvenza di sempre | su `Caught`: §23.4 |
| `_ExitTree` | disiscrizione, `NoiseBus.Reset()` | disiscrizioni |

La campana parte da sola: il primo rintocco è a `Every × FirstAt` = 16 s.

**Sezioni (G-3).** Una sezione è uno **stato di inizio dichiarato**: un `LevelSection` (`Marker3D` con `Id`) figlio del nodo `SectionsPath`, nell'ordine di gioco. Il livello dichiara l'inizio di una sezione con `EnterSection(id)` (proprietà `Section`, evento `SectionStarted`); per far partire il prossimo tentativo da una sezione si imposta `LevelAttempt.RequestedSection` (solo una stringa, ADR-022) prima di caricare il livello: `LevelAttempt` la legge e la azzera in `_EnterTree` ed emette `SectionStarted(id)` dopo il `_Ready`. **Vale solo per la sua scena (M2.7, revisione 1.2).** Accanto alla sezione c'è `LevelAttempt.RequestedScene`, che imposta solo `LeaveTo`: un livello caricato da un'altra scena ignora la richiesta, e la richiesta si azzera comunque. Chi imposta solo `RequestedSection` (scenari, banchi) azzera anche la scena: la richiesta vale per qualsiasi livello si carichi, come prima. La decisione è la regola pura `SectionRules.StartSection(sezione, scena chiesta, scena, punto tenuto)`, con test in `LevelAttemptContractTests`: così un `LeaveTo` rimasto senza arrivo (il router ha eseguito un'altra richiesta durante la dissolvenza) non fa partire il prossimo livello da una sezione che non ha, né scrive un errore nel log. Una sezione richiesta che non esiste è un errore nel log. Quando impostare `RequestedSection` (punti di controllo) lo decide M2.6. `End()` chiude il tentativo senza ripartenza: le catture non contano più (serratura aperta, abbaino).

**Perdere senza attore, passare a un'altra scena (M2.7, CR-050).** `Fail()` chiude il tentativo come un allarme, ma senza attore: stesso `Over`, stesso `Caught` (con `null`: chi lo ascolta non deve leggere l'attore), stessa ripartenza dal punto di controllo tenuto, dopo `RestartSeconds` e con `RestartFade` (nei tetti 0,5 s e una dissolvenza breve, nella scena). Dopo la fine del tentativo non fa nulla. `LeaveTo(scena, sezione, dissolvenza)` chiude il tentativo per proseguire in un'altra scena della stessa partita (l'abbaino → i tetti): imposta `RequestedSection` e `RequestedScene` e passa da `SceneRouter.GoTo`; restituisce `false` e non fa nulla se il tentativo è già finito o la scena è vuota. **Non cancella il salvataggio**, a differenza di `End()`: fino all'arrivo il file tiene l'ultimo punto di controllo della scena che si lascia, e chi chiude il gioco durante la dissolvenza riprende da lì. Il router chiama `Checkpoints.SceneChanging(nuova scena)`, che dimentica il punto della scena lasciata; la scena d'arrivo, al `ready`, entra nella sezione richiesta, `EnterSection` → `Checkpoints.Reach` (la memoria è vuota, quindi è un inizio nuovo anche all'ordine 0) → `Checkpoints.Reached` → `SaveStore` sovrascrive lo slot (§26.17). La sezione richiesta deve esistere sotto `SectionsPath` della scena d'arrivo: se manca è un errore nel log e il salvataggio resta quello della scena lasciata. `End()` resta per la fine della partita: cancella lo slot se è della sua scena.

### 23.3 L'ordine nel passo fisico e la serratura

La serratura emette il rumore degli attrezzi mentre la campana può coprirlo: nello stesso passo la campana deve aggiornare `AmbientMask` **prima** che la serratura emetta. Campana e serratura avanzano nel passo fisico (§21.7, FIX-007) e l'ordine lo dà la **priorità del passo fisico** nella scena (`process_physics_priority`, nell'Inspector *Process › Physics Priority*): `Bell` −2, `MerchantDoor` −1, tutti gli altri nodi 0. Godot esegue i `_PhysicsProcess` in ordine di priorità crescente e, a parità, in ordine d'albero; nessun autoload ha un `_PhysicsProcess`. In ogni passo fisico, quindi:

1. la campana aggiorna `AmbientMask`;
2. la serratura avanza ed eventualmente rascia (gli ascoltatori sentono subito, con la maschera del passo);
3. tutti gli altri nodi, a priorità 0, in ordine d'albero come prima: tra questi il giocatore, che si muove ed emette i passi con la stessa maschera, e dopo di lui la guardia (`Actor._PhysicsProcess` → `Brain.Tick`), che giudica i rumori ricevuti nel passo; poi i `TutorialTrigger`.

È la sequenza di prima di M1.8, quando campana e serratura giravano nel `_Process` del livello, cioè nel frame disegnato che precede il passo fisico: la guardia reagiva al raschio nel passo successivo e i passi vedevano la maschera già aggiornata. Cambia solo il tempo: campana e serratura avanzano di 1/60 s per passo invece che di un frame disegnato, ma le partite di riferimento sono rimaste identiche seme per seme e il banco a 50 semi invariato (verifica di M1.8): la granularità del tempo di campana e serratura non cambia gli esiti. Lo scenario `prologue_is_wired_with_the_kit` controlla le priorità (campana < serratura < giocatore e guardia).

L'interazione che avvia lo scasso arriva invece da `_UnhandledInput` (il giocatore preme E): `Started` non emette rumori, sposta solo camera e HUD.

**Serratura** (solo mentre si scassina, in `LockInteraction`):

```
a ogni passo fisico (dt = 1/60 s):
se S appena premuto: Cancelled (il progresso resta)
se E è tenuto premuto:
    progresso += dt / LockpickSeconds del personaggio           → Progress
    ogni 0,6 s: rumore di tipo Tool, raggio 2,2 m × NoiseMultiplier
    se progresso ≥ 1: porta disabilitata                          → Opened
```

Chi scassina è un `ILockpicker` (il giocatore): la serratura non conosce né il giocatore concreto né la camera. Il livello risponde così:

| Evento | Il livello |
|---|---|
| `Started` | sospende i suggerimenti (`TutorialTrigger.SetPaused`), prima persona sulla serratura (`EnterFirstPerson(LookTarget, scripted: true)`, che blocca l'input e mette il giocatore in `Busy`), obiettivo «scassina», suggerimento `HINT_LOCKPICK`, barra al progresso |
| `Progress` | barra di progresso |
| `Cancelled` | esce dalla prima persona, toglie barra e suggerimento, obiettivo «raggiungi», riprende i suggerimenti |
| `Opened` | fine con successo (§23.4) |
| `RingingChanged` della campana | `Hud.SetBell` |
| `Triggered` di un suggerimento | `Hud.Notify(chiave, 8 s)` |
| `Changed` dell'obiettivo | `Hud.SetObjective` |

### 23.4 Le due uscite

| Evento | Che cosa succede |
|---|---|
| Serratura aperta (`Opened`) | Da M2.4 il prologo **non finisce**: uscita dalla prima persona, `DoorOpened`, serratura ferma, `World/Door` (`DoorLeaf`) aperta, suggerimenti della strada sospesi, obiettivo «sali allo studio», sezione `house`. La campana continua |
| Buco della serratura (`House/Keyhole`, `PeepHole`) | `Started`: comandi bloccati, vignetta (`Hud.SetFirstPerson`), suggerimento `HINT_KEYHOLE`; `Ended` (V o S): comandi restituiti, buco disattivato, **porta dello studio aperta**, obiettivo «prendi il registro» |
| Registro (`House/Ledger`) | Momento E: guardie (`Watchman.Group`) e campana con `ProcessMode` disabilitato (S5, niente `SceneTree.Paused`), prima persona scritta sul marcatore `Merchant/Ledger`, pagina `LEDGER_PAGE` con `{nickname}` sostituito dal soprannome tradotto per `PageSeconds` (6 s), poi la testa a blocco (`Visual/…/Study/MerchantHead`) gira verso il personaggio in `HeadTurnSeconds` (1,5 s) e alla fine la candela si spegne (`Visible = false`: fuori dal `LightSensor`). Una `Tween` nel passo fisico. Poi tutto riparte, abbaino attivo, obiettivo «esci dall'abbaino», sezione `trap` |
| Abbaino (`House/Dormer`, `LevelExit`) | Da M2.7: campana, arrivo e forzatura fermi, maschera azzerata, giocatore bloccato, poi `Attempt.LeaveTo(RooftopsLevel.ScenePath, "roofs", RoofsFade)` (0,7 s per metà dissolvenza): si passa ai tetti senza banner e senza menu, e il salvataggio non si cancella (lo sovrascrive l'ingresso nella sezione `roofs`, §26.17). Fino a M2.6 era `Attempt.End()`, banner di fine e menu dopo 7 s |
| Avvio da sezione (`SectionStarted` al caricamento) | Giocatore sul marcatore; `house`: lo stato di dopo la serratura; `trap`: in più porta dello studio aperta, buco e registro spenti, testa girata, candela spenta, abbaino attivo |
| Allarme (`Attempt.Caught` → `OnCaught`) | `LockInteraction.Stop()` (nessun altro tentativo, nessun evento), uscita dalla prima persona, giocatore bloccato, campana ferma, maschera azzerata, banner "Visto"; dopo 4 s `LevelAttempt` fa ricominciare il livello da capo |

Alla serratura aperta il livello chiama `Attempt.End()`: un allarme successivo non è più una cattura. In entrambi i casi il flag `_over` impedisce che i due eventi si sovrappongano; la campana si ferma (`SetPhysicsProcess(false)`) e i suggerimenti restano sospesi, come quando si fermava il vecchio `_Process` del livello.

I ritardi usano un `Timer` **figlio della scena** (metodo `After` di `LevelAttempt` per i 4 s della ripartenza; da M2.7 i 7 s del banner di fine stanno nell'`After` di `RooftopsLevel`, §26.20), non un timer dell'albero: se nel frattempo il giocatore esce al menu, il timer muore con il livello. Prima (FIX-014, trovato dal banco di scenari) il prologo si ricaricava da solo sopra il menu.

**Contratto con `dev/`.** Banco e scenari usano `DoorOpened`, `BellRinging`, `SecondsToBell` (delegati alla campana) e i nodi `World`, `World/AlleyEnd/Shape`, `Surfaces/AlleyMud/Shape`, `SearchPoints/AlleyDeep`, `MerchantDoor` (come `Interactable`), `Attempt` (come `LevelAttempt`), `Hud`: non si rinominano. Gli scenari provocano la cattura con `GameEvents.Alarm(guardia)`, come una guardia vera.

**La prova del riuso.** `dev/scenes/KitSmoke.tscn` è fatta solo di componenti del kit, senza script di livello: pavimento, due muri, una `PatrolRoute` con una guardia, una campana, una serratura, il giocatore. Lo scenario `kit_works_without_a_level_script` controlla che la campana suoni, la serratura si apra e la guardia giri. Senza mesh di navigazione cotta la guardia va dritta verso la meta (ripiego di `LocomotionComponent`).

### 23.5 Scena di gioco e scena visiva

Da M1.8 (scelta S1, Architettura ADR-021) il prologo è fatto di **due scene**:

| Scena | Che cosa contiene |
|---|---|
| `thepalestitch_prologue.tscn` (gioco) | I corpi di `World` con la sola `Shape`, la luna e le torce (`OmniLight3D` + `TorchFlicker`, gruppo `stealth_light`), le aree delle superfici con la sola `Shape`, marcatori, componenti, giocatore, guardia, HUD; in fondo, l'istanza `Visual` |
| `prologue_visual.tscn` (resa) | `Environment` (`WorldEnvironment`: notte, nebbia, glow); `World/<corpo>`: una `MeshInstance3D` per ogni corpo, con il suo materiale; `Surfaces/<zona>`: il riquadro colorato (`CSGBox3D`, senza collisione) di ogni superficie; `Torches/<torcia>`: la fiamma (`CSGBox3D` emissivo, senza ombra) |

I nodi della scena visiva hanno lo **stesso nome** del corpo, della zona o della torcia a cui corrispondono e la loro **posizione globale** (la scena visiva è nell'origine). Non c'è alcun legame automatico tra le due: chi sposta un corpo sposta anche la sua mesh (§26.11).

**Perché il gioco non cambia.** La mesh di navigazione legge solo i collider statici (`geometry_parsed_geometry_type = 1`), il `LightSensor` e il `NoiseBus` fanno raycast sui collider, la luce di gioco è calcolata e non letta dal rendering (ADR-004). `Visual` sta in fondo alla scena: i corpi fisici vengono creati nello stesso ordine di prima. Le partite di riferimento restano identiche seme per seme (criterio A2 di M1.8).

**La casa del mercante (M2.4).** `World/MerchantHouse` non è più un blocco pieno: è un `Node3D` in (22; 0; −12) con i gruppi `Ground`, `First`, `Attic`, `Roof` di moduli istanziati (§26.13) e, nei gruppi dei piani, le stanze (`Kitchen`, `Storeroom`, `Study`, `Chamber`) con gli arredi come `StaticBody3D`. La scena visiva ripete l'albero con gli stessi nomi: un `Node3D` per modulo con un `MeshInstance3D` per ogni collider del modulo (stessi nomi: `Shape`, `Left`, `Right`, `Lintel`, `Sill`), un blocco grigio per arredo, la testa a blocco `World/MerchantHouse/First/Study/MerchantHead` (solo visiva). Le facce esterne sono quelle del blocco di prima (muri perimetrali con la faccia sul bordo, finestra dello studio e abbaino chiusi da un collider, sottotetto pieno fino a 7 m): ombra della luna, vista e rumori in strada non cambiano, e le partite di riferimento restano identiche. Il resto della casa (stanze, varchi, superfici, luci, buco della serratura, registro, marcatori, abbaino) sta sotto il nodo `House`; le sezioni `house` e `trap` sotto `Sections`. Pianta quotata: briefing del passo 5 di M2.4.

**Il controllo.** `SceneSeparationTests` (test unitario, a ogni `verify`) legge ogni `.tscn` di `levels/`: nella scena di gioco nessun nodo `MeshInstance3D`, `CSG*`, `WorldEnvironment`, `GPUParticles3D`, `Decal`; in una `*_visual.tscn` nessun corpo o area (`CollisionObject3D` e sottotipi), `CollisionShape3D`, `CollisionPolygon3D`, `Marker3D`, nessuna luce del gruppo `stealth_light`, nessun CSG con `use_collision`. I nodi delle scene istanziate (giocatore, guardia, HUD) non contano: le loro scene visive arrivano con M3 (CR-043). Le scene di `dev/` (p. es. `KitSmoke`) non sono controllate.

---

## 24. HUD e pausa

**Codice:** `shared/ui/Hud.cs`, `PauseMenu.cs`. **Scena:** `shared/ui/Hud.tscn`.

### 24.1 L'HUD

Dal 28 novembre 2026 (M1.5, CR-010) l'HUD **non conosce né il giocatore né le guardie**. **Ascolta** gli eventi di `GameEvents` e **riceve comandi** dal livello. Lo verifica un test d'architettura: `shared/ui` può usare solo `Core`.

| Elemento | Fonte | Aggiornamento |
|---|---|---|
| Occhio, barra del rumore, andatura, superficie, prompt "[E] Forza la serratura" | `GameEvents.PlayerChanged`: il giocatore pubblica a ogni passo fisico visibilità, rumore, chiave dell'andatura, della superficie e dell'azione a portata (vuota se bloccato) | memorizzato all'evento, mostrato a ogni frame |
| `?` / `!` in alto | `GameEvents.SuspicionChanged` (ogni attore, quando cambia), `AlarmRaised`, `ActorLeft` | il sospetto più alto tra gli attori noti |
| Filo del fiato (`Breath`, uno `StitchLine` senza animazione): più corto e più sottile man mano che il fiato cala, nascosto quando è pieno (M2.7) | `GameEvents.StaminaChanged` | memorizzato all'evento, ridisegnato solo quando cambia |
| Obiettivo, suggerimento, barra di progresso, campana, vignettatura, banner | metodi chiamati da `PrologueLevel` | su comando |

Gli eventi sono statici: l'HUD si iscrive in `_EnterTree` e si disiscrive in `_ExitTree`, altrimenti un HUD di un livello già chiuso continuerebbe a ricevere. Lo scenario `hud_follows_game_events` controlla che occhio, andatura, prompt e `!` seguano il gioco.

`Hud.KeyLabel(azione)` trova il tasto associato a un'azione e lo traduce nel nome del tasto sulla tastiera dell'utente (le azioni usano i *physical keycode*, cioè la **posizione** del tasto: su una tastiera francese AZERTY il movimento resta nella posizione di WASD, cioè ZQSD, e l'HUD mostra la lettera stampata sul tasto).

I testi dell'andatura e della superficie sono chiavi (`STANCE_WALK`, `SURFACE_GRAVEL`) tradotte in automatico dai `Label`. Il prompt invece è composto da codice ed è escluso dall'auto-traduzione.

**La riga dei suggerimenti ha due canali** (FIX-004):

| Canale | Metodo | Durata | Uso |
|---|---|---|---|
| Contesto | `SetContextHint(chiave)` | finché non viene sostituito o cancellato (`""`) | Istruzioni dell'azione in corso: la serratura |
| Notifica | `Notify(chiave, secondi)` | i secondi indicati | Tutorial, campana |

Una notifica copre il contesto finché dura; quando scade, il contesto ricompare. Così il rintocco della campana non cancella più le istruzioni della serratura. Ogni cambio usa un solo tween di dissolvenza: il precedente viene fermato con `Kill()` (FIX-010).

**Tasti nei testi** (FIX-009). I suggerimenti non scrivono più "premi E": scrivono un segnaposto con il nome dell'azione, `{interact}`, e `Hud.FillKeys` lo sostituisce con il tasto davvero associato nella Input Map. `{move}` sta per i quattro tasti di movimento. Se un domani il tasto cambia, i testi restano veri.

### 24.2 La pausa

Esc apre il menu di pausa (`PauseMenu`), che imposta `GetTree().Paused = true`. Che cosa si ferma lo decide la proprietà `ProcessMode` di ogni nodo:

| `ProcessMode` | In pausa |
|---|---|
| `Inherit` (default) | Come il padre; alla radice equivale a `Pausable` |
| `Pausable` | Si ferma |
| `Always` | Continua |
| `WhenPaused` | Gira **solo** in pausa |
| `Disabled` | Non gira mai |

`PauseMenu` e `SceneRouter` sono `Always`: possono ricevere input e fare dissolvenze anche a gioco fermo. Anche i timer del livello per il banner sono `Always`, per questo il ritorno al menu dopo il banner funziona comunque.

`PauseMenu` ricorda la modalità del mouse prima della pausa (catturato in prima persona) e la ripristina alla ripresa.

---

## 25. Shader e controlli disegnati

### 25.1 La nebbia dei menu (`shared/ui/shaders/fog_backdrop.gdshader`)

Lo shader colora ogni pixel del `ColorRect` di sfondo. L'idea è il **rumore frattale** (*fbm, fractional Brownian motion*):

1. `hash(p)` dà un numero pseudo-casuale per ogni punto della griglia intera.
2. `value_noise(p)` interpola dolcemente quei numeri: una superficie ondulata e continua.
3. `fbm(p)` somma 5 *ottave* di rumore, ognuna a frequenza doppia e ampiezza dimezzata: grandi banchi di nebbia con dettagli sempre più fini.
4. Il **domain warping** usa un primo fbm per deformare le coordinate di un secondo fbm: la nebbia si attorciglia invece di scorrere rigida.
5. `TIME × speed` sposta tutto lentamente.
6. La nebbia si addensa verso il basso dello schermo (`smoothstep` su `UV.y`), come sulla strada.
7. La vignettatura scurisce i bordi in base alla distanza dal centro.

I parametri (`uniform`) `deep`, `mist`, `speed`, `vignette` si regolano dal materiale nell'Inspector.

### 25.2 La vignettatura in prima persona (`first_person_vignette.gdshader`)

Per ogni pixel calcola la distanza dal centro dello schermo (schiacciata in verticale) e restituisce un nero la cui opacità sale con `smoothstep` tra 0,32 e 0,78 di distanza: l'effetto "dentro il cappuccio".

### 25.3 Controlli disegnati con `_Draw`

| Classe | Che cosa disegna | Tecnica |
|---|---|---|
| `LightGem` | L'occhio dell'HUD | Contorno a lente costruito con un seno, `DrawColoredPolygon` |
| `PipBar` | I valori delle abilità | Croci di filo per i punti pieni, cerchietti per i vuoti |
| `StitchLine` | La ferita che si cuce | Polilinea irregolare con seme fisso, punti che si allungano con `Progress` |
| `PortraitCard` | Il ritratto | Poligoni in coordinate normalizzate (§17.4) |

Un controllo disegnato si ridisegna solo quando chiama `QueueRedraw()`: tutti e quattro lo fanno solo quando il valore cambia.

---

# Parte III — Operare sul progetto

## 26. Ricette

Ogni ricetta indica i passi nell'editor e le eventuali modifiche al codice. Dopo ogni modifica: salva la scena (Ctrl+S), premi F5 o F6, verifica.

### 26.0 Dove mettere un file nuovo

La cartella decide il modulo e il namespace; il test d'architettura (`ArchitectureTests`, a ogni `verify`) rifiuta un file nel posto sbagliato. Regole complete: Architettura §3.

| Il file serve… | Cartella | Namespace |
|---|---|---|
| a più scene (attori, sensi, giocatore, oggetti di livello, HUD) | `shared/<area>/`, scena e script insieme | `ThePaleStitch.<Area>` (es. `shared/level_kit` → `LevelKit`) |
| come formula pura, senza Godot | `shared/rules/` (la compilano anche i test) | `ThePaleStitch.Rules` |
| a una schermata del guscio (menu, video, creazione) | `frontend/<schermata>/` | `ThePaleStitch.Frontend` |
| a un solo livello | `levels/<livello>/` | `ThePaleStitch.Levels.<Livello>` |
| solo allo sviluppo (scenari, banco, pannello) | `dev/` | `ThePaleStitch.Dev` |

Il codice di `shared/` non scrive mai il percorso di una schermata o di un livello: per uscire da un livello usa `SceneRouter.Instance.GoHome()` o `Restart()`. I percorsi delle schermate stanno solo in `frontend/Routes.cs`. Per spostare un file usa il FileSystem dell'editor, oppure `git mv` insieme al suo `.uid`.

### 26.1 Aggiungere una torcia

1. Apri `levels/prologue/thepalestitch_prologue.tscn`, seleziona `Torches/TorchStreet`, premi **Ctrl+D** per duplicarla.
2. Spostala nella vista 3D (o scrivi la posizione in Inspector → Transform). Tienila a circa 0,4 m da un muro, non dentro: il raycast dal personaggio verso la luce colpirebbe il muro prima di arrivarci, e la torcia non illuminerebbe mai nessuno.
3. Regola `Light Energy`, `Omni Range`, `Depth` del tremolio.
4. La fiamma che si vede sta nella scena visiva (§23.5): apri `levels/prologue/prologue_visual.tscn`, duplica `Torches/TorchStreet`, dalle il nome della torcia nuova e la **stessa posizione** della luce.

Non serve altro codice: la copia è già nel gruppo `stealth_light` e il `LightSensor` la conta. Per una luce **solo decorativa** che non deve tradire il giocatore, toglila dal gruppo (pannello Nodo → Gruppi).

### 26.2 Aggiungere una zona di superficie

1. Seleziona una zona esistente in `Surfaces` e duplicala.
2. Spostala; per cambiarne la dimensione modifica **la forma** `Shape`, non la scala del nodo.
3. Il riquadro colorato sta nella scena visiva (§23.5): in `prologue_visual.tscn` duplica il `CSGBox3D` corrispondente sotto `Surfaces`, dagli il nome della zona, la sua posizione (Y 0,02, o 0,03 se deve stare sopra un'altra) e la stessa larghezza e profondità della forma. `Use Collision` resta spento.
4. In Inspector scegli `Surface`. Se si sovrappone a un'altra zona, imposta `Priority` più alta per quella che deve vincere.

Per un **nuovo tipo** di superficie (ad esempio "foglie"):

1. aggiungi il valore all'enum `SurfaceType` in `SurfaceZone.cs`;
2. aggiungi il moltiplicatore nello `switch` di `Loudness`;
3. aggiungi la chiave `SURFACE_LEAVES` nel CSV.

### 26.3 Aggiungere una guardia

1. Trascina `shared/actors/Watchman.tscn` dal FileSystem nella scena del livello.
2. Crea un `Node3D` (ad esempio `PatrolRound2`) con dei `Marker3D` figli: sono le tappe, in ordine.
3. Seleziona la nuova guardia e in Inspector imposta `Patrol Path` sul nodo appena creato. Sul nodo della guardia ci sono solo i dati dell'istanza (ronda, nascondigli, sentinella) e l'archetipo; i numeri del comportamento stanno nell'archetipo (§22.0). Per una guardia **diversa** (più attenta, più lenta) duplica `watchman.tres` (e, se serve, uno dei profili) con un nome nuovo, cambia i numeri e assegna il nuovo file al campo `Archetype` di quella guardia: le altre non cambiano.

4. Per i nascondigli che deve perlustrare e verso cui si volta: un `Node3D` con dei `Marker3D` figli, collegato a `Search Path`. Lo scenario `search_points_are_reachable` controlla che siano su terreno calpestabile.
5. Per una sentinella ferma: spunta `Sentry`.
6. Per una guardia che entra **già in caccia** (M2.5): spunta `Starts Hunting` e lascia vuoto `Patrol Path`; cerca i nascondigli di `Search Path` dal più vicino (§22.7).

Il livello e l'HUD la trovano da soli tramite il gruppo `guards`. L'allarme passa da `GameEvents.AlarmRaised`, che `LevelAttempt` ascolta: una guardia creata dopo l'avvio (per esempio da un `TimedArrival`, §26.18) cattura il giocatore come le altre. Per farla arrivare dopo un tempo: una scena a parte con le guardie e un `TimedArrival` (§26.18), come `levels/prologue/trap_guards.tscn`.

Ricorda FIX-001: oggi il giocatore attraversa le guardie.

### 26.4 Aggiungere un costume o una tinta

In `shared/character/CharacterCatalog.cs`, dentro `Costumes`:

```csharp
new("sexton", Visibility: 0.90f, Noise: 0.95f, BeltSlots: 4, new[]
{
    new DyeDef("sexton_grave", new Color("1d1d1b"), new Color("3f3c35")),
    new DyeDef("sexton_rust",  new Color("2c1d16"), new Color("5a3a28")),
    new DyeDef("sexton_bone",  new Color("6d685c"), new Color("9a9384")),
}),
```

Poi nel CSV: `COSTUME_SEXTON_NAME`, `COSTUME_SEXTON_DESC`, `COSTUME_SEXTON_GUISE`, `VARIANT_SEXTON_GRAVE`, `VARIANT_SEXTON_RUST`, `VARIANT_SEXTON_BONE`, in inglese e italiano.

### 26.5 Aggiungere un mestiere

Una riga in `Trades` con sei valori da 1 a 5, nell'ordine Passo, Ombra, Dita, Lama, Veleno, Nerbo. La convenzione attuale è che la somma faccia 16:

```csharp
new("fence", new[] { 3, 4, 4, 1, 2, 2 }),
```

Più quattro chiavi: `TRADE_FENCE_NAME`, `_DESC`, `_PERK`, `_PERK_DESC`. La dote resta solo testo finché CR-018 non le implementa.

### 26.6 Cambiare o aggiungere un testo

Modifica la riga in `localization/strings.csv`, salva, torna nell'editor: Godot reimporta il CSV da solo. Per una **nuova lingua**:

1. aggiungi una colonna (ad esempio `fr`) al CSV;
2. Godot genera `strings.fr.translation`;
3. aggiungilo in Progetto → Impostazioni progetto → Localizzazione → Traduzioni;
4. il pulsante della lingua nel menu oggi alterna solo inglese e italiano (`MainMenu.ToggleLanguage`): va esteso.

Per nominare un tasto in un testo si scrive il nome dell'azione tra graffe, ad esempio `{interact}` o `{move}`, mai la lettera (§24.1). I test unitari controllano che i segnaposto siano gli stessi in tutte le lingue, che nominino azioni esistenti e che nessun suggerimento scriva un tasto in chiaro.

### 26.7 Bilanciare

| Che cosa | Dove | Come |
|---|---|---|
| Velocità, rumore e cadenza delle andature | Nodo `Player` (Inspector) | Gruppi "Speed", "Footstep noise radius", "Seconds between footsteps" |
| Sensi, reazioni, velocità e perlustrazione della guardia | `shared/actors/archetypes/*.tres` (doppio clic: si apre nell'Inspector) | `watch_senses`, `watch_awareness`, `watch_gaze`, `watchman` (§22.0). Aggiorna anche `ArchetypeTests`: è la tabella ufficiale |
| Soglie della percezione (luce, riconoscimento, presenza) | `Rules/PerceptionRules` (codice, con test) | `LitAt` 0,30, `RecognizeRange` 10 m, `PresenceStanding` 2,5 m… |
| Lanterna della guardia | `Watchman.tscn`, nodo `Lantern` | Energia e raggio |
| Peso di luci, luna, luce minima | Nodo `Player/LightSensor` (Inspector) | `Local Light Weight`, `Sky Light Weight`, `Ambient Floor` |
| Campana, rumore della serratura | Nodi `Bell` e `MerchantDoor` del prologo (Inspector) | `Every`, `Seconds`, `FirstAt`, `Rise`, `Fall`; `NoiseRadius`, `NoiseEvery` (§23.1) |
| Rumorosità delle superfici | `SurfaceZone.Loudness` (codice) | |
| Attenuazione dei muri, mascheramento massimo, tetto dell'udito | `Rules/StealthRules` (codice, con test) | |
| Effetto di abilità e costumi | `Rules/CharacterRules` (codice, con test) | Le tre formule del §17.2 |
| Fattori di andatura sulla visibilità | Nodo `Player` (Inspector) | Gruppo "Visibility by stance": 0,75 / 1 / 1,15 / 1 |

Per i valori nell'Inspector modifica la **scena** (`Player.tscn`, `Watchman.tscn`), non il default nel codice (§9.2). Se cambi una formula in `Rules/`, aggiorna anche i test che la descrivono: sono la tabella ufficiale dei numeri.

### 26.8 Aggiungere un'azione di input

1. Progetto → Impostazioni progetto → Mappa input: scrivi il nome (ad esempio `whistle`), **Aggiungi**, poi associa un tasto.
2. In `InputActions.cs`: `public static readonly StringName Whistle = "whistle";`
3. Usala nel codice con `Input.IsActionPressed(InputActions.Whistle)` o `@event.IsActionPressed(...)`.

### 26.9 Ritoccare il video iniziale

Vedi §16.3.

### 26.10 Un livello nuovo con il kit

Il livello si **compone** con i nodi di `shared/level_kit/` (§23.1); lo script del livello, se serve, collega soltanto. L'esempio minimo, senza script, è `dev/scenes/KitSmoke.tscn`.

1. **Il solido.** Un nodo `World` (`NavigationRegion3D` con una `NavigationMesh` con `geometry_parsed_geometry_type` = collider statici) con pavimento, muri e ripari come `StaticBody3D` sul layer 1, ciascuno con la sola `CollisionShape3D`. Il perimetro va chiuso da muri e verificato con la mappa di raggiungibilità (scenario `prologue_reachability` come modello).
   **Ciò che si vede** va in una scena a parte, `levels/<livello>/<livello>_visual.tscn` (mesh, CSG senza collisione, `WorldEnvironment`), istanziata in fondo alla scena del livello come nodo `Visual` (§23.5). `SceneSeparationTests` rifiuta una mesh nella scena di gioco o un collider nella scena visiva.
2. **La guardia.** Un nodo `PatrolRoute` (*Add Child Node*, cerca il nome) con dei `Marker3D` figli (le tappe, in ordine) e un `SearchPointSet` con i nascondigli; istanzia `Watchman.tscn` e collega `Patrol Path` e `Search Path` (§26.3).
3. **Il suono d'ambiente.** Un nodo `AmbientNoiseSource`: `Every`, `Seconds`, `FirstAt`, `Rise`, `Fall` nell'Inspector.
4. **La serratura.** Un'`Area3D` sul layer 4 (maschera 0, `monitoring` spento) con script `LockInteraction`, una `CollisionShape3D` per la portata e un `Marker3D` figlio a cui puntare `Look Target Path`. Si avvia da sola quando il giocatore la usa.
5. **L'ordine nel passo fisico.** Se il livello ha un suono d'ambiente e una sorgente di rumore che lo deve sentire nello stesso passo (la serratura), dai al suono d'ambiente una `Process › Physics Priority` più bassa di quella della serratura, ed entrambe negative, prima di giocatore e guardia (nel prologo −2 e −1; §23.3).
6. **Tutorial e obiettivo** (facoltativi). Un nodo `Node3D` `Tutorial` con dei `TutorialTrigger` figli (`Area3D` con una forma a scatola, `Key` dal CSV) e un `ObjectiveTracker` con `Initial Key`. Questi componenti non parlano con l'HUD: lo script del livello collega `Triggered` a `Hud.Notify` e `Changed` a `Hud.SetObjective`, come `PrologueLevel`.
7. **Il tentativo.** Un nodo `LevelAttempt` come **primo figlio** della radice (*Add Child Node*, cerca il nome), con `Nav Region Path` verso `World` e, se il livello ha sezioni, `Sections Path` verso un `Node3D` con dei `LevelSection` figli in ordine di gioco (`Id` unico). Fa lui seme, azzeramento del `NoiseBus`, cottura della navigazione, allarme e ripartenza (§23.2): lo script del livello non chiama mai `RunSeed.Begin`, `NoiseBus.Reset`, `BakeNavigationMesh` né `Restart`.
8. **Lo script del livello** (se serve): ottiene i nodi dai `NodePath` esportati, si iscrive agli eventi C# in `_Ready` (compresi `Caught` e `SectionStarted` del tentativo), si disiscrive in `_ExitTree`, decide che cosa mostrare alla cattura e quando il livello è finito (`End()`). Nessuna logica di gioco nel suo `_Process`.
9. **La prova.** Uno scenario che carica la scena e ne controlla i componenti (modello: `prologue_is_wired_with_the_kit`), poi `verify`.
10. **Gli interni** (se il livello ha edifici in cui si entra). Un'`Area3D` con script `InteriorZone` per ogni stanza (`Building`, `Floor` 0/1/2, `Room`; le zone di una stanza non si sovrappongono) e un `Marker3D` con script `InteriorOpening` per ogni varco (`Building`, `RoomA`, `RoomB` vuoto = esterno, `Door Path` vuoto = sempre aperto). Layer e maschera li imposta il componente (interagibili, maschera del giocatore). Esempio minimo: `dev/scenes/InteriorSmoke.tscn`.

### 26.11 Spostare o aggiungere un muro

Un muro (o una casa, una cassa, un riparo) vive in **due scene** (§23.5): il collider nella scena di gioco, la mesh nella scena visiva. Il gioco legge solo il collider; la mesh è ciò che vede il giocatore. Vanno tenuti insieme a mano.

**Spostare un muro.**

1. Nella scena del livello (`thepalestitch_prologue.tscn`) seleziona il corpo sotto `World` (p. es. `World/Cart`) e cambia la sua posizione in Inspector → Transform. Sposta il **corpo**, non la sua `Shape`: la forma resta centrata nel corpo.
2. In `prologue_visual.tscn` seleziona il nodo con lo stesso nome sotto `World` (`World/Cart`) e scrivi **la stessa posizione**. Se cambi la dimensione, cambia insieme la `BoxShape3D` della `Shape` e la `BoxMesh` della mesh.
3. Con *Debug → Forme di collisione visibili* (§27) premi F6 sulla scena del livello: la forma azzurra deve coincidere con la mesh.

**Aggiungere un muro.**

1. Nella scena del livello duplica un corpo di `World` (Ctrl+D), rinominalo, spostalo; nella sua `Shape` fai **Make Unique** sulla forma prima di cambiarne la dimensione, altrimenti cambi anche l'originale.
2. In `prologue_visual.tscn` duplica la mesh corrispondente sotto `World`, dalle lo stesso nome e la stessa posizione, **Make Unique** sulla mesh e la stessa dimensione della forma; scegli il materiale.
Un collider senza mesh è un muro invisibile; una mesh senza collider è un muro che si attraversa: in entrambi i casi il giocatore viene ingannato.

**Dopo ogni muro spostato o aggiunto.** Cambia il gioco: la mesh di navigazione si ricalcola da sola all'avvio (ADR-008), ma l'area raggiungibile, i nascondigli e la ronda vanno riverificati (`prologue_reachability`, `search_points_are_reachable`), le partite di riferimento cambiano e il banco si rimisura (§29). Spostare **solo** una mesh della scena visiva non cambia il gioco, ma può far vedere un muro dove il gioco non lo ha.

---

### 26.12 Mettere un punto di controllo in un livello

Chi viene catturato riparte dall'ultimo punto di controllo raggiunto, non dall'inizio del livello (D-12); non ci sono salvataggi liberi. Un punto di controllo è lo **stato di inizio di una sezione dichiarata** (G-3): il `LevelSection` del tentativo del livello (`LevelAttempt`, M2.4). Non esiste un secondo contratto: **ogni sezione dichiarata è un punto di controllo** (arbitrato del PM del 13 dicembre 2026, ADR-024).

1. **La sezione.** Sotto il nodo `Sections` del livello (quello di `LevelAttempt.SectionsPath`) un `LevelSection` (`Marker3D`) con il suo `Id`, nel punto in cui il giocatore ricomincia. L'**ordine dei figli** di `Sections` è l'ordine delle sezioni lungo il livello: disponili nell'ordine di gioco, perché il punto non torna mai indietro.
2. **Quando si raggiunge.** Se la sezione comincia con un fatto scritto (la serratura aperta, la fine di un momento) lo script del livello chiama `LevelAttempt.EnterSection(id)` in quel momento: non servono altri nodi (nel prologo `house` e `trap`). Se comincia in un luogo, una zona **`Checkpoint`** (`Node3D` del kit) con `SectionId`, `Size`, `PlayerPath` e `AttemptPath` chiama `EnterSection` una volta quando il corpo del giocatore ci entra. Il `Checkpoint` non ha corpo fisico (la simulazione di Jolt non lo vede) e va nella **scena di gioco** (ADR-021). La zona non scatta più dopo una cattura (`LevelAttempt.Over`) né quando il tentativo è già in quella sezione (ripartenza dal punto). Esempio: le due zone `MiddleZone` e `EastZone` sotto `Sections` in `dev/scenes/GroupYard.tscn`.
3. **Che cosa succede alla cattura.** `EnterSection` registra la sezione in `Core.Checkpoints` (scena, id, ordine = indice del `LevelSection` tra i figli di `Sections`); all'avvio, se `LevelAttempt.RequestedSection` è vuota, `LevelAttempt` chiede `Checkpoints.For(scena)`; la ripartenza (`SceneRouter.Restart`, stessa scena) la conserva e il nuovo tentativo parte con quella sezione richiesta: `LevelAttempt` emette `SectionStarted(id)` e il livello mette il giocatore sul marcatore (con `ResetPhysicsInterpolation()`, e la camera con lui) e applica lo stato della sezione. `SectionStarted` scatta anche quando una sezione si raggiunge giocando: lì il giocatore **non** si sposta (il cortile distingue i due casi con un flag che vale solo nel fotogramma del caricamento, `dev/GroupYard.cs`). Le guardie ripartono dal loro inizio: la scena si ricarica intera, nessuna istantanea.
4. **Quando si dimentica.** Ogni altro cambio di scena (menu, fine del livello, livello successivo) passa da `SceneRouter.ChangeScene`, che chiama `Checkpoints.SceneChanging(percorso)`: con un percorso diverso la memoria si svuota. In memoria il punto si dimentica così (D-41); da M2.12 un punto **nuovo** si scrive anche su disco e «Riprendi» lo rimette in memoria (D-46, §26.16).
5. **La prova.** Uno scenario che raggiunge il punto, provoca l'allarme e controlla che il giocatore riparta dal marcatore (modello: gli scenari `checkpoint_*` del cortile, §29.2).

**Determinismo.** Il seme resta nuovo a ogni tentativo (D-10): la coppia **(seme, sezione)** riproduce il tentativo. Con `RunSeed.Forced` è l'inizio del banco per sezioni (M2.5).

### 26.13 I moduli del kit (griglia di D-24)

Da M2.4 gli edifici in cui si entra si costruiscono con i **moduli** di `shared/level_kit/modules/` (corsia Livelli; le mesh dei moduli sono della Resa, in `shared/render/modules/`, piano di M2 §3 regola 5). Ogni modulo ha una **definizione** (`<nome>.tres`, risorsa `ModuleDef`: tipo, misure, apertura) e una **scena di soli collider** (`<nome>.tscn`, `StaticBody3D` sul layer 1). La scena non richiama la definizione: un livello non carica risorse C# per ogni modulo (ADR-022); `LevelKitModuleTests` controlla che i collider di ogni scena abbiano le misure della sua definizione e quelle del §4.3 dell'ordine M2.4.

| Modulo | Misure | Origine |
|---|---|---|
| `wall` | 2 × 3 × 0,5 m | centro dello spigolo in basso della faccia posteriore: il muro sta sulla linea di griglia e occupa lo spessore verso +Z (così un muro perimetrale ha la faccia esterna sul bordo dell'involucro) |
| `corner` | 0,5 × 3 × 0,5 m (pilastro dove i muri si incontrano) | uno spigolo in basso: occupa il quadrato di 0,5 m verso +X e +Z |
| `wall_door` | 2 × 3 × 0,5 m, apertura 1,0 × 2,0 m al centro, da terra | come `wall` |
| `wall_window` | 2 × 3 × 0,5 m, finestra 1,0 × 1,0 m al centro, davanzale a 1,0 m | come `wall` |
| `floor` | solaio 2 × 2 m, spesso 0,5 m | centro della faccia superiore (il piano di calpestio) |
| `stair_ramp` | rampa 2 m × 3,6 m in pianta, 12 alzate da 0,25 m (≈ 40°, sotto i 45° che il giocatore sale); cuneo pieno, gradini solo disegnati (R6) | sul piano di sotto, sotto il centro del bordo alto; scende verso +Z |
| `roof_pitch` | falda 2 × 2 m in pianta, alta 1 m (cuneo pieno) | alla base, sotto il centro del colmo; scende verso +Z |

**La griglia.** 2 m in pianta, 3 m per piano, sotto-griglia di 0,5 m (D-24). Un modulo si istanzia con l'origine sulla sotto-griglia in x, y e z e ruotato di multipli di 90°; i solai di un piano hanno l'origine alla quota del piano (3 m, 6 m). Le regole pure stanno in `shared/level_kit/rules/ModuleRules.cs` (compilata nei test): misure, `OnGrid`, `RightAngle`, `OpeningFits`, `Inside` (dentro l'involucro) e `MaxHeightUnderLight` (quanto un punto può salire sopra un blocco senza cambiarne l'ombra sotto la luna).

### 26.14 Aggiungere una stanza con `InteriorZone` e i varchi

1. **I muri.** Moduli di §26.13 sotto `World/<edificio>/<piano>`, con l'origine sulla sotto-griglia; un muro perimetrale ha la faccia esterna sul bordo dell'edificio. Gli arredi sono `StaticBody3D` con la sola `Shape` sotto `World/<edificio>/<piano>/<stanza>`. Nella scena visiva, lo stesso albero con un blocco per collider.
2. **La stanza.** Un'`Area3D` con script `InteriorZone` (sotto `House/Rooms` nel prologo): `Building`, `Floor` (0 terreno, 1 primo, 2 sottotetto), `Room`; una o più `CollisionShape3D` a scatola dal pavimento al soffitto. Le zone di stanze diverse non si sovrappongono (una scala alta due piani è una stanza sola, del piano da cui parte).
3. **I varchi.** Un `Marker3D` con script `InteriorOpening` per ogni passaggio: `Building`, `RoomA`, `RoomB` (vuoto = esterno), `Door Path` verso la porta (`DoorLeaf`) o vuoto se il varco è sempre aperto.
4. **Le superfici.** Una `SurfaceZone` per pavimento con una rumorosità propria; dove si sovrappongono vince la `Priority` più alta (nella scala: lato del muro 3, gradini consumati 2, assi 1).
5. **I collegamenti per le guardie (FIX-020, M2.5).** La mesh di navigazione si cuoce una volta sola, all'avvio, con le porte chiuse e `agent_radius` 0,5: l'erosione chiude ogni varco largo 1 m. Per ogni varco un `NavigationLink3D` bidirezionale sotto `World/<edificio>/NavLinks`, con gli estremi a 0,5 m sopra il pavimento (dove sta la mesh) sulle due regioni già cotte, lungo l'asse del varco (la capsula della guardia, 0,35 m, deve passare dal centro). Il link di una porta nasce con `enabled = false` e va nel `LinkPath` del suo `DoorLeaf`, che lo accende in `Open()`; i varchi senza porta hanno il link sempre acceso. Dove la mesh fa tagliare un angolo contro un gradino che la capsula non sale (cima di una rampa che sbuca di fianco a un solaio), un `NavigationObstacle3D` con `affect_navigation_mesh` e senza evitamento toglie quel tratto **solo dalla mesh**: nessun collider, il giocatore non se ne accorge. Nella casa del mercante: `Entrance` (porta, link della strada), `KitchenDoor`, `Bales` (tra le balle e la rampa), `StudyDoor` (porta), `ChamberDoor`, e l'ostacolo `StairHeadKeepOff` sul solaio a ovest della cima della rampa (x 24…25, z −14…−13,5). Prova: `house_guard_reachability`.
6. **La prova.** Mappa di raggiungibilità per piani (`Build(…, 0f, 3f, 6f)`): ogni stanza raggiungibile, nient'altro; poi `interior_zones_report_the_place` come modello per controllare le zone e `house_guard_reachability` per le guardie (la mappa di raggiungibilità usa una mesh di prova propria, non quella delle guardie).

### 26.15 Agganciare un suono a un evento (M2.10)

Il suono ascolta, non decide (Guida §21.8). Per un suono nuovo:

1. **La voce della banca.** In `shared/audio/sound_bank.tres` (Inspector) si aggiunge un `SoundDef` a `Sounds`: `Key` (minuscolo, con trattino basso), `Generator` e i suoi numeri, `Bus` (uno di `default_bus_layout.tres`), `VolumeDb` ≤ 0, e `Positional` con `UnitSize`/`MaxDistance` se deve venire da un punto. Si aggiunge la chiave a `SoundSynthTests.The_bank_has_the_keys_of_S3`.
2. **L'evento.** Deve già esistere: un evento C# di un componente (come `DoorLeaf.Opened`), di `GameEvents` o del `NoiseBus`. Se manca, **non** lo si aggiunge per il suono: è un cambio del gioco e lo decide il PM.
3. **L'ascolto.** In `SoundBoard`: per un evento statico iscrizione in `_EnterTree` e disiscrizione in `_ExitTree`; per l'evento di un nodo, un `NodePath` esportato risolto in `_Ready` e disiscritto in `_ExitTree`. Il gestore chiama `Play(chiave)` (o `PlayAt` per un suono posizionato) e non fa altro: niente eccezioni, niente allocazioni, nessun evento in uscita.
4. **La scena.** Si imposta il percorso sul nodo `Audio` del livello. Il player della chiave nasce da solo dalla banca.
5. **La prova.** Uno scenario in `dev/SoundScenarios.cs` conta `Played[chiave]`; le partite di riferimento restano identiche.

Per sostituire un generatore con un file (S1, solo CC0 con licenza verificata dal committente): il file va in `shared/audio/cc0/` con una riga nel Registro degli strumenti; il resto del gioco non cambia.

### 26.16 Interni visibili: piani che si scoperchiano (M2.11)

1. **La scatola.** Nella scena visiva, sotto `World/<edificio>`, un nodo `Node3D` con script `RoofReveal` per piano: posizione al centro delle stanze del piano, `Size` dalle facce interne dei muri perimetrali (le misure si copiano una volta dalle `InteriorZone` della scena di gioco: `RoofReveal` non legge il gioco). In altezza la scatola va dal pavimento del piano a poco sotto quello di sopra (nel prologo 0–2,9 m e 2,9–6 m): le due scatole non si toccano, così sul pavimento del primo piano (3 m) è attiva solo la seconda. La scatola **non** copre il marciapiede davanti alla porta: in strada la casa resta intera.
2. **I gruppi.** `Lifted` elenca i gruppi visivi dei piani sopra (`../First`, `../Attic`, `../Roof`) ed eventuali oggetti visivi di quei piani fuori dall'albero dell'edificio (nel prologo la fiamma `House/Lights/Candle`). Ogni mesh riceve una copia solo ombra: luna e luci restano fuori come dice il sensore (R1).
3. **Le facciate basse (S1).** In `Cut` i nodi dei muri perimetrali del piano (moduli con l'origine sul pavimento, sottili lungo la Z locale): mentre il giocatore è dentro, quelli rivolti alla camera si tagliano a `CutHeight` (1 m). La parte di ogni mesh sopra il taglio svanisce come un gruppo sollevato (con la sua copia solo ombra: l'ombra resta quella del muro intero), al posto della parte sotto compare una copia bassa che non proietta ombra. Quali muri guardano la camera si rilegge a ogni fotogramma (la normale esterna è l'asse sottile del muro, verso fuori dalla scatola), così il taglio segue i quarti di giro. Se due reveal sfumano la stessa mesh (un muro del primo piano, sollevato dal piano terra e tagliato dal primo) vale la sfumatura più alta.
   **Zoccoli negli interni (M2.13).** Nel prologo `CutHeight` è 0,3 m. In `CutInner` i muri interni del piano (cucina, studio, camera, vano scala): danno su stanze da entrambe le facce, quindi si tagliano quando l'una o l'altra è rivolta alla camera (|normale · camera| > 0,2); i perimetrali solo con la faccia esterna, così quelli sul fondo restano alti e incorniciano la stanza. In `CutAttached` le mesh nell'apertura di un muro ma fuori dal suo modulo (porte, inferriate, scuri): seguono il muro tagliato più vicino, alla stessa altezza; la loro copia bassa è figlia della mesh, così una porta aperta (aspetto nascosto da `DoorLeaf`) nasconde anche lo zoccolo. Le copie solo ombra sono figlie della mesh, per lo stesso motivo.
4. **La prima persona.** Con una camera non ortografica (prima persona, buco della serratura) la casa torna intera subito: la prima persona non cambia.
5. **La sagoma.** Un `SilhouetteApplier` nella scena visiva, se il livello non ha ancora `EngravingLook`.
6. **La prova.** Uno scenario come `prologue_house_reveal`: il giocatore portato in ogni stanza, i gruppi sfumati attesi, nessuno in strada, il sensore uguale con il tetto al suo posto e tolto; per le facciate `prologue_facades_cut`, che misura anche la parte di pavimento nascosta alla camera. Con `--negative` falliscono.

### 26.17 Il salvataggio dei punti di controllo (M2.12)

Un solo slot, `user://saves/slot1.json` (su Windows `%APPDATA%\Godot\app_userdata\The Pale Stitch\saves\`), scritto **solo** quando si raggiunge un punto di controllo nuovo (D-12, D-46): nessun salvataggio libero, nessuna scrittura per tick.

1. **Chi scrive.** `Checkpoints.Reach` solleva l'evento statico `Checkpoints.Reached(SectionStart)` solo quando il punto tenuto **cambia** (sezione successiva o altra scena). La ripartenza dalla stessa sezione, una sezione precedente e `Checkpoints.Restore` non lo sollevano. `Core.SaveStore` (classe statica, non un autoload) è l'unico iscritto: lo aggancia `GameState` in `_EnterTree` (`SaveStore.Attach`, idempotente) e lo sgancia in `_ExitTree`. A ogni `Reached` costruisce un `SaveGame` (profilo, percorso della `DifficultyDef`, progressione, versione del gioco, ora UTC; **nessun seme**, D-10) e lo scrive in modo atomico: file `slot1.json.tmp` nella stessa cartella, poi rinomina sopra lo slot. Un errore di disco si stampa con `GD.Print` e non ferma il gioco.
2. **Chi legge.** `SaveStore.TryLoad(out SaveGame)`: file assente, illeggibile, di altra versione, con id di mestiere/costume/tintura (della tintura si controlla che appartenga al costume)/volto sconosciuti, con una difficoltà che non è un `.tres` di `shared/core/difficulty/` o con una scena che non esiste → «nessun salvataggio», senza eccezioni e senza righe `ERROR`/`WARNING` nel log.
3. **«Riprendi».** Il menu accende `%Continue` solo se `TryLoad` riesce e gli dà il focus (altrimenti va su «Nuovo incarico»). Premuto: `GameState.ApplySave` (profilo, difficoltà con `GD.Load`, residente per ADR-022, progressione), `Checkpoints.Clear` + `Checkpoints.Restore`, poi `SceneRouter.GoTo(scena)`. Il router chiama `Checkpoints.SceneChanging` con la stessa scena e il punto resta; `LevelAttempt` riparte dalla sezione come dopo una cattura e la sua `EnterSection` non solleva `Reached` (stesso ordine): nessuna riscrittura. «Nuovo incarico» non cancella il file: lo sostituisce il primo punto nuovo (S1).
4. **La riga del luogo (S3).** Sotto «Riprendi» la `Label` `%ContinuePlace` mostra la chiave `SAVE_PLACE_<SECTIONID>` (id della sezione in maiuscolo); se la chiave non ha traduzione la riga resta nascosta. Una sezione nuova di un livello che deve comparire nel menu vuole la sua chiave in `strings.csv` (blocco dopo `MENU_QUIT`; quella dei tetti, `SAVE_PLACE_ROOFS`, sta nel blocco dei tetti in fondo al file). Il menu non conosce i livelli (G5).
5. **Fine del livello (S2).** `LevelAttempt.End()` chiama `SaveStore.LevelFinished(scena)`: se lo slot appartiene a quella scena si cancella. Fino a M2.6 nel prologo `End()` lo chiamava l'abbaino; da M2.21 lo chiama la cella (`CellLevel`), l'ultima scena: la fine del prologo cancella il salvataggio. Le scene di passaggio (abbaino, chiusino, diga, riva) usano `LeaveTo`, che lo conserva.
   **Livello in più scene (M2.7).** Per passare a un'altra scena della stessa partita si usa `LevelAttempt.LeaveTo(scena, sezione, dissolvenza)`, non `End()`: il file non si cancella, e la sezione della scena d'arrivo, entrata al caricamento, lo sovrascrive (§23.2). Il salvataggio non manca mai durante il passaggio.
6. **Che cosa non si fa.** Niente altri campi nel `SaveGame` senza una decisione del committente; niente scritture fuori dall'evento; niente `PushWarning`/`PushError` per un file cattivo.

### 26.18 Far arrivare attori dopo un tempo (`TimedArrival`, M2.5)

1. **La scena degli arrivi.** Una scena a parte (per esempio `levels/prologue/trap_guards.tscn`) con gli attori sotto un nodo radice, con **nomi fissi**: i loro generatori sono `RunSeed.For(Name)` (G8). Prima dell'arrivo la scena di gioco non li contiene: niente cambia prima.
2. **Il nodo.** Un `Node3D` con script `TimedArrival` nella scena di gioco, dove gli attori devono comparire: `Arrivals` (la scena), `Seconds` (tempo scritto), `WarnBefore` (anticipo dell'avviso). I numeri stanno nella scena, nessuno nel C#. Dichiarare la sua `process_physics_priority` (l'ordine nel passo fisico, §23.3).
3. **La chiamata.** Lo script del livello chiama `Arrive(scale)` con il `ScriptedGraceScale` della difficoltà (§22.8): da quel passo il conto avanza nel passo fisico; a `Seconds × scale − WarnBefore` arriva `Warned`, a `Seconds × scale` gli attori diventano figli del nodo e arriva `Arrived(istanza)` (tempi in `ArrivalRules`). Una volta per tentativo; una seconda chiamata non fa nulla. Il kit non conosce gli attori: istanzia e basta.
4. **Ingressi scaglionati** (M2.5, revisione 3): con `StaggerMax` > 0 ogni figlio diretto della scena degli arrivi entra per conto suo, da 0 a `StaggerMax` secondi dopo l'arrivo, con il ritardo estratto da `RunSeed.For(nome + ".Entry")` (cambia con il seme, uguale a parità di seme). `Arrived` arriva all'ora scritta; `Entered(nodo)` per ogni attore quando entra. Nella trappola `StaggerMax` è 3 s.
5. **Niente pool** (Architettura §13.11, regola 6): pochi attori, una volta.

### 26.19 Tegole, assi e cadute sui tetti (M2.7, CR-050)

I componenti dei tetti stanno in `shared/level_kit/` e vedono del giocatore solo `IRoofWalker` (G5): `void SetSlip(Vector3 velocity)`, una velocità esterna in m/s, assi del mondo, che il giocatore somma alla sua nel proprio passo fisico; `Vector3.Zero` = nessuna. Tutte le aree si mettono da sole sul layer `interactables` con maschera `player`, non monitorabili (come `TutorialTrigger`). Regole pure in `RoofRules`. I numeri stanno nella scena (G4): i valori per difetto del C# non fanno nulla.

1. **Tegole al bordo (`SlipEdge`, `Area3D`).** Una fascia lungo il bordo (0,8 m nel Design n. 6) con `Outward` (direzione verso fuori, assi del mondo, conta solo la parte orizzontale, normalizzata; zero è un errore nel log), `MaxSpeed` (3 m/s), `InnerAcceleration` (1,5 m/s²) e `OuterAcceleration` (5,5 m/s²). La pendenza cresce verso il bordo (M2.14, passo 1c): a ogni passo fisico, per ogni `IRoofWalker` dentro, la spinta dipende da quanto è entrato nella fascia (centro del corpo, in pianta, lungo `Outward`; la larghezza si legge dalla scatola dell'area) e va in linea retta dal valore interno a quello esterno (`RoofRules.SlipAcceleration`); la velocità di deriva la accumula fino a `MaxSpeed` (`RoofRules.SlipSpeed`) e si passa con `SetSlip`. Da fermo, il vuoto arriva in 0,88 s dal limite interno, 0,59 s da 0,55 m, 0,38 s da 0,30 m. Uscendo chiama `SetSlip(Vector3.Zero)` e la velocità riparte da 0 al prossimo ingresso. `process_physics_priority` più bassa di quella del giocatore (per esempio −1), così il giocatore si muove con la deriva del passo corrente (§23.3). Interrompere la fascia dove poggiano le assi; dove due fasce si sovrappongono vince l'ultima che gira nel passo: meglio non sovrapporle.
2. **Assi (`BreakablePlank`, `StaticBody3D` sul layer `world`).** `HoldSeconds`: negativo (difetto −1) = solida, non cede mai; 0 = marcia, cede nel primo passo fisico dopo il contatto; positivo = cedevole, cede `HoldSeconds` × `PlankHoldFactor` di chi la tocca per primo (D-54, §18.7; la tenuta che vale è `Hold`) dopo il **primo** contatto (il conto non si ferma se si scende). Il contatto lo vede un'`Area3D` figlia, il sensore (la prima `Area3D` figlia, o `SensorPath`): una scatola sottile sopra l'asse, che il codice mette su `interactables`/`player`. Quando cede, nel passo fisico, l'asse toglie il proprio layer e la propria maschera (niente più collisione per il giocatore, le guardie, i raggi della vista e del suono) e solleva l'evento C# `Broke(asse)`, una volta. Nessuna casualità. L'aspetto (asse rotta, asse che cade) è della scena visiva (ADR-021), collegato dal livello a `Broke`. **Crollo a tempo:** `Break()` fa cedere l'asse senza contatto, qualunque sia `HoldSeconds`, nel passo fisico successivo alla chiamata (che può venire da un timer), con lo stesso `Broke` una sola volta; è idempotente. Nei tetti l'asse marcia di G0, quella del gatto (Design n. 6), la fa crollare `RooftopsLevel` 1 s dopo l'arrivo con un timer figlio del livello, come `LevelAttempt.After`.
3. **Caduta (`FallZone`, `Area3D`).** Un volume sotto i tetti (a quota 4,2 nel Design n. 6): quando vi entra un `IRoofWalker` solleva `Fallen(corpo)`, una volta, nel passo fisico. Il livello lo collega a `LevelAttempt.Fail()` (§23.2).
4. **Il giocatore** implementa `IRoofWalker` sul suo `CharacterBody3D` (il corpo che entra nelle aree) e somma la velocità ricevuta, × il fattore del mestiere, alla propria nel suo passo fisico senza integrarla (§18.1 punto 5); l'ultimo valore resta finché non arriva il successivo. `PlankHoldFactor` è il fattore delle assi cedevoli del mestiere (§18.7). Il livello accende il salto con `JumpEnabled = true` (§18.5).

### 26.20 Un tetto nella scena dei tetti (M2.7, CR-050)

La scena dei tetti è `levels/prologue/rooftops.tscn` (gioco) con `rooftops_visual.tscn` (resa, nodo `Visual`, ADR-021) e lo script `RooftopsLevel.cs`. Coordinate del prologo, quote del piano calpestabile.

| Nodo | Che cos'è |
|---|---|
| `Attempt` (primo figlio) | `LevelAttempt`: `SectionsPath` `../Sections`, `RestartSeconds` 0,5, `RestartFade` 0,25; `NavRegionPath` punta a `World`, che è un `Node3D` (nessuna guardia, nessuna cottura) |
| `World` | La città della strada, **stessi nomi, trasformazioni e forme** di `thepalestitch_prologue.tscn` (case, legnaia, vicolo, muri del cortile, parapetto, carretto, casse, barili, suolo); `MerchantHouse` è un solo blocco 10 × 7 × 8 con il corpo in (22; 0; −12) come nel prologo e la forma alzata di 3,5 m. Si sposta solo insieme alla strada (`HarrowmereMapTests`) |
| `Roofs` | Ciò che hanno solo i tetti: `BaleShed` (G0), `TitheBarn` (G4), `Chandlery` (G5), `MarketGround`; `Cover/*` (ripari); `Cornice/*` (cornicione della locanda); `Planks/*` (`BreakablePlank` con il `Sensor`); `Edges/*` (`SlipEdge`) |
| `FallZone` | `FallZone`, tutto ciò che sta sotto quota 4,2; a ovest di X = −34,9, sopra il mercato, solo lo strato tra 2,4 e 4,2 m (M2.15): chi cade lo attraversa, chi sta a terra no |
| `Finish` | `Area3D` su G5: `RooftopsLevel.Reached`, la bottega è raggiunta |
| `Market`, `MarketArchers`, `MarketWatch` | Banchi delle Erbe, i loro arcieri e le guardie a terra (§26.22) |
| `Torches`, `Moon` | Come nella strada (stessi nomi e numeri) |
| `Sections/*` | `roofs` all'uscita dell'abbaino (16,2; 4,4; −15); `gutter` ai piedi della grondaia; `drain` davanti al chiusino |

**Aggiungere un tetto.**

1. **Il blocco.** Sotto `Roofs` uno `StaticBody3D` con la sua `Shape` (scatola dal suolo alla quota del piano), e in `rooftops_visual.tscn` la mesh con lo stesso nome sotto `Roofs` (materiale `roof`), alla stessa posizione (§26.11). Una casa che esiste anche nella strada va invece sotto `World`, uguale nelle due scene.
2. **Le tegole.** Sotto `Roofs/Edges` una `SlipEdge` per ogni bordo aperto: fascia di 0,8 m verso l'interno, da 0,3 m sotto il piano a 1 m sopra (scatola alta 1,3 m), `Outward` verso fuori, `MaxSpeed` 3, `InnerAcceleration` 1,5, `OuterAcceleration` 5,5, `process_physics_priority` −1. Le fasce nord e sud prendono tutta la larghezza, quelle ovest ed est stanno tra le due: agli angoli non si sovrappongono. Si interrompono dove poggia un'asse; nessuna fascia contro un muro o un cornicione. Nella scena visiva, una striscia `CSGBox3D` (materiale `tiles`) con lo stesso nome. Da M2.17 le strisce sono nascoste e servono da misura: poi si rigenera la veste (§30.8).
3. **Le assi.** Sotto `Roofs/Planks` un `BreakablePlank` (spessore 0,1 m) il cui piano superiore va **da bordo a bordo** (in salita, da quota a quota), con un `Sensor` (`Area3D`) figlio: una scatola alta 0,2 m appoggiata sull'asse, lunga quanto l'asse, così il conto parte quando la capsula tocca l'asse e non prima. `HoldSeconds` −1 solida, 0 marcia, 1,5 cedevole. Mesh con lo stesso nome sotto `Visual/Roofs/Planks` (materiali `plank_sound`, `plank_rotten`, `plank_yielding`): quando l'asse cede `RooftopsLevel` la nasconde.
4. **La caduta.** Il tetto deve stare sopra 4,2 m (la cima di `FallZone`); se è più basso, allargare la zona non basta: è una scelta di design. Una cima della strada che sta sopra 4,2 e non è un tetto (il muretto `World/AlleyEnd`, 4,5 m) va coperta da una seconda forma della zona (`FallZone/AlleyEndTop`), altrimenti ci si lascia cadere sopra senza essere presi.
5. **Le scorciatoie.** Per ogni coppia di tetti non collegata in avanti la distanza tra i bordi deve superare la portata massima del salto più gli aiuti (briefing del passo 3 di M2.7: di corsa 4,8 m in piano, + 0,67 m di tolleranza dopo il bordo, + 0,7 m di capsula); un dislivello in salita oltre l'altezza del salto (0,9 m) chiude il varco. Lo verifica `roofs_no_shortcut`.

**`RooftopsLevel`.** Al `ready` della radice, dopo `LevelAttempt`, se nessuna sezione è stata chiesta entra in `roofs` (un punto di controllo nuovo, che scrive il salvataggio); all'avvio della sezione mette il giocatore sul marcatore. `FallZone.Fallen` → `LevelAttempt.Fail()`; `Caught` blocca le gambe. L'asse marcia di G0 (`CatPlank`) cade `CatSeconds` (1 s) dopo l'avvio della sezione, contati nel passo fisico del livello, a ogni tentativo (revisione 1 di M2.7). L'ingresso in `Finish` mette `Reached` (la bottega); `Finished` si solleva una volta, nel passo fisico, quando il chiusino cede, e `Escaped` resta vero (M2.15). Da M2.7 (passo 4) `RooftopsLevel` è anche il collegamento con il resto della partita:

| Che cosa | Come |
|---|---|
| Arrivo dall'abbaino | Il prologo chiama `LevelAttempt.LeaveTo(RooftopsLevel.ScenePath, RooftopsLevel.SectionRoofs, …)`: le due costanti stanno nello script dei tetti, perché `levels/` non vede `frontend/Routes` (G5). La sezione chiesta vale solo per questa scena (§23.2) |
| Salto | `_Ready` accende `PlayerController.JumpEnabled`, la grondaia lo spegne (D-47): i tetti sono l'unico posto dove Spazio fa qualcosa |
| Obiettivo | `Hud.SetObjective("PROLOGUE_OBJ_ROOFS")` in `_Ready` (la scena non ha un `ObjectiveTracker`; gli obiettivi seguenti li mette lo script: grasso, grondaia, mercato, chiusino) |
| Suggerimenti | `HINT_JUMP` a ogni avvio della sezione `roofs` (anche dopo una caduta), per `HintSeconds` (8 s, come un `TutorialTrigger`); `HINT_BREATH` la prima volta in un tentativo che il giocatore resta senza fiato (`GameEvents.StaminaChanged` con `PlayerController.Exhausted`; iscrizione in `_EnterTree`, disiscrizione in `_ExitTree`). Niente `TutorialTrigger` nella scena: li mostra lo script |
| Caduta | `FallZone.Fallen` → `Fail()`: niente banner «visto», solo le gambe bloccate; `LevelAttempt` riparte dai tetti dopo 0,5 s |
| Uscita (chiusino) | Nel passo fisico, dopo `Finished`: gambe bloccate, strada calma, `Attempt.LeaveTo(CanalLevel.ScenePath, CanalLevel.SectionCanal, CanalFade)` (M2.16): il salvataggio resta finché il Canale non entra nella sua sezione. La diga del Canale porta alla riva (§26.26) |

**Collegare un tetto o una scena nuova della stessa partita.** (1) La scena d'arrivo dichiara la sua sezione con un `LevelSection` sotto `SectionsPath` e la costante pubblica del percorso nel proprio script; (2) chi parte chiama `LeaveTo(percorso, sezione, dissolvenza)`, mai `End()`; (3) i testi nuovi (obiettivo, suggerimenti, `SAVE_PLACE_<SEZIONE>` per la riga di «Riprendi», banner) vanno in `strings.csv` in inglese e italiano con i prefissi controllati da `LocalizationTests` (`PROLOGUE_`, `HINT_`), poi si reimporta il progetto per rigenerare `strings.en.translation` e `strings.it.translation` (§26.6) e si committano anche quelli.

### 26.21 Frecce, arcieri e inseguitori (M2.14, CR-064, CR-059)

Sono componenti del kit, senza IA: vedono il giocatore solo come `IArrowTarget` (piedi, petto, velocità, se è in ombra, se è in volo) e si muovono nel passo fisico. Le formule sono in `ArrowRules` e `PursuitRules`.

1. **Le frecce (`ArrowPool`, `shared/level_kit/arrows/`).** Un insieme fisso (`Size`, 24) creato con la scena, dopo il giocatore nell'albero. `Loose` prende prima una freccia libera, poi quella piantata da più tempo; se sono tutte in volo risponde `false`. La freccia è una parabola calcolata: a ogni passo si guarda il tratto percorso e vale il primo incontro, un corpo del mondo (resta piantata) o il bersaglio (entro `HitRadius`). Il segno a terra resta per tutto il volo. Numeri in `arrow.tres`: colpo 0,45 m, imprecisione 0,15 m, corda 0,5 s, ricarica 2,5 s, prima freccia a 2 s, danno 60, barcollamento 0,5 s.
2. **Un arciere (`ArcherPost`).** Un nodo con `Bow` (da dove parte la freccia), una resa con `Drawn` (la corda tesa) e uno spartito `ArcherScoreDef`: tempo di volo, `Zones` (il terreno che batte) e `Approaches` (il varco o l'asse che ci porta). Tende la corda quando il giocatore è nella zona o prende la via per arrivarci, poi tira dove sarà; trattiene la freccia finché è in volo. In ombra (petto sotto `PerceptionRules.LitAt`) mira all'ultimo punto visto. Se il giocatore lascia la sua zona abbassa l'arco. **Le zone di due arcieri non si toccano mai.**
3. **Scegliere una postazione.** `roofs_cover --sweep` prova le postazioni libere a nord delle case e quelle in scena con voli di 0,8 · 1,0 · 1,2 s, e annota quelle che battono almeno il 60 % del percorso e lasciano un riparo da 4 m² entro 3 m. Contano anche i muri delle case: con un volo breve l'arco incontra la gronda.
4. **Gli inseguitori (`RoofPursuit`, `shared/level_kit/pursuit/`).** Figli `LanternBearer`, un percorso scritto (`PatrolRoute`) sulle sommità piane che passa dietro ogni riparo, `EdgesPath` con le tegole da evitare. L'altezza si legge dai collider. Chi vede il giocatore sullo stesso tetto lascia il percorso e gli va incontro, senza salire sulle tegole; se lo perde torna al punto del percorso più vicino in avanti. Numeri in `pursuit.tres`: 12 s, 4 m/s, 2 m/s dopo 1 s senza vista, presa a 1,2 m, 1,5 m tra l'uno e l'altro.
5. **Le guardie in strada (`RouteRunner`).** Corrono in tondo su un percorso scritto: non vedono e non prendono nessuno, la caduta finisce già il tentativo.
6. **Il livello.** All'inizio della sezione `RooftopsLevel` dà il bersaglio e i fattori della difficoltà a frecce, arcieri e inseguitori; `CalmTheStreet()` ferma tutto a tentativo finito, e la usano gli scenari del solo percorso.

### 26.22 Grasso, grondaia, mercato e chiusino (M2.15, CR-050)

1. **Un oggetto da prendere (`PickupItem`).** Un `Interactable` con `HoldSeconds`: si tiene premuta l'azione, lasciando prima si ricomincia. `HoldScale` 0 lo fa prendere al tocco, senza fermarsi (non solleva `Started`). Il livello blocca le gambe tra `Started` e la fine e nasconde la mesh.
2. **Una discesa (`SlideDescent`).** Un `Interactable` con `TopPath` e `FootPath` (i piedi di chi scende), `Speed`, `MountSeconds` (scavalcare il bordo). Senza `Greased` solleva `Refused`. Porta un `CharacterBody3D` dopo il suo passo fisico (priorità 1), quindi la gravità non si accumula. Il livello blocca le gambe, mette `FallZone.Spared` e lo toglie a terra.
3. **La corsia (`Market/Way`).** Una `PatrolRoute` nel mezzo della strada tra i banchi. La seguono gli arcieri e il banco; se si sposta un banco va spostata anche lei. `market_is_closed` controlla che non si esca.
4. **Un arciere di corsia (`LaneArcher`).** Come `ArcherPost`, ma mira lungo `WayPath`: la freccia cade anche dietro una svolta, e a terra, non al petto, così non prosegue verso chi si è fermato prima del segno. La svolta non salva nessuno: salvano fermarsi, rallentare, tornare. In ombra calcola dove sarebbe chi non si fosse fermato. `Reading` (`lane_reading.tres`) dice come legge chi corre: numeri misurati sul banco.
5. **L'arciere dell'angolo (`BarrageArcher`).** Una freccia sola: dove arriva chi tira dritto, o `HaltAhead` metri davanti a chi va più piano di `HaltSpeed`. `Spent` quando parte, `Struck` se colpisce. Prima, `Warn()` tira ai punti di `WarningsPath`, sul muro accanto alla grondaia. `RooftopsLevel` arma gli altri arcieri `FreeSeconds` (3,5 s) dopo quella freccia; subito, se ha colpito: il respiro è di chi si ferma.
6. **Scegliere una postazione.** `market_archers --sweep` prova il terreno intorno al mercato. Conviene in fondo alla corsia, di fronte a chi corre: così conta poco l'errore lungo la strada.
7. **Le guardie a terra (`MarketWatch`).** Un `RoofPursuit` con `KeepsToPath` e numeri suoi (`pursuit_market.tres`): partono dietro la bottega a 5,4 s, scavalcano il carretto a 8. Da `drain` si usa `BeginBehind`: addosso al giocatore dopo `DrainLeadSeconds`.
8. **L'asse degli inseguitori.** `BridgePath` è il punto del percorso dove manca l'asse, `BridgeGone` lo dice il livello quando l'asse cedevole crolla: si fermano `BridgeSeconds`, sollevano `Bridged` e il livello mostra `Visual/Market/WatchPlank`, senza collider. `LetGo()`: chi è sulla grondaia non si prende più; in fondo al percorso `AtTheEnd`, il grido.

### 26.23 Bastone e ratti in un livello (M2.20, CR-070)

Niente mesh di navigazione, niente percorsi, niente codice: tre nodi e un collegamento.

1. **Il combattimento (`MeleeRing`, `shared/level_kit/melee/`).** Un `Node3D` con `Def` = `ring.tres`, uno per scena, prima degli altri due. Dice chi si può colpire e chi attacca adesso (due al massimo) e tiene la traccia del giocatore, che trova da solo. Il livello può leggere `StaffBroke` e `Fell`, mettere `DamageScale` (difficoltà) e chiamare `Halt()` a tentativo finito.
2. **Il bastone (`StaffPickup.tscn`).** Si istanzia nella nicchia, con `RingPath` verso il `MeleeRing`. Si prende al tocco di E, senza fermare le gambe; suggerimento e segno nell'HUD vengono da soli. **Ripartendo da un punto di controllo dopo la nicchia** il livello chiama `player.TakeStaff(ring)`: la scena nuova nasce senza bastone.
3. **La tana (`RatNest.tscn`, `shared/level_kit/rats/`).** Si istanzia dove i ratti tornano, con `RingPath`, e un `Marker3D` figlio per ogni ratto (o `PlacesPath` verso il nodo che li contiene, o `Count` senza segnaposti). Dormono finché il giocatore è a 5 m e in vista; `Wake()` li sveglia tutti da qualunque distanza (una campanella). Al massimo 8 in tutto il Canale.
4. **La morte** arriva da `GameEvents.HealthChanged` a zero, come sui tetti: il livello chiama `LevelAttempt.Fail()`.

**Il balzo.** Il ratto sceglie dove balzare quando si raccoglie, poi non segue più: il punto in cui il giocatore sarà tra `LeadSeconds` (0,6 s) più una parte dal seme (`LeadSpread`, fino a 0,15 s), se continua com'è. Chi corre dritto tra due tane rischia; chi cambia direzione al preavviso no. Due tane ai lati del passaggio mordono, una sola alle spalle quasi mai.

**Come si muovono.** Dritti finché vedono il giocatore, altrimenti sulla sua traccia, quindi solo dove lui è già passato. Salgono un gradino fino a circa 0,3 m, non scendono dove manca il pavimento per più di 0,8 m, attraversano gli uomini (non tappano mai un cunicolo). A 14 m dalla tana, in linea d'aria, tornano a casa. Un ostacolo basso non li blocca se il giocatore può girargli intorno.

**Il giocatore.** `StaffArm` esiste solo con il bastone in mano: senza, il clic non viene letto e Spazio non scansa. Dove `JumpEnabled` è acceso Spazio salta e non scansa. Numeri in `staff.tres`, `rat.tres`, `ring.tres`; vantaggi dei mestieri in `trade_traits.tres` (`StaffRecoverScale`, `StepCostScale`, `ManBlowWeight`, `OpenBlowWeight`, `BiteScale`). Regole in `MeleeRules`. Dopo ogni cambio di numeri: `melee_rats --runs=100`.

**Gli uomini con la spada (`Swordsman.tscn`, `shared/level_kit/melee/`).** Si istanziano con `RingPath`. Vanno da soli verso il giocatore a 8 m e in vista, o con `Wake()`. `Waiting` li tiene fermi finché non sono colpiti (`Provoked`) o chiamati; `StandOff()` li richiama: abbassano la spada, ma un fendente già partito finisce. Il fendente va dove il giocatore era quando la spada si è alzata: rapido 0,5 s, caricato 0,9 s con la lama bianca, uno ogni tre. Un uomo è **scoperto** (D-63) da quando un suo fendente va a vuoto a quando rialza la spada, o se il colpo arriva da oltre 100° da dove guarda (`OpenBeyondDegrees`); basta che lo sia quando il colpo parte o quando arriva: lo Strangolatore vale allora 1,5 su 3 (`OpenBlowWeight`), ogni altro colpo 1. `BladeFell` dice se ha colpito, `MeleeRing.Fell` che è a terra (vivo). Non hanno i sensi della guardia di ronda: sanno dov'è il loro uomo. Numeri in `swordsman.tres`, banco `melee_men`. Un'altra veste sostituisce il nodo `Visual/Body`.

**Un nemico nuovo** implementa `IMeleeFoe` ed entra con `MeleeRing.Join`; se insegue, eredita da `MeleeFoe`.

### 26.24 Chi dorme in casa (M2.8, CR-003)

La serva (`House/Maid`, `shared/actors/Maid.tscn`) è un `Actor` con un `SleeperBrain`. Non è della ronda: niente allerta a livelli, niente compagni, niente gruppo `guards`.

1. **Quando c'è.** Finché il livello non chiama `BeginTheNight()` non sente nulla e non costa nulla: `PrologueLevel` lo fa entrando in casa, anche da un punto di controllo. Nella trappola `ScreamInTheTrap()` la mette seduta con il `!`; il grido è una riga dell'HUD (`TRAP_SCREAM_MAID`, dopo `MaidScreamAfter`), nessuna guardia lo sente.
2. **Il sonno.** Primo rumore: *agitata*, con il `?`; 20 s di silenzio e torna a dormire. Al secondo (terzo a *principiante*, `SleeperExtraNoises`), o se qualcuno passa a meno di 0,8 m dal corpo, si siede 2 s. Il `?` è sempre apparso da almeno il preavviso di D-06, anche se i rumori arrivano insieme.
3. **Sveglia.** Accende la candela (`stealth_light`, si porta dietro la luce: energia 2,4, raggio 4,3 m in `Maid.tscn`, più forte di quella dello studio; il petto del personaggio predefinito in piedi è in luce fino a 2,0 m dalla fiamma, accovacciato fino a 1,6), va al punto del rumore, guarda 4 s, torna **esattamente** sul posto e spegne: all'orecchio pochi centimetri contano. Un rumore nuovo mentre è in piedi è un punto nuovo. Da lì in poi ne basta uno per svegliarla.
4. **La vista.** Solo in piedi. Testa o petto in luce: grida, `GameEvents.AlarmRaised`, si riparte da `house`. Tutto il resto la fa voltare una volta.
5. **Spostare il letto.** `House/MaidBed` e `House/Maid` insieme, e il pagliericcio nella scena visiva. Poi `sleeper_bed_hears`: 30 cm più a nord il muro copre tutto.
6. **Un altro dormiente.** Una copia di `sleeper.tres` con i suoi profili. I numeri del sonno sono in `SleepProfile`, le formule in `SleepRules`. `HearingScale` in `SenseProfile` moltiplica il raggio del rumore solo per quelle orecchie.
7. **L'aspetto.** `maid_visual.tscn` ha tre figure, `Lying`, `Sitting`, `Standing`: `SleeperBody` ne mostra una e sposta occhi, orecchie e segno.
8. **Come si nota (M2.22).** Tutto solo per il giocatore, nessun numero di gioco cambia.
   - *Il respiro.* `SleeperBody` alza e abbassa `Lying/Blanket` in 4 s e annuncia ogni respiro con `Breathed`; da agitata trattiene il fiato e la coperta si ferma: il silenzio è l'allarme. `MaidSounds` (`levels/prologue/`, nodo `MaidSounds`) traduce gli eventi in suoni della banca (`maid_breath`, `maid_turns`, `maid_candle`, `maid_scream`) con `SoundBoard.Cue` e `Hush`. Il volume segue la distanza dal letto e i muri con la regola dei rumori, letta e mai emessa: nessuna guardia lo sente.
   - *La luce.* `HearthGlow` in `prologue_visual.tscn` illumina solo il livello di rendering 2 (lei, pagliericcio, cuscino) e non sta in `stealth_light`: il sensore non la conosce. Chi aggiunge una figura o un letto da illuminare gli dà `layers = 3`.
   - *La scritta.* `HOUSE_BREATHING` entrando nella prima stanza, una volta per partita: non si ripete ripartendo da `house`, torna quando la serratura cede in una partita nuova.
   - *Le immagini.* `maid_is_seen` con una finestra salva fotogrammi interi dalla porta e dal primo gradino nelle quattro rotazioni: la leggibilità si giudica su quelli, mai su un ritaglio.

### 26.25 Il Canale dell'Abbazia (M2.16, CR-065, revisione 4, D-66)

La scena è `levels/prologue/canal.tscn` (gioco) con `canal_visual.tscn` (resa, nodo `Visual`) e lo script `CanalLevel.cs`. È un labirinto ad angoli retti, tratti di 6 m larghi 2; coordinate di Harrowmere, pavimento a quota −4. Pianta e ragioni: `docs/tasks/M2.16/REVISIONI.md`, revisione 4.

| Nodo | Che cos'è |
|---|---|
| `World` | Un solo suolo e un muro per ogni lato del contorno (`Wall<tratto><n>`), alto 2,2 m, spesso 0,5: prismi che si toccano a bisettrice. `Step` è il gradino asciutto e buio da cui si osserva il branco |
| `Way` · `LoopWay` | La strada giusta, angolo per angolo, nel verso dell'acqua · il giro del branco |
| `Water` | `SurfaceZone` `Water`: tutto, salvo il cunicolo asciutto, la nicchia e il gradino |
| `Moonlight` | Un faretto per tratto, ciechi compresi, contato dal sensore di luce |
| `Threads/*` · `Floods/*` | Ogni filo libera l'ondata **con lo stesso nome**. `Pack`: dal pozzo fino all'anello `Crossed`. `Den`: da (−73; 11) alla diga |
| `Rings/*` | I sette anelli della pianta: `Drowned` (A), `PackEast` (B), `PackWest` (C), `Crossed` (D), `Trap` (E), `Beyond` (F), `Dam` (G) |
| `Crash` · `PackBehind` | La grata che cade (`CrashTrigger`) · da dove arriva il branco, se il giocatore non lo vede |
| `Rats/NestPack` · `Rats/NestDen` | Tre in giro, cinque nella tana |
| `Pursuit` | I due della ronda, `pursuit_canal.tres` |
| `Dam`, `Spillway1`, `Spillway2`, `TensionLine` | Marcatori per M2.19 (D-62); `DamLock` è la serratura provvisoria |
| `Sections/*` | `canal` (pozzo), `chase` (prima della grata), `basin` (il bastone), `sluice` (la diga) |

**Che cosa si vede (revisione 2).** Sotto `Visual/Stretches` ogni tratto e ogni nodo ha il suo gruppo: pavimento (`Floor`), acqua (`Water`), lo specchio dell'ondata (`Flood`), zoccoli e le cose che ci stanno dentro.

- **Solo dove si è.** `StretchReveal` legge dal `Floor` in quale gruppo sta il giocatore. In un tratto si vedono lui e i suoi capi; a un nodo tutti i tratti che lo toccano. Gli altri sfumano in 0,4 s. `Joints` dice quali nodi stanno ai capi di ogni tratto. Luci e collider non cambiano.
- **Il buio oltre la bocca.** A un angolo o a un bivio ogni imbocco mostra solo i primi 3 m, poi è nero, cieco o giusto che sia: `StretchReveal.Veil` è un foglio sull'intera vista (`dark_beyond.gdshader`) che legge la profondità e annerisce ciò che sta oltre `MouthMetres` + `MouthFade` dal bordo dello snodo. I ciechi finiscono con un gomito di 2 m: il fondo si scopre solo svoltando.
- **Muri alti sul lato lontano.** Ogni muro ha uno zoccolo di 0,3 m e una faccia `…Face` di 2,2 m, un `QuadMesh` a una sola faccia: girato verso la camera si vede, di spalle no. Una faccia che finirebbe comunque davanti al giocatore sfuma finché ci sta. I corsi di pietra li disegna `stone_courses.gdshader`.
- **L'acqua dice la strada.** `running_water.gdshader`: strisce chiare che scorrono verso `flow`, un vettore in pianta scritto su ogni specchio d'acqua. **Scorre sulla strada giusta, è ferma nei rami ciechi** (velo opaco, niente strisce): è l'unico indizio, e nel gioco non è mai spiegato. Lo controlla `canal_water`.
- **In prima persona** si vede tutto; `Visual/High` rimette la volta e la diga alta (un `RoofReveal` grande quanto la scena).

Chi aggiunge un muro lo mette in `World` e, nel gruppo del suo tratto, come zoccolo e come faccia. Prove: `canal_shows_only_here` e `canal_man_is_seen`; quest'ultimo, con `--slow` e `--write-movie`, mostra ogni luogo nelle quattro rotazioni, un secondo ciascuna.

**I componenti.**

1. **I ratti (`rat_pack.tres`, `rat_den.tres`, regole pure in `RatRules`).** Il branco cammina in fila sul giro (`RoundPath`, `RoundSpeed`, `Spacing`) e annusa a ogni angolo (`SniffSeconds`).
   - *Che cosa notano.* Un rumore che li raggiunge, smorzato dai muri (`HearScale`); chi è in luce entro 4 m davanti a loro; chi hanno a contatto. Se ne accorge uno, se ne accorge la tana: `RatNest.Notice()`.
   - *Come arrivano.* Fermi e zitti tutti insieme per `HushSeconds` (0,5 s, evento `WentStill`), poi lo squittio (`Shrieked`) e la corsa.
   - *Come si perdono.* Due angoli da quando l'hanno visto l'ultima volta (`LostCorners`) e 2 s senza vederlo né sentirlo (`LostSeconds`). Vanno all'ultimo punto noto, frugano per `SearchSeconds`, poi tornano al giro o a dormire.
   - *Quanto pesano.* In tre entro `SwarmMetres` gli tolgono un quarto del passo (`IMeleeTarget.Hamper`). Una bastonata prende solo il più vicino; gli altri nell'arco arretrano (`IMeleeFoe.Flinch`).
   - *Nell'acqua che sale nuotano* (`Rat.Swims`, `FloodWave.Rises`): più lenti e più lenti a saltare. È ciò che rende possibile attirarli e reggere all'anello.
   - *Davanti al bastone* il branco esita (`Staff…Scale`) e viene uno alla volta (`StaffAttackers`); la tana no.

   Il branco è affamato e fa la corsa; la tana è numerosa e punisce chi la affronta in campo aperto. Ogni numero sta **solo** nel suo `.tres`; questa tabella li mette a confronto:

   | Campo | Branco, `rat_pack.tres` | Tana, `rat_den.tres` |
   |---|---|---|
   | `BiteDamage` | 26 | 20 |
   | `RunSpeed` · `HearScale` | 4,9 m/s · 1,3 | 4,8 m/s · 1 |
   | `WarnSeconds` · `LeapSeconds` · `PauseSeconds` | 0,3 · 0,15 · 0,7 s | 0,28 · 0,15 · 0,7 s |
   | `BiteMetres` · `FlinchSeconds` | 0,58 m · 0,5 s | 0,58 m · 0,35 s |
   | `SwimSpeedScale` · `SwimWarnScale` | 0,7 · 1,4 | 0,7 · 3 |
   | `StaffWarnScale` · `StaffPauseScale` · `StaffAttackers` | 2 · 1,8 · 1 | 1 · 1 · 0 (nessun limite) |

   Il combattimento del Canale è `ring_canal.tres`: `MostAttackers` 5, cioè tutti quelli che ci sono.
   - *Che cosa si sente (`RatSounds`).* Zampe e squittii bassi da due tratti di distanza, più forti quando si avvicinano (`SoundBoard.Cue` con il volume calcolato alla partenza: nessun suono 3D); quando si accorgono di qualcosa il suono si ferma di colpo (`Hush`). È solo per l'orecchio di chi gioca.
   - `rat.tres`, del cortile di prova, ha `HearScale` e `LostCorners` a 0: quei ratti dormono finché non ci si avvicina, come in M2.20.
2. **Filo teso (`TripWire`).** `Rang` una volta sola, per chi lo passa e non è in furtivo; `Pull()` lo fa scattare per mano d'altri. Al giro `ThreadOnRound` (3) del branco, se nessuno l'ha toccato, l'ultimo ratto fa scattare quello dell'anello e annega; gli altri scappano dall'acqua lungo `Flight` e poi tornano. `StretchReveal.Glimpse` mostra da lontano quei tratti e `CameraRig.Aside` sposta un poco lo sguardo. Quello della tana sveglia i cinque ratti: è la trappola.
3. **Ondata (`FloodWave`).** Dopo la campanella `SilentSeconds` di silenzio e `RumbleSeconds` di rombo, con l'acqua che sale poco dappertutto. Poi il **fronte** scende lungo `WayPath` a `FrontSpeed` (14 m/s): in ogni punto la piena dura `SurgeSeconds` da quando il fronte ci arriva.
   - *Dove corre.* Nei riquadri sotto `ExtentPath`. Chi è più in alto di loro (il gradino) è all'asciutto.
   - *Chi prende.* `Takes(punto)` dice se lì ora l'acqua porta via. Chi non si tiene solleva `Took`: il livello lo fa andare con l'acqua per 1,6 s, stringe la vista (`CameraRig.CloseIn`) e il tentativo è perso. I ratti presi muoiono.
   - *Come si vede.* `flood.gdshader` calcola l'altezza in ogni punto con la stessa regola del gioco (`CanalRules.Height`): chi cambia l'una cambi anche l'altra.
4. **Anello (`HoldRing`).** Risponde solo da una campanella a quando l'acqua è passata (revisione 3). Sott'acqua si spendono `BreathPerSecond` (20) di fiato al secondo (`PlayerController.Drain`); finito il fiato la mano si apre (`LetSlip`). I ratti mordono anche chi si tiene.
   Prendere il bastone ridà il fiato fino a `StaffBreath` (0,8): chi arriva dalla corsa è senza.
5. **La grata (`CrashTrigger`).** `Fell` una volta sola. Il branco arriva da dietro e la ronda dopo 75 s, × `DescentDelayScale`; ogni filo la avvicina di `HurrySeconds` (25). Se del branco non resta nessuno, la ronda gli è addosso dopo `WatchInsteadSeconds` (6).
6. **I suoni.** `canal_sounds.tres`; `SoundBoard.Cue(chiave)` per ciò che accade solo qui: campanella, ondata, schianto, grido.
7. **La fine degli inseguitori.** Se arrivano alla diga e lui è nascosto altrove, gridano e dopo `ShutInSeconds` il tentativo è perso.

### 26.26 Suoni, pose e sguardi dei tetti (M2.25, CR-069, CR-072)

Tutto qui è **presentazione**: il gioco non legge niente di quello che segue, e le partite restano identiche.

- **I suoni.** `rooftops.tscn` ha un `SoundBoard` (`Audio`) con la banca `rooftops_sounds.tres`, e `RoofSounds`, che ascolta gli eventi che esistono già: `ArcherPost.Drawn`, `ArrowPool.Loosed` ed `Ended`, `BreakablePlank.Stepped` e `Broke`, `RoofPursuit.SetOut` e `AtTheEnd`, `SlideDescent`, `FallZone.Fallen`, `HealthChanged`, l'urto dell'atterraggio. `CueAt(chiave, punto)` suona da dove succede.
- **Mai `AudioStreamPlayer3D`.** Riscrive i volumi a ogni passo di fisica, e con fotogrammi brevissimi il motore libera i vecchi mentre il thread audio li legge: il programma cade. `Positional` dice al `SoundBoard` di calcolare la distanza alla partenza; il volume si scrive solo a suono fermo. Lo vieta `Nobody_uses_a_placed_audio_player`.
- **Piombo e tegole.** Per il gioco sono una superficie sola (`Tiles`). `StepsAs("step_lead")` dà il passo del piombo finché la pendenza non lo prende (`PlayerController.Sliding`).
- **Due generatori nuovi**, `Whoosh` (21) e `Clatter` (22). I numeri sono scritti nelle banche: chi ne aggiunge uno prende il prossimo libero.
- **Le pose.** `BodyPoses`, in `Player.tscn`, piega le parti del manichino **dentro** `Visual` (`Trunk`, `ArmLeft`, `LegLeft`…): slancio, braccia larghe, atterraggio, scivolata. Non ruotare mai `Visual`: il suo asse mette al loro posto i punti del corpo che le guardie guardano. Braccia e gambe si vedono solo in posa; da fermo e al passo la figura è quella di prima. Attive solo dove si salta (`JumpEnabled`).
- **Le tegole che rotolano.** `LooseTiles`, nella scena visiva: una appena la pendenza lo prende, poi una ogni `Every` secondi.
- **Lo sguardo.** `LanternBearer.LooksAt` gira solo `Look` (corpo e lanterna disegnati). La luce che conta e gli occhi restano sul corpo che corre, dov'erano: girarli cambierebbe chi vede chi. La posa di chi cerca (`LooksAround`) si prende solo da fermi.
- **La sagoma attraverso i muri** ora ignora ciò che è a meno di 0,6 m davanti al corpo (`own_depth`): un braccio davanti al petto non è un muro.

Prove: `roofs_are_heard`, `roofs_danger_is_heard`, `roofs_body_reads`, `roofs_watch_looks_at_him`. Con `--write-movie` Godot scrive accanto ai fotogrammi un `f.wav` con l'audio vero, anche senza scheda audio: si può misurare che non sia muto.

### 26.27 La riva e la cella (M2.21, CR-065, CR-070)

L'ultima scena del prologo. Si arriva dalla diga con `RiversideLevel.ReachedFrom(attempt, dissolvenza)`, che azzera le morti sulla riva; si esce solo arrendendosi.

1. **Il tempo.** `RiversideLevel` misura quanta strada è stata fatta lungo `Way`: dopo `SilentAfterMetres` chiama i tre silenziosi, dopo `WatchAfterMetres` o `WatchAfterSeconds` la ronda, con il grido. Le regole pure sono in `RiverRules`.
2. **I due gruppi.** `RiversideMen` li crea come `Swordsman` dello stesso `MeleeRing`: non più di due colpiscono insieme. I silenziosi (`riverside_silent.tres`) restano fermi `PauseSeconds`, poi inseguono. La ronda corre ai `GuardSpots` e aspetta (`Waiting`): se uno è colpito, si svegliano tutti e cinque e la resa non è più possibile.
3. **La resa.** Il `PickupItem` `Yield` è attivo solo nel cerchio, solo con la ronda al posto e solo se nessuno di loro è stato colpito (`RiverRules.MayYield`). Finché si tiene premuto, i silenziosi più vicini di `WitnessMetres` alla pietra si fermano; un colpo già partito finisce.
4. **Nessun suggerimento.** La riva toglie anche quello del bastone. Dopo `InsistAfterDeaths` morti il sergente dice dove andare.
5. **La cella.** `CellLevel` è la fine del prologo: `Attempt.End()` cancella il salvataggio, poi «Capitolo primo» e il menu.
6. **Per provarla.** `riverside_is_closed`, `riverside_yield`, `riverside_two_groups`, `drain_to_cell` (dal chiusino al menu in una partita). Il banco: `riverside_playability` e `riverside_no_victory`, giudicati da 50 semi (`--runs`, `--trade=`, `--bank-seed-base=`). `riverside_pictures` con una finestra salva i fotogrammi interi dei tre momenti.

Nei test il giocatore deve **camminare** fino alla riva: i silenziosi che non lo vedono seguono la sua traccia, e chi è teletrasportato non ne lascia.

## 27. Diagnosi dei problemi

### 27.1 Errori frequenti

| Sintomo | Causa probabile | Rimedio |
|---|---|---|
| *.NET Sdk not found. The required version is '10.0.x'* | Manca il .NET SDK 10 | Installare l'SDK (non solo il runtime) da dotnet.microsoft.com, riavviare Godot |
| *Failed to create an autoload, script … is not compiling* | Il C# non è compilato o non compila | Martello; leggere il pannello MSBuild; se l'errore era all'apertura dell'editor e la compilazione ora riesce, riavviare l'editor |
| Il gioco parte ma resta fermo sulla prima schermata | Stesso caso: script non collegati | Come sopra |
| `NullReferenceException` in `_Ready` | `GetNode` con un percorso sbagliato, o un `NodePath` esportato vuoto | Controllare il nome del nodo e, per i `%`, che sia marcato *unique name* |
| A schermo compare `HINT_SOMETHING` invece del testo | Chiave mancante nel CSV, o CSV non reimportato | Aggiungere la riga; selezionare il CSV nel FileSystem e premere *Reimport* |
| Ho cambiato un valore nel codice ma in gioco non cambia | La scena ha un valore salvato dall'Inspector | Cambiarlo nell'Inspector o cliccare la freccia "ripristina" accanto alla proprietà |
| Un'`Area3D` non rileva nulla | Layer e maschera non combaciano, o manca la `CollisionShape3D` | Tabella del §7.2 e dell'Architettura §8 |
| La guardia va in linea retta contro i muri | Mesh di navigazione assente o non calcolata | Controllare che i muri siano figli di `World` e siano `StaticBody3D` |

### 27.2 Strumenti

- **Output e Debugger**: ogni errore a runtime ha uno stack; cliccandolo si apre il file alla riga giusta.
- **`GD.Print($"sospetto {Suspicion}")`**: stampa nel pannello Output. Utile, ma da togliere prima del commit.
- **Pannello di debug, F3** (CR-020, solo nelle build di debug, quindi anche avviando dall'editor). Nel mondo disegna, per ogni guardia: il cono focale (lungo), l'arco della periferia (largo e corto) e il cerchio della presenza per la postura attuale, colorati per stato (bianco ronda, giallo indagine, arancio perlustrazione, rosso allarme); i nascondigli (croci viola); la linea verso il punto che sta guardando durante uno sguardo. Sul personaggio: i sette punti del corpo come crocette (bianche se nascoste, grigie se viste ma scure, gialle se illuminate, rosse se illuminate e nel cono focale) e ogni raggio di luce testato dal sensore. A schermo: seme della partita, campana, andatura, esposizione, salienza di ogni parte con `F` (focale) o `p` (periferia), e per ogni guardia stato, fase dello sguardo, sospetto, verdetto della vista, distanza e numero di occhiate. Sopra ogni guardia stanno il livello d'allerta e l'inquietudine; nella riga della guardia tempo + eventi, livello forzato, cono e preavviso effettivi; colore viola in caccia. In alto a destra difficoltà e avanzamento: a pannello acceso **F4** cicla la difficoltà (*principiante*, *normale*, *difficile*) e **F5** l'avanzamento (0, 0,5, 1); i nuovi valori valgono dal tentativo successivo, quello in corso non cambia.
- **Albero remoto** (§10.3): valori dal vivo di qualsiasi nodo del gioco in esecuzione.
- **Menu Debug dell'editor**: *Forme di collisione visibili* mostra le capsule e i box fisici; *Navigazione visibile* mostra la mesh di navigazione. Entrambi si attivano prima di premere F5.
- **Profiler** (Debugger → Profiler): tempo speso per funzione e per frame.
- **Debugger C# con breakpoint**: in Editor → Impostazioni editor → Dotnet → Editor si sceglie l'IDE esterno (Visual Studio, Visual Studio Code con l'estensione C# Dev Kit, JetBrains Rider). Dall'IDE ci si collega al gioco avviato per fermarsi sui breakpoint. L'editor espone un *debug adapter* sulla porta 6006, che compare nel pannello Output all'avvio.

---

## 28. Flusso di lavoro con git

### 28.1 Branch

Dal 28 novembre 2026 i branch seguono **milestone, task e passi** del [Piano](../PLAN.md); i subagenti del Team Leader lavorano ciascuno nel suo worktree git (scelte del committente).

```
main ← develop ← feature/<nome> ← milestone/m<n>-<nome> ← task/m<n>.<k>-<nome> ← sub/m<n>.<k>/<agente>-<p>
```

| Branch | Uso | Chi ci scrive | Chi fa il merge |
|---|---|---|---|
| `main` | Versioni stabili, una per release, con tag `v0.0.1`, `v0.1.0`… | — | committente |
| `develop` | Integrazione del lavoro accettato | — | committente |
| `feature/<nome>` | Una funzione pubblicata, sopra le milestone (es. `feature/prologue`) | — | committente |
| `milestone/m<n>-<nome>` | Una milestone (es. `milestone/m1-fondamenta-modulari`): raccoglie i task completi | committente e PM | committente, a milestone completa |
| `task/m<n>.<k>-<nome>` | Un task: nasce dalla punta della milestone con l'ordine di lavoro, poi riceve i merge dei passi | il PM (creazione e ordine), il Team Leader (merge dei passi e push, D-29) | il PM, quando tutti i passi sono uniti e il task integrato è verde |
| `sub/m<n>.<k>/<agente>-<p>` | Un passo dell'ordine, eseguito da un subagente nel suo worktree; contiene il briefing del passo | il subagente, che ne fa il push | il Team Leader, dopo la verifica di `qualita` (`merge --no-ff`) |
| `sub/m<n>.<k>/team-leader` | Il rapporto del Team Leader | il Team Leader | il Team Leader, per ultimo |
| `fix/<id>-<nome>` | Una voce isolata del backlog, fuori da una milestone | — | committente |

**Worktree.** Un worktree è una seconda cartella di lavoro dello stesso repository, con il suo branch: due subagenti possono cambiare file e compilare nello stesso momento senza pestarsi i piedi. Claude Code li crea sotto `.claude/worktrees/` (esclusa da git) partendo dalla punta che il Team Leader ha in mano (`worktree.baseRef: "head"` in `.claude/settings.json`). Ogni worktree è una copia nuova: la prima volta Godot reimporta il progetto. Si elencano con `git worktree list` e si rimuovono con `git worktree remove <cartella>` quando il loro branch è unito.

**Catena dei merge (D-29, 8 dicembre 2026).** Il Team Leader aggiorna il task con `git pull --ff-only`, vi unisce i `sub/…` verificati con `git merge --no-ff` e ne fa il push; il PM unisce il task nella milestone; `develop` lo scrive solo il committente, che unisce anche le milestone nelle feature e i rilasci su `main`.

I branch `feature/iterazione-1` e `-2` restano come storia di M0; `feature/iterazione-3` è diventato `milestone/m1-fondamenta-modulari`.

### 28.2 Che cosa versionare

| Sì | No |
|---|---|
| `.tscn`, `.tres`, `.cs`, `.gdshader` | `.godot/` (cache e build) |
| File `.uid` e `.import` | `*.csproj.user`, cartelle dell'IDE (`.vs/`, `.idea/`) |
| `project.godot`, `.csproj`, `.sln` | Esportazioni del gioco |
| `localization/*.csv` e `*.translation` | |
| Asset sorgente (font, texture, modelli) | |

Il `.gitignore` del progetto esclude `.godot/` e `/android/`; quello alla radice esclude il rapporto `verify-report/`, la build dei test e le cartelle degli IDE.

### 28.3 Prima di ogni commit

1. Lancia la verifica completa (§29): deve finire con **VERIFY: GREEN**.
2. Avvia il gioco e prova almeno il percorso che hai toccato.
3. Aggiorna `CHANGELOG.md` nella sezione `[Unreleased]`.
4. Se la modifica chiude una voce del backlog, aggiornane lo stato in `docs/BACKLOG.md`.
5. Messaggio nel formato *Conventional Commits*, come già fai: `feat: …`, `fix: …`, `docs: …`, `refactor: …`, con l'Id della voce: `fix(FIX-001): il giocatore non attraversa più le guardie`.


### 28.4 Stile dei sorgenti

Rientro di 4 spazi, fine riga LF, UTF-8: lo dicono il `.editorconfig` alla radice (letto da Visual Studio, Rider, VS Code) e il `.gitattributes`. L'editor di script di Godot **non** legge `.editorconfig` e di suo rientra con tabulazioni, riscrivendo l'intero file al salvataggio: in Godot imposta Editor → Impostazioni editor → Editor di testo → Comportamento → Indentazione su *Spaces*, 4, e apri il C# nell'IDE esterno (Dotnet → Editor → External Editor). Il test `Sources_are_indented_with_spaces` fa fallire la verifica se un `.cs` contiene rientri a tabulazione.
---

## 29. Verifica automatica

Dall'iterazione 1 ogni modifica passa da una verifica automatica in quattro passi. Un solo comando dalla radice del repository:

```powershell
powershell -ExecutionPolicy Bypass -File tools\verify.ps1
```

(su Linux `tools/verify.sh`; il percorso di Godot si passa con `-Godot` o con la variabile `GODOT`; serve l'eseguibile *console* di Godot, che scrive nel terminale). Il risultato finale è **VERIFY: GREEN** o **VERIFY: RED**; log e rapporti finiscono in `verify-report/`.

| Passo | Che cosa fa | Fallisce se |
|---|---|---|
| 1. Build | Compila il gioco con gli avvisi trattati come errori | C'è un errore o anche un solo avviso |
| 2. Test unitari | `tests/ThePaleStitch.Tests`, 292 casi | Un caso fallisce |
| 3. Importazione | Fa importare a Godot i file nuovi (testi, script) | — |
| 4. Scenari di gioco | Avvia il gioco senza finestra ed esegue gli scenari | Un controllo fallisce, oppure nel log compare un errore o un avviso del motore (con la sola eccezione dell'avviso di Jolt, sotto) |

**L'eccezione per l'avviso di Jolt (ordine M1.6, revisione 3).** Sotto `--headless --fixed-fps`, ogni tanto e senza legame con uno scenario preciso, il motore fisico scrive `WARNING: Jolt Physics job system exceeded the maximum number of jobs. This should not happen. Please report this. Waiting for jobs to become available...` (`jolt_job_system.cpp`). È un difetto noto di Godot (issue #110724): il motore aspetta che si liberi un job e prosegue, e le partite non cambiano (le partite di riferimento restano identiche seme per seme anche nelle sessioni in cui compare). Prima dell'eccezione rendeva il `verify` rosso a caso, circa una volta su tre.

- **Che cosa tollera.** Solo le righe che cominciano con quel testo esatto (`^WARNING: Jolt Physics job system exceeded the maximum number of jobs`), in `tools/verify.ps1` e in `tools/verify.sh`. Ogni altra riga `ERROR`, `WARNING` o `SCRIPT ERROR`, anche di Jolt, fa ancora fallire il `verify`.
- **Come si vede.** Non è nascosta: il `verify` conta le righe tollerate e le stampa (`Known engine warning tolerated (Godot #110724, Jolt job pool): N`), e i rapporti dei subagenti riportano il conteggio di ogni esecuzione.
- **Perché si tollera.** Non è un difetto del gioco e non si corregge dal progetto senza toccare il motore o le impostazioni della fisica; i controlli degli scenari, che sono la prova, restano tutti attivi.
- **Quando si toglie.** Quando una versione di Godot corregge #110724: si aggiorna Godot, si toglie l'eccezione dai due script e si controlla con qualche `verify` che l'avviso non compaia più. Finché c'è, le sessioni lunghe si lanciano una alla volta, mai due Godot insieme, perché la concorrenza lo rende più frequente.

**Controllo rapido (`-Quick`, D-37).** Lo stesso script esegue il controllo rapido di `CLAUDE.md` §5.1, quello di ogni passo intermedio; il `verify` completo resta uno per task, sul task integrato.

```powershell
powershell -ExecutionPolicy Bypass -File tools\verify.ps1 -Quick                                   # solo le partite di riferimento
powershell -ExecutionPolicy Bypass -File tools\verify.ps1 -Quick -Scenarios scene_reload_survives_gc,group_yard_loads
```

```bash
GODOT=godot bash tools/verify.sh --quick --scenarios=scene_reload_survives_gc,group_yard_loads
```

| Passo | Che cosa fa nel controllo rapido |
|---|---|
| 1–3 | Identici al `verify` completo: build con avvisi come errori, test unitari, importazione (serve a un worktree nuovo) |
| 4 | Solo le **partite di riferimento** (`playability_reference`, `playability_careless`, `group_playability`: 10 semi per percorso, seme per seme) e gli scenari passati con `-Scenarios`/`--scenarios`; stesso controllo delle righe `ERROR`/`WARNING`, con la stessa eccezione di Jolt |

L'elenco delle partite di riferimento sta in un solo punto per script (`$GoldenScenarios` in `verify.ps1`, `GOLDEN_SCENARIOS` in `verify.sh`) ed è identico nei due. Gli scenari lunghi d'attesa (`playability_dawdling`, `playability_by_difficulty`, `alert_*`, `load_twelve_actors`…) restano fuori per costruzione: girano solo nel `verify` completo o per nome, quando l'ordine li chiede. L'esito finale è `QUICK: GREEN` o `QUICK: RED` (`VERIFY: …` senza `-Quick`); entrambi i modi stampano la durata (`Duration: …`), da riportare nei briefing. `-Scenarios` senza `-Quick` è un errore: il `verify` completo gira già tutti gli scenari.

**Banco in due tempi (`-Runs`, D-37).** `-Runs N` (`--runs=N` in `verify.sh`) passa `--runs=N` al runner, nei due modi: il banco gira prima a 30 semi e si estende a 50 (che comprendono i primi 30) solo nella zona grigia di `CLAUDE.md` §5.3. Per la sola misura del banco, fuori dal `verify`:

```
godot … -- --scenario=playability_reference,playability_careless --runs=30
godot … -- --scenario=playability_reference,playability_careless --runs=50
```

**In una sessione cloud di Claude** (Linux, ambiente nuovo a ogni sessione) gli strumenti non ci sono: li installa un solo comando, che si può rilanciare senza danni.

```
bash tools/setup-cloud.sh            # .NET SDK 10 da Ubuntu, Godot 4.7.2 .NET da GitHub
bash tools/setup-cloud.sh --verify   # come sopra, poi la verifica completa
```

Nel cloud nuget.org e i server di Microsoft sono bloccati: lo script prende .NET dall'archivio di Ubuntu e usa come unica sorgente NuGet i pacchetti di Godot contenuti nello zip ufficiale. Da zero richiede circa 25 secondi, la verifica completa circa 35. Non serve sul PC Windows, dove gli strumenti sono già installati.

### 29.1 Test unitari

Coprono il codice **puro**, senza Godot: le cartelle `shared/rules/` e `shared/level_kit/rules/` e i file `shared/core/PhysicsLayers.cs` e `shared/core/Checkpoints.cs` vengono compilati direttamente nel progetto di test. In più, i test leggono i file di testo del progetto e controllano che siano coerenti con il codice:

| Classe | Che cosa garantisce |
|---|---|
| `StealthRulesTests` | Mascheramento, muri, sospetto all'udito; l'esempio numerico del §21.3 |
| `CharacterRulesTests` | La tabella del bilanciamento del §17.2 |
| `ProjectConfigTests` | Nomi dei layer, azioni di input, layer e maschere nelle scene, interpolazione fisica attiva |
| `LocalizationTests` | CSV completo, chiavi uniche, segnaposto coerenti, nessuna chiave usata nel codice e mancante nel CSV |
| `LevelAttemptContractTests` | M2.4, A3: `PrologueLevel` e `GroupYard` non chiamano `RunSeed.Begin`, `NoiseBus.Reset`, `BakeNavigationMesh`, `Restart` né `AlarmRaised`; nel kit e nei livelli solo `LevelAttempt` chiama `RunSeed.Begin`; nelle loro scene `Attempt` è il primo figlio della radice |
| `LevelKitModuleTests`, `MerchantHouseGridTests` | M2.4, A7: misure dei moduli (definizione, scena, §4.3); la casa del mercante sulla griglia di D-24 e dentro il blocco di prima |
| `HarrowmereMapTests` | M2.7, A7: case, muri e arredi di `World/` (trasformazione del corpo e della `Shape`, misura della scatola), torce e luna (posizione e luce) uguali in `thepalestitch_prologue.tscn` e `rooftops.tscn`, mesh e fiamme uguali nelle due scene visive; la casa del mercante sui tetti è un blocco con l'ingombro dei moduli (17…27 · 0…7 · −16…−8). Due test provano che una casa spostata, ridimensionata o mancante e una torcia spostata vengono riconosciute |

Si eseguono da soli con `dotnet run --project tests/ThePaleStitch.Tests`, eventualmente con un filtro (`-- Hearing`). Il progetto usa un esecutore minimo con la stessa sintassi di xUnit (`[Fact]`, `[Theory]`, `Assert`), perché l'ambiente di sviluppo di Claude non può scaricare pacchetti NuGet. Passare a xUnit vero, con la CI, significa cancellare la cartella `Framework/` e aggiungere tre pacchetti.

Per aggiungere un test: un metodo `public void` con `[Fact]` in una classe della cartella `Tests/`.

### 29.2 Scenari di gioco

Gli scenari stanno in `dev/Scenarios.cs` e girano con `dev/ScenarioRunner.tscn`:

```
godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- [--scenario=nome] [--report=cartella]
```

`--headless` non apre finestre; `--fixed-fps 144` fa scorrere il tempo simulato alla massima velocità possibile, con 144 frame disegnati per ogni 60 passi fisici, come su un monitor veloce. Ogni scenario carica una scena vera, simula input e tempo, e registra controlli con `c.Check(nome, condizione, dettaglio)`.

| Scenario | Copre | Che cosa verifica |
|---|---|---|
| `scenes_load` | — | Ogni scena principale si carica |
| `prologue_reachability` | CR-021 | L'area calpestabile del prologo è quella progettata (circa 382 m²) e nessun punto dietro le case è raggiungibile. Produce l'immagine `prologue_reachability.png` |
| `player_cannot_cross_guard` | FIX-001 | Camminando contro la guardia i corpi non si sovrappongono |
| `guard_hears_walking_from_behind` | — | Avvicinarsi camminando alle spalle della guardia porta all'allarme |
| `lock_hint_survives_bell` | FIX-004 | Le istruzioni della serratura tornano dopo la notifica della campana |
| `hint_keys_are_bound_keys` | FIX-009 | I suggerimenti mostrano i tasti reali, nessun segnaposto rimasto |
| `sneak_is_a_toggle` | CR-022, FIX-005 | Interruttore del furtivo, corsa tenuta, andatura ripristinata dopo la serratura, visibilità neutra |
| `caught_then_quit_stays_in_menu` | FIX-014 | Dopo la cattura, uscire al menu non fa ricomparire il livello |
| `debug_overlay_toggles` | CR-020, D-22 | F3 accende e spegne il pannello; a pannello acceso F4 cicla la difficoltà e F5 l'avanzamento, effettivi dal tentativo successivo (il tentativo in corso non cambia); a pannello spento F4 non fa nulla |
| `scene_requests_are_not_lost` | FIX-008 | Due cambi scena ravvicinati portano al secondo |
| `motion_is_smooth_at_144hz` | FIX-002 | Movimento a schermo uniforme con l'interpolazione |
| `standing_beside_guard_is_caught` | CR-024 | Il caso del playtest: in piedi accanto alla guardia, nella sua luce → allarme dopo il preavviso |
| `standing_behind_crate_is_caught` | CR-024 | In piedi dietro le casse a portata di mano → allarme |
| `crouched_behind_crate_survives` | CR-024 | Accovacciato nello stesso punto → nessun allarme in 30 s, pur con gli sguardi |
| `lit_torso_in_cone_is_instant_alarm` | CR-023, D-05 | Busto illuminato a 7 m nel cono → allarme immediato |
| `lit_shoulder_is_strong_suspicion` | CR-023, D-05 | Solo una spalla illuminata → forte sospetto, niente allarme, la guardia fissa il punto |
| `far_glimpse_lengthens_the_round` | CR-024, CR-026 | Intravisto a 16 m → indagine, poi perlustrazione dei nascondigli, poi ritorno alla ronda |
| `glances_are_warned_and_seeded` | D-06, D-10 | Ogni sguardo ha il preavviso effettivo (`Gaze.ReactionTime`: 0,78 s nel prologo a *normale*); stesso seme, stessi sguardi |
| `search_points_are_reachable` | D-08 | Ogni nascondiglio è su terreno calpestabile |
| `archetypes_are_valid` | CR-031, D-17, D-22 | Ogni archetipo e ogni profilo di difficoltà (`shared/core/difficulty/`, uno per grado) supera la sua validazione; il gioco parte a *normale* con avanzamento 0 |
| `playability_*` | CR-025, CR-027, D-09, D-22 | Banco di giocabilità, per difficoltà, e indugio (§29.3) |
| `alert_rises_with_time` | CR-025, D-22 | Senza nessuno attorno la guardia resta *calma* per la grazia effettiva, poi sale di un gradino a ogni `1/AlertTimeRate` effettivo (± un passo fisico), mai oltre il tetto del solo tempo; a *principiante* e *difficile* con avanzamento 0 e 1, e a *normale* nel prologo. A *difficile* entra in caccia (`Hunt`) nello stesso passo |
| `alert_fades_after_a_scare` | CR-025 | Un'indagine con picco ≥ `SearchAt` lascia la guardia *sospettosa*, anche a *principiante*; con la parte del tempo bloccata resta *sospettosa* per `1/EventFade` effettivo di ronda tranquilla, poi *inquieta* per altrettanto, poi *calma* (± 0,5 s) |
| `reaction_time_follows_difficulty` | D-22 | Il preavviso misurato di uno scatto di testa causato da un rumore vale 0,6 s × `ReactionTimeScale` (± un passo fisico), ai tre gradi, con avanzamento 0 e 1 |
| `calm_guard_never_enters_alley` | CR-026 | 300 s con il livello forzato a *calmo*, nessuno stimolo: la guardia non entra mai nel rettangolo del vicolo (ricavato da `World/AlleyEnd` e `Surfaces/AlleyMud`) |
| `hunting_guard_walks_alley_to_the_end` | CR-026 | Livello forzato a *in caccia* (a *principiante*, *normale* e *difficile*, prologo): caccia al primo passo; entro un ciclo la guardia arriva a meno di 0,85 m da `AlleyDeep` (la guardia si ferma appena entra nei 0,8 m del nascondiglio, quindi poco sotto: 0,78 m; la soglia lascia 0,07 m di margine) e la lanterna illumina il fondo del vicolo (luce misurata lì da un `LightSensor` > 0,08; senza di lei ≤ 0,08) |
| `suspicious_round_has_extra_stops` | CR-026, D-22 | Livello forzato a *sospettoso*, due giri: a *normale* almeno una tappa per giro, tutte entro il raggio; a *principiante* nel prologo nessuna; a *difficile* a fine gioco fino a due per punto, e due fatte |
| `checkpoint_restart_from_reached_point` | CR-006, D-12 | Nel cortile il giocatore entra nella zona `MiddleZone`, l'allarme suona e il tentativo riparte (`LevelAttempt` → `SceneRouter.Restart`): giocatore entro 0,1 m dal marcatore `Middle`, camera già su di lui, guardie entro 0,3 m dalle posizioni d'inizio, sezione `middle` avviata una volta sola |
| `checkpoint_unreached_restarts_from_start` | CR-006, D-12 | Catturato prima di ogni zona: si riparte dall'inizio del cortile |
| `checkpoint_does_not_regress` | CR-006, D-12 | Zona `EastZone`, poi di nuovo `MiddleZone`: il punto resta `east` e si riparte da lì |
| `checkpoint_cleared_when_leaving_level` | CR-006, D-41 | Punto raggiunto, poi menu e di nuovo cortile dal router: si riparte dall'inizio |
| `section_start_is_deterministic` | G-3, D-10 | Due caricamenti con `LoadAtSection(cortile, "middle", 0, seme)`: posizioni del giocatore fermo e delle guardie identiche ogni 0,5 s per 20 s simulati |
| `level_attempt_cycle` | CR-014, C-1, ADR-023 | Nel prologo e nel cortile `Attempt` è il primo figlio della radice; un allarme (`GameEvents.Alarm`, come una guardia) è una cattura sola anche se ripetuto, chiude il tentativo e blocca il giocatore; il livello ricarica **una volta**, non prima di `RestartSeconds` (4 s; misurato 4,68 s con la dissolvenza), con un seme nuovo. Con `--negative` il tentativo è chiuso prima (`End`): nessuna cattura, nessuna ripartenza |
| `interior_zones_report_the_place` | CR-014, ADR-023 | In `dev/scenes/InteriorSmoke.tscn` il giocatore passa dall'atrio (piano 0), fuori, alla camera (piano 1, sul solaio) e fuori: le `InteriorZone` riportano entrate e uscite in quest'ordine, con edificio, piano e stanza; ogni `InteriorOpening` nomina stanze esistenti del suo edificio, e un varco senza porta è aperto. Con `--negative` l'atrio perde la stanza |
| `house_reachability` | CR-021, A6 | Mappa per piani (0, 3, 6 m) in tre fasi: porta chiusa (casa irraggiungibile, strada 385 m² su Linux), ingresso aperto (cucina, fondaco, scala, corridoio, camera; non lo studio), porta dello studio aperta (anche lo studio). Mai sottotetto, tetto, retro, ripiano sopra il piede della rampa; strada sempre identica (`AreaOf` fuori dal rettangolo della casa). Un'immagine per piano e per fase. Con `--negative` la porta è aperta già nella prima fase |
| `worn_steps_creak` | S4, A8 | Dalla sezione `house`, su per la scala: lungo il muro ×0,7 a ogni passo della rampa; al centro ×1,6 sui tre gradini consumati e ×1,25 altrove; in cima si arriva al corridoio. Con `--negative` i gradini consumati sono assi |
| `keyhole_is_only_a_look` | A9 | Due partite allo stesso seme dalla sezione `house`, con e senza 3 s al buco della serratura: guardia e campana identiche; durante lo sguardo la camera è `KeyholeView`, comandi bloccati, nessun rumore; V restituisce la vista e apre la porta dello studio. Con `--negative` lo sguardo fa rumore |
| `ledger_names_the_alias` | A10 | Pagina del registro in inglese e italiano con due soprannomi: contiene il soprannome tradotto e nessuna `{`. Con `--negative` la pagina è la traduzione grezza |
| `merchant_turns_his_head` | S5, A11 | Presa del registro: momento in corso, pagina con il soprannome, comandi bloccati; guardia identica all'inizio e alla fine del momento; testa che gira mentre la candela brucia, poi candela spenta (invisibile: fuori dal sensore) e testa verso il personaggio; sezione `trap`, abbaino attivo, comandi restituiti, guardia che riparte. Con `--negative` la guardia viene risvegliata durante il momento |
| `dormer_ends_the_prologue` | CR-014, A12, M2.7 | Dalla sezione `house` l'abbaino non fa nulla; dalla `trap`, forzata l'imposta, chiude il tentativo della casa, blocca il giocatore, nessun cartello, una cattura dopo non conta, e il router porta ai **tetti** (non al menu), che partono dalla sezione `roofs` con il salto acceso |
| `house_section_starts_declared` | G-3, A5 | Avvio da `house` e da `trap`: sezione, giocatore sul marcatore, ingresso aperto, candela e porta dello studio come dichiarato, richiesta usata una volta; stesso seme, stessa storia dopo 5 s. Con `--negative` il secondo avvio ha un altro seme |
| `interior_playability_reference` | S2, A14 | Percorso di riferimento della casa (D–E) dalla sezione `house` all'abbaino, lungo il muro della scala, con buco della serratura e registro; partite di riferimento `interior_reference`. Non si giudica D-09 (S2): si controlla che ogni partita arrivi all'abbaino |
| `sound_steps_follow_surface` | CR-007, A4 | In `SoundSmoke` (`SoundBoard` senza livello né attori): un passo per ognuna delle sette superfici con la chiave giusta (`step_<superficie>`) e il volume del suo raggio (`20·log10(r / 9 m)`); furtivo < passo < corsa, corsa sui ciottoli a 0 dB; sotto la campana (maschera 0,8) lo stesso passo è più basso del suo raggio mascherato; otto passi non creano nodi |
| `sound_bell_follows_mask` | CR-007, A5 | La campana parte al rintocco e suona finché maschera; volume = volume della banca + `20·log10(maschera)` in salita, tenuta e discesa (errore ≤ 0,5 dB); muta a fine rintocco; a martello (maschera tenuta senza nuovi rintocchi) suona sempre a pieno volume e si ferma con la maschera |
| `sound_lock_and_door` | CR-007, A6 | Scasso con un `ILockpicker` senza corpo: un raschio per ogni rumore `Tool`, nel punto del rumore; uno scatto all'apertura; un cigolio alla prima apertura della `DoorLeaf`, nessuno alla seconda |
| `sound_shout_and_alarm` | CR-007, A6 | Un grido per ogni rumore `Voice`, nel punto del rumore, sul bus `Voice`; un accordo per due allarmi dello stesso tentativo, sul bus `Music`; nient'altro suona |
| `sound_survives_scene_reload` | ADR-022, A8 | Menu → prologo → cattura → menu, due volte: ogni prologo ha il suo `Audio` e un accordo, ogni `SoundBoard` è liberato con la scena; il «leaked at exit» lo giudica il `verify`. Annota tempo di caricamento e di sintesi (budget 50 ms, S2) |

**Gli scenari dei tetti** (M2.7, `dev/RoofScenarios.cs`, blocco `// M2.7` di `Scenarios.cs`, ognuno con `--negative`). Un giocatore automatico (`RoofBot`) usa gli input veri (movimento, Shift, Spazio) un passo fisico alla volta; una caduta è `LevelAttempt.Caught` con attore `null`, l'arrivo `RooftopsLevel.Reached`. Ogni prova carica i tetti da capo con il mestiere scelto (`GameState.CommitProfile`, rimesso nel `finally`) e, prima di caricare, aspetta che il router abbia finito (`SettleRouter`): gli scenari caricano le scene direttamente, fuori dalla coda del router, e una ripartenza o un passaggio in corso sostituirebbe la scena dello scenario.

| Scenario | Copre | Che cosa verifica |
|---|---|---|
| `roofs_reference` | CR-050, D-54, A3 | Percorso G0–G5 (salto su G1, asse solida, salto del vicolo, rincorsa verso G4, asse cedevole di corsa), riposo prima delle due rincorse lunghe; 10 semi (`--runs`) per ciascuno dei quattro mestieri: riescono tutti, stessa storia seme per seme. Annota il tempo sull'asse cedevole contro la sua tenuta (1,35 s contro 1,5 s; 1,8 s al Tagliaborse). Con `--negative` l'asse cedevole si fa al passo |
| `roofs_careless` | CR-050, A3 | Per ogni mestiere: asse marcia, asse cedevole al passo, fermo sulle tegole a 0,4 m dal bordo, salto di 4 m al passo: tutti cadono. Con `--negative` fanno la cosa giusta |
| `roofs_trades` | D-54, revisione 2 | Fermo sulle tegole del bordo sud di G1 con il centro a 0,55 m dal bordo, reazione dopo 0,70 s (torna indietro al passo): il Topo di Tetto resta, lo Strangolatore cade (e con lui Tagliaborse e Avvelenatore, deriva × 1); a 0,45 m cade anche il Topo di Tetto: avvantaggiato, non al sicuro. Un salto costa 5 al Topo di Tetto e 8 agli altri; da fermo e in furtivo riprende 18 al secondo contro 14, e 14 tutti dove il salto è spento (M2.18). L'asse cedevole al passo cede per tutti, con tenuta 1,5 s (1,8 s al Tagliaborse). Correndo fino al primo esaurimento l'Avvelenatore continua a correre (secondo fiato a 40), gli altri vanno al passo. Annota la finestra della distanza dal bordo in cui i due si distinguono. Con `--negative` tutti giocano da Topo di Tetto e l'asse si fa di corsa |
| `roofs_flight_reference` | M2.14, D-09, D-54, A2, A5 | La fuga con frecce e inseguitori giocata da una persona (0,25 s di ritardo, 0,3 m di errore sui punti di salto): ripari, fiato, risposta ai segni a terra. 10 semi per mestiere (`--runs`, `--trade=`): almeno 80 %, scarto massimo 10 punti, ogni freccia annunciata, nessuna inevitabile. Ogni riposo aspetta gli stessi **punti** di fiato per tutti (M2.18: le quote di M2.14 calcolate su 95), così chi ha più fiato non sta fermo di più. Da 50 semi controlla anche che il Topo di Tetto non sia sotto gli altri |
| `roofs_flight_imprecise` | M2.18, D-54, D-59, A3 | La stessa fuga giocata da mani meno precise: 0,5 s di ritardo, 0,5 m di errore, e prima dei due salti lunghi (vicolo, varco di 4 m) va a guardare il vuoto e mira a fermarsi dove cominciano le tegole, quindi a volte ci finisce sopra. Con le lanterne a meno di 6 m corre e non si ferma a guardare. Ritardo ed errore sono fissati una volta sola sulla media dei quattro mestieri: non si ritoccano per favorirne uno. Da 100 semi per mestiere (`--runs=100`, circa 4 minuti) giudica media 60–85 %, Topo di Tetto primo e da 3 a 20 punti sopra gli altri tre; con meno semi, come nel `verify`, annota soltanto. `--from=1000` salta i semi del banco, per provare qualcosa senza guardarli |
| `roofs_flight_careless` | M2.14, D-09, A3, A8 | Corsa dritta senza ripari (respira allo scoperto), fermo allo scoperto, corsa senza mai riprendere fiato: ognuno al massimo 10 %. `--no-archers` è la prova di controllo, `--stories` racconta le partite |
| `roofs_are_heard` | M2.25, CR-069 | Piombo, tegole, atterraggio, tegola che si stacca, grondaia, chiusino: ognuno chiede il suo suono |
| `roofs_danger_is_heard` | M2.25, CR-069 | Corda, freccia che parte, passa e si pianta, ferita, asse che scricchiola e cede, grido di chi cade e degli inseguitori |
| `roofs_body_reads` | M2.25, A2 | Quattro pose diverse; il nodo che le guardie leggono non si inclina mai |
| `roofs_watch_looks_at_him` | M2.25 | Finché lo vedono gli occhi sono su di lui; la posa di chi cerca solo da fermi |
| `roofs_cover` | M2.14, A4 | Per ogni tetto: il riparo protegge almeno 4 m² entro 3 m dal percorso, l'arciere batte almeno il 60 % del percorso, nessun altro lo copre |
| `roofs_arrows` | M2.14, A5 | Chi sta fermo muore alla seconda freccia (terza a *principiante*), ritmo e prima freccia, corda e segno sempre visti, chi si scosta non è colpito, barcollamento per mestiere, cucitura sull'HUD |
| `roofs_pursuit` | M2.14 | Partenza, due velocità, lanterne alzate; chi resta dietro un riparo o fermo allo scoperto è preso; percorso fuori dalle tegole |
| `market_is_closed` | M2.15, A5 | Dai piedi della grondaia si arriva al chiusino e da nessun'altra parte; chi spinge contro i banchi non esce |
| `market_falls_kill` | M2.15, A5 | Sette cadute dalla bottega, tutte mortali prima del suolo |
| `market_descent` | M2.15, D-47 | Grondaia rifiutata senza grasso, 0,5 s per prenderlo, discesa di 4,7 s, sezione `gutter`, salto spento, vista da ovest, avvisi al loro posto |
| `market_drain` | M2.15 | Tre secondi in tutto, anche in due volte; `Finished` una volta |
| `market_archers` | M2.15, A4 | Ogni arciere batte almeno l'80 % della sua corsia; nessuna freccia colpisce sulla grondaia né chi si ferma all'angolo. `--sweep` prova altre postazioni |
| `market_watch` | M2.15, A6 | Asse degli inseguitori, grido, guardie a 8 s, nessun angolo dove nascondersi, chiusino sempre in tempo |
| `market_reference` · `market_careless` | M2.15, D-09, A2, A3 | Da `gutter` alla fine, 10 semi per mestiere il riferimento, 50 i negligenti (`--runs`, `--from=`, `--trade=`, `--stories`; `--late` reagisce in 0,5 s). Negligenti: non si ferma all'angolo; corre dritto senza guardare i segni; fermo allo scoperto |
| `market_trades` | M2.15, D-54 | Grasso, grondaia e chiusino misurati con ogni mestiere |
| `market_whole_flight` | M2.15, D-09 | Dall'abbaino ai piedi della grondaia, con arcieri e inseguitori alle spalle |
| `market_resume` | M2.15, A6, A7 | «Riprendi» da `gutter` e `drain`, ripartenza sotto 2 s |
| `staff_needs_a_staff` · `staff_strikes` · `staff_steps` · `staff_breaks_and_trades` | M2.20, CR-070 | Il bastone nel cortile `MeleeYard`: senza non si fa nulla, tempi, portata, arco, aiuto della mira, muro, fiato, rumore, scansata, rottura, mestieri |
| `rats_behave` · `rats_without_staff` | M2.20, A2 | Preavviso prima di ogni morso, due alla volta, due angoli fuori vista, guinzaglio e ritorno, gradino, 0 byte per passo; chi corre si salva, chi sta fermo muore |
| `swords_behave` · `swords_can_be_dodged` · `eight_swords` | M2.20, A6, A8 | Uno su tre caricato, preavvisi interi, che cosa interrompe un colpo, tre colpi, attesa e richiamo; scansarsi 0,3 s dopo il preavviso; otto uomini, due alla volta, tempi e 0 byte |
| `melee_men` | M2.20, A4, A5, A7 | Uno, due, tre uomini nello spiazzo, per mestiere; si giudica da 50 semi |
| `rats_bite_the_runner` | M2.20, passo 2b | Tre ratti ai due lati del corridoio: chi passa di corsa prende 0,3–0,9 morsi in media, due al massimo; chi cambia direzione al preavviso al massimo 0,3 |
| `melee_rats` · `melee_is_deterministic` | M2.20, A3, A7, G8 | Cinque ratti nel corridoio: chi guarda i preavvisi e chi clicca a caso, per mestiere (`--runs`, `--trade=`, `--from=`, `--stories`); si giudica da 50 semi |
| `sleeper_bed_hears` | M2.8, CR-036 | La tabella del letto per i sedici abbinamenti di mestiere e veste, a campana ferma; annota i passi sentiti in una salita |
| `sleeper_starts_with_the_house` | M2.8, D-21 | Spenta in strada, accesa in casa anche da un punto di controllo; nella trappola solo testo |
| `sleeper_wakes_and_goes_back` | M2.8, A5 | Tutto il giro, con i tempi; il `?` prima di ogni risveglio; tre rumori a *principiante* |
| `sleeper_screams_at_a_lit_torso` · `sleeper_touch_and_bell` | M2.8, D-05 | Grida solo al busto in luce; 0,8 m dal corpo la svegliano; la campana copre |
| `sleeper_hiding_places` · `sleeper_candle_reach` | M2.8, A4 | Accovacciato dietro le balle non si è visti; in piedi la candela tradisce entro 1,8–2,2 m. `--candle=energia,raggio` prova altri valori |
| `sleeper_playability` · `sleeper_trades` | M2.8, D-09, A2–A4 | Quattro percorsi col personaggio predefinito, 10 semi; gli altri abbinamenti, 3 semi (`--runs`, `--maid-seed-base=`) |

| `canal_is_closed` | M2.16, A5 | Ogni angolo, ramo e cunicolo si raggiunge e se ne torna; chiuso il quinto bivio la diga non si raggiunge; chi spinge contro i muri non esce |
| `canal_man_is_seen` | M2.16, A2 | Ogni nodo, ogni capo e ogni metro e mezzo dei tratti, anche contro i muri, in quattro rotazioni e a tre altezze: niente di disegnato tra lui e la camera |
| `canal_shows_only_here` | M2.16, revisione 2 | Da cinque luoghi si vedono solo i tratti giusti, con la sfumatura; tutto in prima persona; nessuna luce di gioco spenta |
| `canal_water` | M2.16, revisione 4 | Acqua che scorre nel verso della strada giusta, ferma nei cinque ciechi; ×1,5 sotto i piedi, salvo nel cunicolo asciutto |
| `canal_rats` | M2.16, revisione 4 §3 | Zampe prima di vederli; mezzo secondo di silenzio, poi lo squittio; morso 20; traccia persa e ritorno al giro; buio e luce; una bastonata, un ratto; tre addosso, passo a 0,75 |
| `canal_pack` | M2.16, R1 e R2 | Chi aspetta il branco e chi attraversa camminando |
| `canal_threads` · `canal_flood` · `canal_ring_in_time` | M2.16, revisione 4 §4 | Fili in furtivo e no; annega chi è libero, in nove punti; asciutti gradino, cunicolo e nicchia; i sette anelli e il fiato; da ogni filo un anello in tempo |
| `canal_watch` | M2.16, revisione 4 §2 | Nessuno prima dello schianto; 75 s ai tre gradi, 25 in meno per filo, 6 s se il branco è annegato; 25 s dalle sezioni; perso chi si nasconde |
| `canal_den` | M2.16, R4 | La tana in furtivo, affogata al filo, affrontata in campo aperto con il bastone |
| `canal_pack_drowned` · `canal_pack_moment` | M2.16, R8 | Il branco affogato da chi guarda prima di partire e, solo annotato, da chi parte a caso; il momento giusto e quello sbagliato si vedono |
| `canal_run` | M2.16, R3 e R8 | La corsa con zero, uno e due rami ciechi, davanti al branco e davanti alle guardie |
| `canal_reference` · `canal_careless` | M2.16, R5, D-09 | Il Canale intero: l'attento per mestiere, chi corre sempre, chi sceglie i bivi a caso. `--runs`, `--from=`, `--trade=`, `--stories`; `--pack=Campo:valore` e `--den=` provano un numero senza toccare le risorse. `--from=200` in poi: semi mai usati per tarare |
| `canal_moments` | M2.16, revisione 4 | La sequenza una volta, grezza: gradino, giro, filo tirato da un ratto, corsa, bastone, cunicolo, diga. Con `--write-movie` mostra ogni momento |
| `canal_dam` | M2.16 | Dal chiusino al Canale con il salvataggio; la diga in 4 s anche in due volte; fine, slot cancellato, menu |
| `canal_resume` | M2.16, A7 | «Riprendi» da ogni sezione, ripartenza sotto 2 s |
| `riverside_is_closed` · `riverside_yield` · `riverside_two_groups` | M2.21, CR-070, A5, A7 | La riva è chiusa; la resa solo nel cerchio e dopo il grido; i due gruppi, i tempi, al massimo due che colpiscono, i testimoni |
| `riverside_playability` · `riverside_no_victory` | M2.21, D-09, A2–A4 | Chi va subito alla pietra, chi aspetta 8 s, chi combatte fino in fondo; 5 semi per mestiere nel `verify`, giudicati da 50 (200 per le vittorie) |
| `drain_to_cell` · `cell_ends_the_prologue` | M2.21, CR-065, A8 | Dal chiusino al «Capitolo primo» in una partita, con una morte sulla riva; la cella e la fine del prologo |
| `maid_breathes` · `maid_told_once` · `maid_is_seen` | M2.22, CR-003 | Il respiro ogni 4 s, più forte verso la scala, che si ferma quando è agitata; la scritta una volta per partita; la luce su di lei che il sensore non legge, e con una finestra i fotogrammi interi nelle quattro rotazioni |
| `roofs_arrow_reuse` | CR-059, A6 | Insieme fisso, freccia riusata uguale a una nuova, insieme esaurito senza errori, 0 byte per passo; annota i tempi |
| `roofs_planks_are_wood` | M2.14 | Le assi suonano di legno e il legno sparisce con l'asse |
| `roofs_no_shortcut` | CR-050, D-54, A4 | Per ogni mestiere: per ogni coppia di tetti non collegata in avanti (più G1 → G2 sopra il cornicione, G4 → G5 senza asse, il tetto del mercante) la distanza tra i bordi supera la portata massima stimata larga (corsa × (volo + tolleranza del bordo) + un diametro della capsula), o il dislivello supera l'apice di 0,90 m; letti dalla scena e dal giocatore. Il bot prova G1 → G2 di corsa fuori dalle assi (cinque corsie, tre punti di stacco) e non sta mai su G2; il muretto del vicolo è una caduta (passo 3b); dopo il crollo dell'asse marcia il varco del cornicione (+1,0 m) non si scavalca (caso dello spigolo, §8 dell'ordine). Con `--negative` la portata raddoppia e il bot usa l'asse solida |
| `roofs_restart_time` | CR-050, A5 | Dal passo in cui il giocatore lascia G0 (il tetto più basso) o G2 (il più alto) al primo passo con i comandi liberi sul marcatore dei tetti nuovi: sotto 2 s (0,95 s e 1,38 s in tempo simulato; il caricamento headless non costa tempo simulato). Annota dove va il tempo. Con `--negative` il ritardo della ripartenza è 3 s |
| `roofs_resume` | CR-050, CR-006, A6 | Dalla `trap` con la scrittura accesa e il salvataggio della trappola: abbaino, e a ogni passo fisico del passaggio lo slot c'è ed è leggibile (prima del prologo, poi dei tetti, una scrittura); poi menu da capo: «Riprendi» acceso, riga «I tetti di Woolgate» / «The roofs of Woolgate»; premuto, i tetti partono dalla sezione `roofs`, sul marcatore, con il salto acceso, il mestiere salvato e nessuna scrittura. Con `--negative` la scrittura resta spenta |
| `jump_is_off_in_the_street` | CR-050, A8 | In strada (inizio del prologo), nella casa e nella trappola Spazio non fa nulla: salto spento, nessun salto contato, piedi a terra; il controllo: sui tetti lo stesso tasto salta. Con `--negative` il salto si accende nel prologo |

Con `--negative` gli scenari `sound_*` tolgono il `SoundBoard` prima dei controlli: falliscono tutti. Nel `verify` headless il driver audio è fittizio: gli scenari provano il cablaggio, non l'ascolto.

La **mappa di raggiungibilità** (`dev/ReachabilityMap.cs`) è lo strumento del principio di level design "il perimetro si verifica, non si presume": calcola una mesh di navigazione grande quanto il giocatore e conta l'area raggiungibile dal punto di partenza. Ogni livello futuro avrà il suo scenario con l'area attesa. Da M2.4 la mappa si disegna **per piani**: `Build(…, 0f, 3f, 6f)` dichiara le quote (piano terra, primo piano, sottotetto, griglia di D-24) e produce un'area (`Areas`) e un'immagine (`Pictures`, `SavePictures`) per piano. Un punto appartiene al piano della quota più vicina: al piano terra vale la regola di prima (terreno sotto 0,8 m), quindi area e punti del piano terra non cambiano (prologo: 385 m² su Linux prima e dopo); sopra, il terreno entro ±0,8 m dalla quota. `prologue_reachability` salva `prologue_reachability.png`, `…_floor1.png` e `…_floor2.png`.

Per aggiungere uno scenario: un metodo `async Task Nome(ScenarioContext c)` in `Scenarios.cs` (o in un altro file della stessa classe `partial`: gli scenari dell'allerta e della ricognizione stanno in `AlertScenarios.cs`) e una riga nella lista `All`. Gli scenari usano un seme fisso (`ScenarioContext.DefaultSeed`), quindi sono ripetibili. Il filtro `--scenario=` sceglie tutti gli scenari il cui nome **contiene** il testo: `--scenario=playability` prende anche `playability_dawdling` e `playability_by_difficulty`, quindi per una misura si lancia lo scenario per nome intero. Accetta anche un **elenco separato da virgole** (M2.6): ogni elemento è un «contiene» e uno scenario che corrisponde a più elementi gira una volta sola, nell'ordine della lista `All` (`--scenario=playability_reference,group_yard_loads`). Gli scenari dei punti di controllo hanno tutti il loro `--negative` (`--scenario=checkpoint_,section_start --negative`: 14 controlli devono fallire).

**Difficoltà negli scenari (D-22).** Gli scenari girano a *normale* con avanzamento 0, come il gioco. Uno scenario che ne prova altri sceglie grado e avanzamento con `DevDifficulty.Set(nome, avanzamento)` **prima** di caricare il livello (gli attori li leggono una volta, al caricamento) e li riporta a *normale* e 0 con `DevDifficulty.Reset()` in un `finally`, anche se fallisce: il banco lo fa con `At(config, …)`. Le guardie degli scenari dell'allerta lavorano senza giocatore: `HidePlayer` lo porta dietro la casa del mercante, fuori portata, e lo ferma.

**Metodi di sviluppo.** `AwarenessComponent.ForceLevel(livello)` fissa il livello d'allerta (`null` lo libera) e governa tutti i suoi effetti, ronda estesa e caccia comprese; `FreezeTime(true)` blocca la parte del tempo. Esistono solo per `dev/`: il gioco non li chiama.

**Uno scenario deve poter fallire.** Con `--negative` gli scenari dell'allerta e della ricognizione preparano la stessa situazione **senza** il comportamento che controllano (tempo bloccato, nessuno spavento, difficoltà scelta dopo il caricamento, livello forzato all'opposto) e i loro controlli devono fallire. Non fa parte del `verify`; serve a dimostrare che un controllo verde vuol dire qualcosa:

```
godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=alert_rises_with_time --negative
```

### 29.3 Il banco di giocabilità

La regola "difficile, non impossibile" si misura (CR-027, D-09). Un **giocatore automatico** (`dev/PlayabilityBench.cs`) gioca il prologo con i tasti veri, guardando la guardia e la campana come farebbe una persona attenta, una volta per seme. Quattro percorsi:

| Percorso | Che cosa fa | Soglia D-09 |
|---|---|---|
| Di riferimento, la sequenza del committente (playtest del 28 novembre) | Aspetta al buio in fondo alla strada finché la ronda si allontana; in furtivo lungo le facciate buie fino alla pila di casse, dove si accovaccia contro il muro, immobile; lascia passare la guardia accanto alle casse; mentre lei volta le spalle gira dall'altro lato della stessa cassa, così la cassa copre gli sguardi; evita i barili (la guardia li controlla); quando la guardia è lontana smette di essere furtivo, cammina e poi corre fino al cancello senza fermarsi nella luce; serratura | riesce in almeno l'80 % dei tentativi |
| Fermo in strada | Si pianta in piedi sul percorso della ronda | riesce al massimo nel 10 % |
| Dritto alla porta | Cammina senza precauzioni | riesce al massimo nel 10 % |
| Sotto la torcia | Accovacciato nella luce della torcia di metà strada | riesce al massimo nel 10 % |

Nella verifica ogni percorso gira 10 volte; per la misura completa di D-09 (50 tentativi):

```
godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=playability_reference --runs=50
```

**Banco per difficoltà (M1.6, D-22).** I quattro percorsi accettano `--difficulty=novice|normal|hard` e `--progression=<0..1>`; senza, girano a *normale* nel prologo (avanzamento 0), come il gioco. Un valore non valido è un controllo fallito. Lo scenario sceglie grado e avanzamento prima di ogni tentativo e li riporta a *normale* e 0 alla fine, anche se fallisce.

| Controllo | Dove | Configurazione |
|---|---|---|
| D-09: riferimento ≥ 80 % | `playability_reference` | solo *normale*, 0 (altrove il riferimento si misura, non si giudica) |
| D-09: ogni negligente ≤ 10 % («nessuna stupidità a ogni grado») | `playability_careless_*` | a ogni configurazione; in più a *principiante*, 0 in `playability_by_difficulty` |
| Partite di riferimento (§29.4) | i quattro percorsi | solo *normale*, 0 |
| Gradualità nel prologo (A4): indugio di 180 s, *principiante* ≥ *normale* ≥ *difficile*, 5 punti di tolleranza per gradino | `playability_dawdling` | *principiante*, *normale*, *difficile* a 0 |
| Gradualità nel gioco (A4): indugio di 180 s, *difficile* a fine gioco almeno 20 punti sotto *normale* nel prologo | `playability_dawdling` | *difficile*, 1 contro *normale*, 0 |

**La gradualità si misura sull'indugio, non sul percorso di riferimento** (ordine M1.6, revisione 3). Il percorso di riferimento è da esperto: non si fa mai vedere e finisce in circa 55 s, prima di qualunque gradino d'allerta, quindi i fattori di D-22 lo toccano appena (a 50 semi riesce quanto a ogni grado). Serve solo a D-09. `playability_by_difficulty` gira ancora il riferimento ai quattro gradi, ma lo scrive solo come nota; i suoi controlli sono i negligenti a *principiante*.

Gli scenari comparativi girano le configurazioni una dopo l'altra nella stessa sessione, con i semi del banco e `--runs` (10 nel `verify`, un controllo rapido: a 10 semi un controllo comparativo può passare o fallire per il caso del campione). La prova di D-09 e di A4 è la misura a 50 semi, una sessione di Godot alla volta e nessun altro Godot insieme (§29, avviso di Jolt):

```
godot … -- --scenario=playability_reference --runs=50 --difficulty=hard --progression=1
godot … -- --scenario=playability_careless --runs=50 --difficulty=novice
```

(`playability_careless` prende i tre negligenti.) Per A4 basta una sessione: `--scenario=playability_dawdling --runs=50`, senza `--difficulty`, gira tutto ciò che serve.

**Indugio (`playability_dawdling`, CR-025, D-22).** Il percorso di riferimento, identico, preceduto da 0, 90, 180 o 270 s fermi e acquattati in `Den`, con i semi del banco. Senza `--difficulty` e `--progression`, cioè a *normale* nel prologo:
1. controlla che indugiare costi (§4.6.4 dell'ordine M1.6): riuscita a 0 s ≥ 80 %; a 270 s almeno 20 punti sotto quella a 0 s; nessun ritardo più di 10 punti sopra quello precedente;
2. poi gira il solo ritardo di 180 s a *principiante* e *difficile* nel prologo e a *difficile* a fine gioco, e controlla la gradualità di A4 (tabella sopra).

Con `--difficulty` o `--progression` gira i quattro ritardi a quella configurazione e scrive solo note, compreso il numero di tentativi finiti per tempo scaduto (a *difficile* la guardia arriva alla caccia a 240 s e il percorso aspetta in `Den` una ronda diretta a est, che in caccia non viene). In ogni caso riporta il gioco a *normale* e 0. Non ha partite di riferimento.

**Banco per sezioni (M2.5, criterio d'uscita di M2).** `dev/SectionBench.cs`. Un percorso è una coppia (sezione, giocatore automatico); le sezioni non si sovrappongono (S3):

| Sezione | Partenza | Fine | Percorsi | D-09 |
|---|---|---|---|---|
| Strada | caricamento normale (`Load`) | la serratura cede | i quattro di sopra, invariati | come sopra |
| Interno D–E | `LoadAtSection("house", 0)` | inizio della sezione `trap` (fine del momento E) | `interior_reference` (scenario `interior_playability_reference`) | nessuno: senza la serva non c'è un negligente che possa fallire (arriva con M2.8) |
| Trappola F | `LoadAtSection("trap", 1)` | uso dell'abbaino | `trap_reference`, `trap_careless_stays`, `trap_careless_in_sight`; `trap_cautious` solo informativo | riferimento ≥ 80 % a *normale*; ogni negligente ≤ 10 % a ogni grado |

F è una **scena di tensione** (revisione 4 di M2.5): la mossa giusta è uscire in fretta.
- `trap_reference`: all'ingresso delle guardie (`Arrived`) corre in piedi dritto per il corridoio fino all'abbaino e forza subito l'imposta (fino alla revisione 3 era il negligente «che corre»).
- `trap_careless_stays`: resta accucciato nello studio; «riesce» solo se a 150 s è ancora libero.
- `trap_careless_in_sight`: all'ingresso delle guardie va accucciato all'imposta e aspetta; comincia a forzare solo quando una guardia della trappola è nella camera (x 17,5…20,5, z −15,5…−8,5, sopra 1,5 m) e non lascia più. Se a 150 s nessuna guardia è entrata nella camera finisce per tempo scaduto, con la causa nel rapporto.
- `trap_cautious` (il riferimento prudente delle revisioni 2–3, non giudicato): accucciato nell'angolo buio dello studio finché le due guardie sono entrate (`Arrived` + 3 s), poi forza solo a piano tranquillo e si nasconde in camera se una guardia sale. È solo una riga informativa di `playability_sections`: niente scenario, niente partite, niente D-09.
- Un tentativo di F finisce preso quando l'**attempt** è finito per un allarme di qualunque guardia (non solo quella della strada).

`playability_sections` gioca tutti i percorsi di tutte le sezioni alla configurazione chiesta e stampa una tabella per sezione (riusciti, tempo medio, cause), con i controlli D-09 della trappola; le partite di riferimento le confrontano gli scenari dei singoli percorsi. Comandi:

```
godot … -- --scenario=playability_sections --runs=30
godot … -- --scenario=trap_reference --runs=50
godot … -- --scenario=trap_careless --runs=30 --difficulty=novice
```

(`trap_careless` prende i due negligenti.) Partite di riferimento: `interior_reference`, `trap_reference`, `trap_careless_stays`, `trap_careless_in_sight` (§29.4); nel cloud si registrano le Linux, le Windows sul PC.

### 29.4 Partite di riferimento e determinismo

Il banco salva, per ogni percorso e seme, esito, durata e storia del tentativo in `dev/golden/<piattaforma>/<percorso>.json` (CR-028). Il `verify` li confronta:

| Caso | Confronto |
|---|---|
| Esiste il file della piattaforma su cui gira il `verify` | **Identiche seme per seme** (D-21): è la prova che un rifacimento non ha cambiato la guardia |
| Esiste solo il file di un'altra piattaforma | Solo la percentuale di riuscita, entro 5 punti o una partita, perché i calcoli in virgola mobile possono differire tra sistemi |

Dopo un cambiamento di gameplay **accettato**, si registrano di nuovo:

```
godot --headless --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=playability --update-golden
```

e il commit dice perché sono cambiate. Le partite di riferimento esistono **solo a *normale* nel prologo** (D-22): con `--difficulty` o `--progression` diversi il banco non le confronta né le registra. Dall'ordine M1.6 esistono anche quelle di Windows (`dev/golden/windows/`), registrate con 50 semi per percorso (`--runs=50`): il `verify` (10 semi) confronta i primi 10 seme per seme, una misura a 50 semi li confronta tutti. Le due cartelle si rigenerano separatamente: `windows/` nel passo che l'ordine indica, `linux/` dal Project Manager. Il filtro `--scenario` è un «contiene» (§29.2): per rigenerare si lanciano `playability_reference` e `playability_careless`, non `playability`, che prenderebbe anche l'indugio e il confronto tra difficoltà.

**Inizio di sezione (M2.6, G-3).** `ScenarioContext.Load` svuota la memoria dei punti di controllo (`Checkpoints.Clear()`): ogni partita del banco parte dall'inizio, anche se la precedente ha raggiunto un punto. `ScenarioContext.LoadAtSection(percorso, sezione, ordine, seme)` registra la sezione, imposta `LevelAttempt.RequestedSection` e carica: la coppia (seme, sezione) riproduce un tentativo da quel punto. È l'inizio del banco per sezioni (M2.5).

Perché una partita dipenda **solo dal seme** valgono tre regole, scoperte costruendo le partite di riferimento:

1. **Ogni casualità passa da `RunSeed`**, anche quella "decorativa": il tremolio delle torce cambia la luce, quindi la visibilità (FIX-016).
2. **Ciò che influisce sul gioco avanza nel passo fisico** (`_PhysicsProcess`), non nel disegno (`_Process`), la cui frequenza dipende dal monitor.
3. **Gli scenari caricano il livello sempre nello stesso punto del ciclo** tra fotogrammi disegnati e passi fisici (12 fotogrammi a 144 fps = 5 passi a 60 Hz), e il giocatore automatico ragiona in passi fisici. Altrimenti l'esito dipenderebbe da quali scenari sono girati prima.

Il rapporto elenca, per ogni seme, la storia del tentativo e, se fallisce, dove e perché ("preso: Riconosciuto, in *dietro i barili*…"). Ogni fallimento si riproduce con il suo seme.

**Stato al 28 novembre 2026:** i tre percorsi negligenti falliscono 10 volte su 10; quello di riferimento riesce nel **92 %** dei 50 tentativi (90 % sui 10 della verifica), con le torce ormai deterministiche (FIX-016). D-09 è rispettata.

**Stato all'8 dicembre 2026 (M1.6, Windows, 50 semi):** a *normale* nel prologo riferimento **92 %** (46/50, 55,8 s), negligenti 0 %; a *principiante* 94 % e negligenti 0 %; a *difficile* 92 % e negligenti 0 %; a *difficile* a fine gioco **92 %**. Indugio a *normale*: 92 % a 0 s, 96 % a 90 s, 82 % a 180 s, 54 % a 270 s. D-09 e la gradualità nel prologo sono rispettate; la gradualità nel gioco (*difficile* a fine gioco almeno 20 punti sotto *normale*) **no**: il controllo di `playability_by_difficulty` è rosso finché la taratura non lo sistema (ordine M1.6 §4.7).

Il primo percorso di riferimento, scritto da Claude (seguire la ronda e nascondersi dietro i barili), si fermava al 58 %: i barili sono un nascondiglio che la guardia controlla con lo sguardo. La sequenza trovata giocando dal committente è migliore, ed è diventata il riferimento. Nota per leggere il numero: il giocatore automatico conosce sempre lo stato della guardia, quindi il 94 % è il tetto di un giocatore esperto, non la media di un principiante.

Il codice di `dev/` (pannello F3 e banco di scenari) è compilato nel gioco ma si attiva solo nelle build di debug; andrà escluso dalle esportazioni quando ci saranno (CR-011, seconda parte).

### 29.5 Budget di prestazioni

Dall'iterazione M1.7 (CR-035) il costo dei sensi e degli attori ha un budget misurato, non solo sentito. Lo scenario `load_twelve_actors` carica `dev/scenes/LoadYard.tscn` (60 × 40 m, chiuso da muri): **dodici attori**, nove guardie in ronda (`watchman.tres`, una ronda di quattro punti per ciascuna, in una griglia 3 × 3) e tre sentinelle (`sentry.tres`, solo dati), e il giocatore che segue per 60 secondi un percorso scritto: striscia al buio lungo lo spazio tra le prime due file di ronde (z = −6) da ovest verso est fino a x = 10 e ritorno. La luna è spenta quasi del tutto (energia 0,05) e le torce stanno lontano dal percorso, così nessuno dà l'allarme: lo script del cortile (`dev/LoadYard.cs`) comunque **non chiude la misura** all'allarme (lo conta soltanto), e lo scenario controlla che non ce ne siano stati, perché una guardia allarmata smette di percepire e la misura varrebbe meno. Ogni attore ha il suo percorso e i nascondigli noti, come nel cortile di gruppo.

**Il metodo.** `dev/StepMeter.cs` si mette sotto la radice, spegne il `_PhysicsProcess` di ogni `Actor` e del sensore di luce del giocatore ed esegue lui i loro passi, uno per passo fisico, tra due cronometri. `shared/` non si tocca, quindi i **raycast sono contati da fuori, ricalcolandoli**: per la percezione i raggi che `PerceptionComponent.Sense` lancerebbe (un raggio per punto del corpo dentro una zona di vista **e dentro la fascia verticale**, più quelli di presenza e di urto se testa e petto sono in fascia: M2.9), per l'udito quelli che `NoiseBus.CanHear` lancia verso ogni guardia in ascolto (**nessuno oltre il raggio del rumore**, M2.9; altrimenti muri attraversati più uno, al massimo tre), per il sensore di luce quelli che `LightSensor.Rays` registra. Il **limite**: se `Sense`, `AudibleRadius` o il sensore cambiano, il conteggio va riallineato a mano; l'alternativa solida è un contatore dentro `shared/`, da decidere. Altri limiti: la navigazione dentro il cervello non si separa dal cervello (il monitor del motore misura solo il server); i millisecondi di percezione vengono da una chiamata in più a `Sense()`, cronometrata a parte; i picchi in millisecondi (1–16 ms) sono compilazione JIT, collezione di memoria o il PC, non il gioco. Misurare disturba la partita (raggi in più, un altro ordine): mai in una partita di riferimento.

**Byte e raccolte** (M2.9, C-2, CR-059 punti 1–2). Il misuratore legge anche `GC.GetAllocatedBytesForCurrentThread` attorno al passo degli attori, al sensore di luce e alla sua replica dell'udito, e per il resto del thread principale fra due passi (giocatore, udito delle guardie, richiami del motore, lo scenario stesso), lasciando fuori i propri byte; `load_twelve_actors` riporta le medie per passo e le raccolte per generazione (`GC.CollectionCount(0..2)`) nei 60 s misurati. **Solo riportati, mai controllati** (verifica del 12 dicembre, M-01): i byte dipendono dal runtime, i raggi no.

**I budget in raycast** sono deterministici, uguali su ogni piattaforma e **controllati dal `verify`**. Il valore definitivo è la misura × 1,5 (se sta sotto la proposta dell'ordine: 12 raycast per attore per passo in media, 200 di picco):

| Voce, per passo fisico con 12 attori | Proposta | Misura | **Budget definitivo** |
|---|---|---|---|
| Raycast per attore, media (percezione + udito + sensore, diviso 12) | 12 | 0,850 | **1,3** |
| Raycast in un passo, picco (tutti gli attori e il sensore) | 200 | 48 | **72** |

La misura è molto sotto la proposta (14 volte sulla media), quindi il budget definitivo è quello misurato: un cambiamento che raddoppia il costo dei sensi lo supera e il `verify` diventa rosso. Lo scenario controlla anche che due esecuzioni con lo stesso seme contino **gli stessi raggi, passo per passo** (G8): le impronte coincidono anche tra due avvii del programma.

**La misura con 12 attori** (60 s, seme `DefaultSeed`, 3600 passi, 12 dicembre 2026, Windows):

| Per passo fisico | Media | 95° percentile | Massimo |
|---|---|---|---|
| Raycast in tutto | 10,2 | 22 | 48 |
| · di percezione (9 guardie e 3 sentinelle) | 7,00 | 14 | 22 |
| · di udito | 0,33 | 0 | 15 |
| · del sensore di luce | 2,88 | 14 | 21 |
| Raycast per attore | 0,850 | 1,83 | 4,00 |
| Attori e sensi, ms | 0,195 | 0,287 | 1,27 |
| · percezione (inclusa nel passo degli attori), ms | 0,069 | 0,079 | — |
| · cervello + locomozione + presentatori, ms | 0,097 | 0,185 | 1,21 |
| · sensore di luce, ms | 0,030 | 0,094 | 0,32 |
| · server di navigazione (monitor), ms | 0,028 | 0,063 | 0,063 |

Per attore, nella stessa corsa, una guardia che vede il giocatore costa fino a 7 raycast per passo (massimo di ciascuna) e in media tra 0 e 1,9, a seconda di quanto il giocatore le passa vicino; l'udito conta circa 90–120 raggi in tutto per attore in 60 s.

**Prima e dopo M2.9** (Linux cloud, stesso seme, 60 s; il «prima» sulla punta `b9870ae` con il misuratore di allora):

| Per passo fisico | Prima | Dopo |
|---|---|---|
| Raycast per attore, media · massimo | 0,850 · 4 | 0,823 · 3 |
| Raycast in un passo, media · picco | 10,2 · 48 | 9,9 · 36 |
| · di udito, media · massimo | 0,33 · 15 | 0 · 0 (tutti oltre il raggio: il giocatore striscia) |
| Byte, attori (media) | 1868 | 1868 |
| Byte, sensore di luce (media) | 461 | 461 |
| Byte, replica dell'udito (media · massimo) | 258 · 186 496 | 0 · 0 |
| Byte, resto del thread (media · massimo) | 753 · 90 976 | 523 · 2848 |
| Raccolte gen0 · gen1 · gen2 | 0 · 0 · 0 | 0 · 0 · 0 |

I `using` sui temporanei del motore non riducono i byte gestiti (il wrapper si crea comunque), li rilasciano subito invece di lasciarli al finalizzatore. Nel cortile di gruppo, su 5385 coppie rumore–ascoltatore (`hearing_is_unchanged`), l'uscita anticipata risparmia il **77 %** dei raggi dell'udito (7064 → 1611) con risultato identico.

**Il budget in tempo** (attori e sensi ≤ 2,0 ms per passo fisico con 12 attori) vale solo sul PC del committente ed è **solo riportato**: lo scenario lo scrive nelle note e non fallisce mai (S4). Su questo PC, headless, la media è 0,195 ms, **un decimo del budget**, e anche il massimo (1,3 ms) lo rispetta; il rapporto riporta il confronto a ogni task.

**Dove va il tempo.** Il costo è dominato dagli attori, non dai sensi: cervello, locomozione (`MoveAndSlide`) e presentatori sono circa metà del tempo (0,097 ms), la percezione un terzo (0,069 ms), il sensore di luce del giocatore un sesto (0,030 ms); la navigazione, come la misura il motore, ha un costo trascurabile (0,03 ms). Nessun budget è superato, quindi non si ottimizza niente; se un giorno servisse, la prima voce è CR-017 (frequenze ridotte: non far percepire a ogni passo le guardie lontane dal giocatore).

---

### 29.6 Cambi di scena e dati globali (ADR-022)

Dal 12 dicembre 2026 (M1.7) valgono due protezioni contro una corsa tra il GC di .NET e la cache delle risorse di Godot, che faceva trovare a una scena ricaricata una guardia senza archetipo e poi interrompeva il motore (`gchandle.is_released()`; Architettura §13.11):

- **Un'unica porta per cambiare scena:** `SceneRouter.ChangeScene` (usato da `GoTo` e dagli scenari) svuota la coda dei finalizzatori prima di caricare. Nessun `ChangeSceneToFile`/`ChangeSceneToPacked` altrove: lo controlla il test `Scene_changes_go_through_the_router_only`.
- **Dati globali residenti:** archetipi, profili e `DifficultyDef` chiamano `ResidentResources.Keep(this)` nel costruttore e restano vivi fino alla fine del programma. Ricetta: una nuova risorsa globale con script C# (per esempio un profilo nuovo) fa lo stesso; una risorsa che appartiene a una sola scena no.

Lo scenario `scene_reload_survives_gc` apre di proposito la finestra del GC (thread dei finalizzatori fermo 1,5 s, scena scaricata, raccolta, ricarica) e controlla che la guardia abbia ancora il suo archetipo.

### 29.7 Gli scenari non toccano il salvataggio del giocatore (M2.12)

All'avvio `ScenarioRunner` punta `SaveStore.Folder` su `ScenarioRunner.SaveFolder` (`user://saves-scenarios/`), ne cancella i file e spegne `SaveStore.WritingEnabled`; **prima di ogni scenario** rimette cartella e interruttore spento. Con l'interruttore spento lo store non scrive né cancella (legge sì): banco e partite di riferimento non scrivono mai, e il menu negli scenari trova «Riprendi» spento come prima. Uno scenario del salvataggio accende `SaveStore.WritingEnabled = true` da sé, lavora su `SaveStore.SlotPath` (globalizzato con `ProjectSettings.GlobalizePath`) e può contare le scritture con `SaveStore.Writes`.

**Gli scenari del salvataggio** (`dev/SaveScenarios.cs`, blocco `// M2.12` di `Scenarios.cs`, ognuno con `--negative`): `save_written_at_checkpoint` (una scrittura alla serratura aperta, nessuna al caricamento, per tick o alla ripartenza), `save_resume_from_menu` e `save_resume_trap` («Riprendi» con la riga del luogo, sezione e marcatore, profilo, difficoltà e progressione rimessi, nessuna scrittura), `save_ignored_when_invalid` (otto file non validi: «Riprendi» spento, nessuna eccezione), `save_cleared_at_end` (da M2.21 il prologo finisce nella cella: aprire la diga **non** cancella il salvataggio, che passa alla riva; la cella cancella il proprio e non quello di un'altra scena, senza file temporanei, mostra «Capitolo primo» e torna al menu con «Riprendi» spento), `scenarios_never_touch_player_save`. Ogni scenario che scrive controlla prima che la cartella sia quella degli scenari (altrimenti non tocca il disco), poi in chiusura svuota lo slot, rispegne la scrittura e rimette profilo, difficoltà e progressione. L'ultimo confronta la cartella del giocatore (`user://saves/`: nomi, dimensioni, date e SHA-256, **solo letti**) con la fotografia presa al primo uso della lista degli scenari, cioè prima di ogni scenario del processo: la cartella reale del giocatore non si crea né si scrive mai, neppure per provarne il controllo.

## 30. Resa: il tratteggio guidato dalla luce

**Codice:** `shared/render/` (M2.1, D-23, D-42, ADR-025). **Scena di prova:** `dev/scenes/LookdevAlley.tscn` (F6).

### 30.1 L'idea

Lo stile è un'incisione notturna e il tratteggio **è** l'ombra del gameplay: più tratto, più sei nascosto. Per non mentire al giocatore (R1) la densità del tratto non viene dal colore che il motore calcola, ma dallo stesso valore che misura il `LightSensor`:

```
luce = AmbientFloor + Σ luci del gruppo stealth_light, ciascuna energia × peso × (1 − d/r)² se non è in ombra
tratto fitto  se luce < PerceptionRules.MinSalience (0,08)
tratto medio  se luce < PerceptionRules.LitAt (0,30)
nessun tratto altrimenti
```

Le soglie e i pesi sono **letti** dal codice di gioco (`HatchRules.DarkBelow`, `HatchRules.LitAt`, i campi `AmbientFloor`, `LocalLightWeight`, `SkyLightWeight` del `LightSensor` della scena): cambiarli nel gioco cambia anche il tratto.

### 30.2 Due passaggi

| Passaggio | File | Che cosa fa |
|---|---|---|
| Materiale | `hatch.gdshader` (`hatch_world.tres`, `hatch_character.tres`) | In `light()`, chiamata una volta per luce, riconosce la luce di gioco dalla sua direzione, calcola il suo contributo con la curva del sensore e legge l'ombra dal motore (`ATTENUATION` diviso l'attenuazione del motore, sì/no a 0,5). Scrive nel buffer: R la luce sommata, G la parte delle fiamme, B il codice di palette (+16 per il personaggio, `HatchRules.EncodeCode`). Le luci fuori dal gruppo non contano |
| Schermo | `hatch_screen.gdshader` | Su un quadrato a tutto schermo (prima degli altri trasparenti) legge R, G, B e la profondità: tono dalla notte al colore del materiale tinto dalla luce (luna o fiamma), tratti incrociati stabili sul mondo e larghi un pixel, dissolvenza di ±0,02 ai bordi delle fasce (`HatchRules.EdgeBlend`, contro il tremolio delle torce); personaggio a tratto rado con contorno osso di 1 px sempre uguale (R3); nebbia di zona |
| Finitura | `finish.gdshader` (`canvas_item`) | Grana di carta fissa, vignettatura debole, viraggio freddo |

`EngravingLook` (nodo da mettere nella scena) fa tutto il resto: al primo frame dà ai `MeshInstance3D` e ai CSG il materiale del mondo (quello del personaggio sotto il gruppo `player`) con la voce di palette più vicina al vecchio colore (`EngravingPalette.Nearest`), spegne le ombre degli attori (il sensore si ferma solo sul layer del mondo), aggiunge il passaggio a schermo, la finitura e un ambiente senza luce ambientale; a ogni frame passa ai materiali le luci di gioco (al più 8 lampade e la luna). È solo resa: `_Process`, nessun corpo, nessuna luce, nessun numero di gioco toccato.

**Vista di controllo.** `DebugView` di `EngravingLook`: `Bands` mostra le tre fasce piatte (bianco nessun tratto, grigio scuro medio, nero fitto), `Light` la luce sommata in grigio; nelle viste di controllo la finitura è nascosta, così i pixel si leggono senza grana né vignettatura. Si cambia dall'Inspector o dall'albero remoto mentre la scena gira.

### 30.3 Palette (bibbia v0, proposta)

`EngravingPalette`: quattro pietre, quattro legni, osso, sangue rappreso, ottone spento, verde malato, luna, notte, fiamma, fiamma scura (le ultime due disegnate come sorgenti, senza tratto). I toni si regolano nel materiale dello schermo (`dark_gain`, `lit_gain`, `tint_gain`, `stroke_spacing`, `stroke_width_px`, `character_sparsity`).

### 30.4 Limiti noti

- Il sensore misura ogni 3 passi fisici e liscia; lo schermo mostra la luce dell'istante: ai bordi delle fasce e con il tremolio delle torce lo scarto sta nella dissolvenza dichiarata.
- L'ombra del motore (mappe d'ombra) e il raggio del sensore differiscono di qualche centimetro ai bordi delle ombre.
- Nel cloud non c'è GPU: la scena si prova con il renderer Compatibility su llvmpipe (`xvfb-run godot --rendering-driver opengl3`), che dà un'indicazione; il riferimento è Forward+ sul PC del committente.

### 30.5 I moduli generati (D-20, D-24)

Le mesh visive del kit si generano da codice, senza programmi esterni. `ModuleMesher` (puro, in `shared/render/rules/`) costruisce per ogni modulo una mesh sfaccettata che riempie **esattamente** la scatola del suo `ModuleDef` e della sua scena di collider (stessa origine), con al più 600 triangoli: corsi di pietre irregolari sulle due facce dei muri (cinque corsi, giunti di 12 mm, rilievo fino a 3 cm), conci negli angoli, tavole nel pavimento, i 12 gradini di `ModuleRules` nella scala, file di tegole sul tetto. Lo stesso seme dà la stessa mesh (generatore SplitMix64 nostro, uguale su ogni piattaforma).

Il generatore legge le definizioni in `shared/level_kit/modules/` (della corsia Livelli: **solo lettura**) e scrive **solo** in `shared/render/modules/`:

| File | Che cosa |
|---|---|
| `<modulo>_v<k>.tres` | La mesh (`ArrayMesh`) della variante k, seme `seme + k` |
| `<modulo>_visual.tscn` | La scena visiva: un `MeshInstance3D` con lo stesso nome del corpo della scena di collider (`Wall`, `WallDoor`, …), la variante 0, il materiale del mondo e la voce di palette (pietra per i muri, legno per pavimento, scala e tetto) |

Comando (Godot senza finestra):

```bash
tools/kitgen/kitgen.sh --seed=7 --variants=3          # Linux
powershell -ExecutionPolicy Bypass -File tools\kitgen\kitgen.ps1 -Seed 7 -Variants 3   # Windows
```

Le mesh versionate sono quelle del seme 1 con 2 varianti: rigenerarle con un altro seme cambia i file di `shared/render/modules/` e va committato solo se lo si vuole. `ModuleMeshTests` controlla scatola, budget, determinismo, verso delle facce e convenzione delle scene visive; lo scenario `kitgen_meshes_match_definitions` confronta le mesh salvate con una nuova generazione.

### 30.6 Sagoma, tetti che si scoperchiano, contorni (D-01)

- **Sagoma attraverso i muri.** `EngravingLook` dà alle mesh del giocatore anche `silhouette.tres` come `material_overlay`: un passaggio senza test di profondità che disegna solo dove il personaggio è coperto da qualcosa di più vicino (confronto con la profondità della scena), come contorno osso tratteggiato al 40 %. Non legge nessuna luce: dice dove sei, non se sei visibile (R3).
- **Tetti che si scoperchiano.** `RoofReveal` (nodo con una scatola `Size` centrata su di sé e la lista `Lifted` dei gruppi visivi): quando il giocatore è dentro la scatola, i gruppi svaniscono con una dissolvenza a punti di cucitura in `Seconds` (0,25 s), con il parametro d'istanza `fade` di `hatch.gdshader`. I collider restano; all'avvio ogni mesh dei gruppi riceve una copia «solo ombra» e smette di proiettare la propria, così la luna resta fuori dalla casa come dice il sensore (R1). Le mesh che non usano `hatch.gdshader` (i blocchi grigi `StandardMaterial3D` del graybox) svaniscono invece con `GeometryInstance3D.Transparency = Fade` (M2.11); quelle tratteggiate tengono la trasparenza a 0, perché scrivono la luce codificata nel buffer opaco e la fusione alfa la rovinerebbe. Nella scena di prova: `Visual/World/MerchantHouse/{First,Attic,Roof}`, con i nomi speculari di ADR-021; nel prologo `RevealGround` e `RevealFirst` sotto `World/MerchantHouse` della scena visiva (M2.11, ricetta §26.16).
- **Facciate basse (M2.11, S1).** `RoofReveal.Cut` taglia a `CutHeight` (1 m in M2.11, 0,3 m da M2.13) i muri perimetrali del piano rivolti alla camera finché il giocatore è dentro, e da M2.13 anche i muri interni (`CutInner`) e porte e inferriate nelle aperture (`CutAttached`); con una camera non ortografica (prima persona, serratura) la casa è intera. Ricetta §26.16.
- **Sagoma senza il tratteggio.** Nelle scene ancora in graybox la sagoma la mette `SilhouetteApplier` (nodo della scena visiva): trova il giocatore con il gruppo `player` e dà a ogni sua mesh `silhouette.tres` come `material_overlay`; lo rifà quando il giocatore cambia (nuovo tentativo).
- **Contorni incisi.** Il passaggio a schermo traccia a inchiostro i salti di profondità oltre `contour_depth` (0,12 m) lungo la vista: spigoli dei muri, gradini, conci. È inchiostro, mai luce, e non cambia le fasce.

### 30.7 Scenari e prove sul PC

| Scenario | Criterio | Che cosa controlla |
|---|---|---|
| `lookdev_alley_loads` | R1, revisione 3 | Resa applicata; ogni luce visibile è di gioco; `Presence` spenta; tutte le lampade arrivano agli shader; numeri del sensore e soglie letti dal codice di gioco; gli attori non proiettano ombre |
| `lookdev_hatch_follows_sensor` | A2 senza finestra | In 20 punti (`LookdevPoints`) la luce che lo shader calcola dalle uniform, con la stessa formula, coincide con quella del sensore a ogni punto del corpo (media su 60 passi, scarto ≤ 0,05, fasce uguali fuori da ±0,02 dai bordi); la scena mostra le tre fasce. Con `--negative` il modello ignora le ombre e il controllo deve fallire |
| `lookdev_roof_lifts_inside` | A4 | Il tetto svanisce entrando (0,4 s), torna uscendo; collider e copie «solo ombra» restano; la luna non entra |
| `roof_reveal_fades_grey_blocks` | M2.11 A5 | Un blocco grigio `StandardMaterial3D` arriva a trasparenza 1 dentro la scatola e torna a 0 fuori; il tratteggio resta a trasparenza 0 e sfuma con `fade` |
| `prologue_house_reveal` | M2.11 A2–A4 | Nel prologo: fondaco, scala, corridoio, camera, strada; gruppi sfumati per piano in 0,25 s, collider e copie solo ombra, sensore uguale con il tetto e senza in tre punti, sagoma sulle mesh del giocatore |
| `prologue_facades_cut` | M2.11 S1, A6 | In ogni stanza le facciate del piano rivolte alla camera tagliate a 1 m (parte alta sfumata, copia bassa visibile e senza ombra), le altre intere; dopo un quarto di giro della camera cambiano; in prima persona la casa è intera; collider al loro posto; nota con la parte di pavimento nascosta alla camera prima e dopo il taglio |
| `lookdev_silhouette_on_player` | A4, R3 | Sagoma solo sul giocatore, materiale del personaggio, nessuna luce nello shader della sagoma |
| `kitgen_meshes_match_definitions` | A3 | Le mesh salvate sono quelle che il generatore ricostruisce, nella scatola del `ModuleDef`, entro il budget; nodo visivo con il nome del corpo |
| `lookdev_hatch_pixels` | A2 con finestra | Vista `Bands`: legge il pixel di ogni punto del corpo visibile nei 20 punti e lo confronta con la fascia del sensore (tolleranza ±0,02 ai bordi). Senza finestra lascia solo una nota |
| `lookdev_frame_time` | A5 | Tempo medio di un frame della scena in 5 s. Senza finestra lascia solo una nota |

**Sul PC del committente** (Forward+, RTX 3060), dalla radice:

```powershell
# A2 con finestra (lettura dei pixel nei 20 punti)
& $env:GODOT --fixed-fps 144 --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=lookdev_hatch_pixels --report=verify-report
# A5: tempo di resa, senza --fixed-fps (vsync spento nel pannello del driver o con --disable-vsync)
& $env:GODOT --disable-vsync --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=lookdev_frame_time --report=verify-report
```

Nel cloud la lettura dei pixel si può lanciare come indicazione con `xvfb-run -a godot --rendering-driver opengl3 …` (renderer Compatibility su llvmpipe).

### 30.8 La veste dei tetti (M2.17, CR-068)

I tetti di `rooftops.tscn` si giocano su scatole e si vedono vestiti. Il terreno di gioco resta **piatto fino al bordo**; la falda è solo disegnata.

| File | Che cosa |
|---|---|
| `shared/render/rules/RoofSlope.cs` | La forma della falda, pura: 0,8 m come la fascia di `SlipEdge`, 15° nei primi 0,4 m e 40° negli ultimi 0,4 m, 0,44 m di discesa. La usano sia le mesh sia i piedi |
| `shared/render/rules/RoofMesher.cs` | Le mesh, pure, colore per vertice: `House` (piombo con giunti, tegole, pietra al piano terra e graticcio sopra) e `Farm` (assito, scandole, tavole su telaio); ripari in corsi di pietra, colmo caduto in tegole, passatoie sotto le assi, assi a tavole con traversi |
| `dev/kitgen/RoofKitGen` | Misura le scene e scrive `levels/prologue/rooftops_dressing/*.res` e `rooftops_dressing_visual.tscn` |
| `shared/render/SlopeFooting.cs` | I piedi sulla falda |

**Dopo aver spostato una casa, una fascia, un riparo o un'asse** si rigenera e si committano i file cambiati:

```bash
tools/kitgen/roofs.sh                                                        # Linux
powershell -ExecutionPolicy Bypass -File tools\kitgen\roofs.ps1              # Windows
```

- **Misure.** Case e fasce si leggono dalle scatole di `rooftops_visual.tscn`, che restano nella scena **nascoste** (`visible = false`): `HarrowmereMapTests` continua a confrontarle con la strada. Ripari, cornicione e assi si leggono dai collider di `rooftops.tscn`. La casa del mercante, dove nessuno cammina, non ha fasce nella scena: il generatore le mette la falda sui quattro lati (`Unwalked`) e non ne scrive le misure per i piedi. Nessuna posizione è scritta nel generatore; una fascia che non sta sul bordo di un tetto, o larga diversamente da 0,8 m, è un errore.
- **Ingombro.** Pareti e ripari hanno la pianta e l'altezza del loro collider; travi, gronde e cimase sporgono al massimo 5 cm. La sommità sta entro 4 cm sopra il piano di gioco.
- **Assi.** La mesh di ogni asse è assegnata al nodo di `Visual/Roofs/Planks`, che `RooftopsLevel` nasconde quando cede. I colori dei vertici sono grigi: la tinta (sana, marcia, cedevole) resta nei materiali della scena.
- **Piedi sulla falda.** `SlopeFooting` abbassa il corpo disegnato (`PlayerController.Visual`, solo la quota) e l'ombra d'atterraggio. A terra i piedi stanno sulle tegole entro 5 cm; in aria l'abbassamento sfuma con la quota e si annulla a 0,85 m. Non tocca corpo, velocità, sensori, punti del corpo né testa. Gira nel **passo fisico**, dopo tutti: i due nodi sono interpolati dalla fisica e il giocatore riscrive l'ombra a ogni passo; in `_Process` l'ombra salterebbe tra le due quote quando un frame contiene più passi. Vale solo per il giocatore.

| Scenario | Criterio | Che cosa controlla |
|---|---|---|
| `roofs_dressing_matches_scenes` | A4 | Mesh salvate uguali a una nuova generazione; piante, altezze e sporgenze contro i collider; ogni `SlipEdge` disegnata come falda nella sua direzione |
| `roofs_feet_follow_the_tiles` | A5, R5 | Cinque percorsi sulle tegole di G1, camminando e saltando: suole entro 5 cm, nessuno scatto, posizioni e velocità identiche a quelle senza `SlopeFooting`. Con `--negative` deve fallire |
| `roofs_frame_time` | A6 | Con finestra: tempo di fotogramma con la veste e con le scatole grigie, nello stesso posto. Senza finestra lascia solo una nota |

```powershell
& $env:GODOT --disable-vsync --path thepalestitch_project res://dev/ScenarioRunner.tscn -- --scenario=roofs_frame_time --report=verify-report
```

## Glossario

| Termine | Significato |
|---|---|
| **Area3D** | Nodo che rileva chi entra ed esce da un volume, senza bloccarlo |
| **Autoload** | Nodo creato all'avvio e mai distrutto; in pratica un singleton globale |
| **Bake** | Calcolo anticipato di un dato costoso (mesh di navigazione, illuminazione) |
| **CanvasLayer** | Livello 2D disegnato sopra la vista 3D, indipendente dalla camera |
| **CharacterBody3D** | Corpo fisico mosso dal codice con `Velocity` e `MoveAndSlide()` |
| **Delta** | Secondi trascorsi dall'aggiornamento precedente |
| **Export** | Attributo che rende una proprietà modificabile dall'Inspector |
| **FPS** | Frame al secondo |
| **Frame** | Un giro completo del ciclo di gioco |
| **Game loop** | Il ciclo input → aggiornamento → disegno, ripetuto di continuo |
| **Graybox** | Versione del gioco con geometria provvisoria a blocchi, per provare il gameplay |
| **Gruppo** | Etichetta assegnata ai nodi per trovarli per categoria |
| **HUD** | Informazioni sovrapposte alla vista di gioco |
| **Inspector** | Pannello dell'editor con le proprietà del nodo selezionato |
| **Interpolazione fisica** | Disegnare i corpi tra due passi fisici, per un movimento uniforme sui monitor veloci (§5.5) |
| **Lerp** | Interpolazione lineare tra due valori |
| **Mesh** | Geometria fatta di triangoli |
| **Mesh di navigazione** | Superficie camminabile su cui si calcolano i percorsi |
| **Nodo** | Unità base di Godot; ogni cosa in gioco è un nodo |
| **Ortografica** | Proiezione senza prospettiva: le dimensioni non dipendono dalla distanza |
| **Physics tick** | Un passo della simulazione fisica, 60 al secondo |
| **Polling** | Leggere uno stato a intervalli regolari invece di ricevere notifiche |
| **Raycast** | Interrogazione fisica: il segmento da A a B tocca qualcosa? |
| **Risorsa** | Dato condiviso salvato su file (mesh, materiale, tema, traduzione) |
| **Scena** | Albero di nodi salvato su file `.tscn`, istanziabile |
| **Salienza** | Quanto spicca una parte del corpo agli occhi di una guardia: luce × costume e Ombra × andatura (§22.2) |
| **Scenario** | Prova automatica che avvia una scena vera, simula input e tempo e controlla il risultato (§29.2) |
| **Seme** | Numero da cui parte il generatore casuale: stesso seme, stessa partita (§22.4) |
| **Segnale** | Evento dichiarato da un nodo a cui altri si collegano |
| **Shader** | Programma eseguito dalla scheda video per ogni pixel o vertice |
| **Smorzamento esponenziale** | Avvicinamento graduale indipendente dagli FPS: `Lerp(a, b, 1 − e^(−k·dt))` |
| **StaticBody3D** | Corpo fisico immobile (muri, pavimento) |
| **Tween** | Animazione programmata di una proprietà nel tempo |
| **Yaw / pitch** | Rotazione attorno all'asse verticale / orizzontale |
