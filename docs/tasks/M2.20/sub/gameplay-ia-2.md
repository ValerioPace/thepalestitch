# Briefing M2.20 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.20/gameplay-ia-2` |
| Base | `task/m2.20-bastone-ratti-spada` a `a39a0d7` |
| Passo dell'ordine | 2 · Ratti |
| Build e test | 0 avvisi · 844 test verdi |
| Verifica di `qualita` | controllo rapido su una copia pulita del commit: esito nel rapporto |

## Che cosa ho fatto

Ratti e tane. Dormono, inseguono, si raccolgono con gli occhi che si accendono di arancio, balzano dove il giocatore era. Seguono la sua traccia quando non lo vedono: nessuna mesh, nessun percorso da scrivere.

| File | Modifica |
|---|---|
| `shared/level_kit/melee/MeleeFoe.cs` | Corpo comune a ratti e uomini: strada, distanza dagli altri, terreno |
| `shared/level_kit/rats/` | `Rat`, `RatNest`, `RatDef`, `rat.tres`, scene di gioco e visiva |
| `dev/MeleeBench.cs` | I due giocatori automatici e il banco |
| Guida §26.23, §29.2 | Come si piazzano; scenari |

## Numeri introdotti o cambiati

Cambiati rispetto al §2 dell'ordine, tutti entro il ±30 % del §6:

| Risorsa | Campo | Ordine | Ora | Perché |
|---|---|---|---|---|
| `rat.tres` | `WarnSeconds` | 0,40 | 0,48 | Con 0,4 il balzo arriva prima che si possa reagire in 0,3–0,4 s |
| `rat.tres` | `LeapMetres` | 1,5 | 1,65 | Si raccoglie a 1,45 m: c'è spazio per scansarsi |
| `rat.tres` | `BiteDamage` | 12 | 15 | Con 12 chi clicca a caso vinceva troppo |
| `rat.tres` | `PauseSeconds` | 1,0 | 0,8 (fino a 1,1, dal seme) | Come sopra |
| `staff.tres` | `RecoverSeconds` | 0,45 | 0,48 | Colpire a vuoto costa di più |
| `trade_traits` | Tagliaborse, recupero | ×0,75 | ×0,9 | A ×0,85 staccava gli altri di oltre 5 punti |
| `trade_traits` | Avvelenatore, morso | ×0,6 | ×0,7 | A ×0,6 vinceva anche cliccando a caso (59 su 100) |

Non dati dall'ordine, scelti io: sveglia a 5 m, attesa a 2,6 m, morso a 0,45 m dall'asse, balzo in 0,2 s.

## Test e scenari

Banco, 100 semi, cinque ratti; «vince» = tutti fuori gioco e salute ≥ 40.

| Mestiere | Attento | A caso | A caso, vivo con qualunque salute |
|---|---|---|---|
| Tagliaborse (predefinito) | 93 | 41 | 59 |
| Strangolatore | 94 | 38 | 59 |
| Avvelenatore | 96 | 46 | 78 |
| Topo di Tetto | come lo Strangolatore: contro i ratti i due non hanno differenze misurabili (campioni identici nelle prove precedenti); da rimisurare al passo 4 | | |

Senza bastone, 50 semi per mestiere: chi corre è a 14 m con zero morsi, 50 su 50; chi sta fermo muore, 50 su 50, in 7–10 s.

## Righe proposte per il Changelog

### Aggiunto
- I ratti (CR-070): escono dalla tana, si raccolgono prima di balzare, mordono chi non si sposta e tornano a casa a 14 m. Attaccano al massimo in due.

## Dubbi, scelte lasciate aperte, rischi

- **Lettura di A3**: conto la vittoria con salute ≥ 40 per entrambi i giocatori. Se per chi clicca a caso contasse anche sopravvivere con meno, il criterio non sarebbe raggiunto (59–78 %).
- Chi clicca a caso cammina verso il ratto più vicino e si gira con lo stesso ritardo dell'attento (0,3–0,4 s). Un giocatore peggiore di così perde di più.
- **Chi corre non viene mai morso**, perché il balzo non segue. Fuggire è facile finché c'è spazio e fiato; in un cunicolo cieco no.
- Un ratto fuori vista segue la traccia del giocatore, non una scorciatoia: non può tagliargli la strada.
- Nessun suono ancora per ratti e bastone, oltre al rumore di gioco (CR-069).
