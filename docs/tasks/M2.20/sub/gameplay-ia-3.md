# Briefing M2.20 · passo 3 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.20/gameplay-ia-3` |
| Base | `task/m2.20-bastone-ratti-spada` a `adee780` |
| Passo dell'ordine | 3 · La spada |
| Verifica di `qualita` | controllo rapido su una copia pulita del commit: esito nel rapporto |

## Che cosa ho fatto

L'uomo con la spada: si avvicina, chiede il turno, alza la spada, la cala dove il giocatore era. Tre bastonate e resta a terra, vivo. In più, quello che servirà a M2.21: può aspettare finché non lo si colpisce (`Waiting`, `Provoked`) ed essere richiamato (`StandOff`).

| File | Modifica |
|---|---|
| `shared/level_kit/melee/Swordsman*`, `swordsman.tres`, `sword_visual.tscn` | L'uomo, i numeri, la spada |
| `StaffArm.Falter`, `PlayerController.Wound` | Una ferita di spada fa perdere il colpo che si stava alzando |
| `dev/MeleeBench.cs` | Banco degli uomini; **corretto il giocatore attento** (sotto) |
| `rat.tres`, `staff.tres`, `trade_traits.tres` | Numeri riportati verso l'ordine |

## Un errore mio, corretto

Il giocatore attento del passo 2 ripremeva Spazio a ogni passo e il motore non leggeva mai la pressione: **quasi non si scansava**. Il gioco era giusto, la misura no. Rifatta: contro cinque ratti l'attento vince 50 volte su 50, con 0,3–0,4 ferite in media. Quindi i ratti tornano ai numeri dell'ordine, salvo due.

## Numeri introdotti o cambiati

| Risorsa | Campo | Ordine | Passo 2 | Ora |
|---|---|---|---|---|
| `rat.tres` | `WarnSeconds` · `LeapMetres` | 0,4 · 1,5 | 0,48 · 1,65 | **0,4 · 1,5** |
| `rat.tres` | `BiteDamage` · `PauseSeconds` | 12 · 1,0 | 15 · 0,8 | 15 · 0,8 |
| `staff.tres` | `RecoverSeconds` | 0,45 | 0,48 | **0,45** |
| `trade_traits` | Tagliaborse · Avvelenatore | ×0,75 · ×0,6 | ×0,9 · ×0,7 | **×0,75 · ×0,6** |
| `swordsman.tres` | `Reach` | 1,8 | — | 2,3 (+28 %) |
| `swordsman.tres` | `ChargedWarn` | 1,1 | — | 0,9 (−18 %) |

Non dati dall'ordine, scelti io: alza la spada a 2,2 m, taglio largo 0,65 m per parte, scoperto 0,55–0,75 s dopo il fendente, fermo 0,05 s se colpito, attesa a 3,2 m, turno di 3 s, barcollamento 0,5 s.

## Righe proposte per il Changelog

### Aggiunto
- L'uomo con la spada (CR-070): fendente rapido e caricato, annunciati dalla lama; tre bastonate lo mettono a terra, vivo.

## Dubbi, scelte lasciate aperte, rischi

- **Strangolatore**: con due colpi per uomo supera i tetti di A4 e A5 (tabella nel rapporto). È il suo vantaggio, ma va deciso.
- **Una ferita di spada interrompe il colpo**: regola mia, non scritta nell'ordine. Il morso no.
- La spada arriva a 2,3 m, il bastone a 1,6: chi avanza dritto viene colpito prima di poter colpire.
