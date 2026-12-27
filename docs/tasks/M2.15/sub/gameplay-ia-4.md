# Briefing M2.15 · passo 4 · gameplay-ia (con il banco di `qualita`)

| | |
|---|---|
| Branch | `sub/m2.15/gameplay-ia-4` |
| Base | `task/m2.15-grondaia-e-chiusino` a `02f471b`, poi S-13 (`701ef02`) |
| Passo dell'ordine | 4 · Tiri e guardie a terra, con i vantaggi di mestiere del §4 |
| Build e test | 0 avvisi · 801 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 302 controlli, 3 min 58 s; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Due frecce si piantano nel muro mentre ci si cala. A terra un arciere sbarra l'angolo, altri tre coprono i banchi, uno per tratto; due guardie arrivano dal vicolo. Gli inseguitori posano un'asse loro e gridano dal bordo.

| File | Modifica |
|---|---|
| `LaneArcher`, `LaneReadingDef` | Arciere che conosce la corsia: la svolta non salva, fermarsi o cambiare passo sì |
| `BarrageArcher` | La freccia dell'angolo e le due sul muro |
| `ArcherPost`, `ArrowPool`, `ArcherScoreDef` | Punti da estendere; il segno a terra anche per chi mira al suolo |
| `RoofPursuit`, `WrittenRoute`, `PursuitRules` | Asse posata, fine del percorso, percorso fisso, vantaggio in secondi |
| `RooftopsLevel`, `Hud.Dismiss` | Chi tira quando; un avviso non più vero sparisce |
| `TradeTraitsDef`, `trade_traits.tres` | Grasso, discesa, chiusino per mestiere |
| `rooftops*.tscn` | Quattro arcieri, `Way`, `MarketWatch`; file verso sud-ovest più basse, croce a nord |
| `MarketBench.cs`, `RoofFlightBench.cs` | Banco del mercato; la fuga del banco prosegue fino a terra |
| Guida §18.7, §19.1, §26.20–26.22, §29.2; Architettura | Aggiornate |

## Trovato guardando il gioco

- **Il segno a terra non si vedeva.** Chi mira al suolo lo metteva 1,15 m sotto terra, e il banco lo dava per visibile. Ora si vede e il controllo fallisce se qualcosa lo copre.
- **Tende e croce coprivano il giocatore** nella vista di sud-ovest: due tende sono diventate banchi, la croce sta a nord della corsia.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `RooftopsLevel` | Libero dopo l'angolo | 3,5 s dalla partenza della freccia; zero se colpisce | Ordine §2; lo zero è **mio** |
| `RooftopsLevel` | Vantaggio da `drain` | 8 s | Ordine §3 |
| `archer_corner` | Volo · fermo sotto · davanti | 0,8 s · 1,5 m/s · 2,5 m | **Mia** |
| `archer_stalls`, `_cross`, `_drain` | Volo | 1,0 s | **Mia**, dal banco |
| `lane_reading`, `corner_reading` | Come l'arciere legge chi corre | nove numeri | **Mia**, misurati sul banco |
| `pursuit_market` | Partenza · corsa · presa | 5,4 s (nel mercato a 8) · 4 m/s · 1,3 m | Ordine §3; la presa è **mia**: a 1,2 m restava un angolo sicuro |
| `rooftops.tscn` | Posa dell'asse | 1 s | PM |
| `trade_traits` | Grasso · discesa · chiusino | × 0 · × 0,9 · × ⅔ | Ordine §4 |

## Perché 1 secondo di volo

Con 0,8 s chi reagiva in 0,25 s arrivava sempre, chi reagiva in 0,5 s arrivava 11 volte su 100. Con 1 s arrivano entrambi (100 % e 98 %), e chi corre dritto continua a morire.

## Righe proposte per il Changelog

### Aggiunto
- Tetti: arcieri dei Banchi delle Erbe, freccia di sbarramento all'angolo, due guardie nel mercato, asse degli inseguitori (M2.15, CR-050).
- Mestieri: il Tagliaborse prende il grasso al volo, l'Avvelenatore scende in 4,2 s, lo Strangolatore forza il chiusino in 2 s (M2.15, D-54).

### Corretto
- Frecce: il segno a terra non finisce più sotto il suolo quando il tiro mira a terra (M2.15).

## Dubbi, scelte lasciate aperte, rischi

- Nessun arciere tira a chi forza il chiusino, anche se uno è a circa 5 m: l'ordine vuole che da `drain` si riesca sempre.
- Chi si ferma nel tratto subito dopo l'angolo non è sotto tiro: lo raggiungono le guardie.
- Quattro arcieri nel mercato, uno per tratto: l'ordine dice «un arciere alla volta», non quanti.
