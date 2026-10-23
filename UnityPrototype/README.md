# Santa Drift — prova amb Unity

Prototip independent del projecte Godot. Unity **6000.4.9f1**, C# i **Universal Render Pipeline 17.4**. Art de geometria simple creat expressament per a la prova, sense recursos de Nintendo.

## Jugar al navegador

**Versió publicada: https://santa-drift-xavikai.netlify.app/**. No cal executar cap servidor ni instal·lar Unity per jugar-hi.

Les instruccions següents són per provar una compilació nova en local. El menú **Santa Drift → Build Web** de Unity genera `Builds/Web`. El repositori també inclou la còpia comprimida preparada per a Netlify a `../web`; vegeu `../DEPLOYMENT.md`.

Executa `Play-Web.cmd` (o `python serve.py`) des d'aquesta carpeta i obre **http://127.0.0.1:5197/**. Cal servir `Builds/Web` per HTTP; fer doble clic a `index.html` no carrega WebAssembly correctament. La primera càrrega descarrega el motor i pot trigar uns segons. Pensat per a ordinador amb teclat i un navegador amb WebGL 2. El llançador fa servir el Python inclòs amb Codex quan està disponible.

| Tecla | Acció |
|---|---|
| W / ↑ | Accelerar |
| S / ↓ | Frenar |
| A, D / ←, → | Girar |
| Espai + gir | Derrapar; deixar anar Espai activa l'impuls |
| E | Llançar un regal |
| R | Recol·locar el trineu a la pista |
| Esc | Pausa |
| M | Activar/desactivar els efectes de so |
| Enter | Començar / repetir en acabar tots |

## Què inclou

- Polar Sprint: circuit ample de neu amb corbes, desnivells, bosc, poble, muntanyes, arbre de Nadal i arcs il·luminats.
- Quatre trineus amb dos rens cadascun; un jugador i tres rivals amb IA. Contactes entre vehicles.
- Tres voltes. Comences amb 20 regals. Cada tret costa un regal; un impacte atura breument el rival i li fa caure fins a tres regals recuperables. També hi ha regals a la pista.
- Classificació final per **temps en segons menys regals entregats**. Guanya la puntuació més baixa.
- Derrapatge carregat en tres nivells (0,75 / 1,5 / 2,4 segons), impuls en deixar-lo anar, partícules de neu, espurnes i efectes de so originals.
- Zones turqueses d'acceleració i neu exterior que frena.
- Menú, compte enrere, marcador, pausa, resultats i pantalla completa al navegador.

Aquesta prova és local contra la IA. Encara no porta el multijugador, la personalització ni tots els circuits de la versió Godot. La conducció arcade es calcula en C# amb passos petits i col·lisions de càpsules; no utilitza WheelColliders.

## Obrir a Unity

Afegeix aquesta carpeta a Unity Hub i obre-la amb **6000.4.9f1**. Obre `Assets/SantaDrift/Scenes/PolarSprint.unity` i prem Play. La construcció visual del circuit i dels vehicles es fa en començar l'escena.

Menú **Santa Drift**:

- **Prepare prototype**: regenera la paleta, la configuració URP i l'escena inicial.
- **Validate mechanics**: simula una cursa i comprova les mecàniques principals. Resultat a `work/validation.txt`.
- **Build Web**: genera la versió per navegador a `Builds/Web` (requereix Web Build Support).

La compilació web usa fitxers sense compressió per facilitar l'allotjament estàtic. Per publicar-la, puja el contingut sencer de `Builds/Web` a un servidor HTTPS que serveixi `.wasm` com `application/wasm`.

`?qa=1` mostra un estat de diagnòstic llegible per a comprovacions de navegador. `?autoplay=1` fa que la IA condueixi també el trineu del jugador.
