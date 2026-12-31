# Briefing M2.20 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m2.20/qualita-4` |
| Base | `task/m2.20-bastone-ratti-spada` a `927f673` |
| Passo dell'ordine | 4 · Banco e immagini |
| Verifica | controllo rapido su una copia pulita del commit; verify completo sul task integrato: esiti nel rapporto |

## Che cosa ho fatto

Banco a 200 semi per i quattro mestieri, quattro immagini del gioco vero in `img/`, e una correzione che il banco ha fatto emergere.

**D-63 non si sentiva.** Contro una guardia lo Strangolatore dava risultati identici agli altri (174 su 200): il colpo impiega 0,35 s e arrivava quando la guardia aveva già rialzato la spada. Ora un colpo è ben assestato se la guardia è scoperta **quando il colpo parte o quando arriva**, ed è scoperta da quando manca il bersaglio a quando rialza la spada. Chi aspetta quel momento vince 93 volte su 100 con lui, circa 50 con Avvelenatore e Topo di Tetto.

| File | Modifica |
|---|---|
| `StaffArm`, `IMeleeFoe`, `Swordsman` | La regola qui sopra (`StaffBlow.Chosen`, `OpenTo`) |
| `dev/MeleeBench.cs` | Tetti di D-63; terzo giocatore, «paziente», che cerca solo i colpi ben assestati |
| `dev/MeleeScenarios.cs` | Un controllo in più in `swords_behave` |

## Numeri introdotti o cambiati

Nessuno.

## Misure

Tutte nel [rapporto](../RAPPORTO.md) §4.

## Dubbi, scelte lasciate aperte, rischi

- L'Avvelenatore cliccando a caso è a 99 su 200 contro i ratti: sotto la soglia del 50 %, ma di un soffio.
- Banco e gioco li ha scritti la stessa persona. Il difetto del giocatore attento trovato al passo 3 dice quanto conti una seconda lettura.
