# The Pale Stitch — Resa grafica, animazione e regia

| | |
|---|---|
| Documento | Design n. 2 · fronte D (traccia D della [Roadmap](../ROADMAP.md) §3), con la parte di regia della traccia E |
| Versione | 0.1, proposta del PM al committente |
| Data | 8 dicembre 2026 |
| Stato | **Proposta.** Voci di backlog CR-039…CR-049 aperte; esecuzione per corsie (Roadmap §6.1, D-30); decisioni D-20 e D-23…D-28 da prendere (§11) |
| Documenti collegati | [Roadmap](../ROADMAP.md) · [Piano](../PLAN.md) · [Backlog](../BACKLOG.md) · [Registro degli strumenti](../tech/TOOLCHAIN.md) · [Architettura](../tech/ARCHITECTURE.md) · [Design n. 1](01-prologo-video-schermate.md) |

Questo documento pianifica tutto ciò che il giocatore **vede**: direzione visiva, rendering, forme poligonali, materiali, scheletri, animazioni, transizioni, camera e filmati in-engine. Dice in quali milestone si fa, quali subagenti specializzati lo fanno e con quali software. Risponde all'indirizzo del committente dell'8 dicembre 2026: l'ossatura del gioco va costruita su molti fronti in parallelo.

> **Regola di fondo (principio guida e G7).** La grafica esiste per servire la furtività. Ogni scelta di questo documento deve rendere **più leggibili** luce, ombra, rumore e intenzioni delle guardie, mai meno. Se un effetto è bello ma confonde il giocatore su dove è il buio, si toglie.

---

## 1. Da dove partiamo

| Area | Oggi | File |
|---|---|---|
| Motore | Godot 4.7.2 .NET, renderer Forward+, fisica Jolt | `project.godot` |
| Forme | Graybox con mesh primitive (`BoxMesh`, `CapsuleMesh`); manichino del personaggio | `shared/player/Mannequin` |
| Camera | Ortografica, pitch 35°, distanza 40 m, altezza inquadrata 17 m, quattro viste a scatti di 90° | `shared/player/CameraRig.cs` (Guida §19) |
| Prima persona | Cambio di camera istantaneo, vignettatura dell'HUD | `CameraRig.EnterFirstPerson` |
| Luce di gioco | Raycast verso le luci del gruppo `stealth_light`, su sette punti del corpo, separata dal rendering (ADR-004) | `shared/senses/LightSensor.cs` (Guida §20) |
| Video iniziale | Cinque inquadrature in-engine (`IntroShot`, interpolazione con SmoothStep), nebbia volumetrica, bande cinema | `frontend/intro/` (Guida §16) |
| Transizioni | Dissolvenza al nero di 0,7 s in `SceneRouter` | `shared/core/SceneRouter.cs` (Guida §13.2) |
| Ritratti | Poligoni disegnati in `_Draw()` (`PortraitCard`) | `frontend/character/` |
| Interfaccia | Tema unico, tre colori (osso `#d9d2c0`, sangue rappreso `#6e1414`, ottone spento), IM Fell English, motivo della cucitura | `shared/ui/theme/pale_theme.tres` |

Decisioni già prese che questo documento sviluppa: **D-19** (low-poly stilizzato, colori smorzati, look da incisione; Blender → glTF; scheletro umanoide standard di Godot), **ADR-002** (mondo 3D, camera isometrica ortografica), **ADR-003** (video in-engine), **ADR-004** (luce di gioco separata dal rendering), **G7** (la grafica alimenta il gameplay attraverso un contratto). Resta aperta **D-20** (chi produce gli asset).

---

## 2. Contratti con il gameplay

Regole che valgono per ogni task del fronte D. Sono la traduzione grafica dei guardrail G1, G2, G7, G8 e G9. Un task che ne viola una non si consegna.

