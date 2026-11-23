# Compilar i publicar Santa Drift Racer

## Exportació WebGL

1. Instal·la Unity **6000.6.10f1** amb el mòdul WebGL Build Support i Node.js.
2. Amb l'editor tancat, executa `compila-tot.cmd` des de l'arrel. Si Unity és en una altra ruta, defineix `SANTA_DRIFT_UNITY` amb la ruta a l'executable.
3. El procés prepara i valida el joc, compila a `PodRacer/Builds/Web` i empaqueta el resultat a `santa-racer-web/`. El registre és a `PodRacer/work/build-web.log`.

També pots obrir `PodRacer/` des de Unity Hub i fer servir el menú **Santa Drift** per preparar, validar i compilar el joc. Després executa `node tools/package-web.mjs` a l'arrel.

Per provar l'exportació local que genera Unity, executa `PodRacer/Play-Web.cmd` o `python PodRacer/serve.py` i obre `http://127.0.0.1:5197/`.

## Cloudflare Pages i sales

El joc és a [Santa Drift Racer](https://santa-drift-racer.pages.dev/). Amb l'accés de Wrangler configurat, `publica-cloudflare.cmd` publica `santa-racer-web/` al projecte de Pages `santa-drift-racer` i actualitza el Worker de sales. L'exportació inclou `_headers` amb els tipus MIME i la codificació gzip dels fitxers del joc.

La [guia pública](https://santa-drift-racer.pages.dev/guia/) forma part de `santa-racer-web/guia/`. En actualitzar-la, mantén sincronitzat el ZIP del paquet de l'aula a l'arrel del repositori.

```powershell
node online/protocol.test.mjs
node online/live-check.mjs
node tools/verify-public-web.mjs
```

La primera prova executa el protocol localment. La segona crea i tanca una sala temporal al servidor públic. La tercera comprova que la publicació web coincideix amb l'exportació local.

El client obté l'adreça del servidor de sales de `online/endpoint.txt` en preparar l'escena. L'amfitrió executa la simulació i ha de mantenir la partida oberta.
