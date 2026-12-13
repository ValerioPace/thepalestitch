# Rapporto M2.5 · La trappola (momento F) e il banco per sezioni

| | |
|---|---|
| Stato | **Bloccato** prima del passo 1 (controllo preliminare della rampa chiesto dal PM) |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 13 dicembre 2026 (S1–S4 come proposte) |
| Branch del rapporto | `sub/m2.5/team-leader` |
| Base | `task/m2.5-la-trappola` a `dd3ecae` (M2.4, M2.6, M2.9 nella milestone) |
| Postazione | `cloud` (D-38), Team Leader A, senza lo strumento Agent: i controlli sono del Team Leader nel ruolo di `qualita`, nel worktree `/home/claude/wt/m2.5-qualita` |
| Inizio · fine | 13 dicembre 2026, 18:35 · 19:25 UTC circa |
| Esito del verify | Non eseguito (nessun passo prodotto) |

## 1. In breve

Prima del passo 1 il PM ha chiesto di controllare che nella casa di M2.4 una guardia salga la rampa senza incastrarsi. **Non è così**, e il controllo ha trovato un secondo problema più grave: con la mesh di navigazione di oggi (`agent_radius` 0,5, cotta al caricamento con le porte chiuse) **nessun varco da 1,0 m della casa è percorribile**: né la porta del mercante dalla strada, né la cucina, né lo studio, né la camera. Le guardie della trappola non potrebbero entrare né cercare «stanza per stanza». La correzione è della corsia Livelli (casa, mesh) e tocca `LevelAttempt` (cottura), che l'ordine §8 vieta di toccare: **mi fermo**. Nessun file del gioco è cambiato; nessun branch di passo è stato creato.

