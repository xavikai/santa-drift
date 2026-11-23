// Card numbers follow this order and are encoded in the printed QR links.
const racerMissions = [
  { title: 'Botó principal', model: 'conductor-pare-noel', files: ['boto-principal.png', 'boto-principal-hover.png', 'boto-principal-premut.png'], goal: 'Distingeix l’acció principal en passar-hi el ratolí i en prémer-la.' },
  { title: 'Botó secundari', model: 'conductor-mare-noel', files: ['boto-secundari.png', 'boto-secundari-hover.png', 'boto-secundari-premut.png'], goal: 'Dona prioritat al botó principal i mantén visible el text del secundari.' },
  { title: 'Fletxes del garatge', model: 'conductor-elf', files: ['boto-fletxa-esquerra.png', 'boto-fletxa-dreta.png'], goal: 'Les dues fletxes han de tenir el mateix pes visual i indicar bé cada direcció.' },
  { title: 'Taula de resultats', model: 'conductor-ninot-de-neu', files: ['panell-resultats.png', 'fila-resultat.png', 'fila-resultat-jo.png'], goal: 'Destaca la fila del jugador i comprova com s’estiren les vores amb 9-slice.' },
  { title: 'Regals al marcador', model: 'conductor-caganer', files: ['panell-hud.png', 'icona-regal.png'], goal: 'Fes llegible el marcador sobre fons clar i fosc. El regal s’ha de reconèixer a mida petita.' },
  { title: 'Compte enrere', model: 'conductor-tio', files: ['compte-3.png', 'compte-2.png', 'compte-1.png', 'compte-som-hi.png'], goal: 'Aplica un disseny coherent a tota la seqüència i comprova que els números es llegeixen de seguida.' },
  { title: 'Gas i fre al mòbil', model: 'conductor-rei-melcior', files: ['tactil-gas.png', 'tactil-gas-premut.png', 'tactil-fre.png', 'tactil-fre-premut.png'], goal: 'Distingeix els dos controls i fes visible quan cadascun està premut.' },
  { title: 'Icones d’habilitat', model: 'conductor-08', files: ['icona-habilitat-escut.png', 'icona-habilitat-bola.png', 'icona-habilitat-galetes.png'], goal: 'Usa un mateix estil visual i una silueta diferent per reconèixer cada habilitat.' },
  { title: 'Girs al mòbil', model: 'animal-ren', files: ['tactil-esquerra.png', 'tactil-esquerra-premut.png', 'tactil-dreta.png', 'tactil-dreta-premut.png'], goal: 'Comprova amb els polzes que els estats normals i premuts es reconeixen bé.' },
  { title: 'Control d’alçada', model: 'animal-husky', files: ['tactil-alcada.png', 'tactil-alcada-boto.png', 'tactil-alcada-boto-premut.png'], goal: 'Distingeix el carril del mànec i comprova que el mànec es veu en arrossegar-lo.' },
  { title: 'Pausa i retorn a la pista', model: 'animal-camell', files: ['boto-rodo.png', 'icona-pausa.png', 'tactil-recupera.png'], goal: 'Diferencia una pausa d’una recol·locació i revisa els controls en escriptori i mòbil.' }
];
