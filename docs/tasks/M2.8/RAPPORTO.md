# Rapporto M2.8 · La serva che dorme

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 27 dicembre 2026, con le risposte del PM dello stesso giorno (§6) |
| Branch del rapporto | `sub/m2.8/team-leader` |
| Base | `task/m2.8-la-serva` a `6636680` |
| Inizio · fine | 27 dicembre 2026, 21:45 · 23:48 UTC (cloud, Linux); rapporto il 28 dicembre, dopo un'interruzione della sessione |
| Esito del verify | **Verde a blocchi** su `d161b5a`: 856 test, 146 scenari (tre chiedono una finestra e qui non controllano nulla), 1.312 controlli, nessun fallito, nessuna riga `ERROR`/`WARNING` salvo l'avviso Jolt tollerato. Non in un solo processo (§6). `verify.ps1` su Windows non eseguito |

## 1. In breve

La casa ora ascolta. Chi cammina al centro dei gradini sveglia la serva: si agita con il `?`, si siede, accende una candela e viene a vedere. Chi si nasconde tra le balle passa lo stesso; chi resta nella sua luce sente il grido e riparte dall'ingresso della casa. Chi sale furtivo contro il muro non la disturba mai. Strada, cortile, casa e trappola sono identiche seme per seme.

![Agitata, seduta, in piedi con la candela, ai piedi della scala](img/serva.jpg)

## 2. Branch uniti, nell'ordine

| # | Branch | Ultimo commit | Briefing | Controllo rapido | Merge |
|---|---|---|---|---|---|
| 1 | `sub/m2.8/kit-di-livello-1` | `9855622` | [kit-di-livello-1](sub/kit-di-livello-1.md) | GREEN, 75 controlli | `03f6fb1` |
| 2 | `sub/m2.8/gameplay-ia-2` | `df01418` | [gameplay-ia-2](sub/gameplay-ia-2.md) | GREEN, 33 | `ee8caed` |
| 3 | `sub/m2.8/gameplay-ia-3` | `42b6c4c` | [gameplay-ia-3](sub/gameplay-ia-3.md) | GREEN, 224 | `2c59c9f` |
| 4 | `sub/m2.8/qualita-4` | `1bbaaf7` | [qualita-4](sub/qualita-4.md) | GREEN, 59 | `d161b5a` |
| 5 | `sub/m2.8/team-leader` | questo rapporto | — | solo documenti | con il rapporto |

Nessun ordine di sincronizzazione rivolto a M2.8. **Nessuna verifica indipendente:** una sola sessione ha scritto codice, banco e misure.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; strada, cortile, trappola e tetti identici; `interior_reference` solo se cambia | **Verificato** su Linux, a blocchi | Nessuna partita rigenerata, nemmeno `interior_reference`. Il cortile, che su Linux si confronta solo sul tasso, è verde. I tetti non hanno partite registrate: verdi i loro scenari, file dei tetti non toccati |
| A2 | Riferimento ≥ 80 % su 50 semi, senza mai svegliarla | **Verificato** | 50/50, nessun passo sentito |
| A3 | Camminare al centro la sveglia sempre | **Verificato** per il personaggio predefinito a campana ferma, come deciso dal PM | 50/50. Altri abbinamenti al §4 |
| A3 | Chi resta in luce è visto almeno 9 volte su 10 | **Verificato** per ogni abbinamento che la sveglia, con la candela più forte | 50/50; tutti e sedici gli abbinamenti, 20 semi ciascuno, 259/259. Con il becchino i casi sono pochi, da 2 a 7 |
| A4 | Chi si nasconde nel fondaco riesce almeno 7 volte su 10 | **Verificato** | 50/50, dietro le balle |
| A5 | Ogni risveglio preceduto dal `?` | **Verificato** | Almeno 0,78 s a *normale*, dopo due rumori, dopo uno solo e quando la si sfiora |
| A6 | Giaciglio, segno e candela si leggono | **Guardato da me** nelle immagini, da confermare | Immagine sopra. Ai piedi della scala il muro est la copre quasi tutta: restano il `?`, la cuffia e la luce |

## 4. Numeri

### La tabella del letto, 16 abbinamenti, campana ferma

| Passo | Raggio | Distanza | Sentito |
|---|---|---|---|
| Cammino sui gradini consumati | 6,43–11,77 m | 6,36 m | 16/16 |
| Cammino ai piedi della scala | 5,02–9,20 m | 6,34 m | 11/16 |
| Cammino contro il muro | 2,81–5,15 m | **6,91 m** (non 7,10: il corpo non va oltre x 26,15) | 0/16 |
| Furtivo sui gradini consumati | 2,14–3,92 m | 6,36 m | 0/16 |
| Cammino sulla lana | 1,81–3,31 m | 3,74 m | 0/16 |

### Quante volte una salita al centro la sveglia, 20 semi

