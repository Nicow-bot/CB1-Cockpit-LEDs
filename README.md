# CB1 Cockpit LEDs

**SimHub plugin for the lighting of the PXN CB1 button box.**
Plugin SimHub pour l'éclairage du boîtier de boutons PXN CB1. · Plugin de SimHub para la iluminación de la caja de botones PXN CB1.

**⬇ Download:** [latest release](https://github.com/Nicow-bot/CB1-Cockpit-LEDs/releases/latest) · [OverTake.gg](https://www.overtake.gg/downloads/cb1-cockpit-leds-%E2%80%93-simhub-plugin-for-the-pxn-cb1-lighting.89761/)

![CB1 Cockpit LEDs: overview of the plugin page in SimHub](docs/cb1-cockpit-leds-overview.webp)

[English](#english) · [Français](#français) · [Español](#español)

> Independent project, not affiliated with or endorsed by PXN. "PXN" and "CB1" are used only to say which device this works with.
> Projet indépendant, non affilié à PXN. · Proyecto independiente, sin afiliación con PXN.

---

## English

### What it does
- **Base colour and effects**: any colour, brightness 0–8, static, breathing, rainbow or blink.
- **Button reactions**: click a control on the drawing of the box and give it a colour and an animation (flash, pulse, hold, blink while active, toggle). Every control is supported: the 8 buttons, ENGINE START, ESC/ENTER, the joystick, the ABS/TC knobs (turn and push), the switch under the red cover and the 4 bottom switches.
- **Game colours** (every game SimHub supports): start lights, pit limiter, flags (yellow, blue, chequered, red, black, white, green), turn signals and hazards, ABS / traction control, low fuel, parking brake. Off by default: shift light, car alongside (spotter), DRS available, ignition on with the engine off (also pulses ENGINE START on the overlay). Each colour can be changed, and each option has its own ▶ demo.
- The drawing shows live what you press: white = pressed, red outline = engaged / current switch position.
- **SimHub device**: the CB1 also shows up as a "PXN CB1" device under SimHub › Devices, so SimHub's own LED effects can drive it, alone or combined with this plugin.
- **On-screen overlay**: the CB1 drawn over your game with your own label next to each control, so you no longer have to remember what you mapped. One set of labels per game, picked automatically.
- English, French and Spanish.

Note: the CB1 lights all its buttons with **one** colour at a time: per-button colours are not possible on this hardware.

### Default game colours
| Colour on the CB1 | Meaning |
|---|---|
| Red, then green | start lights, then go |
| Purple blinking | pit limiter on |
| Yellow | yellow flag |
| Dark blue, slow blink | blue flag (faster car behind) |
| White / black blinking | chequered flag |
| Red / black, fast blink | red flag |
| Red / white blinking | black flag (first 8 s) |
| White | white flag (first 6 s) |
| Green | green flag (first 3 s) |
| Orange / black blinking | turn signal or hazards |
| Magenta | car alongside, left or right (option off by default) |
| Orange, fast flicker | ABS working (braking) |
| Cyan, fast flicker | traction control working (wheelspin) |
| Red, steady, for an instant | shift light: time to shift up (option off by default; set between 80 and 100 % of the redline SimHub has for the car, never in the last gear) |
| Green, fast blink | DRS available (option off by default) |
| Red, slow pulse | low fuel |
| Dark red | parking brake (if the game reports it) |
| Pink, slow pulse | ignition on, engine off (option off by default; needs a game that reports it to SimHub) |

Priority: button reactions > game colours > base effect. Demos started from the page show on top of everything.

### Using SimHub's LED effects
1. After the first start of SimHub with the plugin, restart SimHub once: **PXN CB1** is then listed under *Devices* (SimHub offers it by itself when the CB1 is plugged in).
2. Add it, then set its effects in its *LEDs* tab like any SimHub LED device (RPM, flags, custom formulas…). The CB1 has one colour for the whole box, so this device has a single LED.
3. On the plugin page (or the device's *CB1 Cockpit LEDs* tab), choose the **Effects source**:
   - **This plugin only** (default): effects set on the SimHub device are ignored.
   - **SimHub device only**: the CB1 shows SimHub's effects; this plugin's game colours and button reactions are paused. While SimHub is not driving the device (not added, disabled), the base colour is shown.
   - **Combined**: when a SimHub effect lights the LED, it replaces the base effect; game colours and button reactions still show on top.

Needs SimHub 9.11.8 or later.

### On-screen overlay
![The CB1 overlay with custom labels](docs/overlay.png) ![The overlay with the functions active in the game lit in green](docs/overlay-active.png)

1. On the plugin page, open the **On-screen overlay** tab and tick *Show the CB1 on screen*.
2. Click **Edit labels…** and type what each control does in the game (empty = the name printed on the box). Press a control on the CB1 to jump to its box. Block titles (ABS, TC, #1–#4) can be renamed too.
3. Drag the overlay where you want it (mouse wheel = size), then tick **Lock**: clicks then go through it and it never takes the focus from the game. While unlocked, it only shows when the plugin page is open.
4. Choose when it shows: always, a few seconds after each press, while you hold a control, or a control shows / hides it. By default this only applies while a game is running: untick *Only while a game is running* to see it without a game.
5. *Light up in green what is active in the game* works from your labels (or the printed name of a control without a label): a control named "Lights", "Wipers", "Pit limiter", "DRS"… turns green while that function is active (DRS blinks when it is available). It depends on what the game sends to SimHub.

**Labels per game:** *All games* is the default. While a game runs, open *Edit labels…* and pick *"&lt;game&gt; (new)"*: that set is then used automatically whenever SimHub detects this game.
The game must be in **borderless / windowed fullscreen**: nothing can show over exclusive fullscreen. Not shown in VR headsets.

### Install
1. Download `CB1-Cockpit-LEDs-vX.Y.Z.zip` from the Releases page and **extract the whole zip**.
2. Double-click **`Install.cmd`** and accept the Windows administrator prompt. The installer finds SimHub by itself and asks you to close it if it is running.
3. Start SimHub and accept the new plugin if asked. The **CB1 Cockpit LEDs** page is in the left menu (or under *Additional plugins*, where you can pin it to the menu).

Uninstall: double-click **`Uninstall.cmd`** (it also removes the PXN CB1 device definition).
Manual install: close SimHub, copy `CB1Leds.dll` into the SimHub folder (usually `C:\Program Files (x86)\SimHub`), right-click it › Properties › *Unblock* if shown, start SimHub.

### Requirements
Windows 10/11, SimHub 9.11.8 or later (tested with 9.13.11; some game signals need a recent version, an older one simply does not show them), PXN CB1 connected by USB. No other software needed.

### Troubleshooting
- **"CB1 not found"**: plug the CB1 in; the plugin retries every 3 s.
- **The CB1 stays on one colour**: a *toggle* reaction may be on: an orange banner under the drawing tells you which one, with a *Turn off* button.
- **The arrow of the covered switch is the wrong way**: that switch sends the same signal both ways; click it on the drawing › *Flip the arrow*.
- **Bug or idea?** Open an [issue](https://github.com/Nicow-bot/CB1-Cockpit-LEDs/issues).

---

## Français

### Ce que fait le plugin
- **Couleur de base et effets** : n'importe quelle couleur, luminosité 0 à 8, fixe, respiration, arc-en-ciel ou clignotement.
- **Réactions aux boutons** : clique sur une commande du boîtier dessiné et donne-lui une couleur et une animation (flash, pulsation, maintien, clignote tant qu'actif, bascule). Toutes les commandes sont gérées : les 8 boutons, ENGINE START, ESC/ENTER, le joystick, les molettes ABS/TC (crans et appui), l'interrupteur sous le capot rouge et les 4 interrupteurs du bas.
- **Couleurs selon le jeu** (tous les jeux reconnus par SimHub) : feux de départ, limiteur des stands, drapeaux (jaune, bleu, damier, rouge, noir, blanc, vert), clignotants et warnings, ABS / antipatinage, alerte carburant, frein de parc. Désactivés par défaut : shift light, voiture à côté (spotter), DRS disponible, contact mis avec le moteur éteint (fait aussi pulser ENGINE START sur l'overlay). Chaque couleur se change, et chaque option a sa démo ▶.
- Le dessin montre en direct ce que tu actionnes : blanc = appuyé, contour rouge = enclenché / position actuelle.
- **Appareil SimHub** : le CB1 apparaît aussi comme appareil « PXN CB1 » dans SimHub › Devices, pour que les effets LED de SimHub puissent le piloter, seuls ou combinés avec ce plugin.
- **Overlay à l'écran** : le CB1 affiché par-dessus le jeu, avec ta propre étiquette à côté de chaque commande, pour ne plus avoir à retenir ce que tu as configuré. Un jeu d'étiquettes par jeu, choisi automatiquement.
- Français, anglais et espagnol.

À savoir : le CB1 éclaire tous ses boutons d'**une seule** couleur à la fois ; une couleur par bouton est impossible avec ce matériel.

### Couleurs du jeu par défaut
| Couleur sur le CB1 | Signification |
|---|---|
| Rouge, puis vert | feux de départ, puis départ |
| Violet qui clignote | limiteur des stands |
| Jaune | drapeau jaune |
| Bleu foncé, clignotement lent | drapeau bleu (voiture plus rapide derrière) |
| Blanc / noir qui clignote | drapeau à damier |
| Rouge / noir, clignotement rapide | drapeau rouge |
| Rouge / blanc qui alterne | drapeau noir (les 8 premières secondes) |
| Blanc | drapeau blanc (les 6 premières secondes) |
| Vert | drapeau vert (les 3 premières secondes) |
| Orange / noir qui clignote | clignotant ou warnings |
| Magenta | voiture à côté, à gauche ou à droite (option désactivée par défaut) |
| Orange, scintillement rapide | l'ABS travaille (freinage) |
| Cyan, scintillement rapide | l'antipatinage travaille (les roues patinent) |
| Rouge fixe, un instant | shift light : monter un rapport (option désactivée par défaut ; réglable de 80 à 100 % de la zone rouge que SimHub a pour la voiture, jamais sur le dernier rapport) |
| Vert, clignotement rapide | DRS disponible (option désactivée par défaut) |
| Rouge, pulsation lente | carburant bas |
| Rouge foncé | frein de parc (si le jeu le transmet) |
| Rose, pulsation lente | contact mis, moteur éteint (option désactivée par défaut ; il faut un jeu qui le transmet à SimHub) |

Priorité : réactions aux boutons > couleurs du jeu > effet de base. Les démos lancées depuis la page passent devant tout.

### Utiliser les effets LED de SimHub
1. Après le premier démarrage de SimHub avec le plugin, redémarre SimHub une fois : **PXN CB1** apparaît alors dans *Devices* (SimHub le propose tout seul quand le CB1 est branché).
2. Ajoute-le, puis règle ses effets dans son onglet *LEDs* comme pour n'importe quel appareil LED de SimHub (régime, drapeaux, formules…). Le CB1 n'a qu'une couleur pour tout le boîtier : cet appareil a donc une seule LED.
3. Dans la page du plugin (ou l'onglet *CB1 Cockpit LEDs* de l'appareil), choisis la **source des effets** :
   - **Ce plugin uniquement** (par défaut) : les effets réglés sur l'appareil SimHub sont ignorés.
   - **Appareil SimHub uniquement** : le CB1 affiche les effets de SimHub ; les couleurs du jeu et les réactions aux boutons du plugin sont en pause. Tant que SimHub ne pilote pas l'appareil (pas ajouté, désactivé), la couleur de base s'affiche.
   - **Combiné** : quand un effet de SimHub allume la LED, il remplace l'effet de base ; les couleurs du jeu et les réactions aux boutons passent toujours par-dessus.

Nécessite SimHub 9.11.8 ou plus récent.

### Overlay à l'écran
1. Dans la page du plugin, onglet **Overlay à l'écran**, coche *Afficher le CB1 à l'écran*.
2. Clique sur **Modifier les étiquettes…** et écris ce que fait chaque commande dans le jeu (vide = le nom imprimé sur le boîtier). Appuie sur une commande du CB1 pour aller directement à sa case. Les titres des blocs (ABS, TC, n°1 à n°4) se renomment aussi.
3. Fais glisser l'overlay où tu veux (molette = taille), puis coche **Verrouiller** : les clics passent alors à travers et il ne prend jamais le focus du jeu. Tant qu'il n'est pas verrouillé, il ne s'affiche que quand la page du plugin est ouverte.
4. Choisis quand il s'affiche : toujours, quelques secondes après chaque appui, tant que tu maintiens une commande, ou une commande qui l'affiche / le cache. Par défaut, seulement quand un jeu est lancé : décoche *Seulement quand un jeu est lancé* pour le voir sans jeu.
5. *Allumer en vert ce qui est actif dans le jeu* se base sur tes étiquettes (ou le nom imprimé d'une commande sans étiquette) : une commande nommée « Phares », « Essuie-glaces », « Limiteur », « DRS »… passe au vert tant que la fonction est active (le DRS clignote quand il est disponible). Cela dépend de ce que le jeu transmet à SimHub.

**Étiquettes par jeu :** *Tous les jeux* sert par défaut. Pendant qu'un jeu tourne, ouvre *Modifier les étiquettes…* et choisis *« &lt;jeu&gt; (nouveau) »* : ces étiquettes sont ensuite utilisées automatiquement dès que SimHub détecte ce jeu.
Le jeu doit être en **plein écran fenêtré** (borderless) : rien ne peut s'afficher par-dessus un plein écran exclusif. Ne s'affiche pas dans un casque VR.

### Installation
1. Télécharge `CB1-Cockpit-LEDs-vX.Y.Z.zip` dans la page *Releases* et **décompresse tout le zip**.
2. Double-clique sur **`Install.cmd`** et accepte la demande d'administrateur de Windows. L'installateur trouve SimHub tout seul et te demande de le fermer s'il est ouvert.
3. Ouvre SimHub et accepte le nouveau plugin s'il te le demande. La page **CB1 Cockpit LEDs** est dans le menu de gauche (ou dans *Plugins supplémentaires*, d'où tu peux l'épingler au menu).

Désinstaller : double-clique sur **`Uninstall.cmd`** (il supprime aussi la définition de l'appareil PXN CB1).
Installation à la main : ferme SimHub, copie `CB1Leds.dll` dans le dossier de SimHub (en général `C:\Program Files (x86)\SimHub`), clic droit › Propriétés › *Débloquer* si la case existe, puis ouvre SimHub.

### Configuration requise
Windows 10/11, SimHub 9.11.8 ou plus récent (testé avec 9.13.11 ; certains signaux du jeu demandent une version récente, une plus ancienne ne les affiche simplement pas), PXN CB1 branché en USB. Aucun autre logiciel.

### En cas de souci
- **« CB1 non trouvé »** : branche le CB1 ; le plugin réessaie toutes les 3 s.
- **Le CB1 reste sur une couleur** : une réaction *Bascule* est peut-être allumée ; un bandeau orange sous le dessin dit laquelle, avec un bouton *Éteindre*.
- **La flèche de l'interrupteur à capot est inversée** : cet interrupteur envoie le même signal dans les deux sens ; clique dessus dans le dessin › *Inverser la flèche*.
- **Un bug ou une idée ?** Ouvre une [issue](https://github.com/Nicow-bot/CB1-Cockpit-LEDs/issues).

---

## Español

### Qué hace
- **Color base y efectos**: cualquier color, brillo 0–8, fijo, respiración, arcoíris o parpadeo.
- **Reacciones a los botones**: haz clic en un control del dibujo de la caja y dale un color y una animación (destello, pulso, mantener, parpadea mientras está activo, alternar). Todos los controles: los 8 botones, ENGINE START, ESC/ENTER, el joystick, las ruedas ABS/TC (giro y pulsación), el interruptor bajo la tapa roja y los 4 interruptores inferiores.
- **Colores según el juego** (todos los juegos compatibles con SimHub): semáforo de salida, limitador de boxes, banderas (amarilla, azul, a cuadros, roja, negra, blanca, verde), intermitentes y warnings, ABS / control de tracción, combustible bajo, freno de mano. Desactivados por defecto: shift light, coche al lado (spotter), DRS disponible, contacto dado con el motor apagado (también hace pulsar ENGINE START en el overlay). Cada color se puede cambiar y cada opción tiene su demo ▶.
- El dibujo muestra en directo lo que pulsas: blanco = pulsado, contorno rojo = activado / posición actual.
- **Dispositivo SimHub**: el CB1 también aparece como dispositivo «PXN CB1» en SimHub › Devices, para que los efectos LED de SimHub puedan controlarlo, solos o combinados con este plugin.
- **Overlay en pantalla**: el CB1 dibujado sobre el juego, con tu propia etiqueta junto a cada control, para no tener que recordar lo que has asignado. Un juego de etiquetas por juego, elegido automáticamente.
- Español, inglés y francés.

Nota: el CB1 ilumina todos sus botones con **un solo** color a la vez; no es posible un color por botón con este hardware.

### Colores del juego por defecto
| Color en el CB1 | Significado |
|---|---|
| Rojo y luego verde | semáforo de salida y salida |
| Violeta parpadeando | limitador de boxes |
| Amarillo | bandera amarilla |
| Azul oscuro, parpadeo lento | bandera azul (coche más rápido detrás) |
| Blanco / negro parpadeando | bandera a cuadros |
| Rojo / negro, parpadeo rápido | bandera roja |
| Rojo / blanco alternando | bandera negra (primeros 8 s) |
| Blanco | bandera blanca (primeros 6 s) |
| Verde | bandera verde (primeros 3 s) |
| Naranja / negro parpadeando | intermitente o warnings |
| Magenta | coche al lado, a izquierda o derecha (opción desactivada por defecto) |
| Naranja, parpadeo rápido | el ABS actúa (frenada) |
| Cian, parpadeo rápido | el control de tracción actúa (las ruedas patinan) |
| Rojo fijo, un instante | shift light: subir una marcha (opción desactivada por defecto; ajustable del 80 al 100 % de la zona roja que SimHub tiene para el coche, nunca en la última marcha) |
| Verde, parpadeo rápido | DRS disponible (opción desactivada por defecto) |
| Rojo, pulso lento | poco combustible |
| Rojo oscuro | freno de mano (si el juego lo transmite) |
| Rosa, pulso lento | contacto dado, motor apagado (opción desactivada por defecto; requiere un juego que lo transmita a SimHub) |

Prioridad: reacciones a los botones > colores del juego > efecto base. Las demos lanzadas desde la página se muestran por encima de todo.

### Usar los efectos LED de SimHub
1. Tras el primer arranque de SimHub con el plugin, reinicia SimHub una vez: **PXN CB1** aparece entonces en *Devices* (SimHub lo propone solo cuando el CB1 está conectado).
2. Añádelo y configura sus efectos en su pestaña *LEDs* como cualquier dispositivo LED de SimHub (RPM, banderas, fórmulas…). El CB1 tiene un solo color para toda la caja, así que este dispositivo tiene un único LED.
3. En la página del plugin (o en la pestaña *CB1 Cockpit LEDs* del dispositivo), elige el **origen de los efectos**:
   - **Solo este plugin** (por defecto): los efectos configurados en el dispositivo SimHub se ignoran.
   - **Solo el dispositivo SimHub**: el CB1 muestra los efectos de SimHub; los colores del juego y las reacciones a los botones del plugin quedan en pausa. Mientras SimHub no controla el dispositivo (no añadido, desactivado), se muestra el color base.
   - **Combinado**: cuando un efecto de SimHub enciende el LED, sustituye al efecto base; los colores del juego y las reacciones a los botones siguen por encima.

Requiere SimHub 9.11.8 o posterior.

### Overlay en pantalla
1. En la página del plugin, pestaña **Overlay en pantalla**, marca *Mostrar el CB1 en pantalla*.
2. Haz clic en **Editar etiquetas…** y escribe qué hace cada control en el juego (vacío = el nombre impreso en la caja). Pulsa un control del CB1 para ir directamente a su casilla. Los títulos de los bloques (ABS, TC, n.º 1 a 4) también se pueden cambiar.
3. Arrastra el overlay donde quieras (rueda del ratón = tamaño) y marca **Bloquear**: los clics lo atraviesan y nunca quita el foco al juego. Mientras no está bloqueado, solo se muestra con la página del plugin abierta.
4. Elige cuándo se muestra: siempre, unos segundos tras cada pulsación, mientras mantienes un control, o un control lo muestra / oculta. Por defecto, solo con un juego en marcha: desmarca *Solo con un juego en marcha* para verlo sin juego.
5. *Iluminar en verde lo que está activo en el juego* usa tus etiquetas (o el nombre impreso de un control sin etiqueta): un control llamado «Luces», «Limpiaparabrisas», «Limitador», «DRS»… se pone verde mientras esa función está activa (el DRS parpadea cuando está disponible). Depende de lo que el juego transmite a SimHub.

**Etiquetas por juego:** *Todos los juegos* es el predeterminado. Con un juego en marcha, abre *Editar etiquetas…* y elige *«&lt;juego&gt; (nuevo)»*: esas etiquetas se usan automáticamente cuando SimHub detecta ese juego.
El juego debe estar en **pantalla completa en ventana** (borderless): nada puede mostrarse sobre una pantalla completa exclusiva. No se muestra en cascos VR.

### Instalación
1. Descarga `CB1-Cockpit-LEDs-vX.Y.Z.zip` en la página *Releases* y **descomprime todo el zip**.
2. Haz doble clic en **`Install.cmd`** y acepta la petición de administrador de Windows. El instalador encuentra SimHub solo y te pide cerrarlo si está abierto.
3. Abre SimHub y acepta el nuevo plugin si te lo pide. La página **CB1 Cockpit LEDs** está en el menú de la izquierda (o en *Plugins adicionales*, desde donde puedes fijarla al menú).

Desinstalar: doble clic en **`Uninstall.cmd`** (también elimina la definición del dispositivo PXN CB1).
Instalación manual: cierra SimHub, copia `CB1Leds.dll` en la carpeta de SimHub (normalmente `C:\Program Files (x86)\SimHub`), clic derecho › Propiedades › *Desbloquear* si aparece, y abre SimHub.

### Requisitos
Windows 10/11, SimHub 9.11.8 o posterior (probado con 9.13.11; algunas señales del juego requieren una versión reciente, una más antigua simplemente no las muestra), PXN CB1 conectado por USB. Ningún otro programa.

### Problemas
- **«CB1 no encontrado»**: conecta el CB1; el plugin lo reintenta cada 3 s.
- **El CB1 se queda en un color**: puede haber una reacción *Alternar* encendida; un aviso naranja bajo el dibujo indica cuál, con un botón *Apagar*.
- **La flecha del interruptor con tapa está invertida**: ese interruptor envía la misma señal en ambos sentidos; haz clic en él en el dibujo › *Invertir la flecha*.
- **¿Un error o una idea?** Abre un [issue](https://github.com/Nicow-bot/CB1-Cockpit-LEDs/issues).

---

## Build from source
`build.cmd` compiles `src\*.cs` with the .NET Framework 4 compiler that ships with Windows, against your SimHub install (set `SIMHUB_DIR` if SimHub is not in `C:\Program Files (x86)\SimHub`). Output: `CB1Leds.dll`.

Pull requests are welcome. For bigger changes, please open an issue first.

## Screenshot

The plugin page in SimHub, with the CB1 connected and a *toggle* reaction on WIPERS.

![CB1 Cockpit LEDs plugin page in SimHub](docs/plugin-page.webp)

The *On-screen overlay* tab:

![On-screen overlay tab](docs/plugin-page-overlay.webp)

## Licence
MIT © 2026 Nicooww — see [LICENSE](LICENSE).