## 2. Branch da unire, nell'ordine

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` |
|---|---|---|---|---|
| 1 | `sub/m2.5/team-leader` (solo questo rapporto) | vedi `git log` | — | — |

## 3. Criteri di accettazione

A1–A9: **non verificati**, nessun passo eseguito.

## 4. Il controllo preliminare: che cosa ho misurato

Scenari **temporanei**, non committati (testo in appendice), nella scena del prologo caricata con `LoadAtSection` (`house` per la rampa, `trap` per la mesh), seme `DefaultSeed`, Linux, Godot 4.7.2 headless, `--fixed-fps 144`.

### 4.1 La guardia sulla rampa (locomozione vera, cervello spento)

La guardia della strada viene messa nel fondaco e guidata con i suoi `LocomotionComponent.StepTowards` + `Apply` (stesso `NavigationAgent3D` e stessa capsula, raggio 0,35 m, del gioco) verso un punto del primo piano, 30 s al massimo:

| # | Partenza | Meta | Velocità | Esito |
|---|---|---|---|---|
| 0 | fondaco (22; 0; −9,5) | corridoio, sopra la cima della rampa (26; 3; −14,8) | 2,4 | **arriva** (y 3,00): la rampa si sale dal piede, nessun incastro sul fianco |
| 1 | idem | davanti alla porta dello studio (22; 3; −14,6) | 2,4 | **ferma** a (25,32; 2,80; −13,63) per 26 s |
| 2 | idem | davanti alla porta della camera (21; 3; −14,8) | 2,4 | **ferma** a (25,32; 2,79; −13,62) per 26 s |
| 3 | idem | studio (22; 3; −14,6) | 1,5 | **ferma** a (25,26; 2,88; −13,73) per 24 s |
| 4 | idem | corridoio (23,5; 3; −14,5) | 1,5 | **ferma** a (25,26; 2,88; −13,73) per 20 s |
| 5 | idem | camera (19; 3; −13) | 2,4 | il percorso finisce in **cucina al piano terra** (19,0; 0; −13,0): la camera non è sulla mesh raggiungibile |

**Il problema della rampa non è sul fianco (M2.9 §7 punto 2) ma in cima.** Quando la meta è a ovest nel corridoio, il percorso piega verso ovest dal punto (25,75; 3,25; −13,75), prima che la guardia sia uscita dalla rampa (il bordo alto è a z −14): la capsula, ancora a y 2,8, urta lo spigolo est del solaio e del muro `First/StudyWall2` (x 23…25, z −13,5…−13,0, base a y 3) e resta lì. Con la meta dritta a nord (riga 0) non succede. Tutte le mete delle guardie di F (corridoio, studio, camera, abbaino) stanno a ovest della rampa.

Prima versione del controllo, con il cervello acceso e un rumore nel corridoio: da (24,3; 0; −10,8) la guardia sale a y 2,93 in 4,2 s (meta a nord, come la riga 0); dalle altre partenze non sente il rumore attraverso il solaio o non ha percorso: dati non conclusivi, sostituiti dalla tabella sopra.

### 4.2 La mesh di navigazione della casa (sezione `trap`, porta d'ingresso e porta dello studio aperte)

`NavigationServer3D.MapGetPath` sulla mappa della guardia, dopo la cottura di `LevelAttempt`:

| Da → a | Esito | Il percorso finisce a |
|---|---|---|
| strada (22; 0; −6,5) → fondaco (22; 0; −9,8) | **no** | (22; 0,5; −7,25), fuori dalla porta |
| fondaco → cucina (18,5; 0; −13) | **no** | (21,5; 0,5; −11,25), davanti al varco |
| fondaco → corridoio, cima della rampa (25,75; 3; −14,8) | sì | (25,75; 3,48; −14,68) |
| corridoio (24; 3; −14,6) → studio (22; 3; −11), porta aperta | **no** | (22; 0,5; −11), **al piano terra** sotto lo studio |
| corridoio → camera (19; 3; −13) | **no** | (21,75; 3,5; −14), davanti alla porta |
| fondaco → tra le balle (23; 0; −12,5) | **no** | (23; 0,5; −11,25) |

Cause probabili (da confermare dalla corsia Livelli):
1. **Varchi da 1,0 m con `agent_radius` 0,5** (`navmesh` nella scena del prologo): l'erosione chiude ogni varco largo 1 m (porta d'ingresso, porta della cucina, porta dello studio, porta della camera); M2.4 ha provato la raggiungibilità con la mappa di `ReachabilityMap`, che usa una mesh di prova propria, non quella delle guardie.
2. **Cottura una volta sola, con le porte chiuse** (`LevelAttempt.OnLevelReady`): `DoorLeaf.Open()` toglie il collider ma la mesh non si ricuoce; anche con varchi più larghi la porta d'ingresso e quella dello studio resterebbero chiuse per le guardie.
3. **Cima della rampa senza pianerottolo**: la mesh lascia piegare verso ovest mentre la capsula è ancora sotto il solaio.

Effetto su M2.5: le guardie di `trap_guards.tscn` nascono fuori dalla porta (x 22) e non hanno un percorso per entrare; dentro, non raggiungono studio, camera, cucina né i ripari tra le balle (i nascondigli del §4.3). La sezione F come scritta non si può costruire né misurare (D-09) senza correggere prima la casa o la navigazione.

## 5. Che cosa è cambiato

Niente nel gioco. Solo questo rapporto.

## 6. Deviazioni dall'ordine

Nessuna: il controllo preliminare l'ha chiesto il PM; ordine §8 e `CLAUDE.md` §3 dicono di fermarsi.

## 7. Domande e blocchi

**B-1 (per il PM, arbitrato con la corsia Livelli).** Come rendere la casa percorribile dalle guardie prima di M2.5? Opzioni viste, nessuna scelta da me:

| # | Opzione | Chi | Effetti |
|---|---|---|---|
| a | Varchi delle porte a 1,5 m (o più) nei moduli della casa, più un pianerottolo o un parapetto in cima alla rampa | Livelli (casa di M2.4) | Cambia la pianta; la strada resta identica solo se le facce esterne e la porta non cambiano (va riprovato con le partite) |
| b | `agent_radius` della mesh a 0,35–0,4 (la capsula è 0,35) | Livelli / PM (scena del prologo) | Cambia la mesh anche in strada: probabile cambio delle partite di strada, quindi è un cambio di gameplay della strada (vietato da questo ordine) |
| c | Ricottura della mesh all'apertura di una porta (`DoorLeaf.Opened`) o porte escluse dalla cottura | Piattaforma (`LevelAttempt`, `DoorLeaf`) | Tocca `LevelAttempt`, vietato in M2.5 §5 e §8; costo della ricottura da misurare |
| d | `NavigationLink3D` attraverso le porte e in cima alla rampa | Livelli | Non corregge da solo l'erosione dentro le stanze piccole; aggiunge nodi |

Servono probabilmente (a o b) **e** (c o d). Il passo 1 di M2.5 (`Rouse`, `ScriptedGraceScale`) e il passo 2 (`Hammer`, `TimedArrival`) non dipendono dalla casa e potrebbero partire subito, se il PM lo ritiene utile: lo decide il PM; io non li ho avviati perché l'istruzione era di fermarsi prima del passo 1.

**B-2 (osservazione).** Lo scenario `floor_guard_climbs_to_a_noise` di M2.9 sale la rampa dritto verso la meta, nella scena di prova: non copre una meta a lato della cima. Proposta: uno scenario della casa «la guardia va dal fondaco allo studio, alla camera, alla cucina» con la mesh vera, nella correzione della corsia Livelli (l'appendice è un punto di partenza).

## 8. Proposte per i documenti del Project Manager

- **Backlog**: voce nuova, tipo difetto, priorità alta, blocca M2.5: «Casa del mercante non percorribile dalle guardie: varchi da 1 m chiusi dall'erosione della mesh (`agent_radius` 0,5), mesh cotta a porte chiuse, cima della rampa che incastra chi gira a ovest» (prove: §4 di questo rapporto).
- **STATO.md**: M2.5 *Bloccato* in attesa di B-1.

## 9. Checklist di playtest proposta

Nessuna (nessun cambiamento). Per il playtest di M2.4 sul PC: con F3, guardare se una guardia può comunque entrare nella casa.

## 10. Tempi e costi

| Agente | Passi | Tipo | Durata | Token |
|---|---|---|---|---|
| Team Leader (lettura dell'ordine e dei documenti, rapporto) | — | — | circa 15 min | dal comando `/cost` |
| Team Leader come `qualita` (controllo preliminare, 4 esecuzioni dello scenario temporaneo) | — | qualità | circa 20 min (di cui 10 persi per un errore di compilazione dello scenario temporaneo, che ha fatto partire Godot senza le classi) | — |
| **Totale produzione** | | | 0 | |
| **Totale qualità** | | | circa 20 min | |

Banchi eseguiti: nessuno. Turni del PC: nessuno (solo esecuzioni brevi di uno scenario).

## Appendice · Scenario temporaneo usato (non committato)

Da aggiungere a `dev/` con una riga in `Scenarios.All` (`tmp_ramp_check`, `tmp_nav_check`); seme `DefaultSeed`.

```csharp
using System.Threading.Tasks;
using Godot;
using ThePaleStitch.Actors;
using ThePaleStitch.Core;
using ThePaleStitch.Senses;
using ThePaleStitch.Rules;
using ThePaleStitch.Frontend;

