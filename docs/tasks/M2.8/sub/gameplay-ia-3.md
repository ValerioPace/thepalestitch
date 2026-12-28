# Briefing M2.8 · passo 3 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.8/gameplay-ia-3` |
| Base | `task/m2.8-la-serva` a `ee8caed` |
| Passo dell'ordine | 3 · Attore e candela |
| Build e test | 0 avvisi · 856 test verdi |
| Controllo rapido | **QUICK GREEN**, 224 controlli, 3 min 17 s: strada, cortile, casa e le tre partite della trappola identiche |

## Che cosa ho fatto

La serva è nella casa: dorme, si agita, si sveglia, va a vedere con la candela, torna, grida se vede il busto in luce. Il giocatore non ha modo di ucciderla né di stordirla.

| File | Modifica |
|---|---|
| `Sleeper.cs`, `Maid.tscn`, `maid_visual.tscn` | L'attore e tre figure in grigio |
| `SleeperBrain.cs`, `SleeperStates.cs` | Dorme · seduta · guarda · torna · grida |
| `SleeperBody.cs` | Posa, altezza di occhi e orecchie, candela, respiro |
| `Brain.cs`, `Actor.cs`, `MarkComponent.cs`, `PerceptionComponent.cs` | Un attore può non avere allerta (`Awareness` nullo), avere un dubbio suo (`Doubtful`) o non sentire (`Attentive`). Per la ronda nulla cambia |
| `PrologueLevel.cs`, scena | Si accende entrando in casa; ferma durante il momento E; grido scritto nella trappola; cartello di sconfitta suo |
| `strings.csv` | `CAUGHT_MAID_BODY`, `TRAP_SCREAM_MAID` |

## Numeri introdotti

| Dove | Valore | Origine |
|---|---|---|
| Candela in `Maid.tscn` | energia 1,0, raggio 4 m | Come nello studio, PM |
| `MaidScreamAfter` nella scena | 7 s dall'inizio della trappola | **Mio**: dopo il suggerimento della campana (6 s), prima delle guardie alla porta (15 s) |

## Scenari

| Scenario | Dimostra | Con `--negative` |
|---|---|---|
| `sleeper_starts_with_the_house` | Spenta in strada e durante la serratura; accesa dopo la serratura, da `house`, dopo il grido; nella trappola solo testo | 3 falliti |
| `sleeper_wakes_and_goes_back` | Tutto il §3, con i tempi, e A5 | 14 falliti |
| `sleeper_screams_at_a_lit_torso` | Grida solo al busto in luce; un'ombra la fa voltare; addormentata non vede | 2 falliti |
| `sleeper_touch_and_bell` | 0,8 m lungo tutto il corpo; da sopra no; la campana copre | 5 falliti |

## Scelte mie, da confermare

- **Il `?` resta** finché non torna a dormire tranquilla, anche quando è in piedi.
- **Una cosa vista solo in parte la fa voltare una volta**, quando comincia: altrimenti resterebbe a fissarla.
- **Il verso in cui guarda per primo** viene da `Actor.Random`; il resto del comportamento non ha caso.

## Righe proposte per il Changelog

### Aggiunto
- La serva che dorme in cucina: i gradini che scricchiolano la svegliano, viene a vedere con la candela e grida solo se vede il busto in luce; nella trappola il suo grido è solo una riga di testo (M2.8, CR-003, CR-036)

## Dubbi

Nella prova il petto a 0,9 m dalla serva arriva a 0,30, cioè alla soglia: la candela dello studio illumina poco. Il passo 4 misura se basta per A3.
