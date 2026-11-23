# Eines per regenerar el material de l'alumnat de Santa Drift

Només calen si canvieu la paleta, els models del joc o la interfície.

| Script | Què fa | Necessita |
| --- | --- | --- |
| genera-paleta.py | paleta-santa-drift.png, paleta-guia.png i paleta-santa-drift.json | Python + Pillow |
| genera-referencies.py | models de referència (GLB amb paleta i rig) i santa-drift-inici.blend, a partir de dump.json | Blender 5.2 (o el mòdul bpy) |
| genera-peces.py | peces del constructor de circuits i santa-drift-peces.blend | Blender 5.2 (o bpy) |
| genera-plantilla-ui.mjs | una imatge PNG per peça de la interfície, amb l'aspecte actual (a 2x) | Node + Playwright |
| genera-psd-ui.py | el PSD amb una capa per peça (nom.png) per a Fitxer > Genera > Recursos d'imatge | Python + psd-tools |
| genera-guia-ui.mjs | els esquemes de on va cada peça | Node + Playwright |

El fitxer dump.json (la geometria exacta dels models fets per codi) es genera amb la simulació del joc fora de Unity.
