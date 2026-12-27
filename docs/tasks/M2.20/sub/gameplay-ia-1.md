# Briefing M2.20 · passo 1 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.20/gameplay-ia-1` |
| Base | `task/m2.20-bastone-ratti-spada` a `313dcad` |
| Passo dell'ordine | 1 · Regole e bastone |
| Build e test | 0 avvisi · 831 test verdi |
| Verifica di `qualita` | controllo rapido su una copia pulita del commit: esito nel rapporto |

## Che cosa ho fatto

Il bastone: si raccoglie al tocco, colpisce con il clic sinistro, si scansa con Spazio, si spezza sul secondo uomo a terra. Senza bastone il giocatore non ha nemmeno l'oggetto che legge i tasti (`StaffArm`), quindi ogni passo è quello di prima.

| File | Modifica |
|---|---|
| `shared/rules/MeleeRules.cs` | Regole pure: arco, taglio, passo, colpi, rottura, turni d'attacco |
| `shared/player/StaffArm.cs`, `StaffDef.cs`, `staff.tres`, `staff_visual.tscn` | Il bastone in mano e i suoi numeri |
| `PlayerController.cs`, `Player.tscn`, `trade_traits` | `TakeStaff`, `DropStaff`, `HasStaff`; quattro tabelle di mestiere |
| `shared/level_kit/melee/` | `IMeleeFoe` (chi si può colpire), `IMeleeTarget`, `IStaffBearer`, `MeleeRing` (chi attacca adesso, la traccia), `StaffPickup` |
| `project.godot`, `InputActions`, `GameEvents`, HUD, `strings.csv` | Azione `attack`, evento `StaffChanged`, segno del bastone, un suggerimento |
| `dev/MeleeYard`, `dev/MeleeScenarios.cs` | Cortile di prova e quattro scenari |

## Numeri introdotti o cambiati

I numeri del §2 dell'ordine, così come sono. Quelli che l'ordine non dava, scelti io e reversibili:

| Risorsa | Campo | Valore | Perché |
|---|---|---|---|
| `staff.tres` | `StrikeMoveScale` | 0,5 | Mentre si colpisce si cammina a metà e non si corre |
| `staff.tres` | `AimHelpMetres` | 2,0 | L'aiuto della mira guarda poco oltre la portata: il nemico si avvicina mentre il bastone sale |
| `staff.tres` | `BufferSeconds` | 0,12 | Come il salto: un clic un attimo in anticipo conta |

## Test e scenari

`MeleeRulesTests`, `PlayerDataTests` esteso. Scenari: `staff_needs_a_staff`, `staff_strikes`, `staff_steps`, `staff_breaks_and_trades`.

## Righe proposte per il Changelog

### Aggiunto
- Il bastone (CR-070): si raccoglie, colpisce con il clic sinistro, permette di scansarsi con Spazio dove non si salta e si spezza sul secondo uomo messo a terra. Ogni mestiere ha un suo vantaggio.

## Dubbi, scelte lasciate aperte, rischi

- **Mentre si colpisce o ci si scansa il fiato non torna**; altrimenti da fermi (+14 al secondo) si potrebbe colpire senza fine.
- **Un colpo non si annulla**: niente passo indietro finché non è finito. È il momento in cui si è scoperti.
- **Senza fiato non ci si scansa.** L'ordine dice solo che il colpo è più lento.
- **Portata e distanze da asse ad asse** dei corpi.
- **Rottura**: sul colpo che mette a terra il secondo uomo. Con lo Strangolatore è il secondo colpo, non il terzo.
- Il suggerimento esce una volta sola finché il gioco resta aperto.
- Ripartendo da un punto di controllo dopo la nicchia, il livello deve chiamare `player.TakeStaff(ring)`.
