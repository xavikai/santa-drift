# Validació del prototip 02 — Rally dels Regals

Comprovat el 23 d'octubre de 2026 amb Godot 4.7.2 .NET, SDK 10.0.300, runtime .NET 8 i OpenGL Compatibility a Windows.

- Compilació correcta: 0 errors i 0 avisos.
- MECHANICS PASS: 23 comprovacions de càrrega inicial, cost del tret, cooldown, pèrdua i aparició de tres paquets, immunitat, recollida per atacant i víctima, absència de duplicacions, inventari insuficient, recollida de la IA, recuperació sense restaurar càrrega, superfícies, obstacles, classificació, congelació dels regals entregats i reinici.
- HANDLING PASS: acceleració, gir, derrapatge, càrrega, impuls, frenada, recol·locació, pausa i canvi de color, passant per entrades de teclat sintetitzades.
- SMOKE PASS: impacte real de projectil amb detecció contínua, tres regals caiguts, quatre corredors completant tres voltes amb punts de control ordenats i classificació final pel temps menys els regals.
- Captura real de la versió nova: Preview.png. S'hi han revisat comptador de càrrega, bonificació, minimapa del traçat nou i accelerador.
- Revisió visual de la taula final amb exemple d'empat i un corredor més lent que guanya gràcies a la càrrega: correcta. La taula separa temps real, regals i temps final.

Les proves de cursa fan servir pilot automàtic per al jugador. No substitueixen una valoració humana de la dificultat, la sensació del derrapatge ni l'equilibri estratègic. Les proves de connexió online es documenten al final d'aquest fitxer.

## Validació de la versió 03 — Viaducte Polar

- Compilació final correcta amb 0 errors i 0 avisos.
- MECHANICS PASS i HANDLING PASS després d'adaptar el circuit a tres dimensions.
- JUMPS PASS: relleu superior a 24 m, diferència transversal del peralt superior a 4 m, cerca del traçat independent de l'altitud, enlairament i vol balístic a les tres rampes, impuls per truc en aterrar, separació vertical de regals i projectils i recuperació sobre el viaducte.
- SMOKE PASS: els quatre corredors completen les tres voltes amb regals i classificació. El jugador automàtic fa 9 salts i 9 aterratges; els rivals en fan 8, 8 i 9, amb 9 aterratges cadascun (una rampa es baixa sense impuls quan no hi ha prou velocitat). La classificació continua ordenada pel temps menys la càrrega.
- Revisió de captures reals del traçat elevat i del trineu en vol. Ajustats la distància de la vista general, el peralt del vehicle i el seguiment vertical de la càmera.

Les proves de vol utilitzen seguiment automàtic per la trajectòria horitzontal i el mateix controlador vertical que el jugador. El truc s'activa amb entrades d'Espai sintetitzades. Encara cal ajustar dificultat, càmera i equilibri amb proves manuals.

## Validació de col·lisions entre vehicles

- Compilació final: 0 errors i 0 avisos.
- CONTACTS PASS: 14 comprovacions de separació de trineus coincidents, impactes per darrere i laterals, transferència d'impuls, càrrega intacta, separació vertical en salts, corbes peraltades, contacte amb turbo en un pas llarg de 0,25 s, persistència de la correcció de la IA, acumulació de quatre trineus al marge i estabilitat durant simulació continuada.
- MECHANICS PASS, JUMPS PASS i SMOKE PASS amb les col·lisions integrades: els quatre corredors han acabat les tres voltes i la classificació continua essent correcta.
- HANDLING PASS després d'ajustar l'amortiment dels marges de neu perquè depengui del temps, no del nombre de passos interns.
- La prova de conducció aïlla els rivals per mesurar els controls; la prova de cursa sí que inclou trànsit, topades i combat.

La resposta és un model arcade de càpsules amb empentes horitzontals, no un simulador de deformacions o bolcades. La intensitat de les empentes necessita valoració jugant.

## Validació dels equips de rens i huskies

- Compilació: 0 errors i 0 avisos.
- HANDLING PASS: tots quatre trineus tenen dos animals; V canvia entre rens i huskies sense alterar la càrrega; els arnesos segueixen el color triat amb C.
- CONTACTS PASS: el volum cobreix també els animals, a més de conservar les comprovacions de turbo, empentes, peralts, separació vertical i acumulacions de vehicles.
- SMOKE PASS: els quatre equips completen tres voltes, fan salts i aterratges i acaben amb classificació correcta. El jugador automàtic fa 9 salts i 9 aterratges; els rivals, 8, 8 i 9 salts, amb 9 aterratges cadascun.
- Captures de joc revisades: PreviewReindeer.png i PreviewHuskies.png. S'hi veuen els dos animals, les regnes, els arnesos i les siluetes diferents.

