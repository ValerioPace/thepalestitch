# Briefing M2.5 · passo 7 (passo 5 riallineato) · qualita — fermo su D-09 di F

| | |
|---|---|
| Branch | `sub/m2.5/qualita-7` · ultimo commit: vedi il branch (compilabile, **non unito**) |
| Base | `sub/m2.5/kit-di-livello-6` a `3cf0512` |
| Passo dell'ordine | Revisione 2, passo 5 riallineato |
| Stato | **Fermo** (revisione 2: «se D-09 non rientra senza cambiare numeri non previsti, fermati»); partite di F e di `interior_reference` **non** registrate |

Eseguito dal Team Leader A nel ruolo di `qualita` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-qualita-7`.

## Che cosa ho fatto

`dev/SectionBench.cs`, percorsi di F con l'imposta:
- **`trap_reference`**: accucciato nell'angolo buio dello studio fino all'ingresso + 3 s; corridoio e camera quando nessuna guardia è al primo piano o nel vano della scala; forza l'imposta solo finché è così; se una guardia sale, lascia e si nasconde tra il letto e il muro est (20,0; 3; −9,3) finché il piano è di nuovo tranquillo; poi abbaino.
- **`trap_careless_runs`**: all'ingresso corre in piedi all'abbaino e forza subito, chiunque senta.
- **`trap_careless_stays`**: invariato.
- Il negligente «che forza con la guardia in vista» non l'ho scritto: era facoltativo e il blocco viene prima.

## Misure (Linux cloud, *normale*, prologo, 50 semi, su questo branch)

| Percorso | Riusciti | Tempi |
|---|---|---|
| `trap_reference` | 50/50 (100 %) | 32,5 s in ogni seme |
| `trap_careless_stays` | 0/50 (0 %) | presi tra 46,8 e 47,3 s |
| `trap_careless_runs` | **50/50 (100 %)** | 26,7 s in ogni seme |

D-09 di F: **no**. Varietà tra i semi: **manca** (vedi il rapporto).

Prove esplorative a un seme, **non committate** (scena modificata nel worktree e poi ripristinata), per dare al PM l'ordine di grandezza:

| `NoiseRadius` | `WorkSeconds` | Negligente che corre | Riferimento |
|---|---|---|---|
| 20 m | 5 s | esce a 26,7 s | esce a 32,5 s |
| 300 m | 5 s | esce a 26,7 s | esce a 32,5 s |
| 300 m | 10 s | esce a 31,7 s (le guardie sentono, arrivano dopo) | si nasconde e non riparte entro 150 s (guardie in perlustrazione all'abbaino) |
| 300 m | 12 s | esce a 33,7 s | idem |
| 20 m | 15 s | esce a 36,7 s (le guardie non sentono) | si nasconde e non riparte (guardie ferme al piede della scala, che il bot conta come «vano») |

## Righe proposte per il Changelog

Nessuna finché il blocco non è risolto.

## Dubbi, scelte lasciate aperte, rischi

1. Il criterio «tranquillo» del riferimento conta anche il piede della scala al piano terra: con un'imposta lunga il riferimento non riparte più. Va rivisto insieme alla scelta del PM.
