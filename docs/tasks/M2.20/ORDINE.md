# Ordine di lavoro M2.20 · Il bastone, i ratti, la spada

| | |
|---|---|
| Stato | **Approvato**: via allo sviluppo del committente, 27 dicembre 2026, 22:50 |
| Milestone | M2 · Il prologo completo |
| Voci | CR-070 |
| Decisioni | D-60, D-61; D-52 (il ladro non uccide), D-53, D-54, D-56, D-59; ADR-021, ADR-022 |
| Branch | `task/m2.20-bastone-ratti-spada` |
| Corsia | Gameplay · Team Leader C, in parallelo con M2.8 (A) e M2.16 (B) |
| Tipo | Sistema nuovo, provato **in un cortile di prova**; tutte le partite esistenti restano identiche |
| Stima | 3 giornate |

Riferimento: [Design n. 9](../../design/09-fogne-e-fiume.md) §6. In caso di contrasto prevale quest'ordine.

## 1. Obiettivo

Il primo combattimento del gioco. **Il ladro non è un soldato**: il bastone allontana i ratti e guadagna spazio contro un uomo, non vince una battaglia. Ogni colpo subito deve sembrare colpa di chi gioca.

## 2. Le regole

| | Numeri di partenza |
|---|---|
| **Bastone** | Clic sinistro (`attack`, azione nuova in `project.godot`). Colpisce a 0,35 s, poi 0,45 s scoperto; portata 1,6 m, arco 100°; costa 10 di fiato. Senza fiato è lento la metà in più |
| **Passo indietro** | Spazio, solo con il bastone in mano e dove non si salta. 1,8 m in 0,25 s nella direzione dei tasti, indietro se fermi; costa 8. Nessuna invulnerabilità: conta dove arrivi |
| **Ratto** | 3,8 m/s; si ferma, 0,4 s di preavviso, balzo di 1,5 m, morso 12; poi 1 s di pausa. Cade con un colpo. Rinuncia a 14 m dalla tana |
| **Guardia con la spada** | Cammina a 2,6 m/s, corre a 4,6. Tre bastonate: a terra, viva, ferita grave. Se passano 4 s senza colpi, ne recupera uno. Colpita, perde il fendente che stava preparando, ma non quello caricato |
| **Fendente rapido** | 0,5 s di preavviso, danno 60, portata 1,8 m |
| **Fendente caricato** | 1,1 s di preavviso, spada alta e luminosa, danno 100. Uno su tre, dal seme |
| **Più nemici** | Attaccano al massimo in due insieme, uomini o ratti; gli altri tengono la distanza |

- Il giocatore mira nella direzione in cui guarda il corpo, con un aiuto di 30° verso il nemico più vicino a portata.
- Il fendente si dirige al momento del preavviso e **poi non segue più**: chi si sposta di lato lo evita.
- Il bastone si spezza al **terzo colpo sulla seconda guardia**. Un evento lo dice al livello.
- I ratti mordono anche chi non ha il bastone. Correndo si seminano: 5,6 contro 3,8 m/s.
- Ogni colpo di bastone è un rumore di 6 m; un colpo a segno 8 m.
- **Mestieri**, dai dati di `trade_traits`: Strangolatore, la guardia cade in due colpi; Avvelenatore, morso ×0,6; Topo di Tetto, passo indietro a metà costo; Tagliaborse, recupero dopo il colpo ×0,75. Nessuno sta peggio della base (D-59).

## 3. Com'è fatto

- Regole pure in `shared/rules/MeleeRules.cs`, con test. Numeri solo in `.tres`.
- `shared/level_kit/melee/` (bastone da raccogliere, colpo, guardia con la spada, chi attacca adesso) e `shared/level_kit/rats/` (ratto, tana), sul modello di frecce e inseguitori. **La guardia di ronda e il suo cervello non si toccano.**
- Un'interfaccia sola per chi può essere colpito, uguale per ratti e uomini. Il giocatore riceve i danni da `Wound`, che esiste già.
- Avanza tutto nel passo fisico, casualità da `RunSeed`, nessuna allocazione per tick, query riusate.
- Il ratto si muove da solo aggirando i muri del canale: percorsi scritti o mesh di navigazione, purché non resti incastrato.
- **Scena di gioco e visiva separate.** Corpi semplici ma leggibili: ratto basso e allungato con due occhi chiari; spada che sale nel preavviso e si vede a distanza; bastone in mano, che scende con il colpo.
- HUD: il bastone in mano, e nient'altro. Un solo suggerimento la prima volta che lo si raccoglie. Nessun suggerimento in combattimento.
- Il ladro senza bastone non può attaccare. Dove il bastone non c'è, l'azione non viene nemmeno letta: **strada, casa, tetti identici**.

## 4. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Regole e bastone | `gameplay-ia` | §2, cortile di prova `dev/scenes/MeleeYard.tscn` con un corridoio largo 2,6 m e uno spiazzo |
| 2 | Ratti | `gameplay-ia` | §2. **Alla consegna avvisa il PM: con questo passo M2.16 può metterli nel Canale (S-14)** |
| 3 | La spada | `gameplay-ia` | §2, fino a otto uomini nello spiazzo |
| 4 | Banco | `qualita` | §5, con immagini del gioco vero dei due preavvisi e del colpo |

## 5. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; tutte le partite esistenti identiche |
| A2 | 3 ratti senza bastone: chi corre via arriva a 14 m con al massimo un morso, 9 volte su 10; chi resta fermo muore |
| A3 | 5 ratti con il bastone, nel corridoio: un giocatore attento vince ≥ 90 % con salute ≥ 40; chi clicca a caso ≤ 50 % |
| A4 | Una guardia: un giocatore attento la mette a terra ≥ 70 %; chi clicca a caso ≤ 15 % |
| A5 | Due guardie insieme: anche l'attento ≤ 25 %. Tre: ≤ 5 % |
| A6 | Reazione di 0,3 s dal preavviso: entrambi i fendenti si evitano spostandosi di lato, 95 % |
| A7 | A3–A5 per ogni mestiere: nessuno sotto il predefinito oltre 5 punti |
| A8 | Otto uomini e il giocatore: passo fisico entro il limite dello scenario di carico |

Banco: 50 semi, 200 dove si cade a meno di 3 punti da una soglia.

## 6. Delega e fermate

Per A2–A6 puoi cambiare i numeri del §2 fino al **±30 %**, tranne quelli del committente: **tre colpi** per la guardia, **uno o due** per il ladro, **otto ratti** al massimo. Ogni cambio nel rapporto, con prima e dopo. Fermati se non basta, o se serve toccare un file di M2.16.

## 7. File

Tuoi: `PlayerController.cs`, `project.godot` (una riga, l'azione), `InputActions.cs`, HUD, `shared/level_kit/melee/`, `shared/level_kit/rats/`. Di M2.16: `levels/prologue/canal*`, `RooftopsLevel.cs`. Condivisi, solo aggiunte in fondo al proprio blocco: `Scenarios.cs`, `strings.csv`, Guida, `trade_traits`.
