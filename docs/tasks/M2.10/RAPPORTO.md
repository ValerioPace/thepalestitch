# Rapporto M2.10 · Suono minimo

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 (S1–S4 come proposte) |
| Branch del rapporto | `sub/m2.10/team-leader` |
| Base | `task/m2.10-suono-minimo` a `dd3ecae`; punta integrata verificata `b05d7f9` (registro turni `b3ee598`) |
| Inizio · fine | 13 dicembre 2026 19:03 · 19:55 UTC, sessione cloud Linux (D-38), Team Leader B |
| Esito del verify | **VERIFY: GREEN** su `b05d7f9` — 529 test (d'architettura compresi), 428 controlli negli scenari; partite identiche; avviso Jolt tollerato 1 |

## 1. In breve

Il prologo e il cortile hanno un suono, tutto generato da codice (S1): passi per le sette superfici forti quanto il loro raggio di rumore, campana che segue la maschera, raschio e scatto della serratura, cigolio delle due porte di M2.4, grida posizionate, accordo all'allarme. Un nodo `Audio` (`SoundBoard`) in fondo alla scena di gioco ascolta eventi che esistevano già: il gioco non sa che c'è, e le partite sono identiche seme per seme. Niente da decidere per proseguire; i volumi e i timbri vanno sentiti in cuffia (§9).

**Senza lo strumento Agent.** In questa sessione non c'era lo strumento per lanciare i subagenti: i tre passi li ha eseguiti il Team Leader uno alla volta, con le regole di `kit-di-livello` e `qualita`, produzione e verifica in worktree separati (`m2.10-kit-di-livello-1`, `-2`, `m2.10-qualita-3`; controllo rapido sempre in `m2.10-qualita`). La verifica quindi non è indipendente nel senso di CLAUDE.md §5.1: la revisione del PM sostituisce quella di un secondo agente.

## 2. Branch da unire, nell'ordine

Già uniti nel task (`git merge --no-ff`), nell'ordine:

| # | Branch | Ultimo commit | Briefing | Controllo rapido |
|---|---|---|---|---|
| 1 | `sub/m2.10/kit-di-livello-1` | `98f8b23` | [sub/kit-di-livello-1.md](sub/kit-di-livello-1.md) | QUICK GREEN (519 test, 16 controlli, partite identiche), 2 min 46 s |
| 2 | `sub/m2.10/kit-di-livello-2` | `59d8253` | [sub/kit-di-livello-2.md](sub/kit-di-livello-2.md) | QUICK GREEN con `scenes_load`, `group_yard_loads`, `prologue_is_wired_with_the_kit`, `scene_reload_survives_gc`, `lock_hint_survives_bell`, `worn_steps_creak`, `noises_are_emitted_in_physics` (67 controlli), 3 min 59 s |
| 3 | `sub/m2.10/qualita-3` | `071ffd8` | [sub/qualita-3.md](sub/qualita-3.md) | QUICK GREEN con `sound_*` e `interior_playability_reference` (529 test, 32 controlli), 1 min 48 s |

Merge: `16a22ac` (1), `9ba0cf1` (2), `b05d7f9` (3). Poi `docs/tasks/turni/m2.10.md` (`b3ee598`) e questo rapporto. Ordini di sincronizzazione per M2.10 in `STATO.md`: nessuno (controllato all'inizio e prima dei merge; la milestone è avanzata a `671ab82` con M2.1, non unita perché nessun ordine lo chiede).

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, nessuna riga `ERROR`/`WARNING` | Verificato | `tools/verify.sh` su `b05d7f9`: GREEN, 529 test, 428 controlli, 9 min 37 s; solo l'avviso Jolt tollerato. Il driver audio fittizio non ha dato avvisi |
| A2 | Partite identiche seme per seme dopo ogni passo | Verificato | controlli rapidi dei tre passi e `verify`: `playability_reference` (prologo), `group_playability` (cortile), `interior_playability_reference` (D–E) identiche alle registrate |
| A3 | Il gioco non dipende dal suono; il suono non emette né avanza nel passo fisico | Verificato | `ArchitectureTests.The_game_does_not_depend_on_the_sound`, `The_sound_only_listens` (6 regole), confini di `shared/audio` |
| A4 | Passi per sette superfici, volume dal raggio mascherato | Verificato | `sound_steps_follow_surface` (4 controlli) |
| A5 | Campana che segue la maschera, periodica e a martello | Verificato (martello simulato) | `sound_bell_follows_mask`: errore 0,00 dB, salita/tenuta/discesa, muta a fine rintocco; a martello maschera tenuta 4 s senza rintocchi → suona sempre a 0 dB. M2.5 non è unito: il vero modo a martello si prova al playtest dopo il suo merge |
| A6 | Serratura, porte, grida, allarme agganciati agli eventi esistenti | Verificato | `sound_lock_and_door` (3 raschi per 3 rumori `Tool`, 1 scatto, 1 cigolio per 2 aperture), `sound_shout_and_alarm` (3 grida nel punto, 1 accordo per 2 allarmi) |
| A7 | Generati da codice, deterministici; nessun file né strumento; numeri solo nella banca | Verificato | `SoundSynthTests` (10 test su ogni suono della banca: stessi byte, picco ≤ −1 dBFS, durata, bus e volumi); diff: nessun file audio, nessun pacchetto |
| A8 | Nessun «leaked at exit», nessuna cache statica; sintesi ≤ 50 ms | Verificato (cloud) | `sound_survives_scene_reload` + `verify` senza «leaked»; sintesi 21,9 e 22,5 ms nel `verify` (32,3 e 22,7 ms nello scenario del passo 3), build Debug, cloud carico. Misura sul PC: da fare al playtest |
| A9 | Nessun file fuori dal §5; `PrologueLevel.cs` invariato | Verificato, con una nota | `git diff --stat dd3ecae..b05d7f9`: `PrologueLevel.cs`, kit, `project.godot`, `tools/`, `dev/golden/`, `strings.csv` invariati. File in più: `shared/audio/SoundDef.cs` (vedi §6) |

## 4. Numeri prima e dopo

| Misura | Prima (`dd3ecae`) | Dopo (`b05d7f9`) |
|---|---|---|
| Banco | registro di `STATO.md` §5 (M1.8: 92 %, negligenti 0/50); non rimisurato (tipo *partite identiche*) | invariato: partite identiche |
| Partite di riferimento | — | identiche (prologo, cortile, interno D–E); nulla rigenerato |
| Test unitari | 509 | 529 |
| Controlli negli scenari (`verify`) | 412 (verify di M2.9) | 428 |
| Sintesi al caricamento del prologo | 0 | 21,9–32,3 ms (Debug, cloud) |
| Caricamento del prologo nello scenario (con allineamento dei fotogrammi) | non misurato (vedi §6) | 92–285 ms |

Numeri nuovi (dettaglio nei briefing 1 e 2):

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `default_bus_layout.tres` | `Master`/`Effects`/`Ambience`/`Voice`/`Music` | 0 / −6 / −8 / −4 / −10 dB | S2 |
| `sound_bank.tres` | `ReferenceRadius`; volume dei passi | 9 m; 0 dB | S2 |
| `sound_bank.tres` | volumi degli altri suoni | campana 0, raschio −6, scatto −3, porta −3, grido −2, accordo −3 dB | proposta del TL (S2: «valori al playtest») |
| `sound_bank.tres` | bus | passi, serratura, porte `Effects`; campana `Ambience`; grido `Voice`; accordo `Music` | proposta del TL |
| `sound_bank.tres` | timbri | vedi briefing 1 | scelte di sintesi, solo presentazione |

## 5. Che cosa è cambiato

| Passo | File principali | Modifica |
|---|---|---|
| 1 | `shared/audio/synth/SoundSynth.cs`, `SoundBank.cs`, `SoundDef.cs`, `sound_bank.tres`, `default_bus_layout.tres`, `SoundSynthTests.cs`, una riga del `.csproj` dei test | sintetizzatore puro con otto generatori, banca residente con 13 chiavi (S3), cinque bus (S2) |
| 2 | `shared/audio/SoundBoard.cs`, `thepalestitch_prologue.tscn` (2 `ext_resource`, nodo `Audio` in fondo), `GroupYard.tscn` (idem, sotto la radice) | ascolto degli eventi della tabella §4.2, 4 + 6 player creati una volta, flussi posseduti e rilasciati; campana e accordo sintetizzati senza seno per campione |
| 3 | `dev/SoundScenarios.cs`, `dev/scenes/SoundSmoke.tscn`, blocco `// M2.10` di `Scenarios.cs`, `ArchitectureTests.cs` | 5 scenari (16 controlli, tutti rossi con `--negative`), 10 test d'architettura |
| Doc | Guida §21.8, §26.15, §29.2; Architettura §4, §6.8, §9, §13.9 | come da ordine §7 |

## 6. Deviazioni dall'ordine

1. **`shared/audio/SoundDef.cs`**, file non elencato al §4: una risorsa C# annidata nella banca vuole il proprio file con il nome della classe. Sta in `shared/audio/`, cartella assegnata alla corsia.
2. **Tempo di caricamento «prima» (§3)** non misurato sulla punta del task: una sonda GDScript (`-s`) su questo progetto non termina in headless, e lo `ScenarioRunner` non ha uno scenario che lo misuri senza toccare `dev/` nel passo 1. Al suo posto si misura direttamente il costo aggiunto: `SoundBoard.SynthesisMs` (cronometro intorno alla sintesi, l'unico lavoro nuovo al caricamento), riportato da `sound_survives_scene_reload`.
3. **Attesa al rilascio** in `SoundBoard._ExitTree` (al massimo 200 ms reali, solo se un suono suona ancora): senza, lo `ScenarioRunner` che esce subito dopo aver scaricato la scena faceva segnalare a Godot `AudioStreamWAV` + `AudioStreamPlaybackWAV` «leaked at exit» (campana in anello in `prologue_is_wired_with_the_kit`). Non tocca il tempo di gioco né il `verify` (nessun filtro nuovo).
4. **Sintesi riscritta nel passo 2** (campana con fasore rotante, accordo con oscillatori locali): la prima versione impiegava 170–260 ms in Godot (Debug); ora 22–32 ms.
5. **Porte:** agganciate le due nominate (mercante e studio); l'imposta dell'abbaino, anch'essa `DoorLeaf`, no.

## 7. Domande e blocchi

Nessun blocco. Da sentire e decidere al playtest (si cambiano nel `.tres` e nel layout, senza codice):
- volumi non fissati da S2 e assegnazione dell'accordo al bus `Music` (alternativa: `Effects`);
- qualità del grido sintetico (ordine §8: se non è accettabile, S1 alternativa con un file CC0 fornito dal committente, in `shared/audio/cc0/`);
- se far cigolare anche l'imposta dell'abbaino (`DormerShutter`).

## 8. Proposte per i documenti del Project Manager

- **Changelog:** righe nei tre briefing.
- **Backlog:** CR-007 **divisa**: prima parte (bus, passi per superficie, campana, serratura, porte, grida, accordo) *In verifica* con M2.10; restano voce narrante (con D-36/M2.2), musica e opzioni di volume nel menu (M6). CR-002 resta a M4: il suono reale è già separato dal modello di propagazione.
- **ADR nuova (numero dal PM):** «Suono di sola presentazione» — il suono ascolta eventi e `NoiseBus`, non emette né decide, nessun file fuori da `shared/audio/`, `levels/`, `dev/` usa `ThePaleStitch.Audio`; flussi posseduti dal nodo del livello, nessuna cache statica; sintesi da codice deterministica (G8, G11). Controllata da `ArchitectureTests`.
- **Registro degli strumenti:** Audacity non serve in M2 (nessun file audio; S1).
- **Conflitto atteso con M2.5** in coda a `thepalestitch_prologue.tscn` (righe `ext_resource` e nodo in fondo, dopo `Visual`): tenere entrambe le aggiunte. Dopo il merge di M2.5 conviene rilanciare `sound_bell_follows_mask` e provare il martello in F al playtest.

## 9. Checklist di playtest proposta (in cuffia)

1. Vicolo e strada: camminare, poi furtivo (S), poi correre, su ciottoli, paglia, fango, ghiaia, legno — passi diversi per superficie; il furtivo appena udibile, la corsa forte; gli anelli a terra e il volume vanno d'accordo.
2. Aspettare la campana — sale, tiene, si spegne insieme all'icona dell'HUD; mentre suona, i propri passi si attenuano come gli anelli.
3. Serratura del mercante — un raschio a ogni anello del rumore, poi lo scatto all'apertura; la porta del mercante cigola quando cede.
4. Scala della casa: al centro (assi che scricchiolano, forti) e lungo il muro (sordi, deboli).
5. Porta dello studio — cigolio all'apertura.
6. Farsi prendere — un accordo cupo, una volta sola; alla ripartenza il suono riparte pulito.
7. Cortile (`GroupYard`, dal pannello di sviluppo): farsi vedere da una guardia — il grido viene dalla sua direzione; l'altra guardia accorre.
8. Pannello *Audio* dell'editor: abbassare `Effects` e risentire (passi e serratura più bassi, campana e grida no).
9. Nel log di Godot cercare il tempo di sintesi: lanciare `sound_survives_scene_reload` sul PC (nota `synthesis … ms`, budget 50 ms) e `verify.ps1` completo.
10. Dopo il merge di M2.5: la campana a martello in F suona senza pause.

## 10. Tempi e costi

Tempi da orologio della sessione (UTC); nessun subagente lanciato, quindi niente token per agente.

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader (lettura, coordinamento, rapporto) | — | — | ≈ 10 min | dal comando `/cost` a fine sessione |
| come `kit-di-livello` | 1, 2 | produzione | ≈ 25 min (di cui ≈ 10 persi per una sonda Godot che non terminava) | — |
| come `qualita` | 3 (scenari e regole) | produzione | ≈ 6 min | — |
| come `qualita` | controlli rapidi 1–3, `verify` | qualità | 2 min 46 s + 3 min 59 s + 1 min 48 s + 9 min 37 s ≈ 18 min | — |
| **Totale produzione** | | | ≈ 31 min | |
| **Totale qualità** | | | ≈ 18 min | |
| **Quota qualità** | | | ≈ 37 % del tempo | obiettivo < 35 % |

Sopra l'obiettivo di poco: il `verify` completo (9,5 min su 2 CPU condivise con altri due Team Leader) è un costo fisso che pesa su un task di produzione breve.

Turni del PC (registro `docs/tasks/turni/m2.10.md`): un turno, `verify` completo 19:40–19:50, avviato dopo aver letto le ultime righe di `turni/m2.1.md` (C, chiusa 19:24) e `turni/m2.5.md` (A, chiusa 19:35). I controlli rapidi sono rimasti sotto i 5 minuti. Banchi completi eseguiti: nessuno (tipo *partite identiche*).
