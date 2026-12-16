# Briefing M2.11 · passo 1 · resa-grafica

| | |
|---|---|
| Branch | `sub/m2.11/resa-grafica-1` · ultimo commit: questo briefing |
| Base | `task/m2.11-interni-visibili` a `b59ddb1` |
| Passo dell'ordine | 1 · `RoofReveal` anche sui materiali grigi |
| Build e test | 0 avvisi · 576 test verdi (nel worktree) |
| Verifica di `qualita` | vedi rapporto del Team Leader (controllo rapido in worktree separato) |

Eseguito dal Team Leader C in persona (sessione cloud senza strumento Agent), nel worktree `/home/claude/wt/m2.11-resa-grafica-1`.

## Che cosa ho fatto

`RoofReveal` ora sfuma anche le mesh e le forme CSG con materiali qualsiasi (i `StandardMaterial3D` grigi del graybox) tramite `GeometryInstance3D.Transparency = Fade`; le mesh con `hatch.gdshader` continuano a sfumare solo con il parametro d'istanza `fade` e tengono `Transparency` a 0. Le copie solo ombra restano (R1).

| File | Modifica |
|---|---|
| `shared/render/RoofReveal.cs` | `Transparency` per le geometrie non tratteggiate; proprietà `Faded` per gli scenari |
| `dev/RevealScenarios.cs` (nuovo) | scenario `roof_reveal_fades_grey_blocks` |
| `dev/Scenarios.cs` | blocco `// M2.11` con la registrazione |

## Numeri introdotti o cambiati

Nessuno.

## Test e scenari

- `roof_reveal_fades_grey_blocks` (A5): nella scena di prova aggiunge, dopo il primo fotogramma dell'`EngravingLook`, un blocco con `StandardMaterial3D` sotto un secondo `RoofReveal` con la stessa scatola; fuori `Transparency` 0, dentro 1 entro 0,4 s, di nuovo 0 fuori; il blocco non getta ombra da sé ma ha la copia solo ombra; le 8 mesh tratteggiate della scena di prova restano a `Transparency` 0 con `fade` 1. Con `--negative` (reveal disattivato) fallisce il controllo «dentro».
- `lookdev_roof_lifts_inside` verde e invariato (6/6).

## Righe proposte per il Changelog

### Modificato
- `RoofReveal` sfuma anche i blocchi grigi (`StandardMaterial3D`) con la trasparenza del nodo; i materiali del tratteggio restano sul loro parametro `fade` (M2.11, CR-001, D-01).

## Dubbi, scelte lasciate aperte, rischi

- **Scostamento dalla lettera dell'ordine:** l'ordine dice che «ogni» geometria riceve `Transparency = Fade`. Sulle mesh tratteggiate non lo faccio: `hatch.gdshader` scrive nel buffer opaco la luce codificata (R, G, B = luce, fiamma, codice di palette) che il passaggio a schermo legge; la fusione alfa la mescolerebbe e cambierebbe la scena di prova durante la dissolvenza (contro A5, «scena di prova invariata»). Il PM può chiedere di estenderla se la preferisce letterale.
- Un materiale trasparente non scrive la profondità: dentro casa la sagoma non si disegna dietro i blocchi sfumati, che è il comportamento voluto.
