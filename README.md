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
- **Game colours** (every game SimHub supports): start lights, pit limiter, flags, turn signals and hazards, ABS / traction control, low fuel, parking brake (ETS2/ATS). Each colour can be changed, and each option has its own ▶ demo.
- The drawing shows live what you press: white = pressed, red outline = engaged / current switch position.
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
| Orange / black blinking | turn signal or hazards |
| Orange, fast flicker | ABS working (braking) |
| Cyan, fast flicker | traction control working (wheelspin) |
| Red, slow pulse | low fuel |
| Dark red | parking brake (ETS2/ATS) |

Priority: button reactions > game colours > base effect. Demos started from the page show on top of everything.

### Install
1. Download `CB1-Cockpit-LEDs-vX.Y.Z.zip` from the Releases page and **extract the whole zip**.
2. Double-click **`Install.cmd`** and accept the Windows administrator prompt. The installer finds SimHub by itself and asks you to close it if it is running.
3. Start SimHub and accept the new plugin if asked. The **CB1 Cockpit LEDs** page is in the left menu (or under *Additional plugins*, where you can pin it to the menu).

Uninstall: double-click **`Uninstall.cmd`**.
Manual install: close SimHub, copy `CB1Leds.dll` into the SimHub folder (usually `C:\Program Files (x86)\SimHub`), right-click it › Properties › *Unblock* if shown, start SimHub.

### Requirements
Windows 10/11, SimHub 9.x (tested with 9.13.11), PXN CB1 connected by USB. No other software needed.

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
- **Couleurs selon le jeu** (tous les jeux reconnus par SimHub) : feux de départ, limiteur des stands, drapeaux, clignotants et warnings, ABS / antipatinage, alerte carburant, frein de parc (ETS2/ATS). Chaque couleur se change, et chaque option a sa démo ▶.
- Le dessin montre en direct ce que tu actionnes : blanc = appuyé, contour rouge = enclenché / position actuelle.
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
| Orange / noir qui clignote | clignotant ou warnings |
| Orange, scintillement rapide | l'ABS travaille (freinage) |
| Cyan, scintillement rapide | l'antipatinage travaille (les roues patinent) |
| Rouge, pulsation lente | carburant bas |
| Rouge foncé | frein de parc (ETS2/ATS) |

Priorité : réactions aux boutons > couleurs du jeu > effet de base. Les démos lancées depuis la page passent devant tout.

### Installation
1. Télécharge `CB1-Cockpit-LEDs-vX.Y.Z.zip` dans la page *Releases* et **décompresse tout le zip**.
2. Double-clique sur **`Install.cmd`** et accepte la demande d'administrateur de Windows. L'installateur trouve SimHub tout seul et te demande de le fermer s'il est ouvert.
3. Ouvre SimHub et accepte le nouveau plugin s'il te le demande. La page **CB1 Cockpit LEDs** est dans le menu de gauche (ou dans *Plugins supplémentaires*, d'où tu peux l'épingler au menu).

Désinstaller : double-clique sur **`Uninstall.cmd`**.
Installation à la main : ferme SimHub, copie `CB1Leds.dll` dans le dossier de SimHub (en général `C:\Program Files (x86)\SimHub`), clic droit › Propriétés › *Débloquer* si la case existe, puis ouvre SimHub.

### Configuration requise
Windows 10/11, SimHub 9.x (testé avec 9.13.11), PXN CB1 branché en USB. Aucun autre logiciel.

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
- **Colores según el juego** (todos los juegos compatibles con SimHub): semáforo de salida, limitador de boxes, banderas, intermitentes y warnings, ABS / control de tracción, combustible bajo, freno de mano (ETS2/ATS). Cada color se puede cambiar y cada opción tiene su demo ▶.
- El dibujo muestra en directo lo que pulsas: blanco = pulsado, contorno rojo = activado / posición actual.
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
| Naranja / negro parpadeando | intermitente o warnings |
| Naranja, parpadeo rápido | el ABS actúa (frenada) |
| Cian, parpadeo rápido | el control de tracción actúa (las ruedas patinan) |
| Rojo, pulso lento | poco combustible |
| Rojo oscuro | freno de mano (ETS2/ATS) |

Prioridad: reacciones a los botones > colores del juego > efecto base. Las demos lanzadas desde la página se muestran por encima de todo.

### Instalación
1. Descarga `CB1-Cockpit-LEDs-vX.Y.Z.zip` en la página *Releases* y **descomprime todo el zip**.
2. Haz doble clic en **`Install.cmd`** y acepta la petición de administrador de Windows. El instalador encuentra SimHub solo y te pide cerrarlo si está abierto.
3. Abre SimHub y acepta el nuevo plugin si te lo pide. La página **CB1 Cockpit LEDs** está en el menú de la izquierda (o en *Plugins adicionales*, desde donde puedes fijarla al menú).

Desinstalar: doble clic en **`Uninstall.cmd`**.
Instalación manual: cierra SimHub, copia `CB1Leds.dll` en la carpeta de SimHub (normalmente `C:\Program Files (x86)\SimHub`), clic derecho › Propiedades › *Desbloquear* si aparece, y abre SimHub.

### Requisitos
Windows 10/11, SimHub 9.x (probado con 9.13.11), PXN CB1 conectado por USB. Ningún otro programa.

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

## Licence
MIT © 2026 Nicooww — see [LICENSE](LICENSE).
