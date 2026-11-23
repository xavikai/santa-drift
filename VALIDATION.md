# Plantilla i cartes per a onze alumnes

- El paquet conté vuit GLB de personatge i tres GLB d'animal. La plantilla s'ha reobert a Blender i conté onze referències amb malla i esquelet i onze col·leccions de treball.
- Unity ha carregat el vuitè model amb el seu esquelet i l'ha seleccionat des del garatge. Una sala temporal del servidor públic ha acceptat i retransmès el vuitè personatge.
- Les cartes reparteixen les onze places 3D i encàrrecs de UI amb fitxers diferents. El calendari suma 20 hores en sis sessions.

# Edició de la distribució a Unity

- A l'escena `ProvesUI`, una prova en Play ha arrossegat el botó **Partida Local**, ha desat el JSON i ha comprovat que la posició es recupera en tornar a entrar a Play.
- La posició d'escriptori queda separada de la de mòbil. El garatge i els controls tàctils també s'identifiquen com a elements editables.

# Unity 6000.6.10f1 i mostrari de la guia · 23/11/2026

- El projecte s'ha obert i desat amb Unity 6000.6.10f1 (40e81493c67d). Les validacions de Unity i l'exportació WebGL han passat.
- La guia mostra cinc referències de personatge, tres d'animal, tres de trineu i les 46 peces de la UI. La selecció d'imatges, l'estat dels botons i la visualització en escriptori i mòbil s'han comprovat al navegador.

# Garatge de tres selectors · 23/11/2026

- El teclat recorre Personatge, Trineu i Animal. Canviar de personatge conserva l'animal triat.
- Unity importa el trineu complet i li aplica la paleta original de l'alumnat. El comprovador indica com incorporar al GLB els ornaments que s'havien exportat per separat.
- El protocol de sales continua acceptant el format de sis camps dels clients anteriors.

# Guia d'aula i escena de proves · 23/11/2026

- Unity: un GLB importat amb un TXT al costat mostra el nom personalitzat al garatge i a la cursa local. El comprovador detecta noms amb diverses línies o de més de 32 caràcters.
- La previsualització de Unity obre la interfície real del joc i mostra el menú, les opcions, la pantalla de sales, el garatge, el compte enrere, el HUD, la pausa, els resultats i els controls tàctils.
- Blender: vuit referències amb esquelet i vuit col·leccions de treball, cinc de personatge i tres d'animal.

# Santa Drift Racer v0.2.0 · 23/11/2026

- Unity 6000.6.8f1: tres curses completes amb vuit corredors, salts i aterratges, habilitats i controls tàctils. La validació dels recursos de l'alumnat ha acabat amb zero errors i zero avisos.
- Prova del control remot d'alçada: el trineu puja amb la barra al màxim i torna a terra amb la barra al mínim. La prova d'agrupació conserva la geometria, els materials i les articulacions.
- El protocol de sales passa les proves locals. El WebGL s'ha compilat i empaquetat amb verificació de gzip, i s'ha comprovat en un navegador que mostra el menú i inicia una cursa amb vuit corredors.

# Agrupació de peces dels corredors i slider d'alçada — 10/11/2026

- `RacerPerformanceChecks`: els vuit corredors passen de 1.017 a 392 MeshRenderers actius (61,5% menys). Es comparen triangles per material i límits calculats amb els vèrtexs transformats abans/després; les articulacions dels animals continuen funcionant. Aquesta xifra no és una mesura d'FPS ni de crides de dibuix visibles.
- Les peces rígides es combinen per material i articulació. No es redueixen triangles, resolució ni materials. Els models articulats de l'alumnat es conserven. Verificats els canvis repetits de càrrega i que destruir una còpia del garatge no destrueix les malles originals.
- Evitades actualitzacions repetides del text dels noms i del color de les espurnes quan no han canviat.
- Corregit el servidor de sales: ara reenvia `climb`, `manual` i `level`. El slider dels convidats abans perdia aquests valors. Proves de protocol: nivells 0 i 1, valors fora de rang, valors invàlids i clients antics.
- Publicat el Worker `e0047944-b1ba-452a-a6e0-b043f9273bc7`. `node online/live-check.mjs` passa amb vuit connexions reals i comprova també els tres camps d'alçada rebuts per l'amfitrió.
- Partida de dos Unity WebGL al servidor públic, sala temporal `CA2A5E`, circuit Bosc dels Rens. Convidat amb controls mòbils simulats: gas, arrossegar el slider amunt i avall. Observada la pujada del trineu i la tornada a terra. Evidències `.local/online-slider-up.png`, `.local/online-slider-down.png` i `.local/online-slider-test.json`. Sala tancada en acabar; pendent prova en telèfon físic.
- Unity: validacions de corredors/alçada, interpolació online i música correctes; exportació WebGL correcta.

# Prova online de dos clients reals — 10/11/2026

- Versió pública `https://santa-drift-racer.pages.dev/`, amb dos jocs Unity WebGL independents al navegador i servidor real de sales Cloudflare. Sala temporal `C716F7`, circuit Poble de Nadal; dos humans i sis rivals de màquina.
- Creació, entrada, preparats i inici compartit correctes. Acceleració i girs esquerra/dreta provats en amfitrió i convidat. El convidat ha activat derrapatge de nivell 1 i impuls en deixar-lo anar.
- Sessió d'uns 129 segons de cursa; 2.104 snapshots rebuts pel convidat, sense desconnexions. Mostra puntual: 64 snapshots en 4,325 segons (14,8/s; això mesura recepció de xarxa, no FPS de renderitzat).
- Captures successives durant girs del convidat: no s'han reproduït salts bruscos de rotació en les seqüències observades. No s'ha mesurat quantitativament el temps de cada imatge ni el retard d'entrada a pantalla; les captures no constitueixen un benchmark de fluïdesa.
- Sense errors de WebSocket observats als registres recollits. Hi ha avisos d'arrencada del navegador sobre shaders de diagnòstic, metadades d'àudio encara no carregades i sincronització de dades persistents.
- Evidència local: `.local/online-two-player-test.json`, `.local/online-two-player-host.png` i `.local/online-two-player-guest.png`. Sala tancada en acabar.
- Límit: dues instàncies al mateix ordinador a través del servidor públic. Pendent reproduir la prova entre mòbils i connexions diferents, amb latència i càrrega reals dels jugadors.
