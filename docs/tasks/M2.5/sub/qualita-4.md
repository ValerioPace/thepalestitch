# Briefing M2.5 · passo 4 · qualita

| | |
|---|---|
| Branch | `sub/m2.5/qualita-4` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `e26f823` (passi 0–3) |
| Passo dell'ordine | 4 · Scenari della trappola |
| Build e test | 0 avvisi |
| Verifica | scenari eseguiti dal Team Leader nel ruolo di `qualita`; controllo rapido nel rapporto |

Eseguito dal Team Leader A nel ruolo di `qualita` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-qualita-4`.

## Che cosa ho fatto

Sette scenari della trappola in `dev/TrapScenarios.cs`, registrati nel blocco `// M2.5` di `dev/Scenarios.cs`; tutti partono da `LoadAtSection(Routes.Prologue, "trap", 1, seme)` salvo `trap_street_is_untouched` (caricamento normale, poi sezione `house`) e la parte «dal vivo» di `trap_section_start_is_complete` (sezione `house`, registro, momento E).

| Scenario | Criterio | Che cosa controlla | `--negative` |
|---|---|---|---|
| `trap_bell_hammers` | A4 | campana a martello all'avvio; maschera ≥ 0,999 da 2,5 s per 60 s; sempre `Ringing`, `SecondsToNext` 0 (arrivo fermato: nessuna cattura azzera la maschera) | `StopHammer()` dopo il caricamento: 3 controlli rossi |
| `trap_guards_arrive_on_time` | A5 | *normale*: avviso a 15 s con il sottotitolo `TRAP_SHOUT_DOOR`, ingresso a 20 s; *principiante*: 25 e 30 s; nessuna guardia prima; `TrapGuardA` e `TrapGuardB` | il giro *principiante* resta a *normale*: 2 rossi |
| `trap_guards_hunt_without_knowing` | A6 | entrano in caccia con sospetto 0; per 30 s ogni meta è un nascondiglio di `Trap/HuntPoints` o il punto di un grido del compagno, mai la posizione del giocatore | ogni guardia chiamata sulla posizione del giocatore: rosso |
| `trap_guards_shout_to_each_other` | A6 | almeno un grido sentito dal compagno | `ShoutRadius` 1 m (minimo valido) su copie dell'archetipo all'`Arrived`: rosso |
| `trap_lanterns_climb_the_stairs` | A6 | una lanterna sopra 2,5 m entro 60 s (a 38,0 s) | nascondigli del primo piano tolti: rosso (massimo 1,40 m) |
| `trap_section_start_is_complete` | A7 | dal vivo (fine di E) e da `LoadAtSection`: sezione, candela, porta dello studio, abbaino, obiettivo, martello, arrivo (15 e 20 s), a 15,5 s avviso e maschera, 1 s dopo l'ingresso guardie, livello e posizioni | martello fermato nel giro dal punto di controllo: 2 rossi |
| `trap_street_is_untouched` | A2 | caricamento normale: per 60 s nessuna `TrapGuard*`, arrivo non chiamato, campana periodica (suona e tace, mai a martello); sezione `house` per 10 s: niente trappola | `Arrive(0,1)` al caricamento: 3 rossi |

Esiti sulla punta del passo: **34/34 verdi**; con `--negative` **12 rossi** (dopo la correzione del negativo delle lanterne, che con il solo link d'ingresso spento non falliva: la locomozione, a percorso finito, va dritta verso la meta e passa dalla porta aperta). Nessuna riga `ERROR`/`WARNING` nel log.

## Numeri introdotti o cambiati

Nessuno nel gioco. Nello scenario: il giocatore messo da parte in camera (18,3; 3; −14,9), accucciato.

## Righe proposte per il Changelog

### Aggiunto
- Scenari della trappola: campana a martello, arrivo a tempo per difficoltà, caccia senza conoscere la posizione, grida tra compagni, lanterne che salgono, stato di inizio uguale dal vivo e dal punto di controllo, strada intatta (M2.5, A2, A4–A7).

## Dubbi, scelte lasciate aperte, rischi

1. Il `TimedArrival` ferma il suo orologio all'ingresso (`Elapsed` resta a 20,0 s): chi misura il tempo della sezione dopo l'ingresso deve contare i passi.
2. Guida §29.2 (tabella degli scenari): le righe dei sette scenari non le ho scritte (il §5 dell'ordine ammette §29.3); le propongo al PM.
3. Le partite di riferimento della trappola (`trap_*`) non entrano nel controllo rapido di `tools/verify.sh` (il filtro è `playability_reference,playability_careless,group_playability`): `tools/` è fuori perimetro; proposta al PM nel rapporto.
