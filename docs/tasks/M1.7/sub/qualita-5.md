# Briefing M1.7 · passo 5 · qualita

| | |
|---|---|
| Branch | `sub/m1.7/qualita-5` · fasi 1 e 2: commit `6fe4eb3`, `1ce5bf0`; poi Guida e briefing (ultimo commit nel rapporto del Team Leader) |
| Base | `origin/task/m1.7-due-guardie-e-sentinella`, commit `c4410bd` |
| Passo dell'ordine | 5 · Scenario di carico e budget (CR-035, S4) |
| Build e test | 0 avvisi · 372 test verdi (nel worktree) |
| Verifica di `qualita` | Controllo rapido: `load_twelve_actors` 6/6 (positivo) e 3 su 6 rossi con `--negative` come deve; `group_yard_loads` 22/22; nessuna riga `ERROR`/`WARNING` nei log degli scenari. Niente `verify` completo né banchi (li fa la verifica finale) |

## Che cosa ho fatto

Cortile di carico con dodici attori, lo scenario `load_twelve_actors` che conta i raycast per passo fisico con `StepMeter` e li confronta con un budget deterministico, e la sezione §29.5 della Guida. Nessuna ottimizzazione, nessun cambiamento di gameplay.

| File | Modifica |
|---|---|
| `thepalestitch_project/dev/scenes/LoadYard.tscn` | Nuovo: cortile 60 × 40 m chiuso da muri; 9 guardie (`watchman.tres`) in una griglia 3 × 3 di ronde a quattro punti, 3 sentinelle (`sentry.tres`) ai lati ovest, sud, est; 5 casse, 5 torce, luna quasi spenta (0,05); giocatore all'angolo nord-ovest |
| `thepalestitch_project/dev/LoadYard.cs` (+ `.uid`) | Nuovo (non previsto nell'elenco dei file dell'ordine, ma necessario: una scena C# ha bisogno del suo script): `RunSeed.Begin` in `_EnterTree`, mesh di navigazione cotta al caricamento, e **l'allarme non chiude nulla**: lo conta e ricorda chi l'ha dato. Usa solo `shared/` |
| `thepalestitch_project/dev/LoadScenario.cs` (+ `.uid`) | Nuovo: `LoadTwelveActors`, il percorso del giocatore, statistiche (media, 95° percentile, massimo), costanti dei budget |
| `thepalestitch_project/dev/Scenarios.cs` | Solo la riga di registrazione nel blocco `// M1.7` |
| `thepalestitch_project/dev/StepMeter.cs` | Esteso: per ogni passo anche gli array **per attore** (raycast di percezione, di udito, millisecondi del passo) e `Roster`; i totali non cambiano |
| `docs/tech/TECHNICAL_GUIDE.md` | Nuova §29.5 «Budget di prestazioni»: metodo e limiti, budget definitivi, misura con 12 attori, dove va il tempo |

**Come l'allarme non chiude la misura (scelta richiesta dall'ordine).** Due cose insieme: (1) lo script `LoadYard` ignora l'allarme (lo conta soltanto), così il giocatore non si blocca e non c'è riavvio; (2) il percorso e la luce sono scelti perché nessuno lo dia: il giocatore striscia al buio (luna 0,05, torce lontane) nel corridoio tra la prima e la seconda fila di ronde (z = −6, a 3 m da entrambe), da x = −29 a x = 10 e ritorno, 89 m in 60 s. Lo scenario controlla che gli allarmi siano 0: una guardia allarmata smette di percepire e la misura varrebbe meno. Due percorsi più vicini alle guardie (z = −7,5 e il giro lungo l'angolo est) hanno dato allarme dopo 24 s e 43 s e li ho scartati.

## Misure con 12 attori (60 s, 3600 passi, seme `DefaultSeed`)

| Per passo fisico | Media | 95° percentile | Massimo |
|---|---|---|---|
| Raycast in tutto | 10,2 | 22 | 48 |
| · percezione | 7,00 | 14 | 22 |
| · udito | 0,33 | 0 | 15 |
| · sensore di luce | 2,88 | 14 | 21 |
| Raycast per attore (totale / 12) | 0,850 | 1,83 | 4,00 |
| Attori e sensi, ms | 0,195 / 0,194 | 0,287 / 0,286 | 1,27 / 1,36 |
| · percezione, ms | 0,069 | 0,079 | — |
| · cervello + locomozione + presentatori, ms | 0,097 / 0,096 | 0,185 / 0,190 | 1,21 / 1,29 |
| · sensore di luce, ms | 0,030 / 0,029 | 0,094 / 0,089 | 0,32 / 0,40 |
| · server di navigazione (monitor), ms | 0,028 / 0,026 | 0,063 / 0,058 | 0,063 / 0,058 |

(Per i millisecondi: due esecuzioni, le ho separate con «/»; i picchi di 16 ms nella percezione cronometrata a parte sono JIT o il PC.) Per attore (media dei raycast di percezione): le guardie vanno da 0,00 a 1,88, la sentinella ovest 0,54, le altre due 0,00–0,01; massimo 7 raycast in un passo per ciascuno. L'elenco completo per attore, con udito e millisecondi, è nelle note dello scenario (`--scenario=load_twelve_actors`).

## Budget

| Budget | Proposta | Misura | Misura × 1,5 | **Usato nel controllo** | Esito |
|---|---|---|---|---|---|
| Raycast per attore per passo, media | 12 | 0,850 | 1,28 | **1,3** | rispettato (0,85) |
| Raycast per passo, picco con 12 attori | 200 | 48 | 72 | **72** | rispettato (48) |
| Tempo, attori + sensi, per passo con 12 attori | 2,0 ms | 0,195 ms (media), 0,287 (p95), 1,3 (max) | — | solo riportato | **dentro**, un decimo del budget |

La misura × 1,5 sta ben dentro la proposta, quindi vale il valore definitivo. **Nessun budget è superato, tantomeno oltre il doppio.** Il budget così stretto vuol dire che un cambiamento che più che raddoppia il costo dei sensi nello scenario fa fallire il `verify`: è voluto (ORDINE §4.5), ma va tenuto presente se un task futuro aggiunge raggi di proposito (si rimisura e si aggiornano le costanti in `LoadScenario.cs` e la Guida §29.5).

## Determinismo

Due esecuzioni con lo stesso seme contano **gli stessi raycast, passo per passo** (0 passi su 3600 diversi): le impronte coincidono anche tra avvii separati del programma (`acb9438c4ef3fac4` in tutte le corse con il percorso definitivo che ho confrontato: due avvii separati). Con `--negative` (seme diverso nella seconda) le impronte differiscono (2182 passi su 3600), quindi il controllo può fallire.

## Test e scenari

- **`load_twelve_actors`** (nuovo, 6 controlli): dodici attori (nove in ronda, tre al posto); 60 s misurati e giocatore che ha camminato almeno 40 m; nessun allarme; media di raycast per attore entro il budget; picco entro il budget; stesso seme, stessi raycast. Nel negativo (budget dimezzato, seme diverso nella seconda corsa) falliscono 3 controlli: media (0,85 contro 0,65), picco (48 contro 36) e determinismo.
- I millisecondi **non sono controlli**: sono note (media, p95, massimo e confronto con 2,0 ms).
- `group_yard_loads` ancora 22/22 (la modifica di `StepMeter` non lo tocca).
- Test unitari e d'architettura: 372 verdi; `LoadYard` sta in `dev/`, usa solo `shared/`.

Durata di `load_twelve_actors`: circa 5 s a corsa (due esecuzioni del cortile di 60 s di gioco ciascuna, a `--fixed-fps 144`).

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `LoadScenario.cs` | `BudgetMeanRaysPerActor` | 1,3 | misura × 1,5 (CR-035, S4) |
| `LoadScenario.cs` | `BudgetPeakRays` | 72 | misura × 1,5 |
| `LoadScenario.cs` | `BudgetMs` | 2,0 | ORDINE §4.5, solo riportato |
| `LoadScenario.cs` | `LoadSeconds`, percorso | 60 s, (−29,−6) → (10,−6) → (−29,−6) | ORDINE §4.5 |

Nessun numero di gameplay: gli archetipi non cambiano, nessuna partita di riferimento si tocca.

## Righe proposte per il Changelog

### Aggiunto
- Scenario di carico `load_twelve_actors` e cortile `dev/scenes/LoadYard.tscn`: dodici attori (nove guardie in ronda, tre sentinelle) e il giocatore su un percorso scritto per 60 s; budget in raycast controllato dal `verify` (media 1,3 per attore, picco 72), tempi riportati senza bloccare (CR-035, S4).
- Guida §29.5 «Budget di prestazioni»: metodo, limiti, budget e misura con dodici attori.

### Modificato
- `dev/StepMeter.cs`: misura anche per attore (raycast di percezione e di udito, millisecondi).

### Corretto
-

## Dubbi, scelte lasciate aperte, rischi

- **`dev/LoadYard.cs` non è nell'elenco dei file dell'ordine** (solo scena, scenario e Guida): è un file in più, in `dev/`, necessario perché la scena abbia un seme e la mesh di navigazione; l'ho dichiarato qui.
- **Il budget misura un caso quieto.** Nessun allarme, il giocatore al buio: il costo reale con più guardie che vedono il giocatore, o in luce di torce (più raggi del sensore: uno per luce e punto del corpo), sarebbe più alto; il massimo teorico è 7 raycast per guardia × 12 più il sensore. È la misura chiesta dall'ordine (percorso scritto, nessuna scorciatoia) e il budget × 1,5 è stretto: se un task futuro cambia il carico (più torce, luce vicina) va rimisurato. Se si vuole un budget del caso peggiore, serve un secondo scenario (da decidere).
- **Raycast contati ricalcolando**, non intercettati (limite di `StepMeter`, vedi Guida §29.5): se `PerceptionComponent.Sense`, `NoiseBus.AudibleRadius` o `LightSensor` cambiano, il conteggio va riallineato; un contatore in `shared/` sarebbe più solido (fuori dal mio perimetro, da decidere).
- **Una sola misura, un solo seme.** I conteggi sono deterministici, quindi un seme basta come regressione; non so quanto il budget sia stabile tra Windows e Linux (la fisica in virgola mobile può spostare qualche raggio): il `verify` Linux del Project Manager lo dirà. Il margine × 1,5 dovrebbe assorbire differenze piccole.
- **Il PC non ha dato difficoltà**: 0,195 ms contro 2,0 di budget; i picchi in millisecondi (16 ms) sono JIT o il sistema, non si vedono nelle medie.
