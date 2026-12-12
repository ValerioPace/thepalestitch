# The Pale Stitch — Bibbia visiva v0 e pipeline procedurale

Documento di design n. 3 del 12 dicembre 2026, **bozza v0** del PM per la pre-produzione del fronte grafico ([Design n. 2](02-resa-grafica-animazione-regia.md) §10.1). Applica le decisioni del 12 dicembre 2026: **D-23** (tratteggio nei materiali guidato dalla luce di gioco), **D-24** (griglia 2 m / 3 m, sotto-griglia 0,5 m), **D-20** (prima il codice aperto e procedurale), **D-27** (regia in C# nostro), **D-28** (PC del committente come riferimento), **D-01** (sagoma e tetti che si scoperchiano). Le regole R1–R8 del Design n. 2 §2 valgono per ogni riga.

Le voci marcate **[proposta]** si confermano nella revisione della scena di lookdev (§6), non prima: lo stile si giudica guardandolo.

---

## 1. Il principio

Un'incisione notturna: la luce è poca, calda e piccola; tutto il resto è notte tratteggiata. **Il tratteggio è l'ombra e l'ombra è il gameplay**: più tratteggio sul personaggio, più è nascosto, perché la densità del tratto viene dallo stesso valore che legge il `LightSensor` (R1). Chi guarda lo schermo capisce dove nascondersi senza leggere l'HUD.

## 2. Palette [proposta]

| Ruolo | Colore | Uso |
|---|---|---|
| Notte (fondo) | `#0d0f12` → `#1b1f26` | Cielo, ombre profonde, interni bui |
| Luna | `#7f8ea3` (blu-grigio) | Luce direzionale, contorni dei tetti |
| Osso | `#d9d2c0` | Testo, carta, punti di cucitura, highlights del personaggio |
| Fiamma | `#e0a050` → `#b8642a` | Torce, lanterne, candele: le **pozze di pericolo** |
| Sangue rappreso | `#6e1414` | Interfaccia, sangue, dettagli rari |
| Ottone spento | `#8a7444` | Metalli, interfaccia di sapore |
| Verde malato | `#6f8f4a` | **Solo** soprannaturale: punti cuciti che reagiscono, cripta, Negromante |
| Pietra e legno | 4 toni desaturati per materiale | Architettura nell'atlante di palette (256 px) |

Regola: nessun colore saturo fuori da fiamma e verde malato. La luce più chiara della scena è sempre una luce di gioco.

## 3. Tratteggio guidato dalla luce (D-23)

- **Shader di superficie** (`shared/render/hatch.gdshader` [proposta]): tre livelli di tratteggio incrociato in coordinate di schermo stabilizzate sul mondo (niente «nuotata» quando la camera si muove), scelti dalla luminanza della luce ricevuta. Le soglie dei livelli sono **le stesse** del sensore: buio pieno (salienza < 0,10) tratteggio fitto, penombra (0,10–0,30) medio, luce (≥ 0,30) nessun tratto.
- **Finitura leggera a schermo**: grana di carta e una vignettatura debole; mai un tratteggio a schermo intero che sporchi il personaggio (alternativa scartata in D-23).
- **Personaggio** (R3): tratteggio più rado e un contorno sottile color osso a 1 px, che si spegne solo in luce piena. Si stacca dal fondo senza sembrare illuminato.
- **Guardie**: stesso shader del mondo, segno sopra la testa nello stile della cucitura.
- **Sagoma attraverso i muri (D-01)**: secondo passaggio senza test di profondità, contorno osso tratteggiato al 40 %; non porta mai informazione di luce (non dice se sei visibile).
- **Tetti che si scoperchiano (D-01)**: negli interni tetto e piano superiore svaniscono con una dissolvenza a punti di cucitura in 0,25 s; i loro collider restano.

## 4. Forme e kit procedurale (D-20, D-24)

**Prima il codice.** I primi asset si generano in Godot, in C#, senza programmi esterni:

| Elemento | Come si genera [proposta] | Budget (Design n. 2 §3.2) |
|---|---|---|
| Moduli del kit (muro, angolo, porta, finestra, tetto spiovente, trave, scala, pavimento) | Generatore in `tools/` o `dev/` che scrive `ArrayMesh` sfaccettate con varianti da seme (smussi, blocchi di pietra irregolari, travi storte), salvate come risorse `.mesh` versionate | ≤ 600 triangoli, griglia 2 m / 3 m, sotto-griglia 0,5 m |
| Oggetti di scena (casse, barili, carro, balle di lana) | Stesso generatore, primitive sfaccettate e deformate | ≤ 300 / ≤ 1.500 |
| Personaggi | Graybox articolato a segmenti (CR-043) generato da codice sullo scheletro umanoide di Godot; prima della scelta di un modellatore | 3.000–6.000 |
| Texture | Atlante di palette generato da codice; texture di tratteggio generate (rumore + righe), ripetibili | — |
| Effetti | `GPUParticles3D` e shader di Godot: nebbia di zona, braci, polvere | costo misurato (R8) |

Collider sempre semplici e propri del modulo (R6), mai dalla mesh visiva; la mesh visiva vive nella scena `*_visual.tscn` (D-30, regola 3).

**Quando si passa a Blender o ad altro.** Solo con un obiettivo che il procedurale non raggiunge, scritto prima: per esempio i volti della «regola del volto», il protagonista in prima persona, il Negromante, animazioni d'autore. Ogni adozione ha la sua scheda nel [Registro degli strumenti](../tech/TOOLCHAIN.md).

## 5. Luce, nebbia, camera

- **Luci di gioco = luci visibili** (R1, R2): ogni luce sopra soglia in un'area giocabile è nel gruppo `stealth_light`; nessuna luce decorativa che illumini il buio. Controllo statico nel `verify` (CR-040).
- **Luce indiretta**: nessuna GI dinamica; la scelta di `LightmapGI` con tetto (D-26) si fa all'inizio di M3.
- **Nebbia di zona**, mai uniforme: volumi per vicoli, paludi e fogne; densità che non supera il contrasto tra pozza e notte.
- **Camera** isometrica ortografica; passaggio alla prima persona in tre tempi con durata dichiarata (R7, CR-046), in C# nostro (D-27).

## 6. Hardware e budget (D-28)

Riferimento: **PC del committente, RTX 3060, monitor a 144 Hz**, risoluzione da confermare (dichiarata «1900×1600»). Obiettivo minimo 60 fps alla risoluzione nativa nelle scene di gioco, 144 fps come meta nelle scene leggere. Budget di partenza [proposta], da misurare con lo scenario di carico (CR-035, CR-048): resa ≤ 8 ms GPU nel prologo vestito, ≤ 300.000 triangoli visibili, ≤ 8 luci con ombre per inquadratura.

## 7. Scena di lookdev: come si approva lo stile

Una scena in `dev/` (CR-039): un vicolo con torcia, lanterna della guardia, luna, nebbia; il personaggio in tre andature e tre condizioni di luce; un muro che lo copre (sagoma) e una casa con tetto che si scoperchia. Il committente la gira con F6 e approva o chiede modifiche; solo allora le **[proposte]** di questo documento diventano regole. Criterio misurabile: in ogni punto della scena la densità del tratto cresce quando il sensore misura meno luce.

## 8. Che cosa manca alla v1

- Tavola di riferimento visiva (immagini di incisioni, xilografie e illustrazioni notturne di pubblico dominio).
- Esito della scena di lookdev e conferma della palette.
- Risoluzione esatta del monitor del committente.