| # | Regola | Perché | Come si verifica |
|---|---|---|---|
| **R1** | **La luce che si vede è la luce che conta.** Ogni luce che illumina un'area giocabile sopra una soglia è nel gruppo `stealth_light` ed è letta dal `LightSensor`; le luci solo decorative restano sotto soglia nelle aree giocabili | ADR-004 oggi si tara a occhio; con luci, materiali e GI veri lo scarto diventerebbe un inganno per il giocatore | CR-040: controllo statico nel `verify` e sonde visive sul PC |
| **R2** | **Il buio resta buio.** Luce indiretta precalcolata, ambiente e bagliori hanno un tetto: dove il sensore dice «ombra», lo schermo mostra ombra | Il giocatore si nasconde dove vede buio | CR-040, scena di lookdev (CR-039) |
| **R3** | **Vedere il personaggio senza mentire sulla sua luce.** Sagoma e tagli (CR-001) mostrano *dove* è il personaggio, non lo fanno sembrare illuminato | Leggibilità della vista isometrica senza falsare il rischio | Revisione visiva; la gemma di luce dell'HUD resta il riferimento |
| **R4** | **L'animazione non muove il gioco.** Nessun *root motion*: velocità e posizioni vengono dal codice. L'`AnimationTree` gira nel passo fisico, così le ossa (e i punti percepibili di CR-033) sono deterministiche | Partite di riferimento identiche seme per seme (G2, G8) | Partite di riferimento; scenario che confronta le pose con `PerceptionRules.Body` |
| **R5** | **Eventi, non comandi.** Il cervello emette eventi (preavviso, sguardo, allarme…); l'animazione li ascolta e non decide nulla | Punto di contatto D → B della Roadmap §3 | Test d'architettura: `Rendering` e `Animation` non sono referenziati da `Actors`, `Senses`, `Rules` |
| **R6** | **Collisioni separate dalle mesh visive.** Ogni modulo ha un collider semplice suo; cambiarlo è un cambio di level design | La mappa di raggiungibilità e il principio «nessuna scorciatoia» (CR-021) | Mappa di raggiungibilità e m² attesi per livello |
| **R7** | **Le transizioni non spostano il tempo di gioco** senza dirlo. Se un passaggio alla prima persona dura 0,4 s invece di 0, è un cambio di gameplay dichiarato | Il tempo è un avversario (CR-025) | Partite di riferimento; rapporto di consegna |
| **R8** | **Prima il budget, poi la bellezza.** Ogni effetto ha un costo misurato in millisecondi sul PC di riferimento | G9 | CR-048, scenario di carico (CR-035) |

---

## 3. Direzione visiva

### 3.1 Il linguaggio: «incisione notturna»

Proposta che sviluppa D-19, da confermare con D-23.

- **Forme:** low-poly sfaccettato, silhouette forti, niente dettaglio fine nella geometria. Tetti spioventi, travi a vista, pietra a blocchi grandi: Harrowmere si legge dalla sagoma.
- **Palette:** pochi colori smorzati presi dall'interfaccia (osso, sangue rappreso, ottone spento), più il blu-grigio della luna e un **verde malato** riservato al soprannaturale (cripta, Negromante, demoni).
- **Il tratteggio è l'ombra.** Le superfici in ombra si coprono di un tratteggio a incisione che diventa più fitto man mano che la luce cala. È lo stile del gioco e insieme un'informazione di gioco: **più tratteggio, più sei nascosto**. Lo stesso valore di luce che legge il sensore decide la densità del tratto (R1).
- **Le luci sono pozze calde e piccole**: torce, lanterne, candele. Fuori dalle pozze domina la notte. Le pozze sono il pericolo e si vedono da lontano.
- **Nebbia di zona** (paludi, vicoli, cripta), mai una nebbia uniforme che appiattisce il contrasto.
- **Il personaggio** ha un tratteggio più leggero e un contorno sottile, così si stacca dal fondo senza sembrare illuminato (R3).
- **Il motivo della cucitura** torna anche nel mondo: punti pallidi sui morti, nelle transizioni (§7) e nei segni sopra la testa delle guardie.

### 3.2 Forme poligonali: budget di partenza

Ipotesi da validare con CR-048 sul PC di riferimento (D-28). La camera ortografica a distanza fissa riduce il bisogno di livelli di dettaglio (LOD). La prima persona invece richiede più dettaglio da vicino per pochi oggetti, i **pezzi in prima persona**: serratura, cadavere, porta della cripta.

