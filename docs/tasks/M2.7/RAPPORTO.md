# Rapporto M2.7 · Fuga dai tetti: il percorso, senza nemici

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 26 dicembre 2026, con le [revisioni](../../tasks/M2.7/REVISIONI.md) 1 e 2 della milestone (S-10, S-11) |
| Branch del rapporto | `sub/m2.7/team-leader` |
| Base | `task/m2.7-fuga-dai-tetti` a `6e4d9f3` |
| Inizio · fine | 2026-12-26 ~12:50 · 2026-12-26 17:00 (PC-1) |
| Esito del verify | **VERIFY: GREEN** su Windows, task integrato `5138ae3` (stesso codice della punta del rapporto) — 727 test unitari, 881 controlli negli scenari, 18 min 39 s; partite di riferimento identiche seme per seme |

## 1. In breve

Dall'abbaino il giocatore passa ai tetti di Woolgate senza tornare al menu e corre fino alla bottega del candelaio: salta (Spazio, solo sui tetti), scivola sulle tegole ai bordi, sceglie le assi (solida, marcia, cedevole), amministra il fiato, cade e riparte dai tetti in meno di 2 s; «Riprendi» riparte dai tetti. Il mestiere si sente (D-54): il Topo di Tetto scivola meno, il Tagliaborse regge di più sulle assi, l'Avvelenatore ha il secondo fiato. Strada, casa, trappola e cortile identici seme per seme. Il primo verify completo era rosso per un difetto dei banchi della trappola nato dal nuovo finale: diagnosticato (2b) e corretto in `dev/ScenarioContext.cs` con l'approvazione del committente (2c). **Domanda per il committente: il salto è piacevole?** (§9)

## 2. Branch uniti nel task, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` | Merge nel task |
|---|---|---|---|---|---|
| 0 | `sub/m2.7/qualita-0` | `ea77f34` | [sub/qualita-0.md](sub/qualita-0.md) | controllo rapido sulla punta, GREEN | `6a03228` |
| 1 | `sub/m2.7/kit-di-livello-1` | `e117024` | [sub/kit-di-livello-1.md](sub/kit-di-livello-1.md) | GREEN (qualita-1) | `328cb30` (con qualita-1) |
| 2 | `sub/m2.7/qualita-1` | `930b5b6` | [sub/qualita-1.md](sub/qualita-1.md) | controllo rapido del passo 1 | `328cb30` |
| 3 | `sub/m2.7/gameplay-ia-2` | `aa53ad8` | [sub/gameplay-ia-2.md](sub/gameplay-ia-2.md) | GREEN (qualita-23) | `dd886be` |
| 4 | `sub/m2.7/kit-di-livello-3b` (contiene `kit-di-livello-3`, `e2473d4`) | `e4f85c1` | [sub/kit-di-livello-3.md](sub/kit-di-livello-3.md) | passo 3 GREEN (qualita-23); 3b coperto dal controllo del passo 4 e da qualita-5 | `80561eb` |
| 5 | `sub/m2.7/qualita-23` | `3a1d575` | [sub/qualita-23.md](sub/qualita-23.md) | controllo rapido dei passi 2 e 3 | `0f10d9e` |
| 6 | `sub/m2.7/kit-di-livello-4` | `de4f7ff` | [sub/kit-di-livello-4.md](sub/kit-di-livello-4.md) | revisione indipendente in qualita-5 | `f3292f1` |
| 7 | `sub/m2.7/qualita-5` | `31a444b` | [sub/qualita-5.md](sub/qualita-5.md) | GREEN (388 controlli) | `ffeb05f` |
| 8 | `sub/m2.7/gameplay-ia-2b` | `b3c6c86` | [sub/gameplay-ia-2b.md](sub/gameplay-ia-2b.md) | diagnosi (solo briefing) | merge prima di 2c |
| 9 | `sub/m2.7/qualita-2c` | `98c28f9` | [sub/qualita-2c.md](sub/qualita-2c.md) | banchi della trappola verdi; controllo rapido GREEN | `5138ae3` (con il turno) |

