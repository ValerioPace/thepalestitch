# Briefing M2.21 · passi 2 e 3 · gameplay-ia, kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.21/gameplay-ia-2` |
| Base | `task/m2.21-la-riva` a `954430a` (S-15, S-16, S-17, il Canale), poi la milestone con M2.22 e M2.23 |
| Passi dell'ordine | 2, i due gruppi; 3, resa, cella, collegamenti, testi |
| Verifica | QUICK: GREEN, 67 controlli, 970 test. Il giro precedente, con altri 9 scenari della riva, della diga e della serva, aveva un solo rosso: `riverside_pictures` non aspettava la ronda, corretto |

## Che cosa ho fatto

Sulla riva ci sono i tre silenziosi e i cinque della ronda, uomini d'arme di M2.20 nello stesso scontro: non più di due colpiscono insieme. La diga del Canale porta alla riva, con il bastone in mano. Dal chiusino alla cella è una partita sola.

| File | Modifica |
|---|---|
| `levels/prologue/RiversideMen.cs` | I due gruppi: uscita dal buio, corsa ai posti, testimoni, fine |
| `levels/prologue/riverside_silent.tres`, scene dei due tipi | Numeri e figure: a punta e neri i silenziosi, con la lanterna la ronda |
| `levels/prologue/CanalLevel.cs` | `OnDamOpened`: una riga porta alla riva; via il cartello finale provvisorio |
| `levels/prologue/RiversideLevel.cs` | `ReachedFrom` azzera le morti arrivando dal Canale; nessun suggerimento sulla riva, nemmeno quello del bastone |
| `dev/RiversideBench.cs`, `dev/RiversideScenarios.cs`, `dev/MeleeBench.cs` | Banco della riva; `drain_to_cell`; il combattente del banco vale per qualsiasi scontro |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `riverside_silent.tres` | `WalkSpeed`, `RunSpeed` | 1,82 e 3,22 m/s | A5: raggiungono chi sta fermo 5,5 s dopo il grido |
| `riverside.tscn` | `PauseSeconds` | 4 s | Il tempo di vederli prima che si muovano |
| `riverside.tscn` | `RunInSeconds` | 1,6 s | Le lanterne si accendono quando la ronda è al posto |
| `riverside.tscn` | `WitnessMetres` | 3,7 m | Dove i tre si fermano durante la resa |

## Test e scenari

`riverside_two_groups`, `riverside_no_victory`, `riverside_playability`, `drain_to_cell`, `riverside_pictures`. `canal_dam` ora finisce sulla riva.

## Righe proposte per il Changelog

### Aggiunto
- La riva: tre silenziosi che lo vogliono morto, cinque della ronda che lo vogliono vivo, la resa nella luce delle lanterne (CR-070, M2.21).

### Modificato
- La diga del Canale porta alla riva invece che al menu: il prologo si gioca fino alla cella (CR-065).

## Dubbi, scelte lasciate aperte, rischi

- `PROLOGUE_DAM_END_TITLE` e `PROLOGUE_DAM_END_BODY` non sono più usate: le lascio, il file dei testi lo sta toccando anche M2.16.
- M2.16 sta rifacendo `CanalLevel.cs`: nel conflitto conta solo la riga `RiversideLevel.ReachedFrom(_attempt, EndFade)` in `OnDamOpened`.
