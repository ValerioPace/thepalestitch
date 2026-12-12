# Briefing M1.8 · passo 6v · qualita (verifica indipendente del passo 6)

| | |
|---|---|
| Branch | `sub/m1.8/qualita-6v` |
| Base | `task/m1.8-kit-di-livello` · `2bbf52a` (passo 6 unito in `0f5e4c1`) |
| Passo dell'ordine | 6 · verifica indipendente (S-3) |
| Build e test | 0 avvisi · 321 test verdi · 177 controlli degli scenari, 0 falliti |
| Verifica | **VERIFY: GREEN**, 12 dic 2026 12:45:33–12:53:41 (8 min 8 s, con reimportazione del worktree nuovo) |

## Che cosa ho fatto

Verifica senza modifiche al codice: `verify` completo sulla punta `2bbf52a`, revisione del diff `ee5cef4..0f5e4c1`, confronto con il contratto di `qualita-1`. Non ho scritto in `turni/` né in `PC.md`.

## Esito per criterio

| Criterio | Esito | Prova |
|---|---|---|
| A1/A2 verify verde, partite identiche | **verificato** | VERIFY GREEN; «10 games identical» per `reference`, `careless_standing`, `careless_walking`, `careless_torch`. Nel log degli scenari un solo `WARNING`: l'avviso Jolt tollerato. Nessun `ERROR` nel log degli scenari (gli `ERROR` in `import.log` sono i font non ancora importati alla prima apertura del worktree, non contati dal verify) |
| A3 raggiungibilità | **verificato** | `prologue_reachability`: **385 m²**, tutti i controlli verdi (vicolo, cortile, sette punti irraggiungibili): uguale a qualita-1. Forma non confrontata pixel per pixel (lo scenario controlla area e punti, come già annotato in qualita-1) |
| A4 diff di `PrologueLevel` e perimetro | **verificato** | Nessun `_Process`/`_PhysicsProcess` (solo il commento di classe lo cita). Niente logica di campana, serratura o suggerimenti: solo collegamento di eventi e `EndMatch`. Invariati per `dev/`: `DoorOpened`, `BellRinging`, `SecondsToBell`, `OnAlarm(Node)` privato d'istanza, `After`, namespace e nome classe; `DoorPath` letto come `LockInteraction` (la sonda con `Interact` funziona: scenari serratura verdi). `dev/` cambiato solo in `Scenarios.cs` (2 righe nel blocco `// M1.8`), `LevelKitScenarios.cs`, `scenes/KitSmoke.tscn`. Scena del prologo: le sole righe tolte sono l'`ext_resource` di `Interactable.cs` e la riga `script = ExtResource("interactable")`, sostituite da `LockInteraction`; il resto sono aggiunte (modifica puntuale, nessuna rigenerazione, nodi esistenti intatti) |
| A5 kit senza script di livello | **verificato** | `kit_works_without_a_level_script` verde (5 controlli): radice di `KitSmoke` senza `script`; campana 1 rintocco, picco maschera 1,00; serratura started 1 / opened 1 / cancelled 0; 3 rumori `Tool`; guardia al secondo punto in 6,4 s |
| A10 architettura | **verificato** | `ArchitectureTests` verdi nei 321 test. Il kit non usa i namespace `Player` né `Actors`: l'unica occorrenza di «Player» in `shared/level_kit` è `PhysicsLayers.Player` (maschera di fisica) in `TutorialTrigger.cs:38` |
| §5 perimetro | **verificato**, con due note | File cambiati: `PrologueLevel.cs` e scena del prologo, `AmbientNoiseSource.cs` (ritocco `_ExitTree`, dichiarato nel briefing), quattro `.uid` nuovi del kit, `dev/`, Guida, Architettura, briefing, `PC.md` (riga del TL). Nulla in `dev/golden/`, `tests/`, `docs/design/`, governo. Priorità nel frame (−2 campana, −1 porta) coperta da `prologue_is_wired_with_the_kit` («bell -2, lock -1») |
| Rumori di misura | **verificato** | `noises_outside_physics_before`: **9 fuori, 133 dentro**, 3 partite: identico al «prima» |

Scenario `prologue_is_wired_with_the_kit` (9 controlli) tutto verde: ronda 4 punti, 11 nascondigli, sei trigger con soglie −100/−16/−13/−8/−2/15, ordine dei suggerimenti, nessuno durante lo scasso, ripresa dopo l'annullamento, obiettivo REACH→PICK→REACH.

## Numeri

Test 321 (il briefing del passo 6 ne riportava 320: +1 dalla milestone unita nel task, non dal passo 6). Controlli 177 (162+1 del passo 1, +2 scenari nuovi = 14 controlli). Nessun numero di gioco cambiato.

## Note e rischi (nessun difetto bloccante)

- **Non verificabile automaticamente / da playtest:** comparsa dei suggerimenti entrando nel vicolo e nel cortile (aree estese a Z −11, scelta del passo 6, cambia solo ciò che si vede); con più suggerimenti nello stesso passo fisico l'HUD mostra l'ultimo (già noto dal passo 4).
- **A3 «stessa forma»:** non confrontata l'immagine, solo area e punti irraggiungibili.
- **Priorità negative e passo 8 (FIX-007):** la regola dell'ordine deve passare alla priorità fisica; il rischio è già annotato dal passo 6.
- **Banco a 50 semi non rilanciato** (non richiesto da questa verifica); le partite di riferimento identiche seme per seme su 10 semi per percorso.
- `PC.md` della cartella principale assente (segnalato dal passo 6): resta al Team Leader.

## Righe proposte per il Changelog

### Aggiunto
-

### Modificato
-

### Corretto
-