Più i commit diretti del registro dei turni (`docs/tasks/turni/m2.7.md`) e il merge di questo rapporto.

**Ordini di sincronizzazione.** S-10 (revisione 1) e S-11 (revisione 2) letti e applicati: rev. 1.1 nel passo 3 (asse di G0 contata nel passo fisico, a ogni tentativo; `Break()` aggiunto al passo 1 su indicazione del TL dal Design n. 6, poi confermato dalla revisione), rev. 1.2 nel passo 4 (`RequestedScene`, `SectionRules.StartSection`), rev. 1.3 nel passo 3 (fasce non sovrapposte), rev. 2 nel passo 2 (prima della consegna, nessun 2b per la revisione) e nel passo 5 (quattro mestieri, `roofs_trades`). Nessun merge della milestone nel task.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, nessuna riga `ERROR`/`WARNING` | **Verificato** | verify completo su `5138ae3` |
| A2 | Strada, casa, trappola e cortile identici seme per seme | **Verificato** | verify completo; controllo rapido a ogni passo |
| A3 | Percorso riuscito 10 su 10; ogni negligente cade | **Verificato** | `roofs_reference` 10/10 per ciascuno dei quattro mestieri; `roofs_careless` 16 negligenti su 16 cadono |
| A4 | Nessuna scorciatoia | **Verificato** | `roofs_no_shortcut` (104 controlli, tutti i mestieri; muretto del vicolo = caduta; varco dell'asse marcia crollata non scavalcabile) |
| A5 | Ripartenza sotto 2 s | **Verificato** in tempo simulato; tempo reale di caricamento **da playtest** | `roofs_restart_time`: 0,95 s da G0, 1,38 s da G2 |
| A6 | «Riprendi» riparte dai tetti, mai senza salvataggio | **Verificato** | `roofs_resume`: slot presente in 84 passi fisici su 84 del passaggio; «I tetti di Woolgate» sotto «Riprendi» |
| A7 | Stesse case e torce nelle due scene | **Verificato** | `HarrowmereMapTests` (6 test, con casa e torcia spostate per prova) |
| A8 | Spazio inerte fuori dai tetti | **Verificato** | `jump_is_off_in_the_street` |

## 4. Numeri

| Misura | Valore |
|---|---|
| Corsa continua massima nelle partite (prima, `6e4d9f3`) | strada 3,7 s · casa 0 s · trappola 1,33 s; Tagliaborse con Nerbo 2 (massimo 95, a zero dopo ~6,8 s): la fatica non le cambia |
| Partite di riferimento | identiche seme per seme in ogni passo e nel verify completo; nessuna rigenerata (le partite dei tetti si registrano in M2.14) |
| Banco (registro `STATO.md` §5) | non rimisurato: nessun cambio di partite |
| `roofs_reference` | 10/10 per Topo di Tetto, Tagliaborse, Strangolatore, Avvelenatore; 22,0 s, 3 salti; fiato all'arrivo 74/105 · 64/95 · 69/100 · 64/95 |
| Asse cedevole G4→G5 di corsa | 1,350 s sull'asse contro 1,5 s di tenuta: **margine 0,15 s** (0,45 s per il Tagliaborse, ×1,2) |
| Portata del salto | 6,17 m in piano, 7,26 m un metro più in basso, apice 0,90 m; margini più stretti delle coppie chiuse: G2→G4 0,80 m, G4→G5 senza asse 0,83 m |
| Ripartenza dopo la caduta | 0,95 s (G0) · 1,38 s (G2), tempo simulato |
| Test unitari | 643 → 727 |
| Controlli negli scenari (verify completo) | 685 (milestone, Linux) → 881 |
| Verify completo su Windows (PC-1) | 17 min 50 s (RED) · 18 min 39 s (GREEN) |

Numeri nuovi introdotti (tutti dall'ordine o dalla revisione 2, nei `.tres` o nelle scene): `jump.tres` (spinta 4,2 m/s, tolleranze 0,12 s, atterraggio 6 m), `stamina.tres` (85 + 5 × Nerbo, −14/s, −8, +5/s, +14/s, soglia 30), `trade_traits.tres` (revisione 2), scena dei tetti (tegole 3 m/s, 1 s, fascia 0,8 m; assi −1 · 0 · 1,5 s; caduta a 4,2 m; `RestartSeconds` 0,5). **Scelti dai subagenti** (presentazione o non dati dall'ordine): `RestartFade` dei tetti 0,25 s; `RoofsFade` 0,7 s, `HintSeconds` 8 s, `EndSeconds` 7 s, `EndFade` 1,2 s (default `[Export]` nel C#); filo del fiato (17 punti, spessore fino al 30 %); ombra (raggio 0,32 m, alfa 0,55).

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 0 | — | Controllo rapido e misura della corsa continua (sonda temporanea, rimossa) |
| 1 | `shared/level_kit/` (`IRoofWalker`, `SlipEdge`, `BreakablePlank` con `Break()`, `FallZone`, `rules/RoofRules`, `LevelAttempt`) | Contratti dei tetti; `Fail`, `RestartFade`, `LeaveTo` |
| 2 | `shared/player/` (`PlayerController`, `JumpDef`, `StaminaDef`, `TradeTraitsDef`, `.tres`, `LandingShadow`, `Player.tscn`), `shared/rules/` (`JumpRules`, `StaminaRules`), `CharacterProfile.Sinew`, `InputActions`, `GameEvents.StaminaChanged`, `Hud`, `project.godot` (azione `jump`), `IRoofWalker.PlankHoldFactor`, `BreakablePlank.Hold` | Salto, ombra, fatica, filo, mestiere sui tetti (rev. 2) |
| 3, 3b | `levels/prologue/rooftops.tscn`, `rooftops_visual.tscn`, `RooftopsLevel.cs` | Tetti G0–G5, assi, tegole, caduta, tacche dei ladri, città dall'alto; il muretto del vicolo conta come caduta (scelta del committente) |
| 4 | `PrologueLevel.cs`, `RooftopsLevel.cs`, `LevelAttempt.cs` + `rules/SectionRules.cs`, `strings.csv` + `.translation` | Abbaino → tetti, salto acceso, fine provvisoria su G5, testi, rev. 1.2 |
| 5 | `dev/RoofScenarios.cs`, `dev/Scenarios.cs`, `dev/HouseScenarios.cs`, `dev/SaveScenarios.cs`, `HarrowmereMapTests` | Scenari dei tetti, test della mappa, finale riallineato |
| 2b, 2c | `dev/ScenarioContext.cs` | Diagnosi e correzione: gli scenari aspettano la fine della transizione del router prima di caricare |

Documentazione: Guida §8.5, §18.1, §18.5–§18.7, §23, §23.2, §23.4, §24.1, §26.17, §26.19, §26.20, §29.1, §29.2, §29.7; Architettura §6.6, §13.8, tabelle del giocatore e del kit, nota ad ADR-023.

## 6. Deviazioni dall'ordine

- **Passo 3b** (scelta del committente sul dubbio 1 del passo 3): il muretto `World/AlleyEnd` copiato dalla strada aveva la cima a 4,5 m, sopra la caduta a 4,2, e permetteva di evitare il salto del vicolo; una seconda forma della `FallZone` copre la cima. Muretto e quota invariati.
- **Passi 2b e 2c** (`dev/ScenarioContext.cs`, fuori dal §4, approvato dal committente): vedi §7.1.
- **`Break()`** di `BreakablePlank` aggiunto al passo 1 (non al passo 3 come dice la revisione 1.1, scritta dopo): stesso contratto.
- **Assi G1→G2** a Z −9,6 e −4,3 invece di −10 e −4 («circa» nell'ordine), per non poggiare sulle fasce di tegole di G1.
- **Passo 2 in due commit di codice** invece di quattro fasi: salto e fatica toccano le stesse righe di `PlayerController.cs`.
- Il Team Leader lavora nel worktree `.claude/worktrees/tl-b-m2.7`: la cartella principale del repository è condivisa.

## 7. Domande e osservazioni

**Per il committente** (nessuna blocca la consegna):
1. **Il salto è piacevole?** (§9, decide l'avvio di M2.14.)
2. **Margine dell'asse cedevole G4→G5: 0,15 s** di corsa piena (l'ordine stimava 1,25 s di attraversamento, misurato 1,35 s). Chi non è a piena corsa cade. Da sentire al playtest; il numero non è stato toccato (§8).
3. **Testi nuovi** da rivedere, in particolare il cartello finale `PROLOGUE_ROOFS_END_*`; il suggerimento del salto ricompare a ogni caduta (in alternativa: solo al primo arrivo).
4. **Scelte del passo 2**: l'atterraggio fa rumore solo dopo un salto (una caduta dal bordo è muta; con le guardie di M2.14 forse va esteso con un'altezza minima, numero nuovo); a fiato zero si salta lo stesso (il «salto corto» del Design non è nell'ordine); senza fiato Shift va al passo anche con il furtivo attivo; Spazio è legato anche a `skip` (introduzione), oggi senza conflitti.
5. Le tegole distinguono i mestieri solo in una fascia di circa 0,45–0,75 m dal bordo (a 0,35 m cadono tutti).

**Per il PM:**
1. **Difetto dei banchi dopo `LeaveTo`** (2b): `LevelAttempt.LeaveTo` passa da `SceneRouter.GoTo`, la cui dissolvenza sopravvive al livello; un caricamento diretto (`ScenarioContext.Load` → `ChangeScene`) nel frattempo veniva sostituito dal router a fine dissolvenza (`ObjectDisposedException` in `playability_sections` e `trap_reference`, solo nel verify completo). Corretto con un'attesa di `SceneRouter.Busy` all'inizio di `Load`/`LoadAtSection` (2c). Nel gioco non è raggiungibile (le richieste durante la dissolvenza vanno in coda). Proposte: (a) `trap_reference` nel controllo rapido dei passi che toccano uscite di livello o router; (b) una difesa nel router (un caricamento diretto annulla una transizione in volo), scelta di architettura; (c) un tetto di tempo all'attesa (oggi senza: si bloccherebbe solo se `Busy` restasse vero).
2. `RooftopsLevel.EndTheGraybox`: il `return` su `_hud == null` precede `GoHome`: una scena dei tetti senza HUD resterebbe su G5 (oggi l'HUD c'è).
3. `Fail()` non solleva `GameEvents.AlarmRaised`: chi conta le catture da quell'evento (`dev/LoadYard`) non vede le cadute.
4. Design n. 6 «tegole su tre lati» per G3 contro l'ordine «su ogni bordo»: seguito l'ordine.
5. Durate di presentazione (`RoofsFade`, `HintSeconds`, `EndSeconds`, `EndFade`) con il solo default nel C#: da portare nelle scene se le si vuole regolare nell'editor.

## 8. Proposte per i documenti del Project Manager

- **Changelog** `[Unreleased]`: righe nei briefing di kit-di-livello-1, gameplay-ia-2, kit-di-livello-3 (con 3b), kit-di-livello-4, qualita-5, qualita-2c.
- **Backlog**: CR-050 e CR-063 (fatica) *In verifica*; voci nuove dal §7 per il PM (difesa del router, `trap_reference` nel controllo rapido).
- **Architettura**: contratti dei tetti, `Fail`/`LeaveTo`/`RequestedScene` e la nota ad ADR-023 sono già scritti dai subagenti; il PM li rivede.
- **STATO.md §4**: verify completo su Windows ~18 min 40 s con M2.7.

## 9. Checklist di playtest

1. Percorri tutto il percorso tre volte, dall'abbaino alla bottega del candelaio — nessun ritorno al menu all'abbaino; cartello finale e menu su G5.
2. Ogni salto al passo e di corsa — di corsa si va più lontano; il disco a terra dice dove si atterra; il salto di 4 m (G3→G4) riesce solo di corsa.
3. Cadi apposta da ogni tetto — ripartenza dai tetti in meno di 2 s, senza cartello «preso».
4. Resta senza fiato — compare il filo che si assottiglia e il suggerimento; senza fiato non si corre finché non torna a 30.
5. Le assi: la marcia cede subito, la cedevole regge solo di corsa (margine stretto, §7), la solida sempre; l'asse del gatto in G0 cade da sola dopo 1 s.
6. Le tegole ai bordi fanno scivolare; il muretto del vicolo è una caduta.
7. Ruota la visuale con Q e R durante un salto.
8. Chiudi il gioco sui tetti e riprendi — «Riprendi» con «I tetti di Woolgate» riparte dai tetti.
9. Prova due mestieri diversi (per esempio Topo di Tetto e Strangolatore) sulle tegole e sull'asse cedevole.
10. In strada, casa e trappola Spazio non fa nulla.

**Domanda per il committente: il salto è piacevole?**

## 10. Tempi e costi

| Agente | Passi | Tipo | Modello | Durata | Token |
|---|---|---|---|---|---|
| Team Leader | coordinamento, revisioni, 2 verify completi | — | Opus | | dal comando `/cost` a fine sessione |
| `kit-di-livello` | 1 (con `Break()`) | produzione | Opus | 9 min 49 s | 130 780 |
| `gameplay-ia` | 2 | produzione | Opus | 18 min 22 s | 196 189 |
| `kit-di-livello` | 3 | produzione | Opus | 18 min 17 s | 269 422 |
| `kit-di-livello` | 3b | produzione | Sonnet | 1 min 55 s | 58 293 |
| `kit-di-livello` | 4 | produzione | Opus | 15 min 49 s | 174 060 |
| `qualita` | 0 (prima) | qualità | Sonnet | 6 min 22 s | 61 142 |
| `qualita` | 1 (controllo rapido) | qualità | Sonnet | 2 min 19 s | 42 350 |
| `qualita` | 23 (controllo rapido 2 e 3) | qualità | Sonnet | 7 min 51 s | 49 333 |
| `qualita` | 5 (scenari, revisione del passo 4) | qualità | Opus | 29 min 05 s | 304 547 |
| `gameplay-ia` | 2b (diagnosi) | qualità | Opus | 39 min 09 s | 88 847 |
| `qualita` | 2c (correzione del banco) | qualità | Sonnet | 16 min 10 s | 51 807 |
| — | 2 verify completi (lanciati dal TL) | qualità | — | 36 min 29 s | — |
| **Totale produzione** | | | | 64 min 12 s | 828 744 |
| **Totale qualità** | | | | 137 min 25 s | 598 026 |
| **Quota qualità** | | | | **68 %** del tempo · **42 %** dei token | obiettivo < 35 % |

Perché la quota supera il 35 %: il difetto dei banchi emerso solo nel verify completo è costato la diagnosi (2b, 39 min), la correzione (2c) e un secondo verify completo (18 min); il passo 5 è per metà produzione (sette scenari nuovi e il test della mappa); il verify completo su Windows dura ora quasi 19 min. Senza il difetto la quota sarebbe stata circa il 45 % del tempo. La proposta (a) del §7 lo avrebbe intercettato in un controllo rapido.

## 11. Risposta del committente

**In attesa.** Una prima risposta («il salto è piacevole») era nata da un malinteso: il 26 dicembre 2026 il committente ha precisato di non aver capito la domanda e di voler giocare solo la milestone. Il giudizio sul salto si raccoglie dopo il playtest sulla milestone (nota del PM).
