# Briefing M2.16 · revisione 4, consegna 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.16/gameplay-ia-7` |
| Base | `task/m2.16-il-canale` (`ca37519`) + milestone con M2.21 (`cc83612`) |
| Passo dell'ordine | Revisione 4 (D-66), §3: i ratti; con la grammatica del suono chiesta dal PM |
| Build e test | 0 avvisi · 984 test verdi |
| Verifica di `qualita` | QUICK: GREEN (6 min 27 s), partite di riferimento identiche, con gli scenari `canal`, `save`, `rats`, `staff`, `melee`, `drain`, `riverside` |

## Che cosa ho fatto

I ratti girano, annusano, sentono e vedono solo in luce o a contatto. Quando notano qualcosa tacciono tutti insieme per mezzo secondo, poi squittiscono e arrivano; si perdono con due svolte e 2 s di silenzio.

| File | Modifica |
|---|---|
| `shared/rules/RatRules.cs` | Nuovo: vista, udito, traccia persa, svolte, passo rallentato. Regole pure |
| `shared/level_kit/rats/Rat.cs`, `RatNest.cs`, `RatDef.cs` | Ascolto, ricerca, ritorno al giro, arretramento |
| `levels/prologue/rat_pack.tres`, `rat_den.tres` | I numeri del branco e della tana |
| `levels/prologue/RatSounds.cs` | Zampe, silenzio, squittio; distanza calcolata alla partenza, nessun suono 3D |
| `shared/player/StaffArm.cs`, `PlayerController.cs`, `shared/level_kit/melee/` | Una bastonata, un ratto; tre addosso rallentano |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `rat*.tres` | `BiteDamage` | 12 → 20 | Revisione 4 §3 |
| `rat_pack`, `rat_den` | `SeeMetres` · `HushSeconds` | 4 m · 0,5 s | Revisione 4 §3, PM |
| `rat_pack`, `rat_den` | `LostCorners` · `LostSeconds` | 2 · 2 s | Revisione 4 §3 |
| `rat_pack`, `rat_den` | `HearScale` · `SeeHalfDegrees` · `TouchMetres` · `SearchSeconds` | 1 · 60° · 0,9 m · 3 s | Mia scelta |
| `ring.tres` | `SwarmCount` · `SwarmMetres` · `SwarmPace` | 3 · 2,8 m · 0,75 | Revisione 4 §3; la distanza è mia (i ratti in attesa stanno a 2,6 m) |

## Test e scenari

- `RatRulesTests`; `PlayerDataTests` aggiornato al morso da 20; `staff_strikes` aggiornato a «un ratto per colpo».
- `canal_rats`: ogni regola del §3, compreso il morso a chi è all'anello.
- `canal_pack`, 30 semi, giocatore automatico:

| Criterio | Misura | Esito |
|---|---|---|
| R1, non visto ≥ 85 % | 30 su 30 | raggiunto, prima misura |
| R2, scoperto ≥ 80 % | 30 su 30 | raggiunto, prima misura |
| R3, strada giusta, al massimo un morso ≥ 85 % | 0 morsi in 30 corse | raggiunto, prima misura |
| R3, un cieco: ferito ≥ 80 %, morto 20–50 % | ferito 13 su 30, morto 0 | **non raggiunto** |
| R3, due ciechi: morto ≥ 80 % | ferito 30 su 30, morto 1 | **non raggiunto** |

## Righe proposte per il Changelog

### Modificato
- **I ratti** (M2.16, D-66) girano, annusano e sentono: si aspetta che svoltino. Il loro silenzio è l'allarme. Mordono di più (20), una bastonata ne prende uno solo.

## Dubbi, scelte lasciate aperte, rischi

- **R3 è troppo gentile** con chi sbaglia strada. Chi corre semina i ratti già in due svolte, e loro tornano indietro. Da tarare nella consegna 4.
- **R4 a rischio:** nel cortile di prova chi usa bene il bastone batte cinque ratti 10 volte su 10, con 82–89 di salute.
- La campanella della tana sveglia i cinque ratti: è ciò che rende possibile la trappola.
- I ratti di `rat.tres` (cortile di prova) restano sordi e si svegliano da vicino, come in M2.20.
