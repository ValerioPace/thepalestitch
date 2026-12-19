# Briefing M2.13 · passo 1 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.13/resa-grafica-1` |
| Base | `task/m2.13-muri-a-zoccolo` (`f41f0cf`) |
| Passo dell'ordine | 1 · zoccolo a 0,3 m, muri interni nel taglio, porte che seguono il muro |
| Build e test | 0 avvisi (nel worktree); scenari `prologue_facades_cut` (17), `prologue_house_reveal` (14), `roof_reveal_fades_grey_blocks` (6) verdi |
| Verifica di `qualita` | vedi `qualita-2` (eseguita dal Team Leader in un worktree separato, sessione senza strumento Agent) |

## Che cosa ho fatto

`RoofReveal` taglia a `CutHeight` 0,3 m (dato della scena) i perimetrali rivolti alla camera e, con la nuova lista `CutInner`, i muri interni del piano quando l'una o l'altra faccia è rivolta alla camera; con `CutAttached` porte, inferriate e scuri seguono il muro tagliato più vicino. Le copie solo ombra diventano figlie della mesh. Nessun file di gioco toccato.

| File | Modifica |
|---|---|
| `shared/render/RoofReveal.cs` | `CutInner`, `CutAttached`, `IsInner`, `Attached`; criterio |normale·camera| > 0,2 per i muri interni; copie basse delle mesh attaccate come loro figlie; copia solo ombra figlia della mesh |
| `levels/prologue/prologue_visual.tscn` | `RevealGround`/`RevealFirst`: `CutHeight = 0.3`, `CutInner` (4 + 9 muri), `CutAttached` (`World/Door`; `StudyDoor`, `Bars`, `DormerShutter`) |
| `dev/RevealScenarios.cs` | adeguati i controlli alla copia ombra figlia e al conteggio dei soli perimetrali (18 per piano) |
| `docs/tech/TECHNICAL_GUIDE.md` | §26.16 passo 3 e voce del §30 |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `RevealGround`, `RevealFirst` | `CutHeight` | 0,3 m (era 1 m) | ordine M2.13, scelta del committente D-1 di M2.11 |
| `RoofReveal` | soglia «rivolto alla camera» dei muri interni | |normale · camera orizzontale| > 0,2 | stessa soglia delle facciate, sulle due facce |

## Test e scenari

Nessuno scenario nuovo (passo 2). Pavimento nascosto con il taglio (stima di `prologue_facades_cut`, imbardata 45°): cucina 19 %, fondaco 56 %, camera 32 %, studio 31 %, corridoio 5 %; media 28,5 % (M2.11: 83 %).

## Righe proposte per il Changelog

### Modificato
- Interni del prologo: entrando in un piano, tutti i muri rivolti alla camera, perimetrali e interni, scendono a uno zoccolo di 0,3 m; quelli sul fondo restano alti; porte, inferriate e scuri seguono il loro muro (CR-001, D-01, M2.13).

### Corretto
- La copia solo ombra di una mesh che svanisce è sua figlia: una porta aperta non lascia più la sua ombra (M2.13).

## Dubbi, scelte lasciate aperte, rischi

- Interpretazione di «rivolto alla camera» per i muri interni: entrambe le facce danno su stanze, quindi un muro interno è tagliato se una delle due guarda la camera; con la camera a 45° ciò vale per tutti i muri interni a ogni quarto di giro. Con il criterio dei perimetrali (normale «verso fuori dalla scatola») i muri della cucina resterebbero alti con la camera a sud-est.
- Fondaco al 56 %: lo coprono la rampa della scala (3 m) e balle e casse, non i muri.
- La porta d'ingresso chiusa con il giocatore dentro (voce di M2.11 §8) è risolta: segue `WallSouth3`.