Models i moviment són art procedural amb articulacions simples. Rens i huskies tenen les mateixes prestacions en aquesta versió.

## Validació de la via ampliada

- Compilació correcta amb 0 errors i 0 avisos.
- HANDLING PASS amb el gir progressiu, la direcció de derrapatge i l'adherència ajustats.
- CONTACTS PASS amb la calçada de 24 m i els equips complets d'animals.
- JUMPS PASS amb les rampes més llargues, el relleu i els regals aeris.
- SMOKE PASS: els quatre corredors completen les tres voltes del traçat allargat i la classificació continua sent correcta. La prova té un marge màxim de 240 segons de simulació per al circuit nou.
- Verificació numèrica de la forma: llargada en planta de 792,2 m i radi de curvatura mínim aproximat de 25,4 m.

Les proves automatitzades comproven el funcionament. La sensació de facilitat de conducció continua requerint una prova manual del jugador.

## Validació del derrapatge de tres nivells, neu i so

- Compilació: 0 errors i 0 avisos.
- FEEDBACK PASS: conducció per entrades de teclat sintetitzades, càrrega i alliberament dels nivells 0, 1, 2 i 3, colors i senyals sonors per nivell, durades d'impuls, interrupció per impacte sense impuls gratuït, emissió i desaparició de partícules, M/N, límits de volum i neteja en reiniciar.
- Els nivells 1/2/3 activen impulsos de 0,75/1,3/2 segons; els llindars de càrrega són 0,85/1,65/2,6 segons.
- Àudio PCM comprovat numèricament: senyal no nul, 22050 Hz i pics sense saturació. La melodia es repeteix en bucle. S'ha comprovat l'execució dels esdeveniments d'àudio; això no substitueix una revisió auditiva humana de la mescla.
- HANDLING PASS, MECHANICS PASS, CONTACTS PASS, JUMPS PASS i SMOKE PASS amb les noves capes de so i efectes. Tots quatre equips completen les tres voltes i la classificació es manté correcta.
- La captura real PreviewDrift.png mostra el nivell vermell, les tres seccions de càrrega i el control de so. La càmera evita que el ferm peraltat tapi el vehicle durant el derrapatge.
- Corregida la neteja de recursos d'àudio en tancar el projecte; la prova final surt sense avisos de recursos retinguts.

La mescla musical és original i generada per síntesi. El volum inicial és 60% i les preferències són de sessió. La mostra PreviewWinterMusic.wav és la melodia de fons exportada directament del sintetitzador del joc.

## Validació de les caixes sorpresa

- Compilació correcta: 0 errors i 0 avisos.
- ABILITIES PASS: recollida amb ranura independent, caixa intacta amb ranura plena, reaparició als 8 s, bloqueig de l'ús durant pausa/compte enrere/atordiment, activació amb F i càrrega zero, impacte real de bola de neu sense perdre ni crear regals, escut contra els dos projectils, desgast després d'un impacte, caducitat als 6 s, galetes amb acceleració i caducitat als 2,5 s, bloqueig a meta i reinici dels inventaris.
- MECHANICS PASS, HANDLING PASS, CONTACTS PASS, JUMPS PASS i FEEDBACK PASS.
- SMOKE PASS: els quatre corredors completen tres voltes amb caixes i habilitats actives. Classificació per temps menys regals entregats correcta; salts i aterratges correctes.
- PreviewAbilities.png: captura real de Godot amb caixes liles, ranura independent, regals a bord i escut actiu. Interfície revisada visualment.

La prova automatitzada comprova regles i temporitzadors. L'equilibri entre habilitats i la freqüència de les caixes requerirà partides manuals.

## Validació del garatge

- Compilació correcta amb 0 errors i 0 avisos.
- GARAGE PASS: arrencada al menú amb rellotge aturat, sis opcions independents, quatre models de personatge, previsualització coherent amb el trineu de cursa, selecció circular, navegació per teclat i clics encaminats pel viewport als botons reals de selecció i sortida.
- Desament i recuperació de les sis opcions comprovats amb un fitxer de prova a .local. Valors fora de rang o de tipus incorrecte es converteixen a opcions vàlides. El fitxer de preferències del jugador no es modifica durant les proves.
- Confirmar inicia el compte enrere; tornar dels resultats obre el garatge, manté l'estil i restaura la càrrega. Personalitzar no altera la posició ni els punts de control.
- HANDLING PASS, ABILITIES PASS i CONTACTS PASS: controls, càrrega independent, habilitats i col·lisions es conserven.
- SMOKE PASS: els quatre personatges completen tres voltes amb salts i aterratges; classificació final correcta.
- Captures reals revisades: PreviewGarage-0.png, PreviewGarage-1.png, PreviewGarage-2.png i PreviewGarage-3.png. Mostren els quatre personatges, diferents trineus, acabats, adorns i animals amb els textos sense solapaments.

