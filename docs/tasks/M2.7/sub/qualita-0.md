# Briefing M2.7 · passo 0 · qualita

| | |
|---|---|
| Branch | `sub/m2.7/qualita-0` · ultimo commit vedi `git log` |
| Base | `origin/task/m2.7-fuga-dai-tetti` (`6e4d9f3`) |
| Passo dell'ordine | §3 Prima di cominciare (controllo rapido e corsa continua) |
| Build e test | 0 avvisi · 643 test verdi (nel worktree) |
| Verifica di `qualita` | QUICK GREEN — 643 test, 16 controlli, 1 m 44 s; nessuna riga ERROR/WARNING |

## Che cosa ho fatto

Controllo rapido sulla punta del task e misura della corsa continua massima nelle partite di riferimento di strada, casa e trappola. Nessun file del gioco cambiato (la sonda è stata rimossa, `git status` pulito).

| File | Modifica |
|---|---|
| `docs/tasks/M2.7/sub/qualita-0.md` | Questo briefing |

## Controllo rapido

`tools\verify.ps1 -Quick` sulla punta `6e4d9f3`: build OK (avvisi come errori), 643 test unitari verdi, importazione OK, scenari `playability_reference,playability_careless,group_playability`: 16 controlli verdi, partite identiche seme per seme alle registrate. Esito GREEN al primo lancio, durata 1 m 44 s.

## Corsa continua (sonda temporanea, non committata)

Metodo: le partite registrate (`dev/golden/*`) non contengono la durata della corsa, quindi ho aggiunto in `PlayerController._PhysicsProcess` un contatore (stance `Run` **e** velocità orizzontale > 0,3 m/s, cioè «in movimento») e stampato il massimo per seme. Percorsi lanciati con `--scenario=<nome> --runs=10` (i 10 semi delle partite di riferimento: 1000, 8919, 16838, 24757, 32676, 40595, 48514, 56433, 64352, 72271). Sonda rimossa dopo la misura. Il fiato minimo è calcolato: profilo delle partite = `CharacterProfile.Default()` (cutpurse, Nerbo/Sinew = 2) → massimo 85 + 5 × 2 = 95; fiato minimo = 95 − 14 × corsa continua, partendo da pieno (ipotesi prudente: in realtà prima c'è passo/furtivo che ricarica).

| Percorso | Semi | Corsa continua massima (s) | Seme | Fiato minimo (Nerbo 2, max 95) | Fiato minimo (Nerbo 0, max 85) |
|---|---|---|---|---|---|
| Strada `reference` (e i tre negligenti `careless_*`, che non corrono più a lungo: il tratto di corsa è lo stesso dello scatto finale) | 10 | 3,70 (64352: 3,60) | tutti i semi tranne 64352 | 43,2 | 33,2 |
| Casa `interior_reference` | 10 | 0,00 (non corre: furtivo/passo) | — | 95 (mai consumato) | 85 |
| Trappola `trap_reference` | 10 | 1,33 | tutti i semi | 76,4 | 66,4 |

Nota: i percorsi negligenti di strada nelle partite di riferimento (`careless_walking/standing/torch`) e `group_*` non sono stati sondati a parte nel tratto di corsa; la sonda li ha attraversati dentro `playability_reference` (alias che li include) senza superare 0,00 s. La misura è il massimo di **un singolo tratto continuo**; i tratti separati da pause al passo non sono sommati (con +5/s al passo e +14/s da fermo il fiato recupera, quindi il conto sul tratto singolo è prudente per eccesso).

## Conclusione

Tutte le corse continue sono ≤ 3,70 s, sotto la soglia di 7 s dell'ordine. Con il Nerbo reale (2, massimo 95) il conto del limite è 95 / 14 ≈ 6,79 s; con Nerbo 0 (85) 6,07 s: il fiato non va mai a zero (minimo 43,2 in strada). La fatica di §4.2 non dovrebbe quindi cambiare le partite di riferimento di strada, casa e trappola; se dopo il passo 2 una di esse cambia, il difetto sta nell'implementazione e scatta §8. Nessun caso di §8 al momento. I salti non ci sono in strada.

## Righe proposte per il Changelog

Nessuna (passo di sola misura).

## Dubbi, scelte lasciate aperte, rischi

Nessuno. Avviso: il fiato minimo dà per scontata la partenza da pieno e l'assenza di costi di salto in strada.
