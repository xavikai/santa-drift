# Santa Drift Racer

Joc de curses de trineus voladors amb set rivals, partides en línia de fins a vuit persones i controls per a teclat i pantalles tàctils. [Juga al navegador](https://santa-drift-racer.pages.dev/).

| Carpeta | Contingut |
| --- | --- |
| [`PodRacer/`](PodRacer/README.md) | Projecte del joc per a Unity 6000.6.10f1 amb URP 17.6. |
| [`santa-racer-web/`](santa-racer-web/) | Exportació WebGL del joc. |
| [`online/`](online/) | Servidor de sales per a Cloudflare Workers. |
| [`tools/`](tools/) | Eines d'empaquetat web i de preparació de material de l'alumnat. |

La [guia interactiva de l'alumnat](https://santa-drift-racer.pages.dev/guia/) és pública. El [paquet de l'aula](carpeta-alumnat-santa-drift.zip) conté la plantilla de Blender per a vuit personatges i tres animals, la plantilla de Photoshop i les instruccions de prova i lliurament.

Les [cartes de missió](https://santa-drift-racer.pages.dev/guia/missions.html) s’organitzen en dues baralles, modelat 3D i UI, i inclouen el pla de les sis sessions. Cada carta de la UI agrupa els estats de la peça. Genera el catàleg i els QR amb `python tools/alumnat/genera-cartes.py` i el PDF a doble cara amb `python tools/alumnat/imprimeix-cartes.py` (Pillow i ReportLab).

Consulta les [instruccions de desplegament](DEPLOYMENT.md) i el [registre de validació](VALIDATION.md).