| | Boia | Conciatore | Becchino | Frate |
|---|---|---|---|---|
| Tagliaborse | 20 | 20 | **2** | 16 |
| Strangolatore | 20 | 20 | **7** | 20 |
| Avvelenatore | 20 | 20 | **7** | 20 |
| Topo di Tetto | 20 | 20 | **7** | 20 |

### La candela, prima e dopo

| | Studio (1,0 · 4,0 m) | Della serva (2,4 · 4,3 m) |
|---|---|---|
| Petto in luce, in piedi, fino a | 0,70 m | **2,00 m** (obiettivo 1,8–2,2) |
| Petto in luce, accovacciato, fino a | mai da 0,6 m in poi | 1,61 m |
| Petto più luminoso oltre 3 m | 0,06 | 0,12 (soglia 0,30) |
| Visto se resta in luce, stessi 20 semi | 9/20 | 20/20 |

Tarata su semi diversi da quelli del giudizio.

### Per il registro di `STATO.md` §5

`d161b5a`, Linux cloud, sezione `house` con la serva, personaggio predefinito.

| Grado | Semi | Riferimento | La sveglia al centro | Visto se resta in luce | Riesce se si nasconde |
|---|---|---|---|---|---|
| *Normale* | 50 | 100 %, 21,5 s | 50/50 | 50/50 | 50/50, 45,1 s |
| *Difficile* | 20 | 20/20 | 20/20 | 20/20 | 20/20 |
| *Principiante* | 20 | 20/20 | 8/20 | 8/8 | 8/8 |

I numeri introdotti sono nei briefing 2 e 3.

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | Scene del prologo, `SleeperScenarios.cs` | Giaciglio e misura dell'udito |
| 2 | `SleepRules`, `SleepProfile`, `sleeper*.tres`, `DifficultyDef` | Regole del sonno, archetipo, un rumore in più a *principiante* |
| 3 | `Sleeper`, `SleeperBrain`, `SleeperStates`, `SleeperBody`, `Maid.tscn`, `PrologueLevel` | L'attore, la candela, il grido, i testi |
| 4 | `SleeperBench.cs` | Banco, candela, nascondigli |
| tutti | Guida §22.8, §26.23, §29.2; Architettura §6.5, §13.4 | Aggiornate |

## 6. Deviazioni dall'ordine

- **Verify a blocchi.** 13 blocchi, ciascuno sotto i 10 minuti, perché la macchina era condivisa. Un blocco si è interrotto per tempo durante `playability_by_difficulty`: l'ho rilanciato in due parti, 96 e 3 controlli, verdi. Per gli altri dodici il mio script non ha registrato il codice d'uscita di Godot: l'esito viene dalla riga finale di ogni log, 0 falliti, e dall'assenza di errori. Un verify in un solo processo resta da fare.
- **A3 sul personaggio predefinito** (PM): una veste silenziosa che la fa solo agitare è voluta.
- **Candela più forte di quella dello studio** (PM, numeri delegati a me entro i limiti dati): con l'altra A3 non riusciva.
- **Numeri della vista** come la guardia di ronda, in file suoi (PM).
- **Prima della casa è spenta** (PM): si accende dopo la serratura, da ogni punto di controllo e dopo il grido.

## 7. Domande e limiti

Nessun blocco. Due scelte mie da confermare:
1. Nella trappola il grido scritto arriva dopo 7 s, tra il suggerimento della campana e le guardie alla porta.
2. Il `?` resta finché non si riaddormenta tranquilla, anche mentre cammina.

Limiti:
1. **L'angolo ai piedi della scala non è un nascondiglio**, nemmeno accovacciati: tra lui e la candela non c'è nulla. Un giocatore può aspettarsi il contrario.
2. **50 su 50 per chi si nasconde** dice che si può, non che è facile: il bot conosce il posto migliore e reagisce in 0,4–1 s.
3. Durante il rintocco la serva non sente nulla: si può salire al centro. È la lezione della strada, voluta dall'ordine.
4. È muta: nessun suono per respiro, risveglio e grido.

## 8. Proposte per i documenti del Project Manager

- **Changelog**: le righe sono nei quattro briefing.
- **Backlog**: CR-003 (momento D) *In verifica*. Voce da valutare: suoni della serva, respiro e grido.
- **Ordine §2**: la riga del muro, 6,91 m invece di 7,10.

## 9. Checklist di playtest proposta

Sulla milestone, dalla casa:
1. Sali furtivo contro il muro — la serva dorme.
2. Sali camminando al centro — `?`, si siede, candela, viene verso la scala.
3. Svegliala e accovacciati dietro le balle — guarda, torna a letto; poi le basta un rumore.
4. Svegliala e resta in piedi sulla scala — grida, si riparte dall'ingresso.
5. Sali al centro durante il rintocco — non sente.
6. Dalla trappola — il suo grido è una riga di testo, le guardie non cambiano.

## 10. Tempi e costi

Una sola sessione, senza subagenti: circa due ore, compresa l'attesa del turno di macchina con altri due Team Leader. Tempo per ruolo e token non sono separati, quindi la quota di qualità non è calcolabile; è di certo sopra il 35 %, tra banchi, catture e verify.
