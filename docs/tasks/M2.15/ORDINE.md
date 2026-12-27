# Ordine di lavoro M2.15 · Grasso, grondaia, mercato, chiusino

| | |
|---|---|
| Stato | **Approvato** dal committente il 27 dicembre 2026 |
| Milestone | M2 · Il prologo completo |
| Voci | CR-050 (resto), CR-063 |
| Decisioni | D-47, D-50, D-54, D-55, D-56, D-58; [Design n. 6](../../design/06-fuga-dai-tetti.md) §2 (G5–G8), §3, §3 bis, §6; [Design n. 7](../../design/07-harrowmere.md) §3, §5 |
| Dipende da | M2.14, chiuso: usa i suoi arcieri, le frecce e gli inseguitori |
| Branch | `task/m2.15-grondaia-e-chiusino` |
| Corsia | Livelli · Team Leader B |
| Tipo | Cambio di gameplay solo nella scena dei tetti; strada, casa, trappola e cortile identici |
| Stima | 2 giornate |

## 1. Obiettivo

Finire la fuga: oggi si ferma sulla bottega. Si cerca il grasso sotto pressione, si scende lenti e scoperti, ci si ferma per **una** freccia, si corre storto tra i banchi del mercato, si forza il chiusino. Poi, di colpo, silenzio.

## 2. Percorso e numeri di partenza

| Tratto | Dove (X · Z) | Che cosa succede | Numeri |
|---|---|---|---|
| Grasso | (−28; −21,5), sulla bottega | Vaso accanto a matasse di filo di lino imbiancato, che nessuno commenta | Azione tenuta 0,5 s |
| Grondaia | (−35; −17), da 5 m a terra | Senza grasso è rifiutata: «Il piombo è bagnato: scivoleresti». Con il grasso si scende piano | 1,07 m/s, 4,7 s |
| Angolo | (−41; −17) | Una freccia di sbarramento si pianta davanti a chi si ferma e colpisce chi tira dritto | Tiro unico, poi 3,5 s liberi |
| Banchi delle Erbe | fino a (−55; −13) | Sud, ovest, nord, ovest tra banchi, ceste e tende: circa 34 m, mai dritto | Un arciere alla volta |
| Chiusino | (−55; −13) | Azione tenuta; si può lasciare e riprendere senza perdere il fatto | 3 s |

**Terreno.** `MarketGround` finisce a X = −45: va esteso fino a X = −59. La croce di pietra del mercato è il punto che orienta.

**Il vuoto uccide solo dai tetti.** Oggi tutto ciò che sta sotto 4,2 m è una caduta. La zona di caduta deve escludere chi scende dalla grondaia e l'intero mercato, senza lasciare vivo chi cade dalla bottega: lo prova uno scenario.

**A terra non si salta più:** il salto si spegne ai piedi della grondaia (D-47).

## 3. Chi insegue

- Il percorso scritto degli inseguitori oggi finisce all'asse di G4: va allungato fino alla bottega, sulla sommità piana.
- Gli inseguitori di M2.14 non hanno il grasso: si fermano sul bordo della bottega e gridano. **Chi ha iniziato la discesa non può più essere preso dall'alto.**
- A terra due guardie entrano nel mercato 8 s dopo l'arrivo del giocatore ai piedi della grondaia, 4 m/s, su percorso scritto.
- Punti di controllo: `gutter` ai piedi della grondaia, `drain` al chiusino, sempre con 8 s di vantaggio. Mai un punto senza uscita.

## 4. Il mestiere (D-54)

| Mestiere | Vantaggio |
|---|---|
| Tagliaborse | Prende il grasso al volo, senza fermarsi |
| Avvelenatore | Usa meno grasso: scende in 4,2 s |
| Strangolatore | Forza il chiusino in 2 s |
| Topo di Tetto | Nessuno qui: il suo momento sono i tetti |

## 5. Passi

| # | Passo | Agente | Contenuto |
|---|---|---|---|
| 1 | Mercato e zona di caduta | `kit-di-livello` | Terreno, banchi, croce, chiusino in grigio, nelle due scene |
| 2 | Contratti | `kit-di-livello` | `PickupItem` e `SlideDescent` nel kit, con regole pure e test; `LockInteraction` per il chiusino |
| 3 | Cablaggio | `kit-di-livello` | Sezioni `gutter` e `drain`, testi IT/EN, fine provvisoria spostata sul chiusino |
| 4 | Tiri e guardie a terra | `gameplay-ia` | Schemi di tiro e percorsi, con i pezzi di M2.14 |
| 5 | Misure | `qualita` | §6 |

## 6. Criteri

| # | Criterio |
|---|---|
| A1 | `verify` verde; strada, casa, trappola, cortile identici |
| A2 | Da `gutter` alla fine: riferimento ≥ 80 % su 50 semi per ogni mestiere, scarto massimo 10 punti |
| A3 | Negligenti ≤ 10 %: chi non si ferma all'angolo, chi attraversa il mercato in linea retta, chi si ferma allo scoperto |
| A4 | Chi si ferma all'angolo non è mai colpito da quella freccia |
| A5 | Chi cade dalla bottega muore; chi scende dalla grondaia no; il chiusino non si raggiunge per altre vie |
| A6 | «Riprendi» riparte da `gutter` e da `drain`; da `drain` si riesce sempre a forzare in tempo |
| A7 | Ripartenza sotto 2 s |

**Vista dei tetti.** `rooftops_dressing_visual.tscn` è generata: se si sposta un tetto, una fascia o un riparo si rilancia `tools/kitgen/roofs`. Qui i tetti non si spostano. Mercato e grondaia sono in grigio, in `rooftops_visual.tscn`.

**Convivenza con M2.18** (Topo di Tetto, Team Leader A, in parallelo): `trade_traits.tres`, `TradeTraitsDef.cs`, `PlayerController.cs`, `StaminaRules.cs` e `RoofFlightBench.cs` sono suoi. I vantaggi del §4 si aggiungono solo dopo **S-13**; i passi 1 e 2 partono subito.

## 7. Quando fermarsi

Una scorciatoia verso il chiusino; un mestiere sotto l'80 %; una partita fuori dai tetti che cambia.

## 8. Consegna

Al PM (D-55).
