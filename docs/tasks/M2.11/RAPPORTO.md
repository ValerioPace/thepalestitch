# Rapporto M2.11 · Interni visibili in graybox

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 16 dicembre 2026; S1 approvata il 16 dicembre 2026 (milestone `321d88f`) |
| Branch del rapporto | `sub/m2.11/team-leader` · questo commit |
| Base | `task/m2.11-interni-visibili` a `b59ddb1` |
| Inizio · fine | 16 dicembre 2026, 11:58 UTC · 16 dicembre 2026, 12:35 UTC |
| Esito del verify | **VERIFY: GREEN** su `26dad68` (= `9de9986`, passi 1–3 uniti, più il registro dei turni): 576 test (48 d'architettura), 535 controlli negli scenari, partite identiche; un avviso Jolt tollerato (Godot #110724) |

Team Leader C, sessione cloud Linux (D-38). **Senza strumento Agent:** i passi li ho eseguiti io, ciascuno nel suo worktree (`/home/claude/wt/m2.11-resa-grafica-<n>`), e il controllo rapido l'ho fatto in un worktree separato di verifica (`/home/claude/wt/m2.11-qualita`) portato sulla punta di ogni `sub/…`. La verifica quindi non è indipendente nel senso di CLAUDE.md §5.1: chi ha scritto ha anche verificato.

## 1. In breve

Entrando nella casa del mercante spariscono in 0,25 s i piani sopra quello del giocatore (piano terra: primo piano, sottotetto, tetto; primo piano: sottotetto e tetto), con collider e ombre al loro posto; dentro, i muri perimetrali del piano rivolti alla camera si abbassano a 1 m (S1) e seguono i quarti di giro della camera; la sagoma del personaggio si vede dietro i muri. In strada la casa è intera; in prima persona e dalla serratura anche. Partite identiche seme per seme. **Da decidere:** con le sole facciate cucina, camera e studio restano nascosti alla camera al 92–96 % dai **muri interni** alti 3 m (§7, D-1).

## 2. Branch da unire, nell'ordine

Già uniti nel task (punta del task dopo i tre merge: `9de9986`; dopo il registro dei turni: `bc59b4b`; dopo questo rapporto: il merge di `sub/m2.11/team-leader`).

| # | Branch | Ultimo commit | Briefing | Verifica (controllo rapido) |
|---|---|---|---|---|
| 1 | `sub/m2.11/resa-grafica-1` | `690c895` | [sub/resa-grafica-1.md](sub/resa-grafica-1.md) | QUICK GREEN — 576 test, 81 controlli (partite + `roof_reveal_fades_grey_blocks`, `lookdev_roof_lifts_inside`, `house_`) · merge `ed42622` |
| 2 | `sub/m2.11/resa-grafica-2` | `a1dcd21` | [sub/resa-grafica-2.md](sub/resa-grafica-2.md) | QUICK GREEN — 576 test, 99 controlli (+ `prologue_house_reveal`, `lookdev_silhouette`) · merge `e7959cc` |
| 3 | `sub/m2.11/resa-grafica-3` | `4a7f754` | [sub/resa-grafica-3.md](sub/resa-grafica-3.md) | QUICK GREEN — 576 test, 123 controlli (+ `prologue_facades_cut`, `keyhole_is_only_a_look`) · merge `9de9986` |
| 4 | `sub/m2.11/team-leader` | questo rapporto | — | — |

Ordini di sincronizzazione: nessuno rivolto a M2.11 in `STATO.md` (letto dalla milestone remota all'inizio e prima di ogni merge); nessun merge della milestone nel task, come detto dal PM per la revisione S1.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | Partite di strada, cortile e interno identiche seme per seme | Verificato | controllo rapido a ogni passo (`playability_reference`, `playability_careless`, `group_playability`) e verify completo; `dev/golden/` non toccata |
| A2 | Al piano terra spariscono primo piano, sottotetto e tetto in 0,25 s; al primo piano sottotetto e tetto; in strada la casa intera | Verificato | `prologue_house_reveal`: fondaco a metà dissolvenza dopo 0,125 s (0,50) e completa a 0,3 s; scala (y 1,61) come il piano terra; corridoio e camera; ritorno in strada intera. `--negative` rosso |
| A3 | Ombre invariate: la luna non entra quando il tetto sparisce | Verificato | `prologue_house_reveal`: sensore in fondaco, corridoio e camera con tetto al suo posto e tolto, scarto massimo 0,000 (7 punti, tutti al pavimento d'ambiente 0,040); 125/125 mesh sfumate con copia solo ombra |
| A4 | Sagoma dietro i muri della strada e della casa | Verificato (scenario) · Da playtest (aspetto) | `prologue_house_reveal`: 5/5 mesh del giocatore con `silhouette.tres`, nessuna sulle guardie; l'aspetto con la finestra sul PC |
| A5 | `RoofReveal` con il tratteggio (scena di prova invariata) e con i materiali grigi | Verificato | `roof_reveal_fades_grey_blocks` (blocco `StandardMaterial3D` a trasparenza 1 dentro, 0 fuori; tratteggio a trasparenza 0 con `fade` 1) e `lookdev_roof_lifts_inside` 6/6 |
| A6 | Passo 3 (S1): pavimento della stanza visibile dalla camera | Verificato in parte | `prologue_facades_cut`: facciate rivolte alla camera tagliate a 1 m in ogni stanza, il taglio segue la camera; pavimento nascosto medio dal 94 % all'83 %, ma cucina, camera e studio restano coperti dai muri interni (§4, §7) |

## 4. Numeri prima e dopo

| Misura | Prima (`b59ddb1`) | Dopo (`9de9986`) |
|---|---|---|
| Partite di riferimento | — | identiche (nessuna rigenerazione) |
| Banco | non richiesto (solo resa) | — |

**Pavimento nascosto alla camera** (stima geometrica di `prologue_facades_cut`: punti a 25 cm sul pavimento delle `InteriorZone`, raggio verso la camera ortografica a imbardata 45° e beccheggio −35° contro le mesh visive disegnate e non sfumate, triangoli esatti):

| Stanza | Passo 2 (tetto tolto, muri interi) | Passo 3 (facciate a 1 m) | Ipotesi: anche i muri interni del piano a 1 m |
|---|---|---|---|
| cucina | 97 % | 92 % | 61 % |
| fondaco | 79 % | 63 % | 60 % |
| camera | 100 % | 96 % | 51 % |
| studio | 96 % | 93 % | 63 % |
| corridoio | 99 % | 70 % | 37 % |
| media | 94 % | 83 % | — |

A 35° di beccheggio un muro di 3 m nasconde circa 4,3 m di pavimento dietro di sé (uno di 1 m circa 1,4 m): cucina, camera e studio, larghi 3–3,5 m, hanno dal lato della camera un muro **interno** (`KitchenWall*`, `ChamberWall*`, `StudyWall*`, `StairWall*`), che l'ordine non taglia.

Numeri nuovi (tutti della resa, nessun numero di gioco):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `RevealGround` | posizione locale, `Size` | (0, 1,35, 0), (9, 3,1, 7): x 17,5–26,5, z −15,5…−8,5, y −0,2…2,9 | `InteriorZone` del piano terra (facce interne dei muri; marciapiede escluso) |
| `RevealFirst` | posizione locale, `Size` | (0, 4,45, 0), (9, 3,1, 7): y 2,9…6,0 | `InteriorZone` del primo piano |
| `RoofReveal` | `CutHeight` | 1 m | S1 |
| `RoofReveal` | soglia «rivolto alla camera» | normale esterna · direzione orizzontale della camera > 0,2 | costante della resa |

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `shared/render/RoofReveal.cs`, `dev/RevealScenarios.cs` | trasparenza del nodo per le mesh non tratteggiate; scenario `roof_reveal_fades_grey_blocks` |
| 2 | `shared/render/SilhouetteApplier.cs` (nuovo), `levels/prologue/prologue_visual.tscn`, Guida §26.16/§30.6–7, Architettura §7.3 | `RevealGround`, `RevealFirst`, `SilhouetteApplier`; scenario `prologue_house_reveal` |
| 3 | `shared/render/RoofReveal.cs`, `prologue_visual.tscn`, Guida, Architettura | `Cut`/`CutHeight`, copie basse, muri rivolti alla camera a ogni fotogramma, sfumatura massima fra reveal, casa intera fuori dalla vista isometrica; scenario `prologue_facades_cut` |

La scena di gioco `thepalestitch_prologue.tscn` non è stata toccata; in `prologue_visual.tscn` solo due `ext_resource`, i nodi sotto `World/MerchantHouse` e il nodo `SilhouetteApplier`.

## 6. Deviazioni dall'ordine

1. **Passo 1, trasparenza solo sui materiali non tratteggiati.** L'ordine dice «ogni» geometria; le mesh con `hatch.gdshader` tengono `Transparency` 0 e sfumano solo con `fade`, perché scrivono la luce codificata nel buffer opaco e la fusione alfa la mescolerebbe (contro A5, scena di prova invariata).
2. **Casa intera fuori dalla vista isometrica** (passo 3). Non scritto come regola nell'ordine, ma serve alla voce della checklist «guardare dal buco della serratura (prima persona invariata)»: con una camera non ortografica i reveal tornano subito a 0. Cambia anche la scena di prova in prima persona (prima il tetto restava tolto).
3. **Fiamma della candela** in `Lifted` di `RevealGround` (`House/Lights/Candle`, fuori da `MerchantHouse`): senza, dal piano terra resterebbe sospesa nel vuoto. Il nodo della fiamma non è modificato.
4. **Nessun subagente:** passi e verifiche eseguiti dal Team Leader in worktree separati (sessione senza strumento Agent).

## 7. Domande e blocchi

- **D-1 · Muri interni (A6).** Con le sole facciate, cucina, camera e studio restano nascosti alla camera al 92–96 %. Opzioni: (a) lasciare così (si vede il corridoio e buona parte del fondaco); (b) aggiungere a `Cut` i muri interni del piano (`KitchenWall*`, `StudyWall*`, `ChamberWall*`, `StairWall*`): solo dati nella scena visiva, stima 37–63 % nascosto; (c) altro criterio (per esempio tagliare solo i muri della stanza in cui è il giocatore). Serve una decisione del committente; il Team Leader non ha fatto nulla oltre l'ordine.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: righe nei tre briefing.
- **Backlog**: CR-001 (interni) *In verifica* per la parte graybox; M2.3 riusa `SilhouetteApplier` e `RoofReveal.Cut` (il suo passo 5 è fatto; la copia bassa a scatola andrà rivista con le mesh dei moduli generati).
- **Possibile voce nuova** (Resa, bassa): la porta d'ingresso `World/Door` resta alta nel muro sud tagliato quando è chiusa con il giocatore dentro (di solito è aperta e quindi nascosta).
- **Nota tecnica:** al primo `--import` di un worktree nuovo compaiono errori di caricamento dei font IM Fell (ordine d'importazione); spariscono alle esecuzioni successive e il verify è verde.

## 9. Checklist di playtest proposta

1. Entrare dalla porta del mercante — il fondaco si vede: primo piano, sottotetto e tetto spariscono in un quarto di secondo; i muri sud ed est del piano terra scendono a 1 m.
2. Girare la camera con Q/E dentro casa — i muri abbassati cambiano: sono sempre quelli verso la camera.
3. Salire la scala — a metà scala il primo piano è ancora tolto; in cima ricompare, spariscono sottotetto e tetto, i muri del primo piano verso la camera scendono a 1 m.
4. Guardare dal buco della serratura dello studio — la vista in prima persona è quella di prima, con soffitto e muri interi.
5. Cucina, camera, studio — notare quanto pavimento resta nascosto dai muri interni (D-1).
6. Uscire in strada — la casa torna intera.
7. La sagoma ossea tratteggiata del personaggio dietro i muri della strada e della casa (non sulle guardie).
8. *Debug › Collisioni visibili* — i collider dei piani tolti e dei muri abbassati restano dove sono; le ombre della casa sulla strada non cambiano entrando.

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader (esecuzione dei passi) | 1, 2, 3 | produzione | ≈ 24 min (1: 6, 2: 8, 3: 10) | dal comando `/cost` a fine sessione |
| Team Leader (verifica in worktree separato) | controlli rapidi 1–3, verify completo | qualità | ≈ 15 min (3 × 1,5 min + 10 min del verify) | idem |
| **Totale produzione** | | | ≈ 24 min | |
| **Totale qualità** | | | ≈ 15 min | |
| **Quota qualità** | | | ≈ 38 % del tempo | obiettivo < 35 %: superato perché il verify completo (10 min) è un costo fisso che pesa su un task di mezza giornata |

Banchi completi eseguiti: nessuno (solo resa, partite identiche).

Note: nessuna attesa per i turni (l'ultima riga di `turni/m2.5.md` era chiusa alle 12:15 prima del verify); nessun conflitto con M2.5. Worktree usati: `/home/claude/wt/m2.11-resa-grafica-{1,2,3}`, `/home/claude/wt/m2.11-qualita`, `/home/claude/wt/m2.11-team-leader`.