namespace ThePaleStitch.Dev;

public static partial class Scenarios
{
    private static async Task TmpRampCheck(ScenarioContext c)
    {
        var starts = new[] { new Vector3(22f, 0f, -9.5f), new Vector3(22f, 0f, -9.5f), new Vector3(22f, 0f, -9.5f), new Vector3(22f, 0f, -9.5f), new Vector3(22f, 0f, -9.5f), new Vector3(22f, 0f, -9.5f) };
        var targets = new[] { new Vector3(26f, 3f, -14.8f), new Vector3(22f, 3f, -14.6f), new Vector3(21f, 3f, -14.8f), new Vector3(22f, 3f, -14.6f), new Vector3(23.5f, 3f, -14.5f), new Vector3(19f, 3f, -13f) };
        var speeds = new[] { 2.4f, 2.4f, 2.4f, 1.5f, 1.5f, 2.4f };
        int k = -1;
        var noise = new Vector3(25.75f, 3f, -15f);
        foreach (var s in starts)
        {
            k++;
            await c.LoadAtSection(Routes.Prologue, "house", 0);
            await c.Wait(0.3);
            var p = c.Player; var g = c.Guard;
            p.GlobalPosition = new Vector3(18.5f, 3.05f, -13f); p.Velocity = Vector3.Zero; p.ResetPhysicsInterpolation();
            await c.Tap(InputActions.Sneak);
            g.PostAt(s + Vector3.Up * 0.05f, 0f);
            await c.Frames(6);
            g.SetPhysicsProcess(false);
            var target = targets[k];
            float highest = 0f; double reached = -1; double maxStuck = 0, stuck = 0; Vector3 last = g.GlobalPosition;
            for (int f = 0; f < 60 * 30; f++)
            {
                float dt = (float)ScenarioContext.Step;
                Vector3 mv = g.Locomotion.StepTowards(target, speeds[k], dt);
                g.Locomotion.Apply(mv, dt);
                await c.Frames(1);
                highest = Mathf.Max(highest, g.GlobalPosition.Y);
                if (reached < 0 && g.GlobalPosition.Y >= 2.5f && ScenarioContext.Flat(g.GlobalPosition, target) < 0.8f) { reached = f / 60.0; break; }
                if (g.GlobalPosition.DistanceTo(last) < 0.003f) { stuck += dt; maxStuck = System.Math.Max(maxStuck, stuck); } else stuck = 0;
                last = g.GlobalPosition;
            }
            var agent = g.GetNode<NavigationAgent3D>("NavAgent");
            c.Note($"start {s}: state {g.Current}, pos {g.GlobalPosition}, highest {highest:0.00}, reached2.5 at {reached:0.0}, path {string.Join(" ", agent.GetCurrentNavigationPath())}");
            c.Check($"#{k} to {target} at {speeds[k]} m/s within 30 s", reached >= 0, $"highest {highest:0.00} at {g.GlobalPosition}, state {g.Current}, longest still {maxStuck:0.0}s");
        }
    }
}
public static partial class Scenarios
{
    private static async Task TmpNavCheck(ScenarioContext c)
    {
        await c.LoadAtSection(Routes.Prologue, "trap", 1);
        await c.Wait(0.5);
        var g = c.Guard;
        Rid map = g.GetNode<NavigationAgent3D>("NavAgent").GetNavigationMap();
        var pairs = new (string, Vector3, Vector3)[]
        {
            ("street -> storeroom", new Vector3(22f, 0f, -6.5f), new Vector3(22f, 0f, -9.8f)),
            ("storeroom -> kitchen", new Vector3(22f, 0f, -9.8f), new Vector3(18.5f, 0f, -13f)),
            ("storeroom -> ramp head corridor", new Vector3(22f, 0f, -9.8f), new Vector3(25.75f, 3f, -14.8f)),
            ("corridor -> study (door open)", new Vector3(24f, 3f, -14.6f), new Vector3(22f, 3f, -11f)),
            ("corridor -> chamber", new Vector3(24f, 3f, -14.6f), new Vector3(19f, 3f, -13f)),
            ("storeroom -> between bales", new Vector3(22f, 0f, -9.8f), new Vector3(23f, 0f, -12.5f)),
        };
        foreach (var (name, a, b) in pairs)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(map, a, b, true);
            Vector3 end = path.Length > 0 ? path[^1] : Vector3.Inf;
            bool ok = path.Length > 0 && end.DistanceTo(b) < 0.8f;
            c.Check($"nav {name}", ok, $"ends at {end}, {path.Length} points, from {(path.Length > 0 ? path[0] : Vector3.Inf)}");
        }
    }
}
```
