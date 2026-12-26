# Briefing M2.7 · passo 2 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.7/gameplay-ia-2` · codice in `6e00918` (salto, fiato, HUD, ombra) e nel commit successivo (revisione 2, documentazione, briefing) |
| Base | `origin/task/m2.7-fuga-dai-tetti` a `328cb30` (passo 1 unito) |
| Passo dell'ordine | 2 · Salto e fatica (§4.2), con **S-11, revisione 2 applicata** (D-54, il mestiere sui tetti) |
| Build e test | 0 avvisi · 716 test verdi (nel worktree) |
| Verifica di `qualita` | da fare. Controllo rapido mio, `tools\verify.ps1 -Quick -Scenarios house,trap,interior`: QUICK GREEN su `6e00918` (164 scenari, 3 min 28 s) e sulla punta con la revisione 2 (164 scenari, 3 min 13 s); **partite di riferimento identiche seme per seme** (strada, cortile; casa e trappola verdi) |

## Che cosa ho fatto

Il giocatore sa saltare (Spazio, solo dove il livello accende `JumpEnabled`), ha il fiato in tutto il gioco, un'ombra d'atterraggio con il salto acceso, la deriva delle tegole (`IRoofWalker`) e i fattori del mestiere della revisione 2. L'HUD mostra il filo del fiato quando non è pieno. In strada nulla cambia: il salto è spento e il fiato non arriva mai a zero (corsa massima 3,7 s).

| File | Modifica |
|---|---|
| `shared/rules/JumpRules.cs` (+ `.uid`) | Nuovo: timer del bordo e della pressione, `Takes`, `TakeOff`, `Apex` |
| `shared/rules/StaminaRules.cs` (+ `.uid`) | Nuovo: `Effort`, `Max`, `EffortOf`, `Rate`, `Advance`, `Spend`, `Exhausted`, `TakesSecondWind`, `CanRun` |
| `shared/player/JumpDef.cs`, `jump.tres` (+ `.uid`) | Nuovo: numeri del salto, residente (ADR-022) |
| `shared/player/StaminaDef.cs`, `stamina.tres` (+ `.uid`) | Nuovo: numeri del fiato, residente |
| `shared/player/TradeTraitsDef.cs`, `trade_traits.tres` | Nuovo (revisione 2): quattro tabelle con chiave l'Id del mestiere, residente; Id mancante = `PushError` (+ `.uid`) |
| `shared/player/LandingShadow.tscn` | Nuovo: disco scuro, solo presentazione, `top_level`, nascosto |
| `shared/player/Player.tscn` | Righe puntuali: tre `ext_resource` (`Jump`, `Stamina`, `Traits`), nodo `GroundRay` (`RayCast3D` spento), istanza `LandingShadow` |
| `shared/player/PlayerController.cs` | `IRoofWalker`; salto, atterraggio, fiato, secondo fiato, deriva, ombra; andatura *Al passo* con Shift senza fiato |
| `shared/character/CharacterProfile.cs` | `int Sinew` (Nerbo del mestiere) |
| `shared/core/InputActions.cs`, `project.godot` | Azione `jump` su Spazio (solo quella riga in `project.godot`) |
| `shared/core/GameEvents.cs` | Evento `StaminaChanged(float valore, float massimo)` e `Stamina(...)` |
| `shared/ui/Hud.cs`, `Hud.tscn` | Filo del fiato `Breath` (uno `StitchLine` esistente, `AutoPlay = false`: **StitchLine.cs non cambia**) |
| `shared/level_kit/IRoofWalker.cs` | Revisione 2: `float PlankHoldFactor { get; }` |
| `shared/level_kit/BreakablePlank.cs` | Revisione 2: `Hold` = `HoldSeconds` × fattore del primo che la tocca, solo se `HoldSeconds` > 0 |
| `tests/.../JumpRulesTests.cs`, `StaminaRulesTests.cs`, `PlayerDataTests.cs` | Nuovi |
| `docs/tech/TECHNICAL_GUIDE.md` | §8.5 (Spazio), §18.1, nuove §18.5 salto, §18.6 fiato, §18.7 mestiere; §24.1 filo; §26.19 punti 2 e 4 |
| `docs/tech/ARCHITECTURE.md` | Tabelle del giocatore e del kit (`IRoofWalker`, `BreakablePlank`), risorse nuove |

### API

```csharp
// PlayerController (IRoofWalker)
public bool JumpEnabled { get; set; }            // spento per difetto; lo accende il livello
public JumpDef Jump; public StaminaDef Stamina; public TradeTraitsDef Traits;   // [Export], in Player.tscn
public float StaminaValue { get; }  public float StaminaMax { get; }
public bool Exhausted { get; }      public bool SecondWindUsed { get; }
public int JumpCount { get; }       public bool Airborne { get; }
public float PlankHoldFactor { get; }            // IRoofWalker, dal mestiere
public void SetSlip(Vector3 velocity);           // IRoofWalker: solo l'orizzontale, × SlipScale del mestiere

// GameEvents
public static event Action<float, float> StaminaChanged;   // (valore, massimo), solo quando cambia
public static void Stamina(float value, float max);

// BreakablePlank
public float Hold { get; }   // tenuta che vale nel tentativo

// Hud (scenari)
public bool BreathVisible { get; }  public float BreathShown { get; }
```

