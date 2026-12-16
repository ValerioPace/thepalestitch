# Briefing M2.5 · passo 10 · qualita

| | |
|---|---|
| Branch | `sub/m2.5/qualita-10` · ultimo commit: quello di questo briefing (partite Linux in `0b65ac9`) |
| Base | `task/m2.5-la-trappola` a `8f0139a`, poi il task dopo S-9 (`9d6102b`, merge di `b564474`) |
| Passo dell'ordine | Revisione 4, passo 10: banco di F ridefinito, partite Linux, controllo rapido |
| Build e test | 0 avvisi · 643 test verdi |
| Verifica di `qualita` | QUICK GREEN su `0b65ac9` (worktree `m2.5-qualita`): 643 test, 80 controlli, 0 righe `ERROR`/`WARNING`; strada, cortile e `interior_reference` identici seme per seme |

Ruolo `qualita` svolto dal Team Leader A: in questa sessione non c'è lo strumento Agent.

## Che cosa ho fatto

Il banco di F segue la revisione 4: F è una scena di tensione e il riferimento esce in fretta. Il gioco non cambia: cambiano solo `dev/` e la Guida §29.3.

| File | Modifica |
|---|---|
| `dev/SectionBench.cs` | `trap_reference` è il percorso che all'ingresso delle guardie corre e forza subito (prima `trap_careless_runs`, stesso codice); negligente nuovo `trap_careless_in_sight` (forza solo quando una guardia è nella camera); il vecchio riferimento prudente diventa `trap_cautious`, riga informativa di `playability_sections`, senza scenario, partite né D-09 |
| `dev/Scenarios.cs` | `trap_careless_runs` → `trap_careless_in_sight` |
| `docs/tech/TECHNICAL_GUIDE.md` | §29.3: tabella e percorsi di F |
| `dev/golden/linux/` (commit separato `0b65ac9`) | nuove `trap_reference`, `trap_careless_stays`, `trap_careless_in_sight`; rigenerata `interior_reference` (finisce alla fine di E, S3) |

## Numeri introdotti o cambiati

Nessun numero di gioco. Nel banco: la camera per `trap_careless_in_sight` è la scatola della `InteriorZone` `House/Rooms/Chamber` (x 17,5…20,5, z −15,5…−8,5), sopra 1,5 m.

## Test e scenari

Banco di F, Linux cloud, *normale*, prologo, 50 semi (1000 + i × 7919), sul codice di `9d6102b` + bench:

| Percorso | Riusciti | Tempi | Cause |
|---|---|---|---|
| `trap_reference` | **50/50 (100 %)** | 26,7 s in ogni seme | — |
| `trap_careless_stays` | **0/50** | presi tra 32,0 e 42,2 s | 43 × forma, 6 × arto illuminato, 1 × riconosciuto |
| `trap_careless_in_sight` | **0/50** | presi tra 69,7 e 150 s | 44 × preso mentre forza; 1 × preso in attesa; 5 × tempo scaduto (nessuna guardia entra nella camera entro 150 s) |

## Righe proposte per il Changelog

### Modificato
- Banco della trappola F secondo la revisione 4 di M2.5: il riferimento esce subito forzando l'imposta; i negligenti restano nello studio o forzano con una guardia nella camera; il percorso prudente resta solo come riga informativa (D-09, S3).

### Aggiunto
- Partite di riferimento Linux di F (`trap_reference`, `trap_careless_stays`, `trap_careless_in_sight`) e `interior_reference` rigenerata fino alla fine del momento E (CR-028, D-21).

## Dubbi, scelte lasciate aperte, rischi

- **`trap_careless_in_sight`, 5 tempi scaduti su 50:** in quei semi nessuna guardia entra nella camera entro 150 s, quindi la situazione del percorso non avviene. Il banco li conta come falliti. Anche contandoli come riusciti, il negligente resta a 5/50 = 10 %, cioè sulla soglia.
- **Il riferimento non varia tra i semi** (26,7 s in tutti): le guardie cambiano da seme a seme (`trap_varies_with_the_seed`: 50 storie distinte), ma non incontrano mai chi esce subito. È quello che la revisione 4 accetta («scena di tensione»).
- Partite Windows di F e di `interior_reference`: da registrare sul PC.