| Elemento | Triangoli (LOD0) | Materiali | Note |
|---|---|---|---|
| Protagonista | 4.000–6.000 | 1 + maschera di tinta | Scheletro umanoide; braccia separate per la prima persona |
| Guardia e umani ostili | 3.000–5.000 | 1 + maschera di tinta | Stesso scheletro del protagonista |
| Popolani e comparse | 1.500–3.000 | 1 | Varianti per tinta e accessori |
| Modulo architettonico (muro, tetto, porta) | ≤ 600 | 1 atlante condiviso | Griglia di D-24 |
| Oggetto di scena piccolo / grande | ≤ 300 / ≤ 1.500 | atlante | Casse, barili, carro |
| Pezzo in prima persona | 5.000–15.000 | 1–2 | Solo dove la camera arriva a pochi centimetri |
| Scena del prologo, inquadratura isometrica | ≤ 300.000 visibili | — | Da misurare in CR-048 |

**Texture.** Un atlante di palette (256–512 px) per l'architettura e gli oggetti, texture di tratteggio ripetibili condivise, poche texture dipinte per volti e pezzi in prima persona. Lo stile low-poly di D-19 rende la pittura di texture marginale.

### 3.3 Volti e ritratti

La «regola del volto» del Design n. 1 resta: nessun tratto delicato o virtuoso. I sei volti del personaggio diventano: **ritratti illustrati** per la creazione del personaggio e i caricamenti (2D, Krita); **volti 3D low-poly** con il dettaglio (butteri, cicatrice del cappio, occhio di latte, marchio) in texture e decalcomanie. `PortraitCard` resta finché non arrivano i ritratti.

---

## 4. Rendering in Godot 4.7.2

Tutto si fa con il motore (G11). Le funzioni marcate «4.7» sono novità della versione in uso, da collaudare nella scena di lookdev prima di adottarle.

| Bisogno | Tecnica in Godot | Uso proposto | Decisione |
|---|---|---|---|
| Renderer | Forward+ | Resta: serve a nebbia volumetrica, molte luci dinamiche, decalcomanie | — |
| Luci di gioco | `OmniLight3D`, `SpotLight3D` dinamiche, ombre solo su poche | Torce, lanterne delle guardie, candele: tutte in `stealth_light` (R1) | — |
| Luna | `DirectionalLight3D` con ombre | Unica luce con ombre ad ampio raggio | — |
| Luce indiretta | `LightmapGI` precalcolata per la geometria statica, con tetto (R2) | Rimbalzi morbidi negli esterni e negli interni | **D-26** |
| Finestre illuminate | `AreaLight3D` (luci rettangolari, 4.7) | Decorative, sotto soglia nelle aree giocabili (R1) | Da collaudare |
| Nebbia | Nebbia volumetrica e `FogVolume` per zona | Paludi, vicoli, cripta | — |
| Sporco, sangue, iscrizioni | `Decal` | Dettaglio senza poligoni | — |
| Interni nascosti alla camera | `OccluderInstance3D` (occlusion culling), *visibility ranges* | Prestazioni negli interni e nei vicoli | — |
| Tratteggio a incisione | Shader spaziale con funzione `light()` personalizzata e texture di tratteggio in spazio oggetto | Lo stile (§3.1) | **D-23** |
| Contorni, grana, viraggio | `CompositorEffect` a schermo intero, `WorldEnvironment` (tonemapping, glow contenuto) | Finitura dell'immagine | D-23 |
| Sagoma del personaggio coperto | Secondo passaggio senza test di profondità, oppure stencil dei materiali | CR-001 opzione 1 | D-01 |
| Muri e tetti tagliati | Shader con posizione del giocatore e piano di taglio; tetti per interni | CR-001 opzioni 2 e 3 | D-01 |
| Tinte dei costumi | Shader con maschera di colore (`dye_mask`) | CR-019, `Mannequin.Apply` resta l'aggancio | — |
| Uscita HDR | Uscita HDR (4.7) | Opzione grafica in M5, non un requisito | M5 |