**Come il passo 4 accende il salto:** nel `_Ready` di `RooftopsLevel` (o all'avvio della sezione), `player.JumpEnabled = true;` sul `PlayerController` della scena. Basta questo: l'ombra compare e Spazio salta. La deriva arriva da `SlipEdge` (priorità fisica −1, come dal briefing del passo 1).

### Scelte

- **Ordine nel passo fisico** (G8): andatura → accelerazione → gravità → salto (timer e spinta) → movimento (con deriva) → atterraggio → orientamento → passi → **fiato** → visibilità → interazione → **ombra** → `PlayerChanged`. Senza deriva e con il salto spento il movimento è esattamente quello di prima (stesso ramo di codice).
- **Deriva senza integrazione**: `Velocity = propria + deriva`, `MoveAndSlide`, poi la deriva si toglie; contro un muro (`IsOnWall`) si toglie solo la parte della deriva sopravvissuta allo scivolamento, così un corpo spinto contro un muro non conserva una velocità fantasma.
- **Rumore d'atterraggio solo dopo un salto** (il corpo ha lasciato terra e la ritocca); una caduta senza salto (per esempio scendere dal bordo di G2 su G3) è muta. Rumore = 6 m × fattore del mestiere, senza superficie né `NoiseMultiplier` del profilo: l'ordine dice 6 m.
- **Andatura senza fiato**: con Shift tenuto si va *Al passo* anche se il furtivo è attivo (lettera dell'ordine: «con Shift tenuto si va al passo»).
- **Fiato e movimento**: «in movimento» è la stessa soglia dei passi (> 0,3 m/s di velocità propria, senza la deriva); Shift tenuto da fermi recupera +14/s; in aria vale l'andatura.
- **Il salto non richiede fiato**: a zero si salta lo stesso (il «salto corto» del Design §4 bis non è nell'ordine, non l'ho fatto).
- **Ombra**: un `RayCast3D` figlio spento aggiornato con `ForceRaycastUpdate()` solo con il salto acceso: nessuna query costruita, nessuna allocazione, nessun raggio in strada. Il disco sta in una scena a sé (`LandingShadow.tscn`), istanziata in `Player.tscn` e non in `Mannequin.tscn`, perché il manichino ruota e si abbassa; è presentazione (ADR-021 nello spirito).
- **Secondo fiato**: controllato dopo ogni calo (corsa e salto); vale una volta per scena, cioè per tentativo (la ripartenza ricarica la scena).
- **Filo del fiato**: `StitchLine` con `Progress` = valore/massimo (il filo si accorcia) e spessore dal 30 % al 100 % (si assottiglia); ridisegnato solo quando cambia; nascosto se pieno. Nessun testo, nessuna chiave nuova.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine (decisione, Backlog, misura) |
|---|---|---|---|
| `jump.tres` | `Push` | 4,2 m/s | ORDINE §4.2, Design n. 6 §3 |
| `jump.tres` | `CoyoteSeconds`, `BufferSeconds` | 0,12 s, 0,12 s | ORDINE §4.2 |
| `jump.tres` | `LandingNoise` | 6 m (`Impact`) | ORDINE §4.2 |
| `stamina.tres` | `BaseMax`, `MaxPerSinew` | 85, 5 | ORDINE §4.2, D-48 |
| `stamina.tres` | `RunCostPerSecond`, `JumpCost` | 14, 8 | ORDINE §4.2 |
| `stamina.tres` | `WalkGainPerSecond`, `RestGainPerSecond` | 5, 14 | ORDINE §4.2 |
| `stamina.tres` | `RecoverAt` | 30 | ORDINE §4.2 |
| `trade_traits.tres` | `SlipScale` | roofrat 0,75; gli altri 1 | REVISIONI M2.7, revisione 2 (D-54) |
| `trade_traits.tres` | `PlankHoldScale` | cutpurse 1,2; gli altri 1 | revisione 2 |
| `trade_traits.tres` | `LandingNoiseScale` | roofrat 0,6; cutpurse 0,85; gli altri 1 | revisione 2 |
| `trade_traits.tres` | `SecondWind` | poisoner 40; gli altri 0 | revisione 2 |
| `Hud.tscn` (`Breath`) | `Stitches`, `StitchHeight`, `ThreadWidth` | 17, 14, 2,5 | presentazione, mia |
| `Hud.cs` | `ThinnestThread` | 0,3 | presentazione, mia |
| `LandingShadow.tscn` | raggio, alfa | 0,32 m, 0,55 | presentazione, mia (raggio della capsula 0,35) |
| `PlayerController.cs` | `ShadowLift` | 0,02 m | presentazione: contro lo z-fighting |

Nessun numero di gioco nel C#. I valori neutri 1 e 0 di `TradeTraitsDef.Of` valgono solo nel caso d'errore (Id mancante, già segnalato con `PushError`).

## Test e scenari

- `JumpRulesTests` (14 casi): salto da terra; mai con il salto spento, con l'input bloccato o senza pressione; tolleranza del bordo (17 passi a 144 Hz sì, 18 no); tolleranza della pressione (idem); niente secondo salto; spinta e altezza 0,9 m.
- `StaminaRulesTests` (19 casi): massimo 85/95/105/110 con Nerbo 0/2/4/5; effort per andatura e movimento; −14, +5, +14, −8 e mai sotto zero; limiti 0..massimo; da pieno si corre 6,7–6,9 s e 3,7 s lasciano 43,2; senza fiato da zero fino a 30; Shift senza fiato cammina; ritorno a 30 in 6 s al passo; secondo fiato una sola volta e solo a zero.
- `PlayerDataTests` (21 casi): valori di `jump.tres`, `stamina.tres`, tabella della revisione 2 per i quattro mestieri; ogni mestiere del catalogo in ogni tabella; `Player.tscn` usa le tre risorse; le classi di dati senza numeri per difetto e residenti; `JumpEnabled` spento e mai acceso da `Player.tscn`.
- `ArchitectureTests` verdi (l'HUD usa solo `Core`; giocatore senza dipendenze nuove).
- Controllo rapido (strada, cortile, casa, trappola, scenari `house`, `trap`, `interior`): verde, partite identiche. Nessuno scenario dei tetti: sono del passo 5.

## Righe proposte per il Changelog

### Aggiunto
- Salto su Spazio (M2.7, CR-050): `PlayerController.JumpEnabled`, spento per difetto e acceso dal livello; spinta 4,2 m/s, tolleranza di 0,12 s dopo il bordo e prima di toccare terra, rumore d'atterraggio `Impact` di 6 m; numeri in `shared/player/jump.tres`, regole in `JumpRules`, con test.
- Ombra d'atterraggio: un disco sul primo corpo sotto i piedi, solo con il salto acceso (M2.7, CR-050).
- Fiato in tutto il gioco (M2.7, CR-063, D-48): massimo 85 + 5 × Nerbo, corsa −14/s, salto −8, passo +5/s, furtivo o fermo +14/s; a zero niente corsa fino a 30; numeri in `shared/player/stamina.tres`, regole in `StaminaRules`, con test; evento `GameEvents.StaminaChanged`.
- Filo del fiato nell'HUD: si accorcia e si assottiglia, compare solo quando il fiato non è pieno (M2.7, CR-063).
- Il mestiere si sente sui tetti (M2.7, D-54): scivolo delle tegole, tenuta delle assi cedevoli, rumore d'atterraggio e secondo fiato dell'Avvelenatore in `shared/player/trade_traits.tres`; `IRoofWalker.PlankHoldFactor`, `BreakablePlank.Hold`.
- Il giocatore implementa `IRoofWalker`: la deriva delle tegole si somma al movimento senza entrare nella velocità propria (M2.7, CR-050).
- `CharacterProfile.Sinew` (Nerbo) (M2.7, D-48).

### Modificato
- Guida §8.5, §18.1, §18.5–§18.7, §24.1, §26.19; Architettura, tabelle del giocatore e del kit (M2.7).

### Corretto
- Nessuno.

## Dubbi, scelte lasciate aperte, rischi

1. **Caso d'arresto §8 (gradino scavalcato)**: non verificabile in questo passo, non c'è ancora una scena con salti; da guardare negli scenari del passo 5 (`roofs_no_shortcut`). Con 0,9 m di salto e una capsula di raggio 0,35 m il cornicione di 0,6 m di G2 è sotto l'apice: è un ostacolo solo se la scena lo alza abbastanza.
2. **Landing solo dopo un salto**: chi scende da un bordo senza saltare atterra in silenzio. Con le guardie di M2.14 forse va esteso a ogni caduta (con un'altezza minima, numero nuovo da decidere).
3. **Salto senza fiato**: a zero si salta lo stesso, costo 8 che resta a 0. Il «salto corto» del Design §4 bis non è nell'ordine.
4. **Spazio è anche `skip`** (intro e avvio): nessun livello legge `skip`, quindi nessun conflitto oggi. Se un filmato dentro un livello userà `skip`, Spazio salterà il filmato e, finito, potrebbe dare un salto bufferizzato (0,12 s): improbabile.
5. **Fasce di tegole e mestiere**: con `SlipScale` 0,75 il Topo di Tetto deriva al massimo a 2,25 m/s invece di 3; la rampa resta quella della scena (1 s).
6. **Respiro affannoso sotto 30** (Design §4 bis) e testi del suggerimento del fiato: non sono nel passo 2. Nessuna chiave di testo nuova serve per l'HUD; per il passo 4 propongo `HINT_JUMP` («{jump} per saltare: di corsa si va più lontano») e `HINT_BREATH` («Senza fiato non si corre: cammina o fermati per riprenderlo»), in inglese e italiano.
7. Proposte di numeri: nessuna diversa da quelle ordinate finché non si gioca.
