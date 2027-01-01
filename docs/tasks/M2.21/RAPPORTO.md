# Rapporto M2.21 · La riva, la resa, la cella

| | |
|---|---|
| Stato | In verifica |
| Ordine | [ORDINE.md](ORDINE.md) |
| Base | `task/m2.21-la-riva`; passi 1–3 già nella milestone (`0648c33`) |
| Esito del verify | **Non eseguito sul task.** Il verify completo è uno solo, quello della milestone (M2.21, M2.23, M2.25 parte 1), lanciato dal PM: hash ed esito da aggiungere. Sul task: controlli rapidi verdi (970 test; 67, 164 e 95 controlli) |

## 1. In breve

Il prologo si gioca fino alla cella: diga, riva, resa, «Capitolo primo». Sulla riva combattere non basta mai; chi capisce e va nella luce si salva. Dal grido ci sono circa 5 secondi per capirlo.

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing |
|---|---|---|
| 1 | `sub/m2.21/kit-di-livello-1` | [sub/kit-di-livello-1.md](sub/kit-di-livello-1.md) |
| 2 | `sub/m2.21/gameplay-ia-2` | [sub/gameplay-ia-2.md](sub/gameplay-ia-2.md) |
| 3 | `sub/m2.21/qualita-3` | [sub/qualita-3.md](sub/qualita-3.md) |
| 4 | `sub/m2.21/qualita-4` | Guida, banchi, verify e questo rapporto |

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, partite identiche | **Partite identiche: verificato. Verify completo: in attesa** | Controlli rapidi sul task; il verify completo è quello della milestone |
| A2 | Combattere fino in fondo: 0 su 200 | **Verificato** | `riverside_no_victory --runs=200` per mestiere. 0/200 per tutti e quattro. Quasi tutti muoiono (198, 198, 200, 199 su 200); i pochi altri sono ancora vivi al limite dei 60 s, senza aver vinto. Al massimo 2 uomini abbattuti su 8 |
| A3 | Chi va subito alla pietra riesce ≥ 85 % | **Verificato** | 50/50 per ogni mestiere |
| A4 | Chi aspetta 8 s ≤ 40 % | **Verificato** | 1/50 per ogni mestiere |
| A5 | I tre raggiungono chi sta fermo in 5–8 s | **Verificato** | 5,5 s nello scenario; 5,4–6,6 s nel banco |
| A6 | Silenziosi, ronda e cerchio si distinguono | **Verificato sui fotogrammi interi** | [silenziosi](img/riva-1-silenziosi.jpg), [ronda](img/riva-2-ronda.jpg), [resa](img/riva-3-resa.jpg) |
| A7 | La resa mai fuori dal cerchio o prima del grido | **Verificato** | `riverside_yield`: 0 comparse in 36 punti fuori dal cerchio |
| A8 | Dal chiusino alla cella in una partita sola | **Verificato, con un limite** | `drain_to_cell`. Nel Canale il giocatore è messo davanti alla diga: il labirinto lo giudica il suo banco |

## 4. Numeri

| Misura (50 semi, borsaiolo) | Si arrende |
|---|---|
| Va subito | 50/50 |
| Aspetta 2, 3, 4 s | 50/50, senza ferite |
| Aspetta 5 s | 50/50, 6 volte con una ferita |
| Aspetta 8 s | 1/50 |

I numeri nuovi sono nel briefing del passo 2.

## 5. Deviazioni dall'ordine

- La ronda corre dal cancello ai posti in 1,6 s: le lanterne e la resa arrivano allora, non all'istante del grido.
- I 12 s contano dall'ingresso sulla riva.

## 6. Da sapere

- **Il mestiere non cambia nulla sulla riva.** I quattro mestieri danno gli stessi esiti nella resa: la scena è una scelta, non una prova di abilità.
- Il controllo rapido dei passi 2 e 3 non comprendeva gli scenari `save_`: uno era rosso e l'ha trovato il PM. Corretto (`qualita-3`): era la prova, non il gioco.
- `PROLOGUE_DAM_END_TITLE` e `PROLOGUE_DAM_END_BODY` non servono più: si possono togliere quando M2.16 ha finito con i testi.

## 7. Domande

Nessuna.

## 8. Checklist di playtest

1. Arrivare alla riva senza sapere nulla: si capisce che i due gruppi vogliono cose diverse?
2. Combattere: si capisce che non si può vincere, o sembra solo difficile?
3. Morire due volte: la frase del sergente aiuta senza dire troppo?
4. Arrendersi: il colpo sembra un'altra morte, prima della cella?
