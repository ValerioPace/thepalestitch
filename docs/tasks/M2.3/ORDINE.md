# Ordine di lavoro M2.3 · Prologo vestito e interni visibili

| | |
|---|---|
| Stato | **Approvato** il 13 dicembre 2026 con le scelte S2–S4 del §10 e la revisione 1 (in fondo): **il PM riscrive i §4.2–§4.4 secondo la revisione prima di creare il task**. Poi *Approvato, in attesa dell'apertura di M2* ([ciclo di vita](../../MILESTONES.md)); il PM lo rivede dopo l'approvazione dello stile in M2.1 |
| Milestone | M2 · Prologo completo — [piano dei task](../M2/PIANO.md) |
| Voci del backlog | CR-001 (sagoma e tetti, D-01), CR-042 prima parte (kit in blockout con le misure definitive, nella scena visiva), CR-040 prima parte (controllo statico delle luci), CR-049 (immagini di riferimento) |
| Decisioni applicate | D-01, D-20, D-23, D-24, D-28, D-30 (regola 3); [Design n. 3](../../design/03-bibbia-visiva.md) nella versione approvata alla fine di M2.1 |
| Branch del task | `task/m2.3-prologo-vestito`, creato dal PM da `milestone/m2-prologo-completo` dopo il merge di M2.2; casa (M2.4) e trappola (M2.5) sono già nella milestone (fase 2 del piano) |
| Corsia | **Resa** · Team Leader C |
| Branch dei passi | `sub/m2.3/<agente>-<passo>`, più `sub/m2.3/team-leader` per il rapporto |
| Tipo | **Partite identiche**: cambia solo la scena visiva |
| Modalità | Sequenziale, con il gruppo A in parallelo |
| Stima | 4 giornate |

## 1. Obiettivo

Portare lo stile approvato in M2.1 nel prologo intero: i **moduli generati** e il **tratteggio guidato dalla luce** al posto dei blocchi grigi, un **ambiente notturno** unico per il livello, la **sagoma** del personaggio dietro i muri e i **tetti e piani che si scoperchiano** entrando nella casa del mercante (D-01). Insieme, i due controlli che impediscono alla grafica di mentire al giocatore: la **coerenza delle luci** nel `verify` (R1, R2) e le **immagini di riferimento** per la regressione visiva. Adesso perché la casa (M2.4) e la trappola (M2.5) si giocano negli interni, e senza D-01 la camera isometrica non li mostra.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Strada, cortile e casa con i moduli sfaccettati e il tratteggio: fitto nel buio, rado in penombra, assente nelle pozze delle torce | Partita completa |
| Il personaggio dietro un muro o una casa: sagoma tratteggiata color osso, che non dice se è in luce | Playtest nei vicoli |
| Entrando nella casa il tetto svanisce con i punti di cucitura in 0,25 s; salendo al primo piano svanisce il sottotetto, e al piano terra il primo piano | Playtest; *Debug › Collisioni visibili* per vedere che i collider restano |
| Il `verify` che fallisce se una luce visibile illumina un'area giocabile senza essere una luce di gioco | Rapporto (collaudo con una luce di prova) |
| Le immagini di riferimento del prologo e il comando che le confronta sul suo PC | Rapporto: comando, immagini, tolleranza |
| Tempi di resa del prologo vestito sul suo PC | Rapporto, contro il budget di D-28 |

**Non cambia:** collider, aree, luci di gioco, marcatori, area raggiungibile, percorsi delle guardie, partite di riferimento, banco. La gemma di luce dell'HUD resta il riferimento (R3).

## 3. Prima di cominciare

