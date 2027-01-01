# Briefing M2.23 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.23/kit-di-livello-1` |
| Base | `task/m2.23-difetti-dal-video` a `cbfe12f` |
| Passo dell'ordine | 1 · I sette difetti (il `!` della serva: [passo 1b](#passo-1b)) |
| Verifica | controllo rapido VERDE su copia pulita (`4d5725c`): 921 test, 152 controlli |

## Che cosa ho fatto

| # | Difetto | Correzione | Scenario |
|---|---|---|---|
| 1 | Segni attraverso i solai | `SignVeil`: un segno si vede se chi lo porta è all'aperto o sul piano del giocatore. Usa le stesse scatole che scoperchiano la casa | `signs_stay_on_their_storey`, quattro rotazioni |
| 2 | Selciato al primo piano | Zona di assi, ×1,25, su tutto il piano; la scala tiene le sue | `first_floor_is_boards` |
| 3 | Punti bianchi nell'aria | Asta visibile, impennaggio spento, svaniscono dopo 6 s | `stuck_arrows_fade` |
| 4 | Azione sopra i fili | Era la riga dell'azione, alta come il filo della salute: spostata più su, con la barra | `hud_lines_do_not_overlap`: con la vecchia disposizione fallisce in tutti e sei i casi |
| 5 | Studio nero | Lama e fondo di luna, fuori da `stealth_light` | `study_has_moonlight`: il sensore dà lo stesso valore |
| 6 | Suggerimenti ripetuti | Ogni riga `HINT_…` una volta per partita; un nuovo contratto le ridà | `hints_are_given_once` |
| 7 | Puntatore al centro | Nascosto **e trattenuto nella finestra**, perché il clic sinistro ora colpisce col bastone | `pointer_is_hidden_in_play` |

Che gli scenari falliscano sulla milestone di partenza l'ho provato per il 4; gli altri verificano cose che lì non esistono (zona, veste, memoria, luci).

## Immagini

Prima e dopo, intere: nel briefing [qualita-2](qualita-2.md).

## Righe proposte per il Changelog

### Corretto
- FIX-022: segni visibili attraverso i solai, assi al primo piano, frecce piantate, riga dell'azione, studio al buio, suggerimenti ripetuti, puntatore in gioco.

## Dubbi, scelte lasciate aperte, rischi

- **La lama di luna non segue la regola R1** (la luce che si vede è quella che conta): chi ci sta dentro sembra in luce, ma il sensore dice buio. Qui resta bassa e solo visiva, come chiede l'ordine; per decisione del PM (31 dicembre 2026) in **M2.24** diventa luce vera per il sensore, perché lì le partite della trappola cambiano comunque.
- **Un segno in una scena senza piani** si vede sempre, come prima.
- Le partite registrate di casa e trappola restano **identiche** anche con le assi: non serve rigenerarle.

## Passo 1b

Branch `sub/m2.23/kit-di-livello-1b`, dopo M2.22 nella milestone. Il `!` della serva si spegne 3 s dopo che la campana l'ha svegliata (`PrologueLevel.MaidSignSeconds`) e non torna, nemmeno con la riga del grido. Scenario `maid_sign_goes_out`. Controllo rapido VERDE su copia pulita (`a593d69`): 87 controlli.
