# Santa Drift Racer

Versió de Santa Drift amb la sensació de velocitat dels jocs de curses de naus, mantenint tot l'ambient nadalenc (trineus, regals, tions, caganer, pessebre i circuits nevats).

## Què canvia respecte de `../Unity`

- **Rens voladors.** A poca velocitat els rens galopen per la neu. Entre 50 i 90 km/h s'enlairen progressivament fins a uns dos metres: recullen les potes, ondulen suaument i deixen una estela d'espurnes daurades. Si freneu, xoqueu o us toquen, tornen a terra. El vol és visual: la física, les col·lisions, els regals i l'online funcionen igual. També volen els rivals i els altres jugadors online.
- **Càmera de curses.** Càmera baixa i propera darrere del trineu, que s'allunya una mica amb la velocitat, puja quan els rens volen, s'inclina als revolts i vibra a tota velocitat (més a terra, menys en vol). El camp de visió s'eixampla amb la velocitat i el turbo.
- **Efectes de velocitat.** Línies de velocitat que passen a frec de la càmera a partir de mitja velocitat, més denses amb el turbo, i avís «ELS RENS S'ENLAIREN!».

Els paràmetres del vol són a `Assets/SantaDrift/Port/Core/Sleigh.cs` (`FlightStart`, `FlightFull`, `FlightHeight`) i els de la càmera a `Race.cs` i `Port/RuntimeSupport.cs` (`RacerCameraEffects`).

## Compilar

Tanca Unity i executa `work/build-web.cmd`. La versió web surt a `../santa-racer-web`.

La versió del desert (Dust Runners) està guardada a `../DustRunners_arxiu`.