Passo 1, `qualita`, sulla punta del task:
- `verify` completo; `prologue_reachability` (area e punti, più l'immagine della mappa salvata per il confronto a vista);
- tempi di resa del prologo in graybox sul PC del committente, con lo scenario di misura di M2.1 esteso al prologo (fps, ms GPU, chiamate di disegno, triangoli visibili) in cinque inquadrature fisse: vicolo, strada con la guardia, cortile, fondaco, studio;
- inventario delle luci della scena di gioco e della scena visiva del prologo (tipo, gruppo, energia, raggio).

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Misure del «prima» | `qualita` | — | task | `sub/m2.3/qualita-1` | `dev/RenderScenarios.cs` (nuovo), blocco `// M2.3` di `dev/Scenarios.cs` |
| 2 | Strada e cortile vestiti; ambiente del prologo | `resa-grafica` | A | task | `sub/m2.3/resa-grafica-2` | `levels/prologue/prologue_visual.tscn` (nodi `World/*` della strada e del cortile, `Surfaces/*`, `Torches/*`, `Environment`), `shared/render/environments/` (nuova), `shared/render/modules/` |
| 3 | Controllo statico delle luci (CR-040 prima parte) | `qualita` | A | task | `sub/m2.3/qualita-3` | `tests/…/LightCoherenceTests.cs` (nuovo), `dev/RenderScenarios.cs` |
| 4 | Casa vestita a piani tagliabili; tetti e piani che si scoperchiano | `resa-grafica` | B | `sub/m2.3/resa-grafica-2` | `sub/m2.3/resa-grafica-4` | `prologue_visual.tscn` (nodi della casa), `shared/render/interiors/` (nuova) |
| 5 | Sagoma del personaggio nel prologo | `resa-grafica` | B | `sub/m2.3/resa-grafica-4` | `sub/m2.3/resa-grafica-5` | `shared/render/silhouette/` (da M2.1), `prologue_visual.tscn` (un nodo) |
| 6 | Immagini di riferimento (CR-049), misure finali, verifica | `qualita` | — | task con 2–5 uniti | `sub/m2.3/qualita-6` | `tools/visual-regression.ps1` (nuovo), `dev/visual_golden/` (nuova), `dev/RenderScenarios.cs` |

Il Team Leader unisce nel task nell'ordine dei numeri (D-29). Se nel frattempo M2.7 (tetti) entra nella milestone, il PM dà l'ordine di sincronizzazione in `STATO.md` e il passo 4 assorbe anche i blocchi grigi dei tetti (`levels/prologue/roofs_graybox_visual.tscn`).

### 4.1 Passo 2 · Strada e cortile vestiti

- Ogni corpo di `World` della scena di gioco ha nella scena visiva il suo nodo con lo stesso nome (convenzione di M1.8, Guida §23.5): lì la `MeshInstance3D` a blocchi diventa uno o più moduli generati da M2.1 (resa in `shared/render/modules/`, definizioni in `shared/level_kit/modules/`), allineati alla griglia di D-24, che coprono **esattamente** la sagoma del collider: niente parti visive che sporgono oltre il collider più di 0,25 m, niente buchi visivi dove c'è un collider (R6). Le differenze di sagoma oltre la tolleranza vanno nel briefing, non si correggono spostando i collider.
- Materiali: lo shader di tratteggio di M2.1 (`shared/render/`), con l'atlante di palette; superfici (`Surfaces/*`) con il tratteggio più una tinta per materiale (paglia, ghiaia, lana, assi).
- Fiamme delle torce come in M2.1; nessuna luce nuova nella scena visiva che illumini un'area giocabile sopra la soglia del §4.2.
- `shared/render/environments/prologue_night.tres`: ambiente notturno della bibbia (tonemapping, glow contenuto, nebbia di zona solo se già approvata nel lookdev), istanziato nel nodo `Environment` della scena visiva.

### 4.2 Passo 3 · Coerenza delle luci (CR-040 prima parte)

`LightCoherenceTests`, statico, legge i `.tscn` di `levels/`:
- ogni `OmniLight3D` e `SpotLight3D` della **scena di gioco** è nel gruppo `stealth_light`; la `DirectionalLight3D` della luna è unica e sta nella scena di gioco;
- nella **scena visiva** nessuna `DirectionalLight3D`; ogni `OmniLight3D`, `SpotLight3D` o `AreaLight3D` ha `light_energy × range` sotto la **soglia decorativa** (proposta 1,0, cioè una candela debole a 1 m; S2), oppure sta fuori dalle aree giocabili, cioè a più del suo raggio da ogni punto calpestabile della mappa di raggiungibilità salvata dal passo 1;
- **nessuna luce emissiva o ambiente** sopra la soglia: `ambient_light_energy` dell'ambiente ≤ 0,15 e nessun materiale con emissione sopra 1,0 nella scena visiva (R2).

Collaudo nel briefing: una `OmniLight3D` forte aggiunta per prova alla scena visiva fa fallire il test; tolta, verde.

Sonda dal vivo (non statica, solo sul PC del committente): in 20 punti della strada e del cortile, il livello di tratteggio sotto il personaggio e la salienza del `LightSensor` concordano, come in M2.1 (A2 di quell'ordine).

### 4.3 Passo 4 · Casa e interni visibili (D-01)

- Contratto usato: **`InteriorZone`** di M2.4 (eventi C# `Entered`/`Exited` con l'id dell'edificio e del piano), nella scena di gioco; la corsia Resa la ascolta, non la modifica.
- Nella scena visiva la casa del mercante è divisa in gruppi per piano: `House/Ground`, `House/First`, `House/Attic`, `House/Roof`. Un nodo `InteriorReveal` (`shared/render/interiors/`) riceve gli eventi della zona e dissolve con i punti di cucitura in **0,25 s** (Design n. 3 §3) i gruppi sopra il piano in cui si trova il personaggio: tetto e sottotetto entrando al piano terra; tetto e sottotetto al primo piano; ricompaiono uscendo.
- La dissolvenza è uno shader del materiale (soglia su un rumore a punti in spazio mondo), **mai** `Visible = false` sui nodi di gioco: i collider restano dove sono; l'`InteriorReveal` non tocca nulla fuori dalla scena visiva.
- Le guardie dentro la casa si vedono quando il piano in cui stanno è scoperto; se sono a un piano coperto, nulla di nuovo: niente sagome di guardie in M2 (sarebbe informazione in più per il giocatore, decisione di gameplay non presa).
- Tempo: la dissolvenza avanza in `_Process` con il tempo dell'interfaccia; non tocca la simulazione.

### 4.4 Passo 5 · Sagoma del personaggio

- La sagoma di M2.1 (secondo passaggio senza test di profondità, contorno osso tratteggiato al 40 %) si applica al manichino del giocatore **a runtime** da un nodo `SilhouetteApplier` nella scena visiva del prologo, che trova il personaggio con `CameraRig.Current` e assegna il `material_overlay` alle sue mesh. Nessuna modifica a `shared/player/` (`Mannequin.tscn`, `Player.tscn`).
- R3: la sagoma ha sempre lo stesso aspetto, in luce come in ombra; non si mostra quando il personaggio è già visibile (test di profondità nel secondo passaggio invertito).

### 4.5 Passo 6 · Immagini di riferimento e misure finali

- `tools/visual-regression.ps1`: avvia Godot **con finestra** sul PC del committente, porta la camera nelle cinque inquadrature fisse del passo 1 più due a metà della dissolvenza del tetto e due a metà di una transizione di M2.2, salva PNG in `verify-report/visual/` e li confronta con `dev/visual_golden/` (differenza media per pixel ≤ 2 %, nessun blocco 16×16 oltre il 10 %; S3). Parametro `-Update` per rigenerarle quando un cambio visivo è voluto, come le partite di riferimento. Il `verify` senza finestra **non** lo esegue; nel container del PM non gira (niente scheda video).
- Misure finali nelle stesse inquadrature del passo 1 e confronto con il budget di partenza di D-28: ≥ 60 fps a 1920×1080 ovunque, 144 fps come meta nelle inquadrature leggere, ≤ 8 ms GPU, ≤ 300.000 triangoli visibili, ≤ 8 luci con ombre per inquadratura.
- `prologue_reachability` identico al passo 1 (area, punti e immagine della mappa).

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| `levels/prologue/prologue_visual.tscn` (da questo task è della corsia Resa, piano S2), `shared/render/**` (comprese le nuove varianti visive dei moduli in `shared/render/modules/`, generate con il generatore di M2.1, piano S3), `levels/prologue/roofs_graybox_visual.tscn` (se M2.7 è nella milestone), `tools/visual-regression.ps1`, `dev/visual_golden/**`, `dev/RenderScenarios.cs`, blocco `// M2.3` di `dev/Scenarios.cs`, test nuovi, Guida (sezione «Resa» e §23.5) | La scena di gioco del prologo, `PrologueLevel.cs`, `shared/level_kit/**` (compresi `InteriorZone` e le definizioni dei moduli: si usano), `shared/actors/`, `shared/rules/`, `shared/senses/`, `shared/player/`, `shared/ui/`, `shared/cinematics/` (si usa), `project.godot`, `dev/golden/`, `dev/PlayabilityBench.cs` |

**Proprietà.** Resa possiede la scena visiva del prologo e i moduli generati. Usa senza modificarli `InteriorZone` (M2.4), le transizioni (M2.2), `CameraRig.Current`.

**Dividendo.** Il prologo nello stile del gioco, su cui M2.5, M2.7 e M2.8 fanno i loro playtest; `InteriorReveal` riusabile per ogni edificio del capitolo 1 (M4); `LightCoherenceTests` e la regressione visiva che proteggono ogni livello futuro; le misure di resa da cui partono CR-048 e M3.

**Partite di riferimento.** Identiche seme per seme.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde: 0 avvisi, tutti i test, nessuna riga `ERROR`/`WARNING` | `tools\verify.ps1` |
| A2 | Partite di riferimento identiche seme per seme | `verify` |
| A3 | Area raggiungibile e punti irraggiungibili identici; nessun collider spostato | `prologue_reachability`, diff della scena di gioco vuoto |
| A4 | Nessuna luce visibile illumina un'area giocabile senza essere luce di gioco; ambiente ed emissioni sotto il tetto | `LightCoherenceTests`, collaudo del passo 3 |
| A5 | Tratteggio e sensore concordano in 20 punti del prologo | sonda dal vivo, rapporto |
| A6 | Tetti e piani svaniscono e ricompaiono come al §4.3 in 0,25 s; collider intatti | scenario `interior_reveal`, playtest |
| A7 | Sagoma del personaggio uguale in luce e in ombra; non presente quando il personaggio è visibile | scenario e playtest |
| A8 | Immagini di riferimento create; il confronto passa sulla punta del task e fallisce con un cambio di prova | `tools\visual-regression.ps1`, rapporto |
| A9 | Budget di D-28 misurato nelle cinque inquadrature; scostamenti dichiarati | rapporto |
| A10 | Nessun programma o asset esterno (D-20, G11) | revisione del diff |

## 7. Documentazione

Guida: sezione «Resa» (vestire un livello, `InteriorReveal`, sagoma, regressione visiva) nei passi 2, 4 e 6; §23.5 (convenzioni della scena visiva) nel passo 2; §29 (che cosa il `verify` controlla delle luci, che cosa resta alla regressione sul PC) nei passi 3 e 6. Architettura: nessun ADR nuovo se `InteriorZone` resta com'è uscito da M2.4. Righe del Changelog nei briefing; proposte per il Backlog (CR-001 chiusa, CR-040 prima parte, CR-042 prima parte, CR-049) nel rapporto.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- un modulo non copre il suo collider entro la tolleranza e servirebbe spostare il collider: è level design, ci si ferma;
- la coerenza tratteggio/sensore fallisce in un punto: si scrive il punto e i due valori; nessuna soglia si ritocca per farlo passare;
- `InteriorZone` non dice abbastanza (per esempio manca il piano): ci si ferma, il contratto lo cambia la corsia Livelli;
- il prologo vestito scende sotto 60 fps in un'inquadratura: si consegna con la misura e la causa probabile; nessuna riduzione arbitraria della qualità;
- lo stile approvato in M2.1 non regge in un punto del prologo (personaggio illeggibile): ci si ferma con l'immagine, decide il committente.

## 9. Consegna

Branch `sub/…` pushati con i briefing in `docs/tasks/M2.3/sub/`; rapporto in `docs/tasks/M2.3/RAPPORTO.md` su `sub/m2.3/team-leader`, con tempi e token per passo e le attese del PC.

Checklist di playtest proposta: partita completa a 144 Hz; vicoli con la sagoma; entrare e salire nella casa guardando tetti e piani; restare in una pozza di luce e in un angolo buio e confrontare con la gemma dell'HUD; *Debug › Collisioni visibili* nella casa scoperchiata.

## 10. Scelte da approvare

| # | Scelta | Proposta del PM | Alternativa |
|---|---|---|---|
| S1 | Ordine dei passi rispetto alla casa | Superata dal piano (S1 del committente): M2.3 parte con la casa già nella milestone; i passi sono in sequenza senza attese | — |
| S2 | Soglia delle luci decorative nelle aree giocabili | **`energia × raggio` ≤ 1,0**, ambiente ≤ 0,15, emissioni ≤ 1,0 | Nessuna luce decorativa nelle aree giocabili |
| S3 | Tolleranza della regressione visiva | **2 % medio, 10 % per blocco 16×16** | Confronto esatto (fragile tra driver) |
| S4 | Sagome delle guardie ai piani coperti | **No in M2**: sarebbe informazione di gameplay | Sì, con una decisione di gameplay della corsia A |

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
| 13 dicembre 2026 | **Revisione 1** (verifica del 12 dicembre, M-08): (1) **copie «solo ombra»** dei gruppi tagliabili (tetti e piani), mai dissolte, così la luna non entra a schermo in una casa buia per il sensore; A6 esteso con una sonda in 5 punti interni a tetto svanito; (2) `LightCoherenceTests` legge anche le scene di `shared/` e richiede l'**ombra su ogni luce di gioco**; conteggio delle luci con ombre per inquadratura nel passo 1; (3) luce `Presence` del giocatore tolta quando arriva il contorno; (4) la sagoma si applica cercando il personaggio nel gruppo `player` e il suo nodo `Visual` (contratto di M2.9), non con `CameraRig.Current`. S2, S3, S4 approvate | 13 dicembre 2026 (committente, come raccomandato) |