La personalització és estètica; no canvia acceleració, velocitat ni adherència. Aquesta comprovació es va fer inicialment amb el Viaducte Polar; la validació dels tres circuits es documenta a continuació.

## Modes local/online i tres circuits

- Compilació: 0 errors i 0 avisos.
- CIRCUITS PASS: geometria contínua dels tres traçats, consulta de posició coherent, radis mínims superiors a la semiamplada de la via, reconstrucció de 15 caixes, 39 punts de regals i 15 elements de pista per circuit. Llargades 3D: 799,4 / 871,7 / 821,4 m; radis mínims aproximats: 26,4 / 32,1 / 30,6 m.
- SMOKE PASS als circuits 0, 1 i 2: quatre corredors, tres voltes, salts, aterratges i classificació final per temps menys regals entregats.
- GARAGE PASS, HANDLING PASS i ABILITIES PASS després de separar controls locals, controls remots i rèpliques.
- ONLINE HOST PASS i ONLINE CLIENT PASS en dos processos reals de Godot, amb ENet a 127.0.0.1:24676, fora de l'aïllament de xarxa del sandbox. Es comproven circuit compartit, assignació de plaça, personalització, preparació, càrrega abans de sortir, moviment del trineu remot per controls rebuts, cost d'un regal, escut activat pel convidat, bloqueig de l'impacte, tres regals caiguts replicats, càrrega final congelada i classificació coherent.
- La mateixa prova verifica retorn conjunt a la sala amb nou sorteig i preparació reiniciada, i retorn del convidat al menú quan marxa l'amfitrió.
- L'estat es comprimeix i fragmenta en blocs de fins a 1000 bytes; la prova final no mostra l'avís d'ENet per paquets no fiables superiors a la MTU. Els clients descarten rondes i seqüències antigues.
- Captures reals revisades: PreviewModes.png (modes), PreviewRoom.png (sala amb IP, port, circuit i preparació), PreviewForest.png i PreviewVillage.png (traçats i minimapes nous).

L'online s'ha validat amb dos processos al mateix ordinador. Les quatre places són el límit configurat de la sala; falta provar quatre ordinadors simultanis, pèrdua de paquets i latència elevada, i connexions a través d'Internet. El transport és directe per IP amb ENet, sense relay, matchmaking ni predicció del client. L'equilibri dels circuits i la conducció s'han de valorar amb partides manuals. En algunes proves headless dels circuits nous, Godot avisa de 6 instàncies ObjectDB retingudes en tancar; les comprovacions funcionals passen.

Revisió final: afegida confirmació/reintent dels canvis d'equip abans de permetre marcar-se preparat i memòria cau dels punts de pista per reduir el cost de la consulta de posició. CIRCUITS PASS, HANDLING PASS i SMOKE PASS als tres circuits després de la memòria cau; compilació final sense errors ni avisos. La prova de xarxa amb canvis de garatge va confirmar l'arribada de la personalització i el moviment real del convidat (18,63 m), però es va aturar per un llindar de recompte de paquets massa estricte: 14 entrades en lloc de més de 15. S'ha corregit la comprovació perquè validi controls rebuts i desplaçament real, sense imposar rendiment a la prova funcional. La repetició completa de la versió final no s'ha executat perquè s'ha denegat el permís d'execució fora del sandbox; les passes online completes anteriors corresponen a la versió amb compressió i fragmentació, abans d'aquests últims ajustos.

## Revisió per pujar a GitHub · 23/10/2026

- Revisada la versió local actual amb vuit corredors, set personatges, elements de Nadal i resposta de la vora de la pista. La còpia original de l'alumne es conserva dins de COPIA_ORIGINAL_ALUMNE.zip.
- Restauració amb paquets locals i compilació .NET correctes: 0 errors, 0 avisos.
- Tretze execucions de proves superades: MECHANICS, CONTACTS, GARAGE, ABILITIES, NADAL, EDGE, HANDLING, JUMPS, FEEDBACK, CIRCUITS i tres SMOKE, una per circuit. Les curses completes acaben amb els vuit corredors, salts, aterratges i classificació correcta.
- NADAL comprova també la serialització d'un estat amb vuit trineus, tions, carbó i descobertes del caganer: 9087 caràcters JSON, 2867 bytes comprimits, tres fragments de xarxa.
- En aquesta revisió no s'han repetit les connexions entre processos ni les proves per Internet. Les limitacions de validació online anteriors continuen vigents.
- Revisats els fitxers a versionar i la còpia ZIP original amb patrons de credencials, sense coincidències detectades. .godot, .local, compilacions i configuració privada de l'entorn queden exclosos de Git; es conserven codi, projecte, documentació, captures i àudio de mostra.