**Dove vive il codice di rendering.** Nuovo modulo `shared/render/` (shader, materiali base, preset d'ambiente, `CompositorEffect`), namespace `ThePaleStitch.Render`. Nuove regole d'architettura: `Render` non è usato da `Actors`, `Senses` e `Rules`; `Senses` non legge mai dati di rendering (ADR-004 resta valido: la luce di gioco è calcolata, non letta dai pixel).

---

## 5. Pipeline degli asset

```mermaid
flowchart LR
    B["Blender 5.2 LTS<br/>(.blend sorgente)"] -->|"esportazione glTF 2.0<br/>script in Python"| G["art/export/*.glb"]
    G -->|"importazione di Godot<br/>suffissi e BoneMap"| I["shared/art/…<br/>scene ereditate"]
    I -->|"post-importazione C#<br/>e validatore"| V{"verify"}
    V -->|"budget, scala,<br/>scheletro, collider"| OK["asset pronto"]
    V -->|fallisce| B
```

| Convenzione | Regola |
|---|---|
| Scala | 1 unità = 1 m; il personaggio è alto 1,80 m (come i punti di `PerceptionRules.Body`) |
| Assi | Esportazione glTF con +Y in alto; davanti = −Z in Godot |
| Nomi | `ts_<tipo>_<nome>_<variante>`, per esempio `ts_wall_timber_a`; materiali chiamati per slot della palette |
| Collisioni | Collider semplici nel `.blend` con i suffissi d'importazione di Godot (`-colonly`); mai la mesh visiva come collider (R6) |
| Occlusori | Suffisso `-occ` per gli occlusori degli interni |
| Scheletro | Ossa rimappate sul profilo umanoide di Godot (`SkeletonProfileHumanoid`) con una `BoneMap`: protagonista, guardie e nemici umani condividono le animazioni |
| Sorgenti | `.blend` in git normale finché restano piccoli (low-poly). **Niente Git LFS**: ha quote a pagamento, fuori dalla regola del committente sugli addebiti |
| Validatore | Classe C# di post-importazione più un controllo nel `verify`: triangoli entro il budget, scala, ossa obbligatorie, collider presente, nessun materiale fuori palette |

**Automazione.** Blender gira anche senza finestra (`blender -b -P script.py`): il subagente `asset-3d` può generare con script i graybox articolati, i moduli del kit e l'esportazione in blocco, sul PC del committente. Questo rende il lavoro ripetibile e riduce la dipendenza da un artista per tutto ciò che è geometrico (D-20).

---

## 6. Animazione

### 6.1 Struttura

| Strato | Contenuto | Nodo di Godot |
|---|---|---|
| Locomozione | *Immobile*, *Furtivo*, *Al passo*, *Di corsa*, con fusione sulla velocità reale (1,6 / 3,2 / 5,6 m/s) | `AnimationNodeStateMachine` con `BlendSpace1D` |
| Parte superiore | Lanterna alzata, braccio teso, attrezzi | Filtro sulle ossa del busto |
| Azioni singole | Preavviso, scatto della testa, scassinare, uccisione, trasporto del corpo | `OneShot` |
| Aggiunte | Respiro, tremito, inquietudine | Additive |
| Correzioni | Piedi sui gradini, sguardo verso il bersaglio, mano sulla serratura | Modificatori dello scheletro (`LookAtModifier3D` e successivi), da collaudare sulla 4.7.2 |

### 6.2 Eventi del cervello → animazione (R5)

| Evento | Animazione | Vincolo di gameplay |
|---|---|---|
| Preavviso di uno sguardo o di una reazione | Si ferma, alza la lanterna, `?` ocra | Deve stare dentro gli **0,6 s** di D-06: il giocatore legge il pericolo |
| Sguardo spontaneo / scatto | La testa (e il busto) ruota verso il punto | La rotazione visibile segue la rotazione del `GazeComponent` (9 rad/s), non la precede |
| Indagine, perlustrazione | Passo cauto, spazzata della lanterna nei vicoli | La lanterna visiva coincide con la `SpotLight3D` di gioco |
| Inquietudine (livelli di D-07) | Postura più tesa, soste più lunghe | Leggibile senza HUD (D-07b) |
| Allarme | Grido, indica | Coincide con il grido sul `NoiseBus` (CR-034) |

### 6.3 Il personaggio e la percezione

La postura del furtivo abbassa i punti del corpo all'82 % (Guida §20.2). Con lo scheletro vero (CR-033) i punti si agganciano alle ossa: la posa animata **è** il contratto. Serve uno scenario che confronti, per ogni andatura, l'altezza delle ossa con la tabella di `PerceptionRules.Body`; se cambia, il banco si rimisura e il nuovo numero si accetta esplicitamente (G7).

**Determinismo (R4).** L'`AnimationTree` usa il passo fisico come tempo; nessuna animazione dipende dagli FPS. L'animazione funziona anche senza finestra, quindi le partite di riferimento restano valide nel `verify`.

### 6.4 Prima persona

Braccia separate per la prima persona (stesso scheletro, solo braccia e mani), con le azioni che contano: serratura (CR-004), uccisione (CR-005), trasporto, cadavere che gira la testa (CR-003).

---

## 7. Transizioni, regia e filmati in-engine

| Elemento | Oggi | Proposta |
|---|---|---|
| Cambio scena | Nero in 0,7 s | **Libreria di transizioni** (shader `canvas_item`): *cucitura* (lo schermo si chiude con punti pallidi, motivo ricorrente), *inchiostro* (una macchia che si allarga), *sudario* (un telo chiaro). `SceneRouter.GoTo` riceve il tipo di transizione; il nero resta quello predefinito |
| Isometrica → prima persona | Istantaneo | Tre tempi: avvicinamento della camera ortografica, breve dissolvenza nella vignettatura, prima persona. Durata dichiarata e misurata (R7) |
| Rotazione della camera | Inseguimento morbido dello yaw | Invariata |
| Filmati | `IntroShot` con quattro marcatori e SmoothStep | **Sequenze come dati**: una timeline (`AnimationPlayer`) che muove marcatori di inquadratura, attori, sottotitoli, audio ed eventi. `IntroShot` diventa un caso particolare |
| Momenti scritti nel livello | Codice in `PrologueLevel` | Componente `ScriptedBeat` nel kit di livello (CR-014): un trigger avvia una sequenza (il cadavere che gira la testa, la trappola della ronda) |
| Filmati tra i capitoli | — | In-engine (ADR-003), con cartello, narrazione e la stessa libreria di transizioni |

**Camera.** Il sistema di inquadrature resta codice nostro in C# (D-27): `CameraRig` per il gioco, una «regia» di priorità per i momenti scritti e i filmati. Un componente aggiuntivo esterno non serve (G11).

---

## 8. Subagenti specializzati

Si aggiungono a `gameplay-ia`, `kit-di-livello` e `qualita` quando parte la milestone che li richiede (Roadmap §6: agenti nuovi all'avvio di M2 e M3). Il PM scrive la definizione in `.claude/agents/<nome>.md` nello stesso task che li introduce. Regole comuni a tutti: worktree proprio, branch `sub/m<n>.<k>/<agente>-<p>`, briefing con le righe del Changelog, `verify` verde, nessuno strumento nuovo senza scheda approvata, nessuna decisione: se serve una scelta si fermano e la scrivono nel rapporto.

| Subagente | Perimetro | Possiede | Non tocca | Contatti | Prima milestone |
|---|---|---|---|---|---|
| **`resa-grafica`** | Shader, materiali base, luci e ambiente, nebbia, post-processo, sagome e tagli, livelli di qualità | `shared/render/`, preset d'ambiente dei livelli, CR-001 (parte grafica), CR-039 (scena di lookdev), CR-040, CR-047, CR-048 | `Actors`, `Senses`, `Rules` | `gameplay-ia` per R1–R3; `qualita` per sonde e budget | M2 (CR-001) |
| **`asset-3d`** | Pipeline Blender → glTF → Godot, script di Blender, kit modulare, graybox articolati, oggetti di scena, validatore degli asset | `art/`, `shared/art/`, importazione, CR-041, CR-042, CR-043, parte di CR-044 | Logica di gioco, scene dei livelli (solo i moduli) | `kit-di-livello` per collider e moduli (R6); `animazione` per lo scheletro | M2 (CR-042 prima parte) |
| **`animazione`** | `AnimationTree`, librerie di animazioni, retargeting, eventi → animazione, modificatori dello scheletro, braccia in prima persona | `shared/animation/`, CR-045, aggancio ossa di CR-033 (con `gameplay-ia`) | Cervelli e regole (ascolta gli eventi, non li emette) | `gameplay-ia` per eventi e punti percepibili (R4, R5) | M3 |
| **`regia`** | Transizioni, passaggio alla prima persona, sequenze, filmati in-engine, momenti scritti | `shared/cinematics/`, `frontend/intro/`, CR-046 | Gameplay e IA; il testo della sceneggiatura (lo decide il committente) | `kit-di-livello` per `ScriptedBeat`; `resa-grafica` per luci dei filmati | M2 (CR-046 prima parte) |
| `qualita` (esistente, esteso) | In più: validatore degli asset nel `verify`, budget di rendering, regressione visiva con immagini di riferimento | CR-048 (misure), CR-049 | — | Tutti | M2 |

**Che cosa serve sul PC del committente.** `asset-3d` richiede Blender (scheda d'adozione all'avvio di M3, D-19; per il kit in blockout di M2 basta Godot). Le verifiche visive (sonde di CR-040, regressione di CR-049) girano dove c'è una scheda video: il PC del committente. Nel container del PM gira solo la parte senza finestra.

**Chi fa che cosa tra persone e agenti (D-20, proposta mista).** I subagenti producono tutto ciò che è geometrico, procedurale o tecnico: graybox articolati, moduli del kit, shader, animazioni di base riadattate, transizioni. Gli asset liberi **CC0** coprono riempitivi e materiali. Il committente, o un artista se lo deciderà, produce i pezzi d'autore: protagonista, guardia, Negromante, ritratti illustrati.

---

## 9. Software: ipotesi

Nessuno è adottato. Ciascuno richiede la sua scheda (Registro §1.1) quando arriva il task. Tutti rispettano la regola del committente: **nessuna possibilità di addebito**.

| Bisogno | Candidato | Licenza e costo | Proposta | Quando |
|---|---|---|---|---|
| Modellazione, rigging (Rigify), animazione, esportazione glTF, automazione senza finestra | **Blender 5.2 LTS** | GPL, gratuito; i file prodotti sono nostri. Supportato fino a luglio 2028 | **Adottare** con scheda all'avvio di M3 (versione LTS fissata) | M3 (prove in pre-produzione) |
| Materiali procedurali, texture di tratteggio, atlanti | **Material Maker** (1.8) | MIT, gratuito; costruito con Godot | Adottare se lo shader a mano non basta per le texture di tratteggio | M3 |
| Ritratti illustrati, texture dipinte | **Krita** | GPL, gratuito | Adottare per i ritratti | M3 |
| Asset di riempimento e materiali | **Kenney, Quaternius, Poly Haven, ambientCG** | CC0, nessun account | Sorgenti ammesse previa verifica della licenza di ogni pacchetto, registrate in `art/CREDITS.md` | M2–M3 |
| Animazioni umanoidi di base | Librerie **CC0** (per esempio di Quaternius); **Mixamo** | CC0 gratuito; Mixamo gratuito ma proprietario e con account Adobe | CC0 come base (D-25); Mixamo solo se il committente accetta un servizio proprietario | M3 |
| Validazione dei file glTF | **glTF Validator** di Khronos | Open source, gratuito | Facoltativo: il validatore C# del progetto copre i nostri vincoli | M3 |
| Camera a priorità (stile Cinemachine) | Phantom Camera | MIT, gratuito, in GDScript | **Non serve** (G11): la regia è codice C# nostro (D-27) | — |
| Animazione assistita | Cascadeur | Ha piani a pagamento | **Escluso** per la regola sugli addebiti | — |
| Pittura 3D | ArmorPaint | Sorgente libero, eseguibili a pagamento | **Escluso** | — |
| Archiviazione dei `.blend` | Git LFS | Quote a pagamento | **Escluso**: git normale (§5) | — |
| Motion capture da video | FreeMoCap | AGPL, gratuito | Idea non prioritaria per le animazioni d'autore | Dopo M3 |

Le funzioni del motore (Forward+, `LightmapGI`, nebbia volumetrica, `Decal`, `CompositorEffect`, `AnimationTree`, retargeting umanoide, modificatori dello scheletro, `AnimationPlayer`) coprono rendering, animazione e regia senza componenti aggiuntivi.

---

## 10. Piano per milestone

### 10.1 Pre-produzione, adesso (senza codice)

Mentre il Team Leader chiude M1, il PM e il committente preparano ciò che sblocca M2 e M3. Nessun branch di codice.

1. **Decisioni** D-20, D-23, D-24, D-28 (§11), con una tavola di riferimento visiva che il PM prepara per D-23.
2. **Bibbia visiva v0** (`design/03-bibbia-visiva.md`): palette, tratteggio, luce, silhouette, regole R1–R8, esempi.
3. **Hardware di riferimento** (D-28): scheda video, risoluzione e frequenza del monitor del committente, per fissare i budget.
4. Facoltativo: il committente installa Blender 5.2 LTS per valutarlo, in vista della scheda di M3.

### 10.2 Distribuzione delle voci

| Milestone | Voci del fronte D | Subagenti | Dipende da |
|---|---|---|---|
| **M2 · Prologo completo** | CR-001 (sagoma e tetti, D-01) · CR-046 prima parte (transizioni, prima persona, sequenze, `ScriptedBeat`) · CR-042 prima parte (kit modulare in blockout con le misure definitive) · CR-040 prima parte (controllo statico delle luci) · CR-049 (immagini di riferimento) | `resa-grafica`, `regia`, `asset-3d`, `qualita` | D-01, D-11, D-24, D-27; CR-014 (M1.8) |
| **M3 · Corpi veri** | CR-039 (bibbia e lookdev) · CR-041 (pipeline) · CR-043 (graybox articolato) · CR-033 (punti alle ossa) · CR-045 (animazione) · CR-044 (protagonista e guardia, epica CR-019) · CR-042 seconda parte (modelli veri del kit) · CR-047 prima parte (atmosfera) · CR-040 seconda parte (sonde visive) · CR-048 (budget e qualità) | tutti e quattro più `gameplay-ia` e `qualita` | D-19, D-20, D-23, D-25, D-26, D-28; Blender adottato |
| **M4 · Bestiario** | Modelli e animazioni di mercenario, berserk, zombie, Negromante e demoni; CR-047 seconda parte (evocazioni, soprannaturale) | `asset-3d`, `animazione`, `resa-grafica` | M3 |
| **M5 · Prodotto** | Livelli di qualità nel menu opzioni (NTH-001), uscita HDR, accessibilità visiva (NTH-002), modalità foto (NTH-008) | `resa-grafica`, `qualita` | M3 |

### 10.3 Ordine dei task di M3 (bozza)

```mermaid
flowchart LR
    T1["M3.1 Bibbia visiva<br/>e lookdev · CR-039"] --> T6
    T2["M3.2 Pipeline asset<br/>CR-041"] --> T3["M3.3 Graybox articolato<br/>CR-043 + CR-033"]
    T3 --> T4["M3.4 Animazione<br/>CR-045"]
    T3 --> T5["M3.5 Protagonista e guardia<br/>CR-044"]
    T4 --> T5
    T2 --> T6["M3.6 Kit definitivo, prologo vestito<br/>CR-042 · CR-047 · CR-040"]
    T5 --> T7["M3.7 Budget e qualità<br/>CR-048 · banco rimisurato"]
    T6 --> T7
```

| Corsia | Task | In parallelo con |
|---|---|---|
| Stile e luce (`resa-grafica`) | M3.1 → M3.6 | M3.2…M3.5 |
| Asset (`asset-3d`) | M3.2 → M3.3 → M3.5 | M3.1, M3.4 |
| Animazione (`animazione`) | M3.4 | M3.6 |
| Contratto di gioco (`gameplay-ia`, `qualita`) | M3.3 (punti alle ossa), M3.7 | — (cambiano le partite) |

M3.3 e M3.7 sono **cambi di gameplay**: le ossa spostano i punti percepibili, quindi partite rigenerate, banco rimisurato per difficoltà (D-22) e playtest del committente.

---

## 11. Decisioni

| Id | Decisione | Opzioni | Raccomandazione | Quando |
|---|---|---|---|---|
| **D-20** | Chi produce modelli, animazioni e suoni | (a) il committente; (b) artista esterno; (c) asset acquistati; (d) misto | **(d) misto senza acquisti:** subagenti per geometria, kit, shader, animazioni riadattate; CC0 per i riempitivi; committente o artista per protagonista, guardia, Negromante e ritratti | Prima di M3 |
| **D-23** | Linguaggio visivo dell'incisione | (a) tratteggio a schermo intero in post-processo; (b) tratteggio nei materiali, guidato dalla luce, più una finitura leggera a schermo; (c) solo low-poly piatto e nebbia | **(b)**: il tratteggio segue la luce di gioco (R1), il personaggio resta leggibile (R3); (a) sporca il personaggio e i bordi, (c) rinuncia all'identità | Pre-produzione |
| **D-24** | Griglia del kit modulare | (a) 1 m; (b) 2 m in pianta, 3 m per piano; (c) libera | **(b)** con sotto-griglia di 0,5 m: case medievali leggibili, vicoli stretti possibili, misure che `kit-di-livello` e la navigazione rispettano | Inizio M2 |
| **D-25** | Fonte delle animazioni | (a) tutte fatte a mano in Blender; (b) librerie CC0 riadattate allo scheletro umanoide; (c) Mixamo; (d) motion capture | **(b) per la locomozione e le azioni comuni, (a) per quelle d'autore** (preavviso con la lanterna, cucitura, uccisione) | Inizio M3 |
| **D-26** | Luce indiretta | (a) solo luci dinamiche; (b) `LightmapGI` precalcolata per lo statico con tetto; (c) GI dinamica (SDFGI o VoxelGI) | **(b)**: stabile, economica, coerente con il sensore se ha un tetto (R2); (c) costa e può illuminare il buio | Inizio M3 |
| **D-27** | Regia e camera | (a) codice C# nostro su `AnimationPlayer`; (b) componente aggiuntivo (Phantom Camera) | **(a)**: G11, C#, determinismo; `IntroShot` è già un primo sistema | Inizio M2 |
| **D-28** | Hardware e qualità di riferimento | Scheda video, risoluzione, frequenza obiettivo | **Il PC del committente a 1080p e 60 fps** come minimo garantito, con margine; da confermare con i dati della macchina | Pre-produzione |

D-01 (edifici che coprono: raccomandata sagoma più tetti che si scoperchiano) e D-11 (storyboard degli interni) restano nel Piano per l'inizio di M2.

---

## 12. Rischi

| Rischio | Effetto | Mitigazione |
|---|---|---|
| La grafica vera rende visibile un buio che il sensore considera illuminato (o il contrario) | Il giocatore si sente tradito | R1, R2, CR-040; scena di lookdev con sonde |
| Il tratteggio rende illeggibile il personaggio o l'ambiente | Si gioca peggio | D-23 (b); contorno del personaggio (R3); playtest sulla scena di lookdev prima di vestire il prologo |
| Le ossa spostano i punti percepibili | La difficoltà cambia | G7: banco rimisurato, accettazione esplicita del nuovo numero (M3.3) |
| Animazioni che anticipano o ritardano il preavviso | Il preavviso di 0,6 s non si legge più | Tabella §6.2, scenario sui tempi degli eventi |
| Produzione dei personaggi d'autore lenta | M3 si blocca | D-20; graybox articolati che reggono il gameplay intanto; kit e shader in parallelo |
| Budget superato nelle scene con molte guardie | Scatti | R8, CR-048 sullo scenario di carico di CR-035 |
| Funzioni nuove della 4.7 instabili | Lavoro rifatto | Collaudo nella scena di lookdev prima dell'adozione |

---

## 13. Prossimi passi

1. Il committente decide D-20, D-23, D-24, D-28 (e conferma D-26, D-27, D-25 quando servono).
2. Il PM prepara la tavola di riferimento per D-23 e la bibbia visiva v0.
3. Alla chiusura di M1 e alla definizione di M2: ordini di lavoro per `resa-grafica` (CR-001), `regia` (CR-046 prima parte) e `asset-3d` (CR-042 prima parte), con le definizioni dei subagenti in `.claude/agents/`.
4. All'avvio di M3: scheda d'adozione di Blender 5.2 LTS (e di Material Maker e Krita, se servono), task M3.1…M3.7.
