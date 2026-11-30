# Santa Drift Racer · Comença aquí

Prepareu **vuit personatges i tres animals**, redissenyeu peces de la **interfície** i proveu el resultat a Unity. Repartiu les onze places entre els onze alumnes. Podeu inventar l'aspecte i el nom dels personatges.

Traieu una [carta de missió](https://santa-drift-racer.pages.dev/guia/missions.html) per alumne. El QR obre la plaça 3D, els PNG de la interfície i la prova assignada. A la pàgina de les cartes hi ha el pla de les sis sessions.

## Què hi ha al paquet

| Fitxer | Per a què serveix |
| --- | --- |
| `santa-drift-inici.blend` | Onze referències amb malla i esquelet, onze col·leccions de treball i el material de la paleta. |
| `models-referencia/` | Un GLB per cadascuna de les onze places. |
| `mides-i-limits.csv` | Mides, triangles, pes, ossos i sufix de cada plaça. |
| `paleta-santa-drift.png` i `paleta-guia.png` | Textura oficial i llegenda de colors. |
| `plantilla-ui/` | PSD, PNG de referència, mides i esquemes de la interfície. |
| `FITXA-ENTREGA.txt` | Llista dels models i fitxers que cal lliurar. |

## Models 3D amb Blender

1. Obre `santa-drift-inici.blend`. Tria una plaça a **REFERÈNCIES** i treballa a la col·lecció equivalent d’**EL MEU MODEL**. La mida de la referència és a `mides-i-limits.csv`. Una unitat és un metre.
2. Orienta el davant cap a **−Y** i mantén la base a **Z = 0**. Assigna un sol material amb la paleta oficial a **Base Color** i interpolació **Closest**. Desplega els UV dins de les caselles. Als animals, les zones **COLOR TRINEU** i **ADORNS** poden agafar els colors del garatge.
3. Duplica l'esquelet de la referència i conserva els noms dels ossos. Assigna els pesos i comprova que el model es deforma bé. Mantén-te dins del límit de triangles.
4. Posa l’arrel a l’origen de l’escena. Selecciona la malla i l’esquelet, i exporta només la selecció en **glTF Binary (.glb)** amb **+Y Up**. Fes servir el patró `curs-cognom-nom-peça.glb`. El sufix de la plaça és al CSV.

### El nom del personatge al joc

Per a cada personatge, crea un TXT amb el mateix nom base que el seu GLB. Per exemple, al costat de `3d-garcia-marta-conductor-pare-noel.glb` desa `3d-garcia-marta-conductor-pare-noel.txt` amb el text **Llum d’Hivern**. Fes servir una sola línia de fins a 32 caràcters. El sufix del GLB assigna la plaça al garatge. El TXT dona nom al personatge. La [guia web](https://santa-drift-racer.pages.dev/guia/) pot generar aquest fitxer.

## Interfície amb Photoshop

Consulta [On surt cada peça](https://santa-drift-racer.pages.dev/guia/ubicacions-ui.html) per localitzar-la en una captura del joc. Dibuixa el text i el símbol dels botons tàctils dins del PNG, tant a la imatge base com a les variants.

- Consulta els esquemes de `plantilla-ui/` i obre el PSD. Cada peça té un nom exacte i una mida de llenç al CSV.
- Crea els estats que necessitis amb els sufixos indicats, com ara `-hover`, `-premut` i `-desactivat`. El joc fa servir la peça base per als estats que no tinguin una imatge pròpia.
- Als elements amb **9-slice**, posa el detall a les cantonades i deixa el centre llis o repetible. El joc posa el text a sobre dels botons habituals. Logos, números del compte enrere i controls tàctils poden portar el text al PNG.

### Trineus amb ornaments

Per provar un trineu propi, exporta la carrosseria, els patins i els ornaments en un sol GLB. Fes servir el sufix `trineu-classic`, `trineu-esportiu` o `trineu-caramel`. En triar-lo amb el selector **Trineu**, el garatge en mostra tots els elements i colors.

## Prova a Unity

Obre el projecte `PodRacer` amb Unity **6000.6.10f1**.

1. Desa el GLB a `Assets/ALUMNAT/PERSONATGES` o `Assets/ALUMNAT/ANIMALS`, al costat del model de partida. Si fas un personatge, desa el TXT al costat del GLB. Substitueix els PNG assignats a `Assets/ALUMNAT/UI`, amb el mateix nom i les mateixes dimensions.
2. Executa **Santa Drift › Alumnat › Comprova els assets**. Revisa els avisos i corregeix els errors. Busca els personatges i els animals al garatge.
3. Obre **Santa Drift › Alumnat › Proves de la interfície** i prem **Play**. Tria la pantalla i mira-la a la pestanya **Game**. Pots activar els controls tàctils. Quan canviïs un PNG, surt de Play i torna-hi a entrar.
   Per a la carta del control d’alçada, tria **Cursa · HUD** i prova els quatre estats del selector **Resistència de vol**. Tria **En joc** per veure l’evolució de la càrrega mentre jugues.
4. Per canviar la posició dels botons, activa **Redistribueix els botons** i arrossega'ls a **Game**. Desactiva l'edició per provar-los i prem **Desa la distribució**. Pots ajustar escriptori i mòbil per separat.
5. Adjunta `Assets/ALUMNAT/UI/distribucio-ui.json` amb els PNG, la fitxa i les captures del resultat al joc.
