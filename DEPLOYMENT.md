# Santa Drift web

- Joc públic: **https://santa-drift-xavikai.netlify.app/**
- Projecte de Netlify: `santa-drift-xavikai`
- ID del lloc: `295a9c01-f75a-488c-a2b0-5368073d1176`
- Repositori privat: https://github.com/xavikai/santa-drift
- Codi Unity: `UnityPrototype/` (Unity 6000.4.9f1, URP 17.4).
- Directori publicat: `web/`. Conté només el joc per navegador; el codi font no es publica al lloc web.

## Actualitzar el joc

1. Obre `UnityPrototype` a Unity i executa **Santa Drift → Build Web**. Això genera `UnityPrototype/Builds/Web`.
2. Des de l'arrel del repositori, executa `node tools/package-web.mjs`. També pots indicar una altra carpeta d'exportació com a primer argument.
3. Revisa i puja els canvis de codi i `web/` a GitHub.
4. Amb el compte de Netlify autenticat, executa:

   ```powershell
   npx.cmd --yes netlify-cli@latest deploy --prod --no-build --dir web --site 295a9c01-f75a-488c-a2b0-5368073d1176
   ```

El desplegament actual és manual des de la CLI; pujar un commit a GitHub no recompila Unity ni publica automàticament el joc.

## Fitxers i càrrega

El preparador comprimeix amb gzip les dades, el codi JavaScript del motor i el WebAssembly, i comprova que es puguin descomprimir sense modificar-ne cap byte. La primera exportació passa d'uns 40,2 MB a 11,9 MB per a aquests tres fitxers.

`web/_headers` declara `Content-Encoding: gzip` i els tipus MIME corresponents, inclòs `application/wasm`. Cal conservar aquests encapçalaments; els fitxers `.gz` no funcionen correctament servits amb un servidor que els ignori. La configuració permet revalidar els fitxers quan es publica una versió nova.

El joc és una cursa local contra tres rivals amb IA; publicar-lo al web no activa multijugador online. Els usuaris necessiten un navegador amb WebGL 2 i teclat.
